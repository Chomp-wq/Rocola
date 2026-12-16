// ROCOLA OS (la 55, ARR55 E4): LOS ARCHIVOS QUE LA MEDIDA NO PUDO ABRIR. «Revisar la biblioteca» (X9, RocolaOs.Dueno55Revisa.cs) no lee ningun archivo de
// musica: sus «Archivos danados» eran solo los que la rocola ya no pudo abrir al TOCARLOS en esta sesion (Codigo/AperturaAudio.cs, danadas) o los
// incompatibles (rocola_incompatibles.txt). Un MP3 roto que nadie habia pedido no salia nunca (en las capturas de la 55, CAP55: «No hay archivos
// danados» con un MP3 roto en la biblioteca). La medida de fondo (RocolaOs.MedidaTabla.cs) SI abre cada cancion para medirla: si al abrirla falla por
// el ARCHIVO (la misma regla que al tocarla: Form1.EsArchivoDanado; un fallo del disco no cuenta), se apunta aqui con su firma (tamano y fechas) y la
// revision lo pone en la lista. Como las de AperturaAudio: solo en esta sesion, y si el archivo cambia deja de contar. Nada se escribe ni se lee de mas.
using System;
using System.Collections.Concurrent;

namespace Rocola
{
    internal static class RocolaOsDanadasMedida
    {
        internal const int Tope = 4096;
        private static readonly ConcurrentDictionary<string, string> tabla = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        internal static int Cuantas { get { return tabla.Count; } }

        // la medida no pudo abrir 'ruta' por 'ex': si es del archivo (no del disco), se recuerda con su firma
        internal static void Apunta(string ruta, Exception ex)
        {
            try
            {
                if (string.IsNullOrEmpty(ruta) || ruta.StartsWith("spotify:", StringComparison.Ordinal) || !Form1.EsArchivoDanado(ex)) return;
                string firma = Form1.AudioFileSignature(ruta);
                if (firma == null) return;   // si ni existe, es el disco
                if (tabla.Count >= Tope) tabla.Clear();   // tope: nunca crece sin limite
                tabla[ruta] = firma;
            }
            catch { }
        }
        // ¿la medida no la pudo abrir, y sigue siendo el mismo archivo?
        internal static bool Esta(string ruta)
        {
            string antes;
            if (string.IsNullOrEmpty(ruta) || tabla.IsEmpty || !tabla.TryGetValue(ruta, out antes)) return false;
            if (antes == Form1.AudioFileSignature(ruta)) return true;
            tabla.TryRemove(ruta, out antes);   // cambio (o ya no esta): que se vuelva a intentar
            return false;
        }
        internal static void Quita(string ruta) { string x; if (ruta != null) tabla.TryRemove(ruta, out x); }
        internal static void Vacia() { tabla.Clear(); }   // (pruebas)
    }

    public partial class Form1
    {
        // (pruebas: --prueba-dueno55) abrir para medir como la medida de fondo: true si abrio
        internal static bool RocolaOsMedidaAbrePrueba(string ruta) { IAudioSource s = RocolaOsAbreParaMedir(ruta); if (s == null) return false; try { s.Dispose(); } catch { } return true; }
    }
}
