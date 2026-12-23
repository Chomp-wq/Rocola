// DETALLES DE USO (23-12-2026, lo que quedaba de los dos barridos de la 59). Fallas, sin interruptor:
//   - EL FRENO DE LAS FLECHAS (g2620). XP dejaba pasar como mucho una flecha cada 40 ms, contados cuando la ATENDIA. Si la pantalla venia
//     atrasada, dos pulsaciones distintas quedaban pegadas en la cola y la segunda se tiraba. Ahora frena solo las repeticiones del boton
//     mantenido (eso ya se decide en el origen: Plataforma/TeclasMotor.cs, y aqui llega siempre). Y como ese freno tambien tapaba el rebote
//     de un contacto (el mismo boton dos veces en menos de 40 ms, que con el dedo no se puede), eso se sigue tirando, pero con la hora que
//     el nucleo le puso a cada pulsacion, no con la de cuando se atendio.
//   - LOS GENEROS CON SU ACENTO (g2621 a g2627). Por dentro siguen siendo «Electronica», «Clasica» y «Gotico» (los usan los colores, lo mas
//     pedido y el infinito); el acento se pone al darselos a lo que los escribe.
//   - «SPOTIFY NO DISPONIBLE» ENCIMA DE LAS 8 PORTADAS (g2087): el globo grande tapaba el aviso.
using System;
using System.Globalization;

namespace Rocola
{
    internal static class RocolaOsGenero
    {
        // como se escribe
        internal static string Visto(string g)
        {
            if (!RocolaOs.Activo) return g;
            switch (g)
            {
                case "Electronica": return "Electrónica";
                case "Clasica": return "Clásica";
                case "Gotico": return "Gótico";
            }
            return g;
        }
        // el nombre de dentro (el de los colores)
        internal static string Interno(string g)
        {
            switch (g)
            {
                case "Electrónica": return "Electronica";
                case "Clásica": return "Clasica";
                case "Gótico": return "Gotico";
            }
            return g;
        }
    }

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

    internal sealed partial class GpuPanel
    {
        // g2087 (DibujaAsistente, despues del globo): el aviso de arriba a la derecha («Spotify no disponible») se pinta antes que la ayuda, y el globo de las 8
        // portadas de «No me acuerdo quien canta» lo tapaba entero: el VERDE no hacia nada y no se veia por que. Si el globo lo tapa, se pinta otra vez encima
        private void RocolaOsAvisoEncima(System.Drawing.Rectangle panel, float alfa)
        {
            if (!RocolaOs.Activo || alfa < .5f || !avisoCuadro.Has || avisoCuadro.Bmp == null) return;
            if (avisoCuadro.X >= panel.Right || avisoCuadro.X + avisoCuadro.Bmp.Width <= panel.Left || avisoCuadro.Y >= panel.Bottom || avisoCuadro.Y + avisoCuadro.Bmp.Height <= panel.Top) return;
            DibujaAviso();
        }

    }
}
