// `rocola-xp --prueba-disco-errores` (la 55, B25, 15-12-2026; RocolaOs.DiscoErrores.cs y Plataforma/TeclasBitacora.cs): los errores del disco.
// Que reconozca los renglones del nucleo que si son errores del disco (del bloque, «Buffer I/O error», del controlador ata, de ntfs3 y de EXT4 con
// prioridad de error) y no los que no (montajes, avisos, los renglones de detalle, USB); que solo cuenten los discos propios (una memoria USB no);
// el archivo de prueba (ROCOLA_KMSG_ARCHIVO) en lugar de /dev/kmsg, con lo que se le agrega despues; que lo de antes de abrir la rocola cuente
// para el disco pero no salga como renglon de USB; la bitacora como mucho un renglon por minuto; la cuenta por dia (cambia a las 8 de la manana);
// el aviso del telefono (lectura, escritura, se quita a las 24 h) y el renglon de Ctrl+F3 -> Equipo -> Estado. No necesita /dev/kmsg ni discos
// de verdad (ROCOLA_KMSG_DISCOS dice cuales son los propios).
// (ARR55) Los renglones de ntfs3 y EXT4 (lo que deja un apagon) van aparte: no cuentan para el aviso rojo, ni para Equipo, ni para rocola-vivo.txt;
// el «al abrir» no se repite en cada reapertura de la rocola (la marca va en una carpeta de prueba, no en /run).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsDiscoErroresPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-disco-errores", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-disco-errores-" + Guid.NewGuid().ToString("N"));
            string antes = Environment.GetEnvironmentVariable("ROCOLA_KMSG_DISCOS");
            Action<string> salidaAntes = TeclasBitacora.Salida;
            try
            {
                Directory.CreateDirectory(dir);
                Environment.SetEnvironmentVariable("ROCOLA_KMSG_DISCOS", "sda,sda1,loop0,ata1");
                RocolaOsDiscoErrores.MarcaDichos = Path.Combine(dir, "dichos");
                RocolaOsDiscoErrores.Reinicia();
                Clasifica();
                Archivo(dir);
                Viejos();
                Bitacora();
                Aviso();
                Apagon();
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally
            {
                TeclasBitacora.Salida = salidaAntes; TeclasBitacora.PonReloj(null);
                Environment.SetEnvironmentVariable("ROCOLA_KMSG_DISCOS", antes); RocolaOsDiscoErrores.Reinicia(); RocolaOsDiscoErrores.MarcaDichos = null;
                try { Directory.Delete(dir, true); } catch { }
            }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static string C(string reg, out bool esc) { string m; long us; return RocolaOsDiscoErrores.Clasifica(reg, out esc, out m, out us); }

        // ---------------------------------------------------------------- que es un error del disco
        private static void Clasifica()
        {
            Console.WriteLine("== que renglones del nucleo son errores del disco");
            bool e;
            Si("«I/O error, dev sda, ... (READ)» (nucleo 6.12): sda, al leer", C("3,1200,812345678,-;I/O error, dev sda, sector 123456 op 0x0:(READ) flags 0x80700 phys_seg 1 prio class 2\n", out e) == "sda" && !e);
            Si("«... (WRITE)»: al escribir", C("3,1201,812345679,-;I/O error, dev sda, sector 9 op 0x1:(WRITE) flags 0x800 phys_seg 1 prio class 2\n", out e) == "sda" && e);
            Si("«critical medium error, dev sda»", C("3,1202,1,-;critical medium error, dev sda, sector 77 op 0x0:(READ) flags 0x0 phys_seg 1 prio class 0\n", out e) == "sda");
            Si("«blk_update_request: I/O error, dev sda» (nucleos viejos)", C("3,1203,1,-;blk_update_request: I/O error, dev sda, sector 2048\n", out e) == "sda");
            Si("«Buffer I/O error on dev sda1, ..., async page read»", C("3,1204,1,-;Buffer I/O error on dev sda1, logical block 0, async page read\n", out e) == "sda1" && !e);
            Si("«Buffer I/O error ..., lost async page write»: al escribir", C("3,1205,1,-;Buffer I/O error on dev loop0, logical block 5, lost async page write\n", out e) == "loop0" && e);
            Si("«ata1.00: exception Emask ...»: el controlador ata1", C("3,1206,1,-;ata1.00: exception Emask 0x0 SAct 0x0 SErr 0x0 action 0x0\n", out e) == "ata1");
            Si("sus renglones de detalle («failed command», «status») no cuentan otra vez",
                C("3,1207,1,-;ata1.00: failed command: READ DMA EXT\n", out e) == null && C("3,1208,1,-;ata1.00: status: { DRDY ERR }\n", out e) == null && C("6,1209,1,-;ata1: SATA link up 3.0 Gbps\n", out e) == null);
            Si("«ntfs3(sda1): ...» con prioridad de error", C("3,1210,1,-;ntfs3(sda1): failed to read volume at offset 0x1000\n", out e) == "sda1");
            Si("«ntfs3: sda1: ...» con prioridad de error", C("3,1211,1,-;ntfs3: sda1: ino=5, \"$MFT\" mft corrupted\n", out e) == "sda1");
            Si("un aviso de ntfs3 (prioridad 4) no cuenta", C("4,1212,1,-;ntfs3(sda1): volume is dirty and \"force\" flag is not set!\n", out e) == null);
            Si("«EXT4-fs error (device loop0): ...» (prioridad 2)", C("2,1213,1,-;EXT4-fs error (device loop0): ext4_find_entry:1455: inode #2: comm rocola-xp: reading directory lblock 0\n", out e) == "loop0");
            Si("«EXT4-fs (loop0): I/O error while writing superblock»", C("3,1214,1,-;EXT4-fs (loop0): I/O error while writing superblock\n", out e) == "loop0" && e);
            Si("«EXT4-fs (loop0): mounted filesystem» no cuenta", C("6,1215,1,-;EXT4-fs (loop0): mounted filesystem 1234 r/w with ordered data mode. Quota mode: none.\n", out e) == null);
            Si("lo de USB no es del disco", C("6,1216,1,-;usb 1-2: reset low-speed USB device number 4 using ohci-pci\n", out e) == null);
            Si("un renglon de datos o vacio no cuenta", C(" SUBSYSTEM=block", out e) == null && C("", out e) == null && C("3,1217,1,-;\n", out e) == null);
            Si("un renglon sin cabecera (archivo de prueba) tambien se reconoce", C("I/O error, dev sda, sector 1 op 0x0:(READ)", out e) == "sda");
            string m; long us; RocolaOsDiscoErrores.Clasifica("3,1218,812345678,-;I/O error, dev sda, sector 1\n SUBSYSTEM=block\n DEVICE=b8:0\n", out e, out m, out us);
            Si("de la cabecera saca la hora del nucleo y el mensaje sin los datos (" + us + ", «" + m + "»)", us == 812345678 && m == "I/O error, dev sda, sector 1");
            Si("los discos propios de la prueba (" + RocolaOsDiscoErrores.Discos + ")", RocolaOsDiscoErrores.Propio("sda") && RocolaOsDiscoErrores.Propio("ata1") && !RocolaOsDiscoErrores.Propio("sdb") && !RocolaOsDiscoErrores.Propio("ata2"));
        }

        // ---------------------------------------------------------------- el archivo en lugar de /dev/kmsg
        private static void Archivo(string dir)
        {
            Console.WriteLine("== el archivo de prueba (ROCOLA_KMSG_ARCHIVO) en lugar de /dev/kmsg");
            RocolaOsDiscoErrores.Reinicia();
            List<string> sal = new List<string>(); TeclasBitacora.Salida = delegate (string l) { sal.Add(l); };
            string ruta = Path.Combine(dir, "kmsg.txt");
            File.WriteAllText(ruta, "3,1,100,-;I/O error, dev sda, sector 1 op 0x0:(READ)\n"
                + "3,2,101,-;I/O error, dev sdb, sector 1 op 0x0:(READ)\n"                 // una memoria USB: no cuenta
                + "6,3,102,-;usb 1-2: USB disconnect, device number 4\n"                   // USB: a la bitacora de las teclas
                + "3,4,103,-;Buffer I/O error on dev sda1, logical block 0, async page read\n"
                + "3,5,104,-;ata1.00: exception Emask 0x0 SAct 0x0 SErr 0x0 action 0x0\n"
                + "3,6,105,-;ata2.00: exception Emask 0x0 SAct 0x0 SErr 0x0 action 0x0\n"  // otro controlador: no
                + "3,7,106,-;I/O error, dev sda, sec");                                     // a medias: aun no
            long pos = TeclasBitacora.LeeArchivoDesde(ruta, 0);
            Si("cuenta los tres del disco propio y no los de la memoria USB ni los del otro controlador (" + RocolaOsDiscoErrores.Total + ")", RocolaOsDiscoErrores.Total == 3);
            Si("el renglon de USB va a la bitacora de las teclas como siempre", sal.Exists(x => x.Contains("USB disconnect")));
            Si("el renglon a medias espera", pos > 0 && pos < new FileInfo(ruta).Length);
            File.AppendAllText(ruta, "tor 1 op 0x0:(READ)\nEXT4-fs error (device loop0): ext4_find_entry:1455: reading directory lblock 0\n");
            pos = TeclasBitacora.LeeArchivoDesde(ruta, pos);
            Si("lo que se le agrega despues tambien se lee; el de EXT4 va aparte (" + RocolaOsDiscoErrores.Total + " y " + RocolaOsDiscoErrores.FsTotal + ")", RocolaOsDiscoErrores.Total == 4 && RocolaOsDiscoErrores.FsTotal == 1 && pos == new FileInfo(ruta).Length);
            Si("leer otra vez sin nada nuevo no cuenta nada", TeclasBitacora.LeeArchivoDesde(ruta, pos) == pos && RocolaOsDiscoErrores.Total == 4 && RocolaOsDiscoErrores.FsTotal == 1);
        }

        // ---------------------------------------------------------------- lo de antes de abrir la rocola
        private static void Viejos()
        {
            Console.WriteLine("== lo de antes de abrir la rocola (el lector ya no salta al final de /dev/kmsg)");
            RocolaOsDiscoErrores.Reinicia();
            List<string> sal = new List<string>(); TeclasBitacora.Salida = delegate (string l) { sal.Add(l); };
            long desde = RocolaOsDiscoErrores.RelojNucleoUs();
            long atras = Math.Min(3600L * 1000000, desde / 2);   // hace una hora (o menos, si la computadora se prendio hace menos de dos)
            long hace = desde - atras;
            TeclasBitacora.UnRegistro("3,10," + hace + ",-;I/O error, dev sda, sector 1 op 0x0:(READ)\n", desde);
            TeclasBitacora.UnRegistro("6,11," + hace + ",-;usb 1-2: USB disconnect, device number 4\n", desde);
            Si("un error del disco de antes cuenta", RocolaOsDiscoErrores.Total == 1);
            Si("un renglon de USB de antes NO va a la bitacora (como antes: solo desde ahora)", sal.Count == 0);
            TeclasBitacora.UnRegistro("6,12," + (desde + 1000) + ",-;usb 1-2: USB disconnect, device number 5\n", desde);
            Si("uno de USB de despues si va", sal.Exists(x => x.Contains("device number 5")));
            List<string> r = RocolaOsDiscoErrores.Renglones(Environment.TickCount64);
            Si("la bitacora dice los de antes de abrir en un renglon («al abrir: 1 ...») (" + string.Join(" | ", r) + ")", r.Count == 1 && r[0].StartsWith("al abrir: 1 error del disco", StringComparison.Ordinal));
            string[] av = RocolaOsDiscoErrores.AvisoDe(DateTime.Now, Environment.TickCount64);
            DateTime fue = DateTime.Now.AddTicks(-atras * 10);
            Si("y a que hora fue (hace " + (atras / 60000000) + " min: " + (av != null ? av[2] : "") + ")", av != null && (av[2].Contains(fue.ToString("HH:mm")) || av[2].Contains(fue.AddMinutes(-1).ToString("HH:mm"))));
            // (ARR55) la rocola se reabre en el mismo encendido: el nucleo le vuelve a dar el mismo error viejo
            RocolaOsDiscoErrores.Reinicia();
            TeclasBitacora.UnRegistro("3,10," + hace + ",-;I/O error, dev sda, sector 1 op 0x0:(READ)\n", desde);
            r = RocolaOsDiscoErrores.Renglones(Environment.TickCount64);
            Si("reabierta en el mismo encendido: el «al abrir» no se repite (" + string.Join(" | ", r) + ")", r.Count == 0 && RocolaOsDiscoErrores.Total == 1);
            Si("pero el aviso del telefono sigue (los errores de las ultimas 24 h)", RocolaOsDiscoErrores.AvisoDe(DateTime.Now, Environment.TickCount64) != null);
            // mientras estaba cerrada hubo otro: al reabrir dice los dos y cual faltaba
            RocolaOsDiscoErrores.Reinicia();
            TeclasBitacora.UnRegistro("3,10," + hace + ",-;I/O error, dev sda, sector 1 op 0x0:(READ)\n", desde);
            TeclasBitacora.UnRegistro("3,13," + (hace + 1000) + ",-;I/O error, dev sda, sector 2 op 0x0:(READ)\n", desde);
            r = RocolaOsDiscoErrores.Renglones(Environment.TickCount64);
            Si("uno nuevo mientras estaba cerrada: lo dice, y que el otro ya se habia dicho (" + string.Join(" | ", r) + ")", r.Count == 1 && r[0].StartsWith("al abrir: 2 errores del disco", StringComparison.Ordinal) && r[0].Contains("1 no se habia dicho") && r[0].Contains("los otros 1"));
            // un error de mientras estuvo abierta (dicho en su renglon) tampoco se repite al reabrir
            long ahoraMs = Environment.TickCount64;
            TeclasBitacora.UnRegistro("3,14," + (desde + 2000) + ",-;I/O error, dev sda, sector 3 op 0x0:(READ)\n", desde);
            r = RocolaOsDiscoErrores.Renglones(ahoraMs + 61000);
            RocolaOsDiscoErrores.Reinicia();
            foreach (string reg in new[] { "3,10," + hace, "3,13," + (hace + 1000), "3,14," + (desde + 2000) })
                TeclasBitacora.UnRegistro(reg + ",-;I/O error, dev sda, sector 9 op 0x0:(READ)\n", desde + 5000);
            List<string> r2 = RocolaOsDiscoErrores.Renglones(Environment.TickCount64);
            Si("uno dicho en su renglon mientras estaba abierta tampoco se repite al reabrir (" + string.Join(" | ", r) + " / " + string.Join(" | ", r2) + ")", r.Count == 1 && r[0].StartsWith("1 error del disco", StringComparison.Ordinal) && r2.Count == 0 && RocolaOsDiscoErrores.Total == 3);
        }

        // ---------------------------------------------------------------- (ARR55) lo que deja un apagon no es «el disco»
        private static void Apagon()
        {
            Console.WriteLine("== lo que deja un apagon (ntfs3, EXT4) no avisa «respalda tu musica»");
            RocolaOsDiscoErrores.Reinicia();
            long desde = RocolaOsDiscoErrores.RelojNucleoUs();
            TeclasBitacora.UnRegistro("3,20," + (desde + 10) + ",-;ntfs3(sda1): Mark volume as dirty due to NTFS errors\n", desde);
            TeclasBitacora.UnRegistro("3,21," + (desde + 20) + ",-;ntfs3: sda1: ino=5, \"$MFT\" mft corrupted\n", desde);
            TeclasBitacora.UnRegistro("2,22," + (desde + 30) + ",-;EXT4-fs error (device loop0): ext4_lookup:1855: inode #12: comm rocola-xp: deleted inode referenced: 77\n", desde);
            TeclasBitacora.UnRegistro("3,23," + (desde + 40) + ",-;EXT4-fs (loop0): I/O error while writing superblock\n", desde);
            Si("cuatro renglones de ntfs3/EXT4: no son errores del disco (" + RocolaOsDiscoErrores.Total + " y aparte " + RocolaOsDiscoErrores.FsTotal + ")", RocolaOsDiscoErrores.Total == 0 && RocolaOsDiscoErrores.FsTotal == 4);
            Si("sin aviso rojo en el telefono", RocolaOsDiscoErrores.AvisoDe(DateTime.Now, Environment.TickCount64) == null);
            StringBuilder sb = new StringBuilder(); RocolaOsDiscoErrores.Renglones(sb);
            Si("rocola-vivo.txt sigue en cero (" + sb.ToString().Trim() + ")", sb.ToString().StartsWith("disco_errores=hoy 0 total 0", StringComparison.Ordinal));
            List<string> r = RocolaOsDiscoErrores.Renglones(Environment.TickCount64 + 61000);
            Si("van a la bitacora en su propio renglon (" + string.Join(" | ", r) + ")", r.Count == 1 && r[0].StartsWith("4 renglones de un sistema de archivos", StringComparison.Ordinal) && r[0].Contains("superblock"));
            if (RocolaOs.Encendida(RocolaOsDiscoErrores.Nombre))
            {
                Form1.UnicaLuz l; string txt = Form1.RocolaOsPruebaEstadoDisco(out l, true);
                Si("y el renglon de Equipo no se pone rojo (" + txt + ")", l != Form1.UnicaLuz.Mal && !txt.Contains("errores de"));
            }
            TeclasBitacora.UnRegistro("3,24," + (desde + 50) + ",-;I/O error, dev sda, sector 5 op 0x0:(READ)\n", desde);
            Si("un error de E/S de verdad si avisa", RocolaOsDiscoErrores.Total == 1 && RocolaOsDiscoErrores.AvisoDe(DateTime.Now, Environment.TickCount64) != null);
        }

        // ---------------------------------------------------------------- la bitacora: como mucho uno por minuto; la cuenta por dia
        private static void Bitacora()
        {
            Console.WriteLine("== la bitacora y la cuenta por dia");
            RocolaOsDiscoErrores.Reinicia();
            DateTime t0 = new DateTime(2026, 12, 14, 22, 0, 0); long ms = 1000000;
            RocolaOsDiscoErrores.Cuenta(t0, ms, "sda", "I/O error, dev sda, sector 1 op 0x0:(READ)", false, false);
            List<string> r = RocolaOsDiscoErrores.Renglones(ms);
            Si("el primero: un renglon enseguida (" + string.Join(" | ", r) + ")", r.Count == 1 && r[0].StartsWith("1 error del disco", StringComparison.Ordinal) && r[0].Contains("sector 1"));
            for (int i = 1; i <= 50; i++) { RocolaOsDiscoErrores.Cuenta(t0.AddSeconds(i), ms + i * 1000, "sda", "I/O error, dev sda, sector " + (i + 1) + " op 0x0:(READ)", false, false); r.AddRange(RocolaOsDiscoErrores.Renglones(ms + i * 1000)); }
            Si("50 mas en 50 s: ningun renglon mas (uno por minuto)", r.Count == 1);
            r = RocolaOsDiscoErrores.Renglones(ms + 60000);
            Si("al minuto: uno con los 50 y el ultimo (" + string.Join(" | ", r) + ")", r.Count == 1 && r[0].StartsWith("50 errores del disco", StringComparison.Ordinal) && r[0].Contains("sector 51"));
            Si("sin errores nuevos, nada", RocolaOsDiscoErrores.Renglones(ms + 200000).Count == 0);
            RocolaOsDiscoErrores.Cuenta(t0.AddSeconds(201), ms + 201000, "sda", "I/O error, dev sda, sector 99 op 0x0:(READ)", false, false);
            r = RocolaOsDiscoErrores.Renglones(ms + 201000);
            RocolaOsDiscoErrores.Cuenta(t0.AddSeconds(202), ms + 202000, "sda", "I/O error, dev sda, sector 100 op 0x0:(READ)", false, false);
            List<string> r2 = RocolaOsDiscoErrores.Renglones(ms + 203000);
            List<string> rc = RocolaOsDiscoErrores.Renglones(ms + 204000, true);
            Si("al cerrar no espera el minuto: dice lo que quede (" + string.Join(" | ", rc) + ")", r.Count == 1 && r2.Count == 0 && rc.Count == 1 && rc[0].StartsWith("1 error del disco", StringComparison.Ordinal) && rc[0].Contains("sector 100"));
            Si("hoy van 53", RocolaOsDiscoErrores.Hoy(t0) == 53);
            RocolaOsDiscoErrores.Cuenta(new DateTime(2026, 12, 15, 7, 59, 0), ms + 300000, "sda", "x", false, false);
            RocolaOsDiscoErrores.Cuenta(new DateTime(2026, 12, 15, 8, 0, 0), ms + 400000, "sda", "y", false, false);
            Si("a las 7:59 sigue siendo el dia anterior y a las 8:00 ya es otro (54 y 1)", RocolaOsDiscoErrores.Hoy(t0) == 54 && RocolaOsDiscoErrores.Hoy(new DateTime(2026, 12, 15, 12, 0, 0)) == 1);
            StringBuilder sb = new StringBuilder(); RocolaOsDiscoErrores.Renglones(sb);
            Si("rocola-vivo.txt (" + sb.ToString().Trim() + ")", sb.ToString().StartsWith("disco_errores=hoy ", StringComparison.Ordinal) && sb.ToString().Contains(" total 55 ultimo 2026-12-15 08:00 sda\n"));
        }

        // ---------------------------------------------------------------- el aviso y el renglon de Equipo
        private static void Aviso()
        {
            Console.WriteLine("== el aviso del telefono y el renglon de Equipo");
            RocolaOsDiscoErrores.Reinicia();
            DateTime t0 = new DateTime(2026, 12, 14, 22, 14, 0); long ms = 5000000;
            Si("sin errores, sin aviso", RocolaOsDiscoErrores.AvisoDe(t0, ms) == null);
            UnicaLuzVacia();
            RocolaOsDiscoErrores.Cuenta(t0, ms, "sda", "Buffer I/O error on dev sda1, lost async page write", true, false);
            string[] av = RocolaOsDiscoErrores.AvisoDe(t0.AddMinutes(1), ms + 60000);
            Si("solo al escribir: «da errores de escritura» (" + (av != null ? av[1] : "") + ")", av != null && av[1] == "El disco de la música da errores de escritura: respalda tu música");
            RocolaOsDiscoErrores.Cuenta(t0.AddMinutes(2), ms + 120000, "sda", "I/O error, dev sda, sector 1 op 0x0:(READ)", false, false);
            av = RocolaOsDiscoErrores.AvisoDe(t0.AddMinutes(3), ms + 180000);
            Si("con uno al leer: el titulo que se pidio (" + (av != null ? av[1] : "") + ")", av != null && av[0] == "disco-errores" && av[1] == "El disco de la música da errores de lectura: respalda tu música");
            Si("dice cuantos hubo hoy y a que hora el ultimo (" + (av != null ? av[2] : "") + ")", av != null && av[2].StartsWith("Hoy hubo 2 errores; el último a las 22:16.", StringComparison.Ordinal) && av[2].Contains("computadora: 2."));
            Si("y que hacer", av != null && av[3].StartsWith("Qué hacer:", StringComparison.Ordinal) && av[3].Contains("copia tu música"));
            av = RocolaOsDiscoErrores.AvisoDe(t0.AddHours(14), ms + 120000 + 14L * 3600 * 1000);
            Si("al dia siguiente (otro dia del diario) sigue, con la fecha del ultimo (" + (av != null ? av[2] : "") + ")", av != null && av[2].StartsWith("Hoy no ha habido", StringComparison.Ordinal) && av[2].Contains("22:16 del 14-12"));
            Si("a las 24 h del ultimo se quita", RocolaOsDiscoErrores.AvisoDe(t0.AddHours(25), ms + 120000 + 24L * 3600 * 1000) == null);
            // el renglon de Equipo (con la funcion encendida: con ROCOLA_OS=1 lo esta de fabrica)
            if (RocolaOs.Encendida(RocolaOsDiscoErrores.Nombre))
            {
                RocolaOsDiscoErrores.Reinicia();
                RocolaOsDiscoErrores.Cuenta(DateTime.Now, Environment.TickCount64, "sda", "I/O error, dev sda, sector 1 op 0x0:(READ)", false, false);
                Form1.UnicaLuz l; string txt = Form1.RocolaOsPruebaEstadoDisco(out l, true);
                Si("Ctrl+F3 -> Equipo -> Estado: el renglon del disco en rojo con los errores (" + txt + ")", l == Form1.UnicaLuz.Mal && txt.StartsWith("El disco de la música da errores de lectura", StringComparison.Ordinal) && txt.Contains("Hoy hubo 1 error"));
                string[] tel = RocolaOsDiscoErrores.Aviso();
                Si("y el aviso del telefono", tel != null && tel[0] == "disco-errores");
            }
            else Si("Equipo: la funcion «disco-errores» esta encendida con ROCOLA_OS=1 (corre la orden con ROCOLA_OS=1)", false);
        }
        private static void UnicaLuzVacia()
        {
            if (!RocolaOs.Encendida(RocolaOsDiscoErrores.Nombre)) return;
            Form1.UnicaLuz l; string txt = Form1.RocolaOsPruebaEstadoDisco(out l, true);
            Si("sin errores, el renglon de Equipo es el de siempre (" + txt + ")", !txt.Contains("errores") && l != Form1.UnicaLuz.Mal || File.Exists(RocolaOs.Run("rocola-disco-revisar")));
        }
    }
}
