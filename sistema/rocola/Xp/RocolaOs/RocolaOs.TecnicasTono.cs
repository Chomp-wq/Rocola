// ROCOLA OS (la 55, TEA): LA TECNICA 25, EL TONO PAREJO CON LA MEDIDA NUEVA (clave tecnica_tono_parejo_nuevo, APAGADA de fabrica; cadenas A y B).
//
// LO QUE HABIA: `tono_parejo` (RocolaOs.CadenaNueva.cs: TonoParejoGanancias y RocolaOsTonoParejo, 8 campanas fijas de +-3 dB como mucho) corrige el tono de cada
// cancion hacia el promedio de la biblioteca, pero (1) lee la huella de tono de XP (rocola_eq.txt, r.TonoDb), que ya nadie actualiza, y (2) solo se armaba en la
// cadena A: con el modo billar (la B, la del bar) la clave `tono_parejo=1` que el dueno encendio NO HACE NADA. Eso se queda igual con la tecnica apagada.
// LO NUEVO: (a) EL TONO SE MIDE AL MEDIR: junto a la medida de cada cancion (la pasada de la biblioteca, la de la cola o la que suena entera) un acumulador
// (RocolaOsTonoAcum) saca, de la FFT de 2 048 puntos de 1 bloque de cada 4, la densidad media de energia en las 8 bandas de siempre (Form1.EqCentros: 50, 158,
// 400, 1 000, 2 500, 5 600, 10 000 y 15 800 Hz; los bordes, la media geometrica entre centros); sin IA. Se guarda en SU PROPIA tabla (rocola_tono_nuevo.txt: ruta,
// sello del archivo y 8 numeros): no toca el formato de la medida ni de la ficha, ni su huella, ni obliga a medir nada otra vez; se llena poco a poco (cada
// cancion que se mide con la tecnica encendida y aun sin su renglon). (b) EL OBJETIVO es el promedio de la propia biblioteca: la media, banda por banda, del tono
// de las canciones de esa tabla (cada una restada de su media de bandas con musica: solo cuenta la FORMA, no el nivel), con 30 canciones o mas; antes, no hay
// objetivo y nada se corrige. (c) LA CORRECCION es la de XP (RocolaOsTonoPedido): la mitad de lo que se aparta del objetivo, de +-3 dB como mucho, nada por encima de
// su corte de agudos, y una muy lejos del objetivo se toca menos. (d) EN LA B (lo que `tono_parejo` no hacia): las mismas campanas, DESPUES de la B y de la medida
// en vivo y ANTES del ecualizador del dueno y de la ganancia: la medida de la B (de lo que sale de ella, sin el tono) sigue valiendo, y la ganancia cuenta lo que
// el tono le sube (RocolaOsDespuesCon, que ya lo hacia con r.TonoDb para las dos cadenas). El tono parejo corrige POR CANCION: lo que la curva del billar, la
// correccion del celular y el ecualizador del dueno hacen a todas por igual va despues y no se toca.
// FIJO POR CANCION: las 8 campanas se arman al armar la cancion; no hay nada que siga a la senal; no mueve el volumen.
// Con la tecnica apagada: el mismo codigo de siempre (ni se arma el acumulador ni se lee la tabla).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    // El tono de una cancion mientras pasa (en el hilo que la mide)
    internal sealed class RocolaOsTonoAcum
    {
        internal const int N = 2048, Salto = 4, BloquesMin = 20;
        private readonly int tasa;
        private readonly double[] hann = new double[N], buf = new double[N], re = new double[N], im = new double[N], pot = new double[8];
        private readonly int[] desde = new int[8], hasta = new int[8];
        private int llena, bloque; private long analizados;
        internal RocolaOsTonoAcum(int tasaHz)
        {
            tasa = Math.Max(8000, tasaHz);
            for (int i = 0; i < N; i++) hann[i] = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / N);
            float[] cen = Form1.EqCentros;
            double nyq = 0.5 * tasa;
            for (int b = 0; b < 8; b++)
            {
                double lo = b == 0 ? 20.0 : Math.Sqrt(cen[b - 1] * (double)cen[b]), hi = b == 7 ? Math.Min(20000.0, nyq) : Math.Sqrt(cen[b] * (double)cen[b + 1]);
                desde[b] = Math.Max(1, (int)Math.Ceiling(lo * N / tasa)); hasta[b] = Math.Min(N / 2 - 1, (int)Math.Ceiling(hi * N / tasa) - 1);
            }
        }
        // muestras entrelazadas (L, R)
        internal void Procesa(float[] x, int o, int cuantos)
        {
            int fin = o + (cuantos & ~1);
            // (tecopt, 15-12-2026) solo se analiza uno de cada Salto bloques y Analiza solo lee el bloque que se acaba de llenar entero:
            // los otros ya no se copian a buf (lo que se analiza es lo mismo bit a bit)
            for (int i = o; i < fin;)
            {
                int k = Math.Min(N - llena, (fin - i) >> 1);
                if ((bloque % Salto) == 0) { double[] b = buf; for (int j = llena; j < llena + k; j++, i += 2) b[j] = 0.5 * ((double)x[i] + x[i + 1]); }
                else i += 2 * k;
                llena += k;
                if (llena == N) { llena = 0; if ((bloque++ % Salto) == 0) Analiza(); }
            }
        }
        private void Analiza()
        {
            double e = 0;
            for (int i = 0; i < N; i++) { double v = buf[i]; e += v * v; re[i] = v * hann[i]; im[i] = 0.0; }
            if (e < 1e-10) return;   // silencio: no cuenta
            RocolaOsFft.Hace(re, im, false);
            for (int b = 0; b < 8; b++)
            {
                int d = desde[b], h = hasta[b];
                if (h < d) continue;
                double s = 0; for (int k = d; k <= h; k++) s += re[k] * re[k] + im[k] * im[k];
                pot[b] += s / (h - d + 1);
            }
            analizados++;
        }
        internal bool Vale { get { return analizados >= BloquesMin; } }
        // la densidad media (dB) de cada banda; null si no se oyo lo bastante
        internal float[] Resultado()
        {
            if (!Vale) return null;
            float[] d = new float[8];
            for (int b = 0; b < 8; b++) { double p = pot[b] / analizados; d[b] = (float)(p > 1e-30 ? 10.0 * Math.Log10(p) : -300.0); }
            return d;
        }
    }

    // Su tabla (rocola_tono_nuevo.txt: «ruta \t largo \t creada \t escrita \t d0;...;d7»); la ultima de una ruta manda
    internal static class RocolaOsTonoTabla
    {
        internal const string Archivo = "rocola_tono_nuevo.txt";
        internal const int Minimo = 30;   // canciones para que haya objetivo
        // (la 55: la memoria cuenta) cada cancion son 5 enteros de 8 bytes: el sello del archivo y las 8 densidades en decimas de dB (4 por entero); la ruta es la
        // misma cadena que la de la biblioteca (RocolaOsRutas). Con las 118 000 canciones del bar son unos 8 MB, y solo si la tecnica esta encendida (apagada, la tabla ni se lee)
        private struct Ent
        {
            internal long Largo, Creada, Escrita, T0, T1;
            internal static Ent De(long l, long c, long e, float[] d)
            {
                Ent x = new Ent { Largo = l, Creada = c, Escrita = e };
                for (int b = 0; b < 8; b++)
                {
                    long v = (long)Math.Max(-3000, Math.Min(3000, Math.Round(d[b] * 10.0))) & 0xFFFF;
                    if (b < 4) x.T0 |= v << (16 * b); else x.T1 |= v << (16 * (b - 4));
                }
                return x;
            }
            internal float Dato(int b) { long t = b < 4 ? T0 : T1; int k = b < 4 ? b : b - 4; return (short)((t >> (16 * k)) & 0xFFFF) / 10f; }
            internal float[] Datos() { float[] d = new float[8]; for (int b = 0; b < 8; b++) d[b] = Dato(b); return d; }
        }
        private static readonly Dictionary<string, Ent> tabla = new Dictionary<string, Ent>(StringComparer.Ordinal);
        private static readonly object cerrojo = new object();
        private static bool cargada;
        // (la 68) LA SUMA DE LAS FORMAS DE TODA LA TABLA, SIEMPRE AL DIA (con el cerrojo): cada renglon que entra suma su forma y el que se cambia la resta. Asi el objetivo es dividir ocho
        // numeros: antes recorria las 38 000 en el hilo de la pantalla al empezar una cancion, cada 10 minutos. Los sumandos son float de decimas de dB: su suma en double es exacta y da
        // igual el orden (sale el mismo objetivo, bit a bit; --prueba-tono68 lo compara contra la cuenta entera)
        private static readonly double[] suma = new double[8]; private static readonly int[] enSuma = new int[8];
        private static readonly object alDisco = new object();   // (la 68) escribir su renglon ya no es con el cerrojo que pide la pantalla
        private static void Cuenta(Ent e, int signo)
        {
            float[] f; bool[] v;
            if (!Forma(e.Datos(), 0f, out f, out v)) return;
            for (int b = 0; b < 8; b++) if (v[b]) { suma[b] += signo * (double)f[b]; enSuma[b] += signo; }
        }
        private static void Pon(string ruta, Ent e)
        {
            Ent antes; if (tabla.TryGetValue(ruta, out antes)) Cuenta(antes, -1);
            tabla[ruta] = e; Cuenta(e, 1);
        }
        // (la 68) en el hilo de fondo que lee la tabla de las medidas (RocolaOsMedidaTabla.Carga): leida ANTES de la primera cancion y no en la pantalla al armarla
        internal static void Adelanta() { if (RocolaOsTecnicas.TonoNuevo) Carga(); }
        internal static string RutaArchivo { get { return RocolaOs.Datos(Archivo); } }
        private static void Carga()
        {
            if (cargada) return;
            // (la 68) QUIEN LA LEE TIENE «cerrojo», y la pantalla lo pide al armar una cancion (al reabrirse con una puesta): leida por un hilo de fondo (nice 10) con la maquina
            // ocupada, la pantalla esperaba hasta 1,7 s. Mientras la lee va a la prioridad del programa (antes de pedir el candado) y al acabar vuelve a la suya
            int suya = SinSubir ? int.MinValue : RocolaOs.SubeANormal();
            try
            {
                lock (cerrojo)
                {
                    if (cargada) return;
                    AlLeer?.Invoke();
                    try
                    {
                        if (File.Exists(RutaArchivo)) LeeRenglones();
                    }
                    catch (Exception ex) { RocolaOs.Falla("tecnicas", "leer " + Archivo, ex); }
                    cargada = true;
                }
            }
            finally { RocolaOs.VuelveA(suya); }
        }
        internal static Action AlLeer; internal static bool SinSubir;   // (--prueba-tono68: que se esta leyendo; y «como antes», para ver la diferencia)
        // (la 68) LOS RENGLONES SIN PARTIRLOS: antes cada uno daba su cadena, el arreglo de sus trozos, los ocho del tono y sus ocho numeros (58 a 63 MB con 38 000: limpiezas
        // de memoria que tambien paraban la pantalla, aunque se lea de fondo). Aqui se lee a un bloque prestado y cada campo es un pedazo de el; la ruta es la misma cadena que la de la
        // biblioteca (RocolaOsRutas.De del trozo). Los mismos renglones se aceptan: fin de renglon \n, \r o los dos, 5 campos o mas y 8 datos
        private static void LeeRenglones()
        {
            char[] b = System.Buffers.ArrayPool<char>.Shared.Rent(16384);
            try
            {
                using (StreamReader sr = new StreamReader(RutaArchivo, Encoding.UTF8, true, 16384))
                {
                    int n = 0; bool fin = false;
                    while (!fin)
                    {
                        if (n == b.Length)   // (un renglon mas largo que el bloque)
                        {
                            char[] g = System.Buffers.ArrayPool<char>.Shared.Rent(b.Length * 2); Array.Copy(b, g, n);
                            System.Buffers.ArrayPool<char>.Shared.Return(b); b = g;
                        }
                        int k = sr.Read(b, n, b.Length - n);
                        if (k == 0) fin = true; else n += k;
                        int ini = 0;
                        while (ini < n)
                        {
                            int q = b.AsSpan(ini, n - ini).IndexOfAny('\n', '\r');
                            if (q < 0) { if (!fin) break; q = n - ini; }
                            Renglon(b.AsSpan(ini, q));
                            ini += q + 1;
                        }
                        if (ini >= n) n = 0; else if (ini > 0) { n -= ini; Array.Copy(b, ini, b, 0, n); }
                    }
                }
            }
            finally { System.Buffers.ArrayPool<char>.Shared.Return(b); }
        }
        private static void Renglon(ReadOnlySpan<char> l)
        {
            Span<Range> c = stackalloc Range[6];
            int nc = l.Split(c, '\t');   // (el sexto pedazo es lo que sobre, que no se mira)
            if (nc < 5) return;
            ReadOnlySpan<char> datos = l[c[4]];
            Span<Range> d = stackalloc Range[9];
            if (datos.Split(d, ';') != 8) return;
            long lg, cr, es;
            if (!long.TryParse(l[c[1]], NumberStyles.Integer, CultureInfo.InvariantCulture, out lg) || !long.TryParse(l[c[2]], NumberStyles.Integer, CultureInfo.InvariantCulture, out cr)
                || !long.TryParse(l[c[3]], NumberStyles.Integer, CultureInfo.InvariantCulture, out es)) return;
            float[] v = new float[8];
            for (int i = 0; i < 8; i++) if (!float.TryParse(datos[d[i]], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]) || float.IsNaN(v[i])) return;
            Pon(RocolaOsRutas.De(l[c[0]]), Ent.De(lg, cr, es, v));
        }
        internal static void Reinicia() { lock (cerrojo) { tabla.Clear(); Array.Clear(suma); Array.Clear(enSuma); cargada = false; objetivo = null; objN = -1; } }   // (las pruebas)
        internal static int Cuantas { get { Carga(); lock (cerrojo) return tabla.Count; } }
        // el tono (dB por banda) de una cancion si su archivo sigue siendo el que se midio; null si no hay
        internal static float[] De(string ruta)
        {
            if (ruta == null || ruta.StartsWith("spotify:", StringComparison.Ordinal)) return null;
            Carga();
            Ent e; lock (cerrojo) if (!tabla.TryGetValue(ruta, out e)) return null;
            long l, c, s;
            if (!RocolaOsMedidaTabla.Sello(ruta, out l, out c, out s) || l != e.Largo || c != e.Creada || s != e.Escrita) return null;
            return e.Datos();
        }
        internal static bool Tiene(string ruta) { return De(ruta) != null; }
        // lo que el acumulador oyo de la cancion con el sello que tenia el archivo al empezar (si cambio mientras tanto, no se guarda)
        internal static void Guarda(string ruta, long largo, long creada, long escrita, RocolaOsTonoAcum a)
        {
            Guarda(ruta, largo, creada, escrita, a != null ? a.Resultado() : null);
        }
        internal static void Guarda(string ruta, long largo, long creada, long escrita, float[] d)
        {
            if (d == null || d.Length != 8 || ruta == null) return;
            long l, c, s;
            if (!RocolaOsMedidaTabla.Sello(ruta, out l, out c, out s) || l != largo || c != creada || s != escrita) return;
            Carga();
            StringBuilder sb = new StringBuilder();
            sb.Append(ruta.Replace('\t', ' ').Replace('\n', ' ')).Append('\t').Append(largo).Append('\t').Append(creada).Append('\t').Append(escrita).Append('\t');
            for (int b = 0; b < 8; b++) { if (b > 0) sb.Append(';'); sb.Append(d[b].ToString("0.0", CultureInfo.InvariantCulture)); }
            sb.Append('\n');
            lock (alDisco)   // (el orden de la tabla y el del archivo, el mismo; la pantalla solo pide «cerrojo», que no se tiene mientras se escribe)
            {
                lock (cerrojo) Pon(RocolaOsRutas.De(ruta), Ent.De(largo, creada, escrita, d));
                try { RocolaOsMedidaTabla.AnexaSeguro(RutaArchivo, sb.ToString()); }
                catch (Exception ex) { RocolaOs.Falla("tecnicas", "escribir " + Archivo, ex); }
            }
        }

        // LA FORMA de un tono (dB por banda, restada su media de las bandas con musica) y que bandas cuentan
        internal static bool Forma(float[] d, float corteHz, out float[] f, out bool[] vale)
        {
            f = new float[8]; vale = new bool[8];
            float max = float.MinValue; for (int b = 0; b < 8; b++) max = Math.Max(max, d[b]);
            double s = 0; int n = 0;
            for (int b = 0; b < 8; b++)
            {
                bool v = d[b] > max - 60f && !(corteHz > 100f && Form1.EqCentros[b] > corteHz / 1.25f);
                vale[b] = v; if (v) { s += d[b]; n++; }
            }
            if (n < 3) return false;
            float m = (float)(s / n);
            for (int b = 0; b < 8; b++) f[b] = vale[b] ? d[b] - m : 0f;
            return true;
        }

        // (--prueba-tono68) la cuenta de siempre, recorriendo toda la tabla
        internal static float[] ObjetivoEntero()
        {
            Carga();
            lock (cerrojo)
            {
                if (tabla.Count < Minimo) return null;
                double[] sum = new double[8]; int[] cuenta = new int[8];
                foreach (KeyValuePair<string, Ent> kv in tabla)
                {
                    float[] f; bool[] v;
                    if (!Forma(kv.Value.Datos(), 0f, out f, out v)) continue;
                    for (int b = 0; b < 8; b++) if (v[b]) { sum[b] += f[b]; cuenta[b]++; }
                }
                float[] o = new float[8]; bool alguna = false;
                for (int b = 0; b < 8; b++) { if (cuenta[b] >= Minimo) { o[b] = (float)(sum[b] / cuenta[b]); alguna = true; } else o[b] = float.NaN; }
                return alguna ? o : null;
            }
        }
        internal static void OlvidaObjetivo() { lock (cerrojo) { objN = -1; } }   // (--prueba-tono68)
        internal static List<string> Volcado()   // (--prueba-tono68) cada renglon guardado, en texto
        {
            Carga();
            List<string> l = new List<string>();
            lock (cerrojo) foreach (KeyValuePair<string, Ent> kv in tabla) l.Add(kv.Key + "|" + kv.Value.Largo + "|" + kv.Value.Creada + "|" + kv.Value.Escrita + "|" + kv.Value.T0 + "|" + kv.Value.T1);
            l.Sort(StringComparer.Ordinal); return l;
        }
        // (--prueba-tono68) el lector de antes (partiendo cada renglon), para comparar lo que acepta
        internal static List<string> VolcadoDeAntes(out long pide)
        {
            long m0 = GC.GetAllocatedBytesForCurrentThread();
            Dictionary<string, Ent> t = new Dictionary<string, Ent>(StringComparer.Ordinal);
            foreach (string l in File.ReadLines(RutaArchivo))
            {
                string[] c = l.Split('\t');
                if (c.Length < 5) continue;
                string[] d = c[4].Split(';'); if (d.Length != 8) continue;
                long lg = 0, cr = 0, es = 0; float[] v = new float[8];
                bool ok = long.TryParse(c[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out lg) && long.TryParse(c[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out cr)
                    && long.TryParse(c[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out es);
                for (int b = 0; b < 8 && ok; b++) ok = float.TryParse(d[b], NumberStyles.Float, CultureInfo.InvariantCulture, out v[b]) && !float.IsNaN(v[b]);
                if (ok) t[RocolaOsRutas.De(c[0])] = Ent.De(lg, cr, es, v);
            }
            pide = GC.GetAllocatedBytesForCurrentThread() - m0;
            List<string> r = new List<string>();
            foreach (KeyValuePair<string, Ent> kv in t) r.Add(kv.Key + "|" + kv.Value.Largo + "|" + kv.Value.Creada + "|" + kv.Value.Escrita + "|" + kv.Value.T0 + "|" + kv.Value.T1);
            r.Sort(StringComparer.Ordinal); return r;
        }
        internal static int Cargados { get { lock (cerrojo) return cargada ? tabla.Count : -1; } }   // (--prueba-tono68; sin leer)

        // EL OBJETIVO: el promedio de la forma de todas, banda por banda (con 30 canciones o mas); se rehace si la tabla crecio un 10 % o cada 10 minutos
        private static float[] objetivo; private static int objN = -1; private static long objT;
        internal static float[] Objetivo()
        {
            Carga();
            lock (cerrojo)
            {
                long ahora = Environment.TickCount64;
                if (objN >= 0 && (tabla.Count < objN * 1.1 + 1 && ahora - objT < 600000)) return objetivo;
                objN = tabla.Count; objT = ahora; objetivo = null;
                if (tabla.Count < Minimo) return null;
                double[] sum = suma; int[] cuenta = enSuma;   // (la 68) ya sumadas
                float[] o = new float[8]; bool alguna = false;
                for (int b = 0; b < 8; b++) { if (cuenta[b] >= Minimo) { o[b] = (float)(sum[b] / cuenta[b]); alguna = true; } else o[b] = float.NaN; }
                objetivo = alguna ? o : null;
                return objetivo;
            }
        }
    }

    public partial class Form1
    {
        // LA CORRECCION de una cancion (como RocolaOsTonoPedido, de XP, pero con el tono medido de la medida nueva y el promedio de la propia biblioteca): null si no
        // se sabe su tono, no hay objetivo o no hay nada que corregir
        internal static float[] RocolaOsTonoPedidoNuevo(string ruta)
        {
            float[] d = RocolaOsTonoTabla.De(ruta);
            if (d == null) return null;
            float[] meta = RocolaOsTonoTabla.Objetivo();
            if (meta == null) return null;
            RocolaOsFicha fi = RocolaOsFichas.Valida(ruta);
            float corte = fi != null ? Math.Min(fi.CorteHz > 100f ? fi.CorteHz : float.MaxValue, fi.CorteMp3Hz > 100f ? fi.CorteMp3Hz : float.MaxValue) : 0f;
            if (corte == float.MaxValue) corte = 0f;
            return RocolaOsTonoPedidoDe(d, meta, corte);
        }
        // la cuenta pura (las pruebas): la mitad de lo que se aparta (menos si esta muy lejos), +-RocolaOsTonoMaxDb, nada sobre el corte
        internal static float[] RocolaOsTonoPedidoDe(float[] d, float[] meta, float corte)
        {
            float[] f; bool[] vale;
            if (!RocolaOsTonoTabla.Forma(d, corte, out f, out vale)) return null;
            double dif = 0; int nb = 0;
            // (la 59, bug 1 de la tecnica 25) la forma de la cancion va restada de la media de SUS bandas (sin las de arriba de su corte) y el promedio, de
            // las 8: esa diferencia de medias subia parejo todo un MP3 con los agudos cortados, sin corregir nada. Se quita antes de medir lo que se aparta.
            double par = 0; for (int b = 0; b < 8; b++) { if (!vale[b] || float.IsNaN(meta[b])) continue; par += meta[b] - f[b]; nb++; }
            if (nb < 3) return null;
            par /= nb;
            for (int b = 0; b < 8; b++) { if (!vale[b] || float.IsNaN(meta[b])) continue; dif += Math.Abs(meta[b] - f[b] - par); }
            dif /= nb;
            double fuerza = dif <= 3.0 ? 0.5 : Math.Max(0.25, 0.5 - 0.05 * (dif - 3.0));
            float[] p = new float[8]; bool algo = false;
            for (int b = 0; b < 8; b++)
            {
                if (!vale[b] || float.IsNaN(meta[b])) continue;
                double v = fuerza * (meta[b] - f[b] - par);
                v = Math.Max(-RocolaOsTonoMaxDb, Math.Min(RocolaOsTonoMaxDb, v));
                if (Math.Abs(v) < 0.1) v = 0;
                p[b] = (float)v; if (v != 0) algo = true;
            }
            return algo ? p : null;
        }
    }
}
