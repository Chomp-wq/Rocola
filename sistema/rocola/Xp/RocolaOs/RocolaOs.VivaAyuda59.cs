// (la 59, «Rocola mas viva», viva_ayuda) LA ESTRELLA CON BRAZOS DE VERDAD: brazos y piernas con volumen, guantes blancos y zapatos, y
// senala la opcion elegida (SIN CARA). Y en el globo de la pregunta, la opcion elegida se desliza y el globo entra con un rebote chico.
// Todo es malla plana en la tarjeta (sin texturas nuevas por cuadro, sin pedir memoria). Con la clave en 0 no se llama nada de esto.
#if ROCOLA_GPU
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        // donde esta la mano que senala (unidades de radio, desde el centro): 0 = no senala
        private int rocolaOsSenala;               // -1 izquierda, 1 derecha, 0 ninguna
        private float rocolaOsSenalaX, rocolaOsSenalaY;

        // la pagina del globo tiene opciones que se deslizan (la de XP y las de Spotify)
        private bool RocolaOsAyudaPaginaOpciones() { return asistenteEstado.Visible && !asistenteEstado.Guia && (asistenteEstado.Pagina == 0 || asistenteEstado.Pagina == 40 || asistenteEstado.Pagina == 41 || asistenteEstado.Pagina == 42 || asistenteEstado.Pagina == 43); }

        // a que senala: en la pregunta, a la opcion elegida (por donde va la luz); en la guia, a lo que hay que usar
        private void RocolaOsAyudaSenala(float cx, float cy, float r, AsistenteExpresionGpu e)
        {
            rocolaOsSenala = 0;
            if (r < 4f) return;
            if (GuiaSenala)
            {
                // la misma cuenta que ExpresionGuia (la que levanta la mano): si no, el dedo sale en la otra
                RectangleF o = asistenteEstado.Objetivo;
                float dx = o.X + o.Width * .5f - cx, dy = o.Y + o.Height * .5f - cy, l = (float)Math.Sqrt(dx * dx + dy * dy);
                rocolaOsSenala = l <= 1f || dx / l >= -.25f ? 1 : -1;
                rocolaOsSenalaX = rocolaOsSenala > 0 ? e.ManoDerX : e.ManoIzqX;
                rocolaOsSenalaY = rocolaOsSenala > 0 ? e.ManoDerY : e.ManoIzqY;
            }
            else if (RocolaOsAyudaPaginaOpciones() && asistenteSelVis >= 0f)
            {
                Rectangle panel = AsistentePanelRect(Width, Height);
                RectangleF v = AsistenteVerdeEn(panel.Width, panel.Height, asistenteSelVis);
                if (v.Width <= 0) return;
                float dy = (panel.Top + v.Y + v.Height * .5f - cy) / r;
                rocolaOsSenala = 1;
                rocolaOsSenalaX = 1.52f; rocolaOsSenalaY = Math.Max(-.55f, Math.Min(.72f, dy * .9f));
            }
        }

        // (g2163) en la guia: si la estrella, a la izquierda del globo, caeria encima de lo que explica (el teclado del buscador), se
        // hace mas chica hasta caber en el hueco, con todo y mano estirada. El cambio es suave: la pose la sigue amortiguada.
        private float RocolaOsRadioGuia(float r)
        {
            RectangleF o = asistenteEstado.Objetivo;
            if (!RocolaOsViva.Ayuda || !(o.Width > 0 && o.Height > 0)) return r;
            float izq = asistenteGuiaPanel.Left, cy = asistenteGuiaPanel.Top + asistenteGuiaPanel.Height * .46f;
            if (o.Left + o.Width * .5f >= izq || o.Top > cy + r * 1.6f || o.Bottom < cy - r * 1.6f) return r;
            return Math.Min(r, Math.Max(34f, (izq - 6 - o.Right) / 3.3f));
        }

        private static uint RocolaOsColor(uint rgb, float alfa) { return ((uint)(Math.Max(0f, Math.Min(1f, alfa)) * 255f) << 24) | (rgb & 0xFFFFFFu); }

        // UN MIEMBRO: la curva (p0, control, p2) de t0 a t1 como un tubo: orilla oscura, cuerpo y un filo claro
        private static void RocolaOsTubo(Tarjeta.Vtx[] v, ref int n, float x0, float y0, float xc, float yc, float x2, float y2, float t0, float t1, float u, float alfa, bool punta = true)
        {
            RocolaOsCapaTubo(v, ref n, x0, y0, xc, yc, x2, y2, t0, t1, 10.5f * u, 0f, 0f, RocolaOsColor(0x003B2D78u, alfa), punta);
            RocolaOsCapaTubo(v, ref n, x0, y0, xc, yc, x2, y2, t0, t1, 8f * u, 0f, 0f, RocolaOsColor(0x007E67CFu, alfa));
            RocolaOsCapaTubo(v, ref n, x0, y0, xc, yc, x2, y2, t0, t1, 2.7f * u, -3.4f * u, -4.8f * u, RocolaOsColor(0x00DED4FFu, alfa * .75f), punta);
        }
        private const int RocolaOsTramos = 9;
        private static void RocolaOsCapaTubo(Tarjeta.Vtx[] v, ref int n, float x0, float y0, float xc, float yc, float x2, float y2, float t0, float t1, float medio, float ox, float oy, uint color, bool punta = true)
        {
            if (n + RocolaOsTramos * 18 + 240 > v.Length) return;
            uint fuera = color & 0xFFFFFFu;
            float ax = 0, ay = 0, anx = 0, any = 0;
            for (int i = 0; i <= RocolaOsTramos; i++)
            {
                float t = t0 + (t1 - t0) * i / RocolaOsTramos, q = 1f - t;
                float px = q * q * x0 + 2 * q * t * xc + t * t * x2 + ox, py = q * q * y0 + 2 * q * t * yc + t * t * y2 + oy;
                float dx = 2 * q * (xc - x0) + 2 * t * (x2 - xc), dy = 2 * q * (yc - y0) + 2 * t * (y2 - yc);
                float l = (float)Math.Sqrt(dx * dx + dy * dy);
                float nx = l > .001f ? -dy / l : 0f, ny = l > .001f ? dx / l : 1f;
                if (i > 0)
                {
                    AsistenteCuadro(v, ref n, ax - anx * medio, ay - any * medio, px - nx * medio, py - ny * medio, px + nx * medio, py + ny * medio, ax + anx * medio, ay + any * medio, color, color, color, color);
                    AsistenteCuadro(v, ref n, ax - anx * (medio + 1), ay - any * (medio + 1), px - nx * (medio + 1), py - ny * (medio + 1), px - nx * medio, py - ny * medio, ax - anx * medio, ay - any * medio, fuera, fuera, color, color);
                    AsistenteCuadro(v, ref n, ax + anx * medio, ay + any * medio, px + nx * medio, py + ny * medio, px + nx * (medio + 1), py + ny * (medio + 1), ax + anx * (medio + 1), ay + any * (medio + 1), color, color, fuera, fuera);
                }
                if ((i == 0 && punta) || i == RocolaOsTramos) AsistenteDisco(v, ref n, px, py, medio, color);
                ax = px; ay = py; anx = nx; any = ny;
            }
        }
        // una elipse girada (centro dx, dy en coordenadas de la pieza, que esta en x, y con el angulo de su coseno y seno)
        private static void RocolaOsElipse(Tarjeta.Vtx[] v, ref int n, float x, float y, float cos, float sin, float dx, float dy, float rx, float ry, uint color)
        {
            const int pasos = 16;
            if (n + pasos * 9 > v.Length) return;
            float cx = x + dx * cos - dy * sin, cy = y + dx * sin + dy * cos;
            uint fuera = color & 0xFFFFFFu;
            float ax = 0, ay = 0, bx = 0, by = 0;
            for (int i = 0; i <= pasos; i++)
            {
                float c = RocolaOsCos16[i], s = RocolaOsSin16[i];
                float lx = c * rx, ly = s * ry, fx = c * (rx + 1f), fy = s * (ry + 1f);
                float px = cx + lx * cos - ly * sin, py = cy + lx * sin + ly * cos, qx = cx + fx * cos - fy * sin, qy = cy + fx * sin + fy * cos;
                if (i > 0)
                {
                    V3(v, n++, cx, cy, color); V3(v, n++, ax, ay, color); V3(v, n++, px, py, color);
                    AsistenteCuadro(v, ref n, ax, ay, px, py, qx, qy, bx, by, color, color, fuera, fuera);
                }
                ax = px; ay = py; bx = qx; by = qy;
            }
        }
        private static readonly float[] RocolaOsCos16 = RocolaOsTabla(false), RocolaOsSin16 = RocolaOsTabla(true);
        private static float[] RocolaOsTabla(bool seno)
        {
            float[] t = new float[17];
            for (int i = 0; i < t.Length; i++) t[i] = (float)(seno ? Math.Sin(i * Math.PI / 8) : Math.Cos(i * Math.PI / 8));
            return t;
        }
        // EL GUANTE: puno, mano blanca, pulgar y, si senala, el dedo estirado
        private static void RocolaOsGuante(Tarjeta.Vtx[] v, ref int n, float x, float y, float ang, float u, float alfa, bool senala, float lado)
        {
            float c = (float)Math.Cos(ang), s = (float)Math.Sin(ang);
            uint gris = RocolaOsColor(0x008D95B8u, alfa), blanco = RocolaOsColor(0x00FFFFFFu, alfa);
            RocolaOsElipse(v, ref n, x, y, c, s, 4 * u, 0, 22 * u, 20 * u, gris);
            if (senala)
            {
                RocolaOsElipse(v, ref n, x, y, c, s, 27 * u, -3 * u * lado, 21 * u, 8.5f * u, gris);
                RocolaOsElipse(v, ref n, x, y, c, s, 26 * u, -4 * u * lado, 19 * u, 6.5f * u, blanco);
            }
            RocolaOsElipse(v, ref n, x, y, c, s, 3 * u, -1 * u, 19.5f * u, 17.5f * u, blanco);
            RocolaOsElipse(v, ref n, x, y, c, s, 6 * u, 13 * u * lado, 9 * u, 6.5f * u, RocolaOsColor(0x00F1F3FFu, alfa));
            RocolaOsElipse(v, ref n, x, y, c, s, -13 * u, 0, 6 * u, 16 * u, RocolaOsColor(0x00CFD7F2u, alfa));
        }
        private static void RocolaOsZapato(Tarjeta.Vtx[] v, ref int n, float x, float y, float u, float alfa, float lado)
        {
            RocolaOsElipse(v, ref n, x, y, 1, 0, 13 * u * lado, 4 * u, 31 * u, 17 * u, RocolaOsColor(0x003B2D78u, alfa));
            RocolaOsElipse(v, ref n, x, y, 1, 0, 12 * u * lado, 1 * u, 28 * u, 14 * u, RocolaOsColor(0x00F3C14Bu, alfa));
            RocolaOsElipse(v, ref n, x, y, 1, 0, 7 * u * lado, -4 * u, 13 * u, 4.5f * u, RocolaOsColor(0x00FFF6D2u, alfa * .75f));
        }

        // el brazo de un lado: hombro, codo y mano (unidades de radio). Devuelve la curva (control) que pasa por el codo.
        private void RocolaOsBrazo(float cx, float cy, float r, AsistenteExpresionGpu e, int lado, out float sx, out float sy, out float qx, out float qy, out float mx, out float my, out bool senala)
        {
            senala = rocolaOsSenala == lado;
            float hx = lado < 0 ? e.ManoIzqX : e.ManoDerX, hy = lado < 0 ? e.ManoIzqY : e.ManoDerY;
            float codoY = lado < 0 ? .18f + .20f * e.ManoIzqY : .12f + .20f * e.ManoDerY;
            float codoX = .98f * lado;
            if (senala) { hx = rocolaOsSenalaX; hy = rocolaOsSenalaY; codoY = .10f + .30f * hy; codoX = (Math.Abs(hx) * .62f + .1f) * lado; }
            sx = cx + r * .46f * lado; sy = cy + r * .03f;
            mx = cx + r * hx; my = cy + r * hy;
            float orilla = r / 132f * (senala ? 56f : 38f); if (mx < orilla) mx = orilla;   // (a 1024x768 el guante no se sale de la pantalla)
            float ex = cx + r * codoX, ey = cy + r * codoY;
            qx = 2 * ex - (sx + mx) / 2; qy = 2 * ey - (sy + my) / 2;
        }

        // DETRAS de la estrella: la mitad de los brazos, las piernas y los zapatos (en vez de AsistenteMiembrosExpresivos, g2083)
        private int RocolaOsAyudaDetras(Tarjeta.Vtx[] v, float cx, float cy, float radio, float cantidad, float alfa, AsistenteExpresionGpu e, float giro)
        {
            cantidad = SafeMoonLevel(cantidad); alfa = SafeMoonLevel(alfa);
            if (v == null || cantidad <= 0 || alfa <= 0 || !(radio > 0)) return 0;
            float r = radio * cantidad, u = r / 132f; int n = 0;
            RocolaOsAyudaSenala(cx, cy, r, e);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float px = lado < 0 ? e.PieIzqX : e.PieDerX, py = lado < 0 ? e.PieIzqY : e.PieDerY;
                float hx = cx + r * .26f * lado, hy = cy + r * .40f, fx = cx + r * px, fy = cy + r * py;
                // (la cadera, bien metida en el cuerpo: al mecerse, la punta de la pierna no queda suelta)
                float kx = cx + r * .43f * lado, ky = cy + r * 1.02f;
                RocolaOsTubo(v, ref n, hx, hy, 2 * kx - (hx + fx) / 2, 2 * ky - (hy + fy) / 2, fx, fy, 0f, 1f, u, alfa);
                RocolaOsZapato(v, ref n, fx, fy, u, alfa, lado);
                float sx, sy, qx, qy, mx, my; bool s;
                RocolaOsBrazo(cx, cy, r, e, lado, out sx, out sy, out qx, out qy, out mx, out my, out s);
                RocolaOsTubo(v, ref n, sx, sy, qx, qy, mx, my, 0f, .55f, u, alfa);
            }
            AsistenteRotaMalla(v, n, cx, cy, giro); return n;
        }
        // DELANTE: el antebrazo y el guante (en vez de AsistenteBrazosExpresivos, g2084)
        private int RocolaOsAyudaDelante(Tarjeta.Vtx[] v, float cx, float cy, float radio, float cantidad, float alfa, AsistenteExpresionGpu e, float giro)
        {
            cantidad = SafeMoonLevel(cantidad); alfa = SafeMoonLevel(alfa);
            if (v == null || cantidad <= 0 || alfa <= 0 || !(radio > 0)) return 0;
            float r = radio * cantidad, u = r / 132f; int n = 0;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float sx, sy, qx, qy, mx, my; bool s;
                RocolaOsBrazo(cx, cy, r, e, lado, out sx, out sy, out qx, out qy, out mx, out my, out s);
                RocolaOsTubo(v, ref n, sx, sy, qx, qy, mx, my, .5f, .97f, u, alfa, false);
                float ang = (float)Math.Atan2(my - qy, mx - qx);
                RocolaOsGuante(v, ref n, mx, my, ang, u * (s ? 1.04f : 1f), alfa, s, lado < 0 ? -1f : 1f);
            }
            AsistenteRotaMalla(v, n, cx, cy, giro); return n;
        }

        // ---------------- EL GLOBO ----------------
        // (g2086) el globo entra con un rebote chico, creciendo desde su centro (en vez de subir 16 puntos)
        private void RocolaOsAyudaRebote(ref Rectangle panel, ref float sube)
        {
            if (!RocolaOsViva.Ayuda || !asistenteEstado.Animada || !asistenteEstado.Visible || asistenteEstado.Guia) return;
            double ahora = (cuadroMs >= 0 ? cuadroMs : AhoraMs()) / 1000;
            float k = (float)((ahora - asistenteInicio - .1) / .75);
            float esc = .9f + .1f * RocolaOsViva.Rebota(k);
            sube = 0f;
            int w = (int)Math.Round(panel.Width * esc), h = (int)Math.Round(panel.Height * esc);
            panel = new Rectangle(panel.X + (panel.Width - w) / 2, panel.Y + (panel.Height - h) / 2, w, h);
        }

        private readonly Tarjeta.Vtx[] rocolaOsOpcionMalla = new Tarjeta.Vtx[900];
        private readonly IntPtr[] rocolaOsCtrlTex = new IntPtr[3];
        private readonly int[] rocolaOsCtrlW = new int[3], rocolaOsCtrlH = new int[3], rocolaOsCtrlVer = new int[3];
        private readonly float[] rocolaOsCtrlU = new float[3], rocolaOsCtrlV = new float[3];

        // (g2087) LA OPCION ELEGIDA, encima del globo: una luz que se suma (las letras siguen blancas), su borde, un reflejo de vez en
        // cuando y, con ella, las dos flechas y el boton VERDE (una imagen chica de tres formas: la de arriba, las de en medio y la de abajo)
        private void RocolaOsAyudaOpcion(Rectangle panel, float sube, float alfa)
        {
            if (!RocolaOsViva.Ayuda || !RocolaOsAyudaPaginaOpciones() || !(alfa > .02f) || asistenteSelVis < 0f || panel.Width < 64) return;
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return;
            int opciones = Form1.RocolaOsAsistenteOpciones;
            int sel = Math.Max(0, Math.Min(opciones - 1, asistenteEstado.Seleccion));
            // en el globo (su imagen), y de ahi a la pantalla (con el rebote)
            int bw = asistenteW > 0 ? asistenteW : panel.Width, bh = asistenteH > 0 ? asistenteH : panel.Height;
            int i0 = (int)Math.Floor(asistenteSelVis), i1 = Math.Min(opciones - 1, i0 + 1);
            float k = asistenteSelVis - i0;
            Rectangle a = Form1.AsistenteOpcionRect(bw, bh, i0), b = Form1.AsistenteOpcionRect(bw, bh, i1);
            float ex = panel.Width / (float)bw, ey = panel.Height / (float)bh;
            RectangleF o = new RectangleF(panel.Left + RocolaOsViva.Mez(a.X, b.X, k) * ex, panel.Top + sube + RocolaOsViva.Mez(a.Y, b.Y, k) * ey,
                RocolaOsViva.Mez(a.Width, b.Width, k) * ex, RocolaOsViva.Mez(a.Height, b.Height, k) * ey);
            float radio = Math.Min(14, a.Height / 3) * ex;
            int n = RocolaOsRedondo(rocolaOsOpcionMalla, o, radio, alfa, false);
            if (n > 0) stars.DrawMeshAdd(rocolaOsOpcionMalla, n / 3);
            n = RocolaOsRedondo(rocolaOsOpcionMalla, o, radio, alfa, true);
            if (n > 0) stars.DrawMesh(rocolaOsOpcionMalla, n / 3);
            double t = (cuadroMs >= 0 ? cuadroMs : AhoraMs()) / 1000;
            float z = (float)((t % 4.0) / .7);
            if (z < 1f)
            {
                float cx = o.X - 60 + z * (o.Width + 120), x0 = Math.Max(o.X + radio, cx - 40), x1 = Math.Min(o.Right - radio, cx + 40);
                if (x1 - x0 > 2)
                {
                    uint luz = RocolaOsColor(0x00FFFFFFu, .13f * alfa * (1f - Math.Abs(z - .5f))), nada = luz & 0xFFFFFFu;
                    int m = 0;
                    float xm = (x0 + x1) / 2;
                    AsistenteCuadro(rocolaOsOpcionMalla, ref m, x0, o.Y + 2, xm, o.Y + 2, xm, o.Bottom - 2, x0, o.Bottom - 2, nada, luz, luz, nada);
                    AsistenteCuadro(rocolaOsOpcionMalla, ref m, xm, o.Y + 2, x1, o.Y + 2, x1, o.Bottom - 2, xm, o.Bottom - 2, luz, nada, nada, luz);
                    stars.DrawMeshAdd(rocolaOsOpcionMalla, m / 3);
                }
            }
            int forma = sel == 0 ? 0 : sel == opciones - 1 ? 2 : 1, ver;
            Rectangle donde;
            SKBitmap img = f.RocolaOsAyudaControles(bw, bh, forma, out donde, out ver);
            if (img == null) return;
            if (rocolaOsCtrlTex[forma] == IntPtr.Zero || rocolaOsCtrlVer[forma] != ver)
            {
                rocolaOsCtrlTex[forma] = Upload(rocolaOsCtrlTex[forma], ref rocolaOsCtrlW[forma], ref rocolaOsCtrlH[forma], img, out rocolaOsCtrlU[forma], out rocolaOsCtrlV[forma]);
                rocolaOsCtrlVer[forma] = ver;
            }
            if (rocolaOsCtrlTex[forma] == IntPtr.Zero) return;
            // 'donde' es respecto a la opcion 0: se corre lo que lleva bajado
            float x = panel.Left + donde.X * ex, y = o.Y + (donde.Y - Form1.AsistenteOpcionRect(bw, bh, 0).Y) * ey;
            SetTexQuadA(rocolaOsBusQuad, x, y, x + donde.Width * ex, y + donde.Height * ey, rocolaOsCtrlU[forma], rocolaOsCtrlV[forma], RocolaOsColor(0x00FFFFFFu, alfa));
            stars.DrawQuad(rocolaOsCtrlTex[forma], rocolaOsBusQuad);
        }
        // un rectangulo redondo: relleno (lo que se SUMA para que la opcion se vea elegida) o borde verde
        private static int RocolaOsRedondo(Tarjeta.Vtx[] v, RectangleF r, float radio, float alfa, bool borde)
        {
            const int porEsquina = 6;
            radio = Math.Max(1f, Math.Min(radio, Math.Min(r.Width, r.Height) / 2f));
            float mx = r.X + r.Width / 2f, my = r.Y + r.Height / 2f;
            int n = 0;
            float px = 0, py = 0, qx = 0, qy = 0;
            for (int i = 0; i <= 4 * (porEsquina + 1); i++)
            {
                int j = i % (4 * (porEsquina + 1)), esq = j / (porEsquina + 1), paso = j % (porEsquina + 1);
                double ang = (esq + paso / (double)porEsquina) * Math.PI / 2;
                float c = (float)Math.Cos(ang), s = (float)Math.Sin(ang);
                float ex = esq == 0 || esq == 3 ? r.Right - radio : r.X + radio, ey = esq < 2 ? r.Bottom - radio : r.Y + radio;
                float x = ex + c * radio, y = ey + s * radio, xd = ex + c * (radio - 2.2f), yd = ey + s * (radio - 2.2f);
                if (i > 0)
                {
                    if (borde)
                    {
                        uint col = RocolaOsColor(0x0096EBBCu, alfa);
                        AsistenteCuadro(v, ref n, px, py, x, y, xd, yd, qx, qy, col, col, col, col);
                    }
                    else
                    {
                        V3(v, n++, mx, my, RocolaOsSuma(mx, r, alfa)); V3(v, n++, px, py, RocolaOsSuma(px, r, alfa)); V3(v, n++, x, y, RocolaOsSuma(x, r, alfa));
                    }
                }
                px = x; py = y; qx = xd; qy = yd;
            }
            return n;
        }
        // del color de una opcion sin elegir al de la elegida (#1f4a78 a la izquierda, #2a6397 a la derecha)
        private static uint RocolaOsSuma(float x, RectangleF r, float alfa)
        {
            float k = RocolaOsViva.Lim((x - r.X) / Math.Max(1f, r.Width));
            int rr = (int)RocolaOsViva.Mez(7, 18, k), g = (int)RocolaOsViva.Mez(37, 62, k), b = (int)RocolaOsViva.Mez(58, 89, k);
            return RocolaOsColor((uint)((rr << 16) | (g << 8) | b), alfa);
        }
        // (g2089) al soltar la tarjeta
        private void RocolaOsAyudaSuelta()
        {
            for (int i = 0; i < 3; i++)
            {
                if (rocolaOsCtrlTex[i] != IntPtr.Zero) { Tarjeta.Suelta(rocolaOsCtrlTex[i]); rocolaOsCtrlTex[i] = IntPtr.Zero; }
                rocolaOsCtrlW[i] = rocolaOsCtrlH[i] = 0; rocolaOsCtrlVer[i] = -1;
            }
        }
    }

    public partial class Form1
    {
        private static readonly SKBitmap[] rocolaOsCtrlImg = new SKBitmap[3];
        private static int rocolaOsCtrlImgW, rocolaOsCtrlImgH, rocolaOsCtrlImgOpciones, rocolaOsCtrlImgVer;
        // las flechas y el VERDE de la opcion elegida, con el mismo dibujo del globo: forma 0 = la primera, 1 = en medio, 2 = la ultima.
        // 'donde' es su sitio dentro del globo para la opcion 0. Se dibujan una vez por medida.
        internal SKBitmap RocolaOsAyudaControles(int w, int h, int forma, out Rectangle donde, out int ver)
        {
            Rectangle r = AsistenteOpcionRect(w, h, 0), ka, kb, kv;
            AsistenteControlesOpcion(r, out ka, out kb, out kv);
            donde = Rectangle.FromLTRB(ka.Left - 3, r.Top, kv.Right + 3, r.Bottom);
            int opciones = RocolaOsAsistenteOpciones;
            if (w != rocolaOsCtrlImgW || h != rocolaOsCtrlImgH || opciones != rocolaOsCtrlImgOpciones)
            {
                rocolaOsCtrlImgW = w; rocolaOsCtrlImgH = h; rocolaOsCtrlImgOpciones = opciones; rocolaOsCtrlImgVer++;
                for (int i = 0; i < 3; i++) if (rocolaOsCtrlImg[i] != null) { rocolaOsCtrlImg[i].Dispose(); rocolaOsCtrlImg[i] = null; }
            }
            ver = rocolaOsCtrlImgVer;
            if (rocolaOsCtrlImg[forma] == null && donde.Width > 4 && donde.Height > 4)
            {
                SKBitmap b = Mapas.Nuevo(donde.Width, donde.Height);
                using (SKCanvas g = new SKCanvas(b))
                {
                    g.Clear(Color.Transparent.Sk());
                    Color rojo = Color.FromArgb(228, 72, 72), verde = Color.FromArgb(70, 200, 105), apagado = Color.FromArgb(104, 112, 134);
                    int dx = -donde.X, dy = -donde.Y;
                    TeclaFlecha(g, true, AjusteLetra.Suave, false, false, ka.X + dx, ka.Y + dy + ka.Height / 2, ka.Width, forma == 0 ? apagado : rojo, 0);
                    TeclaFlecha(g, true, AjusteLetra.Suave, false, false, kb.X + dx, kb.Y + dy + kb.Height / 2, kb.Width, forma == 2 ? apagado : rojo, 1);
                    CtrlDot(g, true, AjusteLetra.Suave, false, false, kv.X + dx, kv.Y + dy + kv.Height / 2, kv.Width, verde);
                }
                rocolaOsCtrlImg[forma] = b;
            }
            return rocolaOsCtrlImg[forma];
        }
    }
}
#endif
