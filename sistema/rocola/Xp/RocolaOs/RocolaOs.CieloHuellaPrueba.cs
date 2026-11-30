// ROCOLA OS (30-11-2026, rendimiento): LA HUELLA DEL CIELO, para comprobar que las mejoras de rendimiento del clima no cambian ni un bit.
// `rocola-xp --prueba-cielo-huella` arma con entradas fijas las mallas de las nubes (con su borde y su luz), lo que cada nube tapa a una rejilla de
// puntos (la cuenta de las estrellas), el halo y el disco del sol y de la luna (con y sin recorte) y la lluvia y la nieve cuadro a cuadro, y da el
// SHA-256 de los vertices de cada grupo. El mismo archivo corre con el programa de antes y con el de ahora: tienen que dar las mismas huellas.
// No usa la tarjeta ni el reloj: solo las cuentas.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Rocola
{
    internal static class RocolaOsCieloHuellaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-cielo-huella", Prueba); }

        private static IncrementalHash h;
        private static void Mete(Tarjeta.Vtx[] v, int n)
        {
            if (n < 0) n = 0; if (n > v.Length) n = v.Length;
            h.AppendData(MemoryMarshal.AsBytes(new ReadOnlySpan<Tarjeta.Vtx>(v, 0, n)));
            h.AppendData(BitConverter.GetBytes(n));
        }
        private static void Mete(float f) { h.AppendData(BitConverter.GetBytes(f)); }
        private static void Mete(int i) { h.AppendData(BitConverter.GetBytes(i)); }
        private static void Dice(string que, long cuantos)
        {
            byte[] d = h.GetHashAndReset();
            Console.WriteLine("HUELLACIELO " + que + " datos=" + cuantos + " sha=" + Convert.ToHexString(d).ToLowerInvariant());
        }

        internal static int Prueba(string[] a)
        {
            h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long n = 0;

            // ---- las nubes: la malla, el borde frente a un astro y la luz de cada una ----
            float[] nubes = { 0.22f, 0.6f, 1f }, alfas = { 0.5f, 0.8f }, calmas = { 1f, 0.35f };
            double[] derivas = { 0, 3.7, 10, 123.4, 5000.25 };
            int[] anchos = { 1024, 1280, 1024, 1920, 1024 };
            float[] horiz = { 667f, 834f, 667f, 937f, 667f };
            double[,] astros = { { 40, 180 }, { 5, 95 }, { 72, 250 }, { -3, 280 } };
            int vuelta = 0;
            for (int w = 0; w < anchos.Length; w++)
                foreach (float nu in nubes) foreach (float al in alfas) foreach (double de in derivas) foreach (float ca in calmas)
                            {
                                vuelta++;
                                RocolaOsCieloClimaVista.Nubes = nu; RocolaOsCieloClimaVista.AlfaNube = al; RocolaOsCieloClimaVista.Deriva = de;
                                RocolaOsCieloClimaVista.DirX = (vuelta & 1) == 0 ? -1f : 1f; RocolaOsCieloClimaVista.Viento = (vuelta % 5) * 7;
                                RocolaOsCieloNubes.Coloca(anchos[w], horiz[w], ca);
                                RocolaOsCieloFoto f = new RocolaOsCieloFoto(); int q = vuelta % 4;
                                f.SolAlt = astros[q, 0]; f.SolAz = astros[q, 1]; f.LunaAlt = astros[(q + 1) % 4, 0]; f.LunaAz = astros[(q + 1) % 4, 1]; f.DN6 = true;
                                RocolaOsCieloEscena e = new RocolaOsCieloEscena(); e.Ancho = anchos[w]; e.Alto = anchos[w] * 3 / 4; e.Horizonte = horiz[w];
                                bool dia = (vuelta % 3) != 0;
                                RocolaOsCieloClimaVista.Sol = dia ? 1f : 0f; RocolaOsCieloClimaVista.Luna = dia ? 0f : 1f;
                                RocolaOsCieloClimaVista.LitR = 120 + vuelta % 90; RocolaOsCieloClimaVista.LitG = 126 + vuelta % 60; RocolaOsCieloClimaVista.LitB = 134 + vuelta % 30;
                                RocolaOsCieloClimaVista.ShadeR = 50 + vuelta % 20; RocolaOsCieloClimaVista.ShadeG = 55 + vuelta % 25; RocolaOsCieloClimaVista.ShadeB = 80 + vuelta % 35;
                                float lx = (vuelta % 7) == 0 ? -1f : anchos[w] * 0.3f + vuelta, ly = (vuelta % 7) == 0 ? -1f : horiz[w] * 0.4f, lr = (vuelta % 7) == 0 ? 0f : 28f;
                                int tris = RocolaOsCieloNubes.Arma(f, e, lx, ly, lr);
                                Mete(RocolaOsCieloNubes.Malla, tris * 3); n += tris * 3;
                                for (int k = 0; k < RocolaOsCieloNubes.Max; k += 3)
                                {
                                    int tl = RocolaOsCieloNubes.ArmaLuz(k, 0xBEBEFA, 0.3f, (k & 1) == 0 ? 1f : -1f);
                                    Mete(RocolaOsCieloNubes.MallaLuz, tl * 3); n += tl * 3;
                                }
                                int tb = RocolaOsCieloNubes.ArmaBorde(RocolaOsCieloNubes.Cx[1] + 12f, RocolaOsCieloNubes.Cy[1] - 4f, 30f, 0xE8EAFA, 1f);
                                Mete(RocolaOsCieloNubes.MallaBorde, tb * 3); n += tb * 3;
                                // lo que las nubes tapan a una rejilla de puntos (la cuenta de cada estrella)
                                if (vuelta % 4 == 0)
                                    for (int yy = 0; yy < 40; yy++) for (int xx = 0; xx < 60; xx++)
                                        {
                                            float x = -120f + xx * (anchos[w] + 240f) / 59f + yy * 0.37f, y = -60f + yy * (horiz[w] + 160f) / 39f + xx * 0.11f;
                                            Mete(RocolaOsCieloNubes.Cobertura(x, y)); n++;
                                        }
                                // (los bordes de cada elipse, justo donde el rechazo corta)
                                for (int k = 0; k < RocolaOsCieloNubes.Max; k++)
                                    for (int s = -3; s <= 3; s++)
                                    {
                                        float bx = RocolaOsCieloNubes.Cx[k] + RocolaOsCieloNubes.Rx[k] * 1.05f * (1f + s * 1e-6f), by = RocolaOsCieloNubes.Cy[k] + RocolaOsCieloNubes.Ry[k] * 2.2f * (1f + s * 1e-6f);
                                        Mete(RocolaOsCieloNubes.Cobertura(bx, RocolaOsCieloNubes.Cy[k])); Mete(RocolaOsCieloNubes.Cobertura(RocolaOsCieloNubes.Cx[k], by));
                                        Mete(RocolaOsCieloNubes.Cobertura(-bx, RocolaOsCieloNubes.Cy[k])); Mete(RocolaOsCieloNubes.Cobertura(bx, by)); n += 4;
                                    }
                            }
            Dice("nubes (malla, luz, borde y cobertura; " + vuelta + " vueltas)", n);

            // ---- el sol y la luna: el halo y el disco, enteros y recortados ----
            n = 0;
            float[] gam = { 2f, 2f, 1.4f, 3f, 2f };
            for (int i = 0; i < 400; i++)
            {
                float cx = 80f + i * 2.317f, cy = 120f + (i * 37 % 640) + i * 0.013f, r = 40f + (i % 9) * 17.5f, a0 = 0.2f + (i % 5) * 0.15f, g = gam[(i / 3) % gam.Length];
                float yTop = (i % 4) == 0 ? -2e9f : cy - r * ((i % 7) / 6f), yBot = (i % 3) == 0 ? 2e9f : cy + r * ((i % 5) / 5f);
                if (i % 53 == 0) { yTop = float.NaN; }
                if (i % 59 == 0) { yBot = float.NaN; }
                uint rgb = (uint)(0xFFC070 ^ (i * 2654435761u & 0x3F3F3F));
                int t0 = RocolaOsCieloAstros.ArmaHalo(cx, cy, r, rgb, a0, g, yTop, yBot);
                Mete(t0); Mete(RocolaOsCieloAstros.Malla, t0 * 3 <= RocolaOsCieloAstros.Malla.Length ? t0 * 3 : t0); n += t0;
                int t1 = RocolaOsCieloAstros.ArmaDisco(cx, cy, 8f + (i % 6) * 4.5f, rgb, 0.4f + (i % 4) * 0.2f, yTop, yBot);
                Mete(t1); Mete(RocolaOsCieloAstros.Malla, t1 * 3 <= RocolaOsCieloAstros.Malla.Length ? t1 * 3 : t1); n += t1;
            }
            Dice("sol y luna (halo y disco)", n);

            // ---- la lluvia y la nieve, cuadro a cuadro ----
            n = 0;
            for (int i = 0; i < 600; i++)
            {
                float llueve = i < 200 ? 0.2f + (i % 40) / 50f : (i < 400 ? 0f : 0.6f), nieva = i < 200 ? 0f : (i < 400 ? 0.3f + (i % 30) / 43f : 0.5f);
                int t = RocolaOsCieloLluvia.Arma(1024, 667f, 768f, llueve, nieva, (i / 100) % 2 == 0 ? -1f : 1f, (i / 50) % 4 * 9f, i % 90 < 60 ? 1f : 0.35f, (i % 20) / 19f, 1.0 / 60 + (i % 3) * 0.004);
                Mete(RocolaOsCieloLluvia.Malla, t * 3); n += t * 3;
            }
            Dice("lluvia y nieve (600 cuadros)", n);
            return 0;
        }
    }
}
