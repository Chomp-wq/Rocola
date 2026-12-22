// LA ROCOLA SE MIDE SOLA (el dueno quiere el cielo nuevo SOLO si rinde igual o mejor, y aqui no tenemos su equipo). La primera vez que la pared se ve
// quieta (y la primera vez que se ve el reposo con musica) alterna 3 veces: 3 s con el cielo de antes y 3 s con cada nivel del nuevo, midiendo los
// ms de tarjeta (GL_EXT_disjoint_timer_query; sin el, glFinish) y de procesador del hilo de la pantalla de cada cuadro ENTERO. Queda el nivel mas
// alto cuya mediana y cuyo p95 no pasan de lo de antes; si ni el ligero cabe, el cielo de antes. Mientras no se ha medido, ligero. Si alguien toca
// un boton se para y sigue otro rato. Guardia: en uso normal, muchos mas cuadros de mas de 20 ms que antes = un nivel menos en la siguiente apertura.
// Pruebas: ROCOLA_CN_MIDE=nunca|ya (fuera de pantalla: nunca, y nivel el pedido o alto); ROCOLA_CN_MIDE_SEG acorta los tramos.
#if ROCOLA_GPU
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe class RocolaOsCnMide
    {
        internal const string Clave = "cielo_nuevo_medido";
        private const string Version = "v1";
        private const int Alto = 2, SinMedir = 9;     // nivel 0 ligero, 1 medio, 2 alto; -1 el cielo de antes
        private const int Tramos = 4, Vueltas = 3, Muestras = 1600;   // tramo 0: el de antes

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "cielo_nuevo_mide",
                Que = "la rocola mide sola si el cielo nuevo rinde igual o mejor que el de antes, y que detalle aguanta",
                DeFabrica = true,
                Claves = new[] { RocolaOsClave.Texto(Clave, "", v => v.Length < 200, true, "lo que midio la rocola (se borra para medir otra vez)") },
            });
        }

        // lo que se sabe
        private static bool leido;
        private static int[] medido = { SinMedir, SinMedir };     // pared, reposo
        private static int guardia;
        private static double baseLargos = 0.002;
        private static string medida = "";
        private static string modo;                               // «nunca», «ya» o «» (normal)
        private static double segundos = 3;
        // la medida en marcha
        private static int situacion = -1, tramo, vuelta;
        private static readonly int[] hechas = new int[2];       // rondas completas de una medida que se corto (se sigue desde ahi)
        private static double desde, quietoDesde = -1, arranco = -1;
        private static readonly float[][][] gpu = Arreglos(), cpu = Arreglos();
        private static readonly int[][] nG = { new int[Tramos], new int[Tramos] }, nC = { new int[Tramos], new int[Tramos] };
        internal static bool Antes { get { return situacion >= 0 && tramo == 0; } }   // este cuadro va con el cielo de antes
        private static int largosAntes, cuadrosAntes, largosNuevo, cuadrosNuevo;

        private static float[][][] Arreglos()
        {
            float[][][] r = new float[2][][];
            for (int i = 0; i < 2; i++) { r[i] = new float[Tramos][]; for (int k = 0; k < Tramos; k++) r[i][k] = new float[Muestras]; }
            return r;
        }

        private static int medidaW, medidaH;
        private static void Lee(int w, int h)
        {
            if (leido && w == medidaW && h == medidaH) return;   // (sin memoria por cuadro)
            string med = w + "x" + h;
            leido = true; medidaW = w; medidaH = h; medida = med; medido[0] = medido[1] = SinMedir; guardia = 0;
            string[] p = RocolaOs.Ajuste(Clave).Split(' ');
            if (p.Length >= 6 && p[0] == Version && p[1] == med)
            {
                int.TryParse(p[2], out medido[0]); int.TryParse(p[3], out medido[1]); int.TryParse(p[4], out guardia);
                double.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out baseLargos);
            }
        }
        private static void Guarda()
        {
            RocolaOs.PonAjuste(Clave, Version + " " + medida + " " + medido[0] + " " + medido[1] + " " + guardia + " " + baseLargos.ToString("0.0000", CultureInfo.InvariantCulture));
        }

        private static void Modo()
        {
            if (modo != null) return;
            modo = Environment.GetEnvironmentVariable("ROCOLA_CN_MIDE") ?? "";
            if (modo.Length == 0 && (Environment.GetEnvironmentVariable("ROCOLA_PANTALLA") ?? "").StartsWith("fuera", StringComparison.Ordinal)) modo = "nunca";
            double.TryParse(Environment.GetEnvironmentVariable("ROCOLA_CN_MIDE_SEG"), NumberStyles.Float, CultureInfo.InvariantCulture, out double s);
            if (s > 0) segundos = s;
        }

        // el nivel que toca: 0 a 2, o -1 (el cielo de antes)
        internal static int Nivel()
        {
            Modo();
            if (situacion >= 0) return tramo == 0 ? 0 : tramo - 1;
            if (RocolaOsCn.NivelPedido > 0) return RocolaOsCn.NivelPedido - 1;
            if (modo == "nunca") return Alto;
            int m = Math.Min(medido[0], medido[1]);
            if (m == SinMedir) return 0;
            return Math.Max(-1, m - guardia);
        }

        // ------------------------------------------------------------ el reloj de cada cuadro
        [StructLayout(LayoutKind.Sequential)] private struct Tiempo { internal long S, Ns; }
        [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int Reloj(int cual, out Tiempo t);
        private static double CpuMs() { Tiempo t; return Reloj(3, out t) == 0 ? t.S * 1000.0 + t.Ns / 1e6 : 0; }   // CLOCK_THREAD_CPUTIME_ID

        private const int NC = 8;
        private static readonly uint[] consultas = new uint[NC];
        private static readonly int[] deQue = new int[NC];       // situacion * Tramos + tramo de cada consulta en camino (-1: libre)
        private static int tipo;                                 // 0 sin mirar, 1 consulta de tiempo, 2 glFinish
        private static int abierta = -1, sig;
        private static bool cuadroAbierto;
        private static double cpu0, pared0, ultimoFin = -1;
        private static int quien;                                // de quien es el cuadro abierto

        private static void Prepara()
        {
            if (tipo != 0) return;
            string ext = GL.Texto(GlMas.EXTENSIONS);
            tipo = ext.Contains("GL_EXT_disjoint_timer_query") ? 1 : 2;
            if (tipo == 1) { fixed (uint* q = consultas) GlMas.GenQueries(NC, q); }
            for (int i = 0; i < NC; i++) deQue[i] = -1;
        }

        // g120, antes de abrir el cuadro: la marcha de la medida y el comienzo de los relojes
        internal static void Empieza(GpuPanel p)
        {
            if (!RocolaOs.Activo) return;
            Modo();
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (e.Ancho < 64) return;
            Lee(e.Ancho, e.Alto);
            Marcha(e);
            if (situacion < 0) return;
            Prepara();
            quien = situacion * Tramos + tramo;
            cuadroAbierto = true;
            cpu0 = CpuMs();
            if (tipo == 1)
            {
                LeeConsultas();
                if (abierta < 0 && deQue[sig] < 0) { abierta = sig; sig = (sig + 1) % NC; GlMas.BeginQuery(GlMas.TIME_ELAPSED_EXT, consultas[abierta]); deQue[abierta] = quien; }
            }
            else { GL.Finish(); pared0 = System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
        }

        // al presentar el cuadro (PantallaTarjeta.Presenta)
        internal static void Fin()
        {
            double ahora = System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            double cuadro = ultimoFin < 0 ? 0 : ahora - ultimoFin; ultimoFin = ahora;
            if (cuadroAbierto)
            {
                cuadroAbierto = false;
                bool cuenta = Cuenta(ahora);
                if (tipo == 1) { if (abierta >= 0) { GlMas.EndQuery(GlMas.TIME_ELAPSED_EXT); if (!cuenta) deQue[abierta] += 1000; abierta = -1; } }
                else { GL.Finish(); if (cuenta) Pon(gpu, nG, quien, (float)(System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency - pared0)); }
                if (cuenta)
                {
                    Pon(cpu, nC, quien, (float)(CpuMs() - cpu0));
                    if (quien % Tramos == 0 && cuadro > 0) { cuadrosAntes++; if (cuadro > 20) largosAntes++; }
                }
            }
            else if (RocolaOsCn.Va && situacion < 0 && cuadro > 0) Guardia(cuadro);
        }
        private static bool Cuenta(double ahora) { return situacion >= 0 && ahora - desde > 1000 && (tramo == 0 || RocolaOsCn.Va); }

        private static void LeeConsultas()
        {
            int roto = 0; GL.GetIntegerv(GlMas.GPU_DISJOINT_EXT, &roto);
            for (int i = 0; i < NC; i++)
            {
                if (deQue[i] < 0 || i == abierta) continue;
                uint listo = 0; GlMas.GetQueryObjectuiv(consultas[i], GlMas.QUERY_RESULT_AVAILABLE, &listo);
                if (listo == 0) continue;
                uint ns = 0; GlMas.GetQueryObjectuiv(consultas[i], GlMas.QUERY_RESULT, &ns);
                if (roto == 0 && deQue[i] < 1000) Pon(gpu, nG, deQue[i], ns / 1e6f);
                deQue[i] = -1;
            }
        }
        private static void Pon(float[][][] v, int[][] n, int q, float ms)
        {
            int s = q / Tramos, t = q % Tramos;
            if (n[s][t] < Muestras) v[s][t][n[s][t]++] = ms;
        }

        // ------------------------------------------------------------ la marcha
        private static void Marcha(in RocolaOsCieloEscena e)
        {
            if (modo == "nunca" || !RocolaOsCn.Encendido || RocolaOsCn.NivelPedido > 0 || RocolaOsCnMotor.NoPuede) { situacion = -1; return; }
            double ms = System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            if (arranco < 0) arranco = ms;
            int s = e.Eligiendo ? -1 : e.Reposo > .99f ? 1 : (e.Pared && e.Reposo < .01f && e.Modo == 1) ? 0 : -1;
            bool ya = modo == "ya";
            if (Form1.RocolaOsFiestaVa) s = -1;                       // (en plena fiesta no se mide: se ve cambiar el cielo)
            if (s == 1 && medido[0] == -1) s = -1;                    // (si en la pared no cabe, el reposo ya no cambia nada)
            if (situacion < 0)
            {
                if (s < 0 || medido[s] != SinMedir) { quietoDesde = -1; return; }
                if (quietoDesde < 0) quietoDesde = ms;
                if (!ya && (ms - quietoDesde < 15000 || ms - arranco < 90000)) return;
                situacion = s; tramo = 0; vuelta = hechas[s]; desde = ms;
                if (vuelta > 0) return;
                for (int k = 0; k < Tramos; k++) { nG[s][k] = 0; nC[s][k] = 0; }
                if (s == 0) { largosAntes = cuadrosAntes = 0; }
                return;
            }
            if (s != situacion) { hechas[situacion] = Math.Min(vuelta, Vueltas - 1); situacion = -1; quietoDesde = -1; return; }   // (alguien toco o cambio la escena: otro rato)
            // (mientras el nivel nuevo compila o rehace sus nubes de prisa no cuenta: el tramo empieza cuando ya va asentado)
            if (tramo > 0 && !(RocolaOsCnMotor.Asentado && RocolaOsCnMotor.NivelHecho == tramo - 1)) { desde = ms; return; }   // (Va aun no esta puesto aqui)
            if (ms - desde < 1000 + segundos * 1000) return;
            desde = ms;
            do
            {
                if (++tramo >= Tramos) { tramo = 0; vuelta++; }
            } while (vuelta == 0 ? false : tramo > 0 && Descartado(situacion, tramo));   // (tras la primera ronda, lo que ya se ve que no cabe no se repite)
            if (vuelta >= Vueltas) Decide();
        }
        private static float Percentil(float[] v, int n, double p)
        {
            if (n == 0) return float.MaxValue;
            float[] c = new float[n]; Array.Copy(v, c, n); Array.Sort(c);   // (solo al decidir)
            return c[(int)Math.Min(n - 1, p * n)];
        }
        private static bool Descartado(int s, int t)
        {
            return nC[s][t] > 0 && (Percentil(gpu[s][t], nG[s][t], .5) > Percentil(gpu[s][0], nG[s][0], .5) * 1.2f + .2f
                || Percentil(cpu[s][t], nC[s][t], .5) > Percentil(cpu[s][0], nC[s][0], .5) * 1.2f + .2f);
        }
        private static void Decide()
        {
            int s = situacion; situacion = -1; quietoDesde = -1; hechas[s] = 0;
            if (nG[s][0] < 30 || nC[s][0] < 30) return;   // (sin medida del de antes no se decide: otro rato)
            float g0 = Percentil(gpu[s][0], nG[s][0], .5), g0b = Percentil(gpu[s][0], nG[s][0], .95), c0 = Percentil(cpu[s][0], nC[s][0], .5), c0b = Percentil(cpu[s][0], nC[s][0], .95);
            // (ms: el ruido del reloj; la cola, p95, baila mucho mas que la mediana)
            float mg = Math.Max(.1f, g0 * .03f), mgb = Math.Max(.5f, g0b * .1f), mc = Math.Max(.2f, c0 * .03f), mcb = Math.Max(.5f, c0b * .1f);
            int nivel = -1; float g = 0, c = 0;
            for (int t = 1; t < Tramos; t++)
            {
                float gm = Percentil(gpu[s][t], nG[s][t], .5), gp = Percentil(gpu[s][t], nG[s][t], .95), cm = Percentil(cpu[s][t], nC[s][t], .5), cp = Percentil(cpu[s][t], nC[s][t], .95);
                RocolaOs.Apunta("cielo", "  medida (" + (s == 0 ? "pared" : "reposo") + "), " + (t == 1 ? "ligero" : t == 2 ? "medio" : "alto") + ": tarjeta " + F(gm) + " / " + F(gp)
                    + " ms (antes " + F(g0) + " / " + F(g0b) + "), procesador " + F(cm) + " / " + F(cp) + " (antes " + F(c0) + " / " + F(c0b) + "), " + nG[s][t] + " cuadros");
                if (nG[s][t] >= 30 && nC[s][t] >= 30 && gm <= g0 + mg && gp <= g0b + mgb && cm <= c0 + mc && cp <= c0b + mcb) { nivel = t - 1; g = gm; c = cm; }
            }
            if (nivel < 0) { g = Percentil(gpu[s][1], nG[s][1], .5); c = Percentil(cpu[s][1], nC[s][1], .5); }
            medido[s] = nivel;
            if (cuadrosAntes > 100) baseLargos = largosAntes / (double)cuadrosAntes;
            RocolaOs.Apunta("cielo", "el nuevo: " + F(g) + " ms de tarjeta contra " + F(g0) + " de antes (" + (s == 0 ? "pared" : "reposo") + "), procesador " + F(c) + " contra " + F(c0)
                + ": " + (nivel < 0 ? "ni el ligero cabe, queda el cielo de antes" : "queda el nivel " + (nivel == 0 ? "ligero" : nivel == 1 ? "medio" : "alto")));
            Guarda();
        }
        private static string F(float v) { return v == float.MaxValue ? "-" : v.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ','); }

        private static void Guardia(double cuadro)
        {
            if (modo == "nunca" || RocolaOsCn.NivelPedido > 0) return;
            cuadrosNuevo++; if (cuadro > 20 && cuadro < 500) largosNuevo++;
            if (cuadrosNuevo < 36000) return;
            double f = largosNuevo / (double)cuadrosNuevo;
            cuadrosNuevo = largosNuevo = 0;
            if (f <= Math.Max(baseLargos * 2, baseLargos + .005)) return;
            int m = Math.Min(medido[0], medido[1]);
            if (m == SinMedir || m - guardia < 0) return;
            int antes = guardia; guardia = antes + 1;
            RocolaOs.Apunta("cielo", "el nuevo: " + (f * 100).ToString("0.0", CultureInfo.InvariantCulture) + " % de cuadros de mas de 20 ms: un nivel menos desde la siguiente apertura");
            Guarda();
            guardia = antes; cuadrosNuevo = int.MinValue / 2;   // (vale en la siguiente apertura; una vez por sesion)
        }
    }
}
#endif
