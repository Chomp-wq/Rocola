// EL BUSCADOR NUEVO, LAS CUENTAS DE TEXTO (Rocola OS; rediseno del buscador del 1-12-2026, REDISENO_BUSCADOR/PROPUESTA.md; encargo M): lo que es
// de una palabra sola, sin indice ni Form1: como suena (espanol e «ingles como se oye»), distancia de edicion con tope y cuanto casa una palabra
// escrita con una palabra de un nombre. Es el port, regla por regla y peso por peso, de maqueta-fuentes/motor.js (limpia/suena/ingles/distancia/casa).
// Sin Form1 ni archivos: la orden --prueba-buscador2 lo prueba solo.
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsBuscador2Texto
    {
        // Palabras que no se exigen cuando hay mas palabras (la lista de motor.js)
        private static readonly HashSet<string> vacias = new HashSet<string>(StringComparer.Ordinal)
        {
            "el", "la", "los", "las", "de", "del", "y", "a", "en", "un", "una", "the", "of", "and", "mi", "tu", "su", "me", "te", "se", "lo", "que", "por", "con", "al"
        };
        internal static bool EsVacia(string p) { return vacias.Contains(p); }

        // ---------- como suena (espanol): b/v, s/c/z, ll/y, h muda, qu/k, ge/je, ch/sh, ph/f, letras dobles ----------
        internal static string Suena(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            string s = p;
            if (s.IndexOf('p') >= 0) s = s.Replace("ph", "f");
            if (s.IndexOf('s') >= 0) s = s.Replace("sh", "ch");
            if (s.IndexOf('q') >= 0) s = s.Replace("qu", "k");
            if (s.IndexOf('l') >= 0) s = s.Replace("ll", "y");
            s = ConE_I(s, 'c', 's');          // c([ei]) -> s$1
            s = ConE_I(s, 'g', 'j');          // g([ei]) -> j$1
            if (s.IndexOf('g') >= 0) s = GuE_I(s);   // gu([ei]) -> g$1
            // [ck] -> k, v -> b, z -> s, x -> s, w -> u, h -> nada (todo en una pasada, que da lo mismo que las seis de motor.js: ninguna toca lo que otra produce)
            char[] b = new char[s.Length]; int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case 'c': case 'k': b[n++] = 'k'; break;
                    case 'v': b[n++] = 'b'; break;
                    case 'z': case 'x': b[n++] = 's'; break;
                    case 'w': b[n++] = 'u'; break;
                    case 'h': break;
                    default: b[n++] = c; break;
                }
            }
            if (n > 0 && b[n - 1] == 'y') b[n - 1] = 'i';                       // y$ -> i
            for (int i = 0; i + 1 < n; i++) if (b[i] == 'n' && (b[i + 1] == 'b' || b[i + 1] == 'p')) b[i] = 'm';   // n([bp]) -> m$1
            // (.)\1+ -> $1
            int m = 0;
            for (int i = 0; i < n; i++) { if (m > 0 && b[m - 1] == b[i]) continue; b[m++] = b[i]; }
            return new string(b, 0, m);
        }
        // x([ei]) -> r$1 (una letra seguida de e o i)
        private static string ConE_I(string s, char x, char r)
        {
            int i = s.IndexOf(x);
            if (i < 0) return s;
            char[] b = s.ToCharArray(); bool cambio = false;
            for (; i >= 0 && i < b.Length; i++)
                if (b[i] == x && i + 1 < b.Length && (b[i + 1] == 'e' || b[i + 1] == 'i')) { b[i] = r; cambio = true; }
            return cambio ? new string(b) : s;
        }
        // gu([ei]) -> g$1
        private static string GuE_I(string s)
        {
            if (s.IndexOf("gu", StringComparison.Ordinal) < 0) return s;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (s[i] == 'g' && i + 2 < s.Length && s[i + 1] == 'u' && (s[i + 2] == 'e' || s[i + 2] == 'i')) i++;
            }
            return sb.ToString();
        }

        // ---------- un nombre en ingles como lo oye quien habla espanol: beatles -> bitles, creedence -> cridens, queen -> kuin ----------
        internal static string Ingles(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            string s = Pares(p, 'e', 'a', 'e', 'e', "i");      // ea|ee -> i
            s = Pares(s, 'o', 'o', 'o', 'u', "u");              // oo|ou -> u
            s = s.Replace("th", "t").Replace("ck", "k").Replace("igh", "ai").Replace("ph", "f");
            s = s.Replace("qu", "ku");
            if (s.Length >= 2 && s[s.Length - 1] == 'e' && "aeiou".IndexOf(s[s.Length - 2]) < 0) s = s.Substring(0, s.Length - 1);   // ([^aeiou])e$ -> $1
            if (s.Length > 0 && s[s.Length - 1] == 'y') s = s.Substring(0, s.Length - 1) + "i";   // y$ -> i
            return Suena(s);
        }
        // a1 a2 | b1 b2 -> r, de izquierda a derecha sin cruzarse (la alternancia de una expresion regular)
        private static string Pares(string s, char a1, char a2, char b1, char b2, string r)
        {
            int i = s.IndexOf(a1);
            if (i < 0) return s;
            System.Text.StringBuilder sb = null; int desde = 0;
            for (int k = i; k + 1 < s.Length; k++)
            {
                if ((s[k] == a1 && s[k + 1] == a2) || (s[k] == b1 && s[k + 1] == b2))
                {
                    if (sb == null) sb = new System.Text.StringBuilder(s.Length);
                    sb.Append(s, desde, k - desde).Append(r); k++; desde = k + 1;
                }
            }
            if (sb == null) return s;
            sb.Append(s, desde, s.Length - desde);
            return sb.ToString();
        }

        // ---------- distancia de edicion con tope (letras cambiadas, de mas, de menos o dos vecinas volteadas) ----------
        // Es la de motor.js tal cual: lo que pasa del tope devuelve tope + 1, y la fila que ya no baja del tope corta la cuenta.
        [ThreadStatic] private static int[] fila0, fila1, fila2;
        internal static int Faltas(int n) { return n >= 7 ? 2 : n >= 4 ? 1 : 0; }
        internal static int Distancia(string a, string b, int tope) { return Distancia(a, a.Length, b, b.Length, tope); }
        // a[0..la) contra b[0..lb)
        internal static int Distancia(string a, int la, string b, int lb, int tope)
        {
            if (Math.Abs(la - lb) > tope) return tope + 1;
            int[] prev2 = null, prev = fila0, cur = fila1;
            int[] otra = fila2;
            if (prev == null || prev.Length < lb + 1) { prev = new int[Math.Max(64, lb + 1)]; fila0 = prev; }
            if (cur == null || cur.Length < lb + 1) { cur = new int[Math.Max(64, lb + 1)]; fila1 = cur; }
            if (otra == null || otra.Length < lb + 1) { otra = new int[Math.Max(64, lb + 1)]; fila2 = otra; }
            for (int j = 0; j <= lb; j++) prev[j] = j;
            for (int i = 1; i <= la; i++)
            {
                cur[0] = i; int min = i;
                char ai = a[i - 1];
                for (int j = 1; j <= lb; j++)
                {
                    int c = ai == b[j - 1] ? 0 : 1;
                    int v = prev[j] + 1; int w = cur[j - 1] + 1; if (w < v) v = w; w = prev[j - 1] + c; if (w < v) v = w;
                    if (i > 1 && j > 1 && ai == b[j - 2] && a[i - 2] == b[j - 1]) { w = prev2[j - 2] + 1; if (w < v) v = w; }
                    cur[j] = v; if (v < min) min = v;
                }
                if (min > tope) return tope + 1;
                // las tres filas giran (la de dos atras pasa a ser la libre)
                int[] t = prev2 ?? otra; prev2 = prev; prev = cur; cur = t;
            }
            return prev[lb];
        }

        // ---------- cuanto casa una palabra escrita (q) con una palabra de un nombre (t) ----------
        // Los codigos de lo que casa (la tabla de abajo da su puntaje y como casa); 0 = no casa. El ORDEN de las reglas es el de motor.js: la primera que
        // casa manda, aunque otra diera mas.
        internal const byte Nada = 0, Igual = 1, EmpiezaUltima = 2, Empieza = 3, Suena1 = 4, SuenaPrefijo = 5, InglesIgual = 6, InglesPrefijo = 7, Falta1 = 8, Falta2 = 9, FaltaSuena = 10, FaltaMedio = 11, Dentro = 12;
        internal static readonly double[] Puntaje = { 0, 1.0, 0.93, 0.82, 0.88, 0.80, 0.84, 0.78, 0.72, 0.56, 0.66, 0.60, 0.50 };
        // como casa: 1 igual o empieza (literal), 2 suena, 3 falta, 4 dentro
        internal static readonly byte[] Como = { 0, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4 };
        internal const byte ComoLiteral = 1, ComoSuena = 2, ComoFalta = 3, ComoDentro = 4;

        // la palabra escrita ya preparada (su sonido y su mascara de letras se calculan una vez)
        internal sealed class Palabra
        {
            internal string Q, Sq; internal bool Ultima; internal uint Mq, Ms;
            internal Palabra(string q, bool ultima) { Q = q; Sq = Suena(q); Ultima = ultima; Mq = Mascara(q); Ms = Mascara(Sq); }
        }
        // las letras que tiene (a-z, una cifra cualquiera y otra cosa): para descartar sin leer
        internal static uint Mascara(string s)
        {
            uint m = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= 'a' && c <= 'z') m |= 1u << (c - 'a');
                else if (c >= '0' && c <= '9') m |= 1u << 26;
                else m |= 1u << 27;
            }
            return m;
        }
        internal static int Cuenta(uint x) { return System.Numerics.BitOperations.PopCount(x); }

        // UNA PALABRA CONTRA OTRA, sin indice (lo que hace casa() de motor.js): el codigo de lo que casa. st/si son su sonido y su «ingles»
        // (si == null: suena igual que st, y la regla del ingles no cuenta).
        internal static byte Casa(Palabra p, string t, string st, string si)
        {
            string q = p.Q;
            if (q == t) return Igual;
            if (t.StartsWith(q, StringComparison.Ordinal) && (p.Ultima || q.Length >= 3)) return p.Ultima ? EmpiezaUltima : Empieza;
            string sq = p.Sq;
            if (sq == st) return Suena1;
            if (p.Ultima && sq.Length >= 2 && st.StartsWith(sq, StringComparison.Ordinal)) return SuenaPrefijo;
            if (si != null && sq.Length >= 4)
            {
                if (sq == si) return InglesIgual;
                if (p.Ultima && si.StartsWith(sq, StringComparison.Ordinal)) return InglesPrefijo;
            }
            int f = Faltas(q.Length);
            if (f > 0)
            {
                int d = Distancia(q, t, f);
                if (d <= f) return d == 1 ? Falta1 : Falta2;
                if (sq.Length >= 4 && Distancia(sq, st, 1) <= 1) return FaltaSuena;
                if (p.Ultima && t.Length > q.Length && Distancia(q, q.Length, t, q.Length, 1) <= 1) return FaltaMedio;
            }
            if (q.Length >= 4 && t.IndexOf(q, StringComparison.Ordinal) >= 0) return Dentro;
            return Nada;
        }
        // comodo para lo que no tiene la palabra preparada (pruebas, comprobaciones sueltas)
        internal static byte Casa(string q, string t, bool ultima)
        {
            string st = Suena(t), si = Ingles(t);
            return Casa(new Palabra(q, ultima), t, st, si != st ? si : null);
        }
    }
}
