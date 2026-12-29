// ROCOLA OS (la cadena nueva del billar, B; CADENA_NUEVA.md §3 y §1.5, CADENA_NUEVA_B.md §4): EL BAJO VIRTUAL POR BANDAS (billar_bajo_virtual=,
// ENCENDIDO de fabrica en la B por la decision del dueno del 28-11-2026: «la cadena nueva es la unica [...] el bajo virtual por bandas
// encendido en la B»). Las bocinas del billar no dan lo de debajo de su paso alto; el oido reconstruye un bajo que no suena si oye sus armonicos
// (la «fundamental ausente»). Aqui se hacen esos armonicos SIN NADA QUE SIGA A LA SENAL: ni envolvente que mande una ganancia, ni detector, ni
// tiempos de ataque o caida. Lo que salga escala exactamente como lo que entra (homogeneo de grado 1): NO mueve el nivel.
//
// POR QUE POR BANDAS (la revision del 28-11-2026, mejoras-audio/revision/s3_bajo.py, s3c_impares.py): el de antes era |x| de TODO el grave
// junto. Con un bajo de 41,2 Hz y un bombo de 55 Hz, |x| de la suma sacaba lo mas fuerte en 95,9 Hz = 41,2 + 55 (una nota que no esta: 7,2 dB
// mas energia en la intermodulacion que en los armonicos) y, como |x| solo da armonicos PARES (2f, 4f, 6f), el oido armaba con ellos una nota
// UNA OCTAVA ARRIBA. Ahora:
//   (1) LAS BANDAS: lo que el paso alto quita (la fuente: 1 - |paso alto|, sin lo de debajo de 25 Hz) se parte en bandas de 1/3 de octava con
//       orillas en las nominales (25, 31,5, 40, 50, 63, 80, 100, 125 Hz... hasta el paso alto; la de abajo y la de arriba abiertas) que suman
//       la fuente entera (orillas de coseno de +-0,15 octavas: suman 1 exacto). Cada banda tiene una sola nota casi siempre: los armonicos de
//       una no se mezclan con los de la otra.
//   (2) LA SENAL ANALITICA DE CADA BANDA, z = x + j·H(x) (H: la transformada de Hilbert), sale de la MISMA FFT del bloque del tramo (cada
//       banda es un FIR complejo de fase cero, de +-Kb coeficientes, dentro de lo que el tramo ya lee por delante) y se calcula a 1/8 de la tasa
//       (5,5 kHz): basta (lo que sale es grave) y cuesta poco.
//   (3) LOS ARMONICOS EXACTOS: con u = z/|z| (la fase de la banda) y A = |z| (su amplitud), el armonico n es A·Re(u^n) = A·cos(n·fase): el
//       polinomio de Chebyshev de grado n de la banda normalizada por su envolvente (Re(z^3)/|z|^2 es el 3.o; Oo, Gan y Hawksford, JAES 2011:
//       la no linealidad ideal para el bajo virtual no es simetrica par). Para una nota sola es EXACTAMENTE su armonico, sin nada mas: sin
//       continua, sin envolvente, sin la serie infinita de |x| (sin aliasing). Homogeneo de grado 1: con a·z, u no cambia y A pasa a a·A.
//       Dos modos (billar_bajo_virtual_modo=):
//         «impares» (DE FABRICA): 2.o, 3.o, 4.o y 6.o (1, 0,6, -0,2 y 3/35): la serie de |x| de una nota mas el 3.o. Con el 2.o, el 3.o y el
//                   4.o seguidos el oido arma la FUNDAMENTAL (la nota que se toco), no una octava arriba.
//         «pares»:  2.o, 4.o y 6.o con las alturas de |x| (1, -0,2, 3/35): lo mismo que |x| de cada banda con una nota, sin su continua, sin lo de
//                   arriba del 6.o (que el paso bajo de despues quita casi entero) y sin aliasing. La octava de arriba (como el de antes).
//   (4) DESPUES, A LA TASA BAJA: la suma de las bandas por un paso alto Butterworth de 4.o orden en el corte de las bocinas (los armonicos que
//       caerian debajo de donde suenan) y un paso bajo de 2.o en 4 veces el corte (320 Hz con 80: lo que se oye como bajo y no como zumbido).
//   (5) DE VUELTA A LA TASA ENTERA SIN COSTO: lo de la tasa baja (con ceros entre muestra y muestra) por un paso bajo de fase cero de +-Ku
//       coeficientes (pasa hasta 1/4 de la tasa baja, quita desde 0,7: las imagenes), sumado al espectro del bloque ANTES de su FFT inversa (la
//       misma que hace el paso alto y la curva): no hay otra inversa ni nada por muestra a 44,1 kHz.
// LA MEZCLA (billar_bajo_virtual_db=, -10 de fabrica, de -14 a -6): donde queda el 2.o armonico de una nota de la fuente frente a esa nota
// (antes de los filtros de despues).
//
// EL DISCO CONTINUO, IGUAL DE EXACTO QUE EL RESTO DEL TRAMO: las bandas son FIR lineales en la ventana del tramo (el modo exacto y el empalme les
// valen igual que al paso alto); la tasa baja va en una REJILLA FIJA de la pista (los cuadros t con (t + Fase) multiplo de D, la Fase se hereda
// con el largo de la anterior: pegadas, es la misma rejilla); el paso alto y el paso bajo de despues siguen con su estado; lo de la orilla de un
// bloque (lo que el paso bajo de vuelta necesita de antes y de despues) es lo ya entregado (antes) y una vista adelantada sin tocar el estado
// (despues). Asi dos pistas seguidas salen igual, cuadro a cuadro, que pegadas en una sola. Con EL EMPALME (Sigue tarde), lo que le falto a la
// ultima de la anterior en cada banda se descuenta en rampa de los primeros 25 ms, como el resto del tramo.
using System;

