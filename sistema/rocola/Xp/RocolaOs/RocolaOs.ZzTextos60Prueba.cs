// `rocola-xp --prueba-textos60 [BIBLIOTECA.txt]` (la 60): los normalizadores y las marcas de los titulos, que ya no piden memoria de paso (RocolaOsTexto.Prestado,
// MarcasSueltas, InfCarpeta), contra los de antes, copiados aqui abajo: FormaD, MotorBusqueda.Normaliza, RocolaOsCalidad.Normaliza, MarcasDe, TituloBase, el genero
// por el nombre de la carpeta y las frases de un artista (RocolaOsPgExclusiones.Empieza). Con textos inventados (marcas, acentos, simbolos, emojis, surrogates rotos) y, con un archivo, cada uno de sus renglones. Dice lo que
// tarda y lo que pide cada uno.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        private static class Antes60
        {
            internal static string Motor(string text)
            {
                if (string.IsNullOrEmpty(text)) return "";
                bool simple = true, ascii = true;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (c > 127) ascii = false;
                    if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || (c == ' ' && i > 0 && i + 1 < text.Length && text[i - 1] != ' '))) simple = false;
                }
                if (simple) return text;
                string decomposed = text;
                if (!ascii) { decomposed = text.ToLowerInvariant(); try { decomposed = UnicodeXp.FormaD(decomposed); } catch (ArgumentException) { } }
                StringBuilder result = new StringBuilder(decomposed.Length); bool space = false;
                for (int i = 0; i < decomposed.Length; i++)
                {
                    char c = decomposed[i];
                    if (c >= 'A' && c <= 'Z') c = (char)(c + ('a' - 'A'));
                    if (c > 127 && CharUnicodeInfo.GetUnicodeCategory(decomposed, i) == UnicodeCategory.NonSpacingMark) continue;
                    if (c == '\'' || c == '\u2019' || c == '\u2018' || c == '\u02bc') continue;
                    if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || (c > 127 && char.IsLetterOrDigit(decomposed, i)))
                    {
                        if (space && result.Length > 0) result.Append(' ');
                        result.Append(c);
                        if (char.IsHighSurrogate(c) && i + 1 < decomposed.Length && char.IsLowSurrogate(decomposed[i + 1])) result.Append(decomposed[++i]);
                        space = false;
                    }
                    else space = true;
                }
                return result.ToString();
            }
            internal static string Calidad(string s)
            {
                if (string.IsNullOrEmpty(s)) return "";
                string d; try { d = UnicodeXp.FormaD(s); } catch { d = s; }
                StringBuilder b = new StringBuilder(d.Length); bool esp = true;
                foreach (char ch in d)
                {
                    if (ch >= '̀' && ch <= 'ͯ') continue;
                    if (char.IsLetterOrDigit(ch)) { b.Append(char.ToLowerInvariant(ch)); esp = false; }
                    else if (!esp) { b.Append(' '); esp = true; }
                }
                return b.ToString().Trim();
            }
            private static readonly string[][] Marcas = {
                new[] { "vivo", "en vivo", "live", "en directo", "directo", "en concierto", "concierto" }, new[] { "mezcla", "remix", "rmx", "mix", "extended", "extendida", "club mix" },
                new[] { "acustica", "acustico", "acoustic", "unplugged", "desenchufado" }, new[] { "karaoke" }, new[] { "instrumental" }, new[] { "demo" }, new[] { "cover" },
                new[] { "acapella", "a capella", "a cappella", "acappella" }, new[] { "regrabada", "regrabado", "re recorded", "rerecorded", "re grabada", "taylor s version" },
                new[] { "acelerada", "sped up" }, new[] { "lenta", "slowed" }, new[] { "sinfonica", "sinfonico", "orquesta", "symphonic" },
                new[] { "version banda", "version nortena", "version mariachi", "version salsa", "version cumbia" } };
            internal static readonly string[] Colas = { "remaster", "remasterizado", "remasterizada", "remastered", "version", "edit", "edicion", "mono", "stereo", "estereo",
                "vivo", "live", "directo", "concierto", "mix", "remix", "acustica", "acustico", "acoustic", "unplugged", "karaoke", "instrumental", "demo", "original", "radio", "single", "album" };
            internal static string De(string titulo)
            {
                string t = " " + Calidad(titulo) + " "; List<string> m = new List<string>();
                foreach (string[] g in Marcas)
                    foreach (string w in g)
                        if (t.IndexOf(" " + w + " ", StringComparison.Ordinal) >= 0) { if (!m.Contains(g[0])) m.Add(g[0]); break; }
                m.Sort(StringComparer.Ordinal);
                return string.Join(",", m);
            }
            internal static string Base(string titulo)
            {
                if (string.IsNullOrEmpty(titulo)) return "";
                StringBuilder b = new StringBuilder(titulo.Length); int prof = 0;
                foreach (char ch in titulo)
                {
                    if (ch == '(' || ch == '[') { prof++; continue; }
                    if (ch == ')' || ch == ']') { if (prof > 0) prof--; continue; }
                    if (prof == 0) b.Append(ch);
                }
                string s = b.ToString(); int g = s.IndexOf(" - ", StringComparison.Ordinal);
                if (g > 0)
                {
                    string cola = " " + Calidad(s.Substring(g + 3)) + " "; bool deVersion = false; int anio;
                    foreach (string w in Colas) if (cola.IndexOf(" " + w + " ", StringComparison.Ordinal) >= 0) { deVersion = true; break; }
                    if (!deVersion) foreach (string w in cola.Split(' ')) if (w.Length == 4 && (w.StartsWith("19", StringComparison.Ordinal) || w.StartsWith("20", StringComparison.Ordinal)) && int.TryParse(w, NumberStyles.None, CultureInfo.InvariantCulture, out anio)) { deVersion = true; break; }
                    if (deVersion) s = s.Substring(0, g);
                }
                return Calidad(s);
            }
            // el genero por el nombre de la carpeta (la segunda mitad de RocolaOsInfGeneroXp; sin nada sabido de la cancion, su disco ni su artista)
            internal static string Genero(string carpeta, string disco, string et, string crudo, out string sale)
            {
                string g;
                if (et == null && carpeta != null)
                {
                    string arriba = Path.GetDirectoryName(carpeta);
                    foreach (string texto in new[] { disco, Path.GetFileName(carpeta), Path.GetFileName(arriba ?? "") }) { g = EnNombre(texto); if (g.Length > 0 && g != "Disco") { et = g; break; } }
                }
                if (et == "Regional" && crudo.Length == 0 && carpeta != null)
                {
                    string nombres = carpeta.Replace('/', ' ').Replace('\\', ' ') + " " + disco;
                    if (RocolaOsInfTiene(nombres, RocolaOsInfPalabrasDuro)) crudo = nombres;
                    else if (RocolaOsInfTiene(nombres, RocolaOsInfPalabrasTropical)) { crudo = "cumbia"; et = "Tropical"; }
                }
                sale = crudo; return et;
            }
        }

        private static readonly string[] Trozos60 = { "Amor", "Canción", "NIÑO", "Ñandú", "El", "la", "En Vivo", "Live", "remix", "Club Mix", "(Acústica)", "[Karaoke]", "Instrumental", "- Remasterizado 2015", " - Live at Bellas Artes",
            "(Versión Banda)", "Taylor's Version", "Don’t", "O'Connor", "a cappella", "sped up", "Re-Recorded", "1999", " - 2011", " - Edit", "Banda", "Cumbia", "norteña", "Corridos", "Disco de Oro", "Rock", "Salsa", "  ", "-", "_", "&", ".", "…",
            "日本語", "한국어 노래", "😀", "\uD83D", "\uDE00", "ﬁn", "ß", "İ", "ǅ", "é", "e\u0301", "\u0301", "½", "º", "\t", "\uFFFE", "(", ")", "[", "]", "Orquesta Sinfónica", "Éxitos" };
        internal static int RocolaOsPruebaTextos60(string[] a)
        {
            Random r = new Random(60); List<string> l = new List<string> { null, "" };
            for (int i = 0; i < 300000; i++)
            {
                StringBuilder b = new StringBuilder();
                for (int k = r.Next(1, 7); k > 0; k--) { b.Append(Trozos60[r.Next(Trozos60.Length)]); if (r.Next(5) != 0) b.Append(' '); if (r.Next(12) == 0) b.Append((char)r.Next(32, 0x2000)); }
                l.Add(b.ToString());
            }
            l.Add(new string('ñ', 3000)); l.Add(new string('a', 20000) + " (Live)"); l.Add("Corta - Live");
            int inventados = l.Count;
            if (a.Length > 0) foreach (string x in File.ReadLines(a[0])) { l.Add(x); int k = x.LastIndexOf('/'); if (k >= 0) l.Add(x.Substring(k + 1)); }
            int[] mal = new int[6]; string[] cual = new string[6]; int empiezan = 0;
            Action<int, string, string, string> ve = delegate (int que, string antes, string ahora, string de) { if (!string.Equals(antes, ahora, StringComparison.Ordinal)) { mal[que]++; cual[que] = cual[que] ?? de; } };
            InfIndice ix = new InfIndice(); string c1, c2;
            for (int i = 0; i < l.Count; i++)
            {
                string t = l[i];
                ve(0, Antes60.Motor(t), MotorBusqueda.Normaliza(t), t); ve(1, Antes60.Calidad(t), RocolaOsCalidad.Normaliza(t), t);
                ve(2, Antes60.De(t), RocolaOsCalidad.MarcasDe(t), t); ve(3, Antes60.Base(t), RocolaOsCalidad.TituloBase(t), t);
                string n = MotorBusqueda.Normaliza(t); int esp = n.Length > 0 ? n.IndexOf(' ', r.Next(n.Length)) : -1, corta = esp >= 0 ? esp : r.Next(n.Length + 1);
                foreach (string f in new[] { n, n.Substring(0, corta), "cri cri", "disney" })   // (la frase entera, la que acaba en espacio, y otras)
                { bool antes = n.StartsWith(f + " ", StringComparison.Ordinal), ahora = RocolaOsPgExclusiones.Empieza(n, f); if (antes) empiezan++; ve(5, antes ? "si" : "no", ahora ? "si" : "no", n + " · " + f); }
                string carpeta = i % 50 == 0 ? null : "/m/" + l[(i * 7) % l.Count] + "/" + (t ?? "x"), disco = l[(i * 13) % l.Count], crudo0 = i % 9 == 0 ? "Corridos" : i % 11 == 0 ? "Rock" : null;
                for (int v = 0; v < 2; v++)   // (la segunda vez, de lo guardado)
                {
                    string et = null, cr = ""; if (crudo0 != null) { string g = GenreLabel(crudo0); if (g != "Otros") { et = g; cr = crudo0; } }
                    string e1 = Antes60.Genero(carpeta, disco, et, cr, out c1), e2 = RocolaOsInfGeneroXp(ix, null, crudo0, carpeta, disco, null, out c2);
                    ve(4, e1 + "\n" + c1, e2 + "\n" + c2, carpeta + " · " + disco);
                }
            }
            string[] nombres = { "MotorBusqueda.Normaliza", "RocolaOsCalidad.Normaliza", "MarcasDe", "TituloBase", "el genero por la carpeta", "las frases de un artista (Empieza)" }; int total = 0;
            for (int i = 0; i < 6; i++) { total += mal[i]; Console.WriteLine((mal[i] == 0 ? "  bien  " : "  MAL   ") + nombres[i] + ": " + l.Count + " textos (" + inventados + " inventados), " + mal[i] + " distintos" + (cual[i] != null ? ", «" + cual[i] + "»" : "")); }
            for (int v = 0; v < 2; v++)
                for (int q = 0; q < 8; q++)
                {
                    long p0 = GC.GetAllocatedBytesForCurrentThread(), t0 = Stopwatch.GetTimestamp(); int n = 0;
                    for (int i = 2; i < 100000; i++)
                    {
                        string t = l[i];
                        switch (q) { case 0: n += Antes60.Motor(t).Length; break; case 1: n += MotorBusqueda.Normaliza(t).Length; break; case 2: n += Antes60.Calidad(t).Length; break; case 3: n += RocolaOsCalidad.Normaliza(t).Length; break;
                            case 4: n += Antes60.De(t).Length; break; case 5: n += RocolaOsCalidad.MarcasDe(t).Length; break; case 6: n += Antes60.Base(t).Length; break; default: n += RocolaOsCalidad.TituloBase(t).Length; break; }
                    }
                    double ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; long p = GC.GetAllocatedBytesForCurrentThread() - p0;
                    if (v == 1) Console.WriteLine("  " + nombres[q / 2].PadRight(26) + (q % 2 == 0 ? "antes " : "ahora ") + (ms * 1000 / 100000).ToString("0.00", CultureInfo.InvariantCulture) + " us y " + (p / 100000) + " B por texto (" + n + ")");
                }
            Console.WriteLine("  (empezaban con la frase: " + empiezan + ")");
            Console.WriteLine("textos60: " + (total == 0 ? "todo bien" : total + " MAL"));
            return total == 0 ? 0 : 1;
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaTextos60() { RocolaOsOrdenes.Si("--prueba-textos60", RocolaOsPruebaTextos60); }
    }
}
