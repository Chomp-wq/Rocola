// LA MEMORIA DE VERDAD Y LA DE C DEVUELTA AL SISTEMA (la 53, encargo M; PLAN_53_MEMORIA.md A1 y A8). Una funcion de Rocola OS, «memoria»
// (siempre encendida con ROCOLA_OS=1: su clave se ignora), AUTOMATICA: no cambia nada de lo que se ve ni de lo que se oye.
//
// POR QUE: la bitacora del bar (sistema-51, 5-12-2026) dice que rocola-xp pasa de ~150 MB a ~1 980 MB de memoria de trabajo en 2-3 horas con
// solo 350-520 MB de objetos vivos de .NET; la bitacora solo sabia decir «trabajo», «privada» y GC.GetTotalMemory (lo vivo), asi que no se
// sabia DE QUE crece. Desde la 53:
//   (1) LO QUE SE MIDE (Foto): de .NET lo que de verdad pide al sistema (GC.GetGCMemoryInfo: el monton tras la ultima limpieza, lo
//       COMPROMETIDO y lo FRAGMENTADO) y sus pausas (GC.GetTotalPauseDuration y la mayor que se alcanzo a ver); de C (malloc de glibc,
//       mallinfo2: la arena, lo en uso, lo libre que no se devolvio y lo de mmap); y de Linux el RSS, lo anonimo y los hilos (/proc/self/status).
//       Va (a) en los renglones «Pantalla parada» y «pantalla parada» (Codigo/MedidasBitacora.cs, gancho g920, ContextoDeParada) y (b) en
//       /run/rocola-vivo.txt («mem_*»), con la foto que toma este hilo cada 15 s (en el hilo de la pantalla no se llama a mallinfo2: recorre
//       las arenas con su cerrojo).
//   (2) MALLOC_TRIM (la memoria de C que glibc no devuelve sola): un hilo propio llama a malloc_trim(0) cada TrimCadaMs (3 min) si nadie
//       esta eligiendo (ni el buscador, ni un disco, ni Ctrl+F3, ni la ayuda abiertos y ningun boton en 20 s), al quedar la rocola libre, y
//       como mucho cada TrimForzadoMs (15 min) aunque alguien elija. NUNCA en el hilo del sonido ni en el de la pantalla. El hilo va a la
//       prioridad normal de la rocola, no al fondo: malloc_trim tiene el cerrojo de cada arena mientras la recorre, y uno en nice 19 que se
//       quedara sin procesador a media vuelta dejaria esperando a quien pida memoria (la pantalla, las portadas). Se apunta lo que tardo y lo
//       que bajo el RSS; si una vuelta tardara mas de TrimLentoMs (40 ms), las siguientes van DESPACIO: como mucho cada TrimForzadoMs y
//       solo sin nadie eligiendo (o con la rocola libre), nunca forzadas (en la maquina de pruebas, con 2 arenas, tardaron de 14 a 69 ms).
//       ROCOLA_MALLOC_TRIM=0 lo apaga (las pruebas que miden lo de antes); ROCOLA_MALLOC_TRIM_S=N cambia los 3 min (pruebas).
//   (3) LAS VARIABLES DE glibc las pone el lanzador (usr/bin/rocola: MALLOC_ARENA_MAX=2, MALLOC_MMAP_THRESHOLD_=262144,
//       MALLOC_TRIM_THRESHOLD_=1048576): aqui solo se dicen en la bitacora al arrancar, para saber con que corrio.
// Medido con Pruebas/RocolaOs/memoria/prueba.sh (la sesion larga con la biblioteca del tamano de la del bar): ver ahi y el informe de la 53.
//
// (A8, el otro renglon) LA BITACORA YA NO SE COME CON «N cancion(es) de Spotify no salen»: se apuntaba en cada tecla (cada vez que se volvia a
// mezclar la misma respuesta de Spotify) y llenaba rocola_os_bitacora.txt (256 KB) en unas 2 horas; ahora una vez por consulta (UnaVez).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMemoria()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsMemoria.Nombre,
                Que = "la memoria de verdad en la bitacora y en rocola-vivo.txt, y la de C devuelta al sistema (malloc_trim)",
                DeFabrica = true, Siempre = true,
                Arranca = f => RocolaOsMemoria.Arranca(),
                Latido = RocolaOsMemoria.Late,
                Vivo = (f, sb) => RocolaOsMemoria.Renglones(sb),
                ParaAlCerrar = razon => RocolaOsMemoria.Para(),
            });
        }

        // (la 59) que se hacia, en una palabra (textos fijos: no reserva nada)
        internal string RocolaOsMemoriaVista()
        {
            return libBuilding ? "armando la biblioteca" : attractOn ? "en la atraccion" : ajustesAbiertos ? "en Ctrl+F3" : searchOpen ? "en el buscador" : (panelSongs != null && panelSongs.Visible) ? "en un disco" : "en la pared";
        }

        // ¿alguien esta eligiendo? (en el hilo de la pantalla) lo de la calma del cielo, con 20 s de boton
        internal bool RocolaOsMemoriaEligiendo()
        {
            return searchOpen || ajustesAbiertos || AsistenteVisible || (panelSongs != null && panelSongs.Visible) || (DateTime.Now - lastInput).TotalSeconds < 20;
        }
    }

    internal static class RocolaOsMemoria
    {
        internal const string Nombre = "memoria";
        internal const int FotoCadaMs = 15000, FotoCCadaMs = 60000, TrimLibreMinMb = 32, TrimCadaMs = 180000, TrimForzadoMs = 900000, TrimLentoMs = 40;

        // ---------------------------------------------------------------- lo que se mide
        [StructLayout(LayoutKind.Sequential)]
        private struct Mallinfo2 { public UIntPtr arena, ordblks, smblks, hblks, hblkhd, usmblks, fsmblks, uordblks, fordblks, keepcost; }
        [DllImport("libc", EntryPoint = "mallinfo2")] private static extern Mallinfo2 mallinfo2();
        [DllImport("libc", EntryPoint = "malloc_trim")] private static extern int malloc_trim(UIntPtr pad);

        internal sealed class Foto
        {
            internal long GcMonton, GcComprometida, GcFragmentada, GcPausaTotalMs, GcPausaMaxMs, GcPedidoBytes = -1;   // (GcPedidoBytes: GC.GetTotalAllocatedBytes, lo que el programa ha pedido en total al monton de .NET)
            internal int Gc0, Gc1, Gc2;
            internal long CArena = -1, CEnUso = -1, CLibre = -1, CMmap = -1;   // (-1: sin mallinfo2, p. ej. una glibc vieja)
            internal long TexBytes = -1, SkiaCache = -1, SkiaLetras = -1; internal int TexVivas = -1;   // las texturas de la rocola en la tarjeta (en esta maquina con llvmpipe son memoria de C; en el A4, de la tarjeta) y las memorias de Skia
            internal long RssKb = -1, AnonKb = -1, ArchivoKb = -1, CompartidaKb = -1; internal int Hilos = -1;   // (lo de archivo y lo compartido: en el A4 los mapas de la tarjeta -r600- caen ahi, no en lo anonimo)
        }

        private static int sinMallinfo;   // 1: la glibc no la tiene (no se vuelve a probar)
        private static long pausaMaxTicks, ultimoIndiceGc = -1;
        private static readonly object cerrojoPausa = new object();
        // (la 55, B3) la mayor de la noche para el diario del telefono: la que el diario se lleva (TomaPausaNocheTicks) y vuelve a empezar. Cada
        // limpieza cuenta una sola vez (por su numero, en cada clase): la misma vista en dos fotos no se cuenta otra vez en la noche siguiente
        private static long pausaNocheTicks = -1;
        private static readonly long[] indiceNoche = new long[3];
        private static readonly GCKind[] ClasesGc = { GCKind.Ephemeral, GCKind.FullBlocking, GCKind.Background };

        // la mayor pausa de la limpieza de .NET que se alcanzo a ver (la ultima de cada clase, en cada foto: no las ve todas)
        private static void MiraPausas()
        {
            for (int j = 0; j < ClasesGc.Length; j++)
            {
                GCMemoryInfo gi = GC.GetGCMemoryInfo(ClasesGc[j]);
                if (gi.Index == 0) continue;
                long m = 0;
                foreach (TimeSpan p in gi.PauseDurations) if (p.Ticks > m) m = p.Ticks;
                lock (cerrojoPausa)
                {
                    if (m > pausaMaxTicks) pausaMaxTicks = m; if (gi.Index > ultimoIndiceGc) ultimoIndiceGc = gi.Index;
                    if (gi.Index > indiceNoche[j]) { indiceNoche[j] = gi.Index; if (m > pausaNocheTicks) pausaNocheTicks = m; }
                }
            }
        }
        // (la 55, B3) la mayor pausa vista desde la vez anterior (en ticks), o -1 si desde entonces no se vio ninguna limpieza nueva
        internal static long TomaPausaNocheTicks() { lock (cerrojoPausa) { long r = pausaNocheTicks; pausaNocheTicks = -1; return r; } }
        // (la 55, B3) la ultima foto (la memoria de trabajo, RssKb, para el diario de la noche); null antes de la primera
        internal static Foto Ultima { get { return ultima; } }

        internal static Foto Toma(bool conC)
        {
            Foto f = new Foto();
            try
            {
                GCMemoryInfo gi = GC.GetGCMemoryInfo(GCKind.Any);
                f.GcMonton = gi.HeapSizeBytes; f.GcComprometida = gi.TotalCommittedBytes; f.GcFragmentada = gi.FragmentedBytes;
                f.GcPausaTotalMs = (long)GC.GetTotalPauseDuration().TotalMilliseconds;
                MiraPausas();
                lock (cerrojoPausa) f.GcPausaMaxMs = pausaMaxTicks / TimeSpan.TicksPerMillisecond;
                f.Gc0 = GC.CollectionCount(0); f.Gc1 = GC.CollectionCount(1); f.Gc2 = GC.CollectionCount(2);
                f.GcPedidoBytes = GC.GetTotalAllocatedBytes(false);   // (la 55, MEMORIA2: la version sin precision no para a nadie ni reserva nada)
            }
            catch { }
            if (conC && Volatile.Read(ref sinMallinfo) == 0)
            {
                try
                {
                    Mallinfo2 m = mallinfo2();
                    f.CArena = (long)(ulong)m.arena; f.CEnUso = (long)(ulong)m.uordblks; f.CLibre = (long)(ulong)m.fordblks; f.CMmap = (long)(ulong)m.hblkhd;
                }
                catch { Volatile.Write(ref sinMallinfo, 1); }
            }
#if ROCOLA_GPU
            try { f.TexBytes = TexturasGl.Bytes; f.TexVivas = TexturasGl.Vivas; } catch { }
#endif
            try { f.SkiaCache = SkiaSharp.SKGraphics.GetResourceCacheTotalBytesUsed(); f.SkiaLetras = SkiaSharp.SKGraphics.GetFontCacheUsed(); } catch { }
            LeeStatus(f);
            return f;
        }

        private static void LeeStatus(Foto f)
        {
            try
            {
                foreach (string l in File.ReadAllLines("/proc/self/status"))
                {
                    if (l.StartsWith("VmRSS:", StringComparison.Ordinal)) f.RssKb = Kb(l);
                    else if (l.StartsWith("RssAnon:", StringComparison.Ordinal)) f.AnonKb = Kb(l);
                    else if (l.StartsWith("RssFile:", StringComparison.Ordinal)) f.ArchivoKb = Kb(l);
                    else if (l.StartsWith("RssShmem:", StringComparison.Ordinal)) f.CompartidaKb = Kb(l);
                    else if (l.StartsWith("Threads:", StringComparison.Ordinal)) { int h; if (int.TryParse(l.Substring(8).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) f.Hilos = h; }
                }
            }
            catch { }
        }
        private static long Kb(string l)
        {
            string s = l.Substring(l.IndexOf(':') + 1).Trim();
            int k = s.IndexOf(' '); if (k > 0) s = s.Substring(0, k);
            long v; return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : -1;
        }
        private static string Mb(long b) { return b < 0 ? "?" : (b >> 20).ToString(CultureInfo.InvariantCulture); }
        private static string MbKb(long kb) { return kb < 0 ? "?" : (kb >> 10).ToString(CultureInfo.InvariantCulture); }

        // g920 (Codigo/MedidasBitacora.cs, ContextoDeParada, en el hilo del vigia de la pantalla): lo que se anade al renglon de la parada
        internal static string Contexto()
        {
            try
            {
                Foto f = Toma(true);
                StringBuilder s = new StringBuilder(220);
                s.Append(", gc_comprometida=").Append(Mb(f.GcComprometida)).Append(" MB, gc_monton=").Append(Mb(f.GcMonton))
                 .Append(" MB, gc_fragmentada=").Append(Mb(f.GcFragmentada)).Append(" MB, gc_pausas=").Append(f.GcPausaTotalMs.ToString(CultureInfo.InvariantCulture))
                 .Append(" ms (la mayor vista ").Append(f.GcPausaMaxMs.ToString(CultureInfo.InvariantCulture)).Append(" ms)");
                if (f.CArena >= 0)
                    s.Append(", c_arena=").Append(Mb(f.CArena)).Append(" MB, c_en_uso=").Append(Mb(f.CEnUso)).Append(" MB, c_libre=").Append(Mb(f.CLibre))
                     .Append(" MB, c_mmap=").Append(Mb(f.CMmap)).Append(" MB");
                if (f.TexVivas >= 0) s.Append(", texturas=").Append(f.TexVivas.ToString(CultureInfo.InvariantCulture)).Append(" (").Append(Mb(f.TexBytes)).Append(" MB)");
                s.Append(", skia=").Append(Mb(f.SkiaCache)).Append("+").Append(Mb(f.SkiaLetras)).Append(" MB");
                s.Append(", rss=").Append(MbKb(f.RssKb)).Append(" MB (anon=").Append(MbKb(f.AnonKb)).Append(", archivo=").Append(MbKb(f.ArchivoKb)).Append(", compartida=").Append(MbKb(f.CompartidaKb)).Append(" MB)");
                return s.ToString();
            }
            catch { return ""; }
        }

        // ---------------------------------------------------------------- el hilo
        private static Thread hilo;
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static volatile bool parar, eligiendo = true, libre;
        private static volatile Foto ultima;
        private static bool trimApagado, despacio;
        private static int trimCadaMs = TrimCadaMs;
        private static long trimVeces, trimMsMax, trimMsTotal, trimBajoKb;   // (lo lee la pantalla para vivo.txt: con Interlocked/Volatile)

        internal static void Arranca()
        {
            try
            {
                string v = Environment.GetEnvironmentVariable("ROCOLA_MALLOC_TRIM");
                trimApagado = v == "0";
                int s; string vs = Environment.GetEnvironmentVariable("ROCOLA_MALLOC_TRIM_S");
                if (!string.IsNullOrEmpty(vs) && int.TryParse(vs, NumberStyles.Integer, CultureInfo.InvariantCulture, out s) && s >= 5 && s <= 86400) trimCadaMs = s * 1000;
                int mn; string vm = Environment.GetEnvironmentVariable("ROCOLA_MALLOC_TRIM_MIN_MB");   // (pruebas: 0 = como antes, siempre)
                if (!string.IsNullOrEmpty(vm) && int.TryParse(vm, NumberStyles.Integer, CultureInfo.InvariantCulture, out mn) && mn >= 0 && mn <= 4096) trimLibreMinMb = mn;
                StringBuilder q = new StringBuilder();
                foreach (string k in new string[] { "MALLOC_ARENA_MAX", "MALLOC_MMAP_THRESHOLD_", "MALLOC_TRIM_THRESHOLD_" })
                {
                    string x = Environment.GetEnvironmentVariable(k);
                    q.Append(q.Length > 0 ? ", " : "").Append(k).Append('=').Append(string.IsNullOrEmpty(x) ? "(sin poner)" : x);
                }
                RocolaOs.Apunta(Nombre, "glibc: " + q + "; malloc_trim " + (trimApagado ? "APAGADO (ROCOLA_MALLOC_TRIM=0)" : "cada " + (trimCadaMs / 1000) + " s sin nadie eligiendo, al quedar libre y como mucho cada " + (TrimForzadoMs / 60000) + " min")
                    + "; GC " + (System.Runtime.GCSettings.IsServerGC ? "de servidor" : "de estacion") + ", " + Environment.ProcessorCount + " nucleos");
            }
            catch { }
            RocolaOsLimpiezas.Arranca();   // (la 59) las limpiezas grandes, una por una (RocolaOs.LimpiezasGrandes.cs)
            hilo = RocolaOs.Hilo("memoria", ThreadPriority.Normal, Corre);
        }

        // en el hilo de la pantalla, cada segundo: solo copia dos banderas (nada de memoria aqui)
        internal static void Late(Form1 r)
        {
            bool e = true, l = false;
            try { e = r.RocolaOsMemoriaEligiendo(); l = r.RocolaOsLibre(); } catch { }
            try { RocolaOsLimpiezas.Haciendo(r.RocolaOsMemoriaVista()); } catch { }   // (la 59: que se estaba haciendo, para el renglon de una limpieza larga)
            bool eraLibre = libre;
            eligiendo = e; libre = l;
            if (l && !eraLibre) despierta.Set();   // (al quedar libre: una vuelta ya)
        }

        internal static void Para()
        {
            parar = true;
            try { despierta.Set(); } catch { }
            Thread t = hilo;
            if (t != null) { try { t.Join(2000); } catch { } }
        }

        // (la 55, MEMORIA2) lo que se pide al monton de .NET por minuto y las limpiezas por minuto: ventanas de 60 s mirando dos fotos
        private static long ventTick = -1, ventPedido, horaTick = -1, horaPedido; private static int ventG0, ventG1, ventG2, horaG0, horaG1, horaG2;
        private static double pedidoMbMin = -1, pedidoMbMinMax, g0Min = -1, g1Min = -1, g2Min = -1;   // (los lee la pantalla para vivo.txt: son doubles de 64 bits, sin desgarro en x64)
        private static void Ritmo(Foto f, long ahora)
        {
            if (f.GcPedidoBytes < 0) return;
            if (ventTick < 0) { ventTick = ahora; ventPedido = f.GcPedidoBytes; ventG0 = f.Gc0; ventG1 = f.Gc1; ventG2 = f.Gc2; horaTick = ahora; horaPedido = f.GcPedidoBytes; horaG0 = f.Gc0; horaG1 = f.Gc1; horaG2 = f.Gc2; return; }
            long dt = ahora - ventTick;
            if (dt >= 60000)
            {
                double min = dt / 60000.0;
                pedidoMbMin = (f.GcPedidoBytes - ventPedido) / 1048576.0 / min;
                if (pedidoMbMin > pedidoMbMinMax) pedidoMbMinMax = pedidoMbMin;
                g0Min = (f.Gc0 - ventG0) / min; g1Min = (f.Gc1 - ventG1) / min; g2Min = (f.Gc2 - ventG2) / min;
                ventTick = ahora; ventPedido = f.GcPedidoBytes; ventG0 = f.Gc0; ventG1 = f.Gc1; ventG2 = f.Gc2;
            }
            long dh = ahora - horaTick;
            if (dh >= 3600000)
            {
                double h = dh / 60000.0;
                RocolaOs.Apunta(Nombre, "en la ultima hora el programa pidio al monton de .NET " + ((f.GcPedidoBytes - horaPedido) / 1048576.0 / h).ToString("0.0", CultureInfo.InvariantCulture)
                    + " MB por minuto (el minuto mayor, " + pedidoMbMinMax.ToString("0.0", CultureInfo.InvariantCulture) + "); limpiezas por minuto (generacion 0 o mas / 1 o mas / 2): "
                    + ((f.Gc0 - horaG0) / h).ToString("0.0", CultureInfo.InvariantCulture) + " / " + ((f.Gc1 - horaG1) / h).ToString("0.0", CultureInfo.InvariantCulture) + " / " + ((f.Gc2 - horaG2) / h).ToString("0.00", CultureInfo.InvariantCulture)
                    + "; la pausa mayor vista " + f.GcPausaMaxMs + " ms" + RocolaOsLimpiezas.Hora());
                horaTick = ahora; horaPedido = f.GcPedidoBytes; horaG0 = f.Gc0; horaG1 = f.Gc1; horaG2 = f.Gc2; pedidoMbMinMax = 0;
            }
        }

        private static void Corre()
        {
            long ahora = Environment.TickCount64, ultimoTrim = ahora, ultimaFoto = long.MinValue / 2, ultimaFotoC = long.MinValue / 2;
            bool libreVisto = false;
            while (!parar)
            {
                despierta.WaitOne(5000);
                if (parar) break;
                RocolaOsLimpiezas.Escribe();
                ahora = Environment.TickCount64;
                if (ahora - ultimaFoto >= FotoCadaMs)
                {
                    // (la 55, MEMORIA1) mallinfo2 recorre todos los trozos libres de cada arena CON el cerrojo de glibc tomado (quien pida memoria espera):
                    // solo cada 60 s; entre una y otra, lo de C de la foto anterior
                    bool conC = ahora - ultimaFotoC >= FotoCCadaMs;
                    Foto previa = ultima;
                    Foto nueva = Toma(conC);
                    if (conC) ultimaFotoC = ahora;
                    else if (previa != null) { nueva.CArena = previa.CArena; nueva.CEnUso = previa.CEnUso; nueva.CLibre = previa.CLibre; nueva.CMmap = previa.CMmap; }
                    ultima = nueva; ultimaFoto = ahora;
                    Ritmo(nueva, ahora);
                }
                if (trimApagado) continue;
                bool l = libre, e = eligiendo;
                bool toca = false; string porQue = null;
                if (l && !libreVisto) { toca = true; porQue = "la rocola quedo libre"; }
                else if (!despacio && !e && ahora - ultimoTrim >= trimCadaMs) { toca = true; porQue = "nadie elige"; }
                else if (!despacio && ahora - ultimoTrim >= TrimForzadoMs) { toca = true; porQue = "pasaron " + (TrimForzadoMs / 60000) + " min"; }
                else if (despacio && !e && ahora - ultimoTrim >= TrimForzadoMs) { toca = true; porQue = "nadie elige (despacio)"; }
                else if (despacio && l && ahora - ultimoTrim >= trimCadaMs) { toca = true; porQue = "libre"; }
                libreVisto = l;
                if (!toca) continue;
                ultimoTrim = ahora;
                // (la 55, MEMORIA1) malloc_trim recorre lo mismo con el mismo cerrojo: solo si la ultima foto dice que hay algo que devolver
                Foto uf = ultima;
                if (uf != null && uf.CLibre >= 0 && uf.CLibre < (long)trimLibreMinMb << 20) { trimSaltado++; continue; }
                Trim(porQue);
            }
        }

        private static long trimSaltado;
        private static int trimLibreMinMb = TrimLibreMinMb;

        private static void Trim(string porQue)
        {
            try
            {
                Foto a = new Foto(); LeeStatus(a);
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                malloc_trim(UIntPtr.Zero);
                long ms = (long)RocolaOs.Ms(t0);
                Foto d = new Foto(); LeeStatus(d);
                long bajo = (a.RssKb >= 0 && d.RssKb >= 0) ? a.RssKb - d.RssKb : 0;
                long n = Interlocked.Increment(ref trimVeces);
                Interlocked.Add(ref trimMsTotal, ms);
                if (ms > Volatile.Read(ref trimMsMax)) Volatile.Write(ref trimMsMax, ms);
                if (bajo > 0) Interlocked.Add(ref trimBajoKb, bajo);
                if (ms > TrimLentoMs && !despacio)
                {
                    despacio = true;
                    RocolaOs.Apunta(Nombre, "malloc_trim tardo " + ms + " ms: desde ahora como mucho cada " + (TrimForzadoMs / 60000) + " min y solo sin nadie eligiendo (o con la rocola libre)");
                }
                // (en la bitacora: las primeras 5, despues una de cada 20 y las que bajan 64 MB o mas o tardan mas de 10 ms)
                if (n <= 5 || n % 20 == 0 || bajo >= 65536 || ms > 10)
                    RocolaOs.Apunta(Nombre, "malloc_trim n." + n + " (" + porQue + "): " + ms + " ms, el RSS bajo " + (bajo >> 10) + " MB (de " + MbKb(a.RssKb) + " a " + MbKb(d.RssKb) + " MB)");
            }
            catch (Exception ex) { trimApagado = true; RocolaOs.Falla(Nombre, "malloc_trim (se deja de llamar)", ex); }
        }

        // (la 55, para la orden --prueba-hueco-gc) lo que diria rocola-vivo.txt de la memoria, con una foto tomada ahora
        internal static string RenglonesParaPrueba()
        {
            ultima = Toma(true); Ritmo(ultima, Environment.TickCount64); Ritmo(ultima, Environment.TickCount64 + 61000);
            StringBuilder sb = new StringBuilder(); Renglones(sb); return sb.ToString().Replace("\n", " | ");
        }

        // los renglones de /run/rocola-vivo.txt (con la foto del hilo: la pantalla no llama a mallinfo2)
        internal static void Renglones(StringBuilder sb)
        {
            Foto f = ultima;
            if (f == null) return;
            sb.Append("mem_rss_mb=").Append(MbKb(f.RssKb)).Append('\n');
            sb.Append("mem_anon_mb=").Append(MbKb(f.AnonKb)).Append('\n');
            sb.Append("mem_archivo_mb=").Append(MbKb(f.ArchivoKb)).Append('\n');
            sb.Append("mem_compartida_mb=").Append(MbKb(f.CompartidaKb)).Append('\n');
            sb.Append("mem_hilos=").Append(f.Hilos.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("mem_gc_monton_mb=").Append(Mb(f.GcMonton)).Append('\n');
            sb.Append("mem_gc_comprometida_mb=").Append(Mb(f.GcComprometida)).Append('\n');
            sb.Append("mem_gc_fragmentada_mb=").Append(Mb(f.GcFragmentada)).Append('\n');
            sb.Append("mem_gc_pausas_ms=").Append(f.GcPausaTotalMs.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("mem_gc_pausa_max_ms=").Append(f.GcPausaMaxMs.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("mem_gc_cuantas=").Append(f.Gc0.ToString(CultureInfo.InvariantCulture)).Append('/').Append(f.Gc1.ToString(CultureInfo.InvariantCulture)).Append('/').Append(f.Gc2.ToString(CultureInfo.InvariantCulture)).Append('\n');
            RocolaOsLimpiezas.Vivo(sb);
            if (f.CArena >= 0)
            {
                sb.Append("mem_c_arena_mb=").Append(Mb(f.CArena)).Append('\n');
                sb.Append("mem_c_en_uso_mb=").Append(Mb(f.CEnUso)).Append('\n');
                sb.Append("mem_c_libre_mb=").Append(Mb(f.CLibre)).Append('\n');
                sb.Append("mem_c_mmap_mb=").Append(Mb(f.CMmap)).Append('\n');
            }
            if (f.TexVivas >= 0) { sb.Append("mem_texturas=").Append(f.TexVivas.ToString(CultureInfo.InvariantCulture)).Append('\n'); sb.Append("mem_texturas_mb=").Append(Mb(f.TexBytes)).Append('\n'); }
            sb.Append("mem_skia_cache_mb=").Append(Mb(f.SkiaCache)).Append('\n');
            sb.Append("mem_skia_letras_mb=").Append(Mb(f.SkiaLetras)).Append('\n');
            if (f.GcPedidoBytes >= 0)
            {
                sb.Append("mem_gc_pedido_mb_total=").Append(Mb(f.GcPedidoBytes)).Append('\n');
                if (pedidoMbMin >= 0)
                {
                    sb.Append("mem_gc_pedido_mb_min=").Append(pedidoMbMin.ToString("0.0", CultureInfo.InvariantCulture)).Append('\n');
                    sb.Append("mem_gc_por_min=").Append(g0Min.ToString("0.0", CultureInfo.InvariantCulture)).Append('/').Append(g1Min.ToString("0.0", CultureInfo.InvariantCulture)).Append('/').Append(g2Min.ToString("0.00", CultureInfo.InvariantCulture)).Append('\n');
                }
            }
            sb.Append("mem_trim_saltados=").Append(Volatile.Read(ref trimSaltado).ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("mem_trim=").Append(Volatile.Read(ref trimVeces).ToString(CultureInfo.InvariantCulture)).Append(" veces, ")
              .Append(Volatile.Read(ref trimMsMax).ToString(CultureInfo.InvariantCulture)).Append(" ms la mayor, ")
              .Append((Volatile.Read(ref trimBajoKb) >> 10).ToString(CultureInfo.InvariantCulture)).Append(" MB devueltos").Append('\n');
        }

        // ---------------------------------------------------------------- un renglon una vez por consulta (A8)
        private static readonly Dictionary<string, string> unaVez = new Dictionary<string, string>(StringComparer.Ordinal);
        // ¿se apunta? solo si para ESA clase de renglon (que) la consulta (y lo que dice) no es la misma que la ultima vez
        internal static bool UnaVez(string que, string consulta, string texto)
        {
            string firma = (consulta ?? "") + "\u0001" + (texto ?? "");
            lock (unaVez)
            {
                string ant;
                if (unaVez.TryGetValue(que, out ant) && ant == firma) return false;
                unaVez[que] = firma;
                return true;
            }
        }
    }
}
