// EL ANILLO DE CARGA DEL BUSCADOR (Rocola OS, modo Spotify; peticion del dueno del 23-11-2026: «Con el delay artificial del buscador, en donde
// salen los resultados saldra cargando... Y un anillo de carga en lo que salen los resultados, disenalo bien para que encaje con el aspecto del
// resto del programa»).
//
// Mientras el buscador con portadas espera a Spotify (rocolaOsSpEspera, g40: RocolaOs.SpotifyCatalogo.cs) NO ensena resultados (ni los de
// antes): la lista es una vacia aparte, el sitio de las tarjetas no dice «Sin resultados» y la casilla de arriba dice «Buscando…». Pasados
// 150 ms (para que una respuesta rapida no destelle) sale, con un fundido de 150 ms, una TARJETA DE CARGA como las de los resultados (la misma
// imagen horneada: fondo, borde y sombra; un 30 % mas ancha, centrada, en la primera fila): en el sitio de la portada un anillo (pista tenue y un
// arco de 100 grados, extremos redondos, del color del genero aclarado, una vuelta cada 0,9 s) y a la derecha, con las letras y colores de las
// tarjetas, «BUSCANDO», «Cargando…» y «En tu música y en Spotify». Al llegar la respuesta la lista cambia y la tarjeta se va sola.
// La tarjeta es la PIEZA 3 del buscador con portadas (la del texto bajo el cubo, que ahi no existe): una imagen chica propia que se rehace a
// 30 cuadros por segundo como mucho (su firma lleva el cuadro) y se sube sola con la GPU; el resto del buscador no se repinta.
// Ganchos (Codigo/BuscadorPortadasGpu.cs): g266 PiezaVivaNueva (donde va), g267 DibujaPiezaVivaNueva (dibujarlo), g268 FirmaPieza (el cuadro),
// g269 HorneaCartas (sin el aviso de «Sin resultados» mientras se espera), g270 TextoCuenta («Buscando…»).
// (1-12-2026, el buscador nuevo, RocolaOs.BuscadorEspera.cs) CON EL MOTOR NUEVO la tarjeta grande ya no sale: lo del disco se ve al instante y lo de Spotify
// llega a hasta cuatro CASILLAS RESERVADAS «BUSCANDO EN SPOTIFY» (tarjetas de Kind 4 de la misma lista de resultados; su dibujo, aqui: RocolaOsEsperaCarta, g680).
// Lo que brilla en ellas (las dos barras) es la pieza 3 otra vez, encima de las tarjetas: una imagen chica con solo las barras que corre a 30 cuadros por segundo
// mientras alguien espera (el resto de la casilla queda horneado con las demas tarjetas y no se repinta). Sin casillas, la pieza 3 es el anillo de siempre
// (con la funcion buscador2 apagada, o mientras el motor no manda).
// Sin Rocola OS, sin el modo Spotify o sin espera, nada de esto se activa: el buscador es el de XP tal cual.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private partial class SearchOverlay
        {
#if ROCOLA_GPU
            private List<SearchItem> rocolaOsEsperaLista;   // la lista vacia de la espera (la que esta en Results mientras se espera)
            private double rocolaOsEsperaDesde;             // desde cuando (GpuPanel.AhoraMs)
            private const double RocolaOsAnilloRetrasoMs = 150, RocolaOsAnilloFundeMs = 150, RocolaOsAnilloVueltaMs = 900, RocolaOsAnilloCuadroMs = 1000.0 / 30.0;

            // la lista de la espera: la misma si ya se esperaba (otra letra tecleada: el anillo sigue, no vuelve a salir), si no una nueva
            internal List<SearchItem> RocolaOsListaEspera()
            {
                if (!RocolaOsBuscando()) { rocolaOsEsperaLista = new List<SearchItem>(); rocolaOsEsperaDesde = GpuPanel.AhoraMs(); }
                return rocolaOsEsperaLista;
            }
            // se esta esperando a Spotify: lo que hay en los resultados es la lista vacia de la espera
            internal bool RocolaOsBuscando() { return rocolaOsEsperaLista != null && ReferenceEquals(Results, rocolaOsEsperaLista); }

            // cuanto lleva esperando (ms); menos de 0 si no se espera
            private double RocolaOsEsperaMs() { return RocolaOsBuscando() ? GpuPanel.AhoraMs() - rocolaOsEsperaDesde : -1.0; }
            // el cuadro del anillo (0 = todavia no sale): cambia 30 veces por segundo
            internal int RocolaOsAnilloCuadro()
            {
                if (RocolaOsReservando && RocolaOsViva.Filas) return 0;   // (la 59, viva_filas) lo mueve la tarjeta: nada que rehacer
                if (RocolaOsReservando)   // (casillas reservadas) el brillo de sus barras: un cuadro nuevo cada 33 ms mientras alguna se ve
                {
                    Rectangle u;
                    return RocolaOsEsperaUnion(out u) ? 1 + (int)(GpuPanel.AhoraMs() / RocolaOsAnilloCuadroMs) : 0;
                }
                double t = RocolaOsEsperaMs();
                return t < RocolaOsAnilloRetrasoMs ? 0 : 1 + (int)(t / RocolaOsAnilloCuadroMs);
            }
            // la tarjeta de carga (en coordenadas del buscador): la de la primera fila de resultados, centrada, un 30 % mas ancha que una tarjeta
            private Rectangle RocolaOsAnilloCarta()
            {
                RepartoBusca r = AseguraReparto();
                Rectangle q = r.Resultados;
                int w = Math.Min(q.Width, (int)Math.Round(r.CartaW * 1.3));
                return new Rectangle(q.X + (q.Width - w) / 2, q.Y, w, r.CartaH);
            }
            // el sitio de la imagen chica: la tarjeta con el sitio de su sombra
            internal bool RocolaOsAnilloPieza(out Rectangle donde)
            {
                donde = Rectangle.Empty;
                if (RocolaOsAnilloCuadro() == 0) return false;
                RepartoBusca r = AseguraReparto();
                if (r.Resultados.Width < 100 || r.CartaH < 20) return false;
                if (RocolaOsReservando)
                {
                    Rectangle u;
                    if (!RocolaOsEsperaUnion(out u)) return false;
                    donde = Rectangle.Inflate(u, Px(4, r.S), Px(4, r.S));
                    return true;
                }
                donde = Rectangle.Inflate(RocolaOsAnilloCarta(), Px(24, r.S), Px(24, r.S));
                return true;
            }
            internal void RocolaOsAnilloDibuja(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, int dx, int dy)
            {
                RocolaOsP3Empieza();
                Rectangle p;
                if (!RocolaOsAnilloPieza(out p)) return;
                if (RocolaOsReservando) { RocolaOsEsperaBrilla(g, ajuste, copia, medio, dx, dy); RocolaOsP3Acaba(p.Size); return; }
                RepartoBusca r = AseguraReparto(); AseguraFuentes(r.S);
                float s = r.S;
                double t = RocolaOsEsperaMs();
                double tc = Math.Floor(t / RocolaOsAnilloCuadroMs) * RocolaOsAnilloCuadroMs;   // el tiempo del cuadro (la firma lleva el mismo)
                float a = (float)Math.Max(0.0, Math.Min(1.0, (tc - RocolaOsAnilloRetrasoMs) / RocolaOsAnilloFundeMs));
                if (a <= 0f) a = 1f / 255f;
                Rectangle cr = RocolaOsAnilloCarta(); cr.Offset(dx, dy);
                // la tarjeta: la misma imagen horneada que las de resultados (fondo, borde y sombra), con el fundido de entrada
                Color v = Vivo(Accent);
                using (SKPaint capaP = new SKPaint { Color = new SKColor(255, 255, 255, (byte)Math.Round(255 * a)) })
                {
                    int capa = g.SaveLayer(capaP);
                    PegaQuieto(g, true, copia, Filtro.Bilineal, medio, QuietoCarta, cr, v, v);
                    g.RestoreToCount(capa);
                }
                Rectangle cov = CajaPortadaCarta(cr, s);
                float grueso = Px(5, s), diam = Math.Min(Px(52, s), cov.Width);
                float cx = cov.X + cov.Width / 2f, cy = cov.Y + cov.Height / 2f;
                float rad = (diam - grueso) / 2f;
                SKRect ov = new SKRect(cx - rad, cy - rad, cx + rad, cy + rad);
                float giro = (float)((tc % RocolaOsAnilloVueltaMs) / RocolaOsAnilloVueltaMs * 360.0);
                Color claro = Lighten(v, .35);
                using (SKPaint pista = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = grueso, Color = Color.FromArgb((int)Math.Round(60 * a), 207, 224, 255).Sk() })
                using (SKPaint arco = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = grueso, StrokeCap = SKStrokeCap.Round, Color = Color.FromArgb((int)Math.Round(255 * a), claro).Sk() })
                {
                    g.DrawOval(ov, pista);
                    g.DrawArc(ov, -90f + giro, 100f, false, arco);
                }
                // los textos con la misma disposicion que una tarjeta: tipo, titulo y subtitulo
                int tx = cov.Right + Px(12, s), tw = cr.Right - Px(10, s) - tx;
                int gap = Math.Max(2, Px(4, s));
                int hTipo = Alto(fnTipo), hTit = Alto(fnTitulo), hSub = Alto(fnSub);
                int y = cr.Y + (cr.Height - (hTipo + gap + hTit + gap + hSub)) / 2;
                int ia = (int)Math.Round(255 * a);
                Renglon(g, ajuste, copia, medio, "BUSCANDO", fnTipo, Color.FromArgb(ia, TipoServicio), tx, y + hTipo / 2f, tw);
                y += hTipo + gap;
                Renglon(g, ajuste, copia, medio, "Cargando\u2026", fnTitulo, Color.FromArgb(ia, Color.White), tx, y + hTit / 2f, tw);
                y += hTit + gap;
                Renglon(g, ajuste, copia, medio, "En tu m\u00fasica y en Spotify", fnSub, Color.FromArgb(ia, TextoSub), tx, y + hSub / 2f, tw);
            }

            // ---------------------------------------------------------------- las casillas reservadas «BUSCANDO EN SPOTIFY» ----------------------------------------------------------------
            // lo pone Form1 al poner los resultados: la lista lleva casillas reservadas (falta la respuesta de Spotify)
            internal bool RocolaOsReservando;
            // la casilla de arriba: «N resultados · y Spotify…» mientras se espera (sin nada del disco, «Buscando en Spotify…»)
            internal string RocolaOsCuentaEspera(string texto, int n)
            {
                if (!RocolaOsReservando) return texto;
                return n <= 0 ? "Buscando en Spotify\u2026" : texto + " \u00b7 y Spotify\u2026";
            }
            // el rectangulo de las casillas reservadas que se ven ahora (la union de sus tarjetas, en coordenadas del buscador); false si ninguna
            private bool RocolaOsEsperaUnion(out Rectangle u)
            {
                u = Rectangle.Empty;
                if (Results == null) return false;
                RepartoBusca r = AseguraReparto();
                int n = CartasTotales(), primera = resScroll * 2;
                bool hay = false;
                for (int j = 0; j < r.Filas * 2; j++)
                {
                    int i = primera + j;
                    if (i >= n) break;
                    if (!RocolaOsEsEspera(Results[i])) continue;
                    Rectangle c = CartaRect(i);
                    if (c.IsEmpty) continue;
                    u = hay ? Rectangle.Union(u, c) : c; hay = true;
                }
                return hay;
            }
            // donde van las cosas de una casilla reservada (el mismo reparto para la tarjeta horneada y para el brillo): el rotulo, y las dos barras
            private void RocolaOsEsperaSitios(Rectangle cr, float s, out int tx, out int tw, out int yTipo, out Rectangle barra1, out Rectangle barra2)
            {
                Rectangle cov = CajaPortadaCarta(cr, s);
                tx = cov.Right + Px(12, s); tw = cr.Right - Px(10, s) - tx;
                int gap = Math.Max(2, Px(4, s)), hTipo = Alto(fnTipo), hBar = Math.Max(4, Px(10, s));
                int total = hTipo + 2 * gap + hBar + Px(5, s) + hBar;
                yTipo = cr.Y + (cr.Height - total) / 2;
                int y1 = yTipo + hTipo + 2 * gap;
                barra1 = new Rectangle(tx, y1, Math.Max(2, Math.Min(tw, (int)(tw * 0.78f))), hBar);
                barra2 = new Rectangle(tx, y1 + hBar + Px(5, s), Math.Max(2, Math.Min(tw, (int)(tw * 0.5f))), hBar);
            }
            // g680: la tarjeta de una casilla reservada (se hornea con las demas): fondo, borde punteado verdoso, el icono de Spotify donde va la portada, el rotulo
            // y las dos barras quietas (el brillo lo pone la pieza 3 encima). La elegida lleva el resplandor y el aro de siempre. Sin portada que pedir: null.
            internal string RocolaOsEsperaCarta(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, Rectangle cr, bool sel)
            {
                if (ReferenceEquals(g, RocolaOsCartasFirma.Lienzo)) RocolaOsCartasFirma.Pintadas++;   // (53, pruebas) una casilla pintada en la imagen de las tarjetas
                float s = rep.S; Color v = Vivo(Accent);
                int radio = Px(14, s);
                if (sel) PegaQuieto(g, suave, copia, filtro, medio, QuietoCartaElegida, cr, v, v);
                using (SKPath gp = ContornoRedondo(cr, radio))
                {
                    if (!sel) { pincelS.Color = FondoCarta.Sk(); Pixel.Rellena(g, gp, pincelS, suave, medio, copia); }
                    using (SKPathEffect puntos = SKPathEffect.CreateDash(new float[] { 6f * s + 1f, 4f * s + 1f }, 0f))
                    using (SKPaint raya = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1.5f, 1.6f * s), Color = new SKColor(60, 170, 110, (byte)(sel ? 235 : 170)), PathEffect = puntos })
                        Pixel.Traza(g, gp, raya, suave, medio, copia);
                }
                Rectangle cov = CajaPortadaCarta(cr, s);
                using (SKPath cp = ContornoRedondo(cov, Math.Max(2, Px(8, s)))) { pincelS.Color = new SKColor(40, 60, 120, 150); Pixel.Rellena(g, cp, pincelS, suave, medio, copia); }
                RocolaOsIconoSpotify(g, cov.X + cov.Width / 2f, cov.Y + cov.Height / 2f, cov.Width * 0.30f, copia, medio, 205);
                int tx, tw, yTipo; Rectangle b1, b2;
                RocolaOsEsperaSitios(cr, s, out tx, out tw, out yTipo, out b1, out b2);
                if (tw < 8) return null;
                Renglon(g, ajuste, copia, medio, "BUSCANDO EN SPOTIFY", fnTipo, Color.FromArgb(143, 217, 174), tx, yTipo + Alto(fnTipo) / 2f, tw);
                foreach (Rectangle b in new Rectangle[] { b1, b2 })
                    using (SKPath bp = ContornoRedondo(b, Math.Max(1, b.Height / 2))) { pincelS.Color = new SKColor(80, 100, 170, 105); Pixel.Rellena(g, bp, pincelS, suave, medio, copia); }
                return null;
            }
            // la pieza 3 con casillas reservadas: SOLO las barras de cada una, con un brillo que corre de izquierda a derecha (una vuelta cada 1,1 s, como la maqueta)
            // (6-12-2026, la 53, B13) sin objetos de Skia nuevos por cuadro mas que el degradado (que lleva la fase): el pincel, los colores y paradas, y el contorno de
            // cada barra (el mismo mientras la barra no cambie de sitio) se guardan; y lo que se pinto se apunta (RocolaOsP3Barra) para subir a la tarjeta solo las barras
            private SKPaint rocolaOsBrilloPincel;
            private readonly Dictionary<Rectangle, SKPath> rocolaOsBrilloContornos = new Dictionary<Rectangle, SKPath>();
            private void RocolaOsEsperaBrilla(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, int dx, int dy)
            {
                RepartoBusca r = AseguraReparto(); AseguraFuentes(r.S);
                float s = r.S;
                int n = CartasTotales(), primera = resScroll * 2;
                float fase = (float)((GpuPanel.AhoraMs() % 1100.0) / 1100.0);
                if (rocolaOsBrilloPincel == null) rocolaOsBrilloPincel = new SKPaint { IsAntialias = true };
                if (rocolaOsBrilloContornos.Count > 32) { foreach (SKPath viejo in rocolaOsBrilloContornos.Values) viejo.Dispose(); rocolaOsBrilloContornos.Clear(); }
                for (int j = 0; j < r.Filas * 2; j++)
                {
                    int i = primera + j;
                    if (i >= n) break;
                    if (!RocolaOsEsEspera(Results[i])) continue;
                    Rectangle c = CartaRect(i);
                    if (c.IsEmpty) continue;
                    c.Offset(dx, dy);
                    int tx, tw, yTipo; Rectangle b1, b2;
                    RocolaOsEsperaSitios(c, s, out tx, out tw, out yTipo, out b1, out b2);
                    RocolaOsBrillaBarra(g, b1, fase, medio, copia);
                    RocolaOsBrillaBarra(g, b2, fase, medio, copia);
                }
            }
            private void RocolaOsBrillaBarra(SKCanvas g, Rectangle b, float fase, bool medio, bool copia)
            {
                RocolaOsBrillaBarraPinta(g, b, fase, medio, copia, rocolaOsBrilloPincel, rocolaOsBrilloContornos);
                RocolaOsP3Barra(b);
            }

            // ---------- (6-12-2026, la 53, B13) LO QUE CAMBIA DE LA PIEZA 3 ENTRE UNA IMAGEN Y LA SIGUIENTE ----------
            // Con casillas reservadas la imagen de la pieza 3 solo lleva las barras (lo demas, transparente). Entre dos imagenes seguidas que son las dos de barras, lo que
            // cambio cae dentro de las barras de la una y de la otra: la tarjeta sube solo esos rectangulos (Form1.RocolaOsPieza3Cambios, g980) en vez de la imagen
            // entera. Cada imagen se apunta con el numero de version que va a tener (EnsureUiPieza la numera justo despues de pintarla); cualquier otra cosa (el anillo,
            // nada que pintar, otra medida, una version que se salto) da null: se sube entera, como antes.
            internal const int RocolaOsP3Margen = 2;   // (el borde suavizado de cada barra)
            private List<Rectangle> rocolaOsP3Ahora = new List<Rectangle>(), rocolaOsP3Antes = new List<Rectangle>();
            private bool rocolaOsP3AhoraBarras, rocolaOsP3AntesBarras;
            private Size rocolaOsP3AhoraTam, rocolaOsP3AntesTam;
            internal int RocolaOsP3Ver = int.MinValue, RocolaOsP3VerAntes = int.MinValue;
            private void RocolaOsP3Empieza()
            {
                List<Rectangle> t = rocolaOsP3Antes; rocolaOsP3Antes = rocolaOsP3Ahora; rocolaOsP3Ahora = t; rocolaOsP3Ahora.Clear();
                rocolaOsP3AntesBarras = rocolaOsP3AhoraBarras; rocolaOsP3AhoraBarras = false;
                rocolaOsP3AntesTam = rocolaOsP3AhoraTam; rocolaOsP3AhoraTam = Size.Empty;
                RocolaOsP3VerAntes = RocolaOsP3Ver;
                Form1 f = RocolaOs.LaRocola;
                RocolaOsP3Ver = f != null ? f.RocolaOsPiezaVer(3) + 1 : int.MinValue;
            }
            private void RocolaOsP3Barra(Rectangle b) { rocolaOsP3Ahora.Add(Rectangle.Inflate(b, RocolaOsP3Margen, RocolaOsP3Margen)); }
            private void RocolaOsP3Acaba(Size tam) { rocolaOsP3AhoraBarras = true; rocolaOsP3AhoraTam = tam; }
            // los rectangulos que cambiaron entre la imagen 'desde' y la de ahora ('ver'), o null si no se sabe
            internal Rectangle[] RocolaOsP3Cambios(int ver, int desde)
            {
                if (!Nuevo || !rocolaOsP3AhoraBarras || !rocolaOsP3AntesBarras || RocolaOsP3Ver != ver || RocolaOsP3VerAntes != desde || desde != ver - 1) return null;
                if (rocolaOsP3AhoraTam != rocolaOsP3AntesTam || rocolaOsP3AhoraTam.IsEmpty) return null;
                Rectangle todo = new Rectangle(Point.Empty, rocolaOsP3AhoraTam);
                List<Rectangle> l = new List<Rectangle>(rocolaOsP3Ahora.Count + rocolaOsP3Antes.Count);
                foreach (Rectangle x in rocolaOsP3Antes) { Rectangle y = Rectangle.Intersect(x, todo); if (!y.IsEmpty && !l.Contains(y)) l.Add(y); }
                foreach (Rectangle x in rocolaOsP3Ahora) { Rectangle y = Rectangle.Intersect(x, todo); if (!y.IsEmpty && !l.Contains(y)) l.Add(y); }
                if (l.Count == 0) return null;
                RocolaOsP3Parciales++;
                return l.ToArray();
            }
            internal static long RocolaOsP3Parciales;   // (las pruebas y la medida) cuantas veces se subieron solo las barras
