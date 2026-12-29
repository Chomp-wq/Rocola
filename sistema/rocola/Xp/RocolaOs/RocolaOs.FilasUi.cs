// (la 67) LA FRANJA DE ARRIBA: SOLO LAS FILAS QUE CAMBIARON. Al navegar se volvia a subir entera a la tarjeta (1280 x 129 o 173) y solo cambiaba
// una de cada diez filas. Se guarda una copia de lo ultimo subido y se suben solo los tramos de filas distintas: en la textura quedan los mismos
// bytes. La copia vale solo si la ultima subida de esa MISMA textura la dejo escrita: cualquier otro camino (otra medida, textura nueva o del repuesto,
// la que se lleva o trae la ventana que se encoge, sin interfaz, al soltar todo, una subida por trozos del buscador o una que falla) la olvida, porque
// uiTex solo deja de ser cero en SubeUi (Codigo/BuscadorLigeroGpu.cs). Las imagenes grandes (buscador, disco abierto) no se copian.
#if ROCOLA_GPU
using System;
using System.Drawing;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private const int UiCopiaMax = 1280 * 256 * 4;
        private byte[] uiCopia; private IntPtr uiCopiaTex; private int uiCopiaW, uiCopiaH;

        private const int UiHueco = 8;   // con menos filas iguales entre dos distintas sale mas barato subirlas que hacer otra subida
        private unsafe bool Distinta(byte* p, long paso, int fila, int y) { return !new ReadOnlySpan<byte>(p + y * paso, fila).SequenceEqual(new ReadOnlySpan<byte>(uiCopia, y * fila, fila)); }

        // al entrar en SubeUi: true si ya quedo subida (las filas distintas, o nada). Con false la copia queda olvidada: la vuelve a escribir la subida entera
        private unsafe bool RocolaOsSubeFilas(SKBitmap ub)
        {
            IntPtr de = uiCopiaTex; uiCopiaTex = IntPtr.Zero;
            if (uiTex == IntPtr.Zero || uiTex != de || ub.Width != uiCopiaW || ub.Height != uiCopiaH || ub.Width != uiBmpW || ub.Height != uiBmpH) return false;
            byte* p = (byte*)ub.GetPixels(); long paso = ub.RowBytes; int fila = uiCopiaW * 4;
            if (p == null) return false;
            int primera = 0, ultima = uiCopiaH - 1;
            while (primera <= ultima && new ReadOnlySpan<byte>(p + primera * paso, fila).SequenceEqual(new ReadOnlySpan<byte>(uiCopia, primera * fila, fila))) primera++;
            if (primera > ultima) { uiCopiaTex = de; return true; }
            while (!Distinta(p, paso, fila, ultima)) ultima--;
            // por tramos: dos cambios lejanos (la barra de letras y un renglon de arriba) no arrastran las filas iguales de en medio
            for (int y = primera; y <= ultima; )
            {
                int fin = y;
                for (int z = y + 1; z <= ultima && z - fin <= UiHueco; z++) if (Distinta(p, paso, fila, z)) fin = z;
                if (!stars.UpdateOverlayRegion(uiTex, ub, new Rectangle(0, y, uiCopiaW, fin - y + 1))) return false;
                for (int k = y; k <= fin; k++) new ReadOnlySpan<byte>(p + k * paso, fila).CopyTo(new Span<byte>(uiCopia, k * fila, fila));
                for (y = fin + 1; y <= ultima && !Distinta(p, paso, fila, y); ) y++;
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
