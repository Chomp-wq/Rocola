// ROCOLA OS (la 48.1, 5-12-2026): LO GRANDE, CONTENIDO. Con el disco NTFS de la rocola «sin revisar» (un apagon lo dejo marcado: /run/rocola-disco-revisar)
// el lanzador no pone ROCOLA_IA_DATOS y lo grande de rocola-xp caia en la carpeta de datos, un ext4 de 512 MB (datos.img): el respaldo de lo aprendido
// (tres copias de unos 18 MB, una nueva en cada arranque), las miniaturas de las portadas y el catalogo de la pared con sus portadas lo llenaron al 100 %
// en el bar el 5-12-2026 y la rocola arranco sin creditos, cola ni lo aprendido. DatosGrandes.Contenida (Nativo/DatosGrandes.cs) dice que eso es lo que pasa
// ahora; este archivo tiene lo que cada consumidor hace entonces (los ganchos g890 a g894 de Codigo/ y las lineas de RocolaOs/ llaman aqui):
//   - EL RESPALDO (g890, Codigo/Form1.Datos.cs, BackupDestinoCapturado; y el de rocola_os.txt, RocolaOs.Form1.cs): UNO solo, no tres: antes de copiar se dejan solo
//     el mas reciente y se barren los temporales que dejo un corte; y si en la carpeta de datos no queda sitio para la copia mas 64 MB de margen, ese dia no se
//     respalda (se apunta una vez en la bitacora). El segundo destino de XP (respaldo_dir=, otro disco) y todo lo que no esta en la carpeta de datos, como siempre.
//   - LAS MINIATURAS (g891 a g894: no se crea la carpeta, SaveThumb y el indice previews32-v1.bin no escriben, el calentador y el barrido no corren): se usan de
//     memoria como la primera vez; las que ya estan se leen. Nunca se borra, se rehace ni se escribe a traves del enlace que el dueno puso en rocola_miniaturas.
//   - EL CATALOGO DE LA PARED, SUS PORTADAS Y EL PAQUETE (RocolaOs.ParedGenerosCatalogo.cs, RocolaOs.ParedPortadas.cs): lo que ya esta se lee; nada se baja ni se guarda.
//   - LOS AVISOS DE Ctrl+F3 -> Equipo -> ESTADO (UnicaEstadoDisco y UnicaEstadoAprendido).
// Sin Rocola OS, o con una carpeta de datos grande y sin la marca, todo como en XP.
using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal static long RespaldoMargenBytes
        {
            get
            {
                string s = null; long v;   // (pruebas) ROCOLA_RESPALDO_MARGEN_MB
                try { s = Environment.GetEnvironmentVariable("ROCOLA_RESPALDO_MARGEN_MB"); } catch { }
                return (!string.IsNullOrEmpty(s) && long.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 ? v : 64) * 1024 * 1024;
            }
        }
        private static int rocolaOsRespaldoAvisado;

        // Antes de copiar un respaldo nuevo: true si se puede. Con lo grande contenido y la carpeta de la copia dentro de la de datos, deja solo el mas reciente
        // y comprueba el sitio. Si no (la carpeta de otro disco, o sin lo grande contenido), true sin tocar nada.
        private static bool RocolaOsRespaldoAntes(string raiz, RespaldoCapturado captura)
        {
            try
            {
                if (!DatosGrandes.ContieneA(raiz)) return true;
                BarreTemporalesDeRespaldo(raiz);
                PruneBackups(raiz, 1);
                long necesita = 0;
                if (captura != null) for (int i = 0; i < captura.Archivos.Count; i++) necesita += captura.Archivos[i].Largo;
                long libre = new DriveInfo(Path.GetFullPath(raiz)).AvailableFreeSpace;
                if (libre < necesita + RespaldoMargenBytes)
                {
                    if (Interlocked.Exchange(ref rocolaOsRespaldoAvisado, 1) == 0)
                        RocolaOs.Apunta("datos", "sin sitio para el respaldo en la carpeta de datos (" + (libre / 1048576).ToString(CultureInfo.InvariantCulture) + " MB libres, hacen falta "
                            + ((necesita + RespaldoMargenBytes) / 1048576).ToString(CultureInfo.InvariantCulture) + "): hoy no se respalda lo aprendido (" + DatosGrandes.ContenidaMotivo + ")");
                    return false;
                }
                return true;
            }
            catch { return true; }   // (si no se pudo mirar, como XP: BackupToCapturado lanza si falta el sitio y deja los anteriores)
        }
        // cuantas copias se guardan: una con lo grande contenido en esa carpeta, tres como XP
        private static int RocolaOsRespaldoCuantos(string raiz) { return DatosGrandes.ContieneA(raiz) ? 1 : 3; }
        // los «.rocola_backup_pending_*» que un corte dejo a medias (de mas de 5 minutos: una copia en marcha tiene el cerrojo y es de ahora)
        private static void BarreTemporalesDeRespaldo(string raiz)
        {
            try
            {
                if (!Directory.Exists(raiz)) return;
                foreach (DirectoryInfo d in new DirectoryInfo(raiz).GetDirectories(".rocola_backup_pending_*"))
                {
                    if ((d.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    if (DateTime.UtcNow - d.LastWriteTimeUtc > TimeSpan.FromMinutes(5)) { try { d.Delete(true); } catch { } }
                }
            }
            catch { }
        }

        // ---------------------------------------------------------------- los dos avisos de «Estado» (Ctrl+F3 -> Equipo)
        // El disco: con la marca, en ROJO y con lo que hay que hacer; sin ella, una linea corta en verde. Se lee la marca como mucho cada 2 s.
        private static long unicaDiscoMirado = long.MinValue / 2; private static bool unicaDiscoMarca;
        private static string UnicaEstadoDisco(out UnicaLuz luz)
        {
            try
            {
                long ahora = Environment.TickCount64;
                if (ahora - unicaDiscoMirado >= 2000) { unicaDiscoMirado = ahora; unicaDiscoMarca = File.Exists(RocolaOs.Run("rocola-disco-revisar")); }
            }
            catch { }
            if (unicaDiscoMarca)
            {
                luz = UnicaLuz.Mal;
                return "Disco: necesita la revisión de Windows XP (un apagón lo dejó marcado). Prende una vez en Windows XP y no toques nada mientras lo revisa.";
            }
            luz = UnicaLuz.Bien;
            return "Disco: sin avisos.";
        }
        // Lo aprendido (la carpeta de datos, datos.img): cuanto lleva. Ambar desde el 85 %, rojo desde el 95 %.
        private static string UnicaEstadoAprendido(out UnicaLuz luz)
        {
            long total, libre;
            if (!DatosGrandes.Ocupacion(out total, out libre) || total <= 0) { luz = UnicaLuz.Ninguna; return "Lo aprendido: no se pudo medir."; }
            long usado = Math.Max(0, total - libre);
            int p = (int)Math.Round(usado * 100.0 / total);   // (el mismo numero que se lee decide el color)
            luz = p >= 95 ? UnicaLuz.Mal : p >= 85 ? UnicaLuz.Aviso : UnicaLuz.Bien;
            return "Lo aprendido: " + p.ToString(CultureInfo.InvariantCulture) + " % lleno (" + (usado / 1048576).ToString(CultureInfo.InvariantCulture) + " de "
                + (total / 1048576).ToString(CultureInfo.InvariantCulture) + " MB).";
        }
    }
}
