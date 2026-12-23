// LA LISTA DEL DISCO SE PINTA UNA VEZ (rendimiento, 23-12-2026). Al hornearla para la tarjeta, la pagina entera se pintaba DOS veces: una
// con los titulos completos (la que se queda para el hojeo) y otra sin los que se deslizan (la que se sube). Si ninguno se desliza (lo
// normal) las dos son la misma: se pinta una. Y con la fila elegida se pintaban, tambien dos veces, todos los renglones de abajo, que caen
// fuera de su mapa: solo ella. Sale identico punto por punto y con las mismas cintas (--prueba-lista-una). Automatico, sin interruptor.
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsListaUna { internal static bool Va = true; }   // (false: como antes, solo para la prueba)

    public partial class Form1
    {
        private partial class SongListView
        {
            private bool rocolaOsSoloFila;   // PintaPagina (g2587): solo el primer renglon

            // g2585: la pagina sin la fila elegida; false = que siga lo de XP
            private bool RocolaOsListaPagina(SKBitmap result, int w, int h)
            {
                if (!RocolaOsListaUna.Va) return false;
                CintasTexto cintas = capturandoCintas;
                AseguraHorneada(w, h);   // con la captura puesta: los titulos que se deslizan quedan en blanco
                SKBitmap huecos = null;
                try
                {
                    if (cintas != null && cintas.Usadas > 0)   // alguno se desliza: la del hojeo, con todos, se pinta aparte
                    {
                        huecos = hornoPag; hornoPag = null; hornoSig = long.MinValue;
                        using (new CapturaCintas(null)) AseguraHorneada(w, h);
                    }
                    using (SKCanvas output = new SKCanvas(result))
                    {
                        Color? key = GpuColorKey();
                        RocolaOsDpDebajo(output, false, 0, 0);
                        Imagenes.Pinta(output, huecos ?? hornoPag, new SKRect(0, 0, w, h), new SKRect(0, 0, w, h), Filtro.Bilineal, false, false, Envoltura.Transparente, null, key, key);
                    }
                }
                finally { if (huecos != null) huecos.Dispose(); }
                gpuSnapshotSel = -1;
                return true;
            }

            // g2586: la fila elegida, sola
            private bool RocolaOsListaFila(SKBitmap raw, SKCanvas g, SKCanvas output, ref bool suave, int fila, int w, int h)
            {
                if (!RocolaOsListaUna.Va) return false;
                CintasTexto cintas = capturandoCintas;
                // (los renglones de abajo ya no se pintan aqui, pero en un «TOP» siguen encargando quien canta en cada uno: RocolaOs.Dudas59b.cs)
                Form1 r = RocolaOs.LaRocola; int n = GetCount != null ? GetCount() : 0;
                if (r != null && r.currentAlbum != null && r.currentAlbum.IsTop) for (int i = 1; i < RowsPerPage && fila + i < n; i++) r.RocolaOsD59bDeFila(fila + i);
                rocolaOsSoloFila = true;
                try
                {
                    PintaPagina(g, ref suave, AjusteLetra.DelSistema, false, Filtro.Bilineal, false, fila);
                    Color? clave = GpuColorKey();
                    Imagenes.Pinta(output, raw, new SKRect(0, 0, w, h), new SKRect(0, 0, w, h), Filtro.Bilineal, false, false, Envoltura.Transparente, null, clave, clave);
                    if (cintas != null && cintas.Usadas > 0)   // la instantanea de la pagina conserva el titulo completo
                    {
                        suave = false;   // (como la primera de XP: el fondo sin suavizar tapa del todo lo pintado arriba)
                        using (new CapturaCintas(null)) PintaPagina(g, ref suave, AjusteLetra.DelSistema, false, Filtro.Bilineal, false, fila);
                    }
                }
                finally { rocolaOsSoloFila = false; }
                if (hornoPag != null)
                    using (SKCanvas snapshot = new SKCanvas(hornoPag)) UpdateGpuSnapshot(snapshot, false, Filtro.Bilineal, false, raw, fila, w);
                return true;
            }
        }
    }
}
