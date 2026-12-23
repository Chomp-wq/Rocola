// EL DICCIONARIO DEL CATALOGO, YA ARMADO EN EL DISCO (la 55, P2; Rocola OS): en cada arranque la rocola armaba el diccionario del catalogo abierto de la pared
// (226 432 cosas y 97 343 palabras: 3,9 s de un nucleo y unos 30 MB de objetos en el A4, justo en el primer minuto). El catalogo no cambia entre arranques, asi que el
// indice (B2Indice) ya armado se guarda junto al catalogo, por el sha de este, y se lee de vuelta con unas pocas lecturas de arreglos (sin crear cientos de miles
// de objetos). DA EXACTAMENTE EL MISMO INDICE: se guarda cada arreglo tal cual; lo que cambiaria si cambia el codigo (las reglas de Suena, Ingles, Mascara o
// Normaliza, o las cuentas de ArmaDe) lo cubre una FIRMA de esas funciones sobre un texto fijo y la constante Formato (subela al tocar ArmaDe o el indice):
// si no coinciden, el archivo no se usa y el indice se arma como siempre (y se vuelve a guardar). Un archivo cortado o danado no se usa (los arreglos se leen
// enteros y el final lleva una marca). Se escribe como «.t.<hilo>» y se renombra (lo que un corte deje lo limpia el catalogo con sus temporales).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsBuscador2Cache
    {
        internal const string Nombre = "rocola_catalogo_dic.bin";
        private const int Formato = 1;
        private const uint Marca = 0x31434452u;   // «RDC1»
        private const uint Fin = 0xB2CAFE01u;
        internal static long UltimoGuardarMs, UltimoBytes;   // (pruebas y bitacora)
        // (d60) la carpeta del catalogo esta en el NTFS de la musica: ntfs3 lo marca «sucio» al crear, agrandar, renombrar o borrar, y no lo limpia hasta un sync (el
        // del archivo no basta). Sin esto, un apagon de esa noche dejaba el disco «sin revisar»
        [DllImport("libc", EntryPoint = "sync")] private static extern void SyncLibc();
        internal static void Sincroniza() { try { SyncLibc(); } catch { } }

        // la firma de las reglas de texto: lo que dan Normaliza, Suena, Ingles y Mascara con unas frases fijas
        internal static ulong Firma()
        {
            string[] m = { "Ángel Ñandú", "Los Cuervos del Sur", "queen & bohemian rhapsody", "Guns N' Roses", "Beyoncé", "phillip shhh", "ciudad gente xilófono", "Whitney Houston 1987", "Mägo de Oz", "J Balvin vs. Bad Bunny", "chavela vargas — la llorona" };
            ulong h = 1469598103934665603UL;
            for (int i = 0; i < m.Length; i++)
            {
                string n = MotorBusqueda.Normaliza(m[i]);
                h = Mezcla(h, n);
                foreach (string w in n.Split(' '))
                {
                    h = Mezcla(h, w);
                    string s = RocolaOsBuscador2Texto.Suena(w), g = RocolaOsBuscador2Texto.Ingles(w);
                    h = Mezcla(h, s); h = Mezcla(h, g ?? "\u0001");
                    h = Mezcla(h, RocolaOsBuscador2Texto.Mascara(w)); h = Mezcla(h, RocolaOsBuscador2Texto.Mascara(s));
                }
            }
            return h;
        }
        private static ulong Mezcla(ulong h, string s) { for (int i = 0; i < s.Length; i++) h = (h ^ s[i]) * 1099511628211UL; return Mezcla(h, 0x100); }
        private static ulong Mezcla(ulong h, long v) { return (h ^ (ulong)v) * 1099511628211UL; }

        // ---------------------------------------------------- guardar ----------------------------------------------------
        internal static void Guarda(string ruta, string sha, int bytesCatalogo, B2Indice ix)
        {
            string tmp = ruta + ".t." + Environment.CurrentManagedThreadId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                {
                    BinaryWriter w = new BinaryWriter(fs, Encoding.UTF8, true);
                    w.Write(Marca); w.Write(Formato); w.Write(Firma()); w.Write(sha); w.Write(bytesCatalogo);
                    ix.Escribe(w, fs);
                    w.Write(Fin); w.Flush();
                    UltimoBytes = fs.Length;
                    fs.Flush(true);
                }
                File.Move(tmp, ruta, true);
                UltimoGuardarMs = (long)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
                RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el diccionario del catalogo quedo guardado ya armado: " + (UltimoBytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB, " + UltimoGuardarMs + " ms");
            }
            catch (Exception ex)
            {
                try { File.Delete(tmp); } catch { }
                RocolaOs.Falla(RocolaOsBuscador2.Funcion, "guardar el diccionario del catalogo (se arma en cada arranque)", ex);
            }
            finally { Sincroniza(); }
        }

        // ---------------------------------------------------- leer ----------------------------------------------------
        // null si no hay, si es de otro catalogo o de otras reglas, o si esta danado
        internal static B2Indice Lee(string ruta, string sha, int bytesCatalogo)
        {
            if (string.IsNullOrEmpty(sha)) return null;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                if (!File.Exists(ruta)) return null;
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan))
                {
                    BinaryReader r = new BinaryReader(fs, Encoding.UTF8, true);
                    if (r.ReadUInt32() != Marca || r.ReadInt32() != Formato || r.ReadUInt64() != Firma()) return null;
                    if (r.ReadString() != sha || r.ReadInt32() != bytesCatalogo) return null;
                    B2Indice ix = B2Indice.Lee(r, fs);
                    if (ix == null || r.ReadUInt32() != Fin || fs.Position != fs.Length) return null;
                    return ix;
                }
            }
            catch (Exception ex)
            {
                RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el diccionario del catalogo guardado no sirve (" + ex.GetType().Name + "): se arma de nuevo");
                return null;
            }
        }
    }

    internal sealed partial class B2Indice
    {
        // de donde salen los nombres (solo el diccionario del catalogo): donde empieza y cuanto mide cada uno en los bytes del catalogo
        internal int[] OrigIni, OrigLargo;

        private static void Arr<T>(BinaryWriter w, Stream fs, T[] a) where T : unmanaged
        {
            w.Write(a.Length); w.Flush();
            fs.Write(MemoryMarshal.AsBytes(a.AsSpan()));
        }
        private static T[] Lee<T>(BinaryReader r, Stream fs) where T : unmanaged
        {
            int n = r.ReadInt32();
            // (d60: ni mas de lo que mide el archivo: un largo danado no aparta hasta 1 GB antes de darse cuenta)
            if (n < 0 || n > (1 << 28) || (long)n * System.Runtime.CompilerServices.Unsafe.SizeOf<T>() > fs.Length) throw new InvalidDataException("tamano de arreglo");
            T[] a = new T[n];
            fs.ReadExactly(MemoryMarshal.AsBytes(a.AsSpan()));
            return a;
        }
        // las cadenas: sus largos en bytes (-1 = null, -2 = la misma que la de «igual» en ese lugar) y todos los bytes juntos
        private static void Cadenas(BinaryWriter w, Stream fs, string[] a, string[] igual)
        {
            int[] largos = new int[a.Length]; List<byte[]> bs = new List<byte[]>(a.Length); long total = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == null) { largos[i] = -1; continue; }
                if (igual != null && string.Equals(a[i], igual[i], StringComparison.Ordinal)) { largos[i] = -2; continue; }
                byte[] b = Encoding.UTF8.GetBytes(a[i]); largos[i] = b.Length; bs.Add(b); total += b.Length;
            }
            Arr(w, fs, largos); w.Write(total); w.Flush();
            for (int i = 0; i < bs.Count; i++) fs.Write(bs[i], 0, bs[i].Length);
        }
        private static string[] Cadenas(BinaryReader r, Stream fs, string[] igual)
        {
            int[] largos = Lee<int>(r, fs); long total = r.ReadInt64();
            if (total < 0 || total > (1L << 30) || total > fs.Length) throw new InvalidDataException("tamano de cadenas");
            byte[] blob = new byte[total]; fs.ReadExactly(blob);
            string[] a = new string[largos.Length]; int pos = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int L = largos[i];
                if (L == -1) a[i] = null;
                else if (L == -2) a[i] = igual[i];
                else { a[i] = Encoding.UTF8.GetString(blob, pos, L); pos += L; }
            }
            if (pos != total) throw new InvalidDataException("cadenas");
            return a;
        }

        internal void Escribe(BinaryWriter w, Stream fs)
        {
            lock (Cerrojo) EscribeSin(w, fs, Fama, OrigIni, OrigLargo);
        }
        private void EscribeSin(BinaryWriter w, Stream fs, float[] fama, int[] origIni, int[] origLargo)
        {
            w.Write(N); w.Write(NPal);
            Arr(w, fs, Tipo); Arr(w, fs, fama); Arr(w, fs, Tuyo); Arr(w, fs, Off); Arr(w, fs, Cnt); Arr(w, fs, Pal); Arr(w, fs, Dueno);
            Cadenas(w, fs, Txt, null); Cadenas(w, fs, Son, Txt); Cadenas(w, fs, Ing, null);
            Arr(w, fs, MTxt); Arr(w, fs, MSon);
            Arr(w, fs, ordTxt); Arr(w, fs, ordSon); Arr(w, fs, ordIng);
            Arr(w, fs, porLargoIni); Arr(w, fs, porLargo); Arr(w, fs, porLargoSonIni); Arr(w, fs, porLargoSon);
            Arr(w, fs, postIni); Arr(w, fs, post); Arr(w, fs, pegIt);
            Arr(w, fs, origIni); Arr(w, fs, origLargo);
        }

        internal static B2Indice Lee(BinaryReader r, Stream fs)
        {
            B2Indice x = new B2Indice();
            x.N = r.ReadInt32(); x.NPal = r.ReadInt32();
            x.Tipo = Lee<byte>(r, fs); x.Fama = Lee<float>(r, fs); x.Tuyo = Lee<bool>(r, fs); x.Off = Lee<int>(r, fs); x.Cnt = Lee<uint>(r, fs); x.Pal = Lee<int>(r, fs); x.Dueno = Lee<int>(r, fs);
            x.Txt = Cadenas(r, fs, null); x.Son = Cadenas(r, fs, x.Txt); x.Ing = Cadenas(r, fs, null);
            x.MTxt = Lee<uint>(r, fs); x.MSon = Lee<uint>(r, fs);
            x.ordTxt = Lee<int>(r, fs); x.ordSon = Lee<int>(r, fs); x.ordIng = Lee<int>(r, fs);
            x.porLargoIni = Lee<int>(r, fs); x.porLargo = Lee<int>(r, fs); x.porLargoSonIni = Lee<int>(r, fs); x.porLargoSon = Lee<int>(r, fs);
            x.postIni = Lee<int>(r, fs); x.post = Lee<int>(r, fs); x.pegIt = Lee<int>(r, fs);
            x.OrigIni = Lee<int>(r, fs); x.OrigLargo = Lee<int>(r, fs);
            // lo que debe cuadrar entre los arreglos (un archivo con mentiras no se usa)
            int n = x.N, np = x.NPal;
            if (n < 0 || np < 0 || x.Tipo.Length != n || x.Fama.Length != n || x.Tuyo.Length != n || x.Off.Length != n || x.Cnt.Length != n || x.Dueno.Length != n
                || x.Txt.Length != np || x.Son.Length != np || x.Ing.Length != np || x.MTxt.Length != np || x.MSon.Length != np || x.postIni.Length != np + 1
                || x.post.Length != x.Pal.Length || x.OrigIni.Length != n || x.OrigLargo.Length != n || x.ordTxt.Length != np) return null;
            x.ArmaMemoria();
            return x;
        }
    }
}
