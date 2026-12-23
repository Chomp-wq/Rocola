// `rocola-xp --prueba-clave-reusa`: la copia con la clave de color con memoria nueva y con la misma memoria: los mismos puntos y lo que tarda.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsPruebaClaveReusa
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-clave-reusa", Corre); }
        private static ulong Huella(SKBitmap b) { ulong h = 14695981039346656037UL; foreach (byte x in b.GetPixelSpan()) h = (h ^ x) * 1099511628211UL; return h; }
        private static int Corre(string[] args)
        {
            Random r = new Random(7); int mal = 0, n = 0;
            int[][] medidas = { new[] { 1180, 700 }, new[] { 1180, 70 }, new[] { 900, 560 }, new[] { 33, 17 }, new[] { 1180, 700 }, new[] { 1600, 1400 } };
            foreach (int[] m in medidas)
                for (int v = 0; v < 6; v++, n++)
                {
                    using (SKBitmap a = new SKBitmap(new SKImageInfo(m[0], m[1], SKColorType.Bgra8888, SKAlphaType.Premul)))
                    using (SKBitmap d1 = new SKBitmap(a.Info)) using (SKBitmap d2 = new SKBitmap(a.Info))
                    {
                        using (SKCanvas c = new SKCanvas(a))
                        {
                            c.Clear(v % 2 == 0 ? new SKColor(12, 8, 30) : SKColors.Transparent);
                            using (SKPaint p = new SKPaint { IsAntialias = true })
                                for (int i = 0; i < 60; i++) { p.Color = new SKColor((byte)r.Next(256), (byte)r.Next(256), (byte)r.Next(256), (byte)(i % 3 == 0 ? 255 : r.Next(256))); c.DrawCircle(r.Next(m[0]), r.Next(m[1]), r.Next(4, 60), p); }
                        }
                        Color k = Color.FromArgb(255, 12, 8, 30);
                        SKRect o = v < 3 ? new SKRect(0, 0, m[0], m[1]) : new SKRect(3, 2, m[0] - 5, m[1] - 4), d = v < 3 ? o : new SKRect(0.5f, 0, m[0] * 0.9f, m[1] - 1);
                        foreach (bool reusa in new[] { false, true })
                        {
                            Imagenes.ClaveReusa = reusa; SKBitmap q = reusa ? d2 : d1;
                            using (SKCanvas c = new SKCanvas(q)) { c.Clear(new SKColor(90, 20, 160)); Imagenes.Pinta(c, a, o, d, Filtro.Bilineal, false, false, Envoltura.Transparente, null, k, k); }
                        }
                        if (Huella(d1) != Huella(d2)) { mal++; Console.WriteLine("MAL " + m[0] + "x" + m[1] + " v" + v); }
                    }
                }
            Console.WriteLine("clave: " + n + " imagenes, " + mal + " distintas");
            foreach (int alto in new[] { 700, 70 })
                using (SKBitmap a = new SKBitmap(new SKImageInfo(1180, alto, SKColorType.Bgra8888, SKAlphaType.Premul))) using (SKBitmap b = new SKBitmap(a.Info)) using (SKCanvas c = new SKCanvas(b))
                {
                    a.Erase(new SKColor(12, 8, 30)); Color k = Color.FromArgb(255, 12, 8, 30); double[][] t = { new double[400], new double[400] };
                    for (int i = 0; i < 800; i++)
                    {
                        Imagenes.ClaveReusa = (i & 1) == 1; long t0 = Stopwatch.GetTimestamp();
                        Imagenes.Pinta(c, a, new SKRect(0, 0, 1180, alto), new SKRect(0, 0, 1180, alto), Filtro.Bilineal, false, false, Envoltura.Transparente, null, k, k);
                        t[i & 1][i >> 1] = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
                    }
                    Array.Sort(t[0]); Array.Sort(t[1]);
                    Console.WriteLine("1180x" + alto + ": memoria nueva p50 " + t[0][200].ToString("0.000") + " p95 " + t[0][380].ToString("0.000") + " ms; la misma p50 " + t[1][200].ToString("0.000") + " p95 " + t[1][380].ToString("0.000") + " ms");
                }
            Imagenes.ClaveReusa = true;
            return mal == 0 ? 0 : 1;
        }
    }
}
