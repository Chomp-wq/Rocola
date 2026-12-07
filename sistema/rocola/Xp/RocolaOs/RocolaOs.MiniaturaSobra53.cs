// (la 53, encargo I, L1; gancho g892 de SaveThumb en Codigo/Form1.Biblioteca.cs)
using System;
using System.IO;

namespace Rocola
{
    public partial class Form1
    {
        // true si la miniatura PNG de esa portada NO se guarda: las portadas de Spotify (en /run, memoria sin swap) y las del catalogo (la cache de la pared) ya son
        // JPEG de 250-300 px, que se decodifican y se llevan a 256 px igual de rapido que leer un PNG de 140 KB, y lo que sale es IGUAL BYTE A BYTE
        // (`rocola-xp --prueba-miniatura-png`). Antes, cada portada de Spotify ocupaba 6 veces mas en /run como PNG.
        // cacheFile es la identidad que da ThumbCachePath: ya viene dentro de la carpeta «miniaturas» de esas dos caches (g43).
        internal static bool RocolaOsMiniaturaSobra(string cacheFile)
        {
            if (cacheFile == null) return false;
            string pg = RocolaOsPgPortadas.CarpetaConBarra;
            if (pg != null && cacheFile.StartsWith(pg + "miniaturas/", StringComparison.Ordinal)) return true;
            string d = RocolaOsSpotifyCatalogoPortadas.Carpeta;
            if (d == null) return false;
            return cacheFile.StartsWith(Path.Combine(Path.GetDirectoryName(d.TrimEnd('/')) ?? d, "miniaturas") + "/", StringComparison.Ordinal);
        }
    }
}
