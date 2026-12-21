// LA SIMULACION DE NOCHES LARGAS DEL INFINITO: rocola-xp --prueba-infinito-noche (con ROCOLA_INF_CATALOGO=el rocola_catalogo.tsv.gz de verdad).
// Noches de 11 horas con el catalogo y la tabla de verdad y una biblioteca inventada SIN generos (como la del bar): cada estilo, la gente pone 3 canciones
// al principio y el infinito sigue solo. Por hora dice que tanto se parece a lo que puso la gente, cuantas repite y cuantas veces sale el artista mas
// repetido. No mide tiempos ni es el A4. La medida de «parecida» es de la prueba (no es la del cerebro): el mismo artista, uno que escucha la misma gente,
// o el mismo genero, idioma y epoca (10 anos).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsZzInfinitoNoche
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-infinito-noche", Form1.RocolaOsInfNoche); }
    }

    public partial class Form1
    {
        private static readonly string[][] InfNocheEstilos = {
            new[] { "synth de los 80", "Enjoy the Silence|Depeche Mode", "West End Girls|Pet Shop Boys", "Forever Young|Alphaville" },
            new[] { "rock en espanol", "Entre dos tierras|Héroes del Silencio", "La negra Tomasa|Caifanes", "De música ligera|Soda Stereo" },
            new[] { "cumbia", "Cómo te voy a olvidar|Los Ángeles Azules", "Que nadie sepa mi sufrir|La Sonora Dinamita", "Cumbia sobre el río|Celso Piña" },
            new[] { "baladas", "La incondicional|Luis Miguel", "Querida|Juan Gabriel", "El triste|José José" },
            new[] { "metal", "Du hast|Rammstein", "Crazy Train|Ozzy Osbourne", "Enter Sandman|Metallica" },
            new[] { "ingles y espanol", "Billie Jean|Michael Jackson", "De música ligera|Soda Stereo", "Uptown Funk|Bruno Mars", "La incondicional|Luis Miguel" },
            new[] { "regional de antes", "Por tu maldito amor|Vicente Fernández", "La puerta negra|Los Tigres del Norte", "Triste recuerdo|Antonio Aguilar" },
        };
        // banda y corridos que no tienen que salir (en la biblioteca, sin genero, y de los mas pedidos, como en un bar)
        private static readonly string[] InfNocheTrampas = { "La Original Banda El Limón", "Banda Cuisillos", "Banda Los Sebastianes", "Grupo Codiciado", "Clave Especial", "Edwin Luna y La Trakalosa de Monterrey" };

        internal static int RocolaOsInfNoche(string[] args)
        {
            string cat = Environment.GetEnvironmentVariable("ROCOLA_INF_CATALOGO");
            if (string.IsNullOrEmpty(cat) || !File.Exists(cat)) { Console.WriteLine("MAL falta ROCOLA_INF_CATALOGO"); return 1; }
            int semillas = 3; if (args.Length > 0) int.TryParse(args[0], out semillas);
            byte[] datos;
            using (FileStream f = File.OpenRead(cat)) using (GZipStream z = new GZipStream(f, CompressionMode.Decompress)) using (MemoryStream m = new MemoryStream()) { z.CopyTo(m); datos = m.ToArray(); }
            string de;
            List<InfGusto> gustos = RocolaOsInfLeeGustos(null, out de);
            double[] sumaPar = new double[11]; int[] nPar = new int[11]; int repetidas = 0, puestas = 0, trampas = 0, sinNada = 0, peorArtista = 0;
            foreach (string[] est in InfNocheEstilos)
            {
                double[] par = new double[11]; int[] tot = new int[11], rep = new int[11]; int[] maxArt = new int[semillas]; int tr = 0, nada = 0;
                Dictionary<string, int> salen = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int s = 0; s < semillas; s++)
                {
                    InfIndice ix = InfNocheIndice(datos, gustos, 100 + s);
                    InfNocheCorre(ix, est, 1000 + s, par, tot, rep, out maxArt[s], ref tr, ref nada, salen);
                }
                StringBuilder sb = new StringBuilder("== " + est[0] + " ==\n  hora        ");
                for (int h = 0; h < 11; h++) sb.Append((h + 1).ToString().PadLeft(4));
                sb.Append("\n  parecidas % ");
                for (int h = 0; h < 11; h++) { sb.Append((tot[h] > 0 ? (int)Math.Round(100 * par[h] / tot[h]) : 0).ToString().PadLeft(4)); sumaPar[h] += par[h]; nPar[h] += tot[h]; }
                sb.Append("\n  repetidas   ");
                int r0 = 0, n0 = 0; for (int h = 0; h < 11; h++) { sb.Append(rep[h].ToString().PadLeft(4)); r0 += rep[h]; n0 += tot[h]; }
                int mx = 0; foreach (int v in maxArt) mx = Math.Max(mx, v);
                sb.Append("\n  total " + n0 + " puestas, " + r0 + " repetidas, artista mas repetido en una noche " + mx + ", banda/corridos trampa " + tr + ", sin nada " + nada);
                List<KeyValuePair<string, int>> l = new List<KeyValuePair<string, int>>(salen); l.Sort((a, b) => b.Value.CompareTo(a.Value));
                sb.Append("\n  lo que mas sale: "); for (int i = 0; i < l.Count && i < 8; i++) sb.Append(l[i].Key + " " + l[i].Value + "; ");
                Console.WriteLine(sb.ToString());
                repetidas += r0; puestas += n0; trampas += tr; sinNada += nada; peorArtista = Math.Max(peorArtista, mx);
            }
            StringBuilder t = new StringBuilder("== TODAS ==\n  parecidas % por hora");
            for (int h = 0; h < 11; h++) t.Append((nPar[h] > 0 ? (int)Math.Round(100 * sumaPar[h] / nPar[h]) : 0).ToString().PadLeft(4));
            t.Append("\n  " + puestas + " puestas, " + repetidas + " repetidas, artista mas repetido " + peorArtista + ", trampas " + trampas + ", sin nada " + sinNada);
            Console.WriteLine(t.ToString());
            return 0;
        }

        // la biblioteca inventada: unos 200 artistas de la tabla (los de las noches, sus parecidos y otros al azar) con algunas de sus conocidas, sin genero;
        // mas las trampas y unos recopilatorios «Varios»
        private static InfIndice InfNocheIndice(byte[] datos, List<InfGusto> gustos, int semilla)
        {
            InfIndice ix = new InfIndice();
            HashSet<string> deGustos = new HashSet<string>(StringComparer.Ordinal); foreach (InfGusto g in gustos) deGustos.Add(g.ArtKey);
            RocolaOsInfLeeParecidos(ix);
            RocolaOsInfLeeCatalogo(datos, ix, deGustos);
            Random rnd = new Random(semilla);
            List<string> claves = new List<string>();
            HashSet<string> ya = new HashSet<string>(StringComparer.Ordinal);
            foreach (string[] est in InfNocheEstilos)
                for (int i = 1; i < est.Length; i++)
                {
                    string k = RocolaOsInfArtKey(est[i].Split('|')[1]);
                    if (ya.Add(k)) claves.Add(k);
                    InfArtista a; if (ix.Artistas.TryGetValue(k, out a) && a.Parecidos != null) for (int j = 0; j < a.Parecidos.Count && j < 8; j += 2) if (ya.Add(a.Parecidos[j].Key)) claves.Add(a.Parecidos[j].Key);
                }
            List<InfArtista> tabla = new List<InfArtista>(); foreach (InfArtista a in ix.Artistas.Values) if (a.Conocidas != null && a.Conocidas.Count > 3) tabla.Add(a);
            tabla.Sort((x, y) => string.CompareOrdinal(x.Key, y.Key));
            while (claves.Count < 220 && tabla.Count > 0) { InfArtista a = tabla[rnd.Next(tabla.Count)]; if (ya.Add(a.Key)) claves.Add(a.Key); }
            List<SearchItem> items = new List<SearchItem>();
            Dictionary<string, int> veces = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), vecesArt = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string k in claves)
            {
                InfArtista a; if (!ix.Artistas.TryGetValue(k, out a) || a.Conocidas == null || a.Conocidas.Count == 0) continue;
                List<string> tit = new List<string>(); for (int i = 0; i < a.Conocidas.Count && i < 8; i++) if (i % 3 != 2) tit.Add(a.Conocidas[i].Titulo);
                for (int i = 0; i < 4; i++) tit.Add("Otra del disco " + i);
                items.Add(InfNocheArtista(a.Nombre, "/m/" + a.Nombre, a.Nombre, tit));
                if (rnd.Next(4) == 0) vecesArt[a.Nombre] = 1 + rnd.Next(30);
            }
            foreach (string n in InfNocheTrampas)
            {
                List<string> tit = new List<string>(); for (int i = 0; i < 8; i++) tit.Add("Exito " + i + " de " + n);
                items.Add(InfNocheArtista(n, "/m/" + n, n, tit));
                vecesArt[n] = 40; foreach (Album al in items[items.Count - 1].Albums) foreach (Track t in al.Tracks) veces[t.Path] = 20;
            }
            // recopilatorios sin genero: canciones de artistas de la tabla, bajo «Varios»
            List<Album> varios = new List<Album>();
            for (int d = 0; d < 12; d++)
            {
                Album al = new Album { Name = "Exitos " + (1980 + d), Artist = "Varios", Folder = "/m/Varios - Exitos " + d };
                for (int i = 0; i < 16; i++)
                {
                    InfArtista a = tabla[rnd.Next(tabla.Count)];
                    InfPieza c = a.Conocidas[rnd.Next(a.Conocidas.Count)];
                    al.Tracks.Add(new Track { Path = al.Folder + "/" + (i + 1).ToString("00") + " - " + a.Nombre + " - " + c.Titulo + ".mp3", Artist = a.Nombre, Title = c.Titulo, Album = al.Name, Genre = "" });
                }
                varios.Add(al);
            }
            items.Add(new SearchItem { Kind = 0, Display = "Varios", Albums = varios });
            InfNocheDiscos(ix, items, veces, vecesArt);
            // como si Spotify contestara «lo mejor de ARTISTA»
            int u = 0;
            foreach (InfArtista a in ix.Artistas.Values)
            {
                List<RocolaOsSpotifyCatalogoCancion> top = new List<RocolaOsSpotifyCatalogoCancion>();
                for (int i = 1; i <= 3; i++) top.Add(new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:noche" + (u++).ToString(CultureInfo.InvariantCulture), Titulo = "Exito " + i + " de " + a.Nombre, Artista = a.Nombre, DuracionMs = 230000 });
                a.DeSpotify = RocolaOsInfDeSpotify(a, top, ix);
            }
            return ix;
        }
        private static SearchItem InfNocheArtista(string nombre, string carpeta, string disco, List<string> titulos)
        {
            Album d = new Album { Name = disco, Artist = nombre, Folder = carpeta };
            int i = 0;
            foreach (string t in titulos) d.Tracks.Add(new Track { Path = carpeta + "/" + (++i).ToString("00") + " - " + t + ".mp3", Artist = nombre, Title = t, Album = disco, Genre = "" });
            return new SearchItem { Kind = 0, Display = nombre, Albums = new List<Album> { d } };
        }

        // lo que hace RocolaOsInfConstruye con la biblioteca (aqui: la version de antes, a mano)
        private static void InfNocheDiscos(InfIndice ix, List<SearchItem> items, Dictionary<string, int> veces, Dictionary<string, int> vecesArt)
        {
            ix.Veces = veces;
            foreach (SearchItem si in items)
            {
                string key = RocolaOsInfArtKey(si.Display);
                InfArtista a;
                if (!ix.Artistas.TryGetValue(key, out a)) { a = new InfArtista { Nombre = si.Display, Key = key }; ix.Artistas[key] = a; }
                if (a.Discos == null) a.Discos = new List<Album>(); a.Discos.AddRange(si.Albums);
                ix.ArtistasLocales++;
                int v; if (vecesArt.TryGetValue(si.Display, out v)) a.Veces += v;
            }
            RocolaOsInfCierraIndice(ix, new List<InfGusto>());
        }

        private const int InfNocheDuraMs = 225000;
        private static void InfNocheCorre(InfIndice ix, string[] est, int semilla, double[] par, int[] tot, int[] rep, out int maxArt, ref int trampas, ref int sinNada, Dictionary<string, int> salen)
        {
            Random rnd = new Random(semilla);
            List<InfVisto> vistos = new List<InfVisto>();
            List<InfPieza> manuales = new List<InfPieza>();
            HashSet<string> sonadas = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, int> porArtista = new Dictionary<string, int>(StringComparer.Ordinal);
            long ms = 1000000000L;
            Action<InfPieza, bool> suena = delegate (InfPieza p, bool manual)
            {
                InfVisto v = RocolaOsInfVistoDe(p.Titulo, p.Artista, p.Ruta ?? p.Uri ?? "", "");
                v.Ms = ms; v.Manual = manual; v.DeInf = !manual; vistos.Add(v);
                InfNocheGuarda(vistos, ms);
                sonadas.Add(p.Clave);
                ms += InfNocheDuraMs;
            };
            for (int i = 1; i < est.Length; i++)
            {
                string[] c = est[i].Split('|');
                InfPieza p = new InfPieza { Titulo = c[0], Artista = c[1], ArtKey = RocolaOsInfArtKey(c[1]), TitKey = RocolaOsInfTitKey(c[0]) };
                RocolaOsInfCompleta(ix, p); manuales.Add(p); suena(p, true);
            }
            long ini = ms;
            HashSet<string> parecidos = new HashSet<string>(StringComparer.Ordinal);
            foreach (InfPieza m in manuales) { parecidos.Add(m.ArtKey); InfArtista a; if (ix.Artistas.TryGetValue(m.ArtKey, out a) && a.Parecidos != null) foreach (KeyValuePair<string, float> kv in a.Parecidos) parecidos.Add(kv.Key); }
            while (ms - ini < 11L * 3600000)
            {
                int h = (int)((ms - ini) / 3600000);
                InfPedido ped = InfNochePedido(vistos, ms);
                ped.SpotifyOk = true;
                InfEleccion e = RocolaOsInfElige(ix, ped, rnd, null);
                if (e.Pieza == null) { sinNada++; ms += InfNocheDuraMs; continue; }
                InfPieza x = e.Pieza;
                InfArtista xa; ix.Artistas.TryGetValue(x.ArtKey, out xa);
                bool es = parecidos.Contains(x.ArtKey);
                foreach (InfPieza m in manuales)
                {
                    if (es) break;
                    string g = xa != null && xa.Genero != null ? xa.Genero : x.Genero;
                    if (g != null && m.Genero != null && RocolaOsInfGeneroSim(g, m.Genero) >= 0.6 && RocolaOsInfIdiomaSim(x.Pais, m.Pais) >= 1 && x.Anio > 0 && m.Anio > 0 && Math.Abs(x.Anio - m.Anio) <= 10) es = true;
                }
                tot[h]++; if (es) par[h]++;
                if (sonadas.Contains(x.Clave)) rep[h]++;
                int n; porArtista.TryGetValue(x.ArtKey, out n); porArtista[x.ArtKey] = n + 1;
                salen.TryGetValue(x.Artista, out n); salen[x.Artista] = n + 1;
                foreach (string t in InfNocheTrampas) if (x.ArtKey == RocolaOsInfArtKey(t)) trampas++;
                suena(x, false);
            }
            maxArt = 0; foreach (int v in porArtista.Values) maxArt = Math.Max(maxArt, v);
        }

        // lo que hacen RocolaOsInfMiraLoQueSuena y RocolaOsInfPide (aqui: la version de antes, a mano)
        private static void InfNocheGuarda(List<InfVisto> vistos, long ahoraMs)
        {
            long corte = ahoraMs - 3 * 3600000;
            while (vistos.Count > 0 && (vistos[0].Ms < corte || vistos.Count > 120)) vistos.RemoveAt(0);
        }
        private static InfPedido InfNochePedido(List<InfVisto> vistos, long ahoraMs)
        {
            InfPedido ped = new InfPedido();
            int k = 0;
            for (int i = vistos.Count - 1; i >= 0 && ped.Semillas.Count < 15; i--, k++)
            {
                InfVisto v = vistos[i];
                InfPieza p = new InfPieza { Titulo = v.Titulo, Artista = v.Artista, ArtKey = v.ArtKey, TitKey = v.TitKey };
                if (v.Spotify) p.Uri = v.Llave; else p.Ruta = v.Llave.Length > 0 ? v.Llave : null;
                ped.Semillas.Add(new InfSemilla { P = p, Peso = (v.Manual ? 2.0 : 0.7) * Math.Pow(0.85, k), Manual = v.Manual });
            }
            foreach (InfVisto v in vistos) { ped.Recientes.Add(v.Clave); if (v.Llave.Length > 0) ped.Recientes.Add(v.Llave); }
            for (int i = vistos.Count - 1; i >= 0 && ped.UltimosArtistas.Count < 3; i--) ped.UltimosArtistas.Add(vistos[i].ArtKey);
            for (int i = vistos.Count - 1, m = 0; i >= 0 && m < 2; i--, m++) { ped.MuyRecientes.Add(vistos[i].Clave); if (vistos[i].Llave.Length > 0) ped.MuyRecientes.Add(vistos[i].Llave); }
            return ped;
        }
    }
}
