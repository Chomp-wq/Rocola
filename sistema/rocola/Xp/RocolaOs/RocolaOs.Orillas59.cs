// (la 59, textos_59; cliente-diseno-12) LAS ORILLAS SUAVES: el nombre que no cabe y se desliza ya no se corta de tajo a media
// letra; sus ultimos 20 px se van a transparente (a la izquierda solo cuando ya avanzo, para que empiece entero).
using System;

namespace Rocola
{
#if ROCOLA_GPU
    internal sealed partial class GpuPanel
    {
        private const float RocolaOsOrilla = 20f;
        private readonly Tarjeta.Vtx[] rocolaOsOrillaV = new Tarjeta.Vtx[18];

        // g1949 (TextoMovilGpu.cs). q = el trozo ya armado (de la izquierda a la derecha); caja = x, ancho; off = cuanto avanzo de exceso.
        // true = ya quedo pintado (partido en hasta tres tiras, en una sola llamada); false = que se pinte como siempre.
        private bool RocolaOsCintaSuave(IntPtr tex, Tarjeta.Vtx[] q, float x, float ancho, float off, float exceso)
        {
            if (!RocolaOsVista59.Orillas || !(exceso > .5f)) return false;
            float a = q[0].X, b = a, ua = q[0].U, ub = ua, arriba = q[0].Y, abajo = arriba, va = q[0].V, vb = va;
            for (int i = 1; i < 6; i++)
            {
                if (q[i].X < a) { a = q[i].X; ua = q[i].U; }
                if (q[i].X > b) { b = q[i].X; ub = q[i].U; }
                if (q[i].Y < arriba) { arriba = q[i].Y; va = q[i].V; }
                if (q[i].Y > abajo) { abajo = q[i].Y; vb = q[i].V; }
            }
            if (!(b > a)) return false;
            float f = Math.Min(RocolaOsOrilla, ancho * .12f);
            bool izq = off > .5f, der = off < exceso - .5f;
            uint color = q[0].Color, alfa = color >> 24;
            int n = 0;
            float desde = a;
            for (int t = 0; t < 3 && desde < b; t++)
            {
                float corte = t == 0 ? x + f : t == 1 ? x + ancho - f : b;
                float hasta = Math.Min(b, corte);
                if (!(hasta > desde)) continue;
                uint c0 = RocolaOsOrillaColor(color, alfa, desde - x, ancho, f, izq, der), c1 = RocolaOsOrillaColor(color, alfa, hasta - x, ancho, f, izq, der);
                float u0 = ua + (ub - ua) * (desde - a) / (b - a), u1 = ua + (ub - ua) * (hasta - a) / (b - a);
                SetV(ref rocolaOsOrillaV[n + 0], desde, arriba, u0, va); SetV(ref rocolaOsOrillaV[n + 1], hasta, arriba, u1, va);
                SetV(ref rocolaOsOrillaV[n + 2], hasta, abajo, u1, vb); SetV(ref rocolaOsOrillaV[n + 3], desde, arriba, u0, va);
                SetV(ref rocolaOsOrillaV[n + 4], hasta, abajo, u1, vb); SetV(ref rocolaOsOrillaV[n + 5], desde, abajo, u0, vb);
                rocolaOsOrillaV[n + 0].Color = rocolaOsOrillaV[n + 3].Color = rocolaOsOrillaV[n + 5].Color = c0;
                rocolaOsOrillaV[n + 1].Color = rocolaOsOrillaV[n + 2].Color = rocolaOsOrillaV[n + 4].Color = c1;
                n += 6; desde = hasta;
            }
            if (n == 0) return false;
            stars.DrawTexturedBatch(tex, rocolaOsOrillaV, n / 3);
            return true;
        }
        private static uint RocolaOsOrillaColor(uint color, uint alfa, float p, float ancho, float f, bool izq, bool der)
        {
            float k = 1f;
            if (izq) k = Math.Min(k, p / f);
            if (der) k = Math.Min(k, (ancho - p) / f);
            return ((uint)(alfa * Math.Max(0f, Math.Min(1f, k))) << 24) | (color & 0xFFFFFFu);
        }
    }
#endif
}
