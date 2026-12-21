// LO GRANDE DE rocola-xp, FUERA DE LO APRENDIDO (Rocola OS; no es de XP). En Rocola OS la carpeta de datos de rocola-xp
// (/rocola/datos/xp) va dentro de lo aprendido: un ext4 de 512 MB guardado en un archivo (datos.img), que comparte con lo del programa
// anterior. XP guarda en su carpeta de datos tres cosas que no caben ahi (o que no deben ir ahi):
//  - el material para entrenar la IA (rocola_ia_datos.bin, .idx y .generos.tsv; Codigo/Form1.Ia.cs): la cosecha esta encendida de
//    fabrica (iaHarvestOn) y su tope es de 24 GB (iaMaxBytes);
//  - las miniaturas de las portadas (rocola_miniaturas/, con el indice de previas previews32-v1.bin; Codigo/Form1.Portadas.cs,
//    CarpetaMiniaturas): una PNG de 256x256 por portada (unos 142 KB, lo medido en el comentario de las caratulas en JPEG de
//    Form1.Portadas.cs), y el calentador de miniaturas (Form1.cs) las hace de toda la biblioteca; el barrido solo empieza pasados 200 MB
//    y solo quita las de mas de un ano (MiniaturasTopeMb, MiniaturasDiasMax): con 2 000 discos, unos 280 MB.
//  - el respaldo de lo aprendido (respaldo/, Codigo/Form1.Datos.cs, BackupBaseDir): cada dia, tres copias de quince tablas
//    (PruneBackups(root, 3)): con 20 000 canciones de 84 a 150 MB, y una copia dentro de datos.img se perderia con el (XP respalda
//    porque «el disco puede morir»).
// Con eso lleno, la rocola ya no podria guardar ni su estado. Lo que el dueno decidio para Rocola OS el 3-11-2026 (Motor/MaterialIa.cs
// del programa anterior):
//  - lo grande va a la carpeta que diga ROCOLA_IA_DATOS (el lanzador la pone en el disco de la rocola, /rocola/disco/rocola-os/ia-xp:
//    el material, rocola_miniaturas/ y respaldo/);
//    sin la variable, o si no se puede usar, a la carpeta de datos, como en XP. Se decide UNA vez (como Form1.CarpetaDatos: si cambiara
//    a media sesion, la mitad de las cosas acabarian en un sitio y la otra mitad en otro);
//  - la cosecha se para si a ese disco le quedan menos de 256 MB libres (se mira como mucho cada 30 s): lo demas siempre puede guardarse.
// Lo que ya hubiera en la carpeta de datos se queda donde esta (no se muda): con «datos=xp» esa carpeta es la de la rocola de XP, y su
// material sigue siendo suyo. rocola_ia_hechas.txt (de que canciones ya se saco material) sigue en la carpeta de datos, como en XP.
using System;
using System.IO;

namespace Rocola
{
    internal static class DatosGrandes
    {
        internal const long ReservaBytes = 256L * 1024 * 1024;
        private static readonly object cerrojo = new object();
        private static bool decidida;
        private static string carpeta;   // null: la carpeta de datos (como XP)
        private static bool fallo;       // ROCOLA_IA_DATOS puesta pero sin poder usarse: lo grande cayo en la carpeta de datos (datos.img)

