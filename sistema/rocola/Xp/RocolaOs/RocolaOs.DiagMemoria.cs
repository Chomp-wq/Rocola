// LO QUE FALTABA PARA EL CASO «SE CONGELO TODO EL DIA» (la 53, hallazgo Y4). Con 2 442 MB y sin swap lo que decide es cuanto es Shmem (/run y
// /tmp son RAM que no se libera), Cached, Dirty, SUnreclaim, los fallos de pagina mayores (si el sistema esta releyendo el programa) y quien
// ocupa la memoria. Dos usos, los dos baratos y sin tocar nada de lo que se ve ni se oye:
//   - el resumen de memoria del equipo.txt (lo que guarda la memoria USB y el .zip del telefono; se arma en un hilo de fondo, al pedirlo);
//   - tres renglones de /run/rocola-vivo.txt: mem_libre_mb (MemAvailable), shmem_mb y run_usado_mb (lo que ocupa /run), tomados de /proc y de
//     un statfs (memoria del nucleo, nada de disco) por un hilo de fondo cada 10 s como mucho; el latido de la pantalla solo lee lo ultimo.
// Solo texto; nunca llaves.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsDiagMemoria
    {
        private static readonly object cerrojo = new object();
        private static long libreKb = -1, shmemKb = -1, runUsadoMb = -1, tomadoMs = long.MinValue / 2;
        private static int tomando;

        // /proc/meminfo como clave -> kB
        internal static Dictionary<string, long> LeeMeminfo(string texto)
        {
            Dictionary<string, long> d = new Dictionary<string, long>(StringComparer.Ordinal);
            if (texto == null) return d;
            foreach (string ln in texto.Split('\n'))
            {
                int i = ln.IndexOf(':'); if (i <= 0) continue;
                string v = ln.Substring(i + 1).Trim(); int e = v.IndexOf(' '); if (e > 0) v = v.Substring(0, e);
                long n; if (long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) d[ln.Substring(0, i)] = n;
            }
            return d;
        }
        private static string Proc(string ruta) { try { return File.ReadAllText(ruta); } catch { return null; } }
        private static string RunDir() { try { return Path.GetDirectoryName(RocolaOs.Run("x")) ?? "/run"; } catch { return "/run"; } }
        // lo usado de un sistema de archivos (statfs: no recorre nada), en MB; -1 si no se sabe
        private static long UsadoMb(string dir) { try { DriveInfo d = new DriveInfo(dir); return (d.TotalSize - d.TotalFreeSpace) >> 20; } catch { return -1; } }

        // ---------- rocola-vivo.txt ----------
        // Los ultimos valores (el hilo de fondo los pone al dia cada 10 s; el primero se toma aqui mismo: es memoria del nucleo, microsegundos).
        internal static void Vivo(StringBuilder sb)
        {
            long ahora = Environment.TickCount64;
            if (ahora - Interlocked.Read(ref tomadoMs) >= 10000 && Interlocked.CompareExchange(ref tomando, 1, 0) == 0)
            {
                bool primera; lock (cerrojo) primera = libreKb < 0;
                if (primera) Toma();
                else
                {
                    try { RocolaOs.Hilo("diag-memoria", Toma); }
                    catch { Interlocked.Exchange(ref tomando, 0); }
                }
            }
            lock (cerrojo)
            {
                if (libreKb >= 0) sb.Append("mem_libre_mb=").Append((libreKb >> 10).ToString(CultureInfo.InvariantCulture)).Append('\n');
                if (shmemKb >= 0) sb.Append("shmem_mb=").Append((shmemKb >> 10).ToString(CultureInfo.InvariantCulture)).Append('\n');
                if (runUsadoMb >= 0) sb.Append("run_usado_mb=").Append(runUsadoMb.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }
        }
        private static void Toma()
        {
            try
            {
                Dictionary<string, long> m = LeeMeminfo(Proc("/proc/meminfo"));
                long run = UsadoMb(RunDir());
                lock (cerrojo)
                {
                    long v;
                    libreKb = m.TryGetValue("MemAvailable", out v) ? v : -1;
                    shmemKb = m.TryGetValue("Shmem", out v) ? v : -1;
                    runUsadoMb = run;
                }
            }
            catch { }
            finally { Interlocked.Exchange(ref tomadoMs, Environment.TickCount64); Interlocked.Exchange(ref tomando, 0); }
        }

        // ---------- equipo.txt ----------
        // MemTotal, MemAvailable y lo que decide la memoria sin swap; los fallos de pagina; el espacio; y los 5 procesos de mas memoria.
        internal static void Equipo(StringBuilder sb)
        {
            Dictionary<string, long> m = LeeMeminfo(Proc("/proc/meminfo"));
            foreach (string k in new[] { "MemTotal", "MemFree", "MemAvailable", "Shmem", "Cached", "Buffers", "Dirty", "Writeback", "SUnreclaim", "SReclaimable", "AnonPages", "Mapped", "SwapTotal" })
            {
                long v; if (m.TryGetValue(k, out v)) sb.Append(k).Append(": ").Append(v.ToString(CultureInfo.InvariantCulture)).Append(" kB\n");
            }
            string vm = Proc("/proc/vmstat");
            if (vm != null)
            {
                foreach (string ln in vm.Split('\n'))
                {
                    int i = ln.IndexOf(' '); if (i <= 0) continue;
                    string k = ln.Substring(0, i);
                    if (k == "pgmajfault" || k == "pgfault" || k == "pswpin" || k == "pswpout" || k == "oom_kill" || k.StartsWith("workingset_refault", StringComparison.Ordinal))
                        sb.Append("vmstat ").Append(k).Append(": ").Append(ln.Substring(i + 1).Trim()).Append('\n');
                }
            }
            sb.Append("Espacio (statfs; MB usados de MB totales, libres):\n");
            Espacio(sb, "/run (memoria)", RunDir());
            Espacio(sb, "los datos", Form1.CarpetaDatos);
            Espacio(sb, "el disco", Form1.RocolaOsActualiza.Disco);
            sb.Append("Los 5 procesos de mas memoria (RSS):\n");
            foreach (string p in Mayores(5)) sb.Append(p).Append('\n');
        }
        private static void Espacio(StringBuilder sb, string que, string dir)
        {
            try
            {
                DriveInfo d = new DriveInfo(dir);
                long t = d.TotalSize, l = d.TotalFreeSpace;
                sb.Append("  ").Append(que).Append(": ").Append(((t - l) >> 20).ToString(CultureInfo.InvariantCulture)).Append(" de ").Append((t >> 20).ToString(CultureInfo.InvariantCulture))
                  .Append(" MB, libres ").Append((l >> 20).ToString(CultureInfo.InvariantCulture)).Append(" MB (").Append(dir).Append(")\n");
            }
            catch (Exception ex) { sb.Append("  ").Append(que).Append(": (no se pudo mirar ").Append(dir).Append(": ").Append(ex.Message).Append(")\n"); }
        }
        // los n procesos con mas VmRSS: «  RSS MB  pid  nombre»
        internal static List<string> Mayores(int n)
        {
            List<KeyValuePair<long, string>> v = new List<KeyValuePair<long, string>>();
            try
            {
                foreach (string d in Directory.GetDirectories("/proc"))
                {
                    string pid = Path.GetFileName(d); bool num = pid.Length > 0;
                    foreach (char c in pid) if (c < '0' || c > '9') { num = false; break; }
                    if (!num) continue;
                    string st = Proc(d + "/status"); if (st == null) continue;
                    string nombre = "?"; long rss = -1;
                    foreach (string ln in st.Split('\n'))
                    {
                        if (ln.StartsWith("Name:", StringComparison.Ordinal)) nombre = ln.Substring(5).Trim();
                        else if (ln.StartsWith("VmRSS:", StringComparison.Ordinal))
                        {
                            string x = ln.Substring(6).Trim(); int e = x.IndexOf(' '); if (e > 0) x = x.Substring(0, e);
                            long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out rss);
                        }
                    }
                    if (rss > 0) v.Add(new KeyValuePair<long, string>(rss, "  " + (rss >> 10).ToString(CultureInfo.InvariantCulture) + " MB  pid " + pid + "  " + nombre));
                }
            }
            catch { }
            v.Sort((a, b) => b.Key.CompareTo(a.Key));
            List<string> r = new List<string>();
            for (int i = 0; i < v.Count && i < n; i++) r.Add(v[i].Value);
            return r;
        }
    }
}
