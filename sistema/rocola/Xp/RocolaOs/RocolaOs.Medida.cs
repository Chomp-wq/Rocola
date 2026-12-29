// LA MEDIDA NUEVA: EL MEDIDOR (cadena de sonido nueva, CADENA_NUEVA.md §1.2; los datos en RocolaOs.MedidaNueva.cs). Puro: recibe cuadros
// estereo en coma flotante y al cerrar da lo medido. Lo usan la medida de fondo y la de la cola (RocolaOs.MedidaTabla.cs, la cancion entera
// por la cadena a ganancia 1) y la medida en vivo de lo que no se pudo medir antes (Spotify, o una cancion que entro sin medir).
//   - SONORIDAD (ITU-R BS.1770-4): la ponderacion K de la norma a cualquier tasa (los coeficientes de MedidorBs1770.Estante y PasoAlto, en
//     doble), la energia de cada 100 ms, bloques de 400 ms con 75 % de solape, puerta absoluta de -70 LUFS y relativa de -10 LU. Los dos
//     canales con peso 1 (Delante izquierdo y derecho).
//   - LRA (EBU Tech 3342): la sonoridad de 3 s cada 100 ms, puerta absoluta de -70 LUFS y relativa de -20 LU, del percentil 10 al 95 (con
//     las ventanas ordenadas: exacto, sin casillas).
//   - PICO REAL (BS.1770-4 anexo 2): sobremuestreo 8x (desde el 28-11-2026, «El MP3 al maximo» P11: con 4x un seno de 20 kHz se lee hasta
//     0,56 dB bajo; con 8x, 0,14; cuesta poco por lo de abajo) con un FIR de fase lineal (seno cardinal con ventana de Kaiser de beta 6, 20
//     coeficientes por fase, longitud impar: los puntos caen en 0, 1/8, ..., 7/8 de cada intervalo; la fase 0 es la muestra). Para no gastar, un trozo de
//     256 cuadros cuyas muestras (con las vecinas que usa el filtro) no pueden dar mas que el pico real que ya se tiene (por la suma de los
//     valores absolutos de cada fase) no se calcula: el resultado es el mismo.
//   - PICO DE MUESTRA y ESPECTRO en tercios de octava (una FFT de Hann de 4096 cada 8192 cuadros, potencia de los dos canales).
//   - LOS PICOS DE LAS BANDAS DEL ECUALIZADOR DEL DUENO (28-11-2026, para no bajar de mas a las dinamicas, CADENA_NUEVA_A.md «Arreglos»): por
//     cada una de sus diez bandas, el pico de muestra (de los dos canales) de lo que deja pasar su SONDA (RocolaOsSondasEq: lo que esa banda le
//     suma a la musica al subirla, por dB de subida), para estimar cuanto sube el pico real con la curva del dueno (RocolaOsPicosEq.SubeDb).
//   - EL CORTE DE AGUDOS de la cancion (para el DSEE de agudos_mp3, fijo por cancion): en cada FFT con musica, el acantilado como lo busca el
//     DSEE (DetectCliff de XP: de 300 en 300 Hz desde arriba, lo primero a -27 dB de la banda de 4-8 kHz); el de la cancion, el percentil 90
//     (las partes apagadas no lo bajan); con menos de 20 FFT con musica, 0 (sin medir).
// RocolaOsCrudo mide lo que sale del decodificador para los ARREGLOS: la continua de cada canal, la energia de cada uno y la correlacion del
// grave (un paso bajo de Butterworth de 2.o orden a 150 Hz).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.Intrinsics;

namespace Rocola
{
    internal sealed class RocolaOsMedidor
    {
        internal const int TpFase = 20;                 // coeficientes por fase del sobremuestreo (plano hasta 0,4 de la tasa: 17,6 kHz a 44,1)
        internal static readonly int Sobre = Environment.GetEnvironmentVariable("ROCOLA_TP_SOBRE") == "4" ? 4 : 8;   // el sobremuestreo del pico real (era 4 hasta el 28-11-2026; 4 solo para medir lo que cuesta)
        internal const int TpTrozo = 256;
        internal const int FftN = 4096, FftCada = 8192;
        private readonly int tasa;
        private readonly double b0, b1, b2, a1, a2, r1, r2;
        private double lx1, lx2, ls1, ls2, lt1, lt2, rx1, rx2, rs1, rs2, rt1, rt2;
        private double subE; private long subN, finSub, cuadros; private int indiceSub;
        private readonly List<double> subE100 = RocolaOsMesaMedida.ListaD(4096);   // (la 65, RocolaOs.MedidaMesa65.cs: fuera de la medida de fondo es «new», como siempre)
        private readonly List<int> subN100 = RocolaOsMesaMedida.ListaI(4096);
        private float pico;                             // de muestra (lineal)
        private float tp;                               // pico real (lineal)
        // el sobremuestreo
        private static float[][] fases;                 // [Sobre - 1][TpFase]: las fases 1 a Sobre - 1 (la 0 es la muestra)
        private static float sumaAbs;                   // lo mas que puede dar una fase sobre la muestra mas alta de su ventana
        private readonly float[] hL, hR;                // la historia de cada canal (TpFase - 1 + trozo)
        private int hN;                                 // cuadros en el trozo de ahora (detras de la historia)
        // el espectro
        private static readonly ConcurrentDictionary<int, int[]> binBandasPorTasa = new ConcurrentDictionary<int, int[]>();
        private static readonly float[] hann = CreaHann();
        private readonly int[] miBinBanda;
        private readonly double[] bandas = new double[RocolaOsMedidaNueva.Bandas];
        private readonly float[] fL = RocolaOsMesaMedida.F(FftN), fR = RocolaOsMesaMedida.F(FftN);
        private int fN; private long hastaFft;
        private readonly double[] re = RocolaOsMesaMedida.D(FftN), im = RocolaOsMesaMedida.D(FftN);
        // las sondas del ecualizador del dueno (b0 b1 b2 a1 a2 por banda; la memoria x1 x2 y1 y2 por canal y banda) y su pico
        private readonly double[] sonda = new double[EcualizadorDueno.Bandas * 5], sondaSt = new double[2 * EcualizadorDueno.Bandas * 4];
        private readonly bool[] sondaVale = new bool[EcualizadorDueno.Bandas];
        private readonly double[] sondaPico = new double[EcualizadorDueno.Bandas];
        // el corte de agudos de cada FFT con musica
        private readonly double[] pw = RocolaOsMesaMedida.D(FftN / 2 + 1);
        private readonly List<float> cortes = new List<float>(1024);
        internal const int CorteMinFft = 20;
        internal long Cuadros { get { return cuadros; } }
        internal int Tasa { get { return tasa; } }

