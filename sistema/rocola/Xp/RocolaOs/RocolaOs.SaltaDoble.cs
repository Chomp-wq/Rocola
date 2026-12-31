// ROCOLA OS (la 65): SALTAR DOS VECES SEGUIDAS YA NO BORRA LOS CREDITOS. En XP, con todo vacio, una pulsacion de SALTAR borra los creditos (asi cierra
// el negocio el dueno). Un doble toque en la ultima cancion la saltaba y borraba lo de los clientes (48 creditos en una prueba). Ahora, en los 2 s que
// siguen a quedarse sin nada (se salto, acabo sola, la quito el celular o fallo), ese toque no hace nada. Los toques que no hacen nada no alargan la
// espera. Sin ROCOLA_OS, lo de XP. Los ganchos: g1530, g1780 y g2545.
using System;

namespace Rocola
{
    public partial class Form1
    {
        internal const int RocolaOsSalEsperaMs = 2000;
        private long rocolaOsSalVaciaMs;   // cuando dejo de sonar la ultima (reloj que no cambia con la hora); 0: no ha sonado nada

        // (g1530 y g1780, antes de nowPlaying = null)
        private void RocolaOsSalVacia() { if (nowPlaying != null) rocolaOsSalVaciaMs = Math.Max(1, Environment.TickCount64); }

        // (g2545) ¿se acaba de quedar sin nada? Entonces SALTAR no borra los creditos
        private bool RocolaOsSalRecienVacia()
        {
            if (!RocolaOs.Activo) return false;
            // (barrido 70) mientras carga aun no vuelven los creditos y la fila guardados: no esta vacia, y se borraban las monedas recien echadas
            if (!stateRestored) { RocolaOs.Apunta(RocolaOsVida.Nombre, "SALTAR antes de recuperar lo guardado: no se borran los creditos (" + credits + ")"); return true; }
            if (rocolaOsSalVaciaMs == 0) return false;
            long va = Environment.TickCount64 - rocolaOsSalVaciaMs;
            if (va >= RocolaOsSalEsperaMs) return false;
            RocolaOs.Apunta(RocolaOsVida.Nombre, "SALTAR a los " + va + " ms de quedarse sin nada: no se borran los creditos (" + credits + ")");
            return true;
        }
    }
}
