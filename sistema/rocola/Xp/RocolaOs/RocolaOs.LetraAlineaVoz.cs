// LA LETRA ALINEADA CON LA VOZ: LAS CUENTAS (la 55, encargo L; la peticion del dueno del 7-12-2026 «Busca una forma de que las letras de las
// canciones se sincronicen perfectamente con el audio» y su decision «Un pequeno adelanto, Alinear con la voz», AGENTS.md). SIN IA: solo
// procesamiento de la senal, sin modelos entrenados ni reconocimiento de voz. Puras: ni hilos, ni archivos, ni la pantalla (la prueba las corre
// con senales inventadas: RocolaOs.LetraAlineaPrueba.cs; el hilo, la tabla y lo que se ve: RocolaOs.LetraAlinea.cs).
//
// 1. LA CURVA DE «HAY VOZ» (RocolaOsVozCurva), por trozos de lo que da el descompresor (estereo entrelazado, coma flotante):
//    - cada canal pasa por un paso bajo de Butterworth de 4.o orden (dos biquads) a 0,345 de la tasa diezmada y se diezma a unos 11 kHz (44,1 kHz
//      entre 4): asi la FFT es de 256 puntos (23 ms) en vez de 1024;
//    - cada ~10 ms (unos 100 cuadros por segundo) una FFT compleja de los dos canales a la vez (izquierda en la parte real, derecha en la
//      imaginaria) con ventana de Hann; de ahi cada canal y, en cada casilla de 300 Hz a 3 kHz, LO DEL CENTRO: c = (|L| + |R| - |L - R|) / 2
//      (lo que tienen en comun los dos canales: una fuente al centro da |L|; una del todo a un lado, 0; asi lo de los lados se resta);
//    - E[t]: la energia del centro en esa banda, en dB. (Hasta el 8-12-2026 tambien LO ESTABLE de cada cuadro, para bajar el redoble y los
//      platillos; con voces de verdad -JamendoLyrics, 78 canciones con sus versos anotados a mano- separaba PEOR la voz y se quito; y la banda
//      paso de 500-3500 a 300-3000 Hz, que la separa mejor.)
//    Memoria: un arreglo de float por cuadro (de ArrayPool: 24 000 cuadros en una cancion de 4 min, 96 KB) y unos pocos de 256; nada mas crece
//    con la cancion. Lo leido del archivo va por trozos (no se copia entero a memoria).
//
// 2. LA ALINEACION (RocolaOsAlineaCalcula.Alinea) de una letra SINCRONIZADA (tiempo de cada renglon), con 4 versos o mas:
//    a. LA VOZ: A[t], E normalizada (0 a 1: del percentil 20 al 97, sin contar el silencio digital) y suavizada en 50 ms. Si de lo bajo a lo alto
//       hay menos de 8 dB, no hay voz que se distinga: SIN CAMBIOS.
//    b. LO QUE «EMPIEZA» LA VOZ en cada cuadro: lo de los 0,2 s de despues menos lo de los 0,4 s de antes (LargaTodas). LAS ENTRADAS DE LA VOZ:
//       donde lo de los 0,2 s de despues menos lo de los 0,2 s de antes es un maximo, de 0,2 o mas, con voz despues (A media de 0,4 o mas),
//       afinadas a donde la energia llega a la mitad de su subida; LAS DE VERSO, las que vienen tras callar (lo que empieza, de 0,35 o mas).
//    c. EL DESFASE GLOBAL (la letra de otra version) POR LA SUMA SUAVE, de -30 a +30 s cada 10 ms: la media, por verso, de lo mejor que empieza
//       la voz a 80 ms o menos de su tiempo con ese desfase. Con la letra de ESTA cancion sale UN pico; con la de otra, otro tempo o sin voz,
//       nada destaca. SEGURO solo si el pico esta 5 desviaciones o mas sobre la media de todos los desfases Y 1,4 veces o mas (sobre la media)
//       lo mas alto a mas de 1 s de el (con voces de verdad, la letra de otra cancion llego a 4,2 desviaciones y 1,28 veces: ninguna paso). Si
//       no, a 250 ms (una letra hecha con prisa), pidiendo 5,5 desviaciones. Despues, fino: +-0,3 s alrededor, a 30 ms.
//    d. LAS DOS MITADES de la letra deben decir lo mismo (a 0,3 s: otro tempo o una version en vivo no). Y LA ZONA MUERTA: un desfase de menos
//       de 0,35 s no se corrige (con la letra ya bien marcada, la voz se detecta a veces unas decimas antes o despues que donde se marco el
//       verso: moverla la empeoraria).
//    e. CADA VERSO, solo si la voz es CLARA (lo fuerte de las entradas de los versos 1,3 veces o mas lo de las entradas de verso que no son de
//       ningun verso, su percentil 75: con la voz baja en la mezcla o todo al centro, el desfase global si vale pero mover un verso suelto seria
//       adivinar), nunca con una letra hecha con prisa (el desfase salio a 250 ms, o menos de la mitad de los versos cae a 60 ms de una entrada
//       de la voz), y solo un verso CLARAMENTE FUERA DE SITIO (con el desfase global no hay una entrada de la voz a 60 ms ni ahi parece empezar
//       nada): a la entrada de verso mas fuerte en +-0,7 s, si es tan fuerte como las de los versos que ya cuadraron (0,8 de su mediana), si las
//       demas de la ventana no llegan a 0,6 de ella, si no se cruza con sus vecinos (0,2 s), si ahi parece empezar algo mucho mejor (0,3 mas) y,
//       hacia despues, si donde esta la voz no canta ya (la mitad de lo que canta en la elegida o menos: si ya canta, la de despues es una pausa
//       dentro del verso). Con voces de verdad casi nunca pasa (la voz rara vez es tan clara): queda para las mezclas muy limpias.
//    f. CADA PALABRA a su silaba, con las mismas condiciones que mover un verso: los nucleos de la voz dentro del verso (maximos de la voz
//       separados 80 ms o mas y con 3 dB de valle entre dos, a no mas de 10 dB del mas fuerte); SOLO si salen tantos como silabas tiene el texto
//       (RocolaOsLetraPalabras.Silabas); si no, el reparto por silabas de hoy (con el tiempo del verso ya corregido). Si la letra trae el tiempo
//       de cada palabra (LRCLIB con hasWordSync), esas se mueven con su verso y nada mas.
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
        internal const double BandaBajaHz = 300, BandaAltaHz = 3000;   // (8-12-2026, con voces de verdad: de 300 Hz a 3 kHz separa mejor la voz que de 500 a 3,5 kHz)
        private readonly int tasa, canales, diez, tasaD, nfft, hop, kLo, kHi, nk;
        private readonly double[] ventana, re, im, ringL, ringR, peso;
        private readonly double[] bq = new double[10];     // las dos etapas: b0 b1 b2 a1 a2 cada una
        private double sL1a, sL1b, sL2a, sL2b, sR1a, sR1b, sR2a, sR2b;   // el estado de los biquads (forma traspuesta II)
        private int fase, escrito, desdeHop, cuadros;
        private float[] e;
        private readonly int maxCuadros;

        internal int N { get { return cuadros; } }
        internal float[] E { get { return e; } }              // dB: la energia del centro de 300 Hz a 3 kHz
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
            peso = new double[nk];
            for (int i = 0; i < nfft; i++) ventana[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / nfft);
            for (int k = 0; k < nk; k++)
            {   // (lo de 400 Hz a 2,6 kHz pesa entero; los bordes de la banda, la mitad)
                double hz = (kLo + k) * (double)tasaD / nfft;
                peso[k] = hz < BandaBajaHz + 100 ? 0.5 + 0.5 * (hz - BandaBajaHz) / 100.0 : hz > BandaAltaHz - 400 ? 1.0 - 0.5 * (hz - (BandaAltaHz - 400)) / 400.0 : 1.0;
                if (peso[k] < 0.5) peso[k] = 0.5; if (peso[k] > 1) peso[k] = 1;
            }
            Biquad(0, 0.54119610, (diez > 1 ? 0.345 * tasaD : 0.45 * tasaD) / this.tasa);
            Biquad(5, 1.30656296, (diez > 1 ? 0.345 * tasaD : 0.45 * tasaD) / this.tasa);
            maxCuadros = (int)(MaxSegundos * 100.0 * tasaD / (hop * 100.0)) + 4;
            int inicial = segundos > 0 ? Math.Min(maxCuadros, (int)(segundos * tasaD / hop) + 64) : 8192;
            e = ArrayPool<float>.Shared.Rent(Math.Max(256, inicial));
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
            double v = 0;
            for (int k = 0; k < nk; k++)
            {
                int a = kLo + k, b = nfft - a;
                double lr = (re[a] + re[b]) * 0.5, li = (im[a] - im[b]) * 0.5;      // L
                double rr = (im[a] + im[b]) * 0.5, ri = -(re[a] - re[b]) * 0.5;     // R
                double ml = Math.Sqrt(lr * lr + li * li), mr = Math.Sqrt(rr * rr + ri * ri);
                double dr = lr - rr, di = li - ri, md = Math.Sqrt(dr * dr + di * di);
                double c = (ml + mr - md) * 0.5; if (c < 0) c = 0;
                v += peso[k] * c * c;
            }
            double db = 10.0 * Math.Log10(v / nk + 1e-12);
            if (cuadros >= e.Length) Crece();
            e[cuadros] = (float)db; cuadros++;
        }
        private void Crece()
        {
            int n = Math.Min(maxCuadros, e.Length * 2);
            float[] e2 = ArrayPool<float>.Shared.Rent(n);
            Array.Copy(e, e2, cuadros);
            ArrayPool<float>.Shared.Return(e);
            e = e2;
        }
        public void Dispose()
        {
            if (e != null) { ArrayPool<float>.Shared.Return(e); e = null; }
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
        internal double Pico = double.NaN, Z, Rel;   // (la bitacora) la suma suave: el desfase del pico, cuantas desviaciones sobre la media y cuantas veces lo siguiente
        internal int Precisos; internal double Clara;   // (la bitacora) lo significativo: versos en el pico, lo mas alto lejos de el y cuantas desviaciones
    }

    // ------------------------------------------------------------------ 2. LA ALINEACION
    internal static class RocolaOsAlineaCalcula
    {
        // (los umbrales: ver el comentario de arriba y el informe; prudentes a proposito: mas vale dejar la letra como viene)
        internal const double RangoMinDb = 8, RangoMaxDb = 30;   // (A va de lo bajo a lo alto de la voz; un rango de mas de 30 dB se toma de 30)
        internal const int VentanaEntrada = 20;        // cuadros a cada lado (0,2 s)
        internal const double EntradaMin = 0.2, DespuesMin = 0.4;
        internal const double MaxGlobalS = 30;
        internal const double LargaMin = 0.35;   // (una entrada «de verso»: la voz callada antes: lo de despues menos lo de los 0,4 s de antes)
        internal const double FinoRadioS = 0.5, CuadraS = 0.3;
        internal const double VersoRadioS = 0.7, VersoHuecoS = 0.2, VersoYaS = 0.06, VersoFuerteFrac = 0.8, VersoMejoraMin = 0.3, VersoBienMin = 0.15, VozClaraMin = 1.3, VersoGanaFrac = 0.6;
        internal const double VersoYaCantaFrac = 0.5;   // (hacia despues solo si donde esta la voz no canta ya: la mitad de lo que canta en la elegida o menos)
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
            float[] a = ArrayPool<float>.Shared.Rent(n), tmp = ArrayPool<float>.Shared.Rent(n + 1), ev = ArrayPool<float>.Shared.Rent(n), lg = ArrayPool<float>.Shared.Rent(n);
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
                // c. EL DESFASE GLOBAL POR LA SUMA SUAVE (8-12-2026, con voces de verdad: JamendoLyrics). Para cada desfase d de -30 a +30 s (cada
                // cuadro), la media por verso de lo que «empieza» la voz (LargaEn: lo de los 0,2 s de despues menos lo de los 0,4 s de antes) en lo mejor
                // a +-SumaTauS de su tiempo + d. Con la letra de ESTA cancion sale UN pico; con la de otra, otro tempo o sin voz, nada destaca. Contar los
                // versos que caen junto a una «entrada de verso» (lo de antes) no servia con musica de verdad: solo un tercio de los inicios de verso
                // reales tiene una subida clara (la voz entra sobre la musica, o sigue del verso de antes) y el pico no se distinguia
                // (LAS ENTRADAS DE VERSO: las que vienen tras callar -Larga de LargaMin o mas-: para mover un verso suelto, mas abajo)
                List<Entrada> ver = new List<Entrada>();
                foreach (Entrada en in ent) if (en.Larga >= LargaMin) ver.Add(en);
                LargaTodas(tmp, n, c, lg);
                List<double> tv = new List<double>();
                foreach (int v in conTexto) tv.Add(l.Tiempos[v]);
                double z, rel; int dentro;
                double tau = SumaTauS;
                double dPico = SumaPico(lg, n, c, tv, tau, -MaxGlobalS, MaxGlobalS, out z, out rel, out dentro);
                if (!(z >= SumaZMin && rel >= SumaRelMin))
                {   // (una letra hecha con prisa: cada verso +-0,25 s; la suma a +-SumaPrisaTauS, pidiendo mas)
                    double z2, rel2; int dentro2;
                    double d2 = SumaPico(lg, n, c, tv, SumaPrisaTauS, -MaxGlobalS, MaxGlobalS, out z2, out rel2, out dentro2);
                    if (z2 >= SumaZPrisaMin && rel2 >= SumaRelMin) { tau = SumaPrisaTauS; dPico = d2; z = z2; rel = rel2; dentro = dentro2; }
                }
                r.Pico = dPico; r.Z = z; r.Rel = rel;
                D("la suma suave (a " + Math.Round(tau * 1000) + " ms): el pico en " + dPico.ToString("0.00", CultureInfo.InvariantCulture) + " s, " + z.ToString("0.0", CultureInfo.InvariantCulture)
                    + " desviaciones sobre la media, " + rel.ToString("0.00", CultureInfo.InvariantCulture) + " veces lo mas alto a mas de 1 s (sobre la media); " + dentro + " versos dentro");
                if (double.IsNaN(dPico)) { r.Porque = "la letra no cabe en la cancion con ningun desfase"; return r; }
                if (z < (tau == SumaTauS ? SumaZMin : SumaZPrisaMin) || rel < SumaRelMin)
                {
                    r.Porque = "ningun desfase destaca (" + z.ToString("0.0", CultureInfo.InvariantCulture) + " desviaciones, " + rel.ToString("0.00", CultureInfo.InvariantCulture) + " veces el siguiente)";
                    return r;
                }
                // el fino: +-FinoSumaS alrededor del pico, con la suma a +-FinoTauS
                double zf, relf; int df;
                double global = SumaPico(lg, n, c, tv, FinoTauS, dPico - FinoSumaS, dPico + FinoSumaS, out zf, out relf, out df);
                if (double.IsNaN(global)) global = dPico;
                // d. SEGURO O NO, lo demas: las dos mitades de la letra dicen lo mismo (otro tempo o una version en vivo no)
                int mitad = tv.Count / 2;
                double ga = SumaPico(lg, n, c, tv.GetRange(0, mitad), SumaTauS, global - 1, global + 1, out zf, out relf, out df);
                double gb = SumaPico(lg, n, c, tv.GetRange(mitad, tv.Count - mitad), SumaTauS, global - 1, global + 1, out zf, out relf, out df);
                if (double.IsNaN(ga) || double.IsNaN(gb) || Math.Abs(ga - gb) > MitadesSumaS)
                {
                    r.Porque = "la primera y la segunda mitad no dicen lo mismo" + (!double.IsNaN(ga) && !double.IsNaN(gb) ? " (" + Ms(ga) + " y " + Ms(gb) + " ms)" : "");
                    return r;
                }
                // (lo que separa cada verso de la entrada de verso mas cercana con el desfase: para la confianza y lo fuerte de una entrada de verso)
                List<double> difs = new List<double>(), fDif = new List<double>();
                foreach (int v in conTexto)
                {
                    double t = l.Tiempos[v] + global, mejor = double.NaN, f = 0;
                    foreach (Entrada en in ver) { double d = en.T - t; if (Math.Abs(d) <= FinoRadioS && (double.IsNaN(mejor) || Math.Abs(d) < Math.Abs(mejor))) { mejor = d; f = en.Larga; } }
                    if (!double.IsNaN(mejor)) { difs.Add(mejor); fDif.Add(f); }
                }
                List<double> dev = new List<double>(); int cuadran = 0;
                foreach (double d in difs) { dev.Add(Math.Abs(d)); if (Math.Abs(d) <= CuadraS) cuadran++; }
                r.Cuadran = cuadran;
                r.Seguro = true;
                // (LA ZONA MUERTA: un desfase de menos de MuertaS no se corrige. Con la letra bien marcada, la voz se detecta a veces unas decimas antes o
                // despues que donde se marco el verso -una consonante, un coro, como se mezclo-: mover la letra entera por eso la empeoraria)
                r.Global = Math.Abs(global) < MuertaS ? 0 : global;
                List<double> fs = new List<double>(); for (int i = 0; i < difs.Count; i++) if (dev[i] <= CuadraS) fs.Add(fDif[i]);
                double fuerte = fs.Count > 0 ? Mediana(fs) : double.PositiveInfinity;   // (lo fuerte que es una entrada de verso de verdad en esta cancion)
                r.Confianza = (int)Math.Round(100.0 * Math.Min(1.0, (z - SumaZMin + 2) / 6.0) * Math.Max(0.0, Math.Min(1.0, (rel - 1) / 1.0)));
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
                // (UNA LETRA HECHA CON PRISA -el desfase salio con la suma a SumaPrisaTauS, o con el menos de la mitad de los versos cae a VersoYaS de
                // una entrada de la voz-: sus versos van de por si +-0,25 s y ninguno se mueve suelto ni sus palabras se llevan a las silabas; lo
                // encontro el barrido: con prisa, un verso que ya caia a 50 ms llevado a una entrada 0,3 s antes)
                bool prisa = tau == SumaPrisaTauS || r.Precisos < 0.5 * conTexto.Count;
                bool mueve = !prisa && r.Clara >= VozClaraMin;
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
                    // (solo con la voz clara y sin prisa, como mover un verso, y solo si el verso ya empieza en una ENTRADA DE VERSO -la voz entra tras
                    // callar, a VersoYaS o menos-: con el verso mal puesto -p. ej. sobre la segunda silaba-, la cuenta de nucleos puede cuadrar por azar;
                    // lo encontro la prueba)
                    bool empieza = false;
                    if (mueve) foreach (Entrada en in ver) if (Math.Abs(en.T - tt[v]) <= VersoYaS) { empieza = true; break; }
                    RocolaOsLetraPal p = empieza ? Silabas(c, ev, nueva, v, total, lo, hi) : null;
                    if (p != null) { pals[v] = p; alguna = true; r.ConPalabras++; }
                }
                r.Palabras = alguna ? pals : null;
                r.Porque = "seguro";
                return r;
            }
            finally { ArrayPool<float>.Shared.Return(a); ArrayPool<float>.Shared.Return(tmp); ArrayPool<float>.Shared.Return(ev); ArrayPool<float>.Shared.Return(lg); }
        }
        private static string Ms(double s) { return Math.Round(s * 1000).ToString("0", CultureInfo.InvariantCulture); }

        // LA VOZ: la energia del centro en su banda. (8-12-2026: antes se le bajaba lo «inestable» -el redoble, los platillos- con la correlacion del
        // espectro de un cuadro con el de hace 20 ms; con voces de verdad -JamendoLyrics- eso SEPARABA PEOR la voz de lo demas -AUC 0,42: los tramos
        // sin voz, de teclados y guitarras sostenidas, son mas «estables» que los cantados- y se quito)
        internal static void Voz(RocolaOsVozCurva c, float[] ev)
        {
            int n = c.N; float[] e = c.E;
            Array.Copy(e, ev, n);
        }
        // el percentil 97 de los n primeros y el 20 de los que no son silencio (los que estan a menos de 50 dB del 97: el silencio digital de un
        // principio o un final no cuenta como «lo bajo» de la voz). tmp: un arreglo de trabajo de n o mas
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
        // LO QUE PARECE EL PRINCIPIO DE UN VERSO EN CADA CUADRO (como LargaEn): lg[i] = la voz de los 0,2 s de despues menos la de los 0,4 s de antes
        private static void LargaTodas(float[] pre, int n, RocolaOsVozCurva c, float[] lg)
        {
            int w = VentanaEntrada;
            for (int i = 0; i < n; i++)
            {
                int a1 = Math.Min(n, i + w), b0 = Math.Max(0, i - 2 * w);
                double despues = a1 > i ? (pre[a1] - pre[i]) / (a1 - i) : 0, antes = i > b0 ? (pre[i] - pre[b0]) / (i - b0) : 0;
                lg[i] = (float)(despues - antes);
            }
        }
        // LA SUMA SUAVE: para cada desfase d de «desde» a «hasta» (cada cuadro), la media, por verso que cae dentro de la cancion, de lo mejor de lg a
        // +-tau de su tiempo + d. Vale el desfase con al menos 4 versos y la mitad dentro. Devuelve el del pico (el mas cercano a 0 si empatan; NaN
        // si ninguno vale), cuantas desviaciones esta sobre la media de todos (z), cuantas veces lo mas alto a mas de 1 s de el, sobre la media
        // (rel; infinito si no hay nada a mas de 1 s), y cuantos versos caen dentro con el
        internal const double SumaTauS = 0.08, SumaPrisaTauS = 0.25, SumaZMin = 5.0, SumaZPrisaMin = 5.5, SumaRelMin = 1.4, FinoSumaS = 0.3, FinoTauS = 0.03, MuertaS = 0.35, MitadesSumaS = 0.3;
        private static double SumaPico(float[] lg, int n, RocolaOsVozCurva c, List<double> tv, double tau, double desde, double hasta, out double z, out double rel, out int dentro)
        {
            z = 0; rel = 0; dentro = 0;
            double p = c.Periodo;
            int w = Math.Max(0, (int)Math.Round(tau / p)), j0 = (int)Math.Round(desde / p), j1 = (int)Math.Round(hasta / p), nd = j1 - j0 + 1;
            if (nd <= 0 || tv.Count == 0) return double.NaN;
            float[] m = ArrayPool<float>.Shared.Rent(n);
            double[] s = ArrayPool<double>.Shared.Rent(nd);
            int[] cn = ArrayPool<int>.Shared.Rent(nd);
            try
            {
                // (lo mejor de lg a +-w cuadros de cada uno)
                for (int i = 0; i < n; i++)
                {
                    float mx = float.NegativeInfinity;
                    for (int k = Math.Max(0, i - w), kf = Math.Min(n - 1, i + w); k <= kf; k++) if (lg[k] > mx) mx = lg[k];
                    m[i] = mx;
                }
                Array.Clear(s, 0, nd); Array.Clear(cn, 0, nd);
                foreach (double t in tv)
                {
                    int iv = c.Cuadro(t);
                    int ja = Math.Max(j0, -iv), jb = Math.Min(j1, n - 1 - iv);
                    for (int j = ja; j <= jb; j++) { s[j - j0] += m[iv + j]; cn[j - j0]++; }
                }
                int minimo = Math.Max(4, (tv.Count + 1) / 2);
                int jp = int.MinValue; double best = double.NegativeInfinity, suma = 0, suma2 = 0; int validos = 0;
                for (int q = 0; q < nd; q++)
                {
                    if (cn[q] < minimo) continue;
                    double v = s[q] / cn[q]; s[q] = v; validos++; suma += v; suma2 += v * v;
                    int j = j0 + q;
                    if (v > best || (v == best && Math.Abs(j) < Math.Abs(jp))) { best = v; jp = j; }
                }
                if (validos == 0) return double.NaN;
                double media = suma / validos, sd = Math.Sqrt(Math.Max(0, suma2 / validos - media * media));
                double rival = double.NegativeInfinity; int lejos = (int)Math.Ceiling(1.0 / p);
                for (int q = 0; q < nd; q++) if (cn[q] >= minimo && Math.Abs(j0 + q - jp) > lejos && s[q] > rival) rival = s[q];
                z = sd > 1e-12 ? (best - media) / sd : 0;
                rel = double.IsNegativeInfinity(rival) ? double.PositiveInfinity : rival - media > 1e-12 ? (best - media) / (rival - media) : double.PositiveInfinity;
                dentro = cn[jp - j0];
                return jp * p;
            }
            finally { ArrayPool<float>.Shared.Return(m); ArrayPool<double>.Shared.Return(s); ArrayPool<int>.Shared.Return(cn); }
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
