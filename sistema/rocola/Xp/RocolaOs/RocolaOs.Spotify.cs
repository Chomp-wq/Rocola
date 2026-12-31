// SPOTIFY EN LA ROCOLA (fase 11, grupo spotify-xp): EL NUCLEO, lo que no se ve. Documento: FASE11_spotify-xp.md.
//
// Decision del dueno del 14-11-2026: «Lo de Spotify sera todo en la rocola, nada en el celular». Spotify Soloist (el cliente OFICIAL de
// Spotify para Linux sin pantalla) corre como la bocina de Spotify Connect «Rocola», abierto por su vigilante (rocola-soloist, guion del
// sistema, de otro grupo); su sonido llega por NUESTRO libpulse.so.0 (rocola-pulso) a un anillo de memoria (RocolaOs.SpotifyAnillo.cs) que
// la rocola lee como una cancion mas (RocolaOs.SpotifyFuente.cs); y se le manda por su API local de WebSocket (aqui). Lo que se pide se
// cobra y lleva su turno por el MISMO camino de XP (RocolaOs.SpotifyPide.cs). Nada de esto descifra audio ni imita al cliente oficial: es el
// cliente oficial, y lo nuestro es lo de alrededor.
//
// LOS HILOS (todos de Rocola OS: RocolaOs.Hilo, que lo atrapa todo):
//   «spotify»            el que manda: conecta el WebSocket (lee ws.port de la carpeta de datos de Soloist), atiende los eventos, decide las
//                        reglas (R2-R4: activar, pausar lo no pedido, dar por acabada una cancion), late el anillo y escribe el estado y la
//                        bitacora. Despierta cada 50 ms.
//   «spotify-ws»         solo recibe del WebSocket (un hilo por conexion; lo que llega va a una cola para el que manda)
//   «spotify-vigilante»  abre /usr/bin/rocola-soloist corre (I4) y lo vuelve a abrir si se cae, con esperas crecientes
//   «spotify-portadas»   baja las portadas a /run (RocolaOs.SpotifyPide.cs)
// El hilo del sonido (la fuente) y el de la pantalla (el latido, el pedir) solo leen la copia del estado (Estado) y dejan marcas en la
// peticion de su cancion (RocolaOsSpotifyPeticion): nunca esperan a estos hilos.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace Rocola
{
    // LO QUE SOLOIST DICE QUE PASA: una copia que se cambia entera (quien la lee no necesita cerrojo)
    internal sealed class RocolaOsSpotifyEstado
    {
        internal bool Ws;             // el WebSocket conectado
        internal long WsCambioMs;     // cuando se conecto o se cayo (Environment.TickCount64)
        internal bool Sesion;         // logged_in
        internal bool Activa;         // is_active (la bocina activa de Spotify Connect)
        internal string Dispositivo = "";
        internal string Status = "";  // idle, playing, paused, buffering
        internal string ItemUri = "", ItemNombre = "", ItemArtista = "", ItemDisco = "", ItemPortada = "";
        internal int ItemDuracionMs;
        // (22-11-2026, el registro del A4) desde cuando Soloist dice la cancion VACIA (uri «»: mientras carga o cambia); 0 = no esta vacia.
        // Una cancion vacia NUNCA es «otra cancion» ni «no pedido»: es pasajera (Evalua, NoPedido)
        internal long ItemVacioDesdeMs;
        internal string ContextoUri = "";
        internal int Volumen = -1;
        internal bool Shuffle;
        internal string Repeat = "";
        // (24-11-2026, revision de mejoras) cuando Soloist dijo por ultima vez sus opciones (shuffle y repeat; 0 = no las ha dicho en esta
        // conexion): con ellas en «off» y de hace menos de 60 s no se les vuelven a mandar antes de cada play (ArreglaOpciones)
        internal long OpcionesMs;
        // (revision 51, S2b) la posicion que dijo Soloist («position» del playback_state o de position_sync) y cuando llego (-1 = no se sabe; se borra al cambiar de cancion)
        internal int PosMs = -1; internal long PosTickMs;
        internal RocolaOsSpotifyEstado Copia() { return (RocolaOsSpotifyEstado)MemberwiseClone(); }
    }

    // UNA CANCION DE SPOTIFY QUE SUENA (o va a sonar) EN LA ROCOLA: la crea su fuente al empezar a leerse (hilo del sonido); el hilo de Spotify
    // la atiende (manda play, ve si empezo, marca donde acaba). Los campos que cambian, con Volatile/Interlocked.
    internal sealed class RocolaOsSpotifyPeticion
    {
        internal const int Nueva = 0, Mandada = 1, Suena = 2, Acabada = 3;
        internal const int SinMotivo = 0, Termino = 1, OtraCancion = 2, Parada = 3, Inactiva = 4, SinSesion = 5, WsCaido = 6, SinSonido = 7,
            NoEmpezo = 8, Cortada = 9, Cierre = 10, Rechazada = 11;
        internal static readonly string[] Motivos = { "", "termino", "Soloist paso a otra", "se paro", "dejo de ser la bocina activa",
            "perdio la sesion", "el WebSocket se cayo mas de 10 s", "el anillo sin sonido mas de 5 s", "no empezo en 15 s", "la rocola la corto", "se cerro", "Soloist rechazo el play" };
        private static long ultimoId;
        internal readonly long Id = Interlocked.Increment(ref ultimoId);
        internal readonly string Uri;
        internal readonly string Titulo;
        internal int Fase;                         // Nueva, Mandada, Suena, Acabada (Volatile)
        internal long EscritoAlPedir = -1;         // el «escrito» del anillo justo antes de mandar play (lo de antes no es de esta)
        internal long Frontera = long.MaxValue;    // el cuadro del anillo donde acaba (lo pone el hilo de Spotify al ver que Soloist paso a otra)
        internal int Motivo;                       // por que el hilo de Spotify la dio por acabada (Motivos)
        internal int DuracionMs;                   // la de Soloist al empezar (o la del catalogo)
        internal long MandadaMs;                   // cuando se mando play
        // lo que dice la fuente al acabar
        internal int FinMotivo;                    // el motivo con que acabo de verdad
        internal bool Devolver;                    // se devuelve el credito (R4)
        internal bool DevueltaPorMitad;            // (27-11-2026) se devuelve porque se corto con 10 s o mas pero antes de la mitad de su duracion
        internal int EnCancionMs;                  // (27-11-2026) donde iba en la cancion al acabar (para la bitacora)
        internal bool TerminoReal;                 // (23-11-2026) la fuente llego a su duracion (no un corte en los ultimos 5 s dado por bueno)
        internal double SegundosSonados;
        internal double RecortadoSeg;              // (27-11-2026) el silencio digital del principio que spotify_arranque quito: no es sonido que Soloist se comiera
        internal bool Rematada;                    // (el hilo de Spotify ya la remato: pausa, credito, bitacora)
        // (2-12-2026, el diario: RocolaOs.SpotifyDiario.cs) lo que la fuente midio para contar: el silencio entregado antes del primer sonido y lo que
        // tardo en salir el primer sonido desde que XP abrio la cancion (-1: no sono); y si es una tuya sustituida (no se cobro como de Spotify)
        internal int SilencioAntesMs = -1, SuenaTrasMs = -1;
        internal bool Sustituida;
        internal bool DeLaCasa;                    // (4-12-2026, encargo TS) «puesta por la casa»: la toca la app de Spotify, nada se cobra ni se devuelve (RocolaOs.MusicaCasaNucleo.cs)
        internal bool Reintentada;                 // (play se mando otra vez a los 4 s)
        // (22-11-2026, la cola que perdia canciones en el A4) LA «COPIA»: Soloist puede tocar la misma cancion con otra uri (Spotify la enlaza a
        // otra edicion del mismo disco, un recopilatorio, la de otro pais). Con el mismo titulo y artista (sin acentos ni mayusculas) y la duracion
        // a 3 s, esa uri se acepta como la pedida (Alias; EsLaSuya). Y el ULTIMO INTENTO antes de darla por fallida (UltimoIntento, a los 9 s).
        internal readonly string Artista = "";
        internal volatile string Alias;
        internal bool UltimoIntento;
        internal long UltimoEscrito = -1, UltimoEscritoMs;   // (el hilo de Spotify: cuando crecio el anillo por ultima vez sonando esta)
        // (revision) lo que Soloist tocaba cuando se le mando play, y si desde entonces toco OTRA cosa (un celular, lo de antes que aun no
        // paraba): lo que llego al anillo en ese rato no es de esta y no se oye (la fuente empieza donde iba el anillo al empezar esta)
        internal string ItemAlPedir = "";
        internal bool Contaminada;
        // (rapido-spotify) EL PLAY ADELANTADO: la pidio el hilo de Spotify al acabar la de antes (Adelantada), antes de que XP abra su fuente; la
        // fuente la toma al empezar a leerse (Adoptada). Mientras no la toma nadie la oye (sin lector, Soloist no puede escribir en el anillo).
        internal bool Adelantada;
        internal volatile bool Adoptada;
        // (22-11-2026, la de la Sonora Santanera que se corto a media cancion y devolvio el credito) SEGUIR DESDE DONDE IBA. DesdeMs: una
        // retomada de XP (Salta: volvio el aparato de sonido) empieza ahi y ya sono (no devuelve). PosicionMs: donde va en la cancion (la fuente).
        // Un corte con 10 s o mas sonados (sin sonido, el WebSocket caido, otra bocina, una pausa que no fue de la rocola) se intenta seguir UNA
        // vez (Continuada: activate, play y seek a PosicionMs); si no se puede, acaba y el credito vuelve solo si no llego a la mitad (27-11-2026; antes, nunca). SeekMs: el seek que se manda tras el play; al
        // pasar a «Suena» la fuente se re-ancla (Ancla, AnclaPosMs: el cuadro del anillo donde empieza lo de esa posicion).
        internal int DesdeMs;
        internal int SeekMs = -1;
        internal int AnclaPendienteMs = -1;
        internal long Ancla = -1;
        internal int AnclaPosMs;
        // (la 59, punto 7) cuando se mando el seek (TickCount64; 0 = ninguno por contestar) y cuantas veces se corrigio el ancla despues de que la fuente la
        // tomo (Soloist no dejo adelantar: la cancion va desde su principio y la fuente rehace su cuenta)
        internal long SeekMandadoMs;
        internal int AnclaCorregida;
        internal int CasaPosMs;                    // (revision 51, S2b) donde iba la de la casa al tomarla (la barra de lo que suena)
        internal int PosicionMs;
        internal bool Continuada, ContinuaMandada;
        // (la pausa del modo fiesta, RocolaOs.FiestaPausa.cs; solo el hilo de Spotify) sonaba al pausar; desde cuando espera a su «play»; y el
        // camino de la cortada va prestado (su oportunidad vuelve)
        internal bool PausaSono, PorPausa; internal long SeekSonidoMs, PrincipioDesdeMs;
        internal long SigueDesdeMs, SigueEscrito; internal bool SigueOtraVez;
        // (24-11-2026, revision de mejoras) Soloist se estaba reiniciando (fase del vigilante «esperando» o «arrancando») al cortarse: la
        // ventana de seguir es de 60 s y no de 15 (y la seguridad de la fuente, a la par); la regla de devolver el credito no cambia
        internal volatile bool ContinuaLarga;
        // (24-11-2026) diagnostico del «acabo»: ms entregados en silencio DESPUES del primer sonido (huecos a media cancion) y subdesbordes
        // del anillo desde ese primer sonido; los pone la fuente al acabar
        internal int HuecoMs;
        internal long Subdesb;
        internal int ContinuaMotivo;
        internal long ContinuaDesdeMs;
        internal RocolaOsSpotifyPeticion(string uri, string titulo, int duracionMs)
        {
            Uri = uri; Titulo = titulo ?? ""; DuracionMs = duracionMs;
            RocolaOsSpotifyPista pi;
            if (uri != null && RocolaOsSpotify.Pistas.TryGetValue(uri, out pi) && pi != null) { Artista = pi.Artista ?? ""; if (Titulo.Length == 0) Titulo = pi.Titulo ?? ""; }
        }
    }

    internal static partial class RocolaOsSpotify
    {
        internal const string Nombre = "spotify";
        internal const string ClaveNombre = "spotify_nombre";

        // ---------- lo que se ve desde cualquier hilo ----------
        private static RocolaOsSpotifyEstado estado = new RocolaOsSpotifyEstado();
        internal static RocolaOsSpotifyEstado Estado { get { return Volatile.Read(ref estado); } }
        // SOLOIST CON SESION: el WebSocket conectado y la cuenta dentro (I6: RocolaOsSpotifyListo)
        internal static bool Listo { get { RocolaOsSpotifyEstado e = Estado; return Encendido && e.Ws && e.Sesion; } }
        // (27-11-2026, «no cobrar con Soloist sordo») ¿SE PUEDE PEDIR UNA DE SPOTIFY AHORA? Lo de Listo y ademas que Soloist responda: sin el WebSocket,
        // sin la cuenta dentro, conectado 10 s sin contestar a get_auth_state, el vigilante reiniciandolo (esperando o arrancando) o el archivo
        // «reinicia» puesto (Sordo: el reinicio que se pidio y aun no atendio). Si no, el motivo para la bitacora. Quien pide (el catalogo, I6) no
        // cobra ni mete nada en la cola y dice el aviso de XP; antes cobraba y devolvia despues. Las tuyas sustituidas no pasan por aqui (suenan
        // de tu MP3 si Spotify no puede).
        internal static bool PuedePedir(out string motivo)
        {
            motivo = null;
            RocolaOsSpotifyEstado e = Estado;
            if (!Encendido) motivo = "el modo Spotify apagado";
            else if (RocolaOsRedVigila.SinInternet) motivo = "sin internet";   // (spotify-3)
            else if (!e.Ws) motivo = "Soloist sin WebSocket";
            else if (!e.Sesion) motivo = "Soloist sin sesion";
            else if (authRespondidoGen != wsGen && Environment.TickCount64 - e.WsCambioMs > 10000) motivo = "Soloist conectado pero sin contestar (sordo)";
            else if (Volatile.Read(ref NoEmpezoSeguidas) >= NoEmpezoParaSordo && Environment.TickCount64 - Volatile.Read(ref ultimoNoEmpezoMs) < NoEmpezoBloqueaMs) motivo = "Soloist con sesion pero no toca (sordo)";   // (30-11-2026, revision) con la sesion dentro y sin tocar; como mucho 2 min sin pedir desde la ultima que no empezo (si el reinicio no llega -topes del dia-, se vuelve a probar)
            else if (Volatile.Read(ref vidaGen) == wsGen && vidaSinRespuesta) motivo = "Soloist conectado pero se quedo sin contestar (congelado)";   // (2-12-2026, N7)
            else if (SoloistReiniciandose) motivo = "Soloist reiniciandose (vigilante " + FaseVigilante + ")";
            else if (ReiniciaPuesto()) motivo = "Soloist sordo, con el reinicio pedido";
            return motivo == null;
        }
        // (2-12-2026, R1-09, por N3: las sustituciones lo preguntan desde el hilo de la pantalla) el archivo «reinicia» se mira como mucho una vez por
        // segundo; Sordo() lo avisa al ponerlo (ReiniciaPuesto se actualiza al momento)
        private static long reiniciaMiradoMs; private static volatile bool reiniciaHay;
        private static bool ReiniciaPuesto()
        {
            long ahora = Environment.TickCount64;
            if (ahora - Volatile.Read(ref reiniciaMiradoMs) >= 1000)
            {
                Volatile.Write(ref reiniciaMiradoMs, ahora);
                try { reiniciaHay = File.Exists(ArchivoReinicia); } catch { reiniciaHay = false; }
            }
            return reiniciaHay;
        }
        // (30-11-2026, revision) pedidas seguidas que acabaron por «no empezo» con el WebSocket y la sesion dentro (Soloist trabado con sesion).
        // Las suma la fuente (hilo del sonido, NotaNoEmpezo); vuelve a 0 al sonar una (fase Suena) o al reconectar el WebSocket (wsGen).
        internal const int NoEmpezoParaSordo = 2;
        internal static int NoEmpezoSeguidas;
        private static long ultimoNoEmpezoMs;
        internal const long NoEmpezoBloqueaMs = 120000;
        private static int noEmpezoGen = -1;
        internal static void NotaNoEmpezo()
        {
            RocolaOsSpotifyEstado e = Estado;
            if (!e.Ws || !e.Sesion) return;
            int g = Volatile.Read(ref wsGen);
            if (Interlocked.Exchange(ref noEmpezoGen, g) != g) Volatile.Write(ref NoEmpezoSeguidas, 0);
            Volatile.Write(ref ultimoNoEmpezoMs, Environment.TickCount64);
            Interlocked.Increment(ref NoEmpezoSeguidas);
        }
        internal static bool Encendido { get { return Volatile.Read(ref encendido) != 0; } }
        private static int encendido;
        internal static RocolaOsSpotifyAnillo Anillo;   // (se crea al arrancar)
        private static RocolaOsSpotifyPeticion actual;  // la ultima que pidio una fuente
        internal static RocolaOsSpotifyPeticion Actual { get { return Volatile.Read(ref actual); } }
        internal static int LectoresAbiertos;          // fuentes de Spotify leyendo (Interlocked)
        internal static int LatenciaUs = 1000000;      // lo que tarda en oirse lo que se lee (lo pone el latido: RetrasoAudible de XP)
        internal static int UltimaFrecuencia;          // la ultima frecuencia de flujo que dijo el anillo (la fuente la declara si el anillo dice 0)
        internal static int EnCola;                    // de Spotify en la cola de XP (lo cuenta el latido)
        internal static long Cobradas, Devueltas, SinCredito, NoPedidas, Sonadas;
        internal static string UltimoError = "";
        internal static string Ws0 = "";               // (pruebas) el ws.addr:ws.port con que se conecto

        // (la 59, calidad 6) con que tasa llega Spotify, a la bitacora: la primera vez de la sesion y cada vez que cambie
        private static int tasaApuntada;
        internal static bool NotaTasa(int hz)
        {
            if (hz == tasaApuntada) return false;
            Apunta("Spotify llega a " + hz.ToString(CultureInfo.InvariantCulture) + " Hz" + (tasaApuntada != 0 ? " (antes " + tasaApuntada.ToString(CultureInfo.InvariantCulture) + ")" : "") + (hz != SalidaNueva.Tasa ? ": la rocola lo convierte" : ""));
            tasaApuntada = hz;
            return true;
        }
        // LA PIDE UNA FUENTE (hilo del sonido): solo marca y (rapido-spotify) despierta al hilo de Spotify, que la atiende al momento en vez de
        // en su siguiente vuelta (despierta cada 50 ms: de media 25 ms mas para el «play»). Set no espera a nadie (un aviso al nucleo).
        internal static void Pide(RocolaOsSpotifyPeticion p) { nuevas.Enqueue(p); Volatile.Write(ref actual, p); despierta.Set(); }
        // (23-11-2026, revision) todas las que se pidieron, no solo la ultima: si dos fuentes piden mientras el hilo de Spotify esta ocupado (un
        // connect de 3 s), la primera ya no se pierde sin rematar (su credito, si tocaba, no volvia)
        private static readonly System.Collections.Concurrent.ConcurrentQueue<RocolaOsSpotifyPeticion> nuevas = new System.Collections.Concurrent.ConcurrentQueue<RocolaOsSpotifyPeticion>();

        // (rapido-spotify) LA SIGUIENTE DE LA COLA DE XP SI ES DE SPOTIFY (la publica la pantalla: el latido y al pedir; null si no es de Spotify o
        // no hay), y la que ya se le pidio a Soloist por adelantado. Entre dos de Spotify seguidas, XP cierra la salida cuando acaba de sonar
        // lo que guarda la tarjeta (~1,2 s despues de que Soloist acabo la de antes) y solo entonces la fuente de la siguiente mandaba el
        // «play»: a eso se sumaba lo que Soloist tarda en empezar (la red). Ahora el «play» se manda en cuanto la de antes acaba de llegar
        // (Remata, si acabo bien), y Soloist empieza mientras suena la cola de la de antes. Nada se oye ni se cobra distinto: la fuente la
        // toma al abrirse (TomaAdelantada) y desde ahi es la de siempre; si XP abre otra, o no la abre en 30 s, se deja (y se pausa).
        internal sealed class Siguiente { internal string Uri, Titulo; internal int DuracionMs; }
        private static Siguiente siguiente;
        internal static void PonSiguiente(Siguiente s) { Volatile.Write(ref siguiente, s); }
        // DE UNA DE XP A UNA DE SPOTIFY: la pantalla lo pide cuando a la de XP que suena le quedan 2,5 s por leer (y la tarjeta guarda ~1,2 s mas);
        // el hilo de Spotify lo atiende en su vuelta si no hay ninguna de Spotify viva (las de Spotify las adelanta Remata)
        private static int adelantoDesdeXp;
        internal static void PideAdelantoDesdeXp() { if (Interlocked.Exchange(ref adelantoDesdeXp, 1) == 0) despierta.Set(); }
        private static RocolaOsSpotifyPeticion adelantada;
        internal const int AdelantoMaxMs = 30000;
        internal static long Adelantadas, AdelantadasUsadas;
        // (revision) la salvaguarda (Remata): una adelantada que sono mas de 300 ms menos que su duracion cuenta un fallo; (24-11-2026, revision
        // de mejoras) con 3 fallos SEGUIDOS (un uso bueno pone la cuenta a 0; antes UNO la apagaba para siempre) se apaga, y el archivo
        // caduca a los 7 dias: al arrancar, uno mas viejo se borra y se vuelve a probar
        internal const int AdelantoFaltaMaxMs = 300;
        internal const int AdelantoCortosMax = 3;
        internal const int AdelantoCaducaDias = 7;
        internal const string ArchivoSinAdelanto = "rocola_spotify_sin_adelanto.txt";
        private static int adelantoApagado = -1;   // -1 sin leer (lo lee el hilo de Spotify la primera vez), 0 va, 1 apagado
        private static int adelantoCortos;          // fallos seguidos de la salvaguarda (solo el hilo de Spotify)
        private static bool AdelantoApagado
        {
            get
            {
                int v = Volatile.Read(ref adelantoApagado);
                if (v < 0)
                {
                    bool hay = false;
                    try
                    {
                        string ruta = RocolaOs.Datos(ArchivoSinAdelanto);
                        hay = File.Exists(ruta);
                        if (hay && DateTime.UtcNow - File.GetLastWriteTimeUtc(ruta) > TimeSpan.FromDays(AdelantoCaducaDias))
                        {
                            File.Delete(ruta); hay = false;
                            Apunta("el play adelantado estaba apagado de hace mas de " + AdelantoCaducaDias.ToString(CultureInfo.InvariantCulture) + " dias (" + ArchivoSinAdelanto + "): se borra el archivo y se vuelve a probar");
                        }
                    }
                    catch { }
                    v = hay ? 1 : 0; Volatile.Write(ref adelantoApagado, v);
                }
                return v == 1;
            }
        }
        private static void ApagaAdelanto(string por)
        {
            adelantoCortos++;
            if (adelantoCortos < AdelantoCortosMax)
            {
                Apunta("el play adelantado fallo (" + por + "): lleva " + adelantoCortos.ToString(CultureInfo.InvariantCulture) + " de " + AdelantoCortosMax.ToString(CultureInfo.InvariantCulture) + " fallos seguidos; con " + AdelantoCortosMax.ToString(CultureInfo.InvariantCulture) + " se apaga");
                return;
            }
            if (Interlocked.Exchange(ref adelantoApagado, 1) == 1) return;
            Apunta("EL PLAY ADELANTADO SE APAGA (" + AdelantoCortosMax.ToString(CultureInfo.InvariantCulture) + " fallos seguidos; el ultimo: " + por + "): Soloist no espera sin lector; desde ahora el play al abrir la fuente, como antes (se vuelve a probar a los " + AdelantoCaducaDias.ToString(CultureInfo.InvariantCulture) + " dias)");
            try { File.WriteAllText(RocolaOs.Datos(ArchivoSinAdelanto), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\t" + por + "\n"); } catch { }
        }
        // la fuente, en su primera lectura (hilo del sonido, sin esperar): la adelantada si es la suya y sigue viva (si no, null: la de siempre)
        private static string adelantoFalloUri;   // (22-11-2026) la ultima que fallo adelantada y cuantas veces (solo el hilo de Spotify)
        private static int adelantoFallos;
        internal const int AdelantoFallosMax = 2;   // (la primera y un reintento; despues, el play de siempre)
        internal static RocolaOsSpotifyPeticion TomaAdelantada(string uri)
        {
            RocolaOsSpotifyPeticion q = Volatile.Read(ref adelantada);
            if (q == null || q.Uri != uri || Volatile.Read(ref q.Motivo) != 0 || Volatile.Read(ref q.Fase) == RocolaOsSpotifyPeticion.Acabada) return null;
            if (Interlocked.CompareExchange(ref adelantada, null, q) != q) return null;
            q.Adoptada = true;
            // (24-11-2026, revision de mejoras) el diagnostico: se uso de verdad
            long usadas = Interlocked.Increment(ref AdelantadasUsadas);
            Apunta("play adelantado usado: " + uri + " la tomo la fuente a " + (Environment.TickCount64 - Volatile.Read(ref q.MandadaMs)).ToString(CultureInfo.InvariantCulture) + " ms del play (usadas " + usadas.ToString(CultureInfo.InvariantCulture) + " de " + Interlocked.Read(ref Adelantadas).ToString(CultureInfo.InvariantCulture) + ")");
            return q;
        }

        // ---------- las rutas ----------
        internal static string CarpetaSoloist
        {
            get
            {
                string v = null;
                try { v = Environment.GetEnvironmentVariable("ROCOLA_SOLOIST_DATOS"); } catch { }
                return string.IsNullOrWhiteSpace(v) ? RocolaOs.Datos("soloist") : v.Trim();
            }
        }
        internal static string RunSpotify(string nombre) { return RocolaOs.Run(Path.Combine("rocola-xp/spotify", nombre)); }
        internal static string Vigilante
        {
            get
            {
                string v = null;
                try { v = Environment.GetEnvironmentVariable("ROCOLA_SOLOIST_BIN"); } catch { }
                return string.IsNullOrWhiteSpace(v) ? "/usr/bin/rocola-soloist" : v.Trim();
            }
        }

        // ---------- la bitacora (rocola_spotify.txt: lo cobrado, lo devuelto, los turnos, los errores; se rota a .1 al pasar de 1 MB) ----------
        private static readonly ConcurrentQueue<string> porApuntar = new ConcurrentQueue<string>();
        internal const long TopeBitacora = 1048576;
        // desde cualquier hilo (no espera al disco: lo escribe el hilo de Spotify, o el cierre). NUNCA llaves.
        internal static void Apunta(string que)
        {
            if (!Encendido) return;
            porApuntar.Enqueue(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + (que ?? "").Replace('\n', ' ').Replace('\r', ' ') + "\n");
        }
        // (la 59, punto 12) LO QUE NO SE PUDO ESCRIBIR NO SE PIERDE: antes la cola se vaciaba y el error se tragaba (con el disco lleno o la
        // carpeta de datos sin montar un momento, se iban las lineas de lo cobrado y lo devuelto). Ahora se guarda aqui y va delante la proxima vez,
        // con un tope (TopePendiente): si se pasa, se quita lo mas viejo y queda un renglon que lo dice. Con cerrojo: el cierre (Para) la llama
        // despues de esperar al hilo de Spotify, que pudo no salir a tiempo.
        internal const int TopePendiente = 256 * 1024;
        private static readonly object cerrojoBitacora = new object();
        private static string pendienteBitacora;
        private static long perdidoBitacora;
        internal static string RutaBitacoraPrueba;   // (solo las pruebas: --prueba-spotify-nucleo)
        private static void VaciaBitacora()
        {
            lock (cerrojoBitacora)
            {
                if (porApuntar.IsEmpty && pendienteBitacora == null) return;
                StringBuilder sb = new StringBuilder();
                if (pendienteBitacora != null) sb.Append(pendienteBitacora);
                string l;
                while (porApuntar.TryDequeue(out l)) sb.Append(l);
                string texto = sb.ToString();
                try
                {
                    string ruta = RutaBitacoraPrueba ?? RocolaOs.Datos("rocola_spotify.txt");
                    FileInfo fi = new FileInfo(ruta);
                    if (fi.Exists && fi.Length > TopeBitacora) File.Move(ruta, ruta + ".1", true);
                    string aviso = perdidoBitacora <= 0 ? "" : DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  (no se pudo escribir la bitacora de Spotify un rato: se perdieron "
                        + ((perdidoBitacora + 1023) / 1024).ToString(CultureInfo.InvariantCulture) + " KB de lo mas viejo)\n";
                    File.AppendAllText(ruta, aviso + texto);
                    pendienteBitacora = null; perdidoBitacora = 0;
                }
                catch
                {
                    // se queda para la proxima; pasado el tope, fuera lo mas viejo (por renglones enteros)
                    if (texto.Length > TopePendiente)
                    {
                        int corte = texto.IndexOf('\n', texto.Length - TopePendiente);
                        corte = corte < 0 ? texto.Length - TopePendiente : corte + 1;
                        perdidoBitacora += corte; texto = texto.Substring(corte);
                    }
                    pendienteBitacora = texto.Length > 0 ? texto : null;
                }
            }
        }

        // ---------- arrancar y parar (lo llama la funcion «spotify»: RocolaOs.SpotifyPide.cs) ----------
        private static volatile bool parar;
        private static Thread hiloControl, hiloVigilante;
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        // (la 55, SP, B19) SPOTIFY LISTO ANTES AL PRENDER: desde que arranca el modo, cuanto tardo cada paso hasta tener la sesion (el vigilante abierto, el
        // WebSocket, la sesion): un renglon en la bitacora de Spotify y spotify_listo_ms= en rocola-vivo.txt (los numeros del A4). Y MIENTRAS NO HAY SESION, en
        // los primeros 60 s, el hilo mira si Soloist ya abrio su WebSocket cada 100 ms y no cada 250 (el archivo ws.port: una comprobacion de archivo
        // chica; con el WebSocket ya abierto o pasados los 60 s, como siempre): la sesion llega de 0 a 150 ms antes (de media 75).
        internal const string ClaveCalienta = "spotify_calienta";
        internal const int ArranqueRapidoMs = 60000, ArranqueRapidoPasoMs = 100;
        private static long arrancaMs, vigilanteAbiertoMs, wsPrimeraMs, sesionPrimeraMs;
        private static bool listoApuntado;
        internal static bool EnArranque { get { return Volatile.Read(ref sesionPrimeraMs) == 0 && arrancaMs != 0 && Environment.TickCount64 - arrancaMs < ArranqueRapidoMs; } }
        private static void MarcaListo(ref long campo, string que)
        {
            if (Volatile.Read(ref campo) != 0) return;
            Volatile.Write(ref campo, Math.Max(1, Environment.TickCount64));
            if (que == "sesion" && !listoApuntado)
            {
                listoApuntado = true;
                Func<long, string> d = t => t == 0 ? "-" : (t - arrancaMs).ToString(CultureInfo.InvariantCulture);
                Apunta("Spotify listo: del arranque del modo, vigilante abierto a " + d(vigilanteAbiertoMs) + " ms, WebSocket a " + d(wsPrimeraMs) + " ms, sesion a " + d(sesionPrimeraMs) + " ms");
            }
        }
        internal static long ListoMs { get { long a = arrancaMs, s = Volatile.Read(ref sesionPrimeraMs); return a != 0 && s != 0 ? s - a : -1; } }
        internal static void ArrancaHilos()
        {
            arrancaMs = Math.Max(1, Environment.TickCount64);
            Volatile.Write(ref encendido, 1);
            Anillo = new RocolaOsSpotifyAnillo(RocolaOsSpotifyAnillo.Ruta);
            Apunta("modo Spotify encendido: bocina «" + NombreBocina + "», datos de Soloist en " + CarpetaSoloist + ", anillo en " + Anillo.RutaAbierta);
            hiloControl = RocolaOs.Hilo("spotify", ThreadPriority.BelowNormal, Bucle);
            hiloVigilante = RocolaOs.Hilo("spotify-vigilante", Vigila);
            RocolaOsRedVigila.Arranca();   // (spotify-3: duerme hasta que haya una sospecha)
        }
        internal static string NombreBocina
        {
            get { string n = RocolaOs.Ajuste(ClaveNombre); return string.IsNullOrWhiteSpace(n) ? "Rocola" : n.Trim(); }
        }
        // AL CERRARSE LA ROCOLA (ParaAlCerrar, en su hilo, con el plazo comun de 4 s): pausa lo que suene en Soloist, cierra el WebSocket y el
        // vigilante (SIGTERM; si no sale, SIGKILL a los 10 s, de fondo). Devuelve lo que tardo.
        internal static void Para(string razon)
        {
            if (!Encendido) return;
            long t0 = Stopwatch.GetTimestamp();
            parar = true;
            despierta.Set();
            RocolaOsRedVigila.Para();
            try { hiloControl?.Join(1200); } catch { }
            double ms1 = RocolaOs.Ms(t0);
            ParaVigilante(2500);
            lock (apuntadasUnaVez) foreach (Repetida r in apuntadasUnaVez.Values) if (r.N > 1) Apunta(r.Que + " ×" + r.N.ToString(CultureInfo.InvariantCulture) + " en la sesion");   // (2-12-2026, N8)
            { int sin = DevolucionesPendientes; if (sin > 0) Apunta("NO SE PUDO DEVOLVER: " + sin.ToString(CultureInfo.InvariantCulture) + " creditos de Spotify quedaron sin devolver al cerrarse (la rocola no estaba lista para recibirlos)"); }   // (2-12-2026, N5)
            Apunta("se cierra (" + razon + "): el hilo de Spotify en " + ms1.ToString("0", CultureInfo.InvariantCulture) + " ms, en total "
                + RocolaOs.Ms(t0).ToString("0", CultureInfo.InvariantCulture) + " ms");
            VaciaBitacora();
        }

        // ================================================================== EL HILO QUE MANDA
        private static ClientWebSocket ws;
        private static int wsGen;
        private static readonly ConcurrentQueue<Evento> eventos = new ConcurrentQueue<Evento>();
        private static string puertoVisto;        // «addr:port» de la conexion actual
        private static long proximoIntentoMs, ultimoMiraPuertoMs, ultimoAnilloMs, ultimoLatidoMs, ultimoEstadoMs, ultimaActivacionMs,
            ultimaPausaNoPedidaMs, ultimoArregloOpcionesMs, ultimaPausaNuestraMs;
        private static int esperaConexionMs = 500;
        private static bool sesionAntes, presenteAntes;
        private static string estadoEscrito;
        private static readonly List<RocolaOsSpotifyPeticion> vivas = new List<RocolaOsSpotifyPeticion>();
        private static bool pausaNuestra;          // la ultima pausa la mandamos nosotros (no cuenta como «se paro»)

        private static void Bucle()
        {
            RocolaOsSpotifyAnillo a = Anillo;
            if (!a.Abre()) Apunta("el anillo no se pudo abrir: " + a.UltimoError + " (se reintenta cada segundo)");
            if (AdelantoApagado) Apunta("el play adelantado esta apagado (" + ArchivoSinAdelanto + "): el play al abrir la fuente, como antes");   // (lee tambien si el archivo ya caduco)
            RocolaOsSpotifyDiario.Carga();   // (2-12-2026, el diario: aqui, en su hilo; lo que se conto antes de leerlo se junta con lo guardado)
            long ultimoDiarioMs = Environment.TickCount64;
            while (!parar)
            {
                long ahora = Environment.TickCount64;
                try
                {
                    Conexion(ahora);
                    Evento e;
                    while (eventos.TryDequeue(out e)) Atiende(e, ahora);
                    Peticiones(ahora);
                    CasaVuelta(ahora);   // (encargo TS) la musica desde la app de Spotify
                    NoPedido(ahora);
                    Sordo(ahora);
                    if (ahora - ultimoAnilloMs >= 1000)
                    {
                        ultimoAnilloMs = ahora;
                        if (a.Abierto) a.Mira(); else a.Abre();
                        int fr = a.Frecuencia;
                        if (fr >= 8000 && fr <= 192000) { Volatile.Write(ref UltimaFrecuencia, fr); NotaTasa(fr); }
                    }
                    bool presente = Volatile.Read(ref LectoresAbiertos) > 0;
                    if (presente && ahora - ultimoLatidoMs >= 250) { ultimoLatidoMs = ahora; a.Late(true, LatenciaUs); }
                    else if (!presente && presenteAntes) a.Late(false, LatenciaUs);
                    presenteAntes = presente;
                    if (ahora - ultimoEstadoMs >= 1000) { ultimoEstadoMs = ahora; EscribeEstado(); VaciaBitacora(); }
                    if (ahora - ultimoDiarioMs >= 60000) { ultimoDiarioMs = ahora; RocolaOsSpotifyDiario.Guarda(); }   // (2-12-2026, el diario: como mucho una vez por minuto, y solo si algo cambio)
                }
                catch (Exception ex) { RocolaOs.Falla(Nombre, "hilo de Spotify", ex); UltimoError = ex.Message; }
                // (24-11-2026, revision de mejoras) con ninguna pedida viva ni nada en cola, 250 ms (los eventos de Soloist y las pedidas ya
                // despiertan al hilo con «despierta»); con alguna viva o un lector abierto, 50 ms como siempre
                despierta.WaitOne(vivas.Count > 0 || !nuevas.IsEmpty || !eventos.IsEmpty || Volatile.Read(ref LectoresAbiertos) > 0 ? 50 : EnArranque ? ArranqueRapidoPasoMs : 250);   // (la 55, SP, B19: sin sesion aun y en el primer minuto, 100 ms)
            }
            // al parar: lo que suene en Soloist se pausa (que no siga tocando para nadie) y el WebSocket se cierra
            try
            {
                if (ws != null && ws.State == WebSocketState.Open && (Estado.Status == "playing" || Estado.Status == "buffering")) Manda("{\"type\":\"command\",\"command\":\"pause\"}");
                foreach (RocolaOsSpotifyPeticion p in vivas) if (!p.Rematada && Volatile.Read(ref p.Fase) != RocolaOsSpotifyPeticion.Acabada) Volatile.Write(ref p.Motivo, RocolaOsSpotifyPeticion.Cierre);
            }
            catch { }
            CierraWs("la rocola se cierra");
            // el mapa NO se suelta (revision «sonido-hilos-y-fallos»): esto corre ANTES de que XP pare el sonido (el cierre de Rocola OS va
            // antes de OnFormClosing), y el hilo del sonido puede estar copiando del anillo justo ahora: soltarlo seria leer memoria ya
            // devuelta (SIGSEGV al cerrar). Se retira (lector_presente 0; Toma ya no ve nada) y el mapa se va con el programa.
            try { a.Late(false, 0); a.Cierra(); } catch { }
            EscribeEstado();
            RocolaOsSpotifyDiario.Guarda();   // (2-12-2026, el diario) al cerrarse la rocola
        }

        // ---------- SOLOIST VIVO PERO SORDO (24-11-2026, revision de mejoras) ----------
        // Con las llaves y el programa en orden (fase del vigilante «corriendo»), Soloist puede estar vivo, con el WebSocket abierto, y no
        // oir: mas de 10 min conectado sin sesion de Spotify, o mas de 30 s sin contestar a get_auth_state. Entonces rocola-xp le pide al
        // vigilante que lo reinicie creando «reinicia» (una linea con el motivo, sin llaves) en la carpeta de datos de Soloist, la misma de
        // ws.port; el vigilante (rocola-soloist) lo lee, lo borra y reinicia a Soloist. Como mucho uno cada 10 min y 6 al dia, y nunca con una
        // pedida sonando. (Pruebas: ROCOLA_SPOTIFY_SORDO_MS=sin_sesion,sin_auth,entre_reinicios, en ms.)
        internal static int SordoSinSesionMs = 600000, SordoSinAuthMs = 30000, SordoEntreMs = 600000;
        internal const int SordoPorDia = 6;
        // (la 53, E2) la PRIMERA espera de una sesion, en un Soloist que aun no tuvo ninguna desde que arranco (prender en frio: en el bar, 2 de 4 encendidos
        // se quedaron 10 min sin Spotify porque la sesion no entraba y el reinicio solo se pedia a los 600 s; con el reinicio la sesion entro en 1 s): a los 120 s.
        // Una sesion normal tarda de 1 a 4 s. Los topes de reinicios (uno cada 10 min, 6 al dia, nunca con algo sonando) siguen igual.
        internal const int SordoPrimeraSesionMs = 120000;
        private static bool soloistTuvoSesion;
        // (spotify-1) LISTO A LOS 20 S AL PRENDER: en el bar, en 6 de 8 encendidos Soloist no entraba a la sesion hasta que se le reiniciaba a los 120 s (y el
        // nuevo entra en 1 s). El PRIMER reinicio desde que abrio la rocola, con un Soloist que nunca tuvo sesion, se pide a los 20 s, pero solo con internet
        // comprobado (una prueba o la API, desde hace 5 s por lo menos): sin red no se gasta. Su motivo empieza por «arranque:». Los topes del dia y «nunca con
        // algo sonando» siguen igual. Clave spotify_listo_rapido (0 = los 120 s de antes).
        internal const int SordoArranqueMs = 20000;
        internal const string ClaveListoRapido = "spotify_listo_rapido";
        private static int authApuntadasGen = -1, authApuntadas;
        internal static string ArchivoReinicia { get { return Path.Combine(CarpetaSoloist, "reinicia"); } }
        private static long sinSesionDesdeMs, ultimoAuthPedidoMs, ultimoReiniciaMs;
        private static int reiniciosHoy; private static string reiniciosDia;
        private static bool sordoConfigurado, reiniciaPedido, topeAvisado;
        // (la 59, punto 11) LOS REINICIOS PEDIDOS HOY, TAMBIEN LOS DE ANTES DE REABRIR LA ROCOLA: antes la cuenta vivia solo en memoria y cada arranque
        // empezaba en «1 de 6 hoy» (en el bar, dos veces el mismo dia el 16 y el 17-12). Ahora sale del diario de Spotify (rocola_spotify_dias.txt,
        // que ya los guarda: reinicios_soloist), que sobrevive a reabrir el programa y a apagar el equipo; con el reloj mal puesto el diario no cuenta
        // y vale la de esta sesion. EL DIA cambia a las 8 de la manana, como el diario y la noche de XP (antes, a medianoche): una noche del bar es un dia.
        internal static int ReiniciosDeHoy()
        {
            string k = AtraccionSemanaDatos.ClaveDia(DateTime.Now);
            if (k != reiniciosDia) { reiniciosDia = k; reiniciosHoy = 0; topeAvisado = false; }
            long d = RocolaOsSpotifyDiario.ReiniciosHoy();
            return (int)Math.Max(reiniciosHoy, Math.Min(int.MaxValue, d));
        }
        // (spotify-3) LO QUE HACE SOSPECHAR DEL INTERNET: Soloist sin sesion o cargando mas de 3 s (cada 15 s mientras siga; el vigia lo comprueba)
        private static long bufferDesdeMs, sinSesionRedMs, sospechaRedMs, sinEnlaceHastaMs;
        internal const int SospechaTrasMs = 3000, VolvioSinSesionMs = 20000;
        private static void MiraRed(RocolaOsSpotifyEstado st, long ahora)
        {
            if (!st.Ws) { bufferDesdeMs = sinSesionRedMs = sospechaRedMs = 0; return; }
            if (st.Sesion) sinSesionRedMs = 0; else if (sinSesionRedMs == 0) sinSesionRedMs = Math.Max(1, ahora);
            if (st.Status != "buffering") bufferDesdeMs = 0; else if (bufferDesdeMs == 0) bufferDesdeMs = Math.Max(1, ahora);
            string por = sinSesionRedMs != 0 && ahora - sinSesionRedMs > SospechaTrasMs ? "Soloist sin sesion"
                       : bufferDesdeMs != 0 && ahora - bufferDesdeMs > SospechaTrasMs ? "Soloist lleva mas de 3 s cargando" : null;
            if (por == null) sospechaRedMs = 0;
            else if (sospechaRedMs == 0 || ahora - sospechaRedMs > 15000) { sospechaRedMs = ahora; RocolaOsRedVigila.Sospecha(por); }
        }
        private static void Sordo(long ahora)
        {
            if (!sordoConfigurado)
            {
                sordoConfigurado = true;
                try
                {
                    string v = Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_SORDO_MS");
                    string[] x = string.IsNullOrWhiteSpace(v) ? null : v.Split(',');
                    int a, b, c;
                    if (x != null && x.Length == 3 && int.TryParse(x[0], out a) && int.TryParse(x[1], out b) && int.TryParse(x[2], out c) && a > 0 && b > 0 && c > 0) { SordoSinSesionMs = a; SordoSinAuthMs = b; SordoEntreMs = c; }
                    // (2-12-2026, N7; pruebas) ROCOLA_SPOTIFY_VIDA_MS=entre,espera: cada cuanto se le pregunta a Soloist si vive y cuanto se le espera
                    v = Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_VIDA_MS");
                    x = string.IsNullOrWhiteSpace(v) ? null : v.Split(',');
                    if (x != null && x.Length == 2 && int.TryParse(x[0], out a) && int.TryParse(x[1], out b) && a > 0 && b > 0) { VidaEntreMs = a; VidaEsperaMs = b; }
                }
                catch { }
            }
            RocolaOsSpotifyEstado st = Estado;
            if (st.Ws && st.Sesion) soloistTuvoSesion = true;   // (la 53, E2)
            // (30-11-2026, revision) con la sesion dentro pero 2 pedidas seguidas sin empezar (Soloist trabado): tambien es sordo
            bool noToca = st.Ws && st.Sesion && Volatile.Read(ref NoEmpezoSeguidas) >= NoEmpezoParaSordo;
            Vida(st, ahora);
            bool congelado = st.Ws && st.Sesion && Volatile.Read(ref vidaGen) == wsGen && vidaSinRespuesta;   // (2-12-2026, N7)
            // (la sesion al juntar) el reinicio solo si tampoco contesto a la SEGUNDA pregunta (otros VidaEsperaMs); pedir ya esta bloqueado desde la primera
            bool congeladoFirme = congelado && ahora - vidaSinRespuestaDesdeMs > VidaEsperaMs;
            MiraRed(st, ahora);
            // (spotify-bug-1) sin internet no se cuenta el tiempo ni se pide nada: un reinicio no sirve y gastaba los 6 del dia
            if (RocolaOsRedVigila.SinInternet) { sinSesionDesdeMs = 0; return; }
            long volvio = RocolaOsRedVigila.VolvioMs;
            if (volvio != 0 && st.Ws && st.Sesion) { RocolaOsRedVigila.VolvioAtendido(); volvio = 0; }
            if (!st.Ws || (st.Sesion && !noToca && !congelado)) { sinSesionDesdeMs = 0; return; }
            if (!st.Sesion && sinSesionDesdeMs == 0) sinSesionDesdeMs = Math.Max(1, ahora);
            bool sinAuth = authRespondidoGen != wsGen && ahora - st.WsCambioMs > SordoSinAuthMs;
            // (spotify-3) al volver el internet, la primera sesion solo se espera 20 s
            int esperaSesion = volvio != 0 ? Math.Min(VolvioSinSesionMs, SordoSinSesionMs) : soloistTuvoSesion ? SordoSinSesionMs : Math.Min(SordoPrimeraSesionMs, SordoSinSesionMs);
            bool arranque = !st.Sesion && volvio == 0 && !soloistTuvoSesion && !reiniciaPedido && ahora - sinSesionDesdeMs > SordoArranqueMs
                && RocolaOs.AjusteSiNo(ClaveListoRapido) && RocolaOsRedVigila.Comprobado(ahora, 5000, 30000);
            bool sinSesion = !st.Sesion && (arranque || ahora - sinSesionDesdeMs > esperaSesion);
            // sin respuesta, se le vuelve a preguntar cada 10 s (puede que la primera se perdiera)
            if (authRespondidoGen != wsGen && ahora - st.WsCambioMs > 5000 && ahora - ultimoAuthPedidoMs >= 10000) { ultimoAuthPedidoMs = ahora; Manda(Orden("get_auth_state")); }
            if (!sinAuth && !sinSesion && !noToca && !congeladoFirme) return;
            if (FaseVigilante != "corriendo") return;   // sin llave, sin programa, caducado, bajando o reiniciandose ya: no hay nada que pedir
            // (spotify-bug-1) sin enlace o sin ruta (con o sin el vigia): igual, ni se cuenta ni se pide; se vuelve a mirar en 5 s
            if (ahora < sinEnlaceHastaMs) return;
            if (RocolaOsRed.Enlace() != null) { sinSesionDesdeMs = 0; sinEnlaceHastaMs = ahora + 5000; return; }
            foreach (RocolaOsSpotifyPeticion v in vivas)
                if (Volatile.Read(ref v.Fase) == RocolaOsSpotifyPeticion.Suena && Volatile.Read(ref v.Motivo) == 0) return;   // (nunca con una pedida sonando)
            if (reiniciaPedido && ahora - ultimoReiniciaMs < SordoEntreMs) return;
            if (ReiniciosDeHoy() >= SordoPorDia)
            {
                if (!topeAvisado) { topeAvisado = true; Apunta("Soloist sigue sordo pero ya se pidieron " + SordoPorDia.ToString(CultureInfo.InvariantCulture) + " reinicios hoy: no se pide otro hasta manana"); }
                return;
            }
            string motivo = congeladoFirme ? "el WebSocket y la sesion estan dentro pero Soloist no contesto a get_auth_state en " + (2 * VidaEsperaMs / 1000).ToString(CultureInfo.InvariantCulture) + " s, dos preguntas (se quedo congelado)"
                          : noToca ? "el WebSocket y la sesion estan dentro pero " + Volatile.Read(ref NoEmpezoSeguidas).ToString(CultureInfo.InvariantCulture) + " pedidas seguidas no empezaron a sonar"
                          : sinAuth ? "el WebSocket lleva " + ((ahora - st.WsCambioMs) / 1000).ToString(CultureInfo.InvariantCulture) + " s conectado sin contestar a get_auth_state"
                                    : (arranque ? "arranque: " : "") + "el WebSocket lleva " + ((ahora - sinSesionDesdeMs) / 1000).ToString(CultureInfo.InvariantCulture) + " s conectado sin sesion de Spotify";
            try
            {
                string ruta = ArchivoReinicia;
                if (File.Exists(ruta)) return;   // (el vigilante aun no leyo el de antes)
                Directory.CreateDirectory(CarpetaSoloist);
                File.WriteAllText(ruta + ".n", "rocola-xp: " + motivo + "\n");
                File.Move(ruta + ".n", ruta, true);
            }
            catch (Exception ex) { UltimoError = "no se pudo pedir el reinicio de Soloist: " + ex.GetType().Name; Apunta(UltimoError); ultimoReiniciaMs = ahora; reiniciaPedido = true; return; }
            RocolaOsRedVigila.VolvioAtendido();
            reiniciaPedido = true; ultimoReiniciaMs = ahora; reiniciosHoy++; RocolaOsSpotifyDiario.Reinicio();   // (2-12-2026, el diario)
            RocolaOsSpotifyDiario.Guarda();   // (la 59, punto 11) al momento (son pocos): si la rocola se reabre enseguida, el reinicio ya cuenta
            sinSesionDesdeMs = 0; Volatile.Write(ref NoEmpezoSeguidas, 0); soloistTuvoSesion = false;   // (E2: el Soloist que vuelve a arrancar tampoco ha tenido sesion todavia)
            reiniciaHay = true; Volatile.Write(ref reiniciaMiradoMs, ahora);   // (2-12-2026: PuedePedir ve el archivo al momento; lo de «congelado» sigue hasta que conteste o se reconecte)
            Apunta("SOLOIST VIVO PERO SORDO: " + motivo + "; se pide al vigilante reiniciarlo (archivo reinicia; " + ReiniciosDeHoy().ToString(CultureInfo.InvariantCulture) + " de " + SordoPorDia.ToString(CultureInfo.InvariantCulture) + " hoy)");
        }

        // ---------- (2-12-2026, N7) SOLOIST CONGELADO DESPUES DE CONTESTAR ----------
        // Sordo() solo veia a un Soloist que NUNCA contesto o que no empezaba las pedidas (2 seguidas, con 2 pedidas pagadas colgadas 15 s). Uno que
        // contesto una vez y despues se congela (un deadlock, SIGSTOP, la red de Spotify colgada) no se notaba hasta entonces. Con el WebSocket y la
        // sesion dentro, sin ninguna pedida viva y fuera de la primera espera (la de arriba), cada VidaEntreMs se le pregunta get_auth_state (la
        // misma orden inofensiva que ya se usa: solo contesta el estado de la sesion, un mensaje a 127.0.0.1); si en VidaEsperaMs no contesta
        // (ni auth_state ni el resultado de la orden), cuenta como sordo por el mismo camino (no se deja pedir y se pide el reinicio al vigilante).
        //
        // (2-12-2026, LA SESION AL JUNTAR) DOS SEGUROS, porque nada de esto se ha probado con el Soloist de verdad y un falso «congelado» dejaria la
        // rocola sin Spotify (no se deja pedir) y reiniciando a Soloist:
        //   1. LA PREGUNTA SOLO VALE SI SOLOIST YA DEMOSTRO QUE LA CONTESTA. Al conectar Soloist manda «auth_state» por su cuenta, asi que el que
        //      authRespondidoGen valga no prueba que conteste a get_auth_state. Hasta que conteste UNA pregunta de vida en esta conexion con
        //      «auth_state» o con el resultado de get_auth_state (vidaProbadaGen), no contestar NO cuenta como congelado: se apunta una vez por
        //      conexion y, a las VidaSinProbarMax preguntas sin probar, ya no se le pregunta mas en esa conexion.
        //   2. No contestar UNA vez bloquea pedir (se quita solo con el primer mensaje que llegue), pero el REINICIO solo se pide si tampoco contesta
        //      una segunda pregunta, otros VidaEsperaMs despues (Sordo: congeladoFirme).
        internal static int VidaEntreMs = 30000, VidaEsperaMs = 10000;
        internal const int VidaSinProbarMax = 3;
        private static long vidaPedidoMs, vidaSinRespuestaDesdeMs; private static bool vidaPendiente, vidaSegundaMandada;
        private static int vidaGen = -1, vidaProbadaGen = -1, vidaSinProbarGen = -1, vidaSinProbar; private static volatile bool vidaSinRespuesta;
        private static void VidaRespondio() { vidaPendiente = false; if (vidaSinRespuesta) { Apunta("Soloist volvio a contestar"); } vidaSinRespuesta = false; }
        // la respuesta propia de la pregunta («auth_state» o el resultado de get_auth_state) mientras se esperaba: Soloist la contesta
        private static void VidaProbada()
        {
            if (vidaProbadaGen == wsGen) return;
            vidaProbadaGen = wsGen;
            Apunta("Soloist contesta a la pregunta de vida (get_auth_state): desde ahora, si deja de contestar " + (VidaEsperaMs / 1000).ToString(CultureInfo.InvariantCulture) + " s, cuenta como congelado");
        }
        private static void Vida(RocolaOsSpotifyEstado st, long ahora)
        {
            if (!st.Ws || !st.Sesion || authRespondidoGen != wsGen) { vidaPendiente = false; return; }
            if (vidaSinProbarGen != wsGen) { vidaSinProbarGen = wsGen; vidaSinProbar = 0; }
            if (vidaPendiente)
            {
                if (ahora - vidaPedidoMs > VidaEsperaMs && !vidaSinRespuesta)
                {
                    if (vidaProbadaGen != wsGen)
                    {   // (seguro 1) nunca la ha contestado en esta conexion: no dice nada de si esta congelado
                        vidaPendiente = false;
                        if (++vidaSinProbar == 1) Apunta("Soloist no contesto a la pregunta de vida (get_auth_state) y en esta conexion nunca la ha contestado: NO se usa para darlo por congelado");
                        else if (vidaSinProbar == VidaSinProbarMax) Apunta("Soloist no contesto a " + VidaSinProbarMax.ToString(CultureInfo.InvariantCulture) + " preguntas de vida: ya no se le pregunta en esta conexion");
                        return;
                    }
                    Volatile.Write(ref vidaGen, wsGen); vidaSinRespuesta = true; vidaSinRespuestaDesdeMs = ahora; vidaSegundaMandada = false;
                    Apunta("Soloist no contesto a get_auth_state en " + (VidaEsperaMs / 1000).ToString(CultureInfo.InvariantCulture) + " s con el WebSocket y la sesion dentro: se cuenta como sordo");
                }
                // (seguro 2) la segunda pregunta, por si la primera se perdio; el reinicio espera a que tampoco la conteste
                if (vidaSinRespuesta && !vidaSegundaMandada) { vidaSegundaMandada = true; Manda(Orden("get_auth_state")); }
                return;
            }
            if (vidaProbadaGen != wsGen && vidaSinProbar >= VidaSinProbarMax) return;
            if (ahora - Math.Max(vidaPedidoMs, st.WsCambioMs) < VidaEntreMs) return;
            foreach (RocolaOsSpotifyPeticion v in vivas) if (Volatile.Read(ref v.Fase) != RocolaOsSpotifyPeticion.Acabada) return;   // (con una pedida viva, ella misma lo dice)
            vidaPedidoMs = ahora;
            if (Manda(Orden("get_auth_state"))) vidaPendiente = true;
        }

        // ---------- la conexion (I2) ----------
        private static string wsAddrRaro;
        private static long huellaPuerto = long.MinValue;   // (long.MinValue: no se ha leido) la del ultimo ws.port leido con la conexion abierta
        private static string rutaPuerto, rutaPuertoDe;
        private static long HuellaPuerto()
        {
            string d = CarpetaSoloist;
            if (rutaPuerto == null || rutaPuertoDe != d) { rutaPuerto = Path.Combine(d, "ws.port"); rutaPuertoDe = d; }
            return RocolaOsLecturaBarata.Huella(rutaPuerto);
        }
        private static string LeePuerto()
        {
            try
            {
                string d = CarpetaSoloist;
                string p = File.ReadAllText(Path.Combine(d, "ws.port")).Trim();
                int n;
                if (!int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n <= 0 || n > 65535) return null;
                // SIEMPRE ws://127.0.0.1:PUERTO (I2; el vigilante abre Soloist con -w 127.0.0.1:0, y la API no tiene ninguna proteccion: solo en
                // esta maquina). ws.addr no se usa para conectar (revision: la documentacion no dice si trae solo la direccion o tambien el
                // puerto, y con «127.0.0.1:PUERTO» la uri quedaba mal y no se conectaba nunca); si dice otra cosa, se apunta una vez.
                try
                {
                    string x = File.ReadAllText(Path.Combine(d, "ws.addr")).Trim();
                    if (x.Length > 0 && x != "127.0.0.1" && !x.StartsWith("127.0.0.1:", StringComparison.Ordinal) && x != wsAddrRaro) { wsAddrRaro = x; Apunta("ws.addr dice «" + (x.Length > 64 ? x.Substring(0, 64) : x) + "»: se conecta igual a 127.0.0.1"); }
                }
                catch { }
                return "127.0.0.1:" + n.ToString(CultureInfo.InvariantCulture);
            }
            catch { return null; }
        }
        private static void Conexion(long ahora)
        {
            bool abierta = ws != null && ws.State == WebSocketState.Open;
            if (abierta)
            {
                if (ahora - ultimoMiraPuertoMs >= 1000)
                {   // ¿Soloist se reinicio? (otro ws.port): se reconecta
                    ultimoMiraPuertoMs = ahora;
                    // (la 60) con la conexion abierta basta con saber si el archivo es el mismo: se compara su huella, sin memoria nueva. Antes cada segundo se leian los
                    // dos archivos en cadenas (unos 16 KB cada vez, 57 MB por hora). ws.addr se lee al conectar y cuando cambia el puerto
                    long h = HuellaPuerto();
                    if (h == -1 || h == huellaPuerto) return;   // (-1: sin el archivo no hay nada que comparar)
                    string p = LeePuerto(); huellaPuerto = p != null ? h : long.MinValue;
                    if (p != null && p != puertoVisto) { CierraWs("cambio ws.port (" + puertoVisto + " -> " + p + ")"); proximoIntentoMs = ahora; }
                }
                return;
            }
            if (ws != null) CierraWs("la conexion se cerro");
            if (ahora < proximoIntentoMs) return;
            string puerto = LeePuerto();
            // (rapido-spotify) sin ws.port (Soloist aun arrancando, o reiniciandose): se vuelve a mirar a los 250 ms (antes 1 s: la sesion llegaba
            // hasta 1 s despues de que Soloist ya escuchaba). Es un archivo chico en la carpeta de Soloist, solo mientras no hay conexion.
            // (30-11-2026, rendimiento) tras 30 s seguidos sin ws.port (Soloist no esta: sin cuenta, sin llave o parado) se mira cada 2 s en vez de cada 250 ms;
            // en cuanto aparece el archivo, la cuenta se borra y vuelve a 250 ms (como mucho 2 s mas de espera si Soloist llega despues de esos 30 s)
            if (puerto == null)
            {
                if (sinPuertoDesdeMs == 0) sinPuertoDesdeMs = ahora;
                proximoIntentoMs = ahora + (ahora - sinPuertoDesdeMs >= 30000 ? 2000 : EnArranque ? ArranqueRapidoPasoMs : 250);   // (la 55, SP, B19: en el arranque, cada 100 ms)
                return;
            }
            sinPuertoDesdeMs = 0;
            ClientWebSocket w = new ClientWebSocket();
            try
            {
                w.Options.Proxy = null;   // (127.0.0.1: nunca por un proxy)
                w.Options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                using (CancellationTokenSource cts = new CancellationTokenSource(3000))
                    w.ConnectAsync(new Uri("ws://" + puerto), cts.Token).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                try { w.Dispose(); } catch { }
                UltimoError = "no conecta con Soloist (" + puerto + "): " + ex.GetType().Name;
                proximoIntentoMs = ahora + esperaConexionMs;
                esperaConexionMs = Math.Min(5000, esperaConexionMs * 2);
                return;
            }
            conectadoMs = ahora;   // (23-11-2026: la espera vuelve a 500 ms solo si la conexion duro; CierraWs)
            MarcaListo(ref wsPrimeraMs, "ws");   // (la 55, SP, B19)
            vidaPendiente = false; vidaSinRespuesta = false;   // (2-12-2026, N7)
            ws = w; puertoVisto = puerto; Ws0 = puerto; huellaPuerto = long.MinValue;
            int gen = ++wsGen;
            Volatile.Write(ref NoEmpezoSeguidas, 0);   // (30-11-2026, revision) conexion nueva: la cuenta vuelve a 0
            CambiaEstado(e => { e.Ws = true; e.WsCambioMs = Environment.TickCount64; });
            Apunta("conectado con Soloist (ws://" + puerto + ")");
            RocolaOs.Hilo("spotify-ws", ThreadPriority.BelowNormal, delegate { Recibe(w, gen); });
            Manda("{\"type\":\"command\",\"command\":\"get_auth_state\"}");
        }
        private static long conectadoMs, sinPuertoDesdeMs;
        private static int volumenPedidoEnGen = -1;
        private static void CierraWs(string por)
        {
            ClientWebSocket w = ws; ws = null; puertoVisto = null;
            if (w == null) return;
            // (23-11-2026, revision) una conexion que Soloist cierra enseguida no reinicia la espera: antes se reconectaba cada 0,5 s para siempre
            // (y la bitacora se llenaba de conectado/desconectado); y el volumen que dijo ese Soloist ya no vale para el siguiente
            long ahoraC = Environment.TickCount64;
            if (ahoraC - conectadoMs > 10000) esperaConexionMs = 500;
            else { esperaConexionMs = Math.Min(5000, esperaConexionMs * 2); proximoIntentoMs = Math.Max(proximoIntentoMs, ahoraC + esperaConexionMs); }
            volumenAvisado = -1;
            vidaPendiente = false; vidaSinRespuesta = false;   // (2-12-2026, N7)
            playsEnCamino.Clear();   // (2-12-2026, N4) lo que no contesto una conexion no lo contestara la siguiente
            try
            {
                if (w.State == WebSocketState.Open)
                    using (CancellationTokenSource cts = new CancellationTokenSource(300))
                        w.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", cts.Token).GetAwaiter().GetResult();
            }
            catch { }
            try { w.Abort(); w.Dispose(); } catch { }
            bool estaba = Estado.Ws;
            CambiaEstado(e => { e.Ws = false; e.WsCambioMs = Environment.TickCount64; e.Sesion = false; e.Status = ""; e.Volumen = -1; e.OpcionesMs = 0; });
            sesionAntes = false;
            if (estaba) Apunta("desconectado de Soloist: " + por);
        }
        // MANDA una orden (solo el hilo que manda; ClientWebSocket admite un envio a la vez)
        private static bool Manda(string json)
        {
            ClientWebSocket w = ws;
            if (w == null || w.State != WebSocketState.Open) return false;
            try
            {
                byte[] b = Encoding.UTF8.GetBytes(json);
                using (CancellationTokenSource cts = new CancellationTokenSource(2000))
                    w.SendAsync(new ArraySegment<byte>(b), WebSocketMessageType.Text, true, cts.Token).GetAwaiter().GetResult();
                return true;
            }
            catch (Exception ex) { UltimoError = "no se pudo mandar a Soloist: " + ex.GetType().Name; CierraWs("fallo al mandar"); return false; }
        }
        private static string Orden(string comando) { return "{\"type\":\"command\",\"command\":\"" + comando + "\"}"; }
        // (2-12-2026, N4) LOS PLAY QUE SE MANDARON Y AUN NO CONTESTO SOLOIST (solo el hilo de Spotify). La respuesta de Soloist a «play»
        // («command_result», command «play», con o sin error) NO trae la uri ni ningun id de la orden (lo que se sabe de su API, y lo que imita el Soloist falso: ni «uri» ni «id»); se ata al play por
        // ORDEN y por tiempo: Soloist contesta en orden y al momento. Un play sin contestar se olvida a los PlayContestaMs. Un error solo se atribuye a
        // una pedida si hay UN solo play en camino; con varios no se sabe cual fue y se espera como siempre (los 15 s de NoEmpezo).
        internal const int PlayContestaMs = 5000;
        private static readonly List<KeyValuePair<string, long>> playsEnCamino = new List<KeyValuePair<string, long>>();
        private static bool MandaPlay(string uri)
        {
            if (!Manda("{\"type\":\"command\",\"command\":\"play\",\"uri\":" + Json(uri) + "}")) return false;
            if (uri == rechazadaUri) rechazadaUri = null;   // (se vuelve a pedir la misma: que ahora suene no dice nada del rechazo de antes)
            playsEnCamino.Add(new KeyValuePair<string, long>(uri, Environment.TickCount64));
            if (playsEnCamino.Count > 8) playsEnCamino.RemoveAt(0);
            return true;
        }
        private static void ResultadoDePlay(Evento e, long ahora)
        {
            playsEnCamino.RemoveAll(x => ahora - x.Value > PlayContestaMs);
            if (playsEnCamino.Count == 0) return;
            KeyValuePair<string, long> cual = playsEnCamino[0];
            bool varios = playsEnCamino.Count > 1;
            playsEnCamino.RemoveAt(0);
            if (!e.ConError) return;
            if (varios) { Apunta("Soloist rechazo un play (" + (e.Mensaje ?? "") + ") con varios en camino: no se sabe cual fue; se espera como siempre"); return; }
            if (!rechazoFiable) { ApuntaUnaVez("rechazo-no-fiable", "Soloist contesto con error a un play (" + (e.Mensaje ?? "") + "), pero ya se vio que despues la toca: se espera como siempre"); return; }
            foreach (RocolaOsSpotifyPeticion p in vivas)
            {
                if (p.Uri != cual.Key || Volatile.Read(ref p.Motivo) != 0 || Volatile.Read(ref p.Fase) != RocolaOsSpotifyPeticion.Mandada) continue;
                if (p.Adelantada && !p.Adoptada) { Apunta("Soloist RECHAZO el play adelantado de " + p.Uri + ": «" + (e.Mensaje ?? "") + "»"); }
                else Apunta("Soloist RECHAZO el play de " + p.Uri + " (" + p.Titulo + "): «" + (e.Mensaje ?? "") + "»: acaba ya y el credito vuelve (sin contar como Soloist sordo)");
                // una cortada que se intentaba seguir: acaba con el motivo del corte (como a los 15 s); una pedida: con el motivo nuevo (devuelve, sin NotaNoEmpezo)
                rechazadaUri = p.Uri; rechazadaMs = ahora;
                Termina(p, p.Continuada ? p.ContinuaMotivo : RocolaOsSpotifyPeticion.Rechazada);
                return;
            }
            Apunta("Soloist rechazo el play de " + cual.Key + " (" + (e.Mensaje ?? "") + "): ya no hay pedida que espere esa uri");
        }
        // (2-12-2026, LA SESION AL JUNTAR N4) EL RECHAZO SE COMPRUEBA SOLO, porque no se ha visto con el Soloist de verdad que un resultado «con error»
        // de play quiera decir que no la va a tocar: si en los RechazoMiraMs siguientes Soloist dice que esta tocando (o cargando) justo esa uri, su
        // «error» no era un rechazo: se apunta bien claro y en el resto de la sesion un error al play ya no acaba ninguna pedida (se espera como
        // antes de N4: los 15 s de «no empezo»). Asi, si lo que se supuso de su API esta mal, se devuelve de mas UNA cancion por sesion, no todas.
        internal const int RechazoMiraMs = 8000;
        private static bool rechazoFiable = true; private static string rechazadaUri; private static long rechazadaMs;
        private static void MiraRechazada(long ahora)
        {
            string u = rechazadaUri;
            if (u == null) return;
            if (ahora - rechazadaMs > RechazoMiraMs) { rechazadaUri = null; return; }
            RocolaOsSpotifyEstado st = Estado;
            if (st.ItemUri != u || (st.Status != "playing" && st.Status != "buffering")) return;
            rechazoFiable = false; rechazadaUri = null;
            Apunta("OJO: Soloist contesto con error al play de " + u + " y DESPUES la toco (" + st.Status + "): su «error» no es un rechazo. En lo que queda de la sesion un error al play ya no acaba la pedida (se espera como siempre). Avisar para revisarlo");
        }
        private static string OrdenSiNo(string comando, bool v) { return "{\"type\":\"command\",\"command\":\"" + comando + "\",\"enabled\":" + (v ? "true" : "false") + "}"; }
        internal static string Json(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }

        // ---------- lo que llega (su propio hilo: solo recibe y lo pone en la cola) ----------
        private sealed class Evento
        {
            internal string Tipo = "";
            internal int Gen;
            internal bool? LoggedIn, IsActive, Shuffle;
            internal string DeviceName, Status, Repeat, Mensaje, Comando, ContextoUri;
            internal int Volumen = -1;
            internal int PosMs = -1;   // (revision 51, S2b)
            internal Entidad Item;
            internal int EnColaSpotify = -1;   // queue_changed: cuantas vienen (para la bitacora)
            internal string FuentesCola;
            internal bool ConError;            // (24-11-2026) command_result con campos de error (Mensaje: lo que dice, recortado y sin llaves)
            internal string Campos;            // (24-11-2026) evento que no se conoce: solo los NOMBRES de sus campos
        }
        private sealed class Entidad { internal string Uri = "", Tipo = "", Nombre = "", Artista = "", Disco = "", Portada = ""; internal int DuracionMs; }
        private static void Recibe(ClientWebSocket w, int gen)
        {
            byte[] buf = new byte[16384];
            MemoryStream msg = new MemoryStream();
            bool descartando = false;   // (30-11-2026, revision) un mensaje enorme se ignora entero, hasta su ultimo fragmento
            try
            {
                while (true)
                {
                    WebSocketReceiveResult r = w.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None).GetAwaiter().GetResult();
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    if (descartando || msg.Length + r.Count > 4 * 1024 * 1024) { msg.SetLength(0); descartando = !r.EndOfMessage; continue; }   // (un mensaje enorme: se tira entero)
                    msg.Write(buf, 0, r.Count);
                    if (!r.EndOfMessage) continue;
                    if (r.MessageType == WebSocketMessageType.Text)
                    {
                        Evento e = Lee(msg.GetBuffer(), (int)msg.Length);
                        if (e != null) { e.Gen = gen; eventos.Enqueue(e); despierta.Set(); }
                    }
                    msg.SetLength(0);
                }
            }
            catch { }
            eventos.Enqueue(new Evento { Tipo = "_cerrado", Gen = gen });
            despierta.Set();
        }
        private static Evento Lee(byte[] b, int n)
        {
            try
            {
                using (JsonDocument d = JsonDocument.Parse(new ReadOnlyMemory<byte>(b, 0, n)))
                {
                    JsonElement r = d.RootElement;
                    if (r.ValueKind != JsonValueKind.Object) return null;
                    Evento e = new Evento { Tipo = Texto(r, "type") };
                    e.LoggedIn = SiNo(r, "logged_in"); e.IsActive = SiNo(r, "is_active");
                    e.DeviceName = TextoONull(r, "device_name"); e.Status = TextoONull(r, "status"); e.Mensaje = TextoONull(r, "message");
                    e.Comando = TextoONull(r, "command");
                    // (24-11-2026, revision de mejoras) lo que no se conoce (solo los nombres de los campos) y un command_result con error
                    if (e.Tipo == "command_result") LeeResultado(r, e);
                    else if (!TipoConocido(e.Tipo))
                    {
                        StringBuilder cs = new StringBuilder();
                        foreach (JsonProperty pr in r.EnumerateObject()) { if (cs.Length > 120) break; cs.Append(cs.Length > 0 ? "," : "").Append(LimpiaTexto(pr.Name, 24)); }
                        e.Campos = cs.ToString();
                    }
                    JsonElement v;
                    if (r.TryGetProperty("volume", out v) && v.ValueKind == JsonValueKind.Number) e.Volumen = (int)v.GetDouble();
                    {   // (revision 51, S2b) «position»: {position_ms}, o position_ms suelto (position_sync)
                        JsonElement pp, pm;
                        if (r.TryGetProperty("position", out pp) && pp.ValueKind == JsonValueKind.Object && pp.TryGetProperty("position_ms", out pm) && pm.ValueKind == JsonValueKind.Number) e.PosMs = (int)Math.Min(int.MaxValue, Math.Max(0, pm.GetDouble()));
                        else if ((e.Tipo == "position_sync" || e.Tipo == "playback_state") && r.TryGetProperty("position_ms", out pm) && pm.ValueKind == JsonValueKind.Number) e.PosMs = (int)Math.Min(int.MaxValue, Math.Max(0, pm.GetDouble()));
                    }
                    if (r.TryGetProperty("item", out v) && v.ValueKind == JsonValueKind.Object) e.Item = LeeEntidad(v);
                    if (r.TryGetProperty("context", out v) && v.ValueKind == JsonValueKind.Object) e.ContextoUri = Texto(v, "uri");
                    if (r.TryGetProperty("options", out v) && v.ValueKind == JsonValueKind.Object) { e.Shuffle = SiNo(v, "shuffle"); e.Repeat = TextoONull(v, "repeat"); }
                    if (e.Tipo == "queue_changed" && r.TryGetProperty("upcoming", out v) && v.ValueKind == JsonValueKind.Array)
                    {
                        e.EnColaSpotify = v.GetArrayLength();
                        StringBuilder f = new StringBuilder();
                        int i = 0;
                        foreach (JsonElement x in v.EnumerateArray()) { if (i++ >= 3) break; f.Append(f.Length > 0 ? "," : "").Append(Texto(x, "source")); }
                        e.FuentesCola = f.ToString();
                    }
                    return e;
                }
            }
            catch { return null; }
        }
        private static readonly HashSet<string> tiposConocidos = new HashSet<string>(StringComparer.Ordinal) { "auth_state", "playback_state", "track_changed",
            "playback_changed", "volume_changed", "device_changed", "context_changed", "options_changed", "queue_changed", "error", "command_result", "position_sync" };
        private static bool TipoConocido(string t) { return t.Length == 0 || tiposConocidos.Contains(t); }
        // (24-11-2026) un texto que viene de fuera para la bitacora: recortado, sin controles y sin nada que parezca una llave (24 o mas
        // letras, cifras, guiones seguidos): nunca llaves
        internal static string LimpiaTexto(string t, int max)
        {
            if (string.IsNullOrEmpty(t)) return "";
            t = System.Text.RegularExpressions.Regex.Replace(t, "[A-Za-z0-9_-]{24,}", "[...]");
            StringBuilder b = new StringBuilder(Math.Min(t.Length, max + 1));
            foreach (char c in t) { if (b.Length >= max) { b.Append('…'); break; } b.Append(c < 0x20 ? ' ' : c); }
            return b.ToString();
        }
        // (2-12-2026, la sesion al juntar N4) un campo «error» VACIO no es un error: "", 0, {}, [] (antes valia cualquiera que no fuera null o false;
        // entonces solo servia para la bitacora y ahora decide un credito: ResultadoDePlay)
        private static bool ErrorDeVerdad(JsonElement v)
        {
            switch (v.ValueKind)
            {
                case JsonValueKind.String: return !string.IsNullOrWhiteSpace(v.GetString());
                case JsonValueKind.True: return true;
                case JsonValueKind.Number: { double d; return v.TryGetDouble(out d) && d != 0; }
                case JsonValueKind.Object: foreach (JsonProperty x in v.EnumerateObject()) return true; return false;
                case JsonValueKind.Array: return v.GetArrayLength() > 0;
                default: return false;
            }
        }
        private static void LeeResultado(JsonElement r, Evento e)
        {
            JsonElement v;
            bool malo = false; string que = "";
            if (r.TryGetProperty("error", out v) && ErrorDeVerdad(v)) { malo = true; que = v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText(); }
            if (r.TryGetProperty("success", out v) && v.ValueKind == JsonValueKind.False) malo = true;
            if (r.TryGetProperty("ok", out v) && v.ValueKind == JsonValueKind.False) malo = true;
            if (r.TryGetProperty("status", out v) && v.ValueKind == JsonValueKind.String && (v.GetString() ?? "").IndexOf("err", StringComparison.OrdinalIgnoreCase) >= 0) malo = true;
            if (!malo) return;
            e.ConError = true;
            if (que.Length == 0 && r.TryGetProperty("message", out v) && v.ValueKind == JsonValueKind.String) que = v.GetString() ?? "";
            e.Mensaje = LimpiaTexto(que, 160);
        }
        private static Entidad LeeEntidad(JsonElement v)
        {
            Entidad x = new Entidad { Uri = Texto(v, "uri"), Tipo = Texto(v, "entity_type") };
            JsonElement dec, t, u;
            if (v.TryGetProperty("decorations", out dec) && dec.ValueKind == JsonValueKind.Object)
            {
                if (dec.TryGetProperty("identity", out t) && t.ValueKind == JsonValueKind.Object) x.Nombre = Texto(t, "name");
                if (dec.TryGetProperty("playback", out t) && t.ValueKind == JsonValueKind.Object && t.TryGetProperty("duration_ms", out u) && u.ValueKind == JsonValueKind.Number)
                    x.DuracionMs = (int)Math.Min(int.MaxValue, Math.Max(0, u.GetDouble()));
                if (dec.TryGetProperty("parent", out t) && t.ValueKind == JsonValueKind.Object && t.TryGetProperty("entity", out u) && u.ValueKind == JsonValueKind.Object)
                {
                    JsonElement d2, i2;
                    if (u.TryGetProperty("decorations", out d2) && d2.ValueKind == JsonValueKind.Object && d2.TryGetProperty("identity", out i2) && i2.ValueKind == JsonValueKind.Object) x.Disco = Texto(i2, "name");
                }
                if (dec.TryGetProperty("creators", out t) && t.ValueKind == JsonValueKind.Array)
                    foreach (JsonElement c in t.EnumerateArray())
                    {
                        JsonElement en, d2, i2;
                        if (c.ValueKind == JsonValueKind.Object && c.TryGetProperty("entity", out en) && en.ValueKind == JsonValueKind.Object && en.TryGetProperty("decorations", out d2)
                            && d2.ValueKind == JsonValueKind.Object && d2.TryGetProperty("identity", out i2) && i2.ValueKind == JsonValueKind.Object) { x.Artista = Texto(i2, "name"); break; }
                    }
                if (dec.TryGetProperty("visual_identity", out t) && t.ValueKind == JsonValueKind.Object && t.TryGetProperty("cover", out u) && u.ValueKind == JsonValueKind.Array)
                {
                    string mejor = "", cualquiera = "";
                    foreach (JsonElement c in u.EnumerateArray())
                    {
                        string url = Texto(c, "url"), tam = Texto(c, "size");
                        if (url.Length == 0) continue;
                        if (cualquiera.Length == 0) cualquiera = url;
                        if (tam == "large" || (tam == "default" && mejor.Length == 0)) mejor = url;
                    }
                    x.Portada = mejor.Length > 0 ? mejor : cualquiera;
                }
            }
            return x;
        }
        internal static string Texto(JsonElement e, string k) { JsonElement v; return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : ""; }
        private static string TextoONull(JsonElement e, string k) { JsonElement v; return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : null; }
        private static bool? SiNo(JsonElement e, string k)
        {
            JsonElement v;
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(k, out v)) return null;
            if (v.ValueKind == JsonValueKind.True) return true;
            if (v.ValueKind == JsonValueKind.False) return false;
            return null;
        }

        private static readonly object cerrojoEstado = new object();
        private static void CambiaEstado(Action<RocolaOsSpotifyEstado> que)
        {
            lock (cerrojoEstado) { RocolaOsSpotifyEstado e = Estado.Copia(); que(e); Volatile.Write(ref estado, e); }
        }

        // ---------- lo que se hace con cada evento ----------
        private static int colaAvisada = -1;
        // (2-12-2026, N8) lo que se apunta una vez por sesion tambien se CUENTA: las repeticiones («×N») se apuntan al llegar a 10, 100 y 1000 y al cerrarse
        private sealed class Repetida { internal string Que; internal int N; }
        private static readonly Dictionary<string, Repetida> apuntadasUnaVez = new Dictionary<string, Repetida>(StringComparer.Ordinal);
        private static int authRespondidoGen = -1;
        // (24-11-2026, revision de mejoras) solo el hilo de Spotify; tope de 64 para que un Soloist raro no llene la memoria
        private static void ApuntaUnaVez(string clave, string que)
        {
            lock (apuntadasUnaVez)
            {
                Repetida r;
                if (apuntadasUnaVez.TryGetValue(clave, out r))
                {
                    r.N++;
                    if (r.N == 10 || r.N == 100 || r.N == 1000) Apunta(r.Que + " ×" + r.N.ToString(CultureInfo.InvariantCulture) + " hasta ahora");
                    return;
                }
                if (apuntadasUnaVez.Count >= 64) return;
                apuntadasUnaVez[clave] = new Repetida { Que = que, N = 1 };
            }
            Apunta(que + " (se apunta una vez por sesion)");
        }
        // (spotify-1) lo que contesta Soloist mientras el primero aun no tiene sesion (para saber por que tarda): como mucho 5 renglones por conexion, sin llaves
        private static void ApuntaEsperando(string que, bool yaDentro)
        {
            if (yaDentro || soloistTuvoSesion || Estado.Sesion) return;
            if (authApuntadasGen != wsGen) { authApuntadasGen = wsGen; authApuntadas = 0; }
            if (++authApuntadas <= 5) Apunta("esperando la sesion, Soloist contesto: " + que);
        }
        private static void Atiende(Evento e, long ahora)
        {
            if (e.Gen != wsGen) return;   // (de una conexion vieja)
            // (2-12-2026, N7) CUALQUIER mensaje de Soloist despues de preguntarle es senal de vida (un congelado no manda nada); asi no se depende de
            // como conteste exactamente a get_auth_state (auth_state, command_result o un error)
            bool vidaPreguntada = vidaPendiente;   // (la sesion: para saber si la respuesta propia llego mientras se esperaba)
            if (e.Tipo != "_cerrado" && (vidaPendiente || vidaSinRespuesta)) VidaRespondio();
            switch (e.Tipo)
            {
                case "_cerrado":
                    CierraWs("Soloist cerro la conexion");
                    // (24-11-2026, revision de mejoras) sin pisar la espera creciente que CierraWs acaba de poner para una conexion corta
                    proximoIntentoMs = Math.Max(proximoIntentoMs, ahora + 500);
                    return;
                case "auth_state":
                    authRespondidoGen = wsGen; VidaRespondio(); if (vidaPreguntada) VidaProbada();
                    ApuntaEsperando("auth_state logged_in=" + (e.LoggedIn.HasValue ? (e.LoggedIn.Value ? "true" : "false") : "-") + " is_active=" + (e.IsActive.HasValue ? (e.IsActive.Value ? "true" : "false") : "-"), e.LoggedIn == true);
                    CambiaEstado(s => { if (e.LoggedIn.HasValue) s.Sesion = e.LoggedIn.Value; if (e.IsActive.HasValue) s.Activa = e.IsActive.Value; if (e.DeviceName != null) s.Dispositivo = LimpiaTexto(e.DeviceName, 80); });
                    break;
                case "playback_state":
                    CambiaEstado(s =>
                    {
                        if (e.Status != null) s.Status = e.Status;
                        if (e.IsActive.HasValue) s.Activa = e.IsActive.Value;
                        if (e.Volumen >= 0) s.Volumen = e.Volumen;
                        if (e.Shuffle.HasValue) s.Shuffle = e.Shuffle.Value;
                        if (e.Repeat != null) s.Repeat = e.Repeat;
                        if (e.Shuffle.HasValue && e.Repeat != null) s.OpcionesMs = Math.Max(1, Environment.TickCount64);
                        if (e.ContextoUri != null) s.ContextoUri = e.ContextoUri;
                        PonItem(s, e.Item);
                        if (e.PosMs >= 0) { s.PosMs = e.PosMs; s.PosTickMs = Environment.TickCount64; }
                    });
                    MiraRechazada(ahora);
                    break;
                case "position_sync":
                    if (e.PosMs >= 0) CambiaEstado(s => { s.PosMs = e.PosMs; s.PosTickMs = Environment.TickCount64; });
                    break;
                case "track_changed":
                    CambiaEstado(s => PonItem(s, e.Item));
                    MiraRechazada(ahora);
                    break;
                case "playback_changed":
                    CambiaEstado(s => { if (e.Status != null) s.Status = e.Status; });
                    if (e.Status == "playing") pausaNuestra = false;
                    MiraRechazada(ahora);
                    break;
                case "volume_changed":
                    CambiaEstado(s => { if (e.Volumen >= 0) s.Volumen = e.Volumen; });
                    VolumenAl100("aviso de Soloist");
                    break;
                case "device_changed":
                    CambiaEstado(s => { if (e.IsActive.HasValue) s.Activa = e.IsActive.Value; if (e.DeviceName != null) s.Dispositivo = LimpiaTexto(e.DeviceName, 80); });
                    break;
                case "context_changed":
                    CambiaEstado(s => { if (e.ContextoUri != null) s.ContextoUri = e.ContextoUri; });
                    break;
                case "options_changed":
                    CambiaEstado(s => { if (e.Shuffle.HasValue) s.Shuffle = e.Shuffle.Value; if (e.Repeat != null) s.Repeat = e.Repeat; if (e.Shuffle.HasValue && e.Repeat != null) s.OpcionesMs = Math.Max(1, Environment.TickCount64); });
                    break;
                case "queue_changed":
                    // (22-11-2026) solo el aviso, y una vez por cambio (nada mas: no se pausa ni se acaba nada por ella)
                    if (e.EnColaSpotify == colaAvisada) return;
                    colaAvisada = e.EnColaSpotify;
                    if (e.EnColaSpotify > 0) Apunta("la cola de Spotify trae " + e.EnColaSpotify.ToString(CultureInfo.InvariantCulture) + " (" + e.FuentesCola + "): no suena nada de ella sin pedirlo en la rocola");
                    return;
                case "error":
                    // (30-11-2026, revision) el texto de Soloist va limpio y recortado (nunca llaves) al estado de /run y a la bitacora
                    UltimoError = "Soloist: " + LimpiaTexto(e.Mensaje, 160);
                    Apunta("Soloist contesto un error: " + LimpiaTexto(e.Mensaje, 160));
                    if ((e.Mensaje ?? "").IndexOf("seek", StringComparison.OrdinalIgnoreCase) >= 0) SeekRechazado(LimpiaTexto(e.Mensaje, 80), ahora);   // (la 59, punto 7)
                    return;
                case "command_result":
                    // (24-11-2026, revision de mejoras) la respuesta a get_auth_state cuenta como que Soloist oye; un resultado con error se
                    // apunta UNA vez por orden y sesion
                    if (e.Comando == "get_auth_state") ApuntaEsperando("command_result de get_auth_state" + (e.ConError ? " con error: " + (e.Mensaje ?? "") : ""), false);
                    if (e.Comando == "get_auth_state") { authRespondidoGen = wsGen; VidaRespondio(); if (vidaPreguntada && !e.ConError) VidaProbada(); }
                    if (e.Comando == "play") ResultadoDePlay(e, ahora);
                    if (e.Comando == "seek" && e.ConError) SeekRechazado(LimpiaTexto(e.Mensaje ?? "error", 80), ahora);   // (la 59, punto 7)
                    if (e.ConError) ApuntaUnaVez("cr:" + LimpiaTexto(e.Comando ?? "", 32), "Soloist contesto con error a «" + LimpiaTexto(e.Comando ?? "?", 32) + "»: " + (e.Mensaje ?? ""));
                    return;
                default:
                    if (e.Campos != null) ApuntaUnaVez("ev:" + LimpiaTexto(e.Tipo, 32), "Soloist mando un evento que no se conoce: «" + LimpiaTexto(e.Tipo, 32) + "» con los campos " + e.Campos);
                    return;   // (lo que no se conoce)
            }
            RocolaOsSpotifyEstado st = Estado;
            // LA SESION (R2): al entrar, shuffle y repeat apagados y, si no es la bocina activa, activate
            if (st.Sesion && !sesionAntes)
            {
                Apunta("sesion de Spotify dentro (bocina «" + st.Dispositivo + "»" + (st.Activa ? ", activa" : "") + ")");
                MarcaListo(ref sesionPrimeraMs, "sesion");   // (la 55, SP, B19)
                ArreglaOpciones(ahora, true);
                if (!st.Activa) Activa(ahora, "al entrar");
                // (revision) lo que toca de verdad: si la sesion entra despues de conectar (Soloist recien abierto), su playback_state de al
                // conectar no llego; lo que se sabia de antes de una caida (la cancion, su estado) ya no vale
                Manda(Orden("get_state"));
            }
            else if (!st.Sesion && sesionAntes) Apunta("Soloist sin sesion (falta emparejar la bocina desde la app de Spotify, o se cerro la sesion)");
            sesionAntes = st.Sesion;
            if (st.Sesion && (st.Shuffle || (st.Repeat.Length > 0 && st.Repeat != "off"))) ArreglaOpciones(ahora, false);
            if (st.Sesion && !st.Activa && (e.Tipo == "device_changed" || e.Tipo == "playback_state" || e.Tipo == "auth_state")) Activa(ahora, "dejo de ser la bocina activa");
            Evalua(ahora);
        }
        private static void PonItem(RocolaOsSpotifyEstado s, Entidad x)
        {
            if (x == null) return;
            if (x.Uri != s.ItemUri) s.PosMs = -1;   // (revision 51, S2b) otra cancion: la posicion de antes ya no vale
            if (string.IsNullOrEmpty(x.Uri)) { if (s.ItemVacioDesdeMs == 0) s.ItemVacioDesdeMs = Math.Max(1, Environment.TickCount64); }
            else s.ItemVacioDesdeMs = 0;
            s.ItemUri = x.Uri; s.ItemNombre = x.Nombre; s.ItemArtista = x.Artista; s.ItemDisco = x.Disco;   // (30-11-2026: tal cual, EsCopia los compara con los del catalogo; se limpian solo al apuntarlos)
             s.ItemPortada = x.Portada; s.ItemDuracionMs = x.DuracionMs;
        }
        // shuffle y los dos repeat apagados (R3; el orden de la documentacion de Soloist para «off»: primero track, luego context)
        internal const int OpcionesCiertasMs = 60000;
        private static void ArreglaOpciones(long ahora, bool siempre)
        {
            if (!siempre && ahora - ultimoArregloOpcionesMs < 3000) return;
            ultimoArregloOpcionesMs = ahora;
            // (24-11-2026, revision de mejoras) si Soloist ya dijo con certeza (hace menos de 60 s) que shuffle y repeat estan apagados, no se
            // le repiten las tres ordenes antes de cada play; si un options_changed o playback_state trae otra cosa, se corrige como siempre
            RocolaOsSpotifyEstado st = Estado;
            bool ciertas = !st.Shuffle && st.Repeat == "off" && st.OpcionesMs != 0 && ahora - st.OpcionesMs < OpcionesCiertasMs;
            if (!ciertas)
            {
                Manda(OrdenSiNo("set_shuffle", false));
                Manda(OrdenSiNo("set_repeat_track", false));
                Manda(OrdenSiNo("set_repeat_context", false));
            }
            VolumenAl100("antes de tocar");
        }
        // (22-11-2026, el dueno eligio «Vigilar el volumen de Soloist») EL VOLUMEN DE SOLOIST AL 100: el volumen lo pone la rocola (su cadena,
        // el modo noche, los botones de volumen); el de Spotify Connect (lo que alguien mueva desde el telefono o la app, o lo ultimo que
        // tenia) se ignora en rocola-pulso, pero si Soloist lo aplicara por dentro, sus canciones sonarian mas bajo que las tuyas. Cada vez
        // que se va a tocar o que Soloist avisa de otro volumen por debajo de 100, se le pide 100 y se apunta en la bitacora (una vez por
        // valor, con lo que Soloist le pidio a rocola-pulso: 65536 = 100 %), como mucho una vez cada 2 s.
        private static int volumenAvisado = -1; private static long volumenPedidoMs;
        private static void VolumenAl100(string por)
        {
            int v = Estado.Volumen;
            // (23-11-2026, revision) si Soloist aun no dijo su volumen, se le pide 100 una vez por conexion (antes la primera podia sonar baja)
            if (v < 0 && volumenPedidoEnGen != wsGen) { volumenPedidoEnGen = wsGen; Apunta("Soloist aun no decia su volumen (" + por + "): se le pide 100"); Manda("{\"type\":\"command\",\"command\":\"set_volume\",\"volume\":100}"); return; }
            if (v < 0 || v >= 100) { if (v >= 100) volumenAvisado = -1; return; }
            long ahora = Environment.TickCount64;
            if (ahora - volumenPedidoMs < 2000) return;
            volumenPedidoMs = ahora;
            if (v != volumenAvisado)
            {
                volumenAvisado = v;
                uint pulso = 0; try { pulso = Anillo.VolumenPedido; } catch { }
                Apunta("Soloist tenia el volumen en " + v.ToString(CultureInfo.InvariantCulture) + " (" + por + "; a rocola-pulso le pidio "
                    + pulso.ToString(CultureInfo.InvariantCulture) + " de 65536): se le pide 100");
            }
            Manda("{\"type\":\"command\",\"command\":\"set_volume\",\"volume\":100}");
        }
        // UNA PAUSA QUE MANDA LA ROCOLA (al acabar una suya): no cuenta como «se paro», y mientras llega (2 s) lo que siga sonando no es «no pedido»
        private static void PausaNuestra()
        {
            pausaNuestra = true; ultimaPausaNuestraMs = Environment.TickCount64;
            Manda(Orden("pause"));
        }
        private static void Activa(long ahora, string por)
        {
            if (ahora - ultimaActivacionMs < 5000) return;
            ultimaActivacionMs = ahora;
            Apunta("activate (" + por + ")");
            Manda(Orden("activate"));
        }

        // ---------- la pedida o su «copia» (22-11-2026) ----------
        // LO QUE TOCA SOLOIST ES LA PEDIDA: su uri, o la «copia» ya aceptada (Alias), o una nueva copia: lo que Soloist paso a tocar DESPUES del
        // play (no lo que ya tocaba al pedirla) con el mismo titulo y artista, sin acentos ni mayusculas, y la duracion a 3 s. Solo el hilo de Spotify.
        internal const int CopiaToleranciaMs = 3000;
        internal static bool EsLaSuya(RocolaOsSpotifyPeticion p, RocolaOsSpotifyEstado st)
        {
            string u = st.ItemUri ?? "";
            if (u.Length == 0) return false;
            if (u == p.Uri) return true;
            string a = p.Alias;
            if (a != null) return u == a;
            if (u == p.ItemAlPedir || Volatile.Read(ref p.Fase) == RocolaOsSpotifyPeticion.Nueva) return false;
            if (!EsCopia(p.Titulo, p.Artista, Volatile.Read(ref p.DuracionMs), st.ItemNombre, st.ItemArtista, st.ItemDuracionMs)) return false;
            p.Alias = u;
            Apunta("COPIA: Soloist toca «" + u + "» (" + LimpiaTexto(st.ItemNombre, 80) + " - " + LimpiaTexto(st.ItemArtista, 80) + ") en lugar de " + p.Uri + ": mismo titulo, artista y duracion: se acepta como la pedida");
            return true;
        }
        internal static bool EsCopia(string titulo, string artista, int durMs, string titulo2, string artista2, int durMs2)
        {
            string t1 = NormalizaCopia(titulo), t2 = NormalizaCopia(titulo2);
            if (t1.Length == 0 || t1 != t2) return false;
            if (durMs <= 0 || durMs2 <= 0 || Math.Abs(durMs - durMs2) > CopiaToleranciaMs) return false;
            string a1 = NormalizaCopia(artista), a2 = NormalizaCopia(artista2);
            if (a1.Length > 0 && a2.Length > 0 && a1 != a2 && !a1.StartsWith(a2, StringComparison.Ordinal) && !a2.StartsWith(a1, StringComparison.Ordinal)) return false;
            return true;
        }
        // minusculas, sin acentos (UnicodeXp.FormaD: Normalize no separa los acentos con InvariantGlobalization) y solo letras y cifras
        internal static string NormalizaCopia(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string d = UnicodeXp.FormaD(s.ToLowerInvariant());
            System.Text.StringBuilder b = new System.Text.StringBuilder(d.Length);
            foreach (char c in d) if (char.IsLetterOrDigit(c)) b.Append(c);
            return b.ToString();
        }

        // (24-11-2026, revision de mejoras) el sello de tiempo del diagnostico: cuanto va desde que acabo la anterior (Remata); vacio si no hubo una
        // reciente. Solo el hilo de Spotify.
        private static long ultimoAcaboMs;
        private static string HuecoDesdeLaAnterior(long ahora, bool alPlay)
        {
            long u = ultimoAcaboMs;
            if (u == 0 || ahora - u > 120000) return "";
            string ms = Math.Max(0, ahora - u).ToString(CultureInfo.InvariantCulture);
            return alPlay ? ", a " + ms + " ms de que acabo la anterior" : ", hueco " + ms + " ms desde que acabo la anterior";
        }

        // ---------- las reglas de la cancion que suena (R4) ----------
        private static void Evalua(long ahora)
        {
            RocolaOsSpotifyEstado st = Estado;
            foreach (RocolaOsSpotifyPeticion p in vivas)
            {
                int f = Volatile.Read(ref p.Fase);
                // (revision) mandada y Soloist tocando OTRA cosa: lo que entre al anillo en ese rato no es de esta
                bool suya = EsLaSuya(p, st);
                // (22-11-2026) la cancion VACIA (Soloist cargando o cambiando) no es otra: ni contamina, ni la acaba, ni la pausa
                bool vacia = string.IsNullOrEmpty(st.ItemUri);
                if (f == RocolaOsSpotifyPeticion.Mandada && !suya && !vacia && (st.Status == "playing" || st.Status == "buffering")) p.Contaminada = true;
                if (f == RocolaOsSpotifyPeticion.Mandada && suya && (!p.Continuada || p.ContinuaMandada) && (st.Status == "playing" || st.Status == "buffering") && !PausaFiestaPrincipio(p, ahora))
                {
                    p.UltimoEscrito = -1; p.UltimoEscritoMs = ahora;
                    // si en la espera Soloist toco otra cosa, esta empieza donde va el anillo AHORA (lo de antes no se oye); si no, desde el play
                    // (nada de esta se pierde). Antes de pasarla a «Suena»: la fuente lee la fase y luego el ancla.
                    if (p.Contaminada) Interlocked.Exchange(ref p.EscritoAlPedir, Anillo.Escrito);
                    if (p.AnclaPendienteMs >= 0)
                    {   // (22-11-2026) retomada o continuada: lo de despues del play (y su seek) empieza en esa posicion de la cancion
                        Volatile.Write(ref p.AnclaPosMs, p.AnclaPendienteMs);
                        Interlocked.Exchange(ref p.Ancla, Interlocked.Read(ref p.EscritoAlPedir));
                        p.AnclaPendienteMs = -1;
                    }
                    // (2-12-2026, N2) Mandada -> Suena solo si sigue Mandada: si la fuente la dio por Acabada (Acaba, Dispose) en este rato, Acabada es
                    // terminal y nadie la pisa (antes quedaba «Suena» sin fuente: la pedida zombi que luego pausaba a la siguiente)
                    if (Interlocked.CompareExchange(ref p.Fase, RocolaOsSpotifyPeticion.Suena, RocolaOsSpotifyPeticion.Mandada) != RocolaOsSpotifyPeticion.Mandada) continue;
                    Volatile.Write(ref NoEmpezoSeguidas, 0);   // (30-11-2026, revision) llego a sonar
                    if (st.ItemDuracionMs > 0) Volatile.Write(ref p.DuracionMs, st.ItemDuracionMs);
                    Apunta("suena " + p.Uri + " (" + p.Titulo + "), a " + (ahora - Volatile.Read(ref p.MandadaMs)).ToString(CultureInfo.InvariantCulture) + " ms del play" + HuecoDesdeLaAnterior(ahora, false));
                    f = RocolaOsSpotifyPeticion.Suena;
                }
                if (f != RocolaOsSpotifyPeticion.Suena || Volatile.Read(ref p.Motivo) != 0) continue;
                if (RocolaOsPausaFiesta.Quiere || pausaFiestaPuesta || p.SigueDesdeMs != 0) continue;   // (la pausa del modo fiesta no es un corte)
                if (p.Continuada && ahora - p.ContinuaDesdeMs < ContinuaGraciaMs) continue;   // (recien seguida: Soloist aun se acomoda)
                if (p.PorPausa) { p.PorPausa = false; p.Continuada = false; }   // (volvio de la pausa: su unica oportunidad sigue siendo suya)
                // (2-12-2026, N1) sin sesion: por Corta, como el WebSocket caido o la bocina inactiva. Un Soloist que se reinicia o reconecta en menos de
                // 10 s manda primero «auth_state» con logged_in:false (o un playback_state) y antes la daba por acabada al instante, sin intentar seguirla;
                // Corta decide sola: con menos de 10 s sonados, adelantada sin adoptar o cerca del final acaba (Termina) y si no se intenta seguir
                // (MandaSeguir espera a que vuelva la sesion y no manda nada a un Soloist sin ella; a los 15 s, o 60 reiniciandose, acaba)
                if (!st.Sesion) Corta(p, RocolaOsSpotifyPeticion.SinSesion, ahora);
                else if (!st.Activa) Corta(p, RocolaOsSpotifyPeticion.Inactiva, ahora);
                else if (vacia && ahora - st.ItemVacioDesdeMs < VaciaMs) continue;   // (pasajera: se espera; si de verdad no suena, SinSonido)
                else if (!suya && !vacia) Termina(p, RocolaOsSpotifyPeticion.OtraCancion);
                else if ((st.Status == "paused" || st.Status == "idle") && !pausaNuestra) Corta(p, RocolaOsSpotifyPeticion.Parada, ahora);
            }
        }
        // (22-11-2026) UN CORTE A MEDIA CANCION: con 10 s o mas sonados se intenta seguir una vez desde donde iba (la fuente espera en silencio,
        // Fase «Mandada»); con menos, o la segunda vez, se acaba como antes (Termina). El credito (27-11-2026): con 10 s o mas se devuelve solo si no llego a la mitad.
        internal const int ContinuaMaxMs = 15000, ContinuaGraciaMs = 3000;
        // (24-11-2026, revision de mejoras) con Soloist reiniciandose (fase del vigilante «esperando» o «arrancando») seguir una cortada tiene
        // 60 s en vez de 15, y la seguridad de la fuente va a la par; el credito se devuelve por las mismas reglas de siempre
        internal const int ContinuaLargaMs = 60000;
        internal static bool SoloistReiniciandose { get { string f = FaseVigilante; return f == "esperando" || f == "arrancando"; } }
        internal const double PocoSonidoSeg = 10.0;   // (= RocolaOsFuenteSpotify.PocoSonidoSeg)
        internal static void Corta(RocolaOsSpotifyPeticion p, int motivo, long ahora)   // (internal: --prueba-spotify-nucleo)
        {
            int pos = Volatile.Read(ref p.PosicionMs);
            int dur = Volatile.Read(ref p.DuracionMs);
            if (p.DeLaCasa) { Termina(p, motivo); return; }   // (encargo TS) lo de la casa no se sigue: si la app paro, se acabo
            if (p.Continuada || pos < (int)(PocoSonidoSeg * 1000) || (p.Adelantada && !p.Adoptada) || (dur > 0 && pos >= dur - 5000) || CerrandoLaRocola)
            {
                if (p.Continuada) Apunta("se corto otra vez " + p.Uri + " a los " + Seg(pos) + " s (" + RocolaOsSpotifyPeticion.Motivos[motivo] + "): ya no se intenta seguir");
                Termina(p, motivo);
                return;
            }
            p.Continuada = true; p.ContinuaMotivo = motivo; p.ContinuaDesdeMs = ahora; p.ContinuaMandada = false;
            p.ContinuaLarga = SoloistReiniciandose;
            // (2-12-2026, N2) Suena -> Mandada solo si sigue Suena (si la fuente ya la dio por Acabada, ahi se queda y no se manda nada)
            if (Interlocked.CompareExchange(ref p.Fase, RocolaOsSpotifyPeticion.Mandada, RocolaOsSpotifyPeticion.Suena) != RocolaOsSpotifyPeticion.Suena) { p.Continuada = false; return; }
            Apunta("se corto " + p.Uri + " (" + p.Titulo + ") a los " + Seg(pos) + " s: " + RocolaOsSpotifyPeticion.Motivos[motivo] + "; se intenta seguir desde ahi (una vez)" + (p.ContinuaLarga ? "; Soloist se esta reiniciando (vigilante " + FaseVigilante + "): seguir tiene " + (ContinuaLargaMs / 1000).ToString(CultureInfo.InvariantCulture) + " s en vez de " + (ContinuaMaxMs / 1000).ToString(CultureInfo.InvariantCulture) : ""));
            MandaSeguir(p, ahora);
        }
        // activate, play y seek a donde iba (si Soloist esta para tocar; si no, Peticiones lo vuelve a intentar hasta ContinuaMaxMs)
        private static void MandaSeguir(RocolaOsSpotifyPeticion p, long ahora)
        {
            RocolaOsSpotifyEstado st = Estado;
            if (p.ContinuaMandada || !st.Ws || !st.Sesion) return;
            ultimaActivacionMs = 0; Activa(ahora, "para seguir la cortada");
            ArreglaOpciones(ahora, true);
            Interlocked.Exchange(ref p.EscritoAlPedir, Anillo.Escrito);
            p.ItemAlPedir = st.ItemUri ?? "";
            p.Contaminada = false;
            pausaNuestra = false;
            int pos = Volatile.Read(ref p.PosicionMs);
            if (!MandaPlay(p.Uri)) return;
            Manda(OrdenSeek(pos));
            p.AnclaPendienteMs = pos; p.SeekMandadoMs = Math.Max(1, ahora); p.SeekSonidoMs = 0; p.PrincipioDesdeMs = 0;
            p.ContinuaMandada = true;
            Volatile.Write(ref p.MandadaMs, ahora);
            Apunta("sigue " + p.Uri + ": activate, play y seek a " + Seg(pos) + " s");
        }
        // (la 59, punto 7) SOLOIST NO DEJO ADELANTAR: en el bar (18-12-2026 16:10) tras «sigue ... seek a 122.0 s» llego «seek failed: seek_to_restricted».
        // La cancion sigue desde su principio (el play ya se hizo), pero la rocola la anclaba en el s 122: podia acabarla por duracion antes de tiempo
        // (le «faltaban» 122 s menos) o no devolver lo que tocaba. Si en los SeekRespuestaMs siguientes Soloist dice que el seek fallo, el ancla de esa
        // pedida vuelve al s 0: antes de sonar, se ancla ahi; ya sonando, la fuente rehace su cuenta sin mover lo que lee (AnclaCorregida)
        internal const int SeekRespuestaMs = 5000;
        internal static void SeekRechazado(string que, long ahora)   // (internal: --prueba-spotify-nucleo)
        {
            foreach (RocolaOsSpotifyPeticion p in vivas)
            {
                long m = p.SeekMandadoMs;
                if (m == 0 || ahora - m > SeekRespuestaMs || Volatile.Read(ref p.Fase) == RocolaOsSpotifyPeticion.Acabada) continue;
                p.SeekMandadoMs = 0;
                int era = p.AnclaPendienteMs >= 0 ? p.AnclaPendienteMs : Volatile.Read(ref p.AnclaPosMs);
                if (p.AnclaPendienteMs >= 0) p.AnclaPendienteMs = 0;
                else { Volatile.Write(ref p.AnclaPosMs, 0); Interlocked.Increment(ref p.AnclaCorregida); }
                Apunta("Soloist no dejo adelantar " + p.Uri + " al s " + Seg(era) + " (" + que + "): suena desde su principio y la rocola cuenta desde ahi");
            }
        }
        // (22-11-2026) el seek de Soloist: «position_ms» como en su playback_state (sin confirmar con el Soloist de verdad)
        private static string OrdenSeek(int ms) { return "{\"type\":\"command\",\"command\":\"seek\",\"position_ms\":" + Math.Max(0, ms).ToString(CultureInfo.InvariantCulture) + "}"; }
        private static string Seg(int ms) { return (ms / 1000.0).ToString("0.0", CultureInfo.InvariantCulture); }
        internal const int VaciaMs = 5000;   // (22-11-2026) cuanto se espera con la cancion vacia antes de mirar si se paro
        // (la 59, punto 9) ¿LA PEDIDA ACABO SOLA? Iba en sus ultimos FinSoloMs (donde la deja la fuente, que va un poco detras de lo que Soloist ya toco):
        // lo que Soloist ponga entonces es su autoplay, no algo que alguien pidio. Y cuando acabo sola la ultima (Termina o Remata con su final natural):
        // durante AutoplayGraciaMs lo que Soloist toque sin pedirlo se pausa igual pero no se cuenta ni se apunta como «NO PEDIDO» (NoPedido)
        internal const int FinSoloMs = 5000, AutoplayGraciaMs = 8000;
        private static long ultimoAcaboSolaMs;
        internal static bool AcaboSola(RocolaOsSpotifyPeticion p)
        {
            int pos = Volatile.Read(ref p.PosicionMs), dur = Volatile.Read(ref p.DuracionMs);
            return dur > 0 && pos > 0 && pos >= dur - FinSoloMs;
        }
        // LA DA POR ACABADA: donde va ahora el anillo es su frontera (la fuente lee hasta ahi y acaba); lo que siga sonando en Soloist, en pausa
        private static void Termina(RocolaOsSpotifyPeticion p, int motivo)
        {
            if (Interlocked.CompareExchange(ref p.Motivo, motivo, 0) != 0) return;
            long e = Anillo.Escrito;
            long f;
            do { f = Interlocked.Read(ref p.Frontera); if (e >= f) break; } while (Interlocked.CompareExchange(ref p.Frontera, e, f) != f);
            // (2-12-2026, N8) siempre con donde iba, lo que dura y lo que decia Soloist, para diagnosticar a distancia (antes solo lo hacia Corta)
            RocolaOsSpotifyEstado sd = Estado;
            string s = Estado.Status;
            bool casaSigue = p.DeLaCasa && RocolaOsMusicaCasa.Encendida && motivo == RocolaOsSpotifyPeticion.OtraCancion;   // (encargo TS) la app paso a su siguiente: no es un NO PEDIDO ni se pausa; se ofrecera sola
            // (la 59, punto 9) AL ACABAR SOLA, Soloist pasa a su recomendacion (su autoplay): con la pedida en sus ultimos 5 s eso no es «algo que nadie pidio»
            // (en el bar, 79 de 79 «NO PEDIDO» desde el 16-12 cayeron ahi). Se pausa igual, pero no se cuenta (no_pedidas del diario y del estado), no sale
            // el renglon «NO PEDIDO» (las falsas alarmas del dueno) y, con la musica de la casa, no se recuerda la recomendacion en lugar de lo de la app
            bool sigueSola = !casaSigue && motivo == RocolaOsSpotifyPeticion.OtraCancion && AcaboSola(p);
            if (sigueSola) ultimoAcaboSolaMs = Math.Max(1, Environment.TickCount64);
            Apunta("acaba " + p.Uri + ": " + RocolaOsSpotifyPeticion.Motivos[motivo] + " (iba en el s " + Seg(Volatile.Read(ref p.PosicionMs)) + " de " + Seg(Volatile.Read(ref p.DuracionMs))
                + "; Soloist: " + (sd.Status.Length > 0 ? sd.Status : "-") + (sd.ItemUri.Length > 0 ? " «" + LimpiaTexto(sd.ItemUri, 80) + "»" : "") + ")"
                + (sigueSola && (s == "playing" || s == "buffering") ? "; al acabar Soloist siguio solo con lo suyo: se pausa (no es un no pedido)" : ""));
            if (casaSigue) Apunta("casa: la app paso a otra cancion: se ofrecera a la rocola");
            if (!casaSigue && !sigueSola && motivo == RocolaOsSpotifyPeticion.OtraCancion && (s == "playing" || s == "buffering") && !string.IsNullOrEmpty(Estado.ItemUri))
            {   // lo que empezo en su lugar no lo pidio la rocola (un celular, autoplay, la cola de Spotify): la pausa de abajo lo calla
                Interlocked.Increment(ref NoPedidas); RocolaOsSpotifyDiario.NoPedida();   // (2-12-2026, el diario)
                Apunta("NO PEDIDO: Soloist paso a «" + LimpiaTexto(Estado.ItemUri, 80) + "» (" + LimpiaTexto(Estado.ItemNombre, 80) + ") sin que la rocola lo pidiera: pausa, no suena ni se cobra");
                if (!p.DeLaCasa) CasaRecuerda(Estado, Environment.TickCount64);   // (encargo TS) con el interruptor encendido, la app recupera la palabra al acabar lo pagado
            }
            if (motivo != RocolaOsSpotifyPeticion.SinSesion && (s == "playing" || s == "buffering") && !casaSigue) { PausaNuestra(); }
        }
        // desde cuando Soloist no esta para tocar (sin el WebSocket o sin sesion; 0 = si esta)
        private static long fueraDesdeMs;
        internal const int FueraMs = 10000;
        internal const int UltimoIntentoMs = 9000;   // (22-11-2026) el ultimo play, antes de los 15 s de NoEmpiezaMs
        private static void Peticiones(long ahora)
        {
            if (!RocolaOsPausaFiesta.Quiere && Interlocked.Exchange(ref adelantoDesdeXp, 0) == 1)
            {   // (rapido-spotify) solo si no hay ninguna de Spotify viva (ni sonando ni por rematar: una sustitucion invisible, por ejemplo)
                RocolaOsSpotifyPeticion act = Actual;
                if (act == null || act.Rematada) Adelanta(null);
            }
            RocolaOsSpotifyPeticion n = Actual;
            RocolaOsSpotifyPeticion vieja;
            while (nuevas.TryDequeue(out vieja))
                if (!ReferenceEquals(vieja, n) && !vivas.Contains(vieja) && !vieja.Rematada) vivas.Add(vieja);   // (no es la actual: no recibe play; la remata su fuente)
            if (n != null && !vivas.Contains(n) && !n.Rematada)
            {
                // (rapido-spotify) XP abrio OTRA (no la adelantada): la adelantada se deja sin pausar (el play de la nueva la sustituye)
                RocolaOsSpotifyPeticion ad = Volatile.Read(ref adelantada);
                if (ad != null && !ReferenceEquals(ad, n) && Interlocked.CompareExchange(ref adelantada, null, ad) == ad)
                {
                    vivas.Remove(ad);
                    Apunta("el play adelantado de " + ad.Uri + " no se uso: XP abrio " + n.Uri);
                }
                vivas.Add(n);
            }
            RocolaOsSpotifyEstado st = Estado;
            if (st.Ws && st.Sesion) fueraDesdeMs = 0; else if (fueraDesdeMs == 0) fueraDesdeMs = ahora;
            PausaFiestaVuelta(ahora);
            bool fuera = fueraDesdeMs != 0 && ahora - fueraDesdeMs > FueraMs;
            for (int i = 0; i < vivas.Count; i++)
            {
                RocolaOsSpotifyPeticion p = vivas[i];
                int f = Volatile.Read(ref p.Fase);
                if (f == RocolaOsSpotifyPeticion.Acabada) { Remata(p); vivas.RemoveAt(i); i--; continue; }
                if (PausaFiestaRetiene(p, ahora)) continue;
                // (rapido-spotify) UNA ADELANTADA QUE NADIE TOMO: se acabo antes (un celular, Soloist fuera...) o XP no la abrio en 30 s. Se deja; si
                // Soloist aun la toca, en pausa (nadie la oye ni la pago esta peticion: el credito sigue en la cola de XP)
                if (p.Adelantada && !p.Adoptada && (Volatile.Read(ref p.Motivo) != 0 || ahora - Volatile.Read(ref p.MandadaMs) > AdelantoMaxMs))
                {
                    if (Interlocked.CompareExchange(ref adelantada, null, p) == p)
                    {
                        vivas.RemoveAt(i); i--;
                        if (Volatile.Read(ref p.Motivo) == 0 && EsLaSuya(p, Estado) && (Estado.Status == "playing" || Estado.Status == "buffering")) PausaNuestra();
                        Apunta("el play adelantado de " + p.Uri + " no se uso" + (Volatile.Read(ref p.Motivo) != 0 ? " (" + RocolaOsSpotifyPeticion.Motivos[Volatile.Read(ref p.Motivo)] + ")" : " en 30 s"));
                        if (p.Uri == adelantoFalloUri) adelantoFallos++; else { adelantoFalloUri = p.Uri; adelantoFallos = 1; }
                        if (adelantoFallos == AdelantoFallosMax) Apunta("el play adelantado de " + p.Uri + " fallo " + AdelantoFallosMax.ToString(CultureInfo.InvariantCulture) + " veces: ya no se adelanta, suena con el play de siempre");
                        continue;
                    }
                    if (!p.Adoptada) continue;   // (la esta tomando la fuente ahora mismo: la siguiente vuelta la ve adoptada)
                }
                // (revision «sonido-hilos-y-fallos») SOLOIST FUERA mas de 10 s (el WebSocket caido o sin sesion: se cayo, caduco, no tiene la
                // llave, no hay internet para entrar) y a esta le toca o espera: no puede sonar. Acaba YA y su credito vuelve (R4 y R9), en vez
                // de 15 s de silencio por cada una de la cola. La fuente la remata al momento (Frontera y Motivo antes de mandar play).
                if (f == RocolaOsSpotifyPeticion.Mandada && p.Continuada && Volatile.Read(ref p.Motivo) == 0)
                {   // (22-11-2026) la cortada que se intenta seguir: el play si aun no se pudo mandar; a los 15 s sin volver a sonar, acaba sin devolver
                    if (SoloistReiniciandose && !p.ContinuaLarga) { p.ContinuaLarga = true; Apunta("Soloist se esta reiniciando (vigilante " + FaseVigilante + "): seguir " + p.Uri + " tiene " + (ContinuaLargaMs / 1000).ToString(CultureInfo.InvariantCulture) + " s en vez de " + (ContinuaMaxMs / 1000).ToString(CultureInfo.InvariantCulture)); }
                    int maxMs = p.ContinuaLarga ? ContinuaLargaMs : ContinuaMaxMs;
                    if (ahora - p.ContinuaDesdeMs > maxMs)
                    {
                        Apunta("no se pudo seguir " + p.Uri + " en " + (maxMs / 1000).ToString(CultureInfo.InvariantCulture) + " s: acaba (" + RocolaOsSpotifyPeticion.Motivos[p.ContinuaMotivo] + "), ya habia sonado " + Seg(Volatile.Read(ref p.PosicionMs)) + " s de " + Seg(Volatile.Read(ref p.DuracionMs)) + " (el credito vuelve si no llego a la mitad)");
                        Termina(p, p.ContinuaMotivo);
                    }
                    else { MandaSeguir(p, ahora); if (p.PorPausa) Evalua(ahora); }
                    continue;
                }
                if ((f == RocolaOsSpotifyPeticion.Nueva || f == RocolaOsSpotifyPeticion.Mandada) && fuera && Volatile.Read(ref p.Motivo) == 0)
                {
                    Termina(p, st.Ws ? RocolaOsSpotifyPeticion.SinSesion : RocolaOsSpotifyPeticion.WsCaido);
                    continue;
                }
                if (f == RocolaOsSpotifyPeticion.Nueva && ReferenceEquals(p, Actual) && st.Ws && st.Sesion)
                {
                    // PLAY (R3): la bocina activa, shuffle y repeat apagados, y la que pidio la rocola
                    // (2-12-2026, N2) Nueva -> Mandada ANTES de mandar nada y solo si sigue Nueva: una que la fuente ya cerro (Dispose) no recibe play
                    // (Soloist tocaria algo que nadie lee y a los 4 s se le mandaria otra vez); si el play no sale, vuelve a Nueva
                    Volatile.Write(ref p.MandadaMs, ahora);
                    if (Interlocked.CompareExchange(ref p.Fase, RocolaOsSpotifyPeticion.Mandada, RocolaOsSpotifyPeticion.Nueva) != RocolaOsSpotifyPeticion.Nueva) continue;
                    if (p.DeLaCasa)
                    {   // (encargo TS) Soloist YA la toca (la puso la app): no se le manda play; lo que haya en el anillo desde ahora es suyo
                        Interlocked.Exchange(ref p.EscritoAlPedir, Anillo.Escrito);
                        p.ItemAlPedir = st.ItemUri ?? ""; p.Contaminada = false; pausaNuestra = false;
                        // (revision 51, S2b) Soloist ya lleva sonando un rato: la cancion empieza en SU posicion (la barra, la letra y el final por duracion)
                        int posCasa = -1;
                        if (st.ItemUri == p.Uri && st.PosMs >= 0 && st.PosTickMs > 0)
                            posCasa = (int)Math.Min(int.MaxValue / 2, (long)st.PosMs + (st.Status == "playing" ? Math.Max(0, Math.Min(10000, Environment.TickCount64 - st.PosTickMs)) : 0));
                        int durC = st.ItemDuracionMs > 0 ? st.ItemDuracionMs : p.DuracionMs;
                        if (posCasa > 0 && (durC <= 0 || posCasa < durC)) { p.AnclaPendienteMs = posCasa; Volatile.Write(ref p.CasaPosMs, posCasa); } else posCasa = -1;
                        Apunta("casa: " + p.Uri + " (" + p.Titulo + "): la rocola la toma sin mandar play (Soloist ya la toca" + (posCasa > 0 ? ", va por " + Seg(posCasa) + " s" : "") + ")");
                        Evalua(ahora);
                        continue;
                    }
                    if (!st.Activa) { ultimaActivacionMs = 0; Activa(ahora, "para tocar"); }
                    ArreglaOpciones(ahora, true);
                    Interlocked.Exchange(ref p.EscritoAlPedir, Anillo.Escrito);
                    p.ItemAlPedir = st.ItemUri ?? "";
                    p.Contaminada = st.ItemUri != p.Uri && (st.Status == "playing" || st.Status == "buffering");
                    pausaNuestra = false;
                    if (MandaPlay(p.Uri))
                    {
                        if (p.SeekMs > 0) { Manda(OrdenSeek(p.SeekMs)); p.AnclaPendienteMs = p.SeekMs; p.SeekMandadoMs = Math.Max(1, ahora); }   // (22-11-2026: la retomada, desde donde iba)
                        Apunta("play " + p.Uri + " (" + p.Titulo + ")" + (p.SeekMs > 0 ? ": retomada, seek a " + Seg(p.SeekMs) + " s" : "") + HuecoDesdeLaAnterior(ahora, true));
                        Evalua(ahora);
                    }
                    else Interlocked.CompareExchange(ref p.Fase, RocolaOsSpotifyPeticion.Nueva, RocolaOsSpotifyPeticion.Mandada);
                }
                else if (f == RocolaOsSpotifyPeticion.Mandada && Volatile.Read(ref p.Motivo) == 0 && !p.DeLaCasa && !p.Reintentada && !(p.Adelantada && !p.Adoptada) && ahora - Volatile.Read(ref p.MandadaMs) > 4000 && st.Ws && st.Sesion)
                {   // a los 4 s Soloist aun no la toca: se le pide otra vez (una vez)
                    p.Reintentada = true;
                    Apunta("play otra vez " + p.Uri + " (a los 4 s seguia «" + LimpiaTexto(st.ItemUri, 80) + "» " + st.Status + ")");
                    Interlocked.Exchange(ref p.EscritoAlPedir, Anillo.Escrito);
                    MandaPlay(p.Uri);
                    if (p.SeekMs > 0) Manda(OrdenSeek(p.SeekMs));   // (22-11-2026: la retomada)
                }
                else if (f == RocolaOsSpotifyPeticion.Mandada && Volatile.Read(ref p.Motivo) == 0 && !p.DeLaCasa && p.Reintentada && !p.UltimoIntento && !(p.Adelantada && !p.Adoptada) && ahora - Volatile.Read(ref p.MandadaMs) > UltimoIntentoMs && st.Ws && st.Sesion && !EsLaSuya(p, st))
                {   // (22-11-2026) a los 9 s sigue sin tocarla (Soloist atorado en otra cosa): la bocina otra vez activa y un ultimo play, antes de los
                    // 15 s en que la fuente la da por fallida y devuelve el credito (NoEmpiezaMs)
                    p.UltimoIntento = true;
                    Apunta("ultimo intento " + p.Uri + " (a los " + (UltimoIntentoMs / 1000).ToString(CultureInfo.InvariantCulture) + " s seguia «" + LimpiaTexto(st.ItemUri, 80) + "» " + st.Status + "): activate y play");
                    ultimaActivacionMs = 0; Activa(ahora, "ultimo intento");
                    ArreglaOpciones(ahora, true);
                    Interlocked.Exchange(ref p.EscritoAlPedir, Anillo.Escrito);
                    pausaNuestra = false;
                    MandaPlay(p.Uri);
                    if (p.SeekMs > 0) Manda(OrdenSeek(p.SeekMs));   // (22-11-2026: la retomada)
                }
                else if (f == RocolaOsSpotifyPeticion.Suena && Volatile.Read(ref p.Motivo) == 0)
                {
                    // el WebSocket caido mas de 10 s, o el anillo sin sonido mas de 5 s estando en «playing» (R4)
                    if (p.Continuada && ahora - p.ContinuaDesdeMs < ContinuaGraciaMs) p.UltimoEscritoMs = ahora;   // (recien seguida)
                    else if (!st.Ws && ahora - st.WsCambioMs > 10000) Corta(p, RocolaOsSpotifyPeticion.WsCaido, ahora);
                    else if (p.Adelantada && !p.Adoptada) p.UltimoEscritoMs = ahora;   // (rapido-spotify: sin lector Soloist no puede escribir)
                    else if (st.Status == "playing")
                    {
                        // (la prueba del sistema entero en QEMU, sistema/ACT_qemu_spotify.md) solo cuenta mientras el anillo esta VACIO para la
                        // rocola: si hay sonido esperando a que la rocola lo lea, Soloist no puede escribir mas (rocola-pulso solo le deja ~250 ms
                        // por delante) y el que no lee es la rocola -su tarjeta aun arrancando, la pantalla parada-, no Soloist. Antes se
                        // devolvia la primera de Spotify cada vez que la rocola tardaba mas de 5 s en arrancar la salida (en QEMU, 3 de 3).
                        long e = Anillo.Escrito;
                        if (e != p.UltimoEscrito || Anillo.Pendientes > 0) { p.UltimoEscrito = e; p.UltimoEscritoMs = ahora; }
                        else if (ahora - p.UltimoEscritoMs > 5000) Corta(p, RocolaOsSpotifyPeticion.SinSonido, ahora);
                    }
                    else p.UltimoEscritoMs = ahora;
                }
            }
        }
        // (2-12-2026, N5) LOS CREDITOS QUE AUN NO SE PUDIERON DEVOLVER (el encargo a la pantalla fallo). Los toma una sola vez, con Exchange, quien
        // los devuelva (el latido, que muestra el aviso; o el cierre antes de guardar el estado, sin aviso).
        private static int devolucionesPendientes;
        internal static readonly System.Collections.Concurrent.ConcurrentQueue<string> DevueltasPendientes = new System.Collections.Concurrent.ConcurrentQueue<string>();   // (barrido 70) cuales son: su uri
        internal static int DevolucionesPendientes { get { return Volatile.Read(ref devolucionesPendientes); } }
        internal static int TomaDevolucionesPendientes() { return Interlocked.Exchange(ref devolucionesPendientes, 0); }
        // (2-12-2026, N6) LOS ESTATICOS QUE VIVEN TODA LA SESION: Pistas (cada cancion de Spotify que se pidio, tambien las que no entraron a la cola:
        // sin credito, repetida) y portadasPedidas (solo se quita en un fallo). Cuestan cientos de bytes cada una; en dias de uso son unos MB. Pasado
        // el tope se podan (lo llama el latido de la pantalla, una vez por minuto): de Pistas todo lo que no sea lo que suena, la cola de XP ni la
        // pedida de ahora (una pista que luego se necesite se vuelve a poner al pedirla); de portadasPedidas, todo (si la portada ya esta bajada
        // PidePortada la ve en /run antes de mirarla; si LimpiaPortadas la borro, se vuelve a pedir, que es lo que debe pasar).
        internal const int TopePistas = 2000;
        internal static int PodaEstaticos(HashSet<string> vivas)
        {
            int quitadas = 0;
            if (vivas != null && Pistas.Count > TopePistas)
            {
                RocolaOsSpotifyPeticion act = Actual;
                foreach (string k in new List<string>(Pistas.Keys))
                {
                    if (vivas.Contains(k) || (act != null && act.Uri == k)) continue;
                    RocolaOsSpotifyPista x;
                    if (Pistas.TryRemove(k, out x)) quitadas++;
                }
            }
            if (portadasPedidas.Count > TopePistas) { quitadas += portadasPedidas.Count; portadasPedidas.Clear(); }
            return quitadas;
        }
        // LA REMATA (la fuente ya acabo): que Soloist no siga solo, el credito si toca, la bitacora
        internal static void Remata(RocolaOsSpotifyPeticion p)   // (internal: --prueba-spotify-nucleo)
        {
            if (p.Rematada) return;
            p.Rematada = true;
            if (Volatile.Read(ref p.Motivo) == 0) Volatile.Write(ref p.Motivo, p.FinMotivo);
            // (revision) LA SALVAGUARDA DEL PLAY ADELANTADO: probado solo con el Soloist falso, que sin lector no avanza. Si un Soloist de verdad
            // avanzara por su reloj sin poder escribir (y se comiera el principio), la adelantada acabaria bien pero mas corta que su duracion:
            // entonces el adelanto se apaga para siempre en esta rocola (rocola_spotify_sin_adelanto.txt) y todo vuelve a ser como antes de
            // rapido-spotify (el play al abrir la fuente). Lo mas que se pierde es el principio de UNA cancion.
            int durAd = Volatile.Read(ref p.DuracionMs);
            // (23-11-2026, revision) solo con un final de verdad, sin retomada ni corte seguido: antes una cortada en sus ultimos 5 s (normal) lo
            // apagaba para siempre
            if (p.Adelantada && p.Adoptada && !p.Devolver && p.TerminoReal && !p.Continuada && p.DesdeMs == 0 && p.FinMotivo == RocolaOsSpotifyPeticion.Termino && durAd > 0 && (p.SegundosSonados + p.RecortadoSeg) * 1000 < durAd - AdelantoFaltaMaxMs)   // (27-11-2026) con el silencio recortado: antes 3 con silencio apagaban el adelanto 7 dias
                ApagaAdelanto("la adelantada " + p.Uri + " sono " + p.SegundosSonados.ToString("0.0", CultureInfo.InvariantCulture) + " s de " + (durAd / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s");
            else if (p.Adelantada && p.Adoptada && !p.Devolver && p.TerminoReal && !p.Continuada && p.DesdeMs == 0 && p.FinMotivo == RocolaOsSpotifyPeticion.Termino && durAd > 0 && adelantoCortos > 0)
            {   // un uso bueno: la cuenta de fallos seguidos vuelve a 0
                Apunta("el play adelantado de " + p.Uri + " sono entera: la cuenta de fallos seguidos (" + adelantoCortos.ToString(CultureInfo.InvariantCulture) + ") vuelve a 0");
                adelantoCortos = 0;
            }
            string s = Estado.Status;
            if (p.DeLaCasa && CasaRemata(p)) { Apunta("casa: " + p.Uri + " acabo (" + RocolaOsSpotifyPeticion.Motivos[p.FinMotivo] + "): no se pausa a Soloist, lo que siga es de la app"); }   // (encargo TS)
            else if (ReferenceEquals(p, Actual) && p.FinMotivo == RocolaOsSpotifyPeticion.Termino && !p.Devolver && !p.DeLaCasa && Adelanta(p)) { }   // (rapido-spotify)
            else if (ReferenceEquals(p, Actual) && (s == "playing" || s == "buffering")) { PausaNuestra(); }
            ultimoAcaboMs = Environment.TickCount64;
            if (p.FinMotivo == RocolaOsSpotifyPeticion.Termino && !p.Devolver && !p.DeLaCasa) ultimoAcaboSolaMs = Math.Max(1, ultimoAcaboMs);   // (la 59, punto 9)
            // (2-12-2026, la sesion al juntar el diario) un play ADELANTADO que ninguna fuente llego a tomar (se cancelo, o Soloist lo rechazo antes de que XP abriera la cancion) no es
            // el final de una pedida: no se cuenta en el diario (la pedida de verdad se cuenta cuando su fuente acaba)
            bool sinFuente = p.Adelantada && !p.Adoptada;
            string seg = p.SegundosSonados.ToString("0.0", CultureInfo.InvariantCulture);
            string extra = " [huecos a media cancion " + p.HuecoMs.ToString(CultureInfo.InvariantCulture) + " ms, subdesbordes del anillo " + p.Subdesb.ToString(CultureInfo.InvariantCulture) + "]"
                + (p.DesdeMs > 0 ? " (retomada desde " + Seg(p.DesdeMs) + " s)" : "") + (p.Continuada ? " (siguio tras un corte: " + RocolaOsSpotifyPeticion.Motivos[p.ContinuaMotivo] + ")" : "");
            if (p.Devolver && !p.DeLaCasa)   // (encargo TS: lo de la casa nunca devuelve nada)
            {
                Interlocked.Increment(ref Devueltas);
                if (!p.Sustituida && !sinFuente) RocolaOsSpotifyDiario.Remata(true, p.FinMotivo, false, p.DesdeMs == 0 ? p.SilencioAntesMs : -1, p.DesdeMs == 0 ? p.SuenaTrasMs : -1);   // (2-12-2026, el diario)
                Apunta("DEVUELTA " + p.Uri + " (" + p.Titulo + "): " + RocolaOsSpotifyPeticion.Motivos[p.FinMotivo] + ", sono " + seg + " s" + extra
                    + (p.DevueltaPorMitad ? ": NO LLEGO A LA MITAD (iba en el s " + Seg(p.EnCancionMs) + " de " + Seg(Volatile.Read(ref p.DuracionMs)) + ")" : "") + ": se devuelve el credito");
                // (2-12-2026, N5) si el encargo no se pudo hacer (la rocola ya sin ventana: un cierre, un reinicio por SIGUSR1) el credito NO se pierde en
                // silencio: queda pendiente y lo devuelven el latido de la pantalla o el cierre (RocolaOsSpotifyDevuelvePendientes), una sola vez
                // (la 59, ERRORES-59 punto 24) lo que puso un telefono ya no llega aqui con Devolver: su fuente va con SinDevolver (RocolaOsTfMarcaLector)
                if (!RocolaOs.Encarga("spotify-devuelve", delegate { Form1 r = RocolaOs.LaRocola; if (r != null) { r.RocolaOsSpotifyYaDevuelta(p.Uri); r.RocolaOsSpotifyDevuelve(); } }))
                {
                    DevueltasPendientes.Enqueue(p.Uri);
                    int pend = Interlocked.Increment(ref devolucionesPendientes);
                    Apunta("el credito de " + p.Uri + " no se pudo devolver al momento (la rocola no esta lista): queda pendiente (" + pend.ToString(CultureInfo.InvariantCulture) + "); lo devuelve el latido o el cierre");
                }
            }
            else
            {
                if (p.SegundosSonados > 0 && !p.DeLaCasa) Interlocked.Increment(ref Sonadas);
                // (2-12-2026, el diario) entera = acabo bien; si no, «otra» (saltada, cierre, un corte ya pasada la mitad). Una retomada no mide el arranque
                if (!p.Sustituida && !sinFuente && !p.DeLaCasa) RocolaOsSpotifyDiario.Remata(false, p.FinMotivo, p.FinMotivo == RocolaOsSpotifyPeticion.Termino, p.DesdeMs == 0 ? p.SilencioAntesMs : -1, p.DesdeMs == 0 ? p.SuenaTrasMs : -1);
                Apunta((p.DeLaCasa ? "casa: acabo " : "acabo ") + p.Uri + " (" + p.Titulo + "): " + RocolaOsSpotifyPeticion.Motivos[p.FinMotivo] + ", sono " + seg + " s" + extra);
            }
        }
        // (rapido-spotify) EL PLAY ADELANTADO de la siguiente de la cola de XP, si es de Spotify, con Soloist dentro y si no hay ya una: lo mismo que
        // hace Peticiones con una nueva (la bocina activa, shuffle y repeat apagados, donde va el anillo, si Soloist tocaba otra cosa), pero sin
        // fuente aun. «acabada»: la de Spotify que acaba de acabar (null: viene de una de XP). true = se mando (y no hace falta la pausa).
        private static bool Adelanta(RocolaOsSpotifyPeticion acabada)
        {
            Siguiente sg = Volatile.Read(ref siguiente);
            if (RocolaOsPausaFiesta.Quiere) return false;   // (en pausa no se pide nada a Soloist)
            RocolaOsSpotifyEstado st = Estado;
            if (sg == null || (acabada != null && sg.Uri == acabada.Uri) || !st.Ws || !st.Sesion || Volatile.Read(ref adelantada) != null || parar || CerrandoLaRocola) return false;
            if (AdelantoApagado) return false;
            // (22-11-2026, el registro del A4: el play adelantado de la misma en bucle, cada segundo) una que ya fallo dos veces adelantada no
            // se vuelve a adelantar: espera al play de siempre, cuando XP la abra
            if (sg.Uri == adelantoFalloUri && adelantoFallos >= AdelantoFallosMax) return false;
            foreach (RocolaOsSpotifyPeticion v in vivas) if (v.Uri == sg.Uri && Volatile.Read(ref v.Fase) != RocolaOsSpotifyPeticion.Acabada) return false;   // (ya la abrio XP)
            long ahora = Environment.TickCount64;
            RocolaOsSpotifyPeticion q = new RocolaOsSpotifyPeticion(sg.Uri, sg.Titulo, sg.DuracionMs) { Adelantada = true };
            if (!st.Activa) { ultimaActivacionMs = 0; Activa(ahora, "para tocar (adelantado)"); }
            ArreglaOpciones(ahora, true);
            Interlocked.Exchange(ref q.EscritoAlPedir, Anillo.Escrito);
            q.ItemAlPedir = st.ItemUri ?? "";
            q.Contaminada = st.ItemUri != q.Uri && (st.Status == "playing" || st.Status == "buffering");
            pausaNuestra = false;
            if (!MandaPlay(q.Uri)) return false;
            Volatile.Write(ref q.MandadaMs, ahora);
            Volatile.Write(ref q.Fase, RocolaOsSpotifyPeticion.Mandada);
            vivas.Add(q);
            Volatile.Write(ref adelantada, q);
            Interlocked.Increment(ref Adelantadas);
            Apunta("play adelantado " + q.Uri + " (" + q.Titulo + "): la siguiente de la cola, al acabar " + (acabada != null ? acabada.Uri : "la de XP que suena") + (adelantoCortos > 0 ? " (lleva " + adelantoCortos.ToString(CultureInfo.InvariantCulture) + " de " + AdelantoCortosMax.ToString(CultureInfo.InvariantCulture) + " fallos seguidos)" : ""));
            return true;
        }

        // LO QUE LA ROCOLA NO PIDIO NO SUENA (R3): desde un celular, autoplay, radio o la cola de Spotify: pausa al momento, sin cobrar
        private static void NoPedido(long ahora)
        {
            RocolaOsSpotifyEstado st = Estado;
            if (!st.Ws || !st.Sesion || !(st.Status == "playing" || st.Status == "buffering")) return;
            if (string.IsNullOrEmpty(st.ItemUri))
            {   // (22-11-2026) la cancion vacia es pasajera: no es «no pedido» ni se pausa. (23-11-2026, revision) salvo que dure mas de VaciaMs
                // sonando SIN ninguna pedida viva: entonces es algo que nadie pidio (un anuncio, un episodio) y se pausa
                if (st.ItemVacioDesdeMs == 0 || ahora - st.ItemVacioDesdeMs < VaciaMs) return;
                foreach (RocolaOsSpotifyPeticion v in vivas)
                    if (Volatile.Read(ref v.Motivo) == 0 && Volatile.Read(ref v.Fase) != RocolaOsSpotifyPeticion.Acabada) return;
            }
            bool permitido = false;
            RocolaOsSpotifyPeticion esperando = null;
            foreach (RocolaOsSpotifyPeticion p in vivas)
            {
                int f = Volatile.Read(ref p.Fase);
                if (Volatile.Read(ref p.Motivo) != 0 || f == RocolaOsSpotifyPeticion.Acabada) continue;
                if (f == RocolaOsSpotifyPeticion.Nueva && RocolaOsPausaFiesta.Quiere && EsLaSuya(p, st)) { PausaNuestra(); return; }   // (pedida justo antes de la pausa: es nuestra, solo se calla)
                if (f == RocolaOsSpotifyPeticion.Nueva && !RocolaOsPausaFiesta.Quiere) permitido = true;   // (va a mandar play enseguida)
                // mandada: la suya, o lo que ya tocaba Soloist cuando se le mando play (aun no cambia: hasta 8 s). Antes valia CUALQUIER cosa
                // durante 8 s (revision: lo que pusiera un celular en ese rato sonaba como el principio de la pedida)
                else if (f == RocolaOsSpotifyPeticion.Mandada && (EsLaSuya(p, st) || (st.ItemUri == p.ItemAlPedir && ahora - Volatile.Read(ref p.MandadaMs) < 8000))) permitido = true;
                else if (f == RocolaOsSpotifyPeticion.Mandada && ReferenceEquals(p, Actual) && !p.DeLaCasa) esperando = p;   // (revision 51, S3) la de la casa no manda play: si la app salto a otra, NO se le devuelve la anterior
                else if (f == RocolaOsSpotifyPeticion.Suena && EsLaSuya(p, st)) permitido = true;
            }
            if (permitido) return;
            if (esperando == null && CasaNoPedido(st, ahora)) return;   // (encargo TS) con «Musica desde la app de Spotify» encendida no se pausa: se ofrece a la rocola
            if (ahora - ultimaPausaNoPedidaMs < 1000) return;
            if (esperando == null && ahora - ultimaPausaNuestraMs < 2000) return;
            ultimaPausaNoPedidaMs = ahora;
            // (la 59, punto 9) recien acabada sola la ultima pedida: es el autoplay de Soloist; se calla igual, sin contarlo ni apuntarlo como «NO PEDIDO»
            bool autoplay = Volatile.Read(ref ultimoAcaboSolaMs) != 0 && ahora - Volatile.Read(ref ultimoAcaboSolaMs) < AutoplayGraciaMs;
            if (!autoplay) Interlocked.Increment(ref NoPedidas);
            if (esperando != null && !esperando.Reintentada && st.Ws)
            {   // la pedida espera su turno en Soloist y alguien puso otra cosa: en vez de pausar, se le pide otra vez la suya (una vez; lo de
                // en medio no se oye: la fuente no lee nada hasta que Soloist dice que toca la suya)
                esperando.Reintentada = true; esperando.Contaminada = true;
                Interlocked.Exchange(ref esperando.EscritoAlPedir, Anillo.Escrito);
                if (!autoplay) Apunta("NO PEDIDO: mientras se esperaba " + esperando.Uri + ", Soloist toco «" + LimpiaTexto(st.ItemUri, 80) + "» (" + LimpiaTexto(st.ItemNombre, 80) + ") sin que la rocola lo pidiera: no suena ni se cobra; play otra vez a la pedida");
                pausaNuestra = false;
                MandaPlay(esperando.Uri);
                return;
            }
            if (!autoplay) Apunta("NO PEDIDO: Soloist tocaba «" + LimpiaTexto(st.ItemUri, 80) + "» (" + LimpiaTexto(st.ItemNombre, 80) + ") sin que la rocola lo pidiera (un celular, autoplay o la cola de Spotify): pausa, no suena ni se cobra");
            pausaNuestra = true;
            Manda(Orden("pause"));
        }

        // ---------- el estado en /run (sin secretos; clave=valor) ----------
        private static readonly StringBuilder sbEstado = new StringBuilder(1024);
        private static void EscribeEstado()
        {
            try
            {
                RocolaOsSpotifyEstado st = Estado;
                RocolaOsSpotifyPeticion p = Actual;
                bool sonando = p != null && !p.Rematada && Volatile.Read(ref p.Fase) == RocolaOsSpotifyPeticion.Suena;
                StringBuilder sb = sbEstado; sb.Clear();   // (la 60) el mismo siempre, y se compara sin armar el texto: cada segundo sale igual
                sb.Append("ws=").Append(st.Ws ? 1 : 0).Append('\n');
                sb.Append("sesion=").Append(st.Sesion ? 1 : 0).Append('\n');
                sb.Append("activa=").Append(st.Activa ? 1 : 0).Append('\n');
                sb.Append("sonando=").Append(sonando ? p.Uri : "").Append('\n');
                sb.Append("casa=").Append(RocolaOsMusicaCasa.SuenaDeLaCasa ? 1 : 0).Append('\n');   // (encargo TS) suena una «puesta por la casa»
                sb.Append("en_cola=").Append(Volatile.Read(ref EnCola).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("esperando_credito=").Append(Interlocked.Read(ref SinCredito).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("cobradas=").Append(Interlocked.Read(ref Cobradas).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("devueltas=").Append(Interlocked.Read(ref Devueltas).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("no_pedidas=").Append(Interlocked.Read(ref NoPedidas).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("soloist=").Append(st.Status).Append('\n');
                FaseVigilante = LeeFaseVigilante();
                sb.Append("vigilante=").Append(FaseVigilante).Append('\n');
                sb.Append("anillo=").Append(Anillo != null && Anillo.Abierto ? 1 : 0).Append('\n');
                sb.Append(RocolaOsSpotifyDiario.EstadoHoy());   // (2-12-2026, el diario: lo de hoy, «dia_*=»; la memoria USB guarda este archivo tal cual)
                sb.Append("error=").Append((UltimoError ?? "").Replace('\n', ' ')).Append('\n');
                if (estadoEscrito != null && sb.Equals(estadoEscrito.AsSpan())) return;
                string t = sb.ToString();
                string ruta = RunSpotify("estado");
                Directory.CreateDirectory(Path.GetDirectoryName(ruta));
                File.WriteAllText(ruta + ".n", t);
                File.Move(ruta + ".n", ruta, true);
                estadoEscrito = t;
            }
            catch { }
        }
        // LA FASE DEL VIGILANTE (I3: fase= de /run/rocola-soloist/estado: sin_llave, sin_programa, bajando, arrancando, corriendo, caducado,
        // esperando o parado; «-» si no esta). En el hilo de Spotify, con el estado (como mucho cada segundo): un archivo chico en memoria.
        internal static volatile string FaseVigilante = "-";
        // (la 55, P2, BUSCA3) el archivo del vigilante solo se vuelve a leer si cambio su fecha (una sola llamada al sistema) o ya pasaron 5 s; lo leido se recuerda
        private static long faseLeidaMs = long.MinValue / 2; private static DateTime faseFecha = DateTime.MinValue; private static string faseLeida = "-";
        private static string LeeFaseVigilante()
        {
            try
            {
                string ruta = RocolaOs.Run("rocola-soloist/estado");
                DateTime fecha = File.GetLastWriteTimeUtc(ruta); long ahoraMs = Environment.TickCount64;
                if (fecha == faseFecha && ahoraMs - faseLeidaMs < 5000) return faseLeida;
                string r = LeeFaseVigilanteYa(ruta);
                faseFecha = fecha; faseLeidaMs = ahoraMs; faseLeida = r;
                return r;
            }
            catch { }
            return "-";
        }
        private static string LeeFaseVigilanteYa(string ruta)
        {
            try
            {
                foreach (string l in File.ReadLines(ruta))
                {
                    if (!l.StartsWith("fase=", StringComparison.Ordinal)) continue;
                    string v = l.Substring(5).Trim();
                    if (v.Length == 0 || v.Length > 20) return "-";
                    foreach (char c in v) if (!((c >= 'a' && c <= 'z') || c == '_')) return "-";
                    return v;
                }
            }
            catch { }
            return "-";
        }
        // los renglones de /run/rocola-vivo.txt (Vivo; en el hilo de la pantalla)
        internal static void Vivo(StringBuilder sb)
        {
            RocolaOsSpotifyEstado st = Estado;
            sb.Append("spotify=ws ").Append(st.Ws ? 1 : 0).Append(" sesion ").Append(st.Sesion ? 1 : 0).Append(" activa ").Append(st.Activa ? 1 : 0)
              .Append(" soloist ").Append(st.Status.Length > 0 ? st.Status : "-")
              .Append(" vigilante ").Append(FaseVigilante)
              .Append(" en_cola ").Append(Volatile.Read(ref EnCola).ToString(CultureInfo.InvariantCulture))
              .Append(" cobradas ").Append(Interlocked.Read(ref Cobradas).ToString(CultureInfo.InvariantCulture))
              .Append(" devueltas ").Append(Interlocked.Read(ref Devueltas).ToString(CultureInfo.InvariantCulture))
              .Append(" no_pedidas ").Append(Interlocked.Read(ref NoPedidas).ToString(CultureInfo.InvariantCulture)).Append('\n');
            long listo = ListoMs; if (listo >= 0) sb.Append("spotify_listo_ms=").Append(listo.ToString(CultureInfo.InvariantCulture)).Append('\n');   // (la 55, SP, B19) del arranque del modo a la sesion
        }

        // ================================================================== EL VIGILANTE (I4)
        private static volatile Process vigilante;
        [DllImport("libc", SetLastError = true)] private static extern int kill(int pid, int senal);
        private static void Vigila()
        {
            int[] esperas = { 2000, 10000, 30000, 120000 };
            int caidas = 0;
            while (!parar)
            {
                string bin = Vigilante;
                long desde = Environment.TickCount64;
                Process pr = null;
                try
                {
                    ProcessStartInfo si = new ProcessStartInfo(bin) { UseShellExecute = false };
                    si.ArgumentList.Add("corre");
                    si.Environment["SPOTIFY_NOMBRE"] = NombreBocina;
                    si.Environment["ROCOLA_SPOTIFY_ANILLO"] = RocolaOsSpotifyAnillo.Ruta;
                    pr = Process.Start(si);
                    vigilante = pr;
                    // (revision) si la rocola empezo a cerrarse mientras se abria, ParaVigilante pudo no verlo aun: SIGTERM aqui (dos SIGTERM no le
                    // hacen nada: rocola-soloist solo apunta que tiene que parar). Asi no queda un vigilante sin que nadie se lo pida.
                    if (parar) { try { kill(pr.Id, 15); } catch { } }
                    Apunta("vigilante abierto: " + bin + " corre (pid " + pr.Id.ToString(CultureInfo.InvariantCulture) + ")");
                    MarcaListo(ref vigilanteAbiertoMs, "vigilante");   // (la 55, SP, B19)
                }
                catch (Exception ex)
                {
                    UltimoError = "no se pudo abrir el vigilante " + bin + ": " + ex.GetType().Name;
                    Apunta(UltimoError);
                }
                if (pr != null)
                {
                    // (la 55, DW) cada 2 s y no cada 300 ms (3 despertares por segundo de este hilo para siempre): quien pone «parar» (Para -> ParaVigilante) le manda SIGTERM al
                    // vigilante y su salida corta la espera al momento; y si parar se puso con el vigilante recien abierto, ya se le mando SIGTERM arriba
                    while (!parar && !pr.WaitForExit(2000)) { }
                    if (parar) break;
                    int codigo = -1; try { codigo = pr.ExitCode; } catch { }
                    try { pr.Dispose(); } catch { }
                    vigilante = null;
                    Apunta("el vigilante salio con " + codigo.ToString(CultureInfo.InvariantCulture) + " (estuvo " + ((Environment.TickCount64 - desde) / 1000).ToString(CultureInfo.InvariantCulture) + " s)");
                }
                if (Environment.TickCount64 - desde > 600000) caidas = 0;   // (10 min en pie: vuelve a la espera corta)
                int espera = esperas[Math.Min(caidas, esperas.Length - 1)];
                caidas++;
                long hasta = Environment.TickCount64 + espera;
                while (!parar && Environment.TickCount64 < hasta) Thread.Sleep(200);
            }
        }
        // SIGTERM al vigilante (pasa SIGTERM a Soloist y espera hasta 8 s); si no sale en «esperaMs», sigue un hilo que lo mata a los 10 s
        private static void ParaVigilante(int esperaMs)
        {
            Process pr = vigilante;
            if (pr == null) return;
            int pid = -1;
            try { if (pr.HasExited) return; pid = pr.Id; } catch { return; }
            kill(pid, 15);
            bool salio = false;
            try { salio = pr.WaitForExit(esperaMs); } catch { }
            if (salio) { Apunta("el vigilante salio con SIGTERM"); return; }
            Apunta("el vigilante no salio en " + esperaMs.ToString(CultureInfo.InvariantCulture) + " ms: SIGKILL a los 10 s (si la rocola sigue viva)");
            Thread t = new Thread(delegate () { try { if (!pr.WaitForExit(10000 - esperaMs)) kill(pid, 9); } catch { } }) { IsBackground = true, Name = "RocolaOs:spotify-mata" };
            t.Start();
        }
    }
}
