// EL DISCO DORADO (buscador nuevo, encargo D; REDISENO_BUSCADOR/PROPUESTA.md, V5 y V6; el dueno, 1-12-2026: «haciendo que aparezca en la primera
// casilla un disco que pone las top canciones del artista segun Spotify, este disco brillara en dorado»; aprobado: el dibujo A «disco de oro» y 20
// canciones; 15-12-2026, el dueno: «las mejores 10 canciones del artista»: ahora 10). Una parte de Form1, encima de las paredes del buscador (RocolaOs.SpotifyCatalogoParedes.cs).
//   - LA CASILLA: la PRIMERA de la pared de un artista que Spotify conoce (la del artista solo de Spotify y la pared unida: ahora el dorado va
//     ANTES de tus discos) es «Lo mejor de ARTISTA». Sustituye a «Canciones de ARTISTA» y al atajo «LAS MEJORES CANCIONES DE…» (que se quitaron:
//     era la misma peticion y la misma lista). En la pared de un artista que Spotify no conoce (solo tus discos) y en «Todos los discos de…», no hay.
//   - QUE CANCIONES: la misma peticion de siempre (search q=artist:"NOMBRE" type=track, de 10 en 10, en el orden de Spotify). Las 10 PRIMERAS (antes 20) que
//     son de ese artista (por el id de artista de la pista: EsDeArtista) y sin la misma cancion en otra edicion (la clave de titulo base y marcas
//     de version, la de la sustitucion): con UNA pagina basta; si tras filtrar quedan menos de 10 se pide una segunda y, si hace falta, una tercera y una cuarta, nunca mas.
//     En SU ORDEN (no «las tuyas primero»). Una cancion que TIENES en tu disco (el mismo titulo y la misma duracion con holgura) sale en su sitio
//     pero suena desde tu MP3, con su credito de siempre (su Track va con tu disco de verdad: g673). Numeradas 1 a N («01 Titulo»).
//   - COMO SE VE: portada dibujada (RocolaOs.DiscoDoradoCubierta.cs); el rotulo de la casilla «LO MEJOR DE ARTISTA» (g670: AlbumLabel); la ficha
//     rapida de XP dice «Lo mejor de ARTISTA» y, debajo, «Sus mas conocidas segun Spotify» (el artista y el nombre del disco, tal cual); el disco
//     abierto, «★ Lo mejor de ARTISTA» (g671); el halo dorado que late y el destello (g672).
//   - EL INTERRUPTOR: funcion «disco_dorado» (encendida de fabrica; vale desde el siguiente arranque, como toda funcion). Apagada, sin ROCOLA_OS o
//     sin el modo Spotify: la primera casilla es el mismo disco con las mismas canciones (y su misma regla de no repetir ni de otros artistas) pero
//     dibujado como un disco cualquiera: «ARTISTA - Lo mejor» con la foto del artista de portada, sin halo ni dorado.
//   - LA CUOTA: 1 peticion de 10 al entrar (2, 3 o 4 solo si el filtro lo pide; antes 2 siempre, 15-12-2026); la primera se adelanta si la casilla se queda elegida (g52). Se
//     usa la memoria de paginas de siempre (RocolaOsSpotifyCatalogoApi.PaginaYa): su duracion no cambia aqui.
// Ganchos: g670 (el rotulo), g671 (el titulo del disco abierto), g672 (el destello y donde va el aura), g673 (la cancion tuya con su disco), g674 (el
// aura, detras de la rejilla), g675 (el contorno dorado de la elegida), g676 (el rotulo en dorado), g677 (la ficha), g678 (el renglon de debajo del
// titulo), g679 (los circulos de oro de la lista) y g665 (sus cifras oscuras); los de dibujo, en RocolaOs.DiscoDoradoCubierta.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Threading;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsDoradoFuncion = "disco_dorado";
        private const int RocolaOsDoradoCanciones = 10;         // las que trae el disco dorado (15-12-2026, el dueno: «las mejores 10 canciones del artista»; antes 20)
        private const int RocolaOsDoradoPeticiones = 4;         // como mucho, de 10 en 10
        private const int RocolaOsDoradoToleranciaMs = 10000;   // tu cancion y la de Spotify: la misma duracion con esta holgura (si se sabe de las dos)

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsDoradoRegistra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsDoradoFuncion,
                Que = "el disco dorado: la primera casilla de la pared de un artista del buscador, «Lo mejor de ARTISTA» (sus 10 canciones mas conocidas segun Spotify), con su halo dorado (buscador nuevo, 1-12-2026)",
                DeFabrica = true,
                // (revision 52, B4) la portada dorada (512x512, PNG) se hornea de fondo al arrancar, no en el hilo de la pantalla la primera vez que se abre una pared de artista
                Arranca = f => { RocolaOs.Hilo("dorado-hornea", delegate { f.RocolaOsDoradoPortada(); }); },
            });
        }

        // ¿VA el disco dorado? La funcion encendida (sin ROCOLA_OS, no). Sin el modo Spotify no hay paredes del buscador: no se llama
        private static bool RocolaOsDoradoVa { get { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsDoradoFuncion); } }

        // los discos dorados de esta sesion, con el nombre de su artista (se leen desde el dibujo de la casilla: con cerrojo)
        private static readonly Dictionary<Album, string> RocolaOsDoradoAlbumes = new Dictionary<Album, string>();
        private static bool RocolaOsDoradoEs(Album a)
        {
            if (a == null) return false;
            lock (RocolaOsDoradoAlbumes) return RocolaOsDoradoAlbumes.ContainsKey(a);
        }
        private static string RocolaOsDoradoNombre(Album a)
        {
            if (a == null) return null;
            string n;
            lock (RocolaOsDoradoAlbumes) return RocolaOsDoradoAlbumes.TryGetValue(a, out n) ? n : null;
        }
        // g670 (Form1.Biblioteca.cs, AlbumLabel): el rotulo de la casilla («LO MEJOR DE ARTISTA»); null = el de XP
        private static string RocolaOsDoradoRotulo(Album a)
        {
            string n = RocolaOsDoradoNombre(a);
            return n == null ? null : ("Lo mejor de " + n).ToUpperInvariant();
        }
        // g671 (Form1.Biblioteca.cs, EnterAlbum): el titulo del disco abierto («★ Lo mejor de ARTISTA» en dorado claro, con su renglon de debajo:
        // g678); los demas, el de XP y en blanco
        internal static volatile bool RocolaOsDoradoAbierto;
        private static readonly Color RocolaOsDoradoClaro = Color.FromArgb(0xff, 0xf1, 0xb8), RocolaOsDoradoOro = Color.FromArgb(0xf4, 0xc5, 0x42);
        // (con un video, g671 la llama con a = null: el titulo de XP, en blanco y sin lo dorado de la lista, aunque el disco abierto antes fuera el dorado)
        private string RocolaOsDoradoTitulo(Album a, string deXp)
        {
            string n = RocolaOsDoradoNombre(a);
            RocolaOsDoradoAbierto = n != null;
            if (lblAlbum != null) lblAlbum.ForeColor = n != null ? RocolaOsDoradoClaro : Color.White;
            return n == null ? deXp : "★ Lo mejor de " + n;
        }
        // g678 (Form1.Video.cs, al lado de la etiqueta del disco): el renglon de debajo del titulo del disco dorado
        private RotuloVista rocolaOsDoradoSub;
        private void RocolaOsDoradoSubtitulo(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio)
        {
            if (!RocolaOsDoradoEs(currentAlbum) || lblAlbum == null) return;
            if (rocolaOsDoradoSub == null)
            {
                rocolaOsDoradoSub = new RotuloVista { Text = "Sus canciones más conocidas, en el orden de Spotify" };
                rocolaOsDoradoSub.Font = Bold(12f); rocolaOsDoradoSub.TextAlign = lblAlbum.TextAlign;
            }
            Rectangle b = lblAlbum.Bounds;
            DrawLabelOverlay(g, ajuste, copia, medio, rocolaOsDoradoSub, Color.FromArgb(0xa6, 0xb4, 0xdc), new RectangleF(b.X + 2, b.Y + 30, b.Width, 20));
        }
        // g676 (CaratulasSeparadasGpu.cs, el rotulo de la casilla): el pincel del rotulo; el del disco dorado, en dorado
        private static SKPaint rocolaOsDoradoPincel;
        private static SKPaint RocolaOsDoradoPincel(Album a, SKPaint deXp)
        {
            if (!RocolaOsDoradoEs(a)) return deXp;
            return rocolaOsDoradoPincel ?? (rocolaOsDoradoPincel = new SKPaint { Color = RocolaOsDoradoOro.Sk() });
        }
        // g677 (PantallaVivaGpu.cs, PintaFicha): el titulo de la ficha de XP del disco dorado («Lo mejor», con el artista debajo), en dorado claro
        private static Color RocolaOsDoradoFichaColor(string artista, string disco, Color deXp)
        {
            if (artista != "Lo mejor" || string.IsNullOrEmpty(disco)) return deXp;
            lock (RocolaOsDoradoAlbumes) foreach (string n in RocolaOsDoradoAlbumes.Values) if (n == disco) return RocolaOsDoradoClaro;
            return deXp;
        }
        // g673 (Form1.cs, AddSong): una cancion tuya dentro del disco dorado se pide con su disco de verdad (la portada, el genero, lo de «sonando» y
        // lo mas pedido son de el, no de la lista). Las de Spotify y las de los demas discos, el disco que dan.
        private static Album RocolaOsDoradoDisco(Track t, Album disc)
        {
            RocolaOsPistaDorada p = t as RocolaOsPistaDorada;
            return p != null && p.Real != null ? p.Real : disc;
        }

        // una cancion TUYA dentro del disco dorado: la misma pista (su archivo) con el numero de su lugar en la lista
        private sealed class RocolaOsPistaDorada : Track
        {
            internal Album Real;
            internal int Numero;
            internal string Muestra;   // el titulo que da Spotify: es SU lista (y el nombre de tu archivo puede traer su numero de pista, «04 Cancion»)
            public override string ToString() { return !string.IsNullOrEmpty(Muestra) ? Muestra : (base.ToString() ?? ""); }
        }

        // lo que queda por traer de cada disco dorado (o de su gemelo, el disco «Lo mejor» de la funcion apagada)
        private sealed class RocolaOsSpotifyCancionesDe
        {
            internal string ArtistaId, Nombre;
            internal int Siguiente, Total = -1, Pedidas;
            internal bool Pidiendo, Acabado;
            internal string Crudas;   // (la 53, A3) los «items» que trajo cada pagina («5+10+10»), para el renglon final de la bitacora
            internal readonly HashSet<string> Vistas = new HashSet<string>(StringComparer.Ordinal);   // las canciones ya puestas (por titulo base y marcas de version)
            internal Dictionary<string, List<KeyValuePair<Track, Album>>> Tuyas;                      // tus canciones de ese artista, por esa clave (se arma al llegar la primera pagina)
            internal Dictionary<string, List<KeyValuePair<Track, Album>>> TuyasSinNumero;             // y por la clave de su titulo sin el numero de pista de delante («04 Titulo»)
            internal readonly HashSet<Track> Usadas = new HashSet<Track>();
        }
        private Dictionary<Album, RocolaOsSpotifyCancionesDe> rocolaOsSpCancionesDe;

        // ================================================================= la casilla ====================================================

        // LA CASILLA (de RocolaOsSpotifyAbrePared): el disco «Lo mejor de ARTISTA». Uno por artista y por modo; sus canciones se piden al entrar
        private Album RocolaOsSpotifyCancionesAlbum(string artistaId, string nombre, string portadaUrl)
        {
            bool oro = RocolaOsDoradoVa;
            // (2-12-2026, S2) con «Ocultar las canciones explicitas» encendido es OTRO disco (su lista se arma sin ellas): al cambiar el interruptor, la siguiente pared que se abre
            // trae el suyo, sin tocar el de la que ya esta en pantalla
            string clave = (oro ? "oro:" : "mejor:") + artistaId + (RocolaOsSpotifyExplicitas.Encendida ? ":sinexp" : ""), n = nombre ?? "";
            Album a;
            if (!rocolaOsSpDiscos.TryGetValue(clave, out a))
            {
                // el dorado: el artista dice «Lo mejor» y el disco el NOMBRE del artista (asi lo ensena la ficha de XP, sin cortar el titulo: lo
                // largo es solo el nombre); sin el: «X - Lo mejor», como un disco cualquiera
                a = oro ? new Album { Folder = RocolaOsSpotifyCarpeta + clave, Name = n, Artist = "Lo mejor", Letter = RocolaOsSpotifyMarca }
                        : new Album { Folder = RocolaOsSpotifyCarpeta + clave, Name = "Lo mejor", Artist = n, Letter = RocolaOsSpotifyMarca };
                rocolaOsSpDiscos[clave] = a;
                rocolaOsSpDeDisco[a] = new RocolaOsSpotifyCatalogoDisco { Id = artistaId, Uri = "spotify:artist:" + artistaId, Nombre = a.Name, Artista = n, PortadaUrl = portadaUrl, Tipo = "canciones" };
                if (oro) { lock (RocolaOsDoradoAlbumes) RocolaOsDoradoAlbumes[a] = n; a.CoverPath = RocolaOsDoradoPortada(); }
                else RocolaOsSpotifyCatalogoPortada(a, "artista-" + artistaId, portadaUrl);
                if (rocolaOsSpCancionesDe == null) rocolaOsSpCancionesDe = new Dictionary<Album, RocolaOsSpotifyCancionesDe>();
                rocolaOsSpCancionesDe[a] = new RocolaOsSpotifyCancionesDe { ArtistaId = artistaId, Nombre = n };
            }
            else if (oro && (string.IsNullOrEmpty(a.CoverPath) || !System.IO.File.Exists(a.CoverPath))) a.CoverPath = RocolaOsDoradoPortada();   // (el recorte de /run la pudo borrar)
            return a;
        }
        // (g52) se quedo elegida en la pared: su 1a pagina, para que la ficha y el letrero de XP digan cuantas trae (lo demas, al entrar)
        private void RocolaOsSpotifyCancionesPrevista(Album a)
        {
            RocolaOsSpotifyCancionesDe c;
            if (rocolaOsSpCancionesDe != null && rocolaOsSpCancionesDe.TryGetValue(a, out c) && c.Siguiente == 0) RocolaOsSpotifyCancionesSigue(a, c);
        }

        // ================================================================= sus canciones =================================================

        // la siguiente pagina de 10, si alguien esta dentro (o la primera, de adelanto) y faltan canciones: hasta 10 (la 2.a pagina solo si tras filtrar quedan menos de 10), y 4 peticiones como mucho
        private void RocolaOsSpotifyCancionesSigue(Album a, RocolaOsSpotifyCancionesDe c)
        {
            if (c.Pidiendo || c.Acabado) return;
            if (a.Tracks.Count >= RocolaOsDoradoCanciones || c.Pedidas >= RocolaOsDoradoPeticiones) { c.Acabado = true; return; }
            int tope = c.Total >= 0 ? Math.Min(c.Total, RocolaOsSpotifyCatalogoApi.TopeCanciones) : RocolaOsSpotifyCatalogoApi.TopeCanciones;
            if (c.Siguiente >= tope) { c.Acabado = true; return; }
            c.Pidiendo = true;
            int desde = c.Siguiente;
            Action<object, string> listo = delegate (object r, string error)
            {
                RocolaOs.Encarga("spotify_catalogo:canciones", delegate
                {
                    // (la 53, A2) nadie lo miraba ya (el cursor se fue y no se entro): no salio a la red; se podra pedir otra vez si el cursor vuelve
                    if (error == RocolaOsSpotifyCatalogoApi.Dejada)
                    {
                        c.Pidiendo = false; if (rocolaOsSpPedidoElegido != null) rocolaOsSpPedidoElegido.Remove(a);
                        if (panelSongs.Visible && ReferenceEquals(currentAlbum, a)) RocolaOsSpotifyCancionesSigue(a, c);   // (se entro justo despues: ahora si lo espera alguien)
                        return;
                    }
                    RocolaOsSpotifyLlegaronCanciones(a, c, desde, r as RocolaOsSpotifyCatalogoPagina, error);
                });
            };
            Func<bool> sigue = delegate { return ReferenceEquals(Volatile.Read(ref rocolaOsSpMirado), a) || ReferenceEquals(Volatile.Read(ref currentAlbum), a); };
            RocolaOsSpotifyCatalogoPagina ya = RocolaOsSpotifyCatalogoApi.PaginaYa(RocolaOsSpotifyCatalogoApi.ParedCanciones, c.Nombre, desde);
            if (ya != null) { RocolaOsSpotifyAdelantaSiguiente(a, c, desde, ya, sigue); listo(ya, null); return; }
            RocolaOsSpotifyCatalogoApi.PidePagina(RocolaOsSpotifyCatalogoApi.ParedCanciones, c.Nombre, desde, delegate (object r, string error)
            {
                RocolaOsSpotifyAdelantaSiguiente(a, c, desde, r as RocolaOsSpotifyCatalogoPagina, sigue);   // (la 53, A1: aqui, en el hilo del catalogo: antes de pasar por la pantalla)
                listo(r, error);
            }, sigue);
        }
        // (la 53, A1) LA PAGINA SIGUIENTE DEL DISCO DORADO SALE SIN ESPERAR A LA PANTALLA, SOLO CON ALGUIEN DENTRO (la ficha de la pared sigue pidiendo solo la 1a): en cuanto llega una pagina (en el hilo del catalogo) se pide la que sigue, solo para la memoria
        // del cliente (sin respuesta que procesar: no toca nada de la pantalla); cuando la pantalla termina con la de antes y pide la siguiente, ya esta (PaginaYa) y se pide la que sigue de esa.
        // Hasta 4 peticiones y 50 de offset, como siempre; solo si aun con todas las canciones de la pagina que llego (y las de antes) no se llega a las 10. Lee solo c.Nombre/c.Pedidas (no cambian a la vez)
        private void RocolaOsSpotifyAdelantaSiguiente(Album a, RocolaOsSpotifyCancionesDe c, int desde, RocolaOsSpotifyCatalogoPagina pg, Func<bool> sigue)
        {
            try
            {
                if (pg == null || pg.Crudos == 0 || !(panelSongs.Visible && ReferenceEquals(Volatile.Read(ref currentAlbum), a)) || a.Tracks.Count + pg.Canciones.Count >= RocolaOsDoradoCanciones || RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.SinRed) return;
                int siguiente = desde + RocolaOsSpotifyCatalogoApi.PorPaginaPared;
                if (siguiente >= Math.Min(pg.Total, RocolaOsSpotifyCatalogoApi.TopeCanciones) || c.Pedidas + 2 > RocolaOsDoradoPeticiones) return;
                if (RocolaOsSpotifyCatalogoApi.PaginaYa(RocolaOsSpotifyCatalogoApi.ParedCanciones, c.Nombre, siguiente) != null) return;
                RocolaOsSpotifyCatalogoApi.PidePagina(RocolaOsSpotifyCatalogoApi.ParedCanciones, c.Nombre, siguiente, null, sigue);
            }
            catch { }
        }
        private void RocolaOsSpotifyLlegaronCanciones(Album a, RocolaOsSpotifyCancionesDe c, int desde, RocolaOsSpotifyCatalogoPagina pg, string error)
        {
            c.Pidiendo = false;
            bool dentro = panelSongs.Visible && ReferenceEquals(currentAlbum, a);
            if (pg == null)
            {
                RocolaOsSpotifyCatalogoApi.ApuntaCallado("no llegaron las canciones del artista: " + (error ?? "sin respuesta"));
                if (dentro && a.Tracks.Count == 0) { RocolaOsSpotifyCatalogoAviso(RocolaOsSpDisp.Aviso); rocolaOsSpFichaFallo.Add(a); RocolaOsFichaFilaRefresca(a); }
                return;
            }
            if (desde != c.Siguiente) return;   // (ya estaba)
            c.Total = pg.Total;
            if (c.Tuyas == null) c.Tuyas = RocolaOsDoradoTusCanciones(c.Nombre, out c.TuyasSinNumero);
            int filtradas = 0, repetidas = 0, tuyas = 0, ocultas = 0;
            bool sinExp = RocolaOsSpotifyExplicitas.Encendida;   // (2-12-2026, S2)
            foreach (RocolaOsSpotifyCatalogoCancion t in pg.Canciones)
            {
                if (a.Tracks.Count >= RocolaOsDoradoCanciones) break;
                if (t == null || string.IsNullOrEmpty(t.Uri)) continue;
                // solo las canciones donde el artista esta entre los de la pista: sin versiones de otros ni lo que la busqueda de texto trae de mas
                if (!RocolaOsSpotifyEdiciones.EsDeArtista(t, c.ArtistaId, c.Nombre)) { filtradas++; continue; }
                // la misma cancion en otra edicion del disco (o en un sencillo, o en un recopilatorio) no entra otra vez
                // (2-12-2026, S2) una explicita escondida NO gasta el titulo: si su otra edicion es la limpia, esa si entra. Y una explicita que tienes TU en MP3 se queda en su sitio
                // (suena desde tu archivo: tu musica no cambia); las demas, fuera
                bool oculta = RocolaOsSpotifyExplicitas.Oculta(t, sinExp);
                string claveT = RocolaOsDoradoClave(t.Titulo);
                if (oculta ? c.Vistas.Contains(claveT) : !c.Vistas.Add(claveT)) { repetidas++; continue; }
                int numero = a.Tracks.Count + 1;
                Album real;
                Track mia = RocolaOsDoradoTuya(c, t, out real);
                if (oculta && mia == null) { ocultas++; continue; }
                if (oculta) c.Vistas.Add(claveT);
                if (mia != null)
                {
                    // tuya: en su sitio de la lista, pero suena desde tu MP3 (su disco de verdad, g673)
                    a.Tracks.Add(new RocolaOsPistaDorada { Path = mia.Path, Artist = mia.Artist, Title = mia.Title, Album = mia.Album, Genre = mia.Genre, Real = real, Numero = numero, Muestra = (t.Titulo ?? "").Trim() });
                    tuyas++;
                }
                else
                {
                    // la ruta propia dice su lugar en la lista («NN Titulo»); su Uri de I6 no cambia: PONER la pide igual
                    string ruta = t.Uri + "#" + c.ArtistaId;
                    rocolaOsSpCanciones[ruta] = t;
                    lock (RocolaOsSpotifyCatalogoNombres.PorRuta) RocolaOsSpotifyCatalogoNombres.PorRuta[ruta] = t.Titulo;   // (sin numero: el circulo de la fila ya lo dice)
                    a.Tracks.Add(new Track { Path = ruta, Artist = t.Artista ?? "", Title = t.Titulo ?? "", Album = t.Disco ?? "", Genre = "" });
                }
            }
            if (filtradas > 0 || repetidas > 0 || ocultas > 0)
                RocolaOs.Apunta("spotify_catalogo", "«" + (RocolaOsDoradoEs(a) ? "Lo mejor de " + c.Nombre : a.Artist) + "»: de la pagina " + (desde / RocolaOsSpotifyCatalogoApi.PorPaginaPared + 1).ToString(CultureInfo.InvariantCulture) + " se quitan " +
                    filtradas.ToString(CultureInfo.InvariantCulture) + " que no son de " + c.Nombre + ", " + repetidas.ToString(CultureInfo.InvariantCulture) + " repetidas de otra edicion"
                    + (ocultas > 0 ? " y " + ocultas.ToString(CultureInfo.InvariantCulture) + " explicitas (o sin saber si lo son)" : ""));
            c.Pedidas++;
            c.Siguiente = desde + RocolaOsSpotifyCatalogoApi.PorPaginaPared;
            // (7-12-2026, la 53, A3) UNA PAGINA CON MENOS DE 10 NO ES EL FIN DE LA LISTA: con «market» Spotify quita lo que no se puede tocar DESPUES de paginar, asi que la 1a pagina
            // de «Lo mejor de Banda San Miguel» traia 5 y el disco se quedaba con 5 canciones. El fin es una pagina SIN NADA (Crudos == 0), pasar del «total» que dice Spotify
            // o los topes de siempre (10 canciones, 4 peticiones, 50 de offset)
            string fin = null;
            if (pg.Crudos == 0) fin = "vacia";
            else if (c.Siguiente >= Math.Min(c.Total, RocolaOsSpotifyCatalogoApi.TopeCanciones)) fin = "total";
            else if (a.Tracks.Count >= RocolaOsDoradoCanciones) fin = "diez";
            else if (c.Pedidas >= RocolaOsDoradoPeticiones) fin = "tope";
            if (fin != null) c.Acabado = true;
            c.Crudas = (c.Crudas == null ? "" : c.Crudas + "+") + pg.Crudos.ToString(CultureInfo.InvariantCulture);
            if (c.Acabado)
                RocolaOs.Apunta("spotify_catalogo", "«" + (RocolaOsDoradoEs(a) ? "Lo mejor de " + c.Nombre : a.Artist) + "»: " + a.Tracks.Count.ToString(CultureInfo.InvariantCulture) + " canciones (" + tuyas.ToString(CultureInfo.InvariantCulture) + " tuyas, en " +
                    c.Pedidas.ToString(CultureInfo.InvariantCulture) + " paginas) [Total " + c.Total.ToString(CultureInfo.InvariantCulture) + ", Crudos " + c.Crudas + ", fin: " + (fin ?? "?") + "]");
            generoVer++; duracionesVer++;   // (la ficha y el letrero de XP se rehacen con lo que ya vigilan)
            if (!dentro) return;
            // ya estaba dentro: las nuevas entran a la lista de XP como en EnterAlbum, sin mover la eleccion
            bool primera = songItems.Count == 0;
            songItems.Clear();
            for (int i = 0; i < a.Tracks.Count; i++) songItems.Add(a.Tracks[i]);
            if (songItems.Count == 0) RocolaOsFichaFilaCarga(a);   // (la 55, E1) acabo sin ninguna: el renglon «No hay canciones…» (PONER sobre el no cobra)
            if (primera) { songSel = 0; songList.OlvidaPagina(); if (songPager != null) songPager.PonSinAnimar(0); }
            FillSongPage();
            songList.Invalidate();
            RocolaOsSpotifyCancionesSigue(a, c);   // (la siguiente, mientras siga dentro)
        }

        // la clave con que se comparan dos titulos: el titulo base y las marcas de version (las reglas de la sustitucion y de no repetir)
        // (el titulo tal cual, sin su «03 - » de XP: un numero de delante SIN guion puede ser del titulo -«17 Años», «40 y 20»- y no se quita aqui)
        private static string RocolaOsDoradoClave(string titulo)
        {
            string t = TituloSinPista(titulo ?? "");
            return RocolaOsCalidad.TituloBase(t) + "|" + RocolaOsCalidad.MarcasDe(t);
        }
        // SOLO PARA TUS CANCIONES: la clave de su titulo sin el numero de delante («04 Titulo»: un MP3 sin titulo en las etiquetas se llama como su archivo, sin
        // guion, y ese numero es el de la pista); null si no empieza asi. Se mira DESPUES de la clave tal cual, asi que «17 Años» casa con «17 Años» y no con «Años»
        private static string RocolaOsDoradoClaveSinNumero(string titulo)
        {
            string t = TituloSinPista(titulo ?? "");
            int i = 0;
            while (i < t.Length && i < 4 && t[i] >= '0' && t[i] <= '9') i++;
            if (i == 0 || i >= 4 || i >= t.Length || t[i] != ' ' || t.Substring(i).Trim().Length == 0) return null;
            t = t.Substring(i).Trim();
            return RocolaOsCalidad.TituloBase(t) + "|" + RocolaOsCalidad.MarcasDe(t);
        }
        // la clave de un artista: sin acentos ni mayusculas; si no le queda nada (solo simbolos), su nombre en minusculas con «!» delante
        private static string RocolaOsDoradoClaveArtista(string artista)
        {
            string n = MotorBusqueda.Normaliza(artista ?? "");
            return n.Length > 0 ? n : "!" + (artista ?? "").Trim().ToLowerInvariant();
        }
        // tus canciones de ese artista (por el artista de tus discos), por la clave del titulo
        private Dictionary<string, List<KeyValuePair<Track, Album>>> RocolaOsDoradoTusCanciones(string artista, out Dictionary<string, List<KeyValuePair<Track, Album>>> sinNumero)
        {
            Dictionary<string, List<KeyValuePair<Track, Album>>> tuyas = new Dictionary<string, List<KeyValuePair<Track, Album>>>(StringComparer.Ordinal);
            sinNumero = new Dictionary<string, List<KeyValuePair<Track, Album>>>(StringComparer.Ordinal);
            if (libBuilding) return tuyas;
            string norm = RocolaOsDoradoClaveArtista(artista);
            foreach (Album x in albums)
            {
                if (x == null || x.IsTop || RocolaOsEsSpotify(x) || RocolaOsDoradoClaveArtista(x.Artist) != norm) continue;
                foreach (Track t in x.Tracks)
                {
                    if (t == null || string.IsNullOrEmpty(t.Path)) continue;
                    List<KeyValuePair<Track, Album>> l; string k = RocolaOsDoradoClave(t.Title);
                    if (!tuyas.TryGetValue(k, out l)) { l = new List<KeyValuePair<Track, Album>>(); tuyas[k] = l; }
                    l.Add(new KeyValuePair<Track, Album>(t, x));
                    string k2 = RocolaOsDoradoClaveSinNumero(t.Title);
                    if (k2 != null && k2 != k)
                    {
                        if (!sinNumero.TryGetValue(k2, out l)) { l = new List<KeyValuePair<Track, Album>>(); sinNumero[k2] = l; }
                        l.Add(new KeyValuePair<Track, Album>(t, x));
                    }
                }
            }
            return tuyas;
        }
        // tu cancion que es esta de Spotify (el mismo titulo y marcas, y la misma duracion con holgura si se sabe de las dos), o null
        private Track RocolaOsDoradoTuya(RocolaOsSpotifyCancionesDe c, RocolaOsSpotifyCatalogoCancion t, out Album real)
        {
            real = null;
            if (c.Tuyas == null) return null;
            string k = RocolaOsDoradoClave(t.Titulo);
            // primero las tuyas de ese mismo titulo; despues las que se llaman asi quitando su numero de pista de delante
            for (int vuelta = 0; vuelta < 2; vuelta++)
            {
                Dictionary<string, List<KeyValuePair<Track, Album>>> d = vuelta == 0 ? c.Tuyas : c.TuyasSinNumero;
                List<KeyValuePair<Track, Album>> l;
                if (d == null || !d.TryGetValue(k, out l)) continue;
                foreach (KeyValuePair<Track, Album> p in l)
                {
                    if (c.Usadas.Contains(p.Key)) continue;
                    int dl = (int)Math.Round(SegundosDe(p.Key.Path) * 1000.0);
                    if (t.DuracionMs > 0 && dl > 0 && Math.Abs(t.DuracionMs - dl) > RocolaOsDoradoToleranciaMs) continue;   // otra grabacion del mismo titulo no es esta
                    c.Usadas.Add(p.Key); real = p.Value;
                    return p.Key;
                }
            }
            return null;
        }
    }
}
