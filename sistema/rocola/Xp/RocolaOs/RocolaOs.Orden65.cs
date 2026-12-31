// (la 65) EL ORDEN NUEVO DEL BUSCADOR (clave «busca_mejor»; apagada, el de la 64). Encima del motor (RocolaOs.Buscador2*.cs) y de la mezcla con Spotify
// (RocolaOs.BuscadorEspera.cs), que no cambian:
//   A1 todas las palabras: lo que casa con todo va antes que lo que casa con dos de tres.
//   A2 dos nombres («agustin lara con mijares»): lo de los dos (lo que uno escribio y el otro canta, y los duetos), los discos del que canta con varias de esas,
//      las dos tarjetas de artista y lo demas de los dos alternado.
//   A3 el mismo nombre: manda quien es (tuyo, pedido, conocido y lo que se acaba de buscar o esta sonando), no el tipo; ese empuje nunca pasa algo que casa mejor.
//   A4 de todo en las 4 primeras (una cancion y un disco); si lo escrito es un artista, el, sus canciones y un disco suyo.
//   A5 los artistas de Spotify sin foto y sin canciones: juntos los del mismo nombre y despues de canciones y discos.
//   A6 la misma cancion repetida (otras ediciones) al final.
//   A7 «disco ...», «album ...», «canciones de ...»: ese tipo primero.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;

namespace Rocola
{
    // lo que se sabe de la busqueda de ahora
    internal sealed class RocolaOsPlan65
    {
        internal string Escrito, Q, X, Y, ParaSpotify;
        internal bool Mejor, Filtros, Dos;
        internal int Pref = -1, AutorX = -1, AutorY = -1;   // Pref: el Kind que se pidio con palabras
        internal bool Flojo, SegundaVista; internal string Segunda;   // Flojo: un lado no lo conoce nadie; Segunda: la segunda pregunta
        internal List<string> Contexto = new List<string>();   // lo recien buscado, lo que suena y la fila (con espacios a los lados)
    }

    public partial class Form1
    {
        internal const long RocolaOsO65RecienteMs = 180000;
        private const int RocolaOsO65PorFiltro = 300;   // tarjetas de un filtro como mucho (la cuenta dice todas)
        private RocolaOsPlan65 rocolaOsO65Plan;
        private string rocolaOsO65Antes = ""; private long rocolaOsO65AntesMs;
        private readonly List<KeyValuePair<string, long>> rocolaOsO65Buscadas = new List<KeyValuePair<string, long>>();

        private bool RocolaOsO65Va { get { return RocolaOs.Activo && (RocolaOsBusca65.VaMejor || RocolaOsBusca65.VaFiltros); } }
        private RocolaOsPlan65 RocolaOsO65De(string escrito) { RocolaOsPlan65 p = rocolaOsO65Plan; return p != null && p.Escrito == escrito && RocolaOsO65Va ? p : null; }

        private sealed class C65
        {
            internal SearchItem It; internal int Tipo, Antes, Puesto, Cuenta; internal string N, Base, A, Igual;
            internal double Rel, W, Fama; internal bool Faltan, Mio, Conocido, SinFoto, Dup, Fija, Adorno; internal int Grupo, Cubo;
        }

        // ================================================================ el plan ================================================================
        private static readonly string[] rocolaOsO65Relleno = { "con", "y", "e", "de", "del", "canta", "cantando", "feat", "ft", "por", "a" };
        private static int RocolaOsO65Tipo(string w)
        {
            switch (w) { case "disco": case "discos": case "album": case "albumes": case "cd": return 1; case "cancion": case "canciones": case "tema": case "temas": case "rolas": return 2; case "artista": case "cantante": return 0; }
            return -1;
        }

        private RocolaOsPlan65 RocolaOsO65Planea(string escrito, B2Indice ix, ref B2Consulta c, ref B2Analisis an, bool delCelular = false, RocolaOsPlan65 deLaRocola = null)
        {
            RocolaOsPlan65 p = new RocolaOsPlan65 { Escrito = escrito, Q = c.Texto, Mejor = RocolaOsBusca65.VaMejor, Filtros = RocolaOsBusca65.VaFiltros };
            RocolaOsPlan65 antes = deLaRocola ?? rocolaOsO65Plan;   // (la 68) deLaRocola: el que tomo el hilo del servidor
            if (!delCelular)
            {
                if (antes == null || antes.Escrito != escrito)
                {
                    rocolaOsF65 = F65Todo; Array.Clear(rocolaOsF65Sp, 0, 4);
                    long ya = Environment.TickCount64;
                    string q = c.Texto;
                    // lo escrito antes queda como «recien buscado» cuando se empieza otra cosa (no mientras se le van poniendo o quitando letras)
                    if (rocolaOsO65Antes.Length >= 4 && (q.Length < 3 || (!q.StartsWith(rocolaOsO65Antes, StringComparison.Ordinal) && !rocolaOsO65Antes.StartsWith(q, StringComparison.Ordinal))))
                    {
                        rocolaOsO65Buscadas.Add(new KeyValuePair<string, long>(rocolaOsO65Antes, rocolaOsO65AntesMs));
                        if (rocolaOsO65Buscadas.Count > 12) rocolaOsO65Buscadas.RemoveAt(0);
                        rocolaOsO65Antes = "";
                    }
                    if (q.Length >= 4 && (q.Length >= rocolaOsO65Antes.Length || !rocolaOsO65Antes.StartsWith(q, StringComparison.Ordinal))) rocolaOsO65Antes = q;
                    rocolaOsO65AntesMs = ya;
                    foreach (KeyValuePair<string, long> kv in rocolaOsO65Buscadas) if (ya - kv.Value <= RocolaOsO65RecienteMs) p.Contexto.Add(" " + kv.Key + " ");
                    if (nowPlaying != null && nowPlaying.Song != null) p.Contexto.Add(" " + MotorBusqueda.Normaliza(nowPlaying.Song.Artist ?? "") + " ");
                    for (int i = 0; i < queue.Count && i < 30; i++) if (queue[i] != null && queue[i].Song != null) p.Contexto.Add(" " + MotorBusqueda.Normaliza(queue[i].Song.Artist ?? "") + " ");
                }
                else p.Contexto = antes.Contexto;   // (REGRESAR: la misma lista)
            }
            else if (antes != null) p.Contexto = antes.Contexto;
            if (!p.Mejor) return p;

            // A7: las palabras de tipo (salvo que algo se llame asi)
            string[] t = c.Texto.Split(' ');
            int tipo = -1; List<string> resto = new List<string>(t.Length);
            for (int i = 0; i < t.Length; i++)
            {
                int k = RocolaOsO65Tipo(t[i]);
                if (k < 0) { resto.Add(t[i]); continue; }
                tipo = k;
                if (i + 1 < t.Length && (t[i + 1] == "de" || t[i + 1] == "del")) i++;
            }
            string limpio = string.Join(" ", resto);
            if (tipo >= 0 && limpio.Length >= 3)
            {
                bool asiSeLlama = false;
                for (int i = 0; i < an.Top.Length && !asiSeLlama; i++) asiSeLlama = !an.Top[i].Faltan && ix.Palabras(an.Top[i].It, 0).StartsWith(c.Texto, StringComparison.Ordinal);
                if (!asiSeLlama && !RocolaOsO65Artista(c.Texto, false))
                {
                    B2Consulta c2 = RocolaOsBuscador2.Prepara(limpio);
                    if (!c2.Vacio) { an = ix.Busca(c2, RocolaOsB2Pide, true, -1, -1, 0, true); p.Pref = tipo; p.Q = c2.Texto; p.ParaSpotify = c.ParaSpotify != null ? RocolaOsO65SinTipo(c.ParaSpotify) : c2.Texto; c = c2; }
                }
            }
            if (p.Pref < 0) RocolaOsO65DosNombres(p, ix, c, an);
            if (p.Pref < 0 && !p.Dos && !Array.Exists(an.Top, h => !h.Faltan)) RocolaOsO65Suelta(p, ix, ref c, ref an);
            return p;
        }

