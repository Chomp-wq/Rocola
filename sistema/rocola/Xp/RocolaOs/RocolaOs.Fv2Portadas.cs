// F5, PORTADA PARA LOS DISCOS QUE NO TIENEN (la 55, encargo FV2; decision del dueno del 9-12-2026). Clave `portada_dibujada`, APAGADA de fabrica; su mando,
// en Ctrl+F3 -> Pantalla. Encendida: un disco sin portada (la carpeta no trae folder.jpg ni parecido) ya no sale con la gris de XP: se le DIBUJA una, con el
// color de su genero (ColorDeEtiqueta, el mismo de las pastillas; sin genero conocido, el azul de siempre de la rocola), un disco de vinilo y el nombre del
// artista y del disco. Es una imagen mas (un PNG de 400x400 en rocola_portadas_dibujadas/, en los datos, con el nombre de la huella de la carpeta): pasa por las
// mismas lecturas, miniaturas y casillas listas que cualquier portada, en la pared, la ficha, el disco abierto, la cola y los resultados del buscador.
// COMO: la primera vez que se pide la portada de un disco sin ella (RequestCover, g1481) se encarga su dibujo a un hilo de fondo (nice 19, de uno en uno);
// al acabar se pone su ruta al disco y la pared la carga como una portada que llega. Un armado nuevo de la biblioteca (g1479) le da el archivo que ya exista.
// No se dibuja nada por cuadro. El color es el del genero cuando se dibujo; si el genero cambia despues, la portada se queda como esta (borrar la carpeta la rehace).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsFv2Portadas
    {
        internal const int Lado = 400;
        internal static string Carpeta;   // la de los datos (la pone quien la usa)
        internal static long Dibujadas;   // (las pruebas y la bitacora)

        internal static string RutaDe(string carpetaDisco)
        {
            if (Carpeta == null || string.IsNullOrEmpty(carpetaDisco)) return null;
            return Path.Combine(Carpeta, RocolaOsFv2NuevoTabla.Huella(carpetaDisco).ToString("x16", System.Globalization.CultureInfo.InvariantCulture) + ".png");
        }
        // la que ya esta dibujada (null: no hay)
        internal static string Existente(string carpetaDisco)
        {
            string r = RutaDe(carpetaDisco);
            try { return r != null && File.Exists(r) ? r : null; } catch { return null; }
        }

        // ---------------------------------------------------------------- el dibujo (puro: las pruebas lo ven sin la rocola)
        private static Color Mezcla(Color a, Color b, double t)
        { return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
        internal static SKBitmap Dibuja(string artista, string disco, Color color)
        {
            int S = Lado;
            SKBitmap bmp = Mapas.Nuevo(S, S);
            string fam = Letras.Resuelve("Trebuchet MS");
            Color oscuro = Mezcla(color, Color.Black, .74), medio = Mezcla(color, Color.Black, .42), claro = Mezcla(color, Color.White, .35);   // (el fondo va de un cuarto del color a mas de la mitad: el blanco del texto lo supera por 4,5:1)
            using (SKCanvas g = new SKCanvas(bmp))
            {
                // el fondo: del color del genero, oscuro arriba a la izquierda (ahi va el texto) y mas vivo abajo a la derecha
                using (SKShader sh = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(S, S), new[] { oscuro.Sk(), medio.Sk() }, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { Shader = sh }) g.DrawRect(0, 0, S, S, p);
                // el disco de vinilo: grande, abajo a la derecha, con sus surcos, su etiqueta del color y su agujero
                float cx = S * .70f, cy = S * .73f, r = S * .36f;
                using (SKPaint p = new SKPaint { Color = new SKColor(14, 14, 20, 235), IsAntialias = true }) g.DrawCircle(cx, cy, r, p);
                using (SKPaint p = new SKPaint { Color = new SKColor(255, 255, 255, 26), IsAntialias = true, IsStroke = true, StrokeWidth = 1.6f })
                    for (int i = 1; i <= 5; i++) g.DrawCircle(cx, cy, r * (0.34f + i * 0.11f), p);
                using (SKPaint p = new SKPaint { Color = new SKColor(255, 255, 255, 60), IsAntialias = true, IsStroke = true, StrokeWidth = 2.4f })
                    g.DrawArc(new SKRect(cx - r * .93f, cy - r * .93f, cx + r * .93f, cy + r * .93f), 200, 55, false, p);
                using (SKPaint p = new SKPaint { Color = Mezcla(color, Color.Black, .5).Sk(), IsAntialias = true }) g.DrawCircle(cx, cy, r * .32f, p);   // (la etiqueta del disco, oscura: el texto que llegue a ella se sigue leyendo)
                using (SKPaint p = new SKPaint { Color = oscuro.Sk(), IsAntialias = true }) g.DrawCircle(cx, cy, r * .045f, p);
                // el borde de la portada
                using (SKPaint p = new SKPaint { Color = new SKColor(255, 255, 255, 40), IsStroke = true, StrokeWidth = 4 }) g.DrawRect(2, 2, S - 4, S - 4, p);
                // el nombre: el artista (blanco, grande, hasta 3 renglones) y el disco (mas claro, hasta 2)
                FormatoTexto sf = new FormatoTexto(); sf.Banderas = BanderasTexto.SinPartir; sf.Vertical = Alinea.Centro; sf.Horizontal = Alinea.Cerca; sf.Corte = CorteTexto.PuntosPorLetra;
                int ancho = (int)(S * .84f);
                float y = S * .07f;
                if (string.IsNullOrEmpty(artista)) { artista = disco; disco = ""; }
                y = Escribe(g, fam, artista ?? "", 46f, 3, ancho, S * .08f, y, new SKColor(255, 255, 255), sf);
                if (!string.IsNullOrEmpty(disco)) y = Escribe(g, fam, disco, 30f, 2, ancho, S * .08f, y + 8f, new SKColor(Mezcla(color, Color.White, .78).R, Mezcla(color, Color.White, .78).G, Mezcla(color, Color.White, .78).B), sf);
            }
            return bmp;
        }
        // un texto en hasta N renglones de ancho 'ancho' (el tamano baja de a poco si no cabe en N); devuelve la y de debajo
        private static float Escribe(SKCanvas g, string fam, string texto, float px, int max, int ancho, float x, float y, SKColor color, FormatoTexto sf)
        {
            string[] lineas = RocolaOsLetraHornea.Parte(texto, px, ancho);
            while (lineas.Length > max) { if (px <= 22f) break; px -= 3f; lineas = RocolaOsLetraHornea.Parte(texto, px, ancho); }
            if (lineas.Length > max) { string[] c = new string[max]; Array.Copy(lineas, c, max); lineas = c; }
            float lh = px * 1.2f;
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(fam, px, true))
            using (SKPaint sombra = new SKPaint { Color = new SKColor(0, 0, 0, 110) })
            using (SKPaint pc = new SKPaint { Color = color })
                for (int i = 0; i < lineas.Length; i++)
                {
                    TextoGdiPlus.Escribe(g, lineas[i], f, AjusteLetra.SuaveAjustada, sombra, new RectangleF(x + 1.5f, y + i * lh + 1.5f, ancho + 8, lh), sf);
                    TextoGdiPlus.Escribe(g, lineas[i], f, AjusteLetra.SuaveAjustada, pc, new RectangleF(x, y + i * lh, ancho + 8, lh), sf);
                }
            return y + lineas.Length * lh;
        }
        // ---------------------------------------------------------------- el encargo
        private sealed class Trabajo { internal Action<string> Listo; internal string Artista, Nombre, Ruta; internal Color Color; }
        private static readonly BlockingCollection<Trabajo> cola = new BlockingCollection<Trabajo>(new ConcurrentQueue<Trabajo>(), 4096);
        private static Thread hilo;
        private static readonly object cerrojo = new object();
        internal static void Encarga(Action<string> listo, string artista, string nombre, Color color, string ruta)
        {
            lock (cerrojo) if (hilo == null) hilo = RocolaOs.Hilo("portadas-dibujadas", Corre);
            cola.TryAdd(new Trabajo { Listo = listo, Artista = artista, Nombre = nombre, Color = color, Ruta = ruta });
        }
        private static void Corre()
        {
            foreach (Trabajo t in cola.GetConsumingEnumerable())
            {
                try
                {
                    string tmp = t.Ruta + ".tmp";
                    Directory.CreateDirectory(Path.GetDirectoryName(t.Ruta));
                    using (SKBitmap b = Dibuja(t.Artista, t.Nombre, t.Color)) Imagenes.GuardaPng(b, tmp);
                    File.Move(tmp, t.Ruta, true);
                    Interlocked.Increment(ref Dibujadas);
                    Action<string> l = t.Listo; string r = t.Ruta;
                    RocolaOs.Encarga("portada-dibujada", delegate { l(r); });
                }
                catch (Exception ex) { RocolaOs.Falla("portada-dibujada", "dibujar la portada de «" + t.Artista + "»", ex); }
                Thread.Sleep(4);   // (de uno en uno, sin atropellar)
            }
        }
    }

    public partial class Form1
    {
        private static readonly HashSet<string> rocolaOsFv2Pedidas = new HashSet<string>();   // (las carpetas de los discos cuyo dibujo ya se pidio: una por disco, no por armado de la biblioteca)
        // g1481: RequestCover de un disco sin portada (se pide en cada cuadro por cada casilla sin ella: la primera vez encarga el dibujo; despues, una busqueda y nada)
        private SKBitmap RocolaOsFv2PideDibujada(Album a)
        {
            if (a == null || !RocolaOs.Activo || !RocolaOsFv2.DibujadaActiva || a.IsTop || string.IsNullOrEmpty(a.Folder)) return null;
            if (DatosGrandes.Contenida) return null;   // (REV55) con lo grande contenido (sin el espacio propio y la carpeta de datos chica o el disco «sin revisar») no se escriben PNG en los datos: la portada gris de siempre
            lock (rocolaOsFv2Pedidas) { if (!rocolaOsFv2Pedidas.Add(a.Folder)) return null; }
            try
            {
                if (!Directory.Exists(a.Folder)) return null;   // (los del catalogo de Spotify traen su portada o la esperan)
                RocolaOsFv2Portadas.Carpeta = RutaDatos("rocola_portadas_dibujadas");
                string ruta = RocolaOsFv2Portadas.RutaDe(a.Folder);
                if (ruta == null) return null;
                if (File.Exists(ruta)) { a.CoverPath = ruta; return LoadCover(a); }
                Album d = a; RocolaOsFv2Portadas.Encarga(delegate (string r) { RocolaOsFv2PonPortada(d, r); }, a.Artist, a.Name, ColorDisco(a), ruta);
            }
            catch { }
            return null;
        }
        // el dibujo ya esta hecho (en el hilo de la pantalla): el disco ya tiene portada
        private static void RocolaOsFv2PonPortada(Album a, string ruta)
        {
            try
            {
                if (a == null || !string.IsNullOrEmpty(a.CoverPath)) return;
                a.CoverPath = ruta;
                Form1 r = RocolaOs.LaRocola;
                if (r != null && r.albumView != null) r.albumView.Invalidate();
                if (r != null && r.currentAlbum == a && r.panelSongs != null && r.panelSongs.Visible && r.cubeBox != null) r.cubeBox.Cover = r.LoadCover(a);   // el disco ya esta abierto: su cubo se quedaba sin portada hasta salir y volver a entrar
                if (r != null && r.nowPlaying != null && r.nowPlaying.Disc == a) r.UpdateNowPlayingUI();   // es el de la que suena: su portada tambien abajo
            }
            catch { }
        }
    }
}
