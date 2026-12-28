// (la 59, maquetas aprobadas el 21-12-2026) LO QUE SE VE: textos claros, el disco abierto, el reposo y el buscador. Cada cosa con SU
// CLAVE de rocola_os.txt, encendida de fabrica, y su interruptor en Ctrl+F3 > Pantalla > Mas claro. Con las claves en 0, la rocola
// se ve igual que antes, pixel por pixel.
//   textos_59     «Echa una moneda…» sin nada sonando, pastillas «1 moneda = 4 creditos», acentos, orillas (RocolaOs.Textos59.cs)
//   disco_59      el disco abierto (RocolaOs.Disco59.cs)
//   reposo_59     el reposo (RocolaOs.Reposo59.cs)
//   buscador_59   el buscador (RocolaOs.Buscador59.cs)
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsVista59
    {
        internal const string F = "vista_59";
        internal const string KTextos = "textos_59", KDisco = "disco_59", KReposo = "reposo_59", KBuscador = "buscador_59";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F,
                Que = "lo que se ve (la 59): textos claros, el disco abierto, el reposo y el buscador; cada cosa con su clave, encendidas de fabrica",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(KTextos, true, true, "textos claros: «Echa una moneda» sin nada sonando, «1 moneda = 4 créditos», acentos y orillas suaves"),
                    RocolaOsClave.SiNo(KDisco, true, true, "el disco abierto: nombres enteros sin numero repetido, titulo con sus datos, marcas oscuras y botones grandes"),
                    RocolaOsClave.SiNo(KReposo, true, true, "el reposo: titulo completo en dos renglones, la fila mas grande y la moneda cuando esta vacia"),
                    RocolaOsClave.SiNo(KBuscador, true, true, "el buscador: invitacion cuando esta vacio y «Disco · artista» en las sugerencias"),
                },
                Latido = f => f.RocolaOsV59Latido(),
            });
        }

        private static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(F); } }
        internal static bool Textos { get { return Va && RocolaOs.AjusteSiNo(KTextos); } }
        internal static bool Disco { get { return Va && RocolaOs.AjusteSiNo(KDisco); } }
        internal static bool Reposo { get { return Va && RocolaOs.AjusteSiNo(KReposo); } }
        internal static bool Buscador { get { return Va && RocolaOs.AjusteSiNo(KBuscador); } }
        // las orillas suaves van con textos_59; lo lee cada cuadro el dibujo, asi que lo apunta el latido
        internal static bool Orillas;
        // cuales estan puestas, en un numero (para el latido y las firmas de lo horneado)
        internal static int Cuales { get { return (Textos ? 1 : 0) | (Disco ? 2 : 0) | (Reposo ? 4 : 0) | (Buscador ? 8 : 0); } }
    }

    public partial class Form1
    {
        private int rocolaOsV59Antes = -1;

        // el latido (1 s): si se toco un interruptor, la pantalla se vuelve a armar con lo nuevo
        internal void RocolaOsV59Latido()
        {
            if (helpBar != null && helpBar.EnDisco == null) helpBar.EnDisco = () => panelSongs != null && panelSongs.Visible;
            int ahora = RocolaOsVista59.Cuales;
            RocolaOsVista59.Orillas = (ahora & 1) != 0;
            if (ahora == rocolaOsV59Antes) return;
            bool primera = rocolaOsV59Antes < 0;
            rocolaOsV59Antes = ahora;
            if (primera && ahora == 0) return;
            UpdateCredits(); UpdateNowPlayingUI(); LayoutControls();
            RocolaOsT59Estado();
            if (songList != null) { songList.RocolaOsD59Olvida(); songList.Invalidate(); }
            if (helpBar != null) helpBar.EnDisco = () => panelSongs != null && panelSongs.Visible;
#if ROCOLA_GPU
            uiOverlaySig = SigNada; uiBotLastSig = SigNada;
#endif
        }

        private UnicaTarjeta[] UnicaPantallaV59(UnicaCtx u)
        {
            return new[]
            {
                UnicaTarjeta.Nueva("MÁS CLARO", Color.FromArgb(150, 220, 170), 0,
                    UnicaB.Os("Textos claros", "Sin nada sonando dice qué hacer; «1 moneda = 4 créditos»; acentos.", RocolaOsVista59.KTextos, nuevo: true),
                    UnicaB.Os("Disco abierto más claro", "Nombres enteros, datos del disco y botones grandes.", RocolaOsVista59.KDisco, nuevo: true),
                    UnicaB.Os("Reposo más claro", "Título completo, la fila más grande y la moneda si está vacía.", RocolaOsVista59.KReposo, nuevo: true),
                    UnicaB.Os("Buscador más claro", "Invita a escribir y dice de quién es cada disco.", RocolaOsVista59.KBuscador, nuevo: true),
                    UnicaB.Os("De día, la letra cantada en dorado", "En el cielo, con luz de día. De noche, en blanco.", RocolaOsLetraDia.F,
                        motivo: () => RocolaOs.AjusteSiNo("letra_cielo") ? null : "Necesita «La letra de la canción en el cielo».", nuevo: true)),
            };
        }
    }
}
