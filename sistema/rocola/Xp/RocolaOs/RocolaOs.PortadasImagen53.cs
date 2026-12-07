// LA 53, encargo I (como cargan las imagenes). Lo comun de las portadas que se bajan de la red:
// (L2) UNA RESPUESTA 200 QUE NO ES UNA IMAGEN (la pagina de error de un proxy, un archivo cortado o vacio) ya no se guarda como portada: antes quedaba como
//      <id>.jpg, XP no la podia decodificar y la casilla se quedaba sin imagen para siempre. Se mira la cabecera (JPEG FF D8 FF, PNG 89 50 4E 47, WebP RIFF....WEBP).
// (L3) las portadas de Spotify piden HTTP/2 y bajan solas a 1.1 si el servidor no lo habla (una conexion calentada para todas).
using System;
using System.IO;
using System.Net;
using System.Net.Http;

internal sealed class RocolaOsNoEsImagen : Exception
{
    internal RocolaOsNoEsImagen() : base("no es una imagen") { }
}

internal static class RocolaOsPortadaBytes
{
    // true si los primeros bytes son de un JPEG, un PNG o un WebP
    internal static bool EsImagen(byte[] b, int largo)
    {
        if (b == null || largo < 4) return false;
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return true;
        if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return true;
        if (largo >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return true;
        return false;
    }
    // el archivo de la cache: sus primeros bytes (true tambien si no se pudo mirar: que no se borre lo que no se sabe)
    internal static bool ArchivoEsImagen(string ruta)
    {
        try
        {
            using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None))
            {
                byte[] b = new byte[12]; int n = 0, k;
                while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0) n += k;
                return EsImagen(b, n);
            }
        }
        catch { return true; }
    }
    // (L3) una peticion de portada con HTTP/2 si se puede y 1.1 si no
    internal static HttpRequestMessage Pide(HttpMethod m, string url)
    {
        return new HttpRequestMessage(m, url) { Version = HttpVersion.Version20, VersionPolicy = HttpVersionPolicy.RequestVersionOrLower };
    }
}
