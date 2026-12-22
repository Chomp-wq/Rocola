// LA PRUEBA DE LO TIPICO DE LA BIBLIOTECA (la 55, SONIDO2): `ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-picos-tipico [medidas]` (118 000 de fabrica).
// Arma medidas INVENTADAS (con repetidos, ceros, -0, NaN, tamanos pares e impares y algunas sin espectro o sin sondas) y compara, bit a bit, la mediana de cada tercio
// y de cada sonda que sacaba el codigo de ANTES (copiado aqui: 40 listas, ordenadas) con la de ahora (seleccion sobre arreglos reusados); y mide el tiempo y la memoria pedida.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void RocolaOsRegistraPruebaPicosTipico() { RocolaOsOrdenes.ConHilos("--prueba-picos-tipico", RocolaOsPruebaPicosTipico); }

        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void RocolaOsRegistraPruebaHuecoGc() { RocolaOsOrdenes.Si("--prueba-hueco-gc", delegate (string[] a) { Console.WriteLine("HUECO " + SalidaNueva.HuecoGcParaPrueba()); Console.WriteLine("VIVO " + RocolaOsMemoria.RenglonesParaPrueba()); return 0; }); }

        private static int ptBien, ptMal;
        private static void PtEs(bool ok, string que, string dato = "") { if (ok) ptBien++; else ptMal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }

        private static void TipicoAntes(IEnumerable<RocolaOsMedidaNueva> todas, out float[] tercios, out float[] picos)
        {
            List<float>[] lt = new List<float>[RocolaOsMedidaNueva.Bandas], lp = new List<float>[EcualizadorDueno.Bandas];
            for (int b = 0; b < lt.Length; b++) lt[b] = new List<float>();
            for (int b = 0; b < lp.Length; b++) lp[b] = new List<float>();
            foreach (RocolaOsMedidaNueva m in todas)
            {
                if (m.Tercios != null && m.Tercios.Length == lt.Length) for (int b = 0; b < lt.Length; b++) lt[b].Add(m.Tercios[b]);
                if (m.PicosEq != null && m.PicosEq.Length == lp.Length && m.TpDb > -150) for (int b = 0; b < lp.Length; b++) lp[b].Add((float)(m.PicosEq[b] - m.TpDb));
            }
            tercios = MedianaAntes(lt); picos = MedianaAntes(lp);
        }
        private static float[] MedianaAntes(List<float>[] l)
        {
            if (l[0].Count < RocolaOsPicosEq.TipicoMinimo) return null;
            float[] r = new float[l.Length];
            for (int b = 0; b < l.Length; b++) { List<float> x = l[b]; x.Sort(); int n = x.Count; r[b] = n % 2 == 1 ? x[n / 2] : 0.5f * (x[n / 2 - 1] + x[n / 2]); }
            return r;
        }
        private static bool MismosBits(float[] a, float[] b)
        {
            if (a == null || b == null) return a == b;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (BitConverter.SingleToInt32Bits(a[i]) != BitConverter.SingleToInt32Bits(b[i])) return false;
            return true;
        }
        private static List<RocolaOsMedidaNueva> TipicoMedidas(int n, int semilla, bool raras)
        {
            Random r = new Random(semilla);
            List<RocolaOsMedidaNueva> l = new List<RocolaOsMedidaNueva>(n);
            for (int i = 0; i < n; i++)
            {
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva { Ruta = "/musica/" + i + ".mp3", TpDb = -r.NextDouble() * 6.0 };
                int q = r.Next(100);
                if (q >= 6)
                {
                    m.Tercios = new float[RocolaOsMedidaNueva.Bandas];
                    for (int b = 0; b < m.Tercios.Length; b++) m.Tercios[b] = (float)(-30.0 + r.NextDouble() * 25.0 - b * 0.4);
                    if (r.Next(5) == 0) for (int b = 0; b < m.Tercios.Length; b++) m.Tercios[b] = (float)Math.Round(m.Tercios[b]);   // (muchos repetidos)
                }
                if (q >= 12 && q < 94)
                {
                    m.PicosEq = new float[EcualizadorDueno.Bandas];
                    for (int b = 0; b < m.PicosEq.Length; b++) m.PicosEq[b] = (float)(m.TpDb - 1.0 - r.NextDouble() * 20.0);
                    if (r.Next(7) == 0) m.TpDb = -200.0;   // (sin pico real: no entra)
                }
                if (raras && i % 997 == 0 && m.Tercios != null) { m.Tercios[3] = 0f; m.Tercios[4] = -0f; m.Tercios[5] = float.NaN; }
                if (raras && i % 1009 == 0 && m.PicosEq != null) { m.PicosEq[2] = (float)m.TpDb; m.PicosEq[3] = (float)m.TpDb; }
                l.Add(m);
            }
            return l;
        }
        // una tabla que tarda (como la de verdad en el A4 con la biblioteca entera)
        private static IEnumerable<RocolaOsMedidaNueva> Lenta(List<RocolaOsMedidaNueva> l, int ms) { System.Threading.Thread.Sleep(ms); foreach (RocolaOsMedidaNueva m in l) yield return m; }
        private static double PtTipico(object est, IEnumerable<RocolaOsMedidaNueva> todas, int v, long ahora, out float[] t, out float[] p)
        {
            long c0 = Stopwatch.GetTimestamp();
            RocolaOsPicosEq.TipicoDe(est, todas, v, ahora, true, out t, out p);
            return (Stopwatch.GetTimestamp() - c0) * 1000.0 / Stopwatch.Frequency;
        }
        private static void PtTipicoDeFondo()
        {
            List<RocolaOsMedidaNueva> a = TipicoMedidas(501, 7, false), b = TipicoMedidas(777, 8, false);
            object est = RocolaOsPicosEq.NuevoEstadoParaPrueba(), ref_ = RocolaOsPicosEq.NuevoEstadoParaPrueba();
            float[] ta, pa, tb, pb, t, p;
            RocolaOsPicosEq.Calcula(a, ref_, out ta, out pa); RocolaOsPicosEq.Calcula(b, ref_, out tb, out pb);
            PtTipico(est, a, 1, 100000, out t, out p);
            PtEs(MismosBits(t, ta) && MismosBits(p, pa), "tipico: la primera vez se calcula al momento");
            double ms = PtTipico(est, Lenta(b, 800), 2, 131000, out t, out p);
            PtEs(ms < 300 && MismosBits(t, ta) && MismosBits(p, pa), "tipico: con la tabla cambiada vuelve al momento con la cuenta de antes", ms.ToString("0", CultureInfo.InvariantCulture) + " ms");
            ms = PtTipico(est, Lenta(b, 800), 3, 170000, out t, out p);
            PtEs(ms < 300 && RocolaOsPicosEq.CalculandoParaPrueba(est), "tipico: mientras se calcula no se lanza otra ni se espera");
            for (int i = 0; i < 200 && RocolaOsPicosEq.CalculandoParaPrueba(est); i++) System.Threading.Thread.Sleep(50);
            PtTipico(est, a, 2, 171000, out t, out p);
            PtEs(MismosBits(t, tb) && MismosBits(p, pb), "tipico: al acabar el hilo de fondo sale la cuenta nueva, igual bit a bit");

            // la diferencia entre la B y la A, lo mismo: la primera al momento; despues la de antes mientras se cuenta la nueva
            for (int i = 0; i < 6; i++) PtPar(i, -2.0);
            double dl, dtp; int n = RocolaOsDiferenciaB(out dl, out dtp);
            PtEs(n == 6 && Math.Abs(dl + 2.0) < 1e-9, "parejas A y B: la primera vez se cuentan al momento", "n=" + n);
            for (int i = 6; i < 20; i++) PtPar(i, -3.0);
            int n1 = RocolaOsDiferenciaB(out dl, out dtp);
            for (int i = 0; i < 200 && RocolaOsDiferenciaB(out dl, out dtp) != 20; i++) System.Threading.Thread.Sleep(20);
            n = RocolaOsDiferenciaB(out dl, out dtp);
            PtEs(n1 == 6 && n == 20 && Math.Abs(dl + 3.0) < 1e-9, "parejas A y B: la de antes mientras se cuenta y despues la nueva", "primero " + n1 + ", luego " + n);
        }
        private static void PtPar(int i, double dif)
        {
            string ruta = "/no/existe/par" + i + ".mp3";
            RocolaOsMedidaNueva x = new RocolaOsMedidaNueva { Ruta = ruta, Cadena = 'A', Largo = 1000 + i, Escrita = 7, Lufs = -12.0 - i, TpDb = -1.0 };
            RocolaOsMedidaNueva y = new RocolaOsMedidaNueva { Ruta = ruta, Cadena = 'B', Largo = 1000 + i, Escrita = 7, Lufs = x.Lufs + dif, TpDb = -0.5 };
            RocolaOsMedidaTabla.Pon(x); RocolaOsMedidaTabla.Pon(y);
        }
        private static int RocolaOsPruebaPicosTipico(string[] a)
        {
            ptBien = ptMal = 0;
            try
            {
                int N = a.Length > 0 ? int.Parse(a[0], CultureInfo.InvariantCulture) : 118000;
                foreach (int n in new int[] { 0, 2, 3, 4, 5, 10, 11, 1000, 1001, 7777, N })
                    foreach (bool raras in new bool[] { false, true })
                    {
                        List<RocolaOsMedidaNueva> m = TipicoMedidas(n, 1234 + n, raras);
                        float[] t0, p0, t1, p1;
                        TipicoAntes(m, out t0, out p0);
                        RocolaOsPicosEq.Calcula(m, null, out t1, out p1);
                        PtEs(MismosBits(t0, t1) && MismosBits(p0, p1), "n=" + n + (raras ? " con ceros, -0 y NaN" : ""), t0 == null ? "sin medidas suficientes" : "tercios y picos iguales bit a bit");
                    }
                PtTipicoDeFondo();
                // el tiempo y la memoria: la misma tanda de N medidas, antes y despues (la de ahora, 3 veces con los mismos arreglos: la primera los reserva)
                List<RocolaOsMedidaNueva> g = TipicoMedidas(N, 99, false);
                object est = RocolaOsPicosEq.NuevoEstadoParaPrueba();
                for (int v = 0; v < 3; v++)
                {
                    float[] t, p;
                    GC.Collect(); long b0 = GC.GetAllocatedBytesForCurrentThread(); long c0 = Stopwatch.GetTimestamp();
                    TipicoAntes(g, out t, out p);
                    double msA = (Stopwatch.GetTimestamp() - c0) * 1000.0 / Stopwatch.Frequency; long kbA = (GC.GetAllocatedBytesForCurrentThread() - b0) >> 10;
                    b0 = GC.GetAllocatedBytesForCurrentThread(); c0 = Stopwatch.GetTimestamp();
                    RocolaOsPicosEq.Calcula(g, est, out t, out p);
                    double msN = (Stopwatch.GetTimestamp() - c0) * 1000.0 / Stopwatch.Frequency; long kbN = (GC.GetAllocatedBytesForCurrentThread() - b0) >> 10;
                    Console.WriteLine("MIDE vuelta " + (v + 1) + " con " + N + " medidas: antes " + msA.ToString("0.0", CultureInfo.InvariantCulture) + " ms y " + kbA + " KB pedidos; ahora " + msN.ToString("0.0", CultureInfo.InvariantCulture) + " ms y " + kbN + " KB pedidos");
                }
            }
            catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
            Console.WriteLine((ptMal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + ptBien + " bien, " + ptMal + " mal");
            return ptMal == 0 ? 0 : 1;
        }
    }
}
