// rocola-xp --prueba-cuentas-parejas [medidas]: las cuentas de toda la biblioteca, poco a poco (RocolaOs.CuentasParejas.cs), con medidas INVENTADAS (118 000 de fabrica, como el bar):
// salen los mismos numeros bit a bit, el hilo de fondo ocupa poco, y la primera cuenta (la que se espera) sigue yendo de un jalon.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        // corre `que` en un hilo aparte, como el de fondo: lo que tardo, lo que gasto de procesador y la decima de segundo mas cargada (los tres en ms)
        private static ValueTuple<double, double, double> CuentaEnHilo(bool parejo, Action que)
        {
            double pared = 0, cpu = 0, mayor = 0; bool listo = false;
            Thread h = new Thread(() =>
            {
                long w = Stopwatch.GetTimestamp(), c = RocolaOsProcesadorHiloNs();
                if (parejo) RocolaOsCuentasParejas.Empieza();
                que();
                cpu = (RocolaOsProcesadorHiloNs() - c) / 1e6; pared = (Stopwatch.GetTimestamp() - w) * 1000.0 / Stopwatch.Frequency;
                Volatile.Write(ref listo, true);
            });
            // el procesador de todo el proceso, cada decima (aqui no corre nadie mas)
            TimeSpan antes = Process.GetCurrentProcess().TotalProcessorTime; h.IsBackground = true; h.Start();
            while (!Volatile.Read(ref listo)) { Thread.Sleep(100); TimeSpan t = Process.GetCurrentProcess().TotalProcessorTime; mayor = Math.Max(mayor, (t - antes).TotalMilliseconds); antes = t; }
            h.Join();
            return ValueTuple.Create(pared, cpu, mayor);
        }
        internal static int RocolaOsPruebaCuentasParejas(string[] a)
        {
            CultureInfo I = CultureInfo.InvariantCulture; int bien = 0, mal = 0;
            Action<string, bool, string> si = (q, v, d) => { if (v) bien++; else mal++; Console.WriteLine((v ? "BIEN  " : "MAL   ") + q + (v ? "" : "   [" + d + "]")); };
            int n = a.Length > 0 ? int.Parse(a[0], I) : 118000;
            RocolaOsCuentasParejas.PruebaVa = true;
            // 1. lo tipico
            List<RocolaOsMedidaNueva> m = TipicoMedidas(n, 4321, true);
            object est = RocolaOsPicosEq.NuevoEstadoParaPrueba(); float[] t0 = null, p0 = null, t1 = null, p1 = null, t2 = null, p2 = null;
            RocolaOsPicosEq.Calcula(m, est, out t0, out p0);
            var j = CuentaEnHilo(false, () => RocolaOsPicosEq.Calcula(m, est, out t1, out p1));
            var p = CuentaEnHilo(true, () => RocolaOsPicosEq.Calcula(m, est, out t2, out p2));
            Console.WriteLine("      lo tipico de " + n + ": de un jalon " + j.Item1.ToString("0", I) + " ms (la decima mas cargada, " + j.Item3.ToString("0", I) + "); poco a poco " + p.Item1.ToString("0", I) + " ms con " + p.Item2.ToString("0", I) + " de procesador (la mas cargada, " + p.Item3.ToString("0", I) + ")");
            si("lo tipico: los mismos numeros, bit a bit", MismosBits(t0, t1) && MismosBits(t0, t2) && MismosBits(p0, p1) && MismosBits(p0, p2) && t0 != null && p0 != null, "");
            si("lo tipico: poco a poco ocupa menos del 20 % de un nucleo", p.Item2 / p.Item1 < 0.20, (p.Item2 / p.Item1).ToString("0.00", I));
            // 2. por el camino de verdad: la primera de un jalon, la de despues en su hilo y poco a poco, y quien pide no espera
            object e2 = RocolaOsPicosEq.NuevoEstadoParaPrueba(); long d0 = Interlocked.Read(ref RocolaOsCuentasParejas.Descansos);
            PtTipico(e2, m, 1, 100000, out t1, out p1);
            si("la primera cuenta, la que se espera, no descansa", Interlocked.Read(ref RocolaOsCuentasParejas.Descansos) == d0 && MismosBits(t0, t1), "");
            double ms = PtTipico(e2, m, 2, 140000, out t1, out p1);
            si("la de despues no se espera", ms < 50 && RocolaOsPicosEq.CalculandoParaPrueba(e2), ms.ToString("0", I) + " ms");
            for (int i = 0; i < 1200 && RocolaOsPicosEq.CalculandoParaPrueba(e2); i++) Thread.Sleep(50);
            si("y va poco a poco", !RocolaOsPicosEq.CalculandoParaPrueba(e2) && Interlocked.Read(ref RocolaOsCuentasParejas.Descansos) > d0 + 5, (Interlocked.Read(ref RocolaOsCuentasParejas.Descansos) - d0) + " descansos");
            RocolaOsCuentasParejas.PruebaVa = false; d0 = Interlocked.Read(ref RocolaOsCuentasParejas.Descansos);
            PtTipico(e2, m, 3, 180000, out t1, out p1); for (int i = 0; i < 400 && RocolaOsPicosEq.CalculandoParaPrueba(e2); i++) Thread.Sleep(50);
            si("con cuentas_parejas=0, de un jalon", Interlocked.Read(ref RocolaOsCuentasParejas.Descansos) == d0, "");
            RocolaOsCuentasParejas.PruebaVa = true;
            // 3. las parejas A y B, con la tabla llena
            int nPar = Math.Min(n, 20000);
            for (int i = 0; i < nPar; i++)
                foreach (char c in "AB")
                    RocolaOsMedidaTabla.Pon(new RocolaOsMedidaNueva { Ruta = "/no/existe/pareja" + i + ".mp3", Cadena = c, Largo = 1000 + i, Escrita = 7, Lufs = -12.0 - i % 10 - (c == 'B' ? 2.0 + i % 7 * 0.1 : 0), TpDb = c == 'A' ? -1.0 - i % 3 : -0.5 });
            RocolaOsPares a1 = null, a2 = null; var pj = CuentaEnHilo(false, () => a1 = RocolaOsCuentaPares()); var pp = CuentaEnHilo(true, () => a2 = RocolaOsCuentaPares());
            Console.WriteLine("      las parejas A y B de " + nPar + ": de un jalon " + pj.Item1.ToString("0", I) + " ms; poco a poco " + pp.Item1.ToString("0", I) + " ms con " + pp.Item2.ToString("0", I) + " de procesador");
            si("las parejas A y B: lo mismo", a1.N == nPar && a1.N == a2.N && a1.Dl.Equals(a2.Dl) && a1.Dtp.Equals(a2.Dtp), a1.N + " " + a2.N);
            // 4. lo aprendido
            Random r = new Random(5); List<RocolaOsAprendida.Par> l = new List<RocolaOsAprendida.Par>();
            for (int i = 0; i < n; i++) { double x = -20 + r.NextDouble() * 14; l.Add(new RocolaOsAprendida.Par { L = x, Tp = -r.NextDouble() * 6, Lkfs = x - r.NextDouble(), PicoXp = -r.NextDouble() * 6, LRms = x + r.NextDouble() }); }
            RocolaOsAprendida k1 = null, k2 = null; var kj = CuentaEnHilo(false, () => k1 = RocolaOsAprendida.Calcula(l, -18, -1, 'A', 1)); var kp = CuentaEnHilo(true, () => k2 = RocolaOsAprendida.Calcula(l, -18, -1, 'A', 1));
            Console.WriteLine("      lo aprendido de " + n + ": de un jalon " + kj.Item1.ToString("0", I) + " ms; poco a poco " + kp.Item1.ToString("0", I) + " ms con " + kp.Item2.ToString("0", I) + " de procesador");
            si("lo aprendido: los mismos numeros", k1.DlInteg.Equals(k2.DlInteg) && k1.DtpPico.Equals(k2.DtpPico) && k1.DlRms.Equals(k2.DlRms) && k1.TpAbs.Equals(k2.TpAbs) && k1.GNada.Equals(k2.GNada) && k1.NGan == k2.NGan, "");
            si("lo aprendido: la primera, que la espera la primera cancion, sin calma; la de otro nivel tampoco; las demas, con calma", !RocolaOsAprendidaConCalma(null, -18, -1) && !RocolaOsAprendidaConCalma(k1, -26, -1) && !RocolaOsAprendidaConCalma(k1, -18, -8) && RocolaOsAprendidaConCalma(k1, -18, -1), "");
            RocolaOsCuentasParejas.PruebaVa = null;
            Console.WriteLine("--prueba-cuentas-parejas: " + bien + " bien, " + mal + " mal");
            return mal > 0 ? 1 : 0;
        }
    }
}
