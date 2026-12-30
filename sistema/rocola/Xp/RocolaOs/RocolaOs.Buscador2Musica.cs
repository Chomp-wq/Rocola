// EL INDICE DEL BUSCADOR DE TU MUSICA, YA ARMADO EN EL DISCO (d60; Rocola OS): en cada arranque y en cada relectura de la biblioteca el motor del buscador armaba su indice
// entero (1,5 a 2,6 s de un nucleo en el A4, en un hilo de fondo). Como el del catalogo (RocolaOs.Buscador2Cache.cs), el indice armado se guarda en el disco de la
// rocola y la vez siguiente se LEE, si es de lo mismo.
//
// DE QUE DEPENDE EL INDICE: solo de lo que da RocolaOsB2Crudas (los textos de cada cosa, tal como salen de la biblioteca, y su clase), en su orden, y de las reglas
// (Normaliza, QuitaPista, Suena, Ingles, Mascara y el armador). Armar y la clave sacan los textos de ESA MISMA funcion, asi que nada puede entrar en el indice sin
// entrar en la clave. La clave es un SHA-256 de: la version del programa (numero, commit y fecha: con otro programa se arma), Formato, las dos firmas de las reglas,
// cuantas cosas son y los textos con su largo. Lo que NO se guarda (las rutas de las canciones, los nombres que se muestran, lo pedido y lo que se recuerda de una
// tecla a otra) se arma siempre de la biblioteca de ahora.
//
// LO LEIDO ES LO ARMADO: el archivo lleva el SHA-256 de todo lo de dentro (una letra cambiada, un corte o ceros: no se usa) y, recien escrito, se lee de vuelta y se
// compara arreglo por arreglo con el armado; si algo difiere se borra. Sin archivo, con otra clave o danado: se arma como siempre. Va en un hilo de fondo.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsBuscador2Musica
    {
        internal const string Nombre = "rocola_musica_dic.bin";
        private const int Formato = 1;             // (subela al tocar como se arma el indice de tu musica o lo que se guarda)
        private const uint Marca = 0x314D4452u;    // «RDM1»
        private const int Suma = 32;
        internal static long UltimoBytes, UltimoGuardarMs;   // (pruebas y bitacora)

        // null si no hay donde (sin el disco de la rocola lo grande no se guarda en la carpeta de datos)
        internal static string Archivo() { return DatosGrandes.Contenida ? null : Path.Combine(Form1.RocolaOsPgDescarga.Carpeta, Nombre); }

        // ---------------------------------------------------- la clave ----------------------------------------------------
        // Se empieza con la version, el formato, las firmas y cuantas cosas son; luego Numero y Campo por cada una (Form1.RocolaOsB2Clave), y Acaba da los 32 bytes
        internal sealed class Clavador : IDisposable
        {
            private readonly IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            private readonly byte[] b = new byte[1 << 16]; private int n;
            private readonly string[] antes = new string[4];
            internal Clavador(int cosas)
            {
                Texto(VersionRocolaOs.Linea); Numero(Formato); Numero(cosas);
                ulong f = RocolaOsBuscador2Cache.Firma(), p = FirmaPista();
                Numero((int)f); Numero((int)(f >> 32)); Numero((int)p); Numero((int)(p >> 32));
            }
            internal void Numero(int v)
            {
                if (n + 4 > b.Length) { h.AppendData(b, 0, n); n = 0; }
                BitConverter.TryWriteBytes(b.AsSpan(n), v); n += 4;
            }
            // un texto: -1 si no hay, -2 si es el mismo que el ultimo de ese campo (el artista y el disco se repiten), y si no su largo y sus letras
            internal void Campo(int cual, string s)
            {
                if (s == null) { Numero(-1); return; }
                if (string.Equals(s, antes[cual], StringComparison.Ordinal)) { Numero(-2); return; }
                antes[cual] = s; Texto(s);
            }
            private void Texto(string s)
            {
                Numero(s.Length);
                ReadOnlySpan<byte> x = MemoryMarshal.AsBytes(s.AsSpan());
                if (x.Length > b.Length - n) { h.AppendData(b, 0, n); n = 0; }
                if (x.Length > b.Length) { h.AppendData(x); return; }
                x.CopyTo(b.AsSpan(n)); n += x.Length;
            }
            internal byte[] Acaba() { h.AppendData(b, 0, n); n = 0; return h.GetHashAndReset(); }
            public void Dispose() { h.Dispose(); }
        }
        // lo que da quitar el numero de pista con unos titulos fijos (lo demas lo firma RocolaOsBuscador2Cache.Firma)
        private static ulong FirmaPista()
        {
            ulong h = 1469598103934665603UL;
            foreach (string t in new[] { "03 - Tu Cárcel", "3. Amor", "12Doce", "08 Titulo", " 7 - x", "1999", "99 Red Balloons", "-05- Sola", "01", "1-02 La Bikina", "" })
            {
                string s = Form1.RocolaOsB2QuitaPista(t);
                for (int i = 0; i < s.Length; i++) h = (h ^ s[i]) * 1099511628211UL;
                h = (h ^ 0x100) * 1099511628211UL;
            }
            return h;
        }

        // ---------------------------------------------------- leer y guardar ----------------------------------------------------
        // (la 68) solo mira el principio del archivo: ¿es de esta clave? (lo de dentro lo comprueba Lee)
        internal static bool EsDe(string ruta, byte[] clave)
        {
            if (ruta == null || clave == null) return false;
            try
            {
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 64))
                {
                    byte[] p = new byte[4 + clave.Length];
                    fs.ReadExactly(p);
                    return BitConverter.ToUInt32(p, 0) == Marca && p.AsSpan(4).SequenceEqual(clave);
                }
            }
            catch { return false; }
        }
        // null si no hay, si es de otra biblioteca, de otro programa o de otras reglas, o si esta danado
        internal static B2Indice Lee(string ruta, byte[] clave, int cosas)
        {
            if (ruta == null || clave == null) return null;
            try
            {
                if (!File.Exists(ruta)) return null;
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan))
                {
                    if (fs.Length < 4 + clave.Length + Suma) return null;
                    using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                    {
                        ConSuma s = new ConSuma(fs, h); BinaryReader r = new BinaryReader(s, Encoding.UTF8, true);
                        if (r.ReadUInt32() != Marca || !r.ReadBytes(clave.Length).AsSpan().SequenceEqual(clave))
                        { RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el indice guardado de tu musica es de otra biblioteca, otra version u otras reglas: se arma de nuevo"); return null; }   // (de otra cosa: no es un dano)
                        B2Indice ix = B2Indice.LeeMusica(r, s);
                        byte[] suma = h.GetHashAndReset(), dice = new byte[Suma];
                        fs.ReadExactly(dice);
                        if (ix == null || ix.N != cosas || fs.Position != fs.Length || !dice.AsSpan().SequenceEqual(suma)) throw new InvalidDataException("la suma o los tamanos no cuadran");
                        return ix;
                    }
                }
            }
            catch (Exception ex)
            {
                RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el indice guardado de tu musica no sirve (" + ex.GetType().Name + "): se arma de nuevo");
                return null;
            }
        }
        // true: quedo guardado y se comprobo que lo leido es igual a lo armado
        internal static bool Guarda(string ruta, byte[] clave, B2Indice ix)
        {
            if (ruta == null || clave == null) return false;
            string tmp = ruta + ".t." + Environment.CurrentManagedThreadId.ToString(CultureInfo.InvariantCulture);
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ruta));   // (la primera vez, o sin la pared de Spotify, puede no estar; mira RocolaOsPgDescarga.Corre)
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    ConSuma s = new ConSuma(fs, h); BinaryWriter w = new BinaryWriter(s, Encoding.UTF8, true);
                    w.Write(Marca); w.Write(clave);
                    ix.EscribeMusica(w, s);
                    w.Flush(); fs.Write(h.GetHashAndReset());
                    UltimoBytes = fs.Length;
                    fs.Flush(true);
                }
                B2Indice vuelta = Lee(tmp, clave, ix.N);
                string dif = vuelta == null ? "no se pudo leer" : ix.DifiereMusica(vuelta);
                if (dif != null) { File.Delete(tmp); RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el indice de tu musica no se guardo: leido de vuelta no es igual (" + dif + "); se arma en cada arranque"); return false; }
                File.Move(tmp, ruta, true);
                UltimoGuardarMs = (long)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
                RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el indice de tu musica quedo guardado ya armado: " + (UltimoBytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB, " + UltimoGuardarMs + " ms");
                return true;
            }
            catch (Exception ex)
            {
                try { File.Delete(tmp); } catch { }
                RocolaOs.Falla(RocolaOsBuscador2.Funcion, "guardar el indice de tu musica (se arma en cada arranque)", ex);
                return false;
            }
            finally { RocolaOsBuscador2Cache.Sincroniza(); }   // (el NTFS no se queda marcado)
        }

        // un paso intermedio que va sumando lo que pasa por el
        private sealed class ConSuma : Stream
        {
            private readonly Stream s; private readonly IncrementalHash h;
            internal ConSuma(Stream s, IncrementalHash h) { this.s = s; this.h = h; }
            public override bool CanRead { get { return s.CanRead; } }
            public override bool CanWrite { get { return s.CanWrite; } }
            public override bool CanSeek { get { return false; } }
            public override long Length { get { return s.Length; } }
            public override long Position { get { return s.Position; } set { throw new NotSupportedException(); } }
            public override void Flush() { s.Flush(); }
            public override long Seek(long o, SeekOrigin d) { throw new NotSupportedException(); }
            public override void SetLength(long v) { throw new NotSupportedException(); }
            public override int Read(byte[] b, int o, int c) { return Read(b.AsSpan(o, c)); }
            public override int Read(Span<byte> b) { int n = s.Read(b); h.AppendData(b.Slice(0, n)); return n; }
            public override void Write(byte[] b, int o, int c) { Write(b.AsSpan(o, c)); }
            public override void Write(ReadOnlySpan<byte> b) { s.Write(b); h.AppendData(b); }
        }
    }

    public partial class Form1
    {
        // LOS TEXTOS DE UNA COSA DEL INDICE DE XP, tal como salen de la biblioteca: lo unico de lo que depende el indice (con las reglas). Los usa quien lo arma
        // (RocolaOsB2Construye) y quien hace la clave del guardado (RocolaOsB2Clave): lo que entre aqui entra en los dos
        private struct RocolaOsB2Textos { internal int Clase; internal string F0, F1, F2, F3; }
        private sealed class RocolaOsB2Crudas
        {
            internal RocolaOsB2Textos Copia() { return new RocolaOsB2Textos { Clase = Clase, F0 = F0, F1 = F1, F2 = F2, F3 = F3 }; }
            internal void Pon(RocolaOsB2Textos t) { Clase = t.Clase; F0 = t.F0; F1 = t.F1; F2 = t.F2; F3 = t.F3; }
            internal int Clase;                  // 0 artista, 1 disco, 2 cancion (y si falta lo suyo, sin textos)
            internal string F0, F1, F2, F3;      // el nombre, su artista, su disco y el genero; null = no lleva
            private readonly Dictionary<Album, string> generoDisco = new Dictionary<Album, string>();
            internal void De(SearchItem si)
            {
                Clase = si.Kind; F0 = F1 = F2 = F3 = null;
                if (si.Kind == 0)
                {
                    F0 = si.Display ?? "";
                    if (si.Albums != null) for (int j = 0; j < si.Albums.Count && F3 == null && j < 6; j++) F3 = GeneroDe(si.Albums[j]);
                }
                else if (si.Kind == 1 && si.AlbumRef != null) { F0 = si.AlbumRef.Name ?? ""; F1 = si.AlbumRef.Artist ?? ""; F3 = GeneroDe(si.AlbumRef); }
                else if (si.Kind == 2 && si.TrackRef != null)
                {
                    F0 = si.TrackRef.Title ?? ""; F1 = si.TrackRef.Artist ?? ""; F2 = si.AlbumRef != null ? si.AlbumRef.Name ?? "" : null;
                    F3 = !string.IsNullOrEmpty(si.TrackRef.Genre) ? si.TrackRef.Genre : GeneroDe(si.AlbumRef);
                }
            }
            // el genero de un disco: el de la primera de sus 8 primeras canciones que lo diga
            private string GeneroDe(Album al)
            {
                if (al == null) return null;
                string r; if (generoDisco.TryGetValue(al, out r)) return r;
                r = null;
                if (al.Tracks != null) for (int t = 0; t < al.Tracks.Count && t < 8 && r == null; t++) if (al.Tracks[t] != null && !string.IsNullOrEmpty(al.Tracks[t].Genre)) r = al.Tracks[t].Genre;
                generoDisco[al] = r; return r;
            }
        }
        // LA CLAVE DEL INDICE GUARDADO: todo lo de RocolaOsB2Crudas, en su orden
        private static byte[] RocolaOsB2Clave(SearchItem[] foto) { return RocolaOsB2Clave(foto, null); }
        private static byte[] RocolaOsB2Clave(SearchItem[] foto, RocolaOsB2Textos[] copia)
        {
            using (RocolaOsBuscador2Musica.Clavador k = new RocolaOsBuscador2Musica.Clavador(foto.Length))
            {
                RocolaOsB2Crudas c = new RocolaOsB2Crudas();
                for (int i = 0; i < foto.Length; i++)
                {
                    c.De(foto[i]); k.Numero(c.Clase); k.Campo(0, c.F0); k.Campo(1, c.F1); k.Campo(2, c.F2); k.Campo(3, c.F3);
                    if (copia != null) copia[i] = c.Copia();
                }
                return k.Acaba();
            }
        }
    }

    internal sealed partial class B2Indice
    {
        // EL DE TU MUSICA: lo mismo que el del catalogo, pero sin el cerrojo (nada de lo que se guarda cambia despues de armado y un disco lento no puede hacer esperar a la
        // tecla de quien escribe), con la fama en ceros (la de recien armado: la de ahora se pone de lo pedido) y sin los lugares de los nombres (salen de la biblioteca)
        internal void EscribeMusica(BinaryWriter w, Stream fs) { EscribeSin(w, fs, new float[N], new int[N], new int[N]); }
        internal static B2Indice LeeMusica(BinaryReader r, Stream fs)
        {
            B2Indice x = Lee(r, fs);
            if (x != null) { x.OrigIni = null; x.OrigLargo = null; }
            return x;
        }
        // en que arreglo difiere del recien leido (null: en ninguno). La fama no: aqui ya puede ser la de lo pedido, y la guardada debe ser toda cero
        internal string DifiereMusica(B2Indice y)
        {
            if (N != y.N || NPal != y.NPal) return "los tamanos";
            if (!Igual(Tipo, y.Tipo) || !Igual(Tuyo, y.Tuyo) || !Igual(Off, y.Off) || !Igual(Cnt, y.Cnt) || !Igual(Pal, y.Pal) || !Igual(Dueno, y.Dueno)) return "las cosas";
            if (!Igual(Txt, y.Txt) || !Igual(Son, y.Son) || !Igual(Ing, y.Ing)) return "las palabras";
            if (!Igual(MTxt, y.MTxt) || !Igual(MSon, y.MSon) || !Igual(ordTxt, y.ordTxt) || !Igual(ordSon, y.ordSon) || !Igual(ordIng, y.ordIng)) return "el orden de las palabras";
            if (!Igual(porLargoIni, y.porLargoIni) || !Igual(porLargo, y.porLargo) || !Igual(porLargoSonIni, y.porLargoSonIni) || !Igual(porLargoSon, y.porLargoSon)) return "los largos";
            if (!Igual(postIni, y.postIni) || !Igual(post, y.post) || !Igual(pegIt, y.pegIt)) return "las listas";
            for (int i = 0; i < y.N; i++) if (BitConverter.SingleToInt32Bits(y.Fama[i]) != 0) return "la fama";
            return y.OrigIni == null && y.OrigLargo == null ? null : "los lugares";
        }
        private static bool Igual<T>(T[] a, T[] b) where T : IEquatable<T> { return a.AsSpan().SequenceEqual(b); }
    }
}
#endif
