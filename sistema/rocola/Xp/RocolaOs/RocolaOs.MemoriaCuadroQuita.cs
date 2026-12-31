// QUE DIBUJAR NO PIDA MEMORIA: LO QUE SE QUITA DE LOS RELOJES DE LA PANTALLA (la 55, B12, encargo MC). Lo que el reloj de la cancion (dos veces por
// segundo) y el de las esperas pedian en el hilo de la pantalla aunque no hicieran nada: ganchos g1240 a g1242, automaticos (no cambian nada de lo que se
// ve ni de lo que se oye).
using System;
using System.Collections.Generic;
using System.IO;

namespace Rocola
{
    public partial class Form1
    {
        // g1240 (Codigo/Form1.Video.cs, ProgressTimer_Tick): PreparaSiguienteSinPausa (Codigo/Form1.SinPausa.cs) tiene dos funciones anonimas que capturan
        // 's' y 'tablaConversion'; C# arma ese cierre AL ENTRAR al metodo, y como el reloj lo llama cada 500 ms, pedia memoria aunque saliera en la primera
        // linea (con la cola vacia, que es lo normal en el reposo con la ultima cancion). Aqui las MISMAS condiciones con que sale sin hacer nada, sin armar
        // nada: si alguna dice que no, no se llama. (Cuando todas dicen que si, se llama y hace lo de siempre, con su cierre.)
        internal bool RocolaOsSiguienteTocaPreparar()
        {
            Encadenado s = secuencia;
            if (s == null || cadenaPreparada != null || cadenaSonando == null) return false;
            if (nowPlaying == null || nowPlaying.IsVideo || videoOn || audioOpeningForMeasurement || output == null) return false;
            if (s.Terminado || s.HayRelevoPendiente || queue.Count == 0) return false;
            PlayItem sig = queue[0];
            if (sig == null || sig.IsVideo || sig.Song == null || sig.Song.Path == null) return false;
            IAudioSource r = reader;
            if (r == null || lookahead == null) return false;
            double quedan;
            try { quedan = (r.TotalTime - r.CurrentTime).TotalSeconds; } catch { return false; }
            return quedan <= PreparaAntesSeg;
        }

        // EL DESTINO DE LA MUSICA DEL TELEFONO, cada 10 s (RocolaOsIdeasLate): leia y cortaba /proc/mounts entero (unos 40 KB cada vez). Ahora se vuelve a calcular solo
        // si cambio lo que lo decide: el contenido de /proc/mounts (su huella), las carpetas de musica o la marca del disco sin revisar; si no, sale lo mismo de antes.
        private long rocolaOsDestHuella = long.MinValue, rocolaOsDestMs = long.MinValue / 2; private string[] rocolaOsDestRaices; private string rocolaOsDestDestino, rocolaOsDestMotivo; private bool rocolaOsDestRevisar;
        private static string rocolaOsDestRevisarRuta;
        // (la 70) en el hilo de las carpetas de musica, uno a la vez (RocolaOs.RaicesDetras.cs)
        internal string RocolaOsMusicaDestinoCache(IList<string> raices, out string destino)
        {
            string f = Environment.GetEnvironmentVariable("ROCOLA_ARCHIVOS_MONTAJES");
            long h = RocolaOsLecturaBarata.Huella(string.IsNullOrEmpty(f) ? "/proc/mounts" : f);
            bool rev;
            try { rev = File.Exists(rocolaOsDestRevisarRuta ?? (rocolaOsDestRevisarRuta = RocolaOs.Run("rocola-disco-revisar"))); } catch { rev = false; }
            string[] ant = rocolaOsDestRaices;
            // (al juntar) y como mucho cada 2 min se calcula de nuevo aunque nada de eso cambie: el destino tambien mira si las carpetas existen
            long ahoraMs = Environment.TickCount64;
            bool igual = h != -1 && h == rocolaOsDestHuella && rev == rocolaOsDestRevisar && ant != null && ant.Length == raices.Count && ahoraMs - rocolaOsDestMs < 120000;
            for (int i = 0; igual && i < ant.Length; i++) if (!string.Equals(ant[i], raices[i], StringComparison.Ordinal)) igual = false;
            if (igual) { destino = rocolaOsDestDestino; return rocolaOsDestMotivo; }
            string d; string motivo = RocolaOsMusicaDestinoDe(raices, out d);
            destino = d;
            rocolaOsDestHuella = h; rocolaOsDestMs = ahoraMs; rocolaOsDestRevisar = rev; rocolaOsDestDestino = d; rocolaOsDestMotivo = motivo;
            string[] copia = new string[raices.Count]; raices.CopyTo(copia, 0); rocolaOsDestRaices = copia;
            return motivo;
        }

