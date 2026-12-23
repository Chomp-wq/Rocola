// LOS DATOS DEL CLIMA DE VERDAD (la 59): LA SERIE de 15 en 15 minutos de Open-Meteo, LO OBSERVADO en el aeropuerto (METAR) y como salen de ahi los numeros
// del cielo (RocolaOsCieloMuestra) en cada momento. Sin red, sin disco y sin dibujo: lo llena el hilo del cielo (RocolaOs.CieloClima.cs) y lo lee el latido.
//   - LA SERIE: entre dos pasos se interpola en linea recta (la direccion, por el camino corto); antes del primero vale el primero y despues del ultimo, el ultimo.
//   - LO OBSERVADO MANDA: al instante de la observacion vale lo observado; hacia adelante, el pronostico de ahora mas lo que el pronostico se equivoco entonces,
//     y ese arreglo baja hasta 0 a los 90 minutos (sin escalones).
using System;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Rocola
{
    internal sealed class RocolaOsCieloSerie
    {
        internal const int Codigo = 0, Total = 1, Bajas = 2, Medias = 3, Altas = 4, Mm = 5, Nieve = 6, Vis = 7, Viento = 8, Dir = 9, Rafaga = 10, Humedad = 11, Cape = 12, V10 = 13, N = 14;
        internal const int MaxPuntos = 48;
        // los nombres de la respuesta (en el orden de arriba); «precipitation» y «snowfall» del paso de 15 minutos son de 15 minutos (por 4: por hora)
        internal static readonly string[] Nombres = { "weather_code", "cloud_cover", "cloud_cover_low", "cloud_cover_mid", "cloud_cover_high", "precipitation", "snowfall",
            "visibility", "wind_speed_80m", "wind_direction_80m", "wind_gusts_10m", "relative_humidity_2m", "cape", "wind_speed_10m" };
        internal readonly long[] T;         // segundos desde 1970 (UTC), en orden
        internal readonly float[][] V;      // V[punto][campo]; NaN = no se sabe
        internal RocolaOsCieloSerie(long[] t, float[][] v) { T = t; V = v; }

        internal static long Unix(DateTime utc) { return (long)(utc.ToUniversalTime() - DateTime.UnixEpoch).TotalSeconds; }

        // el valor de un campo en un momento
        internal float En(long t, int k)
        {
            int n = T.Length;
            if (n == 0) return float.NaN;
            if (t <= T[0]) return V[0][k];
            if (t >= T[n - 1]) return V[n - 1][k];
            int i = 1;
            while (T[i] < t) i++;
            float a = V[i - 1][k], b = V[i][k], u = (t - T[i - 1]) / (float)(T[i] - T[i - 1]);
            if (float.IsNaN(a)) return b;
            if (float.IsNaN(b)) return a;
            if (k == Codigo) return u < 0.5f ? a : b;
            if (k == Dir) return Vuelta(a + Corto(b - a) * u);
            return a + (b - a) * u;
        }
        internal static float Corto(float d) { return d - 360f * (float)Math.Floor((d + 180f) / 360f); }
        internal static float Vuelta(float g) { return g - 360f * (float)Math.Floor(g / 360f); }

        // LA SERIE DE LA RESPUESTA: «minutely_15» si viene; si no, un solo punto con lo de «current» (si trae las capas); null si no hay capas (la respuesta vieja)
        internal static RocolaOsCieloSerie DeJson(JsonElement raiz, DateTime utcAhora)
        {
            JsonElement m, t, cur;
            if (raiz.ValueKind != JsonValueKind.Object) return null;
            if (raiz.TryGetProperty("minutely_15", out m) && m.ValueKind == JsonValueKind.Object && m.TryGetProperty("time", out t) && t.ValueKind == JsonValueKind.Array
                && m.TryGetProperty(Nombres[Bajas], out _))
            {
                int n = Math.Min(MaxPuntos, t.GetArrayLength()), q = 0;
                long[] ts = new long[n]; float[][] vs = new float[n][];
                for (int i = 0; i < n; i++)
                {
                    long h = Hora(t[i]);
                    if (h <= 0 || (q > 0 && h <= ts[q - 1])) continue;
                    float[] f = new float[N];
                    for (int k = 0; k < N; k++)
                    {
                        JsonElement a; double d = double.NaN;
                        if (m.TryGetProperty(Nombres[k], out a) && a.ValueKind == JsonValueKind.Array && i < a.GetArrayLength() && a[i].ValueKind == JsonValueKind.Number && a[i].TryGetDouble(out d) && double.IsFinite(d)) f[k] = (float)d;
                        else f[k] = float.NaN;
                    }
                    Ajusta(f, 4f);
                    ts[q] = h; vs[q] = f; q++;
                }
                if (q > 0) { Array.Resize(ref ts, q); Array.Resize(ref vs, q); return new RocolaOsCieloSerie(ts, vs); }
            }
            if (!raiz.TryGetProperty("current", out cur) || cur.ValueKind != JsonValueKind.Object || !cur.TryGetProperty(Nombres[Bajas], out _)) return null;
            float[] c = new float[N];
            for (int k = 0; k < N; k++) c[k] = (float)RocolaOsClima.Leer(cur, Nombres[k], double.NaN);
            Ajusta(c, 1f);
            return new RocolaOsCieloSerie(new[] { Unix(utcAhora) }, new[] { c });
        }
        // a las unidades de la muestra: nubes 0-1, lluvia y nieve en mm/h
        private static void Ajusta(float[] f, float porHora)
        {
            for (int k = Total; k <= Altas; k++) f[k] /= 100f;
            f[Mm] *= porHora; f[Nieve] *= porHora;
        }
        private static long Hora(JsonElement e)
        {
            long u; DateTime d;
            if (e.ValueKind == JsonValueKind.Number && e.TryGetInt64(out u)) return u;
            if (e.ValueKind == JsonValueKind.String && DateTime.TryParse(e.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out d)) return Unix(d);
            return 0;
        }

        // en rocola_clima.txt: un renglon «s=hora,campo,campo...» por punto (la 58 no conoce la clave y la salta)
        internal void Escribe(StringBuilder sb, DateTime medida)
        {
            long desde = Unix(medida) - 90 * 60;
            for (int i = 0; i < T.Length; i++)
            {
                if (T[i] < desde) continue;
                sb.Append("s=").Append(T[i].ToString(CultureInfo.InvariantCulture));
                for (int k = 0; k < N; k++) sb.Append(',').Append(Texto(V[i][k]));
                sb.Append('\n');
            }
        }
        internal static string Texto(float v) { return float.IsNaN(v) ? "" : v.ToString("0.##", CultureInfo.InvariantCulture); }
        internal static float Numero(string s) { float v; return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && float.IsFinite(v) ? v : float.NaN; }
        internal static RocolaOsCieloSerie DeTexto(string texto)
        {
            long[] ts = new long[MaxPuntos]; float[][] vs = new float[MaxPuntos][]; int n = 0;
            foreach (string r in texto.Split('\n'))
            {
                if (n >= MaxPuntos || !r.StartsWith("s=", StringComparison.Ordinal)) continue;
                string[] p = r.Substring(2).Trim().Split(',');
                long h;
                if (p.Length < N + 1 || !long.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out h) || (n > 0 && h <= ts[n - 1])) continue;
                float[] f = new float[N];
                for (int k = 0; k < N; k++) f[k] = Numero(p[k + 1]);
                ts[n] = h; vs[n] = f; n++;
            }
            if (n == 0) return null;
            Array.Resize(ref ts, n); Array.Resize(ref vs, n);
            return new RocolaOsCieloSerie(ts, vs);
        }
    }

    // LO OBSERVADO en el aeropuerto, en los numeros del cielo (NaN: el aeropuerto no lo puede decir y vale el pronostico)
    internal sealed class RocolaOsCieloObs
    {
        internal long Cuando;
        internal float Bajas, Medias = float.NaN, Altas = float.NaN, Total, Desarrollo, Tormenta, Bruma, Mm, Nieve, Viento = float.NaN, Dir = float.NaN;
        internal const float BajaPies = 6562f, MediaPies = 19685f;   // 2 000 y 6 000 m
        // lo que queda de las medias del pronostico cuando el aparato automatico no ve nada ahi: solo ve hasta unos 3 600 m (de 2 a 6 km)
        internal float FactorMedias = 1f;
        // EL REPORTE NUEVO ENTRA EN MezclaS (sin escalon): el anterior y la hora a la que llego este. No se guardan en el archivo.
        internal const int MezclaS = 600;
        internal RocolaOsCieloObs Antes; internal long Llegada;
        internal void Enlaza(RocolaOsCieloObs anterior, long ahora)
        {
            if (anterior == null) return;
            if (anterior.Cuando == Cuando) { Antes = anterior.Antes; Llegada = anterior.Llegada; return; }
            RocolaOsCieloObs a = (RocolaOsCieloObs)anterior.MemberwiseClone(); a.Antes = null;   // (sin cadena)
            Antes = a; Llegada = ahora;
        }

        internal string Texto()
        {
            StringBuilder sb = new StringBuilder("obs=").Append(Cuando.ToString(CultureInfo.InvariantCulture));
            foreach (float v in new[] { Bajas, Medias, Altas, Total, Desarrollo, Tormenta, Bruma, Mm, Nieve, Viento, Dir, FactorMedias }) sb.Append(',').Append(RocolaOsCieloSerie.Texto(v));
            return sb.Append('\n').ToString();
        }
        internal static RocolaOsCieloObs DeTexto(string texto)
        {
            foreach (string r in texto.Split('\n'))
            {
                if (!r.StartsWith("obs=", StringComparison.Ordinal)) continue;
                string[] p = r.Substring(4).Trim().Split(',');
                long h;
                if (p.Length < 12 || !long.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) return null;
                float N(int i) => RocolaOsCieloSerie.Numero(p[i]);
                float C(int i) { float v = N(i); return float.IsNaN(v) ? 0f : v; }
                return new RocolaOsCieloObs { Cuando = h, Bajas = C(1), Medias = N(2), Altas = N(3), Total = C(4), Desarrollo = C(5), Tormenta = C(6), Bruma = C(7), Mm = C(8), Nieve = C(9), Viento = N(10), Dir = N(11), FactorMedias = p.Length > 12 && !float.IsNaN(N(12)) ? N(12) : 1f };
            }
            return null;
        }
        // DE UN REPORTE DEL METAR (el objeto de la API) y lo que ya se leyo de el (mm/h, codigo, visibilidad y viento)
        internal static RocolaOsCieloObs De(JsonElement r, RocolaOsMetarObs o)
        {
            RocolaOsCieloObs b = new RocolaOsCieloObs { Cuando = RocolaOsCieloSerie.Unix(o.Cuando) };
            JsonElement v;
            bool capas = false, cierra = false, skc = false, clr = false, auto = false, poco = false;
            void Dice(string t)
            {
                if (t == "SKC") skc = true; else if (t == "CLR" || t == "NCD") clr = true; else if (t == "AUTO") auto = true; else if (t == "CAVOK" || t == "NSC") poco = true;
            }
            if (r.TryGetProperty("cover", out v) && v.ValueKind == JsonValueKind.String) Dice(v.GetString().Trim().ToUpperInvariant());
            if (r.TryGetProperty("clouds", out v) && v.ValueKind == JsonValueKind.Array)
                foreach (JsonElement c in v.EnumerateArray())
                {
                    if (c.ValueKind != JsonValueKind.Object || !c.TryGetProperty("cover", out JsonElement cv) || cv.ValueKind != JsonValueKind.String) continue;
                    string cov = cv.GetString().Trim().ToUpperInvariant();
                    float f = RocolaOsMetar.Cobertura(cov);
                    Dice(cov);
                    if (f <= 0f) continue;
                    capas = true; cierra |= f >= 0.75f;
                    double pies = RocolaOsClima.Leer(c, "base", cov == "VV" ? 0 : double.NaN);
                    if (double.IsNaN(pies) || pies < BajaPies) b.Bajas = Math.Max(b.Bajas, f);
                    else if (pies < MediaPies) b.Medias = float.IsNaN(b.Medias) ? f : Math.Max(b.Medias, f);
                    else b.Altas = float.IsNaN(b.Altas) ? f : Math.Max(b.Altas, f);
                    b.Total = Math.Max(b.Total, f);
                    if (cov == "VV") b.Bruma = 0.85f;
                    if (c.TryGetProperty("type", out JsonElement ct) && ct.ValueKind == JsonValueKind.String) Torre(b, ct.GetString());
                }
            b.Total = Math.Max(b.Total, o.Nubes);
            string crudo = r.TryGetProperty("rawOb", out v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            int rmk = crudo.IndexOf(" RMK", StringComparison.Ordinal);
            foreach (string p in (rmk < 0 ? crudo : crudo.Substring(0, rmk)).Split(' '))
                if (p.EndsWith("CB", StringComparison.Ordinal) && p.Length == 8) Torre(b, "CB");
                else if (p.EndsWith("TCU", StringComparison.Ordinal) && p.Length == 9) Torre(b, "TCU");
                else Dice(p);
            // LAS MEDIAS que el reporte descarta: con SKC, o con capas de un observador que no cierran el cielo, no hay; con el automatico solo
            // las de hasta donde ve. Con CAVOK y NSC (solo hablan de abajo) o con BKN u OVC (tapan lo de arriba), las del pronostico.
            if (float.IsNaN(b.Medias) && !cierra && !poco)
            {
                if (clr || (auto && !skc)) b.FactorMedias = 0.6f;
                else if (skc || capas) b.Medias = 0f;
            }
            // el tiempo: truenos aqui o cerca, y la bruma (en Mexico «HZY» viene en las notas)
            foreach (string t in o.Tiempo.ToUpperInvariant().Split(' '))
            {
                if (t.Contains("TS")) b.Tormenta = Math.Max(b.Tormenta, t.StartsWith("VC", StringComparison.Ordinal) ? 0.5f : 1f);
                if (t.StartsWith("VC", StringComparison.Ordinal) || t.StartsWith("RE", StringComparison.Ordinal)) continue;
                if (t.Contains("FG") && !t.Contains("MI")) b.Bruma = Math.Max(b.Bruma, 0.85f);
                if (t.Contains("BR")) b.Bruma = Math.Max(b.Bruma, 0.6f);   // (como la 58 con neblina de 3 km o mas)
                if (t.Contains("HZ") || t.Contains("FU")) b.Bruma = Math.Max(b.Bruma, 0.35f);
            }
            if (rmk >= 0 && crudo.IndexOf(" HZY", rmk, StringComparison.Ordinal) >= 0) b.Bruma = Math.Max(b.Bruma, 0.35f);
            if (o.VisibilidadM.HasValue) b.Bruma = Math.Max(b.Bruma, BrumaDeVisibilidad((float)o.VisibilidadM.Value));
            bool nieve = (o.Codigo >= 71 && o.Codigo <= 77) || o.Codigo == 85 || o.Codigo == 86;
            b.Mm = nieve ? 0f : o.Lluvia; b.Nieve = nieve ? o.Lluvia : 0f;
            if (o.VientoKmh.HasValue) b.Viento = (float)o.VientoKmh.Value;
            if (o.Direccion.HasValue) b.Dir = (float)o.Direccion.Value;
            return b;
        }
        private static void Torre(RocolaOsCieloObs b, string tipo)
        {
            if (tipo == "CB") { b.Desarrollo = 1f; b.Tormenta = Math.Max(b.Tormenta, 0.5f); }
            else if (tipo == "TCU") b.Desarrollo = Math.Max(b.Desarrollo, 0.6f);
        }
        // la bruma por la visibilidad (m): 1 km o menos, entera; 3 km 0,6; 6 km 0,25; 10 km 0,08; 20 km o mas, nada
        internal static float BrumaDeVisibilidad(float m)
        {
            if (!float.IsFinite(m)) return 0f;
            if (m <= 1000f) return 1f;
            if (m <= 3000f) return 1f - 0.4f * (m - 1000f) / 2000f;
            if (m <= 6000f) return 0.6f - 0.35f * (m - 3000f) / 3000f;
            if (m <= 10000f) return 0.25f - 0.17f * (m - 6000f) / 4000f;
            return m >= 20000f ? 0f : 0.08f * (20000f - m) / 10000f;
        }
    }

    internal static class RocolaOsCieloDatos
    {
        private static float U(float v) { return v > 0f ? (v < 1f ? v : 1f) : 0f; }
        private static float Si(float v, float siNo) { return float.IsNaN(v) ? siNo : v; }

        // LO QUE DICE EL PRONOSTICO en un momento; sin serie, la base (lo del clima de ahora por su tipo)
        private static RocolaOsCieloMuestra Pronostico(RocolaOsCieloSerie s, long t, RocolaOsCieloMuestra deTipo, out float viento10)
        {
            RocolaOsCieloMuestra m = deTipo.Copia();
            viento10 = m.Viento;
            if (s == null) return m;
            float cod = s.En(t, RocolaOsCieloSerie.Codigo), vis = s.En(t, RocolaOsCieloSerie.Vis);
            bool hayCodigo = !float.IsNaN(cod);   // (sin codigo o sin visibilidad no se toma por «cielo limpio»: valen los del tiempo de ahora)
            int codigo = hayCodigo ? (int)cod : 0;
            float total = U(Si(s.En(t, RocolaOsCieloSerie.Total), deTipo.Total));
            m.Bajas = U(Si(s.En(t, RocolaOsCieloSerie.Bajas), total * 0.75f));
            m.Medias = U(Si(s.En(t, RocolaOsCieloSerie.Medias), total * 0.4f));
            m.Altas = U(Si(s.En(t, RocolaOsCieloSerie.Altas), total * 0.35f));
            m.Total = Math.Max(total, RocolaOsCieloMuestra.Tapado(m.Bajas, m.Medias, 0f));
            float mm = Math.Max(0f, Si(s.En(t, RocolaOsCieloSerie.Mm), deTipo.LluviaMm)), nieve = Math.Max(0f, Si(s.En(t, RocolaOsCieloSerie.Nieve), 0f));
            if (nieve > 0.01f) { nieve = Math.Max(nieve, mm); mm = 0f; }
            m.LluviaMm = mm; m.NieveMm = nieve;
            float cape = Si(s.En(t, RocolaOsCieloSerie.Cape), 0f);
            m.Tormenta = codigo >= 95 ? 1f : 0.45f * U((cape - 600f) / 1400f) * U(mm);   // (con mucha energia en el aire y lluvia: posible)
            m.Desarrollo = U((cape - 300f) / 1700f) * U(m.Bajas * 3f);
            if (codigo >= 95) m.Desarrollo = 1f; else if (codigo >= 80 && codigo <= 82) m.Desarrollo = Math.Max(m.Desarrollo, 0.5f);
            if (!hayCodigo) { m.Tormenta = Math.Max(m.Tormenta, deTipo.Tormenta); m.Desarrollo = Math.Max(m.Desarrollo, deTipo.Desarrollo); }
            float bruma = RocolaOsCieloObs.BrumaDeVisibilidad(vis);
            if (float.IsNaN(vis)) bruma = Math.Max(bruma, deTipo.Bruma);
            bruma = Math.Max(bruma, 0.2f * U((Si(s.En(t, RocolaOsCieloSerie.Humedad), 0f) - 85f) / 15f));
            bruma = Math.Max(bruma, 0.12f * U(mm + nieve));
            if (codigo == 45 || codigo == 48) bruma = Math.Max(bruma, 0.6f);
            m.Bruma = bruma;
            float v80 = s.En(t, RocolaOsCieloSerie.Viento), v10 = s.En(t, RocolaOsCieloSerie.V10);
            viento10 = Si(v10, Si(v80, deTipo.Viento));
            m.Viento = Math.Max(0f, Si(v80, viento10));
            m.Rafaga = Math.Max(m.Viento, Si(s.En(t, RocolaOsCieloSerie.Rafaga), m.Viento));
            m.Direccion = Si(s.En(t, RocolaOsCieloSerie.Dir), deTipo.Direccion);
            return m;
        }

        // LA MUESTRA de un momento: el pronostico de ese momento y el arreglo de lo observado
        internal static RocolaOsCieloMuestra De(RocolaOsClima c, DateTime utc, RocolaOsCieloMuestra deTipo)
        {
            long t = RocolaOsCieloSerie.Unix(utc);
            float v10;
            RocolaOsCieloMuestra m = Pronostico(c.Serie, t, deTipo, out v10);
            RocolaOsCieloObs o = c.Obs;
            if (o != null)
            {
                float u = o.Antes == null ? 1f : U((t - o.Llegada) / (float)RocolaOsCieloObs.MezclaS);
                if (u >= 1f) Observado(m, v10, c.Serie, o, t, deTipo);
                else
                {   // recien llegado: del reporte anterior a este, de a poco
                    RocolaOsCieloMuestra v = m.Copia();
                    Observado(v, v10, c.Serie, o.Antes, t, deTipo);
                    Observado(m, v10, c.Serie, o, t, deTipo);
                    Mezcla(m, v, 1f - u);
                }
            }
            m.Espesor = Espesor(m.Bajas, m.Medias, m.LluviaMm + m.NieveMm, m.Desarrollo, c.DeDia);
            return m;
        }
        private static void Observado(RocolaOsCieloMuestra m, float v10, RocolaOsCieloSerie serie, RocolaOsCieloObs o, long t, RocolaOsCieloMuestra deTipo)
        {
                float w = RocolaOsMetar.Peso(t - o.Cuando);   // (la 59) entero 70 min, 0 a los 120
                if (w > 0f)
                {
                    RocolaOsCieloMuestra p = Pronostico(serie, Math.Min(t, o.Cuando), deTipo, out float p10);
                    m.Bajas = U(m.Bajas + w * (o.Bajas - p.Bajas));
                    float medias = float.IsNaN(o.Medias) ? p.Medias * o.FactorMedias : o.Medias;
                    m.Medias = U(m.Medias + w * (medias - p.Medias));
                    if (!float.IsNaN(o.Altas)) m.Altas = U(m.Altas + w * Math.Max(0f, o.Altas - p.Altas));   // (el aeropuerto no ve todos los cirros: nunca los quita)
                    // lo tapado: lo observado, y lo que el aeropuerto no alcanza a ver
                    float visto = Math.Max(o.Total, RocolaOsCieloMuestra.Tapado(0f, float.IsNaN(o.Medias) ? medias : 0f, p.Altas));
                    m.Total = U(m.Total + w * (visto - p.Total));
                    m.LluviaMm = Math.Max(0f, m.LluviaMm + w * (o.Mm - p.LluviaMm));
                    m.NieveMm = Math.Max(0f, m.NieveMm + w * (o.Nieve - p.NieveMm));
                    m.Tormenta = U(m.Tormenta + w * (o.Tormenta - p.Tormenta));
                    m.Desarrollo = U(m.Desarrollo + w * (Math.Max(o.Desarrollo, p.Desarrollo * U(o.Bajas * 3f)) - p.Desarrollo));
                    m.Bruma = U(m.Bruma + w * (o.Bruma - p.Bruma));
                    if (!float.IsNaN(o.Viento))
                    {
                        float d = w * (o.Viento - p10);
                        m.Viento = Math.Max(0f, m.Viento + d); m.Rafaga = Math.Max(m.Viento, m.Rafaga + d);
                    }
                    if (!float.IsNaN(o.Dir)) m.Direccion = RocolaOsCieloSerie.Vuelta(m.Direccion + w * RocolaOsCieloSerie.Corto(o.Dir - p.Direccion));
                }
        }
        // m = m + k (v - m), en lo que mueve lo observado
        private static void Mezcla(RocolaOsCieloMuestra m, RocolaOsCieloMuestra v, float k)
        {
            float H(float a, float b) { return a + (b - a) * k; }
            m.Bajas = H(m.Bajas, v.Bajas); m.Medias = H(m.Medias, v.Medias); m.Altas = H(m.Altas, v.Altas); m.Total = H(m.Total, v.Total);
            m.LluviaMm = H(m.LluviaMm, v.LluviaMm); m.NieveMm = H(m.NieveMm, v.NieveMm); m.Tormenta = H(m.Tormenta, v.Tormenta);
            m.Desarrollo = H(m.Desarrollo, v.Desarrollo); m.Bruma = H(m.Bruma, v.Bruma); m.Viento = H(m.Viento, v.Viento); m.Rafaga = H(m.Rafaga, v.Rafaga);
            m.Direccion = RocolaOsCieloSerie.Vuelta(m.Direccion + k * RocolaOsCieloSerie.Corto(v.Direccion - m.Direccion));
        }
        // LO GRUESA que se ve la nube: por lo que tapan las bajas y las medias, lo que llueve y cuanto crecio (de noche, algo menos)
        internal static float Espesor(float bajas, float medias, float mm, float desarrollo, bool dia)
        {
            float c = RocolaOsCieloMuestra.Tapado(bajas, medias, 0f);
            float e = 0.5f * c * c + 0.15f * U(mm / 2f) + 0.2f * U(mm / 10f) + 0.08f * desarrollo;
            return U(dia ? e : e * 0.9f);
        }

        // PARA LA BITACORA: en palabras y numeros; y si cambio «de verdad» respecto de lo ultimo que se apunto
        internal static string Describe(RocolaOsCieloMuestra m)
        {
            string P(float v) => ((int)Math.Round(v * 100)).ToString(CultureInfo.InvariantCulture);
            return "nubes " + P(m.Total) + " % (bajas " + P(m.Bajas) + ", medias " + P(m.Medias) + ", altas " + P(m.Altas) + "), espesor " + P(m.Espesor) + ", bruma " + P(m.Bruma)
                + ", lluvia " + m.LluviaMm.ToString("0.#", CultureInfo.InvariantCulture) + " mm/h, viento " + m.Viento.ToString("0", CultureInfo.InvariantCulture)
                + " km/h con rafagas de " + m.Rafaga.ToString("0", CultureInfo.InvariantCulture) + (m.Tormenta >= 0.9f ? ", tormenta" : m.Tormenta > 0.15f ? ", tormenta posible o lejos" : "");
        }
        internal static bool Cambio(RocolaOsCieloMuestra a, RocolaOsCieloMuestra b)
        {
            return a == null || Math.Abs(a.Bajas - b.Bajas) > 0.2f || Math.Abs(a.Medias - b.Medias) > 0.2f || Math.Abs(a.Altas - b.Altas) > 0.2f || Math.Abs(a.Espesor - b.Espesor) > 0.2f
                || Math.Abs(a.Bruma - b.Bruma) > 0.2f || Math.Abs(a.Rafaga - b.Rafaga) > 12f || Math.Abs(a.Tormenta - b.Tormenta) > 0.3f || (a.LluviaMm > 0.05f) != (b.LluviaMm > 0.05f)
                || Math.Abs(a.LluviaMm - b.LluviaMm) > 3f;
        }
    }
}
