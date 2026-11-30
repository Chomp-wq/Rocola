using System;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        internal static readonly float[] AfinaCentros = { 63f, 125f, 250f, 500f, 1000f, 2000f, 4000f, 8000f };
        internal const int AfinaSinMedir = 39, AfinaMinDb = 40, AfinaMaxDb = 120;   // el deslizador: 39 = sin medir
        // Las ocho lecturas (un solo punto desde la sexta tanda; antes hubo hasta tres, que se promediaban).
        private static readonly float[] afinadoDb = { float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN };
        internal static float[] AfinadoPromedio() { return afinadoDb; }
        private static int afinadoPonderacion = 1;   // C de fabrica (la que se recomienda)
        internal static void LeeAfinado(string texto)
        {
            if (texto == null) return;
            string[] p = texto.Split(';');
            float[] d = afinadoDb;
            for (int b = 0; b < 8; b++)
            {
                float v;
                d[b] = (b < p.Length && float.TryParse(p[b].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)
                                && v >= AfinaMinDb && v <= AfinaMaxDb) ? v : float.NaN;
            }
        }
        internal static int PonderacionDe(string texto)
        {
            string t = (texto ?? "").Trim().ToUpperInvariant();
            return t == "A" ? 0 : t == "Z" ? 2 : 1;
        }
        internal static string NombreBanda(int b) { float f = AfinaCentros[b]; return f >= 1000f ? (f / 1000f).ToString("0") + " kHz" : f.ToString("0") + " Hz"; }

        // Ruido rosa en una octava (dos paso-banda de Robert Bristow-Johnson en cascada), cada canal con su ruido, a -20 dB eficaces por
        // canal: el nivel de cada banda se mide al armarlo (un segundo de ese mismo ruido) y se ajusta, asi todas salen igual. Una banda o
        // varias seguidas (con un silencio entre ellas). Todo se prepara al armarlo: al sonar no se reserva nada.
        internal sealed class PruebaBanda : ISampleProvider
        {
            internal const int Tasa = 44100;
            internal const double NivelDb = -20.0, Segundos = 8.0, PausaSeg = 1.5, FundidoSeg = 0.05;
            private readonly WaveFormat formato = WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2);
            private readonly int desde, cuantas;
            private readonly long porBanda, suena, total;
            private long pos;
            private readonly Generador[] gl, gr;
            private readonly double[] nivel;
            internal PruebaBanda(int b) : this(b, b) { }
            internal PruebaBanda(int desdeB, int hastaB)
            {
                desde = desdeB; cuantas = hastaB - desdeB + 1;
                suena = (long)(Tasa * Segundos);
                porBanda = cuantas > 1 ? suena + (long)(Tasa * PausaSeg) : suena;
                total = porBanda * (cuantas - 1) + suena;
                gl = new Generador[cuantas]; gr = new Generador[cuantas]; nivel = new double[cuantas];
                for (int k = 0; k < cuantas; k++)
                {
                    float fc = AfinaCentros[desde + k];
                    gl[k] = new Generador(fc, 31337u + (uint)k); gr[k] = new Generador(fc, 4242u + (uint)k);
                    Generador cal = new Generador(fc, 777u);
                    for (int i = 0; i < Tasa / 2; i++) cal.Siguiente();   // que se asiente
                    double s = 0; for (int i = 0; i < Tasa; i++) { double v = cal.Siguiente(); s += v * v; }
                    double ef = Math.Sqrt(s / Tasa);
                    nivel[k] = ef > 1e-12 ? Math.Pow(10.0, NivelDb / 20.0) / ef : 0.0;
                    for (int i = 0; i < Tasa / 2; i++) { gl[k].Siguiente(); gr[k].Siguiente(); }
                }
            }
            internal int Banda { get { return desde; } }
            internal int Desde { get { return desde; } }
            internal int Cuantas { get { return cuantas; } }
            internal bool Varias { get { return cuantas > 1; } }
            internal double Nivel { get { return nivel[0]; } }
            internal double NivelDe(int k) { return nivel[k]; }
            internal long Total { get { return total; } }
            // La banda que se oye con 'retrasoMs' de salida por delante (-1: en un silencio entre bandas o antes de empezar).
            internal int BandaOida(int retrasoMs)
            {
                long oido = pos - (long)Math.Max(0, retrasoMs) * Tasa / 1000;
                if (oido < 0) return -1;
                long k = oido / porBanda;
                if (k >= cuantas) k = cuantas - 1;
                if (oido - k * porBanda >= suena) return -1;
                return desde + (int)k;
            }
            public WaveFormat WaveFormat { get { return formato; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // ROCOLA OS g630: (XP) return Puente.Lee(Read, destino); — (30-11-2026, rendimiento) el delegado de la lectura se guarda en un campo: sin reservar uno nuevo en cada lectura del hilo del sonido
            public int Read(float[] buffer, int offset, int count)
            {
                int cuadros = count / 2, hechos = 0;
                long fundido = (long)(Tasa * FundidoSeg);
                for (; hechos < cuadros && pos < total; hechos++, pos++)
                {
                    int k = (int)(pos / porBanda); long en = pos - k * porBanda;
                    double l = 0.0, r = 0.0;
                    if (en < suena)
                    {
                        double env = 1.0;
                        if (en < fundido) env = en / (double)fundido;
                        else if (suena - en < fundido) env = (suena - en) / (double)fundido;
                        l = gl[k].Siguiente() * nivel[k] * env; r = gr[k].Siguiente() * nivel[k] * env;
                    }
                    buffer[offset + 2 * hechos] = (float)l;
                    buffer[offset + 2 * hechos + 1] = (float)r;
                }
                return hechos * 2;
            }

            internal sealed class Generador
            {
                private uint semilla;
                private double b0, b1, b2, b3, b4, b5, b6;
                private readonly double c0, c1, c2, d1, d2;
                private double x1, x2, y1, y2, z1, z2, w1, w2;
                internal Generador(double fc, uint s)
                {
                    semilla = s;
                    double w0 = 2.0 * Math.PI * fc / Tasa, bw = 1.0;   // una octava
                    double alfa = Math.Sin(w0) * Math.Sinh(Math.Log(2.0) / 2.0 * bw * w0 / Math.Sin(w0));
                    double a0 = 1.0 + alfa;
                    c0 = alfa / a0; c1 = 0.0; c2 = -alfa / a0; d1 = -2.0 * Math.Cos(w0) / a0; d2 = (1.0 - alfa) / a0;
                }
                internal double Siguiente()
                {
                    semilla = semilla * 1664525u + 1013904223u;
                    double w = (semilla >> 8) * (2.0 / 16777216.0) - 1.0;
                    b0 = 0.99886 * b0 + w * 0.0555179; b1 = 0.99332 * b1 + w * 0.0750759; b2 = 0.96900 * b2 + w * 0.1538520;
                    b3 = 0.86650 * b3 + w * 0.3104856; b4 = 0.55000 * b4 + w * 0.5329522; b5 = -0.7616 * b5 - w * 0.0168980;
                    double p = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362) * 0.11; b6 = w * 0.115926;
                    double y = c0 * p + c1 * x1 + c2 * x2 - d1 * y1 - d2 * y2; x2 = x1; x1 = p; y2 = y1; y1 = y;
                    double z = c0 * y + c1 * z1 + c2 * z2 - d1 * w1 - d2 * w2; z2 = z1; z1 = y; w2 = w1; w1 = z;
                    return z;
                }
            }
        }
    }
}
