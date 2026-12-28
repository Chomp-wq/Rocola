// (la 59, «Rocola mas viva»: viva_vidrio, viva_luz, viva_filas, viva_vuela) EL BUSCADOR: lo que sale del formulario. Lo que se dibuja
// en la tarjeta cada cuadro, en RocolaOs.VivaBuscadorGpu59.cs. Con la clave en 0, el buscador de antes, punto por punto.
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private partial class SearchOverlay
        {
            // (g2075) VIVA_VIDRIO: el fondo oscuro detras del teclado (y de las sugerencias) y, si hay algo escrito, detras de los
            // resultados. Va en la imagen quieta, debajo de todo. EL MATERIAL ESTA SOLO AQUI (RocolaOsBusPanel).
            private void RocolaOsBusVidrio(SKCanvas g, RepartoBusca r)
            {
                if (!RocolaOsViva.Vidrio) return;
                Rectangle izq, der;
                RocolaOsBusPaneles(r, out izq, out der);
                RocolaOsBusPanel(g, izq, r.S);
                if (!der.IsEmpty) RocolaOsBusPanel(g, der, r.S);
            }
            internal static void RocolaOsBusPanel(SKCanvas g, Rectangle q, float s)
            {
                if (RocolaOsVidrio59.Va) { RocolaOsVidrio59.Horneada(g, new SKRect(q.Left, q.Top, q.Right, q.Bottom), 13f * s, s); return; }
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(9, 16, 46, 214) })
                {
                    SKRect rc = new SKRect(q.Left, q.Top, q.Right, q.Bottom);
                    float radio = 13f * s;   // (menor que el margen de 16: el recorte de la imagen quieta no corta la esquina)
                    g.DrawRoundRect(rc, radio, radio, p);
                    p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 1.6f * s; p.Color = new SKColor(120, 160, 235, 97);
                    g.DrawRoundRect(rc, radio, radio, p);
                }
            }
            private bool RocolaOsBusHayTexto() { return !string.IsNullOrEmpty(Query) || ModoAtajo != null; }
            private void RocolaOsBusPaneles(RepartoBusca r, out Rectangle izq, out Rectangle der)
            {
                float s = r.S;
                int m = Px(16, s), arriba = r.Teclado.Top - Px(32, s), abajo = r.Ayudas.Top - Px(2, s);
                bool texto = RocolaOsBusHayTexto();
                int fondo = texto ? abajo : r.Teclado.Bottom + m;
                izq = Rectangle.FromLTRB(Math.Max(2, r.Teclado.Left - m), arriba, r.Teclado.Right + m, Math.Max(fondo, r.Teclado.Bottom + m));
                der = texto ? Rectangle.FromLTRB(r.Resultados.Left - m, arriba, Math.Min(Width - 2, r.Barra.Right + Px(10, s)), Math.Max(abajo, r.Resultados.Bottom + m)) : Rectangle.Empty;
            }
            // (g2076 y RocolaOsQuietoDatos) lo que cambia esos fondos, para que la imagen quieta se rehaga entera
            internal int RocolaOsBusVidrioClave() { return !RocolaOsViva.Vidrio ? 0 : (RocolaOsBusHayTexto() ? 2 : 1) + 2 * RocolaOsVidrio59.Clave; }
            // (vidrio_nuevo) donde van los dos fondos, en la pantalla
            internal bool RocolaOsBusVidrio59(out Rectangle izq, out Rectangle der, out float radio)
            {
                RepartoBusca r = AseguraReparto();
                RocolaOsBusPaneles(r, out izq, out der);
                izq.Offset(Left, Top); if (!der.IsEmpty) der.Offset(Left, Top);
                radio = 13f * r.S;
                return true;
            }

            // (g2080) VIVA_LUZ: con nada escrito el cursor no se hornea (parpadea en la tarjeta). Guarda donde va (coordenadas del buscador).
            internal RectangleF RocolaOsBusCursorEn;
            private bool RocolaOsBusCursor(float x, Rectangle caja, float ancho, int dx, int dy)
            {
                if (!RocolaOsViva.Luz || Escrito.Length != 0) { RocolaOsBusCursorEn = RectangleF.Empty; return false; }
                float alto = caja.Height * .54f;
                RocolaOsBusCursorEn = new RectangleF(x - dx + ancho * .3f, caja.Y - dy + (caja.Height - alto) / 2f, Math.Max(2f, 3.4f * rep.S), alto);
                return true;
            }
            // donde va el brillo lento de «Escribe el nombre» (vacio si no invita)
            internal bool RocolaOsBusInvitacion(out PointF centro, out float ancho)
            {
                centro = PointF.Empty; ancho = 0f;
                if (!RocolaOsViva.Luz || !RocolaOsVista59.Buscador || ModoAtajo != null || !string.IsNullOrEmpty(Query)) return false;
                RepartoBusca r = AseguraReparto();
                float s = r.S, y = r.Resultados.Y + Math.Max(8f, Math.Min(110f * s, r.Resultados.Height * .18f));
                centro = new PointF(r.Resultados.X + r.Resultados.Width / 2f, y + Math.Max(20f, 35f * s) * .7f);
                ancho = 210f * s;
                return true;
            }
            internal bool RocolaOsBusSinEscribir { get { return Escrito.Length == 0 && ModoAtajo == null; } }
            internal float RocolaOsBusEscala { get { return AseguraReparto().S; } }
            internal bool RocolaOsBusFoco(out int carta) { carta = SelResult; return FocusResults; }

