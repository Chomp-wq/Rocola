// (la 67, sistema-2) EL REPASO SUELTA DE LA CACHE DEL NUCLEO LO QUE YA MIDIO. Mide cientos de canciones por hora y cada una se quedaba en la cache de archivos,
// empujando lo que si se vuelve a usar y manteniendo a kswapd reciclando. Al acabar cada una (solo las del repaso, no las de la cola) se le dice al nucleo que
// ya no la necesita (posix_fadvise DONTNEED): el archivo y, si es un «MP3» que en realidad es otro formato, tambien su copia en WAV, que es la que se leyo.
// La que suena y la que sigue no se tocan. No cambia ningun calculo: la medida ya esta hecha. `rocola-xp --prueba-suelta-cache` lo comprueba con mincore.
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
            string wav = null;   // (primero mirar si es otro formato y despues soltar: mirar la cabecera la vuelve a meter en la cache)
            try { if (ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && NoEsMp3.OtroFormato(ruta) != null) wav = RocolaOsConvertidas.Lista(ruta); }
            catch { }
            if (wav != null) Suelta(wav);
            return Suelta(ruta);
        }
        private static bool Suelta(string ruta)
        {
            try { using (SafeFileHandle h = File.OpenHandle(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return posix_fadvise((int)h.DangerousGetHandle(), 0, 0, 4) == 0; }
            catch { return false; }
        }
    }

    internal static class RocolaOsPruebaSueltaCache
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-suelta-cache", Corre); }
        [DllImport("libc", SetLastError = true)] private static extern IntPtr mmap(IntPtr donde, nint largo, int prot, int modo, int fd, long desde);
        [DllImport("libc", SetLastError = true)] private static extern int munmap(IntPtr donde, nint largo);
        [DllImport("libc", SetLastError = true)] private static extern int mincore(IntPtr donde, nint largo, byte[] cuales);
        // cuantas paginas del archivo hay en la cache del nucleo
        private static int Paginas(string ruta)
        {
            using (SafeFileHandle h = File.OpenHandle(ruta))
            {
                nint n = (nint)RandomAccess.GetLength(h); byte[] c = new byte[(n + 4095) / 4096];
                IntPtr p = mmap(IntPtr.Zero, n, 1, 1, (int)h.DangerousGetHandle(), 0);
                if (p == new IntPtr(-1)) return -1;
                try { if (mincore(p, n, c) != 0) return -1; } finally { munmap(p, n); }
                int k = 0; foreach (byte b in c) k += b & 1; return k;
            }
        }
        private static void Pon(string ruta, byte[] cabeza)
        {
            byte[] b = new byte[3000000]; cabeza.CopyTo(b, 0);
            using (FileStream f = new FileStream(ruta, FileMode.Create)) { f.Write(b, 0, b.Length); f.Flush(true); }
            File.ReadAllBytes(ruta);   // (en la cache, como despues de medirla)
        }
        // (la carpeta, en un disco de verdad: lo de un tmpfs no se puede soltar)
        private static int Corre(string[] a)
        {
            int mal = 0;
            Action<bool, string> es = (ok, que) => { if (!ok) mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); };
            string d = Path.Combine(a != null && a.Length > 1 ? a[1] : Path.GetTempPath(), "suelta-" + Environment.ProcessId), antes = Environment.GetEnvironmentVariable("ROCOLA_CONVERTIDAS");
            Directory.CreateDirectory(d);
            try
            {
                Environment.SetEnvironmentVariable("ROCOLA_CONVERTIDAS", d);
                string mp3 = Path.Combine(d, "uno.mp3"), m4a = Path.Combine(d, "otro.mp3"), suena = Path.Combine(d, "suena.mp3"), sigue = Path.Combine(d, "sigue.mp3");
                byte[] esMp3 = { 0xFF, 0xFB, 0x90, 0x64 }, esM4a = { 0, 0, 0, 24, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'M', (byte)'4', (byte)'A', (byte)' ' };
                Pon(mp3, esMp3); Pon(m4a, esM4a); Pon(suena, esM4a); Pon(sigue, esMp3);
                string wav = RocolaOsConvertidas.RutaDe(RocolaOsConvertidas.Clave(m4a)), wavSuena = RocolaOsConvertidas.RutaDe(RocolaOsConvertidas.Clave(suena));
                Pon(wav, esMp3); Pon(wavSuena, esMp3);
                RocolaOsSueltaCache.Guarda(suena, sigue);
                int n = Paginas(mp3);
                es(n > 700, "leida entera, queda en la cache: " + n + " paginas");
                es(RocolaOsSueltaCache.De(mp3) && Paginas(mp3) == 0, "al soltarla, ninguna: " + Paginas(mp3));
                es(RocolaOsSueltaCache.De(m4a) && Paginas(m4a) == 0 && Paginas(wav) == 0, "una de otro formato: ni ella ni su copia en WAV: " + Paginas(m4a) + ", " + Paginas(wav));
                es(!RocolaOsSueltaCache.De(suena) && Paginas(suena) == n && Paginas(wavSuena) == n, "la que suena y su copia no se tocan: " + Paginas(suena) + ", " + Paginas(wavSuena));
                es(!RocolaOsSueltaCache.De(sigue) && Paginas(sigue) == n, "la que sigue no se toca: " + Paginas(sigue));
                RocolaOsSueltaCache.Guarda(null, null);
                es(RocolaOsSueltaCache.De(suena) && Paginas(suena) == 0 && Paginas(wavSuena) == 0, "cuando ya no suena, si");
                es(!RocolaOsSueltaCache.De(null) && !RocolaOsSueltaCache.De("spotify:track:x") && !RocolaOsSueltaCache.De(Path.Combine(d, "no esta.mp3")), "nada, una de Spotify o una que ya no esta: no truena");
            }
            finally { Environment.SetEnvironmentVariable("ROCOLA_CONVERTIDAS", antes); try { Directory.Delete(d, true); } catch { } }
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "HAY FALLOS: " + mal);
            return mal == 0 ? 0 : 1;
        }
    }
}
