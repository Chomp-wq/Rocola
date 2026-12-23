// LA PRUEBA DE «EL GRAVE» DEL BILLAR (RocolaOs.Grave.cs). `ROCOLA_OS=1 ROCOLA_DATOS=… rocola-xp --prueba-grave`. Las curvas y la baja de cada cancion se
// comparan con las del prototipo del diseno (numpy, aparte). Al final imprime el gasto por bloque. Dice BIEN o MAL en cada cosa y «N bien, M mal».
using System;
using System.Diagnostics;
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
        internal static void RocolaOsRegistraGravePrueba() { RocolaOsOrdenes.ConHilos("--prueba-grave", RocolaOsGravePrueba.Corre); }

        private static class RocolaOsGravePrueba
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
            private static string N(double v, string f = "0.00") { return v.ToString(f, CultureInfo.InvariantCulture); }

            // razon, poco, medio, mucho (dB que baja el estante) de 6 canciones de prueba, y lo que cambia la sonoridad (LU) en poco y en medio con el estante solo
            private static readonly double[][] Esperado =
            {
                new double[] { -15.044, 0, 0, 0, 0, 0 },
                new double[] { -1.731, 0, 0, 0.333, 0, 0 },
                new double[] { 0.49, 0, 0.736, 3.796, 0, -0.135 },
                new double[] { 1.99, 0, 2.555, 5.2, 0, -0.589 },
                new double[] { 4.625, 3.471, 6.2, 9, -1.199, -1.925 },
                new double[] { 9.482, 9, 9, 9, -2.616, -2.616 },
            };
            private static readonly float[][] Casos =
            {
                new float[] { -93.66f, -88.94f, -74.27f, -62.35f, -39.38f, -31f, -33.07f, -19.91f, -18.8f, -16.1f, -13.83f, -14.72f, -11.08f, -8.75f, -6.34f, -8.44f, -10.46f, -11.92f, -11.56f, -14.69f, -16.86f, -23.37f, -24.95f, -31.69f, -31.02f, -33.54f, -33.23f, -38.65f, -44.62f, -184.35f },
                new float[] { -72.91f, -60.54f, -35f, -21.28f, -16.09f, -13.14f, -9.02f, -12.05f, -13.76f, -10.15f, -12.72f, -17.38f, -13.88f, -10.57f, -12.58f, -10.73f, -13.67f, -15.12f, -14.61f, -14.37f, -12.53f, -16.37f, -18.47f, -22.67f, -22.69f, -26.11f, -30.41f, -35.67f, -42.13f, -189.17f },
                new float[] { -68.23f, -58.91f, -39.86f, -26.3f, -24.63f, -16.8f, -13.23f, -11.02f, -8.76f, -8.17f, -10.25f, -11.75f, -12.23f, -12.74f, -12.88f, -15.05f, -16.93f, -16.77f, -16.31f, -17.83f, -16.4f, -18.67f, -13.31f, -17.25f, -20f, -23.55f, -24.08f, -27.37f, -31.16f, -194.02f },
                new float[] { -66.56f, -57.25f, -36.38f, -25.5f, -16.46f, -8.14f, -11.51f, -10.17f, -9.96f, -11.16f, -12.11f, -13.83f, -14.23f, -15.39f, -13.97f, -15.37f, -15.89f, -14.92f, -13.29f, -15.17f, -15.36f, -17.39f, -19.73f, -20.26f, -19.68f, -19.04f, -20.09f, -27.62f, -35.99f, -185.51f },
                new float[] { -73.58f, -66.92f, -39.35f, -23.35f, -18.81f, -9.98f, -9.17f, -6.71f, -10.25f, -8.95f, -12.21f, -13.46f, -16.77f, -15.62f, -14.25f, -15.39f, -14.97f, -16.59f, -18.18f, -19.68f, -21.9f, -21.63f, -23.36f, -28.32f, -29.69f, -28.84f, -26.35f, -28.81f, -32.7f, -190.76f },
                new float[] { -61.11f, -46.29f, -28.88f, -18.46f, -12.98f, -4.91f, -8.41f, -9.17f, -12.34f, -13.69f, -16.85f, -16.93f, -15.81f, -17.86f, -19.23f, -20.19f, -22.5f, -24.52f, -22.67f, -21.4f, -19.92f, -20.64f, -22.62f, -23.82f, -20.37f, -17.01f, -16.72f, -16.17f, -18.31f, -188.8f },
            };
            private static readonly double[] Hz = { 40, 50, 63, 80, 100, 125, 160, 200, 250, 315, 500, 1000 };

            // una fuente estereo de prueba: dos tonos graves, uno medio y ruido (la misma cada vez)
            private sealed class Fuente : ISampleProvider
            {
                private int c; private readonly int total; private uint s = 1;
                internal Fuente(double seg) { total = (int)(seg * 44100); }
                public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
                public int Read(Span<float> d)
                {
                    int n = Math.Min(d.Length / 2, total - c);
                    for (int i = 0; i < n; i++, c++)
                    {
                        s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                        double v = 0.2 * Math.Sin(2 * Math.PI * 70 * c / 44100.0) + 0.1 * Math.Sin(2 * Math.PI * 140 * c / 44100.0) + 0.1 * Math.Sin(2 * Math.PI * 900 * c / 44100.0) + 0.02 * ((s >> 8) / 8388608.0 - 1.0);
                        d[2 * i] = d[2 * i + 1] = (float)v;
                    }
                    return n * 2;
                }
                public int Read(float[] b, int o, int cuantos) { return Read(b.AsSpan(o, cuantos)); }
            }
            private static float[] Saca(ISampleProvider x, int muestras, int bloque = 2048)
            {
                float[] r = new float[muestras]; int h = 0;
                while (h < muestras) { int n = x.Read(r, h, Math.Min(bloque, muestras - h)); if (n <= 0) break; h += n; }
                return r;
            }

            internal static int Corre(string[] a)
            {
                if (!RocolaOs.Activo) { Console.Error.WriteLine("falta ROCOLA_OS=1"); return 2; }
                string[] claves = { RocolaOsGrave.KLimpio, RocolaOsGrave.KGrado, RocolaOsGrave.KNota, RocolaOsGrave.KNotaHz, RocolaOsGrave.KNotaCuanto, RocolaOsGrave.KCallaBajo, RocolaOsBillar2.KBajo, RocolaOsTecnicas.KTono };
                string[] antes = new string[claves.Length];
                for (int i = 0; i < claves.Length; i++) antes[i] = RocolaOs.Ajuste(claves[i]);
                bool local = localAuto;
                try
                {
                    localAuto = true; RocolaOsGrave.Suelta(); RocolaOsGrave.ForzarNoche = false;
                    Claves(); Apagado(); Curvas(); Huella(); Ganancia(); Con25(); Renglon(); Otras(); Disco(); AlMomento(); Noche(); Gasto();
                }
                finally
                {
                    for (int i = 0; i < claves.Length; i++) RocolaOs.PonAjuste(claves[i], antes[i]);
                    localAuto = local; RocolaOsGrave.Suelta(); RocolaOsGrave.ForzarNoche = null;
                }
                Console.WriteLine(bien + " bien, " + mal + " mal");
                return mal == 0 ? 0 : 1;
            }

            private static void Pon(bool limpio, int grado, bool nota, int hz, int cuanto)
            {
                RocolaOs.PonAjuste(RocolaOsGrave.KLimpio, limpio ? "1" : "0");
                RocolaOs.PonAjuste(RocolaOsGrave.KGrado, grado.ToString(CultureInfo.InvariantCulture));
                RocolaOs.PonAjuste(RocolaOsGrave.KNota, nota ? "1" : "0");
                RocolaOs.PonAjuste(RocolaOsGrave.KNotaHz, hz.ToString(CultureInfo.InvariantCulture));
                RocolaOs.PonAjuste(RocolaOsGrave.KNotaCuanto, cuanto.ToString(CultureInfo.InvariantCulture));
            }

            private static void Claves()
            {
                RocolaOsClave[] ks = RocolaOsTecnicas.Claves();
                Func<string, string> fab = n => { foreach (RocolaOsClave k in ks) if (k.Nombre == n) return k.DeFabrica; return null; };
                Si("las seis claves declaradas; APAGADAS de fabrica, grado y nota en poco, sin nota buscada", fab("grave_limpio") == "0" && fab("grave_limpio_grado") == "0" && fab("grave_nota") == "0" && fab("grave_nota_hz") == "0" && fab("grave_nota_cuanto") == "0" && fab("grave_calla_bajo") == "0");
                RocolaOs.PonAjuste(RocolaOsGrave.KNotaHz, "100");
                bool no = !RocolaOs.PonAjuste(RocolaOsGrave.KNotaHz, "51") && !RocolaOs.PonAjuste(RocolaOsGrave.KNotaHz, "0100");
                Si("la nota solo acepta las de la lista (51 no vale)", no && RocolaOsGrave.NotaHz == 100);
            }

            private static void Apagado()
            {
                Pon(false, 1, false, 0, 1);
                Si("todo apagado: sin firma, sin pieza y sin biquads", RocolaOsGrave.Firma() == "" && !RocolaOsGrave.Activo && RocolaOsGraveLimpio.Crea(new Fuente(1), Casos[5]) == null && RocolaOsGrave.PicoDb(Casos[5], 44100) == 0.0);
                Pon(false, 1, true, 0, 1);
                Si("la nota encendida sin buscar no hace nada", RocolaOsGrave.Firma() == "" && RocolaOsGraveLimpio.Crea(new Fuente(1), Casos[5]) == null);
                Pon(true, 1, false, 0, 1);
                Si("encendido: hay pieza en la cargada; en la que no trae de mas y sin tercios, no", RocolaOsGraveLimpio.Crea(new Fuente(1), Casos[5]) != null && RocolaOsGraveLimpio.Crea(new Fuente(1), Casos[0]) == null && RocolaOsGraveLimpio.Crea(new Fuente(1), null) == null);
            }

            private static void Curvas()
            {
                // las curvas del prototipo (a 44,1 kHz), 0,05 dB
                var curvas = new (string que, RocolaOsBq b, double[] v)[]
                {
                    ("nota de 100 en -8", RocolaOsBq.Campana(100, -8, 3, 44100), new double[] { -0.22, -0.42, -0.95, -2.9, -8, -2.9, -0.92, -0.42, -0.22, -0.12, -0.04, -0.01 }),
                    ("nota de 63 en -12", RocolaOsBq.Campana(63, -12, 3, 44100), new double[] { -1.63, -4.3, -12, -4.13, -1.58, -0.74, -0.37, -0.21, -0.13, -0.08, -0.03, -0.01 }),
                    ("estante de -5", RocolaOsBq.EstanteGrave(160, -5, 44100), new double[] { -4.98, -4.95, -4.88, -4.69, -4.31, -3.62, -2.5, -1.48, -0.74, -0.33, -0.05, 0 }),
                };
                foreach (var c in curvas)
                {
                    double peor = 0; for (int i = 0; i < Hz.Length; i++) peor = Math.Max(peor, Math.Abs(c.b.MagDb(Hz[i], 44100) - c.v[i]));
                    Si("la curva " + c.que + " es la del prototipo (peor " + N(peor, "0.000") + " dB)", peor <= 0.05);
                }
                double pr = 0, pb = 0;
                for (int i = 0; i < Casos.Length; i++)
                {
                    pr = Math.Max(pr, Math.Abs(RocolaOsGrave.Razon(Casos[i]) - Esperado[i][0]));
                    for (int g = 0; g < 3; g++) pb = Math.Max(pb, Math.Abs(RocolaOsGrave.BajaEstante(Casos[i], g, 44100) - Esperado[i][1 + g]));
                }
                Si("la razon grave/voz de 6 canciones (peor " + N(pr, "0.000") + " dB)", pr <= 0.05);
                Si("lo que baja el estante en poco, medio y mucho (peor " + N(pb, "0.000") + " dB)", pb <= 0.05);
                Si("sin tercios, sin estante", RocolaOsGrave.BajaEstante(null, 1, 44100) == 0.0);
                Pon(true, 1, true, 100, 1);
                double baja; RocolaOsBq[] b3 = RocolaOsGrave.Biquads(Casos[5], 44100, out baja);
                RocolaOsBq[] b0 = RocolaOsGrave.Biquads(null, 44100, out double baja0);
                Si("con todo: estante y nota (sin corte); sin tercios: solo la nota", b3.Length == 2 && baja == 9.0 && b0.Length == 1 && baja0 == 0.0);
                bool nunca = true;
                for (int g = 0; g < 3; g++) for (int n = 0; n < 3; n++) foreach (int f in RocolaOsGrave.NotasHz)
                {
                    Pon(true, g, f > 0, f, n);
                    foreach (double v in RocolaOsGrave.CurvaDb(Casos[5], 44100, RocolaOsHzTercios())) if (v > 1e-9) nunca = false;
                }
                Si("la pieza nunca sube nada en ninguna frecuencia (3 grados, 3 cuanto, todas las notas)", nunca);
            }

            private static void Huella()
            {
                Pon(false, 1, false, 0, 1);
                string h = RocolaOsBillar2.Huella(); bool igual = true;
                foreach (bool l in new[] { false, true }) for (int g = 0; g < 3; g++) foreach (bool n in new[] { false, true }) foreach (int f in new[] { 0, 63, 200 }) for (int c = 0; c < 3; c++)
                { Pon(l, g, n, f, c); if (RocolaOsBillar2.Huella() != h) igual = false; }
                Si("la huella de la B es la misma con las cinco claves en cualquier valor", igual);
            }

            private static void Ganancia()
            {
                RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Tasa = 44100 };
                int[] eq = { -7, -9, -9, -3, -3, -1, 2, 3, 3, 0 };   // el del billar del dueno (medios dB)
                double[] hzT = RocolaOsHzTercios();
                double peorDl = 0, peorOt = 0, peorRef = 0, peorNoche = -99; bool iguales = true, noSube = true;
                float nocheAntes = RocolaOsGravesNocheDb;
                for (int i = 0; i < Casos.Length; i++)
                {
                    float[] T = Casos[i];
                    for (int g = 0; g < 2; g++)
                    {
                        Pon(true, g, false, 0, 0);
                        double solo = RocolaOsDeltaL(T, RocolaOsGrave.CurvaDb(T, 44100, hzT), 44100, 'B');
                        peorRef = Math.Max(peorRef, Math.Abs(solo - Esperado[i][4 + g]));
                    }
                    Pon(true, 1, false, 0, 0);
                    double[] c = RocolaOsGrave.CurvaDb(T, 44100, hzT), e = EcualizadorDueno.Respuesta(eq, 44100, hzT), junta = new double[c.Length];
                    bool hay = RocolaOsGrave.PicoDb(T, 44100) > 0;
                    for (int k = 0; k < c.Length; k++) junta[k] = c[k] + e[k];
                    double dl, dtp, ot, sin, sinDtp, sinOt, dlN, dtpN, otN;
                    RocolaOsDespuesCon(r, eq, T, -1.0, null, out dl, out dtp, out ot);
                    Pon(false, 1, false, 0, 0);
                    RocolaOsDespuesCon(r, eq, T, -1.0, null, out sin, out sinDtp, out sinOt);
                    if (!hay) { if (dl != sin || dtp != sinDtp || ot != sinOt) iguales = false; continue; }
                    peorDl = Math.Max(peorDl, Math.Abs(dl - RocolaOsDeltaL(T, junta, 44100, 'B')));
                    peorOt = Math.Max(peorOt, Math.Abs(ot - RocolaOsGrave.PicoEstanteDb(RocolaOsGrave.BajaEstante(T, 1, 44100))));
                    // de noche la ganancia no sube por la pieza: la sonoridad contada no queda por debajo de la de sin ella
                    Pon(true, 1, false, 0, 0);
                    RocolaOsGravesNocheDb = 8f;
                    RocolaOsDespuesCon(r, eq, T, -1.0, null, out dlN, out dtpN, out otN);
                    RocolaOsGravesNocheDb = nocheAntes;
                    if (dlN < sin - 1e-9) noSube = false;
                    for (int k = 0; k < hzT.Length; k++) if (hzT[k] >= 39 && hzT[k] <= 181) peorNoche = Math.Max(peorNoche, c[k] + (sin - dlN));
                }
                Si("la sonoridad de cada cancion como en el prototipo con el estante solo (peor " + N(peorRef, "0.000") + " LU)", peorRef <= 0.05);
                Si("la que no trae de mas: la cuenta de siempre, bit a bit", iguales);
                Si("con la pieza, UNA sola curva (ecualizador + grave) (peor " + N(peorDl, "0.000") + " LU)", peorDl < 1e-9);
                Si("pico: lo reservado sigue a lo que baja el estante", peorOt < 1e-9);
                Si("la reserva: 0,3 dB con 0,8 de baja, 1,1 con 6 y como mucho 1,5", Math.Abs(RocolaOsGrave.PicoEstanteDb(0.8) - 0.32) < 1e-9 && Math.Abs(RocolaOsGrave.PicoEstanteDb(6) - 1.1) < 1e-9 && RocolaOsGrave.PicoEstanteDb(9) == 1.5);
                Si("de noche la ganancia no sube por la pieza, y el grave hasta 180 Hz no queda mas fuerte que apagado (peor " + N(peorNoche) + " dB)", noSube && peorNoche <= 1e-9);
                Pon(false, 1, true, 100, 0);
                { double dl, dtp, ot; RocolaOsDespuesCon(r, eq, Casos[3], -1.0, null, out dl, out dtp, out ot); Si("pico: con la nota sola, +1 dB", Math.Abs(ot - 1.0) < 1e-9); }
                Pon(false, 1, true, 0, 0);
                double a1, b1, c1, a2, b2, c2;
                RocolaOsDespuesCon(r, eq, Casos[5], -1.0, null, out a1, out b1, out c1);
                Pon(false, 1, false, 0, 0);
                RocolaOsDespuesCon(r, eq, Casos[5], -1.0, null, out a2, out b2, out c2);
                Si("apagado (y la nota sin buscar): la cuenta de siempre, igual", a1 == a2 && b1 == b2 && c1 == c2 && c2 == 0.0);
                Pon(true, 1, true, 100, 0);
                RocolaOsReceta ra = new RocolaOsReceta { Cadena = 'A', Tasa = 44100 };
                RocolaOsDespuesCon(ra, eq, Casos[5], -1.0, null, out a1, out b1, out c1);
                Pon(false, 1, false, 0, 0);
                RocolaOsDespuesCon(ra, eq, Casos[5], -1.0, null, out a2, out b2, out c2);
                Si("la cadena A ni se entera", a1 == a2 && b1 == b2 && c1 == c2);
                // LA BANDA (tuba): notas graves de 40 a 100 Hz con sus armonicos y una melodia; en «poco» el estante no la deja flaca
                Pon(true, 0, false, 0, 0);
                float[] tuba = TerciosTuba();
                double baja = RocolaOsGrave.BajaEstante(tuba, 0, 44100);
                Si("banda (tuba): en «poco» el estante baja " + N(baja, "0.0") + " dB (no mas de 4)", baja <= 4.0);
            }
            // tercios (dB) de una banda de laboratorio: tuba en 1 y 3, caja de ritmo y melodia de metales
            private static float[] TerciosTuba()
            {
                double[] p = new double[RocolaOsMedidaNueva.Bandas];
                Action<double, double> suma = (hz, db) => { int k = (int)Math.Round(3 * Math.Log(hz / 1000.0, 2) + 16); if (k >= 0 && k < p.Length) p[k] += Math.Pow(10, db / 10); };
                foreach (double f in new[] { 55.0, 73.4, 82.4 }) for (int h = 1; h <= 8; h++) suma(f * h, -3.0 - 4.0 * (h - 1));
                foreach (double f in new[] { 440.0, 587.0, 880.0 }) for (int h = 1; h <= 8; h++) suma(f * h, -6.0 - 3.0 * (h - 1));
                for (int k = 0; k < p.Length; k++) p[k] += Math.Pow(10, -3.0);
                float[] t = new float[p.Length]; for (int k = 0; k < p.Length; k++) t[k] = (float)(10 * Math.Log10(p[k]));
                return t;
            }

            private static void Otras()
            {
                RocolaOs.PonAjuste(RocolaOsBillar2.KBajo, "1");
                Pon(false, 1, false, 0, 0); RocolaOs.PonAjuste(RocolaOsGrave.KCallaBajo, "0");
                string firma = RocolaOsBillar2FirmaVivo(0);
                bool s0 = RocolaOsBillar2.ParamsDeAjustes(0).BajoVirtual;
                Pon(true, 1, false, 0, 0);
                Si("«grave limpio» no calla el bajo virtual", RocolaOsBillar2.ParamsDeAjustes(0).BajoVirtual && RocolaOsBillar2FirmaVivo(0) == firma);
                RocolaOs.PonAjuste(RocolaOsGrave.KCallaBajo, "1");
                Si("su propio mando lo calla al sonar y la medida lo sigue contando", s0 && !RocolaOsBillar2.ParamsDeAjustes(0).BajoVirtual && RocolaOsBillar2.ParamsDeAjustes(1).BajoVirtual);
                Si("y tambien al momento (la firma del tramo del billar cambia)", RocolaOsBillar2FirmaVivo(0) != firma);
                RocolaOs.PonAjuste(RocolaOsGrave.KCallaBajo, "0");
                float[] td = { 2f, -1f, 1f, 0.5f, 0f, -0.5f, 1f, 1f };
                float[] sg = RocolaOsGrave.SinGrave(td);
                Si("la 25: con grave limpio se quita lo que SUBIA en 50 y 158 Hz y lo que bajaba se queda (en una copia)", sg[0] == 0f && sg[1] == -1f && sg[2] == 1f && td[0] == 2f);
                Pon(false, 1, false, 0, 0);
                Si("la 25: apagado, el mismo pedido", ReferenceEquals(RocolaOsGrave.SinGrave(td), td));
                int? volAntes = RocolaOsTecnicasB.ForzarVolumenDb, nivAntes = RocolaOsTecnicasB.ForzarNivel;
                try
                {
                    RocolaOsTecnicasB.ForzarVolumenDb = -20; RocolaOsTecnicasB.ForzarNivel = null;
                    double g0, ag0, g1, ag1;
                    RocolaOsCurvaVolumen.Objetivos(44100, 30, out g0, out ag0);
                    Pon(true, 1, false, 0, 0);
                    RocolaOsCurvaVolumen.Objetivos(44100, 30, out g1, out ag1);
                    Si("la 5 con el volumen en -20: antes sube grave (" + N(g0) + " dB); con grave limpio no, y los agudos igual", g0 > 1.0 && g1 == 0.0 && ag1 == ag0);
                }
                finally { RocolaOsTecnicasB.ForzarVolumenDb = volAntes; RocolaOsTecnicasB.ForzarNivel = nivAntes; }
            }

            private static void Disco()
            {
                Pon(true, 1, true, 100, 2);
                int n = 44100 * 2;
                float[] entero = Saca(RocolaOsGraveLimpio.Crea(new Fuente(1), Casos[4]), n);
                Fuente f = new Fuente(1);
                RocolaOsGraveLimpio p1 = RocolaOsGraveLimpio.Crea(f, Casos[4]), p2 = RocolaOsGraveLimpio.Crea(f, Casos[4]);
                float[] a = Saca(p1, n / 2);
                p2.Sigue(p1);
                float[] b = Saca(p2, n / 2);
                double peor = 0; for (int i = 0; i < n / 2; i++) peor = Math.Max(peor, Math.Abs(b[i] - entero[n / 2 + i]));
                Si("disco continuo: la pista siguiente sigue los filtros (peor " + peor.ToString("e1", CultureInfo.InvariantCulture) + ")", peor == 0.0);
            }

            private static bool Cambia(RocolaOsVivoTramo w, System.Collections.Generic.List<float> salida)
            {
                RocolaOsVivo.Cambio();
                float[] b = new float[2048];
                w.Mira();
                long fin = Environment.TickCount64 + 5000;
                while (!w.HayLista && Environment.TickCount64 < fin) Thread.Sleep(5);
                bool lista = w.HayLista;
                for (int k = 0; k < 30; k++) { int n = w.Read(b, 0, b.Length); for (int i = 0; i < n; i++) salida.Add(b[i]); }   // (el paso de 0,3 s y algo mas)
                return lista;
            }
            private static void AlMomento()
            {
                Pon(false, 1, false, 0, 1);
                RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, GraveTercios = Casos[4] };
                ISampleProvider x = RocolaOsGravePon(new Fuente(30), r);
                RocolaOsVivoTramo w = x as RocolaOsVivoTramo;
                if (w == null) { Si("el tramo «grave» va envuelto", false); return; }
                float[] original = Saca(new Fuente(30), 44100 * 2 * 20);
                var sale = new System.Collections.Generic.List<float>();
                sale.AddRange(Saca(x, 44100 * 2));
                bool igual = true; for (int i = 0; i < sale.Count; i++) if (sale[i] != original[i]) igual = false;
                Si("al momento, apagado: sale bit a bit lo que entra y no hay pieza en la receta", igual && r.Piezas.Count == 0);
                Pon(true, 1, false, 0, 1);
                bool l1 = Cambia(w, sale);
                int tras1 = sale.Count;
                sale.AddRange(Saca(x, 44100 * 2));
                // lo que deberia sonar: la misma pieza sobre todo desde el principio
                float[] ref1 = Saca(RocolaOsGraveLimpio.Crea(new Fuente(30), Casos[4]), sale.Count);
                double p1 = 0; for (int i = tras1; i < sale.Count; i++) p1 = Math.Max(p1, Math.Abs(sale[i] - ref1[i]));
                Si("al encender a media cancion, pasa a la pieza (diferencia tras el paso " + p1.ToString("e1", CultureInfo.InvariantCulture) + ")", l1 && p1 < 1e-3);
                Pon(true, 1, true, 71, 2);
                bool l2 = Cambia(w, sale);
                sale.AddRange(Saca(x, 44100));
                Pon(false, 1, false, 0, 1);
                bool l3 = Cambia(w, sale);
                int tras3 = sale.Count;
                sale.AddRange(Saca(x, 44100 * 2));
                double p3 = 0; for (int i = tras3; i < sale.Count; i++) p3 = Math.Max(p3, Math.Abs(sale[i] - original[i]));
                Si("mover la nota y apagar tambien pasan al momento; apagado vuelve a salir lo que entra", l2 && l3 && p3 == 0.0);
                // sin escalon: el mayor salto entre muestras no pasa del de la fuente
                double s0 = 0, s1 = 0;
                for (int i = 2; i < sale.Count; i += 2) { s1 = Math.Max(s1, Math.Abs(sale[i] - sale[i - 2])); s0 = Math.Max(s0, Math.Abs(original[i] - original[i - 2])); }
                Si("sin escalon en ningun paso (mayor salto " + N(s1, "0.0000") + ", el de la fuente " + N(s0, "0.0000") + ")", s1 <= s0 * 1.05);
                RocolaOsReceta rm = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, Midiendo = true, GraveTercios = Casos[4] };
                Pon(true, 2, true, 63, 2);
                Fuente fm = new Fuente(1);
                Si("midiendo no se pone la pieza (la medida no la lleva)", ReferenceEquals(RocolaOsGravePon(fm, rm), fm) && rm.Piezas.Count == 0);
            }

            // lo que la medida en vivo deja en la cola (null: nada)
            private static RocolaOsMedidaNueva SeGuarda(char cadena, string ruta)
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                RocolaOsReceta r = new RocolaOsReceta { Cadena = cadena, Ruta = ruta, Tasa = 44100 };
                RocolaOsArmada arm = new RocolaOsArmada { Receta = r };
                arm.Vivo = new RocolaOsMedidorVivo(new Fuente(31));
                f.RocolaOsMedidaVivoPrepara(arm, r.Ruta, null, !ruta.EndsWith(".wav", StringComparison.Ordinal));
                RocolaOsMedidaNueva m, hay = null; while (RocolaOsMedidaTrabajo.Vivas.TryDequeue(out m)) { }
                float[] b = new float[8192]; while (arm.Vivo.Read(b, 0, b.Length) > 0) { }
                while (RocolaOsMedidaTrabajo.Vivas.TryDequeue(out m)) if (m.Ruta == r.Ruta && m.Cadena == cadena) hay = m;
                return hay;
            }
            private static void Noche()
            {
                float antes = RocolaOsGravesNocheDb;
                string tuya = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rocola-prueba-grave-" + Environment.ProcessId + ".wav");
                const string sp = "spotify:track:pruebagrave";
                try
                {
                    System.IO.File.WriteAllBytes(tuya, new byte[64]);
                    RocolaOsGravesNocheDb = 0f;
                    RocolaOsMedidaNueva dia = SeGuarda('B', sp);
                    Si("de dia la medida en vivo de la B se guarda, sin marca", dia != null && dia.HuellaB == RocolaOsCadenaB.HuellaAhora && SeGuarda('B', tuya) != null);
                    Si("la de dia no se vuelve a medir", !RocolaOsMedidaDeNocheSeRehace(new RocolaOsReceta { Cadena = 'B', Medida = dia }));
                    RocolaOsGravesNocheDb = 8f;
                    RocolaOsMedidaNueva noche = SeGuarda('B', sp);
                    Si("de noche la de Spotify se guarda MARCADA y vale", noche != null && noche.HuellaB == RocolaOsCadenaB.HuellaAhora + RocolaOsMedidaTabla.MarcaNoche && RocolaOsMedidaTabla.HuellaVale(noche.HuellaB));
                    Si("de noche la de lo tuyo no se guarda (la mide la cola)", SeGuarda('B', tuya) == null);
                    Si("la de la A, como siempre", SeGuarda('A', sp) != null);
                    RocolaOsReceta rn = new RocolaOsReceta { Cadena = 'B', Medida = noche };
                    Si("la marcada no se vuelve a medir de noche", !RocolaOsMedidaDeNocheSeRehace(rn));
                    RocolaOsGravesNocheDb = 0f;
                    Si("y de dia si", RocolaOsMedidaDeNocheSeRehace(rn));
                }
                finally { RocolaOsGravesNocheDb = antes; try { System.IO.File.Delete(tuya); } catch { } }
            }

            // el renglon de la hoja: que le hace a la que suena
            private static void Renglon()
            {
                Pon(true, 1, false, 0, 0);
                string a = UnicaGraveTexto(null), b = UnicaGraveTexto(new RocolaOsReceta { Cadena = 'B', Tasa = 44100 }), c = UnicaGraveTexto(new RocolaOsReceta { Cadena = 'B', Tasa = 44100, GraveTercios = Casos[0] }),
                    d = UnicaGraveTexto(new RocolaOsReceta { Cadena = 'B', Tasa = 44100, GraveTercios = Casos[3] });
                Si("el renglon de la hoja: nada sin cancion; sin medir; no trae de mas; cuanto baja (" + d + ")", a == "" && b.Contains("sin medir") && c.Contains("no trae") && d.EndsWith(RocolaOsDudas59.Va ? "baja el grave 2.6 dB." : "baja el grave 2,6 dB.", StringComparison.Ordinal));
            }

            // CON LA TECNICA 25: la curva entera (ecualizador + tono + grave + ganancia) de 40 a 180 Hz nunca queda mas alta que apagado, y de noche la ganancia no sube
            private static void Con25()
            {
                float[][] pedidos =
                {
                    new float[] { 3f, -1f, 0f, 0f, 0f, 0f, 0f, 0f }, new float[] { 2.5f, 2f, -1f, 0f, 1f, 0f, 0f, 0f }, new float[] { -2f, -3f, 1f, 1f, 0f, 0f, 1f, 0f },
                    new float[] { 3f, 3f, 3f, 2f, 0f, -1f, -2f, -3f }, new float[] { -1f, 2f, -3f, 0f, 0f, 1f, 2f, 3f },
                };
                int[] eq = { -7, -9, -9, -3, -3, -1, 2, 3, 3, 0 };
                double[] hzT = RocolaOsHzTercios(), hz = new double[60];
                for (int i = 0; i < hz.Length; i++) hz[i] = 40.0 * Math.Pow(180.0 / 40.0, i / 59.0);
                float nocheAntes = RocolaOsGravesNocheDb;
                double peorDia = -99, peorNoche = -99, subeNoche = -99; int cuantos = 0;
                try
                {
                    foreach (bool noche in new[] { false, true }) for (int i = 0; i < Casos.Length; i++) foreach (float[] p in pedidos) for (int g = 0; g < 3; g++) foreach (bool nota in new[] { false, true })
                    {
                        float[] T = Casos[i];
                        RocolaOsGravesNocheDb = noche ? 8f : 0f;
                        Pon(false, g, false, 0, 0);
                        RocolaOsReceta r0 = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, TonoEnteroDb = p, TonoDb = RocolaOsGrave.SinGrave(p) };
                        double dl0, dtp0, ot0; RocolaOsDespuesCon(r0, eq, T, -1.0, null, out dl0, out dtp0, out ot0);
                        Pon(true, g, nota, nota ? 100 : 0, 1);
                        RocolaOsReceta r1 = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, TonoEnteroDb = p, TonoDb = RocolaOsGrave.SinGrave(p) };
                        double dl1, dtp1, ot1; RocolaOsDespuesCon(r1, eq, T, -1.0, null, out dl1, out dtp1, out ot1);
                        double[] a = TonoParejoRespuesta(TonoParejoGanancias(r0.TonoDb, 44100), 44100, hz), b = TonoParejoRespuesta(TonoParejoGanancias(r1.TonoDb, 44100), 44100, hz), c = RocolaOsGrave.CurvaDb(T, 44100, hz);
                        // (una que la limita el nivel y otra que la limita el techo)
                        foreach (var lt in new[] { (l: -10.0, tp: -12.0), (l: -30.0, tp: 2.0), (l: -16.0, tp: -1.0) })
                        {
                            double g0 = RocolaOsG(lt.l + dl0, lt.tp + dtp0), g1 = RocolaOsG(lt.l + dl1, lt.tp + dtp1);
                            double peor = -99; for (int k = 0; k < hz.Length; k++) peor = Math.Max(peor, (b[k] + c[k] + g1) - (a[k] + g0));
                            if (noche) { peorNoche = Math.Max(peorNoche, peor); subeNoche = Math.Max(subeNoche, g1 - g0); } else peorDia = Math.Max(peorDia, peor);
                            cuantos++;
                        }
                    }
                }
                finally { RocolaOsGravesNocheDb = nocheAntes; }
                Si("con la 25, de dia, de 40 a 180 Hz nunca mas alto que apagado (" + cuantos + " casos; peor " + N(peorDia, "0.000") + " dB)", peorDia <= 0.02);
                Si("con la 25, de noche tampoco (peor " + N(peorNoche, "0.000") + " dB) y la ganancia no sube (peor " + N(subeNoche, "0.000") + " dB)", peorNoche <= 0.02 && subeNoche <= 1e-9);
            }

            // EL GASTO por bloque de 1 024 cuadros (ms de maquina de pruebas, no del A4) y sin pedir memoria
            private static void Gasto()
            {
                Pon(false, 1, false, 0, 1);
                RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes(1);
                RocolaOsBillar2Diseno conBv = RocolaOsBillar2Diseno.Para(44100, p);
                p.BajoVirtual = false;
                RocolaOsBillar2Diseno sinBv = RocolaOsBillar2Diseno.Para(44100, p);
                double fuente = Mide(() => new Fuente(600), out long a0);
                double tramoCon = Mide(() => new RocolaOsBillar2Tramo(new Fuente(600), conBv, false, null), out long a1);
                double tramoSin = Mide(() => new RocolaOsBillar2Tramo(new Fuente(600), sinBv, false, null), out long a2);
                RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, GraveTercios = Casos[4] };
                double apag = Mide(() => RocolaOsGravePon(new Fuente(600), r), out long a3);
                Pon(true, 1, true, 100, 1);
                double pieza = Mide(() => RocolaOsGraveLimpio.Crea(new Fuente(600), Casos[4]), out long a4);
                double envu = Mide(() => RocolaOsGravePon(new Fuente(600), r), out long a5);
                Console.WriteLine("  gasto por bloque de 1024 cuadros (23,2 ms de musica), en microsegundos:");
                Console.WriteLine("    la fuente de prueba sola " + N(fuente, "0.0") + "; tramo del billar con bajo virtual " + N(tramoCon - fuente, "0.0") + ", sin el " + N(tramoSin - fuente, "0.0"));
                Console.WriteLine("    tramo «grave» apagado (solo el anillo) " + N(apag - fuente, "0.0") + "; la pieza con 2 filtros " + N(pieza - fuente, "0.0") + "; envuelta y encendida " + N(envu - fuente, "0.0"));
                Si("no pide memoria por bloque (apagado " + a3 + " B, la pieza " + a4 + " B, envuelta " + a5 + " B en 2000 bloques)", a3 == 0 && a4 == 0 && a5 == 0);
            }
            private static double Mide(Func<ISampleProvider> arma, out long bytes)
            {
                double mejor = double.MaxValue; bytes = 0;
                for (int v = 0; v < 3; v++)
                {
                    ISampleProvider x = arma(); float[] b = new float[2048];
                    for (int i = 0; i < 100; i++) x.Read(b, 0, b.Length);
                    long m0 = GC.GetAllocatedBytesForCurrentThread();
                    long t0 = Stopwatch.GetTimestamp();
                    for (int i = 0; i < 2000; i++) x.Read(b, 0, b.Length);
                    double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
                    bytes = GC.GetAllocatedBytesForCurrentThread() - m0;
                    mejor = Math.Min(mejor, ms * 1000.0 / 2000.0);
                }
                return mejor;
            }
        }
    }
}