        // lo escrito sin sus palabras de tipo («cancion turecu»: a Spotify va «turecu», no «tu recu»; RocolaOs.BuscaPegado.cs)
        internal static string RocolaOsO65SinTipo(string s)
        {
            string[] t = s.Split(' '); List<string> r = new List<string>(t.Length);
            for (int i = 0; i < t.Length; i++) if (RocolaOsO65Tipo(t[i]) < 0) r.Add(t[i]); else if (i + 1 < t.Length && (t[i + 1] == "de" || t[i + 1] == "del")) i++;
            return string.Join(" ", r);
        }
        // ¿es un artista o un autor que se conozca?
        private bool RocolaOsO65Artista(string n, bool prefijo)
        {
            int au;
            if (RocolaOsAutores.EsAutor(n, out au)) return true;
            B2Indice l = rocolaOsB2Ix, cat = RocolaOsBuscador2.Catalogo, ap = RocolaOsBuscador2.Aprendido;
            if (l != null && l.Artista65(n, prefijo) >= 0) return true;
            if (!RocolaOsBuscador2.SoloBiblioteca) { if (cat != null && cat.Artista65(n, prefijo) >= 0) return true; if (ap != null && ap.Artista65(n, prefijo) >= 0) return true; }
            return false;
        }
        // conocido de verdad (para aceptar al otro sin conocerlo): autor, artista tuyo, o del catalogo con nombre y apellido
        private bool RocolaOsO65Conocido2(string n)
        {
            int au;
            if (RocolaOsAutores.EsAutor(n, out au) || (rocolaOsB2Ix != null && rocolaOsB2Ix.Artista65(n, false) >= 0)) return true;
            return n.Contains(' ') && RocolaOsO65Artista(n, false);
        }
        // ¿el artista de algo de Spotify es de los que se conocen? (catalogo abierto, lo pedido, tus artistas, autores)
        private bool RocolaOsO65Sabido(string n) { return !string.IsNullOrEmpty(n) && RocolaOsO65Artista(n, false); }
        // el nombre entero de un artista a medio escribir
        private string RocolaOsO65Entero(string n)
        {
            B2Indice[] ixs = { rocolaOsB2Ix, RocolaOsBuscador2.Catalogo, RocolaOsBuscador2.Aprendido };
            foreach (B2Indice x in ixs) if (x != null && x.Artista65(n, false) >= 0) return n;
            foreach (B2Indice x in ixs) { if (x == null) continue; int it = x.Artista65(n, true); if (it >= 0) return x.Palabras(it, 0); }
            return n;
        }
        private static bool RocolaOsO65Tiene(string donde, string nombre) { return donde != null && nombre != null && (" " + donde + " ").Contains(" " + nombre + " ", StringComparison.Ordinal); }

        private void RocolaOsO65DosNombres(RocolaOsPlan65 p, B2Indice ix, B2Consulta c, B2Analisis an)
        {
            string[] t = c.Texto.Split(' ');
            if (t.Length < 2 || RocolaOsO65Artista(c.Texto, false)) return;
            // algo se llama justo asi: es un titulo o un nombre, no dos
            for (int i = 0; i < an.Top.Length; i++) if (!an.Top[i].Faltan && ix.Palabras(an.Top[i].It, 0) == c.Texto) return;
            string mx = null, my = null; int mp = -1;
            for (int i = 1; i < t.Length; i++)
            {
                int a = i, b = i;
                while (a > 1 && Array.IndexOf(rocolaOsO65Relleno, t[a - 1]) >= 0) a--;
                while (b < t.Length - 1 && Array.IndexOf(rocolaOsO65Relleno, t[b]) >= 0) b++;
                string x = string.Join(" ", t, 0, a), y = string.Join(" ", t, b, t.Length - b);
                if (x.Length < 4 || y.Length < 3 || x == y) continue;
                if (!RocolaOsO65Artista(x, false) || !RocolaOsO65Artista(y, y.Length >= 3)) continue;
                y = RocolaOsO65Entero(y);
                if (y.Length < 4) continue;
                int au; int puntos = x.Length + y.Length + (RocolaOsAutores.EsAutor(x, out au) || RocolaOsAutores.EsAutor(y, out au) ? 100 : 0);
                if (puntos > mp) { mp = puntos; mx = x; my = y; }
            }
            if (mx == null)
            {
                // sin conocer a los dos: un autor o artista conocido y una palabra que lo une («... canta X», «... por X»): el otro lado se acepta (4 letras o mas)
                for (int i = 0; i < an.Top.Length; i++) if (!an.Top[i].Faltan && (" " + ix.Palabras(an.Top[i].It, 0) + " ").Contains(" " + c.Texto + " ", StringComparison.Ordinal)) return;
                for (int i = 1; i < t.Length - 1; i++)
                {
                    if (t[i] != "con" && t[i] != "canta" && t[i] != "por" && t[i] != "y") continue;
                    int a = i, b = i + 1;
                    while (a > 1 && (t[a - 1] == "cantada" || t[a - 1] == "interpretada" || t[a - 1] == "cantando" || t[a - 1] == "canta")) a--;
                    while (b < t.Length - 1 && (t[b] == "por" || t[b] == "con")) b++;
                    string x = string.Join(" ", t, 0, a), y = string.Join(" ", t, b, t.Length - b);
                    if (x.Length < 4 || y.Length < 4 || x == y || (!RocolaOsO65Conocido2(x) && !RocolaOsO65Conocido2(y))) continue;
                    mx = x; my = y; p.Flojo = true;
                    break;
                }
                if (mx == null) return;
            }
            // «titulo artista» (una cancion o un disco que se llama como un lado y es del otro): no son dos nombres
            for (int i = 0; i < an.Top.Length; i++)
            {
                if (an.Top[i].Tipo == 0 || an.Top[i].Faltan) continue;
                string n = ix.Palabras(an.Top[i].It, 0), de = ix.Palabras(an.Top[i].It, 1);
                if ((n == mx && de == my) || (n == my && de == mx)) return;
            }
            p.Dos = true; p.X = mx; p.Y = my; p.ParaSpotify = p.Flojo ? null : mx + " " + my; p.Q = mx + " " + my;
            if (!RocolaOsAutores.EsAutor(mx, out p.AutorX)) p.AutorX = -1;
            if (!RocolaOsAutores.EsAutor(my, out p.AutorY)) p.AutorY = -1;
        }

