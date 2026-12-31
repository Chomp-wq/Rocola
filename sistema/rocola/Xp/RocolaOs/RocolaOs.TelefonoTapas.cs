// ROCOLA OS (la 57, 16-12-2026, el dueno: «la cola debe verse asi, con un estilo mas moderno, y al buscar canciones debe verse la imagen de su portada y poder leer el nombre completo!»;
// escogio «Solo el telefono»): LAS PORTADAS DE «POR PEDIR» EN EL TELEFONO (la fila y los resultados de buscar).
// Antes la fila solo ensenaba la portada si ya estaba en la memoria de la pantalla (api/portada, de las ideas de TB) y los resultados de buscar no tenian ninguna. Ahora:
//   - Cada cancion de la fila y cada resultado lleva «pv»: un id corto de la ruta de su portada (la del disco de la biblioteca, o la de Spotify en /run). Solo se sirve lo que esta
//     apuntado aqui: nada de rutas que mande el telefono.
//   - GET api/pedir/portada?id=X (&g=1, la grande de arriba) devuelve un JPEG cuadrado de 128 px (o 256) recortado al centro. Si aun no esta hecho, lo encarga y espera como mucho
//     0,3 s; si no llega, «aun no» (404) y la pagina vuelve a pedirla un poco despues. La conexion nunca se queda colgada (el servidor solo atiende 8 a la vez).
//   - UN hilo de fondo (nice 19, «telefono:portadas») lee y reduce de una en una, primero la ULTIMA que se pidio (lo que se ve ahora). Lee la miniatura que la rocola ya tiene
//     guardada (256 px) y, si no hay, la portada original reducida al leerla (JPEG a 1/2, 1/4 o 1/8). Nunca el hilo de la pantalla ni el del sonido.
//   - La de Spotify que aun no esta en /run se pide con lo de siempre (RocolaOsSpotify.PidePortada: solo de los servidores de imagenes de Spotify, un hilo, una vez).
//   - Topes: 2 000 ids apuntados, 160 chicas y 12 grandes en memoria (menos de 2 MB), 48 esperando; las que fallan no se vuelven a leer en 10 min.
// Todo vive con la clave telefono_pedir (F12): apagada, la ruta da 404 y la pagina no pide nada.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsTelefonoTapas
    {
        internal const string Nombre = "telefono:portadas";
        internal const int Lado = 128, LadoGrande = 256, Calidad = 74;
        private const int TopeIds = 2000, TopeChicas = 160, TopeGrandes = 12, TopeEspera = 48, EsperaMs = 300;
        private const long FalloMs = 600000;

        private sealed class Tapa { internal string Ruta; internal RocolaOsSpotifyPista Sp; internal long Uso; }
        private static readonly object cj = new object();
        private static readonly Dictionary<string, Tapa> ids = new Dictionary<string, Tapa>(StringComparer.Ordinal);
        private static readonly Dictionary<string, byte[]> hechas = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private static readonly LinkedList<string> ordenChicas = new LinkedList<string>(), ordenGrandes = new LinkedList<string>();
        private static readonly Dictionary<string, long> fallos = new Dictionary<string, long>(StringComparer.Ordinal);
        private static readonly List<string> esperan = new List<string>();   // claves «id» o «id/g»; la ultima es la primera que se hace
        private static Thread hilo;
        private static readonly AutoResetEvent hay = new AutoResetEvent(false);
        internal static long Leidas, Servidas, AunNo;   // (para las pruebas y la medida)
        internal static void PruebaEnvejece(long ms) { lock (cj) foreach (string k in new List<string>(fallos.Keys)) fallos[k] -= ms; }

        private static long usos;   // (con cj)
        // el id de una portada (la misma ruta da siempre el mismo id en esta sesion); "" sin portada
        internal static string Apunta(string ruta, RocolaOsSpotifyPista sp)
        {
            if (string.IsNullOrEmpty(ruta)) return "";
            string id = Id(ruta);
            lock (cj)
            {
                Tapa t;
                if (ids.TryGetValue(id, out t)) { t.Uso = ++usos; if (sp != null && t.Sp == null) t.Sp = sp; return id; }
                // (la 65) lleno: se van las 500 que hace mas que nadie ensena. Antes se borraban todas, y las portadas que un telefono aun pedia de lo que tenia en
                // pantalla daban «no» hasta buscar otra vez
                if (ids.Count >= TopeIds)
                {
                    List<KeyValuePair<string, Tapa>> l = new List<KeyValuePair<string, Tapa>>(ids);
                    l.Sort((a, b) => a.Value.Uso.CompareTo(b.Value.Uso));
                    for (int i = 0; i < TopeIds / 4; i++) ids.Remove(l[i].Key);
                }
                ids[id] = new Tapa { Ruta = ruta, Sp = sp, Uso = ++usos };
            }
            return id;
        }
        private static string Id(string s)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture).Substring(4);
        }

        // GET api/pedir/portada?id=X[&g=1] (en el hilo de la conexion)
        internal static RocolaOsIdeasRespuesta Ruta(Dictionary<string, string> q)
        {
            if (!RocolaOsTelefonoPedir.Activa) return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"no\"}");
            string id, g; if (!q.TryGetValue("id", out id) || id.Length != 12) return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"no\"}");
            bool grande = q.TryGetValue("g", out g) && g == "1";
            string clave = grande ? id + "/g" : id;
            byte[] j;
            lock (cj)
            {
                if (!ids.ContainsKey(id)) return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"no\"}");
                long f; if (fallos.TryGetValue(clave, out f)) { if (Environment.TickCount64 - f < FalloMs) return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"no\"}"); fallos.Remove(clave); }   // (ya vencido: se intenta de verdad; si se quedaba apuntado, la espera de abajo contestaba «no» sin esperar)
                if (!hechas.TryGetValue(clave, out j))
                {
                    esperan.Remove(clave); esperan.Add(clave);
                    if (esperan.Count > TopeEspera) esperan.RemoveAt(0);
                    Arranca();
                    hay.Set();
                    long hasta = Environment.TickCount64 + EsperaMs;
                    while (!hechas.TryGetValue(clave, out j))
                    {
                        if (fallos.ContainsKey(clave)) return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"no\"}");
                        int falta = (int)(hasta - Environment.TickCount64);
                        if (falta <= 0 || !Monitor.Wait(cj, falta)) break;
                    }
                }
                if (j == null) { AunNo++; return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"aun no\"}"); }
                Usada(clave, grande);
                Servidas++;
            }
            return new RocolaOsIdeasRespuesta { Tipo = "image/jpeg", Cuerpo = j, Extra = "Cache-Control: private, max-age=600\r\n" };
        }
        private static void Usada(string clave, bool grande)
        {
            LinkedList<string> o = grande ? ordenGrandes : ordenChicas;
            LinkedListNode<string> n = o.Find(clave); if (n != null) { o.Remove(n); o.AddLast(n); }
        }
        private static void Arranca()
        {
            if (hilo != null) return;
            hilo = RocolaOs.Hilo(Nombre, Trabaja);   // (nice 19, de fondo)
        }

        private static void Trabaja()
        {
            while (true)
            {
                string clave = null; Tapa t = null;
                lock (cj)
                {
                    while (esperan.Count > 0 && clave == null)
                    {
                        string c = esperan[esperan.Count - 1]; esperan.RemoveAt(esperan.Count - 1);
                        if (hechas.ContainsKey(c)) continue;
                        string id = c.EndsWith("/g", StringComparison.Ordinal) ? c.Substring(0, c.Length - 2) : c;
                        if (ids.TryGetValue(id, out t)) clave = c;
                    }
                }
                if (clave == null) { hay.WaitOne(5000); continue; }
                bool grande = clave.EndsWith("/g", StringComparison.Ordinal);
                byte[] j = null; bool falla = false;
                try
                {
                    string ruta = t.Ruta;
                    if (t.Sp != null && !File.Exists(ruta))
                    {
                        // la de Spotify aun no esta en /run: se pide (una vez) y esta vuelta no da nada; el telefono la vuelve a pedir
                        try { RocolaOsSpotify.PidePortada(t.Sp); } catch { }
                    }
                    else if (!File.Exists(ruta)) falla = true;
                    else { j = Form1.RocolaOsTapaJpeg(ruta, grande ? LadoGrande : Lado); falla = j == null; if (j != null) Interlocked.Increment(ref Leidas); }
                }
                catch (Exception ex) { falla = true; RocolaOs.Falla(Nombre, "una portada para el telefono", ex); }
                lock (cj)
                {
                    if (j != null)
                    {
                        LinkedList<string> o = grande ? ordenGrandes : ordenChicas; int tope = grande ? TopeGrandes : TopeChicas;
                        while (o.Count >= tope) { hechas.Remove(o.First.Value); o.RemoveFirst(); }
                        hechas[clave] = j; o.AddLast(clave);
                    }
                    else if (falla) { if (fallos.Count > 500) fallos.Clear(); fallos[clave] = Environment.TickCount64; }
                    Monitor.PulseAll(cj);
                }
            }
        }
    }

    public partial class Form1
    {
        // (hilo de fondo) el JPEG cuadrado de lado x lado de una portada: la miniatura que la rocola ya guardo (256 px) o, si no, la original reducida al leerla. null si no se puede.
        internal static byte[] RocolaOsTapaJpeg(string ruta, int lado)
        {
            SKBitmap src = null;
            try
            {
                if (lado <= 256)
                {
                    try
                    {
                        string m = MiniaturaGuardada(ThumbCachePath(ruta));
                        if (m != null) src = LeeTapa(m, lado);
                    }
                    catch { src = null; }
                }
                if (src == null) src = LeeTapa(ruta, lado);
                if (src == null || src.Width <= 0 || src.Height <= 0) return null;
                using (SKBitmap sm = new SKBitmap(new SKImageInfo(lado, lado, SKColorType.Rgba8888, SKAlphaType.Opaque)))
                using (SKCanvas c = new SKCanvas(sm))
                using (SKImage im = SKImage.FromBitmap(src))
                {
                    c.Clear(new SKColor(24, 22, 36));
                    // cuadrada, recortada al centro (como la ensena una app de musica)
                    int w = src.Width, h = src.Height, s = Math.Min(w, h);
                    SKRect de = new SKRect((w - s) / 2f, (h - s) / 2f, (w + s) / 2f, (h + s) / 2f);
                    c.DrawImage(im, de, new SKRect(0, 0, lado, lado), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), null);
                    using (SKImage o = SKImage.FromBitmap(sm)) using (SKData d = o.Encode(SKEncodedImageFormat.Jpeg, RocolaOsTelefonoTapas.Calidad)) return d.ToArray();
                }
            }
            catch { return null; }
            finally { if (src != null) src.Dispose(); }
        }
        private static SKBitmap LeeTapa(string ruta, int lado)
        {
            FileInfo fi = new FileInfo(ruta);
            if (!fi.Exists || fi.Length < 16 || fi.Length > 24L * 1024 * 1024) return null;
            byte[] b = File.ReadAllBytes(ruta);
            FormatoImagen f;
            SKBitmap r = RocolaOsLeeJpegReducida(b, b.Length, lado, out f);   // (JPEG grande: a 1/2, 1/4 o 1/8 al leerla)
            return r ?? Imagenes.Lee(b, out f);
        }
    }
}
