// UN GUARDADO DE FONDO QUE FALLA NO TUMBA LA ROCOLA (la 53, hallazgos Y1/P1; gancho g1020 en Codigo/Form1.cs, QueueDataWrite).
// El 4-12-2026 en el bar, con el disco de datos lleno, `EscribeSeguro` lanzo IOException («No space left on device») dentro de un trabajo del
// ThreadPool y rocola-xp se cayo 6 veces (una excepcion sin atrapar en el ThreadPool termina el proceso). Ahora el trabajo que falla se
// apunta (rocola_error.txt, como mucho un renglon por minuto, con las veces calladas) y la rocola sigue; el contador de pendientes se
// baja igual (el try/finally de XP sigue). Sirve tambien sin ROCOLA_OS. Lo que XP hace cuando el guardado falla (nada: lo de antes ya no
// llegaba al disco) no cambia: solo que ya no se cae. Los guardados de Rocola OS (RocolaOsGuardaDetras, GuardaPantalla) van por esta via.
using System;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static long rocolaOsGuardadoUltimoMs = long.MinValue / 2;
        private static int rocolaOsGuardadoCalladas;
        private const long RocolaOsGuardadoSilencioMs = 60000;

        // Desde el hilo del ThreadPool que hacia el guardado. Nunca lanza.
        private void RocolaOsGuardadoFalla(Exception ex)
        {
            try
            {
                long ahora = Environment.TickCount64;
                int calladas;
                lock (typeof(Form1))
                {
                    if (ahora - rocolaOsGuardadoUltimoMs < RocolaOsGuardadoSilencioMs) { rocolaOsGuardadoCalladas++; return; }
                    rocolaOsGuardadoUltimoMs = ahora; calladas = rocolaOsGuardadoCalladas; rocolaOsGuardadoCalladas = 0;
                }
                string mas = calladas > 0 ? " (y " + calladas.ToString(CultureInfo.InvariantCulture) + " mas, calladas, desde el apunte anterior)" : "";
                LogError("guardado de fondo que fallo; la rocola sigue" + mas, ex);
                RocolaOs.Apunta("guardado", "un guardado de fondo fallo (" + (ex != null ? ex.GetType().Name + ": " + ex.Message : "?") + "); la rocola sigue" + mas);
            }
            catch { }
        }
    }
}
