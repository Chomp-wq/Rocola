// EL CATALOGO DE SPOTIFY EN LAS PANTALLAS DE XP (fase 11, grupo catalogo; FASE11_catalogo.md). Una parte de Form1: lo de Spotify se busca,
// se ve y se pide EN LA ROCOLA, con lo que XP ya dibuja (regla R8 del dueno del 14-11-2026: nada de estilos ni elementos nuevos, solo el
// contenido de Spotify metido en los elementos de XP):
//   - EL BUSCADOR: debajo de las primeras de XP, las canciones, discos y artistas de Spotify como resultados mas de la MISMA lista (un
//     SearchItem de XP: su tarjeta, su portada, su cubo). Elegir una cancion la pide por I6 (RocolaOsSpotifyPide, del nucleo); un disco lo
//     abre en la vista de disco de XP; un artista abre SU PARED (RocolaOs.SpotifyCatalogoParedes.cs, grupo paredes-buscador).
//   - LA PARED: una letra mas al final de la barra (U+266B, la nota doble del juego de simbolos de Windows XP, WGL4; la cabecera dice
//     «SPOTIFY»), con portadas de discos de Spotify: lo de la cuenta (si hay refresh_token: «Tus favoritas», tus discos y tus listas) y
//     los discos abiertos o pedidos en esta sesion. Abrir uno es la vista de disco de XP; PONER pide por I6.
//   - LAS PORTADAS se bajan a /run/rocola-xp/spotify/portadas/<id>.jpg al salir en pantalla (nunca al disco), y XP las lee como las suyas;
//     su miniatura tambien va a /run (gancho g43), no a rocola_miniaturas.
// Las de Spotify NO entran en la biblioteca de XP (albums, byLetter, searchIndex): son Album y Track de XP que viven aqui, con la carpeta
// «/::SPOTIFY::/...» y la ruta «spotify:track:ID» (la Uri de I6), y entran a XP solo por los ganchos g40-g50 y por I6.
//
// SIN EL MODO (spotify=0, o sin ROCOLA_OS) cada gancho devuelve lo de XP tal cual: ni letra, ni resultados, ni peticiones a la red.
// Las reglas de las partes de Form1 (PLAN_FASE11.md §2.2): nombres RocolaOs..., sin inicializadores de campo con efectos ni constructores
// estaticos que trabajen. Todo lo de aqui corre en el hilo de la pantalla (los ganchos y los encargos «RocolaOs:spotify_catalogo:...»); la
// red, en los hilos del cliente (RocolaOs.SpotifyCatalogoApi.cs) y de las portadas (abajo).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using SkiaSharp;

