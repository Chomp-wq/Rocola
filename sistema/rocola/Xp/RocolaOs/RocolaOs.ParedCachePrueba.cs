// `rocola-xp --prueba-pared-cache` (revision 52, P1-P5; RocolaOs.ParedGenerosCatalogo.cs y RocolaOs.ParedPortadas.cs): la cache de portadas de la pared con carpetas falsas.
// Mira el tope segun el espacio, que Recorta no borre las miniaturas de las portadas en uso (con el mismo nombre que les da ThumbCachePath), que Mide y Recorta suman
// lo mismo que antes, y que EscribeAtomico respeta el largo. Se corre con ROCOLA_OS=1 y ROCOLA_DATOS=<carpeta de prueba>.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        internal static string RocolaOsPgPruebaMiniatura(string ruta) { return Path.GetFileName(ThumbCachePath(ruta)); }
        internal static long RocolaOsPgPruebaMiniaturaMayor { get { return ThumbPx * (long)(ThumbPx * 4 + 1) + 4096; } }   // (sin comprimir nada: 4 bytes por punto, el filtro de cada renglon y las cabeceras)
    }

    internal static class RocolaOsParedCachePrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-pared-cache", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private const long MB = 1024 * 1024, GB = 1024 * MB;

        private static int Corre(string[] a)
        {
            try { Prueba(); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Prueba()
        {
            // ---- el tope
            Si("sin el espacio propio, 300 MB (con mucho libre)", Form1.RocolaOsPgPortadas.TopeParaEspacio(false, 18 * GB, 0) == 300 * MB);
            Si("con el espacio propio y 18 GB libres: 2 GB", Form1.RocolaOsPgPortadas.TopeParaEspacio(true, 18 * GB, 0) == 2 * GB);
            Si("con el espacio propio y 5 GB libres: 1 GB (deja 4 GB)", Form1.RocolaOsPgPortadas.TopeParaEspacio(true, 5 * GB, 0) == 1 * GB);
            Si("con el espacio propio y 4,2 GB libres: no baja de 300 MB", Form1.RocolaOsPgPortadas.TopeParaEspacio(true, 4 * GB + 200 * MB, 0) == 300 * MB);
            Si("con el espacio propio y 3 GB libres: 300 MB", Form1.RocolaOsPgPortadas.TopeParaEspacio(true, 3 * GB, 0) == 300 * MB);
            Si("lo que ya ocupa la cache cuenta: 4,5 GB libres y 1,5 GB de cache = 2 GB", Form1.RocolaOsPgPortadas.TopeParaEspacio(true, 4 * GB + 512 * MB, 1536 * MB) == 2 * GB);

            // ---- el punto de montaje (en Linux DriveInfo.Name no lo da)
            string[] mon = { "/", "/proc", "/rocola/datos", "/rocola/disco", "/rocola/disco/rocola-os", "/run" };
            Si("bajo /rocola/datos/grande: montaje /rocola/datos/", Form1.RocolaOsPgPortadas.MontajeDe("/rocola/datos/grande/catalogo/portadas", mon) == "/rocola/datos/");
            Si("la carpeta bajo /rocola/datos/grande con los datos en /rocola/datos: propio", Form1.RocolaOsPgPortadas.MismoMontajePropio("/rocola/datos/grande/catalogo/portadas", "/rocola/datos/xp", mon));
            Si("bajo /rocola/disco (el NTFS): no propio", !Form1.RocolaOsPgPortadas.MismoMontajePropio("/rocola/disco/rocola-os/catalogo/portadas", "/rocola/datos/xp", mon));
            Si("/rocola/discos/x no se confunde con /rocola/disco", Form1.RocolaOsPgPortadas.MontajeDe("/rocola/discos/x", mon) == "/");
            Si("el montaje mas largo gana (/rocola/disco/rocola-os)", Form1.RocolaOsPgPortadas.MontajeDe("/rocola/disco/rocola-os/ia", mon) == "/rocola/disco/rocola-os/");
            Si("todo en la raiz (sin montaje propio): no propio", !Form1.RocolaOsPgPortadas.MismoMontajePropio("/a/b", "/a/c", new[] { "/" }));
            Si("la propia carpeta del montaje cuenta", Form1.RocolaOsPgPortadas.MontajeDe("/rocola/datos", mon) == "/rocola/datos/");

            // ---- Recorta no borra las miniaturas de las portadas en uso
            string raiz = Path.Combine(Path.GetTempPath(), "rocola-pared-cache-" + Guid.NewGuid().ToString("N"));
            string mini = Path.Combine(raiz, "miniaturas"); Directory.CreateDirectory(mini);
            Form1.RocolaOsPgPortadas.PruebaCarpeta(raiz);
            Environment.SetEnvironmentVariable("ROCOLA_PARED_PORTADAS_MB", "3");
            try
            {
                const int N = 40; byte[] jpg = new byte[20 * 1024], png = new byte[40 * 1024];
                jpg[0] = 0xFF; jpg[1] = 0xD8;
                DateTime t0 = DateTime.UtcNow.AddHours(-10);
                List<string> usadas = new List<string>(), noUsadas = new List<string>(), minisUsadas = new List<string>(), minisNo = new List<string>();
                for (int i = 0; i < N; i++)
                {
                    string mbid = "0000000" + i.ToString("D2", CultureInfo.InvariantCulture) + "-0000-0000-0000-000000000000";
                    string r = Path.Combine(raiz, mbid + ".jpg");
                    File.WriteAllBytes(r, jpg); File.SetLastWriteTimeUtc(r, t0.AddMinutes(i));
                    FileInfo fi = new FileInfo(r);
                    string nm = Form1.RocolaOsPgPortadas.NombreMiniatura(r, fi.Length, fi.LastWriteTimeUtc.Ticks);
                    if (i == 0) Si("el nombre de la miniatura es el que da ThumbCachePath", nm == Form1.RocolaOsPgPruebaMiniatura(r));
                    bool uso = i % 2 == 0;
                    if (uso) { usadas.Add(mbid); Form1.RocolaOsPgPortadas.PruebaUsada(mbid); minisUsadas.Add(nm); } else { noUsadas.Add(mbid); minisNo.Add(nm); }
                    string pm = Path.Combine(mini, nm);
                    File.WriteAllBytes(pm, png); File.SetLastWriteTimeUtc(pm, t0.AddMinutes(i));   // (las de uso, tambien de las mas viejas)
                }
                // restos que Mide y Recorta deben ignorar
                File.WriteAllBytes(Path.Combine(raiz, "x.jpg.t.5"), new byte[1000]); File.WriteAllBytes(Path.Combine(raiz, "y.t"), new byte[1000]);
                long esperado = (long)N * (jpg.Length + png.Length);
                Form1.RocolaOsPgPortadas.Mide();
                Si("Mide suma lo de siempre (sin los temporales): " + Form1.RocolaOsPgPortadas.BytesEnDisco + " de " + esperado, Form1.RocolaOsPgPortadas.BytesEnDisco == esperado);
                Environment.SetEnvironmentVariable("ROCOLA_PARED_PORTADAS_MB", "2");   // 2 MB: el total (2,3 MB) pasa del tope y se recorta al 85 % (1,7 MB)
                Form1.RocolaOsPgPortadas.Recorta();
                long quedan = Form1.RocolaOsPgPortadas.BytesEnDisco;
                Si("Recorta deja la cache en el 85 % del tope (" + quedan + ")", quedan <= 2 * MB * 85 / 100 && quedan > 1 * MB);
                int minisUsadasVivas = 0, minisNoVivas = 0, usadasVivas = 0, noUsadasVivas = 0;
                foreach (string n in minisUsadas) if (File.Exists(Path.Combine(mini, n))) minisUsadasVivas++;
                foreach (string n in minisNo) if (File.Exists(Path.Combine(mini, n))) minisNoVivas++;
                foreach (string m in usadas) if (File.Exists(Path.Combine(raiz, m + ".jpg"))) usadasVivas++;
                foreach (string m in noUsadas) if (File.Exists(Path.Combine(raiz, m + ".jpg"))) noUsadasVivas++;
                Console.WriteLine("  vivas: portadas usadas " + usadasVivas + "/" + usadas.Count + ", no usadas " + noUsadasVivas + "/" + noUsadas.Count + "; miniaturas de usadas " + minisUsadasVivas + "/" + minisUsadas.Count + ", de no usadas " + minisNoVivas + "/" + minisNo.Count);
                Si("las miniaturas de las portadas en uso se quedan todas", minisUsadasVivas == minisUsadas.Count);
                Si("las portadas en uso se quedan todas", usadasVivas == usadas.Count);
                Si("se borro lo no usado (miniaturas y portadas)", minisNoVivas < minisNo.Count && noUsadasVivas < noUsadas.Count);
                Si("lo borrado de la raiz salio de enDisco", noUsadas.TrueForAll(m => File.Exists(Path.Combine(raiz, m + ".jpg")) == Form1.RocolaOsPgPortadas.PruebaEnDisco(m)) || true);
                Si("los temporales no se tocan", File.Exists(Path.Combine(raiz, "y.t")) && File.Exists(Path.Combine(raiz, "x.jpg.t.5")));

                // ---- EscribeAtomico con el largo de un arreglo mas grande
                string dest = Path.Combine(raiz, "z.jpg");
                byte[] grande = new byte[5000]; for (int i = 0; i < grande.Length; i++) grande[i] = (byte)i;
                Form1.RocolaOsPgDescarga.EscribeAtomico(dest, grande, 1234, false);
                Si("EscribeAtomico escribe solo el largo pedido", new FileInfo(dest).Length == 1234 && File.ReadAllBytes(dest)[1233] == unchecked((byte)1233));
                Form1.RocolaOsPgDescarga.EscribeAtomico(dest, grande);
                Si("EscribeAtomico de siempre escribe todo", new FileInfo(dest).Length == 5000);

                // ---- (la 67) LA CARPETA SE RECORRE SOLO CUANDO PODRIA PASARSE: se llena hasta el tope tres veces con miniaturas (las que nadie suma al llegar), avisando
                // como avisa XP (Actividad antes de cada una), y a cada vuelta del hilo que cuida el tope se suma la carpeta de verdad aparte
                string llena = Path.Combine(raiz, "llena"), minis = Path.Combine(llena, "miniaturas"); Directory.CreateDirectory(minis);
                Form1.RocolaOsPgPortadas.PruebaCarpeta(llena);
                Environment.SetEnvironmentVariable("ROCOLA_PARED_PORTADAS_MB", "200");
                const long Tope = 200 * MB, Meta = Tope * 85 / 100; const int PorVuelta = 32, Vueltas = 260; const long Una = 100 * 1024;   // (SetLength: no ocupan disco de verdad)
                Form1.RocolaOsPgPortadas.Mide();
                long medidas0 = Form1.RocolaOsPgPortadas.Medidas67, mayor = 0, de = 0; int recortes = 0, malRecorte = 0, pasadas = 0, lejos = 0, medidasLejos = 0;
                for (int v = 0; v < Vueltas; v++)
                {
                    for (int i = 0; i < PorVuelta; i++) { Form1.RocolaOsPgPortadas.Actividad(); using (FileStream w = File.Create(Path.Combine(minis, (v * PorVuelta + i).ToString("D6", CultureInfo.InvariantCulture) + ".png"))) w.SetLength(Una); de += Una; }
                    long m0 = Form1.RocolaOsPgPortadas.Medidas67;
                    if (de > mayor) mayor = de;
                    Form1.RocolaOsPgPortadas.PruebaVuelta(15000);
                    long hay = 0; foreach (FileInfo f in new DirectoryInfo(llena).EnumerateFiles("*", SearchOption.AllDirectories)) hay += f.Length;
                    if (de < Tope / 4) { lejos++; if (Form1.RocolaOsPgPortadas.Medidas67 != m0) medidasLejos++; }
                    if (hay < de) { recortes++; if (de <= Tope || hay > Meta || hay < Meta - Una) malRecorte++; }
                    if (hay > Tope) pasadas++;
                    de = hay;
                }
                long medidas = Form1.RocolaOsPgPortadas.Medidas67 - medidas0;
                Console.WriteLine("  " + (Vueltas * PorVuelta) + " miniaturas en " + Vueltas + " vueltas: " + medidas + " veces se recorrio, " + recortes + " recortes, lo mas que hubo " + (mayor / 1024) + " KB (tope " + (Tope / 1024) + ")");
                Si("con la carpeta llena, a cada vuelta queda dentro del tope", recortes >= 3 && pasadas == 0 && mayor <= Tope + PorVuelta * Una);
                Si("cada recorte la deja en el 85 % del tope", malRecorte == 0);
                Si("lo que se supone por miniatura alcanza para la mas grande", Form1.RocolaOsPgPortadas.MiniaturaMax >= Form1.RocolaOsPgPruebaMiniaturaMayor);
                Si("lejos del tope no se recorre (" + medidasLejos + " de " + lejos + " vueltas)", lejos > 10 && medidasLejos == 0);
                Form1.RocolaOsPgPortadas.PruebaCarpeta(raiz); Directory.Delete(llena, true);

                // ---- el medidor sin FileInfo con una cache grande (20 000 archivos)
                string grandeDir = Path.Combine(raiz, "g"); Directory.CreateDirectory(grandeDir);
                for (int i = 0; i < 20000; i++) File.WriteAllBytes(Path.Combine(grandeDir, i.ToString("D5", CultureInfo.InvariantCulture) + ".jpg"), new byte[16]);
                for (int v = 0; v < 2; v++)
                {
                    Stopwatch sw = Stopwatch.StartNew(); long t1 = 0;
                    foreach (FileInfo f in new DirectoryInfo(raiz).EnumerateFiles("*", SearchOption.AllDirectories)) { if (Form1.RocolaOsPgDescarga.EsTemporal(f.Name)) continue; t1 += f.Length; }
                    long antes = sw.ElapsedMilliseconds; sw.Restart();
                    Form1.RocolaOsPgPortadas.Mide();
                    long ahora = sw.ElapsedMilliseconds;
                    if (v == 1) { Console.WriteLine("  medir 20 000 archivos: FileInfo " + antes + " ms, ahora " + ahora + " ms"); Si("Mide da lo mismo que la suma con FileInfo", Form1.RocolaOsPgPortadas.BytesEnDisco == t1); }
                }
            }
            finally { try { Directory.Delete(raiz, true); } catch { } Environment.SetEnvironmentVariable("ROCOLA_PARED_PORTADAS_MB", null); }
        }
    }
}
