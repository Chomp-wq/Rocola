// LA COPIA DE LA MINIATURA DE LA CACHE (la 55, P2, PARED2; Rocola OS): `CopiaMiniaturaGpu` de XP pasaba cada fila de la miniatura por un arreglo nuevo (256 filas x 2
// Marshal.Copy, y un byte[1024] por portada) y antes limpiaba el mapa (Erase). Si la miniatura es un BGRA premultiplicado (lo que da Imagenes.Lee siempre), se copia fila a fila
// con Buffer.MemoryCopy (Mapas.Copia) sin nada intermedio: los MISMOS puntos (la copia llena todo el mapa nuevo). Cualquier otro formato, la copia de XP.
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
#if ROCOLA_GPU
    public partial class Form1
    {
        internal static long RocolaOsCopiasMiniatura, RocolaOsCopiasMiniaturaDeXp;   // (las pruebas)
        private static SKBitmap RocolaOsCopiaMiniatura(SKBitmap origen)
        {
            if (origen != null && origen.ColorType == SKColorType.Bgra8888 && origen.AlphaType == SKAlphaType.Premul && origen.Width > 0 && origen.Height > 0 && origen.GetPixels() != IntPtr.Zero)
            {
                System.Threading.Interlocked.Increment(ref RocolaOsCopiasMiniatura);
                return Mapas.Copia(origen, new Rectangle(0, 0, origen.Width, origen.Height));
            }
            System.Threading.Interlocked.Increment(ref RocolaOsCopiasMiniaturaDeXp);
            return CopiaMiniaturaGpu(origen);
        }
    }
#endif
}
