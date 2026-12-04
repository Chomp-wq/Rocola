// EL CIELO VIVO DE ROCOLA OS, FIESTAS: ¿SUENA ALGO? (4-12-2026, punto 8 de la 49: la aurora con los colores de la fecha solo sin musica).
using System;

namespace Rocola
{
    public partial class Form1
    {
        // verdad si suena una cancion o un video (lo mismo que la rocola llama «sonando»); lo lee el hilo de dibujo, que es el de la rocola
        internal bool RocolaOsFiestaSuena() { return nowPlaying != null || videoOn; }
    }
}