namespace Rocola
{
    internal static class RocolaOsBillar2Bajo
    {
        internal const double MezclaDeFabricaDb = -10.0, MezclaMinDb = -14.0, MezclaMaxDb = -6.0;
        internal const int ModoImpares = 0, ModoPares = 1;
        internal static string NombreModo(int m) { return m == ModoPares ? "pares" : "impares"; }
        internal static int ModoDe(string s) { return s == "pares" ? ModoPares : ModoImpares; }
        // los armonicos: el 2.o, el 3.o (solo «impares»), el 4.o y el 6.o, frente al 2.o (los de |x|: 1/3, -1/15, 1/35 de 4/pi; el 3.o, el de la revision)
        internal const double W2 = 1.0, W3 = 0.6, W4 = -0.2, W6 = 3.0 / 35.0;
        // las orillas de las bandas: las nominales de 1/3 de octava (IEC 61260) hasta el paso alto
        internal static readonly double[] Nominales = { 25, 31.5, 40, 50, 63, 80, 100, 125, 160, 200 };
        internal const double CruceOct = 0.15;       // media orilla de coseno entre dos bandas (en octavas)
        internal const double TukeyBandas = 0.5;     // la ventana de las bandas (plana en la mitad del centro: menos eco previo que 0,3, casi la misma separacion)
        internal const double FuenteBajoHz = 25.0;   // debajo, la fuente baja (Butterworth de 2.o orden): sin armonicos de un retumbe
        internal const double PasoBajoVeces = 4.0;
        internal const int KuMuestras = 12;          // el paso bajo de vuelta: +-12 muestras de la tasa baja
        internal static double Mezcla(double db) { db = Math.Max(MezclaMinDb, Math.Min(MezclaMaxDb, db)); return Math.Pow(10.0, db / 20.0); }

        // UNA BICUADRADA (los coeficientes ya divididos entre a0)
        internal struct Bicuadrada
        {
            internal double B0, B1, B2, A1, A2;
            internal static Bicuadrada PasoAlto(double tasa, double f0, double q)
            {
                double w = 2.0 * Math.PI * f0 / tasa, c = Math.Cos(w), al = Math.Sin(w) / (2.0 * q), a0 = 1.0 + al;
                Bicuadrada b;
                b.B0 = (1.0 + c) * 0.5 / a0; b.B1 = -2.0 * b.B0; b.B2 = b.B0;   // (B1 = -2 B0 exacto: la suma de B0 + B1 + B2 es 0 exacto)
                b.A1 = -2.0 * c / a0; b.A2 = (1.0 - al) / a0;
                return b;
            }
            internal static Bicuadrada PasoBajo(double tasa, double f0, double q)
            {
                double w = 2.0 * Math.PI * f0 / tasa, c = Math.Cos(w), al = Math.Sin(w) / (2.0 * q), a0 = 1.0 + al;
                Bicuadrada b;
                b.B0 = (1.0 - c) * 0.5 / a0; b.B1 = 2.0 * b.B0; b.B2 = b.B0;
                b.A1 = -2.0 * c / a0; b.A2 = (1.0 - al) / a0;
                return b;
            }
            // lo que hace en una frecuencia (magnitud)
            internal double Respuesta(double tasa, double f)
            {
                double w = 2.0 * Math.PI * f / tasa, c1 = Math.Cos(w), s1 = Math.Sin(w), c2 = Math.Cos(2 * w), s2 = Math.Sin(2 * w);
                double nr = B0 + B1 * c1 + B2 * c2, ni = -(B1 * s1 + B2 * s2), dr = 1.0 + A1 * c1 + A2 * c2, di = -(A1 * s1 + A2 * s2);
                return Math.Sqrt((nr * nr + ni * ni) / (dr * dr + di * di));
            }
        }

