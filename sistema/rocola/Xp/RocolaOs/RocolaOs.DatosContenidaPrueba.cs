// `rocola-xp --prueba-datos-contenida` (la 48.1; RocolaOs.DatosContenida.cs, Nativo/DatosGrandes.cs): LO GRANDE, CONTENIDO, con carpetas falsas. Hay que correrla con
// ROCOLA_OS=1, ROCOLA_DATOS=<carpeta de datos de prueba>, ROCOLA_RUN=<carpeta de /run de prueba> y sin ROCOLA_IA_DATOS (Pruebas/RocolaOs/datos-contenida/
// prueba.sh lo arma). Mira: cuando Contenida es verdad y cuando no; que el respaldo deja UNO (y tres si no esta contenida) y no respalda sin sitio; que las miniaturas y las previas no
// se escriben (ni se crea la carpeta, ni se toca a traves del enlace simbolico del dueno); y los dos
// avisos de Estado. (El catalogo y sus portadas corren en hilos de fondo, que no arrancan dentro de una orden: los mira Pruebas/RocolaOs/datos-contenida/prueba.sh con la rocola entera.)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsDatosContenidaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-datos-contenida", Corre); RocolaOsOrdenes.Si("--prueba-datos-llena-hijo", Hijo); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
                        Si("Rocola OS encendido (ROCOLA_OS=1)", RocolaOs.Activo);
            string datos = Form1.CarpetaDatos, run = RocolaOs.Run("x"); run = Path.GetDirectoryName(run);
            Console.WriteLine("datos=" + datos + " run=" + run);
            string marca = Path.Combine(run, "rocola-disco-revisar");
            Directory.CreateDirectory(run);
            try { Contenida(datos, run, marca); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            try { DatosLlena(run); }
            catch (Exception ex) { Si("la carpeta de datos que no deja escribir: sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Decide() { DatosGrandes.ReiniciaContenida(); }

        private static void Contenida(string datos, string run, string marca)
        {
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_CHICOS_MB", "1");
            Environment.SetEnvironmentVariable("ROCOLA_RESPALDO_MARGEN_MB", "0");   // (el margen de verdad es de 64 MB: esta maquina de pruebas puede andar justa de disco)
            File.Delete(marca); Decide();
            // ---- 1. cuando es verdad y cuando no
            Si("sin la marca y con la carpeta de datos grande: Contenida es falsa", !DatosGrandes.Contenida);
            Si("  y ContieneA(datos/x) es falsa", !DatosGrandes.ContieneA(Path.Combine(datos, "x")));
            File.WriteAllText(marca, "/dev/sda1\n"); Decide();
            Si("con la marca de «sin revisar»: Contenida es verdadera (" + DatosGrandes.ContenidaMotivo + ")", DatosGrandes.Contenida && DatosGrandes.ContenidaMotivo.Contains("sin revisar"));
            Si("  ContieneA(datos/respaldo) verdadera", DatosGrandes.ContieneA(Path.Combine(datos, "respaldo")));
            Si("  ContieneA(otro disco) falsa", !DatosGrandes.ContieneA(Path.Combine(Path.GetTempPath(), "otro-disco-xyz", "respaldo")));
            File.Delete(marca); Decide();
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_CHICOS_MB", "999999999"); Decide();
            Si("sin la marca pero con la carpeta de datos de menos de 1 GiB: Contenida es verdadera (" + DatosGrandes.ContenidaMotivo + ")", DatosGrandes.Contenida);
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_CHICOS_MB", "1"); Decide();
            Si("de vuelta a datos grandes y sin marca: falsa otra vez", !DatosGrandes.Contenida);

            // ---- 2. el respaldo: uno solo
            string resp = Path.Combine(datos, "respaldo");
            string origen = Path.Combine(datos, "rocola_prueba_tabla.txt");
            File.WriteAllText(origen, new string('x', 200000));
            Form1.RocolaOsPruebaRespaldo(resp, origen, true);   // (arma tres copias viejas)
            Form1.RocolaOsPruebaRespaldo(resp, origen, false);
            File.WriteAllText(marca, "/dev/sda1\n"); Decide();
            int antes = CuentaCopias(resp);
            Si("tres copias viejas armadas (" + antes + ")", antes == 3);
            string r1 = Form1.RocolaOsPruebaRespaldo(resp, origen, false);
            int despues = CuentaCopias(resp);
            Si("con lo grande contenido, tras un respaldo nuevo queda UNA sola copia (" + despues + ") y no sobra nada a medias (" + r1 + ")", despues == 1 && r1 == "ok" && SinPendientes(resp));
            Environment.SetEnvironmentVariable("ROCOLA_RESPALDO_MARGEN_MB", "999999999");
            string r2 = Form1.RocolaOsPruebaRespaldo(resp, origen, false);
            Si("sin sitio (margen enorme) ese dia no se respalda y la copia que habia se queda (" + r2 + ", " + CuentaCopias(resp) + ")", r2 == "sinsitio" && CuentaCopias(resp) == 1);
            string bit = ""; Bitacora.Vacia(3000);
            try { bit = File.ReadAllText(Path.Combine(datos, RocolaOs.ArchivoBitacora)); } catch { }
            Si("la bitacora lo apunta una vez", CuentaTexto(bit, "sin sitio para el respaldo") == 1);
            Form1.RocolaOsPruebaRespaldo(resp, origen, false); Bitacora.Vacia(3000);
            try { bit = File.ReadAllText(Path.Combine(datos, RocolaOs.ArchivoBitacora)); } catch { }
            Si("  y no otra vez al repetirse", CuentaTexto(bit, "sin sitio para el respaldo") == 1);
            Environment.SetEnvironmentVariable("ROCOLA_RESPALDO_MARGEN_MB", "0");
            File.Delete(marca); Decide();
            Form1.RocolaOsPruebaRespaldo(resp, origen, false); Form1.RocolaOsPruebaRespaldo(resp, origen, false);
            Si("sin lo grande contenido se guardan tres copias como XP (" + CuentaCopias(resp) + ")", CuentaCopias(resp) == 3);
            File.WriteAllText(marca, "/dev/sda1\n"); Decide();
            Form1.RocolaOsPruebaTemporalViejo(resp);
            Si("un temporal viejo que dejo un corte se barre", !Directory.Exists(Path.Combine(resp, ".rocola_backup_pending_viejo")));

            // ---- 3. las miniaturas: ni se escriben, ni se crea la carpeta, ni se toca el enlace del dueno
            string ntfs = Path.Combine(Path.GetDirectoryName(datos.TrimEnd('/')), "ntfs-falso");
            if (Directory.Exists(ntfs)) Directory.Delete(ntfs, true);   // (la 65) queda junto a la carpeta de datos: lo que dejo la corrida de antes («fuera») daba un MAL falso
            Directory.CreateDirectory(ntfs);
            string mini = Path.Combine(datos, "rocola_miniaturas");
            bool enlace = false;
            try { if (Directory.Exists(mini)) Directory.Delete(mini, true); Directory.CreateSymbolicLink(mini, ntfs); enlace = true; } catch { }
            Si("el enlace simbolico de rocola_miniaturas se armo", enlace);
            string yaHecha = Path.Combine(ntfs, "000000000000aaaa_256_v2.png");
            File.WriteAllBytes(yaHecha, new byte[] { 1, 2, 3 });
            string d = Form1.RocolaOsPruebaCarpetaMiniaturas();
            Si("CarpetaMiniaturas no cambia el enlace (" + d + ")", (File.GetAttributes(mini) & FileAttributes.ReparsePoint) != 0 && d == mini);
            using (SKBitmap bm = new SKBitmap(16, 16))
            {
                bm.Erase(SKColors.Red);
                Form1.RocolaOsPruebaSaveThumb(bm, Path.Combine(mini, "000000000000bbbb_256_v2.png"));
                Si("SaveThumb a traves del enlace no escribe nada en el disco de la rocola", Directory.GetFileSystemEntries(ntfs).Length == 1 && File.Exists(yaHecha));
                string nueva = Path.Combine(datos, "rocola_miniaturas_nueva", "x_256_v2.png");
                Form1.RocolaOsPruebaSaveThumb(bm, nueva);
                Si("SaveThumb a una carpeta de datos tampoco crea nada", !Directory.Exists(Path.GetDirectoryName(nueva)) && !File.Exists(nueva));
                string fuera = Path.Combine(ntfs, "fuera");
                Directory.CreateDirectory(fuera);
                Form1.RocolaOsPruebaSaveThumb(bm, Path.Combine(fuera, "y_256_v2.png"));
                Si("(control) SaveThumb a otro disco (fuera de datos) si guarda", File.Exists(Path.Combine(fuera, "y_256_v2.png")));
            }
            Si("lo que ya estaba en el enlace se puede LEER (MiniaturaGuardada)", Form1.MiniaturaGuardada(yaHecha) == yaHecha);
            // las previas de 32 px
            string pack = Path.Combine(datos, "rocola_miniaturas_previas", "previews32-v1.bin");
            GpuPreviewStore st = new GpuPreviewStore(pack, 1024);
            byte[] px = new byte[GpuPreviewStore.Bytes]; for (int i = 0; i < px.Length; i++) px[i] = (byte)(i * 7);
            st.Save("0123456789abcdef_256_v2.png", px);
            Si("el indice de previas no se escribe ni crea su carpeta", !File.Exists(pack) && !Directory.Exists(Path.GetDirectoryName(pack)));
            File.Delete(marca); Decide();
            st = new GpuPreviewStore(pack, 1024); st.Save("0123456789abcdef_256_v2.png", px);
            Si("(control) sin lo grande contenido el indice de previas SI se escribe", File.Exists(pack));
            File.WriteAllText(marca, "/dev/sda1\n"); Decide();
            Si("el enlace sigue siendo enlace al final", (File.GetAttributes(mini) & FileAttributes.ReparsePoint) != 0);
            try { File.Delete(mini); Directory.Delete(ntfs, true); } catch { }   // (y no se deja nada: ese enlace es de la prueba)

            // ---- 5. los avisos de Estado
            UnicaLuzPrueba();
        }

        private static void UnicaLuzPrueba()
        {
            string t; Form1.UnicaLuz l;
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:100"); DatosGrandes.ReiniciaOcupacion();   // (la datos.img de 512 MB)
            t = Form1.RocolaOsPruebaEstadoDisco(out l);
            Si("Estado, con la marca: el disco sale en rojo y dice que hacer (" + t + ")", l == Form1.UnicaLuz.Mal && t.Contains("lo revisa sola") && t.Contains("no la apagues"));
            // (5-12-2026) con el espacio de Rocola OS (datos.img de 4 GB o mas): la rocola sigue igual con el disco marcado; sin marca, el disco solo se lee
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "20000:5000"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoDisco(out l);
            Si("Estado, con el espacio y la marca: rojo, dice que la rocola sigue igual y como quitar la marca (" + t + ")", l == Form1.UnicaLuz.Mal && t.Contains("sigue igual") && t.Contains("lo revisa sola") && t.Contains("no la apagues"));
            t = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("Estado, el espacio al 25 %: verde, en GB (" + t + ")", l == Form1.UnicaLuz.Bien && t == "Espacio de Rocola OS: 25 % lleno (4,9 de 19,5 GB).");
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "20000:17500"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("  el espacio al 88 %: ambar (" + t + ")", l == Form1.UnicaLuz.Aviso && t.StartsWith("Espacio de Rocola OS: 88 % lleno"));
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:450");
            DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("Estado, lo aprendido al 90 %: ambar y con los numeros (" + t + ")", l == Form1.UnicaLuz.Aviso && t == "Lo aprendido: 90 % lleno (450 de 500 MB).");
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:480"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("  al 96 %: rojo (" + t + ")", l == Form1.UnicaLuz.Mal);
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:425"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("  al 85 % justo: ambar (" + t + ")", l == Form1.UnicaLuz.Aviso);
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:420"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("  al 84 %: verde (" + t + ")", l == Form1.UnicaLuz.Bien);
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:100"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("  al 20 %: verde y corto (" + t + ")", l == Form1.UnicaLuz.Bien && t.Length < 50);
            // no lee el disco a cada vez: con la ocupacion cambiada y sin reiniciar la medida, sigue la de antes
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:490");
            string t2 = Form1.RocolaOsPruebaEstadoAprendido(out l);
            Si("  la medida se guarda (no se vuelve a leer antes de 5 s)", t2 == t);
            string marca = RocolaOs.Run("rocola-disco-revisar");
            try { File.Delete(marca); } catch { }
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "20000:5000"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoDisco(out l, true);
            Si("Estado, con el espacio y sin la marca: verde, el disco solo se lee (" + t + ")", l == Form1.UnicaLuz.Bien && t.Contains("solo se lee"));
            Environment.SetEnvironmentVariable("ROCOLA_DATOS_OCUPACION", "500:100"); DatosGrandes.ReiniciaOcupacion();
            t = Form1.RocolaOsPruebaEstadoDisco(out l, true);
            Si("Estado, sin el espacio y sin la marca: «Disco: sin avisos.» (" + t + ")", l == Form1.UnicaLuz.Bien && t == "Disco: sin avisos.");
        }

        // ---- 6. (la 59, ERRORES-59 punto 2) LA CARPETA DE DATOS QUE NO DEJA ESCRIBIR AL ARRANCAR (RocolaOs.DatosLlena.cs, gancho g1770): con Rocola OS, si ya
        // tiene datos o el disco esta lleno se sigue usando y NUNCA se cae a la carpeta del programa; sin Rocola OS, como XP
        private static void DatosLlena(string run)
        {
            Exception lleno = null;   // el error de verdad: escribir en /dev/full da «No space left on device»
            try { using (FileStream f = new FileStream("/dev/full", FileMode.Open, FileAccess.Write, FileShare.ReadWrite, 1)) { f.WriteByte(1); f.Flush(); } }
            catch (Exception ex) { lleno = ex; }
            Si("escribir en /dev/full da el error de disco lleno y se reconoce (" + (lleno != null ? lleno.GetType().Name + " " + lleno.HResult + ": " + lleno.Message : "sin error") + ")", lleno != null && RocolaOsDatosLlena.EsDiscoLleno(lleno));
            Exception soloLeer = new IOException("Read-only file system", 30);
            Si("un error de solo lectura o de permiso no es disco lleno", !RocolaOsDatosLlena.EsDiscoLleno(soloLeer) && !RocolaOsDatosLlena.EsDiscoLleno(new UnauthorizedAccessException("x")) && !RocolaOsDatosLlena.EsDiscoLleno(null));
            string bas = Path.Combine(Path.GetTempPath(), "rocola-datos-llena-" + Guid.NewGuid().ToString("N")), vacia = Path.Combine(bas, "vacia"), con = Path.Combine(bas, "con");
            Directory.CreateDirectory(vacia); Directory.CreateDirectory(con);
            File.WriteAllText(Path.Combine(con, "rocola_estado.txt"), "creditos=3\n");
            File.WriteAllText(Path.Combine(vacia, "rocola_escribible_0123.tmp"), "");   // (lo que deja la prueba de escritura de XP no son datos)
            try
            {
                RocolaOsDatosLlena.ReiniciaPrueba();
                Si("una carpeta vacia (solo con la prueba de escritura) no tiene datos; la de rocola_estado.txt si", !RocolaOsDatosLlena.TieneDatos(vacia) && RocolaOsDatosLlena.TieneDatos(con) && !RocolaOsDatosLlena.TieneDatos(Path.Combine(bas, "no-esta")));
                Si("carpeta vacia y de solo lectura: como XP (false: a la del programa)", !RocolaOsDatosLlena.Sigue(vacia, soloLeer) && RocolaOsDatosLlena.Motivo == null);
                Si("carpeta vacia y el disco lleno: se sigue usando", RocolaOsDatosLlena.Sigue(vacia, lleno));
                RocolaOsDatosLlena.ReiniciaPrueba();
                // g2541: un apagon que deja el archivo en puros ceros: vale la copia; sin copia, como si no estuviera; uno bueno, tal cual
                string cer = Path.Combine(con, "ceros.txt"); File.WriteAllBytes(cer, new byte[500]);
                bool sola = Form1.RocolaOsLeeLineas(cer) == null; File.WriteAllText(cer + ".bak", "billar=1\ntecnica_1=2\n");
                string[] lc = Form1.RocolaOsLeeLineas(cer); File.WriteAllText(cer, "x=5\n"); string[] lb = Form1.RocolaOsLeeLineas(cer);
                Si("un archivo en puros ceros cuenta como vacio: se lee su .bak", sola && lc != null && lc.Length == 2 && lc[0] == "billar=1" && lb != null && lb.Length == 1 && lb[0] == "x=5");
                bool sigue = RocolaOsDatosLlena.Sigue(con, soloLeer);
                Si("carpeta con datos y cualquier error: se sigue usando y lo dice (" + RocolaOsDatosLlena.Motivo + ")", sigue && RocolaOsDatosLlena.Motivo != null && RocolaOsDatosLlena.Motivo.Contains("NO se cambia a la carpeta del programa"));
                Si("  y como ahi SI se puede escribir, el telefono no lo pinta en rojo", !RocolaOsDatosLlena.NoPuedeEscribir());
                RocolaOsDatosLlena.ReiniciaPrueba();
                Si("con una carpeta que no deja crear nada (/proc/self/fdinfo): el telefono lo pinta en rojo", RocolaOsDatosLlena.Sigue("/proc/self/fdinfo", soloLeer) && RocolaOsDatosLlena.NoPuedeEscribir());
                Form1.UnicaLuz le; string te = Form1.RocolaOsPruebaEstadoAprendido(out le);
                Si("  y Ctrl+F3 -> Equipo -> Estado lo dice en rojo (" + te + ")", le == Form1.UnicaLuz.Mal && te.EndsWith(RocolaOsDatosLlena.Aviso, StringComparison.Ordinal));
                Si("lo grande: solo con el disco lleno se sigue usando", RocolaOsDatosLlena.SigueGrande(con, lleno) && !RocolaOsDatosLlena.SigueGrande(con, soloLeer));
            }
            finally { RocolaOsDatosLlena.ReiniciaPrueba(); try { Directory.Delete(bas, true); } catch { } }
            // (la 59, sistema-bug-1) con la marca del arranque, Ctrl+F3 -> Equipo -> Estado y el telefono lo dicen en rojo
            string marca = Path.Combine(run, "rocola-sin-aprendido");
            Form1.UnicaLuz ls; string ts = Form1.RocolaOsPruebaEstadoAprendido(out ls);
            Si("sin la marca no se avisa de lo aprendido", !RocolaOsDatosLlena.SinAprendido() && !ts.Contains("como nueva"));
            File.WriteAllText(marca, "");
            try
            {
                ts = Form1.RocolaOsPruebaEstadoAprendido(out ls);
                Si("con /run/rocola-sin-aprendido: Ctrl+F3 -> Equipo -> Estado lo dice en rojo (" + ts + ")", ls == Form1.UnicaLuz.Mal && ts == RocolaOsDatosLlena.AvisoSinAprendido);
            }
            finally { File.Delete(marca); }
            // DE PUNTA A PUNTA, en otro programa (Form1.CarpetaDatos se decide una vez por programa): una carpeta con cosas donde no se puede crear nada
            // (/proc/self/fdinfo hace de carpeta de datos llena)
            string c1 = HijoCarpeta(run, true, "/proc/self/fdinfo"), c0 = HijoCarpeta(run, false, "/proc/self/fdinfo");
            string programa = CarpetaPrograma.Ruta;
            Si("de punta a punta, con Rocola OS: la carpeta de datos que no deja escribir se sigue usando (" + c1.Replace("\n", " | ") + ")", c1.Contains("CARPETA=/proc/self/fdinfo\n") && c1.Contains("MOTIVO=no se pudo escribir"));
            Si("de punta a punta, sin Rocola OS: como XP, la carpeta del programa (" + c0.Replace("\n", " | ") + ")", c0.Contains("CARPETA=" + programa + "\n") && c0.Contains("MOTIVO=-"));
        }
        // (el otro programa) dice que carpeta de datos le toco
        private static int Hijo(string[] a)
        {
            string c = Form1.CarpetaDatos;
            Console.WriteLine("CARPETA=" + c);
            Console.WriteLine("MOTIVO=" + (RocolaOsDatosLlena.Motivo ?? "-"));
            return 0;
        }
        private static string HijoCarpeta(string run, bool os, string datos)
        {
            try
            {
                string yo = Environment.ProcessPath ?? "";
                ProcessStartInfo psi = new ProcessStartInfo(yo) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = false };
                if (Path.GetFileName(yo) == "dotnet") psi.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "rocola-xp.dll"));
                psi.ArgumentList.Add("--prueba-datos-llena-hijo");
                if (os) psi.Environment["ROCOLA_OS"] = "1"; else psi.Environment.Remove("ROCOLA_OS");
                psi.Environment["ROCOLA_DATOS"] = datos; psi.Environment["ROCOLA_RUN"] = Path.Combine(run, "hijo");
                psi.Environment["ROCOLA_PANTALLA"] = "fuera:64x64"; psi.Environment.Remove("ROCOLA_IA_DATOS");
                using (Process p = Process.Start(psi))
                {
                    string s = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(60000)) { try { p.Kill(true); } catch { } return "no acabo"; }
                    return s.Replace("\r", "");
                }
            }
            catch (Exception ex) { return "no arranco: " + ex.Message; }
        }

        private static int CuentaCopias(string resp)
        {
            int n = 0;
            if (!Directory.Exists(resp)) return 0;
            foreach (string d in Directory.GetDirectories(resp)) { string nombre = Path.GetFileName(d); if (nombre.Length > 10 && char.IsDigit(nombre[0])) n++; }
            return n;
        }
        private static bool SinPendientes(string resp) { return Directory.GetDirectories(resp, ".rocola_backup_pending_*").Length == 0; }
        private static int CuentaTexto(string s, string que) { int n = 0, i = 0; while ((i = s.IndexOf(que, i, StringComparison.Ordinal)) >= 0) { n++; i += que.Length; } return n; }
    }

    public partial class Form1
    {
        // (la prueba) lo mismo que hace el gancho g890 en BackupDestinoCapturado: «ok», «sinsitio» o «fallo». viejas = true: solo arma tres copias viejas (sin pasar por el gancho).
        internal static string RocolaOsPruebaRespaldo(string raiz, string origen, bool viejas)
        {
            RespaldoCapturado c = CapturaRespaldo(new[] { origen });
            try
            {
                if (viejas)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        string d = Path.Combine(raiz, "2026-11-0" + (i + 1) + "_000000000_viejo" + i);
                        BackupToCapturado(d, c, null);
                        Directory.SetLastWriteTime(d, new DateTime(2026, 11, i + 1));
                    }
                    return "viejas";
                }
                if (!RocolaOsRespaldoAntes(raiz, c)) return "sinsitio";
                string stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmssfff", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N");
                BackupToCapturado(Path.Combine(raiz, stamp), c, null);
                PruneBackups(raiz, RocolaOsRespaldoCuantos(raiz));
                return "ok";
            }
            catch (Exception ex) { return "fallo " + ex.GetType().Name; }
            finally { c.Dispose(); }
        }
        internal static void RocolaOsPruebaTemporalViejo(string raiz)
        {
            string d = Path.Combine(raiz, ".rocola_backup_pending_viejo");
            Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "a"), "x");
            Directory.SetLastWriteTimeUtc(d, DateTime.UtcNow.AddHours(-1));
            BarreTemporalesDeRespaldo(raiz);
        }
        internal static string RocolaOsPruebaCarpetaMiniaturas() { return CarpetaMiniaturas(); }
        internal static void RocolaOsPruebaSaveThumb(SKBitmap b, string ruta) { SaveThumb(b, ruta); }
        internal static string RocolaOsPruebaEstadoDisco(out UnicaLuz l) { return UnicaEstadoDisco(out l); }
        internal static string RocolaOsPruebaEstadoDisco(out UnicaLuz l, bool remira) { if (remira) unicaDiscoMirado = long.MinValue / 2; return UnicaEstadoDisco(out l); }
        internal static string RocolaOsPruebaEstadoAprendido(out UnicaLuz l) { return UnicaEstadoAprendido(out l); }
    }
}
