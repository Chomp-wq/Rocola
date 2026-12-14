// (la 55, CL) LO QUE CUESTA CADA PAGINA DE LA PARED. SOLO PARA MEDIR, SOLO EN LAS PRUEBAS: con ROCOLA_CL_MIDE=ARCHIVO (la escena de
// /root/rocola-trabajo/v55/CL); sin la variable, cada punto de medida es un «if» sobre un bool de solo lectura y nada mas (ni llamadas al sistema ni
// memoria). No cambia nada de lo que hace la rocola: cuenta.
//   - POR PAGINA (en el hilo de la pantalla, cada cuadro con la pared delante: RocolaOsClMideCuadro, desde el cuadro del cielo, g120): una pagina
//     NUEVA es otra lista de casillas (las claves de los puestos 0 a 17); esta COMPLETA cuando las 18 tienen su textura de la casilla y, si llevan
//     portada, la de la portada (el mismo criterio que CoverGovernor.FinishPage). De cada una: lo que tardo en completarse (ms), el procesador del
//     hilo de la pantalla en ese rato y el de TODO el programa menos los hilos de llvmpipe (la tarjeta del bar es la Radeon: lo de llvmpipe no
//     cuenta). Si cambia antes de completarse, o pasan 8 s, se apunta como incompleta. Una pagina que ya estaba completa en su primer cuadro es
//     «al momento».
//   - LO QUE CUESTA CADA PIEZA (procesador del hilo que la hace, CLOCK_THREAD_CPUTIME_ID): hornear una casilla (BakeSeparatedCell: de g94 a
//     g1267), decodificar una portada (lo de XP en g224), leer una portada o una casilla ya hecha del disco y escribirlas (CasillasListas), y
//     las texturas de la tarjeta (TexturasGl: Nueva, Borra y Sube).
//   - LA MEMORIA Y LA LIMPIEZA desde la primera pagina: limpiezas de cada generacion, la pausa total y la mayor, lo pedido por todos los hilos,
//     el tamano del proceso (RSS) mas alto y el monton de .NET mas alto.
// Escribe ARCHIVO (claves=valor) cada 5 s y al cerrarse.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsClMide
    {
        internal static readonly string Archivo = Lee();
        internal static readonly bool Activa = Archivo != null;
        // (solo las pruebas) ROCOLA_CL_HUELLAS=ARCHIVO: al completarse cada pagina, LO QUE DE VERDAD TIENE LA TARJETA de cada casilla (la textura de la
        // casilla y la de su portada, leidas de vuelta con glReadPixels, con su relleno) y sus coordenadas: «clave <tab> casilla <tab> portada»; para
        // comparar dos programas casilla por casilla sin el cielo de detras (que se mueve con el reloj). Leer la tarjeta cuesta: no se mide con esto.
        internal static readonly string ArchivoHuellas = Activa ? Var("ROCOLA_CL_HUELLAS") : null;
        private static string Var(string n) { try { string v = Environment.GetEnvironmentVariable(n); return string.IsNullOrEmpty(v) ? null : v; } catch { return null; } }
        private static readonly SortedDictionary<string, SortedSet<string>> huellas = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        private static long firmaHuellas;
        internal static bool QuiereHuellas(long firmaPagina) { if (ArchivoHuellas == null || firmaPagina == firmaHuellas) return false; firmaHuellas = firmaPagina; return true; }
        internal static void Huella(string clave, string h) { SortedSet<string> s; if (!huellas.TryGetValue(clave, out s)) huellas[clave] = s = new SortedSet<string>(StringComparer.Ordinal); s.Add(h); }
        private static byte[] lectura;
        internal static unsafe string LeeTextura(IntPtr t, float u, float v)
        {
            uint tex = (uint)t; int w, h;
            if (tex == 0 || !TexturasGl.Medida(tex, out w, out h)) return "-";
            int antes = 0; Rocola.Pantalla.GL.GetIntegerv(Rocola.Pantalla.GL.FRAMEBUFFER_BINDING, &antes);
            uint f; Rocola.Pantalla.GL.GenFramebuffers(1, &f); Rocola.Pantalla.GL.BindFramebuffer(Rocola.Pantalla.GL.FRAMEBUFFER, f);
            Rocola.Pantalla.GL.FramebufferTexture2D(Rocola.Pantalla.GL.FRAMEBUFFER, Rocola.Pantalla.GL.COLOR_ATTACHMENT0, Rocola.Pantalla.GL.TEXTURE_2D, tex, 0);
            string r = "nofbo";
            if (Rocola.Pantalla.GL.CheckFramebufferStatus(Rocola.Pantalla.GL.FRAMEBUFFER) == Rocola.Pantalla.GL.FRAMEBUFFER_COMPLETE)
            {
                int n = w * h * 4; if (lectura == null || lectura.Length < n) lectura = new byte[n];
                fixed (byte* p = lectura) Rocola.Pantalla.GL.ReadPixels(0, 0, w, h, Rocola.Pantalla.GL.RGBA, Rocola.Pantalla.GL.UNSIGNED_BYTE, p);
                r = w + "x" + h + ":" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(new ReadOnlySpan<byte>(lectura, 0, n))).Substring(0, 20)
                    + "@" + u.ToString("0.#####", CultureInfo.InvariantCulture) + "," + v.ToString("0.#####", CultureInfo.InvariantCulture);
            }
            Rocola.Pantalla.GL.BindFramebuffer(Rocola.Pantalla.GL.FRAMEBUFFER, (uint)antes);
            GlMas.DeleteFramebuffers(1, &f);
            return r;
        }
        private static void EscribeHuellas()
        {
            if (ArchivoHuellas == null) return;
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, SortedSet<string>> e in huellas) foreach (string h in e.Value) sb.Append(e.Key).Append('\t').Append(h).Append('\n');
            try { File.WriteAllText(ArchivoHuellas, sb.ToString()); } catch { }
        }
        // (solo las pruebas) ROCOLA_CL_SIN_REPUESTO=1: las texturas de la pared se crean y se borran como antes (para medir el repuesto, Nativo/TexturasGl.cs)
        internal static readonly bool SinRepuesto = Activa && Environment.GetEnvironmentVariable("ROCOLA_CL_SIN_REPUESTO") == "1";
        private static string Lee() { try { string v = Environment.GetEnvironmentVariable("ROCOLA_CL_MIDE"); return string.IsNullOrEmpty(v) ? null : v; } catch { return null; } }

        [StructLayout(LayoutKind.Sequential)] private struct Tiempo { public long Segundos, Nanos; }
        [DllImport("libc")] private static extern int clock_gettime(int reloj, out Tiempo t);
        internal static long CpuHilo() { Tiempo t; return clock_gettime(3, out t) == 0 ? t.Segundos * 1000000000L + t.Nanos : 0; }   // CLOCK_THREAD_CPUTIME_ID
        private static long CpuProceso() { Tiempo t; return clock_gettime(2, out t) == 0 ? t.Segundos * 1000000000L + t.Nanos : 0; }   // CLOCK_PROCESS_CPUTIME_ID (con los hilos que ya acabaron)

        // ---------- las piezas (cualquier hilo) ----------
        internal static long HornN, HornNs, DecoN, DecoNs, DecoMiniN, DecoMiniNs, CrudaN, CrudaNs, CasDiscoN, CasDiscoNs, EscN, EscNs, EscBytes;
        internal static long TexNuevaN, TexNuevaNs, TexBorraN, TexBorraNs, TexSubeN, TexSubeNs, TexSubeBytes, TexReusaN;
        [ThreadStatic] private static long hornDesde;
        internal static void HornEmpieza() { if (Activa) hornDesde = CpuHilo(); }
        internal static void HornAcaba() { if (!Activa || hornDesde == 0) return; Interlocked.Add(ref HornNs, CpuHilo() - hornDesde); Interlocked.Increment(ref HornN); hornDesde = 0; }
        internal static long Empieza() { return Activa ? CpuHilo() : 0; }
        internal static void Suma(ref long n, ref long ns, long desde) { if (!Activa || desde == 0) return; Interlocked.Add(ref ns, CpuHilo() - desde); Interlocked.Increment(ref n); }

        // ---------- las paginas (solo el hilo de la pantalla) ----------
        private static long firma; private static bool abierta;
        private static long desdeTs, cpuPant0, cpuProg0;
        private static readonly List<double> msCompleta = new List<double>(), cpuPantPag = new List<double>(), cpuProgPag = new List<double>();
        private static readonly StringBuilder renglones = new StringBuilder();   // una linea por pagina: segundo, como acabo, ms, procesador
        private static int incompletas, alMomento, paginas;
        private static bool empezo; private static int gc0, gc1, gc2; private static long pausa0, pedido0;
        private static double pausaMax; private static int ultimoGc = -1;
        private static long rssMax, gcMax; private static long ultimaRss, ultimaEscritura;
        private static long cpuProgInicio, cpuPantInicio, tsInicio;
        // los hilos de llvmpipe (su procesador no cuenta)
        private static readonly List<string> lp = new List<string>(); private static long lpMirado;

        internal static void Cuadro(long firmaPagina, bool lista, int casillas)
        {
            if (!Activa) return;
            long ahora = Stopwatch.GetTimestamp();
            if (!empezo && casillas > 0)
            {
                empezo = true; gc0 = GC.CollectionCount(0); gc1 = GC.CollectionCount(1); gc2 = GC.CollectionCount(2);
                pausa0 = GC.GetTotalPauseDuration().Ticks; pedido0 = GC.GetTotalAllocatedBytes(false);
                cpuProgInicio = CpuPrograma(); cpuPantInicio = CpuHilo(); tsInicio = ahora;
            }
            if (!empezo) return;
            if (casillas > 0 && firmaPagina != firma)
            {
                if (abierta) { incompletas++; abierta = false; Renglon(ahora, "cambio", (ahora - desdeTs) * 1000.0 / Stopwatch.Frequency, -1, -1); }
                firma = firmaPagina; paginas++;
                if (lista) { alMomento++; Renglon(ahora, "al_momento", 0, 0, 0); }
                else { abierta = true; desdeTs = ahora; cpuPant0 = CpuHilo(); cpuProg0 = CpuPrograma(); }
            }
            else if (abierta)
            {
                double ms = (ahora - desdeTs) * 1000.0 / Stopwatch.Frequency;
                if (lista)
                {
                    abierta = false;
                    double cp = (CpuHilo() - cpuPant0) / 1e6, cg = (CpuPrograma() - cpuProg0) / 1e6;
                    msCompleta.Add(ms); cpuPantPag.Add(cp); cpuProgPag.Add(cg);
                    Renglon(ahora, "completa", ms, cp, cg);
                }
                else if (ms > 8000) { abierta = false; incompletas++; Renglon(ahora, "8s", ms, -1, -1); }
            }
            GCMemoryInfo gi = GC.GetGCMemoryInfo(GCKind.Any);
            if (gi.Index != ultimoGc && ultimoGc >= 0) { double p = 0; foreach (TimeSpan s in gi.PauseDurations) p += s.TotalMilliseconds; if (p > pausaMax) pausaMax = p; }
            ultimoGc = (int)gi.Index;
            if (ahora - ultimaRss >= Stopwatch.Frequency / 4)
            {
                ultimaRss = ahora;
                long r = RocolaOsLecturaBarata.WorkingSet(); if (r > rssMax) rssMax = r;
                long g = GC.GetTotalMemory(false); if (g > gcMax) gcMax = g;
            }
            if (ahora - ultimaEscritura >= Stopwatch.Frequency * 5) { ultimaEscritura = ahora; Escribe(); }
        }

        private static void Renglon(long ahora, string como, double ms, double cpuPant, double cpuProg)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            renglones.Append(((ahora - tsInicio) / (double)Stopwatch.Frequency).ToString("0.00", ci)).Append('\t').Append(como).Append('\t').Append(ms.ToString("0.0", ci))
                .Append('\t').Append(cpuPant.ToString("0.00", ci)).Append('\t').Append(cpuProg.ToString("0.00", ci)).Append('\n');
        }
        // el procesador de todo el programa menos el de los hilos de llvmpipe (ns)
        private static long CpuPrograma()
        {
            long total = CpuProceso();
            long ahora = Environment.TickCount64;
            if (ahora - lpMirado > 10000)
            {
                lpMirado = ahora; lp.Clear();
                try
                {
                    foreach (string t in Directory.GetDirectories("/proc/self/task"))
                    {
                        string c = ""; try { c = File.ReadAllText(t + "/comm").Trim(); } catch { }
                        if (c.StartsWith("llvmpipe", StringComparison.Ordinal)) lp.Add(t + "/schedstat");
                    }
                }
                catch { }
            }
            foreach (string s in lp)
            {
                try { string x = File.ReadAllText(s); int i = x.IndexOf(' '); if (i > 0) total -= long.Parse(x.Substring(0, i), CultureInfo.InvariantCulture); }
                catch { }
            }
            return total;
        }

        // el procesador de cada hilo VIVO del programa desde que empezo (schedstat, ns), juntado por su nombre: hilo_<nombre>_ms (los de llvmpipe juntos)
        private static void Hilos(StringBuilder sb)
        {
            SortedDictionary<string, double> por = new SortedDictionary<string, double>(StringComparer.Ordinal);
            try
            {
                foreach (string t in Directory.GetDirectories("/proc/self/task"))
                {
                    string c = "?"; double ms = 0;
                    try { c = File.ReadAllText(t + "/comm").Trim(); } catch { }
                    try { string x = File.ReadAllText(t + "/schedstat"); int i = x.IndexOf(' '); if (i > 0) ms = long.Parse(x.Substring(0, i), CultureInfo.InvariantCulture) / 1e6; } catch { }
                    StringBuilder n = new StringBuilder();
                    foreach (char ch in c) n.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '_');
                    string k = n.ToString(); if (k.StartsWith("llvmpipe", StringComparison.Ordinal)) k = "llvmpipe";
                    double v; por.TryGetValue(k, out v); por[k] = v + ms;
                }
            }
            catch { }
            foreach (KeyValuePair<string, double> e in por) if (e.Value >= 50) sb.Append("hilo_").Append(e.Key).Append("_ms=").Append(e.Value.ToString("0", CultureInfo.InvariantCulture)).Append('\n');
        }

        private static string P(List<double> l, double q)
        {
            if (l.Count == 0) return "-";
            double[] c = l.ToArray(); Array.Sort(c);
            return c[Math.Min(c.Length - 1, (int)Math.Ceiling(c.Length * q) - 1 < 0 ? 0 : (int)Math.Ceiling(c.Length * q) - 1)].ToString("0.0", CultureInfo.InvariantCulture);
        }
        private static string Med(long ns, long n) { return n == 0 ? "-" : (ns / 1e6 / n).ToString("0.000", CultureInfo.InvariantCulture); }
        internal static void Escribe()
        {
            if (!Activa) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                CultureInfo ci = CultureInfo.InvariantCulture;
                double seg = (Stopwatch.GetTimestamp() - tsInicio) / (double)Stopwatch.Frequency;
                sb.Append("segundos=").Append(seg.ToString("0.0", ci)).Append('\n');
                sb.Append("paginas=").Append(paginas).Append("\nal_momento=").Append(alMomento).Append("\ncompletas=").Append(msCompleta.Count).Append("\nincompletas=").Append(incompletas).Append('\n');
                sb.Append("completa_ms_p50=").Append(P(msCompleta, .5)).Append("\ncompleta_ms_p95=").Append(P(msCompleta, .95)).Append("\ncompleta_ms_p99=").Append(P(msCompleta, .99)).Append("\ncompleta_ms_max=").Append(P(msCompleta, 1)).Append('\n');
                double sp = 0, sg = 0; foreach (double d in cpuPantPag) sp += d; foreach (double d in cpuProgPag) sg += d;
                sb.Append("cpu_pantalla_pagina_ms_media=").Append(cpuPantPag.Count == 0 ? "-" : (sp / cpuPantPag.Count).ToString("0.00", ci)).Append("\ncpu_pantalla_pagina_ms_p50=").Append(P(cpuPantPag, .5)).Append("\ncpu_pantalla_pagina_ms_p95=").Append(P(cpuPantPag, .95)).Append('\n');
                sb.Append("cpu_programa_pagina_ms_media=").Append(cpuProgPag.Count == 0 ? "-" : (sg / cpuProgPag.Count).ToString("0.00", ci)).Append("\ncpu_programa_pagina_ms_p50=").Append(P(cpuProgPag, .5)).Append("\ncpu_programa_pagina_ms_p95=").Append(P(cpuProgPag, .95)).Append('\n');
                sb.Append("cpu_programa_total_ms=").Append(((CpuPrograma() - cpuProgInicio) / 1e6).ToString("0", ci)).Append('\n');
                sb.Append("horneadas=").Append(Interlocked.Read(ref HornN)).Append("\nhornear_ms_media=").Append(Med(HornNs, HornN)).Append('\n');
                sb.Append("de_la_original=").Append(Interlocked.Read(ref DecoN)).Append("\nde_la_original_ms_media=").Append(Med(DecoNs, DecoN)).Append('\n');
                sb.Append("de_la_miniatura_png=").Append(Interlocked.Read(ref DecoMiniN)).Append("\nde_la_miniatura_png_ms_media=").Append(Med(DecoMiniNs, DecoMiniN)).Append('\n');
                sb.Append("portadas_del_disco=").Append(Interlocked.Read(ref CrudaN)).Append("\nportada_del_disco_ms_media=").Append(Med(CrudaNs, CrudaN)).Append('\n');
                sb.Append("casillas_del_disco=").Append(Interlocked.Read(ref CasDiscoN)).Append("\ncasilla_del_disco_ms_media=").Append(Med(CasDiscoNs, CasDiscoN)).Append('\n');
                sb.Append("escritas=").Append(Interlocked.Read(ref EscN)).Append("\nescribir_ms_media=").Append(Med(EscNs, EscN)).Append("\nescritas_mb=").Append((Interlocked.Read(ref EscBytes) / 1048576.0).ToString("0.0", ci)).Append('\n');
                sb.Append("casillas_comprobadas=").Append(Interlocked.Read(ref Form1.RocolaOsPortadasListas.Comprobadas)).Append("\ncasillas_no_dieron_lo_mismo=").Append(Interlocked.Read(ref Form1.RocolaOsPortadasListas.FallaronComprobacion))
                    .Append("\ncasillas_no_valian=").Append(Interlocked.Read(ref Form1.RocolaOsPortadasListas.NoValian)).Append('\n');
                sb.Append("tex_nuevas=").Append(Interlocked.Read(ref TexNuevaN)).Append("\ntex_nueva_ms_media=").Append(Med(TexNuevaNs, TexNuevaN)).Append("\ntex_reusadas=").Append(Interlocked.Read(ref TexReusaN)).Append('\n');
                sb.Append("tex_borradas=").Append(Interlocked.Read(ref TexBorraN)).Append("\ntex_borra_ms_media=").Append(Med(TexBorraNs, TexBorraN)).Append('\n');
                sb.Append("tex_subidas=").Append(Interlocked.Read(ref TexSubeN)).Append("\ntex_sube_ms_media=").Append(Med(TexSubeNs, TexSubeN)).Append("\ntex_subidas_mb=").Append((Interlocked.Read(ref TexSubeBytes) / 1048576.0).ToString("0.0", ci)).Append('\n');
                sb.Append("hornear_ms_total=").Append((Interlocked.Read(ref HornNs) / 1e6).ToString("0", ci)).Append("\ndecodificar_ms_total=").Append(((Interlocked.Read(ref DecoNs) + Interlocked.Read(ref DecoMiniNs)) / 1e6).ToString("0", ci)).Append("\nportada_del_disco_ms_total=").Append((Interlocked.Read(ref CrudaNs) / 1e6).ToString("0", ci)).Append('\n');
                sb.Append("tex_ms_total=").Append(((Interlocked.Read(ref TexNuevaNs) + Interlocked.Read(ref TexBorraNs) + Interlocked.Read(ref TexSubeNs)) / 1e6).ToString("0", ci)).Append('\n');
                if (empezo)
                {
                    sb.Append("gc0=").Append(GC.CollectionCount(0) - gc0).Append("\ngc1=").Append(GC.CollectionCount(1) - gc1).Append("\ngc2=").Append(GC.CollectionCount(2) - gc2).Append('\n');
                    sb.Append("gc_pausa_ms=").Append(TimeSpan.FromTicks(GC.GetTotalPauseDuration().Ticks - pausa0).TotalMilliseconds.ToString("0.0", ci)).Append("\ngc_pausa_max_ms=").Append(pausaMax.ToString("0.0", ci)).Append('\n');
                    sb.Append("pedido_mb=").Append(((GC.GetTotalAllocatedBytes(false) - pedido0) / 1048576.0).ToString("0.0", ci)).Append('\n');
                }
                sb.Append("rss_mb_max=").Append(rssMax / 1048576).Append("\ngc_mb_max=").Append(gcMax / 1048576).Append("\nrss_mb=").Append(RocolaOsLecturaBarata.WorkingSet() / 1048576).Append('\n');
                sb.Append("tex_guardadas_mb=").Append((TexturasGl.BytesGuardadas / 1048576.0).ToString("0.0", ci)).Append('\n');
                Hilos(sb);
                sb.Append("tex_tarjeta_mb=").Append(TexturasGl.Bytes / 1048576).Append("\ntex_vivas=").Append(TexturasGl.Vivas).Append('\n');
                try { File.WriteAllText(Archivo + ".paginas", renglones.ToString()); } catch { }
                EscribeHuellas();
                string tmp = Archivo + ".t";
                File.WriteAllText(tmp, sb.ToString());
                File.Move(tmp, Archivo, true);
            }
            catch { }
        }
    }

