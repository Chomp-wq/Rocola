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
            // (al juntar con la parte del disco, que declara la misma funcion, este registro se quita)
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = F, Que = "las dudas de diseno aprobadas de la 59", DeFabrica = true });
        }

        internal static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(F); } }

        // ---------- 7: el elegido del buscador ----------
        internal static readonly Color Oscuro = Color.FromArgb(20, 20, 54), OscuroSuave = Color.FromArgb(70, 70, 112);
        private static readonly int Blanco = Color.White.ToArgb();
        // el borde blanco es la senal de que la pieza horneada va rellena de blanco (su resplandor sigue del color de la seccion)
        internal static void Tecla(ref Color borde, ref Color tinta) { if (Va) { borde = Color.White; tinta = Oscuro; } }
        internal static Color Borde(Color antes) { return Va ? Color.White : antes; }
        internal static Color Tinta(Color antes) { return Va ? Oscuro : antes; }
        internal static Color Relleno(Color fondo, Color borde) { return borde.ToArgb() == Blanco ? borde : fondo; }

        // ---------- 9: quien canta ----------
        private static readonly string[] SinNombre = { "", "varios", "varios artistas", "artistas varios", "various", "various artists", "va", "v a", "vv aa", "desconocido", "unknown", "unknown artist" };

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
        internal static bool Generico(string artista) { return Array.IndexOf(SinNombre, Llano(artista)) >= 0; }
        // «01 Ramon Ayala»: el numero de pista que se colo (solo con cero delante: «50 Cent» y «2 Minutos» se quedan)
        internal static string SinPista(string s)
        {
            if (s == null || s.Length < 4 || s[0] != '0') return s;
            int desde, cifras; bool signo;
            return RocolaOsD59.Pista(s, out desde, out signo, out cifras) >= 0 ? s.Substring(desde) : s;
        }

        // Que se ensena de cada cancion de un disco, con las etiquetas ya leidas: null = como hoy.
        internal static string[] Decide(string artistaDisco, IList<string> etiquetas)
        {
            string[] sale = new string[etiquetas.Count];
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
        private static Thread hilo;
        private static Func<string, string> lee;

        internal static string De(string ruta)
        {
            if (ruta == null) return null;
            lock (cerrojo) { string a; return quien.TryGetValue(ruta, out a) ? a : null; }
        }

        // encarga un disco: se leen sus etiquetas en el hilo de fondo y, si algo cambia, 'avisa' (en ese hilo)
        internal static void Encarga(string artistaDisco, string[] rutas, Func<string, string> leeEtiqueta, Action avisa)
        {
            lock (cerrojo)
            {
                lee = leeEtiqueta;
                cola.Enqueue(new KeyValuePair<string, string[]>(artistaDisco, rutas));
                Monitor.Pulse(cerrojo);
                if (hilo == null) hilo = RocolaOs.Hilo("dudas59-artista", delegate { Trabaja(avisa); });
            }
        }
        private static void Trabaja(Action avisa)
        {
            for (;;)
            {
                KeyValuePair<string, string[]> d;
                lock (cerrojo)
                {
                    while (cola.Count == 0) Monitor.Wait(cerrojo);
                    d = cola.Dequeue();
                }
                string[] etiquetas = new string[d.Value.Length];
                for (int i = 0; i < etiquetas.Length; i++) etiquetas[i] = lee(d.Value[i]);
                string[] sale = Decide(d.Key, etiquetas);
                bool algo = false;
                lock (cerrojo) for (int i = 0; i < sale.Length; i++) if (sale[i] != null && d.Value[i] != null) { quien[d.Value[i]] = sale[i]; algo = true; }
                if (algo) avisa();
            }
        }
    }

    public partial class Form1
    {
        private readonly HashSet<Album> rocolaOsD59bPedidos = new HashSet<Album>();   // solo el hilo de la pantalla

        private void RocolaOsD59bPide(Album a)
        {
            if (a == null || a.Tracks == null || !rocolaOsD59bPedidos.Add(a)) return;
            string[] rutas = new string[a.Tracks.Count];
            for (int i = 0; i < rutas.Length; i++) rutas[i] = a.Tracks[i] != null ? a.Tracks[i].Path : null;
            RocolaOsD59b.Encarga(a.Artist, rutas, RocolaOsD59bEtiqueta, () => RocolaOs.Encarga("dudas59-artista", RocolaOsD59bLlegaron));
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
            CambioElPanelDeReposo();
            UpdateNowPlayingUI();
            if (songList != null) { songList.EsperaVer++; songList.OlvidaPagina(); songList.Invalidate(); }   // EsperaVer entra en la firma de lo horneado
#if ROCOLA_GPU
            uiOverlaySig = SigNada; uiBotLastSig = SigNada;
#endif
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
            RocolaOsD59bPide(currentAlbum);
            return RocolaOsD59b.De(t.Path);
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
            private Rocola.Nativo.Letra rocolaOsD59bLetra; private float rocolaOsD59bCuerpo;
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
                if (rocolaOsD59bLetra == null || rocolaOsD59bCuerpo != cuerpo)
                {
                    if (rocolaOsD59bLetra != null) rocolaOsD59bLetra.Dispose();
                    rocolaOsD59bLetra = Rocola.Nativo.Letra.EnPuntos(Font.Familia, cuerpo, true);
                    rocolaOsD59bCuerpo = cuerpo;
                    rocolaOsD59bPincel = rocolaOsD59bPincel ?? new SKPaint();
                    rocolaOsD59bFmt = new FormatoTexto(); rocolaOsD59bFmt.Banderas = BanderasTexto.SinPartir; rocolaOsD59bFmt.Corte = CorteTexto.PuntosPorLetra;
                    rocolaOsD59bFmt.Horizontal = Alinea.Lejos; rocolaOsD59bFmt.Vertical = Alinea.Centro;
                }
                int libre = tr.Width - AnchoTexto(ajuste, nombre ?? "", Font) - 24;
                int ancho = Math.Min(libre, AnchoTexto(ajuste, a, rocolaOsD59bLetra) + 4);
                if (ancho < Math.Min(90, AnchoTexto(ajuste, a, rocolaOsD59bLetra))) return;
                rocolaOsD59bPincel.Color = RocolaOsVidrio59.Gris(Color.FromArgb(175, 190, 215)).Sk();
                TextoGdiPlus.Escribe(g, a, rocolaOsD59bLetra, ajuste, rocolaOsD59bPincel, new Rectangle(tr.Right - ancho, tr.Y, ancho, tr.Height), rocolaOsD59bFmt, copia, medio);
                tr.Width -= ancho + 16;
            }
        }
    }
}
