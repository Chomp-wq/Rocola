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
            r.Guardia(19, 200, 1200); Ve(r.Nivel() == 0, "guardia: 19 baja a ligero");
            r.Guardia(28, 300, 1200); Ve(r.Nivel() == 0 && r.Fallos[0] == 0, "guardia: el ligero entre 30 y 60 se queda");
            r.Guardia(45, 400, 1200); r.Guardia(45, 500, 1200); Ve(r.Nivel() == 0, "guardia: menos de 30 en un solo rato no cambia el estilo");
            r.Guardia(45, 2000, 1200); Ve(r.Nivel() == -1, "guardia: menos de 30 sostenido: el anterior");
            r.Guardia(5, 9000, 1200); Ve(r.Nivel() == -1, "y la guardia nunca sube");
            string t = r.Texto("1280x1024"); RocolaOsCnRegla o = new RocolaOsCnRegla(); o.Lee(t, "1280x1024"); Ve(o.Nivel() == -1 && o.Texto("1280x1024") == t, "se guarda y se lee igual: " + t);
            o.Lee(t, "1024x768"); Ve(o.Nivel() == 0, "en otra pantalla se mide de nuevo");
            o.Lee("v1 1280x1024 -1 -1 0 0.002", "1280x1024"); Ve(o.Nivel() == 0, "lo medido con la regla de antes no vale");
            Console.WriteLine("cn-regla: " + buenas + " bien, " + malas + " mal");
            return malas == 0 ? 0 : 1;
        }
    }
}
