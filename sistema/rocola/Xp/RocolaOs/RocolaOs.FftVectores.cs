// ROCOLA OS (la 55, encargo PH; HUECOS2 de la revision R2): LAS MARIPOSAS DE BASE 2 CON VECTORES, para las dos FFT complejas de la cadena nueva:
// la de la medida y de los graves al centro de la A (RocolaOsFft.Hace, RocolaOs.Medida.cs) y la del billar (RocolaOsBillar2Fft.Compleja: el FIR
// de la B por solapamiento y su bajo virtual por bandas, RocolaOs.Billar2Fft.cs). Las dos corren AL MEDIR y AL TOCAR (la A siempre, la B con el
// modo billar): lo que sale tiene que ser EL MISMO, BIT A BIT, que con la escalar de siempre.
//
// UNA ETAPA: 'half' mariposas por grupo, los grupos de 2·half puntos uno tras otro, y los giros de la etapa contiguos desde half - 1 (los mismos
// arreglos de siempre: RocolaOsFft.PlanDe y RocolaOsBillar2Fft.Tablas, 30-11-2026). Con half >= 4, cuatro mariposas a la vez (AVX: cuatro dobles);
// con half == 2, dos (SSE2); con half == 1 (la primera etapa), la escalar de siempre. Cada carril hace EXACTAMENTE las cuentas de la escalar y en
// el mismo orden: tr = rb·wr - mb·wi, ti = rb·wi + mb·wr, abajo = arriba - t, arriba = arriba + t. Son operaciones de IEEE 754 carril por carril
// (redondeo al par mas cercano, con desnormales, ceros con signo e infinitos como la escalar) y SIN FMA: .NET nunca junta una multiplicacion y una
// suma por su cuenta (solo con FusedMultiplyAdd, que aqui no se usa), y el A4 ni siquiera la tiene (el programa va con «x86-64-v2,avx»). Las
// mariposas de un grupo no se tocan entre si (cada una lee y escribe sus dos puntos): hacerlas de cuatro en cuatro no cambia nada.
// Avx.IsSupported y NO Vector256.IsHardwareAccelerated: esa pide AVX2, que no tienen ni el A4 ni el A10 (con ella el bar iria por la escalar;
// como las sondas del medidor, RocolaOs.Medida.cs). Las cargas y los guardados son los de AVX y SSE2 (Avx.LoadVector256, Sse2.Store...): sin
// AVX2 tambien van en los registros de 256 bits.
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal static class RocolaOsFftVectores
    {
        // UNA ETAPA de una FFT de n puntos (re, im de n o mas; cs, sn los giros contiguos): true si la hizo; false si le toca a la escalar (half == 1,
        // un procesador sin AVX ni SSE2, o arreglos mas cortos de lo debido: la escalar lanza como siempre)
        // (AggressiveOptimization: con JIT, optimizada desde la primera llamada; cada llamada es una etapa entera y con la de las pruebas -sin NativeAOT- la
        // version sin optimizar de los primeros cientos de llamadas costaba mas que la escalar. NativeAOT, la de la rocola, siempre va optimizada)
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        internal static unsafe bool Etapa(double[] re, double[] im, double[] cs, double[] sn, int n, int half)
        {
            if (half < 2) return false;
            int o = half - 1, size = half << 1;
            if (re.Length < n || im.Length < n || cs.Length < o + half || sn.Length < o + half || (n & (size - 1)) != 0) return false;
            if (half >= 4 && Avx.IsSupported)
            {
                fixed (double* pr = re, pi = im, pc = cs, ps = sn)
                {
                    double* wc = pc + o, ws = ps + o;
                    for (int i = 0; i < n; i += size)
                    {
                        double* ra = pr + i, ia = pi + i, rb = ra + half, ib = ia + half;   // (arriba: j; abajo: j + half)
                        for (int k = 0; k < half; k += 4)
                        {
                            Vector256<double> wr = Avx.LoadVector256(wc + k), wi = Avx.LoadVector256(ws + k);
                            Vector256<double> xr = Avx.LoadVector256(rb + k), xi = Avx.LoadVector256(ib + k);
                            Vector256<double> tr = Avx.Subtract(Avx.Multiply(xr, wr), Avx.Multiply(xi, wi));
                            Vector256<double> ti = Avx.Add(Avx.Multiply(xr, wi), Avx.Multiply(xi, wr));
                            Vector256<double> yr = Avx.LoadVector256(ra + k), yi = Avx.LoadVector256(ia + k);
                            Avx.Store(rb + k, Avx.Subtract(yr, tr)); Avx.Store(ib + k, Avx.Subtract(yi, ti));
                            Avx.Store(ra + k, Avx.Add(yr, tr)); Avx.Store(ia + k, Avx.Add(yi, ti));
                        }
                    }
                }
                return true;
            }
            if (half == 2 && Sse2.IsSupported)
            {
                fixed (double* pr = re, pi = im, pc = cs, ps = sn)
                {
                    Vector128<double> wr = Sse2.LoadVector128(pc + o), wi = Sse2.LoadVector128(ps + o);
                    for (int i = 0; i < n; i += 4)
                    {
                        double* ra = pr + i, ia = pi + i, rb = ra + 2, ib = ia + 2;
                        Vector128<double> xr = Sse2.LoadVector128(rb), xi = Sse2.LoadVector128(ib);
                        Vector128<double> tr = Sse2.Subtract(Sse2.Multiply(xr, wr), Sse2.Multiply(xi, wi));
                        Vector128<double> ti = Sse2.Add(Sse2.Multiply(xr, wi), Sse2.Multiply(xi, wr));
                        Vector128<double> yr = Sse2.LoadVector128(ra), yi = Sse2.LoadVector128(ia);
                        Sse2.Store(rb, Sse2.Subtract(yr, tr)); Sse2.Store(ib, Sse2.Subtract(yi, ti));
                        Sse2.Store(ra, Sse2.Add(yr, tr)); Sse2.Store(ia, Sse2.Add(yi, ti));
                    }
                }
                return true;
            }
            return false;
        }
    }
}