namespace Rocola
{
    // lo que se ensena de cada cancion en la lista del disco (el nombre que XP saca del archivo: «NN Titulo»), por su ruta «spotify:track:ID»
    internal static class RocolaOsSpotifyCatalogoNombres
    {
        internal static readonly Dictionary<string, string> PorRuta = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    public partial class Form1
    {
        internal const char RocolaOsSpotifyMarca = '♫';      // la letra de Spotify en la barra (WGL4: esta en las letras de XP)
        // la «carpeta» de un disco de Spotify (no existe): absoluta y sin palabras, porque XP adivina el genero de un disco por el nombre de
        // su carpeta y de la de encima (NombreDice, Form1.Biblioteca.cs); relativa, la de encima seria el directorio actual
        internal const string RocolaOsSpotifyCarpeta = "/::SPOTIFY::/";
        private const int RocolaOsSpotifyXpArriba = 8;            // cuantas de XP van antes de las de Spotify en el buscador
        private const int RocolaOsSpotifyRecientesMax = 40;

        // lo de Spotify que vive aqui (se crea al encender, la primera vez; null sin el modo)
        private Dictionary<string, Album> rocolaOsSpDiscos;                                   // por «tipo:id»
        private Dictionary<string, RocolaOsSpotifyCatalogoCancion> rocolaOsSpCanciones;       // por uri
        private Dictionary<Album, RocolaOsSpotifyCatalogoDisco> rocolaOsSpDeDisco;            // de que disco de Spotify es cada Album
        private Dictionary<Album, RocolaOsSpotifyCatalogoArtista> rocolaOsSpDeArtista;        // (los «discos» de los artistas del buscador)
        private List<Album> rocolaOsSpCuenta, rocolaOsSpRecientes, rocolaOsSpLetra;
        private List<SearchItem> rocolaOsSpXp;      // lo ultimo que dio XP en el buscador (para mezclar cuando llega lo de Spotify)
        private string rocolaOsSpConsulta;           // y su consulta (la clave)
        private string rocolaOsSpEscrito;            // (y tal cual se escribio: para la cuenta de XP)
        // (23-11-2026, «en el buscador cargan primero los locales y luego los de Spotify y se mueve todo») mientras se espera a Spotify se SIGUE
        // viendo lo de antes (lista y casilla) y todo cambia junto al llegar la respuesta, o a los 2 s, o si Spotify falla (g40)
        private const int RocolaOsSpEsperaMs = 2000;
        private bool rocolaOsSpEspera;               // hay lo local nuevo guardado sin mostrar
        private int rocolaOsSpGen;                   // cada g40 lo cambia: un reloj o una respuesta de otra consulta no hace nada
        private System.Threading.Timer rocolaOsSpReloj;
        private List<SearchItem> rocolaOsSpVisto;    // lo ultimo que se ENSENO en el buscador (lista, cuenta y consulta de la casilla)
        private int rocolaOsSpVistoCuenta;
        private string rocolaOsSpVistoConsulta;
        private bool rocolaOsSpCuentaPedida;
        private int rocolaOsSpAbriendo;              // el ultimo «abrir» pedido (si llega otro antes, el viejo no abre nada)
        private Album rocolaOsSpMirado;              // (g52) el disco de Spotify elegido en la pared, desde cuando, y los ya pedidos asi
        private int rocolaOsSpMiradoDesde;
        private Dictionary<Album, long> rocolaOsSpPedidoElegido;   // (g52, 6-12-2026) cuando se pidio por ultima vez cada disco que se quedo elegido

        // ---------- si va ----------
        // EL MODO SPOTIFY ENCENDIDO (la funcion «spotify» del nucleo, I3): sin ROCOLA_OS o con spotify=0, no (y no se crea nada)
        private bool RocolaOsSpotifyCatalogoVa
        {
            get
            {
                if (!RocolaOs.Activo || !RocolaOs.Encendida("spotify")) return false;
                if (rocolaOsSpDiscos == null) RocolaOsSpotifyCatalogoPrepara();
                return true;
            }
        }
        private void RocolaOsSpotifyCatalogoPrepara()
        {
            rocolaOsSpDiscos = new Dictionary<string, Album>(StringComparer.Ordinal);
            rocolaOsSpCanciones = new Dictionary<string, RocolaOsSpotifyCatalogoCancion>(StringComparer.Ordinal);
            rocolaOsSpDeDisco = new Dictionary<Album, RocolaOsSpotifyCatalogoDisco>();
            rocolaOsSpDeArtista = new Dictionary<Album, RocolaOsSpotifyCatalogoArtista>();
            rocolaOsSpCuenta = new List<Album>(); rocolaOsSpRecientes = new List<Album>(); rocolaOsSpLetra = new List<Album>();
            RocolaOs.Apunta("spotify_catalogo", "encendido: la API web con la app del dueno (" + (RocolaOsSpotifyCatalogoApi.HayLlave ? "con llave" : "SIN llave: " + RocolaOsSpotifyCatalogoApi.Archivo + " sin client_id o client_secret")
                + (RocolaOsSpotifyCatalogoApi.HayCuenta ? ", con la cuenta" : ", sin la cuenta") + ")");
            RocolaOsSpotifyCatalogoApi.LeePlazo();   // (2-12-2026, C8) el plazo de un 429 de antes de abrir, ANTES de la primera busqueda (un archivo chico de /run): sin el, esa primera ensenaba casillas que no se iban a llenar
            RocolaOsSpotifyCatalogoApi.PideEstado();   // (lo escribe el hilo del catalogo: en la pantalla, nada de archivos)
            RocolaOsSpotifyAprendeNombres.ArrancaDeDisco();   // (buscador nuevo, B8) lo que Spotify contesto los ultimos dias y esta en el disco, al diccionario (hilo de fondo, una vez)
        }
        private static bool RocolaOsEsSpotify(Album a) { return a != null && a.Folder != null && a.Folder.StartsWith(RocolaOsSpotifyCarpeta, StringComparison.Ordinal); }
        // (rapido-spotify) EN EL LATIDO DEL NUCLEO (cada segundo, en la pantalla): al abrirse el buscador, calentar la llave y las conexiones
        // (RocolaOsSpotifyCatalogoApi.Calienta: sin peticiones a la API). Sin el modo o sin la llave, nada.
        private bool rocolaOsSpBuscadorAntes;
        private void RocolaOsSpotifyCatalogoLatido()
        {
            bool abierto = searchOpen;
            if (abierto && !rocolaOsSpBuscadorAntes && RocolaOsSpotifyCatalogoVa && RocolaOsSpotifyCatalogoApi.HayLlave) RocolaOsSpotifyCatalogoApi.Calienta();
            if (RocolaOsSpotifyCatalogoVa) RocolaOsSpotifyCatalogoRecorta();   // (A8; la 53, A6: como mucho cada 10 min, abierto o no el buscador; Toca lo dice)
            if (!abierto && rocolaOsSpBuscadorAntes) RocolaOsSpotifyCatalogoPoda();   // (C9) a la hora de cerrarse el buscador tras estar abierto, y con su propio plazo de una hora
            rocolaOsSpBuscadorAntes = abierto;
            // (2-12-2026, C2 y C7) con el buscador CERRADO: lo pendiente no se pregunta (la busqueda que faltaba por salir gastaba cuota que nadie mira), una respuesta que llegue ya no
            // pisa nada (la consulta se olvida: si se reabre el buscador, o se elige un atajo, no salen resultados fantasma) y las casillas «Buscando en Spotify» no se quedan
            // puestas en la bandera (el atajo de despues decia «N resultados · y Spotify…»). Abierto, con un atajo puesto o sin nada escrito, las casillas tampoco tienen que seguir
            if (!abierto)
            {
                if (rocolaOsSpConsulta != null || rocolaOsSpReservando) { RocolaOsSpotifyCatalogoApi.OlvidaBusqueda(); rocolaOsSpConsulta = null; RocolaOsSpPonReservando(false); }
                rocolaOsSpTeclaUlt = int.MinValue;   // (C12) la proxima tecla es la primera del buscador: sin otra de la que medir el ritmo
            }
            else if (rocolaOsSpReservando && searchOverlay != null && (searchOverlay.ModoAtajo != null || string.IsNullOrEmpty(searchOverlay.Escrito))) RocolaOsSpPonReservando(false);
            RocolaOsSpotifyCatalogoMiraTarjeta(abierto);
            RocolaOsParedCasillasAlDiaSolo();   // (BUSCAR y AYUDA fuera de las paredes del buscador: RocolaOs.ParedLetrero.cs)
        }
        // (rapido-spotify) LA TARJETA DE SPOTIFY EN QUE SE QUEDA EL BUSCADOR (dos latidos seguidos en la misma: 1 a 2 s), como g52 en la pared: lo
        // que abriria PONER se pide ya, para que al pulsarlo se abra al momento. Un disco: sus canciones (1 peticion, la misma que haria al
        // abrirlo); un artista (tambien uno tuyo con su pared unida) o «Todos los discos de...»: la primera pagina de su pared (1 peticion de 10 y, si hay mas de 10,
        // la 2a: las mismas que al abrirla).
        // Lo contestado se queda en la memoria de la sesion como siempre (abrirlo despues: 0 peticiones). Para la cuota: solo lo que alguien esta
        // mirando, una tarjeta como mucho cada 3 s, cada una una vez, nada con 429 ni sin la llave.
        // (2-12-2026, C1) el freno de los discos que se quedan elegidos en una pared (g52): separacion y tope por pared abierta
        internal const int RocolaOsSpElegidoQuietoMs = 400, RocolaOsSpElegidoReintentoMs = 15000;
        internal static long RocolaOsSpElegidosPedidos;   // (las pruebas y el estado) cuantas veces se pidio un disco por quedarse elegido
        private SearchItem rocolaOsSpTarjetaMirada;
        private HashSet<Album> rocolaOsSpTarjetasAdelantadas;
        private long rocolaOsSpUltimoAdelantoMs = long.MinValue / 2;
        internal static long RocolaOsSpAdelantadas;
        // (revision) como mucho 3 tarjetas adelantadas cada vez que se abre el buscador (3 a 6 peticiones; abrir una lo pediria igual)
        private const int RocolaOsSpTopeAdelantos = 3;
        private int rocolaOsSpAdelantosBuscador;
        private void RocolaOsSpotifyCatalogoMiraTarjeta(bool abierto)
        {
            SearchItem it = null;
            if (abierto && searchOverlay != null && searchOverlay.FocusResults && rocolaOsSpDiscos != null)
            {
                List<SearchItem> r = searchOverlay.Results;
                int i = searchOverlay.SelResult;
                if (r != null && i >= 0 && i < r.Count) it = r[i];
            }
            // (revision) al cerrarse el buscador se olvida lo adelantado (sin crecer toda la sesion) y vuelve el tope de lo que se adelanta
            if (!abierto && rocolaOsSpTarjetasAdelantadas != null && rocolaOsSpTarjetasAdelantadas.Count > 0) { rocolaOsSpTarjetasAdelantadas.Clear(); rocolaOsSpAdelantosBuscador = 0; }
            if (it == null || !ReferenceEquals(it, rocolaOsSpTarjetaMirada)) { rocolaOsSpTarjetaMirada = it; return; }
            if (rocolaOsSpAdelantosBuscador >= RocolaOsSpTopeAdelantos) return;   // (revision: la cuota; quien baja despacio por la lista no gasta mas)
            Album a = it.AlbumRef;
            string unida = RocolaOsSpotifyUnidaId(it);   // (23-11-2026) tu artista que Spotify tambien tiene: la primera pagina de su pared unida
            // (15-12-2026, encargo DORADO) tu artista sin unida apuntada: se pide YA su id de Spotify por su nombre (1 peticion; luego de memoria), para que al elegirla casi siempre ya este la unida
            if (unida == null && it.Kind == 0 && !RocolaOsEsSpotify(a) && RocolaOsSpotifyCatalogoVa && !RocolaOsSpotifyCatalogoApi.SinRed && RocolaOsSpotifyTuyos().Contains(MotorBusqueda.Normaliza(it.Display ?? ""))) { RocolaOsSpotifyArtistaIdPide(it, false); return; }
            if ((!RocolaOsEsSpotify(a) && unida == null) || !RocolaOsSpotifyCatalogoVa || RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.SinRed || !RocolaOsSpotifyCatalogoApi.HayLlave) return;
            if (rocolaOsSpTarjetasAdelantadas == null) rocolaOsSpTarjetasAdelantadas = new HashSet<Album>();
            if (rocolaOsSpTarjetasAdelantadas.Contains(a)) return;
            long ahora = Environment.TickCount64;
            if (ahora - rocolaOsSpUltimoAdelantoMs < 3000) return;
            RocolaOsSpotifyCatalogoDisco d;
            RocolaOsSpotifyCatalogoArtista ar;
            RocolaOsSpotifyParedQue q;
            if (unida != null)
            {
                if (RocolaOsSpotifyCatalogoAdelantaPared(RocolaOsSpotifyCatalogoApi.ParedArtista, unida, () => ReferenceEquals(Volatile.Read(ref rocolaOsSpTarjetaMirada), it)))
                { rocolaOsSpTarjetasAdelantadas.Add(a); rocolaOsSpUltimoAdelantoMs = ahora; RocolaOsSpAdelantadas++; rocolaOsSpAdelantosBuscador++; }
            }
            else if (it.Kind == 1 && rocolaOsSpDeDisco.TryGetValue(a, out d) && d.Tipo == "album" && d.Canciones == null && a.Tracks.Count == 0)
            {
                rocolaOsSpTarjetasAdelantadas.Add(a); rocolaOsSpUltimoAdelantoMs = ahora; RocolaOsSpAdelantadas++; rocolaOsSpAdelantosBuscador++;
                RocolaOsSpotifyCatalogoApi.AbreDisco(d.Id, delegate (object r, string error)
                {
                    RocolaOs.Encarga("spotify_catalogo:adelanto", delegate
                    {
                        if (error == RocolaOsSpotifyCatalogoApi.Dejada) { rocolaOsSpTarjetasAdelantadas.Remove(a); if (rocolaOsSpAdelantosBuscador > 0) rocolaOsSpAdelantosBuscador--; return; }   // (la 53, A2) el cursor se fue: ni red ni tope gastado
                        RocolaOsSpotifyCatalogoLlegoPrevisto(a, r as RocolaOsSpotifyCatalogoDisco);
                    });
                }, delegate { return ReferenceEquals(Volatile.Read(ref rocolaOsSpTarjetaMirada), it); }, RocolaOsSpotifyCatalogoApi.NivelFondo);
            }
            else if (rocolaOsSpParedDe != null && rocolaOsSpParedDe.TryGetValue(a, out q) && !string.IsNullOrEmpty(q.De))
            {   // «Todos los discos de «lo escrito»»
                if (RocolaOsSpotifyCatalogoAdelantaPared(q.Tipo == "todos" ? RocolaOsSpotifyCatalogoApi.ParedTodos : RocolaOsSpotifyCatalogoApi.ParedArtista, q.De, () => ReferenceEquals(Volatile.Read(ref rocolaOsSpTarjetaMirada), it)))
                { rocolaOsSpTarjetasAdelantadas.Add(a); rocolaOsSpUltimoAdelantoMs = ahora; RocolaOsSpAdelantadas++; rocolaOsSpAdelantosBuscador++; }
            }
            else if (it.Kind == 0 && rocolaOsSpDeArtista.TryGetValue(a, out ar) && !string.IsNullOrEmpty(ar.Id))
            {
                if (RocolaOsSpotifyCatalogoAdelantaPared(RocolaOsSpotifyCatalogoApi.ParedArtista, ar.Id, () => ReferenceEquals(Volatile.Read(ref rocolaOsSpTarjetaMirada), it)))
                { rocolaOsSpTarjetasAdelantadas.Add(a); rocolaOsSpUltimoAdelantoMs = ahora; RocolaOsSpAdelantadas++; rocolaOsSpAdelantosBuscador++; }
            }
        }
        // la primera pagina de una pared del buscador: su 1er bloque de 10 y, si hay mas, el 2o (las 18 casillas de su primera pagina). La respuesta
        // se queda en la memoria del cliente (al abrirla, PaginaYa: 0 peticiones); nada que hacer en la pantalla. false = ya estaba
        private static bool RocolaOsSpotifyCatalogoAdelantaPared(string tipo, string de, Func<bool> sigue = null)
        {
            if (RocolaOsSpotifyCatalogoApi.PaginaYa(tipo, de, 0) != null) return false;
            RocolaOsSpotifyCatalogoApi.PidePagina(tipo, de, 0, delegate (object r, string error)
            {
                RocolaOsSpotifyCatalogoPagina pg = r as RocolaOsSpotifyCatalogoPagina;
                if (pg != null && pg.Total > RocolaOsSpotifyCatalogoApi.PorPaginaPared && pg.Crudos > 0 && !RocolaOsSpotifyCatalogoApi.Frena)
                    RocolaOsSpotifyCatalogoApi.PidePagina(tipo, de, RocolaOsSpotifyCatalogoApi.PorPaginaPared, null, sigue, RocolaOsSpotifyCatalogoApi.NivelFondo);
            }, sigue, RocolaOsSpotifyCatalogoApi.NivelFondo);
            return true;
        }
        private static bool RocolaOsEsSpotify(Track t) { return t != null && t.Path != null && t.Path.StartsWith("spotify:track:", StringComparison.Ordinal); }

        // ================================================================= los ganchos =================================================

        // g40 (Form1.Biblioteca.cs, RecomputeResults: «searchOverlay.Results = res;»): LO DE SPOTIFY EN EL BUSCADOR. Sin el modo, res tal cual.
        // Con el, las de XP siguen igual y en su orden; despues de las primeras 8, lo de Spotify de esa consulta (si ya se tiene: si no, se
        // pide a los 300 ms y se mete al llegar, con la misma consulta) y luego el resto de XP. Con menos de 3 letras no se pregunta (cuota).
        private List<SearchItem> RocolaOsSpotifyCatalogoResultados(string consulta, List<SearchItem> res)
        {
            if (!RocolaOsSpotifyCatalogoVa) return res;
            // (buscador nuevo, 1-12-2026) con el motor nuevo mandando: lo del disco al instante, Spotify a los 400 ms y ya corregido, casillas reservadas y un solo
            // orden (RocolaOs.BuscadorEspera.cs). Si no manda (apagado, o su indice aun no esta listo), todo lo de abajo, como antes
            if (RocolaOsSpBuscadorNuevoManda()) return RocolaOsSpotifyResultados2(consulta, res);
            rocolaOsSpNuevo = false; RocolaOsSpPonReservando(false);
            string q = RocolaOsSpotifyCatalogoClave(consulta);
            rocolaOsSpXp = res; rocolaOsSpConsulta = q; rocolaOsSpEscrito = consulta;
            rocolaOsSpEspera = false; rocolaOsSpGen++;
            if (rocolaOsSpReloj != null) { try { rocolaOsSpReloj.Dispose(); } catch { } rocolaOsSpReloj = null; }
            if (q.Length < 3 || !RocolaOsSpotifyCatalogoApi.HayLlave) { RocolaOsSpotifyCatalogoApi.OlvidaBusqueda(); return RocolaOsSpotifyCatalogoVisto(res, consulta); }
            RocolaOsSpotifyCatalogoBusqueda b = RocolaOsSpotifyCatalogoApi.BuscaYa(q);
            if (b != null)
            {
                // (revision del asistente) lo contestado de memoria (lo mismo escrito otra vez, o AL VOLVER de una pared o de un disco) tambien
                // cuenta en la casilla: XP acaba de poner solo los suyos y, con todo de Spotify, decia «Sin resultados» encima de las tarjetas
                List<SearchItem> m = RocolaOsSpotifyCatalogoMezcla(res, b);
                CuentaResultados(consulta, (lastMatches != null ? lastMatches.Count : 0) + rocolaOsLetrasMetidas + m.Count - res.Count);   // (letras: + las de la letra que g114 metio en res)
                return RocolaOsSpotifyCatalogoVisto(m, consulta);
            }
            RocolaOsSpotifyCatalogoApi.Busca(q, delegate (object r, string error)
            {
                RocolaOs.Encarga("spotify_catalogo:resultados", delegate { RocolaOsSpotifyCatalogoLlegoBusqueda(q, r as RocolaOsSpotifyCatalogoBusqueda, error); });
            }, sigue: delegate { return searchOpen; });   // (2-12-2026, C7) con el buscador cerrado ya no se pregunta
            // (23-11-2026, «saldra cargando... y un anillo de carga») con el buscador de portadas la espera NO ensena lo de antes: una lista vacia, el
            // anillo y «Buscando…» en la casilla (RocolaOs.BuscadorCargando.cs); con el otro buscador, lo de antes como siempre
            bool anillo = searchOverlay.Nuevo;
            if (RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.SinRed || (!anillo && (rocolaOsSpVisto == null || !object.ReferenceEquals(searchOverlay.Results, rocolaOsSpVisto))))
                return RocolaOsSpotifyCatalogoVisto(res, consulta);   // (sin tope que esperar, o nada de antes que seguir ensenando: lo local ya)
            // lo local nuevo espera a Spotify: se sigue viendo lo de antes (y su cuenta, que XP ya cambio) hasta que llegue o pasen 2 s
            rocolaOsSpEspera = true;
            if (!anillo) CuentaResultados(rocolaOsSpVistoConsulta, rocolaOsSpVistoCuenta);
            int gen = rocolaOsSpGen;
            rocolaOsSpReloj = new System.Threading.Timer(delegate
            {
                RocolaOs.Encarga("spotify_catalogo:espera", delegate { RocolaOsSpotifyCatalogoSueltaLocal(gen); });
            }, null, RocolaOsSpEsperaMs, System.Threading.Timeout.Infinite);
            return anillo ? searchOverlay.RocolaOsListaEspera() : rocolaOsSpVisto;
        }
        // lo que se ensena ahora en el buscador (para seguir ensenandolo mientras se espera a Spotify)
        private List<SearchItem> RocolaOsSpotifyCatalogoVisto(List<SearchItem> lista, string consulta)
        {
            rocolaOsSpVisto = lista; rocolaOsSpVistoConsulta = consulta;
            rocolaOsSpVistoCuenta = searchOverlay != null ? searchOverlay.TotalResultados : 0;   // (la cuenta ya puesta por XP; la de lo mezclado se pone antes de llamar)
            return lista;
        }
        // pasaron los 2 s (o Spotify fallo): lo local nuevo solo; si Spotify llega despues, se mezcla como siempre
        private void RocolaOsSpotifyCatalogoSueltaLocal(int gen)
        {
            if (!rocolaOsSpEspera || gen != rocolaOsSpGen) return;
            rocolaOsSpEspera = false;
            if (!searchOpen || rocolaOsSpXp == null) return;
            if (searchOverlay == null || string.IsNullOrEmpty(searchOverlay.Escrito) || searchOverlay.ModoAtajo != null) return;   // (2-12-2026, C2) un atajo o el buscador vacio: no se les pisa la lista
            RocolaOsSpotifyCatalogoPoneResultados(rocolaOsSpXp, (lastMatches != null ? lastMatches.Count : 0) + rocolaOsLetrasMetidas);
        }
        // cambia la lista del buscador sin perder la tarjeta elegida si alguien andaba entre los resultados
        private void RocolaOsSpotifyCatalogoPoneResultados(List<SearchItem> m, int cuenta)
        {
            List<SearchItem> antes = searchOverlay.Results;
            if (searchOverlay.FocusResults && antes != null && searchOverlay.SelResult >= 0 && searchOverlay.SelResult < antes.Count)
            {
                int n = m.IndexOf(antes[searchOverlay.SelResult]);
                if (n >= 0) searchOverlay.SelResult = n;
                else if (searchOverlay.SelResult >= m.Count) searchOverlay.SelResult = Math.Max(0, m.Count - 1);   // (una casilla reservada que se fue: en su sitio queda lo que llego, o lo ultimo si ya no hay tantas)
            }
            searchOverlay.Results = m;
            CuentaResultados(rocolaOsSpEscrito, cuenta);
            rocolaOsSpVisto = m; rocolaOsSpVistoConsulta = rocolaOsSpEscrito; rocolaOsSpVistoCuenta = cuenta;
            searchOverlay.DatosVer++;   // (la cache de las tarjetas se rehace: la consulta es la misma)
            searchOverlay.Invalidate();
        }
        internal static string RocolaOsSpotifyCatalogoClave(string consulta)
        {
            if (consulta == null) return "";
            StringBuilder sb = new StringBuilder(consulta.Length);
            bool espacio = false;
            foreach (char ch in consulta.Trim())
            {
                if (char.IsWhiteSpace(ch)) { espacio = true; continue; }
                if (espacio && sb.Length > 0) sb.Append(' ');
                espacio = false;
                sb.Append(char.ToLowerInvariant(ch));
            }
            return sb.ToString();
        }
        private void RocolaOsSpotifyCatalogoLlegoBusqueda(string q, RocolaOsSpotifyCatalogoBusqueda b, string error)
        {
            if (rocolaOsSpNuevo)   // (buscador nuevo: RocolaOs.BuscadorEspera.cs) las casillas reservadas se llenan, o se van si Spotify fallo
            {
                if (b == null && error != null && error != "sin_llave" && error != RocolaOsSpotifyCatalogoApi.ErrorSinRedEspera && error != RocolaOsSpotifyCatalogoApi.Dejada) RocolaOsSpotifyCatalogoApi.ApuntaCallado("busqueda sin respuesta: " + error);
                RocolaOsSpLlego2(q, b, error);
                return;
            }
            if (b == null)
            {
                // (sin red, la API caida o frenando, esto saldria en cada cosa escrita: el mismo renglon, una vez cada 10 minutos)
                if (error != null && error != "sin_llave" && error != RocolaOsSpotifyCatalogoApi.ErrorSinRedEspera && error != RocolaOsSpotifyCatalogoApi.Dejada) RocolaOsSpotifyCatalogoApi.ApuntaCallado("busqueda sin respuesta: " + error);   // (A3: la espera de «sin red» ya se apunto con su primer fallo)
                if (rocolaOsSpConsulta == q) RocolaOsSpotifyCatalogoSueltaLocal(rocolaOsSpGen);   // (23-11-2026) fallo: lo local ya, sin esperar los 2 s
                return;
            }
            if (!searchOpen || rocolaOsSpConsulta != q || rocolaOsSpXp == null) return;   // ya se escribio otra cosa (o se cerro)
            // (2-12-2026, C2) ni con un atajo puesto («Lo mas pedido hoy»...: no pasa por RecomputeResults, la consulta sigue siendo la de antes) ni con el buscador vacio
            // (cerrado y vuelto a abrir): lo que llega tarde no pisa la lista de otra cosa
            if (searchOverlay == null || string.IsNullOrEmpty(searchOverlay.Escrito) || searchOverlay.ModoAtajo != null) { rocolaOsSpEspera = false; return; }
            rocolaOsSpEspera = false;
            List<SearchItem> m = RocolaOsSpotifyCatalogoMezcla(rocolaOsSpXp, b);
            // quien ya andaba entre los resultados no pierde su sitio: lo de Spotify entra debajo de las primeras de XP
            RocolaOsSpotifyCatalogoPoneResultados(m, (lastMatches != null ? lastMatches.Count : 0) + rocolaOsLetrasMetidas + m.Count - rocolaOsSpXp.Count);   // (la casilla dice cuantos hay, con los de Spotify)
            RocolaOsSpotifyCatalogoApi.PideEstado();
        }
        // (27-11-2026, «sin repetidas en el buscador») ¿la cancion de Spotify es la MISMA GRABACION de alguna TUYA que XP ya puso en los resultados?
        // Entonces sale una sola vez, la tuya. La misma idea que el «no repetir» de la cola (RocolaOs.SpotifyRepetida.cs): la pareja de la sustitucion
        // invisible, o titulo base, marcas de version, artista principal y duracion a 3 s. Solo se miran las tuyas que ya estan en la lista de XP.
        private bool RocolaOsSpotifyYaEstaEnLocal(List<SearchItem> xp, RocolaOsSpotifyCatalogoCancion c)
        {
            foreach (SearchItem it in xp)
            {
                if (it == null || it.Kind != 2 || it.TrackRef == null || it.TrackRef.Path == null || it.TrackRef.Path.StartsWith("spotify:", StringComparison.Ordinal)) continue;
                Track local = it.TrackRef;
                RocolaOsCalidad.Pareja par;
                if (RocolaOsCalidad.Pares.TryGetValue(local.Path, out par) && par != null && par.Id != null)
                {
                    if (string.Equals(par.Uri, c.Uri, StringComparison.Ordinal)) { if (par.Verif >= 0) return true; continue; }   // su pareja (salvo medida de que es otra grabacion)
                    if (par.Verif < 0) continue;
                }
                // (un MP3 sin etiquetas se llama como su archivo, «02 Cancion 2»: sin el numero de pista del principio, si el de Spotify no lo trae)
                // (la 53, B16: la misma cuenta, con lo normalizado de cada nombre recordado durante la busqueda: RocolaOs.SpotifyMezclaMemo.cs)
                string t = local.Title ?? "", titulo = local.Title;
                int k = 0;
                while (k < t.Length && char.IsDigit(t[k])) k++;
                if (k > 0 && k <= 3 && k < t.Length && (t[k] == ' ' || t[k] == '.' || t[k] == '-') && !(c.Titulo ?? "").StartsWith(t.Substring(0, k), StringComparison.Ordinal))
                {
                    while (k < t.Length && (t[k] == ' ' || t[k] == '.' || t[k] == '-')) k++;
                    titulo = t.Substring(k);
                }
                if (RocolaOsMismaPorDatosMemo(local.Path, titulo, local.Artist, c.Titulo ?? "", c.Artista ?? "", c.DuracionMs)) return true;
            }
            return false;
        }
        private List<SearchItem> RocolaOsSpotifyCatalogoMezcla(List<SearchItem> xp, RocolaOsSpotifyCatalogoBusqueda b)
        {
            List<SearchItem> artistas;
            RocolaOsSpotifyParedesArtistas(b, out artistas);   // (RocolaOs.SpotifyCatalogoParedes.cs; tus artistas que Spotify tambien tiene: su pared unida, sin otra tarjeta)
            List<SearchItem> sp = new List<SearchItem>();
            // (letras, revision) las de Spotify que ya van en la lista (las tarjetas de Genius, g114): no otra vez
            HashSet<string> yaVan = null;
            foreach (SearchItem it in xp)
                if (it != null && it.Kind == 2 && it.TrackRef != null && it.TrackRef.Path != null && it.TrackRef.Path.StartsWith("spotify:", StringComparison.Ordinal))
                    (yaVan ?? (yaVan = new HashSet<string>(StringComparer.Ordinal))).Add(it.TrackRef.Path);
            int n = 0, repetidas = 0, ocultas = 0; StringBuilder nombresRep = new StringBuilder();
            bool sinExp = RocolaOsSpotifyExplicitas.Encendida;   // (2-12-2026, S2) «Ocultar las canciones explicitas de Spotify»
            foreach (RocolaOsSpotifyCatalogoCancion c in b.Canciones)
            {
                if (n >= 8) break;
                if (c != null && RocolaOsSpotifyExplicitas.Oculta(c, sinExp)) { ocultas++; continue; }   // (se salta antes de contar: entra la siguiente de la lista de siempre)
                if (yaVan != null && c != null && c.Uri != null && yaVan.Contains(c.Uri)) continue;
                if (c != null && RocolaOsSpotifyYaEstaEnLocal(xp, c)) { repetidas++; if (nombresRep.Length < 300) nombresRep.Append(nombresRep.Length > 0 ? ", " : "").Append('«').Append(c.Titulo).Append("» de ").Append(c.Artista); continue; }   // (27-11-2026) la misma grabacion ya sale, la tuya: una sola vez
                Album a = RocolaOsSpotifyCatalogoDiscoDe(c);
                Track t = RocolaOsSpotifyCatalogoPista(c);
                sp.Add(new SearchItem { Kind = 2, Display = (c.Artista.Length > 0 ? c.Artista + " - " : "") + c.Titulo, Key = "", AlbumRef = a, TrackRef = t });
                n++;
            }
            // (la 53, A8) una vez por consulta: se volvia a apuntar en cada tecla que mezclaba otra vez la misma respuesta y se comia la bitacora (RocolaOs.Memoria.cs, UnaVez)
            if (repetidas > 0 && RocolaOsMemoria.UnaVez("sp_repetidas", b.Consulta, nombresRep.ToString())) RocolaOs.Apunta("spotify_catalogo", "buscador: " + repetidas.ToString(CultureInfo.InvariantCulture) + " cancion(es) de Spotify no salen: " + nombresRep + " (ya estan en tu musica)");
            if (ocultas > 0 && RocolaOsMemoria.UnaVez("sp_ocultas", b.Consulta, ocultas.ToString(CultureInfo.InvariantCulture))) RocolaOs.Apunta("spotify_catalogo", "buscador: " + ocultas.ToString(CultureInfo.InvariantCulture) + " cancion(es) de Spotify no salen (explicitas o sin saber si lo son)");
            n = 0;
            foreach (RocolaOsSpotifyCatalogoDisco d in b.Discos)
            {
                if (n >= 3) break;
                Album a = RocolaOsSpotifyCatalogoAlbum(d);
                sp.Add(new SearchItem { Kind = 1, Display = (d.Artista.Length > 0 ? d.Artista + " - " : "") + d.Nombre, Key = "", AlbumRef = a });
                n++;
            }
            // (paredes) al final de los discos de Spotify, «Todos los discos de «lo escrito»»: la pared con todos los de la busqueda
            SearchItem todos = RocolaOsSpotifyParedesTodosTarjeta(b);
            if (todos != null) sp.Add(todos);
            // LOS ARTISTAS (pedido del dueno del 7-11-2026): los de Spotify que NO estan en la rocola, justo despues de tus artistas que salgan
            // primero (si no hay, arriba). (23-11-2026) Ya no sale «ARTISTA · mas en Spotify» detras de tu tarjeta: tu tarjeta abre la pared unida
            int lideres = 0;
            while (lideres < xp.Count && xp[lideres] != null && xp[lideres].Kind == 0) lideres++;
            List<SearchItem> m = new List<SearchItem>(xp.Count + sp.Count + artistas.Count);
            int arriba = Math.Min(RocolaOsSpotifyXpArriba, xp.Count);
            if (lideres == 0) m.AddRange(artistas);
            for (int i = 0; i < xp.Count; i++)
            {
                SearchItem it = xp[i];
                m.Add(it);
                if (i == lideres - 1) m.AddRange(artistas);
                if (i == arriba - 1) m.AddRange(sp);
            }
            if (arriba == 0) m.AddRange(sp);
            return m;
        }

        // g41 (Form1.Biblioteca.cs, ChooseSearchResult: «if (it == null) return;»): ELEGIR UN RESULTADO DE SPOTIFY. true = ya lo atendio.
        private bool RocolaOsSpotifyCatalogoElige(SearchItem it)
        {
            // (23-11-2026, el dueno: «siempre si se escoge la opcion de artista o album en el buscador, se abra ya sea una pared de discos
            // temporal, o el disco dentro del buscador») un artista tuyo: SIEMPRE una pared del buscador (la unida si Spotify lo tiene, si no
            // solo con tus discos); un disco tuyo: dentro del buscador (REGRESAR vuelve a el). Nunca la pared de verdad.
            if (RocolaOsEsEspera(it)) return true;   // (buscador nuevo) una casilla «Buscando en Spotify» no hace nada al pulsarla
            // (4-12-2026, SV) con Spotify no disponible, una de Spotify solo avisa (no toma el turno, no abre nada ni cobra): sus tarjetas estan tenues y las flechas las saltan
            if (it != null && RocolaOs.Activo && RocolaOsEsSpotifyItem(it) && !RocolaOsSpDisp.Disponible) { RocolaOsSpotifyCatalogoAviso(RocolaOsSpDisp.AvisoCorto); return true; }
            if (it != null && (RocolaOsSpotifyArtistaTuyoElige(it) || RocolaOsSpotifyDiscoTuyoElige(it))) return true;
            if (it == null || !RocolaOsEsSpotify(it.AlbumRef) || !RocolaOsSpotifyCatalogoVa) return false;
            MarkSearchActivity();
            if (it.Kind == 2 && it.TrackRef != null) { RocolaOsSpotifyCatalogoPide(it.TrackRef, it.AlbumRef); return true; }   // (no cierra el buscador: como XP)
            if (RocolaOsSpotifyParedesElige(it)) return true;   // un artista o «Todos los discos de...»: su pared del buscador
            if (it.Kind == 1) { RocolaOsSpotifyCatalogoAbre(it.AlbumRef, true); return true; }
            return true;
        }

        // g42 (Form1.cs, AddSong: «if (t == null) return;»): PONER en un disco de Spotify (o «Tus favoritas»). true = ya lo atendio.
        private bool RocolaOsSpotifyCatalogoPone(Track t, Album disco)
        {
            if (!RocolaOsEsSpotify(t) || !RocolaOsSpotifyCatalogoVa) return false;
            if (RocolaOsFichaEsFila(t)) return true;   // (6-12-2026) el renglon «Cargando canciones…» de un disco abierto no es una cancion: PONER no hace nada ni cobra
            RocolaOsSpotifyCatalogoPide(t, disco);
            return true;
        }

        // g43 (Form1.Portadas.cs, ThumbCachePath): LA MINIATURA DE UNA PORTADA DE SPOTIFY, en /run y no en rocola_miniaturas (nunca al disco).
        // Lo demas, la de XP tal cual. Estatica y desde los hilos de las portadas de XP: solo compara la ruta.
        private static string RocolaOsSpotifyCatalogoMiniatura(string portada, string deXp)
        {
            string pg = RocolaOsPgPortadas.CarpetaConBarra;   // (pared-generos) las del catalogo: sus miniaturas, en su cache con tope
            if (pg != null && portada != null && portada.StartsWith(pg, StringComparison.Ordinal)) { RocolaOsPgPortadas.Actividad(); return Path.Combine(pg, "miniaturas", Path.GetFileName(deXp)); }   // (30-11-2026, rendimiento) Actividad: XP puede hacer una miniatura aqui (la carpeta se vuelve a medir)
            string d = RocolaOsSpotifyCatalogoPortadas.Carpeta;
            if (d == null || portada == null || !portada.StartsWith(d, StringComparison.Ordinal)) return deXp;
            return Path.Combine(Path.GetDirectoryName(d.TrimEnd('/')) ?? d, "miniaturas", Path.GetFileName(deXp));
        }

        // g50 (PreviewsIndexadosGpu.cs, IndexedSave): la previa de 32 px de una portada de Spotify no va a previews32-v1.bin (en el disco)
        internal static bool RocolaOsSpotifyCatalogoEsMiniatura(string identidad)
        {
            string pg = RocolaOsPgPortadas.CarpetaConBarra;   // (pared-generos) ni las del catalogo: son miles y tienen su cache
            if (pg != null && identidad != null && identidad.StartsWith(pg, StringComparison.Ordinal)) return true;
            string d = RocolaOsSpotifyCatalogoPortadas.Carpeta;
            if (d == null || identidad == null) return false;
            string mini = Path.Combine(Path.GetDirectoryName(d.TrimEnd('/')) ?? d, "miniaturas") + "/";
            return identidad.StartsWith(mini, StringComparison.Ordinal) || identidad.StartsWith(d, StringComparison.Ordinal);
        }

        // g44 (Form1.Biblioteca.cs, CurrentList): LOS DISCOS DE LA LETRA DE SPOTIFY. De XP: una lista vacia (lo de antes).
        private List<Album> RocolaOsSpotifyCatalogoLista(char letra)
        {
            if (letra == RocolaOsSpotifyMarca && RocolaOsSpotifyCatalogoVa) return rocolaOsSpLetra;
            if (letra == RocolaOsSpotifyParedMarca && rocolaOsSpPared != null && RocolaOsSpotifyCatalogoVa) return rocolaOsSpPared.Lista;   // (una pared del buscador)
            return new List<Album>();
        }

        // g45 (Form1.Biblioteca.cs, LetrasVisibles): LA LETRA DE SPOTIFY AL FINAL DE LA BARRA, si tiene discos. Sin el modo, lo de XP.
        private string RocolaOsSpotifyCatalogoLetras(string deXp)
        {
            if (!RocolaOsSpotifyCatalogoVa) return deXp;
            deXp = RocolaOsPgLetras(deXp);   // (pared-generos) las letras que trae el catalogo
            // (revision de mejoras del 24-11-2026, A1) lo de la cuenta (/me/tracks, /me/albums, /me/playlists) solo alimenta la letra ♫ de la pared:
            // sin ella (RocolaOsSpotifyLetraEnLaPared = false) nada se ve, asi que ni se pide (3 peticiones y un hilo de reintentos de menos).
            // Los atajos de SP9 (/me/top, recently-played) son otra cosa y siguen. Con la letra de vuelta, vuelve esto solo.
            if (RocolaOsSpotifyLetraEnLaPared && !rocolaOsSpCuentaPedida && RocolaOsSpotifyCatalogoApi.HayCuenta)
            {
                rocolaOsSpCuentaPedida = true;
                RocolaOsSpotifyCatalogoApi.PideCuenta(delegate (object r, string error)
                {
                    // (esto se pide en cuanto se arma la barra, que puede ser antes de que la ventana exista: el encargo espera a la ventana
                    // en su propio hilo, hasta 2 minutos, sin detener al del catalogo)
                    RocolaOs.Hilo("spotify_cuenta", delegate
                    {
                        for (int i = 0; i < 1200 && RocolaOs.LaRocola == null; i++) Thread.Sleep(100);
                        RocolaOs.Encarga("spotify_catalogo:cuenta", delegate { RocolaOsSpotifyCatalogoLlegoCuenta(r as List<RocolaOsSpotifyCatalogoDisco>, error); });
                    });
                });
            }
            if (letterAvailable == null) return deXp;
            if (rocolaOsSpLetra.Count > 0) letterAvailable.Add(RocolaOsSpotifyMarca); else letterAvailable.Remove(RocolaOsSpotifyMarca);
            if (rocolaOsSpLetra.Count == 0) return deXp;
            return deXp == "#" && !letterAvailable.Contains('#') ? RocolaOsSpotifyMarca.ToString() : deXp + RocolaOsSpotifyMarca;
        }

        // g46 (Form1.Biblioteca.cs, GotoLetter): EL ORDEN DE LAS LETRAS para REGRESAR+izquierda/derecha, con la de Spotify al final
        private string RocolaOsSpotifyCatalogoOrden(string deXp)
        {
            if (!RocolaOsSpotifyCatalogoVa) return deXp;
            if (currentLetter == RocolaOsSpotifyParedMarca && rocolaOsSpPared != null) return "";   // una pared del buscador: ni otras letras ni la vuelta
            if (rocolaOsSpLetra.Count == 0) return deXp;
            return deXp + RocolaOsSpotifyMarca;
        }

        // g47 (Form1.Biblioteca.cs, RefreshAlbums): LA CABECERA de la letra de Spotify dice «SPOTIFY» (como «VIDEOS» o «LO MAS SONADO»)
        private string RocolaOsSpotifyCatalogoSeccion(char letra, string deXp)
        {
            RocolaOsPgRefresco();   // (pared-generos) las portadas de la pagina que se mira
            if (rocolaOsPgMideEnRefresco) { rocolaOsPgMideEnRefresco = false; RocolaOsPgMide.Acaba(rocolaOsPgMideRefresco); RocolaOsPgMideMostro(); }   // (solo con ROCOLA_PARED_MIDE_CPU=1)
            if (letra == RocolaOsSpotifyParedMarca && rocolaOsSpPared != null && RocolaOsSpotifyCatalogoVa) return RocolaOsSpotifyParedMira();
            return letra == RocolaOsSpotifyMarca && RocolaOsSpotifyCatalogoVa ? "SPOTIFY" : RocolaOsT59.Texto(deXp);   // (la 59, textos_59: LO MAS SONADO con acento)
        }

        // g48 (Form1.Vistas.cs, Track.ToString): EL NOMBRE DE UNA CANCION DE SPOTIFY EN LA LISTA DEL DISCO («NN Titulo», como el archivo de
        // una de XP). De XP: null (y sigue lo de XP). Barata: se pregunta por cada renglon que se dibuja.
        internal static string RocolaOsSpotifyCatalogoNombre(string ruta)
        {
            if (ruta == null || ruta.Length < 15 || ruta[0] != 's' || !ruta.StartsWith("spotify:track:", StringComparison.Ordinal)) return null;
            lock (RocolaOsSpotifyCatalogoNombres.PorRuta)
            {
                string n;
                return RocolaOsSpotifyCatalogoNombres.PorRuta.TryGetValue(ruta, out n) ? n : null;
            }
        }

        // g49 (Form1.Biblioteca.cs, EnterAlbum: «currentAlbum = a;»): ENTRAR A UN DISCO DE SPOTIFY que aun no tiene sus canciones: se piden
        // (una peticion) y entran a la lista de XP al llegar. Devuelve el mismo disco.
        private Album RocolaOsSpotifyCatalogoEntra(Album a)
        {
            rocolaOsSpVueltaDisco = null; rocolaOsSpVueltaAlbum = null;   // (otro disco: REGRESAR ya no vuelve al buscador; sin el modo, siempre null)
            if (!RocolaOsEsSpotify(a) || !RocolaOsSpotifyCatalogoVa) return a;
            if (RocolaOsSpotifyParedesEntra(a)) return a;   // «Canciones de ARTISTA» o una casilla de una pared que aun no llega
            if (RocolaOsPgEntra(a)) return a;               // (pared-generos) un disco del catalogo de las letras
            RocolaOsSpotifyCatalogoDisco d;
            // (2-12-2026, C6) tambien el disco que llego sin su 2.a pagina (80 canciones con 50): se vuelve a pedir al entrar
            if (rocolaOsSpDeDisco.TryGetValue(a, out d) && (a.Tracks.Count == 0 || d.Incompleto)) RocolaOsSpotifyCatalogoAbre(a, false);
            return a;
        }

        // g51 (Form1.Biblioteca.cs, RecalculaLetras: «letterBar.Counts = cuenta;»): EL NUMERO DE LA LETRA DE SPOTIFY, como el de cada letra de
        // XP (las canciones que hay detras; con el, su rayita). Sin el modo, o sin canciones sabidas, el mismo diccionario de XP sin tocar.
        private Dictionary<char, int> RocolaOsSpotifyCatalogoCuentas(Dictionary<char, int> cuenta)
        {
            if (cuenta == null || !RocolaOsSpotifyCatalogoVa) return cuenta;
            int n = RocolaOsSpotifyCatalogoCanciones();
            if (n > 0) cuenta[RocolaOsSpotifyMarca] = n;
            return cuenta;
        }
        private int RocolaOsSpotifyCatalogoCanciones()
        {
            int n = 0;
            if (rocolaOsSpLetra != null) foreach (Album a in rocolaOsSpLetra) if (a != null && a.Tracks != null) n += a.Tracks.Count;
            return n;
        }
        // lo mismo sin rehacer toda la barra (cuando cambian las canciones de la letra y no si la letra esta): XP cambia el diccionario entero
        // (la barra lo compara por identidad), asi que aqui tambien
        private void RocolaOsSpotifyCatalogoPonCuenta()
        {
            if (letterBar == null || libBuilding) return;
            Dictionary<char, int> antes = letterBar.Counts;
            int n = RocolaOsSpotifyCatalogoCanciones(), ya = 0;
            if (antes != null) antes.TryGetValue(RocolaOsSpotifyMarca, out ya);
            if (n == ya) return;
            Dictionary<char, int> c = antes != null ? new Dictionary<char, int>(antes) : new Dictionary<char, int>();
            if (n > 0) c[RocolaOsSpotifyMarca] = n; else c.Remove(RocolaOsSpotifyMarca);
            letterBar.Counts = c;
            letterBar.Invalidate();
        }

        // g52 (PantallaVivaGpu.cs, AlbumElegidoEnPared: «return albumView.Page[i];», en cada cuadro): UN DISCO DE SPOTIFY QUE AUN NO TIENE SUS
        // CANCIONES (los de un artista, tus listas) y se queda elegido en la pared 0,6 s: se piden (una peticion, una vez por disco y sesion:
        // alguien lo esta mirando), para que la ficha y el letrero de XP digan las que trae y no «0 canciones». Devuelve el mismo disco.
        private Album RocolaOsSpotifyCatalogoElegido(Album a)
        {
            if (!RocolaOsEsSpotify(a) || a.Tracks.Count > 0 || !RocolaOsSpotifyCatalogoVa) return a;
            // (pared-generos) un disco del catalogo de las letras aun sin abrir: NO se pide nada (la pared no gasta la cuota) y no hay ficha ni
            // letrero (dirian «0 canciones»): como si no hubiera disco elegido
            if (RocolaOsPgEsDelCatalogo(a)) return null;
            int ahora = Environment.TickCount;
            if (!ReferenceEquals(a, rocolaOsSpMirado)) { rocolaOsSpMirado = a; rocolaOsSpMiradoDesde = ahora; rocolaOsFichaPonEstado(a); return a; }
            // (6-12-2026, ficha) EL DISCO EN EL QUE SE QUEDA EL CURSOR SE PIDE YA: nada de los 3 s entre uno y otro ni del tope de 6 por pared de la revision del
            // 2-12-2026 (C1), que dejaban la ficha en «0 canciones» de casi todos los discos de una pared. Lo que frena el recorrido deprisa es quedarse quieto
            // RocolaOsSpElegidoQuietoMs; una peticion en vuelo del mismo disco no se repite, y una que fallo se vuelve a intentar a los 15 s. Con el freno del 429, sin red o con
            // la llave rechazada el cliente del catalogo no toca la red (solo sirve lo guardado en su memoria) y la ficha dice «Spotify no disponible ahora»
            if (unchecked(ahora - rocolaOsSpMiradoDesde) >= RocolaOsSpElegidoQuietoMs)
            {
                RocolaOsSpotifyCatalogoDisco d;
                if (rocolaOsSpDeDisco.TryGetValue(a, out d) && d.Canciones == null && RocolaOsSpotifyCatalogoApi.HayLlave)
                {
                    long hoy = Environment.TickCount64, antes;
                    if (rocolaOsSpPedidoElegido == null) rocolaOsSpPedidoElegido = new Dictionary<Album, long>();
                    bool puede = !rocolaOsSpPedidoElegido.TryGetValue(a, out antes) || hoy - antes >= RocolaOsSpElegidoReintentoMs;
                    // («canciones»: su 1a pagina en vuelo no se vuelve a pedir; el reintento solo si ya no esta pidiendo)
                    RocolaOsSpotifyCancionesDe cd = null;
                    if (puede && d.Tipo == "canciones" && rocolaOsSpCancionesDe != null && rocolaOsSpCancionesDe.TryGetValue(a, out cd) && (cd.Pidiendo || cd.Siguiente != 0))
                    {
                        // (la 59, revision) su busqueda ya llego sin nadie mirando y no dejo ninguna: se sigue con sus discos (el mismo tope de 2 peticiones); antes la
                        // ficha se quedaba en «Cargando canciones…» hasta entrar al disco
                        puede = false;
                        if (!cd.Pidiendo && !cd.Acabado) { rocolaOsSpPedidoElegido[a] = hoy; RocolaOsSpotifyCancionesSigue(a, cd); }
                    }
                    if (puede) RocolaOsSpotifyCatalogoPideElegido(a, d, hoy);   // (la 55, B12) el cuerpo, aparte: sus delegados capturan 'a' y C# creaba el cierre al ENTRAR en este metodo, en cada cuadro
                }
            }
            rocolaOsFichaPonEstado(a);
            return a;
        }
        private void RocolaOsSpotifyCatalogoPideElegido(Album a, RocolaOsSpotifyCatalogoDisco d, long hoy)
        {
            rocolaOsSpPedidoElegido[a] = hoy; rocolaOsSpFichaFallo.Remove(a); RocolaOsSpElegidosPedidos++;
            Action<object, string> listo = delegate (object r, string error)
            {
                RocolaOs.Encarga("spotify_catalogo:previsto", delegate
                {
                    // (la 53, A2) el cursor ya se habia ido: no salio a la red; se quita la marca para que, si vuelve, la ficha se pida otra vez
                    if (error == RocolaOsSpotifyCatalogoApi.Dejada) { if (rocolaOsSpPedidoElegido != null) rocolaOsSpPedidoElegido.Remove(a); return; }
                    RocolaOsSpotifyCatalogoLlegoPrevisto(a, r as RocolaOsSpotifyCatalogoDisco);
                });
            };
            Func<bool> sigueFicha = delegate { return ReferenceEquals(Volatile.Read(ref rocolaOsSpMirado), a); };
            if (d.Tipo == "playlist") RocolaOsSpotifyCatalogoApi.AbreLista(d.Id, listo, sigueFicha);
            else if (d.Tipo == "album") RocolaOsSpotifyCatalogoApi.AbreDisco(d.Id, listo, sigueFicha);
            else if (d.Tipo == "canciones") RocolaOsSpotifyCancionesPrevista(a);   // («Canciones de ARTISTA» y el disco dorado: su 1a pagina de 10, y no «0 canciones»)
        }
        // llegaron: solo se llenan (la letra no se reacomoda: quien mira no pierde su sitio); la ficha y el letrero se rehacen con lo que XP ya
        // vigila (generoVer, duracionesVer). Si no llegaron, nada (al entrar, g49 lo vuelve a pedir y XP dice lo suyo).
        private void RocolaOsSpotifyCatalogoLlegoPrevisto(Album a, RocolaOsSpotifyCatalogoDisco d)
        {
            if (d == null || d.Canciones == null || a.Tracks.Count > 0)
            {   // (6-12-2026) no llego: la ficha deja el «Cargando» y dice que Spotify no esta disponible (se vuelve a intentar a los 15 s)
                if (d == null || d.Canciones == null) { rocolaOsSpFichaFallo.Add(a); rocolaOsFichaPonEstado(a); }
                return;
            }
            rocolaOsSpDeDisco[a] = d;
            RocolaOsSpotifyCatalogoLlena(a, d);
            RocolaOs.Apunta("spotify_ficha", "«" + a.Name + "»: la ficha dice " + a.Tracks.Count.ToString(CultureInfo.InvariantCulture) + " canciones (llegaron)");
            generoVer++; duracionesVer++;
            RocolaOsSpotifyCatalogoPonCuenta();
        }

        // ================================================================= pedir (I6) =================================================

        private void RocolaOsSpotifyCatalogoPide(Track t, Album disco)
        {
            RocolaOsSpotifyCatalogoCancion c;
            if (!rocolaOsSpCanciones.TryGetValue(t.Path, out c))
            {   // (2-12-2026, la sesion al juntar C9) una cancion de Spotify a la vista cuyo registro ya no esta: antes no pasaba NADA al pedirla (ni aviso ni bitacora)
                RocolaOsSpotifyCatalogoAviso(RocolaOsSpDisp.Aviso);
                RocolaOs.Apunta("spotify_catalogo", "no se pidio «" + RocolaOsSpotify.LimpiaTexto(t.Path ?? "", 80) + "»: su registro ya no esta en la memoria (no deberia pasar: avisar)");
                return;
            }
            if (RocolaOsSpotifyExplicitas.Oculta(c))
            {   // (2-12-2026, S2) NUNCA se pide ni se cobra una explicita con el interruptor encendido, aunque quede una lista vieja en pantalla
                RocolaOsSpotifyCatalogoAviso("Esa canción no está disponible");
                RocolaOs.Apunta("spotify_catalogo", "no se pidio «" + c.Uri + "»: es explicita (o no se sabe) y esta encendido «Ocultar las canciones explicitas» (no se cobra)");
                return;
            }
            string noPuede;   // (revision 27-11-2026) el motivo real que da el nucleo (sordo, reiniciandose, sin sesion...), no siempre «sin sesion»
            if (!RocolaOsSpotify.PuedePedir(out noPuede))
            {
                // Soloist sin sesion, sordo o reiniciandose: no se pide nada (ni se cobra); el aviso que XP ya tiene
                RocolaOsSpotifyCatalogoAviso(RocolaOsSpDisp.Aviso);
                RocolaOs.Apunta("spotify_catalogo", "no se pidio «" + c.Uri + "»: Spotify aun no esta listo (" + (noPuede ?? "Soloist sin sesion") + ")");
                return;
            }
            RocolaOsSpotifyPista p = new RocolaOsSpotifyPista
            {
                Uri = c.Uri, Titulo = c.Titulo, Artista = c.Artista, Disco = c.Disco, DuracionMs = c.DuracionMs, PortadaUrl = c.PortadaUrl, DiscoUri = c.DiscoUri,
                Explicita = c.Explicita,
            };
            // (I6 del nucleo: con el buscador abierto, sus avisos son los del buscador, como ChooseSearchResult de XP; si no, los de AddSong)
            bool entro = RocolaOsSpotifyPide(p, searchOpen);
            if (entro)
            {
                Album a = disco;
                if (a == null || rocolaOsSpDeArtista.ContainsKey(a) || RocolaOsPgEsDelCatalogo(a)) a = RocolaOsSpotifyCatalogoDiscoDe(c);   // (pared-generos: a la letra ♫, el suyo)
                if (a != null && (!rocolaOsSpDeDisco.TryGetValue(a, out RocolaOsSpotifyCatalogoDisco d) || d.Tipo == "album")) RocolaOsSpotifyCatalogoReciente(a);
            }
        }
        // (2-12-2026, S2) un disco cuyas canciones son TODAS explicitas (o no se sabe) con «Ocultar las canciones explicitas» encendido: no se abre y lo dice
        private void RocolaOsSpotifyCatalogoTodasOcultasAviso(Album a)
        {
            RocolaOsSpotifyCatalogoAviso("Este disco solo tiene canciones explícitas");
            RocolaOs.Apunta("spotify_catalogo", "«" + (a != null ? a.Name : "") + "»: todas sus canciones estan escondidas (explicitas o sin saber si lo son): no se abre");
        }
        private void RocolaOsSpotifyCatalogoAviso(string texto)
        {
            if (searchOpen) ShowSearchToast(texto, false);
            else ShowToast(texto, System.Drawing.Color.FromArgb(200, 130, 35));
        }

        // ================================================================= abrir ======================================================

        // ABRIR UN DISCO DE SPOTIFY en la vista de disco de XP (desde el buscador: como XP, la portada sale del cubo del buscador). Si aun no
        // tiene sus canciones, se piden y se abre al llegar (si nadie abrio otra cosa mientras tanto).
        private void RocolaOsSpotifyCatalogoAbre(Album a, bool desdeBuscador)
        {
            RocolaOsSpotifyCatalogoDisco d;
            if (!rocolaOsSpDeDisco.TryGetValue(a, out d)) return;
            rocolaOsSpFichaFallo.Remove(a);   // (6-12-2026) se vuelve a pedir: el renglon dice «Cargando» hasta que falle otra vez
            bool enPared = rocolaOsSpLetra.Contains(a);   // (ya en la letra de Spotify: REGRESAR vuelve a ella, como XP; si no, al buscador)
            // (2-12-2026, S2) un disco ya lleno solo se reusa si se lleno con el mismo «Ocultar las canciones explicitas» que hay ahora (si no, se rehace de la memoria, sin peticion);
            // y uno cuyas canciones se escondieron TODAS (a.Tracks vacio con d.Canciones llenas) no se abre: «Este disco solo tiene canciones explicitas»
            if (d.Canciones != null && !d.Incompleto && (a.Tracks.Count > 0 || rocolaOsSpTodasOcultas.Contains(a)) && RocolaOsSpotifyCatalogoLlenoIgual(a))   // (C6: uno que llego sin su 2.a pagina se vuelve a pedir; entra con las que ya tiene si falla)
            {
                if (a.Tracks.Count == 0) RocolaOsSpotifyCatalogoTodasOcultasAviso(a);
                else if (desdeBuscador) RocolaOsSpotifyCatalogoEntraDesdeBuscador(a, enPared);
                return;
            }
            int yo = ++rocolaOsSpAbriendo;
            string escritoAl = searchOverlay != null ? (searchOverlay.Escrito ?? "") : "";   // (23-11-2026: lo escrito al pedirlo)
            Action<object, string> listo = delegate (object r, string error)
            {
                RocolaOs.Encarga("spotify_catalogo:disco", delegate { RocolaOsSpotifyCatalogoLlegoDisco(a, r as RocolaOsSpotifyCatalogoDisco, error, desdeBuscador, yo, enPared, escritoAl); });
            };
            if (d.Tipo == "playlist") RocolaOsSpotifyCatalogoApi.AbreLista(d.Id, listo, null, RocolaOsSpotifyCatalogoApi.NivelAbre);
            else if (d.Tipo == "album") RocolaOsSpotifyCatalogoApi.AbreDisco(d.Id, listo, null, RocolaOsSpotifyCatalogoApi.NivelAbre);
        }
        private void RocolaOsSpotifyCatalogoLlegoDisco(Album a, RocolaOsSpotifyCatalogoDisco d, string error, bool desdeBuscador, int yo, bool enPared, string escritoAl)
        {
            if (d == null || d.Canciones == null)
            {
                RocolaOsSpotifyCatalogoApi.ApuntaCallado("no se pudo abrir el disco: " + (error ?? "sin respuesta"));
                if (a.Tracks.Count == 0) { rocolaOsSpFichaFallo.Add(a); RocolaOsFichaFilaRefresca(a); }   // (6-12-2026) el renglon de la lista abierta dice que Spotify no esta disponible
                // (2-12-2026, C6) uno que ya se tenia a medias (50 de 80) y al volver a pedirlo no llego: se abre con las que tiene, sin el aviso de «espera un momento»
                RocolaOsSpotifyCatalogoDisco medio;
                if (a.Tracks.Count > 0 && rocolaOsSpDeDisco.TryGetValue(a, out medio) && medio.Incompleto)
                {
                    if (yo == rocolaOsSpAbriendo && desdeBuscador && searchOpen && (searchOverlay.Escrito ?? "") == escritoAl) RocolaOsSpotifyCatalogoEntraDesdeBuscador(a, enPared);
                    return;
                }
                if (yo == rocolaOsSpAbriendo && (desdeBuscador ? searchOpen : (panelSongs.Visible && currentAlbum == a))) RocolaOsSpotifyCatalogoAviso(RocolaOsSpDisp.Aviso);
                return;
            }
            rocolaOsSpDeDisco[a] = d;
            RocolaOsSpotifyCatalogoLlena(a, d);
            RocolaOsSpotifyCatalogoPonCuenta();
            if (d.Tipo == "album") RocolaOsSpotifyCatalogoReciente(a);
            if (yo != rocolaOsSpAbriendo) return;
            // (23-11-2026, revision) solo si el buscador sigue con lo mismo escrito: si no, el disco viejo se abria encima de otra busqueda
            if (desdeBuscador)
            {
                if (searchOpen && (searchOverlay.Escrito ?? "") == escritoAl)
                {
                    if (a.Tracks.Count == 0 && rocolaOsSpTodasOcultas.Contains(a)) RocolaOsSpotifyCatalogoTodasOcultasAviso(a);   // (2-12-2026, S2) no se abre
                    else RocolaOsSpotifyCatalogoEntraDesdeBuscador(a, enPared);
                }
                return;
            }
            // ya estaba dentro (desde la pared): sus canciones entran a la lista de XP como en EnterAlbum
            if (panelSongs.Visible && currentAlbum == a)
            {
                if (a.Tracks.Count == 0 && rocolaOsSpTodasOcultas.Contains(a)) RocolaOsSpotifyCatalogoTodasOcultasAviso(a);   // (2-12-2026, S2) sale vacio, con el aviso
                songItems.Clear();
                for (int i = 0; i < a.Tracks.Count; i++) songItems.Add(a.Tracks[i]);
                RocolaOsDpOrdena(a);
                RocolaOs.Apunta("spotify_ficha", "«" + a.Name + "»: abierto, " + a.Tracks.Count.ToString(CultureInfo.InvariantCulture) + " canciones (llegaron)");
                songSel = 0;
                songList.OlvidaPagina();
                if (songPager != null) songPager.PonSinAnimar(0);
                FillSongPage();
                songList.Invalidate();
            }
        }
        // lo de XP al elegir un disco en el buscador (ChooseSearchResult, Kind 1), con el disco de Spotify en su letra. Si NO estaba ya en
        // la pared (pedido del dueno del 7-11-2026), REGRESAR vuelve al buscador con lo escrito y la misma eleccion (g54)
        private void RocolaOsSpotifyCatalogoEntraDesdeBuscador(Album a, bool enPared)
        {
            RocolaOsSpotifyVuelta v = enPared ? null : RocolaOsSpotifyGuardaBuscador();
            RocolaOsSpotifyCatalogoReciente(a);
            transNextFrom = SearchCubeRect(out transNextAngle);   // la portada sale del CUBO GRANDE del buscador (luego ya no existe)
            CloseSearch(); NavigateToAlbum(a); EnterAlbum(a);
            if (v != null) { rocolaOsSpVueltaDisco = v; rocolaOsSpVueltaAlbum = a; }
        }
        // ================================================================= la cuenta y la letra =======================================

        private void RocolaOsSpotifyCatalogoLlegoCuenta(List<RocolaOsSpotifyCatalogoDisco> l, string error)
        {
            if (l == null) { RocolaOs.Apunta("spotify_catalogo", "lo de la cuenta no llego: " + (error ?? "sin respuesta")); return; }
            rocolaOsSpCuenta.Clear();
            foreach (RocolaOsSpotifyCatalogoDisco d in l) rocolaOsSpCuenta.Add(RocolaOsSpotifyCatalogoAlbum(d));
            RocolaOs.Apunta("spotify_catalogo", "lo de la cuenta: " + l.Count.ToString(CultureInfo.InvariantCulture) + " discos y listas");
            RocolaOsSpotifyCatalogoRehaceLetra();
        }
        // un disco abierto o pedido: al principio de los recientes de la letra
        private void RocolaOsSpotifyCatalogoReciente(Album a)
        {
            if (a == null || rocolaOsSpCuenta.Contains(a)) return;
            int i = rocolaOsSpRecientes.IndexOf(a);
            if (i == 0) return;
            if (i > 0) rocolaOsSpRecientes.RemoveAt(i);
            rocolaOsSpRecientes.Insert(0, a);
            if (rocolaOsSpRecientes.Count > RocolaOsSpotifyRecientesMax) rocolaOsSpRecientes.RemoveRange(RocolaOsSpotifyRecientesMax, rocolaOsSpRecientes.Count - RocolaOsSpotifyRecientesMax);
            RocolaOsSpotifyCatalogoRehaceLetra();
        }
        // LA LETRA ♫ EN LA PARED (el dueno la quito el 22-11-2026, «cargan muy lento las caratulas», y el 24-11 dijo «voy a regresar la pared de
        // discos de spotify la proxima semana»; vuelve el 27-11-2026 con las portadas a la mano, RocolaOs.ParedPortadas.cs): lo de la cuenta (tus
        // favoritas, tus discos, tus listas) y lo reciente al final del abecedario, con el icono de Spotify en su casilla
        // (RocolaOs.ParedIcono.cs). false la vuelve a quitar (un disco de Spotify abierto desde el buscador vuelve al buscador con REGRESAR).
        internal const bool RocolaOsSpotifyLetraEnLaPared = false;   // (27-11-2026, el dueno: «Lo de la casilla final con icono de Spotify quitala, esa casilla no tiene utilidad realmente»)
        // LA LETRA: lo de la cuenta y despues lo reciente. Si alguien esta mirando la letra, su disco sigue elegido.
        private void RocolaOsSpotifyCatalogoRehaceLetra()
        {
            List<Album> antes = rocolaOsSpLetra;
            Album elegido = null;
            bool mirando = currentLetter == RocolaOsSpotifyMarca && albumView != null && albumView.Visible;
            if (mirando && selAlbumIndex >= 0 && selAlbumIndex < antes.Count) elegido = antes[selAlbumIndex];
            List<Album> l = new List<Album>(rocolaOsSpCuenta.Count + rocolaOsSpRecientes.Count);
            l.AddRange(rocolaOsSpCuenta);
            foreach (Album a in rocolaOsSpRecientes) if (!l.Contains(a)) l.Add(a);
            if (!RocolaOsSpotifyLetraEnLaPared) l.Clear();   // (sin la letra ♫: lo de Spotify solo por el buscador)
            bool vacia = antes.Count == 0;
            rocolaOsSpLetra = l;
            if (vacia != (l.Count == 0)) RecalculaLetras();   // la letra aparece (o se va)
            if (currentLetter == RocolaOsSpotifyMarca && !libBuilding)
            {
                if (elegido != null) { int i = l.IndexOf(elegido); if (i >= 0) { selAlbumIndex = i; page = PageSize > 0 ? i / PageSize : 0; } }
                if (!panelSongs.Visible) RefreshAlbums();
            }
            RocolaOsSpotifyCatalogoPonCuenta();
        }

        // ================================================================= de Spotify a XP ============================================

        private Album RocolaOsSpotifyCatalogoAlbum(RocolaOsSpotifyCatalogoDisco d)
        {
            string clave = d.Tipo + ":" + d.Id;
            Album a;
            if (!rocolaOsSpDiscos.TryGetValue(clave, out a))
            {
                a = new Album { Folder = RocolaOsSpotifyCarpeta + clave, Name = d.Nombre ?? "", Artist = d.Artista ?? "", Letter = RocolaOsSpotifyMarca };
                rocolaOsSpDiscos[clave] = a;
                rocolaOsSpDeDisco[a] = d;
                RocolaOsSpotifyCatalogoPortada(a, d.Id, d.PortadaUrl);
            }
            else if (d.Canciones != null && rocolaOsSpDeDisco.TryGetValue(a, out RocolaOsSpotifyCatalogoDisco viejo) && viejo.Canciones == null) rocolaOsSpDeDisco[a] = d;
            // (27-11-2026) el disco que se armo de una cancion de la busqueda no trae cuantas canciones tiene: se completa con el que si lo dice (las ediciones)
            if (d.NumCanciones > 0 && rocolaOsSpDeDisco.TryGetValue(a, out RocolaOsSpotifyCatalogoDisco v2) && v2.NumCanciones <= 0) v2.NumCanciones = d.NumCanciones;
            RocolaOsSpotifyCatalogoPortadaPerdida(a);
            RocolaOsSpotifyCatalogoDisco este = rocolaOsSpDeDisco[a];
            if (este.Canciones != null && a.Tracks.Count == 0) RocolaOsSpotifyCatalogoLlena(a, este);
            return a;
        }
        // el disco de una cancion (de la busqueda o de una lista): el de Spotify si se sabe, sin sus canciones hasta abrirlo
        private Album RocolaOsSpotifyCatalogoDiscoDe(RocolaOsSpotifyCatalogoCancion c)
        {
            if (string.IsNullOrEmpty(c.DiscoId)) return RocolaOsSpotifyCatalogoAlbum(new RocolaOsSpotifyCatalogoDisco { Id = "suelta-" + c.Id, Uri = c.Uri, Nombre = c.Disco ?? "", Artista = c.Artista, PortadaUrl = c.PortadaUrl, Tipo = "suelta" });
            RocolaOsSpotifyCatalogoDisco d = RocolaOsSpotifyCatalogoApi.DiscoYa(c.DiscoId) ?? new RocolaOsSpotifyCatalogoDisco { Id = c.DiscoId, Uri = c.DiscoUri, Nombre = c.Disco ?? "", Artista = c.Artista, PortadaUrl = c.PortadaUrl, Tipo = "album" };
            return RocolaOsSpotifyCatalogoAlbum(d);
        }
        private Album RocolaOsSpotifyCatalogoArtistaAlbum(RocolaOsSpotifyCatalogoArtista ar)
        {
            string clave = "artista:" + ar.Id;
            Album a;
            if (!rocolaOsSpDiscos.TryGetValue(clave, out a))
            {
                a = new Album { Folder = RocolaOsSpotifyCarpeta + clave, Name = "", Artist = ar.Nombre ?? "", Letter = RocolaOsSpotifyMarca };
                rocolaOsSpDiscos[clave] = a;
                rocolaOsSpDeArtista[a] = ar;
                RocolaOsSpotifyCatalogoPortada(a, "artista-" + ar.Id, ar.PortadaUrl);
            }
            else RocolaOsSpotifyCatalogoPortadaPerdida(a);
            return a;
        }
        private Track RocolaOsSpotifyCatalogoPista(RocolaOsSpotifyCatalogoCancion c)
        {
            rocolaOsSpCanciones[c.Uri] = c;
            string nombre = (c.Numero > 0 ? c.Numero.ToString("00", CultureInfo.InvariantCulture) + " " : "") + c.Titulo;
            lock (RocolaOsSpotifyCatalogoNombres.PorRuta) RocolaOsSpotifyCatalogoNombres.PorRuta[c.Uri] = nombre;
            return new Track { Path = c.Uri, Artist = c.Artista ?? "", Title = c.Titulo ?? "", Album = c.Disco ?? "", Genre = "" };
        }
        // (2-12-2026, S2) con que estado de «Ocultar las canciones explicitas» se lleno la lista de cada disco: si el dueno lo cambia, al abrirlo se rehace (los de la memoria, sin peticion)
        private readonly Dictionary<Album, bool> rocolaOsSpLlenoSinExp = new Dictionary<Album, bool>();
        private readonly HashSet<Album> rocolaOsSpTodasOcultas = new HashSet<Album>();   // los discos cuyas canciones se escondieron todas
        private bool RocolaOsSpotifyCatalogoLlenoIgual(Album a)
        {
            bool con; return !rocolaOsSpLlenoSinExp.TryGetValue(a, out con) || con == RocolaOsSpotifyExplicitas.Encendida;
        }
        private void RocolaOsSpotifyCatalogoLlena(Album a, RocolaOsSpotifyCatalogoDisco d)
        {
            a.Tracks.Clear();
            bool sinExp = RocolaOsSpotifyExplicitas.Encendida; int ocultas = 0;
            rocolaOsSpLlenoSinExp[a] = sinExp; rocolaOsSpTodasOcultas.Remove(a);
            foreach (RocolaOsSpotifyCatalogoCancion c in d.Canciones)
            {
                if (RocolaOsSpotifyExplicitas.Oculta(c, sinExp)) { ocultas++; continue; }   // (2-12-2026, S2) el disco sale con las demas
                if (string.IsNullOrEmpty(c.PortadaUrl)) c.PortadaUrl = d.PortadaUrl;
                if (string.IsNullOrEmpty(c.DiscoId) && d.Tipo == "album") { c.DiscoId = d.Id; c.DiscoUri = d.Uri; c.Disco = d.Nombre; }
                a.Tracks.Add(RocolaOsSpotifyCatalogoPista(c));
            }
            if (a.Tracks.Count == 0 && ocultas > 0) rocolaOsSpTodasOcultas.Add(a);
            if (ocultas > 0) RocolaOs.Apunta("spotify_catalogo", "«" + (d.Nombre ?? "") + "»: " + ocultas.ToString(CultureInfo.InvariantCulture) + " de " + d.Canciones.Count.ToString(CultureInfo.InvariantCulture) + " canciones no salen (explicitas o sin saber si lo son)");
        }

        // ================================================================= el recorte de /run (A8) ===================================
        // (revision de mejoras del 24-11-2026, A8) /run es memoria: las portadas de Spotify (portadas/) y sus miniaturas (miniaturas/) solo se
        // limpiaban al arrancar (las de mas de un dia, y solo las de lo que suena). En una rocola que pasa semanas sin reiniciar, crecian sin tope.
        // Ahora, al abrir el buscador (como mucho una vez por hora) un hilo de fondo (nice 19) suma las dos carpetas y, si pasan de ~150 MB,
        // borra lo de acceso o modificacion mas viejo hasta quedar debajo. Nunca: lo que suena o esta en la cola, lo del disco y la pared abiertos,
        // la pila de paredes del buscador, los resultados que se ven, ni nada tocado en los ultimos 30 min. Los discos cuya portada se borro la
        // vuelven a pedir cuando reaparecen en una busqueda. Nada se guarda en disco.
        private Dictionary<Album, KeyValuePair<string, string>> rocolaOsSpPortadaDe;   // de cada Album de Spotify: (id, url) de su portada
        private HashSet<Album> rocolaOsSpPortadaBorrada;
        private void RocolaOsSpotifyCatalogoRecorta()
        {
            if (!RocolaOsSpotifyCatalogoRecorte.Toca()) return;
            HashSet<string> prot = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                if (nowPlaying != null && nowPlaying.Disc != null && nowPlaying.Disc.CoverPath != null) prot.Add(nowPlaying.Disc.CoverPath);
                foreach (PlayItem it in queue) if (it != null && it.Disc != null && it.Disc.CoverPath != null) prot.Add(it.Disc.CoverPath);
                if (currentAlbum != null && currentAlbum.CoverPath != null) prot.Add(currentAlbum.CoverPath);
                for (RocolaOsSpotifyPared p = rocolaOsSpPared; p != null; p = p.Vuelta != null ? p.Vuelta.Pared : null)
                {
                    foreach (Album a in p.Lista) if (a != null && a.CoverPath != null) prot.Add(a.CoverPath);
                    if (p.Canciones != null && p.Canciones.CoverPath != null) prot.Add(p.Canciones.CoverPath);
                }
                if (rocolaOsSpVueltaAlbum != null && rocolaOsSpVueltaAlbum.CoverPath != null) prot.Add(rocolaOsSpVueltaAlbum.CoverPath);
                List<SearchItem> r = searchOverlay != null ? searchOverlay.Results : null;
                if (r != null) foreach (SearchItem it in r) if (it != null && it.AlbumRef != null && it.AlbumRef.CoverPath != null) prot.Add(it.AlbumRef.CoverPath);
            }
            catch { }   // (una lista que cambia: lo que no se alcanzo a apuntar lo cubre la ventana de 30 min)
            RocolaOsSpotifyCatalogoRecorte.Lanza(prot, delegate (HashSet<string> borradas)
            {
                RocolaOs.Encarga("spotify_catalogo:recorte", delegate
                {
                    if (rocolaOsSpPortadaDe == null || borradas.Count == 0) return;
                    foreach (KeyValuePair<Album, KeyValuePair<string, string>> kv in rocolaOsSpPortadaDe)
                        if (kv.Key.CoverPath != null && borradas.Contains(kv.Key.CoverPath))
                        {
                            kv.Key.CoverPath = null;
                            (rocolaOsSpPortadaBorrada ?? (rocolaOsSpPortadaBorrada = new HashSet<Album>())).Add(kv.Key);
                        }
                });
            });
        }
        // ================================================================= la poda de la memoria (C9) =================================================
        // (2-12-2026, C9) El cliente de la API tiene topes (300 busquedas, 500 discos, 500 paginas), pero lo que se vuelve Album y Track en la pantalla no: cada respuesta mete hasta
        // 8 canciones, 3 discos y 3 artistas (con su portada) y nada se borraba. Una rocola prendida semanas con cientos de busquedas por noche acumulaba decenas de miles de objetos.
        // Al CERRARSE el buscador (como mucho una vez cada 10 min) y solo si pasa de sus topes, se sueltan los mas viejos (el orden en que entraron) hasta quedar al 80 %: NUNCA lo que
        // esta a la vista (los resultados, la pila de paredes, el disco abierto), en la cola, sonando ni lo de la cuenta, y de cada cancion que se queda su nombre y su registro.
        internal const int RocolaOsSpTopeAlbumes = 1500, RocolaOsSpTopeCanciones = 8000;
        internal static long RocolaOsSpPodados, RocolaOsSpPodadasCanciones;   // (las pruebas y el estado)
        private long rocolaOsSpPodaUltima = long.MinValue / 2;
        private static int RocolaOsSpTope(int def) { int t; return int.TryParse(Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_TOPE_MEMORIA"), NumberStyles.Integer, CultureInfo.InvariantCulture, out t) && t >= 4 ? (def == RocolaOsSpTopeAlbumes ? t : t * 5) : def; }   // (las pruebas bajan los topes)
        private void RocolaOsSpotifyCatalogoPoda()
        {
            if (rocolaOsSpDiscos == null || rocolaOsSpCanciones == null) return;
            int topeA = RocolaOsSpTope(RocolaOsSpTopeAlbumes), topeC = RocolaOsSpTope(RocolaOsSpTopeCanciones);
            if (rocolaOsSpDiscos.Count <= topeA && rocolaOsSpCanciones.Count <= topeC) return;
            long ahora = Environment.TickCount64;
            if (ahora - rocolaOsSpPodaUltima < 10 * 60 * 1000 && Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_TOPE_MEMORIA") == null) return;
            rocolaOsSpPodaUltima = ahora;
            try
            {
                HashSet<Album> vivos = new HashSet<Album>();
                HashSet<string> uris = new HashSet<string>(StringComparer.Ordinal);
                Action<Album> guarda = delegate (Album a) { if (a != null && vivos.Add(a)) foreach (Track t in a.Tracks) if (t != null && t.Path != null) uris.Add(t.Path); };
                Action<Track> guardaT = delegate (Track t) { if (t != null && t.Path != null) uris.Add(t.Path); };
                if (nowPlaying != null) { guarda(nowPlaying.Disc); guardaT(nowPlaying.Song); }
                foreach (PlayItem it in queue) if (it != null) { guarda(it.Disc); guardaT(it.Song); }
                guarda(currentAlbum); guarda(rocolaOsSpVueltaAlbum); guarda(rocolaOsSpMirado); guarda(rocolaOsSpEntrandoHueco);
                for (RocolaOsSpotifyPared pa = rocolaOsSpPared; pa != null; pa = pa.Vuelta != null ? pa.Vuelta.Pared : null)
                {
                    foreach (Album a in pa.Lista) guarda(a);
                    guarda(pa.Canciones);
                    if (pa.Tuyos != null) foreach (Album a in pa.Tuyos) guarda(a);
                }
                for (RocolaOsSpotifyVuelta v = rocolaOsSpVueltaDisco; v != null; v = v.Pared != null ? v.Pared.Vuelta : null) { if (v.Pared != null) { foreach (Album a in v.Pared.Lista) guarda(a); guarda(v.Pared.Canciones); } }
                List<SearchItem> res = searchOverlay != null ? searchOverlay.Results : null;
                if (res != null) foreach (SearchItem it in res) if (it != null) { guarda(it.AlbumRef); guardaT(it.TrackRef); if (it.Albums != null) foreach (Album a in it.Albums) guarda(a); }
                foreach (Album a in rocolaOsSpCuenta) guarda(a);
                foreach (Album a in rocolaOsSpRecientes) guarda(a);
                foreach (Album a in rocolaOsSpLetra) guarda(a);
                // los discos, del mas viejo al mas nuevo (el orden en que entraron: el diccionario no se ha borrado nunca, se reconstruye al podar)
                int meta = topeA * 4 / 5, quitar = rocolaOsSpDiscos.Count - meta, quitados = 0;
                Dictionary<string, Album> nuevo = new Dictionary<string, Album>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, Album> kv in rocolaOsSpDiscos)
                {
                    if (quitados < quitar && !vivos.Contains(kv.Value)) { SueltaAlbum(kv.Value); quitados++; continue; }
                    nuevo[kv.Key] = kv.Value;
                    foreach (Track t in kv.Value.Tracks) if (t != null && t.Path != null) uris.Add(t.Path);   // (las canciones de los discos que se quedan se quedan)
                }
                if (quitados > 0) rocolaOsSpDiscos = nuevo;
                // (2-12-2026, la sesion al juntar) LAS CANCIONES DE TODO DISCO QUE SIGUE CONOCIDO SE QUEDAN: los discos del catalogo abiertos desde la pared (pared-generos) y el
                // disco dorado estan en rocolaOsSpDeDisco pero NO en rocolaOsSpDiscos, asi que arriba nadie guardaba sus canciones; podadas, pedir una de esas ya no hacia nada
                // (Pide no encontraba su registro). Los discos soltados arriba ya no estan en rocolaOsSpDeDisco (SueltaAlbum)
                foreach (Album a in rocolaOsSpDeDisco.Keys) if (a != null) foreach (Track t in a.Tracks) if (t != null && t.Path != null) uris.Add(t.Path);
                // las canciones sueltas (las de las busquedas), igual, y su nombre de la lista
                int metaC = topeC * 4 / 5, quitarC = rocolaOsSpCanciones.Count - metaC, quitadasC = 0;
                if (quitarC > 0)
                {
                    Dictionary<string, RocolaOsSpotifyCatalogoCancion> nuevaC = new Dictionary<string, RocolaOsSpotifyCatalogoCancion>(StringComparer.Ordinal);
                    List<string> fuera = new List<string>();
                    foreach (KeyValuePair<string, RocolaOsSpotifyCatalogoCancion> kv in rocolaOsSpCanciones)
                    {
                        if (quitadasC < quitarC && !uris.Contains(kv.Key)) { fuera.Add(kv.Key); quitadasC++; continue; }
                        nuevaC[kv.Key] = kv.Value;
                    }
                    rocolaOsSpCanciones = nuevaC;
                    lock (RocolaOsSpotifyCatalogoNombres.PorRuta) foreach (string u in fuera) RocolaOsSpotifyCatalogoNombres.PorRuta.Remove(u);
                }
                if (quitados > 0 || quitadasC > 0)
                {
                    RocolaOsSpPodados += quitados; RocolaOsSpPodadasCanciones += quitadasC;
                    RocolaOs.Apunta("spotify_catalogo", "memoria: se soltaron " + quitados.ToString(CultureInfo.InvariantCulture) + " discos y " + quitadasC.ToString(CultureInfo.InvariantCulture) + " canciones de lo que se vio antes (quedan "
                        + rocolaOsSpDiscos.Count.ToString(CultureInfo.InvariantCulture) + " y " + rocolaOsSpCanciones.Count.ToString(CultureInfo.InvariantCulture) + ")");
                }
            }
            catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "podar la memoria", ex); }
        }
        // el Album se va de todo lo que lo nombraba (sus canciones ya las saca la poda de canciones, si nadie mas las usa)
        private void SueltaAlbum(Album a)
        {
            rocolaOsSpDeDisco.Remove(a); rocolaOsSpDeArtista.Remove(a);
            rocolaOsSpLlenoSinExp.Remove(a); rocolaOsSpTodasOcultas.Remove(a);   // (2-12-2026, S2)
            if (rocolaOsSpPortadaDe != null) rocolaOsSpPortadaDe.Remove(a);
            if (rocolaOsSpPortadaBorrada != null) rocolaOsSpPortadaBorrada.Remove(a);
            if (rocolaOsSpPedidoElegido != null) rocolaOsSpPedidoElegido.Remove(a);
            rocolaOsSpFichaFallo.Remove(a);
            if (rocolaOsSpTarjetasAdelantadas != null) rocolaOsSpTarjetasAdelantadas.Remove(a);
            if (rocolaOsSpParedDe != null) rocolaOsSpParedDe.Remove(a);
        }

