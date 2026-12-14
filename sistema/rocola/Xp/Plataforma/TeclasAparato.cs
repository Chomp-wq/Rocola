// UN APARATO DE ENTRADA (4-12-2026, encargo T de sistema-49: las teclas desde la raiz): un /dev/input/eventN abierto para leer, con lo que
// se le pregunta al nucleo una vez al aparecer (nombre EVIOCGNAME, id EVIOCGID, si el nucleo le hace la repeticion EV_REP y a que ritmo,
// EVIOCGREP) y lo que se le pregunta siempre (que teclas tiene apretadas: EVIOCGKEY). Separado del lector (TeclasLinux.cs) y del motor
// (TeclasMotor.cs) para poder probar el motor sin aparatos y la rocola entera con aparatos FINGIDOS:
//   ROCOLA_TECLAS_FALSAS=CARPETA   (solo pruebas; con ROCOLA_TECLAS=1) en vez de /dev/input se miran los aparatos de esa carpeta: cada
//     «eventN» es un FIFO (o un archivo) con los eventos input_event de 24 bytes que le da quien prueba, y le acompanan, opcionales,
//     eventN.nombre (el nombre), eventN.id (bus vendedor producto version, en decimal o 0x), eventN.estado (los codigos de Linux de las teclas
//     que el «nucleo» tiene apretadas, separados por espacios o renglones: lo que contesta EVIOCGKEY), eventN.sinestado (si existe,
//     EVIOCGKEY «falla») y eventN.norep (si existe, el aparato no tiene repeticion del nucleo). Un evento de tipo 0xFFFF es «el aparato se
//     desconecto». Lo de verdad (/dev/input/event*) sigue igual cuando la variable no esta.
using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Rocola
{
    internal sealed class AparatoTeclas
    {
        internal string Ruta = "", Nombre = "", Id = "";
        internal bool TieneRep = true, Falso, SinNingunaEntrada;
        internal int RetrasoRep = 250, PeriodoRep = 33;   // lo de fabrica del nucleo (input_register_device: 250 ms y 33 ms)
        internal FileStream Flujo;
        internal bool Descarta;                           // tras un SYN_DROPPED y hasta el siguiente SYN_REPORT (solo el hilo que lee)
        internal volatile int Procesando;                 // (la 55, SP) 1 mientras el hilo que lee atiende un evento ya leido (entre el read y el siguiente); 0 mientras espera uno
        internal Func<byte[], bool> LeeEstado;            // pruebas del motor: el estado de las teclas en memoria (false = el nucleo no contesta)

        private const uint EVIOCGKEY = 0x80604518;        // _IOC(READ, 'E', 0x18, 96): KEY_MAX (0x2ff) / 8 + 1 bytes
        private const uint EVIOCGID = 0x80084502;         // _IOR('E', 0x02, struct input_id): 4 u16
        private const uint EVIOCGREP = 0x80084503;        // _IOR('E', 0x03, unsigned int[2]): retraso y periodo, ms
        private const uint EVIOCGNAME256 = 0x81004506;    // _IOC(READ, 'E', 0x06, 256)
        private const uint EVIOCGBIT_EV = 0x80044520;     // _IOC(READ, 'E', 0x20 + 0, 4): los tipos de evento que da (bit 20 = EV_REP)
        private const uint EVIOCSCLOCKID = 0x400445A0;    // _IOW('E', 0xa0, int)
        [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)] private static extern int ioctlBytes(IntPtr fd, uint pedido, byte[] bits);
        [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)] private static extern int ioctlInts(IntPtr fd, uint pedido, int[] datos);
        [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)] private static extern int ioctlRef(IntPtr fd, uint pedido, ref int dato);

        // Las teclas que el nucleo cree apretadas en este aparato ahora, en 96 bytes (el bit N = la tecla de Linux N). false = no contesta.
        internal bool Estado(byte[] bits)
        {
            if (LeeEstado != null) return LeeEstado(bits);
            if (Falso) return EstadoFalso(bits);
            FileStream f = Flujo;
            if (f == null) return false;
            bool ref1 = false;
            try
            {
                f.SafeFileHandle.DangerousAddRef(ref ref1);
                return ioctlBytes(f.SafeFileHandle.DangerousGetHandle(), EVIOCGKEY, bits) >= 0;
            }
            catch { return false; }   // (se desconecto)
            finally { if (ref1) f.SafeFileHandle.DangerousRelease(); }
        }
        // (la 55, SP; las monedas, paso 3) ¿HAY EVENTOS SIN LEER en el aparato? El nucleo guarda los eventos de cada aparato en su cola hasta que la rocola los lee; si el hilo que
        // lee se atrasa (el A4 con sus dos nucleos ocupados), lo que EVIOCGKEY dice del estado va por delante de lo que la rocola ha leido, y la conciliacion tomaba ese
        // adelanto por un soltar perdido («soltar corregido»: medido con carga, 502 ms de atraso y un soltar corregido de una tecla que la rocola iba a ver soltar en
        // cuanto leyera). poll(POLLIN, 0): con algo por leer, la rocola no puede saber todavia si falta algo. Sin aparato de verdad (las pruebas del motor), no hay nada pendiente.
        [StructLayout(LayoutKind.Sequential)] private struct PollFd { public int Fd; public short Eventos; public short Devueltos; }
        [DllImport("libc", EntryPoint = "poll", SetLastError = true)] private static extern int poll(ref PollFd fds, ulong cuantos, int esperaMs);
        internal bool HayPendientes()
        {
            FileStream f = Flujo;
            if (f == null) return false;
            bool ref1 = false;
            try
            {
                f.SafeFileHandle.DangerousAddRef(ref ref1);
                PollFd p = new PollFd { Fd = (int)f.SafeFileHandle.DangerousGetHandle(), Eventos = 1 };   // POLLIN
                return poll(ref p, 1, 0) > 0 && (p.Devueltos & 1) != 0;
            }
            catch { return false; }
            finally { if (ref1) f.SafeFileHandle.DangerousRelease(); }
        }
        internal static bool Abajo(byte[] bits, int codigo) { return codigo >= 0 && (codigo >> 3) < bits.Length && (bits[codigo >> 3] & (1 << (codigo & 7))) != 0; }

        private bool EstadoFalso(byte[] bits)
        {
            try
            {
                if (File.Exists(Ruta + ".sinestado")) return false;
                Array.Clear(bits, 0, bits.Length);
                string t = File.Exists(Ruta + ".estado") ? File.ReadAllText(Ruta + ".estado") : "";
                foreach (string p in t.Split(new char[] { ' ', '\t', '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int c; if (int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out c) && c >= 0 && (c >> 3) < bits.Length) bits[c >> 3] |= (byte)(1 << (c & 7));
                }
                return true;
            }
            catch { return false; }
        }

        // Abre el aparato y le pregunta quien es. null si no se pudo abrir.
        internal static AparatoTeclas Abre(string ruta, bool falso)
        {
            FileStream f;
            try
            {
                // (un FIFO fingido se abre para leer y escribir: abrirlo solo para leer esperaria a que alguien lo abriera para escribir)
                f = falso ? new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, 1, false)
                          : new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1, false);
            }
            catch { return null; }
            AparatoTeclas a = new AparatoTeclas();
            a.Ruta = ruta; a.Flujo = f; a.Falso = falso;
            try { if (falso) a.PreguntaFalso(); else a.Pregunta(); } catch { }
            return a;
        }

        private void Pregunta()
        {
            IntPtr h = Flujo.SafeFileHandle.DangerousGetHandle();
            try { int mono = 1; ioctlRef(h, EVIOCSCLOCKID, ref mono); } catch { }   // CLOCK_MONOTONIC: la hora de cada evento no salta con el reloj de pared
            try
            {
                byte[] nombre = new byte[256];
                int n = ioctlBytes(h, EVIOCGNAME256, nombre);
                if (n > 0) { int largo = Array.IndexOf(nombre, (byte)0); if (largo < 0 || largo > n) largo = n; Nombre = Encoding.UTF8.GetString(nombre, 0, largo).Trim(); }
            }
            catch { }
            try
            {
                byte[] id = new byte[8];
                if (ioctlBytes(h, EVIOCGID, id) >= 0)
                    Id = "bus 0x" + BitConverter.ToUInt16(id, 0).ToString("x4", CultureInfo.InvariantCulture) + " " + BitConverter.ToUInt16(id, 2).ToString("x4", CultureInfo.InvariantCulture)
                       + ":" + BitConverter.ToUInt16(id, 4).ToString("x4", CultureInfo.InvariantCulture) + " v" + BitConverter.ToUInt16(id, 6).ToString("x4", CultureInfo.InvariantCulture);
            }
            catch { }
            try
            {
                byte[] tipos = new byte[4];
                if (ioctlBytes(h, EVIOCGBIT_EV, tipos) >= 0)
                {
                    TieneRep = (tipos[2] & (1 << 4)) != 0;   // EV_REP = 0x14 = 20
                    SinNingunaEntrada = (tipos[0] & 0x0E) == 0;   // (la 55, MEMORIA4) sin EV_KEY (1), EV_REL (2) ni EV_ABS (3): solo interruptores (tomas de audio, HDMI): nunca mandara una tecla
                }
            }
            catch { }
            try
            {
                int[] rep = new int[2];
                if (ioctlInts(h, EVIOCGREP, rep) >= 0 && rep[1] > 0) { RetrasoRep = rep[0]; PeriodoRep = rep[1]; }
            }
            catch { }
        }

        private void PreguntaFalso()
        {
            try { if (File.Exists(Ruta + ".nombre")) Nombre = File.ReadAllText(Ruta + ".nombre").Trim(); } catch { }
            try
            {
                if (File.Exists(Ruta + ".id"))
                {
                    string[] p = File.ReadAllText(Ruta + ".id").Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length >= 4)
                    {
                        int[] v = new int[4];
                        for (int i = 0; i < 4; i++) v[i] = p[i].StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? int.Parse(p[i].Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) : int.Parse(p[i], CultureInfo.InvariantCulture);
                        Id = "bus 0x" + v[0].ToString("x4", CultureInfo.InvariantCulture) + " " + v[1].ToString("x4", CultureInfo.InvariantCulture) + ":" + v[2].ToString("x4", CultureInfo.InvariantCulture) + " v" + v[3].ToString("x4", CultureInfo.InvariantCulture);
                    }
                }
            }
            catch { }
            TieneRep = !File.Exists(Ruta + ".norep");
            SinNingunaEntrada = File.Exists(Ruta + ".soloswitch");   // (las pruebas: un aparato fingido que solo tiene EV_SW)
        }

        // «/dev/input/event3 «nombre» (bus 0x0003 1a86:e026 v0110), con repeticion del nucleo (250/33 ms)»
        internal string Describe()
        {
            return Ruta + " «" + (Nombre.Length > 0 ? Nombre : "sin nombre") + "»" + (Id.Length > 0 ? " (" + Id + ")" : "")
                 + (TieneRep ? ", repeticion del nucleo " + RetrasoRep.ToString(CultureInfo.InvariantCulture) + "/" + PeriodoRep.ToString(CultureInfo.InvariantCulture) + " ms" : ", sin repeticion del nucleo");
        }
    }
}
