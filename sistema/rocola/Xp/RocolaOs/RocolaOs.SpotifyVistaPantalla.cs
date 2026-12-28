// LO QUE EL CLIENTE VE DE SPOTIFY, EN PANTALLA (encargo SV, 4-12-2026; la logica esta en RocolaOs.SpotifyVista.cs; la maqueta aprobada, en
// OBRA_49/maquetas/spotify/). Decision del dueno: los avisos dicen solo «Spotify no disponible» o «Spotify no disponible ahora».
//
// (A) SPOTIFY NO DISPONIBLE (RocolaOsSpDisp.Disponible: el nucleo no puede pedir, o la API sin red, frenada o con la llave rechazada; con un margen de
//     2 s para apagarse y para encenderse). En el buscador: las tarjetas de Spotify se ven tenues EN SU SITIO (con su marca verde), arriba dice
//     «Spotify no disponible ahora» donde iba «N resultados», las flechas las saltan y un clic o un PONER solo avisa «Spotify no disponible» (sin tomar
//     el turno ni cobrar: el credito no se toca). En una pared de un artista de Spotify y en el disco dorado: sus casillas de Spotify tenues, las
//     flechas las saltan y en la franja del letrero una pastilla «Spotify no disponible». Las tuyas, normales. Al volver, se aclaran con un fundido corto
//     y nada se mueve (la tenuidad es un alfa por cuadro: no se rehace ninguna imagen salvo la marca de las tarjetas).
// (B) «CARGANDO DE SPOTIFY…»: el anillo y el texto a la derecha del nombre del artista de lo que suena (la franja de abajo y el panel «AHORA SUENA»
//     del reposo), solo con una de Spotify de verdad (nunca con una tuya, tampoco con la tuya que suena desde Spotify por calidad: su ruta es la de tu MP3)
//     que lleva mas de 0,7 s sin sonar; se queda al menos 1 s y se va con el primer sonido. Un reloj de 125 ms lo mueve solo mientras hace falta.
//
// Ganchos (Codigo/): g850 TextoCuenta (BuscadorPortadasGpu.cs: el aviso de arriba), g851 MoveInPage (Form1.Biblioteca.cs: la pared salta lo tenue),
// g852 LlenaCartas (BuscadorPortadasGpu.cs: el alfa de la tarjeta), g853 MoveSelNuevo (BuscadorPortadasGpu.cs: las flechas saltan lo tenue),
// g854 BuildGpuGrid (Form1.Pared.cs: el alfa de la casilla), g855 DrawCtrlOverlay (Form1.Video.cs: el anillo de la franja), g856 y g857
// RenderIdlePanelEn y BuildIdlePanel (EstadoReposoGpu.cs: el anillo del reposo y su firma), g858 DibujaCartaNueva (BuscadorPortadasGpu.cs: la marca).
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
        // ¿una tarjeta del buscador es de Spotify (y no tuya)? Las casillas «BUSCANDO EN SPOTIFY» no (no tienen disco)
        private static bool RocolaOsEsSpotifyItem(SearchItem it)
        {
            if (it == null) return false;
            if (it.AlbumRef != null && RocolaOsEsSpotify(it.AlbumRef)) return true;
            return it.Kind == 2 && it.TrackRef != null && RocolaOsEsSpotify(it.TrackRef);
        }

        // g850 (BuscadorPortadasGpu.cs, TextoCuenta): arriba, donde iba «N resultados», el aviso de que Spotify no esta disponible
        private static string RocolaOsAvisoCuenta(string deXp)
        {
            if (!RocolaOs.Activo) return deXp;
            return RocolaOsSpDisp.Disponible ? deXp : RocolaOsSpDisp.Aviso;
        }

        // g859: el aviso de arriba en ambar (el mismo de la pastilla de la pared); el conteo normal, como siempre
        private static Color RocolaOsColorCuenta(Color deXp)
        {
            return RocolaOs.Activo && !RocolaOsSpDisp.Disponible ? Color.FromArgb(255, 226, 150) : deXp;
        }

        // g852 (BuscadorPortadasGpu.cs, LlenaCartas): el alfa de la tarjeta (se multiplica con el de su entrada); ademas, si lo disponible cambio,
        // la imagen de las tarjetas se rehace una vez (la marca de Spotify solo va con Spotify no disponible)
        private static float RocolaOsCartaAlfa(SearchItem it, SearchOverlay so)
        {
            if (!RocolaOs.Activo) return 1f;
            float a = RocolaOsSpDisp.Alfa;
            int v = RocolaOsSpDisp.Margen.Version;
            if (so != null && so.RocolaOsDispVer != v) { so.RocolaOsDispVer = v; so.DatosVer++; }
            return RocolaOsEsSpotifyItem(it) ? a : 1f;
        }
        private partial class SearchOverlay
        {
            internal int RocolaOsDispVer;
            // (la 59, vidrio_nuevo; g880, LlenaCartas) la tarjeta elegida es de vidrio: la de abajo se veia a traves y con un nombre largo salian los
            // dos letreros encimados (el quieto y el que se desliza). La de abajo se va en 120 ms, lo mismo que tarda en entrar la elegida (FocusAlpha).
            private int rocolaOsTapaDe = -1; private object rocolaOsTapaLista; private double rocolaOsTapaDesde;
            private void RocolaOsTapaCarta(ref float alfa, double ahora)
            {
                if (!RocolaOsVidrio59.Va) return;
                if (rocolaOsTapaDe != SelResult || !ReferenceEquals(rocolaOsTapaLista, Results)) { rocolaOsTapaDe = SelResult; rocolaOsTapaLista = Results; rocolaOsTapaDesde = ahora; }
                double q = 1.0 - Math.Min(1.0, (ahora - rocolaOsTapaDesde) / 120.0);
                alfa *= (float)(q * q * q);
            }
        }

        // g853 (BuscadorPortadasGpu.cs, MoveSelNuevo): las flechas saltan las tarjetas de Spotify que estan tenues (no se pueden pedir)
        private static int RocolaOsSaltaCartas(List<SearchItem> res, int sel, int antes, int dx, int dy, int n)
        {
            if (!RocolaOs.Activo || res == null || sel == antes || sel < 0 || sel >= res.Count || RocolaOsSpDisp.Disponible) return sel;
            if (!RocolaOsEsSpotifyItem(res[sel])) return sel;
            int paso = dy != 0 ? 2 * Math.Sign(dy) : (dx != 0 ? Math.Sign(dx) : 1);
            for (int k = sel + paso; k >= 0 && k < n && k < res.Count; k += paso)
                if (!RocolaOsEsSpotifyItem(res[k])) return k;
            return antes;   // (no hay otra en esa direccion: se queda donde estaba)
        }

        // g858 (BuscadorPortadasGpu.cs, DibujaCartaNueva): la marca verde de Spotify arriba a la derecha de la tarjeta, solo con Spotify no disponible
        private static void RocolaOsCartaMarca(SKCanvas g, bool copia, bool medio, SearchItem it, Rectangle cr, float s)
        {
            if (ReferenceEquals(g, RocolaOsCartasFirma.Lienzo)) RocolaOsCartasFirma.Pintadas++;   // (53, pruebas) una tarjeta pintada en la imagen de las tarjetas
            if (!RocolaOs.Activo || RocolaOsSpDisp.Disponible || !RocolaOsEsSpotifyItem(it)) return;
            float d = Math.Max(10f, 14f * s);
            RocolaOsIconoSpotify(g, cr.Right - 10f * s - d / 2f, cr.Y + 12f * s + d / 2f, d / 2f, copia, medio);
        }

        // ================================================================== LA PARED (de un artista de Spotify, el disco dorado)
        // ¿la casilla de esta pared se ve tenue? Solo en las paredes del buscador (las de verdad no tienen nada que apagar) y solo las de Spotify
        private static bool RocolaOsParedApagable(Album a)
        {
            if (!RocolaOs.Activo || a == null || !RocolaOsEsSpotify(a)) return false;
            Form1 f = RocolaOs.LaRocola;
            return f != null && RocolaOsParedSinLetras(f.currentLetter);
        }
        // g854 (Form1.Pared.cs, BuildGpuGrid): el alfa de la casilla
        private static float RocolaOsParedAlfa(Album a) { return RocolaOsParedApagable(a) ? RocolaOsSpDisp.Alfa : 1f; }
        // g881 (D3D9Star.cs): el alfa de la portada ELEGIDA (el cubo) de la pared: la casilla elegida de Spotify (el disco dorado) tambien se apaga
        internal static float RocolaOsParedSelAlfa()
        {
            if (!RocolaOs.Activo || RocolaOsSpDisp.Disponible) return 1f;
            return RocolaOsParedSelAlfaCalc();
        }
        private static float RocolaOsParedSelAlfaCalc()
        {
            try { return RocolaOs.LaRocola == null ? 1f : RocolaOs.LaRocola.RocolaOsParedSelAlfaDe(); } catch { return 1f; }
        }
        // (la 53, B18) se apaga solo una casilla de Spotify de una pared del buscador: en la pared de verdad (cualquier otra letra) es siempre 1, sin pedir la lista
        // de la letra en cada cuadro (con el catalogo, armar la letra pasa por la pared con sus pedidos); en la del buscador, si la casilla elegida se apaga se
        // decide una vez por disco elegido y por cuadro solo queda el alfa del fundido
        private Album rocolaOsSelAlfaDisco; private bool rocolaOsSelAlfaApagable;
        internal static long RocolaOsSelAlfaDecisiones;   // (las pruebas y la medida)
        private float RocolaOsParedSelAlfaDe()
        {
            if (!RocolaOsParedSinLetras(currentLetter)) return 1f;   // (RocolaOsParedApagable lo pide: fuera de las paredes del buscador nada se apaga)
            List<Album> lista = CurrentList();
            if (lista == null || selAlbumIndex < 0 || selAlbumIndex >= lista.Count) return 1f;
            Album a = lista[selAlbumIndex];
            if (a == null || !ReferenceEquals(a, rocolaOsSelAlfaDisco))
            {
                rocolaOsSelAlfaDisco = a;
                rocolaOsSelAlfaApagable = RocolaOsParedApagable(a);
                RocolaOsSelAlfaDecisiones++;
            }
            return rocolaOsSelAlfaApagable ? RocolaOsSpDisp.Alfa : 1f;
        }
        // g851 (Form1.Biblioteca.cs, MoveInPage): las flechas saltan las casillas tenues de la pared (no se pueden abrir); si no hay otra, se queda
        private int RocolaOsSaltaPared(int local, int cnt, int delta)
        {
            if (!RocolaOs.Activo || delta == 0 || cnt <= 1 || RocolaOsSpDisp.Disponible) return local;
            try
            {
                List<Album> lista = CurrentList();
                int ini = page * PageSize;
                int antes = selAlbumIndex - ini;
                if (antes < 0 || antes >= cnt) antes = 0;
                int paso = delta > 0 ? 1 : -1;
                int k = local;
                for (int i = 0; i < cnt; i++)
                {
                    int ix = ini + k;
                    if (ix >= 0 && ix < lista.Count && !RocolaOsParedApagable(lista[ix])) return k;
                    k = (((k + paso) % cnt) + cnt) % cnt;
                }
                return antes;
            }
            catch { return local; }
        }
        // la pastilla «Spotify no disponible» del letrero de la pared (RocolaOsParedLetrero): a la derecha, ambar; si no cabe, no sale
        private static void RocolaOsParedAviso(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, int w, int h, Rocola.Nativo.Letra f, float cy, float finCapsula)
        {
            if (!RocolaOs.Activo || RocolaOsSpDisp.Disponible) return;
            string t = RocolaOsSpDisp.AvisoCorto;
            SizeF sz = TextoGdiPlus.Mide(t, f, ajuste, new SizeF(0, 0), null);
            float padX = h * 0.22f, alto = Math.Min(h - 6f, Math.Max(sz.Height, h * 0.34f) + h * 0.22f), ico = alto * 0.5f;
            float ancho = padX * 2f + ico + h * 0.1f + sz.Width;
            float x = w - ancho - h * 0.12f;
            if (x < finCapsula + h * 0.12f) return;
            RectangleF caps = new RectangleF(x, cy - alto / 2f, ancho, alto);
            using (SKPath pc = Redondeado(caps, alto / 2f))
            using (SKPaint fondo = new SKPaint { Color = Color.FromArgb(120, 70, 46, 8).Sk() })
            using (SKPaint filo = new SKPaint { Color = Color.FromArgb(170, 224, 168, 70).Sk(), StrokeWidth = 1.2f })
            {
                Pixel.Rellena(g, pc, fondo, true, medio, copia);
                Pixel.Traza(g, pc, filo, true, medio, copia);
            }
            Color ambar = Color.FromArgb(255, 226, 150);
            // el triangulo de aviso
            float tx = x + padX, ty = cy - ico / 2f;
            using (SKPath tri = new SKPath())
            using (SKPaint lin = new SKPaint { Color = ambar.Sk(), StrokeWidth = Math.Max(1.2f, ico * 0.12f) })
            {
                tri.MoveTo(tx + ico / 2f, ty); tri.LineTo(tx + ico, ty + ico * 0.9f); tri.LineTo(tx, ty + ico * 0.9f); tri.Close();
                Pixel.Traza(g, tri, lin, true, medio, copia);
                Pixel.Linea(g, tx + ico / 2f, ty + ico * 0.32f, tx + ico / 2f, ty + ico * 0.58f, lin, true, medio, copia);
                Pixel.Linea(g, tx + ico / 2f, ty + ico * 0.72f, tx + ico / 2f, ty + ico * 0.74f, lin, true, medio, copia);
            }
            CtrlTxt(g, true, ajuste, copia, medio, f, t, tx + ico + h * 0.1f, (int)cy, ambar);
        }
        // (el letrero se rehace cuando Spotify cambia: se avisa a la barra una vez por cambio; lo llama el latido del catalogo y el reloj de abajo)
        private int rocolaOsParedAvisoVer = -1;
        private void RocolaOsParedAvisoAlDia()
        {
            bool disp = RocolaOsSpDisp.Disponible;   // (pone al dia el margen)
            int v = RocolaOsSpDisp.Margen.Version;
            if (v == rocolaOsParedAvisoVer) return;
            rocolaOsParedAvisoVer = v;
            try { if (letterBar != null) letterBar.Invalidate(); Invalidate(); } catch { }
        }

        // ================================================================== «CARGANDO DE SPOTIFY…»
        private readonly RocolaOsSpotifyCargando rocolaOsCargando = new RocolaOsSpotifyCargando();
        // (la 55, MR) «PREPARANDO CANCIÓN…»: el mismo anillo con otro texto mientras se prepara (la medida rapida: RocolaOs.MedidaRapida.cs) la que se acaba de
        // poner con la rocola callada, con las MISMAS reglas (sale si pasa de 0,7 s, 1 s como minimo, se va al empezar a sonar: al armarse su cadena)
        private readonly RocolaOsSpotifyCargando rocolaOsPreparando = new RocolaOsSpotifyCargando();
        private bool rocolaOsPreparandoVio;
        private object rocolaOsCargandoItem; private string rocolaOsCargandoUri; private int rocolaOsCargandoCuadro = -2; private bool rocolaOsCargandoVio;
        private Timer rocolaOsCargandoReloj; private int rocolaOsCargandoOcioso; private readonly object rocolaOsCargandoCj = new object();
        // lo pide quien sabe que va a sonar una de Spotify (la fuente al abrirse, el latido): arma el reloj de 125 ms si no corre (hilo cualquiera)
        internal void RocolaOsCargandoArma()
        {
            if (!RocolaOs.Activo) return;
            lock (rocolaOsCargandoCj)
            {
                rocolaOsCargandoOcioso = 0;
                if (rocolaOsCargandoReloj == null) rocolaOsCargandoReloj = new Timer(RocolaOsCargandoPulso, null, 125, 125);
                else rocolaOsCargandoReloj.Change(125, 125);
            }
        }
        private void RocolaOsCargandoPulso(object _)
        {
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return;
            RocolaOs.Encarga("spotify:cargando", delegate { f.RocolaOsCargandoTick(); });
        }
        // cada 125 ms mientras hace falta (hilo de la pantalla); tambien lo llama el latido
        internal void RocolaOsCargandoTick()
        {
            if (!RocolaOs.Activo) return;
            PlayItem np = nowPlaying;
            bool propia = np != null && !np.IsVideo && np.Song != null && RocolaOsSpotify.Encendido && RocolaOsSpotify.EsUriDeCancion(np.Song.Path);
            string uri = propia ? np.Song.Path : null;
            if (!ReferenceEquals(np, rocolaOsCargandoItem))
            {
                if (rocolaOsCargandoUri != null) RocolaOsSpotifySono.Olvida(rocolaOsCargandoUri);   // la anterior ya acabo: que su «ya sono» no valga para otra vez que se pida
                rocolaOsCargandoItem = np; rocolaOsCargandoUri = uri;
            }
            bool sono = propia && RocolaOsSpotifySono.Sono(uri);
            long ahora = RocolaOsSpDisp.Ahora();
            bool v = rocolaOsCargando.Actualiza(ahora, np, propia, sono);
            // (la 55, MR) «Preparando canción…»: la que suena es la que se prepara (o se preparo) y aun no se arma
            bool prep = !propia && np != null && !np.IsVideo && ReferenceEquals(np, RocolaOsMedidaRapida.Item) && RocolaOsMedidaRapida.ConPreparando;
            bool sonoP = prep && ReferenceEquals(np, RocolaOsMedidaRapida.Armada);
            bool vp = rocolaOsPreparando.Actualiza(ahora, np, prep, sonoP);
            bool cambioTexto = vp != rocolaOsPreparandoVio;
            rocolaOsPreparandoVio = vp;
            v = v || vp;
            int c = v ? RocolaOsSpotifyCargando.Cuadro(ahora) : -1;
            if (v != rocolaOsCargandoVio || c != rocolaOsCargandoCuadro || cambioTexto)
            {
                // (la 53, B17) si sigue saliendo y solo giro el anillo, la franja se repinta y se sube solo en el recuadro del anillo (g982); si sale o se va, entera
                if (v && rocolaOsCargandoVio && !cambioTexto) rocolaOsCargandoSoloGiro = true; else rocolaOsCargandoEntera = true;
                rocolaOsCargandoVio = v; rocolaOsCargandoCuadro = c;
                uiBotLastSig = SigNada;        // la franja de abajo se rehace en el siguiente cuadro
                CambioElPanelDeReposo();       // y el panel del reposo (su firma lleva el cuadro: g857)
            }
            RocolaOsParedAvisoAlDia();
            // sin una de Spotify a la vista ni «Cargando» saliendo, el reloj se aparta tras 2,5 s
            if (propia && !sono || v || prep && !sonoP) { rocolaOsCargandoOcioso = 0; return; }
            if (++rocolaOsCargandoOcioso >= 20)
                lock (rocolaOsCargandoCj) { if (rocolaOsCargandoReloj != null) rocolaOsCargandoReloj.Change(Timeout.Infinite, Timeout.Infinite); }
        }
        internal bool RocolaOsCargandoSale { get { return RocolaOs.Activo && (rocolaOsCargando.Visible || rocolaOsPreparando.Visible); } }
        // (la 55, MR) el texto del anillo: «Preparando canción…» si es eso lo que sale (nunca a la vez que el de Spotify: la de Spotify no se prepara)
        internal const string RocolaOsTextoCargando = "Cargando de Spotify…", RocolaOsTextoPreparando = "Preparando canción…";
        internal bool RocolaOsPreparandoSale { get { return RocolaOs.Activo && rocolaOsPreparando.Visible && !rocolaOsCargando.Visible; } }
        private string RocolaOsCargandoTexto { get { return RocolaOsPreparandoSale ? RocolaOsTextoPreparando : RocolaOsTextoCargando; } }

        private static Rocola.Nativo.Letra rocolaOsCargandoLetra; private static int rocolaOsCargandoLetraPx = -1;
        private static Rocola.Nativo.Letra RocolaOsCargandoFuente(int px)
        {
            if (rocolaOsCargandoLetra == null || rocolaOsCargandoLetraPx != px)
            {
                if (rocolaOsCargandoLetra != null) rocolaOsCargandoLetra.Dispose();
                rocolaOsCargandoLetra = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px, false);
                rocolaOsCargandoLetraPx = px;
            }
            return rocolaOsCargandoLetra;
        }
        // el anillo (como el de la tarjeta de carga del buscador: una pista tenue y un arco que gira) y «Cargando de Spotify…», con la letra en x y el centro en cy;
        // devuelve donde acaba (para saber si cabe, se mide antes con limite)
        // (con el cuadro del giro dado: la prueba de la 53 gira el anillo a mano)
        internal static void RocolaOsCargandoDibuja(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, float x, float cy, int px, float limite, Color tinta, int cuadro)
        { RocolaOsCargandoDibuja(g, ajuste, copia, medio, x, cy, px, limite, tinta, cuadro, RocolaOsTextoCargando); }
        // (la 55, MR) con el texto: «Cargando de Spotify…» o «Preparando canción…» (el mismo anillo, la misma letra, el mismo sitio)
        internal static void RocolaOsCargandoDibuja(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, float x, float cy, int px, float limite, Color tinta, int cuadro, string texto)
        {
            Rocola.Nativo.Letra f = RocolaOsCargandoFuente(px);
            float d = px * 0.95f, gap = px * 0.45f, w = TextoGdiPlus.Mide(texto, f, ajuste, SizeF.Empty, null).Width;
            if (x + d + gap + w > limite) return;
            float grueso = Math.Max(1.6f, d * 0.14f), rad = (d - grueso) / 2f, cx = x + d / 2f;
            SKRect ov = new SKRect(cx - rad, cy - rad, cx + rad, cy + rad);
            float giro = cuadro * 45f;
            using (SKPaint pista = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = grueso, Color = Color.FromArgb(70, tinta).Sk() })
            using (SKPaint arco = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = grueso, StrokeCap = SKStrokeCap.Round, Color = tinta.Sk() })
            {
                g.DrawOval(ov, pista);
                g.DrawArc(ov, -90f + giro, 100f, false, arco);
            }
            FormatoTexto fmt = new FormatoTexto(); fmt.Vertical = Alinea.Centro; fmt.Banderas = BanderasTexto.SinPartir;
            float h = f.AltoRenglon;
            using (SKPaint pincel = new SKPaint { Color = tinta.Sk() })
                TextoGdiPlus.Escribe(g, texto, f, ajuste, pincel, new RectangleF(x + d + gap, cy - h, w + 4f, 2f * h), fmt, copia, medio);
        }
        // g855 (Form1.Video.cs, DrawCtrlOverlay): al dibujar la capsula de los creditos de la franja (una vez por imagen, en cualquiera de las dos disposiciones), a la
        // derecha del renglon del artista (su nombre, la pastilla del genero y el letrero), el «Cargando de Spotify…»
        private static void RocolaOsCargandoFranja(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, IVista c)
        {
            Form1 f = RocolaOs.LaRocola;
            if (f != null && ReferenceEquals(c, f.pastCred)) f.RocolaOsF6ApuntaArtista();   // (la 60) donde queda el renglon del artista, para lo que avanza la cancion
            if (f == null || !f.RocolaOsCargandoSale || !ReferenceEquals(c, f.pastCred) || f.lblNow == null) return;
            try
            {
                float x, cy, limite; int px;
                f.RocolaOsCargandoFranjaSitio(out x, out cy, out px, out limite);
                f.rocolaOsCargandoAnilloHecho = RocolaOsCargandoAnillo(x, cy, px);
                RocolaOsCargandoDibuja(g, ajuste, copia, medio, x, cy, px, limite, Color.FromArgb(206, 220, 246), RocolaOsSpotifyCargando.Cuadro(RocolaOsSpDisp.Ahora()), f.RocolaOsCargandoTexto);
            }
            catch { }
        }
        // donde va en la franja (en coordenadas de la rocola): la x de la letra, el centro, el tamano y hasta donde cabe
        private void RocolaOsCargandoFranjaSitio(out float x, out float cy, out int px, out float limite)
        {
            int baja = LetraLejosActiva() ? BajaArtistaLejos() : 0;
            x = FinRenglonArtista() + 16f;
            px = Math.Max(11, Math.Min(24, (int)Math.Round(lblNow.Font.Px)));   // (la 59) la letra del renglon del artista
            cy = lblNow.Top + baja + lblNow.Height / 2f;
            limite = lblNowTop != null ? lblNowTop.Left + lblNowTop.Width : lblNow.Right + 300f;
            Rectangle fila = CajaSiguienteCompacto();
            if (!fila.IsEmpty && fila.Bottom > cy - px && fila.Top < cy + px) limite = Math.Min(limite, fila.Left - 8f);
            // y mas chica solo si no cabe antes de la tarjeta de la fila (se mide con la letra del artista, sin armar otra)
            float pide = px * 1.4f + TextoGdiPlus.Mide(RocolaOsCargandoTexto, lblNow.Font, AjusteLetra.SuaveAjustada, SizeF.Empty, null).Width * px / lblNow.Font.Px;
            if (x + pide > limite) px = Math.Max(11, (int)(px * (limite - x) / pide));
        }
        // (la 53, B17) EL RECUADRO DEL ANILLO (lo unico que cambia mientras «Cargando de Spotify…» sigue saliendo: su giro), con margen para el borde suavizado
        internal static Rectangle RocolaOsCargandoAnillo(float x, float cy, int px)
        {
            float d = px * 0.95f;   // (el del dibujo: el trazo, sus extremos redondos y el suavizado caben en d)
            return Rectangle.FromLTRB((int)Math.Floor(x) - 3, (int)Math.Floor(cy - d / 2f) - 3, (int)Math.Ceiling(x + d) + 3, (int)Math.Ceiling(cy + d / 2f) + 3);
        }
        private bool rocolaOsCargandoSoloGiro, rocolaOsCargandoEntera;
        private Rectangle rocolaOsCargandoAnilloHecho = Rectangle.Empty;   // donde se pinto el anillo la ultima vez
        internal static long RocolaOsCargandoRecuadros;   // (las pruebas y la medida) cuantas veces la franja se repinto solo por el anillo
        // g982 (FranjaLigeraGpu.cs, ZonaFranja): lo que hay que repintar de la franja (en coordenadas de la rocola; vacio = entera). Lo unico que cambia: si solo giro
        // el anillo y nada mas (ni el reloj ni la barra), su recuadro (el de antes y el de ahora) en vez de la franja entera. (El encargo S dejaba como en la 52 el
        // caso de «Cargando» que sale o se va, o gira, en el mismo cuadro en que cambia el reloj o la barra: solo se repintaba el recuadro del reloj o de la barra.)
        // (la 53, al juntar) EL DESCUIDO DE LA 52, ARREGLADO: «Cargando» se va con el primer sonido, justo cuando el reloj cambia («0:02 / 0:00» pasa a
        // «0:02 / 0:33»): con solo el recuadro del reloj, el anillo y su texto se quedaban pintados con la cancion ya sonando (la escena `spcargando` de
        // catalogo lo atrapo dos veces de dos con todo junto). Ahora si sale o se va, la franja ENTERA; y si gira cuando tambien cambia el reloj o la barra,
        // los dos recuadros. Lo que se ve es lo que la maqueta aprobada dice (el anillo se va con el primer sonido); nada mas cambia.
        private Rectangle RocolaOsCargandoZona(Rectangle z)
        {
            if (rocolaOsCargandoEntera) { rocolaOsCargandoEntera = false; rocolaOsCargandoSoloGiro = false; return Rectangle.Empty; }
            if (uiBotLastSig == SigNada && !rocolaOsCargandoSoloGiro) return Rectangle.Empty;   // (la 65) alguien pidio la franja entera (cambio un interruptor): el reloj que cambia a la vez no la deja a medias
            bool entera; z = RocolaOsFranjaCapsulas(z, out entera);   // (la 65) la capsula que se mueve, por su recuadro
            if (entera) { rocolaOsCargandoSoloGiro = false; return Rectangle.Empty; }
            if (!rocolaOsCargandoSoloGiro) return z;
            rocolaOsCargandoSoloGiro = false;
            if (!RocolaOs.Activo || lblNow == null || rocolaOsCargandoAnilloHecho.IsEmpty || !RocolaOsCargandoSale) return Rectangle.Empty;
            float x, cy, limite; int px;
            RocolaOsCargandoFranjaSitio(out x, out cy, out px, out limite);
            Rectangle r = Rectangle.Union(rocolaOsCargandoAnilloHecho, RocolaOsCargandoAnillo(x, cy, px));
            if (!z.IsEmpty) return Rectangle.Union(z, r);
            RocolaOsCargandoRecuadros++;
            return r;
        }
        // g856 (EstadoReposoGpu.cs, RenderIdlePanelEn): en el panel «AHORA SUENA», a la derecha del artista y de su pastilla del genero
        private static void RocolaOsCargandoReposo(SKCanvas g, AjusteLetra ajuste, int w, int h, ReposoGrande extra, string artist, Rocola.Nativo.Letra big, Rocola.Nativo.Letra normal, int tx, int tw)
        {
            Form1 f = RocolaOs.LaRocola;
            if (f == null || !f.RocolaOsCargandoSale) return;
            try
            {
                float titleH = Math.Min(90, h * .28f);
                float artistY = extra != null ? 56f + big.AltoRenglon + 4f + 6f : 56f + titleH + 6f, hArt = normal.AltoRenglon + 2f;
                float anchoArt = TextoGdiPlus.Mide(artist ?? "", normal, ajuste, SizeF.Empty, null).Width;
                float x = tx + Math.Min(anchoArt, tw) + 16f;
                if (extra != null && extra.GeneroCaja.Width > 0f && extra.GeneroCaja.Y < artistY + hArt) x = Math.Max(x, extra.GeneroCaja.Right + 14f);   // (la pastilla al lado)
                int px = Math.Max(11, (int)(normal.AltoRenglon * 0.72f));
                RectangleF ca = RocolaOsRep59Gr.ArtistaCaja;   // (la 59) con el texto grande: al lado de la pastilla del genero o del artista, donde haya mas sitio
                if (extra != null && ca.Height > 0f)
                {
                    RectangleF ge = extra.GeneroCaja;
                    bool abajo = ge.Width > 0f && ge.Y >= ca.Bottom - 2f, alGenero = ge.Width > 0f && (!abajo || ge.Right < ca.Right);
                    artistY = alGenero ? ge.Y : ca.Y; hArt = alGenero ? ge.Height : ca.Height; x = (alGenero ? ge.Right : ca.Right) + 14f;
                }
                RocolaOsCargandoDibuja(g, ajuste, false, false, x, artistY + hArt / 2f, px, tx + tw, Color.FromArgb(206, 220, 246), RocolaOsSpotifyCargando.Cuadro(RocolaOsSpDisp.Ahora()), f.RocolaOsCargandoTexto);
            }
            catch { }
        }
        // g857 (EstadoReposoGpu.cs, BuildIdlePanel): lo que cambia el panel del reposo entra a su firma
        private static string RocolaOsCargandoSigReposo()
        {
            Form1 f = RocolaOs.LaRocola;
            return (RocolaOsPausaFiesta.Quiere ? "|pausa|" : "") + RocolaOsRep59.Firma(f) + (f != null && f.RocolaOsCargandoSale ? (f.RocolaOsPreparandoSale ? "P" : "C") + RocolaOsSpotifyCargando.Cuadro(RocolaOsSpDisp.Ahora()).ToString() : "");
        }
    }
}
