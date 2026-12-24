// LAS FECHAS NUEVAS: LO QUE USAN LOS QUE ENGANCHAN (S/f60/ENGANCHE.md, «El contrato entre los dos que enganchan»). Quien pinte algo de las fechas hace SIEMPRE:
//   if (RocolaOsF6Vista.Va) { RocolaOsF6Vista.Abre(); RocolaOsF6.Viste(...) ...; RocolaOsF6Vista.Cierra(p); }
// con las medidas en PUNTOS DE CUENTAS (los de la pantalla / RocolaOsF6Vista.K). Cada Abre/Cierra es UN dibujo de la tarjeta.
using System;

namespace Rocola
{
    internal static partial class RocolaOsF6Vista
    {
        internal static bool Va;            // en ESTE cuadro se pintan las fechas nuevas (clave, fecha, hoja lista, sin fallas)
        internal static float K = 1f;       // pixeles por punto de cuentas (Width / 1280)

        // empieza un tramo: lo que se junte desde aqui va en el siguiente Cierra
        internal static void Abre() { }
        // manda lo juntado en UN dibujo. alfa multiplica todo el tramo; corteAbajo = no pintar debajo de esa y (en pixeles)
        internal static void Cierra(GpuPanel p, float alfa = 1f, float corteAbajo = float.MaxValue) { }
        // algo lanzo dentro de un tramo: se apunta UNA vez y las fechas nuevas se apagan toda la sesion (vuelven los adornos de la 59)
        internal static void Falla(string donde, Exception ex) { Va = false; }
    }
}
