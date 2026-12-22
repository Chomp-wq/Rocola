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
// como las sondas del medidor, RocolaOs.Medida.cs). Las cargas y las cuentas van en registros de 256 bits (tambien sin AVX2); los GUARDADOS van
// en dos mitades de 128 (Guarda, la 59): en el A4 (Piledriver) un guardado de 256 bits de golpe sale muy caro. No se ha medido en el A4.
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal static class RocolaOsFftVectores
    {
        // DOS ETAPAS SEGUIDAS DE UNA PASADA (la 59): 'half' y 2·half. Son las mismas mariposas con las mismas cuentas; los datos se cargan y se guardan una
        // sola vez para las dos. Con half == 1 (las dos primeras, 16 puntos a la vez, traspuestos) o half >= 4. false: no la hizo (poco largo, half == 2,
        // una sola etapa por delante o sin AVX) y quien llama va etapa por etapa.
        internal static bool UnaEnUna;   // (la prueba: etapa por etapa, como antes)
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        internal static unsafe bool DosEtapas(double[] re, double[] im, double[] cs, double[] sn, int n, int half)
        {
            if (UnaEnUna || !Avx.IsSupported || (half != 1 && half < 4)) return false;
            if ((long)half * 4 > n || re.Length < n || im.Length < n || cs.Length < 3 * half - 1 + half || sn.Length < 3 * half - 1 + half) return false;
            if (half == 1 ? (n & 15) != 0 : (n & (4 * half - 1)) != 0) return false;
            fixed (double* pr = re, pi = im, pc = cs, ps = sn)
            {
                if (half == 1)
                {
                    Vector256<double> w0r = Vector256.Create(pc[0]), w0i = Vector256.Create(ps[0]), w1r = Vector256.Create(pc[1]), w1i = Vector256.Create(ps[1]),
                        w2r = Vector256.Create(pc[2]), w2i = Vector256.Create(ps[2]);
                    for (int i = 0; i < n; i += 16)
                    {
                        double* r = pr + i, m = pi + i;
                        Vector256<double> r0 = Avx.LoadVector256(r), r1 = Avx.LoadVector256(r + 4), r2 = Avx.LoadVector256(r + 8), r3 = Avx.LoadVector256(r + 12);
                        Vector256<double> m0 = Avx.LoadVector256(m), m1 = Avx.LoadVector256(m + 4), m2 = Avx.LoadVector256(m + 8), m3 = Avx.LoadVector256(m + 12);
                        Traspone(ref r0, ref r1, ref r2, ref r3); Traspone(ref m0, ref m1, ref m2, ref m3);
                        Mariposa(ref r0, ref m0, ref r1, ref m1, w0r, w0i); Mariposa(ref r2, ref m2, ref r3, ref m3, w0r, w0i);
                        Mariposa(ref r0, ref m0, ref r2, ref m2, w1r, w1i); Mariposa(ref r1, ref m1, ref r3, ref m3, w2r, w2i);
                        Traspone(ref r0, ref r1, ref r2, ref r3); Traspone(ref m0, ref m1, ref m2, ref m3);
                        Guarda(r, r0); Guarda(r + 4, r1); Guarda(r + 8, r2); Guarda(r + 12, r3);
                        Guarda(m, m0); Guarda(m + 4, m1); Guarda(m + 8, m2); Guarda(m + 12, m3);
                    }
                    return true;
                }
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
            return true;
        }
        // cuatro dobles en dos guardados de 128 bits: los mismos bytes en el mismo sitio que Avx.Store
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static unsafe void Guarda(double* p, Vector256<double> v) { Sse2.Store(p, v.GetLower()); Sse2.Store(p + 2, v.GetUpper()); }
        // una mariposa de 4 en 4: la misma cuenta y en el mismo orden que la de una etapa
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static void Mariposa(ref Vector256<double> ar, ref Vector256<double> ai, ref Vector256<double> br, ref Vector256<double> bi, Vector256<double> wr, Vector256<double> wi)
        {
            Vector256<double> tr = Avx.Subtract(Avx.Multiply(br, wr), Avx.Multiply(bi, wi));
            Vector256<double> ti = Avx.Add(Avx.Multiply(br, wi), Avx.Multiply(bi, wr));
            br = Avx.Subtract(ar, tr); bi = Avx.Subtract(ai, ti); ar = Avx.Add(ar, tr); ai = Avx.Add(ai, ti);
        }
        // cuatro grupos de 4 puntos <-> los 4 primeros, los 4 segundos...
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static void Traspone(ref Vector256<double> a, ref Vector256<double> b, ref Vector256<double> c, ref Vector256<double> d)
        {
            Vector256<double> t0 = Avx.UnpackLow(a, b), t1 = Avx.UnpackHigh(a, b), t2 = Avx.UnpackLow(c, d), t3 = Avx.UnpackHigh(c, d);
            a = Avx.Permute2x128(t0, t2, 0x20); b = Avx.Permute2x128(t1, t3, 0x20); c = Avx.Permute2x128(t0, t2, 0x31); d = Avx.Permute2x128(t1, t3, 0x31);
        }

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
                            Guarda(rb + k, Avx.Subtract(yr, tr)); Guarda(ib + k, Avx.Subtract(yi, ti));
                            Guarda(ra + k, Avx.Add(yr, tr)); Guarda(ia + k, Avx.Add(yi, ti));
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