#if ROCOLA_GPU
    internal sealed partial class GpuPanel
    {
        // (solo con ROCOLA_CL_MIDE) cada cuadro, despues de preparar la rejilla: la pagina que se ve y si ya esta completa
        private void RocolaOsClMideCuadro()
        {
            if (!RocolaOsClMide.Activa) return;
            long f = 17; int n = 0; bool lista = true;
            if (ShowAlbum)
                for (int i = 0; i < gridN; i++)
                {
                    if (gridBuf[i].Slot >= 18) continue;
                    n++;
                    f = unchecked(f * 31 + (gridBuf[i].Key != null ? gridBuf[i].Key.GetHashCode() : gridBuf[i].Slot));
                    if (gridTex[i] == IntPtr.Zero || (gridBuf[i].NeedsCover && !UploadedCover(gridBuf[i]))) lista = false;
                }
            if (lista && n > 0 && RocolaOsClMide.QuiereHuellas(f))
                for (int i = 0; i < gridN; i++)
                {
                    if (gridBuf[i].Slot >= 18) continue;
                    RocolaOsClMide.Huella((gridBuf[i].Key ?? ("#" + gridBuf[i].Slot)).Replace('\t', ' ').Replace('\n', ' '),
                        RocolaOsClMide.LeeTextura(gridTex[i], gridU[i], gridV[i]) + "\t" + (gridBuf[i].Direct ? RocolaOsClMide.LeeTextura(nativeGridTex[i], nativeGridU[i], nativeGridV[i]) : "indirecta"));
                }
            RocolaOsClMide.Cuadro(n > 0 ? f : 0, lista && n > 0, n);
        }
    }
#endif
}
