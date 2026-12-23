// rocola-xp --prueba-cn-regla: la regla del detalle del cielo nuevo (RocolaOs.Cn59Regla.cs) con tiempos inventados, sin tarjeta.
using System;

namespace Rocola
{
    internal static class RocolaOsCnReglaPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-cn-regla", a => Prueba()); }

        private static int buenas, malas;
        private static void Ve(bool si, string que) { if (si) buenas++; else malas++; Console.WriteLine((si ? "  bien  " : "  MAL   ") + que); }

        // lo que hace la medida: prueba de abajo arriba mientras quepa, y decide
        private static int Mide(RocolaOsCnRegla r, int s, float l, float m, float h, long ahora)
        {
            float[] t = { l, m, h }, peor = new float[3];
            int n = 0;
            while (true) { peor[n] = t[n]; if (!RocolaOsCnRegla.Sube(n, peor[n])) break; n++; }
            int elegido = RocolaOsCnRegla.Elige(peor, n + 1);
            r.Medida(s, elegido, ahora, 1200);
            return elegido;
        }

        private static int Prueba()
        {
            buenas = malas = 0;
            RocolaOsCnRegla r = new RocolaOsCnRegla();
            Ve(r.Nivel() == 0, "sin medir: ligero");
            Ve(Mide(r, 0, 6, 9, 13, 0) == 2 && r.Nivel() == 2, "todo cabe en 60: alto");
            r.Olvida(); Ve(Mide(r, 0, 15f, 15.1f, 9, 0) == 0, "60 justo: el ligero cabe en 15,0 y el medio con 15,1 ya no");
            r.Olvida(); Ve(Mide(r, 0, 7, 14.9f, 16.5f, 0) == 1, "el alto en 16,5 no tiene margen: medio");
            r.Olvida(); Ve(Mide(r, 0, 22, 30, 40, 0) == 0 && r.Fallos[0] == 0, "entre 30 y 60: el ligero, nunca el anterior");
            r.Olvida(); Ve(Mide(r, 0, 33.3f, 50, 70, 0) == 0 && r.Nivel() == 0, "30 justo: ligero");
            r.Olvida();
            Ve(Mide(r, 0, 40, 50, 70, 1000) == -1 && r.Medido[0] == 9 && r.Nivel() == 0, "menos de 30 una vez: sigue el ligero, sin decidir");
            Ve(!r.PuedeMedir(0, 1500, 1200) && r.PuedeMedir(0, 2300, 1200), "la segunda, solo en otro rato");
            r.Medida(0, -1, 1300, 1200); Ve(r.Medido[0] == 9, "dos seguidas en el mismo rato no cuentan como dos");
            Mide(r, 0, 40, 50, 70, 2300); Ve(r.Nivel() == -1 && !r.PuedeMedir(0, 9000, 1200) && !r.PuedeMedir(1, 9000, 1200), "menos de 30 dos veces en ratos distintos: el anterior");
            r.Olvida();
            Mide(r, 0, 40, 50, 70, 0); Mide(r, 0, 12, 20, 30, 2000); Ve(r.Nivel() == 0 && r.Fallos[0] == 0, "ruido: una mala y luego buena, se olvida la mala");
            Mide(r, 0, 40, 50, 70, 4000); Ve(r.Medido[0] == 9 || r.Nivel() == 0, "una mala suelta despues no cambia el estilo");
            r.Olvida(); Mide(r, 0, 5, 7, 9, 0); Mide(r, 1, 8, 14, 20, 0); Ve(r.Nivel() == 1, "pared alto y reposo medio: queda el medio");
            r.Guardia(16.5f, 100, 1200); Ve(r.Nivel() == 1, "guardia: 16,5 no baja (holgura)");
            r.Guardia(19, 200, 1200); Ve(r.Nivel() == 1, "guardia: un tropiezo suelto (19) no baja el detalle");
            r.Guardia(12, 320, 1200); r.Guardia(19, 440, 1200); r.Guardia(19, 560, 1200); Ve(r.Nivel() == 1, "guardia: dos malas despues de una buena, todavia no");
            r.Guardia(19, 680, 1200); Ve(r.Nivel() == 0, "guardia: tres malas seguidas bajan a ligero");
            r.Guardia(28, 700, 1200); Ve(r.Nivel() == 0 && r.Fallos[0] == 0, "guardia: el ligero entre 30 y 60 se queda");
            r.Guardia(45, 800, 1200); r.Guardia(45, 900, 1200); Ve(r.Nivel() == 0, "guardia: menos de 30 en un solo rato no cambia el estilo");
            r.Guardia(45, 2400, 1200); Ve(r.Nivel() == -1, "guardia: menos de 30 sostenido: el anterior");
            r.Guardia(5, 9000, 1200); Ve(r.Nivel() == -1, "y ya no lo mueve la guardia");
            string t = r.Texto("1280x1024"); RocolaOsCnRegla o = new RocolaOsCnRegla(); o.Lee(t, "1280x1024"); Ve(o.Nivel() == -1 && o.Texto("1280x1024") == t, "se guarda y se lee igual: " + t);
            o.Lee(t, "1280x1024", 2400 + 3600); Ve(o.Nivel() == -1, "el mismo dia, el anterior se queda");
            o.Lee(t, "1280x1024", 2400 + 20 * 3600); Ve(o.Nivel() == 0 && o.PuedeMedir(0, 2400 + 20 * 3600, 1200), "otro dia se vuelve a mirar, desde el ligero");
            Mide(o, 0, 40, 50, 70, 2400 + 20 * 3600); Ve(o.Nivel() == -1, "y si vuelve a fallar una vez, se queda el anterior");
            o.Lee("v2 1280x1024 -1 2 2 1000 0 0 0 1000", "1280x1024", 1000 + 20 * 3600); Ve(o.Nivel() == 0 && o.PuedeMedir(0, 1000 + 20 * 3600, 1200) && o.PuedeMedir(1, 1000 + 20 * 3600, 1200), "otro dia, con el alto en una sola pantalla: tambien desde el ligero");
            o.Lee(t, "1024x768"); Ve(o.Nivel() == 0, "en otra pantalla se mide de nuevo");
            o.Lee("v1 1280x1024 -1 -1 0 0.002", "1280x1024"); Ve(o.Nivel() == 0, "lo medido con la regla de antes no vale");
            o.Lee("v2 1280x1024 2 1 0 0 0 0", "1280x1024"); Ve(o.Nivel() == 1 && o.Veces == 0, "lo guardado sin la espera (hasta el 23-12) tambien vale");
            Vuelve();
            Noche();
            Console.WriteLine("cn-regla: " + buenas + " bien, " + malas + " mal");
            return malas == 0 ? 0 : 1;
        }