#endif
        }
#if ROCOLA_GPU
        // UNA BARRA QUE BRILLA de una casilla reservada (la pieza 3): el degradado oscuro-claro-oscuro corrido por la fase, con el pincel y el contorno que se guardan
        private static readonly SKColor[] rocolaOsBrilloColores = { new SKColor(80, 100, 170, 140), new SKColor(150, 175, 255, 215), new SKColor(80, 100, 170, 140) };
        private static readonly float[] rocolaOsBrilloParadas = { 0f, 0.5f, 1f };
        internal static void RocolaOsBrillaBarraPinta(SKCanvas g, Rectangle b, float fase, bool medio, bool copia, SKPaint pincel, Dictionary<Rectangle, SKPath> contornos)
        {
            float ancho = 2f * b.Width;   // un periodo del degradado (oscuro, claro, oscuro): mide el doble de la barra, como el 200 % de la maqueta
            float x0 = b.X - fase * ancho;
            SKPath bp;
            if (!contornos.TryGetValue(b, out bp)) { bp = ContornoRedondo(b, Math.Max(1, b.Height / 2)); contornos[b] = bp; }
            using (SKShader deg = SKShader.CreateLinearGradient(new SKPoint(x0, 0), new SKPoint(x0 + ancho, 0), rocolaOsBrilloColores, rocolaOsBrilloParadas, SKShaderTileMode.Repeat))
            {
                pincel.Shader = deg;
                Pixel.Rellena(g, bp, pincel, true, medio, copia);
                pincel.Shader = null;
            }
        }
        // la version de una pieza viva (la que tiene ahora; EnsureUiPieza la sube al rehacerla)
        internal int RocolaOsPiezaVer(int cual) { return cual >= 0 && cual < uiPiezaVer.Length ? uiPiezaVer[cual] : int.MinValue; }
        // g980 (BuscadorPortadasGpu.cs, CambiosPiezaBuscador): de la pieza 3, con las casillas reservadas, solo los rectangulos de las barras (lo demas no cambio)
        private Rectangle[] RocolaOsPieza3Cambios(int cual, int desde)
        {
            if (cual != 3 || searchOverlay == null || !RocolaOs.Activo) return null;
            Rectangle[] r = searchOverlay.RocolaOsP3Cambios(uiPiezaVer[cual], desde);
            if (rocolaOsP3Comprueba) RocolaOsP3Comprueba(r, desde);
            return r;
        }
        // (pruebas: ROCOLA_PRUEBA_P3=1) la imagen de la version anterior (la que tiene la tarjeta) contra la de ahora: todo punto distinto tiene que caer dentro de
        // los rectangulos que se suben; lo dice la bitacora («[p3] ...») cada 100 subidas por trozos
        private static readonly bool rocolaOsP3Comprueba = Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_P3") == "1";
        private byte[] rocolaOsP3Copia; private int rocolaOsP3CopiaVer = int.MinValue, rocolaOsP3CopiaW, rocolaOsP3CopiaH;
        internal static long RocolaOsP3Comprobadas, RocolaOsP3Fuera, RocolaOsP3Distintos, RocolaOsP3Subidos, RocolaOsP3Enteros;
        private void RocolaOsP3Comprueba(Rectangle[] r, int desde)
        {
            SKBitmap b = uiPieza[3];
            if (b == null) return;
            byte[] ahora = b.Bytes;
            if (r != null && rocolaOsP3Copia != null && rocolaOsP3CopiaVer == desde && rocolaOsP3CopiaW == b.Width && rocolaOsP3CopiaH == b.Height && ahora.Length == rocolaOsP3Copia.Length)
            {
                int w = b.Width, h = b.Height; long fuera = 0, distintos = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y * w + x) * 4;
                        if (ahora[i] == rocolaOsP3Copia[i] && ahora[i + 1] == rocolaOsP3Copia[i + 1] && ahora[i + 2] == rocolaOsP3Copia[i + 2] && ahora[i + 3] == rocolaOsP3Copia[i + 3]) continue;
                        distintos++;
                        bool dentro = false;
                        foreach (Rectangle q in r) if (q.Contains(x, y)) { dentro = true; break; }
                        if (!dentro) fuera++;
                    }
                RocolaOsP3Comprobadas++; RocolaOsP3Fuera += fuera; RocolaOsP3Distintos += distintos; RocolaOsP3Enteros += (long)w * h;
                foreach (Rectangle q in r) RocolaOsP3Subidos += (long)q.Width * q.Height;
                if (RocolaOsP3Comprobadas % 100 == 1 || fuera > 0)
                    RocolaOs.Apunta("buscador", "[p3] " + RocolaOsP3Comprobadas + " subidas por trozos comprobadas: " + RocolaOsP3Distintos + " puntos cambiaron, " + RocolaOsP3Fuera + " fuera de lo que se subio; se subieron " + RocolaOsP3Subidos + " puntos en vez de " + RocolaOsP3Enteros);
            }
            rocolaOsP3Copia = ahora; rocolaOsP3CopiaVer = uiPiezaVer[3]; rocolaOsP3CopiaW = b.Width; rocolaOsP3CopiaH = b.Height;
        }
#endif
    }
}
