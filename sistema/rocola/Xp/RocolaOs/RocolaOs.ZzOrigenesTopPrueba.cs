// `rocola-xp --prueba-origenes-top` (la 60): el indice compacto de «Lo mas sonado» (RocolaOs.OrigenesTop.cs) contra el de XP (IndiceTop): para cada ruta, las
// mismas pistas, del mismo disco y con el mismo orden. 400 bibliotecas al azar (rutas repetidas, con otras mayusculas, pistas nulas, discos vacios) y una
// de 118 000 canciones, con lo que pide, lo que deja vivo y lo que tarda cada uno.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        private static bool MismosOrigenes(List<Album> lista, IEnumerable<string> rutas, ref int hallados)
        {
            Dictionary<string, List<OrigenTop>> xp = IndiceTop(lista); RocolaOsOrigenes os = new RocolaOsOrigenes(lista);
            List<OrigenTop> a = new List<OrigenTop>(), b = new List<OrigenTop>();
            foreach (string r in rutas)
            {
                a.Clear(); b.Clear(); List<OrigenTop> l;
                if (xp.TryGetValue(r, out l)) a.AddRange(l);
                os.Agrega(r, b); b.Sort(delegate (OrigenTop x, OrigenTop y) { return x.Orden.CompareTo(y.Orden); });
                if (a.Count != b.Count) return false;
                for (int i = 0; i < a.Count; i++) if (!ReferenceEquals(a[i].Pista, b[i].Pista) || !ReferenceEquals(a[i].Disco, b[i].Disco) || a[i].Orden != b[i].Orden) return false;
                hallados += a.Count;
            }
            return true;
        }
        internal static int RocolaOsPruebaOrigenesTop(string[] args)
        {
            Random r = new Random(60); int mal = 0, hallados = 0;
            for (int v = 0; v < 400; v++)
            {
                List<Album> l = new List<Album>(); HashSet<string> rutas = new HashSet<string>(StringComparer.Ordinal) { "/no/esta.mp3", "" };
                for (int d = r.Next(0, 30); d > 0; d--)
                {
                    Album al = new Album { Name = "D" + d, Artist = "A" };
                    for (int c = r.Next(4) == 0 ? 0 : r.Next(1, 12); c > 0; c--)
                    {
                        if (r.Next(25) == 0) { al.Tracks.Add(null); continue; }
                        string p = r.Next(30) == 0 ? null : (r.Next(2) == 0 ? "/m/Ñandú " : "/M/ñANDÚ ") + r.Next(80) + ".mp3";
                        if (p != null) { rutas.Add(p); rutas.Add(p.ToUpperInvariant()); }
                        al.Tracks.Add(new Track { Path = p });
                    }
                    l.Add(al);
                }
                if (!MismosOrigenes(l, rutas, ref hallados)) mal++;
            }
            Console.WriteLine((mal == 0 ? "  bien  " : "  MAL   ") + "400 bibliotecas al azar, " + hallados + " canciones halladas: " + (400 - mal) + " iguales");
            List<Album> g = new List<Album>(); List<string> todas = new List<string>();
            for (int d = 0; d < 8430; d++) { Album al = new Album { Name = "Disco " + d }; for (int c = 0; c < 14; c++) { string p = "/rocola/musica/Artista " + d / 3 + " - Disco numero " + d + "/" + c.ToString("00") + " Cancion.mp3"; al.Tracks.Add(new Track { Path = p }); todas.Add(p); } g.Add(al); }
            bool grande = MismosOrigenes(g, todas, ref hallados); if (!grande) mal++;
            Console.WriteLine((grande ? "  bien  " : "  MAL   ") + "una biblioteca de " + todas.Count + " canciones: igual");
            for (int v = 0; v < 3; v++)
            {
                long vivo = GC.GetTotalMemory(true), pide = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
                object xp = IndiceTop(g); double ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; pide = GC.GetAllocatedBytesForCurrentThread() - pide;
                double mb = (GC.GetTotalMemory(true) - vivo) / 1048576.0; GC.KeepAlive(xp); xp = null;
                Console.WriteLine("  el de XP     " + ms.ToString("0.0") + " ms, " + (pide / 1048576.0).ToString("0.0") + " MB pedidos, " + mb.ToString("0.0") + " MB vivos");
                vivo = GC.GetTotalMemory(true); pide = GC.GetAllocatedBytesForCurrentThread(); t = Stopwatch.GetTimestamp();
                object os = new RocolaOsOrigenes(g); ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; pide = GC.GetAllocatedBytesForCurrentThread() - pide;
                mb = (GC.GetTotalMemory(true) - vivo) / 1048576.0; GC.KeepAlive(os); os = null;
                Console.WriteLine("  el compacto  " + ms.ToString("0.0") + " ms, " + (pide / 1048576.0).ToString("0.0") + " MB pedidos, " + mb.ToString("0.0") + " MB vivos");
            }
            Console.WriteLine("origenes-top: " + (mal == 0 ? "todo bien" : mal + " mal"));
            return mal == 0 ? 0 : 1;
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaOrigenesTop() { RocolaOsOrdenes.Si("--prueba-origenes-top", RocolaOsPruebaOrigenesTop); }
    }
}
