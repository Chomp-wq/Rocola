// (la 55, encargo de pantalla, 15-12-2026) F31, F32 y F33 (AGENTS.md: lo que eligio el dueno el 15-12-2026; las maquetas en
// Pruebas/RocolaOs/maquetas-55/). TODO CAMBIA LO QUE SE VE, asi que cada cosa va con SU CLAVE de rocola_os.txt, APAGADA DE FABRICA, y su
// interruptor en Ctrl+F3 > Pantalla > La cola a la vista (la tarjeta «SONÓ, LA COLA Y PORTADAS»). Con las tres apagadas, la rocola
// sale igual que antes (lo unico nuevo es esa tarjeta con los interruptores).
//   acaba_de_sonar    F31: el atajo «Lo que acaba de sonar» del buscador: las ultimas 10 que sonaron enteras o casi, la mas reciente primero
//                     (RocolaOs.AcabaDeSonar.cs; se guarda en rocola_acaba_de_sonar.txt: solo rutas o ids de Spotify y la hora)
using System;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsPantalla55
    {
        internal const string F = "pantalla_55";
        internal const string KAcaba = "acaba_de_sonar";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F,
                Que = "lo que se ve en la pantalla (la 55): «Lo que acaba de sonar» en el buscador (F31); cada una con su clave, apagadas de fabrica",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(KAcaba, false, true, "el atajo «Lo que acaba de sonar» del buscador: las ultimas 10 que sonaron enteras o casi (F31; rocola_acaba_de_sonar.txt)"),
                },
                Latido = f => f.RocolaOsAcabaLatido(),
                AlCerrar = (f, razon) => f.RocolaOsAcabaGuarda(false),
                Vivo = (f, sb) => f.RocolaOsAcabaVivo(sb),
            });
        }

        // lo que vale ahora (barato: lo miran el latido y el buscador)
        private static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(F); } }
        internal static bool Acaba { get { return Va && RocolaOs.AjusteSiNo(KAcaba); } }
    }

    public partial class Form1
    {
        // Pantalla > La cola a la vista (columna derecha, junto a «LA COLA A LA VISTA» de FV1)
        private UnicaTarjeta UnicaTarjetaPantalla55()
        {
            return UnicaTarjeta.Nueva("SONÓ, LA COLA Y PORTADAS", Color.FromArgb(150, 220, 170), 1,
                UnicaB.Os("Atajo «Lo que acaba de sonar»", "En el buscador: las últimas 10 que sonaron enteras.", RocolaOsPantalla55.KAcaba, nuevo: true));
        }
    }
}