        // con todas las palabras no sale nada de lo tuyo (una letra mal, o una que sobra): se suelta la que no casa con nada (o la mas corta)
        private void RocolaOsO65Suelta(RocolaOsPlan65 p, B2Indice ix, ref B2Consulta c, ref B2Analisis an)
        {
            // (corre tambien mientras se teclea: aqui nada de buscar de mas, solo mirar nombres, salvo que no haya salido nada)
            List<string> t = new List<string>(c.Texto.Split(' '));
            if (t.Count < 2) return;
            bool[] nada = new bool[t.Count];
            for (int i = 0; i < t.Count; i++) nada[i] = !ix.Empieza65(t[i]);
            List<int> orden = new List<int>(); for (int i = 0; i < t.Count; i++) orden.Add(i);
            orden.Sort((x, y) => { int d = nada[y].CompareTo(nada[x]); if (d != 0) return d; d = t[x].Length.CompareTo(t[y].Length); return d != 0 ? d : x.CompareTo(y); });
            // primero: que quitando la que sobra (corta, o que no casa con nada) queden dos nombres claros: entonces manda eso, tambien para Spotify
            // (si lo escrito entero es un artista conocido, «Banda El Recodo de Cruz Lizarraga», no sobra nada: no se parte en dos)
            if (t.Count >= 3 && !RocolaOsO65Artista(c.Texto, false)) foreach (int k in orden)
            {
                if (t[k].Length > 3 && !nada[k]) continue;
                List<string> u = new List<string>(t); u.RemoveAt(k);
                B2Consulta c2 = RocolaOsBuscador2.Prepara(string.Join(" ", u));
                if (c2.Vacio) continue;
                RocolaOsO65DosNombres(p, ix, c2, B2Analisis.Vacio);
                if (p.Dos) { c = c2; an = ix.Busca(c2, RocolaOsB2Pide, true, -1, -1, 0, true); return; }
            }
            // si no, y no hay ni a medias: lo tuyo con las demas (Spotify sigue preguntando por lo escrito)
            if (an.Total > 0) return;
            string[] quitar = new string[orden.Count]; for (int i = 0; i < orden.Count; i++) quitar[i] = t[orden[i]];
            for (int i = 0; i < quitar.Length && t.Count > 1; i++)
            {
                t.Remove(quitar[i]);
                B2Consulta c2 = RocolaOsBuscador2.Prepara(string.Join(" ", t));
                if (c2.Vacio || c2.Texto.Length < 3) return;
                B2Analisis a2 = ix.Busca(c2, RocolaOsB2Pide, true, -1, -1, 0, true);
                if (a2.Total == 0) continue;
                for (int k = 0; k < a2.Top.Length; k++) a2.Top[k].Faltan = true;
                c = c2; an = a2;
                return;
            }
        }

        // el titulo como se lee en la tarjeta: sin el numero de pista («01 - X», «01 X»)
        private static string RocolaOsO65Titulo(string t) { string n = RocolaOsB2QuitaPista(t ?? "").Trim(); RocolaOsT59SinCero(ref n); return RocolaOsRep59SinCero(n); }

        // ================================================================ las candidatas ================================================================
        // el titulo sin lo de entre parentesis ni lo de despues del guion
        private static string RocolaOsO65Base(string s)
        {
            int k = s.IndexOf(" (", StringComparison.Ordinal), g = s.IndexOf(" - ", StringComparison.Ordinal), q = s.IndexOf(" [", StringComparison.Ordinal);
            if (g > 0 && (k < 0 || g < k)) k = g;
            if (q > 0 && (k < 0 || q < k)) k = q;
            return k > 0 ? s.Substring(0, k) : s;
        }
        // (los nombres ya limpios de cada tarjeta se recuerdan: al teclear salen casi las mismas y limpiarlos era lo mas caro de todo esto)
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SearchItem, string[]> rocolaOsO65Nombres = new System.Runtime.CompilerServices.ConditionalWeakTable<SearchItem, string[]>();
        private static C65 RocolaOsO65C(SearchItem si)
        {
            string[] ya;
            if (rocolaOsO65Nombres.TryGetValue(si, out ya)) return new C65 { It = si, Tipo = si.Kind, N = ya[0], A = ya[1], Base = ya[2], Igual = ya[3] };
            string n, a;
            if (si.Kind == 0) n = a = si.Display ?? "";
            else if (si.Kind == 1) { n = si.AlbumRef != null ? si.AlbumRef.Name ?? "" : si.Display ?? ""; a = si.AlbumRef != null ? si.AlbumRef.Artist ?? "" : ""; }
            else { n = si.TrackRef != null ? RocolaOsO65Titulo(si.TrackRef.Title) : si.Display ?? ""; a = si.TrackRef != null ? si.TrackRef.Artist ?? "" : ""; }
            C65 c = new C65 { It = si, Tipo = si.Kind, N = MotorBusqueda.Normaliza(n), A = MotorBusqueda.Normaliza(a) };
            string b = RocolaOsO65Base(n);
            c.Base = b.Length == n.Length ? c.N : MotorBusqueda.Normaliza(b);
            // (otra edicion de lo mismo: solo cuando lo de mas dice que es una remasterizacion o una edicion)
            string cola = b.Length == n.Length ? "" : n.Substring(b.Length);
            c.Igual = cola.Contains("emaster", StringComparison.OrdinalIgnoreCase) || cola.Contains("edition", StringComparison.OrdinalIgnoreCase) || cola.Contains("edición", StringComparison.OrdinalIgnoreCase) || cola.Contains("version)", StringComparison.OrdinalIgnoreCase) ? c.Base : c.N;
            rocolaOsO65Nombres.AddOrUpdate(si, new[] { c.N, c.A, c.Base, c.Igual });
            return c;
        }

        // ================================================================ el orden ================================================================
        private static int RocolaOsO65Compara(C65 x, C65 y, int pref)
        {
            int d = x.Dup.CompareTo(y.Dup); if (d != 0) return d;
            d = x.Faltan.CompareTo(y.Faltan); if (d != 0) return d;
            if (pref >= 0) { d = (x.Tipo != pref).CompareTo(y.Tipo != pref); if (d != 0) return d; }
            d = x.Cubo.CompareTo(y.Cubo); if (d != 0) return d;
            d = x.SinFoto.CompareTo(y.SinFoto); if (d != 0) return d;
            d = x.Adorno.CompareTo(y.Adorno); if (d != 0) return d;
            d = y.W.CompareTo(x.W); if (d != 0) return d;
            return x.Antes.CompareTo(y.Antes);
        }

