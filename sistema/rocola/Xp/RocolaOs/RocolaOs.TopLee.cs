// (la 60) «LO MAS PEDIDO» SE LEE SOBRE LO CLARO: el artista y las «N veces» van en letra tenue sobre el cielo; de dia, con las luces de la aurora o el horizonte
// detras (y de noche con la luna), se perdian. Una sombra oscura y suave detras de todo lo que lleva la hoja: letras, puestos y portadas. Se hace UNA vez, al hornear
// la hoja (nada por cuadro), a la mitad de tamano para que cueste poco. Con `fechas_nuevas=0` la hoja queda como en la 59.
#if ROCOLA_GPU
using System;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    internal static class RocolaOsTopLee
    {
        internal const float Fuerza = 2.2f, Difumina = 1.9f, Orilla = 9f;   // cuanto oscurece; el difuminado, en puntos de la mitad; lo que se apaga la sombra al llegar a la orilla de la hoja

        // La misma hoja con su sombra (suelta la de antes); si algo falla, la de antes.
        internal static SKBitmap Pon(SKBitmap hoja)
        {
            if (hoja == null || hoja.Width < 40 || hoja.Height < 40 || !RocolaOs.AjusteSiNo(RocolaOsF6Vista.Clave)) return hoja;
            SKBitmap nueva = null;
            try
            {
                int w = hoja.Width, h = hoja.Height, w2 = (w + 1) / 2, h2 = (h + 1) / 2;
                using (SKBitmap media = Mapas.Nuevo(w2, h2))
                {
                    using (SKCanvas g = new SKCanvas(media))
                    using (SKImage im = SKImage.FromBitmap(hoja))
                    using (SKImageFilter fuera = SKImageFilter.CreateBlur(Difumina, Difumina))
                    // solo la forma, en azul casi negro y mas densa: alfa x Fuerza
                    using (SKColorFilter negro = SKColorFilter.CreateColorMatrix(new float[] { 0, 0, 0, 0, .02f, 0, 0, 0, 0, .03f, 0, 0, 0, 0, .08f, 0, 0, 0, Fuerza, 0 }))
                    using (SKPaint p = new SKPaint { ImageFilter = fuera, ColorFilter = negro })
                    {
                        g.Clear(SKColors.Transparent);
                        g.DrawImage(im, new SKRect(0, 0, w, h), new SKRect(0, 0, w * .5f, h * .5f), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), p);
                        // la hoja acaba justo donde acaban las «N veces»: la sombra se apaga antes de la orilla, sin corte
                        float o = Orilla / Math.Max(Orilla * 2f + 1f, w);
                        using (SKShader s = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(w * .5f, 0), new[] { SKColors.Transparent, SKColors.White, SKColors.White, SKColors.Transparent }, new[] { 0f, o, 1f - o, 1f }, SKShaderTileMode.Clamp))
                        using (SKPaint m = new SKPaint { Shader = s, BlendMode = SKBlendMode.DstIn }) g.DrawRect(0, 0, w2, h2, m);
                    }
                    nueva = Mapas.Nuevo(w, h);
                    using (SKCanvas g = new SKCanvas(nueva))
                    using (SKImage im = SKImage.FromBitmap(media))
                    {
                        g.Clear(SKColors.Transparent);
                        g.DrawImage(im, new SKRect(0, 0, w * .5f, h * .5f), new SKRect(0, 1.5f, w, h + 1.5f), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), null);
                        g.DrawBitmap(hoja, 0, 0);
                    }
                }
                hoja.Dispose(); return nueva;
            }
            catch (Exception ex) { if (nueva != null) nueva.Dispose(); RocolaOs.Apunta("atraccion", "sin la sombra de «Lo mas pedido»: " + ex.Message); return hoja; }
        }
    }
}
#endif
