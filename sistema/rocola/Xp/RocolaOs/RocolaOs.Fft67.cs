// (la 67, solo rendimiento) LA FFT CON LAS DOS PRIMERAS ETAPAS AL BARAJAR, con vectores de 128 (sin los cruces de 256, que en el A4 cuestan 8 pasos), y las
// de en medio por trozos que caben en la memoria de 16 KB de su procesador. Son las mismas mariposas con las mismas cuentas, BIT A BIT tambien con ceros
// con signo e infinitos: con el giro 1 no se multiplica por 1 (x*1 es x) pero SI por el cero del giro. (--prueba-vec59, hashcadena, tecnicas-huella)
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using V = System.Runtime.Intrinsics.Vector128<double>;

namespace Rocola
{
    internal static unsafe class RocolaOsFft67
    {
        // con 64 puntos o mas y AVX (RocolaOsFftVectores.UnaEnUna, la prueba: etapa por etapa, como antes)
        internal static bool Puede(int n) { return n >= 64 && Avx.IsSupported && !RocolaOsFftVectores.UnaEnUna; }
        // las dos primeras etapas de cuatro puntos ya barajados (x0..x3), dos grupos a la vez; w = el giro de la segunda mariposa de la segunda etapa
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Cuatro(ref V r0, ref V m0, ref V r1, ref V m1, ref V r2, ref V m2, ref V r3, ref V m3, V wr, V wi, V z)
        {
            Uno1(ref r0, ref m0, ref r1, ref m1, z); Uno1(ref r2, ref m2, ref r3, ref m3, z); Uno1(ref r0, ref m0, ref r2, ref m2, z);
            V tr = Sse2.Subtract(Sse2.Multiply(r3, wr), Sse2.Multiply(m3, wi)), ti = Sse2.Add(Sse2.Multiply(r3, wi), Sse2.Multiply(m3, wr));
            r3 = Sse2.Subtract(r1, tr); m3 = Sse2.Subtract(m1, ti); r1 = Sse2.Add(r1, tr); m1 = Sse2.Add(m1, ti);
        }
        // la mariposa del giro (1, z) con z = 0 o -0: x*1 no se hace, x*z SI (el signo de los ceros y los infinitos, como siempre)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Uno1(ref V ar, ref V ai, ref V br, ref V bi, V z)
        {
            V tr = Sse2.Subtract(br, Sse2.Multiply(bi, z)), ti = Sse2.Add(Sse2.Multiply(br, z), bi);
            br = Sse2.Subtract(ar, tr); bi = Sse2.Subtract(ai, ti); ar = Sse2.Add(ar, tr); ai = Sse2.Add(ai, ti);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Deja(double* p, double* q, V r0, V r1, V r2, V r3)
        {
            Sse2.Store(p, Sse2.UnpackLow(r0, r1)); Sse2.Store(p + 2, Sse2.UnpackLow(r2, r3)); Sse2.Store(q, Sse2.UnpackHigh(r0, r1)); Sse2.Store(q + 2, Sse2.UnpackHigh(r2, r3));
        }
        // ya barajados y en su sitio
        internal static void Dos(double* zr, double* zi, int h, double[] cs, double[] sn)
        {
            V wr = Vector128.Create(cs[2]), wi = Vector128.Create(sn[2]), z = Vector128.Create(sn[0]);
            for (int i = 0; i < h; i += 8)
            {
                double* r = zr + i, m = zi + i;
                V a = Sse2.LoadVector128(r), b = Sse2.LoadVector128(r + 2), c = Sse2.LoadVector128(r + 4), d = Sse2.LoadVector128(r + 6);
                V r0 = Sse2.UnpackLow(a, c), r1 = Sse2.UnpackHigh(a, c), r2 = Sse2.UnpackLow(b, d), r3 = Sse2.UnpackHigh(b, d);
                a = Sse2.LoadVector128(m); b = Sse2.LoadVector128(m + 2); c = Sse2.LoadVector128(m + 4); d = Sse2.LoadVector128(m + 6);
                V m0 = Sse2.UnpackLow(a, c), m1 = Sse2.UnpackHigh(a, c), m2 = Sse2.UnpackLow(b, d), m3 = Sse2.UnpackHigh(b, d);
                Cuatro(ref r0, ref m0, ref r1, ref m1, ref r2, ref m2, ref r3, ref m3, wr, wi, z);
                Deja(r, r + 4, r0, r1, r2, r3); Deja(m, m + 4, m0, m1, m2, m3);
            }
        }
        // la entrada real (los pares x[2n], x[2n+1]): el sitio j = br[n] (n menor que h/4) lleva n, y los tres siguientes n + h/2, n + h/4 y n + 3h/4
        internal static void EntraDos(double* x, int* br, double* zr, double* zi, int h, double[] cs, double[] sn)
        {
            V wr = Vector128.Create(cs[2]), wi = Vector128.Create(sn[2]), z = Vector128.Create(sn[0]);
            int q = h / 4; double* x1 = x + 4 * q, x2 = x + 2 * q, x3 = x + 6 * q;
            for (int n = 0; n < q; n += 2)
            {
                V a = Sse2.LoadVector128(x + 2 * n), b = Sse2.LoadVector128(x + 2 * n + 2); V r0 = Sse2.UnpackLow(a, b), m0 = Sse2.UnpackHigh(a, b);
                a = Sse2.LoadVector128(x1 + 2 * n); b = Sse2.LoadVector128(x1 + 2 * n + 2); V r1 = Sse2.UnpackLow(a, b), m1 = Sse2.UnpackHigh(a, b);
                a = Sse2.LoadVector128(x2 + 2 * n); b = Sse2.LoadVector128(x2 + 2 * n + 2); V r2 = Sse2.UnpackLow(a, b), m2 = Sse2.UnpackHigh(a, b);
                a = Sse2.LoadVector128(x3 + 2 * n); b = Sse2.LoadVector128(x3 + 2 * n + 2); V r3 = Sse2.UnpackLow(a, b), m3 = Sse2.UnpackHigh(a, b);
                Cuatro(ref r0, ref m0, ref r1, ref m1, ref r2, ref m2, ref r3, ref m3, wr, wi, z);
                int j = br[n], k = br[n + 1];
                Deja(zr + j, zr + k, r0, r1, r2, r3); Deja(zi + j, zi + k, m0, m1, m2, m3);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static V AlReves(double* p) { V v = Sse2.LoadVector128(p); return Sse2.Shuffle(v, v, 1); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Uno(double* re, double* im, double* cn, double* sn, int k, int h, V m5, V sg, out V r, out V m)
        {   // (lo mismo que RocolaOsBillar2Vectores.Junta)
            int q = h - k - 1;
            V xr = Sse2.LoadVector128(re + k), xi = Sse2.LoadVector128(im + k), yr = AlReves(re + q), yi = Sse2.Xor(AlReves(im + q), sg);
            V er = Sse2.Multiply(m5, Sse2.Add(xr, yr)), ei = Sse2.Multiply(m5, Sse2.Add(xi, yi));
            V dr = Sse2.Multiply(m5, Sse2.Subtract(xr, yr)), di = Sse2.Multiply(m5, Sse2.Subtract(xi, yi));
            V c = Sse2.LoadVector128(cn + k), s = Sse2.LoadVector128(sn + k);
            V or_ = Sse2.Subtract(Sse2.Multiply(dr, c), Sse2.Multiply(di, s)), oi = Sse2.Add(Sse2.Multiply(dr, s), Sse2.Multiply(di, c));
            r = Sse2.Subtract(er, oi); m = Sse2.Add(ei, or_);
        }
        internal static void JuntaDos(double* re, double* im, double* cn, double* sn, int* br, double* zr, double* zi, int h, double[] cs, double[] se)
        {
            V m5 = Vector128.Create(0.5), sg = Vector128.Create(0x8000000000000000UL).AsDouble(), wr = Vector128.Create(cs[2]), wi = Vector128.Create(se[2]), z = Vector128.Create(se[0]);
            int q = h / 4;
            for (int n = 0; n < q; n += 2)
            {
                V r0, r1, r2, r3, m0, m1, m2, m3;
                Uno(re, im, cn, sn, n, h, m5, sg, out r0, out m0); Uno(re, im, cn, sn, n + 2 * q, h, m5, sg, out r1, out m1);
                Uno(re, im, cn, sn, n + q, h, m5, sg, out r2, out m2); Uno(re, im, cn, sn, n + 3 * q, h, m5, sg, out r3, out m3);
                Cuatro(ref r0, ref m0, ref r1, ref m1, ref r2, ref m2, ref r3, ref m3, wr, wi, z);
                int j = br[n], k = br[n + 1];
                Deja(zr + j, zr + k, r0, r1, r2, r3); Deja(zi + j, zi + k, m0, m1, m2, m3);
            }
        }
        // las demas etapas, de dos en dos: primero cada trozo de 256 puntos entero (4 KB), despues las grandes
        internal static void Resto(double* pr, double* pi, double[] cs, double[] sn, int n)
        {
            fixed (double* pc = cs, ps = sn)
            {
                int trozo = Math.Min(256, n), half = 4;
                for (int i = 0; i < n; i += trozo)
                    for (half = 4; 4 * half <= trozo; half <<= 2) Par(pr + i, pi + i, pc, ps, trozo, half);
                for (; 4 * half <= n; half <<= 2) Par(pr, pi, pc, ps, n, half);
                if (2 * half <= n) Sola(pr, pi, pc + half - 1, ps + half - 1, half);   // (la ultima, si son impares)
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Guarda(double* p, Vector256<double> v) { Sse2.Store(p, v.GetLower()); Sse2.Store(p + 2, v.GetUpper()); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Mariposa(ref Vector256<double> ar, ref Vector256<double> ai, ref Vector256<double> br, ref Vector256<double> bi, Vector256<double> wr, Vector256<double> wi)
        {
            Vector256<double> tr = Avx.Subtract(Avx.Multiply(br, wr), Avx.Multiply(bi, wi)), ti = Avx.Add(Avx.Multiply(br, wi), Avx.Multiply(bi, wr));
            br = Avx.Subtract(ar, tr); bi = Avx.Subtract(ai, ti); ar = Avx.Add(ar, tr); ai = Avx.Add(ai, ti);
        }
        private static void Par(double* pr, double* pi, double* pc, double* ps, int n, int half)
        {
            double* c1 = pc + half - 1, s1 = ps + half - 1, c2 = pc + 2 * half - 1, s2 = ps + 2 * half - 1;
            for (int i = 0; i < n; i += 4 * half)
            {
                double* r = pr + i, m = pi + i;
                for (int k = 0; k < half; k += 4)
                {
                    Vector256<double> wr = Avx.LoadVector256(c1 + k), wi = Avx.LoadVector256(s1 + k);
                    Vector256<double> r0 = Avx.LoadVector256(r + k), r1 = Avx.LoadVector256(r + half + k), r2 = Avx.LoadVector256(r + 2 * half + k), r3 = Avx.LoadVector256(r + 3 * half + k);
                    Vector256<double> m0 = Avx.LoadVector256(m + k), m1 = Avx.LoadVector256(m + half + k), m2 = Avx.LoadVector256(m + 2 * half + k), m3 = Avx.LoadVector256(m + 3 * half + k);
                    Mariposa(ref r0, ref m0, ref r1, ref m1, wr, wi); Mariposa(ref r2, ref m2, ref r3, ref m3, wr, wi);
                    Mariposa(ref r0, ref m0, ref r2, ref m2, Avx.LoadVector256(c2 + k), Avx.LoadVector256(s2 + k));
                    Mariposa(ref r1, ref m1, ref r3, ref m3, Avx.LoadVector256(c2 + half + k), Avx.LoadVector256(s2 + half + k));
                    Guarda(r + k, r0); Guarda(r + half + k, r1); Guarda(r + 2 * half + k, r2); Guarda(r + 3 * half + k, r3);
                    Guarda(m + k, m0); Guarda(m + half + k, m1); Guarda(m + 2 * half + k, m2); Guarda(m + 3 * half + k, m3);
                }
            }
        }
        private static void Sola(double* r, double* m, double* c, double* s, int half)
        {
            for (int k = 0; k < half; k += 4)
            {
                Vector256<double> ar = Avx.LoadVector256(r + k), ai = Avx.LoadVector256(m + k), br = Avx.LoadVector256(r + half + k), bi = Avx.LoadVector256(m + half + k);
                Mariposa(ref ar, ref ai, ref br, ref bi, Avx.LoadVector256(c + k), Avx.LoadVector256(s + k));
                Guarda(r + k, ar); Guarda(m + k, ai); Guarda(r + half + k, br); Guarda(m + half + k, bi);
            }
        }
    }
}