        // LOS FILTROS DE DESPUES, a la tasa baja: el paso alto de cuarto orden en el corte (Butterworth: Q 0,5412 y 1,3066) y el paso bajo de segundo
        // en 4 veces el corte (0,7071)
        internal sealed class Coefs
        {
            internal readonly Bicuadrada[] F = new Bicuadrada[3];
            internal readonly double Tasa, Corte, Arriba;
            private Coefs(double tasa, double fc)
            {
                Tasa = tasa; Corte = fc; Arriba = Math.Min(PasoBajoVeces * fc, 0.45 * tasa);
                F[0] = Bicuadrada.PasoAlto(tasa, fc, 0.54119610);
                F[1] = Bicuadrada.PasoAlto(tasa, fc, 1.30656296);
                F[2] = Bicuadrada.PasoBajo(tasa, Arriba, 0.70710678);
            }
            internal static Coefs Para(double tasa, double fc) { return new Coefs(tasa, fc); }
            internal double Respuesta(double f) { return F[0].Respuesta(Tasa, f) * F[1].Respuesta(Tasa, f) * F[2].Respuesta(Tasa, f); }
            // un cuadro por las tres, con su estado (dos por bicuadrada, forma directa II transpuesta)
            internal double Uno(double[] z, double x)
            {
                Bicuadrada[] f = F;
                for (int i = 0, j = 0; i < 3; i++, j += 2)
                {
                    double y = f[i].B0 * x + z[j];
                    z[j] = f[i].B1 * x - f[i].A1 * y + z[j + 1];
                    z[j + 1] = f[i].B2 * x - f[i].A2 * y;
                    x = y;
                }
                return x;
            }
        }

        // UN ARMONICO DE CADA: lo que suma una banda en un cuadro de la tasa baja (z = x + j·y, su senal analitica). A·(W2·Re u² + [W3·Re u³] +
        // W4·Re u⁴ + W6·Re u⁶) con u = z/A.
        internal static double Armonicos(double x, double y, bool impares)
        {
            double a2 = x * x + y * y;
            if (!(a2 > 1e-60)) return 0.0;
            double a = Math.Sqrt(a2), ux = x / a, uy = y / a;
            double r2 = ux * ux - uy * uy, i2 = 2.0 * ux * uy;        // u²
            double r3 = r2 * ux - i2 * uy, i3 = r2 * uy + i2 * ux;    // u³
            double r4 = r2 * r2 - i2 * i2;                            // Re u⁴
            double r6 = r3 * r3 - i3 * i3;                            // Re u⁶
            double h = W2 * r2 + W4 * r4 + W6 * r6;
            if (impares) h += W3 * r3;
            return a * h;
        }

