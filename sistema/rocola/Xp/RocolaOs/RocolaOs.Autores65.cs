// (la 65) LOS AUTORES: DE JUGUETE. Al juntar gana el archivo de la zona «dat» (la tabla de verdad) con estas mismas firmas. Nombres y titulos ya limpios (MotorBusqueda.Normaliza).
using System;

namespace Rocola
{
    internal static class RocolaOsAutores
    {
        private static readonly string[] Nombres = { "agustin lara", "juan gabriel", "jose alfredo jimenez", "armando manzanero" };
        private static readonly string[][] Obras =
        {
            new[] { "maria bonita", "solamente una vez", "palabras de mujer", "noche de ronda", "granada", "farolito", "mujer", "veracruz", "santa", "arrancame la vida", "aventurera" },
            new[] { "amor eterno", "hasta que te conoci", "querida", "se me olvido otra vez", "costumbres" },
            new[] { "el rey", "si nos dejan", "amanecio en tus brazos", "paloma querida", "ella" },
            new[] { "somos novios", "adoro", "esta tarde vi llover", "contigo aprendi", "no se tu" },
        };
        internal static bool EsAutor(string nombreNormalizado, out int autor) { autor = Array.IndexOf(Nombres, nombreNormalizado); return autor >= 0; }
        internal static string Nombre(int autor) { return autor >= 0 && autor < Nombres.Length ? Nombres[autor] : null; }
        internal static bool Escribio(int autor, string tituloNormalizado) { return autor >= 0 && autor < Obras.Length && Array.IndexOf(Obras[autor], tituloNormalizado) >= 0; }
        internal static int[] De(string tituloNormalizado)
        {
            int[] r = new int[Obras.Length]; int n = 0;
            for (int i = 0; i < Obras.Length; i++) if (Escribio(i, tituloNormalizado)) r[n++] = i;
            Array.Resize(ref r, n); return r;
        }
    }
}
