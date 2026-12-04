// OTRO HORARIO DEL MODO NOCHE VIERNES Y SABADO (U2, 2-12-2026; REVISION_MEJORAS_2026-12-02.md §3 numero 6, «Haz todo excepto el 12»). Un bar
// cierra mas tarde el fin de semana: con noche_finde=1, en la NOCHE DEL VIERNES y la NOCHE DEL SABADO la noche empieza a
// noche_finde_desde:noche_finde_desde_min (23:30 de fabrica) y la madrugada a noche_finde_madrugada (las 2 de fabrica). «La noche del viernes»
// va del viernes a mediodia al sabado a mediodia (las horas de despues de medianoche son de la noche que empezo la vispera); igual la del
// sabado, hasta el domingo a mediodia. Las demas noches, lo de siempre (noche_desde= y noche_desde_min, noche_madrugada_desde=). Con
// noche_finde=0 (de fabrica) nada de esto cambia ni un bit.
//   Lo que NO cambia: la bajada de una hora pareja en dB (NocheBajadaMs), el final (noche_hasta=, las 7), los graves, el corte, «Probar», los
//   videos y Spotify: todos preguntan a EsDeNocheAhora/EsMadrugadaAhora (Form1.Sonido.cs), que ya ven el horario del dia que toca por dos
//   enchufes: g235 (EsDeNoche, via RocolaOsNocheEnRango en RocolaOs.Noche2230.cs) y g710 (EsMadrugada, via RocolaOsMadrugadaDesde).
//   El paso de un horario a otro cae a mediodia (de dia con cualquier hora de la ventana: la noche empieza de las 20:00 a la 1:00): no hay escalon;
//   si el dueno puso a mano horas raras en el archivo (una noche que empieza antes de mediodia), el cambio de «es de noche» a «no lo es» va por el
//   avance de siempre (sube en 20 s, baja en una hora), nunca de golpe (la prueba --prueba-noche-finde lo comprueba).
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    // LA CUENTA PURA: la fecha y la hora y los horarios entran como datos; no mira ni el reloj ni el archivo
    internal static class RocolaOsNocheHorario
    {
        internal const string ClaveFinde = "noche_finde", ClaveDesde = "noche_finde_desde", ClaveDesdeMin = "noche_finde_desde_min", ClaveMadrugada = "noche_finde_madrugada";
        internal const int DesdeFabrica = 23, DesdeMinFabrica = 30, MadrugadaFabrica = 2;

        // ¿el instante es de la noche de un viernes o de un sabado? (de mediodia a mediodia: antes de las 12 cuenta la noche que empezo la vispera)
        internal static bool EsNocheDeFinde(DateTime t)
        {
            DateTime d = t;
            if (t.Hour < 12) { if (t.Date <= DateTime.MinValue.Date) return false; d = t.Date.AddDays(-1); }
            return d.DayOfWeek == DayOfWeek.Friday || d.DayOfWeek == DayOfWeek.Saturday;
        }

        // los minutos desde las 0:00 a los que empieza la noche que toca a 't'
        internal static int DesdeMin(DateTime t, bool finde, int hora, int min, int horaFinde, int minFinde)
        { return finde && EsNocheDeFinde(t) ? horaFinde * 60 + minFinde : hora * 60 + min; }

        // la hora a la que empieza la madrugada de la noche que toca a 't'
        internal static int MadrugadaHora(DateTime t, bool finde, int normal, int deFinde)
        { return finde && EsNocheDeFinde(t) ? deFinde : normal; }

        // ¿es de noche en 't'? (la misma cuenta de siempre: el rango cruza la medianoche)
        internal static bool EnNoche(DateTime t, bool finde, int hora, int min, int horaFinde, int minFinde, int hastaHora)
        {
            int a = DesdeMin(t, finde, hora, min, horaFinde, minFinde), b = hastaHora * 60, h = t.Hour * 60 + t.Minute;
            if (a == b) return false;
            if (a < b) return h >= a && h < b;
            return h >= a || h < b;   // cruza la medianoche
        }

        // ¿es madrugada en 't'? (dentro de la noche, de la hora de la madrugada a la hora en que acaba la noche; como EsMadrugada de XP)
        internal static bool EnMadrugada(DateTime t, bool finde, int hora, int min, int horaFinde, int minFinde, int hastaHora, int madNormal, int madFinde)
        {
            if (!EnNoche(t, finde, hora, min, horaFinde, minFinde, hastaHora)) return false;
            int a = MadrugadaHora(t, finde, madNormal, madFinde), h = t.Hour;
            if (a == hastaHora) return false;
            if (a < hastaHora) return h >= a && h < hastaHora;
            return h >= a || h < hastaHora;
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraNocheHorarios()
        {
            // las claves del otro horario (la ventana unica las pone en Sonido; la orden «ajuste» del buzon tambien). Se releen cada minuto o ya al tocarlas la ventana
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "noche-horarios", Que = "el otro horario del modo noche las noches de viernes y sabado (noche_finde=1)", DeFabrica = true, Siempre = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(RocolaOsNocheHorario.ClaveFinde, false, true, "otro horario del modo noche las noches de viernes y sabado (1) o el mismo todos los dias (0)"),
                    RocolaOsClave.Entero(RocolaOsNocheHorario.ClaveDesde, RocolaOsNocheHorario.DesdeFabrica, 0, 23, true, "la hora a la que empieza la noche de viernes y sabado (con noche_finde=1)"),
                    RocolaOsClave.Entero(RocolaOsNocheHorario.ClaveDesdeMin, RocolaOsNocheHorario.DesdeMinFabrica, 0, 59, true, "los minutos a los que empieza la noche de viernes y sabado (0 o 30 los pone la ventana)"),
                    RocolaOsClave.Entero(RocolaOsNocheHorario.ClaveMadrugada, RocolaOsNocheHorario.MadrugadaFabrica, 0, 23, true, "la hora desde la que es madrugada en viernes y sabado (de las 22 a las 6)"),
                },
                AlCambiar = delegate (Form1 f, string clave) { RocolaOsNocheCfgOlvida(); f.nocheMirada = 0; },   // la orden «ajuste» del buzon: vale ya, sin esperar el minuto
            });
            RocolaOsOrdenes.Si("--prueba-noche-finde", RocolaOsNocheFindePrueba.Corre);
        }

        // la ventana (y la prueba) piden que se vuelva a leer el horario ya, sin esperar el minuto
        internal static void RocolaOsNocheCfgOlvida() { rocolaOsNocheMin = -1; }

        // lo que dice rocola_os.txt (se relee cada minuto, o ya si la ventana lo cambia: rocolaOsNocheMin = -1)
        private static bool rocolaOsNocheFinde;
        private static int rocolaOsNocheFindeDesde = RocolaOsNocheHorario.DesdeFabrica, rocolaOsNocheFindeMin = RocolaOsNocheHorario.DesdeMinFabrica, rocolaOsNocheFindeMad = RocolaOsNocheHorario.MadrugadaFabrica;

        private static int RocolaOsNocheEntero(string clave, int fabrica, int min, int max)
        {
            int x;
            try { string v = RocolaOs.Ajuste(clave); if (v != null && int.TryParse(v.Trim(), out x) && x >= min && x <= max) return x; } catch { }
            return fabrica;
        }

        // el horario de fin de semana al dia (junto al de los minutos de la noche: RocolaOsNocheAlDia, RocolaOs.Noche2230.cs)
        private static void RocolaOsNocheFindeRelee()
        {
            bool f = false;
            try { f = RocolaOs.Ajuste(RocolaOsNocheHorario.ClaveFinde) == "1"; } catch { }
            rocolaOsNocheFinde = f;
            rocolaOsNocheFindeDesde = RocolaOsNocheEntero(RocolaOsNocheHorario.ClaveDesde, RocolaOsNocheHorario.DesdeFabrica, 0, 23);
            rocolaOsNocheFindeMin = RocolaOsNocheEntero(RocolaOsNocheHorario.ClaveDesdeMin, RocolaOsNocheHorario.DesdeMinFabrica, 0, 59);
            int m = RocolaOsNocheEntero(RocolaOsNocheHorario.ClaveMadrugada, RocolaOsNocheHorario.MadrugadaFabrica, 0, 23);
            if (!(m >= 22 || m <= 6)) m = RocolaOsNocheHorario.MadrugadaFabrica;   // (de las 22 a las 6, como la madrugada de siempre)
            rocolaOsNocheFindeMad = m;
        }

        // g710 (EsMadrugada en Codigo/Form1.Sonido.cs): la hora desde la que es madrugada en 't'; la de siempre ('normal') salvo en una noche
        // de viernes o sabado con el otro horario encendido. Sin Rocola OS, 'normal': XP tal cual.
        internal static int RocolaOsMadrugadaDesde(DateTime t, int normal)
        {
            if (!RocolaOs.Activo) return normal;
            RocolaOsNocheAlDia();
            return RocolaOsNocheHorario.MadrugadaHora(t, rocolaOsNocheFinde, normal, rocolaOsNocheFindeMad);
        }
    }
}
