// `rocola-xp --prueba-viva-vpa` (la 59, «mas viva», la pared y el disco): las curvas empiezan y acaban donde deben, apretar rapido no
// deja nada a medias, el marco no cruza la pantalla, y las cuentas no piden memoria por cuadro.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsVpaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-viva-vpa", Corre); }

        private static int mal;
        private static void Pide(bool bien, string que) { if (!bien) { mal++; Console.WriteLine("MAL: " + que); } }
        private static bool Cerca(float a, float b) { return Math.Abs(a - b) < .01f; }

        private static int Corre(string[] a)
        {
            mal = 0;
            object pag = new object();
            var v = new RocolaOsVpa.Viaje();
            float x, y, w, h;
            void Paso(object p, float tx, float ty, double ms) { x = tx; y = ty; w = 225; h = 225; v.Paso(p, tx, ty, ms, ref x, ref y, ref w, ref h); }
            Paso(pag, 0, 0, 0); Pide(Cerca(x, 0), "primera vez: en su sitio");
            Paso(pag, 213, 0, 100); Pide(Cerca(x, 0), "al apretar, sale de donde estaba");
            Paso(pag, 213, 0, 175); Pide(x > 100 && x < 213, "a la mitad, en camino");
            float medio = x;
            Paso(pag, 426, 0, 175.001); Pide(Math.Abs(x - medio) < 1f, "apretar otra vez: sigue desde donde va");
            Paso(pag, 426, 0, 175.001 + RocolaOsVpa.MarcoMs); Pide(Cerca(x, 426), "llega");
            Paso(pag, 426, 0, 2000); Pide(Cerca(x, 426) && Cerca(y, 0), "quieto se queda");
            Paso(pag, 1065, 0, 3000); Paso(pag, 0, 259, 3300); Pide(x >= -100 && x <= 0, "de punta a punta no cruza la pantalla: " + x);
            Paso(pag, 0, 259, 3300 + RocolaOsVpa.MarcoMs); Pide(Cerca(x, 0) && Cerca(y, 259), "llega al renglon de abajo");
            Paso(new object(), 639, 0, 4000); Pide(Cerca(x, 639), "otra pagina: sin viaje");

            foreach (int dir in new[] { 1, -1 })
                for (int f = 0; f < 3; f++)
                    for (int c = 0; c < 6; c++)
                    {
                        float ox, oy, e, al;
                        RocolaOsVpa.Ola(c, f, dir, RocolaOsVpa.OlaMs, false, out ox, out oy, out e, out al);
                        Pide(Cerca(ox, 0) && Cerca(oy, 0) && Cerca(e, 1) && Cerca(al, 1), "la ola acaba en su sitio " + c + "," + f);
                        RocolaOsVpa.Ola(c, f, dir, 0, false, out ox, out oy, out e, out al);
                        Pide(al == 0 && ox * dir > 0, "la ola empieza apagada y del lado que toca");
                        RocolaOsVpa.Ola(c, f, dir, RocolaOsVpa.OlaMs, true, out ox, out oy, out e, out al);
                        Pide(al == 0, "la pagina vieja no queda");
                    }
            Pide(RocolaOsVpa.OlaMs >= 320 && RocolaOsVpa.OlaMs <= 360, "la ola dura 320 a 360 ms");
            for (int n = 0; n <= 14; n++)
            {
                Pide(RocolaOsVpa.Entra(n, 14, 0f) == 0f, "la lista empieza apagada");
                Pide(Cerca(RocolaOsVpa.Entra(n, 14, RocolaOsVpa.EntraS), 1f), "a " + RocolaOsVpa.EntraS + " s todo llego: " + n);
            }
            long antes = GC.GetAllocatedBytesForCurrentThread();
            float suma = 0;
            for (int i = 0; i < 20000; i++)
            {
                float ox, oy, e, al;
                Paso(pag, i % 7 * 213, i % 3 * 259, i * 16.0);
                RocolaOsVpa.Ola(i % 6, i % 3, 1, i % 400, false, out ox, out oy, out e, out al);
                suma += ox + al + x + RocolaOsVpa.Entra(i % 10, 9, (i % 60) / 100f) + (float)v.Respira(i);
            }
            long pedida = GC.GetAllocatedBytesForCurrentThread() - antes;
            Pide(pedida == 0, "memoria en 20000 cuadros: " + pedida + " B (" + (suma > 0) + ")");
            Console.WriteLine(mal == 0 ? "viva-vpa: TODO BIEN" : "viva-vpa: " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
