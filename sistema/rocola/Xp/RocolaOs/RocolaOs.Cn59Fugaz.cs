// LA ESTRELLA FUGAZ CON EL CIELO NUEVO (la 59): un trazo fino e inclinado que se desvanece, con la cabeza suave (la de XP salia como una raya
// vertical con un cuadrito en la punta). Se rehace la geometria de XP justo antes de mandarla; el camino, la vida y el color son los de XP.
// Con el estilo anterior (o sin Rocola OS) se manda la de XP tal cual.
using System;
using Rocola.Pantalla;

namespace Rocola
{
    internal static class RocolaOsCnFugazForma
    {
        internal const int Por = 66;   // vertices por fugaz: resplandor, trazo y corazon (6 cada uno) y cabeza redonda (2 discos de 8 triangulos)
        // de = la de XP (12 por fugaz); a = la nueva. Devuelve cuantos vertices
        internal static int Haz(Tarjeta.Vtx[] de, int n, Tarjeta.Vtx[] a)
        {
            int v = 0;
            for (int i = 0; i + 12 <= n && v + Por <= a.Length; i += 12)
            {
                float hx = (de[i].X + de[i + 1].X) * .5f, hy = (de[i].Y + de[i + 1].Y) * .5f;
                float tx = (de[i + 2].X + de[i + 5].X) * .5f, ty = (de[i + 2].Y + de[i + 5].Y) * .5f;
                float dx = hx - tx, dy = hy - ty, l = MathF.Sqrt(dx * dx + dy * dy);
                float nx = l > .001f ? -dy / l : 1f, ny = l > .001f ? dx / l : 0f;
                float medio = (MathF.Abs(de[i].X - de[i + 1].X) + MathF.Abs(de[i].Y - de[i + 1].Y)) * .5f;
                float g = Math.Max(.8f, Math.Min(1.8f, medio * .65f));
                uint c = de[i].Color, rgb = c & 0x00FFFFFFu, al = c >> 24, cola = de[i + 2].Color & 0x00FFFFFFu;
                // tres capas de bordes suaves (sin dientes de sierra): resplandor ancho, trazo y corazon claro
                Cinta(a, ref v, hx, hy, tx, ty, nx * g * 3.4f, ny * g * 3.4f, rgb | ((al / 5) << 24), cola);
                Cinta(a, ref v, hx, hy, tx, ty, nx * g * 1.9f, ny * g * 1.9f, c, cola);
                uint claro = Claro(rgb) | (al << 24);
                Cinta(a, ref v, hx, hy, hx + (tx - hx) * .5f, hy + (ty - hy) * .5f, nx * g * .9f, ny * g * .9f, claro, cola);
                // la cabeza: redonda, con punta brillante
                Disco(a, ref v, hx, hy, 3.5f + g * 2.4f, c, rgb);
                Disco(a, ref v, hx, hy, 1.6f + g, claro, claro & 0x00FFFFFFu);
            }
            return v;
        }
        private static uint Claro(uint rgb) { return ((((rgb >> 16) & 255) + 255) / 2 << 16) | ((((rgb >> 8) & 255) + 255) / 2 << 8) | (((rgb & 255) + 255) / 2); }
        private static void Disco(Tarjeta.Vtx[] a, ref int v, float x, float y, float r, uint centro, uint borde)
        {
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * MathF.PI / 4, a1 = (k + 1) * MathF.PI / 4;
                Pon(a, v++, x, y, centro);
                Pon(a, v++, x + MathF.Cos(a0) * r, y + MathF.Sin(a0) * r, borde);
                Pon(a, v++, x + MathF.Cos(a1) * r, y + MathF.Sin(a1) * r, borde);
            }
        }
        // una cinta que va de la cabeza a la punta de la cola, llena en el medio y transparente en sus orillas
        private static void Cinta(Tarjeta.Vtx[] a, ref int v, float hx, float hy, float tx, float ty, float ox, float oy, uint cab, uint cola)
        {
            uint fuera = cab & 0x00FFFFFFu;
            Pon(a, v++, hx, hy, cab); Pon(a, v++, hx + ox, hy + oy, fuera); Pon(a, v++, tx, ty, cola);
            Pon(a, v++, hx, hy, cab); Pon(a, v++, tx, ty, cola); Pon(a, v++, hx - ox, hy - oy, fuera);
        }
        private static void Pon(Tarjeta.Vtx[] a, int i, float x, float y, uint c) { a[i].X = x; a[i].Y = y; a[i].Z = 0f; a[i].Rhw = 1f; a[i].Color = c; a[i].U = 0f; a[i].V = 0f; }
    }

#if ROCOLA_GPU
    internal sealed partial class GpuStarfield
    {
        private Tarjeta.Vtx[] cnFugazV;
        // g2350 (al sacar una fugaz): con el cielo nuevo, ninguna cae casi a plomo
        private static void RocolaOsCnFugazInclina(bool radiante, ref float vx, float vy)
        {
            if (!radiante && RocolaOsCnLz.Va && Math.Abs(vx) < .55f * Math.Abs(vy)) vx = (vx < 0 ? -.65f : .65f) * Math.Abs(vy);
        }
        // g2351 (al mandar las fugaces)
        private void RocolaOsCnFugaz(Tarjeta.Vtx[] v, int n)
        {
            if (!RocolaOsCnLz.Va) { gpu.DrawShootStreaks(v, n / 3); return; }
            if (cnFugazV == null) cnFugazV = new Tarjeta.Vtx[2 * RocolaOsCnFugazForma.Por];
            gpu.DrawShootStreaks(cnFugazV, RocolaOsCnFugazForma.Haz(v, n, cnFugazV) / 3);
        }
    }
#endif
}
