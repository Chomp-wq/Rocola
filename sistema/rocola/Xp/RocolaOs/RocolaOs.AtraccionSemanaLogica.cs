// LA CUENTA DE LA SEMANA DEL MODO ATRACCION: la logica pura (Rocola OS; peticion del dueno del 23-11-2026: «en el modo atraccion, cambia los
// avisos [...] luego, las canciones mas pedidas, en vez de ser las mas pedidas de la noche, seran las mas pedidas de la semana»).
// Sin Form1, sin archivos ni reloj: la prueba (Pruebas/RocolaOs/atraccion-semana) compila este archivo solo. Un dia se nombra como lo hace
// XP con la noche (ClaveNoche: hasta las 8 de la manana todavia es el dia de ayer, «AAAA-MM-DD»); la semana es una VENTANA MOVIL: el dia de
// hoy y los 6 anteriores. Archivo rocola_semana.txt: «semana=1» y luego «AAAA-MM-DD|veces|ruta» (de la mas vieja a la mas nueva).
// Lo de Form1 (leer, guardar, enganches) esta en RocolaOs.AtraccionSemana.cs.
// CON EL RELOJ MAL PUESTO NO SE BORRA LA SEMANA (2-12-2026, revision G3-05): si la placa perdio la hora (la pila del reloj muerta, o un apagon que
// lo reinicio) la rocola arranca en el 2000 o el 2009, mucho antes de que la hora por internet la corrija; con «hoy» en el pasado ningun dia del
// archivo caia en la ventana y se tiraba la semana entera (y la fama del buscador, que sale de ella). Ahora, si «hoy» es ANTERIOR al dia mas
// nuevo del archivo Y el reloj no es creible (anterior al dia en que se compilo el programa: lo decide quien llama, RocolaOs.AtraccionSemana.cs),
// el archivo se carga tal cual, no se poda, no se guarda, y la lista y la cuenta usan como «hoy» el dia mas nuevo del archivo (Efectivo) hasta
// que la hora sea creible. Con la hora creible, el comportamiento de siempre: un dia del archivo que cae en el futuro (el reloj estuvo
// adelantado y ya se corrigio) NO protege nada, se descarta como cualquier dia fuera de la ventana: asi un archivo con un dia del futuro lejano
// nunca bloquea la cuenta para siempre.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rocola
{
    internal sealed class AtraccionSemanaDatos
    {
        internal const int Dias = 7, TopePorDia = 400;   // TopePorDia = NocheTope de XP
        internal const string Cabecera = "semana=1";
        internal readonly Dictionary<string, Dictionary<string, int>> PorDia = new Dictionary<string, Dictionary<string, int>>();
        internal readonly Dictionary<string, long> Orden = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);   // la ultima pedida de cada ruta
        internal long Seq;
        internal bool GuardaLoDeAntes = true;   // (la 65) la de Spotify no: es memoria temporal de 7 dias
        internal int Version;   // sube con cada cambio (para recordar la suma)

        // el dia (como ClaveNoche de XP) de un momento: antes de las 8 de la manana todavia es el de ayer
        internal static string ClaveDia(DateTime t) { return t.AddHours(-8).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }

        // el dia mas nuevo del archivo (null si no hay ninguno): las claves son «AAAA-MM-DD», asi que el orden de texto es el de las fechas
        internal string Nuevo()
        {
            string n = null;
            foreach (string k in PorDia.Keys) if (n == null || string.CompareOrdinal(k, n) > 0) n = k;
            return n;
        }
        // (2-12-2026) true si «hoy» es anterior al dia mas nuevo del archivo y el reloj no es creible: ni se descarta, ni se poda, ni se guarda
        internal bool Protege(string hoy, bool relojCreible)
        {
            if (relojCreible || !EsDia(hoy)) return false;
            string n = Nuevo();
            return n != null && Salto(hoy, n);
        }
        // «hoy» es anterior al dia mas nuevo del archivo, o (la 65, I: el reloj adelantado, un BIOS en 2038) mas de 400 dias despues. Sin lo segundo, una rocola que
        // vive siempre sin hora buena sigue contando: su «hoy» avanza de dia en dia
        private static bool Salto(string hoy, string nuevo)
        {
            DateTime h, n;
            return string.CompareOrdinal(hoy, nuevo) < 0 || (DateTime.TryParseExact(hoy, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out h)
                && DateTime.TryParseExact(nuevo, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out n) && (h - n).TotalDays > 400);
        }
        // el «hoy» con el que se cuenta y se suma: el de verdad, o con el reloj protegido el dia mas nuevo del archivo
        internal string Efectivo(string hoy, bool relojCreible) { return Protege(hoy, relojCreible) ? Nuevo() : hoy; }
        private static bool EsDia(string d)
        {
            DateTime t;
            return d != null && d.Length == 10 && DateTime.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
        }

        // los dias de la ventana que acaba en «hoy»; vacio si «hoy» no es una fecha
        // (la 55, B12) la de la ultima «hoy»: la pide la poda y la suma cada vez que se mira la lista (cada 0,5 s con el buscador abierto) y se armaba otra con sus
        // siete fechas en texto cada vez. Es una lista que nadie cambia (todos solo la leen).
        private sealed class VentanaGuardada { internal string Hoy; internal List<string> Dias; }
        private static VentanaGuardada ventanaGuardada;
        internal static List<string> Ventana(string hoy)
        {
            VentanaGuardada g = System.Threading.Volatile.Read(ref ventanaGuardada);
            if (g != null && string.Equals(g.Hoy, hoy, StringComparison.Ordinal)) return g.Dias;
            List<string> r = new List<string>(Dias);
            DateTime d;
            if (DateTime.TryParseExact(hoy, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                for (int i = 0; i < Dias; i++) r.Add(d.AddDays(-i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            System.Threading.Volatile.Write(ref ventanaGuardada, new VentanaGuardada { Hoy = hoy, Dias = r });
            return r;
        }

        // suma 1 a la ruta en ese dia (con el tope de rutas distintas por dia); false si no cuenta
        internal bool Cuenta(string ruta, string dia)
        {
            if (string.IsNullOrEmpty(ruta) || string.IsNullOrEmpty(dia)) return false;
            Dictionary<string, int> d;
            if (!PorDia.TryGetValue(dia, out d)) { d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); PorDia[dia] = d; }
            int n; d.TryGetValue(ruta, out n);
            if (n == 0 && d.Count >= TopePorDia) return false;
            d[ruta] = n + 1; Orden[ruta] = ++Seq; Version++;
            return true;
        }

        // quita los dias fuera de la ventana (y el orden de lo que ya no cuenta); true si quito algo
        internal bool Poda(string hoy, bool relojCreible = true)
        {
            if (Protege(hoy, relojCreible)) return false;   // (2-12-2026) el reloj esta atrasado: no se tira nada
            List<string> v = Ventana(hoy), fuera = new List<string>();
            foreach (string k in PorDia.Keys) if (!v.Contains(k)) fuera.Add(k);
            if (fuera.Count == 0) return false;
            if (GuardaLoDeAntes) Conserva(hoy, fuera);
            if (fuera.Count == 0) return false;
            for (int i = 0; i < fuera.Count; i++) PorDia.Remove(fuera[i]);
            List<string> sobra = new List<string>();
            foreach (string r in Orden.Keys) { if (!Esta(r)) sobra.Add(r); }
            for (int i = 0; i < sobra.Count; i++) Orden.Remove(sobra[i]);
            Version++;
            return true;
        }
        // (la 65) SI EL RELOJ DICE QUE PASARON MUCHOS DIAS DE GOLPE (un ano adelantado: ahi ni los 400 dias ni los 10 anos lo notan), lo de antes NO se tira: no
        // cuenta (la suma es la de la ventana), pero sigue en el archivo y al volver la hora buena esta donde estaba. «De golpe»: mas de una semana entera sin
        // ningun dia apuntado. Se tira cuando despues del hueco ya hay 7 dias con canciones (el tiempo si paso), o lo mas viejo al juntarse 28 guardados.
        private const int TopeGuardados = 4 * Dias;
        private void Conserva(string hoy, List<string> fuera)
        {
            List<string> d = new List<string>();
            foreach (string k in PorDia.Keys) if (EsDia(k) && string.CompareOrdinal(k, hoy) <= 0) d.Add(k);
            if (!EsDia(hoy) || d.Count == 0) return;
            d.Sort(StringComparer.Ordinal);
            int desde = -1;   // el primer dia de despues del ultimo hueco (d.Count: desde el ultimo apuntado hasta hoy)
            string antes = hoy;
            for (int i = d.Count - 1; i >= 0; i--) { if (Entre(d[i], antes) > Dias) { desde = i + 1; break; } antes = d[i]; }
            if (desde < 0 || d.Count - desde >= Dias) return;
            for (int i = desde - 1, n = 0; i >= 0 && n < TopeGuardados; i--, n++) fuera.Remove(d[i]);
        }
        private static double Entre(string a, string b)
        {
            return (DateTime.ParseExact(b, "yyyy-MM-dd", CultureInfo.InvariantCulture) - DateTime.ParseExact(a, "yyyy-MM-dd", CultureInfo.InvariantCulture)).TotalDays;
        }
        private bool Esta(string ruta) { foreach (Dictionary<string, int> d in PorDia.Values) if (d.ContainsKey(ruta)) return true; return false; }

        // la suma de los dias de la ventana
        internal Dictionary<string, int> Suma(string hoy)   // (con el reloj protegido, llamar con Efectivo)
        {
            Dictionary<string, int> t = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            List<string> v = Ventana(hoy);
            foreach (KeyValuePair<string, Dictionary<string, int>> dia in PorDia)
            {
                if (!v.Contains(dia.Key)) continue;
                foreach (KeyValuePair<string, int> kv in dia.Value) { int n; t.TryGetValue(kv.Key, out n); t[kv.Key] = n + kv.Value; }
            }
            return t;
        }

        // «semana=1» y «AAAA-MM-DD|veces|ruta», de la mas vieja a la mas nueva (dentro de un dia, de la pedida hace mas tiempo a la ultima)
        internal string Texto(string hoy)
        {
            List<string> v = Ventana(hoy);
            List<string> dias = new List<string>();
            foreach (string k in PorDia.Keys) if (v.Contains(k) || (GuardaLoDeAntes && v.Count > 0 && string.CompareOrdinal(k, hoy) < 0)) dias.Add(k);   // (la 65) lo que Poda conserva tambien se escribe
            dias.Sort(StringComparer.Ordinal);
            StringBuilder sb = new StringBuilder(64);
            sb.Append(Cabecera).Append("\r\n");
            for (int i = 0; i < dias.Count; i++)
            {
                Dictionary<string, int> d = PorDia[dias[i]];
                List<string> ks = new List<string>(d.Keys);
                ks.Sort(delegate (string a, string b)
                {
                    long x, y; Orden.TryGetValue(a, out x); Orden.TryGetValue(b, out y);
                    int c = x.CompareTo(y); return c != 0 ? c : string.CompareOrdinal(a, b);
                });
                for (int j = 0; j < ks.Count; j++)
                    sb.Append(dias[i]).Append('|').Append(d[ks[j]].ToString(CultureInfo.InvariantCulture)).Append('|').Append(ks[j]).Append("\r\n");
            }
            return sb.ToString();
        }

        // lee las lineas de un archivo (sin tocar lo que ya hay si no es el formato); false si no es «semana=1». Los dias fuera de la ventana se descartan
        internal bool Carga(string[] ls, string hoy, bool relojCreible = true)
        {
            if (ls == null || ls.Length == 0 || ls[0].Trim() != Cabecera) return false;
            List<string> v = Ventana(hoy);
            // (2-12-2026) con el reloj atrasado y sin creer: se mira el dia mas nuevo del archivo y, si «hoy» es anterior, entran todos los dias
            // que sean una fecha (no solo los de la ventana de «hoy»)
            string nuevo = null;
            if (!relojCreible && EsDia(hoy))
                for (int i = 1; i < ls.Length; i++)
                {
                    string s0 = ls[i]; if (s0 == null || s0.Length < 12 || s0[10] != '|') continue;
                    string d0 = s0.Substring(0, 10); if (!EsDia(d0)) continue;
                    if (nuevo == null || string.CompareOrdinal(d0, nuevo) > 0) nuevo = d0;
                }
            bool atrasado = nuevo != null && Salto(hoy, nuevo);
            for (int i = 1; i < ls.Length; i++)
            {
                string s = ls[i]; if (s == null) continue;
                int b1 = s.IndexOf('|'); if (b1 != 10) continue;
                int b2 = s.IndexOf('|', b1 + 1); if (b2 <= b1 + 1 || b2 >= s.Length - 1) continue;
                string dia = s.Substring(0, b1);
                if (atrasado ? !EsDia(dia) : !v.Contains(dia) && !(GuardaLoDeAntes && v.Count > 0 && EsDia(dia) && string.CompareOrdinal(dia, hoy) < 0)) continue;   // (la 65) lo de antes entra: Poda decide
                int n;
                if (!int.TryParse(s.Substring(b1 + 1, b2 - b1 - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n <= 0) continue;
                string p = s.Substring(b2 + 1);
                Dictionary<string, int> d;
                if (!PorDia.TryGetValue(dia, out d)) { d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); PorDia[dia] = d; }
                if (!d.ContainsKey(p) && d.Count >= TopePorDia) continue;
                d[p] = n; Orden[p] = ++Seq;
            }
            Version++;
            return true;
        }

        // se siembra con lo de hoy (la cuenta de la noche) cuando no hay archivo de la semana; las claves ya vienen de la mas vieja a la mas nueva
        internal void Siembra(string dia, IList<KeyValuePair<string, int>> hoyCuenta)
        {
            if (hoyCuenta == null) return;
            Dictionary<string, int> d;
            if (!PorDia.TryGetValue(dia, out d)) { d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); PorDia[dia] = d; }
            for (int i = 0; i < hoyCuenta.Count; i++)
            {
                if (hoyCuenta[i].Value <= 0 || (!d.ContainsKey(hoyCuenta[i].Key) && d.Count >= TopePorDia)) continue;
                d[hoyCuenta[i].Key] = hoyCuenta[i].Value; Orden[hoyCuenta[i].Key] = ++Seq;
            }
            Version++;
        }
    }
}
