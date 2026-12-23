// (la 59, rama vcu) --prueba-viva-vcu: las cuentas de los cubos y la atraccion. Sin pantalla.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsVivaCuPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-viva-vcu", a => Corre()); }

        private static int mal;
        private static void Mira(bool bien, string que) { Console.WriteLine((bien ? "  bien  " : "  MAL   ") + que); if (!bien) mal++; }

        private static int Corre()
        {
            mal = 0;
            bool cubos = RocolaOsViva.Cubos;
            float x = 10, y = 20, w = 215, h = 215;
            RocolaOsViva.Cubos = false;
            RocolaOsVivaCu.Antes((IntPtr)1, ref x, ref y, ref w, ref h, .7, 1024);
            Mira(x == 10 && y == 20 && w == 215 && h == 215, "con viva_cubos=0 la caja no cambia");
            RocolaOsViva.Cubos = true;
            RocolaOsVivaCu.Plano = true;
            RocolaOsVivaCu.Antes((IntPtr)1, ref x, ref y, ref w, ref h, 0, 1024);
            Mira(Math.Abs(w * .70710678f - 215) < .01f && h == 215 && !RocolaOsVivaCu.Plano, "las previas planas de la pared salen cuadradas, y la marca se gasta");
            x = 10; y = 20; w = 215;
            Mira(Math.Abs(RocolaOsVivaCu.Ancha(new System.Drawing.Rectangle(11, 0, 192, 192)).Width * .70710678 - 192) < .6, "la casilla horneada: cara de 192");
            RocolaOsVivaCu.Antes(IntPtr.Zero, ref x, ref y, ref w, ref h, .22, 1024);
            Mira(w == 215, "el cubo sin portada (cargando) no se toca");

            // en cada sitio: cara cuadrada de frente, centrada, y nunca mas ancha que su tope
            float[] sitios = { 62, 192, 215, 251, 390, 460 };
            foreach (int alto in new[] { 1024, 768 })
                foreach (float s0 in sitios)
                {
                    float s = s0 * alto / 1024f, peor = 0, frente = 0; bool cuadrada = true, centrada = true;
                    for (double g = -3.2; g < 6.4; g += .01)
                    {
                        float a = 100, b = 100, c = s, d = s;
                        RocolaOsVivaCu.Caja(ref a, ref b, ref c, ref d, g, alto);
                        cuadrada &= Math.Abs(c * (float)Math.Cos(Math.PI / 4) - d) < .01f;
                        centrada &= Math.Abs(a + c / 2 - (100 + s / 2)) < .01f && Math.Abs(b + d / 2 - (100 + s / 2)) < .01f;
                        peor = Math.Max(peor, d * (float)(Math.Abs(Math.Cos(g)) + Math.Abs(Math.Sin(g))));
                        if (Math.Abs(g) < .005) frente = d;
                    }
                    Mira(cuadrada && centrada && peor <= s * 1.25f && frente > s * .8f,
                        "caja de " + s.ToString("0") + " (" + alto + "): cara de frente " + frente.ToString("0") + ", lo mas ancho " + peor.ToString("0"));
                }

            // lo que suena en grande: el cubo se apoya abajo gire como gire, y en la barra chica no se mueve
            {
                bool apoya = true;
                for (double g = 0; g < 6.4; g += .01)
                {
                    float y0 = RocolaOsVivaCu.Pisa(24, 765, 251, 251, g, 1024, 1f), a = 24, b = y0, c = 251, d = 251;
                    RocolaOsVivaCu.Caja(ref a, ref b, ref c, ref d, g, 1024);
                    apoya &= Math.Abs(b + d - 1016) < .02f;
                }
                Mira(apoya && RocolaOsVivaCu.Pisa(24, 765, 251, 251, .7, 1024, 0f) == 765, "la portada grande de lo que suena llega hasta abajo en todo el giro");
            }

            // el giro: derecho al empezar, un cuarto de vuelta justo al cambiar de disco y sin saltos
            double ciclo = Form1.VitrinaCiclo, quieto = Form1.VitrinaQuieto;
            Mira(Math.Abs(RocolaOsVivaCu.AnguloVitrina(quieto, .28)) < 1e-6, "al empezar el cambio el cubo esta derecho");
            Mira(Math.Abs(RocolaOsVivaCu.AnguloVitrina(ciclo - 1e-6, .28) - Math.PI / 2) < 1e-3, "al acabar dio un cuarto de vuelta");
            double antes = 0, salto = 0;
            for (double t = 0; t < ciclo * 2; t += 1.0 / 60)
            {
                double g = RocolaOsVivaCu.AnguloVitrina(t, .28 * Math.Sin(t * .7)), d = Math.Abs(g - antes) % (Math.PI / 2);
                if (t > 0) salto = Math.Max(salto, Math.Min(d, Math.PI / 2 - d));
                antes = g;
            }
            Mira(salto < .04, "sin saltos entre cuadros (lo mas " + salto.ToString("0.000") + " rad)");

            float pa, dy, medio = (float)(ciclo - quieto) * .5f;
            RocolaOsVivaCu.Parte(0, 0, out pa, out dy);
            Mira(pa == 0 && Math.Abs(dy - 20) < .01f, "la ficha nueva empieza apagada y 20 puntos abajo");
            bool llegan = true;
            for (int k = 0; k < 4; k++) { RocolaOsVivaCu.Parte(medio, k, out pa, out dy); llegan &= pa == 1 && dy < .01f; }
            Mira(llegan, "las cuatro partes llegan antes de que acabe el cambio");

            long b0 = GC.GetAllocatedBytesForCurrentThread();
            double suma = 0;
            for (int i = 0; i < 100000; i++)
            {
                float a = 100, b = 100, c = 300, d = 300;
                RocolaOsVivaCu.Caja(ref a, ref b, ref c, ref d, i * .001, 1024);
                RocolaOsVivaCu.Parte(i * .00001f, i & 3, out pa, out dy);
                suma += RocolaOsVivaCu.AnguloVitrina(i * .001, .1) + c + dy;
            }
            long pedida = GC.GetAllocatedBytesForCurrentThread() - b0;
            Mira(pedida < 1000 && suma != 0, "sin memoria por cuadro (" + pedida + " bytes en 100000 vueltas)");
            RocolaOsViva.Cubos = cubos;
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "HAY " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
