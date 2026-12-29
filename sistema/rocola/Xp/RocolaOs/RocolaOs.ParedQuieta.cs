// (la 68) LA PARED QUE NO SE VE. Con «ahora suena» abierto del todo (el reposo asentado, dos de cada tres cuadros en el bar) la pared va transparente y no
// se pinta (casillas, portadas, halo, contorno y cubos salen con opacidad cero), pero en cada cuadro se volvia a pedir su rejilla y a preparar la pagina
// de al lado. Ahora se arma 1 de cada 30 cuadros (dos veces por segundo: una portada que llega se recoge) y entre medias queda la de antes, que nadie ve.
// Al tocar cualquier boton el reposo deja de ser el destino y la pared se arma en ESE cuadro, antes de pintar, como siempre. Tambien al perder la
// tarjeta, al rehacer lo de OpenGL, al cambiar de medida y si las casillas se soltaron (gridN = 0). Con ShowAlbum: sin pared (buscador, un disco
// abierto) la cuenta de casillas queda en cero, como siempre.
#if ROCOLA_GPU
using System;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private const int ParedQuietaCada = 30;
        private int paredCuadros, paredAncho, paredAlto, paredPerdidas, paredGeneracion;
        internal bool RocolaOsParedCallada { get; private set; }

        // al empezar el cuadro (antes de tocar la rejilla): true = este cuadro no se arma
        private bool RocolaOsParedCalla()
        {
            bool quieta = RocolaOs.Activo && ShowAlbum && IdleExpandTarget && idleBlend >= 1f && WallOpacity <= 0f && gridN > 0 && stars != null
                && paredAncho == Width && paredAlto == Height && paredPerdidas == stars.Perdidas && paredGeneracion == PantallaTarjeta.Generacion;
            if (quieta && ++paredCuadros < ParedQuietaCada) return RocolaOsParedCallada = true;
            paredCuadros = 0; paredAncho = Width; paredAlto = Height; paredGeneracion = PantallaTarjeta.Generacion;
            paredPerdidas = stars != null ? stars.Perdidas : 0;
            return RocolaOsParedCallada = false;
        }
    }
}
#endif