        // un disco que ya se conocia vuelve a aparecer y su portada se borro: otra vez (se baja de nuevo; los discos no cambian)
        private void RocolaOsSpotifyCatalogoPortadaPerdida(Album a)
        {
            KeyValuePair<string, string> p;
            if (rocolaOsSpPortadaBorrada == null || !rocolaOsSpPortadaBorrada.Remove(a) || rocolaOsSpPortadaDe == null || !rocolaOsSpPortadaDe.TryGetValue(a, out p)) return;
            RocolaOsSpotifyCatalogoPortada(a, p.Key, p.Value);
        }

        // ================================================================= las portadas ===============================================
        // Se bajan a /run/rocola-xp/spotify/portadas/<id>.jpg (en memoria; nunca al disco), varias a la vez y aparte de la API (no gastan su
        // cuota: vienen del servidor de imagenes de Spotify), y al llegar el disco toma su ruta y XP la lee como cualquier portada.
        private Dictionary<string, List<Album>> rocolaOsSpEsperanPortada;   // ruta -> los discos que la esperan
        // (30-11-2026, revision de sistema-48) las que fallaron para siempre (404/403 o sin reintentos): ruta -> cuando; no se vuelven a pedir en 10 min
        // (si no, cada busqueda que trajera ese disco la pedia otra vez). Solo el hilo de la pantalla; tope de 500 (se vacia si se pasa).
        private Dictionary<string, long> rocolaOsSpPortadaFallo;
        private const long RocolaOsSpPortadaFalloMs = 600000;

