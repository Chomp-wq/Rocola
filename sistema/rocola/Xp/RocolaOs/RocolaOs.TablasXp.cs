// LAS CUATRO TABLAS GRANDES DE XP (volumen, tono, duracion y sonoridad), LEIDAS SIN BASURA AL ARRANCAR (la 60, 24-12-2026). El arranque las espera
// («espera_tablas»: 2,2 a 2,9 de los 3,4 a 4,1 s del bar) y su lector hacia una cadena por renglon, otra por numero y otra por ruta, cuatro veces por
// cancion, y las limpiezas de memoria que eso trae. Aqui cada renglon es un trozo de memoria (RocolaOsTexto), la ruta que ya salio en otra de las tablas no se
// vuelve a armar y los numeros cortos se leen con una cuenta exacta (Flota). LO QUE QUEDA ES LO MISMO: los mismos renglones admitidos y rechazados, las
// mismas llaves (la cadena compartida con la biblioteca, Pool), en el mismo orden y con los mismos bits. Lo raro (un archivo que acaba a medias, un fallo de
// lectura) lo lee el lector de siempre. Lo prueba --prueba-tablas-xp (RocolaOs.ZzTablasXpPrueba.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsNumeros
    {
        private static readonly float[] Diez = { 1f, 10f, 100f, 1000f, 10000f, 100000f, 1000000f, 10000000f, 100000000f, 1000000000f, 10000000000f };
        // float.TryParse(s, NumberStyles.Float, InvariantCulture, out v). «-12.345»: con hasta 2^24 en las cifras y hasta 10 decimales, el entero y la
        // potencia de diez son exactos y la division redondea una sola vez: el mismo bit que TryParse. Lo demas (exponente, espacios, mas cifras) lo lee el
        internal static bool Flota(ReadOnlySpan<char> s, out float v)
        {
            int i = 0, n = s.Length;
            bool menos = n > 0 && s[0] == '-';
            if (menos) i = 1;
            uint m = 0; int cifras = 0, punto = -1;
            for (; i < n; i++)
            {
                uint c = (uint)(s[i] - '0');
                if (c <= 9)
                {
                    m = m * 10 + c; cifras++;
                    if (m > 16777216) return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
                }
                else if (s[i] == '.' && punto < 0) punto = cifras;
                else return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            }
            int dec = punto < 0 ? 0 : cifras - punto;
            if (cifras == 0 || dec > 10) return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            v = m; if (dec > 0) v /= Diez[dec];
            if (menos) v = -v;
            return true;
        }
    }

    public partial class Form1
    {
        // las rutas que ya salieron en otra de las tablas de este arranque (solo mientras se leen; las lee un hilo)
        private sealed class RocolaOsRutasVistas
        {
            private readonly HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            private readonly HashSet<string>.AlternateLookup<ReadOnlySpan<char>> porTexto;
            internal RocolaOsRutasVistas() { porTexto = vistas.GetAlternateLookup<ReadOnlySpan<char>>(); }
            internal int Cuantas { get { return vistas.Count; } }
            internal string De(ReadOnlySpan<char> s)
            {
                string v;
                if (porTexto.TryGetValue(s, out v)) return v;
                v = RocolaOsRutaDeTrozo(s); vistas.Add(v);
                return v;
            }
        }
        [ThreadStatic] private static RocolaOsRutasVistas rutasVistas;
        // (el sitio se aparta por las rutas que ya salieron, y si sobra mas de la mitad, se devuelve)
        private static Dictionary<string, T> RocolaOsJusta<T>(Dictionary<string, T> d) { if (d.Count < d.Capacity / 2) d.TrimExcess(); return d; }
        internal static bool RocolaOsTablasXpDeAntes;   // (pruebas) con el lector de siempre

        // g2760 (ReadStartupData, antes de leer cada tabla): true si la tabla ya quedo leida aqui
        private static bool RocolaOsTablaXp(StartupLoad load, int tabla, StartupData data)
        {
            if (RocolaOsTablasXpDeAntes || tabla != 0 && tabla != 1 && tabla != 4 && tabla != 7) return false;
            if (tabla == 0 || rutasVistas == null) rutasVistas = new RocolaOsRutasVistas();
            try
            {
                switch (tabla)
                {
                    case 0:
                        Dictionary<string, float> loud = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase), dur = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                        if (!RocolaOsLeeVolumen(load.Paths[0], loud, dur, rutasVistas, load)) return false;
                        data.Loud = loud; data.Dur = dur; return true;
                    case 1:
                        Dictionary<string, float[]> eq = new Dictionary<string, float[]>(rutasVistas.Cuantas, StringComparer.OrdinalIgnoreCase); int version;
                        if (!RocolaOsLeeTono(load.Paths[1], eq, out version, rutasVistas, load)) return false;
                        data.Eq = RocolaOsJusta(eq); data.EqVersion = version; return true;
                    case 4:
                        Dictionary<string, float> fast = new Dictionary<string, float>(rutasVistas.Cuantas, StringComparer.OrdinalIgnoreCase);
                        if (!RocolaOsLeeDuracion(load.Paths[4], fast, rutasVistas, load)) return false;
                        data.Fast = RocolaOsJusta(fast); return true;
                    default:
                        Dictionary<string, SonoridadIntegrada> integ = new Dictionary<string, SonoridadIntegrada>(rutasVistas.Cuantas, StringComparer.OrdinalIgnoreCase);
                        List<string> ajenas = new List<string>();
                        if (!RocolaOsLeeSonoridad(load.Paths[7], integ, ajenas, rutasVistas, load)) return false;
                        data.Integ = RocolaOsJusta(integ); data.IntegAjenas = ajenas; data.IntegEstado = 1; return true;
                }
            }
            catch { return false; }   // (tambien la cancelacion: el lector de siempre sale enseguida)
            finally { if (tabla == 7) rutasVistas = null; }
        }

        // el archivo entero, renglon a renglon; false si no se pudo leer entero o, con 'sana', si acaba a medias (entonces lo lee el lector de siempre)
        private static bool RocolaOsLeeEntera(string ruta, bool sana, StartupLoad load, RocolaOsRenglonTexto al)
        {
            if (sana)
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Length == 0) return false;
                    fs.Position = fs.Length - 1;
                    if (fs.ReadByte() != '\n') return false;
                }
            bool entero;
            return RocolaOsTexto.LeeRenglonesDesde(ruta, 0, delegate (ReadOnlySpan<char> l)
            {
                if (load.Cancelled) throw new OperationCanceledException();
                if (sana && l.Contains('\0')) return;
                al(l);
            }, out entero) && entero;
        }

        // rocola_volumen.txt (FillLoudCacheRecords)
        private static bool RocolaOsLeeVolumen(string ruta, Dictionary<string, float> loud, Dictionary<string, float> dur, RocolaOsRutasVistas vistas, StartupLoad load)
        {
            return RocolaOsLeeEntera(ruta, true, load, delegate (ReadOnlySpan<char> l)
            {
                int bar = l.IndexOf('|');
                if (bar <= 0 || bar >= l.Length - 1) return;
                float rms, d;
                if (!RocolaOsNumeros.Flota(l.Slice(0, bar), out rms) || !(rms > 0f) || !Finito(rms)) return;
                ReadOnlySpan<char> resto = l.Slice(bar + 1);
                int bar2 = resto.IndexOf('|');
                if (bar2 > 0 && bar2 < resto.Length - 1 && RocolaOsNumeros.Flota(resto.Slice(0, bar2), out d)) resto = resto.Slice(bar2 + 1);
                else d = 0f;
                string r = vistas.De(resto);
                loud[r] = rms;
                if (d > 0.01f && Finito(d)) dur[r] = d;
            });
        }
        // rocola_eq.txt (FillEqCacheRecords y ReadEqValues)
        private static bool RocolaOsLeeTono(string ruta, Dictionary<string, float[]> eq, out int version, RocolaOsRutasVistas vistas, StartupLoad load)
        {
            int n = 0;
            bool ok = RocolaOsLeeEntera(ruta, true, load, delegate (ReadOnlySpan<char> l)
            {
                int bar = l.IndexOf('|');
                if (bar <= 0 || bar >= l.Length - 1) return;
                ReadOnlySpan<char> resto = l.Slice(0, bar);
                int partes = RocolaOsTexto.Cuantos(resto, ';');
                if (partes < 8 || partes > EqLen) return;
                Span<float> v = stackalloc float[EqLen]; v.Clear();
                for (int b = 0; b < partes; b++) if (!RocolaOsNumeros.Flota(RocolaOsTexto.Siguiente(resto, ';', out resto), out v[b]) || !Finito(v[b])) return;
                eq[vistas.De(l.Slice(bar + 1))] = v.ToArray(); n++;
            });
            version = n; return ok;
        }
        // rocola_duracion.txt (FillDurFastRecords; esta se lee hasta el final, acabe como acabe)
        private static bool RocolaOsLeeDuracion(string ruta, Dictionary<string, float> fast, RocolaOsRutasVistas vistas, StartupLoad load)
        {
            return RocolaOsLeeEntera(ruta, false, load, delegate (ReadOnlySpan<char> l)
            {
                int bar = l.IndexOf('|'); float d;
                if (bar <= 0 || bar >= l.Length - 1) return;
                if (!RocolaOsNumeros.Flota(l.Slice(0, bar), out d) || !(d > 0.01f) || !Finito(d)) return;
                fast[vistas.De(l.Slice(bar + 1))] = d;
            });
        }
        // rocola_sonoridad.txt (LeeIntegRegistros): solo si la cabecera es la de esta version
        private static bool RocolaOsLeeSonoridad(string ruta, Dictionary<string, SonoridadIntegrada> tabla, List<string> ajenas, RocolaOsRutasVistas vistas, StartupLoad load)
        {
            bool primera = true, suya = false;
            bool ok = RocolaOsLeeEntera(ruta, true, load, delegate (ReadOnlySpan<char> l)
            {
                if (primera) { primera = false; suya = l.SequenceEqual(IntegCabecera); return; }
                if (suya) RocolaOsRenglonDeSonoridad(l, tabla, ajenas, vistas);
            });
            return ok && suya;
        }
        private static bool RocolaOsPico(ReadOnlySpan<char> t, out float db) { return RocolaOsNumeros.Flota(t, out db) && !float.IsNaN(db) && db >= PicosBloques.Nada && db <= PicosBloques.DbMax; }
        private static bool RocolaOsSegundos(ReadOnlySpan<char> t, out float seg) { return RocolaOsNumeros.Flota(t, out seg) && !float.IsNaN(seg) && seg >= 0f && seg <= 100000f; }
        private static bool RocolaOsSilencio(ReadOnlySpan<char> t, out float v)   // (MapaSilencios.Lee)
        {
            v = -1f;
            if (RocolaOsGuion(t)) return true;
            return RocolaOsNumeros.Flota(t, out v) && !float.IsNaN(v) && v >= 0f && v <= 36000f;
        }
        private static bool RocolaOsGuion(ReadOnlySpan<char> t) { return t.Length == 1 && t[0] == '-'; }
        private static void RocolaOsRenglonDeSonoridad(ReadOnlySpan<char> l, Dictionary<string, SonoridadIntegrada> tabla, List<string> ajenas, RocolaOsRutasVistas vistas)
        {
            int corte = l.IndexOf('|'), alg;
            if (corte <= 0 || !int.TryParse(l.Slice(0, corte), NumberStyles.None, CultureInfo.InvariantCulture, out alg) || alg < 1) return;
            if (alg > MedidorBs1770.Algoritmo) { ajenas.Add(l.ToString()); return; }
            int campos = (alg >= 7) ? 20 : (alg >= 6) ? 18 : (alg >= 5) ? 14 : (alg >= 4) ? 13 : (alg >= 3) ? 12 : (alg >= 2) ? 7 : 5;
            Span<Range> p = stackalloc Range[20]; p = p.Slice(0, campos);
            if (l.Split(p, '|') != campos || l[p[campos - 1]].Length == 0) return;   // (como Split con ese tope: el ultimo campo se queda con todo lo que falta)
            float lk, pesos; int bloques;
            if (l[p[1]].SequenceEqual("muda")) lk = float.NegativeInfinity;
            else if (!RocolaOsNumeros.Flota(l[p[1]], out lk) || float.IsNaN(lk) || lk < -200f || lk > 30f) return;
            if (!RocolaOsNumeros.Flota(l[p[2]], out pesos) || float.IsNaN(pesos) || !(pesos > 0f) || pesos > 64f) return;
            if (!int.TryParse(l[p[3]], NumberStyles.None, CultureInfo.InvariantCulture, out bloques) || bloques < 1) return;
            float pico = float.NaN, p99 = float.NaN;
            if (alg >= 2 && (!RocolaOsPico(l[p[4]], out pico) || !RocolaOsPico(l[p[5]], out p99) || p99 > pico)) return;
            MapaSilencios sil = MapaSilencios.Mudo(0f);
            if (alg >= 3 && (!RocolaOsSilencio(l[p[6]], out sil.Desde) || !RocolaOsSilencio(l[p[7]], out sil.Hasta) || !RocolaOsSilencio(l[p[8]], out sil.HuecoDesde)
                             || !RocolaOsSilencio(l[p[9]], out sil.HuecoHasta) || !RocolaOsSilencio(l[p[10]], out sil.Dura) || !sil.Valido)) return;
            float lra = float.NaN;
            if (alg >= 4 && !RocolaOsGuion(l[p[11]]) && (!RocolaOsNumeros.Flota(l[p[11]], out lra) || float.IsNaN(lra) || float.IsInfinity(lra) || lra < 0f || lra > 200f)) return;
            float p90 = float.NaN;
            if (alg >= 5 && (!RocolaOsPico(l[p[12]], out p90) || p90 > p99)) return;
            float ini = float.NaN, fin = float.NaN, zdb = float.NaN; int zhz = 0;
            if (alg >= 6)
            {
                if ((!RocolaOsGuion(l[p[13]]) || !RocolaOsGuion(l[p[14]])) && (!RocolaOsSegundos(l[p[13]], out ini) || !RocolaOsSegundos(l[p[14]], out fin) || ini > fin)) return;
                if (!RocolaOsGuion(l[p[15]]))
                {
                    if (l[p[15]].SequenceEqual("50")) zhz = 50; else if (l[p[15]].SequenceEqual("60")) zhz = 60; else return;
                    if (!RocolaOsNumeros.Flota(l[p[16]], out zdb) || float.IsNaN(zdb) || zdb < 0f || zdb > 120f) return;
                }
                else if (!RocolaOsGuion(l[p[16]])) return;
            }
            float pems = float.NaN; int pegol = 0;
            if (alg >= 7)
            {
                if (!int.TryParse(l[p[18]], NumberStyles.None, CultureInfo.InvariantCulture, out pegol) || pegol < 0) return;
                if (!RocolaOsGuion(l[p[17]]) && (!RocolaOsNumeros.Flota(l[p[17]], out pems) || float.IsNaN(pems) || pems < 0f || pems > 1000f)) return;
            }
            string ruta = vistas.De(l[p[campos - 1]]);
            SonoridadIntegrada antes;
            if (tabla.TryGetValue(ruta, out antes) && antes.Algoritmo > alg) return;
            // (un constructor por algoritmo, como el de siempre: lo que falta, en NaN)
            tabla[ruta] = (alg >= 7) ? new SonoridadIntegrada(alg, lk, pesos, bloques, pico, p99, sil, lra, p90, ini, fin, zhz, zdb, pems, pegol)
                        : (alg >= 6) ? new SonoridadIntegrada(alg, lk, pesos, bloques, pico, p99, sil, lra, p90, ini, fin, zhz, zdb)
                        : (alg >= 5) ? new SonoridadIntegrada(alg, lk, pesos, bloques, pico, p99, sil, lra, p90)
                        : (alg >= 4) ? new SonoridadIntegrada(alg, lk, pesos, bloques, pico, p99, sil, lra)
                        : (alg >= 3) ? new SonoridadIntegrada(alg, lk, pesos, bloques, pico, p99, sil)
                        : (alg >= 2) ? new SonoridadIntegrada(alg, lk, pesos, bloques, pico, p99)
                                     : new SonoridadIntegrada(alg, lk, pesos, bloques);
        }
    }
}