        // ordena y marca. l viene en el orden de antes. Devuelve la lista nueva (sin los «MB» repetidos)
        private List<C65> RocolaOsO65Ordena(RocolaOsPlan65 p, List<C65> l)
        {
            double mejor = 0;
            foreach (C65 c in l) if (!c.Faltan && !c.SinFoto && c.Rel > mejor) mejor = c.Rel;
            int i0 = 0;
            foreach (C65 c in l)
            {
                c.Antes = i0++;
                c.Cubo = (!c.Faltan && (c.Base == p.Q || c.N == p.Q) ? 0 : Math.Max(0, (int)Math.Floor((mejor - c.Rel + 0.02) / 0.1))) + (c.SinFoto && c.N != p.Q ? 3 : 0);   // (A5: los sin foto que no se llaman justo asi, mas abajo)
                c.Adorno = c.N != p.Q && c.Igual != p.Q && c.Base == p.Q;   // («Maria Bonita (Con Mariachi)» despues de «Maria Bonita»)
                bool reciente = false;
                string de = c.Tipo == 0 ? c.N : c.A;
                if (de.Length >= 4) foreach (string s in p.Contexto) if (s.Contains(" " + de + " ", StringComparison.Ordinal)) { reciente = true; break; }
                c.W = (c.Mio ? 100 + 0.5 * Math.Min(150, Math.Max(0, c.Fama)) : (c.Conocido || (c.Tipo != 0 && RocolaOsO65Sabido(c.A)) ? 40 : 0) + 2.0 * Math.Max(0, 10 - c.Puesto)) + (reciente ? 200 : 0);
            }
            List<C65> r = new List<C65>(l);
            r.Sort((x, y) => RocolaOsO65Compara(x, y, p.Pref));
            // A5 y A6
            HashSet<string> sinFoto = new HashSet<string>(StringComparer.Ordinal), ya = new HashSet<string>(StringComparer.Ordinal);
            bool hayDup = false;
            for (int i = 0; i < r.Count; i++)
            {
                C65 c = r[i];
                if (c.Tipo == 0 && c.SinFoto) { if (!sinFoto.Add(c.N)) { r.RemoveAt(i--); } }
                else if (c.Tipo == 2 && !c.Mio && !ya.Add(c.Igual + "|" + c.A)) { c.Dup = true; hayDup = true; }
            }
            if (hayDup) r.Sort((x, y) => RocolaOsO65Compara(x, y, p.Pref));
            if (p.Dos) return RocolaOsO65OrdenaDos(p, r);
            if (p.Pref >= 0 || r.Count < 2) return r;
            // B6: lo escrito es un artista (el tuyo o uno conocido): el, sus canciones y un disco suyo entre las primeras 4
            C65 art = null;
            foreach (C65 c in r)
            {
                if (c.Tipo != 0 || c.Faltan || c.SinFoto || !(c.Mio || c.Conocido)) continue;
                bool si = c.N == p.Q || (c.Fija && c.Mio);
                if (!si && c.Mio && p.Q.Length >= 3 && c.N.StartsWith(p.Q, StringComparison.Ordinal)) { si = true; foreach (C65 o in r) if (o.Tipo != 0 && o.Base == p.Q) { si = false; break; } }
                if (si) { art = c; break; }
            }
            foreach (C65 c in r) c.Fija = false;
            if (art != null)
            {
                List<C65> cab = new List<C65> { art };
                art.Fija = true;
                foreach (C65 c in l) if (cab.Count < 8 && c.Tipo == 2 && !c.Dup && RocolaOsO65Tiene(c.A, art.N)) { c.Fija = true; cab.Add(c); }   // (sus canciones en el orden de siempre: las mas pedidas, B6)
                C65 disco = r.Find(c => c.Tipo == 1 && RocolaOsO65Tiene(c.A, art.N)) ?? r.Find(c => c.Tipo == 1 && !c.Faltan && RocolaOsO65Tiene(c.N, art.N));   // (si no tiene uno suyo, uno que se llame por el)
                if (disco != null) { disco.Fija = true; cab.Insert(Math.Min(3, cab.Count), disco); }
                foreach (C65 c in r) if (!c.Fija) cab.Add(c);
                return cab;
            }
            // A4: en las 4 primeras, una cancion y un disco de los que casan igual de bien
            if (r.Count > 4)
            {
                C65 a0 = r[0];
                for (int tipo = 2; tipo >= 1; tipo--)
                {
                    bool esta = false;
                    for (int i = 0; i < 4; i++) if (r[i].Tipo == tipo) { esta = true; break; }
                    if (esta) continue;
                    C65 m = r.Find(c => c.Tipo == tipo && !c.Dup && c.Faltan == a0.Faltan && c.Cubo <= a0.Cubo);
                    if (m == null) continue;
                    // entra en el lugar 4; si ahi esta la unica del otro tipo, en el 3
                    int en = 3, otro = tipo == 2 ? 1 : 2, cuantas = 0;
                    for (int i = 0; i < 4; i++) if (r[i].Tipo == otro) cuantas++;
                    if (cuantas == 1 && r[3].Tipo == otro) en = 2;
                    r.Remove(m); r.Insert(en, m);
                }
            }
            return r;
        }

