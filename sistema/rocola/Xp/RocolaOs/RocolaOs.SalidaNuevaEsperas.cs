// POR QUE SE TARDA UNA LIMPIEZA DE MEMORIA (la 59, rendimiento): solo APUNTAR; nada cambia en como corre la rocola. Cuando el motor del sonido
// se tarda, se apuntan los hilos que mas esperaron procesador desde la foto anterior (cada 30 s, /proc/self/task/N/schedstat) y lo que el nucleo
// anduvo buscando memoria; y cada hora, las pausas de la limpieza y esas cuentas del nucleo (/proc/vmstat y /proc/pressure/memory).
// La clave nice_fondo (10 de fabrica desde la 67) deja comparar noches con otra prioridad. `rocola-xp --prueba-esperas` comprueba las cuentas.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static partial class SalidaNueva
    {
        private static Dictionary<string, long> esperasFoto;   // hilo -> ns esperando procesador, en la foto de cada 30 s
        private static long[] nucleoHora;                      // las cuentas del nucleo de la ultima hora apuntada
        private static readonly string[] NombresNucleo = { "esperas por memoria", "paginas buscadas a la fuerza", "compactaciones", "paginas de archivos releidas (de todo el equipo: musica, discos, tablas)", "ms con lo que corria parado por memoria", "ms con algo esperando memoria" };

        // (con los textos que se le den: la prueba) las seis cuentas; 0 lo que no este
        internal static long[] CuentasDelNucleo(string vmstat, string presion)
        {
            long[] c = new long[6];
            foreach (string l in (vmstat ?? "").Split('\n'))
            {
                int i = l.IndexOf(' '); long v;
                if (i <= 0 || !long.TryParse(l.AsSpan(i + 1).Trim(), out v)) continue;
                string k = l.Substring(0, i);
                if (k.StartsWith("allocstall", StringComparison.Ordinal)) c[0] += v;
                else if (k.StartsWith("pgscan_direct", StringComparison.Ordinal) && k != "pgscan_direct_throttle") c[1] += v;
                else if (k == "compact_stall") c[2] += v;
                else if (k == "workingset_refault_file") c[3] += v;
            }
            foreach (string l in (presion ?? "").Split('\n'))
            {
                int i = l.IndexOf("total=", StringComparison.Ordinal); long us;
                if (i <= 0 || !long.TryParse(l.AsSpan(i + 6).Trim(), out us)) continue;
                if (l.StartsWith("full ", StringComparison.Ordinal)) c[4] = us / 1000;
                else if (l.StartsWith("some ", StringComparison.Ordinal)) c[5] = us / 1000;   // (la 67) «full» es todo lo que CORRIA; con «some» se ve cuanto esperaba alguno
            }
            return c;
        }
        internal static string RestaDelNucleo(long[] antes, long[] ahora)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < ahora.Length; i++) sb.Append(i > 0 ? ", " : "").Append(Math.Max(0, ahora[i] - antes[i])).Append(' ').Append(NombresNucleo[i]);
            return sb.ToString();
        }
        // (la 64) sin File.ReadAllText: pedia ~15 KB por archivo, y aqui se lee el de cada hilo cada 30 s (lo mismo que la 59 quito de la mirada de la limpieza).
        // Basta con los primeros 16 KB: los «stat» son de un renglon, el «cpu » de /proc/stat es el primero y vmstat cabe entero.
        private static string Proc(string r)
        {
            try
            {
                using (Microsoft.Win32.SafeHandles.SafeFileHandle h = File.OpenHandle(r))
                {
                    Span<byte> b = stackalloc byte[16384];
                    int n = 0, k;
                    while (n < b.Length && (k = RandomAccess.Read(h, b.Slice(n), n)) > 0) n += k;
                    return Encoding.UTF8.GetString(b.Slice(0, n));
                }
            }
            catch { return null; }
        }
        private static long[] CuentasDelNucleoYa() { return CuentasDelNucleo(Proc("/proc/vmstat"), Proc("/proc/pressure/memory")); }

        // el segundo numero de un renglon separado por espacios sueltos
        internal static bool SegundoNumero(string s, out long v)
        {
            v = 0;
            int a = s != null ? s.IndexOf(' ') : -1;
            if (a < 0) return false;
            int b = s.IndexOf(' ', a + 1);
            return long.TryParse(b < 0 ? s.AsSpan(a + 1) : s.AsSpan(a + 1, b - a - 1), out v);
        }
        private static Dictionary<string, long> FotoDeEsperas()
        {
            Dictionary<string, long> d = new Dictionary<string, long>(StringComparer.Ordinal);
            string[] hs;
            try { hs = Directory.GetDirectories("/proc/self/task"); } catch { return d; }
            foreach (string h in hs)
            {
                long v;   // (la 65: sin partir el renglon en pedazos)
                if (SegundoNumero(Proc(h + "/schedstat"), out v)) d[h] = v;
            }
            return d;
        }
        // los 3 hilos que mas esperaron entre las dos fotos, con su nombre y su nice
        internal static string LosQueMasEsperaron(Dictionary<string, long> antes, Dictionary<string, long> ahora)
        {
            List<KeyValuePair<string, long>> l = new List<KeyValuePair<string, long>>();
            foreach (KeyValuePair<string, long> h in ahora)
            {
                long a; antes.TryGetValue(h.Key, out a);
                if (h.Value - a >= 1000000) l.Add(new KeyValuePair<string, long>(h.Key, (h.Value - a) / 1000000));
            }
            l.Sort((x, y) => y.Value.CompareTo(x.Value));
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < l.Count && i < 3; i++)
            {
                uint tid; uint.TryParse(Path.GetFileName(l[i].Key), out tid);
                int nice = PrioridadHilo.NiceDelHilo(tid);
                sb.Append(i > 0 ? ", " : "").Append((Proc(l[i].Key + "/comm") ?? "?").Trim()).Append(nice == int.MinValue ? "" : " (nice " + nice.ToString(CultureInfo.InvariantCulture) + ")").Append(' ').Append(l[i].Value).Append(" ms");
            }
            return sb.Length == 0 ? "ninguno" : sb.ToString();
        }

        // cada 30 s, en el hilo de fondo que ya mira los hilos de la limpieza
        private static void FotoDeCadaRato()
        {
            if (nucleoHora == null) { nucleoHora = CuentasDelNucleoYa(); FotoDelEquipo(); }   // (la 67: y la primera foto de los demas procesos)
            Volatile.Write(ref esperasFoto, FotoDeEsperas());
            FotoDelUso();   // (la 64) cuanto procesador se usa: RocolaOs.UsoProcesador.cs
        }
        // despues de apuntar un hueco del motor: en otro hilo, quien estaba esperando
        private static void ApuntaEsperas()
        {
            Dictionary<string, long> antes = Volatile.Read(ref esperasFoto);
            long[] n = nucleoHora;
            if (antes == null) return;
            RocolaOs.Hilo("esperas", delegate
            {
                avisos.Enqueue("de ese hueco: los hilos que mas esperaron procesador desde la foto anterior (hace 30 s o menos): " + LosQueMasEsperaron(antes, FotoDeEsperas())
                    + (n != null ? "; el nucleo desde la ultima hora apuntada: " + RestaDelNucleo(n, CuentasDelNucleoYa()) : ""));
            });
        }
        // cada hora, junto al resumen de la salida
        private static void ApuntaHora()
        {
            RocolaOs.Hilo("cada-hora", delegate
            {
                long[] a = nucleoHora, c = CuentasDelNucleoYa();
                nucleoHora = c;
                ApuntaUso();
                string demas = FotoDelEquipo();   // (la 67, RocolaOs.Cn67Equipo.cs)
                if (demas != null) avisos.Enqueue("en la ultima hora, " + demas);
                avisos.Enqueue("cada hora: la limpieza de memoria lleva " + (long)GC.GetTotalPauseDuration().TotalMilliseconds + " ms de pausas en la sesion; hueco mayor del motor "
                    + HuecoMaxMs + " ms (" + HuecoMaxGcMs + " de limpieza); el nucleo en esa hora: " + (a != null ? RestaDelNucleo(a, c) : "primera cuenta"));
            });
        }
    }

    internal static class RocolaOsPruebaEsperas
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-esperas", Corre); }
        private static int Corre(string[] a)
        {
            int mal = 0;
            Action<bool, string> es = (ok, que) => { if (!ok) mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); };
            long[] x = SalidaNueva.CuentasDelNucleo("allocstall_normal 2\nallocstall_movable 3\npgscan_direct 10\npgscan_direct_throttle 99\ncompact_stall 1\nworkingset_refault_file 7\nnr_free_pages 5\n",
                "some avg10=0.00 total=8000\nfull avg10=0.00 avg60=0.00 avg300=0.00 total=4000\n");
            es(string.Join(",", x) == "5,10,1,7,4,8", "las cuentas del nucleo: " + string.Join(",", x));
            es(string.Join(",", SalidaNueva.CuentasDelNucleo(null, null)) == "0,0,0,0,0,0", "sin archivos, ceros");
            es(SalidaNueva.RestaDelNucleo(new long[] { 1, 1, 1, 1, 1, 1 }, x).StartsWith("4 esperas por memoria, 9 paginas", StringComparison.Ordinal), "la resta");
            Dictionary<string, long> a0 = new Dictionary<string, long> { { "/proc/self/task/1", 0 }, { "/proc/self/task/2", 0 } };
            Dictionary<string, long> a1 = new Dictionary<string, long> { { "/proc/self/task/1", 5000000 }, { "/proc/self/task/2", 9000000 } };
            string s = SalidaNueva.LosQueMasEsperaron(a0, a1);
            es(s.IndexOf("9 ms", StringComparison.Ordinal) >= 0 && s.IndexOf("9 ms", StringComparison.Ordinal) < s.IndexOf("5 ms", StringComparison.Ordinal), "los que mas esperaron, primero: " + s);
            es(RocolaOs.NiceDeFondo == 10, "nice de fondo de fabrica: " + RocolaOs.NiceDeFondo);
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "HAY FALLOS: " + mal);
            return mal == 0 ? 0 : 1;
        }
    }
}