        // ------------------------------------------------------------------------------------------------------------------------------------
        // EL BANCO: lo que el bajo virtual necesita, ya hecho, para un diseno del tramo (tasa, N, K, el paso alto, el modo y la mezcla). Va dentro de
        // RocolaOsBillar2Diseno (se guarda con el). Solo cuentas.
        internal sealed class Banco
        {
            internal readonly int Tasa, N, K, D, M, Ku, Kb, Modo;
            internal readonly double Fc, TasaBaja, MezclaDb;
            internal readonly double[] Orillas;            // Hz, entre las bandas
            internal readonly int KP, KN;                  // los bins que se toman de la FFT del bloque: +0..KP y -1..-KN (menos de M/2)
            internal readonly double[][] Gp, Gn;           // cada banda en la FFT de N: G(+k) y G(-k) (reales: el FIR analitico es de fase cero)
            internal readonly double[][] Hr, Hi;           // sus coeficientes, n = 0..Kb: g[n] = Hr + j·Hi, g[-n] = Hr - j·Hi (para el empalme)
            internal readonly double[] Ufac;               // D·mezcla·U(k), k = 0..N/2: el paso bajo de vuelta y la mezcla, en la FFT de N
            internal readonly double[] UTaps;              // sus coeficientes, n = 0..Ku (las pruebas)
            internal readonly double[] CosN, SinN;         // cos y sen de 2 pi q / N, q = 0..N-1
            internal readonly Coefs Post;
            internal readonly double[] Cs68;               // (la 68) cos y sen de CosN, SinN juntos (RocolaOs.Cache68.cs): una linea de memoria por punto en vez de dos
            internal int Bandas { get { return Gp.Length; } }
            internal bool Impares { get { return Modo != ModoPares; } }

            // null si no se puede (una tasa o un corte que no dejan sitio)
            internal static Banco Para(int tasa, int n, int k, double fc, int orden, int modo, double mezclaDb)
            {
                int d = 1;
                while (d < 8 && tasa / (2.0 * d) >= 4000.0 && n % (2 * d) == 0) d *= 2;
                int ku = KuMuestras * d, kb = k - ku - d;
                if (kb < 32 || n / d < 64) return null;
                return new Banco(tasa, n, k, d, ku, kb, fc, orden, modo, mezclaDb);
            }

