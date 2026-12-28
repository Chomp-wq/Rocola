// (la 65) QUIEN ESCRIBIO CADA CANCION, para el buscador: la tabla RocolaOs/Recursos/autores.tsv, hecha con los datos basicos de MusicBrainz
// (CC0; el guion esta en Pruebas/RocolaOs/autores65/). Se carga sola la primera vez que se pregunta; buscar un titulo ya normalizado no pide memoria.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsAutores
    {
        // el texto entero de la tabla, una sola cadena; de cada titulo solo donde empieza, cuanto mide y que grupo de autores tiene
        private sealed class Tabla
        {
            internal string Texto = "";
            internal int[] Inicio = new int[0];
            internal ushort[] Largo = new ushort[0], Grupo = new ushort[0];
            internal readonly List<string> Nombres = new List<string>();
            internal readonly Dictionary<string, int> PorNombre = new Dictionary<string, int>(StringComparer.Ordinal);
            internal readonly List<int[]> Grupos = new List<int[]>();
        }

        private static readonly Lazy<Tabla> tabla = new Lazy<Tabla>(Carga, LazyThreadSafetyMode.ExecutionAndPublication);
        private static readonly int[] Nadie = new int[0];

        internal static int Autores { get { return tabla.Value.Nombres.Count; } }
        internal static int Titulos { get { return tabla.Value.Inicio.Length; } }

        /// <summary>¿Es el nombre (o el apodo) de un autor de la tabla? Va normalizado como MotorBusqueda.Normaliza.</summary>
        internal static bool EsAutor(string nombreNormalizado, out int autor)
        {
            autor = -1;
            if (string.IsNullOrEmpty(nombreNormalizado)) return false;
            if (tabla.Value.PorNombre.TryGetValue(MotorBusqueda.Normaliza(nombreNormalizado), out int a)) { autor = a; return true; }
            return false;
        }

        internal static string Nombre(int autor)
        {
            Tabla t = tabla.Value;
            return autor >= 0 && autor < t.Nombres.Count ? t.Nombres[autor] : "";
        }

        internal static bool Escribio(int autor, string tituloNormalizado)
        {
            int[] g = De(tituloNormalizado);
            for (int i = 0; i < g.Length; i++) if (g[i] == autor) return true;
            return false;
        }

        /// <summary>Los autores de ese titulo (vacio si no se sabe). La lista es la de la tabla: no cambiarla.</summary>
        internal static int[] De(string tituloNormalizado)
        {
            if (string.IsNullOrEmpty(tituloNormalizado)) return Nadie;
            Tabla t = tabla.Value;
            ReadOnlySpan<char> s = Limpio(tituloNormalizado) ? tituloNormalizado.AsSpan() : MotorBusqueda.Normaliza(SinAdornos(tituloNormalizado)).AsSpan();
            int i = Busca(t, s);
            // el numero de pista («03 maria bonita»): solo si tal cual no esta, y solo con cero delante o dos cifras («3 regalos» se queda)
            if (i < 0)
            {
                int d = 0;
                while (d < s.Length && d < 3 && s[d] >= '0' && s[d] <= '9') d++;
                if (d > 0 && d < s.Length - 1 && s[d] == ' ' && (d > 1 || s[0] == '0')) i = Busca(t, s = s.Slice(d + 1));
            }
            // lo que se le cuelga al final, de una en una («... en vivo remasterizado 2011»)
            ReadOnlySpan<char> entero = s;
            while (i < 0)
            {
                int corte = Cola(s, entero);
                if (corte <= 0) break;
                i = Busca(t, s = s.Slice(0, corte));
            }
            return i < 0 ? Nadie : t.Grupos[t.Grupo[i]];
        }

        private static bool Limpio(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || (c == ' ' && i > 0 && i + 1 < s.Length && s[i - 1] != ' '))) return false;
            }
            return true;
        }

        // solo para titulos tal como vienen (con mayusculas o signos): fuera «(...)», «[...]», « - Remasterizado» y el numero de pista con guion o punto
        private static string SinAdornos(string s)
        {
            StringBuilder b = new StringBuilder(s.Length);
            int hondo = 0;
            foreach (char c in s)
            {
                if (c == '(' || c == '[') { hondo++; b.Append(' '); }
                else if ((c == ')' || c == ']') && hondo > 0) hondo--;
                else if (hondo == 0) b.Append(c);
            }
            string r = b.ToString().Trim();
            if (MotorBusqueda.PrefijoPista(r))
            {
                int i = 0;
                while (i < r.Length && !char.IsDigit(r[i])) i++;
                while (i < r.Length && char.IsDigit(r[i])) i++;
                while (i < r.Length && !char.IsLetterOrDigit(r[i])) i++;
                r = r.Substring(i);
            }
            int guion = r.IndexOf(" - ", StringComparison.Ordinal);
            if (guion > 0 && EsColaDeEdicion(MotorBusqueda.Normaliza(r.Substring(guion + 3)))) r = r.Substring(0, guion);
            return r.Length == 0 ? s : r;
        }

        private static readonly string[] Ediciones = { "en vivo", "en directo", "live", "remaster", "remasterizado", "remasterizada", "remastered", "version", "acustico", "acustica", "mono", "stereo", "radio edit", "single", "bonus track", "feat", "ft", "con " };

        private static bool EsColaDeEdicion(string cola)
        {
            foreach (string e in Ediciones) if (cola.Contains(e, StringComparison.Ordinal)) return true;
            return false;
        }

        private static readonly string[] Colas = { " en vivo", " en directo", " live", " remasterizado", " remasterizada", " remastered", " remaster", " version remasterizada", " version acustica", " version en vivo", " version", " acustico", " acustica", " mono", " stereo", " radio edit", " bonus track", " digital", " digitally" };

        // donde habria que cortar para quitarle lo ultimo (0 = nada que quitar)
        private static int Cola(ReadOnlySpan<char> s, ReadOnlySpan<char> entero)
        {
            foreach (string c in Colas) if (s.Length > c.Length && s.EndsWith(c, StringComparison.Ordinal)) return s.Length - c.Length;
            // un año suelto solo se quita si es de una remasterizacion («... remasterizado 2011», «... 2011 remaster»)
            if (s.Length > 5 && s[s.Length - 5] == ' ' && (s.Slice(s.Length - 4).StartsWith("19", StringComparison.Ordinal) || s.Slice(s.Length - 4).StartsWith("20", StringComparison.Ordinal))
                && char.IsDigit(s[s.Length - 2]) && char.IsDigit(s[s.Length - 1]) && (entero.IndexOf("remaster", StringComparison.Ordinal) >= 0 || entero.IndexOf("vivo", StringComparison.Ordinal) >= 0))
                return s.Length - 5;
            int f = s.IndexOf(" feat ", StringComparison.Ordinal);
            if (f < 0) f = s.IndexOf(" featuring ", StringComparison.Ordinal);
            if (f < 0) f = s.IndexOf(" ft ", StringComparison.Ordinal);
            return f > 0 ? f : 0;
        }

        // «el rey» y «rey» son el mismo titulo (igual que al armar la tabla)
        private static ReadOnlySpan<char> SinArticulo(ReadOnlySpan<char> s)
        {
            if (s.Length > 3 && (s.StartsWith("el ", StringComparison.Ordinal) || s.StartsWith("la ", StringComparison.Ordinal))) return s.Slice(3);
            if (s.Length > 4 && s.StartsWith("the ", StringComparison.Ordinal)) return s.Slice(4);
            return s;
        }

        private static int Busca(Tabla t, ReadOnlySpan<char> s)
        {
            s = SinArticulo(s);
            ReadOnlySpan<char> todo = t.Texto.AsSpan();
            int a = 0, b = t.Inicio.Length - 1;
            while (a <= b)
            {
                int m = (a + b) >> 1;
                int c = s.SequenceCompareTo(todo.Slice(t.Inicio[m], t.Largo[m]));
                if (c == 0) return m;
                if (c < 0) b = m - 1; else a = m + 1;
            }
            return -1;
        }

        // Lineas: «@Nombre<TAB>apodo...» de cada autor (su numero es su lugar) y despues «titulo<TAB>0,5» en orden ordinal.
        private static Tabla Carga()
        {
            Tabla t = new Tabla();
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("autores.tsv"))
                using (StreamReader r = new StreamReader(s, Encoding.UTF8)) t.Texto = r.ReadToEnd();
                string x = t.Texto;
                int lineas = 0;
                foreach (char c in x) if (c == '\n') lineas++;
                List<int> ini = new List<int>(lineas);
                List<ushort> lar = new List<ushort>(lineas), gru = new List<ushort>(lineas);
                Dictionary<string, int> grupos = new Dictionary<string, int>(StringComparer.Ordinal);
                Dictionary<string, int>.AlternateLookup<ReadOnlySpan<char>> porTexto = grupos.GetAlternateLookup<ReadOnlySpan<char>>();
                for (int p = 0; p < x.Length;)
                {
                    int fin = x.IndexOf('\n', p);
                    if (fin < 0) fin = x.Length;
                    if (x[p] == '@')
                    {
                        string[] c = x.Substring(p + 1, fin - p - 1).Split('\t');
                        foreach (string n in c) { string k = MotorBusqueda.Normaliza(n); if (k.Length > 0) t.PorNombre.TryAdd(k, t.Nombres.Count); }
                        t.Nombres.Add(c[0]);
                    }
                    else if (x[p] != '#')
                    {
                        int tab = x.IndexOf('\t', p, fin - p);
                        if (tab > p)
                        {
                            ReadOnlySpan<char> quienes = x.AsSpan(tab + 1, fin - tab - 1);
                            if (!porTexto.TryGetValue(quienes, out int g))
                            {
                                string[] c = quienes.ToString().Split(',');
                                int[] v = new int[c.Length];
                                for (int i = 0; i < c.Length; i++) v[i] = int.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
                                g = t.Grupos.Count; t.Grupos.Add(v); porTexto[quienes] = g;
                            }
                            ini.Add(p); lar.Add((ushort)(tab - p)); gru.Add((ushort)g);
                        }
                    }
                    p = fin + 1;
                }
                t.Inicio = ini.ToArray(); t.Largo = lar.ToArray(); t.Grupo = gru.ToArray();
            }
            catch (Exception e) { Console.Error.WriteLine("autores.tsv: " + e.Message); t = new Tabla(); }   // sin tabla, el buscador sigue sin autores
            return t;
        }
    }
}
