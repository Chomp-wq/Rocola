// EL INVITADO NO ES EL TITULO (25-12-2026; el dueno lo mando en una foto de su pantalla). XP saca artista y titulo del nombre del archivo, partiendolo en el
// PRIMER guion. En «12 - Despues De Ti Quien - (Feat. Cristian Castro).mp3» eso deja de artista «Despues De Ti Quien» y de titulo «(Feat. Cristian Castro)». Si lo
// de la derecha es solo el invitado, lo de la izquierda es el titulo; el artista sale de la carpeta, como en las que no traen artista. Solo con «feat.», «ft.» o
// «featuring»: «Radiohead - (Nice Dream)» se queda igual. No abre el archivo ni pide memoria en las demas. Prueba: --prueba-nombre-invitado.
using System;
namespace Rocola
{
    public partial class Form1
    {
        // ¿«(Feat. X)», «[ft. X]», «feat. X» y nada mas?
        internal static bool RocolaOsSoloInvitado(string s)
        {
            if (!RocolaOs.Activo || string.IsNullOrEmpty(s)) return false;
            int i = s[0] == '(' || s[0] == '[' ? 1 : 0;
            if (i == 1) { int c = s.IndexOf(s[0] == '(' ? ')' : ']'); if (c > 0 && c < s.Length - 1) return false; }   // «(feat. X) Titulo» si trae titulo
            while (i < s.Length && s[i] == ' ') i++;
            if (i >= s.Length || (s[i] | 32) != 'f') return false;   // (casi todas acaban aqui: son mas de cien mil)
            if (s.IndexOf(" - ", StringComparison.Ordinal) >= 0) return false;   // («Ft X - Tema»: trae la cancion detras; la izquierda es el artista)
            foreach (string p in RocolaOsInvitadoAntes) if (string.Compare(s, i, p, 0, p.Length, StringComparison.OrdinalIgnoreCase) == 0) return s.Length > i + p.Length;
            return false;
        }
        private static readonly string[] RocolaOsInvitadoAntes = { "feat.", "feat ", "ft.", "ft ", "featuring " };

        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void RocolaOsNombreInvitadoRegistra() { RocolaOsOrdenes.Si("--prueba-nombre-invitado", a => RocolaOsNombreInvitadoPrueba()); }
        internal static int RocolaOsNombreInvitadoPrueba()
        {
            int bien = 0, mal = 0;
            Action<string, string, string> si = (archivo, artista, titulo) =>
            {
                Track t = Track.FromFile("/m/José Feliciano - Exitos/" + archivo + ".mp3"); bool ok = t.Artist == artista && t.Title == titulo;
                if (ok) bien++; else mal++;
                Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "«" + archivo + "»" + (ok ? "" : " dio artista «" + t.Artist + "» y titulo «" + t.Title + "»"));
            };
            string jf = "José Feliciano";
            si("12 - Despues De Ti Quien - (Feat. Cristian Castro)", jf, "12 - Despues De Ti Quien (Feat. Cristian Castro)");
            si("Despues De Ti Quien - (Feat. Cristian Castro)", jf, "Despues De Ti Quien (Feat. Cristian Castro)");
            si("Despues De Ti Quien - [ft. Cristian Castro]", jf, "Despues De Ti Quien [ft. Cristian Castro]");
            si("Despues De Ti Quien - Featuring Cristian Castro", jf, "Despues De Ti Quien Featuring Cristian Castro");
            // y las demas, como siempre
            si("12 - Que Sera", jf, "12 - Que Sera");
            si("Que Sera", jf, "Que Sera");
            si("12 - Otro Artista - Otro Titulo", "Otro Artista", "Otro Titulo");
            si("Otro Artista - Otro Titulo (feat. Alguien)", "Otro Artista", "Otro Titulo (feat. Alguien)");
            si("Otro Artista - Otro Titulo - (feat. Alguien)", "Otro Artista", "Otro Titulo - (feat. Alguien)");
            si("Radiohead - (Nice Dream)", "Radiohead", "(Nice Dream)");
            si("Otro Artista - (feat. Alguien) Otro Titulo", "Otro Artista", "(feat. Alguien) Otro Titulo");
            si("Otro Artista - Feather", "Otro Artista", "Feather");
            si("Otro Artista - Feat", "Otro Artista", "Feat");
            // con la cancion detras del invitado, el artista es el de la izquierda (como en la 62)
            si("Daddy Yankee - Ft Snow - Con Calma", "Daddy Yankee", "Ft Snow - Con Calma");
            si("Pitbull - feat. Chris Brown - Fun", "Pitbull", "feat. Chris Brown - Fun");
            Console.WriteLine(mal == 0 ? "TODO BIEN" : mal + " MAL"); return mal == 0 ? 0 : 1;
        }
    }
}
