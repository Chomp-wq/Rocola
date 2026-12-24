// LA ROCOLA SE MIDE SOLA para escoger el DETALLE del cielo nuevo (la regla: RocolaOs.Cn59Regla.cs). La primera vez que la pared se ve quieta (y el
// reposo con musica) prueba el ligero y, mientras quepa en 60, el de arriba: unos segundos cada uno, solo con el cielo nuevo (nada de alternar con el
// de antes) y contando solo cuadros asentados. De cada cuadro ENTERO se miran aparte la tarjeta (GL_EXT_disjoint_timer_query; sin el, glFinish) y
// el procesador del hilo de la pantalla: esperar al monitor no cuenta. La guardia vuelve a mirar unos segundos cada 10 minutos (cada 2 si algo salio
// mal) y baja el detalle si el tropiezo se repite; lo que bajo se vuelve a probar solo, con calma, y sube si cabe. En la fiesta tambien se mide.
// La bitacora dice el estilo, el nivel, los ms y los cuadros por segundo de cada pantalla: una vez por noche y al cambiar.
// Pruebas: ROCOLA_CN_MIDE=nunca|ya (fuera de pantalla: nunca, y nivel el pedido o alto); ROCOLA_CN_MIDE_SEG (lo que dura cada muestra),
// ROCOLA_CN_MIDE_CADA (segundos entre guardias y entre los dos fallos), ROCOLA_CN_INVENTA=«ligero,medio,alto» (ms de tarjeta inventados) o @ARCHIVO con
// esos tres numeros, que se vuelve a leer en cada muestra (para fingir un tropiezo).
#if ROCOLA_GPU
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe class RocolaOsCnMide
    {
        internal const string Clave = "cielo_nuevo_medido";
        private const int Alto = 2, Muestras = 1600, Escenas = 5;
        private static readonly string[] NomEscena = { "pared", "buscador", "disco", "reposo", "atraccion" };

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "cielo_nuevo_mide",
                Que = "la rocola mide sola que detalle del cielo nuevo aguanta el equipo",
                DeFabrica = true,
                Claves = new[] { RocolaOsClave.Texto(Clave, "", v => v.Length < 200, true, "lo que midio la rocola (se borra para medir otra vez)") },
            });
        }

        internal static readonly RocolaOsCnRegla Regla = new RocolaOsCnRegla();
        private static int medidaW, medidaH;
        private static string medida = "";
        private static string modo;                               // «nunca», «ya» o «» (normal)
        private static double segundos = 5, cada = 600;
        private static float[] inventa;
        private static string inventaDe;

        // la muestra en marcha: 0 ninguna, 1 la medida (un nivel de prueba), 2 la guardia (lo que se ve)
        private static int muestra, escena = -1, sit = -1, prueba, serie;
        private static bool subiendo;                             // la medida en marcha es la de «¿ya cabe el de arriba?»
        private static double desde, quietoDesde = -1, arranco = -1, ultimaGuardia = -1;
        private static readonly float[] gpu = new float[Muestras], cpu = new float[Muestras];
        private static int nG, nC;
        private static int lentosG, lentosC;   // los cuadros de la muestra bajo 30 por segundo
        private static readonly float[][] peor = { new float[3], new float[3] };
        private static readonly int[] sigue = new int[2];         // por que nivel va una medida que se corto
        // la bitacora
        private static readonly int[] cuadros = new int[Escenas];
        private static readonly double[] duro = new double[Escenas];
        private static readonly float[][] ms = new float[Escenas][];   // tarjeta p50, p95, procesador p50, p95
        private static int estiloDicho = -9, nivelDicho = -9, nocheDicha;

        private static void Modo()
        {
            if (modo != null) return;
            modo = Environment.GetEnvironmentVariable("ROCOLA_CN_MIDE") ?? "";
            if (modo.Length == 0 && (Environment.GetEnvironmentVariable("ROCOLA_PANTALLA") ?? "").StartsWith("fuera", StringComparison.Ordinal)) modo = "nunca";
            if (Numero("ROCOLA_CN_MIDE_SEG") > 0) segundos = Numero("ROCOLA_CN_MIDE_SEG");
            if (Numero("ROCOLA_CN_MIDE_CADA") > 0) cada = Numero("ROCOLA_CN_MIDE_CADA");
            string inv = Environment.GetEnvironmentVariable("ROCOLA_CN_INVENTA") ?? "";
            if (inv.StartsWith('@')) inventaDe = inv.Substring(1); else Inventa(inv);
        }
        private static void Inventa(string de)
        {
            string[] p = de.Split(',');
            if (p.Length == 3) { inventa = new float[3]; for (int i = 0; i < 3; i++) float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out inventa[i]); }
        }
        private static double Numero(string n) { double.TryParse(Environment.GetEnvironmentVariable(n), NumberStyles.Float, CultureInfo.InvariantCulture, out double v); return v; }

        private static void Lee(int w, int h)
        {
            if (w == medidaW && h == medidaH) return;   // (sin memoria por cuadro)
            medidaW = w; medidaH = h; medida = w + "x" + h; muestra = 0;
            Regla.Lee(RocolaOs.Ajuste(Clave), medida, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }
        private static void Guarda() { RocolaOs.PonAjuste(Clave, Regla.Texto(medida)); }
        // volver a escoger «Nuevo» en el selector: se mide otra vez
        internal static void Olvida() { Regla.Olvida(); muestra = 0; sigue[0] = sigue[1] = 0; if (medida.Length > 0) RocolaOs.PonAjuste(Clave, ""); }

        // el equipo no pudo con el nuevo (lo dice la fila del selector)
        internal static bool NoPuedeConElNuevo { get { return RocolaOsCnMotor.NoPuede || RocolaOsCn.Caido || (RocolaOsCn.NivelPedido == 0 && Regla.Nivel() < 0); } }

        // el nivel que toca: 0 a 2, o -1 (el cielo anterior)
        internal static int Nivel()
        {
            Modo();
            if (muestra == 1) return prueba;
            if (RocolaOsCn.NivelPedido > 0) return RocolaOsCn.NivelPedido - 1;
            if (modo == "nunca") return Alto;
            return Regla.Nivel();
        }

        // (al prender, antes del primer cuadro) lo mismo con lo que se guardo para una pantalla de w x h, sin tocar la medida
        internal static int NivelGuardado(int w, int h)
        {
            Modo();
            if (RocolaOsCn.NivelPedido > 0) return RocolaOsCn.NivelPedido - 1;
            if (modo == "nunca") return Alto;
            RocolaOsCnRegla r = new RocolaOsCnRegla(); r.Lee(RocolaOs.Ajuste(Clave), w + "x" + h, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            return r.Nivel();
        }

        // ------------------------------------------------------------ el reloj de cada cuadro
        [StructLayout(LayoutKind.Sequential)] private struct Tiempo { internal long S, Ns; }
        [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int Reloj(int cual, out Tiempo t);
        private static double CpuMs() { Tiempo t; return Reloj(3, out t) == 0 ? t.S * 1000.0 + t.Ns / 1e6 : 0; }   // CLOCK_THREAD_CPUTIME_ID
        private static double AhoraMs() { return System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }

        private const int NC = 8;
        private static readonly uint[] consultas = new uint[NC];
        private static readonly int[] deQue = new int[NC];       // la serie de la muestra de cada consulta en camino (-1: libre)
        private static int tipo;                                 // 0 sin mirar, 1 consulta de tiempo, 2 glFinish
        private static int abierta = -1, sig;
        private static bool cuadroAbierto, asentado;
        private static double cpu0, pared0, ultimoFin = -1;

        private static void Prepara()
        {
            if (tipo != 0) return;
            string ext = GL.Texto(GlMas.EXTENSIONS);
            tipo = ext.Contains("GL_EXT_disjoint_timer_query") ? 1 : 2;
            if (tipo == 1) { fixed (uint* q = consultas) GlMas.GenQueries(NC, q); }
            for (int i = 0; i < NC; i++) deQue[i] = -1;
        }

        // g120, antes de abrir el cuadro: la marcha y el comienzo de los relojes
        internal static void Empieza(GpuPanel p)
        {
            if (!RocolaOs.Activo) return;
            Modo();
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (e.Ancho < 64) return;
            Lee(e.Ancho, e.Alto);
            escena = e.Modo == 4 ? 4 : e.Reposo > .99f ? 3 : e.Modo == 3 ? 2 : e.Modo == 2 ? 1 : 0;
            Marcha(e);
            if (muestra == 0 || !asentado) return;
            Prepara();
            cuadroAbierto = true;
            cpu0 = CpuMs();
            if (tipo == 1)
            {
                LeeConsultas();
                if (abierta < 0 && deQue[sig] < 0) { abierta = sig; sig = (sig + 1) % NC; GlMas.BeginQuery(GlMas.TIME_ELAPSED_EXT, consultas[abierta]); deQue[abierta] = serie; }
            }
            else { GL.Finish(); pared0 = AhoraMs(); }
        }

        // al presentar el cuadro (PantallaTarjeta.Presenta)
        internal static void Fin()
        {
            double ahora = AhoraMs(), cuadro = ultimoFin < 0 ? 0 : ahora - ultimoFin; ultimoFin = ahora;
            if (escena >= 0 && cuadro > 0 && cuadro < 1000) { cuadros[escena]++; duro[escena] += cuadro; }
            if (!cuadroAbierto) return;
            cuadroAbierto = false;
            float inv = inventa != null && RocolaOsCn.Va ? inventa[Math.Max(0, Math.Min(2, RocolaOsCnMotor.NivelHecho))] : -1f;
            if (tipo == 1) { if (abierta >= 0) { GlMas.EndQuery(GlMas.TIME_ELAPSED_EXT); if (inv >= 0) deQue[abierta] = 0; abierta = -1; } }
            else { GL.Finish(); if (inv < 0) MeteG((float)(AhoraMs() - pared0)); }
            if (inv >= 0) MeteG(inv);
            if (nC < Muestras) { float c = inv >= 0 ? 1f : (float)(CpuMs() - cpu0); cpu[nC++] = c; if (c > RocolaOsCnRegla.Tope30) lentosC++; }
        }
        private static void MeteG(float v) { if (nG < Muestras) { gpu[nG++] = v; if (v > RocolaOsCnRegla.Tope30) lentosG++; } }

        private static void LeeConsultas()
        {
            int roto = 0; GL.GetIntegerv(GlMas.GPU_DISJOINT_EXT, &roto);
            for (int i = 0; i < NC; i++)
            {
                if (deQue[i] < 0 || i == abierta) continue;
                uint listo = 0; GlMas.GetQueryObjectuiv(consultas[i], GlMas.QUERY_RESULT_AVAILABLE, &listo);
                if (listo == 0) continue;
                uint ns = 0; GlMas.GetQueryObjectuiv(consultas[i], GlMas.QUERY_RESULT, &ns);
                if (roto == 0 && deQue[i] == serie) MeteG(ns / 1e6f);
                deQue[i] = -1;
            }
        }

        // ------------------------------------------------------------ la marcha
        private static void Comienza(int cual, double t)
        {
            muestra = cual; desde = t; nG = nC = lentosG = lentosC = 0; serie++; asentado = false;
            if (inventaDe != null) try { Inventa(System.IO.File.ReadAllText(inventaDe)); } catch { }   // (solo en las pruebas)
        }

        private static void Marcha(in RocolaOsCieloEscena e)
        {
            double t = AhoraMs();
            if (arranco < 0) arranco = ultimaGuardia = t;
            Bitacora();
            if (modo == "nunca") return;
            long seg = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            bool nuevo = RocolaOsCn.Encendido && !RocolaOsCn.Caido && !RocolaOsCnMotor.NoPuede && f != null && f.Cielo;
            bool mide = nuevo && RocolaOsCn.NivelPedido == 0;
            // (en la fiesta tambien: si no, una rocola que nunca se midio se quedaba en el ligero toda la noche. El cambio de detalle va con fundido)
            int s = e.Eligiendo ? -1 : e.Reposo > .99f ? 1 : (e.Pared && e.Reposo < .01f && e.Modo == 1) ? 0 : -1;
            if (muestra == 1)
            {
                if (!mide || s != sit) { if (!subiendo) sigue[sit] = prueba; muestra = 0; quietoDesde = -1; return; }   // (alguien toco o cambio la escena: otro rato)
            }
            else
            {
                bool nueva = s >= 0 && mide && Regla.PuedeMedir(s, seg, (long)cada * 2);
                if (!nueva && (s < 0 || !mide || !Regla.PuedeSubir(s, seg, (long)cada * 2))) quietoDesde = -1;
                else
                {
                    if (quietoDesde < 0) quietoDesde = t;
                    if (modo == "ya" || (t - quietoDesde >= 15000 && t - arranco >= 90000)) { sit = s; subiendo = !nueva; prueba = nueva ? sigue[s] : Regla.Nivel() + 1; Comienza(1, t); return; }
                }
                if (muestra == 0)
                {
                    if (t - ultimaGuardia < cada * (Regla.Malas > 0 ? 200 : 1000) || e.Modo == 0) return;   // (tras una mala se vuelve a mirar antes)
                    sit = escena; Comienza(2, t); return;
                }
                if (escena != sit) { muestra = 0; return; }   // (cambio la pantalla: otro rato)
            }
            // (no cuenta mientras el nivel nuevo compila, rehace sus imagenes o se mezcla con el de antes)
            int nivel = muestra == 1 ? prueba : Nivel();
            asentado = !nuevo || nivel < 0 || (RocolaOsCnMotor.Asentado && RocolaOsCnMotor.NivelHecho == nivel);
            if (!asentado) { desde = t; return; }
            double dura = segundos * 1000 * (muestra == 2 ? 4 : 1);
            // (al probar uno de mas detalle, en cuanto se ve que no llega ni a 30 se deja: un segundo, no la muestra entera)
            bool corta = muestra == 1 && prueba > 0 && Math.Max(lentosG, lentosC) >= 30;
            if ((t - desde < 1000 + dura && !corta) || nG < 30 || nC < 30) return;
            float g50 = Percentil(gpu, nG, .5), g95 = Percentil(gpu, nG, .95), c50 = Percentil(cpu, nC, .5), c95 = Percentil(cpu, nC, .95);
            float malo = Math.Max(g95, c95);
            int antes = Regla.Nivel();
            if (muestra == 1)
            {
                if (ms[escena] == null) ms[escena] = new float[4];
                ms[escena][0] = g50; ms[escena][1] = g95; ms[escena][2] = c50; ms[escena][3] = c95;
                peor[sit][prueba] = malo;
                RocolaOs.Apunta("cielo", "medida (" + (sit == 0 ? "pared" : "reposo") + "), " + RocolaOsCnRegla.Nombre(prueba) + ": tarjeta " + F(g50) + " / " + F(g95)
                    + " ms, procesador " + F(c50) + " / " + F(c95) + " ms (mitad / p95), " + nC + " cuadros");
                if (subiendo)   // (lo que la guardia bajo, o no cupo entonces: ¿ya cabe?)
                {
                    muestra = 0; quietoDesde = -1; ultimaGuardia = t;
                    Regla.Subida(sit, malo, seg);
                    RocolaOs.Apunta("cielo", malo > RocolaOsCnRegla.Tope60 ? "todavia no cabe " + RocolaOsCnRegla.Nombre(prueba) + ": se vuelve a probar en " + Regla.Espera((long)cada * 2) / 60 + " minutos"
                        : Regla.Nivel() > antes ? "ya cabe otra vez: sube a " + RocolaOsCnRegla.Nombre(Regla.Nivel()) : "cabe " + RocolaOsCnRegla.Nombre(prueba) + " en esta pantalla; falta probarlo en la otra");
                    Guarda();
                    return;
                }
                if (RocolaOsCnRegla.Sube(prueba, malo)) { prueba++; Comienza(1, t); return; }
                int elegido = RocolaOsCnRegla.Elige(peor[sit], prueba + 1);
                muestra = 0; sigue[sit] = 0; quietoDesde = -1; ultimaGuardia = t;
                Regla.Medida(sit, elegido, seg, (long)cada * 2);
                if (elegido < 0) RocolaOs.Apunta("cielo", Regla.Medido[sit] < 0
                    ? "ni el ligero llega a 30 (dos veces): tu equipo no puede con el nuevo, se ve el anterior" : "ni el ligero llego a 30: se volvera a medir en otro rato");
                Guarda();
            }
            else
            {
                if (ms[escena] == null) ms[escena] = new float[4];
                ms[escena][0] = g50; ms[escena][1] = g95; ms[escena][2] = c50; ms[escena][3] = c95;
                muestra = 0; ultimaGuardia = t;
                if (!mide) return;
                int fallos = Regla.Fallos[0];
                Regla.Guardia(malo, seg, (long)cada * 2);
                if (Regla.Malas > 0) RocolaOs.Apunta("cielo", "la guardia: " + F(malo) + " ms: un tropiezo (" + Regla.Malas + " de " + RocolaOsCnRegla.MalasParaBajar + "), se vuelve a mirar en un rato");
                if (Regla.Fallos[0] == 1 && fallos == 0) RocolaOs.Apunta("cielo", "la guardia: " + F(malo) + " ms: ni el ligero llego a 30, se volvera a mirar en otro rato");
                if (Regla.Nivel() != antes)
                    RocolaOs.Apunta("cielo", "la guardia: " + F(malo) + " ms: " + (Regla.Nivel() < 0 ? "ni el ligero sostiene 30, se ve el anterior" : "baja a " + RocolaOsCnRegla.Nombre(Regla.Nivel())));
                Guarda();
            }
        }
        private static float Percentil(float[] v, int n, double p)
        {
            float[] c = new float[n]; Array.Copy(v, c, n); Array.Sort(c);   // (solo al acabar una muestra)
            return c[(int)Math.Min(n - 1, p * n)];
        }
        private static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture).Dec(); }

        // una vez por noche (de las 18 a las 18) con 5 minutos de cuadros, y al cambiar de estilo o de nivel
        private static void Bitacora()
        {
            bool nuevo = RocolaOsCn.Encendido && !NoPuedeConElNuevo;
            int estilo = nuevo ? 1 : 0, nivel = nuevo ? Nivel() : -1;
            if (muestra == 1) return;   // (los niveles de prueba no son cambios)
            bool cambio = estilo != estiloDicho || nivel != nivelDicho;
            if (!cambio)
            {
                double total = 0; for (int i = 0; i < Escenas; i++) total += duro[i];
                if (total < Math.Min(300, cada / 2) * 1000) return;
                int noche = (int)(DateTime.Now.AddHours(-18).Ticks / TimeSpan.TicksPerDay);
                if (noche == nocheDicha) return;
                nocheDicha = noche;
            }
            estiloDicho = estilo; nivelDicho = nivel;
            StringBuilder b = new StringBuilder("estilo ").Append(nuevo ? "Nuevo, nivel " + RocolaOsCnRegla.Nombre(nivel)
                : "Anterior" + (RocolaOsCn.Encendido ? " (tu equipo no puede con el nuevo)" : ""));
            for (int i = 0; i < Escenas; i++)
            {
                if (cuadros[i] > 30)
                {
                    b.Append("; ").Append(NomEscena[i]).Append(' ').Append(F((float)(cuadros[i] * 1000.0 / duro[i]))).Append(" cuadros/s");
                    if (ms[i] != null) b.Append(", tarjeta ").Append(F(ms[i][0])).Append('/').Append(F(ms[i][1])).Append(" ms, procesador ").Append(F(ms[i][2])).Append('/').Append(F(ms[i][3])).Append(" ms");
                }
                cuadros[i] = 0; duro[i] = 0; if (cambio) ms[i] = null;
            }
            RocolaOs.Apunta("cielo", b.ToString());
        }
    }
}
#endif
