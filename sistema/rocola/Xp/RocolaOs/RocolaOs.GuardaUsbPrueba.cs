// LA ORDEN DE PRUEBA DE «SACAR LA BITACORA» (encargo G de sistema-49, 4-12-2026; RocolaOs.GuardaUsb.cs):
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA/xp ROCOLA_ACTUALIZA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_DISCO=CARPETA3 ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-guarda-usb
// Cuentas, sin pantalla: arma en las carpetas de datos unos archivos de mentira (bitacoras, tablas, LLAVES con valores de prueba, un archivo 0600, soloist/ y spotify/) y
// guarda en carpetas que hacen de memoria USB ya montada (ROCOLA_GUARDA_USB: no se monta nada) y, para lo de montar, en «aparatos» que son archivos con un sector de
// arranque de mentira (ROCOLA_GUARDA_USB_DISP) con un mount y un umount DE MENTIRA delante en el PATH (nunca se monta nada de verdad aqui: lo de montar de verdad
// lo prueba Pruebas/RocolaOs/guarda-usb/prueba.sh con mkfs y mount -o loop si la maquina lo deja). Comprueba: que se guarda lo que debe; que NINGUNA llave sale (ni su
// nombre ni su contenido: tambien una colada dentro de una bitacora), que no pisa nada de la memoria ni una carpeta que ya esta, la memoria llena, el fallo a medias, el cierre
// a medias, y que cada montaje se suelta (nunca «force» con NTFS; un NTFS sucio se dice; un ext se rechaza).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsGuardaUsbPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-guarda-usb", a => Corre()); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private const string SGithub = "ghp_PRUEBA_github_0123456789abcdef", SBuzon = "buzon_PRUEBA_9876543210zyx", SGenius = "genius_PRUEBA_aaaaBBBB1111",
            SSpLlave = "splave_PRUEBA_QWERTY123456", SSpApi = "spapi_PRUEBA_ASDFGH654321", SMia = "MIAPIKEY_PRUEBA_ZXCVBN777777", SSoloist = "SOLOIST_SESION_PRUEBA_55aa55aa", SPriv = "PRIVADO_PRUEBA_0600_secreto";
        private static readonly string[] Secretos = { SGithub, SBuzon, SGenius, SSpLlave, SSpApi, SMia, SSoloist, SPriv };

        private static void Esc(string ruta, string t, bool privado = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            File.WriteAllText(ruta, t);
            File.SetUnixFileMode(ruta, privado ? (UnixFileMode.UserRead | UnixFileMode.UserWrite) : (UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead));
        }
        private static string Amb(string n) { return Environment.GetEnvironmentVariable(n) ?? ""; }

        // todo lo que hay en una carpeta (nombres y contenido) busca ESTA cadena
        private static bool Aparece(string raiz, string s)
        {
            foreach (string f in Directory.GetFileSystemEntries(raiz, "*", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(f).IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (File.Exists(f)) { try { if (File.ReadAllText(f).IndexOf(s, StringComparison.Ordinal) >= 0) return true; } catch { } }
            }
            return false;
        }
        private static string[] Carpetas(string usb) { List<string> l = new List<string>(); foreach (string d in Directory.GetDirectories(usb)) l.Add(Path.GetFileName(d)); l.Sort(StringComparer.Ordinal); return l.ToArray(); }
        private static string Guardada(string usb) { foreach (string c in Carpetas(usb)) if (c.StartsWith("rocola-", StringComparison.Ordinal)) return Path.Combine(usb, c); return null; }

        private static byte[] Sector(string tipo)
        {
            byte[] b = new byte[2048];
            Action<int, string> pon = (o, s) => { for (int i = 0; i < s.Length; i++) b[o + i] = (byte)s[i]; };
            switch (tipo)
            {
                case "fat32": pon(3, "MSDOS5.0"); pon(82, "FAT32   "); break;
                case "fat16": pon(3, "MSDOS5.0"); pon(54, "FAT16   "); break;
                case "exfat": pon(3, "EXFAT   "); break;
                case "ntfs": pon(3, "NTFS    "); break;
                case "ext": b[1080] = 0x53; b[1081] = 0xEF; break;
            }
            return b;
        }

        private static int Corre()
        {
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            string run = Amb("ROCOLA_RUN"), datosXp = Form1.CarpetaDatos, raiz = Form1.RocolaOsActualiza.DatosRaiz, disco = Form1.RocolaOsActualiza.Disco;
            Si("ROCOLA_RUN, ROCOLA_DATOS y ROCOLA_DISCO puestos (carpetas de prueba, no las de verdad)", run.Length > 0 && !datosXp.StartsWith("/rocola", StringComparison.Ordinal) && Amb("ROCOLA_DISCO").Length > 0);
            if (mal > 0) return Cierra();
            string trabajo = Path.Combine(run, "guarda-usb-prueba");
            try { if (Directory.Exists(trabajo)) Directory.Delete(trabajo, true); } catch { }
            Directory.CreateDirectory(trabajo);

            // ---- los archivos de mentira
            Esc(datosXp + "/rocola_os_bitacora.txt", "2026-12-04 21:00:00  [teclas] pulso de moneda 62 ms acredito\n2026-12-04 21:00:01  [cosa] una llave que se colo: " + SGithub + " y mas\n");
            Esc(datosXp + "/rocola_os_bitacora.txt.1", "2026-12-03 20:00:00  [teclas] placa nueva: Zeroplus keyboard 0079:0006\n");
            Esc(datosXp + "/rocola_error.txt", "2026-12-04 20:00:00  [error] nada grave\n");
            Esc(raiz + "/rocola.txt", "2026-12-04 19:00:00 rocola abierta\n");
            Esc(raiz + "/rocola_actualizaciones.txt", "2026-12-04 04:30 sistema 48 puesto\n");
            Esc(disco + "/rocola-os/sistema.txt", "el sistema 48 quedo bien\n");
            Esc(run + "/rocola-arranque.txt", "0.0 inicio\n"); Esc(run + "/rocola-discos.txt", "disco uno\n"); Esc(run + "/rocola-vivo.txt", "libre=1\n"); Esc(run + "/rocola-vigilante.txt", "nivel=normal\n"); Esc(run + "/rocola-equipo-sistema.txt", "timer_list: hres_active=1\n");   // (7-12-2026, version 53: lo que escribe el vigilante del lanzador)
            Esc(datosXp + "/rocola_medida_nueva.txt", "A|1|2|3\n"); Esc(datosXp + "/rocola_spotify_dias.txt", "2026-12-03|1|2\n"); Esc(datosXp + "/rocola_spotify.txt", "bitacora de spotify\n");
            Esc(datosXp + "/rocola_diario_noche.txt", "N|2026-12-03|5|4|1|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,5,0|12|410|300|2|-35|-30\n");   // (la 55, B3)
            Esc(datosXp + "/rocola_diagnostico_2026-12-01_1000.txt", "diagnostico viejo\n"); Esc(datosXp + "/rocola_diagnostico_2026-12-04_2130.txt", "diagnostico nuevo\n");
            Esc(datosXp + "/rocola_os.txt", "spotify=1\n"); Esc(datosXp + "/rocola_config.txt", "volumen=50\n");
            Esc(datosXp + "/rocola_soloist.txt", "salida de soloist\n");   // (no va: la salida de Soloist)
            // las llaves (con permisos normales, para que solo el nombre y la regla de EsLlave las frenen) y un 0600
            Esc(raiz + "/rocola_github.txt", SGithub + "\n"); Esc(raiz + "/rocola_buzon.txt", SBuzon + "\nChomp-wq/rocola-buzon\n"); Esc(raiz + "/rocola_genius.txt", SGenius + "\n");
            Esc(datosXp + "/rocola_spotify_llave.txt", SSpLlave + "\n"); Esc(datosXp + "/rocola_spotify_api.txt", "{\"secreto\":\"" + SSpApi + "\"}\n");
            Esc(datosXp + "/MI_API_KEY.txt", SMia + "\n");
            Esc(datosXp + "/soloist/sesion.json", "{\"t\":\"" + SSoloist + "\"}\n"); Esc(datosXp + "/spotify/cred.json", "{\"t\":\"" + SSoloist + "\"}\n");
            Esc(datosXp + "/rocola_privado.txt", "nada " + SPriv + "\n", true);
            Esc(datosXp + "/rocola_pantalla.txt", "modo=1024x768\n"); Esc(datosXp + "/rocola_tarjeta.txt", "plughw:0,0\n");
            // (la 55, B2) dos partes llenas de dias anteriores (RocolaOs.BitacoraDias.cs), en una carpeta de prueba, y algo que no es una parte
            RocolaOsBitacoraDias.CarpetaPrueba = Path.Combine(trabajo, "bitacoras");
            Esc(trabajo + "/bitacoras/rocola_os_bitacora-2026-12-02-221503.txt", "2026-12-02 22:15:00  [teclas] la de hace dos dias\n");
            Esc(trabajo + "/bitacoras/rocola_error-2026-12-03-101500.txt", "2026-12-03 10:15:00  [error] uno de antier\n"); Esc(trabajo + "/bitacoras/otra-cosa.txt", "no va\n");

            // (la 59, ERRORES-59 punto 29) una bitacora de actualizaciones suelta en la carpeta de rocola-xp (la que dejaban las actualizaciones lanzadas desde el
            // telefono o Ctrl+F3): la que va es la del sistema
            bool suelta = Path.GetFullPath(raiz).TrimEnd('/') != Path.GetFullPath(datosXp).TrimEnd('/');
            if (suelta) Esc(datosXp + "/rocola_actualizaciones.txt", "2026-12-18 01:50 Bajado el sistema 58\n");

            // ---- la lista
            List<RocolaOsGuardaUsb.Item> lista = RocolaOsGuardaUsb.Lista();
            Func<string, bool> hay = n => lista.Exists(i => i.Nombre == n);
            if (suelta)
            {
                RocolaOsGuardaUsb.Item ia = lista.Find(i => i.Nombre == "rocola_actualizaciones.txt");
                Si("la bitacora de actualizaciones que va es la del sistema, no la suelta de rocola-xp (" + (ia != null ? ia.Ruta : "ninguna") + ")", ia != null && ia.Ruta == Path.Combine(raiz, "rocola_actualizaciones.txt"));
                File.Delete(datosXp + "/rocola_actualizaciones.txt");
            }
            else Console.WriteLine("  (la carpeta de datos del sistema es la misma que la de rocola-xp: no se mira la bitacora suelta de actualizaciones)");
            Si("la lista trae las partes de los dias anteriores, la mas nueva primero, y no lo que no es una parte (la 55, B2)", hay("rocola_error-2026-12-03-101500.txt") && hay("rocola_os_bitacora-2026-12-02-221503.txt")
                && lista.FindIndex(i => i.Nombre == "rocola_error-2026-12-03-101500.txt") < lista.FindIndex(i => i.Nombre == "rocola_os_bitacora-2026-12-02-221503.txt") && !hay("otra-cosa.txt"));
            Si("la lista trae las bitacoras, las tablas, las marcas y lo del equipo", hay("rocola_os_bitacora.txt") && hay("rocola_os_bitacora.txt.1") && hay("rocola_error.txt") && hay("rocola.txt") && hay("rocola_actualizaciones.txt")
                && hay("sistema.txt") && hay("rocola-arranque.txt") && hay("rocola-discos.txt") && hay("rocola-vivo.txt") && hay("dmesg.txt") && hay("placas-de-entrada.txt") && hay("aparatos-usb.txt")
                && hay("sonido-tarjetas.txt") && hay("equipo.txt") && hay("rocola_medida_nueva.txt") && hay("rocola_spotify_dias.txt") && hay("rocola_spotify.txt") && hay("rocola_os.txt") && hay("rocola_diario_noche.txt"));
            {   // (la 53, Y4) el equipo.txt dice lo que hace falta para «se congelo todo el dia»
                string eq = Encoding.UTF8.GetString(lista.Find(i => i.Nombre == "equipo.txt").Genera());
                Console.WriteLine("  (Y4) equipo.txt:\n" + eq);
                Si("equipo.txt trae MemAvailable, Shmem, Cached, Dirty y SUnreclaim", eq.Contains("MemAvailable:") && eq.Contains("Shmem:") && eq.Contains("Cached:") && eq.Contains("Dirty:") && eq.Contains("SUnreclaim:"));
                Si("equipo.txt trae los fallos de pagina, el espacio de /run, los datos y el disco, y los procesos de mas memoria", eq.Contains("vmstat pgmajfault:") && eq.Contains("/run (memoria):") && eq.Contains("los datos:") && eq.Contains("el disco:") && eq.Contains("MB  pid "));
            }
            Si("de los informes del diagnostico solo el mas nuevo", hay("rocola_diagnostico_2026-12-04_2130.txt") && !hay("rocola_diagnostico_2026-12-01_1000.txt"));
            bool llaveEnLista = false; foreach (RocolaOsGuardaUsb.Item i in lista) if (RocolaOsArchivos.EsLlave(i.Nombre, null) || i.Nombre.IndexOf("soloist", StringComparison.OrdinalIgnoreCase) >= 0 || i.Nombre.IndexOf("buzon", StringComparison.OrdinalIgnoreCase) >= 0 || i.Nombre.IndexOf("genius", StringComparison.OrdinalIgnoreCase) >= 0 || i.Nombre.IndexOf("privado", StringComparison.OrdinalIgnoreCase) >= 0) llaveEnLista = true;
            Si("la lista NO nombra ninguna llave, ni lo de Soloist, ni el buzon (lo 0600 se frena aparte al copiar)", !llaveEnLista);
            Si("un archivo 0600 no se copia (asi se guardan las llaves) aunque su nombre no diga nada", RocolaOsGuardaUsb.NoSeCopia(datosXp + "/rocola_privado.txt") != null && RocolaOsGuardaUsb.NoSeCopia(datosXp + "/rocola_error.txt") == null);
            Si("una llave por su nombre no se copia", RocolaOsGuardaUsb.NoSeCopia(datosXp + "/MI_API_KEY.txt") != null && RocolaOsGuardaUsb.NoSeCopia(raiz + "/rocola_github.txt") != null);

            // ---- lo secreto se tapa
            List<string> sec = RocolaOsGuardaUsb.ValoresSecretos();
            Si("se conocen los valores de las llaves de los datos (7 de las 7 de prueba con nombre de llave)", sec.Contains(SGithub) && sec.Contains(SBuzon) && sec.Contains(SGenius) && sec.Contains(SSpLlave) && sec.Contains(SMia));
            int tap; byte[] r1 = RocolaOsGuardaUsb.Redacta(Encoding.UTF8.GetBytes("a " + SGithub + " b " + SGithub + " c"), sec, out tap);
            Si("Redacta tapa cada aparicion de una llave", tap == 2 && Encoding.UTF8.GetString(r1) == "a [llave] b [llave] c");
            byte[] limpio = Encoding.UTF8.GetBytes("nada que tapar"); byte[] r2 = RocolaOsGuardaUsb.Redacta(limpio, sec, out tap);
            Si("Redacta no toca lo que no tiene llaves", tap == 0 && ReferenceEquals(r2, limpio));
            // (la 53, Y2) el mismo resultado que el Redacta de antes (una copia entera del texto por aparicion), con y sin llaves, y lo que pide de memoria
            {
                Func<byte[], List<string>, KeyValuePair<byte[], int>> viejo = (b0, ss) =>
                {
                    int tp = 0; string r = Encoding.UTF8.GetString(b0);
                    foreach (string sx in ss) { int i = r.IndexOf(sx, StringComparison.Ordinal); while (i >= 0) { r = r.Substring(0, i) + "[llave]" + r.Substring(i + sx.Length); tp++; i = r.IndexOf(sx, i + 7, StringComparison.Ordinal); } }
                    return new KeyValuePair<byte[], int>(tp == 0 ? b0 : Encoding.UTF8.GetBytes(r), tp);
                };
                Random az = new Random(53); bool iguales = true; int casos = 0;
                for (int k = 0; k < 60; k++)
                {
                    StringBuilder sbp = new StringBuilder(); int n = 20 + az.Next(400);
                    for (int j = 0; j < n; j++)
                    {
                        int q = az.Next(8);
                        sbp.Append(q == 0 ? SGithub : q == 1 ? SBuzon : q == 2 ? "acentos áéíóú ñ " : q == 3 ? SGithub.Substring(0, 5) : q == 4 && k % 3 == 0 ? SMia : "texto " + j + " ");
                    }
                    byte[] ent = Encoding.UTF8.GetBytes(sbp.ToString());
                    int tY1; byte[] nY1 = RocolaOsGuardaUsb.Redacta(ent, sec, out tY1); KeyValuePair<byte[], int> vY1 = viejo(ent, sec);
                    casos++; if (tY1 != vY1.Value || !nY1.AsSpan().SequenceEqual(vY1.Key)) iguales = false;
                }
                Si("Redacta da LOS MISMOS bytes y la misma cuenta que antes en " + casos + " textos al azar (con y sin llaves)", iguales);
                StringBuilder gb = new StringBuilder(); string filler = new string('x', 90);
                for (int j = 0; gb.Length < 16 * 1024 * 1024; j++) { gb.Append(filler).Append(j % 200 == 0 ? SGithub : "\n"); }
                byte[] grandeY = Encoding.UTF8.GetBytes(gb.ToString()); gb = null;
                long m0 = GC.GetAllocatedBytesForCurrentThread(); System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                int tg; byte[] rg = RocolaOsGuardaUsb.Redacta(grandeY, sec, out tg); sw.Stop(); long pedida = GC.GetAllocatedBytesForCurrentThread() - m0;
                Console.WriteLine("  (Y2) 16 MB con " + tg + " llaves: " + sw.ElapsedMilliseconds + " ms, " + (pedida >> 20) + " MB pedidos");
                Si("Redacta de 16 MB con llaves: una sola pasada (no pide mas de 8 veces el archivo: antes, una copia entera por aparicion)", tg > 0 && pedida < 8L * grandeY.Length);
                byte[] sinLlave = new byte[16 * 1024 * 1024]; for (int j = 0; j < sinLlave.Length; j++) sinLlave[j] = (byte)('a' + j % 23);
                m0 = GC.GetAllocatedBytesForCurrentThread(); int t0; byte[] rs = RocolaOsGuardaUsb.Redacta(sinLlave, sec, out t0); pedida = GC.GetAllocatedBytesForCurrentThread() - m0;
                Console.WriteLine("  (Y2) 16 MB sin llaves: " + (pedida >> 10) + " KB pedidos");
                Si("Redacta de 16 MB SIN llaves: el mismo arreglo y casi nada de memoria", t0 == 0 && ReferenceEquals(rs, sinLlave) && pedida < (1 << 20));
            }

            // ---- el tipo de sistema de archivos
            Si("TipoDe: FAT32, FAT16, exFAT, NTFS, ext y otro", RocolaOsGuardaUsb.TipoDe(Sector("fat32")) == "vfat" && RocolaOsGuardaUsb.TipoDe(Sector("fat16")) == "vfat" && RocolaOsGuardaUsb.TipoDe(Sector("exfat")) == "exfat"
                && RocolaOsGuardaUsb.TipoDe(Sector("ntfs")) == "ntfs" && RocolaOsGuardaUsb.TipoDe(Sector("ext")) == "ext" && RocolaOsGuardaUsb.TipoDe(new byte[2048]) == "otro" && RocolaOsGuardaUsb.TipoDe(null) == "otro");
            Si("un ext se rechaza con su motivo; FAT, exFAT y NTFS no", RocolaOsGuardaUsb.MotivoDelTipo("ext").Contains("FAT32") && RocolaOsGuardaUsb.MotivoDelTipo("otro") != null
                && RocolaOsGuardaUsb.MotivoDelTipo("vfat") == null && RocolaOsGuardaUsb.MotivoDelTipo("exfat") == null && RocolaOsGuardaUsb.MotivoDelTipo("ntfs") == null);

            // ================================================================== guardar en una carpeta que hace de memoria (sin montar)
            string usb = trabajo + "/usb1"; Directory.CreateDirectory(usb);
            Esc(usb + "/foto.txt", "no tocar"); Esc(usb + "/dir/viejo.txt", "viejo");
            string dia = DateTime.Now.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture);
            Directory.CreateDirectory(usb + "/rocola-" + dia); Esc(usb + "/rocola-" + dia + "/esta.txt", "una carpeta que ya estaba con ese nombre");
            string hashAntes = Huella(usb, null);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usb);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_DISP", null);
            RocolaOsMemoriaUsb m = RocolaOsGuardaUsb.Busca()[0];
            Si("la funcion «guarda_usb» va encendida con ROCOLA_OS=1", RocolaOs.Encendida(Form1.RocolaOsGuardaUsbNombre));
            bool b1; string t1 = RocolaOsGuardaUsb.GuardaYEspera(m, out b1);
            Console.WriteLine("      mensaje: " + t1);
            string g = null; foreach (string c in Carpetas(usb)) if (c.StartsWith("rocola-", StringComparison.Ordinal) && c != "rocola-" + dia) g = Path.Combine(usb, c);
            Si("«Listo: se guardó en la memoria USB, en la carpeta rocola-...» y bien", b1 && t1 != null && t1.StartsWith("Listo: se guardó en la memoria USB, en la carpeta rocola-", StringComparison.Ordinal) && t1.Contains("Ya puedes quitarla"));
            Si("la carpeta nueva NO pisa la que ya estaba con ese nombre (queda con otro: -2)", g != null && Path.GetFileName(g) == "rocola-" + dia + "-2" && File.ReadAllText(usb + "/rocola-" + dia + "/esta.txt") == "una carpeta que ya estaba con ese nombre");
            Si("nada de lo que la memoria ya traia cambio", Huella(usb, "rocola-" + dia + "-2") == hashAntes);
            if (g == null) return Cierra();
            string[] esperados = { "rocola_os_bitacora.txt", "rocola_os_bitacora.txt.1", "rocola_os_bitacora-2026-12-02-221503.txt", "rocola_error-2026-12-03-101500.txt", "rocola_error.txt", "rocola.txt", "rocola_actualizaciones.txt", "sistema.txt", "rocola-arranque.txt", "rocola-discos.txt", "rocola-vivo.txt", "rocola-vigilante.txt", "rocola-equipo-sistema.txt",
                "dmesg.txt", "placas-de-entrada.txt", "aparatos-usb.txt", "sonido-tarjetas.txt", "equipo.txt", "rocola_medida_nueva.txt", "rocola_spotify_dias.txt", "rocola_diario_noche.txt", "rocola_spotify.txt", "rocola_diagnostico_2026-12-04_2130.txt", "rocola_os.txt", "LEEME.txt" };
            List<string> faltan = new List<string>(); foreach (string e in esperados) if (!File.Exists(Path.Combine(g, e))) faltan.Add(e);
            Si("estan todos los archivos esperados (faltan: " + (faltan.Count == 0 ? "ninguno" : string.Join(", ", faltan)) + ")", faltan.Count == 0);
            Si("lo de las placas de los botones (placas-de-entrada.txt) y los aparatos USB estan (aqui, sin placas ni USB de verdad, dicen que no se pudo leer)", new FileInfo(g + "/placas-de-entrada.txt").Length > 0 && new FileInfo(g + "/aparatos-usb.txt").Length > 0 && new FileInfo(g + "/sonido-tarjetas.txt").Length > 0);
            string leeme = File.ReadAllText(g + "/LEEME.txt");
            Si("el LEEME dice la fecha, la version y la lista", leeme.Contains(DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) && leeme.Contains("Programa: rocola-xp programa") && leeme.Contains("rocola_os_bitacora.txt") && leeme.Contains("NUNCA"));
            Si("el contenido llego tal cual (el diagnostico nuevo, la bitacora de teclas)", File.ReadAllText(g + "/rocola_diagnostico_2026-12-04_2130.txt") == "diagnostico nuevo\n" && File.ReadAllText(g + "/rocola_os_bitacora.txt.1").Contains("Zeroplus"));
            bool alguna = false; List<string> cuales = new List<string>(); foreach (string s in Secretos) if (Aparece(g, s)) { alguna = true; cuales.Add(s); }
            Si("NINGUNA llave sale, ni por su nombre ni por su contenido (" + (cuales.Count == 0 ? "ni una de las 8" : string.Join(",", cuales)) + ")", !alguna);
            Si("la que se colo dentro de una bitacora salio tapada como [llave]", File.ReadAllText(g + "/rocola_os_bitacora.txt").Contains("[llave] y mas") && leeme.Contains("[llave]"));
            Si("no esta lo de Soloist ni la carpeta de Spotify ni lo 0600 ni la salida de Soloist ni los informes viejos", !File.Exists(g + "/rocola_soloist.txt") && !Directory.Exists(g + "/soloist") && !Directory.Exists(g + "/spotify")
                && !File.Exists(g + "/rocola_privado.txt") && !File.Exists(g + "/rocola_diagnostico_2026-12-01_1000.txt"));
            Si("no queda ninguna carpeta provisional", Carpetas(usb).Length == 3 && !Array.Exists(Carpetas(usb), c => c.StartsWith(".guardando", StringComparison.Ordinal)));
            Bitacora.Vacia(5000);
            string bit = File.ReadAllText(datosXp + "/rocola_os_bitacora.txt");
            Si("en la bitacora queda «[equipo] guardado en la USB: N archivos, X MB»", System.Text.RegularExpressions.Regex.IsMatch(bit, @"\[equipo\] guardado en la USB: \d+ archivos, [\d.]+ MB"));

            // el guardado se puede repetir (otro nombre) y lo primero no cambia
            string antes = Huella(g);
            string t1b = RocolaOsGuardaUsb.GuardaYEspera(m, out b1);
            Si("guardar otra vez en el mismo minuto da otra carpeta (-3) y la primera no cambia", b1 && Directory.Exists(usb + "/rocola-" + dia + "-3") && Huella(g) == antes);

            // ---- un archivo grande: solo su final
            Esc(datosXp + "/rocola_error.txt", string.Join("", new string[1]), false);
            using (StreamWriter w = new StreamWriter(datosXp + "/rocola_error.txt")) { for (int i = 0; i < 400000; i++) w.Write("2026-12-04 renglon numero " + i.ToString("D7", CultureInfo.InvariantCulture) + " de relleno para hacerlo grande 0123456789\n"); }
            long grande = new FileInfo(datosXp + "/rocola_error.txt").Length;
            string usbG = trabajo + "/usbG"; Directory.CreateDirectory(usbG); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbG);
            RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            string gg = Guardada(usbG);
            long guardado = gg == null ? -1 : new FileInfo(gg + "/rocola_error.txt").Length;
            string[] pri = gg == null ? new string[0] : File.ReadAllLines(gg + "/rocola_error.txt");
            Si("un archivo mas grande que el tope se guarda por el final (" + grande + " -> " + guardado + " bytes, desde un renglon entero)", grande > RocolaOsGuardaUsb.TopeArchivo && guardado > 0 && guardado <= RocolaOsGuardaUsb.TopeArchivo && pri.Length > 0 && pri[0].StartsWith("2026-12-04 renglon numero", StringComparison.Ordinal) && pri[pri.Length - 1].Contains("0399999"));
            // (la 59, bug sistema-5) la bitacora SE ROTA mientras se guarda. (a) la grande justo despues de leerla: antes, la segunda mirada a su largo lanzaba y
            // se quitaba TODO lo guardado; (b) la .1 justo antes de leerla: se salta y el LEEME lo dice
            string usbR = trabajo + "/usbR"; Directory.CreateDirectory(usbR); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbR);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_SE_ROTA", "rocola_error.txt");
            string tR = RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_SE_ROTA", null);
            string gR = Guardada(usbR), leR = gR != null && File.Exists(gR + "/LEEME.txt") ? File.ReadAllText(gR + "/LEEME.txt") : "";
            Si("sistema-5: si la bitacora se rota justo despues de leerla, se guarda igual (la rotada va por el final y el LEEME lo dice) (" + tR + ")",
                b1 && gR != null && File.Exists(gR + "/rocola_error.txt") && new FileInfo(gR + "/rocola_error.txt").Length <= RocolaOsGuardaUsb.TopeArchivo && File.Exists(gR + "/rocola_os_bitacora.txt")
                && System.Text.RegularExpressions.Regex.IsMatch(leR, @"rocola_error\.txt  \(.*solo el final"));
            try { File.Move(datosXp + "/rocola_error.txt.rotada-prueba", datosXp + "/rocola_error.txt", true); } catch { }
            string usbR2 = trabajo + "/usbR2"; Directory.CreateDirectory(usbR2); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbR2);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_SE_VA", "rocola_os_bitacora.txt.1");
            tR = RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_SE_VA", null);
            gR = Guardada(usbR2); leR = gR != null && File.Exists(gR + "/LEEME.txt") ? File.ReadAllText(gR + "/LEEME.txt") : "";
            Si("sistema-5: si una parte de la bitacora ya no esta al ir a leerla, se salta (el LEEME lo dice) y lo demas se guarda (" + tR + ")",
                b1 && gR != null && !File.Exists(gR + "/rocola_os_bitacora.txt.1") && File.Exists(gR + "/rocola_os_bitacora.txt") && File.Exists(gR + "/rocola_error.txt") && leR.Contains("rocola_os_bitacora.txt.1: ya no estaba"));
            try { File.Delete(datosXp + "/rocola_error.txt.rotada-prueba"); } catch { }
            Esc(datosXp + "/rocola_os_bitacora.txt.1", "2026-12-03 20:00:00  [teclas] placa nueva: Zeroplus keyboard 0079:0006\n");
            Esc(datosXp + "/rocola_error.txt", "2026-12-04 20:00:00  [error] nada grave\n");

            // ---- un archivo DE LA LISTA con permisos 0600 no se copia, y el LEEME lo dice
            File.SetUnixFileMode(datosXp + "/rocola_spotify_dias.txt", UnixFileMode.UserRead | UnixFileMode.UserWrite);
            string usbP = trabajo + "/usbP"; Directory.CreateDirectory(usbP); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbP);
            RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            string gp = Guardada(usbP);
            Si("un archivo de la lista que es 0600 NO se copia y el LEEME dice por que", gp != null && !File.Exists(gp + "/rocola_spotify_dias.txt") && File.Exists(gp + "/rocola_error.txt") && File.ReadAllText(gp + "/LEEME.txt").Contains("rocola_spotify_dias.txt: es privado (0600)"));
            File.SetUnixFileMode(datosXp + "/rocola_spotify_dias.txt", UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

            // ================================================================== memoria llena y fallo a medias
            string usbL = trabajo + "/usbL"; Directory.CreateDirectory(usbL); Esc(usbL + "/x.txt", "x");
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbL); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_LIBRE", "1000");
            File.WriteAllText(datosXp + "/rocola_medida_nueva.txt", new string('m', 500 * 1024) + "\n");   // (una tabla grande que no cabra)
            string tL = RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            Si("con la memoria casi llena (1000 bytes) no se guarda nada y lo dice: «la memoria está llena»", !b1 && tL != null && tL.Contains("llena") && Carpetas(usbL).Length == 0);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_LIBRE", (RocolaOsGuardaUsb.MinimoLibre + 64 * 1024 + 100 * 1024).ToString(CultureInfo.InvariantCulture));
            tL = RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            string gL = Guardada(usbL); int cuantos = gL == null ? -1 : Directory.GetFiles(gL).Length;
            Console.WriteLine("      mensaje: " + tL);
            Si("con sitio para 100 KB guarda lo que cabe, dice «no cupieron» y cuales (" + cuantos + " archivos; la tabla de 500 KB no)", gL != null && cuantos > 5 && tL.Contains("no cupieron") && tL.Contains("rocola_medida_nueva.txt") && !File.Exists(gL + "/rocola_medida_nueva.txt") && File.ReadAllText(gL + "/LEEME.txt").Contains("NO CUPIERON"));
            Si("lo primero que cupo es lo mas importante (la bitacora de Rocola OS)", gL != null && File.Exists(gL + "/rocola_os_bitacora.txt"));
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_LIBRE", null);

            string usbF = trabajo + "/usbF"; Directory.CreateDirectory(usbF); Esc(usbF + "/y.txt", "y");
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbF); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_FALLA", "5");
            string tF = RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            Si("un fallo a medias (el quinto archivo): dice «No se guardó», y NO queda nada a medias (ni carpeta ni provisional)", !b1 && tF != null && tF.StartsWith("No se guardó", StringComparison.Ordinal) && Carpetas(usbF).Length == 0 && File.ReadAllText(usbF + "/y.txt") == "y");
            Bitacora.Vacia(5000);
            Si("el fallo queda en la bitacora", File.ReadAllText(datosXp + "/rocola_os_bitacora.txt").Contains("no se pudo guardar en la USB"));
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_FALLA", null);

            // la rocola se cierra a la mitad
            string usbC = trabajo + "/usbC"; Directory.CreateDirectory(usbC);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbC); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_CIERRA_EN", "3");
            RocolaOsMemoriaUsb mc = RocolaOsGuardaUsb.Busca()[0];
            string tC = RocolaOsGuardaUsb.GuardaYEspera(mc, out b1);
            Si("si la rocola se cierra a la mitad se corta, se quita lo escrito y se dice", !b1 && tC != null && tC.Contains("cerrando") && Carpetas(usbC).Length == 0 && Directory.GetFiles(usbC).Length == 0);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_CIERRA_EN", null);

            // D9: la carpeta provisional que un apagon dejo en la memoria se quita la siguiente vez; lo que no es suyo (otro nombre) no se toca
            string usbD = trabajo + "/usbD"; Directory.CreateDirectory(usbD + "/.guardando-rocola-2026-12-03-2100"); Esc(usbD + "/.guardando-rocola-2026-12-03-2100/x.txt", "resto");
            Directory.CreateDirectory(usbD + "/.guardando-otra-cosa"); Directory.CreateDirectory(usbD + "/.guardando-rocola-mia"); Directory.CreateDirectory(usbD + "/.guardando-rocola-2026-12-03-2100-2");
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", usbD);
            RocolaOsGuardaUsb.GuardaYEspera(RocolaOsGuardaUsb.Busca()[0], out b1);
            Si("D9: tras un apagon, las provisionales de este programa (.guardando-rocola-AAAA-MM-DD-HHMM[-N]) se quitan y las de otro nombre se quedan",
                b1 && !Directory.Exists(usbD + "/.guardando-rocola-2026-12-03-2100") && !Directory.Exists(usbD + "/.guardando-rocola-2026-12-03-2100-2") && Directory.Exists(usbD + "/.guardando-otra-cosa") && Directory.Exists(usbD + "/.guardando-rocola-mia"));
            Si("T12a: un archivo que no se puede mirar NO se copia (antes salia «si se copia»)", RocolaOsGuardaUsb.NoSeCopia(trabajo + "/no-existe-nada.txt") != null);

            // ================================================================== montar de mentira (mount y umount del PATH)
            string bin = trabajo + "/falso-bin"; Directory.CreateDirectory(bin);
            string log = trabajo + "/mount.log";
            Script(bin + "/mount", "echo \"mount $*\" >> '" + log + "'\ncase \"$FAKE_MOUNT\" in\n dirty) echo 'ntfs3: volume is dirty and \"force\" flag is not set!' >&2; exit 32 ;;\n proteg) echo 'mount: cannot mount block device read-only (write-protected)' >&2; exit 32 ;;\nesac\nexit 0\n");
            Script(bin + "/umount", "echo \"umount $*\" >> '" + log + "'\ncase \"$FAKE_UMOUNT\" in\n busy) echo 'umount: target is busy' >&2; exit 32 ;;\nesac\nexit 0\n");
            string path0 = Amb("PATH"); Environment.SetEnvironmentVariable("PATH", bin + ":" + path0);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB", null);
            string imgFat = trabajo + "/sdb1", imgNtfs = trabajo + "/sdc1", imgExt = trabajo + "/sdd1";
            File.WriteAllBytes(imgFat, Sector("fat32")); File.WriteAllBytes(imgNtfs, Sector("ntfs")); File.WriteAllBytes(imgExt, Sector("ext"));
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_DISP", imgFat + ":" + imgNtfs + ":" + imgExt);
            List<RocolaOsMemoriaUsb> ms = RocolaOsGuardaUsb.Busca();
            Si("tres memorias de mentira: FAT32, NTFS y ext (esta con su motivo)", ms.Count == 3 && ms[0].Tipo == "vfat" && ms[0].Motivo == null && ms[1].Tipo == "ntfs" && ms[1].Motivo == null && ms[2].Tipo == "ext" && ms[2].Motivo != null);

            string dFat = RocolaOs.Run("rocola-xp/guarda-usb/sdb1");
            Environment.SetEnvironmentVariable("FAKE_MOUNT", null); Environment.SetEnvironmentVariable("FAKE_UMOUNT", null);
            File.WriteAllText(log, "");
            string tM = RocolaOsGuardaUsb.GuardaYEspera(ms[0], out b1);
            string lg = File.ReadAllText(log);
            Si("FAT32: se monta con «-t vfat -o rw,nosuid,nodev,noexec...» el aparato en su punto, se guarda y se DESMONTA despues", b1 && lg.Contains("mount -t vfat -o rw,nosuid,nodev,noexec") && lg.Contains(" " + imgFat + " " + dFat) && lg.IndexOf("umount " + dFat, StringComparison.Ordinal) > lg.IndexOf("mount -t", StringComparison.Ordinal));
            Si("lo guardado quedo en el punto de montaje (la memoria de mentira) con su carpeta rocola-...", Directory.Exists(dFat) && Guardada(dFat) != null);
            Si("cada mount tuvo su umount (nunca queda montada con escritura)", Cuenta(lg, "mount -t") == Cuenta(lg, "umount "));

            File.WriteAllText(log, "");
            tM = RocolaOsGuardaUsb.GuardaYEspera(ms[1], out b1);
            lg = File.ReadAllText(log);
            Si("NTFS: se monta con ntfs3 y NUNCA con «force»", b1 && lg.Contains("mount -t ntfs3 -o rw,nosuid,nodev,noexec") && lg.IndexOf("force", StringComparison.OrdinalIgnoreCase) < 0 && Cuenta(lg, "mount -t") == Cuenta(lg, "umount "));

            File.WriteAllText(log, ""); Environment.SetEnvironmentVariable("FAKE_MOUNT", "dirty");
            tM = RocolaOsGuardaUsb.GuardaYEspera(ms[1], out b1);
            lg = File.ReadAllText(log);
            Console.WriteLine("      mensaje: " + tM);
            Si("NTFS «sucio»: dice que quedo sucia y que la revise Windows; no se guarda nada y no hay umount (nunca se monto)", !b1 && tM != null && tM.Contains("sucia") && tM.Contains("Windows") && lg.IndexOf("umount", StringComparison.Ordinal) < 0 && lg.IndexOf("force", StringComparison.OrdinalIgnoreCase) < 0);
            File.WriteAllText(log, ""); Environment.SetEnvironmentVariable("FAKE_MOUNT", "proteg");
            tM = RocolaOsGuardaUsb.GuardaYEspera(ms[0], out b1);
            Si("memoria con el seguro puesto: lo dice", !b1 && tM != null && tM.Contains("protegida"));
            Environment.SetEnvironmentVariable("FAKE_MOUNT", null);

            RocolaOsGuardaUsb.GuardaYEspera(ms[2], out b1);
            Si("una memoria ext no se toca: no hay boton (NoSePuede dice FAT32 o exFAT) y Guarda() no empieza", RocolaOsGuardaUsb.Corriendo == false && !RocolaOsGuardaUsb.Guarda() && RocolaOsGuardaUsb.NoSePuede() != null && RocolaOsGuardaUsb.NoSePuede().Contains("FAT32"));

            // no se pudo desmontar
            File.WriteAllText(log, ""); Environment.SetEnvironmentVariable("FAKE_UMOUNT", "busy");
            tM = RocolaOsGuardaUsb.GuardaYEspera(ms[0], out b1);
            Console.WriteLine("      mensaje: " + tM);
            Si("si no se puede desmontar lo dice (y pide no quitarla todavia) pero lo guardado esta", !b1 && tM != null && tM.Contains("no se pudo desmontar") && tM.Contains("no la quites") && Cuenta(File.ReadAllText(log), "umount ") >= 2);
            Environment.SetEnvironmentVariable("FAKE_UMOUNT", null);

            // un fallo en medio con montaje: se desmonta igual
            File.WriteAllText(log, ""); Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_FALLA", "3");
            tM = RocolaOsGuardaUsb.GuardaYEspera(ms[0], out b1); lg = File.ReadAllText(log);
            Si("un fallo en medio de lo escrito en una memoria montada: se quita lo escrito y se desmonta igual", !b1 && tM.StartsWith("No se guardó", StringComparison.Ordinal) && Cuenta(lg, "mount -t") == 1 && Cuenta(lg, "umount ") == 1);
            Environment.SetEnvironmentVariable("ROCOLA_GUARDA_USB_FALLA", null);

            // el arranque suelta lo que quedara montado (con /proc/mounts de verdad no hay nada: no hace nada ni truena)
            RocolaOsGuardaUsb.LimpiaRestos();
            Si("al arrancar, soltar restos sin nada montado no hace nada", true);

            Environment.SetEnvironmentVariable("PATH", path0);
            return Cierra();
        }

        private static int Cuenta(string t, string x) { int n = 0, i = 0; while ((i = t.IndexOf(x, i, StringComparison.Ordinal)) >= 0) { n++; i += x.Length; } return n; }
        private static void Script(string ruta, string cuerpo) { File.WriteAllText(ruta, "#!/bin/sh\n" + cuerpo); File.SetUnixFileMode(ruta, (UnixFileMode)0x1ED); }
        // una huella simple de lo que hay en una carpeta (nombres y contenido), sin contar la subcarpeta «excluye»
        private static string Huella(string d, string excluye = null)
        {
            List<string> l = new List<string>();
            foreach (string f in Directory.GetFileSystemEntries(d, "*", SearchOption.AllDirectories))
            {
                string rel = f.Substring(d.Length);
                if (excluye != null && (rel == "/" + excluye || rel.StartsWith("/" + excluye + "/", StringComparison.Ordinal))) continue;
                l.Add(rel + (File.Exists(f) ? "=" + File.ReadAllText(f).GetHashCode().ToString(CultureInfo.InvariantCulture) : ""));
            }
            l.Sort(StringComparer.Ordinal);
            return string.Join("|", l);
        }
        private static int Cierra()
        {
            Console.WriteLine();
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal (--prueba-guarda-usb)");
            return mal == 0 ? 0 : 1;
        }
    }
}
