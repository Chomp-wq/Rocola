// «LA IMAGEN PARPADEA: ARREGLARLA» (la 69; Ctrl+F3 -> Equipo -> El monitor, y el celular). El 30-12-2026, en el bar, una de las imagenes que la tarjeta va
// alternando en el monitor se quedo congelada con el buscador ya cerrado, y la pantalla parpadeaba entre la de ahora y esa; se quitaba cambiando la
// resolucion, porque eso las estrena todas. Este boton hace solo eso: imagenes nuevas de la misma medida (Kms.Renueva), sin negro ni cambio de modo.
using System;
using Rocola.Pantalla;

namespace Rocola
{
    internal static partial class RocolaOs
    {
        internal static long Renovadas;
        internal static bool RenuevaPantalla(out string error)
        {
            Kms k = laPantalla as Kms;
            if (k == null) { error = "sin pantalla de KMS"; return false; }
            bool bien; try { bien = k.Renueva(out error); } catch (Exception ex) { bien = false; error = ex.Message; }
            if (bien) Renovadas++;
            Apunta(NombrePantalla, bien ? "imagenes nuevas para la pantalla (a mano, por parpadeo)" : "no se pudieron estrenar las imagenes de la pantalla: " + error);
            return bien;
        }
    }

    public partial class Form1
    {
        // (barrido 70) el tope de cuadros se resuelve una vez con los Hz de ese momento: al cambiar de modo el monitor se resuelve otra vez
        internal void RocolaOsTopeAlDia() { if (gpuPanel != null) gpuPanel.OlvidaTope(); }
        private void UnicaMonRenueva()
        {
            string e;
            unicaMonEstado = RocolaOs.RenuevaPantalla(out e) ? "Listo: imagen nueva. Si sigue parpadeando, avisa." : "No se pudo: " + e;
        }
    }
}
