// `rocola-xp --prueba-cn-calculo [maqueta.json]`: LAS CUENTAS DEL CIELO NUEVO contra los numeros de la maqueta (Pruebas/RocolaOs/cielo-nuevo/maqueta.json,
// sacados con node), el clima de ROCOLA_CLIMA contra los seis climas de la maqueta, sin escalones (24 h de minuto en minuto y de un clima a otro), sin memoria
// nueva por cuadro, y cuanto tardan el cuadro y el hilo de fondo. Sin tarjeta ni rocola.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsCn59CalculoPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-cn-calculo", Corre); }

        private const double Lat = 20.67, Lon = -103.35;
        private static int malas;
        private static void Di(bool bien, string que) { if (!bien) malas++; Console.WriteLine((bien ? "BIEN " : "MAL  ") + que); }
        private static string F(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }
        private static DateTime Utc(double h) { return new DateTime(2026, 12, 24, 6, 0, 0, DateTimeKind.Utc).AddHours(h); }

        private static RocolaOsCnClima ClimaDe(JsonElement c)
        {
            return new RocolaOsCnClima { Cu = c.GetProperty("cu").GetDouble(), Es = c.GetProperty("es").GetDouble(), Gr = c.GetProperty("gr").GetDouble(), Ci = c.GetProperty("ci").GetDouble(),
                Ll = c.GetProperty("ll").GetDouble(), Ne = c.GetProperty("ne").GetDouble(), Ha = c.GetProperty("ha").GetDouble(), Vi = c.GetProperty("vi").GetDouble() };
        }
        private static RocolaOsCnEntrada Entrada(double h, RocolaOsCnAstros a, RocolaOsCnClima c)
        {
            return new RocolaOsCnEntrada { A = a, Lst = RocolaOsCn.Sideral(Utc(h), Lon), Hora = h, Lat = Lat, T = 20, Dt = .1, Ho = 915.0 / 1024 - .012, Oscuro = .1, Agua = -1,
                DirX = -1, Ancho = 1280, Alto = 1024, C = c };
        }
        private static float[] Vec(JsonElement u, string n)
        {
            JsonElement v = u.GetProperty(n); float[] r = new float[v.GetArrayLength()]; int i = 0;
            foreach (JsonElement x in v.EnumerateArray()) r[i++] = (float)x.GetDouble();
            return r;
        }

        internal static int Corre(string[] a)
        {
            string ruta = a.Length > 0 ? a[0] : "Pruebas/RocolaOs/cielo-nuevo/maqueta.json";
            Maqueta(ruta);
            Climas();
            SinEscalones();
            Cuestas();
            HiloYMusica();
            Vivo();
            Console.WriteLine(malas == 0 ? "TODO BIEN" : "FALLAN " + malas);
            return malas == 0 ? 0 : 1;
        }

        private static void Maqueta(string ruta)
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(ruta));
            var aire = new RocolaOsCnAire(); var j = new RocolaOsCnJuego(); var c = new RocolaOsCnCuadro(); var lz = new RocolaOsCnLuz();
            int casos = 0, valores = 0, fuera = 0; double peor = 0; string peorQue = "";
            var porCampo = new Dictionary<string, double>();
            double difSol = 0, difSolAz = 0, difLuna = 0, difLunaAz = 0, difFase = 0;
            void Compara(string n, double mio, double suyo, string donde)
            {
                valores++;
                double d = Math.Abs(mio - suyo), tol = Math.Max(.01, .02 * Math.Abs(suyo)), r = d / tol;
                if (r > peor) { peor = r; peorQue = donde + " " + n + " mio " + F(mio) + " maqueta " + F(suyo); }
                if (!porCampo.TryGetValue(n, out double antes) || r > antes) porCampo[n] = r;
                if (d > tol) { fuera++; if (fuera <= 12) Console.WriteLine("     fuera: " + donde + " " + n + " mio " + F(mio) + " maqueta " + F(suyo)); }
            }
            foreach (JsonElement e in doc.RootElement.EnumerateArray())
            {
                casos++;
                double h = e.GetProperty("hora").GetDouble(); string nombre = e.GetProperty("clima").GetString();
                JsonElement ma = e.GetProperty("astros"), u = e.GetProperty("u"), lj = e.GetProperty("luz");
                var A = new RocolaOsCnAstros { AlSol = ma.GetProperty("alSol").GetDouble(), AzSol = ma.GetProperty("azSol").GetDouble(), AlLuna = ma.GetProperty("alLuna").GetDouble(),
                    AzLuna = ma.GetProperty("azLuna").GetDouble(), Fase = ma.GetProperty("fase").GetDouble(), Crece = ma.GetProperty("crece").GetBoolean() };
                // los astros del programa contra los de la maqueta (grados)
                RocolaOsCnAstros P = RocolaOsCn.Astros(Utc(h), Lat, Lon);
                difSol = Math.Max(difSol, Math.Abs(P.AlSol - A.AlSol) * 180 / Math.PI); difSolAz = Math.Max(difSolAz, Math.Abs(P.AzSol - A.AzSol) * 180 / Math.PI);
                difLuna = Math.Max(difLuna, Math.Abs(P.AlLuna - A.AlLuna) * 180 / Math.PI); difLunaAz = Math.Max(difLunaAz, Math.Abs(P.AzLuna - A.AzLuna) * 180 / Math.PI);
                difFase = Math.Max(difFase, Math.Abs(P.Fase - A.Fase));
                RocolaOsCnClima C = ClimaDe(e.GetProperty("C"));
                aire.Calcula(j, A.AlSol, A.AlLuna, C.Ha);
                RocolaOsCn.ReiniciaNubes();
                RocolaOsCn.Haz(Entrada(h, A, C), j, c, ref lz);
                string donde = h.ToString(CultureInfo.InvariantCulture) + " " + nombre;
                void V(string n, float[] mio, string uni) { float[] s = Vec(u, uni); for (int i = 0; i < s.Length && i < mio.Length; i++) Compara(n, mio[i], s[i], donde); }
                V("Cam", c.Cam, "C.uCam"); V("Sol", c.Sol, "C.uSol"); V("Luna", c.Luna, "C.uLun"); V("Astro", c.Astro, "N.uSol"); V("LuzNube", c.LuzNube, "N.uLa");
                V("Nube", c.Nube, "N.uCl"); V("Vi", c.Vi, "N.uVi"); V("TS", c.TS, "C.uTS"); V("TL", c.TL, "C.uTL"); V("CS", c.CS, "C.uCS"); V("CL", c.CL, "C.uCL");
                V("Az", c.Az, "C.uAz"); V("Ah", c.Ah, "C.uAh"); V("Ex", c.Ex, "C.uEx"); V("W", c.W, "C.uW"); V("Fa", c.Fa, "C.uFa");
                V("SolXy", c.SolXy, "C.uAs"); V("LunaXy", c.LunaXy, "C.uAl"); V("Eq", c.Eq, "C.uEq");
                if (u.TryGetProperty("E.uIn", out _)) { V("In", c.In, "E.uIn"); float[] es = Vec(u, "E.uS"), al = Vec(u, "E.uAl"); Compara("Estrellas", c.Estrellas, es[1], donde); Compara("LunaTapa", c.LunaTapa, al[2], donde); }
                float[] ac = Vec(u, "C.uAc"); Compara("Lluvia", c.Lluvia, ac[1], donde); Compara("Blanco", c.Blanco, ac[2], donde);
                Compara("Fase", c.Fase, Vec(u, "C.uRa")[3], donde); Compara("Horizonte", c.Horizonte, Vec(u, "C.uHo")[0], donde);
                // los cuadros de la boveda no se comparan (la tarjeta los lee): la luz de los demas si
                float[] col = Vec(lj, "c"), am = Vec(lj, "amb");
                Compara("LuzX", lz.X, lj.GetProperty("x").GetDouble(), donde); Compara("LuzY", lz.Y, lj.GetProperty("y").GetDouble(), donde);
                Compara("LuzR", lz.R, col[0], donde); Compara("LuzG", lz.G, col[1], donde); Compara("LuzB", lz.B, col[2], donde);
                Compara("LuzK", lz.K, lj.GetProperty("k").GetDouble(), donde);
                Compara("LuzAr", lz.Ar, am[0], donde); Compara("LuzAg", lz.Ag, am[1], donde); Compara("LuzAb", lz.Ab, am[2], donde);
                Compara("Dia", lz.Dia, lj.GetProperty("dia").GetDouble(), donde); Compara("Noche", lz.Noche, lj.GetProperty("noche").GetDouble(), donde);
                Compara("Tapado", lz.Tapado, lj.GetProperty("ta").GetDouble(), donde); Compara("SolGrados", lz.SolGrados, lj.GetProperty("sol").GetDouble(), donde);
            }
            Di(fuera == 0, "contra la maqueta: " + casos + " casos, " + valores + " valores, fuera de 2 % (o 0,01): " + fuera + "; el peor, " + F(peor) + " de su tolerancia (" + peorQue + ")");
            Console.WriteLine("     los astros del programa contra los de la maqueta (grados, el peor de las 8 horas): sol alto " + F(difSol) + ", avance " + F(difSolAz)
                + "; luna alto " + F(difLuna) + ", avance " + F(difLunaAz) + "; fase iluminada " + F(difFase));
        }

        // los tipos de ROCOLA_CLIMA contra los seis climas de la maqueta
        private static RocolaOsCnClima DeTipo(string tipo)
        {
            RocolaOsCieloMuestra m = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar(tipo));
            return RocolaOsCn.Clima(m.Bajas, m.Medias, m.Altas, m.Espesor, m.Desarrollo, m.LluviaMm, m.Bruma, m.Viento, m.Tormenta);
        }
        private static readonly string[] Tipos = { "despejado", "poco", "nublado", "lluvia", "tormenta", "neblina" };
        private static readonly double[][] DeMaqueta =
        {
            new double[] { .17, 0, 1.7, .30, 0, 0, .8, 1 }, new double[] { .44, 0, 2.0, .62, 0, 0, 1, 1.4 }, new double[] { 1.28, .86, 1.7, .8, 0, 0, 1.6, 1.6 },
            new double[] { 1.5, .9, 2.2, .8, .55, .16, 2.6, 2.6 }, new double[] { 1.36, .66, 3.2, .9, 1, .12, 2.6, 4.2 }, new double[] { .45, .7, 1.2, .35, 0, 1, 4.5, .4 },
        };
        private static void Climas()
        {
            string[] n = { "cu", "es", "gr", "ci", "ll", "ne", "ha", "vi" };
            for (int i = 0; i < Tipos.Length; i++)
            {
                RocolaOsCnClima c = DeTipo(Tipos[i]);
                double[] mio = { c.Cu, c.Es, c.Gr, c.Ci, c.Ll, c.Ne, c.Ha, c.Vi };
                string mal = "", todo = "";
                for (int k = 0; k < 8; k++)
                {
                    double s = DeMaqueta[i][k], tol = Math.Max(.05, .05 * Math.Abs(s));
                    todo += " " + n[k] + " " + F(mio[k]) + "/" + F(s);
                    if (Math.Abs(mio[k] - s) > tol) mal += " " + n[k];
                }
                Di(mal.Length == 0, "clima " + Tipos[i] + " (mio/maqueta):" + todo + (mal.Length > 0 ? " FUERA:" + mal : ""));
            }
        }

        // los campos que pinta el motor, puestos en fila (para medir escalones)
        private static void Fila(RocolaOsCnCuadro c, in RocolaOsCnLuz l, List<double> o)
        {
            o.Clear();
            foreach (float[] v in new[] { c.Sol, c.Luna, c.Astro, c.LuzNube, c.TL, c.Nube, c.W, c.Fa, c.SolXy, c.LunaXy })
                foreach (float x in v) o.Add(v == c.SolXy || v == c.LunaXy ? x < -5 ? double.NaN : Math.Max(-1, Math.Min(2, x)) : x);   // (detras de la camara: no cuenta)
            // la exposicion y los colores que se multiplican por ella se miran como se ven en la pantalla
            foreach (float[] v in new[] { c.TS, c.CS, c.CL, c.Az, c.Ah }) foreach (float x in v) o.Add(Math.Min(1, x * c.Ex[0]));
            o.Add(c.Ex[1]); o.Add(c.Ex[2] * c.Ex[0] * .001); o.Add(c.Estrellas); o.Add(c.Lluvia); o.Add(c.Blanco);
            o.Add(l.X); o.Add(l.Y); o.Add(l.R * l.K); o.Add(l.G * l.K); o.Add(l.B * l.K); o.Add(l.K);   // (el color de una luz apagada no se ve) o.Add(l.Ar); o.Add(l.Ag); o.Add(l.Ab);
        }
        private static double MayorSalto(List<double> a, List<double> b, out int donde)
        {
            double m = 0; donde = -1;
            for (int i = 0; i < a.Count; i++) { double d = Math.Abs(a[i] - b[i]); if (d > m) { m = d; donde = i; } }
            return m;
        }
        private static void SinEscalones()
        {
            var aire = new RocolaOsCnAire(); var j = new RocolaOsCnJuego(); var c = new RocolaOsCnCuadro(); var lz = new RocolaOsCnLuz();
            var ant = new List<double>(); var ahora = new List<double>();
            RocolaOsCnClima cl = DeTipo("poco");
            // 24 h de segundo en segundo (un escalon de verdad se ve entero en un segundo; algo que solo cambia deprisa, no), con las bovedas pedidas como en la rocola (la exposicion sola no: va a la par de su boveda; si los colores ya expuestos)
            double peor = 0; string donde = ""; bool primero = true; int rehechas = 0;
            for (int m = 0; m <= 24 * 3600; m++)
            {
                double h = m / 3600.0;
                RocolaOsCnAstros A = RocolaOsCn.Astros(Utc(h), Lat, Lon);
                if (double.IsNaN(j.AlS) || Math.Abs(A.AlSol - j.AlS) > RocolaOsCnHilo.PasoSol(A.AlSol) || Math.Abs(A.AlLuna - j.AlL) > .004) { aire.Calcula(j, A.AlSol, A.AlLuna, cl.Ha); rehechas++; }
                RocolaOsCn.Haz(Entrada(h % 24, A, cl), j, c, ref lz);
                Fila(c, lz, ahora);
                if (c.Fa[2] == 0) for (int i = 3; i < 6; i++) ahora[i] = double.NaN;   // (la luna bajo el horizonte no se ve: su rumbo da la vuelta por abajo)
                if (c.SolGrados < -18) for (int i = 0; i < 12; i++) if (i < 3 || i > 5) ahora[i] = double.NaN;   // (ni el sol de medianoche: ya no alumbra nada)
                if (!primero) { double d = MayorSalto(ant, ahora, out int i); if (d > peor) { peor = d; donde = "a las " + F(h) + " h (campo " + i + ")"; } }
                primero = false; (ant, ahora) = (ahora, ant);
            }
            Di(peor < .05, "24 h de segundo en segundo: el mayor cambio de un segundo al siguiente " + F(peor) + " " + donde + "; bovedas rehechas " + rehechas);
            // de un clima a otro, en 200 pasos (lo que hace el suavizado del clima en 3 s), de dia y de noche
            foreach (double h in new[] { 17.33, 23.0 })
            {
                RocolaOsCnAstros A = RocolaOsCn.Astros(Utc(h), Lat, Lon);
                double pc = 0; string dc = "";
                for (int t = 0; t + 1 < Tipos.Length; t++)
                {
                    RocolaOsCieloMuestra x = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar(Tipos[t])), y = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar(Tipos[t + 1]));
                    double brumaPuesta = -1; bool p1 = true;
                    for (int i = 0; i <= 200; i++)
                    {
                        float k = i / 200f;
                        RocolaOsCnClima C = RocolaOsCn.Clima(L(x.Bajas, y.Bajas, k), L(x.Medias, y.Medias, k), L(x.Altas, y.Altas, k), L(x.Espesor, y.Espesor, k), L(x.Desarrollo, y.Desarrollo, k),
                            L(x.LluviaMm, y.LluviaMm, k), L(x.Bruma, y.Bruma, k), L(x.Viento, y.Viento, k), L(x.Tormenta, y.Tormenta, k));
                        if (brumaPuesta < 0 || Math.Abs(C.Ha - brumaPuesta) > .3) { brumaPuesta = C.Ha; aire.Calcula(j, A.AlSol, A.AlLuna, brumaPuesta); }
                        RocolaOsCn.Haz(Entrada(h, A, C), j, c, ref lz);
                        Fila(c, lz, ahora);
                        if (!p1) { double d = MayorSalto(ant, ahora, out int q); if (d > pc) { pc = d; dc = Tipos[t] + " a " + Tipos[t + 1] + " paso " + i + " (campo " + q + ")"; } }
                        p1 = false; (ant, ahora) = (ahora, ant);
                    }
                }
                Di(pc < .25, "de un clima a otro a las " + F(h) + " h: el mayor cambio en un paso (de 200) " + F(pc) + " " + dc);
            }
        }
        private static float L(float a, float b, float k) { return a + (b - a) * k; }

        private static void Cuestas()
        {
            var aire = new RocolaOsCnAire(); var j = new RocolaOsCnJuego(); var c = new RocolaOsCnCuadro(); var lz = new RocolaOsCnLuz();
            RocolaOsCnAstros A = RocolaOsCn.Astros(Utc(18.13), Lat, Lon); RocolaOsCnClima cl = DeTipo("poco");
            aire.Calcula(j, A.AlSol, A.AlLuna, cl.Ha);
            var x = Entrada(18.13, A, cl);
            float[] bandas = new float[8]; for (int i = 0; i < 8; i++) bandas[i] = .5f;
            uint[] fecha = { 0xFFE23452, 0xFF34D678 };
            for (int i = 0; i < 2000; i++) { RocolaOsCn.Haz(x, j, c, ref lz); RocolaOsCn.Musica(true, .2f, true, 0xFFD77819, 0xFF23C3D2, fecha, true, 2, 1, .5, .0166, bandas, out _, out _); }
            var sw = new Stopwatch();
            long m0 = GC.GetAllocatedBytesForCurrentThread();
            sw.Start();
            const int N = 20000;
            for (int i = 0; i < N; i++)
            {
                x.T = i * .0166; RocolaOsCn.Haz(x, j, c, ref lz);
                RocolaOsCn.Musica(true, .2f, true, 0xFFD77819, 0xFF23C3D2, fecha, true, 2, 1, .5, .0166, bandas, out _, out _);
                RocolaOsCn.Astros(Utc(18.13 + i * 1e-4), Lat, Lon);   // (los astros son una vez por segundo: aqui cada vez, para lo peor)
            }
            sw.Stop();
            long mem = GC.GetAllocatedBytesForCurrentThread() - m0;
            double ms = sw.Elapsed.TotalMilliseconds / N;
            Di(mem == 0, "memoria nueva en " + N + " cuadros: " + mem + " bytes");
            Di(ms < .05, "el cuadro (con astros y musica) tarda " + F(ms) + " ms de media");
            // el hilo de fondo, por partes
            var r = new Stopwatch(); var k = new RocolaOsCnJuego();
            r.Restart(); aire.Calcula(k, .3, .2, 1.0); double todo = r.Elapsed.TotalMilliseconds;
            r.Restart(); aire.Calcula(k, .31, .2, 1.0); double sol = r.Elapsed.TotalMilliseconds;
            r.Restart(); aire.Calcula(k, .31, .21, 1.0); double luna = r.Elapsed.TotalMilliseconds;
            Di(todo < 1000, "el hilo de fondo aqui: tablas y las dos bovedas " + F(todo) + " ms; solo la del sol " + F(sol) + " ms; solo la de la luna " + F(luna) + " ms");
        }

        // el camino entero, como lo llama el motor: la foto del cielo (con tormenta), la escena, el hilo de fondo
        private static void Vivo()
        {
            RocolaOsCieloReal.Reinicia();
            RocolaOsCieloFoto f = RocolaOsCielo.HazFoto(false);
            f.DN6 = f.CL2 = f.CL3 = f.CL4 = true; f.ClimaSabido = true; f.ClimaReal = true; f.Real = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar("tormenta"));
            var e = new RocolaOsCieloEscena { Ancho = 1280, Alto = 1024, Horizonte = 834, Modo = 1, Calma = 1, Dt = .0166 };
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            var r = Stopwatch.StartNew(); int i = 0, saltos = 0;
            while (r.ElapsedMilliseconds < 20000 && !c.Listo) { e.Ms = ++i * 16.6; RocolaOsCn.CalculaCon(null, e, f); if (c.Salto) saltos++; Thread.Sleep(2); }
            Di(c.Listo && saltos == 1 && c.Boveda[0] != null && c.BovedaVer[0] == 1, "vivo: listo a los " + r.ElapsedMilliseconds + " ms, un solo aviso de salto, bovedas en su version 1");
            int rayos = 0; bool antes = false; float mayor = 0;
            for (int k = 0; k < 3600; k++)   // un minuto de cuadros (se gasta lo que se pida de memoria la primera vez)
            {
                e.Ms = ++i * 16.6; RocolaOsCn.CalculaCon(null, e, f);
                bool hay = c.Rayo > .3f; if (hay && !antes) rayos++; antes = hay; mayor = Math.Max(mayor, c.Rayo);
            }
            long m0 = GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < 600; k++) { e.Ms = ++i * 16.6; RocolaOsCn.CalculaCon(null, e, f); }
            long mem = GC.GetAllocatedBytesForCurrentThread() - m0;
            Di(rayos >= 3 && rayos <= 10 && mayor > .9f && RocolaOsCn.Luz.Hay && RocolaOsCn.Luz.Lluvia > .9f, "vivo con tormenta: " + rayos + " relampagos en un minuto de cuadros (brillo hasta " + F(mayor) + "), lluvia " + F(RocolaOsCn.Luz.Lluvia));
            Di(mem == 0, "vivo: memoria nueva en 600 cuadros: " + mem + " bytes");
            Console.WriteLine("     el cuadro de ahora: exposicion " + F(c.Ex[0]) + ", nubes " + F(c.Nube[0]) + " cerradas " + F(c.Nube[1]) + ", horizonte " + F(c.Horizonte) + ", oscuro " + F(c.Ex[3]));
        }

        private static void HiloYMusica()
        {
            var h = new RocolaOsCnHilo();
            for (int v = 0; v < 3; v++)
            {
                h.Pide(.3 + v * .01, .2, 1.0);
                var r = Stopwatch.StartNew(); bool hubo = false; RocolaOsCnJuego antes = null;
                while (r.ElapsedMilliseconds < 20000 && !(hubo = h.Recoge(out antes))) Thread.Sleep(2);
                Di(hubo && h.Ahora != antes && h.Ahora.AlS == .3 + v * .01 && h.Ahora.SA[40 * 4] > 0, "el hilo de fondo entrega la vuelta " + v + " (" + F(h.UltimoMs) + " ms) en el otro juego");
            }
            float[] bandas = { .9f, .8f, .5f, .5f, .4f, .4f, .3f, .2f }; uint[] fecha = { 0xFFE23452, 0xFF34D678 };
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            for (int i = 0; i < 100; i++) RocolaOsCn.Musica(true, 0f, true, 0xFFD77819, 0xFF23C3D2, fecha, true, 2, 1, 0, .0166, bandas, out _, out _);
            Di(c.GasA[0] > .5f && c.GasA[2] < .3f && c.GasB[2] > .5f && c.GasA[3] > .9f, "con musica: el gas del genero (naranja) y el de la portada (cian), fuerza " + F(c.GasA[3]));
            float conMusica = c.GasA[3];
            for (int i = 0; i < 100; i++) RocolaOsCn.Musica(true, 0f, true, 0xFFD77819, 0xFF23C3D2, fecha, true, 2, .35, 0, .0166, bandas, out _, out _);
            Di(c.GasA[3] < conMusica, "con la calma (alguien elige) el gas baja: " + F(c.GasA[3]));
            for (int i = 0; i < 100; i++) RocolaOsCn.Musica(true, 1f, false, 0xFFD77819, 0xFF23C3D2, fecha, true, 2, 1, 0, .0166, bandas, out _, out _);
            Di(c.GasA[1] > .5f && c.GasA[0] < .4f && c.GasB[1] > .5f && Math.Abs(c.GasA[3] - .30f) < .02f, "sin musica: el gas toma los colores de la fecha (el segundo), fuerza " + F(c.GasA[3]));
            RocolaOsCn.Musica(true, 0f, true, 0xFFD77819, 0xFF23C3D2, fecha, false, 2, 1, 0, .0166, bandas, out double ri, out double la);
            Di(c.GasA[3] == 0 && c.GasB[3] == 0 && c.Musica[0] == 0 && ri == 0 && la == 0, "con nebulosas_musica=0 no hay gas ni musica en las nubes");
        }
    }
}
