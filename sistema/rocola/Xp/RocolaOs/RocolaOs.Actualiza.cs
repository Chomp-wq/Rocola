// LAS ACTUALIZACIONES DEL SISTEMA, VISTAS Y PEDIDAS DESDE LA ROCOLA (4-12-2026; la seccion «Actualizaciones» de Ctrl+F3, RocolaOs.UnicaActualizaciones.cs; peticion
// del dueno: ver que version corre y cual es la ultima, mirar, bajar con progreso, detener, reiniciar para instalar y ver como acabo).
//
// QUIEN HACE QUE. El guion del sistema usr/bin/rocola-actualiza baja y prepara el sistema nuevo (todo en la otra copia A/B del disco, como siempre) y va
// dejando su estado en /run/rocola-actualiza-estado (claves=valor, de una pieza); esta clase solo LEE ese estado (cada 0,5 s con la seccion abierta y nada
// con ella cerrada: nadie la llama) y le manda cuatro ordenes, por su nombre y sin interprete ni texto del usuario en la linea:
//   rocola-actualiza mirar     «Buscar ahora»: pregunta a GitHub sin bajar nada
//   rocola-actualiza bajar     «Descargar»: baja el sistema nuevo ahora, con su progreso (aunque «Actualizarse sola» este apagado)
//   rocola-actualiza detener   «Detener»: corta la descarga sin dejar restos y SIN marcar la version como mala
// y, con el sistema LISTO, «Reiniciar ahora» reinicia el equipo por la via que CONSERVA creditos, cola y lo que suena (RocolaOsActualizaMadrugada.PideReinicio:
// /run/rocola-reinicia-equipo-ya y SIGUSR1; el lanzador reinicia con rocola-xp ya cerrada, asi el apagado nunca le manda el SIGTERM del boton de poder, que
// borra el estado) o «Mas tarde» (entra al siguiente encendido, o sola de madrugada con el interruptor de la fase 1).
// El guion sigue vivo aunque la rocola se reabra a media descarga: el estado lleva «t» (los segundos de /proc/uptime al escribirlo); si pasan 20 s sin que
// cambie estando en una fase de trabajo, esa descarga se da por interrumpida (nadie la escribe).
//
// DESPUES DEL REINICIO se lee lo que dejo el sistema en \rocola-os\sistema.txt (S99rocola: «el sistema N quedo bien»; el initramfs: «el sistema nuevo (b) no
// arranco bien: se volvio al anterior (a)») y sistema-malas: «Ya tienes el sistema N» o, en rojo, que volvio al anterior y por que.
// Para probarlo: ROCOLA_DISCO (la carpeta donde esta rocola-os; /rocola/disco), ROCOLA_ACTUALIZA_DATOS (la de la bitacora; la madre de los datos de rocola-xp).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal sealed class RocolaOsActualizaEstado
        {
            internal string Fase = "", Corre = "", Ultima = "", Archivo = "", Mensaje = "", Error = "", Hora = "", Modo = "", Que = "";
            internal long Bytes, Total, Hecho, Todo, T;
            internal bool Hay;
            // «clave=valor» por renglon (lo que escribe rocola-actualiza); lo que no se entiende se ignora
            internal static RocolaOsActualizaEstado Parsea(string texto)
            {
                RocolaOsActualizaEstado e = new RocolaOsActualizaEstado();
                if (string.IsNullOrEmpty(texto)) return e;
                e.Hay = true;
                foreach (string r in texto.Split('\n'))
                {
                    int i = r.IndexOf('=');
                    if (i <= 0) continue;
                    string k = r.Substring(0, i).Trim(), v = r.Substring(i + 1).Trim();
                    if (v.Length > 300) v = v.Substring(0, 300);
                    long n;
                    switch (k)
                    {
                        case "fase": e.Fase = v; break;
                        case "corre": e.Corre = v; break;
                        case "ultima": e.Ultima = v; break;
                        case "archivo": e.Archivo = v; break;
                        case "mensaje": e.Mensaje = v; break;
                        case "error": e.Error = v; break;
                        case "hora": e.Hora = v; break;
                        case "modo": e.Modo = v; break;
                        case "que": e.Que = v; break;   // (la 55, B8) sistema | programa
                        case "bytes": if (long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) e.Bytes = n; break;
                        case "total": if (long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) e.Total = n; break;
                        case "hecho": if (long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) e.Hecho = n; break;
                        case "todo": if (long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) e.Todo = n; break;
                        case "t": if (long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) e.T = n; break;
                    }
                }
                return e;
            }
        }

        internal static class RocolaOsActualiza
        {
            internal const string Nombre = "actualiza", Guion = "rocola-actualiza", ClaveSolo = "actualizar_solo";
            // sin cambiar en tanto tiempo, una fase de trabajo se da por interrumpida (ROCOLA_ACTUALIZA_VIVO_S: las pruebas que dejan un estado escrito a mano)
            internal static long VivoSeg { get { string s = null; long v; try { s = Environment.GetEnvironmentVariable("ROCOLA_ACTUALIZA_VIVO_S"); } catch { } return !string.IsNullOrEmpty(s) && long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v > 0 ? v : 20; } }

            internal static string ArchivoEstado { get { return RocolaOs.Run("rocola-actualiza-estado"); } }
            internal static string ArchivoPendiente { get { return RocolaOs.Run("rocola-reinicio-sistema"); } }

            // ================================================================== el estado, leido
            private static RocolaOsActualizaEstado cache; private static long cacheMs = -1000;
            internal static RocolaOsActualizaEstado Estado()
            {
                long ahora = Environment.TickCount64;
                RocolaOsActualizaEstado c = cache;
                if (c != null && ahora - cacheMs < 300) return c;
                string t = null;
                try { string f = ArchivoEstado; if (File.Exists(f)) t = File.ReadAllText(f); } catch { }
                c = RocolaOsActualizaEstado.Parsea(t);
                cache = c; cacheMs = ahora;
                Muestrea(c, ahora);
                return c;
            }
            // para las pruebas: olvida lo leido (la siguiente lectura va al archivo)
            internal static void Olvida() { cache = null; cacheMs = -1000; lock (muestras) muestras.Clear(); }

            // los segundos de /proc/uptime (0 si no se puede leer: entonces no se juzga si esta vivo)
            internal static long Uptime()
            {
                try
                {
                    string t = File.ReadAllText("/proc/uptime");
                    int i = t.IndexOf('.'); if (i < 0) i = t.IndexOf(' ');
                    long n; if (i > 0 && long.TryParse(t.Substring(0, i), NumberStyles.None, CultureInfo.InvariantCulture, out n)) return n;
                }
                catch { }
                return 0;
            }
            internal static bool EsDeTrabajo(string f) { return f == "mirando" || f == "bajando" || f == "comprobando" || f == "preparando"; }
            internal static bool Vivo(RocolaOsActualizaEstado e)
            {
                long up = Uptime();
                // (revision 51, A1) «mirando» pasa ratos sin escribir el estado (la hora por NTP hasta 30 s, la llave en las memorias USB y la pregunta a GitHub hasta 60 s):
                // se le dan 70 s mas antes de darla por interrumpida (el guion tambien lo escribe antes y despues de cada uno)
                return up == 0 || e.T == 0 || up - e.T <= VivoSeg + (e.Fase == "mirando" ? 70 : 0);
            }
            // la fase de verdad: una de trabajo que nadie escribe hace tiempo es «interrumpida»; sin estado (nada ha corrido en este encendido), «sin_estado»
            internal static string Fase(RocolaOsActualizaEstado e)
            {
                if (!e.Hay || e.Fase.Length == 0) return "sin_estado";
                if (EsDeTrabajo(e.Fase) && !Vivo(e)) return "interrumpida";
                return e.Fase;
            }
            internal static string Fase() { return Fase(Estado()); }
            // lo que se esta haciendo (nuestro guion corriendo, o el estado fresco de uno)
            internal static bool Ocupado { get { return lanzado != 0 || EsDeTrabajo(Fase()); } }
            internal static bool Descargando { get { string f = Fase(); return f == "bajando" || f == "comprobando" || f == "preparando"; } }

            // ================================================================== lo que corre y como se pide
            private static int lanzado;   // 1 mientras un «mirar» o un «bajar» que lanzo esta clase sigue corriendo
            internal static string RutaDelGuion()
            {
                try
                {
                    string path = Environment.GetEnvironmentVariable("PATH") ?? "";
                    foreach (string d in path.Split(':')) { if (d.Length == 0) continue; string f = Path.Combine(d, Guion); if (File.Exists(f)) return f; }
                }
                catch { }
                return null;
            }
            private static string noSePuedeMemo; private static long noSePuedeMs = -100000;
            // (revision 51, A8) lo que lee Ctrl+F3 cada 0,5 s en el hilo de la pantalla: recorrer el PATH no hace falta tan seguido (la 68: 30 s en lugar de 2; el celular lo pide
            // cada 2,5 s y con 2 s lo recorria cada vez: 12 busquedas por todas las carpetas del PATH por minuto, y el guion es parte del sistema, no aparece solo)
            internal static string NoSePuedeCache()
            {
                long t = Environment.TickCount64;
                if (t - noSePuedeMs > 30000) { noSePuedeMemo = NoSePuede(); noSePuedeMs = t; }
                return noSePuedeMemo;
            }
            internal static string NoSePuede()
            {
                if (!RocolaOs.Activo) return "Necesita Rocola OS encendido.";
                if (RutaDelGuion() == null) return "Falta el guion «rocola-actualiza» del sistema: aquí no se puede.";
                return null;
            }
            internal static int Pedidos;   // (pruebas) cuantas ordenes lanzo
            private static bool Lanza(string orden, bool unaSola)
            {
                if (NoSePuede() != null) return false;
                if (unaSola && Interlocked.Exchange(ref lanzado, 1) != 0) return false;
                Interlocked.Increment(ref Pedidos);
                RocolaOs.Apunta(Nombre, "rocola-actualiza " + orden);
                Thread h = new Thread(delegate ()
                {
                    try
                    {
                        ProcessStartInfo psi = PreparaGuion(orden);
                        using (Process p = Process.Start(psi))
                        {
                            if (p != null)
                            {
                                p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { };
                                p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { };
                                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                                try { p.StandardInput.Close(); } catch { }
                                p.WaitForExit();
                            }
                        }
                    }
                    catch (Exception ex) { RocolaOs.Falla(Nombre, "llamar a rocola-actualiza " + orden, ex); }
                    finally { if (unaSola) Volatile.Write(ref lanzado, 0); Olvida(); }
                });
                h.IsBackground = true; h.Name = "rocola-actualiza";
                h.Start();
                return true;
            }
            // COMO SE LLAMA AL GUION (tambien para --prueba-actualiza-madrugada). (La 59, ERRORES-59 punto 29) con la carpeta de datos DEL SISTEMA
            // (/rocola/datos, la madre de la de rocola-xp) y la de rocola-xp aparte, como lo llama S99rocola: antes heredaba ROCOLA_DATOS=/rocola/datos/xp
            // y el guion la tomaba por la suya: bajaba el sistema al disco de la musica en vez de al espacio de Rocola OS, escribia su bitacora en xp/
            // (donde Ctrl+F3 -> Actualizaciones no la lee) y un programa nuevo lo dejaba donde el lanzador no lo busca
            internal static ProcessStartInfo PreparaGuion(string orden)
            {
                ProcessStartInfo psi = new ProcessStartInfo(Guion) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
                psi.ArgumentList.Add(orden);   // (por su nombre, por el PATH; la orden es de las tres fijas, nunca texto de nadie)
                psi.Environment["ROCOLA_DATOS"] = DatosRaiz;
                psi.Environment["ROCOLA_XP_DATOS"] = CarpetaDatos;
                return psi;
            }
            // (la 59, ERRORES-59 punto 29) LA BITACORA SUELTA: hasta la 58 lo lanzado desde el telefono o Ctrl+F3 escribia su bitacora en xp/
            // (rocola_actualizaciones.txt de rocola-xp, con los «Bajado el sistema N»). Una vez, con el lanzador, se junta al final de la del sistema
            // (con un renglon que lo dice) y la suelta se borra; si algo falla, no se borra nada.
            internal static void JuntaBitacoraSueltaDeFondo()
            {
                if (!RocolaOs.Activo || !RocolaOsActualizaMadrugada.ConLanzador) return;
                string xp = CarpetaDatos, raiz = DatosRaiz;
                if (string.Equals(Path.GetFullPath(xp).TrimEnd('/'), Path.GetFullPath(raiz).TrimEnd('/'), StringComparison.Ordinal)) return;
                if (!File.Exists(Path.Combine(xp, "rocola_actualizaciones.txt"))) return;
                RocolaOs.Hilo("actualiza-bitacora-suelta", delegate
                {
                    string r = JuntaBitacoraSuelta(xp, raiz, DateTime.Now);
                    if (r != null) RocolaOs.Apunta(Nombre, r);
                });
            }
            // lo que hace, con sus carpetas (para la prueba); lo que hay que apuntar, o null si no habia nada
            internal static string JuntaBitacoraSuelta(string xp, string raiz, DateTime ahora)
            {
                string suelta = Path.Combine(xp, "rocola_actualizaciones.txt"), buena = Path.Combine(raiz, "rocola_actualizaciones.txt");
                try
                {
                    if (!File.Exists(suelta) || RocolaOsArchivos.EsEnlace(suelta)) return null;
                    byte[] b = File.ReadAllBytes(suelta);
                    if (b.Length > 0)
                    {
                        string cab = ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " (la 59) lo que habia quedado en xp/rocola_actualizaciones.txt (actualizaciones lanzadas desde el telefono o Ctrl+F3):\n";
                        byte[] c = new UTF8Encoding(false).GetBytes(cab);
                        using (FileStream f = new FileStream(buena, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                        {
                            f.Write(c, 0, c.Length); f.Write(b, 0, b.Length);
                            if (b[b.Length - 1] != (byte)'\n') f.WriteByte((byte)'\n');
                            f.Flush(true);
                        }
                    }
                    File.Delete(suelta);
                    return "la bitacora de actualizaciones que habia quedado en " + xp + " (" + b.Length + " bytes) se junto con la del sistema (" + buena + ") y se borro";
                }
                catch (Exception ex) { return "no se pudo juntar la bitacora de actualizaciones de " + xp + " con la del sistema: " + ex.Message; }
            }
            internal static bool Mirar() { return !Ocupado && Lanza("mirar", true); }
            internal static bool Bajar() { return !Ocupado && Lanza("bajar", true); }
            // (revision 51, G6) el guion atiende «detener» tambien al comprobar y al preparar
            internal static bool Detener() { return Descargando && Lanza("detener", false); }

            // «Reiniciar ahora»: solo con el sistema listo y con el lanzador; false si no se pudo
            internal static string NoPuedeReiniciar()
            {
                if (!RocolaOs.Activo) return "Necesita Rocola OS encendido.";
                if (!RocolaOsActualizaMadrugada.ConLanzador) return "Solo con el lanzador de Rocola OS: aquí nadie volvería a abrir la rocola.";
                return null;
            }
            internal static bool Reinicia(string motivo)
            {
                if (NoPuedeReiniciar() != null) return false;
                return RocolaOsActualizaMadrugada.PideReinicio(motivo, "REINICIO DEL EQUIPO para instalar el sistema nuevo (a mano: «Reiniciar ahora»)");
            }

            // ================================================================== el avance: velocidad y lo que falta
            private static readonly List<long[]> muestras = new List<long[]>();   // {tick ms, bytes bajados en total}
            private static string muestrasDe = "";
            private static void Muestrea(RocolaOsActualizaEstado e, long ahora)
            {
                lock (muestras)
                {
                    if (!e.Hay || e.Fase != "bajando" || !Vivo(e)) { muestras.Clear(); muestrasDe = ""; return; }
                    string de = e.Ultima + "|" + e.Todo;
                    if (de != muestrasDe) { muestras.Clear(); muestrasDe = de; }
                    long b = e.Hecho + e.Bytes;
                    if (muestras.Count == 0 || muestras[muestras.Count - 1][1] != b) muestras.Add(new long[] { ahora, b });
                    while (muestras.Count > 2 && ahora - muestras[0][0] > 10000) muestras.RemoveAt(0);
                }
            }
            // bytes por segundo medidos en los ultimos segundos (0 si aun no hay dos muestras con 2 s entre ellas)
            internal static double Velocidad()
            {
                lock (muestras)
                {
                    if (muestras.Count < 2) return 0;
                    long[] a = muestras[0], z = muestras[muestras.Count - 1];
                    long ms = z[0] - a[0];
                    return ms < 2000 || z[1] < a[1] ? 0 : (z[1] - a[1]) * 1000.0 / ms;
                }
            }
            // 0 a 1 (-1: no se puede saber): al bajar, lo bajado de todos los archivos contra la suma; al preparar, lo leido del .gz contra su tamano
            internal static double Fraccion(RocolaOsActualizaEstado e)
            {
                string f = Fase(e);
                if (f == "bajando") { long hecho = e.Hecho + e.Bytes; return e.Todo > 0 ? Math.Max(0, Math.Min(1, hecho / (double)e.Todo)) : e.Total > 0 ? Math.Max(0, Math.Min(1, e.Bytes / (double)e.Total)) : -1; }
                if (f == "preparando") return e.Total > 0 ? Math.Max(0, Math.Min(1, e.Bytes / (double)e.Total)) : -1;
                return -1;
            }

            // ================================================================== los textos (palabras sencillas)
            internal static string Mb(long bytes)
            {
                double m = bytes / 1048576.0;
                string s = m >= 10 ? ((long)Math.Round(m)).ToString(CultureInfo.InvariantCulture) : m.ToString("0.0", CultureInfo.InvariantCulture).Dec();
                return s;
            }
            internal static string Duracion(double seg)
            {
                long s = (long)Math.Round(Math.Max(0, seg));
                if (s < 60) return s.ToString(CultureInfo.InvariantCulture) + " s";
                if (s < 3600) return (s / 60).ToString(CultureInfo.InvariantCulture) + " min " + (s % 60).ToString(CultureInfo.InvariantCulture) + " s";
                return (s / 3600).ToString(CultureInfo.InvariantCulture) + " h " + (s % 3600 / 60).ToString(CultureInfo.InvariantCulture) + " min";
            }
            internal static string Porcentaje(double f) { return ((int)Math.Floor(f * 100 + 0.0001)).ToString(CultureInfo.InvariantCulture) + " %"; }
            internal static string Velocidades(double bps) { return Mb((long)bps) + " MB/s"; }
            // «312 de 1450 MB · 21 % · 4,2 MB/s · faltan 4 min 5 s»
            internal static string Detalle(RocolaOsActualizaEstado e)
            {
                string f = Fase(e);
                double fr = Fraccion(e);
                if (f == "bajando")
                {
                    long hecho = e.Hecho + e.Bytes;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(Mb(hecho)).Append(" de ").Append(e.Todo > 0 ? Mb(e.Todo) : "?").Append(" MB");
                    if (fr >= 0) sb.Append(" · ").Append(Porcentaje(fr));
                    double v = Velocidad();
                    if (v > 0) { sb.Append(" · ").Append(Velocidades(v)); if (e.Todo > hecho) sb.Append(" · faltan ").Append(Duracion((e.Todo - hecho) / v)); }
                    return sb.ToString();
                }
                if (f == "preparando") return "Descomprimiendo " + e.Archivo + (fr >= 0 ? " · " + Porcentaje(fr) : "");
                if (f == "comprobando") return "Comprobando " + (e.Archivo.Length > 0 ? e.Archivo : "lo bajado") + "…";
                return "";
            }

            // ================================================================== lo que dejo el ultimo reinicio
            internal static string Disco { get { string d = null; try { d = Environment.GetEnvironmentVariable("ROCOLA_DISCO"); } catch { } return string.IsNullOrEmpty(d) ? "/rocola/disco" : d.TrimEnd('/'); } }
            internal static string ArchivoSistemaTxt { get { return Disco + "/rocola-os/sistema.txt"; } }
            internal static string ArchivoMalas { get { return Disco + "/rocola-os/sistema-malas"; } }
            // la carpeta de la bitacora (rocola_actualizaciones.txt): la de datos de la rocola, madre de los de rocola-xp
            internal static string DatosRaiz
            {
                get
                {
                    string d = null; try { d = Environment.GetEnvironmentVariable("ROCOLA_ACTUALIZA_DATOS"); } catch { }
                    if (!string.IsNullOrEmpty(d)) return d;
                    string xp = CarpetaDatos;
                    try { if (string.Equals(Path.GetFileName(xp.TrimEnd('/')), "xp", StringComparison.Ordinal)) return Path.GetDirectoryName(xp.TrimEnd('/')); } catch { }
                    return xp;
                }
            }
            // (la 53, Y8) LO QUE LEE DEL DISCO, FUERA DEL HILO DE LA PANTALLA: sistema.txt (del NTFS, que durante una actualizacion esta escribiendo
            // 1,4 GB con sync cada 10 s), rocola_os.txt, rocola_config.txt y la bitacora se leian en el hilo de Ctrl+F3 en cada refresco. Ahora la
            // primera vez (o tras cambiar de clave u «olvidar») se lee aqui, una vez, y despues lo mira un hilo de fondo cuando lo ultimo tiene mas de
            // «frescoMs»; el hilo de la pantalla solo ve lo ultimo. Lo que se ve es lo mismo (con un refresco de retraso al cambiar el archivo).
            private sealed class Memo<T>
            {
                private readonly RocolaOsHiloFijo lector = new RocolaOsHiloFijo("actualiza-lee");   // (la 67, tercera vuelta) antes nacia un hilo en cada refresco. Uno por archivo: sistema.txt esta en el NTFS y, si tarda, no atora la bitacora
                private readonly object c = new object(); private readonly int frescoMs; private T val; private string clave; private long ms; private bool tiene; private int ocupado;
                internal Memo(int frescoMs) { this.frescoMs = frescoMs; }
                internal void Olvida() { lock (c) tiene = false; }
                internal T Da(string k, Func<T> lee)
                {
                    bool sincrona;
                    lock (c)
                    {
                        sincrona = !tiene || clave != k;
                        if (!sincrona)
                        {
                            if (Environment.TickCount64 - ms >= frescoMs && System.Threading.Interlocked.CompareExchange(ref ocupado, 1, 0) == 0)
                            {
                                try
                                {
                                    lector.Encarga(delegate
                                    {
                                        try { T v = lee(); lock (c) { if (clave == k) { val = v; ms = Environment.TickCount64; } } }
                                        catch { }
                                        finally { System.Threading.Interlocked.Exchange(ref ocupado, 0); }
                                    });
                                }
                                catch { System.Threading.Interlocked.Exchange(ref ocupado, 0); }
                            }
                            return val;
                        }
                    }
                    T v0 = lee();
                    lock (c) { val = v0; clave = k; ms = Environment.TickCount64; tiene = true; }
                    return v0;
                }
            }
            private static readonly Memo<Suceso> memoSuceso = new Memo<Suceso>(2000);
            private static readonly Memo<bool> memoSolo = new Memo<bool>(5000);
            private static readonly Memo<List<string[]>> memoBit = new Memo<List<string[]>>(2000);
            internal sealed class Suceso { internal bool Bien; internal string Version = "", Anterior = "", Cuando = ""; }
            // el ultimo «quedo bien» o «no arranco bien» de sistema.txt (null si no hay ninguno o es de hace mas de 7 dias, o el reloj no cuadra)
            internal static Suceso UltimoSuceso(string corre) { return memoSuceso.Da(corre ?? "", () => UltimoSucesoLee(corre)); }
            internal static Suceso UltimoSucesoLee(string corre)
            {
                try
                {
                    string f = ArchivoSistemaTxt;
                    if (!File.Exists(f)) return null;
                    string[] ls = File.ReadAllLines(f);
                    for (int i = ls.Length - 1; i >= 0; i--)
                    {
                        string l = ls[i];
                        bool bien = l.Contains(" quedo bien"), mal = l.Contains("no arranco bien");
                        if (!bien && !mal) continue;
                        DateTime t; string cuando = l.Length >= 16 ? l.Substring(0, 16) : "";
                        if (cuando.Length == 16 && DateTime.TryParseExact(cuando, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
                        {
                            TimeSpan edad = DateTime.Now - t;
                            if (edad.TotalDays > 7 && edad.TotalDays < 3650) return null;
                        }
                        Suceso s = new Suceso { Bien = bien, Cuando = cuando };
                        if (bien)
                        {
                            int a = l.IndexOf("el sistema ", StringComparison.Ordinal);
                            if (a >= 0) { string r = l.Substring(a + 11); int sp = r.IndexOf(' '); s.Version = Limpia(sp > 0 ? r.Substring(0, sp) : r); }
                            if (corre != null && corre.Length > 0 && s.Version != corre) return null;   // (ya hubo otro cambio despues: ese ya no es el de ahora)
                        }
                        else
                        {
                            // la mala es la ultima de sistema-malas; el anterior (a donde se volvio), el que corre ahora
                            try { string[] m = File.ReadAllLines(ArchivoMalas); for (int j = m.Length - 1; j >= 0; j--) if (m[j].Trim().Length > 0) { s.Version = Limpia(m[j].Trim()); break; } } catch { }
                            s.Anterior = corre ?? "";
                        }
                        return s;
                    }
                }
                catch { }
                return null;
            }
            private static string Limpia(string v)
            {
                StringBuilder b = new StringBuilder();
                foreach (char c in v) { if (b.Length >= 24) break; if (char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_') b.Append(c); }
                return b.ToString();
            }

            // ================================================================== la bitacora de las actualizaciones
            // «Actualizarse sola»: la clave de rocola_os.txt de rocola-xp; si ahi no esta, la que el dueno pudo dejar en el rocola_config.txt DEL SISTEMA
            // (/rocola/datos/rocola_config.txt, el que lee rocola-actualiza; NO el de XP, que es <datos>/xp/rocola_config.txt y rocola-xp reescribe). Igual que el guion.
            internal static bool Solo() { return memoSolo.Da("", SoloLee); }
            internal static void SoloOlvida() { memoSolo.Olvida(); }   // (tras cambiarlo con el mando: lo que se ve ya es lo nuevo)
            private static bool SoloLee()
            {
                try
                {
                    string f = Path.Combine(CarpetaDatos, "rocola_os.txt");
                    string v = null;
                    if (File.Exists(f)) foreach (string l in File.ReadAllLines(f)) if (l.StartsWith(ClaveSolo + "=", StringComparison.Ordinal)) v = l.Substring(ClaveSolo.Length + 1).Trim();
                    if (v == null) { string s = Path.Combine(DatosRaiz, "rocola_config.txt"); if (File.Exists(s)) foreach (string l in File.ReadAllLines(s)) if (l.StartsWith(ClaveSolo + "=", StringComparison.Ordinal)) v = l.Substring(ClaveSolo.Length + 1).Trim(); }
                    if (v != null) return v != "0";
                }
                catch { }
                return RocolaOs.AjusteSiNo(ClaveSolo);
            }
            internal static string ArchivoBitacora { get { return Path.Combine(DatosRaiz, "rocola_actualizaciones.txt"); } }
            private static readonly string[] palabras = { "sistema", "descarga", "bajado", "llave de github", "actualiza", "portadas", "programa" };
            // las ultimas «cuantas» lineas que hablan de las actualizaciones (la bitacora tambien lleva lo del lanzador): {cuando, texto}; las mas nuevas ultimas
            internal static List<string[]> Bitacora(int cuantas) { return memoBit.Da(cuantas.ToString(CultureInfo.InvariantCulture), () => BitacoraLee(cuantas)); }
            internal static List<string[]> BitacoraLee(int cuantas)
            {
                List<string[]> r = new List<string[]>();
                try
                {
                    string f = ArchivoBitacora;
                    if (!File.Exists(f)) return r;
                    string[] ls;
                    using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        long ini = Math.Max(0, fs.Length - 24000);
                        fs.Seek(ini, SeekOrigin.Begin);
                        using (StreamReader sr = new StreamReader(fs, Encoding.UTF8)) { string t = sr.ReadToEnd(); ls = t.Split('\n'); if (ini > 0 && ls.Length > 0) ls[0] = ""; }
                    }
                    for (int i = ls.Length - 1; i >= 0 && r.Count < cuantas; i--)
                    {
                        string l = ls[i].TrimEnd('\r');
                        if (l.Length < 10) continue;
                        string bajo = l.ToLowerInvariant(); bool es = false;
                        foreach (string p in palabras) if (bajo.Contains(p)) { es = true; break; }
                        if (!es) continue;
                        string cuando = "", texto = l;
                        if (l.Length > 17 && l[4] == '-' && l[10] == ' ') { cuando = l.Substring(5, 11); texto = l.Substring(16).Trim(); }
                        r.Insert(0, new[] { cuando, texto });
                    }
                }
                catch { }
                return r;
            }

            // ================================================================== la luz de la seccion: 0 verde (al dia), 1 ambar (algo nuevo o en marcha), 2 rojo (algo fallo)
            private static Suceso luzSuceso; private static long luzSucesoMs = -100000; private static string luzSucesoDe;
            internal static int Luz()
            {
                RocolaOsActualizaEstado e = Estado();
                string f = Fase(e);
                int sis = f == "error" || f == "interrumpida" ? 2 : f == "hay_nueva" || EsDeTrabajo(f) || f == "lista" || f == "programa_lista" || f == "probando" || f == "espera" || f == "detenido" ? 1 : 0;
                // (revision 52, mejora a) UltimoSuceso lee sistema.txt y sistema-malas del NTFS: se guarda 2 s
                long t = Environment.TickCount64;
                if (t - luzSucesoMs > 2000 || luzSucesoDe != e.Corre) { luzSuceso = UltimoSuceso(e.Corre); luzSucesoMs = t; luzSucesoDe = e.Corre; }
                Suceso s = luzSuceso;
                if (s != null && !s.Bien) sis = Math.Max(sis, 2);
                if (RocolaOsPrograma.Aviso() != null) sis = Math.Max(sis, 2);   // (la 55, B8) un programa bajado que no se quedo en pie y la rocola volvio al de antes
                string pf = RocolaOsPgPaquete.Fase;
                int por = pf == "error" ? 2 : pf == "bajando" || pf == "mirando" || pf == "detenido" || RocolaOsPgPaquete.PartesFaltan > 0 && RocolaOsPgPaquete.PartesDeLaRed > 0 ? 1 : 0;
                return Math.Max(sis, por);
            }
        }
    }
}