        private void RocolaOsSpotifyCatalogoPortada(Album a, string id, string url)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(id)) return;
            string nombre = id;
            foreach (char ch in id) if (!(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')) { nombre = "x" + ((uint)id.GetHashCode()).ToString("x8", CultureInfo.InvariantCulture); break; }
            string ruta = Path.Combine(RocolaOs.Run("rocola-xp/spotify/portadas"), nombre + ".jpg");
            (rocolaOsSpPortadaDe ?? (rocolaOsSpPortadaDe = new Dictionary<Album, KeyValuePair<string, string>>()))[a] = new KeyValuePair<string, string>(id, url);   // (A8: para volver a pedirla si el recorte la borra)
            if (File.Exists(ruta)) { a.CoverPath = ruta; return; }
            long fallo;
            if (rocolaOsSpPortadaFallo != null && rocolaOsSpPortadaFallo.TryGetValue(ruta, out fallo))
            {
                if (Environment.TickCount64 - fallo < RocolaOsSpPortadaFalloMs) return;
                rocolaOsSpPortadaFallo.Remove(ruta);
            }
            if (rocolaOsSpEsperanPortada == null) rocolaOsSpEsperanPortada = new Dictionary<string, List<Album>>(StringComparer.Ordinal);
            List<Album> esperan;
            if (rocolaOsSpEsperanPortada.TryGetValue(ruta, out esperan)) { if (!esperan.Contains(a)) esperan.Add(a); return; }
            rocolaOsSpEsperanPortada[ruta] = new List<Album> { a };
            RocolaOsSpotifyCatalogoPortadas.Baja(url, ruta);
        }
        // (la 53, L4) las que Siguiente dejo sin bajar: ya no se esperan (si el disco vuelve a salir, se piden otra vez solas)
        internal void RocolaOsSpotifyCatalogoDejoPortadas(List<string> rutas)
        {
            if (rocolaOsSpEsperanPortada == null) return;
            foreach (string r in rutas) rocolaOsSpEsperanPortada.Remove(r);
        }
        // (la 53, L4) false solo si el disco es de una pagina de la pared de un artista que NO es la que se mira (y no hay buscador encima): ese no se pide a XP;
        // al llegar a esa pagina, XP lee las de su pagina (RefreshAlbums). Todo lo demas (buscador, disco abierto, otras vistas), como antes.
        private bool RocolaOsSpotifyCatalogoSeVe(Album a)
        {
            RocolaOsSpotifyPared p = rocolaOsSpPared;
            if (p == null || searchOpen || currentLetter != RocolaOsSpotifyParedMarca) return true;
            int i = p.Lista.IndexOf(a);
            return i < 0 || i / PageSize == page;
        }
        internal void RocolaOsSpotifyCatalogoLlegoPortada(string ruta, bool bien)
        {
            List<Album> l;
            if (rocolaOsSpEsperanPortada == null || !rocolaOsSpEsperanPortada.TryGetValue(ruta, out l)) return;
            rocolaOsSpEsperanPortada.Remove(ruta);
            if (!bien)
            {
                if (rocolaOsSpPortadaFallo == null) rocolaOsSpPortadaFallo = new Dictionary<string, long>(StringComparer.Ordinal);
                if (rocolaOsSpPortadaFallo.Count >= 500) rocolaOsSpPortadaFallo.Clear();
                rocolaOsSpPortadaFallo[ruta] = Environment.TickCount64;
                return;
            }
            foreach (Album a in l) a.CoverPath = ruta;
            foreach (Album a in l) if (RocolaOsSpotifyCatalogoSeVe(a)) RequestCover(a, false, true);   // (la 53, L4: solo lo que se ve; lo demas lo lee XP al llegar a su pagina) (al decodificarla, XP la pone donde haga falta: ApplyArrivedCover)
            if (searchOpen) RocolaOsSpotifyCatalogoDatosJunta();
            if (albumView != null && albumView.Visible) albumView.Invalidate();
        }
        // (revision de mejoras del 24-11-2026, A6) DatosVer++ rehornea TODAS las tarjetas del buscador y se saltaba la junta de 120 ms de XP
        // (JuntaPortadasMs, Codigo/BuscadorPortadasGpu.cs): con 17 portadas llegando, 17 rehornadas. Ahora, como mucho una cada 120 ms: la que
        // llega tarde marca «sucio» y un reloj de una sola vez (el encargo vuelve al hilo de la pantalla) la sube al cumplirse el plazo. Cada
        // tarjeta que aun no tenia su portada la vuelve a preguntar igual (el DatosVer sube); solo se juntan los avisos.
        internal const int RocolaOsSpDatosJuntaMs = 120;
        private long rocolaOsSpDatosUltimoMs = long.MinValue / 2;
        private System.Threading.Timer rocolaOsSpDatosReloj;
        private bool rocolaOsSpDatosSucio;
        private void RocolaOsSpotifyCatalogoDatosJunta()
        {
            long ahora = Environment.TickCount64, falta = RocolaOsSpDatosJuntaMs - (ahora - rocolaOsSpDatosUltimoMs);
            if (falta <= 0)
            {
                rocolaOsSpDatosUltimoMs = ahora; rocolaOsSpDatosSucio = false;
                searchOverlay.DatosVer++; searchOverlay.Invalidate();
                return;
            }
            if (rocolaOsSpDatosSucio) return;   // (ya hay un reloj en camino)
            rocolaOsSpDatosSucio = true;
            if (rocolaOsSpDatosReloj != null) { try { rocolaOsSpDatosReloj.Dispose(); } catch { } }
            rocolaOsSpDatosReloj = new System.Threading.Timer(delegate
            {
                RocolaOs.Encarga("spotify_catalogo:portada_junta", delegate
                {
                    if (!rocolaOsSpDatosSucio) return;
                    rocolaOsSpDatosSucio = false; rocolaOsSpDatosUltimoMs = Environment.TickCount64;
                    if (searchOpen) { searchOverlay.DatosVer++; searchOverlay.Invalidate(); }
                });
            }, null, (int)Math.Max(1, falta), System.Threading.Timeout.Infinite);
        }
    }

