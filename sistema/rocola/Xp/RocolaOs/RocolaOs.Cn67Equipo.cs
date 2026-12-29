// (la 67, sistema-3) EN QUE SE VA LO QUE LA BITACORA NO DECIA. Solo APUNTAR: cada hora, un renglon mas junto al de «procesador en la ultima hora»:
// los 5 procesos (que no son la rocola) que mas gastaron, y siempre kswapd0, kcompactd0, soloist y rocola-letra; lo que gastaron los programas que la rocola abrio
// y ya se cerraron (rocola-letra vive unos segundos: entre dos fotos no se ve); sistema e interrupciones aparte; y los fallos de pagina que fueron al disco del
// hilo de la pantalla y del motor del sonido. Se lee /proc una vez por hora. DE LOS PROCESOS SOLO EL NOMBRE, NUNCA sus ordenes (pueden llevar llaves).
// `rocola-xp --prueba-equipo-hora` comprueba las cuentas.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    // las cuentas, sin archivos (la prueba les da los textos)
    internal sealed class OtrosProcesos
    {
        internal struct Dato { internal string Nombre; internal long Padre, Majflt, Tics, Hijos, Nacio; }
        // un «stat» de /proc: nombre (entre parentesis, puede traer espacios), padre, fallos mayores (12), utime+stime (14, 15), de sus hijos cerrados (16, 17) y cuando nacio (22)
        internal static bool Lee(string stat, out Dato d)
        {
            d = default;
            int a = stat != null ? stat.IndexOf('(') : -1, b = stat != null ? stat.LastIndexOf(')') : -1;
            if (a < 0 || b < a) return false;
            string[] c = stat.Substring(b + 1).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            long u, s, cu, cs;
            if (c.Length < 20 || !long.TryParse(c[1], out d.Padre) || !long.TryParse(c[9], out d.Majflt) || !long.TryParse(c[11], out u) || !long.TryParse(c[12], out s)
                || !long.TryParse(c[13], out cu) || !long.TryParse(c[14], out cs) || !long.TryParse(c[19], out d.Nacio)) return false;
            d.Tics = u + s; d.Hijos = cu + cs; d.Nombre = stat.Substring(a + 1, b - a - 1);
            return true;
        }
        // [0] todo, [1] sistema, [2] irq, [3] softirq (tics), del renglon «cpu » de /proc/stat
        internal static long[] Nucleo(string stat)
        {
            long[] e = UsoDelProcesador.Equipo(stat);
            if (e == null) return null;
            int fin = stat.IndexOf('\n');
            string[] p = (fin > 0 ? stat.Substring(0, fin) : stat).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            long sis = 0, irq = 0, soft = 0;
            if (p.Length > 7) { long.TryParse(p[3], out sis); long.TryParse(p[6], out irq); long.TryParse(p[7], out soft); }
            return new long[] { e[0], sis, irq, soft };
        }
        private static bool Siempre(string n) { return n == "kswapd0" || n == "kcompactd0" || n == "rocola-letra" || n.Contains("soloist", StringComparison.Ordinal); }

        private Dictionary<long, Dato> antes;
        private long[] nucleo0;
        private long hijos0, pantalla0, sonido0;

        // una foto de todo: 'procesos' = pid -> su stat; 'yo' = el pid de la rocola; 'hilos' = tid -> stat (los de la rocola). Devuelve el renglon de lo que paso
        // desde la foto anterior, o null en la primera
        internal string Foto(string statEquipo, IEnumerable<KeyValuePair<long, string>> procesos, long yo, IEnumerable<KeyValuePair<long, string>> hilos)
        {
            Dictionary<long, Dato> ahora = new Dictionary<long, Dato>();
            foreach (KeyValuePair<long, string> x in procesos) { Dato d; if (Lee(x.Value, out d)) ahora[x.Key] = d; }
            long pantalla = 0, sonido = 0;
            foreach (KeyValuePair<long, string> x in hilos) { Dato d; if (!Lee(x.Value, out d)) continue; if (x.Key == yo) pantalla = d.Majflt; else if (d.Nombre == "sonido-motor") sonido = d.Majflt; }
            Dato mio; ahora.TryGetValue(yo, out mio);
            long[] n = Nucleo(statEquipo);
            string texto = null;
            if (antes != null && n != null && nucleo0 != null && n[0] > nucleo0[0])
            {
                double todo = n[0] - nucleo0[0];
                Dictionary<string, long> porNombre = new Dictionary<string, long>(StringComparer.Ordinal);
                foreach (KeyValuePair<long, Dato> x in ahora)
                {
                    if (x.Key == yo) continue;
                    Dato a; long gasto = x.Value.Tics - (antes.TryGetValue(x.Key, out a) && a.Nacio == x.Value.Nacio ? a.Tics : 0);   // (un pid reusado cuenta entero)
                    if (gasto < 0) continue;
                    long s; porNombre.TryGetValue(x.Value.Nombre, out s); porNombre[x.Value.Nombre] = s + gasto;
                }
                // los hijos cerrados en la hora; a los que ya estaban en la foto anterior se les quita lo que ya se habia contado
                long cerrados = mio.Hijos - hijos0;
                foreach (KeyValuePair<long, Dato> x in antes)
                {
                    Dato d;
                    if (x.Value.Padre == yo && !(ahora.TryGetValue(x.Key, out d) && d.Nacio == x.Value.Nacio)) cerrados -= x.Value.Tics + x.Value.Hijos;
                }
                List<KeyValuePair<string, long>> l = new List<KeyValuePair<string, long>>(porNombre);
                l.Sort((x, y) => y.Value != x.Value ? y.Value.CompareTo(x.Value) : string.CompareOrdinal(x.Key, y.Key));
                StringBuilder sb = new StringBuilder("los demas procesos (% de todo el equipo): ");
                int puestos = 0;
                for (int i = 0; i < l.Count; i++)
                {
                    bool mayor = i < 5 && 100.0 * l[i].Value / todo >= 0.05;
                    if (!mayor && !Siempre(l[i].Key)) continue;
                    sb.Append(puestos++ > 0 ? ", " : "").Append(l[i].Key).Append(' ').Append(P(l[i].Value, todo));
                }
                if (puestos == 0) sb.Append("ninguno");
                sb.Append("; los que la rocola abrio y ya cerro (rocola-letra sobre todo) ").Append(P(Math.Max(0, cerrados), todo))
                  .Append("; nucleo: sistema ").Append(P(n[1] - nucleo0[1], todo)).Append(", irq ").Append(P(n[2] - nucleo0[2], todo)).Append(", softirq ").Append(P(n[3] - nucleo0[3], todo))
                  .Append("; fallos de pagina que esperaron al disco: pantalla ").Append(Math.Max(0, pantalla - pantalla0)).Append(", motor del sonido ").Append(Math.Max(0, sonido - sonido0));
                texto = sb.ToString();
            }
            antes = ahora; nucleo0 = n; hijos0 = mio.Hijos; pantalla0 = pantalla; sonido0 = sonido;
            return texto;
        }
        private static string P(long tics, double todo) { return (100.0 * tics / todo).ToString("0.0", CultureInfo.InvariantCulture); }
    }

    internal static partial class SalidaNueva
    {
        private static readonly OtrosProcesos otros = new OtrosProcesos();
        private static IEnumerable<KeyValuePair<long, string>> StatDeCarpetas(string de)
        {
            string[] cs;
            try { cs = Directory.GetDirectories(de); } catch { yield break; }
            foreach (string c in cs)
            {
                long id;
                if (long.TryParse(Path.GetFileName(c), NumberStyles.None, CultureInfo.InvariantCulture, out id)) yield return new KeyValuePair<long, string>(id, Proc(c + "/stat"));
            }
        }
        // cada hora (y una vez al principio, para tener con que restar)
        internal static string FotoDelEquipo()
        {
            lock (otros) return otros.Foto(Proc("/proc/stat"), StatDeCarpetas("/proc"), Environment.ProcessId, StatDeCarpetas("/proc/self/task"));
        }
    }

    internal static class RocolaOsPruebaEquipoHora
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-equipo-hora", Corre); }
        private static KeyValuePair<long, string> S(long pid, string nombre, long padre, long majflt, long tics, long hijos, long nacio)
        {
            return new KeyValuePair<long, string>(pid, pid + " (" + nombre + ") S " + padre + " 1 1 0 -1 0 10 0 " + majflt + " 0 " + tics + " 0 " + hijos + " 0 20 0 1 0 " + nacio + " 0 0");
        }
        private static int Corre(string[] a)
        {
            int mal = 0;
            Action<bool, string> es = (ok, que) => { if (!ok) mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); };
            OtrosProcesos.Dato d;
            es(OtrosProcesos.Lee(S(7, "un (nombre) raro", 3, 4, 5, 6, 7).Value, out d) && d.Nombre == "un (nombre) raro" && d.Padre == 3 && d.Majflt == 4 && d.Tics == 5 && d.Hijos == 6 && d.Nacio == 7, "un stat");
            es(!OtrosProcesos.Lee("roto", out d) && !OtrosProcesos.Lee(null, out d), "uno que ya se fue no truena");
            OtrosProcesos o = new OtrosProcesos();
            es(o.Foto("cpu  0 0 0 0 0 0 0 0\n", new[] { S(10, "rocola-xp", 1, 0, 100, 50, 1), S(20, "kswapd0", 2, 0, 10, 0, 1), S(30, "soloist", 10, 0, 40, 0, 2), S(31, "viejo", 10, 0, 100, 0, 2), S(40, "reusado", 1, 0, 500, 0, 3) },
                10, new[] { S(10, "rocola-xp", 1, 2, 0, 0, 1), S(11, "sonido-motor", 1, 1, 0, 0, 1) }) == null, "la primera foto no dice nada");
            // en la hora: 1000 tics; soloist gasta 30, «viejo» (hijo) se cierra con 120 en total, nace y muere una letra de 60 (solo en los hijos de la rocola), el 40 se reusa
            string t = o.Foto("cpu  100 0 200 700 0 10 20 0\n", new[] { S(10, "rocola-xp", 1, 0, 300, 230, 1), S(20, "kswapd0", 2, 0, 10, 0, 1), S(30, "soloist", 10, 0, 70, 0, 2), S(40, "otro", 1, 0, 25, 0, 99) },
                10, new[] { S(10, "rocola-xp", 1, 7, 0, 0, 1), S(11, "sonido-motor", 1, 1, 0, 0, 1) });
            es(t != null && t.StartsWith("los demas procesos (% de todo el equipo): soloist 2.9, otro 2.4, kswapd0 0.0;", StringComparison.Ordinal), "cada proceso lo suyo, un pid reusado entero y kswapd0 siempre: " + t);
            es(t.Contains("ya cerro (rocola-letra sobre todo) 7.8", StringComparison.Ordinal), "los hijos cerrados: 180 tics menos los 100 ya contados del viejo (80 de 1030)");
            es(t.Contains("sistema 19.4, irq 1.0, softirq 1.9", StringComparison.Ordinal), "sistema e interrupciones");
            es(t.EndsWith("pantalla 5, motor del sonido 0", StringComparison.Ordinal), "los fallos de pagina de los dos hilos");
            // de verdad, en esta maquina
            SalidaNueva.FotoDelEquipo();
            long fin = Environment.TickCount64 + 300; while (Environment.TickCount64 < fin) { }
            string v = SalidaNueva.FotoDelEquipo();
            es(v != null && v.Contains("softirq", StringComparison.Ordinal), "de verdad: " + v);
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "HAY FALLOS: " + mal);
            return mal == 0 ? 0 : 1;
        }
    }
}
