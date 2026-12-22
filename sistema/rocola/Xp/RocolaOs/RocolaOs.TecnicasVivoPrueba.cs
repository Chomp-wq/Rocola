// ROCOLA OS (la 57): LA PRUEBA DE LAS TECNICAS AL MOMENTO (RocolaOs.TecnicasVivo.cs). `ROCOLA_OS=1 rocola-xp --prueba-tecnicas-vivo`
//   igual      con el tramo envuelto y sin cambiar nada (ni con un aviso de cambio que no cambia la firma), lo que sale es BIT A BIT lo de la pieza sola
//   ganancia   una pieza sin memoria (x0,5 -> x0,25): antes del cambio, igual a la vieja; despues de la rampa, igual a la nueva; en medio, la mezcla
//   billar     el tramo del billar: paso alto de 80 a 120 Hz (otro largo de filtro), con bajo virtual y la afinacion de prueba
//   mono       el tramo del billar: la tecnica 3 (pasar a mono sin cancelaciones) se enciende a media cancion
//   radio      las tecnicas 4, 5 y 1 (en grado radio) se encienden a media cancion (el nivel lento empieza de cero: solo se mira que no salte)
// En todas: sin NaN, sin salto de muestra a muestra mayor que el de la vieja o la nueva, y el nivel (de 10 en 10 ms) siempre entre el de las dos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsTecnicasVivoPrueba
    {
        private static int bien, mal;
        private const int Tasa = 44100;
        private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
        private static string N(double v, string f = "0.0") { return v.ToString(f, CultureInfo.InvariantCulture); }

        private sealed class Origen : ISampleProvider
        {
            private readonly float[] d; private int p;
            private readonly WaveFormat f;
            internal Origen(float[] datos) { d = datos; f = WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2); }
            public WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }
            public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
        }
        // una pieza sin memoria: por un factor
        private sealed class Por : ISampleProvider
        {
            private readonly ISampleProvider s; private readonly float g;
            internal Por(ISampleProvider x, float k) { s = x; g = k; }
            public WaveFormat WaveFormat { get { return s.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }
            public int Read(float[] b, int o, int c) { int n = s.Read(b, o, c); for (int i = 0; i < n; i++) b[o + i] *= g; return n; }
        }

        // musica de prueba: graves, medios y agudos que suben y bajan, un poco de ruido, y en el derecho algo en contrafase (lo que el mono anula)
        private static float[] Senal(double seg)
        {
            int n = (int)(seg * Tasa);
            float[] d = new float[2 * n];
            Random rnd = new Random(57);
            double[] f = { 45, 62, 110, 220, 330, 440, 1000, 2500, 5000, 9000 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Tasa, l = 0;
                for (int k = 0; k < f.Length; k++) l += 0.06 * (0.6 + 0.4 * Math.Sin(2 * Math.PI * (0.3 + 0.17 * k) * t)) * Math.Sin(2 * Math.PI * f[k] * t + k);
                l += 0.02 * (rnd.NextDouble() * 2 - 1);
                double lado = 0.08 * Math.Sin(2 * Math.PI * 300 * t) * (0.5 + 0.5 * Math.Sin(2 * Math.PI * 0.5 * t));
                d[2 * i] = (float)(l + lado); d[2 * i + 1] = (float)(0.8 * l - lado);
            }
            return d;
        }
        private static float[] Saca(ISampleProvider s, int esperadas, Action<int> antesDe = null)
        {
            List<float> r = new List<float>(esperadas + 16);
            float[] b = new float[8192];
            int[] pide = { 441, 1031, 3, 4096, 882, 1, 2048 };
            int k = 0;
            while (true)
            {
                if (antesDe != null) antesDe(r.Count);
                int n = s.Read(b, 0, pide[k++ % pide.Length]);
                if (n <= 0) break;
                for (int i = 0; i < n; i++) r.Add(b[i]);
            }
            return r.ToArray();
        }

        // EL CASO: el tramo envuelto con 'vieja'; a los 'enSeg' segundos la firma cambia y se arma 'nueva'. Devuelve lo que salio y donde empezo el paso
        private static string firmaPrueba;
        private static float[] ConCambio(float[] x, Func<ISampleProvider, ISampleProvider> vieja, Func<ISampleProvider, ISampleProvider> nueva, double enSeg, bool cambiaFirma, out long paso, out int cambios)
        {
            firmaPrueba = "vieja";
            RocolaOsVivoTramo w = (RocolaOsVivoTramo)RocolaOsVivoTramo.Envuelve(new Origen(x), null, "prueba", RocolaOsVivo.HolguraBillar, () => firmaPrueba, (e, primera) => primera ? vieja(e) : nueva(e));
            long en = (long)(enSeg * Tasa) * 2, empezo = -1, antes = -1; bool pedido = false;   // (antes: donde empezo la lectura anterior; el paso empieza al principio de una lectura)
            float[] y = Saca(w, x.Length, cuantos =>
            {
                if (!pedido && cuantos >= en)
                {
                    pedido = true;
                    if (cambiaFirma) firmaPrueba = "nueva";
                    RocolaOsVivo.Cambio();
                    w.Mira();   // (ve el aviso y pide la pieza nueva al hilo de fondo, como en la siguiente lectura)
                    Stopwatch sw = Stopwatch.StartNew();
                    while (cambiaFirma && !w.HayLista && sw.ElapsedMilliseconds < 20000) Thread.Sleep(5);
                    if (!cambiaFirma) Thread.Sleep(300);
                }
                if (pedido && empezo < 0 && (w.Pasando || w.Cambios > 0)) empezo = antes;
                antes = cuantos;
            });
            paso = empezo; cambios = w.Cambios;
            return y;
        }
        // compara: antes del paso, bit a bit con la vieja; despues de la rampa (y del tiempo 'asienta'), con la nueva; en medio, la mezcla
        private static void Mira(string que, float[] y, float[] yv, float[] yn, long paso, double tolDespuesDb, double tolMezclaDb, double asientaSeg = 0.0, double tolNivelDb = 0.0)
        {
            Si(que + ": empezo el paso", paso > 0);
            if (paso <= 0) return;
            bool nan = false; foreach (float v in y) if (!float.IsFinite(v)) { nan = true; break; }
            Si(que + ": sin NaN ni infinitos", !nan);
            Si(que + ": salen las mismas muestras", y.Length == yv.Length && y.Length == yn.Length);
            bool igual = true; for (long i = 0; i < paso; i++) if (BitConverter.SingleToInt32Bits(y[i]) != BitConverter.SingleToInt32Bits(yv[i])) { igual = false; break; }
            Si(que + ": antes del cambio, bit a bit lo de antes (" + N(paso / 2.0 / Tasa, "0.00") + " s)", igual);
            long rampa = (long)Math.Round(RocolaOsVivo.PasoSeg * Tasa) * 2, fin = paso + rampa;
            long d0 = fin + (long)(asientaSeg * Tasa) * 2, d1 = Math.Min(y.Length, d0 + 2L * Tasa * 2);
            double e = 0, s = 0; for (long i = d0; i < d1; i++) { double q = y[i] - yn[i]; e += q * q; s += (double)yn[i] * yn[i]; }
            double eDb = 10 * Math.Log10(Math.Max(1e-30, e) / Math.Max(1e-30, s));
            Si(que + ": despues de la rampa, lo nuevo (diferencia " + (e == 0 ? "cero" : N(eDb) + " dB") + ", hasta " + N(tolDespuesDb) + ")", e == 0 || eDb <= tolDespuesDb);
            // en la rampa: la mezcla lineal de las dos
            double em = 0, sm = 0;
            for (long i = paso; i < fin && i < y.Length; i++)
            {
                double g = Math.Min(1.0, (double)((i - paso) / 2) / (rampa / 2)), m = yv[i] + g * (yn[i] - yv[i]), q = y[i] - m;
                em += q * q; sm += m * m;
            }
            double emDb = 10 * Math.Log10(Math.Max(1e-30, em) / Math.Max(1e-30, sm));
            Si(que + ": en la rampa, la mezcla de las dos (diferencia " + (em == 0 ? "cero" : N(emDb) + " dB") + ", hasta " + N(tolMezclaDb) + ")", em == 0 || emDb <= tolMezclaDb);
            // sin saltos: de muestra a muestra (cada canal), no mas que lo que salta la vieja o la nueva en esa zona
            long z0 = Math.Max(2, paso - Tasa / 10 * 2), z1 = Math.Min(y.Length, fin + Tasa / 10 * 2);
            double sy = 0, sr = 0;
            for (long i = z0; i < z1; i++) { sy = Math.Max(sy, Math.Abs(y[i] - y[i - 2])); sr = Math.Max(sr, Math.Max(Math.Abs(yv[i] - yv[i - 2]), Math.Abs(yn[i] - yn[i - 2]))); }
            Si(que + ": sin escalon (salto mayor " + N(sy, "0.0000") + "; el de la vieja o la nueva, " + N(sr, "0.0000") + ")", sy <= sr * 1.05 + 1e-4);
            // el nivel de 10 en 10 ms: entre el de la vieja y el de la nueva (medio dB de holgura)
            int v10 = Tasa / 100 * 2; double peor = 0, donde = 0;
            for (long a = Math.Max(0, paso - 20 * v10); a + v10 <= Math.Min(y.Length, fin + 20 * v10); a += v10)
            {
                double ly = 0, lv = 0, ln = 0;
                for (long i = a; i < a + v10; i++) { ly += (double)y[i] * y[i]; lv += (double)yv[i] * yv[i]; ln += (double)yn[i] * yn[i]; }
                double dy = 10 * Math.Log10(ly + 1e-20), dv = 10 * Math.Log10(lv + 1e-20), dn = 10 * Math.Log10(ln + 1e-20);
                double lo = Math.Min(dv, dn) - 0.5, hi = Math.Max(dv, dn) + 0.5;
                double fu = Math.Max(lo - dy, dy - hi); if (fu > peor) { peor = fu; donde = (a - paso) / 2.0 / Tasa; }
            }
            Si(que + ": el nivel nunca sale de entre la vieja y la nueva (lo mas fuera: " + N(Math.Max(0, peor), "0.00") + " dB" + (peor > 0 ? ", a " + N(donde * 1000, "0") + " ms del paso" : "") + ")", peor <= tolNivelDb);
        }

        internal static int Corre(string[] a)
        {
            bien = 0; mal = 0;
            if (!RocolaOs.Activo) { Console.Error.WriteLine("falta ROCOLA_OS=1"); return 2; }
            if (a.Length == 0) a = new[] { "igual", "ganancia", "billar", "mono", "radio", "radio-sigue" };
            float[] x = Senal(14.0);   // (la 59: radio-sigue cambia a los 8 s, con la 1 ya asentada)
            long f0 = Interlocked.Read(ref RocolaOsVivo.Fallos);
            foreach (string p in a)
            {
                Console.WriteLine("== " + p);
                long paso; int cambios;
                switch (p)
                {
                    case "igual":
                    {
                        RocolaOsBillar2Params pv = RocolaOsBillar2.ParamsDeAjustes(1).Copia(); pv.NocheHz = 0; pv.BajoVirtual = true;
                        RocolaOsBillar2Diseno dv = RocolaOsBillar2Diseno.Para(Tasa, pv);
                        float[] yv = Saca(new RocolaOsBillar2Tramo(new Origen(x), dv, false, null, null, false), x.Length);
                        float[] y = ConCambio(x, e => new RocolaOsBillar2Tramo(e, dv, false, null, null, false), e => new Por(e, 0f), 2.0, false, out paso, out cambios);
                        bool igual = y.Length == yv.Length; for (int i = 0; igual && i < y.Length; i++) igual = BitConverter.SingleToInt32Bits(y[i]) == BitConverter.SingleToInt32Bits(yv[i]);
                        Si("igual: el tramo del billar envuelto sale bit a bit como solo (" + y.Length + " muestras, lecturas de 1 a 4 096)", igual);
                        Si("igual: un aviso de cambio sin cambiar la firma no arma nada", cambios == 0 && paso < 0);
                        break;
                    }
                    case "ganancia":
                    {
                        float[] yv = Saca(new Por(new Origen(x), 0.5f), x.Length), yn = Saca(new Por(new Origen(x), 0.25f), x.Length);
                        float[] y = ConCambio(x, e => new Por(e, 0.5f), e => new Por(e, 0.25f), 3.0, true, out paso, out cambios);
                        Mira("ganancia", y, yv, yn, paso, -130, -90);   // (redondeo de float en la mezcla)
                        Si("ganancia: un cambio", cambios == 1);
                        break;
                    }
                    case "billar":
                    case "mono":
                    {
                        RocolaOsBillar2Params pv = RocolaOsBillar2.ParamsDeAjustes(1).Copia(); pv.NocheHz = 0; pv.BajoVirtual = true; pv.ConPasoAlto = true; pv.PasoAltoHz = 80; pv.MonoBandas = false;
                        RocolaOsBillar2Params pn = pv.Copia();
                        if (p == "billar") pn.PasoAltoHz = 120; else pn.MonoBandas = true;
                        RocolaOsBillar2Diseno dv = RocolaOsBillar2Diseno.Para(Tasa, pv), dn = RocolaOsBillar2Diseno.Para(Tasa, pn);
                        Console.WriteLine("   diseno de antes K=" + dv.K + " N=" + dv.N + "; el nuevo K=" + dn.K + " N=" + dn.N);
                        float[] yv = Saca(new RocolaOsBillar2Tramo(new Origen(x), dv, false, null, null, false), x.Length);
                        float[] yn = Saca(new RocolaOsBillar2Tramo(new Origen(x), dn, false, null, null, false), x.Length);
                        float[] y = ConCambio(x, e => new RocolaOsBillar2Tramo(e, dv, false, null, null, false), e => new RocolaOsBillar2Tramo(e, dn, false, null, null, false), 3.0, true, out paso, out cambios);
                        Mira(p, y, yv, yn, paso, p == "billar" ? -40 : -25, p == "billar" ? -30 : -20, p == "mono" ? 1.0 : 0.0);
                        Si(p + ": un cambio", cambios == 1);
                        break;
                    }
                    case "radio":
                    {
                        RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Tasa = Tasa };
                        Func<double> g = () => 1.0;
                        RocolaOsTecnicasB.ForzarRadio = 0; RocolaOsTecnicasB.ForzarReactivo = false; RocolaOsTecnicasB.ForzarVolumen = false; RocolaOsTecnicasB.ForzarVolumenDb = -6;
                        try
                        {
                            float[] yv = Saca(RocolaOsTecnicasB.Pon(r, new Origen(x), g, 6.0, false), x.Length);
                            RocolaOsTecnicasB.ForzarRadio = 3; RocolaOsTecnicasB.ForzarReactivo = true; RocolaOsTecnicasB.ForzarVolumen = true;
                            float[] yn = Saca(RocolaOsTecnicasB.Pon(r, new Origen(x), g, 6.0, false), x.Length);
                            RocolaOsTecnicasB.ForzarRadio = 0; RocolaOsTecnicasB.ForzarReactivo = false; RocolaOsTecnicasB.ForzarVolumen = false;
                            float[] y = ConCambio(x, e => RocolaOsTecnicasB.Pon(r, e, g, 6.0, false), e =>
                            {
                                RocolaOsTecnicasB.ForzarRadio = 3; RocolaOsTecnicasB.ForzarReactivo = true; RocolaOsTecnicasB.ForzarVolumen = true;
                                return RocolaOsTecnicasB.Pon(r, e, g, 6.0, false);
                            }, 3.0, true, out paso, out cambios);
                            // (el nivel lento de la 1 empieza donde empieza: lo nuevo se parece a lo de la pieza sola despues de unos segundos)
                            Mira("radio", y, yv, yn, paso, -10, 0, 2.0, 3.0);   // (el nivel lento de la radio empieza de cero al cambiar: hasta 3 dB fuera por unos ms)
                            Si("radio: un cambio", cambios == 1);
                        }
                        finally { RocolaOsTecnicasB.ForzarRadio = null; RocolaOsTecnicasB.ForzarReactivo = null; RocolaOsTecnicasB.ForzarVolumen = null; RocolaOsTecnicasB.ForzarVolumenDb = null; }
                        break;
                    }
                    // (la 59) la 1 encendida y se enciende la 4: la 1 sigue donde iba (antes empezaba de cero y el nivel brincaba)
                    case "radio-sigue":
                    {
                        RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Tasa = Tasa };
                        Func<double> g = () => 0.1;
                        RocolaOsTecnicasB.ForzarRadio = 2; RocolaOsTecnicasB.ForzarReactivo = false; RocolaOsTecnicasB.ForzarVolumen = false;
                        try
                        {
                            float[] yv = Saca(RocolaOsTecnicasB.Pon(r, new Origen(x), g, 6.0, false), x.Length);
                            RocolaOsTecnicasB.ForzarReactivo = true;
                            float[] yn = Saca(RocolaOsTecnicasB.Pon(r, new Origen(x), g, 6.0, false), x.Length);
                            RocolaOsTecnicasB.ForzarReactivo = false;
                            float[] y = ConCambio(x, e => RocolaOsTecnicasB.Pon(r, e, g, 6.0, false), e =>
                            {
                                RocolaOsTecnicasB.ForzarReactivo = true;
                                return RocolaOsTecnicasB.Pon(r, e, g, 6.0, false);
                            }, 8.0, true, out paso, out cambios);
                            double peor = 0; int v = Tasa / 10 * 2;
                            for (long a0 = Math.Max(0, paso); paso > 0 && a0 + v <= y.Length; a0 += v)
                            {
                                double ly = 0, lv = 0, ln = 0;
                                for (long i = a0; i < a0 + v; i++) { ly += (double)y[i] * y[i]; lv += (double)yv[i] * yv[i]; ln += (double)yn[i] * yn[i]; }
                                double dy = 10 * Math.Log10(ly + 1e-20), dv = 10 * Math.Log10(lv + 1e-20), dn = 10 * Math.Log10(ln + 1e-20);
                                peor = Math.Max(peor, Math.Max(Math.Min(dv, dn) - dy, dy - Math.Max(dv, dn)));
                            }
                            Si("radio-sigue: al encender la 4, la 1 no empieza de cero (nivel fuera de entre lo de antes y lo nuevo: " + N(peor, "0.00") + " dB)", paso > 0 && peor <= 0.3 && cambios == 1);
                        }
                        finally { RocolaOsTecnicasB.ForzarRadio = null; RocolaOsTecnicasB.ForzarReactivo = null; RocolaOsTecnicasB.ForzarVolumen = null; }
                        break;
                    }
                    default: Console.Error.WriteLine("parte desconocida: " + p); return 2;
                }
            }
            Si("ningun fallo al momento (anillo corto o pieza que no se pudo armar)", Interlocked.Read(ref RocolaOsVivo.Fallos) == f0);
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTecnicasVivoPrueba() { RocolaOsOrdenes.ConHilos("--prueba-tecnicas-vivo", RocolaOsTecnicasVivoPrueba.Corre); }
    }
}
