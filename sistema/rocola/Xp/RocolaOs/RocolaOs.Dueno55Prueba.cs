// `rocola-xp --prueba-dueno55` (la 55, X5, X8, X9 y X10, 15-12-2026): lo de fondo del dueno, sin pantalla ni telefono (eso lo mira la bateria
// Pruebas/RocolaOs/dueno55/prueba.sh con la rocola prendida). Usa una carpeta temporal propia y la borra al acabar; pone ROCOLA_DATOS,
// ROCOLA_ACTUALIZA_DATOS y ROCOLA_RUN a carpetas suyas si no vienen puestas (asi la llave de prueba sale de SU carpeta de datos).
//   - el respaldo de ida y vuelta deja los mismos bytes, nunca lleva una llave (ni archivo de llave, ni 0600, ni un renglon con su valor) y lo
//     de antes queda aparte;
//   - un respaldo tocado (un byte, un renglon de mas en el manifiesto) se rechaza, y si estaba pendiente no se pone;
//   - juntar artistas parecidos, deshacer, «son distintos» y deshacerlo;
//   - las repetidas (mismo titulo y artista sin acentos, duracion a 2 s), los discos sin portada y los danados;
//   - la papelera de la musica: borrar y devolver deja el archivo identico (sha256); con el disco marcado «sin revisar» no se mueve nada, y un
//     disco de solo lectura se reconoce;
//   - esconder y devolver (cancion, disco y Spotify);
//   - las monedas de la semana: por dia contra la semana pasada y la hora pico.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsDueno55Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-dueno55", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static byte[] Txt(string s) { return new UTF8Encoding(false).GetBytes(s); }
        private static string ShaDe(string ruta) { return File.Exists(ruta) ? RocolaOsRespaldoUsb.Sha(ruta) : "(no esta)"; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-dueno55-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string datos = Path.Combine(dir, "datos"), xp = Path.Combine(datos, "xp"), run = Path.Combine(dir, "run");
                Directory.CreateDirectory(xp); Directory.CreateDirectory(run);
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROCOLA_DATOS"))) Environment.SetEnvironmentVariable("ROCOLA_DATOS", xp);
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROCOLA_ACTUALIZA_DATOS"))) Environment.SetEnvironmentVariable("ROCOLA_ACTUALIZA_DATOS", datos);
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROCOLA_RUN"))) Environment.SetEnvironmentVariable("ROCOLA_RUN", run);
                RocolaOsDueno.CarpetaPrueba = Path.Combine(dir, "tablas"); Directory.CreateDirectory(RocolaOsDueno.CarpetaPrueba);
                Respaldo(dir); Juntar(); Revision(); DanadasMedida(dir); Papelera(dir); Papelera2(dir); Papelera3(dir); Esconder(); Semana(dir);
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ================================================================== X5
        private static void Respaldo(string dir)
        {
            string xp = Form1.CarpetaDatos, raiz = Form1.RocolaOsActualiza.DatosRaiz;
            RocolaOsRespaldoUsb.PruebaXp = xp; RocolaOsRespaldoUsb.PruebaRaiz = raiz; RocolaOsRespaldoUsb.PruebaGrande = Path.Combine(dir, "grande");
            string usb = Path.Combine(dir, "usb"); Directory.CreateDirectory(usb);
            const string Secreto = "abc123TOKENde-prueba456xyz";
            // lo aprendido y los ajustes, y las llaves de al lado
            string config = "volumen=50\nspotify_token=" + Secreto + "\nidioma=es\n";
            File.WriteAllBytes(Path.Combine(xp, "rocola_config.txt"), Txt(config));
            byte[] pedidas = new byte[70000]; new Random(55).NextBytes(pedidas);
            File.WriteAllBytes(Path.Combine(xp, "rocola_pedidas.txt"), pedidas);
            File.WriteAllBytes(Path.Combine(xp, "rocola_juntados.txt"), Txt("ROCOLA-JUNTADOS v1\nJ|losejemplos|Los Ejemplos|2026-12-15|Los Ejémplos\n"));
            File.WriteAllBytes(Path.Combine(raiz, "rocola_os.txt"), Txt("dueno=si\nrespaldo_usb=si\n"));
            File.WriteAllBytes(Path.Combine(xp, "rocola_spotify_llave.txt"), Txt(Secreto + "\n"));      // una llave: no va, y su valor tampoco
            File.WriteAllBytes(Path.Combine(xp, "rocola_github.txt"), Txt("ghp_0123456789abcdefPRUEBA\n"));
            string privado = Path.Combine(xp, "rocola_semana.txt");                                     // lista, pero 0600: asi se guardan las llaves
            File.WriteAllBytes(privado, Txt("semana privada\n")); File.SetUnixFileMode(privado, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            Directory.CreateDirectory(Path.Combine(xp, "spotify")); File.WriteAllBytes(Path.Combine(xp, "spotify", "rocola_stats.txt"), Txt("sesion"));
            Directory.CreateDirectory(Path.Combine(xp, "soloist")); File.WriteAllBytes(Path.Combine(xp, "soloist", "rocola_pedidas.txt"), Txt("x"));
            string[] delDueno = { "rocola_anuncio_bar.txt", "rocola_infinito_no.txt", "rocola_infinito_fuera.txt", "rocola_infinito_gustos.txt", "rocola_adivina.txt" };   // (la 65) lo que el dueno escribio o escogio despues de la 55
            foreach (string n in delDueno) File.WriteAllBytes(Path.Combine(xp, n), Txt("de prueba " + n + "\n"));
            string shaPedidas = ShaDe(Path.Combine(xp, "rocola_pedidas.txt")), shaConfig = ShaDe(Path.Combine(xp, "rocola_config.txt"));
            string shaJuntados = ShaDe(Path.Combine(xp, "rocola_juntados.txt")), shaOs = ShaDe(Path.Combine(raiz, "rocola_os.txt"));

            DateTime t0 = new DateTime(2026, 12, 15, 4, 30, 0);
            RocolaOsRespaldoUsb.Hecho h = RocolaOsRespaldoUsb.Escribe(usb, t0);
            Si("respaldo: se escribio sin error (" + (h.Error ?? "ok") + ")", h.Error == null);
            string carpeta = Path.Combine(usb, h.Carpeta ?? "?");
            Si("respaldo: la carpeta se llama rocola-respaldo-2026-12-15-0430", h.Carpeta == "rocola-respaldo-2026-12-15-0430" && Directory.Exists(carpeta));
            Si("respaldo: no quedo nada a medias en la memoria", Directory.GetDirectories(usb).Length == 1);
            Si("respaldo: lleva manifiesto con sha256", File.Exists(Path.Combine(carpeta, RocolaOsRespaldoUsb.Manifiesto)) && File.ReadAllText(Path.Combine(carpeta, RocolaOsRespaldoUsb.Manifiesto)).Contains("|" + shaPedidas + "|"));
            bool sinLlave = true, sinValor = true, sinPrivado = true;
            foreach (string f in Directory.GetFiles(carpeta, "*", SearchOption.AllDirectories))
            {
                if (RocolaOsArchivos.EsLlave(f, carpeta + "/")) sinLlave = false;
                if (File.ReadAllText(f).Contains(Secreto) || File.ReadAllText(f).Contains("ghp_0123456789")) sinValor = false;
                if (Path.GetFileName(f) == "rocola_semana.txt") sinPrivado = false;
                if ((File.GetUnixFileMode(f) & (UnixFileMode.GroupRead | UnixFileMode.OtherRead)) == 0) sinPrivado = false;
            }
            Si("respaldo: ningun archivo de llave (ni de spotify/ ni soloist/)", sinLlave && Directory.GetDirectories(carpeta).Length == 0);
            Si("respaldo: el valor de ninguna llave aparece en ningun archivo", sinValor);
            Si("respaldo: lo de 0600 no va (y se dice por que)", sinPrivado && h.Saltados.Exists(x => x.StartsWith("rocola_semana.txt", StringComparison.Ordinal)));
            string cfgRes = File.Exists(Path.Combine(carpeta, "rocola_config.txt")) ? File.ReadAllText(Path.Combine(carpeta, "rocola_config.txt")) : "(no esta)";
            Si("respaldo: el renglon con la llave se quito de la configuracion (" + h.Quitados + ": " + cfgRes.Replace("\n", "\\n") + ")", h.Quitados == 1 && cfgRes == "volumen=50\nidioma=es\n");
            Si("respaldo: lleva lo de la raiz (rocola_os.txt)", ShaDe(Path.Combine(carpeta, "rocola_os.txt")) == shaOs);

            List<string> faltan = new List<string>(); foreach (string n in delDueno) if (!File.Exists(Path.Combine(carpeta, n))) faltan.Add(n);
            Si("respaldo: lleva el anuncio del bar, los «nunca» del infinito y lo de la adivinanza (faltan: " + string.Join(", ", faltan) + ")", faltan.Count == 0);

            // un respaldo tocado no se trae
            RocolaOsRespaldoUsb.Respaldo r = RocolaOsRespaldoUsb.Comprueba(carpeta);
            Si("traer: el respaldo sano se comprueba bien (" + (r.Malo ?? "ok") + ", " + r.Piezas.Count + " archivos)", r.Malo == null && r.Piezas.Count == h.Archivos);
            string tocado = Path.Combine(usb, "rocola-respaldo-tocado");
            CopiaCarpeta(carpeta, tocado);
            byte[] b = File.ReadAllBytes(Path.Combine(tocado, "rocola_pedidas.txt")); b[1234] ^= 1; File.WriteAllBytes(Path.Combine(tocado, "rocola_pedidas.txt"), b);
            RocolaOsRespaldoUsb.Respaldo rt = RocolaOsRespaldoUsb.Comprueba(tocado);
            Si("traer: un byte cambiado se rechaza (" + rt.Malo + ")", rt.Malo != null);
            string tocado2 = Path.Combine(usb, "rocola-respaldo-tocado2");
            CopiaCarpeta(carpeta, tocado2);
            File.WriteAllBytes(Path.Combine(tocado2, "rocola_github.txt"), Txt("ghp_x"));
            File.AppendAllText(Path.Combine(tocado2, RocolaOsRespaldoUsb.Manifiesto), "archivo|rocola_github.txt|xp|5|" + RocolaOsRespaldoUsb.Sha(Txt("ghp_x")) + "|0\n");
            RocolaOsRespaldoUsb.Respaldo rt2 = RocolaOsRespaldoUsb.Comprueba(tocado2);
            Si("traer: un archivo que no es de un respaldo (una llave) en el manifiesto se rechaza (" + rt2.Malo + ")", rt2.Malo != null);
            string tocado3 = Path.Combine(usb, "rocola-respaldo-tocado3");
            CopiaCarpeta(carpeta, tocado3);
            File.Delete(Path.Combine(tocado3, "rocola_os.txt"));
            Si("traer: si le falta un archivo se rechaza", RocolaOsRespaldoUsb.Comprueba(tocado3).Malo != null);

            // lo de ahora cambia (la noche siguio), y se trae el respaldo
            File.WriteAllBytes(Path.Combine(xp, "rocola_config.txt"), Txt("volumen=80\nspotify_token=" + Secreto + "\nidioma=es\n"));
            File.WriteAllBytes(Path.Combine(xp, "rocola_pedidas.txt"), Txt("otra cosa"));
            File.WriteAllBytes(Path.Combine(xp, "rocola_juntados.txt"), Txt("ROCOLA-JUNTADOS v1\n"));
            string shaPedidasNuevas = ShaDe(Path.Combine(xp, "rocola_pedidas.txt"));
            Si("traer: se copia a la rocola y se comprueba otra vez ahi", RocolaOsRespaldoUsb.Prepara(r) == null);
            Si("traer: el «si» lo deja pendiente para la rocola que viene", RocolaOsRespaldoUsb.Confirma() == null && Directory.Exists(Path.Combine(xp, RocolaOsRespaldoUsb.Pendiente)));
            string antes = RocolaOsRespaldoUsb.Instala(t0.AddHours(1));
            Si("traer: al abrir se pone (lo de antes en " + Path.GetFileName(antes ?? "?") + ")", antes != null && Path.GetFileName(antes).StartsWith(RocolaOsRespaldoUsb.Antes, StringComparison.Ordinal));
            Si("ida y vuelta: rocola_pedidas.txt con los mismos bytes (sha256)", ShaDe(Path.Combine(xp, "rocola_pedidas.txt")) == shaPedidas);
            Si("ida y vuelta: rocola_juntados.txt con los mismos bytes", ShaDe(Path.Combine(xp, "rocola_juntados.txt")) == shaJuntados);
            Si("ida y vuelta: rocola_os.txt (de la raiz) con los mismos bytes", ShaDe(Path.Combine(raiz, "rocola_os.txt")) == shaOs);
            string cfgAhora = File.ReadAllText(Path.Combine(xp, "rocola_config.txt"));
            Si("ida y vuelta: la configuracion vuelve con lo del respaldo y la llave de ESTA rocola (que no viajo) [" + cfgAhora.Replace("\n", "\\n") + "]", cfgAhora == "volumen=50\nidioma=es\nspotify_token=" + Secreto + "\n");
            Si("ida y vuelta: las llaves y lo privado no se tocaron", File.Exists(Path.Combine(xp, "rocola_spotify_llave.txt")) && File.ReadAllText(privado) == "semana privada\n" && File.Exists(Path.Combine(xp, "spotify", "rocola_stats.txt")));
            Si("ida y vuelta: lo de antes quedo aparte, entero", antes != null && ShaDe(Path.Combine(antes, "xp", "rocola_pedidas.txt")) == shaPedidasNuevas);
            Si("ida y vuelta: ya no queda nada pendiente", !Directory.Exists(Path.Combine(xp, RocolaOsRespaldoUsb.Pendiente)) && RocolaOsRespaldoUsb.Instala(t0.AddHours(2)) == null);

            // pendiente y tocado (un apagon a la mitad, una memoria mala): no se pone nada
            File.WriteAllBytes(Path.Combine(xp, "rocola_pedidas.txt"), Txt("lo de ahora"));
            string shaAhora = ShaDe(Path.Combine(xp, "rocola_pedidas.txt"));
            CopiaCarpeta(tocado, Path.Combine(xp, RocolaOsRespaldoUsb.Pendiente));
            Si("traer: un pendiente tocado no se pone", RocolaOsRespaldoUsb.Instala(t0.AddHours(3)) == null && ShaDe(Path.Combine(xp, "rocola_pedidas.txt")) == shaAhora && !Directory.Exists(Path.Combine(xp, RocolaOsRespaldoUsb.Pendiente)));
            // (la 59, bug sistema-4) SE VA LA LUZ A LA MITAD de ponerlo (con lo de ahora de la configuracion ya apartado y sin archivo en su sitio): la
            // siguiente vez se TERMINA. Antes se tomaba por un respaldo «malo» (le faltaban las piezas ya puestas), se apartaba y decia «todo sigue como
            // estaba» con la mitad de las tablas del respaldo y la configuracion de fabrica.
            File.WriteAllBytes(Path.Combine(xp, "rocola_pedidas.txt"), Txt("lo de la noche"));
            File.WriteAllBytes(Path.Combine(xp, "rocola_config.txt"), Txt("volumen=99\nspotify_token=" + Secreto + "\nidioma=en\n"));
            File.WriteAllBytes(Path.Combine(xp, "rocola_config.txt.bak"), Txt("volumen=98\n"));
            string shaNoche = ShaDe(Path.Combine(xp, "rocola_pedidas.txt")), pen = Path.Combine(xp, RocolaOsRespaldoUsb.Pendiente);
            Si("a medias: se vuelve a traer y queda pendiente", RocolaOsRespaldoUsb.Prepara(r) == null && RocolaOsRespaldoUsb.Confirma() == null && Directory.Exists(pen));
            int corta = r.Piezas.FindIndex(pz => pz.Nombre == "rocola_config.txt");
            RocolaOsRespaldoUsb.PruebaCortaEn = corta;
            bool corto = false;
            try { RocolaOsRespaldoUsb.Instala(t0.AddHours(4)); } catch (IOException) { corto = true; }
            RocolaOsRespaldoUsb.PruebaCortaEn = -1;
            Si("a medias: el corte de prueba paro en la configuracion (pieza " + corta + " de " + r.Piezas.Count + "), ya apartada y sin archivo en su sitio",
                corta > 0 && corto && !File.Exists(Path.Combine(xp, "rocola_config.txt")) && Directory.Exists(pen) && ShaDe(Path.Combine(xp, "rocola_pedidas.txt")) == shaPedidas);
            string antes2 = RocolaOsRespaldoUsb.Instala(t0.AddHours(5));
            bool hayMalo = Directory.GetDirectories(xp, ".respaldo-malo-*").Length > 1;   // (el del pendiente tocado de arriba es uno)
            Si("a medias: al abrir otra vez se TERMINA de poner (no se aparta como malo) y ya no queda nada pendiente", antes2 != null && !hayMalo && !Directory.Exists(pen));
            string cfg2 = File.Exists(Path.Combine(xp, "rocola_config.txt")) ? File.ReadAllText(Path.Combine(xp, "rocola_config.txt")) : "(no esta)";
            Si("a medias: todo es lo del respaldo (pedidas, juntados, rocola_os.txt) y la configuracion con la llave de ESTA rocola [" + cfg2.Replace("\n", "\\n") + "]",
                ShaDe(Path.Combine(xp, "rocola_pedidas.txt")) == shaPedidas && ShaDe(Path.Combine(xp, "rocola_juntados.txt")) == shaJuntados && ShaDe(Path.Combine(raiz, "rocola_os.txt")) == shaOs
                && cfg2 == "volumen=50\nidioma=es\nspotify_token=" + Secreto + "\n" && !File.Exists(Path.Combine(xp, "rocola_config.txt.bak")));
            string ac = antes2 == null ? "" : Path.Combine(antes2, "xp");
            Si("a medias: lo de antes quedo entero en la MISMA carpeta del primer intento (" + Path.GetFileName(antes2 ?? "?") + "): la configuracion y su .bak, y las pedidas de la noche",
                antes2 != null && Path.GetFileName(antes2) == RocolaOsRespaldoUsb.Antes + "2026-12-15-083000" && !Directory.Exists(Path.Combine(xp, RocolaOsRespaldoUsb.Antes + "2026-12-15-093000"))
                && File.ReadAllText(Path.Combine(ac, "rocola_config.txt")) == "volumen=99\nspotify_token=" + Secreto + "\nidioma=en\n" && File.ReadAllText(Path.Combine(ac, "rocola_config.txt.bak")) == "volumen=98\n"
                && ShaDe(Path.Combine(ac, "rocola_pedidas.txt")) == shaNoche);
            RocolaOsRespaldoUsb.PruebaXp = RocolaOsRespaldoUsb.PruebaRaiz = RocolaOsRespaldoUsb.PruebaGrande = null;
        }
        private static void CopiaCarpeta(string de, string a)
        {
            Directory.CreateDirectory(a);
            foreach (string f in Directory.GetFiles(de)) File.Copy(f, Path.Combine(a, Path.GetFileName(f)), true);
        }

        // ================================================================== X9: juntar artistas
        private static List<RocolaOsRevisa.DiscoFoto> Discos()
        {
            return new List<RocolaOsRevisa.DiscoFoto>
            {
                new RocolaOsRevisa.DiscoFoto { Carpeta = "/m/Los Ejemplos - Disco Uno", Artista = "Los Ejemplos", Nombre = "Disco Uno", Portada = true, Canciones = 2 },
                new RocolaOsRevisa.DiscoFoto { Carpeta = "/m/Los Ejémplos - Disco Dos", Artista = "Los Ejémplos", Nombre = "Disco Dos", Portada = false, Canciones = 1 },
                new RocolaOsRevisa.DiscoFoto { Carpeta = "/m/LOS EJEMPLOS - En vivo", Artista = "LOS EJEMPLOS", Nombre = "En vivo", Portada = true, Canciones = 1 },
                new RocolaOsRevisa.DiscoFoto { Carpeta = "/m/Otra Banda", Artista = "Otra Banda", Nombre = "Otra Banda", Portada = true, Canciones = 3 },
            };
        }
        private static void Juntar()
        {
            DateTime t = new DateTime(2026, 12, 15, 5, 0, 0);
            RocolaOsRevisa.Resultado r = RocolaOsRevisa.Analiza(new List<RocolaOsRevisa.Pista>(), Discos(), t);
            RocolaOsRevisa.Parecido p = r.Parecidos.Count == 1 ? r.Parecidos[0] : null;
            Si("juntar: «Los Ejemplos», «Los Ejémplos» y «LOS EJEMPLOS» parecen el mismo (y «Otra Banda» no)", p != null && p.Nombres.Count == 3 && r.NParecidos == 1);
            string clave = p != null ? p.Clave : RocolaOsDueno.ClaveArtista("Los Ejemplos");
            Si("juntar: la clave no depende de acentos ni mayusculas", RocolaOsDueno.ClaveArtista("Los Ejémplos") == RocolaOsDueno.ClaveArtista("LOS EJEMPLOS") && RocolaOsDueno.ClaveArtista("Otra Banda") != clave);
            Si("juntar: se juntan con el nombre que elige el dueno", RocolaOsAliasEsconder.Junta(clave, "Los Ejemplos", p != null ? p.Nombres : null, t) && RocolaOsAliasEsconder.EstaJuntado(clave));
            Si("juntar: queda en «Artistas juntados» (y en su tabla)", RocolaOsAliasEsconder.Juntados().Count == 1 && File.ReadAllText(RocolaOsDueno.Datos(RocolaOsAliasEsconder.ArchivoJuntados)).Contains("J|" + clave + "|Los Ejemplos|"));
            RocolaOsAliasEsconder.Recarga();
            Si("juntar: se lee igual al abrir otra vez", RocolaOsAliasEsconder.EstaJuntado(clave) && RocolaOsAliasEsconder.Juntados()[0].Variantes.Count == 3);
            RocolaOsJuntado q = RocolaOsAliasEsconder.Separa(clave, false, t);
            Si("deshacer: vuelven a salir separados", q != null && !RocolaOsAliasEsconder.EstaJuntado(clave) && RocolaOsAliasEsconder.Juntados().Count == 0);
            Si("deshacer: la revision los vuelve a proponer", RocolaOsRevisa.Analiza(new List<RocolaOsRevisa.Pista>(), Discos(), t).NParecidos == 1);
            RocolaOsAliasEsconder.Separa(clave, true, t);
            Si("son distintos: ya no se proponen", RocolaOsAliasEsconder.EsDistinto(clave) && RocolaOsRevisa.Analiza(new List<RocolaOsRevisa.Pista>(), Discos(), t).NParecidos == 0);
            RocolaOsAliasEsconder.Separa(clave, false, t);
            Si("son distintos: se deshace", !RocolaOsAliasEsconder.EsDistinto(clave) && RocolaOsRevisa.Analiza(new List<RocolaOsRevisa.Pista>(), Discos(), t).NParecidos == 1);
        }

        // ================================================================== X9: repetidas, sin portada, danados
        private static void Revision()
        {
            DateTime t = new DateTime(2026, 12, 15, 5, 0, 0);
            List<RocolaOsRevisa.Pista> ps = new List<RocolaOsRevisa.Pista>
            {
                new RocolaOsRevisa.Pista { Ruta = "/m/A/01 Canción 1.mp3", Titulo = "Canción 1", Artista = "Los Ejemplos", Disco = "Disco Uno", Seg = 20.0f },
                new RocolaOsRevisa.Pista { Ruta = "/m/B/07 Cancion 1.mp3", Titulo = "Cancion 1", Artista = "Los Ejémplos", Disco = "Grandes éxitos", Seg = 21.6f },
                new RocolaOsRevisa.Pista { Ruta = "/m/C/03 Cancion 1 (en vivo).mp3", Titulo = "Cancion 1", Artista = "Los Ejemplos", Disco = "En vivo", Seg = 31.0f },
                new RocolaOsRevisa.Pista { Ruta = "/m/Otra/01 Tema 1.mp3", Titulo = "Tema 1", Artista = "Otra Banda", Disco = "Otra", Seg = 20.0f },
                new RocolaOsRevisa.Pista { Ruta = "/m/Otra/04 Rota.mp3", Titulo = "Rota", Artista = "Otra Banda", Disco = "Otra", Seg = 0f, Danada = "no se puede leer" },
            };
            RocolaOsRevisa.Resultado r = RocolaOsRevisa.Analiza(ps, Discos(), t);
            Si("repetidas: «Canción 1» y «Cancion 1» (20,0 y 21,6 s) son la misma; la de 31 s no", r.NRepetidas == 1 && r.Repetidas[0].Copias.Count == 2 && !r.Repetidas[0].Copias.Exists(c => c.Seg > 30));
            Si("sin portada: sale el disco sin foto", r.NSinPortada == 1 && r.SinPortadas[0].Nombre == "Disco Dos");
            Si("danados: sale el MP3 que no se lee", r.NDanados == 1 && r.Danados[0].Ruta == "/m/Otra/04 Rota.mp3");
            string ruta = RocolaOsDueno.Datos(RocolaOsRevisa.Archivo);
            RocolaOsRevisa.Guarda(r, ruta);
            RocolaOsRevisa.Resultado l = RocolaOsRevisa.Lee(ruta);
            Si("revision: se guarda y se lee igual", l != null && l.NRepetidas == 1 && l.Repetidas[0].Copias.Count == 2 && l.Danados.Count == 1 && l.Parecidos.Count == r.Parecidos.Count && l.Cuando == t);
        }

        // ================================================================== (ARR55 E4) X9: lo que la medida de fondo no pudo abrir sale en «Archivos danados»
        private static void DanadasMedida(string dir)
        {
            RocolaOsDanadasMedida.Vacia();
            string rota = Path.Combine(dir, "09 Rota.mp3"), otra = Path.Combine(dir, "10 Otra.mp3");
            StringBuilder b = new StringBuilder(); for (int i = 0; i < 200; i++) b.Append("esto no es musica, es un archivo danado\n");
            File.WriteAllText(rota, b.ToString()); File.WriteAllText(otra, b.ToString());
            bool abrio = Form1.RocolaOsMedidaAbrePrueba(rota);
            Si("medida: un MP3 que es texto no abre y queda apuntado como danado", !abrio && RocolaOsDanadasMedida.Esta(rota));
            Si("medida: el que no se intento abrir no sale", !RocolaOsDanadasMedida.Esta(otra));
            RocolaOsDanadasMedida.Apunta(otra, new IOException("el disco no contesta"));
            Si("medida: un fallo del DISCO (IOException) no lo marca danado", !RocolaOsDanadasMedida.Esta(otra));
            RocolaOsDanadasMedida.Apunta(Path.Combine(dir, "no-existe.mp3"), new InvalidDataException("x"));
            Si("medida: un archivo que no esta no se apunta", RocolaOsDanadasMedida.Cuantas == 1);
            File.SetLastWriteTimeUtc(rota, DateTime.UtcNow.AddMinutes(5)); File.AppendAllText(rota, "otra cosa");
            Si("medida: si el archivo cambia deja de contar (se vuelve a intentar)", !RocolaOsDanadasMedida.Esta(rota) && RocolaOsDanadasMedida.Cuantas == 0);
            RocolaOsDanadasMedida.Vacia();
        }

        // ================================================================== X9: la papelera de la musica
        private static void Papelera(string dir)
        {
            string raiz = Path.Combine(dir, "musica"), disco = Path.Combine(raiz, "Los Ejemplos - Disco Uno");
            Directory.CreateDirectory(disco);
            string cancion = Path.Combine(disco, "01 Cancion 1.mp3");
            byte[] b = new byte[300000]; new Random(9).NextBytes(b); File.WriteAllBytes(cancion, b);
            string sha = ShaDe(cancion);
            DateTime t = new DateTime(2026, 12, 15, 5, 10, 0);
            string marca = RocolaOs.Run("rocola-disco-revisar");
            try { if (File.Exists(marca)) File.Delete(marca); } catch { }
            RocolaOsPiezaMusica pieza;
            int sync0 = RocolaOsPapeleraMusica.Sincronias;
            string no = RocolaOsPapeleraMusica.Manda(cancion, raiz, t, out pieza);
            Si("borrar: se mueve a la papelera del mismo disco (" + (no ?? "ok") + ")", no == null && pieza != null && !File.Exists(cancion) && File.Exists(pieza.Ruta) && pieza.Papelera == Path.Combine(raiz, RocolaOsPapeleraMusica.Carpeta));
            Si("borrar: sync despues del diario Y despues de mover (el NTFS no se queda «sucio» hasta 15 s; la 59, punto 16): " + (RocolaOsPapeleraMusica.Sincronias - sync0) + " sync", RocolaOsPapeleraMusica.Sincronias - sync0 == 2);
            Si("borrar: no se borra nada: el archivo de la papelera es el mismo (sha256)", pieza != null && ShaDe(pieza.Ruta) == sha);
            Si("borrar: lo apunta en el diario de la papelera", File.Exists(Path.Combine(raiz, RocolaOsPapeleraMusica.Carpeta, RocolaOsPapeleraMusica.ArchivoDiario)) && RocolaOsPapeleraMusica.Lista(new[] { raiz }).Count == 1);
            string original;
            no = pieza != null ? RocolaOsPapeleraMusica.Devuelve(raiz, pieza.Nombre, out original) : "sin pieza";
            Si("devolver: vuelve a su sitio, identico (sha256)", no == null && ShaDe(cancion) == sha && RocolaOsPapeleraMusica.Lista(new[] { raiz }).Count == 0);

            // con el disco marcado «sin revisar» no se mueve nada
            bool marcada = false;
            try { Directory.CreateDirectory(Path.GetDirectoryName(marca)); File.WriteAllText(marca, "1"); marcada = true; } catch { }
            if (marcada)
            {
                no = RocolaOsPapeleraMusica.Manda(cancion, raiz, t, out pieza);
                Si("disco «sin revisar»: no se borra (" + no + ")", no == RocolaOsMusicaUsb.MotivoSinRevisar && File.Exists(cancion) && ShaDe(cancion) == sha && pieza == null);
                Si("disco «sin revisar»: el telefono lo pinta en gris con su motivo", RocolaOsPapeleraMusica.NoSePuede(cancion) == RocolaOsMusicaUsb.MotivoSinRevisar);
                try { File.Delete(marca); } catch { }
            }
            else Si("disco «sin revisar»: no se pudo poner la marca en " + marca, false);
            string punto;
            Si("solo lectura: un disco montado «ro» se reconoce (y ahi no se escribe)", !RocolaOsMusicaUsb.EscribibleEn("/media/musica/Disco/01.mp3", new[] { "/dev/sdb1 /media/musica ntfs3 ro,relatime 0 0" }, out punto)
                && RocolaOsMusicaUsb.EscribibleEn("/media/musica/Disco/01.mp3", new[] { "/dev/sdb1 /media/musica ntfs3 rw,relatime 0 0" }, out punto));
            Si("borrar: lo que ya no esta no se mueve", RocolaOsPapeleraMusica.Manda(cancion + ".no", raiz, t, out pieza) != null);
            foreach (string raro in new[] { "02 Dos | en vivo.mp3", "03 Con\ttab.mp3" })   // (la 65, I) un «|» o un tabulador en el nombre partian el renglon del diario
            {
                string cr = Path.Combine(Path.GetDirectoryName(cancion), raro); File.WriteAllText(cr, "x"); RocolaOsPiezaMusica pr; string o2;
                no = RocolaOsPapeleraMusica.Manda(cr, raiz, t, out pr) ?? RocolaOsPapeleraMusica.Devuelve(raiz, pr.Nombre, out o2);
                Si("papelera: «" + raro.Replace("\t", "\\t") + "» vuelve a su carpeta con su nombre (" + (no ?? "ok") + ")", no == null && File.Exists(cr)); File.Delete(cr);
            }
            Si("papelera: la carpeta se llama .rocola-papelera", RocolaOsPapeleraMusica.Carpeta == ".rocola-papelera");
            // a los 30 dias se vacia (y antes no)
            no = RocolaOsPapeleraMusica.Manda(cancion, raiz, t, out pieza);
            Si("vaciar: antes de 30 dias no se quita", no == null && RocolaOsPapeleraMusica.Vacia(new[] { raiz }, t.AddDays(29)) == 0 && pieza != null && File.Exists(pieza.Ruta));
            Si("vaciar: a los 30 dias se quita", RocolaOsPapeleraMusica.Vacia(new[] { raiz }, t.AddDays(31)) == 1 && pieza != null && !File.Exists(pieza.Ruta) && RocolaOsPapeleraMusica.Lista(new[] { raiz }).Count == 0);
        }

        // ================================================================== X9, la revision de fallos: el diario primero, los sin renglon, el reloj y la raiz
        private static void Papelera2(string dir)
        {
            string raiz = Path.Combine(dir, "musica2"), disco = Path.Combine(raiz, "Banda", "Disco"), pap = Path.Combine(raiz, RocolaOsPapeleraMusica.Carpeta);
            Directory.CreateDirectory(disco); Directory.CreateDirectory(pap);
            string a = Path.Combine(disco, "01 A.mp3"); File.WriteAllBytes(a, new byte[5000]);
            DateTime t = new DateTime(2026, 12, 15, 6, 0, 0);
            RocolaOsPiezaMusica pieza;
            string dia = Path.Combine(pap, RocolaOsPapeleraMusica.ArchivoDiario);
            Directory.CreateDirectory(dia);   // el diario no se puede escribir
            string no = RocolaOsPapeleraMusica.Manda(a, raiz, t, out pieza);
            Si("borrar: si el diario falla, el archivo no se mueve y no queda huerfano (" + no + ")", no != null && pieza == null && File.Exists(a) && Array.TrueForAll(Directory.GetFiles(pap), x => x.EndsWith(".tmp", StringComparison.Ordinal)));
            Directory.Delete(dia);
            string h = Path.Combine(pap, "20261215-050000-0-Huerfana.mp3"); File.WriteAllBytes(h, new byte[100]);
            List<RocolaOsPiezaMusica> l = RocolaOsPapeleraMusica.Lista(new[] { raiz });
            Si("papelera: un archivo sin renglon en el diario tambien se ve (para devolverlo)", l.Count == 1 && l[0].Nombre == "20261215-050000-0-Huerfana.mp3");
            string orig;
            no = RocolaOsPapeleraMusica.Devuelve(raiz, "20261215-050000-0-Huerfana.mp3", out orig);
            Si("papelera: ... y se devuelve a la raiz de la musica (" + no + ")", no == null && File.Exists(Path.Combine(raiz, "Huerfana.mp3")) && !File.Exists(h));
            string fuera = Path.Combine(dir, "fuera.mp3"), pn = "20261215-050000-0-fuera.mp3";
            File.WriteAllBytes(Path.Combine(pap, pn), new byte[10]);
            File.WriteAllText(dia, "P|2026-12-15T05:00:00|" + pn + "|" + fuera + "\n");
            no = RocolaOsPapeleraMusica.Devuelve(raiz, pn, out orig);
            Si("devolver: una ruta que no cae dentro de la carpeta de musica no se devuelve", no != null && !File.Exists(fuera) && File.Exists(Path.Combine(pap, pn)));
            // el reloj: sin hora creible no se vacia
            File.WriteAllText(dia, "P|2026-11-01T05:00:00|" + pn + "|" + Path.Combine(disco, "z.mp3") + "\n");
            Si("vaciar: con el reloj en 2020 no se borra nada", RocolaOsPapeleraMusica.Vacia(new[] { raiz }, new DateTime(2020, 1, 1)) == 0 && File.Exists(Path.Combine(pap, pn)));
            RocolaOsPapeleraMusica.Vacia(new[] { raiz }, new DateTime(2026, 11, 20));
            Si("vaciar: con un salto del reloj de mas de 2 dias no se borra nada", RocolaOsPapeleraMusica.Vacia(new[] { raiz }, new DateTime(2026, 12, 25)) == 0 && File.Exists(Path.Combine(pap, pn)));
            Si("vaciar: ya con la hora pareja se borra lo de mas de 30 dias", RocolaOsPapeleraMusica.Vacia(new[] { raiz }, new DateTime(2026, 12, 26)) == 1 && !File.Exists(Path.Combine(pap, pn)));
            // (la 65, E) mandada con el reloj en 2000: al volver la hora, sus 30 dias empiezan ese dia
            File.WriteAllBytes(Path.Combine(pap, pn), new byte[10]); File.WriteAllText(dia, "P|2000-01-02T03:04:05|" + pn + "|" + Path.Combine(disco, "z.mp3") + "\n");
            DateTime dv = new DateTime(2026, 12, 26); int ya = 0;
            for (int k = 0; k < 30; k++) ya += RocolaOsPapeleraMusica.Vacia(new[] { raiz }, dv.AddDays(k));
            Si("vaciar: lo mandado con el reloj en 2000 no se borra al volver la hora (30 miradas, " + ya + " borradas)", ya == 0 && File.Exists(Path.Combine(pap, pn)));
            Si("vaciar: ... y a los 30 dias de verdad, si", RocolaOsPapeleraMusica.Vacia(new[] { raiz }, dv.AddDays(30)) == 1 && !File.Exists(Path.Combine(pap, pn)));
            // (la 65, E) un nombre que con la fecha delante no cabria (255 bytes): va recortado y vuelve entero
            foreach (string largo in new[] { new string('a', 251) + ".mp3", string.Concat(System.Linq.Enumerable.Repeat("\u00f1", 125)) + ".mp3", string.Concat(System.Linq.Enumerable.Repeat("\U0001F3B5", 62)) + ".mp3" })
            {
                string rl = Path.Combine(disco, largo); File.WriteAllBytes(rl, new byte[77]);
                no = RocolaOsPapeleraMusica.Manda(rl, raiz, t, out pieza);
                string nd = no ?? RocolaOsPapeleraMusica.Devuelve(raiz, pieza.Nombre, out orig);
                Si("borrar: un nombre de " + System.Text.Encoding.UTF8.GetByteCount(largo) + " bytes se manda y vuelve con su nombre (" + nd + ")", nd == null && File.Exists(rl) && new FileInfo(rl).Length == 77);
                File.Delete(rl);
            }
        }

        // ================================================================== (la 59, ERRORES-59 punto 18) «Devolver» de la papelera POR SU NOMBRE, no por su lugar en la lista
        private static void Papelera3(string dir)
        {
            string raiz = Path.Combine(dir, "musica3"), disco = Path.Combine(raiz, "Banda", "Disco");
            Directory.CreateDirectory(disco);
            string x = Path.Combine(disco, "01 X.mp3"), y = Path.Combine(disco, "02 Y.mp3"), z = Path.Combine(disco, "03 Z.mp3");
            File.WriteAllBytes(x, new byte[3000]); File.WriteAllBytes(y, new byte[3001]); File.WriteAllBytes(z, new byte[3002]);
            RocolaOsPiezaMusica px, py, pz;
            RocolaOsPapeleraMusica.Manda(x, raiz, new DateTime(2026, 12, 20, 1, 0, 0), out px);
            RocolaOsPapeleraMusica.Manda(y, raiz, new DateTime(2026, 12, 20, 2, 0, 0), out py);
            List<RocolaOsPiezaMusica> deA = RocolaOsPapeleraMusica.Lista(new[] { raiz });   // lo que ve el telefono A
            int lugarX = deA.FindIndex(q => q.Nombre == px.Nombre);
            RocolaOsPapeleraMusica.Manda(z, raiz, new DateTime(2026, 12, 20, 3, 0, 0), out pz);   // otro telefono borra otra y vuelve a abrir la lista
            List<RocolaOsPiezaMusica> deB = RocolaOsPapeleraMusica.Lista(new[] { raiz });
            Si("18: con otro telefono la lista cambia: en el lugar que A ve para «01 X» ya hay otra (por eso no se pide por lugar)", lugarX >= 0 && deB[lugarX].Nombre != px.Nombre);
            string r, n;
            bool vale = RocolaOsPapeleraMusica.DeRuta(deA[lugarX].Ruta, new List<string> { "/otra/raiz", raiz + "/" }, out r, out n);
            Si("18: por su nombre (la ruta en la papelera) se encuentra la misma pieza aunque la lista cambio", vale && r == raiz && n == px.Nombre);
            string orig, no = vale ? RocolaOsPapeleraMusica.Devuelve(r, n, out orig) : "no vale";
            Si("18: y se devuelve ESA («01 X»); las otras dos siguen en la papelera (" + (no ?? "ok") + ")", no == null && File.Exists(x) && !File.Exists(y) && !File.Exists(z) && RocolaOsPapeleraMusica.Lista(new[] { raiz }).Count == 2);
            string pap = Path.Combine(raiz, RocolaOsPapeleraMusica.Carpeta);
            Si("18: no vale lo que no esta directo en una papelera de la musica (otra carpeta, el diario, una subcarpeta, «..», otra raiz)",
                !RocolaOsPapeleraMusica.DeRuta(y, new[] { raiz }, out r, out n) && !RocolaOsPapeleraMusica.DeRuta(Path.Combine(pap, RocolaOsPapeleraMusica.ArchivoDiario), new[] { raiz }, out r, out n)
                && !RocolaOsPapeleraMusica.DeRuta(Path.Combine(pap, "sub", "a.mp3"), new[] { raiz }, out r, out n) && !RocolaOsPapeleraMusica.DeRuta(pap + "/../Banda/Disco/02 Y.mp3", new[] { raiz }, out r, out n)
                && !RocolaOsPapeleraMusica.DeRuta(py.Ruta, new[] { "/otra/raiz" }, out r, out n) && !RocolaOsPapeleraMusica.DeRuta("", new[] { raiz }, out r, out n) && !RocolaOsPapeleraMusica.DeRuta(null, new[] { raiz }, out r, out n));
        }

        // ================================================================== X10: esconder y devolver
        private static void Esconder()
        {
            DateTime t = new DateTime(2026, 12, 15, 5, 20, 0);
            string c = "/m/Otra Banda/02 Tema 2.mp3";
            Si("esconder: una cancion", RocolaOsAliasEsconder.Esconde('c', c, "Tema 2", "Otra Banda", t));
            Si("esconder: dos veces la misma no se repite", !RocolaOsAliasEsconder.Esconde('c', c, "Tema 2", "Otra Banda", t) && RocolaOsAliasEsconder.Escondidas().Count == 1);
            Si("esconder: un disco y una de Spotify", RocolaOsAliasEsconder.Esconde('d', "/m/Larga Duracion - Disco Largo", "Disco Largo", "Larga Duracion", t) && RocolaOsAliasEsconder.Esconde('s', "spotify:track:0123456789abcdefghijkl", "Una", "Alguien", t));
            RocolaOsAliasEsconder.Recarga();
            Si("esconder: se lee igual al abrir otra vez (las tres en «Cosas escondidas»)", RocolaOsAliasEsconder.Escondidas().Count == 3 && File.ReadAllText(RocolaOsDueno.Datos(RocolaOsAliasEsconder.ArchivoEscondidas)).Contains("E|c|" + c + "|2026-12-15|Tema 2|Otra Banda"));
            RocolaOsEscondida e = RocolaOsAliasEsconder.Devuelve('c', c);
            Si("devolver: la cancion sale de la lista", e != null && e.Titulo == "Tema 2" && RocolaOsAliasEsconder.Escondidas().Count == 2 && !RocolaOsAliasEsconder.Escondidas().Exists(x => x.Ref == c));
            Si("devolver: lo que no esta escondido no hace nada", RocolaOsAliasEsconder.Devuelve('c', c) == null);
            RocolaOsAliasEsconder.Devuelve('d', "/m/Larga Duracion - Disco Largo"); RocolaOsAliasEsconder.Devuelve('s', "spotify:track:0123456789abcdefghijkl");
            Si("devolver: queda vacia", RocolaOsAliasEsconder.Escondidas().Count == 0);
            // (FAB2, 16-12-2026) la declaracion, no el valor vivo: esta orden tambien corre sin ROCOLA_OS (dueno55/prueba.sh, escena logica)
            foreach (string k in new[] { RocolaOsDueno.KRespaldo, RocolaOsDueno.KSemana, RocolaOsDueno.KRevisa, RocolaOsDueno.KEsconder })
            {
                RocolaOsClave cf = RocolaOs.ClaveDe(k);
                Si("de fabrica (FAB2): la clave " + k + " declarada en 1", cf != null && cf.DeFabrica == "1");
            }
            if (RocolaOs.Activo && RocolaOs.Encendida(RocolaOsDueno.Funcion)) Si("de fabrica (FAB2): «esconder» encendido sin nada guardado", RocolaOsDueno.Esconder);
            RocolaOs.PonAjuste(RocolaOsDueno.KEsconder, "0");
            Si("apagado: sin la clave «esconder» nada se esconde (con todo apagado)", !RocolaOsDueno.Esconder && !RocolaOsAliasEsconder.Cancion(c) && !RocolaOsAliasEsconder.Disco("/m/x"));
        }

        // ================================================================== X8: la semana
        private static void Semana(string dir)
        {
            RocolaOsSemanaMonedas.ReiniciaParaPrueba(Path.Combine(dir, "semana"));
            Directory.CreateDirectory(Path.Combine(dir, "semana"));
            // miercoles 16 de diciembre a las 10 de la noche: la semana va del lunes 14 al domingo 20
            DateTime ahora = new DateTime(2026, 12, 16, 22, 0, 0);
            RocolaOsSemanaMonedas.Moneda(new DateTime(2026, 12, 14, 21, 15, 0), 2);
            RocolaOsSemanaMonedas.Moneda(new DateTime(2026, 12, 14, 23, 40, 0), 3);
            RocolaOsSemanaMonedas.Moneda(new DateTime(2026, 12, 15, 0, 30, 0), 6);    // de madrugada: cuenta para la noche del lunes
            RocolaOsSemanaMonedas.Moneda(new DateTime(2026, 12, 15, 23, 5, 0), 4);
            RocolaOsSemanaMonedas.Moneda(new DateTime(2026, 12, 8, 22, 0, 0), 50);    // la semana pasada: no entra en las horas
            RocolaOsSemanaMonedas.Guarda(true);
            Dictionary<string, int> porDia = new Dictionary<string, int> { { "2026-12-14", 11 }, { "2026-12-15", 4 }, { "2026-12-07", 5 }, { "2026-12-08", 50 } };
            string j = RocolaOsSemanaMonedas.Json(ahora, porDia);
            Si("semana: total 15 contra 55 de la semana pasada", j.Contains("\"total\":15,\"pasada\":55") && j.Contains("\"sube\":false"));
            Si("semana: de lunes a domingo, hoy es el miercoles", j.Contains("{\"l\":\"L\",\"a\":11,\"p\":5,\"hoy\":false}") && j.Contains("{\"l\":\"M\",\"a\":4,\"p\":50,\"hoy\":false}") && j.Contains("\"hoy\":true}") && j.Split("\"l\":").Length == 8);
            Si("semana: la hora pico es de 23:00 a 00:00 con 7", j.Contains("\"pico\":\"23:00 a 00:00\"") && j.Contains("\"picoN\":7"));
            Si("semana: las horas van de la primera a la ultima con monedas, en el orden de la noche", j.Contains("\"horas\":[{\"h\":21,\"n\":2,\"pico\":false},{\"h\":22,\"n\":0,\"pico\":false},{\"h\":23,\"n\":7,\"pico\":true},{\"h\":0,\"n\":6,\"pico\":false}]"));
            RocolaOsSemanaMonedas.ReiniciaParaPrueba(Path.Combine(dir, "semana"));
            Si("semana: las horas se guardan y se leen igual", RocolaOsSemanaMonedas.Horas("2026-12-14") != null && RocolaOsSemanaMonedas.Horas("2026-12-14")[0] == 6 && RocolaOsSemanaMonedas.Horas("2026-12-14")[23] == 3);
            Si("semana: no dice lo mas pedido", !j.Contains("pedid"));
            RocolaOsSemanaMonedas.ReiniciaParaPrueba(null);
        }
    }
}
