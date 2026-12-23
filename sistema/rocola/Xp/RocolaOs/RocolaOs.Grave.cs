// ROCOLA OS (la 59): EL GRAVE DEL MODO BILLAR (solo la cadena B). El dueno: «algunas canciones retumban demasiado [...] solo se escucha un mmmm», y la
// parte de graves del mueble esta encerrada. TRES mandos, APAGADOS de fabrica (apagados no se arma nada: bit a bit como antes):
//   grave_limpio (con su grado, grave_limpio_grado 0 poco / 1 medio / 2 mucho; de fabrica poco): en las canciones que traen de mas, un estante de 160 Hz
//     que solo baja (hasta 9 dB, fijo por cancion, con los tercios que ya guarda la medida). Sin corte extra (dejaba flacas a muchas cajas). Ademas las
//     tecnicas 5 y 25 ya no ponen grave.
//   grave_nota (con grave_nota_hz, 0 = sin buscar, y grave_nota_cuanto, de fabrica poco): UNA campana estrecha (Q 3) que solo baja, en la nota que retumba.
//   grave_calla_bajo: el bajo virtual no suena (la medida lo sigue contando: la huella no cambia), para compararlo.
// LA PIEZA va despues de lo medido y del tono parejo y antes del ecualizador del dueno (RocolaOs.CadenaNueva.cs): la medida no la lleva dentro y no hay que
// medir nada otra vez. La ganancia la cuenta con UNA sola curva (RocolaOs.CadenaNuevaGanancia.cs, RocolaOsDespuesCon); de noche no sube por ella.
using System;
using System.Globalization;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsGrave
    {
        internal const string KLimpio = "grave_limpio", KGrado = "grave_limpio_grado", KNota = "grave_nota", KNotaHz = "grave_nota_hz", KNotaCuanto = "grave_nota_cuanto", KCallaBajo = "grave_calla_bajo";
        internal static readonly int[] NotasHz = { 0, 50, 56, 63, 71, 80, 90, 100, 112, 125, 140, 160, 180, 200 };   // (0 = sin buscar; pasos de 1/6 de octava)
        internal static readonly double[] MetaDb = { 2.0, 0.0, -2.0 };
        internal static readonly double[] NotaDb = { -4.0, -8.0, -12.0 };
        internal const double EstanteHz = 160.0, BajaMaxDb = 9.0, NotaQ = 3.0;
        // lo que se reserva de pico (un filtro de fase minima puede subirlo un poco aunque quite grave). El estante reserva segun lo que baja: medido con
        // canciones, hasta 6 dB de baja el pico real cambia menos de 0,25 dB; solo cerca de 9 dB llega a 1,2.
        internal const double PicoEstanteMaxDb = 1.5, PicoNotaDb = 1.0;
        internal static double PicoEstanteDb(double baja) { return Math.Min(PicoEstanteMaxDb, 0.2 + 0.15 * baja); }
        // donde se comprueba que el grave no queda mas fuerte que apagado (Hz)
        internal static readonly double[] GraveHz = { 40, 45, 50, 56, 63, 71, 80, 90, 100, 112, 125, 140, 160, 180 };

        // (las herramientas de escucha y las pruebas: forzar sin tocar rocola_os.txt; null = lo que dice el archivo)
        internal static bool? ForzarLimpio, ForzarNota, ForzarCallaBajo;
        internal static int? ForzarGrado, ForzarNotaHz, ForzarCuanto;
        internal static void Suelta() { ForzarLimpio = null; ForzarNota = null; ForzarGrado = null; ForzarNotaHz = null; ForzarCuanto = null; ForzarCallaBajo = null; }

        // (la 59) con el ecualizador automatico encendido y el modo billar, «Grave limpio» no se arma de dia: hace lo mismo. De noche si (si estaba
        // encendido): el ecualizador no alcanza a quitar lo que quitaba su estante, y de noche nada puede quedar con mas grave que hoy
        internal static bool Limpio { get { return (ForzarLimpio ?? RocolaOs.AjusteSiNo(KLimpio)) && !(Form1.localAuto && RocolaOsEqAuto.Puesto && !Form1.RocolaOsEqAutoDeNoche()); } }
        internal static int Grado { get { return Math.Max(0, Math.Min(2, ForzarGrado ?? RocolaOs.AjusteEntero(KGrado))); } }
        internal static bool Nota { get { return ForzarNota ?? RocolaOs.AjusteSiNo(KNota); } }
        internal static int NotaHz { get { return ForzarNotaHz ?? RocolaOs.AjusteEntero(KNotaHz); } }
        internal static int Cuanto { get { return Math.Max(0, Math.Min(2, ForzarCuanto ?? RocolaOs.AjusteEntero(KNotaCuanto))); } }
        internal static bool NotaPuesta { get { return Nota && NotaHz > 0; } }
        internal static bool Activo { get { return Limpio || NotaPuesta; } }
        internal static bool CallaBajo { get { return ForzarCallaBajo ?? RocolaOs.AjusteSiNo(KCallaBajo); } }
        // un texto corto con lo que usa la pieza (para saber si cambio algo mientras suena)
        internal static string Firma()
        {
            string s = Limpio ? "L" + Grado.ToString(CultureInfo.InvariantCulture) : "";
            if (NotaPuesta) s += "N" + NotaHz.ToString(CultureInfo.InvariantCulture) + "c" + Cuanto.ToString(CultureInfo.InvariantCulture);
            return s;
        }

        internal static RocolaOsClave[] Claves()
        {
            return new[]
            {
                RocolaOsClave.SiNo(KLimpio, false, true, "billar, grave limpio: en las canciones cargadas, menos grave (estante de 160 Hz); al momento"),
                RocolaOsClave.Entero(KGrado, 0, 0, 2, true, "billar, grave limpio: cuanto limpiar: 0 poco, 1 medio, 2 mucho"),
                RocolaOsClave.SiNo(KNota, false, true, "billar: bajar UNA nota que retumba; al momento"),
                RocolaOsClave.Texto(KNotaHz, "0", v => { int n; return int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n.ToString(CultureInfo.InvariantCulture) == v && Array.IndexOf(NotasHz, n) >= 0; }, true,
                    "billar: la nota que retumba en Hz (0 = sin buscar; 50, 56, 63, 71, 80, 90, 100, 112, 125, 140, 160, 180 o 200)"),
                RocolaOsClave.Entero(KNotaCuanto, 0, 0, 2, true, "billar: cuanto bajar esa nota: 0 poco (4 dB), 1 medio (8 dB), 2 mucho (12 dB)"),
                RocolaOsClave.SiNo(KCallaBajo, false, true, "billar: callar el bajo virtual sin volver a medir (para comparar); al momento"),
            };
        }

        // ---------------------------------------------------------------- la cuenta pura (las pruebas)
        // el grave (62,5 a 157,5 Hz: k = 4 a 8) frente a la voz (500 a 3 175 Hz: k = 13 a 21), en dB, con lo que un estante le haga a cada tercio
        internal static double Razon(float[] tercios, double[] curvaDb = null)
        {
            double g = 0, v = 0;
            for (int k = 4; k <= 8; k++) g += Math.Pow(10.0, (tercios[k] + (curvaDb != null ? curvaDb[k] : 0.0)) / 10.0);
            for (int k = 13; k <= 21; k++) v += Math.Pow(10.0, (tercios[k] + (curvaDb != null ? curvaDb[k] : 0.0)) / 10.0);
            return 10.0 * Math.Log10(Math.Max(1e-30, g)) - 10.0 * Math.Log10(Math.Max(1e-30, v));
        }
        // cuantos dB (0 a 9) baja el estante de 160 Hz a una cancion con esos tercios para que su grave quede en la meta del grado; sin tercios, 0
        internal static double BajaEstante(float[] tercios, int grado, int tasa)
        {
            if (tercios == null || tercios.Length < RocolaOsMedidaNueva.Bandas) return 0.0;
            double meta = MetaDb[Math.Max(0, Math.Min(2, grado))];
            if (Razon(tercios) <= meta + 0.25) return 0.0;
            double[] curva = new double[RocolaOsMedidaNueva.Bandas];
            double lo = 0.0, hi = BajaMaxDb;
            if (Razon(tercios, Estante(curva, hi, tasa)) > meta) return BajaMaxDb;
            for (int i = 0; i < 18; i++)
            {
                double m = 0.5 * (lo + hi);
                if (Razon(tercios, Estante(curva, m, tasa)) > meta) lo = m; else hi = m;
            }
            return hi;
        }
        private static double[] Estante(double[] curva, double baja, int tasa)
        {
            RocolaOsBq b = RocolaOsBq.EstanteGrave(EstanteHz, -baja, tasa);
            for (int k = 0; k < curva.Length; k++) curva[k] = b.MagDb(RocolaOsMedidaNueva.Hz(k), tasa);
            return curva;
        }

        // LOS BIQUADS de la pieza para esos tercios, en el orden en que van (estante -> nota); ninguno si no hay nada que quitar
        internal static RocolaOsBq[] Biquads(float[] tercios, int tasa, out double baja)
        {
            baja = 0.0;
            bool limpio = Limpio, nota = NotaPuesta;
            if (limpio) baja = BajaEstante(tercios, Grado, tasa);
            RocolaOsBq[] b = new RocolaOsBq[(baja > 0.05 ? 1 : 0) + (nota ? 1 : 0)];
            int n = 0;
            if (baja > 0.05) b[n++] = RocolaOsBq.EstanteGrave(EstanteHz, -baja, tasa);
            if (nota) b[n++] = RocolaOsBq.Campana(NotaHz, NotaDb[Cuanto], NotaQ, tasa);
            return b;
        }
        // lo que le hace la pieza a cada frecuencia (dB); para la ganancia y para la curva dibujada (tercios = null: sin el estante, que es de cada cancion)
        internal static double[] CurvaDb(float[] tercios, int tasa, double[] hz)
        {
            double baja; RocolaOsBq[] b = Biquads(tercios, tasa, out baja);
            double[] r = new double[hz.Length];
            for (int i = 0; i < hz.Length; i++) foreach (RocolaOsBq q in b) r[i] += q.MagDb(hz[i], tasa);
            return r;
        }
        // lo que hay que reservar de pico (dB) para una cancion con esos tercios (0 si no se le quita nada)
        internal static double PicoDb(float[] tercios, int tasa)
        {
            double baja = Limpio ? BajaEstante(tercios, Grado, tasa) : 0.0;
            if (baja > 0.05) return PicoEstanteDb(baja);
            return NotaPuesta ? PicoNotaDb : 0.0;
        }
        // (G5) el pedido de la tecnica 25 en la B sin SUBIR grave: una copia con lo que subian las bandas de 50 y 158 Hz en 0; lo que bajaban, se queda
        // (quitarlo devolvia grave a canciones que el estante no toca). Con «grave limpio» y de noche (desde 10 minutos antes, por los vecinos: la 25 va
        // despues del corte de noche y lo subia hasta 3 dB en las canciones flacas). De dia sin grave limpio, el mismo de siempre.
        internal static bool? ForzarNoche;   // (las pruebas y las herramientas de escucha)
        internal static bool DeNoche { get { return ForzarNoche ?? (Form1.RocolaOsGolpesDeNoche(DateTime.Now, TimeSpan.FromMinutes(10)) || Form1.RocolaOsNocheAhora < 0.999f); } }
        internal static float[] SinGrave(float[] pedido)
        {
            if (pedido == null || pedido.Length < 2) return pedido;
            if (!Limpio && !((pedido[0] > 0f || pedido[1] > 0f) && DeNoche)) return pedido;
            float[] c = (float[])pedido.Clone(); c[0] = Math.Min(0f, c[0]); c[1] = Math.Min(0f, c[1]); return c;
        }
    }

    // LA PIEZA: 0 a 2 biquads en mono (RocolaOsPiezaMonoB ya lee, junta a mono y escribe los dos canales). Fija toda la cancion; sin memoria por bloque.
    internal sealed class RocolaOsGraveLimpio : RocolaOsPiezaMonoB
    {
        private readonly RocolaOsBq[] b;
        private readonly string firma;
        internal readonly double BajaDb;
        internal RocolaOsGraveLimpio(ISampleProvider s, float[] tercios) : base(s)
        {
            firma = RocolaOsGrave.Firma();
            b = RocolaOsGrave.Biquads(tercios, tasa, out BajaDb);
        }
        // null si no hay nada que hacer
        internal static RocolaOsGraveLimpio Crea(ISampleProvider s, float[] tercios)
        {
            if (!RocolaOsGrave.Activo || s.WaveFormat.Channels != 2) return null;
            RocolaOsGraveLimpio p = new RocolaOsGraveLimpio(s, tercios);
            return p.b.Length > 0 ? p : null;   // (una cancion que no trae de mas y sin nota: ni se pone)
        }
        protected override void Proceso(double[] x, int n)
        {
            for (int k = 0; k < b.Length; k++)
            {
                RocolaOsBq q = b[k];
                for (int i = 0; i < n; i++) x[i] = q.Proc(x[i]);
                q.Limpia(); b[k] = q;
            }
        }
        // el disco continuo: con los mismos mandos y la misma baja (los tercios de la anterior, RocolaOs.CadenaNueva.cs), sigue con los estados
        protected override void Hereda(RocolaOsPiezaMonoB a)
        {
            RocolaOsGraveLimpio p = (RocolaOsGraveLimpio)a;
            if (p.tasa != tasa || p.firma != firma || p.b.Length != b.Length) return;
            for (int k = 0; k < b.Length; k++) { b[k].Z1 = p.b[k].Z1; b[k].Z2 = p.b[k].Z2; }
        }
    }

    public partial class Form1
    {
        // el tramo al momento, despues del tono parejo y antes del ecualizador del dueno (RocolaOs.CadenaNueva.cs, solo la B)
        private static ISampleProvider RocolaOsGravePon(ISampleProvider x, RocolaOsReceta r)
        {
            return RocolaOsVivoTramo.Envuelve(x, r, "grave", RocolaOsVivo.HolguraPieza, RocolaOsGrave.Firma, (e, primera) =>
            {
                if (r.Midiendo) return e;
                RocolaOsGraveLimpio p = RocolaOsGraveLimpio.Crea(e, r.GraveTercios);
                if (p == null) return e;
                return primera ? r.Anota(p) : p;
            });
        }
    }
}
