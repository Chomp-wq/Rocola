// ROCOLA OS (la 59): «GOLPES SUELTOS» (clave golpes_sueltos, APAGADA de fabrica; solo la cadena B, el modo billar).
// La ganancia de una cancion es min(T - L, C - TP): un golpe muy alto la deja entera mas baja. Encendida, se le devuelve lo que le falta para llegar a su
// nivel, hasta MaxDb (RocolaOsReceta.GolpesDb, fijo toda la cancion), y el recorte suave de la tecnica 1 (RocolaOsRadio.Recorta) redondea los picos aqui, al
// final de la pieza de la ganancia: lo que sale nunca pasa de C - 0,3 dB, con la tecnica 1 o sin ella (ella ve la ganancia entera y redondea primero).
// La que cabia y la que aun no esta medida no pasan por aqui. DE NOCHE no actua (vecinos): la que empieza de noche, o 10 minutos antes, va como siempre.
// Al encender o apagar con la cancion sonando, una rampa de 0,3 s. No toca la medida ni la huella; apagada, bit a bit como antes.
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal sealed class RocolaOsGolpes
    {
        internal const string Clave = "golpes_sueltos";
        internal const double RampaSeg = 0.3;
        internal const double MaxDb = 4.0;                               // lo mas que puede pasar del techo antes de redondear (dB)
        internal const double CodoDb = 3.0;                              // donde empieza a redondear: 3 dB bajo lo mas alto, como el grado «media» de la tecnica 1
        // la clave la pide RocolaOsTecnicas.Claves() directamente (como las de la 1, 4 y 5: no depende del orden de los inicializadores)
        internal static RocolaOsClave[] Claves()
        {
            return new[] { RocolaOsClave.SiNo(Clave, false, true, "billar, golpes sueltos: un golpe fuerte ya no deja floja la cancion entera, se redondea solo ese golpe; de noche no actua; al momento") };
        }
        internal static bool? Forzar;                                    // (las pruebas)
        internal static bool Puesto { get { return Forzar ?? RocolaOs.AjusteSiNo(Clave); } }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "golpes", Orden = 15, Clave = Clave, Nombre = "Golpes sueltos", Motivo = RocolaOsTecnicas.SoloConBillar,
                Que = "Un golpe fuerte ya no deja floja la canción entera.",
                Ayuda = "Algunas canciones quedan bajitas por unos pocos golpes muy fuertes. Esto les devuelve su volumen y redondea solo esos golpes. Nunca pasa del tope puesto. De noche no hace nada.",
            });
        }

        internal double Db;                                              // lo que le toca a esta cancion (0: ni se mira)
        private int visto = int.MinValue;
        private bool puesto;
        private double codo, techo;
        private float actual = float.NaN, meta = 1f, paso;
        // lo que lleva por encima de la ganancia de siempre (lineal), para el recorte de la tecnica 1: en la rampa, el mayor de los dos
        internal double Lin { get { return actual > meta ? actual : meta; } }
        // una vez por lectura, ANTES de leer. false: nada que hacer (el camino de siempre)
        internal bool Prepara(int tasa)
        {
            if (!(Db > 0.0)) return false;
            int v = Volatile.Read(ref RocolaOsVivo.Version);
            if (v != visto)
            {
                visto = v; puesto = Puesto;
                double t = RocolaOsCadenasNuevas.C - RocolaOsRadio.SepararCDb;
                techo = Math.Pow(10.0, t / 20.0); codo = Math.Pow(10.0, (t - CodoDb) / 20.0);
                paso = (float)(1.0 / (RampaSeg * tasa));
            }
            meta = puesto && Form1.RocolaOsNocheAhora >= 0.9999f ? (float)Math.Pow(10.0, Db / 20.0) : 1f;
            if (float.IsNaN(actual)) actual = meta;
            return actual != 1f || meta != 1f;
        }
        internal void Aplica(float[] b, int o, int fin)
        {
            long rec = 0;
            for (int i = o; i < fin; i += 2)
            {
                if (actual < meta) { actual += paso; if (actual > meta) actual = meta; }
                else if (actual > meta) { actual -= paso; if (actual < meta) actual = meta; }
                for (int k = i; k < i + 2; k++)
                {
                    double x = (double)b[k] * actual;
                    if (Math.Abs(x) > codo) { x = RocolaOsRadio.Recorta(x, codo, techo); if (k == i) rec++; }
                    b[k] = (float)x;
                }
            }
            if (rec != 0) Interlocked.Add(ref RocolaOsRadio.RecortadasDeTodas, rec);   // («Sono mal»)
        }
        internal void Hereda(RocolaOsGolpes a) { if (!float.IsNaN(a.actual)) actual = a.actual; }
    }

    public partial class Form1
    {
        // lo que le falta a esta cancion para llegar a su nivel por culpa del techo, hasta MaxDb. Solo con su medida (o la del disco), y de dia
        private static void RocolaOsGolpesAnota(RocolaOsReceta r, double l, double tp)
        {
            DateTime h = DateTime.Now;
            bool noche = RocolaOsNocheAhora < 0.9999f || nocheOn && (EsDeNoche(h) || EsDeNoche(h.AddMinutes(10)));
            double e = r.Cadena == 'B' && r.Medida != null && !noche ? RocolaOsG(l, tp - RocolaOsGolpes.MaxDb) - RocolaOsG(l, tp) : 0.0;
            r.GolpesDb = e >= 0.05 ? e : 0.0;
        }
    }
}