            private Banco(int tasa, int n, int k, int d, int ku, int kb, double fc, int orden, int modo, double mezclaDb)
            {
                Tasa = tasa; N = n; K = k; D = d; M = n / d; Ku = ku; Kb = kb; Fc = fc; Modo = modo == ModoPares ? ModoPares : ModoImpares;
                TasaBaja = (double)tasa / d; MezclaDb = Math.Max(MezclaMinDb, Math.Min(MezclaMaxDb, mezclaDb));
                CosN = new double[n]; SinN = new double[n];
                for (int q = 0; q < n; q++) { double a = 2.0 * Math.PI * q / n; CosN[q] = Math.Cos(a); SinN[q] = Math.Sin(a); }
                Cs68 = new double[2 * n]; for (int q = 0; q < n; q++) { Cs68[2 * q] = CosN[q]; Cs68[2 * q + 1] = SinN[q]; }   // (la 68) se arma con el diseno: nada en el hilo del sonido
                // las orillas: las nominales hasta el corte
                int ne = 0; while (ne < Nominales.Length && Nominales[ne] <= fc * (1 + 1e-9)) ne++;
                Orillas = new double[ne]; Array.Copy(Nominales, Orillas, ne);
                int bandas = ne + 1;
                // la ventana de Tukey de las bandas (0..Kb)
                double[] ven = new double[kb + 1];
                int plana = (int)Math.Floor((1.0 - TukeyBandas) * kb), orilla = Math.Max(1, kb - plana);
                for (int i = 0; i <= kb; i++) ven[i] = i <= plana ? 1.0 : 0.5 * (1.0 + Math.Cos(Math.PI * (i - plana) / orilla));
                int L = 16; while (L < 8 * kb) L <<= 1;
                RocolaOsBillar2Fft fL = new RocolaOsBillar2Fft(L), fN = new RocolaOsBillar2Fft(n);
                double[] lr = new double[L / 2 + 1], li = new double[L / 2 + 1], ly = new double[L];
                double[] nx = new double[n], nr = new double[n / 2 + 1], ni = new double[n / 2 + 1];
                double[][] gp = new double[bandas][], gn = new double[bandas][];
                Hr = new double[bandas][]; Hi = new double[bandas][];
                for (int b = 0; b < bandas; b++)
                {
                    // la respuesta de la banda (real, de fase cero): la fuente por su peso
                    double[] r = new double[L / 2 + 1];
                    for (int q = 0; q <= L / 2; q++) r[q] = Respuesta(b, (double)q * tasa / L, fc, orden);
                    // su parte real (par) y su Hilbert (impar), cada una con la ventana
                    for (int q = 0; q <= L / 2; q++) { lr[q] = r[q]; li[q] = 0.0; }
                    fL.Atras(lr, li, ly, 0);
                    double[] hr = new double[kb + 1]; for (int i = 0; i <= kb; i++) hr[i] = ly[i] * ven[i];
                    for (int q = 0; q <= L / 2; q++) { lr[q] = 0.0; li[q] = (q == 0 || q == L / 2) ? 0.0 : -r[q]; }
                    fL.Atras(lr, li, ly, 0);
                    double[] hi = new double[kb + 1]; for (int i = 1; i <= kb; i++) hi[i] = ly[i] * ven[i];
                    Hr[b] = hr; Hi[b] = hi;
                    // en la FFT de N: G(k) = FFT(hr)(k) + j·FFT(hi)(k), real: G(+k) = R(k) - I(k), G(-k) = R(k) + I(k)
                    Array.Clear(nx, 0, n); nx[0] = hr[0];
                    for (int i = 1; i <= kb; i++) { nx[i] = hr[i]; nx[n - i] = hr[i]; }
                    fN.Adelante(nx, 0, nr, ni);
                    double[] rr = (double[])nr.Clone();
                    Array.Clear(nx, 0, n);
                    for (int i = 1; i <= kb; i++) { nx[i] = hi[i]; nx[n - i] = -hi[i]; }
                    fN.Adelante(nx, 0, nr, ni);
                    gp[b] = new double[n / 2 + 1]; gn[b] = new double[n / 2 + 1];
                    for (int q = 0; q <= n / 2; q++) { gp[b][q] = rr[q] - ni[q]; gn[b][q] = rr[q] + ni[q]; }
                }
                // los bins que importan (menos de M/2: lo de arriba no cabe en la tasa baja; queda a 1e-10 o menos)
                double max = 0;
                for (int b = 0; b < bandas; b++) for (int q = 0; q <= n / 2; q++) max = Math.Max(max, Math.Max(Math.Abs(gp[b][q]), Math.Abs(gn[b][q])));
                double umbral = 1e-10 * max;
                int kp = 0, kn = 0, tope = M / 2 - 1;
                for (int b = 0; b < bandas; b++)
                    for (int q = 0; q <= tope; q++) { if (Math.Abs(gp[b][q]) > umbral) kp = Math.Max(kp, q); if (q > 0 && Math.Abs(gn[b][q]) > umbral) kn = Math.Max(kn, q); }
                KP = kp; KN = Math.Max(1, kn);
                Gp = new double[bandas][]; Gn = new double[bandas][];
                for (int b = 0; b < bandas; b++)
                {
                    Gp[b] = new double[KP + 1]; Array.Copy(gp[b], Gp[b], KP + 1);
                    Gn[b] = new double[KN + 1]; Array.Copy(gn[b], Gn[b], KN + 1); Gn[b][0] = 0.0;
                }
                // EL PASO BAJO DE VUELTA: el ideal (plano hasta 1/4 de la tasa baja, media curva de coseno hasta 0,7), +-Ku, ventana de Kaiser (beta 9)
                {
                    double fp = 0.25 * TasaBaja, fs = 0.70 * TasaBaja;
                    int L2 = 16; while (L2 < 16 * ku) L2 <<= 1;
                    RocolaOsBillar2Fft f2 = new RocolaOsBillar2Fft(L2);
                    double[] ur = new double[L2 / 2 + 1], ui = new double[L2 / 2 + 1], uy = new double[L2];
                    for (int q = 0; q <= L2 / 2; q++)
                    {
                        double f = (double)q * tasa / L2;
                        ur[q] = f <= fp ? 1.0 : f >= fs ? 0.0 : 0.5 + 0.5 * Math.Cos(Math.PI * (f - fp) / (fs - fp));
                    }
                    f2.Atras(ur, ui, uy, 0);
                    UTaps = new double[ku + 1];
                    double i0b = I0(9.0), suma = 0;
                    for (int i = 0; i <= ku; i++)
                    {
                        double x = (double)i / ku;
                        UTaps[i] = uy[i] * I0(9.0 * Math.Sqrt(Math.Max(0.0, 1.0 - x * x))) / i0b;
                        suma += i == 0 ? UTaps[i] : 2.0 * UTaps[i];
                    }
                    for (int i = 0; i <= ku; i++) UTaps[i] /= suma;   // (lo de continua, 1 exacto)
                    double mz = Math.Pow(10.0, MezclaDb / 20.0);
                    Ufac = new double[n / 2 + 1];
                    for (int q = 0; q <= n / 2; q++)
                    {
                        double s = UTaps[0];
                        long idx = 0;
                        for (int i = 1; i <= ku; i++) { idx += q; if (idx >= n) idx -= n; s += 2.0 * UTaps[i] * CosN[idx]; }
                        Ufac[q] = d * mz * s;
                    }
                }
                Post = Coefs.Para(TasaBaja, fc);
            }

