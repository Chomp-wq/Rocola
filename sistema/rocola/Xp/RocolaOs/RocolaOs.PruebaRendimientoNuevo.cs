// ROCOLA OS (30-11-2026, rendimiento): las comprobaciones de las mejoras de rendimiento que comparan lo nuevo con lo de antes DENTRO del mismo
// programa (la huella de toda la cadena esta en RocolaOs.PruebaRendimiento.cs y se compara entre dos programas):
//   sumapar            la suma del convertidor de frecuencia con cuatro acumuladores contra el bucle de antes: diferencia maxima y tiempos
//   fft                la FFT de la medida (Hace) contra la de antes (HaceViejo), y la del billar contra su copia de antes: bit a bit
//   mp3directo ARCH... el MP3 como float directo contra el SampleChannel de siempre: bit a bit
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsPruebaRendNuevo
        {
            private static string N(double v, string f) { return v.ToString(f, CultureInfo.InvariantCulture); }

            internal static int SumaPar()
            {
                const int taps = 200, capacidad = 512;
                Random az = new Random(12345);
                double[] fl = new double[taps * 4];   // varios restos de filtro, uno tras otro (un sinc con ventana, lo de siempre)
                for (int k = 0; k < 4; k++)
                    for (int j = 0; j < taps; j++)
                    {
                        double x = (j - taps / 2 + 0.25 * k) * 0.45, v = x == 0 ? 1.0 : Math.Sin(Math.PI * x) / (Math.PI * x);
                        fl[k * taps + j] = v * (0.5 + 0.5 * Math.Cos(Math.PI * (j - taps / 2 + 0.25 * k) / (taps / 2 + 1))) * 0.45;
                    }
                double[] an = new double[capacidad * 2 * 2];   // el anillo y su espejo
                for (int i = 0; i < capacidad * 2; i++) { double v = (float)((az.NextDouble() * 2 - 1) * (0.2 + 0.8 * az.NextDouble())); an[i] = v; an[i + capacidad * 2] = v; }
                int ventanas = 400000;
                long difFloat = 0; double maxRel = 0, maxFloatAbs = 0, maxSuma = 0;
                for (int w = 0; w < ventanas; w++)
                {
                    int desde = w % 7 == 0 ? az.Next(0, 40) : 0, hasta = w % 11 == 0 ? taps - az.Next(0, 40) : taps;
                    int ring = az.Next(0, capacidad) * 2, q = az.Next(0, 4) * taps;
                    double i0, d0, i1, d1;
                    RocolaOsSumaPar.Vieja(fl, q, an, ring, desde, hasta, out i0, out d0);
                    RocolaOsSumaPar.Suma(fl, q, an, ring, desde, hasta, out i1, out d1);
                    for (int c = 0; c < 2; c++)
                    {
                        double a = c == 0 ? i0 : d0, b = c == 0 ? i1 : d1;
                        double rel = Math.Abs(a - b) / Math.Max(1e-12, Math.Abs(a)); if (Math.Abs(a) > 1e-3 && rel > maxRel) maxRel = rel;
                        if ((float)a != (float)b) { difFloat++; maxFloatAbs = Math.Max(maxFloatAbs, Math.Abs((float)a - (float)b)); }
                        maxSuma = Math.Max(maxSuma, Math.Abs(a - b));
                    }
                }
                Console.WriteLine("SUMAPAR ventanas=" + ventanas + " muestras=" + 2L * ventanas + " distintas_en_float=" + difFloat + " fraccion=" + N((double)difFloat / (2L * ventanas), "0.000000")
                    + " dif_max_doble=" + maxSuma.ToString("0.0e+00", CultureInfo.InvariantCulture) + " dif_rel_max=" + maxRel.ToString("0.0e+00", CultureInfo.InvariantCulture)
                    + " dif_max_float_db=" + (maxFloatAbs > 0 ? N(20 * Math.Log10(maxFloatAbs), "0.0") : "-inf") + " (dB respecto a plena escala)");
                // tiempos (en esta maquina, que no es el A4)
                double dummy = 0; int rep = 600000;
                for (int pasada = 0; pasada < 2; pasada++)
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    for (int r = 0; r < rep; r++) { double i0, d0; RocolaOsSumaPar.Vieja(fl, (r & 3) * taps, an, (r & 255) * 2, 0, taps, out i0, out d0); dummy += i0 + d0; }
                    double tv = sw.Elapsed.TotalMilliseconds * 1e6 / rep; sw.Restart();
                    for (int r = 0; r < rep; r++) { double i0, d0; RocolaOsSumaPar.Suma(fl, (r & 3) * taps, an, (r & 255) * 2, 0, taps, out i0, out d0); dummy += i0 + d0; }
                    double tn = sw.Elapsed.TotalMilliseconds * 1e6 / rep;
                    if (pasada == 1) Console.WriteLine("SUMAPAR tiempo_vieja_ns=" + N(tv, "0.0") + " tiempo_nueva_ns=" + N(tn, "0.0") + " veces=" + N(tv / tn, "0.00") + " (" + dummy.ToString("0.0", CultureInfo.InvariantCulture) + ")");
                }
                return 0;
            }

            // la FFT compleja de antes del billar (giros con salto y sg * seno), copiada tal cual
            private static void Billar2Vieja(RocolaOsBillar2Fft.Tablas t, double[] r, double[] m, bool inversa, bool escala)
            {
                int h = t.H; int[] br = t.Bits;
                for (int i = 1; i < h; i++) { int j = br[i]; if (j > i) { double a = r[i]; r[i] = r[j]; r[j] = a; a = m[i]; m[i] = m[j]; m[j] = a; } }
                double[] tc = t.CosH, ts = t.SinH;
                double sg = inversa ? 1.0 : -1.0;
                for (int size = 2; size <= h; size <<= 1)
                {
                    int half = size >> 1, paso = h / size;
                    for (int i = 0; i < h; i += size)
                        for (int j = i, k = 0; j < i + half; j++, k += paso)
                        {
                            double wr = tc[k], wi = sg * ts[k];
                            int b = j + half;
                            double rb = r[b], mb = m[b];
                            double tr = rb * wr - mb * wi, ti = rb * wi + mb * wr;
                            r[b] = r[j] - tr; m[b] = m[j] - ti;
                            r[j] += tr; m[j] += ti;
                        }
                }
                if (inversa && escala) { double s = 1.0 / h; for (int i = 0; i < h; i++) { r[i] *= s; m[i] *= s; } }
            }
            private static bool Iguales(double[] a, double[] b) { for (int i = 0; i < a.Length; i++) if (BitConverter.DoubleToInt64Bits(a[i]) != BitConverter.DoubleToInt64Bits(b[i])) return false; return true; }

            internal static int Fft()
            {
                Random az = new Random(777);
                int malas = 0, hechas = 0;
                for (int n = 2; n <= 1 << 16; n <<= 1)
                    for (int inv = 0; inv < 2; inv++)
                    {
                        double[] r0 = new double[n], i0 = new double[n];
                        for (int k = 0; k < n; k++) { r0[k] = az.NextDouble() * 2 - 1; i0[k] = az.NextDouble() * 2 - 1; }
                        if (n >= 8) { r0[1] = -0.0; i0[2] = -0.0; r0[3] = 0.0; }
                        double[] ra = (double[])r0.Clone(), ia = (double[])i0.Clone(), rb = (double[])r0.Clone(), ib = (double[])i0.Clone();
                        RocolaOsFft.Hace(ra, ia, inv == 1); RocolaOsFft.HaceViejo(rb, ib, inv == 1); hechas++;
                        if (!Iguales(ra, rb) || !Iguales(ia, ib)) { malas++; Console.WriteLine("FFT MAL medida n=" + n + " inversa=" + inv); }
                        if (n >= 16)
                        {   // la del billar: N = 2n, H = n
                            RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(2 * n);
                            double[] rc = (double[])r0.Clone(), ic = (double[])i0.Clone(), rd = (double[])r0.Clone(), id = (double[])i0.Clone();
                            f.ComplejaSinEscala(rc, ic, inv == 1);
                            Billar2Vieja(RocolaOsBillar2Fft.Tablas.De(2 * n), rd, id, inv == 1, false); hechas++;
                            if (!Iguales(rc, rd) || !Iguales(ic, id)) { malas++; Console.WriteLine("FFT MAL billar n=" + n + " inversa=" + inv); }
                        }
                    }
                Console.WriteLine("FFT comparaciones=" + hechas + " distintas=" + malas + (malas == 0 ? " (bit a bit, tambien ceros con signo)" : ""));
                return malas == 0 ? 0 : 1;
            }

            internal static int Mp3Directo(string[] a)
            {
                int malos = 0;
                for (int i = 1; i < a.Length; i++)
                {
                    float[] v0, v1; double t0, t1;
                    RocolaOsFuenteFlotante.DirectoApagado = true;
                    RocolaOsFuenteFlotante f = new RocolaOsFuenteFlotante(a[i], false, false);
                    try { Stopwatch sw = Stopwatch.StartNew(); v0 = Lee(f); t0 = sw.Elapsed.TotalMilliseconds; } finally { f.Dispose(); }
                    RocolaOsFuenteFlotante.DirectoApagado = false;
                    f = new RocolaOsFuenteFlotante(a[i], false, false);
                    try { Stopwatch sw = Stopwatch.StartNew(); v1 = Lee(f); t1 = sw.Elapsed.TotalMilliseconds; } finally { f.Dispose(); }
                    bool igual = v0.Length == v1.Length;
                    for (int k = 0; igual && k < v0.Length; k++) if (BitConverter.SingleToInt32Bits(v0[k]) != BitConverter.SingleToInt32Bits(v1[k])) igual = false;
                    if (!igual) malos++;
                    Console.WriteLine("MP3DIRECTO " + Path.GetFileName(a[i]) + " muestras=" + v0.Length + " igual=" + (igual ? "si" : "NO") + " ms_sampleChannel=" + N(t0, "0.0") + " ms_directo=" + N(t1, "0.0"));
                }
                return malos == 0 ? 0 : 1;
            }
            private static float[] Lee(IAudioSource s)
            {
                System.Collections.Generic.List<float> l = new System.Collections.Generic.List<float>(1 << 20);
                float[] b = new float[5000]; int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) for (int i = 0; i < n; i++) l.Add(b[i]);
                return l.ToArray();
            }
        }
    }
}
