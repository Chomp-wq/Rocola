// rocola-xp --prueba-letra-pareja CANCION.mp3: la letra de la siguiente, poco a poco (RocolaOs.LetraPareja.cs). Con el MP3 decodificado de verdad:
// sale lo mismo cifra por cifra, ocupa cerca de lo que se dijo, y con prisa va de un jalon.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLetraParejaPrueba
    {
        internal static int Corre(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool, string> si = (q, v, d) => { if (v) bien++; else mal++; Console.WriteLine((v ? "BIEN  " : "MAL   ") + q + (v ? "" : "   [" + d + "]")); };
            if (a.Length < 1) { Console.Error.WriteLine("uso: --prueba-letra-pareja CANCION.mp3"); return 2; }
            CultureInfo I = CultureInfo.InvariantCulture;
            si("tras 1 ms de trabajo descansa 9; tras nada, nada; nunca mas de 100", RocolaOsCuentasParejas.Descanso(1000) == 9 && RocolaOsCuentasParejas.Descanso(0) == 0 && RocolaOsCuentasParejas.Descanso(1e9) == 100, RocolaOsCuentasParejas.Descanso(1000).ToString(I));
            string[] v = new string[30]; double[] t = new double[30]; for (int i = 0; i < 30; i++) { v[i] = "verso inventado numero " + i; t[i] = 1 + i * 3; }
            bool prisa = false;
            // mide con el paso o sin el: la letra alineada, lo que tardo y lo que ocupo
            Func<bool, Action<int>, ValueTuple<string, double, double>> mide = (conPaso, enMedio) =>
            {
                RocolaOsLetra l = new RocolaOsLetra(a[0], "LRCLIB", true, t, v); double total; int n = 0;
                long w0 = Stopwatch.GetTimestamp(), c0 = Form1.RocolaOsProcesadorHiloNs();
                RocolaOsLetraPareja.Paso p = conPaso ? new RocolaOsLetraPareja.Paso(() => { if (enMedio != null) enMedio(n++); return prisa; }) : null;
                RocolaOsVozCurva c = Form1.RocolaOsLetraAlineaMide(a[0], null, out total, p);
                double pared = (Stopwatch.GetTimestamp() - w0) * 1000.0 / Stopwatch.Frequency, cpu = (Form1.RocolaOsProcesadorHiloNs() - c0) / 1e6;
                string s; using (c) s = RocolaOsAlineaCalcula.Texto(l, RocolaOsAlineaCalcula.Alinea(c, l, total)) + "|" + total.ToString("R", I);
                return ValueTuple.Create(s, pared, cpu);
            };
            RocolaOsLetraPareja.PruebaVa = true; RocolaOsLetraPareja.Falta(200);
            mide(false, null);   // (la primera, con lo que se carga una vez)
            var jalon = mide(false, null);
            var poco = mide(true, null);
            Console.WriteLine("      de un jalon: " + jalon.Item2.ToString("0", I) + " ms (" + jalon.Item3.ToString("0", I) + " de procesador); poco a poco: " + poco.Item2.ToString("0", I) + " ms (" + poco.Item3.ToString("0", I) + " de procesador), " + RocolaOsLetraPareja.Descansos + " descansos");
            si("sale lo mismo, cifra por cifra", jalon.Item1 == poco.Item1 && poco.Item1.Length > 20, poco.Item1);
            si("poco a poco ocupa menos del 20 % de un nucleo", poco.Item3 / poco.Item2 < 0.20, (poco.Item3 / poco.Item2).ToString("0.00", I));
            long d0 = RocolaOsLetraPareja.Descansos;
            RocolaOsLetraPareja.Falta(59); mide(true, null); si("si a la que suena le falta menos de un minuto, de un jalon", RocolaOsLetraPareja.Descansos == d0, "");
            RocolaOsLetraPareja.Falta(-1); mide(true, null); si("si no se sabe cuanto le falta, de un jalon", RocolaOsLetraPareja.Descansos == d0, "");
            RocolaOsLetraPareja.Falta(200); RocolaOsLetraPareja.PruebaVa = false; mide(true, null); si("con letra_pareja=0, de un jalon", RocolaOsLetraPareja.Descansos == d0, "");
            RocolaOsLetraPareja.PruebaVa = true;
            var media = mide(true, n => { if (n == 20) prisa = true; });
            si("si empieza a sonar a la mitad, lo que falta va de un jalon y sale igual", RocolaOsLetraPareja.Descansos - d0 == 20 && media.Item1 == jalon.Item1 && media.Item2 < poco.Item2 / 2, (RocolaOsLetraPareja.Descansos - d0) + " " + media.Item2.ToString("0", I));
            RocolaOsLetraPareja.PruebaVa = null;
            Console.WriteLine("--prueba-letra-pareja: " + bien + " bien, " + mal + " mal");
            return mal > 0 ? 1 : 0;
        }
    }
}