        private static List<C65> RocolaOsO65OrdenaDos(RocolaOsPlan65 p, List<C65> r)
        {
            foreach (C65 c in r)
            {
                bool enX = RocolaOsO65Tiene(c.Tipo == 0 ? c.N : c.A, p.X), enY = RocolaOsO65Tiene(c.Tipo == 0 ? c.N : c.A, p.Y);
                c.Fija = false; c.Cuenta = 0;
                if (c.Tipo == 0) c.Grupo = c.N == p.X || c.N == p.Y ? 2 : enX || enY ? 3 : 4;
                else
                {
                    bool deLosDos = (enX && enY) || (enX && RocolaOsO65Tiene(c.N, p.Y)) || (enY && RocolaOsO65Tiene(c.N, p.X));
                    bool escrita = (enY && RocolaOsAutores.Escribio(p.AutorX, c.Base)) || (enX && RocolaOsAutores.Escribio(p.AutorY, c.Base));
                    if (c.Tipo == 2) c.Grupo = deLosDos || escrita ? 0 : enX || enY ? 3 : 4;
                    else
                    {
                        int autor = enY ? p.AutorX : enX ? p.AutorY : -1;
                        if (autor >= 0 && c.It.AlbumRef != null && c.It.AlbumRef.Tracks != null)
                            foreach (Track t in c.It.AlbumRef.Tracks) if (RocolaOsAutores.Escribio(autor, MotorBusqueda.Normaliza(RocolaOsO65Base(RocolaOsO65Titulo(t.Title))))) c.Cuenta++;
                        c.Grupo = c.Cuenta >= 2 || escrita || (deLosDos && (enX || enY)) ? 1 : enX || enY ? 3 : 4;
                    }
                }
            }
            List<C65> s = new List<C65>(r.Count);
            // (primero los duetos: los dos cantando; luego lo que uno escribio y canta el otro)
            foreach (C65 c in r) if (c.Grupo == 0 && !c.Dup && RocolaOsO65Tiene(c.A, p.X) && RocolaOsO65Tiene(c.A, p.Y)) s.Add(c);
            foreach (C65 c in r) if (c.Grupo == 0 && !c.Dup && !s.Contains(c)) s.Add(c);
            List<C65> discos = r.FindAll(c => c.Grupo == 1);
            // (el disco con mas de esas canciones primero; a igualdad, como venian)
            for (int i = 1; i < discos.Count; i++) { C65 m = discos[i]; int j = i; while (j > 0 && discos[j - 1].Cuenta < m.Cuenta) { discos[j] = discos[j - 1]; j--; } discos[j] = m; }
            // con canciones de los dos, los discos entran entre las 4 primeras
            s.InsertRange(Math.Min(s.Count, 3), discos);
            HashSet<string> yaArt = new HashSet<string>(StringComparer.Ordinal);
            foreach (C65 c in r) if (c.Grupo == 2 && yaArt.Add(c.N)) s.Add(c);
            // lo demas, alternado entre los dos
            List<C65> dx = r.FindAll(c => c.Grupo == 3 && RocolaOsO65Tiene(c.Tipo == 0 ? c.N : c.A, p.X)), dy = r.FindAll(c => c.Grupo == 3 && !RocolaOsO65Tiene(c.Tipo == 0 ? c.N : c.A, p.X));
            for (int i = 0; i < dx.Count || i < dy.Count; i++) { if (i < dy.Count) s.Add(dy[i]); if (i < dx.Count) s.Add(dx[i]); }
            foreach (C65 c in r) if (c.Grupo == 4 || (c.Grupo == 0 && c.Dup) || (c.Grupo == 2 && !s.Contains(c))) s.Add(c);
            for (int i = 0; i < s.Count && i < 6; i++) if (s[i].Grupo <= 1) s[i].Fija = true;
            return s;
        }

        // ================================================================ lo tuyo ================================================================
        private C65 RocolaOsO65Local(SearchItem si, double rel, bool faltan, double pts, bool fija)
        {
            C65 c = RocolaOsO65C(si);
            c.Mio = true; c.Rel = rel; c.Faltan = faltan; c.Fija = fija;
            c.Fama = pts - rel * 1000 - 25 - (si.Kind == 0 ? 40 : 0);
            return c;
        }

        // las candidatas de lo tuyo, ya ordenadas. tipo: -1 todas, o el Kind del filtro. todas: aqui quedan las de «dos nombres» (todo lo encontrado)
        private List<C65> RocolaOsO65Locales(RocolaOsPlan65 p, B2Indice ix, SearchItem[] items, B2Consulta c, B2Analisis an, int tipo, List<SearchItem> todas, int[] orden = null, int fijas = 0)
        {
            List<C65> l = new List<C65>(80);
            HashSet<int> van = new HashSet<int>();
            if (p.Dos)
            {
                Action<int, double, double> mete = delegate (int it, double rel, double pts)
                {
                    if (!van.Add(it)) return;
                    C65 x = RocolaOsO65Local(items[it], rel, false, pts, false);
                    if (RocolaOsO65Tiene(x.A, p.X) || RocolaOsO65Tiene(x.A, p.Y) || RocolaOsO65Tiene(x.N, p.X) || RocolaOsO65Tiene(x.N, p.Y)) l.Add(x); else van.Remove(it);
                };
                string[] lados = { p.X, p.Y };
                HashSet<Album> discos = new HashSet<Album>();
                for (int k = 0; k < 2; k++)
                {
                    B2Consulta cl = RocolaOsBuscador2.Prepara(lados[k]);
                    B2Analisis al = ix.Busca(cl, RocolaOsB2Pide, false);
                    foreach (B2Hit h in al.Top) mete(h.It, 1.0, h.Pts);
                    int art = ix.Artista65(lados[k], false), autor = k == 0 ? p.AutorY : p.AutorX;
                    if (art < 0) continue;
                    mete(art, 1.0, 1065);
                    if (autor < 0) continue;
                    foreach (int it in ix.SuyasTop(art, 3000))
                    {
                        Track tr = items[it].TrackRef;
                        if (tr == null || !RocolaOsAutores.Escribio(autor, MotorBusqueda.Normaliza(RocolaOsO65Base(RocolaOsO65Titulo(tr.Title))))) continue;
                        mete(it, 1.0, 1025 + ix.Fama[it]);
                        if (items[it].AlbumRef != null) discos.Add(items[it].AlbumRef);
                    }
                }
                foreach (B2Hit h in an.Top) mete(h.It, 1.0, h.Pts);   // (los duetos)
                if (discos.Count > 0) for (int i = 0; i < items.Length; i++) if (items[i].Kind == 1 && items[i].AlbumRef != null && discos.Contains(items[i].AlbumRef)) mete(i, 1.0, 1025);
                if (todas != null) foreach (C65 x in l) todas.Add(x.It);
                for (int i = 0; i < l.Count; i++) l[i].Antes = i;
                l.Sort((x, y) => { int d = y.Fama.CompareTo(x.Fama); return d != 0 ? d : x.Antes.CompareTo(y.Antes); });
            }
            else
            {
                // (la 67) si la busqueda ya trajo aparte las de este tipo, son las mismas de estas dos: no se puntua todo otras dos veces (el celular)
                B2Analisis ya = tipo >= 0 && an.Aparte != null && an.AparteTipo == tipo ? an : null;
                if (ya != null) an = new B2Analisis { Ix = ya.Ix, Top = ya.Aparte, HayArtistaCerca = ya.HayArtistaCerca, ArtistaCerca = ya.ArtistaCerca };
                else if (tipo >= 0) an = ix.Busca(c, RocolaOsO65PorFiltro, false, tipo);
                int artista;
                if (tipo >= 0) { B2Analisis a0 = ya ?? ix.Busca(c, RocolaOsB2Pide, false); orden = RocolaOsBuscador2.ListaFinal(ix, c, a0, RocolaOsB2Mostrar, out artista, out fijas); orden = Array.FindAll(orden, it => items[it].Kind == tipo); } else if (orden == null) orden = RocolaOsBuscador2.ListaFinal(ix, c, an, RocolaOsB2Mostrar, out artista, out fijas);
                Dictionary<int, int> top = new Dictionary<int, int>(an.Top.Length);
                for (int i = 0; i < an.Top.Length; i++) top[an.Top[i].It] = i;
                double relA = 1.0, ptsA = 1065;
                for (int i = 0; i < orden.Length; i++)
                {
                    int k; double rel = relA, pts = ptsA; bool faltan = false;
                    if (top.TryGetValue(orden[i], out k)) { rel = an.Top[k].Rel; pts = an.Top[k].Pts; faltan = an.Top[k].Faltan; }
                    else if (an.HayArtistaCerca && an.ArtistaCerca.It == orden[i]) { rel = an.ArtistaCerca.Rel; pts = an.ArtistaCerca.Pts; }
                    if (i == 0 && fijas > 0) { relA = rel; ptsA = pts; }
                    van.Add(orden[i]);
                    l.Add(RocolaOsO65Local(items[orden[i]], rel, faltan, pts, i < fijas));
                }
                foreach (B2Hit h in an.Top) if (van.Add(h.It)) l.Add(RocolaOsO65Local(items[h.It], h.Rel, h.Faltan, h.Pts, false));
            }
            if (tipo >= 0) l.RemoveAll(x => x.Tipo != tipo);
            return p.Mejor ? RocolaOsO65Ordena(p, l) : l;
        }

