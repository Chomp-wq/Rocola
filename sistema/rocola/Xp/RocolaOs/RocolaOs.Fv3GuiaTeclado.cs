// (la 59, ERRORES-59 punto 30) EL TECLADO DE VERDAD PARA LA PRUEBA DE LA GUIA: --prueba-guia (RocolaOs.Fv3GuiaPrueba.cs) arma un buscador de los de la rocola (el de las
// portadas, buscador_portadas=1, el del bar), lo mueve con SU MISMA funcion de las flechas (MoveSel, que con el buscador nuevo es MoveSelNuevo de Codigo/BuscadorPortadasGpu.cs:
// al subir o bajar de fila va a la tecla MAS CERCANA, y la fila ZXCVBNM esta corrida tecla y media) con las flechas que aprieta la mano del paso 10 de la guia, y mira en que
// tecla queda. No cambia nada de lo que hace el buscador: solo lo arma suelto (sin la pantalla) y lee su tecla elegida.
using System.Drawing;

namespace Rocola
{
    public partial class Form1
    {
        internal sealed class RocolaOsTecladoGuia
        {
            private readonly SearchOverlay so;
            internal readonly string Falla;   // null si el teclado es el del bar (el buscador nuevo con el teclado de la 54); si no, por que no
            // un buscador de W x H (lo que mide en la rocola: Form1.Biblioteca.cs SearchOverlayRect, el alto de la pantalla menos 86), recien abierto: el cursor en la Q (OpenSearch)
            internal RocolaOsTecladoGuia(int w, int h)
            {
                so = new SearchOverlay();
                so.SelRow = 1; so.SelCol = 0;
                so.PonNuevo(true);
                so.Bounds = new Rectangle(0, 0, w, h);
                if (!so.Nuevo) Falla = "el buscador con portadas no se encendio";
                else if (so.RocolaOsTeclasFacilActiva) Falla = "esta puesto el teclado facil (F14): la guia ensena el de la 54";
                so.SelRow = 1; so.SelCol = 0;
            }
            // una flecha, como la manda ProcessCmdKey con el buscador abierto (Codigo/Form1.cs): izquierda (-1, 0), derecha (1, 0), arriba (0, -1), abajo (0, 1)
            internal void Flecha(int dx, int dy) { so.MoveSel(dx, dy); }
            internal int Fila { get { return so.SelRow; } }
            internal int Columna { get { return so.SelCol; } }
            // la letra de la tecla elegida (lo que escribiria el verde); "" si el cursor no esta en una tecla de letra
            internal string Letra { get { return so.RocolaOsGuiaLetra(); } }
        }

        private partial class SearchOverlay
        {
            internal string RocolaOsGuiaLetra()
            {
                if (FocusResults || EnChips || SelRow < 0 || SelRow >= rows.Count || SelCol < 0 || SelCol >= rows[SelRow].Count) return "";
                SearchKey k = rows[SelRow][SelCol];
                return k.Kind == KKind.Char ? k.Ch.ToString() : "";
            }
        }
    }
}
