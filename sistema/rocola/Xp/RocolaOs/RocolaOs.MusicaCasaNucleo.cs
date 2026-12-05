// ROCOLA OS (sistema-49, encargo TS): «MUSICA DESDE LA APP DE SPOTIFY», LO QUE PASA DENTRO DE LA ROCOLA (el hilo de Spotify). El interruptor
// vive en RocolaOs.MusicaCasa.cs (lo enciende solo un telefono enlazado, RocolaOs.Telefono*.cs). Con el interruptor APAGADO nada de esto actua:
// una cancion que Soloist toca sin que la rocola la pidiera es un NO PEDIDO y se pausa, como hasta hoy.
//
// ENCENDIDO: lo que el dueno pone desde la APP DE SPOTIFY en el aparato «Rocola» (Soloist) suena SIN creditos como una «puesta por la casa»:
//   1. NoPedido (RocolaOs.Spotify.cs) la ve (Soloist toca una cancion que ninguna pedida viva pidio) y, en vez de pausarla, se la OFRECE a la
//      pantalla (encargo «casa-oferta»): ella dice si entra (la rocola esta libre: nada pagado suena ni espera), si esta OCUPADA (algo pagado suena
//      o espera: la casa nunca corta lo pagado), si hay que ESPERAR (aun suena la cola de la casa anterior) o si el interruptor ya esta apagado.
//   2. ENTRA: la pantalla pone en la cola de XP un PlayItem de Spotify (como cualquier cancion de Spotify: nombre, portada, «Ahora suena», letra,
//      modo noche, volumen) SIN pasar por AddItem: ni credito, ni lo mas sonado, ni «no repetir la ultima». Su fuente de audio (la de siempre,
//      RocolaOs.SpotifyFuente.cs) la marca DeLaCasa: no manda play (Soloist ya la toca), NUNCA devuelve credito aunque se corte, y al acabar no
//      pausa a Soloist (la siguiente de la app se ofrecera sola).
//   3. OCUPADA: si Soloist toca algo de la casa mientras suena o espera algo PAGADO, se pausa al momento y se RECUERDA; cuando la cola pagada
//      acaba y el interruptor sigue encendido, la rocola devuelve la palabra a la app: «play» sin uri si Soloist sigue en esa cancion (en pausa),
//      o «play uri» de la recordada si Soloist cambio de contexto (despues de una pagada de Spotify; esta vuelve desde el principio).
//   4. APAGAR (desde la rocola o el telefono): la de la casa que suena se corta como un NO PEDIDO (pausa) y todo vuelve a ser como hoy (la cola
//      pagada sigue). Cada arranque del programa empieza apagado.
// Todo se apunta en la bitacora de Spotify como «casa: ...». SIN PROBAR con un Soloist de verdad (ver el informe del encargo).
using System;
using System.Threading;

namespace Rocola
{
    // LO QUE LA PANTALLA Y LA FUENTE COMPARTEN: cual es la cancion «de la casa»
    internal static class RocolaOsCasaReg
    {
        private static readonly object cerrojo = new object();
        private static string uriPendiente;        // la que acaba de aceptarse y cuya fuente aun no la toma
        private static volatile object item;       // el PlayItem de la casa que suena (la pantalla)
        internal static object Item { get { return item; } set { item = value; } }
        internal static bool EnPantalla { get { return item != null; } }   // suena una de la casa (la marquita)
        internal static bool Es(object it) { object x = item; return x != null && ReferenceEquals(x, it); }
        internal static void Prepara(string uri) { lock (cerrojo) uriPendiente = uri; }
        internal static void Olvida() { lock (cerrojo) uriPendiente = null; }
        // la fuente, en su primera lectura: ¿esta cancion es la de la casa? (se toma una sola vez)
        internal static bool Toma(string uri) { lock (cerrojo) { if (uriPendiente != null && uriPendiente == uri) { uriPendiente = null; return true; } return false; } }
    }

    internal static partial class RocolaOsSpotify
    {
        internal const int CasaAceptada = 1, CasaOcupada = 2, CasaEspera = 3, CasaApagada = 4;
        internal const int CasaVeredictoMs = 4000, CasaOfertaCadaMs = 500, CasaGuardadaMaxMs = 3600000, CasaLibreMs = 1500;
        // lo publica el latido de la pantalla: nada pagado suena ni espera (la casa puede hablar)
        internal static volatile bool CasaXpLibre = true;
        internal static long CasaXpLibreDesdeMs;
        private static int casaVeredicto;
        private static volatile string casaVeredictoUri;   // (revision 51, S3) de que uri es el veredicto (se escribe ANTES que el veredicto)
        private static string casaOfreceUri; private static long casaOfreceMs, casaOfertaMs;
        private static string casaGuardadaUri, casaGuardadaTitulo; private static long casaGuardadaMs;