        // despues del motor (RocolaOsBuscador2Calcula): el orden nuevo, el filtro y las cuentas
        private void RocolaOsO65Aplica(RocolaOsPlan65 p, B2Indice ix, SearchItem[] items, B2Consulta c, B2Analisis an, List<SearchItem> res, int[] orden, int fijas)
        {
            List<SearchItem> todas = p.Dos ? new List<SearchItem>() : null;
            int tipo = rocolaOsF65 == F65Todo || !p.Filtros ? -1 : RocolaOsF65Kind(rocolaOsF65);
            List<C65> l = null;
            if (p.Dos)
            {
                l = RocolaOsO65Locales(p, ix, items, c, an, -1, todas);
                rocolaOsB2Lista.Clear(); rocolaOsB2Lista.AddRange(todas);
            }
            Array.Clear(rocolaOsF65Loc, 0, 4); Array.Clear(rocolaOsF65Sp, 0, 4);
            // (lo del motor ya viene contado; lo que se anadio detras -las del artista- por su tarjeta)
            int delMotor = p.Dos ? 0 : an.NTodos;
            if (!p.Dos) { rocolaOsF65Loc[F65Canciones] = an.Tipo2; rocolaOsF65Loc[F65Discos] = an.Tipo1; rocolaOsF65Loc[F65Artistas] = an.Tipo0; }
            for (int i = delMotor; i < rocolaOsB2Lista.Count; i++) { int k = rocolaOsB2Lista[i].Kind; rocolaOsF65Loc[k == 2 ? F65Canciones : k == 1 ? F65Discos : F65Artistas]++; }
            if (!p.Mejor && tipo < 0) return;
            if (p.Dos) { if (tipo >= 0) l.RemoveAll(x => x.Tipo != tipo); }
            else l = RocolaOsO65Locales(p, ix, items, c, an, tipo, null, orden, fijas);
            int tope = tipo >= 0 ? RocolaOsO65PorFiltro : RocolaOsB2Mostrar;
            res.Clear(); rocolaOsB2Filas.Clear();
            for (int i = 0; i < l.Count && i < tope; i++)
            {
                C65 x = l[i];
                res.Add(x.It);
                rocolaOsB2Filas[x.It] = new B2Fila { Rel = x.Rel, Pts = x.Rel * 1000 + Math.Max(0, x.Fama) + 25 + (x.Tipo == 0 ? 40 : 0), Fija = x.Fija, Puesto = i, Faltan = x.Faltan };
            }
        }

        // lo que entendio la ultima busqueda del celular (para sus discos, sus artistas, el orden de los grupos y lo que se le pregunta a Spotify)
        private RocolaOsPlan65 rocolaOsO65Tel;

        // el celular (TfBuscaLocal): el mismo orden
        private void RocolaOsO65Telefono(string texto, B2Indice ix, SearchItem[] items, ref B2Consulta c, ref B2Analisis an, List<SearchItem> r, ref RocolaOsPlan65 tel, RocolaOsPlan65 deLaRocola = null)
        {
            if (!RocolaOsBusca65.VaMejor) return;
            RocolaOsPlan65 p = RocolaOsO65Planea(texto, ix, ref c, ref an, true, deLaRocola);
            tel = p;   // (la 68) antes el campo rocolaOsO65Tel: lo pone quien llama, en el hilo de la pantalla
            List<C65> l = RocolaOsO65Locales(p, ix, items, c, an, -1, null);
            r.Clear();
            for (int i = 0; i < l.Count && i < RocolaOsB2Mostrar; i++) r.Add(l[i].It);
        }

