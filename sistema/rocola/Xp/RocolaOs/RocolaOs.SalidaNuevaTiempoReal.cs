// ROCOLA OS (la 48.1, 5-12-2026: «a veces la rocola se traba a media cancion» con el A4: solo el sonido, la pantalla sigue): EL HILO DEL MOTOR
// DE LA SALIDA NUEVA EN TIEMPO REAL, CON SU SEGURO, Y LA MEDIDA DE CUANTO SE ATRASA.
//
// POR QUE. La tarjeta tiene un colchon de 200 ms (salida_nueva_bufer_ms) y el motor le da un periodo de 20 ms cada vez que hay sitio. Si el motor
// tarda mas que el colchon en volver a escribir, la tarjeta se queda sin sonido (un XRUN: «CORTE DE LA TARJETA» en la bitacora). Hasta hoy el
// motor iba en nice -16 (la mas alta de la rocola), pero en Linux nice es un reparto (CFS): con los 2 nucleos del A4 ocupados (la pantalla, la
// musica, la medida, la letra que se hornea, las portadas, el nucleo con la grafica y el disco) el hilo despierta cuando le toca, no al momento.
// Lo que suena es lo mismo; solo cambia CUANDO le toca al hilo.
//
// LO QUE HACE (solo ESTE hilo, el que escribe a la tarjeta; ni la pantalla ni la musica ni lo de fondo):
//   1. Al empezar, el hilo pide SCHED_FIFO con prioridad 10 (moderada: los hilos del nucleo que atienden interrupciones van en 50 y los del
//      vigilante del nucleo en 99; JACK usa 70-80, PulseAudio 5). Con SCHED_RESET_ON_FORK: un hilo que nazca de este (el de la bitacora, los del
//      grupo de hilos de .NET) NO hereda el tiempo real. La rocola corre como root (CAP_SYS_NICE): no hace falta RLIMIT_RTPRIO; si aun asi Linux
//      no deja (sin permiso), se mira el limite RLIMIT_RTPRIO, se prueba SCHED_RR y, si tampoco, nice -20; y la bitacora dice cual quedo.
//      En tiempo real el hilo pasa por delante de todo lo demas en cuanto tiene trabajo, y como casi siempre esta esperando a la tarjeta (en
//      snd_pcm_wait), usa lo mismo que antes: un periodo de mezcla cada 20 ms (unos microsegundos).
//   2. EL SEGURO: un hilo en tiempo real que girara sin dormir se quedaria con un nucleo entero (el A4 tiene 2). Cada 250 ms el motor mira cuanto
//      procesador gasto (CLOCK_THREAD_CPUTIME_ID, sin tocar disco ni cerrojos): sano gasta menos del 5 %. Si pasa del 60 %, durante 2 s duerme
//      5 ms en cada vuelta (nunca gira sin dormir) y, si vuelve a pasar antes de 10 s, deja el tiempo real para toda la sesion (vuelve a nice
//      -16, como hasta la 48) y la bitacora lo dice. Ademas Linux nunca le da a lo de tiempo real mas del 95 % de un nucleo (sched_rt_runtime_us). Y el
//      seguro de la tarjeta atascada (3 s sin pedir sonido, o diciendo que hay sitio sin darlo) sigue igual: ya no gira en vacio desde los 5 ms.
//   3. LA MEDIDA (sin tocar el sonido): en cada escritura, cuanto tardo el motor desde la anterior (el «hueco») y, de ese hueco, cuanto estuvo
//      parado TODO el programa ordenando la memoria (la recoleccion de .NET: GC.GetTotalPauseDuration, que no reserva nada). El tiempo real no
//      evita esas paradas: si los cortes coinciden con ellas, el arreglo es otro. Un hueco de mas de la mitad del colchon se apunta en la
//      bitacora (como mucho uno por minuto: «el motor tardo N ms en escribir; de ellos, G ms parado por la memoria»), y el mayor de la sesion va
//      en rocola-vivo.txt y en cada «CORTE DE LA TARJETA».
// PRUEBAS: ROCOLA_SN_TIEMPO_REAL=0 lo apaga (para medir el antes), o =N (1-49) pide esa prioridad; ROCOLA_SN_FINGE_GIRO=S[,S2] finge que el
// hilo gira sin dormir 1,5 s a los S segundos (el seguro lo frena y, la segunda vez, deja el tiempo real); Pruebas/RocolaOs/salida-nueva/carga.sh. Sin ROCOLA_OS va igual (la salida nueva es la
// unica desde el 28-11-2026).
using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace Rocola
{
    internal static partial class SalidaNueva
    {
        internal const int PrioridadTiempoReal = 10;
        private const int SCHED_OTHER = 0, SCHED_FIFO = 1, SCHED_RR = 2, SCHED_RESET_ON_FORK = 0x40000000;
        private const int RLIMIT_RTPRIO = 14, EPERM = 1;
        private const int CLOCK_THREAD_CPUTIME_ID = 3;
        [StructLayout(LayoutKind.Sequential)] private struct SchedParam { public int Prioridad; }
        [StructLayout(LayoutKind.Sequential)] private struct Limite { public ulong Actual, Maximo; }
        [StructLayout(LayoutKind.Sequential)] private struct Tiempo { public long Segundos, Nanos; }
        [DllImport("libc", SetLastError = true)] private static extern int sched_setscheduler(int pid, int politica, ref SchedParam p);
        [DllImport("libc", SetLastError = true)] private static extern int getrlimit(int recurso, out Limite l);
        [DllImport("libc", SetLastError = true)] private static extern int setpriority(int cual, uint quien, int nice);
        [DllImport("libc")] private static extern int clock_gettime(int reloj, out Tiempo t);
        [DllImport("libc", EntryPoint = "prctl")] private static extern int prctl(int opcion, byte[] nombre, ulong a3, ulong a4, ulong a5);
        private const int PR_SET_NAME = 15;

        // lo que quedo (para la bitacora, la hoja y rocola-vivo.txt)
        internal static volatile string TiempoRealEstado = "";
        internal static volatile bool EnTiempoReal;
        internal static volatile int MotorTid;   // (la 53, S1) el numero de hilo del motor de la salida: el latido lee sus fallos de pagina mayores
        // (lo que el motor deja para que lo apunte el latido: el motor no escribe archivos; pocos y raros)
        private static readonly System.Collections.Concurrent.ConcurrentQueue<string> avisos = new System.Collections.Concurrent.ConcurrentQueue<string>();

        // ================================================================== 1. AL EMPEZAR EL HILO DEL MOTOR (en el propio hilo)
        private static void TiempoRealPide()
        {
            FingeGiroLee();
            try { MotorTid = (int)PrioridadHilo.Este(); RocolaOsCodigoAnclado.Arranca(); } catch { }   // (la 53, S1) su numero de hilo (para contar sus fallos de pagina) y el codigo del sonido fijado en memoria (en un hilo de fondo)
            // su nombre en Linux (top -H, /proc/PID/task/N/comm): «sonido-motor» (el de .NET, «RocolaOs:salida-nueva», se corta a 15 letras
            // y queda igual que los otros hilos de la salida)
            try { prctl(PR_SET_NAME, System.Text.Encoding.ASCII.GetBytes("sonido-motor\0"), 0, 0, 0); } catch { }
            string v = null; try { v = Environment.GetEnvironmentVariable("ROCOLA_SN_TIEMPO_REAL"); } catch { }
            int prio = PrioridadTiempoReal, n;
            if (!string.IsNullOrEmpty(v))
            {
                if (v.Trim() == "0") { TiempoRealEstado = "apagado (ROCOLA_SN_TIEMPO_REAL=0): nice " + PrioridadHilo.Nice(ThreadPriority.Highest); avisos.Enqueue("el hilo del sonido SIN tiempo real (solo pruebas): " + TiempoRealEstado); return; }
                if (int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 1 && n <= 49) prio = n;
            }
            string que;
            try
            {
                int tid = (int)PrioridadHilo.Este();
                SchedParam p = new SchedParam { Prioridad = prio };
                if (sched_setscheduler(tid, SCHED_FIFO | SCHED_RESET_ON_FORK, ref p) == 0)
                {
                    EnTiempoReal = true;
                    TiempoRealEstado = "SCHED_FIFO " + prio;
                    que = "el hilo del sonido en tiempo real (SCHED_FIFO " + prio + "): escribe a la tarjeta por delante de todo lo demas";
                }
                else
                {
                    int e = Marshal.GetLastPInvokeError();
                    string lim = "";
                    Limite l;
                    if (getrlimit(RLIMIT_RTPRIO, out l) == 0) lim = "; RLIMIT_RTPRIO " + (l.Actual > 99 ? "sin limite" : l.Actual.ToString(CultureInfo.InvariantCulture));
                    if (sched_setscheduler(tid, SCHED_RR | SCHED_RESET_ON_FORK, ref p) == 0)
                    {
                        EnTiempoReal = true;
                        TiempoRealEstado = "SCHED_RR " + prio;
                        que = "el hilo del sonido en tiempo real (SCHED_RR " + prio + "; SCHED_FIFO no: error " + e + lim + ")";
                    }
                    else if (setpriority(0, (uint)tid, -20) == 0)
                    {
                        TiempoRealEstado = "nice -20";
                        que = "el hilo del sonido SIN tiempo real (error " + e + (e == EPERM ? ", sin permiso" : "") + lim + "): va en nice -20, lo mas que deja Linux sin tiempo real";
                    }
                    else
                    {
                        TiempoRealEstado = "nice " + PrioridadHilo.Nice(ThreadPriority.Highest);
                        que = "el hilo del sonido SIN tiempo real ni nice -20 (error " + e + lim + "): sigue en " + TiempoRealEstado;
                    }
                }
            }
            catch (Exception ex) { TiempoRealEstado = "nice " + PrioridadHilo.Nice(ThreadPriority.Highest); que = "el hilo del sonido SIN tiempo real (" + ex.GetType().Name + "): sigue en " + TiempoRealEstado; }
            avisos.Enqueue(que);
        }

        // ================================================================== 2. EL SEGURO (en cada vuelta del motor; sin disco ni cerrojos)
        private const long VentanaVigilaMs = 250;
        private const double GastoMaximo = 0.60;
        private static long vigilaDesde, vigilaCpuNs, ultimaMalaMs, frenoHastaMs;
        internal static long GirosFrenados;   // cuantas vueltas durmio el seguro (sesion)
        private static long CpuDelHiloNs()
        {
            Tiempo t;
            return clock_gettime(CLOCK_THREAD_CPUTIME_ID, out t) == 0 ? t.Segundos * 1000000000L + t.Nanos : -1;
        }
        // Una ventana de 250 ms en la que gasto mas del 60 % de un nucleo: frena 2 s (duerme 5 ms en cada vuelta: nunca gira sin dormir); si
        // vuelve a pasar antes de 10 s, deja el tiempo real para toda la sesion. Sano gasta menos del 5 % (una mezcla de 20 ms son microsegundos).
        private static void TiempoRealVigila()
        {
            long ahora = Stopwatch.GetTimestamp();
            long ms = Environment.TickCount64;
            if (vigilaDesde == 0) { vigilaDesde = ahora; vigilaCpuNs = CpuDelHiloNs(); return; }
            long pasaron = ahora - vigilaDesde;
            if (pasaron >= VentanaVigilaMs * Stopwatch.Frequency / 1000)
            {
                long cpu = CpuDelHiloNs();
                double pared = pasaron * 1e9 / Stopwatch.Frequency;
                double gasto = cpu >= 0 && vigilaCpuNs >= 0 ? (cpu - vigilaCpuNs) / pared : 0;
                vigilaDesde = ahora; vigilaCpuNs = cpu;
                if (gasto > GastoMaximo)
                {
                    bool otra = ultimaMalaMs != 0 && ms - ultimaMalaMs <= 10000;
                    ultimaMalaMs = ms; frenoHastaMs = ms + 2000;
                    if (otra && EnTiempoReal) DejaElTiempoReal("giro sin dormir dos veces en 10 s (" + (int)(gasto * 100) + " % de un nucleo)");
                    else if (!otra) avisos.Enqueue("el seguro frena el hilo del sonido 2 s: gastaba el " + (int)(gasto * 100) + " % de un nucleo (sano, menos del 5 %)");
                }
            }
            if (ms < frenoHastaMs) { GirosFrenados++; Thread.Sleep(5); }
        }
        // (solo pruebas) ROCOLA_SN_FINGE_GIRO=S[,S2...]: a los S segundos de empezar el hilo, 1,5 s girando sin dormir ni escribir (el fallo que el
        // seguro debe atajar). Sin la variable, nada.
        private static long[] fingeGiroEn; private static long fingeGiroBase, fingeGiroHasta;
        private static void FingeGiroLee()
        {
            string v = null; try { v = Environment.GetEnvironmentVariable("ROCOLA_SN_FINGE_GIRO"); } catch { }
            fingeGiroBase = Environment.TickCount64;
            if (string.IsNullOrEmpty(v)) return;
            System.Collections.Generic.List<long> l = new System.Collections.Generic.List<long>();
            foreach (string x in v.Split(',')) { double sg; if (double.TryParse(x.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out sg) && sg >= 0) l.Add((long)(sg * 1000)); }
            if (l.Count > 0) fingeGiroEn = l.ToArray();
        }
        private static bool FingeGiro()
        {
            long[] f = fingeGiroEn;
            if (f == null) return false;
            long t = Environment.TickCount64;
            if (t < fingeGiroHasta) return true;
            for (int i = 0; i < f.Length; i++)
                if (f[i] >= 0 && t - fingeGiroBase >= f[i]) { f[i] = -1; fingeGiroHasta = t + 1500; return true; }
            return false;
        }
        private static void DejaElTiempoReal(string porque)
        {
            EnTiempoReal = false;
            try
            {
                SchedParam p = new SchedParam { Prioridad = 0 };
                int tid = (int)PrioridadHilo.Este();
                sched_setscheduler(tid, SCHED_OTHER | SCHED_RESET_ON_FORK, ref p);
                setpriority(0, (uint)tid, PrioridadHilo.Nice(ThreadPriority.Highest));
            }
            catch { }
            TiempoRealEstado = "dejado (" + porque + "): nice " + PrioridadHilo.Nice(ThreadPriority.Highest);
            avisos.Enqueue("EL HILO DEL SONIDO DEJA EL TIEMPO REAL para esta sesion: " + porque + "; vuelve a nice " + PrioridadHilo.Nice(ThreadPriority.Highest));
        }

        // ================================================================== 3. LA MEDIDA DEL HUECO (en el motor, al escribir; sin reservar nada)
        private static long huecoGcAntes = -1;            // la pausa total de la recoleccion (ticks de TimeSpan) en la ultima escritura
        internal static int HuecoMaxMs, HuecoMaxGcMs;     // el mayor hueco de la sesion y lo que de el fue recoleccion
        private static int huecoAvisoMs, huecoAvisoGcMs;  // el mayor desde el ultimo aviso (lo apunta el latido)
        private static long huecoAvisoTick = long.MinValue / 2;
        // (la 55, MEMORIA2) CUAL limpieza: cuantas de cada generacion hubo desde la escritura anterior en el hueco mayor del minuto (GC.CollectionCount no reserva nada;
        // la cuenta de la generacion 0 incluye las de 1 y 2). El renglon (en el latido de la pantalla) pregunta despues los detalles de la ultima de esa clase.
        private static int huecoCuentaAntes0, huecoCuentaAntes1, huecoCuentaAntes2, huecoAvisoD0, huecoAvisoD1, huecoAvisoD2;
        private static string DetalleDeLaLimpieza(int d0, int d1, int d2)
        {
            try
            {
                if (d0 <= 0) return "";
                GCKind k = d2 > 0 ? GCKind.FullBlocking : GCKind.Ephemeral;
                GCMemoryInfo gi = GC.GetGCMemoryInfo(k);
                if (d2 > 0) { GCMemoryInfo fo = GC.GetGCMemoryInfo(GCKind.Background); if (fo.Index > gi.Index) gi = fo; }   // (la 59) la mas nueva de las dos: antes, con UNA bloqueante en la sesion (las hay al arrancar), se echaba la culpa siempre a esa vieja aunque la del hueco fuera de fondo
                System.Text.StringBuilder sb = new System.Text.StringBuilder(160);
                sb.Append("; limpiezas en ese hueco: ").Append(d0 - d1).Append(" de generacion 0, ").Append(d1 - d2).Append(" de 1 y ").Append(d2).Append(" de 2");
                if (gi.Index > 0)
                {
                    double pm = 0; foreach (TimeSpan p in gi.PauseDurations) pm += p.TotalMilliseconds;
                    sb.Append("; la ultima de esa clase (n. ").Append(gi.Index).Append("): generacion ").Append(gi.Generation).Append(gi.Compacted ? ", compacto" : ", sin compactar")
                      .Append(gi.Concurrent ? ", de fondo" : ", bloqueante").Append(", pauso ").Append(pm.ToString("0", CultureInfo.InvariantCulture)).Append(" ms, sobrevivio ")
                      .Append((gi.PromotedBytes >> 20).ToString(CultureInfo.InvariantCulture)).Append(" MB de un monton de ").Append((gi.HeapSizeBytes >> 20).ToString(CultureInfo.InvariantCulture)).Append(" MB");
                    // (la 59, el porque de una bloqueante: .NET deja de limpiar de fondo cuando la memoria del equipo pasa de «alta») lo que habia ocupado al empezar esa limpieza y desde cuanto es alta
                    if (gi.TotalAvailableMemoryBytes > 0)
                        sb.Append("; memoria del equipo ocupada ").Append((gi.MemoryLoadBytes >> 20).ToString(CultureInfo.InvariantCulture)).Append(" de ").Append((gi.TotalAvailableMemoryBytes >> 20).ToString(CultureInfo.InvariantCulture))
                          .Append(" MB (es alta desde ").Append((gi.HighMemoryLoadThresholdBytes >> 20).ToString(CultureInfo.InvariantCulture)).Append(" MB)");
                }
                return sb.ToString();
            }
            catch { return ""; }
        }
        private static long PausaGcTicks() { try { return GC.GetTotalPauseDuration().Ticks; } catch { return -1; } }
        // lo que estuvo parado el programa por la recoleccion desde la ultima escritura (ms; 0 si no se sabe)
        private static int GcDesdeLaUltimaEscritura()
        {
            long g = PausaGcTicks();
            return g >= 0 && huecoGcAntes >= 0 ? (int)Math.Min(int.MaxValue, (g - huecoGcAntes) / TimeSpan.TicksPerMillisecond) : 0;
        }
        // justo antes de poner la marca de esta escritura (ultimaEscritura es la de la anterior)
        private static void HuecoAlEscribir(long ahora)
        {
            if (ultimaEscritura != 0)
            {
                int ms = (int)Math.Min(int.MaxValue, Math.Max(0L, (ahora - ultimaEscritura) * 1000 / Stopwatch.Frequency));
                if (ms > HuecoMaxMs) { HuecoMaxMs = ms; HuecoMaxGcMs = GcDesdeLaUltimaEscritura(); }
                if (ms > huecoAvisoMs)
                {
                    huecoAvisoMs = ms; huecoAvisoGcMs = GcDesdeLaUltimaEscritura();
                    huecoAvisoD0 = GC.CollectionCount(0) - huecoCuentaAntes0; huecoAvisoD1 = GC.CollectionCount(1) - huecoCuentaAntes1; huecoAvisoD2 = GC.CollectionCount(2) - huecoCuentaAntes2;
                }
            }
            huecoGcAntes = PausaGcTicks();
            huecoCuentaAntes0 = GC.CollectionCount(0); huecoCuentaAntes1 = GC.CollectionCount(1); huecoCuentaAntes2 = GC.CollectionCount(2);
        }

        // (la 55, MEMORIA2, para la orden --prueba-hueco-gc) un hueco fingido con una limpieza de generacion 2 en medio: lo que diria el renglon
        internal static string HuecoGcParaPrueba()
        {
            long a = Stopwatch.GetTimestamp();
            ultimaEscritura = a;
            HuecoAlEscribir(a);                 // (la «escritura anterior»)
            GC.Collect(2, GCCollectionMode.Forced, true);
            System.Threading.Thread.Sleep(30);
            HuecoAlEscribir(Stopwatch.GetTimestamp());
            return huecoAvisoMs + " ms; gc " + huecoAvisoGcMs + " ms" + DetalleDeLaLimpieza(huecoAvisoD0, huecoAvisoD1, huecoAvisoD2);
        }

        // para rocola-vivo.txt (sin espacios): fifo10, rr10, nice-20, nice-16, dejado, apagado
        internal static string TiempoRealCorto()
        {
            string e = TiempoRealEstado ?? "";
            if (e.Length == 0) return "-";
            if (e.StartsWith("dejado", StringComparison.Ordinal)) return "dejado";
            if (e.StartsWith("apagado", StringComparison.Ordinal)) return "apagado";
            return e.Replace("SCHED_", "").ToLowerInvariant().Replace(" ", "");
        }

        // ================================================================== 4. LOS HILOS DE LA LIMPIEZA DE LA MEMORIA (GC)
        // Con la recoleccion de servidor (RocolaXp.csproj) la hacen sus propios hilos («.NET Server GC», uno por nucleo): mientras trabajan TODO
        // el programa espera (tambien el sonido), asi que van en la prioridad del sonido (nice -16, la de la musica de XP): una limpieza que
        // tarda menos es menos espera para todos. Los de la limpieza de fondo («.NET BGC»: la generacion 2 mientras el programa sigue) van en la
        // normal de la rocola (nice -6, la de la pantalla): asi su parte con todo parado no se queda atras, y la de en paralelo no le quita a la
        // pantalla mas que su parte. Linux los hace nacer con la prioridad del hilo que los creo (a veces uno de fondo, nice 19): se miran cada
        // 30 s (nacen cuando la primera limpieza los pide). Sin la de servidor, solo los de fondo.
        // (revision 51, K1 y K2) la revision lee /proc/self/task/*/comm de todos los hilos: va en un HILO DE FONDO (no en el latido de la pantalla),
        // y el primer minuto cada ~3 s (los hilos de la limpieza que nacen tarde heredan un nice malo hasta que se miran), despues cada 30 s.
        private static long gcHilosMirado = long.MinValue / 2, gcHilosInicio;
        private static volatile bool gcHilosDicho;
        private static int gcHilosCorriendo;
        private static void PrioridadDeLaLimpieza()
        {
            long ahora = Environment.TickCount64;
            if (gcHilosInicio == 0) gcHilosInicio = ahora;
            long cada = ahora - gcHilosInicio < 60000 ? 3000 : 30000;
            if (ahora - gcHilosMirado < cada) return;
            if (Interlocked.CompareExchange(ref gcHilosCorriendo, 1, 0) != 0) return;
            gcHilosMirado = ahora;
            try
            {
                RocolaOs.Hilo("gc-prioridad", delegate
                {
                    try { PrioridadDeLaLimpiezaYa(); FotoDeCadaRato(); } catch { }
                    finally { Volatile.Write(ref gcHilosCorriendo, 0); }
                });
            }
            catch { Volatile.Write(ref gcHilosCorriendo, 0); }
        }
        // (la 65) PrioridadHilo.NiceDelHilo sin los ~16 KB de ReadAllText ni los 50 pedazos del renglon: campo 19 de «stat»; int.MinValue si no se pudo
        internal static int NiceSinPedir(uint tid)
        {
            string st = Proc("/proc/self/task/" + tid + "/stat");
            int i = st != null ? st.LastIndexOf(')') : -1;
            if (i < 0 || i + 2 > st.Length) return int.MinValue;
            ReadOnlySpan<char> r = st.AsSpan(i + 2);
            for (int k = 0; k < 16; k++) { int e = r.IndexOf(' '); if (e < 0) return int.MinValue; r = r.Slice(e + 1); }
            int f = r.IndexOf(' '), v;
            return int.TryParse(f < 0 ? r : r.Slice(0, f), out v) ? v : int.MinValue;
        }
        private static void PrioridadDeLaLimpiezaYa()
        {
            int svr = PrioridadHilo.Nice(ThreadPriority.Highest), bgc = PrioridadHilo.Nice(ThreadPriority.Normal), nSvr = 0, nBgc = 0, puestos = 0;
            string[] hs;
            try { hs = System.IO.Directory.GetDirectories("/proc/self/task"); } catch { return; }
            Span<byte> letras = stackalloc byte[64];   // (la 59: el nombre de un hilo son 15 letras; ReadAllText pedia ~15 KB por hilo, 2 MB por minuto)
            foreach (string h in hs)
            {
                string nombre;
                try { using (Microsoft.Win32.SafeHandles.SafeFileHandle a = System.IO.File.OpenHandle(h + "/comm")) nombre = System.Text.Encoding.UTF8.GetString(letras.Slice(0, System.IO.RandomAccess.Read(a, letras, 0))).Trim(); } catch { continue; }
                int quiero;
                if (nombre.StartsWith(".NET Server GC", StringComparison.Ordinal)) { quiero = svr; nSvr++; }
                else if (nombre.StartsWith(".NET BGC", StringComparison.Ordinal)) { quiero = bgc; nBgc++; }
                else continue;
                uint tid;
                if (!uint.TryParse(System.IO.Path.GetFileName(h), NumberStyles.Integer, CultureInfo.InvariantCulture, out tid)) continue;
                if (NiceSinPedir(tid) == quiero) continue;
                if (setpriority(0, tid, quiero) == 0) puestos++;
            }
            if (!gcHilosDicho && (nSvr > 0 || nBgc > 0) && puestos > 0)
            {
                gcHilosDicho = true;
                avisos.Enqueue("la limpieza de la memoria (GC " + (System.Runtime.GCSettings.IsServerGC ? "de servidor" : "de estacion") + "): "
                    + (nSvr > 0 ? nSvr + " hilos en nice " + svr : "en el hilo que pide memoria") + "; la de fondo (" + nBgc + ") en nice " + bgc);
            }
        }

        // ================================================================== EN EL LATIDO (hilo de la pantalla): la bitacora
        private static void TiempoRealLatido()
        {
            PrioridadDeLaLimpieza();
            string a;
            while (avisos.TryDequeue(out a)) RocolaOs.Apunta(NombreFuncion, a);
            int m = huecoAvisoMs, colchon = RetrasoTarjetaMs;
            long ahora = Environment.TickCount64;
            if (m > colchon / 2 && ahora - huecoAvisoTick >= 60000)
            {
                huecoAvisoTick = ahora; int g = huecoAvisoGcMs; huecoAvisoMs = 0; huecoAvisoGcMs = 0;
                string detalle = g > 0 ? DetalleDeLaLimpieza(huecoAvisoD0, huecoAvisoD1, huecoAvisoD2) : "";
                RocolaOs.Apunta(NombreFuncion, "el motor tardo " + m + " ms en volver a escribir (el colchon de la tarjeta es de " + colchon + " ms)"
                    + (g > 0 ? "; de ellos, " + g + " ms con todo el programa parado ordenando la memoria (GC)" + detalle : "; sin paradas de la memoria (GC) en ese tiempo")
                    + "; tiempo real: " + TiempoRealEstado + (GirosFrenados > 0 ? "; el seguro freno " + GirosFrenados + " vueltas" : ""));
                ApuntaEsperas();
            }
        }
    }
}
