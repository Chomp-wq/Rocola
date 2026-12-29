// ROCOLA OS (ventana unica de ajustes): LA LUZ DE INTERNET, DE VERDAD (pedido del dueno: «no tengo forma de ver si estoy conectado a internet»).
// Antes la columna de la ventana solo deducia internet del clima o de Spotify y casi siempre decia «sin dato». Ahora RocolaOsRed.Estado() da la luz y
// un texto corto con tres fuentes, de la mas barata a la mas cara:
//   1. SIN TOCAR LA RED: si hay una tarjeta con enlace (/sys/class/net/*/carrier, sin «lo») y una ruta por defecto (/proc/net/route). Si no:
//      «Internet: sin cable» (hay tarjetas pero ninguna con enlace) o «Internet: sin red» (no hay tarjeta, o hay enlace pero no ruta).
//   2. LO QUE YA SABEN LOS CLIENTES DEL PROGRAMA: el clima fresco (conectada) o la API de Spotify frenada por «sin red» (sin conexion).
//   3. SOLO MIENTRAS LA VENTANA DE AJUSTES ESTA ABIERTA, un hilo de fondo (prioridad baja) que cada 30 s abre y cierra una conexion TCP (sin mandar
//      nada) a 1.1.1.1:443 y, si falla, a 8.8.8.8:53, esperando 3 s: «Internet: conectada» o «Internet: sin conexion». Con la ventana cerrada el hilo
//      no existe y no sale ni un paquete (AbreUnica lo arranca al abrir y lo para al cerrar).
// PRUEBAS: ROCOLA_RED_PRUEBA=0 apaga el hilo (solo valen las fuentes 1 y 2); ROCOLA_RED_PRUEBA=host:puerto cambia el destino (el unico: sin respaldo).
// EL DNS (d60), solo para el vigia de internet (RocolaOs.RedVigila.cs): con la conexion por numero bien, que ademas se sepa el numero de un nombre de Spotify.
// ROCOLA_RED_NOMBRES=a,b cambia los nombres; con ROCOLA_RED_PRUEBA puesta y sin ella, no se mira (un equipo de prueba puede no tener DNS).
// Lo de la prueba de enlace y ruta se puede cambiar con ROCOLA_RED_SYS (en vez de /sys/class/net) y ROCOLA_RED_RUTAS (en vez de /proc/net/route).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsRed
    {
        internal struct Dato
        {
            internal Form1.UnicaLuz Luz;
            internal string Texto;
        }

        internal const int CadaMs = 30000, EsperaMs = 3000, ValeMs = 75000;   // una prueba vale hasta que falte mas de la mitad de otra
        private static readonly object cerrojo = new object();
        private static Thread hilo;
        private static ManualResetEventSlim despierta;
        private static volatile bool parar;
        private static int generacion;
        // la ultima prueba (con cerrojo): cuando se hizo (Environment.TickCount64; 0 = ninguna) y si conecto
        private static long pruebaMs;
        private static bool pruebaBien;
        internal static long Pruebas;   // (para las pruebas) cuantas se hicieron

        // ---------- lo que se pregunta ----------
        internal static Dato Estado()
        {
            Dato d = new Dato { Luz = Form1.UnicaLuz.Ninguna, Texto = "Internet: sin dato" };
            // 1) sin tocar la red
            string enlace = EnlaceReciente();
            if (enlace != null) { d.Luz = Form1.UnicaLuz.Aviso; d.Texto = enlace; return d; }
            // 3) la prueba del hilo, si es fresca
            long ms; bool bien;
            lock (cerrojo) { ms = pruebaMs; bien = pruebaBien; }
            if (ms != 0 && Environment.TickCount64 - ms < ValeMs)
            {
                if (bien) { d.Luz = Form1.UnicaLuz.Bien; d.Texto = "Internet: conectada"; }
                else { d.Luz = Form1.UnicaLuz.Aviso; d.Texto = "Internet: sin conexión"; }
                return d;
            }
            // 2) lo que ya saben los clientes
            try
            {
                if (RocolaOsSpotifyCatalogoApi.SinRed) { d.Luz = Form1.UnicaLuz.Aviso; d.Texto = "Internet: sin conexión"; return d; }
                RocolaOsClima c = RocolaOsCielo.ClimaGuardado;
                bool clima = c != null && !c.Forzado && c.Tipo != RocolaOsClimaTipo.SinSaber && c.Medida != DateTime.MinValue && Math.Abs((DateTime.UtcNow - c.Medida).TotalMinutes) < 40;
                if (clima || (RocolaOsSpotify.Encendido && RocolaOsSpotifyCatalogoApi.HayLlave)) { d.Luz = Form1.UnicaLuz.Bien; d.Texto = "Internet: conectada"; return d; }
            }
            catch { }
            lock (cerrojo) { if (hilo != null && !parar) d.Texto = "Internet: comprobando…"; }
            return d;
        }

        // (la 68) PARA LO QUE SE ENSENA (la luz de Ctrl+F3 y el estado del celular, que lo pide cada 2,5 s dos veces en el hilo de la pantalla: 24 repasos de las tarjetas y la ruta por
        // minuto), lo mirado vale 5 s. El vigia y Spotify siguen mirando al momento (Enlace). ROCOLA_RED_SIN_GUARDAR=1 (las pruebas): como antes
        private const long EnlaceValeMs = 5000;
        private static string enlaceVisto; private static long enlaceMs = -EnlaceValeMs - 1;
        private static readonly object cerrojoEnlace = new object();
        private static readonly bool enlaceSinGuardar = Environment.GetEnvironmentVariable("ROCOLA_RED_SIN_GUARDAR") == "1";
        internal static string EnlaceReciente()
        {
            if (enlaceSinGuardar) return Enlace();
            lock (cerrojoEnlace)
            {
                long t = Environment.TickCount64;
                if (t - enlaceMs > EnlaceValeMs) { enlaceVisto = Enlace(); enlaceMs = t; }
                return enlaceVisto;
            }
        }

        // (la 65) Lo mismo que File.ReadAllText para estos archivitos del sistema, sin sus ~16 KB de memoria por archivo: con un celular abierto esto se
        // pregunta en cada vuelta de su pagina, en el hilo de la pantalla. Lo que no se pueda leer da el mismo error que antes.
        internal static string LeeSinPedir(string ruta)
        {
            using (Microsoft.Win32.SafeHandles.SafeFileHandle h = File.OpenHandle(ruta))
            {
                Span<byte> b = stackalloc byte[8192];
                int n = 0, k;
                while (n < b.Length && (k = RandomAccess.Read(h, b.Slice(n), n)) > 0) n += k;
                return n == b.Length ? File.ReadAllText(ruta) : System.Text.Encoding.UTF8.GetString(b.Slice(0, n));   // (mas de 8 KB: como antes)
            }
        }

        // FUENTE 1: null si hay enlace y ruta; si no, lo que falta
        internal static string Enlace()
        {
            try
            {
                string sys = Environment.GetEnvironmentVariable("ROCOLA_RED_SYS");
                if (string.IsNullOrEmpty(sys)) sys = "/sys/class/net";
                if (!Directory.Exists(sys)) return null;   // (no es Linux o no se puede mirar: no se sabe, y no se dice nada)
                int tarjetas = 0, conEnlace = 0;
                foreach (string dir in Directory.GetDirectories(sys))
                {
                    string n = Path.GetFileName(dir);
                    if (n == "lo") continue;
                    tarjetas++;
                    try { if (LeeSinPedir(Path.Combine(dir, "carrier")).Trim() == "1") conEnlace++; } catch { }   // (una tarjeta apagada da error al leer su carrier: sin enlace)
                }
                if (tarjetas == 0) return "Internet: sin red";
                if (conEnlace == 0) return "Internet: sin cable";
                string rutas = Environment.GetEnvironmentVariable("ROCOLA_RED_RUTAS");
                if (string.IsNullOrEmpty(rutas)) rutas = "/proc/net/route";
                if (!File.Exists(rutas)) return null;
                foreach (string l in LeeSinPedir(rutas).Split('\n'))
                {
                    string[] c = l.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    int fl;
                    if (c.Length >= 8 && c[1] == "00000000" && c[7] == "00000000" && int.TryParse(c[3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out fl) && (fl & 1) != 0) return null;
                }
                return "Internet: sin red";
            }
            catch { return null; }
        }

        internal static void Arranca()
        {
            string p = null;
            try { p = Environment.GetEnvironmentVariable("ROCOLA_RED_PRUEBA"); } catch { }
            if (p != null && p.Trim() == "0") return;
            lock (cerrojo)
            {
                if (hilo != null && !parar) return;
                parar = false;
                int mia = ++generacion;
                pruebaMs = 0;
                despierta = new ManualResetEventSlim(false);
                ManualResetEventSlim ev = despierta;
                hilo = RocolaOs.Hilo("red-prueba", ThreadPriority.BelowNormal, delegate { Corre(mia, ev, p); });
            }
        }
        internal static void Para()
        {
            lock (cerrojo)
            {
                parar = true; hilo = null;
                try { if (despierta != null) despierta.Set(); } catch { }
            }
        }

        private static void Corre(int mia, ManualResetEventSlim ev, string destino)
        {
            while (true)
            {
                lock (cerrojo) { if (parar || mia != generacion) return; }
                bool bien = false;
                try { bien = Prueba(destino); } catch { }
                lock (cerrojo)
                {
                    if (parar || mia != generacion) return;
                    pruebaMs = Environment.TickCount64; pruebaBien = bien; Pruebas++;
                }
                try { ev.Wait(CadaMs); } catch { return; }
            }
        }

        // (spotify-3) una prueba suelta para el vigia de internet: true si conecto, false si no, null si ROCOLA_RED_PRUEBA=0 (no se prueba)
        internal static bool? ProbarUna()
        {
            string p = null;
            try { p = Environment.GetEnvironmentVariable("ROCOLA_RED_PRUEBA"); } catch { }
            if (p != null && p.Trim() == "0") return null;
            SinNombres = false;
            return Prueba(p, false) && HayNombres(p);
        }
        // (d60) ¿CONTESTA EL DNS? Con el DNS caido y la red llegando por numero, el vigia decia que habia internet: Spotify se dejaba pedir, y como Soloist (que busca
        // sus servidores por nombre) no tenia sesion, se gastaban los reinicios del dia. Basta un nombre; se buscan a la vez y se espera lo que tarda el sistema en
        // probar su segundo servidor (8 s): uno lento no es uno caido. Solo una consulta de DNS: ni una peticion a Spotify
        internal const int EsperaNombreMs = 8000;
        internal static bool SinNombres;   // (la ultima prueba: la red llega por numero y ningun nombre contesta; para la bitacora)
        private static bool HayNombres(string prueba)
        {
            string l = null;
            try { l = Environment.GetEnvironmentVariable("ROCOLA_RED_NOMBRES"); } catch { }
            if (string.IsNullOrWhiteSpace(l)) { if (!string.IsNullOrWhiteSpace(prueba)) { SinNombres = false; return true; } l = "api.spotify.com,accounts.spotify.com"; }
            string[] ns = l.Split(',');
            System.Threading.Tasks.Task<IPAddress[]>[] ts = new System.Threading.Tasks.Task<IPAddress[]>[ns.Length];
            for (int i = 0; i < ns.Length; i++) { try { ts[i] = Dns.GetHostAddressesAsync(ns[i].Trim()); } catch { } }
            long fin = Environment.TickCount64 + EsperaNombreMs;
            while (true)
            {
                int faltan = 0;
                foreach (System.Threading.Tasks.Task<IPAddress[]> t in ts)
                {
                    if (t == null) continue;
                    if (!t.IsCompleted) { faltan++; continue; }
                    if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion && t.Result != null && t.Result.Length > 0) { SinNombres = false; return true; }
                    Exception _ = t.Exception;   // (vista: no molesta despues)
                }
                if (faltan == 0 || Environment.TickCount64 >= fin) { SinNombres = true; return false; }
                Thread.Sleep(50);
            }
        }
        // abrir y cerrar una conexion TCP (sin mandar nada); true si alguna se abrio
        private static bool Prueba(string destino, bool deLaVentana = true)
        {
            List<string> objetivos = new List<string>();
            if (!string.IsNullOrWhiteSpace(destino)) objetivos.Add(destino.Trim());
            else { objetivos.Add("1.1.1.1:443"); objetivos.Add("8.8.8.8:53"); }
            foreach (string o in objetivos)
            {
                if (deLaVentana) lock (cerrojo) { if (parar) return false; }
                if (Conecta(o)) return true;
            }
            return false;
        }
        private static bool Conecta(string hostPuerto)
        {
            int k = hostPuerto.LastIndexOf(':'), puerto;
            if (k <= 0 || !int.TryParse(hostPuerto.Substring(k + 1), NumberStyles.None, CultureInfo.InvariantCulture, out puerto) || puerto < 1 || puerto > 65535) return false;
            string host = hostPuerto.Substring(0, k).Trim('[', ']');
            IPAddress ip;
            try
            {
                if (!IPAddress.TryParse(host, out ip)) { IPAddress[] l = Dns.GetHostAddresses(host); if (l.Length == 0) return false; ip = l[0]; }
                using (Socket s = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp))
                {
                    s.LingerState = new LingerOption(true, 0);   // (se cierra sin esperar nada)
                    System.Threading.Tasks.Task t = s.ConnectAsync(new IPEndPoint(ip, puerto));
                    bool llego = false;
                    try { llego = t.Wait(EsperaMs); } catch { return false; }
                    return llego && s.Connected;
                }
            }
            catch { return false; }
        }
    }
}
