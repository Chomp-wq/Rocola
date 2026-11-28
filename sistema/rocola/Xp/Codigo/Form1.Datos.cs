// LOS DATOS: donde viven, como se guardan sin perderse, respaldo y estadisticas
//
// Parte de Form1. La clase esta repartida en varios archivos por temas -son todos "partial class Form1"-
// para poder venir a tocar UNA cosa sin leerse el programa entero. Aqui no hay nada nuevo: es el mismo
// codigo que estaba en Form1.cs, movido tal cual.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing; using SkiaSharp;   // EN LINUX: sin GDI+: este archivo no dibuja; la instantanea del buscador (winSnap) es un SKBitmap
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Rocola
{
    public partial class Form1   // EN LINUX: (XP) «: Form». La rocola no hereda de nada: es la duena de su ventana, que le abre la pantalla nativa; lo que XP usaba de Form, con sus nombres, esta en Nativo/Form1.Ventana.cs
    {
        private string backupDir = null;                                                     // 2o destino del respaldo (idealmente OTRO disco); "respaldo_dir=" en config
        // DURACION de cada cancion (segundos). La calcula el PRE-ANALISIS junto con la sonoridad y se guarda en
        // el mismo archivo. Ademas de mostrarse en la lista, sirve de marca de "ya pre-analizada": esas canciones
        // ya tienen una medida COMPLETA y fiable, asi que sonar la cancion no vuelve a tocar su volumen medido.
        private Dictionary<string, float> durCache = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);     // ruta -> duracion en segundos
        // DURACION RAPIDA. Sacar SOLO la duracion de un archivo cuesta ~600 veces menos que el analisis
        // completo: es leer la cabecera, no descomprimir el audio. Antes la duracion venia "de regalo" con ese
        // analisis pesado, asi que con cien mil canciones practicamente ninguna la mostraba (el analisis tarda
        // dias). Ahora va en su PROPIA pasada, que barre la biblioteca entera en minutos. Cuando el analisis
        // completo mide una cancion, SU duracion (del archivo entero) manda sobre esta.
        private Dictionary<string, float> durFast = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> durFastPend = new List<string>();   // lineas apuntadas y aun sin escribir
        private readonly object durFastLock = new object();
        private bool durFastSaving;
        private System.Threading.Thread durScanTh;
        private volatile int durScanGen = 0;
        private volatile int durScanLeft = 0;   // cuantas duraciones faltan (para el panel)
        private long statsTotal = 0, statsSongTotal = 0, statsVideoTotal = 0, statsCoins = 0, statsCreditsAdded = 0;
        private volatile bool statsDirty = false;
        private Reloj statsTimer;   // EN LINUX: Reloj de la pantalla nativa (Nativo/Reloj.cs; en XP, Timer de WinForms: SetTimer y WM_TIMER en el hilo de la ventana)
        private long statsSeq = 0;

        // Datos preparados sin tocar el formulario. Se publican juntos en OnShown, antes
        // de abrir la biblioteca; mientras BuildUi/modelos/config trabajan, este hilo lee y parsea.
        private sealed class StartupData
        {
            public Dictionary<string, float> Loud = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, float> Dur = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, float> Fast = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, float[]> Eq = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);
            public HashSet<string> Incompatible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public int EqVersion, Healthy;
            public float[] Average;
            public bool OnlyHealthy;
            public StartupStats Stats;
            // La sonoridad integrada (ver Sonoridad.cs). Estado 0 = este trabajador no la leyo.
            public Dictionary<string, SonoridadIntegrada> Integ = new Dictionary<string, SonoridadIntegrada>(StringComparer.OrdinalIgnoreCase);
            public List<string> IntegAjenas = new List<string>();
            public int IntegEstado;
            public int MsLeer;   // lo que tardo en leerlas (bitacora: MedidasBitacora.cs)
        }

        private sealed class StartupLoad
        {
            public string[] Paths;
            public volatile bool Cancelled;
            public bool Done;
            public StartupData Data;
            public Action AlTerminar;   // lo que sigue del arranque, en la ventana (EsperaLasTablas); se cambia bajo el candado
        }

        private static StartupData ReadStartupData(StartupLoad load)
        {
            if (load.Cancelled) return null;
            int leer = Environment.TickCount;
            StartupData data = new StartupData();
            for (int table = 0; table < Math.Min(9, load.Paths.Length); table++)
            {
                if (load.Cancelled) return null;
                try
                {
                    if (table == 7)
                    {
                        // La integrada tiene sus reglas: si no existe se empieza de cero, pero si existe y no se
                        // puede leer -o la escribio otra version- no se usa ni se pisa (ver Sonoridad.cs).
                        Dictionary<string, SonoridadIntegrada> integ = new Dictionary<string, SonoridadIntegrada>(StringComparer.OrdinalIgnoreCase);
                        List<string> ajenas = new List<string>();
                        int estado = LeeIntegArchivo(load.Paths[7], delegate(TextReader r) { return new StartupTextReader(r, load); }, integ, ajenas);
                        data.Integ = integ; data.IntegAjenas = ajenas; data.IntegEstado = estado;
                        continue;
                    }
                    // Un solo lector secuencial: no multiplicar accesos al HDD ni trabajadores en 2C.
                    using (FileStream stream = new FileStream(load.Paths[table], FileMode.Open, FileAccess.Read,
                        FileShare.Read, 65536, FileOptions.SequentialScan))
                    // Las dos tablas grandes se guardan anadiendo al final: de ellas, solo lineas enteras (DiarioTablas.cs).
                    using (StartupTextReader reader = new StartupTextReader(table <= 1 ? LeeLineasSanas(stream) : new StreamReader(stream), load))
                        ReadStartupTableRecords(reader, table, data);
                }
                catch (OperationCanceledException) { return null; }
                catch { }   // ninguna tabla parcial   // ROCOLA OS g594: (XP) catch { if (table == 8) { data.Fuentes.Clear(); data.FuentesEstado = 2; } }   // ninguna tabla parcial — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
            }
            if (load.Cancelled) return null;
            ComputeEqAverage(data.Eq, ref data.Average, ref data.Healthy, ref data.OnlyHealthy);
            data.MsLeer = Desde(leer);
            return load.Cancelled ? null : data;
        }

        // Cada parser llena una tabla privada. Solo al llegar a EOF se adopta su referencia:
        // evita duplicar todos los buckets/entries y recorrerlos de nuevo durante el arranque.
        // Los lectores usados sobre tablas vivas conservan su publicacion transaccional original.
        private static void ReadStartupTableRecords(TextReader reader, int table, StartupData data)
        {
            switch (table)
            {
                case 0:
                    Dictionary<string, float> loud = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, float> dur = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                    FillLoudCacheRecords(reader, loud, dur);
                    data.Loud = loud; data.Dur = dur;
                    break;
                case 1:
                    Dictionary<string, float[]> eq = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);
                    int version = FillEqCacheRecords(reader, eq);
                    data.Eq = eq; data.EqVersion = version;
                    break;
                case 4:
                    Dictionary<string, float> fast = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                    FillDurFastRecords(reader, fast);
                    data.Fast = fast;
                    break;
                case 5:
                    HashSet<string> incompatible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    FillIncompatibleRecords(reader, incompatible);
                    data.Incompatible = incompatible;
                    break;
                case 6:
                    data.Stats = ReadStatsRecords(reader);
                    break;
                default: throw new ArgumentOutOfRangeException("table");
            }
        }

        private sealed class StartupTextReader : TextReader
        {
            private readonly TextReader inner;
            private readonly StartupLoad load;
            public StartupTextReader(TextReader inner, StartupLoad load) { this.inner = inner; this.load = load; }
            public override string ReadLine()
            {
                // Cancelar entre registros, no solo despues de un archivo potencialmente enorme.
                if (load.Cancelled) throw new OperationCanceledException();
                string line = inner.ReadLine();
                if (load.Cancelled) throw new OperationCanceledException();
                return line;
            }
            protected override void Dispose(bool disposing)
            {
                try { if (disposing) inner.Dispose(); }
                finally { base.Dispose(disposing); }
            }
        }

        private static StartupLoad CreateStartupLoad(string[] paths)
        {
            StartupLoad load = new StartupLoad(); load.Paths = (string[])paths.Clone();
            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            { PrioridadHilo.AlArrancar();   // EN LINUX: la prioridad que XP le pone a este hilo antes de Start (Thread.Priority) se toma aqui: en Linux .NET no la aplica (Nativo/PrioridadHilo.cs)
                StartupData data = null;
                try { data = ReadStartupData(load); } catch { }   // fallback de lectura en el hilo original
                finally
                {
                    Action aviso;
                    lock (load)
                    {
                        load.Data = load.Cancelled ? null : data;
                        load.Done = true;
                        System.Threading.Monitor.PulseAll(load);
                        aviso = load.AlTerminar; load.AlTerminar = null;
                    }
                    if (aviso != null) { try { aviso(); } catch { } }   // la ventana sigue con el arranque
                }
            });
            worker.IsBackground = true;
            PrioridadHilo.Pon(worker, System.Threading.ThreadPriority.BelowNormal);   // EN LINUX: (worker.Priority = ...) la prioridad, apuntada para ponerla al arrancar (con NativeAOT, .NET no la devuelve: Nativo/PrioridadHilo.cs)
            worker.CurrentCulture = CultureInfo.CurrentCulture;   // los contadores antiguos usan la cultura del llamador
            worker.Start();
            return load;
        }

        private void BeginStartupDataLoad()
        {
            startupReadPending = true;
            RecuperaGuardadosCortados();   // antes de leer nada (ver PublicaGuardadoSeguro)
            try
            {
                startupLoad = CreateStartupLoad(new string[] { LoudFile(), EqFile(), null,   // ROCOLA OS g595: (XP) startupLoad = CreateStartupLoad(new string[] { LoudFile(), EqFile(), IaDoneFile(), — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
                    null, DurFastFile(), RutaDatos("rocola_incompatibles.txt"), LibStatsFile(), IntegFile() });   // ROCOLA OS g596: (XP) DeepDoneFile(), DurFastFile(), RutaDatos("rocola_incompatibles.txt"), LibStatsFile(), IntegFile(), FuentesFile() }); — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
            }
            catch { startupLoad = null; }   // no cambia el arranque si no se pudo crear el trabajador
        }

        private bool CompleteStartupDataLoad()
        {
            StartupLoad load = startupLoad;
            if (load == null || startupClosing) return false;
            StartupData data;
            int espera = Environment.TickCount;   // (bitacora: MedidasBitacora.cs)
            lock (load)
            {
                // YA NO ES UNA BARRERA. Se llama cuando el lector ya termino (EsperaLasTablas, Form1.cs): la ventana
                // sigue viva mientras tanto y las teclas esperan su turno, asi que ni las monedas ni la restauracion
                // se adelantan a las tablas. Si por lo que fuera aun no hubiera terminado, no se espera: se leen aqui
                // mismo, por el camino de siempre (prepared = false).
                if (!load.Done && !load.Cancelled) return false;
                data = load.Cancelled ? null : load.Data;
                load.Data = null;
            }
            startupLoad = null;
            if (data == null || startupClosing) return false;
            // Solo el hilo UI publica referencias. No hay Merge ni copia de cientos de miles de filas.
            loudCache = data.Loud; durCache = data.Dur; durFast = data.Fast; eqCache = data.Eq;
            incompatibleLogged = data.Incompatible;   // ROCOLA OS g597: (XP) iaDone = data.Ia; deepDone = data.Deep; incompatibleLogged = data.Incompatible; — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
            if (data.IntegEstado == 0) LoadIntegCache();   // el trabajador no la leyo: se lee aqui
            else { lock (integCerrojo) integCache = data.Integ; integAjenas = data.IntegAjenas; integEstado = data.IntegEstado; }
            eqCacheVer = data.EqVersion; eqAvg = data.Average;
            eqAvgSanas = data.Healthy; eqAvgSoloSanas = data.OnlyHealthy;
            RememberEqAverage();
            PublishStartupStats(data.Stats);
            startupReadPending = false;
            ApuntaArranque(data.MsLeer, Desde(espera));
            return true;
        }

        private void CancelStartupDataLoad()
        {
            startupClosing = true;
            StartupLoad load = startupLoad; startupLoad = null;
            if (load == null) return;
            lock (load)
            {
                load.Cancelled = true; load.Data = null;
                System.Threading.Monitor.PulseAll(load);
            }
        }

        // ================== DONDE VIVE LO QUE LA ROCOLA GUARDA ==================
        //
        // La rocola escribe una veintena de archivos: los creditos y la cola -para sobrevivir a un apagon-,
        // el volumen medido de cada cancion, la huella del EQ, lo mas sonado, el indice de la biblioteca,
        // los ajustes y el mapa de botones. Hasta ahora iban todos a la carpeta del PROGRAMA.
        //
        // Aqui eso funciona -el programa vive en una carpeta normal donde se puede escribir-, pero deja al
        // operador sin poder decir "los datos y la musica van en el otro disco". Y en la rocola de Linux es
        // peor: alli el programa va dentro de un archivo de SOLO LECTURA y lo que se escriba "por encima" se
        // queda en la memoria hasta que el sistema guarde, o sea que un apagon se llevaria los creditos de
        // la noche -justo lo que el guardado seguro de aqui abajo existe para evitar-.
        //
        // Asi que hay UN solo sitio donde se decide: la variable de entorno ROCOLA_DATOS si esta puesta y
        // apunta a algo donde se pueda escribir, y si no la carpeta del programa, como siempre. Mientras
        // nadie la ponga -que es lo normal- no cambia absolutamente nada.
        //
        // Se calcula UNA vez: si cambiara a media sesion, la mitad de los archivos acabarian en un sitio y
        // la otra mitad en otro. Y bajo candado: si dos hilos la pedian a la vez por primera vez, sus dos
        // pruebas de escritura chocaban en el mismo archivo, el que perdia creia que alli no se podia
        // escribir y los datos se iban a la carpeta del programa. En la rocola no pasaba porque Main la pide
        // antes que nadie, pero lo que la pida primero desde otro hilo no tiene por que saberlo.
        private static volatile string carpetaDatos;
        private static readonly object carpetaDatosCerrojo = new object();
        internal static string CarpetaDatos
        {
            get
            {
                string ya = carpetaDatos;
                if (ya != null) return ya;
                lock (carpetaDatosCerrojo)
                {
                    if (carpetaDatos != null) return carpetaDatos;
                    string d = null;
                    try { d = Environment.GetEnvironmentVariable("ROCOLA_DATOS"); } catch { }
                    if (!string.IsNullOrEmpty(d))
                    {
                        d = d.Trim();
                        try
                        {
                            d = Program.NormalizaCarpetaDatos(d);
                            if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                            // Se comprueba que de verdad se puede escribir ANTES de fiarse: si el disco de la
                            // musica no estuviera montado todavia, la ruta existiria vacia y la rocola escribiria
                            // en un sitio que va a desaparecer. Mejor volver a la carpeta del programa.
                            string prueba = Path.Combine(d, "rocola_escribible_" + Guid.NewGuid().ToString("N") + ".tmp");
                            using (FileStream sonda = new FileStream(prueba, FileMode.CreateNew, FileAccess.Write,
                                FileShare.None, 1, FileOptions.DeleteOnClose)) sonda.WriteByte(1);
                            carpetaDatos = d;
                            return carpetaDatos;
                        }
                        catch (Exception ex)
                        {
                            Program.AvisaCarpetaDatos(d, ex);
                        }
                    }
                    carpetaDatos = CarpetaPrograma.Ruta;   // EN LINUX: Application.StartupPath -> CarpetaPrograma.Ruta (Nativo/CarpetaPrograma.cs): la carpeta del programa sin la barra del final, como la de WinForms
                    return carpetaDatos;
                }
            }
        }
        private static string RutaDatos(string nombre) { return Path.Combine(CarpetaDatos, nombre); }





        private string ConfigFile { get { return RutaDatos("rocola_config.txt"); } }

        // ===================== PREFERENCIAS (rocola_config.txt) =====================
        // gpu=1/0 (render por GPU, Ctrl+F12) y dir=<ruta> (carpetas de musica ADICIONALES, Ctrl+F2; una por
        // linea, pueden estar en otros discos). Ambos savers escriben el archivo COMPLETO: nada se pisa.
        private bool gpuPrefOn = true;                                  // preferencia de render (GPU por defecto)
        // ANIMACION al entrar/salir de un disco: la portada hace zoom y se desvanece. Es SOLO un dibujo ENCIMA:
        // el cambio de pantalla sigue siendo instantaneo como siempre, asi que si la animacion se corta a media
        // (alguien pulsa algo, entra el modo atraccion, arranca un video...) no queda ningun estado a medias.
        // Necesita render por GPU: por CPU, escalar y mezclar una imagen grande por cuadro no da el ancho.
        // El AVANCE lo calcula el render (60 fps por Application.Idle), no el temporizador de 42 ms: asi el
        // zoom se ve fluido de verdad. El temporizador solo APAGA la animacion al cumplirse el tiempo.
#if ROCOLA_GPU
        // CUANTO DURA el vuelo de la portada al entrar/salir de un disco. Deja de ser fijo: en MEDIO dura
        // 160 ms -sigue siendo un vuelo, pero se ve menos rato y por tanto se dibuja menos- y en BAJO no hay
        // animacion (transAnimOn en falso, ver mas abajo). Los 260 de siempre son el ALTO.
        private const int TransMsAlto = 260, TransMsMedio = 160;
        private int TransMs { get { return (animNiv >= NivAlto) ? TransMsAlto : TransMsMedio; } }
        private const int WinMs = 210;    // ventana del buscador abriendo/cerrando (mas corta: tipo macOS)
        private const float TransHold = 0.58f;   // hasta aqui la portada va opaca; despues se funde con el cubo de destino
        private int transMode = 0;        // 0 = nada, 1 = animacion de portada viva
        private int transTick = 0;        // TickCount del arranque
        private RectangleF transFrom;     // celda del cubo de ORIGEN (rejilla, disco, atraccion o buscador)
        private RectangleF transTo;       // celda del cubo de DESTINO
        private double transAng0;         // giro del cubo de origen (para arrancar calcado sobre el)
        private double transSpin;         // cuanto gira en total (camino corto al destino + media vuelta de gracia)
        private SkiaSharp.SKBitmap transImg;           // portada que se anima   // EN LINUX: Image: la portada que vuela, un SKBitmap de la cache de portadas (el mismo objeto: DrainCoverTrash la compara por identidad)
        private RectangleF transNextFrom; // origen del PROXIMO EnterAlbum (se fija antes de cerrar el buscador)
        private double transNextAngle;    // y su giro
        private int winMode = 0;          // 0 = nada, 1 = abriendo el buscador, 2 = cerrandolo
        private int winTick = 0;
        private SKBitmap winSnap;           // instantanea del buscador para animarlo AL CERRAR (al abrir se anima la textura de UI)   // EN LINUX: Bitmap -> SKBitmap (la copia de uiOverlay que hace Form1.Biblioteca.cs, Bgra8888 premultiplicado como el Format32bppPArgb de XP)
        private bool winRobada;           // ...o, sin copia, la textura que ya tenia la UI (BuscadorLigeroGpu.cs)
