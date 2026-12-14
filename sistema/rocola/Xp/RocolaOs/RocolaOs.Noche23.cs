// EL MODO NOCHE EMPIEZA A LAS 11 DE LA NOCHE (decision del dueno del 14-12-2026: «La hora yo la cambio en el telefono de vez en cuando, pero
// pon que empieza a las 11 PM»). Sustituye las 22:30 de la decision del 22-11-2026 (RocolaOs.Noche2230.cs) como lo que trae la rocola.
// Como el dueno cambia la hora desde el telefono, esto se hace UNA sola vez (la marca noche_desde_23=1 de rocola_os.txt), igual que cuando se
// paso de las 23 a las 22 h (la marca noche_desde_22 de XP): la hora de XP (noche_desde= de rocola_config.txt) pasa a 23 y sus minutos
// (noche_desde_min de rocola_os.txt) a 0, con el mismo camino que «Empieza a las» de Ctrl+F3 y del telefono (UnicaNochePonInicio: tambien
// sube la madrugada si quedara antes de la noche, lo que con la 1 no pasa), y se guarda. Despues manda el dueno. Con la bajada de una hora de
// siempre, la noche llega a su nivel a las 12. Lo demas (las 7, la madrugada desde la 1, el horario de viernes y sabado) no cambia.
// Sin ROCOLA_OS, XP tal cual.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsNoche23Marca = "noche_desde_23";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraNoche23()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "noche_23",
                Que = "el modo noche empieza a las 11 de la noche: se pone UNA vez (marca noche_desde_23); despues manda el dueno",
                DeFabrica = true,
                Claves = new[] { RocolaOsClave.SiNo(RocolaOsNoche23Marca, false, true, "ya se puso UNA vez el modo noche a las 23:00 (decision del 14-12-2026); despues manda el dueno") },
                // (al juntar, 14-12-2026) en el LATIDO y solo con la configuracion de XP ya leida: en Arranca (g21) LoadConfigPrefs aun no ha corrido y
                // SaveConfigPrefs escribia rocola_config.txt entero con los valores de fabrica (el modo billar, el ecualizador del dueno, las carpetas...)
                Latido = f => { if (RocolaOsConfigLeida && !rocolaOsNoche23Mirado) { rocolaOsNoche23Mirado = true; f.RocolaOsNoche23UnaVez(); } },
            });
        }

        private static bool rocolaOsNoche23Mirado;
        // (el primer latido con rocola_config.txt ya leido -RocolaOsConfigLeida, RocolaOs.ArranqueMedida.cs-, en el hilo de la pantalla)
        internal void RocolaOsNoche23UnaVez()
        {
            if (!RocolaOs.Activo || !RocolaOsConfigLeida || RocolaOs.AjusteSiNo(RocolaOsNoche23Marca)) return;
            try
            {
                int antes = UnicaNocheInicio();
                UnicaNochePonInicio(46);   // 46 = 23:00 (medias horas desde las 20:00 = 40)
                RocolaOs.PonAjuste(RocolaOsNoche23Marca, "1");
                SaveConfigPrefs();
                RocolaOs.Apunta("noche", "el modo noche pasa UNA vez a empezar a las 23:00 (antes " + UnicaHora(antes) + "); despues manda el dueno");
            }
            catch (Exception ex) { RocolaOs.Falla("noche", "poner el modo noche a las 23:00", ex); }
        }
    }
}
