// ROCOLA OS (la 55, TEA): LA TECNICA 23, QUITAR EL ZUMBIDO DE LA CORRIENTE «A FONDO» (clave tecnica_zumbido_mas, APAGADA de fabrica; cadenas A y B).
//
// LO QUE YA HABIA (el encargo creia que no): la «T6» de la rocola de XP SI paso a la cadena nueva (CADENA_NUEVA.md §2): la medida nueva mide el zumbido de lo
// crudo (MedidorZumbido, 50 o 60 Hz, solo en el 20 % mas callado de la cancion; el dato va en la ficha, ZumbidoHz) y, en las canciones con zumbido, la cadena A y la B
// llevan SIEMPRE (sin interruptor) las muescas de QuitaZumbido: la fundamental y sus tres armonicos siguientes, de 2 Hz de ancho, justo despues de la entrada y
// antes de los arreglos fijos, del mono y del paso alto. Eso se queda IGUAL (con la tecnica apagada, bit a bit).
// LO QUE ESTA TECNICA ANADE: dos muescas mas, el 5.o y el 6.o armonico (300 y 360 Hz con 60; 250 y 300 con 50): el zumbido de un rectificador de onda completa
// y de las fuentes conmutadas trae armonicos hasta ahi y, con la B, el bajo virtual (que toma lo que el paso alto quita) los multiplica. La medida no cambia (no se
// vuelve a medir nada; el cambio en la energia es de menos de 0,02 dB aun con un zumbido mas fuerte que la musica: se comprueba en la prueba) ni la huella de la B. Solo actua en canciones con
// zumbido medido (las demas no llevan la etapa); fija por cancion, no mueve el volumen ni el tono fuera de esos 2 Hz de cada muesca.
// La etapa es la de XP (Codigo/Zumbido.cs, Codigo/ no se toca) con 6 muescas: el mismo biquad «notch» (Audio EQ Cookbook, Q = f/2), el mismo disco continuo.
using System;
using NAudio.Wave;

namespace Rocola
{
    internal sealed class RocolaOsQuitaZumbidoMas : ISampleProvider
    {
        internal const double AnchoHz = QuitaZumbido.AnchoHz;
        internal const int Muescas = 6;                      // la fundamental y sus cinco armonicos siguientes
        internal const double RampaS = QuitaZumbido.RampaS;
        private readonly ISampleProvider fuente;
        private readonly int ch, nm;
        private readonly double[] b0, b1, a1, a2;
        private readonly double[] est;
        private int canal;
        private readonly int rampaN;
        private int mezcla;
        internal readonly int Hz;
        private volatile RocolaOsQuitaZumbidoMas anterior;
        private bool empezo;

        internal RocolaOsQuitaZumbidoMas(ISampleProvider s, int hz)
        {
            fuente = s; Hz = hz; ch = Math.Max(1, s.WaveFormat.Channels);
            int tasa = s.WaveFormat.SampleRate;
            int n = 0;
            for (int k = 1; k <= Muescas; k++) if (hz * k < 0.45 * tasa) n++;
            nm = n;
            b0 = new double[nm]; b1 = new double[nm]; a1 = new double[nm]; a2 = new double[nm];
            for (int k = 0; k < nm; k++)
            {
                double f = hz * (k + 1), w = 2.0 * Math.PI * f / tasa, q = f / AnchoHz, alfa = Math.Sin(w) / (2.0 * q), a0 = 1.0 + alfa;
                b0[k] = 1.0 / a0; b1[k] = -2.0 * Math.Cos(w) / a0; a1[k] = b1[k]; a2[k] = (1.0 - alfa) / a0;
            }
            est = new double[ch * nm * 4];
            rampaN = Math.Max(1, (int)(RampaS * tasa));
            mezcla = rampaN;
        }
        public WaveFormat WaveFormat { get { return fuente.WaveFormat; } }
        internal void Sigue(RocolaOsQuitaZumbidoMas previa) { if (previa != null && !object.ReferenceEquals(previa, this)) anterior = previa; }
        private void Hereda()
        {
            RocolaOsQuitaZumbidoMas a = anterior; anterior = null;
            if (a == null || a.Hz != Hz || a.ch != ch || a.nm != nm || a.WaveFormat.SampleRate != WaveFormat.SampleRate) return;
            Array.Copy(a.est, est, est.Length); canal = a.canal; mezcla = a.mezcla;
        }
        public int Read(Span<float> destino) { return Puente.Lee(Read, destino); }   // NAudio 3 (Puente.cs)
        public int Read(float[] buffer, int offset, int count)
        {
            if (!empezo) { empezo = true; Hereda(); }
            int n = fuente.Read(buffer, offset, count);
            if (n <= 0) return n;
            int c = canal;
            for (int i = offset; i < offset + n; i++)
            {
                double x = buffer[i], y = x;
                int e = c * nm * 4;
                for (int k = 0; k < nm; k++, e += 4)
                {
                    double v = b0[k] * (y + est[e + 1]) + b1[k] * est[e] - a1[k] * est[e + 2] - a2[k] * est[e + 3];
                    est[e + 1] = est[e]; est[e] = y; est[e + 3] = est[e + 2]; est[e + 2] = v;
                    y = v;
                }
                if (c == 0 && mezcla < rampaN) mezcla++;
                buffer[i] = mezcla >= rampaN ? (float)y : (float)(x + (y - x) * mezcla / (double)rampaN);
                if (++c == ch) c = 0;
            }
            canal = c;
            return n;
        }
    }

    public partial class Form1
    {
        // el zumbido de una cancion en la cadena (la medida tambien): las muescas de siempre o, con la tecnica 23, las de a fondo
        internal static ISampleProvider RocolaOsZumbidoPon(ISampleProvider x, int hz)
        {
            if (hz <= 0) return x;
            if (RocolaOsTecnicas.ZumbidoMas) return new RocolaOsQuitaZumbidoMas(x, hz);
            return new QuitaZumbido(x, hz, true);
        }
    }
}
