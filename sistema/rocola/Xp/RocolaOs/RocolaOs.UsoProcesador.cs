// CUANTO PROCESADOR SE USA Y EN QUE (la 64; la bitacora de la fiesta del 24-12-2026 no lo decia y hubo que calcularlo). Solo APUNTAR: nada cambia en como
// corre la rocola. Cada 30 s, en el hilo de fondo que ya mira los hilos de la limpieza (RocolaOs.SalidaNuevaEsperas.cs), se lee /proc/stat y el «stat» de cada
// hilo; cada hora se escribe un renglon [procesador] y /run/rocola-vivo.txt lleva lo de la hora en curso. «De fondo» es lo que corre con nice (el repaso de
// medidas, las copias, la letra): cede a la pantalla y al sonido, asi que ese procesador SI esta libre para lo importante.
// `rocola-xp --prueba-uso-procesador` comprueba las cuentas.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    // las cuentas, sin archivos (la prueba les da los textos)
    internal sealed class UsoDelProcesador
    {
        // el renglon «cpu» de /proc/stat, en tics: [0] todo, [1] ocupado, [2] de lo ocupado, lo de fondo (nice); null si no se entiende
        internal static long[] Equipo(string stat)
        {
            if (stat == null || !stat.StartsWith("cpu ", StringComparison.Ordinal)) return null;
            int fin = stat.IndexOf('\n');
            string[] p = (fin > 0 ? stat.Substring(0, fin) : stat).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            long todo = 0, quieto = 0, nice = 0;
            for (int i = 1; i < p.Length && i <= 8; i++)   // user nice system idle iowait irq softirq steal (guest ya va en user)
            {
                long v; if (!long.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out v)) return null;
                todo += v; if (i == 4 || i == 5) quieto += v; if (i == 2) nice = v;
            }
            return p.Length < 6 ? null : new long[] { todo, todo - quieto, nice };
        }
        // el «stat» de un hilo o del programa: su nombre y sus tics (utime + stime); false si no se entiende. El nombre puede traer espacios y parentesis.
        internal static bool Hilo(string stat, out string nombre, out long tics)
        {
            nombre = null; tics = 0;
            int a = stat != null ? stat.IndexOf('(') : -1, b = stat != null ? stat.LastIndexOf(')') : -1;
            if (a < 0 || b < a) return false;
            // (la 65: sin partir el renglon en 50 pedazos; son ~60 hilos cada 30 s) los pedazos 12 y 13 de lo que sigue al nombre
            ReadOnlySpan<char> r = stat.AsSpan(b + 1);
            long u = 0, s = 0; int i = 0, van = 0;
            while (van < 13)
            {
                while (i < r.Length && r[i] == ' ') i++;
                if (i >= r.Length) return false;
                int j = i; while (j < r.Length && r[j] != ' ') j++;
                if (van == 11 && !long.TryParse(r.Slice(i, j - i), out u)) return false;
                if (van == 12 && !long.TryParse(r.Slice(i, j - i), out s)) return false;
                van++; i = j;
            }
            nombre = stat.Substring(a + 1, b - a - 1); tics = u + s;
            return true;
        }

        private long[] equipo0, equipoYa;
        private long programa0 = -1, programaYa = -1;
        private readonly Dictionary<string, long> visto = new Dictionary<string, long>(StringComparer.Ordinal);      // carpeta del hilo -> tics en la foto anterior
        private readonly Dictionary<string, long> deHilos = new Dictionary<string, long>(StringComparer.Ordinal);    // nombre -> tics desde que empezo la hora
        private bool primera = true;

        // una foto: 'hilos' = carpeta -> texto de su stat
        internal void Foto(string statEquipo, string statPrograma, IEnumerable<KeyValuePair<string, string>> hilos)
        {
            string n; long t;
            long[] e = Equipo(statEquipo);
            if (e != null) { if (equipo0 == null) equipo0 = e; equipoYa = e; }
            if (Hilo(statPrograma, out n, out t)) { if (programa0 < 0) programa0 = t; programaYa = t; }
            HashSet<string> vivos = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> h in hilos)
            {
                if (!Hilo(h.Value, out n, out t)) continue;
                vivos.Add(h.Key);
                long antes, suma;
                if (!visto.TryGetValue(h.Key, out antes) || antes > t) antes = primera ? t : 0;   // (un hilo nacido despues de la primera foto cuenta entero; un numero reusado, tambien)
                visto[h.Key] = t;
                if (t > antes) { deHilos.TryGetValue(n, out suma); deHilos[n] = suma + t - antes; }
            }
            if (visto.Count > vivos.Count) { List<string> fuera = new List<string>(); foreach (string k in visto.Keys) if (!vivos.Contains(k)) fuera.Add(k); foreach (string k in fuera) visto.Remove(k); }
            primera = false;
        }
        internal bool Hay { get { return equipo0 != null && equipoYa != null && equipoYa[0] > equipo0[0]; } }
        // de 0 a 100, de TODO el procesador del equipo: [0] ocupado, [1] lo de fondo, [2] la rocola
        internal double[] Cuentas()
        {
            if (!Hay) return null;
            double todo = equipoYa[0] - equipo0[0];
            return new double[] { 100.0 * (equipoYa[1] - equipo0[1]) / todo, 100.0 * (equipoYa[2] - equipo0[2]) / todo, programa0 >= 0 ? 100.0 * (programaYa - programa0) / todo : 0 };
        }
        private static string D(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        internal string Texto(int nucleos)
        {
            double[] c = Cuentas();
            if (c == null) return null;
            double todo = equipoYa[0] - equipo0[0];
            StringBuilder sb = new StringBuilder();
            sb.Append("equipo ocupado ").Append(D(c[0])).Append(" % (de ").Append(nucleos).Append(nucleos == 1 ? " nucleo" : " nucleos").Append("), de eso ").Append(D(c[1])).Append(" de fondo, que cede el paso; la rocola ").Append(D(c[2]))
              .Append(" %; sus hilos: ");
            List<KeyValuePair<string, long>> l = new List<KeyValuePair<string, long>>(deHilos);
            l.Sort((x, y) => y.Value != x.Value ? y.Value.CompareTo(x.Value) : string.CompareOrdinal(x.Key, y.Key));
            int i = 0;
            for (; i < l.Count && i < 8 && 100.0 * l[i].Value / todo >= 0.05; i++) sb.Append(i > 0 ? ", " : "").Append(l[i].Key).Append(' ').Append(D(100.0 * l[i].Value / todo));
            if (i == 0) sb.Append("ninguno");
            return sb.ToString();
        }
        internal void OtraHora() { equipo0 = equipoYa; programa0 = programaYa; deHilos.Clear(); }
    }

    internal static partial class SalidaNueva
    {
        private static readonly UsoDelProcesador uso = new UsoDelProcesador();   // (con su cerrojo: la foto y el apunte van en hilos de fondo distintos)
        private static string usoVivo;
        private static IEnumerable<KeyValuePair<string, string>> StatDeLosHilos()
        {
            string[] hs;
            try { hs = Directory.GetDirectories("/proc/self/task"); } catch { yield break; }
            foreach (string h in hs) yield return new KeyValuePair<string, string>(h, Proc(h + "/stat"));
        }
        internal static void FotoDelUso()
        {
            lock (uso)
            {
                List<KeyValuePair<string, string>> hs = new List<KeyValuePair<string, string>>(StatDeLosHilos());
                uso.Foto(Proc("/proc/stat"), Proc("/proc/self/stat"), hs);
                RocolaOsContadores68.Foto(hs);   // (la 68) lo que pasa dentro del procesador, a ratos
                double[] c = uso.Cuentas();
                if (c != null) System.Threading.Volatile.Write(ref usoVivo, string.Format(CultureInfo.InvariantCulture, "procesador=equipo:{0:0.0} de_fondo:{1:0.0} rocola:{2:0.0}\n", c[0], c[1], c[2]));
            }
        }
        // cada hora (en el hilo «cada-hora»)
        private static void ApuntaUso()
        {
            string t, den;
            lock (uso) { uso.Foto(Proc("/proc/stat"), Proc("/proc/self/stat"), StatDeLosHilos()); t = uso.Texto(Environment.ProcessorCount); uso.OtraHora(); den = RocolaOsContadores68.Texto(); }
            if (t != null) avisos.Enqueue("procesador en la ultima hora: " + t);
            if (den != null) avisos.Enqueue("procesador por dentro: " + den);
        }

        // EL AVISO FALSO DEL MARGEN (la 64): con la salida nueva el margen de XP (750 o 1000 ms) no manda en nada que suene, y el «atasco» que lo sube es el colchon
        // de la tarjeta al empezar cada cancion (unos 300 ms): el registro de errores se llenaba, 25 a 65 renglones por noche. Se sigue apuntando un fallo de la
        // salida y un atasco mas largo que el colchon; los atrasos de verdad a media cancion salen aparte («Cortes de sonido»).
        internal static bool MargenFalso(string cambios) { return Va && MargenFalsoCon(cambios, RetrasoTarjetaMs); }
        internal static bool MargenFalsoCon(string cambios, int colchon)
        {
            if (cambios == null || cambios.Contains("(fallo")) return false;
            const string marca = "(atasco de ";
            for (int i = cambios.IndexOf(marca, StringComparison.Ordinal); i >= 0; i = cambios.IndexOf(marca, i + 1, StringComparison.Ordinal))
            {
                int d = i + marca.Length, f = d, ms;
                while (f < cambios.Length && cambios[f] >= '0' && cambios[f] <= '9') f++;
                if (!int.TryParse(cambios.AsSpan(d, f - d), out ms) || ms > colchon + 100) return false;
            }
            return true;
        }
    }

    internal static class RocolaOsPruebaUsoProcesador
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-uso-procesador", Corre); RocolaOsContadores68.Registra(); }
        private static string H(string nombre, int u, int s) { return "7 (" + nombre + ") S 1 1 1 0 -1 4194560 10 0 0 0 " + u + " " + s + " 0 0 39 19 1 0 100 0 0"; }
        private static Dictionary<string, string> Hs(params string[] p) { Dictionary<string, string> d = new Dictionary<string, string>(); for (int i = 0; i < p.Length; i += 2) d[p[i]] = p[i + 1]; return d; }
        private static int Corre(string[] a)
        {
            int mal = 0, bien = 0;
            Action<bool, string> es = (ok, que) => { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); };
            long[] e = UsoDelProcesador.Equipo("cpu  100 200 50 600 20 5 25 0 0 0\ncpu0 1 2 3 4\n");
            es(e != null && e[0] == 1000 && e[1] == 380 && e[2] == 200, "el renglon del equipo: todo, ocupado y de fondo");
            es(UsoDelProcesador.Equipo(null) == null && UsoDelProcesador.Equipo("otra cosa") == null && UsoDelProcesador.Equipo("cpu  1 x 3 4 5 6") == null, "lo que no se entiende no cuenta");
            string n; long t;
            es(UsoDelProcesador.Hilo(H("medida (B) 1", 30, 12), out n, out t) && n == "medida (B) 1" && t == 42, "un hilo con espacios y parentesis en el nombre");
            es(!UsoDelProcesador.Hilo("roto", out n, out t) && !UsoDelProcesador.Hilo(null, out n, out t), "un hilo que ya se fue no truena");
            UsoDelProcesador u = new UsoDelProcesador();
            es(u.Texto(2) == null, "sin fotos no se dice nada");
            u.Foto("cpu  0 0 0 0 0 0 0 0\n", H("rocola-xp", 500, 0), Hs("/t/1", H("pantalla", 100, 0), "/t/2", H("medida", 400, 0)));
            u.Foto("cpu  100 400 100 1400 0 0 0 0\n", H("rocola-xp", 1000, 50), Hs("/t/1", H("pantalla", 200, 0), "/t/2", H("medida", 780, 20), "/t/3", H("medida", 30, 0)));
            double[] c = u.Cuentas();
            es(c != null && Math.Abs(c[0] - 30) < 1e-9 && Math.Abs(c[1] - 20) < 1e-9 && Math.Abs(c[2] - 27.5) < 1e-9, "30 % ocupado, 20 de fondo y 27,5 de la rocola");
            string s = u.Texto(2);
            es(s.Contains("medida 21.5, pantalla 5.0", StringComparison.Ordinal), "los hilos con el mismo nombre se suman, el mayor primero: " + s);
            u.OtraHora();
            es(u.Texto(2) == null, "al empezar otra hora, de cero");
            u.Foto("cpu  200 400 100 2300 0 0 0 0\n", H("rocola-xp", 1100, 50), Hs("/t/1", H("pantalla", 300, 0)));
            es(u.Texto(2).Contains("ocupado 10.0 %", StringComparison.Ordinal) && u.Texto(2).EndsWith("hilos: pantalla 10.0", StringComparison.Ordinal), "la hora siguiente cuenta solo lo suyo: " + u.Texto(2));
            // de verdad, en esta maquina: un hilo gastando 300 ms se ve
            UsoDelProcesador v = new UsoDelProcesador();
            Action foto = () => v.Foto(File.Exists("/proc/stat") ? File.ReadAllText("/proc/stat") : null, File.ReadAllText("/proc/self/stat"), DeVerdad());
            foto();
            System.Threading.Thread q = new System.Threading.Thread(() => { long fin = Environment.TickCount64 + 400; double x = 1; while (Environment.TickCount64 < fin) x = Math.Sqrt(x + 1); GC.KeepAlive(x); foto(); });
            q.Name = "gasta-mucho"; q.Start(); q.Join();
            string tv = v.Texto(Environment.ProcessorCount);
            es(tv != null && v.Cuentas()[2] > 1 && v.Cuentas()[0] <= 100.01, "de verdad: " + tv);
            es(SalidaNueva.MargenFalsoCon("sube el margen de 750 a 1000 ms (atasco de 303 ms)", 300) && SalidaNueva.MargenFalsoCon("baja el margen de 1000 a 750 ms (30 s de musica sin atascos)", 300), "el atasco de un colchon y la bajada no se apuntan");
            es(!SalidaNueva.MargenFalsoCon("sube el margen de 750 a 1000 ms (atasco de 812 ms)", 300) && !SalidaNueva.MargenFalsoCon("sube el margen de 750 a 1000 ms (fallo o corte de la salida)", 300)
                && !SalidaNueva.MargenFalsoCon("sube el margen de 750 a 1000 ms (atasco de 301 ms); baja el margen de 1000 a 750 ms (30 s de musica sin atascos); sube el margen de 750 a 1000 ms (atasco de 900 ms)", 300), "un atasco largo o un fallo si");
            // lo que pide al recolector una foto de cada 30 s (con File.ReadAllText eran ~14 KB por hilo; asi, unos 5)
            SalidaNueva.FotoDelUso();
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) SalidaNueva.FotoDelUso();
            long porFoto = (GC.GetAllocatedBytesForCurrentThread() - b0) / 10; int hilos = Directory.GetDirectories("/proc/self/task").Length;
            es(porFoto < 4096 + 6144L * hilos, "una foto pide poca memoria: " + porFoto + " bytes con " + hilos + " hilos");
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static IEnumerable<KeyValuePair<string, string>> DeVerdad()
        {
            foreach (string h in Directory.GetDirectories("/proc/self/task")) { string s = null; try { s = File.ReadAllText(h + "/stat"); } catch { } yield return new KeyValuePair<string, string>(h, s); }
        }
    }
}
