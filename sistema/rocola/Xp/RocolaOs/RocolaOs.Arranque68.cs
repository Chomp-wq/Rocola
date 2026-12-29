// ROCOLA OS (la 68, arranque): antes de comprobar la biblioteca guardada, la tabla de archivos del disco se lee de corrido (RocolaOs.Mft68.cs).
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static int rocolaOsArr68Lecturas;          // cuantas lecturas de la biblioteca se han empezado en la sesion
        private bool rocolaOsArr68Primera;                 // (hilo de la biblioteca) esta es la primera

        // g (ScanLibraryCore, lo primero)
        private void RocolaOsArr68Empieza(List<string> roots)
        {
            rocolaOsArr68Primera = Interlocked.Increment(ref rocolaOsArr68Lecturas) == 1;
            if (!RocolaOs.Activo || !rocolaOsArr68Primera) return;
            RocolaOsMft.Adelanta(roots);
        }
    }
}
