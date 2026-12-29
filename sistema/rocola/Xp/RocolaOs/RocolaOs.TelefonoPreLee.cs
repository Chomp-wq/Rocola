// (la 68) LO QUE LA PANTALLA VA A MIRAR DEL DISCO AL PEDIR DESDE EL CELULAR, mirado antes por el hilo del servidor. Con nada sonando, «poner» hacia esperar a la pantalla tres
// veces (la fecha del archivo y dos lecturas de la etiqueta: con un disco de 8 ms por espera, 24 ms). Aqui, en el hilo que recibe la orden y antes de encargarla: la fecha, los
// primeros 16 KB (la etiqueta y los datos del MP3) y los ultimos 128 bytes; quedan en la memoria del nucleo y la pantalla los encuentra ahi. No cambia nada de lo que se hace:
// si algo falla, la pantalla lee como antes. La fila no lo necesita (la siguiente ya la lee entera el calentador).
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsTelPreLee
    {
        // que ruta es cada id (o ref) y que rutas tiene cada disco ensenado: lo apunta la pantalla al armar la respuesta (tfRes es solo suyo)
        // (dos tandas: al llenarse la nueva se tira la vieja y la nueva pasa a vieja: las ultimas «tope» ensenadas nunca se pierden. Con un solo «Clear» se vaciaba a media respuesta y,
        // tras 5 o 6 busquedas, el disco que se acababa de ver ya no estaba: la pantalla volvia a esperar al disco)
        private sealed class Tandas<T> where T : class
        {
            private readonly object c = new object(); private readonly int tope;
            private Dictionary<string, T> nueva = new Dictionary<string, T>(StringComparer.Ordinal), vieja = new Dictionary<string, T>(StringComparer.Ordinal);
            internal Tandas(int t) { tope = t; }
            internal void Pon(string k, T v) { lock (c) { if (nueva.Count >= tope && !nueva.ContainsKey(k)) { Dictionary<string, T> x = vieja; vieja = nueva; x.Clear(); nueva = x; } nueva[k] = v; } }
            internal T De(string k) { T v; lock (c) return nueva.TryGetValue(k, out v) || vieja.TryGetValue(k, out v) ? v : null; }
        }
        internal const int TopeCanciones = 2000, TopeDiscos = 500, TopeMs = 700;   // (TopeMs: por debajo del tope del turno)
        internal const string Semilla = " semilla";   // (con espacio: la pone el servidor)
        internal static void Revuelve<T>(IList<T> l, int semilla)
        {
            Random r = new Random(semilla);
            for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); T t = l[i]; l[i] = l[j]; l[j] = t; }
        }
        private static readonly Tandas<string> canciones = new Tandas<string>(TopeCanciones);
        private static readonly Tandas<string[]> discos = new Tandas<string[]>(TopeDiscos);
        internal static int Leidas, Fechas;   // (las pruebas: cuantas se leyeron y de cuantas solo se miro la fecha)

        internal static void Cancion(string id, string ruta)
        {
            if (id != null && ruta != null) canciones.Pon(id, ruta);   // (lo que se pierda lo lee la pantalla, como antes)
        }
        internal static void Disco(string clave, List<string> rutas)
        {
            if (clave != null && rutas != null) discos.Pon(clave, rutas.ToArray());
        }
        // en el hilo del servidor (cualquiera menos el de la pantalla)
        internal static void Antes(string orden, Dictionary<string, string> q)
        {
            try
            {
                if (q == null) return;
                q.Remove(Semilla);
                string v, ruta; string[] l;
                if (orden == "api/pedir/poner") { if (q.TryGetValue("id", out v) && v != null && (ruta = canciones.De(v)) != null) Lee(ruta); }
                else if (orden == "api/c59/pon-disco" && q.TryGetValue("clave", out v) && v != null && (l = discos.De(v)) != null)
                {
                    // el servidor escoge el orden de «revuelto» (la semilla va con la orden): asi mira justo las que van a entrar, en su orden. De la primera se lee la etiqueta; de las demas, la fecha
                    if (q.TryGetValue("revuelto", out v) && v == "1")
                    {
                        int sem = Random.Shared.Next(1, int.MaxValue); q[Semilla] = sem.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        l = (string[])l.Clone(); Revuelve(l, sem);
                    }
                    long hasta = Environment.TickCount64 + TopeMs;   // (lo que falte lo mira la pantalla, como antes)
                    int tope = Form1.RocolaOsTelEntranDeUnDisco;   // (lo que cabe en la fila, mas la que se pone a sonar)
                    for (int i = 0; i < l.Length && i < tope && Environment.TickCount64 < hasta; i++) if (i == 0) Lee(l[i]); else if (File.Exists(l[i])) Interlocked.Increment(ref Fechas);
                }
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
                Interlocked.Increment(ref Leidas);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            finally { ArrayPool<byte>.Shared.Return(b); }
        }
    }

    // (la 68) EL ORDEN DE LLEGADA. Leer antes en el hilo del servidor abria una ventana: «pon un disco» (60 archivos) y, 0,15 s despues, «pon una cancion» entraban al reves. Cada orden
    // que cambia la fila toma su turno al llegar y no se encarga a la pantalla hasta que las de antes ya estan encargadas; con tope: si una se atora en el disco, las demas siguen.
    internal sealed class RocolaOsTelTurno
    {
        internal const int TopeMs = 1000;
        private static readonly List<RocolaOsTelTurno> cola = new List<RocolaOsTelTurno>();
        internal static RocolaOsTelTurno Toma() { RocolaOsTelTurno t = new RocolaOsTelTurno(); lock (cola) cola.Add(t); return t; }
        internal void Espera()
        {
            long hasta = Environment.TickCount64 + TopeMs, falta;
            lock (cola) while (cola.IndexOf(this) > 0 && (falta = hasta - Environment.TickCount64) > 0) Monitor.Wait(cola, (int)falta);
        }
        internal void Suelta() { lock (cola) if (cola.Remove(this)) Monitor.PulseAll(cola); }   // (se puede llamar dos veces)
    }
}
