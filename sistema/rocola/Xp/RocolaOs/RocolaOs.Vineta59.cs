// (la 59, DIB-1) LA VINETA DE DOS EN DOS. La misma cuenta que el bucle de XP en Vinetea (Codigo/PerformanceGpu.cs), color por color
// (c * k + 128) >> 8, pero los ocho canales de dos vertices a la vez (SSE4.1, que el A4 tiene). El alfa va por 256, o sea que no cambia.
// Sale byte a byte igual (`rocola-xp --prueba-vineta59`).
using System;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal sealed partial class DispositivoTarjeta
    {
        internal static bool VinetaDeUnoEnUno;   // (la prueba: el bucle de XP)

        // o[0..n) ya es la copia; false = que lo haga el bucle de XP
        private static unsafe bool RocolaOsVinetaDeDos(Tarjeta.Vtx[] o, int n, int[] tab, int lado, float ex, float ey)
        {
            if (VinetaDeUnoEnUno || !Sse41.IsSupported || n > o.Length || tab.Length < (lado + 1) * (lado + 1)) return false;
            fixed (Tarjeta.Vtx* p = o)
            fixed (int* t = tab)
            {
                Vector128<ushort> medio = Vector128.Create((ushort)128);
                Vector128<float> mitad = Vector128.Create(0.5f), escala = Vector128.Create(ex, ey, ex, ey), cero = Vector128<float>.Zero, tope = Vector128.Create((float)lado);
                Vector128<int> por = Vector128.Create(1, lado + 1, 1, lado + 1);
                int i = 0;
                for (; i + 1 < n; i += 2)
                {
                    Tarjeta.Vtx* a = p + i, b = a + 1;
                    // los dos indices a la vez: (x, y) de a y de b; recortar en decimales da lo mismo que recortar el entero
                    Vector128<float> xy = Vector128.Create(*(double*)a, *(double*)b).AsSingle();
                    xy = Sse.Multiply(Sse.Add(xy, mitad), escala);
                    Vector128<int> j = Sse2.ConvertToVector128Int32WithTruncation(Sse.Min(Sse.Max(xy, cero), tope));
                    Vector128<int> cual = Sse41.MultiplyLow(j, por);   // (ix, iy * ancho)
                    cual = Sse2.Add(cual, Sse2.Shuffle(cual, 0xB1));
                    int ka = t[cual.GetElement(0)], kb = t[cual.GetElement(2)];
                    if (ka >= 256 && kb >= 256) continue;   // el centro: la vineta no hace nada
                    ushort x = (ushort)Math.Min(ka, 256), y = (ushort)Math.Min(kb, 256);
                    Vector128<byte> dos = Vector128.Create(a->Color, b->Color, 0u, 0u).AsByte();
                    Vector128<ushort> c = Sse41.ConvertToVector128Int16(dos).AsUInt16();
                    Vector128<ushort> k = Vector128.Create(x, x, x, (ushort)256, y, y, y, (ushort)256);
                    c = Sse2.ShiftRightLogical(Sse2.Add(Sse2.MultiplyLow(c, k), medio), 8);   // 255 * 256 + 128 cabe en 16 bits
                    Vector128<uint> r = Sse2.PackUnsignedSaturate(c.AsInt16(), c.AsInt16()).AsUInt32();
                    a->Color = r.GetElement(0); b->Color = r.GetElement(1);
                }
                if (i < n)
                {
                    Tarjeta.Vtx* a = p + i;
                    int k = RocolaOsVinetaK(a, t, lado, ex, ey);
                    if (k < 256)
                    {
                        uint c = a->Color, kk = (uint)k;
                        a->Color = (c & 0xFF000000u) | ((((c >> 16) & 255u) * kk + 128u) >> 8 << 16)
                                 | ((((c >> 8) & 255u) * kk + 128u) >> 8 << 8) | (((c & 255u) * kk + 128u) >> 8);
                    }
                }
            }
            return true;
        }

        private static unsafe int RocolaOsVinetaK(Tarjeta.Vtx* v, int* tab, int lado, float ex, float ey)
        {
            int ix = (int)((v->X + 0.5f) * ex), iy = (int)((v->Y + 0.5f) * ey);
            if (ix < 0) ix = 0; else if (ix > lado) ix = lado;
            if (iy < 0) iy = 0; else if (iy > lado) iy = lado;
            return tab[iy * (lado + 1) + ix];
        }
    }
}
