// EL BUSCADOR NUEVO, EL INDICE Y LA CUENTA (Rocola OS; rediseno del buscador del 1-12-2026, encargo M): un conjunto de cosas con nombre (artistas,
// discos y canciones; cada una con su nombre, su artista, su disco y su genero) puesto en palabras distintas, y la cuenta de motor.js (puntua/busca)
// hecha sin recorrer todas las cosas: cada palabra escrita se compara una vez con las palabras DISTINTAS (lo recuerda de una tecla a la siguiente) y de
// ahi se salta, por las listas de cada palabra, a las cosas que la tienen; solo esas se puntuan. Mismas reglas y mismos pesos que motor.js; lo que
// cambia (los campos del disco y el genero, el orden por lo pedido) se dice en RocolaOs.Buscador2.cs.
// Sin Form1 ni archivos (la orden --prueba-buscador2 lo compila con todo el programa pero lo usa solo). Una busqueda a la vez por indice (un cerrojo).
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    // UNA COSA QUE CASO: lo que hace falta de ella para ordenar, filtrar y sugerir
    internal struct B2Hit
    {
        internal B2Indice Ix; internal int It; internal double Rel, Pts; internal bool Exacto; internal int EnNombre; internal byte Tipo;
        internal bool Faltan;   // (la 65) caso sin todas las palabras importantes (dos de cada tres)
    }

    // LO QUE CONTESTA UNA BUSQUEDA (de motor.js busca(), sin lo de armar la lista final)
    internal sealed class B2Analisis
    {
        internal B2Indice Ix;
        internal int Total;                      // cuantas casaron (ya sin lo dudoso)
        internal B2Hit[] Top = new B2Hit[0];     // las mejores, en orden (hasta lo que se pidio)
        internal B2Hit Mejor; internal bool HayMejor;
        internal bool AlgunExacto;               // alguna casa literal (sin faltas ni sonidos ni «dentro»)
        internal B2Hit ArtistaCerca; internal bool HayArtistaCerca;   // el artista de mejor puntaje con relevancia de 0,9 o mas
        internal B2Hit[] Artistas = new B2Hit[0], Otros = new B2Hit[0];   // para sugerir: los que casaron en su NOMBRE, mejores primero
        internal int[] Todos = new int[0]; internal int NTodos;   // todas las que casaron (sus numeros, sin orden: un arreglo que el indice reusa en la siguiente busqueda)
        internal int Tipo0, Tipo1, Tipo2;        // (la 65) cuantas de las que casaron son artistas, discos y canciones (para los botones del filtro)
        internal B2Hit[] Aparte; internal int AparteTipo = -1;   // (la 67) las mejores solo de un tipo, sacadas en la MISMA vuelta (null: no se pidieron)
        internal static readonly B2Analisis Vacio = new B2Analisis();
    }

    // LO ESCRITO, ya preparado (limpio, con el apodo y partido en palabras)
    internal sealed class B2Consulta
    {
        internal string Texto;                   // lo escrito limpio y con el apodo aplicado: lo que se busca
        internal string Limpio;                  // lo escrito limpio
        internal string Apodo;                   // el nombre de verdad que puso un apodo, o null
        internal string[] Qs;                    // sus palabras (hasta 8)
        internal RocolaOsBuscador2Texto.Palabra[] P;
        internal bool[] Vacia;                   // la palabra sobra (si hay mas)
        internal int Importantes, Minimo;
        internal string Junto;                   // sin espacios (las pegadas)
        internal string ParaSpotify;             // se separo a medias (RocolaOs.BuscaPegado.cs): a Spotify, como se escribio
        internal bool Vacio { get { return Qs.Length == 0; } }
    }

    internal sealed partial class B2Indice
    {
        internal int FamaVer;   // (la 67, tercera vuelta) sube con cada fama nueva (los dos arreglos de Fama se turnan: cual es no dice si cambio)
        internal const int MaxQ = 8, MaxCampo0 = 30, MaxCampo1 = 12, MaxCampo2 = 10, MaxCampo3 = 8;
        internal static readonly double[] PesoCampo = { 1.0, 0.9, 0.6, 0.55 };   // nombre, artista, disco, genero

        // ---------- las palabras distintas ----------
        internal string[] Txt, Son, Ing;         // Ing es null si suena (en ingles) igual que Son
        internal uint[] MTxt, MSon;
        internal int NPal;
        private int[] ordTxt, ordSon, ordIng;    // los numeros de palabra por orden de Txt, de Son y de Ing (solo las que tienen)
        private int[] porLargoIni, porLargo;     // las palabras por largo de Txt (para las faltas)
        private int[] porLargoSonIni, porLargoSon;
        // ---------- las cosas ----------
        internal int N;
        internal byte[] Tipo;                    // 0 artista, 1 disco, 2 cancion
        internal float[] Fama;                   // 0 a 150 (la misma escala de fama * 1,5 de motor.js)
        internal bool[] Tuyo;                    // esta en el disco de la rocola (suma 25)
        internal int[] Off; internal uint[] Cnt; internal int[] Pal;   // sus palabras: campos 0 a 3 seguidos, 8 bits cada uno
        internal int[] Dueno;                    // el artista de una cancion o un disco (su numero de cosa) o -1
        private int[] postIni, post;
        private int[] pegIt;   // las cosas de nombre de varias palabras, por orden de su nombre pegado (sin espacios): no se guarda la cadena
        // quien le pone nombre a una cosa (para desempatar, sugerir y corregir): lo da quien arma el indice
        internal Func<int, string> NombreDe, DeDe;
        internal Func<int[]> LugaresYa; private int[] lugares; private B2Indice origen;   // (la 68) el orden por nombre que vale ahora, o null (RocolaOs.Buscador2Puestos.cs); lugares: solo mientras se busca, con el Cerrojo

        // ---------- lo que se recuerda de una busqueda a la otra ----------
        private byte[][] slot; private string[] slotQ; private bool[] slotUlt; private int[][] slotTocadas; private int[] slotN;
        private int[] visto; private int sello;
        private int[] cand; private int[] pegSello; private int pegMarca;
        private int[] todosBuf;
        private int[] hIt; private double[] hRel, hPts; private byte[] hFlag; private int nh;   // lo puntuado de esta busqueda
        internal object Cerrojo = new object();   // (la 68) no readonly: cada gemelo lleva el suyo
        // para medir
        internal long Escaneos; internal long TicksEscaneo; internal int UltCandidatos, UltAciertos;

        // =========================================================== armar ===========================================================
        internal sealed class Armador
        {
            private readonly Dictionary<string, int> ids = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly Dictionary<string, int>.AlternateLookup<ReadOnlySpan<char>> idsSpan;   // (la 55, P2) buscar la palabra sin armar su cadena (solo las nuevas la arman)
            internal Armador() { idsSpan = ids.GetAlternateLookup<ReadOnlySpan<char>>(); }
            private readonly List<string> palabras = new List<string>();
            private int[] pal = new int[1024]; private int npal;
            private int[] off = new int[256]; private uint[] cnt = new uint[256]; private byte[] tipo = new byte[256]; private float[] fama = new float[256]; private bool[] tuyo = new bool[256];
            private int[] dueno = new int[256];
            private int n;
            // f0 a f3: ya limpios (palabras con un espacio); null o "" si no hay
            internal int Agrega(int tipoCosa, float famaCosa, bool esTuyo, string f0, string f1, string f2, string f3)
            {
                if (n == tipo.Length)
                {
                    int g = n * 2;
                    Array.Resize(ref off, g); Array.Resize(ref cnt, g); Array.Resize(ref tipo, g); Array.Resize(ref fama, g); Array.Resize(ref tuyo, g); Array.Resize(ref dueno, g);
                }
                off[n] = npal; tipo[n] = (byte)tipoCosa; fama[n] = famaCosa; tuyo[n] = esTuyo; dueno[n] = -1;
                uint c0 = Mete(f0, MaxCampo0), c1 = Mete(f1, MaxCampo1), c2 = Mete(f2, MaxCampo2), c3 = Mete(f3, MaxCampo3);
                cnt[n] = c0 | (c1 << 8) | (c2 << 16) | (c3 << 24);
                return n++;
            }
            internal void PonDueno(int cosa, int artista) { dueno[cosa] = artista; }
            private uint Mete(string f, int tope)
            {
                if (string.IsNullOrEmpty(f)) return 0;
                uint k = 0; int i = 0, L = f.Length;
                while (i < L && k < tope)
                {
                    while (i < L && f[i] == ' ') i++;
                    if (i >= L) break;
                    int j = i; while (j < L && f[j] != ' ') j++;
                    ReadOnlySpan<char> ws = f.AsSpan(i, j - i);
                    int id;
                    if (!idsSpan.TryGetValue(ws, out id)) { string w = ws.ToString(); id = palabras.Count; ids[w] = id; palabras.Add(w); }
                    if (npal == pal.Length) Array.Resize(ref pal, npal * 2);
                    pal[npal++] = id; k++;
                    i = j;
                }
                return k;
            }
            internal B2Indice Cierra()
            {
                B2Indice x = new B2Indice();
                x.N = n; x.Tipo = Cortada(tipo, n); x.Fama = Cortada(fama, n); x.Tuyo = Cortada(tuyo, n); x.Off = Cortada(off, n); x.Cnt = Cortada(cnt, n); x.Dueno = Cortada(dueno, n);
                x.Pal = Cortada(pal, npal);
                x.Txt = palabras.ToArray(); x.NPal = x.Txt.Length;
                x.ArmaPalabras();
                x.ArmaListas();
                return x;
            }
            private static T[] Cortada<T>(T[] a, int n) { T[] r = new T[n]; Array.Copy(a, r, n); return r; }
        }

        // lo que se calcula de cada palabra distinta
        private void ArmaPalabras()
        {
            int np = NPal;
            Son = new string[np]; Ing = new string[np]; MTxt = new uint[np]; MSon = new uint[np];
            for (int w = 0; w < np; w++)
            {
                string t = Txt[w], s = RocolaOsBuscador2Texto.Suena(t), i = RocolaOsBuscador2Texto.Ingles(t);
                Son[w] = s == t ? t : s; Ing[w] = i != s ? i : null;
                MTxt[w] = RocolaOsBuscador2Texto.Mascara(t); MSon[w] = RocolaOsBuscador2Texto.Mascara(s);
            }
            ordTxt = Orden(Txt, null); ordSon = Orden(Son, null); ordIng = Orden(Ing, Ing);
            // por largo (Txt y Son): para las faltas
            int maxL = 0, maxS = 0;
            for (int w = 0; w < np; w++) { if (Txt[w].Length > maxL) maxL = Txt[w].Length; if (Son[w].Length > maxS) maxS = Son[w].Length; }
            PorLargo(Txt, maxL, out porLargoIni, out porLargo);
            PorLargo(Son, maxS, out porLargoSonIni, out porLargoSon);
        }
        private static void PorLargo(string[] a, int max, out int[] ini, out int[] lista)
        {
            ini = new int[max + 2];
            for (int w = 0; w < a.Length; w++) ini[a[w].Length + 1]++;
            for (int L = 1; L < ini.Length; L++) ini[L] += ini[L - 1];
            lista = new int[a.Length]; int[] pos = new int[max + 1];
            for (int L = 0; L <= max; L++) pos[L] = ini[L];
            for (int w = 0; w < a.Length; w++) lista[pos[a[w].Length]++] = w;
        }
        // los numeros de palabra por orden de su cadena (las que no tienen, con una lista «solo», se saltan)
        private static int[] Orden(string[] a, string[] solo)
        {
            int c = 0;
            for (int w = 0; w < a.Length; w++) if (solo == null || solo[w] != null) c++;
            int[] ids = new int[c]; string[] keys = new string[c]; int k = 0;
            for (int w = 0; w < a.Length; w++) if (solo == null || solo[w] != null) { ids[k] = w; keys[k] = a[w]; k++; }
            Array.Sort(keys, ids, StringComparer.Ordinal);
            return ids;
        }
        private void ArmaListas()
        {
            // las cosas de cada palabra
            postIni = new int[NPal + 1];
            for (int i = 0; i < Pal.Length; i++) postIni[Pal[i] + 1]++;
            for (int w = 0; w < NPal; w++) postIni[w + 1] += postIni[w];
            post = new int[Pal.Length]; int[] pos = new int[NPal];
            Array.Copy(postIni, pos, NPal);
            for (int it = 0; it < N; it++)
            {
                int a = Off[it], b = it + 1 < N ? Off[it + 1] : Pal.Length;
                int ult = -1;
                for (int k = a; k < b; k++) { int w = Pal[k]; if (w == ult) continue; post[pos[w]++] = it; ult = w; }
            }
            // postIni apunta el principio; el fin real puede quedar antes si hubo repetidas seguidas: se guarda con los rellenos en -1
            for (int w = 0; w < NPal; w++) for (int k = pos[w]; k < postIni[w + 1]; k++) post[k] = -1;
            // los nombres de varias palabras, pegados: las cosas por orden de su nombre sin espacios (se compara palabra por palabra, sin guardar la cadena)
            List<int> its = new List<int>();
            for (int it = 0; it < N; it++) if ((Cnt[it] & 255) >= 2) its.Add(it);
            pegIt = its.ToArray();
            Array.Sort(pegIt, CmpJuntos);
            ArmaMemoria();
        }
        // (la 55, P2) lo que se recuerda de una busqueda a la otra: arreglos del tamano de la biblioteca, vacios; los pide ArmaListas y la lectura del indice guardado
        private void ArmaMemoria()
        {
            int cp = N;
            visto = new int[cp]; cand = new int[Math.Max(16, cp)]; pegSello = new int[cp];
            hIt = new int[Math.Max(16, Math.Min(cp, 4096))]; hRel = new double[hIt.Length]; hPts = new double[hIt.Length]; hFlag = new byte[hIt.Length];
            slot = new byte[MaxQ][]; slotQ = new string[MaxQ]; slotUlt = new bool[MaxQ]; slotTocadas = new int[MaxQ][]; slotN = new int[MaxQ];
        }

        // (la 68) OTRO LECTOR DEL MISMO INDICE: comparte todo lo fijo (palabras, listas, cosas) y lleva sus propios apuntes y su cerrojo; asi quien busca de fondo
        // (el celular) nunca hace esperar a la tecla de la pantalla. La fama es la que se le da (la publicada en ese momento)
        internal B2Indice Gemelo()
        {
            B2Indice g = (B2Indice)MemberwiseClone();
            g.origen = this; g.lugares = null; g.Cerrojo = new object(); g.sello = 0; g.pegMarca = 0; g.todosBuf = null; g.nh = 0;
            g.cortoTop = new int[64]; g.cortoAparte = new int[0]; g.cortoArts = new int[12]; g.cortoOtros = new int[12];
            g.ArmaMemoria();
            return g;
        }

        // la memoria que ocupa lo armado (aproximada, en bytes): las cadenas cuentan 2 bytes por letra y 26 de cabecera
        internal long Bytes()
        {
            long b = 0;
            for (int w = 0; w < NPal; w++)
            {
                b += 26 + 2L * Txt[w].Length + 8; b += 26 + 2L * Son[w].Length + 8;
                if (Ing[w] != null) b += 26 + 2L * Ing[w].Length;
            }
            b += (long)NPal * (4 + 4 + 4) + (long)NPal * 4 * 3 + (long)NPal * 4 * 2;
            b += (long)N * (1 + 4 + 1 + 4 + 4 + 4 + 4 + 4 + 4 + 4) + (long)Pal.Length * 4 * 2;
            b += (long)pegIt.Length * 4;
            for (int j = 0; j < MaxQ; j++) if (slot[j] != null) b += NPal;
            return b;
        }

        // =========================================================== preparar lo escrito ===========================================================
        // Las palabras de lo escrito (ya limpio y con su apodo) hasta MaxQ
        internal static B2Consulta Prepara(string limpio, string texto, string apodo)
        {
            B2Consulta c = new B2Consulta { Limpio = limpio, Texto = texto, Apodo = apodo };
            string[] qs = texto.Length == 0 ? new string[0] : texto.Split(' ');
            if (qs.Length > MaxQ) { Array.Resize(ref qs, MaxQ); c.Texto = string.Join(" ", qs); }
            c.Qs = qs; c.P = new RocolaOsBuscador2Texto.Palabra[qs.Length]; c.Vacia = new bool[qs.Length];
            int n = qs.Length, imp = 0;
            for (int j = 0; j < n; j++)
            {
                c.P[j] = new RocolaOsBuscador2Texto.Palabra(qs[j], j == n - 1);
                c.Vacia[j] = n > 1 && RocolaOsBuscador2Texto.EsVacia(qs[j]);
                if (!c.Vacia[j]) imp++;
            }
            c.Importantes = imp > 0 ? imp : 1;
            c.Minimo = c.Importantes >= 3 ? (int)Math.Ceiling(c.Importantes * 2.0 / 3.0) : c.Importantes;
            c.Junto = c.Texto.Replace(" ", "");
            return c;
        }

        // =========================================================== comparar con las palabras distintas ===========================================================
        // Para la palabra j de lo escrito: de cada palabra distinta, lo que casa (el codigo de Casa) en slot[j], y la lista de las que casan
        private void Escanea(int j, RocolaOsBuscador2Texto.Palabra p)
        {
            if (slot[j] != null && slotQ[j] == p.Q && slotUlt[j] == p.Ultima) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            byte[] s = slot[j];
            if (s == null) { s = new byte[NPal]; slot[j] = s; slotTocadas[j] = new int[256]; }
            int[] tc = slotTocadas[j]; int nt = slotN[j];
            for (int k = 0; k < nt; k++) s[tc[k]] = 0;
            nt = 0;
            slotQ[j] = p.Q; slotUlt[j] = p.Ultima;
            string q = p.Q, sq = p.Sq; int ql = q.Length; bool ult = p.Ultima;
            // 1. igual y 2. empieza (por orden de palabras)
            int lo, hi;
            bool prefTxt = ult || ql >= 3;
            Rango(ordTxt, Txt, q, out lo, out hi);
            for (int k = lo; k < hi; k++)
            {
                int w = ordTxt[k];
                bool igual = Txt[w].Length == ql;
                if (!igual && !prefTxt) break;              // (lo igual va primero en el rango: lo que sigue solo empieza igual)
                if (s[w] != 0) continue;
                Pon(s, ref tc, ref nt, w, igual ? RocolaOsBuscador2Texto.Igual : ult ? RocolaOsBuscador2Texto.EmpiezaUltima : RocolaOsBuscador2Texto.Empieza);
            }
            // 3. suena igual (y, a medio escribir, empieza igual)
            bool prefSon = ult && sq.Length >= 2;
            Rango(ordSon, Son, sq, out lo, out hi);
            for (int k = lo; k < hi; k++)
            {
                int w = ordSon[k];
                bool igual = Son[w].Length == sq.Length;
                if (!igual && !prefSon) break;
                if (s[w] != 0) continue;
                Pon(s, ref tc, ref nt, w, igual ? RocolaOsBuscador2Texto.Suena1 : RocolaOsBuscador2Texto.SuenaPrefijo);
            }
            // 4. como se oye en ingles (solo si su sonido es otro)
            if (sq.Length >= 4)
            {
                Rango(ordIng, Ing, sq, out lo, out hi);
                for (int k = lo; k < hi; k++)
                {
                    int w = ordIng[k];
                    bool igual = Ing[w].Length == sq.Length;
                    if (!igual && !ult) break;
                    if (s[w] != 0) continue;
                    Pon(s, ref tc, ref nt, w, igual ? RocolaOsBuscador2Texto.InglesIgual : RocolaOsBuscador2Texto.InglesPrefijo);
                }
            }
            // 5. con faltas
            int f = RocolaOsBuscador2Texto.Faltas(ql);
            if (f > 0)
            {
                uint mq = p.Mq;
                // 5a. letras cambiadas, de mas, de menos o volteadas, en el texto
                int la = Math.Max(0, ql - f), lb = Math.Min(porLargoIni.Length - 2, ql + f);
                for (int L = la; L <= lb; L++)
                    for (int k = porLargoIni[L]; k < porLargoIni[L + 1]; k++)
                    {
                        int w = porLargo[k];
                        if (s[w] != 0) continue;
                        if (RocolaOsBuscador2Texto.Cuenta(mq & ~MTxt[w]) > f) continue;
                        int d = RocolaOsBuscador2Texto.Distancia(q, ql, Txt[w], L, f);
                        if (d <= f) Pon(s, ref tc, ref nt, w, d == 1 ? RocolaOsBuscador2Texto.Falta1 : RocolaOsBuscador2Texto.Falta2);
                    }
                // 5b. una falta en como suena
                if (sq.Length >= 4)
                {
                    uint ms = p.Ms; int sl = sq.Length;
                    int la2 = Math.Max(0, sl - 1), lb2 = Math.Min(porLargoSonIni.Length - 2, sl + 1);
                    for (int L = la2; L <= lb2; L++)
                        for (int k = porLargoSonIni[L]; k < porLargoSonIni[L + 1]; k++)
                        {
                            int w = porLargoSon[k];
                            if (s[w] != 0) continue;
                            if (RocolaOsBuscador2Texto.Cuenta(ms & ~MSon[w]) > 1) continue;
                            if (RocolaOsBuscador2Texto.Distancia(sq, sl, Son[w], L, 1) <= 1) Pon(s, ref tc, ref nt, w, RocolaOsBuscador2Texto.FaltaSuena);
                        }
                }
                // 5c. a medio escribir y con una falta: el principio de la palabra, del largo de lo escrito, a una falta
                if (ult)
                {
                    for (int L = ql + 1; L < porLargoIni.Length - 1; L++)
                        for (int k = porLargoIni[L]; k < porLargoIni[L + 1]; k++)
                        {
                            int w = porLargo[k];
                            if (s[w] != 0) continue;
                            if (RocolaOsBuscador2Texto.Cuenta(mq & ~MTxt[w]) > 1) continue;   // (la 55, P2, BUSCA2) con una sola falta, a lo mas UNA letra distinta de lo escrito falta en la palabra: no se toca su texto
                            if (UnaFaltaIgualLargo(q, Txt[w], ql)) Pon(s, ref tc, ref nt, w, RocolaOsBuscador2Texto.FaltaMedio);
                        }
                }
            }
            // 6. dentro de la palabra
            if (ql >= 4)
            {
                uint mq = p.Mq;
                for (int w = 0; w < NPal; w++)
                {
                    if (s[w] != 0) continue;
                    if (Txt[w].Length <= ql || (mq & ~MTxt[w]) != 0) continue;
                    if (Txt[w].IndexOf(q, StringComparison.Ordinal) >= 0) Pon(s, ref tc, ref nt, w, RocolaOsBuscador2Texto.Dentro);
                }
            }
            slotTocadas[j] = tc; slotN[j] = nt;
            Escaneos++; TicksEscaneo += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
        }
        private static void Pon(byte[] s, ref int[] tc, ref int nt, int w, byte cod)
        {
            s[w] = cod;
            if (nt == tc.Length) Array.Resize(ref tc, nt * 2);
            tc[nt++] = w;
        }
        // q contra el principio de t del mismo largo: a una letra cambiada o dos vecinas volteadas (la distancia de motor.js con tope 1, de largos iguales)
        private static bool UnaFaltaIgualLargo(string q, string t, int n)
        {
            int i = 0;
            while (i < n && q[i] == t[i]) i++;
            if (i == n) return true;                                    // (igual: no pasa, ya era «empieza»)
            // una letra cambiada: el resto igual
            int k = i + 1;
            while (k < n && q[k] == t[k]) k++;
            if (k == n) return true;
            // dos vecinas volteadas
            if (i + 1 < n && q[i] == t[i + 1] && q[i + 1] == t[i])
            {
                int m = i + 2;
                while (m < n && q[m] == t[m]) m++;
                if (m == n) return true;
            }
            return false;
        }
        // las posiciones [lo, hi) de la lista por orden cuyas cadenas empiezan por p
        private static void Rango(int[] ord, string[] cad, string p, out int lo, out int hi)
        {
            int a = 0, b = ord.Length;
            while (a < b)
            {
                int m = (a + b) >> 1;
                if (CmpPrefijo(cad[ord[m]], p) < 0) a = m + 1; else b = m;
            }
            lo = a; b = ord.Length;
            while (a < b)
            {
                int m = (a + b) >> 1;
                if (CmpPrefijo(cad[ord[m]], p) <= 0) a = m + 1; else b = m;
            }
            hi = a;
        }
        // el principio de s (del largo de p) contra p
        private static int CmpPrefijo(string s, string p)
        {
            int n = Math.Min(s.Length, p.Length);
            for (int i = 0; i < n; i++) { int d = s[i] - p[i]; if (d != 0) return d; }
            return s.Length < p.Length ? -1 : 0;
        }

        // =========================================================== buscar ===========================================================
        private static readonly double[] KPeso = PesoCampo;

        // LA BUSQUEDA (motor.js busca): las cosas que casan, puntuadas, sin lo dudoso, y lo que hace falta de ellas
        //   topK: cuantas de las mejores se piden en orden; todos: si se pide la lista de todas las que casaron
        internal B2Analisis Busca(B2Consulta c, int topK, bool todos, int soloTipo = -1, int aparte = -1, int topAparte = 0, bool suya = false)   // (la 65) soloTipo: las mejores solo de ese tipo (el filtro)
        {
            lock (Cerrojo) { Func<int[]> ly = (origen ?? this).LugaresYa; lugares = ly != null ? ly() : null; try { B2Analisis r = BuscaYa(c, topK, todos, soloTipo, aparte, topAparte); if (suya && r.NTodos > 0) r.Todos = r.Todos.AsSpan(0, r.NTodos).ToArray(); return r; } finally { lugares = null; } }
        }
        private B2Analisis BuscaYa(B2Consulta c, int topK, bool todos, int soloTipo, int aparte, int topAparte)
        {
            int nq = c.Qs.Length;
            if (nq == 0 || N == 0) return B2Analisis.Vacio;
            for (int j = 0; j < nq; j++) Escanea(j, c.P[j]);
            // --- de que cosas se parte: basta mirar las de las palabras mas raras (si falta una palabra y sobra el resto, aun asi tiene que tener alguna de ellas) ---
            int k0 = c.Importantes, minimo = c.Minimo, necesitan = k0 - minimo + 1;
            int[] tam = new int[nq]; int[] quien = new int[nq]; int nImp = 0;
            for (int j = 0; j < nq; j++)
            {
                if (c.Vacia[j]) continue;
                long t = 0; int[] tc = slotTocadas[j]; int nt = slotN[j];
                for (int k = 0; k < nt; k++) { int w = tc[k]; t += postIni[w + 1] - postIni[w]; }
                tam[nImp] = (int)Math.Min(int.MaxValue, t); quien[nImp] = j; nImp++;
            }
            if (nImp == 0) return B2Analisis.Vacio;
            // los `necesitan` de menor tamano
            for (int a = 0; a < nImp; a++) for (int b = a + 1; b < nImp; b++) if (tam[b] < tam[a]) { int t = tam[a]; tam[a] = tam[b]; tam[b] = t; t = quien[a]; quien[a] = quien[b]; quien[b] = t; }
            int usar = Math.Min(necesitan, nImp);
            sello++; if (sello == int.MaxValue) { Array.Clear(visto, 0, visto.Length); Array.Clear(pegSello, 0, pegSello.Length); sello = 1; pegMarca = 0; }
            int nc = 0;
            for (int u = 0; u < usar; u++)
            {
                int j = quien[u]; int[] tc = slotTocadas[j]; int nt = slotN[j];
                for (int k = 0; k < nt; k++)
                {
                    int w = tc[k];
                    for (int e = postIni[w]; e < postIni[w + 1]; e++)
                    {
                        int it = post[e];
                        if (it < 0) break;
                        if (visto[it] == sello) continue;
                        visto[it] = sello; cand[nc++] = it;
                    }
                }
            }
            // --- las pegadas: «losbukis» es el principio de «los bukis» sin espacios ---
            bool pegadas = nq == 1 && c.Junto.Length >= 5;
            if (pegadas)
            {
                int lo, hi; RangoPeg(c.Junto, out lo, out hi);
                for (int k = lo; k < hi; k++)
                {
                    int it = pegIt[k];
                    pegSello[it] = sello;
                    if (visto[it] != sello) { visto[it] = sello; cand[nc++] = it; }
                }
            }
            // --- puntuar ---
            UltCandidatos = nc;
            nh = 0;
            double maxPts = double.NegativeInfinity; int maxH = -1;
            for (int ci = 0; ci < nc; ci++)
            {
                int it = cand[ci];
                double rel, pts; byte flag;
                if (!Puntua(c, it, pegadas && pegSello[it] == sello, out rel, out pts, out flag)) continue;
                if (nh == hIt.Length) CreceHits();
                hIt[nh] = it; hRel[nh] = rel; hPts[nh] = pts; hFlag[nh] = flag;
                if (maxH < 0 || Mejor(it, pts, hIt[maxH], maxPts)) { maxPts = pts; maxH = nh; }
                nh++;
            }
            UltAciertos = nh;
            B2Analisis r = new B2Analisis { Ix = this };
            if (nh == 0) return r;
            // --- lo dudoso (muy por debajo de lo mejor) no estorba ---
            double tope = hRel[maxH];
            B2Hit mejor = Hit(maxH); r.Mejor = mejor; r.HayMejor = true;
            // pasadas: la lista de las mejores, las de sugerir, el artista cercano y todas
            int total = 0; bool algunExacto = false;
            B2Hit[] top = new B2Hit[Math.Min(topK, nh)]; int ntop = 0;
            B2Hit[] arts = new B2Hit[12], otros = new B2Hit[12]; int na = 0, no = 0, cerca = -1;
            if (cortoTop.Length < top.Length) cortoTop = new int[Math.Max(64, top.Length)];
            // (la 67) aparte: ademas, las `topAparte` mejores de ese tipo, sin puntuar todo otra vez (la pestana «Canciones» del celular); lo demas sale igual
            B2Hit[] ap = aparte >= 0 && !PruebaVieja ? new B2Hit[Math.Min(topAparte, nh)] : null; int nap = 0;
            if (ap != null && cortoAparte.Length < ap.Length) cortoAparte = new int[ap.Length];
            int[] lista = null; if (todos) { if (todosBuf == null || todosBuf.Length < nh) todosBuf = new int[Math.Max(64, nh + nh / 2)]; lista = todosBuf; }
            for (int h = 0; h < nh; h++)
            {
                bool exacto = (hFlag[h] & 1) != 0;
                if (!(hRel[h] >= tope - 0.42 || exacto)) continue;
                if (exacto) algunExacto = true;
                if (lista != null) lista[total] = hIt[h];
                total++;
                if (!PruebaVieja)
                {   // (la 65, J-3) LAS LISTAS CORTAS POR SU NUMERO: se ordenan numeros (el lugar en hIt) y las tarjetas se arman al final, solo las que
                    // quedaron. Antes cada una de las miles que casan se armaba entera y se corria por la lista comparando nombres uno por uno
                    byte tx = Tipo[hIt[h]];
                    if (tx == 2) r.Tipo2++; else if (tx == 1) r.Tipo1++; else r.Tipo0++;
                    if (top.Length > 0 && (soloTipo < 0 || tx == soloTipo)) InsertaN(cortoTop, top.Length, ref ntop, h);
                    if (ap != null && tx == aparte && ap.Length > 0) InsertaN(cortoAparte, ap.Length, ref nap, h);
                    if (((hFlag[h] >> 1) & 63) > 0) { if (tx == 0) InsertaN(cortoArts, arts.Length, ref na, h); else InsertaN(cortoOtros, otros.Length, ref no, h); }
                    if (tx == 0 && hRel[h] >= 0.9 && (cerca < 0 || Mejor(hIt[h], hPts[h], hIt[cerca], hPts[cerca]))) cerca = h;
                    continue;
                }
                B2Hit x = Hit(h);
                if (x.Tipo == 2) r.Tipo2++; else if (x.Tipo == 1) r.Tipo1++; else r.Tipo0++;
                if (top.Length > 0 && (soloTipo < 0 || x.Tipo == soloTipo)) Inserta(top, ref ntop, x);
                if (x.EnNombre > 0)
                {
                    if (x.Tipo == 0) Inserta(arts, ref na, x); else Inserta(otros, ref no, x);
                }
                if (x.Tipo == 0 && x.Rel >= 0.9 && (!r.HayArtistaCerca || Mejor(x, r.ArtistaCerca))) { r.ArtistaCerca = x; r.HayArtistaCerca = true; }
            }
            if (!PruebaVieja)
            {
                for (int i = 0; i < ntop; i++) top[i] = Hit(cortoTop[i]);
                if (ap != null) { for (int i = 0; i < nap; i++) ap[i] = Hit(cortoAparte[i]); r.Aparte = Corta(ap, nap); r.AparteTipo = aparte; }
                for (int i = 0; i < na; i++) arts[i] = Hit(cortoArts[i]);
                for (int i = 0; i < no; i++) otros[i] = Hit(cortoOtros[i]);
                if (cerca >= 0) { r.ArtistaCerca = Hit(cerca); r.HayArtistaCerca = true; }
            }
            r.Total = total; r.AlgunExacto = algunExacto;
            r.Top = ntop == top.Length ? top : Corta(top, ntop);
            r.Artistas = Corta(arts, na); r.Otros = Corta(otros, no);
            if (lista != null) { r.Todos = lista; r.NTodos = total; }
            return r;
        }
        private static B2Hit[] Corta(B2Hit[] a, int n) { if (n == a.Length) return a; B2Hit[] r = new B2Hit[n]; Array.Copy(a, r, n); return r; }
        private B2Hit Hit(int h)
        {
            return new B2Hit { Ix = this, It = hIt[h], Rel = hRel[h], Pts = hPts[h], Exacto = (hFlag[h] & 1) != 0, EnNombre = (hFlag[h] >> 1) & 63, Faltan = (hFlag[h] & 128) != 0, Tipo = Tipo[hIt[h]] };
        }
        private void CreceHits()
        {
            int g = hIt.Length * 2;
            Array.Resize(ref hIt, g); Array.Resize(ref hRel, g); Array.Resize(ref hPts, g); Array.Resize(ref hFlag, g);
        }
        // a es mejor que b: mas puntos; a igualdad, el artista antes que el disco y este antes que la cancion; a igualdad, por nombre (o por su numero)
        private bool Mejor(int itA, double ptsA, int itB, double ptsB)
        {
            if (ptsA != ptsB) return ptsA > ptsB;
            if (Tipo[itA] != Tipo[itB]) return Tipo[itA] < Tipo[itB];
            if (NombreDe != null)
            {
                int[] pn = lugares;   // (la 68) el lugar de cada una por su nombre, ya ordenado de fondo; -1: se compara su nombre, como antes
                if (pn != null) { int la = pn[itA], lb = pn[itB]; if (la >= 0 && lb >= 0) return la != lb ? la < lb : itA < itB; }
                int d = string.Compare(NombreDe(itA), NombreDe(itB), StringComparison.OrdinalIgnoreCase);
                if (d != 0) return d < 0;
            }
            return itA < itB;
        }
        internal static bool Mejor(B2Hit a, B2Hit b)
        {
            if (a.Pts != b.Pts) return a.Pts > b.Pts;
            if (a.Tipo != b.Tipo) return a.Tipo < b.Tipo;
            if (ReferenceEquals(a.Ix, b.Ix)) return a.Ix.Mejor(a.It, a.Pts, b.It, b.Pts);
            return false;   // (de dos indices: gana el de antes)
        }
        // (la 65) la lista corta de numeros: el mismo orden que Inserta (Mejor nunca empata: al final decide el numero de la cosa), buscando el lugar por
        // mitades (7 comparaciones y no 64: a puntos iguales se comparan los nombres). Bajo el Cerrojo de Busca, como todo lo de aqui
        internal static bool PruebaVieja;   // (--prueba-busca65 igual: la forma de antes, para compararlas)
        private int[] cortoTop = new int[64], cortoAparte = new int[0];
        private int[] cortoArts = new int[12], cortoOtros = new int[12];
        private void InsertaN(int[] l, int cap, ref int n, int h)
        {
            int it = hIt[h]; double pts = hPts[h];
            if (n == cap) { int u = l[cap - 1]; if (!Mejor(it, pts, hIt[u], hPts[u])) return; }
            int a = 0, b = n == cap ? cap - 1 : n;
            int fin = b;
            while (a < b) { int m = (a + b) >> 1, u = l[m]; if (Mejor(it, pts, hIt[u], hPts[u])) b = m; else a = m + 1; }
            if (fin > a) Array.Copy(l, a, l, a + 1, fin - a);
            l[a] = h; if (n < cap) n++;
        }
        // pone x en la lista corta por orden (si cabe o mejora al peor)
        private static void Inserta(B2Hit[] lista, ref int n, B2Hit x)
        {
            int cap = lista.Length;
            if (n == cap && !Mejor(x, lista[cap - 1])) return;
            int j = n < cap ? n++ : cap - 1;
            while (j > 0 && Mejor(x, lista[j - 1])) { lista[j] = lista[j - 1]; j--; }
            lista[j] = x;
        }
        private void RangoPeg(string p, out int lo, out int hi)
        {
            int a = 0, b = pegIt.Length;
            while (a < b) { int m = (a + b) >> 1; if (CmpPrefijoJunto(pegIt[m], p) < 0) a = m + 1; else b = m; }
            lo = a; b = pegIt.Length;
            while (a < b) { int m = (a + b) >> 1; if (CmpPrefijoJunto(pegIt[m], p) <= 0) a = m + 1; else b = m; }
            hi = a;
        }
        // el nombre de una cosa sin espacios, contra otra (palabra por palabra, sin armar la cadena); lo corto antes
        private int CmpJuntos(int a, int b)
        {
            int oa = Off[a], na = (int)(Cnt[a] & 255), ob = Off[b], nb = (int)(Cnt[b] & 255);
            int wa = 0, ia = 0, wb = 0, ib = 0; string sa = Txt[Pal[oa]], sb = Txt[Pal[ob]];
            while (true)
            {
                while (sa != null && ia >= sa.Length) { wa++; if (wa >= na) sa = null; else { sa = Txt[Pal[oa + wa]]; ia = 0; } }
                while (sb != null && ib >= sb.Length) { wb++; if (wb >= nb) sb = null; else { sb = Txt[Pal[ob + wb]]; ib = 0; } }
                if (sa == null || sb == null) return (sa == null ? 0 : 1) - (sb == null ? 0 : 1);
                int d = sa[ia] - sb[ib]; if (d != 0) return d;
                ia++; ib++;
            }
        }
        // el principio del nombre sin espacios (del largo de p) contra p
        private int CmpPrefijoJunto(int it, string p)
        {
            int o = Off[it], n = (int)(Cnt[it] & 255), w = 0, i = 0, k = 0; string s = Txt[Pal[o]];
            while (k < p.Length)
            {
                while (s != null && i >= s.Length) { w++; if (w >= n) s = null; else { s = Txt[Pal[o + w]]; i = 0; } }
                if (s == null) return -1;
                int d = s[i] - p[k]; if (d != 0) return d;
                i++; k++;
            }
            return 0;
        }

        // LOS PUNTOS DE UNA COSA para lo escrito (motor.js puntua): false si no casa. flag: bit 0 exacto, el resto cuantas palabras casaron en su nombre
        private bool Puntua(B2Consulta c, int it, bool pegada, out double rel, out double pts, out byte flag)
        {
            rel = 0; pts = 0; flag = 0;
            uint cnt = Cnt[it]; int n0 = (int)(cnt & 255), n1 = (int)((cnt >> 8) & 255), n2 = (int)((cnt >> 16) & 255), n3 = (int)(cnt >> 24);
            int o = Off[it]; int tipo = Tipo[it];
            bool tuyo = Tuyo[it]; double fama = Fama[it];
            // PEGADAS: lo escrito sin espacios es el principio del nombre sin espacios (y no el de su primera palabra)
            if (pegada && n0 > 1 && !Txt[Pal[o]].StartsWith(c.Junto, StringComparison.Ordinal))
            { rel = 0.86; pts = 860 + fama; if (tuyo) pts += 25; if (tipo == 0) pts += 40; flag = 1 | (1 << 1); return true; }
            int nq = c.Qs.Length;
            ulong usadas = 0; double suma = 0, peso = 0; int casadas = 0, enNombre = 0; bool falta = false, suena = false, dentro = false;
            int fin1 = n0 + n1, fin2 = fin1 + n2, fin3 = fin2 + n3;
            for (int j = 0; j < nq; j++)
            {
                byte[] sj = slot[j];
                double mejor = 0; byte mc = 0; int mk = -1, mf = 0;
                int campo = 0, limite = n0;
                for (int k = 0; k < fin3; k++)
                {
                    while (k >= limite) { campo++; limite = campo == 1 ? fin1 : campo == 2 ? fin2 : fin3; }
                    byte cod = sj[Pal[o + k]];
                    if (cod == 0) continue;
                    double v = RocolaOsBuscador2Texto.Puntaje[cod] * KPeso[campo] * (((usadas >> k) & 1UL) != 0 ? 0.6 : 1.0);
                    if (v > mejor) { mejor = v; mc = cod; mk = k; mf = campo; }
                }
                double p = c.Vacia[j] ? 0.35 : 1;
                peso += p;
                if (mejor > 0)
                {
                    suma += mejor * p;
                    if (!c.Vacia[j]) casadas++;
                    usadas |= 1UL << mk;
                    byte cm = RocolaOsBuscador2Texto.Como[mc];
                    if (cm == RocolaOsBuscador2Texto.ComoFalta) falta = true; else if (cm == RocolaOsBuscador2Texto.ComoSuena) suena = true; else if (cm == RocolaOsBuscador2Texto.ComoDentro) dentro = true;
                    if (mf == 0) enNombre++;
                }
            }
            if (casadas < c.Minimo) return false;
            double r = suma / peso;
            if (casadas < c.Importantes) r *= 0.72;                    // falto una palabra (dos de cada tres)
            // el nombre igual, o que empieza como lo escrito
            if (NombreComoTexto(c, o, n0)) r += 0.30;
            else if (NombreEmpieza(c, o, n0)) r += 0.18;
            else if (tipo != 0 && TituloYArtistaEmpieza(c, o, n0, n1)) r += 0.10;
            if (r < 0.42) return false;
            rel = r; pts = r * 1000 + fama; if (tuyo) pts += 25; if (tipo == 0) pts += 40;
            flag = (byte)((falta || suena || dentro ? 0 : 1) | (Math.Min(enNombre, 63) << 1) | (casadas < c.Importantes ? 128 : 0));
            return true;
        }
        // el nombre (campo 0) es justo lo escrito
        private bool NombreComoTexto(B2Consulta c, int o, int n0)
        {
            int nq = c.Qs.Length;
            if (n0 != nq) return false;
            for (int i = 0; i < nq; i++) if (!string.Equals(Txt[Pal[o + i]], c.Qs[i], StringComparison.Ordinal)) return false;
            return true;
        }
        // el nombre (campo 0) empieza como lo escrito (como texto: la ultima palabra puede ser solo el principio de la suya)
        private bool NombreEmpieza(B2Consulta c, int o, int n0)
        {
            int nq = c.Qs.Length;
            if (n0 < nq) return false;
            for (int i = 0; i < nq - 1; i++) if (!string.Equals(Txt[Pal[o + i]], c.Qs[i], StringComparison.Ordinal)) return false;
            return Txt[Pal[o + nq - 1]].StartsWith(c.Qs[nq - 1], StringComparison.Ordinal);
        }
        // «titulo artista» empieza como lo escrito (el campo 0 y luego el 1, en una sola fila)
        private bool TituloYArtistaEmpieza(B2Consulta c, int o, int n0, int n1)
        {
            int nq = c.Qs.Length;
            if (n0 + n1 < nq) return false;
            for (int i = 0; i < nq; i++)
            {
                string t = Txt[Pal[o + i]];     // (el campo 1 sigue al 0 en la lista de palabras)
                if (i < nq - 1) { if (!string.Equals(t, c.Qs[i], StringComparison.Ordinal)) return false; }
                else return t.StartsWith(c.Qs[i], StringComparison.Ordinal);
            }
            return true;
        }


        // LOS PUNTOS DE CADA COSA para lo escrito, sin quitar lo dudoso (lo que usa Puntua con lo de fuera del indice): para cada cosa, si casa, su
        // relevancia, sus puntos y si es exacta
        internal void PuntuaCada(B2Consulta c, double[] rel, double[] pts, bool[] casa, bool[] exacto, bool[] faltan = null)
        {
            lock (Cerrojo)
            {
                int nq = c.Qs.Length;
                if (nq == 0 || N == 0) return;
                for (int j = 0; j < nq; j++) Escanea(j, c.P[j]);
                sello++; if (sello == int.MaxValue) { Array.Clear(visto, 0, visto.Length); Array.Clear(pegSello, 0, pegSello.Length); sello = 1; }
                bool pegadas = nq == 1 && c.Junto.Length >= 5;
                if (pegadas) { int lo, hi; RangoPeg(c.Junto, out lo, out hi); for (int k = lo; k < hi; k++) pegSello[pegIt[k]] = sello; }
                for (int it = 0; it < N; it++)
                {
                    double r, p; byte flag;
                    if (!Puntua(c, it, pegadas && pegSello[it] == sello, out r, out p, out flag)) continue;
                    casa[it] = true; rel[it] = r; pts[it] = p; exacto[it] = (flag & 1) != 0; if (faltan != null) faltan[it] = (flag & 128) != 0;
                }
            }
        }

        // (la 65) ¿hay un artista que se llame justo asi (nombre ya limpio)? Con prefijo, su ultima palabra puede ir a medio escribir. Sin memoria nueva: se miran las cosas
        // de la palabra mas rara del nombre. Devuelve el numero de la cosa o -1
        // (la 65) las cosas de ese tipo con justo ese nombre y ese artista (ya limpios): se miran las de su palabra mas rara
        internal List<int> Iguales65(int tipo, string nombre, string artista)
        {
            List<int> r = new List<int>();
            if (string.IsNullOrEmpty(nombre) || N == 0) return r;
            string[] q = nombre.Split(' ');
            lock (Cerrojo)
            {
                int raro = -1; long tam = long.MaxValue;
                foreach (string s in string.IsNullOrEmpty(artista) ? q : (nombre + " " + artista).Split(' '))   // (las del artista suelen ser las mas raras: menos que mirar)
                {
                    int lo, hi; Rango(ordTxt, Txt, s, out lo, out hi);
                    if (lo >= hi || Txt[ordTxt[lo]] != s) return r;
                    int w = ordTxt[lo]; long t = postIni[w + 1] - postIni[w];
                    if (t < tam) { tam = t; raro = w; }
                }
                for (int e = postIni[raro]; e < postIni[raro + 1]; e++)
                {
                    int it = post[e];
                    if (it < 0) break;
                    if (Tipo[it] != tipo) continue;
                    int o = Off[it], mas = (int)(Cnt[it] & 255) - q.Length;
                    if (mas == 1 && tipo == 2 && Txt[Pal[o]].Length <= 3 && char.IsAsciiDigit(Txt[Pal[o]][0])) o++;   // («01 Titulo»: el numero de pista)
                    else if (mas != 0) continue;
                    bool si = true;
                    for (int i = 0; i < q.Length && si; i++) si = Txt[Pal[o + i]] == q[i];
                    if (si && Palabras(it, 1) == artista) r.Add(it);
                }
            }
            return r;
        }

        // (la 65) ¿alguna palabra de la musica empieza asi? (dos busquedas en la lista ordenada: no cuesta nada)
        internal bool Empieza65(string s)
        {
            lock (Cerrojo) { int lo = 0, hi = 0; if (N > 0) Rango(ordTxt, Txt, s, out lo, out hi); return lo < hi; }
        }

        private int[] artistas65;   // los artistas por orden de su nombre pegado (se arma la primera vez: unos miles de numeros)
        internal int Artista65(string nombre, bool prefijo)
        {
            if (string.IsNullOrEmpty(nombre) || N == 0) return -1;
            lock (Cerrojo)
            {
                if (artistas65 == null)
                {
                    int n = 0; for (int it = 0; it < N; it++) if (Tipo[it] == 0 && (Cnt[it] & 255) > 0) n++;
                    int[] l = new int[n]; n = 0;
                    for (int it = 0; it < N; it++) if (Tipo[it] == 0 && (Cnt[it] & 255) > 0) l[n++] = it;
                    Array.Sort(l, CmpJuntos); artistas65 = l;
                }
                string junto = nombre.Replace(" ", "");
                int a = 0, b = artistas65.Length;
                while (a < b) { int m = (a + b) >> 1; if (CmpPrefijoJunto(artistas65[m], junto) < 0) a = m + 1; else b = m; }
                string[] q = null;
                for (int k = a; k < artistas65.Length && k < a + 40 && CmpPrefijoJunto(artistas65[k], junto) == 0; k++)
                {
                    int it = artistas65[k], o = Off[it];
                    if (q == null) q = nombre.Split(' ');
                    if ((int)(Cnt[it] & 255) != q.Length) continue;
                    bool si = true;
                    for (int i = 0; i < q.Length && si; i++)
                        si = prefijo && i == q.Length - 1 ? Txt[Pal[o + i]].StartsWith(q[i], StringComparison.Ordinal) : string.Equals(Txt[Pal[o + i]], q[i], StringComparison.Ordinal);
                    if (si) return it;
                }
                return -1;
            }
        }

        // PARA LAS PRUEBAS: lo que casa cada palabra distinta con la palabra escrita (los codigos de RocolaOsBuscador2Texto.Casa), por el camino rapido del indice
        internal byte[] CodigosDe(RocolaOsBuscador2Texto.Palabra p)
        {
            lock (Cerrojo)
            {
                if (slot[0] != null) { int[] tc = slotTocadas[0]; for (int k = 0; k < slotN[0]; k++) slot[0][tc[k]] = 0; slotN[0] = 0; slotQ[0] = null; }
                Escanea(0, p);
                byte[] r = new byte[NPal]; Array.Copy(slot[0], r, NPal);
                return r;
            }
        }

        // LA 53 (B6): las canciones de cada artista, armadas una vez con el indice (antes SuyasTop recorria las 118 000 cosas en cada consulta); en el mismo orden (por numero de cosa)
        private int[] suyasIni, suyasLista; private readonly object suyasCj = new object();
        internal void ArmaSuyas()
        {
            if (Volatile.Read(ref suyasLista) != null) return;
            lock (suyasCj)
            {
                if (suyasLista != null) return;
                int[] ini = new int[N + 2];
                for (int it = 0; it < N; it++) { int d = Dueno[it]; if (d >= 0 && d < N && Tipo[it] == 2) ini[d + 1]++; }
                for (int i = 0; i <= N; i++) ini[i + 1] += ini[i];
                int[] lista = new int[ini[N + 1]]; int[] pos = new int[N];
                for (int it = 0; it < N; it++) { int d = Dueno[it]; if (d >= 0 && d < N && Tipo[it] == 2) lista[ini[d] + pos[d]++] = it; }
                suyasIni = ini; Volatile.Write(ref suyasLista, lista);
            }
        }
        // las canciones de un artista, las k mas famosas (a igualdad, por su numero)
        internal int[] SuyasTop(int artista, int k)
        {
            float[] fama = Fama;   // (la 53, B5: el arreglo publicado se toma una vez; el campo puede cambiar a media ordenacion)
            ArmaSuyas();
            int[] lista = suyasLista, ini = suyasIni;
            List<int> l = new List<int>();
            if (artista >= 0 && artista < N) for (int q = ini[artista]; q < ini[artista + 1]; q++) l.Add(lista[q]);
            if (l.Count > k)
            {
                // las k de mas fama (parcial por insercion: pocas canciones por artista)
                int[] top = new int[k]; int n = 0;
                foreach (int it in l)
                {
                    if (n == k && !(fama[it] > fama[top[k - 1]])) continue;
                    int j = n < k ? n++ : k - 1;
                    while (j > 0 && fama[it] > fama[top[j - 1]]) { top[j] = top[j - 1]; j--; }
                    top[j] = it;
                }
                return top;
            }
            l.Sort(delegate (int a, int b) { int d = fama[b].CompareTo(fama[a]); return d != 0 ? d : a.CompareTo(b); });
            return l.ToArray();
        }
        // las palabras de un campo de una cosa, en texto (para mostrar o comparar)
        internal string Palabras(int it, int campo)
        {
            uint cnt = Cnt[it]; int o = Off[it];
            int[] n = { (int)(cnt & 255), (int)((cnt >> 8) & 255), (int)((cnt >> 16) & 255), (int)(cnt >> 24) };
            for (int i = 0; i < campo; i++) o += n[i];
            if (n[campo] == 0) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int k = 0; k < n[campo]; k++) { if (k > 0) sb.Append(' '); sb.Append(Txt[Pal[o + k]]); }
            return sb.ToString();
        }
        // las palabras del campo 0 (nombre)
        internal int Palabras0(int it, out int desde) { desde = Off[it]; return (int)(Cnt[it] & 255); }
    }
}
