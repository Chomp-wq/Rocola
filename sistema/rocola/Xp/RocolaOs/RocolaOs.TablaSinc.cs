// ROCOLA OS (la 68, solo rendimiento): LA TABLA DEL CAMBIO DE FRECUENCIA SE GUARDA. Medir (y armar sin tabla ya calentada) una cancion que no es de 44,1 kHz
// calculaba cada vez los 513 x 192..210 coeficientes del sinc (RemuestreoContinuo, Codigo/SinPausa.cs, gancho g2900). Aqui se guardan las ultimas, por par de
// frecuencias: la misma cuenta, los mismos bits. Cajon propio (no la memoria de XP): el repaso no le quita a la pantalla la tabla que calento. Con tope (4 tablas
// y 4 MB) y bajo cerrojo: la piden el repaso, la medida rapida, la cola y la pantalla.
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsTablaSinc
    {
        private const int Tope = 4;
        private const long TopeBytes = 4 * 1024 * 1024;
        private static readonly List<(int In, int Out, double[] Datos)> tablas = new List<(int, int, double[])>(Tope + 1);
        internal static double[] Busca(int entrada, int salida)
        {
            lock (tablas)
                for (int i = tablas.Count - 1; i >= 0; i--)
                    if (tablas[i].In == entrada && tablas[i].Out == salida)
                    {
                        var t = tablas[i]; tablas.RemoveAt(i); tablas.Add(t);   // (la usada, al final: la que sale es la mas vieja)
                        return t.Datos;
                    }
            return null;
        }
        // si otro hilo la guardo mientras se calculaba, se devuelve la suya (una sola por par: sus filas ya interpoladas se reconocen por ella)
        internal static double[] Guarda(int entrada, int salida, double[] datos)
        {
            lock (tablas)
            {
                double[] ya = Busca(entrada, salida);
                if (ya != null) return ya;
                tablas.Add((entrada, salida, datos));
                long bytes = 0; foreach (var t in tablas) bytes += t.Datos.LongLength * 8;
                while (tablas.Count > Tope || (bytes > TopeBytes && tablas.Count > 1)) { bytes -= tablas[0].Datos.LongLength * 8; tablas.RemoveAt(0); }
                return datos;
            }
        }
    }
}
