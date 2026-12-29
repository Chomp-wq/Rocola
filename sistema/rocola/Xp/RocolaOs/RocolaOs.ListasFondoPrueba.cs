// LA PRUEBA DE LAS LISTAS DE LA BIBLIOTECA ARMADAS DE FONDO (la 53, Q2): `ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-listas-q2 [canciones]`.
// Arma un indice inventado de 118 000 canciones (con rutas repetidas, con otras mayusculas, de Spotify, que no son MP3, y discos y artistas en medio) y compara,
// lista por lista y en el mismo orden, lo que armaba el hilo de la pantalla ANTES (el codigo de antes, copiado aqui) con lo que arma ahora el hilo de fondo; y mide
// cuanto le quita al hilo de la pantalla (tiempo y memoria) antes y despues, (el hilo de fondo mismo lo cubre la prueba de la rocola entera).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void RocolaOsRegistraPruebaListas() { RocolaOsOrdenes.Si("--prueba-listas-q2", RocolaOsPruebaListas); }

        private static int lBien, lMal;
        private static void LEs(bool ok, string que, string dato = "") { if (ok) lBien++; else lMal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }

        private static int RocolaOsPruebaListas(string[] a)
        {
            lBien = lMal = 0;
            try { RocolaOsListasQ2(a.Length > 0 ? int.Parse(a[0], CultureInfo.InvariantCulture) : 118000); }
            catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
            Console.WriteLine((lMal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + lBien + " bien, " + lMal + " mal");
            return lMal == 0 ? 0 : 1;
        }

        // ---- lo que armaba el hilo de la pantalla ANTES de la 53 (copiado tal cual, sobre una lista)
        private static List<RocolaOsMedidaTrabajo.Pedido> MedidaAntes(List<SearchItem> searchIndex, Dictionary<string, int> songCounts, Dictionary<string, long> songSeq, char cadena, Func<string, int> zumbidoDe)
        {
            List<KeyValuePair<string, long>> rutas = new List<KeyValuePair<string, long>>();
            HashSet<string> vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < searchIndex.Count; i++)
            {
                SearchItem si = searchIndex[i];
                if (si == null || si.Kind != 2 || si.TrackRef == null || si.TrackRef.Path == null) continue;
                string p = si.TrackRef.Path;
                if (!vistas.Add(p)) continue;
                int veces; songCounts.TryGetValue(p, out veces);
                long seq; songSeq.TryGetValue(p, out seq);
                rutas.Add(new KeyValuePair<string, long>(p, (long)veces * 1000000000000L + seq));
            }
            rutas.Sort((x, y) => y.Value.CompareTo(x.Value));
            List<RocolaOsMedidaTrabajo.Pedido> l = new List<RocolaOsMedidaTrabajo.Pedido>(rutas.Count);
            foreach (KeyValuePair<string, long> kv in rutas)
                l.Add(new RocolaOsMedidaTrabajo.Pedido { Ruta = kv.Key, Cadena = cadena, ZumbidoHz = zumbidoDe(kv.Key), Arreglos = cadena == 'B' ? RocolaOsMedidaTabla.Busca(kv.Key, 'A') : null });
            return l;
        }
        private static List<RocolaOsCopias.Pista> CopiasAntes(List<SearchItem> searchIndex)
        {
            List<RocolaOsCopias.Pista> l = new List<RocolaOsCopias.Pista>();
            HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < searchIndex.Count; i++)
            {
                SearchItem si = searchIndex[i];
                if (si == null || si.Kind != 2 || si.TrackRef == null || si.TrackRef.Path == null) continue;
                string p = si.TrackRef.Path;
                if (p.StartsWith("spotify:", StringComparison.Ordinal) || !vistas.Add(p)) continue;
                l.Add(new RocolaOsCopias.Pista { Ruta = p, Titulo = si.TrackRef.Title, Artista = si.TrackRef.Artist });
            }
            return l;
        }
        private static List<string> Mp3Antes(List<SearchItem> searchIndex)
        {
            List<string> rutas = new List<string>();
            HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < searchIndex.Count; i++)
            {
                SearchItem si = searchIndex[i];
                if (si == null || si.Kind != 2 || si.TrackRef == null || si.TrackRef.Path == null) continue;
                string p = si.TrackRef.Path;
                if (p.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && vistas.Add(p)) rutas.Add(p);
            }
            return rutas;
        }

        private static void RocolaOsListasQ2(int n)
        {
            Random rnd = new Random(53);
            List<SearchItem> indice = new List<SearchItem>(n + n / 10);
            Dictionary<string, int> cuentas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, long> secs = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            string[] ext = { ".mp3", ".mp3", ".mp3", ".mp3", ".wav", ".MP3" };
            List<string> rutas = new List<string>();
            for (int i = 0; i < n; i++)
            {
                if (i % 14 == 0) indice.Add(new SearchItem { Kind = i % 28 == 0 ? 0 : 1, Display = "disco " + i });
                string p;
                int r = rnd.Next(100);
                if (r < 2) p = "spotify:track:" + i;
                else if (r < 6 && rutas.Count > 10) { p = rutas[rnd.Next(rutas.Count)]; if (r % 2 == 0) p = p.ToUpperInvariant(); }   // (repetida, o con otras mayusculas)
                else p = "/rocola/disco/musica/Artista " + (i % 3000) + "/Disco " + (i % 9000) + "/" + (i % 17 + 1).ToString("00") + " Cancion " + i + ext[rnd.Next(ext.Length)];
                rutas.Add(p);
                indice.Add(new SearchItem { Kind = 2, Display = p, TrackRef = new Track { Path = p, Title = "Cancion " + i, Artist = "Artista " + (i % 3000) } });
                if (i % 77 == 0) indice.Add(null);
            }
            for (int i = 0; i < 1800; i++) { string p = rutas[rnd.Next(rutas.Count)]; cuentas[p] = 1 + rnd.Next(30); secs[p] = rnd.Next(1000, 99999); }
            Func<string, int> zumbido = ruta => ruta == null ? 0 : (ruta.Length % 5 == 0 ? 50 : 0);
            Console.WriteLine("== " + indice.Count + " entradas del indice (" + n + " canciones), " + cuentas.Count + " ya pedidas");

            foreach (char cadena in new[] { 'A', 'B' })
            {
                List<RocolaOsMedidaTrabajo.Pedido> x = MedidaAntes(indice, cuentas, secs, cadena, zumbido);
                SearchItem[] foto = indice.ToArray();
                List<RocolaOsMedidaTrabajo.Pedido> y = RocolaOsMedidaArma(foto, cuentas, secs, cadena, zumbido);
                bool igual = x.Count == y.Count; int mal = -1;
                for (int i = 0; igual && i < x.Count; i++)
                    if (x[i].Ruta != y[i].Ruta || x[i].Cadena != y[i].Cadena || x[i].ZumbidoHz != y[i].ZumbidoHz || !ReferenceEquals(x[i].Arreglos, y[i].Arreglos)) { igual = false; mal = i; }
                if (cadena == 'A') LEs(!igual, "(la 67) la lista del repaso ya no es la de antes: los artistas pedidos van delante", "");
                // (la 67) las mismas canciones; las pedidas y recientes, primero y en el mismo orden; despues las de sus artistas y al final el resto
                Dictionary<string, Track> porRuta = new Dictionary<string, Track>(StringComparer.Ordinal);
                foreach (SearchItem si in indice) if (si != null && si.TrackRef != null && !porRuta.ContainsKey(si.TrackRef.Path)) porRuta[si.TrackRef.Path] = si.TrackRef;
                Func<string, bool> pedida = r => (cuentas.TryGetValue(r, out int v) && v > 0) || (secs.TryGetValue(r, out long s) && s > 0);
                HashSet<string> artistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (RocolaOsMedidaTrabajo.Pedido q in y) if (pedida(q.Ruta) && RocolaOsArtistaDelRepaso(porRuta[q.Ruta].Artist) is string ar) artistas.Add(ar);
                List<string> ox = x.ConvertAll(q => q.Ruta), oy = y.ConvertAll(q => q.Ruta);
                ox.Sort(StringComparer.Ordinal); oy.Sort(StringComparer.Ordinal);
                bool mismas = ox.Count == oy.Count; for (int i = 0; mismas && i < ox.Count; i++) mismas = ox[i] == oy[i];
                LEs(mismas, "la lista del repaso (cadena " + cadena + "): las mismas canciones, ninguna perdida ni repetida (" + y.Count + ")", "");
                int tramo = 0, fuera = 0, delArtista = 0, pedidas = 0;
                for (int i = 0; i < y.Count; i++)
                {
                    int t = pedida(y[i].Ruta) ? 0 : RocolaOsArtistaDelRepaso(porRuta[y[i].Ruta].Artist) is string ar && artistas.Contains(ar) ? 1 : 2;
                    if (t < tramo) fuera++; else tramo = t;
                    if (t == 0) { pedidas++; if (x[i].Ruta != y[i].Ruta) fuera++; } else if (t == 1) delArtista++;
                    if (y[i].Cadena != cadena || y[i].ZumbidoHz != zumbido(y[i].Ruta) || !ReferenceEquals(y[i].Arreglos, cadena == 'B' ? RocolaOsMedidaTabla.Busca(y[i].Ruta, 'A') : null)) fuera++;
                }
                LEs(fuera == 0, "  y en orden: " + pedidas + " pedidas (como antes), " + delArtista + " mas de sus artistas y el resto", fuera + " fuera de sitio");
            }
            {
                List<RocolaOsCopias.Pista> x = CopiasAntes(indice), y = RocolaOsCopiasArma(indice.ToArray());
                bool igual = x.Count == y.Count; int mal = -1;
                for (int i = 0; igual && i < x.Count; i++)
                    if (x[i].Ruta != y[i].Ruta || x[i].Titulo != y[i].Titulo || x[i].Artista != y[i].Artista) { igual = false; mal = i; }
                LEs(igual, "la lista de las copias repetidas: la misma, en el mismo orden (" + x.Count + ")", mal >= 0 ? "distinta en " + mal : "");
            }
            {
                List<string> x = Mp3Antes(indice), y = RocolaOsRutasMp3De(indice.ToArray());
                bool igual = x.Count == y.Count; int mal = -1;
                for (int i = 0; igual && i < x.Count; i++) if (x[i] != y[i]) { igual = false; mal = i; }
                LEs(igual, "la lista de los MP3 (letras y huecos): la misma, en el mismo orden (" + x.Count + ")", mal >= 0 ? "distinta en " + mal : "");
            }

            // lo que le quita al hilo de la pantalla: tres listas antes, tres fotos despues (mediana de 7 vueltas, ya calentado)
            long[] mA = new long[7], mD = new long[7]; double[] tA = new double[7], tD = new double[7];
            for (int v = 0; v < 8; v++)
            {
                GC.Collect(); GC.WaitForPendingFinalizers();
                long m0 = GC.GetAllocatedBytesForCurrentThread(); long t0 = Stopwatch.GetTimestamp();
                MedidaAntes(indice, cuentas, secs, 'A', zumbido); CopiasAntes(indice); Mp3Antes(indice);
                long m1 = GC.GetAllocatedBytesForCurrentThread(); long t1 = Stopwatch.GetTimestamp();
                SearchItem[] f1 = indice.ToArray(); Dictionary<string, int> c1 = new Dictionary<string, int>(cuentas, cuentas.Comparer); Dictionary<string, long> s1 = new Dictionary<string, long>(secs, secs.Comparer);
                SearchItem[] f2 = indice.ToArray(); SearchItem[] f3 = indice.ToArray();
                long m2 = GC.GetAllocatedBytesForCurrentThread(); long t2 = Stopwatch.GetTimestamp();
                GC.KeepAlive(f1); GC.KeepAlive(f2); GC.KeepAlive(f3); GC.KeepAlive(c1); GC.KeepAlive(s1);
                if (v == 0) continue;
                mA[v - 1] = m1 - m0; mD[v - 1] = m2 - m1; tA[v - 1] = (t1 - t0) * 1000.0 / Stopwatch.Frequency; tD[v - 1] = (t2 - t1) * 1000.0 / Stopwatch.Frequency;
            }
            Array.Sort(mA); Array.Sort(mD); Array.Sort(tA); Array.Sort(tD);
            Console.WriteLine("     PANTALLA, las tres listas: antes " + tA[3].ToString("0.0", CultureInfo.InvariantCulture) + " ms y " + (mA[3] / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB; ahora "
                + tD[3].ToString("0.00", CultureInfo.InvariantCulture) + " ms y " + (mD[3] / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB");
            LEs(tD[3] * 20 < tA[3], "el hilo de la pantalla gasta menos de la vigesima parte del tiempo");
            LEs(mD[3] * 6 < mA[3], "el hilo de la pantalla pide menos de la sexta parte de memoria");

            // (el hilo «listas-fondo» no se prueba aqui: dentro de un inicializador de modulo ningun otro hilo puede entrar al programa; lo cubre la prueba de la rocola entera)
        }
    }
}
