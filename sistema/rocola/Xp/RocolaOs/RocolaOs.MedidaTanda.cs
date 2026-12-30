// ROCOLA OS (la 68, solo rendimiento): MEDIR POR TANDAS. El A4 del bar tiene 1 MB de L2 para sus dos nucleos y un bloque por descompresor, billar y medidor no
// cabia: cada pieza echaba a la anterior. Aqui sale del descompresor (con su analisis y lo crudo) una tanda de ocho bloques, en trozos chicos, y despues pasan
// las demas piezas. Las mismas muestras en el mismo orden. ROCOLA_PRUEBA_TANDA=0: como antes (para comparar).
using System;
using NAudio.Wave;

namespace Rocola
{
    internal sealed class RocolaOsTanda68 : ILeeArreglo
    {
        internal static bool Puesta = Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_TANDA") != "0";
        internal const int Bloques = 8, Trozo = 2304, Tanda = 65536 / Trozo * Trozo;
        private readonly ISampleProvider src;
        private readonly float[] b = RocolaOsMesaMedida.F(Tanda);
        private int i, n; private bool acabo;
        internal RocolaOsTanda68(ISampleProvider s) { src = s; }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)
        public int Read(float[] d, int o, int c)
        {
            if (i >= n)
            {
                if (acabo) return 0;
                i = n = 0;
                while (n < b.Length) { int r = src.Read(b, n, Math.Min(Trozo, b.Length - n)); if (r <= 0) { acabo = true; break; } n += r; }
                if (n == 0) return 0;
            }
            int k = Math.Min(c, n - i); Array.Copy(b, i, d, o, k); i += k; return k;
        }
    }
}
