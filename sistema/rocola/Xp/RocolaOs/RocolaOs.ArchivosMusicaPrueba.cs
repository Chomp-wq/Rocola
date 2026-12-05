// ROCOLA OS (2-12-2026, la segunda obra de mejoras): LAS CUENTAS DE «COPIAR A LA MUSICA DE LA ROCOLA» (RocolaOs.ArchivosMusica.cs), dentro de la orden
// rocola-xp --prueba-archivos (la llama RocolaOsArchivosPrueba.Corre). Todo en carpetas de la prueba: «USB» y «disco de la musica» son carpetas dentro de la carpeta
// de datos de la prueba; lo de FUERA no se toca (la prueba lo comprueba).
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Rocola
{
    internal static partial class RocolaOsArchivosPrueba
    {
        private static string Hash(string r) { using (SHA256 h = SHA256.Create()) return Convert.ToHexString(h.ComputeHash(File.ReadAllBytes(r))); }
        private static void Pon(string ruta, int bytes, byte relleno = 7) { Directory.CreateDirectory(Path.GetDirectoryName(ruta)); byte[] b = new byte[bytes]; for (int i = 0; i < bytes; i++) b[i] = (byte)(relleno + i * 31); File.WriteAllBytes(ruta, b); }
        private static int CuentaParte(string raiz) { int n = 0; foreach (string f in Directory.EnumerateFiles(raiz, "*", SearchOption.AllDirectories)) if (f.EndsWith(RocolaOsMusicaUsb.Parte, StringComparison.Ordinal)) n++; return n; }
        private static List<string> Rels(RocolaOsMusicaPlan p) { List<string> l = new List<string>(); foreach (RocolaOsMusicaItem i in p.Items) l.Add(i.Rel); return l; }
        private static long TamanoPlan(RocolaOsMusicaPlan p, string relEnDestino)
        {
            foreach (RocolaOsMusicaItem i in p.Items) if (i.Rel.EndsWith(relEnDestino.Replace('\\', '/'), StringComparison.Ordinal)) return i.Tamano;
            return -1;
        }

        private static void Musica(string d0, string f0)
        {
            string baseM = Path.Combine(d0, "musica-prueba");
            try { Directory.Delete(baseM, true); } catch { }
            Directory.CreateDirectory(baseM);
            string u0 = Path.Combine(baseM, "usb"), m0 = Path.Combine(baseM, "musica");
            Directory.CreateDirectory(u0); Directory.CreateDirectory(m0);
            string ur = RocolaOsArchivos.Real(u0), mr = RocolaOsArchivos.Real(m0);
            RocolaOsRaiz usb = new RocolaOsRaiz { Nombre = "usb", Ruta = ur, Clave = ur };
            string err;

            // ---- los nombres ----
            Si("Sanea: «a:b?c*.mp3» -> «a_b_c_.mp3»; «CON» y «nul.txt» se apartan; punto y espacio al final fuera; vacio -> «_»",
                RocolaOsMusicaUsb.Sanea("a:b?c*.mp3") == "a_b_c_.mp3" && RocolaOsMusicaUsb.Sanea("CON") == "_CON" && RocolaOsMusicaUsb.Sanea("nul.txt") == "_nul.txt" && RocolaOsMusicaUsb.Sanea("Aux .mp3") == "_Aux .mp3"
                && RocolaOsMusicaUsb.Sanea("Mr. Big. ") == "Mr. Big" && RocolaOsMusicaUsb.Sanea("  x ") == "x" && RocolaOsMusicaUsb.Sanea("") == "_" && RocolaOsMusicaUsb.Sanea("...") == "_" && RocolaOsMusicaUsb.Sanea("a\tb|c\"d") == "a_b_c_d");
            Si("Sanea: los acentos, la eñe y el emoji se quedan; una mitad de pareja de sustitutos suelta -> «_»", RocolaOsMusicaUsb.Sanea("Canción ñandú 🎵.mp3") == "Canción ñandú 🎵.mp3" && RocolaOsMusicaUsb.Sanea("a\ud800b") == "a_b");
            string largo = new string('x', 300) + ".mp3", sl = RocolaOsMusicaUsb.Sanea(largo);
            Si("Sanea: 300 letras -> 120 con su «.mp3» (Windows XP no pasa de 260 en la ruta entera)", sl.Length == RocolaOsMusicaUsb.LargoMax && sl.EndsWith(".mp3", StringComparison.Ordinal));
            string emojis = string.Concat(System.Linq.Enumerable.Repeat("🎵", 100)) + ".mp3", se = RocolaOsMusicaUsb.Sanea(emojis);
            Si("Sanea: un corte que cae a mitad de un emoji lo deja entero (sin sustituto huerfano)", se.Length <= RocolaOsMusicaUsb.LargoMax && !char.IsHighSurrogate(se[se.Length - 5]) && se.EndsWith(".mp3", StringComparison.Ordinal));
            Si("ConNumero: «a.mp3» -> «a (2).mp3»; sin extension y con un solo punto al principio", RocolaOsMusicaUsb.ConNumero("a.mp3", 2) == "a (2).mp3" && RocolaOsMusicaUsb.ConNumero("sin", 3) == "sin (3)" && RocolaOsMusicaUsb.ConNumero(".oculto", 2) == ".oculto (2)");
            Si("Tipo: mp3 y wav canciones (con mayusculas), jpg jpeg png bmp caratulas, lrc letra; mp4, txt, exe, m4a nada",
                RocolaOsMusicaUsb.Tipo("A.MP3") == 1 && RocolaOsMusicaUsb.Tipo("a.Wav") == 1 && RocolaOsMusicaUsb.Tipo("cover.JPG") == 2 && RocolaOsMusicaUsb.Tipo("x.jpeg") == 2 && RocolaOsMusicaUsb.Tipo("x.png") == 2
                && RocolaOsMusicaUsb.Tipo("x.bmp") == 2 && RocolaOsMusicaUsb.Tipo("x.lrc") == 3 && RocolaOsMusicaUsb.Tipo("v.mp4") == 0 && RocolaOsMusicaUsb.Tipo("n.txt") == 0 && RocolaOsMusicaUsb.Tipo("p.exe") == 0 && RocolaOsMusicaUsb.Tipo("a.m4a") == 0 && RocolaOsMusicaUsb.Tipo("mp3") == 0);
            // el nombre libre
            Dictionary<string, long> ex = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            bool ya; string nl = RocolaOsMusicaUsb.NombreLibre(ex, "a.mp3", 100, out ya);
            Si("NombreLibre: nada en la carpeta -> el mismo nombre", nl == "a.mp3" && !ya);
            ex["a.mp3"] = 100; nl = RocolaOsMusicaUsb.NombreLibre(ex, "a.mp3", 100, out ya);
            Si("NombreLibre: el mismo nombre y el mismo tamano -> ya esta (se salta)", nl == "a.mp3" && ya);
            nl = RocolaOsMusicaUsb.NombreLibre(ex, "A.MP3", 100, out ya);
            Si("NombreLibre: sin mirar mayusculas (A.MP3 contra a.mp3) -> ya esta", ya);
            nl = RocolaOsMusicaUsb.NombreLibre(ex, "a.mp3", 200, out ya);
            Si("NombreLibre: mismo nombre y otro tamano -> «a (2).mp3»", nl == "a (2).mp3" && !ya);
            ex["a (2).mp3"] = 200; nl = RocolaOsMusicaUsb.NombreLibre(ex, "a.mp3", 200, out ya);
            Si("NombreLibre: y repetir la copia: «a (2).mp3» ya es igual -> se salta, no hay «(3)»", nl == "a (2).mp3" && ya);
            nl = RocolaOsMusicaUsb.NombreLibre(ex, "a.mp3", 300, out ya);
            Si("NombreLibre: un tercer tamano -> «a (3).mp3»", nl == "a (3).mp3" && !ya);
            ex["b.mp3"] = -1; nl = RocolaOsMusicaUsb.NombreLibre(ex, "b.mp3", 5, out ya);
            Si("NombreLibre: si «b.mp3» es una carpeta -> «b (2).mp3» (nunca se pisa)", nl == "b (2).mp3" && !ya);
            Dictionary<string, long> lleno = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase); lleno["z.mp3"] = 1;
            for (int i = 2; i <= 99; i++) lleno["z (" + i + ").mp3"] = 1;
            Si("NombreLibre: 99 ocupados con otro tamano -> null (no hay nombre)", RocolaOsMusicaUsb.NombreLibre(lleno, "z.mp3", 5, out ya) == null);

            // ---- el destino ----
            string rwDisco = "x / ext4 rw,relatime 0 0", roDisco = "y " + mr.Replace(" ", "\\040") + " ntfs3 ro,noatime 0 0";
            string pt;
            Si("EscribibleEn: un montaje rw si, uno ro no, el de punto mas largo manda; sin datos de montajes se supone que si",
                RocolaOsMusicaUsb.EscribibleEn(mr, new[] { rwDisco }, out pt) && pt == "/" && !RocolaOsMusicaUsb.EscribibleEn(mr, new[] { rwDisco, roDisco }, out pt) && pt == mr
                && RocolaOsMusicaUsb.EscribibleEn(mr + "/Los Bukis", new[] { rwDisco, "z " + mr + "/Los\\040Bukis ext4 rw 0 0", roDisco }, out pt) && RocolaOsMusicaUsb.EscribibleEn(mr, new string[0], out pt));
            string mot;
            string des = RocolaOsMusicaUsb.Destino(new[] { mr }, new[] { rwDisco }, out mot);
            Si("Destino: la carpeta de musica en un disco con escritura es ella misma", des == mr && mot == null);
            des = RocolaOsMusicaUsb.Destino(new[] { mr }, new[] { rwDisco, roDisco }, out mot);
            Si("Destino: una sola raiz y de solo lectura -> nada y el motivo («solo lectura»)", des == null && mot != null && mot.Contains("solo lectura"));
            string otro = Path.Combine(baseM, "otro"); Directory.CreateDirectory(otro); string orl = RocolaOsArchivos.Real(otro);
            des = RocolaOsMusicaUsb.Destino(new[] { mr, orl }, new[] { rwDisco, roDisco }, out mot);
            Si("Destino: con dos, la primera que se puede escribir (la de solo lectura se salta)", des == orl && mot == null);
            des = RocolaOsMusicaUsb.Destino(new[] { orl }, new[] { rwDisco, "w " + orl + " ntfs3 rw,noatime 0 0" }, out mot);
            Si("Destino: si la raiz es un disco entero (un punto de montaje), va a su carpeta «musica»", des == orl + "/musica" && mot == null);
            des = RocolaOsMusicaUsb.Destino(new string[0], new[] { rwDisco }, out mot);
            Si("Destino: sin ninguna carpeta de musica -> nada y el motivo", des == null && mot != null && mot.Contains("ninguna carpeta"));
            Directory.Delete(otro);

            // ---- lo que se copia: una USB con de todo ----
            string usbm = Path.Combine(u0, "Los Bukis");
            Pon(Path.Combine(usbm, "Disco Uno", "01 Tema: uno.mp3"), 700000, 1); Pon(Path.Combine(usbm, "Disco Uno", "02 Tema dos.wav"), 400000, 2);
            Pon(Path.Combine(usbm, "Disco Uno", "portada.jpg"), 3000, 3); Pon(Path.Combine(usbm, "Disco Uno", "01 Tema: uno.lrc"), 500, 4);
            Pon(Path.Combine(usbm, "Disco Uno", "notas.txt"), 100, 5); Pon(Path.Combine(usbm, "Disco Uno", "video.mp4"), 5000, 6);
            Pon(Path.Combine(usbm, "Disco Uno", "._01 Tema: uno.mp3"), 4096, 7); Pon(Path.Combine(usbm, "Disco Uno", "vacio.mp3"), 0);
            Pon(Path.Combine(usbm, ".Trashes", "borrada.mp3"), 1000, 8); Pon(Path.Combine(usbm, "System Volume Information", "x.mp3"), 1000, 9);
            Pon(Path.Combine(usbm, "Disco Dos", "01 Otra.mp3"), 600000, 10); Pon(Path.Combine(usbm, "01 Suelta.mp3"), 300000, 11);
            Pon(Path.Combine(u0, "Suelta Raiz.mp3"), 200000, 12);
            File.CreateSymbolicLink(Path.Combine(usbm, "enlace.mp3"), Path.Combine(f0, "secreto.txt"));
            File.CreateSymbolicLink(Path.Combine(usbm, "enlace-carpeta"), f0);
            RocolaOsMusicaPlan plan = RocolaOsMusicaUsb.ArmaPlan(usb, usbm, true, mr, out err);
            List<string> rels = plan != null ? Rels(plan) : new List<string>();
            Si("ArmaPlan de «Los Bukis»: 4 canciones y 2 de caratula o letra, con su forma (artista/disco), los nombres limpios y en orden: " + string.Join(" | ", rels),
                plan != null && plan.Canciones == 4 && plan.Otros == 2 && plan.Nombre == "Los Bukis" && string.Join("|", rels) ==
                "Los Bukis/01 Suelta.mp3|Los Bukis/Disco Dos/01 Otra.mp3|Los Bukis/Disco Uno/01 Tema_ uno.lrc|Los Bukis/Disco Uno/01 Tema_ uno.mp3|Los Bukis/Disco Uno/02 Tema dos.wav|Los Bukis/Disco Uno/portada.jpg");
            Si("ArmaPlan: no copia lo oculto (._, .Trashes), ni «System Volume Information», ni vacios, ni txt, ni videos (se cuentan), ni los enlaces (se cuentan: " + (plan != null ? plan.Enlaces : -1) + ")",
                plan != null && plan.Enlaces == 2 && plan.Ignorados >= 6 && !rels.Exists(x => x.Contains("Trashes") || x.Contains("System") || x.Contains("enlace") || x.Contains("video") || x.Contains("notas") || x.Contains("vacio") || x.Contains("._")));
            Si("ArmaPlan: los bytes son la suma de lo que se copia (" + (plan != null ? plan.Bytes : -1) + ")", plan != null && plan.Bytes == 700000 + 400000 + 3000 + 500 + 600000 + 300000);
            RocolaOsMusicaPlan p1 = RocolaOsMusicaUsb.ArmaPlan(usb, Path.Combine(usbm, "Disco Dos", "01 Otra.mp3"), false, mr, out err);
            Si("ArmaPlan de una cancion sola: cae en una carpeta con el nombre de la que la tenia («Disco Dos»)", p1 != null && p1.Items.Count == 1 && p1.Items[0].Rel == "Disco Dos/01 Otra.mp3" && p1.Nombre == "Disco Dos");
            RocolaOsMusicaPlan p2 = RocolaOsMusicaUsb.ArmaPlan(usb, Path.Combine(u0, "Suelta Raiz.mp3"), false, mr, out err);
            Si("ArmaPlan de una cancion de la raiz de la USB: «Música de la USB»", p2 != null && p2.Items.Count == 1 && p2.Items[0].Rel == "Música de la USB/Suelta Raiz.mp3");
            Si("ArmaPlan: la memoria entera NO; algo de fuera NO; un archivo que no es musica -> plan vacio",
                RocolaOsMusicaUsb.ArmaPlan(usb, ur, true, mr, out err) == null && err != null && RocolaOsMusicaUsb.ArmaPlan(usb, f0, true, mr, out err) == null
                && RocolaOsMusicaUsb.ArmaPlan(usb, Path.Combine(usbm, "Disco Uno", "notas.txt"), false, mr, out err).Items.Count == 0);
            Si("ArmaPlan: por el enlace de la USB que sale a FUERA no se arma nada", RocolaOsMusicaUsb.ArmaPlan(usb, Path.Combine(usbm, "enlace-carpeta"), true, mr, out err) == null);

            // ---- la copia entera: juntar con lo que ya hay ----
            // en el disco de la musica ya esta «los bukis» (en minusculas) con «Disco UNO» y dos archivos de ahi: uno igual y uno con otro tamano
            string yaD = Path.Combine(m0, "los bukis", "Disco UNO");
            Directory.CreateDirectory(yaD);
            File.Copy(Path.Combine(usbm, "Disco Uno", "02 Tema dos.wav"), Path.Combine(yaD, "02 Tema dos.wav"));
            Pon(Path.Combine(yaD, "01 Tema_ uno.mp3"), 123456, 99);   // mismo nombre, otro tamano: no se pisa
            Pon(Path.Combine(m0, "Otro Artista", "01 Mia.mp3"), 5000, 55);
            string h1 = Hash(Path.Combine(yaD, "01 Tema_ uno.mp3")), h2 = Hash(Path.Combine(yaD, "02 Tema dos.wav")), h3 = Hash(Path.Combine(m0, "Otro Artista", "01 Mia.mp3"));
            plan = RocolaOsMusicaUsb.ArmaPlan(usb, usbm, true, mr, out err);
            RocolaOsMusicaUsb.Contra(plan);
            Si("Contra: de las 4 canciones y 2 de caratula o letra, YA ESTA 1 (la wav igual); faltan 3 y 2 (" + plan.CancionesPorCopiar + "/" + plan.OtrosPorCopiar + ")",
                plan.YaEstan == 1 && plan.CancionesPorCopiar == 3 && plan.OtrosPorCopiar == 2 && plan.BytesPorCopiar == plan.Bytes - 400000);
            RocolaOsMusicaCopia c = new RocolaOsMusicaCopia(plan);
            c.Corre();
            Si("Copia: copiadas 3 canciones y 2 de caratula o letra, 1 ya estaba, sin fallos ni parada: «" + c.Resumen + "»", c.Copiadas == 3 && c.OtrosCopiados == 2 && c.YaEstaban == 1 && c.Fallos.Count == 0 && c.Parada == null && !c.Cancelada);
            Si("Copia: el resumen dice «Copiadas 3 canciones (y 2 carátulas y letras). 1 ya estaba.»", c.Resumen == "Copiadas 3 canciones (y 2 carátulas y letras). 1 ya estaba.");
            string[] raizes = Directory.GetDirectories(m0);
            Si("Copia: se JUNTO con «los bukis» y «Disco UNO» (sin mirar mayusculas): ni «Los Bukis» ni «Disco Uno» nuevos (carpetas en la musica: " + string.Join(", ", Array.ConvertAll(raizes, Path.GetFileName)) + ")",
                raizes.Length == 2 && Directory.Exists(Path.Combine(m0, "los bukis")) && !Directory.Exists(Path.Combine(m0, "Los Bukis")) && Directory.GetDirectories(Path.Combine(m0, "los bukis")).Length == 2
                && !Directory.Exists(Path.Combine(m0, "los bukis", "Disco Uno")));
            Si("Copia: lo que ya estaba no se toco (el mismo contenido: el de otro tamano y el igual; ni lo de otro artista)",
                Hash(Path.Combine(yaD, "01 Tema_ uno.mp3")) == h1 && Hash(Path.Combine(yaD, "02 Tema dos.wav")) == h2 && Hash(Path.Combine(m0, "Otro Artista", "01 Mia.mp3")) == h3);
            Si("Copia: el mismo nombre con otro tamano quedo «(2)» y es igual al de la USB", File.Exists(Path.Combine(yaD, "01 Tema_ uno (2).mp3")) && Hash(Path.Combine(yaD, "01 Tema_ uno (2).mp3")) == Hash(Path.Combine(usbm, "Disco Uno", "01 Tema: uno.mp3")));
            Si("Copia: las nuevas son iguales a las de la USB (la suelta, el otro disco, la caratula y la letra con el nombre limpio)",
                Hash(Path.Combine(m0, "los bukis", "01 Suelta.mp3")) == Hash(Path.Combine(usbm, "01 Suelta.mp3")) && Hash(Path.Combine(m0, "los bukis", "Disco Dos", "01 Otra.mp3")) == Hash(Path.Combine(usbm, "Disco Dos", "01 Otra.mp3"))
                && Hash(Path.Combine(yaD, "portada.jpg")) == Hash(Path.Combine(usbm, "Disco Uno", "portada.jpg")) && Hash(Path.Combine(yaD, "01 Tema_ uno.lrc")) == Hash(Path.Combine(usbm, "Disco Uno", "01 Tema: uno.lrc")));
            Si("Copia: no quedo ningun «.parte» y no se copio lo que no es musica (notas, video, ._, Trashes, vacio)", CuentaParte(m0) == 0 && !File.Exists(Path.Combine(yaD, "notas.txt")) && !File.Exists(Path.Combine(yaD, "video.mp4"))
                && !File.Exists(Path.Combine(yaD, "._01 Tema_ uno.mp3")) && !Directory.Exists(Path.Combine(m0, "los bukis", ".Trashes")) && !File.Exists(Path.Combine(yaD, "vacio.mp3")));
            Si("Copia: avisa a la biblioteca (hay musica copiada por ver)", RocolaOsMusicaCopia.PorEscanear);
            RocolaOsMusicaCopia.PorEscanear = false;
            // repetir la copia: nada nuevo, nada duplicado
            plan = RocolaOsMusicaUsb.ArmaPlan(usb, usbm, true, mr, out err); RocolaOsMusicaUsb.Contra(plan);
            Si("Contra otra vez: todo ya esta (4 canciones, nada que copiar)", plan.YaEstan == 4 && plan.CancionesPorCopiar == 0 && plan.OtrosPorCopiar == 0 && plan.BytesPorCopiar == 0);
            c = new RocolaOsMusicaCopia(plan); c.Corre();
            Si("Copiar de nuevo: no copia nada, 4 ya estaban, no hay «(3)» ni nada nuevo: «" + c.Resumen + "»",
                c.Copiadas == 0 && c.OtrosCopiados == 0 && c.YaEstaban == 4 && !File.Exists(Path.Combine(yaD, "01 Tema_ uno (3).mp3")) && Directory.GetFiles(yaD).Length == 5 && !RocolaOsMusicaCopia.PorEscanear);

            // ---- un archivo con el nombre de una carpeta, un enlace en el destino que sale, y el destino que aun no existe ----
            string m1 = Path.Combine(baseM, "musica2"); Directory.CreateDirectory(m1); string m1r = RocolaOsArchivos.Real(m1);
            File.WriteAllText(Path.Combine(m1, "Los Bukis"), "un archivo con nombre de carpeta");
            plan = RocolaOsMusicaUsb.ArmaPlan(usb, usbm, true, m1r, out err); RocolaOsMusicaUsb.Contra(plan);
            c = new RocolaOsMusicaCopia(plan); c.Corre();
            Si("Un ARCHIVO con el nombre de la carpeta: no se pisa ni se copia nada, cada una falla diciendo por que (" + c.Fallos.Count + " fallos)", c.Copiadas == 0 && c.Fallos.Count >= 1 && c.Fallos[0].Contains("ya hay un archivo")
                && File.ReadAllText(Path.Combine(m1, "Los Bukis")) == "un archivo con nombre de carpeta" && CuentaParte(m1) == 0);
            File.Delete(Path.Combine(m1, "Los Bukis"));
            File.CreateSymbolicLink(Path.Combine(m1, "Los Bukis"), f0);
            plan = RocolaOsMusicaUsb.ArmaPlan(usb, usbm, true, m1r, out err); RocolaOsMusicaUsb.Contra(plan);
            c = new RocolaOsMusicaCopia(plan); c.Corre();
            Si("Una carpeta de la musica que es un ENLACE a FUERA: no se escribe a traves de el (FUERA sigue con 1 archivo)", c.Copiadas == 0 && c.Fallos.Count >= 1 && Directory.GetFileSystemEntries(f0).Length == 1);
            File.Delete(Path.Combine(m1, "Los Bukis"));
            string nueva = Path.Combine(baseM, "musica3", "dentro");
            plan = RocolaOsMusicaUsb.ArmaPlan(usb, Path.Combine(usbm, "Disco Dos"), true, nueva, out err); RocolaOsMusicaUsb.Contra(plan);
            c = new RocolaOsMusicaCopia(plan); c.Corre();
            Si("El destino que aun no existe se crea; «Disco Dos» cae en su carpeta (" + c.Resumen + ")", c.Copiadas == 1 && File.Exists(Path.Combine(nueva, "Disco Dos", "01 Otra.mp3")));
            RocolaOsMusicaCopia.PorEscanear = false;

            // ---- el sitio: durante la copia ----
            string m2 = Path.Combine(baseM, "musica4"); string m2r = Directory.CreateDirectory(m2).FullName;
            plan = RocolaOsMusicaUsb.ArmaPlan(usb, usbm, true, m2r, out err); RocolaOsMusicaUsb.Contra(plan);
            Environment.SetEnvironmentVariable("ROCOLA_ARCHIVOS_MUSICA_LIBRE", "5000000");
            c = new RocolaOsMusicaCopia(plan); c.Corre();
            Environment.SetEnvironmentVariable("ROCOLA_ARCHIVOS_MUSICA_LIBRE", null);
            Si("Sin sitio (quedan 5 MB, la mas chica pesa 300 KB y se dejan 16 MB): se para antes de escribir, lo dice y no copia nada (" + c.Parada + ")",
                c.Parada != null && c.Parada.Contains("llenando") && c.Copiadas == 0 && Directory.GetFiles(m2, "*", SearchOption.AllDirectories).Length == 0);
            // el disco se llena a media copia (simulado: tras 1 000 000 bytes escritos)
            Environment.SetEnvironmentVariable("ROCOLA_ARCHIVOS_MUSICA_LLENA", "1000000");
            c = new RocolaOsMusicaCopia(plan); c.Corre();
            Environment.SetEnvironmentVariable("ROCOLA_ARCHIVOS_MUSICA_LLENA", null);
            Si("El disco se llena a media copia: se paro y dijo «se llenó»; lo copiado antes se queda, el archivo a medias se quito, ningun «.parte» (copiadas " + c.Copiadas + "; " + c.Parada + ")",
                c.Parada != null && c.Parada.Contains("llenó") && CuentaParte(m2) == 0 && c.Copiadas >= 1 && c.Copiadas < 4 && c.Resumen.Contains("Se paró"));
            bool completos = true;
            foreach (string f in Directory.EnumerateFiles(m2, "*", SearchOption.AllDirectories))
                if (new FileInfo(f).Length != TamanoPlan(plan, f.Substring(m2.Length + 1))) completos = false;
            Si("   lo que quedo en la musica esta entero (cada archivo mide lo de la USB)", completos && Directory.GetFiles(m2, "*", SearchOption.AllDirectories).Length >= 1);

            // ---- cancelar a la mitad ----
            string m3 = Path.Combine(baseM, "musica5"); string m3r = Directory.CreateDirectory(m3).FullName;
            plan = RocolaOsMusicaUsb.ArmaPlan(usb, usbm, true, m3r, out err); RocolaOsMusicaUsb.Contra(plan);
            c = new RocolaOsMusicaCopia(plan);
            c.PruebaTrozo = x => { if (x.BytesHechos >= 400000) x.Cancela = true; };   // (como si se pulsara «Cancelar» a mitad de la segunda cancion)
            c.Corre();
            Si("Cancelar a la mitad: queda «Cancelada», lo hecho se queda, el que iba a medias se quita (sin «.parte») y no se copio todo (copiadas " + c.Copiadas + " de 4: «" + c.Resumen + "»)",
                c.Cancelada && c.Termino && CuentaParte(m3) == 0 && c.Copiadas < 4 && c.Resumen.StartsWith("Cancelada.", StringComparison.Ordinal));
            Si("   lo copiado antes de cancelar esta completo y cuenta lo mismo que el resumen", Directory.GetFiles(m3, "*", SearchOption.AllDirectories).Length == c.Copiadas + c.OtrosCopiados);
            RocolaOsMusicaCopia.PorEscanear = false;

            // ---- la USB se va a media copia ----
            string usbx = Path.Combine(baseM, "usbx"); Directory.CreateDirectory(usbx);
            Pon(Path.Combine(usbx, "Disco", "01.mp3"), 600000, 21); Pon(Path.Combine(usbx, "Disco", "02.mp3"), 600000, 22); Pon(Path.Combine(usbx, "Disco", "03.mp3"), 600000, 23);
            RocolaOsRaiz usb2 = new RocolaOsRaiz { Nombre = "usbx", Ruta = RocolaOsArchivos.Real(usbx), Clave = "x" };
            string m4 = Path.Combine(baseM, "musica6"); string m4r = Directory.CreateDirectory(m4).FullName;
            plan = RocolaOsMusicaUsb.ArmaPlan(usb2, Path.Combine(usbx, "Disco"), true, m4r, out err); RocolaOsMusicaUsb.Contra(plan);
            c = new RocolaOsMusicaCopia(plan);
            bool movida = false;
            c.PruebaTrozo = x => { if (!movida && x.BytesHechos >= 100000) { movida = true; Directory.Move(usbx, usbx + "-quitada"); } };   // «se saca la memoria»: su carpeta ya no esta
            c.Corre();
            Si("La USB se va a media copia: se paro y dijo «La memoria USB se quitó»; sin «.parte» y sin archivos a medias (" + c.Parada + ")",
                c.Parada != null && c.Parada.Contains("USB se quitó") && CuentaParte(m4) == 0 && c.Copiadas < 3 && c.Resumen.Contains("Se paró"));
            RocolaOsMusicaCopia.PorEscanear = false;

            // ---- canciones marcadas y el lugar «Música de la rocola» (AR, 4-12-2026) ----
            string um = Path.Combine(ur, "Los Cuervos"); Pon(Path.Combine(um, "uno.mp3"), 3000); Pon(Path.Combine(um, "dos.wav"), 2000); Pon(Path.Combine(um, "nota.txt"), 50); Pon(Path.Combine(ur, "raiz.mp3"), 1000);
            RocolaOsMusicaPlan pm = RocolaOsMusicaUsb.ArmaPlanMarcadas(usb, new List<string> { Path.Combine(um, "uno.mp3"), Path.Combine(um, "dos.wav"), Path.Combine(um, "nota.txt") }, mr, out err);
            Si("Marcadas: dos canciones y un .txt -> 2 canciones, 1 ignorado, en la carpeta «Los Cuervos»", pm != null && err == null && pm.Canciones == 2 && pm.Ignorados == 1 && pm.Nombre == "Los Cuervos" && Rels(pm).Contains("Los Cuervos/uno.mp3"));
            pm = RocolaOsMusicaUsb.ArmaPlanMarcadas(usb, new List<string> { Path.Combine(ur, "raiz.mp3") }, mr, out err);
            Si("Marcadas: una de la raiz de la memoria cae en «Música de la USB»", pm != null && pm.Nombre == "Música de la USB" && Rels(pm)[0] == "Música de la USB/raiz.mp3");
            pm = RocolaOsMusicaUsb.ArmaPlanMarcadas(usb, new List<string> { Path.Combine(f0, "secreto.txt") }, mr, out err);
            Si("Marcadas: un archivo de FUERA de la memoria no entra (se ignora)", pm != null && pm.Items.Count == 0 && pm.Ignorados == 1);
            Si("Marcadas: lo que no es de una USB se rechaza", RocolaOsMusicaUsb.ArmaPlanMarcadas(new RocolaOsRaiz { Nombre = "x", Ruta = mr, Clave = mr, Tipo = RocolaOsArchivos.TDatos }, new List<string>(), mr, out err) == null && err != null);
            string rm = RocolaOsMusicaUsb.RaizParaMirar(new List<string> { m0 }, new string[0]);
            Si("RaizParaMirar: con una carpeta de musica la ensena; sin ninguna, null", rm == mr && RocolaOsMusicaUsb.RaizParaMirar(new List<string>(), new string[0]) == null);

            // ---- revision 51: el diario del «.parte» (D1, D8), la carpeta «musica» (D7) y el sync de la copia (D3) ----
            string pd = Path.Combine(m0, "Disco"); Directory.CreateDirectory(pd);
            string pBueno = Path.Combine(pd, "a.mp3" + RocolaOsMusicaUsb.Parte), pOtro = Path.Combine(pd, "b.mp3" + RocolaOsMusicaUsb.Parte);
            File.WriteAllText(pBueno, "x"); File.WriteAllText(pOtro, "y");
            List<string> raicesM = new List<string> { m0 };
            RocolaOsMusicaUsb.ApuntaParte(pBueno);
            Si("D1: el diario se escribe entero (con su salto de linea) y sin temporal que sobre", File.ReadAllText(RocolaOsMusicaUsb.Diario) == pBueno + "\n" && !File.Exists(RocolaOsMusicaUsb.Diario + ".tmp"));
            RocolaOsMusicaUsb.QuitaPartesViejas(raicesM);
            Si("D1: con el diario bueno, la limpieza quita el «.parte» y el diario; no toca el otro", !File.Exists(pBueno) && File.Exists(pOtro) && !File.Exists(RocolaOsMusicaUsb.Diario));
            // una copia nueva reescribe el diario MIENTRAS la limpieza esta en medio: el diario nuevo no se borra
            File.WriteAllText(pBueno, "x");
            RocolaOsMusicaUsb.ApuntaParte(pBueno);
            string pNuevo = pOtro;
            RocolaOsMusicaUsb.QuitaPartesViejas(raicesM);   // (la limpieza lee y quita pBueno)
            RocolaOsMusicaUsb.ApuntaParte(pNuevo);
            Si("D1: un diario reescrito despues de la limpieza queda (no se borra a ciegas)", File.Exists(RocolaOsMusicaUsb.Diario) && File.ReadAllText(RocolaOsMusicaUsb.Diario) == pNuevo + "\n");
            RocolaOsMusicaUsb.OlvidaParte(); Si("D1: OlvidaParte quita el diario", !File.Exists(RocolaOsMusicaUsb.Diario));
            // D8: una linea que no vale (fuera de la musica, sin «.rocolaos.parte», con «..») se deja, y el diario se queda
            string fuera = Path.Combine(f0, "ajeno" + RocolaOsMusicaUsb.Parte); File.WriteAllText(fuera, "ajeno");
            string conPuntos = Path.Combine(pd, "..", "..", Path.GetFileName(f0), "ajeno" + RocolaOsMusicaUsb.Parte);
            string sinSufijo = Path.Combine(pd, "c.mp3"); File.WriteAllText(sinSufijo, "c");
            File.WriteAllText(RocolaOsMusicaUsb.Diario, fuera + "\n" + conPuntos + "\n" + sinSufijo + "\n");
            string full;
            Si("D8: RutaDeParteValida: la de la musica si; fuera, con «..» que sale y sin el sufijo no",
                RocolaOsMusicaUsb.RutaDeParteValida(pOtro, raicesM, out full) && full == pOtro && !RocolaOsMusicaUsb.RutaDeParteValida(fuera, raicesM, out full)
                && !RocolaOsMusicaUsb.RutaDeParteValida(conPuntos, raicesM, out full) && !RocolaOsMusicaUsb.RutaDeParteValida(sinSufijo, raicesM, out full) && !RocolaOsMusicaUsb.RutaDeParteValida(pOtro, new List<string>(), out full));
            RocolaOsMusicaUsb.QuitaPartesViejas(raicesM);
            Si("D8: las lineas que no valen no borran nada (ni lo de fuera ni lo sin sufijo) y el diario se deja", File.Exists(fuera) && File.Exists(sinSufijo) && File.Exists(RocolaOsMusicaUsb.Diario));
            try { File.Delete(RocolaOsMusicaUsb.Diario); File.Delete(fuera); File.Delete(sinSufijo); File.Delete(pOtro); Directory.Delete(pd); } catch { }
            // D7: «musica» de un disco entero: si ya hay «Musica» o «MUSICA», es esa (en NTFS serian gemelas)
            string dM = Path.Combine(baseM, "discoM"); Directory.CreateDirectory(Path.Combine(dM, "MUSICA")); string dMr = RocolaOsArchivos.Real(dM);
            string dm2 = RocolaOsMusicaUsb.Destino(new[] { dMr }, new[] { rwDisco, "w " + dMr + " ntfs3 rw,noatime 0 0" }, out mot);
            Si("D7: con una carpeta «MUSICA» ya puesta, el destino es esa y no se crea otra «musica» (" + dm2 + ")", dm2 == dMr + "/MUSICA" && mot == null && Directory.GetDirectories(dM).Length == 1);
            // D3: una copia de mas de 5 s o de 64 MB hace sync dentro de su hilo; se prueba con la copia de 1,3 MB cuyo reloj se adelanta: aqui, que el contador existe y no rompe
            string dS = Path.Combine(baseM, "discoS"); Directory.CreateDirectory(dS);
            string us3 = Path.Combine(baseM, "usbs"); Pon(Path.Combine(us3, "D", "01.mp3"), 600000, 31); Pon(Path.Combine(us3, "D", "02.mp3"), 600000, 32);
            RocolaOsMusicaPlan ps = RocolaOsMusicaUsb.ArmaPlan(new RocolaOsRaiz { Nombre = "u", Ruta = RocolaOsArchivos.Real(us3), Clave = "u" }, Path.Combine(us3, "D"), true, RocolaOsArchivos.Real(dS), out err);
            RocolaOsMusicaUsb.Contra(ps);
            RocolaOsMusicaCopia cs = new RocolaOsMusicaCopia(ps); cs.PruebaTrozo = x => { if (x.BytesHechos == 262144) System.Threading.Thread.Sleep(5200); };
            cs.Corre();
            Si("D3: pasados 5 s dentro de la copia se hizo al menos un sync en el hilo de la copia (" + cs.Syncs + ") y quedaron las 2 canciones", cs.Syncs >= 1 && cs.Copiadas == 2 && CuentaParte(dS) == 0);
            RocolaOsMusicaCopia.PorEscanear = false;

            // ---- el resumen ----
            string rr = new RocolaOsMusicaCopia(new RocolaOsMusicaPlan()).ArmaResumen();
            Si("Resumen sin nada: «No había nada que copiar.»", rr == "No había nada que copiar.");
            RocolaOsMusicaCopia cr = new RocolaOsMusicaCopia(new RocolaOsMusicaPlan()) { Copiadas = 1, YaEstaban = 1 };
            cr.Fallos.Add("«a.mp3» (no se pudo leer: x)"); cr.Fallos.Add("«b.mp3» (y)"); cr.Fallos.Add("«c.mp3» (z)"); cr.Fallos.Add("«d.mp3» (w)");
            Si("Resumen: una copiada, una ya estaba, cuatro fallos (los tres primeros con su nombre y «y 1 más»): «" + cr.ArmaResumen() + "»",
                cr.ArmaResumen() == "Copiada 1 canción. 1 ya estaba. No se pudo copiar 4: «a.mp3» (no se pudo leer: x), «b.mp3» (y), «c.mp3» (z) y 1 más.");
            Si("Nada de lo copiado salio de la carpeta de la prueba: lo de FUERA, intacto", File.ReadAllText(Path.Combine(f0, "secreto.txt")) == "lo de fuera\n" && Directory.GetFileSystemEntries(f0).Length == 1);
            try { Directory.Delete(baseM, true); } catch { }
        }
    }
}
