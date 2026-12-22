// LA LETRA PALABRA POR PALABRA, LOS DATOS Y LAS CUENTAS (sistema-49, encargo L, 4-12-2026; la forma C de la maqueta de la letra, OBRA_49/maquetas/letra).
// Solo cuentas y lectura de tiempos, sin dibujar nada (el dibujo esta en RocolaOs.LetraPalabrasPinta.cs):
//   - EL TIEMPO DE CADA PALABRA: si la letra lo trae (LRCLIB: `hasWordSync` y `lyricsfile`, un YAML con lines[].words[].start_ms) se usa ese; si no, se
//     ESTIMA repartiendo el tiempo del verso entre sus palabras segun sus silabas (grupos de vocales) mas 0,25 por palabra, como la animacion de la maqueta
//     (animacion.js): el verso va desde que empieza hasta el siguiente menos 0,4 s de respiro (o hasta el renglon vacio que lo cierra; 4 s al ultimo).
//   - LA FORMA DEL YAML SE COMPROBO EL 4-12-2026 CON REGISTROS REALES de lrclib.net (los que traian hasWordSync: «Yesterday», «Besame Mucho»,
//     «Cielito Lindo», «La Bamba», «Hotel California»): `lines:` es una lista de `- text: ... / start_ms: ... / end_ms: ... / words:` y cada palabra es
//     `- text: 'Ay, ' / start_ms: N` (con la palabra y su espacio detras, entre comillas simples si lleva espacio o coma; la ultima del verso sin espacio y a
//     veces sin comillas, incluso con una « " » suelta). Las palabras NO traen fin: acaba donde empieza la siguiente y la ultima, en el end_ms del verso.
//     Los renglones del YAML NO son los de syncedLyrics (el YAML junta o parte distinto), asi que cuando hay tiempos por palabra la letra ENTERA sale
//     del YAML (sus versos y sus tiempos). Si el YAML no se entiende, o las palabras de un verso no cuadran con su texto, ese verso (o toda la letra)
//     vuelve a la sincronizada por renglon y al reparto estimado.
//   - EL LRC MEJORADO (`[mm:ss.xx] <mm:ss.xx> palabra <mm:ss.xx> otra`): LRCLIB no lo declara y no se pudo ver uno real; solo se QUITAN esas marcas
//     (LimpiaMarcas) para que no salgan como texto; sus tiempos no se leen.
//   - EL LLENADO: cada palabra se llena de izquierda a derecha mientras se dice (Llenado), y la que se esta diciendo sube un poco (Sube).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Rocola
{
    // LOS TIEMPOS DE LAS PALABRAS DE UN VERSO (s), los que trae la letra: una por cada palabra del verso (el texto partido por espacios)
    internal sealed class RocolaOsLetraPal
    {
        internal readonly double[] Ini, Fin;
        internal RocolaOsLetraPal(double[] ini, double[] fin) { Ini = ini; Fin = fin; }
    }

    // (la 59, letra_a_tiempo) LA POSICION EN LA CANCION a partir de lo entregado a la salida, por tramos de sonido seguido: cada tramo, su principio y
    // su fin en el tiempo entregado (s) y lo que hay que sumarle para tener la posicion en la cancion. Antes del primer sonido, «antes»; en un hueco, el
    // final del tramo de antes (quieta). Un solo hilo escribe (el del sonido: sin reservar nada) y otro lee
    internal sealed class RocolaOsLetraTramos
    {
        private const int Max = 32;
        private readonly double[] ini = new double[Max], fin = new double[Max], off = new double[Max];
        private int n;
        internal void Nota(double t0, double t1, double suma)
        {
            int k = (n - 1) % Max;
            if (n > 0 && Math.Abs(off[k] - suma) < 0.002) { Volatile.Write(ref fin[k], t1); return; }
            int i = n % Max;
            ini[i] = t0; fin[i] = t1; off[i] = suma;
            Volatile.Write(ref n, n + 1);
        }
        internal double Donde(double t, double antes)
        {
            int m = Volatile.Read(ref n);
            if (m == 0) return antes;
            for (int k = m - 1; k >= 0 && k >= m - Max; k--)
            {
                int i = k % Max;
                if (ini[i] <= t) return Math.Max(0, Math.Min(t, Volatile.Read(ref fin[i])) + off[i]);
            }
            int v = Math.Max(0, m - Max) % Max;
            return Math.Max(0, ini[v] + off[v]);
        }
    }

    internal static class RocolaOsLetraPalabras
    {
        // (la 59, letra_a_tiempo) LA POSICION SUAVIZADA del dibujo: entre una medida y otra suma lo que pasa (dt); al medir (mide) se acerca un cuarto a
        // lo medido, o salta si va a mas de 0,35 s. a_tiempo: en el cuadro en que mide tambien suma dt (antes iba 3 cuadros atras)
        internal static double Suaviza(double pos, bool tiene, double medido, bool mide, double dt, bool aTiempo)
        {
            if (!mide) return pos + dt;
            if (aTiempo && tiene) pos += dt;
            return !tiene || Math.Abs(medido - pos) > 0.35 ? medido : pos + (medido - pos) * 0.25;
        }

        internal const double RespiroS = 0.4;       // lo que el cantante calla antes del siguiente renglon (estimado)
        internal const double UltimoS = 4;          // lo que dura el ultimo verso si no se sabe
        internal const double PesoPalabra = 0.25;   // lo que pesa cada palabra ademas de sus silabas
        internal const double SubeS = 0.22;         // lo que tarda la palabra en subir y en bajar (la maqueta: .22s)
        internal const float SubeEm = 0.07f;        // cuanto sube: 0,07 de lo alto de la letra
        internal const float AlfaSinDecir = 0.42f;  // lo que se ve una palabra que aun no se dice (la maqueta: rgba(255,255,255,.42))

        // (la 59, letra_a_tiempo) ¿SON DE FIAR LOS TIEMPOS POR PALABRA? No si mas de 1 de cada 10 palabras dura menos de 60 ms o mas de 3 s; si salen de una
        // cuenta (iguales, o a la medida de sus letras o silabas, en casi todos los versos); o si van corridos mas de 0,35 s respecto a los versos con
        // tiempo del mismo registro (lrc: sus syncedLyrics, o null)
        internal const double PalabraMinS = 0.06, PalabraMaxS = 3, CorridaMaxS = 0.35;
        internal static bool Sanas(RocolaOsLetra l, RocolaOsLetra lrc)
        {
            if (l == null || l.Palabras == null) return false;
            int todas = 0, raras = 0, largos = 0, deCuenta = 0;
            for (int v = 0; v < l.Palabras.Length; v++)
            {
                RocolaOsLetraPal p = l.Palabras[v];
                if (p == null) continue;
                int n = p.Ini.Length;
                for (int i = 0; i < n; i++) { double d = p.Fin[i] - p.Ini[i]; todas++; if (d < PalabraMinS - 0.0005 || d > PalabraMaxS) raras++; }
                string[] tok = Tokens(l.Versos[v]);
                if (n < 3 || tok.Length != n) continue;
                largos++;
                if (DeCuenta(p, i => 1) || DeCuenta(p, i => tok[i].Length) || DeCuenta(p, i => tok[i].Length + 1) || DeCuenta(p, i => Silabas(tok[i]) + PesoPalabra)) deCuenta++;
            }
            if (raras > todas * 0.10) return false;
            if (largos >= 5 && deCuenta >= largos * 0.8) return false;
            if (lrc == null) return true;
            List<double> dif = new List<double>();
            int k = 0;
            for (int i = 0; i < lrc.Versos.Length; i++)
            {
                string a = RocolaOsCalidad.Normaliza(lrc.Versos[i]);
                if (a.Length == 0) continue;
                for (int j = k; j < l.Versos.Length && j < k + 8; j++)
                {
                    string b = RocolaOsCalidad.Normaliza(l.Versos[j]);
                    if (b.Length == 0 || !(a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal))) continue;
                    dif.Add(Math.Abs(l.Tiempos[j] - lrc.Tiempos[i])); k = j + 1; break;
                }
            }
            if (dif.Count < 3) return true;
            dif.Sort();
            return dif[dif.Count / 2] <= CorridaMaxS;
        }
        // las duraciones del verso salen de repartir por un peso (todas a menos de 3 ms de la cuenta; la ultima no: llega hasta el fin del renglon)
        private static bool DeCuenta(RocolaOsLetraPal p, Func<int, double> peso)
        {
            int n = p.Ini.Length - 1; double t = 0, w = 0;
            for (int i = 0; i < n; i++) { t += p.Fin[i] - p.Ini[i]; w += peso(i); }
            if (w <= 0) return false;
            for (int i = 0; i < n; i++) if (Math.Abs(p.Fin[i] - p.Ini[i] - t * peso(i) / w) > 0.003) return false;
            return true;
        }

        // las palabras de un verso: partido por espacios (igual que RocolaOsLetraHornea.Parte, que reparte las palabras en renglones)
        internal static string[] Tokens(string verso)
        { return string.IsNullOrEmpty(verso) ? new string[0] : verso.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }

        // las silabas de una palabra: grupos de vocales (sirve de sobra para repartir tiempo); como minimo 1
        internal static int Silabas(string p)
        {
            int n = 0; bool en = false;
            foreach (char c0 in p)
            {
                char c = char.ToLowerInvariant(c0);
                bool vocal = "aeiouáéíóúü".IndexOf(c) >= 0;
                bool letra = vocal || (c >= 'a' && c <= 'z') || c == 'ñ';
                if (!letra) continue;   // (lo que no es letra no cuenta, como en la maqueta)
                if (vocal) { if (!en) n++; en = true; } else en = false;
            }
            return Math.Max(1, n);
        }

        // EL REPARTO ESTIMADO: el tiempo del verso (ini a fin) entre sus palabras, proporcional a sus silabas mas PesoPalabra cada una
        internal static void Reparto(string[] pal, double ini, double fin, out double[] a, out double[] b)
        {
            int n = pal.Length; a = new double[n]; b = new double[n];
            if (n == 0) return;
            double[] w = new double[n]; double tot = 0;
            for (int i = 0; i < n; i++) { w[i] = Silabas(pal[i]) + PesoPalabra; tot += w[i]; }
            double t = ini, d = Math.Max(0.05, fin - ini);
            for (int i = 0; i < n; i++) { double q = d * w[i] / tot; a[i] = t; b[i] = t + q; t += q; }
        }

        // DONDE ACABA EL VERSO v: en el renglon vacio que lo cierra, o donde empieza el siguiente menos el respiro; el ultimo, 4 s (sin pasar de la cancion)
        internal static double FinVerso(RocolaOsLetra l, int v, double total)
        {
            double ini = l.Tiempos[v], fin;
            if (v + 1 < l.Versos.Length) { double t = l.Tiempos[v + 1]; fin = l.Versos[v + 1].Length == 0 ? t : t - RespiroS; }
            else { fin = ini + UltimoS; if (total > ini + 0.5) fin = Math.Min(fin, total - 0.2); }
            return Math.Max(fin, ini + 0.3);
        }

        // (la 59, letra_a_tiempo) EL VERSO CON UN HUECO DETRAS (un solo sin renglon vacio): sin tiempos por palabra, un verso no dura mas que TopeRitmo
        // veces lo que tarda la propia cancion por silaba (el percentil 35 de sus versos). Con menos de VersosRitmo versos no hay ritmo: sin tope
        internal const double TopeRitmo = 1.15;
        internal const int VersosRitmo = 6;
        internal static double Peso(string[] pal) { double w = 0; foreach (string p in pal) w += Silabas(p) + PesoPalabra; return w; }
        internal static double Ritmo(RocolaOsLetra l, double total)
        {
            if (l.Ritmo >= 0) return l.Ritmo;
            List<double> r = new List<double>();
            for (int i = 0; i < l.Versos.Length; i++)
            {
                string[] pal = Tokens(l.Versos[i]);
                if (pal.Length > 0) r.Add((FinVerso(l, i, total) - l.Tiempos[i]) / Peso(pal));
            }
            r.Sort();
            return l.Ritmo = r.Count < VersosRitmo ? 0 : r[(int)(r.Count * 0.35)];
        }
        internal static double FinEstimado(RocolaOsLetra l, int v, double total, string[] pal)
        {
            double fin = FinVerso(l, v, total), ritmo = RocolaOsLetraSuena.ATiempo ? Ritmo(l, total) : 0;
            return ritmo > 0 ? Math.Max(l.Tiempos[v] + 0.3, Math.Min(fin, l.Tiempos[v] + TopeRitmo * ritmo * Peso(pal))) : fin;
        }

        // EL TIEMPO DE CADA PALABRA DEL VERSO v (de una letra con tiempos): el de la letra si lo trae y cuadra, o el estimado. Devuelve true si es el de la letra
        internal static bool TiemposDe(RocolaOsLetra l, int v, double total, out string[] pal, out double[] a, out double[] b)
        {
            pal = Tokens(l.Versos[v]);
            RocolaOsLetraPal real = l.Palabras != null && v < l.Palabras.Length ? l.Palabras[v] : null;
            if (real != null && real.Ini.Length == pal.Length && real.Fin.Length == pal.Length) { a = real.Ini; b = real.Fin; return true; }
            Reparto(pal, l.Tiempos[v], FinEstimado(l, v, total, pal), out a, out b);
            return false;
        }

        // CUANTO LLEVA DICHO UNA PALABRA en t (0 a 1): de su inicio a su fin
        internal static float Llenado(double t, double a, double b)
        {
            if (t <= a) return 0f; if (t >= b) return 1f;
            return (float)((t - a) / Math.Max(1e-6, b - a));
        }
        // (la 59, viva_notas) una palabra sostenida (dura 0,9 s o mas) que se esta diciendo en t: cuanto va (0 a 1); -1 si no
        internal const double NotaS = 0.9;
        internal static double Sostiene(double t, double a, double b) { return b - a >= NotaS && t > a && t < b ? (t - a) / (b - a) : -1; }
        // CUANTO SUBE LA PALABRA en t (0 a 1): sube en 0,22 s al empezar a decirse y baja en 0,22 s al acabar
        internal static float Sube(double t, double a, double b)
        {
            float entra = RocolaOsLetraModelo.Suave((t - a) / SubeS), sale = 1f - RocolaOsLetraModelo.Suave((t - b) / SubeS);
            return entra * sale;
        }

        // QUITA LAS MARCAS DEL LRC MEJORADO («<mm:ss.xx>») de un renglon; lo que queda va con un solo espacio entre palabras. Sin marcas, el mismo texto
        internal static string LimpiaMarcas(string s)
        {
            if (s == null || s.IndexOf('<') < 0) return s;
            StringBuilder sb = new StringBuilder(s.Length); bool quito = false;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<')
                {
                    int f = s.IndexOf('>', i);
                    if (f > i && EsMarca(s, i + 1, f)) { i = f; quito = true; continue; }
                }
                sb.Append(s[i]);
            }
            if (!quito) return s;
            string r = sb.ToString();
            string[] p = r.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", p);
        }
        // «mm:ss», «mm:ss.xx», «mm:ss.xxx» o «mm:ss:xx» entre las posiciones a y b (sin contar el < ni el >)
        private static bool EsMarca(string s, int a, int b)
        {
            int c = s.IndexOf(':', a, b - a);
            if (c <= a) return false;
            for (int i = a; i < c; i++) if (!char.IsDigit(s[i])) return false;
            int d = c + 1; if (d >= b || !char.IsDigit(s[d])) return false;
            for (int i = d; i < b; i++) if (!char.IsDigit(s[i]) && s[i] != '.' && s[i] != ':') return false;
            return true;
        }

        // ------------------------------------------------------------------ EL YAML DE LRCLIB (lyricsfile)
        private sealed class PalY { internal string Texto; internal long Ini = -1; }
        private sealed class LineaY { internal string Texto; internal long Ini = -1, Fin = -1; internal readonly List<PalY> Pal = new List<PalY>(); }

        // UNA LETRA DEL YAML (null si no se entiende o si ningun verso trae palabras que cuadren): sus versos y tiempos, mas los de cada palabra
        internal static RocolaOsLetra DeLyricsfile(string ruta, string proveedor, string yaml)
        {
            if (string.IsNullOrWhiteSpace(yaml) || yaml.Length > 4 * 1024 * 1024) return null;
            List<LineaY> ls = new List<LineaY>();
            try
            {
                LineaY cur = null; PalY pal = null; bool dentro = false;
                foreach (string crudo in yaml.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                {
                    string s = crudo.TrimEnd();
                    if (s.Length == 0) continue;
                    string t0 = s.TrimStart(); int ind = s.Length - t0.Length;
                    if (!dentro) { if (ind == 0 && t0.StartsWith("lines:", StringComparison.Ordinal)) dentro = true; continue; }
                    if (ind == 0 && t0[0] != '-') break;   // (otra clave de arriba: «plain: |-»...: se acabo la lista)
                    if (t0[0] == '#') continue;
                    bool marca = t0 == "-" || t0.StartsWith("- ", StringComparison.Ordinal);
                    if (marca)
                    {
                        t0 = t0.Substring(1).TrimStart();
                        if (ind == 0) { cur = new LineaY(); ls.Add(cur); pal = null; }
                        else { if (cur == null) return null; pal = new PalY(); cur.Pal.Add(pal); }
                        ind += 2;
                        if (t0.Length == 0) continue;
                    }
                    int c = t0.IndexOf(':');
                    if (c <= 0) continue;
                    string clave = t0.Substring(0, c).Trim(), val = t0.Substring(c + 1);
                    if (cur == null) return null;
                    bool esPalabra = ind >= 4;
                    if (esPalabra && pal == null) return null;
                    if (clave == "text")
                    {
                        string x = Escalar(val); if (x == null) return null;
                        if (esPalabra) pal.Texto = x; else cur.Texto = x;
                    }
                    else if (clave == "start_ms" || clave == "end_ms")
                    {
                        long n; if (!long.TryParse(val.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n) || n > 86400000L) return null;
                        if (esPalabra) { if (clave == "start_ms") pal.Ini = n; }
                        else if (clave == "start_ms") cur.Ini = n; else cur.Fin = n;
                    }
                }
            }
            catch { return null; }
            // (los versos: con texto y tiempo; si algo viene desordenado, por su inicio y estable)
            List<LineaY> v = new List<LineaY>();
            foreach (LineaY l in ls) if (l.Texto != null && l.Ini >= 0) v.Add(l);
            if (v.Count == 0) return null;
            for (int i = 1; i < v.Count; i++) if (v[i].Ini < v[i - 1].Ini)
                {
                    LineaY[] arr = v.ToArray(); int[] idx = new int[arr.Length]; for (int k = 0; k < idx.Length; k++) idx[k] = k;
                    Array.Sort(idx, (x, y) => arr[x].Ini != arr[y].Ini ? arr[x].Ini.CompareTo(arr[y].Ini) : x.CompareTo(y));
                    v.Clear(); foreach (int k in idx) v.Add(arr[k]);
                    break;
                }
            List<double> tiempos = new List<double>(); List<string> versos = new List<string>(); List<RocolaOsLetraPal> pals = new List<RocolaOsLetraPal>();
            int conPalabras = 0;
            for (int i = 0; i < v.Count; i++)
            {
                LineaY l = v[i];
                string texto = string.Join(" ", Tokens(l.Texto.Replace('\t', ' ')));
                double ini = l.Ini / 1000.0;
                string[] tok = Tokens(texto);
                RocolaOsLetraPal rp = null;
                if (tok.Length > 0 && l.Pal.Count > 0)
                {
                    // (las palabras del YAML, cada una con su espacio detras; si alguna lleva mas de una palabra se parte y comparten su inicio)
                    List<double> ai = new List<double>();
                    bool bien = true;
                    for (int k = 0; k < l.Pal.Count; k++)
                    {
                        PalY p = l.Pal[k];
                        if (p.Texto == null || p.Ini < 0) { bien = false; break; }
                        int m = Tokens(p.Texto.Replace('\t', ' ')).Length;
                        for (int q = 0; q < m; q++) ai.Add(p.Ini / 1000.0);
                    }
                    if (bien && ai.Count == tok.Length)
                    {
                        double[] a = ai.ToArray(), b = new double[a.Length];
                        for (int k = 1; k < a.Length; k++) if (a[k] < a[k - 1]) a[k] = a[k - 1];
                        // (el fin de cada palabra: donde empieza la siguiente; la ultima, donde acaba el verso o, si no lo dice, medio segundo despues)
                        for (int k = 0; k + 1 < a.Length; k++) b[k] = a[k + 1];
                        double finV = l.Fin >= 0 ? l.Fin / 1000.0 : (i + 1 < v.Count ? v[i + 1].Ini / 1000.0 - RespiroS : a[a.Length - 1] + 0.6);
                        b[a.Length - 1] = Math.Max(finV, a[a.Length - 1] + 0.12);
                        rp = new RocolaOsLetraPal(a, b); conPalabras++;
                    }
                }
                tiempos.Add(ini); versos.Add(texto); pals.Add(rp);
                // (el hueco entre este verso y el siguiente: un renglon vacio al acabar, como los de syncedLyrics, que lo pide el tramo sin voz)
                if (l.Fin > l.Ini && i + 1 < v.Count && (v[i + 1].Ini - l.Fin) / 1000.0 > RocolaOsLetraModelo.SinVozS && texto.Length > 0)
                { tiempos.Add(l.Fin / 1000.0); versos.Add(""); pals.Add(null); }
            }
            if (conPalabras == 0) return null;
            RocolaOsLetra r = new RocolaOsLetra(ruta, proveedor, true, tiempos.ToArray(), versos.ToArray());
            r.Palabras = pals.ToArray();
            return r;
        }

        // UN VALOR DE YAML: entre comillas simples («''» es una comilla), entre dobles (con las escapadas de siempre) o sin comillas; null si es un bloque («|», «>»)
        internal static string Escalar(string val)
        {
            string s = val.Trim();
            if (s.Length == 0) return "";
            if (s[0] == '|' || s[0] == '>') return null;
            if (s[0] == '\'')
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 1; i < s.Length; i++)
                {
                    if (s[i] == '\'') { if (i + 1 < s.Length && s[i + 1] == '\'') { sb.Append('\''); i++; continue; } return sb.ToString(); }
                    sb.Append(s[i]);
                }
                return null;   // (sin la comilla de cierre: algo raro)
            }
            if (s[0] == '"')
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 1; i < s.Length; i++)
                {
                    char c = s[i];
                    if (c == '"') return sb.ToString();
                    if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
                    char e = s[++i];
                    switch (e)
                    {
                        case 'n': sb.Append(' '); break;
                        case 't': sb.Append(' '); break;
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'u':
                            { int h; if (i + 4 < s.Length && int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out h)) { sb.Append((char)h); i += 4; } break; }
                        default: sb.Append(e); break;
                    }
                }
                return null;
            }
            return s;
        }

        // LAS PALABRAS A /run Y DE VUELTA (para que una letra leida de /run las conserve): «#P» + indice del verso + TAB + «ini:fin;ini:fin;...» en ms
        internal static string APalabras(RocolaOsLetra l)
        {
            if (l.Palabras == null) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < l.Palabras.Length && i < l.Versos.Length; i++)
            {
                RocolaOsLetraPal p = l.Palabras[i]; if (p == null) continue;
                sb.Append("#P").Append(i.ToString(CultureInfo.InvariantCulture)).Append('\t');
                for (int k = 0; k < p.Ini.Length; k++)
                    sb.Append((long)Math.Round(p.Ini[k] * 1000.0)).Append(':').Append((long)Math.Round(p.Fin[k] * 1000.0)).Append(';');
                sb.Append('\n');
            }
            return sb.ToString();
        }
        internal static void DePalabras(RocolaOsLetra l, string cuerpo)
        {
            if (l == null || cuerpo == null || cuerpo.IndexOf("#P", StringComparison.Ordinal) < 0) return;
            RocolaOsLetraPal[] arr = new RocolaOsLetraPal[l.Versos.Length]; bool alguna = false;
            foreach (string r in cuerpo.Replace("\r\n", "\n").Split('\n'))
            {
                if (!r.StartsWith("#P", StringComparison.Ordinal)) continue;
                int tab = r.IndexOf('\t'); if (tab < 3) continue;
                int idx; if (!int.TryParse(r.Substring(2, tab - 2), NumberStyles.None, CultureInfo.InvariantCulture, out idx) || idx < 0 || idx >= arr.Length) continue;
                List<double> a = new List<double>(), b = new List<double>(); bool ok = true;
                foreach (string par in r.Substring(tab + 1).Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int c = par.IndexOf(':'); long x, y;
                    if (c <= 0 || !long.TryParse(par.Substring(0, c), NumberStyles.None, CultureInfo.InvariantCulture, out x) || !long.TryParse(par.Substring(c + 1), NumberStyles.None, CultureInfo.InvariantCulture, out y)) { ok = false; break; }
                    a.Add(x / 1000.0); b.Add(y / 1000.0);
                }
                if (ok && a.Count > 0) { arr[idx] = new RocolaOsLetraPal(a.ToArray(), b.ToArray()); alguna = true; }
            }
            if (alguna) l.Palabras = arr;
        }
    }
}
