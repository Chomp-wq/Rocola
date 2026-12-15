// «FONDO EN UNA CAPA» ENCENDIDO DE FABRICA (la 55, EXT4; decision del dueno del 15-12-2026 al ver la tarjeta «LA ALTA MAS LIGERA»: «Fondo en una capa
// encendido (un cuarto menos de trabajo)»). «Grano y vineta en una pasada» SIGUE APAGADO.
// Son claves de rocola_config.txt (XP las escribe TODAS al guardar: el archivo del bar ya trae fondo_capa=0 y cielo_media=0), asi que el valor de fabrica no
// basta: se pone UNA sola vez, por el MISMO camino que el interruptor de Ctrl+F3 (PonAhorro 0 y 2: el cielo a media resolucion y el fondo en una capa) y se
// guarda como lo guarda el mando (SaveConfigPrefs), con la marca fondo_capa_fabrica=1 de rocola_os.txt; despues manda el dueno. Se enciende aunque la
// calidad de ahora sea otra («Ligera» y «Baja» ya lo llevan; con «Alta» y «Media» vale al momento): no cambia la calidad elegida ni otra cosa.
// REGLA DE noche_23 (AGENTS.md): nada en Arranca ni antes de que XP lea rocola_config.txt: va en el Latido con RocolaOsConfigLeida.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsFondoCapaMarca = "fondo_capa_fabrica";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraFondoCapaFabrica()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "fondo_capa_de_fabrica",
                Que = "«Fondo en una capa» de Ctrl+F3 -> Equipo sale ENCENDIDO de fabrica: se pone UNA vez (marca fondo_capa_fabrica); despues manda el dueno",
                DeFabrica = true,
                Claves = new[] { RocolaOsClave.SiNo(RocolaOsFondoCapaMarca, false, true, "ya se encendio UNA vez «Fondo en una capa» (decision del 15-12-2026); despues manda el dueno") },
                Latido = f => { if (RocolaOsConfigLeida && !rocolaOsFondoCapaMirado) { rocolaOsFondoCapaMirado = true; f.RocolaOsFondoCapaUnaVez(); } },
            });
        }

        private static bool rocolaOsFondoCapaMirado;
        internal void RocolaOsFondoCapaUnaVez()
        {
            if (!RocolaOs.Activo || !RocolaOsConfigLeida || RocolaOs.AjusteSiNo(RocolaOsFondoCapaMarca)) return;
            try
            {
                bool eraCapa = fondoCapa, eraMedia = cieloMedia;
                if (!fondoCapa || !cieloMedia)
                {
                    PonAhorro(0, true);   // (el mando hace PonAhorro(0, v || ...) y PonAhorro(2, v) con v = true)
                    PonAhorro(2, true);
                    CambioElPanelDeReposo();
                    SaveConfigPrefs();
                }
                RocolaOs.PonAjuste(RocolaOsFondoCapaMarca, "1");
                RocolaOs.Apunta("equipo", "«Fondo en una capa» se enciende UNA vez de fabrica (antes " + (eraCapa ? "puesto" : "quitado") + ", cielo a media " + (eraMedia ? "puesto" : "quitado") + "); despues manda el dueno");
            }
            catch (Exception ex) { RocolaOs.Falla("equipo", "encender «Fondo en una capa» de fabrica", ex); }
        }
    }
}
