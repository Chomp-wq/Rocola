// ROCOLA OS (la 59): `rocola-xp --prueba-eq-una` comprueba que el ecualizador del dueno, calculando una sola vez cuando los dos lados son iguales,
// saca bit a bit lo mismo que con la cuenta doble (y lo que se ahorra en esta maquina). Senales inventadas; nada se oye.
using System;
using System.Diagnostics;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private sealed class RocolaOsEqUnaFuente : ISampleProvider
        {
            private readonly float[] d; private int p;
            internal RocolaOsEqUnaFuente(float[] x) { d = x; }
            public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
            public int Read(Span<float> destino) { int n = Math.Min(destino.Length, d.Length - p); d.AsSpan(p, n).CopyTo(destino); p += n; return n; }
        }

#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraEqUnaPrueba() { RocolaOsOrdenes.ConHilos("--prueba-eq-una", RocolaOsEqUnaPrueba); }

        private static int RocolaOsEqUnaPrueba(string[] a)
        {
            const int n = 44100 * 20;
            Random r = new Random(59);
            float[] x = new float[2 * n];
            for (int i = 0; i < n; i++)
            {
                double s = i / 44100.0;
                float v = (float)(0.3 * Math.Sin(2 * Math.PI * 90 * s) + 0.2 * Math.Sin(2 * Math.PI * 1500 * s) + 0.1 * (r.NextDouble() * 2 - 1));
                float w = v;
                if (s >= 8 && s < 9) w = -v;                                  // un tramo con los lados distintos
                else if (s >= 9 && s < 9.001) w = v * 0.5f;                   // y otro cortito
                if (s >= 12 && s < 14) { v = 0f; w = 0f; }                    // silencio (las colas bajan a cero)
                if (s >= 14 && s < 14.5) { v = 0f; w = -0f; }                 // -0 no es lo mismo que 0, bit a bit
                x[2 * i] = v; x[2 * i + 1] = w;
            }
            int[] curva = { 6, -4, 3, 0, -6, 2, 5, -3, 4, 8 };
            float[][] y = new float[2][]; double[] seg = new double[2]; long unas = 0;
            for (int modo = 0; modo < 2; modo++)
            {
                RocolaOsEqDuenoPieza.SinAtajo = modo == 0;
                int lecturas = 0;
                RocolaOsEqDuenoPieza e = new RocolaOsEqDuenoPieza(new RocolaOsEqUnaFuente(x), null, false, null);
                e.Pide = () => lecturas < 200 ? curva : lecturas < 500 ? new int[10] : curva;   // (tambien con la rampa y con todo en 0)
                float[] buf = new float[882], sal = new float[2 * n];
                int p = 0, k;
                Stopwatch sw = Stopwatch.StartNew();
                while ((k = e.Read(buf, 0, buf.Length)) > 0) { Array.Copy(buf, 0, sal, p, k); p += k; lecturas++; }
                seg[modo] = sw.Elapsed.TotalSeconds; y[modo] = sal; if (modo == 1) unas = e.Unas;
            }
            RocolaOsEqDuenoPieza.SinAtajo = false;
            long distintas = 0;
            for (int i = 0; i < 2 * n; i++) if (BitConverter.SingleToInt32Bits(y[0][i]) != BitConverter.SingleToInt32Bits(y[1][i])) distintas++;
            Console.WriteLine((distintas == 0 ? "BIEN" : "MAL") + "  con una sola cuenta sale bit a bit lo mismo (" + distintas + " muestras distintas de " + 2 * n + ")");
            Console.WriteLine((unas > 0 ? "BIEN" : "MAL") + "  la una sola cuenta se uso en " + unas + " bloques");
            Console.WriteLine("INFO  cuenta doble " + (seg[0] * 1000).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " ms, una " + (seg[1] * 1000).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " ms (20 s de sonido)");
            return distintas == 0 && unas > 0 ? 0 : 1;
        }
    }
}
