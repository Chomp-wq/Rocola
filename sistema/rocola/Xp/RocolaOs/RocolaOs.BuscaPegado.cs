// LO ESCRITO TODO JUNTO (clave «busca_pegado», encendida; apagada, como la 68): «losbukis», «acdc», «blink182», «sodastereo». El motor ya encontraba al ARTISTA por su nombre
// sin espacios (RangoPeg), pero no sus canciones, y el celular no ensenaba ni al artista: la busqueda salia vacia teniendo la musica. Aqui lo junto se separa ANTES de buscar,
// como lo separa el nombre de verdad que hay en la biblioteca, y de ahi en adelante es la misma busqueda que con espacios.
// Solo si lo escrito no es una palabra de la musica ni el principio de una (lo que ya encontraba algo tal cual sale igual). El nombre tiene que EMPEZAR asi (se salta el
// numero de pista): entero desde 3 letras («acdc»); a medias, desde 5 («sodaste»); y las siglas letra por letra («pyt», «ado»).
#if ROCOLA_GPU
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsBuscaPegado
    {
        internal const string Clave = "busca_pegado";
        internal static bool? PruebaVa;
        internal static bool Va { get { return PruebaVa ?? RocolaOs.Encendida(Clave); } }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = Clave, Que = "buscar un nombre escrito todo junto («losbukis», «acdc») encuentra lo mismo que con espacios", DeFabrica = true });
            RocolaOsOrdenes.Si("--prueba-busca-pegado", RocolaOsBuscaPegadoPrueba.Prueba);
        }

        // lo ultimo que se miro: la misma pregunta la hacen el hilo de las sugerencias, el del celular y la pantalla
        private sealed class Visto { internal B2Indice Ix; internal string Texto, Sale; internal bool Entero; }
        private static Visto visto;

        // lo escrito (ya limpio) con lo junto separado, o lo mismo. entero: lo separado es un nombre completo (para Spotify se manda separado; a medias, como se escribio)
        internal static string Separa(string limpio, out bool entero)
        {
            entero = true;
            B2Indice ix = RocolaOsBuscador2.Local;
            if (string.IsNullOrEmpty(limpio) || limpio.Length < 3 || ix == null || ix.N == 0 || !Va) return limpio;
            Visto v = Volatile.Read(ref visto);
            if (v != null && ReferenceEquals(v.Ix, ix) && v.Texto == limpio) { entero = v.Entero; return v.Sale; }
            string[] t = limpio.Split(' '); bool cambio = false;
            for (int i = 0; i < t.Length; i++)
            {
                bool e; string s = ix.Despega(t[i], i == t.Length - 1, out e);
                if (s != null) { t[i] = s; cambio = true; if (!e || t.Length > 1) entero = false; }   // (la 70) con varias palabras, a Spotify como se escribio: «ramon ayala» se iba como «ram on ayala» si «Ram On» esta en la musica
            }
            string sale = cambio ? string.Join(" ", t) : limpio;
            Volatile.Write(ref visto, new Visto { Ix = ix, Texto = limpio, Sale = sale, Entero = entero });
            return sale;
        }
        internal static string Separa(string limpio) { bool e; return Separa(limpio, out e); }
        internal static void Olvida(B2Indice ix) { Visto v = Volatile.Read(ref visto); if (v != null && !ReferenceEquals(v.Ix, ix)) Volatile.Write(ref visto, null); }   // (que lo recordado no deje vivo el indice viejo)
    }

    internal sealed partial class B2Indice
    {
        // q (una palabra escrita) separada como el nombre que empieza asi, o null. Solo lee lo fijo del indice: de cualquier hilo y sin el Cerrojo
        internal string Despega(string q, bool ultima, out bool entero)
        {
            entero = false;
            int L = q.Length; if (L < 3 || L > 40) return null;
            int lo, hi; Rango(ordTxt, Txt, q, out lo, out hi);
            if (lo < hi) return null;                                     // es una palabra de la musica, o su principio
            int mejorP = -1, mejorVale = 0; float mejorFama = 0; float[] fama = Fama;
            for (int k = L - 1; k >= 1; k--)
            {
                int w = PalabraJusta(q, k); if (w < 0) continue;          // la primera palabra del nombre: las k primeras letras
                for (int e = postIni[w]; e < postIni[w + 1]; e++)
                {
                    int it = post[e]; if (it < 0) break;
                    int p = Off[it], n = (int)(Cnt[it] & 255);
                    if (n < 2) continue;
                    if (Pal[p] != w) { if (n < 3 || Pal[p + 1] != w || !EsPista(Txt[Pal[p]])) continue; p++; n--; }   // («01 Hotel California»)
                    int vale = Junta(q, p, n, ultima); if (vale == 0) continue;
                    if (vale > mejorVale || (vale == mejorVale && fama[it] > mejorFama)) { mejorVale = vale; mejorFama = fama[it]; mejorP = p; }
                }
            }
            if (mejorP < 0) return null;
            entero = mejorVale == 3;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(L + 8);
            for (int i = 0, p = mejorP; i < L; p++) { int m = Math.Min(Txt[Pal[p]].Length, L - i); if (i > 0) sb.Append(' '); sb.Append(q, i, m); i += m; }
            return sb.ToString();
        }
        // 0: no es ese nombre; 1: a media palabra; 2: justo hasta el final de una palabra; 3: el nombre entero
        private int Junta(string q, int p, int n, bool ultima)
        {
            int i = 0, m = 0, corta = 9; bool siglas = true, justo = true;
            while (i < q.Length)
            {
                if (m >= n) return 0;
                string t = Txt[Pal[p + m]]; int c = Math.Min(t.Length, q.Length - i);
                if (string.CompareOrdinal(t, 0, q, i, c) != 0) return 0;
                if (c < t.Length) { justo = false; corta = c; }
                if (t.Length > 1) siglas = false;
                i += c; m++;
            }
            if (m < 2) return 0;
            if (justo && m == n) return 3;
            if (justo && siglas && m >= 3) return 2;
            if (!justo && m == 2 && Txt[Pal[p]].Length == 1) return 0;   // «amanda» no es «A Mandar»
            // a media palabra, con 3 letras o mas de ella: «quero» (quiero, mal escrito) no es «Que Romantico» (revision de la 70)
            return q.Length >= 5 && corta >= 3 && (justo || ultima) ? (justo ? 2 : 1) : 0;
        }
        private static bool EsPista(string t) { if (t.Length > 3) return false; foreach (char c in t) if (!char.IsAsciiDigit(c)) return false; return true; }
        // el numero de la palabra que es justo las k primeras letras de q, o -1
        private int PalabraJusta(string q, int k)
        {
            int a = 0, b = ordTxt.Length;
            while (a < b)
            {
                int m = (a + b) >> 1; string t = Txt[ordTxt[m]];
                int d = string.CompareOrdinal(t, 0, q, 0, Math.Min(t.Length, k)); if (d == 0) d = t.Length - k;
                if (d == 0) return ordTxt[m];
                if (d < 0) a = m + 1; else b = m;
            }
            return -1;
        }
    }
}
#endif
