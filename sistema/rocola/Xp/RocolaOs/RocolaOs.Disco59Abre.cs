// ABRIR UN DISCO CON MENOS TRABAJO (rendimiento, 24-12-2026). Nada cambia de lo que se ve: es la misma imagen, punto por punto (--prueba-disco-abre).
//  1) SUBIR SOLO LO QUE SE USA. Las texturas miden potencias de dos (la interfaz del disco, de 1280x930, va en una de 2048x1024) y se subia la textura ENTERA,
//     con el resto relleno de la ultima columna y el ultimo renglon. El filtro solo mira UN punto mas alla de la imagen: basta con dos de orilla. En lo grande
//     (la interfaz, el vidrio y la lista del disco, el estado extendido) es casi la mitad de los puntos, y cada uno se copiaba dos veces.
//  2) EL TITULO DEL DISCO CON SU SOMBRA (RocolaOs.Disco59.cs): la sombra difusa de la letra se calculaba DOS veces (se pinta dos veces, para que sea mas
//     oscura) en todo el alto de su sitio, con dos mapas nuevos cada vez. Ahora se calcula una, solo en los renglones que hay, y se pinta dos; y los mapas se
//     quedan de un disco para otro (dos, de medio mega cada uno). Y sin las copias que saca DrawBitmap por dentro (Pon).
//  3) La clave de color de la lista (Nativo/Imagenes.cs, ConClave), que tambien sacaba una copia entera de la lista cada vez.
// Automatico, sin interruptor.
using System;
using SkiaSharp;
#if ROCOLA_GPU

namespace Rocola
{
    internal static class RocolaOsSubeJusto
    {
        internal static bool Va = true;                       // (false: como antes, solo para la prueba)
        internal const int Orilla = 2, DesdePuntos = 128 * 1024;   // solo si se ahorra medio mega o mas: las chicas (portadas, casillas, textos que se deslizan), como siempre
        internal static bool Vale(int w, int h, int tw, int th)
        { return Va && !VolcadoTexturas.Vuelca && (long)tw * th - (long)Math.Min(tw, w + Orilla) * Math.Min(th, h + Orilla) >= DesdePuntos; }
        // g2680 (SubeBitmapBorde): 'lw x lh' lo que mide la textura; tw x th, lo que se llena
        internal static void Recorta(int w, int h, ref int tw, ref int th, ref int lw, ref int lh)
        {
            if (lw != tw || lh != th || !Vale(w, h, tw, th)) return;
            lw = tw = Math.Min(tw, w + Orilla); lh = th = Math.Min(th, h + Orilla);
        }
        // g2681 (ActualizaRegionBitmap, un trozo que llega a la orilla): hasta donde se rellena. (la 65) siempre dos puntos de orilla, mida lo que mida la
        // textura: el trozo de la moneda en la franja de abajo (360 de ancho) se alargaba hasta el final de la suya (de 1280 a 2048) en cada cuadro
        internal static int Lado(int lado, int pot, int w, int h, int tw, int th) { return Va && !VolcadoTexturas.Vuelca ? Math.Min(pot, lado + Orilla) : pot; }
    }
}
#endif

namespace Rocola
{
    internal static class RocolaOsTituloSombra
    {
        [ThreadStatic] private static SKBitmap letras, sola;
        internal static SKBitmap Letras(int w, int h) { return Limpio(ref letras, w, h); }
        private static SKBitmap Limpio(ref SKBitmap b, int w, int h)
        {
            if (b == null || b.Handle == IntPtr.Zero || b.Width != w || b.Height != h) { if (b != null) b.Dispose(); b = Nativo.Mapas.Nuevo(w, h); }
            else b.Erase(SKColors.Transparent);
            return b;
        }
        // un mapa entero en (x, y), sin escalar. SKCanvas.DrawBitmap saca primero una COPIA de todo el mapa (SKImage.FromBitmap); con FromPixels, no
        internal static void Pon(SKCanvas g, SKBitmap b, int x, int y, SKPaint p = null)
        { using (SKImage i = SKImage.FromPixels(b.Info, b.GetPixels(), b.RowBytes)) g.DrawImage(i, x, y, p); GC.KeepAlive(b); }
        // letras: lo escrito; usado: un mapa que ya no hace falta (o null); pie: de ese renglon para abajo no hay letra (la sombra llega 2 + 16 puntos mas)
        internal static SKBitmap Pinta(SKBitmap letras, SKBitmap usado, int pie)
        {
            int w = letras.Width, h = letras.Height, hasta = Math.Min(h, Math.Max(1, pie + 20));
            SKBitmap sombraSola = Limpio(ref sola, w, h), sale = Limpio(ref usado, w, h);
            using (SKCanvas g = new SKCanvas(sombraSola))
            using (SKImageFilter sombra = SKImageFilter.CreateDropShadowOnly(0, 2, 5f, 5f, new SKColor(0, 0, 0, 235)))
            using (SKPaint p = new SKPaint { ImageFilter = sombra })
            {
                g.ClipRect(new SKRect(0, 0, w, hasta));
                Pon(g, letras, 0, 0, p);
            }
            using (SKCanvas g = new SKCanvas(sale)) { Pon(g, sombraSola, 0, 0); Pon(g, sombraSola, 0, 0); Pon(g, letras, 0, 0); }
            return sale;
        }
        // como se hacia (para la prueba)
        internal static SKBitmap Antes(SKBitmap letras)
        {
            SKBitmap sale = Nativo.Mapas.Nuevo(letras.Width, letras.Height);
            using (SKCanvas g = new SKCanvas(sale))
            using (SKImageFilter sombra = SKImageFilter.CreateDropShadowOnly(0, 2, 5f, 5f, new SKColor(0, 0, 0, 235)))
            using (SKPaint p = new SKPaint { ImageFilter = sombra })
            {
                g.DrawBitmap(letras, 0, 0, p);
                g.DrawBitmap(letras, 0, 0, p);
                g.DrawBitmap(letras, 0, 0);
            }
            return sale;
        }
    }
}
