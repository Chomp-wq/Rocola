// LA MEDIDA DEL BANCO (la 55, encargo B; prueba, no es de XP ni va en Rocola OS): una funcion de Rocola OS de mentira, «banco-medir», que se
// enciende con ROCOLA_OS=1 y «banco-medir=1» en rocola_os.txt (asi corre la rocola ENTERA, con todo lo de fabrica, como en el bar). Mide por TRAMOS
// que dice ROCOLA_MIDE_TRAMOS («S:nombre,S:nombre,...»: el segundo del reloj de la pantalla en que empieza cada tramo; «S:fin» lo cierra) y escribe
// en ROCOLA_MIDE_GENERAL un renglon por tramo, de la forma «tramo<TAB>nombre<TAB>clave=valor<TAB>...» (los lee tabla.py). Parte de
// Pruebas/RapidoGeneral/Mide.cs: la misma toma de cuadros del diagnostico completo de XP (DiagCaptura: el hueco entre dos cuadros presentados y sus
// fases) y lo de los hilos por su nombre de Linux (de /proc/self/task, no solo los que la rocola nombra: tambien la limpieza de .NET, llvmpipe...).
// Claves de un tramo (todas por tramo; lo «/s» es por segundo y lo «/c» por cuadro):
//   dur_s cuadros  p50 p95 p99 max medio (ms entre cuadros presentados)  sobre2 (cuantos de mas de 2 periodos, ~33 ms)  h50 h100 (mas de 50 y de 100 ms)
//   proc_p50 pres_p50 (ms del hilo de la pantalla por cuadro: preparar+dibujar, y presentar)  fase_<nombre> (ms por cuadro de cada fase del cuadro)
//   gc0 gc1 gc2  gc_pausa_ms (la suma)  gc_max_ms (la mas larga, mirada cada 10 ms)  alloc_mb_s (lo que pidio todo el programa)  alloc_ui_kb_c (el hilo de la pantalla)
//   rss_mb  io_leido_kb_s (lectura de disco de verdad) io_rchar_kb_s (lo que se pidio leer) io_escrito_kb_s  io_lecturas_s
//   api (peticiones a la API falsa de Spotify en el tramo: ROCOLA_BANCO_PETICIONES apunta a su peticiones.txt) api_429
//   cpu_total (% de un nucleo de todo el proceso) y cpu.<hilo> (% de un nucleo de cada hilo por su nombre, los de 0,3 % o mas)
//   (la 55, PG) cpu.pantalla: SOLO el hilo de la pantalla (el que tiene el numero del proceso); cpu.otros-sin-nombre: los demas hilos con el nombre del
//     proceso (rocola-xp, o dotnet en JIT: los que nadie nombro); y de ellos, cpu.otros:<nombre> los que la rocola apunta con HilosRocola.Nombra (el
//     calentador de miniaturas, los lectores de caratulas...: una parte de otros-sin-nombre, no se suman aparte). cpu.rocola-xp sigue siendo la suma de todos
//   alloc_ui_kb_c_med5 y alloc_ui_kb_s_med5: la MEDIANA de ventanas de 5 s de lo que pide el hilo de la pantalla (por cuadro y por segundo): sin las
//     rafagas de una vez (cambiar de vista, abrir Ctrl+F3) que inflan la media del tramo
//   calentador (1 si el calentador de miniaturas estaba vivo al cerrar el tramo, o en algun latido del tramo) y mini_pendientes (las miniaturas que le faltaban)
//   los de la tarjeta (Contador.cs): dibujos_c triangulos_c mpx_tri_c grandes_c tiras_c mpx_tiras_c limpias_c mpx_limpias_c subidas_c mb_subidos_c ...
//   vista (la vista de la rocola al final del tramo, de rocola-vivo.txt) y los mem_* y hueco_max* de rocola-vivo.txt (valores de ese momento)
// Y los renglones: «arranque ms» (la rocola construida), «primer ms» (el primer cuadro), «lista ms canciones discos» (la biblioteca publicada),
// «vivo-arranque» (arranque_ms= de rocola-vivo.txt, de la 55) y «cierre ms».
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void BancoMideRegistra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "banco-medir",
                Que = "la medida del banco de la 55 (prueba)",
                DeFabrica = false,
                Arranca = f => f.BmArranca(),
                Latido = f => f.BmLatido(),
                AlCerrar = (f, razon) => f.BmCierra(),
            });
        }
        private static readonly CultureInfo bmc = CultureInfo.InvariantCulture;
        private StreamWriter bmLog; private DiagCaptura bmCap; private DiagInstantanea bmFoto;
        private readonly List<KeyValuePair<double, string>> bmTramos = new List<KeyValuePair<double, string>>();
        private int bmSig; private string bmNombre; private bool bmEnchufada;
        private long bmAllocUi, bmAllocTodo, bmGcPausa; private double bmT0Ms; private double[] bmGl;
        private Dictionary<int, long> bmHilos0; private Dictionary<int, string> bmNombres = new Dictionary<int, string>();
        private Dictionary<string, long> bmIo0; private int bmApi0, bm4290; private double bmVivo0Pausa;
        private static double bmGcMax; private static volatile bool bmGcVigila;
        // (la 55, PG) las ventanas de 5 s de lo que pide el hilo de la pantalla, y si el calentador de miniaturas trabajo en el tramo
        private readonly List<double> bmVentKbC = new List<double>(), bmVentKbS = new List<double>();
        private double bmVentT0; private long bmVentUi; private int bmVentC; private bool bmCalentadorVisto;
        private static bool BmCalentadorVivo() { return BmHiloVivo("calentador de miniaturas"); }
        private static bool BmHiloVivo(string quien)
        {
            try { string[] n; long[] id; HilosRocola.Copia(out n, out id); foreach (string x in n) if (x == quien) return true; } catch { }
            return false;
        }
        private static double BmDesdeProceso()
        {
            try { using (Process p = Process.GetCurrentProcess()) return (DateTime.Now - p.StartTime).TotalMilliseconds; } catch { return -1; }
        }
        // (la 55, PG) ROCOLA_BANCO_CALIENTA=ARCHIVO: la base caliente (prueba.sh prepara): la rocola quieta hasta que el calentador de miniaturas y las
        // duraciones acaban (vio el calentador vivo y lleva 30 s sin ninguno de los dos, con 0 miniaturas pendientes); entonces escribe «listo» en ARCHIVO
        private static readonly string bmCalienta = Environment.GetEnvironmentVariable("ROCOLA_BANCO_CALIENTA");
        private bool bmCalVisto; private double bmCalFin = -1;
        private void BmCalienta()
        {
            bool vivo = BmCalentadorVivo() || BmHiloVivo("duraciones (escaneo)"); double ahora = PantallaRocola.AhoraMs; int pend; lock (coverLock) pend = minisPendientes;
            if (vivo) { bmCalVisto = true; bmCalFin = -1; }
            else if (bmCalVisto && bmCalFin < 0) bmCalFin = ahora;
            if (((long)ahora / 1000) % 30 == 0) Console.WriteLine("banco-calienta: " + (ahora / 1000).ToString("0", bmc) + " s, calentador " + (vivo ? "vivo" : "no") + ", pendientes " + pend);
            if (bmCalVisto && bmCalFin >= 0 && ahora - bmCalFin >= 30000 && pend == 0)
            { try { System.IO.File.WriteAllText(bmCalienta, "listo " + (ahora / 1000).ToString("0", bmc) + " s\n"); } catch { } }
        }
        private void BmArranca()
        {
            string ruta = Environment.GetEnvironmentVariable("ROCOLA_MIDE_GENERAL");
            if (string.IsNullOrEmpty(ruta)) return;
            bmLog = new StreamWriter(ruta, true) { AutoFlush = true };
            bmLog.WriteLine("arranque\t" + BmDesdeProceso().ToString("0", bmc) + "\tprocesadores=" + Environment.ProcessorCount);
            string t = Environment.GetEnvironmentVariable("ROCOLA_MIDE_TRAMOS") ?? "";
            foreach (string p in t.Split(','))
            {
                int c = p.IndexOf(':'); double s;
                if (c > 0 && double.TryParse(p.Substring(0, c), NumberStyles.Float, bmc, out s)) bmTramos.Add(new KeyValuePair<double, string>(s * 1000, p.Substring(c + 1)));
            }
            bmCap = new DiagCaptura();
            BmEnchufa();
            Rocola.Pantalla.Banco.Activo = true;
            // el primer cuadro y la biblioteca publicada, al milisegundo (un hilo que solo mira dos numeros cada 2 ms; se va al verlos)
            Thread vigia = new Thread(delegate ()
            {
                bool p = false, l = false;
                for (int i = 0; i < 90000 && !(p && l); i++)
                {
                    if (!p && bmCap.CuadrosVistos > 0) { p = true; lock (bmLog) bmLog.WriteLine("primer\t" + BmDesdeProceso().ToString("0", bmc)); }
                    if (!l) { List<Track> t2 = tracks; List<Album> a = albums; if (t2 != null && a != null && t2.Count > 0 && a.Count > 0) { l = true; lock (bmLog) bmLog.WriteLine("lista\t" + BmDesdeProceso().ToString("0", bmc) + "\t" + t2.Count + "\t" + a.Count); } }
                    Thread.Sleep(2);
                }
            });
            vigia.IsBackground = true; vigia.Name = "banco-vigia"; vigia.Start();
            // la pausa mas larga de la limpieza de memoria: cada 10 ms, si la cuenta subio, la suma de pausas que subio es de esas limpiezas
            bmGcVigila = true;
            Thread gc = new Thread(delegate ()
            {
                int n0 = GC.CollectionCount(0); TimeSpan p0 = GC.GetTotalPauseDuration();
                while (bmGcVigila)
                {
                    Thread.Sleep(10);
                    int n = GC.CollectionCount(0); TimeSpan p = GC.GetTotalPauseDuration();
                    if (n != n0) { double d = (p - p0).TotalMilliseconds / (n - n0); if (d > bmGcMax) bmGcMax = d; n0 = n; p0 = p; }
                }
            });
            gc.IsBackground = true; gc.Name = "banco-gc"; gc.Start();
        }
        private void BmEnchufa()
        {
            if (bmEnchufada || gpuPanel == null) return;
            gpuPanel.LibroActivo = true; gpuPanel.DiagSink = bmCap; bmEnchufada = true;
            bmCap.Empieza(GpuPanel.AhoraMs(), 1000.0 / 60.0);
            DiagCaptura cap = bmCap; Rocola.Pantalla.Banco.CuadroDe = () => cap.CuadrosVistos;   // (la 55, PG) el area de la tarjeta, 1 cuadro de cada 10 (Contador.cs)
        }
        private void BmLatido()
        {
            if (!string.IsNullOrEmpty(bmCalienta)) BmCalienta();
            if (bmLog == null) return;
            BmEnchufa();
            // (la 55, PG) la ventana de 5 s de lo que pide el hilo de la pantalla (este latido corre en el), y el calentador
            if (bmNombre != null && bmEnchufada)
            {
                if (BmCalentadorVivo()) bmCalentadorVisto = true;
                double t = PantallaRocola.AhoraMs;
                if (t - bmVentT0 >= 5000)
                {
                    long ui = GC.GetAllocatedBytesForCurrentThread(); int c = bmCap.CuadrosVistos;
                    if (c > bmVentC && c - bmVentC > 0) bmVentKbC.Add((ui - bmVentUi) / 1024.0 / (c - bmVentC));
                    bmVentKbS.Add((ui - bmVentUi) / 1024.0 / ((t - bmVentT0) / 1000.0));
                    bmVentT0 = t; bmVentUi = ui; bmVentC = c;
                }
            }
            double ahora = PantallaRocola.AhoraMs;
            while (bmSig < bmTramos.Count && ahora >= bmTramos[bmSig].Key)
            {
                BmCierraTramo();
                string n = bmTramos[bmSig].Value; bmSig++;
                if (n == "fin") { bmNombre = null; continue; }
                bmNombre = n; BmEmpieza();
            }
        }
        // ---- lo de /proc ----
        private static Dictionary<int, long> BmTicks(Dictionary<int, string> nombres)
        {
            Dictionary<int, long> d = new Dictionary<int, long>();
            try
            {
                foreach (string dir in Directory.GetDirectories("/proc/self/task"))
                {
                    int tid; if (!int.TryParse(Path.GetFileName(dir), out tid)) continue;
                    try
                    {
                        string st = File.ReadAllText(dir + "/stat");
                        int i = st.LastIndexOf(')'); string[] f = st.Substring(i + 2).Split(' ');   // f[11] utime, f[12] stime (campos 14 y 15)
                        d[tid] = long.Parse(f[11], bmc) + long.Parse(f[12], bmc);
                        if (nombres != null) { string c = st.Substring(st.IndexOf('(') + 1, i - st.IndexOf('(') - 1); nombres[tid] = c; }
                    }
                    catch { }
                }
            }
            catch { }
            return d;
        }
        private static Dictionary<string, long> BmIo()
        {
            Dictionary<string, long> d = new Dictionary<string, long>();
            try { foreach (string l in File.ReadAllLines("/proc/self/io")) { int c = l.IndexOf(':'); if (c > 0) d[l.Substring(0, c)] = long.Parse(l.Substring(c + 1).Trim(), bmc); } } catch { }
            return d;
        }
        private static int BmRssMb()
        {
            try { foreach (string l in File.ReadAllLines("/proc/self/status")) if (l.StartsWith("VmRSS:")) return (int)(long.Parse(l.Substring(6).Trim().Split(' ')[0], bmc) / 1024); } catch { }
            return -1;
        }
        private static void BmApi(out int total, out int c429)
        {
            total = 0; c429 = 0;
            try
            {
                string r = Environment.GetEnvironmentVariable("ROCOLA_BANCO_PETICIONES"); if (string.IsNullOrEmpty(r) || !File.Exists(r)) return;
                using (FileStream fs = new FileStream(r, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs))
                {
                    string l;
                    while ((l = sr.ReadLine()) != null)
                    {
                        if (l.IndexOf(" /v1/", StringComparison.Ordinal) < 0) continue;
                        total++; string[] p = l.Split(' '); if (p.Length >= 4 && p[3] == "429") c429++;
                    }
                }
            }
            catch { }
        }
        private Dictionary<string, string> BmVivo()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            try
            {
                string run = Environment.GetEnvironmentVariable("ROCOLA_RUN"); if (string.IsNullOrEmpty(run)) return d;
                foreach (string l in File.ReadAllLines(Path.Combine(run, "rocola-vivo.txt"))) { int c = l.IndexOf('='); if (c > 0 && !d.ContainsKey(l.Substring(0, c))) d[l.Substring(0, c)] = l.Substring(c + 1); }
            }
            catch { }
            return d;
        }
        private void BmEmpieza()
        {
            bmFoto = DiagInstantanea.Toma(GpuPanel.AhoraMs());
            bmAllocUi = GC.GetAllocatedBytesForCurrentThread(); bmAllocTodo = GC.GetTotalAllocatedBytes(true);
            bmGcPausa = (long)GC.GetTotalPauseDuration().TotalMilliseconds; bmGcMax = 0;
            bmHilos0 = BmTicks(null); bmIo0 = BmIo(); BmApi(out bmApi0, out bm4290); bmGl = Rocola.Pantalla.Banco.Foto(); bmT0Ms = PantallaRocola.AhoraMs;
            if (bmEnchufada) bmCap.Empieza(GpuPanel.AhoraMs(), 1000.0 / 60.0);
            bmVentKbC.Clear(); bmVentKbS.Clear(); bmVentT0 = PantallaRocola.AhoraMs; bmVentUi = bmAllocUi; bmVentC = 0; bmCalentadorVisto = BmCalentadorVivo();
        }
        // (la 55, EXT) peores.tsv, junto a mide.tsv: los 12 cuadros mas lentos de cada tramo (los que guarda DiagCaptura), con lo que paso en cada uno: el hueco, lo que
        // trabajo el hilo, las fases, la limpieza de memoria (gc0/gc1/gc2 en ese cuadro) y la ultima marca de la pantalla. Solo escribe.
        private void BmPeores(DiagResultado r)
        {
            try
            {
                string g = Environment.GetEnvironmentVariable("ROCOLA_MIDE_GENERAL"); if (string.IsNullOrEmpty(g) || r.Peores == null) return;
                using (StreamWriter w = new StreamWriter(Path.Combine(Path.GetDirectoryName(g) ?? ".", "peores.tsv"), true))
                    foreach (DiagTiron t in r.Peores)
                    {
                        if (t == null || t.Hueco <= 0) continue;
                        StringBuilder sb = new StringBuilder();
                        sb.Append(bmNombre).Append('\t').Append(BmN(t.Cuando, "0")).Append("\thueco=").Append(BmN(t.Hueco, "0.0")).Append("\ttrabajo=").Append(BmN(t.Trabajo, "0.0"))
                          .Append("\tfuera=").Append(BmN(t.Fuera, "0.0")).Append("\tespera=").Append(BmN(t.Espera, "0.0")).Append("\tdom=").Append(t.FaseDom >= 0 && t.FaseDom < DiagCaptura.NombresSlots.Length ? DiagCaptura.NombresSlots[t.FaseDom] : "?")
                          .Append("\tgc=").Append(t.Gc0).Append('/').Append(t.Gc1).Append('/').Append(t.Gc2).Append("\tsubidas=").Append(t.Subidas).Append("\tmarca=").Append(t.Marca ?? "").Append('@').Append(BmN(t.MarcaAntes, "0"));
                        for (int i = 0; i < t.Fases.Length && i < DiagCaptura.NombresSlots.Length; i++) sb.Append('\t').Append(DiagCaptura.NombresSlots[i]).Append('=').Append(BmN(t.Fases[i], "0.0"));
                        w.WriteLine(sb.ToString());
                    }
            }
            catch { }
        }
        private static string BmN(double v, string f) { return v.ToString(f, bmc); }
        private static double BmMediana(List<double> l) { List<double> c = new List<double>(l); c.Sort(); int n = c.Count; return n == 0 ? 0 : (n % 2 == 1 ? c[n / 2] : (c[n / 2 - 1] + c[n / 2]) / 2); }
        private void BmCierraTramo()
        {
            if (bmNombre == null || bmFoto == null) return;
            double durS = (PantallaRocola.AhoraMs - bmT0Ms) / 1000.0; if (durS <= 0) durS = 1;
            DiagInstantanea b = DiagInstantanea.Toma(GpuPanel.AhoraMs());
            long ui = GC.GetAllocatedBytesForCurrentThread() - bmAllocUi, todo = GC.GetTotalAllocatedBytes(true) - bmAllocTodo;
            long pausa = (long)GC.GetTotalPauseDuration().TotalMilliseconds - bmGcPausa;
            DiagResultado r = new DiagResultado();
            if (bmEnchufada) bmCap.Cierra(GpuPanel.AhoraMs(), r);
            BmPeores(r);   // (la 55, EXT) los peores cuadros del tramo, uno por uno
            Dictionary<int, string> nom = new Dictionary<int, string>(); Dictionary<int, long> h1 = BmTicks(nom);
            Dictionary<string, long> io1 = BmIo(); int api1, c4291; BmApi(out api1, out c4291);
            double[] gl1 = Rocola.Pantalla.Banco.Foto();
            int cu = Math.Max(1, r.Cuadros);
            StringBuilder sb = new StringBuilder();
            sb.Append("tramo\t").Append(bmNombre);
            Action<string, string> k = delegate (string a, string v) { sb.Append('\t').Append(a).Append('=').Append(v); };
            k("dur_s", BmN(durS, "0.0")); k("cuadros", r.Cuadros.ToString(bmc));
            k("p50", BmN(r.P50, "0.00")); k("p95", BmN(r.P95, "0.00")); k("p99", BmN(r.P99, "0.00")); k("max", BmN(r.Max, "0.00")); k("medio", BmN(r.Medio, "0.00"));
            k("sobre15", r.Sobre15.ToString(bmc)); k("sobre2", r.Sobre2.ToString(bmc)); k("h50", r.Huecos50.ToString(bmc)); k("h100", r.Huecos100.ToString(bmc));
            k("proc_p50", BmN(r.ProcP50, "0.00")); k("pres_p50", BmN(r.PresP50, "0.00"));
            for (int i = 0; i < DiagCaptura.NSlots; i++) if (i != DiagCaptura.SlotEspera) k("fase_" + DiagCaptura.NombresSlots[i], BmN(r.FasesMs[i] / cu, "0.000"));
            k("gc0", (b.Gc0 - bmFoto.Gc0).ToString(bmc)); k("gc1", (b.Gc1 - bmFoto.Gc1).ToString(bmc)); k("gc2", (b.Gc2 - bmFoto.Gc2).ToString(bmc));
            k("gc_pausa_ms", pausa.ToString(bmc)); k("gc_max_ms", BmN(bmGcMax, "0.0"));
            k("alloc_mb_s", BmN(todo / 1048576.0 / durS, "0.00")); k("alloc_ui_kb_c", BmN(ui / 1024.0 / cu, "0.0"));
            if (bmVentKbC.Count > 0) k("alloc_ui_kb_c_med5", BmN(BmMediana(bmVentKbC), "0.00"));
            if (bmVentKbS.Count > 0) k("alloc_ui_kb_s_med5", BmN(BmMediana(bmVentKbS), "0.0"));
            { int pend; lock (coverLock) pend = minisPendientes; k("calentador", (bmCalentadorVisto || BmCalentadorVivo()) ? "1" : "0"); k("mini_pendientes", pend.ToString(bmc)); }
            k("rss_mb", BmRssMb().ToString(bmc));
            Func<string, double> dio = delegate (string c) { long a0, a1; bmIo0.TryGetValue(c, out a0); io1.TryGetValue(c, out a1); return a1 - a0; };
            k("io_leido_kb_s", BmN(dio("read_bytes") / 1024.0 / durS, "0.0")); k("io_rchar_kb_s", BmN(dio("rchar") / 1024.0 / durS, "0.0"));
            k("io_escrito_kb_s", BmN(dio("write_bytes") / 1024.0 / durS, "0.0")); k("io_lecturas_s", BmN(dio("syscr") / durS, "0.0"));
            k("api", (api1 - bmApi0).ToString(bmc)); k("api_429", (c4291 - bm4290).ToString(bmc));
            // los hilos, por su nombre de Linux (los de varios con el mismo nombre se suman: llvmpipe-0, llvmpipe-1... salen juntos)
            Dictionary<string, double> porNombre = new Dictionary<string, double>(); double total = 0;
            // (la 55, PG) el hilo de la pantalla (tid = pid) aparte de los otros hilos sin nombre (con el del proceso), y de esos los que la rocola apunta
            int pid = Environment.ProcessId; string delProceso; if (!nom.TryGetValue(pid, out delProceso)) delProceso = "rocola-xp";
            Dictionary<long, string> apuntados = new Dictionary<long, string>();
            try { string[] hn; long[] hid; HilosRocola.Copia(out hn, out hid); for (int i = 0; i < hn.Length; i++) apuntados[hid[i]] = hn[i]; } catch { }
            double pantalla = 0, otros = 0;
            foreach (KeyValuePair<int, long> kv in h1)
            {
                long a; bmHilos0.TryGetValue(kv.Key, out a); double pct = (kv.Value - a) / 100.0 / durS * 100.0; total += pct;   // (100 ticks por segundo)
                string c; if (!nom.TryGetValue(kv.Key, out c)) c = "?"; if (c.StartsWith("banco-")) continue;
                if (kv.Key == pid) pantalla += pct;
                else if (c == delProceso)
                {
                    otros += pct; string an;
                    if (apuntados.TryGetValue(kv.Key, out an)) { string kk = "otros:" + an; double w0; porNombre.TryGetValue(kk, out w0); porNombre[kk] = w0 + pct; }
                }
                if (c.StartsWith("llvmpipe")) c = "llvmpipe"; double v; porNombre.TryGetValue(c, out v); porNombre[c] = v + pct;
            }
            k("cpu.pantalla", BmN(pantalla, "0.0")); k("cpu.otros-sin-nombre", BmN(otros, "0.0"));
            k("cpu_total", BmN(total, "0.0"));
            List<KeyValuePair<string, double>> orden = new List<KeyValuePair<string, double>>(porNombre); orden.Sort((x, y) => y.Value.CompareTo(x.Value));
            foreach (KeyValuePair<string, double> kv in orden) if (kv.Value >= 0.3) k("cpu." + kv.Key.Replace(' ', '_').Replace('\t', '_'), BmN(kv.Value, "0.0"));
            // la tarjeta, por cuadro presentado
            for (int i = 0; i < gl1.Length; i++) { string nn = Rocola.Pantalla.Banco.Nombres[i]; k(nn + "_c", BmN((gl1[i] - bmGl[i]) / cu, nn.StartsWith("mpx") || nn.StartsWith("mb") ? "0.000" : "0.00")); }
            Dictionary<string, string> v2 = BmVivo(); string vv;
            foreach (string kk in new string[] { "vista", "suena", "cola", "creditos" }) if (v2.TryGetValue(kk, out vv)) k(kk, vv.Replace(' ', '_'));
            foreach (KeyValuePair<string, string> kv in v2) if (kv.Key.StartsWith("mem_") || kv.Key == "arranque_ms" || kv.Key.StartsWith("arranque_")) k(kv.Key, kv.Value.Replace('\t', ' ').Replace(' ', '_'));
            // (la linea «salida_nueva=...» trae hueco_max_ms y hueco_max_gc_ms)
            string sn; if (v2.TryGetValue("salida_nueva", out sn)) foreach (string t in sn.Split(' ')) if (t.StartsWith("hueco_max") || t.StartsWith("xruns=") || t.StartsWith("cortes=")) { int e = t.IndexOf('='); k("sn_" + t.Substring(0, e), t.Substring(e + 1)); }
            lock (bmLog) bmLog.WriteLine(sb.ToString());
        }
        private void BmCierra()
        {
            if (bmLog == null) return;
            try
            {
                BmCierraTramo(); bmGcVigila = false;
                Dictionary<string, string> v2 = BmVivo(); string x;
                if (v2.TryGetValue("arranque_ms", out x)) bmLog.WriteLine("vivo-arranque\t" + x);
                bmLog.WriteLine("cierre\t" + BmDesdeProceso().ToString("0", bmc)); bmLog.Dispose();
            }
            catch { }
            bmLog = null;
        }
    }
}
