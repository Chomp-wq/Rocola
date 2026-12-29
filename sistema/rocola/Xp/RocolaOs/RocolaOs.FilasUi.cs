// (la 67) LA FRANJA DE ARRIBA: SOLO LAS FILAS QUE CAMBIARON. Al navegar se volvia a subir entera a la tarjeta (1280 x 129 o 173) y solo cambiaba
// una de cada diez filas. Se guarda una copia de lo ultimo subido y se suben solo los tramos de filas distintas (y de ellas, las columnas que cambiaron):
// en la textura quedan los mismos bytes. La copia vale solo si la ultima subida de esa MISMA textura la dejo escrita: cualquier otro camino (otra
// medida, textura nueva o del repuesto, la que se lleva o trae la ventana que se encoge, sin interfaz, al soltar todo, una subida por trozos del buscador o una que falla) la olvida, porque
// uiTex solo deja de ser cero en SubeUi (Codigo/BuscadorLigeroGpu.cs). Las imagenes grandes (buscador, disco abierto) no se copian.
#if ROCOLA_GPU
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private const int UiCopiaMax = 1280 * 256 * 4;
        private byte[] uiCopia; private IntPtr uiCopiaTex; private int uiCopiaW, uiCopiaH;

        private const int UiHueco = 8;   // con menos filas iguales entre dos distintas sale mas barato subirlas que hacer otra subida

        // al entrar en SubeUi: true si ya quedo subida (lo distinto, o nada). Con false la copia queda olvidada: la vuelve a escribir la subida entera
        private unsafe bool RocolaOsSubeFilas(SKBitmap ub)
        {
            IntPtr de = uiCopiaTex; uiCopiaTex = IntPtr.Zero;
            if (uiTex == IntPtr.Zero || uiTex != de || ub.Width != uiCopiaW || ub.Height != uiCopiaH || ub.Width != uiBmpW || ub.Height != uiBmpH) return false;
            byte* p = (byte*)ub.GetPixels(); long paso = ub.RowBytes; int fila = uiCopiaW * 4;
            if (p == null) return false;
            // una sola pasada: por cada tramo de filas distintas, el rectangulo de lo que cambio. Dos cambios lejanos (la barra de letras y un renglon de arriba) van aparte
            int w = uiCopiaW, y0 = -1, ult = 0, x0 = 0, x1 = 0;
            for (int y = 0; y <= uiCopiaH; y++)
            {
                if (y0 >= 0 && (y == uiCopiaH || y - ult > UiHueco))
                {
                    if (!stars.UpdateOverlayRegion(uiTex, ub, new Rectangle(x0, y0, x1 - x0, ult - y0 + 1))) return false;
                    y0 = -1;
                }
                if (y == uiCopiaH) break;
                ReadOnlySpan<int> a = new ReadOnlySpan<int>(p + y * paso, w); Span<int> b = MemoryMarshal.Cast<byte, int>(new Span<byte>(uiCopia, y * fila, fila));
                if (a.SequenceEqual(b)) continue;
                int i = 0, j = w;
                while (i + 32 <= w && a.Slice(i, 32).SequenceEqual(b.Slice(i, 32))) i += 32;
                while (a[i] == b[i]) i++;
                while (j >= 32 && a.Slice(j - 32, 32).SequenceEqual(b.Slice(j - 32, 32))) j -= 32;
                while (a[j - 1] == b[j - 1]) j--;
                if (y0 < 0) { y0 = y; x0 = i; x1 = j; } else { x0 = Math.Min(x0, i); x1 = Math.Max(x1, j); }
                ult = y; a.CopyTo(b);
            }
            uiCopiaTex = de;
            return true;
        }

        // despues de la subida entera: 'tex' tiene la imagen 'ub'
        private unsafe IntPtr RocolaOsUiSubida(SKBitmap ub, IntPtr tex)
        {
            if (tex == IntPtr.Zero || (long)ub.Width * ub.Height * 4 > UiCopiaMax) return tex;
            byte* p = (byte*)ub.GetPixels(); long paso = ub.RowBytes; int fila = ub.Width * 4;
            if (p == null) return tex;
            if (uiCopia == null) uiCopia = new byte[UiCopiaMax];   // una vez
            for (int y = 0; y < ub.Height; y++) new ReadOnlySpan<byte>(p + y * paso, fila).CopyTo(new Span<byte>(uiCopia, y * fila, fila));
            uiCopiaTex = tex; uiCopiaW = ub.Width; uiCopiaH = ub.Height;
            return tex;
        }
    }
}
#endif
