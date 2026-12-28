// LOS GENEROS QUE SE CONFUNDIAN (revision del 28-12-2026). GenreLabel (Codigo/Form1.Fondo.cs) busca pedacitos de palabra en orden, y cuatro etiquetas muy comunes
// caian antes en otra: «Classic Rock» (el genero 1 de los MP3) en Clasica, «Worship» en Hip-Hop por el «hip» de adentro, «Dubstep» en Reggae por el «dub» y «Banda
// sonora» en Regional por «banda». Aqui se cambian por la palabra que esa misma tabla ya entiende. Lo demas pasa tal cual (el mismo texto, sin pedir memoria).
using System;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly string[,] RocolaOsGeneroDice = {
            { "classic rock", "rock" }, { "classic-rock", "rock" }, { "rock clasico", "rock" }, { "rock cl\u00e1sico", "rock" },
            { "worship", "gospel" }, { "dubstep", "electro" }, { "banda sonora", "soundtrack" }, { "bandas sonoras", "soundtrack" },
        };
        // g: ya en minusculas
        internal static string RocolaOsGeneroFalsos(string g)
        {
            if (!RocolaOs.Activo) return g;
            for (int i = 0; i < RocolaOsGeneroDice.GetLength(0); i++)
                if (g.Contains(RocolaOsGeneroDice[i, 0], StringComparison.Ordinal)) g = g.Replace(RocolaOsGeneroDice[i, 0], RocolaOsGeneroDice[i, 1], StringComparison.Ordinal);
            return g;
        }
        // «Musica Disco 2» o «Musica Disco de los 70», y «Disco de los 80»: ahi si es la musica disco. p y f: donde empieza y donde acaba la palabra
        private static readonly string[] RocolaOsDiscoEpoca = { " de los 70", " de los 80", " de los 90", " de los a\u00f1os 70", " de los a\u00f1os 80", " de los setenta", " de los ochenta" };
        private static bool RocolaOsDiscoSiEsGenero(string t, int p, int f)
        {
            if (p >= 7 && (string.CompareOrdinal(t, p - 7, "musica ", 0, 7) == 0 || string.CompareOrdinal(t, p - 7, "m\u00fasica ", 0, 7) == 0) && (p == 7 || !char.IsLetterOrDigit(t[p - 8]))) return true;
            foreach (string e in RocolaOsDiscoEpoca) if (string.CompareOrdinal(t, f, e, 0, e.Length) == 0) return true;
            return false;
        }
        // (Codigo/Form1.Biblioteca.cs, EnNombre) «Exitos - Disco 1», «Disco de Oro»: ahi «disco» es el disco y no la musica disco (el infinito ya no lo creia; la pastilla si).
        // t: ya en minusculas. «Musica Disco», «Disco 80s» o «Disco Hits» siguen siendo Disco
        internal static bool RocolaOsDiscoNoEsGenero(string t, string pal)
        {
            if (pal != "disco" || !RocolaOs.Activo) return false;
            for (int p = t.IndexOf(pal, StringComparison.Ordinal); p >= 0; p = t.IndexOf(pal, p + 1, StringComparison.Ordinal))
            {
                int f = p + pal.Length;
                if ((p > 0 && char.IsLetterOrDigit(t[p - 1])) || (f < t.Length && char.IsLetterOrDigit(t[f]))) continue;    // «discoteca»: esa no es la palabra
                if (RocolaOsDiscoSiEsGenero(t, p, f)) return false;
                while (f < t.Length && !char.IsLetterOrDigit(t[f])) f++;
                int g = f; while (g < t.Length && char.IsLetterOrDigit(t[g])) g++;
                string sigue = t.Substring(f, g - f); int n;
                if (sigue == "de" || sigue == "del" || sigue == "uno" || sigue == "dos" || sigue == "tres" || sigue == "completo" || (sigue.Length <= 2 && int.TryParse(sigue, out n) && n > 0 && n <= 30)) continue;
                return false;
            }
            return true;
        }
    }
}
