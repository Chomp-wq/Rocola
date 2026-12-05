// ROCOLA OS (encargo D de sistema-49, 4-12-2026; CADENA_NUEVA_B.md, «Corregir las bocinas con el celular»): LA SENAL DE MEDIDA. Solo cuentas
// (sin NAudio de salida, sin Form1): lo que toca la rocola para que el dueno la grabe con el celular, y lo mismo, exacto, para que el analisis
// (RocolaOs.BocinasCelularMide.cs) la reconozca y la deconvuelva.
//
// LA FORMA (todo a 44 100 Hz, mono; suena igual por las dos bocinas, como suena la B): 31,4 s
//     0,0 a 1,5 s   silencio: el ruido del local, sin la rocola (con el se sabe si el celular borra el silencio o sube la ganancia)
//     1,5 a 2,4 s   LA MARCA: dos barridos lineales de 1,5 a 5 kHz, de 0,3 s, con 0,3 s entre ellos (se encuentran en cualquier grabacion por
//                   correlacion, y como son iguales, si el segundo sale a otro nivel el celular esta moviendo la ganancia)
//     2,9 a 4,4 s   LA ESCALERA: tres pitidos de 1 kHz de 0,3 s a -18, -9 y 0 dB (de 0,6 s en 0,6 s): una grabadora que comprime o sube sola
//                   la ganancia no los deja a 9 dB uno de otro
//     5,4 a 15,4 s  EL BARRIDO DE SUBIDA: un seno exponencial (Farina) de 40 Hz a 16 kHz en 10 s (1,2 s por octava)
//     18,4 a 28,4 s EL BARRIDO DE BAJADA: el mismo, de 16 kHz a 40 Hz (con subida y bajada, un celular cuya ganancia cambia con el tiempo da dos
//                   respuestas distintas: la de un local no)
//     28,4 a 31,4 s silencio: la cola del local (la reverberacion de la nave) y el ruido otra vez
// EL NIVEL: pico 0,18 (-14,9 dBFS; eficaz de los barridos -17,9 dBFS, lo mismo que la musica a -18 LUFS de la rocola): suena a volumen de
// musica (con el volumen del dueno) y no recorta nada: un seno tiene 3 dB de cresta; no asusta en el bar.
// POR QUE ESTOS NUMEROS (el motivo de cada uno, para el informe y para quien lo cambie):
//   - 10 s por barrido: la energia del barrido sube con su duracion (10 s son 10 dB sobre 1 s): con el ruido de un bar el barrido de 10 s da
//     35 a 40 dB sobre el ruido en cada banda, y mas de 10 s ya no aguanta quieto el dueno ni el celular.
//   - dos barridos (subida y bajada) y no uno repetido: se promedian (+3 dB) y, sobre todo, se comparan.
//   - de 40 Hz a 16 kHz: la confianza va de 100 Hz a 10 kHz (RocolaOs.BocinasCelularCurva.cs); el barrido sobra por los dos lados para que
//     la deconvolucion no tenga orillas dentro de lo que se usa.
using System;

namespace Rocola
{
    internal static class RocolaOsBocinasSenal
    {
        internal const int Tasa = 44100;
        internal const double Pico = 0.18;                    // lo que suena de pico (el nivel de los pitidos y de los barridos)
        internal const double F1 = 40.0, F2 = 16000.0;        // el barrido
        internal const double DuraBarrido = 10.0;             // s
        internal const double Entrada = 1.5;                  // silencio de delante
        internal const double MarcaDura = 0.30, MarcaSep = 0.30, MarcaF1 = 1500.0, MarcaF2 = 5000.0;
        internal const double Marca1 = 1.5, Marca2 = 2.1;     // donde empiezan los dos barridos de la marca
        internal const double Escalera1 = 2.9, EscaleraPaso = 0.6, EscaleraDura = 0.30, EscaleraHz = 1000.0;
        internal static readonly double[] EscaleraDb = { -18.0, -9.0, 0.0 };
        internal const double BarridoSube = 5.4, BarridoBaja = 18.4;
        internal const double Total = 31.4;
        internal const double Fundido = 0.02;                 // s de entrada y salida de cada pitido y barrido (sin chasquidos)

        internal static int Muestras { get { return (int)Math.Round(Total * Tasa); } }

