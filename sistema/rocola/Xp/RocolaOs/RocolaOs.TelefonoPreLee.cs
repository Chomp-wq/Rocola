// (la 68) LO QUE LA PANTALLA VA A MIRAR DEL DISCO AL PEDIR DESDE EL CELULAR, mirado antes por el hilo del servidor. Con nada sonando, «poner» hacia esperar a la pantalla tres
// veces (la fecha del archivo y dos lecturas de la etiqueta: con un disco de 8 ms por espera, 24 ms). Aqui, en el hilo que recibe la orden y antes de encargarla: la fecha, los
// primeros 16 KB (la etiqueta y los datos del MP3) y los ultimos 128 bytes; quedan en la memoria del nucleo y la pantalla los encuentra ahi. No cambia nada de lo que se hace:
// si algo falla, la pantalla lee como antes. La fila no lo necesita (la siguiente ya la lee entera el calentador).
using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsTelPreLee
    {
        // que ruta es cada id (o ref) y que rutas tiene cada disco ensenado: lo apunta la pantalla al armar la respuesta (tfRes es solo suyo)
        private static readonly ConcurrentDictionary<string, string> canciones = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private static readonly ConcurrentDictionary<string, string[]> discos = new ConcurrentDictionary<string, string[]>(StringComparer.Ordinal);
        private const int TopeCanciones = 4000, TopeDiscos = 200, TopeDeUnDisco = 60;
        internal static int Leidas;   // (las pruebas)

        internal static void Cancion(string id, string ruta)
        {
            if (id == null || ruta == null) return;
            if (canciones.Count >= TopeCanciones) canciones.Clear();   // (lo que se pierda lo lee la pantalla, como antes)
            canciones[id] = ruta;
        }
        internal static void Disco(string clave, List<string> rutas)
        {
            if (clave == null || rutas == null) return;
            if (discos.Count >= TopeDiscos) discos.Clear();
            discos[clave] = rutas.GetRange(0, Math.Min(rutas.Count, TopeDeUnDisco)).ToArray();
        }
        // en el hilo del servidor (cualquiera menos el de la pantalla)
        internal static void Antes(string orden, Dictionary<string, string> q)
        {
            try
            {
                if (q == null) return;
                string v, ruta; string[] l;
                if (orden == "api/pedir/poner") { if (q.TryGetValue("id", out v) && v != null && canciones.TryGetValue(v, out ruta)) Lee(ruta); }
                else if (orden == "api/c59/pon-disco") { if (q.TryGetValue("clave", out v) && v != null && discos.TryGetValue(v, out l)) foreach (string r in l) Lee(r); }
            }
            catch (Exception ex) { RocolaOs.Falla("telefono", "leer por adelantado lo pedido (lo lee la pantalla)", ex); }
        }
        internal static void Lee(string ruta)
        {
            if (ruta == null || !ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return;
            byte[] b = ArrayPool<byte>.Shared.Rent(16384);
            try
            {
                if (!File.Exists(ruta)) return;
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1))
                {
                    int n = 0, k;
                    while (n < 16384 && (k = fs.Read(b, n, 16384 - n)) > 0) n += k;
                    if (fs.Length > 128) { fs.Seek(-128, SeekOrigin.End); fs.ReadExactly(b, 0, 128); }
                }
                System.Threading.Interlocked.Increment(ref Leidas);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            finally { ArrayPool<byte>.Shared.Return(b); }
        }
    }
}
