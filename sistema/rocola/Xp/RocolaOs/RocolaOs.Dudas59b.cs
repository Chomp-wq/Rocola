// (la 59) LAS DUDAS DE DISENO APROBADAS (23-12-2026), la parte de la pared, el buscador y la fila. UNA clave para las nueve, dudas_59
// (de fabrica 1; en 0 todo queda como antes; vale al reabrir la rocola):
//   3. en la pared de un artista, la pastilla dice solo «REGRESAR AL BUSCADOR» (el nombre ya esta arriba);
//   4. el letrerito «N canciones · N min» no sale encima del disco elegido mientras se ve su ficha (la ficha ya lo dice);
//   7. la tecla, la sugerencia o el atajo elegido del buscador, en blanco con letra oscura;
//   8. en el buscador, lo que sigue es la tarjeta de la pared (RocolaOs.FvCola.cs), no el cuadro viejo;
//   9. en los discos de varios artistas, el disco, la fila, los avisos y el celular dicen quien canta. El dato se lee del archivo en un
//      hilo de fondo (una vez por disco) y solo se ENSENA: no cambia Song.Artist, ni lo que se cuenta ni lo que se guarda.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsD59b
    {
        internal const string F = "dudas_59";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            // (la clave dudas_59 la declara RocolaOs.Dudas59a.cs, una vez para las nueve)
            RocolaOsOrdenes.Si("--prueba-dudas-artista", Prueba);
        }

        internal static bool Va { get { return RocolaOsDudas59.Va; } }   // (la misma para las dos mitades)

        private static int Prueba(string[] args)
        {
            int mal = 0;
            Action<string, bool> si = (que, ok) => { if (!ok) mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); };
            foreach (string g in new[] { "Varios", "VV. AA.", "Artista desconocido", "Intérprete desconocido", "Sin Artista", "www.musicagratis.com", "MusicaNorteña.net", "http://x" })
                si("relleno: " + g, Generico(g));
            foreach (string g in new[] { "50 Cent", "Los Bukis", "La Banda.Commando" }) si("quien canta: " + g, !Generico(g));
            string[] sale = Decide("Varios", new[] { "07 Santana", "03 - Los Bukis", "50 Cent", "4 - Maná", "Artista desconocido", "2 Minutos" });
            si("sin el numero de pista: " + string.Join(" | ", sale), sale[0] == "Santana" && sale[1] == "Los Bukis" && sale[2] == "50 Cent" && sale[3] == "4 - Maná" && sale[4] == null && sale[5] == "2 Minutos");
            var diez = new string[10]; for (int i = 0; i < 10; i++) diez[i] = "Grupo " + i; diez[9] = "10 - Selena";
            si("«10 - Selena» en la pista 10", Decide("Varios", diez)[9] == "Selena");
            var disco = new[] { "18 Sabor a Mí", "19 Perfidia" }; var n = new string[19];
            for (int i = 0; i < 19; i++) n[i] = (i + 1).ToString("00") + " Tema " + i;
            n[18] = disco[1];
            Limpia(new List<string[]> { n }, () => { });
            si("el titulo «19 Perfidia» en su lugar", limpios != null && limpios.ContainsKey("19 Perfidia") && limpios["19 Perfidia"] == "Perfidia");
            Limpia(new List<string[]> { new[] { "99 Problemas", "1979" } }, () => { });
            si("«99 Problemas» y «1979» se quedan", limpios.Count == 0);
            si("en el TOP: lo leido, si no el del disco, si no el suyo", EnTop("Selena", "Varios", "x") == "Selena" && EnTop(null, "Los Bukis", "BUKIS LOS") == "Los Bukis"
                && EnTop(null, "Varios", "Maná") == "Maná" && EnTop(null, "Varios", "") == null);
            Console.WriteLine(mal == 0 ? "TODO BIEN" : mal + " MAL");
            return mal == 0 ? 0 : 1;
        }

        // ---------- 7: el elegido del buscador ----------
        internal static readonly Color Oscuro = Color.FromArgb(20, 20, 54), OscuroSuave = Color.FromArgb(70, 70, 112);
        private static readonly int Blanco = Color.White.ToArgb();
        // el borde blanco es la senal de que la pieza horneada va rellena de blanco (su resplandor sigue del color de la seccion)
        internal static void Tecla(ref Color borde, ref Color tinta) { if (Va) { borde = Color.White; tinta = Oscuro; } }
        internal static Color Borde(Color antes) { return Va ? Color.White : antes; }
        internal static Color Tinta(Color antes) { return Va ? Oscuro : antes; }
        internal static Color Relleno(Color fondo, Color borde) { return borde.ToArgb() == Blanco ? borde : fondo; }

        // ---------- 9: quien canta ----------
        private static readonly string[] SinNombre = { "", "varios", "varios artistas", "artistas varios", "various", "various artists", "va", "v a", "vv aa", "desconocido", "unknown", "unknown artist", "artista desconocido", "interprete desconocido", "autor desconocido", "sin artista" };

        internal static string Llano(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var b = new System.Text.StringBuilder(s.Length);
            foreach (char c in UnicodeXp.FormaD(s))
            {
                if (char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c));
                else if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark && b.Length > 0 && b[b.Length - 1] != ' ') b.Append(' ');
            }
            return b.ToString().TrimEnd();
        }
        internal static bool Generico(string artista) { return EsDireccion(artista) || Array.IndexOf(SinNombre, Llano(artista)) >= 0; }
        // «www.musicagratis.com»: relleno de quien bajo la musica, no quien canta
        private static bool EsDireccion(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            if (s.Contains("www.", StringComparison.OrdinalIgnoreCase) || s.Contains("http", StringComparison.OrdinalIgnoreCase)) return true;
            foreach (string fin in new[] { ".com", ".net" })
            {
                int i = s.IndexOf(fin, StringComparison.OrdinalIgnoreCase);
                if (i > 0 && (i + 4 >= s.Length || !char.IsLetter(s[i + 4]))) return true;
            }
            return false;
        }
        // el numero de pista pegado al artista de la etiqueta: con cero delante, o «10 - Nombre» en la pista 10
        private static string SinNumero(string s, int lugar)
        {
            if (s == null) return "";
            int desde, cifras; bool signo;
            int n = RocolaOsD59.Pista(s, out desde, out signo, out cifras);
            return n >= 0 && cifras == 2 && (s[0] == '0' || (signo && n == lugar)) ? s.Substring(desde) : s;
        }

        // ---------- 9: los numeros de pista de los titulos (todas las pantallas pasan por TituloSinPista, g2210) ----------
        // nombre tal cual -> sin numero, de los nombres de la biblioteca que la lista del disco tambien limpia (RocolaOsD59.Limpia)
        private static volatile Dictionary<string, string> limpios;
        private static int miradoEn; private static bool mirado;

        internal static object Limpios { get { return Va ? limpios : null; } }   // (la 68) la tabla con la que se limpian ahora los titulos
        internal static bool Limpio(ref string titulo)
        {
            if (titulo.Length < 3 || !char.IsDigit(titulo[0]) || !Va) return false;
            int ahora = Environment.TickCount;
            if (!mirado || unchecked(ahora - miradoEn) > 5000)   // ha cambiado la biblioteca? se mira en el hilo de la pantalla
            {
                mirado = true; miradoEn = ahora;
                RocolaOs.Encarga("dudas59-titulos", delegate { Form1 f = RocolaOs.LaRocola; if (f != null) f.RocolaOsD59bTitulos(); });
            }
            Dictionary<string, string> m = limpios; string l;
            if (m == null || !m.TryGetValue(titulo, out l)) return false;
            titulo = l; return true;
        }
        // en un hilo de fondo
        internal static void Limpia(List<string[]> discos, Action avisa)
        {
            var m = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string[] n in discos)
            {
                string[] l = RocolaOsD59.Limpia(n);
                for (int i = 0; i < n.Length; i++) if (l[i].Length > 0 && l[i] != n[i]) m[n[i]] = l[i];
            }
            limpios = m;
            if (m.Count > 0) avisa();
        }
        // «01 Ramon Ayala»: el numero de pista que se colo (solo con cero delante: «50 Cent» y «2 Minutos» se quedan)
        internal static string SinPista(string s)
        {
            if (s == null || s.Length < 4 || s[0] != '0') return s;
            int desde, cifras; bool signo;
            return RocolaOsD59.Pista(s, out desde, out signo, out cifras) >= 0 ? s.Substring(desde) : s;
        }

        // en el «TOP 100»: lo que dice su archivo (disco de varios), si no el artista de su disco, si no el de la cancion
        internal static string EnTop(string leido, string delDisco, string suyo)
        {
            if (leido != null) return leido;
            if (!Generico(delDisco)) return SinPista(delDisco);
            return Generico(suyo) ? null : SinPista(suyo);
        }

        // Que se ensena de cada cancion de un disco, con las etiquetas ya leidas: null = como hoy.
        internal static string[] Decide(string artistaDisco, IList<string> crudas)
        {
            string[] etiquetas = new string[crudas.Count];
            for (int i = 0; i < etiquetas.Length; i++) etiquetas[i] = SinNumero(crudas[i], i + 1);
            string[] sale = new string[etiquetas.Length];
            bool varios = Generico(artistaDisco);
            if (!varios)
            {
                string d = Llano(artistaDisco);
                var distintos = new HashSet<string>(StringComparer.Ordinal); int con = 0, suyas = 0;
                foreach (string e in etiquetas)
                {
                    if (Generico(e)) continue;
                    string n = Llano(e); con++; distintos.Add(n);
                    if ((" " + n + " ").Contains(" " + d + " ")) suyas++;
                }
                varios = distintos.Count >= 2 && suyas * 2 < con;   // un disco de un artista con invitados no es de varios
            }
            if (varios) for (int i = 0; i < sale.Length; i++) if (!Generico(etiquetas[i])) sale[i] = etiquetas[i];
            return sale;
        }

        private static readonly object cerrojo = new object();
        private static readonly Dictionary<string, string> quien = new Dictionary<string, string>(StringComparer.Ordinal);   // ruta -> quien canta (solo varios)
        private static readonly Queue<KeyValuePair<string, string[]>> cola = new Queue<KeyValuePair<string, string[]>>();
        private static readonly Queue<KeyValuePair<string, string[]>> despacio = new Queue<KeyValuePair<string, string[]>>();   // los leidos al abrir
        private static Thread hilo;
        private static Func<string, string> lee;

        internal static string De(string ruta)
        {
            if (ruta == null) return null;
            lock (cerrojo) { string a; return quien.TryGetValue(ruta, out a) ? a : null; }
        }

        // encarga un disco: se leen sus etiquetas en el hilo de fondo y, si algo cambia, 'avisa' (en ese hilo)
        internal static void Encarga(string artistaDisco, string[] rutas, Func<string, string> leeEtiqueta, Action avisa, bool alAbrir = false)
        {
            lock (cerrojo)
            {
                lee = leeEtiqueta;
                (alAbrir ? despacio : cola).Enqueue(new KeyValuePair<string, string[]>(artistaDisco, rutas));
                Monitor.Pulse(cerrojo);
                if (hilo == null) hilo = RocolaOs.Hilo("dudas59-artista", delegate { Trabaja(avisa); });
            }
        }
        internal static void OlvidaDespacio() { lock (cerrojo) despacio.Clear(); }   // (biblioteca nueva: lo que faltaba por leer de la anterior ya no sirve)
        private const int RespiroMs = 5;
        private static bool HayPrisa() { lock (cerrojo) return cola.Count > 0; }   // (alguien mira un disco que falta por leer)
        private static void Trabaja(Action avisa)
        {
            bool callado = false;   // hay datos de los leidos al abrir sin avisar: se avisa una vez, al acabarlos
            for (;;)
            {
                KeyValuePair<string, string[]> d; bool alAbrir;
                lock (cerrojo)
                {
                    while (cola.Count == 0 && despacio.Count == 0) Monitor.Wait(cerrojo);
                    alAbrir = cola.Count == 0;   // lo que alguien esta mirando va primero
                    d = alAbrir ? despacio.Dequeue() : cola.Dequeue();
                }
                string[] etiquetas = new string[d.Value.Length];
                for (int i = 0; i < etiquetas.Length; i++)
                {
                    etiquetas[i] = lee(d.Value[i]);
                    if (alAbrir && !HayPrisa()) Thread.Sleep(RespiroMs);   // miles de archivos seguidos: de a poquito, que el disco y la memoria son de la musica
                }
                string[] sale = Decide(d.Key, etiquetas);
                bool algo = false;
                lock (cerrojo) for (int i = 0; i < sale.Length; i++) if (sale[i] != null && d.Value[i] != null) { quien[d.Value[i]] = sale[i]; algo = true; }
                bool acabo;
                lock (cerrojo) acabo = despacio.Count == 0;
                callado |= algo;
                if (callado && (!alAbrir ? algo : acabo)) { if (alAbrir || acabo) callado = false; avisa(); }
            }
        }
    }

    public partial class Form1
    {
        private readonly HashSet<Album> rocolaOsD59bPedidos = new HashSet<Album>();   // solo el hilo de la pantalla

        private void RocolaOsD59bPide(Album a, bool alAbrir = false)
        {
            // (un «TOP» no es un disco: sus canciones son de otros discos y lo leido ahi ensuciaria el de cada una)
            if (a == null || a.IsTop || a.Tracks == null || !rocolaOsD59bPedidos.Add(a)) return;
            string[] rutas = new string[a.Tracks.Count];
            for (int i = 0; i < rutas.Length; i++) rutas[i] = a.Tracks[i] != null ? a.Tracks[i].Path : null;
            RocolaOsD59b.Encarga(a.Artist, rutas, RocolaOsD59bEtiqueta, () => RocolaOs.Encarga("dudas59-artista", RocolaOsD59bLlegaron), alAbrir);
        }
        // en el hilo de fondo: el artista que dice el archivo ("" si no dice); no toca ninguna cancion de la biblioteca
        private static string RocolaOsD59bEtiqueta(string ruta)
        {
            if (ruta == null || !ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return "";
            try { return Track.LeeEtiquetaAparte(new Track { Path = ruta, Artist = "", Title = "", Album = "", Genre = "" }, null).Artist ?? ""; }
            catch { return ""; }
        }
        private void RocolaOsD59bLlegaron()
        {
            if (searchOverlay != null) { searchOverlay.DatosVer++; if (searchOpen) searchOverlay.Invalidate(); }
            CambioElPanelDeReposo();
            UpdateNowPlayingUI();
            if (songList != null) { songList.EsperaVer++; songList.OlvidaPagina(); songList.Invalidate(); }   // EsperaVer entra en la firma de lo horneado
#if ROCOLA_GPU
            uiOverlaySig = SigNada; uiBotLastSig = SigNada;
#endif
        }

        private int rocolaOsD59bCuantos; private Album rocolaOsD59bPrimero, rocolaOsD59bUltimo;
        private Thread rocolaOsD59bHilo;   // (la 68) el que limpia los titulos de esta biblioteca: el orden del buscador lo espera
        // si la biblioteca es otra, se copia la LISTA de discos; los nombres se sacan y se limpian en un hilo de fondo
        internal void RocolaOsD59bTitulos()
        {
            if (libBuilding) return;   // (las listas son del hilo que arma la biblioteca: se mira cuando acabe)
            int n = albums.Count;
            if (n == 0 || (n == rocolaOsD59bCuantos && ReferenceEquals(albums[0], rocolaOsD59bPrimero) && ReferenceEquals(albums[n - 1], rocolaOsD59bUltimo))) return;
            rocolaOsD59bCuantos = n; rocolaOsD59bPrimero = albums[0]; rocolaOsD59bUltimo = albums[n - 1];
            Album[] copia = albums.ToArray();
            rocolaOsD59bHilo = RocolaOs.Hilo("dudas59-titulos", delegate
            {
                var discos = new List<string[]>(copia.Length * 2);
                foreach (Album a in copia)
                {
                    if (a == null || a.IsTop || a.Tracks == null || a.TrackInfo != null) continue;
                    try
                    {
                        Track[] ts = a.Tracks.ToArray();
                        string[] archivos = new string[ts.Length], titulos = new string[ts.Length];
                        for (int i = 0; i < ts.Length; i++)
                        {
                            archivos[i] = ts[i] != null && ts[i].Path != null ? System.IO.Path.GetFileNameWithoutExtension(ts[i].Path) : "";
                            titulos[i] = ts[i] != null ? ts[i].Title ?? "" : "";
                            if (archivos[i] == titulos[i]) archivos[i] = titulos[i];   // (la 68) si dicen lo mismo, la cadena que ya tiene la cancion, no otra igual
                        }
                        discos.Add(archivos); discos.Add(titulos);
                    }
                    catch (Exception) { }   // (ese disco cambio mientras se copiaba: se queda como esta)
                }
                RocolaOsD59b.Limpia(discos, () => RocolaOs.Encarga("dudas59-artista", RocolaOsD59bLlegaron));
            });
        }

        // 9: los discos que dicen «Varios» se leen al abrir (una vez por biblioteca), para que las sugerencias y el celular ya lo traigan
        // (a los 20 s de abierta: al prender, el disco y el procesador ya tienen de sobra)
        private int rocolaOsD59bLeidos, rocolaOsD59bLatidos; private Album rocolaOsD59bLeido1, rocolaOsD59bLeido2;
        internal void RocolaOsD59bPrecarga()
        {
            if (!RocolaOsD59b.Va || ++rocolaOsD59bLatidos < 20) return;
            if (libBuilding) return;   // (idem)
            int n = albums.Count;
            if (n == 0 || (n == rocolaOsD59bLeidos && ReferenceEquals(albums[0], rocolaOsD59bLeido1) && ReferenceEquals(albums[n - 1], rocolaOsD59bLeido2))) return;
            rocolaOsD59bPedidos.Clear(); RocolaOsD59b.OlvidaDespacio();   // (biblioteca nueva: los discos de la anterior se sueltan)
            rocolaOsD59bLeidos = n; rocolaOsD59bLeido1 = albums[0]; rocolaOsD59bLeido2 = albums[n - 1];
            foreach (Album a in albums) if (a != null && !a.IsTop && RocolaOsD59b.Generico(a.Artist)) RocolaOsD59bPide(a, true);
        }

        // quien canta una cancion de la biblioteca (buscador y celular); solo en el hilo de la pantalla
        private static string RocolaOsD59bQuien(Album a, Track t, string hoy)
        {
            Form1 f = RocolaOs.LaRocola;
            if (f == null || t == null || t.Path == null || !RocolaOsD59b.Va) return hoy;
            f.RocolaOsD59bPide(a);
            return RocolaOsD59b.De(t.Path) ?? hoy;
        }

        // la franja de lo que suena: un artista larguisimo se corta antes de comerse la tarjeta de la fila
        private string RocolaOsD59bFranja(string artista)
        {
            if (!RocolaOsD59b.Va || lblNow == null || pastCola == null || queue.Count == 0 || string.IsNullOrEmpty(artista)) return artista;
            int tope = pastCola.Left - 20 - 200 - 28 - lblNow.Left - (pastGenero != null && pastGenero.Visible ? pastGenero.Width + 12 : 100);
            if (tope < 120 || TextoGdi.Mide(artista, lblNow.Font).Width <= tope) return artista;
            int n = artista.Length;
            while (n > 4 && TextoGdi.Mide(artista.Substring(0, n).TrimEnd() + "…", lblNow.Font).Width > tope) n--;
            return artista.Substring(0, RocolaOsCorte.Sano(artista, n)).TrimEnd() + "…";
        }

        // quien canta, para ENSENAR: 'hoy' si no es de varios, si el archivo no lo dice o todavia no se ha leido (se encarga)
        private string RocolaOsD59bArtista(PlayItem it, string hoy)
        {
            if (it == null || it.IsVideo || it.Song == null || !RocolaOsD59b.Va) return hoy;
            RocolaOsD59bPide(it.Disc);
            return RocolaOsD59b.SinPista(RocolaOsD59b.De(it.Song.Path) ?? hoy);
        }
        // el renglon del disco abierto (null = no se escribe)
        private string RocolaOsD59bDeFila(int idx)
        {
            if (!RocolaOsD59b.Va || currentAlbum == null || idx < 0 || idx >= songItems.Count) return null;
            Track t = songItems[idx] as Track;
            if (t == null) return null;
            if (!currentAlbum.IsTop)
            {
                RocolaOsD59bPide(currentAlbum);
                return RocolaOsD59b.De(t.Path);
            }
            // en el «TOP #n» de un artista el nombre ya esta arriba; en el «TOP 100» cada renglon dice quien canta
            if (currentAlbum.Folder != null && currentAlbum.Folder.StartsWith("::TOPART::", StringComparison.Ordinal) && !RocolaOsD59b.Generico(currentAlbum.Name)) return null;
            Album origen = currentAlbum.TrackAlbums != null && idx < currentAlbum.TrackAlbums.Count ? currentAlbum.TrackAlbums[idx] : null;
            RocolaOsD59bPide(origen);
            return RocolaOsD59b.EnTop(RocolaOsD59b.De(t.Path), origen != null ? origen.Artist : null, t.Artist);
        }

        // 4: con la ficha a la vista, el letrerito de la portada se desvanece; en la ficha, el año que aquel llevaba
        private string RocolaOsD59bResumen(Album a, string resumen)
        {
            if (!RocolaOsD59b.Va) return resumen;
            int anio = RocolaOsNostAnioFoco(a);
            return anio > 0 ? RocolaOsNostalgia.AnioTexto(anio) + " · " + resumen : resumen;
        }

        private partial class SongListView
        {
            private readonly Rocola.Nativo.Letra[] rocolaOsD59bLetras = new Rocola.Nativo.Letra[4]; private float rocolaOsD59bCuerpo;
            private SKPaint rocolaOsD59bPincel;
            private FormatoTexto rocolaOsD59bFmt;

            // 9: quien canta, en gris y mas chico, pegado a la derecha del renglon; el nombre de la cancion no se achica: si no cabe
            // entero junto al nombre, se recorta, y si no quedan ni 90 px, no va
            private void RocolaOsD59bFila(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, int idx, string nombre, ref Rectangle tr)
            {
                Form1 f = RocolaOs.LaRocola;
                string a = f != null ? f.RocolaOsD59bDeFila(idx) : null;
                if (a == null) return;
                float cuerpo = Font.Puntos * .66f;
                if (rocolaOsD59bCuerpo != cuerpo)
                {
                    for (int i = 0; i < 4; i++) { if (rocolaOsD59bLetras[i] != null) rocolaOsD59bLetras[i].Dispose(); rocolaOsD59bLetras[i] = null; }
                    rocolaOsD59bCuerpo = cuerpo;
                    rocolaOsD59bPincel = rocolaOsD59bPincel ?? new SKPaint();
                    rocolaOsD59bFmt = new FormatoTexto(); rocolaOsD59bFmt.Banderas = BanderasTexto.SinPartir; rocolaOsD59bFmt.Corte = CorteTexto.PuntosPorLetra;
                    rocolaOsD59bFmt.Horizontal = Alinea.Lejos; rocolaOsD59bFmt.Vertical = Alinea.Centro;
                }
                // si no cabe, la letra baja hasta el 82 % (en tres pasos) antes de cortar con puntos
                int libre = tr.Width - AnchoTexto(ajuste, nombre ?? "", Font) - 24;
                Rocola.Nativo.Letra letra = null; int pide = 0;
                for (int i = 0; i < 4; i++)
                {
                    letra = rocolaOsD59bLetras[i] ?? (rocolaOsD59bLetras[i] = Rocola.Nativo.Letra.EnPuntos(Font.Familia, cuerpo * (1f - .06f * i), true));
                    pide = AnchoTexto(ajuste, a, letra) + 4;
                    if (pide <= libre) break;
                }
                int ancho = Math.Min(libre, pide);
                if (ancho < Math.Min(90, pide)) return;
                rocolaOsD59bPincel.Color = RocolaOsVidrio59.Gris(Color.FromArgb(175, 190, 215)).Sk();
                TextoGdiPlus.Escribe(g, a, letra, ajuste, rocolaOsD59bPincel, new Rectangle(tr.Right - ancho, tr.Y, ancho, tr.Height), rocolaOsD59bFmt, copia, medio);
                tr.Width -= ancho + 16;
            }
        }
    }
}