            // LA RESPUESTA DE UNA BANDA (real, de fase cero): la fuente (lo que el paso alto quita, sin lo de debajo de 25 Hz) por su peso
            internal double Respuesta(int b, double f, double fc, int orden)
            {
                if (f <= 0) return 0.0;
                double fuente = (1.0 - RocolaOsBillar2Curva.PasoAlto(f, fc, orden)) * RocolaOsBillar2Curva.PasoAlto2(f, FuenteBajoHz);
                return fuente * Peso(b, f);
            }
            // EL PESO DE UNA BANDA: s(orilla de abajo) - s(orilla de arriba), con s la subida de coseno de +-0,15 octavas (las bandas suman 1 exacto)
            internal double Peso(int b, double f)
            {
                double abajo = b == 0 ? 1.0 : Sube(f, Orillas[b - 1]), arriba = b >= Orillas.Length ? 0.0 : Sube(f, Orillas[b]);
                return Math.Max(0.0, abajo - arriba);
            }
            private static double Sube(double f, double orilla)
            {
                if (f <= 0) return 0.0;
                double u = (Math.Log(f / orilla, 2.0) + CruceOct) / (2.0 * CruceOct);
                if (u <= 0) return 0.0;
                if (u >= 1) return 1.0;
                return 0.5 - 0.5 * Math.Cos(Math.PI * u);
            }
            internal string Bandas_Texto()
            {
                string t = "<" + Orillas[0];
                for (int i = 1; i < Orillas.Length; i++) t += " " + Orillas[i - 1] + "-" + Orillas[i];
                return t + " >" + Orillas[Orillas.Length - 1];
            }
            // la Bessel modificada de orden 0 (la ventana de Kaiser)
            private static double I0(double x)
            {
                double s = 1.0, t = 1.0, h = x * 0.5;
                for (int k = 1; k < 60; k++) { t *= h / k; double u = t * t; s += u; if (u < 1e-17 * s) break; }
                return s;
            }
        }

        // ------------------------------------------------------------------------------------------------------------------------------------
        // LO QUE LLEVA CADA TRAMO: el estado de los filtros de despues, la rejilla de la tasa baja y lo ultimo entregado de ella (lo que el paso
        // bajo de vuelta necesita de antes del bloque). Se hereda en la pista siguiente del mismo disco.
        internal sealed class Estado
        {
            private readonly Banco b;
            internal readonly double[] Z = new double[6];
            private readonly double[] zp = new double[6];
            internal int Fase;                              // la rejilla: los cuadros t de la pista con (t + Fase) multiplo de D
            private readonly double[] hist; private int histN, histCab; private long histT;   // lo ultimo entregado (el mas nuevo en el cuadro histT)
            private readonly double[] zr, zi, cr, ci, cruda, ym, yre, yim;
            private readonly RocolaOsBillar2Fft fC, fR;
            internal readonly double[] Ar, Ai;              // lo que se suma al espectro del bloque, k = 0..N/2
            internal long Bloques;
            // (la 68, RocolaOs.Cache68.cs) con SinVuelta68, Bloque deja el espectro de la tasa baja entero (Yr68, Yi68) y no escribe Ar, Ai: la vuelta la hace el tramo
            internal bool SinVuelta68; internal int S68;
            internal int Kx { get { return cr.Length; } }
            internal double[] Yr68 { get { return zr; } }
            internal double[] Yi68 { get { return zi; } }
            internal Banco B68 { get { return b; } }
            internal Estado(Banco banco)
            {
                b = banco;
                int m = b.M;
                hist = new double[b.Ku / b.D + 4];
                zr = RocolaOsMesaMedida.D(m); zi = RocolaOsMesaMedida.D(m); cruda = RocolaOsMesaMedida.D(m); ym = RocolaOsMesaMedida.D(m);   // (la 65, RocolaOs.MedidaMesa65.cs)
                int kx = Math.Max(b.KP, b.KN) + 1; cr = RocolaOsMesaMedida.D(kx); ci = RocolaOsMesaMedida.D(kx);
                yre = RocolaOsMesaMedida.D(m / 2 + 1); yim = RocolaOsMesaMedida.D(m / 2 + 1);
                fC = RocolaOsBillar2Fft.DeLaMesa(2 * m); fR = RocolaOsBillar2Fft.DeLaMesa(m);
                Ar = RocolaOsMesaMedida.D(b.N / 2 + 1); Ai = RocolaOsMesaMedida.D(b.N / 2 + 1);
            }
            // la pista siguiente del mismo disco sigue con esta: el estado, lo entregado (en los cuadros de la nueva: los de la anterior menos su
            // largo) y la rejilla (la misma, corrida por el largo de la anterior)
            internal void HeredaDe(Estado a, long largo)
            {
                if (a == null || !object.ReferenceEquals(a.b, b)) return;
                Array.Copy(a.Z, Z, Z.Length);
                Array.Copy(a.hist, hist, hist.Length); histN = a.histN; histCab = a.histCab; histT = a.histT - largo;
                Fase = (int)Mod(a.Fase + largo, b.D);
            }
            private static long Mod(long a, long m) { long r = a % m; return r < 0 ? r + m : r; }
            private static int SubeDiv(long a, int d) { return (int)(a >= 0 ? (a + d - 1) / d : -((-a) / d)); }
            private double Entregado(long t)
            {
                if (histN == 0) return 0.0;
                long dif = histT - t;
                if (dif < 0 || dif % b.D != 0) return 0.0;
                long j = dif / b.D;
                if (j >= histN) return 0.0;
                int i = (int)((histCab - j) % hist.Length); if (i < 0) i += hist.Length;
                return hist[i];
            }
            private void Entrega(double v, long t)
            {
                histCab = (histCab + 1) % hist.Length; hist[histCab] = v;
                if (histN < hist.Length) histN++;
                histT = t;
            }

