// ROCOLA OS (la 59, el celular nuevo; contrato enc59/API.md, «## d59-api»): BUSCAR (canciones, discos y artistas), ver un disco o un artista y la LETRA.
//   GET api/c59/buscar?q=&tipo=todo|musica|spotify|discos|artistas&desde=     (tambien el encargado)
//   GET api/c59/disco?clave=   GET api/c59/artista?clave=   GET api/c59/letra  (tambien el encargado)
// Las «ref» son las mismas de api/pedir/poner. A Spotify se le pregunta por el mismo camino de «Pedir musica» (lo ya contestado sale al momento; si no, una
// sola pregunta y «buscando»): los discos y artistas de Spotify salen de esa misma busqueda. La lista de un disco de Spotify se pide solo al abrirlo.
// La letra es la que la rocola ya tiene para el cielo: aqui no se pide nada a nadie.
// Claves (estables, no caducan): «d…» un disco de la rocola, «a…» un artista de la rocola, «sd.id» y «sa.id» los de Spotify (vistos en una busqueda; un disco
// de Spotify que la rocola ya no recuerda -se reabrio- se vuelve a pedir por su id).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraC59Busca()
        {
            RocolaOsC59.Lee("buscar", true, (f, p) => f.C59Buscar(p));
            RocolaOsC59.Lee("disco", true, (f, p) => f.C59VerDisco(p));
            RocolaOsC59.Lee("artista", true, (f, p) => f.C59VerArtista(p));
            RocolaOsC59.Lee("letra", true, (f, p) => f.C59Letra(p));
        }

        private const int C59Pagina = 20, C59DiscosTodo = 12, C59ArtistasTodo = 8, C59DiscosMax = 40;

        private sealed class C59Cancion { internal Track Pista; internal RocolaOsSpotifyPista Spotify; internal Album Album; }
        private sealed class C59Disco
        {
            internal string Nombre = "", Artista = "", Tapa = "", Genero = ""; internal Album Album; internal int Anio; internal bool Spotify, Buscando;
            internal List<C59Cancion> Canciones = new List<C59Cancion>();
        }
        private sealed class C59Sp<T> { internal T Dato; internal long Vez; internal string Tel; }
        private readonly Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoDisco>> c59SpDiscos = new Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoDisco>>(StringComparer.Ordinal);
        private readonly Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoArtista>> c59SpArtistas = new Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoArtista>>(StringComparer.Ordinal);
        private const int C59SpTope = 200, C59SpDeja = 150;
        private long c59SpVez;
        // lo que se mando a un telefono; pasado el tope se va solo lo mas viejo, repartido por telefono (TfPodaViejos)
        private void C59SpGuarda<T>(Dictionary<string, C59Sp<T>> d, string id, T dato, string tel)
        {
            d[id] = new C59Sp<T> { Dato = dato, Vez = ++c59SpVez, Tel = tel };
            if (d.Count > C59SpTope) TfPodaViejos(d, C59SpDeja, v => v.Vez, v => v.Tel);
        }
        private readonly Dictionary<string, long> c59SpPedidos = new Dictionary<string, long>(StringComparer.Ordinal);

        private static string C59Q(string s) { return RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(s ?? "")); }
        private static string C59Hash(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in s ?? "") { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }
        private static string C59ClaveDisco(Album a) { return "d" + C59Hash(a.Folder); }
        private static string C59ClaveArtista(string norm) { return "a" + C59Hash(norm); }

        // los discos de la rocola que se ensenan (ni los TOP, ni los de Spotify, ni lo escondido)
        // (la 67) LA LISTA SE GUARDA: cada pregunta del celular recorria los 8 400 discos dos veces (discos y artistas) mirando cada uno, en el hilo de la pantalla. Vale
        // mientras la biblioteca y lo escondido sean los mismos, y como mucho 20 s
        // (referencia debil: con otra biblioteca, la de antes no se queda viva hasta la siguiente busqueda del celular)
        private sealed class C59Guardada { internal List<Album> Lista; internal object De, Esc, Fin; internal int N; internal long Ms; }
        private volatile C59Guardada c59Guardada;   // (la 68) ya no es debil: la primera recogida de memoria se la llevaba y se volvia a recorrer todo; se suelta en RocolaOsBuscador2Invalida
        private IEnumerable<Album> C59Albumes()
        {
            if (libBuilding || albums == null) return Array.Empty<Album>();
            object esc = RocolaOsAliasEsconder.Cual, fin = albums.Count > 0 ? albums[albums.Count - 1] : null;
            C59Guardada g = c59Guardada;
            if (g == null || !ReferenceEquals(g.De, albums) || g.N != albums.Count || !ReferenceEquals(g.Fin, fin) || !ReferenceEquals(g.Esc, esc) || Environment.TickCount64 - g.Ms > 20000)
            {
                g = new C59Guardada { Lista = new List<Album>(C59AlbumesUnoAUno()), De = albums, N = albums.Count, Fin = fin, Esc = esc, Ms = Environment.TickCount64 };
                c59Guardada = g;
            }
            return g.Lista;
        }
        private IEnumerable<Album> C59AlbumesUnoAUno()
        {
            if (libBuilding || albums == null) yield break;
            foreach (Album a in albums)
                if (a != null && !a.IsTop && !string.IsNullOrEmpty(a.Folder) && a.Tracks.Count > 0 && !a.Folder.StartsWith(RocolaOsSpotifyCarpeta, StringComparison.Ordinal)
                    && !RocolaOsAliasEsconder.Disco(a.Folder)) yield return a;
        }
        private bool C59Vale(Track t) { return t != null && !string.IsNullOrEmpty(t.Path) && !EstaDanada(t.Path) && !RocolaOsAliasEsconder.Cancion(t.Path); }
        private List<Track> C59Pistas(Album a) { List<Track> l = new List<Track>(); foreach (Track t in a.Tracks) if (C59Vale(t)) l.Add(t); return l; }
        private int C59Segundos(List<Track> l) { double s = 0; foreach (Track t in l) s += SegundosDe(t.Path); return (int)Math.Round(s); }
        private int C59Anio(List<Track> l)
        {
            Dictionary<string, int> pub = RocolaOsAnios.Publicado;
            if (pub != null) foreach (Track t in l) { int d; if (pub.TryGetValue(t.Path, out d) && RocolaOsAnios.AnioDe(d) > 0) return RocolaOsAnios.AnioDe(d); }
            return 0;
        }
        private string C59Genero(List<Track> l)
        {
            foreach (Track t in l)
            {
                string g; if (songGenre.TryGetValue(t.Path, out g) && !string.IsNullOrEmpty(g) && g != "Otros") return g;
                if (!string.IsNullOrEmpty(t.Genre)) { g = GenreLabel(t.Genre); if (g != "Otros") return g; }
            }
            return "";
        }
        private static string C59TapaLocal(Album a) { return a == null ? "" : RocolaOsTelefonoTapas.Apunta(a.CoverPath, null); }
        private static RocolaOsSpotifyPista C59PistaSp(RocolaOsSpotifyCatalogoCancion c)
        {
            return new RocolaOsSpotifyPista { Uri = c.Uri, Titulo = c.Titulo, Artista = c.Artista, Disco = c.Disco, DuracionMs = c.DuracionMs, PortadaUrl = c.PortadaUrl, DiscoUri = c.DiscoUri, Explicita = c.Explicita };
        }
        private static bool C59ValeSp(RocolaOsSpotifyCatalogoCancion c) { return c != null && RocolaOsSpotify.EsUriDeCancion(c.Uri) && !RocolaOsSpotifyExplicitas.Oculta(c); }
        private static string C59TapaSp(string url, string uri, string titulo)
        {
            if (string.IsNullOrEmpty(url)) return "";
            RocolaOsSpotifyPista p = new RocolaOsSpotifyPista { Uri = uri, Titulo = titulo, PortadaUrl = url };
            return RocolaOsTelefonoTapas.Apunta(RocolaOsSpotify.RutaPortada(p), p);
        }
        private static bool C59SpVa { get { return RocolaOs.Encendida("spotify") && RocolaOsSpDisp.Disponible; } }

        // ---------------------------------------------------------------- una cancion en la respuesta (su «ref» vale para api/pedir/poner)
        // la MISMA cancion lleva la misma «ref» en ese telefono mientras la rocola esta abierta: la pagina vuelve a preguntar mientras Spotify contesta (hasta 8 veces) y con una
        // nueva cada vez se perdia la palomita de la que acababa de poner (y la podian poner otra vez) y la hoja «···» abierta se quedaba con una ya caducada
        // (la 59) y vale toda la noche: con 10 minutos, un disco que se dejaba abierto en el celular contestaba «Esa búsqueda ya caducó» al tocar una (lo viejo se poda por el tope y por busqueda)
        private const long C59RefDuraMs = 12L * 3600000;
        private static readonly string c59Sal = TfToken();
        private static string C59Ref(string tel, string ruta) { return C59Hash(c59Sal + "\n" + tel + "\n" + ruta); }
        // (cel-3, 23-12-2026) queda: las de un disco o de un artista ABIERTO no las quita una busqueda nueva de ese telefono (la de atras sigue preguntando por
        // Spotify, y cada pregunta cuenta como otra): al tocar una cancion del disco contestaba «Esa búsqueda ya caducó». Solo se van por viejas, pasado el tope
        private const long C59VezQueda = long.MaxValue;
        private void C59PonCancion(StringBuilder s, C59Cancion c, string tel, bool queda = false)
        {
            long vez; tfVueltas.TryGetValue(tel, out vez);
            string id = C59Ref(tel, c.Spotify != null ? c.Spotify.Uri : c.Pista.Path); long hasta = Environment.TickCount64 + C59RefDuraMs;
            TfResultado ya; if (queda || (tfRes.TryGetValue(id, out ya) && ya.Vez == C59VezQueda)) vez = C59VezQueda;
            string titulo, artista, disco, tapa; int seg; bool sp = c.Spotify != null;
            if (sp)
            {
                tfRes[id] = new TfResultado { Dato = c.Spotify, Spotify = true, Hasta = hasta, Tel = tel, Vez = vez };
                titulo = c.Spotify.Titulo; artista = c.Spotify.Artista; disco = c.Spotify.Disco; seg = c.Spotify.DuracionMs / 1000;
                tapa = C59TapaSp(c.Spotify.PortadaUrl, c.Spotify.Uri, titulo);
            }
            else
            {
                tfRes[id] = new TfResultado { Dato = new SearchItem { Kind = 2, TrackRef = c.Pista, AlbumRef = c.Album }, Hasta = hasta, Tel = tel, Vez = vez };
                RocolaOsTelPreLee.Cancion(id, c.Pista.Path);   // (la 68)
                titulo = TelTitulo(c.Pista.Title, c.Pista.Path); artista = RocolaOsD59bQuien(c.Album, c.Pista, c.Pista.Artist); disco = !string.IsNullOrEmpty(c.Pista.Album) || c.Album == null ? c.Pista.Album : c.Album.Name; seg = (int)Math.Round(SegundosDe(c.Pista.Path));
                tapa = C59TapaLocal(c.Album);
            }
            s.Append("{\"ref\":").Append(RocolaOsTelefonoServidor.Q(id)).Append(",\"titulo\":").Append(C59Q(titulo)).Append(",\"artista\":").Append(C59Q(artista))
                .Append(",\"disco\":").Append(C59Q(disco)).Append(",\"seg\":").Append(seg).Append(",\"spotify\":").Append(sp ? 1 : 0)
                .Append(",\"apagada\":").Append(sp && !C59SpVa ? 1 : 0).Append(",\"tapa\":").Append(RocolaOsTelefonoServidor.Q(tapa)).Append('}');
        }
        private void C59PonCanciones(StringBuilder s, IList<C59Cancion> l, string tel, bool queda = false)
        {
            // (nunca vaciar: lo del otro telefono sigue. Antes de empezar y contando las que vienen: a media lista, un disco de mas de 800 se quitaba a si mismo las primeras)
            if (tfRes.Count + l.Count > TfResTope * 2) TfPodaViejos(tfRes, TfResDeja, v => v.Hasta, v => v.Tel);
            s.Append('[');
            for (int i = 0; i < l.Count; i++) { if (i > 0) s.Append(','); C59PonCancion(s, l[i], tel, queda); }
            s.Append(']');
        }
        private void C59PonDiscoLocal(StringBuilder s, Album a, List<Track> l)
        {
            RocolaOsTelPreLee.Disco(C59ClaveDisco(a), l.ConvertAll(t => t.Path));   // (la 68)
            s.Append("{\"clave\":\"").Append(C59ClaveDisco(a)).Append("\",\"disco\":").Append(C59Q(a.Name)).Append(",\"artista\":").Append(C59Q(a.Artist))
                .Append(",\"anio\":").Append(C59Anio(l)).Append(",\"canciones\":").Append(l.Count).Append(",\"seg\":").Append(C59Segundos(l))
                .Append(",\"spotify\":0,\"tapa\":").Append(RocolaOsTelefonoServidor.Q(C59TapaLocal(a))).Append('}');
        }
        private void C59PonDiscoSp(StringBuilder s, RocolaOsSpotifyCatalogoDisco d, string tel)
        {
            C59SpGuarda(c59SpDiscos, d.Id, d, tel);
            s.Append("{\"clave\":").Append(RocolaOsTelefonoServidor.Q("sd." + d.Id)).Append(",\"disco\":").Append(C59Q(d.Nombre)).Append(",\"artista\":").Append(C59Q(d.Artista))
                .Append(",\"anio\":0,\"canciones\":").Append(Math.Max(0, d.NumCanciones)).Append(",\"seg\":0,\"spotify\":1,\"tapa\":").Append(RocolaOsTelefonoServidor.Q(C59TapaSp(d.PortadaUrl, d.Uri, d.Nombre))).Append('}');
        }

        // ---------------------------------------------------------------- buscar
        private sealed class C59Art { internal string Nombre = "", Norm = ""; internal int Canciones; internal List<Album> Discos = new List<Album>(); }
        // (la 59, rendimiento) LO NORMALIZADO DE CADA DISCO, guardado: cada pregunta del celular (y mientras Spotify contesta pregunta hasta 8 veces) volvia a normalizar el
        // artista y el nombre de TODOS los discos en el hilo de la pantalla: con 8 400 discos, 2 MB y de 12 a 32 ms cada vez. Va por el lugar del disco en la lista y vale
        // mientras ahi este ese mismo nombre y ese mismo artista (los mismos objetos): con otra biblioteca se rehace solo. Guarda textos y no discos, para no dejar
        // viva la biblioteca de antes. Solo en el hilo de la pantalla.
        private sealed class C59Norm { internal string Nombre, Artista, DeDisco, DeArtista; }
        private C59Norm[] c59Norm = new C59Norm[0];
        private C59Norm C59NormDe(int lugar, Album a)
        {
            if (lugar >= c59Norm.Length) Array.Resize(ref c59Norm, Math.Max(lugar + 1, Math.Max(256, albums.Count)));
            C59Norm n = c59Norm[lugar];
            if (n != null && ReferenceEquals(n.Nombre, a.Name) && ReferenceEquals(n.Artista, a.Artist)) return n;
            return c59Norm[lugar] = C59NormHaz(a);
        }
        private static C59Norm C59NormHaz(Album a) { return new C59Norm { Nombre = a.Name, Artista = a.Artist, DeDisco = MotorBusqueda.Normaliza((a.Name ?? "") + " " + (a.Artist ?? "")), DeArtista = MotorBusqueda.Normaliza(a.Artist ?? "") }; }
        // (toks: solo los artistas que casan, en el mismo orden que filtrando despues; null, todos)
        private List<C59Art> C59Artistas(string[] toks = null)
        {
            Dictionary<string, C59Art> m = new Dictionary<string, C59Art>(StringComparer.Ordinal);
            List<C59Art> l = new List<C59Art>();
            int lugar = 0;
            IEnumerable<Album> todos = C59Albumes(); TfAdelanto68 ad = TfDiscosYa(toks);
            if (ad != null)   // (la 68) cuales casan ya lo miro el hilo del servidor
            {
                foreach (int i in ad.CasaA)
                {
                    Album a = c59Guardada.Lista[i]; string norm = ad.Normas[i].DeArtista;
                    C59Art r; if (!m.TryGetValue(norm, out r)) { m[norm] = r = new C59Art { Nombre = a.Artist, Norm = norm }; l.Add(r); }
                    r.Discos.Add(a); r.Canciones += a.Tracks.Count;
                }
                return l;
            }
            foreach (Album a in todos)
            {
                string norm = C59NormDe(lugar++, a).DeArtista; if (norm.Length == 0 || (toks != null && !C59Casa(norm, toks))) continue;
                C59Art r; if (!m.TryGetValue(norm, out r)) { m[norm] = r = new C59Art { Nombre = a.Artist, Norm = norm }; l.Add(r); }
                r.Discos.Add(a); r.Canciones += a.Tracks.Count;
            }
            return l;
        }
        private static bool C59Casa(string llave, string[] toks) { foreach (string t in toks) if (t.Length > 0 && llave.IndexOf(t, StringComparison.Ordinal) < 0) return false; return true; }

        // (la 65, con «busca_mejor») como de bien casa un nombre con lo escrito: 0 se llama justo asi, 1 empieza asi, 2 lo demas
        private static int C59Casi(string nombre, string q)
        {
            string n = MotorBusqueda.Normaliza(nombre ?? "");
            if (n == q || MotorBusqueda.Normaliza(RocolaOsO65Base(nombre ?? "")) == q) return 0;
            return n.StartsWith(q + " ", StringComparison.Ordinal) ? 1 : 2;
        }
        // (la 65) lo repetido sale una vez, el tuyo: el mismo nombre del mismo artista (una remasterizacion o edicion es la misma)
        private static string C59Llave(string nombre, string artista)
        {
            string n = nombre ?? "", b = RocolaOsO65Base(n), cola = n.Substring(b.Length);
            if (cola.Contains("emaster", StringComparison.OrdinalIgnoreCase) || cola.Contains("edition", StringComparison.OrdinalIgnoreCase) || cola.Contains("edición", StringComparison.OrdinalIgnoreCase)) n = b;
            string a = MotorBusqueda.Normaliza(artista ?? "");
            if (a == "various artists" || a == "varios artistas" || a == "varios") a = "artistas varios";
            return MotorBusqueda.Normaliza(n) + "|" + a;
        }
        private bool C59ValeDisco(Album a) { return a != null && !a.IsTop && !string.IsNullOrEmpty(a.Folder) && a.Tracks.Count > 0 && !a.Folder.StartsWith(RocolaOsSpotifyCarpeta, StringComparison.Ordinal) && !RocolaOsAliasEsconder.Disco(a.Folder); }

        // (la 65) el orden de los grupos de «Todo»: primero el que trae lo que mejor casa; a igualdad, tus canciones, los discos, Spotify y los artistas
        internal static string C59Grupos(int canciones, int discos, int artistas, int pedido, bool dos)
        {
            if (pedido == 1) return "\"discos\",\"local\",\"spotify\",\"artistas\"";
            if (pedido == 0) return "\"artistas\",\"local\",\"spotify\",\"discos\"";
            if (dos) return "\"local\",\"discos\",\"spotify\",\"artistas\"";
            int m = Math.Min(canciones, Math.Min(discos, artistas));
            if (m >= 2) return "\"local\",\"spotify\",\"discos\",\"artistas\"";
            if (canciones == m) return discos == m ? "\"local\",\"discos\",\"spotify\",\"artistas\"" : artistas == m ? "\"local\",\"artistas\",\"spotify\",\"discos\"" : "\"local\",\"spotify\",\"discos\",\"artistas\"";
            if (discos == m) return artistas == m ? "\"discos\",\"artistas\",\"local\",\"spotify\"" : "\"discos\",\"local\",\"spotify\",\"artistas\"";
            return "\"artistas\",\"local\",\"spotify\",\"discos\"";
        }

        private string C59Buscar(RocolaOsC59Pide p)
        {
            if (!RocolaOsTelefonoPedir.Activa) return p.No(404, "Pedir música desde el teléfono está apagado en esta rocola.");
            string texto = p.Dato("q").Trim(); if (texto.Length > 80) texto = texto.Substring(0, 80);
            string tipo = p.Dato("tipo"); if (tipo.Length == 0) tipo = "todo";
            if (tipo != "todo" && tipo != "musica" && tipo != "spotify" && tipo != "discos" && tipo != "artistas") return p.No(400, "No sé buscar eso.");
            int desde; if (!int.TryParse(p.Dato("desde"), NumberStyles.None, CultureInfo.InvariantCulture, out desde)) desde = 0;
            string tel = p.Nombre ?? "", norm = MotorBusqueda.Normaliza(texto);
            string[] toks = RocolaOsBuscaPegado.Separa(norm).Split(' ');   // (y lo escrito todo junto, separado)
            if (texto.Length == 0 && RocolaOs.Encendida("spotify")) { try { if (RocolaOsSpotifyCatalogoVa && RocolaOsSpotifyCatalogoApi.HayLlave) RocolaOsSpotifyCatalogoApi.Calienta(); } catch { } }
            if (desde == 0 && texto.Length > 0) TfPodaRes(tel, Environment.TickCount64);   // (una busqueda nueva de este telefono)
            StringBuilder s = new StringBuilder(4096);
            bool hay = norm.Length >= 2 && !libBuilding;
            // las canciones de la rocola
            List<C59Cancion> local = new List<C59Cancion>();
            // (la 65) con «busca_mejor», el mismo buscador ordena tambien los discos y los artistas
            bool mejor = RocolaOsBusca65.VaMejor;
            rocolaOsO65Tel = null;
            List<SearchItem> halla = hay && tipo != "spotify" && (mejor || tipo == "todo" || tipo == "musica") ? TfBuscaLocal(texto, norm, tipo == "musica") : new List<SearchItem>();
            RocolaOsPlan65 plan = mejor ? rocolaOsO65Tel : null;
            string q = plan != null ? plan.Q : norm;
            bool dos = plan != null && plan.Dos;
            if (hay && (tipo == "todo" || tipo == "musica"))
            {
                HashSet<string> vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (SearchItem si in halla)
                {
                    if (si.Kind != 2 || !C59Vale(si.TrackRef) || !vistas.Add(si.TrackRef.Path) || (si.AlbumRef != null && RocolaOsAliasEsconder.Disco(si.AlbumRef.Folder))) continue;
                    local.Add(new C59Cancion { Pista = si.TrackRef, Album = si.AlbumRef });
                }
            }
            s.Append("\"q\":").Append(RocolaOsTelefonoServidor.Q(texto)).Append(",\"local\":");
            desde = Math.Min(desde, local.Count);
            C59PonCanciones(s, local.GetRange(desde, Math.Min(C59Pagina, local.Count - desde)), tel);
            s.Append(",\"localTotal\":").Append(local.Count);
            // Spotify: la misma busqueda para sus canciones, discos y artistas
            string estado = "no", aviso = ""; RocolaOsSpotifyCatalogoBusqueda b = null;
            string paraSp = plan != null && plan.ParaSpotify != null ? plan.ParaSpotify : null;   // (dos nombres o «disco ...»: la misma peticion que hace la pantalla)
            if (norm.Length >= 2 && tipo != "musica") b = TfSpBusca(tel, paraSp ?? texto, paraSp ?? norm, p.Q.ContainsKey("otra"), out estado, out aviso);
            // autor y cantante, y Spotify no trajo nada de los dos: la segunda pregunta, la misma que hace la pantalla («mijares maria bonita»)
            if (b != null && dos)
            {
                string q2 = RocolaOsO65Segunda(plan, b);
                if (q2 != null) { string e2, a2; if (TfSpBusca(tel, q2, q2, false, out e2, out a2) == null && e2 == "buscando") estado = e2; }
                b = RocolaOsO65DeLosDosDelante(plan, RocolaOsO65Junta(plan, b));
            }
            List<C59Cancion> sp = new List<C59Cancion>();
            if (b != null && (tipo == "todo" || tipo == "spotify")) foreach (RocolaOsSpotifyCatalogoCancion c in b.Canciones) if (C59ValeSp(c) && sp.Count < RocolaOsTelefonoPedir.ResultadosSpotify) sp.Add(new C59Cancion { Spotify = C59PistaSp(c) });
            if (mejor && tipo == "todo" && sp.Count > 0 && local.Count > 0)
            {
                HashSet<string> tuyas = new HashSet<string>(StringComparer.Ordinal);
                foreach (C59Cancion c in local) tuyas.Add(C59Llave(RocolaOsO65Titulo(TelTitulo(c.Pista.Title, c.Pista.Path)), RocolaOsD59bQuien(c.Album, c.Pista, c.Pista.Artist)));
                sp.RemoveAll(c => tuyas.Contains(C59Llave(c.Spotify.Titulo, c.Spotify.Artista)));
            }
            s.Append(",\"spotify\":"); C59PonCanciones(s, sp, tel);
            // los discos: primero los de la rocola (con «busca_mejor», en el orden del buscador y los que se llaman justo asi delante)
            int nd = 0, topeD = tipo == "discos" ? C59DiscosMax : C59DiscosTodo, mejorD = 2;
            List<KeyValuePair<int, object>> ds = new List<KeyValuePair<int, object>>();
            HashSet<string> yaDisco = new HashSet<string>(StringComparer.Ordinal);
            if (hay && (tipo == "todo" || tipo == "discos"))
            {
                HashSet<Album> puestos = new HashSet<Album>();
                Action<Album> pon = a =>
                {
                    if (ds.Count >= topeD || !puestos.Add(a)) return;
                    List<Track> l = C59Pistas(a); if (l.Count == 0) return;
                    if (mejor) yaDisco.Add(C59Llave(a.Name, a.Artist));
                    ds.Add(new KeyValuePair<int, object>(mejor ? (dos && RocolaOsO65DeAmbos(plan, a.Name, a.Artist) ? 0 : C59Casi(a.Name, q)) : 2, a));
                };
                if (mejor) foreach (SearchItem si in halla) if (si.Kind == 1 && C59ValeDisco(si.AlbumRef)) pon(si.AlbumRef);
                int lugarD = 0;
                IEnumerable<Album> todosD = C59Albumes(); TfAdelanto68 adD = TfDiscosYa(toks);
                if (adD != null) { List<Album> lg = c59Guardada.Lista; foreach (int i in adD.CasaD) { if (ds.Count >= topeD) break; pon(lg[i]); } }   // (la 68) cuales casan ya lo miro el hilo del servidor
                else foreach (Album a in todosD)
                {
                    if (ds.Count >= topeD) break;
                    C59Norm n = C59NormDe(lugarD++, a);
                    if (C59Casa(n.DeDisco, toks)) pon(a);
                }
            }
            if (b != null && (tipo == "todo" || tipo == "discos"))
                foreach (RocolaOsSpotifyCatalogoDisco d in b.Discos)
                {
                    if (d == null || string.IsNullOrEmpty(d.Id) || (mejor && yaDisco.Contains(C59Llave(d.Nombre, d.Artista)))) continue;
                    ds.Add(new KeyValuePair<int, object>(mejor ? (dos && RocolaOsO65DeAmbos(plan, d.Nombre, d.Artista) ? 0 : C59Casi(d.Nombre, q)) : 2, d));
                }
            s.Append(",\"discos\":[");
            for (int casi = 0; casi <= 2; casi++)
                foreach (KeyValuePair<int, object> d in ds)
                {
                    if (d.Key != casi || nd >= topeD) continue;
                    if (nd++ > 0) s.Append(',');
                    else mejorD = casi;
                    if (d.Value is Album al) C59PonDiscoLocal(s, al, C59Pistas(al)); else C59PonDiscoSp(s, (RocolaOsSpotifyCatalogoDisco)d.Value, tel);
                }
            // los artistas
            int na = 0, topeA = tipo == "artistas" ? C59DiscosMax : C59ArtistasTodo, mejorA = 2;
            HashSet<string> yaArt = new HashSet<string>(StringComparer.Ordinal);
            List<KeyValuePair<int, object>> ars = new List<KeyValuePair<int, object>>();
            if (hay && (tipo == "todo" || tipo == "artistas"))
            {
                foreach (C59Art a in C59Artistas(dos ? null : toks))
                {
                    if (dos && a.Norm != plan.X && a.Norm != plan.Y) continue;
                    yaArt.Add(a.Norm);
                    ars.Add(new KeyValuePair<int, object>(mejor ? C59Casi(a.Nombre, q) : 2, a));
                }
            }
            if (b != null && (tipo == "todo" || tipo == "artistas"))
            {
                // (la 65) los que no tienen foto y se llaman igual salen una vez, despues de los que si tienen
                List<RocolaOsSpotifyCatalogoArtista> van = new List<RocolaOsSpotifyCatalogoArtista>(b.Artistas);
                if (mejor) { van.RemoveAll(x => x == null || string.IsNullOrEmpty(x.PortadaUrl)); foreach (RocolaOsSpotifyCatalogoArtista a in b.Artistas) if (a != null && string.IsNullOrEmpty(a.PortadaUrl)) van.Add(a); }
                HashSet<string> sinFoto = new HashSet<string>(StringComparer.Ordinal);
                foreach (RocolaOsSpotifyCatalogoArtista a in van)
                {
                    if (a == null || string.IsNullOrEmpty(a.Id)) continue;
                    string nombre = MotorBusqueda.Normaliza(a.Nombre ?? "");
                    if (yaArt.Contains(nombre) || (mejor && string.IsNullOrEmpty(a.PortadaUrl) && !sinFoto.Add(nombre))) continue;   // (el tuyo sale una vez)
                    ars.Add(new KeyValuePair<int, object>(mejor ? C59Casi(a.Nombre, q) : 2, a));
                }
            }
            s.Append("],\"artistas\":[");
            for (int casi = 0; casi <= 2; casi++)
                foreach (KeyValuePair<int, object> x in ars)
                {
                    if (x.Key != casi || na >= topeA) continue;
                    if (na++ > 0) s.Append(',');
                    // (un artista sin foto no decide el orden de los grupos: suele ser un nombre suelto de Spotify)
                    if (casi < mejorA && !(x.Value is RocolaOsSpotifyCatalogoArtista sin && string.IsNullOrEmpty(sin.PortadaUrl))) mejorA = casi;
                    if (x.Value is C59Art a)
                        s.Append("{\"clave\":\"").Append(C59ClaveArtista(a.Norm)).Append("\",\"artista\":").Append(C59Q(a.Nombre)).Append(",\"discos\":").Append(a.Discos.Count)
                            .Append(",\"canciones\":").Append(a.Canciones).Append(",\"spotify\":0,\"tapa\":").Append(RocolaOsTelefonoServidor.Q(C59TapaLocal(a.Discos[0]))).Append('}');
                    else
                    {
                        RocolaOsSpotifyCatalogoArtista sa = (RocolaOsSpotifyCatalogoArtista)x.Value;
                        C59SpGuarda(c59SpArtistas, sa.Id, sa, tel);
                        s.Append("{\"clave\":").Append(RocolaOsTelefonoServidor.Q("sa." + sa.Id)).Append(",\"artista\":").Append(C59Q(sa.Nombre))
                            .Append(",\"discos\":0,\"canciones\":0,\"spotify\":1,\"tapa\":").Append(RocolaOsTelefonoServidor.Q(C59TapaSp(sa.PortadaUrl, sa.Uri, sa.Nombre))).Append('}');
                    }
                }
            bool frenado = false; try { frenado = RocolaOs.Encendida("spotify") && RocolaOsSpotifyCatalogoApi.Frena; } catch { }
            s.Append("],\"frenado\":").Append(frenado ? 1 : 0).Append(",\"buscando\":").Append(estado == "buscando" ? 1 : 0).Append(",\"aviso\":").Append(RocolaOsTelefonoServidor.Q(estado == "no" && norm.Length >= 2 && tipo != "musica" ? aviso : ""));
            if (mejor) s.Append(",\"mejor\":1");
            if (mejor && tipo == "todo" && hay)
            {
                int mejorC = 2;
                foreach (C59Cancion c in local) mejorC = Math.Min(mejorC, C59Casi(RocolaOsO65Titulo(TelTitulo(c.Pista.Title, c.Pista.Path)), q));
                foreach (C59Cancion c in sp) mejorC = Math.Min(mejorC, C59Casi(c.Spotify.Titulo, q));
                // (dos nombres, y lo de los dos solo lo tiene Spotify: eso va antes que lo tuyo de uno solo)
                bool soloSp = dos && sp.Exists(c => RocolaOsO65DeAmbos(plan, c.Spotify.Titulo, c.Spotify.Artista))
                    && !local.Exists(c => RocolaOsO65DeAmbos(plan, RocolaOsO65Titulo(TelTitulo(c.Pista.Title, c.Pista.Path)), RocolaOsD59bQuien(c.Album, c.Pista, c.Pista.Artist)));
                s.Append(",\"orden\":[").Append(soloSp ? "\"spotify\",\"discos\",\"local\",\"artistas\"" : C59Grupos(mejorC, mejorD, mejorA, plan != null ? plan.Pref : -1, dos)).Append(']');
            }
            return s.ToString();
        }

        // ---------------------------------------------------------------- un disco (lo usan «disco» y «pon-disco»)
        private volatile RocolaOsSpotifyCatalogoDisco c59SpAMedias;   // (el ultimo que llego sin todas sus paginas: ese no se queda en la memoria de la sesion)
        private bool C59DiscoDe(string clave, out C59Disco d, out string mal)
        {
            d = null; mal = libBuilding ? C59Leyendo : "Ese disco ya no está. Busca otra vez.";
            if (string.IsNullOrEmpty(clave)) return false;
            if (clave.StartsWith("sd.", StringComparison.Ordinal))
            {
                string idSp = clave.Substring(3);
                C59Sp<RocolaOsSpotifyCatalogoDisco> g; bool sabido = c59SpDiscos.TryGetValue(idSp, out g);
                if (!sabido && !C59IdSp(idSp)) return false;
                RocolaOsSpotifyCatalogoDisco v = sabido ? g.Dato : new RocolaOsSpotifyCatalogoDisco { Id = idSp, Nombre = "", Artista = "" };   // (cel-3) la rocola se reabrio con el disco abierto en el celular: se pide por su id
                if (!C59SpVa || !RocolaOsSpotifyCatalogoApi.HayLlave) { mal = "Spotify no disponible"; return false; }
                RocolaOsSpotifyCatalogoDisco lleno = v.Canciones != null ? v : RocolaOsSpotifyCatalogoApi.DiscoYa(v.Id);
                bool aMedias = false;
                if (lleno == null) { RocolaOsSpotifyCatalogoDisco medio = c59SpAMedias; if (medio != null && medio.Id == v.Id) { lleno = medio; aMedias = true; } }   // (la 65) fallo su segunda pagina: se ensena lo que llego, como en la pantalla, y se vuelve a pedir
                if (!sabido && lleno != null) v = lleno;
                d = new C59Disco { Nombre = v.Nombre, Artista = v.Artista, Spotify = true, Tapa = C59TapaSp(v.PortadaUrl, v.Uri, v.Nombre), Buscando = lleno == null };
                if (lleno == null || aMedias)
                {
                    long t; if (!c59SpPedidos.TryGetValue(v.Id, out t) || Environment.TickCount64 - t > 20000)
                    {
                        if (c59SpPedidos.Count > 100) c59SpPedidos.Clear();
                        c59SpPedidos[v.Id] = Environment.TickCount64;
                        RocolaOsSpotifyCatalogoApi.AbreDisco(v.Id, delegate (object o, string e) { RocolaOsSpotifyCatalogoDisco r = o as RocolaOsSpotifyCatalogoDisco; if (r != null && r.Incompleto && r.Canciones != null && r.Canciones.Count > 0) c59SpAMedias = r; });   // (queda en su memoria; el telefono vuelve a preguntar)
                    }
                }
                if (lleno != null)
                    foreach (RocolaOsSpotifyCatalogoCancion c in lleno.Canciones)
                    {
                        if (!C59ValeSp(c)) continue;
                        if (string.IsNullOrEmpty(c.PortadaUrl)) c.PortadaUrl = v.PortadaUrl;
                        if (string.IsNullOrEmpty(c.Disco)) c.Disco = v.Nombre;
                        d.Canciones.Add(new C59Cancion { Spotify = C59PistaSp(c) });
                    }
                return true;
            }
            foreach (Album a in C59Albumes())
            {
                if (C59ClaveDisco(a) != clave) continue;
                List<Track> l = C59Pistas(a);
                d = new C59Disco { Nombre = a.Name, Artista = a.Artist, Album = a, Anio = C59Anio(l), Genero = C59Genero(l), Tapa = C59TapaLocal(a) };
                foreach (Track t in l) d.Canciones.Add(new C59Cancion { Pista = t, Album = a });
                return true;
            }
            return false;
        }

        private const string C59Leyendo = "La rocola está leyendo la música. Prueba en un momento.";   // (recien abierta, los discos aun no estan: no es que ya no esten)
        private static bool C59IdSp(string s) { if (s.Length == 0 || s.Length > 22) return false; foreach (char c in s) if (!char.IsAsciiLetterOrDigit(c)) return false; return true; }   // (un id de Spotify: 22 letras y numeros; mas cortos, los de la API falsa de las pruebas)

        private string C59VerDisco(RocolaOsC59Pide p)
        {
            C59Disco d; string mal;
            if (!RocolaOsTelefonoPedir.Activa) return p.No(404, "Pedir música desde el teléfono está apagado en esta rocola.");
            if (!C59DiscoDe(p.Dato("clave"), out d, out mal)) return p.No(404, mal);
            double seg = 0; foreach (C59Cancion c in d.Canciones) seg += c.Spotify != null ? c.Spotify.DuracionMs / 1000.0 : SegundosDe(c.Pista.Path);
            StringBuilder s = new StringBuilder(4096);
            s.Append("\"disco\":").Append(C59Q(d.Nombre)).Append(",\"artista\":").Append(C59Q(d.Artista)).Append(",\"anio\":").Append(d.Anio).Append(",\"genero\":").Append(C59Q(RocolaOsGenero.Visto(d.Genero)))
                .Append(",\"seg\":").Append((int)Math.Round(seg)).Append(",\"tapa\":").Append(RocolaOsTelefonoServidor.Q(d.Tapa)).Append(",\"spotify\":").Append(d.Spotify ? 1 : 0)
                .Append(",\"buscando\":").Append(d.Buscando ? 1 : 0).Append(",\"canciones\":");
            C59PonCanciones(s, d.Canciones, p.Nombre ?? "", true);
            return s.ToString();
        }

        private string C59VerArtista(RocolaOsC59Pide p)
        {
            if (!RocolaOsTelefonoPedir.Activa) return p.No(404, "Pedir música desde el teléfono está apagado en esta rocola.");
            string clave = p.Dato("clave"), tel = p.Nombre ?? "", nombre = null;
            List<C59Cancion> mejores = new List<C59Cancion>(); StringBuilder discos = new StringBuilder(); bool buscando = false; int nd = 0;
            if (clave.StartsWith("sa.", StringComparison.Ordinal))
            {
                // (24-12-2026) la rocola se reabrio con el artista abierto en el celular: la pagina dice como se llama (n) y se busca otra vez por su nombre
                C59Sp<RocolaOsSpotifyCatalogoArtista> g; string idAr = clave.Substring(3), comoSeLlama = p.Dato("n").Trim();
                if (c59SpArtistas.TryGetValue(idAr, out g)) nombre = g.Dato.Nombre;
                else if (C59IdSp(idAr) && comoSeLlama.Length >= 1 && comoSeLlama.Length <= 120) nombre = comoSeLlama;
                else return p.No(404, "Ese artista ya no está. Busca otra vez.");
                string estado, aviso, norm = MotorBusqueda.Normaliza(nombre ?? "");
                RocolaOsSpotifyCatalogoBusqueda b = TfSpBusca(tel, nombre, norm, false, out estado, out aviso);
                buscando = estado == "buscando";
                if (b != null)
                {
                    foreach (RocolaOsSpotifyCatalogoCancion c in b.Canciones) if (C59ValeSp(c) && mejores.Count < 10 && MotorBusqueda.Normaliza(c.Artista ?? "").Contains(norm)) mejores.Add(new C59Cancion { Spotify = C59PistaSp(c) });
                    foreach (RocolaOsSpotifyCatalogoDisco d in b.Discos) if (d != null && !string.IsNullOrEmpty(d.Id) && MotorBusqueda.Normaliza(d.Artista ?? "").Contains(norm)) { if (nd++ > 0) discos.Append(','); C59PonDiscoSp(discos, d, tel); }
                }
                else if (estado == "no") return p.No(409, aviso);
            }
            else
            {
                C59Art a = C59Artistas().Find(x => C59ClaveArtista(x.Norm) == clave);
                if (a == null) return p.No(404, libBuilding ? C59Leyendo : "Ese artista ya no está. Busca otra vez.");
                nombre = a.Nombre;
                List<List<Track>> pistas = new List<List<Track>>();
                foreach (Album d in a.Discos) { List<Track> l = C59Pistas(d); pistas.Add(l); if (l.Count == 0) continue; if (nd++ > 0) discos.Append(','); C59PonDiscoLocal(discos, d, l); }
                // «mejores»: una de cada disco, por vueltas, hasta 10
                for (int v = 0, puestas = 1; v < 10 && puestas > 0 && mejores.Count < 10; v++)
                {
                    puestas = 0;
                    for (int i = 0; i < pistas.Count && mejores.Count < 10; i++) if (v < pistas[i].Count) { mejores.Add(new C59Cancion { Pista = pistas[i][v], Album = a.Discos[i] }); puestas++; }
                }
            }
            StringBuilder s = new StringBuilder(4096);
            s.Append("\"artista\":").Append(C59Q(nombre)).Append(",\"mejores\":");
            C59PonCanciones(s, mejores, tel, true);
            s.Append(",\"discos\":[").Append(discos).Append("],\"buscando\":").Append(buscando ? 1 : 0);
            return s.ToString();
        }

        // ---------------------------------------------------------------- la letra de lo que suena (la del cielo)
        private string C59Letra(RocolaOsC59Pide p)
        {
            PlayItem n = nowPlaying;
            string ruta = n != null && !n.IsVideo && n.Song != null ? n.Song.Path : null;
            int lv = RocolaOsLetraSuena.Cambios;   // (antes de leerla: si cambia en medio, el telefono la pide otra vez)
            RocolaOsLetra l = ruta == null ? null : RocolaOsLetraSuena.Actual;
            if (l != null && l.Ruta != ruta) l = null;
            string estado = !RocolaOsLetraSuena.Va ? "apagada" : l != null ? "si" : ruta != null && RocolaOsLetraBuscando(ruta) ? "buscando" : "no";
            StringBuilder s = new StringBuilder(4096);
            s.Append("\"ref\":\"").Append(ruta == null ? "" : C59Hash(ruta)).Append("\",\"titulo\":").Append(C59Q(n != null ? TfTitulo(n) : ""))
                .Append(",\"sincronizada\":").Append(l != null && l.Sincronizada ? 1 : 0).Append(",\"renglones\":[");
            if (l != null)
                for (int i = 0; i < l.Versos.Length; i++)
                    s.Append(i > 0 ? "," : "").Append('[').Append((l.Sincronizada && l.Tiempos != null && i < l.Tiempos.Length ? l.Tiempos[i] : 0).ToString("0.##", CultureInfo.InvariantCulture))
                        .Append(',').Append(C59Q(l.Versos[i])).Append(']');
            s.Append("],\"estado\":\"").Append(estado).Append("\",\"lv\":").Append(lv.ToString(CultureInfo.InvariantCulture));
            // lo que esta movida (ms), para los dos botones del telefono del dueno (RocolaOs.LetraAjuste.cs); sin tiempos no hay que mover
            if (l != null && l.Sincronizada && !p.Encargado && RocolaOsLetraAjuste.Va) s.Append(",\"aj\":").Append(RocolaOsLetraAjuste.De(RocolaOsLetraSuena.Cruda).ToString(CultureInfo.InvariantCulture));
            return s.ToString();
        }
    }
}
