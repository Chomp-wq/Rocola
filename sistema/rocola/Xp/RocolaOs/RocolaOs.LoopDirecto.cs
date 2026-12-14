// QUE EL DISCO DE DATOS NO OCUPE LA MEMORIA DOS VECES (la 55, SF, B11; decision del dueno del 11-12-2026). datos.img (lo aprendido, ext4) y sistema.img (el sistema, ext4)
// son archivos grandes DENTRO del NTFS del disco de la musica y los monta el init con losetup sin E/S directa: lo que se lee queda dos veces en la memoria (la cache del
// archivo en el NTFS y la del ext4 de dentro). Con la E/S directa de loop (LOOP_SET_DIRECT_IO, desde el nucleo 5.x) el dispositivo loop lee y escribe el archivo sin pasar
// por SU cache y solo queda la del ext4. BusyBox no sabe pedirlo (el losetup del sistema no trae --direct-io) y el init corre en el initramfs sin otra herramienta: lo pide
// la propia rocola (corre como root) una vez por encendido, ya con la configuracion leida, a los dispositivos loop que de verdad montan / y /rocola/datos.
//   - Si el ioctl falla (el nucleo o el sistema de archivos de abajo no la admite: loop contesta EINVAL), el dispositivo se queda como estaba: ni error ni cambio.
//   - Comprobado en QEMU con el nucleo de la rocola (ntfs3 de 6.12): Pruebas/Disco/loop-directo (LEEME.md: la memoria que ahorra y el NTFS tras cortes de luz).
//   - Se apunta UN renglon en la bitacora («loop directo: ...») con lo que se logro en cada uno (de /sys/block/loopN/loop/dio).
//   - La clave loop_directo=0|1 de rocola_os.txt (de fabrica la que diga el LEEME de la prueba) la apaga o la enciende; vale al siguiente encendido.
// Automatico: no cambia lo que se ve ni lo que se oye. Sin ROCOLA_OS no hace nada.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLoopDirecto
    {
        internal const string Nombre = "loop_directo";
        private const ulong LOOP_SET_DIRECT_IO = 0x4C08;
        [DllImport("libc", SetLastError = true)] private static extern int open([MarshalAs(UnmanagedType.LPStr)] string ruta, int banderas);
        [DllImport("libc", SetLastError = true)] private static extern int ioctl(int fd, ulong peticion, ulong argumento);
        [DllImport("libc")] private static extern int close(int fd);
        private const int O_RDWR = 2, O_CLOEXEC = 0x80000;

        // los dispositivos loop que montan «/» o «/rocola/datos» (o la carpeta que diga la prueba): de /proc/mounts, sin repetir y en el orden en que salen
        internal static List<string> Candidatos(string mounts, params string[] puntos)
        {
            List<string> l = new List<string>(); if (string.IsNullOrEmpty(mounts)) return l;
            foreach (string linea in mounts.Split('\n'))
            {
                string[] c = linea.Split(' ');
                if (c.Length < 3 || !c[0].StartsWith("/dev/loop", StringComparison.Ordinal)) continue;
                bool vale = false; foreach (string p in puntos) if (c[1] == p) vale = true;
                if (vale && !l.Contains(c[0])) l.Add(c[0]);
            }
            return l;
        }
        // «/dev/loop1» -> «/sys/block/loop1/loop/dio» (1 si va con E/S directa, 0 si no; null si no se pudo leer)
        internal static string Dio(string dispositivo, string sys)
        {
            try { return File.ReadAllText(Path.Combine(sys ?? "/sys", "block", Path.GetFileName(dispositivo), "loop", "dio")).Trim(); } catch { return null; }
        }
        // pone la E/S directa a un dispositivo; devuelve lo que paso en una frase corta
        internal static string Pon(string dispositivo, string sys)
        {
            string antes = Dio(dispositivo, sys);
            if (antes == "1") return Path.GetFileName(dispositivo) + " ya iba directo";
            int fd = -1;
            try
            {
                fd = open(dispositivo, O_RDWR | O_CLOEXEC);
                if (fd < 0) return Path.GetFileName(dispositivo) + ": no se pudo abrir (errno " + Marshal.GetLastWin32Error() + ")";
                int r = ioctl(fd, LOOP_SET_DIRECT_IO, 1);
                int e = r < 0 ? Marshal.GetLastWin32Error() : 0;
                string despues = Dio(dispositivo, sys);
                if (r < 0) return Path.GetFileName(dispositivo) + ": el nucleo no la acepta (errno " + e + "), se queda con cache";
                return Path.GetFileName(dispositivo) + (despues == "1" ? ": E/S directa puesta" : ": el ioctl contesto bien pero dio=" + (despues ?? "?"));
            }
            catch (Exception ex) { return Path.GetFileName(dispositivo) + ": " + ex.GetType().Name; }
            finally { if (fd >= 0) close(fd); }
        }
        // todo: lo que hace el hilo de fondo al arrancar; devuelve el renglon para la bitacora (null si no habia nada que hacer)
        internal static string Corre(string mounts, string[] puntos, string sys)
        {
            List<string> d = Candidatos(mounts, puntos);
            if (d.Count == 0) return null;
            StringBuilder sb = new StringBuilder();
            foreach (string x in d) { if (sb.Length > 0) sb.Append("; "); sb.Append(Pon(x, sys)); }
            return sb.ToString();
        }
    }

    public partial class Form1
    {
        private static bool rocolaOsLoopDirectoHecho;
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraLoopDirecto()
        {
            RocolaOsOrdenes.Si("--prueba-loop-directo", RocolaOsLoopDirectoPrueba);
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsLoopDirecto.Nombre,
                Que = "la E/S directa de los loop de datos.img y sistema.img (lo leido ya no queda dos veces en la memoria): una vez por encendido, de fondo",
                DeFabrica = true,
                // (con la configuracion ya leida, como noche_23; en un hilo de fondo con la prioridad mas baja: el ioctl congela la cola del dispositivo un instante)
                Latido = f =>
                {
                    if (!RocolaOsConfigLeida || rocolaOsLoopDirectoHecho) return;
                    rocolaOsLoopDirectoHecho = true;
                    Thread t = new Thread(delegate ()
                    {
                        try
                        {
                            Thread.Sleep(20000);   // (que el arranque pase: la rocola ya pinto y toco lo suyo)
                            string m = null; try { m = File.ReadAllText("/proc/mounts"); } catch { }
                            string r = RocolaOsLoopDirecto.Corre(m, new[] { "/", "/rocola/datos" }, null);
                            if (r != null) RocolaOs.Apunta("loop directo", r);
                        }
                        catch (Exception ex) { RocolaOs.Falla("loop directo", "poner la E/S directa a los loop", ex); }
                    }) { IsBackground = true, Name = "loop-directo" };
                    PrioridadHilo.Pon(t, ThreadPriority.Lowest);
                    t.Start();
                },
            });
        }


        // `rocola-xp --prueba-loop-directo [/dev/loopN]`: los candidatos de /proc/mounts (casos de texto) y, con un dispositivo loop de verdad (uno que el que prueba armo con
        // losetup), la E/S directa puesta: «dio» pasa a 1 y una segunda vez dice que ya iba directo; en un dispositivo que no existe no se rompe nada.
        private static int RocolaOsLoopDirectoPrueba(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = delegate (string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            string m = "rootfs / rootfs rw 0 0\n/dev/loop0 / ext4 rw,noatime 0 0\n/dev/loop1 /rocola/datos ext4 rw,noatime,dirsync 0 0\n/dev/sda1 /rocola/disco ntfs3 rw 0 0\n/dev/loop2 /tmp/otro ext4 rw 0 0\n/dev/loop1 /rocola/datos ext4 rw 0 0\n";
            List<string> c = RocolaOsLoopDirecto.Candidatos(m, "/", "/rocola/datos");
            si("candidatos: solo los loop que montan / y /rocola/datos, sin repetir (" + string.Join(",", c) + ")", c.Count == 2 && c[0] == "/dev/loop0" && c[1] == "/dev/loop1");
            si("sin /proc/mounts: ninguno", RocolaOsLoopDirecto.Candidatos(null, "/").Count == 0 && RocolaOsLoopDirecto.Candidatos("", "/").Count == 0);
            si("Corre sin loop montados: null (no hay nada que apuntar)", RocolaOsLoopDirecto.Corre("/dev/sda1 / ext4 rw 0 0\n", new[] { "/" }, null) == null);
            string r = RocolaOsLoopDirecto.Pon("/dev/loop-que-no-existe", null);
            si("un dispositivo que no existe: lo dice y no truena (" + r + ")", r.Contains("no se pudo abrir"));
            if (a != null && a.Length > 0 && a[0].StartsWith("/dev/loop", StringComparison.Ordinal))
            {
                string antes = RocolaOsLoopDirecto.Dio(a[0], null);
                string uno = RocolaOsLoopDirecto.Pon(a[0], null), dos = RocolaOsLoopDirecto.Pon(a[0], null);
                Console.WriteLine("INFO  " + a[0] + ": dio antes=" + antes + "; " + uno + "; " + dos);
                si("el loop de verdad: pasa a E/S directa (dio=1)", RocolaOsLoopDirecto.Dio(a[0], null) == "1");
                si("la segunda vez dice que ya iba directo", dos.Contains("ya iba directo"));
            }
            Console.WriteLine("RESUMEN: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
