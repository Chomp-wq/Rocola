// ROCOLA OS (la 59): «GOLPES SUELTOS» (clave golpes_sueltos, ENCENDIDA de fabrica: el dueno la oyo antes y despues y la eligio, 22-12-2026; solo la cadena B, el modo billar).
// La ganancia de una cancion es min(T - L, C - TP): un golpe muy alto la deja entera mas baja. Encendida, se le devuelve lo que le falta para llegar a su
// nivel, hasta MaxDb (RocolaOsReceta.GolpesDb, fijo toda la cancion), y el recorte suave de la tecnica 1 (RocolaOsRadio.Recorta) redondea los picos aqui, al
// final de la pieza de la ganancia. Las muestras quedan en C - SepararDb (1,5 dB: su propio margen) o menos; lo que sale ENTRE muestras sube algo mas, y si
// pasara del techo lo baja la pieza de detras (RocolaOs.GolpesTecho.cs): tampoco entre muestras se rebasa. La que cabia y la que aun no esta medida no
// pasan por aqui. DE NOCHE no actua (vecinos): la que empieza de noche, o 10 minutos antes, va como siempre; a la que ya sonaba se le quita poco a poco en el
// minuto ANTES de que empiece la noche (y en «Probar la noche», al momento; al quitar la prueba vuelve). Al encender o apagar, una rampa de 0,3 s. En el
// disco continuo la que entra sigue desde el nivel de la anterior. No toca la medida ni la huella; apagada, bit a bit como antes.
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal sealed class RocolaOsGolpes
    {
        internal const string Clave = "golpes_sueltos";
        internal const double RampaSeg = 0.3, RampaNocheSeg = 60.0;      // al tocar el interruptor / antes de que empiece la noche
        internal const double SepararDb = 1.5;                           // su margen bajo el techo: lo que sube entre muestras
        internal const double MaxDb = 4.0;                               // lo mas que puede pasar del techo antes de redondear (dB)
        internal const double CodoDb = 3.0;                              // donde empieza a redondear: 3 dB bajo lo mas alto, como el grado «media» de la tecnica 1
        // la clave la pide RocolaOsTecnicas.Claves() directamente (como las de la 1, 4 y 5: no depende del orden de los inicializadores)
        internal static RocolaOsClave[] Claves()
        {
            return new[] { RocolaOsClave.SiNo(Clave, true, true, "billar, golpes sueltos: un golpe fuerte ya no deja floja la cancion entera, se redondea solo ese golpe; de noche no actua; al momento") };
        }
        internal static bool? Forzar;                                    // (las pruebas)
        internal static long RedondeadasDeTodas;                         // («Sono mal») las muestras que redondeo en cualquier cancion
        internal static bool Puesto { get { return Forzar ?? RocolaOs.AjusteSiNo(Clave); } }

        // LA NOCHE ESTA AL LLEGAR (o ya llego): lo publica el reloj de la pantalla una vez por segundo (RocolaOsPublicaNoche); el hilo del sonido solo lo lee
        internal static volatile bool NocheCerca;
        internal static bool? ForzarCerca;                               // (las pruebas)
        private static int mirada;
        internal static void MiraElReloj()
        {
            int t = Environment.TickCount;
            if (ForzarCerca.HasValue) { NocheCerca = ForzarCerca.Value; return; }
            if (mirada != 0 && unchecked(t - mirada) < 1000) return;
            mirada = t | 1;
            try { NocheCerca = Form1.RocolaOsGolpesDeNoche(DateTime.Now, TimeSpan.FromSeconds(RampaNocheSeg + 5.0)); } catch { }
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "golpes", Orden = 15, Clave = Clave, Nombre = "Golpes sueltos", Motivo = RocolaOsTecnicas.SoloConBillar,
                Que = "Un golpe fuerte ya no deja floja la canción entera.",
                Ayuda = "Algunas canciones quedan bajitas por unos pocos golpes muy fuertes. Esto les devuelve volumen y redondea esos golpes. De noche no hace nada. Para comparar, espera 10 segundos al prenderlo y al apagarlo.",
            });
        }

        internal double Db;                                              // lo que le toca a esta cancion (0: ni se mira)
        private int visto = int.MinValue;
        // (la 59) cambiar lo que le toca mientras suena (el interruptor del ecualizador automatico y el reparto al mover una barra)
        internal void Pon(double db, double seg = RampaSeg)
        {
            if (db == Db && seg == rampa) return;
            if (db != Db && seg < RampaSeg && float.IsNaN(actual)) actual = 1f;   // (entran con su rampa, no de golpe)
            Db = db; rampa = seg; visto = int.MinValue;
        }
        private double rampa = RampaSeg;
        private bool puesto;
        private double codo, techo, lleno;
        private float actual = float.NaN, meta = 1f, paso, pasoRapido, pasoNoche;
        // lo que lleva por encima de la ganancia de siempre (lineal), para el recorte de la tecnica 1: en la rampa, el mayor de los dos
        internal double Lin { get { return actual > meta ? actual : meta; } }
        // lo que suena AHORA (1 = nada), y en dB (para la hoja de salud, vivo.txt y el disco continuo)
        internal float Suena { get { float a = actual; return float.IsNaN(a) ? 1f : a; } }
        internal double SuenaDb { get { return Suena == 1f ? 0.0 : 20.0 * Math.Log10(Suena); } }
        // ¿hay algo que redondear, ahora o mas adelante? (el techo entre muestras: RocolaOs.GolpesTecho.cs)
        internal bool Va { get { return Db > 0.0 || Suena != 1f; } }
        // una vez por lectura, ANTES de leer. false: nada que hacer (el camino de siempre)
        internal bool Prepara(int tasa)
        {
            if (!(Db > 0.0) && float.IsNaN(actual)) return false;
            int v = Volatile.Read(ref RocolaOsVivo.Version);
            if (v != visto)
            {
                visto = v; puesto = Puesto;
                double t = RocolaOsCadenasNuevas.C - SepararDb;
                techo = Math.Pow(10.0, t / 20.0); codo = Math.Pow(10.0, (t - CodoDb) / 20.0);
                // el redondeo entra del todo al llegar a su meta (o a 0,5 dB): asi, al volver a 1, se va sin escalon
                lleno = 1.0 / Math.Max(1e-4, Math.Min(0.06, Db > 0.0 ? Math.Pow(10.0, Db / 20.0) - 1.0 : 0.06));
                pasoRapido = (float)(1.0 / (rampa * tasa));
                pasoNoche = (float)((Math.Pow(10.0, MaxDb / 20.0) - 1.0) / (RampaNocheSeg * tasa));
            }
            float noche = Form1.RocolaOsNocheAhora;
            bool cerca = NocheCerca;
            meta = puesto && Db > 0.0 && !cerca && noche >= 0.9999f ? (float)Math.Pow(10.0, Db / 20.0) : 1f;
            // despacio solo al llegar la noche; el interruptor, «Probar la noche» y el final de la noche, al momento
            paso = puesto && cerca && noche >= 0.98f ? pasoNoche : pasoRapido;
            if (float.IsNaN(actual)) actual = meta;
            return actual != 1f || meta != 1f;
        }
        internal void Aplica(float[] b, int o, int fin)
        {
            long rec = 0;
            for (int i = o; i < fin; i += 2)
            {
                if (actual == meta && (i = RocolaOsSonVectores.PorSiCabe(b, i, fin, actual, codo)) >= fin) break;   // (la 60) lo que no llega al codo, de cuatro en cuatro (RocolaOs.SonVectores.cs)
                if (actual < meta) { actual += paso; if (actual > meta) actual = meta; }
                else if (actual > meta) { actual -= paso; if (actual < meta) actual = meta; }
                double w = Math.Abs(actual - 1.0) * lleno;
                for (int k = i; k < i + 2; k++)
                {
                    double x = (double)b[k] * actual;
                    if (Math.Abs(x) > codo)
                    {
                        double y = RocolaOsRadio.Recorta(x, codo, techo);
                        x = w >= 1.0 ? y : x + w * (y - x);
                        if (k == i) rec++;
                    }
                    b[k] = (float)x;
                }
            }
            if (rec != 0) Interlocked.Add(ref RedondeadasDeTodas, rec);   // («Sono mal», aparte de las de la tecnica 1)
        }
        // EL DISCO CONTINUO: la que entra arranca con lo que hace que el total siga donde iba la anterior (lo pone la pieza de la ganancia)
        internal void Arranca(float desde) { actual = desde; }
        // de 'razon' (lo que lleva de mas sobre la ganancia de la que entra), lo que de verdad son golpes: nunca mas que los de la anterior o los de esta
        internal float Parte(float razon, float deAnterior)
        {
            float suyos = Puesto && Db > 0.0 && !NocheCerca && Form1.RocolaOsNocheAhora >= 0.9999f ? (float)Math.Pow(10.0, Db / 20.0) : 1f;
            return Math.Max(1f, Math.Min(razon, Math.Max(deAnterior, suyos)));
        }
    }

    public partial class Form1
    {
        // ¿de noche, o le falta menos de 'antes' para empezar?
        internal static bool RocolaOsGolpesDeNoche(DateTime h, TimeSpan antes) { return nocheOn && (EsDeNoche(h) || EsDeNoche(h.Add(antes))); }

        // DISCO CONTINUO: los golpes de la que entra (suyos: los que le tocaban sola; gAnt y gc: la ganancia de la anterior y la de esta). Si la anterior los
        // lleva puestos, se heredan tambien en los 10 minutos antes de la noche: los quita la rampa lenta del ultimo minuto, no el cambio de pista
        internal static double RocolaOsGolpesContinuo(double suyos, double techoDb, double gAnt, double gc, RocolaOsGolpes anterior, DateTime h)
        {
            if (anterior.Suena > 1f || ((suyos > 0.0 || anterior.Db > 0.0) && !RocolaOsGolpesDeNoche(h, TimeSpan.FromMinutes(10))))
                return Math.Max(0.0, Math.Min(gAnt + anterior.Db, techoDb + RocolaOsGolpes.MaxDb) - gc);
            return suyos;
        }

        // lo que le falta a esta cancion para llegar a su nivel por culpa del techo, hasta MaxDb. Solo con su medida (o la del disco), y de dia por el reloj
        // («Probar la noche» no cuenta aqui: lo decide en vivo la pieza, y al quitarla vuelve)
        private static void RocolaOsGolpesAnota(RocolaOsReceta r, double l, double tp)
        {
            bool noche = RocolaOsGolpesDeNoche(DateTime.Now, TimeSpan.FromMinutes(10));
            double e = r.Cadena == 'B' && r.Medida != null && !noche ? RocolaOsG(l, tp - RocolaOsGolpes.MaxDb) - RocolaOsG(l, tp) : 0.0;
            r.GolpesDb = e >= 0.05 ? e : 0.0;
        }
    }
}
