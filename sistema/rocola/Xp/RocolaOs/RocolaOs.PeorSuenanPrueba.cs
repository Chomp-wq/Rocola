// `rocola-xp --prueba-peor-suenan` (la 59, dueno-f3-14): las 6 que peor suenan, guardando solo las mejores, son las mismas y en el mismo orden
// que ordenandolas todas. Con 20 000 fichas inventadas; dice cuanto tarda.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPeorPrueba() { RocolaOsOrdenes.Si("--prueba-peor-suenan", RocolaOsPeorPrueba); }

        private static int RocolaOsPeorPrueba(string[] a)
        {
            Random az = new Random(59);
            List<RocolaOsFicha> fichas = new List<RocolaOsFicha>();
            Dictionary<string, int> veces = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < 20000; i++)
            {
                RocolaOsFicha f = new RocolaOsFicha { Ruta = "/m/c" + i + ".mp3", Cortada = az.Next(4) == 0, CorteHz = az.Next(3) == 0 ? 14000 + az.Next(3000) : 0, CrcMusica = az.Next(2) };
                fichas.Add(f);
                if (az.Next(3) == 0) veces[f.Ruta] = az.Next(1, 6);
            }
            fichas.Add(null);
            List<KeyValuePair<RocolaOsFicha, int>> todas = new List<KeyValuePair<RocolaOsFicha, int>>();
            foreach (RocolaOsFicha f in fichas) if (f != null && f.Defecto > 0) { int v; veces.TryGetValue(f.Ruta, out v); todas.Add(new KeyValuePair<RocolaOsFicha, int>(f, v)); }
            todas.Sort((x, y) => { int r = (Math.Max(1, y.Value) * y.Key.Defecto).CompareTo(Math.Max(1, x.Value) * x.Key.Defecto); return r != 0 ? r : string.Compare(x.Key.Ruta, y.Key.Ruta, StringComparison.OrdinalIgnoreCase); });
            int mal = 0;
            foreach (int n in new[] { 0, 1, 6, 40, 100000 })
            {
                Stopwatch sw = Stopwatch.StartNew();
                List<KeyValuePair<RocolaOsFicha, int>> l = RocolaOsPeorSuenan(fichas, veces, n);
                double ms = sw.Elapsed.TotalMilliseconds;
                bool ok = l.Count == Math.Min(n, todas.Count);
                for (int i = 0; ok && i < l.Count; i++) ok = l[i].Key == todas[i].Key && l[i].Value == todas[i].Value;
                Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "las " + n + " primeras, iguales que ordenando las " + todas.Count + " (" + ms.ToString("0.0") + " ms)");
                if (!ok) mal++;
                if (n == 100000) break;
            }
            Console.WriteLine("\nresumen: " + (5 - mal) + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
