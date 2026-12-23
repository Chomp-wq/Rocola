// ROCOLA OS (cadena de audio nueva; P8 del dueno del 28-11-2026, «el techo y el nivel se mueven juntos»; CADENA_NUEVA_salida.md, «El techo
// y el nivel juntos»). Con la cadena nueva cada cancion va a g = min(T - L', C - TP'): si el convertidor obliga a bajar el techo C y el nivel T
// se queda, casi ninguna cancion cabria (todas quedarian mas bajas, cada una distinto) y el volumen dejaria de ser parejo. Asi que CUANDO EL
// TECHO CAMBIA (a mano en la hoja Cadena o con «Guardar el techo» de la medida del convertidor) EL NIVEL SE PONE CON EL:
//   T = C - PLR95 (redondeado hacia abajo, como mucho -18 LUFS: con un convertidor limpio, el SU-1, siguen T = -18 y C = -1)
// con PLR95 = el percentil 95 de lo que cada cancion de la biblioteca tiene entre su pico real y su sonoridad (TP' - L', de lo medido en
// rocola_medida_nueva.txt con lo que les hace el ecualizador del dueno, como la ganancia, RocolaOsDespuesCon; con menos de 20 medidas, 17 dB, lo tipico). El dueno
// puede mover el nivel despues a mano. Y la hoja dice siempre, con el techo y el nivel de ahora, cuantas caben y cuanto mas bajas quedan las
// demas. Solo cuentas: nada de aqui toca la cancion que suena (la ganancia es fija toda la cancion; vale desde la siguiente).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsTechoNivel
    {
        internal const double PlrTipico = 17.0, TFabrica = -18.0, TMin = -30.0;
        internal const int MinimoMedidas = 20;
        internal sealed class Cuenta
        {
            internal int N;                  // canciones medidas
            internal double Plr95 = PlrTipico; internal bool Tipico = true;
            internal double T, C;
            internal double CabePct = double.NaN; internal int NoCaben; internal double HastaDb, MedianaDb;
            internal char Cadena;
            internal double GolpesDb;        // (la 59) lo que «Golpes sueltos» le da a cada cancion de dia en el modo billar (0: apagada o sin billar)
        }
        // EL NIVEL PARA UN TECHO
        internal static int Propone(double c, double plr95) { return (int)Math.Max(TMin, Math.Min(TFabrica, Math.Floor(c - plr95 + 1e-6))); }
        // EL NIVEL QUE SE PROPONE PARA ESA CUENTA (la usan todos): contando lo que «Golpes sueltos» deja pasar (k.GolpesDb); con lo tipico, como siempre
        internal static int Propone(Cuenta k) { return Propone(k.C, k.Plr95 - (k.Tipico ? 0.0 : k.GolpesDb)); }
        // LA CUENTA (pura): de cada cancion L' y TP' (lo medido mas lo que le hace lo que va despues)
        // 'golpes': lo que «Golpes sueltos» deja pasar del techo (RocolaOsGolpes.MaxDb): cambia cuantas caben y el nivel que se propone; el PLR, no
        internal static Cuenta Calcula(List<double[]> lp, double t, double c, char cadena, double golpes = 0.0)
        {
            Cuenta k = new Cuenta { T = t, C = c, Cadena = cadena, N = lp.Count, GolpesDb = golpes };
            if (lp.Count >= MinimoMedidas)
            {
                List<double> plr = new List<double>(lp.Count);
                foreach (double[] x in lp) plr.Add(x[1] - x[0]);
                plr.Sort();
                k.Plr95 = plr[Math.Max(0, (int)Math.Ceiling(0.95 * plr.Count) - 1)]; k.Tipico = false;
            }
            if (lp.Count == 0) return k;
            List<double> bajas = new List<double>();
            int caben = 0;
            foreach (double[] x in lp)
            {
                double paraT = t - x[0];
                double g = Math.Max(RocolaOsCadenasNuevas.GananciaMinDb, Math.Min(RocolaOsCadenasNuevas.GananciaMaxDb, Math.Min(paraT, c + golpes - x[1])));
                double baja = paraT - g;
                if (baja <= 0.05) caben++; else bajas.Add(baja);
            }
            k.CabePct = 100.0 * caben / lp.Count; k.NoCaben = bajas.Count;
            if (bajas.Count > 0) { bajas.Sort(); k.HastaDb = bajas[bajas.Count - 1]; k.MedianaDb = bajas[bajas.Count / 2]; }
            return k;
        }
        // ---------- LO QUE DICE LA HOJA «LA BIBLIOTECA» (1-12-2026, paquete S2): cuantas canciones suenan a su volumen, cuanto mas bajas quedan las que no
        // caben y, si otro nivel emparejaria a casi todas, cual. Puro sobre la cuenta: la prueba lo mira con tablas inventadas.
        internal static Cuenta CuentaDePrueba;   // (solo pruebas: --prueba-salida-nueva techo y --prueba-unica la ponen para no depender de la biblioteca)
        internal static string Miles(int n) { return n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' '); }
        internal static string Menos(int v) { return v < 0 ? "−" + (-v).ToString(CultureInfo.InvariantCulture) : v.ToString(CultureInfo.InvariantCulture); }
        internal static string TextoCuantasCaben(Cuenta k)
        {
            if (k == null) return "Contando…";
            if (k.N < MinimoMedidas) return "Aún no hay bastantes canciones medidas para saberlo.";
            string a = k.NoCaben == 0 ? "Todas suenan a su volumen." : "El " + (int)Math.Min(99, Math.Round(k.CabePct)) + " % suena a su volumen.";
            string noche = k.GolpesDb > 0 ? "\nEso es de día, con «Golpes sueltos»; de noche no actúa." : "";
            if (k.NoCaben == 0) return a + noche;
            string b = k.NoCaben == 1
                ? "La otra queda " + SalidaNuevaMide.D1(k.HastaDb) + " dB más baja."
                : "Las otras " + Miles(k.NoCaben) + " quedan hasta " + SalidaNuevaMide.D1(k.HastaDb) + " dB más bajas (la mitad, menos de " + SalidaNuevaMide.D1(k.MedianaDb) + ").";
            return a + "\n" + b + noche;
        }
        // ¿EMPAREJARIA OTRO NIVEL? Solo con 20 medidas o mas y si el nivel con el que cabe el 95 % es MAS BAJO que el de ahora (nunca propone mas alto)
        internal static bool OtroNivel(Cuenta k, double tAhora, out int nivel)
        {
            nivel = (int)tAhora;
            if (k == null || k.Tipico || k.N < MinimoMedidas) return false;
            int p = Propone(k);
            if (p >= tAhora) return false;
            nivel = p; return true;
        }
        internal static string TextoOtroNivel(int nivel, double tAhora)
        { return "Para que casi todas suenen igual de fuerte, el nivel tendría que ser " + Menos(nivel) + " (ahora " + Menos((int)tAhora) + ")."; }

        internal static string Texto(Cuenta k)
        {
            if (k == null) return "Contando tus canciones medidas...";
            string tt = SalidaNuevaMide.D(k.T).Replace(",0", ""), cc = SalidaNuevaMide.D(k.C).Replace(",0", "");
            string s;
            if (k.N == 0) s = "Con techo " + cc + " dBTP y nivel " + tt + " LUFS: aún no hay canciones medidas para contar cuántas caben.";
            else
            {
                s = "Con techo " + cc + " dBTP y nivel " + tt + " LUFS caben el " + k.CabePct.ToString(k.CabePct >= 99.5 && k.CabePct < 100 ? "0.0" : "0", CultureInfo.InvariantCulture).Replace('.', ',')
                    + " % de tus " + k.N + " canciones medidas";
                if (k.NoCaben > 0) s += "; las demás quedan hasta " + SalidaNuevaMide.D1(k.HastaDb) + " dB más bajas (la mitad de ellas, menos de " + SalidaNuevaMide.D1(k.MedianaDb) + ")";
                s += ".";
            }
            int p = Propone(k);
            s += " Para este techo, el nivel " + p.ToString(CultureInfo.InvariantCulture) + " LUFS ("
                + (k.Tipico ? "con lo típico: 17 dB entre el pico y la sonoridad; hay " + k.N + " medidas de " + MinimoMedidas : "el 95 % de tus canciones tiene " + SalidaNuevaMide.D1(k.Plr95) + " dB o menos entre su pico real y su sonoridad" + (k.GolpesDb > 0 ? ", y «Golpes sueltos» cubre " + SalidaNuevaMide.D1(k.GolpesDb) + " de día" : "")) + ").";
            return s;
        }
    }

    public partial class Form1
    {
        // ---------- la cuenta, de fondo y guardada (se rehace si cambia la cadena, T, C, el ecualizador del dueno o lo medido) ----------
        private static volatile RocolaOsTechoNivel.Cuenta rocolaOsTechoCuenta;
        private static string rocolaOsTechoClave = "";
        private static long rocolaOsTechoCuando;
        private static volatile bool rocolaOsTechoContando;
        // L' y TP' de cada cancion medida con esa cadena (el EQ del dueno de esa memoria, como en la ganancia: su curva por el espectro para L' y
        // lo que mas sube para TP'; con agudos_mp3 en la A, medio dB mas de pico; el tono parejo no: es de cada cancion)
        private List<double[]> RocolaOsTechoLp(char cadena) { return RocolaOsTechoLp(cadena, EqDuenoMedios(cadena == 'B'), RocolaOsCadenasNuevas.Agudos); }
        private static List<double[]> RocolaOsTechoLp(char cadena, int[] eq, bool agudos)
        {
            // (lo mismo que la ganancia: RocolaOsDespuesCon, con los picos de las sondas de cada cancion)
            RocolaOsReceta r = new RocolaOsReceta { Cadena = cadena, Tasa = 44100, Agudos = cadena == 'A' && agudos };
            List<double[]> lp = new List<double[]>();
            foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.Tuyas(cadena))
            {
                if (m.Muda) continue;
                double dl, dtp, ot;
                int[] suya = eq;
                if (cadena == 'B' && RocolaOsEqAuto.Puesto)
                {   // (la 59) con el ecualizador automatico, cada cancion con sus barras mas los retoques
                    r.BarrasAuto = RocolaOsEqAuto.Barras(m.Tercios, RocolaOsEqAuto.Meta(false), m.CorteHz);
                    suya = (int[])eq.Clone(); for (int i = 0; i < suya.Length; i++) suya[i] = EcualizadorDueno.Acota(suya[i] + r.BarrasAuto[i]);
                }
                RocolaOsDespuesCon(r, suya, m.Tercios, m.TpDb, m.PicosEq, out dl, out dtp, out ot);
                lp.Add(new double[] { m.Lufs + dl, m.TpCurvaDb + dtp });   // (la 59: sin el margen de las puenteadas, que bajaria el nivel de todo)
            }
            return lp;
        }
        internal static double RocolaOsGolpesCuenta(char cadena) { return cadena == 'B' && RocolaOsGolpes.Puesto ? RocolaOsGolpes.MaxDb : 0.0; }
        internal RocolaOsTechoNivel.Cuenta RocolaOsTechoCuentaAhora()
        {
            if (RocolaOsTechoNivel.CuentaDePrueba != null) return RocolaOsTechoNivel.CuentaDePrueba;
            char cadena = localAuto ? 'B' : 'A';
            double t = RocolaOsCadenasNuevas.T, c = RocolaOsCadenasNuevas.C;
            int[] eq = EqDuenoMedios(cadena == 'B'); bool agudos = RocolaOsCadenasNuevas.Agudos;
            double golpes = RocolaOsGolpesCuenta(cadena);
            string clave = cadena + "|" + t + "|" + c + "|" + string.Join(",", eq) + "|" + RocolaOsMedidaTabla.Cuantas + "|" + agudos + "|" + golpes + "|" + (cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "") + (cadena == 'B' && RocolaOsEqAuto.Puesto ? "|auto" : "");
            RocolaOsTechoNivel.Cuenta k = rocolaOsTechoCuenta;
            long ahora = Environment.TickCount64;
            // (de fondo; si solo cambio lo medido -el repaso va sumando-, como mucho cada 5 s)
            bool soloMedidas = k != null && k.T == t && k.C == c && k.Cadena == cadena;
            if ((k == null || clave != rocolaOsTechoClave) && !rocolaOsTechoContando && ahora - rocolaOsTechoCuando > (soloMedidas ? 5000 : 300))
            {
                rocolaOsTechoContando = true; rocolaOsTechoCuando = ahora;
                RocolaOs.Hilo("cadena-nueva-techo", delegate
                {
                    try { rocolaOsTechoCuenta = RocolaOsTechoNivel.Calcula(RocolaOsTechoLp(cadena, eq, agudos), t, c, cadena, golpes); rocolaOsTechoClave = clave; }
                    catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "contar el techo y el nivel", ex); }
                    finally { rocolaOsTechoContando = false; }
                });
            }
            // (mientras se rehace, la de antes si es de la misma cadena y el mismo techo y nivel: el texto no parpadea)
            return k != null && k.Cadena == cadena && k.T == t && k.C == c && k.GolpesDb == golpes ? k : null;
        }
        // «Poner el nivel en N» de la hoja La biblioteca: guarda nivel_lufs con el que cabe el 95 % (desde la siguiente cancion; el techo no se toca).
        // Devuelve el nivel puesto, o null si no hacia falta o no se pudo guardar.
        internal int? RocolaOsPonNivelPropuesto()
        {
            RocolaOsTechoNivel.Cuenta k = RocolaOsTechoCuentaAhora();
            int n;
            if (!RocolaOsTechoNivel.OtroNivel(k, RocolaOsCadenasNuevas.T, out n)) return null;
            if (!RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, n.ToString(CultureInfo.InvariantCulture))) return null;
            RocolaOsCadenasNuevas.Apunta("Ctrl+F3 (ventana única, La biblioteca): nivel_lufs=" + n + " (con el que cabe el 95 % de las canciones" + (k.GolpesDb > 0 ? " contando «Golpes sueltos»" : "") + ": PLR del 95 % " + k.Plr95.ToString("0.0", CultureInfo.InvariantCulture)
                + " dB con el techo " + (int)k.C + " dBTP, de " + k.N + " medidas)");
            return n;
        }
        internal string RocolaOsTechoTexto() { return RocolaOsTechoNivel.Texto(RocolaOsTechoCuentaAhora()); }

        // PONER EL TECHO Y CON EL EL NIVEL (la hoja Cadena y «Guardar el techo» de la medida). En el hilo de la pantalla: la cuenta de la
        // biblioteca son unos milisegundos (solo el percentil del PLR). Devuelve lo que se dice.
        internal string RocolaOsPonTecho(int c)
        {
            char cadena = localAuto ? 'B' : 'A';
            List<double[]> lp = RocolaOsTechoLp(cadena);
            RocolaOsTechoNivel.Cuenta k = RocolaOsTechoNivel.Calcula(lp, RocolaOsCadenasNuevas.T, c, cadena, RocolaOsGolpesCuenta(cadena));
            int t = RocolaOsTechoNivel.Propone(k);
            string cs = c.ToString(CultureInfo.InvariantCulture), ts = t.ToString(CultureInfo.InvariantCulture);
            bool bien = RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveTecho, cs) && RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, ts);
            string dice = bien ? "Techo " + cs + " dBTP y con él el nivel " + ts + " LUFS (desde la siguiente canción)" : "No se pudo guardar el techo y el nivel";
            RocolaOsCadenasNuevas.Apunta("techo_dbtp=" + cs + " y nivel_lufs=" + ts + " (el nivel con el techo: PLR del 95 % " + k.Plr95.ToString("0.0", CultureInfo.InvariantCulture)
                + " dB" + (k.Tipico ? ", el tipico" : ", de " + k.N + " medidas") + ")");
            rocolaOsTechoCuenta = null;
            return dice;
        }
    }
}
