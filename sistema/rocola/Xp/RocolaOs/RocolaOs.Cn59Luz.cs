// EL CIELO NUEVO, LA LUZ EN LOS DEMAS (la de la maqueta: LZ, S/cielos/pag/rocola.js). Todo lee RocolaOsCn.Luz y solo hace algo si LuzVa: con
// cielo_nuevo_luz=0 (o sin cielo nuevo) cada cosa queda igual, pixel por pixel. La luz va en el color de los vertices de lo que ya se pinta:
// los discos y portadas (ni un dibujo de mas; el cubo, uno mas por su canto), la estrella y el canto del vidrio. Nada pide memoria por cuadro.
using System;
using System.Drawing;

namespace Rocola
{
    internal static class RocolaOsCnLz
    {
        internal static float Ancho = 1280f, Alto = 1024f;   // la pantalla (los pone el pintor antes de cada cuadro)
        internal static bool Va { get { return RocolaOsCn.LuzVa; } }

        internal static float Lim(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        internal static float Lim(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        // hacia donde esta el astro desde (x, y)
        internal static void Hacia(float x, float y, out float ux, out float uy)
        {
            float u = RocolaOsCn.Luz.X * Ancho - x, v = RocolaOsCn.Luz.Y * Alto - y, n = (float)Math.Sqrt(u * u + v * v);
            if (n < 1e-3f) { ux = 0f; uy = -1f; return; }
            ux = u / n; uy = v / n;
        }
        internal static uint Argb(float a, float r, float g, float b)
        {
            return ((uint)(Lim(a) * 255f + .5f) << 24) | ((uint)(Lim(r) * 255f + .5f) << 16) | ((uint)(Lim(g) * 255f + .5f) << 8) | (uint)(Lim(b) * 255f + .5f);
        }
        private static void Cara(float so, float tinte, float suma, float rayo, out float r, out float g, out float b)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            r = (1f - so) * (1f - tinte * (1f - z.R)) + so * z.Ar * .16f + suma * z.R;
            g = (1f - so) * (1f - tinte * (1f - z.G)) + so * z.Ag * .16f + suma * z.G;
            b = (1f - so) * (1f - tinte * (1f - z.B)) + so * z.Ab * .16f + suma * z.B;
            if (rayo > 0f) { r += (.75f - r) * rayo; g += (.85f - g) * rayo; b += (1f - b) * rayo; }
        }
        // un color hacia el blanco (k de 0 a 1), con su misma transparencia
        internal static uint HaciaBlanco(uint color, float k)
        {
            uint r = color & 0xFF000000u;
            for (int s = 0; s < 24; s += 8) { uint v = (color >> s) & 255; r |= (uint)(v + (255 - v) * k + .5f) << s; }
            return r;
        }
        // LA PORTADA PLANA (pared, fichas, boleto): el color de un vertice, segun cuanto mira al astro. 'g' va de -1 (el lado lejano) a 1 (el de la luz)
        internal static uint Plana(uint color, float g)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float so = Lim(.08f - g * .10f * z.K, 0f, .22f), r, v, b;
            Cara(so, .16f * z.K * Lim(.5f + .5f * g), 0f, Lim(z.Rayo * .7f), out r, out v, out b);
            return Argb(1f, ((color >> 16) & 255) / 255f * r, ((color >> 8) & 255) / 255f * v, (color & 255) / 255f * b) & 0x00FFFFFFu | (color & 0xFF000000u);
        }
        // UNA CARA DEL CUBO: cz es cuanto mira de frente (0 a 1) y nx su lado; como la maqueta (luzcubo)
        internal static uint Cubo(uint color, float cz, float nx, float ux)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float d = nx * ux * 1.15f + cz * .30f, so = Lim(.10f + (1f - cz) * .42f - d * .34f * z.K, 0f, .62f), lu = Lim(d) * z.K, r, g, b;
            Cara(so, .20f * z.K * Lim(.4f + d), lu * .20f, Lim(z.Rayo * Lim(.4f + d)), out r, out g, out b);
            return (color & 0xFF000000u) | (Argb(0f, r, g, b) & 0x00FFFFFFu);
        }
        // LA ESTRELLA: su color de siempre (ya trae su sombra por cara) toma la luz; d: cuanto mira la cara al astro
        internal static uint Estrella(uint color, float d)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float l = Lim(d), e = l * l * z.K * 1.15f + z.Rayo * .5f;
            float r = ((color >> 16) & 255) / 255f * (.72f + .42f * z.Ar) + z.R * e * .55f;
            float g = ((color >> 8) & 255) / 255f * (.72f + .42f * z.Ag) + z.G * e * .55f;
            float b = (color & 255) / 255f * (.72f + .42f * z.Ab) + z.B * e * .55f;
            return (color & 0xFF000000u) | (Argb(0f, r, g, b) & 0x00FFFFFFu);
        }
        // EL CANTO DEL VIDRIO en el punto que esta en s (0 el extremo que mira al astro, 1 el de enfrente), como canto() de la maqueta
        internal static uint Canto(float s, float alfa)
        {
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float k = .42f + .58f * z.K + z.Rayo * .5f, cr = .35f + .65f * z.R, cg = .35f + .65f * z.G, cb = .35f + .65f * z.B;
            float mr = .45f + .6f * z.Ar, mg = .45f + .6f * z.Ag, mb = .45f + .6f * z.Ab;
            s = Lim(s);
            if (s < .25f) { float t = s / .25f; return Argb(alfa * Lim(k * 1.1f + (.46f * k - k * 1.1f) * t), cr, cg, cb); }
            if (s < .6f) { float t = (s - .25f) / .35f; return Argb(alfa * (.46f * k + (.15f - .46f * k) * t), cr + (mr - cr) * t, cg + (mg - cg) * t, cb + (mb - cb) * t); }
            return Argb(alfa * (.15f + (.42f - .15f) * (s - .6f) / .4f), mr, mg, mb);
        }
        // el mapa de la nieve y los copos: blanco que toma un poco la luz
        internal static uint Nieve(uint rgb)
        {
            if (!Va) return rgb;
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float k = .35f * z.K;
            float r = ((rgb >> 16) & 255) / 255f, g = ((rgb >> 8) & 255) / 255f, b = (rgb & 255) / 255f;
            return Argb(0f, r + (z.R - r) * k, g + (z.G - g) * k, b + (z.B - b) * k) & 0x00FFFFFFu;
        }
        // EL VIENTO CON RAFAGAS para los adornos: 1 sin cielo nuevo
        internal static float Rafaga(double t)
        {
            if (!Va) return 1f;
            float v = Lim(RocolaOsCn.Luz.Viento, 0f, 4f);
            return .85f + .10f * v + (float)(Math.Sin(t * .37) * Math.Sin(t * .13 + 1.7)) * (.12f + .14f * v);
        }
        // LO QUE AUN NO SE CANTA, de dia un poco mas claro
        internal static float SinDecir(float base_) { return Va ? Math.Min(1f, base_ + .20f * Lim(RocolaOsCn.Luz.Dia)) : base_; }
        internal static float Verso(float a) { return Va && a < .99f ? Math.Min(1f, a * (1f + .35f * Lim(RocolaOsCn.Luz.Dia))) : a; }
        // LAS FUGACES de XP: solo de noche despejada
        internal static float Fugaz(float deXp) { return !RocolaOsCn.Va || !RocolaOsCn.Luz.Hay ? deXp : RocolaOsCn.Luz.Noche > .9f && RocolaOsCn.Luz.Tapado <= .4f ? deXp : 0f; }
    }

    // ======================================================================== LOS GANCHOS (lo que las lineas de Codigo/ llaman)
    internal sealed partial class GpuPanel
    {
        private readonly Tarjeta.Vtx[] cnPortada = new Tarjeta.Vtx[54];
        // g2340 y g2341 (DrawNativeCover): la malla de la portada plana con la luz. Se copia: la guardada no se toca.
        private Tarjeta.Vtx[] RocolaOsCnPortada(Tarjeta.Vtx[] v, int n)
        {
            if (!RocolaOsCnLz.Va || n > cnPortada.Length) return v;
            Tarjeta.Vtx[] g = CnPortadaGuardada(v, n);   // (la 60: la misma portada en el mismo sitio con la misma luz; RocolaOs.MemoMallas60.cs)
            if (g != null) return g;
            CnPortadaArma(v, cnPortada, n);
            return cnPortada;
        }
        private static void CnPortadaArma(Tarjeta.Vtx[] v, Tarjeta.Vtx[] a, int n)
        {
            float x0 = v[0].X, y0 = v[0].Y, x1 = x0, y1 = y0;
            for (int i = 1; i < n; i++) { x0 = Math.Min(x0, v[i].X); x1 = Math.Max(x1, v[i].X); y0 = Math.Min(y0, v[i].Y); y1 = Math.Max(y1, v[i].Y); }
            CnDegradado(v, a, n, x0, y0, x1, y1);
        }
        private static void CnDegradado(Tarjeta.Vtx[] de, Tarjeta.Vtx[] a, int n, float x0, float y0, float x1, float y1)
        {
            float cx = (x0 + x1) * .5f, cy = (y0 + y1) * .5f, m = 2f / Math.Max(1f, Math.Max(x1 - x0, y1 - y0)), ux, uy;
            RocolaOsCnLz.Hacia(cx, cy, out ux, out uy);
            for (int i = 0; i < n; i++)
            {
                a[i] = de[i];
                a[i].Color = RocolaOsCnLz.Plana(de[i].Color, RocolaOsCnLz.Lim(((de[i].X - cx) * ux + (de[i].Y - cy) * uy) * m, -1f, 1f));
            }
        }
        // g2342 (DrawAtlasCell): solo la cara de la portada (los letreros no se tocan)
        private Tarjeta.Vtx[] RocolaOsCnCelda(Tarjeta.Vtx[] v, in GpuGridCell c, IntPtr tex)
        {
            if (!RocolaOsCnLz.Va) return v;
            if (c.Layout.Separate) CnLetreros(v, tex);
            if (c.Direct) return v;
            int o = c.Layout.Separate ? 24 : 0;
            if (v.Length < o + 6) return v;
            float x0 = v[o].X, y0 = v[o].Y, x1 = x0, y1 = y0;
            for (int i = o + 1; i < o + 6; i++) { x0 = Math.Min(x0, v[i].X); x1 = Math.Max(x1, v[i].X); y0 = Math.Min(y0, v[i].Y); y1 = Math.Max(y1, v[i].Y); }
            float cx = (x0 + x1) * .5f, cy = (y0 + y1) * .5f, m = 2f / Math.Max(1f, Math.Max(x1 - x0, y1 - y0)), ux, uy;
            RocolaOsCnLz.Hacia(cx, cy, out ux, out uy);
            for (int i = o; i < o + 6; i++) v[i].Color = RocolaOsCnLz.Plana(v[i].Color, RocolaOsCnLz.Lim(((v[i].X - cx) * ux + (v[i].Y - cy) * uy) * m, -1f, 1f));
            return v;
        }
        // Los nombres de los discos con sombra oscura detras (de noche, sobre la Via Lactea o una estrella grande, no se leian); de dia ademas en
        // blanco, como en la maqueta (el paso de gris a blanco, suave entre 10 y 6 grados de sol bajo el horizonte). La sombra es el mismo letrero
        // en negro, corrido unos puntos (30 a 41 de la casilla separada); al desvanecerse se va antes que el letrero (su transparencia al cubo)
        private static readonly float[] cnSx = { -1.6f, 1.6f, 0f, 1.4f }, cnSy = { 0f, 0f, -1.5f, 2.2f };
        private readonly Tarjeta.Vtx[] cnSombra = new Tarjeta.Vtx[4 * 12];
        private void CnLetreros(Tarjeta.Vtx[] v, IntPtr tex)
        {
            if (v.Length < 42 || stars == null) return;
            uint alfa = v[30].Color & 0xFF000000u, a1 = alfa >> 24, sombra = (a1 * a1 * a1 / 65025u) << 24;
            for (int k = 0; k < 4; k++)
                for (int i = 0; i < 12; i++)
                {
                    Tarjeta.Vtx q = v[30 + i];
                    q.X += cnSx[k]; q.Y += cnSy[k]; q.Color = sombra;
                    cnSombra[k * 12 + i] = q;
                }
            stars.DrawTexturedBatch(tex, cnSombra, 16);
            float blanco = RocolaOsCnLz.Lim((RocolaOsCn.Luz.SolGrados + 10f) / 4f);
            for (int i = 30; i < 42; i++) v[i].Color = RocolaOsCnLz.HaciaBlanco(v[i].Color, blanco);
        }
        // g2344 (DibujaBoleto)
        private Tarjeta.Vtx[] RocolaOsCnBoleto(Tarjeta.Vtx[] v)
        {
            if (!RocolaOsCnLz.Va) return v;
            float x0 = v[0].X, y0 = v[0].Y, x1 = x0, y1 = y0;
            for (int i = 1; i < 6; i++) { x0 = Math.Min(x0, v[i].X); x1 = Math.Max(x1, v[i].X); y0 = Math.Min(y0, v[i].Y); y1 = Math.Max(y1, v[i].Y); }
            CnDegradado(v, v, 6, x0, y0, x1, y1);
            return v;
        }
        // g2343 (PoseEstrella): sus caras y su filo (no las copias del camino)
        private void RocolaOsCnEstrella(Tarjeta.Vtx[] caras, int c0, int n, Tarjeta.Vtx[] filo, int f0, int nf, float cx, float cy)
        {
            if (!RocolaOsCnLz.Va) return;
            float ux, uy;
            RocolaOsCnLz.Hacia(cx, cy, out ux, out uy);
            for (int i = c0; i + 2 < c0 + n; i += 3)
            {
                float mx = (caras[i].X + caras[i + 1].X + caras[i + 2].X) / 3f - cx, my = (caras[i].Y + caras[i + 1].Y + caras[i + 2].Y) / 3f - cy;
                float l = (float)Math.Sqrt(mx * mx + my * my), d = l < 1e-3f ? 0f : (mx * ux + my * uy) / l * .75f + ((i / 3 & 1) == 0 ? .14f : -.05f);
                for (int j = i; j < i + 3; j++) caras[j].Color = RocolaOsCnLz.Estrella(caras[j].Color, d);
            }
            for (int i = f0; i < f0 + nf; i++)
            {
                float mx = filo[i].X - cx, my = filo[i].Y - cy, l = (float)Math.Sqrt(mx * mx + my * my);
                filo[i].Color = RocolaOsCnLz.Estrella(filo[i].Color, l < 1e-3f ? 0f : (mx * ux + my * uy) / l * .75f);
            }
        }
    }

    internal sealed partial class DispositivoTarjeta
    {
        private readonly Tarjeta.Vtx[] cnCubo = new Tarjeta.Vtx[24], cnCanto = new Tarjeta.Vtx[48];
        private int cnCantoN;
        // los cubos de este cuadro (para las salpicaduras)
        internal static readonly float[] CnCuboX = new float[6], CnCuboY = new float[6], CnCuboW = new float[6];
        internal static int CnCuboN;

        // g2345 (DrawCube): las caras con la luz (copiadas: la pose guardada no se toca); deja listo el canto que brilla
        private Tarjeta.Vtx[] RocolaOsCnCubo(Tarjeta.Vtx[] v, int n, float ax, float ay, float aw, float ah, bool textura, float alfa)
        {
            cnCantoN = 0;
            if (!RocolaOsCnLz.Va || !textura || n > cnCubo.Length) return v;
            float cx = ax + aw * .5f, cy = ay + ah * .5f, ux, uy;
            RocolaOsCnLz.Hacia(cx, cy, out ux, out uy);
            RocolaOsCnLuz z = RocolaOsCn.Luz;
            float bo = Math.Max(1.4f, ah * .010f);
            for (int i = 0; i + 5 < n; i += 6)
            {
                float gris = (v[i].Color >> 8) & 255, cz = RocolaOsCnLz.Lim(1f - (255f - gris) / 130f);
                float medio = (v[i].X + v[i + 1].X) * .5f, nx = (float)Math.Sqrt(Math.Max(0f, 1f - cz * cz)) * (medio < cx - .5f ? -1f : medio > cx + .5f ? 1f : 0f);
                uint col = RocolaOsCnLz.Cubo(v[i].Color, cz, nx, ux);
                for (int j = i; j < i + 6; j++) { cnCubo[j] = v[j]; cnCubo[j].Color = col; }
                // el canto: la orilla de arriba si la luz viene de arriba y la del lado de la luz (vertices: 0 arriba-izq, 1 arriba-der, 2 abajo-der, 5 abajo-izq)
                float d = nx * ux * 1.15f + cz * .30f, a = alfa * z.K * RocolaOsCnLz.Lim(.35f + d) * .95f;
                if (a <= .01f) continue;
                uint c = RocolaOsCnLz.Argb(a, z.R, z.G, z.B);
                if (uy < .25f) CnLinea(v[i], v[i + 1], 0f, bo, c);
                if (ux * nx > .02f || cz > .96f) { if (ux > 0f) CnLinea(v[i + 1], v[i + 2], -bo, 0f, c); else CnLinea(v[i], v[i + 5], bo, 0f, c); }
            }
            if (CnCuboN < CnCuboX.Length && alfa > .5f) { CnCuboX[CnCuboN] = cx - ah * .5f; CnCuboY[CnCuboN] = ay; CnCuboW[CnCuboN] = ah; CnCuboN++; }
            return cnCubo;
        }
        private void CnLinea(in Tarjeta.Vtx a, in Tarjeta.Vtx b, float dx, float dy, uint c)
        {
            if (cnCantoN + 6 > cnCanto.Length) return;
            CnV(cnCantoN, a.X, a.Y, c); CnV(cnCantoN + 1, b.X, b.Y, c); CnV(cnCantoN + 2, b.X + dx, b.Y + dy, c);
            CnV(cnCantoN + 3, a.X, a.Y, c); CnV(cnCantoN + 4, b.X + dx, b.Y + dy, c); CnV(cnCantoN + 5, a.X + dx, a.Y + dy, c);
            cnCantoN += 6;
        }
        private void CnV(int i, float x, float y, uint c)
        { cnCanto[i].X = x; cnCanto[i].Y = y; cnCanto[i].Z = 0f; cnCanto[i].Rhw = 1f; cnCanto[i].Color = c; cnCanto[i].U = 0f; cnCanto[i].V = 0f; }
        // g2346 (DrawCube, despues de las caras)
        private void RocolaOsCnCanto() { if (cnCantoN > 0) { DrawMeshAdd(cnCanto, cnCantoN / 3); cnCantoN = 0; } }
    }
}
