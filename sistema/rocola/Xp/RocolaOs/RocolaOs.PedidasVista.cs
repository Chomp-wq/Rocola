// (la 55, encargo FV4, 14-12-2026) LO QUE SE VE DE LO PEDIDO EN ESTE BAR: F21, F22 y F27 de AGENTS.md (10-12-2026). Cada una con su clave, apagada de
// fabrica (RocolaOs.Fv4.cs); apagadas, nada de esto se mira ni se dibuja.
//  F21 «QUIENES PIDIERON ESTA TAMBIÉN PIDIERON» (pedidas_juntas): al pedir una cancion con el buscador abierto, el panel de sugerencias del buscador
//      («Sugerencias al buscar») ensena durante 20 s, o hasta que se escribe otra cosa o se toca un atajo, las 3 que mas se piden en la misma tanda
//      que esta EN ESTE BAR (rocola_pedidas.txt, RocolaOs.Pedidas.cs: juntas en 2 tandas distintas o mas), sin las que ya estan en la cola o sonando.
//      Elegir una la PIDE como cualquier renglon de «Lo mas pedido de la semana»: su credito, como siempre. Si no hay 3, no sale.
//  F22 «N× ESTA SEMANA» (pedidas_semana_marca): una pastillita en la lista del disco (g1511) y en las tarjetas de canciones del buscador, con las
//      veces de verdad de la semana (rocola_semana.txt y rocola_semana_spotify.txt, las mismas cuentas de «Lo mas pedido de la semana»), desde 3 veces.
//  F27 «PARA ESTA HORA» (pedidas_para_hora): un atajo del buscador junto a «Lo mas pedido hoy» (o el primero, si ese no sale): 6 canciones, las mas
//      pedidas en este bar este dia de la semana a esta hora (una hora antes o despues; 8 semanas); con pocos datos (menos de 12 pedidas o de 6
//      canciones a esa hora), las 6 mas pedidas de la semana. Elegir una cobra su credito como cualquier resultado.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        // ================================================================== comun: rutas a canciones del indice del buscador
        // las canciones del buscador de estas rutas (como RocolaOsSugPedidas: con el indice del motor, por su diccionario; si no, recorriendo)
        private Dictionary<string, SearchItem> RocolaOsItemsDeRutas(ICollection<string> rutas)
        {
            Dictionary<string, SearchItem> r = new Dictionary<string, SearchItem>(StringComparer.OrdinalIgnoreCase);
            if (rutas == null || rutas.Count == 0 || libBuilding || searchIndex == null || searchIndex.Count == 0) return r;
            SearchItem[] items = rocolaOsB2Items; Dictionary<string, int> porRuta = rocolaOsB2PorRuta;
            if (rocolaOsB2Listo && items != null && porRuta != null && items.Length == searchIndex.Count && items.Length > 0
                && ReferenceEquals(items[0], searchIndex[0]) && ReferenceEquals(items[items.Length - 1], searchIndex[items.Length - 1]))
            {
                foreach (string ru in rutas)
                {
                    int ix; SearchItem it;
                    if (ru != null && porRuta.TryGetValue(ru, out ix) && ix >= 0 && ix < items.Length && (it = items[ix]) != null && it.Kind == 2 && it.TrackRef != null) r[ru] = it;
                }
                return r;
            }
            // (REV55) mientras el motor nuevo del buscador arma su indice (los primeros minutos de cada encendido) no se recorre la biblioteca entera por cada candidata
            // en el hilo de la pantalla: F21 y F27 esperan a que este listo. Sin el motor nuevo (buscador2 apagado), lo de antes.
            if (RocolaOs.Encendida(RocolaOsBuscador2.Funcion)) return r;
            HashSet<string> quiero = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string ru in rutas) if (ru != null) quiero.Add(ru);
            for (int i = 0; i < searchIndex.Count && r.Count < quiero.Count; i++)
            {
                SearchItem it = searchIndex[i];
                if (it == null || it.Kind != 2 || it.TrackRef == null || it.TrackRef.Path == null) continue;
                if (quiero.Contains(it.TrackRef.Path) && !r.ContainsKey(it.TrackRef.Path)) r[it.TrackRef.Path] = it;
            }
            return r;
        }
        private SearchItem RocolaOsItemDeRuta(string ruta)
        {
            SearchItem it; return RocolaOsItemsDeRutas(new[] { ruta }).TryGetValue(ruta, out it) ? it : null;
        }
        // una de Spotify que se puede ensenar y pedir: Spotify puede tocar, se sabe que es (la memoria de 7 dias) y, con «Ocultar explicitas», no lo es
        private RocolaOsSpotifySemanaDatos.Meta RocolaOsSpotifyOfrecible(string uri)
        {
            if (!RocolaOsSpSemanaOfrece()) return null;
            RocolaOsSpSemanaAsegura(DateTime.Now);
            RocolaOsSpotifySemanaDatos.Meta m = spSemana.DeUri(uri);
            if (m == null || string.IsNullOrEmpty(m.Titulo)) return null;
            if (RocolaOsSpotifyExplicitas.Encendida && m.Explicita != 0) return null;
            return m;
        }
        private bool RocolaOsEnColaOSonando(string clave)
        {
            if (nowPlaying != null && string.Equals(nowPlaying.PathKey(), clave, StringComparison.OrdinalIgnoreCase)) return true;
            for (int i = 0; i < queue.Count; i++) if (string.Equals(queue[i].PathKey(), clave, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // ================================================================== F21
        // (desde RocolaOsPedidaApunta: la pedida ya se cobro y se apunto) el panel «tambien pidieron», si hay con que
        private void RocolaOsJuntasAlPedir(string clave)
        {
            if (!RocolaOsFv4.Juntas || !RocolaOsSugerencias.Activa || !searchOpen || searchOverlay == null || !searchOverlay.Nuevo) return;
            SugModelo m = RocolaOsJuntasModelo(clave);
            if (m == null) searchOverlay.RocolaOsJuntasQuita();
            else searchOverlay.RocolaOsJuntasPon(m);
        }
        private SugModelo RocolaOsJuntasModelo(string clave)
        {
            Dictionary<string, SugFila> filas = new Dictionary<string, SugFila>(StringComparer.OrdinalIgnoreCase);
            List<string> ks = RocolaOsPedidas.Juntas(clave, 3, k =>
            {
                if (RocolaOsEnColaOSonando(k)) return false;
                if (RocolaOsPedidas.EsSpotify(k))
                {
                    RocolaOsSpotifySemanaDatos.Meta mt = RocolaOsSpotifyOfrecible(k); if (mt == null) return false;
                    RocolaOsSpotifyPista p = new RocolaOsSpotifyPista { Uri = mt.Uri, Titulo = mt.Titulo, Artista = mt.Artista, Disco = "", DuracionMs = mt.DuracionMs, Explicita = mt.Explicita };
                    filas[k] = new SugFila { Texto = mt.Titulo, De = mt.Artista ?? "", Tipo = 2, Pista = p };
                    return true;
                }
                SearchItem it = RocolaOsItemDeRuta(k); if (it == null) return false;
                Track t = it.TrackRef;
                string titulo = !string.IsNullOrEmpty(t.Title) ? RocolaOsB2Nombre(it) : (it.Display ?? "");
                string artista = !string.IsNullOrEmpty(t.Artist) ? t.Artist : (it.AlbumRef != null ? (it.AlbumRef.Artist ?? "") : "");
                filas[k] = new SugFila { Texto = titulo, De = RocolaOsD59bQuien(it.AlbumRef, t, artista), Tipo = 2, Item = it };
                return true;
            });
            if (ks == null || ks.Count < 3) return null;
            SugModelo m = new SugModelo { Semana = true, Juntas = true, Cab = "QUIENES PIDIERON ESTA TAMBIÉN PIDIERON", Id = Interlocked.Increment(ref sugIds), Gen = RocolaOsBuscador2.Generacion };
            List<SugFila> l = new List<SugFila>(3);
            foreach (string k in ks) l.Add(filas[k]);
            m.Filas = l.ToArray();
            return m;
        }

        private partial class SearchOverlay
        {
            private SugModelo juntasM, juntasDebajo; private long juntasHasta; private string juntasQuery, juntasModo;
            internal const int JuntasMs = 20000;
            internal void RocolaOsJuntasPon(SugModelo m)
            {
                juntasM = m; juntasHasta = Environment.TickCount64 + JuntasMs;
                juntasQuery = ModoAtajo != null ? "" : (Query ?? "").Trim(); juntasModo = ModoAtajo;
                Invalidate();
            }
            internal void RocolaOsJuntasQuita() { if (juntasM != null) { juntasM = null; Invalidate(); } }
            // (RocolaOsSugVersion) el de «tambien pidieron», si sigue valiendo: con la clave, sus 20 s, lo mismo escrito y el mismo atajo
            private SugModelo RocolaOsJuntasVigente(string q)
            {
                if (juntasM == null) return null;
                if (!RocolaOsFv4.Juntas || Environment.TickCount64 > juntasHasta || q != juntasQuery || ModoAtajo != juntasModo) { juntasM = null; return null; }
                return juntasM;
            }
            internal bool RocolaOsJuntasSeVe { get { return juntasM != null && sugM == juntasM; } }
        }

        // ================================================================== F22
        private static Dictionary<string, int> semanaMarca;            // null: apagada; si no, las veces de la semana de cada ruta o uri de Spotify
        private static object semanaMarcaLocal; private static int semanaMarcaSpVer = int.MinValue; private static bool semanaMarcaSp;
        internal static int SemanaMarcaVer;
        private static readonly string[] semanaTextos = new string[200];
        internal static readonly Color SemanaColor = Color.FromArgb(199, 211, 245);
        internal static void RocolaOsSemanaMarcaPrueba(Dictionary<string, int> d) { semanaMarca = d; }   // (--prueba-fv4)
        internal static int RocolaOsSemanaVeces(string clave)
        {
            Dictionary<string, int> d = semanaMarca; int n;
            if (d == null || string.IsNullOrEmpty(clave) || !d.TryGetValue(clave, out n) || n < RocolaOsFv4.SemanaDesde) return 0;
            return n;
        }
        private static readonly string[] semanaCortos = new string[200];
        // la corta, para las tarjetas angostas del buscador (1024x768): «9× SEMANA»
        internal static string RocolaOsSemanaCorto(int n)
        {
            if (n < 0 || n >= semanaCortos.Length) return n + "× SEMANA";
            string t = semanaCortos[n];
            if (t == null) { t = n + "× SEMANA"; semanaCortos[n] = t; }
            return t;
        }
        // el texto de la pastilla, sin pedir memoria cada vez que se dibuja (una cadena por numero)
        internal static string RocolaOsSemanaTexto(int n)
        {
            if (n < 0 || n >= semanaTextos.Length) return n + "× ESTA SEMANA";
            string t = semanaTextos[n];
            if (t == null) { t = n + "× ESTA SEMANA"; semanaTextos[n] = t; }
            return t;
        }

        // (el latido de pedidas_bar, 1 s) las cuentas de la semana al dia: se rehacen solo si cambio la suma (otro objeto) o lo de Spotify
        private void RocolaOsSemanaMarcaLatido()
        {
            if (!RocolaOsFv4.Semana)
            {
                if (semanaMarca != null) { semanaMarca = null; semanaMarcaLocal = null; semanaMarcaSpVer = int.MinValue; SemanaMarcaVer++; RocolaOsSemanaMarcaRepinta(); }
                return;
            }
            Dictionary<string, int> local = RocolaOsCuentaTop(nocheCuenta);
            bool sp = RocolaOsSpSemanaOfrece(); int spVer = sp ? RocolaOsSpSemanaVersion() : int.MinValue;
            if (semanaMarca != null && ReferenceEquals(local, semanaMarcaLocal) && sp == semanaMarcaSp && spVer == semanaMarcaSpVer) return;
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (local != null) foreach (KeyValuePair<string, int> kv in local) if (kv.Value > 0) d[kv.Key] = kv.Value;
            if (sp)
            {
                try
                {
                    DateTime ahora = DateTime.Now;
                    RocolaOsSpSemanaAsegura(ahora);
                    Dictionary<string, int> s = spSemana.Suma(spSemana.Cuentas.Efectivo(ClaveNoche(ahora), RocolaOsRelojCreible(ahora)));
                    if (s != null) foreach (KeyValuePair<string, int> kv in s) if (kv.Value > 0) d[kv.Key] = kv.Value;
                }
                catch { }
            }
            bool cambia = semanaMarca == null || !MismasCuentas(semanaMarca, d);
            semanaMarca = d; semanaMarcaLocal = local; semanaMarcaSp = sp; semanaMarcaSpVer = spVer;
            if (cambia) { SemanaMarcaVer++; RocolaOsSemanaMarcaRepinta(); }
        }
        private static bool MismasCuentas(Dictionary<string, int> a, Dictionary<string, int> b)
        {
            if (a.Count != b.Count) return false;
            foreach (KeyValuePair<string, int> kv in a) { int n; if (!b.TryGetValue(kv.Key, out n) || n != kv.Value) return false; }
            return true;
        }
        private void RocolaOsSemanaMarcaRepinta()
        {
            try { RefrescaLista(); } catch { }
            try { if (searchOverlay != null) { searchOverlay.RocolaOsCartasInvalida(); searchOverlay.DatosVer++; if (searchOpen) searchOverlay.Invalidate(); } } catch { }
        }

        // g1511 (la lista del disco, SongListView.PintaPagina): la pastilla «N× ESTA SEMANA» a la izquierda de las de la cola y SONANDO
        private partial class SongListView
        {
            private readonly Dictionary<int, SKBitmap> hornoSemana = new Dictionary<int, SKBitmap>();
            private int hornoSemanaAlto = -1; private Letra semanaMideLetra; private readonly Dictionary<int, int> semanaAnchos = new Dictionary<int, int>();
            private readonly Dictionary<int, KeyValuePair<object, int>> semanaNombres = new Dictionary<int, KeyValuePair<object, int>>(); private Letra semanaNomLetra; private object semanaNomFuente;
            // la pastilla horneada: oscura por dentro (como las marquitas de las tarjetas del buscador) para que la letra clara se lea
            // con 4,5:1 o mas tambien sobre el renglon elegido, que es azul claro; el borde, del color de la letra
            private static SKBitmap HorneaSemana(int w, int h)
            {
                if (w < 4) w = 4;
                if (h < 4) h = 4;
                SKBitmap b = Mapas.Nuevo(w, h);
                using (SKCanvas g = new SKCanvas(b))
                {
                    g.Clear(Color.Transparent.Sk());
                    using (SKPath gp = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), h / 2))
                    {
                        using (SKPaint sb = new SKPaint { Color = Color.FromArgb(96, 0, 0, 0).Sk() }) Pixel.Rellena(g, gp, sb, true);
                        using (SKPaint pl = new SKPaint { Color = Color.FromArgb(150, SemanaColor).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, gp, pl, true);
                    }
                }
                return b;
            }
            // el ancho del nombre, medido una vez por cancion y letra (GetText arma la cadena: no se llama en cada cuadro)
            private int SemanaAnchoNombre(AjusteLetra ajuste, int idx, object t)
            {
                if (!ReferenceEquals(semanaMideLetra, semanaNomLetra) || !ReferenceEquals(Font, semanaNomFuente)) { semanaNombres.Clear(); semanaNomLetra = semanaMideLetra; semanaNomFuente = Font; }
                KeyValuePair<object, int> mn;
                if (!semanaNombres.TryGetValue(idx, out mn) || !ReferenceEquals(mn.Key, t))
                {
                    string nom = GetText != null ? GetText(idx) : null;
                    mn = new KeyValuePair<object, int>(t, string.IsNullOrEmpty(nom) ? int.MaxValue / 4 : AnchoTexto(ajuste, nom, Font));
                    if (semanaNombres.Count > 400) semanaNombres.Clear();
                    semanaNombres[idx] = mn;
                }
                return mn.Value;
            }
            // devuelve lo que ocupa (con su hueco) o 0 si no sale: apagada, menos de 3 veces, un video, o si quitaria mas del 40 % del sitio del nombre
            private int RocolaOsSemanaMarca(SKCanvas g, AjusteLetra ajuste, Filtro filtro, bool copia, bool medio, int idx, ref float xMarca, float cy, int hCola, int xNombre)
            {
                if (semanaMarca == null || fCola == null || dpMedallas > 0) return 0;   // (la 59, disco_pedidas: en el disco como top no salen veces)
                try
                {
                    Form1 f = RocolaOs.LaRocola;
                    if (f == null || f.songItems == null || idx < 0 || idx >= f.songItems.Count) return 0;
                    Track t = f.songItems[idx] as Track;
                    if (t == null || string.IsNullOrEmpty(t.Path)) return 0;
                    int n = RocolaOsSemanaVeces(t.Path);
                    if (n <= 0) return 0;
                    if (!ReferenceEquals(semanaMideLetra, fCola)) { semanaAnchos.Clear(); semanaMideLetra = fCola; }
                    // la larga («9× ESTA SEMANA»), si no la corta («9× SEMANA»); sale si deja al nombre el 60 % de su sitio,
                    // o si el nombre cabe entero junto a ella; si ninguna, no sale y el renglon queda como sin la funcion
                    float sitio = xMarca - xNombre;
                    string txt = null; int wp = 0;
                    for (int k = 0; k < 2 && txt == null; k++)
                    {
                        string c = k == 0 ? RocolaOsSemanaTexto(n) : RocolaOsSemanaCorto(n);
                        int clave = k == 0 ? n : -n - 1;
                        int wt; if (!semanaAnchos.TryGetValue(clave, out wt)) { wt = AnchoTexto(ajuste, c, fCola); semanaAnchos[clave] = wt; }
                        int w = wt + hCola;
                        if (w + 8 <= sitio * 0.4f || w + 8 + SemanaAnchoNombre(ajuste, idx, t) + 6 <= sitio) { txt = c; wp = w; }
                    }
                    if (txt == null) return 0;
                    xMarca -= wp;
                    RectangleF cr = new RectangleF(xMarca, cy - hCola * 0.5f, wp, hCola);
                    if (hCola != hornoSemanaAlto) { foreach (SKBitmap b in hornoSemana.Values) if (b != null) b.Dispose(); hornoSemana.Clear(); hornoSemanaAlto = hCola; }
                    SKBitmap im; if (!hornoSemana.TryGetValue(wp, out im) || im == null) { im = HorneaSemana(wp, hCola); hornoSemana[wp] = im; }
                    if (im != null) Imagenes.Pinta(g, im, new SKRect(0, 0, im.Width, im.Height), new SKRect((int)cr.X, (int)cr.Y, (int)cr.X + im.Width, (int)cr.Y + im.Height), filtro, medio, copia);
                    colaB.Color = SemanaColor.Sk();
                    TextoGdiPlus.Escribe(g, txt, fCola, ajuste, colaB, cr, cenFmt, copia, medio);
                    xMarca -= 8;
                    return wp + 8;
                }
                catch { return 0; }
            }
        }

        // ================================================================== F27
        internal const int RocolaOsAtajoParaHora = 102;   // (los de XP son 0 a 3; los de Spotify, 100 y 101)
        internal const int ParaHoraCuantas = 6;
        // (RocolaOsSpotifyCatalogoAtajos, desde g55) el atajo, junto a «Lo mas pedido hoy» (o el primero), si hay algo que ensenar
        private void RocolaOsParaHoraAtajo()
        {
            if (!RocolaOsFv4.Hora) return;
            try
            {
                RocolaOsPedidasCarga();
                bool deHora; List<SearchItem> l = RocolaOsParaHoraLista(DateTime.Now, out deHora);
                if (l.Count == 0) return;
                int k = 0;
                for (int i = 0; i < atajosBusca.Count; i++) if (atajosBusca[i].Tipo == AtajoPedidas) { k = i + 1; break; }
                AtajoBusca a = new AtajoBusca(); a.Tipo = RocolaOsAtajoParaHora; a.Texto = "Para esta hora"; a.Consulta = null;
                atajosBusca.Insert(k, a);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv4.FPedidas, "atajo «Para esta hora»", ex); }
        }
        // (RocolaOsSpotifyCatalogoUsaAtajo, desde g56) lo tocaron: sus 6 como resultados
        private bool RocolaOsParaHoraUsa(int tipo)
        {
            if (tipo != RocolaOsAtajoParaHora) return false;
            bool deHora = false; List<SearchItem> l = new List<SearchItem>();
            try { RocolaOsPedidasCarga(); l = RocolaOsParaHoraLista(DateTime.Now, out deHora); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv4.FPedidas, "atajo «Para esta hora»", ex); }
            searchOverlay.MuestraAtajo(deHora ? RocolaOsParaHoraTitulo(DateTime.Now) : "Lo más pedido de la semana", l);
            return true;
        }
        private static readonly string[] diasNoche = { "Los domingos", "Los lunes", "Los martes", "Los miércoles", "Los jueves", "Los viernes", "Los sábados" };
        internal static string RocolaOsParaHoraTitulo(DateTime ahora) { return diasNoche[(int)ahora.AddHours(-8).DayOfWeek] + " a esta hora"; }

        // las 6: las de este dia y esta hora si hay datos; si no, las de la semana (lo tuyo y lo de Spotify mezclados, como el panel de la semana)
        private List<SearchItem> RocolaOsParaHoraLista(DateTime ahora, out bool deHora)
        {
            deHora = false;
            List<SearchItem> res = new List<SearchItem>();
            Dictionary<string, SearchItem> porClave = new Dictionary<string, SearchItem>(StringComparer.OrdinalIgnoreCase);
            List<string> ks = RocolaOsPedidas.ParaHora(ahora, ParaHoraCuantas, k =>
            {
                SearchItem it = RocolaOsPedidas.EsSpotify(k) ? RocolaOsParaHoraSpotify(k) : RocolaOsItemDeRuta(k);
                if (it == null) return false;
                porClave[k] = it; return true;
            });
            if (ks != null)
            {
                deHora = true;
                foreach (string k in ks) res.Add(porClave[k]);
                return res;
            }
            // la semana: las mas pedidas tuyas y de Spotify, mezcladas por veces
            Dictionary<string, int> veces; Dictionary<string, long> orden;
            List<SearchItem> items = RocolaOsSugPedidas(ParaHoraCuantas, out veces, out orden);
            List<RocolaOsSpDisp.Cand> cands = new List<RocolaOsSpDisp.Cand>();
            if (items != null)
                foreach (SearchItem it in items)
                {
                    if (it == null || it.TrackRef == null || it.TrackRef.Path == null) continue;
                    int n = 0; long o = 0;
                    if (veces != null) veces.TryGetValue(it.TrackRef.Path, out n);
                    if (orden != null) orden.TryGetValue(it.TrackRef.Path, out o);
                    porClave[it.TrackRef.Path] = it;
                    cands.Add(new RocolaOsSpDisp.Cand { Id = it.TrackRef.Path, Veces = n, Orden = o, Spotify = false });
                }
            if (RocolaOsSpotifyCatalogoVa && RocolaOsSpSemanaOfrece())
            {
                Dictionary<string, SugFila> sp = new Dictionary<string, SugFila>(StringComparer.OrdinalIgnoreCase);
                List<RocolaOsSpDisp.Cand> cs = new List<RocolaOsSpDisp.Cand>();
                RocolaOsSpSemanaCandidatos(ParaHoraCuantas, cs, sp);
                foreach (RocolaOsSpDisp.Cand c in cs) { SearchItem it = RocolaOsParaHoraSpotify(c.Id); if (it != null) { porClave[c.Id] = it; cands.Add(c); } }
            }
            foreach (RocolaOsSpDisp.Cand c in RocolaOsSpDisp.Mezcla(cands, ParaHoraCuantas)) { SearchItem it; if (porClave.TryGetValue(c.Id, out it)) res.Add(it); }
            return res;
        }
        // una de Spotify como resultado del buscador (como los atajos de Spotify): solo con el modo del catalogo, que es quien sabe pedirlas desde una tarjeta
        private SearchItem RocolaOsParaHoraSpotify(string uri)
        {
            if (!RocolaOsSpotifyCatalogoVa) return null;
            RocolaOsSpotifySemanaDatos.Meta m = RocolaOsSpotifyOfrecible(uri);
            if (m == null) return null;
            string id = uri.StartsWith("spotify:track:", StringComparison.Ordinal) ? uri.Substring(14) : uri;
            RocolaOsSpotifyCatalogoCancion c = new RocolaOsSpotifyCatalogoCancion { Id = id, Uri = m.Uri, Titulo = m.Titulo, Artista = m.Artista ?? "", Disco = "", DuracionMs = m.DuracionMs, Explicita = m.Explicita };
            return new SearchItem { Kind = 2, Display = (c.Artista.Length > 0 ? c.Artista + " - " : "") + c.Titulo, Key = "", AlbumRef = RocolaOsSpotifyCatalogoDiscoDe(c), TrackRef = RocolaOsSpotifyCatalogoPista(c) };
        }
    }
}
