// ROCOLA OS (la 59): EL GOLPE DE VERDAD DE CADA CANCION (clave pico_real, APAGADA; con ella, «mover una barra no baja todo»).
// La cuenta de los golpes (RocolaOs.CadenaNuevaPicos.cs) se pasa de largo con el ecualizador puesto: canciones que si caben quedan mas bajas.
// Encendida: mientras la cancion espera en la cola, un hilo de fondo la pasa por la cadena de verdad (con las barras, el tono parejo y el grave de ese
// momento) y guarda su pico real en rocola_pico_real.txt, con la huella de ese ajuste. Al armarla, si la huella sirve y es de dia, la ganancia sale de ese
// dato; si no, de la cuenta de siempre. Spotify solo se puede medir cuando sono entera: desde la siguiente vez. De noche no se usa (subiria el grave).
// Apagada: ni se mira, ni un hilo, ni una pieza.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsPicoReal
    {
        internal const string Clave = "pico_real", Archivo = "rocola_pico_real.txt";
        internal const double MargenDb = 0.1;            // (lo que el medidor de 4 veces puede quedarse corto)
        internal const int MaxLineas = 6000, DejaLineas = 3000;
        internal static bool? Forzar;                    // (las pruebas)
        internal static bool Puesto { get { return Forzar ?? RocolaOs.AjusteSiNo(Clave); } }
        internal static RocolaOsClave[] Claves()
        {
            return new[] { RocolaOsClave.SiNo(Clave, false, true, "billar, medir los golpes de verdad de cada cancion (en segundo plano): las que caben ya no quedan bajas; solo de dia") };
        }

        private static readonly object cerrojo = new object();
        private static Dictionary<string, double> tabla;      // «ruta\tlargo\tescrita\thuella» -> dBTP
        private static ConcurrentQueue<Action> trabajos;
        private static AutoResetEvent hay;
        private static readonly HashSet<string> pedidas = new HashSet<string>(StringComparer.Ordinal);
        internal static long Medidas, Usadas;

        // la huella de todo lo que cambia el pico (Tercios: los de la medida, para la pieza del grave)
        internal static string Huella(RocolaOsReceta r, int[] eq)
        {
            StringBuilder s = new StringBuilder(160);
            s.Append(RocolaOsCadenaB.HuellaAhora).Append('|').Append(r.ZumbidoHz).Append(r.ZumbidoHz > 0 && RocolaOsTecnicas.ZumbidoMas ? "m" : "").Append('|').Append(r.CanalMudo).Append(r.Invertido ? "i" : "")
                .Append(' ').Append(r.ContinuaL.ToString("R", CultureInfo.InvariantCulture)).Append(' ').Append(r.ContinuaR.ToString("R", CultureInfo.InvariantCulture)).Append(r.Mp3 != null && r.Mp3.Enfasis ? "e" : "").Append('|');
            if (r.TonoDb != null) foreach (float v in r.TonoDb) s.Append(v.ToString("0.00", CultureInfo.InvariantCulture)).Append(' ');
            s.Append('|');
            if (RocolaOsGrave.Activo)
            {
                double baja; RocolaOsGrave.Biquads(r.Medida != null ? r.Medida.Tercios : null, r.Tasa, out baja);
                s.Append(RocolaOsGrave.Firma()).Append(' ').Append(baja.ToString("0.00", CultureInfo.InvariantCulture));
            }
            s.Append('|');
            foreach (int m in eq) s.Append(m).Append(' ');
            ulong h = 14695981039346656037UL;   // FNV-1a
            foreach (char c in s.ToString()) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }
        private static string Clave2(string ruta, string huella)
        {
            long largo = 0, creada = 0, escrita = 0;
            if (!ruta.StartsWith("spotify:", StringComparison.Ordinal) && !RocolaOsMedidaTabla.Sello(ruta, out largo, out creada, out escrita)) return null;
            return ruta + "\t" + largo.ToString(CultureInfo.InvariantCulture) + "\t" + escrita.ToString(CultureInfo.InvariantCulture) + "\t" + huella;
        }

        // el pico guardado (dBTP) o NaN. Sin disco en el hilo que pregunta: la tabla se lee en el hilo de fondo
        internal static double Busca(string ruta, string huella)
        {
            Dictionary<string, double> t = Volatile.Read(ref tabla);
            if (t == null) { Pide(Carga); return double.NaN; }
            string k = Clave2(ruta, huella);
            double v;
            if (k == null) return double.NaN;
            lock (cerrojo) { if (!t.TryGetValue(k, out v)) return double.NaN; }
            Interlocked.Increment(ref Usadas);
            return v;
        }
        internal static bool Hay(string ruta, string huella)
        {
            Dictionary<string, double> t = Volatile.Read(ref tabla);
            if (t == null) return false;
            string k = Clave2(ruta, huella);
            lock (cerrojo) return k != null && t.ContainsKey(k);
        }

        // (en el hilo de fondo) lee la tabla; si crecio mucho, deja las ultimas
        internal static void Carga()
        {
            if (Volatile.Read(ref tabla) != null) return;
            Dictionary<string, double> t = new Dictionary<string, double>(StringComparer.Ordinal);
            try
            {
                string ruta = RocolaOs.Datos(Archivo);
                if (File.Exists(ruta))
                {
                    string[] l = File.ReadAllLines(ruta);
                    int desde = l.Length > MaxLineas ? l.Length - DejaLineas : 0;
                    for (int i = desde; i < l.Length; i++)
                    {
                        int k = l[i].LastIndexOf('\t'); double v;
                        if (k > 0 && double.TryParse(l[i].AsSpan(k + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && double.IsFinite(v)) t[l[i].Substring(0, k)] = v;
                    }
                    // (la 65) por su archivo de paso, como las demas tablas: escrita encima, un apagon a la mitad la dejaba vacia o en ceros, y esas canciones habria que medirlas otra vez
                    if (desde > 0) RocolaOsDueno.Escribe(ruta, string.Join("\n", l, desde, l.Length - desde) + "\n");
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "leer los picos de verdad", ex); }
            Volatile.Write(ref tabla, t);
        }
        // (en el hilo de fondo)
        internal static void Guarda(string ruta, string huella, double tp)
        {
            if (!double.IsFinite(tp)) return;
            Carga();
            string k = Clave2(ruta, huella);
            if (k == null) return;
            lock (cerrojo) tabla[k] = tp;
            Interlocked.Increment(ref Medidas);
            try { File.AppendAllText(RocolaOs.Datos(Archivo), k + "\t" + tp.ToString("0.###", CultureInfo.InvariantCulture) + "\n"); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "guardar el pico de verdad", ex); }
        }

        // encola un trabajo en el hilo de fondo (nace con el primero)
        internal static void Pide(Action a)
        {
            lock (cerrojo)
            {
                if (trabajos == null)
                {
                    trabajos = new ConcurrentQueue<Action>(); hay = new AutoResetEvent(false);
                    RocolaOs.Hilo("pico-real", delegate
                    {
                        for (;;)
                        {
                            Action t;
                            while (trabajos.TryDequeue(out t)) { try { t(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "medir el pico de verdad", ex); } }
                            hay.WaitOne();
                        }
                    });
                }
                if (a == Carga && !pedidas.Add("")) return;
                trabajos.Enqueue(a); hay.Set();
            }
        }
        // ¿ya se pidio medir esta? (una vez por cada cancion y huella)
        internal static bool PideMedir(string clave) { lock (cerrojo) return pedidas.Add(clave); }
        // (la 67) LO QUE HOY HACE FALTA. Lo pedido espera su turno en el hilo de fondo (cada cancion son segundos de procesador): si mientras tanto las
        // barras cambiaron o la cancion salio de la cola, ya no sirve y se suelta. Y con las barras moviendose no se pide nada: se espera a la mirada siguiente.
        private static HashSet<string> vigentes;                                 // «ruta|huella» de la ultima mirada a la cola
        private static Dictionary<string, string> vistas = new Dictionary<string, string>(StringComparer.Ordinal);   // ruta -> huella (solo el hilo de la pantalla)
        private static int versionVista = -1;
        // (en la pantalla) apunta la mirada; true: las barras y los ajustes estan quietos desde la anterior
        internal static bool Mirada(List<KeyValuePair<string, string>> cola, int version)
        {
            bool quietas = versionVista < 0 || version == versionVista;
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> s = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> c in cola)
            {
                string antes;
                if (vistas.TryGetValue(c.Key, out antes) && antes != c.Value) quietas = false;
                v[c.Key] = c.Value; s.Add(c.Key + "|" + c.Value);
            }
            vistas = v; versionVista = version;
            Volatile.Write(ref vigentes, s);
            return quietas;
        }
        // (en el hilo de fondo, antes de medir) false: ya no hace falta; se olvida que se pidio, para poder pedirla otra vez
        internal static bool SigueVigente(string clave)
        {
            HashSet<string> s = Volatile.Read(ref vigentes);
            if (s == null || s.Contains(clave)) return true;
            lock (cerrojo) pedidas.Remove(clave);
            return false;
        }
        internal static int Pendientes { get { ConcurrentQueue<Action> q = trabajos; return q == null ? 0 : q.Count; } }
    }

    public partial class Form1
    {
        // la receta de una cancion tuya que espera en la cola, como la armaria RocolaOsArmaNueva (null: aun sin medida entera)
        private RocolaOsReceta RocolaOsPicoReceta(string p)
        {
            RocolaOsMedidaNueva m = RocolaOsMedidaTabla.Valida(p, 'B');
            if (m == null || m.Alg != RocolaOsMedidaNueva.Algoritmo || m.Muda) return null;
            RocolaOsReceta r = new RocolaOsReceta
            {
                Cadena = 'B', Ruta = p, Tasa = 44100, Medida = m, CanalMudo = m.CanalMudo, Invertido = m.Invertido, ContinuaL = m.ContinuaL, ContinuaR = m.ContinuaR,
                ZumbidoHz = m.ZumbidoHz, Mp3 = RocolaOsArreglosDe(p), GraveTercios = m.Tercios,
            };
            if (RocolaOsEqAuto.Puesto) r.BarrasAuto = RocolaOsAutoBarras(r, p, null, 44100, null);
            else if (RocolaOsTecnicas.TonoNuevo) { r.TonoEnteroDb = RocolaOsTonoPedidoNuevo(p); r.TonoDb = RocolaOsGrave.SinGrave(r.TonoEnteroDb); }
            return r;
        }

        private long rocolaOsPicoMiradoMs;
        // (en la pantalla, desde el latido de la medida) las de la cola: cada 5 s, medir la que aun no tenga su pico con lo de ahora
        private void RocolaOsPicoRealMira(long ahora)
        {
            if (ahora - rocolaOsPicoMiradoMs < 5000) return;
            rocolaOsPicoMiradoMs = ahora;
            if (RocolaOsEqAutoDeNoche()) return;   // de noche no se usa
            List<KeyValuePair<string, string>> cola = new List<KeyValuePair<string, string>>(8);
            List<(string Ruta, string Huella, RocolaOsReceta R, int[] Eq)> van = new List<(string, string, RocolaOsReceta, int[])>(8);
            for (int i = 0; i < queue.Count && i < 8; i++)
            {
                PlayItem it = queue[i];
                if (it == null || it.IsVideo || it.Song == null || it.Song.Path == null || it.Song.Path.StartsWith("spotify:", StringComparison.Ordinal)) continue;
                RocolaOsReceta r = RocolaOsPicoReceta(it.Song.Path);
                if (r == null) continue;
                int[] eq = RocolaOsEqBarras(r);
                string h = RocolaOsPicoReal.Huella(r, eq);
                cola.Add(new KeyValuePair<string, string>(it.Song.Path, h)); van.Add((it.Song.Path, h, r, eq));
            }
            if (!RocolaOsPicoReal.Mirada(cola, RocolaOsVivo.Version)) return;   // (la 67) las barras se estan moviendo
            foreach ((string ruta, string h, RocolaOsReceta r, int[] eq) in van)
            {
                string clave = ruta + "|" + h;
                if (RocolaOsPicoReal.Hay(ruta, h) || !RocolaOsPicoReal.PideMedir(clave)) continue;
                RocolaOsPicoReal.Pide(delegate
                {
                    if (!RocolaOsPicoReal.SigueVigente(clave)) return;   // (la 67) barras viejas o ya no esta en la cola
                    RocolaOsPicoReal.Carga();
                    if (RocolaOsPicoReal.Hay(ruta, h)) return;
                    double tp = RocolaOsPicoMide(ruta, r, eq);
                    if (!double.IsNaN(tp)) RocolaOsPicoReal.Guarda(ruta, h, tp);
                });
            }
        }
        // LA CANCION ENTERA por lo mismo que suena hasta antes de la ganancia (sin las tecnicas 4, 5 y 1, como la cuenta de siempre): su pico real (dBTP)
        internal static double RocolaOsPicoMide(string ruta, RocolaOsReceta receta, int[] eq)
        {
            IAudioSource s = RocolaOsAbreParaMedir(ruta, null, RocolaOsFichas.Valida(ruta));
            if (s == null) return double.NaN;
            try
            {
                if (s.WaveFormat.Channels != 2) return double.NaN;
                RocolaOsReceta r = receta.Clon(); r.Midiendo = true; r.Tasa = s.WaveFormat.SampleRate;
                r.Piezas.Clear();
                ISampleProvider x = RocolaOsA441Pon(s, r, false);
                x = RocolaOsNucleo(r, x, r.ZumbidoHz);
                if (r.TonoDb != null) x = new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r.Tasa));
                RocolaOsGraveLimpio gl = RocolaOsGraveLimpio.Crea(x, r.GraveTercios); if (gl != null) x = gl;
                x = new RocolaOsEqDuenoPieza(x, null, true, eq);
                RocolaOsMedidor med = new RocolaOsMedidor(x.WaveFormat.SampleRate) { SoloPico = true };   // (la 67) solo el pico
                float[] b = new float[RocolaOsMideBloque];
                int n;
                while ((n = x.Read(b, 0, b.Length)) > 0) med.Procesa(b, 0, n);
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva(); med.Cierra(m);
                return m.TpDb > -150 ? m.TpDb : double.NaN;
            }
            finally { try { s.Dispose(); } catch { } }
        }

        // SPOTIFY: el pico de la que suena entera (un medidor mas, detras del ecualizador); solo vale si nada cambio mientras sonaba
        private void RocolaOsPicoVivoPrepara(RocolaOsArmada arm, RocolaOsMedidorVivo v, string ruta, IAudioSource fuente)
        {
            RocolaOsReceta r = arm.Receta;
            string h = RocolaOsPicoReal.Huella(r, RocolaOsEqBarras(r));
            int version = RocolaOsVivo.Version;
            v.AlAcabar = delegate (RocolaOsMedidorVivo m)
            {
                double dura = 0; try { dura = fuente.TotalTime.TotalSeconds; } catch { }
                double sonado = m.Medidor.Cuadros / (double)Math.Max(1, m.Medidor.Tasa);
                if (sonado < 30.0 || (dura > 0 && sonado < 0.97 * dura) || RocolaOsVivo.Version != version || RocolaOsEqAutoDeNoche()) return;
                RocolaOsMedidaNueva med = new RocolaOsMedidaNueva(); m.Medidor.Cierra(med);
                if (arm.EqDueno != null && arm.EqDueno.Movio) return;
                double tp = med.TpDb;
                if (tp > -150) RocolaOsPicoReal.Pide(delegate { RocolaOsPicoReal.Guarda(ruta, h, tp); });
            };
        }
    }
}
