// LA BITACORA DE LAS TECLAS (4-12-2026, encargo T de sistema-49): lo que hay que mirar una noche en el bar para saber de una vez si el fallo
// de la moneda («se la traga, a la segunda funciona») es del programa, de Linux y el USB, o de la placa y el monedero. Va a la bitacora de
// Rocola OS (rocola_os_bitacora.txt, renglones «[teclas] ...»; la copia la memoria USB de Ctrl+F3 -> Equipo, que sustituyo al buzon en sistema-49):
//   - cada PULSO DE MONEDA: cuanto duro apretada (por la hora que el nucleo le puso a cada evento) y si se acredito (TeclasMotor.PulsoMoneda);
//   - cada SYN_DROPPED, cada soltar corregido (por la conciliacion o antes de repetir), cada tope de 20 s, una tecla apretada otra vez sin
//     haberse visto soltar, y cada vez que el nucleo deja de mandar su repeticion o no contesta;
//   - cada placa que aparece o se va: ruta, NOMBRE (EVIOCGNAME) e id (EVIOCGID: bus, fabricante:producto, version): asi sale el modelo de la
//     placa sin preguntarle al dueno; y un renglon al arrancar con las que habia;
//   - los renglones del NUCLEO sobre USB, HID e input (/dev/kmsg desde que arranca la rocola: reinicios del aparato, desconexiones,
//     «input irq status», hid_io_error, «reset ... USB device»...), con tope de 30 por minuto y despues solo la cuenta. (14-12-2026, la 55,
//     LAS MONEDAS) Y los del PS/2 (atkbd, i8042, serio): la placa de los botones y el monedero del A4 van por PS/2 (la bitacora del bar del
//     6-12), y sus quejas («Spurious ACK», «Unknown key pressed», un reinicio del puerto...) no decian ni USB ni input.
// Los botones normales NO se apuntan uno por uno (seria ruido). Cada categoria tiene su tope por minuto para que una placa ruidosa no llene
// el disco (la bitacora de Rocola OS ya tiene su tope de tamano: RocolaOs.TopeBitacora). Nunca se escribe desde el hilo del sonido, y
// Bitacora.Apunta no espera al disco. Sin ROCOLA_OS se apunta igual si arrancaron las funciones del sonido (que van siempre): RocolaOs.Apunta.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class TeclasBitacora
    {
        // donde va cada renglon (las pruebas lo cambian por una lista en memoria)
        internal static Action<string> Salida = delegate (string l) { RocolaOs.Apunta("teclas", l); };
        private static Func<long> reloj = delegate { return Environment.TickCount64; };
        internal static void PonReloj(Func<long> r) { reloj = r ?? delegate { return Environment.TickCount64; }; }

        private sealed class Cupo { internal long Desde; internal int Escritos, Callados; }
        private static readonly Dictionary<string, Cupo> cupos = new Dictionary<string, Cupo>(StringComparer.Ordinal);
        private const long VentanaMs = 60000;
        private static int Tope(string cat)
        {
            switch (cat)
            {
                case "moneda": return 240;    // cada pulso de moneda cuenta (con mucha moneda en un minuto, caben; la 55, SP: de 90 a 240, la prueba del monedero mete unas 110 por minuto y «la bitacora apunta cada pulso»)
                case "nucleo": return 30;     // lo del nucleo: 30 por minuto y despues «N renglones mas»
                default: return 20;
            }
        }

        // UN RENGLON de la categoria cat (moneda, placa, dropped, soltar, tope, repite, perdido, nucleo): con el tope de la categoria por minuto
        internal static void Escribe(string cat, string linea)
        {
            string aparte = null;
            lock (cupos)
            {
                long ahora = reloj();
                Cupo c;
                if (!cupos.TryGetValue(cat, out c)) { c = new Cupo(); c.Desde = ahora; cupos[cat] = c; }
                if (ahora - c.Desde >= VentanaMs)
                {
                    if (c.Callados > 1) aparte = cat + ": " + (c.Callados - 1).ToString(CultureInfo.InvariantCulture) + " renglones mas en el minuto anterior (no se apuntaron uno por uno)";
                    c.Desde = ahora; c.Escritos = 0; c.Callados = 0;
                }
                if (c.Escritos >= Tope(cat)) { c.Callados++; if (c.Callados > 1) return; linea += " [desde aqui, hasta el minuto siguiente, solo se cuenta]"; }
                else c.Escritos++;
            }
            try { if (aparte != null) Salida(aparte); Salida(linea); } catch { }
        }

        // ---------------------------------------------------------------- el nucleo (/dev/kmsg)
        // Un registro de /dev/kmsg: «prioridad,secuencia,microsegundos,banderas;mensaje\n» y, detras, renglones con un espacio delante (datos
        // extra). Devuelve el mensaje si habla de USB, HID, input o el PS/2 (atkbd, i8042, serio); null si no (o si es un renglon de datos).
        internal static string Filtra(string registro, out double segundos)
        {
            segundos = 0;
            if (string.IsNullOrEmpty(registro)) return null;
            int pc = registro.IndexOf(';');
            if (pc < 0) return null;
            string[] cab = registro.Substring(0, pc).Split(',');
            long us;
            if (cab.Length >= 3 && long.TryParse(cab[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out us)) segundos = us / 1e6;
            int fin = registro.IndexOf('\n', pc);
            string msg = (fin < 0 ? registro.Substring(pc + 1) : registro.Substring(pc + 1, fin - pc - 1)).Trim();
            if (msg.Length == 0) return null;
            string m = msg.ToLowerInvariant();
            string[] palabras = { "usb", "hid", "input", "xhci", "ehci", "ohci", "uhci", "atkbd", "i8042", "serio" };
            foreach (string p in palabras) if (m.IndexOf(p, StringComparison.Ordinal) >= 0) return msg;
            return null;
        }

        [DllImport("libc", EntryPoint = "open", SetLastError = true)] private static extern int abre(string ruta, int banderas);
        [DllImport("libc", EntryPoint = "read", SetLastError = true)] private static extern IntPtr lee(int fd, byte[] datos, UIntPtr cuantos);
        [DllImport("libc", EntryPoint = "lseek", SetLastError = true)] private static extern long busca(int fd, long desplazamiento, int desde);
        [DllImport("libc", EntryPoint = "close")] private static extern int cierra(int fd);
        private static bool nucleoArrancado;

        // El hilo que lee el nucleo desde AHORA (nada de lo anterior). carpetaFalsa: en las pruebas, el FIFO «kmsg» de esa carpeta (registros
        // con el mismo formato); sin ella, /dev/kmsg. Si no se puede abrir, se dice una vez y sigue.
        internal static void ArrancaNucleo(string carpetaFalsa)
        {
            lock (cupos) { if (nucleoArrancado) return; nucleoArrancado = true; }
            Thread t = new Thread(delegate () { try { LeeNucleo(carpetaFalsa); } catch (Exception ex) { Escribe("nucleo", "no se pudo seguir leyendo el nucleo: " + ex.GetType().Name); } }) { IsBackground = true, Name = "teclas: nucleo" };
            t.Start();
        }

        private static void LeeNucleo(string carpetaFalsa)
        {
            string ruta = carpetaFalsa != null ? Path.Combine(carpetaFalsa, "kmsg") : "/dev/kmsg";
            int fd = abre(ruta, carpetaFalsa != null ? 2 : 0);   // O_RDWR el FIFO fingido (no espera a quien escriba); O_RDONLY el de verdad
            if (fd < 0) { Escribe("nucleo", "no se pudo abrir " + ruta + " (error " + Marshal.GetLastWin32Error().ToString(CultureInfo.InvariantCulture) + "): sin los renglones del nucleo sobre USB"); return; }
            if (carpetaFalsa == null) busca(fd, 0, 2);   // SEEK_END: solo lo que pase desde ahora
            byte[] b = new byte[8192];
            Escribe("nucleo", "leyendo " + ruta + " desde ahora (solo lo que hable de USB, HID, input o PS/2)");
            try
            {
                while (true)
                {
                    long n = (long)lee(fd, b, (UIntPtr)(uint)b.Length);
                    if (n < 0)
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err == 32 || err == 4 || err == 11) continue;   // EPIPE (se pisaron registros), EINTR, EAGAIN
                        Escribe("nucleo", "la lectura del nucleo fallo (error " + err.ToString(CultureInfo.InvariantCulture) + "): se deja de leer");
                        return;
                    }
                    if (n == 0) { if (carpetaFalsa != null) Thread.Sleep(20); else return; continue; }
                    string reg = Encoding.UTF8.GetString(b, 0, (int)n);
                    double s; string m = Filtra(reg, out s);
                    if (m != null) Escribe("nucleo", "nucleo [" + s.ToString("0.000", CultureInfo.InvariantCulture) + "]: " + m);
                }
            }
            finally { cierra(fd); }
        }
    }
}
