// `rocola-xp --prueba-tablas-xp [CARPETA]` (la 60): las cuatro tablas grandes de XP con el lector rapido (RocolaOs.TablasXp.cs) contra el de siempre: las mismas
// llaves en el mismo orden, LA MISMA cadena compartida, los mismos bits. Con renglones raros inventados y, con CARPETA, con las tablas de verdad que haya ahi
// (dice cuanto tarda y cuanta memoria pide cada uno, tres veces). Y el lector de numeros contra float.TryParse, con millones de textos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        private static int buenasTx, malasTx;
        private static void VeTx(bool si, string que) { if (si) buenasTx++; else malasTx++; Console.WriteLine((si ? "  bien  " : "  MAL   ") + que); }

        private static StartupData LeeTx(string[] rutas, bool deAntes, out double ms, out long pedido)
        {
            StartupLoad load = new StartupLoad { Paths = rutas };
            RocolaOsTablasXpDeAntes = deAntes;
            long a = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
            StartupData d = ReadStartupData(load);
            ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; pedido = GC.GetAllocatedBytesForCurrentThread() - a;
            RocolaOsTablasXpDeAntes = false;
            return d;
        }
        private static bool Bits(float a, float b) { return BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b); }
        private static string Distinta<T>(string que, Dictionary<string, T> a, Dictionary<string, T> b, Func<T, T, bool> igual)
        {
            if (a.Count != b.Count) return que + ": " + a.Count + " y " + b.Count;
            if (a.Comparer != b.Comparer) return que + ": otro comparador";
            using (Dictionary<string, T>.Enumerator x = a.GetEnumerator(), y = b.GetEnumerator())
                while (x.MoveNext() && y.MoveNext())
                {
                    if (!ReferenceEquals(x.Current.Key, y.Current.Key)) return que + ": la llave «" + x.Current.Key + "» y «" + y.Current.Key + "»";
                    if (!igual(x.Current.Value, y.Current.Value)) return que + ": el valor de «" + x.Current.Key + "»";
                }
            return null;
        }
        private static string DistintosTx(StartupData a, StartupData b)
        {
            Func<float[], float[], bool> tono = delegate (float[] x, float[] y)
            { if (x == null || y == null) return x == y; if (x.Length != y.Length) return false; for (int i = 0; i < x.Length; i++) if (!Bits(x[i], y[i])) return false; return true; };
            Func<SonoridadIntegrada, SonoridadIntegrada, bool> son = delegate (SonoridadIntegrada x, SonoridadIntegrada y)
            {
                return x.Algoritmo == y.Algoritmo && Bits(x.Lkfs, y.Lkfs) && Bits(x.Pesos, y.Pesos) && x.Bloques == y.Bloques && Bits(x.PicoDb, y.PicoDb) && Bits(x.P99Db, y.P99Db)
                    && Bits(x.Silencios.Desde, y.Silencios.Desde) && Bits(x.Silencios.Hasta, y.Silencios.Hasta) && Bits(x.Silencios.HuecoDesde, y.Silencios.HuecoDesde)
                    && Bits(x.Silencios.HuecoHasta, y.Silencios.HuecoHasta) && Bits(x.Silencios.Dura, y.Silencios.Dura) && Bits(x.Lra, y.Lra) && Bits(x.P90Db, y.P90Db)
                    && Bits(x.InicioUtil, y.InicioUtil) && Bits(x.FinUtil, y.FinUtil) && x.ZumbidoHz == y.ZumbidoHz && Bits(x.ZumbidoDb, y.ZumbidoDb)
                    && Bits(x.PreEcoMs, y.PreEcoMs) && x.PreEcoGolpes == y.PreEcoGolpes;
            };
            string r = Distinta("volumen", a.Loud, b.Loud, Bits) ?? Distinta("duracion", a.Dur, b.Dur, Bits) ?? Distinta("duracion rapida", a.Fast, b.Fast, Bits)
                ?? Distinta("tono", a.Eq, b.Eq, tono) ?? Distinta("sonoridad", a.Integ, b.Integ, son);
            if (r != null) return r;
            if (a.EqVersion != b.EqVersion) return "cuantas de tono: " + a.EqVersion + " y " + b.EqVersion;
            if (a.IntegEstado != b.IntegEstado) return "estado de la sonoridad: " + a.IntegEstado + " y " + b.IntegEstado;
            if (a.IntegAjenas.Count != b.IntegAjenas.Count) return "las de otra version";
            for (int i = 0; i < a.IntegAjenas.Count; i++) if (a.IntegAjenas[i] != b.IntegAjenas[i]) return "una de otra version";
            if (a.Healthy != b.Healthy || a.OnlyHealthy != b.OnlyHealthy || !tono(a.Average, b.Average)) return "el tono medio";
            return null;
        }

        private static readonly string[] RarosTx = { "", "-", ".", "-.", "5.", ".5", "-.5", "+1", "+1.5", "1e-3", "1E5", "-1.5e2", "NaN", "nan", "Infinity", "-Infinity", "∞", "inf", " 1", "1 ", "1,5", "0", "-0", "-0.0",
            "0.0", "000001.500", "16777216", "16777217", "16777215.5", "1.6777217", "99999999", "0.1234567890123", "3.4028235E38", "1e40", "1.2.3", "--1", "1-", "0x10", "٣", "12a", "0.01", "0.0100000001", "0.0000000001", "0.00000000001",
            "8388608.5", "0.30000001192092896", "1\t", "\t1" };
        private static string NumeroTx(Random r)
        {
            switch (r.Next(12))
            {
                case 0: return RarosTx[r.Next(RarosTx.Length)];
                case 1: return ((float)(r.NextDouble() * 200 - 100)).ToString("R", CultureInfo.InvariantCulture);
                case 2: return ((float)(r.NextDouble() * 200 - 100)).ToString("0.#####", CultureInfo.InvariantCulture);
                case 3: return r.Next(-20, 200).ToString(CultureInfo.InvariantCulture);
                default: return (r.NextDouble() * 30 - 15).ToString("F" + r.Next(0, 9), CultureInfo.InvariantCulture);
            }
        }
        private static string RutaTx(Random r)
        {
            string s = "/m/" + "Ñandú,Álbum | raro,disco Uno,DISCO uno,Ótro".Split(',')[r.Next(5)] + "/" + r.Next(60) + (r.Next(2) == 0 ? " canción.mp3" : " CANCIÓN.mp3");
            return r.Next(40) == 0 ? "" : r.Next(60) == 0 ? "a" : s;
        }
        private static string RenglonTx(Random r, int tabla)
        {
            StringBuilder b = new StringBuilder();
            if (r.Next(50) == 0) return new string[] { "", "|", "||", "|x", "1|", "sin barra", "#", "\0", "a\0b|c" }[r.Next(9)];
            if (tabla == 0) { b.Append(NumeroTx(r)); if (r.Next(3) != 0) b.Append('|').Append(NumeroTx(r)); b.Append('|').Append(RutaTx(r)); }
            else if (tabla == 4) b.Append(NumeroTx(r)).Append('|').Append(RutaTx(r));
            else if (tabla == 1)
            {
                int n = r.Next(6) == 0 ? r.Next(1, 15) : r.Next(8, 13);
                for (int i = 0; i < n; i++) b.Append(i > 0 ? ";" : "").Append(r.Next(25) == 0 ? NumeroTx(r) : (r.NextDouble() * 6 - 3).ToString("0.####", CultureInfo.InvariantCulture));
                b.Append('|').Append(RutaTx(r));
            }
            else
            {
                Func<double, double, string> f = (x, y) => r.Next(60) == 0 ? NumeroTx(r) : (x + (y - x) * r.NextDouble()).ToString("0.###", CultureInfo.InvariantCulture);
                int alg = r.Next(12) == 0 ? r.Next(0, 10) : 7;
                b.Append(r.Next(80) == 0 ? "x" : alg.ToString()).Append('|').Append(r.Next(20) == 0 ? "muda" : f(-30, -5)).Append('|').Append(r.Next(1, 3)).Append('|').Append(r.Next(0, 3000));
                if (alg >= 2) { string pk = f(-5, 0); b.Append('|').Append(pk).Append('|').Append(r.Next(9) == 0 ? pk : f(-9, -4)); }
                if (alg >= 3) b.Append(r.Next(3) == 0 ? "|0.5|170|60|70|180" : r.Next(9) == 0 ? "|" + f(0, 9) + "|" + f(0, 200) + "|-|-|180" : "|0|180|-|-|180");
                if (alg >= 4) b.Append('|').Append(r.Next(5) == 0 ? "-" : f(0, 20));
                if (alg >= 5) b.Append('|').Append(f(-20, -9));
                if (alg >= 6) b.Append(r.Next(4) == 0 ? "|-|-" : "|" + f(0, 5) + "|" + f(100, 180)).Append(r.Next(3) == 0 ? "|60|" + f(3, 30) : r.Next(20) == 0 ? "|55|3" : r.Next(20) == 0 ? "|-|3" : "|-|-");
                if (alg >= 7) b.Append('|').Append(r.Next(2) == 0 ? "-" : f(1, 30)).Append('|').Append(r.Next(40) == 0 ? "-1" : r.Next(0, 90).ToString());
                b.Append('|').Append(RutaTx(r));
            }
            return b.ToString();
        }
        private static string TablaTx(Random r, int tabla, int renglones)
        {
            StringBuilder b = new StringBuilder();
            if (tabla == 7) b.Append(r.Next(12) == 0 ? "ROCOLA-SONORIDAD v2" : IntegCabecera).Append(r.Next(2) == 0 ? "\r\n" : "\n");
            for (int i = 0; i < renglones; i++) { b.Append(RenglonTx(r, tabla)); int c = r.Next(30); b.Append(c == 0 ? "\r" : c < 15 ? "\r\n" : "\n"); }
            if (r.Next(4) == 0) b.Append(RenglonTx(r, tabla));   // (acaba a medias)
            return b.ToString();
        }

        internal static int RocolaOsPruebaTablasXp(string[] a)
        {
            buenasTx = malasTx = 0;
            Random r = new Random(60);
            long mirados = 0, distintos = 0; string cual = null;
            for (int i = 0; i < 4000000; i++)
            {
                string t = i < RarosTx.Length ? RarosTx[i] : i % 3 == 0 ? NumeroTx(r) : r.Next(2) == 0 ? (r.Next(-99999999, 99999999) / Math.Pow(10, r.Next(0, 9))).ToString("F" + r.Next(0, 11), CultureInfo.InvariantCulture)
                    : (r.Next(2) == 0 ? "-" : "") + r.Next(0, 20000) + "." + r.Next(0, 20000).ToString(new string('0', r.Next(1, 6)));
                float x, y; bool p = float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out x), q = RocolaOsNumeros.Flota(t, out y);
                mirados++; if (p != q || p && !Bits(x, y)) { distintos++; cual = cual ?? t; }
            }
            VeTx(distintos == 0, "el lector de numeros da el mismo bit que float.TryParse en " + mirados + " textos (" + distintos + " distintos" + (cual != null ? ", «" + cual + "»" : "") + ")");
            string d = Path.Combine(Path.GetTempPath(), "tablasxp-" + Environment.ProcessId); Directory.CreateDirectory(d);
            try
            {
                string[] n = { "v.txt", "e.txt", null, null, "d.txt", "i.txt", "s.txt", "n.txt" }, rutas = new string[8];
                for (int i = 0; i < 8; i++) rutas[i] = n[i] == null ? null : Path.Combine(d, n[i]);
                int mal = 0, filas = 0; string que = null; double ms; long pide;
                for (int v = 0; v < 300; v++)
                {
                    foreach (int t in new[] { 0, 1, 4, 7 })
                    {
                        File.Delete(rutas[t]); File.Delete(rutas[t] + ".bak");
                        if (r.Next(25) == 0) { if (t == 7 && r.Next(2) == 0) File.WriteAllText(rutas[t] + ".bak", TablaTx(r, t, 30)); continue; }   // (falta; la sonoridad, a veces con su copia)
                        File.WriteAllText(rutas[t], r.Next(30) == 0 ? "" : TablaTx(r, t, r.Next(1, 400)), new UTF8Encoding(r.Next(4) == 0));   // (con y sin la marca del principio)
                    }
                    StartupData antes = LeeTx(rutas, true, out ms, out pide), ahora = LeeTx(rutas, false, out ms, out pide);
                    filas += antes.Loud.Count + antes.Eq.Count + antes.Fast.Count + antes.Integ.Count;
                    string dif = DistintosTx(antes, ahora);
                    if (dif != null) { mal++; que = que ?? "vuelta " + v + ", " + dif; }
                }
                VeTx(mal == 0 && filas > 20000, "300 juegos de tablas con renglones raros (" + filas + " canciones en total): igual en todo" + (que != null ? "; MAL en " + mal + ": " + que : ""));
            }
            finally { try { Directory.Delete(d, true); } catch { } }
            if (a.Length > 0)
            {
                string[] de = { "rocola_volumen.txt", "rocola_eq.txt", null, null, "rocola_duracion.txt", "rocola_incompatibles.txt", "rocola_stats.txt", "rocola_sonoridad.txt" };
                for (int i = 0; i < 8; i++) if (de[i] != null) de[i] = Path.Combine(a[0], de[i]);
                double ms; long pide; StartupData antes = null, ahora = null;
                for (int v = 0; v < 3; v++)
                    foreach (bool viejo in new[] { true, false })
                    {
                        int g0 = GC.CollectionCount(0), g2 = GC.CollectionCount(2); TimeSpan p0 = GC.GetTotalPauseDuration();
                        StartupData x = LeeTx(de, viejo, out ms, out pide);
                        Console.WriteLine("  " + (viejo ? "el de siempre" : "el nuevo     ") + "  " + ms.ToString("0") + " ms, " + (pide / 1048576.0).ToString("0.0") + " MB pedidos, " + (GC.CollectionCount(0) - g0) + " limpiezas ("
                            + (GC.CollectionCount(2) - g2) + " grandes), " + (GC.GetTotalPauseDuration() - p0).TotalMilliseconds.ToString("0") + " ms parado");
                        if (viejo) antes = x; else ahora = x;
                    }
                string dif = DistintosTx(antes, ahora);
                VeTx(dif == null, "las tablas de " + a[0] + " (" + antes.Loud.Count + " volumen, " + antes.Eq.Count + " tono, " + antes.Fast.Count + " duracion, " + antes.Integ.Count + " sonoridad): igual en todo" + (dif != null ? "; MAL: " + dif : ""));
            }
            Console.WriteLine("tablas-xp: " + buenasTx + " bien, " + malasTx + " mal");
            return malasTx == 0 ? 0 : 1;
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaTablasXp() { RocolaOsOrdenes.Si("--prueba-tablas-xp", RocolaOsPruebaTablasXp); }
    }
}
