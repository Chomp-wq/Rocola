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
                Rectangle p;
                if (!RocolaOsAnilloPieza(out p)) return;
                if (RocolaOsReservando) { RocolaOsEsperaBrilla(g, ajuste, copia, medio, dx, dy); return; }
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
            private void RocolaOsEsperaBrilla(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, int dx, int dy)
            {
                RepartoBusca r = AseguraReparto(); AseguraFuentes(r.S);
                float s = r.S;
                int n = CartasTotales(), primera = resScroll * 2;
                float fase = (float)((GpuPanel.AhoraMs() % 1100.0) / 1100.0);
                SKColor oscuro = new SKColor(80, 100, 170, 140), claro = new SKColor(150, 175, 255, 215);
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
                    foreach (Rectangle b in new Rectangle[] { b1, b2 })
                    {
                        float ancho = 2f * b.Width;   // un periodo del degradado (oscuro, claro, oscuro): mide el doble de la barra, como el 200 % de la maqueta
                        float x0 = b.X - fase * ancho;
                        using (SKShader deg = SKShader.CreateLinearGradient(new SKPoint(x0, 0), new SKPoint(x0 + ancho, 0), new SKColor[] { oscuro, claro, oscuro }, new float[] { 0f, 0.5f, 1f }, SKShaderTileMode.Repeat))
                        using (SKPaint pb = new SKPaint { IsAntialias = true, Shader = deg })
                        using (SKPath bp = ContornoRedondo(b, Math.Max(1, b.Height / 2)))
                            Pixel.Rellena(g, bp, pb, true, medio, copia);
                    }
                }
            }
#endif
        }
    }
}
