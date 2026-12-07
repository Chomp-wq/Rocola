// EL CODIGO DEL SONIDO NO SE DEJA EXPULSAR DE LA MEMORIA (la 53, hallazgo S1). Sin swap, cuando la memoria aprieta lo UNICO que Linux puede
// sacar es codigo y datos de archivo (el programa, libasound, libc, libmpg123...): el hilo del sonido, aunque este en tiempo real, se para en cada
// fallo de pagina hasta que el disco le devuelve esa pagina (en el bar, de 50 a 350 ms por corte sin pausa de la memoria de .NET). Aqui, UNA vez
// al abrir el motor de la salida y en un hilo de fondo, se fijan con mlock los mapeos EJECUTABLES (r-xp de /proc/self/maps) de: el propio
// programa (/proc/self/exe), libasound, libc, libm, ld-linux, libmpg123 y, con JIT, libcoreclr y libclrjit. NUNCA mlockall: bloquearia el monton
// de cientos de MB y empeoraria la falta de memoria. Si mlock falla (permiso, limite de memoria fijada, poca memoria) se apunta y se sigue.
// Un tope de 96 MB en total. La bitacora dice cuantos MB quedaron fijos. No cambia nada de lo que se ve ni se oye.
// Tambien: los fallos de pagina MAYORES del hilo del motor (campo majflt de /proc/self/task/TID/stat), que el latido lee (no el motor) para
// decir, en cada «CORTE DE LA TARJETA», cuantos hubo desde el corte anterior: asi se separa «paginas del programa que hubo que releer» de «GC».
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsCodigoAnclado
    {
        [DllImport("libc", SetLastError = true)] private static extern int mlock(IntPtr dir, UIntPtr largo);
        private const long TopeBytes = 96L << 20;
        private static int arrancado;
        internal static volatile string Estado = "";   // (lo que quedo, para las pruebas y el diagnostico)
        internal static long Fijados;

        // ¿se ancla este archivo? (por su nombre de archivo; «exe» es el del propio programa)
        internal static bool Cuenta(string ruta, string exe)
        {
            if (string.IsNullOrEmpty(ruta)) return false;
            if (exe != null && string.Equals(ruta, exe, StringComparison.Ordinal)) return true;
            string n = Path.GetFileName(ruta);
            if (n.EndsWith(" (deleted)", StringComparison.Ordinal)) n = n.Substring(0, n.Length - 10);
            return n.StartsWith("libasound.so", StringComparison.Ordinal) || n.StartsWith("libmpg123.so", StringComparison.Ordinal)
                || n.StartsWith("libc.so", StringComparison.Ordinal) || n.StartsWith("libc-", StringComparison.Ordinal)
                || n.StartsWith("libm.so", StringComparison.Ordinal) || n.StartsWith("libm-", StringComparison.Ordinal)
                || n.StartsWith("ld-linux", StringComparison.Ordinal)
                || n.StartsWith("libcoreclr.so", StringComparison.Ordinal) || n.StartsWith("libclrjit.so", StringComparison.Ordinal);
        }

        // una sola vez por sesion, en un hilo de fondo
        internal static void Arranca()
        {
            if (Interlocked.Exchange(ref arrancado, 1) != 0) return;
            try { RocolaOs.Hilo("codigo-anclado", Fija); }
            catch { }
        }

        private static void Fija()
        {
            try
            {
                string off = null; try { off = Environment.GetEnvironmentVariable("ROCOLA_SN_SIN_MLOCK"); } catch { }
                if (off == "1") { Estado = "apagado (ROCOLA_SN_SIN_MLOCK=1)"; return; }
                string exe = null; try { exe = new FileInfo("/proc/self/exe").LinkTarget; } catch { }
                long bytes = 0; int mapeos = 0, fallos = 0; int primerError = 0; string primero = "";
                HashSet<string> vistos = new HashSet<string>(StringComparer.Ordinal);
                foreach (string ln in File.ReadLines("/proc/self/maps"))
                {
                    // 7f12a0000000-7f12a0200000 r-xp 00000000 08:01 1234   /usr/lib/libasound.so.2
                    string[] p = ln.Split(new[] { ' ' }, 6, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length < 6) continue;
                    if (p[1].Length < 3 || p[1][0] != 'r' || p[1][2] != 'x') continue;
                    string ruta = p[5].Trim();
                    if (!Cuenta(ruta, exe)) continue;
                    int g = p[0].IndexOf('-'); if (g <= 0) continue;
                    ulong a, b;
                    if (!ulong.TryParse(p[0].Substring(0, g), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a) || !ulong.TryParse(p[0].Substring(g + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b) || b <= a) continue;
                    long largo = (long)(b - a);
                    if (bytes + largo > TopeBytes) { Estado = "tope de " + (TopeBytes >> 20) + " MB"; break; }
                    if (mlock((IntPtr)(long)a, (UIntPtr)(ulong)largo) == 0) { bytes += largo; mapeos++; vistos.Add(Path.GetFileName(ruta)); }
                    else { fallos++; if (primerError == 0) { primerError = Marshal.GetLastPInvokeError(); primero = Path.GetFileName(ruta); } }
                }
                Fijados = bytes;
                string que = "codigo del programa fijado en memoria (mlock, para que el hilo del sonido no espere al disco): " + (bytes >> 20).ToString(CultureInfo.InvariantCulture) + " MB en " + mapeos + " mapeos ("
                    + string.Join(", ", vistos) + ")";
                if (fallos > 0) que += "; NO se pudieron fijar " + fallos + " (el primero, " + primero + ": error " + primerError + (primerError == 1 ? ", sin permiso" : primerError == 12 ? ", sin memoria o limite de memoria fijada" : "") + ")";
                Estado = que;
                RocolaOs.Apunta("sonido", que);
            }
            catch (Exception ex) { Estado = "fallo: " + ex.GetType().Name; RocolaOs.Falla("sonido", "fijar el codigo en memoria", ex); }
        }

        // ---------- los fallos de pagina mayores de un hilo (lo lee el latido, no el motor)
        // «majflt» es el campo 12 de /proc/self/task/TID/stat; despues del nombre entre parentesis (que puede traer espacios y parentesis) los campos van desde el 3
        internal static long MajfltDe(int tid)
        {
            try
            {
                string s = File.ReadAllText("/proc/self/task/" + tid.ToString(CultureInfo.InvariantCulture) + "/stat");
                int i = s.LastIndexOf(')'); if (i < 0) return -1;
                string[] f = s.Substring(i + 1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                long v; return f.Length > 9 && long.TryParse(f[9], NumberStyles.None, CultureInfo.InvariantCulture, out v) ? v : -1;
            }
            catch { return -1; }
        }
    }
}
