// (la 68, solo rendimiento) EL TRAMO DEL MODO BILLAR, CON MENOS VIAJES A LA MEMORIA: el A4 del bar tiene 16 KB de L1 y 1 MB de L2 para sus dos nucleos. El espectro
// de cada bloque se separaba, se le sumaba la vuelta del bajo virtual y se multiplicaba por el filtro en pasadas aparte, guardando entre una y otra cuatro arreglos de
// 32 KB (re, im, Ar, Ai) que solo servian para la siguiente, y la salida pasaba por otro (yd). Aqui es UNA pasada (Espectro) y la salida sale directa de la FFT (Sale).
// LAS MISMAS CUENTAS EN EL MISMO ORDEN PARA CADA PUNTO: bit a bit lo de antes. Solo en lo de casi siempre (dos lados, un solo filtro, sin empalme, sin cambio de
// diseno, sin la tecnica 3); lo demas va por el camino de siempre (RocolaOs.Billar2Etapa.cs). No pide memoria: usa los arreglos que el tramo ya tiene.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using V = System.Runtime.Intrinsics.Vector128<double>;

namespace Rocola
{
    internal static unsafe class RocolaOsCache68
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static V AlReves(double* p) { V v = Sse2.LoadVector128(p); return Sse2.Shuffle(v, v, 1); }

