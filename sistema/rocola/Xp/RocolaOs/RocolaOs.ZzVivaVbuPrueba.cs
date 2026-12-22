// (la 59, «Rocola mas viva», rama del buscador y la ayuda) LA PRUEBA rocola-xp --prueba-viva-vbu, sin tarjeta ni datos: la luz que se
// desliza empieza y acaba donde debe y apretar rapido no deja nada a medias; con la clave en 0 no se toca nada; los brazos caben en su
// sitio con cualquier postura; y nada de esto pide memoria por cuadro.
#if ROCOLA_GPU
using System;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraVivaVbu() { RocolaOsOrdenes.Si("--prueba-viva-vbu", RocolaOsVivaVbuPrueba); }

        private static int RocolaOsVivaVbuPrueba(string[] args)
        {
            int mal = 0;
            Action<bool, string> ve = (bien, que) => { Console.WriteLine((bien ? "  bien " : "  MAL  ") + que); if (!bien) mal++; };

            // las curvas
            ve(RocolaOsViva.Frena(0f) == 0f && RocolaOsViva.Frena(1f) == 1f && RocolaOsViva.Rebota(1f) == 1f && Math.Abs(RocolaOsViva.Rebota(0f)) < .001f, "las curvas empiezan en 0 y acaban en 1");

            // la luz que se desliza
            RocolaOsDesliza d = new RocolaOsDesliza();
            RectangleF a = new RectangleF(30, 190, 100, 100), b = new RectangleF(300, 250, 140, 100), c = new RectangleF(10, 10, 60, 60);
            ve(RocolaOsSigue(ref d, a, 1000) == a, "la primera vez aparece en su sitio, sin viaje");
            ve(RocolaOsSigue(ref d, b, 1016) == a, "al cambiar de tecla sale de la de antes");
            RectangleF medio = RocolaOsSigue(ref d, b, 1070);
            ve(medio.X > a.X && medio.X < b.X, "a la mitad va entre las dos");
            RectangleF otra = RocolaOsSigue(ref d, c, 1071);
            ve(Math.Abs(otra.X - medio.X) < 1.5f && Math.Abs(otra.Y - medio.Y) < 1.5f, "apretar rapido: la nueva parte de donde va la de ahora");
            for (double t = 1080; t < 1080 + RocolaOsLuzMs + 40; t += 16) otra = RocolaOsSigue(ref d, c, t);
            ve(otra == c && d.K >= 1f, "acaba justo en la elegida");
            ve(RocolaOsSigue(ref d, a, 5000) == a, "si dejo de verse (otra pantalla), no viaja desde lo viejo");

            // con las claves en 0 la pieza va donde iba
            RocolaOsViva.Luz = RocolaOsViva.Filas = RocolaOsViva.Ayuda = false;
            GpuPanel g = (GpuPanel)RuntimeHelpers.GetUninitializedObject(typeof(GpuPanel));
            Rectangle pr = new Rectangle(7, 8, 90, 80);
            ve(g.RocolaOsBusDesliza(0, pr) == pr && g.RocolaOsBusDesliza(2, pr) == pr, "con las claves en 0 la tecla y la tarjeta elegidas no se mueven");

            // los brazos: caben, no piden memoria
            Tarjeta.Vtx[] detras = new Tarjeta.Vtx[6500], delante = new Tarjeta.Vtx[4500];
            AsistenteExpresionGpu e = AsistenteNeutral();
            int n0 = g.RocolaOsAyudaDetras(detras, 300, 400, 160, 1, 1, e, .1f), n1 = g.RocolaOsAyudaDelante(delante, 300, 400, 160, 1, 1, e, .1f);
            ve(n0 > 500 && n0 % 3 == 0 && n1 > 500 && n1 % 3 == 0 && n0 < 6500 - 500 && n1 < 4500 - 500, "brazos y piernas: " + n0 + " y " + n1 + " puntos, con sitio de sobra");
            g.rocolaOsSenala = 1; g.rocolaOsSenalaX = 1.52f; g.rocolaOsSenalaY = .7f;
            int n2 = g.RocolaOsAyudaDelante(delante, 300, 400, 160, 1, 1, e, 0);
            ve(n2 < 4500 - 300, "senalando tambien cabe: " + n2);
            bool finitos = true;
            for (int i = 0; i < n0; i++) if (float.IsNaN(detras[i].X) || float.IsNaN(detras[i].Y)) finitos = false;
            for (int i = 0; i < n2; i++) if (float.IsNaN(delante[i].X) || float.IsNaN(delante[i].Y)) finitos = false;
            ve(finitos, "ningun punto perdido");
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++)
            {
                e.ManoDerY = -.16f + (i % 10) * .1f;
                g.RocolaOsAyudaDetras(detras, 300, 400, 160, 1, 1, e, .05f);
                g.RocolaOsAyudaDelante(delante, 300, 400, 160, 1, 1, e, .05f);
                RocolaOsSigue(ref d, (i & 8) == 0 ? a : b, 9000 + i * 16);
                RocolaOsRedondo(detras, b, 14, 1, (i & 1) == 0);
            }
            long pide = GC.GetAllocatedBytesForCurrentThread() - antes;
            ve(pide == 0, "500 cuadros sin pedir memoria (" + pide + " bytes)");
            Console.WriteLine(mal == 0 ? "viva-vbu: TODO BIEN" : "viva-vbu: " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