        // el interruptor cambio (en el hilo de quien lo cambio): que el hilo de Spotify lo atienda ya
        internal static void CasaCambio() { despierta.Set(); }

        private static bool CasaHayPagadaViva()
        {
            foreach (RocolaOsSpotifyPeticion v in vivas)
                if (!v.DeLaCasa && (!v.Adelantada || v.Adoptada) &&   // (revision 51, S4) una adelantada que ya se adopto ES la pagada que suena o espera
                     Volatile.Read(ref v.Motivo) == 0 && Volatile.Read(ref v.Fase) != RocolaOsSpotifyPeticion.Acabada) return true;
            return false;
        }

        // CADA VUELTA DEL HILO (antes de NoPedido): el veredicto de la pantalla, lo apagado, la palabra de vuelta a la app y SuenaDeLaCasa
        private static void CasaVuelta(long ahora)
        {
            bool enc = RocolaOsMusicaCasa.Encendida;
            // 1. APAGADA: la de la casa que suene se corta (como un NO PEDIDO: pausa), y se olvida todo
            if (!enc)
            {
                foreach (RocolaOsSpotifyPeticion v in vivas)
                    if (v.DeLaCasa && Volatile.Read(ref v.Motivo) == 0 && Volatile.Read(ref v.Fase) != RocolaOsSpotifyPeticion.Acabada)
                    {
                        Apunta("casa: el interruptor se apago: se corta " + v.Uri + " (" + v.Titulo + "), como un NO PEDIDO: pausa");
                        Termina(v, RocolaOsSpotifyPeticion.Cortada);
                    }
                if (casaGuardadaUri != null) { Apunta("casa: el interruptor se apago: se olvida la recordada " + casaGuardadaUri); casaGuardadaUri = null; }
                casaOfreceUri = null; Interlocked.Exchange(ref casaVeredicto, 0);
                RocolaOsMusicaCasa.SuenaDeLaCasa = false;
                return;
            }
            // 2. EL VEREDICTO de la pantalla
            int ve = Interlocked.Exchange(ref casaVeredicto, 0);
            string veUri = casaVeredictoUri;
            // (revision 51, S3) un veredicto de otra uri (la app salto de Z a Z2 mientras la pantalla decidia) no vale para la que se ofrece ahora
            if (ve != 0 && casaOfreceUri != null && veUri != null && veUri != casaOfreceUri) { Apunta("casa: el veredicto era de " + veUri + " y se ofrece " + casaOfreceUri + ": no vale"); ve = 0; }
            if (ve != 0 && casaOfreceUri != null)
            {
                string u = casaOfreceUri;
                if (ve == CasaAceptada) { casaOfreceMs = ahora; Apunta("casa: la pantalla acepta " + u + ": entra como «puesta por la casa»"); }
                else if (ve == CasaOcupada)
                {
                    casaGuardadaUri = u; casaGuardadaTitulo = Estado.ItemNombre; casaGuardadaMs = ahora; casaOfreceUri = null;
                    if (CasaHayPagadaViva()) Apunta("casa: " + u + " llega con una pagada de Spotify en camino: no se pausa (se pausaria la pagada); se recuerda para despues");
                    else { Apunta("casa: algo pagado suena o espera: " + u + " se pausa y se recuerda (la casa nunca corta lo pagado)"); PausaNuestra(); }
                }
                else { casaOfreceUri = null; if (ve == CasaEspera) casaOfertaMs = ahora; }
            }
            // 3. LA PALABRA DE VUELTA A LA APP: lo pagado acabo
            if (casaGuardadaUri != null)
            {
                RocolaOsSpotifyEstado st = Estado;
                if (ahora - casaGuardadaMs > CasaGuardadaMaxMs) { Apunta("casa: la recordada " + casaGuardadaUri + " caduco (1 h): se olvida"); casaGuardadaUri = null; }
                else if (CasaXpLibre && CasaXpLibreDesdeMs != 0 && ahora - CasaXpLibreDesdeMs >= CasaLibreMs && st.Ws && st.Sesion && !CasaHayPagadaViva())
                {
                    string u = casaGuardadaUri; casaGuardadaUri = null;
                    pausaNuestra = false;
                    if (st.ItemUri == u && (st.Status == "paused" || st.Status == "idle")) { Apunta("casa: lo pagado acabo: la rocola devuelve la palabra a la app (play, sin uri, a «" + LimpiaTexto(casaGuardadaTitulo, 80) + "»)"); Manda(Orden("play")); }
                    else { ultimaActivacionMs = 0; Activa(ahora, "casa: devolver la palabra"); Apunta("casa: lo pagado acabo: Soloist cambio de contexto (toca «" + LimpiaTexto(st.ItemUri, 60) + "»): play uri de la recordada " + u + " (desde el principio)"); MandaPlay(u); }
                    casaOfreceUri = null; casaOfertaMs = ahora;
                }
            }
            // 4. SuenaDeLaCasa
            bool suena = false;
            foreach (RocolaOsSpotifyPeticion v in vivas) if (v.DeLaCasa && !v.Rematada && Volatile.Read(ref v.Fase) == RocolaOsSpotifyPeticion.Suena) { suena = true; break; }
            RocolaOsMusicaCasa.SuenaDeLaCasa = suena;
        }

