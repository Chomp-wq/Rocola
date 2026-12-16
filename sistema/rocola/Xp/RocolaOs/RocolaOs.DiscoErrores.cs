// AVISO SI EL DISCO DA ERRORES (la 55, B25, 15-12-2026). Una funcion de Rocola OS, «disco-errores» (encendida de fabrica con ROCOLA_OS=1;
// «disco-errores=0» en rocola_os.txt la apaga). No cambia nada de lo que se ve mientras el disco este bien: solo habla cuando el nucleo dice
// que el disco de la musica (o el de los datos) da errores.
//
// POR QUE: un disco que empieza a morir avisa en el nucleo semanas antes (sectores que no se leen, reintentos del controlador). En la rocola nadie
// lo ve: el dia que se muere, se pierde la musica. Con el aviso a tiempo el dueno la respalda.
//
// DE DONDE: del MISMO lector de /dev/kmsg que ya tiene la bitacora de las teclas (Plataforma/TeclasBitacora.cs; no se abre otro). Cada registro
// del nucleo pasa por DelNucleo (en el hilo de ese lector; barato: unas cuantas busquedas de texto). Ese lector ahora lee el nucleo DESDE EL
// ENCENDIDO (antes, solo desde ahora): lo de antes de abrir la rocola solo cuenta para el disco (lo de USB sigue siendo solo desde ahora), asi un
// error del arranque o de antes de reabrirse la rocola no se pierde. Que es un error del disco:
//   - del bloque: «I/O error, dev sda, sector ... op 0x0:(READ)» (tambien «critical medium error, dev sda» y el «blk_update_request: ...» de
//     nucleos viejos);
//   - «Buffer I/O error on dev sda1, logical block ..., async page read»;
//   - del controlador: «ata1.00: exception Emask ...» (uno por cada vez que el controlador se queja; sus renglones de detalle no cuentan);
//   - de los sistemas de archivos, solo con prioridad de error (0 a 3): «ntfs3(sda1): ...» o «ntfs3: sda1: ...», «EXT4-fs error (device loop0)»
//     y «EXT4-fs (loop0): ... error ...» (ARR55: estos se reconocen pero van APARTE, solo a la bitacora; ver abajo).
// Solo cuentan los del disco de la musica (lo montado en /rocola/disco) y los del de los datos (lo montado en /rocola/datos: un loop dentro del
// disco de la musica; cuenta el loop y el disco donde esta su archivo); una memoria USB que falla no es «el disco». Los dispositivos se buscan en
// /proc/mounts y /sys (el controlador ataN de cada disco) la primera vez y otra vez si llega un error de uno que no se conoce (como mucho cada minuto).
//
// DONDE SE VE: (1) la bitacora («[disco-errores] ...»): como mucho un renglon por minuto, con cuantos hubo desde el anterior y el ultimo tal
// cual; al arrancar, uno con los de antes; (2) un aviso en rojo en el telefono: «El disco de la música da errores de lectura: respalda tu música»,
// con cuantos hubo hoy y a que hora fue el ultimo (mientras haya habido uno en las ultimas 24 h); (3) Ctrl+F3 → Equipo → Estado: el renglon del
// disco en rojo con lo mismo; (4) rocola-vivo.txt: «disco_errores=hoy N total M ultimo HH:mm dev». La cuenta va por dia (el dia del diario: cambia a
// las 8 de la manana) y en memoria (se reinicia al apagar; lo de antes de abrir la rocola se vuelve a leer del nucleo al reabrirse).
// (ARR55) LOS RENGLONES DE LOS SISTEMAS DE ARCHIVOS (ntfs3, EXT4) NO SON «ERRORES DEL DISCO»: un apagon deja «Mark volume as dirty due to NTFS
// errors» o «EXT4-fs error» al reparar y no hay nada que respaldar. Se cuentan aparte («errores del sistema de archivos») y solo van a la
// bitacora; el aviso rojo del telefono, el renglon de Equipo y rocola-vivo.txt (disco_errores=) cuentan solo lo de E/S del bloque
// («I/O error, dev ...», «Buffer I/O error», «critical medium error») y del controlador (ata). El resumen «al abrir» se dice UNA vez por
// encendido de la computadora: la marca $ROCOLA_RUN/rocola-disco-errores-dichos (en memoria, se borra al apagar) guarda cuantos errores del disco
// ya dijo la bitacora en este encendido; la rocola reabierta solo dice «al abrir» si hay errores que todavia no se dijeron (los de mientras
// estaba cerrada o los que no alcanzo a apuntar si se cayo), y cuantos son.
// PARA PROBAR: ROCOLA_KMSG_ARCHIVO=<archivo> (un registro por renglon, como los de /dev/kmsg: «prioridad,secuencia,microsegundos,-;mensaje»; un
// renglon sin cabecera cuenta como un error de ahora) se lee EN LUGAR de /dev/kmsg; ROCOLA_KMSG_DISCOS=sda,loop0,ata1 dice cuales son los discos
// propios sin mirar /proc/mounts. La orden: rocola-xp --prueba-disco-errores (RocolaOs.DiscoErroresPrueba.cs).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraDiscoErrores()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsDiscoErrores.Nombre,
                Que = "cuenta los errores de lectura o escritura que el nucleo dice del disco de la musica y del de los datos (bitacora, Equipo y aviso en el telefono)",
                DeFabrica = true,
                Latido = f => RocolaOsDiscoErrores.Late(),
                Vivo = (f, sb) => RocolaOsDiscoErrores.Renglones(sb),
                AlCerrar = (f, razon) => RocolaOsDiscoErrores.AlCerrar(),
            });
        }
    }

    internal static class RocolaOsDiscoErrores
    {
        internal const string Nombre = "disco-errores";
        internal const long RenglonCadaMs = 60000, AvisoMs = 24L * 60 * 60 * 1000, BuscaOtraVezMs = 60000;
        internal static string[] MontajesPropios = { "/rocola/disco", "/rocola/datos" };
        private static readonly object cj = new object();

        // ---------------------------------------------------------------- que registro es un error del disco
        // El registro (como sale de /dev/kmsg). Devuelve el dispositivo que nombra («sda», «sda1», «loop0», «ata1») y si fue al escribir; null si no
        // es un error del disco. No mira si el disco es propio (eso es Propio).
        internal static string Clasifica(string registro, out bool escritura, out string mensaje, out long microsegundos)
        {
            escritura = false; mensaje = null; microsegundos = -1;
            if (string.IsNullOrEmpty(registro)) return null;
            int prioridad = 3;   // un renglon sin cabecera (archivo de prueba): un error
            int pc = registro.IndexOf(';');
            string msg;
            if (pc > 0 && char.IsDigit(registro[0]))
            {
                string[] cab = registro.Substring(0, pc).Split(',');
                int p; if (cab.Length >= 1 && int.TryParse(cab[0], NumberStyles.None, CultureInfo.InvariantCulture, out p)) prioridad = p & 7;
                long us; if (cab.Length >= 3 && long.TryParse(cab[2], NumberStyles.None, CultureInfo.InvariantCulture, out us)) microsegundos = us;
                int fin = registro.IndexOf('\n', pc);
                msg = fin < 0 ? registro.Substring(pc + 1) : registro.Substring(pc + 1, fin - pc - 1);
            }
            else
            {
                if (registro[0] == ' ') return null;   // un renglon de datos de un registro
                int fin = registro.IndexOf('\n');
                msg = fin < 0 ? registro : registro.Substring(0, fin);
            }
            msg = msg.Trim();
            if (msg.Length == 0) return null;
            string dev = null;
            int i;
            if ((i = msg.IndexOf("Buffer I/O error on dev ", StringComparison.Ordinal)) >= 0)
            {
                dev = Hasta(msg, i + 24, ',');
                escritura = msg.IndexOf("write", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            else if ((i = msg.IndexOf(" error, dev ", StringComparison.Ordinal)) >= 0)
            {
                dev = Hasta(msg, i + 12, ',');
                escritura = msg.IndexOf("WRITE", StringComparison.Ordinal) >= 0;
            }
            else if (msg.StartsWith("ata", StringComparison.Ordinal) && msg.IndexOf(": exception Emask", StringComparison.Ordinal) > 0)
            {
                int j = 3; while (j < msg.Length && char.IsDigit(msg[j])) j++;
                if (j > 3) dev = msg.Substring(0, j);
            }
            else if (prioridad <= 3 && msg.StartsWith("ntfs3", StringComparison.Ordinal))
            {
                if (msg.StartsWith("ntfs3(", StringComparison.Ordinal)) dev = Hasta(msg, 6, ')');
                else if (msg.StartsWith("ntfs3: ", StringComparison.Ordinal)) dev = Hasta(msg, 7, ':');
                escritura = msg.IndexOf("write", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            else if (prioridad <= 3 && msg.StartsWith("EXT4-fs error (device ", StringComparison.Ordinal))
            {
                dev = Hasta(msg, 22, ')');
                escritura = msg.IndexOf("writ", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            else if (prioridad <= 3 && msg.StartsWith("EXT4-fs (", StringComparison.Ordinal) && msg.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                dev = Hasta(msg, 9, ')');
                escritura = msg.IndexOf("writ", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            if (string.IsNullOrEmpty(dev) || dev.Length > 32) return null;
            mensaje = msg;
            return dev;
        }
        // el renglon (ya clasificado) es de un sistema de archivos y no del disco: ntfs3 o EXT4
        internal static bool DeSistemaDeArchivos(string mensaje)
        {
            return mensaje != null && (mensaje.StartsWith("ntfs3", StringComparison.Ordinal) || mensaje.StartsWith("EXT4-fs", StringComparison.Ordinal));
        }
        private static string Hasta(string s, int desde, char fin)
        {
            if (desde >= s.Length) return null;
            int f = s.IndexOf(fin, desde);
            string r = (f < 0 ? s.Substring(desde) : s.Substring(desde, f - desde)).Trim();
            int sp = r.IndexOf(' '); if (sp >= 0) r = r.Substring(0, sp);
            return r;
        }

        // ---------------------------------------------------------------- cuales son los discos propios
        private static HashSet<string> propios;   // dispositivos («sda», «sda1», «loop0», «ata1»)
        private static long buscadosMs = long.MinValue / 2;
        internal static string Discos { get { lock (cj) { Asegura(false); return string.Join(",", Ordenados(propios)); } } }
        private static List<string> Ordenados(HashSet<string> h) { List<string> l = new List<string>(h); l.Sort(StringComparer.Ordinal); return l; }
        private static void Asegura(bool otraVez)
        {
            long t = Environment.TickCount64;
            if (propios != null && (!otraVez || t - buscadosMs < BuscaOtraVezMs)) return;
            buscadosMs = t;
            HashSet<string> h = new HashSet<string>(StringComparer.Ordinal);
            string e = Environment.GetEnvironmentVariable("ROCOLA_KMSG_DISCOS");
            if (!string.IsNullOrEmpty(e)) { foreach (string x in e.Split(',')) if (x.Trim().Length > 0) h.Add(x.Trim()); propios = h; return; }
            try
            {
                List<string[]> montajes = new List<string[]>();
                foreach (string ln in File.ReadAllLines("/proc/mounts")) { string[] c = ln.Split(' '); if (c.Length >= 2) montajes.Add(new[] { c[0], c[1].Replace("\\040", " ") }); }
                foreach (string mp in MontajesPropios)
                    foreach (string[] m in montajes)
                        if (m[1] == mp && m[0].StartsWith("/dev/", StringComparison.Ordinal)) Agrega(h, m[0].Substring(5), montajes, 0);
            }
            catch { }
            propios = h;
        }
        // un dispositivo propio: el, su disco (si es una particion), el controlador ataN del disco, y si es un loop, donde esta su archivo
        private static void Agrega(HashSet<string> h, string dev, List<string[]> montajes, int vuelta)
        {
            if (vuelta > 3 || !h.Add(dev)) return;
            try
            {
                string disco = dev;
                if (File.Exists("/sys/class/block/" + dev + "/partition"))
                {
                    DirectoryInfo d = new DirectoryInfo("/sys/class/block/" + dev);
                    FileSystemInfo real = d.ResolveLinkTarget(true);
                    string padre = real != null ? Path.GetFileName(Path.GetDirectoryName(real.FullName.TrimEnd('/'))) : null;
                    if (!string.IsNullOrEmpty(padre)) { disco = padre; h.Add(disco); }
                }
                FileSystemInfo bloque = new DirectoryInfo("/sys/block/" + disco).ResolveLinkTarget(true);
                if (bloque != null)
                    foreach (string parte in bloque.FullName.Split('/'))
                        if (parte.Length > 3 && parte.StartsWith("ata", StringComparison.Ordinal) && char.IsDigit(parte[3])) h.Add(parte);
                string respaldo = "/sys/block/" + disco + "/loop/backing_file";
                if (disco.StartsWith("loop", StringComparison.Ordinal) && File.Exists(respaldo))
                {
                    string archivo = File.ReadAllText(respaldo).Trim();
                    string mejor = null, devMejor = null;
                    foreach (string[] m in montajes)
                    {
                        string mp = m[1].EndsWith("/", StringComparison.Ordinal) ? m[1] : m[1] + "/";
                        if ((archivo + "/").StartsWith(mp, StringComparison.Ordinal) && (mejor == null || mp.Length > mejor.Length) && m[0].StartsWith("/dev/", StringComparison.Ordinal)) { mejor = mp; devMejor = m[0].Substring(5); }
                    }
                    if (devMejor != null) Agrega(h, devMejor, montajes, vuelta + 1);
                }
            }
            catch { }
        }
        internal static bool Propio(string dev)
        {
            lock (cj)
            {
                Asegura(false);
                if (propios.Contains(dev)) return true;
                Asegura(true);   // (un montaje que llego despues: como mucho cada minuto)
                return propios.Contains(dev);
            }
        }

        // ---------------------------------------------------------------- la cuenta (por dia, en memoria)
        private static readonly Dictionary<string, int> porDia = new Dictionary<string, int>(StringComparer.Ordinal);
        private static long total, lecturas, escrituras, desdeRenglon, antesDeAbrir;
        private static long fsTotal, fsDesdeRenglon; private static string fsUltimo;   // (ARR55) los de ntfs3 y EXT4, aparte
        private static DateTime ultimo = DateTime.MinValue; private static long ultimoMs = long.MinValue; private static string ultimoDev, ultimoMsg;
        private static long renglonMs = long.MinValue / 2; private static bool resumenDeArranque;
        private static long yaDichos = -1;          // (ARR55) cuantos errores del disco ya dijo la bitacora en este encendido (la marca de /run); -1: sin leer
        internal static string MarcaDichos;         // (pruebas) otra ruta para la marca; null: $ROCOLA_RUN/rocola-disco-errores-dichos
        internal static long Total { get { lock (cj) return total; } }
        internal static long FsTotal { get { lock (cj) return fsTotal; } }
        internal static int Hoy(DateTime t) { lock (cj) { int n; return porDia.TryGetValue(AtraccionSemanaDatos.ClaveDia(t), out n) ? n : 0; } }

        // UN REGISTRO DEL NUCLEO (hilo del lector de /dev/kmsg). viejo: de antes de abrir la rocola. ahoraUs: el reloj del nucleo de ahora (para
        // saber a que hora fue un registro viejo); -1: es de ahora.
        internal static bool DelNucleo(string registro, bool viejo, long ahoraUs)
        {
            bool esc; string msg; long us;
            string dev = Clasifica(registro, out esc, out msg, out us);
            if (dev == null || !Propio(dev)) return false;
            if (DeSistemaDeArchivos(msg)) { lock (cj) { fsTotal++; fsDesdeRenglon++; fsUltimo = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + dev + ": " + msg; } return true; }
            DateTime cuando = DateTime.Now;
            if (us >= 0 && ahoraUs >= 0 && us <= ahoraUs) cuando = cuando.AddTicks(-(ahoraUs - us) * 10);
            Cuenta(cuando, Environment.TickCount64 - (us >= 0 && ahoraUs >= 0 && us <= ahoraUs ? (ahoraUs - us) / 1000 : 0), dev, msg, esc, viejo);
            return true;
        }
        internal static void Cuenta(DateTime cuando, long ms, string dev, string msg, bool escritura, bool viejo)
        {
            lock (cj)
            {
                string dia = cuando.Year >= 2026 ? AtraccionSemanaDatos.ClaveDia(cuando) : "sin-fecha";
                int n; porDia.TryGetValue(dia, out n); porDia[dia] = n + 1;
                if (porDia.Count > 8) { List<string> l = new List<string>(porDia.Keys); l.Sort(StringComparer.Ordinal); porDia.Remove(l[0]); }
                total++; if (escritura) escrituras++; else lecturas++;
                if (viejo) antesDeAbrir++; else desdeRenglon++;
                if (ms >= ultimoMs) { ultimo = cuando; ultimoMs = ms; ultimoDev = dev; ultimoMsg = msg; }
            }
        }
        // (pruebas) todo en cero
        internal static void Reinicia()
        {
            lock (cj)
            {
                porDia.Clear(); total = lecturas = escrituras = desdeRenglon = antesDeAbrir = 0; fsTotal = fsDesdeRenglon = 0; fsUltimo = null;
                ultimo = DateTime.MinValue; ultimoMs = long.MinValue; ultimoDev = ultimoMsg = null; renglonMs = long.MinValue / 2; resumenDeArranque = false;
                yaDichos = -1; propios = null; buscadosMs = long.MinValue / 2;
            }
        }

        // ---------------------------------------------------------------- la bitacora: como mucho un renglon por minuto (desde el latido)
        internal static void Late() { foreach (string r in Renglones(Environment.TickCount64)) RocolaOs.Apunta(Nombre, r); }
        internal static void AlCerrar() { foreach (string r in Renglones(Environment.TickCount64, true)) RocolaOs.Apunta(Nombre, r); }   // (lo que quede, sin esperar el minuto)
        private static readonly List<string> nada = new List<string>();
        internal static List<string> Renglones(long ahoraMs, bool cerrando = false)
        {
            lock (cj)
            {
                List<string> r = null;
                if (antesDeAbrir > 0 && !resumenDeArranque)
                {
                    resumenDeArranque = true;
                    long ya = Dichos(), nuevos = antesDeAbrir - ya;
                    if (nuevos > 0)
                    {
                        (r ??= new List<string>()).Add("al abrir: " + antesDeAbrir.ToString(CultureInfo.InvariantCulture) + (antesDeAbrir == 1 ? " error" : " errores") + " del disco en el nucleo desde que se prendio la computadora"
                            + (ya > 0 ? " (" + nuevos.ToString(CultureInfo.InvariantCulture) + (nuevos == 1 ? " no se habia dicho" : " no se habian dicho") + " en la bitacora; los otros " + ya.ToString(CultureInfo.InvariantCulture) + " ya los dijo la rocola antes de reabrirse)" : "")
                            + " (discos: " + string.Join(",", Ordenados(propios)) + "); el ultimo: " + Ultimo());
                        GuardaDichos(antesDeAbrir);
                    }
                }
                if ((desdeRenglon > 0 || fsDesdeRenglon > 0) && (cerrando || ahoraMs - renglonMs >= RenglonCadaMs))
                {
                    renglonMs = ahoraMs;
                    if (fsDesdeRenglon > 0)
                    {
                        (r ??= new List<string>()).Add(fsDesdeRenglon.ToString(CultureInfo.InvariantCulture) + (fsDesdeRenglon == 1 ? " renglon" : " renglones") + " de un sistema de archivos (ntfs3 o EXT4; es lo que deja un apagon, no es del disco ni avisa nada; desde el encendido "
                            + fsTotal.ToString(CultureInfo.InvariantCulture) + "); el ultimo: " + fsUltimo);
                        fsDesdeRenglon = 0;
                    }
                    if (desdeRenglon > 0)
                    {
                        (r ??= new List<string>()).Add(desdeRenglon.ToString(CultureInfo.InvariantCulture) + (desdeRenglon == 1 ? " error" : " errores") + " del disco (hoy van " + HoySinCerrojo(DateTime.Now).ToString(CultureInfo.InvariantCulture)
                            + ", desde el encendido " + total.ToString(CultureInfo.InvariantCulture) + "); el ultimo: " + Ultimo());
                        desdeRenglon = 0;
                        if (total > Dichos()) GuardaDichos(total);
                    }
                }
                return r ?? nada;
            }
        }
        // (ARR55) la marca de los ya dichos: un numero en /run (se borra al apagar). Solo se escribe cuando sale un renglon del disco (como mucho
        // uno por minuto). Se llama con el cerrojo puesto.
        private static string Marca() { return MarcaDichos ?? RocolaOs.Run("rocola-disco-errores-dichos"); }
        private static long Dichos()
        {
            if (yaDichos >= 0) return yaDichos;
            yaDichos = 0;
            try
            {
                string m = Marca(); long n;
                if (File.Exists(m) && long.TryParse(File.ReadAllText(m).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n)) yaDichos = n;
            }
            catch { }
            return yaDichos;
        }
        private static void GuardaDichos(long n)
        {
            yaDichos = n;
            try { File.WriteAllText(Marca(), n.ToString(CultureInfo.InvariantCulture) + "\n"); } catch { }
        }
        private static int HoySinCerrojo(DateTime t) { int n; return porDia.TryGetValue(AtraccionSemanaDatos.ClaveDia(t), out n) ? n : 0; }
        private static string Ultimo() { return ultimo.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + ultimoDev + ": " + ultimoMsg; }

        // ---------------------------------------------------------------- el aviso (telefono) y el renglon de Equipo
        // {id, titulo, detalle, que hacer} si hubo un error en las ultimas 24 h; null si no (o la funcion esta apagada)
        internal static string[] Aviso()
        {
            if (!RocolaOs.Encendida(Nombre)) return null;
            return AvisoDe(DateTime.Now, Environment.TickCount64);
        }
        internal static string[] AvisoDe(DateTime ahora, long ahoraMs)
        {
            lock (cj)
            {
                if (total == 0 || ahoraMs - ultimoMs >= AvisoMs) return null;
                bool soloEscritura = lecturas == 0;
                int hoy = HoySinCerrojo(ahora);
                string d = (hoy > 0 ? "Hoy hubo " + hoy.ToString(CultureInfo.InvariantCulture) + (hoy == 1 ? " error" : " errores") : "Hoy no ha habido; ayer sí")
                    + "; el último a las " + ultimo.ToString("HH:mm", CultureInfo.InvariantCulture) + (ultimo.Date != ahora.Date ? " del " + ultimo.ToString("d-M", CultureInfo.InvariantCulture) : "")
                    + ". Desde que se prendió la computadora: " + total.ToString(CultureInfo.InvariantCulture) + ".";
                return new[] { "disco-errores", "El disco de la música da errores de " + (soloEscritura ? "escritura" : "lectura") + ": respalda tu música", d,
                    "Qué hacer: copia tu música a otro disco cuanto antes y piensa en cambiar este; manda la bitácora («Sacar la bitácora») a quien la cuida." };
            }
        }
        // el renglon de Ctrl+F3 -> Equipo -> Estado (null si no hay nada que decir)
        internal static string Estado()
        {
            string[] a = Aviso();
            if (a == null) return null;
            return a[1] + ". " + a[2];
        }

        // ---------------------------------------------------------------- rocola-vivo.txt
        internal static void Renglones(StringBuilder sb)
        {
            lock (cj)
            {
                sb.Append("disco_errores=hoy ").Append(HoySinCerrojo(DateTime.Now).ToString(CultureInfo.InvariantCulture)).Append(" total ").Append(total.ToString(CultureInfo.InvariantCulture));
                if (total > 0) sb.Append(" ultimo ").Append(ultimo.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(' ').Append(ultimoDev);
                sb.Append('\n');
            }
        }

        // el reloj del nucleo de ahora (CLOCK_MONOTONIC en microsegundos: el de los registros de /dev/kmsg, salvo el tiempo suspendido)
        internal static long RelojNucleoUs() { return (long)(Stopwatch.GetTimestamp() * (1e6 / Stopwatch.Frequency)); }
    }
}
