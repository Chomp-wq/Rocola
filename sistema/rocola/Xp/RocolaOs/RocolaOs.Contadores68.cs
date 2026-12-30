// (la 68) LA VERDAD DEL PROCESADOR DEL BAR: lo que ninguna maquina de prueba dice. A ratos (30 s de cada 5 minutos) se le pide al nucleo (perf_event_open) que cuente
// en los seis hilos que mas gastan: ciclos, instrucciones, lo que no estaba en la L1 y lo que no estaba en la L2. Cada hora, un renglon:
//   procesador por dentro: RocolaOs:medida 1,12 instrucciones por ciclo, L1 21,3 y L2 3,8 fallos por mil; ...
// Solo APUNTAR. Sin programas nuevos; si el nucleo o el procesador no dejan, no dice nada (y no lo vuelve a intentar). `rocola-xp --prueba-contadores68`
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Rocola
{
    internal static unsafe class RocolaOsContadores68
    {
        [DllImport("libc", EntryPoint = "syscall", SetLastError = true)] private static extern long Abre(long numero, byte* atributos, long hilo, long nucleo, long grupo, long banderas);
        [DllImport("libc", EntryPoint = "read")] private static extern nint Lee(int fd, long* donde, nint bytes);
        [DllImport("libc", EntryPoint = "close")] private static extern int Cierra(int fd);
        private const int Cada = 10, Hilos = 6, N = 5;   // (una foto es cada 30 s)
        private sealed class Uno { internal string Nombre; internal readonly int[] Fd = new int[N]; }
        private static readonly List<Uno> abiertos = new List<Uno>();
        private static readonly Dictionary<string, double[]> suma = new Dictionary<string, double[]>(StringComparer.Ordinal);
        private static Dictionary<string, long> antes = new Dictionary<string, long>(StringComparer.Ordinal);
        private static int vuelta; private static bool no;
        private static bool sinContar, dicho;   // abrieron pero no llegaron a contar: se dice una sola vez
        internal static bool Programa;   // (la prueba: los contadores del nucleo, que hay en cualquier maquina, en vez de los del procesador)
        // ciclos, instrucciones, L1 de datos mala (leer), L2 pedida, L2 mala. En el A4 (familia 15h) caben los cinco a la vez: tres en los contadores 0 a 2 y dos en los demas
        private static readonly uint[] tipo = { 0, 0, 3, 0, 0 }; private static readonly ulong[] cual = { 0, 1, 0 | (1UL << 16), 2, 3 };
        private static int Un(int i, long hilo, int grupo)
        {
            byte* a = stackalloc byte[64]; new Span<byte>(a, 64).Clear();   // perf_event_attr, la primera version (64 bytes: la entienden todos los nucleos)
            *(uint*)a = Programa ? 1u : tipo[i]; *(uint*)(a + 4) = 64; *(ulong*)(a + 8) = Programa ? (ulong)(i + 1) : cual[i];
            *(ulong*)(a + 32) = 1 | 2 | 8;   // cuanto estuvo puesto, cuanto conto, y el grupo entero de una lectura
            *(ulong*)(a + 40) = grupo < 0 ? 1UL << 7 : 0;   // (sin lo de nadie)
            return (int)Abre(298, a, hilo, -1, grupo, 8);   // 298 = perf_event_open en x86-64; 8 = se cierra al abrir otro programa
        }
        // lo que dice que aqui no se puede (ni ahora ni luego): sin permiso, sin contadores, sin la llamada. Otra cosa (el hilo ya se murio, sin descriptores,
        // contador ocupado) es cosa de esta vez
        private static bool NoSePuede(int e) { return e == 1 || e == 2 || e == 13 || e == 19 || e == 22 || e == 38 || e == 95; }
        private static bool Pon(string nombre, long hilo)
        {
            Uno u = new Uno { Nombre = nombre };
            for (int i = 0; i < N; i++)
            {
                u.Fd[i] = Un(i, hilo, i == 0 ? -1 : u.Fd[0]);
                if (u.Fd[i] < 0) { if (NoSePuede(Marshal.GetLastPInvokeError())) no = true; for (int j = 0; j < i; j++) Cierra(u.Fd[j]); return false; }
            }
            abiertos.Add(u); return true;
        }
        private static void Quita()
        {
            long* v = stackalloc long[3 + N];
            bool conto = false;
            foreach (Uno u in abiertos)
            {
                if (Lee(u.Fd[0], v, 8 * (3 + N)) == 8 * (3 + N) && v[0] == N && v[2] > 0)
                {
                    conto = true;
                    double por = v[1] > v[2] ? (double)v[1] / v[2] : 1.0; double[] s;
                    if (!suma.TryGetValue(u.Nombre, out s)) suma[u.Nombre] = s = new double[N];
                    for (int i = 0; i < N; i++) s[i] += v[3 + i] * por;
                }
                for (int i = N - 1; i >= 0; i--) Cierra(u.Fd[i]);
            }
            if (abiertos.Count > 0 && !conto) sinContar = true;
            abiertos.Clear();
        }
        // una foto (cada 30 s, con los «stat» de los hilos ya leidos)
        internal static void Foto(List<KeyValuePair<string, string>> hilos)
        {
            if (no) return;
            try
            {
                if (abiertos.Count > 0) Quita();
                int v = vuelta++ % Cada;
                if (v < Cada - 2) return;
                Dictionary<string, long> ya = new Dictionary<string, long>(hilos.Count, StringComparer.Ordinal); List<KeyValuePair<long, KeyValuePair<string, string>>> l = new List<KeyValuePair<long, KeyValuePair<string, string>>>();
                foreach (KeyValuePair<string, string> h in hilos)
                {
                    string n; long t, a; if (!UsoDelProcesador.Hilo(h.Value, out n, out t)) continue;
                    ya[h.Key] = t; if (antes.TryGetValue(h.Key, out a) && t > a) l.Add(new KeyValuePair<long, KeyValuePair<string, string>>(t - a, new KeyValuePair<string, string>(n, h.Key)));
                }
                antes = ya; if (v != Cada - 1) return;   // (la de antes solo apunta de donde se parte)
                l.Sort((x, y) => y.Key.CompareTo(x.Key));
                for (int i = 0; i < l.Count && i < Hilos; i++)
                {
                    string ruta = l[i].Value.Value; long hilo;
                    if (!long.TryParse(ruta.AsSpan(ruta.LastIndexOf('/') + 1), NumberStyles.None, CultureInfo.InvariantCulture, out hilo)) continue;
                    Pon(l[i].Value.Key, hilo);
                    if (no) { Quita(); sinContar = false; return; }   // aqui no se puede: callado y sin insistir (y se cierran los que ya habian abierto)
                }
            }
            catch { no = true; }
        }
        // el renglon de la hora (null: nada que decir)
        internal static string Texto()
        {
            if (suma.Count == 0)
            {
                if (!sinContar || dicho) return null;
                dicho = true; return "los contadores del procesador abrieron pero no llegaron a contar";
            }
            List<KeyValuePair<string, double[]>> l = new List<KeyValuePair<string, double[]>>(suma); suma.Clear();
            l.Sort((x, y) => y.Value[0].CompareTo(x.Value[0]));
            StringBuilder sb = new StringBuilder(); CultureInfo c = CultureInfo.InvariantCulture;
            foreach (KeyValuePair<string, double[]> x in l)
            {
                double[] s = x.Value; if (!(s[0] > 0 && s[1] > 0) || sb.Length > 700) continue;
                sb.Append(sb.Length > 0 ? "; " : "").Append(x.Key).AppendFormat(c, " {0:0.00} instrucciones por ciclo, por cada mil: {1:0.0} fuera de la L1, {2:0.0} pedidas a la L2, {3:0.00} a la memoria", s[1] / s[0], 1000 * s[2] / s[1], 1000 * s[3] / s[1], 1000 * s[4] / s[1]);
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-contadores68", Corre); }
        private static List<KeyValuePair<string, string>> DeVerdad()
        {
            List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            foreach (string h in System.IO.Directory.GetDirectories("/proc/self/task")) { string s = null; try { s = System.IO.File.ReadAllText(h + "/stat"); } catch { } l.Add(new KeyValuePair<string, string>(h, s)); }
            return l;
        }
        private static int Corre(string[] args)
        {
            bool sigue = true; System.Threading.Thread t = new System.Threading.Thread(() => { double x = 1; while (System.Threading.Volatile.Read(ref sigue)) { x = Math.Sqrt(x + 1); if (x < 0) Console.WriteLine(x); } }) { Name = "gasta", IsBackground = true };
            t.Start();
            for (int m = 0; m < 2; m++)
            {
                Programa = m == 1; no = false; vuelta = Cada - 2; antes.Clear();
                Foto(DeVerdad()); System.Threading.Thread.Sleep(300); long b0 = GC.GetAllocatedBytesForCurrentThread(); long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                Foto(DeVerdad()); double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; int puestos = abiertos.Count; System.Threading.Thread.Sleep(500);
                Foto(DeVerdad());
                string s = Texto(); Console.WriteLine((Programa ? "con los del nucleo" : "con los del procesador") + ": " + puestos + " hilos, abrir " + ms.ToString("0.00", CultureInfo.InvariantCulture) + " ms, " + (no ? "no se puede: callado" : "se puede") + "; renglon: " + (s ?? "(ninguno)"));
            }
            System.Threading.Volatile.Write(ref sigue, false);
            return 0;
        }
    }
}
