// LA PRUEBA DE «GOLPES SUELTOS» (RocolaOs.Golpes.cs). `ROCOLA_OS=1 ROCOLA_DATOS=… rocola-xp --prueba-golpes`. Vigila, con la pieza de la ganancia de verdad y
// senales inventadas: cuando le toca (la que no cabe, de dia), el techo (tambien entre muestras), apagado bit a bit, la noche y el disco continuo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraGolpesPrueba() { RocolaOsOrdenes.ConHilos("--prueba-golpes", RocolaOsGolpesPrueba.Corre); }

        private static class RocolaOsGolpesPrueba
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
            private static string N(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
            private const int Sr = 44100;
            private static double Lin(double db) { return Math.Pow(10.0, db / 20.0); }
            private static double Db(double a) { return 20.0 * Math.Log10(a + 1e-30); }

            private sealed class Fuente : ISampleProvider
            {
                private readonly float[] d; private int p;
                internal Fuente(float[] datos) { d = datos; }
                public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(Sr, 2);
                public int Read(Span<float> x) { int n = Math.Min(x.Length, d.Length - p); d.AsSpan(p, n).CopyTo(x); p += n; return n; }
            }

            private static float[] Estereo(double seg, Func<int, double> f)
            {
                int n = (int)(seg * Sr); float[] d = new float[2 * n];
                for (int i = 0; i < n; i++) d[2 * i] = d[2 * i + 1] = (float)f(i);
                return d;
            }
            // parecida a musica: tonos, ruido y un golpe de bombo y platillo dos veces por segundo; su pico de muestra es 'pico'
            private static float[] Musica(double seg, double pico)
            {
                uint s = 7;
                float[] d = Estereo(seg, i =>
                {
                    s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                    double t = i / (double)Sr, g = t % 0.5, ruido = (s >> 8) / 8388608.0 - 1.0;
                    return 0.15 * Math.Sin(2 * Math.PI * 220 * t) + 0.1 * Math.Sin(2 * Math.PI * 1333 * t) + 0.03 * ruido
                        + Math.Exp(-g * 25) * (0.7 * Math.Sin(2 * Math.PI * 62 * g) + 0.12 * ruido);
                });
                double m = 0; foreach (float v in d) m = Math.Max(m, Math.Abs(v));
                for (int i = 0; i < d.Length; i++) d[i] = (float)(d[i] * pico / m);
                return d;
            }
            // golpes a contratiempo (dos muestras pegadas a tope de signo contrario a las vecinas): lo peor entre muestras
            private static float[] Contratiempo(double seg, double pico)
            {
                double[] p = { -0.5, 0.6, -0.8, 1.0, 1.0, -0.8, 0.6, -0.5 };
                return Estereo(seg, i => { int k = i % 4000; return k < p.Length ? p[k] * pico : 0.05 * pico * Math.Sin(2 * Math.PI * 500 * i / (double)Sr); });
            }

            private static RocolaOsGananciaPieza Pieza(float[] src, double g, double db)
            {
                RocolaOsGananciaPieza p = new RocolaOsGananciaPieza(new Fuente(src), null, g);
                p.Golpes.Db = db; return p;
            }
            private static float[] Lee(ISampleProvider p, int muestras, Action<int> antes = null, int bloque = 4096)
            {
                float[] o = new float[muestras]; int n = 0;
                while (n < muestras) { antes?.Invoke(n); int k = p.Read(o.AsSpan(n, Math.Min(bloque, muestras - n))); if (k <= 0) break; n += k; }
                if (n < muestras) Array.Resize(ref o, n);
                return o;
            }
            // con la pieza del techo entre muestras detras, como en la cadena
            private static RocolaOsGolpesTecho Techo(float[] src, double g, double db) { RocolaOsGananciaPieza p = Pieza(src, g, db); return new RocolaOsGolpesTecho(p, p.Golpes); }
            private static bool Iguales(float[] a, float[] b) { return System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())); }
            private static double PicoMuestra(float[] a) { double m = 0; foreach (float v in a) m = Math.Max(m, Math.Abs(v)); return Db(m); }
            // el pico entre muestras (8 veces mas fino, sinc con ventana) del canal izquierdo
            private static double PicoVerdadero(float[] a)
            {
                const int Sobre = 8, Medio = 24;
                double[][] h = new double[Sobre][];
                for (int f = 0; f < Sobre; f++)
                {
                    h[f] = new double[2 * Medio];
                    for (int k = 0; k < 2 * Medio; k++)
                    {
                        double x = k - Medio + 1 - f / (double)Sobre;
                        h[f][k] = (x == 0 ? 1.0 : Math.Sin(Math.PI * x) / (Math.PI * x)) * (0.5 + 0.5 * Math.Cos(Math.PI * x / Medio));
                    }
                }
                int n = a.Length / 2; double m = 0;
                for (int i = Medio; i < n - Medio; i++)
                {
                    if (Math.Abs(a[2 * i]) * 2.0 < m && Math.Abs(a[2 * i + 2]) * 2.0 < m) continue;
                    for (int f = 0; f < Sobre; f++)
                    {
                        double s = 0; for (int k = 0; k < 2 * Medio; k++) s += h[f][k] * a[2 * (i - Medio + 1 + k)];
                        m = Math.Max(m, Math.Abs(s));
                    }
                }
                return Db(m);
            }
            private static void Cambio(bool? puesto) { RocolaOsGolpes.Forzar = puesto; Interlocked.Increment(ref RocolaOsVivo.Version); }
            private static void Cerca(bool c) { RocolaOsGolpes.ForzarCerca = c; RocolaOsPublicaNoche(1f); RocolaOsGolpes.NocheCerca = c; }
            // la ganancia que lleva de verdad en cada cuadro (dB), con una entrada constante y baja (no llega al redondeo)
            private static double[] Ganancias(float[] o) { double[] g = new double[o.Length / 2]; for (int i = 0; i < g.Length; i++) g[i] = Db(o[2 * i] / 0.01); return g; }
            private static double MayorPaso(double[] g) { double m = 0; for (int i = 1; i < g.Length; i++) m = Math.Max(m, Math.Abs(g[i] - g[i - 1])); return m; }
            private static float[] Plano(double seg) { return Estereo(seg, i => 0.01); }

            internal static int Corre(string[] args)
            {
                if (!RocolaOs.Activo) { Console.WriteLine("falta ROCOLA_OS=1"); return 2; }
                bool nocheAntes = nocheOn; int desdeAntes = nocheDesde, hastaAntes = nocheHasta;
                try
                {
                    nocheOn = false; Cerca(false); Cambio(true);
                    double C = RocolaOsCadenasNuevas.C, T = RocolaOsCadenasNuevas.T;

                    // ---- a cual le toca
                    Func<char, bool, double, double, double> toca = (cadena, medida, l, tp) =>
                    {
                        RocolaOsReceta r = new RocolaOsReceta { Cadena = cadena, Medida = medida ? new RocolaOsMedidaNueva() : null };
                        RocolaOsGolpesAnota(r, l, tp); return r.GolpesDb;
                    };
                    double l0 = T - 2.0, noCabe = C;   // pide +2 dB y su pico ya esta en el techo
                    Si("la que no cabe recibe lo que le falta (" + N(toca('B', true, l0, noCabe)) + " dB de 2)", Math.Abs(toca('B', true, l0, noCabe) - 2.0) < 0.01);
                    Si("como mucho 4 dB (" + N(toca('B', true, T - 9.0, noCabe)) + ")", Math.Abs(toca('B', true, T - 9.0, noCabe) - RocolaOsGolpes.MaxDb) < 0.01);
                    Si("la que cabe, la sin medir y la cadena A: nada", toca('B', true, l0, C - 8.0) == 0.0 && toca('B', false, l0, noCabe) == 0.0 && toca('A', true, l0, noCabe) == 0.0);
                    RocolaOsPublicaNoche(0.8f);
                    Si("con «Probar la noche» al empezar la cancion se le anota igual (la pieza decide en vivo)", toca('B', true, l0, noCabe) > 1.9);
                    RocolaOsPublicaNoche(1f);
                    nocheOn = true; nocheDesde = (DateTime.Now.Hour + 22) % 24; nocheHasta = (DateTime.Now.Hour + 3) % 24;
                    Si("de noche por el reloj: nada", toca('B', true, l0, noCabe) == 0.0);
                    nocheOn = false;

                    // ---- el techo: la cancion llega hoy justo al techo (ganancia -6, pico C) y se le devuelven 4 dB
                    double g = -6.0;
                    float[] mus = Musica(4.0, Lin(C - g));
                    float[] con = Lee(Pieza(mus, g, 4.0), mus.Length);
                    Si("las muestras quedan en el techo menos 1,5 o menos (" + N(PicoMuestra(con) - C) + " dB del techo)", PicoMuestra(con) <= C - RocolaOsGolpes.SepararDb + 0.001);
                    Si("con musica inventada, entre muestras tampoco pasa del techo (" + N(PicoVerdadero(con) - C) + " dB)", PicoVerdadero(con) <= C);
                    float[] sin = Lee(Pieza(mus, g, 0.0), mus.Length);
                    double sube = 0, a2 = 0, b2 = 0; for (int i = 0; i < con.Length; i++) { a2 += (double)con[i] * con[i]; b2 += (double)sin[i] * sin[i]; }
                    sube = 10.0 * Math.Log10(a2 / b2);
                    Si("y suena mas fuerte (" + N(sube) + " dB)", sube > 1.0);
                    float[] ct = Contratiempo(2.0, Lin(C - g));
                    float[] ctc = Lee(Pieza(ct, g, 4.0), ct.Length);
                    Console.WriteLine("      (dato) golpes a contratiempo fabricados: entre muestras " + N(PicoVerdadero(ctc) - C) + " dB sobre el techo (hoy, sin esto: " + N(PicoVerdadero(Lee(Pieza(ct, g, 0.0), ct.Length)) - C) + "); las muestras " + N(PicoMuestra(ctc) - C));
                    Si("esos tambien quedan en el techo menos 1,5 en las muestras", PicoMuestra(ctc) <= C - RocolaOsGolpes.SepararDb + 0.001);

                    // ---- entre muestras tampoco se rebasa (RocolaOs.GolpesTecho.cs), y lo que ya cumple sale igual
                    float[] ctt = Lee(Techo(ct, g, 4.0), ct.Length);
                    Si("los golpes a contratiempo, entre muestras, ya no pasan del techo (" + N(PicoVerdadero(ctt) - C) + " dB; sin la pieza del techo +" + N(PicoVerdadero(ctc) - C) + ")", ctt.Length == ct.Length && PicoVerdadero(ctt) <= C);
                    Si("la que ya cumplia sale identica, muestra a muestra, y con el mismo largo", Iguales(con, Lee(Techo(mus, g, 4.0), mus.Length)));
                    bool trozos = true; foreach (int bl in new[] { 2, 34, 882, 9000 }) trozos &= Iguales(ctt, Lee(Techo(ct, g, 4.0), ct.Length, null, bl));
                    Si("da lo mismo con lecturas de 1, 17, 441 y 4500 cuadros", trozos);
                    {
                        uint s = 99; double peor = -99, peorSin = -99; float largos = 0;
                        for (int v = 0; v < 12; v++)
                        {   // golpes al azar: alternados, pegados, con agudos y a distinta distancia; estereo distinto en los impares
                            float[] x = new float[2 * Sr]; int hueco = 40 + 97 * v;
                            for (int i = 0; i < Sr; i++) for (int c = 0; c < 2; c++)
                            { s ^= s << 13; s ^= s >> 17; s ^= s << 5; double r = (s >> 8) / 8388608.0 - 1.0; if (v % 2 == 1 || c == 0) x[2 * i + c] = (float)(Lin(C - g) * (i % hueco < 3 + v ? Math.Sign(r) * (0.7 + 0.3 * Math.Abs(r)) : 0.1 * r)); else x[2 * i + 1] = x[2 * i]; }
                            float[] y = Lee(Techo(x, g, 4.0), x.Length); largos += y.Length - x.Length;
                            float[] der = new float[y.Length]; for (int i = 0; i < y.Length; i += 2) der[i] = y[i + 1];
                            peor = Math.Max(peor, Math.Max(PicoVerdadero(y), PicoVerdadero(der)) - C); peorSin = Math.Max(peorSin, PicoVerdadero(Lee(Pieza(x, g, 4.0), x.Length)) - C);
                        }
                        Si("doce senales de golpes al azar: lo peor, " + N(peor) + " dB del techo (sin la pieza +" + N(peorSin) + "), sin perder ni una muestra", peor <= 0.0 && peorSin > 0.5 && largos == 0);
                    }
                    {
                        // agudos de mas de 14,7 kHz: el pico cae entre dos muestras flojas (y estereo con las dos vecinas iguales)
                        float[] x = new float[Sr], z = new float[Sr]; uint s = 7;
                        for (int i = 0; i < Sr / 2; i++)
                        {
                            x[2 * i] = x[2 * i + 1] = (float)(Lin(C - g) * Math.Clamp(1.6 * Math.Sin(2 * Math.PI * 20000.0 / Sr * i * (1 + 0.00001 * i)), -1, 1));
                            for (int c = 0; c < 2; c++) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; z[2 * i + c] = (float)(Lin(C - g) * ((s >> 16 & 1) != 0 ? 1 : -1)); }
                        }
                        double[] p = new double[4]; int k = 0;
                        foreach (float[] y in new[] { x, z })
                        {
                            float[] o = Lee(Techo(y, g, 4.0), y.Length), der = new float[o.Length]; for (int i = 0; i < o.Length; i += 2) der[i] = o[i + 1];
                            p[k++] = PicoVerdadero(Lee(Pieza(y, g, 4.0), y.Length)) - C; p[k++] = Math.Max(PicoVerdadero(o), PicoVerdadero(der)) - C;
                        }
                        Si("agudos de 20 kHz recortados: " + N(p[1]) + " dB del techo (sin la pieza +" + N(p[0]) + "); estereo al azar: " + N(p[3]) + " (sin ella +" + N(p[2]) + ")", p[0] > 0.5 && p[1] <= 0.0 && p[2] > 0.5 && p[3] <= 0.0);
                    }
                    {
                        RocolaOsGolpesTecho q = Techo(ct, g, 4.0); float[] b = new float[882]; q.Read(b, 0, b.Length); q.Read(b, 0, b.Length);
                        long m0 = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 80; i++) q.Read(b, 0, b.Length);
                        m0 = GC.GetAllocatedBytesForCurrentThread() - m0; Si("sin memoria nueva por bloque (" + m0 + " bytes en 80; " + q.Bajadas + " golpes bajados)", m0 == 0 && q.Bajadas > 0);
                        float[] musL = Musica(20.0, Lin(C - g)); System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); Lee(Pieza(musL, g, 4.0), musL.Length); double sinT = w.Elapsed.TotalMilliseconds; w.Restart(); Lee(Techo(musL, g, 4.0), musL.Length);
                        Console.WriteLine("      (dato) lo que cuesta la pieza del techo en 20 s de musica: " + N(w.Elapsed.TotalMilliseconds - sinT) + " ms (" + N((w.Elapsed.TotalMilliseconds - sinT) / 200.0) + " % de un nucleo de aqui)");
                    }

                    // ---- apagado: bit a bit como sin el
                    Cambio(false);
                    float[] ap = Lee(Pieza(mus, g, 4.0), mus.Length);
                    bool igual = ap.Length == sin.Length; for (int i = 0; igual && i < ap.Length; i++) igual = BitConverter.SingleToInt32Bits(ap[i]) == BitConverter.SingleToInt32Bits(sin[i]);
                    Si("apagado es identico, muestra a muestra", igual);
                    Si("y con la pieza del techo tambien", Iguales(sin, Lee(Techo(mus, g, 4.0), mus.Length)) && Iguales(Lee(Pieza(ct, g, 0.0), ct.Length), Lee(Techo(ct, g, 0.0), ct.Length)));

                    // ---- el interruptor con la cancion sonando
                    float[] pl = Plano(6.0);
                    double[] gi = Ganancias(Lee(Pieza(pl, g, 4.0), pl.Length, n => { if (n == 2 * Sr / 4096 * 4096) Cambio(true); if (n == 8 * Sr / 4096 * 4096) Cambio(false); }));
                    Si("encender y apagar sonando: rampa sin escalon (paso mayor " + N(MayorPaso(gi)) + " dB) y vuelve a lo de siempre", MayorPaso(gi) < 0.01 && Math.Abs(gi[3 * Sr] - (g + 4)) < 0.01 && Math.Abs(gi[gi.Length - 1] - g) < 0.001);

                    // ---- la noche llega a media cancion
                    Cambio(true);
                    float[] largo = Plano(70.0);
                    double[] gn = Ganancias(Lee(Pieza(largo, g, 4.0), largo.Length, n => { if (n == 2 * Sr / 4096 * 4096) Cerca(true); }));
                    double a5s = gn[6 * Sr] - g;
                    bool nunca = true; for (int i = Sr; i < gn.Length; i++) nunca &= gn[i] <= g + 4.0 + 0.001 && gn[i] >= g - 0.001;
                    Si("al llegar la noche baja poco a poco (a los 5 s aun lleva " + N(a5s) + " de 4 dB; paso mayor " + N(MayorPaso(gn)) + ")", a5s > 3.3 && MayorPaso(gn) < 0.001);
                    Si("al minuto ya es lo de siempre, y nunca sube (a los 62 s: " + N(gn[62 * Sr] - g) + ")", nunca && Math.Abs(gn[62 * Sr] - g) < 0.001);
                    Cerca(false);
                    double[] gp = Ganancias(Lee(Pieza(Plano(6.0), g, 4.0), 12 * Sr, n => { if (n == 2 * Sr / 4096 * 4096) RocolaOsPublicaNoche(0.8f); if (n == 8 * Sr / 4096 * 4096) RocolaOsPublicaNoche(1f); }));
                    Si("«Probar la noche»: se quita al momento y al quitar la prueba vuelve (" + N(gp[2 * Sr] - g) + " y " + N(gp[gp.Length - 1] - g) + ")", Math.Abs(gp[2 * Sr] - g) < 0.001 && Math.Abs(gp[gp.Length - 1] - g - 4) < 0.001);

                    // ---- el disco continuo: la que entra sigue desde donde iba la anterior
                    Func<double, double, double, double, bool, double[]> disco = (gA, dbA, gB, dbB, noche) =>
                    {
                        RocolaOsGananciaPieza a = Pieza(Plano(1.0), gA, dbA), b = Pieza(Plano(2.0), gB, dbB);
                        double[] x = Ganancias(Lee(a, 2 * Sr));
                        if (noche) Cerca(true);
                        b.Sigue(a);
                        double[] y = Ganancias(Lee(b, 4 * Sr));
                        Cerca(false);
                        double[] todo = new double[x.Length + y.Length]; x.CopyTo(todo, 0); y.CopyTo(todo, x.Length); return todo;
                    };
                    double[] d1 = disco(g, 4.0, g, 0.0, false);
                    Si("disco continuo, la anterior con golpes y la nueva sin ellos: sin escalon (" + N(MayorPaso(d1)) + " dB) y acaba en lo suyo", MayorPaso(d1) < 0.01 && Math.Abs(d1[d1.Length - 1] - g) < 0.001);
                    double[] d2 = disco(g, 0.0, g, 4.0, false);
                    Si("la anterior sin golpes y la nueva con ellos: sin escalon (" + N(MayorPaso(d2)) + " dB)", MayorPaso(d2) < 0.01 && Math.Abs(d2[d2.Length - 1] - g - 4) < 0.001);
                    double[] d3 = disco(g, 2.0, g - 1.5, 3.5, false);
                    Si("la nueva con su ganancia bajada a su techo y el resto en golpes: sin escalon (" + N(MayorPaso(d3)) + " dB)", MayorPaso(d3) < 0.01 && Math.Abs(d3[d3.Length - 1] - g - 2) < 0.001);
                    double[] d4 = disco(g, 4.0, g, 0.0, true);
                    Si("llegando la noche en el cambio de pista: sin escalon y bajando poco a poco (a 1 s: " + N(d4[2 * Sr] - g) + " dB de 4)", MayorPaso(d4) < 0.01 && d4[2 * Sr] - g > 3.8);
                    // cerca de la noche y la que entra con el techo mas bajo: la diferencia de ganancias se va en 20 ms; lo lento es solo lo de golpes
                    foreach (double baja in new[] { 3.7, 8.0 })
                    {
                        double[] d6 = disco(g, 3.8, g - baja, 0.0, true);
                        Si("cerca de la noche y la que entra " + N(baja) + " dB mas baja: a 0,5 s lleva " + N(d6[2 * Sr + Sr / 2] - (g - baja)) + " dB de golpes (como mucho 3,8)",
                            d6[2 * Sr + Sr / 2] - (g - baja) <= 3.81 && d6[2 * Sr + Sr / 2] - (g - baja) > 3.5);
                    }
                    // en los 10 minutos antes de la noche: la que entra hereda los golpes puestos (los quita despues la rampa lenta)
                    nocheOn = true; nocheDesde = 23; nocheHasta = 7;
                    DateTime h54 = DateTime.Today.AddHours(20);
                    for (int i = 0; i < 1440 && !EsDeNoche(h54); i++) h54 = h54.AddMinutes(1);
                    h54 = h54.AddMinutes(-6);   // (6 minutos antes de que empiece la noche)
                    RocolaOsGolpes puestos = new RocolaOsGolpes { Db = 3.8 }, sinPoner = new RocolaOsGolpes { Db = 3.8 };
                    puestos.Arranca((float)Lin(3.8));
                    Si("6 min antes de la noche, disco continuo con los golpes puestos: la que entra los hereda (" + N(RocolaOsGolpesContinuo(0.0, g, g, g, puestos, h54)) + " dB)", Math.Abs(RocolaOsGolpesContinuo(0.0, g, g, g, puestos, h54) - 3.8) < 0.01);
                    Si("6 min antes de la noche, sin golpes puestos en la anterior: la que entra no estrena ninguno", RocolaOsGolpesContinuo(0.0, g, g, g, sinPoner, h54) == 0.0);
                    nocheOn = false;
                    double[] d5 = disco(g, 0.0, g - 2.0, 0.0, false);
                    Si("sin golpes en ninguna, el disco continuo como siempre (rampa de 20 ms)", Math.Abs(d5[Sr + Sr / 10] - (g - 2)) < 0.001 && d5[Sr] > g - 1.0);
                }
                catch (Exception ex) { Si("sin excepciones: " + ex, false); }
                finally { nocheOn = nocheAntes; nocheDesde = desdeAntes; nocheHasta = hastaAntes; RocolaOsGolpes.Forzar = null; RocolaOsGolpes.ForzarCerca = null; }
                Console.WriteLine("golpes: " + bien + " bien, " + mal + " mal");
                return mal == 0 ? 0 : 1;
            }
        }
    }
}