            // UN BLOQUE DEL TRAMO: (re, im) la FFT de su ventana (k = 0..N/2); la ventana tiene en su cuadro K el cuadro p de la pista y salen 'salen'
            // cuadros. empalmeN > 0: los primeros empalmeN cuadros de la pista llevan el empalme (eR, eI: lo que le falto a la ultima de la anterior
            // en cada banda). Deja en Ar, Ai lo que se suma al espectro del bloque (ya con la mezcla).
            internal void Bloque(double[] re, double[] im, long p, int salen, int empalmeN, double[] eR, double[] eI)
            {
                int D = b.D, M = b.M, K = b.K, Ku = b.Ku, n = b.N;
                int s = (int)Mod(K - p - Fase, D);                 // la ventana tiene la rejilla en sus cuadros s + m·D
                long t0 = p - K + s;                               // el cuadro de la pista de m = 0
                int mH0 = SubeDiv(K - Ku - s, D), mC0 = SubeDiv(K - s, D), mC1 = SubeDiv(K + salen - s, D), mP1 = SubeDiv(K + salen + Ku - s, D);
                if (mP1 > M) mP1 = M;
                Array.Clear(cruda, mC0, Math.Max(0, mP1 - mC0));
                // el espectro del bloque corrido a la rejilla: X(k)·e^(+j 2 pi k s / N)
                int kx = cr.Length;
                double[] cn = b.CosN, sn = b.SinN;
                for (int k = 0, q = 0; k < kx; k++, q += s)
                {
                    if (q >= n) q -= n;
                    double c = cn[q], si = sn[q], xr = re[k], xi = im[k];
                    cr[k] = xr * c - xi * si; ci[k] = xr * si + xi * c;
                }
                double invN = 1.0 / n;
                bool impares = b.Impares;
                for (int banda = 0; banda < b.Bandas; banda++)
                {
                    double[] gp = b.Gp[banda], gn = b.Gn[banda];
                    // (la 68) lo de casi siempre: los puntos de la banda son todos (menos el M/2, que es 0): sin limpiar antes, y con las dos primeras etapas al llenar
                    bool junta = b.KP == M / 2 - 1 && b.KN == M / 2 - 1 && RocolaOsBillar2Vectores.Puede && RocolaOsFft67.Puede(M);
                    if (!junta) { Array.Clear(zr, 0, M); Array.Clear(zi, 0, M); }
                    if (junta) fC.Banda68(cr, ci, gp, gn, zr, zi);
                    else if (RocolaOsBillar2Vectores.Puede)
                    {   // (la 60) cada punto directo a su sitio barajado: son unos pocos, lo demas son ceros
                        int[] br = fC.Baraja;
                        for (int k = 0; k <= b.KP; k++) { double g = gp[k]; int j = br[k]; zr[j] = cr[k] * g; zi[j] = ci[k] * g; }
                        for (int k = 1; k <= b.KN; k++) { double g = gn[k]; int j = br[M - k]; zr[j] = cr[k] * g; zi[j] = -ci[k] * g; }
                        fC.Mariposas(zr, zi, true);
                    }
                    else
                    {
                    for (int k = 0; k <= b.KP; k++) { double g = gp[k]; zr[k] = cr[k] * g; zi[k] = ci[k] * g; }
                    for (int k = 1; k <= b.KN; k++) { double g = gn[k]; zr[M - k] = cr[k] * g; zi[M - k] = -ci[k] * g; }   // conj(X(k) e^(...))·G(-k)
                    fC.ComplejaSinEscala(zr, zi, true);
                    }
                    double er = 0, ei = 0;
                    if (empalmeN > 0) { er = eR[banda]; ei = eI[banda]; }
                    int desdeM = empalmeN <= 0 && RocolaOsBillar2Vectores.Puede ? RocolaOsBillar2Vectores.Armonicos(zr, zi, cruda, mC0, mP1, invN, impares) : mC0;   // (la 60) de dos en dos
                    for (int m = desdeM; m < mP1; m++)
                    {
                        double x = zr[m] * invN, y = zi[m] * invN;
                        if (empalmeN > 0)
                        {
                            long t = t0 + (long)m * D;
                            if (t < empalmeN) { double f = 1.0 - (double)t / empalmeN; x -= f * er; y -= f * ei; }
                        }
                        cruda[m] += Armonicos(x, y, impares);
                    }
                }
                // los filtros de despues: lo entregado sigue con el estado; lo de despues del bloque, en una vista adelantada (sin tocar el estado)
                Array.Clear(ym, 0, M);
                for (int m = Math.Max(0, mH0); m < mC0; m++) ym[m] = Entregado(t0 + (long)m * D);
                Coefs post = b.Post;
                for (int m = mC0; m < mC1; m++) { double v = post.Uno(Z, cruda[m]); ym[m] = v; Entrega(v, t0 + (long)m * D); }
                Array.Copy(Z, zp, Z.Length);
                for (int m = mC1; m < mP1; m++) ym[m] = post.Uno(zp, cruda[m]);
                for (int i = 0; i < Z.Length; i++) if (Z[i] < 1e-30 && Z[i] > -1e-30) Z[i] = 0.0;   // (en el silencio, sin numeros desnormales)
                // de vuelta a la tasa entera: la FFT de M de lo de la tasa baja, repetida cada M bins (los ceros entre muestras), corrida a la rejilla,
                // por el paso bajo de vuelta y la mezcla
                fR.Adelante(ym, 0, yre, yim);
                double[] uf = b.Ufac, ar = Ar, ai = Ai;
                int h = M / 2;
                if (SinVuelta68) { S68 = s; for (int k = 0; k <= h; k++) { zr[k] = yre[k]; zi[k] = yim[k]; } for (int k = h + 1; k < M; k++) { zr[k] = yre[M - k]; zi[k] = -yim[M - k]; } }   // (la 68; zr y zi ya no se usan en este bloque)
                else if (RocolaOsBillar2Vectores.Puede) RocolaOsBillar2Vectores.Vuelve(yre, yim, zr, zi, M, s, cn, sn, n, uf, ar, ai);   // (la 60; zr y zi ya no se usan en este bloque)
                else
                for (int k = 0, km = 0, q = 0; k <= n / 2; k++, km++, q += s)
                {
                    if (km >= M) km -= M;
                    if (q >= n) q -= n;
                    double yr, yi;
                    if (km <= h) { yr = yre[km]; yi = yim[km]; } else { yr = yre[M - km]; yi = -yim[M - km]; }
                    double c = cn[q], si = sn[q], f = uf[k];   // por e^(-j 2 pi k s / N)
                    ar[k] = f * (yr * c + yi * si); ai[k] = f * (yi * c - yr * si);
                }
                if (!SinVuelta68) { ai[0] = 0.0; ai[n / 2] = 0.0; }
                Bloques++;
            }
        }
    }
}
