// (la 59) LO QUE CUESTA DE MAS, SE PAGA CON EL CIELO DE ATRAS. El vidrio del buscador y el cubo que gira en la atraccion
// pintan puntos de mas en cada cuadro. El cielo de atras (la imagen chica: degradado, nebulosas y vineta) se mueve tan
// despacio que no hace falta pintarlo en cada cuadro: con el buscador de vidrio se repinta 1 de cada 12 (queda casi todo
// tapado) y con el cubo en la atraccion, 1 de cada 3. Entre tanto se vuelve a poner la misma imagen. Con viva_vidrio=0 y
// viva_giro=0, o fuera de esas dos pantallas, todo igual que antes. Se cuenta en cuadros, no en tiempo.
namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private int cieloSinPintar;
        // true: la imagen que hay sirve todavia, no se vuelve a pintar en este cuadro
        private bool RocolaOsCieloEspera(int w, int h, int div, bool capa)
        {
            int saltos = 0;
            if (RocolaOs.Activo)
            {
                Form1 f = RocolaOs.LaRocola;
                if (f != null && RocolaOsViva.Vidrio && f.RocolaOsBusAbierto) saltos = 11;
                else if (RocolaOsViva.Giro && RocolaOsCielo.Escena.Modo == 4) saltos = 2;
            }
            if (cieloSinPintar < saltos && firmaValida && firmaHecha.Gen == stars.MediaGen && stars.MediaTW > 0
                && firmaHecha.W == w && firmaHecha.H == h && firmaHecha.Div == div && firmaHecha.Capa == capa) { cieloSinPintar++; RocolaOsCieloFirmaMedia = int.MinValue; return true; }   // (lo de Rocola OS que haya cambiado se vuelve a pedir en el cuadro que sigue)
            cieloSinPintar = 0;
            return false;
        }
    }
}
