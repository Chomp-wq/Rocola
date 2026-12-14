// LO QUE CUESTA PASAR DE LETRA EN LA PARED CON EL CATALOGO (5-12-2026, encargo de la 51: «al pasar rapido de letras teniendo 500 paginas por letra
// [...] el rendimiento decae; optimizalo»). SOLO PARA MEDIR, SOLO EN LAS PRUEBAS: con ROCOLA_PARED_MIDE_CPU=1 (Pruebas/RocolaOs/pared-generos,
// escena «hojea500»); sin la variable, cada punto de medida es un «if» sobre un bool de solo lectura y nada mas (ni llamadas al sistema ni memoria).
// Lo que se cuenta va al estado de la pared (run/rocola-xp/pared/estado, claves «mide_*»):
//   - POR CAMBIO DE LETRA, en el HILO DE LA PANTALLA: el procesador que gasto ese hilo (CLOCK_THREAD_CPUTIME_ID) desde que cambio la letra hasta el
//     siguiente cambio o, como mucho, 1 s despues (lo de XP y lo de Rocola OS, y aqui tambien lo que el hilo pone de su parte al pintar con
//     llvmpipe: es igual antes y despues); de eso, lo que se fue en RefreshAlbums y en lo de la pared de Rocola OS («logica»); y la memoria que pidio
//     ese hilo. p50, p95 y maximo.
//   - LA LIMPIEZA DE LA MEMORIA mientras se hojea (desde el primer cambio hasta 1 s despues del ultimo): cuantas recolecciones de cada generacion,
//     la pausa total y la mayor (con la de servidor, cada recoleccion para TODO el programa: la pantalla tambien) y lo pedido por todos los hilos.
//   - EL HILO QUE ARMA: cada letra armada (ms y memoria pedida por ese hilo) y las que se dejaron a medias.
//   - LO QUE SE VE: desde el cambio, cuanto tarda en verse la letra con los discos del catalogo (0 si ya estaba armada) y cuantas veces la pagina
//     cambio de contenido despues del cambio (la de XP primero y la armada despues: «dobles»).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsPgMide
    {
        internal static readonly bool Activa = Lee();
        private static bool Lee() { try { return Environment.GetEnvironmentVariable("ROCOLA_PARED_MIDE_CPU") == "1"; } catch { return false; } }

        [StructLayout(LayoutKind.Sequential)] private struct Tiempo { public long Segundos, Nanos; }
        [DllImport("libc")] private static extern int clock_gettime(int reloj, out Tiempo t);
        internal static long CpuNs() { Tiempo t; return clock_gettime(3, out t) == 0 ? t.Segundos * 1000000000L + t.Nanos : 0; }   // CLOCK_THREAD_CPUTIME_ID

        private const long VentanaMs = 1000;
        private static readonly object cerrojo = new object();
        // el cambio abierto (solo el hilo de la pantalla)
        private static char letra = '\0';
        private static bool abierto;
        private static long desdeMs, cpu0, alloc0, logicaNs;
        private static int contenidos; private static object ultimaLista;
        private static bool visto;
        // lo cerrado
        private static readonly List<long> cpuCambio = new List<long>(), logicaCambio = new List<long>(), allocCambio = new List<long>(), veMs = new List<long>();
        private static int dobles, cambios;
        // la memoria mientras se hojea
        private static bool hojeando; private static long hojeoHastaMs;
        private static int gc0, gc1, gc2; private static long pausa0, allocTodo0;
        private static int sumaGc0, sumaGc1, sumaGc2; private static double sumaPausaMs, pausaMaxMs; private static long sumaAlloc;
        private static int ultimoGcIndice = -1;
        // el hilo que arma
        private static readonly List<long> armadoMs = new List<long>(), armadoKb = new List<long>();
        private static int armadoCancelados; private static long armadoTiradoMs;
        private static long ahora() { return Environment.TickCount64; }

        // ---------- el hilo de la pantalla ----------
        // al empezar RefreshAlbums (g263): si es otra letra, se cierra lo de la anterior y empieza el cambio nuevo
        internal static void Refresco(char l)
        {
            if (!Activa) return;
            long t = ahora();
            if (l != letra)
            {
                Cierra();
                letra = l; abierto = true; desdeMs = t; cpu0 = CpuNs(); alloc0 = GC.GetAllocatedBytesForCurrentThread(); logicaNs = 0; contenidos = 0; ultimaLista = null; visto = false;
                cambios++;
                if (!hojeando) { hojeando = true; gc0 = GC.CollectionCount(0); gc1 = GC.CollectionCount(1); gc2 = GC.CollectionCount(2); pausa0 = GC.GetTotalPauseDuration().Ticks; allocTodo0 = GC.GetTotalAllocatedBytes(false); }
                hojeoHastaMs = t + VentanaMs;
            }
        }
        // lo que mostro RefreshAlbums (al acabar la parte de la pared, g47): cuenta los contenidos distintos de la pagina despues del cambio
        internal static void Mostro(object lista, bool armada)
        {
            if (!Activa || !abierto) return;
            if (!ReferenceEquals(lista, ultimaLista)) { ultimaLista = lista; contenidos++; }
            if (armada && !visto) { visto = true; veMs.Add(ahora() - desdeMs); }
        }
        // lo que gasto una parte de la logica (lo que se mide con Empieza/Acaba)
        // (anidadas: RocolaOsPgLlegoLetra llama a RefreshAlbums; solo cuenta la de fuera)
        private static int dentro;
        internal static long Empieza() { if (!Activa) return 0; return dentro++ == 0 ? CpuNs() : 0; }
        internal static void Acaba(long desde) { if (!Activa) return; dentro--; if (abierto && desde > 0) logicaNs += CpuNs() - desde; }
        // en cada cuadro con la pared delante (g93): cierra el cambio a 1 s y mira las recolecciones
        internal static void Cuadro()
        {
            if (!Activa) return;
            long t = ahora();
            if (abierto && t - desdeMs >= VentanaMs) Cierra();
            if (hojeando)
            {
                GCMemoryInfo gi = GC.GetGCMemoryInfo(GCKind.Any);
                if (gi.Index != ultimoGcIndice && ultimoGcIndice >= 0)
                {
                    double p = 0; foreach (TimeSpan s in gi.PauseDurations) p += s.TotalMilliseconds;
                    lock (cerrojo) if (p > pausaMaxMs) pausaMaxMs = p;
                }
                ultimoGcIndice = (int)gi.Index;
                if (t > hojeoHastaMs && !abierto)
                {
                    hojeando = false;
                    lock (cerrojo)
                    {
                        sumaGc0 += GC.CollectionCount(0) - gc0; sumaGc1 += GC.CollectionCount(1) - gc1; sumaGc2 += GC.CollectionCount(2) - gc2;
                        sumaPausaMs += TimeSpan.FromTicks(GC.GetTotalPauseDuration().Ticks - pausa0).TotalMilliseconds;
                        sumaAlloc += GC.GetTotalAllocatedBytes(false) - allocTodo0;
                    }
                }
            }
        }
        private static void Cierra()
        {
            if (!abierto) return;
            abierto = false;
            lock (cerrojo)
            {
                cpuCambio.Add(CpuNs() - cpu0); logicaCambio.Add(logicaNs); allocCambio.Add(GC.GetAllocatedBytesForCurrentThread() - alloc0);
                if (contenidos > 1) dobles++;
                if (!visto) veMs.Add(-1);
            }
        }

        // ---------- las partes del latido y de instalar una letra (la 55, EXT2): procesador del hilo (no el reloj de pared: no depende de la carga) ----------
        private static readonly Dictionary<string, long[]> partes = new Dictionary<string, long[]>();   // nombre -> {llamadas, ns total, ns max}
        internal static long ParteEmpieza() { return Activa ? CpuNs() : 0; }
        internal static void ParteAcaba(string nombre, long desde)
        {
            if (!Activa || desde == 0) return;
            long ns = CpuNs() - desde;
            lock (cerrojo)
            {
                long[] v; if (!partes.TryGetValue(nombre, out v)) { v = new long[3]; partes[nombre] = v; }
                v[0]++; v[1] += ns; if (ns > v[2]) v[2] = ns;
            }
        }

        // ---------- el hilo que arma ----------
        internal static long ArmaEmpieza() { return Activa ? GC.GetAllocatedBytesForCurrentThread() : 0; }
        internal static void ArmaAcaba(long alloc0, long ms, bool cancelado)
        {
            if (!Activa) return;
            long kb = (GC.GetAllocatedBytesForCurrentThread() - alloc0) / 1024;
            lock (cerrojo)
            {
                if (cancelado) { armadoCancelados++; armadoTiradoMs += ms; }
                else { armadoMs.Add(ms); armadoKb.Add(kb); }
            }
        }

        // ---------- al estado ----------
        private static string Pct(List<long> l, double p, double div, string fmt)
        {
            if (l.Count == 0) return "-";
            long[] a = l.ToArray(); Array.Sort(a);
            int i = (int)Math.Ceiling(a.Length * p) - 1; if (i < 0) i = 0; if (i >= a.Length) i = a.Length - 1;
            return (a[i] / div).ToString(fmt, CultureInfo.InvariantCulture);
        }
        private static void Tres(StringBuilder sb, string nombre, List<long> l, double div, string fmt)
        {
            sb.Append(nombre).Append("_p50=").Append(Pct(l, 0.50, div, fmt)).Append('\n');
            sb.Append(nombre).Append("_p95=").Append(Pct(l, 0.95, div, fmt)).Append('\n');
            sb.Append(nombre).Append("_max=").Append(Pct(l, 1.0, div, fmt)).Append('\n');
        }
        internal static void Escribe(StringBuilder sb)
        {
            if (!Activa) return;
            lock (cerrojo)
            {
                List<long> ve = new List<long>(); int nunca = 0; foreach (long v in veMs) if (v >= 0) ve.Add(v); else nunca++;
                sb.Append("mide_cambios=").Append(cpuCambio.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
                Tres(sb, "mide_ui_cpu_ms", cpuCambio, 1e6, "0.00");
                Tres(sb, "mide_ui_logica_ms", logicaCambio, 1e6, "0.000");
                Tres(sb, "mide_ui_kb", allocCambio, 1024, "0");
                Tres(sb, "mide_ve_ms", ve, 1, "0");
                sb.Append("mide_ve_nunca=").Append(nunca.ToString(CultureInfo.InvariantCulture)).Append("\nmide_dobles=").Append(dobles.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("mide_gc0=").Append(sumaGc0.ToString(CultureInfo.InvariantCulture)).Append("\nmide_gc1=").Append(sumaGc1.ToString(CultureInfo.InvariantCulture)).Append("\nmide_gc2=").Append(sumaGc2.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("mide_gc_pausa_ms=").Append(sumaPausaMs.ToString("0.0", CultureInfo.InvariantCulture)).Append("\nmide_gc_pausa_max_ms=").Append(pausaMaxMs.ToString("0.0", CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("mide_alloc_mb=").Append((sumaAlloc / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture)).Append('\n');
                foreach (KeyValuePair<string, long[]> kv in partes)
                    sb.Append("mide_parte_").Append(kv.Key).Append('=').Append(kv.Value[0].ToString(CultureInfo.InvariantCulture)).Append(" llamadas, ").Append((kv.Value[1] / 1e6).ToString("0.000", CultureInfo.InvariantCulture)).Append(" ms en total, mayor ").Append((kv.Value[2] / 1e6).ToString("0.000", CultureInfo.InvariantCulture)).Append(" ms\n");
                sb.Append("mide_armadas=").Append(armadoMs.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
                Tres(sb, "mide_armado_ms", armadoMs, 1, "0");
                Tres(sb, "mide_armado_kb", armadoKb, 1, "0");
                sb.Append("mide_armado_cancelados=").Append(armadoCancelados.ToString(CultureInfo.InvariantCulture)).Append("\nmide_armado_tirado_ms=").Append(armadoTiradoMs.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }
        }
    }
}
