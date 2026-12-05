// ROCOLA OS (cadena de audio nueva; encargo N de sistema-49, 4-12-2026; CADENA_NUEVA_A.md, «La estimacion que aprende»).
// LA ESTIMACION DE UNA CANCION AUN SIN MEDIR dejaba de ser fija: antes usaba el pico de XP + 3 dB, +3 dBTP o, sin nada de XP, -8 LUFS y +3 dBTP
// (-10 dB a ciegas), constantes muy prudentes que dejaban una cancion vieja y suave hasta 7 dB mas baja la primera vez. Ahora se APRENDE de la
// propia biblioteca: con las canciones que tienen A LA VEZ su medida nueva y el dato de XP se saca cuanto se equivoca cada dato de XP, y se usa
// el percentil PRUDENTE (el 90: de cada diez canciones, nueve quedan sin pasar su nivel ni el techo con la estimacion). Sin nada de XP, el
// percentil 10 de las GANANCIAS que llevan las ya medidas (g = min(T - L, C - TP): junta sonoridad y pico en un solo numero y es mas honesto que
// dos percentiles por separado, que al sumarse darian una cancion que no existe). Sin bastantes (30) cada cosa se queda como estaba.
// SIGUE SIENDO UNA GANANCIA FIJA POR CANCION, decidida antes de su primer cuadro: la cuenta se hace UNA vez, en un hilo de fondo, y se rehace solo
// cuando cambia lo medido; la que ya suena no se entera. Todo es puro (Calcula) salvo reunir los pares, que mira las tablas de XP en el hilo de fondo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    // lo aprendido de una cadena: lo que mide cada dato de XP frente a la medida nueva y la ganancia prudente de una cancion sin nada
    internal sealed class RocolaOsAprendida
    {
        internal const int Minimo = 30;                 // parejas (o medidas) necesarias para fiarse de cada cuenta
        internal const double Percentil = 0.90, PercentilGan = 0.10;
        internal char Cadena; internal int Version; internal double T, C;
        internal int NInteg, NPico, NRms, NAbs, NGan;
        internal double DlInteg, DtpPico, DlRms, TpAbs, GNada;
        // una cancion medida con sus datos de XP (NaN: no los tiene)
        internal struct Par { internal double L, Tp, Lkfs, PicoXp, LRms; }

        internal static double Pct(List<double> v, double p)
        {
            if (v == null || v.Count == 0) return double.NaN;
            v.Sort();
            return v[Math.Max(0, Math.Min(v.Count - 1, (int)Math.Ceiling(p * v.Count) - 1))];
        }
        private static double Acota(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
        private static bool Fin(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
        // LA CUENTA (pura): de las medidas y sus datos de XP
        internal static RocolaOsAprendida Calcula(List<Par> pares, double t, double c, char cadena, int version)
        {
            RocolaOsAprendida k = new RocolaOsAprendida { Cadena = cadena, Version = version, T = t, C = c };
            List<double> dli = new List<double>(), dtp = new List<double>(), dlr = new List<double>(), tpa = new List<double>(), gan = new List<double>();
            foreach (Par p in pares)
            {
                if (!Fin(p.L) || !Fin(p.Tp)) continue;
                tpa.Add(p.Tp);
                gan.Add(Math.Min(t - p.L, c - p.Tp));
                if (Fin(p.Lkfs)) { dli.Add(p.L - p.Lkfs); if (Fin(p.PicoXp)) dtp.Add(p.Tp - p.PicoXp); }
                if (Fin(p.LRms)) dlr.Add(p.L - p.LRms);
            }
            k.NInteg = dli.Count; k.NPico = dtp.Count; k.NRms = dlr.Count; k.NAbs = tpa.Count; k.NGan = gan.Count;
            // (cotas de cordura: si un dato de XP fuera basura, la estimacion no se va a otro mundo)
            k.DlInteg = k.NInteg >= Minimo ? Acota(Pct(dli, Percentil), -3, 6) : 0;
            k.DtpPico = k.NPico >= Minimo ? Acota(Pct(dtp, Percentil), -3, 6) : Form1.RocolaOsEstimaPicoDb;
            k.DlRms = k.NRms >= Minimo ? Acota(Pct(dlr, Percentil), -6, 6) : 0;
            k.TpAbs = k.NAbs >= Minimo ? Acota(Pct(tpa, Percentil), -6, 6) : Form1.RocolaOsEstimaPicoDb;
            k.GNada = k.NGan >= Minimo ? Acota(Pct(gan, PercentilGan), -20, 6) : double.NaN;
            return k;
        }
        // LA PRUEBA pone una a mano (no depende de la biblioteca ni de las tablas de XP)
        internal static RocolaOsAprendida ParaPrueba;
    }

    public partial class Form1
    {
        private static readonly RocolaOsAprendida[] rocolaOsAprendidas = new RocolaOsAprendida[2];
        private static readonly long[] rocolaOsAprendidaCuando = new long[2];
        private static int rocolaOsAprendidaCalculando;
        private static int RocolaOsIdxCadena(char c) { return c == 'B' ? 1 : 0; }

        // LO APRENDIDO de esa cadena (null mientras no hay una hecha: la estimacion de siempre). Se rehace de fondo si cambio lo medido (como mucho
        // cada 5 s: el repaso suma canciones sin parar) o el nivel y el techo; la que hay se sigue usando mientras tanto.
        private RocolaOsAprendida RocolaOsAprendidaDe(char cadena)
        {
            if (RocolaOsAprendida.ParaPrueba != null) return RocolaOsAprendida.ParaPrueba.Cadena == cadena ? RocolaOsAprendida.ParaPrueba : null;
            int i = RocolaOsIdxCadena(cadena);
            RocolaOsAprendida k = rocolaOsAprendidas[i];
            int v = Volatile.Read(ref RocolaOsMedidaTabla.Version);
            double t = RocolaOsCadenasNuevas.T, c = RocolaOsCadenasNuevas.C;
            bool vieja = k == null || k.Version != v || k.T != t || k.C != c;
            long ahora = Environment.TickCount64;
            if (vieja && RocolaOsMedidaTabla.Cargada && ahora - Interlocked.Read(ref rocolaOsAprendidaCuando[i]) > (k != null && k.T == t && k.C == c ? 5000 : 300)
                && Interlocked.CompareExchange(ref rocolaOsAprendidaCalculando, 1, 0) == 0)
            {
                Interlocked.Exchange(ref rocolaOsAprendidaCuando[i], ahora);
                RocolaOs.Hilo("cadena-nueva-estima", delegate
                {
                    try { rocolaOsAprendidas[i] = RocolaOsAprendidaCalcula(cadena, t, c, v); }
                    catch (Exception ex)
                    {
                        // (revision 51, A6) si el calculo truena siempre no se relanza cada 300 ms ni apunta la falla cada vez: un minuto de espera
                        Interlocked.Exchange(ref rocolaOsAprendidaCuando[i], Environment.TickCount64 + 60000);
                        RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "aprender la estimacion de las canciones sin medir", ex);
                    }
                    finally { Volatile.Write(ref rocolaOsAprendidaCalculando, 0); }
                });
            }
            return k;
        }
        // el latido de cada segundo: pide lo aprendido (sin costo si esta al dia) para que ya este hecho cuando se pida una cancion sin medir
        private void RocolaOsLatidoAprendida()
        {
            if (!RocolaOsMedidaTabla.Cargada) return;
            RocolaOsAprendidaDe('A');
            if (localAuto) RocolaOsAprendidaDe('B');
        }
        // (en el hilo de fondo) reune cada cancion tuya medida con lo que XP sabia de ella
        private RocolaOsAprendida RocolaOsAprendidaCalcula(char cadena, double t, double c, int version)
        {
            List<RocolaOsAprendida.Par> pares = new List<RocolaOsAprendida.Par>();
            Dictionary<string, float> lc = loudCache;
            foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.Tuyas(cadena))
            {
                if (m.Muda || double.IsInfinity(m.Lufs) || m.Lufs < -70) continue;
                RocolaOsAprendida.Par p = new RocolaOsAprendida.Par { L = m.Lufs, Tp = m.TpDb, Lkfs = double.NaN, PicoXp = double.NaN, LRms = double.NaN };
                SonoridadIntegrada s = new SonoridadIntegrada(); bool hay;
                lock (integCerrojo) hay = integCache != null && integCache.TryGetValue(m.Ruta, out s);
                if (hay && s.Valida && !s.Muda && !float.IsNaN(s.Lkfs)) { p.Lkfs = s.Lkfs; if (s.ConPicos) p.PicoXp = s.PicoDb; }
                float rms;
                if (lc != null && lc.TryGetValue(m.Ruta, out rms) && rms > 1e-5f) p.LRms = 2.32 + 20.0 * Math.Log10(rms);
                pares.Add(p);
            }
            return RocolaOsAprendida.Calcula(pares, t, c, cadena, version);
        }

        // (revision del orquestador, 4-12-2026) si lo aprendido da LAS DOS cosas (sonoridad y pico) para ese tipo de dato: solo entonces lo de la B
        // puede saltarse lo que ParaB le suma (lo que la B le hace a una media). 'i' con pico: la integrada y el pico; 'i' sin pico y 'r': la
        // sonoridad (el pico de lo medido, NAbs, siempre tiene al menos las mismas); 'n': la ganancia del mismo nivel y techo.
        internal static bool RocolaOsAprendidaEntera(RocolaOsAprendida k, char tipo, bool conPico, double t, double c)
        {
            if (k == null) return false;
            int min = RocolaOsAprendida.Minimo;
            if (tipo == 'i') return k.NInteg >= min && (conPico ? k.NPico >= min : k.NAbs >= min);
            if (tipo == 'r') return k.NRms >= min && k.NAbs >= min;
            return !double.IsNaN(k.GNada) && k.T == t && k.C == c;
        }

        // LA ESTIMACION APRENDIDA, pura: de un dato de XP (o de nada) a (l, tp) y lo que se dice. 'tipo': 'i' la integrada de XP (pico NaN si no
        // trae), 'r' el K-RMS, 'n' nada. k null o con pocas parejas: lo de siempre.
        internal static void RocolaOsEstimaConAprendida(RocolaOsAprendida k, char tipo, double dato, double picoXp, double t, double c, out double l, out double tp, out string como, out bool aprendida)
        {
            aprendida = false;
            int min = RocolaOsAprendida.Minimo;
            if (tipo == 'i')
            {
                bool conPico = !double.IsNaN(picoXp);
                l = dato; tp = conPico ? picoXp + RocolaOsEstimaPicoDb : RocolaOsEstimaPicoDb;
                como = "la integrada de XP " + RocolaOsD1(dato) + " LKFS y " + (conPico ? "su pico " + RocolaOsD1(picoXp) + " + 3 dB" : "+3 dBTP supuestos");
                if (k == null) return;
                string aprox = "";
                if (k.NInteg >= min) { l = dato + k.DlInteg; aprox += "; sonoridad " + RocolaOsD1(k.DlInteg) + " LU, percentil 90 de " + k.NInteg; aprendida = true; }
                if (conPico && k.NPico >= min) { tp = picoXp + k.DtpPico; aprox += "; pico +" + RocolaOsD1(k.DtpPico) + " dB, percentil 90 de " + k.NPico; aprendida = true; }
                else if (!conPico && k.NAbs >= min) { tp = k.TpAbs; aprox += "; pico " + RocolaOsD1(k.TpAbs) + " dBTP, percentil 90 de " + k.NAbs; aprendida = true; }
                if (aprendida) como = "la integrada de XP " + RocolaOsD1(dato) + " LKFS" + (conPico ? " y su pico " + RocolaOsD1(picoXp) : "") + " (aprendido de la biblioteca" + aprox + ")";
                return;
            }
            if (tipo == 'r')
            {
                l = dato; tp = RocolaOsEstimaPicoDb;
                como = "la estimacion K-RMS de XP " + RocolaOsD1(dato) + " LKFS y +3 dBTP supuestos";
                if (k == null) return;
                string aprox = "";
                if (k.NRms >= min) { l = dato + k.DlRms; aprox += "; sonoridad " + RocolaOsD1(k.DlRms) + " LU, percentil 90 de " + k.NRms; aprendida = true; }
                if (k.NAbs >= min) { tp = k.TpAbs; aprox += "; pico " + RocolaOsD1(k.TpAbs) + " dBTP, percentil 90 de " + k.NAbs; aprendida = true; }
                if (aprendida) como = "la estimacion K-RMS de XP " + RocolaOsD1(dato) + " LKFS (aprendido de la biblioteca" + aprox + ")";
                return;
            }
            l = -8.0; tp = RocolaOsEstimaPicoDb; como = "nada de XP: -8 LUFS y +3 dBTP supuestos";
            if (k == null || double.IsNaN(k.GNada) || k.T != t || k.C != c) return;
            // sin nada: la ganancia prudente (el percentil 10 de las ganancias de las ya medidas); l y tp dan justo esa ganancia (antes de lo que vaya despues)
            l = t - k.GNada; tp = c - k.GNada; aprendida = true;
            como = "aprendido de " + k.NGan + " medidas (percentil 10 de sus ganancias): " + RocolaOsD1(k.GNada) + " dB";
        }
    }
}