        // LO QUE BAJO VUELVE A SUBIR, con calma
        private static void Vuelve()
        {
            RocolaOsCnRegla r = new RocolaOsCnRegla();
            Mide(r, 0, 6, 9, 13, 0); Mide(r, 1, 6, 9, 13, 0);
            r.Guardia(40, 1000, 1200); Ve(r.Nivel() == 1, "bajo 30 cuadros baja a la primera (de alto a medio)");
            Ve(!r.PuedeSubir(0, 1000 + 2399, 1200) && r.PuedeSubir(0, 1000 + 2400, 1200), "y a los 40 minutos se vuelve a probar el alto, no antes");
            r.Subida(0, 13, 3400); Ve(r.Nivel() == 1 && !r.PuedeSubir(0, 3500, 1200) && r.PuedeSubir(1, 3500, 1200), "cabe en la pared: falta el reposo, sin otra espera");
            r.Subida(1, 13, 3500); Ve(r.Nivel() == 2, "cabe en las dos: vuelve el alto");
            for (int i = 0; i < 3; i++) r.Guardia(20, 4000 + i * 120, 1200);
            Ve(r.Nivel() == 1 && r.Espera(1200) == 4800, "si despues hay que bajarlo otra vez, la espera se dobla (80 minutos)");
            r.Subida(0, 18, 10000); Ve(r.Nivel() == 1 && r.Espera(1200) == 9600 && !r.PuedeSubir(0, 10000 + 9599, 1200), "si todavia no cabe, no sube y se dobla otra vez");
            string t = r.Texto("1280x1024"); RocolaOsCnRegla o = new RocolaOsCnRegla(); o.Lee(t, "1280x1024", 11000);
            Ve(o.Texto("1280x1024") == t && o.Espera(1200) == 9600 && o.Desde == 10000, "la espera se guarda: " + t);
            Ve(r.PuedeSubir(0, 50, 1200), "un reloj que salto para atras no lo deja esperando para siempre");
            r.Subida(0, 13, 20000); r.Subida(1, 13, 20000); r.Guardia(13, 20000 + 3 * 9600, 1200); Ve(r.Veces == 0, "un buen rato bien y se olvida la espera larga");
            o.Lee("v2 1280x1024 1 1 0 0 0 0 5 1000", "1280x1024", 1000); long dias = 1000 + 3 * 86400; o.Guardia(10, dias, 1200); Ve(o.Veces == 5 && o.PuedeSubir(0, dias, 1200), "en el medio, tras dias cerrado, el alto se prueba una vez y no seis");
            o.Guardia(20, dias, 1200); Ve(!o.PuedeSubir(0, dias, 1200), "con un tropiezo a medias no se prueba el de arriba");
            o.Lee("v2 1280x1024 2 9 0 0 0 0 0 1000", "1280x1024", 1000); o.Guardia(20, 2000, 1200); Mide(o, 1, 20, 25, 30, 2100); o.Guardia(20, 2700, 1200); Ve(o.Nivel() == 0 && o.Malas == 0 && o.PuedeSubir(1, 2100 + 1200, 1200), "un tropiezo contado antes de quedar en el ligero no se queda colgado");
        }