        // La carpeta de lo grande, o null si es la carpeta de datos.
        private static string Carpeta
        {
            get
            {
                lock (cerrojo)
                {
                    if (decidida) return carpeta;
                    decidida = true;
                    string d = null;
                    try { d = Environment.GetEnvironmentVariable("ROCOLA_IA_DATOS"); } catch { }
                    if (string.IsNullOrEmpty(d) || d.Trim().Length == 0) return carpeta = null;
                    d = d.Trim();
                    try
                    {
                        Directory.CreateDirectory(d);
                        // Que de verdad se pueda escribir (un disco montado en solo lectura tiene la carpeta, pero no deja crear nada): como
                        // la prueba de Form1.CarpetaDatos.
                        string prueba = Path.Combine(d, "rocola_escribible_" + Guid.NewGuid().ToString("N") + ".tmp");
                        using (FileStream sonda = new FileStream(prueba, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) sonda.WriteByte(1);
                        return carpeta = d;
                    }
                    catch (Exception ex)
                    {
                        // (la 59, ERRORES-59 punto 2) con el disco de lo grande LLENO se sigue usando: lo que ya esta se lee y no cae en la carpeta de datos,
                        // que se llenaria detras (RocolaOs/RocolaOs.DatosLlena.cs); con otro error, como antes
                        if (RocolaOsDatosLlena.SigueGrande(d, ex)) return carpeta = d;
                        // a la salida de errores: el lanzador la apunta en su registro
                        try { Console.Error.WriteLine("rocola-xp: no se puede usar ROCOLA_IA_DATOS=" + d + " (" + ex.Message + "): el material de la IA, las miniaturas y el respaldo van a la carpeta de datos"); } catch { }
                        fallo = true;
                        return carpeta = null;
                    }
                }
            }
        }
        // (27-11-2026, la memoria de lo que contesta Spotify) lo grande esta de verdad en el disco aparte de la rocola (ROCOLA_IA_DATOS puesta y
        // usable), no en la carpeta de datos de 512 MB: lo que solo debe ir al disco de la musica pregunta esto antes de escribir nada.
        internal static bool EnDiscoAparte { get { return Carpeta != null; } }
        // (rapido-caratulas) Lo grande tenia que ir al disco de la rocola y cayo en la carpeta de datos: lo que ahorra tiempo a costa de mas
        // disco (las miniaturas PNG de g220, un 20 % mas grandes) vuelve a lo de XP.
        internal static bool CayoEnDatos { get { _ = Carpeta; lock (cerrojo) return fallo; } }

        // La ruta de un archivo (o carpeta) de lo grande: en ROCOLA_IA_DATOS, o en la carpeta de datos (lo mismo que RutaDatos de XP).
        internal static string Ruta(string nombre)
        {
            string c = Carpeta;
            return Path.Combine(c ?? Form1.CarpetaDatos, nombre);
        }

        // (5-12-2026, la 48.1) LO GRANDE, CONTENIDO. Con el disco de la rocola «sin revisar» (un apagon lo dejo marcado: /run/rocola-disco-revisar) el
        // lanzador NO pone ROCOLA_IA_DATOS y lo grande cae en la carpeta de datos, que en la rocola es un ext4 de 512 MB (datos.img): el respaldo, las
        // miniaturas, el catalogo de la pared y sus portadas lo llenaron al 100 % en el bar el 5-12-2026 y la rocola arranco sin creditos ni cola ni lo
        // aprendido. «Contenida» dice que eso es lo que pasa ahora: lo grande NO debe crecer ahi. Es cierta solo con Rocola OS y con lo grande en la
        // carpeta de datos (Carpeta == null) y ademas (a) la marca de «sin revisar», o (b) ROCOLA_IA_DATOS puesta pero inservible, o (c) el sistema
        // de archivos de la carpeta de datos mide menos de 1 GiB (ROCOLA_DATOS_CHICOS_MB lo cambia, para las pruebas). Sin Rocola OS, o con una carpeta
        // de datos grande y sin la marca, todo como en XP (lo de la carpeta de datos de la rocola de XP es de XP). Se decide UNA vez, como Carpeta.
        // Lo que ya esta se puede LEER; lo que no se hace es escribir ni bajar mas.
        private static int contenida;            // 0 sin decidir, 1 no, 2 si
        private static string contenidaMotivo = "";
        internal static bool Contenida
        {
            get
            {
                int c = System.Threading.Volatile.Read(ref contenida);
                if (c != 0) return c == 2;
                bool si = false; string motivo = "";
                try
                {
                    if (RocolaOs.Activo && Carpeta == null)
                    {
                        if (File.Exists(RocolaOs.Run("rocola-disco-revisar"))) { si = true; motivo = "el disco de la rocola esta sin revisar"; }
                        else if (CayoEnDatos) { si = true; motivo = "ROCOLA_IA_DATOS no se puede usar"; }
                        else
                        {
                            long mb = 1024; string v = null;
                            try { v = Environment.GetEnvironmentVariable("ROCOLA_DATOS_CHICOS_MB"); } catch { }
                            long q; if (!string.IsNullOrEmpty(v) && long.TryParse(v.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out q) && q > 0) mb = q;
                            long total = new DriveInfo(Form1.CarpetaDatos).TotalSize;
                            if (total < mb * 1024L * 1024L) { si = true; motivo = "la carpeta de datos mide " + (total / 1048576) + " MB"; }
                        }
                    }
                }
                catch { si = false; }
                lock (cerrojo) contenidaMotivo = motivo;
                System.Threading.Interlocked.CompareExchange(ref contenida, si ? 2 : 1, 0);
                return System.Threading.Volatile.Read(ref contenida) == 2;
            }
        }
        internal static string ContenidaMotivo { get { _ = Contenida; lock (cerrojo) return contenidaMotivo; } }
        // (pruebas) volver a decidir
        internal static void ReiniciaContenida() { System.Threading.Volatile.Write(ref contenida, 0); }
        // lo grande contenido, y esa carpeta (o su sistema de archivos) es la de datos: lo que se guarda ahi debe esperar
        internal static bool ContieneA(string ruta)
        {
            try
            {
                if (!Contenida || string.IsNullOrEmpty(ruta)) return false;
                string d = Path.GetFullPath(Form1.CarpetaDatos).TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
                return Path.GetFullPath(ruta).StartsWith(d, StringComparison.Ordinal);
            }
            catch { return false; }
        }

        // Lo que ocupa lo aprendido: el sistema de archivos de la carpeta de datos (como mucho una lectura cada 5 s; la ventana de ajustes pregunta
        // cada medio segundo). total y libre en bytes; false si no se pudo leer.
        private static readonly object ocupaCerrojo = new object();
        private static long ocupaMirado = long.MinValue / 2, ocupaTotal, ocupaLibre; private static bool ocupaBien;
        internal static bool Ocupacion(out long total, out long libre)
        {
            lock (ocupaCerrojo)
            {
                long ahora = Environment.TickCount64;
                if (ahora - ocupaMirado >= 5000)
                {
                    ocupaMirado = ahora;
                    // (pruebas) ROCOLA_DATOS_OCUPACION=TOTAL_MB:USADO_MB finge lo que mide el sistema de archivos (para ver los avisos al 90 %)
                    string fin = null; try { fin = Environment.GetEnvironmentVariable("ROCOLA_DATOS_OCUPACION"); } catch { }
                    string[] fp = string.IsNullOrEmpty(fin) ? null : fin.Split(':'); long ft, fu;
                    if (fp != null && fp.Length == 2 && long.TryParse(fp[0], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out ft)
                        && long.TryParse(fp[1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out fu) && ft > 0) { ocupaTotal = ft * 1048576; ocupaLibre = Math.Max(0, ft - fu) * 1048576; ocupaBien = true; }
                    else try { DriveInfo d = new DriveInfo(Form1.CarpetaDatos); ocupaTotal = d.TotalSize; ocupaLibre = d.TotalFreeSpace; ocupaBien = ocupaTotal > 0; }
                    catch { ocupaBien = false; }
                }
                total = ocupaTotal; libre = ocupaLibre; return ocupaBien;
            }
        }
        internal static void ReiniciaOcupacion() { lock (ocupaCerrojo) ocupaMirado = long.MinValue / 2; }

        // Poco sitio donde va el material: la cosecha se para (Form1.Ia.cs, IaBudgetFull). Se mira como mucho cada 30 s.
        // (Revision del 14-11-2026: con Environment.TickCount, de 32 bits, y «mirado» empezando en int.MinValue / 2, como Motor/MaterialIa.cs,
        // la primera resta se desbordaba si el equipo llevaba encendido entre 12,4 y 37,3 dias -TickCount cuenta desde que se prendio el
        // equipo y da la vuelta a los 24,9 dias-: entonces no se miraba NUNCA hasta salir de ese tramo, y la cosecha podia llenar el disco.
        // Ahora TickCount64, que no da la vuelta, y la primera vez siempre se mira.)
        private static readonly object sitioCerrojo = new object();
        private static long mirado;
        private static bool yaMirado, sinSitio;
        internal static bool SinSitio()
        {
            lock (sitioCerrojo)
            {
                long ahora = Environment.TickCount64;
                if (yaMirado && ahora - mirado < 30000) return sinSitio;
                yaMirado = true; mirado = ahora;
                try { sinSitio = new DriveInfo(Carpeta ?? Form1.CarpetaDatos).AvailableFreeSpace < ReservaBytes; }
                catch { sinSitio = false; }
                return sinSitio;
            }
        }
    }
}
