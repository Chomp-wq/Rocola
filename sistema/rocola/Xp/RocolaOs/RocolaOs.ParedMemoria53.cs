// LA 53 (D, P2): con la tarjeta dibujando la pared (GpuCovered) la rejilla por procesador no se ve: cada portada que llegaba horneaba una casilla (y pintaba dos veces en
// el cubo de 5 MB) para nada, y la caja de casillas del procesador se quedaba llena (~41 MB de C). Aqui: lo que ya hay se suelta una vez y RefreshCover sale sin hacer nada
// mientras la tarjeta cubra la pared. Si el pintado por procesador vuelve (Ctrl+F3, un video), OnPaint ve cubeCache == null y rehornea la pagina entera solo
// (las casillas de la tarjeta, gpuCellCache, no se tocan: por eso no se llama a ClearCellCache).
using System;
using System.Collections.Generic;

namespace Rocola
{
    public partial class Form1
    {
        private partial class AlbumView
        {
            internal static long RocolaOsRefrescosSaltados;   // (pruebas y medidas)
            // g1030 (RefreshCover): true si no hay nada que refrescar porque la tarjeta tapa la pared
            internal bool RocolaOsRefrescoSobra()
            {
                if (!GpuCovered || !RocolaOs.Activo) return false;
                if (cellCache.Count > 0)
                {
                    foreach (CellSprite cs in cellCache.Values) if (cs.Bmp != null) cs.Bmp.Dispose();
                    cellCache.Clear();
                }
                if (cubeCache != null) SueltaDibujo(ref cubeCache);
                cacheSig = null;
                RocolaOsRefrescosSaltados++;
                return true;
            }
        }
    }
}
