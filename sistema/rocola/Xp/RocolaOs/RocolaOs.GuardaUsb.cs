// ROCOLA OS: «GUARDAR LA BITACORA Y EL DIAGNOSTICO EN UNA MEMORIA USB» (encargo G de sistema-49, 4-12-2026; Ctrl+F3 -> Equipo -> «La rocola» -> tarjeta «SACAR LA BITACORA»).
// POR QUE: «Rocola en casa» y su buzon se eliminan (decision del dueno del 4-12-2026) y eran la unica via a distancia para sacar de la rocola las bitacoras
// y el diagnostico; antes de quitarlos tiene que existir otra forma. Esta: se pone una memoria USB, se toca el boton y se lleva a otra computadora
// (o se manda por fotos/archivo a quien revisa la rocola).
//
// QUE SE GUARDA (una carpeta nueva «rocola-AAAA-MM-DD-HHMM» en la raiz de la USB; NUNCA se pisa ni se borra nada de lo que la USB ya trae):
//   las bitacoras de la rocola y del lanzador (rocola_os_bitacora.txt y su .1, rocola_error.txt y su .1, rocola.txt, rocola_actualizaciones.txt,
//   rocola_spotify.txt, sistema.txt del disco, rocola-arranque.txt, rocola-discos.txt), las tablas para revisar el sonido y Spotify (rocola_medida_nueva.txt,
//   rocola_spotify_dias.txt, rocola_ficha.txt), el ultimo informe de «Diagnostico completo», lo que dice la rocola de lo que pasa ahora (rocola-vivo.txt y
//   las marcas de /run), los ajustes (rocola_os.txt, rocola_config.txt, rocola_pantalla.txt, rocola_tarjeta.txt: no llevan llaves), y del equipo: dmesg, las placas
//   de entrada (/proc/bus/input/devices: LA PLACA DE LOS BOTONES Y EL MONEDERO), los aparatos USB con su fabricante y modelo (/sys/bus/usb/devices),
//   /proc/asound/cards, la version del sistema y del programa, un resumen del equipo y un LEEME.txt con la fecha y la lista de lo que se guardo.
//   De la lista que dejaba sacar el buzon (rocola-buzon: «archivo NOMBRE» y «registros») NO se pone, a proposito: rocola-mpv.txt (videos: congelados, sin
//   soporte), rocola_soloist.txt (la salida de Soloist: «nada de los datos de Soloist») y las tablas enormes de aprendizaje de XP (rocola_sonoridad.txt,
//   rocola_eq.txt, rocola_stats.txt, rocola_biblioteca.txt, rocola_spotify_pares.txt...: el buzon tampoco las mandaba en «registros»; de la medida nueva
//   sale lo que hace falta). Si algun dia hace falta una, se anade a Lista().
// QUE NUNCA: ninguna llave (rocola_github.txt, rocola_buzon.txt, rocola_genius.txt, las de Spotify y Soloist, todo lo que RocolaOsArchivos.EsLlave dice que
//   es llave), la cuenta y las sesiones de Spotify ni los datos de Soloist (soloist/, spotify/), ni ningun archivo de permisos 0600 (sin lectura para grupo ni
//   otros: asi se guarda una llave). Por si una llave se hubiera colado dentro de una bitacora, antes de escribir un archivo se TAPA con «[llave]» todo
//   lo que sea el contenido de alguna llave conocida (RocolaOsGuardaUsb.Redacta).
//
// COMO SE ESCRIBE EN LA USB SIN ROMPER LAS REGLAS (las USB del gestor de archivos son de solo lectura): la memoria se monta CON ESCRITURA solo lo que dura el
// guardado, en un punto aparte (/run/rocola-xp/guarda-usb/<particion>), se escribe todo en una carpeta provisional («.rocola-guardando-...»), se hace fsync de cada
// archivo y sync, se renombra a su nombre final y se desmonta. Si algo falla a medias (o la rocola se cierra), la carpeta provisional se borra y se dice. Si la
// memoria ya estaba montada (la ventana de Archivos la monta de solo lectura), se remonta con escritura y, al acabar, de solo lectura otra vez.
//   SISTEMAS DE ARCHIVOS: FAT32/FAT16 (vfat), exFAT y NTFS (con ntfs3 y SIN «force» nunca: un NTFS que Windows dejo «sucio» no deja montar, y se dice; el instalador
//   hace lo mismo). Los de Linux (ext) no: se dice que hace falta FAT32 o exFAT (el dueno la va a leer en otra computadora, quiza de Windows).
//   Se mira el tipo leyendo el primer trozo del aparato (sin montar nada); el montaje lo hace «mount» (BusyBox) por su nombre, sin interprete de ordenes.
//   Con la memoria casi llena se guarda lo que quepa (lo mas importante primero) y se dice cuantos archivos no cupieron; si no cabe ni lo minimo, no se guarda nada.
//   Todo en un hilo de fondo (prioridad minima), sin congelar la ventana. Al cerrarse la rocola a medias, ParaAlCerrar lo corta, quita lo provisional y desmonta.
//   Queda en la bitacora de Rocola OS: «[equipo] guardado en la USB: N archivos, X MB».
// PARA PROBAR: ROCOLA_GUARDA_USB=carpeta[:carpeta] (carpetas que hacen de memoria USB ya montada y escribible: no se monta nada), ROCOLA_GUARDA_USB_DISP=ruta[:ruta] (aparatos o
//   imagenes de disco que hacen de memoria USB: se mira el tipo y se monta de verdad con «mount» del PATH, que las pruebas pueden cambiar por uno de mentira),
//   ROCOLA_GUARDA_USB_LIBRE=bytes (el sitio libre que se cree que hay, para probar la memoria llena), ROCOLA_GUARDA_USB_FALLA=N (el archivo numero N falla al escribirse), ROCOLA_GUARDA_USB_CIERRA_EN=N (la rocola «se cierra» tras N archivos).
//   Las pruebas: `--prueba-guarda-usb` y Pruebas/RocolaOs/guarda-usb/prueba.sh.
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
        internal const string RocolaOsGuardaUsbNombre = "guarda_usb";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraGuardaUsb()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsGuardaUsbNombre,
                Que = "«Sacar la bitacora» (Ctrl+F3 -> Equipo): guardar las bitacoras y el diagnostico en una memoria USB, sin llaves",
                DeFabrica = true,
                Arranca = f => RocolaOs.Hilo("guarda-usb:limpia", RocolaOsGuardaUsb.LimpiaRestos),
                ParaAlCerrar = razon => RocolaOsGuardaUsb.Para(),
            });
        }
    }

    // una memoria USB que se puede ofrecer
    internal sealed class RocolaOsMemoriaUsb
    {
        internal string Dev;          // «sdb1» (o el nombre del archivo de la prueba)
        internal string Aparato;      // /dev/sdb1 (o la ruta de la imagen)
        internal string Falsa;        // una carpeta que hace de memoria ya montada (pruebas)
        internal string Tipo = "";    // vfat, exfat, ntfs, ext, otro
        internal long Bytes;
        internal string Motivo;       // por que no se puede escribir en ella (null si se puede)
        internal string Nombre { get { return "USB " + Dev + (Bytes > 0 ? " (" + RocolaOsGuardaUsb.Tam(Bytes) + ")" : ""); } }
        internal string Formato { get { return Tipo == "vfat" ? "FAT" : Tipo == "exfat" ? "exFAT" : Tipo == "ntfs" ? "NTFS" : Tipo == "ext" ? "formato de Linux" : "formato desconocido"; } }
    }

    internal static class RocolaOsGuardaUsb
    {
        internal const string Nombre = "equipo";   // (el nombre con el que se apunta en la bitacora: «[equipo] guardado en la USB: ...»)
        internal const long TopeArchivo = 16L * 1024 * 1024;     // de un archivo grande solo se guarda el final (lo ultimo es lo que importa)
        internal const long MinimoLibre = 256L * 1024;           // sin al menos esto libre ni se empieza

        // ================================================================== lo que hay que sacar
        internal sealed class Item
        {
            internal string Nombre;          // el nombre en la carpeta de la USB
            internal string Que;             // para el LEEME
            internal string Ruta;            // de donde se copia (null: se genera)
            internal Func<byte[]> Genera;    // o su contenido
            internal long Tope = TopeArchivo;
        }

        internal static string DatosXp { get { return Form1.CarpetaDatos; } }
        internal static string DatosRaiz { get { return Form1.RocolaOsActualiza.DatosRaiz; } }
        internal static string DirSistema { get { return Form1.RocolaOsActualiza.Disco + "/rocola-os"; } }
        private static string Busca(string nombre)
        {
            string a = Path.Combine(DatosXp, nombre); if (File.Exists(a)) return a;
            string b = Path.Combine(DatosRaiz, nombre); if (File.Exists(b)) return b;
            return null;
        }
        private static void Pon(List<Item> l, string ruta, string nombre, string que, long tope = TopeArchivo)
        {
            if (ruta == null || !File.Exists(ruta)) return;
            l.Add(new Item { Nombre = nombre, Que = que, Ruta = ruta, Tope = tope });
        }
        private static void PonDatos(List<Item> l, string nombre, string que, long tope = TopeArchivo) { Pon(l, Busca(nombre), nombre, que, tope); }
        // (la 59, ERRORES-59 punto 29) lo del SISTEMA (la bitacora de las actualizaciones, la que escriben el lanzador y rocola-actualiza): primero la de
        // /rocola/datos; la de xp/ solo si no hay otra (la que dejaron las actualizaciones lanzadas desde el telefono o Ctrl+F3 hasta la 58)
        internal static string BuscaDelSistema(string nombre)
        {
            string b = Path.Combine(DatosRaiz, nombre); if (File.Exists(b)) return b;
            string a = Path.Combine(DatosXp, nombre); if (File.Exists(a)) return a;
            return null;
        }

        // LA LISTA, en orden de importancia (con la memoria casi llena se guarda lo primero que quepa)
        internal static List<Item> Lista()
        {
            List<Item> l = new List<Item>();
            PonDatos(l, "rocola_os_bitacora.txt", "la bitacora de Rocola OS (lo que pasa por dentro; aqui salen los renglones «[teclas]»)");
            PonDatos(l, "rocola_os_bitacora.txt.1", "la bitacora de Rocola OS, la parte anterior");
            PonDatos(l, "rocola_error.txt", "los errores del programa");
            PonDatos(l, "rocola_error.txt.1", "los errores del programa, la parte anterior");
            PonDatos(l, "rocola.txt", "el registro del lanzador (como se abrio y se cerro la rocola)");
            Pon(l, BuscaDelSistema("rocola_actualizaciones.txt"), "rocola_actualizaciones.txt", "las actualizaciones del sistema");
            Pon(l, DirSistema + "/sistema.txt", "sistema.txt", "lo que paso en cada reinicio del sistema");
            Pon(l, RocolaOs.Run("rocola-arranque.txt"), "rocola-arranque.txt", "los tiempos del arranque");
            Pon(l, RocolaOs.Run("rocola-discos.txt"), "rocola-discos.txt", "los discos que encontro al arrancar");
            Pon(l, RocolaOs.Run("rocola-vivo.txt"), "rocola-vivo.txt", "lo que pasaba en la rocola al sacar esto (lo que suena, la cola, los creditos...)");
            Pon(l, RocolaOs.Run("rocola-vigilante.txt"), "rocola-vigilante.txt", "la memoria del equipo y lo que hizo el vigilante del lanzador (reaperturas por memoria, cortes por cuelgue)", 64 * 1024);   // (7-12-2026, version 53: /usr/bin/rocola)
            Pon(l, RocolaOs.Run("rocola-equipo-sistema.txt"), "rocola-equipo-sistema.txt", "el sistema por dentro, una vez por encendido y otra a los 2 min: reloj de alta resolucion (hres_active), nivel de la Radeon, temperatura, gobernador de la CPU, memoria y VRAM", 64 * 1024);   // (la 55, SISTEMA1/4/5: /usr/bin/rocola)
            l.Add(new Item { Nombre = "dmesg.txt", Que = "los mensajes del nucleo de Linux (el USB, las placas, los discos, errores)", Genera = () => Salida("dmesg", new string[0], 2L * 1024 * 1024), Tope = 2L * 1024 * 1024 });
            l.Add(new Item { Nombre = "placas-de-entrada.txt", Que = "las placas de los botones, el monedero y el teclado (/proc/bus/input/devices)", Genera = () => LeeBytes("/proc/bus/input/devices", 512 * 1024) });
            l.Add(new Item { Nombre = "aparatos-usb.txt", Que = "los aparatos USB puestos, con su fabricante y modelo", Genera = () => Encoding.UTF8.GetBytes(AparatosUsb()) });
            l.Add(new Item { Nombre = "sonido-tarjetas.txt", Que = "las tarjetas de sonido (/proc/asound/cards)", Genera = () => LeeBytes("/proc/asound/cards", 64 * 1024) });
            l.Add(new Item { Nombre = "equipo.txt", Que = "la version del sistema y del programa y un resumen del equipo", Genera = () => Encoding.UTF8.GetBytes(Equipo()) });
            // (la 55, B2) las partes llenas de las bitacoras de los dias anteriores (RocolaOs.BitacoraDias.cs: en el espacio de Rocola OS, hasta 30 dias),
            // la mas nueva primero; despues de lo de ahora, que importa mas si la memoria esta casi llena
            foreach (RocolaOsBitacoraDias.Parte p in RocolaOsBitacoraDias.Partes()) Pon(l, p.Ruta, p.Nombre, p.Que);
            RocolaOsAlgoPaso.PonEnLista(l);   // (la 55, B29) lo que se guardo con «Algo pasó» desde un telefono (rocola_algo_paso/; sin la carpeta, nada)
            PonDatos(l, "rocola_spotify.txt", "la bitacora de Spotify (sin llaves)");
            PonDatos(l, "rocola_spotify_dias.txt", "el diario de Spotify, una linea por dia");
            PonDatos(l, "rocola_diario_noche.txt", "el diario de la noche, una linea por noche: canciones, monedas, cortes y (desde la 55, B3) la salud del dia");
            PonDatos(l, "rocola_medida_nueva.txt", "la medida del volumen de las canciones");
            PonDatos(l, "rocola_ficha.txt", "la ficha de calidad de la biblioteca");
            // el ultimo informe del «Diagnostico completo» (los nombres llevan la fecha: el mayor es el mas nuevo)
            try
            {
                string mejor = null;
                foreach (string d in new[] { DatosXp, DatosRaiz })
                {
                    if (!Directory.Exists(d)) continue;
                    foreach (string f in Directory.GetFiles(d, "rocola_diagnostico_*.txt"))
                        if (mejor == null || string.CompareOrdinal(Path.GetFileName(f), Path.GetFileName(mejor)) > 0) mejor = f;
                }
                Pon(l, mejor, mejor == null ? "" : Path.GetFileName(mejor), "el ultimo «Diagnostico completo»");
            }
            catch { }
            PonDatos(l, "rocola_os.txt", "los ajustes de Rocola OS (sin llaves)", 256 * 1024);
            PonDatos(l, "rocola_config.txt", "los ajustes de XP (sin llaves)", 256 * 1024);
            PonDatos(l, "rocola_pantalla.txt", "el modo y los colores del monitor", 64 * 1024);
            PonDatos(l, "rocola_tarjeta.txt", "la salida de sonido elegida", 64 * 1024);
            foreach (string m in new[] { "rocola-modo-seguro", "rocola-sin-musica", "rocola-disco-revisar", "rocola-reinicio-sistema", "rocola-actualiza.txt", "rocola-actualiza-estado" })
                Pon(l, RocolaOs.Run(m), m + (m.EndsWith(".txt", StringComparison.Ordinal) ? "" : ".txt"), "una marca del sistema (/run)", 64 * 1024);
            return l;
        }

        // ================================================================== lo que se genera
        private static byte[] LeeBytes(string ruta, int tope)
        {
            try
            {
                using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    byte[] b = new byte[tope]; int n = 0, k;
                    while (n < tope && (k = f.Read(b, n, tope - n)) > 0) n += k;
                    Array.Resize(ref b, n);
                    return n == 0 ? Encoding.UTF8.GetBytes("(vacio: no hay nada que decir de " + ruta + ")\n") : b;
                }
            }
            catch (Exception ex) { return Encoding.UTF8.GetBytes("(no se pudo leer " + ruta + ": " + ex.Message + ")\n"); }
        }
        // lo que escribe una orden (su salida estandar; el final si pasa de tope), con un tiempo limite
        internal static byte[] Salida(string orden, string[] args, long tope)
        {
            try
            {
                ProcessStartInfo si = new ProcessStartInfo(orden) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (string a in args) si.ArgumentList.Add(a);
                using (Process p = Process.Start(si))
                {
                    if (p == null) return Encoding.UTF8.GetBytes("(no arranco " + orden + ")\n");
                    MemoryStream ms = new MemoryStream();
                    Thread t = new Thread(delegate () { try { p.StandardOutput.BaseStream.CopyTo(ms); } catch { } }) { IsBackground = true };
                    t.Start();
                    p.ErrorDataReceived += delegate { }; p.BeginErrorReadLine();
                    if (!p.WaitForExit(15000)) { try { p.Kill(true); } catch { } }
                    t.Join(3000);
                    byte[] b; lock (ms) b = ms.ToArray();
                    if (b.Length == 0) return Encoding.UTF8.GetBytes("(" + orden + " no dijo nada: codigo " + (p.HasExited ? p.ExitCode.ToString(CultureInfo.InvariantCulture) : "sin acabar") + ")\n");
                    return b;
                }
            }
            catch (Exception ex) { return Encoding.UTF8.GetBytes("(no se pudo correr " + orden + ": " + ex.Message + ")\n"); }
        }
        private static string AparatosUsb()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Aparatos USB (de /sys/bus/usb/devices): ruta, fabricante:modelo, nombre\n");
            try
            {
                string[] ds = Directory.GetDirectories("/sys/bus/usb/devices"); Array.Sort(ds, StringComparer.Ordinal);
                foreach (string d in ds)
                {
                    string v = Lee(d + "/idVendor"), p = Lee(d + "/idProduct");
                    if (v.Length == 0) continue;   // (las interfaces no tienen)
                    sb.Append(Path.GetFileName(d)).Append("  ").Append(v).Append(':').Append(p).Append("  ").Append(Lee(d + "/manufacturer")).Append(" / ").Append(Lee(d + "/product")).Append('\n');
                }
            }
            catch (Exception ex) { sb.Append("(no se pudo leer: ").Append(ex.Message).Append(")\n"); }
            return sb.ToString();
        }
        private static string Equipo()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Programa: ").Append(VersionRocolaOs.Linea).Append('\n');
            string sis = ""; try { sis = Form1.RocolaOsActualiza.Estado().Corre; } catch { }
            if (string.IsNullOrEmpty(sis)) sis = Lee("/usr/lib/rocola-xp/version");
            sb.Append("Sistema: ").Append(string.IsNullOrEmpty(sis) ? "(no se sabe)" : sis).Append('\n');
            sb.Append("Hora de la rocola: ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("Nucleo: ").Append(Lee("/proc/version")).Append('\n');
            try { foreach (string ln in File.ReadLines("/proc/cpuinfo")) if (ln.StartsWith("model name", StringComparison.Ordinal)) { sb.Append("Procesador: ").Append(ln.Substring(ln.IndexOf(':') + 1).Trim()).Append(" (").Append(Environment.ProcessorCount).Append(" nucleos)\n"); break; } } catch { }
            try { RocolaOsDiagMemoria.Equipo(sb); } catch (Exception ex) { sb.Append("(no se pudo leer la memoria: ").Append(ex.Message).Append(")\n"); }   // (la 53, Y4) MemTotal y MemAvailable y, ademas, Shmem, Cached, Dirty, SUnreclaim, los fallos de pagina, el espacio y los 5 procesos mas gordos
            sb.Append("Encendido hace: ").Append(Lee("/proc/uptime")).Append(" (segundos, segundos ociosos)\n");
            return sb.ToString();
        }
        internal static string Lee(string ruta) { try { return File.ReadAllText(ruta).Trim(); } catch { return ""; } }

        // ================================================================== las llaves: que no salgan
        // lo que valen las llaves conocidas (cada renglon de 8 caracteres o mas de sus archivos, y el contenido entero si es corto): se tapa en lo que se guarda
        internal static List<string> ValoresSecretos()
        {
            List<string> v = new List<string>();
            foreach (string d in new[] { DatosXp, DatosRaiz })
            {
                try
                {
                    if (!Directory.Exists(d)) continue;
                    foreach (string f in Directory.GetFiles(d))
                    {
                        if (!RocolaOsArchivos.EsLlave(f, d + "/")) continue;
                        FileInfo fi = new FileInfo(f);
                        if (fi.Length == 0 || fi.Length > 8192) continue;
                        string t = File.ReadAllText(f);
                        string todo = t.Trim();
                        if (todo.Length >= 8 && todo.Length <= 300 && todo.IndexOf('\n') < 0 && !v.Contains(todo)) v.Add(todo);
                        // cada «palabra» larga de las llaves (con cifras y letras: asi son los tokens; los nombres de campo no se tocan)
                        foreach (System.Text.RegularExpressions.Match mt in System.Text.RegularExpressions.Regex.Matches(t, @"[A-Za-z0-9_\-\.\+/=]{12,}"))
                        {
                            string s2 = mt.Value; bool dig = false, let = false;
                            foreach (char c in s2) { if (char.IsDigit(c)) dig = true; else if (char.IsLetter(c)) let = true; }
                            if (dig && let && !v.Contains(s2)) v.Add(s2);
                        }
                    }
                }
                catch { }
            }
            v.Sort((a, b) => b.Length.CompareTo(a.Length));
            return v;
        }
        // el contenido con lo secreto tapado (null si no habia nada que tapar: se guarda tal cual)
        internal static byte[] Redacta(byte[] b, List<string> secretos, out int tapados)
        {
            tapados = 0;
            if (secretos == null || secretos.Count == 0 || b.Length == 0) return b;
            // (la 53, Y2) sin ninguna llave en los bytes (lo normal) el arreglo sale tal cual y sin convertir nada; con alguna, UNA pasada por
            // llave (antes, una copia entera del texto por cada aparicion: con 3 000 apariciones en 400 KB eran GB de basura). Mismo resultado.
            bool alguna = false;
            ReadOnlySpan<byte> sb = b;
            foreach (string s in secretos)
            {
                if (s.Length == 0) continue;
                if (sb.IndexOf(Encoding.UTF8.GetBytes(s)) >= 0) { alguna = true; break; }
            }
            if (!alguna) return b;
            string r = Encoding.UTF8.GetString(b);
            foreach (string s in secretos)
            {
                if (s.Length == 0) continue;
                int i = r.IndexOf(s, StringComparison.Ordinal);
                if (i < 0) continue;
                var sbd = new StringBuilder(r.Length);
                int desde = 0;
                while (i >= 0) { sbd.Append(r, desde, i - desde).Append("[llave]"); tapados++; desde = i + s.Length; i = r.IndexOf(s, desde, StringComparison.Ordinal); }
                sbd.Append(r, desde, r.Length - desde);
                r = sbd.ToString();
            }
            return tapados == 0 ? b : Encoding.UTF8.GetBytes(r);
        }
        // ¿se puede copiar este archivo? (null si si; si no, por que)
        internal static string NoSeCopia(string ruta)
        {
            try
            {
                if (RocolaOsArchivos.EsLlave(ruta, null)) return "es una llave";
                if (!RocolaOsArchivos.EsArchivoNormal(ruta)) return "no es un archivo normal";
                UnixFileMode m = File.GetUnixFileMode(ruta);
                if ((m & (UnixFileMode.GroupRead | UnixFileMode.OtherRead)) == 0) return "es privado (0600): asi se guardan las llaves";
            }
            catch { return "no se pudo mirar si es una llave"; }   // (T12a: si no se puede mirar, NO se copia: antes fallaba abierto)
            return null;
        }

        // ================================================================== las memorias
        internal static string Tam(long b)
        {
            double g = b / 1073741824.0, m = b / 1048576.0;
            if (g >= 1) return g.ToString(g >= 10 ? "0" : "0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " GB";
            if (m >= 1) return m.ToString(m >= 10 ? "0" : "0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " MB";
            return Math.Max(0, b / 1024).ToString(CultureInfo.InvariantCulture) + " KB";
        }
        // el tipo de sistema de archivos por su primer trozo (sin montar): vfat, exfat, ntfs, ext u otro
        internal static string TipoDe(byte[] b)
        {
            if (b == null || b.Length < 512) return "otro";
            Func<int, string, bool> en = (o, s) => { if (o + s.Length > b.Length) return false; for (int i = 0; i < s.Length; i++) if (b[o + i] != (byte)s[i]) return false; return true; };
            if (en(3, "EXFAT   ")) return "exfat";
            if (en(3, "NTFS    ")) return "ntfs";
            if (en(82, "FAT32   ") || en(54, "FAT16   ") || en(54, "FAT12   ") || (en(3, "MSDOS5.0") && en(54, "FAT"))) return "vfat";
            if (b.Length > 1082 && b[1080] == 0x53 && b[1081] == 0xEF) return "ext";
            return "otro";
        }
        private static byte[] Primeros(string aparato)
        {
            try
            {
                using (FileStream f = new FileStream(aparato, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    byte[] b = new byte[2048]; int n = 0, k;
                    while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k;
                    Array.Resize(ref b, n);
                    return b;
                }
            }
            catch { return null; }
        }
        internal static string MotivoDelTipo(string tipo)
        {
            switch (tipo)
            {
                case "vfat": case "exfat": case "ntfs": return null;
                case "ext": return "Esa memoria está en formato de Linux. Para llevarla a otra computadora hace falta FAT32 o exFAT.";
                default: return "La rocola no entiende el formato de esa memoria. Hace falta FAT32, exFAT o NTFS.";
            }
        }
        private static string Ambiente(string n) { try { string v = Environment.GetEnvironmentVariable(n); return string.IsNullOrWhiteSpace(v) ? null : v.Trim(); } catch { return null; } }

        // LAS MEMORIAS PUESTAS (sin montar nada): las de la prueba o las de /sys
        internal static List<RocolaOsMemoriaUsb> Busca()
        {
            List<RocolaOsMemoriaUsb> l = new List<RocolaOsMemoriaUsb>();
            string falsas = Ambiente("ROCOLA_GUARDA_USB"), disp = Ambiente("ROCOLA_GUARDA_USB_DISP");
            if (falsas != null || disp != null)
            {
                if (falsas != null) foreach (string c in falsas.Split(':')) if (c.Length > 0 && Directory.Exists(c)) l.Add(new RocolaOsMemoriaUsb { Dev = Path.GetFileName(c.TrimEnd('/')), Falsa = c, Tipo = "vfat", Bytes = 0 });
                if (disp != null) foreach (string c in disp.Split(':'))
                    {
                        if (c.Length == 0 || !File.Exists(c)) continue;
                        long tam = 0; try { tam = new FileInfo(c).Length; } catch { }
                        RocolaOsMemoriaUsb m = new RocolaOsMemoriaUsb { Dev = Path.GetFileName(c), Aparato = c, Bytes = tam, Tipo = TipoDe(Primeros(c)) };
                        m.Motivo = MotivoDelTipo(m.Tipo); l.Add(m);
                    }
                return l;
            }
            Dictionary<string, string> montaje = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                foreach (string ln in File.ReadAllLines("/proc/mounts"))
                {
                    string[] c = ln.Split(' ');
                    if (c.Length > 2 && c[0].StartsWith("/dev/", StringComparison.Ordinal) && !montaje.ContainsKey(c[0])) montaje[c[0]] = c[1].Replace("\\040", " ");
                }
            }
            catch { }
            string[] bloques;
            try { bloques = Directory.GetDirectories("/sys/class/block"); } catch { return l; }
            Array.Sort(bloques, StringComparer.Ordinal);
            foreach (string b in bloques)
            {
                string dev = Path.GetFileName(b);
                if (dev.StartsWith("loop", StringComparison.Ordinal) || dev.StartsWith("ram", StringComparison.Ordinal) || dev.StartsWith("zram", StringComparison.Ordinal)) continue;
                bool particion = File.Exists(Path.Combine(b, "partition"));
                string real = RocolaOsArchivos.Real(b) ?? b;
                string disco = particion ? Path.GetFileName(Path.GetDirectoryName(real)) : dev;
                if (!particion) { bool tiene = false; try { foreach (string h in Directory.GetDirectories(real)) if (File.Exists(Path.Combine(h, "partition"))) { tiene = true; break; } } catch { } if (tiene) continue; }
                bool usb = Lee("/sys/class/block/" + disco + "/removable") == "1" || real.Contains("/usb", StringComparison.Ordinal);
                if (!usb) continue;
                string donde;
                if (montaje.TryGetValue("/dev/" + dev, out donde) && RocolaOsArchivos.MontajeDeLaRocola(donde)) continue;   // (la de la rocola misma; revision 52, V1: /rocola/discos/* SI vale)
                long sec = 0; long.TryParse(Lee(b + "/size"), out sec);
                if (sec <= 0) continue;   // (un lector de tarjetas sin tarjeta)
                RocolaOsMemoriaUsb m = new RocolaOsMemoriaUsb { Dev = dev, Aparato = "/dev/" + dev, Bytes = sec * 512 };
                m.Tipo = TipoDe(Primeros(m.Aparato)); m.Motivo = MotivoDelTipo(m.Tipo);
                l.Add(m);
            }
            return l;
        }

        // ================================================================== el estado que ve la ventana
        private static readonly object cerrojo = new object();
        private static RocolaOsMemoriaUsb[] memorias = new RocolaOsMemoriaUsb[0];
        private static long vistoMs = -1000000;
        private static volatile bool mirando;
        private static string elegida;   // el Dev elegido (si sigue puesta)
        private static int corriendo;
        private static volatile bool cierre;
        private static Thread hilo;
        private static string queHace, mensaje; private static bool mensajeBien; private static long mensajeHastaMs;
        internal static bool Corriendo { get { return Volatile.Read(ref corriendo) != 0; } }
        internal static string QueHace { get { return queHace; } }

        // las memorias de la ultima mirada; si pasaron 2,5 s sin mirar (y no se esta guardando), vuelve a mirar en un hilo de fondo (la ventana pregunta cada 0,5 s)
        internal static RocolaOsMemoriaUsb[] Memorias()
        {
            if (!Corriendo && !mirando && Environment.TickCount64 - Volatile.Read(ref vistoMs) > 2500)
            {
                mirando = true;
                RocolaOs.Hilo("guarda-usb:mira", delegate
                {
                    try { RocolaOsMemoriaUsb[] a = Busca().ToArray(); lock (cerrojo) memorias = a; }
                    catch (Exception ex) { RocolaOs.Falla(Nombre, "buscar las memorias USB", ex); }
                    finally { Volatile.Write(ref vistoMs, Environment.TickCount64); mirando = false; }
                });
            }
            lock (cerrojo) return memorias;
        }
        // la memoria elegida (la primera si no se eligio ninguna o ya no esta puesta)
        internal static RocolaOsMemoriaUsb Elegida()
        {
            RocolaOsMemoriaUsb[] m = Memorias();
            if (m.Length == 0) return null;
            foreach (RocolaOsMemoriaUsb x in m) if (x.Dev == elegida) return x;
            return m[0];
        }
        internal static void OtraMemoria()
        {
            RocolaOsMemoriaUsb[] m = Memorias(); RocolaOsMemoriaUsb e = Elegida();
            if (m.Length < 2 || e == null) return;
            int i = Array.IndexOf(m, e);
            elegida = m[(i + 1) % m.Length].Dev;
        }
        // por que no se puede guardar ahora (null: se puede)
        internal static string NoSePuede()
        {
            if (!RocolaOs.Activo || !RocolaOs.Encendida(Form1.RocolaOsGuardaUsbNombre)) return "Necesita Rocola OS encendido.";
            RocolaOsMemoriaUsb m = Elegida();
            if (m == null) return "No hay ninguna memoria USB puesta. Conéctala y espera unos segundos.";
            if (m.Motivo != null) return m.Motivo;
            return null;
        }
        internal static string Mensaje(out bool bien)
        {
            bien = mensajeBien;
            return mensaje != null && Environment.TickCount64 < mensajeHastaMs ? mensaje : null;
        }
        private static void Dice(string t, bool bien, int segundos)
        {
            mensajeBien = bien; mensaje = t; mensajeHastaMs = Environment.TickCount64 + segundos * 1000L;
        }

        // ================================================================== guardar
        // desde la ventana: empieza el guardado en un hilo de fondo; false si no se puede (ya hay uno, o no hay memoria)
        internal static bool Guarda()
        {
            RocolaOsMemoriaUsb m = Elegida();
            if (NoSePuede() != null || m == null || Interlocked.Exchange(ref corriendo, 1) != 0) return false;
            cierre = false; mensaje = null; queHace = "Guardando en " + m.Nombre + "…";
            Thread t = new Thread(delegate () { Trabaja(m); }) { IsBackground = true, Name = "rocola-guarda-usb" };
            try { t.Priority = ThreadPriority.Lowest; } catch { }
            hilo = t; t.Start();
            return true;
        }
        // al cerrarse la rocola: corta lo que este en marcha (quita lo provisional y suelta la memoria) y espera a que acabe
        internal static void Para()
        {
            cierre = true;
            Thread t = hilo;
            if (t != null && Corriendo) { try { t.Join(8000); } catch { } }
        }

        internal static string MontajeDe(RocolaOsMemoriaUsb m)
        {
            try
            {
                foreach (string ln in File.ReadAllLines("/proc/mounts"))
                {
                    string[] c = ln.Split(' ');
                    if (c.Length > 3 && c[0] == m.Aparato) return c[1].Replace("\\040", " ") + "\t" + c[3];
                }
            }
            catch { }
            return null;
        }
        internal static string DirMontaje(RocolaOsMemoriaUsb m)
        {
            StringBuilder s = new StringBuilder();
            foreach (char c in m.Dev) s.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            return RocolaOs.Run("rocola-xp/guarda-usb/" + s);
        }
        internal static string Ultimo(string s) { string r = ""; foreach (string l in (s ?? "").Split('\n')) if (l.Trim().Length > 0) r = l.Trim(); return r; }

        // lo que se monto para escribir (para soltarlo despues)
        internal sealed class Montaje { internal string Raiz; internal string Punto; internal bool LoMonteYo; internal bool EstabaSoloLectura; }

        // MONTAR CON ESCRITURA (null y el motivo si no se pudo)
        internal static Montaje Monta(RocolaOsMemoriaUsb m, out string motivo)
        {
            motivo = null;
            if (m.Falsa != null) return new Montaje { Raiz = m.Falsa };
            string ya = MontajeDe(m);
            string sal;
            if (ya != null)
            {
                string[] p = ya.Split('\t');
                bool rw = (",," + p[1] + ",").Contains(",rw,") || p[1] == "rw";
                if (rw) return new Montaje { Raiz = p[0] };
                int r0 = RocolaOsArchivos.CorreOrden("mount", new[] { "-o", "remount,rw,nosuid,nodev,noexec", p[0] }, 20000, out sal);
                if (r0 != 0) { motivo = "No se pudo abrir la memoria para escribir" + (Ultimo(sal).Length > 0 ? " (" + Ultimo(sal) + ")" : "") + "."; return null; }
                return new Montaje { Raiz = p[0], Punto = p[0], EstabaSoloLectura = true };
            }
            string donde = DirMontaje(m);
            try { Directory.CreateDirectory(donde); } catch (Exception ex) { motivo = "No se pudo preparar el sitio donde montar la memoria (" + ex.Message + ")."; return null; }
            // NUNCA con «force» (un NTFS sucio no se monta; lo que se escribiera encima podria dejarlo peor)
            string tipo = m.Tipo == "ntfs" ? "ntfs3" : m.Tipo;
            string opc = "rw,nosuid,nodev,noexec" + (m.Tipo == "vfat" ? ",iocharset=utf8,shortname=mixed" : "");
            int r = RocolaOsArchivos.CorreOrden("mount", new[] { "-t", tipo, "-o", opc, m.Aparato, donde }, 30000, out sal);
            if (r != 0 && m.Tipo == "vfat") r = RocolaOsArchivos.CorreOrden("mount", new[] { "-t", tipo, "-o", "rw,nosuid,nodev,noexec", m.Aparato, donde }, 30000, out sal);
            if (r != 0)
            {
                try { Directory.Delete(donde); } catch { }
                string s = sal ?? "";
                if (m.Tipo == "ntfs" && (s.IndexOf("dirty", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("force", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("hibern", StringComparison.OrdinalIgnoreCase) >= 0))
                    motivo = "Esa memoria NTFS quedó «sucia» (Windows no la cerró bien). Conéctala a una computadora con Windows, déjalo que la revise y vuelve a intentar. La rocola no la toca así.";
                else if (s.IndexOf("read-only", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("write-protect", StringComparison.OrdinalIgnoreCase) >= 0)
                    motivo = "La memoria está protegida contra escritura (mira el seguro que traen algunas).";
                else motivo = "No se pudo montar la memoria para escribir" + (Ultimo(s).Length > 0 ? " (" + Ultimo(s) + ")" : "") + ".";
                return null;
            }
            return new Montaje { Raiz = donde, Punto = donde, LoMonteYo = true };
        }
        // SOLTAR: sync y desmontar (o volver a solo lectura si estaba asi). null si salio bien; si no, lo que paso
        internal static string Suelta(Montaje mo)
        {
            if (mo == null || mo.Punto == null) { string _; RocolaOsArchivos.CorreOrden("sync", new string[0], 60000, out _); return null; }
            string sal;
            RocolaOsArchivos.CorreOrden("sync", new string[0], 60000, out sal);
            if (mo.EstabaSoloLectura)
            {
                int r = RocolaOsArchivos.CorreOrden("mount", new[] { "-o", "remount,ro,nosuid,nodev,noexec", mo.Punto }, 20000, out sal);
                return r == 0 ? null : "no se pudo volver a dejar la memoria de solo lectura";
            }
            int u = -1;
            for (int i = 0; i < 4 && u != 0; i++) { u = RocolaOsArchivos.CorreOrden("umount", new[] { mo.Punto }, 30000, out sal); if (u != 0) Thread.Sleep(700); }
            if (u == 0) { try { Directory.Delete(mo.Punto); } catch { } return null; }
            return "no se pudo desmontar la memoria" + (Ultimo(sal).Length > 0 ? " (" + Ultimo(sal) + ")" : "");
        }

        private sealed class Resultado
        {
            internal int Archivos; internal long Bytes; internal string Carpeta; internal List<string> NoCupo = new List<string>(), Saltados = new List<string>();
            internal List<string> Hechos = new List<string>(); internal string Error; internal int Tapados;
        }

        private static void Trabaja(RocolaOsMemoriaUsb m)
        {
            Montaje mo = null; string mensajeFinal; bool bien = false;
            try
            {
                string motivo;
                queHace = "Abriendo " + m.Nombre + " para escribir…";
                mo = Monta(m, out motivo);
                if (mo == null) { mensajeFinal = motivo; RocolaOs.Apunta(Nombre, "no se pudo guardar en la USB " + m.Dev + ": " + motivo); }
                else
                {
                    Resultado r = Escribe(mo.Raiz, m);
                    string suelto = Suelta(mo); mo = null;
                    if (r.Error != null)
                    {
                        mensajeFinal = "No se guardó: " + r.Error + (suelto != null ? " Además, " + suelto + "." : "");
                        RocolaOs.Apunta(Nombre, "no se pudo guardar en la USB " + m.Dev + ": " + r.Error);
                    }
                    else
                    {
                        bien = suelto == null;
                        double mb = r.Bytes / 1048576.0;
                        RocolaOs.Apunta(Nombre, "guardado en la USB: " + r.Archivos + " archivos, " + mb.ToString("0.0", CultureInfo.InvariantCulture) + " MB (carpeta " + r.Carpeta + " de " + m.Dev + ")"
                            + (r.NoCupo.Count > 0 ? "; no cupieron " + r.NoCupo.Count : "") + (r.Saltados.Count > 0 ? "; no se copiaron " + r.Saltados.Count + " (" + string.Join(", ", r.Saltados) + ")" : "")
                            + (r.Tapados > 0 ? "; se taparon " + r.Tapados + " llaves dentro de las bitacoras" : "") + (suelto != null ? "; " + suelto : ""));
                        mensajeFinal = suelto != null
                            ? "Se guardó en la carpeta " + r.Carpeta + ", pero " + suelto + ". Espera un momento y no la quites todavía."
                            : "Listo: se guardó en la memoria USB, en la carpeta " + r.Carpeta + (r.NoCupo.Count > 0 ? ". La memoria se llenó: no cupieron " + r.NoCupo.Count + (r.NoCupo.Count == 1 ? " archivo" : " archivos") + " (" + string.Join(", ", r.NoCupo) + ")" : "") + ". Ya puedes quitarla.";
                    }
                }
            }
            catch (Exception ex)
            {
                RocolaOs.Falla(Nombre, "guardar en la USB", ex);
                string suelto = null; try { suelto = Suelta(mo); } catch { }
                mensajeFinal = "No se guardó: " + ex.Message + (suelto != null ? " Además, " + suelto + "." : "");
            }
            Dice(mensajeFinal, bien, bien ? 600 : 300);
            queHace = null;
            Volatile.Write(ref corriendo, 0);
        }

        // ESCRIBIR todo en una carpeta provisional de la raiz y, si salio bien, ponerle su nombre
        private static Resultado Escribe(string raiz, RocolaOsMemoriaUsb m)
        {
            Resultado res = new Resultado();
            DateTime ahora = DateTime.Now;
            string baseNombre = "rocola-" + ahora.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture);
            string final = baseNombre; int k = 2;
            while ((Directory.Exists(Path.Combine(raiz, final)) || File.Exists(Path.Combine(raiz, final))) && k < 100) { final = baseNombre + "-" + k.ToString(CultureInfo.InvariantCulture); k++; }
            string provisional = Path.Combine(raiz, ".guardando-" + final), destino = Path.Combine(raiz, final);
            long libre = Libre(raiz);
            if (libre < MinimoLibre) { res.Error = "la memoria está llena (le quedan " + Tam(Math.Max(0, libre)) + ")."; return res; }
            try
            {
                QuitaProvisionalesViejos(raiz);
                if (Directory.Exists(provisional)) Directory.Delete(provisional, true);
                Directory.CreateDirectory(provisional);
                List<string> secretos = ValoresSecretos();
                List<Item> lista = Lista();
                int n = 0, falla = 0, cierraEn = 0; int.TryParse(Ambiente("ROCOLA_GUARDA_USB_FALLA"), out falla); int.TryParse(Ambiente("ROCOLA_GUARDA_USB_CIERRA_EN"), out cierraEn);
                // (solo las pruebas) un archivo «se rota» como la bitacora al pasar de su tope: SE_VA lo quita justo antes de leerlo y SE_ROTA justo despues
                string seVa = Ambiente("ROCOLA_GUARDA_USB_SE_VA"), seRota = Ambiente("ROCOLA_GUARDA_USB_SE_ROTA");
                long reserva = 64 * 1024;   // para el LEEME
                foreach (Item it in lista)
                {
                    if (cierre) throw new OperationCanceledException("la rocola se estaba cerrando");
                    if (cierraEn > 0 && n == cierraEn) cierre = true;   // (solo las pruebas: ROCOLA_GUARDA_USB_CIERRA_EN=N, la rocola «se cierra» tras N archivos)
                    queHace ="Guardando en " + m.Nombre + "… " + (n + 1) + " de " + lista.Count;
                    if (it.Ruta != null)
                    {
                        string no = NoSeCopia(it.Ruta);
                        if (no != null) { res.Saltados.Add(it.Nombre + ": " + no); continue; }
                    }
                    // (la 59, bug sistema-5) lo que mide se saca al leerlo (del archivo ya abierto) y no se vuelve a mirar despues: si en ese rato la bitacora se
                    // roto (BitacoraDias la mueve al pasar de su tope, la poda borra una parte vieja), antes la segunda mirada lanzaba y se quitaba TODO lo
                    // guardado. Un archivo que ya no esta al ir a leerlo se salta (y el LEEME lo dice) en vez de tirar el guardado entero.
                    long largo = 0; byte[] b;
                    try
                    {
                        if (it.Ruta != null && seVa == it.Nombre) File.Delete(it.Ruta);
                        b = it.Ruta != null ? LeeFinal(it.Ruta, it.Tope, out largo) : it.Genera();
                        if (it.Ruta != null && seRota == it.Nombre) File.Move(it.Ruta, it.Ruta + ".rotada-prueba", true);
                    }
                    catch (Exception ex) when (it.Ruta != null && (ex is FileNotFoundException || ex is DirectoryNotFoundException)) { res.Saltados.Add(it.Nombre + ": ya no estaba al ir a leerlo (se rotó la bitácora)"); continue; }
                    int tap; b = Redacta(b, secretos, out tap); res.Tapados += tap;
                    n++;
                    if (falla > 0 && n == falla) throw new IOException("falló al escribir " + it.Nombre + " (prueba)");
                    if (b.Length + reserva > libre) { res.NoCupo.Add(it.Nombre); continue; }
                    try { EscribeArchivo(Path.Combine(provisional, it.Nombre), b); }
                    catch (IOException ex) when (SinSitio(ex)) { try { File.Delete(Path.Combine(provisional, it.Nombre)); } catch { } res.NoCupo.Add(it.Nombre); libre = 0; continue; }
                    libre -= b.Length; res.Archivos++; res.Bytes += b.Length; res.Hechos.Add(it.Nombre + "\t" + Tam(b.Length) + "\t" + it.Que + (it.Ruta != null && largo > it.Tope ? " (solo el final: los últimos " + Tam(it.Tope) + ")" : ""));
                    // (en una memoria que se llena por dentro, el sitio libre real baja mas de lo contado: se vuelve a mirar de vez en cuando)
                    if (res.Archivos % 4 == 0) { long l2 = Libre(raiz); if (l2 >= 0 && l2 < libre) libre = l2; }
                }
                if (res.Archivos == 0) { res.Error = res.NoCupo.Count > 0 ? "la memoria está casi llena: no cupo ni lo mínimo." : "no había nada que guardar."; QuitaProvisional(provisional); return res; }
                byte[] leeme = Encoding.UTF8.GetBytes(Leeme(ahora, m, res));
                try { EscribeArchivo(Path.Combine(provisional, "LEEME.txt"), leeme); res.Archivos++; res.Bytes += leeme.Length; }
                catch (IOException ex) when (SinSitio(ex)) { res.NoCupo.Add("LEEME.txt"); }
                if (cierre) throw new OperationCanceledException("la rocola se estaba cerrando");
                Directory.Move(provisional, destino);
                res.Carpeta = final;
                return res;
            }
            catch (Exception ex)
            {
                QuitaProvisional(provisional);
                res.Error = ex is OperationCanceledException ? "la rocola se estaba cerrando; lo que se había escrito se quitó." : ex.Message + (ex is IOException ? " Lo que se había escrito se quitó." : "");
                res.Carpeta = null;
                return res;
            }
        }
        // D9: una carpeta «.guardando-rocola-AAAA-MM-DD-HHMM[-N]» que un apagon dejo en la memoria se quita la siguiente vez que se guarda en ella (solo las de este nombre exacto)
        private static readonly System.Text.RegularExpressions.Regex nombreProvisional = new System.Text.RegularExpressions.Regex(@"^\.guardando-rocola-\d{4}-\d{2}-\d{2}-\d{4}(-\d{1,3})?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        private static void QuitaProvisionalesViejos(string raiz)
        {
            try
            {
                foreach (string d in Directory.GetDirectories(raiz))
                {
                    string n = Path.GetFileName(d);
                    if (!nombreProvisional.IsMatch(n)) continue;
                    if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue;
                    QuitaProvisional(d);
                    RocolaOs.Apunta(Nombre, "se quito una carpeta provisional que un apagon dejo en la memoria USB: " + n);
                }
            }
            catch { }
        }
        private static void QuitaProvisional(string p) { try { if (Directory.Exists(p)) Directory.Delete(p, true); } catch { } }
        private static bool SinSitio(IOException ex) { return ex.Message.IndexOf("No space", StringComparison.OrdinalIgnoreCase) >= 0 || ex.Message.IndexOf("disk full", StringComparison.OrdinalIgnoreCase) >= 0 || ex.HResult == 28 || (ex.HResult & 0xFFFF) == 112 || ex.Message.IndexOf("quota", StringComparison.OrdinalIgnoreCase) >= 0; }
        internal static long Libre(string raiz)
        {
            string e = Ambiente("ROCOLA_GUARDA_USB_LIBRE"); long v;
            if (e != null && long.TryParse(e, out v)) return v;
            try { return new DriveInfo(raiz).AvailableFreeSpace; } catch { return long.MaxValue / 4; }
        }
        // el archivo entero o, si pasa de tope, su final desde el siguiente renglon
        internal static byte[] LeeFinal(string ruta, long tope)   // (4-12-2026, TE: tambien lo usa el .zip de la pagina del telefono)
        {
            long _; return LeeFinal(ruta, tope, out _);
        }
        // (la 59, bug sistema-5) y lo que media el archivo al leerlo (para decir «solo el final» sin volver a mirar el archivo, que pudo rotarse)
        internal static byte[] LeeFinal(string ruta, long tope, out long largo)
        {
            using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long len = f.Length, desde = Math.Max(0, len - tope);
                largo = len;
                f.Seek(desde, SeekOrigin.Begin);
                MemoryStream ms = new MemoryStream((int)Math.Min(len - desde, tope));
                f.CopyTo(ms);
                byte[] b = ms.ToArray();
                if (desde > 0) { int i = Array.IndexOf(b, (byte)'\n'); if (i >= 0 && i + 1 < b.Length) { byte[] c = new byte[b.Length - i - 1]; Array.Copy(b, i + 1, c, 0, c.Length); b = c; } }
                return b;
            }
        }
        // sin File.Copy ni permisos (FAT y exFAT no los tienen); con fsync
        private static void EscribeArchivo(string ruta, byte[] b)
        {
            using (FileStream f = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                f.Write(b, 0, b.Length);
                f.Flush(true);
            }
        }
        private static string Leeme(DateTime ahora, RocolaOsMemoriaUsb m, Resultado r)
        {
            StringBuilder s = new StringBuilder();
            s.Append('﻿');
            s.Append("LA BITACORA DE LA ROCOLA\r\n========================\r\n");
            s.Append("Guardada: ").Append(ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(" (hora de la rocola)\r\n");
            s.Append("Programa: ").Append(VersionRocolaOs.Linea).Append("\r\n");
            string sis = ""; try { sis = Form1.RocolaOsActualiza.Estado().Corre; } catch { }
            if (string.IsNullOrEmpty(sis)) sis = Lee("/usr/lib/rocola-xp/version");
            s.Append("Sistema: ").Append(string.IsNullOrEmpty(sis) ? "(no se sabe)" : sis).Append("\r\n");
            s.Append("Memoria: ").Append(m.Nombre).Append(", ").Append(m.Formato).Append("\r\n\r\n");
            s.Append("Lo que hay en esta carpeta (texto plano; se abre con el Bloc de notas):\r\n");
            foreach (string h in r.Hechos) { string[] p = h.Split('\t'); s.Append("  ").Append(p[0]).Append("  (").Append(p[1]).Append(")  ").Append(p[2]).Append("\r\n"); }
            s.Append("  LEEME.txt  este archivo\r\n");
            if (r.NoCupo.Count > 0) s.Append("\r\nNO CUPIERON (la memoria se llenó): ").Append(string.Join(", ", r.NoCupo)).Append("\r\n");
            if (r.Saltados.Count > 0) { s.Append("\r\nNO SE COPIARON a propósito:\r\n"); foreach (string x in r.Saltados) s.Append("  ").Append(x).Append("\r\n"); }
            s.Append("\r\nLO QUE NUNCA SE GUARDA: ninguna llave ni contraseña (de GitHub, Spotify, Soloist u otras), la cuenta de Spotify ni los datos de Soloist.\r\n");
            if (r.Tapados > 0) s.Append("Dentro de las bitácoras se taparon ").Append(r.Tapados).Append(" textos que coincidían con alguna llave: salen como [llave].\r\n");
            return s.ToString();
        }

        // al arrancar: si la rocola se cerro sin soltar una memoria (se corto de golpe), la suelta
        internal static void LimpiaRestos()
        {
            try
            {
                string pref = RocolaOs.Run("rocola-xp/guarda-usb/");
                string[] lns; try { lns = File.ReadAllLines("/proc/mounts"); } catch { return; }
                foreach (string ln in lns)
                {
                    string[] c = ln.Split(' ');
                    if (c.Length < 2) continue;
                    string donde = c[1].Replace("\\040", " ");
                    if (!donde.StartsWith(pref, StringComparison.Ordinal)) continue;
                    string sal; string _;
                    RocolaOsArchivos.CorreOrden("sync", new string[0], 60000, out _);
                    if (RocolaOsArchivos.CorreOrden("umount", new[] { donde }, 30000, out sal) == 0) { try { Directory.Delete(donde); } catch { } RocolaOs.Apunta(Nombre, "una memoria USB que quedó montada con escritura se soltó al arrancar: " + donde); }
                }
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "soltar memorias que quedaron montadas", ex); }
        }

        // PARA LAS PRUEBAS: guardar en una memoria dada y devolver el mensaje final. SIN hilo: las ordenes de prueba corren dentro del inicializador del modulo y un hilo
        // que toque un tipo del programa se quedaria esperando a que ese inicializador acabe (el mismo trabajo que hace el hilo de la ventana)
        internal static string GuardaYEspera(RocolaOsMemoriaUsb m, out bool bien)
        {
            lock (cerrojo) memorias = new[] { m };
            elegida = m.Dev; Volatile.Write(ref vistoMs, Environment.TickCount64);
            Dice(null, false, 0);
            if (NoSePuede() != null || Interlocked.Exchange(ref corriendo, 1) != 0) { bien = false; return "(no empezo: " + NoSePuede() + ")"; }
            cierre = false; mensaje = null; queHace = "Guardando en " + m.Nombre + "…";
            Trabaja(m);
            return Mensaje(out bien);
        }
    }
}
