// DETALLES DE USO (23-12-2026, lo que quedaba de los dos barridos de la 59). Fallas, sin interruptor:
//   - EL FRENO DE LAS FLECHAS (g2620). XP dejaba pasar como mucho una flecha cada 40 ms, contados cuando la ATENDIA. Si la pantalla venia
//     atrasada, dos pulsaciones distintas quedaban pegadas en la cola y la segunda se tiraba. Ahora frena solo las repeticiones del boton
//     mantenido (eso ya se decide en el origen: Plataforma/TeclasMotor.cs, y aqui llega siempre). Y como ese freno tambien tapaba el rebote
//     de un contacto (el mismo boton dos veces en menos de 40 ms, que con el dedo no se puede), eso se sigue tirando, pero con la hora que
//     el nucleo le puso a cada pulsacion, no con la de cuando se atendio.
using System;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        private Tecla flechaDe; private long flechaUs;   // la ultima pulsacion de flecha: cual y la hora que le puso el nucleo

        // g2620 (ProcessCmdKey): true = esta flecha no cuenta
        private bool RocolaOsFlechaSobra(Tecla kc, bool repetida, int ahora)
        {
            if (repetida || !RocolaOs.Activo) return ahora - ultimaFlecha < MsEntreFlechas;
            long us = TeclasLinux.HoraDeLaTecla, d = us - flechaUs;
            if (us > 0 && flechaUs > 0 && kc == flechaDe && d >= 0 && d < MsEntreFlechas * 1000L) return true;   // el rebote de un contacto
            flechaDe = kc; flechaUs = us;
            return false;
        }
    }
}
