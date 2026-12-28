// LAS FECHAS NUEVAS, VESTIR LA FRANJA DE ABAJO: la barra, «En cola» y «Creditos», lo de arriba de BUSCAR, AYUDA y las letras, el campo y los atajos del
// buscador, el tablero de «ahora suena» con sus tarjetas, y la barra de la cancion (la onda con sus colores y lo que la avanza). La franja va ANTES de su
// imagen: sus letras quedan encima; lo de «ahora suena» va despues y por eso lleva tope (entre una tarjeta y la otra).
#if ROCOLA_GPU
using System;
using System.Drawing;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        // la ventana del buscador mientras se abre o se cierra (RocolaOsVidrio59Cuadro la apunta en cada cuadro)
        private bool f6Win; private float f6WinS = 1f, f6WinSy = 1f, f6WinDy, f6WinA = 1f;
        private readonly Rectangle[] f6Bus = new Rectangle[1 + RocolaOsF6MaxAtajos]; private int f6BusN; private float f6BusS = 1f;
        internal const int RocolaOsF6MaxAtajos = 12;
        private void RocolaOsF6Ventana(GpuWin gw) { f6Win = gw.Has; f6WinS = gw.Scale; f6WinSy = gw.ScaleY; f6WinDy = gw.Dy; f6WinA = Math.Max(0f, Math.Min(1f, gw.Alpha)); }

        // el buscador, al abrirse y cerrarse, pasa por DETRAS de la franja: lo que lo viste, tambien (no encima de lo que esta sonando)
        private float f6BusBaja; private bool f6VeloCaido;
        private float RocolaOsF6CorteVentana { get { return f6Win && uiBotH > 0 && idleBlend < .5f ? Height - uiBotH : float.MaxValue; } }

        // g2832 (D3D9Star.cs, antes de la imagen de la franja)
        private void RocolaOsF6Franja()
        {
            // el color de la cancion: DETRAS de las letras de la franja (en la 59 quedaba encima y las tenia). Con su red, como la tenia en su pintor: si lanza, se queda sin el
            if (!f6VeloCaido) try { RocolaOsCnVeloFranja(); } catch (Exception ex) { f6VeloCaido = true; RocolaOs.Falla("cn luz", "el color de la franja", ex); }
            if (!RocolaOsF6Ropa.Hay || stars == null) return;
            try
            {
                float k = RocolaOsF6Vista.K, al = 1f - idleBlend; Form1 fo = RocolaOs.LaRocola;
                RocolaOsF6Vista.Abre(); int habia = sceneMode == 1 ? RocolaOsF6.EnPantalla(RocolaOsF6.normal) : RocolaOsF6.modo;
                Rectangle a = Rectangle.Empty, b = Rectangle.Empty, c = Rectangle.Empty;
                if (al > .01f && uiBotTex != IntPtr.Zero && uiBotW > 0 && uiBotH > 0 && sceneMode >= 1 && sceneMode <= 3)
                {
                    float y = Height - uiBotH; RocolaOsF6.pegado = f6BusBaja;
                    // en el buscador el renglon de los botones queda pegado a la barra: ahi la orilla casi no se sale (baja en un cuarto de segundo)
                    RocolaOsF6Viste ori = RocolaOsF6.Fecha.arriba; f6BusBaja = Math.Max(0f, Math.Min(1f, f6BusBaja + (sceneMode == 2 ? 4f : -4f) * (float)RocolaOsCielo.Escena.Dt));
                    double sale = ori == null || f6BusBaja <= 0f ? 1e9 : RocolaOsF6.Mez(RocolaOsF6.Fecha.suOrilla ? 16 : Math.Max(6.5, ori.alto * ori.en[RocolaOsF6.barra] * .36), 6.5, f6BusBaja);
                    RocolaOsF6Ropa.Pon(RocolaOsF6.barra, -20f, y, Width + 40f * k, uiBotH + 20f, 0f, al, RocolaOsF6Ropa.Todo, sale);
                    if (fo != null && fo.RocolaOsF6Franja(out a, out b))
                    {
                        if (a.Height > 0) RocolaOsF6Ropa.Pon(RocolaOsF6.pastilla, a.X, a.Y, a.Width, a.Height, a.Height * .5f, al);
                        if (b.Height > 0) RocolaOsF6Ropa.Pon(RocolaOsF6.pastilla, b.X, b.Y, b.Width, b.Height, b.Height * .5f, al);
                    }
                }
                const int encima = RocolaOsF6Ropa.Arriba | RocolaOsF6Ropa.Esquinas | RocolaOsF6Ropa.Suyo;
                float ui = SceneAlpha() * PaletteAlpha() * ControlsOpacity * AtrUiAlfa;
                if (sceneMode == 1 && ui > .01f && fo != null && fo.RocolaOsF6Navega(out a, out b, out c))
                {
                    if (a.Height > 0) { fo.RocolaOsF6Hueco(false, a, k); RocolaOsF6Ropa.Pon(RocolaOsF6.boton, a.X, a.Y, a.Width, a.Height, 14f * k, ui, encima); }
                    if (b.Height > 0) { fo.RocolaOsF6Hueco(true, b, k); RocolaOsF6Ropa.Pon(RocolaOsF6.boton, b.X, b.Y, b.Width, b.Height, 14f * k, ui, encima); }
                    RocolaOsF6.huecoX = RocolaOsF6.huecoW = 0;
                    if (c.Height > 0) RocolaOsF6Ropa.Pon(RocolaOsF6.letras, c.X, c.Y, c.Width, c.Height, 12f * k, ui, encima);
                }
                if (!f6Win) RocolaOsF6Busca(ui, RocolaOsF6Ropa.Arriba);
                if (habia != RocolaOsF6.modo) RocolaOsF6.EnPantalla(habia);
                RocolaOsF6Vista.Cierra(this);
                if (f6Win) { RocolaOsF6Vista.Abre(); RocolaOsF6Busca(ui, RocolaOsF6Ropa.Arriba); RocolaOsF6Vista.Cierra(this, 1f, RocolaOsF6CorteVentana); }
                if (al > .01f && sceneMode >= 1 && sceneMode <= 3 && fo != null && RocolaOsF6VisteFranja && fo.RocolaOsF6Franja(out a, out b)) RocolaOsF6Fondos(a, b, al);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("vestir la franja", ex); }
        }
        private static bool RocolaOsF6VisteFranja { get { RocolaOsF6Viste a = RocolaOsF6.Fecha.arriba, e = RocolaOsF6.Fecha.esquina; return RocolaOsF6.Fecha.suOrilla || a != null && a.en[RocolaOsF6.barra] != 0 || e != null && e.en[RocolaOsF6.barra] != 0; } }
        private static bool RocolaOsF6BarraVestida { get { return RocolaOsF6Ropa.Hay && (RocolaOsF6.Fecha.suOrilla || RocolaOsF6.Fecha.arriba != null && RocolaOsF6.Fecha.arriba.en[RocolaOsF6.barra] != 0); } }
        // «En cola» y «Creditos» son vidrio: con la nieve y la escarcha de la barra detras no se leian igual. Debajo de cada una, su fondo oscuro
        private void RocolaOsF6Fondos(Rectangle a, Rectangle b, float al)
        {
            cnN = 0; uint c = RocolaOsCnLz.Argb(.80f * al, .10f, .13f, .27f);
            RocolaOsF6Fondo(a, c); RocolaOsF6Fondo(b, c); CnManda(false);
        }
        private void RocolaOsF6Fondo(Rectangle q, uint c)
        {
            if (q.Width < 20 || q.Height < 10) return;
            int n = RocolaOsVidrio.Contorno(q.X + 1f, q.Y + 1f, q.Width - 2f, q.Height - 2f, (q.Height - 2f) * .5f, cnX, cnY); if (n < 4) return;
            float cx = q.X + q.Width * .5f, cy = q.Y + q.Height * .5f;
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; CnTri(cx, cy, c, cnX[i], cnY[i], c, cnX[j], cnY[j], c); }
        }

        // el campo donde se escribe y los atajos, por donde va la ventana
        private void RocolaOsF6Busca(float ui, int partes)
        {
            Form1 fo = RocolaOs.LaRocola; float s;
            int n = fo == null ? 0 : fo.RocolaOsF6Buscador(f6Bus, out s); if (n > 0) f6BusS = fo.RocolaOsF6BusEscala;
            if (n > 0) f6BusN = n; else if (!f6Win) f6BusN = 0;            // cerrandose: los de antes
            if (f6BusN == 0) return;
            float al = f6Win ? f6WinA * f6WinA * SceneAlpha() * ControlsOpacity : ui; if (al <= .01f) return;
            float k = RocolaOsF6Vista.K, cx = Width * .5f, cy = Height * .5f, ex = f6Win ? f6WinS : 1f, ey = f6Win ? f6WinSy : 1f, dy = f6Win ? f6WinDy : 0f;
            double hueco = f6BusN > 1 ? (f6Bus[1].Top - f6Bus[0].Bottom) / k + 2 : 1e9;
            for (int i = 0; i < f6BusN; i++)
            {
                Rectangle q = f6Bus[i]; float x = cx + (q.X - cx) * ex, y = cy + (q.Y - cy) * ey + dy, w = q.Width * ex, h = q.Height * ey;
                if (i == 0) RocolaOsF6Ropa.Pon(RocolaOsF6.buscar, x, y, w, h, Math.Min(18f * f6BusS, h * .5f), al, partes, 1e9, hueco);
                else if ((partes & RocolaOsF6Ropa.Arriba) != 0) RocolaOsF6Ropa.Pon(RocolaOsF6.pastilla, x, y, w, h, h * .5f, al, RocolaOsF6Ropa.Arriba | RocolaOsF6Ropa.Suyo, Math.Max(3, hueco - 3));
            }
        }

        // g2833 (D3D9Star.cs, despues de la imagen de «ahora suena»): su orilla, las tarjetas de lo que sigue y la pastilla del genero
        private void RocolaOsF6Reposo()
        {
            if (!RocolaOsF6Ropa.Hay || idleBlend <= .01f || idleTex == IntPtr.Zero || idleH <= 0 || stars == null) return;
            try
            {
                float k = RocolaOsF6Vista.K, y = StatusTopY;
                RocolaOsF6Vista.Abre(); int habia = RocolaOsF6.EnPantalla(RocolaOsF6.extendido);
                if (RocolaOsF6.Fecha.suOrilla) RocolaOsF6.parte = RocolaOsF6.SoloTiras;      // (sus burbujas y estrellitas ya van detras de las letras: RocolaOsF6Detras)
                RocolaOsF6Ropa.Pon(RocolaOsF6.barra, -20f, y, Width + 40f * k, idleH + 20f, 0f, idleBlend, RocolaOsF6Ropa.Arriba | RocolaOsF6Ropa.Abajo | RocolaOsF6Ropa.Suyo, 1e9, 1e9, 1f);
                RocolaOsF6.parte = 0;
                int n = RocolaOsVista59.Reposo ? RocolaOsRep59.Cuantas : 0; float cy, alto, hueco, cx, ancho;
                if (n > 0 && n <= 3)
                {
                    RocolaOsRep59.Fila(Width, idleH, n, out cy, out alto, out hueco); cx = (int)(Width * .52f);
                    for (int i = 0; i < n; i++) RocolaOsF6Ropa.Pon(RocolaOsF6.tarjeta, cx, y + cy + i * (alto + hueco), Width - 24 - cx, alto, 9f * k, idleBlend, RocolaOsF6Ropa.Todo, i == 0 ? 12 : hueco / k + 2, hueco / k);
                }
                else if (n > 3)
                    for (int i = 0; i < n && i < 12; i++)
                    {
                        RocolaOsRep59.Celda(Width, idleH, n, i, out cx, out cy, out ancho, out alto);
                        RocolaOsF6Ropa.Pon(RocolaOsF6.tarjeta, cx, y + cy, ancho, alto, 8f * k, idleBlend, RocolaOsF6Ropa.Arriba | RocolaOsF6Ropa.Suyo, 8);
                    }
                if (reposoCuadro.Has && reposoCuadro.Genero.Width > 20f)
                {
                    RectangleF g = reposoCuadro.Genero;
                    RocolaOsF6Ropa.Pon(RocolaOsF6.pastilla, g.X, y + g.Y, g.Width, g.Height, g.Height * .5f, idleBlend, RocolaOsF6Ropa.Arriba | RocolaOsF6Ropa.Suyo, 6);
                }
                RocolaOsF6.EnPantalla(habia); RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("vestir ahora suena", ex); }
        }
        // las esquinas del tablero, detras de sus letras, y lo que flota dentro de su vidrio (las burbujas de Año Nuevo, las estrellitas de Reyes y la Guadalupana)
        internal void RocolaOsF6Detras()
        {
            if (idleBlend <= .01f || idleTex == IntPtr.Zero || !RocolaOsF6.Fecha.suOrilla && (RocolaOsF6.Fecha.esquina == null || RocolaOsF6.Fecha.esquina.en[RocolaOsF6.barra] == 0)) return;
            try
            {
                RocolaOsF6Vista.Abre(); int habia = RocolaOsF6.EnPantalla(RocolaOsF6.extendido); RocolaOsF6.parte = RocolaOsF6.SinTiras;
                RocolaOsF6Ropa.Pon(RocolaOsF6.barra, -20f, StatusTopY, Width + 40f * RocolaOsF6Vista.K, idleH + 20f, 0f, idleBlend, RocolaOsF6.Fecha.suOrilla ? RocolaOsF6Ropa.Esquinas | RocolaOsF6Ropa.Suyo : RocolaOsF6Ropa.Esquinas);
                RocolaOsF6.parte = 0;
                RocolaOsF6.EnPantalla(habia); RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("vestir ahora suena, detras", ex); }
        }

        // ---------------------------------------------------------------- LA BARRA DE LA CANCION (RocolaOsVvOnda): los colores de lo ya tocado y lo que la avanza
        private static uint[] RocolaOsF6Onda() { uint[] o = RocolaOsF6Ropa.Hay ? RocolaOsF6.Fecha.onda : null; return o != null && o.Length > 0 ? o : null; }
        private static bool RocolaOsF6HayCabeza { get { return RocolaOsF6Ropa.Hay && RocolaOsF6.Fecha.cabeza != null; } }
        private void RocolaOsF6PonCabeza(float px, float y, float x, float ancho)
        {
            try
            {
                RocolaOsF6Cabeza z = RocolaOsF6.Fecha.cabeza; double k = RocolaOsF6Vista.K, p = px / k, b = y / k, H = RocolaOsF6.Or(z.alto, 30) * (1 + .15 * Math.Max(0f, Math.Min(1f, idleBlend))), e = 1;
                // en la franja el artista y el genero van 20 puntos arriba de la barra: mientras pasa por debajo de ellos va mas chico, sin tocarlos
                float hasta, bajo; Form1 fo = RocolaOs.LaRocola;
                if (idleBlend < .5f && fo != null && fo.RocolaOsF6Artista(out hasta, out bajo) && bajo < y)
                {
                    double cabe = Math.Max(.5, Math.Min(1, (y - bajo) / k / (H * .5 - z.dy))), pasa = Math.Max(0, Math.Min(1, (p - hasta / k - H * .5) / 40));
                    e = cabe + (1 - cabe) * pasa;
                }
                H *= e; double m = H * .75 - 12; if (m > 0 && ancho / k > 4 * m) p = Math.Max(x / k + m, Math.Min((x + ancho) / k - m, p));   // ni encima de los minutos, al empezar y al acabar
                RocolaOsF6Vista.Abre();
                RocolaOsF6.Luz(p, b, H * .7, z.luz, .35 + .2 * RocolaOsF6.golpe);
                RocolaOsF6.Sp(z.img, p, b + z.dy * e, new RocolaOsF6O { h = H, giro = z.rueda ? p / (H * .5) : .10 * Math.Sin(RocolaOsF6.t * 2.2) + z.giro });
                RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("lo que avanza la cancion", ex); }
        }
    }

    public partial class Form1
    {
        internal float RocolaOsF6BusEscala = 1f;
        // el campo del buscador (0) y sus atajos (1...), en la pantalla; 0 si no esta abierto (o es el de antes)
        internal int RocolaOsF6Buscador(Rectangle[] a, out float s)
        {
            s = 1f;
            if (!searchOpen || searchOverlay == null || !searchOverlay.Nuevo) return 0;
            int n = searchOverlay.RocolaOsF6Cajas(a, out s); RocolaOsF6BusEscala = s; return n;
        }
        internal float RocolaOsF6AtajosAbajo() { return !searchOpen || searchOverlay == null || !searchOverlay.Nuevo ? -1e6f : searchOverlay.RocolaOsF6AtajosAbajo(); }
        internal bool RocolaOsF6HaySug { get { return searchOverlay != null && searchOverlay.RocolaOsF6HaySug; } }   // «LO MAS PEDIDO DE LA SEMANA» o «SUGERENCIAS», pegado debajo de las teclas
        internal bool RocolaOsF6Rotulo(out PointF p)   // donde empieza el renglon «Resultados de ...», en la pantalla; false si no sale
        {
            p = default;
            return searchOpen && searchOverlay != null && searchOverlay.Nuevo && searchOverlay.RocolaOsF6Rotulo(out p);
        }
        private partial class SearchOverlay
        {
            internal bool RocolaOsF6Rotulo(out PointF p)
            {
                p = default;
                if (!RocolaOsSugLineaVisible()) return false;
                RepartoBusca r = AseguraReparto(); p = new PointF(Left + r.Resultados.X + 4f, Top + r.Resultados.Y - 16f * r.S); return true;
            }
            internal bool RocolaOsF6HaySug { get { SugModelo m = sugM; return m != null && !m.Oculto && m.Filas.Length > 0; } }
            internal float RocolaOsF6AtajosAbajo() { return atajoRects.Count == 0 ? -1e6f : Top + atajoRects[0].Bottom; }
            internal int RocolaOsF6Cajas(Rectangle[] a, out float s)
            {
                RepartoBusca r = AseguraReparto(); s = r.S; int n = 0;
                a[n] = r.Caja; a[n++].Offset(Left, Top);
                for (int i = 0; i < atajoRects.Count && n < a.Length; i++) { a[n] = atajoRects[i]; a[n++].Offset(Left, Top); }
                return n;
            }
        }
    }
}
#endif