        // g1241 (ProgressTimer_Tick): «1:23 / 4:56». Fmt da los minutos enteros y los segundos de cada tiempo: el texto solo cambia cuando cambia alguno de los dos,
        // asi que se guarda y se devuelve el mismo hasta entonces (una vez por segundo se arma uno; antes, dos).
        private string rocolaOsTiempoTxt; private int rocolaOsTiempoA = int.MinValue, rocolaOsTiempoB = int.MinValue;
        internal string RocolaOsTiempoTexto(TimeSpan cur, TimeSpan tot)
        {
            int a = (int)cur.TotalMinutes * 100 + cur.Seconds, b = (int)tot.TotalMinutes * 100 + tot.Seconds;
            string t = rocolaOsTiempoTxt;
            if (t != null && a == rocolaOsTiempoA && b == rocolaOsTiempoB) return t;
            t = Fmt(cur) + " / " + Fmt(tot);
            rocolaOsTiempoTxt = t; rocolaOsTiempoA = a; rocolaOsTiempoB = b;
            return t;
        }
    }
}

namespace Rocola
{
    // LECTURAS DE /proc SIN MEMORIA NUEVA (la 55, B12): lo que el latido leia con cadenas y arreglos nuevos cada vez.
    internal static class RocolaOsLecturaBarata
    {
        // lo que Environment.WorkingSet da (la memoria residente), de /proc/self/statm: la segunda cifra son paginas. Environment.WorkingSet lee y corta en
        // cadenas todo /proc/self/status (unos 6 KB por llamada). Si /proc no contesta, el de siempre.
        internal static long WorkingSet()
        {
            try
            {
                using (Microsoft.Win32.SafeHandles.SafeFileHandle h = File.OpenHandle("/proc/self/statm", FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    Span<byte> b = stackalloc byte[128];
                    int n = RandomAccess.Read(h, b, 0);
                    int i = 0;
                    while (i < n && b[i] != (byte)' ') i++;   // la primera cifra (el tamano total)
                    while (i < n && b[i] == (byte)' ') i++;
                    long pag = 0; int k = i;
                    while (k < n && b[k] >= (byte)'0' && b[k] <= (byte)'9') { pag = pag * 10 + (b[k] - (byte)'0'); k++; }
                    if (k > i && pag > 0) return pag * Environment.SystemPageSize;
                }
            }
            catch { }
            return Environment.WorkingSet;
        }

        // una huella (FNV-1a) del contenido de un archivo, leido en un arreglo que se reusa (por ejemplo /proc/mounts). -1 si no se pudo leer.
        private static byte[] bufHuella = new byte[16384];
        internal static long Huella(string ruta)
        {
            try
            {
                lock (bufHuella)
                {
                    using (Microsoft.Win32.SafeHandles.SafeFileHandle h = File.OpenHandle(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        ulong hash = 14695981039346656037UL; long off = 0;
                        for (; ; )
                        {
                            int n = RandomAccess.Read(h, bufHuella, off);
                            if (n <= 0) break;
                            for (int i = 0; i < n; i++) { hash ^= bufHuella[i]; hash *= 1099511628211UL; }
                            off += n;
                            if (off > (1 << 22)) break;
                        }
                        return (long)(hash >> 1) + off;
                    }
                }
            }
            catch { return -1; }
        }
    }
}
