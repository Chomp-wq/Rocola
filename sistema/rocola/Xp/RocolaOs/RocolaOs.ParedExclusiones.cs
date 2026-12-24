// LO QUE NO VA EN LA PARED DE DISCOS (Rocola OS, la pared con el catalogo; peticion del dueno del 27-11-2026, al devolver la pared de Spotify:
// «musica de peliculas [bandas sonoras], de videojuegos y cosas de ese tipo (tambien musicales, infantiles, karaoke, para dormir o meditar, y
// discos sin portada) NO van en la pared de discos; solo se encuentran con el buscador»). Los discos del catalogo se MARCAN con letras:
//   s  cine y series (bandas sonoras, «Original Motion Picture Soundtrack», OST, BSO, score)
//   j  videojuegos
//   m  musicales y teatro (reparto original, Broadway)
//   k  karaoke y pistas para cantar
//   i  infantil
//   d  para dormir, meditar o relajarse (ruido blanco, lluvia, yoga, nanas...)
//   h  hablado (comedia, audiolibros...)
// y un disco marcado, o de un artista de esos generos, o sin portada, NO entra en la pared (el buscador no cambia: ahi se encuentra todo).
//
// LAS MARCAS salen de DOS sitios que dicen lo mismo:
//   1. el catalogo nuevo (sistema/catalogo/arma_catalogo.py, columna 7 de cada «D»: sus tipos secundarios de MusicBrainz y estas mismas
//      palabras del nombre del disco o del artista y el genero del artista); un rocola-xp VIEJO ignora esa columna;
//   2. aqui, por LAS PALABRAS DEL NOMBRE y el genero del artista, tambien con el catalogo YA PUBLICADO (sin la columna).
// Las tablas de palabras son las mismas de arma_catalogo.py (MARCAS_PALABRAS): si cambia una, cambia la otra (la escena «exclusiones» y
// sistema/catalogo/prueba/comprueba.py comparan las dos con el mismo archivo, exclusiones.tsv).
// Las frases van ya normalizadas (minusculas, sin acentos, sin signos: la Normaliza de XP) y valen como palabras enteras: «ost» no marca «lost».
// (27-11-2026, revision) Las palabras sueltas ambiguas no valen en cualquier parte (ver PalabrasDisco) y un ARTISTA solo se marca por su nombre entero
// o casi (PalabrasArtista): «The Soundtrack of Our Lives», «Lullaby for the Working Class» o el «Binaural» de Pearl Jam ya no se quedan fuera.
using System;
using System.Collections.Generic;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsPgExclusiones
    {
        internal const string Letras = "sjmkidh";

        // (marca, frases) de un NOMBRE DE DISCO. (27-11-2026, revision) Solo frases que dicen la cosa por si solas: las palabras sueltas ambiguas
        // («soundtrack», «ost», «lullaby», «yoga», «meditation», «binaural», «relaxation», «mindfulness», «asmr»...) NO valen en cualquier parte
        // (el disco «Binaural» de Pearl Jam, «Lullaby for the Working Class», «Songs from the Game» son discos normales): las de cine («soundtrack»,
        // «ost», «bso») valen si son TODO el nombre o van entre parentesis o corchetes o solas tras un guion o dos puntos (AmbiguasS, abajo)
        private static readonly KeyValuePair<char, string[]>[] PalabrasDisco =
        {
            new KeyValuePair<char, string[]>('s', new[] { "original soundtrack", "official soundtrack", "soundtrack album", "soundtrack from", "soundtrack to", "film soundtrack",
                "movie soundtrack", "tv soundtrack", "television soundtrack", "series soundtrack", "game soundtrack", "game ost", "banda sonora", "bandas sonoras",
                "original score", "film score", "game score", "motion picture soundtrack", "music from the motion picture", "original motion picture", "motion picture score",
                "from the motion picture", "music from the film", "music from the movie", "music from the original", "inspired by the film", "inspired by the motion picture",
                "from the netflix", "original television", "music from the tv", "music from the series", "original series",
                "musica de la pelicula", "musica original de la pelicula", "banda sonora original" }),
            new KeyValuePair<char, string[]>('j', new[] { "video game", "video games", "videogame", "videogames", "videojuego", "videojuegos", "game soundtrack", "game ost",
                "game score", "music from the game", "game music" }),
            new KeyValuePair<char, string[]>('m', new[] { "original cast", "cast recording", "cast album", "broadway cast", "original broadway", "original london cast",
                "studio cast", "musical soundtrack", "the musical", "a new musical", "original off broadway", "highlights from the musical" }),
            new KeyValuePair<char, string[]>('k', new[] { "karaoke", "backing track", "backing tracks", "sing along", "singalong" }),
            new KeyValuePair<char, string[]>('i', new[] { "nursery rhymes", "nursery rhyme", "canciones infantiles", "cancion infantil", "para ninos", "for kids", "kids songs",
                "children s songs", "children s music", "songs for children", "baby songs", "musica infantil", "cantos infantiles", "kidz bop" }),
            new KeyValuePair<char, string[]>('d', new[] { "sleep music", "music for sleep", "music for sleeping", "deep sleep", "sleep sounds", "sleep aid", "sleeping music",
                "sleep meditation", "meditation music", "music for meditation", "guided meditation", "meditacion guiada", "musica para meditar", "para meditar", "para dormir",
                "relaxing music", "relaxation music", "music for relaxation", "musica relajante", "sonidos relajantes", "relajacion y meditacion", "white noise", "ruido blanco",
                "rain sounds", "nature sounds", "sounds of nature", "sonidos de la naturaleza", "ocean waves", "binaural beats", "binaural sleep", "mindfulness meditation",
                "mindfulness music", "yoga music", "music for yoga", "musica para yoga", "yoga and meditation", "lullaby music", "baby lullabies", "lullabies for babies",
                "lullabies for kids", "lullaby renditions", "canciones de cuna", "baby sleep", "spa music", "healing music", "asmr sounds" }),
        };
        // (30-11-2026, rendimiento) las mismas frases ya acolchadas con espacios (« frase »), una sola vez: antes se armaban 150 cadenas por disco
        private static string[][] Acolcha(KeyValuePair<char, string[]>[] tabla)
        {
            string[][] r = new string[tabla.Length][];
            for (int i = 0; i < tabla.Length; i++) { r[i] = new string[tabla[i].Value.Length]; for (int j = 0; j < r[i].Length; j++) r[i][j] = " " + tabla[i].Value[j] + " "; }
            return r;
        }
        private static readonly string[][] PalabrasDiscoPad = Acolcha(PalabrasDisco);
        // las palabras de cine que NO valen sueltas en cualquier parte del nombre del disco (ver arriba)
        private static readonly string[] AmbiguasS = { "soundtrack", "soundtracks", "ost", "o s t", "bso" };
        private static readonly string[] AmbiguasSPad = { " soundtrack ", " soundtracks ", " ost ", " o s t ", " bso " };   // (30-11-2026, rendimiento) acolchadas una vez
        private static readonly string[] SeparadoresCine = { " - ", " \u2013 ", " \u2014 ", ": " };
        // (30-11-2026, rendimiento) ¿la letra ya esta en las marcas? (antes marcas.ToString().IndexOf(...) por cada tabla y cada disco)
        private static bool Tiene(StringBuilder marcas, char c) { for (int i = 0; i < marcas.Length; i++) if (marcas[i] == c) return true; return false; }
        // NOMBRES DE ARTISTA (27-11-2026, revision: nunca una palabra suelta DENTRO de un nombre; «The Soundtrack of Our Lives» es un grupo de rock): el
        // nombre entero (sin «the» delante) es una de estas frases, o una de ellas seguida solo de palabras de relleno («Karaoke Band», «Sleep Music
        // Academy»); los canales infantiles de marca valen con lo que sigan («Kidz Bop Kids», «Baby Einstein Music Box Orchestra»)
        private static readonly KeyValuePair<char, string[]>[] PalabrasArtista =
        {
            new KeyValuePair<char, string[]>('s', new[] { "soundtrack", "soundtracks", "ost", "original cast", "film score", "original soundtrack", "movie soundtrack", "tv soundtrack" }),
            new KeyValuePair<char, string[]>('k', new[] { "karaoke", "backing tracks", "sing along", "karaoke version", "karaoke hits" }),
            new KeyValuePair<char, string[]>('i', new[] { "nursery rhymes", "kids songs", "children s songs" }),
            new KeyValuePair<char, string[]>('d', new[] { "sleep music", "white noise", "rain sounds", "nature sounds", "meditation music", "relaxing music", "relaxation music", "yoga music", "lullaby", "lullabies" }),
        };
        private static readonly string[] MarcasInfantiles = { "cocomelon", "pinkfong", "baby shark", "super simple songs", "little baby bum", "baby einstein", "kidz bop" };
        private static readonly HashSet<string> Relleno = new HashSet<string>(StringComparer.Ordinal)
        {
            "band", "kids", "hits", "version", "tracks", "studio", "channel", "academy", "music", "collective", "club", "group", "orchestra", "zone", "therapy", "kingdom", "baby", "babies", "sounds",
        };

        // el genero de XP del artista que lo saca de la pared entero (todos sus discos del catalogo)
        internal static char MarcaDeGenero(string genero)
        {
            switch (genero)
            {
                case "Soundtrack": return 's';
                case "Karaoke": return 'k';
                case "Infantil": return 'i';
                case "Hablado": return 'h';
                default: return '\0';
            }
        }

        private static string Pad(string s)
        {
            string n = MotorBusqueda.Normaliza(s ?? "");
            return n.Length == 0 ? "" : " " + n + " ";
        }
        private static void Busca(string padded, KeyValuePair<char, string[]>[] tabla, string[][] tablaPad, StringBuilder marcas)
        {
            if (padded.Length == 0) return;
            for (int t = 0; t < tabla.Length; t++)
            {
                char marca = tabla[t].Key;
                if (Tiene(marcas, marca)) continue;
                string[] fs = tablaPad[t];
                for (int j = 0; j < fs.Length; j++)
                    if (padded.IndexOf(fs[j], StringComparison.Ordinal) >= 0) { marcas.Append(marca); break; }
            }
        }
        private static bool EsAmbiguaS(string tramoNormalizado) { foreach (string w in AmbiguasS) if (tramoNormalizado == w) return true; return false; }
        private static bool ContieneAmbiguaS(string padded) { foreach (string w in AmbiguasSPad) if (padded.IndexOf(w, StringComparison.Ordinal) >= 0) return true; return false; }
        private static readonly char[] Aperturas = { '(', '[', '{' }, Cierres = { ')', ']', '}' };
        // «soundtrack», «ost», «bso» en un disco: solo si es TODO el nombre, va entre parentesis o corchetes, o es lo unico tras « - » o «: » («Bad (OST)», «Bad - OST»)
        // (5-12-2026) normalizado: MotorBusqueda.Normaliza(disco), si ya se tiene (null: se calcula aqui)
        private static bool CineSuelta(string disco, string normalizado = null)
        {
            if (string.IsNullOrEmpty(disco)) return false;
            if (EsAmbiguaS(normalizado ?? MotorBusqueda.Normaliza(disco))) return true;
            // (30-11-2026, rendimiento) lo de dentro de cada ( ), [ ] o { } SIN la Regex «[\(\[\{]([^\)\]\}]*)[\)\]\}]»: de una apertura al PRIMER cierre de cualquier clase
            // que le sigue (lo de en medio puede traer aperturas, no cierres); la siguiente busqueda empieza tras ese cierre; sin cierre no hay mas coincidencias. Los mismos
            // tramos y en el mismo orden que Matches.
            int pos = 0;
            while (pos < disco.Length)
            {
                int i = disco.IndexOfAny(Aperturas, pos);
                if (i < 0) break;
                int j = disco.IndexOfAny(Cierres, i + 1);
                if (j < 0) break;
                if (ContieneAmbiguaS(Pad(disco.Substring(i + 1, j - i - 1)))) return true;
                pos = j + 1;
            }
            foreach (string sep in SeparadoresCine)
            {
                int p = disco.LastIndexOf(sep, StringComparison.Ordinal);
                if (p >= 0 && EsAmbiguaS(MotorBusqueda.Normaliza(disco.Substring(p + sep.Length)))) return true;
            }
            return false;
        }
        // (la 60) n empieza con la frase f y un espacio, sin juntarlos en otra cadena (al leer cada artista de una letra se preguntaba por todas las frases: 14 MB por letra)
        internal static bool Empieza(string n, string f) { return n.Length > f.Length && n[f.Length] == ' ' && n.StartsWith(f, StringComparison.Ordinal); }
        // un NOMBRE DE ARTISTA entero (ver PalabrasArtista): sus marcas
        private static void BuscaArtista(string artista, StringBuilder marcas)
        {
            string n = MotorBusqueda.Normaliza(artista ?? "");
            if (n.StartsWith("the ", StringComparison.Ordinal)) n = n.Substring(4);
            if (n.Length == 0) return;
            foreach (KeyValuePair<char, string[]> m in PalabrasArtista)
            {
                if (Tiene(marcas, m.Key)) continue;
                foreach (string f in m.Value)
                {
                    if (n == f) { marcas.Append(m.Key); break; }
                    if (Empieza(n, f))
                    {
                        bool todo = true;
                        foreach (string w in n.Substring(f.Length + 1).Split(' ')) if (!Relleno.Contains(w)) { todo = false; break; }
                        if (todo) { marcas.Append(m.Key); break; }
                    }
                }
            }
            if (!Tiene(marcas, 'i'))
                foreach (string b in MarcasInfantiles) if (n == b || Empieza(n, b)) { marcas.Append('i'); break; }
        }

        // LAS MARCAS de un disco del catalogo por lo que se sabe sin la columna del archivo: las palabras de su nombre, las del nombre de su
        // artista y el genero del artista. Letras sin repetir, en el orden de Letras; "" si ninguna.
        internal static string Marcas(string disco, string artista, string generoArtista)
        {
            StringBuilder sb = new StringBuilder(2);
            DelDisco(disco, MotorBusqueda.Normaliza(disco ?? ""), sb);
            BuscaArtista(artista, sb);
            char g = MarcaDeGenero(generoArtista);
            if (g != '\0' && !Tiene(sb, g)) sb.Append(g);
            return Ordena(sb.ToString());
        }
        // (5-12-2026, encargo de la 51: pasar deprisa de letra con 500 paginas por letra) LAS MARCAS DE UN DISCO DEL CATALOGO AL LEER SU LETRA: lo mismo que
        // Marcas(disco, null, null) (sin artista ni genero: los del artista van aparte, en MarcasArtista), pero sin pedir memoria cuando no hay nada que
        // marcar (casi siempre): antes, por cada disco, un StringBuilder, dos veces Normaliza, el nombre acolchado y ~150 busquedas de frases.
        internal static string MarcasDisco(string disco)
        {
            if (string.IsNullOrEmpty(disco)) return "";
            if (disco.Length <= 256)
            {
                // (casi todos los nombres son ASCII: el filtro sin hacer la cadena normalizada)
                Span<char> buf = stackalloc char[disco.Length];
                int k = NormalizaAscii(disco, buf);
                if (k >= 0 && !PuedeMarcar(disco, buf.Slice(0, k))) return "";
            }
            string n = MotorBusqueda.Normaliza(disco);
            if (!PuedeMarcar(disco, n)) return "";
            StringBuilder sb = new StringBuilder(2);
            DelDisco(disco, n, sb);
            return Ordena(sb.ToString());
        }
        // MotorBusqueda.Normaliza de un nombre SOLO ASCII, en un bufer y sin pedir memoria: la misma cuenta (las mayusculas a minusculas, el apostrofo fuera, lo
        // que no es letra ni cifra separa palabras con UN espacio, sin espacios al principio ni al final); -1 si trae algo que no es ASCII (entonces, Normaliza)
        private static int NormalizaAscii(string s, Span<char> dst)
        {
            int n = 0; bool espacio = false;
            foreach (char c0 in s)
            {
                char c = c0;
                if (c > 127) return -1;
                if (c >= 'A' && c <= 'Z') c = (char)(c + ('a' - 'A'));
                if (c == '\'') continue;
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) { if (espacio && n > 0) dst[n++] = ' '; dst[n++] = c; espacio = false; }
                else espacio = true;
            }
            return n;
        }
        // (pruebas: --prueba-pared-armado) lo mismo SIN EL FILTRO, como se hacia hasta el 5-12-2026 (Marcas(disco, null, null) de antes)
        internal static string MarcasSinFiltro(string disco)
        {
            StringBuilder sb = new StringBuilder(2);
            Busca(Pad(disco), PalabrasDisco, PalabrasDiscoPad, sb);
            if (!Tiene(sb, 's') && CineSuelta(disco)) sb.Append('s');
            return Ordena(sb.ToString());
        }
        // lo del nombre del disco (las frases de PalabrasDisco y la de cine suelta); n = MotorBusqueda.Normaliza(disco ?? "")
        private static void DelDisco(string disco, string n, StringBuilder sb)
        {
            if (n.Length > 0 && TienePrimera(n.AsSpan())) Busca(" " + n + " ", PalabrasDisco, PalabrasDiscoPad, sb);   // (= Busca(Pad(disco)): sin una primera palabra de frase no hay frase)
            if (!Tiene(sb, 's') && CineSuelta(disco, n)) sb.Append('s');
        }
        // EL FILTRO, SIN PEDIR MEMORIA: una frase « p1 p2 … » de PalabrasDisco solo puede estar en « n » si su primera palabra p1 es UNA PALABRA de n (va
        // entre dos espacios del nombre acolchado y no lleva espacios); y la de cine suelta, solo si el nombre lleva un parentesis, corchete o llave
        // (lo de dentro), uno de los SeparadoresCine (lo de despues) o es entero una de AmbiguasS
        private static bool PuedeMarcar(string disco, ReadOnlySpan<char> n)
        {
            if (n.Length == 0) return false;   // (Busca no mira un nombre vacio y CineSuelta da false: Normaliza de algo con letras o cifras nunca es vacia)
            if (TienePrimera(n)) return true;
            foreach (string w in AmbiguasS) if (n.SequenceEqual(w.AsSpan())) return true;   // (EsAmbiguaS)
            if (disco.IndexOfAny(Aperturas) >= 0) return true;
            foreach (string sep in SeparadoresCine) if (disco.IndexOf(sep, StringComparison.Ordinal) >= 0) return true;
            return false;
        }
        private static readonly HashSet<string> Primeras = PrimerasDe(PalabrasDiscoPad);
        private static readonly HashSet<string>.AlternateLookup<ReadOnlySpan<char>> PrimerasSpan = Primeras.GetAlternateLookup<ReadOnlySpan<char>>();
        // la primera palabra de cada frase acolchada; null si alguna no tiene la forma « palabra … » (entonces no se filtra: siempre se busca)
        private static HashSet<string> PrimerasDe(string[][] tablaPad)
        {
            HashSet<string> r = new HashSet<string>(StringComparer.Ordinal);
            foreach (string[] fs in tablaPad)
                foreach (string f in fs)
                {
                    int j = f.IndexOf(' ', 1);
                    if (f.Length < 3 || f[0] != ' ' || f[f.Length - 1] != ' ' || j <= 1) return new HashSet<string>(StringComparer.Ordinal) { "" };
                    r.Add(f.Substring(1, j - 1));
                }
            return r;
        }
        // ¿alguna palabra de n (sin acentos ni signos, palabras separadas por un espacio) es la primera de una frase?
        private static bool TienePrimera(ReadOnlySpan<char> s)
        {
            if (Primeras.Contains("")) return true;   // (una frase rara: sin filtro)
            int i = 0;
            while (i < s.Length)
            {
                int j = s.Slice(i).IndexOf(' ');
                int fin = j < 0 ? s.Length : i + j;
                if (fin > i && PrimerasSpan.Contains(s.Slice(i, fin - i))) return true;
                i = fin + 1;
            }
            return false;
        }
        // lo mismo para el ARTISTA entero (su nombre y su genero): si da algo, ninguno de sus discos va
        internal static string MarcasArtista(string artista, string generoArtista)
        {
            StringBuilder sb = new StringBuilder(2);
            BuscaArtista(artista, sb);
            char g = MarcaDeGenero(generoArtista);
            if (g != '\0' && !Tiene(sb, g)) sb.Append(g);
            return Ordena(sb.ToString());
        }
        // junta las del archivo (columna 7) con las de aqui: sin repetir y en orden; solo letras conocidas
        internal static string Junta(string delArchivo, string deAqui)
        {
            StringBuilder sb = new StringBuilder(4);
            foreach (string s in new[] { delArchivo ?? "", deAqui ?? "" })
                foreach (char c in s) if (Letras.IndexOf(c) >= 0 && !Tiene(sb, c)) sb.Append(c);
            return Ordena(sb.ToString());
        }
        private static string Ordena(string s)
        {
            if (s.Length < 2) return s;
            StringBuilder o = new StringBuilder(s.Length);
            foreach (char c in Letras) if (s.IndexOf(c) >= 0) o.Append(c);
            return o.ToString();
        }
    }
}
