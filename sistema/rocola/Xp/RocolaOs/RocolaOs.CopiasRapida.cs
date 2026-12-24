// (la 55, B17, 14-12-2026) LA TABLA DE LAS COPIAS EN UN FORMATO RAPIDO. rocola_copias.txt guarda un renglon por archivo y, para los que tienen pareja
// de nombre, su forma (la energia de cada medio segundo) escrita con numeros: en el bar pesaba 78 MB (PENDIENTE.md, el `du` del 5-12-2026), casi
// todo la forma. Al arrancar, el hilo de las copias la leia entera y convertia de texto unos quince millones de numeros antes de poder hacer nada.
// Ahora, ADEMAS del texto (que sigue siendo el original: se escribe igual que antes y nada mas lo lee), hay una copia binaria:
//   - DONDE: grande/ia-xp/tablas/rocola_copias.bin, solo en el espacio de Rocola OS (el sistema de archivos de 4 GB o mas: RocolaOsBitacoraDias.
//     EnEspacioPropio); nunca en la carpeta de datos de 512 MB que se lleno el 5-12-2026. Sin ese espacio no hay copia y todo es como antes.
//   - QUE CUBRE: los primeros 'cubre' bytes del texto (siempre hasta un fin de renglon). Guarda las huellas (FNV-1a) de los primeros 4 KB y de los
//     4 KB que acaban en 'cubre', cuantos renglones habia hasta ahi (para la regla de compactar) y cada archivo tal como quedo en la tabla tras
//     leerlos: la ruta, los nombres, el sello, Hz, kbps, VBR y la forma como numeros de 16 bits. Al final, la huella de todo lo anterior.
//   - AL ARRANCAR: si el texto mide al menos 'cubre' y sus dos trozos dan las mismas huellas, la tabla sale de la copia y del texto solo se leen
//     los renglones de despues de 'cubre' (los que se anadieron desde entonces), con el mismo lector de siempre. Si algo no cuadra (otra
//     version, la copia cortada o cambiada, el texto reescrito al compactarse, mas corto o con otros bytes), la copia no se usa: el texto
//     entero como siempre, y la copia SE REHACE SOLA justo despues, desde lo que se acaba de leer.
//   - CUANDO SE ESCRIBE: solo justo despues de leer la tabla (entonces lo que hay en memoria es exactamente lo que dice el texto) y solo si se
//     leyo el archivo bueno entero (sin fallo de lectura y no del .bak), con 256 MB libres mas el tamano del texto, si el texto sigue midiendo lo
//     mismo que al acabar de leerlo y si acaba en un fin de renglon: (1) cuando no habia copia que cuadrara y (2) cuando lo de despues de la copia ya es mucho (2 000 renglones o 4 MB).
//     Se escribe a un archivo aparte, se manda al disco y se cambia de nombre: un apagon deja la de antes o la nueva, nunca media.
//   - AL COMPACTARSE el texto (Compacta) la copia se borra antes, y en el siguiente arranque se lee el texto entero y se rehace.
// El resultado de la lectura es EL MISMO que leyendo el texto entero (los mismos archivos, en el mismo orden, con los mismos datos, y la misma
// cuenta de renglones): lo prueba `rocola-xp --prueba-copias-rapida` (RocolaOs.CopiasRapidaPrueba.cs). En la bitacora queda un renglon por
// arranque: de donde salio la tabla, cuanto tardo y si se rehizo la copia. No cambia nada de lo que se ve o se oye.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Rocola
{
    internal static partial class RocolaOsCopias
    {
        internal const string ArchivoRapido = "rocola_copias.bin", CarpetaRapida = "tablas";
        internal const string MarcaRapida = "ROCOLA-COPIAS-BIN";
        internal const int VersionRapida = 1, FinRapida = 0x31544946;   // («FIT1»: el final de una copia entera)
        internal const int VentanaRapida = 4096;
        internal const int RehaceRenglones = 2000;
        internal const long RehaceBytes = 4L * 1024 * 1024;
        internal const int MaxRecsRapida = 4000000, MaxFormaRapida = 1 << 20;
        internal static string CarpetaRapidaPrueba;   // (las pruebas: la copia ahi, sin mirar el espacio de Rocola OS)
        internal static string UltimaCargaRapida = "";   // (el renglon de la bitacora del ultimo arranque; las pruebas lo miran)
        private static readonly UTF8Encoding Utf8Rapida = new UTF8Encoding(false);

        // DONDE VA LA COPIA, o null si no hay sitio para ella (fuera del espacio de Rocola OS). 'libre': lo que queda en ese disco.
        internal static string RutaRapida(out long libre)
        {
            libre = 0;
            string p = CarpetaRapidaPrueba;
            if (!string.IsNullOrEmpty(p)) { libre = long.MaxValue / 4; return Path.Combine(p, ArchivoRapido); }
            try
            {
                string c = DatosGrandes.Ruta(CarpetaRapida);
                return RocolaOsBitacoraDias.EnEspacioPropio(c, out libre) ? Path.Combine(c, ArchivoRapido) : null;
            }
            catch { return null; }
        }
        internal static void OlvidaRapida()
        {
            long libre; string r = RutaRapida(out libre);
            if (r == null) return;
            try { if (File.Exists(r)) File.Delete(r); } catch { }
        }

        // LEER LA TABLA: lo que cubre la copia 'rapida' (null: sin copia) y del 'texto' lo de despues; sin copia que cuadre, el texto entero (con su
        // .bak, como siempre). 'd' y 'renglones' quedan como si se hubiera leido el texto entero. 'desde': los bytes que cubrio la copia (0: ninguno);
        // 'nuevos': los renglones leidos del texto; 'entero' y 'delBak': como RocolaOsTexto.LeeRenglones.
        internal static void CargaTabla(string texto, string rapida, Dictionary<string, Rec> d, ref int renglones, out long desde, out int nuevos, out bool entero, out bool delBak)
        {
            // (la 55, PM y B17 juntos) las cadenas compartidas como al leer el texto (RocolaOs.TablasMemoria.cs): la ruta, la de la biblioteca;
            // el titulo, las marcas, el artista y el ISRC, una copia por texto para toda la tabla, tanto de la copia rapida como de lo de despues
            RocolaOsVistas vistas = new RocolaOsVistas();
            desde = rapida == null ? 0 : LeeRapida(rapida, texto, d, ref renglones, vistas);
            int n = 0;
            RocolaOsRenglonTexto al = delegate (ReadOnlySpan<char> l)
            {
                if (l.Length == 0 || l[0] == '#' || l.SequenceEqual(Cabecera)) return;
                n++;
                Rec r = DeRenglon(l, vistas);
                if (r != null) d[r.Ruta] = r;
            };
            delBak = false;
            try
            {
                if (desde > 0) RocolaOsTexto.LeeRenglonesDesde(texto, desde, al, out entero);
                else RocolaOsTexto.LeeRenglones(texto, al, out entero, out delBak);
            }
            finally { nuevos = n; renglones += n; }
        }

        // ¿SE REHACE LA COPIA despues de leer? Solo de una lectura entera del archivo bueno; sin copia que cuadrara, si; con copia, si lo de despues ya es mucho.
        internal static bool RehaceRapida(long desde, int nuevos, long bytesNuevos, bool entero, bool delBak)
        {
            if (!entero || delBak) return false;
            if (desde <= 0) return true;
            return nuevos >= RehaceRenglones || bytesNuevos >= RehaceBytes;
        }

        // Despues de leer (el hilo de las copias, con 'recs' recien leida): el renglon de la bitacora y, si toca, la copia nueva.
        private static void DespuesDeCargar(string texto, string rapida, long libre, long desde, int nuevos, bool entero, bool delBak, long ms)
        {
            string como;
            long largo = 0; try { largo = new FileInfo(texto).Length; } catch { }
            if (desde > 0) como = "de la copia rapida y " + nuevos.ToString(CultureInfo.InvariantCulture) + " renglones nuevos del texto";
            else como = "del texto entero" + (File.Exists(rapida) ? " (la copia rapida no cuadraba con el texto)" : "");
            como += " en " + ms.ToString(CultureInfo.InvariantCulture) + " ms";
            if (RehaceRapida(desde, nuevos, largo - desde, entero, delBak))
            {
                if (libre - largo < DatosGrandes.ReservaBytes) como += "; la copia rapida no se rehizo: poco sitio en el disco";
                else
                {
                    long t1 = Environment.TickCount64, bytes; string motivo;
                    if (EscribeRapida(rapida, texto, largo, recs, renglones, out bytes, out motivo))
                        como += "; copia rapida rehecha (" + (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB) en "
                            + (Environment.TickCount64 - t1).ToString(CultureInfo.InvariantCulture) + " ms";
                    else como += "; la copia rapida no se rehizo: " + motivo;
                }
            }
            UltimaCargaRapida = Archivo + ": " + recs.Count.ToString(CultureInfo.InvariantCulture) + " archivos " + como;
            Apunta(UltimaCargaRapida);
        }

        // ---------------------------------------------------------------- escribir
        // 'largoLeido': lo que media el texto al acabar de leerlo (si ya mide otra cosa, lo que hay en 'd' no es lo que dice: no se escribe)
        internal static bool EscribeRapida(string rapida, string texto, long largoLeido, Dictionary<string, Rec> d, int renglones, out long bytes, out string motivo)
        {
            bytes = 0; motivo = null;
            if (!BitConverter.IsLittleEndian) { motivo = "procesador sin orden little-endian"; return false; }
            string tmp = rapida + ".nueva";
            try
            {
                FileInfo ft = new FileInfo(texto);
                if (!ft.Exists || ft.Length == 0) { motivo = "sin texto"; return false; }
                long cubre = ft.Length;
                if (cubre != largoLeido) { motivo = "el texto cambio despues de leerlo"; return false; }
                if (UltimoByte(texto, cubre) != '\n') { motivo = "el texto no acaba en un renglon entero"; return false; }
                ulong cabeza = Huella(texto, 0, Math.Min(VentanaRapida, cubre)), cola = Huella(texto, Math.Max(0, cubre - VentanaRapida), Math.Min(VentanaRapida, cubre));
                string dir = Path.GetDirectoryName(rapida);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
                {
                    FlujoFnv h = new FlujoFnv(fs);
                    using (BinaryWriter w = new BinaryWriter(h, Utf8Rapida, true))
                    {
                        w.Write(MarcaRapida); w.Write(VersionRapida); w.Write(cubre); w.Write(cabeza); w.Write(cola); w.Write(renglones); w.Write(d.Count);
                        foreach (KeyValuePair<string, Rec> kv in d) EscribeRec(w, kv.Value);
                        w.Flush();
                        ulong suma = h.Huella;
                        w.Write(suma); w.Write(FinRapida);
                        w.Flush();
                    }
                    fs.Flush(true);
                    bytes = fs.Length;
                }
                if (new FileInfo(texto).Length != cubre) { File.Delete(tmp); motivo = "el texto cambio mientras se escribia"; return false; }
                File.Move(tmp, rapida, true);
                return true;
            }
            catch (Exception ex) { try { File.Delete(tmp); } catch { } motivo = ex.GetType().Name + ": " + ex.Message; return false; }
        }
        private static void EscribeRec(BinaryWriter w, Rec r)
        {
            w.Write(r.Ruta ?? ""); w.Write(r.Base ?? ""); w.Write(r.Marcas ?? ""); w.Write(r.Artista ?? ""); w.Write(r.Isrc ?? "");
            w.Write(r.Largo); w.Write(r.Creada); w.Write(r.Escrita);
            w.Write(r.Hz); w.Write(r.Kbps); w.Write(r.Vbr);
            if (r.Forma == null) w.Write(-1);
            else
            {
                w.Write(r.Forma.Length);
                if (r.Forma.Length > 0) w.Write(MemoryMarshal.AsBytes(new ReadOnlySpan<short>(r.Forma)));   // (los bytes tal cual: BinaryWriter no guarda nada aparte)
            }
        }

        // ---------------------------------------------------------------- leer
        // Lo que cubre la copia, en 'd' (y su cuenta de renglones sumada a 'renglones'), o 0 sin tocar nada si no esta o no cuadra con el texto.
        internal static long LeeRapida(string rapida, string texto, Dictionary<string, Rec> d, ref int renglones) { return LeeRapida(rapida, texto, d, ref renglones, null); }
        internal static long LeeRapida(string rapida, string texto, Dictionary<string, Rec> d, ref int renglones, RocolaOsVistas vistas)
        {
            try
            {
                if (!BitConverter.IsLittleEndian || rapida == null || !File.Exists(rapida)) return 0;
                FileInfo ft = new FileInfo(texto);
                if (!ft.Exists) return 0;
                List<Rec> l; long cubre; int rg;
                using (FileStream fs = new FileStream(rapida, FileMode.Open, FileAccess.Read, FileShare.Read, 65536))
                {
                    FlujoFnv h = new FlujoFnv(fs);
                    using (BinaryReader br = new BinaryReader(h, Utf8Rapida, true))
                    {
                        if (br.ReadString() != MarcaRapida || br.ReadInt32() != VersionRapida) return 0;
                        cubre = br.ReadInt64(); ulong cabeza = br.ReadUInt64(), cola = br.ReadUInt64(); rg = br.ReadInt32(); int n = br.ReadInt32();
                        if (cubre <= 0 || ft.Length < cubre || rg < 0 || n < 0 || n > MaxRecsRapida) return 0;
                        if (Huella(texto, 0, Math.Min(VentanaRapida, cubre)) != cabeza) return 0;
                        if (Huella(texto, Math.Max(0, cubre - VentanaRapida), Math.Min(VentanaRapida, cubre)) != cola) return 0;
                        l = new List<Rec>(Math.Min(n, 65536));   // (sin reservar de golpe lo que diga una copia estropeada)
                        for (int i = 0; i < n; i++) { Rec r = LeeRec(br, h, vistas); if (r == null) return 0; l.Add(r); }
                        ulong suma = h.Huella;
                        if (br.ReadUInt64() != suma || br.ReadInt32() != FinRapida || fs.Position != fs.Length) return 0;
                    }
                }
                foreach (Rec r in l) d[r.Ruta] = r;
                renglones += rg;
                return cubre;
            }
            catch { return 0; }
        }
        private static Rec LeeRec(BinaryReader br, FlujoFnv h, RocolaOsVistas vistas)
        {
            Rec r = new Rec();
            r.Ruta = RocolaOsRutas.De(RocolaOsTablaRapida.LeeLetras(br));   // (la 60: sin cadenas de paso, como la medida y las fichas)
            if (r.Ruta.Length == 0) return null;
            r.Base = CadRapida(RocolaOsTablaRapida.LeeLetras(br), vistas); r.Marcas = CadRapida(RocolaOsTablaRapida.LeeLetras(br), vistas); r.Artista = CadRapida(RocolaOsTablaRapida.LeeLetras(br), vistas); r.Isrc = CadRapida(RocolaOsTablaRapida.LeeLetras(br), vistas);
            r.Largo = br.ReadInt64(); r.Creada = br.ReadInt64(); r.Escrita = br.ReadInt64();
            r.Hz = br.ReadInt32(); r.Kbps = br.ReadInt32(); r.Vbr = br.ReadBoolean();
            int nf = br.ReadInt32();
            if (nf < -1 || nf > MaxFormaRapida) return null;
            if (nf == 0) r.Forma = new short[0];
            else if (nf > 0) { short[] f = new short[nf]; h.ReadExactly(MemoryMarshal.AsBytes(new Span<short>(f))); r.Forma = f; }
            return r;
        }
        // (como RocolaOsTexto.Cad: «» y «-» sin reservar nada; con 'vistas', la copia compartida de la tabla, como RocolaOsVistas.De al leer el texto)
        private static string CadRapida(ReadOnlySpan<char> s, RocolaOsVistas vistas) { return s.Length == 0 ? "" : s.Length == 1 && s[0] == '-' ? "-" : vistas != null ? vistas.De(s) : new string(s); }

        // ---------------------------------------------------------------- huellas
        private const ulong FnvBase = 14695981039346656037UL, FnvPrimo = 1099511628211UL;
        // la huella de 'cuantos' bytes de 'ruta' desde 'desde' (lanza si no estan todos)
        internal static ulong Huella(string ruta, long desde, long cuantos)
        {
            byte[] b = new byte[Math.Max(1, (int)cuantos)];
            using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096))
            {
                fs.Seek(desde, SeekOrigin.Begin);
                fs.ReadExactly(b, 0, (int)cuantos);
            }
            ulong x = FnvBase;
            for (int i = 0; i < cuantos; i++) { x ^= b[i]; x *= FnvPrimo; }
            return x;
        }
        private static int UltimoByte(string ruta, long largo)
        {
            using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 16))
            {
                fs.Seek(largo - 1, SeekOrigin.Begin);
                return fs.ReadByte();
            }
        }
        // un flujo que pasa los bytes tal cual y lleva su huella FNV-1a (la de todo lo que paso por el)
        private sealed class FlujoFnv : Stream
        {
            private readonly Stream s;
            internal ulong Huella = FnvBase;
            internal FlujoFnv(Stream s) { this.s = s; }
            private void Suma(ReadOnlySpan<byte> b) { ulong x = Huella; for (int i = 0; i < b.Length; i++) { x ^= b[i]; x *= FnvPrimo; } Huella = x; }
            public override int Read(byte[] buffer, int offset, int count) { return Read(new Span<byte>(buffer, offset, count)); }
            public override int Read(Span<byte> buffer) { int n = s.Read(buffer); if (n > 0) Suma(buffer.Slice(0, n)); return n; }
            public override int ReadByte() { int v = s.ReadByte(); if (v >= 0) Huella = (Huella ^ (byte)v) * FnvPrimo; return v; }
            public override void Write(byte[] buffer, int offset, int count) { Write(new ReadOnlySpan<byte>(buffer, offset, count)); }
            public override void Write(ReadOnlySpan<byte> buffer) { Suma(buffer); s.Write(buffer); }
            public override void WriteByte(byte value) { Huella = (Huella ^ value) * FnvPrimo; s.WriteByte(value); }
            public override void Flush() { s.Flush(); }
            public override bool CanRead { get { return s.CanRead; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return s.CanWrite; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
            public override void SetLength(long value) { throw new NotSupportedException(); }
        }
    }
}