        // SEPARAR (RocolaOsBillar2Vectores.Separa) + LA VUELTA DEL BAJO VIRTUAL (Vuelve) + EL PRODUCTO, de una pasada: zr, zi (h puntos) -> pr, pi (0..h).
        // yr, yi: el espectro de M ya extendido (M puntos; null sin bajo virtual); cs: cos y sen juntos, q = k*s mod n; rel: la cuna (null: sin ella)
        internal static void Espectro(double* zr, double* zi, double* cn, double* sn, double* fil, double* yr, double* yi, int M, int s, double* cs, double* uf, double* rel, double* pr, double* pi, int h, double nf = 1.0)
        {
            bool cnf = nf != 1.0; V vnf = Vector128.Create(nf);
            int n = 2 * h; V m5 = Vector128.Create(0.5), sg = Vector128.Create(0x8000000000000000UL).AsDouble();
            {   // 0 y h: reales
                double r0 = zr[0] + zi[0], rh = zr[0] - zi[0], a0 = 0, ah = 0;
                if (yr != null)
                {
                    int qh = (int)((long)h * s % n), kh = h % M;
                    a0 = uf[0] * (yr[0] * cs[0] + yi[0] * cs[1]); ah = uf[h] * (yr[kh] * cs[2 * qh] + yi[kh] * cs[2 * qh + 1]);
                    if (cnf) { a0 *= nf; ah *= nf; }
                    pr[0] = rel != null ? r0 * fil[0] + a0 * rel[0] : r0 * fil[0] + a0; pi[0] = rel != null ? 0.0 * fil[0] + 0.0 * rel[0] : 0.0 * fil[0] + 0.0;
                    pr[h] = rel != null ? rh * fil[h] + ah * rel[h] : rh * fil[h] + ah; pi[h] = rel != null ? 0.0 * fil[h] + 0.0 * rel[h] : 0.0 * fil[h] + 0.0;
                }
                else { pr[0] = r0 * fil[0]; pi[0] = 0.0 * fil[0]; pr[h] = rh * fil[h]; pi[h] = 0.0 * fil[h]; }
            }
            int q = s; if (q >= n) q -= n;
            {   // el 1, solo
                int k = 1, j = h - 1; double akr = zr[k], aki = zi[k], bkr = zr[j], bki = -zi[j];
                double er = 0.5 * (akr + bkr), ei = 0.5 * (aki + bki), dr = 0.5 * (akr - bkr), di = 0.5 * (aki - bki), oi = -dr, c = cn[k], se = -sn[k];
                double re = er + (di * c - oi * se), im = ei + (di * se + oi * c), g = fil[k];
                if (yr != null)
                {
                    double ar = uf[k] * (yr[k] * cs[2 * q] + yi[k] * cs[2 * q + 1]), ai = uf[k] * (yi[k] * cs[2 * q] - yr[k] * cs[2 * q + 1]);
                    if (cnf) { ar *= nf; ai *= nf; }
                    pr[k] = rel != null ? re * g + ar * rel[k] : re * g + ar; pi[k] = rel != null ? im * g + ai * rel[k] : im * g + ai;
                }
                else { pr[k] = re * g; pi[k] = im * g; }
            }
            q += s; if (q >= n) q -= n;
            int km = 2;
            for (int k = 2; k < h; k += 2, km += 2)
            {
                double* qr = zr + (h - k - 1), qi = zi + (h - k - 1);
                V akr = Sse2.LoadVector128(zr + k), aki = Sse2.LoadVector128(zi + k), bkr = AlReves(qr), bki = Sse2.Xor(AlReves(qi), sg);
                V er = Sse2.Multiply(m5, Sse2.Add(akr, bkr)), ei = Sse2.Multiply(m5, Sse2.Add(aki, bki));
                V dr = Sse2.Multiply(m5, Sse2.Subtract(akr, bkr)), di = Sse2.Multiply(m5, Sse2.Subtract(aki, bki)), oi = Sse2.Xor(dr, sg);
                V c = Sse2.LoadVector128(cn + k), se = Sse2.Xor(Sse2.LoadVector128(sn + k), sg), g = Sse2.LoadVector128(fil + k);
                V re = Sse2.Multiply(Sse2.Add(er, Sse2.Subtract(Sse2.Multiply(di, c), Sse2.Multiply(oi, se))), g);
                V im = Sse2.Multiply(Sse2.Add(ei, Sse2.Add(Sse2.Multiply(di, se), Sse2.Multiply(oi, c))), g);
                if (yr != null)
                {
                    if (km >= M) km -= M;
                    int q1 = q + s; if (q1 >= n) q1 -= n;
                    V a = Sse2.LoadVector128(cs + 2 * q), b = Sse2.LoadVector128(cs + 2 * q1), co = Sse2.UnpackLow(a, b), si = Sse2.UnpackHigh(a, b);
                    q = q1 + s; if (q >= n) q -= n;
                    V vr = Sse2.LoadVector128(yr + km), vi = Sse2.LoadVector128(yi + km), f = Sse2.LoadVector128(uf + k);
                    V ar = Sse2.Multiply(f, Sse2.Add(Sse2.Multiply(vr, co), Sse2.Multiply(vi, si))), ai = Sse2.Multiply(f, Sse2.Subtract(Sse2.Multiply(vi, co), Sse2.Multiply(vr, si)));
                    if (cnf) { ar = Sse2.Multiply(ar, vnf); ai = Sse2.Multiply(ai, vnf); }
                    if (rel != null) { V w = Sse2.LoadVector128(rel + k); ar = Sse2.Multiply(ar, w); ai = Sse2.Multiply(ai, w); }
                    re = Sse2.Add(re, ar); im = Sse2.Add(im, ai);
                }
                Sse2.Store(pr + k, re); Sse2.Store(pi + k, im);
            }
        }
        // UNA BANDA DEL BAJO VIRTUAL (RocolaOsBillar2Bajo.Estado.Bloque): +k = cr*gp, ci*gp (k = 0..M/2-1); -k, en M-k = cr*gn, -ci*gn (k = 1..M/2-1); en M/2, 0. Los
        // cuatro puntos n, n+M/2, n+M/4 y n+3M/4 juntos, con sus dos primeras etapas (RocolaOsFft67.Dos), a su sitio barajado
        internal static void Banda(double* cr, double* ci, double* gp, double* gn, int* br, double* zr, double* zi, int M, double cw, double sw, double z0)
        {
            V wr = Vector128.Create(cw), wi = Vector128.Create(sw), z = Vector128.Create(z0), sg = Vector128.Create(0x8000000000000000UL).AsDouble(); int q = M / 4, h = M / 2;
            for (int n = 0; n < q; n += 2)
            {
                V g = Sse2.LoadVector128(gp + n), r0 = Sse2.Multiply(Sse2.LoadVector128(cr + n), g), m0 = Sse2.Multiply(Sse2.LoadVector128(ci + n), g);
                g = Sse2.LoadVector128(gp + n + q); V r2 = Sse2.Multiply(Sse2.LoadVector128(cr + n + q), g), m2 = Sse2.Multiply(Sse2.LoadVector128(ci + n + q), g), r1, m1;
                int k = h - n - 1;   // (M - k = n + M/2: k y k + 1, al reves)
                if (n == 0) { double g1 = gn[k]; r1 = Vector128.Create(0.0, cr[k] * g1); m1 = Vector128.Create(0.0, -ci[k] * g1); }
                else { g = Sse2.LoadVector128(gn + k); r1 = Sse2.Multiply(Sse2.LoadVector128(cr + k), g); m1 = Sse2.Multiply(Sse2.Xor(Sse2.LoadVector128(ci + k), sg), g); r1 = Sse2.Shuffle(r1, r1, 1); m1 = Sse2.Shuffle(m1, m1, 1); }
                k = q - n - 1; g = Sse2.LoadVector128(gn + k);
                V r3 = Sse2.Multiply(Sse2.LoadVector128(cr + k), g), m3 = Sse2.Multiply(Sse2.Xor(Sse2.LoadVector128(ci + k), sg), g); r3 = Sse2.Shuffle(r3, r3, 1); m3 = Sse2.Shuffle(m3, m3, 1);
                RocolaOsFft67.Cuatro(ref r0, ref m0, ref r1, ref m1, ref r2, ref m2, ref r3, ref m3, wr, wi, z);
                int j = br[n], l = br[n + 1];
                RocolaOsFft67.Deja(zr + j, zr + l, r0, r1, r2, r3); RocolaOsFft67.Deja(zi + j, zi + l, m0, m1, m2, m3);
            }
        }
        // LA SALIDA DIRECTA: los cuadros K .. K + salen de lo que salio de la FFT (y[2n] = zr[n]/h, y[2n+1] = zi[n]/h), a float y a los dos lados
        internal static void Sale(double* zr, double* zi, int h, int K, int salen, float* c)
        {
            double esc = 1.0 / h; V s = Vector128.Create(esc); int t = 0;
            for (; t < salen && ((K + t) & 1) != 0; t++) { float v = (float)(zi[(K + t) >> 1] * esc); c[2 * t] = v; c[2 * t + 1] = v; }
            double* a = zr + ((K + t) >> 1), b = zi + ((K + t) >> 1);
            for (; t + 4 <= salen; t += 4, a += 2, b += 2)
            {
                V r = Sse2.Multiply(Sse2.LoadVector128(a), s), m = Sse2.Multiply(Sse2.LoadVector128(b), s);
                Vector128<float> x = Sse2.ConvertToVector128Single(Sse2.UnpackLow(r, m)), y = Sse2.ConvertToVector128Single(Sse2.UnpackHigh(r, m));
                Sse.Store(c + 2 * t, Sse.UnpackLow(x, x)); Sse.Store(c + 2 * t + 4, Sse.UnpackLow(y, y));
            }
            for (; t < salen; t++) { int i = K + t; float v = (float)(((i & 1) == 0 ? zr[i >> 1] : zi[i >> 1]) * esc); c[2 * t] = v; c[2 * t + 1] = v; }
        }
    }
}