#if ROCOLA_GPU
            // (g2081) VIVA_FILAS: al bajar o subir una fila, las tarjetas se deslizan en vez de volver a entrar una por una
            private const double RocolaOsFilaMs = 170;
            private double rocolaOsFilaDesde = -1e9; private int rocolaOsFilaDelta, rocolaOsFilaVista = -1; private object rocolaOsFilaLista;
            internal void RocolaOsBusFila(ref CartaGpu c, int j, double ahora)
            {
                if (!RocolaOsViva.Filas) return;
                if (j == 0)
                {
                    if (!ReferenceEquals(rocolaOsFilaLista, Results)) { rocolaOsFilaLista = Results; rocolaOsFilaDesde = -1e9; }
                    else if (rocolaOsFilaVista >= 0 && Math.Abs(resScroll - rocolaOsFilaVista) == 1) { rocolaOsFilaDelta = resScroll - rocolaOsFilaVista; rocolaOsFilaDesde = ahora; }
                    rocolaOsFilaVista = resScroll;
                }
                double k = (ahora - rocolaOsFilaDesde) / RocolaOsFilaMs;
                if (k >= 1.0 || j >= hornoN) return;
                hornoDesde[j] = rocolaOsFilaDesde - 10000.0;   // ya entraron: sin la entrada de una por una
                int fila = (hornoIndice0 + j) / 2 - resScroll;
                bool nueva = rocolaOsFilaDelta > 0 ? fila == rep.Filas - 1 : fila == 0;
                c.Alfa = RocolaOsCartaAlfa(hornoItem[j], this) * (nueva ? RocolaOsViva.Lim((float)k * 1.1f) : 1f);
                c.Dy = RocolaOsBusFilaDy(ahora);
            }
            // lo que le falta por subir (o bajar) a la lista ahora mismo
            internal float RocolaOsBusFilaDy(double ahora)
            {
                if (!RocolaOsViva.Filas) return 0f;
                double k = (ahora - rocolaOsFilaDesde) / RocolaOsFilaMs;
                return k >= 1.0 ? 0f : rocolaOsFilaDelta * (rep.CartaH + rep.CartaHueco) * (1f - RocolaOsViva.Frena((float)k));
            }

            // (la 65) ¿hay una tarjeta a la vista en ese punto? (al llegar lo de Spotify, para el destello)
            internal bool RocolaOsBusHayCartaEn(int x, int y)
            {
                if (Results == null) return false;
                for (int i = 0, n = CartasTotales(); i < n; i++) if (CartaRect(i).Contains(x, y)) return true;
                return false;
            }
            // las casillas «BUSCANDO EN SPOTIFY» que se ven: cada barra (para el brillo), su tarjeta (para el destello) y cuanto se ven
            internal int RocolaOsBusBarras(RectangleF[] barras, float[] alfas, RectangleF[] cartas, out int nCartas, double ahora)
            {
                nCartas = 0;
                if (!RocolaOsReservando || Results == null || hornoN == 0) return 0;
                RepartoBusca r = AseguraReparto(); AseguraFuentes(r.S);
                int n = 0;
                for (int j = 0; j < hornoN && n + 2 <= barras.Length && nCartas < cartas.Length; j++)
                {
                    int i = hornoIndice0 + j;
                    if (i >= CartasTotales() || !RocolaOsEsEspera(Results[i])) continue;
                    Rectangle c = CartaRect(i);
                    if (c.IsEmpty) continue;
                    int tx, tw, yTipo; Rectangle b1, b2;
                    RocolaOsEsperaSitios(c, r.S, out tx, out tw, out yTipo, out b1, out b2);
                    float a = Entrada(ahora - hornoDesde[j]), dy = RocolaOsBusFilaDy(ahora) + (1f - a) * Px(12, r.S);
                    barras[n] = new RectangleF(b1.X, b1.Y + dy, b1.Width, b1.Height); alfas[n++] = a;
                    barras[n] = new RectangleF(b2.X, b2.Y + dy, b2.Width, b2.Height); alfas[n++] = a;
                    cartas[nCartas++] = c;
                }
                return n;
            }
#endif
        }

#if ROCOLA_GPU
        // (g2082) VIVA_VUELA: la portada de la tarjeta elegida vuela a la pastilla «En cola» (o a la portada de lo que suena). Solo dibujo.
        private void RocolaOsBusVuela()
        {
            if (!RocolaOsViva.Vuela || !searchOpen || searchOverlay == null || !searchOverlay.Nuevo || gpuPanel == null || !gpuEnabled || gpuMode != 3) return;
            int carta; Rectangle r;
            if (!searchOverlay.RocolaOsBusFoco(out carta) || !searchOverlay.PortadaElegida(out r)) return;
            PointF a; float alto;
            if (nowPlaying != null)
            {
                if (pastCola == null || !pastCola.Visible || pastCola.Height < 8) return;
                a = new PointF(pastCola.Left + pastCola.Width / 2f, pastCola.Top + pastCola.Height / 2f); alto = pastCola.Height;
            }
            else
            {   // no sonaba nada: va a la portada de lo que suena
                if (miniCube == null || miniCube.Height < 8) return;
                a = new PointF(miniCube.Left + miniCube.Width / 2f, miniCube.Top + miniCube.Height / 2f); alto = miniCube.Height;
            }
            r.Offset(searchOverlay.Left, searchOverlay.Top);
            gpuPanel.RocolaOsBusDespega(r, a, alto * .55f, searchOverlay.RocolaOsBusAcento);
        }
#endif
        private partial class SearchOverlay
        {
            internal Color RocolaOsBusAcento { get { return Vivo(Accent); } }
        }
    }
}
