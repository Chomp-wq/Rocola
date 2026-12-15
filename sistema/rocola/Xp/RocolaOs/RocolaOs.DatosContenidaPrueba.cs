// `rocola-xp --prueba-datos-contenida` (la 48.1; RocolaOs.DatosContenida.cs, Nativo/DatosGrandes.cs): LO GRANDE, CONTENIDO, con carpetas falsas. Hay que correrla con
// ROCOLA_OS=1, ROCOLA_DATOS=<carpeta de datos de prueba>, ROCOLA_RUN=<carpeta de /run de prueba> y sin ROCOLA_IA_DATOS (Pruebas/RocolaOs/datos-contenida/
// prueba.sh lo arma). Mira: cuando Contenida es verdad y cuando no; que el respaldo deja UNO (y tres si no esta contenida) y no respalda sin sitio; que las miniaturas y las previas no
// se escriben (ni se crea la carpeta, ni se toca a traves del enlace simbolico del dueno); y los dos
// avisos de Estado. (El catalogo y sus portadas corren en hilos de fondo, que no arrancan dentro de una orden: los mira Pruebas/RocolaOs/datos-contenida/prueba.sh con la rocola entera.)
using System;
using System.Collections.Generic;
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
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-datos-contenida", Corre); }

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