        internal RocolaOsMedidor(int tasaMuestreo)
        {
            tasa = Math.Max(8000, tasaMuestreo);
            double[] e1 = MedidorBs1770.Estante(tasa), e2 = MedidorBs1770.PasoAlto(tasa);
            b0 = e1[0]; b1 = e1[1]; b2 = e1[2]; a1 = e1[3]; a2 = e1[4]; r1 = e2[3]; r2 = e2[4];
            finSub = tasa / 10;
            Fases();
            hL = RocolaOsMesaMedida.F(TpFase - 1 + TpTrozo); hR = RocolaOsMesaMedida.F(TpFase - 1 + TpTrozo);
            miBinBanda = Espectro(tasa);
            for (int b = 0; b < EcualizadorDueno.Bandas; b++) { sondaVale[b] = EcualizadorDueno.Vale(b, tasa); if (sondaVale[b]) RocolaOsSondasEq.Coef(b, tasa, sonda, b * 5); }
        }

        private static readonly object cerrojo = new object();
        private static void Fases()
        {
            lock (cerrojo)
            {
                if (fases != null) return;
                // un seno cardinal con el corte en la mitad de la tasa de antes (ceros en los multiplos de Sobre: la fase 0 es la muestra), Kaiser de
                // beta 6, longitud Sobre * TpFase + 1 centrada
                int L = Sobre * TpFase + 1, c = L / 2;
                double beta = 6.0, i0 = I0(beta);
                double[] h = new double[L];
                for (int k = 0; k < L; k++)
                {
                    double t = (k - c) / (double)Sobre, u = (k - c) / (double)c;
                    double s = t == 0 ? 1.0 : Math.Sin(Math.PI * t) / (Math.PI * t);
                    h[k] = s * I0(beta * Math.Sqrt(Math.Max(0.0, 1.0 - u * u))) / i0;
                }
                // y[Sn + p] = suma_j x[n - j] h[Sj + p + desfase] (S = Sobre): con la longitud impar, la fase p tiene los coeficientes h[c + p - Sm] para
                // los m que caen dentro; se guardan como «x[n + a] * f[a]» con a de -(TpFase/2 - 1) a TpFase/2 (la fase p mira la muestra n y
                // las de alrededor); se usa la ventana x[n - TpFase/2 + 1 .. n + TpFase/2].
                float[][] f = new float[Sobre - 1][];
                float mx = 0f;
                for (int p = 1; p < Sobre; p++)
                {
                    f[p - 1] = new float[TpFase];
                    double sa = 0, sum = 0;
                    for (int a = 0; a < TpFase; a++)
                    {
                        int off = a - (TpFase / 2 - 1);            // la muestra n + off
                        int k = c + p - Sobre * off;                // el coeficiente que le toca (punto n + p/Sobre)
                        double v = (k >= 0 && k < L) ? h[k] : 0.0;
                        f[p - 1][a] = (float)v; sa += Math.Abs(v); sum += v;
                    }
                    // que cada fase sume 1 (la continua pasa entera)
                    for (int a = 0; a < TpFase; a++) f[p - 1][a] = (float)(f[p - 1][a] / sum);
                    sa /= Math.Abs(sum);
                    if (sa > mx) mx = (float)sa;
                }
                sumaAbs = mx;
                fases = f;
            }
        }
        private static double I0(double x)
        {
            double s = 1.0, t = 1.0;
            for (int k = 1; k < 200; k++) { double v = x / (2.0 * k); t *= v * v; s += t; if (t < 1e-16 * s) break; }
            return s;
        }
        private static float[] CreaHann()
        {
            float[] w = new float[FftN];
            for (int i = 0; i < FftN; i++) w[i] = (float)(0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / FftN));
            return w;
        }
        private static int[] Espectro(int t)
        {
            return binBandasPorTasa.GetOrAdd(t, delegate (int tasa)
            {
                int[] bb = new int[FftN / 2 + 1];
                for (int k = 0; k <= FftN / 2; k++)
                {
                    double f = k * (double)tasa / FftN;
                    int b = -1;
                    if (f > 0) { double x = 3.0 * Math.Log(f / 1000.0, 2.0) + 16.0; int q = (int)Math.Round(x); if (q >= 0 && q < RocolaOsMedidaNueva.Bandas) b = q; }
                    bb[k] = b;
                }
                return bb;
            });
        }

