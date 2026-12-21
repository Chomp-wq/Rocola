// ROCOLA OS (la 59, ERRORES-59 punto 2, 21-12-2026): LA CARPETA DE DATOS LLENA YA NO SE CAMBIA POR LA DEL PROGRAMA.
// Al arrancar, XP prueba que se puede escribir en la carpeta de datos (Form1.CarpetaDatos, Codigo/Form1.Datos.cs) creando un archivo de 1 byte; si
// falla, por lo que sea, se iba a la carpeta del programa con un aviso que en el bar nadie ve: en Rocola OS /usr/lib/rocola-xp, DENTRO de sistema.img.
// Asi paso el 4-12-2026 cinco veces seguidas con «No space left on device»: la rocola arranco sin creditos, sin cola, sin medidas ni ajustes, y lo nuevo
// lo escribio dentro del sistema.
// AHORA, con Rocola OS (gancho g1770): si la carpeta YA TIENE DATOS (con cualquier error al escribir) o el error es «disco lleno», se SIGUE USANDO esa
// carpeta: lo que ya esta se lee (creditos, cola, lo aprendido, los ajustes) y lo que no se pueda guardar falla como cualquier guardado (XP ya lo
// atrapa y conserva lo anterior). Se avisa:
//   - en la salida de errores (la apunta el registro del lanzador, rocola.txt) y en la bitacora de Rocola OS al arrancar (si se puede escribir);
//   - en el telefono, en el aviso en rojo del espacio de la rocola (RocolaOs.TelefonoIdeas.cs), mientras siga sin poder escribirse (se mira como
//     mucho cada 30 s, con el mismo archivo de 1 byte).
// Con una carpeta VACIA y otro error (de solo lectura, sin permiso) se queda lo de XP: ahi no hay nada que perder. Sin Rocola OS, todo como XP.
// LO GRANDE (ROCOLA_IA_DATOS, Nativo/DatosGrandes.cs): si su carpeta esta llena se sigue usando (no cae en la carpeta de datos, que se llenaria detras);
// con otro error, como antes (cae en la carpeta de datos con lo grande contenido, que ya cuida que no crezca: RocolaOs.DatosContenida.cs).
// Nada de aqui llama a Form1.CarpetaDatos: corre MIENTRAS se decide (dentro de su candado).
using System;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsDatosLlena
    {
        private static volatile string motivo, motivoGrande;   // null: no paso nada
        private static volatile string carpeta;                // la carpeta de datos que se quedo sin poder escribirse
        // lo que se apunta en la bitacora al arrancar (null si la carpeta de datos se uso sin problema)
        internal static string Motivo { get { return motivo; } }
        internal static string MotivoGrande { get { return motivoGrande; } }

        // LA CARPETA DE DATOS (gancho g1770, en el catch de Form1.CarpetaDatos): true si se sigue usando «d» aunque no se pudo escribir en ella
        internal static bool Sigue(string d, Exception ex)
        {
            try
            {
                if (!RocolaOs.Activo || string.IsNullOrEmpty(d)) return false;
                bool lleno = EsDiscoLleno(ex), datos = TieneDatos(d);
                if (!lleno && !datos) return false;
                string m = "no se pudo escribir en la carpeta de datos " + d + " (" + (ex != null ? ex.Message : "?") + "): "
                    + (lleno ? "el disco esta lleno" : "ya tiene los datos de la rocola")
                    + "; se sigue usando (se lee lo que hay: creditos, cola, lo aprendido; lo nuevo no se guarda hasta que haya sitio) y NO se cambia a la carpeta del programa";
                carpeta = d; motivo = m;
                try { Console.Error.WriteLine("rocola-xp: " + m); } catch { }
                return true;
            }
            catch { return false; }
        }

        // LO GRANDE (Nativo/DatosGrandes.cs, en su catch): true si se sigue usando «d» (solo con el disco lleno)
        internal static bool SigueGrande(string d, Exception ex)
        {
            try
            {
                if (!RocolaOs.Activo || string.IsNullOrEmpty(d) || !EsDiscoLleno(ex)) return false;
                string m = "no se pudo escribir en la carpeta de lo grande " + d + " (" + (ex != null ? ex.Message : "?") + "): el disco esta lleno; se sigue usando (lo que ya esta se lee) y no cae en la carpeta de datos";
                motivoGrande = m;
                try { Console.Error.WriteLine("rocola-xp: " + m); } catch { }
                return true;
            }
            catch { return false; }
        }

        // «No space left on device» (ENOSPC, 28; o la cuota, EDQUOT, 122): en Linux .NET pone el errno en HResult. En Windows, ERROR_DISK_FULL (112) o
        // ERROR_HANDLE_DISK_FULL (39), por si acaso.
        internal static bool EsDiscoLleno(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                if (!(e is IOException)) continue;
                int h = e.HResult & 0xFFFF;
                if (h == 28 || h == 122 || h == 112 || h == 39) return true;
            }
            return false;
        }

        // la carpeta existe y tiene algo que no sea la prueba de escritura de XP
        internal static bool TieneDatos(string d)
        {
            try
            {
                if (!Directory.Exists(d)) return false;
                foreach (string e in Directory.EnumerateFileSystemEntries(d))
                    if (!Path.GetFileName(e).StartsWith("rocola_escribible_", StringComparison.Ordinal)) return true;
            }
            catch { }
            return false;
        }

        // lo que se dice en Ctrl+F3 -> Equipo -> Estado y en el telefono mientras siga sin poder escribirse
        internal const string Aviso = "Al prender no se pudo escribir en su carpeta de datos: la rocola sigue con lo que tenía (créditos, fila y lo aprendido), pero lo nuevo no se guarda.";
        // PARA CTRL+F3 Y EL TELEFONO: la carpeta de datos se quedo sin poder escribirse al arrancar y AUN no se puede (la misma prueba de 1 byte de XP, como
        // mucho cada 30 s). Sin nada al arrancar, false sin tocar el disco.
        private static readonly object cerrojo = new object();
        private static long miradoMs = long.MinValue / 2;
        private static bool sigueSinPoder;
        internal static bool NoPuedeEscribir()
        {
            string d = carpeta;
            if (d == null) return false;
            lock (cerrojo)
            {
                long ahora = Environment.TickCount64;
                if (ahora - miradoMs < 30000) return sigueSinPoder;
                miradoMs = ahora;
                try
                {
                    string prueba = Path.Combine(d, "rocola_escribible_" + Guid.NewGuid().ToString("N") + ".tmp");
                    using (FileStream sonda = new FileStream(prueba, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) sonda.WriteByte(1);
                    sigueSinPoder = false;
                }
                catch { sigueSinPoder = true; }
                return sigueSinPoder;
            }
        }
        // (la 59, sistema-bug-1) lo aprendido (datos.img) no monto al prender: el arranque (initramfs/init y S99rocola) deja /run/rocola-sin-aprendido
        internal const string AvisoSinAprendido = "Al prender no se pudo abrir lo aprendido: la rocola abrió como nueva. Lo de antes no se ha borrado. Apaga y prende; si sigue, avisa a quien la cuida.";
        internal static bool SinAprendido()
        {
            try { return RocolaOs.Activo && File.Exists(RocolaOs.Run("rocola-sin-aprendido")); }
            catch { return false; }
        }
        // (pruebas) olvidar lo decidido
        internal static void ReiniciaPrueba() { motivo = null; motivoGrande = null; carpeta = null; lock (cerrojo) miradoMs = long.MinValue / 2; }
    }
}
