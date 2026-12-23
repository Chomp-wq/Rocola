// LA PARTE «indice» DE --prueba-d60-let (RocolaOs.Detalles60LetPrueba.cs): el indice de tu musica, armado, guardado y leido.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly string[] RocolaOsD60Pal = { "Corazón", "Amor", "Noche", "queen", "THE", "Ángel", "sueño", "Niña", "Beyoncé", "phone", "Xilófono", "ñandú", "Guns N'", "vs.", "love", "río", "Mägo", "Привет", "日本", "feat.", "(En Vivo)", "1987", "ciudad", "gente", "llorona", "chavela", "knight", "Whisky", "zapato", "quererte" };
        private static string RocolaOsD60Nombre(Random r, int palabras)
        {
            StringBuilder s = new StringBuilder();
            for (int i = 0; i < palabras; i++)
            {
                if (i > 0) s.Append(' ');
                if (r.Next(3) == 0) s.Append(RocolaOsD60Pal[r.Next(RocolaOsD60Pal.Length)]);
                else { int n = 2 + r.Next(3); for (int k = 0; k < n; k++) s.Append("bcdfgjlmnprstv"[r.Next(14)]).Append("aeiouáé"[r.Next(7)]); }
            }
            return s.ToString();
        }
        // una biblioteca inventada con lo que da problemas: acentos, ñ, cirilico, japones, vacios, nulos, sin genero, numeros de pista, discos de varios y artistas con otras mayusculas
        private static List<SearchItem> RocolaOsD60Biblioteca(int cosas)
        {
            Random r = new Random(60); List<SearchItem> art = new List<SearchItem>(), dis = new List<SearchItem>(), can = new List<SearchItem>();
            string[] gen = { "Rock", "Balada", "Regional Mexicano", "Pop en Español", "", null, "Synth-Pop" };
            while (art.Count + dis.Count + can.Count < cosas)
            {
                string a = RocolaOsD60Nombre(r, 1 + r.Next(3)); SearchItem sa = new SearchItem { Kind = 0, Display = a, Albums = new List<Album>() };
                int nd = 1 + r.Next(4);
                for (int d = 0; d < nd; d++)
                {
                    Album al = new Album { Name = r.Next(200) == 0 ? null : RocolaOsD60Nombre(r, 1 + r.Next(4)), Artist = r.Next(50) == 0 ? "Varios" : r.Next(40) == 0 ? a.ToUpperInvariant() : a };
                    int nc = 1 + r.Next(14);
                    for (int c = 0; c < nc; c++)
                    {
                        string t = RocolaOsD60Nombre(r, 1 + r.Next(5)); int q = r.Next(6);
                        Track x = new Track { Path = "/musica/" + can.Count + ".mp3", Title = q == 0 ? (c + 1).ToString("00") + " - " + t : q == 1 ? (c + 1).ToString("00") + " " + t : r.Next(500) == 0 ? null : t, Artist = r.Next(300) == 0 ? "" : al.Artist, Album = al.Name, Genre = gen[r.Next(gen.Length)] };
                        al.Tracks.Add(x); can.Add(new SearchItem { Kind = 2, Display = x.Title, AlbumRef = r.Next(400) == 0 ? null : al, TrackRef = x });
                    }
                    sa.Albums.Add(al); dis.Add(new SearchItem { Kind = 1, Display = al.Name, AlbumRef = al });
                }
                art.Add(sa);
            }
            can.Add(new SearchItem { Kind = 2, Display = "sin cancion" }); dis.Add(new SearchItem { Kind = 1, Display = "sin disco" });
            art.AddRange(dis); art.AddRange(can); return art;
        }
        // el SHA-256 del indice entero, arreglo por arreglo (Escribe es el del diccionario del catalogo: igual en el programa de antes)
        private static string RocolaOsD60Suma(B2Indice ix)
        {
            int[] oi = ix.OrigIni, ol = ix.OrigLargo; ix.OrigIni = new int[ix.N]; ix.OrigLargo = new int[ix.N];
            using (MemoryStream m = new MemoryStream())
            {
                BinaryWriter w = new BinaryWriter(m, Encoding.UTF8, true); ix.Escribe(w, m); w.Flush(); ix.OrigIni = oi; ix.OrigLargo = ol;
                return Convert.ToHexString(SHA256.HashData(m.GetBuffer().AsSpan(0, (int)m.Length))).Substring(0, 24) + " (" + (m.Length / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB)";
            }
        }
        private static double RocolaOsD60Cpu() { return Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds; }
        static partial void RocolaOsD60IndiceNuevo(SearchItem[] foto, B2Indice armado, double armarMs, string suma);
        private static void RocolaOsD60Indice(int cosas)
        {
            SearchItem[] foto = RocolaOsD60Biblioteca(cosas).ToArray();
            B2Indice ix = null; double ms = double.MaxValue; Dictionary<string, int> pr = null, pa = null;
            for (int i = 0; i < 3; i++) { double c0 = RocolaOsD60Cpu(); ix = RocolaOsB2Construye(foto, out pr, out pa); ix.ArmaSuyas(); ms = Math.Min(ms, RocolaOsD60Cpu() - c0); }
            string suma = RocolaOsD60Suma(ix);
            Console.WriteLine("      indice: " + ix.N + " cosas, " + ix.NPal + " palabras, " + pr.Count + " canciones y " + pa.Count + " artistas; armarlo " + ms.ToString("0") + " ms de procesador; suma " + suma);
            RocolaOsD60IndiceNuevo(foto, ix, ms, suma);
        }
    }
}
#endif
