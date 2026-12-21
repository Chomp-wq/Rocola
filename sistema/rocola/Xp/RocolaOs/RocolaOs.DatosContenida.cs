// ROCOLA OS (la 48.1, 5-12-2026): LO GRANDE, CONTENIDO. Con el disco NTFS de la rocola «sin revisar» (un apagon lo dejo marcado: /run/rocola-disco-revisar)
// el lanzador no pone ROCOLA_IA_DATOS y lo grande de rocola-xp caia en la carpeta de datos, un ext4 de 512 MB (datos.img): el respaldo de lo aprendido
// (tres copias de unos 18 MB, una nueva en cada arranque), las miniaturas de las portadas y el catalogo de la pared con sus portadas lo llenaron al 100 %
// en el bar el 5-12-2026 y la rocola arranco sin creditos, cola ni lo aprendido. DatosGrandes.Contenida (Nativo/DatosGrandes.cs) dice que eso es lo que pasa
// ahora; este archivo tiene lo que cada consumidor hace entonces (los ganchos g890 a g894 de Codigo/ y las lineas de RocolaOs/ llaman aqui):
//   - EL RESPALDO (g890, Codigo/Form1.Datos.cs, BackupDestinoCapturado; y el de rocola_os.txt, RocolaOs.Form1.cs): UNO solo, no tres: antes de copiar se dejan solo
//     el mas reciente y se barren los temporales que dejo un corte (desde la 59, esos temporales se barren SIEMPRE, este contenido o no); y si en la carpeta de datos no queda sitio para la copia mas 64 MB de margen, ese dia no se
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
                // (la 59, ERRORES-59 punto 17) los temporales a medias se barren SIEMPRE al empezar (con Rocola OS): cada uno es una copia entera de las
                // tablas (decenas de MB) y con el espacio de Rocola OS (20 GB) nunca se barrian
                if (!DatosGrandes.ContieneA(raiz)) { if (RocolaOs.Activo) BarreTemporalesDeRespaldo(raiz); return true; }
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
        // cuantas copias se guardan: una con lo grande contenido en esa carpeta, tres como XP. (La 55, B10) En el espacio de Rocola OS y con
        // sitio, las tres mas nuevas Y la mas nueva de cada uno de los ultimos 7 dias con respaldo: las poda aqui RocolaOsRespaldoDias.Poda
        // (RocolaOs.RespaldoDias.cs) y PruneBackups, detras, ya no quita ninguna.
        private static int RocolaOsRespaldoCuantos(string raiz)
        {
            if (DatosGrandes.ContieneA(raiz)) return 1;
            long libre;
            if (RocolaOs.Activo && RocolaOsBitacoraDias.EnEspacioPropio(raiz, out libre) && libre >= DatosGrandes.ReservaBytes)
            {
                RocolaOsRespaldoDias.Poda(raiz);
                return int.MaxValue;
            }
            return 3;
        }
        // los «.rocola_backup_pending_*» que un corte dejo a medias (de mas de 5 minutos: una copia en marcha tiene el cerrojo y es de ahora). (La 59) con el
        // cerrojo de las copias (backupLock): mientras se barre ninguna copia de este programa esta a medias
        private static void BarreTemporalesDeRespaldo(string raiz)
        {
            try
            {
                if (!Directory.Exists(raiz)) return;
                lock (backupLock)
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
            bool espacio = EspacioPropio();
            // (la 55, B25) el nucleo dice que el disco da errores (RocolaOs.DiscoErrores.cs): primero eso, en rojo; sin errores, nada cambia
            string errores = null; try { errores = RocolaOsDiscoErrores.Estado(); } catch { }
            if (errores != null) { luz = UnicaLuz.Mal; return errores + (unicaDiscoMarca ? " Además está marcado por un apagón." : ""); }
            if (unicaDiscoMarca)
            {
                luz = UnicaLuz.Mal;
                // (5-12-2026) con el espacio de Rocola OS la rocola sigue igual con el disco marcado (todo lo escribe dentro de su archivo,
                // ya reservado): la marca solo detiene las actualizaciones del sistema, que crean archivos nuevos en el disco
                if (espacio) return "Disco de la música: marcado por un apagón. La rocola sigue igual; solo espera para actualizarse. Para quitar la marca, apágala y préndela: al prender lo revisa sola; no la apagues mientras.";
                return "Disco: marcado por un apagón. Apaga y prende la rocola: al prender lo revisa sola; no la apagues mientras lo revisa.";
            }
            luz = UnicaLuz.Bien;
            return espacio ? "Disco de la música: solo se lee. Rocola OS escribe en su espacio propio." : "Disco: sin avisos.";
        }
        // (5-12-2026) EL ESPACIO DE ROCOLA OS (initramfs/init): lo aprendido (datos.img) agrandado una vez a unos 20 GB, reservado y escrito
        // entero dentro del disco de la musica; con el, nada mas se escribe suelto en ese disco y un apagon ya no lo deja marcado. Se reconoce
        // por su tamano: 4 GB o mas (la datos.img de antes media 512 MB).
        internal const long EspacioPropioBytes = 4000000L * 1024;
        private static bool EspacioPropio()
        {
            long total, libre;
            return DatosGrandes.Ocupacion(out total, out libre) && total >= EspacioPropioBytes;
        }
        // Lo aprendido (la carpeta de datos, datos.img): cuanto lleva. Ambar desde el 85 %, rojo desde el 95 %. (La 59, ERRORES-59 punto 2) y si al prender no
        // se pudo escribir en ella y aun no se puede (RocolaOs.DatosLlena.cs), en rojo y lo dice (aqui lo ve el dueno en Ctrl+F3; el telefono lo toma de aqui)
        private static string UnicaEstadoAprendido(out UnicaLuz luz)
        {
            if (RocolaOsDatosLlena.SinAprendido()) { luz = UnicaLuz.Mal; return RocolaOsDatosLlena.AvisoSinAprendido; }   // (lo de medir seria lo de la carpeta vacia del sistema)
            string s = UnicaEstadoAprendidoEspacio(out luz);
            if (RocolaOsDatosLlena.NoPuedeEscribir()) { luz = UnicaLuz.Mal; s = s + " " + RocolaOsDatosLlena.Aviso; }
            return s;
        }
        private static string UnicaEstadoAprendidoEspacio(out UnicaLuz luz)
        {
            long total, libre;
            if (!DatosGrandes.Ocupacion(out total, out libre) || total <= 0) { luz = UnicaLuz.Ninguna; return "Lo aprendido: no se pudo medir."; }
            long usado = Math.Max(0, total - libre);
            int p = (int)Math.Round(usado * 100.0 / total);   // (el mismo numero que se lee decide el color)
            luz = p >= 95 ? UnicaLuz.Mal : p >= 85 ? UnicaLuz.Aviso : UnicaLuz.Bien;
            if (total >= EspacioPropioBytes)
                return "Espacio de Rocola OS: " + p.ToString(CultureInfo.InvariantCulture) + " % lleno (" + GbUno(usado) + " de " + GbUno(total) + " GB).";
            return "Lo aprendido: " + p.ToString(CultureInfo.InvariantCulture) + " % lleno (" + (usado / 1048576).ToString(CultureInfo.InvariantCulture) + " de "
                + (total / 1048576).ToString(CultureInfo.InvariantCulture) + " MB).";
        }
        private static string GbUno(long bytes) { return (bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ','); }
    }
}
