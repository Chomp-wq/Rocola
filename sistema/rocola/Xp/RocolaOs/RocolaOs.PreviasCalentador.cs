// LA 55 (14-12-2026): EL CALENTADOR DE MINIATURAS ACABA AUNQUE LAS PREVIAS DE 32 PX NO QUEPAN TODAS.
//
// El hallazgo (banco del 8-12-2026, Pruebas/RocolaOs/banco/LEEME.md): el almacen de previas de la tarjeta (previews32-v1.bin, GpuPreviewStore
// de Codigo/CaratulasAdaptativas.cs y Codigo/PreviewsIndexadosGpu.cs) guarda 1 024 con 2 procesadores (4 096 con mas) y saca la mas vieja al
// meter otra; la biblioteca del banco tiene 8 433 discos. FaltaMiniatura (Codigo/Form1.cs) contaba como pendiente toda previa que no estuviera,
// asi que el calentador nunca acababa: en cada sesion apuntaba unas 7 400 («miniaturas: faltan ~7 400 por hacer»), las rehacia una tras otra
// (8-20 % de un nucleo en la atraccion, el reposo y Ctrl+F3) y cada una expulsaba otra, tambien las que la pared acababa de ensenar; y como el
// archivo se compacta cada 128 previas nuevas (IndexedSave: records >= capacity + 128), reescribia sus 4 MB unas 58 veces por sesion. Con el A4
// (2 nucleos) y la biblioteca del bar lo mas probable es que en el bar pase lo mismo (sin confirmar con su bitacora).
//
// El arreglo: una previa que falta solo cuenta para el calentador si cabe en el almacen sin expulsar a otra (g1202, en FaltaMiniatura), y el
// censo apunta previas solo hasta llenar el sitio libre (g1203, en CensaMiniaturas). Las miniaturas del disco que faltan cuentan siempre, como
// antes. Lleno el almacen, el calentador acaba; la previa de un disco que no esta se hace cuando la pared lo ensena (Form1.Portadas.cs la guarda
// al cargar la portada, como siempre), asi que lo que se ve no cambia: hoy tampoco cabian todas.
//
// La prueba: `rocola-xp --prueba-previas-calentador` (RocolaOs.PreviasCalentadorPrueba.cs).
using System;

namespace Rocola
{
#if ROCOLA_GPU
    internal sealed partial class GpuPreviewStore
    {
        // Cuantas previas mas caben sin expulsar ninguna (0: lleno). Lee el indice si aun no se leyo.
        internal int RocolaOsSitioLibre() { lock (sync) { Load(); return Math.Max(0, capacity - index.Count); } }
        internal int RocolaOsCapacidad { get { return capacity; } }
    }
#endif

    public partial class Form1
    {
        // g1202 (Codigo/Form1.cs, FaltaMiniatura): la previa que falta cuenta solo si cabe.
        private bool RocolaOsPreviaCabe()
        {
#if ROCOLA_GPU
            return PreviewStore().RocolaOsSitioLibre() > 0;
#else
            return true;
#endif
        }

        // g1203 (Codigo/Form1.cs, CensaMiniaturas): FaltaMiniatura ya dijo que falta algo; yaPendientes son las que el censo lleva apuntadas
        // (cada una hara su previa al calentarse, asi que todas gastan sitio del almacen).
        private bool RocolaOsCabeEnCenso(string identidad, int yaPendientes)
        {
#if ROCOLA_GPU
            bool lod = gpuEnabled && caratulasLod;
            return CabeEnCenso(MiniaturaPorRehacer(identidad), lod, yaPendientes, lod ? PreviewStore().RocolaOsSitioLibre() : 0);
#else
            return true;
#endif
        }

        // La regla sola, para la prueba: la miniatura del disco que falta, siempre; sin previas (sin tarjeta o sin LOD) no hay tope; si no,
        // solo mientras las ya apuntadas no llenen el sitio libre.
        internal static bool CabeEnCenso(bool faltaMiniaturaDisco, bool conPrevias, int yaPendientes, int sitioLibre)
        {
            if (faltaMiniaturaDisco || !conPrevias) return true;
            return yaPendientes < sitioLibre;
        }
    }
}
