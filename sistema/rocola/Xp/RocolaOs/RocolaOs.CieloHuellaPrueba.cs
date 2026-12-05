// ROCOLA OS (30-11-2026, rendimiento): LA HUELLA DEL CIELO, para comprobar que las mejoras de rendimiento del clima no cambian ni un bit.
// `rocola-xp --prueba-cielo-huella` arma con entradas fijas las mallas de las nubes (con su borde y su luz), lo que cada nube tapa a una rejilla de
// puntos (la cuenta de las estrellas), el halo y el disco del sol y de la luna (con y sin recorte) y la lluvia y la nieve cuadro a cuadro, y da el
// SHA-256 de los vertices de cada grupo. El mismo archivo corre con el programa de antes y con el de ahora: tienen que dar las mismas huellas.
// No usa la tarjeta ni el reloj: solo las cuentas.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Security.Cryptography;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsCieloHuellaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-cielo-huella", Prueba); RocolaOsOrdenes.Si("--prueba-nebulosas", RocolaOsNebulosasPrueba.Corre); }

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

    // `rocola-xp --prueba-nebulosas [CARPETA]`: las nebulosas nuevas del cielo de noche (RocolaOs.CieloNebulosas.cs), sin tarjeta ni reloj. (a) el ruido portado da los numeros de la
    // pagina (valores calculados con node a partir de su <script>); (b) hornear dos veces da los mismos bytes; (c) la franja es mas clara a lo largo de su recta que lejos de ella
    // y las tres nubes estan donde dice NUBES.C; (d) la intensidad y el color: sin musica, en un valle, en un golpe, en los tres grados y con la calma; (e) de dia no se ve nada;
    // (f) lo que suman no pasa del tope de la regla 3. Con una carpeta, guarda las capas en PNG sobre un fondo azul noche.
    internal static class RocolaOsNebulosasPrueba
    {
        private static int bien, mal;
        private static void Es(bool ok, string que, string dato = "") { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }
        private static string N(double v) { return v.ToString("0.#####", CultureInfo.InvariantCulture); }
        private static bool Casi(double a, double b, double rel) { return Math.Abs(a - b) <= rel * Math.Max(1.0, Math.Abs(b)); }

        internal static int Corre(string[] a)
        {
            bien = mal = 0;
            // ---- (a) el ruido portado, contra los numeros de la pagina (node, 17 cifras) ----
            double[][] fbm = {
                new double[] { 0.5, 0.5, 11, 4, 0.64447363402435376 }, new double[] { 3.7, 9.2, 23, 5, 0.39580883429844949 }, new double[] { 12.25, 3.5, 41, 4, 0.37473308902155217 },
                new double[] { 100.1, 44.3, 17, 4, 0.26012014685196849 }, new double[] { 5.3, 5.3, 3, 4, 0.39372858088210233 }, new double[] { 0.0, 0.0, 9, 5, 0.41307252775163450 },
                new double[] { 7.9, 1.1, 5, 4, 0.53182920239820408 }, new double[] { 33.3, 21.7, 77, 1, 0.17676231104165174 } };
            bool todo = true; double peor = 0;
            foreach (double[] f in fbm) { double v = RocolaOsNebulosasRuido.Fbm(f[0], f[1], (int)f[2], (int)f[3]); double d = Math.Abs(v - f[4]); peor = Math.Max(peor, d); if (d > 1e-12) todo = false; }
            Es(todo, "(a) fbm en 8 puntos igual que la pagina", "diferencia mayor " + peor.ToString("0.0e+0", CultureInfo.InvariantCulture));
            double h1 = RocolaOsNebulosasRuido.Hash(3, 5, 91), h2 = RocolaOsNebulosasRuido.Hash(100, 200, 91), h3 = RocolaOsNebulosasRuido.Hash(1023, 469, 77);
            Es(Math.Abs(h1 - 0.94269093264422632) < 1e-14 && Math.Abs(h2 - 0.46572831470187015) < 1e-14 && Math.Abs(h3 - 0.098591862269349365) < 1e-14, "(a) hash (multiplicacion de 32 bits con desborde) igual que Math.imul", N(h1) + " " + N(h2) + " " + N(h3));
            double[,] fra = { { 100, 600, 88.1750168099, 101.523842038, 148.689958517 }, { 512, 350, 77.5611849872, 72.7535208123, 73.0561508475 }, { 900, 150, 155.437513348, 184.422754167, 281.140415973 },
                { 300, 500, 90.3709381040, 90.9572276741, 106.709415526 }, { 700, 400, 11.8452497225, 13.9743005819, 21.1461745817 }, { 1000, 60, 27.4720061244, 33.2500295569, 51.9743869710 } };
            todo = true; double[] o = new double[3];
            for (int i = 0; i < 6; i++)
            {
                o[0] = o[1] = o[2] = 0; RocolaOsNebulosasCampo.Franja(fra[i, 0], fra[i, 1], o);
                for (int c = 0; c < 3; c++) if (!Casi(o[c], fra[i, 2 + c], 1e-9)) todo = false;
            }
            Es(todo, "(a) la franja en 6 puntos igual que la pagina");
            double[,] nub = { { 196, 158, 0, 0, 0 }, { 548, 92, 0, 0, 0 }, { 935, 66, 1.65077921424, 2.31608570472, 4.24007801181 }, { 585, 300, 235.790696516, 88.7682622178, 118.357682957 },
                { 905, 128, 41.9956489014, 122.987257497, 122.987257497 }, { 355, 398, 133.753327131, 50.3541937435, 67.1389249913 } };
            todo = true;
            for (int i = 0; i < 6; i++)
            {
                o[0] = o[1] = o[2] = 0; RocolaOsNebulosasCampo.Nubes(nub[i, 0], nub[i, 1], o);
                for (int c = 0; c < 3; c++) if (!Casi(o[c], nub[i, 2 + c], 1e-9)) todo = false;
            }
            Es(todo, "(a) las nubes de NUBES.C en 6 puntos igual que la pagina");

            // ---- (b) hornear dos veces da los mismos bytes ----
            RocolaOsNebulosasMapas m1 = RocolaOsNebulosasMapas.Hornea(1024, 768), m2 = RocolaOsNebulosasMapas.Hornea(1024, 768);
            Es(m1.Huella == m2.Huella && m1.Huella.Length == 64, "(b) hornear dos veces da los mismos bytes", "sha256 " + m1.Huella);
            Console.WriteLine("     mapas de " + m1.Tw + "x" + m1.Th + " (margen " + m1.Margen + "), 4 texturas, horneados en " + m1.Ms.ToString("0", CultureInfo.InvariantCulture) + " y " + m2.Ms.ToString("0", CultureInfo.InvariantCulture)
                + " ms; " + m1.CLnf.Length + " puntos de la rejilla del pico, rango " + m1.Rango);
            RocolaOsNebulosasMapas m3 = RocolaOsNebulosasMapas.Hornea(1280, 720);
            Es(m3.Tw == (1280 + 1) / 2 + 2 * m3.Margen && m3.Th > 0, "(b) otra medida de pantalla (1280x720) se hornea a su tamano", m3.Tw + "x" + m3.Th);
            m3.Dispose();

            // ---- (c) la franja sigue su recta y las nubes estan donde dice NUBES.C ----
            double x0 = -82, y0 = 660, dx = 1106 + 82, dy = 46 - 660, ll = Math.Sqrt(dx * dx + dy * dy), nx = -dy / ll, ny = dx / ll;   // la normal de la recta
            double sobre = 0, lejos = 0; int cuenta = 0;
            for (double t = 0.15; t <= 0.85; t += 0.02)
            {
                double X = x0 + t * dx, Y = y0 + t * dy;
                o[0] = o[1] = o[2] = 0; RocolaOsNebulosasCampo.Franja(X, Y, o); sobre += o[0] + o[1] + o[2];
                o[0] = o[1] = o[2] = 0; RocolaOsNebulosasCampo.Franja(X + 260 * nx, Y + 260 * ny, o); lejos += o[0] + o[1] + o[2];
                o[0] = o[1] = o[2] = 0; RocolaOsNebulosasCampo.Franja(X - 260 * nx, Y - 260 * ny, o); lejos += o[0] + o[1] + o[2];
                cuenta++;
            }
            Es(sobre / cuenta > 4 * (lejos / (2 * cuenta)) && sobre > 0, "(c) la franja es mas clara a lo largo de su recta que a 260 px de ella", N(sobre / cuenta) + " contra " + N(lejos / (2 * cuenta)));
            todo = true; string donde = "";
            foreach (RocolaOsNebulosasCampo.Nube nb in RocolaOsNebulosasCampo.NubesC)
            {
                double mejor = 0, mx = 0, my = 0, fuera;
                for (double X = nb.X - nb.Rx; X <= nb.X + nb.Rx; X += 6) for (double Y = nb.Y - nb.Ry; Y <= nb.Y + nb.Ry; Y += 6) { o[0] = o[1] = o[2] = 0; RocolaOsNebulosasCampo.UnaNube(X, Y, nb, o); double s = o[0] + o[1] + o[2]; if (s > mejor) { mejor = s; mx = X; my = Y; } }
                o[0] = o[1] = o[2] = 0; RocolaOsNebulosasCampo.UnaNube(nb.X + 2.9 * nb.Rx, nb.Y - 2.9 * nb.Ry, nb, o); fuera = o[0] + o[1] + o[2];
                if (!(mejor > 40 && fuera < mejor / 8)) todo = false;
                donde += " (" + nb.X + "," + nb.Y + "): " + N(mejor) + " en " + N(mx) + "," + N(my) + " y fuera " + N(fuera) + ";";
            }
            Es(todo, "(c) las tres nubes estan donde dice NUBES.C (mas claras dentro de su elipse que fuera)", donde);
            {   // lo horneado: el mapa tambien tiene luz en la recta de la franja y nada bajo el desvanecido
                int mt = m1.Margen;
                int px = (int)(0.5 * 1024 / 2) + mt, py = (int)((660 + (46 - 660) * 0.5) / 2) + mt;   // el medio de la recta
                SKColor c0 = m1.Nat[0].GetPixel(px, py), c1 = m1.Nat[0].GetPixel(px, m1.Th - 1);
                Es(c0.Red + c0.Green + c0.Blue > 60 && c1.Red + c1.Green + c1.Blue == 0, "(c) lo horneado: luz en la recta de la franja y nada abajo (bajo el desvanecido)", c0.Red + "," + c0.Green + "," + c0.Blue + " arriba; " + c1.Red + "," + c1.Green + "," + c1.Blue + " abajo");
            }

            // ---- (d) la intensidad y el color ----
            float i0, k0, i1, k1;
            RocolaOsNebulosasCuenta.Capa(1f, 0, 0f, 0.7f, 1f, 2, 1f, out i0, out k0); RocolaOsNebulosasCuenta.Capa(1f, 1, 0f, 0.7f, 1f, 2, 1f, out i1, out k1);
            Es(Math.Abs(i0 - 0.8f) < 1e-6 && Math.Abs(i1 - 0.8f) < 1e-6 && k0 == 0f && k1 == 0f, "(d) sin musica: i = 0,8 * fuerza y colores naturales (k = 0) aunque lleguen fz y golpe", N(i0) + " " + N(i1) + " k " + N(k0));
            RocolaOsNebulosasCuenta.Capa(1f, 0, 1f, 0.3f, 0f, 2, 1f, out i0, out k0); RocolaOsNebulosasCuenta.Capa(1f, 1, 1f, 0.3f, 0f, 2, 1f, out i1, out k1);
            Es(Math.Abs(i0 - 0.884f) < 1e-5 && Math.Abs(i1 - 0.884f) < 1e-5 && Math.Abs(k0 - 0.92f) < 1e-6, "(d) musica en un valle (fz .3, sin golpe), fuerte: 1 - .29 + .58*.3 = 0,884 y k .92", N(i0) + " " + N(i1) + " k " + N(k0));
            RocolaOsNebulosasCuenta.Capa(1f, 0, 1f, 0.9f, 1f, 2, 1f, out i0, out k0); RocolaOsNebulosasCuenta.Capa(1f, 1, 1f, 0.9f, 1f, 2, 1f, out i1, out k1);
            Es(Math.Abs(i0 - 1.493f) < 1e-4 && Math.Abs(i1 - 1.812f) < 1e-4, "(d) musica en un golpe (fz .9, golpe 1), fuerte: franja 1,493 (pulsa .45) y nubes 1,812 (pulsa 1)", N(i0) + " " + N(i1));
            RocolaOsNebulosasCuenta.Capa(1f, 1, 1f, 0.9f, 1f, 0, 1f, out i1, out k1); RocolaOsNebulosasCuenta.Capa(1f, 1, 1f, 0.9f, 1f, 1, 1f, out i0, out k0);
            Es(Math.Abs(i1 - 1.264f) < 1e-4 && Math.Abs(k1 - 0.5f) < 1e-6 && Math.Abs(i0 - 1.488f) < 1e-4 && Math.Abs(k0 - 0.72f) < 1e-6, "(d) los tres grados en un golpe (nubes): suave 1,264 k .5, media 1,488 k .72", N(i1) + " " + N(i0));
            RocolaOsNebulosasCuenta.Capa(1f, 1, 1f, 0.9f, 1f, 2, 0.35f, out i1, out k1);
            Es(Math.Abs(i1 - 1.2842f) < 1e-3, "(d) mientras alguien elige (calma .35) lo que se mueve (e y p) baja: 1,2842", N(i1));
            RocolaOsNebulosasCuenta.Capa(1.6f, 1, 0.5f, 0.9f, 1f, 2, 1f, out i1, out k1);
            Es(Math.Abs(i1 - 1.6f * (0.5f * 0.8f + 0.5f * 1.812f)) < 1e-4 && Math.Abs(k1 - 0.46f) < 1e-6, "(d) el paso entre sin y con musica (w .5) mezcla las dos y la fuerza 160 % lo multiplica", N(i1));
            RocolaOsNebulosasMusica mu = new RocolaOsNebulosasMusica(); float[] fuerte = { 0.7f, 0.6f, 0.5f, 0.5f, 0.4f, 0.4f, 0.3f, 0.3f }, calla = new float[8];
            for (int i = 0; i < 400; i++) mu.Paso(fuerte, true, 0f, 0.02);
            Es(mu.W > 0.99f && mu.Fz > 0.95f, "(d) la musica: con las bandas fijas, fz sube a ~1 y w a 1 (maximo adaptable)", N(mu.Fz) + " " + N(mu.W));
            float[] golpe = { 1f, 0.2f, 0.2f, 0.2f, 0.2f, 0.2f, 0.2f, 0.2f };
            mu.Paso(golpe, true, 0f, 0.02); float g0 = mu.Golpe;
            for (int i = 0; i < 4; i++) mu.Paso(calla, true, 0f, 0.0375);   // 150 ms de silencio de bandas
            Es(g0 > 0.99f && mu.Golpe < g0 * 0.45f && mu.Golpe > g0 * 0.25f, "(d) el golpe sube de golpe y cae en ~150 ms (a ~37 %)", N(g0) + " -> " + N(mu.Golpe));
            for (int i = 0; i < 200; i++) mu.Paso(null, false, 1f, 0.02);
            Es(mu.W < 0.05f && mu.Fz < 0.05f && mu.Golpe < 0.05f, "(d) sin musica todo vuelve a 0 (w, fz y golpe)", N(mu.W) + " " + N(mu.Fz) + " " + N(mu.Golpe));

            // ---- (e) de dia no se ven ----
            float nDia = RocolaOsNebulosasCuenta.Noche(0f), nAnoch = RocolaOsNebulosasCuenta.Noche(0.12f), nMed = RocolaOsNebulosasCuenta.Noche(0.55f), nNoche = RocolaOsNebulosasCuenta.Noche(1f);
            Es(nDia == 0f && nNoche == 1f && nAnoch < nMed && nMed < nNoche && nAnoch > 0f && RocolaOsNebulosasCuenta.Noche(float.NaN) == 0f, "(e) la luz de estrellas a lo visible: de dia 0, al ponerse el sol poco, a mitad del crepusculo la mitad, con la noche cerrada 1", N(nDia) + " " + N(nAnoch) + " " + N(nMed) + " " + N(nNoche));
            Es(nDia * 1f * RocolaOsNebulosasCuenta.Alfa(3f) == 0f, "(e) de dia el alfa final (noche * entrada * alfa) es 0 aunque la intensidad sea enorme");

            // ---- (f) el brillo que suman no pasa del tope ----
            double peorS = 0; float peorK = 0; bool dentro = true; double sPorDefecto = 0; int combos = 0; float[] cielos = { 0f, 0.1f, 0.19f, 0.3f };
            float[] aa = new float[2], kk2 = new float[2], cc = new float[2];
            foreach (float cielo in cielos) foreach (float cc0 in new float[] { 0.65f, 1f }) for (int g = 0; g < 3; g++) foreach (float fu in new float[] { 0.4f, 1f, 1.6f }) foreach (float fz in new float[] { 0f, 0.5f, 1f }) foreach (float go in new float[] { 0f, 1f }) foreach (float w in new float[] { 0f, 0.5f, 1f })
                                    {
                                        combos++;
                                        for (int l = 0; l < 2; l++) { float ii, kk; RocolaOsNebulosasCuenta.Capa(fu, l, w, fz, go, g, 1f, out ii, out kk); aa[l] = RocolaOsNebulosasCuenta.Alfa(ii); kk2[l] = kk; cc[l] = cc0; }
                                        float w0, w1, w2, w3; RocolaOsNebulosasCuenta.Pesos(aa, kk2, cc, out w0, out w1, out w2, out w3);
                                        float pico = m1.Pico(w0, w1, w2, w3);
                                        float[] aM = new float[2], kM = new float[2];
                                        for (int l = 0; l < 2; l++) { float ii, kk; RocolaOsNebulosasCuenta.Capa(1f, l, 1f, 1f, 1f, g, 1f, out ii, out kk); aM[l] = RocolaOsNebulosasCuenta.Alfa(ii); kM[l] = kk; }
                                        float m0, m1b, m2b, m3b; RocolaOsNebulosasCuenta.Pesos(aM, kM, cc, out m0, out m1b, out m2b, out m3b);
                                        float picoMax = m1.Pico(m0, m1b, m2b, m3b);
                                        if (g == 2 && fu == 1f && fz == 1f && go == 1f && w == 1f && cc0 == 0.65f && cielo == 0f) sPorDefecto = pico;
                                        float tl = RocolaOsNebulosasCuenta.TopeLuma(cielo), tras = pico * RocolaOsNebulosasCuenta.Factor(picoMax, pico, tl);
                                        if (tras > tl + 1e-5f) dentro = false;
                                        if (pico > peorS) { peorS = pico; peorK = fu; }
                                    }
            Es(dentro, "(f) lo que suman las dos capas (pico: la luma que deja por encima el 1 % de los puntos) nunca pasa de lo que deja la regla 3 (0,449 - 0,01 - la luma del cielo, entre 0,12 y 0,40) en " + combos + " combinaciones de cielo, color, grado, fuerza, fz, golpe y musica",
                "sin tope llegaria a " + N(peorS) + " con fuerza " + N(peorK) + "; fuerte a 100 % en un golpe: " + N(sPorDefecto));
            Es(RocolaOsNebulosasCuenta.Tope(0.1f, 0.4f) == 1f && Math.Abs(RocolaOsNebulosasCuenta.Tope(0.8f, 0.4f) - 0.5f) < 1e-6f && Math.Abs(RocolaOsNebulosasCuenta.TopeLuma(0.19f) - 0.249f) < 1e-4f && RocolaOsNebulosasCuenta.TopeLuma(0f) == 0.4f && RocolaOsNebulosasCuenta.TopeLuma(0.5f) == 0.12f,
                "(f) el tope no toca lo que ya es bajo, baja a la mitad lo que doblaba el tope y con un cielo de luma 0,19 deja sumar 0,249", N(RocolaOsNebulosasCuenta.TopeLuma(0.19f)));
            Es(Math.Abs(RocolaOsNebulosasCuenta.CieloLuma(0.04f, 0.11f, 0.18f) - 0.1695f) < 1e-4f && RocolaOsNebulosasCuenta.CieloLuma(0.3f, 0.11f, 0.18f) == 0.3f, "(f) la luma del cielo de la zona: la parada de arriba, la del medio o casi la del fondo (las de XP: 0,1695)", N(RocolaOsNebulosasCuenta.CieloLuma(0.04f, 0.11f, 0.18f)));

            // ---- (f) con el factor fijo el golpe llega al tope y el valle queda muy por debajo (el pulso se ve) ----
            {
                float[] a1 = new float[2], k1b = new float[2], a2 = new float[2], k2b = new float[2], a3 = new float[2], k3b = new float[2], c65 = { 0.65f, 0.65f };
                for (int l = 0; l < 2; l++)
                {
                    float ii, kk;
                    RocolaOsNebulosasCuenta.Capa(1f, l, 1f, 1f, 1f, 2, 1f, out ii, out kk); a1[l] = RocolaOsNebulosasCuenta.Alfa(ii); k1b[l] = kk;   // el mayor golpe
                    RocolaOsNebulosasCuenta.Capa(1f, l, 1f, 0.3f, 0f, 2, 1f, out ii, out kk); a2[l] = RocolaOsNebulosasCuenta.Alfa(ii); k2b[l] = kk;   // un valle
                    RocolaOsNebulosasCuenta.Capa(1f, l, 0f, 0.3f, 0f, 2, 1f, out ii, out kk); a3[l] = RocolaOsNebulosasCuenta.Alfa(ii); k3b[l] = kk;   // sin musica
                }
                float w0, w1, w2, w3, pG, pV, pR;
                RocolaOsNebulosasCuenta.Pesos(a1, k1b, c65, out w0, out w1, out w2, out w3); pG = m1.Pico(w0, w1, w2, w3);
                RocolaOsNebulosasCuenta.Pesos(a2, k2b, c65, out w0, out w1, out w2, out w3); pV = m1.Pico(w0, w1, w2, w3);
                RocolaOsNebulosasCuenta.Pesos(a3, k3b, c65, out w0, out w1, out w2, out w3); pR = m1.Pico(w0, w1, w2, w3);
                float tl = RocolaOsNebulosasCuenta.TopeLuma(0.1695f);
                float fG = RocolaOsNebulosasCuenta.Factor(pG, pG, tl), fV = RocolaOsNebulosasCuenta.Factor(pG, pV, tl), fR = RocolaOsNebulosasCuenta.Factor(pG, pR, tl);
                Es(Math.Abs(pG * fG - tl) < 1e-4f && pG * fG / (pV * fV) > 1.5f && fR == fG && fG == fV, "(f) con el cielo de XP: el mayor golpe llega justo al tope (" + N(tl) + "), el valle queda a menos de dos tercios de el y el reposo se escala igual que con musica",
                    "golpe " + N(pG * fG) + ", valle " + N(pV * fV) + ", reposo " + N(pR * fR) + ", factor " + N(fG));
            }

            // ---- (f) el pico con los candidatos contra el pico REAL (luma de cada punto del mapa con los dos mapas: el valor del que queda por encima el 1 %) ----
            {
                bool cerca = true; float peorDif = 0f;
                foreach (float cc0 in new float[] { 0.65f, 1f })
                    foreach (float fu in new float[] { 0.5f, 1f, 1.6f })
                        foreach (float w in new float[] { 0f, 1f })
                        {
                            float i2, k2;
                            for (int l = 0; l < 2; l++) { RocolaOsNebulosasCuenta.Capa(fu, l, w, 0.9f, 1f, 2, 1f, out i2, out k2); aa[l] = RocolaOsNebulosasCuenta.Alfa(i2); kk2[l] = k2; cc[l] = cc0; }
                            float w0, w1, w2, w3; RocolaOsNebulosasCuenta.Pesos(aa, kk2, cc, out w0, out w1, out w2, out w3);
                            float est = m1.Pico(w0, w1, w2, w3), real = PicoReal(m1, w0, w1, w2, w3);
                            peorDif = Math.Max(peorDif, Math.Abs(est - real));
                            if (Math.Abs(est - real) > 0.02f) cerca = false;
                        }
                Es(cerca, "(f) el pico por los " + m1.CLnf.Length + " puntos de la rejilla da lo mismo (a 0,02 de luma) que el de todos los puntos del mapa en 12 combinaciones", "diferencia mayor " + N(peorDif));
            }

            // ---- (g) F6 (2-12-2026): la memoria de los dos picos del cuadro da LO MISMO que recalcularlos, cuadro a cuadro ----
            {
                RocolaOsNebulosasPicos con = new RocolaOsNebulosasPicos(), sin = new RocolaOsNebulosasPicos { Memoria = false };
                RocolaOsNebulosasMusica mu2 = new RocolaOsNebulosasMusica(); Random rr = new Random(5);
                float[] bandas = new float[8], al2 = new float[2], k2 = new float[2], cl2 = new float[2], alM2 = new float[2], kM3 = new float[2];
                int distintos = 0, cuadros = 2400, reac2 = 2; float peorFactorDif = 0f; long tCon = 0, tSin = 0;
                for (int fr = 0; fr < cuadros; fr++)
                {
                    // 0-299 callado; 300-799 con musica que se mueve; 800-1099 con la musica QUIETA (mismas bandas); 1100-1399 callado; la cancion cambia de color en 1500 (otra luma) y llega la
                    // luna de sangre en 1800; en 2000 cambia el grado de reaccion; de 2100 a 2399 callado otra vez
                    bool hay = (fr >= 300 && fr < 1100) || (fr >= 1400 && fr < 2100);
                    bool quieta = fr >= 800 && fr < 1100;
                    for (int b = 0; b < 8; b++) bandas[b] = !hay ? 0f : quieta ? 0.5f - 0.04f * b : (float)(0.2 + 0.7 * rr.NextDouble());
                    mu2.Paso(hay ? bandas : null, hay, hay ? 0f : 1f, 1.0 / 60);
                    uint c0 = fr < 1500 ? 0x4060FFu : 0xE0A030u, c1 = fr < 1500 ? 0x30C080u : 0x9030D0u;
                    float rojo = fr >= 1800 ? 0.45f * 0.7f : 0f;
                    cl2[0] = RocolaOsNebulosasCuenta.LumaDe(RocolaOsCieloNebulosas.AlRojo(RocolaOsCieloNebulosas.Tinte(c0), rojo)); cl2[1] = RocolaOsNebulosasCuenta.LumaDe(RocolaOsCieloNebulosas.AlRojo(RocolaOsCieloNebulosas.Tinte(c1), rojo));
                    int reac = fr < 2000 ? 2 : 1; reac2 = reac;
                    for (int l = 0; l < 2; l++) { float i, k; RocolaOsNebulosasCuenta.Capa(1f, l, mu2.W, mu2.Fz, mu2.Golpe, reac, 1f, out i, out k); al2[l] = RocolaOsNebulosasCuenta.Alfa(i); k2[l] = k; }
                    float w0, w1, w2, w3; RocolaOsNebulosasCuenta.Pesos(al2, k2, cl2, out w0, out w1, out w2, out w3);
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    float s1 = con.Suma(m1, w0, w1, w2, w3); long t1 = System.Diagnostics.Stopwatch.GetTimestamp(); float s2 = sin.Suma(m1, w0, w1, w2, w3); long t2 = System.Diagnostics.Stopwatch.GetTimestamp(); float s3 = m1.Pico(w0, w1, w2, w3);
                    tCon += t1 - t0; tSin += t2 - t1;
                    for (int l = 0; l < 2; l++) { float iM, kM; RocolaOsNebulosasCuenta.Capa(1f, l, 1f, 0.75f, 0.6f, reac, 1f, out iM, out kM); alM2[l] = RocolaOsNebulosasCuenta.Alfa(iM); kM3[l] = kM; }
                    RocolaOsNebulosasCuenta.Pesos(alM2, kM3, cl2, out w0, out w1, out w2, out w3);
                    long u0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    float p1 = con.Mayor(m1, reac, cl2[0], cl2[1], w0, w1, w2, w3); long u1 = System.Diagnostics.Stopwatch.GetTimestamp(); float p2 = sin.Mayor(m1, reac, cl2[0], cl2[1], w0, w1, w2, w3); long u2 = System.Diagnostics.Stopwatch.GetTimestamp(); float p3 = m1.Pico(w0, w1, w2, w3);
                    tCon += u1 - u0; tSin += u2 - u1;
                    float f1 = RocolaOsNebulosasCuenta.Factor(p1, s1, 0.3f), f3 = RocolaOsNebulosasCuenta.Factor(p3, s3, 0.3f);
                    if (BitConverter.SingleToInt32Bits(s1) != BitConverter.SingleToInt32Bits(s3) || BitConverter.SingleToInt32Bits(s2) != BitConverter.SingleToInt32Bits(s3)
                        || BitConverter.SingleToInt32Bits(p1) != BitConverter.SingleToInt32Bits(p3) || BitConverter.SingleToInt32Bits(p2) != BitConverter.SingleToInt32Bits(p3)
                        || BitConverter.SingleToInt32Bits(f1) != BitConverter.SingleToInt32Bits(f3)) distintos++;
                    peorFactorDif = Math.Max(peorFactorDif, Math.Abs(f1 - f3));
                }
                Es(distintos == 0 && peorFactorDif == 0f, "(g) F6 el pico, el mayor golpe y el factor son identicos bit a bit con y sin la memoria en " + cuadros + " cuadros de una secuencia con musica inventada (callado, musica que se mueve, musica quieta, cambio de cancion, luna de sangre y cambio de reaccion)", distintos + " cuadros distintos");
                Console.WriteLine("     las dos cuentas del pico por cuadro: sin la memoria " + (tSin * 1e6 / System.Diagnostics.Stopwatch.Frequency / cuadros).ToString("0.0", CultureInfo.InvariantCulture) + " us; con ella " + (tCon * 1e6 / System.Diagnostics.Stopwatch.Frequency / cuadros).ToString("0.0", CultureInfo.InvariantCulture) + " us (en esta maquina cargada y sin la rejilla caliente)");
                Es(sin.Cuentas == 2L * cuadros && sin.Reusos == 0, "(g) F6 sin la memoria son 2 cuentas del pico por cuadro (como antes)", sin.Cuentas + " cuentas en " + cuadros + " cuadros");
                Es(con.Cuentas < sin.Cuentas * 0.45 && con.Reusos > 0, "(g) F6 con la memoria son bastantes menos (el mayor golpe solo se rehace al cambiar la cancion, la luna o el grado; la suma solo si cambian los pesos)", con.Cuentas + " cuentas contra " + sin.Cuentas + "; " + con.Reusos + " reusadas");
                // y los mapas nuevos invalidan la memoria
                RocolaOsNebulosasMapas m4 = RocolaOsNebulosasMapas.Hornea(1024, 768);
                long antesC = con.Cuentas; con.Suma(m4, 0.1f, 0.1f, 0.1f, 0.1f); con.Mayor(m4, reac2, cl2[0], cl2[1], 0.1f, 0.1f, 0.1f, 0.1f);
                Es(con.Cuentas == antesC + 2, "(g) F6 con otros mapas (otra medida de pantalla) la memoria no vale: se vuelve a contar", (con.Cuentas - antesC) + " cuentas");
                m4.Dispose();
            }

            // ---- las capas en PNG ----
            if (a != null && a.Length > 0 && a[0].Length > 0) GuardaPng(a[0], m1);

            // ---- (g) el recuadro util de cada capa: fuera de el la mezcla aditiva suma CERO exacto, y el cuadrilatero recortado lee lo mismo que el entero ----
            foreach (int[] med in new int[][] { new[] { 1024, 768 }, new[] { 1280, 1024 } })
            {
                RocolaOsNebulosasMapas mp = RocolaOsNebulosasMapas.Hornea(med[0], med[1]);
                bool ceroFuera = true, contiene = true; long mal0 = 0; double mpxCapas = 0, mpxPantalla = (double)med[0] * med[1] / 1e6, mpxEnteras = 0;
                for (int l = 0; l < 2; l++)
                {
                    int ri0 = mp.Rec[l * 4], rj0 = mp.Rec[l * 4 + 1], ri1 = mp.Rec[l * 4 + 2], rj1 = mp.Rec[l * 4 + 3];
                    for (int v = 0; v < 2; v++)
                    {
                        SKBitmap bm = v == 0 ? mp.Nat[l] : mp.Gris[l];
                        for (int j = 0; j < mp.Th; j++) for (int i = 0; i < mp.Tw; i++)
                        {
                            SKColor c = bm.GetPixel(i, j); bool negro = c.Red == 0 && c.Green == 0 && c.Blue == 0;
                            bool estaDentro = i >= ri0 && i < ri1 && j >= rj0 && j < rj1;
                            if (!estaDentro && !negro) { ceroFuera = false; mal0++; }
                            // el bilineal lee los vecinos: lo no negro queda al menos a un punto del borde del recuadro (salvo donde el recuadro toca el borde del mapa)
                            if (!negro && !((i > ri0 || ri0 == 0) && (i < ri1 - 1 || ri1 == mp.Tw) && (j > rj0 || rj0 == 0) && (j < rj1 - 1 || rj1 == mp.Th))) contiene = false;
                        }
                    }
                    double area = (double)Math.Max(0, ri1 - ri0) * Math.Max(0, rj1 - rj0) * 4 / 1e6, entera = (double)mp.Tw * mp.Th * 4 / 1e6;   // un punto del mapa son 2x2 de pantalla
                    mpxCapas += area; mpxEnteras += entera;
                    Console.WriteLine("     " + med[0] + "x" + med[1] + " capa " + l + ": recuadro " + ri0 + "," + rj0 + " a " + ri1 + "," + rj1 + " de " + mp.Tw + "x" + mp.Th + " = " + N(Math.Round(area, 3)) + " Mpx contra " + N(Math.Round(entera, 3)) + " Mpx del mapa entero");
                }
                Es(ceroFuera, "(g) " + med[0] + "x" + med[1] + ": todo texel fuera del recuadro (natural y gris, franja y nubes) es 0 en R, G y B", mal0 + " texeles no negros fuera");
                Es(contiene, "(g) " + med[0] + "x" + med[1] + ": el recuadro contiene todo lo no negro y deja un punto negro por lado (el bilineal)");
                bool mismo = true;
                float[] uvs = { 0.9375f, 0.5f };   // un mapa que ocupa solo parte de su textura (uMax, vMax) y uno entero
                for (int l = 0; l < 2; l++) foreach (float xx0 in new float[] { -37f, 0f, 12.5f }) foreach (float yy0 in new float[] { -30f, 4f })
                {
                    float cx0, cy0, cx1, cy1, u0, v0, u1, v1;
                    if (!mp.Recuadro(l, xx0, yy0, uvs[0], uvs[1], out cx0, out cy0, out cx1, out cy1, out u0, out v0, out u1, out v1)) continue;
                    // el cuadrilatero entero: x = x0 + i*2 y u = uMax*i/Tw; en cada esquina del recortado la misma i da la misma pantalla y la misma textura
                    float[] xs = { cx0, cx1 }, us2 = { u0, u1 }, ys = { cy0, cy1 }, vs2 = { v0, v1 };
                    for (int e = 0; e < 2; e++)
                    {
                        float iX = (xs[e] - xx0) / RocolaOsNebulosasMapas.Medio, iY = (ys[e] - yy0) / RocolaOsNebulosasMapas.Medio;
                        if (Math.Abs(us2[e] - uvs[0] * iX / mp.Tw) > 1e-6f || Math.Abs(vs2[e] - uvs[1] * iY / mp.Th) > 1e-6f || iX != Math.Round(iX) || iY != Math.Round(iY)) mismo = false;
                    }
                }
                Es(mismo, "(g) " + med[0] + "x" + med[1] + ": las coordenadas de textura del cuadrilatero recortado son las que tendria ese sitio en el entero");
                Console.WriteLine("     AHORRO " + med[0] + "x" + med[1] + ": las dos capas por cuadro, cada una con 2 cuadrilateros (natural y gris): antes " + N(Math.Round(mpxEnteras * 2, 2)) + " Mpx, ahora " + N(Math.Round(mpxCapas * 2, 2)) + " Mpx (pantalla " + N(Math.Round(mpxPantalla, 2)) + " Mpx): se ahorran " + N(Math.Round((mpxEnteras - mpxCapas) * 2, 2)) + " Mpx por cuadro con las dos mezclas pintadas");
                mp.Dispose();
            }
            m1.Dispose(); m2.Dispose();
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // el pico REAL: la luma sRGB (0 a 1) que suman los cuatro mapas con esos pesos en cada punto del mapa y el valor del que queda por encima el 1 % de los puntos
        private static float PicoReal(RocolaOsNebulosasMapas m, float wnf, float wgf, float wnn, float wgn)
        {
            int n = m.Tw * m.Th; int[] h = new int[1025];
            ReadOnlySpan<byte> nf = m.Nat[0].GetPixelSpan(), gf = m.Gris[0].GetPixelSpan(), nn = m.Nat[1].GetPixelSpan(), gn = m.Gris[1].GetPixelSpan();
            for (int i = 0; i < n; i++)
            {
                int p = i * 4;
                float v = wnf * L(nf, p) + wgf * L(gf, p) + wnn * L(nn, p) + wgn * L(gn, p);
                int b = (int)(v * 1024f); h[b < 0 ? 0 : b > 1024 ? 1024 : b]++;
            }
            int rango = Math.Max(1, (int)Math.Ceiling(n * 0.01)), acu = 0;
            for (int b = 1024; b >= 0; b--) { acu += h[b]; if (acu >= rango) return (b + 1) / 1024f; }
            return 0f;
        }
        private static float L(ReadOnlySpan<byte> b, int p) { return (0.2126f * b[p + 2] + 0.7152f * b[p + 1] + 0.0722f * b[p]) / 255f; }
        private static void GuardaPng(string carpeta, RocolaOsNebulosasMapas m)
        {
            System.IO.Directory.CreateDirectory(carpeta);
            string[] nombres = { "franja-natural", "franja-gris", "nubes-natural", "nubes-gris" };
            SKBitmap[] bs = { m.Nat[0], m.Gris[0], m.Nat[1], m.Gris[1] };
            for (int q = 0; q < 4; q++) Png(System.IO.Path.Combine(carpeta, nombres[q] + ".png"), m, new SKBitmap[] { bs[q] });
            Png(System.IO.Path.Combine(carpeta, "juntas-naturales.png"), m, new SKBitmap[] { m.Nat[0], m.Nat[1] });
            Console.WriteLine("     capas en " + carpeta + " (a intensidad 1: se pintan a alfa 1/" + RocolaOsNebulosasMapas.Pre.ToString("0.0", CultureInfo.InvariantCulture) + " del mapa, sumando, sobre un azul noche)");
        }
        private static void Png(string ruta, RocolaOsNebulosasMapas m, SKBitmap[] capas)
        {
            int w = m.Tw, h = m.Th;
            using (SKBitmap sal = new SKBitmap(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Opaque)))
            {
                byte[] px = new byte[w * h * 4];
                for (int i = 0; i < w * h; i++) { px[i * 4] = 36; px[i * 4 + 1] = 12; px[i * 4 + 2] = 8; px[i * 4 + 3] = 255; }
                foreach (SKBitmap c in capas)
                {
                    ReadOnlySpan<byte> s = c.GetPixelSpan();
                    for (int i = 0; i < w * h; i++) for (int k = 0; k < 3; k++) px[i * 4 + k] = (byte)Math.Min(255, px[i * 4 + k] + (int)Math.Round(s[i * 4 + k] / RocolaOsNebulosasMapas.Pre));
                }
                Marshal.Copy(px, 0, sal.GetPixels(), px.Length);
                using (SKData d = sal.Encode(SKEncodedImageFormat.Png, 100)) using (System.IO.FileStream f = System.IO.File.Create(ruta)) d.SaveTo(f);
            }
        }
    }
}
