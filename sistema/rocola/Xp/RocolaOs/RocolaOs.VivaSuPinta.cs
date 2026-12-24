// (la 59, «Rocola mas viva», AHORA SUENA) el dibujo de viva_onda, viva_ritmo, viva_relevo, viva_festejo y viva_moneda. Todo son cuadros y
// halos movidos por el reloj, sin pedir memoria por cuadro; lo unico que se hornea es la moneda, una vez por tamano.
#if ROCOLA_GPU
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private readonly Tarjeta.Vtx[] vvOnda = new Tarjeta.Vtx[(RocolaOsVs.N + 1) * 6], vvQ = new Tarjeta.Vtx[6];
        private IntPtr vvMonedaTex; private int vvMonedaLado, vvMonedaBw, vvMonedaBh; private float vvMonedaU = 1f, vvMonedaV = 1f;

        private static uint VvArgb(float a, int r, int g, int b) { return ((uint)(Math.Max(0f, Math.Min(1f, a)) * 255f + .5f) << 24) | (uint)(r << 16 | g << 8 | b); }
        private void VvCaja(float x0, float y0, float x1, float y1, uint argb)
        {
            SetTexQuadA(vvQ, x0, y0, x1, y1, 1, 1, argb);
            stars.DrawColorQuad(vvQ);
        }

        // g2055: la barra de lo que suena es la forma de la cancion: lo ya tocado encendido y lo que falta tenue
        private bool RocolaOsVvOnda(GpuProgress p, float x, float y, float ancho, double ahora)
        {
            if (!(ancho > 12f) || !RocolaOsVs.HayCancion) return false;
            byte[] f = RocolaOsVs.Entera ?? RocolaOsVs.Viva;
            byte max = 1; for (int i = 0; i < f.Length; i++) if (f[i] > max) max = f[i];
            int n = Math.Min(RocolaOsVs.N, (int)(ancho / 6f));
            float paso = ancho / n, k = (float)Math.Max(0, Math.Min(1, progressDraw)), h = 15f + 6f * Math.Max(0f, Math.Min(1f, idleBlend));
            uint tinta = ProgressLight(p.Color, 0.3f);
            int tr = (int)(tinta >> 16 & 255), tg = (int)(tinta >> 8 & 255), tb = (int)(tinta & 255), m = 0;
            uint[] fecha = RocolaOsF6Onda(); bool avanza = RocolaOsF6HayCabeza;   // (la 60) en una fecha: lo ya tocado con sus colores y, en lugar de la raya, lo que la avanza
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                int a = i * RocolaOsVs.N / n, b = Math.Max(a + 1, (i + 1) * RocolaOsVs.N / n);
                byte v = 0; for (int j = a; j < b; j++) if (f[j] > v) v = f[j];
                float alto = RocolaOsVs.Alto(v, max) * h + 2f;
                uint c;
                if (u < k && fecha != null) c = 0xFF000000u | fecha[i / 3 % fecha.Length];
                else if (u < k)
                {
                    float q = .28f + .3f * (1f - Math.Min(1f, (k - u) * 14f));
                    c = VvArgb(1f, (int)(tr + (255 - tr) * q), (int)(tg + (255 - tg) * q), (int)(tb + (255 - tb) * q));
                }
                else c = VvArgb(.3f, 214, 226, 255);
                SetTexQuadA(vvQ, x + i * paso, y - alto * .5f, x + i * paso + paso * .62f, y + alto * .5f, 1, 1, c);
                Array.Copy(vvQ, 0, vvOnda, m, 6); m += 6;
            }
            float px = x + ancho * k;
            if (!avanza) { SetTexQuadA(vvQ, px - 1.5f, y - h * .62f, px + 1.5f, y + h * .62f, 1, 1, 0xFFFFFFFFu); Array.Copy(vvQ, 0, vvOnda, m, 6); m += 6; }
            stars.DrawMesh(vvOnda, m / 3);
            if (avanza) { RocolaOsF6PonCabeza(px, y, x, ancho); return true; }
            stars.GlowBatchBegin(1);
            stars.GlowBatchAdd(px, y, 22f, ((uint)(255 * (.62f + .18f * (float)Math.Sin(ahora / 1000.0 * 4.6))) << 24) | tinta);
            stars.GlowBatchEnd();
            return true;
        }

        // g2057 (antes del cubo de lo que suena): late con el golpe y, al entrar la de la fila, viaja de su tarjeta a su sitio
        private void RocolaOsVvMini(ref float mx, ref float my, ref float mw, ref float mh)
        {
            if (idleBlend <= 0.01f) return;
            if (RocolaOsViva.Ritmo)
            {
                float go = SafeMoonLevel(lunaBeat) * SafeMoonLevel(idleBlend);
                float lado = Math.Max(mw, mh);
                if (go > .01f) stars.DrawGlow(mx + mw * .5f, my + mh * .5f, lado * .78f * (1f + .1f * go), ((uint)(105f * go) << 24) | (GeneroArgb & 0xFFFFFFu));
                float e = .018f * go;
                mx -= mw * e * .5f; my -= mh * e * .5f; mw *= 1f + e; mh *= 1f + e;
            }
            long t0 = RocolaOsVs.RelevoT0;
            if (!RocolaOsViva.Relevo || t0 == 0) return;
            long ms = Environment.TickCount64 - t0;
            if (ms < 0 || ms >= 1100) { RocolaOsVs.RelevoT0 = 0; return; }
            float py = StatusTopY;   // (el titulo ya es el nuevo: un velo para aparecerlo se veia como un parche)
            if (ms < 600)
            {
                float e = RocolaOsViva.Suave(ms / 600f), sx, sy, sl;
                RocolaOsRep59.Tarjeta1(Width, idleH, RocolaOsRep59.RelevoN, out sx, out sy, out sl);
                mx = RocolaOsViva.Mez(sx, mx, e); my = RocolaOsViva.Mez(py + sy, my, e) - 70f * (float)Math.Sin(Math.PI * e);
                mw = RocolaOsViva.Mez(sl, mw, e); mh = RocolaOsViva.Mez(sl, mh, e);
            }
            if (ms > 550) stars.DrawGlow(mx + mw * .5f, my + mh * .5f, mw * .95f, ((uint)(150f * (1f - (ms - 550) / 550f)) << 24) | (GeneroArgb & 0xFFFFFFu));
        }

        // (g2057, al final) la portada grande de lo que suena se apoya abajo; mientras viaja desde la fila, poco a poco
        private float RocolaOsVvPisa(float x, float y, float w, float h, double angulo)
        {
            if (idleBlend <= 0.01f) return y;
            long t0 = RocolaOsVs.RelevoT0, ms = RocolaOsViva.Relevo && t0 != 0 ? Environment.TickCount64 - t0 : 600;
            return RocolaOsVivaCu.Pisa(x, y, w, h, angulo, Height, SafeMoonLevel(idleBlend) * (ms >= 0 && ms < 600 ? RocolaOsViva.Suave(ms / 600f) : 1f));
        }

        // g2058: la estrella baila con la musica (salta, crece un poco y se inclina; sin cara)
        private void RocolaOsVvBaila(ref float cy, ref float radio, ref float angulo, double seg)
        {
            float k = SafeMoonLevel(idleBlend);
            if (k <= 0.01f) return;
            float go = SafeMoonLevel(lunaBeat) * k;
            cy -= 9f * go; radio *= 1f + .07f * go;
            angulo += .1f * k * (float)Math.Sin(seg * Math.PI * 2.0);
        }

        // la moneda que invita, el aviso «ya casi» y la ola de luz (lo llama RocolaOsFvPinta: encima de la franja y debajo de los avisos)
        private void RocolaOsVvPinta()
        {
            double seg = AhoraMs() / 1000.0;
            float k = SafeMoonLevel(idleBlend), py = StatusTopY;
            if (k > .01f && RocolaOsViva.Moneda && RocolaOsRep59.MonedaLado > 0) VvMoneda(seg, k, py);
            if (k > .5f && RocolaOsViva.Relevo && RocolaOsVs.YaCasi)
            {
                float x0, y0, x1, y1; RocolaOsRep59.Caja1(Width, idleH, RocolaOsRep59.Cuantas, out x0, out y0, out x1, out y1);
                float pulso = .5f + .5f * (float)Math.Sin(seg * 5.0);
                uint c = VvArgb((.55f + .45f * pulso) * k, 213, 236, 140);
                stars.DrawGlow((x0 + x1) * .5f, py + (y0 + y1) * .5f, (y1 - y0) * 1.6f, VvArgb((.1f + .12f * pulso) * k, 213, 236, 140));
                VvCaja(x0, py + y0, x1, py + y0 + 2.5f, c); VvCaja(x0, py + y1 - 2.5f, x1, py + y1, c);
                VvCaja(x0, py + y0 + 2.5f, x0 + 2.5f, py + y1 - 2.5f, c); VvCaja(x1 - 2.5f, py + y0 + 2.5f, x1, py + y1 - 2.5f, c);
            }
            long t0 = RocolaOsVs.FestejoT0;
            if (RocolaOsViva.Festejo && t0 != 0)
            {
                float u = (Environment.TickCount64 - t0) / 950f;
                if (u >= 0f && u < 1f)
                {
                    float p = -260f + (Width + 520f) * RocolaOsViva.Suave(u);
                    float yy = k > .5f ? py : Height - uiBotH;
                    stars.GlowBatchBegin(2);
                    stars.GlowBatchAdd(p, yy, 320f, 30f, 0xFF000000u | (GeneroArgb & 0xFFFFFFu));
                    stars.GlowBatchAdd(p, yy, 150f, 60f, 0xB0FFFFFFu);
                    stars.GlowBatchEnd();
                }
            }
        }

        private void VvMoneda(double seg, float k, float py)
        {
            int lado = (int)RocolaOsRep59.MonedaLado;
            if (vvMonedaTex == IntPtr.Zero || vvMonedaLado != lado)
            {
                using (SKBitmap b = Mapas.Nuevo(lado + 8, lado + 8))
                {
                    using (SKCanvas g = new SKCanvas(b)) { g.Clear(SKColors.Transparent); Form1.RocolaOsDibujaMoneda(g, 4, 4, lado); }
                    vvMonedaTex = Upload(vvMonedaTex, ref vvMonedaBw, ref vvMonedaBh, b, out vvMonedaU, out vvMonedaV);
                }
                vvMonedaLado = lado;
            }
            float cx = RocolaOsRep59.MonedaX + lado * .5f, cy = py + RocolaOsRep59.MonedaY + lado * .5f;
            float giro = (float)Math.Cos(seg * 1.55), ancho = Math.Max(.08f, Math.Abs(giro)), m = lado * .5f + 4f;
            stars.DrawGlow(cx, cy, lado * 1.0f, VvArgb((.3f + .12f * (float)Math.Sin(seg * 2.0)) * k, 255, 214, 110));
            SetTexQuadA(vvQ, cx - m * ancho, cy - m, cx + m * ancho, cy + m, vvMonedaU, vvMonedaV, VvArgb(k, 255, 255, 255));
            stars.DrawQuad(vvMonedaTex, vvQ);
            float q = (float)(seg % 3.0);
            if (q < .6f)
            {
                float d = (float)Math.Sin(Math.PI * q / .6f), dx = cx + lado * .27f * giro, dy = cy - lado * .2f;
                uint luz = VvArgb(.9f * k, 255, 255, 240);
                stars.GlowBatchBegin(2);
                stars.GlowBatchAdd(dx, dy, Math.Max(1f, 70f * d), 7f, luz);
                stars.GlowBatchAdd(dx, dy, 7f, Math.Max(1f, 70f * d), luz);
                stars.GlowBatchEnd();
            }
        }

        // g2059: el aviso de «Tu cancion ya suena» salta con rebote (solo el del festejo: el que entro con el)
        private void RocolaOsVvSalta(double ms, ref float x, ref float y, ref float w, ref float h)
        {
            if (!VvEsFestejo(ms) || ms >= 700) return;
            float e = .7f + .3f * RocolaOsViva.Rebota((float)ms / 700f);
            x += w * (1f - e) * .5f; y += h * (1f - e) * .5f; w *= e; h *= e;
        }
        private static bool VvEsFestejo(double ms)
        {
            long t0 = RocolaOsVs.FestejoT0;
            return t0 != 0 && Math.Abs(Environment.TickCount64 - t0 - ms) < 1500;
        }
        // g2060: y suelta chispas y confeti desde sus dos orillas
        private void RocolaOsVvChispas(double ms, float x, float y, float w)
        {
            if (!VvEsFestejo(ms) || ms > 1700) return;
            float t = (float)ms / 1000f;
            // las dos rafagas en UNA malla: una llamada para las chispas y otra para todo el confeti
            int n = 0;
            stars.GlowBatchBegin(VvPiezas * 2);
            VvRafaga(x + w * .17f, y + 18, t - .1f, 3, false, ref n);
            VvRafaga(x + w * .84f, y + 18, t - .18f, 31, true, ref n);
            stars.GlowBatchEnd();
            if (n > 0) stars.DrawMesh(vvConfeti, n * 2);
        }
        private const int VvPiezas = 22;
        private readonly Tarjeta.Vtx[] vvConfeti = new Tarjeta.Vtx[VvPiezas * 2 * 6];
        private static float VvAzar(int i) { double v = Math.Sin(i * 127.1 + 311.7) * 43758.5453; return (float)(v - Math.Floor(v)); }
        private void VvRafaga(float a, float b, float t, int semilla, bool verde, ref int puestos)
        {
            const float dura = 1.5f;
            float k = t / dura;
            if (!(k >= 0f && k < 1f)) return;
            float al = (1f - k) * (1f - k * .3f);
            uint genero = 0xFF000000u | (GeneroArgb & 0xFFFFFFu);
            for (int i = 0; i < VvPiezas; i++)
            {
                float q = VvAzar(i + semilla) * 2f - 1f, v = .45f + .55f * VvAzar(i + semilla + 50);
                float px = a + q * 330f * v * t, py = b - 300f * v * t + 260f * t * t;
                int cual = i % 3;
                uint c = verde ? (cual == 0 ? 0xFF7DF0B0u : cual == 1 ? 0xFFFFE278u : genero) : (cual == 0 ? genero : cual == 1 ? 0xFFFFE278u : 0xFFFFFFFFu);
                c = (c & 0xFFFFFFu) | ((uint)(255f * al) << 24);
                stars.GlowBatchAdd(px, py, 9f, c);
                SetTexQuadA(vvQ, px - 3.4f, py - 2.2f, px + 3.4f, py + 2.2f, 1, 1, c);
                RotateStarQuad(vvQ, px, py, i + t * 6f);
                Array.Copy(vvQ, 0, vvConfeti, puestos * 6, 6);
                puestos++;
            }
        }
        private void RocolaOsVvSuelta()
        {
            if (vvMonedaTex != IntPtr.Zero) { Tarjeta.Suelta(vvMonedaTex); vvMonedaTex = IntPtr.Zero; }
            vvMonedaLado = 0; vvMonedaBw = vvMonedaBh = 0;
        }
    }
}
#endif
