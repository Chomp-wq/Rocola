// (la 68) `rocola-xp --prueba-bus68 [igual|aguante SEGUNDOS]` (ROCOLA_OS=1 y ROCOLA_DATOS/RUN vacias): que lo que se cambio en el buscador no cambie lo que sale. Con una biblioteca
// inventada y el BuildSearchIndex de verdad:
//   1) textos y claves al pedirlos = los de la cuenta de siempre, tambien si las canciones cambian de titulo despues;
//   2) el orden por nombre ya ordenado = comparando los nombres (analisis entero, cientos de busquedas, tambien con titulos cambiados);
//   3) el celular: la respuesta entera (JSON) de api/c59/buscar con lo adelantado = sin adelantar;
//   aguante: hilos del «servidor» buscando sin parar y dejando lo suyo en una cola que la pantalla usa despues de rehacer la biblioteca, cambiar titulos y aprender.
//   Ademas, una prueba por cada falla de la revision: la biblioteca vieja se va, el primer orden vale, lo del celular se suelta y las dos salidas con candado.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsBus68Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-bus68", Form1.RocolaOsBus68Probar); RocolaOsOrdenes.ConHilos("--prueba-bus69", Form1.RocolaOsBus69Probar); }
    }

    public partial class Form1
    {
        private static readonly string[] P68Nom = { "Amor", "Noche", "Luna", "Corazón", "Cielo", "Mar", "Adiós", "Rosa", "Río", "Querida", "Sueño", "Vida", "Lluvia", "Camino", "Olvido", "Beso", "Sol", "Flor", "Tierra", "Canción" };
        private static readonly string[] P68Art = { "Los Bukis", "Mijares", "Juan Gabriel", "Rocío Dúrcal", "Luis Miguel", "José José", "Selena", "Vicente Fernández", "Timbiriche", "Banda El Recodo", "Los Tigres del Norte", "Ana Gabriel", "Marco Antonio Solís", "Agustín Lara" };
        private static int p68Bien, p68Mal;
        private static void P68Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) p68Bien++; else p68Mal++; }

        private static List<Album> P68Discos(int semilla, int discos)
        {
            Random r = new Random(semilla); List<Album> l = new List<Album>();
            Func<string> palabra = () => P68Nom[r.Next(P68Nom.Length)];
            for (int d = 0; d < discos; d++)
            {
                string artista = r.Next(3) == 0 ? P68Art[r.Next(P68Art.Length)] : "Grupo " + palabra() + " " + r.Next(discos / 6 + 1);
                Album a = new Album { Folder = "/m/" + d + " " + artista, Name = palabra() + " de " + palabra() + " " + (d % 9), Artist = artista, Letter = 'A' };
                int n = 4 + r.Next(14);
                for (int i = 0; i < n; i++)
                {
                    string t = palabra() + (r.Next(2) == 0 ? " y " + palabra() : "") + (r.Next(8) == 0 ? " (En Vivo)" : "") + (r.Next(9) == 0 ? " - " + palabra() : "");
                    if (r.Next(2) == 0) t = (i + 1).ToString("00") + (r.Next(2) == 0 ? " - " : " ") + t;
                    a.Tracks.Add(new Track { Path = a.Folder + "/" + i + ".mp3", Title = t, Artist = r.Next(10) == 0 ? P68Art[r.Next(P68Art.Length)] : artista, Album = a.Name });
                }
                l.Add(a);
            }
            return l;
        }

        private static Form1 P68Forma()
        {
            Form1 f = P65Arma().F;
            // (sin construir: las listas vacias que el constructor pondria)
            P65Pon(f, "c59SpDiscos", new Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoDisco>>(StringComparer.Ordinal)); P65Pon(f, "c59SpArtistas", new Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoArtista>>(StringComparer.Ordinal));
            P65Pon(f, "c59SpPedidos", new Dictionary<string, long>(StringComparer.Ordinal)); P65Pon(f, "c59Discos", new Dictionary<string, Queue<long>>(StringComparer.Ordinal));
            P65Pon(f, "tfRes", new Dictionary<string, TfResultado>(StringComparer.Ordinal)); P65Pon(f, "tfVueltas", new Dictionary<string, long>(StringComparer.Ordinal)); P65Pon(f, "tfSpUltima", new Dictionary<string, long>(StringComparer.Ordinal));
            P65Pon(f, "c59Norm", new C59Norm[0]); P65Pon(f, "danadas", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
            P65Pon(f, "searchIndex", new List<SearchItem>()); P65Pon(f, "rocolaOsB2Lista", new List<SearchItem>());
            return f;
        }
        // se arma como en la rocola y se espera a que el indice nuevo y el orden de nombres esten
        private static B2Indice P68Arma(Form1 f, List<Album> discos, bool esperar = true)
        {
            P65Pon(f, "albums", discos);
            f.BuildSearchIndex();
            if (!esperar) return null;
            for (int i = 0; i < 6000 && !(f.rocolaOsB2Listo && f.rocolaOsB2Ix != null); i++) Thread.Sleep(5);
            for (int i = 0; i < 6000 && f.rocolaOsB2Ix.LugaresYa?.Invoke() == null; i++) Thread.Sleep(5);
            f.RocolaOsB2Fama(f.rocolaOsB2Ix, true);
            return f.rocolaOsB2Ix;
        }

        private static List<string> P68Consultas(List<Album> discos, int semilla, int cuantas)
        {
            Random r = new Random(semilla); List<string> q = new List<string>();
            foreach (char c in "abcdefghijlmnopqrstuvyz") { q.Add(c + "o"); q.Add(c + "a"); }
            foreach (string s in new[] { "am", "amo", "amor", "amor y", "no", "noche de", "luna mar", "mijares corazon", "cancion de amor", "juan gabriel querida", "disco de rosa", "grupo 7", "en vivo", "zzz", "a b", "agustin lara mijares", "amor de noche luna" }) q.Add(s);
            while (q.Count < cuantas)
            {
                Album a = discos[r.Next(discos.Count)]; Track t = a.Tracks[r.Next(a.Tracks.Count)];
                string s = r.Next(3) == 0 ? a.Artist : r.Next(2) == 0 ? t.Title : t.Title + " " + t.Artist;
                q.Add(s.Substring(0, Math.Min(s.Length, 2 + r.Next(14))));
            }
            return q;
        }
        private static string P68Analisis(B2Analisis a)
        {
            StringBuilder s = new StringBuilder(); s.Append(a.Total).Append('/').Append(a.NTodos).Append('/').Append(a.Tipo0).Append(a.Tipo1).Append(a.Tipo2).Append(a.AlgunExacto).Append(a.HayMejor).Append(a.HayArtistaCerca);
            Action<B2Hit> h = x => s.Append(';').Append(x.It).Append(':').Append(BitConverter.DoubleToInt64Bits(x.Rel)).Append(':').Append(BitConverter.DoubleToInt64Bits(x.Pts)).Append(x.Faltan);
            h(a.Mejor); h(a.ArtistaCerca); foreach (B2Hit x in a.Top) h(x); s.Append('|'); foreach (B2Hit x in a.Artistas) h(x); s.Append('|'); foreach (B2Hit x in a.Otros) h(x); s.Append('|'); if (a.Aparte != null) foreach (B2Hit x in a.Aparte) h(x);
            s.Append('|'); for (int i = 0; i < a.NTodos; i++) s.Append(a.Todos[i]).Append(',');
            return s.ToString();
        }
        private static void P68Puestos(B2Indice ix, List<string> consultas, string que)
        {
            Func<int[]> ya = ix.LugaresYa; int distintas = 0, con = 0; long comparadas = 0;
            foreach (string q in consultas)
            {
                B2Consulta c = RocolaOsBuscador2.Prepara(q); if (c.Vacio) continue;
                foreach (int tipo in new[] { -1, 2 })
                {
                    ix.LugaresYa = ya; if (ya() != null) con++;
                    string a = P68Analisis(ix.Busca(c, RocolaOsB2Pide, true, -1, tipo, tipo >= 0 ? RocolaOsO65PorFiltro : 0));
                    ix.LugaresYa = null;
                    string b = P68Analisis(ix.Busca(c, RocolaOsB2Pide, true, -1, tipo, tipo >= 0 ? RocolaOsO65PorFiltro : 0));
                    comparadas++; if (a != b) { if (distintas++ == 0) Console.WriteLine("   distinta: «" + q + "»"); }
                }
            }
            ix.LugaresYa = ya;
            P68Si("orden por nombre ya ordenado " + que + ": " + comparadas + " busquedas, " + distintas + " distintas (con puestos en " + con + ")", distintas == 0 && con > comparadas / 2);
        }

        private static string P68Json(Form1 f, string q, string tipo, bool adelanta)
        {
            var d = new Dictionary<string, string> { { "q", q }, { "tipo", tipo } };
            object a = adelanta ? f.TfAdelanta68("GET api/c59/buscar", d) : null;
            f.TfAdelantoPon(a); f.tfYaBuscado = null;
            try { RocolaOsC59Pide p = new RocolaOsC59Pide { Nombre = "Teléfono del Dueño", Orden = "buscar", Q = d }; string s = f.C59Buscar(p); return p.Codigo + " " + s; }
            finally { f.TfAdelantoPon(null); }
        }
        private static void P68Celular(Form1 f, List<string> consultas, string que)
        {
            int distintas = 0, hechas = 0; long usados = TfAdelantosUsados; long largo = 0;
            f.RocolaOsB2Fama(f.rocolaOsB2Ix, false);
            foreach (string q in consultas)
                foreach (string tipo in new[] { "todo", "musica", "discos", "artistas" })
                {
                    string antes = P68Json(f, q, tipo, false), con = P68Json(f, q, tipo, true), otra = P68Json(f, q, tipo, true);
                    hechas++; largo += con.Length;
                    if (antes != con || antes != otra) { if (distintas++ == 0) Console.WriteLine("   distinta: «" + q + "» " + tipo + "\n   " + antes + "\n   " + con); }
                }
            P68Si("celular " + que + ": " + hechas + " respuestas (" + largo / Math.Max(1, hechas) + " letras de media), " + distintas + " distintas; hechas por el servidor " + (TfAdelantosUsados - usados), distintas == 0 && TfAdelantosUsados - usados > hechas);
        }

        private static void P68Perezoso()
        {
            Form1 f = P68Forma(); List<Album> discos = P68Discos(3, 1200);
            P68Arma(f, discos);
            P68Si("el buscador de XP quedo sin armar sus textos", rocolaOsPerezoso);
            // la cuenta de siempre, sobre gemelas con el texto puesto como lo ponia XP
            List<SearchItem> lista = f.searchIndex, gemelas = new List<SearchItem>(lista.Count);
            foreach (SearchItem si in lista)
            {
                SearchItem g = new SearchItem { Kind = si.Kind, AlbumRef = si.AlbumRef, TrackRef = si.TrackRef, Albums = si.Albums };
                g.Display = si.Kind == 0 ? si.AlbumRef.Artist : si.Kind == 1 ? si.AlbumRef.Artist + " - " + si.AlbumRef.Name : si.TrackRef.Artist + " - " + si.TrackRef.Title;
                gemelas.Add(g);
            }
            P65Pon(f, "searchIndex", gemelas); f.ClavesDelIndice(); P65Pon(f, "searchIndex", lista);
            // despues de armar, las canciones cambian de titulo y de artista (como al leer su etiqueta): la cosa debe seguir diciendo lo de antes
            int k = 0; foreach (Album a in discos) foreach (Track t in a.Tracks) if (++k % 3 == 0) { t.Title = "Otro titulo " + k; t.Artist = "Otro " + k; }
            int malas = 0;
            Thread[] hilos = new Thread[3];
            for (int h = 0; h < hilos.Length; h++)
            {
                int desde = h; hilos[h] = new Thread(() => { for (int i = desde; i < lista.Count; i++) { SearchItem s = lista[i], g = gemelas[i]; if (s.Mask != g.Mask || s.Key != g.Key || s.Display != g.Display || s.TitleAt != g.TitleAt || s.TitleLength != g.TitleLength) Interlocked.Increment(ref malas); } });
                hilos[h].Start();
            }
            foreach (Thread t in hilos) t.Join();
            P68Si("textos y claves al pedirlos: " + lista.Count + " cosas en 3 hilos a la vez, " + malas + " distintas de la cuenta de siempre", malas == 0 && lista.Count > 10000);
        }

        // los generos de cada artista contando solo lo de cada tanda = contando todo (artistas con muchos discos, con mayusculas distintas, carpetas sin artista)
        private static void P68Votos()
        {
            string[] gen = { "Banda", "Balada", "Rock", "Pop", "Cumbia", "Salsa", "" };
            Random r = new Random(21); Form1 f = P68Forma(); List<Album> discos = P68Discos(7, 3000);
            foreach (Album a in discos) { if (r.Next(9) == 0) a.Artist = a.Artist.ToUpperInvariant(); else if (r.Next(40) == 0) a.Artist = ""; }
            P65Pon(f, "albums", discos); P65Pon(f, "artistTag", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)); P65Pon(f, "discTag", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
            P65Pon(f, "letterTag", new Dictionary<char, string>()); P65Pon(f, "rocolaOsVsNuevos", new List<string>());
            P65Pon(f, "rocolaOsVotos", Activator.CreateInstance(typeof(Dictionary<string, Dictionary<string, int>>), StringComparer.OrdinalIgnoreCase)); P65Pon(f, "rocolaOsVotosDe", new List<Dictionary<string, int>>());
            int tandas = 0, solas = 0, malas = 0;
            for (int v = 0; v < 600; v++)
            {
                int n = 1 + r.Next(v < 20 ? 200 : 12);
                string[] d = new string[n], e = new string[n];
                for (int i = 0; i < n; i++) { d[i] = r.Next(30) == 0 ? "/m/no esta " + i : discos[r.Next(v % 7 == 0 ? 60 : discos.Count)].Folder; e[i] = gen[r.Next(gen.Length)]; }
                if (!f.AplicaTintesNuevos(new char[0], new string[0], d, e)) continue;
                tandas++;
                if (f.RocolaOsVotosSolo()) solas++; else f.RecalculaGenerosArtista();
                Dictionary<string, string> solo = new Dictionary<string, string>(f.artistTag, StringComparer.OrdinalIgnoreCase);
                f.RecalculaGenerosArtista();
                bool igual = solo.Count == f.artistTag.Count; if (igual) foreach (KeyValuePair<string, string> kv in f.artistTag) { string x; if (!solo.TryGetValue(kv.Key, out x) || x != kv.Value) { igual = false; break; } }
                if (!igual) malas++;
                f.artistTag.Clear(); foreach (KeyValuePair<string, string> kv in solo) f.artistTag[kv.Key] = kv.Value;   // (se sigue con lo que dejo la de solo)
            }
            P68Si("genero de cada artista contando solo la tanda: " + tandas + " tandas (" + solas + " sin contar todo), " + malas + " distintas; " + f.artistTag.Count + " artistas con genero", malas == 0 && solas > tandas / 2 && f.artistTag.Count > 100);
        }

        // MEDIDA: procesador del hilo (ns de /proc/thread-self/schedstat), 101 000 cosas; ROCOLA_SIN_PEREZA=1 para la memoria de antes
        [StructLayout(LayoutKind.Sequential)] private struct P68Tiempo { internal long S, Ns; }
        [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int P68Reloj(int cual, out P68Tiempo t);
        private static long P68Ns() { P68Tiempo t; P68Reloj(3, out t); return t.S * 1000000000L + t.Ns; }   // (CLOCK_THREAD_CPUTIME_ID)
        private static double P68Ms(Action a) { long t = P68Ns(); a(); return (P68Ns() - t) / 1e6; }
        private static double P68Med(List<double> l) { l.Sort(); return l[l.Count / 2]; }
        private static int P68Medir()
        {
            Form1 f = P68Forma(); List<Album> discos = P68Discos(1, 8400);
            long m0 = GC.GetTotalMemory(true); P65Pon(f, "albums", discos); double armar = P68Ms(f.BuildSearchIndex); long m1 = GC.GetTotalMemory(true);
            Console.WriteLine("BuildSearchIndex (hilo de la pantalla): " + armar.ToString("0") + " ms; queda ocupado " + ((m1 - m0) / 1048576.0).ToString("0.0") + " MB (perezoso=" + rocolaOsPerezoso + ")");
            B2Indice ix = P68Arma(f, discos); List<string> q = P68Consultas(discos, 5, 200);
            Func<int[]> ya = ix.LugaresYa;
            for (int v = 0; v < 3; v++)
            {
                List<double> con = new List<double>(), sin = new List<double>();
                foreach (string s in q)
                {
                    B2Consulta c = RocolaOsBuscador2.Prepara(s); if (c.Vacio) continue;
                    ix.LugaresYa = ya; con.Add(P68Ms(() => ix.Busca(c, RocolaOsB2Pide, true)));
                    ix.LugaresYa = null; sin.Add(P68Ms(() => ix.Busca(c, RocolaOsB2Pide, true)));
                }
                ix.LugaresYa = ya;
                double tc = 0, ts = 0; foreach (double d in con) tc += d; foreach (double d in sin) ts += d;
                Console.WriteLine("una busqueda (" + ix.N + " cosas, " + con.Count + " escritas), vuelta " + v + ": comparando nombres media " + (ts / sin.Count).ToString("0.00") + " mediana " + P68Med(sin).ToString("0.00") + " max " + sin[sin.Count - 1].ToString("0.0") + " ms; ya ordenados media " + (tc / con.Count).ToString("0.00") + " mediana " + P68Med(con).ToString("0.00") + " max " + con[con.Count - 1].ToString("0.0") + " ms");
            }
            f.RocolaOsB2Fama(f.rocolaOsB2Ix, false);
            for (int v = 0; v < 3; v++)
            {
                double sin = 0, con = 0, servidor = 0; int n = 0;
                foreach (string s in q.GetRange(0, 100))
                {
                    var d = new Dictionary<string, string> { { "q", s }, { "tipo", "todo" } };
                    Func<object, double> pantalla = a => P68Ms(() => { f.TfAdelantoPon(a); f.tfYaBuscado = null; try { f.C59Buscar(new RocolaOsC59Pide { Nombre = "Teléfono del Dueño", Orden = "buscar", Q = d }); } finally { f.TfAdelantoPon(null); } });
                    sin += pantalla(null); object o = null; servidor += P68Ms(() => o = f.TfAdelanta68("GET api/c59/buscar", d)); con += pantalla(o); n++;
                }
                Console.WriteLine("busqueda del celular, vuelta " + v + " (" + n + "): en la pantalla antes " + (sin / n).ToString("0.00") + " ms, ahora " + (con / n).ToString("0.00") + " ms (el servidor pone " + (servidor / n).ToString("0.00") + " ms en su hilo)");
            }
            for (int v = 0; v < 3; v++) Console.WriteLine("tus artistas para Spotify: " + P68Ms(() => { HashSet<string> h; Dictionary<string, HashSet<string>> dd; RocolaOsSpTuyosCuenta(discos, out h, out dd); RocolaOsSpClavesDe(h); }).ToString("0.0") + " ms (ya no en la pantalla)");
            // generos por artista
            P65Pon(f, "artistTag", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)); P65Pon(f, "discTag", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
            P65Pon(f, "letterTag", new Dictionary<char, string>()); P65Pon(f, "rocolaOsVsNuevos", new List<string>());
            P65Pon(f, "rocolaOsVotos", new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase)); P65Pon(f, "rocolaOsVotosDe", new List<Dictionary<string, int>>());
            Random r = new Random(4); string[] gen = { "Banda", "Balada", "Rock", "Pop", "Cumbia" };
            foreach (Album a in discos) if (r.Next(5) != 0) f.discTag[a.Folder] = gen[r.Next(gen.Length)];
            f.RecalculaGenerosArtista(); f.RocolaOsVotosSolo();
            for (int v = 0; v < 3; v++)
            {
                double solo = 0, todo = 0;
                for (int t = 0; t < 100; t++)
                {
                    string[] d = new string[4], e = new string[4]; for (int i = 0; i < 4; i++) { d[i] = discos[r.Next(discos.Count)].Folder; e[i] = gen[r.Next(gen.Length)]; }
                    if (!f.AplicaTintesNuevos(new char[0], new string[0], d, e)) continue;
                    solo += P68Ms(() => f.RocolaOsVotosSolo()); todo += P68Ms(f.RecalculaGenerosArtista);
                }
                Console.WriteLine("genero por artista, por tanda, vuelta " + v + ": todo " + (todo / 100).ToString("0.00") + " ms, solo la tanda " + (solo / 100).ToString("0.000") + " ms");
            }
            P68Adelanto(ix);
            return 0;
        }

        // ADELANTAR LA LETRA BAJO EL CURSOR (tirones-1; NO SE PUSO, esta es la cuenta de por que): con las flechas se pasa por teclas que no se van a apretar; si en cada una el cursor
        // para ~250 ms, cada una se buscaria de fondo y solo la ultima sirve. Aqui se anda el teclado QWERTY de una letra a la siguiente y se cobra, en procesador del hilo, lo
        // que costaria cada busqueda (la biblioteca y «Interpreta»): lo tirado (teclas de paso) contra lo que se le quitaria a la pantalla (la tecla apretada)
        private static void P68Adelanto(B2Indice ix)
        {
            string[] filas = { "qwertyuiop", "asdfghjklñ", "zxcvbnm" };
            Func<char, int> fila = ch => filas[0].IndexOf(ch) >= 0 ? 0 : filas[1].IndexOf(ch) >= 0 ? 1 : 2;
            string[] palabras = { "amor", "mijares", "bukis", "gabriel", "selena", "luismiguel", "corazon", "querida", "noche", "vicente", "timbiriche", "recodo", "tigres", "cielo", "olvido", "lluvia" };
            for (int v = 0; v < 2; v++)
            {
                double tirado = 0, util = 0; int paso = 0, letras = 0;
                Func<string, double> cuesta = s => P68Ms(() => { B2Consulta c = RocolaOsBuscador2.Prepara(s); if (!c.Vacio) ix.Busca(c, RocolaOsB2Pide, true); if (s.Length >= 3) RocolaOsBuscador2.Interpreta(s + (v == 0 ? "" : " ")); });
                foreach (string w in palabras)
                {
                    int f = 0, col = 0;   // (se empieza en la q)
                    for (int i = 0; i < w.Length; i++)
                    {
                        int fd = fila(w[i]), cd = filas[fd].IndexOf(w[i]); string antes = w.Substring(0, i);
                        while (f != fd || col != cd)
                        {
                            if (f != fd) { int nf = f + Math.Sign(fd - f); double x = col + (f == 2 ? 1.5 : 0); col = Math.Max(0, Math.Min(filas[nf].Length - 1, (int)Math.Round(x - (nf == 2 ? 1.5 : 0)))); f = nf; }
                            else col += Math.Sign(cd - col);
                            if (f != fd || col != cd) { tirado += cuesta(antes + filas[f][col]); paso++; }
                        }
                        util += cuesta(antes + w[i]); letras++;
                    }
                }
                Console.WriteLine("adelantar la letra, vuelta " + v + ": " + letras + " letras, " + paso + " teclas de paso (" + ((double)paso / letras).ToString("0.0") + " por letra); la pantalla se ahorraria " + (util / letras).ToString("0.00") + " ms por letra; de paso se tirarian " + (tirado / letras).ToString("0.00") + " ms por letra (" + (tirado / util).ToString("0.0") + " veces lo ahorrado)");
            }
        }

        // AGUANTE, CON LOS DOS HILOS CRUZADOS: el «servidor» calcula sin parar y deja lo suyo en una cola; la pantalla lo usa DESPUES de haber cambiado titulos, lo mas pedido,
        // lo escrito en la rocola, lo aprendido y la biblioteca entera. Cada respuesta se compara con la de siempre, hecha en ese momento
        private static void P68Aguante(Form1 f, List<Album> discos, List<string> q, int segundos)
        {
            List<Album>[] bibliotecas = { discos, P68Discos(2, 2200), P68Discos(4, 1800) };
            P68Arma(f, discos);
            object cj = new object(); Queue<KeyValuePair<Dictionary<string, string>, object>> cola = new Queue<KeyValuePair<Dictionary<string, string>, object>>();
            bool fin = false; int comparadas = 0, distintas = 0, conAdelanto = 0, rehechas = 0, repetidas = 0, k = 0; long usados = TfAdelantosUsados, tarde = TfAdelantosNo; Exception mala = null; Random r = new Random(5);
            Thread[] servidores = new Thread[3];
            for (int h = 0; h < servidores.Length; h++)
            {
                int semilla = 100 + h;
                servidores[h] = new Thread(() =>
                {
                    Random s = new Random(semilla);
                    while (!Volatile.Read(ref fin))
                    {
                        try
                        {
                            lock (cj) if (cola.Count > 6) { Monitor.Wait(cj, 5); continue; }
                            var d = new Dictionary<string, string> { { "q", q[s.Next(s.Next(2) == 0 ? 12 : q.Count)] }, { "tipo", s.Next(2) == 0 ? "todo" : "musica" } };
                            object o = f.TfAdelanta68("GET api/c59/buscar", d); lock (cj) cola.Enqueue(new KeyValuePair<Dictionary<string, string>, object>(d, o));
                        }
                        catch (Exception ex) { mala = ex; }
                    }
                });
                servidores[h].Start();
            }
            Func<Dictionary<string, string>, object, string> responde = (d, o) =>
            {
                f.TfAdelantoPon(o); f.tfYaBuscado = null;
                try { var p = new RocolaOsC59Pide { Nombre = "Teléfono del Dueño", Orden = "buscar", Q = d }; string s = f.C59Buscar(p); return p.Codigo + " " + s; }
                finally { f.TfAdelantoPon(null); }
            };
            long hasta = Environment.TickCount64 + segundos * 1000L, otra = Environment.TickCount64 + 2500;
            while (Environment.TickCount64 < hasta)
            {
                KeyValuePair<Dictionary<string, string>, object> x; lock (cj) { if (cola.Count == 0) { Monitor.Wait(cj, 1); continue; } x = cola.Dequeue(); Monitor.PulseAll(cj); }
                k++; if (x.Value != null) conAdelanto++;
                // el indice (y lo aprendido) los publica otro hilo en cualquier momento: si algo se publica ENTRE las dos respuestas, son de momentos distintos y se repite la pareja
                // (con lo mismo que trajo el servidor)
                string con = null, sin = null;
                for (int vez = 0; vez < 20; vez++)
                {
                    int gen = RocolaOsBuscador2.Generacion; bool listo = f.rocolaOsB2Listo;
                    con = responde(x.Key, x.Value); sin = responde(x.Key, null);
                    if (gen == RocolaOsBuscador2.Generacion && listo == f.rocolaOsB2Listo) break;
                    repetidas++;
                }
                comparadas++;
                if (con != sin && distintas++ == 0) Console.WriteLine("   distinta: «" + x.Key["q"] + "» " + x.Key["tipo"] + "\n   " + sin + "\n   " + con);
                if (k % 60 == 0) { Track t = f.albums[r.Next(f.albums.Count)].Tracks[0]; t.Title = P68Nom[r.Next(P68Nom.Length)] + " " + k; RocolaOsB2TituloNuevo(t.Path); }
                if (k % 110 == 0) { f.songCounts[f.albums[r.Next(f.albums.Count)].Tracks[0].Path] = r.Next(40); f.RocolaOsB2Fama(f.rocolaOsB2Ix, true); }
                if (k % 170 == 0) f.RocolaOsBuscador2Calcula(q[r.Next(q.Count)], new List<SearchItem>());
                if (k % 90 == 0) RocolaOsBuscador2.Aprende(new List<B2Aprendido> { new B2Aprendido { Tipo = 0, Nombre = "Artista " + r.Next(500) } });
                if (k % 250 == 0) f.RocolaOsGemeloLate(Environment.TickCount64 + TfGemeloViveMs);
                if (Environment.TickCount64 > otra) { bool espera = r.Next(3) != 0; P68Arma(f, bibliotecas[r.Next(bibliotecas.Length)], espera); rehechas++; if (!espera) Thread.Sleep(r.Next(60)); otra = Environment.TickCount64 + 2000; }
            }
            Volatile.Write(ref fin, true); foreach (Thread t in servidores) t.Join();
            usados = TfAdelantosUsados - usados;
            P68Si("aguante " + segundos + " s con 3 hilos buscando a la vez: biblioteca rehecha " + rehechas + " veces, " + comparadas + " respuestas usadas despues de los cambios (" + conAdelanto + " con busqueda del servidor, " + usados + " tomadas, " + (TfAdelantosNo - tarde) + " buscadas otra vez, " + repetidas + " parejas repetidas por publicarse algo en medio), " + distintas + " distintas" + (mala != null ? "; " + mala : ""),
                mala == null && distintas == 0 && usados > 500 && rehechas > 2);
        }

        // ---------- lo que hallo el revisor, una prueba por falla ----------
        private static Form1 P68FormaGeneros()
        {
            Form1 f = P68Forma();
            P65Pon(f, "artistTag", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)); P65Pon(f, "discTag", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
            P65Pon(f, "letterTag", new Dictionary<char, string>()); P65Pon(f, "rocolaOsVsNuevos", new List<string>());
            P65Pon(f, "rocolaOsVotos", new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase)); P65Pon(f, "rocolaOsVotosDe", new List<Dictionary<string, int>>());
            return f;
        }
        private static void P68Gc() { for (int i = 0; i < 4; i++) { GC.Collect(2, GCCollectionMode.Forced, true); GC.WaitForPendingFinalizers(); } }
        // (aparte y sin meter en quien llama: que no quede una referencia en la pila)
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference P68Tandas(Form1 f, out int solas)
        {
            List<Album> l = P68Discos(1, 3000); P68Arma(f, l); solas = 0;
            for (int v = 0; v < 6; v++)
            {
                if (!f.AplicaTintesNuevos(new char[0], new string[0], new[] { l[v].Folder, l[v + 9].Folder }, new[] { v % 2 == 0 ? "Rock" : "Pop", "Banda" })) continue;
                if (f.RocolaOsVotosSolo()) solas++; else f.RecalculaGenerosArtista();
            }
            var d = new Dictionary<string, string> { { "q", "amor" }, { "tipo", "todo" } };
            P68Json(f, "amor", "todo", true); P68Json(f, "amor", "todo", true);
            return new WeakReference(l[50].Tracks[1]);
        }
        private static void P68ViejaSeVa()
        {
            Form1 f = P68FormaGeneros(); int solas; WeakReference vieja = P68Tandas(f, out solas);
            f.discTag.Clear(); f.artistTag.Clear();
            P68Arma(f, P68Discos(2, 300)); Thread.Sleep(500); P68Gc();
            P68Si("la biblioteca vieja se va al rehacerla (con " + solas + " tandas de genero contadas de una en una y el celular usado antes)", solas > 0 && !vieja.IsAlive);
        }

        private static void P68PrimerOrden()
        {
            Form1 f = P68FormaGeneros(); List<Album> l = P68Discos(8, 1500);
            foreach (Album a in l) for (int i = 0; i < a.Tracks.Count; i++) a.Tracks[i].Title = (i + 1).ToString("00") + " " + P68Nom[(i + a.Name.Length) % P68Nom.Length] + " " + a.Name;
            RocolaOsB2Encarga = (nombre, que) => { que(); return true; };   // (la pantalla de la prueba)
            try
            {
                object antes = RocolaOsD59b.Limpios; int ordenes = Volatile.Read(ref RocolaOsB2Ordenes);
                P65Pon(f, "libBuilding", true); P65Pon(f, "albums", l); f.BuildSearchIndex();   // como al prender: las listas todavia son del hilo que lee
                for (int i = 0; i < 6000 && !f.rocolaOsB2Listo; i++) Thread.Sleep(5);
                Thread.Sleep(700);
                int mientras = Volatile.Read(ref RocolaOsB2Ordenes) - ordenes;
                P65Pon(f, "libBuilding", false);
                for (int i = 0; i < 2000 && Volatile.Read(ref RocolaOsB2Ordenes) == ordenes; i++) Thread.Sleep(5);
                Thread.Sleep(700);
                B2Indice ix = f.rocolaOsB2Ix;
                bool alaPrimera = ix.LugaresYa?.Invoke() != null;
                f.RocolaOsBuscador2Calcula("amor", new List<SearchItem>()); Thread.Sleep(500);
                int n = Volatile.Read(ref RocolaOsB2Ordenes) - ordenes;
                P68Si("el primer orden vale: mientras se lee la biblioteca " + mientras + " ordenes, despues " + n + " (la primera busqueda ya con el puesto: " + alaPrimera + "; tabla de titulos nueva: " + (RocolaOsD59b.Limpios != null && !ReferenceEquals(antes, RocolaOsD59b.Limpios)) + ")",
                    mientras == 0 && n == 1 && alaPrimera && RocolaOsD59b.Limpios != null && !ReferenceEquals(antes, RocolaOsD59b.Limpios));
                P68Si("tus artistas ya contados al prender (antes no: libBuilding puesto y se saltaba): " + (f.rocolaOsSpTuyos == null ? 0 : f.rocolaOsSpTuyos.Count), !RocolaOs.Encendida("spotify") || (f.rocolaOsSpTuyos != null && f.rocolaOsSpTuyos.Count > 0 && ReferenceEquals(f.rocolaOsSpTuyosLista, l)));
            }
            finally { RocolaOsB2Encarga = null; }
        }

        private static void P68Gemelo()
        {
            Form1 f = P68Forma(); List<Album> l = P68Discos(1, 8400); P68Arma(f, l); List<string> q = P68Consultas(l, 5, 100);
            P68Json(f, "amor", "todo", false); P68Gc(); long sinEl = GC.GetTotalMemory(true);
            string antes = null; foreach (string s in q) antes = P68Json(f, s, "todo", true);
            P68Gc(); long conEl = GC.GetTotalMemory(true); long ahora = Environment.TickCount64;
            f.RocolaOsGemeloLate(ahora + TfGemeloViveMs - 60000); bool sigue = f.tfGemelo != null && f.tfNormas != null;
            f.RocolaOsGemeloLate(ahora + TfGemeloViveMs + 1); bool suelto = f.tfGemelo == null && f.tfNormas == null && f.tfAdelantoAntes == null;
            P68Gc(); long despues = GC.GetTotalMemory(true);
            string otra = P68Json(f, q[q.Count - 1], "todo", true);
            P68Si("lo del celular se suelta a los 5 minutos sin buscar (ocupa " + ((conEl - sinEl) / 1048576.0).ToString("0.0") + " MB; soltado quedan " + ((despues - sinEl) / 1048576.0).ToString("0.0") + "), y la siguiente busqueda sale igual", sigue && suelto && despues - sinEl < (conEl - sinEl) / 2 && otra == antes && f.tfGemelo != null);
        }

        private static void P68Salidas()
        {
            Form1 f = P68Forma(); List<Album> l = P68Discos(1, 600);
            foreach (bool revienta in new[] { false, true })
            {
                P68Arma(f, l); var d = new Dictionary<string, string> { { "q", "amor" } };
                object primero = f.TfAdelanta68("api/pedir/buscar", d), igual = null;
                f.TfPruebaDentro = () => { Thread t = new Thread(() => f.RocolaOsBuscador2Invalida()); t.Start(); t.Join(); if (revienta) throw new InvalidOperationException("(prueba)"); };
                try { igual = f.TfAdelanta68("api/pedir/buscar", d); } finally { f.TfPruebaDentro = null; }
                bool salida = revienta ? igual == null : ReferenceEquals(primero, igual);
                P68Si("la biblioteca se suelta con el candado puesto y se sale por " + (revienta ? "el fallo" : "la respuesta ya hecha") + ": no queda nada de la vieja", primero != null && salida && f.tfGemelo == null && f.tfGemeloDe == null && f.tfAdelantoAntes == null);
            }
        }

        internal static int RocolaOsBus68Probar(string[] args)
        {
            RocolaOsBuscador2Apodos.SinArchivo = true;
            Directory.CreateDirectory(RocolaOs.Run("rocola-xp/spotify/portadas"));
            RocolaOsBusca65.PruebaMejor = true; RocolaOsBusca65.PruebaFiltros = true;
            if (args.Length > 0 && args[0] == "medir") return P68Medir();
            P68Perezoso();
            P68Votos();
            P68ViejaSeVa();
            P68PrimerOrden();
            P68Gemelo();
            P68Salidas();
            Form1 f = P68Forma(); List<Album> discos = P68Discos(1, 2500);
            f.artistCounts["Mijares"] = 40; foreach (Album a in discos) if (a.Tracks[0].Path.Length % 7 == 0) f.songCounts[a.Tracks[0].Path] = a.Tracks.Count;
            B2Indice ix = P68Arma(f, discos);
            List<string> q = P68Consultas(discos, 5, 250);
            P68Puestos(ix, q, "(recien armado)");
            // titulos que cambian (la etiqueta al sonar): esas se comparan por su nombre de ahora
            Random r = new Random(9); int cambiadas = 0;
            foreach (Album a in discos) foreach (Track t in a.Tracks) if (r.Next(20) == 0) { t.Title = P68Nom[r.Next(P68Nom.Length)] + " nuevo"; RocolaOsB2TituloNuevo(t.Path); cambiadas++; }
            P68Puestos(ix, q, "(con " + cambiadas + " titulos cambiados)");
            P68Celular(f, q, "(recien armado)");
            if (args.Length > 0 && args[0] == "aguante")
            {
                P68Aguante(f, discos, q, args.Length > 1 ? int.Parse(args[1]) : 60);
                ix = P68Arma(f, discos);
                P68Puestos(ix, q, "(tras el aguante)");
                P68Celular(f, q.GetRange(0, 60), "(tras el aguante)");
            }
            Console.WriteLine("\nRESULTADO: " + p68Bien + " BIEN, " + p68Mal + " MAL");
            return p68Mal == 0 ? 0 : 1;
        }
    }
}
#endif
