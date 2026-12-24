// EL CIELO NUEVO: EL VIDRIO Y LOS DETALLES (reflejo y canto del astro en los paneles, gotas y salpicaduras, el rayo y los pajaros), como en la maqueta
// (S/cielos/pag/rocola.js: vid, canto, gotas, salpica, centella, pajaros). Solo con LuzVa. Cada cosa va en UN lote; nada pide memoria por cuadro.
// Capas: rayo y pajaros detras de la aurora; el reflejo DEBAJO de cada pieza (antes de la interfaz, del estado y de la ficha: la letra no se
// aclara); el canto, las gotas y las salpicaduras al final, con el filo del vidrio (RocolaOsVidrioEncima).
using System;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal abstract class RocolaOsCnPintorLuz : RocolaOsCieloPintor
    {
        protected RocolaOsCnPintorLuz(string quien, int orden) { Quien = quien; Orden = orden; }
    }
    internal sealed class RocolaOsCnLuzCielo : RocolaOsCnPintorLuz
    {
        internal RocolaOsCnLuzCielo() : base("cn luz: rayo y pajaros", RocolaOsCieloOrden.Fiestas + 90) { }
        internal override void Prepara(GpuPanel p) { p.RocolaOsCnLuzPrepara(); }
        internal override void Pinta(GpuPanel p, int capa) { p.RocolaOsCnCielo(); }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasNieblas, new RocolaOsCnLuzCielo());
            RocolaOsCnLuzPiezas piezas = new RocolaOsCnLuzPiezas();
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaInterfaz, piezas);
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDelEstado, piezas);
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaFicha, piezas);
        }
    }
    internal sealed class RocolaOsCnLuzPiezas : RocolaOsCnPintorLuz
    {
        internal RocolaOsCnLuzPiezas() : base("cn luz: el vidrio", RocolaOsCieloOrden.Vidrio + 95) { }
        internal override void Pinta(GpuPanel p, int capa) { p.RocolaOsCnPiezas(capa); }
    }

    internal sealed partial class GpuPanel
    {
        private struct CnPieza { internal float X, Y, W, H, R, Al; internal bool Raya; }
        private readonly CnPieza[] cnPz = new CnPieza[16];
        private int cnPzN;
        private readonly Tarjeta.Vtx[] cnM = new Tarjeta.Vtx[9000];
        private int cnN;
        private readonly float[] cnX = new float[RocolaOsVidrio.MaxPuntos], cnY = new float[RocolaOsVidrio.MaxPuntos], cnQx = new float[RocolaOsVidrio.MaxPuntos], cnQy = new float[RocolaOsVidrio.MaxPuntos];

        internal void RocolaOsCnLuzPrepara()
        {
            RocolaOsCnLz.Ancho = Width; RocolaOsCnLz.Alto = Height;
            cnPzN = 0; cnPortadaI = 0; DispositivoTarjeta.CnCuboN = 0;
        }
        private static float CnAz(double n) { double s = Math.Sin(n * 127.1 + 11.7) * 43758.5453; return (float)(s - Math.Floor(s)); }
        private void CnV(float x, float y, uint c)
        {
            if (cnN >= cnM.Length) return;
            ref Tarjeta.Vtx v = ref cnM[cnN]; v.X = x - .5f; v.Y = y - .5f; v.Z = 0f; v.Rhw = 1f; v.Color = c; v.U = 0f; v.V = 0f; cnN++;
        }
        private void CnTri(float ax, float ay, uint a, float bx, float by, uint b, float cx, float cy, uint c)
        { if (cnN + 3 <= cnM.Length) { CnV(ax, ay, a); CnV(bx, by, b); CnV(cx, cy, c); } }
        private void CnRect(float x0, float y0, float x1, float y1, uint arriba, uint abajo)
        { CnTri(x0, y0, arriba, x1, y0, arriba, x1, y1, abajo); CnTri(x0, y0, arriba, x1, y1, abajo, x0, y1, abajo); }
        private void CnOvalo(float cx, float cy, float rx, float ry, uint c)
        {
            float ax = cx + rx, ay = cy;
            for (int i = 1; i <= 8; i++)
            {
                double a = i * Math.PI / 4;
                float bx = cx + rx * (float)Math.Cos(a), by = cy + ry * (float)Math.Sin(a);
                CnTri(cx, cy, c, ax, ay, c, bx, by, c); ax = bx; ay = by;
            }
        }
        // una linea gruesa de a hasta b
        private void CnRaya(float ax, float ay, float bx, float by, float ancho, uint ca, uint cb)
        {
            float dx = bx - ax, dy = by - ay, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < .01f) return;
            float ox = -dy / l * ancho * .5f, oy = dx / l * ancho * .5f;
            CnTri(ax + ox, ay + oy, ca, bx + ox, by + oy, cb, bx - ox, by - oy, cb);
            CnTri(ax + ox, ay + oy, ca, bx - ox, by - oy, cb, ax - ox, ay - oy, ca);
        }
        private void CnManda(bool suma)
        {
            if (cnN > 0 && stars != null && stars.Ok) { if (suma) stars.DrawMeshAdd(cnM, cnN / 3); else stars.DrawMesh(cnM, cnN / 3); }
            cnN = 0;
        }

        // ---------------------------------------------------------------- las piezas de vidrio: se anotan y se les pone el reflejo del astro
        private void CnAnota(float x, float y, float w, float h, float r, float al, bool raya = false)
        {
            if (cnPzN >= cnPz.Length || al <= .02f || w < 90f || h < 24f) return;
            CnPieza p; p.X = x; p.Y = y; p.W = w; p.H = h; p.R = r; p.Al = al > 1f ? 1f : al; p.Raya = raya;
            cnPz[cnPzN++] = p;
            CnReflejo(p, cnPzN - 1);   // (la 60: con memoria, RocolaOs.MemoMallas60.cs)
        }
        // (la 59) dentro de las esquinas redondas: si no, asomaba la esquina cuadrada de la luz
        private static void CnDentro(in CnPieza p, ref float x, ref float y)
        {
            if (p.R < 4f) return;
            float ex = RocolaOsCnLz.Lim(x, p.X + p.R, p.X + p.W - p.R), ey = RocolaOsCnLz.Lim(y, p.Y + p.R, p.Y + p.H - p.R);
            float d = (float)Math.Sqrt((x - ex) * (x - ex) + (y - ey) * (y - ey)), tope = p.R - 2f;
            if (d > tope) { x = ex + (x - ex) * tope / d; y = ey + (y - ey) * tope / d; }
        }
        // una mancha de luz del color del astro, en el borde del panel que mira a el (se apaga hacia afuera)
        private void CnReflejo(in CnPieza p)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            if (z.K <= .03f && z.Rayo <= .02f) return;
            float px = RocolaOsCnLz.Lim(z.X * Width, p.X, p.X + p.W), py = RocolaOsCnLz.Lim(z.Y * Height, p.Y, p.Y + p.H);
            float R = RocolaOsCnLz.Lim(p.W * .5f, 90f, 180f), Ry = Math.Min(R, Math.Max(40f, p.H * .9f));
            uint c0 = RocolaOsCnLz.Argb(.30f * z.K * p.Al, z.R, z.G, z.B), c1 = c0 & 0x00FFFFFFu;
            CnDentro(p, ref px, ref py);
            float ax = 0f, ay = 0f;
            for (int i = 0; i <= 16; i++)
            {
                double a = i * Math.PI / 8;
                float bx = RocolaOsCnLz.Lim(px + R * (float)Math.Cos(a), p.X + 2, p.X + p.W - 2), by = RocolaOsCnLz.Lim(py + Ry * (float)Math.Sin(a), p.Y + 2, p.Y + p.H - 2);
                CnDentro(p, ref bx, ref by);
                if (i > 0) CnTri(px, py, c0, ax, ay, c1, bx, by, c1);
                ax = bx; ay = by;
            }
            if (z.Rayo > .02f) { uint f = RocolaOsCnLz.Argb(z.Rayo * .16f * p.Al, .78f, .84f, 1f); CnRect(p.X + 3, p.Y + 3, p.X + p.W - 3, p.Y + p.H - 3, f, f); }
        }
        // lo mismo en la franja de abajo (la pared, el disco y el buscador). Lo llama g2832 (RocolaOsF6Franja) ANTES de la imagen de la franja: en la 59 iba despues
        // y el color quedaba encima de «En cola», «Creditos» y el nombre de la cancion
        private void RocolaOsCnVeloFranja()
        {
            if (!RocolaOsCnLz.Va || stars == null || uiBotTex == IntPtr.Zero || uiBotH <= 0 || idleBlend >= .99f || !RocolaOsCielo.Va) return;
            RocolaOsCnLuz z = RocolaOsCn.Luz; float v = 1f - idleBlend;
            float cr = ((NebColor >> 16) & 255) / 255f, cg = ((NebColor >> 8) & 255) / 255f, cb = (NebColor & 255) / 255f;
            cr += (z.Ar - cr) * .25f; cg += (z.Ag - cg) * .25f; cb += (z.Ab - cb) * .25f;
            cnN = 0;
            CnRect(0f, Height - uiBotH, Width, Height, RocolaOsCnLz.Argb(.34f * v, cr, cg, cb), RocolaOsCnLz.Argb(.18f * v, cr, cg, cb));
            CnManda(false);
        }
        internal void RocolaOsCnPiezas(int capa)
        {
            if (!RocolaOsCnLz.Va || stars == null) return;
            cnN = 0;
            if (capa == RocolaOsCieloCapa.AntesDeLaFicha)
            {
                if (fichaCuadro.Has && fichaCuadro.Bmp != null)
                {
                    float w = fichaCuadro.Bmp.Width, h = fichaCuadro.Bmp.Height, u = h / 230f;
                    CnAnota(fichaCuadro.X + 1f, fichaCuadro.Y + 1f, w - 3f, h - 3f, 16f * u, fichaCuadro.Alpha * WallOpacity, true);
                }
                CnManda(false);
                return;
            }
            if (capa == RocolaOsCieloCapa.AntesDelEstado)
            {
                // el color de la cancion detras de la franja (debajo de sus letras): un vidrio tenido, como en la maqueta; en el reposo y en la pared,
                // el disco y el buscador va antes: RocolaOsCnVeloFranja
                float cr = ((NebColor >> 16) & 255) / 255f, cg = ((NebColor >> 8) & 255) / 255f, cb = (NebColor & 255) / 255f;
                RocolaOsCnLuz z = RocolaOsCn.Luz;
                cr += (z.Ar - cr) * .25f; cg += (z.Ag - cg) * .25f; cb += (z.Ab - cb) * .25f;
                if (idleBlend > .004f && idleTex != IntPtr.Zero)
                {
                    CnAnota(-20f, StatusTopY, Width + 40f, idleH + 20f, 0f, idleBlend);
                    CnRect(0f, StatusTopY, Width, Height, RocolaOsCnLz.Argb(.34f * idleBlend, cr, cg, cb), RocolaOsCnLz.Argb(.16f * idleBlend, cr, cg, cb));
                }
                CnManda(false);
                return;
            }
            float al = ControlsOpacity * SceneAlpha();
            float a = .9f * Math.Max(.8f, Height / 1024f);   // (el centro de la raya horneada de los paneles)
            if (v59N > 0) for (int i = 0; i < v59N; i++) CnAnota(v59[i].X + a, v59[i].Y + a, v59[i].W - 2f * a, v59[i].H - 2f * a, v59[i].R - a, v59[i].Alfa, true);
            else if (GlassPieces && GetPiezaRect != null && PiezasN > 0)
            {
                Rectangle r = GetPiezaRect(0);
                if (r.Width >= 90 && r.Height >= 40) CnAnota(r.X + 1f, r.Y + 1f, r.Width - 3f, r.Height - 3f, Math.Min(28f, Math.Min(r.Width, r.Height) / 4f), al, true);
            }
            // las pastillas (las anoto el vidrio de antes) y la franja de abajo (no en el buscador: sus dos paneles ya gastan lo suyo)
            for (int i = 0; i < RocolaOsVidrio.Cuantas; i++)
            {
                RocolaOsVidrio.Pieza q = RocolaOsVidrio.Dame(i);
                if (q.Tipo == RocolaOsVidrio.Pastillas) CnAnota(q.X, q.Y, q.W, q.H, q.R, q.Alfa, true);
            }
            if (v59N < 2 && uiBotTex != IntPtr.Zero && uiBotH > 0 && idleBlend < .99f) CnAnota(-20f, Height - uiBotH, Width + 40f, uiBotH + 20f, 0f, 1f - idleBlend);
            CnManda(false);
        }

        // ---------------------------------------------------------------- al final: el canto, las gotas y las salpicaduras
        internal void RocolaOsCnEncima()
        {
            if (!RocolaOsCnLz.Va || stars == null || !stars.Ok) return;
            cnN = 0;
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            double T = (AhoraMs() / 1000.0) % 100000.0;
            bool nevada = RocolaOsF6BarraVestida;   // (la 60) la barra y «ahora suena» con la orilla de la fecha encima: su raya de luz quedaba pintada sobre la nieve
            for (int k = 0; k < cnPzN; k++) if (!(nevada && cnPz[k].X <= 2f && cnPz[k].W >= Width - 4f)) CnCanto(cnPz[k], k);   // (con memoria, RocolaOs.MemoMallas60.cs)
            CnManda(false);
            if (z.Lluvia > .08f)
            {
                for (int k = 0; k < cnPzN; k++) if (cnPz[k].H > 45f && cnPz[k].Al > .5f) { CnGotas(cnPz[k], z.Lluvia, T); CnManda(false); }   // (un lote por pieza)
                for (int k = 0; k < cnPzN; k++) if (cnPz[k].H > 45f && cnPz[k].Al > .5f) CnSalpica(cnPz[k].X + cnPz[k].R, cnPz[k].Y, cnPz[k].W - 2f * cnPz[k].R, k * 100, z.Lluvia, T);
                for (int k = 0; k < DispositivoTarjeta.CnCuboN; k++) CnSalpica(DispositivoTarjeta.CnCuboX[k] + DispositivoTarjeta.CnCuboW[k] * .15f, DispositivoTarjeta.CnCuboY[k], DispositivoTarjeta.CnCuboW[k] * .7f, k + 1, z.Lluvia, T);
                CnManda(false);
            }
        }
        private void CnCanto(in CnPieza p)
        {
            int n, m;
            if (p.Raya)   // (la 59) pastillas, ficha y lista: el canto sobre su raya, suave a los dos lados (una sola raya)
            {
                n = m = RocolaOsVidrio.AnilloPastilla(p.X, p.Y, p.W, p.H, p.R, 0f);   // (CnV ya resta el medio punto)
                Array.Copy(RocolaOsVidrio.Mx, cnX, n); Array.Copy(RocolaOsVidrio.My, cnY, n);
            }
            else
            {
                n = RocolaOsVidrio.Contorno(p.X + 1f, p.Y + 1f, p.W - 2f, p.H - 2f, Math.Max(0f, p.R - 1f), cnX, cnY);
                m = RocolaOsVidrio.Contorno(p.X + 3f, p.Y + 3f, p.W - 6f, p.H - 6f, Math.Max(0f, p.R - 3f), cnQx, cnQy);
            }
            if (n != m || n < 4) return;
            float cx = p.X + p.W * .5f, cy = p.Y + p.H * .5f, ux, uy;
            RocolaOsCnLz.Hacia(cx, cy, out ux, out uy);
            float R = Math.Min(p.W, p.H * 3f) * .5f, ex = RocolaOsCnLz.Lim(RocolaOsCn.Luz.X * Width - cx, -p.W * .5f + R, p.W * .5f - R);
            float x0 = cx + ex + ux * R, y0 = cy + uy * p.H * .5f, x1 = cx + ex - ux * R, y1 = cy - uy * p.H * .5f;
            float dx = x1 - x0, dy = y1 - y0, l2 = Math.Max(1f, dx * dx + dy * dy);
            // los lados largos se parten: el color cambia a lo largo
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int partes = Math.Max(1, Math.Min(8, (int)((Math.Abs(cnX[j] - cnX[i]) + Math.Abs(cnY[j] - cnY[i])) / 90f)));
                for (int q = 0; q < partes; q++)
                {
                    float t0 = q / (float)partes, t1 = (q + 1) / (float)partes;
                    float ax = cnX[i] + (cnX[j] - cnX[i]) * t0, ay = cnY[i] + (cnY[j] - cnY[i]) * t0, bx = cnX[i] + (cnX[j] - cnX[i]) * t1, by = cnY[i] + (cnY[j] - cnY[i]) * t1;
                    uint ca = RocolaOsCnLz.Canto(((ax - x0) * dx + (ay - y0) * dy) / l2, p.Al), cb = RocolaOsCnLz.Canto(((bx - x0) * dx + (by - y0) * dy) / l2, p.Al);
                    for (int lado = 0; lado < (p.Raya ? 2 : 1); lado++)
                    {
                        float[] qx = !p.Raya ? cnQx : lado == 0 ? RocolaOsVidrio.Fx : RocolaOsVidrio.Dx, qy = !p.Raya ? cnQy : lado == 0 ? RocolaOsVidrio.Fy : RocolaOsVidrio.Dy;
                        float mx = qx[i] + (qx[j] - qx[i]) * t0, my = qy[i] + (qy[j] - qy[i]) * t0, nx = qx[i] + (qx[j] - qx[i]) * t1, ny = qy[i] + (qy[j] - qy[i]) * t1;
                        uint fa = p.Raya ? ca & 0x00FFFFFFu : ca, fb = p.Raya ? cb & 0x00FFFFFFu : cb;
                        CnTri(ax, ay, ca, bx, by, cb, nx, ny, fb); CnTri(ax, ay, ca, nx, ny, fb, mx, my, fa);
                    }
                }
            }
        }
        private void CnGotas(in CnPieza p, float ll, double T)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            int n = (int)Math.Round(Math.Min(46.0, p.W * p.H / 9000.0) * ll);
            for (int i = 0; i < n; i++)
            {
                double v = T * (.05 + .10 * CnAz(i + p.W)) + CnAz(i * 3.3 + p.H), c = Math.Floor(v);
                float k = (float)(v - c), q = k < .55f ? 0f : (k - .55f) / .45f;
                float x = p.X + p.W * CnAz(i * 9.1 + c * 5.7 + p.W), y = p.Y + p.H * CnAz(i * 4.9 + c * 3.3) + q * q * p.H * .6f, R = (2f + 3.4f * CnAz(i * 1.7)) * Math.Min(1f, k * 6f);
                if (y > p.Y + p.H - 3f || R < .5f) continue;
                if (q > .02f) { float h = Math.Min(90f, q * q * p.H * .6f); uint r = RocolaOsCnLz.Argb(.13f * p.Al, .88f, .93f, 1f); CnRect(x - R * .45f, y - h, x + R * .45f, y, r & 0x00FFFFFFu, r); }
                CnOvalo(x, y, R, R * 1.25f, RocolaOsCnLz.Argb(.30f * p.Al, .03f, .055f, .13f));
                CnOvalo(x, y + R * .45f, R * .62f, R * .5f, RocolaOsCnLz.Argb(.75f * p.Al, .55f + .5f * z.Ar, .55f + .5f * z.Ag, .55f + .5f * z.Ab));
                CnOvalo(x - R * .3f, y - R * .5f, R * .3f, R * .3f, RocolaOsCnLz.Argb(.95f * p.Al, 1f, 1f, 1f));
            }
        }
        private void CnSalpica(float a, float b, float w, int sem, float ll, double T)
        {
            if (w < 8f) return;
            int m = (int)Math.Ceiling(w / 26f * ll);
            uint c = RocolaOsCnLz.Argb(.62f, .80f, .88f, 1f);
            for (int i = 0; i < m && i < 40; i++)
            {
                double v = T * 3.1 + CnAz(i * 7.7 + sem * 3.1) * 9, k = v % 1.0;
                float x = a + w * CnAz(Math.Floor(v) * 3.7 + i * 11.3 + sem), h = (5f + 7f * CnAz(i + sem)) * (float)Math.Sin(Math.PI * k), d = (float)(4 + 6 * k) * (i % 2 != 0 ? 1 : -1);
                CnRaya(x + d * (float)k, b - h * .6f, x + d * (float)k + d * .45f, b - h, 1.5f, c, c);
            }
        }

        // ---------------------------------------------------------------- el rayo y los pajaros, detras de la aurora
        private double cnRayoAlto = -1; private int cnRayoSem;
        private readonly float[] cnPx = new float[25], cnPy = new float[25];
        internal void RocolaOsCnCielo()
        {
            if (!RocolaOsCnLz.Va || stars == null || !stars.Ok) return;
            cnN = 0;
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float y0 = RocolaOsCielo.Escena.Horizonte;
            if (y0 < 100f) y0 = Height * .7f;
            double T = (AhoraMs() / 1000.0) % 100000.0;
            if (z.Rayo > .03f && RocolaOsCn.Cuadro.Lluvia > .5f) { CnCentella(y0, z.Rayo, T); CnManda(true); }
            else if (z.Rayo <= .03f) cnRayoAlto = -1;
            CnPajaros(y0, T);
            CnManda(false);
        }
        private void CnLineaRayo(float ax, float ay, float bx, float by, float g, int sem, float ancho, float fuerza)
        {
            const int m = 24;
            for (int i = 0; i <= m; i++)
            {
                float k = i / (float)m;
                cnPx[i] = ax + (bx - ax) * k + (i == 0 ? 0f : (CnAz(cnRayoSem + sem + i) - .5f) * g * (i < m ? 1f : .2f));
                cnPy[i] = ay + (by - ay) * k;
            }
            for (int pasada = 0; pasada < 3; pasada++)
            {
                float w = (pasada == 0 ? 15f : pasada == 1 ? 6f : 2.2f) * ancho;
                uint c = RocolaOsCnLz.Argb((pasada == 0 ? .14f : pasada == 1 ? .32f : 1f) * fuerza, pasada == 2 ? .98f : .59f, pasada == 2 ? .99f : .71f, 1f);
                for (int i = 0; i < m; i++) CnRaya(cnPx[i], cnPy[i], cnPx[i + 1], cnPy[i + 1], w, c, c);
            }
        }
        private void CnCentella(float y0, float rayo, double T)
        {
            float rx = RocolaOsCn.Cuadro.RayoX, ry = RocolaOsCn.Cuadro.RayoY;
            double sitio = rx * 7919 + ry * 104729;
            if (cnRayoAlto != sitio) { cnRayoAlto = sitio; cnRayoSem = (int)(Math.Abs(sitio * 97) % 9973); }
            float fuerza = RocolaOsCnLz.Lim(rayo * 1.3f), a = rx * Width, b = (1f - ry) * Height, esc = Height / 1024f;
            if (b > y0 - 120f) b = y0 * .2f;
            CnLineaRayo(a, b, a + (CnAz(cnRayoSem) - .5f) * 260f * esc, y0 - 6f, 46f * esc, 0, 1f, fuerza);
            // las tres ramas salen de puntos de la linea principal
            float ax = cnPx[6], ay = cnPy[6], bx = cnPx[11], by = cnPy[11], cx = cnPx[16], cy = cnPy[16];
            CnRama(ax, ay, 6, y0, esc, fuerza); CnRama(bx, by, 11, y0, esc, fuerza); CnRama(cx, cy, 16, y0, esc, fuerza);
        }
        private void CnRama(float x, float y, int i, float y0, float esc, float fuerza)
        {
            float d = CnAz(cnRayoSem + i * 3) > .5f ? 1f : -1f;
            CnLineaRayo(x, y, x + d * (80f + 90f * CnAz(cnRayoSem + i)) * esc, Math.Min(y0 - 20f, y + (90f + 110f * CnAz(cnRayoSem + i + 1)) * esc), 34f * esc, i * 31, .55f, fuerza);
        }
        // una parvada al salir y al meterse el sol (manana: de izquierda a derecha; tarde: al reves)
        private void CnPajaros(float y0, double T)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float al = RocolaOsCnLz.Lim((z.SolGrados + 7f) / 3f) * RocolaOsCnLz.Lim((13f - z.SolGrados) / 4f);
            if (al <= 0f || z.Lluvia > .1f) return;
            float u = (float)(T % 46.0) / 46f, d = RocolaOsCielo.AhoraLocal().Hour >= 12 ? -1f : 1f, s = Height / 1024f;
            float X = d > 0 ? -260f + (Width + 520f) * u : Width + 260f - (Width + 520f) * u, Y = y0 * .40f + 40f * (float)Math.Sin(T * .23) - 60f * u;
            uint c = RocolaOsCnLz.Argb(.82f * al, .055f, .055f, .133f);
            for (int i = 0; i < 15; i++)
            {
                float p0 = i == 0 ? 0f : (i % 2 != 0 ? 1 : -1) * (float)Math.Ceiling(i / 2.0) * 30f + 8f * CnAz(i), p1 = i == 0 ? 0f : (float)Math.Ceiling(i / 2.0) * 13f + 6f * CnAz(i + 3), fase = CnAz(i + 9) * 6f;
                float a = X - d * Math.Abs(p1) * 2.4f * s, b = Y + p0 * .42f * s + 6f * (float)Math.Sin(T * .8 + fase), f = (float)Math.Sin(T * 7 + fase), w = 10f * s;
                // dos alas, cada una una curva en tres trazos
                float ax = a - w, ay = b - 5f * f * s, mx = a - w * .4f, my = b - (3f + 2f * f) * s, ex = a, ey = b + s;
                CnAla(ax, ay, mx, my, ex, ey, c);
                CnAla(ex, ey, a + w * .4f, my, a + w, ay, c);
            }
        }
        private void CnAla(float ax, float ay, float mx, float my, float bx, float by, uint c)
        {
            float px = ax, py = ay;
            for (int q = 1; q <= 3; q++)
            {
                float t = q / 3f, s = 1f - t;
                float x = s * s * ax + 2 * s * t * mx + t * t * bx, y = s * s * ay + 2 * s * t * my + t * t * by;
                CnRaya(px, py, x, y, 2.4f, c, c); px = x; py = y;
            }
        }
    }
}