        // ================================================================ lo de Spotify ================================================================
        private static bool RocolaOsO65Conocido(RocolaOsSpotifyCatalogoBusqueda b, string[] ids)
        {
            if (ids == null) return false;
            foreach (RocolaOsSpotifyCatalogoArtista a in b.Artistas)
            {
                if (a == null || string.IsNullOrEmpty(a.PortadaUrl) || Array.IndexOf(ids, a.Id) < 0) continue;
                foreach (RocolaOsSpotifyCatalogoCancion c in b.Canciones) if (c != null && c.ArtistaIds != null && Array.IndexOf(c.ArtistaIds, a.Id) >= 0) return true;
            }
            return false;
        }
        private static bool RocolaOsO65ConocidoNombre(RocolaOsSpotifyCatalogoBusqueda b, string nombre)
        {
            string n = MotorBusqueda.Normaliza(nombre ?? "");
            foreach (RocolaOsSpotifyCatalogoArtista a in b.Artistas)
                if (a != null && MotorBusqueda.Normaliza(a.Nombre ?? "") == n && RocolaOsO65Conocido(b, new[] { a.Id })) return true;
            return false;
        }
        // lo que se partio en dos nombres resulta ser UNO: Spotify contesto con un artista que se llama justo asi («Ramon Ayala y sus Bravos del Norte»)
        private static RocolaOsPlan65 RocolaOsO65UnSolo(RocolaOsPlan65 p, RocolaOsSpotifyCatalogoBusqueda b)
        {
            if (!p.Dos) return p;
            string n = MotorBusqueda.Normaliza(p.Escrito);
            foreach (RocolaOsSpotifyCatalogoArtista a in b.Artistas)
                if (a != null && MotorBusqueda.Normaliza(a.Nombre ?? "") == n)
                    return new RocolaOsPlan65 { Escrito = p.Escrito, Q = n, ParaSpotify = p.ParaSpotify, Mejor = p.Mejor, Filtros = p.Filtros, Contexto = p.Contexto };
            return p;
        }
        // con dos nombres: lo que Spotify ya contesto de cada uno por separado, si esta en memoria (ninguna peticion)
        private RocolaOsSpotifyCatalogoBusqueda RocolaOsO65Junta(RocolaOsPlan65 p, RocolaOsSpotifyCatalogoBusqueda b)
        {
            if (!p.Dos) return b;
            string q2 = RocolaOsO65Segunda(p, b);
            RocolaOsSpotifyCatalogoBusqueda dos = q2 != null ? RocolaOsO65Ya(q2) : null;
            RocolaOsSpotifyCatalogoBusqueda x = RocolaOsO65Ya(p.X), y = RocolaOsO65Ya(p.Y);
            if (dos == null && x == null && y == null) return RocolaOsO65ConDiscos(p, b, b);
            RocolaOsSpotifyCatalogoBusqueda r = new RocolaOsSpotifyCatalogoBusqueda { Consulta = b.Consulta, Tomada = b.Tomada };
            HashSet<string> ya = new HashSet<string>(StringComparer.Ordinal);
            foreach (RocolaOsSpotifyCatalogoBusqueda o in new[] { dos, b, y, x })   // (la segunda delante: es la que trae lo de los dos, y los topes son de 10)
            {
                if (o == null) continue;
                foreach (RocolaOsSpotifyCatalogoCancion c in o.Canciones) if (c != null && ya.Add("c" + c.Id)) r.Canciones.Add(c);
                foreach (RocolaOsSpotifyCatalogoDisco d in o.Discos) if (d != null && ya.Add("d" + d.Id)) r.Discos.Add(d);
                foreach (RocolaOsSpotifyCatalogoArtista a in o.Artistas) if (a != null && ya.Add("a" + a.Id)) r.Artistas.Add(a);
            }
            return RocolaOsO65ConDiscos(p, r, b);
        }
        // Spotify trae las canciones del cantante escritas por el autor, pero a veces no el disco del que son («mijares noche de ronda» no se parece a «Maria
        // Bonita»): el disco se saca de las canciones mismas. Solo si esta claro que es SUYO: se llama como otra cancion del autor, o hay dos o mas de el
        private static RocolaOsSpotifyCatalogoBusqueda RocolaOsO65ConDiscos(RocolaOsPlan65 p, RocolaOsSpotifyCatalogoBusqueda r, RocolaOsSpotifyCatalogoBusqueda original)
        {
            if (p.AutorX < 0 && p.AutorY < 0) return r;
            int autor = p.AutorX >= 0 ? p.AutorX : p.AutorY; string cantante = p.AutorX >= 0 ? p.Y : p.X;
            HashSet<string> hay = new HashSet<string>(StringComparer.Ordinal);
            foreach (RocolaOsSpotifyCatalogoDisco d in r.Discos) if (d != null && d.Id != null) hay.Add(d.Id);
            List<RocolaOsSpotifyCatalogoDisco> nuevos = null;
            for (int i = 0; i < r.Canciones.Count; i++)
            {
                RocolaOsSpotifyCatalogoCancion c = r.Canciones[i];
                if (c == null || string.IsNullOrEmpty(c.DiscoId) || string.IsNullOrEmpty(c.Disco) || hay.Contains(c.DiscoId) || MotorBusqueda.Normaliza(c.Artista ?? "") != cantante) continue;
                string titulo = MotorBusqueda.Normaliza(RocolaOsO65Base(c.Titulo ?? "")), disco = MotorBusqueda.Normaliza(RocolaOsO65Base(c.Disco));
                if (!RocolaOsAutores.Escribio(autor, titulo)) continue;
                int suyas = 0;
                foreach (RocolaOsSpotifyCatalogoCancion o in r.Canciones)
                    if (o != null && o.DiscoId == c.DiscoId && MotorBusqueda.Normaliza(o.Artista ?? "") == cantante && RocolaOsAutores.Escribio(autor, MotorBusqueda.Normaliza(RocolaOsO65Base(o.Titulo ?? "")))) suyas++;
                if (suyas < 2 && (disco == titulo || !RocolaOsAutores.Escribio(autor, disco))) continue;
                hay.Add(c.DiscoId);
                (nuevos ?? (nuevos = new List<RocolaOsSpotifyCatalogoDisco>())).Add(new RocolaOsSpotifyCatalogoDisco { Id = c.DiscoId, Uri = c.DiscoUri ?? ("spotify:album:" + c.DiscoId), Nombre = c.Disco, Artista = c.Artista, PortadaUrl = c.PortadaUrl, Tipo = "album" });
            }
            if (nuevos == null) return r;
            if (ReferenceEquals(r, original))   // (lo guardado en memoria no se toca)
            {
                RocolaOsSpotifyCatalogoBusqueda n = new RocolaOsSpotifyCatalogoBusqueda { Consulta = r.Consulta, Tomada = r.Tomada };
                n.Canciones.AddRange(r.Canciones); n.Discos.AddRange(r.Discos); n.Artistas.AddRange(r.Artistas);
                r = n;
            }
            r.Discos.InsertRange(0, nuevos);
            return r;
        }
        // con dos nombres entra lo que es de alguno de los dos (aunque no tenga las palabras del otro) y nada mas
        private static void RocolaOsO65PuntosDos(RocolaOsPlan65 p, B2Cosa[] cosas, B2Puntos[] pt)
        {
            for (int i = 0; i < cosas.Length; i++)
            {
                string n = MotorBusqueda.Normaliza(cosas[i].Titulo ?? ""), a = MotorBusqueda.Normaliza(cosas[i].Artista ?? "");
                bool es = RocolaOsO65Tiene(a, p.X) || RocolaOsO65Tiene(a, p.Y) || RocolaOsO65Tiene(n, p.X) || RocolaOsO65Tiene(n, p.Y);
                if (es) pt[i] = new B2Puntos { Casa = true, Relevancia = 1.0, Puntos = 1000 + Math.Max(30, 150 - 12 * cosas[i].Puesto), Exacto = true };
                else if (!p.Flojo) pt[i] = default(B2Puntos);
            }
        }
        // lo repetido sale una vez, el tuyo: la cancion o el disco de Spotify que ya esta en lo tuyo (mismo nombre y mismo artista, ya limpios) no entra
        private void RocolaOsO65SinRepetidas(B2Cosa[] cosas, B2Puntos[] pt)
        {
            B2Indice ix = rocolaOsB2Ix; SearchItem[] items = rocolaOsB2Items;
            if (ix == null || items == null || lastMatches == null) return;
            for (int i = 0; i < cosas.Length; i++)
            {
                if (cosas[i].Tipo == 0 || !pt[i].Casa) continue;
                string t = cosas[i].Titulo ?? "", b = RocolaOsO65Base(t);
                string cola = t.Substring(b.Length);
                string n = MotorBusqueda.Normaliza(cola.Contains("emaster", StringComparison.OrdinalIgnoreCase) || cola.Contains("edition", StringComparison.OrdinalIgnoreCase) || cola.Contains("edición", StringComparison.OrdinalIgnoreCase) ? b : t);
                string de = MotorBusqueda.Normaliza(cosas[i].Artista ?? "");
                if (cosas[i].Tipo == 1 && (de == "various artists" || de == "varios artistas" || de == "artistas varios"))
                {
                    if (RocolaOsO65Tengo(ix, items, 1, n, "artistas varios") || RocolaOsO65Tengo(ix, items, 1, n, "varios artistas") || RocolaOsO65Tengo(ix, items, 1, n, "varios")) pt[i] = default(B2Puntos);
                }
                else if (RocolaOsO65Tengo(ix, items, cosas[i].Tipo, n, de, cosas[i].Tipo == 2 ? cosas[i].Disco : null)) pt[i] = default(B2Puntos);
            }
        }
        // el disco dice que es otra grabacion («... En Vivo», karaoke)
        private static bool RocolaOsO65OtraGrabacion(string disco)
        {
            string d = " " + MotorBusqueda.Normaliza(disco ?? "") + " ";
            return d.Contains(" en vivo ", StringComparison.Ordinal) || d.Contains(" live ", StringComparison.Ordinal) || d.Contains(" unplugged ", StringComparison.Ordinal) || d.Contains(" karaoke ", StringComparison.Ordinal);
        }
        private bool RocolaOsO65Tengo(B2Indice ix, SearchItem[] items, int tipo, string nombre, string de, string discoSp = null)
        {
            foreach (int it in ix.Iguales65(tipo, nombre, de))
            {
                if (!lastMatches.Contains(items[it])) continue;
                C65 c = RocolaOsO65C(items[it]);
                // (tu cancion «en vivo» solo por el nombre de su disco no esconde la de estudio, ni al reves)
                if (tipo == 2 && items[it].AlbumRef != null && RocolaOsO65OtraGrabacion(items[it].AlbumRef.Name) != RocolaOsO65OtraGrabacion(discoSp)) continue;
                if ((c.N == nombre || c.Igual == nombre) && c.A == de) return true;
            }
            return false;
        }

