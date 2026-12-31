// (la 65) `rocola-xp --prueba-busca65 [ARCHIVO]` (ROCOLA_OS=1 y ROCOLA_DATOS/RUN vacias): el orden nuevo del buscador con una biblioteca y una Spotify inventadas, usando
// el codigo de verdad (el motor, RocolaOsBuscador2Calcula y RocolaOsSpotifyMezcla2) en un Form1 sin arrancar. Cada busqueda dice que debe salir en que lugares; y en
// ARCHIVO queda la lista de la 64 (la clave apagada) al lado de la nueva.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsBusca65Prueba
    {
        internal static int Prueba(string[] a) { return Form1.RocolaOsBusca65Probar(a); }
    }

    public partial class Form1
    {
        private sealed class P65
        {
            internal Form1 F; internal List<SearchItem> Items = new List<SearchItem>();
            internal List<RocolaOsSpotifyCatalogoCancion> Canciones = new List<RocolaOsSpotifyCatalogoCancion>();
            internal List<RocolaOsSpotifyCatalogoDisco> Discos = new List<RocolaOsSpotifyCatalogoDisco>();
            internal List<RocolaOsSpotifyCatalogoArtista> Artistas = new List<RocolaOsSpotifyCatalogoArtista>();
            internal Dictionary<string, RocolaOsSpotifyCatalogoBusqueda> Fijas = new Dictionary<string, RocolaOsSpotifyCatalogoBusqueda>();
            internal int Id;

            // ---------- lo tuyo ----------
            internal void Disco(string artista, string disco, params string[] pistas)
            {
                Album al = new Album { Folder = "/m/" + artista + "/" + disco, Name = disco, Artist = artista, Letter = 'A' };
                F.albums.Add(al);
                Items.Add(new SearchItem { Kind = 1, Display = artista + " - " + disco, Key = "", AlbumRef = al });
                for (int i = 0; i < pistas.Length; i++)
                {
                    string[] t = pistas[i].Split('|');
                    Track tr = new Track { Path = al.Folder + "/" + (i + 1) + ".mp3", Title = t[0], Artist = t.Length > 1 ? t[1] : artista, Album = disco };
                    al.Tracks.Add(tr);
                    Items.Add(new SearchItem { Kind = 2, Display = tr.Artist + " - " + tr.Title, Key = "", AlbumRef = al, TrackRef = tr });
                }
                if (artista != "Artistas Varios" && !Items.Exists(x => x.Kind == 0 && x.Display == artista))
                    Items.Add(new SearchItem { Kind = 0, Display = artista, Key = "", AlbumRef = al, Albums = new List<Album> { al } });
            }

            // ---------- lo de Spotify ----------
            private string Foto(string id) { File.WriteAllText(Path.Combine(RocolaOs.Run("rocola-xp/spotify/portadas"), id + ".jpg"), ""); return "https://ejemplo.invalid/" + id; }
            internal RocolaOsSpotifyCatalogoArtista Ar(string nombre, bool foto)
            {
                string id = "ar" + (++Id);
                RocolaOsSpotifyCatalogoArtista x = new RocolaOsSpotifyCatalogoArtista { Id = id, Uri = "spotify:artist:" + id, Nombre = nombre, PortadaUrl = foto ? Foto(id) : null };
                Artistas.Add(x); return x;
            }
            internal RocolaOsSpotifyCatalogoCancion Ca(string titulo, string artista, string disco)
            {
                string id = "ca" + (++Id);
                List<string> ids = new List<string>();
                foreach (RocolaOsSpotifyCatalogoArtista x in Artistas) if (x.PortadaUrl != null && x.Nombre == artista) ids.Add(x.Id);
                RocolaOsSpotifyCatalogoCancion c = new RocolaOsSpotifyCatalogoCancion { Id = id, Uri = "spotify:track:" + id, Titulo = titulo, Artista = artista, Disco = disco, DiscoId = "de" + id, DiscoUri = "spotify:album:de" + id, PortadaUrl = Foto("de" + id), DuracionMs = 180000, ArtistaIds = ids.ToArray(), Explicita = 0 };
                Canciones.Add(c); return c;
            }
            internal RocolaOsSpotifyCatalogoDisco Di(string nombre, string artista)
            {
                string id = "di" + (++Id);
                RocolaOsSpotifyCatalogoDisco d = new RocolaOsSpotifyCatalogoDisco { Id = id, Uri = "spotify:album:" + id, Nombre = nombre, Artista = artista, PortadaUrl = Foto(id), Tipo = "album" };
                Discos.Add(d); return d;
            }
            // una Spotify de juguete: lo que tiene todas las palabras y luego lo que tiene dos de tres, hasta 10 de cada tipo
            private static List<T> Halla<T>(List<T> l, Func<T, string> texto, string[] q)
            {
                List<T> todas = new List<T>(), casi = new List<T>();
                foreach (T x in l)
                {
                    string t = " " + MotorBusqueda.Normaliza(texto(x)); int n = 0;
                    foreach (string w in q) if (t.Contains(" " + w, StringComparison.Ordinal)) n++;
                    if (n == q.Length) todas.Add(x); else if (q.Length >= 2 && n * 2 >= q.Length) casi.Add(x);
                }
                todas.AddRange(casi);
                if (todas.Count > 10) todas.RemoveRange(10, todas.Count - 10);
                return todas;
            }
            internal RocolaOsSpotifyCatalogoBusqueda Busca(string q)
            {
                q = MotorBusqueda.Normaliza(q);
                RocolaOsSpotifyCatalogoBusqueda b;
                if (Fijas.TryGetValue(q, out b)) return b;
                List<string> w = new List<string>(q.Split(' ')); w.RemoveAll(x => x == "con" || x == "de" || x == "y");
                string[] a = w.ToArray();
                b = new RocolaOsSpotifyCatalogoBusqueda { Consulta = q, Tomada = Environment.TickCount64 };
                b.Canciones = Halla(Canciones, c => c.Titulo + " " + c.Artista + " " + c.Disco, a);
                b.Discos = Halla(Discos, d => d.Nombre + " " + d.Artista, a);
                b.Artistas = Halla(Artistas, x => x.Nombre, a);
                return b;
            }

            // ---------- una busqueda, como en la rocola ----------
            internal List<SearchItem> Corre(string q, bool mejor, bool sinSpotify = false, int filtro = 0)
            {
                RocolaOsBusca65.PruebaMejor = mejor; RocolaOsBusca65.PruebaFiltros = mejor;
                F.rocolaOsO65Plan = null; F.rocolaOsF65 = 0;
                List<SearchItem> res = null;
                for (int vuelta = 0; vuelta < (filtro == 0 ? 1 : 2); vuelta++)
                {
                    if (vuelta == 1) F.rocolaOsF65 = filtro;
                    res = new List<SearchItem>();
                    if (!F.RocolaOsBuscador2Calcula(q, res)) return res;
                    F.lastMatches = F.RocolaOsBuscador2Aciertos(); F.rocolaOsB2Mando = true;
                }
                if (sinSpotify) return res;
                Array.Clear(F.rocolaOsF65Sp, 0, 4);
                RocolaOsPlan65 p = F.RocolaOsO65De(q);
                string para = p != null && p.ParaSpotify != null ? p.ParaSpotify : RocolaOsBuscador2.Interpreta(q).ParaSpotify;
                int n;
                // la memoria de juguete solo tiene la segunda pregunta, y despues de «pedirla»
                F.RocolaOsO65PruebaMemoria = x => { RocolaOsPlan65 y = F.rocolaOsO65Plan; return y != null && y.Segunda == x ? Busca(x) : null; };
                return F.RocolaOsSpotifyMezcla2(res, Busca(para), q, false, out n);
            }
        }

        private static string P65Ficha(SearchItem s)
        {
            bool sp = s.AlbumRef != null && RocolaOsEsSpotify(s.AlbumRef);
            C65 c = RocolaOsO65C(s);
            string t = s.Kind == 0 ? "Art:" + s.Display : s.Kind == 1 ? "Disco:" + (s.AlbumRef != null ? s.AlbumRef.Name + "|" + s.AlbumRef.Artist : s.Display) : "Canc:" + (s.TrackRef != null ? s.TrackRef.Title + "|" + s.TrackRef.Artist : s.Display);
            return (sp ? "" : "*") + t;
        }

        private static void P65Pon<T>(Form1 f, string campo, T v) { typeof(Form1).GetField(campo, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, v); }

        private static void P65Vacio(Form1 f, string campo)
        {
            FieldInfo fi = typeof(Form1).GetField(campo, BindingFlags.Instance | BindingFlags.NonPublic);
            if (fi.GetValue(f) == null) fi.SetValue(f, new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase));
        }

        private static P65 P65Arma()
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            P65Pon(f, "rocolaOsB2Lista", new List<SearchItem>()); P65Pon(f, "rocolaOsB2Filas", new Dictionary<SearchItem, B2Fila>());
            P65Pon(f, "rocolaOsF65Cuenta", new int[4]); P65Pon(f, "rocolaOsF65Loc", new int[4]); P65Pon(f, "rocolaOsF65Sp", new int[4]);
            P65Vacio(f, "durCache"); P65Vacio(f, "durFast");
            P65Pon(f, "rocolaOsO65Buscadas", new List<KeyValuePair<string, long>>()); P65Pon(f, "queue", new List<PlayItem>());
            f.rocolaOsO65Antes = ""; P65Pon(f, "albums", new List<Album>()); f.songCounts = new Dictionary<string, int>(); f.artistCounts = new Dictionary<string, int>();
            f.rocolaOsSpDiscos = new Dictionary<string, Album>(StringComparer.Ordinal); f.rocolaOsSpDeDisco = new Dictionary<Album, RocolaOsSpotifyCatalogoDisco>();
            f.rocolaOsSpDeArtista = new Dictionary<Album, RocolaOsSpotifyCatalogoArtista>(); f.rocolaOsSpCanciones = new Dictionary<string, RocolaOsSpotifyCatalogoCancion>(StringComparer.Ordinal);
            return new P65 { F = f };
        }

        private static void P65Cierra(P65 p)
        {
            Form1 f = p.F;
            Dictionary<string, int> pr, pa;
            B2Indice ix = RocolaOsB2Construye(p.Items.ToArray(), out pr, out pa);
            P65Pon(f, "searchIndex", p.Items); f.rocolaOsB2Ix = ix; f.rocolaOsB2Items = p.Items.ToArray(); f.rocolaOsB2PorRuta = pr; f.rocolaOsB2PorArtista = pa; f.rocolaOsB2Listo = true;
            f.rocolaOsB2FamaCuentas = -1;
            RocolaOsBuscador2.PonLocal(ix);
            List<B2Aprendido> ap = new List<B2Aprendido>();
            foreach (RocolaOsSpotifyCatalogoArtista a in p.Artistas) ap.Add(new B2Aprendido { Tipo = 0, Nombre = a.Nombre });
            RocolaOsBuscador2.Aprende(ap);
        }

        private static P65 P65Biblioteca()
        {
            P65 p = P65Arma();
            p.Disco("Mijares", "María Bonita", "Maria Bonita", "Palabras De Mujer", "Solamente Una Vez", "Noche De Ronda", "Farolito", "Veracruz", "Santa", "Granada", "Mujer", "Aventurera", "Arrancame La Vida");
            p.Disco("Mijares", "Un Hombre Discreto", "Para Amarnos Mas", "Bella", "No Se Murio El Amor");
            p.Disco("Mijares", "Encadenado", "Soldado Del Amor", "Que Nada Nos Separe", "Uno Entre Mil");
            for (int v = 1; v <= 3; v++) p.Disco("Artistas Varios", "Los Mejores Interpretes De Agustin Lara Vol. " + v, "Agustin Lara|Agustin Lara", "Lupita Cabrera|Lupita Cabrera", "Granada|Pedro Vargas");
            p.Disco("Juan Gabriel", "Recuerdos", "Querida", "Amor Eterno", "Hasta Que Te Conoci", "Costumbres");
            p.Disco("Rocio Durcal", "Canta A Juan Gabriel", "Amor Eterno", "Se Me Olvido Otra Vez", "Costumbres", "La Gata Bajo La Lluvia");
            p.Disco("Rocio Durcal", "Juntos Otra Vez", "El Destino|Juan Gabriel y Rocio Durcal", "Dejame Vivir|Rocio Durcal con Juan Gabriel");
            p.Disco("Luis Miguel", "Romance", "No Se Tu", "La Barca", "Solamente Una Vez", "Contigo En La Distancia", "Usted");
            p.Disco("Luis Miguel", "Aries", "Suave", "Hasta Que Me Olvides", "Ayer");
            p.Disco("Jose Jose", "Secretos", "Lo Pasado Pasado", "Lo Que No Fue No Sera", "Amar Y Querer", "El Triste");
            p.Disco("Los Bukis", "Me Volvi A Acordar De Ti", "Tu Carcel", "Me Volvi A Acordar De Ti");
            p.Disco("Selena", "Amor Prohibido", "Amor Prohibido", "Bidi Bidi Bom Bom", "Como La Flor");
            p.Disco("Vicente Fernandez", "El Rey", "El Rey", "Mujeres Divinas", "Por Tu Maldito Amor");
            p.Disco("Timbiriche", "Timbiriche", "Con Todos Menos Conmigo", "Besos De Ceniza");

            RocolaOsSpotifyCatalogoArtista lara = p.Ar("Agustín Lara", true);
            p.Ar("Mijares", true); p.Ar("Luis Miguel", true); p.Ar("Juan Gabriel", true); p.Ar("Armando Manzanero", true); p.Ar("Pedro Infante", true); p.Ar("Selena", true);
            p.Ar("Maria Dolores Pradera", true); p.Ar("Perez Prado", true);
            p.Ar("Maria Bonita", false); p.Ar("MARIA BONITA", false); p.Ar("María Bonita", false);
            p.Ar("Agustín Lara Con Orquesta", false); p.Ar("Agustin Lara Jr.", false);
            p.Ca("Maria Bonita", "Agustín Lara", "Sus Grandes Exitos"); p.Ca("Maria Bonita", "Banda La Kondena", "Aires De Sinaloa Vol 2");
            p.Ca("Maria Bonita", "Maria Dolores Pradera", "Al Cabo Del Tiempo"); p.Ca("Maria Bonita", "Perez Prado", "Mambos");
            p.Ca("Maria Bonita", "Agustín Lara", "Mexico"); p.Ca("Maria Bonita - Remasterizado", "Agustín Lara", "Antologia"); p.Ca("Farolito Maria Bonita", "Marco Antonio Muñiz", "Romantico");
            p.Ca("Danzones De Agustin Lara", "Sebastian Cedillo", "Danzones"); p.Ca("Solamente Una Vez", "Agustín Lara", "Sus Grandes Exitos"); p.Ca("Solamente Una Vez", "Pedro Infante", "Boleros");
            p.Ca("Somos Novios", "Armando Manzanero", "Somos Novios"); p.Ca("Adoro", "Armando Manzanero", "Somos Novios"); p.Ca("Amorcito Corazon", "Pedro Infante", "Boleros");
            p.Ca("Amor Eterno", "Juan Gabriel", "Recuerdos II"); p.Ca("Como La Flor", "Selena", "Entre A Mi Mundo"); p.Ca("Disco Samba", "Two Man Sound", "Disco Samba");
            p.Di("María Bonita", "Orquesta La Famosa Version");
            p.Di("Mujer Divina - Homenaje a Agustin Lara", "Natalia Lafourcade"); p.Di("Mujer Divina - Homenaje a Agustin Lara (Edicion Especial)", "Natalia Lafourcade");
            p.Di("Somos Novios", "Armando Manzanero"); p.Di("Boleros", "Pedro Infante"); p.Di("Amor Prohibido", "Selena"); p.Di("Romances", "Luis Miguel");
            P65Cierra(p);
            // lo que suena y lo recien buscado, como en las fotos
            Track suena = p.F.albums[0].Tracks[1];
            p.F.nowPlaying = new PlayItem { Song = suena, Disc = p.F.albums[0] };
            p.F.rocolaOsO65Buscadas.Add(new KeyValuePair<string, long>("agustin lara", Environment.TickCount64));
            return p;
        }

        // LOS TIEMPOS POR TECLA con una biblioteca del tamano de la del bar (118 000 canciones): cada busqueda letra por letra, con la clave apagada y encendida, alternadas
        private static int P65Tiempos()
        {
            string[] a = { "amor", "noche", "corazon", "quiero", "vida", "tu", "mi", "sol", "luna", "cielo", "bonita", "mujer", "eterno", "besos", "adios", "rey", "flor", "dolor" };
            string[] n = { "lara", "mijares", "gabriel", "durcal", "miguel", "jose", "bukis", "selena", "solis", "ramos", "vargas", "infante", "aguilar", "castro" };
            Random r = new Random(7);
            P65 p = P65Arma();
            int canciones = 0, art = 0;
            while (canciones < 118000)
            {
                string artista = n[r.Next(n.Length)] + " " + n[r.Next(n.Length)] + (++art % 3 == 0 ? "" : " " + art);
                for (int d = 0; d < 3; d++)
                {
                    string[] pistas = new string[13];
                    for (int i = 0; i < pistas.Length; i++) pistas[i] = a[r.Next(a.Length)] + " " + a[r.Next(a.Length)] + (r.Next(3) == 0 ? " " + a[r.Next(a.Length)] : "");
                    p.Disco(artista, a[r.Next(a.Length)] + " " + a[r.Next(a.Length)] + " " + art + "-" + d, pistas); canciones += pistas.Length;
                }
            }
            for (int i = 0; i < 4; i++) p.Disco("Mijares", "María Bonita " + i, "Maria Bonita", "Palabras De Mujer", "Solamente Una Vez");
            p.Disco("Agustin Lara", "Exitos", "Granada");
            P65Cierra(p);
            Console.WriteLine("      biblioteca: " + p.Items.Count + " cosas, " + canciones + " canciones");
            List<string> teclas = new List<string>();
            foreach (string q in new[] { "maria bonita", "agustin lara con mijares", "amor eterno", "mijares", "juan gabriel rocio", "corazon de mujer", "la noche", "luna bonita mijares", "bukis", "quiero tu amor" })
                for (int k = 1; k <= q.Length; k++) if (q[k - 1] != ' ') teclas.Add(q.Substring(0, k));
            List<double>[] ms = { new List<double>(), new List<double>() };
            System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
            for (int vuelta = 0; vuelta < 7; vuelta++)
                foreach (string q in teclas)
                    for (int j = 0; j < 2; j++)
                    {
                        int m = (vuelta + j) & 1;
                        RocolaOsBusca65.PruebaMejor = m == 1; RocolaOsBusca65.PruebaFiltros = m == 1; p.F.rocolaOsO65Plan = null;
                        List<SearchItem> res = new List<SearchItem>();
                        sw.Restart();
                        p.F.RocolaOsBuscador2Calcula(q, res);
                        double t = sw.Elapsed.TotalMilliseconds;
                        p.F.lastMatches = p.F.RocolaOsBuscador2Aciertos();
                        if (vuelta > 0) ms[m].Add(t);
                    }
            double[] p50 = new double[2], p95 = new double[2];
            for (int m = 0; m < 2; m++)
            {
                ms[m].Sort(); p50[m] = ms[m][ms[m].Count / 2]; p95[m] = ms[m][ms[m].Count * 95 / 100];
                Console.WriteLine("      clave " + (m == 0 ? "apagada" : "encendida") + ": p50 " + p50[m].ToString("0.000") + " ms, p95 " + p95[m].ToString("0.000") + " ms, p99 " + ms[m][ms[m].Count * 99 / 100].ToString("0.000") + " ms, maximo " + ms[m][ms[m].Count - 1].ToString("0.000") + " ms (" + ms[m].Count + " teclas)");
            }
            Console.WriteLine("      p50 x" + (p50[1] / p50[0]).ToString("0.000") + ", p95 x" + (p95[1] / p95[0]).ToString("0.000"));
            RocolaOsBusca65.PruebaMejor = null; RocolaOsBusca65.PruebaFiltros = null;
            return p50[1] <= p50[0] * 1.10 && p95[1] <= p95[0] * 1.10 ? 0 : 1;
        }

        // (la 65, J-3) LAS LISTAS CORTAS POR NUMERO DAN LO MISMO QUE LAS DE ANTES: con una biblioteca de muchas canciones que empatan (los mismos puntos y hasta el
        // mismo nombre), cada busqueda letra por letra y al azar, con todos los filtros y largos, por las dos vias: todo lo que contesta el motor, campo por campo
        private static int P65Igual()
        {
            string[] a = { "amor", "noche", "corazon", "quiero", "vida", "tu", "mi", "sol", "luna", "cielo", "bonita", "mujer", "eterno", "besos", "adios", "rey", "flor", "dolor" };
            string[] n = { "lara", "mijares", "gabriel", "durcal", "miguel", "jose", "bukis", "selena", "solis", "ramos" };
            Random r = new Random(65); P65 p = P65Arma();
            for (int art = 0; art < 900; art++)
            {
                string artista = n[r.Next(n.Length)] + " " + n[r.Next(n.Length)] + (r.Next(3) == 0 ? "" : " " + art);
                string[] pistas = new string[13]; for (int i = 0; i < pistas.Length; i++) pistas[i] = a[r.Next(a.Length)] + (r.Next(2) == 0 ? "" : " " + a[r.Next(a.Length)]);
                p.Disco(artista, a[r.Next(a.Length)] + (r.Next(2) == 0 ? "" : " " + art), pistas);
            }
            P65Cierra(p);
            B2Indice ix = p.F.rocolaOsB2Ix; int bien = 0, mal = 0; long tarjetas = 0;
            List<string> qs = new List<string>();
            foreach (string q in new[] { "maria bonita", "agustin lara con mijares", "amor eterno", "losbukis", "corazon de mujer", "la noche", "bukis", "tu", "mi vida", "q", "zzz" }) for (int k = 1; k <= q.Length; k++) qs.Add(q.Substring(0, k));
            for (int i = 0; i < 500; i++) { string q = r.Next(2) == 0 ? a[r.Next(a.Length)] : n[r.Next(n.Length)]; if (r.Next(2) == 0) q += " " + a[r.Next(a.Length)]; if (r.Next(4) == 0) q += " " + n[r.Next(n.Length)]; qs.Add(q.Substring(0, 1 + r.Next(q.Length))); }
            Func<B2Hit[], string> hits = l => { StringBuilder s = new StringBuilder(); foreach (B2Hit h in l) s.Append(h.It).Append(':').Append(BitConverter.DoubleToInt64Bits(h.Pts)).Append(':').Append(BitConverter.DoubleToInt64Bits(h.Rel)).Append(h.Exacto).Append(h.EnNombre).Append(h.Tipo).Append(h.Faltan).Append(ReferenceEquals(h.Ix, ix)).Append(' '); return s.ToString(); };
            int[] largos = { 0, 1, 5, 64, 300, 1000 };
            foreach (string q in qs)
            {
                B2Consulta c = RocolaOsBuscador2.Prepara(q); if (c.Vacio) continue;
                foreach (int k in largos)
                    for (int tipo = -1; tipo < 3; tipo++)
                    {
                        string[] v = new string[2];
                        for (int j = 0; j < 2; j++)
                        {
                            B2Indice.PruebaVieja = j == 0;
                            B2Analisis x = ix.Busca(c, k, true, tipo);
                            StringBuilder s = new StringBuilder(); s.Append(x.Total).Append('/').Append(x.Tipo0).Append('/').Append(x.Tipo1).Append('/').Append(x.Tipo2).Append(x.AlgunExacto).Append(x.HayMejor).Append(x.HayArtistaCerca).Append('|');
                            s.Append(hits(x.Top)).Append('|').Append(hits(x.Artistas)).Append('|').Append(hits(x.Otros)).Append('|').Append(hits(new[] { x.Mejor })).Append(hits(new[] { x.ArtistaCerca })).Append('|');
                            for (int i = 0; i < x.NTodos; i++) s.Append(x.Todos[i]).Append(',');
                            v[j] = s.ToString(); if (j == 0) tarjetas += x.Top.Length;
                        }
                        if (v[0] == v[1]) bien++; else { mal++; if (mal < 6) Console.WriteLine("MAL «" + q + "» largo " + k + " tipo " + tipo); }
                    }
            }
            B2Indice.PruebaVieja = false;
            Console.WriteLine("busca65 igual: " + bien + " bien y " + mal + " mal (" + p.Items.Count + " cosas, " + tarjetas + " tarjetas comparadas)");
            return mal == 0 && bien > 1000 ? 0 : 1;
        }

        private static bool P65Mismas(B2Hit[] a, B2Hit[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i].It != b[i].It || a[i].Pts != b[i].Pts || a[i].Rel != b[i].Rel || a[i].Faltan != b[i].Faltan || a[i].Exacto != b[i].Exacto || a[i].EnNombre != b[i].EnNombre) return false;
            return true;
        }

        internal static int RocolaOsBusca65Probar(string[] args)
        {
            RocolaOsBuscador2.Sincrono = true; RocolaOsBuscador2Apodos.SinArchivo = true; RocolaOsBuscador2.SoloBibliotecaPrueba = false;
            Directory.CreateDirectory(RocolaOs.Run("rocola-xp/spotify/portadas"));
            if (args.Length > 0 && args[0] == "tiempos") return P65Tiempos();
            if (args.Length > 0 && args[0] == "igual") return P65Igual();
            int bien = 0, mal = 0;
            Action<string, bool> si = (que, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            P65 p = P65Biblioteca();
            StringBuilder doc = new StringBuilder("LA LISTA DEL BUSCADOR: LA DE LA 64 (clave busca_mejor=0) Y LA NUEVA. Biblioteca y Spotify inventadas. «*» = lo tuyo.\n");
            // cada caso: la busqueda y lo que debe cumplirse («a<=n texto»: el primero que contiene texto esta en el lugar n o antes; «!texto»: no sale; «a texto»: en ese lugar)
            Dictionary<string, string[]> casos = new Dictionary<string, string[]>();
            Action<string, string> caso = (q, e) => casos[q] = e.Split(';', StringSplitOptions.RemoveEmptyEntries);
            caso("maria bonita", "1 *Disco:María Bonita|Mijares;<=4 Canc:;<=4 Disco:;<=8 *Canc:Maria Bonita|Mijares;unico Art:Maria Bonita;>Canc:Maria Bonita|Agustín Lara Art:Maria Bonita");
            caso("Agustín Lara CON MIJARES", "1 *Canc:;<=4 *Disco:María Bonita|Mijares;<=3 |Mijares;<=20 *Art:Mijares;<=20 Art:Agustín Lara;>*Canc:Palabras De Mujer *Art:Mijares;>*Canc:Veracruz *Art:Mijares;!|Banda La Kondena");
            caso("agustin lara mijares", "<=4 *Disco:María Bonita|Mijares;1 *Canc:");
            caso("mijares agustin lara", "<=4 *Disco:María Bonita|Mijares;1 *Canc:");
            caso("mijares canta agustin lara", "<=4 *Disco:María Bonita|Mijares");
            caso("agustin lara con mij", "<=4 *Disco:María Bonita|Mijares");
            caso("mijares", "1 *Art:Mijares;<=4 *Disco:;<=2 *Canc:");
            caso("mija", "1 *Art:Mijares;<=4 *Disco:");
            caso("maria bonita mijares", "<=3 *Canc:Maria Bonita|Mijares;<=4 *Disco:María Bonita|Mijares");
            caso("disco maria bonita", "1 *Disco:María Bonita|Mijares;<=2 Disco:");
            caso("album maria bonita", "1 *Disco:María Bonita|Mijares");
            caso("canciones de mijares", "1 *Canc:;<=4 *Canc:");
            caso("disco samba", "<=4 Disco Samba");
            caso("maria bon", "<=4 *Disco:María Bonita|Mijares");
            caso("maria", "<=10 *Disco:María Bonita|Mijares");
            caso("palabras de mujer", "1 *Canc:Palabras De Mujer|Mijares");
            caso("solamente una vez", "<=2 *Canc:Solamente Una Vez;<=4 *Canc:Solamente Una Vez|Luis Miguel");
            caso("solamente una vez luis miguel", "1 *Canc:Solamente Una Vez|Luis Miguel");
            caso("romance", "1 *Disco:Romance|Luis Miguel");
            caso("luis miguel", "1 *Art:Luis Miguel;<=4 *Disco:");
            caso("luis mig", "1 *Art:Luis Miguel");
            caso("amor eterno", "<=2 *Canc:Amor Eterno;<=4 *Canc:Amor Eterno");
            caso("amor eterno rocio durcal", "1 *Canc:Amor Eterno|Rocio Durcal");
            caso("juan gabriel", "1 *Art:Juan Gabriel;<=4 *Disco:");
            caso("agustin", "<=6 Disco:;<=4 Canc:");
            caso("juan gabriel rocio durcal", "<=2 y Rocio Durcal;<=4 |Rocio Durcal;<=12 *Art:Juan Gabriel;<=12 *Art:Rocio Durcal");
            caso("rocio durcal juan gabriel", "<=5 Juan Gabriel");
            caso("agustin lara", "<=4 Art:Agustín Lara;<=4 Disco:");
            caso("armando manzanero", "1 Art:Armando Manzanero");
            caso("somos novios", "<=4 Canc:Somos Novios;<=4 Disco:Somos Novios");
            caso("adoro", "1 Canc:Adoro");
            caso("selena", "1 *Art:Selena;<=4 *Disco:Amor Prohibido");
            caso("amor prohibido", "<=4 *Canc:Amor Prohibido;<=4 *Disco:Amor Prohibido");
            caso("el rey", "<=4 *Canc:El Rey;<=4 *Disco:El Rey");
            caso("timbiriche", "1 *Art:Timbiriche;<=4 *Disco:Timbiriche");
            caso("jose jose", "1 *Art:Jose Jose");
            caso("el triste", "1 *Canc:El Triste");
            caso("jose jos", "1 *Art:Jose Jose;2 *Canc:Lo Pasado Pasado;3 *Canc:Lo Que No Fue;5 *Canc:Amar Y Querer;6 *Canc:El Triste");
            caso("los bukis", "1 *Art:Los Bukis;<=4 *Disco:");
            caso("losbukis", "1 *Art:Los Bukis");
            caso("vicente fernandes", "1 *Art:Vicente Fernandez");
            caso("palbras de mujer", "1 *Canc:Palabras De Mujer");
            caso("secretos", "1 *Disco:Secretos");
            caso("boleros", "<=2 Disco:Boleros");
            caso("recuerdos", "1 *Disco:Recuerdos");
            caso("hasta que te conoci", "1 *Canc:Hasta Que Te Conoci");
            caso("como la flor", "1 *Canc:Como La Flor|Selena");
            caso("artista maria bonita", "1 Art:Maria Bonita");

            foreach (KeyValuePair<string, string[]> kv in casos)
            {
                List<SearchItem> vieja = p.Corre(kv.Key, false), nueva = p.Corre(kv.Key, true);
                List<string> n = new List<string>(); foreach (SearchItem s in nueva) n.Add(P65Ficha(s));
                doc.Append("\n=== ").Append(kv.Key).Append("   (64: ").Append(vieja.Count).Append(" tarjetas; 65: ").Append(n.Count).Append(")\n");
                for (int i = 0; i < 12 && (i < vieja.Count || i < n.Count); i++)
                    doc.Append(((i + 1) + ".").PadRight(4)).Append((i < vieja.Count ? P65Ficha(vieja[i]) : "").PadRight(78)).Append(" | ").Append(i < n.Count ? n[i] : "").Append('\n');
                foreach (string e in kv.Value)
                {
                    bool ok;
                    if (e.StartsWith("unico ")) { string t = e.Substring(6); ok = n.FindAll(x => x.TrimStart('*').StartsWith(t, StringComparison.OrdinalIgnoreCase) || MotorBusqueda.Normaliza(x) == MotorBusqueda.Normaliza(t)).Count == 1; }
                    else if (e[0] == '!') ok = !n.Exists(x => x.Contains(e.Substring(1)));
                    else if (e[0] == '>')
                    {   // «>A B»: lo que contiene B sale despues de lo que contiene A
                        int c = e.IndexOf(" *Art:", 1); if (c < 0) c = e.IndexOf(" Art:", 1);
                        int i1 = n.FindIndex(x => x.Contains(e.Substring(1, c - 1))), i2 = n.FindIndex(x => x.Contains(e.Substring(c + 1)));
                        ok = i1 >= 0 && (i2 < 0 || i2 > i1);
                    }
                    else
                    {
                        bool hasta = e.StartsWith("<="); int esp = e.IndexOf(' '); int k = int.Parse(e.Substring(hasta ? 2 : 0, esp - (hasta ? 2 : 0))); string t = e.Substring(esp + 1);
                        int i = n.FindIndex(x => x.Contains(t));
                        ok = hasta ? i >= 0 && i < k : k - 1 < n.Count && n[k - 1].Contains(t);
                    }
                    si("«" + kv.Key + "»: " + e, ok);
                }
            }

            // a medio escribir, letra por letra: nunca revienta y desde «maria bon» el disco esta en las 4 primeras
            bool todo = true;
            foreach (string q in new[] { "maria bonita", "agustin lara con mijares" })
                for (int k = 1; k <= q.Length; k++)
                {
                    List<SearchItem> r = p.Corre(q.Substring(0, k).TrimEnd(), true);
                    int i = r.FindIndex(x => P65Ficha(x) == "*Disco:María Bonita|Mijares");
                    bool debe = q[0] == 'm' ? k >= 9 : k >= "agustin lara con mij".Length;
                    if (debe && (i < 0 || i > 3)) { todo = false; Console.WriteLine("      «" + q.Substring(0, k) + "»: el disco en " + (i + 1)); }
                }
            si("letra por letra los dos casos del dueno", todo);

            // sin Spotify
            List<SearchItem> s1 = p.Corre("maria bonita", true, true), s2 = p.Corre("agustin lara con mijares", true, true);
            si("sin Spotify, «maria bonita»: el disco primero y la cancion", s1.Count >= 2 && P65Ficha(s1[0]) == "*Disco:María Bonita|Mijares" && s1[1].Kind == 2);
            si("sin Spotify, dos nombres: canciones de Mijares escritas por Lara primero y su disco entre las 4", s2.Count > 3 && s2[0].Kind == 2 && P65Ficha(s2[0]).EndsWith("|Mijares") && s2.FindIndex(x => P65Ficha(x) == "*Disco:María Bonita|Mijares") < 4);

            // el filtro
            foreach (string q in new[] { "maria bonita", "agustin lara con mijares", "mijares" })
                for (int fil = 1; fil <= 3; fil++)
                {
                    List<SearchItem> r = p.Corre(q, true, false, fil);
                    int kind = RocolaOsF65Kind(fil), loc = p.F.rocolaOsF65Loc[fil], spn = p.F.rocolaOsF65Sp[fil];
                    bool solo = r.TrueForAll(x => x.Kind == kind);
                    int cuentan = r.FindAll(x => !x.Display.StartsWith("Todos los discos", StringComparison.Ordinal)).Count;
                    int suma = 0; for (int k = 1; k < 4; k++) suma += p.F.rocolaOsF65Loc[k] + p.F.rocolaOsF65Sp[k];
                    si("filtro " + fil + " en «" + q + "»: solo su tipo, " + cuentan + " tarjetas = su cuenta " + (loc + spn) + " (tuyas " + loc + " + Spotify " + spn + "; Todo " + suma + ")", solo && cuentan == loc + spn);
                    doc.Append("\n=== ").Append(q).Append("   [filtro ").Append(new[] { "Canciones", "Discos", "Artistas" }[fil - 1]).Append(" ").Append(loc + spn).Append("]\n");
                    for (int i = 0; i < r.Count && i < 8; i++) doc.Append(((i + 1) + ".").PadRight(4)).Append(P65Ficha(r[i])).Append('\n');
                }
            // lo repetido: la misma cancion y el mismo disco en Spotify y tuyos salen una vez, el tuyo
            {
                P65 g = P65Biblioteca();
                g.Ca("Maria Bonita", "Mijares", "María Bonita"); g.Di("María Bonita", "Mijares"); g.Di("Los Mejores Interpretes De Agustin Lara Vol. 1", "Various Artists");
                foreach (string q in new[] { "maria bonita", "agustin lara" })
                {
                    List<string> l = g.Corre(q, true).ConvertAll(P65Ficha);
                    si("«" + q + "» sin repetidas: lo de Spotify que ya es tuyo no sale", !l.Contains("Canc:Maria Bonita|Mijares") && !l.Contains("Disco:María Bonita|Mijares") && !l.Exists(x => x.StartsWith("Disco:Los Mejores Interpretes")) && l.Exists(x => x.StartsWith("*")));
                }
                p = P65Biblioteca();
            }
            // con numero de pista en el archivo («01 Maria Bonita»): sigue siendo la misma, sale una vez, la tuya, y antes que las de otros
            {
                P65 g = P65Arma();
                g.Disco("Mijares", "María Bonita", "01 Maria Bonita", "02 Noche De Ronda", "03 Farolito");
                g.Ar("Mijares", true); g.Ca("Maria Bonita", "Agustín Lara", "Mexico"); g.Ca("Maria Bonita", "Mijares", "María Bonita"); g.Ca("Maria Bonita (En Vivo)", "Mijares", "En Vivo");
                P65Cierra(g);
                List<string> l = g.Corre("maria bonita", true).ConvertAll(P65Ficha);
                int tuya = l.FindIndex(x => x.StartsWith("*Canc:") && x.Contains("Maria Bonita|Mijares")), otra = l.FindIndex(x => x == "Canc:Maria Bonita|Agustín Lara");
                si("«01 Maria Bonita»: sale una vez, la tuya (lugar " + (tuya + 1) + "), antes que la de otro (" + (otra + 1) + "); la de en vivo sigue", tuya >= 0 && tuya < 3 && (otra < 0 || tuya < otra) && !l.Contains("Canc:Maria Bonita|Mijares") && l.Exists(x => x.Contains("(En Vivo)")));
                p = P65Biblioteca();
            }
            // una palabra mal entre dos nombres: no se queda vacia
            {
                List<string> con = p.Corre("agustin lara con mijares", true).ConvertAll(P65Ficha), on = p.Corre("agustin lara on mijares", true).ConvertAll(P65Ficha);
                si("«agustin lara on mijares»: " + on.Count + " tarjetas, empieza como «con mijares»", on.Count >= 10 && on[0] == con[0] && on[1] == con[1] && on[3] == con[3]);
                List<string> sola = p.Corre("agustin lara on mijares", true, true).ConvertAll(P65Ficha);
                si("lo mismo sin Spotify: " + sola.Count + " tarjetas", sola.Count >= 8 && sola[0] == con[0]);
                List<string> raro = p.Corre("maria bonita zzqx", true, true).ConvertAll(P65Ficha);
                si("«maria bonita zzqx» sin Spotify: sale lo de «maria bonita» (" + raro.Count + ")", raro.Count > 0 && raro.Exists(x => x.Contains("Maria Bonita|Mijares")));
            }
            // EL CASO DEL DUENO: Mijares no esta en su biblioteca, solo en Spotify (y Spotify no sabe quien escribio las canciones)
            foreach (bool conCatalogo in new[] { false, true })
            {
                P65 g = P65Arma();
                g.Disco("Los Bukis", "Grandes Exitos", "Tu Carcel", "Mi Fantasia");
                g.Disco("Pedro Vargas", "Boleros", "Granada", "Otra Cosa");
                g.Ar("Agustín Lara", true); g.Ca("Maria Bonita", "Agustín Lara", "Mexico"); g.Ca("Solamente Una Vez", "Agustín Lara", "Mexico");
                g.Ca("Maria Bonita", "Mijares", "María Bonita"); g.Ca("Palabras De Mujer", "Mijares", "María Bonita"); g.Di("María Bonita", "Mijares");
                g.Di("María Bonita", "Orquesta La Famosa");
                P65Cierra(g);
                B2Indice cat = null;
                if (conCatalogo)
                {
                    B2Indice.Armador a = new B2Indice.Armador();
                    a.Agrega(0, 90, false, "Mijares", null, null, null); a.Agrega(1, 90, false, "María Bonita", "Mijares", null, null);
                    cat = a.Cierra(); RocolaOsBuscador2.PonCatalogo(cat);
                }
                string nom = conCatalogo ? "con catalogo" : "sin catalogo";
                List<string> l = g.Corre("agustin lara con mijares", true).ConvertAll(P65Ficha);
                string q2 = g.F.rocolaOsO65Plan.Segunda;
                si("Mijares solo en Spotify, " + nom + ": segunda pregunta «" + q2 + "»", q2 != null && q2.StartsWith("mijares ") && (!conCatalogo || q2 == "mijares maria bonita"));
                int disco = l.FindIndex(x => x.StartsWith("Disco:María Bonita|Mijares"));
                if (q2 == "mijares maria bonita") si("Mijares solo en Spotify, " + nom + ": su disco en el lugar " + (disco + 1) + " y sus canciones arriba", disco >= 0 && disco < 4 && l[0].EndsWith("|Mijares"));
                doc.Append("\n=== agustin lara con mijares   (Mijares solo en Spotify, " + nom + ")\n"); foreach (string x in l.GetRange(0, Math.Min(10, l.Count))) doc.Append(x).Append('\n');
                // «maria bonita» con Mijares recien buscado
                g.F.rocolaOsO65Buscadas.Add(new KeyValuePair<string, long>("mijares", Environment.TickCount64));
                List<string> mb = g.Corre("maria bonita", true).ConvertAll(P65Ficha);
                disco = mb.FindIndex(x => x.StartsWith("Disco:María Bonita|Mijares"));
                si("«maria bonita» con Mijares recien buscado, " + nom + ": su disco en el lugar " + (disco + 1), disco >= 0 && disco < 2);
                RocolaOsBuscador2.PonCatalogo(null);
            }
            // Spotify manda las canciones del cantante pero no su disco: el disco se saca de ellas (y no se inventa uno de un recopilatorio ni del sencillo)
            {
                RocolaOsPlan65 pl = new RocolaOsPlan65 { Dos = true, X = "agustin lara", Y = "mijares", AutorY = -1 };
                RocolaOsAutores.EsAutor("agustin lara", out pl.AutorX);
                Func<string, string, string, string, RocolaOsSpotifyCatalogoCancion> ca = (id, t, de, disco) => new RocolaOsSpotifyCatalogoCancion { Id = id, Uri = "spotify:track:" + id, Titulo = t, Artista = de, Disco = disco, DiscoId = "d" + disco, DiscoUri = "spotify:album:d" + disco };
                RocolaOsSpotifyCatalogoBusqueda b1 = new RocolaOsSpotifyCatalogoBusqueda();
                b1.Canciones.Add(ca("1", "Noche De Ronda", "Mijares", "María Bonita")); b1.Canciones.Add(ca("2", "Solamente Una Vez", "Mijares", "Boleros De Oro")); b1.Canciones.Add(ca("3", "Farolito", "Mijares", "Farolito"));
                b1.Canciones.Add(ca("4", "Granada", "Mijares", "Homenaje")); b1.Canciones.Add(ca("5", "Veracruz", "Mijares", "Homenaje")); b1.Canciones.Add(ca("6", "Rival", "Otro Cantante", "María Bonita Otra"));
                RocolaOsSpotifyCatalogoBusqueda b2 = RocolaOsO65ConDiscos(pl, b1, b1);
                List<string> ds = b2.Discos.ConvertAll(d => d.Nombre + "|" + d.Artista);
                si("el disco se saca de sus canciones: " + string.Join(", ", ds), ds.Count == 2 && ds[0] == "María Bonita|Mijares" && ds[1] == "Homenaje|Mijares" && b1.Discos.Count == 0 && b2.Canciones.Count == 6);
                b2.Canciones.Insert(0, ca("7", "Soldado Del Amor", "Mijares", "Uno Entre Mil"));
                RocolaOsSpotifyCatalogoBusqueda b3 = RocolaOsO65DeLosDosDelante(pl, b2);
                si("«de los dos»: Mijares cantando a Lara si; Lara solo, Mijares con otra cosa u otro cantante, no", RocolaOsO65DeAmbos(pl, "María Bonita (En Vivo)", "Mijares") && RocolaOsO65DeAmbos(pl, "Lo Que Sea", "Agustín Lara, Mijares")
                    && !RocolaOsO65DeAmbos(pl, "Maria Bonita", "Agustín Lara") && !RocolaOsO65DeAmbos(pl, "Soldado Del Amor", "Mijares") && !RocolaOsO65DeAmbos(pl, "Maria Bonita", "Perez Prado"));
                si("en el celular, lo de los dos va delante", b3.Canciones.Count == 7 && b3.Canciones[0].Titulo == "Noche De Ronda" && b3.Canciones[5].Titulo == "Soldado Del Amor" && b3.Discos[0].Nombre == "María Bonita");
            }
            // Spotify contesta con el cursor ya en las tarjetas: lo tuyo no se mueve y las casillas reservadas se llenan con el orden nuevo
            {
                P65 g = P65Arma();
                g.Disco("Los Bukis", "Maria Bonita Mia", "Tu Carcel", "Mi Fantasia");
                g.Ar("Maria Bonita", false); g.Ar("MARIA BONITA", false);
                g.Ca("Maria Bonita", "Agustín Lara", "Mexico"); g.Ca("Maria Bonita", "Perez Prado", "Mambos"); g.Di("María Bonita", "Mijares");
                P65Cierra(g);
                List<SearchItem> tuyas = g.Corre("maria bonita", true, true);
                g.F.searchOverlay = new SearchOverlay(); g.F.searchOverlay.FocusResults = true;
                int n0;
                List<string> l = g.F.RocolaOsSpotifyMezcla2(tuyas, g.Busca("maria bonita"), "maria bonita", true, out n0).ConvertAll(P65Ficha);
                List<string> t = tuyas.ConvertAll(P65Ficha);
                int mbArt = l.FindIndex(x => x.StartsWith("Art:")), ultimaSp = l.FindLastIndex(x => x.StartsWith("Canc:") || x.StartsWith("Disco:María Bonita|Mijares"));
                bool quietas = t.Count > 0 && l.FindAll(x => x.StartsWith("*")).Count == t.Count && l.IndexOf(t[0]) == 0;
                si("con el cursor en las tarjetas al llegar Spotify: lo tuyo en su orden y el artista sin foto (lugar " + (mbArt + 1) + ") detras de canciones y discos", quietas && mbArt > ultimaSp && ultimaSp >= 0);
                doc.Append("\n=== maria bonita   (llega con el cursor en las tarjetas)\n"); foreach (string x in l) doc.Append(x).Append('\n');
                g.F.searchOverlay = null;
                p = P65Biblioteca();
            }
            // con el cursor ya en las tarjetas, la segunda respuesta no mueve nada de lo que se ve: lo nuevo va al final
            {
                List<SearchItem> antes = p.Corre("maria bonita", true), nueva = p.Corre("agustin lara con mijares", true), m = RocolaOsO65SinMover(antes, nueva);
                bool quieto = m.Count >= antes.Count; for (int i = 0; i < antes.Count && quieto; i++) quieto = ReferenceEquals(m[i], antes[i]);
                si("con el cursor en las tarjetas lo que llega despues no mueve nada (" + antes.Count + " quietas, " + (m.Count - antes.Count) + " al final)", quieto && m.Count > antes.Count);
            }
            // un dueto y un par sin nada en comun: una sola pregunta
            {
                P65 g = P65Arma();
                g.Disco("Los Bukis", "Grandes Exitos", "Tu Carcel");
                g.Ar("Juan Gabriel", true); g.Ar("Rocio Durcal", true); g.Ar("Luis Miguel", true); g.Ar("Selena", true);
                g.Ca("Dejame Vivir", "Juan Gabriel, Rocio Durcal", "Juntos"); g.Ca("Como La Flor", "Selena", "Amor"); g.Ca("La Barca", "Luis Miguel", "Romance");
                P65Cierra(g);
                foreach (string q in new[] { "juan gabriel rocio durcal", "luis miguel selena" })
                {
                    g.Corre(q, true);
                    string q2 = g.F.rocolaOsO65Plan.Segunda;
                    si("«" + q + "»: sin segunda pregunta (" + (q2 ?? "ninguna") + ")", g.F.rocolaOsO65Plan.Dos && q2 == null);
                }
                p = P65Biblioteca();
            }
            // un grupo con «y» o «de» en el nombre no se parte en dos: su tarjeta sigue primero (con el grupo ya conocido y la primera vez)
            foreach (bool conocido in new[] { true, false })
            {
                P65 g = P65Arma();
                g.Disco("Banda El Recodo", "B", "Tres"); g.Disco("Cruz Lizarraga", "C", "Cuatro"); g.Disco("Ramon Ayala", "D", "Cinco");
                if (conocido) { g.Ar("Banda El Recodo De Cruz Lizarraga", true); g.Ar("Ramon Ayala Y Sus Bravos Del Norte", true); }
                g.Ar("Sus Bravos Del Norte", true);
                P65Cierra(g);
                if (!conocido) { g.Ar("Banda El Recodo De Cruz Lizarraga", true); g.Ar("Ramon Ayala Y Sus Bravos Del Norte", true); }
                foreach (string n in new[] { "Banda El Recodo De Cruz Lizarraga", "Ramon Ayala Y Sus Bravos Del Norte" })
                {
                    g.Ca(n + " Tema", n, "Disco");
                    List<string> l = g.Corre(n.ToLowerInvariant(), true).ConvertAll(P65Ficha);
                    int i = l.IndexOf("Art:" + n);
                    si("«" + n + "»" + (conocido ? "" : " (la primera vez)") + ": su artista en las 2 primeras (" + (i + 1) + ")", i >= 0 && i < 2);
                }
                p = P65Biblioteca();
            }
            // lo tuyo de un disco en vivo no esconde la de estudio de Spotify (ni al reves)
            {
                P65 g = P65Arma();
                g.Disco("Selena", "Selena En Vivo", "Como La Flor"); g.Disco("Selena", "Amor Prohibido", "Si Una Vez");
                g.Ar("Selena", true); g.Ca("Como La Flor", "Selena", "Entre A Mi Mundo"); g.Ca("Si Una Vez", "Selena", "Live The Last Concert"); g.Ca("Como La Flor", "Selena", "Otro En Vivo");
                P65Cierra(g);
                List<SearchItem> a = g.Corre("como la flor", true), b = g.Corre("si una vez", true);
                Func<List<SearchItem>, string, bool> sale = (l, disco) => l.Exists(x => x.AlbumRef != null && RocolaOsEsSpotify(x.AlbumRef) && x.TrackRef != null && x.TrackRef.Album == disco);
                si("la de estudio de Spotify sigue aunque tengas la de en vivo, y la otra en vivo sale una vez", sale(a, "Entre A Mi Mundo") && !sale(a, "Otro En Vivo"));
                si("la de en vivo de Spotify sigue aunque tengas la de estudio", sale(b, "Live The Last Concert"));
                p = P65Biblioteca();
            }
            // las canciones halladas por la letra no se cuelan en «Discos» ni en «Artistas»
            {
                List<SearchItem> l = new List<SearchItem> { new SearchItem { Kind = 2 }, new SearchItem { Kind = 1 } };
                p.F.rocolaOsF65 = F65Discos; p.F.RocolaOsF65SoloLoDelFiltro(l); p.F.rocolaOsF65 = F65Todo;
                si("con «Discos» puesto, lo de la letra que no es disco sale de la lista", l.Count == 1 && l[0].Kind == 1);
            }
            // filtro: lo tuyo mas alla de las 40
            {
                P65 g = P65Arma();
                for (int i = 0; i < 60; i++) g.Disco("Grupo " + i, "Fiesta " + i, "Fiesta");
                P65Cierra(g);
                List<SearchItem> r = g.Corre("fiesta", true, true, F65Discos);
                si("filtro Discos con 60 discos tuyos: salen " + r.Count + " (mas de las 40) y cuenta " + g.F.rocolaOsF65Loc[F65Discos], r.Count == 60 && g.F.rocolaOsF65Loc[F65Discos] == 60);
                p = P65Biblioteca();
            }
            // REGRESAR: la misma lista
            {
                List<SearchItem> r1 = p.Corre("maria bonita", true);
                p.F.nowPlaying = null;   // cambio lo que suena mientras estaba en el disco
                List<SearchItem> res = new List<SearchItem>(); p.F.RocolaOsBuscador2Calcula("maria bonita", res); p.F.lastMatches = p.F.RocolaOsBuscador2Aciertos(); p.F.rocolaOsB2Mando = true;
                int n; List<SearchItem> r2 = p.F.RocolaOsSpotifyMezcla2(res, p.Busca("maria bonita"), "maria bonita", false, out n);
                bool igual = r1.Count == r2.Count; for (int i = 0; igual && i < r1.Count; i++) igual = P65Ficha(r1[i]) == P65Ficha(r2[i]);
                si("buscar otra vez lo mismo (REGRESAR) da la misma lista aunque cambie lo que suena", igual);
            }
            // el celular: el orden de los grupos de «Todo» (0 = se llama justo asi, 1 = empieza asi, 2 = lo demas)
            {
                si("celular: un disco que se llama justo asi va antes que las canciones que no", C59Grupos(2, 0, 2, -1, false).StartsWith("\"discos\"", StringComparison.Ordinal));
                si("celular: con cancion y disco iguales, el disco va enseguida de tus canciones", C59Grupos(0, 0, 2, -1, false) == "\"local\",\"discos\",\"spotify\",\"artistas\"");
                si("celular: lo escrito es un artista: el primero", C59Grupos(2, 2, 0, -1, false).StartsWith("\"artistas\"", StringComparison.Ordinal));
                si("celular: sin nada igual, el orden de siempre", C59Grupos(2, 2, 2, -1, false) == "\"local\",\"spotify\",\"discos\",\"artistas\"");
                si("celular: un nombre se compara sin acentos ni mayusculas y sin lo de entre parentesis", C59Casi("María Bonita (En Vivo)", "maria bonita") == 0 && C59Casi("Maria Bonita Y Otras", "maria bonita") == 1 && C59Casi("Farolito", "maria bonita") == 2);
                si("celular: lo repetido es el mismo nombre del mismo artista", C59Llave("Maria Bonita - Remasterizado", "Mijares") == C59Llave("Maria Bonita", "Mijares") && C59Llave("Exitos", "Various Artists") == C59Llave("Exitos", "Artistas Varios") && C59Llave("Maria Bonita", "Mijares") != C59Llave("Maria Bonita", "Agustin Lara"));
            }
            // (la 67) la pestana «Canciones» del celular, y lo que se guarda entre dos preguntas iguales
            {
                P65 g = P65Arma(); Form1 f = g.F;
                for (int i = 0; i < 60; i++) g.Disco("Grupo " + i, "Viento " + i, "Viento De Abril", "Viento", "Otra Cosa", "Viento " + i, "El Viento Aquel", "Viento Y Mar", "Lluvia");
                P65Cierra(g);
                Func<bool, List<SearchItem>> tel = solo => { f.rocolaOsO65Tel = null; return f.TfBuscaLocal("viento", "viento", solo); };
                foreach (bool mejor in new[] { true, false })
                {
                    RocolaOsBusca65.PruebaMejor = mejor; RocolaOsBusca65.PruebaFiltros = mejor; f.tfYaBuscado = null;
                    string con = mejor ? "" : " (sin «busca_mejor»)";
                    List<SearchItem> mez = tel(false), can = tel(true), mez2 = tel(false), can2 = tel(true);
                    int antes = mez.FindAll(x => x.Kind == 2).Count, ahora = can.FindAll(x => x.Kind == 2).Count;
                    bool delante = can.Count >= mez.Count; for (int i = 0; delante && i < mez.Count; i++) delante = ReferenceEquals(can[i], mez[i]);
                    si("celular, «Canciones»" + con + ": salen " + ahora + " y no " + antes + ", sin repetidas", ahora == RocolaOsO65PorFiltro && new HashSet<SearchItem>(can).Count == can.Count);
                    si("celular, «Canciones»" + con + ": lo de antes, delante y en su orden; detras, solo canciones que casan", delante && can.FindIndex(mez.Count, x => x.Kind != 2 || !x.TrackRef.Title.Contains("Viento", StringComparison.Ordinal)) < 0);
                    bool igual = mez.Count == mez2.Count && can.Count == can2.Count;
                    for (int i = 0; igual && i < mez.Count; i++) igual = ReferenceEquals(mez[i], mez2[i]);
                    for (int i = 0; igual && i < can.Count; i++) igual = ReferenceEquals(can[i], can2[i]);
                    si("celular" + con + ": la misma pregunta otra vez contesta lo mismo, y «Todo» no cambia con la pestana", igual && mez.Count <= RocolaOsB2Mostrar);
                }
                RocolaOsBusca65.PruebaMejor = true; RocolaOsBusca65.PruebaFiltros = true;
                // las 300 canciones que se sacan en la misma vuelta son las mismas que buscandolas aparte
                {
                    B2Indice ix = f.rocolaOsB2Ix; bool igual = true; int cuantas = 0;
                    foreach (string q in new[] { "viento", "v", "viento de abril", "grupo 7", "otra cosa", "el viento", "lluvia 3", "zzz" })
                    {
                        B2Consulta c = RocolaOsBuscador2.Prepara(q);
                        B2Analisis una = ix.Busca(c, RocolaOsB2Pide, true, -1, 2, RocolaOsO65PorFiltro), a = ix.Busca(c, RocolaOsO65PorFiltro, false, 2), b = ix.Busca(c, RocolaOsB2Pide, false);
                        B2Hit[] ap = una.Aparte ?? new B2Hit[0]; cuantas += ap.Length;
                        igual &= P65Mismas(ap, a.Top) && P65Mismas(una.Top, b.Top) && una.Total == b.Total && a.HayArtistaCerca == una.HayArtistaCerca && a.ArtistaCerca.It == una.ArtistaCerca.It && P65Mismas(una.Artistas, b.Artistas) && P65Mismas(una.Otros, b.Otros);
                    }
                    si("celular: las canciones sacadas en la misma vuelta son las mismas que buscandolas aparte (" + cuantas + ")", igual && cuantas > 900);
                }
                // la falla vieja: las 40 mejores son todas discos y la pestana salia vacia
                P65 h = P65Arma();
                for (int i = 0; i < 60; i++) h.Disco("Trio " + i, "Cielo", "Bajo El Cielo Gris", "Lluvia");
                P65Cierra(h);
                List<SearchItem> h0 = h.F.TfBuscaLocal("cielo", "cielo"), h1 = h.F.TfBuscaLocal("cielo", "cielo", true);
                int c0 = h0.FindAll(x => x.Kind == 2).Count, c1 = h1.FindAll(x => x.Kind == 2).Count;
                si("celular con 60 discos que se llaman justo asi: las 40 mejores cosas son discos, y detras salen sus canciones, en «Todo» (" + c0 + ") y en su pestana (" + c1 + ")",
                    h0.FindIndex(x => x.Kind == 2) == RocolaOsB2Mostrar && c0 == 120 && c1 == 120);   // (duo: en «Todo» salian 0)   // (120: tambien las que casan solo por su disco)
                // esconder y devolver un disco entre dos preguntas iguales
                List<Album> l0 = new List<Album>(f.C59Albumes()), l1 = new List<Album>(f.C59Albumes()); Album uno = f.albums[7];
                bool puede = RocolaOsDueno.Esconder && RocolaOsAliasEsconder.Esconde('d', uno.Folder, uno.Name, uno.Artist, DateTime.Now);
                List<Album> l2 = new List<Album>(f.C59Albumes()); if (puede) RocolaOsAliasEsconder.Devuelve('d', uno.Folder);
                List<Album> l3 = new List<Album>(f.C59Albumes());
                si("celular: un disco escondido entre dos preguntas iguales ya no sale, y devuelto vuelve a salir", puede && l0.Count == 60 && l1.Count == 60 && l2.Count == 59 && !l2.Contains(uno) && l3.Count == 60 && l3[7] == uno);
                // se vuelve a leer la musica entre dos preguntas iguales: nada de la biblioteca de antes
                HashSet<SearchItem> viejas = new HashSet<SearchItem>(g.Items); HashSet<Album> viejos = new HashSet<Album>(f.albums);
                g.Items = new List<SearchItem>(); P65Pon(f, "albums", new List<Album>());
                for (int i = 0; i < 60; i++) g.Disco("Grupo " + i, "Viento " + i, "Viento De Abril", "Viento", "Otra Cosa", "Viento " + i, "El Viento Aquel", "Viento Y Mar", "Lluvia");
                P65Cierra(g);
                List<SearchItem> n1 = tel(true), n2 = tel(false); List<Album> n3 = new List<Album>(f.C59Albumes());
                si("celular: con la musica leida otra vez, todo es de la biblioteca nueva", n1.Count >= RocolaOsO65PorFiltro && n2.Count > 0 && n3.Count == 60 && !n1.Exists(viejas.Contains) && !n2.Exists(viejas.Contains) && !n3.Exists(viejos.Contains));
            }
            RocolaOsBusca65.PruebaMejor = null; RocolaOsBusca65.PruebaFiltros = null;
            if (args.Length > 0) File.WriteAllText(args[0], doc.ToString());
            Console.WriteLine("\n" + casos.Count + " busquedas\nRESULTADO: " + bien + " BIEN, " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