        // (la 55, PH: HUECOS1 de la revision R2) UN CANAL MIENTRAS LOS DOS SEAN EL MISMO. La B (el modo billar, la del bar) sale en mono: L y R
        // con el MISMO valor (RocolaOs.Billar2Etapa.cs, «c[q] = v; c[q + 1] = v»), y la A con una cancion mono tambien. Mientras TODOS los
        // trozos desde el principio hayan traido L y R iguales BIT A BIT (comparados como enteros: un cero con otro signo o un NaN distinto ya es
        // distinto), se mide solo L: la ponderacion K una vez (lo del derecho seria t·t = e: la energia es e + e, la misma suma), el pico una vez,
        // la historia del pico real y su sobremuestreo solo de L, la FFT una vez (el espectro del derecho es el mismo: se suma dos veces, en el mismo
        // orden, y su energia tambien) y las sondas del EQ del dueno solo de L. Con R igual a L, cada cuenta del derecho es la del izquierdo con las
        // mismas entradas y el mismo estado: el resultado es EL MISMO, bit a bit (--prueba-medida-ligera medidor y renglon contra el programa de
        // antes). En el PRIMER trozo distinto, el estado del derecho es el del izquierdo (todo lo anterior fue igual): se copia (PasaADos) y se
        // sigue con los dos hasta el final, como siempre.
        private bool soloUno = true;
        private static bool Iguales(float[] x, int o, int fin)
        {
            System.ReadOnlySpan<ulong> p = System.Runtime.InteropServices.MemoryMarshal.Cast<float, ulong>(new System.ReadOnlySpan<float>(x, o, fin - o));
            for (int i = 0; i < p.Length; i++) { ulong v = p[i]; if ((uint)v != (uint)(v >> 32)) return false; }
            return true;
        }
        private void PasaADos()
        {
            soloUno = false;
            rx1 = lx1; rx2 = lx2; rs1 = ls1; rs2 = ls2; rt1 = lt1; rt2 = lt2;
            Array.Copy(hL, hR, TpFase - 1 + hN);                      // la historia del pico real y el trozo de ahora
            Array.Copy(fL, fR, fN);                                   // lo juntado para la siguiente FFT
            int B = EcualizadorDueno.Bandas;
            Array.Copy(sondaSt, 0, sondaSt, B * 4, B * 4);            // las sondas: la escalar (x1 x2 y1 y2 por banda)
            Array.Copy(sondaVSt, 0, sondaVSt, 24, 24);                // y la de vectores (y1 y2 por grupo de cuatro)
        }
        // (la 67) SOLO EL PICO REAL (pico_real, RocolaOs.PicoReal.cs, no mira nada mas): sin la ponderacion K, las sondas del ecualizador ni el espectro
        internal bool SoloPico;
        private void ProcesaPico(float[] x, int o, int fin)
        {
            float pk = pico; bool dos = !soloUno;
            for (int i = o; i < fin;)
            {
                int k = Math.Min(TpTrozo - hN, (fin - i) / 2), h = TpFase - 1 + hN;
                for (int j = 0; j < k; j++) { float l = x[i + 2 * j]; hL[h + j] = l; if (l < 0) l = -l; if (l > pk) pk = l; }
                if (dos) for (int j = 0; j < k; j++) { float r = x[i + 2 * j + 1]; hR[h + j] = r; if (r < 0) r = -r; if (r > pk) pk = r; }
                i += 2 * k; hN += k; cuadros += k;
                if (hN == TpTrozo) Trozo();
            }
            pico = pk;
        }
        // cuadros estereo entrelazados (n = muestras, par)
        internal void Procesa(float[] x, int o, int n)
        {
            int fin = o + (n & ~1);
            if (SoloPico) { if (soloUno && !Iguales(x, o, fin)) PasaADos(); ProcesaPico(x, o, fin); return; }
            if (soloUno)
            {
                if (Iguales(x, o, fin)) { ProcesaUno(x, o, fin); return; }
                PasaADos();
            }
            Sondas(x, o, fin, 2);
            double B0 = b0, B1 = b1, B2 = b2, A1 = a1, A2 = a2, R1 = r1, R2 = r2;
            float pk = pico;
            for (int i = o; i < fin; i += 2)
            {
                float l = x[i], r = x[i + 1];
                float al = l < 0 ? -l : l, ar = r < 0 ? -r : r;
                if (al > pk) pk = al; if (ar > pk) pk = ar;
                double s = B0 * l + B1 * lx1 + B2 * lx2 - A1 * ls1 - A2 * ls2;
                double t = s - 2.0 * ls1 + ls2 - R1 * lt1 - R2 * lt2;
                lx2 = lx1; lx1 = l; ls2 = ls1; ls1 = s; lt2 = lt1; lt1 = t;
                double e = t * t;
                s = B0 * r + B1 * rx1 + B2 * rx2 - A1 * rs1 - A2 * rs2;
                t = s - 2.0 * rs1 + rs2 - R1 * rt1 - R2 * rt2;
                rx2 = rx1; rx1 = r; rs2 = rs1; rs1 = s; rt2 = rt1; rt1 = t;
                subE += e + t * t; subN++;
                // el pico real (por trozos) y el espectro
                hL[TpFase - 1 + hN] = l; hR[TpFase - 1 + hN] = r;
                if (++hN == TpTrozo) Trozo();
                if (cuadros >= hastaFft) { fL[fN] = l; fR[fN] = r; if (++fN == FftN) { Fft(); fN = 0; hastaFft = cuadros + FftCada - FftN; } }
                if (++cuadros == finSub) CierraSub();
            }
            pico = pk;
        }
        // lo mismo con un canal (R = L): las mismas cuentas del izquierdo en el mismo orden; lo del derecho, que daria lo mismo, no se hace
        private void ProcesaUno(float[] x, int o, int fin)
        {
            Sondas(x, o, fin, 1);
            double B0 = b0, B1 = b1, B2 = b2, A1 = a1, A2 = a2, R1 = r1, R2 = r2;
            float pk = pico;
            for (int i = o; i < fin; i += 2)
            {
                float l = x[i];
                float al = l < 0 ? -l : l;
                if (al > pk) pk = al;
                double s = B0 * l + B1 * lx1 + B2 * lx2 - A1 * ls1 - A2 * ls2;
                double t = s - 2.0 * ls1 + ls2 - R1 * lt1 - R2 * lt2;
                lx2 = lx1; lx1 = l; ls2 = ls1; ls1 = s; lt2 = lt1; lt1 = t;
                double e = t * t;
                subE += e + e; subN++;   // (la de los dos: e + t·t con el t del derecho, que es el mismo)
                hL[TpFase - 1 + hN] = l;
                if (++hN == TpTrozo) Trozo();
                if (cuadros >= hastaFft) { fL[fN] = l; if (++fN == FftN) { Fft(); fN = 0; hastaFft = cuadros + FftCada - FftN; } }
                if (++cuadros == finSub) CierraSub();
            }
            pico = pk;
        }
        // las sondas del EQ del dueno sobre este trozo: banda por banda (la memoria en locales), el pico de los dos canales
        // (28-11-2026, la medida lo mas rapida posible) con vectores de 4 en doble (AVX, lo que tienen el A4 y el A10): las diez bandas de cuatro
        // en cuatro, con las MISMAS cuentas en el mismo orden (el mismo resultado, bit a bit); sin AVX, la de siempre
        private readonly double[] sondaV = new double[12 * 5], sondaVSt = new double[2 * 12 * 2];   // (12 bandas: las 10 y 2 de relleno en cero)
        private bool sondaVLista;
        // (la 55, PH) 'canales': 2, o 1 mientras L y R son el mismo (solo el izquierdo: el pico del derecho seria el mismo)
        private void Sondas(float[] x, int o, int fin, int canales)
        {
            // (Avx.IsSupported, no Vector256.IsHardwareAccelerated: esa pide AVX2, que NO tienen ni el A4 ni el A10; con ella la del A4 iba por la escalar)
            if (System.Runtime.Intrinsics.X86.Avx.IsSupported && EcualizadorDueno.Bandas <= 12 && !SinVectores) { SondasV(x, o, fin, canales); return; }
            SondasEscalar(x, o, fin, canales);
        }
        internal static bool SinVectores;   // (solo la prueba: la escalar, para comparar bit a bit)
        internal static bool ConVectores { get { return System.Runtime.Intrinsics.X86.Avx.IsSupported && EcualizadorDueno.Bandas <= 12 && !SinVectores; } }
        private unsafe void SondasV(float[] x, int o, int fin, int canales)
        {
            const int B = EcualizadorDueno.Bandas;
            if (!sondaVLista)
            {   // los coeficientes por grupos de cuatro: [g][coef][4]
                sondaVLista = true;
                for (int b = 0; b < 12; b++)
                    for (int k = 0; k < 5; k++)
                        sondaV[(b / 4) * 20 + k * 4 + (b % 4)] = b < B && sondaVale[b] ? sonda[b * 5 + k] : 0.0;
            }
            ref double cv = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(sondaV);
            ref double sv = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(sondaVSt);
            for (int ch = 0; ch < canales; ch++)
            {
                // la entrada (x1, x2) es la misma para todas las bandas: la de la banda 0 (las demas guardan lo mismo)
                int e0 = (ch * B) * 4;
                double x1 = sondaSt[e0], x2 = sondaSt[e0 + 1];
                var c0a = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 0); var c1a = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 4); var c2a = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 8); var d1a = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 12); var d2a = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 16);
                var c0b = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 20); var c1b = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 24); var c2b = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 28); var d1b = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 32); var d2b = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 36);
                var c0c = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 40); var c1c = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 44); var c2c = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 48); var d1c = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 52); var d2c = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref cv, 56);
                nuint so = (nuint)(ch * 24);
                var y1a = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref sv, so); var y1b = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref sv, so + 4); var y1c = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref sv, so + 8);
                var y2a = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref sv, so + 12); var y2b = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref sv, so + 16); var y2c = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref sv, so + 20);
                var pa = System.Runtime.Intrinsics.Vector256<double>.Zero; var pb = pa; var pc = pa;
                // (solo AVX: las mismas cuentas en el mismo orden que la escalar, sin FMA: el mismo resultado bit a bit)
                double bx1 = x1, bx2 = x2;
                var v1 = System.Runtime.Intrinsics.X86.Avx.BroadcastScalarToVector256(&bx1); var v2 = System.Runtime.Intrinsics.X86.Avx.BroadcastScalarToVector256(&bx2);
                var abs = System.Runtime.Intrinsics.Vector256.Create(0x7FFFFFFFFFFFFFFFL).AsDouble();
                for (int i = o + ch; i < fin; i += 2)
                {
                    double v = x[i];
                    var vv = System.Runtime.Intrinsics.X86.Avx.BroadcastScalarToVector256(&v);
                    var ya = M(c0a, vv, c1a, v1, c2a, v2, d1a, y1a, d2a, y2a);
                    var yb = M(c0b, vv, c1b, v1, c2b, v2, d1b, y1b, d2b, y2b);
                    var yc = M(c0c, vv, c1c, v1, c2c, v2, d1c, y1c, d2c, y2c);
                    y2a = y1a; y1a = ya; y2b = y1b; y1b = yb; y2c = y1c; y1c = yc;
                    pa = System.Runtime.Intrinsics.X86.Avx.Max(pa, System.Runtime.Intrinsics.X86.Avx.And(ya, abs));
                    pb = System.Runtime.Intrinsics.X86.Avx.Max(pb, System.Runtime.Intrinsics.X86.Avx.And(yb, abs));
                    pc = System.Runtime.Intrinsics.X86.Avx.Max(pc, System.Runtime.Intrinsics.X86.Avx.And(yc, abs));
                    v2 = v1; v1 = vv; x2 = x1; x1 = v;
                }
                y1a.StoreUnsafe(ref sv, so); y1b.StoreUnsafe(ref sv, so + 4); y1c.StoreUnsafe(ref sv, so + 8);
                y2a.StoreUnsafe(ref sv, so + 12); y2b.StoreUnsafe(ref sv, so + 16); y2c.StoreUnsafe(ref sv, so + 20);
                for (int b = 0; b < B; b++)
                {
                    int e = (ch * B + b) * 4;
                    sondaSt[e] = x1; sondaSt[e + 1] = x2;
                    double p = b < 4 ? pa.GetElement(b) : b < 8 ? pb.GetElement(b - 4) : pc.GetElement(b - 8);
                    if (sondaVale[b] && p > sondaPico[b]) sondaPico[b] = p;
                    // (como la de siempre: la memoria muy chica, a cero, al final de cada trozo)
                    int q = (int)so + (b / 4) * 4 + (b % 4);
                    if (Math.Abs(sondaVSt[q]) < 1e-25 && Math.Abs(sondaVSt[q + 12]) < 1e-25) { sondaVSt[q] = 0; sondaVSt[q + 12] = 0; }
                }
            }
        }
        // c0 v + c1 x1 + c2 x2 - d1 y1 - d2 y2, de izquierda a derecha (como la escalar)
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static System.Runtime.Intrinsics.Vector256<double> M(System.Runtime.Intrinsics.Vector256<double> c0, System.Runtime.Intrinsics.Vector256<double> v, System.Runtime.Intrinsics.Vector256<double> c1, System.Runtime.Intrinsics.Vector256<double> v1,
            System.Runtime.Intrinsics.Vector256<double> c2, System.Runtime.Intrinsics.Vector256<double> v2, System.Runtime.Intrinsics.Vector256<double> d1, System.Runtime.Intrinsics.Vector256<double> y1,
            System.Runtime.Intrinsics.Vector256<double> d2, System.Runtime.Intrinsics.Vector256<double> y2)
        {
            var s = System.Runtime.Intrinsics.X86.Avx.Add(System.Runtime.Intrinsics.X86.Avx.Multiply(c0, v), System.Runtime.Intrinsics.X86.Avx.Multiply(c1, v1));
            s = System.Runtime.Intrinsics.X86.Avx.Add(s, System.Runtime.Intrinsics.X86.Avx.Multiply(c2, v2));
            s = System.Runtime.Intrinsics.X86.Avx.Subtract(s, System.Runtime.Intrinsics.X86.Avx.Multiply(d1, y1));
            return System.Runtime.Intrinsics.X86.Avx.Subtract(s, System.Runtime.Intrinsics.X86.Avx.Multiply(d2, y2));
        }
        private void SondasEscalar(float[] x, int o, int fin, int canales)
        {
            for (int b = 0; b < EcualizadorDueno.Bandas; b++)
            {
                if (!sondaVale[b]) continue;
                int c = b * 5;
                double c0 = sonda[c], c1 = sonda[c + 1], c2 = sonda[c + 2], d1 = sonda[c + 3], d2 = sonda[c + 4], pk = sondaPico[b];
                for (int ch = 0; ch < canales; ch++)
                {
                    int e = (ch * EcualizadorDueno.Bandas + b) * 4;
                    double x1 = sondaSt[e], x2 = sondaSt[e + 1], y1 = sondaSt[e + 2], y2 = sondaSt[e + 3];
                    for (int i = o + ch; i < fin; i += 2)
                    {
                        double v = x[i];
                        double y = c0 * v + c1 * x1 + c2 * x2 - d1 * y1 - d2 * y2;
                        x2 = x1; x1 = v; y2 = y1; y1 = y;
                        double a = y < 0 ? -y : y; if (a > pk) pk = a;
                    }
                    if (Math.Abs(y1) < 1e-25 && Math.Abs(y2) < 1e-25) { y1 = 0; y2 = 0; }
                    sondaSt[e] = x1; sondaSt[e + 1] = x2; sondaSt[e + 2] = y1; sondaSt[e + 3] = y2;
                }
                sondaPico[b] = pk;
            }
        }
        // EL ACANTILADO de una FFT (la potencia de los dos canales por bin), como DetectCliff del DSEE de XP; 0 si no hay musica que lo diga
        internal static float Acantilado(double[] p, int tasa, int n)
        {
            double binHz = (double)tasa / n; int ny = n / 2;
            int bin(double hz) { int b = (int)(hz / binHz); return b < 1 ? 1 : (b > ny - 1 ? ny - 1 : b); }   // (la 65: una funcion local; antes un delegado con su memoria en cada FFT)
            int b4 = bin(4000), b8 = bin(8000), b1 = bin(100);
            if (b8 <= b4 + 4) return 0f;
            double refE = 0; for (int k = b4; k < b8; k++) refE += p[k]; refE /= (b8 - b4);
            if (!(refE > 0)) return 0f;
            double cuerpo = 0; for (int k = b1; k < b4; k++) cuerpo += p[k];
            if (refE < cuerpo / (b4 - b1) * 3e-5) return 0f;   // de 4 a 8 kHz no hay musica: no dice nada
            double top = Math.Min(20000.0, ny * binHz * 0.94);
            for (double hz = top - 300.0; hz >= 9000.0; hz -= 300.0)
            {
                int a = bin(hz), b = bin(hz + 300.0); if (b <= a) b = a + 1;
                double e = 0; for (int k = a; k < b; k++) e += p[k];
                e /= (b - a);
                if (e > refE * 0.002) return (float)(hz + 300.0);
            }
            return 9000f;
        }
        private void CierraSub()
        {
            subE100.Add(subE); subN100.Add((int)subN); subE = 0; subN = 0;
            if (Math.Abs(ls1) < 1e-25) { ls1 = 0; ls2 = 0; lt1 = 0; lt2 = 0; }
            if (Math.Abs(rs1) < 1e-25) { rs1 = 0; rs2 = 0; rt1 = 0; rt2 = 0; }
            indiceSub++;
            finSub = (long)(indiceSub + 1) * tasa / 10;
        }
        // el pico real de un trozo (la historia + hN cuadros)
        private void Trozo()
        {
            int n = hN, h = TpFase - 1;
            int canales = soloUno ? 1 : 2;   // (la 55, PH: mientras L y R son el mismo, solo el izquierdo: el derecho daria los mismos puntos)
            // las muestras que tocan los puntos de este trozo: de las del trozo con su ventana (las que faltan por delante se ven en el siguiente)
            float mx = 0f;
            if (canales == 1) for (int i = 0; i < h + n; i++) { float a = Math.Abs(hL[i]); if (a > mx) mx = a; }
            else for (int i = 0; i < h + n; i++) { float a = Math.Abs(hL[i]); if (a > mx) mx = a; a = Math.Abs(hR[i]); if (a > mx) mx = a; }
            float t = tp;
            if (mx * sumaAbs > t)
            {
                float[][] f = fases;
                // el punto j + p/4 (j desde 0 en el trozo) usa la ventana x[j .. j + TpFase - 1] del arreglo (la historia delante): de W en W
                // puntos con vectores (W = Vector<float>.Count), y los ultimos uno a uno
                int W = System.Numerics.Vector<float>.Count;
                System.Numerics.Vector<float> vmax = System.Numerics.Vector<float>.Zero;
                for (int ch = 0; ch < canales; ch++)
                {
                    float[] x = ch == 0 ? hL : hR;
                    int hecho = RocolaOsMedidaVectores.Pico(x, n, f, ref t);   // (la 60) de ocho en ocho, saltando lo que no puede ganar (RocolaOs.MedidaVectores.cs); aqui, lo que quede
                    for (int p = 0; p < Sobre - 1; p++)
                    {
                        float[] c = f[p];
                        int b = hecho;
                        for (; b + W <= n; b += W)
                        {
                            System.Numerics.Vector<float> acc = System.Numerics.Vector<float>.Zero;
                            for (int a = 0; a < TpFase; a++) acc += new System.Numerics.Vector<float>(c[a]) * new System.Numerics.Vector<float>(x, b + a);
                            vmax = System.Numerics.Vector.Max(vmax, System.Numerics.Vector.Abs(acc));
                        }
                        for (; b < n; b++)
                        {
                            float sv = 0f;
                            for (int a = 0; a < TpFase; a++) sv += x[b + a] * c[a];
                            if (sv < 0) sv = -sv;
                            if (sv > t) t = sv;
                        }
                    }
                }
                for (int k = 0; k < W; k++) if (vmax[k] > t) t = vmax[k];
                tp = t;
            }
            // la historia: los ultimos h cuadros
            Array.Copy(hL, n, hL, 0, h); if (canales == 2) Array.Copy(hR, n, hR, 0, h);
            hN = 0;
        }
        private void Fft()
        {
            float[] w = hann; int[] bb = miBinBanda;
            double et = 0;
            for (int ch = 0; ch < 2; ch++)
            {
                if (ch == 1 && soloUno)
                {   // (la 55, PH) el derecho es el izquierdo: su espectro es el que ya esta en re e im (se suma otra vez, abajo, en el mismo orden), y su energia
                    float[] u = fL;
                    for (int i = 0; i < FftN; i++) et += u[i] * (double)u[i];
                }
                else
                {
                    float[] s = ch == 0 ? fL : fR;
                    for (int i = 0; i < FftN; i++) { re[i] = s[i] * w[i]; im[i] = 0; et += s[i] * (double)s[i]; }
                    RocolaOsFft.Hace(re, im, false);
                }
                for (int k = 1; k <= FftN / 2; k++)
                {
                    double q = re[k] * re[k] + im[k] * im[k];
                    pw[k] = ch == 0 ? q : pw[k] + q;
                    int b = bb[k];
                    if (b >= 0) bandas[b] += q;
                }
            }
            // el corte de agudos de esta FFT, si hay musica (mas de -60 dBFS)
            if (et > 2.0 * FftN * 1e-6) { float c = Acantilado(pw, tasa, FftN); if (c > 0f) cortes.Add(c); }
        }

        // LO MEDIDO (con lo que falte del ultimo trozo). 'm' se rellena: Lufs, TpDb, PicoDb, Lra, Tercios, Segundos.
        internal void Cierra(RocolaOsMedidaNueva m)
        {
            // el ultimo trozo, con ceros detras (la cancion se acaba ahi)
            for (int k = 0; k < TpFase / 2; k++) { hL[TpFase - 1 + hN] = 0f; hR[TpFase - 1 + hN] = 0f; if (++hN == TpTrozo) Trozo(); }
            if (hN > 0) Trozo();
            // (un subbloque de 100 ms a medias no cuenta: BS.1770 solo con bloques enteros)
            m.Segundos = cuadros / (double)tasa;
            m.PicoDb = Db(pico);
            m.TpDb = Math.Max(m.PicoDb, Db(tp));
            m.Lufs = Integrada();
            m.Lra = Lra();
            Utiles(m);
            double tot = 0; for (int b = 0; b < bandas.Length; b++) tot += bandas[b];
            if (tot > 0)
            {
                float[] t = new float[bandas.Length];
                for (int b = 0; b < bandas.Length; b++) t[b] = (float)Math.Max(-99.0, 10.0 * Math.Log10(Math.Max(1e-30, bandas[b] / tot)));
                m.Tercios = t;
            }
            else m.Tercios = null;
            // los picos de las sondas del EQ del dueno (dBFS) y el corte de agudos (el percentil 90 de las FFT con musica)
            float[] pe = new float[EcualizadorDueno.Bandas];
            for (int b = 0; b < pe.Length; b++) pe[b] = sondaVale[b] ? (float)Math.Max(-200.0, Db((float)sondaPico[b])) : -200f;
            m.PicosEq = pe;
            if (cortes.Count >= CorteMinFft) { List<float> c = new List<float>(cortes); c.Sort(); m.CorteHz = c[(int)Math.Floor(0.9 * (c.Count - 1))]; }
            else m.CorteHz = 0f;
        }
        internal static double Db(float lin) { return lin > 1e-10f ? 20.0 * Math.Log10(lin) : -200.0; }
        private double Bloque(int k)   // la potencia del bloque de 400 ms que acaba en el subbloque k (k >= 3)
        {
            double e = 0; long n = 0;
            for (int j = k - 3; j <= k; j++) { e += subE100[j]; n += subN100[j]; }
            return n > 0 ? e / n : 0;
        }
        internal double Integrada()
        {
            int nb = subE100.Count;
            if (nb < 4) return double.NegativeInfinity;
            double abs = MedidorBs1770.Potencia(MedidorBs1770.PuertaAbsoluta);
            double s = 0; int n = 0;
            for (int k = 3; k < nb; k++) { double p = Bloque(k); if (p > abs) { s += p; n++; } }
            if (n == 0) return double.NegativeInfinity;
            double rel = Math.Max(abs, s / n * Math.Pow(10.0, MedidorBs1770.PuertaRelativa / 10.0));
            s = 0; n = 0;
            for (int k = 3; k < nb; k++) { double p = Bloque(k); if (p > rel) { s += p; n++; } }
            return n > 0 ? MedidorBs1770.Lkfs(s / n) : double.NegativeInfinity;
        }
        // (28-11-2026, la fase 2 del borrado) DONDE EMPIEZA Y ACABA DE VERDAD (como MedidorBs1770.Utiles de XP, algoritmo 6): el primer y el ultimo
        // bloque de 400 ms a menos de 20 LU de la integrada (y sobre la puerta absoluta); en s. La frontera continua de un disco en la sustitucion
        internal const double UtilBajoLu = 20.0;
        private void Utiles(RocolaOsMedidaNueva m)
        {
            m.InicioUtil = m.FinUtil = float.NaN;
            int nb = subE100.Count;
            if (nb < 4 || double.IsInfinity(m.Lufs) || double.IsNaN(m.Lufs)) return;
            double umbral = Math.Max(MedidorBs1770.Potencia(m.Lufs - UtilBajoLu), MedidorBs1770.Potencia(MedidorBs1770.PuertaAbsoluta));
            int primero = -1, ultimo = -1;
            for (int k = 3; k < nb; k++) if (Bloque(k) >= umbral) { if (primero < 0) primero = k; ultimo = k; }
            if (ultimo < 0) return;
            m.InicioUtil = (float)Math.Round((primero - 3) / 10.0, 1);
            m.FinUtil = (float)Math.Round(Math.Min(m.Segundos, (ultimo + 1) / 10.0), 1);
        }
        internal double Lra()
        {
            int nb = subE100.Count;
            if (nb < 30) return -1.0;
            double abs = MedidorBs1770.Potencia(MedidorBs1770.PuertaAbsoluta);
            List<double> v = new List<double>();
            double e = 0; long n = 0;
            for (int k = 0; k < nb; k++)
            {
                e += subE100[k]; n += subN100[k];
                if (k >= 30) { e -= subE100[k - 30]; n -= subN100[k - 30]; }
                if (k >= 29 && n > 0) { double p = e / n; if (p > abs) v.Add(p); }
            }
            if (v.Count == 0) return -1.0;
            double s = 0; foreach (double p in v) s += p;
            double rel = s / v.Count * Math.Pow(10.0, MedidorBs1770.LraPuertaRelativa / 10.0);
            List<double> q = new List<double>();
            foreach (double p in v) if (p > rel) q.Add(MedidorBs1770.Lkfs(p));
            if (q.Count == 0) return -1.0;
            q.Sort();
            double bajo = q[(int)Math.Round(0.10 * (q.Count - 1))], alto = q[(int)Math.Round(0.95 * (q.Count - 1))];
            return alto - bajo;
        }
    }

    // LO QUE SALE DEL DECODIFICADOR, PARA LOS ARREGLOS FIJOS
    // EL CANAL INVERTIDO (1-12-2026): con el modo billar la cancion se hace mono, (L + R)/2, y equivocarse en CUALQUIERA de los dos sentidos
    // cancela lo que va al centro (la voz). Hay grabaciones raras (falso estereo, masters con el grave desfasado) con el grave en contrafase y
    // la voz en fase: ahi voltear el derecho es justo lo que NO hay que hacer. Por eso se voltea solo si se cumplen LAS DOS cosas: (1) la
    // correlacion del GRAVE (bajo 150 Hz) entre izquierda y derecha es de -0,6 o menos y hay grave de verdad (lo de antes), y (2) en TODA LA
    // BANDA el lado gana al centro: la suma de l*r de la cancion entera es NEGATIVA (E_lado > E_centro <=> eLR < 0, porque lado = (l - r)/2
    // y centro = (l + r)/2). La ficha guarda lo mismo como LadoDb (> 0 <=> eLR < 0): una marca vieja con LadoDb <= 0 se revisa
    // (RocolaOsInvertidoRevisa).
    internal sealed partial class RocolaOsCrudo
    {
        internal const double MudoDb = 30.0;            // un canal 30 dB o mas por debajo de la cancion entera
        internal const double InvertidoR = -0.6;        // la correlacion del grave, de -0,6 o menos
        internal const double GraveMinimo = 1e-5;       // (-50 dBFS) con grave de verdad
        internal const double ContinuaMinima = 0.00316; // (-50 dBFS, como DcHay de ArreglaGrabacion) menos no se resta (no se oye y costaria una segunda pasada)
        private double sL, sR, eL, eR, eLR, bLR, bLL, bRR;
        private long n;
        private readonly double c0, c1, c2, d1, d2;
        private double l1, l2, ly1, ly2, r1, r2, ry1, ry2;
        // (28-11-2026, para borrar el repaso de XP en la fase 2: CADENA_NUEVA.md, «La cadena vieja borrada») EL MAPA DE SILENCIOS (bloques de 100 ms
        // con su pico, -60 dBFS: PicosBloques.Mapa de XP, la misma cuenta) y EL ZUMBIDO de 50/60 Hz (MedidorZumbido de XP, T6), de lo crudo
        private readonly PicosBloques mapa; private readonly MedidorZumbido zumbido; private readonly int tasaC;
        internal RocolaOsCrudo(int tasa)
        {
            tasaC = Math.Max(1, tasa); mapa = new PicosBloques(tasaC, 2); zumbido = new MedidorZumbido(tasaC, 2);
            double w = Math.Tan(Math.PI * 150.0 / Math.Max(8000, tasa)), q = Math.Sqrt(0.5), k = w * w, a0 = 1 + w / q + k;
            c0 = k / a0; c1 = 2 * k / a0; c2 = k / a0; d1 = 2 * (k - 1) / a0; d2 = (1 - w / q + k) / a0;
        }
        internal void Procesa(float[] x, int o, int cuantos)
        {
            int fin = o + (cuantos & ~1);
            if (ProcesaJunto(x, o, fin)) return;   // (la 67: con el zumbido en un recorrido, RocolaOs.Medida67.cs)
            for (int i = o; i < fin; i += 2)
            {
                double l = x[i], r = x[i + 1];
                sL += l; sR += r; eL += l * l; eR += r * r; eLR += l * r;
                double yl = c0 * l + c1 * l1 + c2 * l2 - d1 * ly1 - d2 * ly2; l2 = l1; l1 = l; ly2 = ly1; ly1 = yl;
                double yr = c0 * r + c1 * r1 + c2 * r2 - d1 * ry1 - d2 * ry2; r2 = r1; r1 = r; ry2 = ry1; ry1 = yr;
                bLR += yl * yr; bLL += yl * yl; bRR += yr * yr;
                n++;
            }
            if (Math.Abs(ly1) < 1e-25) { ly1 = ly2 = 0; } if (Math.Abs(ry1) < 1e-25) { ry1 = ry2 = 0; }
            if (fin > o) { mapa.Procesa(x, o, fin - o); zumbido.Procesa(x, o, fin - o); }
        }
        // el mapa de silencios y el zumbido a la medida (m.Silencios, m.ZumbidoMedido)
        internal void Silencios(RocolaOsMedidaNueva m)
        {
            m.Silencios = mapa.Mapa(n); m.ConSilencios = m.Silencios.Valido;
            int hz; float sob;
            m.ZumbidoMedido = zumbido.Resultado(out hz, out sob) ? hz : 0;
        }
        // los arreglos que necesita
        internal void Arreglos(RocolaOsMedidaNueva m)
        {
            m.CanalMudo = -1; m.Invertido = false; m.ContinuaL = 0f; m.ContinuaR = 0f;
            if (n < 4410) return;
            double el = eL / n, er = eR / n, tot = 0.5 * (el + er);
            double umbral = tot * Math.Pow(10.0, -MudoDb / 10.0);
            if (tot > 1e-8)
            {
                if (el <= umbral && er > el) m.CanalMudo = 0;
                else if (er <= umbral && el > er) m.CanalMudo = 1;
            }
            double cl = sL / n, cr = sR / n;
            if (Math.Abs(cl) >= ContinuaMinima) m.ContinuaL = (float)cl;
            if (Math.Abs(cr) >= ContinuaMinima) m.ContinuaR = (float)cr;
            if (m.CanalMudo < 0 && (bLL + bRR) / (2.0 * n) > GraveMinimo)
            {
                double rr = bLR / Math.Sqrt(Math.Max(1e-30, bLL * bRR));
                if (rr <= InvertidoR && eLR < 0.0) m.Invertido = true;   // (1-12-2026: y que en toda la banda el lado gane al centro)
            }
            if (m.CanalMudo == 0) m.ContinuaL = 0f;   // (lo de un canal mudo no se resta: se copia el otro)
            if (m.CanalMudo == 1) m.ContinuaR = 0f;
        }
        internal double Correlacion { get { return bLR / Math.Sqrt(Math.Max(1e-30, bLL * bRR)); } }
    }

    // UNA FFT COMPLEJA DE BASE 2 (en doble, en su sitio; la inversa divide entre n). Para el medidor y el grave al centro.
    internal static class RocolaOsFft
    {
        private static readonly object cerrojo = new object();
        private static readonly Dictionary<int, double[]> tablas = new Dictionary<int, double[]>();
        private static readonly Dictionary<int, int[]> inversos = new Dictionary<int, int[]>();
        private static void Tablas(int n, out double[] t, out int[] br)
        {
            lock (cerrojo)
            {
                if (!tablas.TryGetValue(n, out t))
                {
                    t = new double[n];   // cos de 0..n/2-1 y sen de 0..n/2-1
                    for (int k = 0; k < n / 2; k++) { t[k] = Math.Cos(2 * Math.PI * k / n); t[n / 2 + k] = Math.Sin(2 * Math.PI * k / n); }
                    tablas[n] = t;
                    int bits = 0; while ((1 << bits) < n) bits++;
                    int[] b = new int[n];
                    for (int i = 0; i < n; i++) { int r = 0; for (int q = 0; q < bits; q++) if ((i & (1 << q)) != 0) r |= 1 << (bits - 1 - q); b[i] = r; }
                    inversos[n] = b;
                }
                br = inversos[n];
            }
        }
        // (30-11-2026, rendimiento) LOS GIROS CONTIGUOS POR ETAPA, SIN CANDADO, SIN LA DECISION IDA/VUELTA EN CADA MARIPOSA. Son los MISMOS valores de la
        // tabla de siempre (t[k * paso] para el coseno, t[n/2 + k * paso] para el seno, y su negado para la ida: «-x» exacto, ceros con signo
        // incluidos), copiados una vez en el orden en que se leen; las operaciones en coma flotante son las mismas y en el mismo orden.
        // La etapa de 'half' mariposas empieza en half - 1 de cada arreglo (1 + 2 + 4 + ... = half - 1).
        private static int[] CambiosDe(int[] br) { List<int> l = new List<int>(br.Length); for (int i = 0; i < br.Length; i++) if (br[i] > i) { l.Add(i); l.Add(br[i]); } return l.ToArray(); }   // (la 60)
        private sealed class Plan { internal int[] Cambios; internal double[] Cos, SenVuelta, SenIda; }
        private static readonly Plan[] planes = new Plan[32];
        private static Plan PlanDe(int n, int bits)
        {
            Plan p = System.Threading.Volatile.Read(ref planes[bits]);
            if (p != null) return p;
            double[] t; int[] br;
            Tablas(n, out t, out br);
            p = new Plan { Cambios = CambiosDe(br), Cos = new double[Math.Max(1, n - 1)], SenVuelta = new double[Math.Max(1, n - 1)], SenIda = new double[Math.Max(1, n - 1)] };
            int h2 = n / 2;
            for (int half = 1; half < n; half <<= 1)
            {
                int paso = n / (half << 1);
                for (int k = 0; k < half; k++)
                {
                    p.Cos[half - 1 + k] = t[k * paso];
                    p.SenVuelta[half - 1 + k] = t[h2 + k * paso];
                    p.SenIda[half - 1 + k] = -t[h2 + k * paso];
                }
            }
            System.Threading.Volatile.Write(ref planes[bits], p);
            return p;
        }
        internal static void Hace(double[] re, double[] im, bool inversa)
        {
            int n = re.Length;
            if (n < 2 || (n & (n - 1)) != 0) { HaceViejo(re, im, inversa); return; }
            int bits = 0; while ((1 << bits) < n) bits++;
            Plan pl = PlanDe(n, bits);
            int[] ca = pl.Cambios;
            for (int c = 0; c + 1 < ca.Length; c += 2) { int i = ca[c], j = ca[c + 1]; double a = re[i]; re[i] = re[j]; re[j] = a; a = im[i]; im[i] = im[j]; im[j] = a; }   // (la 60) los mismos cambios, ya apuntados: sin preguntar punto por punto
            double[] cs = pl.Cos, sn = inversa ? pl.SenVuelta : pl.SenIda;
            if (RocolaOsFft67.Puede(n) && im.Length >= n)   // (la 67: RocolaOs.Fft67.cs)
            {
                unsafe { fixed (double* pr = re, pi = im) { RocolaOsFft67.Dos(pr, pi, n, cs, sn); RocolaOsFft67.Resto(pr, pi, cs, sn, n); } }
            }
            else
            for (int size = 2; size <= n; size <<= 1)
            {
                int half = size >> 1, o = half - 1;
                if (RocolaOsFftVectores.DosEtapas(re, im, cs, sn, n, half)) { size <<= 1; continue; }   // (la 59) esta y la siguiente de una pasada
                if (RocolaOsFftVectores.Etapa(re, im, cs, sn, n, half)) continue;   // (la 55, PH: de cuatro en cuatro con AVX, las mismas cuentas; RocolaOs.FftVectores.cs)
                for (int i = 0; i < n; i += size)
                    for (int j = i, k = o; j < i + half; j++, k++)
                    {
                        double wr = cs[k], wi = sn[k];
                        int b = j + half;
                        double tr = re[b] * wr - im[b] * wi, ti = re[b] * wi + im[b] * wr;
                        re[b] = re[j] - tr; im[b] = im[j] - ti; re[j] += tr; im[j] += ti;
                    }
            }
            if (inversa) { double s = 1.0 / n; for (int i = 0; i < n; i++) { re[i] *= s; im[i] *= s; } }
        }
        // la de antes, para un largo que no es potencia de 2 (nunca se usa asi) y para la prueba que la compara
        internal static void HaceViejo(double[] re, double[] im, bool inversa)
        {
            int n = re.Length;
            double[] t; int[] br;
            Tablas(n, out t, out br);
            for (int i = 0; i < n; i++) { int j = br[i]; if (j > i) { double a = re[i]; re[i] = re[j]; re[j] = a; a = im[i]; im[i] = im[j]; im[j] = a; } }
            int h2 = n / 2;
            for (int size = 2; size <= n; size <<= 1)
            {
                int half = size >> 1, paso = n / size;
                for (int i = 0; i < n; i += size)
                    for (int j = i, k = 0; j < i + half; j++, k += paso)
                    {
                        double wr = t[k], wi = inversa ? t[h2 + k] : -t[h2 + k];
                        int b = j + half;
                        double tr = re[b] * wr - im[b] * wi, ti = re[b] * wi + im[b] * wr;
                        re[b] = re[j] - tr; im[b] = im[j] - ti; re[j] += tr; im[j] += ti;
                    }
            }
            if (inversa) { double s = 1.0 / n; for (int i = 0; i < n; i++) { re[i] *= s; im[i] *= s; } }
        }
    }
}
