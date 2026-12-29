// (la 67) LA MALLA DE LOS ADORNOS, con las dos coordenadas de cada punto a la vez: los mismos numeros, bit por bit, que punto por punto (lo compara --prueba-cielo67)
using System;
using System.Runtime.Intrinsics;

namespace Rocola
{
    internal static class RocolaOsF6Malla
    {
        // LA MALLA DE UN TRAMO DE ADORNOS (RocolaOsF6Vista.Cierra): x*k - .5, y*k - .5 y el color de R, G, B, A a B, G, R, A con la transparencia del tramo
        internal static unsafe void Malla(RocolaOsF6Vtx[] v, int nV, float k, uint m)
        {
            Vector128<float> vk = Vector128.Create(k), me = Vector128.Create(.5f);
            fixed (RocolaOsF6Vtx* p0 = v)
                for (RocolaOsF6Vtx* q = p0, fin = p0 + nV; q < fin; q++)
                {
                    *(ulong*)q = (Vector128.CreateScalarUnsafe(*(ulong*)q).AsSingle() * vk - me).AsUInt64().ToScalar();
                    uint c = q->C;
                    if (m >= 256) q->C = (c & 0xFF00FF00u) | ((c >> 16) & 0xFFu) | ((c & 0xFFu) << 16);
                    else { uint rb = ((c & 0x00FF00FFu) * m >> 8) & 0x00FF00FFu, ga = (((c >> 8) & 0x00FF00FFu) * m >> 8) & 0x00FF00FFu; q->C = rb >> 16 | rb << 16 | ga << 8; }
                }
        }
        // los triangulos que no se ven, fuera (RocolaOsF6Vista.Poda), con las dos coordenadas a la vez
        internal static unsafe int Poda(RocolaOsF6Vtx[] v, ushort[] idx, int nI, float w, float h, float gx0, float gy0, float gx1, float gy1)
        {
            int n = 0, nv = v.Length; bool guia = gx1 > gx0;
            Vector128<float> tope = Vector128.Create(w, h, float.PositiveInfinity, float.PositiveInfinity), g0 = Vector128.Create(gx0, gy0, 0, 0), g1 = Vector128.Create(gx1, gy1, 0, 0), cero = Vector128<float>.Zero;
            if (nI > idx.Length) throw new ArgumentOutOfRangeException(nameof(nI));
            fixed (RocolaOsF6Vtx* p = v) fixed (ushort* ix = idx)
                for (int i = 0; i + 2 < nI; i += 3)
                {
                    ushort ia = ix[i], ib = ix[i + 1], ic = ix[i + 2]; if (ia >= nv || ib >= nv || ic >= nv) throw new IndexOutOfRangeException();
                    Vector128<float> a = Vector128.CreateScalarUnsafe(*(ulong*)(p + ia)).AsSingle(), b = Vector128.CreateScalarUnsafe(*(ulong*)(p + ib)).AsSingle(), c = Vector128.CreateScalarUnsafe(*(ulong*)(p + ic)).AsSingle();
                    Vector128<float> mn = Vector128.MinNative(a, Vector128.MinNative(b, c)), mx = Vector128.MaxNative(a, Vector128.MaxNative(b, c));
                    if (((Vector128.LessThan(mx, cero) | Vector128.GreaterThan(mn, tope)).ExtractMostSignificantBits() & 3) != 0) continue;
                    if (guia && ((Vector128.GreaterThanOrEqual(mn, g0) & Vector128.LessThanOrEqual(mx, g1)).ExtractMostSignificantBits() & 3) == 3) continue;
                    if (n != i) { ix[n] = ia; ix[n + 1] = ib; ix[n + 2] = ic; }
                    n += 3;
                }
            return n;
        }
    }
}