#endif
        // El zoom al entrar/salir de un disco: hay o no hay. Ya no es un campo aparte que haya que
        // mantener a mano en dos sitios: SALE del nivel, y asi no se pueden contradecir nunca.
        private bool transAnimOn { get { return animNiv > NivBajo; } }
        private bool diagOn = false;      // "diagnostico=" en config: apuntar eventos clave en rocola_diagnostico.txt
        private readonly List<string> extraMusicDirs = new List<string>();   // carpetas de musica extra (ademas de "musica")

        private void LoadConfigPrefs()
        {
            // Los archivos anteriores no contienen estas claves: conservar 60 FPS por defecto.
            animOndasFps = animCubosFps = 60;
            try
            {
                if (!File.Exists(ConfigFile)) return;
                bool vioEspectro = false, vioNoche22 = false, vioGraves8 = false;
                foreach (string line in File.ReadAllLines(ConfigFile))
                {
                    string s = line.Trim();
                    if (s.StartsWith("gpu=")) gpuPrefOn = s.Substring(4).Trim() != "0";
                    else if (s.StartsWith("animacion=")) animNiv = NivelDe(s.Substring(10));   // zoom al entrar/salir de un disco
                    else if (s.StartsWith("espectro=")) { float v; if (float.TryParse(s.Substring(9).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) { auroraAmount = Clampf(v / 100f, 0f, 1f); vioEspectro = true; } }   // aurora del horizonte (0 = apagada)
                    // VERSION VIEJA (10-08-2026): durante un dia la aurora se guardo como "fondo=". Si no hay "espectro=", vale ese.
                    else if (s.StartsWith("fondo=") && !vioEspectro) { float v; if (float.TryParse(s.Substring(6).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) auroraAmount = Clampf(v / 100f, 0f, 1f); }
                    else if (s.StartsWith("tope_fps=")) { int v; if (int.TryParse(s.Substring(9).Trim(), out v)) fpsTope = (v < 0) ? 0 : v; }   // cuadros/s del fondo (0 = automatico, segun la pantalla)
                    else if (s.StartsWith("anim_ondas_fps=")) animOndasFps = LeeFluidezAnimacion(s.Substring("anim_ondas_fps=".Length));
                    else if (s.StartsWith("anim_cubos_fps=")) animCubosFps = LeeFluidezAnimacion(s.Substring("anim_cubos_fps=".Length));
                    else if (s.StartsWith("estrellas=")) { int v; if (int.TryParse(s.Substring(10).Trim(), out v)) estrellasDens = Clampf(v / 100f, 0.1f, 1f); }   // cuantas estrellas (%)
                    else if (s.StartsWith("fugaces=")) fugacesNiv = NivelDe(s.Substring(8));     // estrellas fugaces
                    else if (s.StartsWith("nieblas=")) nieblasNiv = NivelDe(s.Substring(8));     // nebulosas y neblina de color
                    else if (s.StartsWith("patron=")) relevoNiv = NivelDe(s.Substring(7));       // relevo de patron cada minuto
                    else if (s.StartsWith("hojeo_ligero=")) hojeoLigero = s.Substring(13).Trim() != "0";   // aligerar mientras se pasa de pagina
                    else if (s.StartsWith("progreso_neon=")) progresoNeon = s.Substring(14).Trim() != "0";
                    else if (s.StartsWith("muro_reposo=")) muroReposo = s.Substring(12).Trim() != "0";
                    else if (s.StartsWith("nebulosas_cine=")) nebulosasCine = s.Substring(15).Trim() != "0";
                    else if (s.StartsWith("vineta_suave=")) vinetaSuave = s.Substring(13).Trim() != "0";
                    else if (s.StartsWith("cielo_media=")) cieloMedia = s.Substring(12).Trim() == "1";      // Performance (PerformanceGpu.cs)
                    else if (s.StartsWith("grano_vineta=")) granoVineta = s.Substring(13).Trim() == "1";
                    else if (s.StartsWith("fondo_capa=")) fondoCapa = s.Substring(11).Trim() == "1";        // G2 (14-10-2026)
                    else if (s.StartsWith("cielo_cuarto=")) cieloCuarto = s.Substring(13).Trim() == "1";    // J2 (14-10-2026)
                    else if (s.StartsWith("sin_grano_perf=")) sinGranoPerf = s.Substring(15).Trim() == "1";
                    else if (s.StartsWith("aurora_sin_suelo=")) auroraSinSuelo = s.Substring(17).Trim() == "1";
                    else if (s.StartsWith("aurora_halo_compacto=")) auroraHaloCompacto = s.Substring(21).Trim() == "1";
                    else if (s.StartsWith("estado_opaco_perf=")) estadoOpacoPerf = s.Substring(18).Trim() == "1";
                    else if (s.StartsWith("aurora_ligera_perf=")) auroraLigeraPerf = s.Substring(19).Trim() == "1";
                    else if (s.StartsWith("reposo_sin_reflejo=")) reposoSinReflejo = s.Substring(19).Trim() == "1";
                    else if (s.StartsWith("reposo_sin_estela=")) reposoSinEstela = s.Substring(18).Trim() == "1";
                    else if (s.StartsWith("corona_compacta=")) coronaCompacta = s.Substring(16).Trim() == "1";
                    else if (s.StartsWith("estado_color_directo=")) estadoColorDirecto = s.Substring(21).Trim() == "1";
                    else if (s.StartsWith("halo_seleccion=")) haloSeleccion = s.Substring(15).Trim() != "0";
                    else if (s.StartsWith("estrellas_finas=")) estrellasFinas = s.Substring(16).Trim() != "0";
                    else if (s.StartsWith("luna_del_cielo=")) lunaDelCielo = s.Substring(15).Trim() != "0";          // el cielo vivo (CieloVivoGpu.cs)
                    else if (s.StartsWith("lluvias_estrellas=")) lluviasEstrellas = s.Substring(18).Trim() != "0";
                    else if (s.StartsWith("fugaz_festejo=")) fugazFestejo = s.Substring(14).Trim() != "0";
                    else if (s.StartsWith("profundidad_pagina=")) profundidadPagina = s.Substring(19).Trim() != "0";
                    else if (s.StartsWith("cielo_por_hora=")) cieloPorHora = s.Substring(15).Trim() != "0";
                    else if (s.StartsWith("reflejo_aurora=")) reflejoAurora = s.Substring(15).Trim() != "0";
                    else if (s.StartsWith("ondas_suaves=")) ondasSuaves = s.Substring(13).Trim() != "0";
                    else if (s.StartsWith("progreso_fluido=")) progresoFluido = s.Substring(16).Trim() != "0";
                    else if (s.StartsWith("estado_expandido=")) estadoExpandido = s.Substring(17).Trim() != "0";
                    else if (s.StartsWith("neon_intenso=")) neonIntenso = s.Substring(13).Trim() != "0";
                    else if (s.StartsWith("estado_transparente=")) estadoTransparente = s.Substring(20).Trim() != "0";
                    else if (s.StartsWith("canciones_transparentes=")) cancionesTransparentes = s.Substring(24).Trim() != "0";
                    else if (s.StartsWith("canciones_cristal=")) cancionesCristal = s.Substring(18).Trim() != "0";
                    else if (s.StartsWith("cola_doce=")) colaDoce = s.Substring(10).Trim() != "0";
                    else if (s.StartsWith("glass_capas=")) glassCapas = s.Substring(12).Trim() != "0";
                    else if (s.StartsWith("luna_activa=")) lunaActiva = s.Substring(12).Trim() != "0";
                    else if (s.StartsWith("paleta_completa=")) paletaCompleta = s.Substring(16).Trim() != "0";
                    else if (s.StartsWith("controles_reposo=")) controlesReposo = s.Substring("controles_reposo=".Length).Trim() != "0";
                    else if (s.StartsWith("luna_realista=")) lunaRealista = s.Substring("luna_realista=".Length).Trim() != "0";
                    else if (s.StartsWith("halo_lunar=")) haloLunar = s.Substring("halo_lunar=".Length).Trim() != "0";
                    else if (s.StartsWith("polvo_lunar=")) polvoLunar = s.Substring("polvo_lunar=".Length).Trim() != "0";
                    else if (s.StartsWith("luna_protagonista=")) lunaProtagonista = s.Substring("luna_protagonista=".Length).Trim() != "0";
                    else if (s.StartsWith("estela_estelar=")) estelaEstelar = s.Substring("estela_estelar=".Length).Trim() != "0";
                    else if (s.StartsWith("estrella_3d=")) estrella3d = s.Substring("estrella_3d=".Length).Trim() != "0";
                    // El pulido (PulidoGpu.cs, 14-10-2026)
                    else if (s.StartsWith("cielo_suave=")) cieloSuave = s.Substring(12).Trim() != "0";
                    else if (s.StartsWith("colores_profundos=")) coloresProfundos = s.Substring(18).Trim() != "0";
                    else if (s.StartsWith("aurora_limpia=")) auroraLimpia = s.Substring(14).Trim() != "0";
                    else if (s.StartsWith("interfaz_tramada=")) interfazTramada = s.Substring(17).Trim() != "0";
                    else if (s.StartsWith("estrella_degradado=")) estrellaDegradado = s.Substring(19).Trim() != "0";
                    else if (s.StartsWith("estrella_refleja=")) estrellaRefleja = s.Substring(17).Trim() != "0";
                    else if (s.StartsWith("estrella_destello=")) estrellaDestello = s.Substring(18).Trim() != "0";
                    else if (s.StartsWith("estrella_borde=")) estrellaBorde = s.Substring(15).Trim() != "0";
                    else if (s.StartsWith("estrella_espejo=")) estrellaEspejo = s.Substring(16).Trim() != "0";
                    else if (s.StartsWith("portada_brillo=")) portadaBrillo = s.Substring(15).Trim() != "0";
                    else if (s.StartsWith("colores_fluidos=")) coloresFluidos = s.Substring("colores_fluidos=".Length).Trim() != "0";
                    else if (s.StartsWith("transiciones_tacto=")) transicionesTacto = s.Substring(19).Trim() != "0";
                    else if (s.StartsWith("cielo_profundo=")) cieloProfundo = s.Substring(15).Trim() != "0";
                    else if (s.StartsWith("cielo_profundo_fuerza=")) nebNaturalFuerza = FuerzaNatural(s.Substring(22));
                    else if (s.StartsWith("aurora_bandas=")) auroraBandas = s.Substring(14).Trim() != "0";
                    // Ctrl+F3 -> Pantalla (PantallaVivaGpu.cs): solo cambian el dibujo por tarjeta grafica.
                    else if (s.StartsWith("portada_enfocada=")) portadaEnfocada = s.Substring("portada_enfocada=".Length).Trim() != "0";
                    else if (s.StartsWith("ficha_disco=")) fichaDisco = s.Substring("ficha_disco=".Length).Trim() != "0";
                    else if (s.StartsWith("pagina_desliza=")) paginaDesliza = s.Substring("pagina_desliza=".Length).Trim() != "0";
                    else if (s.StartsWith("letras_lupa=")) letrasLupa = s.Substring("letras_lupa=".Length).Trim() != "0";
                    // Ctrl+F3 -> Pantalla -> Dentro del disco (DiscoVivoGpu.cs): tambien solo por tarjeta grafica.
                    else if (s.StartsWith("lista_grande=")) listaGrande = s.Substring("lista_grande=".Length).Trim() != "0";
                    else if (s.StartsWith("eq_sonando=")) eqSonando = s.Substring("eq_sonando=".Length).Trim() != "0";
                    else if (s.StartsWith("cola_minutos=")) colaMinutos = s.Substring("cola_minutos=".Length).Trim() != "0";
                    else if (s.StartsWith("vuelo_cola=")) vueloCola = s.Substring("vuelo_cola=".Length).Trim() != "0";
                    // Ctrl+F3 -> Pantalla -> Lo que suena y los creditos (SuenaVivoGpu.cs): tambien solo por tarjeta grafica.
                    else if (s.StartsWith("suena_grande=")) suenaGrande = s.Substring("suena_grande=".Length).Trim() != "0";
                    else if (s.StartsWith("moneda_cae=")) monedaCae = s.Substring("moneda_cae=".Length).Trim() != "0";
                    else if (s.StartsWith("sin_creditos_invita=")) sinCreditosInvita = s.Substring("sin_creditos_invita=".Length).Trim() != "0";
                    else if (s.StartsWith("avisos_claros=")) avisosClaros = s.Substring("avisos_claros=".Length).Trim() != "0";
                    // Ctrl+F3 -> Pantalla -> La atraccion (AtraccionGpu.cs): tambien solo por tarjeta grafica.
                    else if (s.StartsWith("escaparate=")) escaparate = s.Substring("escaparate=".Length).Trim() != "0";
                    else if (s.StartsWith("top_noche=")) topNoche = s.Substring("top_noche=".Length).Trim() != "0";
                    // Ctrl+F3 -> Pantalla -> El estilo (EstiloGpu.cs): tambien solo por tarjeta grafica.
                    else if (s.StartsWith("letra_lejos=")) letraLejos = s.Substring("letra_lejos=".Length).Trim() != "0";
                    else if (s.StartsWith("guia_rojo=")) guiaRojo = s.Substring("guia_rojo=".Length).Trim() != "0";
                    else if (s.StartsWith("asistente_animado=")) asistenteAnimado = s.Substring("asistente_animado=".Length).Trim() != "0";
                    else if (s.StartsWith("textos_deslizantes=")) textosDeslizantes = s.Substring("textos_deslizantes=".Length).Trim() != "0";
                    else if (s.StartsWith("color_genero=")) colorGenero = s.Substring("color_genero=".Length).Trim() != "0";
                    // Ctrl+F3 -> Pantalla -> El buscador (BuscadorPortadasGpu.cs): tambien solo por tarjeta grafica.
                    else if (s.StartsWith("buscador_portadas=")) buscadorPortadas = s.Substring("buscador_portadas=".Length).Trim() != "0";
                    else if (s.StartsWith("caratulas_lod=")) caratulasLod = s.Substring("caratulas_lod=".Length).Trim() != "0";
                    else if (s.StartsWith("caratulas_carga=")) caratulasCarga = PerfilCargaCaratulas(s.Substring("caratulas_carga=".Length));
                    else if (s.StartsWith("caratulas_jpeg=")) caratulasJpeg = s.Substring("caratulas_jpeg=".Length).Trim() == "1";
                    else if (s.StartsWith("disco="))   // tipo de disco: auto (medir), ssd o hdd (Ctrl+F3)
                    {
                        string d = s.Substring(6).Trim().ToLowerInvariant();
                        perfilDisco = (d == "ssd") ? 1 : (d == "hdd" || d == "duro") ? 2 : 0;
                    }
                    else if (s.StartsWith("video_gpu=")) videoGpuOn = s.Substring(10).Trim() != "0";   // interfaz por GPU aunque haya video
                    else if (s.StartsWith("diagnostico=")) { diagOn = s.Substring(12).Trim() != "0"; DiagMemoria = diagOn; }   // bitacora en rocola_diagnostico.txt
                    else if (s.StartsWith("respaldo_dir=")) { string d = s.Substring(13).Trim(); if (d.Length > 0) backupDir = d; }   // 2o destino del respaldo de datos aprendidos
                    // EL MODO NOCHE (volvio el 7-11-2026, Form1.Sonido.cs). noche_db= y noche_compensa= (los de antes) se ignoran: ahora manda noche_pct=.
                    else if (s.StartsWith("noche=")) nocheOn = s.Substring(6).Trim() != "0";
                    else if (s.StartsWith("noche_desde=")) { int v; if (int.TryParse(s.Substring(12).Trim(), out v) && v >= 0 && v <= 23) nocheDesde = v; }
                    else if (s.StartsWith("noche_hasta=")) { int v; if (int.TryParse(s.Substring(12).Trim(), out v) && v >= 0 && v <= 23) nocheHasta = v; }
                    else if (s.StartsWith("noche_pct=")) { int v; if (int.TryParse(s.Substring(10).Trim(), out v)) nochePct = Math.Max(NochePctMin, Math.Min(NochePctMax, v)); }
                    else if (s.StartsWith("noche_desde_22=")) vioNoche22 = s.Substring(15).Trim() == "1";   // la marca del paso de las 23 a las 22 h (17-11-2026): una sola vez
                    else if (s.StartsWith("noche_graves=")) { int v; if (int.TryParse(s.Substring(13).Trim(), out v)) nocheGraves = Math.Max(0, Math.Min(NocheGravesMax, v)); }   // N1: cuanto grave se quita de noche (0 = apagado; de 0 a 12 desde el 20-11-2026)
                    else if (s.StartsWith("noche_graves_8=")) vioGraves8 = s.Substring(15).Trim() == "1";   // la marca del paso de 4 a 8 dB (20-11-2026): una sola vez
                    else if (s.StartsWith("noche_corte=")) { int v; if (int.TryParse(s.Substring(12).Trim(), out v)) nocheCorte = v <= 0 ? 0 : Math.Max(NocheCorteMin, Math.Min(NocheCorteMax, (v + 5) / 10 * 10)); }   // NV2: el corte del grave de noche, en Hz (0 = apagado; a pasos de 10, como su deslizador)
                    else if (s.StartsWith("noche_madrugada=")) nocheMadrugada = s.Substring(16).Trim() != "0";   // NV4: mas bajo de madrugada
                    else if (s.StartsWith("noche_madrugada_desde=")) { int v; if (int.TryParse(s.Substring(22).Trim(), out v) && v >= 0 && v <= 23 && (v >= 22 || v <= 6)) nocheMadDesde = v; }   // de las 22 a las 6 (lo que da su deslizador); otra hora se ignora
                    else if (s.StartsWith("noche_madrugada_pct=")) { int v; if (int.TryParse(s.Substring(20).Trim(), out v)) nocheMadPct = Math.Max(NochePctMin, Math.Min(NochePctMax, v)); }
                    else if (s.StartsWith("noche")) { }   // noche_db=, noche_compensa=: de la version de antes, se ignoran
                    else if (s.StartsWith("saltar_silencios=")) saltaSilencios = s.Substring(17).Trim() != "0";   // saltar los silencios largos (SinSilencios.cs)
                    else if (s.StartsWith("turno=")) turnoOn = s.Substring(6).Trim() != "0";   // el letrero de cuando suena tu cancion
                    else if (s.StartsWith("marca_cola=")) marcaColaOn = s.Substring(11).Trim() != "0";   // el palomito de "ya la pusiste"
                    // Las tres perillas del fondo. Todas pasan por su funcion, que acota: un disparate en el
                    // archivo no puede dejar la pantalla inservible.
                    else if (s.StartsWith("portada_manda=")) portadaManda = PesoPortada(s.Substring(14));
                    else if (s.StartsWith("cielo_azul=")) cieloAzul = AzulCielo(s.Substring(11));
                    else if (s.StartsWith("cielo_negro=")) cieloCorte = CorteCielo(s.Substring(12));
                    else if (s.StartsWith("cielo_aire=")) airePaso = PasoDelAire(s.Substring(11));
                    else if (s.StartsWith("fondo_portada=")) fondoPortadaOn = s.Substring(14).Trim() != "0";   // el fondo toma el tono de la portada
                    else if (s.StartsWith("cola_portadas=")) colaPortadasOn = s.Substring(14).Trim() != "0";   // las portaditas en la capsula de la cola
                    else if (s.StartsWith("relevo=")) relevoOn = s.Substring(7).Trim() != "0";   // la media vuelta del cubito al cambiar de cancion
                    else if (s.StartsWith("luna=")) lunaOn = s.Substring(5).Trim() != "0";
                    else if (s.StartsWith("eq_dueno_billar=")) EqDuenoLee(s.Substring(16), eqDuenoBillar);   // ecualizador del dueno, modo billar (EcualizadorDueno.cs)
                    else if (s.StartsWith("eq_dueno=")) EqDuenoLee(s.Substring(9), eqDuenoNormal);           // ecualizador del dueno, sonido normal: 10 dB separados por ;
                    else if (s.StartsWith("local_auto=")) localAuto = s.Substring(11).Trim() == "1";   // el modo automatico del local (LocalAuto.cs)
                    else if (s.StartsWith("afinado_local=")) LeeAfinado(s.Substring(14));                          // afinar el local con el celular (AfinarLocal.cs)
                    else if (s.StartsWith("afinado_ponderacion=")) afinadoPonderacion = PonderacionDe(s.Substring(20));
                    else if (s.StartsWith("fundido=")) { float v; if (float.TryParse(s.Substring(8).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) crossfadeSec = Clampf(v, 0f, 3f); }   // FUNDIDO entre canciones (segundos)
                    else if (s.StartsWith("dir="))
                    {
                        string d = s.Substring(4).Trim();
                        if (d.Length > 0 && !extraMusicDirs.Contains(d)) extraMusicDirs.Add(d);
                    }
                }
                // La hora de fabrica del modo noche pasa de las 23 a las 22 h (17-11-2026). Las rocolas que guardaron 23 -el valor de fabrica que
                // se escribia siempre- pasan a 22 UNA sola vez (la marca noche_desde_22=1 se guarda siempre); un 23 puesto despues, a mano, se respeta.
                if (!vioNoche22 && nocheDesde == 23) nocheDesde = 22;
                // «Graves de noche» pasa de 4 a 8 dB de fabrica (20-11-2026, NV1 de AUDIO_NOCHE_VECINOS_MODEST_2026-11-20.md). Igual que la hora: el 4
                // guardado -el de fabrica de antes, que se escribia siempre- pasa a 8 UNA vez (la marca noche_graves_8=1 se guarda siempre); un 4 puesto
                // despues, a mano, se respeta, y cualquier otro valor tambien.
                if (!vioGraves8 && nocheGraves == 4) nocheGraves = 8;
            }
            catch { }
        }

        private void SaveConfigPrefs()
        {
            try
            {
                // Con su turno (AjustesVivos.cs): un guardado de detras que llegue tarde no pisa a este.
                EscribeConfigEnTurno(TextoConfig(), System.Threading.Interlocked.Increment(ref configTurno));
            }
            catch { }
        }

        // El archivo de configuracion entero, tal como se escribe. Aparte para poder guardarlo al momento desde Ctrl+F3
        // y para ver si cambio algo sin escribir nada.
        private string TextoConfig()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("gpu=").Append(gpuPrefOn ? "1" : "0").Append("\r\n");
            sb.Append("animacion=").Append(TextoNivel(animNiv)).Append("\r\n");
            sb.Append("espectro=").Append(Math.Round(auroraAmount * 100f)).Append("\r\n");
            sb.Append("tope_fps=").Append(fpsTope).Append("\r\n");
            sb.Append("anim_ondas_fps=").Append(NormalizaFluidezAnimacion(animOndasFps)).Append("\r\n");
            sb.Append("anim_cubos_fps=").Append(NormalizaFluidezAnimacion(animCubosFps)).Append("\r\n");
            sb.Append("estrellas=").Append((int)Math.Round(estrellasDens * 100f)).Append("\r\n");
            sb.Append("fugaces=").Append(TextoNivel(fugacesNiv)).Append("\r\n");
            sb.Append("nieblas=").Append(TextoNivel(nieblasNiv)).Append("\r\n");
            sb.Append("patron=").Append(TextoNivel(relevoNiv)).Append("\r\n");
            sb.Append("hojeo_ligero=").Append(hojeoLigero ? "1" : "0").Append("\r\n");
            sb.Append("progreso_neon=").Append(progresoNeon ? "1" : "0").Append("\r\n");
            sb.Append("muro_reposo=").Append(muroReposo ? "1" : "0").Append("\r\n");
            sb.Append("nebulosas_cine=").Append(nebulosasCine ? "1" : "0").Append("\r\n");
            sb.Append("vineta_suave=").Append(vinetaSuave ? "1" : "0").Append("\r\n");
            sb.Append("cielo_media=").Append(cieloMedia ? "1" : "0").Append("\r\n");
            sb.Append("grano_vineta=").Append(granoVineta ? "1" : "0").Append("\r\n");
            sb.Append("fondo_capa=").Append(fondoCapa ? "1" : "0").Append("\r\n");
            sb.Append("cielo_cuarto=").Append(cieloCuarto ? "1" : "0").Append("\r\n");
            sb.Append("sin_grano_perf=").Append(sinGranoPerf ? "1" : "0").Append("\r\n");
            sb.Append("aurora_sin_suelo=").Append(auroraSinSuelo ? "1" : "0").Append("\r\n");
            sb.Append("aurora_halo_compacto=").Append(auroraHaloCompacto ? "1" : "0").Append("\r\n");
            sb.Append("estado_opaco_perf=").Append(estadoOpacoPerf ? "1" : "0").Append("\r\n");
            sb.Append("aurora_ligera_perf=").Append(auroraLigeraPerf ? "1" : "0").Append("\r\n");
            sb.Append("reposo_sin_reflejo=").Append(reposoSinReflejo ? "1" : "0").Append("\r\n");
            sb.Append("reposo_sin_estela=").Append(reposoSinEstela ? "1" : "0").Append("\r\n");
            sb.Append("corona_compacta=").Append(coronaCompacta ? "1" : "0").Append("\r\n");
            sb.Append("estado_color_directo=").Append(estadoColorDirecto ? "1" : "0").Append("\r\n");
            sb.Append("halo_seleccion=").Append(haloSeleccion ? "1" : "0").Append("\r\n");
            sb.Append("estrellas_finas=").Append(estrellasFinas ? "1" : "0").Append("\r\n");
            sb.Append("luna_del_cielo=").Append(lunaDelCielo ? "1" : "0").Append("\r\n");
            sb.Append("lluvias_estrellas=").Append(lluviasEstrellas ? "1" : "0").Append("\r\n");
            sb.Append("fugaz_festejo=").Append(fugazFestejo ? "1" : "0").Append("\r\n");
            sb.Append("profundidad_pagina=").Append(profundidadPagina ? "1" : "0").Append("\r\n");
            sb.Append("cielo_por_hora=").Append(cieloPorHora ? "1" : "0").Append("\r\n");
            sb.Append("reflejo_aurora=").Append(reflejoAurora ? "1" : "0").Append("\r\n");
            sb.Append("ondas_suaves=").Append(ondasSuaves ? "1" : "0").Append("\r\n");
            sb.Append("progreso_fluido=").Append(progresoFluido ? "1" : "0").Append("\r\n");
            sb.Append("estado_expandido=").Append(estadoExpandido ? "1" : "0").Append("\r\n");
            sb.Append("neon_intenso=").Append(neonIntenso ? "1" : "0").Append("\r\n");
            sb.Append("estado_transparente=").Append(estadoTransparente ? "1" : "0").Append("\r\n");
            sb.Append("canciones_transparentes=").Append(cancionesTransparentes ? "1" : "0").Append("\r\n");
            sb.Append("canciones_cristal=").Append(cancionesCristal ? "1" : "0").Append("\r\n");
            sb.Append("cola_doce=").Append(colaDoce ? "1" : "0").Append("\r\n");
            sb.Append("glass_capas=").Append(glassCapas ? "1" : "0").Append("\r\n");
            sb.Append("luna_activa=").Append(lunaActiva ? "1" : "0").Append("\r\n");
            sb.Append("paleta_completa=").Append(paletaCompleta ? "1" : "0").Append("\r\n");
            sb.Append("controles_reposo=").Append(controlesReposo ? "1" : "0").Append("\r\n");
            sb.Append("luna_realista=").Append(lunaRealista ? "1" : "0").Append("\r\n");
            sb.Append("halo_lunar=").Append(haloLunar ? "1" : "0").Append("\r\n");
            sb.Append("polvo_lunar=").Append(polvoLunar ? "1" : "0").Append("\r\n");
            sb.Append("luna_protagonista=").Append(lunaProtagonista ? "1" : "0").Append("\r\n");
            sb.Append("estela_estelar=").Append(estelaEstelar ? "1" : "0").Append("\r\n");
            sb.Append("estrella_3d=").Append(estrella3d ? "1" : "0").Append("\r\n");
            sb.Append("cielo_suave=").Append(cieloSuave ? "1" : "0").Append("\r\n");
            sb.Append("colores_profundos=").Append(coloresProfundos ? "1" : "0").Append("\r\n");
            sb.Append("aurora_limpia=").Append(auroraLimpia ? "1" : "0").Append("\r\n");
            sb.Append("interfaz_tramada=").Append(interfazTramada ? "1" : "0").Append("\r\n");
            sb.Append("estrella_degradado=").Append(estrellaDegradado ? "1" : "0").Append("\r\n");
            sb.Append("estrella_refleja=").Append(estrellaRefleja ? "1" : "0").Append("\r\n");
            sb.Append("estrella_destello=").Append(estrellaDestello ? "1" : "0").Append("\r\n");
            sb.Append("estrella_borde=").Append(estrellaBorde ? "1" : "0").Append("\r\n");
            sb.Append("estrella_espejo=").Append(estrellaEspejo ? "1" : "0").Append("\r\n");
            sb.Append("portada_brillo=").Append(portadaBrillo ? "1" : "0").Append("\r\n");
            sb.Append("colores_fluidos=").Append(coloresFluidos ? "1" : "0").Append("\r\n");
            sb.Append("transiciones_tacto=").Append(transicionesTacto ? "1" : "0").Append("\r\n");
            sb.Append("cielo_profundo=").Append(cieloProfundo ? "1" : "0").Append("\r\n");
            sb.Append("cielo_profundo_fuerza=").Append((int)Math.Round(nebNaturalFuerza * 100f)).Append("\r\n");
            sb.Append("aurora_bandas=").Append(auroraBandas ? "1" : "0").Append("\r\n");
            sb.Append("portada_enfocada=").Append(portadaEnfocada ? "1" : "0").Append("\r\n");
            sb.Append("ficha_disco=").Append(fichaDisco ? "1" : "0").Append("\r\n");
            sb.Append("pagina_desliza=").Append(paginaDesliza ? "1" : "0").Append("\r\n");
            sb.Append("letras_lupa=").Append(letrasLupa ? "1" : "0").Append("\r\n");
            sb.Append("lista_grande=").Append(listaGrande ? "1" : "0").Append("\r\n");
            sb.Append("eq_sonando=").Append(eqSonando ? "1" : "0").Append("\r\n");
            sb.Append("cola_minutos=").Append(colaMinutos ? "1" : "0").Append("\r\n");
            sb.Append("vuelo_cola=").Append(vueloCola ? "1" : "0").Append("\r\n");
            sb.Append("suena_grande=").Append(suenaGrande ? "1" : "0").Append("\r\n");
            sb.Append("moneda_cae=").Append(monedaCae ? "1" : "0").Append("\r\n");
            sb.Append("sin_creditos_invita=").Append(sinCreditosInvita ? "1" : "0").Append("\r\n");
            sb.Append("avisos_claros=").Append(avisosClaros ? "1" : "0").Append("\r\n");
            sb.Append("escaparate=").Append(escaparate ? "1" : "0").Append("\r\n");
            sb.Append("top_noche=").Append(topNoche ? "1" : "0").Append("\r\n");
            sb.Append("noche=").Append(nocheOn ? "1" : "0").Append("\r\n");   // el modo noche (Form1.Sonido.cs)
            sb.Append("noche_desde=").Append(nocheDesde).Append("\r\n");
            sb.Append("noche_hasta=").Append(nocheHasta).Append("\r\n");
            sb.Append("noche_pct=").Append(nochePct).Append("\r\n");
            sb.Append("noche_desde_22=1\r\n");   // ya paso de 23 a 22 h (se lee en LoadConfigPrefs)
            sb.Append("noche_graves=").Append(nocheGraves).Append("\r\n");   // N1: de noche, menos grave hacia afuera
            sb.Append("noche_graves_8=1\r\n");   // ya paso de 4 a 8 dB (se lee en LoadConfigPrefs)
            sb.Append("noche_corte=").Append(nocheCorte).Append("\r\n");   // NV2: el corte del grave de noche (Hz; 0 = apagado)
            sb.Append("noche_madrugada=").Append(nocheMadrugada ? "1" : "0").Append("\r\n");   // NV4: mas bajo de madrugada
            sb.Append("noche_madrugada_desde=").Append(nocheMadDesde).Append("\r\n");
            sb.Append("noche_madrugada_pct=").Append(nocheMadPct).Append("\r\n");
            sb.Append("letra_lejos=").Append(letraLejos ? "1" : "0").Append("\r\n");
            sb.Append("guia_rojo=").Append(guiaRojo ? "1" : "0").Append("\r\n");
            sb.Append("asistente_animado=").Append(asistenteAnimado ? "1" : "0").Append("\r\n");
            sb.Append("textos_deslizantes=").Append(textosDeslizantes ? "1" : "0").Append("\r\n");
            sb.Append("color_genero=").Append(colorGenero ? "1" : "0").Append("\r\n");
            sb.Append("buscador_portadas=").Append(buscadorPortadas ? "1" : "0").Append("\r\n");
            sb.Append("caratulas_lod=").Append(caratulasLod ? "1" : "0").Append("\r\n");
            sb.Append("caratulas_carga=").Append(caratulasCarga).Append("\r\n");
            sb.Append("caratulas_jpeg=").Append(caratulasJpeg ? "1" : "0").Append("\r\n");
            sb.Append("disco=").Append(perfilDisco == 1 ? "ssd" : perfilDisco == 2 ? "hdd" : "auto").Append("\r\n");
            sb.Append("video_gpu=").Append(videoGpuOn ? "1" : "0").Append("\r\n");
            sb.Append("diagnostico=").Append(diagOn ? "1" : "0").Append("\r\n");
            if (!string.IsNullOrEmpty(backupDir)) sb.Append("respaldo_dir=").Append(backupDir).Append("\r\n");
            sb.Append("saltar_silencios=").Append(saltaSilencios ? "1" : "0").Append("\r\n");
            sb.Append("turno=").Append(turnoOn ? "1" : "0").Append("\r\n");
            sb.Append("marca_cola=").Append(marcaColaOn ? "1" : "0").Append("\r\n");
            sb.Append("portada_manda=").Append(Math.Round(portadaManda * 100f)).Append("\r\n");
            sb.Append("cielo_azul=").Append(Math.Round(cieloAzul * 100f)).Append("\r\n");
            sb.Append("cielo_negro=").Append(Math.Round(cieloCorte * 100f)).Append("\r\n");
            sb.Append("cielo_aire=").Append(airePaso).Append("\r\n");
            sb.Append("fondo_portada=").Append(fondoPortadaOn ? "1" : "0").Append("\r\n");
            sb.Append("cola_portadas=").Append(colaPortadasOn ? "1" : "0").Append("\r\n");
            sb.Append("relevo=").Append(relevoOn ? "1" : "0").Append("\r\n");
            sb.Append("luna=").Append(lunaOn ? "1" : "0").Append("\r\n");
            sb.Append("eq_dueno=").Append(EqDuenoTexto(eqDuenoNormal)).Append("\r\n");
            sb.Append("eq_dueno_billar=").Append(EqDuenoTexto(eqDuenoBillar)).Append("\r\n");
            sb.Append("local_auto=").Append(localAuto ? "1" : "0").Append("\r\n");   // ROCOLA OS g560: (XP) sb.Append("local_auto=").Append(LocalAutoAGuardar ? "1" : "0").Append("\r\n");   // durante «Comparar a ciegas», el de antes (CompararCiegas.cs) — el modo billar (la B de la cadena nueva) se guarda tal cual: «Comparar a ciegas» se borro con la cadena vieja (28-11-2026)
            sb.Append("fundido=").Append(crossfadeSec.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)).Append("\r\n");
            for (int i = 0; i < extraMusicDirs.Count; i++) sb.Append("dir=").Append(extraMusicDirs[i]).Append("\r\n");
            return sb.ToString();
        }

        // ===================== NIVELADO DE VOLUMEN (rocola_volumen.txt) =====================
        // Una linea por cancion: "<rms>|<ruta>". El RMS integrado se mide al oirse la cancion y se guarda para que
        // la proxima vez suene al mismo nivel que las demas. Archivo chico (una linea por cancion oida).
        // ================== GUARDAR SIN PERDER NADA SI SE VA LA LUZ ==================
        //
        // Todo lo que la rocola guarda -los creditos y la cola, el volumen medido de cada cancion, lo mas
        // sonado, los ajustes, las teclas, la biblioteca- se escribia con "abre el archivo, VACIALO entero y
        // vuelve a llenarlo". Entre el vaciado y el llenado el archivo esta vacio; y ademas Windows no baja
        // lo escrito al disco al momento, se lo guarda en memoria y lo escribe cuando le viene bien, que
        // pueden ser segundos. Si en ese rato se va la luz -y en un bar se va-, el archivo se queda vacio o
        // a medias, y lo que habia dentro ya no vuelve.
        //
        // Lo mas feo es que el archivo de CREDITOS Y COLA existe justamente para sobrevivir a un corte de
        // luz. Y al arrancar con ese archivo roto la rocola no se queja: se queda tan tranquila con cero
        // creditos y sin cola. O sea que el dinero del cliente desaparece sin que nadie sepa por que.
        // Detras van tambien horas de trabajo: el volumen medido de toda la biblioteca se mide una vez y
        // tarda horas; perder ese archivo es volver a empezar.
        //
        // Ahora se escribe en un archivo APARTE, se obliga a Windows a bajarlo al disco de verdad, y solo
        // entonces se pone en el sitio del bueno de un tiron. Pase lo que pase, en el disco queda siempre un
        // archivo COMPLETO: el nuevo si dio tiempo, y el de antes si no. Y el de antes se conserva como
        // copia (.bak) por si el bueno se estropeara por cualquier otro motivo.
        // EN LINUX: aqui XP declara FlushFileBuffers de kernel32 (que baja al disco lo que Windows tiene en memoria). En Linux es fsync, y .NET
        // lo hace con FileStream.Flush(true): cada sitio lo llama directo.
        // El respaldo exige que Windows confirme que esta en el disco. Si la llamada no existe en el sistema (no es Windows: las pruebas en
        // Linux) basta el Flush que ya se hizo; en Windows, si falla, sigue siendo un error (28-10-2026).
        private static bool RespaldoEnDisco(FileStream fs)
        {
            // EN LINUX: (return FlushFileBuffers(handle), que dice si Windows lo confirmo) Flush(true) hace fsync y, si falla, lanza
            // IOException: eso es «no confirmado» (false). La llamada siempre existe en Linux (lo de EntryPointNotFound y DllNotFound, que XP
            try { fs.Flush(true); return true; } catch (IOException) { return false; }   // atiende para las pruebas fuera de Windows, no llega); un sistema de archivos que no sabe hacer fsync no es un fallo (.NET lo deja / pasar), como XP con la llamada que no esta.
        }

        // UN CANDADO POR ARCHIVO. Dos hilos guardando EL MISMO archivo a la vez se pisarian el archivo de
        // paso y dejarian el bueno hecho un lio. Pasaba de verdad con las estadisticas, que tienen dos
        // escritores: uno de fondo cada tanto y otro al cerrar la rocola. El candado va AQUI DENTRO y no en
        // cada sitio que guarda, para que no dependa de que alguien se acuerde de ponerlo. Es POR ARCHIVO,
        // asi que guardar el volumen de la biblioteca -que es grande- no hace esperar a los creditos.
        private static readonly Dictionary<string, object> candados = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        // Todos los volcados de datos que salen al ThreadPool pasan por aqui. Al cerrar se espera a que
        // terminen: un hilo de fondo no mantiene vivo el proceso y antes podia quedar la ultima medida a
        // medio camino. El candado evita la carrera Reset/Set cuando un trabajo diminuto termina enseguida.
        private readonly object dataWritesLock = new object();
        private readonly System.Threading.ManualResetEvent dataWritesIdle = new System.Threading.ManualResetEvent(true);
        private int dataWritesPending;
        private void WaitDataWrites(int milliseconds)
        {
            try { dataWritesIdle.WaitOne(milliseconds, false); } catch { }
        }
        // Como maximo un escritor activo y una instantanea pendiente por tabla.
        // El trabajador sigue registrado en el drenaje de cierre mientras queden solicitudes.
        private sealed class GuardadoReciente { public Action Pending; public bool Running; }
        private void GuardaUltimo(GuardadoReciente slot, Action work)
        {
            lock (slot)
            {
                slot.Pending = work;
                if (slot.Running) return;
                slot.Running = true;
            }
            QueueDataWrite(delegate (object ignored)
            {
                while (true)
                {
                    Action next;
                    lock (slot)
                    {
                        next = slot.Pending; slot.Pending = null;
                        if (next == null) { slot.Running = false; return; }
                    }
                    try { next(); } catch { }
                }
            });
        }

        private static object CandadoDe(string ruta)
        {
            lock (candados)
            {
                object c;
                if (!candados.TryGetValue(ruta, out c)) { c = new object(); candados[ruta] = c; }
                return c;
            }
        }

        private static void EscribeSeguro(string ruta, string texto)
        {
            lock (CandadoDe(ruta)) EscribeSeguroYa(ruta, texto);
        }

        private static void EscribeSeguroYa(string ruta, string texto)
        {
            string tmp = ruta + ".tmp", bak = ruta + ".bak";
            // MISMOS BYTES que antes: UTF-8 sin marca al principio, que es lo que escribia File.WriteAllText.
            // Si cambiara, todo lo guardado hasta hoy dejaria de leerse igual.
            byte[] datos = new UTF8Encoding(false).GetBytes(texto);
            using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                fs.Write(datos, 0, datos.Length);
                fs.Flush();
                // Flush solo deja lo escrito en la memoria de Windows. Esto lo baja al disco de verdad, que
                // es lo unico que sobrevive a un corte de luz. Si el sistema no tiene esta llamada (o no es
                // Windows), se sigue adelante: se pierde la garantia dura, no el resto.
                try { fs.Flush(true); } catch { }   // EN LINUX: (FlushFileBuffers de kernel32) Flush(true): fsync del archivo, que lo baja al disco de verdad
            }
            PublicaGuardadoSeguro(ruta, tmp, bak);
        }

        // UN GUARDADO CORTADO A MEDIAS. Donde File.Replace no se puede (una memoria FAT32, o el archivo bloqueado un
        // instante por un antivirus), el cambio de abajo va en dos pasos: el bueno pasa a .bak y el nuevo a su sitio. Si
        // la luz se va entre los dos, o el segundo falla, el bueno queda SOLO como .bak. Casi ningun lector miraba ahi
        // (solo el estado, la integrada y lo de esta noche): la rocola arrancaba con esa tabla VACIA, el primer guardado
        // entero de la sesion (DiarioTablas.cs) la dejaba asi y el siguiente se llevaba tambien la copia. Horas de
        // medidas, los ajustes o las teclas, perdidos. Por eso, antes de leer nada al arrancar, la copia vuelve a su
        // sitio (copiada: la .bak se queda como estaba). El estado no entra: su lector ya mira la copia, y ahi que el
        // archivo no este quiere decir algo (ver BorraSeguro).
        private void RecuperaGuardadosCortados()
        {
            string[] rutas = { ConfigFile, KeysFile(), LoudFile(), EqFile(), IntegFile(), LibStatsFile(), LibCacheFile(),
                               LetterTintFile(), DurFastFile(), RutaDatos("rocola_incompatibles.txt") };   // ROCOLA OS g598: (XP) LetterTintFile(), IaDoneFile(), DeepDoneFile(), DurFastFile(), RutaDatos("rocola_incompatibles.txt"), FuentesFile() }; — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
            for (int i = 0; i < rutas.Length; i++)
            {
                string bak = rutas[i] + ".bak";
                try
                {
                    if (File.Exists(rutas[i]) || !File.Exists(bak)) continue;
                    File.Copy(bak, rutas[i]);
                    LogError("Guardado cortado: " + Path.GetFileName(rutas[i]) + " recuperado de su copia", null);   // que se sepa que paso
                }
                catch (Exception ex) { LogError("Guardado cortado: no se pudo recuperar " + Path.GetFileName(rutas[i]), ex); }   // se arranca como antes, sin tocar la copia
            }
        }

        private static void PublicaGuardadoSeguro(string ruta, string tmp, string bak)
        {
            // La captura no espera al formato/Flush ni al reemplazo: mientras este cambia el nombre,
            // conserva un handle del original. El candado corto se suelta antes de tocar el disco.
            using (ProteccionRespaldo cambio = ProtegeRespaldo(ruta))
            {
                if (File.Exists(ruta))
                {
                    // Replace cambia el archivo de un tiron y deja el anterior como copia. En memorias USB
                    // (FAT32) no existe, asi que ahi se hace a mano.
                    try { File.Replace(tmp, ruta, bak, true); return; }
                    catch { }
                    try { if (File.Exists(bak)) File.Delete(bak); } catch { }
                    // Si no se pudo conservar el original, ABORTAR: nunca borrarlo para forzar el reemplazo.
                    File.Move(ruta, bak);
                }
                File.Move(tmp, ruta);
            }
        }

        // Escritura acotada por registros; no publica si falla o queda obsoleta.
        private static bool EscribeFlujoSeguro(string ruta, Func<TextWriter, bool> escribe, Func<bool> vigente)
        {
            lock (CandadoDe(ruta))
            {
                if (vigente != null && !vigente()) return false;
                string tmp = ruta + ".tmp";
                bool creado = false, listo = false;
                try
                {
                    using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        creado = true;
                        using (StreamWriter writer = new StreamWriter(fs, new UTF8Encoding(false), 4096))
                        {
                            if (!escribe(writer) || (vigente != null && !vigente())) return false;
                            writer.Flush(); fs.Flush();
                            try { fs.Flush(true); } catch { }   // EN LINUX: (FlushFileBuffers de kernel32) Flush(true): fsync del archivo, que lo baja al disco de verdad
                        }
                    }
                    if (vigente != null && !vigente()) return false;
                    // Fallo al reemplazar: conservar el temporal COMPLETO para recuperacion, como antes.
                    listo = true;
                    PublicaGuardadoSeguro(ruta, tmp, ruta + ".bak");
                    return true;
                }
                finally { if (creado && !listo) { try { File.Delete(tmp); } catch { } } }
            }
        }

        // Anade lineas sin dejarlas solamente en la cache de Windows. Se usa para los indices crecientes
        // (IA, repaso a fondo y duraciones), que no conviene reescribir enteros por cada cancion.
        private static long UltimoLfAnexo(Stream origen)
        {
            // Solo para un final incompleto. Buscar por bloques evita un seek/ReadByte por caracter
            // si un apagon dejo una cola larga. No interpreta texto ni cambia el ultimo LF elegido.
            byte[] bloque = new byte[65536];
            long hasta = origen.Length;
            while (hasta > 0)
            {
                int cuantos = (int)Math.Min(bloque.Length, hasta);
                long desde = hasta - cuantos;
                origen.Position = desde;
                int leidos = 0;
                while (leidos < cuantos)
                {
                    int n = origen.Read(bloque, leidos, cuantos - leidos);
                    if (n == 0) throw new IOException("El anexo original se trunco al comprobar su cola");
                    leidos += n;
                }
                for (int i = cuantos - 1; i >= 0; i--)
                    if (bloque[i] == (byte)'\n') return desde + i + 1;
                hasta = desde;
            }
            return 0;
        }
        private static void AnexaSeguro(string ruta, string texto)
        {
            if (string.IsNullOrEmpty(texto)) return;
            byte[] datos = new UTF8Encoding(false).GetBytes(texto);
            lock (CandadoDe(ruta))
            {
                long valido = 0; bool reparar = false;
                try
                {
                    using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        valido = fs.Length;
                        if (valido > 0)
                        {
                            long pos = valido - 1; fs.Position = pos;
                            if (fs.ReadByte() != (byte)'\n')
                            {
                                reparar = true;
                                valido = UltimoLfAnexo(fs);
                            }
                        }
                    }
                }
                catch (FileNotFoundException) { }
                if (reparar)
                {
                    // Nunca truncar el original: una captura de respaldo puede seguir leyendo esa generacion.
                    // Solo el final corrupto exige este volcado; los anexos sanos siguen siendo O(tanda).
                    string tmp = ruta + ".tmp";
                    using (FileStream input = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (FileStream output = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buffer = new byte[65536]; long faltan = valido;
                        while (faltan > 0)
                        {
                            int n = input.Read(buffer, 0, (int)Math.Min(buffer.Length, faltan));
                            if (n == 0) throw new IOException("El anexo original se trunco durante su reparacion");
                            output.Write(buffer, 0, n); faltan -= n;
                        }
                        output.Write(datos, 0, datos.Length); output.Flush();
                        try { output.Flush(true); } catch { }   // EN LINUX: (FlushFileBuffers de kernel32) Flush(true): fsync del archivo, que lo baja al disco de verdad
                    }
                    PublicaGuardadoSeguro(ruta, tmp, ruta + ".bak");
                    return;
                }
                using (ProteccionRespaldo cambio = ProtegeRespaldo(ruta))
                using (FileStream fs = new FileStream(ruta, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read))
                {
                    fs.Position = fs.Length;
                    fs.Write(datos, 0, datos.Length);
                    fs.Flush();
                    try { fs.Flush(true); } catch { }   // EN LINUX: (FlushFileBuffers de kernel32) Flush(true): fsync del archivo, que lo baja al disco de verdad
                }
            }
        }

        // Guarda en segundo plano, con la cuenta de pendientes (el cierre espera a que acabe). Lo usa lo mas pedido esta
        // noche (AtraccionGpu.cs).
        private void GuardaDetras(System.Action trabajo) { QueueDataWrite(delegate (object ignorado) { trabajo(); }); }

        // Lee un archivo guardado con EscribeSeguro. Si el bueno falta o quedo vacio -un corte de luz de los
        // de antes, o un disco con problemas- se lee la copia. Devuelve null si no hay nada que leer.
        private static string[] LeeLineasSeguro(string ruta)
        {
            try { if (File.Exists(ruta)) { string[] L = File.ReadAllLines(ruta); if (L.Length > 0) return L; } } catch { }
            try { if (File.Exists(ruta + ".bak")) { string[] L = File.ReadAllLines(ruta + ".bak"); if (L.Length > 0) return L; } } catch { }
            return null;
        }

        // BORRAR UN GUARDADO ES BORRARLO ENTERO. Como cada guardado deja una copia al lado, borrar solo el
        // archivo bueno no borra nada: la lectura de arriba encuentra la copia y lo resucita. Paso de verdad
        // con el archivo de estado, donde "que no exista" es la senal de que la rocola se cerro a proposito:
        // se borraba el bueno, sobrevivia la copia, y al dia siguiente reaparecian los creditos y la cola.
        //
        // El ORDEN importa. Primero la copia y el de paso, y el bueno al final: si se fuera la luz a mitad de
        // esto, lo que queda es el archivo bueno -o sea, se reanuda, que es lo que hace la rocola ante un
        // apagon de toda la vida-, nunca una copia suelta capaz de resucitar sola.
        private static void BorraSeguro(string ruta)
        {
            lock (CandadoDe(ruta))
            {
                try { File.Delete(ruta + ".bak"); } catch { }
                try { File.Delete(ruta + ".tmp"); } catch { }
                try { File.Delete(ruta); } catch { }
            }
        }

        // Tabla de huellas tonales (d0;d1;...;d7|ruta). Perdida o rota no rompe nada: se re-aprende oyendo.
        private void LoadEqCache()
        {
            try { if (!ReadEqCache(EqFile(), eqCache, ref eqCacheVer)) return; } catch { }
            EnsureEqAverage();
        }

        private static bool ReadEqCache(string f, Dictionary<string, float[]> eqCache, ref int eqCacheVer)
        {
            try
            {
                if (!File.Exists(f)) return false;
                using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (TextReader reader = LeeLineasSanas(fs))   // solo lineas enteras (DiarioTablas.cs)
                    ReadEqCacheRecords(reader, eqCache, ref eqCacheVer);
            }
            catch { }
            return true;
        }

        // Preparar por registros sin conservar todas las lineas. Un fallo de lectura
        // antes de EOF descarta pending: ninguna tabla de destino recibe una carga parcial.
        private static void ReadEqCacheRecords(TextReader reader, Dictionary<string, float[]> eqCache, ref int eqCacheVer)
        {
            Dictionary<string, float[]> pending = new Dictionary<string, float[]>(eqCache.Comparer);
            int updates = FillEqCacheRecords(reader, pending);
            foreach (KeyValuePair<string, float[]> item in pending) eqCache[item.Key] = item.Value;
            eqCacheVer += updates;
        }

        // Solo para una tabla privada que todavia no se ha publicado.
        private static int FillEqCacheRecords(TextReader reader, Dictionary<string, float[]> pending)
        {
            int updates = 0;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int bar = line.IndexOf('|');
                if (bar <= 0 || bar >= line.Length - 1) continue;
                float[] c = ReadEqValues(line, bar);
                if (c != null) { pending[Pool(line.Substring(bar + 1))] = c; updates++; }
            }
            return updates;
        }

        // Un numero de verdad (ni NaN ni infinito): lo unico que se guarda en las tablas y lo unico que se lee de ellas.
        private static bool Finito(float v) { return v - v == 0f; }
        private static bool Finitos(float[] c) { if (c == null) return false; for (int i = 0; i < c.Length; i++) if (c[i] - c[i] != 0f) return false; return true; }

        private static float[] ReadEqValues(string line, int bar)
        {
            int parts = 1;
            for (int i = 0; i < bar; i++) if (line[i] == ';') parts++;
            if (parts < 8 || parts > EqLen) return null;   // misma admision de formatos antiguos
            float[] values = new float[EqLen];   // los campos ausentes conservan +0
            int start = 0;
            for (int b = 0; b < parts; b++)
            {
                int end = line.IndexOf(';', start, bar - start);
                if (end < 0) end = bar;
                if (!float.TryParse(line.Substring(start, end - start), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out values[b]) || !Finito(values[b])) return null;   // NaN o infinito: fila rota
                start = end + 1;
            }
            return values;   // sin copiar toda la cabecera ni crear un array de subcadenas
        }

        // El OBJETIVO del EQ automatico. Antes era el promedio de TODA la biblioteca, y ahi estaba el problema:
        // si la mitad de tus canciones son MP3 flojos sin agudos, ese promedio viene apagado y el EQ estaba
        // empujando a TODAS hacia esa mediocridad, incluso a las que llegaron completas. Ahora el objetivo se
        // saca SOLO de las canciones sanas -las que conservan sus agudos, que es justo lo que el DSEE ya sabe
        // detectar-, asi que el objetivo pasa de ser "el promedio de lo que tengo" a "como suena lo que esta
        // bien grabado". Si no hay suficientes sanas (biblioteca entera de baja calidad) se usan todas, como antes.
        private const float EqSanaHz = 19300f;   // mismo umbral con el que el DSEE da una cancion por completa
        private void RememberEqAverage()
        {
            eqAverageSource = eqCache; eqAverageVersion = eqCacheVer;
            eqAverageCount = eqCache.Count; eqAverageReady = true;
        }
        private void EnsureEqAverage()
        {
            if (eqAverageReady && object.ReferenceEquals(eqAverageSource, eqCache)
                && eqAverageVersion == eqCacheVer && eqAverageCount == eqCache.Count) return;
            RecomputeEqAvg();
        }
        private void RecomputeEqAvg()
        {
            ComputeEqAverage(eqCache, ref eqAvg, ref eqAvgSanas, ref eqAvgSoloSanas);
            RememberEqAverage();   // solo despues de completar el calculo, nunca si lanza una excepcion
        }

        private static void ComputeEqAverage(Dictionary<string, float[]> eqCache, ref float[] eqAvg, ref int eqAvgSanas, ref bool eqAvgSoloSanas)
        {
            if (eqCache.Count < 10) { eqAvg = null; eqAvgSanas = 0; return; }
            float[] avg = new float[8]; int n = 0;
            foreach (KeyValuePair<string, float[]> kv in eqCache)
                if (kv.Value[EqFingerprint] == EqVersionOriginal && kv.Value[EqCut] >= EqSanaHz) { for (int b = 0; b < 8; b++) avg[b] += kv.Value[b]; n++; }
            eqAvgSoloSanas = (n >= 10);
            if (!eqAvgSoloSanas)   // aun no hay bastantes sanas medidas: se usa todo, como se hacia antes
            {
                for (int b = 0; b < 8; b++) avg[b] = 0f;
                n = 0;
                foreach (KeyValuePair<string, float[]> kv in eqCache) if (kv.Value[EqFingerprint] == EqVersionOriginal) { for (int b = 0; b < 8; b++) avg[b] += kv.Value[b]; n++; }
            }
            if (n < 10) { eqAvg = null; eqAvgSanas = 0; return; }
            for (int b = 0; b < 8; b++) avg[b] /= n;
            eqAvg = avg; eqAvgSanas = n;
        }








        private void LoadLoudCache()
        {
            try { ReadLoudCache(LoudFile(), loudCache, durCache); } catch { }
        }

        private static void ReadLoudCache(string f, Dictionary<string, float> loudCache, Dictionary<string, float> durCache)
        {
            try
            {
                if (!File.Exists(f)) return;
                using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (TextReader reader = LeeLineasSanas(fs))   // solo lineas enteras (DiarioTablas.cs)
                    ReadLoudCacheRecords(reader, loudCache, durCache);
            }
            catch { }
        }




        // Todas las raices de musica que EXISTEN ahora: la carpeta "musica" principal + las agregadas con Ctrl+F2.
        // Una carpeta esta DENTRO de otra (o es la misma). Compara por tramos completos, asi "musica2" NO
        // cuenta como dentro de "musica".
        private static bool PathInside(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            string x = a.TrimEnd('\\', '/'), y = b.TrimEnd('\\', '/');
            if (string.Equals(x, y, StringComparison.OrdinalIgnoreCase)) return true;
            return x.Length > y.Length + 1
                && x.StartsWith(y, StringComparison.OrdinalIgnoreCase)
                && (x[y.Length] == '\\' || x[y.Length] == '/');
        }

        private List<string> AllMusicRoots()
        {
            // Primero, todas las que EXISTEN ahora mismo. Las que no existen -un disco desconectado- no se
            // tiran de la configuracion: siguen guardadas y vuelven solas cuando el disco reaparezca.
            List<string> cand = new List<string>();
            try { if (Directory.Exists(MusicFolder)) cand.Add(MusicFolder); } catch { }
            for (int i = 0; i < extraMusicDirs.Count; i++)
            {
                try { if (Directory.Exists(extraMusicDirs[i])) cand.Add(extraMusicDirs[i]); } catch { }
            }
            // Y ahora se sueltan las que estan DENTRO de otra. Mirar las dos escanearia lo mismo dos veces y
            // cada cancion saldria duplicada en las listas, el buscador y las estadisticas.
            //
            // LA QUE SE SUELTA ES LA DE DENTRO, no la de fuera. Antes era al reves -se quedaba la primera de
            // la lista, que es siempre "musica"-, y eso hacia inutil lo mas normal de todo: decirle a la
            // rocola "la musica esta en ESTE disco". El disco contiene a "musica", asi que el disco entero se
            // soltaba y se seguia mirando solo la carpetita de siempre. Mirar la de fuera ya cubre a la de
            // dentro; al reves no.
            List<string> roots = new List<string>();
            for (int i = 0; i < cand.Count; i++)
            {
                bool dentroDeOtra = false;
                for (int j = 0; j < cand.Count && !dentroDeOtra; j++)
                {
                    if (j == i) continue;
                    // Si son la MISMA carpeta, cada una esta "dentro" de la otra: se queda la primera.
                    if (PathInside(cand[i], cand[j]) && (!PathInside(cand[j], cand[i]) || j < i)) dentroDeOtra = true;
                }
                if (!dentroDeOtra) roots.Add(cand[i]);
            }
            return roots;
        }

        // POR QUE UNA CARPETA NO SE PUEDE AGREGAR, en palabras -o nada, si se puede-.
        //
        // Esto vivia dentro del boton "Agregar carpeta..." de la ventana, donde ninguna prueba lo alcanzaba,
        // y tenia dos fallos que juntos impedian lo mas normal: elegir el disco entero.
        //
        //   - Se comparaba contra la carpeta "musica" del programa EXISTIERA O NO. Y el disco donde esta el
        //     programa siempre la contiene, asi que elegir el disco entero contestaba siempre "esa carpeta ya
        //     esta incluida"... hasta cuando esa carpeta no existia y no se estaba escaneando nada.
        //   - Y se rechazaba tambien cuando la carpeta nueva CONTENIA a una que ya estaba, que es justo el
        //     caso bueno: ahi lo que toca es quedarse con la de fuera (ver AllMusicRoots).
        //
        // Lo que si se sigue rechazando es lo que de verdad duplicaria musica: la misma carpeta otra vez, o
        // una metida DENTRO de otra que ya esta.
        private string PorQueNoSePuedeAgregar(string p)
        {
            if (string.IsNullOrEmpty(p)) return "Esa carpeta no vale.";
            try { if (!Directory.Exists(p)) return "Esa carpeta no existe (o el disco no esta conectado)."; }
            catch { return "No se puede leer esa carpeta."; }
            List<string> yaEstan = AllMusicRoots();
            for (int i = 0; i < yaEstan.Count; i++)
            {
                if (!PathInside(p, yaEstan[i])) continue;
                return PathInside(yaEstan[i], p)
                     ? "Esa carpeta ya esta incluida."
                     : "Esa carpeta ya esta dentro de \"" + yaEstan[i] + "\", que ya esta incluida.";
            }
            return null;
        }



        // Ctrl+F2: GESTOR VISUAL de carpetas de musica. Lista la principal ("musica", fija) y las ADICIONALES
        // (pueden estar en otros discos, SSD/HDD); permite AGREGAR y QUITAR. Los cambios se guardan al cerrar
        // y disparan UN solo re-escaneo. Es una herramienta de mantenimiento (requiere teclado/mouse): el
        // cursor se muestra solo mientras el gestor esta abierto y el vigia de foco queda en pausa.
        // EL RENGLON DE CADA CARPETA EN LA LISTA.
        //
        // El aviso de que una carpeta NO ESTA va DELANTE, no detras. Las rutas son largas -en la maquina del
        // bar, muy largas- y la lista las corta por la derecha, asi que un aviso puesto al final se queda
        // fuera de la pantalla justo cuando mas falta hace. Se vio en una foto de la ventana abriendose sola
        // por falta de musica: se leia la ruta entera y el "(NO EXISTE)" no aparecia por ningun lado.
        private static string RenglonDeCarpeta(string ruta, bool principal, bool existe)
        {
            string aviso = existe ? "" : (principal ? "(NO EXISTE)  " : "(no disponible)  ");
            return aviso + ruta + (principal ? "   [principal - fija]" : "");
        }

        private void ShowMusicDirManager() { ShowMusicDirManager(false); }
        private void ShowMusicDirManager(bool porFaltaDeMusica)
        {
            if (searchOpen) CloseSearch();
            bool wasMaint = maintMode;
            maintMode = true;   // pausa el vigia de foco: el dialogo modal necesita quedarse al frente
            gestorAbierto = true;   // mientras este abierto, que no se pida abrirlo otra vez (ver PideElegirMusica)
            bool changed = false;
            try
            {
                PantallaRocola.EnsenaFlecha();   // EN LINUX: Cursor.Show(): ShowCursor(TRUE), la cuenta de la flecha (Cursor.cs:611-614)
                using (Rocola.Nativo.Letra fUi = Rocola.Nativo.Letra.EnPuntos(Rocola.Nativo.Letras.SinRemates, 10f))   // EN LINUX: new Font(FontFamily.GenericSansSerif, 10f): la generica sin remates de XP (Microsoft Sans Serif) de 10 puntos, como letra nativa (la de la hoja)
                using (Hoja dlg = new Hoja(MarcoXp.Dialogo))   // EN LINUX: new Form(): una hoja de la pantalla de la rocola (Nativo/Hoja.cs); MarcoXp.Dialogo es el FixedDialog y el CenterParent de abajo
                {
                    dlg.Text = "Rocola - Carpetas de musica";
                    // EN LINUX: (XP) dlg.FormBorderStyle = FormBorderStyle.FixedDialog; el marco de dialogo de XP (barra de 26 y borde de 3) lo da MarcoXp.Dialogo
                    // EN LINUX: (XP) dlg.MaximizeBox = false; dlg.MinimizeBox = false; dlg.ShowInTaskbar = false; dlg.ShowIcon = false; MarcoXp.Dialogo es asi (y en Rocola OS no hay barra de tareas)
                    // EN LINUX: (XP) dlg.StartPosition = FormStartPosition.CenterParent; una hoja con MarcoXp.Dialogo se centra en su duena al ensenarse modal (CenterToParent)
                    dlg.ClientSize = new Size(640, 372);
                    dlg.BackColor = Color.FromArgb(14, 18, 42);
                    dlg.Font = fUi;

                    Rotulo info = new Rotulo();   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs), el texto de GDI de una etiqueta de WinForms
                    info.SetBounds(14, 10, 612, 42);
                    info.BackColor = Color.Transparent;
                    info.ForeColor = Color.FromArgb(205, 214, 238);
                    // Cuando se abre SOLA es porque no hay ni una cancion, y quien esta delante tiene que
                    // saber por que le salio esta ventana y que se espera de el. Abierta a mano (Ctrl+F2) el
                    // texto de siempre.
                    info.Text = porFaltaDeMusica
                        ? "NO ENCONTRE MUSICA. Pulsa \"Agregar carpeta...\" y elige donde esta: puede ser una carpeta, o el disco entero. Si la musica esta en un disco aparte, conectalo antes."
                        : "La carpeta 'musica' (junto al programa) siempre se incluye. Aqui puedes agregar o quitar carpetas ADICIONALES, incluso de otros discos (SSD/HDD).";

                    ListaXp list = new ListaXp();   // EN LINUX: ListBox -> ListaXp (Nativo/ListaXp.cs)
                    list.SetBounds(14, 58, 612, 230);
                    list.BackColor = Color.FromArgb(24, 30, 62);
                    list.ForeColor = Color.White;
                    list.BorderStyle = BordeXp.FixedSingle;   // EN LINUX: BorderStyle -> BordeXp, los mismos nombres (la linea negra de WS_BORDER)
                    list.IntegralHeight = false;
                    list.HorizontalScrollbar = true;   // las rutas son largas: que se puedan leer enteras

                    BotonXp bAdd = new BotonXp(), bDel = new BotonXp(), bOk = new BotonXp();   // EN LINUX: Button -> BotonXp (Nativo/BotonXp.cs)
                    bAdd.Text = "Agregar carpeta..."; bAdd.SetBounds(14, 300, 180, 36);
                    bDel.Text = "Quitar seleccionada"; bDel.SetBounds(202, 300, 180, 36);
                    bOk.Text = "Listo"; bOk.SetBounds(530, 300, 96, 36);
                    BotonXp[] bs = { bAdd, bDel, bOk };   // EN LINUX: Button -> BotonXp
                    for (int i = 0; i < bs.Length; i++)
                    {
                        bs[i].FlatStyle = EstiloBoton.Flat;   // EN LINUX: FlatStyle -> EstiloBoton, los mismos nombres (el boton plano de ButtonFlatAdapter)
                        bs[i].FlatAppearance.BorderColor = Color.FromArgb(90, 110, 170);
                        bs[i].BackColor = Color.FromArgb(34, 44, 86);
                        bs[i].ForeColor = Color.White;
                    }

                    // Rellena la lista: [0] = principal (fija); debajo las adicionales, marcando las no disponibles
                    // (disco desconectado): esas siguen guardadas y vuelven solas cuando el disco reaparezca.
                    Action refresh = delegate
                    {
                        list.Items.Clear();
                        string main = MusicFolder;
                        bool mainOk = false; try { mainOk = Directory.Exists(main); } catch { }
                        list.Items.Add(RenglonDeCarpeta(main, true, mainOk));
                        for (int i = 0; i < extraMusicDirs.Count; i++)
                        {
                            bool ok = false; try { ok = Directory.Exists(extraMusicDirs[i]); } catch { }
                            list.Items.Add(RenglonDeCarpeta(extraMusicDirs[i], false, ok));
                        }
                        bDel.Enabled = extraMusicDirs.Count > 0;
                    };

                    bAdd.Click += delegate
                    {
                        using (SelectorCarpetas fb = new SelectorCarpetas())   // EN LINUX: FolderBrowserDialog (SHBrowseForFolder, «Buscar carpeta») -> el selector de carpetas nativo (Nativo/SelectorCarpetas.cs; decision del 8-11-2026)
                        {
                            fb.Description = "Elige una carpeta ADICIONAL con musica (puede estar en otro disco).";
                            fb.ShowNewFolderButton = false;
                            if (fb.MuestraModal(dlg) != Resultado.OK || string.IsNullOrEmpty(fb.SelectedPath)) return;   // EN LINUX: ShowDialog(dlg) -> MuestraModal(dlg), DialogResult -> Resultado
                            string p = fb.SelectedPath;
                            string no = PorQueNoSePuedeAgregar(p);
                            if (no != null) { AvisoXp.Muestra(dlg, no, "Rocola"); return; }   // EN LINUX: MessageBox.Show(dlg, ...) -> AvisoXp.Muestra (Nativo/AvisoXp.cs): el aviso de user32, con la hoja de duena
                            extraMusicDirs.Add(p); changed = true; refresh();
                        }
                    };
                    bDel.Click += delegate
                    {
                        int i = list.SelectedIndex;
                        if (i < 0) { AvisoXp.Muestra(dlg, "Selecciona una carpeta de la lista.", "Rocola"); return; }   // EN LINUX: MessageBox.Show -> AvisoXp.Muestra
                        if (i == 0) { AvisoXp.Muestra(dlg, "La carpeta principal 'musica' no se puede quitar.", "Rocola"); return; }   // EN LINUX: MessageBox.Show -> AvisoXp.Muestra
                        extraMusicDirs.RemoveAt(i - 1); changed = true; refresh();
                    };
                    bOk.Click += delegate { dlg.Close(); };
                    dlg.BotonCancelar = bOk;   // Esc tambien cierra (los cambios ya hechos se aplican igual); EN LINUX: CancelButton -> BotonCancelar (Escape lo pulsa: Form.ProcessDialogKey)
                    MonedaTambienAqui(dlg);   // una moneda con la ventana abierta tambien cuenta (Form1.Ajustes.cs)

                    dlg.Controls.Add(info); dlg.Controls.Add(list);
                    dlg.Controls.Add(bAdd); dlg.Controls.Add(bDel); dlg.Controls.Add(bOk);
                    refresh();
                    dlg.MuestraModal(this);   // EN LINUX: ShowDialog(this): modal, con la rocola de duena (sus relojes, encargos y la tarjeta siguen; ella no recibe teclas ni raton)
                }
                if (changed)
                {
                    SaveConfigPrefs();
                    ShowToast("Carpetas actualizadas: escaneando musica...");
                    try { File.Delete(LibCacheFile()); } catch { }   // el cache de biblioteca ya no corresponde
                    LoadMusicFolder();
                }
            }
            catch { }
            // OJO CON EL ORDEN: el "changed" de arriba vuelve a cargar la musica, y eso puede volver a pedir
            // esta misma ventana. Se suelta la marca DESPUES, cuando ya no hay nada en curso.
            finally { gestorAbierto = false; try { PantallaRocola.EscondeFlecha(); } catch { } maintMode = wasMaint; ForceFocus(); }   // EN LINUX: Cursor.Hide(): ShowCursor(FALSE) (Cursor.cs:483-486)
        }

        // Busca automaticamente una carpeta llamada "musica" junto a los datos o hasta 3 niveles arriba
        // (ej.: nueva\Release\Rocola.exe  +  nueva\musica). No requiere elegir carpeta.
        private string MusicFolder
        {
            get
            {
                try
                {
                    string dir = CarpetaDatos;
                    for (int i = 0; i < 4 && dir != null; i++)
                    {
                        string cand = Path.Combine(dir, "musica");
                        if (Directory.Exists(cand)) return cand;
                        DirectoryInfo p = Directory.GetParent(dir);
                        dir = (p != null) ? p.FullName : null;
                    }
                }
                catch { }
                return RutaDatos("musica");   // por defecto, junto a los datos
            }
        }

        // ---- Duraciones rapidas: "segundos|ruta" por linea, escritas POR ANADIDO ----
        private string DurFastFile() { return RutaDatos("rocola_duracion.txt"); }
        private void GuardaTintes(int firma)
        {
            if (firma == 0 || string.IsNullOrEmpty(lastFreshRootSig)) return; // escaneo concurrente/incompleto
            string firmaCompleta = lastFreshRootSig;
            Dictionary<char, string> copia = new Dictionary<char, string>(letterTag);
            Dictionary<string, string> copiaD = new Dictionary<string, string>(discTag, StringComparer.OrdinalIgnoreCase);
            string ruta = LetterTintFile();
            long version = System.Threading.Interlocked.Increment(ref tintesSaveVersion);
            // Incluido en el drenaje de cierre; la ultima instantanea manda.
            GuardaUltimo(tintesSaveQueue, delegate
            {
                try
                {
                    Func<bool> vigente = delegate { return version == System.Threading.Interlocked.Read(ref tintesSaveVersion); };
                    EscribeFlujoSeguro(ruta, delegate(TextWriter writer)
                    {
                        writer.Write("ROCOLA-LETRAS v3\r\nn="); writer.Write(firma); writer.Write("\r\nsig="); writer.Write(firmaCompleta); writer.Write("\r\n");
                        foreach (KeyValuePair<char, string> kv in copia)
                        {
                            if (!vigente()) return false;
                            writer.Write("L|"); writer.Write(kv.Key); writer.Write('|'); writer.Write(kv.Value); writer.Write("\r\n");
                        }
                        int n = 0;
                        foreach (KeyValuePair<string, string> kv in copiaD)
                        {
                            if ((n++ & 127) == 0 && !vigente()) return false;
                            writer.Write("D|"); writer.Write(kv.Key); writer.Write('|'); writer.Write(kv.Value); writer.Write("\r\n");
                        }
                        return true;
                    }, vigente);
                }
                catch { }
            });
        }

        // Lo que va encontrando el paseo de fondo: por cada letra, la etiqueta de genero que mas se repite.
        private void PublicaTintes(int gen, char[] letras, string[] etiquetas, string[] discos, string[] etDiscos, bool ultimo, int firma)
        {
            if (gen != durScanGen) return;
            bool cambia = AplicaTintesNuevos(letras, etiquetas, discos, etDiscos);
            if (cambia) RecalculaGenerosArtista();   // no reconstruir filtros con votos repetidos
            if (ultimo) { tintesPend = false; GuardaTintes(firma); }   // el paseo termino   // ROCOLA OS g599: (XP) if (ultimo) { tintesPend = false; GuardaTintes(firma); ActualizaGenerosIa(true); }   // el paseo termino: los generos interpretados, ya completos, para la IA — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
            if (cambia) RecalculaLetras();
        }

        // Corre en el hilo de la interfaz: las tablas son suyas. "faltan" es el avance ABSOLUTO que reporta el
        // hilo (cuenta tambien los archivos rotos, que no traen duracion pero ya quedaron atras).