        // cuantas de Spotify hay de cada filtro: las que entran, hasta 10 de cada tipo (lo que el filtro va a ensenar), los artistas sin foto del mismo nombre como uno
        private int RocolaOsO65CuentaSp(int canciones, List<RocolaOsSpotifyCatalogoDisco> discos, List<RocolaOsSpotifyCatalogoArtista> ars, Func<int, bool> entra)
        {
            Array.Clear(rocolaOsF65Sp, 0, 4);
            for (int i = 0; i < canciones && rocolaOsF65Sp[F65Canciones] < 10; i++) if (entra(i)) rocolaOsF65Sp[F65Canciones]++;
            for (int i = 0; i < discos.Count && rocolaOsF65Sp[F65Discos] < 10; i++) if (entra(canciones + i)) rocolaOsF65Sp[F65Discos]++;
            HashSet<string> sinFoto = null;
            for (int i = 0; i < ars.Count && rocolaOsF65Sp[F65Artistas] < 10; i++)
                if (entra(canciones + discos.Count + i) && (!string.IsNullOrEmpty(ars[i].PortadaUrl) || (sinFoto ?? (sinFoto = new HashSet<string>(StringComparer.Ordinal))).Add(MotorBusqueda.Normaliza(ars[i].Nombre))))
                    rocolaOsF65Sp[F65Artistas]++;
            return rocolaOsF65Sp[1] + rocolaOsF65Sp[2] + rocolaOsF65Sp[3];
        }

        // llega la respuesta con el cursor ya en las tarjetas: lo tuyo se queda donde estaba y en las casillas reservadas entra lo de Spotify en el orden nuevo
        // (lo que se llama asi primero; el artista sin foto, al final)
        private List<SearchItem> RocolaOsO65Casillas(RocolaOsPlan65 p, List<SearchItem> xp, List<RocolaOsSpCand> sp, SearchItem todos, int k)
        {
            Dictionary<SearchItem, bool> sinFoto = new Dictionary<SearchItem, bool>();
            foreach (RocolaOsSpCand s in sp) sinFoto[s.It] = s.SinFoto;
            int n0, filtro = rocolaOsF65;
            List<SearchItem> todo = RocolaOsO65Mezcla(p, xp, sp, null, out n0), primero = new List<SearchItem>(sp.Count), despues = new List<SearchItem>();
            foreach (SearchItem it in todo) { bool f; if (sinFoto.TryGetValue(it, out f)) (f ? despues : primero).Add(it); }
            primero.AddRange(despues);
            int n = Math.Min(rocolaOsEsperas.Length, primero.Count);
            List<SearchItem> m = new List<SearchItem>(xp.Count + primero.Count + 1);
            for (int i = 0; i < k; i++) m.Add(xp[i]);
            for (int i = 0; i < n; i++) m.Add(primero[i]);
            for (int i = k; i < xp.Count; i++) m.Add(xp[i]);
            for (int i = n; i < primero.Count; i++) m.Add(primero[i]);
            if (todos != null) m.Add(todos);
            return m;
        }

        // la lista entera (lo tuyo y lo de Spotify) en un solo orden
        private List<SearchItem> RocolaOsO65Mezcla(RocolaOsPlan65 p, List<SearchItem> xp, List<RocolaOsSpCand> sp, SearchItem todos, out int nSp)
        {
            nSp = sp.Count + (todos != null ? 1 : 0);
            int tipo = rocolaOsF65 == F65Todo || !p.Filtros ? -1 : RocolaOsF65Kind(rocolaOsF65);
            List<SearchItem> delante = new List<SearchItem>(), detras = new List<SearchItem>();   // (las tarjetas de la letra no se mueven)
            List<C65> l = new List<C65>(xp.Count + sp.Count);
            foreach (SearchItem si in xp)
            {
                B2Fila f;
                if (RocolaOsBuscador2Fila(si, out f)) l.Add(RocolaOsO65Local(si, f.Rel, f.Faltan, f.Pts, f.Fija));
                else (l.Count == 0 ? delante : detras).Add(si);
            }
            foreach (RocolaOsSpCand s in sp)
            {
                if (tipo >= 0 && s.It.Kind != tipo) continue;
                C65 c = RocolaOsO65C(s.It);
                c.Rel = s.Rel; c.Faltan = s.Faltan; c.Puesto = s.Puesto; c.Conocido = s.Conocido; c.SinFoto = s.SinFoto;
                l.Add(c);
            }
            l = RocolaOsO65Ordena(p, l);
            List<SearchItem> m = new List<SearchItem>(l.Count + delante.Count + detras.Count + 1);
            m.AddRange(delante);
            foreach (C65 c in l) m.Add(c.It);
            m.AddRange(detras);
            if (tipo >= 0) m.RemoveAll(si => si.Kind != tipo);
            if (todos != null && (tipo < 0 || tipo == 1)) m.Add(todos);   // (al final: con el orden nuevo ya no le quita un lugar de la primera pantalla a lo buscado)
            return m;
        }
    }
}
#endif
