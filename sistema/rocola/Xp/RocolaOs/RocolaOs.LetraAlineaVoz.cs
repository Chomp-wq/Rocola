// LA LETRA ALINEADA CON LA VOZ: LAS CUENTAS (la 55, encargo L; la peticion del dueno del 7-12-2026 «Busca una forma de que las letras de las
// canciones se sincronicen perfectamente con el audio» y su decision «Un pequeno adelanto, Alinear con la voz», AGENTS.md). SIN IA: solo
// procesamiento de la senal, sin modelos entrenados ni reconocimiento de voz. Puras: ni hilos, ni archivos, ni la pantalla (la prueba las corre
// con senales inventadas: RocolaOs.LetraAlineaPrueba.cs; el hilo, la tabla y lo que se ve: RocolaOs.LetraAlinea.cs).
//
// 1. LA CURVA DE «HAY VOZ» (RocolaOsVozCurva), por trozos de lo que da el descompresor (estereo entrelazado, coma flotante):
//    - cada canal pasa por un paso bajo de Butterworth de 4.o orden (dos biquads) a 0,345 de la tasa diezmada y se diezma a unos 11 kHz (44,1 kHz
//      entre 4): asi la FFT es de 256 puntos (23 ms) en vez de 1024;
//    - cada ~10 ms (unos 100 cuadros por segundo) una FFT compleja de los dos canales a la vez (izquierda en la parte real, derecha en la
//      imaginaria) con ventana de Hann; de ahi cada canal y, en cada casilla de 500 Hz a 3,5 kHz, LO DEL CENTRO: c = (|L| + |R| - |L - R|) / 2
//      (lo que tienen en comun los dos canales: una fuente al centro da |L|; una del todo a un lado, 0; asi lo de los lados se resta). Desde
//      500 Hz y no desde 200: debajo viven el bajo y sus armonicos, que tambien van al centro;
//    - E[t]: la energia del centro en esa banda, en dB; H[t]: LO ESTABLE que es (la correlacion del espectro del centro, en logaritmo, con el de
//      hace 20 ms: una vocal sostiene sus armonicos y da cerca de 1; el redoble, los platillos y el ruido cambian al azar y dan cerca de 0).
//    Memoria: dos arreglos de float por cuadro (de ArrayPool: 24 000 cuadros en una cancion de 4 min, 256 KB los dos) y unos pocos de 256;
//    nada mas crece con la cancion. Lo leido del archivo va por trozos (no se copia entero a memoria).
//
// 2. LA ALINEACION (RocolaOsAlineaCalcula.Alinea) de una letra SINCRONIZADA (tiempo de cada renglon), con 4 versos o mas:
//    a. LA VOZ: E con lo inestable bajado (hasta 17 dB: 10 log10 de (H - 0,25) / 0,45 entre 0,02 y 1, lo estable de ese cuadro o de los dos de
//       despues, para no retrasar el principio de una silaba); A[t], la voz normalizada (0 a 1: del percentil 20 al 97, sin contar el silencio
//       digital) y suavizada en 50 ms. Si de lo bajo a lo alto hay menos de 8 dB, no hay voz que se distinga: SIN CAMBIOS.
//    b. LAS ENTRADAS DE LA VOZ: donde lo de los 0,2 s de despues menos lo de los 0,2 s de antes es un maximo, de 0,2 o mas, con voz despues
//       (A media de 0,4 o mas), afinadas a donde la energia llega a la mitad de su subida. LAS DE VERSO: las que vienen tras callar (lo de los
//       0,2 s de despues menos lo de los 0,4 s de antes, de 0,35 o mas: una palabra a media frase no cuenta).
//    c. EL DESFASE GLOBAL (la letra de otra version), de -30 a +30 s cada 10 ms: cuantos versos caen a 80 ms o menos de una entrada de verso. Con
//       la letra de ESTA cancion sale UN pico alto; con la de otra, otro tempo o sin voz, lo que cae por azar, parecido en todos los desfases.
//       Si a 80 ms no hay pico, se prueba a 250 ms (una letra hecha con prisa). Despues, fino: la mediana de lo que separa cada verso de la
//       entrada de verso mas cercana (a 0,5 s o menos del pico).
//    d. SEGURO O NO (todo hace falta; si no, LA LETRA SE QUEDA COMO VIENE): en el pico, 4 versos o mas y el 35 % o mas de los que tienen texto;
//       el pico 1,6 veces o mas lo mas alto a mas de 1 s de el, y 6 desviaciones o mas sobre la media de todos los desfases; el fino de acuerdo
//       con el pico; 3 versos o mas (y el 35 %) cuadrando a 0,3 s o menos, lo tipico que se separan de 0,15 s o menos y el 60 % o mas de los que
//       tienen una entrada cerca; la deriva de principio a fin (Theil-Sen) de 0,3 s o menos y las dos mitades de la letra de acuerdo a 0,2 s
//       (otro tempo, una version en vivo o la letra de otra cancion no lo cumplen).
//    e. CADA VERSO, solo si la voz es CLARA (lo fuerte de las entradas de los versos 1,3 veces o mas lo de las entradas de verso que no son de
//       ningun verso, su percentil 75; 1,4 con una letra hecha con prisa -el desfase salio a 250 ms o menos de la mitad de los versos cae a
//       60 ms de una entrada de la voz-: con la voz baja en la mezcla o todo al centro, el desfase global si
//       vale pero mover un verso suelto seria adivinar) y solo un verso CLARAMENTE FUERA DE SITIO (con el desfase global no hay una entrada de la
//       voz a 60 ms ni ahi parece empezar nada): a la entrada de verso mas fuerte en +-0,7 s, si es tan fuerte como las de los versos que ya
//       cuadraron (0,8 de su mediana), si las demas de la ventana no llegan a 0,6 de ella, si no se cruza con sus vecinos (0,2 s), si ahi parece
//       empezar algo mucho mejor (0,3 mas) y, hacia despues, si donde esta la voz no canta ya (la mitad de lo que canta en la elegida o menos:
//       si ya canta, la de despues es una pausa dentro del verso).
//    f. CADA PALABRA a su silaba: los nucleos de la voz dentro del verso (maximos de la voz separados 80 ms o mas y con 3 dB de valle entre dos,
//       a no mas de 10 dB del mas fuerte); SOLO si salen tantos como silabas tiene el texto (RocolaOsLetraPalabras.Silabas); si no, el reparto
//       por silabas de hoy (con el tiempo del verso ya corregido). Si la letra trae el tiempo de cada palabra (LRCLIB con hasWordSync), esas se
//       mueven con su verso y nada mas.
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rocola
{
    // ------------------------------------------------------------------ 1. LA CURVA
    internal sealed class RocolaOsVozCurva : IDisposable
    {
        internal const int MaxSegundos = 1200;              // (20 min: lo de despues no se mide)
        internal const double BandaBajaHz = 500, BandaAltaHz = 3500;   // (desde 500 Hz: debajo viven los armonicos del bajo, que va al centro como la voz)
        private readonly int tasa, canales, diez, tasaD, nfft, hop, kLo, kHi, nk;
        private readonly double[] ventana, re, im, ringL, ringR, peso;
        private readonly double[][] logs;                  // el espectro del centro (en log) de los tres ultimos cuadros
        private readonly double[] bq = new double[10];     // las dos etapas: b0 b1 b2 a1 a2 cada una
        private double sL1a, sL1b, sL2a, sL2b, sR1a, sR1b, sR2a, sR2b;   // el estado de los biquads (forma traspuesta II)
        private int fase, escrito, desdeHop, cuadros;
        private float[] e, f;
        private readonly int maxCuadros;

        internal int N { get { return cuadros; } }
        internal float[] E { get { return e; } }              // dB: la energia del centro de 500 Hz a 3,5 kHz
        internal float[] H { get { return f; } }              // 0 a 1: lo estable que es (la voz cerca de 1; el redoble y el ruido cerca de 0)
        internal double Periodo { get { return (double)hop / tasaD; } }   // s por cuadro
        internal double T0 { get { return nfft * 0.5 / tasaD; } }        // el tiempo (s) del centro del primer cuadro
        internal double Tiempo(int i) { return T0 + i * Periodo; }
        internal int Cuadro(double t) { return (int)Math.Round((t - T0) / Periodo); }
        internal int Tasa { get { return tasa; } }

        // tasa: la del audio; canales: 1 o 2 (entrelazado); segundos: lo que dura, si se sabe (0: crece)
        internal RocolaOsVozCurva(int tasa, int canales, double segundos)
        {
            this.tasa = Math.Max(4000, tasa); this.canales = Math.Max(1, Math.Min(2, canales));
            diez = Math.Max(1, (int)Math.Round(this.tasa / 11025.0));
            tasaD = this.tasa / diez;
            nfft = 256; while (nfft < 0.02 * tasaD) nfft <<= 1;
            hop = Math.Max(1, (int)Math.Round(tasaD / 100.0));
            kLo = Math.Max(1, (int)Math.Ceiling(BandaBajaHz * nfft / tasaD));
            kHi = Math.Min(nfft / 2 - 1, (int)Math.Floor(BandaAltaHz * nfft / tasaD));
            nk = Math.Max(1, kHi - kLo + 1);
            ventana = new double[nfft]; re = new double[nfft]; im = new double[nfft]; ringL = new double[nfft]; ringR = new double[nfft];
            logs = new double[][] { new double[nk], new double[nk], new double[nk] }; peso = new double[nk];
            for (int i = 0; i < nfft; i++) ventana[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / nfft);
            for (int k = 0; k < nk; k++)
            {   // (lo de 600 Hz a 3 kHz pesa entero; los bordes de la banda, la mitad)
                double hz = (kLo + k) * (double)tasaD / nfft;
                peso[k] = hz < 600 ? 0.5 + 0.5 * (hz - BandaBajaHz) / 100.0 : hz > 3000 ? 1.0 - 0.5 * (hz - 3000) / 500.0 : 1.0;
                if (peso[k] < 0.5) peso[k] = 0.5; if (peso[k] > 1) peso[k] = 1;
            }
            Biquad(0, 0.54119610, (diez > 1 ? 0.345 * tasaD : 0.45 * tasaD) / this.tasa);
            Biquad(5, 1.30656296, (diez > 1 ? 0.345 * tasaD : 0.45 * tasaD) / this.tasa);
            maxCuadros = (int)(MaxSegundos * 100.0 * tasaD / (hop * 100.0)) + 4;
            int inicial = segundos > 0 ? Math.Min(maxCuadros, (int)(segundos * tasaD / hop) + 64) : 8192;
            e = ArrayPool<float>.Shared.Rent(Math.Max(256, inicial)); f = ArrayPool<float>.Shared.Rent(Math.Max(256, inicial));
        }
        // un paso bajo de 2.o orden (RBJ) en la etapa que empieza en o: fc relativa a la tasa de entrada
        private void Biquad(int o, double q, double fc)
        {
            double w = 2 * Math.PI * Math.Min(0.49, fc), cs = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al;
            bq[o] = (1 - cs) / 2 / a0; bq[o + 1] = (1 - cs) / a0; bq[o + 2] = (1 - cs) / 2 / a0; bq[o + 3] = -2 * cs / a0; bq[o + 4] = (1 - al) / a0;
        }

        // UN TROZO de muestras (entrelazadas): n floats
        internal void Procesa(float[] x, int o, int n)
        {
            if (cuadros >= maxCuadros) return;
            int paso = canales;
            double b0 = bq[0], b1 = bq[1], b2 = bq[2], a1 = bq[3], a2 = bq[4], c0 = bq[5], c1 = bq[6], c2 = bq[7], d1 = bq[8], d2 = bq[9];
            for (int i = o, fin = o + n - paso + 1; i < fin; i += paso)
            {
                double l = x[i], r = canales > 1 ? x[i + 1] : l;
                // (dos biquads por canal, forma traspuesta II)
                double y = b0 * l + sL1a; sL1a = b1 * l - a1 * y + sL1b; sL1b = b2 * l - a2 * y;
                double z = c0 * y + sL2a; sL2a = c1 * y - d1 * z + sL2b; sL2b = c2 * y - d2 * z;
                double yr = b0 * r + sR1a; sR1a = b1 * r - a1 * yr + sR1b; sR1b = b2 * r - a2 * yr;
                double zr = c0 * yr + sR2a; sR2a = c1 * yr - d1 * zr + sR2b; sR2b = c2 * yr - d2 * zr;
                if (++fase < diez) continue;
                fase = 0;
                int p = escrito % nfft;
                ringL[p] = z; ringR[p] = zr; escrito++;
                // (el primer cuadro sale al llenarse la ventana; desde ahi, cada hop: el cuadro i va de i*hop a i*hop + nfft)
                if (escrito < nfft) continue;
                if (escrito == nfft || ++desdeHop >= hop) { desdeHop = 0; HazCuadro(); if (cuadros >= maxCuadros) return; }
            }
        }
        private void HazCuadro()
        {
            int ini = escrito - nfft;
            for (int i = 0; i < nfft; i++)
            {
                int p = (ini + i) % nfft;
                re[i] = ringL[p] * ventana[i]; im[i] = ringR[p] * ventana[i];
            }
            RocolaOsFft.Hace(re, im, false);
            double v = 0, eps = 1e-4 * nfft, eps2 = eps * eps;
            double[] lg = logs[cuadros % 3], lg2 = logs[(cuadros + 1) % 3];   // (el de ahora y el de hace dos cuadros: 20 ms, sin solaparse casi)
            double sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
            for (int k = 0; k < nk; k++)
            {
                int a = kLo + k, b = nfft - a;
                double lr = (re[a] + re[b]) * 0.5, li = (im[a] - im[b]) * 0.5;      // L
                double rr = (im[a] + im[b]) * 0.5, ri = -(re[a] - re[b]) * 0.5;     // R
                double ml = Math.Sqrt(lr * lr + li * li), mr = Math.Sqrt(rr * rr + ri * ri);
                double dr = lr - rr, di = li - ri, md = Math.Sqrt(dr * dr + di * di);
                double c = (ml + mr - md) * 0.5; if (c < 0) c = 0;
                double pw = c * c;
                v += peso[k] * pw;
                double x = Math.Log(pw + eps2), y = lg2[k];
                lg[k] = x;
                sx += x; sy += y; sxx += x * x; syy += y * y; sxy += x * y;
            }
            // LO ESTABLE: la correlacion del espectro del centro (en log) con el de hace 20 ms. La voz (armonicos que siguen) da cerca de 1; el
            // redoble, los platillos y el ruido, cerca de 0 (su espectro cambia al azar de un cuadro al otro)
            double h = 0;
            if (cuadros >= 2)
            {
                double vx = sxx - sx * sx / nk, vy = syy - sy * sy / nk;
                if (vx > 1e-9 && vy > 1e-9) h = (sxy - sx * sy / nk) / Math.Sqrt(vx * vy);
                if (h < 0) h = 0;
            }
            double db = 10.0 * Math.Log10(v / nk + 1e-12);
            if (cuadros >= e.Length) Crece();
            e[cuadros] = (float)db; f[cuadros] = (float)h; cuadros++;
        }
        private void Crece()
        {
            int n = Math.Min(maxCuadros, e.Length * 2);
            float[] e2 = ArrayPool<float>.Shared.Rent(n), f2 = ArrayPool<float>.Shared.Rent(n);
            Array.Copy(e, e2, cuadros); Array.Copy(f, f2, cuadros);
            ArrayPool<float>.Shared.Return(e); ArrayPool<float>.Shared.Return(f);
            e = e2; f = f2;
        }
        public void Dispose()
        {
            if (e != null) { ArrayPool<float>.Shared.Return(e); e = null; }
            if (f != null) { ArrayPool<float>.Shared.Return(f); f = null; }
            cuadros = 0;
        }
    }

    // ------------------------------------------------------------------ LO QUE SALE: el desfase, el tiempo de cada renglon y de cada palabra
    internal sealed class RocolaOsAlineado
    {
        internal bool Seguro;                 // false: la letra se queda como viene
        internal string Porque = "";          // (la bitacora y la prueba)
        internal double Global;               // s (positivo: la letra va mas tarde)
        internal double[] Tiempos;            // los renglones ya corregidos (todos, tambien los vacios)
        internal RocolaOsLetraPal[] Palabras; // las palabras de cada verso (null: las de la letra movidas o el reparto estimado)
        internal int Confianza;               // 0 a 100
        internal int Movidos, ConPalabras, Versos, Cuadran;
        internal double Grueso, R1, R2;       // (la bitacora) el desfase grueso y su correlacion, y la segunda mejor
        internal int SPico, Precisos; internal double SOtro, SSigmas, Clara;   // (la bitacora) lo significativo: versos en el pico, lo mas alto lejos de el y cuantas desviaciones
    }

    // ------------------------------------------------------------------ 2. LA ALINEACION
    internal static class RocolaOsAlineaCalcula
    {
        // (los umbrales: ver el comentario de arriba y el informe; prudentes a proposito: mas vale dejar la letra como viene)
        internal const double RangoMinDb = 8, RangoMaxDb = 30;   // (A va de lo bajo a lo alto de la voz; un rango de mas de 30 dB se toma de 30)
        internal const int VentanaEntrada = 20;        // cuadros a cada lado (0,2 s)
        internal const double EntradaMin = 0.2, DespuesMin = 0.4;
        internal const double MaxGlobalS = 30, PasoGruesoS = 0.05;
        internal const double LargaMin = 0.35;   // (una entrada «de verso»: la voz callada antes: lo de despues menos lo de los 0,4 s de antes)
        internal const double FinoRadioS = 0.5, CuadraS = 0.3, MadMaxS = 0.15, MitadesMaxS = 0.2, DerivaMaxS = 0.3;
        internal const double FraccionMin = 0.35, CuadranMin = 0.6;
        internal const double VersoRadioS = 0.7, VersoHuecoS = 0.2, VersoYaS = 0.06, VersoFuerteFrac = 0.8, VersoMejoraMin = 0.3, VersoBienMin = 0.15, VozClaraMin = 1.3, VersoGanaFrac = 0.6;
        internal const double VersoYaCantaFrac = 0.5, VozClaraPrisaMin = 1.4;   // (hacia despues solo si donde esta la voz no canta ya: la mitad de lo que canta en la elegida o menos)
        internal const double NucleoSepS = 0.08, NucleoValleDb = 3, NucleoBajoDb = 10;

        private struct Entrada { internal double T, Fuerza, Larga; }   // (Larga: lo de despues menos lo de los 0,4 s de antes: un verso empieza tras callar; una palabra a media frase, no)
        internal static Action<string> Depura;   // (la prueba: lo que va decidiendo)
        private static void D(string s) { Action<string> d = Depura; if (d != null) d(s); }

        // LA ALINEACION de la letra l (sincronizada) con la curva c. total: lo que dura la cancion (s)
        internal static RocolaOsAlineado Alinea(RocolaOsVozCurva c, RocolaOsLetra l, double total)
        {
            RocolaOsAlineado r = new RocolaOsAlineado { Tiempos = l != null ? l.Tiempos : null };
            if (l == null || c == null || !l.Sincronizada || l.Tiempos == null || l.Tiempos.Length != l.Versos.Length) { r.Porque = "sin tiempos"; return r; }
            int n = c.N;
            if (n < 2000) { r.Porque = "cancion corta (" + (n / 100) + " s)"; return r; }
            List<int> conTexto = new List<int>();
            for (int i = 0; i < l.Versos.Length; i++) if (l.Versos[i].Length > 0) conTexto.Add(i);
            r.Versos = conTexto.Count;
            if (conTexto.Count < 4) { r.Porque = "menos de 4 versos"; return r; }
            if (total <= 0) total = c.Tiempo(n - 1);
            float[] a = ArrayPool<float>.Shared.Rent(n), tmp = ArrayPool<float>.Shared.Rent(n + 1), ev = ArrayPool<float>.Shared.Rent(n);
            try
            {
                // a. la voz normalizada
                float lo, hi;
                Voz(c, ev);
                Percentiles(ev, n, tmp, out lo, out hi);
                if (hi - lo < RangoMinDb) { r.Porque = "sin voz que se distinga (" + (hi - lo).ToString("0.0", CultureInfo.InvariantCulture) + " dB)"; return r; }
                float esc = 1f / Math.Min((float)RangoMaxDb, hi - lo);
                for (int i = 0; i < n; i++) { float v = (ev[i] - lo) * esc; tmp[i] = v < 0 ? 0 : v > 1 ? 1 : v; }
                for (int i = 0; i < n; i++)
                {   // (media de 5 cuadros, centrada)
                    double s = 0; int m = 0;
                    for (int k = i - 2; k <= i + 2; k++) if (k >= 0 && k < n) { s += tmp[k]; m++; }
                    a[i] = (float)(s / m);
                }
                // b. las entradas
                List<Entrada> ent = Entradas(a, n, c, tmp, ev);
                if (Depura != null)
                {
                    StringBuilder sb = new StringBuilder("rango " + lo.ToString("0.0", CultureInfo.InvariantCulture) + " a " + hi.ToString("0.0", CultureInfo.InvariantCulture) + " dB; " + ent.Count + " entradas:");
                    foreach (Entrada en in ent) sb.Append(' ').Append(en.T.ToString("0.000", CultureInfo.InvariantCulture)).Append('(').Append(en.Fuerza.ToString("0.00", CultureInfo.InvariantCulture)).Append('/').Append(en.Larga.ToString("0.00", CultureInfo.InvariantCulture)).Append(')');
                    D(sb.ToString());
                }
                // c. el desfase grueso
                double r1, r2; double grueso = Grueso(a, n, c, l, total, out r1, out r2);
                r.Grueso = grueso; r.R1 = r1; r.R2 = r2;
                if (double.IsNaN(grueso)) { r.Porque = "la letra no cuadra con la cancion en ningun desfase"; return r; }
                // LAS ENTRADAS DE VERSO: las que vienen tras callar (Larga de LargaMin o mas; una palabra a media frase no cuenta)
                List<Entrada> ver = new List<Entrada>();
                foreach (Entrada en in ent) if (en.Larga >= LargaMin) ver.Add(en);
                if (Depura != null) { StringBuilder sb = new StringBuilder("entradas de verso:"); foreach (Entrada en in ver) sb.Append(' ').Append(en.T.ToString("0.00", CultureInfo.InvariantCulture)).Append("(").Append(en.Larga.ToString("0.00", CultureInfo.InvariantCulture)).Append(")"); D(sb.ToString()); }
                // (LO SIGNIFICATIVO: con la letra de esta cancion, cuantos versos caen junto a una entrada de verso tiene UN pico alto en un desfase;
                // con la de otra cancion, otro tempo o sin voz, es lo que cae por azar y se parece en todos los desfases. Primero a TauS (una letra
                // bien marcada); si no sale, a TauPrisaS (una letra hecha con prisa, de +-0,25 s por verso))
                double sMedia, sDesv, sOtro; int sPico; double tau = TauS;
                double dPico = Significa(ver, l, conTexto, tau, out sPico, out sOtro, out sMedia, out sDesv);
                if (!Pico(sPico, sOtro, sMedia, sDesv, conTexto.Count))
                {
                    double xm, xd, xo; int xp;
                    double dp2 = Significa(ver, l, conTexto, TauPrisaS, out xp, out xo, out xm, out xd);
                    if (Pico(xp, xo, xm, xd, conTexto.Count)) { tau = TauPrisaS; dPico = dp2; sPico = xp; sOtro = xo; sMedia = xm; sDesv = xd; }
                }
                r.SPico = sPico; r.SOtro = sOtro; r.SSigmas = sDesv > 0 ? (sPico - sMedia) / sDesv : 99;
                D("lo significativo (a " + Math.Round(tau * 1000) + " ms): " + sPico + " versos con el desfase " + dPico.ToString("0.00", CultureInfo.InvariantCulture) + " s; lejos de el, " + sOtro
                    + " como mucho; la media " + sMedia.ToString("0.0", CultureInfo.InvariantCulture) + " +- " + sDesv.ToString("0.0", CultureInfo.InvariantCulture) + " (el grueso de la caja: " + grueso.ToString("0.00", CultureInfo.InvariantCulture) + ")");
                // el fino: alrededor del pico, la mediana de lo que separa cada verso de la entrada de verso mas cercana
                List<double> difs = new List<double>(); List<double> tDif = new List<double>(), fDif = new List<double>();
                foreach (int v in conTexto)
                {
                    double t = l.Tiempos[v] + dPico, mejor = double.NaN, f = 0;
                    foreach (Entrada en in ver) { double d = en.T - t; if (Math.Abs(d) <= FinoRadioS && (double.IsNaN(mejor) || Math.Abs(d) < Math.Abs(mejor))) { mejor = d; f = en.Larga; } }
                    if (!double.IsNaN(mejor)) { difs.Add(dPico + mejor); tDif.Add(l.Tiempos[v]); fDif.Add(f); }
                }
                if (difs.Count < 3) { r.Porque = "solo " + difs.Count + " versos con una entrada de la voz cerca"; return r; }
                double global = Mediana(difs);
                List<double> dev = new List<double>(); int cuadran = 0;
                foreach (double d in difs) { double x = Math.Abs(d - global); dev.Add(x); if (x <= CuadraS) cuadran++; }
                double mad = Mediana(dev);
                r.Cuadran = cuadran;
                // d. seguro o no
                // (la deriva: la pendiente de Theil-Sen de lo que separa cada verso contra su tiempo, por lo que dura la letra: otro tempo la delata)
                List<double> pend = new List<double>();
                for (int i = 0; i < difs.Count; i++)
                    for (int j = i + 1; j < difs.Count; j++)
                        if (Math.Abs(difs[i] - global) <= 2 * CuadraS && Math.Abs(difs[j] - global) <= 2 * CuadraS && Math.Abs(tDif[j] - tDif[i]) > 5) pend.Add((difs[j] - difs[i]) / (tDif[j] - tDif[i]));
                double largo = l.Tiempos[conTexto[conTexto.Count - 1]] - l.Tiempos[conTexto[0]];
                double deriva = pend.Count > 0 ? Math.Abs(Mediana(pend)) * largo : 0;
                // (las dos mitades: la mediana de los que cuadran en la primera y en la segunda mitad de la letra)
                List<double> m1 = new List<double>(), m2 = new List<double>();
                double medio = 0.5 * (l.Tiempos[conTexto[0]] + l.Tiempos[conTexto[conTexto.Count - 1]]);
                for (int i = 0; i < difs.Count; i++) if (Math.Abs(difs[i] - global) <= CuadraS) (tDif[i] < medio ? m1 : m2).Add(difs[i]);
                string no = null;
                if (sPico < Math.Max(4, FraccionMin * conTexto.Count)) no = "solo " + sPico + " de " + conTexto.Count + " versos caen junto a una entrada de la voz";
                else if (sPico < PicoRivalFrac * sOtro) no = "otro desfase cuadra casi igual (" + sPico + " y " + sOtro + " versos)";
                else if (sPico - sMedia < PicoSigmas * sDesv) no = "el pico no se distingue de lo que cae por azar";
                else if (Math.Abs(dPico - global) > tau + 0.05) no = "el pico y la mediana no dicen lo mismo";
                else if (cuadran < 3 || cuadran < FraccionMin * conTexto.Count) no = "solo " + cuadran + " de " + conTexto.Count + " versos cuadran con la voz";
                else if (mad > MadMaxS) no = "los versos no cuadran parejo (" + Ms(mad) + " ms tipico)";
                else if (cuadran < CuadranMin * difs.Count) no = "de los versos con una entrada cerca, solo " + cuadran + " de " + difs.Count + " cuadran";
                else if (pend.Count == 0 || deriva > DerivaMaxS) no = pend.Count == 0 ? "no se puede ver si es del mismo tempo" : "otro tempo: la letra se separa " + Ms(deriva) + " ms de principio a fin";
                else if (m1.Count == 0 || m2.Count == 0 || Math.Abs(Mediana(m1) - Mediana(m2)) > MitadesMaxS)
                    no = "la primera y la segunda mitad no dicen lo mismo" + (m1.Count > 0 && m2.Count > 0 ? " (" + Ms(Mediana(m1)) + " y " + Ms(Mediana(m2)) + " ms)" : "");
                if (no != null) { r.Porque = no; return r; }
                r.Seguro = true; r.Global = Math.Abs(global) < 0.02 ? 0 : global;
                List<double> fs = new List<double>(); for (int i = 0; i < difs.Count; i++) if (Math.Abs(difs[i] - global) <= CuadraS) fs.Add(fDif[i]);
                double fuerte = Mediana(fs);   // (lo fuerte que es una entrada de verso de verdad en esta cancion)
                r.Confianza = (int)Math.Round(100.0 * Math.Min(1.0, cuadran / (double)conTexto.Count) * Math.Max(0.0, 1.0 - mad / (2 * MadMaxS)));
                // e. cada verso a su entrada
                double[] tt = new double[l.Tiempos.Length];
                for (int i = 0; i < tt.Length; i++) tt[i] = l.Tiempos[i] + r.Global;
                // (los versos que con el desfase global ya caen a VersoYaS o menos de una entrada de la voz: para la bitacora)
                foreach (int v in conTexto) foreach (Entrada en in ent) if (Math.Abs(en.T - tt[v]) <= VersoYaS) { r.Precisos++; break; }
                // (LO CLARA QUE ES LA VOZ: lo fuerte de las entradas de los versos contra lo fuerte de las entradas de verso que no son de ningun verso -el
                // acompanamiento-, su percentil 75. Con la voz poco clara -baja en la mezcla, todo al centro- mover un verso suelto seria adivinar: no se mueve
                // ninguno; el desfase global, que sale de todos los versos juntos, si vale)
                List<double> otras = new List<double>();
                foreach (Entrada en in ver) { bool deVerso = false; foreach (int v in conTexto) if (Math.Abs(en.T - tt[v]) <= 0.4) { deVerso = true; break; } if (!deVerso) otras.Add(en.Larga); }
                double ruido = 0; if (otras.Count > 0) { double[] o = otras.ToArray(); Array.Sort(o); ruido = o[(int)(0.75 * (o.Length - 1))]; }
                r.Clara = ruido > 0 ? fuerte / ruido : 9;
                // (UNA LETRA HECHA CON PRISA -el desfase salio a TauPrisaS, o con el menos de la mitad de los versos cae a VersoYaS de una entrada de la
                // voz-: sus versos van de por si +-0,25 s y mover uno pide la voz mas clara, VozClaraPrisaMin; lo encontro el barrido)
                bool prisa = tau == TauPrisaS || r.Precisos < 0.5 * conTexto.Count;
                bool mueve = r.Clara >= (prisa ? VozClaraPrisaMin : VozClaraMin);
                D("precisos: " + r.Precisos + " de " + conTexto.Count + (prisa ? " (hecha con prisa)" : "") + "; la voz clara: " + r.Clara.ToString("0.00", CultureInfo.InvariantCulture) + (mueve ? "" : ": ningun verso se mueve"));
                foreach (int v in conTexto)
                {
                    if (!mueve) break;
                    // SOLO SE MUEVE UN VERSO CLARAMENTE FUERA DE SITIO: con el desfase global no cae junto a una entrada de la voz (de cualquier fuerza, a
                    // VersoYaS o menos) Y donde cae no parece el principio de nada (la voz ya venia cantando, o no canta despues)
                    double t = tt[v], ya = double.NaN, aqui = LargaEn(tmp, n, c, t);
                    foreach (Entrada en in ent) if (Math.Abs(en.T - t) <= VersoYaS && (double.IsNaN(ya) || Math.Abs(en.T - t) < Math.Abs(ya - t))) ya = en.T;
                    if (!double.IsNaN(ya) || aqui >= VersoBienMin)
                    {
                        D("verso " + v + " en " + t.ToString("0.000", CultureInfo.InvariantCulture) + ": se queda (" + (!double.IsNaN(ya) ? "hay una entrada de la voz a " + Math.Round(Math.Abs(ya - t) * 1000).ToString("0", CultureInfo.InvariantCulture) + " ms" : "ahi parece empezar: " + aqui.ToString("0.00", CultureInfo.InvariantCulture)) + ")");
                        continue;
                    }
                    // Y A DONDE: la entrada de verso mas fuerte en +-VersoRadioS, solo si es tan fuerte como las de los versos que ya cuadraron y GANA CLARO
                    // (las demas de la ventana no llegan a VersoGanaFrac de ella); si no, no se sabe cual es y se queda
                    double mejorT = double.NaN, mejorF = 0, segunda = 0;
                    foreach (Entrada en in ver) if (Math.Abs(en.T - t) <= VersoRadioS && en.Larga > mejorF) { mejorF = en.Larga; mejorT = en.T; }
                    foreach (Entrada en in ver) if (Math.Abs(en.T - t) <= VersoRadioS && en.T != mejorT && en.Larga > segunda) segunda = en.Larga;
                    string porque = double.IsNaN(mejorT) ? "sin entrada de verso cerca" : mejorF < VersoFuerteFrac * fuerte ? "la entrada cerca es floja" : segunda >= VersoGanaFrac * mejorF ? "dos entradas cerca: no se sabe cual" : null;
                    if (porque == null)
                    {
                        double antes = v > 0 ? tt[v - 1] : double.NegativeInfinity, despues = v + 1 < tt.Length ? tt[v + 1] : double.PositiveInfinity;
                        if (mejorT <= antes + VersoHuecoS || mejorT >= despues - VersoHuecoS) porque = "se cruzaria con sus vecinos";
                        else if (LargaEn(tmp, n, c, mejorT) < aqui + VersoMejoraMin) porque = "la entrada no es mucho mejor que donde esta";
                        // (HACIA DESPUES, solo si donde esta la voz aun no canta: si ya canta ahi -el verso empezo un poco antes y la entrada de despues es
                        // una pausa dentro del verso-, moverlo lo dejaria peor. Lo encontro el barrido: una letra con prisa, el verso 0,17 s tarde y llevado
                        // a una pausa 0,41 s mas alla)
                        else if (mejorT > t && MediaEn(tmp, n, c, t - 0.1, t + 0.1) >= VersoYaCantaFrac * MediaEn(tmp, n, c, mejorT, mejorT + 0.2)) porque = "la voz ya canta donde esta";
                    }
                    if (porque != null) { D("verso " + v + " en " + t.ToString("0.000", CultureInfo.InvariantCulture) + ": se queda (" + porque + ")"); continue; }
                    D("verso " + v + ": de " + t.ToString("0.000", CultureInfo.InvariantCulture) + " a " + mejorT.ToString("0.000", CultureInfo.InvariantCulture));
                    tt[v] = mejorT; r.Movidos++;
                }
                for (int i = 1; i < tt.Length; i++) if (tt[i] < tt[i - 1]) tt[i] = tt[i - 1];   // (nunca: por si acaso, en orden)
                for (int i = 0; i < tt.Length; i++) if (tt[i] < 0) tt[i] = 0;
                r.Tiempos = tt;
                // f. las palabras
                RocolaOsLetra nueva = new RocolaOsLetra(l.Ruta, l.Proveedor, true, tt, l.Versos);
                RocolaOsLetraPal[] pals = new RocolaOsLetraPal[l.Versos.Length];
                bool alguna = false;
                foreach (int v in conTexto)
                {
                    RocolaOsLetraPal propia = l.Palabras != null && v < l.Palabras.Length ? l.Palabras[v] : null;
                    if (propia != null)
                    {   // (la letra trae el tiempo de cada palabra: se mueve con su verso)
                        double d = tt[v] - l.Tiempos[v];
                        double[] ia = new double[propia.Ini.Length], ib = new double[propia.Fin.Length];
                        for (int k = 0; k < ia.Length; k++) ia[k] = propia.Ini[k] + d;
                        for (int k = 0; k < ib.Length; k++) ib[k] = propia.Fin[k] + d;
                        pals[v] = new RocolaOsLetraPal(ia, ib); alguna = true;
                        continue;
                    }
                    RocolaOsLetraPal p = Silabas(c, ev, nueva, v, total, lo, hi);
                    if (p != null) { pals[v] = p; alguna = true; r.ConPalabras++; }
                }
                r.Palabras = alguna ? pals : null;
                r.Porque = "seguro";
                return r;
            }
            finally { ArrayPool<float>.Shared.Return(a); ArrayPool<float>.Shared.Return(tmp); ArrayPool<float>.Shared.Return(ev); }
        }
        private static string Ms(double s) { return Math.Round(s * 1000).ToString("0", CultureInfo.InvariantCulture); }

        // el percentil 97 de los n primeros y el 20 de los que no son silencio (los que estan a menos de 50 dB del 97: el silencio digital de un
        // principio o un final no cuenta como «lo bajo» de la voz). tmp: un arreglo de trabajo de n o mas
        // LA VOZ: la energia del centro con lo inestable (redoble, platillos, ruido) bajado hasta 17 dB: lo estable de ese cuadro o de los dos de
        // despues (asi el principio de una silaba, que aun no es «estable», no se retrasa)
        internal const double EstableDesde = 0.25, EstableRango = 0.45, EstableMin = 0.02;
        internal static void Voz(RocolaOsVozCurva c, float[] ev)
        {
            int n = c.N; float[] e = c.E, h = c.H;
            for (int i = 0; i < n; i++)
            {
                float hs = h[i]; if (i + 1 < n && h[i + 1] > hs) hs = h[i + 1]; if (i + 2 < n && h[i + 2] > hs) hs = h[i + 2];
                double w = (hs - EstableDesde) / EstableRango; if (w < EstableMin) w = EstableMin; if (w > 1) w = 1;
                ev[i] = e[i] + (float)(10.0 * Math.Log10(w));
            }
        }
        internal static void Percentiles(float[] x, int n, float[] tmp, out float p20, out float p97)
        {
            Array.Copy(x, tmp, n);
            Array.Sort(tmp, 0, n);
            p97 = tmp[(int)(0.97 * (n - 1))];
            int desde = 0; while (desde < n - 1 && tmp[desde] < p97 - 50f) desde++;
            p20 = tmp[desde + (int)(0.20 * (n - 1 - desde))];
        }
        internal static double Mediana(List<double> x)
        {
            if (x.Count == 0) return double.NaN;
            double[] s = x.ToArray(); Array.Sort(s);
            int m = s.Length / 2;
            return (s.Length & 1) == 1 ? s[m] : 0.5 * (s[m - 1] + s[m]);
        }

        // LO QUE PARECE EL PRINCIPIO DE UN VERSO en el tiempo t: la voz de los 0,2 s de despues menos la de los 0,4 s de antes (pre: las sumas de A)
        // LA VOZ MEDIA de t0 a t1 (pre: las sumas de A)
        private static double MediaEn(float[] pre, int n, RocolaOsVozCurva c, double t0, double t1)
        {
            int a = Math.Max(0, Math.Min(n, c.Cuadro(t0))), b = Math.Max(0, Math.Min(n, c.Cuadro(t1)));
            return b > a ? (pre[b] - pre[a]) / (b - a) : 0;
        }
        private static double LargaEn(float[] pre, int n, RocolaOsVozCurva c, double t)
        {
            int i = c.Cuadro(t), w = VentanaEntrada;
            int a0 = Math.Max(0, Math.Min(n, i)), a1 = Math.Max(0, Math.Min(n, i + w)), b0 = Math.Max(0, Math.Min(n, i - 2 * w));
            double despues = a1 > a0 ? (pre[a1] - pre[a0]) / (a1 - a0) : 0, antes = a0 > b0 ? (pre[a0] - pre[b0]) / (a0 - b0) : 0;
            return despues - antes;
        }
        // LO SIGNIFICATIVO DEL DESFASE:para cada desfase de -30 a +30 s (cada 10 ms), cuantos versos tienen una entrada de verso a TauS o menos.
        // Devuelve el desfase del pico (el mas cercano a 0 si empatan) y cuantos son; sOtro: lo mas alto a mas de 1 s del pico; la media y la
        // desviacion de todos
        internal const double TauS = 0.08, TauPrisaS = 0.25, PicoRivalFrac = 1.6, PicoSigmas = 6;
        private static bool Pico(int sPico, double sOtro, double sMedia, double sDesv, int versos)
        { return sPico >= Math.Max(4, FraccionMin * versos) && sPico >= PicoRivalFrac * sOtro && sPico - sMedia >= PicoSigmas * sDesv; }
        private static double Significa(List<Entrada> ver, RocolaOsLetra l, List<int> conTexto, double tau, out int sPico, out double sOtro, out double sMedia, out double sDesv)
        {
            int pasos = (int)Math.Round(2 * MaxGlobalS / 0.01) + 1;
            int[] s = ArrayPool<int>.Shared.Rent(pasos);
            double[] et = new double[ver.Count];
            for (int i = 0; i < et.Length; i++) et[i] = ver[i].T;
            try
            {
                long suma = 0, suma2 = 0; int mejor = -1, mejorJ = 0;
                for (int j = 0; j < pasos; j++)
                {
                    double d = -MaxGlobalS + j * 0.01; int c = 0;
                    foreach (int v in conTexto)
                    {
                        double t = l.Tiempos[v] + d;
                        int k = Array.BinarySearch(et, t); if (k < 0) k = ~k;
                        if ((k < et.Length && et[k] - t <= tau) || (k > 0 && t - et[k - 1] <= tau)) c++;
                    }
                    s[j] = c; suma += c; suma2 += (long)c * c;
                    if (c > mejor || (c == mejor && Math.Abs(d) < Math.Abs(-MaxGlobalS + mejorJ * 0.01))) { mejor = c; mejorJ = j; }
                }
                sMedia = (double)suma / pasos; sDesv = Math.Sqrt(Math.Max(0, (double)suma2 / pasos - sMedia * sMedia));
                sOtro = 0;
                for (int j = 0; j < pasos; j++) if (Math.Abs(j - mejorJ) > 100 && s[j] > sOtro) sOtro = s[j];
                sPico = Math.Max(0, mejor);
                return -MaxGlobalS + mejorJ * 0.01;
            }
            finally { ArrayPool<int>.Shared.Return(s); }
        }

        // b. LAS ENTRADAS DE LA VOZ:maximos de (lo de despues - lo de antes) en +-0,1 s, de EntradaMin o mas, con voz despues
        private static List<Entrada> Entradas(float[] a, int n, RocolaOsVozCurva c, float[] pre, float[] ev)
        {
            pre[0] = 0; for (int i = 0; i < n; i++) pre[i + 1] = pre[i] + a[i];   // (en float: con 0 a 1 por cuadro y 120 000 cuadros como mucho, de sobra)
            int w = VentanaEntrada, h = w / 2;
            List<Entrada> r = new List<Entrada>();
            for (int i = w; i + w <= n; i++)
            {
                double despues = (pre[i + w] - pre[i]) / w, d = despues - (pre[i] - pre[i - w]) / w;
                if (d < EntradaMin || despues < DespuesMin) continue;
                // (un maximo en +-0,1 s: el primero si hay empate)
                bool max = true;
                for (int k = Math.Max(w, i - h); k <= Math.Min(n - w, i + h) && max; k++)
                {
                    if (k == i) continue;
                    double dk = (pre[k + w] - pre[k]) / w - (pre[k] - pre[k - w]) / w;
                    if (dk > d || (dk == d && k < i)) max = false;
                }
                if (max) { double larga = despues - (pre[i] - pre[Math.Max(0, i - 2 * w)]) / Math.Max(1, i - Math.Max(0, i - 2 * w)); r.Add(new Entrada { T = Refina(c, ev, i), Fuerza = d, Larga = larga }); }
            }
            return r;
        }
        // DONDE EMPIEZA DE VERDAD LA VOZ de una entrada (el cuadro i): en potencia (no en dB: en dB la consonante y el borde de la ventana la
        // adelantan), donde la subida pasa la mitad de lo de antes a lo de despues, buscando hacia atras desde lo mas fuerte de despues
        private static double Refina(RocolaOsVozCurva c, float[] e, int i)
        {
            int n = c.N, w = VentanaEntrada;
            double pa = 0, pb = 0; int ip = i; double maxP = -1;
            for (int k = i; k < Math.Min(n, i + w); k++) { double p = Math.Pow(10, e[k] / 10.0); pa += p; if (p > maxP) { maxP = p; ip = k; } }
            for (int k = Math.Max(0, i - w); k < i; k++) pb += Math.Pow(10, e[k] / 10.0);
            pa /= Math.Max(1, Math.Min(n, i + w) - i); pb /= Math.Max(1, i - Math.Max(0, i - w));
            if (pa <= pb) return c.Tiempo(i);
            double umbral = pb + 0.5 * (pa - pb);
            int j = ip, tope = Math.Max(1, i - (int)(0.15 / c.Periodo));
            while (j > tope && Math.Pow(10, e[j - 1] / 10.0) >= umbral) j--;
            double p0 = Math.Pow(10, e[j - 1] / 10.0), p1 = Math.Pow(10, e[j] / 10.0);
            double fr = p1 > p0 ? Math.Max(0, Math.Min(1, (umbral - p0) / (p1 - p0))) : 1;
            return c.Tiempo(j - 1) + fr * c.Periodo;
        }

        // c. EL DESFASE GRUESO: la correlacion de «canta / no canta» de la letra con la voz, a 20 cuadros por segundo, de -30 a +30 s. NaN si no
        // hay un desfase con 3 versos o mas dentro de la cancion y algo de correlacion
        private static double Grueso(float[] a, int n, RocolaOsVozCurva c, RocolaOsLetra l, double total, out double r1, out double r2)
        {
            r1 = r2 = -1;
            double paso = PasoGruesoS;
            int m = (int)Math.Floor(c.Tiempo(n - 1) / paso);
            if (m < 40) return double.NaN;
            float[] a20 = ArrayPool<float>.Shared.Rent(m);
            int pad = (int)Math.Round(MaxGlobalS / paso);
            int lb = m + 2 * pad;
            byte[] caja = ArrayPool<byte>.Shared.Rent(lb);
            int[] pre = ArrayPool<int>.Shared.Rent(lb + 1);
            try
            {
                double sa = 0;
                for (int j = 0; j < m; j++)
                {   // (la media de la voz en cada tramo de 50 ms)
                    int i0 = Math.Max(0, c.Cuadro(j * paso)), i1 = Math.Min(n - 1, c.Cuadro((j + 1) * paso) - 1);
                    double s = 0; int q = 0;
                    for (int i = i0; i <= i1; i++) { s += a[i]; q++; }
                    a20[j] = q > 0 ? (float)(s / q) : 0f; sa += a20[j];
                }
                double ma = sa / m, va = 0;
                for (int j = 0; j < m; j++) { a20[j] -= (float)ma; va += a20[j] * (double)a20[j]; }
                if (va <= 1e-9) return double.NaN;
                // la letra: 1 mientras canta (de su tiempo a donde acaba), en [-30 s, cancion + 30 s)
                Array.Clear(caja, 0, lb);
                for (int v = 0; v < l.Versos.Length; v++)
                {
                    if (l.Versos[v].Length == 0) continue;
                    double ini = l.Tiempos[v], fin = RocolaOsLetraPalabras.FinVerso(l, v, total);
                    int j0 = (int)Math.Floor(ini / paso) + pad, j1 = (int)Math.Ceiling(fin / paso) + pad;
                    // (en la caja la letra va desplazada: lo que se correlaciona con a20[j] con el desfase g es caja[j - g + pad])
                    for (int j = Math.Max(0, j0); j < Math.Min(lb, j1); j++) caja[j] = 1;
                }
                pre[0] = 0; for (int j = 0; j < lb; j++) pre[j + 1] = pre[j] + caja[j];
                // cuantos versos caen dentro de la cancion con cada desfase (al menos 3)
                double mejor = double.NegativeInfinity; int gm = int.MinValue;
                double[] rs = new double[2 * pad + 1];
                for (int g = -pad; g <= pad; g++)
                {
                    rs[g + pad] = double.NegativeInfinity;
                    int dentro = 0;
                    for (int v = 0; v < l.Versos.Length; v++) if (l.Versos[v].Length > 0) { double t = l.Tiempos[v] + g * paso; if (t >= 0 && t < m * paso) dentro++; }
                    if (dentro < 3) continue;
                    int o = pad - g;   // caja[j + o] con j de 0 a m-1
                    int s1 = pre[Math.Min(lb, Math.Max(0, m + o))] - pre[Math.Min(lb, Math.Max(0, o))];
                    double ml = (double)s1 / m, vl = ml * (1 - ml) * m;
                    if (vl <= 1e-9) continue;
                    double sx = 0;
                    for (int j = 0; j < m; j++) { int k = j + o; if (k >= 0 && k < lb && caja[k] != 0) sx += a20[j]; }
                    double rr = sx / Math.Sqrt(vl * va);   // (a20 ya va sin su media: lo de la media de la caja se anula)
                    rs[g + pad] = rr;
                    if (rr > mejor) { mejor = rr; gm = g; }
                }
                if (gm == int.MinValue || mejor < 0.15) { r1 = mejor; return double.NaN; }
                r1 = mejor;
                double seg = double.NegativeInfinity;
                for (int g = -pad; g <= pad; g++) if (Math.Abs(g - gm) * paso > 1.5 && rs[g + pad] > seg) seg = rs[g + pad];
                r2 = seg;
                return gm * paso;
            }
            finally { ArrayPool<float>.Shared.Return(a20); ArrayPool<byte>.Shared.Return(caja); ArrayPool<int>.Shared.Return(pre); }
        }

        // f. LAS SILABAS DE UN VERSO: los nucleos de la voz en el verso; si salen tantos como silabas del texto, el tiempo de cada palabra
        private static RocolaOsLetraPal Silabas(RocolaOsVozCurva c, float[] e, RocolaOsLetra nueva, int v, double total, float lo, float hi)
        {
            string[] pal = RocolaOsLetraPalabras.Tokens(nueva.Versos[v]);
            if (pal.Length == 0) return null;
            int[] sil = new int[pal.Length]; int s = 0;
            for (int i = 0; i < pal.Length; i++) { sil[i] = RocolaOsLetraPalabras.Silabas(pal[i]); s += sil[i]; }
            double ini = nueva.Tiempos[v], fin = RocolaOsLetraPalabras.FinVerso(nueva, v, total);
            int i0 = Math.Max(1, c.Cuadro(ini - 0.08)), i1 = Math.Min(c.N - 2, c.Cuadro(fin));
            if (i1 - i0 < 10 || s > 64) return null;
            // E suavizado en 3 cuadros
            int len = i1 - i0 + 1;
            float[] es = new float[len];
            for (int i = 0; i < len; i++) { int k = i0 + i; es[i] = (e[k - 1] + e[k] + e[k + 1]) / 3f; }
            float nivel = lo + 0.45f * Math.Min((float)RangoMaxDb, hi - lo);
            List<int> picos = new List<int>();
            for (int i = 0; i < len; i++)
            {
                if (es[i] < nivel) continue;
                bool max = true;
                for (int k = 1; k <= 4 && max; k++)
                {
                    if (i - k >= 0 && es[i - k] > es[i]) max = false;
                    if (i + k < len && es[i + k] >= es[i]) max = false;
                }
                if (max) picos.Add(i);
            }
            // juntar los que estan a menos de 80 ms y los que no tienen 3 dB de valle entre ellos (queda el mas alto)
            int sep = (int)Math.Round(NucleoSepS / c.Periodo);
            bool cambio = true;
            while (cambio && picos.Count > 1)
            {
                cambio = false;
                for (int q = 0; q + 1 < picos.Count; q++)
                {
                    int p1 = picos[q], p2 = picos[q + 1];
                    float valle = float.MaxValue; for (int k = p1; k <= p2; k++) if (es[k] < valle) valle = es[k];
                    if (p2 - p1 < sep || Math.Min(es[p1], es[p2]) - valle < NucleoValleDb)
                    {
                        picos.RemoveAt(es[p1] >= es[p2] ? q + 1 : q);
                        cambio = true; break;
                    }
                }
            }
            // (lo que queda 10 dB o mas por debajo de la silaba mas fuerte del verso es del acompanamiento: el bajo o el bombo de despues)
            if (picos.Count > 0) { float tope = float.MinValue; foreach (int p in picos) if (es[p] > tope) tope = es[p]; picos.RemoveAll(p => es[p] < tope - NucleoBajoDb); }
            if (picos.Count != s)
            {
                if (Depura != null)
                {
                    StringBuilder sb = new StringBuilder("verso " + v + ": " + s + " silabas en el texto y " + picos.Count + " nucleos:");
                    foreach (int p in picos) sb.Append(' ').Append(c.Tiempo(i0 + p).ToString("0.000", CultureInfo.InvariantCulture)).Append('(').Append(es[p].ToString("0", CultureInfo.InvariantCulture)).Append(')');
                    D(sb.ToString());
                }
                return null;
            }
            // el comienzo de cada silaba: donde la subida pasa la mitad (del valle de antes al pico)
            double[] com = new double[s], cae = new double[s];
            for (int q = 0; q < s; q++)
            {
                int p = picos[q], desde = q > 0 ? picos[q - 1] : Math.Max(0, p - (int)Math.Round(0.3 / c.Periodo));
                int iv = p; float valle = es[p];
                for (int k = p; k >= desde; k--) if (es[k] < valle) { valle = es[k]; iv = k; }
                // (en potencia, como las entradas: en dB la mitad de la subida cae antes de tiempo)
                double pv = Math.Pow(10, valle / 10.0), pp = Math.Pow(10, es[p] / 10.0), mitad = pv + 0.5 * (pp - pv);
                int ic = p; for (int k = Math.Max(iv, 1); k <= p; k++) if (Math.Pow(10, es[k] / 10.0) >= mitad) { ic = k; break; }
                double p0 = Math.Pow(10, es[Math.Max(0, ic - 1)] / 10.0), p1 = Math.Pow(10, es[ic] / 10.0);
                double fr = ic > iv && p1 > p0 ? Math.Max(0, Math.Min(1, (mitad - p0) / (p1 - p0))) : 1;
                com[q] = c.Tiempo(i0 + ic - 1) + fr * c.Periodo;
                int hasta = q + 1 < s ? picos[q + 1] : len - 1, id = hasta;
                for (int k = p; k <= hasta; k++) if (es[k] < es[p] - 10f) { id = k; break; }
                cae[q] = c.Tiempo(i0 + id);
            }
            double[] ai = new double[pal.Length], bi = new double[pal.Length];
            int si = 0;
            for (int w = 0; w < pal.Length; w++) { ai[w] = Math.Max(ini, com[si]); si += sil[w]; }
            for (int w = 0; w + 1 < pal.Length; w++) bi[w] = Math.Max(ai[w] + 0.05, ai[w + 1]);
            bi[pal.Length - 1] = Math.Min(Math.Max(ai[pal.Length - 1] + 0.12, cae[s - 1]), Math.Max(fin, ai[pal.Length - 1] + 0.12));
            for (int w = 1; w < pal.Length; w++) if (ai[w] < ai[w - 1]) ai[w] = ai[w - 1];
            return new RocolaOsLetraPal(ai, bi);
        }

        // LA LETRA ALINEADA (una nueva, con los MISMOS versos: el dibujo la cambia sin rehornear nada) o null si no hay nada seguro
        internal static RocolaOsLetra Aplica(RocolaOsLetra l, RocolaOsAlineado r)
        {
            if (l == null || r == null || !r.Seguro || r.Tiempos == null || r.Tiempos.Length != l.Versos.Length) return null;
            RocolaOsLetra n = new RocolaOsLetra(l.Ruta, l.Proveedor, true, r.Tiempos, l.Versos);
            n.Palabras = r.Palabras ?? l.Palabras;
            return n;
        }

        // LA HUELLA DE UNA LETRA (los tiempos al ms, el texto y las palabras que trae): si LRCLIB la cambia, se vuelve a medir
        internal static ulong Huella(RocolaOsLetra l)
        {
            ulong h = 14695981039346656037UL;
            void Mete(long x) { for (int k = 0; k < 8; k++) { h ^= (byte)(x >> (8 * k)); h *= 1099511628211UL; } }
            Mete(l.Versos.Length);
            for (int i = 0; i < l.Versos.Length; i++)
            {
                Mete(l.Tiempos != null && i < l.Tiempos.Length ? (long)Math.Round(l.Tiempos[i] * 1000.0) : -1);
                foreach (char ch in l.Versos[i]) { h ^= ch; h *= 1099511628211UL; }
                h ^= 10; h *= 1099511628211UL;
                RocolaOsLetraPal p = l.Palabras != null && i < l.Palabras.Length ? l.Palabras[i] : null;
                if (p != null) { Mete(p.Ini.Length); foreach (double x in p.Ini) Mete((long)Math.Round(x * 1000.0)); foreach (double x in p.Fin) Mete((long)Math.Round(x * 1000.0)); }
            }
            return h;
        }

        // ---------- el renglon de la tabla (solo numeros): «G<global ms> C<confianza> M<movidos>» , los renglones movidos y las palabras ----------
        // «S|global|confianza|i:delta;i:delta|v:ini,ini,...,fin;v:...» en ms; «N|porque» si no es seguro (para no medir otra vez)
        internal static string Texto(RocolaOsLetra l, RocolaOsAlineado r)
        {
            StringBuilder sb = new StringBuilder();
            if (!r.Seguro) { sb.Append("N|").Append((r.Porque ?? "").Replace('|', '/').Replace('\t', ' ').Replace('\n', ' ')); return sb.ToString(); }
            long g = (long)Math.Round(r.Global * 1000.0);
            sb.Append("S|").Append(g.ToString(CultureInfo.InvariantCulture)).Append('|').Append(r.Confianza.ToString(CultureInfo.InvariantCulture)).Append('|');
            for (int i = 0; i < r.Tiempos.Length; i++)
            {
                long d = (long)Math.Round(r.Tiempos[i] * 1000.0) - ((long)Math.Round(l.Tiempos[i] * 1000.0) + g);
                if (d != 0) sb.Append(i.ToString(CultureInfo.InvariantCulture)).Append(':').Append(d.ToString(CultureInfo.InvariantCulture)).Append(';');
            }
            sb.Append('|');
            if (r.Palabras != null)
                for (int v = 0; v < r.Palabras.Length; v++)
                {
                    RocolaOsLetraPal p = r.Palabras[v];
                    bool propia = l.Palabras != null && v < l.Palabras.Length && l.Palabras[v] != null;
                    if (p == null || propia) continue;   // (las de la letra se mueven con su verso al leerlas: no se guardan)
                    long b = (long)Math.Round(r.Tiempos[v] * 1000.0);
                    sb.Append(v.ToString(CultureInfo.InvariantCulture)).Append(':');
                    for (int k = 0; k < p.Ini.Length; k++) sb.Append(((long)Math.Round(p.Ini[k] * 1000.0) - b).ToString(CultureInfo.InvariantCulture)).Append(',');
                    sb.Append(((long)Math.Round(p.Fin[p.Fin.Length - 1] * 1000.0) - b).ToString(CultureInfo.InvariantCulture)).Append(';');
                }
            return sb.ToString();
        }
        // EL RENGLON DE VUELTA, sobre la letra l (la misma huella). null si no se entiende
        internal static RocolaOsAlineado DeTexto(RocolaOsLetra l, string s)
        {
            try
            {
                if (s == null || l == null || l.Tiempos == null) return null;
                string[] c = s.Split('|');
                if (c.Length >= 1 && c[0] == "N") return new RocolaOsAlineado { Seguro = false, Porque = c.Length > 1 ? c[1] : "", Tiempos = l.Tiempos };
                if (c.Length < 5 || c[0] != "S") return null;
                long g = long.Parse(c[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
                RocolaOsAlineado r = new RocolaOsAlineado { Seguro = true, Global = g / 1000.0, Confianza = int.Parse(c[2], CultureInfo.InvariantCulture), Porque = "de la tabla" };
                long[] ms = new long[l.Tiempos.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = (long)Math.Round(l.Tiempos[i] * 1000.0) + g;
                foreach (string par in c[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int k = par.IndexOf(':'); int i = int.Parse(par.Substring(0, k), CultureInfo.InvariantCulture);
                    if (i < 0 || i >= ms.Length) return null;
                    ms[i] += long.Parse(par.Substring(k + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); r.Movidos++;
                }
                double[] tt = new double[ms.Length];
                for (int i = 0; i < ms.Length; i++) tt[i] = Math.Max(0, ms[i] / 1000.0);
                r.Tiempos = tt;
                RocolaOsLetraPal[] pals = new RocolaOsLetraPal[l.Versos.Length]; bool alguna = false;
                foreach (string ver in c[4].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int k = ver.IndexOf(':'); int v = int.Parse(ver.Substring(0, k), CultureInfo.InvariantCulture);
                    string[] xs = ver.Substring(k + 1).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    if (v < 0 || v >= pals.Length || xs.Length < 2) return null;
                    int np = xs.Length - 1;
                    if (np != RocolaOsLetraPalabras.Tokens(l.Versos[v]).Length) return null;
                    double b = tt[v];
                    double[] ai = new double[np], bi = new double[np];
                    for (int q = 0; q < np; q++) ai[q] = b + long.Parse(xs[q], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) / 1000.0;
                    for (int q = 0; q + 1 < np; q++) bi[q] = Math.Max(ai[q] + 0.05, ai[q + 1]);
                    bi[np - 1] = b + long.Parse(xs[np], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) / 1000.0;
                    pals[v] = new RocolaOsLetraPal(ai, bi); alguna = true; r.ConPalabras++;
                }
                // (las que trae la letra, movidas con su verso)
                if (l.Palabras != null)
                    for (int v = 0; v < l.Palabras.Length && v < pals.Length; v++)
                    {
                        RocolaOsLetraPal p = l.Palabras[v]; if (p == null) continue;
                        double d = tt[v] - l.Tiempos[v];
                        double[] ia = new double[p.Ini.Length], ib = new double[p.Fin.Length];
                        for (int q = 0; q < ia.Length; q++) ia[q] = p.Ini[q] + d;
                        for (int q = 0; q < ib.Length; q++) ib[q] = p.Fin[q] + d;
                        pals[v] = new RocolaOsLetraPal(ia, ib); alguna = true;
                    }
                r.Palabras = alguna ? pals : null;
                return r;
            }
            catch { return null; }
        }
    }
}
