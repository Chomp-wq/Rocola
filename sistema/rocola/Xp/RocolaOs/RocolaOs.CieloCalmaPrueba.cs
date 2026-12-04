// LA ORDEN DE PRUEBA DE LA CALMA DE LOS EFECTOS (encargo C de la 49; RocolaOs.CieloCalma.cs): las cuentas puras (sin la rocola entera; la calma de
// verdad, con el buscador abierto y sin musica, la mide la bateria Pruebas/RocolaOs/calma/prueba.sh con la rocola fuera de pantalla).
//   rocola-xp --prueba-calma
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsCieloCalmaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-calma", Prueba); }

        private static int malas, buenas;
        private static void Si(string que, bool bien) { Console.WriteLine((bien ? "BIEN  " : "MAL   ") + que); if (bien) buenas++; else malas++; }

        internal static int Prueba(string[] a)
        {
            // la calma que se aplica a un efecto: la de la escena, o 1 si no hay (escena sin poner, NaN, fuera de rango)
            Si("CalmaDe(1) = 1 exacto", RocolaOsCielo.CalmaDe(1f) == 1f);
            Si("CalmaDe(0,35) = 0,35 y CalmaDe(0,6) = 0,6", RocolaOsCielo.CalmaDe(0.35f) == 0.35f && RocolaOsCielo.CalmaDe(0.6f) == 0.6f);
            Si("CalmaDe(0) = 1 (una escena sin poner no apaga nada)", RocolaOsCielo.CalmaDe(0f) == 1f);
            Si("CalmaDe(NaN) = 1 y CalmaDe(3) = 1", RocolaOsCielo.CalmaDe(float.NaN) == 1f && RocolaOsCielo.CalmaDe(3f) == 1f);
            // la de los cuerpos (el disco del sol y de la luna): 1 exacto sin calma, 0,74 con la calma entera, sin bajar nunca de 0,6
            Si("CuerpoDe(1) = 1 exacto (nadie elige: el disco sale como antes)", RocolaOsCielo.CuerpoDe(1f) == 1f);
            float c35 = RocolaOsCielo.CuerpoDe(0.35f);
            Si("CuerpoDe(0,35) = " + c35.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " (0,6 + 0,4 x 0,35 = 0,74: el disco sigue viendose)", Math.Abs(c35 - 0.74f) < 1e-6f);
            bool mono = true; float ant = 0f;
            for (float c = 0.35f; c <= 1.0001f; c += 0.01f) { float v = RocolaOsCielo.CuerpoDe(c); if (v < ant - 1e-6f || v < 0.6f || v > 1f) mono = false; ant = v; }
            Si("CuerpoDe sube sin saltos de 0,35 a 1 y nunca baja de 0,6", mono);
            // la curva de la calma (la que ya habia): 1 -> 0,35 en 0,4 s y 0,35 -> 1 en 3 s; los efectos la reciben tal cual
            double paso = 1; float v0 = 1f;
            for (int i = 0; i < 40; i++) v0 = RocolaOsCielo.PasoCalma(ref paso, true, 0.01);
            Si("la calma baja a 0,35 en 0,4 s (" + v0.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + ")", Math.Abs(v0 - 0.35f) < 1e-4f);
            for (int i = 0; i < 300; i++) v0 = RocolaOsCielo.PasoCalma(ref paso, false, 0.01);
            Si("y vuelve a 1 en 3 s (" + v0.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + ")", Math.Abs(v0 - 1f) < 1e-4f);
            // sin el cielo vivo (ninguna foto) la calma de XP NO cuenta «eligiendo»: XP tal cual
            Si("sin foto del cielo, CalmaXpVale = false (la calma de XP es la de XP)", !RocolaOsCielo.CalmaXpVale);
            Si("sin foto, RocolaOsDimEstrella devuelve lo mismo que le dan (0,45 -> 0,45, 1 -> 1)", Form1.RocolaOsDimEstrella(0.45f) == 0.45f && Form1.RocolaOsDimEstrella(1f) == 1f);
            Console.WriteLine("calma: " + buenas + " bien, " + malas + " mal");
            return malas == 0 ? 0 : 1;
        }
    }
}