        // LO QUE NoPedido HACE CON ALGO QUE NADIE PIDIO: true = la casa lo atendio (no se pausa)
        private static string casaApuntadaUri;
        private static bool CasaNoPedido(RocolaOsSpotifyEstado st, long ahora)
        {
            if (!RocolaOsMusicaCasa.Encendida) return false;
            string u = st.ItemUri;
            if (!EsUriDeCancion(u)) return false;   // (un episodio, un anuncio: como hoy)
            if (casaOfreceUri == u && ahora - casaOfreceMs < CasaVeredictoMs) return true;   // (la pantalla aun decide)
            if (ahora - casaOfertaMs < CasaOfertaCadaMs) return true;
            casaOfertaMs = ahora; casaOfreceUri = u; casaOfreceMs = ahora; Interlocked.Exchange(ref casaVeredicto, 0);
            RocolaOsSpotifyPista pi = new RocolaOsSpotifyPista { Uri = u, Titulo = st.ItemNombre ?? "", Artista = st.ItemArtista ?? "", Disco = st.ItemDisco ?? "", DuracionMs = st.ItemDuracionMs,
                PortadaUrl = string.IsNullOrEmpty(st.ItemPortada) ? null : st.ItemPortada };
            // (revision 52, B2) mientras XP no suelta la anterior la oferta se repite cada 500 ms: el renglon sale una vez por uri
            if (casaApuntadaUri != u) { casaApuntadaUri = u; Apunta("casa: Soloist toca «" + LimpiaTexto(u, 60) + "» (" + LimpiaTexto(pi.Titulo, 80) + " - " + LimpiaTexto(pi.Artista, 60) + ") desde la app: se ofrece a la rocola, sin pausar"); }
            if (!RocolaOs.Encarga("casa-oferta", delegate { Form1 r = RocolaOs.LaRocola; int vv = r != null ? r.RocolaOsCasaOferta(pi) : CasaEspera; casaVeredictoUri = pi.Uri; Interlocked.Exchange(ref casaVeredicto, vv); despierta.Set(); }))
            { casaOfreceUri = null; return false; }   // (la rocola sin ventana: como hoy, pausa)
            return true;
        }
        // en Termina, de lo que Soloist toco en lugar de una pagada: con el interruptor encendido se recuerda para devolverle la palabra
        private static void CasaRecuerda(RocolaOsSpotifyEstado st, long ahora)
        {
            if (!RocolaOsMusicaCasa.Encendida || !EsUriDeCancion(st.ItemUri)) return;
            casaGuardadaUri = st.ItemUri; casaGuardadaTitulo = st.ItemNombre; casaGuardadaMs = ahora;
            Apunta("casa: la app cambio de cancion en lugar de una pagada: se recuerda «" + LimpiaTexto(st.ItemUri, 60) + "» para cuando acabe lo pagado");
        }
        // Remata de una de la casa: true = ya se atendio (no pausar a Soloist: lo que siga es de la app y se ofrecera solo)
        private static bool CasaRemata(RocolaOsSpotifyPeticion p)
        {
            if (!RocolaOsMusicaCasa.Encendida) return false;
            return p.FinMotivo == RocolaOsSpotifyPeticion.Termino || p.FinMotivo == RocolaOsSpotifyPeticion.OtraCancion;
        }
    }
}