        // UNA NOCHE DE FIESTA (8 horas, de 20 en 20 segundos): la guardia cada 10 minutos (cada 2 tras una mala), la pared o el reposo quietos a ratos.
        // «cuesta»: los ms de cada nivel a esa hora. Devuelve cuantas veces cambio el nivel, cuanto rato estuvo en el mas alto y el nivel del final
        private static void Vive(Func<long, int, float> cuesta, out int cambios, out double arriba, out int fin, out double bajo30, bool musica = false)
        {
            RocolaOsCnRegla r = new RocolaOsCnRegla(); Mide(r, 0, 6, 9, 13, 0); Mide(r, 1, 6, 9, 13, 0);
            long guardia = 0; cambios = 0; int n = r.Nivel(); long alto = 0, malo = 0, total = 8 * 3600;
            for (long t = 0; t < total; t += 20)
            {
                int s = !musica && t / 300 % 2 == 0 ? 0 : 1;   // (con musica seguida la pared nunca se queda quieta: solo se puede probar en el reposo)
                if (t % 100 == 0 && r.PuedeSubir(s, t, 1200)) r.Subida(s, cuesta(t, r.Nivel() + 1), t);
                if (t - guardia >= (r.Malas > 0 ? 120 : 600)) { r.Guardia(cuesta(t, r.Nivel()), t, 1200); guardia = t; }
                if (r.Nivel() != n) { cambios++; n = r.Nivel(); }
                if (n == 2) alto += 20;
                if (cuesta(t, n) > 33.3f) malo += 20;
            }
            arriba = alto / (double)total; fin = n; bajo30 = malo;
        }
        private static readonly float[] sana = { 6, 9, 13 };
        private static void Noche()
        {
            Vive((t, n) => sana[n], out int c, out double a, out int f, out double m);
            Ve(c == 0 && f == 2, "una noche normal: ni un cambio");
            Vive((t, n) => sana[n] * (t >= 7200 && t < 7260 ? 1.6f : 1f), out c, out a, out f, out m);
            Ve(c == 0 && f == 2, "un tropiezo de un minuto: ni un cambio (antes, ligero o medio toda la noche)");
            Vive((t, n) => sana[n] * (t >= 7200 && t < 9000 ? 1.6f : 1f), out c, out a, out f, out m);
            Ve(c == 2 && f == 2 && a > .85, "media hora pesada: baja, vuelve a subir y ya (" + c + " cambios, en alto el " + (a * 100).ToString("0") + " % de la noche)");
            Vive((t, n) => sana[n] * (t >= 7200 && t < 9000 ? 1.6f : 1f), out c, out a, out f, out m, true);
            Ve(c == 2 && f == 2 && a > .85, "lo mismo con musica seguida toda la noche (solo reposo): tambien vuelve a subir (" + c + " cambios, en alto el " + (a * 100).ToString("0") + " %)");
            Vive((t, n) => sana[n] * (t >= 7200 ? 1.6f : 1f), out c, out a, out f, out m);
            Ve(c == 1 && f == 1, "pesada el resto de la noche: baja una vez y se queda (" + c + " cambio)");
            Vive((t, n) => sana[n] * (t / 1800 % 2 == 1 ? 1.6f : 1f), out c, out a, out f, out m);
            Ve(c <= 8, "media hora pesada si y media no, 8 horas: " + c + " cambios, no a cada rato");
            Vive((t, n) => sana[n] * (t >= 7260 ? 2.8f : 1f), out c, out a, out f, out m);
            Ve(f == 0 && c == 2 && m <= 620, "si el alto se cae de 30 cuadros, baja en la primera mirada (a los " + m + " s), luego al ligero, y ahi se queda");
        }
    }
}