#if ROCOLA_GPU
        private int duracionesVer;
#endif
        private void PublicaDuraciones(int gen, string[] rutas, float[] segs, int faltan)
        {
            if (gen != durScanGen) return;   // generacion caducada (hubo re-escaneo): descartar
            for (int i = 0; i < rutas.Length; i++)
            {
                if (durFast.ContainsKey(rutas[i])) continue;
                durFast[rutas[i]] = segs[i];
                lock (durFastLock) durFastPend.Add(segs[i].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "|" + rutas[i]);
            }
            durScanLeft = faltan < 0 ? 0 : faltan;
#if ROCOLA_GPU
            if (rutas.Length > 0) duracionesVer++;
#endif
            SaveDurFast();
            if (rutas.Length > 0 && panelSongs != null && panelSongs.Visible && songList != null)
            {
                RefrescaLista();
#if ROCOLA_GPU
                uiOverlaySig = SigNada;   // la lista va horneada en la textura de UI: hay que rehacerla para que se vean
#endif
            }
        }



        // ============================== TU TURNO EN LA COLA ==============================
        //
        // La pastilla dice cuantas canciones van pedidas. Eso es un dato del LOCAL: al que acaba de
        // meter su moneda no le sirve saber que hay cuatro, le sirve saber CUAL ES LA SUYA y cuanto
        // falta. Y no es un detalle bonito: es la causa de que la gente vuelva a picarle al boton -a
        // veces gastando otro credito- creyendo que la maquina no le hizo caso.
        //
        // La cuenta va APARTE, en dos funciones puras que reciben numeros y devuelven un numero. Asi se
        // les pueden dar casos a mano y comprobar que contestan bien (pruebas/turno.cs), que con esto
        // metido dentro de la pantalla no se podria. Es la misma idea que ProponeEscalones en el medidor.

        // Los segundos que faltan para que empiece TU cancion, o -1 si NO SE PUEDE SABER.
        //
        // Basta con que de UNA de las que van por delante no se sepa la duracion -recien copiada al
        // disco, aun sin analizar- para que la cuenta entera deje de valer. Y entonces hay que decirlo,
        // no redondear: un "en ~11 min" que luego son veinte es peor que no decir nada, porque la
        // proxima vez ya nadie se lo cree.
        internal static double EsperaSegundos(double[] antesQueLaTuya, double restanDeLaQueSuena)
        {
            if (restanDeLaQueSuena < 0) return -1;
            double s = restanDeLaQueSuena;
            if (antesQueLaTuya != null)
                for (int i = 0; i < antesQueLaTuya.Length; i++)
                {
                    if (!(antesQueLaTuya[i] > 0)) return -1;
                    s += antesQueLaTuya[i];
                }
            return s;
        }

        private bool TryLoadLibraryCache(List<string> roots, out List<Track> outTracks, out List<string> outVideos, out Dictionary<string, string> outCovers, out string observedSig)
        {
            outTracks = null; outVideos = null; outCovers = null; observedSig = null;
            try
            {
                string f = LibCacheFile();
                if (!File.Exists(f)) return false;
                using (StreamReader reader = new StreamReader(f))
                {
                    // Rechazar cabeceras antiguas sin cargar todas las rutas en memoria.
                    if (reader.ReadLine() != "ROCOLA-LIB v2") return false;
                    string line = reader.ReadLine();
                    if (line == null || !line.StartsWith("roots=") || !string.Equals(line.Substring(6), JoinRoots(roots), StringComparison.OrdinalIgnoreCase)) return false;
                    string sig = RootsSigForScan(roots);
                    observedSig = sig;
                    line = reader.ReadLine();
                    if (line == null || !line.StartsWith("sig=") || line.Substring(4) != sig) return false;
                    line = reader.ReadLine();
                    if (line == null || !line.StartsWith("dirs=")) return false;
                    return ReadLibraryRecords(reader, out outTracks, out outVideos, out outCovers);
                }
            }
            catch { outTracks = null; outVideos = null; outCovers = null; return false; }
        }

        private static bool ReadLibraryCount(TextReader reader, char section, out int count)
        {
            count = 0;
            string line = reader.ReadLine();
            return line != null && line.Length > 0 && line[0] == section
                && int.TryParse(line.Substring(1), out count) && count >= 0;
        }

        private static bool ReadLibraryRecords(TextReader reader, out List<Track> outTracks, out List<string> outVideos, out Dictionary<string, string> outCovers)
        {
            outTracks = null; outVideos = null; outCovers = null;
            // No reservar segun un contador del archivo: puede estar truncado o corrupto.
            // Publicar solo tras alcanzar EOF, tambien si hay lineas sobrantes.
            int count;
            if (!ReadLibraryCount(reader, 'A', out count)) return false;
            List<Track> tk = new List<Track>();
            for (int i = 0; i < count; i++)
            {
                string path = reader.ReadLine(); if (path == null) return false;
                if (path.Length > 0) tk.Add(Track.FromFile(path));
            }
            if (!ReadLibraryCount(reader, 'V', out count)) return false;
            List<string> vd = new List<string>();
            for (int i = 0; i < count; i++)
            {
                string path = reader.ReadLine(); if (path == null) return false;
                if (path.Length > 0) vd.Add(path);
            }
            if (!ReadLibraryCount(reader, 'C', out count)) return false;
            Dictionary<string, string> cv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < count; i++)
            {
                string line = reader.ReadLine(); if (line == null) return false;
                int b = line.IndexOf('|'); if (b <= 0) continue;
                cv[line.Substring(0, b)] = line.Substring(b + 1);
            }
            while (reader.ReadLine() != null) { }
            if (tk.Count == 0) return false;
            outTracks = tk; outVideos = vd; outCovers = cv;
            return true;
        }

        // ===================== ESTADO VIVO (reanudar tras un corte de luz) =====================
        // Guarda creditos + lo que suena + la cola en rocola_estado.txt (solo cambia en eventos: moneda,
        // encolar, cambio de cancion). Si se corta la luz, al volver la rocola RETOMA: la cancion que estaba
        // sonando arranca DESDE EL PRINCIPIO (a peticion: media cancion confunde mas de lo que ayuda), con su
        // cola y los creditos del cliente intactos. Para el CIERRE del negocio: SALTAR repetido vacia la cola
        // y, con todo vacio, una pulsacion de SALTAR borra los creditos -> estado vacio -> arranca limpia.
        // El archivo se DESCARTA por tres vias que distinguen "cierre" de "apagon": (1) apagado deliberado
        // (boton de poder -> Windows apaga, u Alt+F4) borra el archivo en OnFormClosing; (2) al cruzar las 7 AM
        // estando ociosa (CheckBusinessDayReset); (3) al restaurar, si el estado ya cruzo las 7 AM y no es reciente.
        // Un apagon no dispara nada de esto -> el archivo sobrevive y la rocola reanuda.
        private string StateFile() { return RutaDatos("rocola_estado.txt"); }
        private bool stateRestored = false;   // la restauracion corre UNA vez (al primer armado de biblioteca)
        private List<string> stateMissingRoots;
        private int stateRootRetryTick;

        private string RaizConfiguradaAusente(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            List<string> cfg = new List<string>(); cfg.Add(MusicFolder);
            for (int i = 0; i < extraMusicDirs.Count; i++) cfg.Add(extraMusicDirs[i]);
            string mejor = null;
            for (int i = 0; i < cfg.Count; i++)
            {
                string r = cfg[i]; if (string.IsNullOrEmpty(r)) continue;
                try { r = Path.GetFullPath(r); } catch { continue; }
                if (!PathInside(path, r) || (mejor != null && mejor.Length >= r.Length)) continue;
                mejor = r;
            }
            if (mejor == null) return null;
            try { return Directory.Exists(mejor) ? null : mejor; } catch { return mejor; }
        }

        // El estado de recuperacion pertenece a UN "dia del negocio", que ARRANCA a las 7 AM (hora del sistema): a
        // esa hora ya cerro, y nada de la noche anterior debe cruzar las 7 AM. Todo lo de antes de las 7 AM cuenta
        // como el dia ANTERIOR. Al pasar esa hora: el estado guardado se DESCARTA al restaurar (arranque limpio en
        // la manana) y se LIMPIA si la rocola sigue encendida (creditos/cola a cero) -> cada dia arranca en cero.
        private const int BusinessDayStartHour = 7;
        private const int DayResetIdleMins = 10;   // minutos OCIOSA (sin musica/cola/botones) para aplicar el reinicio de 7 AM: si te desvelas, NO te interrumpe
        private const int StateRecentMins = 30;    // si el estado se guardo hace menos de esto, se reanuda aunque cruce las 7 AM (fue un corte breve en plena sesion)
        private static DateTime BusinessDay(DateTime dt) { return dt.AddHours(-BusinessDayStartHour).Date; }
        private DateTime stateDay = BusinessDay(DateTime.Now);   // dia del negocio del estado vivo actual

        // EL ESTADO QUE AUN NO SE RESTAURO. Tras un apagon, los creditos y la cola se restauran cuando la biblioteca ya
        // esta armada (o cuando vuelve el disco que faltaba), pero la moneda funciona desde el primer instante. Una
        // moneda en ese rato guardaba el estado de AHORA encima del de antes, y al restaurar se perdian los creditos y la
        // cola que los clientes ya habian pagado. Mientras no se haya restaurado, lo de antes se conserva y lo de ahora
        // se le suma: los creditos, unos encima de otros, y la cola de ahora detras de la de antes (SaveState). Con la
        // misma regla que la restauracion: lo de otro dia del negocio no se conserva (se descartaria al restaurar).
        private string[] estadoAntes;       // lo que habia guardado al arrancar (null: aun no se miro; vacio: nada)
        private DateTime estadoAntesTs;     // y cuando se guardo
        private string[] EstadoPorRestaurar()
        {
            if (stateRestored) return null;
            if (estadoAntes == null)
            {
                string f = StateFile();
                string[] L = EstadoSinEscribir() ?? LeeLineasSeguro(f);   // lo encargado que aun no llego al disco, o el archivo
                if (L != null && L.Length > 0 && L[0] != "ROCOLA-ESTADO v1")
                    try { L = File.Exists(f + ".bak") ? File.ReadAllLines(f + ".bak") : null; } catch { L = null; }   // como RestoreState
                estadoAntes = (L != null && L.Length > 0 && L[0] == "ROCOLA-ESTADO v1") ? L : new string[0];
                estadoAntesTs = estadoAntes.Length > 0 ? SavedStateTime(estadoAntes, f) : DateTime.Now;
            }
            if (estadoAntes.Length == 0) return null;
            if (BusinessDay(DateTime.Now) != BusinessDay(estadoAntesTs) && (DateTime.Now - estadoAntesTs).TotalMinutes > StateRecentMins) return null;
            return estadoAntes;
        }

        private void SaveState()
        {
            try
            {
                StringBuilder sb = new StringBuilder(256);
                sb.Append("ROCOLA-ESTADO v1\r\n");
                string[] antes = EstadoPorRestaurar();   // lo de antes del apagon, si aun no se restauro (ver abajo)
                sb.Append("ts=").Append(antes != null ? estadoAntesTs.Ticks : DateTime.Now.Ticks).Append("\r\n");   // cuando se guardo (para descartarlo si cruza las 7 AM)
                int crAntes = 0;
                if (antes != null)
                    for (int i = 1; i < antes.Length; i++)
                        if (antes[i].StartsWith("creditos=")) { if (!int.TryParse(antes[i].Substring(9), out crAntes) || crAntes < 0) crAntes = 0; break; }
                sb.Append("creditos=").Append(crAntes + credits).Append("\r\n");
                if (antes != null)
                    for (int i = 1; i < antes.Length; i++)
                        if (antes[i].StartsWith("sonando=") || antes[i].StartsWith("cola=")) sb.Append(antes[i]).Append("\r\n");
                if (nowPlaying != null && !EsMudaDiag(nowPlaying))   // con lo de antes delante, lo de ahora va a la cola, detras (la muda del diagnostico nunca se guarda)
                    sb.Append(antes != null ? "cola=" : "sonando=").Append(nowPlaying.IsVideo ? 'V' : 'S').Append('|').Append(nowPlaying.PathKey()).Append("\r\n");
                for (int i = 0; i < queue.Count; i++)
                    sb.Append("cola=").Append(queue[i].IsVideo ? 'V' : 'S').Append('|').Append(queue[i].PathKey()).Append("\r\n");
                EscribeEstado(sb.ToString());   // lo escribe un hilo de fondo, en orden (ver abajo)
            }
            catch { }
        }

        // EL ESTADO SE ESCRIBE DETRAS DE LA PANTALLA. Los creditos y la cola se guardan con cada moneda, cada cancion que
        // se pone y cada cambio de tema, y guardarlos es bajarlos al disco de verdad (EscribeSeguroYa: archivo de paso,
        // FlushFileBuffers y cambio de un tiron). En un disco mecanico ocupado eso tarda decenas de milisegundos, y se
        // hacia en el hilo de la pantalla: la moneda o el tema nuevo se notaban como un tiron. Ahora la pantalla arma el
        // texto -lo barato- y lo encarga; lo escribe un hilo de fondo, en el mismo archivo y de la misma forma. Si se
        // juntan varios, se escribe el ultimo (GuardaUltimo). Decision del usuario del 29 de septiembre de 2026: se
        // acepta la ventana de unos milisegundos entre encargarlo y tenerlo en el disco.
        //
        // EL ORDEN. Cada encargo y cada borrado lleva su numero, y bajo el candado del archivo solo se aplica si es mas
        // nuevo que lo ultimo aplicado: un encargo viejo que llega tarde nunca pisa a uno nuevo ni resucita un estado
        // que se borro a proposito (cierre, dia nuevo). Y lo encargado que aun no llego al disco se lee de aqui mismo
        // (EstadoSinEscribir): restaurar nunca ve lo de antes de la ultima moneda.
        private GuardadoReciente estadoCola;   // el encargo pendiente (se crea al primer uso)
        private readonly object estadoSolicitudLock = new object();
        private System.Threading.Timer estadoReintento;
        private bool estadoCerrado;
        private int estadoFallos;
        private int estadoPedido;              // numero del ultimo encargo o borrado pedido
        private int estadoHecho;               // numero del ultimo aplicado en el disco (se cambia bajo el candado del archivo)
        private string estadoUltimo;           // el texto del ultimo encargo (null si lo ultimo fue borrar)

        private void EscribeEstado(string texto)
        {
            int n;
            lock (estadoSolicitudLock)
            {
                n = System.Threading.Interlocked.Increment(ref estadoPedido);
                estadoUltimo = texto;
                if (estadoReintento != null) estadoReintento.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
            }
            EncolaEstado(n, texto);
        }

        private void EncolaEstado(int n, string texto)
        {
            string ruta = StateFile();
            lock (estadoSolicitudLock)
            {
                if (estadoCerrado || n != estadoPedido || n <= System.Threading.Thread.VolatileRead(ref estadoHecho) || texto == null) return;
                if (estadoCola == null) estadoCola = new GuardadoReciente();
                // Validar y publicar la instantanea en el mismo candado. Un reintento
                // viejo no puede sustituir el pendiente de una moneda nueva.
                GuardaUltimo(estadoCola, delegate
                {
                    try
                    {
                        lock (CandadoDe(ruta))
                        {
                            if (n <= estadoHecho || n != System.Threading.Thread.VolatileRead(ref estadoPedido)) return;
                            EscribeSeguroYa(ruta, texto);
                            // Solo un archivo PUBLICADO cuenta como aplicado. Un fallo sigue pendiente.
                            System.Threading.Interlocked.Exchange(ref estadoHecho, n);
                        }
                        lock (estadoSolicitudLock) { if (n == estadoPedido) estadoFallos = 0; }
                    }
                    catch (Exception ex)
                    {
                        lock (estadoSolicitudLock)
                        {
                            if (estadoCerrado || n != estadoPedido) return;
                            estadoFallos++;
                            if (estadoFallos == 1) LogError("Estado de creditos/cola pendiente: se reintentara el guardado", ex);
                            if (estadoReintento == null) estadoReintento = new System.Threading.Timer(ReintentaEstado, null,
                                System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
                            estadoReintento.Change(estadoFallos == 1 ? 500 : (estadoFallos < 4 ? 2000 : 10000), System.Threading.Timeout.Infinite);
                        }
                    }
                });
            }
        }

        private void DetieneEstadoReintentos()
        {
            lock (estadoSolicitudLock)
            {
                estadoCerrado = true;
                if (estadoReintento != null) { estadoReintento.Dispose(); estadoReintento = null; }
            }
        }

        private void ReintentaEstado(object ignorado)
        {
            int n; string texto;
            lock (estadoSolicitudLock) { n = estadoPedido; texto = estadoUltimo; }
            EncolaEstado(n, texto);
        }

        // Borrar el estado es al momento (es raro: al cerrar a proposito, al empezar el dia o con un estado de otro dia) y
        // deja atras cualquier encargo anterior que aun no se haya escrito.
        private void BorraEstado()
        {
            string ruta = StateFile();
            int n;
            lock (estadoSolicitudLock)
            {
                n = System.Threading.Interlocked.Increment(ref estadoPedido);
                estadoUltimo = null;
                if (estadoReintento != null) { estadoReintento.Dispose(); estadoReintento = null; }
            }
            lock (CandadoDe(ruta))
            {
                if (n > estadoHecho) estadoHecho = n;
                BorraSeguro(ruta);
            }
        }

        // Las lineas del ultimo encargo si aun no llego al disco (como las daria File.ReadAllLines); null si el disco ya
        // esta al dia y hay que leerlo de ahi.
        private string[] EstadoSinEscribir()
        {
            string t;
            lock (estadoSolicitudLock)
            {
                t = estadoUltimo;
                if (t == null || System.Threading.Thread.VolatileRead(ref estadoHecho) >= estadoPedido) return null;
            }
            List<string> L = new List<string>();
            using (StringReader r = new StringReader(t)) { string s; while ((s = r.ReadLine()) != null) L.Add(s); }
            return L.ToArray();
        }

        // Al cruzar las 7 AM (nuevo dia del negocio) reinicia el estado guardado. PERO nunca interrumpe una sesion
        // en uso: si te DESVELAS, tu musica NO deja de sonar y tus creditos NO se tocan. El reinicio ESPERA a que la
        // rocola quede OCIOSA (nada sonando, cola vacia y sin botones un buen rato); recien entonces borra los
        // creditos que hayan quedado (de alguien que se fue) y el archivo guardado -> el dia arranca limpio.
        private void CheckBusinessDayReset()
        {
            if (BusinessDay(DateTime.Now) == stateDay) return;                          // mismo dia del negocio: comun, nada que hacer
            if (nowPlaying != null || queue.Count > 0) return;                          // hay musica o cola: EN USO -> se aplaza
            if ((DateTime.Now - lastInput).TotalMinutes < DayResetIdleMins) return;     // botones recientes: EN USO -> se aplaza
            stateDay = BusinessDay(DateTime.Now);                                       // ociosa y dia nuevo -> reinicia UNA vez
            if (credits > 0) { credits = 0; UpdateCredits(); }                          // creditos que quedaron de anoche -> a cero
            BorraEstado();                                                              // borra el estado guardado (y su copia) -> arranque limpio
            BackupLearnedData();                                                        // cierre del dia: respalda lo aprendido (una vez al dia)
        }

        // ===================== RESPALDO DE DATOS APRENDIDOS =====================
        // El disco puede morir (ya paso). La musica no se recupera, pero SI todo lo que la rocola aprendio:
        // volumenes nivelados, huellas del EQ, estadisticas de lo mas sonado, indice de biblioteca,
        // config, mapa de botones y el modelo de IA. Se copia a respaldo\<fecha>\ (y a respaldo_dir= si se
        // configuro, idealmente OTRO disco), guardando los 3 dias mas recientes. Las tablas/modelos pueden ocupar MB:
        // solo se capturan handles y longitudes aqui; copia, hashes y Flush ceden en un trabajador de baja prioridad.
        private string BackupBaseDir() { return DatosGrandes.Ruta("respaldo"); }   // ROCOLA OS g06: (XP) private string BackupBaseDir() { return RutaDatos("respaldo"); } — con ROCOLA_IA_DATOS, en el disco de la rocola: tres copias de las tablas son hasta unos 150 MB con 20 000 canciones, y una copia dentro de lo aprendido (datos.img) se perderia con el (Nativo/DatosGrandes.cs)
        private void BackupLearnedData()
        {
            string sp = CarpetaDatos, second = backupDir, baseDir = BackupBaseDir();
            string[] files = {
                LoudFile(), EqFile(), LibStatsFile(), LibCacheFile(), ConfigFile, KeysFile(),
                Path.Combine(sp, "rocola_incompatibles.txt"),
                DurFastFile(), LetterTintFile(),   // sin este, la barra tendria que releer el ID3 de toda la biblioteca
                IntegFile()   // las medidas de XP que aun se leen   // ROCOLA OS g600: (XP) IntegFile(), FuentesFile()   // medidas + firmas: deben viajar juntas al restaurar — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
            };
            RespaldoCapturado captura;
            try { captura = CapturaRespaldo(files); }   // antes del primer guardado de esta sesion
            catch (Exception ex) { LogError("No se pudo capturar el respaldo; anteriores conservados", ex); return; }
            QueueDataWrite(delegate(object ignorado)
            {
                System.Threading.Thread th = System.Threading.Thread.CurrentThread;
                System.Threading.ThreadPriority anterior = PrioridadHilo.De(th);   // EN LINUX: (th.Priority) la que se le apunto (con NativeAOT, .NET no la devuelve: Nativo/PrioridadHilo.cs)
                try
                {
                    PrioridadHilo.Pon(th, System.Threading.ThreadPriority.Lowest);   // EN LINUX: (th.Priority = ...) la prioridad y su nice (Nativo/PrioridadHilo.cs)
                    string stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmssfff", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N");
                    BackupDestinoCapturado(baseDir, stamp, captura);
                    if (!string.IsNullOrEmpty(second)) BackupDestinoCapturado(Path.Combine(second, "respaldo_rocola"), stamp, captura);
                }
                catch { }
                finally { captura.Dispose(); try { PrioridadHilo.Pon(th, anterior); } catch { } }   // EN LINUX: (th.Priority = anterior) la prioridad y su nice
            });
        }
        private void BackupDestinoCapturado(string root, string stamp, RespaldoCapturado captura)
        {
            try { BackupToCapturado(Path.Combine(root, stamp), captura, CedeRespaldo); PruneBackups(root, 3); }
            catch (Exception ex)
            {
                LogError("Respaldo incompleto en " + root + " (se conservan los anteriores)", ex);
                try { PantallaRocola.Encola(this, delegate { ShowToast("Respaldo incompleto; anteriores conservados. Ver rocola_error.txt", Color.FromArgb(200, 80, 70)); }); } catch { }   // EN LINUX: un encargo al hilo de la pantalla nativa (en XP, BeginInvoke: PostMessage a la ventana de la rocola)
            }
        }

        private long respaldoPresupuestoInicio;
        private void CedeRespaldo(string ruta)
        {
            // Ni nuevos hilos lectores ni un limite fijo que frene equipos potentes.
            // Cede al trabajo visible de la MISMA unidad (a cualquier caratula en 2C).
            if (!startupClosing)
                while (YieldCoverWork(UnidadDe(ruta), CargaTrabajo.Procesadores <= 2))
                { if (startupClosing) break; System.Threading.Thread.Sleep(8); }
            long ahora = System.Diagnostics.Stopwatch.GetTimestamp();
            long limite = System.Diagnostics.Stopwatch.Frequency * (CargaTrabajo.Procesadores <= 2 ? 2 : 5) / 1000;
            if (respaldoPresupuestoInicio == 0 || ahora - respaldoPresupuestoInicio >= limite)
            {
                System.Threading.Thread.Sleep(CargaTrabajo.Procesadores <= 2 && !startupClosing ? 1 : 0);
                respaldoPresupuestoInicio = System.Diagnostics.Stopwatch.GetTimestamp();
            }
        }

        private sealed class ArchivoRespaldo
        {
            internal string Ruta;
            internal FileStream Lector;
            internal long Largo;
            private int referencias = 1;
            internal ArchivoRespaldo Retiene() { System.Threading.Interlocked.Increment(ref referencias); return this; }
            internal void Libera() { if (System.Threading.Interlocked.Decrement(ref referencias) == 0) Lector.Dispose(); }
        }
        private sealed class RespaldoCapturado : IDisposable
        {
            internal readonly List<ArchivoRespaldo> Archivos = new List<ArchivoRespaldo>();
            public void Dispose()
            {
                for (int i = 0; i < Archivos.Count; i++) Archivos[i].Libera();
                Archivos.Clear();
            }
        }
        // Distinto del candado largo de los escritores: aqui solo se abren handles y se retienen metadatos.
        // NUNCA abarcar formato, copia, Write, Flush, Replace ni esperas. El orden de un escritor es
        // CandadoDe -> EstadoRespaldo; la captura solo toma EstadoRespaldo, nunca CandadoDe.
        private sealed class EstadoRespaldo { internal bool Cambiando; internal ArchivoRespaldo Anterior; }
        private static readonly Dictionary<string, EstadoRespaldo> estadosRespaldo =
            new Dictionary<string, EstadoRespaldo>(StringComparer.OrdinalIgnoreCase);
        private static EstadoRespaldo EstadoRespaldoDe(string ruta)
        {
            lock (estadosRespaldo)
            {
                EstadoRespaldo estado;
                if (!estadosRespaldo.TryGetValue(ruta, out estado))
                { estado = new EstadoRespaldo(); estadosRespaldo[ruta] = estado; }
                return estado;
            }
        }
        private static ArchivoRespaldo AbreArchivoRespaldo(string ruta)
        {
            FileStream lector;
            try { lector = new FileStream(ruta, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, 65536, FileOptions.SequentialScan); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            try { return new ArchivoRespaldo { Ruta = ruta, Lector = lector, Largo = lector.Length }; }
            catch { lector.Dispose(); throw; }
        }
        private sealed class ProteccionRespaldo : IDisposable
        {
            private readonly EstadoRespaldo estado;
            private int liberada;
            internal ProteccionRespaldo(EstadoRespaldo estado, string ruta)
            {
                this.estado = estado;
                lock (estado)
                {
                    if (estado.Cambiando) throw new InvalidOperationException("Dos mutaciones del mismo guardado");
                    estado.Anterior = AbreArchivoRespaldo(ruta);
                    estado.Cambiando = true;
                }
            }
            public void Dispose()
            {
                if (System.Threading.Interlocked.Exchange(ref liberada, 1) != 0) return;
                ArchivoRespaldo anterior;
                lock (estado)
                {
                    if (!estado.Cambiando) return;
                    anterior = estado.Anterior; estado.Anterior = null; estado.Cambiando = false;
                }
                if (anterior != null) anterior.Libera();
            }
        }
        private static ProteccionRespaldo ProtegeRespaldo(string ruta)
        { return new ProteccionRespaldo(EstadoRespaldoDe(ruta), ruta); }
        private static RespaldoCapturado CapturaRespaldo(string[] files)
        {
            RespaldoCapturado captura = new RespaldoCapturado();
            try
            {
                for (int i = 0; i < files.Length; i++)
                {
                    if (string.IsNullOrEmpty(files[i])) continue;
                    // Un anexo en curso queda cortado al largo anterior (ningun registro parcial).
                    // Durante Replace o su fallback no se vuelve a abrir el nombre que esta cambiando.
                    // La referencia retenida vive hasta terminar los destinos, aunque el escritor falle.
                    EstadoRespaldo estado = EstadoRespaldoDe(files[i]);
                    lock (estado)
                    {
                        ArchivoRespaldo archivo = estado.Cambiando
                            ? (estado.Anterior == null ? null : estado.Anterior.Retiene())
                            : AbreArchivoRespaldo(files[i]);
                        if (archivo == null) continue;
                        try { captura.Archivos.Add(archivo); }
                        catch { archivo.Libera(); throw; }
                    }
                }
                return captura;
            }
            catch { captura.Dispose(); throw; }
        }

        private static readonly object backupLock = new object();
        private static void BackupTo(string dir, string[] files)
        { using (RespaldoCapturado captura = CapturaRespaldo(files)) BackupToCapturado(dir, captura, null); }

        private static void BackupToCapturado(string dir, RespaldoCapturado captura, Action<string> cede)
        {
            lock (backupLock)
            {
                dir = Path.GetFullPath(dir);
                string parent = Path.GetDirectoryName(dir);
                if (string.IsNullOrEmpty(parent) || Directory.Exists(dir) || File.Exists(dir))
                    throw new IOException("El destino de respaldo debe ser una carpeta nueva");
                Directory.CreateDirectory(parent);
                string pending = Path.Combine(parent, ".rocola_backup_pending_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(pending);
                try
                {
                    int copied = 0;
                    byte[] buffer = new byte[65536], otro = new byte[65536];
                    for (int i = 0; i < captura.Archivos.Count; i++)
                    {
                        ArchivoRespaldo archivo = captura.Archivos[i];
                        FileStream input = archivo.Lector; input.Position = 0;
                        {
                            string dst = Path.Combine(pending, Path.GetFileName(archivo.Ruta));
                            // Mientras se copia, el destino es una carpeta PRIVADA no publicada. Forzar cada
                            // bloque de 64 KiB al disco no protege nada adicional ante un apagon: la copia
                            // solo se publica despues de FlushFileBuffers exitoso + copia releida y comparada
                            // byte a byte con el origen capturado + Move. (Antes: dos SHA-256 de cada archivo,
                            // uno de lo leido y otro de la copia, 2 a 8 segundos de procesador en .NET 3.5 al
                            // arrancar; ahora, releer la copia y el origen y comparar, sin ningun hash.)
                            // Los respaldos anteriores se conservan si cualquier paso falla.
                            using (FileStream outputFile = new FileStream(dst, FileMode.CreateNew, FileAccess.Write, FileShare.None, buffer.Length, FileOptions.None))
                            {
                                long faltan = archivo.Largo;
                                while (faltan > 0)
                                {
                                    if (cede != null) { cede(archivo.Ruta); cede(dst); }
                                    int n = input.Read(buffer, 0, (int)Math.Min(buffer.Length, faltan));
                                    if (n == 0) throw new IOException("El origen del respaldo se trunco durante la copia");
                                    outputFile.Write(buffer, 0, n);
                                    faltan -= n;
                                }
                                outputFile.Flush();
                                if (!RespaldoEnDisco(outputFile)) throw new IOException("No se pudo confirmar el respaldo en disco");
                            }
                            CompruebaCopiaDeRespaldo(input, archivo.Largo, dst, buffer, otro, cede, archivo.Ruta);
                            copied++;
                        }
                    }
                    if (copied == 0) throw new IOException("No habia archivos legibles para respaldar");
                    // Rename en el mismo volumen: la limpieza nunca ve un respaldo a medio copiar.
                    Directory.Move(pending, dir);
                }
                finally
                {
                    // Solo la carpeta unica creada por ESTA operacion; nunca un respaldo publicado.
                    if (Directory.Exists(pending)) try { Directory.Delete(pending, true); } catch { }
                }
            }
        }
        // La copia ya esta en disco (FlushFileBuffers hecho): se relee y se compara byte a byte con el origen capturado (los primeros 'largo'
        // bytes, que es lo que se copio). Lanza IOException("La copia del respaldo no coincide") si algun byte difiere o si la copia mide otra cosa,
        // y la de siempre si el origen se trunco. Los bloques de lectura son los mismos (64 KiB) y entre bloque y bloque se cede igual.
        private static void CompruebaCopiaDeRespaldo(FileStream origen, long largo, string copia, byte[] a, byte[] b, Action<string> cede, string rutaOrigen)
        {
            origen.Position = 0;
            using (FileStream check = File.OpenRead(copia))
            {
                if (check.Length != largo) throw new IOException("La copia del respaldo no coincide");
                long faltan = largo;
                while (faltan > 0)
                {
                    if (cede != null) { cede(copia); cede(rutaOrigen); }
                    int quiero = (int)Math.Min(a.Length, faltan);
                    int n = LeeCompleto(check, a, quiero), m = LeeCompleto(origen, b, quiero);
                    if (m < quiero) throw new IOException("El origen del respaldo se trunco durante la copia");
                    if (n < quiero) throw new IOException("La copia del respaldo no coincide");
                    for (int k = 0; k < quiero; k++) if (a[k] != b[k]) throw new IOException("La copia del respaldo no coincide");
                    faltan -= quiero;
                }
            }
        }
        private static int LeeCompleto(Stream s, byte[] buf, int cuantos)
        {
            int hecho = 0;
            while (hecho < cuantos)
            {
                int n = s.Read(buf, hecho, cuantos - hecho);
                if (n <= 0) break;
                hecho += n;
            }
            return hecho;
        }
        // Deja solo las 'keep' carpetas de respaldo mas recientes (por fecha de modificacion); borra el resto.
        private static void PruneBackups(string baseDir, int keep)
        {
            try
            {
                DirectoryInfo bd = new DirectoryInfo(baseDir);
                if (!bd.Exists) return;
                List<DirectoryInfo> validas = new List<DirectoryInfo>();
                foreach (DirectoryInfo d in bd.GetDirectories())
                {
                    DateTime fecha;
                    if ((d.Attributes & FileAttributes.ReparsePoint) != 0 || d.Name.Length < 10 ||
                        !DateTime.TryParseExact(d.Name.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) ||
                        (d.Name.Length != 10 && d.Name[10] != '_')) continue;
                    if (d.GetFiles().Length > 0) validas.Add(d);
                }
                DirectoryInfo[] dirs = validas.ToArray();
                if (dirs.Length <= keep) return;
                Array.Sort(dirs, delegate (DirectoryInfo a, DirectoryInfo b) { return b.LastWriteTime.CompareTo(a.LastWriteTime); });
                for (int i = keep; i < dirs.Length; i++) { try { dirs[i].Delete(true); } catch { } }
            }
            catch { }
        }

        // Cuando se guardo el estado: la marca "ts=" (ticks); si falta (formato viejo), la fecha del archivo.
        private static DateTime SavedStateTime(string[] lines, string file)
        {
            for (int i = 0; i < lines.Length; i++)
                if (lines[i].StartsWith("ts="))
                { long t; if (long.TryParse(lines[i].Substring(3), out t) && t > 0) { try { return new DateTime(t); } catch { } } break; }
            try { return File.GetLastWriteTime(file); } catch { return DateTime.Now; }
        }

        // Reconstruye creditos/cola/cancion desde el archivo de estado (si hay algo que reanudar).
        private void RestoreState()
        {
            if (stateRestored) return;
            stateRestored = true;
            stateMissingRoots = null;
            try
            {
                string f = StateFile();
                // Si el archivo bueno falta o quedo vacio -un corte de luz de los de antes- se lee la copia:
                // se pierde como mucho lo ultimo que se hizo, no el dinero entero del cliente. Y si hay un guardado
                // encargado que aun no llego al disco, manda ese: es lo ultimo que paso (ver EscribeEstado).
                string[] L = EstadoSinEscribir() ?? LeeLineasSeguro(f);
                if (L == null || L.Length < 1) return;
                if (L[0] != "ROCOLA-ESTADO v1")
                {
                    try { if (File.Exists(f + ".bak")) L = File.ReadAllLines(f + ".bak"); } catch { }
                    if (L == null || L.Length < 1 || L[0] != "ROCOLA-ESTADO v1") return;
                }
                // El estado solo vale DENTRO del mismo dia del negocio (corte a las 7 AM): lo de anoche, visto ya en
                // la manana, se descarta (arranque limpio). PERO si se guardo hace poquito (corte breve en plena
                // sesion, p.ej. un parpadeo de luz justo al dar las 7 mientras te desvelas), se reanuda igual.
                DateTime saved = SavedStateTime(L, f);
                if (BusinessDay(DateTime.Now) != BusinessDay(saved) && (DateTime.Now - saved).TotalMinutes > StateRecentMins)
                { BorraEstado(); return; }
                // mapas ruta -> cancion/disco para reconstruir los elementos (solo lo que SIGA existiendo)
                Dictionary<string, Track> byPath = new Dictionary<string, Track>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, Album> discByPath = new Dictionary<string, Album>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < albums.Count; i++)
                    for (int j = 0; j < albums[i].Tracks.Count; j++)
                    {
                        Track t = albums[i].Tracks[j];
                        if (t != null && t.Path != null && !byPath.ContainsKey(t.Path)) { byPath[t.Path] = t; discByPath[t.Path] = albums[i]; }
                    }
                Dictionary<string, Album> vidDisc = new Dictionary<string, Album>(StringComparer.OrdinalIgnoreCase);
                if (videoAlbums != null)
                    for (int i = 0; i < videoAlbums.Count; i++)
                        for (int j = 0; j < videoAlbums[i].VideoFiles.Count; j++)
                        { string vp = videoAlbums[i].VideoFiles[j]; if (vp != null && !vidDisc.ContainsKey(vp)) vidDisc[vp] = videoAlbums[i]; }

                int cr = 0; PlayItem playing = null; List<PlayItem> q = new List<PlayItem>();
                List<string> faltan = new List<string>();
                for (int i = 1; i < L.Length; i++)
                {
                    string s = L[i];
                    if (s.Length == 0) continue;
                    if (s.StartsWith("creditos=")) { int.TryParse(s.Substring(9), out cr); continue; }
                    if (s.StartsWith("pos=")) continue;   // formato viejo: la posicion ya no se usa (siempre desde el principio)
                    bool isNow = s.StartsWith("sonando=");
                    if (!isNow && !s.StartsWith("cola=")) continue;
                    string v = s.Substring(s.IndexOf('=') + 1);
                    if (v.Length < 3 || v[1] != '|') continue;
                    bool isVid = (v[0] == 'V'); string path = v.Substring(2);
                    PlayItem it = null;
                    if (isVid)
                    {
                        bool exists = false; try { exists = File.Exists(path); } catch { }
                        if (exists) { it = new PlayItem(); it.IsVideo = true; it.VideoPath = path; Album d; vidDisc.TryGetValue(path, out d); it.Disc = d; }
                    }
                    else
                    {
                        Track t;
                        if (byPath.TryGetValue(path, out t)) { it = new PlayItem(); it.Song = t; Album d; discByPath.TryGetValue(path, out d); it.Disc = d; }
                    }
                    if (it == null)
                    {
                        // Un disco configurado puede estar desconectado al arrancar: en ese caso se espera y
                        // se vuelve a escanear, sin consumir el estado. Si la raiz SI esta, la seleccion se
                        // perdio de verdad y se devuelve el credito que ya habia pagado.
                        string raiz = RaizConfiguradaAusente(path);
                        if (raiz != null)
                        {
                            bool repetida = false;
                            for (int k = 0; k < faltan.Count; k++)
                                if (string.Equals(faltan[k], raiz, StringComparison.OrdinalIgnoreCase)) { repetida = true; break; }
                            if (!repetida) faltan.Add(raiz);
                        }
                        else cr++;
                        continue;
                    }
                    if (isNow) playing = it; else q.Add(it);
                }
                if (faltan.Count > 0)
                {
                    stateRestored = false;
                    stateMissingRoots = faltan;
                    stateRootRetryTick = Environment.TickCount;
                    lblStatus.Text = "Esperando el disco de musica para restaurar creditos y cola...";
                    return;
                }
                if (cr <= 0 && playing == null && q.Count == 0) return;   // estado vacio: arranque limpio
                credits = Math.Max(0, cr);
                UpdateCredits();
                queue.AddRange(q); RefrescaCola(); PrecalientaSiguiente();
                if (playing != null)
                {
                    queue.Insert(0, playing);   // lo que estaba sonando vuelve a entrar y arranca DESDE EL PRINCIPIO
                    RefrescaCola();
                    PlayNext();
                    ShowToast("Reanudando la musica");
                }
                else UpdateNowPlayingUI();
            }
            catch { stateRestored = false; }
        }

        // ===================== MOTOR DE ESTADISTICAS =====================
        private string LibStatsFile() { return RutaDatos("rocola_stats.txt"); }

        // Registra una reproduccion pedida (algo que entro a la cola con exito).
        private void RecordPlay(PlayItem it)
        {
            if (it == null || RocolaOsSpotifyNoCuenta(it)) return;   // ROCOLA OS g20: (XP) if (it == null) return; — lo de Spotify no cuenta para lo mas sonado ni las estadisticas (regla del 6-11-2026; RocolaOs/RocolaOs.SpotifyPide.cs); apagado, false
            statsTotal++;
            if (it.IsVideo)
            {
                statsVideoTotal++;
                string vp = it.VideoPath;
                if (!string.IsNullOrEmpty(vp)) { int n; videoCounts.TryGetValue(vp, out n); videoCounts[vp] = n + 1; videoSeq[vp] = ++statsSeq; }
            }
            else if (it.Song != null && !string.IsNullOrEmpty(it.Song.Path))
            {
                statsSongTotal++;
                int n; songCounts.TryGetValue(it.Song.Path, out n); songCounts[it.Song.Path] = n + 1;
                songSeq[it.Song.Path] = ++statsSeq;
                if (!string.IsNullOrEmpty(it.Song.Genre) && !songGenre.ContainsKey(it.Song.Path)) songGenre[it.Song.Path] = GenreLabel(it.Song.Genre);
                string ar = it.Song.Artist;
                if (!string.IsNullOrEmpty(ar)) { int a; artistCounts.TryGetValue(ar, out a); artistCounts[ar] = a + 1; }
                // primera cancion contada -> habilitar la seccion "Lo mas sonado" en la barra de letras
                if (letterAvailable != null && !letterAvailable.Contains(TopMark)) { letterAvailable.Add(TopMark); RecalculaLetras(); }
            }
            statsDirty = true;
            topDirty = true;   // OPTIMIZACION (TOP): cambiaron counts/genero/artista -> reconstruir al entrar a TOP
            CuentaNoche(it);   // y lo mas pedido esta noche, para la atraccion (AtraccionGpu.cs; sin tarjeta, nada)
        }

        private void StatsTimer_Tick(object sender, EventArgs e)
        {
            if (statsDirty) { statsDirty = false; SaveStats(true); }   // guardado periodico en segundo plano
            GuardaNoche(true);   // lo mas pedido esta noche, si cambio (AtraccionGpu.cs)
        }

        // Mantiene el archivo acotado: descarta lo menos sonado (y mas viejo) para dejar entrar lo nuevo.
        private void PruneStats()
        {
            PruneCountDict(songCounts, songSeq, songGenre, SongStatCap, SongStatTarget);
            PruneCountDict(videoCounts, videoSeq, null, VideoStatCap, VideoStatTarget);
            PruneCountDict(artistCounts, null, null, ArtistStatCap, ArtistStatTarget);
            if (songGenre.Count > songCounts.Count)   // limpiar generos huerfanos
            {
                List<string> orphans = new List<string>();
                foreach (string k in songGenre.Keys) if (!songCounts.ContainsKey(k)) orphans.Add(k);
                for (int i = 0; i < orphans.Count; i++) songGenre.Remove(orphans[i]);
            }
        }

        private void PruneCountDict(Dictionary<string, int> counts, Dictionary<string, long> seq, Dictionary<string, string> extra, int cap, int target)
        {
            if (counts.Count <= cap) return;
            List<string> keys = new List<string>(counts.Keys);
            keys.Sort(delegate (string a, string b)
            {
                int ca = counts[a], cb = counts[b];
                if (ca != cb) return ca - cb;              // menos sonado primero (candidato a borrar)
                long sa = 0, sb = 0; if (seq != null) { seq.TryGetValue(a, out sa); seq.TryGetValue(b, out sb); }
                if (sa != sb) return (sa < sb) ? -1 : 1;   // mas viejo primero
                return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });
            int remove = counts.Count - target;
            for (int i = 0; i < remove && i < keys.Count; i++)
            {
                string k = keys[i];
                counts.Remove(k);
                if (seq != null) seq.Remove(k);
                if (extra != null) extra.Remove(k);
            }
        }


        private readonly object statsSaveLock = new object();
        private int statsSaveVersion;
        private void SaveStats(bool async)
        {
            PruneStats();   // acotar antes de escribir
            StatsPendientes snapshot;
            try { snapshot = CopiaStats(); } catch { return; }   // solo numeros/rutas; ordenar y formatear fuera
            // Este archivo tiene DOS escritores -uno de fondo cada tanto y otro sincrono al cerrar- y si se
            // pisaban se llevaban por delante "LO MAS SONADO" entero. El candado por archivo esta dentro de
            // EscribeSeguro, asi que aqui ya no hace falta acordarse de nada.
            int version = System.Threading.Interlocked.Increment(ref statsSaveVersion);
            System.Threading.WaitCallback guardar = delegate (object ignored)
            {
                try
                {
                    if (version != System.Threading.Interlocked.CompareExchange(ref statsSaveVersion, 0, 0)) return;
                    string text = TextoStats(snapshot);
                    lock (statsSaveLock)
                    {
                        if (version != System.Threading.Interlocked.CompareExchange(ref statsSaveVersion, 0, 0)) return;
                        EscribeSeguro(LibStatsFile(), text);
                    }
                }
                catch { }
            };
            if (async) QueueDataWrite(guardar); else guardar(null);
        }

        private string BuildStatsText()
        { return TextoStats(CopiaStats()); }

        private struct FilaStats
        {
            internal string Ruta; internal int Cuenta; internal long Secuencia;
        }
        private sealed class StatsPendientes
        {
            internal FilaStats[] Canciones, Videos;
            internal KeyValuePair<string, int>[] Artistas;
            internal KeyValuePair<string, string>[] Generos;
            internal long Total, CancionesTotal, VideosTotal, Monedas, Creditos;
            internal CultureInfo Cultura;
        }
        private static FilaStats[] CopiaContadores(Dictionary<string, int> tabla, Dictionary<string, long> orden)
        {
            FilaStats[] filas = new FilaStats[tabla.Count]; int i = 0;
            foreach (KeyValuePair<string, int> kv in tabla)
            { long seq; orden.TryGetValue(kv.Key, out seq); filas[i++] = new FilaStats { Ruta = kv.Key, Cuenta = kv.Value, Secuencia = seq }; }
            return filas;
        }
        private StatsPendientes CopiaStats()
        {
            return new StatsPendientes { Canciones = CopiaContadores(songCounts, songSeq), Videos = CopiaContadores(videoCounts, videoSeq),
                Artistas = new List<KeyValuePair<string, int>>(artistCounts).ToArray(), Generos = new List<KeyValuePair<string, string>>(songGenre).ToArray(),
                Total = statsTotal, CancionesTotal = statsSongTotal, VideosTotal = statsVideoTotal, Monedas = statsCoins, Creditos = statsCreditsAdded,
                Cultura = CultureInfo.CurrentCulture };
        }
        private static int OrdenStats(FilaStats a, FilaStats b)
        { return a.Secuencia != b.Secuencia ? (a.Secuencia < b.Secuencia ? -1 : 1) : string.Compare(a.Ruta, b.Ruta, StringComparison.OrdinalIgnoreCase); }
        private static string TextoStats(StatsPendientes snapshot)
        {
            Array.Sort(snapshot.Canciones, OrdenStats); Array.Sort(snapshot.Videos, OrdenStats);
            StringBuilder sb = new StringBuilder(snapshot.Canciones.Length * 48 + 256);
            sb.Append("ROCOLA-STATS v1\r\n");
            sb.Append("total-reproducciones=").Append(snapshot.Total.ToString(snapshot.Cultura)).Append("\r\n");
            sb.Append("total-canciones=").Append(snapshot.CancionesTotal.ToString(snapshot.Cultura)).Append("\r\n");
            sb.Append("total-videos=").Append(snapshot.VideosTotal.ToString(snapshot.Cultura)).Append("\r\n");
            sb.Append("monedas=").Append(snapshot.Monedas.ToString(snapshot.Cultura)).Append("\r\n");
            sb.Append("creditos-cargados=").Append(snapshot.Creditos.ToString(snapshot.Cultura)).Append("\r\n");
            sb.Append("[CANCIONES] count|ruta\r\n");
            for (int i = 0; i < snapshot.Canciones.Length; i++) sb.Append(snapshot.Canciones[i].Cuenta.ToString(snapshot.Cultura)).Append('|').Append(snapshot.Canciones[i].Ruta).Append("\r\n");
            sb.Append("[ARTISTAS] count|artista\r\n");
            foreach (KeyValuePair<string, int> kv in snapshot.Artistas) sb.Append(kv.Value.ToString(snapshot.Cultura)).Append('|').Append(kv.Key).Append("\r\n");
            sb.Append("[VIDEOS] count|ruta\r\n");
            for (int i = 0; i < snapshot.Videos.Length; i++) sb.Append(snapshot.Videos[i].Cuenta.ToString(snapshot.Cultura)).Append('|').Append(snapshot.Videos[i].Ruta).Append("\r\n");
            sb.Append("[GENEROS] genero|ruta\r\n");
            foreach (KeyValuePair<string, string> kv in snapshot.Generos) sb.Append(kv.Value).Append('|').Append(kv.Key).Append("\r\n");
            return sb.ToString();
        }

        // El historial se prepara en privado, sin array de todas las lineas ni acceso al formulario.
        private sealed class StartupStats
        {
            public readonly Dictionary<string, int> songCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, long> songSeq = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, int> artistCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, int> videoCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, long> videoSeq = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, string> songGenre = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public long statsTotal, statsSongTotal, statsVideoTotal, statsCoins, statsCreditsAdded, statsSeq;
        }

        private static StartupStats ReadStatsRecords(TextReader reader)
        {
            if (reader.ReadLine() != "ROCOLA-STATS v1") return null;
            StartupStats data = new StartupStats();
            int section = 0;   // 0=totales 1=canciones 2=artistas 3=videos
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                if (line.StartsWith("[CANCIONES]")) { section = 1; continue; }
                if (line.StartsWith("[ARTISTAS]")) { section = 2; continue; }
                if (line.StartsWith("[VIDEOS]")) { section = 3; continue; }
                if (line.StartsWith("[GENEROS]")) { section = 4; continue; }
                if (section == 0)
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq); long v;
                    if (!long.TryParse(line.Substring(eq + 1), out v)) continue;
                    if (k == "total-reproducciones") data.statsTotal = v;
                    else if (k == "total-canciones") data.statsSongTotal = v;
                    else if (k == "total-videos") data.statsVideoTotal = v;
                    else if (k == "monedas") data.statsCoins = v;
                    else if (k == "creditos-cargados") data.statsCreditsAdded = v;
                }
                else
                {
                    int b = line.IndexOf('|');
                    if (b <= 0) continue;
                    string key = line.Substring(b + 1);
                    if (key.Length == 0) continue;
                    if (section == 4) { data.songGenre[key] = line.Substring(0, b); continue; }   // genero|ruta (lo de antes del | es la etiqueta, no un numero)
                    int cnt; if (!int.TryParse(line.Substring(0, b), out cnt)) continue;
                    if (section == 1) { data.songCounts[key] = cnt; data.songSeq[key] = ++data.statsSeq; }
                    else if (section == 2) data.artistCounts[key] = cnt;
                    else if (section == 3) { data.videoCounts[key] = cnt; data.videoSeq[key] = ++data.statsSeq; }
                }
            }
            return data;
        }

        // Solo se llama en UI, antes de abrir la biblioteca y de restaurar la cola.
        private void PublishStartupStats(StartupStats data)
        {
            if (data == null) return;
            songCounts = data.songCounts;
            songSeq = data.songSeq;
            artistCounts = data.artistCounts;
            videoCounts = data.videoCounts;
            videoSeq = data.videoSeq;
            songGenre = data.songGenre;
            statsTotal = data.statsTotal;
            statsSongTotal = data.statsSongTotal;
            statsVideoTotal = data.statsVideoTotal;
            statsCoins = data.statsCoins;
            statsCreditsAdded = data.statsCreditsAdded;
            statsSeq = data.statsSeq;
        }

        private void LoadStats()
        {
            // Fallback del arranque si no se pudo crear/completar el lector.
            try
            {
                using (StreamReader reader = new StreamReader(LibStatsFile()))
                    PublishStartupStats(ReadStatsRecords(reader));
            }
            catch { }   // nada se publica si la lectura se corta antes de EOF
        }

        private class TopEntry { public Track T; public int C; public Album A; public string V; }

        // Construye el disco virtual "Lo mas sonado" con las canciones MAS PEDIDAS (de las estadisticas),
        // ordenadas de mas a menos. Se arma al entrar a la seccion, asi siempre refleja lo actual.
        // Construye los discos virtuales "TOP - <genero>" con las canciones mas pedidas de cada genero.
        private void BuildTopDiscs()
        {
            if (!topDirty && topDiscs != null) return;   // OPTIMIZACION (TOP): nada cambio -> reusar lo ya armado
            if (libBuilding) return;                     // el worker esta mutando albums/videoAlbums: iterarlos seria una carrera (crash). topDirty queda puesto -> se reconstruye al terminar
            topDirty = false;                            // limpio AQUI: cubre todas las salidas (incluidas las tempranas)
            topDiscs = new List<Album>();
            if (songCounts.Count == 0) return;

            // 1) recolectar todas las canciones pedidas que EXISTEN en la biblioteca, con su disco de origen
            List<TopEntry> all = new List<TopEntry>();
            Dictionary<string, List<OrigenTop>> indice = object.ReferenceEquals(albumsDelIndiceTop, albums) ? origenesTop : null;
            if (indice == null) indice = IndiceTop(albums);   // respaldo para bibliotecas armadas sin el escaner
            List<OrigenTop> elegidos = new List<OrigenTop>();
            foreach (KeyValuePair<string, int> cuenta in songCounts)
            {
                List<OrigenTop> origen;
                if (indice.TryGetValue(cuenta.Key, out origen)) elegidos.AddRange(origen);
            }
            elegidos.Sort(delegate(OrigenTop a, OrigenTop b) { return a.Orden.CompareTo(b.Orden); });
            for (int i = 0; i < elegidos.Count; i++)
            {
                OrigenTop o = elegidos[i]; int c;
                if (!songCounts.TryGetValue(o.Pista.Path, out c)) continue;
                TopEntry te = new TopEntry(); te.T = o.Pista; te.C = c; te.A = o.Disco; all.Add(te);
            }
            if (all.Count == 0) return;

            // 2) agrupar por etiqueta de genero (las que no tengan genero capturado caen en "Otros")
            Dictionary<string, List<TopEntry>> byGenre = new Dictionary<string, List<TopEntry>>();
            List<string> order = new List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                string gl;
                if (!songGenre.TryGetValue(all[i].T.Path, out gl) || string.IsNullOrEmpty(gl)) gl = "Otros";
                List<TopEntry> lst;
                if (!byGenre.TryGetValue(gl, out lst)) { lst = new List<TopEntry>(); byGenre[gl] = lst; order.Add(gl); }
                lst.Add(all[i]);
            }

            // 3) un disco virtual por genero
            List<Album> discs = new List<Album>();
            Dictionary<Album, long> totals = new Dictionary<Album, long>();
            for (int gi = 0; gi < order.Count; gi++)
            {
                string gl = order[gi];
                List<TopEntry> lst = byGenre[gl];
                lst.Sort(delegate (TopEntry x, TopEntry y)
                {
                    if (y.C != x.C) return y.C - x.C;
                    return string.Compare(x.T.Path, y.T.Path, StringComparison.OrdinalIgnoreCase);
                });
                int take = (lst.Count < TopMax) ? lst.Count : TopMax;
                Album d = new Album();
                d.IsTop = true; d.Letter = TopMark; d.Folder = "::TOP::" + gl;
                d.Artist = "TOP 100"; d.Name = gl;             // AlbumLabel -> "TOP 100 - Rock"
                d.Tracks = new List<Track>();
                d.TrackCovers = new List<string>();
                d.TrackInfo = new List<string>();
                d.TrackAlbums = new List<Album>();
                List<string> cycle = new List<string>();
                long total = 0;
                for (int i = 0; i < take; i++)
                {
                    TopEntry te = lst[i];
                    d.Tracks.Add(te.T);
                    d.TrackCovers.Add(te.A.CoverPath);
                    d.TrackInfo.Add(AlbumLabel(te.A));
                    d.TrackAlbums.Add(te.A);
                    if (te.A.CoverPath != null && !cycle.Contains(te.A.CoverPath)) cycle.Add(te.A.CoverPath);
                    total += te.C;
                }
                d.CycleCovers = cycle;
                d.CoverPath = (cycle.Count > 0) ? cycle[0] : null;
                totals[d] = total;
                discs.Add(d);
            }

            // 3a) discos TOP por ARTISTA muy puesto (hasta 10), RANKEADOS: "TOP #1 - <artista>" ... "TOP #10 - ..."
            {
                Dictionary<string, List<TopEntry>> byArtist = new Dictionary<string, List<TopEntry>>(StringComparer.OrdinalIgnoreCase);
                List<string> aOrder = new List<string>();
                for (int i = 0; i < all.Count; i++)
                {
                    string ar = all[i].T.Artist;
                    if (string.IsNullOrEmpty(ar)) continue;
                    List<TopEntry> lst;
                    if (!byArtist.TryGetValue(ar, out lst)) { lst = new List<TopEntry>(); byArtist[ar] = lst; aOrder.Add(ar); }
                    lst.Add(all[i]);
                }
                // candidatos: artistas con >=2 canciones distintas puestas (un solo tema no amerita disco)
                List<string> cand = new List<string>();
                Dictionary<string, long> aTot = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < aOrder.Count; i++)
                {
                    string ar = aOrder[i];
                    List<TopEntry> lst = byArtist[ar];
                    if (lst.Count < 2) continue;
                    long t = 0; for (int j = 0; j < lst.Count; j++) t += lst[j].C;
                    aTot[ar] = t; cand.Add(ar);
                }
                cand.Sort(delegate (string a, string b)
                {
                    long ta = aTot[a], tb = aTot[b];
                    if (tb != ta) return (tb > ta) ? 1 : -1;
                    return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
                });
                int amax = (cand.Count < 10) ? cand.Count : 10;   // hasta 10 artistas mas puestos
                for (int ai = 0; ai < amax; ai++)
                {
                    string ar = cand[ai];
                    List<TopEntry> lst = byArtist[ar];
                    lst.Sort(delegate (TopEntry x, TopEntry y)
                    {
                        if (y.C != x.C) return y.C - x.C;
                        return string.Compare(x.T.Path, y.T.Path, StringComparison.OrdinalIgnoreCase);
                    });
                    int take = (lst.Count < TopMax) ? lst.Count : TopMax;
                    Album d = new Album();
                    // RANKING VISIBLE: el puesto (#1..#10, por total de reproducciones) va en la etiqueta. Tambien
                    // va en Folder (la CLAVE de la celda horneada): si un artista cambia de puesto, su etiqueta se
                    // re-hornea; con la clave vieja se habria quedado el numero anterior pegado en el cache.
                    d.IsTop = true; d.Letter = TopMark; d.Folder = "::TOPART::" + (ai + 1) + "|" + ar;
                    d.Artist = "TOP #" + (ai + 1); d.Name = ar;             // AlbumLabel -> "TOP #1 - Depeche Mode"
                    d.Tracks = new List<Track>();
                    d.TrackCovers = new List<string>();
                    d.TrackInfo = new List<string>();
                    d.TrackAlbums = new List<Album>();
                    List<string> cyc = new List<string>();
                    for (int i = 0; i < take; i++)
                    {
                        TopEntry te = lst[i];
                        d.Tracks.Add(te.T);
                        d.TrackCovers.Add(te.A.CoverPath);
                        d.TrackInfo.Add(AlbumLabel(te.A));
                        d.TrackAlbums.Add(te.A);
                        if (te.A.CoverPath != null && !cyc.Contains(te.A.CoverPath)) cyc.Add(te.A.CoverPath);
                    }
                    d.CycleCovers = cyc;
                    d.CoverPath = (cyc.Count > 0) ? cyc[0] : null;
                    totals[d] = aTot[ar];
                    discs.Add(d);
                }
            }

            // 3b) disco TOP de VIDEOS (de videoCounts, recorriendo los discos con video)
            if (videoCounts.Count > 0 && videoAlbums != null)
            {
                List<TopEntry> vids = new List<TopEntry>();
                for (int i = 0; i < videoAlbums.Count; i++)
                {
                    Album va = videoAlbums[i];
                    for (int j = 0; j < va.VideoFiles.Count; j++)
                    {
                        string vf = va.VideoFiles[j];
                        int c;
                        if (vf != null && videoCounts.TryGetValue(vf, out c))
                        { TopEntry te = new TopEntry(); te.V = vf; te.C = c; te.A = va; vids.Add(te); }
                    }
                }
                if (vids.Count > 0)
                {
                    vids.Sort(delegate (TopEntry x, TopEntry y)
                    {
                        if (y.C != x.C) return y.C - x.C;
                        return string.Compare(x.V, y.V, StringComparison.OrdinalIgnoreCase);
                    });
                    int vtake = (vids.Count < TopMax) ? vids.Count : TopMax;
                    Album vd = new Album();
                    vd.IsTop = true; vd.TopIsVideo = true; vd.Letter = TopMark; vd.Folder = "::TOPVID::";
                    vd.Artist = "TOP 100"; vd.Name = "Videos";
                    vd.VideoFiles = new List<string>();
                    vd.TrackCovers = new List<string>();
                    vd.TrackInfo = new List<string>();
                    vd.TrackAlbums = new List<Album>();
                    List<string> vcyc = new List<string>();
                    long vtotal = 0;
                    for (int i = 0; i < vtake; i++)
                    {
                        TopEntry te = vids[i];
                        vd.VideoFiles.Add(te.V);
                        vd.TrackCovers.Add(te.A.CoverPath);
                        vd.TrackInfo.Add(AlbumLabel(te.A));
                        vd.TrackAlbums.Add(te.A);
                        if (te.A.CoverPath != null && !vcyc.Contains(te.A.CoverPath)) vcyc.Add(te.A.CoverPath);
                        vtotal += te.C;
                    }
                    vd.CycleCovers = vcyc;
                    vd.CoverPath = (vcyc.Count > 0) ? vcyc[0] : null;
                    totals[vd] = vtotal;
                    discs.Add(vd);
                }
            }

            // 4) ordenar por CLASE (genero primero, luego videos, luego artistas) y dentro de
            //    cada clase por total de reproducciones. Asi quedan agrupados y comodos de ver.
            discs.Sort(delegate (Album x, Album y)
            {
                int cx = x.TopIsVideo ? 1 : ((x.Folder != null && x.Folder.StartsWith("::TOPART::", StringComparison.Ordinal)) ? 2 : 0);
                int cy = y.TopIsVideo ? 1 : ((y.Folder != null && y.Folder.StartsWith("::TOPART::", StringComparison.Ordinal)) ? 2 : 0);
                if (cx != cy) return cx - cy;
                long tx = totals[x], ty = totals[y];
                if (ty != tx) return (ty > tx) ? 1 : -1;
                return string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);
            });
            topDiscs = discs;
        }

        private int pastCredAncho;   // el ancho con el que se acomodo la capsula de creditos la ultima vez

        private void UpdateCredits()
        {
            if (pastCred == null) return;
            if (credits <= 0) { pastCred.Etiqueta = "Inserta una moneda"; pastCred.Valor = ""; pastCred.Acento = Color.FromArgb(255, 205, 90); }
            else { pastCred.Etiqueta = "Creditos"; pastCred.Valor = credits.ToString(); pastCred.Acento = Color.FromArgb(120, 240, 140); }
            // Y SI AHORA PIDE OTRO ANCHO, HAY QUE VOLVER A ACOMODAR.
            //
            // Los dos letreros miden cosas muy distintas -"Creditos 1" y "Inserta una moneda" se llevan mas
            // de cien pixeles- y el ancho de la capsula se calcula al acomodar la pantalla, no aqui. Al
            // gastar el ultimo credito el texto pasaba al largo DENTRO de la capsula medida para el corto, y
            // se cortaba a media palabra. Se veia en la rocola del bar: "Inserta una mon".
            //
            // Solo si CAMBIO: de "Creditos 1" a "Creditos 2" mide lo mismo, y rehacer el acomodo de la
            // pantalla en cada moneda seria trabajo tirado veinte veces en una noche movida.
            if (pastCred.Height >= 8)
            {
                int quiere = PastillaView.Ancho(pastCred.Etiqueta, pastCred.Valor, pastCred.Height, this.Font.Familia, pastCred.ConPortadas);   // EN LINUX: la FontFamily de la letra de la ventana (la Font del formulario: una Letra, Nativo/Form1.Ventana.cs; FontFamily.Name -> Familia) por su nombre: PastillaView.Ancho ya traducida (Form1.Vistas.cs) la pide asi
                if (quiere != pastCredAncho) { pastCredAncho = quiere; LayoutControls(); }
            }
            pastCred.Invalidate();
        }

        // Reproduce el siguiente elemento (cancion o video). Tambien sirve para SALTAR el actual.
        private void PlayNext()
        {
            VigiaPantalla.Hace("empezar la siguiente cancion");
            DisposePlaybackNow();      // detiene cualquier cancion (se desuscribe antes; no re-dispara)
            StopVideoPlayback();       // detiene cualquier video

            if (queue.Count == 0)
            {
                nowPlaying = null;
                RefrescaCola();   // que se borre la marca de "SONANDO" de la lista del disco
                progress.Value = 0; lblTime.Text = "0:00 / 0:00";
                ApplyGenreBackground(null, null);
                LayoutControls(); this.Invalidate();
                UpdateNowPlayingUI();
                SaveState();   // estado vivo: ya no suena nada (los creditos que queden se conservan)
                return;
            }

            sonoAntes = nowPlaying;   // lo que sono justo antes (para el nivel por disco, NivelDisco.cs)
            nowPlaying = queue[0];
            queue.RemoveAt(0); RefrescaCola();   // (nowPlaying ya esta puesto: la marca de "SONANDO" sale en la misma pasada)
            SaveState();   // estado vivo: cambio lo que suena / la cola (para reanudar tras un corte de luz)

            if (nowPlaying.IsVideo)
            {
                bgAccentTarget = DefaultAccent;       // el video no tiene genero
#if ROCOLA_GPU
                if (estadoColorDirecto) CambioElAcentoDelPanel(bgAccentTarget);
#endif
                bgGeneroTarget = DefaultAccent; bgPort1 = SinColor; bgPort2 = SinColor; bgSinGenero = false; bgArtistaFijo = false;   // ni caratula que aporte
                StartVideoItem(nowPlaying.VideoPath);
            }
            else
            {
                nowPlaying.Song.EnsureTags();         // lee ID3 ahora (genero -> color de fondo)
                // Se apunta SOLO si el archivo trae etiqueta de verdad. Antes se apuntaba siempre, y en una
                // cancion sin etiqueta eso guardaba "Otros" y PISABA lo que la cascada habia deducido: la
                // pastilla decia "Pop" en la lista y al ponerla cambiaba a "Otros". Ese era el fallo.
                if (nowPlaying.Song.Path != null && !string.IsNullOrEmpty(nowPlaying.Song.Genre))
                { songGenre[nowPlaying.Song.Path] = GenreLabel(nowPlaying.Song.Genre); statsDirty = true; topDirty = true; }   // captura genero para los discos TOP
                ApplyGenreBackground(nowPlaying.Song, nowPlaying.Disc);
                PlayTrack(nowPlaying.Song);
            }
            LayoutControls(); this.Invalidate();
            UpdateNowPlayingUI();
        }

        // SALTAR: salta el elemento actual (cancion o video). Los CREDITOS son LO ULTIMO de la fila: solo se
        // borran cuando ya no queda NADA sonando NI en cola (asi SALTAR nunca borra dinero mientras haya musica
        // pendiente). Con todo vacio, UNA pulsacion de SALTAR borra los creditos (para cerrar el negocio).
        private void SkipSong()
        {
            if (nowPlaying != null || queue.Count > 0) { PlayNext(); return; }   // salta (o reanuda la cola si quedo detenida); PlayNext guarda el estado
            if (credits > 0)
            {
                credits = 0; UpdateCredits(); SaveState();
                ShowToast("Creditos borrados", Color.FromArgb(200, 130, 35));
            }
        }

        private void GuardaTodoAlCerrar()
        {
            CancelaPlanesBiblioteca();
            try { if (preparaRepasoTh != null && preparaRepasoTh.IsAlive) preparaRepasoTh.Join(1200); } catch { }
            if (startupReadPending) return;   // no sobrescribir datos anteriores con tablas aun vacias
            try { if (durScanTh != null && durScanTh.IsAlive) durScanTh.Join(1200); } catch { }

            try { SaveDurFast(); } catch { }
            try { if (statsDirty) { statsDirty = false; SaveStats(false); } } catch { }
            try { GuardaNoche(false); } catch { }   // y lo mas pedido esta noche (AtraccionGpu.cs), antes de esperar a los guardados
            WaitDataWrites(15000);

            // Un append que fallo vuelve a poner sus lineas en la cola. Segundo intento corto: cubre una
            // desconexion momentanea sin convertir el cierre en una espera indefinida.
            try { SaveDurFast(); } catch { }   // ROCOLA OS g601: (XP) try { SaveIaDone(); SaveDeepDone(); SaveDurFast(); } catch { } — las tablas de la cadena vieja (lo hecho por la IA, el repaso a fondo, los sellos de rocola_fuentes.txt) se borraron el 28-11-2026; las de volumen, tono y sonoridad de XP solo se leen (estimacion inicial de la cadena nueva)
            WaitDataWrites(5000);
        }
    }
}
