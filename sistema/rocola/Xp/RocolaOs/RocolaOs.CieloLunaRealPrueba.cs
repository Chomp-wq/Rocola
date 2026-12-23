// ROCOLA OS (1-12-2026): LA PRUEBA DE LA LUNA DE VERDAD. `rocola-xp --prueba-luna-real [CARPETA]` hornea a lado 128 las fases 0,10; 0,25; 0,40; 0,50 y 0,75
// con RocolaOsCieloLunaReal (sin tarjeta ni reloj) y comprueba: (a) llena, casi todo el disco opaco y claro; (b) cuarto creciente, la mitad derecha iluminada y la
// izquierda casi transparente; (c) cuarto menguante, al reves; (d) fuera del disco el alfa es 0; (e) ningun canal pasa del alfa (premultiplicado); (f) dos
// horneadas dan los mismos bytes; (g) con la clave apagada el enchufe da los mismos bytes que Form1.HorneaLuna. Con una carpeta guarda un PNG por fase
// sobre un fondo azul noche. Mapas: NASA's Scientific Visualization Studio (CGI Moon Kit, uso libre).
using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsCieloLunaRealPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-luna-real", Prueba); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        // alfa medio de una zona del disco (x de x0 a x1, dentro de 0,92 del radio), y cuantos puntos opacos y claros hay
        private static void Mide(byte[] d, int lado, bool derecha, bool izquierda, out double alfaMedio, out double opacosClaros)
        {
            double R = lado * 0.5 - 1.0, c = lado * 0.5, sa = 0; int n = 0, oc = 0;
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    double ux = (x + 0.5 - c) / R, uy = (y + 0.5 - c) / R;
                    if (ux * ux + uy * uy > 0.92 * 0.92) continue;
                    if (derecha && ux < 0.05) continue; if (izquierda && ux > -0.05) continue;
                    int i = (y * lado + x) * 4; int A = d[i + 3];
                    sa += A / 255.0; n++;
                    if (A >= 240 && (d[i] + d[i + 1] + d[i + 2]) / 3.0 > 80) oc++;
                }
            alfaMedio = n > 0 ? sa / n : 0; opacosClaros = n > 0 ? (double)oc / n : 0;
        }

        internal static int Prueba(string[] a)
        {
            const int lado = 128;
            string carpeta = a.Length > 0 ? a[0] : null;
            if (!RocolaOsCieloLunaReal.CargaMapas()) { Console.WriteLine("MAL   los mapas no cargan"); return 1; }
            double[] fases = { 0.10, 0.25, 0.40, 0.50, 0.75 };
            byte[][] bytes = new byte[fases.Length][];
            for (int k = 0; k < fases.Length; k++)
            {
                using (SKBitmap b = RocolaOsCieloLunaReal.Hornea(lado, fases[k]))
                {
                    Si("p=" + fases[k].ToString("0.00") + ": horneada de " + lado + " x " + lado + " (" + b.Width + " x " + b.Height + ", " + b.ColorType + ", " + b.AlphaType + ")",
                        b.Width == lado && b.Height == lado && b.ColorType == SKColorType.Bgra8888 && b.AlphaType == SKAlphaType.Premul);
                    bytes[k] = b.GetPixelSpan().ToArray();
                    if (carpeta != null)
                    {
                        Directory.CreateDirectory(carpeta);
                        using (SKBitmap fondo = new SKBitmap(lado + 40, lado + 40)) using (SKCanvas cv = new SKCanvas(fondo))
                        {
                            cv.Clear(new SKColor(0x14, 0x1a, 0x40)); cv.DrawBitmap(b, 20, 20);
                            using (SKImage im = SKImage.FromBitmap(fondo)) using (SKData dt = im.Encode(SKEncodedImageFormat.Png, 100))
                                File.WriteAllBytes(Path.Combine(carpeta, "luna-real-" + fases[k].ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ".png"), dt.ToArray());
                        }
                    }
                }
            }
            double am, oc;
            Mide(bytes[3], lado, false, false, out am, out oc);
            Console.WriteLine("      llena: alfa medio " + am.ToString("0.000") + ", opacos y claros " + oc.ToString("0.000"));
            Si("luna llena: casi todo el disco opaco y claro", oc > 0.9 && am > 0.97);
            double aD, aI, o1;
            Mide(bytes[1], lado, true, false, out aD, out o1); Mide(bytes[1], lado, false, true, out aI, out o1);
            Console.WriteLine("      cuarto creciente: alfa medio derecha " + aD.ToString("0.000") + ", izquierda " + aI.ToString("0.000"));
            Si("cuarto creciente: la derecha iluminada y la izquierda casi transparente (< 0,06)", aD > 0.8 && aI < 0.06);
            Mide(bytes[4], lado, true, false, out aD, out o1); Mide(bytes[4], lado, false, true, out aI, out o1);
            Console.WriteLine("      cuarto menguante: alfa medio derecha " + aD.ToString("0.000") + ", izquierda " + aI.ToString("0.000"));
            Si("cuarto menguante: la izquierda iluminada y la derecha casi transparente (< 0,06)", aI > 0.8 && aD < 0.06);
            for (int k = 0; k < fases.Length; k++)
            {
                byte[] d = bytes[k]; double R = lado * 0.5 - 1.0, c = lado * 0.5; int fuera = 0, pasa = 0;
                for (int y = 0; y < lado; y++)
                    for (int x = 0; x < lado; x++)
                    {
                        double ux = (x + 0.5 - c) / R, uy = (y + 0.5 - c) / R; int i = (y * lado + x) * 4;
                        if (ux * ux + uy * uy >= 1.0 && d[i + 3] != 0) fuera++;
                        if (d[i] > d[i + 3] || d[i + 1] > d[i + 3] || d[i + 2] > d[i + 3]) pasa++;
                    }
                Si("p=" + fases[k].ToString("0.00") + ": fuera del disco el alfa es 0 (" + fuera + " puntos distintos) y ningun canal pasa del alfa (" + pasa + ")", fuera == 0 && pasa == 0);
            }
            using (SKBitmap b2 = RocolaOsCieloLunaReal.Hornea(lado, fases[1]))
                Si("hornear dos veces la misma fase da los mismos bytes", b2.GetPixelSpan().SequenceEqual(bytes[1]));
            // EN UN HILO DE FONDO (la 59): pedirla no espera, y la que llega es la misma bit a bit
            foreach (int l in new[] { 128, 192 })
            {
                System.Diagnostics.Stopwatch r = System.Diagnostics.Stopwatch.StartNew();
                byte[] fija; using (SKBitmap b = RocolaOsCieloLunaReal.Hornea(l, .4042, null, true)) fija = b.GetPixelSpan().ToArray();
                double enPantalla = r.Elapsed.TotalMilliseconds, peor = 0; bool lista = false; int veces = 0;
                while (!lista && veces < 4000)
                {
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    lista = RocolaOsLunaFondo.Lista(l, .4042, true, null); veces++;
                    if (veces > 1) peor = Math.Max(peor, System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
                    System.Threading.Thread.Sleep(1);
                }
                using (SKBitmap b = RocolaOsLunaFondo.Toma(l, .4042, true, null))
                    Si(l + " de lado, en un hilo de fondo: sale igual bit a bit; en el hilo de la pantalla costaba " + enPantalla.ToString("0.0") + " ms y ahora preguntar cuesta como mucho " + peor.ToString("0.000") + " ms",
                        lista && veces > 1 && b != null && b.GetPixelSpan().SequenceEqual(fija));
                Si("se la lleva una vez (la siguiente se vuelve a pedir)", RocolaOsLunaFondo.Toma(l, .4042, true, null) == null);
            }
            // el enchufe (g653): apagada la clave, la luna de XP tal cual
            bool real; using (SKBitmap x1 = RocolaOsCieloLunaReal.Horno(false, lado, 0.3, null, out real)) using (SKBitmap x2 = Form1.HorneaLuna(lado, 0.3))
                Si("luna_real apagada: el enchufe da los mismos bytes que Form1.HorneaLuna", !real && x1.GetPixelSpan().SequenceEqual(x2.GetPixelSpan()));
            Si("sin ROCOLA_OS la clave no se usa (Usa es false)", !RocolaOsCieloLunaReal.Usa);
            Console.WriteLine(bien + " BIEN, " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
