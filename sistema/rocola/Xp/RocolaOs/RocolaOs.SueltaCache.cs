// (la 67, sistema-2) EL REPASO SUELTA DE LA CACHE DEL NUCLEO LO QUE YA MIDIO. Mide cientos de canciones por hora y cada una se quedaba en la cache de archivos,
// empujando lo que si se vuelve a usar y manteniendo a kswapd reciclando. Al acabar cada una (solo las del repaso, no las de la cola) se le dice al nucleo que
// ya no la necesita (posix_fadvise DONTNEED): el archivo y, si es un «MP3» que en realidad es otro formato, tambien su copia en WAV, que es la que se leyo.
// La que suena y la que sigue no se tocan. No cambia ningun calculo: la medida ya esta hecha.
using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Rocola
{
    internal static class RocolaOsSueltaCache
    {
        [DllImport("libc", SetLastError = true)] private static extern int posix_fadvise(int fd, long desde, long largo, int consejo);
        private static volatile string suena, sigue;
        // (hilo de la pantalla, cada latido) las dos que no se sueltan
        internal static void Guarda(string laQueSuena, string laQueSigue) { suena = laQueSuena; sigue = laQueSigue; }
        internal static bool Guardada(string ruta) { return string.Equals(ruta, suena, StringComparison.OrdinalIgnoreCase) || string.Equals(ruta, sigue, StringComparison.OrdinalIgnoreCase); }
        // (hilo del repaso) true si se solto el archivo
        internal static bool De(string ruta)
        {
            if (ruta == null || ruta.StartsWith("spotify:", StringComparison.Ordinal) || Guardada(ruta)) return false;
            bool hecho = Suelta(ruta);
            try { if (ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && NoEsMp3.OtroFormato(ruta) != null) { string wav = RocolaOsConvertidas.Lista(ruta); if (wav != null) Suelta(wav); } }
            catch { }
            return hecho;
        }
        private static bool Suelta(string ruta)
        {
            try { using (SafeFileHandle h = File.OpenHandle(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return posix_fadvise((int)h.DangerousGetHandle(), 0, 0, 4) == 0; }
            catch { return false; }
        }
    }
}
