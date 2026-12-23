// (la 59, vidrio_nuevo) rocola-xp --prueba-vidrio59: contraste en el peor cielo, cuantas veces por segundo se rehace la imagen
// borrosa, huecos bien recortados y sin memoria nueva por cuadro. Sin pantalla: son las cuentas puras de RocolaOs.Vidrio59.cs.
using System;

namespace Rocola
{
    internal static class RocolaOsVidrio59Prueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-vidrio59", Prueba); }

        private static int buenas, malas;
        private const double CieloDia = 0.85, CieloNoche = 0.55;   // lo mas claro del cielo ya borroso (0 a 1)
        private static readonly System.Drawing.Color Gris = RocolaOsVidrio59.GrisVidrio;   // el mismo gris del programa
        private static void Ve(bool si, string que) { if (si) buenas++; else malas++; Console.WriteLine((si ? "  bien  " : "  MAL   ") + que); }

        internal static int Prueba(string[] a)
        {
            buenas = malas = 0;
            // 1: contraste. Blanco (los nombres) y los grises (tiempos, numeros, subtitulos), con el cielo mas claro que de verdad sale
            // detras de un panel (medido en capturas: CieloReal de dia y de noche), en medio y arriba (donde pega el brillo).
            double blanco = 1.0;
            foreach (float noche in new[] { 0f, 1f })
                foreach (double w in new[] { 0.0, 0.128, (double)RocolaOsVidrio59.BrilloAlfa })   // (0,128: a la altura del primer renglon; 0,16: la orilla, sin texto gris)
                {
                    double cielo = noche > 0.5f ? CieloNoche : CieloDia, f = RocolaOsVidrio59.Luminancia(cielo, noche, w);
                    double gris = RocolaOsVidrio.Lum(Gris.R / 255.0, Gris.G / 255.0, Gris.B / 255.0);
                    double cb = RocolaOsVidrio.Contraste(blanco, f), cg = RocolaOsVidrio.Contraste(gris, f);
                    Ve(cb >= 4.5 && (w > 0.13 || cg >= 4.5), "noche " + noche + " cielo " + cielo + " brillo " + w.ToString("0.00") + ": blanco " + cb.ToString("0.0") + ", gris " + cg.ToString("0.0"));
                }
            // 2: a 60 cuadros por segundo, cuantas veces se copia el cielo en 10 s
            double ultima = -1e9; int veces = 0, cuadros = 0;
            for (int i = 0; i < 600; i++) if (RocolaOsVidrio59.Toca(i * 1000.0 / 60.0, ref ultima, true, ref cuadros)) veces++;
            Ve(veces >= 9 && veces <= 11, "se rehace " + veces + " veces en 10 segundos");
            // (un equipo lento, a 2 cuadros por segundo: tampoco copia en cada cuadro)
            ultima = -1e9; veces = 0; cuadros = 0;
            for (int i = 0; i < 100; i++) if (RocolaOsVidrio59.Toca(i * 500.0, ref ultima, true, ref cuadros)) veces++;
            Ve(veces <= 5, "a 2 cuadros por segundo copia " + veces + " de 100 cuadros");
            // 3: huecos: dos portadas lejos y una bajo el panel
            int[] h = new int[4 * 37];
            RocolaOsVidrio59.Panel[] v = new RocolaOsVidrio59.Panel[1];
            v[0].X = 546; v[0].Y = 233; v[0].W = 706; v[0].H = 674; v[0].R = 28; v[0].Alfa = 1f;
            long cambio;
            Portadas(h);
            int n = RocolaOsVidrio59.Recorta(h, 3, 37, v, 1, 0, 0, 0, 0, 1280, 1024, 8, out cambio);
            bool dentro = n == 6;
            long area = 0;
            for (int i = 3; i < n; i++)
            {
                int x0 = h[i * 4], y0 = h[i * 4 + 1], x1 = h[i * 4 + 2], y1 = h[i * 4 + 3];
                area += (long)(x1 - x0) * (y1 - y0);
                foreach (int x in new[] { x0, x1 }) foreach (int y in new[] { y0, y1 })
                {   // cada punta del hueco, dentro del panel redondo
                    double ex = Math.Max(0, Math.Max(546 + 28 - x, x - (1252 - 28))), ey = Math.Max(0, Math.Max(233 + 28 - y, y - (907 - 28)));
                    if (x < 546 || x > 1252 || y < 233 || y > 907 || Math.Sqrt(ex * ex + ey * ey) > 28.01) dentro = false;
                }
            }
            Ve(dentro && area > 0.97 * 706 * 674, "los huecos del panel: dentro de sus esquinas y casi todo el panel (" + (100 * area / (706 * 674)) + " %)");
            // las 16 franjas de la copia: ningun hueco las pisa, juntas cubren la region y en cada cuadro se pinta poco de mas
            int rx0, ry0, rx1, ry1;
            RocolaOsVidrio59.Region(v, 1, 1280, 1024, out rx0, out ry0, out rx1, out ry1);
            bool libre = true; long peor = 0; int alto = ry1 - ry0, cubierto = ry0;
            for (int fr = 0; fr < RocolaOsVidrio59.Franjas; fr++)
            {
                int fy0 = ry0 + alto * fr / RocolaOsVidrio59.Franjas, fy1 = ry0 + alto * (fr + 1) / RocolaOsVidrio59.Franjas;
                if (fy0 != cubierto) libre = false;
                cubierto = fy1;
                Portadas(h);
                long c;
                int m = RocolaOsVidrio59.Recorta(h, 3, 37, v, 1, rx0, fy0, rx1, fy1, 1280, 1024, 8, out c);
                for (int i = 0; i < m; i++) if (h[i * 4] < rx1 && h[i * 4 + 2] > rx0 && h[i * 4 + 1] < fy1 && h[i * 4 + 3] > fy0) libre = false;
                peor = Math.Max(peor, cambio - c);
            }
            Ve(libre && cubierto == ry1, "las franjas de la copia quedan sin huecos y cubren todo lo que se copia");
            Ve(peor < 0.10 * 706 * 674, "en el peor cuadro de la copia se pinta de mas el " + (100 * peor / (706 * 674)) + " % del panel");
            v[0].Alfa = 0.6f; Portadas(h);
            Ve(RocolaOsVidrio59.Recorta(h, 3, 37, v, 1, 0, 0, 0, 0, 1280, 1024, 8, out cambio) == 3, "un panel a medio aparecer no deja hueco");
            // 4: sin memoria nueva por cuadro
            v[0].Alfa = 1f; ultima = -1e9;
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100000; i++)
            {
                Portadas(h);
                bool copia = RocolaOsVidrio59.Toca(i * 16.6, ref ultima, true, ref cuadros);
                RocolaOsVidrio59.Recorta(h, 3, 37, v, 1, 546, copia ? 300 : 0, 1280, copia ? 390 : 0, 1280, 1024, 8, out cambio);
            }
            long pedido = GC.GetAllocatedBytesForCurrentThread() - antes;
            Ve(pedido < 1000, "memoria pedida en 100000 cuadros: " + pedido + " bytes");
            Console.WriteLine("vidrio59: " + buenas + " bien, " + malas + " mal");
            return malas == 0 ? 0 : 1;
        }
        private static void Portadas(int[] h)
        {
            h[0] = 10; h[1] = 10; h[2] = 90; h[3] = 90; h[4] = 100; h[5] = 10; h[6] = 180; h[7] = 90; h[8] = 600; h[9] = 300; h[10] = 800; h[11] = 500;
        }
    }
}
