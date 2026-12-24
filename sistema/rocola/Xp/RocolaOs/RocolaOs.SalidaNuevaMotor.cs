// ROCOLA OS (cadena de audio nueva, 27-11-2026; CADENA_NUEVA.md §4 y decisiones D10-D13; CADENA_NUEVA_salida.md): EL MOTOR DE LA SALIDA NUEVA.
// Un hilo propio (en la prioridad mas alta de la rocola, como la salida de XP) que tiene la tarjeta SIEMPRE ABIERTA y le da un periodo cada
// vez que tiene sitio: la suma de las fuentes enchufadas (RocolaOs.SalidaNuevaCliente.cs: la cancion que suena y su relevo, la de Spotify,
// el sonido del video, el tono de la medida) o ceros si no hay nada. Asi entre canciones, al saltar, con Spotify, con videos y con la rocola
// callada la tarjeta sigue recibiendo su flujo y el convertidor S/PDIF no pierde el enganche (el CS8416 tarda 4-11 ms en engancharse y el
// CS4344 unos 45 ms; sin ceros delante, el arranque da un golpe). Al abrir, 1 s de ceros antes de la musica (P11 del 28-11-2026: un
// convertidor en frio tarda en asentarse; antes 0,5 s).
//
// LA CUENTA DE CADA PERIODO, en coma flotante y en este orden: la suma de las fuentes (cada una por su ganancia, con una rampa de 20 ms si
// cambia) -> [la salud: las muestras sobre el techo C de la cadena, antes del volumen del dueno; solo se cuentan, P11 del 28-11-2026]
// -> EL VOLUMEN DEL DUENO (los botones de atras: en dB, 1 dB por toque, con una rampa de 10 ms; el silencio, igual) -> LA PROTECCION
// en 0 dBFS (un recorte duro que no deberia actuar nunca: si actua, se cuenta -muestras y veces- y se apunta) -> LA UNICA CUANTIZACION, a 24
// bits con tramado TPDF de un escalon (S32_LE con los 8 de abajo en 0, o S24_3LE; si la tarjeta solo da 16, a 16 con su TPDF, como XP).
// 44 100 Hz FIJOS: lo que viene a otra frecuencia ya lo convirtio la fuente con el sinc de XP.
//
// LA TARJETA (RocolaOs.SalidaNuevaTarjetas.cs): por su NOMBRE de ALSA (hw:CARD=id,DEV=n: sin «plug»), la guardada en rocola_tarjeta.txt o,
// en automatico, la USB si hay una (el SMSL PO100 del dueno) y si no la primera que no sea HDMI. Su control de volumen, si tiene, se pone UNA
// vez al 100 % (0 dB) y no se toca mas. Si la guardada no esta, se avisa (bitacora y hoja Sonido) y se usa la mejor que haya, y cada 2 s se
// mira si volvio. Si al arrancar no abre ninguna por hw: (no acepta 44,1 kHz ni ninguno de los tres formatos), se rinde: esta sesion la
// rocola suena por el camino de XP (plughw y 16 bits) y lo apunta. Si se cae a media sesion (se desenchufo), las fuentes lanzan ENODEV (lo
// que XP trata como «fallo el aparato»: espera y retoma la misma cancion) y el motor la vuelve a buscar cada segundo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    // LO QUE SE LE PUEDE ENCHUFAR AL MOTOR EN EXCLUSIVA (el tono de la medida del convertidor): mientras esta, la musica sigue su curso en
    // silencio y no hay volumen del dueno ni proteccion
    internal interface ISalidaNuevaGenerador { int Genera(float[] mezcla, int cuadros); }

    internal static partial class SalidaNueva
    {
        internal const string NombreFuncion = "salida_nueva";
        internal const int Tasa = 44100, Canales = 2;
        internal const int VolumenMinDb = -60, VolumenMaxDb = 0;

        // ---------- el estado (desde cualquier hilo) ----------
        internal static volatile bool Arrancada;   // se pidio la salida nueva en esta sesion (salida_nueva encendida)
        internal static volatile bool Abierta;     // hay tarjeta abierta ahora
        internal static volatile bool Caida;       // la tarjeta se fue: las fuentes lanzan ENODEV
        internal static volatile bool Rendida;     // no abrio por hw: al arrancar: esta sesion, el camino de XP
        private static volatile bool parar;
        // (la 55, DW) la revision de las tarjetas espera aqui en vez de despertar cada 100 ms para mirar «parar» (Para lo senala)
        private static readonly ManualResetEventSlim pararSenal = new ManualResetEventSlim(false);
        private static Thread hilo;
        private static readonly ManualResetEventSlim primeraVez = new ManualResetEventSlim(false);

        // ---------- las fuentes ----------
        private static readonly object cerrojoFuentes = new object();
        private static volatile SalidaNuevaCliente[] fuentes = new SalidaNuevaCliente[0];
        internal static volatile ISalidaNuevaGenerador Exclusiva;

        // ---------- el volumen del dueno ----------
        private static volatile int volumenDb;
        private static volatile bool mudo;
        private static float volActual = 1f;

        // ---------- lo que se ve (la hoja, la bitacora, vivo.txt) ----------
        internal static string PcmNombre = "", TarjetaId = "", TarjetaNombre = "", ControlHw = "", Aviso = "", Motivo = "";
        internal static int TarjetaNumero = -1, Dispositivo = -1, FormatoAbierto, TasaAbierta, PeriodoAbierto, BuferAbierto;
        internal static bool TarjetaUsb;
        internal static long Aperturas, Xruns, Caidas;
        internal static long ProteccionMuestras, ProteccionVeces;
        private static long proteccionUltima = long.MinValue / 2, proteccionApuntada = long.MinValue / 2, proteccionVecesApuntadas;
        internal static double PicoMax;            // el mayor valor absoluto antes de la proteccion (desde que abrio)
        // LA SALUD (P11, 28-11-2026; solo se cuenta, no toca el sonido; RocolaOs.SalidaNuevaSalud.cs): lo que paso del techo C de la cadena
        // (techo_dbtp=, con 0,1 dB de holgura) en lo que dan las fuentes, ANTES del volumen del dueno (lo que la cadena promete); nunca las
        // pruebas que ocupan la salida solas (los tonos de la medida, la senal del amplificador, el ruido por bandas)
        internal static volatile float TechoLineal = 0.8913f;   // (-1 dBTP + 0,1 dB de holgura; lo pone el latido)
        internal static long SobreTechoMuestras, SobreTechoVeces;
        internal static double PicoMusicaMax;      // el mayor valor absoluto de lo que dan las fuentes, antes del volumen del dueno (sin las pruebas)
        private static long sobreTechoUltima = long.MinValue / 2;

        // ---------- lo sonado en la tarjeta ----------
        private static readonly object cerrojoSonado = new object();
        private static long escritosTarjeta, sonadoBase, sonadoTs;
        private static bool sonando;
        // Lo que ya sono en la tarjeta (cuadros desde que se abrio): lo escrito menos lo que tenia por delante al escribir, mas lo que paso desde
        // entonces (sin pasar de lo escrito). Las fuentes lo usan para contestar Sonado sin llamar a ALSA desde otro hilo.
        internal static long SonadoTarjeta()
        {
            lock (cerrojoSonado)
            {
                if (!sonando) return sonadoBase;
                long est = sonadoBase + (Stopwatch.GetTimestamp() - sonadoTs) * Tasa / Stopwatch.Frequency;
                return Math.Min(est, escritosTarjeta);
            }
        }
        // CUANDO SUENA (o sono) un cuadro de la tarjeta, en marcas de Stopwatch: por lo ultimo que dijo la tarjeta (lo que tenia por delante al
        // escribir). false si aun no corre. Para la medida del retraso de ida y vuelta (RocolaOs.SalidaNuevaMide.cs): se pregunta al generar el
        // chasquido (el cuadro va unos 200 ms por delante: la deriva entre relojes ahi no cuenta)
        internal static bool TiempoDeCuadro(long cuadro, out long marcas)
        {
            lock (cerrojoSonado)
            {
                marcas = 0;
                if (sonadoTs == 0) return false;
                marcas = sonadoTs + (long)((cuadro - sonadoBase) * (double)Stopwatch.Frequency / Tasa);
                return true;
            }
        }
        // Lo que tarda en oirse lo que se le da ahora a la tarjeta (su bufer), en ms
        internal static int RetrasoTarjetaMs { get { return BuferAbierto > 0 ? BuferAbierto * 1000 / Tasa : BuferMs; } }

        // ---------- los ajustes del motor (los pone Arranca) ----------
        internal static int BuferMs = 300, PeriodoMs = 20;   // (la 55: 300 de fabrica, la clave salida_nueva_bufer_ms)
        internal static string PcmFijo;            // (pruebas: ROCOLA_SALIDA_NUEVA_PCM) este dispositivo, tal cual
        internal static int TarjetaFija = -1;      // (pruebas) su numero para amixer
        internal static float GananciaPrueba = 1f; // (pruebas: ROCOLA_SALIDA_NUEVA_GANANCIA_DB) para hacer actuar la proteccion

        // ================================================================== ARRANCAR Y PARAR
        // EL MOTOR ARRANCA (en su hilo) y se espera, como mucho «esperaMs», a la primera vez que intenta abrir: true si abrio. Lo llama el
        // arranque de la funcion (antes de ensenarse la ventana: la espera es antes de que se vea nada) y la orden de consola.
        internal static bool Arranca(int esperaMs)
        {
            if (hilo != null) return Abierta;
            Arrancada = true; parar = false; pararSenal.Reset();
            hilo = RocolaOs.Hilo("salida-nueva", ThreadPriority.Highest, Bucle);
            RocolaOs.Hilo("salida-nueva-revisa", Revisa);   // (30-11-2026, rendimiento) la revision de las tarjetas, fuera del hilo del motor
            primeraVez.Wait(Math.Max(0, esperaMs));
            return Abierta;
        }
        internal static void Para()
        {
            parar = true; pararSenal.Set();
            Thread h = hilo;
            if (h != null && h != Thread.CurrentThread) { try { h.Join(1500); } catch { } }
        }

        // ================================================================== LAS FUENTES
        // UNA FUENTE NUEVA (lo que en XP era abrir la tarjeta): null si la salida nueva no va (sin arrancar o rendida: el camino de XP). Si la
        // tarjeta esta caida, ErrorAlsa con ENODEV (XP espera y lo vuelve a intentar).
        internal static SalidaNuevaCliente Abre(string nombre, WaveFormat formato, int cuadrosBloque, int bloques)
        {
            if (!Arrancada || Rendida) return null;
            if (!Abierta || Caida) throw new ErrorAlsa(-ErrorAlsa.ENODEV, "salida_nueva (" + (Motivo.Length > 0 ? Motivo : "la tarjeta aun no abre") + ")");
            SalidaNuevaCliente c = new SalidaNuevaCliente(nombre, formato, cuadrosBloque, bloques);
            Enchufa(c);
            return c;
        }
        internal static void Enchufa(SalidaNuevaCliente c)
        {
            // LA MUSICA MANDA: una prueba que ocupa la salida sola (el ruido por bandas, los tonos de la medida) se corta en cuanto algo nuevo
            // quiere sonar (una cancion pagada, un video, la prueba de bocinas de Ctrl+F3): nada que se haya pedido suena callado.
            ISalidaNuevaGenerador ex = Exclusiva;
            if (ex != null)
            {
                SueltaPrueba(ex);
                RocolaOs.Apunta(NombreFuncion, "la prueba de sonido se corta: empieza a sonar " + c.Nombre + " (la musica no se queda callada)");
            }
            lock (cerrojoFuentes)
            {
                SalidaNuevaCliente[] n = new SalidaNuevaCliente[fuentes.Length + 1];
                Array.Copy(fuentes, n, fuentes.Length); n[fuentes.Length] = c;
                fuentes = n;
            }
        }
        private static void QuitaCerradas()
        {
            lock (cerrojoFuentes)
            {
                // (la 55, SONIDO6) este hilo no debe pedir memoria en estado estable: se cuenta primero lo que se queda (sin reservar nada) y solo si algo se va se arma el arreglo nuevo
                int quedan = 0;
                foreach (SalidaNuevaCliente c in fuentes) if (!(c.Cerrada && c.Vacio)) quedan++;
                if (quedan == fuentes.Length) return;
                if (quedan == 0) { fuentes = Array.Empty<SalidaNuevaCliente>(); return; }
                SalidaNuevaCliente[] n = new SalidaNuevaCliente[quedan];
                int k = 0;
                foreach (SalidaNuevaCliente c in fuentes) if (!(c.Cerrada && c.Vacio) && k < quedan) n[k++] = c;
                if (k == quedan) fuentes = n;
            }
        }
        internal static int FuentesVivas { get { int n = 0; foreach (SalidaNuevaCliente c in fuentes) if (!c.Cerrada) n++; return n; } }
        internal static SalidaNuevaCliente[] Fuentes { get { return fuentes; } }

        // ================================================================== EL VOLUMEN DEL DUENO
        internal static int VolumenDb { get { return volumenDb; } }
        internal static bool Mudo { get { return mudo; } }
        internal static void PonVolumen(int db, bool silencio) { volumenDb = Math.Max(VolumenMinDb, Math.Min(VolumenMaxDb, db)); mudo = silencio; }

        // ================================================================== EL HILO
        private static SalidaNuevaPcm pcm;
        private static int cerosQuedan;
        private static float[] mezcla = new float[0];
        private static byte[] bytes = new byte[0];
        private static uint azar = 0x9E3779B9u;

        private static void Bucle()
        {
            HilosRocola.Nombra("audio (salida nueva)");
            TiempoRealPide();   // (5-12-2026, la 48.1) este hilo, y solo este, en tiempo real con su seguro (RocolaOs.SalidaNuevaTiempoReal.cs)
            int intentos = 0;
            long ultimaMirada = 0;
            int sinSitio = 0;
            long haySinDarDesde = 0;   // (2-12-2026) desde cuando la tarjeta dice que hay sitio y no da ninguno (0 = no pasa)
            while (!parar)
            {
                try
                {
                    TiempoRealVigila();   // (5-12-2026) el seguro: si gasta de mas, frena 2 s; si vuelve a pasar en 10 s, deja el tiempo real
                    if (FingeGiro()) continue;   // (solo pruebas: ROCOLA_SN_FINGE_GIRO)
                    if (SoltadaParaVideo)
                    {   // (sin videos por la rocola: mpv tiene la tarjeta mientras dura el video)
                        if (pcm != null) { Cierra("se suelta para un video", false, true); RocolaOs.Apunta(NombreFuncion, "tarjeta suelta para el video (mpv la usa directo)"); }
                        Thread.Sleep(20);
                        continue;
                    }
                    if (pcm == null)
                    {
                        bool primera = !primeraVez.IsSet;
                        if (AbreLaTarjeta(primera)) { abiertaEn = Environment.TickCount64; intentos = 0; sinSitio = 0; haySinDarDesde = 0; ritmoDesde = 0; primeraVez.Set(); continue; }
                        // (28-11-2026) ya no se rinde al camino de XP: AbreLaTarjeta probo sus respaldos (plughw, la del lanzador, default); si
                        // ninguno abre, se espera y se reintenta (Rendida se queda en false: CADENA_NUEVA.md, «La cadena vieja borrada»)
                        if (primera) primeraVez.Set();
                        intentos++;
                        DrenaSinTarjeta(intentos < 10 ? 1000 : 3000);
                        continue;
                    }
                    // cada 2 s: se limpian las fuentes cerradas. La revision de las tarjetas (si volvio la guardada, la USB, la elegida) ya no es de este
                    // hilo (30-11-2026, rendimiento): la hace Revisa y deja su pedido en cambioPedido; aqui solo se mira y se cierra con fundido
                    long ahora = Environment.TickCount64;
                    if (ahora - ultimaMirada >= 2000) { ultimaMirada = ahora; QuitaCerradas(); }
                    PedidoCambio pedido = cambioPedido;
                    if (pedido != null)
                    {
                        cambioPedido = null;
                        if (pedido.Generacion == generacion) { Cierra(pedido.Motivo, false, true); continue; }
                    }
                    long libres = pcm.Libres();
                    if (libres < 0) { Pierde((int)libres, "snd_pcm_avail"); continue; }
                    CortesAntesDeMezclar();   // (1-12-2026, S1) un corte recuperado en Libres o en Espera: se anota y el periodo que viene entra con rampa
                    AlRitmo();
                    if (libres < PeriodoAbierto)
                    {
                        int w = pcm.Espera(100);
                        if (w < 0) { Pierde(w, "snd_pcm_wait"); continue; }
                        if (w == 0 && pcm.Corriendo) { if (++sinSitio >= 30) { Pierde(-SalidaNuevaPcm.EIO, "la tarjeta dejo de pedir sonido (3 s)"); sinSitio = 0; } }
                        else sinSitio = 0;
                        // (2-12-2026) UNA TARJETA QUE DICE QUE HAY SITIO Y NO DA NINGUNO: la espera vuelve al momento (w > 0) y no cabe ni un
                        // periodo, una y otra vez. El seguro de arriba no la veia (solo cuenta las esperas que se acaban) y el hilo se quedaba
                        // dando vueltas con un nucleo entero y la rocola MUDA para siempre (visto con la tarjeta de las pruebas, que se tragaba
                        // un corte: Pruebas/Windows/alsa/reloj.c). Una tarjeta sana da un periodo de sitio cada 20 ms: a los 3 s seguidos asi
                        // se da por perdida y se vuelve a abrir, como la que deja de pedir. Mientras, a los 5 ms ya no se gira en vacio (5-12-2026:
                        // antes 50; con el hilo en tiempo real, 50 ms girando serian 50 ms de un nucleo sin dar paso a nadie).
                        if (w > 0)
                        {
                            if (haySinDarDesde == 0) haySinDarDesde = ahora;
                            else if (ahora - haySinDarDesde >= 3000) { Pierde(-SalidaNuevaPcm.EIO, "la tarjeta dice que hay sitio y no da ninguno (3 s)"); haySinDarDesde = 0; }
                            else if (ahora - haySinDarDesde >= 5) Thread.Sleep(1);
                        }
                        else haySinDarDesde = 0;
                        continue;
                    }
                    sinSitio = 0; haySinDarDesde = 0;
                    int n = PeriodoAbierto;
                    long tarjeta;
                    lock (cerrojoSonado) tarjeta = escritosTarjeta;
                    CortesPeriodo();
                    Mezcla(n, tarjeta);
                    AnilloLlena(mezcla, n);   // (la 55, B29) los ultimos 20 s para «Sono mal» (RocolaOs.SalidaNuevaAnillo.cs): con algo_paso apagado solo mira que no hay anillo
                    long escritos = 0; int esperaSinSitio = 0; bool falloWrite = false;
                    unsafe
                    {
                        fixed (byte* pBase = bytes)
                        {
                            int bpc = 2 * pcm.BytesPorMuestra;
                            while (escritos < n)
                            {
                                long r = pcm.Escribe(pBase + escritos * bpc, n - (int)escritos);
                                if (r < 0) { Pierde((int)r, "snd_pcm_writei"); falloWrite = true; break; }
                                if (r == 0)
                                {
                                    if (++esperaSinSitio >= 20) { Pierde(-SalidaNuevaPcm.EIO, "snd_pcm_writei (sin sitio)"); falloWrite = true; break; }
                                    int w = pcm.Espera(50);
                                    if (w < 0) { Pierde(w, "snd_pcm_wait"); falloWrite = true; break; }
                                    continue;
                                }
                                esperaSinSitio = 0;
                                escritos += r;
                            }
                        }
                    }
                    if (falloWrite) continue;
                    CortesDespuesDeEscribir();   // (un corte dentro de Escribe: se anota; lo escrito ya iba mezclado)
                    long d = pcm.Retraso();
                    lock (cerrojoSonado)
                    {
                        escritosTarjeta += escritos;
                        sonadoBase = d >= 0 ? Math.Max(sonadoBase, escritosTarjeta - d) : sonadoBase;
                        sonadoTs = Stopwatch.GetTimestamp();
                        sonando = pcm.Corriendo;
                    }
                    Xruns = pcm.Xruns + xrunsAntes + xrunsFingidos;
                }
                catch (Exception ex)
                {
                    RocolaOs.Falla(NombreFuncion, "el hilo de la salida", ex);
                    try { Cierra("fallo del hilo: " + ex.Message, true); } catch { }
                    Thread.Sleep(200);
                }
            }
            try { Cierra("se cierra la rocola", false, true); } catch { }
        }
        private static long xrunsAntes;
        // UNA SALIDA SIN RELOJ (el respaldo «null» de las pruebas, o un dispositivo que se lo traga todo al momento): sin esto el hilo escribiria
        // sin parar. Si lo escrito desde que abrio va mas de un bufer por delante del reloj, se espera lo que sobra.
        // (30-11-2026, revision) SOLO con una salida sin reloj (null, plug:null, file:, pipe: lo dice su nombre). Antes tambien actuaba con una
        // tarjeta de verdad: su cristal (un DAC USB asincrono, +20 ppm) o ntpd mueven el reloj del sistema respecto a ella, la diferencia crece
        // sin parar y a las horas el motor dormia de mas, el colchon se vaciaba y habia xruns. Con una tarjeta real ella marca el ritmo (writei y
        // snd_pcm_wait): nunca se frena desde aqui.
        internal static bool SinReloj(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return false;
            string n = nombre.Trim().ToLowerInvariant();
            if (n.StartsWith("plug:", StringComparison.Ordinal)) n = n.Substring(5);
            return n == "null" || n.StartsWith("null:", StringComparison.Ordinal) || n.StartsWith("file:", StringComparison.Ordinal) || n.StartsWith("pipe", StringComparison.Ordinal);
        }
        internal static volatile bool SinRelojAbierto;
        private static long ritmoDesde, ritmoEscritos;
        private static void AlRitmo()
        {
            if (!SinRelojAbierto) return;
            long ahora = Stopwatch.GetTimestamp();
            long escritos; lock (cerrojoSonado) escritos = escritosTarjeta;
            if (ritmoDesde == 0 || escritos < ritmoEscritos) { ritmoDesde = ahora; ritmoEscritos = escritos; return; }
            double reloj = (ahora - ritmoDesde) * (double)Tasa / Stopwatch.Frequency;
            double adelante = (escritos - ritmoEscritos) - reloj - Math.Max(PeriodoAbierto, BuferAbierto);
            if (adelante > PeriodoAbierto) Thread.Sleep((int)Math.Min(100, adelante * 1000.0 / Tasa));
        }

        private static bool pruebaAntes;   // (la prueba a solas del bloque anterior)
        // LA MEZCLA DE UN PERIODO: las fuentes, el volumen, la proteccion y la cuantizacion (en «bytes»)
        private static void Mezcla(int n, long tarjeta)
        {
            if (mezcla.Length < n * 2) mezcla = new float[n * 2];
            int bpm = pcm.BytesPorMuestra;
            if (bytes.Length < n * 2 * bpm) bytes = new byte[n * 2 * bpm];
            Array.Clear(mezcla, 0, n * 2);
            ISalidaNuevaGenerador ex = Exclusiva;
            bool tal = ex != null;
            bool conVol = ex is SalidaNuevaPruebaSonido ps ? ps.ConVolumenDelDueno : ExclusivaConVolumen;
            EscritosTarjetaSinCerrojo = tarjeta;
            if (cerosQuedan > 0) cerosQuedan -= n;   // (al abrir: 1 s de ceros; las fuentes esperan)
            else
            {
                SalidaNuevaCliente[] fs = fuentes;
                for (int i = 0; i < fs.Length; i++) fs[i].Toma(mezcla, n, tarjeta, tal);
                if (tal) { try { ex.Genera(mezcla, n); } catch (Exception e) { RocolaOs.Falla(NombreFuncion, "la prueba de sonido (o el tono de la medida)", e); SueltaPrueba(ex); } }
            }
            if (tal && !pruebaAntes) RocolaOsRetardoCanal.Vacia();   // (la 59) al empezar una prueba a solas: que el canal retrasado no suelte despues la musica de antes
            pruebaAntes = tal;
            if (!tal) RocolaOsRetardoCanal.Aplica(mezcla, n);   // (55, TEC) la tecnica 9: un canal retrasado (apagada, no toca nada; la 59: se llama siempre para que al quitarla pase con su cruce)
            // el volumen del dueno (rampa de 10 ms) y la prueba
            float objetivo = mudo ? 0f : (float)Math.Pow(10.0, volumenDb / 20.0);
            if (GananciaPrueba != 1f) objetivo *= GananciaPrueba;
            if (tal && !conVol) objetivo = 1f;   // (la medida: tal cual; una prueba de sonido puede pedir el volumen del dueno)
            float v0 = volActual;
            int rampa = v0 == objetivo ? 0 : Math.Min(n, Tasa / 100);
            int recortes = 0, sobre = 0; double pico = PicoMax;
            float techo = tal ? float.MaxValue : TechoLineal, antes = 0f;
            if (rampa > 0 || !VolumenDeGolpe(mezcla, n * 2, objetivo, techo, ref antes, ref pico))   // (la 60) sin rampa y sin nada raro, de una vez (RocolaOs.SalidaNuevaVectores.cs)
            for (int c = 0; c < n; c++)
            {
                float g = c < rampa ? v0 + (objetivo - v0) * (c + 1) / rampa : objetivo;
                for (int k = 0; k < 2; k++)
                {
                    float x0 = mezcla[c * 2 + k];
                    if (!float.IsFinite(x0)) { x0 = 0f; recortes++; }
                    float a0 = Math.Abs(x0);
                    if (a0 > antes) antes = a0;
                    if (a0 > techo) sobre++;                             // LA SALUD: sobre el techo de la cadena (solo se cuenta)
                    float x = x0 * g;
                    float a = Math.Abs(x);
                    if (a > pico) pico = a;
                    if (a > 1f) { x = x > 0 ? 1f : -1f; recortes++; }   // LA PROTECCION (no deberia actuar nunca)
                    mezcla[c * 2 + k] = x;
                }
            }
            volActual = objetivo;
            PicoMax = pico;
            if (!tal && antes > PicoMusicaMax) PicoMusicaMax = antes;
            if (sobre > 0) SobreElTecho(sobre);
            if (recortes > 0 && !tal) Protegio(recortes);
            if (fundeLen > 0)
            {   // (30-11-2026, revision) el cierre a proposito: media curva de coseno hasta 0 y despues ceros exactos (ver Cierra)
                for (int c = 0; c < n; c++)
                {
                    int idx = fundePos + c;
                    float g = idx < fundeLen ? 0.5f * (1f + (float)Math.Cos(Math.PI * idx / fundeLen)) : 0f;
                    mezcla[c * 2] *= g; mezcla[c * 2 + 1] *= g;
                }
                fundePos += n;
            }
            CortesRampa(n);   // (1-12-2026, S1) tras un corte recuperado, el primer periodo entra en 10 ms con media curva de coseno
            Cuantiza(n);
        }
        // la proteccion actuo: se cuenta (una «vez» nueva si la anterior fue hace mas de 1 s) y se apunta (como mucho cada 10 s)
        private static void Protegio(int muestras)
        {
            long ahora = Environment.TickCount64;
            ProteccionMuestras += muestras;
            if (ahora - proteccionUltima > 1000) ProteccionVeces++;
            proteccionUltima = ahora;
            if (ahora - proteccionApuntada >= 10000)
            {
                proteccionApuntada = ahora;
                RocolaOs.Apunta(NombreFuncion, "ACTUO LA PROTECCION de 0 dBFS (no deberia): " + ProteccionVeces + " veces, " + ProteccionMuestras + " muestras recortadas en total; pico "
                    + (20 * Math.Log10(Math.Max(1e-9, PicoMax))).ToString("+0.0;-0.0", CultureInfo.InvariantCulture) + " dBFS; volumen del dueno " + volumenDb + " dB");
                proteccionVecesApuntadas = ProteccionVeces;
            }
        }
        // lo que dan las fuentes paso del techo de la cadena: se cuenta (una «vez» nueva si la anterior fue hace mas de 1 s); lo apunta el latido
        private static void SobreElTecho(int muestras)
        {
            long ahora = Environment.TickCount64;
            SobreTechoMuestras += muestras;
            if (ahora - sobreTechoUltima > 1000) SobreTechoVeces++;
            sobreTechoUltima = ahora;
        }
        // LA UNICA CUANTIZACION: a 24 bits (o 16) con tramado TPDF de un escalon (el silencio exacto, entre canciones y al abrir, sale en 0 de verdad)
        private static void Cuantiza(int n) { Cuantiza(mezcla, bytes, n * 2, pcm.Formato, ref azar); }   // (de tanda en tanda: RocolaOs.SalidaNuevaVectores.cs)
        private static void CuantizaDeUna(float[] mezcla, byte[] bytes, int desde, int total, int f, ref uint azar)
        {
            uint s = azar;
            if (f == SalidaNuevaPcm.S16_LE)
            {
                for (int i = desde; i < total; i++)
                {
                    if (mezcla[i] == 0f) { bytes[i * 2] = 0; bytes[i * 2 + 1] = 0; continue; }   // (el silencio exacto, sin tramar: ceros de verdad)
                    double t = Tpdf(ref s);
                    int v = (int)Math.Round(mezcla[i] * 32767.0 + t);
                    if (v > 32767) v = 32767; else if (v < -32768) v = -32768;
                    bytes[i * 2] = (byte)v; bytes[i * 2 + 1] = (byte)(v >> 8);
                }
            }
            else
            {
                bool tres = f == SalidaNuevaPcm.S24_3LE;
                for (int i = desde; i < total; i++)
                {
                    double t = mezcla[i] == 0f ? 0.0 : Tpdf(ref s);   // (el silencio exacto, sin tramar: ceros de verdad)
                    int v = (int)Math.Round(mezcla[i] * 8388607.0 + t);
                    if (v > 8388607) v = 8388607; else if (v < -8388608) v = -8388608;
                    if (tres) { int o = i * 3; bytes[o] = (byte)v; bytes[o + 1] = (byte)(v >> 8); bytes[o + 2] = (byte)(v >> 16); }
                    else { int o = i * 4, w = v << 8; bytes[o] = (byte)w; bytes[o + 1] = (byte)(w >> 8); bytes[o + 2] = (byte)(w >> 16); bytes[o + 3] = (byte)(w >> 24); }
                }
            }
            azar = s;
        }
        // tramado triangular de un escalon (dos uniformes de xorshift: entre -1 y 1, la suma en el centro)
        private static double Tpdf(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5; uint a = s;
            s ^= s << 13; s ^= s >> 17; s ^= s << 5; uint b = s;
            return (a * (1.0 / 4294967296.0)) - (b * (1.0 / 4294967296.0));
        }

        // SIN TARJETA (se cayo y aun no vuelve): las fuentes lanzan ENODEV y XP espera; el sonido del video y el tono se tiran a su ritmo
        // (para que mpv no se pare esperando)
        private static void DrenaSinTarjeta(int ms)
        {
            long hasta = Environment.TickCount64 + ms;
            float[] tira = new float[Tasa / 50 * 2];
            while (!parar && Environment.TickCount64 < hasta)
            {
                Thread.Sleep(20);
                SalidaNuevaCliente[] fs = fuentes;
                for (int i = 0; i < fs.Length; i++) fs[i].Toma(tira, Tasa / 50, 0, true);
                QuitaCerradas();
            }
        }

        // LA TARJETA SE FUE (o dejo de pedir): se cierra, las fuentes lanzan ENODEV hasta que vuelva y se vuelve a buscar
        private static long abiertaEn, ultimoAvisoPierde;
        private static void Pierde(int error, string donde)
        {
            Caidas++;
            // (52, S2) una tarjeta que abre bien y falla al momento (una USB a medio desconectar) no se reabre sin pausa en este hilo (tiempo real): si duro
            // abierta menos de 2 s se espera ~1 s antes de volver a abrir y se apunta como mucho un renglon por segundo
            bool corta = abiertaEn != 0 && Environment.TickCount64 - abiertaEn < 2000;
            long ahoraP = Environment.TickCount64;
            if (!corta || ahoraP - ultimoAvisoPierde >= 1000)
            {
                ultimoAvisoPierde = ahoraP;
                RocolaOs.Apunta(NombreFuncion, "se perdio la tarjeta " + PcmNombre + " (" + SalidaNuevaPcm.Texto(error) + " en " + donde + "): se vuelve a buscar cada segundo");
            }
            Cierra(donde + ": " + SalidaNuevaPcm.Texto(error), true);
            abiertaEn = 0;
            if (corta) DrenaSinTarjeta(1000);
        }
        private static int fundeLen, fundePos;
        // (30-11-2026, revision) UN CIERRE A PROPOSITO (la rocola que se cierra, otra tarjeta, soltarla para un video; no cuando se cayo: ahi no se
        // puede escribir) NO CORTA lo que la tarjeta tiene en su bufer a media onda (snd_pcm_drop tiraba ~200 ms, y con ellos el fundido de 5 ms de
        // Vacia): se escribe lo siguiente de la mezcla bajando a cero en ~15 ms con media curva de coseno y despues ceros, y se deja que la
        // tarjeta lo toque (snd_pcm_drain con tope de 300 ms) antes de cerrar. Todo con topes duros: el cierre nunca cuelga.
        private static void ApagaSuave()
        {
            SalidaNuevaPcm p = pcm;
            if (p == null) return;
            try
            {
                long limite = Environment.TickCount64 + 120;   // (tope duro de lo que se tarda en poder escribir el fundido)
                fundeLen = Math.Max(16, Tasa * 15 / 1000); fundePos = 0;
                int vueltas = 0;
                while (fundePos < fundeLen + PeriodoAbierto && Environment.TickCount64 < limite && vueltas++ < 8)
                {
                    long libres = p.Libres();
                    if (libres < 0) return;   // (se cayo: sin drain, Dispose cierra)
                    int n = PeriodoAbierto;
                    if (libres < n) { int w = p.Espera(20); if (w < 0) return; continue; }
                    long tarjeta; lock (cerrojoSonado) tarjeta = escritosTarjeta;
                    Mezcla(n, tarjeta);
                    unsafe
                    {
                        fixed (byte* pBase = bytes)
                        {
                            int bpc = 2 * p.BytesPorMuestra; long e = 0; int intentos = 0;
                            while (e < n && intentos++ < 4 && Environment.TickCount64 < limite + 100)
                            {
                                long r = p.Escribe(pBase + e * bpc, n - (int)e);
                                if (r < 0) return;
                                if (r == 0) { if (p.Espera(10) < 0) return; continue; }
                                e += r;
                            }
                            if (e < n) return;
                        }
                    }
                    lock (cerrojoSonado) escritosTarjeta += n;
                }
                // (30-11-2026, revision) se espera a que la tarjeta toque el fundido y se corta con los ceros de despues aun en su bufer (sin
                // snd_pcm_drain: dejarla vaciarse del todo es un XRUN en las que no conocen el vaciado; asi el drop de Dispose solo tira ceros)
                long ceros = fundePos - fundeLen;
                if (ceros > 0)
                {
                    long hasta = Environment.TickCount64 + 300;
                    while (Environment.TickCount64 < hasta)
                    {
                        long d = p.Retraso();
                        if (d < 0 || d <= ceros) break;
                        Thread.Sleep(5);
                    }
                }
            }
            catch { }
            finally { fundeLen = 0; fundePos = 0; }
        }
        private static void Cierra(string porque, bool caida, bool suave = false)
        {
            if (suave && !caida && pcm != null) ApagaSuave();
            generacion++;   // (30-11-2026, rendimiento) un pedido de cambio decidido con la tarjeta de antes ya no vale
            SalidaNuevaPcm p = pcm; pcm = null;
            if (p != null) { xrunsAntes += p.Xruns; try { p.Dispose(); } catch { } }
            Abierta = false;
            if (caida) { Caida = true; Motivo = porque; }
            lock (cerrojoSonado) { sonando = false; }
        }
    }
}
