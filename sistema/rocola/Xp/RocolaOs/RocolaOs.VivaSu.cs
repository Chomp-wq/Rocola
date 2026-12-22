// (la 59, maqueta «Rocola mas viva», zona AHORA SUENA) viva_onda, viva_ritmo, viva_relevo, viva_festejo y viva_moneda (viva_notas esta en
// LetraPalabrasPinta). Aqui: las cuentas y lo que se guarda; el dibujo, en RocolaOs.VivaSuPinta.cs. Con la clave en 0 nada de esto dibuja.
//
// LA ONDA: la forma de cada cancion son 240 niveles (un byte por barrita; 0 = aun no se oyo). Sale de la forma que ya sacan las copias; si no
// la hay, se va pintando mientras suena y, si sono casi entera, se guarda en rocola_ondas.bin (248 bytes por cancion, tope 3000, hilo de fondo).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsVs
    {
        internal const int N = 240, Tope = 3000, Holgura = 200;
        private const string Archivo = "rocola_ondas.bin";

        // lo de la cancion de ahora (lo escribe el hilo de la pantalla; 'Entera' tambien el de fondo, de una vez)
        internal static readonly byte[] Viva = new byte[N];
        internal static volatile byte[] Entera;            // la forma completa, o null
        internal static int Version;                        // sube cuando cambia algo de lo que se dibuja
        internal static long RelevoT0, FestejoT0;           // Environment.TickCount64; 0 = nada
        internal static bool YaCasi;

        private static readonly float[] suma = new float[N];
        private static readonly int[] cuantos = new int[N];
        private static string clave; private static ulong huella; private static int ultima = -1;
        private static readonly object cj = new object();

        // ---------- la cuenta en vivo (hilo de la pantalla) ----------
        internal static void Empieza(string llave, string ruta)
        {
            if (llave == clave) return;
            Termina();
            clave = llave; huella = Huella(llave);
            Array.Clear(Viva, 0, N); Array.Clear(suma, 0, N); Array.Clear(cuantos, 0, N);
            Entera = null; Version++; ultima = -1;
            if (llave != null) Pide(huella, llave, ruta);
        }
        internal static void Termina()
        {
            if (clave != null && Entera == null && Llenas(Viva) >= N * 9 / 10) Guarda(huella, (byte[])Viva.Clone());
            clave = null;
        }
        internal static int Llenas(byte[] b) { int n = 0; for (int i = 0; i < b.Length; i++) if (b[i] != 0) n++; return n; }

        // un nivel oido en el punto 'pos' (0 a 1): la energia media de su barrita
        internal static void Nivel(double pos, float rms)
        {
            if (clave == null || !(pos >= 0) || pos >= 1 || !(rms > 0.0001f)) return;
            int i = (int)(pos * N);
            suma[i] += rms * rms; cuantos[i]++;
            byte v = DeDb(10f * MathF.Log10(suma[i] / cuantos[i]));
            if (v != Viva[i]) { Viva[i] = v; Version++; }
            // con la maquina ocupada el latido se salta barritas: los huecos chicos se rellenan (un salto grande es que adelantaron)
            if (i > ultima + 1 && i - ultima <= 8 && ultima >= 0) for (int j = ultima + 1; j < i; j++) if (Viva[j] == 0) Viva[j] = v;
            ultima = i;
        }
        // de dB (-60 a 0) a byte (1 a 255)
        internal static byte DeDb(float db) { return (byte)(1 + Math.Max(0f, Math.Min(254f, (db + 60f) * 254f / 60f))); }
        // el alto de una barrita (0,1 a 1) contra la mas fuerte de la cancion
        internal static float Alto(byte v, byte maximo)
        {
            if (v == 0) return 0.1f;
            float db = (v - maximo) * 60f / 254f;
            return Math.Max(0.14f, Math.Min(1f, MathF.Pow(10f, db / 24f)));
        }
        // la forma de las copias (decimas de dB cada medio segundo) a 240 barritas
        internal static byte[] DeCopias(short[] forma)
        {
            if (forma == null || forma.Length < 8) return null;
            byte[] r = new byte[N];
            for (int i = 0; i < N; i++)
            {
                int a = (int)((long)i * forma.Length / N), b = Math.Max(a + 1, (int)((long)(i + 1) * forma.Length / N));
                double e = 0; for (int j = a; j < b; j++) e += Math.Pow(10, forma[j] / 100.0);
                r[i] = DeDb((float)(10 * Math.Log10(e / (b - a) + 1e-12)));
            }
            return r;
        }
        internal static ulong Huella(string s)
        {
            ulong h = 14695981039346656037UL;
            if (s != null) foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
            return h;
        }

        // ---------- el hilo de fondo (el disco) ----------
        private static readonly Queue<Action> trabajos = new Queue<Action>();
        private static readonly AutoResetEvent hay = new AutoResetEvent(false);
        private static Thread hilo;
        private static Dictionary<ulong, byte[]> guardadas; private static List<ulong> orden;   // (solo su hilo)

        private static void Encola(Action a)
        {
            lock (cj)
            {
                trabajos.Enqueue(a);
                if (hilo == null) hilo = RocolaOs.Hilo("ondas", Corre);
            }
            hay.Set();
        }
        private static void Corre()
        {
            while (true)
            {
                Action a = null;
                lock (cj) if (trabajos.Count > 0) a = trabajos.Dequeue();
                if (a == null) { hay.WaitOne(); continue; }
                try { a(); } catch (Exception ex) { RocolaOs.Falla("viva_onda", "las ondas guardadas", ex); }
            }
        }
        private static void Pide(ulong h, string llave, string ruta)
        {
            Encola(delegate
            {
                byte[] f = DeCopias(RocolaOsCopias.FormaDe(ruta));
                if (f == null) { Carga(); guardadas.TryGetValue(h, out f); }
                if (f == null || huella != h) return;
                Entera = f; Interlocked.Increment(ref Version);
            });
        }
        internal static void Guarda(ulong h, byte[] forma) { Encola(delegate { Carga(); Apunta(RocolaOs.Datos(Archivo), guardadas, orden, h, forma); }); }

        private static void Carga()
        {
            if (guardadas != null) return;
            guardadas = new Dictionary<ulong, byte[]>(); orden = new List<ulong>();
            Lee(RocolaOs.Datos(Archivo), guardadas, orden);
        }
        internal static void Lee(string ruta, Dictionary<ulong, byte[]> d, List<ulong> o)
        {
            if (!File.Exists(ruta)) return;
            using (BinaryReader r = new BinaryReader(File.OpenRead(ruta)))
                while (r.BaseStream.Length - r.BaseStream.Position >= 8 + N)
                {
                    ulong h = r.ReadUInt64(); byte[] f = r.ReadBytes(N);
                    if (!d.ContainsKey(h)) o.Add(h);
                    d[h] = f;
                }
        }
        // se anade al final; al pasarse del tope (con holgura) se reescribe entero sin las mas viejas
        internal static void Apunta(string ruta, Dictionary<ulong, byte[]> d, List<ulong> o, ulong h, byte[] forma)
        {
            bool nueva = !d.ContainsKey(h);
            if (nueva) o.Add(h);
            d[h] = forma;
            bool entero = o.Count > Tope + Holgura;
            if (entero) { int sobran = o.Count - Tope; for (int i = 0; i < sobran; i++) d.Remove(o[i]); o.RemoveRange(0, sobran); }
            // un renglon a medias (corte de luz) descuadraria todo: entonces tambien se reescribe
            FileInfo fi = new FileInfo(ruta);
            if (fi.Exists && fi.Length % (8 + N) != 0) entero = true;
            string destino = entero ? ruta + ".tmp" : ruta;
            using (BinaryWriter w = new BinaryWriter(new FileStream(destino, entero ? FileMode.Create : FileMode.Append, FileAccess.Write)))
            {
                if (entero) foreach (ulong x in o) { w.Write(x); w.Write(d[x]); }
                else { w.Write(h); w.Write(forma); }
            }
            if (entero) File.Move(destino, ruta, true);
        }
    }

    internal static partial class RocolaOsCopias
    {
        // la forma ya medida de esa cancion (desde cualquier hilo; null si las copias no la tienen)
        internal static short[] FormaDe(string ruta)
        {
            if (ruta == null) return null;
            lock (recs) { Rec r; return recs.TryGetValue(ruta, out r) ? r.Forma : null; }
        }
    }

    public partial class Form1
    {
        private PlayItem rocolaOsVsSonaba, rocolaOsVsSigue; private double rocolaOsVsQuedaba = 999;

        // g2056 (el latido de la pantalla, unas 24 veces por segundo): el nivel de ahora para la onda, el relevo y el «ya casi»
        private void RocolaOsVvNivel(float lo, float mid, float hi)
        {
            if (!(RocolaOsViva.Onda || RocolaOsViva.Relevo)) return;
            PlayItem np = nowPlaying;
            if (!ReferenceEquals(np, rocolaOsVsSonaba))
            {
                // entro la primera de la fila y la de antes se habia acabado (no la saltaron): viaja
                if (RocolaOsViva.Relevo && np != null && !np.IsVideo && ReferenceEquals(np, rocolaOsVsSigue) && rocolaOsVsQuedaba < 4.5)
                    RocolaOsVs.RelevoT0 = Environment.TickCount64;
                rocolaOsVsSonaba = np;
                if (np == null || np.IsVideo) RocolaOsVs.Empieza(null, null);
                else RocolaOsVs.Empieza(np.PathKey(), np.Song != null ? np.Song.Path : null);
            }
            rocolaOsVsSigue = queue.Count > 0 ? queue[0] : null;
            double queda = 999;
            if (np != null && !np.IsVideo && reader != null)
            {
                double tot = reader.TotalTime.TotalSeconds, va = reader.CurrentTime.TotalSeconds;
                if (tot > 0)
                {
                    queda = tot - va;
                    if (RocolaOsViva.Onda) RocolaOsVs.Nivel(va / tot, MathF.Sqrt(lo * lo + mid * mid + hi * hi));
                }
            }
            rocolaOsVsQuedaba = queda;
            bool casi = RocolaOsViva.Relevo && queda < 8 && queue.Count > 0 && queue.Count <= 3;
            if (casi != RocolaOsVs.YaCasi) { RocolaOsVs.YaCasi = casi; CambioElPanelDeReposo(); }
        }
    }
}