        // EL BARRIDO (sin colocar): double[DuraBarrido * Tasa]; sube (de F1 a F2) o baja (de F2 a F1), con su entrada y salida de 20 ms
        internal static double[] Barrido(bool sube)
        {
            int n = (int)Math.Round(DuraBarrido * Tasa);
            double L = DuraBarrido / Math.Log(F2 / F1);
            double[] x = new double[n];
            int f = (int)Math.Round(Fundido * Tasa);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Tasa;
                double fase = sube ? 2.0 * Math.PI * F1 * L * (Math.Exp(t / L) - 1.0) : 2.0 * Math.PI * F2 * L * (1.0 - Math.Exp(-t / L));
                x[i] = Pico * Math.Sin(fase) * Ventana(i, n, f);
            }
            return x;
        }
        // UNO DE LOS DOS BARRIDOS DE LA MARCA: lineal de MarcaF1 a MarcaF2 en MarcaDura
        internal static double[] ChirpMarca()
        {
            int n = (int)Math.Round(MarcaDura * Tasa);
            double[] x = new double[n];
            int f = (int)Math.Round(Fundido * Tasa);
            double k = (MarcaF2 - MarcaF1) / MarcaDura;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Tasa;
                x[i] = Pico * Math.Sin(2.0 * Math.PI * (MarcaF1 * t + 0.5 * k * t * t)) * Ventana(i, n, f);
            }
            return x;
        }
        // UN PITIDO DE LA ESCALERA (de 1 kHz a 'db' dB bajo el pico)
        internal static double[] Pitido(double db)
        {
            int n = (int)Math.Round(EscaleraDura * Tasa);
            double[] x = new double[n];
            int f = (int)Math.Round(Fundido * Tasa);
            double a = Pico * Math.Pow(10.0, db / 20.0);
            for (int i = 0; i < n; i++) x[i] = a * Math.Sin(2.0 * Math.PI * EscaleraHz * i / Tasa) * Ventana(i, n, f);
            return x;
        }
        private static double Ventana(int i, int n, int f)
        {
            if (f > 0 && i < f) { double s = Math.Sin(0.5 * Math.PI * i / f); return s * s; }
            if (f > 0 && n - 1 - i < f) { double s = Math.Sin(0.5 * Math.PI * (n - 1 - i) / f); return s * s; }
            return 1.0;
        }
        private static void Pon(double[] y, double[] x, double desdeS)
        {
            int o = (int)Math.Round(desdeS * Tasa);
            for (int i = 0; i < x.Length && o + i < y.Length; i++) y[o + i] += x[i];
        }

        // TODA LA SENAL (mono), una vez por sesion (5,5 MB)
        private static float[] cache;
        private static readonly object cerrojo = new object();
        private static int horneando;
        internal static void Hornea()
        {
            if (cache != null || System.Threading.Interlocked.Exchange(ref horneando, 1) != 0) return;
            RocolaOs.Hilo("bocinas-senal", delegate { try { Todo(); } catch { } });
        }
        internal static float[] Todo()
        {
            lock (cerrojo)
            {
                if (cache != null) return cache;
                double[] y = new double[Muestras];
                double[] c = ChirpMarca();
                Pon(y, c, Marca1); Pon(y, c, Marca2);
                for (int k = 0; k < EscaleraDb.Length; k++) Pon(y, Pitido(EscaleraDb[k]), Escalera1 + k * EscaleraPaso);
                Pon(y, Barrido(true), BarridoSube);
                Pon(y, Barrido(false), BarridoBaja);
                float[] f = new float[y.Length];
                for (int i = 0; i < f.Length; i++) f[i] = (float)y[i];
                cache = f;
                return f;
            }
        }
    }

    // LO QUE SUENA, para la salida de la rocola: la senal entera, en estereo con el mismo en los dos (como suena la B), sin pasar por ninguna cadena
    internal sealed class RocolaOsBocinasSenalSuena : NAudio.Wave.ISampleProvider
    {
        private readonly float[] x = RocolaOsBocinasSenal.Todo();
        private readonly NAudio.Wave.WaveFormat formato = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(RocolaOsBocinasSenal.Tasa, 2);
        private int pos;
        public NAudio.Wave.WaveFormat WaveFormat { get { return formato; } }
        internal double Segundos { get { return (double)pos / RocolaOsBocinasSenal.Tasa; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)
        public int Read(float[] buffer, int offset, int count)
        {
            int cuadros = Math.Min(count / 2, x.Length - pos), q = offset;
            for (int i = 0; i < cuadros; i++) { float v = x[pos + i]; buffer[q++] = v; buffer[q++] = v; }
            pos += cuadros;
            return cuadros * 2;
        }
    }
}
