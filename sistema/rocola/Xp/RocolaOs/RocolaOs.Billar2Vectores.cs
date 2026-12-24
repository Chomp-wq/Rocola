// EL TRAMO DEL MODO BILLAR, DE DOS EN DOS (la 60, 24-12-2026). La pieza que mas pesa de lo que suena en el bar (RocolaOs.Billar2Etapa.cs): por cada 86 ms, una FFT de 8 192 de
// ida y otra de vuelta, siete de 1 024 y otra mas del bajo virtual, y entre medias bucles largos que iban de uno en uno. Las mariposas ya iban con vectores (RocolaOs.FftVectores.cs);
// aqui va lo de alrededor:
//  - la barajada de la FFT (cada punto a su sitio con los bits al reves) no es ya una pasada aparte con cambios de dos en dos y una pregunta por punto: cada punto se escribe
//    en su sitio al entrar;
//  - lo de antes y despues de las mariposas, el producto por el filtro, los armonicos, la vuelta del bajo virtual a la tasa entera y la entrada y la salida: de dos en dos.
// LAS MISMAS CUENTAS EN EL MISMO ORDEN: bit a bit lo de antes (--prueba-son60 igual, --prueba-cadena-nueva hashcadena). Con las instrucciones de 128 bits (el A4 parte en dos las
// de 256). RocolaOsSonVectores.DeUno vuelve a los bucles de antes (solo pruebas).
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal static unsafe class RocolaOsBillar2Vectores
    {
        internal static bool Puede { get { return RocolaOsSonVectores.Puede; } }
        private static readonly Vector128<double> medio = Vector128.Create(0.5), signo = Vector128.Create(0x8000000000000000UL).AsDouble();
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<double> AlReves(double* p) { Vector128<double> v = Sse2.LoadVector128(p); return Sse2.Shuffle(v, v, 1); }

        // ADELANTE: antes de las mariposas, los pares (x[2n], x[2n+1]) ya barajados
        internal static void Entra(double* x, int* br, double* zr, double* zi, int h) { for (int n = 0; n < h; n++, x += 2) { int j = br[n]; zr[j] = x[0]; zi[j] = x[1]; } }
        // despues: el espectro de k = 1..h-1 (RocolaOsBillar2Fft.Adelante)
        internal static void Separa(double* zr, double* zi, double* cn, double* sn, double* re, double* im, int h)
        {
            Vector128<double> m5 = medio, sg = signo; int k = 1;
            for (; k + 1 < h; k += 2)
            {
                double* qr = zr + (h - k - 1), qi = zi + (h - k - 1);
                Vector128<double> akr = Sse2.LoadVector128(zr + k), aki = Sse2.LoadVector128(zi + k), bkr = AlReves(qr), bki = Sse2.Xor(AlReves(qi), sg);
                Vector128<double> er = Sse2.Multiply(m5, Sse2.Add(akr, bkr)), ei = Sse2.Multiply(m5, Sse2.Add(aki, bki));
                Vector128<double> dr = Sse2.Multiply(m5, Sse2.Subtract(akr, bkr)), di = Sse2.Multiply(m5, Sse2.Subtract(aki, bki)), oi = Sse2.Xor(dr, sg);
                Vector128<double> c = Sse2.LoadVector128(cn + k), s = Sse2.Xor(Sse2.LoadVector128(sn + k), sg);
                Sse2.Store(re + k, Sse2.Add(er, Sse2.Subtract(Sse2.Multiply(di, c), Sse2.Multiply(oi, s))));
                Sse2.Store(im + k, Sse2.Add(ei, Sse2.Add(Sse2.Multiply(di, s), Sse2.Multiply(oi, c))));
            }
            for (; k < h; k++)
            {
                int q = h - k;
                double akr = zr[k], aki = zi[k], bkr = zr[q], bki = -zi[q];
                double er = 0.5 * (akr + bkr), ei = 0.5 * (aki + bki), dr = 0.5 * (akr - bkr), di = 0.5 * (aki - bki), or_ = di, oi = -dr, c = cn[k], s = -sn[k];
                re[k] = er + (or_ * c - oi * s); im[k] = ei + (or_ * s + oi * c);
            }
        }
        // ATRAS: antes de las mariposas, ya barajado
        internal static void Junta(double* re, double* im, double* cn, double* sn, int* br, double* zr, double* zi, int h)
        {
            Vector128<double> m5 = medio, sg = signo;
            for (int k = 0; k < h; k += 2)
            {
                int q = h - k - 1, j0 = br[k], j1 = br[k + 1];
                Vector128<double> xr = Sse2.LoadVector128(re + k), xi = Sse2.LoadVector128(im + k), yr = AlReves(re + q), yi = Sse2.Xor(AlReves(im + q), sg);
                Vector128<double> er = Sse2.Multiply(m5, Sse2.Add(xr, yr)), ei = Sse2.Multiply(m5, Sse2.Add(xi, yi));
                Vector128<double> dr = Sse2.Multiply(m5, Sse2.Subtract(xr, yr)), di = Sse2.Multiply(m5, Sse2.Subtract(xi, yi));
                Vector128<double> c = Sse2.LoadVector128(cn + k), s = Sse2.LoadVector128(sn + k);
                Vector128<double> or_ = Sse2.Subtract(Sse2.Multiply(dr, c), Sse2.Multiply(di, s)), oi = Sse2.Add(Sse2.Multiply(dr, s), Sse2.Multiply(di, c));
                Vector128<double> r = Sse2.Subtract(er, oi), m = Sse2.Add(ei, or_);
                Sse2.StoreLow(zr + j0, r); Sse2.StoreHigh(zr + j1, r); Sse2.StoreLow(zi + j0, m); Sse2.StoreHigh(zi + j1, m);
            }
        }
        // despues: a su sitio y dividido entre h
        internal static void Sale(double* zr, double* zi, double* y, int h)
        {
            Vector128<double> s = Vector128.Create(1.0 / h);
            for (int n = 0; n < h; n += 2, y += 4)
            {
                Vector128<double> r = Sse2.Multiply(Sse2.LoadVector128(zr + n), s), m = Sse2.Multiply(Sse2.LoadVector128(zi + n), s);
                Sse2.Store(y, Sse2.UnpackLow(r, m)); Sse2.Store(y + 2, Sse2.UnpackHigh(r, m));
            }
        }

        // EL PRODUCTO por el filtro (0..n, con n par): re*h, o re*h + a, o re*h + a*rel
        internal static void Producto(double[] re, double[] h, double[] a, double[] rel, double[] sale, int n)
        {
            if (re.Length <= n || h.Length <= n || sale.Length <= n || (a != null && a.Length <= n) || (rel != null && rel.Length <= n)) throw new ArgumentOutOfRangeException(nameof(n));
            fixed (double* pr = re, ph = h, pa = a, pl = rel, ps = sale)
            {
                int k = 0;
                if (pa == null) { for (; k < n; k += 2) Sse2.Store(ps + k, Sse2.Multiply(Sse2.LoadVector128(pr + k), Sse2.LoadVector128(ph + k))); ps[n] = pr[n] * ph[n]; }
                else if (pl == null) { for (; k < n; k += 2) Sse2.Store(ps + k, Sse2.Add(Sse2.Multiply(Sse2.LoadVector128(pr + k), Sse2.LoadVector128(ph + k)), Sse2.LoadVector128(pa + k))); ps[n] = pr[n] * ph[n] + pa[n]; }
                else
                {
                    for (; k < n; k += 2) Sse2.Store(ps + k, Sse2.Add(Sse2.Multiply(Sse2.LoadVector128(pr + k), Sse2.LoadVector128(ph + k)), Sse2.Multiply(Sse2.LoadVector128(pa + k), Sse2.LoadVector128(pl + k))));
                    ps[n] = pr[n] * ph[n] + pa[n] * pl[n];
                }
            }
        }

        // LA ENTRADA: los dos lados a uno (0,5·izquierda + s·derecha); lo que no es un numero, 0. Devuelve cuantos cuadros hizo.
        internal static int Mono(float[] l, double[] w, int desde, int cuadros, double s)
        {
            if (cuadros < 2 || cuadros * 2 > l.Length || desde + cuadros > w.Length) return 0;
            int f = 0; Vector128<double> m5 = medio, vs = Vector128.Create(s), tope = Vector128.Create(double.MaxValue), sg = signo;
            fixed (float* pl = l) fixed (double* pw = &w[desde])
                for (; f + 2 <= cuadros; f += 2)
                {
                    Vector128<float> x = Sse.LoadVector128(pl + 2 * f); x = Sse.Shuffle(x, x, 0xD8);   // (izq izq der der)
                    Vector128<double> v = Sse2.Add(Sse2.Multiply(m5, Sse2.ConvertToVector128Double(x)), Sse2.Multiply(vs, Sse2.ConvertToVector128Double(Sse.MoveHighToLow(x, x))));
                    Sse2.Store(pw + f, Sse2.And(v, Sse2.CompareLessThanOrEqual(Sse2.AndNot(sg, v), tope)));
                }
            return f;
        }
        // LA SALIDA: y[desde..] a float, a los dos lados. Devuelve cuantos cuadros hizo.
        internal static int Doble(double[] y, int desde, float[] c, int cuadros)
        {
            if (cuadros < 2 || cuadros * 2 > c.Length || desde + cuadros > y.Length) return 0;
            int t = 0;
            fixed (double* py = &y[desde]) fixed (float* pc = c)
                for (; t + 2 <= cuadros; t += 2) { Vector128<float> v = Sse2.ConvertToVector128Single(Sse2.LoadVector128(py + t)); Sse.Store(pc + 2 * t, Sse.UnpackLow(v, v)); }
            return t;
        }

        // LOS ARMONICOS (RocolaOsBillar2Bajo.Armonicos) de m0 a m1: cruda += armonicos(zr/N, zi/N). Devuelve hasta donde llego.
        internal static int Armonicos(double[] zr, double[] zi, double[] cruda, int m0, int m1, double invN, bool impares)
        {
            if (m0 < 0 || m1 > zr.Length || m1 > zi.Length || m1 > cruda.Length) return m0;
            int m = m0;
            Vector128<double> inv = Vector128.Create(invN), poco = Vector128.Create(1e-60), dos = Vector128.Create(2.0);
            Vector128<double> w2 = Vector128.Create(RocolaOsBillar2Bajo.W2), w3 = Vector128.Create(RocolaOsBillar2Bajo.W3), w4 = Vector128.Create(RocolaOsBillar2Bajo.W4), w6 = Vector128.Create(RocolaOsBillar2Bajo.W6);
            fixed (double* pr = zr, pi = zi, pc = cruda)
                for (; m + 2 <= m1; m += 2)
                {
                    Vector128<double> x = Sse2.Multiply(Sse2.LoadVector128(pr + m), inv), y = Sse2.Multiply(Sse2.LoadVector128(pi + m), inv);
                    Vector128<double> a2 = Sse2.Add(Sse2.Multiply(x, x), Sse2.Multiply(y, y)), vale = Sse2.CompareGreaterThan(a2, poco);
                    Vector128<double> a = Sse2.Sqrt(a2), ux = Sse2.Divide(x, a), uy = Sse2.Divide(y, a);
                    Vector128<double> r2 = Sse2.Subtract(Sse2.Multiply(ux, ux), Sse2.Multiply(uy, uy)), i2 = Sse2.Multiply(Sse2.Multiply(dos, ux), uy);
                    Vector128<double> r3 = Sse2.Subtract(Sse2.Multiply(r2, ux), Sse2.Multiply(i2, uy)), i3 = Sse2.Add(Sse2.Multiply(r2, uy), Sse2.Multiply(i2, ux));
                    Vector128<double> r4 = Sse2.Subtract(Sse2.Multiply(r2, r2), Sse2.Multiply(i2, i2)), r6 = Sse2.Subtract(Sse2.Multiply(r3, r3), Sse2.Multiply(i3, i3));
                    Vector128<double> h = Sse2.Add(Sse2.Add(Sse2.Multiply(w2, r2), Sse2.Multiply(w4, r4)), Sse2.Multiply(w6, r6));
                    if (impares) h = Sse2.Add(h, Sse2.Multiply(w3, r3));
                    Sse2.Store(pc + m, Sse2.Add(Sse2.LoadVector128(pc + m), Sse2.And(Sse2.Multiply(a, h), vale)));
                }
            return m;
        }
        // LA VUELTA DEL BAJO VIRTUAL A LA TASA ENTERA: el espectro de M (yre, yim: 0..M/2) repetido cada M, corrido s cuadros, por uf. entR y entI: M cada uno (trabajo).
        internal static void Vuelve(double[] yre, double[] yim, double[] entR, double[] entI, int M, int s, double[] cn, double[] sn, int n, double[] uf, double[] ar, double[] ai)
        {
            int h = M / 2, ult = n / 2;
            if (entR.Length < M || entI.Length < M || cn.Length < n || sn.Length < n || uf.Length <= ult || ar.Length <= ult || ai.Length <= ult || s < 0 || s >= n) throw new ArgumentOutOfRangeException(nameof(n));
            for (int k = 0; k <= h; k++) { entR[k] = yre[k]; entI[k] = yim[k]; }
            for (int k = h + 1; k < M; k++) { entR[k] = yre[M - k]; entI[k] = -yim[M - k]; }
            fixed (double* pr = entR, pi = entI, pc = cn, ps = sn, pf = uf, qr = ar, qi = ai)
            {
                int k = 0, km = 0, q = 0;
                for (; k < ult; k += 2, km += 2)
                {
                    if (km >= M) km -= M;
                    int q1 = q + s; if (q1 >= n) q1 -= n;
                    Vector128<double> c = Sse2.LoadHigh(Sse2.LoadScalarVector128(pc + q), pc + q1), si = Sse2.LoadHigh(Sse2.LoadScalarVector128(ps + q), ps + q1);
                    q = q1 + s; if (q >= n) q -= n;
                    Vector128<double> yr = Sse2.LoadVector128(pr + km), yi = Sse2.LoadVector128(pi + km), f = Sse2.LoadVector128(pf + k);
                    Sse2.Store(qr + k, Sse2.Multiply(f, Sse2.Add(Sse2.Multiply(yr, c), Sse2.Multiply(yi, si))));
                    Sse2.Store(qi + k, Sse2.Multiply(f, Sse2.Subtract(Sse2.Multiply(yi, c), Sse2.Multiply(yr, si))));
                }
                if (km >= M) km -= M;
                { double yr = pr[km], yi = pi[km], c = pc[q], si = ps[q], f = pf[k]; qr[k] = f * (yr * c + yi * si); qi[k] = f * (yi * c - yr * si); }
            }
        }
    }
}
