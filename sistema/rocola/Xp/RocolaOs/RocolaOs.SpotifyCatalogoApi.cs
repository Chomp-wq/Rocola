// EL CATALOGO DE SPOTIFY: EL CLIENTE DE LA API WEB (fase 11, grupo catalogo; FASE11_catalogo.md). No es de XP: es lo que Rocola OS le
// pregunta a la API web de Spotify (https://api.spotify.com/v1) con la app PROPIA del dueno (su panel de desarrolladores, modo desarrollo),
// para buscar y abrir discos EN LA ROCOLA. El sonido no pasa por aqui (lo toca Soloist, el cliente oficial; lo lleva el nucleo).
//
// LA LLAVE (I7): /rocola/datos/xp/rocola_spotify_api.txt (0600; lo copia de la memoria USB el vigilante), lineas «clave=valor»:
//   client_id=...        la app del dueno                     \  Client Credentials: buscar, abrir discos y los discos de un artista
//   client_secret=...    (SECRETO)                            /  (sin usuario: lo que la documentacion permite sin cuenta)
//   refresh_token=...    (opcional, SECRETO) la cuenta del dueno autorizada con PKCE desde su laptop: «tus favoritas», tus discos y tus
//                        listas. Spotify puede dar una nueva al renovar: se guarda encima, de un tiron (.t y cambio de nombre, 0600)
//   mercado=MX           (opcional) el pais de las canciones que se pueden tocar (sin usuario hay que decirlo); de fabrica MX
// NADA de esto se apunta, ni sale en el estado, ni en la bitacora, ni en la pantalla. Sin client_id o client_secret no se pregunta nada.
//
// LO QUE SE PREGUNTA (documentacion oficial del 14-11-2026, con los cambios del modo desarrollo de febrero de 2026: FASE11_catalogo.md):
//   POST {cuentas}/api/token                         la llave (client_credentials o refresh_token), renovada 60 s antes de vencer
//   GET  /search?q=..&type=track,album,artist&limit=10&market=MX           UNA por busqueda (el tope de hoy es 10 por tipo)
//   GET  /albums/{id}?market=MX                      un disco con sus canciones (hasta 50; si tiene mas, /albums/{id}/tracks?offset=50)
//   GET  /me/tracks?limit=50, /me/albums?limit=50, /me/playlists?limit=50     lo de la cuenta (solo con refresh_token; una vez por sesion)
//   GET  /playlists/{id}/items?limit=50&market=MX    una lista propia, al abrirla (ya no es /tracks; las de Spotify dan 404)
// LAS PAREDES DEL BUSCADOR (grupo paredes-buscador, FASE11_paredes-buscador.md), de 10 en 10 y solo la pagina que se mira:
//   GET  /artists/{id}/albums?include_groups=album,single&limit=10&offset=N&market=MX   la pared de un artista
//   GET  /search?q=..&type=album&limit=10&offset=N&market=MX              «Todos los discos de «lo escrito»» (offset hasta 990)
//   GET  /search?q=artist:"NOMBRE"&type=track&limit=10&offset=N&market=MX «Canciones de ARTISTA» (hasta 50: 5 peticiones, al entrar)
//   GET  /me/top/tracks?limit=40, /me/player/recently-played?limit=40   los atajos de SP9 (solo con refresh_token; una vez por sesion)
// LA CUOTA (por cuenta de desarrollador; con 429 hay bloqueos de horas): UNA peticion a la vez, en su hilo; lo que alguien espera (buscar,
// abrir) antes que lo de la cuenta; nada de recorridos de fondo; todo lo contestado se guarda en memoria toda la sesion; una busqueda se pide
// a los 300 ms de dejar de escribir (y solo la ultima); con 429 no se pregunta NADA hasta que pase su Retry-After («Spotify frena» en la
// bitacora y en el estado; el plazo se guarda en /run y vale tambien si rocola-xp se vuelve a abrir); con 401 se pide otra llave y se
// intenta una vez mas; con 5xx o sin red, una vez mas al segundo. Una llave que Spotify rechaza (client_id/client_secret malos, o la
// autorizacion de la cuenta vencida) no se vuelve a pedir hasta que cambie el archivo. Lo de la cuenta que no llego por la red (sin red al
// arrancar, 5xx o 429) se vuelve a intentar solo: a los 30 s, o al acabar el plazo del 429 (3 peticiones, una vez que llegue).
//
// PARA LAS PRUEBAS (solo ahi): ROCOLA_SPOTIFY_API (en lugar de https://api.spotify.com/v1) y ROCOLA_SPOTIFY_CUENTAS (en lugar de
// https://accounts.spotify.com): la API falsa de Pruebas/RocolaOs/catalogo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace Rocola
{
    // LO QUE CONTESTA SPOTIFY, ya leido (solo lo que la rocola usa)
    internal sealed class RocolaOsSpotifyCatalogoCancion
    {
        internal string Id, Uri, Titulo, Artista, Disco, DiscoId, DiscoUri, PortadaUrl;
        internal int DuracionMs, Numero;
        internal string[] ArtistaIds;      // (27-11-2026) los ids de sus artistas, para «Canciones de ARTISTA» filtrado (RocolaOs.SpotifyEdiciones.cs)
        // (2-12-2026, S2) el «explicit» que da Spotify en cada cancion: 1 explicita, 0 no, -1 NO SE SABE (la memoria en disco de antes no lo guardaba, o Spotify no lo dijo).
        // Con «Ocultar las canciones explicitas» encendido solo sale la que SE SABE que no lo es (RocolaOs.SpotifyExplicitas.cs)
        internal int Explicita = -1;
    }
    internal sealed class RocolaOsSpotifyCatalogoDisco
    {
        internal bool Recordado;   // (spotify-12) solo su id, sacado de lo que se guardo al buscarlo
        internal string Id, Uri, Nombre, Artista, PortadaUrl, Tipo;   // Tipo: «album», «playlist» o «favoritas»
        internal List<RocolaOsSpotifyCatalogoCancion> Canciones;       // null = aun sin abrir
        internal int NumCanciones;                                     // (27-11-2026) total_tracks (0 = no lo dijo): entre dos ediciones, la de mas canciones
        internal bool Incompleto;                                      // (2-12-2026, C6) un disco de mas de 50 canciones al que le falto su 2.a pagina: la pantalla lo vuelve a pedir al abrirlo
        internal string[] ArtistasSueltos;                             // (la 59, punto 8) sus artistas uno por uno, tal cual los da Spotify (solo en memoria; null si no se sabe)
        internal string[] ArtistasIds;                                 // (la 59, revision) y sus ids de Spotify
    }
    internal sealed class RocolaOsSpotifyCatalogoArtista
    {
        internal string Id, Uri, Nombre, PortadaUrl;
    }
    // UNA PAGINA DE UNA PARED DEL BUSCADOR (paredes-buscador): hasta 10 discos (o canciones) desde Offset, y cuantos dice Spotify que hay
    internal sealed class RocolaOsSpotifyCatalogoPagina
    {
        internal int Offset, Total;
        // (revision cuota-hilos-y-fallos, 2a pasada) cuantos trajo «items» de verdad, contando los null: menos de los pedidos = ahi se acaba
        // la lista, diga lo que diga «total» (el de search es una estimacion de Spotify y puede quedarse muy por encima)
        internal int Crudos;
        internal long Muere;   // (la 53, A4) una pagina sin nada con «total» > 0 (un hipo de Spotify) vale 10 min en memoria y no va al disco (TickCount64; 0 = vale lo de siempre)
        internal List<RocolaOsSpotifyCatalogoDisco> Discos = new List<RocolaOsSpotifyCatalogoDisco>();
        internal List<RocolaOsSpotifyCatalogoCancion> Canciones = new List<RocolaOsSpotifyCatalogoCancion>();
    }
    internal sealed class RocolaOsSpotifyCatalogoBusqueda
    {
        internal string Consulta;
        internal long Muere;   // (la 53, A4) una busqueda con las tres listas vacias vale 10 min en memoria y no va al disco (TickCount64; 0 = vale lo de siempre)
        internal long Tomada = Environment.TickCount64;   // (buscador nuevo, 1-12-2026) cuando se contesto o se leyo: lo de memoria vale 7 dias (BuscaYa)
        internal List<RocolaOsSpotifyCatalogoCancion> Canciones = new List<RocolaOsSpotifyCatalogoCancion>();
        internal List<RocolaOsSpotifyCatalogoDisco> Discos = new List<RocolaOsSpotifyCatalogoDisco>();
        internal List<RocolaOsSpotifyCatalogoArtista> Artistas = new List<RocolaOsSpotifyCatalogoArtista>();
    }

    internal static partial class RocolaOsSpotifyCatalogoApi   // (partial: la busqueda de la pareja de la sustitucion invisible va en RocolaOs.CalidadApi.cs)
    {
        internal const string Archivo = "rocola_spotify_api.txt";
        // (27-11-2026, «esperar mas al teclear») lo que se espera tras la ULTIMA letra antes de preguntar a Spotify: antes 300 ms; con 650 una
        // palabra tecleada a ritmo normal (150-250 ms entre letras) o con una pausa corta son UNA busqueda, no tres o cuatro. Lo que ya se sabe
        // (memoria o disco: RocolaOs.SpotifyCatalogoMemoria.cs) no espera nada.
        internal const int EsperaBusquedaMs = 650;
        // (buscador nuevo, 1-12-2026, B7) con la funcion buscador2: a Spotify se le pregunta a los 400 ms de la ULTIMA tecla (y con lo escrito ya corregido:
        // RocolaOs.BuscadorEspera.cs), no a los 220 + 650 ms de antes; y lo contestado vale 7 dias, en memoria y en el disco (RocolaOs.SpotifyCatalogoMemoria.cs)
        internal const int EsperaBuscadorNuevoMs = 400;
        private static long ultimaBusquedaTeclaMs = -1;
        internal static readonly long VidaBusquedaNuevaMs = 7L * 24 * 3600 * 1000;
        internal const int ReintentoCuentaMs = 30000;
        internal const long SinNadaVidaMs = 10 * 60 * 1000L;   // (la 53, A4) lo contestado sin nada vale 10 min
        internal const int PorPaginaPared = 10;      // lo que da Spotify por peticion (el tope de hoy en search y artists/{id}/albums)
        internal const int TopeTodos = 1000;         // search: offset de 0 a 1000 (documentacion de search del 14-11-2026)
        internal const int TopeCanciones = 50;       // «Canciones de ARTISTA»: hasta 50, en 5 peticiones
        internal const string ParedArtista = "pared_artista", ParedTodos = "pared_todos", ParedCanciones = "pared_canciones";
        internal const string AtajoTop = "atajo_top", AtajoRecientes = "atajo_recientes";

        // ---------- los pedidos ----------
        private sealed class Pedido
        {
            internal string Que;              // «busca», «disco», «lista», «cuenta», las paginas de las paredes y los atajos
            internal string Clave;            // la consulta o el id
            internal bool Alguien;            // lo espera alguien (va antes que lo de la cuenta)
            internal int Nivel = 1;           // (spotify-7) 0 lo que alguien acaba de abrir o buscar; 1 lo del cursor (la ficha); 2 lo que solo se previene (ver Elige)
            internal long NoAntesDe;          // (las busquedas: a los 300 ms de la ultima tecla)
            internal string Alterna;          // (buscador nuevo) lo escrito tal cual, cuando se pregunta por lo corregido: si ESO ya estaba guardado, se usa (no se vuelve a preguntar)
            internal Func<long> UltimaTecla;  // (buscador nuevo) cuando fue la ultima tecla (TickCount64): la pregunta no sale hasta 400 ms despues de ella, aunque hubiera otra tecla despues
                                              // de que se pidio (lo escrito aun no se «poso»: eso pasa 220 ms despues de la tecla); null = la espera de siempre
            internal bool Perezosa;           // (27-11-2026, revision) una busqueda cuyo NoAntesDe aun no se decide: si su respuesta esta en el disco de la
                                              // rocola no espera; eso lo mira el HILO DEL CATALOGO (CorreUna), nunca el de la pantalla (que llama a Busca en cada tecla)
            internal Action<object, string> Listo;   // (resultado o null, error o null), en ESTE hilo: quien lo pide lo encarga a la pantalla
            internal int Reintentos;          // (23-11-2026) lo de la cuenta: cuantas veces se volvio a intentar solo (la espera crece)
            internal Func<bool> Sigue;        // (revision cuota-hilos-y-fallos; las paginas de las paredes) null = siempre; si no, se pregunta en
                                              // este hilo al tocarle: false = ya nadie mira esa pagina, y se deja sin preguntar a la red
            internal int EsperaTecla;         // (2-12-2026, C12) lo que se espera tras la ULTIMA tecla (0 = EsperaBuscadorNuevoMs): quien teclea despacio, mas
            internal long CreadoMs;           // (2-12-2026, C12) cuando se pidio (TickCount64): para contar las preguntas que la espera larga se ahorro
            internal int Fusiones;            // (2-12-2026, C14) cuantos pedidos iguales se juntaron en este (tope RocolaOsSpotifyCatalogoApi.TopeFusiones)
        }
        private static readonly object cerrojo = new object();
        private static readonly List<Pedido> cola = new List<Pedido>();
        private static Pedido busquedaPendiente;   // solo la ultima busqueda
        private static Thread hilo;
        private static readonly AutoResetEvent hayAlgo = new AutoResetEvent(false);

        // lo contestado, toda la sesion (solo en memoria)
        private static readonly Dictionary<string, RocolaOsSpotifyCatalogoBusqueda> busquedas = new Dictionary<string, RocolaOsSpotifyCatalogoBusqueda>(StringComparer.Ordinal);
        private static readonly Dictionary<string, RocolaOsSpotifyCatalogoDisco> discos = new Dictionary<string, RocolaOsSpotifyCatalogoDisco>(StringComparer.Ordinal);
        private static readonly Dictionary<string, RocolaOsSpotifyCatalogoPagina> paginas = new Dictionary<string, RocolaOsSpotifyCatalogoPagina>(StringComparer.Ordinal);
        private static readonly Dictionary<string, List<RocolaOsSpotifyCatalogoCancion>> atajos = new Dictionary<string, List<RocolaOsSpotifyCatalogoCancion>>(StringComparer.Ordinal);
        // (revision de mejoras del 24-11-2026, A5) TOPE EN MEMORIA a lo contestado: una fiesta larga con mucha busqueda no crece sin fin. Al pasar
        // el tope se borra lo mas viejo (por orden de entrada). Lo de la cuenta (tus listas y discos, pocos) no se borra. Nada va al disco.
        internal const int TopeBusquedas = 300, TopeDiscos = 500, TopePaginas = 500;
        private static readonly Queue<string> ordenBusquedas = new Queue<string>(), ordenDiscos = new Queue<string>(), ordenPaginas = new Queue<string>();
        // (A5) la clave de la memoria de busquedas va sin acentos ni signos (MotorBusqueda.Normaliza): «Beyoncé» y «beyonce» son la misma; a Spotify
        // se le sigue mandando lo escrito (la clave de RocolaOsSpotifyCatalogoClave). Si no queda nada (solo signos), lo escrito tal cual.
        internal static string ClaveCache(string q) { string n = MotorBusqueda.Normaliza(q); return n.Length > 0 ? n : (q ?? ""); }
        private static readonly HashSet<string> discosFijos = new HashSet<string>(StringComparer.Ordinal);
        // (con cerrojo) mete o cambia una entrada; si es nueva y ya no cabe, se borra la mas vieja que no sea fija
        private static void Pon<T>(Dictionary<string, T> d, Queue<string> orden, string clave, T v, int tope, bool fijo)
        {
            if (fijo && ReferenceEquals(d, discos)) discosFijos.Add(clave);
            if (!d.ContainsKey(clave) && !fijo) orden.Enqueue(clave);   // (una fija nueva no entra en la cola de lo que se borra)
            d[clave] = v;
            int vueltas = orden.Count;
            while (d.Count > tope && vueltas-- > 0 && orden.Count > 0)
            {
                string k = orden.Dequeue();
                if (ReferenceEquals(d, discos) && discosFijos.Contains(k)) continue;
                d.Remove(k);
            }
        }

        // ---------- lo que se sabe (para el estado y las pruebas: sin secretos) ----------
        private static long peticiones, peticionesBusqueda, peticionesDisco, peticionesArtista, peticionesCuenta, peticionesLlave, frenadas, fallos, peticionesPared, peticionesAtajos, dejadas;
        private static int ultimoCodigo;
        private static long frenaHastaMs;          // (Environment.TickCount64) con 429: nada hasta entonces
        private static string frenaRazon = "";
        private static string api = "sin_llave";   // sin_llave, bien, frena, falla
        internal static long Peticiones { get { return Interlocked.Read(ref peticiones); } }
        internal static bool Frena { get { return Environment.TickCount64 < Volatile.Read(ref frenaHastaMs); } }
        internal static long FrenaRestanteMs { get { return Math.Max(0L, Volatile.Read(ref frenaHastaMs) - Environment.TickCount64); } }   // (la prueba del tope de 24 h)
        // (revision de mejoras del 24-11-2026, A3) SIN RED RECORDADO: tras una excepcion de red o un tiempo agotado (no un 4xx ni un 5xx: esos
        // contestaron) no se vuelve a preguntar en 15 s, 30, 60... hasta 5 min (0 al primer exito). Mientras dura, Pide contesta «sin red» al
        // instante; pasado el plazo deja pasar UNA peticion de prueba (la que lo reclama cierra otra vez el plazo hasta que acabe) y, si sale
        // bien, todo vuelve. Antes un enlace que no contestaba dejaba el hilo de la API ocupado hasta unos 31 s por busqueda (8 s de conexion y
        // 15 s de tiempo total, y un reintento tras dormir 1 s).
        internal const int SinRedMinMs = 15000, SinRedMaxMs = 300000, TopeEsperaMs = 6000;
        internal const string ErrorSinRedEspera = "sin red (se vuelve a probar en unos segundos)";   // (lo que contesta Pide mientras dura el plazo: no se apunta otra vez)
        private static long sinRedHasta, sinRedPaso;
        internal static bool SinRed { get { long h = Volatile.Read(ref sinRedHasta); return h != 0 && Environment.TickCount64 < h; } }
        internal static void SinRedPrueba(long ms) { Volatile.Write(ref sinRedHasta, ms > 0 ? Environment.TickCount64 + ms : 0); }   // (--prueba-infinito)
        private static bool SinRedBloquea()
        {
            long h = Volatile.Read(ref sinRedHasta);
            if (h == 0) return false;
            long ahora = Environment.TickCount64;
            if (ahora < h) return true;
            // (pasado el plazo) una sola prueba por intervalo: quien cambia el plazo es ella; las demas ya lo ven corriendo
            return Interlocked.CompareExchange(ref sinRedHasta, ahora + Math.Max(Volatile.Read(ref sinRedPaso), SinRedMinMs), h) != h;
        }
        private static string frenoEstado = "sin_red";   // lo que dice el estado mientras dura el plazo: «sin_red», o «falla» (2-12-2026, C4: 5xx seguidos o un 403)
        private static void MarcaSinRed(string estado = "sin_red", string texto = null)
        {
            long paso = Volatile.Read(ref sinRedPaso);
            paso = paso <= 0 ? SinRedMinMs : Math.Min(SinRedMaxMs, paso * 2);
            Volatile.Write(ref sinRedPaso, paso);
            Volatile.Write(ref sinRedHasta, Environment.TickCount64 + paso);
            frenoEstado = estado;
            api = estado;
            if (estado == "sin_red") RocolaOsRedVigila.Sospecha("la API de Spotify no contesta");
            ApuntaCallado(texto ?? "sin red: Spotify no contesta; no se le pregunta nada y se vuelve a probar con espera creciente (15 s a 5 min)");   // (el mismo renglon, a lo mas uno cada 10 min)
        }
        // (la 53, E3) UNA respuesta lenta (nuestro tope de 6 s para lo que alguien espera; el A4 con pausas de memoria de 0,5-1,5 s) no es «sin red»: a la
        // primera solo se dice que no llego a tiempo y se sirve lo de la memoria; a la 2.a seguida, el freno de siempre (15 s a 5 min). Cualquier otro fallo, como antes.
        private static int lentosSeguidos;
        private static bool MarcaSinRedSiToca(Exception ex, bool conTope)
        {
            if (conTope && (ex is OperationCanceledException) && Interlocked.Increment(ref lentosSeguidos) < 2) return false;
            MarcaSinRed();
            return true;
        }
        private static void SinRedOk()
        {
            RocolaOsRedVigila.Bien("la API de Spotify contesto");
            Volatile.Write(ref lentosSeguidos, 0);
            Volatile.Write(ref cincoSeguidos, 0);
            if (Volatile.Read(ref sinRedHasta) == 0) return;
            Volatile.Write(ref sinRedPaso, 0); Volatile.Write(ref sinRedHasta, 0);
        }
        // (2-12-2026, C4) 5xx SEGUIDOS: la 1.a vez, como siempre (se vuelve a preguntar al segundo, si alguien espera); a la 2.a seguida, el mismo freno corto con espera creciente
        // que «sin red» (15 s a 5 min, UNA sonda por plazo): antes cada letra tecleada mandaba otras dos peticiones a un Spotify caido. Lo mismo un 403 de lo publico (search,
        // albums, artists) con la llave de la app, que no se arregla solo (la app bloqueada, sin Premium): una pregunta por busqueda, para siempre. Un 200 lo levanta todo.
        private static int cincoSeguidos;
        // la llave de la app que Spotify no acepta (client_id o client_secret malos): con ella no hay nada que esperar (RocolaOs.BuscadorEspera.cs no ensena las casillas)
        internal static bool Rechazada { get { Config c = config; return c != null && ReferenceEquals(rechazadaApp, c) && Environment.TickCount64 - rechazadaAppMs < RechazadaVidaMs; } }
        // (A9) cuando pasaron las peticiones a /v1 (ultimos 60 min), el ultimo 429 y el ultimo exito (hora de reloj en milisegundos Unix; 0 = nunca)
        private static readonly Queue<long> recientes = new Queue<long>();
        private static long ultimo429Unix, ultimoExitoUnix;
        private static void ApuntaPeticion()
        {
            long ahora = Environment.TickCount64;
            lock (recientes)
            {
                recientes.Enqueue(ahora);
                while (recientes.Count > 0 && ahora - recientes.Peek() > 3600000L) recientes.Dequeue();
            }
        }
        private static int PeticionesUltimaHora()
        {
            long ahora = Environment.TickCount64;
            lock (recientes)
            {
                while (recientes.Count > 0 && ahora - recientes.Peek() > 3600000L) recientes.Dequeue();
                return recientes.Count;
            }
        }
        private static string Hora(long unixMs) { return unixMs <= 0 ? "-" : DateTimeOffset.FromUnixTimeMilliseconds(unixMs).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture); }
        internal static bool HayLlave { get { Config c = LeeConfig(); return c != null && c.Listo; } }
        internal static bool HayCuenta { get { Config c = LeeConfig(); return c != null && c.Listo && !string.IsNullOrEmpty(c.Refresco); } }

        // ---------- pedir (desde cualquier hilo; Listo corre en el hilo del catalogo) ----------
        // BUSCAR: la contestada se da al momento (Listo en el hilo que llama); si no, se pide a los 300 ms (solo la ultima)
        internal static RocolaOsSpotifyCatalogoBusqueda BuscaYa(string consulta)
        {   // (buscador nuevo: BuscaYa(corregido) ?? BuscaYa(escrito), mira RocolaOs.BuscadorEspera.cs)
            lock (cerrojo)
            {
                RocolaOsSpotifyCatalogoBusqueda b;
                if (!busquedas.TryGetValue(ClaveCache(consulta), out b)) return null;
                if (b.Muere != 0 && Environment.TickCount64 > b.Muere) { busquedas.Remove(ClaveCache(consulta)); return null; }   // (la 53, A4)
                // (buscador nuevo) en memoria, como mucho 7 dias (una rocola prendida semanas no sirve lo de la primera noche); sin la funcion, como siempre
                if (RocolaOsBuscador2.Activa && Environment.TickCount64 - b.Tomada > VidaBusquedaNuevaMs) { busquedas.Remove(ClaveCache(consulta)); return null; }
                if (RocolaOsSpotifyExplicitas.Encendida && RocolaOsSpotifyExplicitas.HayDesconocidas(b.Canciones)) return null;   // (2-12-2026, S2) leida del disco sin su «explicit»: se vuelve a pedir
                return b;
            }
        }
        // esperaMs: lo que se espera antes de preguntar (menos de 0: la de siempre, EsperaBusquedaMs; con el buscador nuevo, lo que falte para los 400 ms de la ultima tecla)
        // (2-12-2026, C12) esperaTeclaMs: lo que se espera tras la ULTIMA tecla (el buscador nuevo; 0 = EsperaBuscadorNuevoMs). (C7) sigue: si el buscador ya no esta abierto
        // cuando le toca, la pregunta sale sin preguntar a la red (Dejada): una busqueda que nadie mira no gasta cuota
        internal static void Busca(string consulta, Action<object, string> listo, int esperaMs = -1, Func<long> ultimaTecla = null, string alterna = null, int esperaTeclaMs = 0, Func<bool> sigue = null)
        {
            // (27-11-2026, revision) Busca corre en el hilo de la pantalla, en cada tecla: nada de disco aqui. Se pone la espera entera y el hilo del
            // catalogo, al ir a tomarla, la quita si lo escrito ya esta guardado en el disco (CorreUna, DecideBusqueda)
            long ahora = Environment.TickCount64;
            Pedido p = new Pedido { Que = "busca", Clave = consulta, Alguien = true, NoAntesDe = ahora + (esperaMs >= 0 ? esperaMs : EsperaBusquedaMs), Perezosa = true, Listo = listo, UltimaTecla = ultimaTecla, Alterna = alterna, EsperaTecla = esperaTeclaMs, CreadoMs = ahora, Sigue = sigue };
            lock (cerrojo)
            {
                // (C12) la que se reemplaza sin haber salido, siendo de las de espera larga, y que con los 400 ms de siempre YA habria salido: una pregunta que se ahorro
                Pedido ant = busquedaPendiente;
                if (ant != null && ant.EsperaTecla > EsperaBuscadorNuevoMs && ahora - ant.CreadoMs >= EsperaBuscadorNuevoMs) ahorradasPorTeclaLenta++;
                busquedaPendiente = p;
            }
            Despierta();
        }
        internal static void OlvidaBusqueda() { lock (cerrojo) { busquedaPendiente = null; } }
        // (2-12-2026, C12) LA ESPERA SEGUN COMO SE TECLEA: en la rocola las letras se eligen con las flechas (casi 1 s cada una, Form1.Biblioteca.cs, PosarMs) y con 400 ms tras
        // cada tecla salia UNA pregunta POR LETRA desde la tercera (ocho letras, seis peticiones): lo contrario de lo que pidio el dueno («nada de preguntar a Spotify en cada
        // tecla»). Si las dos ultimas teclas distan mas de 500 ms es alguien que teclea despacio: se espera 1 200 ms desde la ultima antes de preguntar (lo local sigue saliendo al
        // instante); si teclea deprisa, o no hay otra tecla antes, los 400 ms de siempre. Con teclear a un ritmo y parar, la pregunta sale 1,2 s despues de la ultima letra.
        internal const int EsperaTeclaLentaMs = 1200, TeclaLentaUmbralMs = 500;
        internal static int EsperaTrasTeclaMs(long msEntreLasUltimasTeclas) { return msEntreLasUltimasTeclas > TeclaLentaUmbralMs ? EsperaTeclaLentaMs : EsperaBuscadorNuevoMs; }
        private static long ahorradasPorTeclaLenta;
        // (letras, revision) UNA BUSQUEDA APARTE (la de Genius: «titulo artista»): va en la cola como un pedido propio, NO en busquedaPendiente,
        // asi ni la reemplaza lo que se escribe despues ni ella reemplaza lo escrito; siempre se contesta (Listo con la busqueda o con el error)
        // (la 59) `sigue`: la del telefono la pone para que la que ya nadie quiere se deje sin preguntar a la red (Dejada); null = siempre. `nivel`: que tan urgente
        internal static void BuscaAparte(string consulta, Action<object, string> listo, int nivel = NivelFondo, Func<bool> sigue = null) { Encola(new Pedido { Que = "busca", Clave = consulta, Alguien = true, Listo = listo, Nivel = nivel, Sigue = sigue }); }
        internal static RocolaOsSpotifyCatalogoDisco DiscoYa(string id)
        {
            lock (cerrojo)
            {
                RocolaOsSpotifyCatalogoDisco d;
                if (!discos.TryGetValue(id, out d) || d.Canciones == null) return null;
                if (RocolaOsSpotifyExplicitas.Encendida && RocolaOsSpotifyExplicitas.HayDesconocidas(d.Canciones)) return null;   // (2-12-2026, S2) como BuscaYa
                return d;
            }
        }
        // (la 53, A2) sigue: lo de la ficha y el adelanto (lo que solo se PREVIENE) lo lleva: si cuando le toque al hilo el cursor ya se fue, no sale a la red y contesta Dejada
        internal static void AbreDisco(string id, Action<object, string> listo, Func<bool> sigue = null, int nivel = NivelFicha) { Encola(new Pedido { Que = "disco", Clave = id, Alguien = true, Listo = listo, Sigue = sigue, Nivel = nivel }); }
        internal static void AbreLista(string id, Action<object, string> listo, Func<bool> sigue = null, int nivel = NivelFicha) { Encola(new Pedido { Que = "lista", Clave = id, Alguien = true, Listo = listo, Sigue = sigue, Nivel = nivel }); }
        // (pared-generos) UN DISCO DEL CATALOGO SIN ID DE SPOTIFY: 1 busqueda por su nombre y su artista (type=album); contesta el disco (sin sus
        // canciones: luego AbreDisco) o NoEsta si Spotify no da ninguno que se llame asi
        internal const string CatalogoBusca = "catalogo_busca", NoEsta = "Spotify no lo tiene";
        internal static void BuscaDiscoDelCatalogo(string artista, string nombre, Action<object, string> listo, string idArtista = null) { Encola(new Pedido { Que = CatalogoBusca, Clave = (artista ?? "") + "\n" + (nombre ?? "") + "\n" + (idArtista ?? ""), Alguien = true, Listo = listo, Nivel = NivelAbre }); }
        internal static string ClaveDiscoId(string artista, string nombre) { return MotorBusqueda.Normaliza(artista ?? "") + "\n" + MotorBusqueda.Normaliza(nombre ?? ""); }
        // UNA PAGINA DE UNA PARED (que: ParedArtista, ParedTodos o ParedCanciones; de: el id del artista, lo escrito o el nombre del artista;
        // desde: el offset, de 10 en 10). Lo que alguien mira: va antes que lo de la cuenta. La contestada, de memoria toda la sesion.
        internal static string ClavePagina(string de, int desde) { return desde.ToString(CultureInfo.InvariantCulture) + "\n" + (de ?? ""); }
        internal static RocolaOsSpotifyCatalogoPagina PaginaYa(string que, string de, int desde)
        {
            lock (cerrojo)
            {
                RocolaOsSpotifyCatalogoPagina p;
                if (!paginas.TryGetValue(que + "\n" + ClavePagina(de, desde), out p)) return null;
                if (p.Muere != 0 && Environment.TickCount64 > p.Muere) { paginas.Remove(que + "\n" + ClavePagina(de, desde)); return null; }   // (la 53, A4)
                if (RocolaOsSpotifyExplicitas.Encendida && RocolaOsSpotifyExplicitas.HayDesconocidas(p.Canciones)) return null;   // (2-12-2026, S2) como BuscaYa
                return p;
            }
        }
        // (revision cuota-hilos-y-fallos) sigue: si aun hace falta cuando le toque (lo lee ESTE hilo: solo campos volatiles); si no, se deja
        // sin preguntar y se contesta Dejada. Al hojear deprisa (mantener ARRIBA), cada pagina que pasa pediria lo suyo y la cola lo pediria
        // TODO despues, pagina por pagina, aunque ya nadie lo mire: con esto, solo la que se mira.
        internal const string Dejada = "ya no se mira";
        internal static void PidePagina(string que, string de, int desde, Action<object, string> listo, Func<bool> sigue = null, int nivel = NivelFicha) { Encola(new Pedido { Que = que, Clave = ClavePagina(de, desde), Alguien = true, Listo = listo, Sigue = sigue, Nivel = nivel }); }
        // LOS ATAJOS DE SP9 (AtajoTop, AtajoRecientes): solo con la cuenta, una vez por sesion, detras de lo que alguien espera
        internal static List<RocolaOsSpotifyCatalogoCancion> AtajoYa(string que)
        {
            lock (cerrojo) { List<RocolaOsSpotifyCatalogoCancion> l; return atajos.TryGetValue(que, out l) ? l : null; }
        }
        internal static void PideAtajo(string que, Action<object, string> listo) { Encola(new Pedido { Que = que, Clave = "", Alguien = false, Listo = listo }); }
        // LO DE LA CUENTA (solo con refresh_token): una vez por sesion, detras de lo que alguien espera
        internal static void PideCuenta(Action<object, string> listo) { Encola(new Pedido { Que = "cuenta", Clave = "", Alguien = false, Listo = listo }); }

        // (rapido-spotify) CALENTAR, AL ABRIRSE EL BUSCADOR (el latido de la pantalla lo ve; como mucho cada 20 s): lo que la primera busqueda
        // tendria que esperar se hace mientras se escribe (escribir 3 letras y los 300 ms de espera dan mas de un segundo).
        //   - la llave de la app, si falta o vence en menos de 5 min (antes: la primera busqueda la pedia y esperaba, y otra vez cada hora);
        //   - la conexion con el servidor de la API y con el de las portadas: una peticion HEAD a su raiz, SIN la llave (no es de la app: no
        //     cuenta en su cuota, y no se le pregunta nada), para que la busqueda y sus portadas no esperen a abrirla (DNS, TCP y TLS: dos o tres
        //     viajes). La conexion queda en el grupo de HttpClient (se cierra sola al minuto sin usarse, como siempre).
        // Nada con 429 (Frena), sin la llave o con una llave rechazada.
        internal const string Calentar = "calienta";
        internal const long MargenCalentarMs = 300000;
        private static long ultimoCalentar = long.MinValue / 2;
        private static volatile string hostPortadas;   // (el de la ultima portada de Spotify que se bajo; sin ninguna, el de Spotify)
        internal static long Calentadas;
        internal static void PortadaDe(string url) { try { Uri u = new Uri(url); hostPortadas = u.Scheme + "://" + u.Authority + "/"; } catch { } }
        internal static void Calienta()
        {
            // (revision) desde el latido de la pantalla: aqui solo el plazo de 20 s y el pedido a la cola (sin disco ni red, sin hilos nuevos);
            // el plazo de un 429, la configuracion, la llave y las HEAD las hace el hilo de la API (AtiendeCalentar)
            long ahora = Environment.TickCount64;
            if (ahora - Interlocked.Read(ref ultimoCalentar) < 20000) return;
            Interlocked.Exchange(ref ultimoCalentar, ahora);
            Encola(new Pedido { Que = Calentar, Clave = "", Alguien = true });
        }
        // (en el hilo de la API) las HEAD, sin esperarlas (SendAsync: ni hilo nuevo ni la cola parada si la red tarda)
        private static void CalientaConexiones()
        {
            Interlocked.Increment(ref Calentadas);
            string api, img = hostPortadas;
            try { Uri u = new Uri(Base); api = u.Scheme + "://" + u.Authority + "/"; } catch { return; }
            if (img == null) img = api.StartsWith("http://127.0.0.1", StringComparison.Ordinal) ? api : "https://i.scdn.co/";
            foreach (string u in img == api ? new[] { api } : new[] { api, img })
                try
                {
                    CancellationTokenSource cts = new CancellationTokenSource(8000);
                    HttpRequestMessage m = u == api ? new HttpRequestMessage(HttpMethod.Head, u) : RocolaOsPortadaBytes.Pide(HttpMethod.Head, u);   // (la 53, L3) la de las portadas, con HTTP/2
                    Http.SendAsync(m, HttpCompletionOption.ResponseHeadersRead, cts.Token).ContinueWith(t =>
                    {
                        try { if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) t.Result.Dispose(); } catch { }
                        m.Dispose(); cts.Dispose();
                    }, System.Threading.Tasks.TaskContinuationOptions.ExecuteSynchronously);
                }
                catch { }   // (sin red: la busqueda dira lo suyo)
        }

        // (spotify-7) LO QUE ALGUIEN ACABA DE ABRIR, PRIMERO. Antes salia el mas viejo de «alguien espera»: un disco recien abierto hacia fila detras de fichas,
        // letras e infinito (0,35 s cada uno). Ahora sale el de nivel mas bajo y, dentro, el mas viejo; lo que lleva 5 s esperando sube un nivel (nada se
        // queda sin salir). Las mismas peticiones, en otro orden.
        internal const int NivelSubeMs = 5000, NivelAbre = 0, NivelFicha = 1, NivelFondo = 2;
        private static int Elige(List<Pedido> l, long ahora)
        {
            int mejor = -1; long nivelMejor = long.MaxValue;
            for (int i = 0; i < l.Count; i++)
            {
                Pedido x = l[i];
                if (!x.Alguien || x.NoAntesDe > ahora) continue;
                long n = Math.Max(0, x.Nivel - (ahora - x.CreadoMs) / NivelSubeMs);
                if (n < nivelMejor) { mejor = i; nivelMejor = n; }
            }
            return mejor;
        }
        // (la prueba) pedidos (nivel, hace cuantos ms se pidio), en el orden en que llegaron: en que orden salen
        internal static string PruebaOrden(int[][] pedidos)
        {
            const long ahora = 1000000;
            List<Pedido> l = new List<Pedido>();
            for (int i = 0; i < pedidos.Length; i++) l.Add(new Pedido { Clave = i.ToString(CultureInfo.InvariantCulture), Alguien = true, Nivel = pedidos[i][0], CreadoMs = ahora - pedidos[i][1] });
            StringBuilder sb = new StringBuilder();
            for (int i; (i = Elige(l, ahora)) >= 0; l.RemoveAt(i)) sb.Append(l[i].Clave);
            return sb.ToString();
        }
        private static void Encola(Pedido p)
        {
            if (p.CreadoMs == 0) p.CreadoMs = Environment.TickCount64;
            lock (cerrojo)
            {
                if (Junta(cola, p)) return;
                cola.Add(p);
            }
            Despierta();
        }
        // (con cerrojo) mete p en un pedido igual que ya espera (misma clase y clave) si ese aun tiene sitio; false = va aparte
        private static bool Junta(List<Pedido> cola, Pedido p)
        {
            foreach (Pedido q in cola) if (q.Que == p.Que && q.Clave == p.Clave && q.Fusiones < TopeFusiones)
            {
                // (2-12-2026, C14) tope a lo que se junta en un mismo pedido (cada union mete un delegado dentro de otro): pasado el tope, el pedido va aparte y,
                // cuando le toca, sale de la memoria sin preguntar a la red (lo ya contestado)
                q.Fusiones++;
                q.Nivel = Math.Min(q.Nivel, p.Nivel);   // (spotify-7: el que mas prisa tiene)
                Action<object, string> a = q.Listo, b = p.Listo; q.Listo = delegate (object r, string e)
                {   // (23-11-2026, revision) si el primero truena, el segundo igual recibe su respuesta (si no, su pantalla esperaba para siempre)
                    try { if (a != null) a(r, e); } catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "al contestar (1)", ex); }
                    if (b != null) b(r, e);
                };
                Func<bool> sa = q.Sigue, sb = p.Sigue; q.Sigue = sa == null || sb == null ? null : (() => sa() || sb());   // (lo quiere cualquiera de los dos)
                return true;
            }
            return false;
        }
        // (la prueba) n pedidos iguales llegan mientras el hilo esta ocupado: cuantos pedidos quedan en la cola y cuantas veces contesta cada quien al contestarlos todos
        internal static void PruebaJunta(int n, out int pedidos, out int respuestas)
        {
            List<Pedido> l = new List<Pedido>(); int resp = 0;
            for (int i = 0; i < n; i++) { Pedido p = new Pedido { Que = "prueba", Clave = "x", Listo = delegate (object r, string e) { resp++; } }; if (!Junta(l, p)) l.Add(p); }
            foreach (Pedido q in l) q.Listo(null, null);
            pedidos = l.Count; respuestas = resp;
        }
        internal const int TopeFusiones = 8;
        private static void Despierta()
        {
            lock (cerrojo)
            {
                if (hilo == null) hilo = RocolaOs.Hilo("spotify_catalogo", Corre);
            }
            hayAlgo.Set();
        }

        // ---------- el hilo: una peticion a la vez ----------
        private static void Corre()
        {
            try { Prepara(); } catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "al preparar", ex); }   // (antes de nada: el plazo de un 429 de antes de abrir)
            // (2-12-2026, C13) la limpieza de la memoria en disco (enumera hasta 6 000 archivos del disco de la musica) va en su hilo de fondo, 60 s despues de abrir:
            // antes corria en la primera vuelta de ESTE hilo y la primera busqueda de la sesion esperaba eso
            RocolaOs.Hilo("spotify_catalogo:limpia", delegate
            {
                Thread.Sleep(60000);
                while (true)
                {
                    try { RocolaOsSpotifyMemoria.Limpia(); } catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "limpiar la memoria", ex); }
                    Thread.Sleep(30 * 60 * 1000);   // (Limpia sola mira que hayan pasado 6 h)
                }
            });
            // (23-11-2026, revision) una excepcion fuera de lo que ya se atrapa ya no mata el hilo (la API quedaba muerta hasta reiniciar)
            while (true)
            {
                try { CorreUna(); }
                catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "vuelta del hilo", ex); Thread.Sleep(1000); }
            }
        }
        // (27-11-2026, revision) la busqueda pendiente que aun no se miro: si Spotify ya contesto eso y esta en el disco, no espera los 650 ms.
        // La consulta al disco (SHA1, ruta, FileInfo) va aqui, en el hilo del catalogo, y no en el de la pantalla
        private static void DecideBusqueda()
        {
            Pedido b;
            lock (cerrojo) { b = busquedaPendiente; }
            if (b == null || !b.Perezosa) return;
            bool sabida = false;
            try { sabida = RocolaOsSpotifyMemoria.TieneBusqueda(ClaveCache(b.Clave)) || (b.Alterna != null && RocolaOsSpotifyMemoria.TieneBusqueda(ClaveCache(b.Alterna))); } catch { }
            lock (cerrojo)
            {
                if (!b.Perezosa) return;
                b.Perezosa = false;
                if (sabida) b.NoAntesDe = 0;   // (un pedido ya reemplazado por otro: no importa, lo decide el suyo)
            }
        }
        // cuando le toca de verdad a una busqueda pendiente: su NoAntesDe y, con el buscador nuevo, 400 ms despues de la ULTIMA tecla (que puede ser posterior
        // al momento en que se pidio: la tecla de 250 ms despues aun no se «poso»); una ya sabida en el disco (NoAntesDe = 0) sale al momento
        private static long Efectiva(Pedido b)
        {
            long t = b.NoAntesDe;
            if (t > 0 && b.UltimaTecla != null) { try { t = Math.Max(t, b.UltimaTecla() + (b.EsperaTecla > 0 ? b.EsperaTecla : EsperaBuscadorNuevoMs)); } catch { } }
            return t;
        }
        private static void CorreUna()
        {
            {
                Pedido p = null; int espera = 5000;
                DecideBusqueda();
                lock (cerrojo)
                {
                    long ahora = Environment.TickCount64;
                    Pedido b = busquedaPendiente;
                    if (b != null && Efectiva(b) <= ahora) { p = b; busquedaPendiente = null; }
                    else
                    {
                        int i = Elige(cola, ahora);
                        if (i < 0 && b == null) i = cola.FindIndex(x => x.NoAntesDe <= ahora);   // lo de la cuenta, solo si nadie espera nada
                        if (i >= 0) { p = cola[i]; cola.RemoveAt(i); }
                        else
                        {
                            if (b != null) espera = (int)Math.Max(1, Efectiva(b) - ahora);
                            foreach (Pedido x in cola) if (x.NoAntesDe > ahora) espera = (int)Math.Max(1, Math.Min(espera, x.NoAntesDe - ahora));   // (lo que ya toca espera a la busqueda)
                        }
                    }
                }
                if (estadoPedido) { estadoPedido = false; EscribeEstado(); }
                if (p == null) { RenuevaLlaveSiToca(); hayAlgo.WaitOne(espera); return; }
                // (revision cuota-hilos-y-fallos) una pagina de pared que ya nadie mira: se deja (ninguna peticion) y se contesta Dejada
                bool sigue = true;
                try { sigue = p.Sigue == null || p.Sigue(); } catch { }
                if (!sigue)
                {
                    Interlocked.Increment(ref dejadas);
                    estadoPedido = true;
                    try { if (p.Listo != null) p.Listo(null, Dejada); }
                    catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "al dejar «" + p.Que + "»", ex); }
                    return;
                }
                object r = null; string error = null;
                try { r = Atiende(p, out error); }
                catch (Exception ex) { error = "fallo: " + ex.GetType().Name; RocolaOs.Falla("spotify_catalogo", "pedido «" + p.Que + "»", ex); }
                if (r == null && error == null) error = "sin respuesta";
                // LO DE LA CUENTA que no llego por la red (sin red al arrancar, 5xx, 429): otra vez a los 30 s o al acabar el plazo del 429,
                // sin contestar todavia (nadie lo espera mirando: la letra lo pone cuando llegue)
                if (r == null && p.Que == "cuenta" && error != null && Pasajero(error))
                {
                    long ahora = Environment.TickCount64, hasta = Volatile.Read(ref frenaHastaMs);
                    // (23-11-2026, revision) la espera crece (30 s, 1, 2, 4... hasta 30 min): con Spotify caido horas, no una peticion cada 30 s
                    long otraVez = Math.Min(30L * 60 * 1000, (long)ReintentoCuentaMs << Math.Min(6, p.Reintentos));
                    p.Reintentos++;
                    p.NoAntesDe = Math.Max(ahora + otraVez, hasta + 1000);
                    ApuntaCallado("lo de la cuenta no llego (" + error + "): se vuelve a intentar solo");
                    lock (cerrojo) cola.Add(p);
                    EscribeEstado();
                    return;
                }
                try { if (p.Listo != null) p.Listo(r, error); }
                catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "al contestar «" + p.Que + "»", ex); }
                EscribeEstado();
            }
        }

        // (la 53, A6) LA LLAVE DE LA APP SE RENUEVA CON EL HILO LIBRE, no a media busqueda: si hubo uso en los ultimos 30 min y a la llave le faltan menos de 2 min, se pide
        // otra aqui (una peticion a /api/token por hora; no cuenta en la cuota de /v1). Antes la 1.a busqueda que pasaba de su margen de 60 s la pedia dentro de sus 6 s de tope
        // y con otra conexion fria (otro servidor). Nada con 429, sin red o con la llave rechazada (Llave ya lo mira)
        private static long ultimoUsoMs = long.MinValue / 2;
        internal static long RenovadasSolas;
        private static void RenuevaLlaveSiToca()
        {
            try
            {
                long ahora = Environment.TickCount64;
                if (ahora - Volatile.Read(ref ultimoUsoMs) > 30 * 60 * 1000L || Volatile.Read(ref llaveApp) == null) return;
                if (ahora < Volatile.Read(ref venceApp) - 120000L || ahora >= Volatile.Read(ref venceApp) || Frena || SinRed) return;
                Config c = LeeConfig();
                if (c == null || !c.Listo) return;
                string error;
                if (Llave(c, false, 120000L, false, out error) != null) { Interlocked.Increment(ref RenovadasSolas); RocolaOs.Apunta("spotify_catalogo", "la llave de la app se renovo sola (le faltaban menos de 2 min; el hilo estaba libre)"); }
            }
            catch { }
        }
        private static object Atiende(Pedido p, out string error)
        {
            error = null;
            Config c = LeeConfig();
            if (c == null || !c.Listo) { error = "sin_llave"; api = "sin_llave"; return null; }
            string m = Uri.EscapeDataString(c.Mercado);
            if (p.Que == "busca")
            {
                RocolaOsSpotifyCatalogoBusqueda ya = BuscaYa(p.Clave);
                if (ya != null) return ya;
                // (27-11-2026) lo que Spotify contesto antes (aunque se apagara la rocola): del disco, sin peticion; y sin red o frenada, aun vencido
                RocolaOsSpotifyCatalogoBusqueda b = RocolaOsSpotifyMemoria.Busqueda(ClaveCache(p.Clave), p.Clave, false);
                if (b == null && p.Alterna != null) b = RocolaOsSpotifyMemoria.Busqueda(ClaveCache(p.Alterna), p.Alterna, false);   // (buscador nuevo) lo escrito tal cual, si ya se pregunto
                if (b == null)
                {
                    if (p.UltimaTecla != null) { try { Interlocked.Exchange(ref ultimaBusquedaTeclaMs, Environment.TickCount64 - p.UltimaTecla()); } catch { } }   // (buscador nuevo) a cuantos ms de la ultima tecla sale la pregunta (el estado lo dice)
                    JsonDocument d = Pide(c, false, "/search?q=" + Uri.EscapeDataString(p.Clave) + "&type=track,album,artist&limit=10&market=" + m, ref peticionesBusqueda, true, out error);
                    if (d == null)
                    {
                        b = Pasajero(error) ? RocolaOsSpotifyMemoria.Busqueda(ClaveCache(p.Clave), p.Clave, true) : null;
                        if (b == null) return null;
                        error = null;
                    }
                    else
                    {
                        using (d) b = LeeBusqueda(p.Clave, d.RootElement);
                        // (la 53, A4) con las tres listas vacias (un hipo de Spotify, el mercado, una consulta rara) NO se guarda 7 dias en el disco: en memoria vale 10 min
                        if (b.Canciones.Count == 0 && b.Discos.Count == 0 && b.Artistas.Count == 0)
                        {
                            b.Muere = Environment.TickCount64 + SinNadaVidaMs;
                            ApuntaCallado("Spotify contesto vacio a «" + p.Clave + "» (no se guarda mas de 10 min)");
                        }
                        else RocolaOsSpotifyMemoria.GuardaBusqueda(ClaveCache(p.Clave), b);
                    }
                }
                lock (cerrojo) { Pon(busquedas, ordenBusquedas, ClaveCache(p.Clave), b, TopeBusquedas, false); foreach (RocolaOsSpotifyCatalogoDisco x in b.Discos) if (!discos.ContainsKey(x.Id)) Pon(discos, ordenDiscos, x.Id, x, TopeDiscos, false); }
                RocolaOsSpotifyAprendeNombres.Llego(b);   // (buscador nuevo, B8) los nombres que contesto Spotify van al diccionario del buscador: sugerir y corregir sin internet
                return b;
            }
            if (p.Que == "disco")
            {
                RocolaOsSpotifyCatalogoDisco ya = DiscoYa(p.Clave);
                if (ya != null) return ya;
                // (27-11-2026) un disco ya contestado (en el disco de la rocola, 30 dias; aun vencido si no hay red): sin peticion
                RocolaOsSpotifyCatalogoDisco deDisco = RocolaOsSpotifyMemoria.Disco(p.Clave, false);
                if (deDisco == null)
                {
                    JsonDocument d0 = Pide(c, false, "/albums/" + Uri.EscapeDataString(p.Clave) + "?market=" + m, ref peticionesDisco, true, out error);
                    if (d0 == null) { deDisco = Pasajero(error) ? RocolaOsSpotifyMemoria.Disco(p.Clave, true) : null; if (deDisco == null) return null; error = null; }
                    else return AtiendeDiscoRespuesta(c, m, p, d0);
                }
                lock (cerrojo) { Pon(discos, ordenDiscos, deDisco.Id, deDisco, TopeDiscos, false); }
                return deDisco;
            }
            if (p.Que == "lista")
            {
                RocolaOsSpotifyCatalogoDisco ya = DiscoYa(p.Clave);
                if (ya != null) return ya;
                RocolaOsSpotifyCatalogoDisco lista;
                lock (cerrojo) { discos.TryGetValue(p.Clave, out lista); }
                if (lista == null) { error = "lista desconocida"; return null; }
                if (!c.TieneCuenta) { error = "sin cuenta"; return null; }
                JsonDocument d = Pide(c, true, "/playlists/" + Uri.EscapeDataString(p.Clave) + "/items?limit=50&market=" + m, ref peticionesDisco, true, out error);
                if (d == null) return null;
                List<RocolaOsSpotifyCatalogoCancion> l = new List<RocolaOsSpotifyCatalogoCancion>();
                using (d) LeeItems(d.RootElement, l);
                lock (cerrojo) { lista.Canciones = l; }
                return lista;
            }
            if (p.Que == CatalogoBusca)
            {
                int corte = p.Clave.IndexOf('\n');
                string art = p.Clave.Substring(0, corte), nom = p.Clave.Substring(corte + 1), idArt = "";
                int corteId = nom.LastIndexOf('\n'); if (corteId >= 0) { idArt = nom.Substring(corteId + 1); nom = nom.Substring(0, corteId); }   // (la 59, revision) el id del artista en Spotify, si el catalogo lo trae
                // (spotify-12) el que ya se busco otra vez (30 dias): su id sin preguntar (quien lo abre lo vuelve a buscar si ese id ya no esta)
                string deQuien = ClaveDiscoId(art, nom), sabido = RocolaOsSpotifyMemoria.DiscoId(deQuien);
                if (sabido != null) return new RocolaOsSpotifyCatalogoDisco { Id = sabido, Nombre = nom, Artista = art, Tipo = "album", Recordado = true };
                string q = "album:\"" + nom.Replace('"', ' ') + "\" artist:\"" + art.Replace('"', ' ') + "\"";
                JsonDocument d = Pide(c, false, "/search?q=" + Uri.EscapeDataString(q) + "&type=album&limit=5&market=" + m, ref peticionesBusqueda, true, out error);
                if (d == null) return null;
                RocolaOsSpotifyCatalogoBusqueda b;
                using (d) b = LeeBusqueda(q, d.RootElement);
                // el que se llama igual (sin acentos ni mayusculas); si no, el primero que lo contiene; si no, ninguno (otro disco no vale).
                // (la 59, punto 8) Y QUE SEA DE ESE ARTISTA: el filtro «artist:» de Spotify es flojo (el 18-12-2026 «Creed» trajo canciones de «Creedence»)
                // y con titulos comunes («Grandes Exitos», «Romance», «En Vivo») el primero que se llama asi podia ser de otro: el cliente pagaba por
                // canciones de otro artista. Si ninguno es suyo, «no esta» (como AtiendeArtistaId: por la clave del artista, sin acentos ni articulos)
                string clave = MotorBusqueda.Normaliza(nom);
                RocolaOsSpotifyCatalogoDisco mejor = null;
                int deOtro = 0;
                foreach (RocolaOsSpotifyCatalogoDisco x in b.Discos) if (MotorBusqueda.Normaliza(x.Nombre) == clave) { if (DiscoDeArtista(x, art, idArt)) { mejor = x; break; } deOtro++; }
                if (mejor == null && clave.Length > 0) foreach (RocolaOsSpotifyCatalogoDisco x in b.Discos) { string nx = MotorBusqueda.Normaliza(x.Nombre); if (nx != clave && nx.Contains(clave)) { if (DiscoDeArtista(x, art, idArt)) { mejor = x; break; } deOtro++; } }
                if (mejor == null)
                {
                    if (deOtro > 0) ApuntaCallado("un disco del catalogo sin id («" + art + " - " + nom + "»): Spotify da " + deOtro.ToString(CultureInfo.InvariantCulture) + " que se llaman asi pero de otro artista: no esta");
                    error = NoEsta; return null;
                }
                lock (cerrojo) { if (!discos.ContainsKey(mejor.Id)) Pon(discos, ordenDiscos, mejor.Id, mejor, TopeDiscos, false); }
                RocolaOsSpotifyMemoria.GuardaDiscoId(deQuien, mejor.Id);
                return mejor;
            }
            if (p.Que == ParedArtista || p.Que == ParedTodos || p.Que == ParedCanciones) return AtiendePagina(c, m, p, out error);
            if (p.Que == ArtistaIdQue) return AtiendeArtistaId(c, m, p, out error);   // (15-12-2026, encargo DORADO: RocolaOs.SpotifyArtistaId.cs)
            if (p.Que == AtajoTop || p.Que == AtajoRecientes)
            {
                List<RocolaOsSpotifyCatalogoCancion> ya = AtajoYa(p.Que);
                if (ya != null) return ya;
                if (!c.TieneCuenta) { error = "sin cuenta"; return null; }
                // (top: los objetos de cancion van sueltos en items; recently-played: cada renglon la trae en «track»)
                JsonDocument d = Pide(c, true, p.Que == AtajoTop ? "/me/top/tracks?limit=40" : "/me/player/recently-played?limit=40", ref peticionesAtajos, false, out error);
                if (d == null) return null;
                List<RocolaOsSpotifyCatalogoCancion> l = new List<RocolaOsSpotifyCatalogoCancion>();
                HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
                using (d)
                {
                    JsonElement items;
                    if (d.RootElement.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
                        foreach (JsonElement it in items.EnumerateArray())
                        {
                            if (it.ValueKind != JsonValueKind.Object) continue;
                            JsonElement t = it;
                            if (p.Que == AtajoRecientes && (!it.TryGetProperty("track", out t) || t.ValueKind != JsonValueKind.Object)) continue;
                            RocolaOsSpotifyCatalogoCancion x = LeeCancion(t, null);
                            if (x != null && vistas.Add(x.Uri)) l.Add(x);   // (lo escuchado hace poco repite: una vez cada una)
                        }
                }
                lock (cerrojo) { atajos[p.Que] = l; }
                return l;
            }
            if (p.Que == "cuenta")
            {
                if (!c.TieneCuenta) { error = "sin cuenta"; return null; }
                List<RocolaOsSpotifyCatalogoDisco> l = new List<RocolaOsSpotifyCatalogoDisco>();
                string e;
                // tus favoritas: las ultimas 50 canciones que guardaste, como un disco
                JsonDocument d = Pide(c, true, "/me/tracks?limit=50&market=" + m, ref peticionesCuenta, false, out e);
                if (d != null)
                {
                    RocolaOsSpotifyCatalogoDisco f = new RocolaOsSpotifyCatalogoDisco { Id = "favoritas", Uri = "spotify:favoritas", Nombre = "Tus favoritas", Artista = "Spotify", Tipo = "favoritas", Canciones = new List<RocolaOsSpotifyCatalogoCancion>() };
                    using (d) LeeItems(d.RootElement, f.Canciones);
                    if (f.Canciones.Count > 0) { f.PortadaUrl = f.Canciones[0].PortadaUrl; l.Add(f); }
                }
                else if (e != null) error = e;
                if (!Frena)
                {
                    d = Pide(c, true, "/me/albums?limit=50&market=" + m, ref peticionesCuenta, false, out e);
                    if (d != null)
                        using (d)
                        {
                            JsonElement items;
                            if (d.RootElement.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
                                foreach (JsonElement it in items.EnumerateArray())
                                {
                                    JsonElement a;
                                    if (!it.TryGetProperty("album", out a) || a.ValueKind != JsonValueKind.Object) continue;
                                    RocolaOsSpotifyCatalogoDisco x = LeeDisco(a, null);
                                    if (x == null) continue;
                                    JsonElement t;
                                    if (a.TryGetProperty("tracks", out t) && t.ValueKind == JsonValueKind.Object && Entero(t, "total") <= 50)
                                    { x.Canciones = new List<RocolaOsSpotifyCatalogoCancion>(); LeeCancionesDeDisco(t, x); }
                                    l.Add(x);
                                }
                        }
                    else if (e != null && error == null) error = e;
                }
                if (!Frena)
                {
                    d = Pide(c, true, "/me/playlists?limit=50", ref peticionesCuenta, false, out e);
                    if (d != null)
                        using (d)
                        {
                            JsonElement items;
                            if (d.RootElement.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
                                foreach (JsonElement it in items.EnumerateArray())
                                {
                                    if (it.ValueKind != JsonValueKind.Object) continue;
                                    string id = Texto(it, "id");
                                    if (string.IsNullOrEmpty(id)) continue;
                                    // solo las PROPIAS o colaborativas: de las demas Spotify ya no da las canciones (febrero de 2026)
                                    bool colaborativa = it.TryGetProperty("collaborative", out JsonElement col) && col.ValueKind == JsonValueKind.True;
                                    string dueno = it.TryGetProperty("owner", out JsonElement ow) && ow.ValueKind == JsonValueKind.Object ? Texto(ow, "id") : null;
                                    if (!colaborativa && c.Usuario != null && dueno != null && dueno != c.Usuario) continue;
                                    RocolaOsSpotifyCatalogoDisco x = new RocolaOsSpotifyCatalogoDisco { Id = id, Uri = Texto(it, "uri"), Nombre = Texto(it, "name") ?? "", Artista = "Spotify", Tipo = "playlist", PortadaUrl = Portada(it) };
                                    l.Add(x);
                                }
                        }
                    else if (e != null && error == null) error = e;
                }
                lock (cerrojo) { foreach (RocolaOsSpotifyCatalogoDisco x in l) { RocolaOsSpotifyCatalogoDisco y; if (!discos.TryGetValue(x.Id, out y) || (y.Canciones == null && x.Canciones != null)) Pon(discos, ordenDiscos, x.Id, x, TopeDiscos, true); } }
                if (l.Count == 0 && error != null) return null;
                // (23-11-2026, revision) si una parte no llego por algo pasajero (sin red, 5xx, 429), todo se pide otra vez despues: antes lo que si
                // llego se daba por bueno y tus discos o tus listas faltaban hasta reiniciar
                if (error != null && Pasajero(error)) return null;
                error = null;
                return l;
            }
            if (p.Que == "pareja") return AtiendePareja(c, p.Clave, out error);   // (la sustitucion invisible: RocolaOs.CalidadApi.cs)
            if (p.Que == Calentar)
            {   // (rapido-spotify) la llave de la app, si falta o vence en menos de 5 min (no es una peticion a la API: es la de cuentas)
                if (Frena) { error = "Spotify frena"; return null; }
                if (SinRedBloquea()) { error = ErrorSinRedEspera; return null; }
                string ll = Llave(c, false, MargenCalentarMs, true, out error);
                if (ll == null) return null;
                if (!Frena) CalientaConexiones();
                return Calentar;
            }
            error = "pedido desconocido";
            return null;
        }

        // (27-11-2026) la respuesta de un disco (/albums/ID): sus canciones (hasta 100) y a la memoria y al disco; d0 se suelta aqui
        private static RocolaOsSpotifyCatalogoDisco AtiendeDiscoRespuesta(Config c, string m, Pedido p, JsonDocument d0)
        {
            RocolaOsSpotifyCatalogoDisco disco;
            int total, leidas;
            using (d0)
            {
                disco = LeeDisco(d0.RootElement, null);
                if (disco == null) return null;
                disco.Canciones = new List<RocolaOsSpotifyCatalogoCancion>();
                JsonElement t;
                total = 0;
                leidas = 0;
                if (d0.RootElement.TryGetProperty("tracks", out t) && t.ValueKind == JsonValueKind.Object)
                {
                    LeeCancionesDeDisco(t, disco);
                    total = Entero(t, "total");
                    // (23-11-2026, revision) los renglones que trajo Spotify, no las que se pueden tocar: si en las primeras 50 hay alguna que no
                    // se toca, antes no se pedia la segunda pagina y se perdian las de la 51 en adelante
                    JsonElement its;
                    if (t.TryGetProperty("items", out its) && its.ValueKind == JsonValueKind.Array) leidas = its.GetArrayLength();
                }
            }
            bool completo = true;
            // un disco de mas de 50 canciones: UNA pagina mas (de 50) como mucho
            if (total > leidas && leidas >= 50)
            {
                string e2;
                JsonDocument d2 = Pide(c, false, "/albums/" + Uri.EscapeDataString(p.Clave) + "/tracks?limit=50&offset=" + leidas.ToString(CultureInfo.InvariantCulture) + "&market=" + m, ref peticionesDisco, true, out e2);
                if (d2 != null) using (d2) LeeCancionesDeDisco(d2.RootElement, disco); else completo = false;
            }
            // (2-12-2026, C6) con la segunda pagina caida el disco NO se queda en memoria como completo (DiscoYa lo habria dado asi toda la sesion: un disco de 80 con 50): se le
            // da a quien lo espera (lo que llego, como antes), marcado Incompleto para que la pantalla lo vuelva a pedir al abrirlo, y la memoria sigue con lo de antes
            if (completo) { lock (cerrojo) { Pon(discos, ordenDiscos, disco.Id, disco, TopeDiscos, false); } RocolaOsSpotifyMemoria.GuardaDisco(p.Clave, disco); }
            else { disco.Incompleto = true; RocolaOsSpotifyCatalogoApi.ApuntaCallado("un disco de " + total.ToString(CultureInfo.InvariantCulture) + " canciones llego sin su segunda pagina: se vuelve a pedir al abrirlo"); }
            return disco;
        }

        // UNA PAGINA DE UNA PARED: 1 peticion de 10 (nada mas: la siguiente se pide cuando alguien la mira)
        private static object AtiendePagina(Config c, string m, Pedido p, out string error)
        {
            error = null;
            int nl = p.Clave.IndexOf('\n');
            int desde = int.Parse(p.Clave.Substring(0, nl), NumberStyles.Integer, CultureInfo.InvariantCulture);
            string de = p.Clave.Substring(nl + 1), clave = p.Que + "\n" + p.Clave;
            lock (cerrojo) { RocolaOsSpotifyCatalogoPagina ya; if (paginas.TryGetValue(clave, out ya) && !(ya.Muere != 0 && Environment.TickCount64 > ya.Muere) && !(RocolaOsSpotifyExplicitas.Encendida && RocolaOsSpotifyExplicitas.HayDesconocidas(ya.Canciones))) return ya; }   // (2-12-2026, S2) una sin su «explicit»: se vuelve a pedir
            string off = "&limit=" + PorPaginaPared.ToString(CultureInfo.InvariantCulture) + "&offset=" + desde.ToString(CultureInfo.InvariantCulture) + "&market=" + m;
            string ruta = p.Que == ParedArtista ? "/artists/" + Uri.EscapeDataString(de) + "/albums?include_groups=album,single" + off
                : p.Que == ParedTodos ? "/search?q=" + Uri.EscapeDataString(de) + "&type=album" + off
                : "/search?q=" + Uri.EscapeDataString("artist:\"" + de.Replace('"', ' ') + "\"") + "&type=track" + off;   // (revision 27-11-2026: sin comillas dentro, como los demas usos)
            // (27-11-2026) la pagina que Spotify ya contesto (en el disco de la rocola; aun vencida si no hay red): sin peticion
            RocolaOsSpotifyCatalogoPagina pg = RocolaOsSpotifyMemoria.Pagina(clave, false);
            bool deMemoria = pg != null;
            JsonDocument d = null;
            if (pg == null)
            {
                d = p.Que == ParedArtista ? Pide(c, false, ruta, ref peticionesArtista, true, out error) : Pide(c, false, ruta, ref peticionesPared, true, out error);
                if (d == null)
                {
                    pg = Pasajero(error) ? RocolaOsSpotifyMemoria.Pagina(clave, true) : null;
                    if (pg == null) return null;
                    error = null; deMemoria = true;
                }
                else pg = new RocolaOsSpotifyCatalogoPagina { Offset = desde };
            }
            if (d != null) using (d)
            {
                JsonElement pag = d.RootElement, s;
                if (p.Que != ParedArtista)
                {
                    if (!pag.TryGetProperty(p.Que == ParedTodos ? "albums" : "tracks", out s) || s.ValueKind != JsonValueKind.Object) { error = "respuesta rara (sin la pagina)"; return null; }
                    pag = s;
                }
                pg.Total = Math.Max(0, Entero(pag, "total"));
                JsonElement items;
                if (pag.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
                    foreach (JsonElement x in items.EnumerateArray())
                    {
                        pg.Crudos++;
                        if (x.ValueKind != JsonValueKind.Object) continue;   // (Spotify da huecos null)
                        if (p.Que == ParedCanciones) { RocolaOsSpotifyCatalogoCancion t = LeeCancion(x, null); if (t != null) pg.Canciones.Add(t); }
                        else { RocolaOsSpotifyCatalogoDisco y = LeeDisco(x, null); if (y != null) pg.Discos.Add(y); }
                    }
            }
            if (!deMemoria)
            {
                // (la 53, A4) una pagina sin nada (Crudos == 0) que cae DENTRO del «total» que dice Spotify es un hipo: ni al disco ni mas de 10 min en memoria
                if (pg.Crudos == 0 && pg.Total > desde)   // (una pagina vacia MAS ALLA del «total» es el final de siempre: eso si se guarda)
                {
                    pg.Muere = Environment.TickCount64 + SinNadaVidaMs;
                    ApuntaCallado("Spotify contesto una pagina sin nada con total " + pg.Total.ToString(CultureInfo.InvariantCulture) + " (" + RutaSinConsulta(ruta) + "): no se guarda mas de 10 min");
                }
                else RocolaOsSpotifyMemoria.GuardaPagina(clave, pg);
            }
            lock (cerrojo)
            {
                for (int i = 0; i < pg.Discos.Count; i++) { RocolaOsSpotifyCatalogoDisco y; if (discos.TryGetValue(pg.Discos[i].Id, out y)) pg.Discos[i] = y; else Pon(discos, ordenDiscos, pg.Discos[i].Id, pg.Discos[i], TopeDiscos, false); }
                Pon(paginas, ordenPaginas, clave, pg, TopePaginas, false);
            }
            return pg;
        }

        // ---------- la red ----------
        private static HttpClient http;
        private static string base_, cuentas;
        private static string Base { get { Prepara(); return base_; } }
        private static readonly object cerrojoHttp = new object();
        private static void Prepara()
        {
            if (Volatile.Read(ref http) != null) return;
            lock (cerrojoHttp) PreparaYa();
        }
        private static void PreparaYa()
        {
            if (http != null) return;
            string b = Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_API"), cu = Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_CUENTAS");
            base_ = string.IsNullOrEmpty(b) ? "https://api.spotify.com/v1" : b.TrimEnd('/');
            cuentas = string.IsNullOrEmpty(cu) ? "https://accounts.spotify.com" : cu.TrimEnd('/');
            bool local = base_.StartsWith("http://127.0.0.1", StringComparison.Ordinal);   // (las pruebas: sin el proxy del entorno)
            // (la 53, A6) la conexion se queda 5 min en reposo (antes 1 min, el de .NET) y vive 30 (antes 5): cada conexion nueva paga DNS, TCP y TLS (3 o 4 viajes de la red del bar)
            // y el buscador se usa a ratos; y HTTP/2 con caida a 1.1 si el servidor no lo da (las portadas de i.scdn.co y la API van en UNA conexion en vez de 3 a 6). Las pruebas
            // (http://127.0.0.1) van en 1.1, como siempre
            SocketsHttpHandler h = new SocketsHttpHandler { UseProxy = !local, PooledConnectionLifetime = TimeSpan.FromMinutes(30), PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5), ConnectTimeout = TimeSpan.FromSeconds(8), AutomaticDecompression = DecompressionMethods.All };
            HttpClient c = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(15) };
            h2 = !local;   // (el HTTP/2 va POR PETICION, solo en Pide y Llave: el Send sincrono de .NET truena con HTTP/2, asi que ahi se usa SendAsync; lo de las portadas, que usa este mismo cliente, sigue en 1.1)
            c.DefaultRequestHeaders.UserAgent.ParseAdd("rocola-xp/1");
            LeePlazo();
            Volatile.Write(ref http, c);
        }
        private static bool h2;
        internal static HttpClient Http { get { Prepara(); return http; } }
        // (la 53, A6) HTTP/2 con caida a 1.1 si el servidor no lo da; sincrono por SendAsync (Send lanza NotSupportedException con HTTP/2)
        private static HttpResponseMessage Manda(HttpClient c, HttpRequestMessage q, CancellationToken t)
        {
            if (!h2) return t.CanBeCanceled ? c.Send(q, t) : c.Send(q);
            q.Version = System.Net.HttpVersion.Version20; q.VersionPolicy = System.Net.Http.HttpVersionPolicy.RequestVersionOrLower;
            return c.SendAsync(q, t).GetAwaiter().GetResult();
        }

        // UNA PETICION a la API (con la llave de la app, o la de la cuenta si deUsuario): el JSON, o null con el error dicho sin secretos
        private static JsonDocument Pide(Config c, bool deUsuario, string ruta, ref long contador, bool reintenta, out string error)
        {
            error = null;
            if (SinRedBloquea()) { error = ErrorSinRedEspera; return null; }   // (A3: al instante, sin tocar la red)
            for (int intento = 0; intento < 2; intento++)
            {
                if (Frena) { error = "Spotify frena"; return null; }
                string llave = Llave(c, deUsuario, 60000, reintenta, out error);
                if (llave == null) return null;
                HttpResponseMessage r;
                try
                {
                    HttpRequestMessage q = new HttpRequestMessage(HttpMethod.Get, Base + ruta);
                    q.Headers.TryAddWithoutValidation("Authorization", "Bearer " + llave);
                    Interlocked.Increment(ref peticiones); Interlocked.Increment(ref contador); Volatile.Write(ref ultimoUsoMs, Environment.TickCount64); ApuntaPeticion(); RocolaOsSpotifyDiario.Api();   // (el diario, 2-12-2026)
                    // (A3) lo que alguien espera (busquedas, discos, paredes: reintenta) vale 6 s en total; lo de fondo, lo de siempre (15 s)
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();   // (la 53, A5) cuanto tarda la API: de que sale a que llegan las cabeceras
                    try
                    {
                        using (CancellationTokenSource tope = reintenta ? new CancellationTokenSource(TopeEsperaMs) : null)
                            r = Manda(Http, q, tope != null ? tope.Token : CancellationToken.None);
                    }
                    finally { MideApi(t0, RutaSinConsulta(ruta), false); }
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref fallos);
                    bool frenar = MarcaSinRedSiToca(ex, reintenta);   // (la 53, E3) la 1.a respuesta que pasa de nuestro tope de 6 s no apaga Spotify; la 2.a seguida si
                    error = frenar ? "sin red (" + ex.GetType().Name + ")" : "sin red (sin respuesta a tiempo; no se apaga Spotify por una sola)";
                    ApuntaCallado("la API no contesto: " + error);   // (A3: sin dormir 1 s ni reintentar: el reintento a 1 s es para los 5xx)
                    return null;
                }
                using (r)
                {
                    int cod = (int)r.StatusCode;
                    ultimoCodigo = cod;
                    if (cod == 200)
                    {
                        api = "bien"; SinRedOk(); Interlocked.Exchange(ref ultimoExitoUnix, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                        try { using (Stream s = r.Content.ReadAsStream()) return JsonDocument.Parse(s); }
                        catch (Exception ex) { error = "respuesta rara (" + ex.GetType().Name + ")"; return null; }
                    }
                    if (cod == 429) { Frenada(r); error = "Spotify frena"; return null; }
                    if (cod == 401 && intento == 0) { OlvidaLlave(deUsuario); continue; }
                    bool seguido5xx = false;
                    if (cod >= 500) seguido5xx = Interlocked.Increment(ref cincoSeguidos) >= 2;
                    if (cod >= 500 && intento == 0 && reintenta && !seguido5xx) { Thread.Sleep(1000); continue; }
                    Interlocked.Increment(ref fallos);
                    if (cod >= 500 || cod == 401 || cod == 403) api = "falla";
                    error = "la API contesto " + cod.ToString(CultureInfo.InvariantCulture);
                    ApuntaCallado(error + " (" + RutaSinConsulta(ruta) + ")");
                    if (seguido5xx) MarcaSinRed("falla", "Spotify contesta " + cod.ToString(CultureInfo.InvariantCulture) + " seguido: no se le pregunta nada y se vuelve a probar con espera creciente (15 s a 5 min)");
                    else if (cod == 403 && !deUsuario && EsDeLoPublico(ruta)) MarcaSinRed("falla", "Spotify contesta 403 a lo publico (la app sin permiso): no se le pregunta nada y se vuelve a probar con espera creciente (15 s a 5 min)");
                    return null;
                }
            }
            return null;
        }
        // (la 53, A5) LA LATENCIA DE LA API: al diario (cuantas, mediana, p95 y maximo del dia), a las 3 ultimas en el estado (spotify_api= de rocola-vivo.txt) y, si una pasa de
        // 2 s, un renglon en la bitacora (como mucho uno por minuto: «y N mas»). Solo cuenta: no cambia nada de lo que se pide ni de lo que se ve
        internal const long LentaMs = 2000;
        private static long lentasCalladas, ultimaLentaApuntadaMs = long.MinValue / 2, latenciaUltimaMs = -1, latenciaMaxSesionMs;
        private static readonly long[] latenciasRecientes = new long[32];
        private static int latenciasN;
        private static void MideApi(long t0, string ruta, bool llave)
        {
            try
            {
                long ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000L / System.Diagnostics.Stopwatch.Frequency;
                RocolaOsSpotifyDiario.Latencia(ms, llave);
                if (!llave) lock (latenciasRecientes) { latenciaUltimaMs = ms; if (ms > latenciaMaxSesionMs) latenciaMaxSesionMs = ms; latenciasRecientes[latenciasN++ % latenciasRecientes.Length] = ms; }
                if (ms < LentaMs) return;
                long ahora = Environment.TickCount64; int calladas;
                lock (latenciasRecientes)
                {
                    if (ahora - ultimaLentaApuntadaMs < 60000) { lentasCalladas++; return; }
                    ultimaLentaApuntadaMs = ahora; calladas = (int)lentasCalladas; lentasCalladas = 0;
                }
                RocolaOs.Apunta("spotify_catalogo", "la API tardo " + ms.ToString(CultureInfo.InvariantCulture) + " ms: " + ruta + (calladas > 0 ? " (y " + calladas.ToString(CultureInfo.InvariantCulture) + " lentas mas en el ultimo minuto, calladas)" : ""));
            }
            catch { }
        }
        // (la 53, A5) para rocola-vivo.txt: «spotify_api=» con lo que ya se sabe de la API (sin secretos)
        internal static string LineaVivo()
        {
            long ult, mx, med = 0; int n;
            lock (latenciasRecientes)
            {
                ult = latenciaUltimaMs; mx = latenciaMaxSesionMs; n = Math.Min(latenciasN, latenciasRecientes.Length);
                if (n > 0) { long[] a = new long[n]; Array.Copy(latenciasRecientes, a, n); Array.Sort(a); med = a[n / 2]; }
            }
            return "spotify_api=" + api + " peticiones_60min=" + PeticionesUltimaHora().ToString(CultureInfo.InvariantCulture) + " ultima_ms=" + ult.ToString(CultureInfo.InvariantCulture)
                + " med_ms=" + med.ToString(CultureInfo.InvariantCulture) + " max_ms=" + mx.ToString(CultureInfo.InvariantCulture) + " llave=" + (HayLlave ? "si" : "no") + " 429=" + Hora(Interlocked.Read(ref ultimo429Unix));
        }
        private static bool EsDeLoPublico(string ruta) { return ruta.StartsWith("/search", StringComparison.Ordinal) || ruta.StartsWith("/albums", StringComparison.Ordinal) || ruta.StartsWith("/artists", StringComparison.Ordinal); }
        private static string RutaSinConsulta(string ruta) { int i = ruta.IndexOf('?'); return i < 0 ? ruta : ruta.Substring(0, i); }
        // un error que se arregla solo (la red, Spotify caido o frenando), no una llave mala ni un 4xx
        internal static bool Pasajero(string error)
        {
            return error != null && (error.StartsWith("sin red", StringComparison.Ordinal) || error == "Spotify frena"
                || error.StartsWith("la API contesto 5", StringComparison.Ordinal) || error.StartsWith("la llave no se dio (5", StringComparison.Ordinal));
        }
        // LO QUE SE REPITE (sin red, la API caida o frenando, en una fiesta con una busqueda por cada cosa escrita): el mismo renglon, como
        // mucho una vez cada 10 minutos en la bitacora, con cuantas veces se callo
        private static readonly Dictionary<string, KeyValuePair<long, int>> callados = new Dictionary<string, KeyValuePair<long, int>>(StringComparer.Ordinal);
        internal static void ApuntaCallado(string que)
        {
            long ahora = Environment.TickCount64; int veces;
            lock (callados)
            {
                KeyValuePair<long, int> c;
                if (callados.TryGetValue(que, out c) && ahora - c.Key < RocolaOs.SilencioDeFallosMs) { callados[que] = new KeyValuePair<long, int>(c.Key, c.Value + 1); return; }
                veces = callados.TryGetValue(que, out c) ? c.Value : 0;
                if (callados.Count >= 200) callados.Clear();   // (2-12-2026, C9) un renglon por cada ruta distinta con error (el id del disco va en ella): sin tope crecia toda la sesion
                callados[que] = new KeyValuePair<long, int>(ahora, 0);
            }
            RocolaOs.Apunta("spotify_catalogo", que + (veces > 0 ? " (y " + veces.ToString(CultureInfo.InvariantCulture) + " veces mas, calladas)" : ""));
        }

        // 429: nada hasta que pase el Retry-After (sin el, 30 s); se dice en la bitacora y en el estado
        // (2-12-2026, C5) con tope de 24 h, el mismo de LeeFrena: un Retry-After enorme (o una fecha lejana mal formada) dejaba la API callada hasta 24 dias en memoria
        internal const int TopeFrenaSeg = 24 * 3600;
        internal static void Frenada(HttpResponseMessage r)
        {
            int seg = 30;
            try
            {
                // (Retry-After en segundos o como fecha, RFC 9110; sin el, 30 s)
                System.Net.Http.Headers.RetryConditionHeaderValue ra = r.Headers.RetryAfter;
                if (ra != null && ra.Delta.HasValue) seg = (int)Math.Max(1, Math.Min(TopeFrenaSeg, ra.Delta.Value.TotalSeconds));
                else if (ra != null && ra.Date.HasValue) seg = (int)Math.Max(1, Math.Min(TopeFrenaSeg, Math.Ceiling((ra.Date.Value - DateTimeOffset.UtcNow).TotalSeconds)));
            }
            catch { }
            string razon = "";
            try { string cuerpo = r.Content.ReadAsStringAsync().GetAwaiter().GetResult(); if (cuerpo.IndexOf("QUOTA_EXCEEDED", StringComparison.Ordinal) >= 0) razon = " (QUOTA_EXCEEDED: la cuota de la cuenta de desarrollador)"; }
            catch { }
            // (23-11-2026, revision) nunca acorta un plazo que ya corre (un 429 corto no deshace uno de una hora)
            long nuevo = Environment.TickCount64 + seg * 1000L;
            Interlocked.Exchange(ref ultimo429Unix, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());   // (A9)
            RocolaOsSpotifyDiario.Api429();   // (2-12-2026, el diario)
            if (nuevo < Volatile.Read(ref frenaHastaMs)) return;
            Volatile.Write(ref frenaHastaMs, nuevo);
            frenaRazon = razon;
            GuardaFrena(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + seg * 1000L, razon.Length > 0);
            Interlocked.Increment(ref frenadas);
            api = "frena";
            RocolaOs.Apunta("spotify_catalogo", "Spotify frena (429): no se le pregunta nada en " + seg.ToString(CultureInfo.InvariantCulture) + " s" + razon
                + (seg > 3600 ? " (MAS DE UNA HORA: revisar la cuota de la cuenta de desarrollador)" : ""));
        }

        // EL PLAZO DEL 429 EN /run (/run/rocola-xp/spotify/catalogo.frena: «HASTA_MS_UNIX [cuota]»): si rocola-xp se vuelve a abrir (se cayo
        // y el lanzador la abrio, o un reinicio propio), sigue sin preguntar hasta que pase; con el equipo apagado, /run se borra
        private static string RutaFrena { get { return RocolaOs.Run("rocola-xp/spotify/catalogo.frena"); } }
        private static void GuardaFrena(long hastaUnixMs, bool cuota)
        {
            try
            {
                string ruta = RutaFrena;
                Directory.CreateDirectory(Path.GetDirectoryName(ruta));
                File.WriteAllText(ruta + ".t", hastaUnixMs.ToString(CultureInfo.InvariantCulture) + (cuota ? " cuota" : "") + "\n");
                File.Move(ruta + ".t", ruta, true);
            }
            catch { }
        }
        // (2-12-2026, C8) el plazo de un 429 de antes de abrir, leido UNA vez y ANTES de la primera busqueda (lo llama RocolaOsSpotifyCatalogoPrepara, en la pantalla, al encender
        // el modo, y el cliente al prepararse): antes lo leia el hilo de la API al arrancar y la primera busqueda tras abrir la rocola ensenaba casillas «BUSCANDO EN SPOTIFY»
        // que no se iban a llenar (el hilo aun no habia leido el plazo)
        private static int plazoLeido;
        internal static void LeePlazo() { if (Interlocked.Exchange(ref plazoLeido, 1) == 0) LeeFrena(); }
        private static void LeeFrena()
        {
            try
            {
                string ruta = RutaFrena;
                if (!File.Exists(ruta)) return;
                string[] t = File.ReadAllText(ruta).Trim().Split(' ');
                long hasta;
                if (t.Length == 0 || !long.TryParse(t[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out hasta)) return;
                long falta = hasta - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (falta <= 0) return;
                falta = Math.Min(falta, 24L * 3600 * 1000);   // (23-11-2026, revision) un reloj que salto no bloquea la API para siempre
                Volatile.Write(ref frenaHastaMs, Environment.TickCount64 + falta);
                if (t.Length > 1 && t[1] == "cuota") frenaRazon = " (QUOTA_EXCEEDED: la cuota de la cuenta de desarrollador)";
                api = "frena";
                RocolaOs.Apunta("spotify_catalogo", "Spotify sigue frenando (429 de antes de abrir): no se le pregunta nada en " + ((falta + 999) / 1000).ToString(CultureInfo.InvariantCulture) + " s" + frenaRazon);
            }
            catch { }
        }

        // ---------- las llaves ----------
        private static string llaveApp, llaveCuenta;
        private static long venceApp, venceCuenta;
        // la llave que Spotify RECHAZO (400/401 del /api/token): no se vuelve a pedir con el mismo archivo (cada busqueda la pediria otra vez:
        // peticiones de mas y la bitacora llena); al cambiar el archivo (otro client_secret, otra autorizacion) se intenta de nuevo
        private static Config rechazadaApp, rechazadaCuenta;
        // (2-12-2026, C4) la rechazada caduca a los 10 min: un 400 o un 401 PASAJERO del servidor de llaves (un reinicio de accounts.spotify.com) no puede dejar a Spotify muerto
        // hasta cambiar el archivo o reiniciar la rocola; pasados los 10 min se prueba otra vez (una sola peticion de llave, no una por busqueda)
        internal static readonly long RechazadaVidaMs = VidaRechazada();
        private static long VidaRechazada() { int t; return int.TryParse(Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_RECHAZADA_MS"), NumberStyles.Integer, CultureInfo.InvariantCulture, out t) && t >= 1000 ? t : 10 * 60 * 1000L; }   // (las pruebas la acortan)
        private static long rechazadaAppMs, rechazadaCuentaMs;
        private static void OlvidaLlave(bool deUsuario) { if (deUsuario) llaveCuenta = null; else llaveApp = null; }
                // (rapido-spotify) margenMs: cuanto antes de vencer se pide otra (60 s al preguntar; 5 min al calentar: Calienta)
        private static string Llave(Config c, bool deUsuario, long margenMs, bool rapido, out string error)
        {
            error = null;
            long ahora = Environment.TickCount64;
            string ya = deUsuario ? llaveCuenta : llaveApp;   // (23-11-2026, revision) una sola lectura: la pantalla puede borrarla entre medias
            if (ya != null && ahora < (deUsuario ? venceCuenta : venceApp) - margenMs) return ya;
            if (ReferenceEquals(deUsuario ? rechazadaCuenta : rechazadaApp, c) && ahora - (deUsuario ? rechazadaCuentaMs : rechazadaAppMs) >= RechazadaVidaMs)
            { if (deUsuario) rechazadaCuenta = null; else rechazadaApp = null; }   // (2-12-2026, C4) ya paso el tiempo: se prueba otra vez
            if (ReferenceEquals(deUsuario ? rechazadaCuenta : rechazadaApp, c))
            {
                api = "falla";
                error = deUsuario ? "la llave no se dio (antes: la autorizacion de la cuenta vencio o la quitaron)" : "la llave no se dio (antes: client_id o client_secret no valen)";
                return null;
            }
            // la de la cuenta, como dice Spotify para PKCE (la autorizacion que hace el dueno desde su laptop): client_id en el cuerpo y SIN el
            // secreto; si Spotify la rechaza, una vez como la de «Authorization Code» (con el secreto), por si se autorizo asi
            HttpResponseMessage r = null;
            int cod = 0;
            for (int modo = deUsuario ? 0 : 1; modo < 2; modo++)
            {
                string cuerpo = deUsuario
                    ? "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(c.Refresco) + (modo == 0 ? "&client_id=" + Uri.EscapeDataString(c.Id) : "")
                    : "grant_type=client_credentials";
                try
                {
                    Prepara();
                    HttpRequestMessage q = new HttpRequestMessage(HttpMethod.Post, cuentas + "/api/token");
                    if (modo == 1) q.Headers.TryAddWithoutValidation("Authorization", "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(c.Id + ":" + c.Secreto)));
                    q.Content = new StringContent(cuerpo, Encoding.ASCII, "application/x-www-form-urlencoded");
                    Interlocked.Increment(ref peticionesLlave);
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();   // (la 53, A5)
                    try
                    {
                        using (CancellationTokenSource tope = rapido ? new CancellationTokenSource(TopeEsperaMs) : null)   // (A3: lo que alguien espera, 6 s)
                            r = Manda(http, q, tope != null ? tope.Token : CancellationToken.None);
                    }
                    finally { MideApi(t0, "/api/token", true); }
                }
                catch (Exception ex) { bool frenar = MarcaSinRedSiToca(ex, rapido); error = "sin red al pedir la llave (" + (frenar ? ex.GetType().Name : "sin respuesta a tiempo; no se apaga Spotify por una sola") + ")"; return null; }
                cod = (int)r.StatusCode;
                if (cod == 200 || modo == 1 || (cod != 400 && cod != 401)) break;
                r.Dispose();
            }
            using (r)
            {
                ultimoCodigo = cod;
                if (cod == 429) { Frenada(r); error = "Spotify frena"; return null; }
                if (cod != 200)
                {
                    api = "falla";
                    bool rechazada = cod == 400 || cod == 401;
                    if (rechazada) { if (deUsuario) { rechazadaCuenta = c; rechazadaCuentaMs = ahora; } else { rechazadaApp = c; rechazadaAppMs = ahora; } }
                    error = "la llave no se dio (" + cod.ToString(CultureInfo.InvariantCulture) + (rechazada ? (deUsuario ? ": la autorizacion de la cuenta vencio o la quitaron" : ": client_id o client_secret no valen") : "") + ")";
                    ApuntaCallado(error);
                    return null;
                }
                try
                {
                    using (Stream s = r.Content.ReadAsStream())
                    using (JsonDocument d = JsonDocument.Parse(s))
                    {
                        string t = Texto(d.RootElement, "access_token");
                        int exp = Entero(d.RootElement, "expires_in");
                        if (string.IsNullOrEmpty(t)) { error = "la llave vino vacia"; return null; }
                        if (frenoEstado == "sin_red") SinRedOk();   // (2-12-2026, C4) la llave que llega no levanta el freno de los 5xx o del 403: eso lo levanta un 200 de la API
                        long vence = ahora + Math.Max(120, exp) * 1000L;
                        if (deUsuario)
                        {
                            llaveCuenta = t; venceCuenta = vence;
                            string nueva = Texto(d.RootElement, "refresh_token");
                            if (!string.IsNullOrEmpty(nueva) && nueva != c.Refresco) GuardaRefresco(c, nueva);
                        }
                        else { llaveApp = t; venceApp = vence; }
                        return t;
                    }
                }
                catch (Exception ex) { error = "la llave vino rara (" + ex.GetType().Name + ")"; return null; }
            }
        }

        // ---------- el archivo de la llave ----------
        private sealed class Config
        {
            internal string Id, Secreto, Refresco, Mercado = "MX", Usuario;
            internal string[] Lineas;
            internal bool Listo { get { return !string.IsNullOrEmpty(Id) && !string.IsNullOrEmpty(Secreto); } }
            internal bool TieneCuenta { get { return !string.IsNullOrEmpty(Refresco); } }
        }
        private static Config config;
        private static DateTime configFecha;
        private static long configMirado = long.MinValue / 2;
        private static readonly object cerrojoConfig = new object();
        internal static string RutaArchivo { get { return RocolaOs.Datos(Archivo); } }
        private static Config LeeConfig()
        {
            lock (cerrojoConfig)
            {
                long ahora = Environment.TickCount64;
                if (config != null && ahora - configMirado < 5000) return config;
                configMirado = ahora;
                string ruta = RutaArchivo;
                DateTime f;
                try { f = File.Exists(ruta) ? File.GetLastWriteTimeUtc(ruta) : DateTime.MinValue; } catch { f = DateTime.MinValue; }
                if (config != null && f == configFecha) return config;
                Config c = new Config();
                if (f != DateTime.MinValue)
                {
                    try
                    {
                        c.Lineas = File.ReadAllLines(ruta);
                        foreach (string l0 in c.Lineas)
                        {
                            string l = l0.Trim();
                            int i = l.IndexOf('=');
                            if (i <= 0 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                            string k = l.Substring(0, i).Trim(), v = l.Substring(i + 1).Trim();
                            if (k == "client_id") c.Id = v;
                            else if (k == "client_secret") c.Secreto = v;
                            else if (k == "refresh_token") c.Refresco = v;
                            else if (k == "mercado" && v.Length == 2) c.Mercado = v.ToUpperInvariant();
                            else if (k == "usuario") c.Usuario = v;
                        }
                    }
                    catch (Exception ex) { RocolaOs.Apunta("spotify_catalogo", "no se pudo leer " + Archivo + " (" + ex.GetType().Name + ")"); }
                }
                bool cambio = config != null;
                config = c; configFecha = f;
                if (cambio) { llaveApp = null; llaveCuenta = null; }
                if (!c.Listo) api = "sin_llave";
                return c;
            }
        }
        // Spotify dio otra llave de refresco (con PKCE la de antes deja de valer): se guarda encima de la vieja, de un tiron y 0600
        private static void GuardaRefresco(Config c, string nueva)
        {
            // (23-11-2026, revision) en memoria SIEMPRE, antes de escribir: Spotify ya invalido la de antes, y si el archivo no se pudo escribir la
            // cuenta quedaba muerta a la hora (se pedia con la vieja)
            lock (cerrojoConfig) c.Refresco = nueva;
            try
            {
                string ruta = RutaArchivo;
                StringBuilder sb = new StringBuilder();
                bool puesta = false;
                foreach (string l in c.Lineas ?? new string[0])
                {
                    if (l.TrimStart().StartsWith("refresh_token=", StringComparison.Ordinal)) { if (!puesta) sb.Append("refresh_token=").Append(nueva).Append('\n'); puesta = true; }
                    else sb.Append(l).Append('\n');
                }
                if (!puesta) sb.Append("refresh_token=").Append(nueva).Append('\n');
                string t = ruta + ".t." + Environment.ProcessId.ToString(CultureInfo.InvariantCulture);
                // (0600 desde que se crea: el secreto nunca queda legible para otros, ni un momento)
                FileStreamOptions fo = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite };
                using (FileStream fs = new FileStream(t, fo)) { byte[] b = new UTF8Encoding(false).GetBytes(sb.ToString()); fs.Write(b, 0, b.Length); fs.Flush(true); }
                try { File.SetUnixFileMode(t, UnixFileMode.UserRead | UnixFileMode.UserWrite); } catch { }
                File.Move(t, ruta, true);
                lock (cerrojoConfig) { c.Refresco = nueva; configFecha = File.GetLastWriteTimeUtc(ruta); }
                RocolaOs.Apunta("spotify_catalogo", "Spotify renovo la autorizacion de la cuenta: guardada en " + Archivo);
            }
            catch (Exception ex) { RocolaOs.Apunta("spotify_catalogo", "no se pudo guardar la autorizacion renovada (" + ex.GetType().Name + ")"); }
        }

        // ---------- leer lo que contesta ----------
        private static string Texto(JsonElement e, string nombre)
        {
            JsonElement v;
            return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nombre, out v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }
        private static int Entero(JsonElement e, string nombre)
        {
            JsonElement v; int n;
            return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nombre, out v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out n) ? n : 0;
        }
        private static string Artistas(JsonElement e)
        {
            JsonElement a;
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("artists", out a) || a.ValueKind != JsonValueKind.Array) return "";
            StringBuilder sb = new StringBuilder();
            foreach (JsonElement x in a.EnumerateArray()) { string n = Texto(x, "name"); if (string.IsNullOrEmpty(n)) continue; if (sb.Length > 0) sb.Append(", "); sb.Append(n); }
            return sb.ToString();
        }
        // (27-11-2026) los ids de los artistas de una cancion (null si no los dice)
        private static string[] IdsArtistas(JsonElement e)
        {
            JsonElement a;
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("artists", out a) || a.ValueKind != JsonValueKind.Array) return null;
            List<string> l = new List<string>();
            foreach (JsonElement x in a.EnumerateArray()) { string id = Texto(x, "id"); if (!string.IsNullOrEmpty(id)) l.Add(id); }
            return l.Count > 0 ? l.ToArray() : null;
        }
        // la imagen mas cercana a 300 px (la de 300 de Spotify; lo que XP pinta en el cubo grande cabe)
        private static string Portada(JsonElement e)
        {
            JsonElement im;
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("images", out im) || im.ValueKind != JsonValueKind.Array) return null;
            string mejor = null; int dist = int.MaxValue;
            foreach (JsonElement x in im.EnumerateArray())
            {
                string u = Texto(x, "url");
                if (string.IsNullOrEmpty(u)) continue;
                int w = Entero(x, "width");
                int d = w <= 0 ? 1000 : Math.Abs(w - 300) + (w < 300 ? 200 : 0);
                if (d < dist) { dist = d; mejor = u; }
            }
            return mejor;
        }
        private static bool SePuede(JsonElement t)
        {
            JsonElement v;
            if (t.TryGetProperty("is_playable", out v) && v.ValueKind == JsonValueKind.False) return false;
            if (t.TryGetProperty("is_local", out v) && v.ValueKind == JsonValueKind.True) return false;
            string tipo = Texto(t, "type");
            return tipo == null || tipo == "track";
        }
        private static RocolaOsSpotifyCatalogoDisco LeeDisco(JsonElement a, string tipo)
        {
            string id = Texto(a, "id");
            if (string.IsNullOrEmpty(id)) return null;
            return new RocolaOsSpotifyCatalogoDisco { Id = id, Uri = Texto(a, "uri") ?? ("spotify:album:" + id), Nombre = Texto(a, "name") ?? "", Artista = Artistas(a), PortadaUrl = Portada(a), Tipo = tipo ?? "album", NumCanciones = Entero(a, "total_tracks"), ArtistasSueltos = NombresArtistas(a), ArtistasIds = IdsArtistas(a) };
        }
        // (la 59, punto 8) los nombres de sus artistas, uno por uno (en Artista van juntos con «, », y hay nombres con coma: «Earth, Wind & Fire»); null si no los dice
        private static string[] NombresArtistas(JsonElement e)
        {
            JsonElement a;
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("artists", out a) || a.ValueKind != JsonValueKind.Array) return null;
            List<string> l = new List<string>();
            foreach (JsonElement x in a.EnumerateArray()) { string n = Texto(x, "name"); if (!string.IsNullOrEmpty(n)) l.Add(n); }
            return l.Count > 0 ? l.ToArray() : null;
        }
        // (la 59, punto 8) ¿ESTE DISCO DE SPOTIFY ES DE ESE ARTISTA (el del catalogo, de MusicBrainz)? Por la clave del artista (Form1.RocolaOsSpClaveArtista:
        // sin acentos, mayusculas ni articulos de delante, todo junto): uno de sus artistas, o todos juntos, es el del catalogo o una de las partes de su
        // nombre cuando es de varios («Rocio Durcal & Juan Gabriel», «Selena y Los Dinos», «X feat. Y»). «Creedence Clearwater Revival» no es «Creed».
        // Sin artista en el catalogo, no se puede saber: vale (como antes)
        private static readonly string[] SeparaArtistas = { " & ", " y ", " and ", ", ", " feat. ", " feat ", " ft. ", " ft ", " con ", " x ", " / ", " + ", " vs. ", " vs " };
        // (la 59, revision) PRIMERO POR EL ID de Spotify del artista, si el catalogo lo trae: Spotify llama «Bob Marley & The Wailers» al que el catalogo llama «Bob Marley», y
        // sin esto su disco bueno se rechazaba y se escondia 30 dias. Sin id, «and» e «y» valen lo mismo que «&» y cuenta tambien el nombre de Spotify sin su grupo («... & The Wailers»)
        private static string ConY(string n) { return (n ?? "").Replace(" and ", " & ", StringComparison.OrdinalIgnoreCase).Replace(" y ", " & ", StringComparison.OrdinalIgnoreCase); }
        private static readonly string[] ConSuGrupo = { " & the ", " & los ", " & las ", " & la ", " & his ", " & her ", " & su ", " & sus " };
        internal static bool DiscoDeArtista(RocolaOsSpotifyCatalogoDisco x, string artista, string idArtista = null)
        {
            if (x == null) return false;
            if (!string.IsNullOrEmpty(idArtista) && x.ArtistasIds != null) foreach (string id in x.ArtistasIds) if (string.Equals(id, idArtista, StringComparison.Ordinal)) return true;
            string ca = Form1.RocolaOsSpClaveArtista(artista);
            if (ca.Length == 0) return true;
            HashSet<string> suyas = new HashSet<string>(StringComparer.Ordinal) { ca };
            foreach (string parte in (artista ?? "").Split(SeparaArtistas, StringSplitOptions.RemoveEmptyEntries)) { string k = Form1.RocolaOsSpClaveArtista(parte); if (k.Length > 0) suyas.Add(k); }
            suyas.Add(Form1.RocolaOsSpClaveArtista(ConY(artista)));
            string[] nombres = x.ArtistasSueltos ?? (x.Artista ?? "").Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string n in nombres)
            {
                if (suyas.Contains(Form1.RocolaOsSpClaveArtista(n))) return true;
                string y = ConY(n);
                if (suyas.Contains(Form1.RocolaOsSpClaveArtista(y))) return true;
                foreach (string g in ConSuGrupo) { int k = y.IndexOf(g, StringComparison.OrdinalIgnoreCase); if (k > 0 && suyas.Contains(Form1.RocolaOsSpClaveArtista(y.Substring(0, k)))) return true; }
            }
            string todos = Form1.RocolaOsSpClaveArtista(x.Artista);
            return todos.Length > 0 && suyas.Contains(todos);
        }
        private static RocolaOsSpotifyCatalogoCancion LeeCancion(JsonElement t, RocolaOsSpotifyCatalogoDisco disco)
        {
            if (t.ValueKind != JsonValueKind.Object || !SePuede(t)) return null;
            string id = Texto(t, "id");
            if (string.IsNullOrEmpty(id)) return null;
            RocolaOsSpotifyCatalogoCancion c = new RocolaOsSpotifyCatalogoCancion
            {
                Id = id, Uri = Texto(t, "uri") ?? ("spotify:track:" + id), Titulo = Texto(t, "name") ?? "", Artista = Artistas(t),
                DuracionMs = Entero(t, "duration_ms"), Numero = Entero(t, "track_number"), ArtistaIds = IdsArtistas(t), Explicita = RocolaOsSpotifyExplicitas.DeJson(t),
            };
            JsonElement al;
            if (t.TryGetProperty("album", out al) && al.ValueKind == JsonValueKind.Object)
            { c.Disco = Texto(al, "name") ?? ""; c.DiscoId = Texto(al, "id"); c.DiscoUri = Texto(al, "uri"); c.PortadaUrl = Portada(al); }
            else if (disco != null) { c.Disco = disco.Nombre; c.DiscoId = disco.Id; c.DiscoUri = disco.Uri; c.PortadaUrl = disco.PortadaUrl; }
            if (!c.Uri.StartsWith("spotify:track:", StringComparison.Ordinal)) return null;
            return c;
        }
        private static void LeeCancionesDeDisco(JsonElement paginas, RocolaOsSpotifyCatalogoDisco disco)
        {
            JsonElement items;
            if (!paginas.TryGetProperty("items", out items) || items.ValueKind != JsonValueKind.Array) return;
            foreach (JsonElement t in items.EnumerateArray()) { RocolaOsSpotifyCatalogoCancion c = LeeCancion(t, disco); if (c != null) disco.Canciones.Add(c); }
        }
        // las paginas de me/tracks y de las listas: cada renglon trae la cancion en «track» (me/tracks) o «item» (listas, desde 02-2026)
        private static void LeeItems(JsonElement raiz, List<RocolaOsSpotifyCatalogoCancion> l)
        {
            JsonElement items;
            if (!raiz.TryGetProperty("items", out items) || items.ValueKind != JsonValueKind.Array) return;
            int n = 0;
            foreach (JsonElement it in items.EnumerateArray())
            {
                if (it.ValueKind != JsonValueKind.Object) continue;
                JsonElement t;
                if (!it.TryGetProperty("track", out t) && !it.TryGetProperty("item", out t)) continue;
                RocolaOsSpotifyCatalogoCancion c = LeeCancion(t, null);
                if (c == null) continue;
                c.Numero = ++n;
                l.Add(c);
            }
        }
        private static RocolaOsSpotifyCatalogoBusqueda LeeBusqueda(string consulta, JsonElement r)
        {
            RocolaOsSpotifyCatalogoBusqueda b = new RocolaOsSpotifyCatalogoBusqueda { Consulta = consulta };
            JsonElement s, items;
            if (r.TryGetProperty("tracks", out s) && s.ValueKind == JsonValueKind.Object && s.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
                foreach (JsonElement t in items.EnumerateArray()) { RocolaOsSpotifyCatalogoCancion c = LeeCancion(t, null); if (c != null) b.Canciones.Add(c); }
            if (r.TryGetProperty("albums", out s) && s.ValueKind == JsonValueKind.Object && s.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
                foreach (JsonElement a in items.EnumerateArray()) { if (a.ValueKind != JsonValueKind.Object) continue; RocolaOsSpotifyCatalogoDisco d = LeeDisco(a, null); if (d != null) b.Discos.Add(d); }
            if (r.TryGetProperty("artists", out s) && s.ValueKind == JsonValueKind.Object && s.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
                foreach (JsonElement a in items.EnumerateArray())
                {
                    if (a.ValueKind != JsonValueKind.Object) continue;
                    string id = Texto(a, "id");
                    if (string.IsNullOrEmpty(id)) continue;
                    b.Artistas.Add(new RocolaOsSpotifyCatalogoArtista { Id = id, Uri = Texto(a, "uri"), Nombre = Texto(a, "name") ?? "", PortadaUrl = Portada(a) });
                }
            return b;
        }

        // ---------- el estado (/run/rocola-xp/spotify/catalogo: sin secretos) ----------
        private static long estadoEscrito = long.MinValue / 2;
        private static volatile bool estadoPedido;
        private static readonly object cerrojoEstado = new object();
        // desde el hilo de la pantalla: lo escribe el hilo del catalogo (nada de archivos en la pantalla)
        internal static void PideEstado() { estadoPedido = true; Despierta(); }
        internal static void EscribeEstado()
        {
            lock (cerrojoEstado)
            try
            {
                long ahora = Environment.TickCount64;
                string texto = TextoEstado();
                string d = RocolaOs.Run("rocola-xp/spotify");
                Directory.CreateDirectory(d);
                string ruta = Path.Combine(d, "catalogo"), t = ruta + ".t";
                File.WriteAllText(t, texto);
                File.Move(t, ruta, true);
                estadoEscrito = ahora;
            }
            catch { }
        }
        // (27-11-2026) lo que se sabe de la API (clave=valor, sin secretos): el archivo de /run y Ctrl+F3 -> Spotify -> «Spotify, con detalle» (de memoria, sin leer el archivo)
        internal static string TextoEstado()
        {
            {
                long ahora = Environment.TickCount64;
                long hasta = Volatile.Read(ref frenaHastaMs);
                StringBuilder sb = new StringBuilder();
                sb.Append("api=").Append(Frena ? "frena" : SinRed ? frenoEstado : api).Append('\n');
                sb.Append("llave=").Append(HayLlave ? "si" : "no").Append('\n');
                sb.Append("cuenta=").Append(HayCuenta ? "si" : "no").Append('\n');
                sb.Append("peticiones=").Append(Peticiones.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("busquedas=").Append(Interlocked.Read(ref peticionesBusqueda).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("discos=").Append(Interlocked.Read(ref peticionesDisco).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("artistas=").Append(Interlocked.Read(ref peticionesArtista).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("paredes=").Append(Interlocked.Read(ref peticionesPared).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("atajos=").Append(Interlocked.Read(ref peticionesAtajos).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("busqueda_desde_tecla_ms=").Append(Interlocked.Read(ref ultimaBusquedaTeclaMs).ToString(CultureInfo.InvariantCulture)).Append('\n');   // (buscador nuevo) la ultima pregunta a Spotify: ms desde la ultima tecla (-1: ninguna)
                sb.Append("dejadas=").Append(Interlocked.Read(ref dejadas).ToString(CultureInfo.InvariantCulture)).Append('\n');   // (paginas que ya nadie miraba: sin peticion)
                sb.Append("busquedas_ahorradas_teclas=").Append(Interlocked.Read(ref ahorradasPorTeclaLenta).ToString(CultureInfo.InvariantCulture)).Append('\n');   // (2-12-2026, C12) preguntas a Spotify que la espera larga de quien teclea despacio se ahorro
                sb.Append("cuenta_peticiones=").Append(Interlocked.Read(ref peticionesCuenta).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("llaves=").Append(Interlocked.Read(ref peticionesLlave).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("frenadas=").Append(Interlocked.Read(ref frenadas).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("frena_s=").Append((hasta > ahora ? (hasta - ahora + 999) / 1000 : 0).ToString(CultureInfo.InvariantCulture)).Append(frenaRazon.Length > 0 && hasta > ahora ? " cuota" : "").Append('\n');
                sb.Append("fallos=").Append(Interlocked.Read(ref fallos).ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("ultimo_codigo=").Append(ultimoCodigo.ToString(CultureInfo.InvariantCulture)).Append('\n');
                // (revision de mejoras del 24-11-2026, A9) para el archivo de /run: cuantas peticiones a /v1 en la ultima hora, y la hora (UTC) del ultimo 429 y del ultimo exito
                sb.Append("peticiones_60min=").Append(PeticionesUltimaHora().ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("ultimo_429=").Append(Hora(Interlocked.Read(ref ultimo429Unix))).Append('\n');
                sb.Append("ultimo_exito=").Append(Hora(Interlocked.Read(ref ultimoExitoUnix))).Append('\n');
                sb.Append(RocolaOsSpotifyMemoria.TextoEstado());   // (27-11-2026) cache_*: la memoria en disco
                return sb.ToString();
            }
        }
    }
}
