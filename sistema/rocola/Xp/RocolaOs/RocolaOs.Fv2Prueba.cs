// LA ORDEN DE PRUEBA DE FV2 (la 55): `rocola-xp --prueba-fv2` (N bien y M mal; sale con 0 si no hay mal). Las cuentas puras de las letras grandes (F3), la tabla del
// «Nuevo» (F4), el dibujo de la portada (F5: se lee y no se sale de la regla 3) y la letra en grande (F7). La rocola entera (las casillas, las capturas) la mira
// Pruebas/RocolaOs/fv2/prueba.sh.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsFv2Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RegistraOrden() { RocolaOsOrdenes.Si("--prueba-fv2", Corre); }

        private static int bien, mal;
        private static void Si(bool ok, string que) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static double Lum(byte r, byte g, byte b)
        {
            Func<double, double> l = delegate (double c) { c /= 255.0; return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); };
            return 0.2126 * l(r) + 0.7152 * l(g) + 0.0722 * l(b);
        }

        private static int Corre(string[] args)
        {
            // (la 55, FAB) F3, F4 y F5 vienen ENCENDIDAS de fabrica (el dueno, 15-12-2026): esta orden mira primero lo de XP, asi que las apaga aqui (la carpeta de datos es de la prueba)
            foreach (string k in new[] { RocolaOsFv2.Pared, RocolaOsFv2.Nuevo, RocolaOsFv2.Dibujada, RocolaOsFv2.Letra }) RocolaOs.PonAjuste(k, "0");
            // ------------------------------------------------ F3: el rotulo de la casilla
            // el monitor del bar: la casilla de 1280x1024 es de 208x261 (6 columnas); a 1024x768 no sobra alto (la portada manda)
            int a1280 = RocolaOsFv2.Calcula(208, 261);
            Si(a1280 > 38 && a1280 <= 38 + 22, "1280x1024 (casilla de 208x261): el rotulo pasa de 38 a " + a1280 + " px (no mas de 22 de mas)");
            Si(RocolaOsFv2.Calcula(170, 160) == 38, "una casilla sin holgura (la portada manda: 170x160) deja los 38 px de XP");
            Si(RocolaOsFv2.Calcula(170, 12 + 38 + 3 + 154) == 38, "la casilla de alto justo (la portada ocupa todo el alto) deja los 38 px de XP");
            bool todasCaben = true; string peor = "";
            for (int cw = 120; cw <= 420; cw += 7)
                for (int ch = 120; ch <= 520; ch += 5)
                {
                    int alto = RocolaOsFv2.Calcula(cw, ch);
                    int side = Math.Max(10, Math.Min(cw - 16, ch - 38 - 3 - 12)), arriba = Math.Max(6, (ch - (side + 3 + 38)) / 2);
                    // la portada no se mueve (arriba se sigue centrando con 38) y el rotulo no pasa de la casilla: queda >= 4 px antes de su borde de abajo
                    if (alto < 38 || arriba + side + 3 + alto > ch - 4 + (alto == 38 ? 4 : 0)) { todasCaben = false; peor = cw + "x" + ch + " -> " + alto; }
                }
            Si(todasCaben, "en ninguna casilla (de 120x120 a 420x520) el rotulo se sale de ella ni deja de caber la portada" + (peor.Length > 0 ? " (" + peor + ")" : ""));
            Si(RocolaOsFv2.RotuloAlto(208, 261, 38) == 38, "con la funcion apagada (esta orden corre sin Rocola OS) el rotulo es el de XP");
            Si(RocolaOsFv2.RotuloAlto(208, 261, 50) == 50, "un rotulo que ya no es de 38 (otro llamador) no se toca");

            // ------------------------------------------------ F4: la tabla de lo nuevo
            string dir = Path.Combine(Path.GetTempPath(), "fv2-prueba-" + Environment.ProcessId); Directory.CreateDirectory(dir);
            string ruta = Path.Combine(dir, "rocola_discos_nuevos.txt");
            try
            {
                DateTime hoyT = new DateTime(2026, 12, 14, 10, 0, 0);
                int hoy = RocolaOsFv2NuevoTabla.DiaDe(hoyT);
                RocolaOsFv2NuevoTabla.CargaPrueba(ruta); RocolaOsFv2NuevoTabla.PonHoy(hoyT);
                // la primera vez (sin archivo): lo que ya hay se apunta como VIEJO
                string[] antiguos = { "/m/Ana - Uno", "/m/Beto - Dos", "/m/Caro - Tres" };
                foreach (string c in antiguos) RocolaOsFv2NuevoTabla.Visto(c, hoy, hoy - 1, true);   // (aunque su carpeta sea de ayer)
                RocolaOsFv2NuevoTabla.FinEscaneo();
                bool ninguno = true; foreach (string c in antiguos) if (RocolaOsFv2NuevoTabla.EsNuevo(c)) ninguno = false;
                Si(ninguno, "la primera vez que se mira la biblioteca, ningun disco sale como nuevo (ni uno de carpeta de ayer): no sale «Nuevo» en todo el primer dia");
                Si(File.Exists(ruta) && File.ReadAllLines(ruta)[0] == "nuevo=1" && File.ReadAllLines(ruta).Length == 4, "queda apuntado en el archivo (la marca y una linea por disco: la huella de su ruta y el dia)");
                Si(!File.ReadAllText(ruta).Contains("Ana") && !File.ReadAllText(ruta).Contains("/m/"), "el archivo no lleva nombres ni rutas, solo huellas y numeros");
                Si(RocolaOsFv2NuevoTabla.Cuenta(7) == 0, "sin discos nuevos, el aviso de la atraccion no sale");
                // al dia siguiente llega uno
                DateTime manana = hoyT.AddDays(1); int d2 = RocolaOsFv2NuevoTabla.DiaDe(manana);
                RocolaOsFv2NuevoTabla.CargaPrueba(ruta); RocolaOsFv2NuevoTabla.PonHoy(manana);
                Si(RocolaOsFv2NuevoTabla.Existia, "al arrancar otra vez se lee lo apuntado");
                foreach (string c in antiguos) RocolaOsFv2NuevoTabla.Visto(c, d2, d2 - 400, true);
                RocolaOsFv2NuevoTabla.Visto("/m/Dino - Cuatro", d2, d2, true);           // llego hoy
                RocolaOsFv2NuevoTabla.Visto("/m/Eva - Cinco", d2, d2 - 200, true);        // llego hoy, pero la carpeta es de hace 200 dias (una copia de seguridad que vuelve)
                RocolaOsFv2NuevoTabla.Visto("/m/Fer - Seis", d2, d2, false);              // con la hora de la placa mala no se sabe: viejo
                RocolaOsFv2NuevoTabla.FinEscaneo();
                Si(RocolaOsFv2NuevoTabla.EsNuevo("/m/Dino - Cuatro"), "el disco que llego despues de la primera vez sale como nuevo");
                Si(!RocolaOsFv2NuevoTabla.EsNuevo("/m/Eva - Cinco"), "una carpeta de hace 200 dias que reaparece no es nueva");
                Si(!RocolaOsFv2NuevoTabla.EsNuevo("/m/Fer - Seis"), "con el reloj de la placa mal puesto no sale nada como nuevo");
                bool viejos = true; foreach (string c in antiguos) if (RocolaOsFv2NuevoTabla.EsNuevo(c)) viejos = false;
                Si(viejos, "los de la primera vez siguen siendo viejos");
                Si(RocolaOsFv2NuevoTabla.Cuenta(7) == 1 && RocolaOsFv2NuevoTabla.Aviso(1) == "Música nueva: 1 disco esta semana", "el aviso de la atraccion cuenta 1: «" + RocolaOsFv2NuevoTabla.Aviso(1) + "»");
                RocolaOsFv2NuevoTabla.Visto("/m/Gus - Siete", d2, d2, true);
                Si(RocolaOsFv2NuevoTabla.Cuenta(7) == 2 && RocolaOsFv2NuevoTabla.Aviso(2) == "Música nueva: 2 discos esta semana", "con dos: «" + RocolaOsFv2NuevoTabla.Aviso(2) + "»");
                List<string> m = new List<string>(); RocolaOsFv2NuevoTabla.Mensajes(m);
                Si(m.Count == 0, "con la funcion apagada el aviso no se agrega a los de la atraccion");
                // pasan los dias: a los 7 ya no cuenta para «esta semana» y a los 14 deja de ser nuevo
                RocolaOsFv2NuevoTabla.PonHoy(manana.AddDays(6));
                Si(RocolaOsFv2NuevoTabla.EsNuevo("/m/Dino - Cuatro") && RocolaOsFv2NuevoTabla.Cuenta(7) == 2, "a los 6 dias sigue siendo nuevo y cuenta en «esta semana»");
                RocolaOsFv2NuevoTabla.PonHoy(manana.AddDays(7));
                Si(RocolaOsFv2NuevoTabla.EsNuevo("/m/Dino - Cuatro") && RocolaOsFv2NuevoTabla.Cuenta(7) == 0, "a los 7 dias sigue siendo nuevo pero ya no cuenta en el aviso de «esta semana»");
                RocolaOsFv2NuevoTabla.PonHoy(manana.AddDays(13));
                Si(RocolaOsFv2NuevoTabla.EsNuevo("/m/Dino - Cuatro"), "a los 13 dias sigue con su marquita");
                RocolaOsFv2NuevoTabla.PonHoy(manana.AddDays(14));
                Si(!RocolaOsFv2NuevoTabla.EsNuevo("/m/Dino - Cuatro"), "a las 2 semanas ya no es nuevo");
                // un archivo roto no tira nada
                File.WriteAllText(ruta, "basura\n123\n");
                RocolaOsFv2NuevoTabla.CargaPrueba(ruta);
                Si(!RocolaOsFv2NuevoTabla.Existia && RocolaOsFv2NuevoTabla.Total == 0, "un archivo que no es el nuestro se toma por no existente (se vuelve a apuntar como la primera vez)");
            }
            finally { try { Directory.Delete(dir, true); } catch { } RocolaOsFv2NuevoTabla.Reinicia(); RocolaOsFv2NuevoTabla.RutaArchivo = null; }

            // ------------------------------------------------ F5: la portada dibujada
            Color[] colores = { Color.FromArgb(255, 130, 40), Color.FromArgb(35, 195, 210), Color.FromArgb(205, 195, 100), Color.FromArgb(225, 160, 40), Color.FromArgb(175, 100, 235), Color.FromArgb(125, 200, 70), Color.FromArgb(70, 150, 245), Color.FromArgb(96, 110, 170), Color.FromArgb(145, 65, 80), Color.FromArgb(15, 145, 150) };
            double peorL = 0;
            foreach (Color c in colores)
                using (SKBitmap b = RocolaOsFv2Portadas.Dibuja("", "", c))
                {
                    int S = b.Width;
                    for (int y = (int)(S * .05); y < (int)(S * .62); y += 3) for (int x = (int)(S * .05); x < (int)(S * .95); x += 3) { SKColor p = b.GetPixel(x, y); peorL = Math.Max(peorL, Lum(p.Red, p.Green, p.Blue)); }
                }
            double contraste = 1.05 / (peorL + 0.05);
            Si(contraste >= 4.5, "el texto blanco se lee sobre el fondo con cualquier color de genero (lo mas claro de la zona del texto: luminancia " + peorL.ToString("0.000") + ", contraste " + contraste.ToString("0.0") + ":1; hace falta 4,5:1)");
            using (SKBitmap x1 = RocolaOsFv2Portadas.Dibuja("Los Tigres del Norte", "Corridos Famosos", Color.FromArgb(215, 120, 25)))
            using (SKBitmap x2 = RocolaOsFv2Portadas.Dibuja("Los Tigres del Norte", "Corridos Famosos", Color.FromArgb(215, 120, 25)))
            using (SKBitmap x3 = RocolaOsFv2Portadas.Dibuja("Los Tigres del Norte", "Corridos Famosos", Color.FromArgb(35, 195, 210)))
            using (SKBitmap x4 = RocolaOsFv2Portadas.Dibuja("Otros", "Corridos Famosos", Color.FromArgb(215, 120, 25)))
            {
                Si(x1.Width == 400 && x1.Height == 400, "la portada dibujada mide 400x400");
                Si(x1.GetPixelSpan().SequenceEqual(x2.GetPixelSpan()), "el mismo disco y genero dan la misma portada, punto por punto");
                Si(!x1.GetPixelSpan().SequenceEqual(x3.GetPixelSpan()), "otro genero da otro color");
                Si(!x1.GetPixelSpan().SequenceEqual(x4.GetPixelSpan()), "otro nombre da otro dibujo");
                int claras = 0; for (int y = 20; y < 380; y += 2) for (int x = 20; x < 380; x += 2) { SKColor p = x1.GetPixel(x, y); if (p.Red > 235 && p.Green > 235 && p.Blue > 235) claras++; }
                Si(claras > 150, "el nombre esta escrito en blanco (" + claras + " puntos blancos)");
            }
            string r1 = RocolaOsFv2Portadas.RutaDe("/m/Ana - Uno");
            Si(r1 == null, "sin la carpeta de datos puesta no hay ruta (nada se escribe por error)");
            RocolaOsFv2Portadas.Carpeta = "/tmp/x";
            string r2 = RocolaOsFv2Portadas.RutaDe("/m/Ana - Uno"), r3 = RocolaOsFv2Portadas.RutaDe("/m/Beto - Dos");
            Si(r2 != null && r2 != r3 && r2 == RocolaOsFv2Portadas.RutaDe("/m/Ana - Uno") && r2.EndsWith(".png"), "cada disco tiene su archivo, siempre el mismo");
            RocolaOsFv2Portadas.Carpeta = null;

            // ------------------------------------------------ F3 y F7: los tamanos
            Si(RocolaOsFv2.FichaK == 1f && RocolaOsFv2.TituloPuntos == 16f && RocolaOsFv2.LetraK == .052f, "apagadas, la ficha, el titulo del disco y el verso miden lo de XP (x1, 16 puntos y .052 del alto)");
            Si(RocolaOsFv2.FichaMas > 1f && RocolaOsFv2.FichaMas <= 1.15f && RocolaOsFv2.TituloGrande > 16f && RocolaOsFv2.LetraGrande > .052f && RocolaOsFv2.LetraGrande <= .08f, "encendidas, un poco mas grandes y sin pasarse");

            Console.WriteLine();
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