    // LOS HILOS DE LAS PORTADAS DE SPOTIFY: de su servidor de imagenes (no gasta la cuota de la API), a /run; al llegar, la pantalla le pone la
    // ruta al disco (encargo «RocolaOs:spotify_catalogo:portada»).
    // (rapido-spotify) VARIAS A LA VEZ y LO ULTIMO QUE SE PIDIO PRIMERO. Antes, una a la vez y en el orden en que se pidieron: la pared de un
    // artista (17 portadas) se llenaba de una en una (con 120 ms por portada, la ultima a los 2,7 s de abrirla) y lo que pidio una busqueda
    // vieja iba delante de lo que se mira ahora. Ahora 6 hilos (lo que el navegador abre por servidor; esperan a la red, no gastan procesador,
    // con nice 19 como todo lo de fondo) y, de lo que espera, primero el ULTIMO LOTE (lo que la pantalla pidio en el mismo cuadro: la pagina
    // o la busqueda de ahora) y dentro de el en su orden (de arriba abajo). Lo que llega es lo mismo, al mismo archivo; solo antes.
    internal static class RocolaOsSpotifyCatalogoPortadas
    {
        // (6-12-2026, la 53, A7) con menos de 4 nucleos (el A4: 2), 3 hilos en vez de 6: esperan a la red, pero cada uno decodifica, escribe en /run y pide memoria
        internal static readonly int Hilos = Environment.ProcessorCount >= 4 ? 6 : 3;
        // (2-12-2026, C3) lo que puede tardar la bajada ENTERA de una portada (cabeceras y cuerpo); ROCOLA_SPOTIFY_PORTADA_TOPE_MS lo acorta en las pruebas
        private static readonly int TopeBajadaMs = TopeDeLaBajada();
        private static int TopeDeLaBajada() { int t; return int.TryParse(Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_PORTADA_TOPE_MS"), NumberStyles.Integer, CultureInfo.InvariantCulture, out t) && t >= 500 ? t : 15000; }
        internal sealed class Pedido { internal string Url, Ruta; internal long Lote, Orden; internal RocolaOsSpotifyPista Pista; }   // (la 53: internal para la prueba --prueba-portada-imagen, que baja sin hilos)
        private static readonly object cerrojo = new object();
        private static readonly List<Pedido> cola = new List<Pedido>();
        private static int hilos;
        private static long lote, orden, ultimoPedidoMs = long.MinValue / 2;
        private static string carpeta;
        internal static long Bajadas, Dejadas;
        private static List<string> soltadas;   // (la 53, L4) las rutas dejadas por Siguiente, para avisar fuera del cerrojo
        // (revision cuota-hilos-y-fallos de paredes-buscador, 2a pasada) LA QUE NO SE BAJO POR LA RED (sin red, el servidor caido: 5xx, 429):
        // antes se quedaba sin portada toda la sesion (el disco ya no la vuelve a pedir: queda esperandola). Ahora, otra vez a los 15 s y, si
        // tampoco, a los 60 s (al servidor de imagenes: no gasta la cuota de la API); despues, ya no. Un 404 o una de mas de 4 MB, no.
        private static readonly int[] reintentosMs = { 15000, 60000 };
        private static readonly List<KeyValuePair<long, Pedido>> luego = new List<KeyValuePair<long, Pedido>>();
        private static readonly Dictionary<string, int> intentos = new Dictionary<string, int>(StringComparer.Ordinal);
        // /run/rocola-xp/spotify/portadas/ (con «/» al final), desde que se baja la primera (antes, null: g43 no cambia nada)
        internal static string Carpeta { get { return Volatile.Read(ref carpeta); } }

        internal static void Baja(string url, string ruta)
        {
            lock (cerrojo)
            {
                // un lote: lo pedido en el mismo cuadro de la pantalla (las llamadas a menos de 30 ms una de otra)
                long ahora = Environment.TickCount64;
                if (ahora - ultimoPedidoMs > 30) lote++;
                ultimoPedidoMs = ahora;
                cola.Add(new Pedido { Url = url, Ruta = ruta, Lote = lote, Orden = ++orden });
                while (hilos < Hilos) { hilos++; RocolaOs.Hilo("spotify_portadas_" + hilos.ToString(CultureInfo.InvariantCulture), Corre); }
                Monitor.Pulse(cerrojo);
            }
        }
        // (spotify-11) la portada de una cancion de la fila, de lo que suena o de un celular (con su Pista, Lote 0: no se tira por vieja y no hace vieja a la
        // pagina que se mira). Va detras del ultimo lote de la pantalla y delante de lo demas, y como mucho 2 a la vez
        internal const int FijasALaVez = 2;
        private static int fijas;
        internal static void BajaFija(string url, string ruta, RocolaOsSpotifyPista pista)
        {
            lock (cerrojo)
            {
                cola.Add(new Pedido { Url = url, Ruta = ruta, Orden = ++orden, Pista = pista });
                while (hilos < Hilos) { hilos++; RocolaOs.Hilo("spotify_portadas_" + hilos.ToString(CultureInfo.InvariantCulture), Corre); }
                Monitor.Pulse(cerrojo);
            }
        }
        private static int Turno(Pedido p) { return p.Lote > 0 && p.Lote == lote ? 2 : p.Pista != null ? 1 : 0; }
        // la siguiente: la del ultimo lote y, dentro de el, la primera que se pidio (bajo el cerrojo)
        private static Pedido Siguiente()
        {
            // (la 53, L4) LO PEDIDO DE LOTES QUE YA PASARON se deja: con mas de 2 lotes mas nuevos esperando, lo viejo ya nadie lo mira (hojeando la pared de un artista
            // quedaban decenas de bajadas, decodificaciones y miniaturas de paginas que ya se dejaron, delante de la pagina que si se ve). Un reintento (Lote 0) no se deja.
            // Si el disco vuelve a salir, RocolaOsSpotifyCatalogoPortada la pide otra vez; aqui solo se avisa a la pantalla para que no quede «esperandola» (sin marcar fallo)
            for (int i = cola.Count - 1; i >= 0; i--)
                if (cola[i].Lote > 0 && cola[i].Lote < lote - 2)
                {
                    (soltadas ?? (soltadas = new List<string>())).Add(cola[i].Ruta);
                    intentos.Remove(cola[i].Ruta);
                    cola.RemoveAt(i); Dejadas++;
                }
            int mejor = -1;
            for (int i = 0; i < cola.Count; i++)
            {
                if (cola[i].Pista != null && fijas >= FijasALaVez) continue;
                if (mejor < 0) { mejor = i; continue; }
                int a = Turno(cola[i]), b = Turno(cola[mejor]);
                if (a > b || (a == b && (cola[i].Lote > cola[mejor].Lote || (cola[i].Lote == cola[mejor].Lote && cola[i].Orden < cola[mejor].Orden)))) mejor = i;
            }
            if (mejor < 0) return null;
            Pedido p = cola[mejor];
            cola.RemoveAt(mejor);
            return p;
        }
        private static void Corre()
        {
            while (true)
            {
                Pedido p;
                lock (cerrojo)
                {
                    while (true)
                    {
                        int espera = 10000;
                        long ahora = Environment.TickCount64;
                        for (int i = luego.Count - 1; i >= 0; i--)
                            if (luego[i].Key <= ahora) { Pedido x = luego[i].Value; x.Lote = 0; cola.Add(x); luego.RemoveAt(i); }   // (detras de lo nuevo)
                            else espera = (int)Math.Max(1, Math.Min(espera, luego[i].Key - ahora));
                        p = Siguiente();
                        if (soltadas != null && soltadas.Count > 0) { SueltaAviso(soltadas); soltadas = null; }
                        if (p != null) break;
                        Monitor.Wait(cerrojo, espera);
                    }
                    if (p.Pista != null) fijas++;
                }
                try { Baja(p); }
                finally { if (p.Pista != null) lock (cerrojo) { fijas--; Monitor.Pulse(cerrojo); } }
            }
        }
        // (la 53, L4) a la pantalla: esas ya no se esperan (no es un fallo: no se recuerda en la lista de fallos de 10 min)
        private static void SueltaAviso(List<string> rutas)
        {
            RocolaOs.Encarga("spotify_catalogo:portada_dejada", delegate { Form1 f = RocolaOs.LaRocola; if (f != null) f.RocolaOsSpotifyCatalogoDejoPortadas(rutas); });
        }
        internal static void Baja(Pedido p)
        {
            bool bien = false, otraVez = false, noEsImagen = false;
            try
            {
                // (spotify-11) la de una cancion puede haberla bajado ya la pantalla
                if (p.Pista != null && File.Exists(p.Ruta)) { Avisa(p, true, false); return; }
                string dir = Path.GetDirectoryName(p.Ruta);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string mini = Path.Combine(Path.GetDirectoryName(dir), "miniaturas");
                if (!Directory.Exists(mini)) Directory.CreateDirectory(mini);
                Volatile.Write(ref carpeta, dir.TrimEnd('/') + "/");
                // (2-12-2026, C3) EL CUERPO TAMBIEN CON TIEMPO: HttpClient.Timeout (15 s) solo vale hasta las cabeceras; despues el Read esperaba sin limite, y una red que se cae a mitad del
                // cuerpo (el wifi del bar) dejaba colgado para siempre uno de los 6 hilos (con 6 asi, ninguna portada mas en toda la sesion). Un limite de 15 s para TODA la bajada (la
                // senal corta tambien la lectura: ReadAsync con ella), y el que se pasa cuenta como fallo de red (otra vez a los 15 y 60 s)
                using (CancellationTokenSource tope = new CancellationTokenSource(TopeBajadaMs))
                using (HttpResponseMessage r = RocolaOsSpotifyCatalogoApi.Http.SendAsync(RocolaOsPortadaBytes.Pide(HttpMethod.Get, p.Url), HttpCompletionOption.ResponseHeadersRead, tope.Token).GetAwaiter().GetResult())   // (la 53, L3: Send sincrono no soporta HTTP/2 y lanza NotSupportedException; este hilo es propio, no del ThreadPool)   // (30-11-2026, revision) sin leer el cuerpo entero antes del tope
                {
                    RocolaOsSpotifyCatalogoApi.PortadaDe(p.Url);   // (el servidor de las portadas: Calienta abre su conexion al abrir el buscador)
                    if ((int)r.StatusCode == 200)
                    {
                        long cl = r.Content.Headers.ContentLength ?? 0;
                        if (cl > 4 * 1024 * 1024) throw new InvalidDataException("portada de mas de 4 MB");
                        byte[] b;
                        using (Stream s = r.Content.ReadAsStreamAsync(tope.Token).GetAwaiter().GetResult())
                        using (tope.Token.Register(delegate { try { s.Dispose(); } catch { } }))   // (por si un Read sincrono no atiende la senal: soltar el flujo lo despierta con una excepcion)
                        using (MemoryStream m = new MemoryStream())
                        {
                            byte[] buf = new byte[16384]; int n;
                            while ((n = s.ReadAsync(buf, 0, buf.Length, tope.Token).GetAwaiter().GetResult()) > 0) { m.Write(buf, 0, n); if (m.Length > 4 * 1024 * 1024) throw new InvalidDataException("portada de mas de 4 MB"); }
                            b = m.ToArray();
                        }
                        // (la 53, L2) una respuesta 200 que no es una imagen no se guarda: sale como fallo y se vuelve a pedir pasados 10 min
                        if (!RocolaOsPortadaBytes.EsImagen(b, b.Length) || (p.Pista != null && (b[0] != 0xFF || b[1] != 0xD8))) throw new RocolaOsNoEsImagen();   // (la de una cancion, JPEG: asi la sirve el celular)
                        // (cada hilo con su archivo de paso: dos pedidos de la misma ruta -un reintento y uno nuevo- no se pisan)
                        string t = p.Ruta + ".t" + Environment.CurrentManagedThreadId.ToString(CultureInfo.InvariantCulture);
                        File.WriteAllBytes(t, b);
                        File.Move(t, p.Ruta, true);
                        bien = true;
                        Interlocked.Increment(ref Bajadas);
                    }
                    else
                    {
                        int cod = (int)r.StatusCode;
                        otraVez = cod >= 500 || cod == 429;
                        // (revision: como mucho un renglon igual cada 10 min; sin red, cada disco que llega diria lo mismo)
                        RocolaOsSpotifyCatalogoApi.ApuntaCallado("una portada no se bajo (" + cod.ToString(CultureInfo.InvariantCulture) + ")");
                    }
                }
            }
            catch (Exception ex)
            {
                noEsImagen = ex is RocolaOsNoEsImagen;
                otraVez = !(ex is InvalidDataException || noEsImagen);   // (la de mas de 4 MB, no: es la misma la proxima vez)
                RocolaOsSpotifyCatalogoApi.ApuntaCallado("una portada no se bajo (" + ex.GetType().Name + ")");
            }
            bool reencolada = false;
            if (otraVez)
                lock (cerrojo)
                {
                    int n; intentos.TryGetValue(p.Ruta, out n);
                    if (n < reintentosMs.Length) { intentos[p.Ruta] = n + 1; luego.Add(new KeyValuePair<long, Pedido>(Environment.TickCount64 + reintentosMs[n], p)); Monitor.Pulse(cerrojo); reencolada = true; }
                    else intentos.Remove(p.Ruta);
                }
            else if (!bien) lock (cerrojo) intentos.Remove(p.Ruta);
            if (bien) lock (cerrojo) intentos.Remove(p.Ruta);
            if (bien || !reencolada) Avisa(p, bien, noEsImagen);
        }
        // (ya no se va a intentar mas) a la pantalla: al disco que la espera y, si es de una cancion, a la fila y a lo que suena
        private static void Avisa(Pedido p, bool bien, bool noEsImagen)
        {
            string ruta = p.Ruta; RocolaOsSpotifyPista pista = p.Pista;
            if (pista != null && !noEsImagen) RocolaOsSpotify.SueltaPortada(ruta);
            if (pista != null && !bien) RocolaOsSpotify.Apunta(noEsImagen ? "la portada de " + pista.Uri + " no es un JPEG: no se usa" : "no se pudo bajar la portada de " + pista.Uri);
            RocolaOs.Encarga("spotify_catalogo:portada", delegate
            {
                Form1 f = RocolaOs.LaRocola;
                if (f == null) return;
                f.RocolaOsSpotifyCatalogoLlegoPortada(ruta, bien);
                if (bien && pista != null) f.RocolaOsSpotifyPortadaLlego(pista, ruta);
            });
        }
    }

    // EL RECORTE DE /run (A8): suma portadas y miniaturas de Spotify y borra lo mas viejo si pasan del tope
    internal static class RocolaOsSpotifyCatalogoRecorte
    {
        internal const long TopeBytes = 150L * 1024 * 1024;
        // (6-12-2026, la 53, A6) /run es memoria y en el A4 Linux solo tiene 2 442 MB: el recorte va cada 10 min (antes cada hora y solo al abrir el buscador) y, con
        // poca memoria (menos de 3 GB en total o menos de 512 MB disponibles), el tope baja a 60 MB. Lo que se borra se vuelve a bajar si reaparece (como antes).
        internal const long TopePocaMemoriaBytes = 60L * 1024 * 1024, PocaMemoriaTotalKb = 3L * 1024 * 1024, PocaMemoriaDisponibleKb = 512L * 1024;
        internal const long CadaMs = 600000, RecienteMs = 30 * 60 * 1000;
        // el tope segun la memoria (de /proc/meminfo, en kB; -1: no se sabe)
        internal static long TopeSegunMemoria(long totalKb, long disponibleKb)
        {
            if ((totalKb > 0 && totalKb < PocaMemoriaTotalKb) || (disponibleKb >= 0 && disponibleKb < PocaMemoriaDisponibleKb)) return TopePocaMemoriaBytes;
            return TopeBytes;
        }
        internal static void LeeMemoria(out long totalKb, out long disponibleKb)
        {
            totalKb = -1; disponibleKb = -1;
            try
            {
                foreach (string l in File.ReadLines("/proc/meminfo"))
                {
                    if (l.StartsWith("MemTotal:", StringComparison.Ordinal)) totalKb = Kb(l);
                    else if (l.StartsWith("MemAvailable:", StringComparison.Ordinal)) disponibleKb = Kb(l);
                    if (totalKb >= 0 && disponibleKb >= 0) break;
                }
            }
            catch { }
        }
        private static long Kb(string l)
        {
            int i = l.IndexOf(':'); if (i < 0) return -1;
            string v = l.Substring(i + 1).Trim(); int e = v.IndexOf(' '); if (e > 0) v = v.Substring(0, e);
            long n; return long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : -1;
        }
        private static long ultimo = long.MinValue / 2;
        private static int corriendo;
        // desde la pantalla: toca? (cada 10 min; la primera vez de la sesion, al primer latido con el modo puesto)
        internal static bool Toca()
        {
            long ahora = Environment.TickCount64;
            if (ahora - ultimo < CadaMs || Volatile.Read(ref corriendo) != 0) return false;
            ultimo = ahora;
            return true;
        }
        internal static void Lanza(HashSet<string> protegidas, Action<HashSet<string>> alTerminar)
        {
            if (Interlocked.Exchange(ref corriendo, 1) != 0) return;
            RocolaOs.Hilo("spotify_recorte", delegate
            {
                try
                {
                    string portadas = RocolaOs.Run("rocola-xp/spotify/portadas"), mini = RocolaOs.Run("rocola-xp/spotify/miniaturas");
                    long memT, memD; LeeMemoria(out memT, out memD);
                    long tope = TopeSegunMemoria(memT, memD);
                    string env = Environment.GetEnvironmentVariable("ROCOLA_SPOTIFY_RECORTE_BYTES");   // (las pruebas)
                    long t; if (!string.IsNullOrEmpty(env) && long.TryParse(env, NumberStyles.Integer, CultureInfo.InvariantCulture, out t) && t > 0) tope = t;
                    HashSet<string> borradas = Recorta(portadas, mini, protegidas, tope, RecienteMs);
                    if (borradas.Count > 0) alTerminar(borradas);
                }
                catch (Exception ex) { RocolaOs.Falla("spotify_recorte", "al recortar", ex); }
                finally { Volatile.Write(ref corriendo, 0); }
            });
        }
        // devuelve las rutas de PORTADAS borradas (las miniaturas no se nombran: XP las rehace si faltan)
        internal static HashSet<string> Recorta(string portadas, string miniaturas, HashSet<string> protegidas, long tope, long recienteMs)
        {
            HashSet<string> borradas = new HashSet<string>(StringComparer.Ordinal);
            List<KeyValuePair<DateTime, FileInfo>> l = new List<KeyValuePair<DateTime, FileInfo>>();
            long total = 0;
            foreach (string dir in new[] { portadas, miniaturas })
            {
                if (dir == null || !Directory.Exists(dir)) continue;
                foreach (string ruta in Directory.EnumerateFiles(dir))
                {
                    string n = Path.GetFileName(ruta);
                    if (n.IndexOf(".t", StringComparison.Ordinal) >= 0 || n.EndsWith(".n", StringComparison.Ordinal)) continue;   // (las que se estan bajando)
                    try
                    {
                        FileInfo f = new FileInfo(ruta);
                        DateTime cuando = f.LastWriteTimeUtc > f.LastAccessTimeUtc ? f.LastWriteTimeUtc : f.LastAccessTimeUtc;
                        l.Add(new KeyValuePair<DateTime, FileInfo>(cuando, f));
                        total += f.Length;
                    }
                    catch { }
                }
            }
            if (total <= tope) return borradas;
            l.Sort((a, b) => a.Key.CompareTo(b.Key));
            DateTime limite = DateTime.UtcNow.AddMilliseconds(-recienteMs);
            string dirPortadas = portadas == null ? null : Path.GetFullPath(portadas).TrimEnd('/');
            foreach (KeyValuePair<DateTime, FileInfo> kv in l)
            {
                if (total <= tope || kv.Key > limite) break;   // (de ahi en adelante todo es reciente)
                bool dePortada = dirPortadas != null && string.Equals(kv.Value.DirectoryName, dirPortadas, StringComparison.Ordinal);
                if (dePortada && protegidas != null && (protegidas.Contains(kv.Value.FullName) || protegidas.Contains(Path.Combine(portadas, kv.Value.Name)))) continue;
                try { long len = kv.Value.Length; kv.Value.Delete(); total -= len; if (dePortada) borradas.Add(Path.Combine(portadas, kv.Value.Name)); }
                catch { }
            }
            return borradas;
        }
    }
}
