// LAS TECLAS EN ROCOLA OS (traduccion de XP, fase 1): lo que en XP le llega a la ventana desde Windows (WM_KEYDOWN / WM_KEYUP) cuando se
// aprieta un boton de la rocola (las placas de botones USB son teclados) o una tecla. Se leen por evdev (/dev/input/event*, tambien los
// que se conecten despues: se mira cada 2 s), se pasan al codigo de tecla de Windows (la tabla de Motor/Botones.cs: asi rocola_teclas.txt
// del bar vale tal cual) y se entregan en el hilo de la pantalla a la pantalla nativa (PantallaRocola.LlegaTecla y PantallaRocola.Raton*,
// Nativo/PantallaRocola.Vistas.cs: mientras queden las ventanas de la capa, ella las reparte como haria Windows; port nativo, tanda 4, W2).
// EL ESTADO FISICO DE CADA TECLA (lo que en XP contesta GetAsyncKeyState, AsistenteRocola.cs): Fisica (port nativo, ventanas2 T).
// LA REPETICION AL DEJARLO APRETADO es la de Windows XP de fabrica (no la del nucleo, que va mas rapido): la ultima tecla apretada se
// repite a los 500 ms y despues unas 30 veces por segundo (KeyboardDelay 1, KeyboardSpeed 31), como WM_KEYDOWN repetidos. DESDE EL
// 4-12-2026 (encargo T de sistema-49) lo decide el motor de las teclas (TeclasMotor.cs): solo repiten las flechas, el ROJO y las teclas que
// no son botones de la rocola, con el latido del propio nucleo, y «repetida» se decide aqui, en el origen, no en la rocola. Los aparatos
// (AparatoTeclas.cs) y la bitacora de las teclas (TeclasBitacora.cs) tambien van aparte.
//   ROCOLA_PULSA=S:VK[,S:VK...]  (pruebas) aprieta y suelta la tecla VK (codigo de Windows) a los S segundos de arrancar; S:VK~MS la
//   deja apretada MS milisegundos, con la repeticion de XP (para la guia del rojo mantenido; otra tecla entre medias va con ella apretada).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static class TeclasLinux
    {
        internal const int RetrasoMs = TeclasMotor.RetrasoMs, RepeticionMs = TeclasMotor.RepeticionMs;
        private const int EV_KEY = 1, SYN_DROPPED = 3, EV_FALSO_DESCONECTA = 0xFFFF;
        private static readonly HashSet<string> abiertos = new HashSet<string>();
        private static readonly object candado = new object();
        private static readonly AutoResetEvent senalRepite = new AutoResetEvent(false);
        private static bool arrancado;
        private static readonly List<AparatoTeclas> aparatos = new List<AparatoTeclas>();   // los aparatos abiertos (para EVIOCGKEY)
        private static TeclasMotor motorCache;
        // EL MOTOR (todo bajo `candado`): lo que decide que le llega a la rocola; aqui se le enchufa lo de verdad
        private static TeclasMotor Motor
        {
            get
            {
                TeclasMotor m = motorCache;
                if (m != null) return m;
                lock (candado)
                {
                    if (motorCache != null) return motorCache;
                    m = new TeclasMotor();
                    m.Entrega = EntregaReal;
                    m.Repite = delegate (int vk) { Form1 f = RocolaOs.LaRocola; return f == null || f.RocolaOsTeclaRepite(vk); };
                    m.EsMoneda = delegate (int vk) { Form1 f = RocolaOs.LaRocola; return f != null && f.RocolaOsTeclaEsMoneda(vk); };
                    m.Ahora = delegate { return PantallaRocola.AhoraMs; };
                    m.Apunta = TeclasBitacora.Escribe;
                    m.EstadoGlobal = FisicaSabida;
                    m.HayAparatos = delegate { return HayAparatos; };
                    m.Desconocida = Desconocida;
                    motorCache = m;
                    return m;
                }
            }
        }
        // LA ENTREGA A LA ROCOLA (en el hilo de la pantalla): la tecla con su «repetida» ya decidida; si es una moneda, los creditos antes y
        // despues para la bitacora. (14-12-2026, la 55, LAS MONEDAS) Y EL RESPALDO: un pulso de moneda nunca se tira. Si la ventana de la rocola
        // no la sumo (sin foco ni ventana activa, LlegaTecla la tira), la suma Form1.RocolaOsMonedaDeRespaldo (ver ahi cuando no); el renglon de
        // la bitacora dice que la sumo el respaldo y por que la rocola no la habia sumado.
        // (la 55, B27) la hora del nucleo del evento que se esta entregando (la pone Lee, dentro del candado, alrededor de Motor.Tecla); 0 = no viene
        // de un evento (un soltar corregido, la repeticion de XP...). Solo la de una pulsacion nueva va a la medida de los botones.
        private static long horaDelEvento;
        // la misma, mientras la rocola atiende esa pulsacion (solo en el hilo de la pantalla; 0 = no se sabe): Form1.RocolaOsFlechaSobra
        internal static long HoraDeLaTecla;
        private static void EntregaReal(Tecla t, bool abajo, bool? repetida, PulsoMoneda pm)
        {
            long us = abajo && repetida == false ? horaDelEvento : 0;
            bool cuenta = abajo && pm != null && repetida != true;
            if (cuenta) RocolaOsMonedasCierre.Puesta();   // (la 65) si la rocola se cierra antes de atenderla, se cuenta al abrir
            PantallaRocola.Entrada(delegate
            {
                if (cuenta) RocolaOsMonedasCierre.Atendida();
                Form1 f = RocolaOs.LaRocola;
                if (pm == null) { HoraDeLaTecla = us; try { PantallaRocola.LlegaTecla(t, abajo, repetida); } finally { HoraDeLaTecla = 0; } if (us > 0) { RocolaOsLatenciaBotones.Atendida(us); RocolaOsBotonYa.Tecla((int)t); } return; }
                if (abajo)
                {
                    pm.Antes = f != null ? f.RocolaOsCreditos() : -1;
                    PantallaRocola.LlegaTecla(t, true, repetida);
                    pm.Despues = f != null ? f.RocolaOsCreditos() : -1;
                    if (pm.Despues <= pm.Antes && f != null)
                    {
                        pm.Motivo = f.RocolaOsMotivoSinCredito();
                        if (repetida != true && pm.Antes >= 0 && f.RocolaOsMonedaDeRespaldo()) { pm.Respaldo = pm.Motivo; pm.Despues = f.RocolaOsCreditos(); }
                    }
                    if (us > 0) { RocolaOsLatenciaBotones.Atendida(us); RocolaOsBotonYa.Tecla((int)t); }
                }
                else
                {
                    PantallaRocola.LlegaTecla(t, false, repetida);
                    TeclasBitacora.Escribe("moneda", pm.Linea());
                }
            });
        }
        private static readonly bool[] pruebaAbajo = new bool[256];   // las teclas de prueba apretadas ahora (ROCOLA_PULSA)

        // EL ESTADO FISICO DE UNA TECLA AHORA, lo que en XP contesta GetAsyncKeyState («whether a key is up or down at the time the
        // function is called», documentacion de Win32), no lo ya atendido (GetKeyState: PantallaRocola.SegunCola): el del nucleo, con
        // EVIOCGKEY en cada aparato abierto (linux/input.h: «get global key state»: las teclas que estan abajo en ese momento, aunque su
        // evento aun no se haya leido), y el de las teclas de prueba (las que el hilo de las pruebas tiene apretadas; se marcan antes de
        // mandar su evento, como el estado fisico de Windows va antes que su WM_KEYDOWN). Un codigo de Windows puede venir de varias
        // teclas de Linux (las dos Mayus...): cuenta cualquiera.
        // (EVIOCGKEY, ahora en AparatoTeclas.Estado: linux/input.h «get global key state»)
        private static List<int>[] deLinux;   // codigo de Windows -> las teclas de Linux que lo dan (Botones.cs al reves)
        internal static bool Fisica(int vk) { return FisicaSabida(vk) == 1; }
        internal static bool HayAparatos { get { lock (candado) return aparatos.Count > 0; } }
        // 1 abajo, 0 arriba (algun aparato contesto), -1 no se sabe (ninguno contesto a EVIOCGKEY)
        private static int FisicaSabida(int vk)
        {
            vk &= 0xFF;
            AparatoTeclas[] fs;
            lock (candado) { if (pruebaAbajo[vk]) return 1; fs = aparatos.ToArray(); }
            if (fs.Length == 0) return -1;
            if (deLinux == null)
            {
                List<int>[] t = new List<int>[256];
                for (int c = 0; c <= 0x2FF; c++) { int v = Botones.CodigoWindows(c); if (v > 0 && v < 256) (t[v] ?? (t[v] = new List<int>())).Add(c); }
                deLinux = t;
            }
            return EstadoDe(deLinux[vk], fs);
        }
        // (27-11-2026) una tecla de Linux sin codigo de Windows: no llega a la rocola (como antes); se apunta una vez por codigo, para saber
        // que manda un boton que no responde (rocola_os.txt -> la bitacora de Rocola OS)
        private static readonly HashSet<int> desconocidas = new HashSet<int>();
        private static void Desconocida(int codigo)
        {
            lock (desconocidas) { if (!desconocidas.Add(codigo) || desconocidas.Count > 64) return; }
            try { RocolaOs.Apunta("teclas", "tecla de Linux " + codigo.ToString(CultureInfo.InvariantCulture) + " sin codigo de Windows: no la oye la rocola"); } catch { }
        }
        // (22-11-2026) lo mismo por el codigo de Linux (las teclas de volumen, que no tienen codigo de Windows en Botones.cs)
        internal static int FisicaLinux(int codigo)
        {
            AparatoTeclas[] fs;
            lock (candado) fs = aparatos.ToArray();
            if (fs.Length == 0) return -1;
            return EstadoDe(new List<int> { codigo }, fs);
        }
        private static int EstadoDe(List<int> codigos, AparatoTeclas[] fs)
        {
            if (codigos == null) return -1;
            byte[] bits = new byte[96];
            bool contesto = false;
            foreach (AparatoTeclas a in fs)
            {
                if (!a.Estado(bits)) continue;   // (se desconecto o no contesta)
                contesto = true;
                foreach (int c in codigos) if (AparatoTeclas.Abajo(bits, c)) return 1;
            }
            return contesto ? 0 : -1;
        }
        // una tecla de prueba: su estado fisico y despues su evento
        private static void DePrueba(Tecla t, bool abajo)
        {
            lock (candado) pruebaAbajo[(int)t & 0xFF] = abajo;
            long us = abajo ? Rocola.Pantalla.Kms.AhoraUs() : 0;   // (la 55, B27) la de una tecla de prueba: cuando el hilo de las pruebas la manda
            PantallaRocola.Entrada(delegate { HoraDeLaTecla = us; try { PantallaRocola.LlegaTecla(t, abajo); } finally { HoraDeLaTecla = 0; } if (us > 0) { RocolaOsLatenciaBotones.Atendida(us); RocolaOsBotonYa.Tecla((int)t); } });
        }

        internal static void Arranca(string carpeta)
        {
            if (arrancado) return;
            arrancado = true;
            // (solo pruebas) ROCOLA_TECLAS_FALSAS=CARPETA: aparatos fingidos en vez de /dev/input (AparatoTeclas.cs)
            string falsa = Environment.GetEnvironmentVariable("ROCOLA_TECLAS_FALSAS");
            if (!string.IsNullOrEmpty(falsa)) { carpeta = falsa; fingidos = true; }
            AbreNuevos(carpeta);
            ResumenDeArranque();
            // aparatos nuevos o que vuelven: cada 250 ms (antes cada 2 s; un listado de la carpeta es barato)
            new Thread(delegate () { while (true) { Thread.Sleep(250); try { if (HayQueMirar(carpeta)) AbreNuevos(carpeta); } catch { } } }) { IsBackground = true, Name = "teclas nuevas" }.Start();
            ArrancaRepeticion();
            TeclasBitacora.ArrancaNucleo(fingidos ? carpeta : null);
        }
        private static bool fingidos;
        // un renglon con las placas que habia al arrancar y su modelo (lo que dicen EVIOCGNAME y EVIOCGID)
        private static void ResumenDeArranque()
        {
            AparatoTeclas[] l; lock (candado) l = aparatos.ToArray();
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (AparatoTeclas a in l) sb.Append(sb.Length > 0 ? "; " : "").Append(a.Describe());
            TeclasBitacora.Escribe("placa", "al arrancar: " + l.Length.ToString(CultureInfo.InvariantCulture) + " aparato(s) de entrada" + (l.Length > 0 ? ": " + sb : ""));
        }
        private static bool repeticionArrancada;
        private static void ArrancaRepeticion()
        {
            lock (candado) { if (repeticionArrancada) return; repeticionArrancada = true; }
            new Thread(Reloj) { IsBackground = true, Name = "teclas: repeticion" }.Start();
        }

        // ---- pruebas: teclas y raton a su hora ----
        // S:VK (apretar y soltar), S:VK1+VK2 (VK1 apretada mientras se aprieta VK2: 17+114 = Ctrl+F3), S:raton:X:Y (llevar la flecha),
        // S:clic:X:Y (llevarla y hacer clic con el izquierdo; clicd, con el derecho), S:rueda:N (N muescas), S:toca:NOMBRE (clic en el centro de la pieza que se llama
        // NOMBRE en la hoja de encima -las de la ventana de ajustes: «Unica:<nombre del mando>», «UnicaSeccion:<id>», «UnicaPestana<N>»,
        // «UnicaListo», «UnicaVolver»-; el nombre sin comas; si no esta, se apunta en la salida y no se hace nada).
        internal static void Programadas(string lista)
        {
            if (string.IsNullOrEmpty(lista)) return;
            List<KeyValuePair<double, string>> l = new List<KeyValuePair<double, string>>();
            foreach (string e in lista.Split(','))
            {
                int k = e.IndexOf(':'); double s;
                if (k > 0 && double.TryParse(e.Substring(0, k), NumberStyles.Float, CultureInfo.InvariantCulture, out s))
                {
                    string v = e.Substring(k + 1);
                    int m = v.IndexOf('~'), ms;
                    if (m > 0 && int.TryParse(v.Substring(m + 1), out ms))   // S:VK~MS: apretarla y soltarla MS despues
                    {
                        l.Add(new KeyValuePair<double, string>(s * 1000.0, "baja:" + v.Substring(0, m)));
                        l.Add(new KeyValuePair<double, string>(s * 1000.0 + ms, "suelta:" + v.Substring(0, m)));
                    }
                    else l.Add(new KeyValuePair<double, string>(s * 1000.0, v));
                }
            }
            l.Sort((a, b) => a.Key.CompareTo(b.Key));
            new Thread(delegate ()
            {
                foreach (KeyValuePair<double, string> p in l)
                {
                    double espera = p.Key - PantallaRocola.AhoraMs;
                    if (espera > 0) Thread.Sleep((int)espera);
                    string[] q = p.Value.Split(':');
                    if ((q[0] == "raton" || q[0] == "clic" || q[0] == "clicd") && q.Length == 3)
                    {
                        int x = int.Parse(q[1]), y = int.Parse(q[2]);
                        PantallaRocola.Entrada(delegate { PantallaRocola.RatonEn(x, y); });
                        if (q[0] == "clic" || q[0] == "clicd")
                        {
                            // (AR, 4-12-2026) clicd = el clic DERECHO (el menu del gestor de archivos)
                            BotonRaton bt = q[0] == "clic" ? BotonRaton.Left : BotonRaton.Right;
                            Thread.Sleep(30); PantallaRocola.Entrada(delegate { PantallaRocola.RatonBoton(bt, true); });
                            Thread.Sleep(60); PantallaRocola.Entrada(delegate { PantallaRocola.RatonBoton(bt, false); });
                        }
                        continue;
                    }
                    if (q[0] == "toca" && p.Value.Length > 5)
                    {
                        string nombre = p.Value.Substring(5); bool esta = false;
                        PantallaRocola.Entrada(delegate
                        {
                            System.Drawing.Point? c = Hoja.CentroDeLaPieza(nombre);
                            if (c.HasValue) { esta = true; PantallaRocola.RatonEn(c.Value.X, c.Value.Y); }
                            else Console.Error.WriteLine("ROCOLA_PULSA toca: no hay una pieza «" + nombre + "» a la vista");
                        });
                        Thread.Sleep(30); PantallaRocola.Entrada(delegate { if (esta) PantallaRocola.RatonBoton(BotonRaton.Left, true); });
                        Thread.Sleep(60); PantallaRocola.Entrada(delegate { if (esta) PantallaRocola.RatonBoton(BotonRaton.Left, false); });
                        continue;
                    }
                    if (q[0] == "rueda" && q.Length == 2) { int m = int.Parse(q[1]); PantallaRocola.Entrada(delegate { PantallaRocola.RatonRueda(m); }); continue; }
                    if ((q[0] == "baja" || q[0] == "suelta") && q.Length == 2)
                    {
                        // mantenida: llega como una tecla de verdad (WM_KEYDOWN, y repetida a los 500 ms como en XP, hasta soltarla)
                        int vk; if (!int.TryParse(q[1], out vk)) continue;
                        bool abajo = q[0] == "baja";
                        ArrancaRepeticion();
                        lock (candado)
                        {
                            pruebaAbajo[vk & 0xFF] = abajo;   // (su estado fisico: Fisica)
                            if (abajo) Motor.BajaPrueba(vk); else Motor.SubePrueba(vk);   // (dentro del candado: ver Lee)
                            if (abajo) senalRepite.Set();
                        }
                        continue;
                    }
                    string[] teclas = p.Value.Split('+');
                    Tecla mod = teclas.Length == 2 ? (Tecla)int.Parse(teclas[0]) : Tecla.None;
                    Tecla t = (Tecla)int.Parse(teclas[teclas.Length - 1]);
                    if (mod != Tecla.None) { DePrueba(mod, true); Thread.Sleep(30); }
                    DePrueba(t, true);
                    Thread.Sleep(60);
                    DePrueba(t, false);
                    if (mod != Tecla.None) { Thread.Sleep(30); DePrueba(mod, false); }
                }
            }) { IsBackground = true, Name = "teclas de prueba" }.Start();
        }

        // (revision 51, K7) un eventN que se abre y falla al leer enseguida (menos de 1 s, dos veces seguidas) no se reabre cada 250 ms (un hilo nuevo cada
        // vez): se deja en paz 30 s
        private static readonly Dictionary<string, long> abiertoDesde = new Dictionary<string, long>(), noAntesDe = new Dictionary<string, long>();
        private static readonly Dictionary<string, int> rapidas = new Dictionary<string, int>();
        // (la 65) pero solo si es EL MISMO archivo: la placa que de verdad se corta y vuelve (un cable flojo) trae otro recien creado, y con dos cortes seguidos de menos
        // de 1 s la rocola se quedaba 30 s sorda: las monedas de ese rato se perdian. nacio: cuando se creo el que se abrio
        private static readonly Dictionary<string, long> nacio = new Dictionary<string, long>();
        private static long Nacio(string ruta) { try { return File.GetCreationTimeUtc(ruta).Ticks; } catch { return 0; } }
        // (la 55, MEMORIA4) los aparatos que no tienen NINGUNA tecla, raton ni eje (solo EV_SW: las tomas de audio y del HDMI) no se leen: sin hilo ni descriptor, y no se vuelven a abrir cada
        // 250 ms mientras su archivo siga ahi (si el aparato se va y otro toma ese eventN, se mira de nuevo). El boton de encendido y los de volumen tienen EV_KEY: siguen.
        private static readonly HashSet<string> sinEntrada = new HashSet<string>();
        // (la 65) Se pregunta lo mismo cada 250 ms, pero la lista de la carpeta (sus textos: basura para la limpieza de memoria, toda la noche) solo se hace si la
        // carpeta CAMBIO (su fecha: cambia al aparecer o quitarse un aparato), si un aparato se cerro o no se dejo abrir, o cada 2 s por si acaso.
        private static long carpetaVista; private static int sinListar;
        private static int vuelveAMirar = 1;   // (1: hay que listar aunque la carpeta no haya cambiado)
        private static bool HayQueMirar(string carpeta)
        {
            long t = Directory.GetLastWriteTimeUtc(carpeta).Ticks;
            if (Interlocked.Exchange(ref vuelveAMirar, 0) == 0 && t == carpetaVista && ++sinListar < 8) return false;
            carpetaVista = t; sinListar = 0;
            return true;
        }
        private static void AbreNuevos(string carpeta)
        {
            string[] dev;
            try { dev = Directory.GetFiles(carpeta, "event*"); } catch { return; }
            if (sinEntrada.Count > 0)
            {
                bool hay = false;
                foreach (string x in dev) if (sinEntrada.Contains(x)) { hay = true; break; }
                if (!hay) sinEntrada.Clear();
                else sinEntrada.RemoveWhere(x => Array.IndexOf(dev, x) < 0);
            }
            foreach (string d in dev)
            {
                if (Path.GetFileName(d).IndexOf('.') >= 0) continue;   // (los archivos de al lado de un aparato fingido: eventN.estado...)
                long hasta, naci, ya;
                lock (candado)
                {
                    if (abiertos.Contains(d)) continue;
                    naci = Nacio(d);
                    if (noAntesDe.TryGetValue(d, out hasta) && Environment.TickCount64 < hasta && nacio.TryGetValue(d, out ya) && ya == naci) { vuelveAMirar = 1; continue; }
                }
                if (sinEntrada.Contains(d)) continue;
                AparatoTeclas a = AparatoTeclas.Abre(d, fingidos);
                if (a == null) { vuelveAMirar = 1; continue; }
                if (a.SinNingunaEntrada)
                {
                    try { a.Flujo.Dispose(); } catch { }
                    sinEntrada.Add(d);
                    TeclasBitacora.Escribe("placa", "no se lee " + a.Describe() + ": solo interruptores (no tiene teclas, raton ni ejes)");
                    continue;
                }
                lock (candado) { abiertos.Add(d); aparatos.Add(a); abiertoDesde[d] = Environment.TickCount64; nacio[d] = naci; }
                TeclasBitacora.Escribe("placa", "aparece " + a.Describe());
                string ruta = d;
                new Thread(delegate ()
                {
                    try { Lee(a); }
                    finally
                    {
                        lock (candado)
                        {
                            abiertos.Remove(ruta); aparatos.Remove(a); vuelveAMirar = 1;
                            long desde; int r;
                            bool rapido = abiertoDesde.TryGetValue(ruta, out desde) && Environment.TickCount64 - desde < 1000;
                            rapidas.TryGetValue(ruta, out r);
                            r = rapido ? r + 1 : 0;
                            if (r >= 2) { noAntesDe[ruta] = Environment.TickCount64 + 30000; r = 0; TeclasBitacora.Escribe("placa", ruta + ": se abre y falla enseguida dos veces; se deja 30 s"); }
                            rapidas[ruta] = r;
                        }
                        try { a.Flujo.Dispose(); } catch { }
                        TeclasBitacora.Escribe("placa", "se fue " + a.Describe());
                    }
                }) { IsBackground = true, Name = "teclas " + Path.GetFileName(d) }.Start();
            }
        }

        // EL RATON (y las pantallas tactiles): movimiento, rueda y botones, juntados por cada SYN_REPORT, a la pantalla (PantallaRocola.Raton*).
        private const int EV_SYN = 0, EV_REL = 2, EV_ABS = 3, BTN_LEFT = 0x110, BTN_RIGHT = 0x111, BTN_MIDDLE = 0x112, BTN_TOUCH = 0x14A;
        [System.Runtime.InteropServices.DllImport("libc", SetLastError = true)] private static extern int ioctl(IntPtr fd, uint pedido, int[] info);
        private static bool Limites(FileStream f, int eje, out int min, out int max)
        {
            min = max = 0;
            try { int[] i = new int[6]; if (ioctl(f.SafeFileHandle.DangerousGetHandle(), 0x80184540u + (uint)eje, i) < 0) return false; min = i[1]; max = i[2]; return max > min; }   // EVIOCGABS
            catch { return false; }
        }

        // (revision 51, K5) tras un SYN_DROPPED tambien los botones del raton y del tactil: el soltar que se perdio se entrega (el apretar no se inventa)
        private static void SueltaBotonesDeRaton(AparatoTeclas a, HashSet<BotonRaton> abajoBotones)
        {
            if (abajoBotones.Count == 0) return;
            byte[] bits = new byte[96];
            if (!a.Estado(bits)) return;
            foreach (BotonRaton b in new List<BotonRaton>(abajoBotones))
            {
                bool abajo = b == BotonRaton.Right ? AparatoTeclas.Abajo(bits, BTN_RIGHT)
                    : b == BotonRaton.Middle ? AparatoTeclas.Abajo(bits, BTN_MIDDLE)
                    : AparatoTeclas.Abajo(bits, BTN_LEFT) || AparatoTeclas.Abajo(bits, BTN_TOUCH);
                if (abajo) continue;
                abajoBotones.Remove(b);
                BotonRaton bs = b;
                PantallaRocola.Entrada(delegate { PantallaRocola.RatonBoton(bs, false); });
                TeclasBitacora.Escribe("dropped", a.Ruta + ": SYN_DROPPED: soltar corregido de un boton del raton");
            }
        }

        // struct input_event de 64 bits: tiempo (16 bytes), tipo (2), codigo (2), valor (4) = 24 bytes
        private static void Lee(AparatoTeclas a)
        {
            FileStream f = a.Flujo;
            byte[] e = new byte[24];
            int dx = 0, dy = 0, ax = -1, ay = -1, xmin = 0, xmax = 0, ymin = 0, ymax = 0; bool absVisto = false, conAbs = false;
            HashSet<BotonRaton> abajoBotones = new HashSet<BotonRaton>();
            long ultimoUs = 0, dropUs = 0; int tirados = 0;   // (K4) la hora del ultimo evento bueno, la del aviso y los eventos tirados hasta el SYN_REPORT
            try
            {
                while (true)
                {
                    int n = 0;
                    a.Procesando = 0;   // (la 55, SP) esperando un evento: nada leido que atender (TeclasMotor.Concilia)
                    try { while (n < 24) { int k = f.Read(e, n, 24 - n); if (k <= 0) return; n += k; } }
                    catch { return; }   // se desconecto
                    a.Procesando = 1;
                    int tipo = BitConverter.ToUInt16(e, 16), codigo = BitConverter.ToUInt16(e, 18), valor = BitConverter.ToInt32(e, 20);
                    if (tipo == EV_FALSO_DESCONECTA && a.Falso) return;   // (pruebas) el aparato fingido se desconecto
                    // SYN_DROPPED: el nucleo perdio eventos (se lleno el buffer del aparato). Segun la documentacion de evdev: tirar lo que venga
                    // hasta el siguiente SYN_REPORT y releer el estado completo (TeclasMotor.Resincroniza).
                    long horaUs = BitConverter.ToInt64(e, 0) * 1000000L + BitConverter.ToInt64(e, 8);
                    if (tipo == EV_SYN && codigo == SYN_DROPPED)
                    {
                        a.Descarta = true; dx = dy = 0; ax = ay = -1; dropUs = horaUs; tirados = 0;
                        continue;
                    }
                    if (a.Descarta)
                    {
                        if (tipo == EV_SYN && codigo == 0)
                        {
                            a.Descarta = false;
                            string perdido = "; " + (ultimoUs != 0 && dropUs > ultimoUs ? "sin eventos buenos desde hacia " + ((dropUs - ultimoUs) / 1000).ToString(CultureInfo.InvariantCulture) + " ms; " : "")
                                + tirados.ToString(CultureInfo.InvariantCulture) + " eventos tirados hasta el SYN_REPORT, " + ((horaUs - dropUs) / 1000).ToString(CultureInfo.InvariantCulture) + " ms despues del aviso";
                            lock (candado) { Motor.Resincroniza(a, perdido); senalRepite.Set(); }
                            SueltaBotonesDeRaton(a, abajoBotones);   // (K5)
                        }
                        else tirados++;
                        continue;
                    }
                    ultimoUs = horaUs;
                    if (tipo == EV_REL)
                    {
                        if (codigo == 0) dx += valor; else if (codigo == 1) dy += valor;
                        else if (codigo == 8 && valor != 0) { int m = valor; PantallaRocola.Entrada(delegate { PantallaRocola.RatonRueda(m); }); }   // REL_WHEEL
                        continue;
                    }
                    if (tipo == EV_ABS && (codigo == 0 || codigo == 1))
                    {
                        if (!absVisto) { absVisto = true; conAbs = Limites(f, 0, out xmin, out xmax) & Limites(f, 1, out ymin, out ymax); }
                        if (conAbs) { if (codigo == 0) ax = valor; else ay = valor; }
                        continue;
                    }
                    if (tipo == EV_SYN && codigo == 0)
                    {
                        if (dx != 0 || dy != 0) { int mx = dx, my = dy; dx = dy = 0; PantallaRocola.Entrada(delegate { PantallaRocola.RatonMueve(mx, my); }); }
                        if (conAbs && (ax >= 0 || ay >= 0))
                        {
                            int px = ax, py = ay, x0 = xmin, x1 = xmax, y0 = ymin, y1 = ymax; ax = ay = -1;
                            PantallaRocola.Entrada(delegate
                            {
                                int pw = PantallaRocola.Ancho, ph = PantallaRocola.Alto;
                                PantallaRocola.RatonEn(px < 0 ? PantallaRocola.Flecha.X : (int)((px - x0) * (long)(pw - 1) / (x1 - x0)), py < 0 ? PantallaRocola.Flecha.Y : (int)((py - y0) * (long)(ph - 1) / (y1 - y0)));
                            });
                        }
                        continue;
                    }
                    if (tipo != EV_KEY) continue;
                    if (valor == 2)
                    {
                        // la repeticion del PROPIO nucleo: su latido (mientras el cree la tecla abajo la manda; la repeticion que ve la rocola sigue
                        // siendo la de XP, pero solo mientras haya latido: TeclasMotor). (la 55) Con su hora: una moneda cuyo soltar el nucleo no
                        // vio le llega asi, y el motor la cuenta (TeclasMotor.Latido)
                        if (codigo < 0x110 || codigo >= 0x160) lock (candado) { Motor.Latido(a, codigo, horaUs); senalRepite.Set(); }
                        continue;
                    }
                    if (codigo == BTN_LEFT || codigo == BTN_RIGHT || codigo == BTN_MIDDLE || codigo == BTN_TOUCH)
                    {
                        BotonRaton b = codigo == BTN_RIGHT ? BotonRaton.Right : codigo == BTN_MIDDLE ? BotonRaton.Middle : BotonRaton.Left;
                        bool baja = valor == 1;
                        if (baja) abajoBotones.Add(b); else abajoBotones.Remove(b);
                        PantallaRocola.Entrada(delegate { PantallaRocola.RatonBoton(b, baja); });
                        continue;
                    }
                    if (codigo >= 0x110 && codigo < 0x160) continue;   // otros botones de raton y de mando (no son teclas)
                    if (!RocolaOs.Activo && VolumenTeclas.Atiende(codigo, valor == 1)) continue;   // (22-11-2026) subir y bajar el volumen: en XP lo hacia Windows
                    long us = BitConverter.ToInt64(e, 0) * 1000000L + BitConverter.ToInt64(e, 8);   // la hora que el nucleo le puso al evento
                    lock (candado)
                    {
                        // (port nativo: la tecla se entrega dentro del candado de la repeticion, asi una repeticion nunca llega despues de
                        // soltarla, como en Windows). «Repetida» ya NO se deduce de la tabla de la rocola: un valor 1 del nucleo siempre es una
                        // pulsacion nueva (TeclasMotor.Baja).
                        horaDelEvento = us;
                        try { Motor.Tecla(a, codigo, valor == 1, us); } finally { horaDelEvento = 0; }
                        senalRepite.Set();
                    }
                }
            }
            finally
            {
                lock (candado) { aparatos.Remove(a); }
                foreach (BotonRaton b in abajoBotones)
                {
                    BotonRaton bs = b;
                    PantallaRocola.Entrada(delegate { PantallaRocola.RatonBoton(bs, false); });
                }
                // sus teclas abajo se sueltan (menos las que otro aparato aun tenga apretadas)
                lock (candado) { Motor.QuitaAparato(a); senalRepite.Set(); }
            }
        }

        // EL RELOJ DE LAS TECLAS: la repeticion, la conciliacion de las teclas apretadas y el tope de 20 s (TeclasMotor.Tick); duerme hasta que
        // algo le toca
        private static void Reloj()
        {
            while (true)
            {
                int espera;
                lock (candado) espera = Motor.ProximaEspera();
                if (espera < 0) { senalRepite.WaitOne(); continue; }
                if (espera > 0) senalRepite.WaitOne(espera);
                lock (candado) Motor.Tick();
            }
        }
    }
}
