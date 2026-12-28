// EL CIELO VIVO DE ROCOLA OS, NUCLEO: EL CLIMA DE AFUERA, EL LUGAR POR INTERNET Y rocola_fechas.txt (PLAN_CIELO_VIVO.md §2 y §3). Todo lo
// que espera (red y disco) va en UN hilo de fondo (RocolaOs.Hilo «cielo», nice 19), nunca en el de la pantalla: el hilo pone lo que sabe en
// tres referencias que se cambian enteras (Guardado, Lugar, Fechas) y el latido las lee para la foto del cielo.
//   - EL CLIMA (CL1, la clave «clima»): Open-Meteo (gratis y sin llave) cada 15 minutos; al cambiar de ciudad, al momento. El ultimo se guarda
//     en rocola_clima.txt y vale 3 horas: sin internet, a las 3 h el cielo vuelve a lo normal (despejado).
//   - EL LUGAR (con ciudad_bar=0): ipapi.co, ipwho.is o get.geojs.io, una vez por semana (rocola_clima_lugar.txt); sin internet, el ultimo; sin
//     ninguno, la Ciudad de Mexico.
//   - EL METAR (RocolaOs.CieloMetar.cs): la observacion del aeropuerto mas cercano (a 40 km o menos), si es de menos de 90 min, manda sobre Open-Meteo.
//   - rocola_fechas.txt: se vuelve a leer cuando cambia (RocolaOs.CieloFiestas.cs).
// Para las pruebas: ROCOLA_CLIMA (un tipo, o «tipo,nubes,lluvia,viento,direccion,temperatura»: sin red, no caduca), ROCOLA_CLIMA_API y
// ROCOLA_LUGAR_API (servidores falsos), ROCOLA_CIUDAD («lat,lon»: el lugar sin red) y ROCOLA_CLIMA_YA (sin la espera de 20 s del principio).
// Nunca llaves: ni Open-Meteo ni los del lugar las piden. Solo los escribe el programa.
using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace Rocola
{
    internal enum RocolaOsClimaTipo { SinSaber = 0, Despejado, PocoNublado, Nublado, Neblina, Llovizna, Lluvia, Aguacero, Tormenta, Nieve }

    // UN CLIMA (inmutable)
    internal sealed class RocolaOsClima
    {
        internal readonly RocolaOsClimaTipo Tipo;
        internal readonly int Codigo;            // el de la OMM que da Open-Meteo (-1: forzado o sin saber)
        internal readonly float Nubes;           // 0 a 1
        internal readonly float Lluvia;          // mm/h (lluvia, chubascos y nieve)
        internal readonly float Viento;          // km/h
        internal readonly float Direccion;       // grados, de donde viene (0 norte, 90 este)
        internal readonly float Temperatura;     // grados C (NaN: no se sabe)
        internal readonly float Visibilidad;     // metros (NaN: no se sabe)
        internal readonly bool DeDia;            // lo que dice Open-Meteo (is_day)
        internal readonly DateTime Medida;       // cuando se midio (UTC)
        internal readonly bool Forzado;          // ROCOLA_CLIMA o «Ver como se veria»: no caduca
        internal readonly string Fuente;         // «metar» (observado en un aeropuerto) o «» (Open-Meteo, forzado)
        internal readonly string Estacion;       // el id de la estacion del METAR («MMGL»)
        internal readonly float Km;              // su distancia al bar
        // (la 59) los datos de verdad (RocolaOs.CieloSerie.cs): la serie de 15 en 15 y lo observado; se ponen antes de publicar el clima y ya no cambian
        internal RocolaOsCieloSerie Serie;
        internal RocolaOsCieloObs Obs;
        internal double La = double.NaN, Lo = double.NaN;   // (la 59) de donde es
        internal RocolaOsCieloMuestra Muestra;   // solo «Ver como se veria»: unos numeros fijos
        internal const double ValeHoras = 3;
        internal static readonly RocolaOsClima Despejado0 = new RocolaOsClima(RocolaOsClimaTipo.Despejado, -1, 0f, 0f, 0f, 0f, float.NaN, float.NaN, true, DateTime.MinValue, false);
        internal RocolaOsClima(RocolaOsClimaTipo tipo, int codigo, float nubes, float lluvia, float viento, float direccion, float temperatura, float visibilidad,
                               bool deDia, DateTime medida, bool forzado) : this(tipo, codigo, nubes, lluvia, viento, direccion, temperatura, visibilidad, deDia, medida, forzado, "", "", 0f) { }
        internal RocolaOsClima(RocolaOsClimaTipo tipo, int codigo, float nubes, float lluvia, float viento, float direccion, float temperatura, float visibilidad,
                               bool deDia, DateTime medida, bool forzado, string fuente, string estacion, float km)
        {
            Fuente = fuente ?? ""; Estacion = estacion ?? ""; Km = float.IsFinite(km) ? km : 0f;
            float nc = float.IsFinite(nubes) ? nubes : 0f, ll = float.IsFinite(lluvia) ? lluvia : 0f, vi = float.IsFinite(viento) ? viento : 0f;
            Tipo = tipo; Codigo = codigo; Nubes = Math.Max(0f, Math.Min(1f, nc)); Lluvia = Math.Max(0f, ll); Viento = Math.Max(0f, vi);
            Direccion = float.IsFinite(direccion) ? direccion : 0f;
            Temperatura = float.IsInfinity(temperatura) ? float.NaN : temperatura;
            Visibilidad = float.IsInfinity(visibilidad) ? float.NaN : visibilidad;
            DeDia = deDia; Medida = medida; Forzado = forzado;
        }
        // si todavia vale (3 h desde la medida; el forzado siempre)
        internal bool Vigente(DateTime utcAhora)
        {
            if (Forzado) return true;
            if (Tipo == RocolaOsClimaTipo.SinSaber || Medida == DateTime.MinValue) return false;
            double mins = (utcAhora - Medida).TotalMinutes;
            return mins >= -10 && mins <= ValeHoras * 60;
        }
        // (la 59) lo que se ensena: el mismo dato con el nombre, las nubes y la lluvia de lo que pinta el cielo
        internal RocolaOsClima Mostrado(RocolaOsClimaTipo tipo, RocolaOsCieloMuestra m)
        {
            return new RocolaOsClima(tipo, Codigo, m.Total, m.LluviaMm + m.NieveMm, Viento, Direccion, Temperatura, Visibilidad, DeDia, Medida, Forzado, Fuente, Estacion, Km) { Serie = Serie, Obs = Obs };
        }
        internal RocolaOsClima AClimaConMedida(DateTime medida) { return new RocolaOsClima(Tipo, Codigo, Nubes, Lluvia, Viento, Direccion, Temperatura, Visibilidad, DeDia, medida, Forzado, Fuente, Estacion, Km) { Serie = Serie, Obs = Obs, Muestra = Muestra }; }   // (las pruebas)
        internal string Nombre { get { return NombreDe(Tipo); } }
        internal static string NombreDe(RocolaOsClimaTipo t)
        {
            switch (t)
            {
                case RocolaOsClimaTipo.Despejado: return "despejado"; case RocolaOsClimaTipo.PocoNublado: return "poco nublado"; case RocolaOsClimaTipo.Nublado: return "nublado";
                case RocolaOsClimaTipo.Neblina: return "neblina"; case RocolaOsClimaTipo.Llovizna: return "llovizna"; case RocolaOsClimaTipo.Lluvia: return "lluvia";
                case RocolaOsClimaTipo.Aguacero: return "aguacero"; case RocolaOsClimaTipo.Tormenta: return "tormenta"; case RocolaOsClimaTipo.Nieve: return "nieve";
                default: return "sin saber";
            }
        }
        // LOS CODIGOS DE LA OMM que da Open-Meteo (como el programa anterior, Motor/CieloClima.cs DeCodigo, con «aguacero» por «lluvia fuerte»)
        internal static RocolaOsClimaTipo DeCodigo(int c, float nubes)
        {
            if (c >= 95) return RocolaOsClimaTipo.Tormenta;
            if (c == 71 || c == 73 || c == 75 || c == 77 || c == 85 || c == 86) return RocolaOsClimaTipo.Nieve;
            if (c == 65 || c == 82 || c == 67) return RocolaOsClimaTipo.Aguacero;
            if (c == 61 || c == 63 || c == 66 || c == 80 || c == 81) return RocolaOsClimaTipo.Lluvia;
            if (c >= 51 && c <= 57) return RocolaOsClimaTipo.Llovizna;
            if (c == 45 || c == 48) return RocolaOsClimaTipo.Neblina;
            if (c == 3 || nubes >= 0.75f) return RocolaOsClimaTipo.Nublado;
            if (c == 1 || c == 2 || nubes >= 0.3f) return RocolaOsClimaTipo.PocoNublado;
            return RocolaOsClimaTipo.Despejado;
        }
        // UN TIPO POR SU NOMBRE (ROCOLA_CLIMA, «Ver como se veria», las pruebas): despejado, poco, nublado, neblina, llovizna, lluvia, aguacero (o
        // fuerte), tormenta, nieve. SinSaber si no es ninguno.
        internal static RocolaOsClimaTipo TipoDe(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant().Replace(' ', '_'))
            {
                case "despejado": return RocolaOsClimaTipo.Despejado;
                case "poco": case "poco_nublado": case "pocas_nubes": return RocolaOsClimaTipo.PocoNublado;
                case "nublado": return RocolaOsClimaTipo.Nublado;
                case "neblina": case "niebla": return RocolaOsClimaTipo.Neblina;
                case "llovizna": return RocolaOsClimaTipo.Llovizna;
                case "lluvia": return RocolaOsClimaTipo.Lluvia;
                case "aguacero": case "fuerte": return RocolaOsClimaTipo.Aguacero;
                case "tormenta": return RocolaOsClimaTipo.Tormenta;
                case "nieve": return RocolaOsClimaTipo.Nieve;
                default: return RocolaOsClimaTipo.SinSaber;
            }
        }
        // UN CLIMA FORZADO: «tipo» o «tipo,nubes(%),lluvia(mm/h),viento(km/h),direccion(grados),temperatura(C)»; null si no vale
        internal static RocolaOsClima Forzar(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            string[] p = s.Split(',');
            RocolaOsClimaTipo t = TipoDe(p[0]);
            // (la 59) unas muestras que los nueve tipos no dicen: cuantas nubes y de cuales
            string numeros = null; float suyas = 0f;
            switch (p[0].Trim().ToLowerInvariant())
            {
                case "pocas": t = RocolaOsClimaTipo.PocoNublado; suyas = 0.2f; numeros = "bajas=0.18;medias=0;altas=0.15;espesor=0;total=0.22"; break;
                case "medio": t = RocolaOsClimaTipo.PocoNublado; suyas = 0.55f; numeros = "bajas=0.5;medias=0.1;altas=0.2;espesor=0.12;total=0.55"; break;
                case "claro": t = RocolaOsClimaTipo.Nublado; suyas = 0.9f; numeros = "bajas=0.05;medias=0.35;altas=0.95;espesor=0.1;total=0.9"; break;
                case "oscuro": t = RocolaOsClimaTipo.Nublado; suyas = 1f; numeros = "bajas=0.95;medias=0.75;altas=0.3;espesor=0.75;desarrollo=0.2;total=1"; break;
            }
            if (t == RocolaOsClimaTipo.SinSaber) return null;
            float nubes = numeros != null ? suyas : NubesDe(t), lluvia = LluviaDe(t), viento = 12f, dir = 270f, temp = 18f;
            float v;
            if (p.Length > 1 && Num(p[1], out v)) nubes = v / 100f;
            if (p.Length > 2 && Num(p[2], out v)) lluvia = v;
            if (p.Length > 3 && Num(p[3], out v)) viento = v;
            if (p.Length > 4 && Num(p[4], out v)) dir = v;
            if (p.Length > 5 && Num(p[5], out v)) temp = v;
            RocolaOsClima c = new RocolaOsClima(t, -1, nubes, lluvia, viento, dir, temp, t == RocolaOsClimaTipo.Neblina ? 800f : float.NaN, true, DateTime.UtcNow, true);
            if (numeros != null) c.Muestra = RocolaOsCieloMuestra.Encima(RocolaOsCieloMuestra.De(c), numeros);
            return c;
        }
        private static bool Num(string s, out float v) { return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v); }
        private static float NubesDe(RocolaOsClimaTipo t)
        {
            switch (t)
            {
                case RocolaOsClimaTipo.Despejado: return 0.05f; case RocolaOsClimaTipo.PocoNublado: return 0.4f; case RocolaOsClimaTipo.Neblina: return 0.6f;
                case RocolaOsClimaTipo.Llovizna: return 0.85f; case RocolaOsClimaTipo.Nieve: return 0.9f; case RocolaOsClimaTipo.Nublado: case RocolaOsClimaTipo.Lluvia: return 0.95f;
                default: return 1f;
            }
        }
        private static float LluviaDe(RocolaOsClimaTipo t)
        {
            switch (t)
            {
                case RocolaOsClimaTipo.Llovizna: return 0.3f; case RocolaOsClimaTipo.Lluvia: return 2f; case RocolaOsClimaTipo.Aguacero: return 8f;
                case RocolaOsClimaTipo.Tormenta: return 10f; case RocolaOsClimaTipo.Nieve: return 1f; default: return 0f;
            }
        }

        // ---------- rocola_clima.txt: «clave=valor» por renglon ----------
        internal string Texto(double lat, double lon)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# el ultimo clima de afuera (Open-Meteo o el METAR de un aeropuerto cercano); lo escribe rocola-xp y vale 3 horas\n");
            sb.Append("medida=").Append(Medida.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("codigo=").Append(Codigo.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("nubes=").Append(((int)Math.Round(Nubes * 100)).ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("lluvia=").Append(F(Lluvia)).Append('\n');
            sb.Append("viento=").Append(F(Viento)).Append('\n');
            sb.Append("direccion=").Append(F(Direccion)).Append('\n');
            sb.Append("temperatura=").Append(F(Temperatura)).Append('\n');
            sb.Append("visibilidad=").Append(F(Visibilidad)).Append('\n');
            sb.Append("de_dia=").Append(DeDia ? "1" : "0").Append('\n');
            if (Fuente.Length > 0) sb.Append("fuente=").Append(Fuente).Append("\nestacion=").Append(Estacion).Append("\nkm=").Append(F(Km)).Append('\n');
            sb.Append("lat=").Append(lat.ToString("0.00", CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("lon=").Append(lon.ToString("0.00", CultureInfo.InvariantCulture)).Append('\n');
            if (Obs != null) sb.Append(Obs.Texto());
            if (Serie != null) Serie.Escribe(sb, Medida);
            return sb.ToString();
        }
        private static string F(float v) { return float.IsNaN(v) ? "NaN" : v.ToString("0.##", CultureInfo.InvariantCulture); }
        // el texto de rocola_clima.txt (lo de antes de ahora); null si no vale
        internal static RocolaOsClima DeTexto(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return null;
            DateTime medida = DateTime.MinValue; int codigo = -1; float nubes = float.NaN, lluvia = 0, viento = 0, dir = 0, temp = float.NaN, vis = float.NaN, km = 0; bool dia = true; string fuente = "", est = "";
            foreach (string r in texto.Split('\n'))
            {
                string l = r.Trim(); int i = l.IndexOf('=');
                if (l.Length == 0 || l[0] == '#' || i <= 0) continue;
                string k = l.Substring(0, i), v = l.Substring(i + 1).Trim(); float f;
                switch (k)
                {
                    case "medida": if (!DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out medida)) medida = DateTime.MinValue; break;
                    case "codigo": { int c; codigo = int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out c) ? c : -1; } break;   // (si no se lee, el archivo no vale: nada de «0 = despejado»)
                    case "nubes": if (Num(v, out f)) nubes = f / 100f; break;
                    case "lluvia": if (Num(v, out f)) lluvia = f; break;
                    case "viento": if (Num(v, out f)) viento = f; break;
                    case "direccion": if (Num(v, out f)) dir = f; break;
                    case "temperatura": if (Num(v, out f)) temp = f; break;
                    case "visibilidad": if (Num(v, out f)) vis = f; break;
                    case "de_dia": dia = v != "0"; break;
                    case "fuente": fuente = v == "metar" ? "metar" : ""; break;
                    case "estacion": est = v.Length <= 8 ? v : ""; break;
                    case "km": if (Num(v, out f)) km = f; break;
                }
            }
            if (medida == DateTime.MinValue || codigo < 0 || float.IsNaN(nubes)) return null;
            return new RocolaOsClima(DeCodigo(codigo, nubes), codigo, nubes, lluvia, viento, dir, temp, vis, dia, DateTime.SpecifyKind(medida, DateTimeKind.Utc), false, fuente, est, km)
                { Serie = RocolaOsCieloSerie.DeTexto(texto), Obs = RocolaOsCieloObs.DeTexto(texto) };
        }
        // LA RESPUESTA DE OPEN-METEO (/v1/forecast?...&current=...); null si no trae lo necesario
        internal static RocolaOsClima DeOpenMeteo(JsonElement raiz, DateTime utcAhora)
        {
            JsonElement cur;
            if (raiz.ValueKind != JsonValueKind.Object || !raiz.TryGetProperty("current", out cur) || cur.ValueKind != JsonValueKind.Object) return null;
            double codigo = Leer(cur, "weather_code", double.NaN);
            if (double.IsNaN(codigo)) return null;
            float nubes = (float)(Leer(cur, "cloud_cover", 0) / 100.0);
            double lluvia = Math.Max(Leer(cur, "precipitation", 0), Leer(cur, "rain", 0) + Leer(cur, "showers", 0)) + Leer(cur, "snowfall", 0);
            return new RocolaOsClima(DeCodigo((int)codigo, nubes), (int)codigo, nubes, (float)lluvia, (float)Leer(cur, "wind_speed_10m", 0), (float)Leer(cur, "wind_direction_10m", 0),
                (float)Leer(cur, "temperature_2m", double.NaN), (float)Leer(cur, "visibility", double.NaN), Leer(cur, "is_day", 1) != 0, utcAhora, false)
                { Serie = RocolaOsCieloSerie.DeJson(raiz, utcAhora) };
        }
        internal static double Leer(JsonElement e, string nombre, double siNo)
        {
            JsonElement v; double d;
            if (!e.TryGetProperty(nombre, out v)) return siNo;
            if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out d) && double.IsFinite(d)) return d;
            if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out d) && double.IsFinite(d)) return d;   // (get.geojs.io: entre comillas)
            return siNo;
        }
    }

    // EL LUGAR POR INTERNET (inmutable)
    internal sealed class RocolaOsLugar
    {
        internal readonly double Lat, Lon; internal readonly string Ciudad; internal readonly DateTime Cuando;   // (UTC)
        internal RocolaOsLugar(double lat, double lon, string ciudad, DateTime cuando) { Lat = lat; Lon = lon; Ciudad = ciudad ?? ""; Cuando = cuando; }
        internal bool Viejo(DateTime utcAhora) { double d = (utcAhora - Cuando).TotalDays; return d >= 7 || d < -1; }   // (la 65, D-5: guardado con la hora adelantada, su fecha es del futuro: no valia una semana, valia hasta que llegara ese dia)
        internal string Texto()
        {
            return "# el lugar del bar por internet (una vez por semana); lo escribe rocola-xp\nlat=" + Lat.ToString("0.0000", CultureInfo.InvariantCulture)
                + "\nlon=" + Lon.ToString("0.0000", CultureInfo.InvariantCulture) + "\nciudad=" + Ciudad.Replace('\n', ' ').Replace('\r', ' ')
                + "\nfecha=" + Cuando.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture) + "\n";
        }
        internal static RocolaOsLugar DeTexto(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return null;
            double lat = double.NaN, lon = double.NaN; string ciudad = ""; DateTime cuando = DateTime.MinValue;
            foreach (string r in texto.Split('\n'))
            {
                string l = r.Trim(); int i = l.IndexOf('=');
                if (l.Length == 0 || l[0] == '#' || i <= 0) continue;
                string k = l.Substring(0, i), v = l.Substring(i + 1).Trim();
                double d;   // (TryParse que falla deja 0 en el out: un lat=0 valido no sale de ahi; si no se lee, NaN y el archivo no vale)
                if (k == "lat") lat = double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : double.NaN;
                else if (k == "lon") lon = double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : double.NaN;
                else if (k == "ciudad") ciudad = v;
                else if (k == "fecha") DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out cuando);
            }
            if (!Vale(lat, lon)) return null;
            return new RocolaOsLugar(lat, lon, ciudad, DateTime.SpecifyKind(cuando, DateTimeKind.Utc));
        }
        internal static bool Vale(double lat, double lon) { return !double.IsNaN(lat) && !double.IsNaN(lon) && Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180 && !(lat == 0 && lon == 0); }
        // (la 59, ERRORES-59 punto 31) EL LUGAR GENERICO DE MEXICO: muchos servicios de internet dan, para CUALQUIER conexion de Mexico, el centro de la Ciudad de Mexico
        // (19.43, -99.13: ipapi.co 19.4285, -99.1277; ipwho.is 19.4326, -99.1332). En el bar (en Tonala) la bitacora decia cada arranque «Mexico City (por internet) (19.43, -99.13)»:
        // el sol y el clima eran los de la Ciudad de Mexico. Con ese lugar solo se AVISA «lugar aproximado» (en la bitacora y en Ctrl+F3 -> Cielo); la ciudad no se cambia sola
        // (si el bar si estuviera en el centro de la Ciudad de Mexico, el aviso sobra pero no hace dano).
        internal bool Aproximado { get { return EsGenericoDeMexico(Lat, Lon); } }
        internal static bool EsGenericoDeMexico(double lat, double lon) { return Math.Abs(lat - 19.43) <= 0.03 && Math.Abs(lon + 99.13) <= 0.03; }
        internal const string AvisoAproximado = "lugar aproximado: es el que da internet para cualquier conexion de Mexico (el centro de la Ciudad de Mexico); si el bar esta en otra ciudad, eligela o pon sus coordenadas en Ctrl+F3 -> Cielo";
        // la respuesta de ipapi.co, ipwho.is o get.geojs.io (latitude/longitude, como numero o texto; city)
        internal static RocolaOsLugar DeJson(JsonElement r, DateTime utcAhora)
        {
            if (r.ValueKind != JsonValueKind.Object) return null;
            double la = RocolaOsClima.Leer(r, "latitude", double.NaN), lo = RocolaOsClima.Leer(r, "longitude", double.NaN);
            if (!Vale(la, lo)) return null;
            JsonElement c; string ciudad = r.TryGetProperty("city", out c) && c.ValueKind == JsonValueKind.String ? c.GetString() : "";
            return new RocolaOsLugar(la, lo, ciudad, utcAhora);
        }
    }

    // EL HILO DEL CIELO
    internal static partial class RocolaOsCielo
    {
        internal const string ArchivoClima = "rocola_clima.txt", ArchivoLugar = "rocola_clima_lugar.txt", ArchivoFechas = "rocola_fechas.txt";
        internal const int ClimaCadaMin = 15;
        private static RocolaOsClima climaGuardado;          // el ultimo de Open-Meteo (o el de rocola_clima.txt): lo lee el latido
        private static RocolaOsClima climaForzado;           // ROCOLA_CLIMA
        private static RocolaOsCieloMuestra muestraApuntada;  // lo ultimo que dijo la bitacora (hilo del cielo)
        private static RocolaOsLugar lugar;                  // el lugar por internet
        private static RocolaOsFechasArchivo fechas = RocolaOsFechasArchivo.Vacio;
        private static volatile string climaFallo = "";      // lo ultimo que fallo al pedir el clima (sin secretos: no hay)
        private static long climaPedidos, climaBien, lugarPedidos;
        private static volatile bool paraHilo;
        private static Thread hilo;
        internal static RocolaOsClima ClimaGuardado { get { return Volatile.Read(ref climaGuardado); } }
        internal static RocolaOsLugar Lugar { get { return Volatile.Read(ref lugar); } }
        // (la 59, ERRORES-59 punto 31) solo para --prueba-unica: pone otro lugar de internet (el generico de Mexico) y devuelve el de antes, para mirar el aviso de Ctrl+F3 -> Cielo
        internal static RocolaOsLugar CambiaLugarParaPrueba(RocolaOsLugar g) { RocolaOsLugar antes = Lugar; Volatile.Write(ref lugar, g); return antes; }
        internal static RocolaOsFechasArchivo Fechas { get { return Volatile.Read(ref fechas); } }

        // ROCOLA_CIUDAD=«lat,lon» (pruebas): el lugar sin red; null sin la variable o si no vale
        private static bool ciudadLeida; private static RocolaOsLugar ciudadForzada;
        internal static RocolaOsLugar CiudadForzada
        {
            get
            {
                if (ciudadLeida) return ciudadForzada;
                string v = Environment.GetEnvironmentVariable("ROCOLA_CIUDAD");
                if (!string.IsNullOrEmpty(v))
                {
                    string[] p = v.Split(','); double la, lo;
                    if (p.Length >= 2 && double.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out la)
                        && double.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lo) && RocolaOsLugar.Vale(la, lo))
                        ciudadForzada = new RocolaOsLugar(la, lo, p.Length >= 3 ? p[2].Trim() : "ROCOLA_CIUDAD", DateTime.UtcNow);
                }
                ciudadLeida = true;
                return ciudadForzada;
            }
        }

        // ARRANCA EL HILO (desde Arranca, en la pantalla): lee lo guardado y se pone a pedir. Una vez.
        private static void ArrancaHilo()
        {
            if (hilo != null) return;
            climaForzado = RocolaOsClima.Forzar(Environment.GetEnvironmentVariable("ROCOLA_CLIMA"));
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROCOLA_CLIMA")) && climaForzado == null)
                RocolaOs.Apunta("cielo", "ROCOLA_CLIMA no vale («" + Environment.GetEnvironmentVariable("ROCOLA_CLIMA") + "»): se usa el clima de afuera");
            hilo = RocolaOs.Hilo("cielo", Bucle);
        }
        // (30-11-2026, rendimiento) el hilo espera en un evento que ParaHilo senala (antes Sleep(100): 10 despertares por segundo para siempre); la misma
        // cuenta de antes: el clima y el lugar cada 10 s, rocola_fechas.txt cada 2 s (al arrancar, cada 0,5 s)
        private static readonly ManualResetEventSlim paraEvento = new ManualResetEventSlim(false);
        internal static void ParaHilo() { paraHilo = true; paraEvento.Set(); }

        private static void Bucle()
        {
            LeeGuardados();
            int espera = Environment.GetEnvironmentVariable("ROCOLA_CLIMA_YA") != null ? 0 : 20;   // que arranque primero lo demas
            for (int s = 0; s < espera * 2 && !paraHilo; s++) { paraEvento.Wait(500); RevisaFechas(); }
            long proximoClima = 0, ultimoLugar = -3600000;   // (la 65, D-5) por el reloj que no se corrige: si la hora estaba adelantada y se arreglaba sola, no se pedia el clima hasta alcanzarla
            double laAntes = double.NaN, loAntes = double.NaN; long relojAntes = long.MinValue;
            while (!paraHilo)
            {
                try
                {
                    RevisaFechas();
                    DateTime ahora = DateTime.UtcNow;
                    // (la 65) la hora salto mas de una hora (la rocola prendio sin hora y se acaba de poner): lo que fallo antes se vuelve a pedir ya, como antes de contar por
                    // el reloj que no se corrige; si no, el lugar que no se pudo pedir con la hora de 2000 esperaba una hora entera, y sin el lugar no hay clima
                    long corre = ahora.Ticks / TimeSpan.TicksPerMillisecond - Environment.TickCount64;
                    if (relojAntes != long.MinValue && Math.Abs(corre - relojAntes) > 3600000) { ultimoLugar = -3600000; proximoClima = 0; }
                    relojAntes = corre;
                    bool cielo = FuncionVa("cielo"), clima = FuncionVa("clima");
                    // el lugar: solo si alguna idea lo usa (el sol y la luna de DN1-DN6, el filo de luz VI5, el clima), con ciudad_bar=0 y sin
                    // ROCOLA_CIUDAD; una vez por semana, como mucho un intento por hora
                    if ((clima || (cielo && UsaElSol())) && CiudadElegida == 0 && CiudadForzada == null && !CoordenadasDelBar(out _, out _) && (Lugar == null || Lugar.Viejo(ahora)) && Environment.TickCount64 - ultimoLugar >= 3600000)
                    {
                        ultimoLugar = Environment.TickCount64;
                        BuscaLugar();
                    }
                    double la, lo; string n; LugarDelBar(out la, out lo, out n);
                    bool movido = !double.IsNaN(laAntes) && (Math.Abs(la - laAntes) > 0.01 || Math.Abs(lo - loAntes) > 0.01);
                    if (clima && climaForzado == null && LugarSabido && (Environment.TickCount64 >= proximoClima || movido))   // (sin saber el lugar no se pide el clima de la Ciudad de Mexico)
                    {
                        if (movido) { climaOm = null; Volatile.Write(ref climaGuardado, null); }   // (30-11-2026, revision) el clima de la ciudad anterior ya no se ensena
                        bool ok = PideClima(la, lo);
                        proximoClima = Environment.TickCount64 + (long)((ok ? ClimaCadaMin : (ClimaGuardado == null ? 2 : 5)) * 60000);
                    }
                    laAntes = la; loAntes = lo;
                }
                catch (Exception ex) { RocolaOs.Falla("cielo", "hilo del clima", ex); }
                for (int s = 0; s < 5 && !paraHilo; s++) { paraEvento.Wait(2000); if (!paraHilo) RevisaFechas(); }
            }
        }
        // si una funcion del cielo va (desde el hilo: Encendida no lee nada despues de la primera vez)
        private static bool FuncionVa(string funcion) { return RocolaOs.Encendida(funcion); }
        // si alguna idea encendida necesita saber donde esta el bar por el sol o la luna: DN1-DN6 (la fase de la luna de DN3 A no; su camino, DN3 B,
        // si) y VI5 (el filo de luz sigue al cielo)
        private static bool UsaElSol()
        {
            if (FuncionVa(RocolaOsCielo.Funcion))
                foreach (string c in new[] { "cielo_sol", "sol", "luna_camino", "estrellas_anochecer", "horizonte_hora", "nubes" })
                    if (RocolaOs.AjusteSiNo(c)) return true;
            return FuncionVa(RocolaOsCielo.FuncionVidrio) && RocolaOs.AjusteSiNo("vidrio_luz");
        }

        private static void LeeGuardados()
        {
            LeeEstacionGuardada();
            try
            {
                string[] l = Form1.RocolaOsLeeLineas(RocolaOs.Datos(ArchivoLugar));
                RocolaOsLugar g = l != null ? RocolaOsLugar.DeTexto(string.Join("\n", l)) : null;
                if (g != null) { Volatile.Write(ref lugar, g); RocolaOs.Apunta("cielo", "el lugar guardado: " + Describe(g)); }
            }
            catch (Exception ex) { RocolaOs.Falla("cielo", "leer " + ArchivoLugar, ex); }
            try
            {
                string[] l = Form1.RocolaOsLeeLineas(RocolaOs.Datos(ArchivoClima));
                RocolaOsClima c = l != null ? RocolaOsClima.DeTexto(string.Join("\n", l)) : null;
                if (c != null)
                {
                    bool vale = c.Vigente(DateTime.UtcNow);
                    // (30-11-2026, revision) el guardado de otro lugar (lat/lon a mas de 0,05 grados) no vale
                    if (vale && LugarSabido)
                    {
                        double gla = double.NaN, glo = double.NaN, ala, alo; string an;
                        foreach (string r in l)
                        {
                            string t = r.Trim(); double v;
                            if (t.StartsWith("lat=", StringComparison.Ordinal) && double.TryParse(t.Substring(4), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) gla = v;
                            else if (t.StartsWith("lon=", StringComparison.Ordinal) && double.TryParse(t.Substring(4), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) glo = v;
                        }
                        LugarDelBar(out ala, out alo, out an);
                        if (!double.IsNaN(gla) && !double.IsNaN(glo) && (Math.Abs(gla - ala) > 0.05 || Math.Abs(glo - alo) > 0.05)) vale = false;
                    }
                    if (vale && LugarSabido) { string an2; LugarDelBar(out c.La, out c.Lo, out an2); }
                    if (vale) Volatile.Write(ref climaGuardado, c);
                    RocolaOs.Apunta("cielo", "el clima guardado: " + c.Nombre + " de " + c.Medida.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC ("
                        + (vale ? "vale" : "ya es viejo: no se usa") + ")");
                }
            }
            catch (Exception ex) { RocolaOs.Falla("cielo", "leer " + ArchivoClima, ex); }
        }
        // (la 59, punto 31) con el lugar generico de Mexico la bitacora dice tambien que es aproximado (al leer el guardado, al pedirlo por internet y si no se supo y vale el ultimo)
        private static string Describe(RocolaOsLugar g) { return (g.Ciudad.Length > 0 ? g.Ciudad + " " : "") + "(" + g.Lat.ToString("0.00", CultureInfo.InvariantCulture) + ", " + g.Lon.ToString("0.00", CultureInfo.InvariantCulture) + ")"
            + (g.Aproximado ? " -- " + RocolaOsLugar.AvisoAproximado : ""); }

        // rocola_fechas.txt: se vuelve a leer si cambio (su fecha o su largo)
        private static DateTime fechasHora = DateTime.MinValue; private static long fechasLargo = -2;
        private static void RevisaFechas()
        {
            try
            {
                string ruta = RocolaOs.Datos(ArchivoFechas);
                FileInfo fi = new FileInfo(ruta);
                DateTime h = fi.Exists ? fi.LastWriteTimeUtc : DateTime.MinValue; long n = fi.Exists ? fi.Length : -1;
                if (h == fechasHora && n == fechasLargo) return;
                RocolaOsFechasArchivo f = fi.Exists ? RocolaOsFechasArchivo.Lee(File.ReadAllText(ruta, Encoding.UTF8)) : RocolaOsFechasArchivo.Vacio;
                fechasHora = h; fechasLargo = n; fechasMalas = 0;   // (la 65, K-6) ya leido: antes se apuntaba sin leer, y con una lectura fallida las fechas del dueno no salian hasta que cambiara el archivo
                Volatile.Write(ref fechas, f);
                if (fi.Exists)
                    RocolaOs.Apunta("cielo", ArchivoFechas + ": " + f.Renglones.Length + " fechas" + (f.Malos.Length > 0 ? "; no valen: " + string.Join(" | ", f.Malos) : ""));
                OtraFoto();
            }
            catch (Exception ex) { if (fechasMalas++ == 0) RocolaOs.Falla("cielo", "leer " + ArchivoFechas + " (se vuelve a intentar)", ex); }
        }
        private static int fechasMalas;

        // ---------- la red ----------
        private static HttpClient http, httpLocal;
        private static HttpClient Http(string url)
        {
            bool local = url.StartsWith("http://127.0.0.1", StringComparison.Ordinal) || url.StartsWith("http://localhost", StringComparison.Ordinal);
            HttpClient c = local ? httpLocal : http;
            if (c != null) return c;
            SocketsHttpHandler h = new SocketsHttpHandler { UseProxy = !local, PooledConnectionLifetime = TimeSpan.FromMinutes(5), ConnectTimeout = TimeSpan.FromSeconds(8), AutomaticDecompression = DecompressionMethods.All };
            c = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 256 * 1024 };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("rocola-xp/1");
            if (local) httpLocal = c; else http = c;
            return c;
        }
        // UN GET: el JSON o null (y por que)
        private static JsonDocument Pide(string url, out string error)
        {
            error = null;
            try
            {
                using (HttpRequestMessage q = new HttpRequestMessage(HttpMethod.Get, url))
                using (HttpResponseMessage r = Http(url).Send(q))
                {
                    if ((int)r.StatusCode != 200) { error = "contesto " + ((int)r.StatusCode).ToString(CultureInfo.InvariantCulture); return null; }
                    using (Stream s = r.Content.ReadAsStream()) return JsonDocument.Parse(s);
                }
            }
            catch (Exception ex) { error = "sin red o respuesta rara (" + ex.GetType().Name + ")"; return null; }
        }
        private static void BuscaLugar()
        {
            string propia = Environment.GetEnvironmentVariable("ROCOLA_LUGAR_API");
            string[] apis = !string.IsNullOrEmpty(propia) ? new[] { propia } : new[] { "https://ipapi.co/json/", "https://ipwho.is/", "https://get.geojs.io/v1/ip/geo.json" };
            string errores = "";
            foreach (string api in apis)
            {
                Interlocked.Increment(ref lugarPedidos);
                string e;
                using (JsonDocument d = Pide(api, out e))
                {
                    RocolaOsLugar g = d != null ? RocolaOsLugar.DeJson(d.RootElement, DateTime.UtcNow) : null;
                    if (g == null) { errores += (errores.Length > 0 ? "; " : "") + Host(api) + ": " + (e ?? "sin lugar en la respuesta"); continue; }
                    Volatile.Write(ref lugar, g);
                    try { Form1.RocolaOsEscribeSeguro(RocolaOs.Datos(ArchivoLugar), g.Texto()); } catch (Exception ex) { RocolaOs.Falla("cielo", "guardar " + ArchivoLugar, ex); }
                    RocolaOs.Apunta("cielo", "el lugar por internet (" + Host(api) + "): " + Describe(g));
                    OtraFoto();
                    return;
                }
            }
            RocolaOs.Apunta("cielo", "no se supo el lugar por internet (" + errores + "); vale " + (Lugar != null ? "el ultimo, " + Describe(Lugar) : "la Ciudad de Mexico"));
        }
        private static string Host(string url) { try { return new Uri(url).Host; } catch { return url; } }
        // EL CLIMA DE AHORA (cada 15 min): Open-Meteo (el pronostico del modelo para las coordenadas) y, si hay una estacion cerca, su METAR (lo observado).
        // Con un METAR de menos de 90 min manda el METAR; Open-Meteo rellena lo que no trae y es el clima si no hay METAR. false si no hay nada nuevo.
        private static bool PideClima(double la, double lo)
        {
            RocolaOsClima om = PideOpenMeteo(la, lo);
            if (om != null) climaOm = om;
            float km; RocolaOsMetarObs ob = null;
            try { ob = PideMetar(la, lo, out km); } catch (Exception ex) { RocolaOs.Falla("cielo", "METAR", ex); km = 0; }
            DateTime ahora = DateTime.UtcNow;
            RocolaOsClima c = ob != null && ob.Fresco(ahora) ? ob.AClima(climaOm, ahora, km) : Retiene(ClimaGuardado, om, la, lo, ahora);
            if (c == null) return false;
            Interlocked.Increment(ref climaBien);
            RocolaOsClima antes = ClimaGuardado;
            if (c.Obs != null) c.Obs.Enlaza(antes != null ? antes.Obs : null, RocolaOsCieloSerie.Unix(ahora));
            c.La = la; c.Lo = lo;
            Volatile.Write(ref climaGuardado, c);
            try { Form1.RocolaOsEscribeSeguro(RocolaOs.Datos(ArchivoClima), c.Texto(la, lo)); } catch (Exception ex) { RocolaOs.Falla("cielo", "guardar " + ArchivoClima, ex); }
            // el renglon de la bitacora: cuando cambia de verdad (no cada 15 minutos), con las capas, el espesor, la bruma, las rafagas y de donde salio
            RocolaOsCieloMuestra m = RocolaOsCieloMuestra.De(c, ahora);
            if (antes == null || antes.Tipo != c.Tipo || antes.Fuente != c.Fuente || antes.Estacion != c.Estacion || RocolaOsCieloDatos.Cambio(muestraApuntada, m))
            {
                muestraApuntada = m;
                RocolaOs.Apunta("cielo", "el clima de afuera: " + c.Nombre + " (codigo " + c.Codigo + ", nubes " + (int)Math.Round(c.Nubes * 100) + " %, "
                    + c.Temperatura.ToString("0", CultureInfo.InvariantCulture) + " C; " + (c.Fuente == "metar" ? "observado en " + c.Estacion + " a " + c.Km.ToString("0.#", CultureInfo.InvariantCulture) + " km"
                    + (ob != null && ob.Tiempo.Length > 0 ? ", «" + ob.Tiempo + "»" : "") + (c.Serie != null ? " y pronostico" : "") : "pronostico de Open-Meteo") + "); " + RocolaOsCieloDatos.Describe(m));
            }
            OtraFoto();
            return true;
        }
        // (la 59) SI ESTA VEZ NO HUBO METAR (503, sin red), lo observado que aun vale y es del mismo lugar se queda, con el pronostico nuevo
        internal static RocolaOsClima Retiene(RocolaOsClima antes, RocolaOsClima om, double la, double lo, DateTime ahora)
        {
            if (om == null || antes == null || antes.Forzado || antes.Obs == null || antes.Fuente != "metar" || !RocolaOsCieloReal.Pedida) return om;
            double min = (ahora - antes.Medida).TotalMinutes;
            if (min < -10 || min > RocolaOsMetar.RealMin || !(Math.Abs(antes.La - la) <= 0.05 && Math.Abs(antes.Lo - lo) <= 0.05)) return om;
            return new RocolaOsClima(antes.Tipo, antes.Codigo, antes.Nubes, antes.Lluvia, antes.Viento, antes.Direccion, om.Temperatura, antes.Visibilidad, om.DeDia, antes.Medida, false, "metar", antes.Estacion, antes.Km)
                { Obs = antes.Obs, Serie = om.Serie ?? antes.Serie, La = antes.La, Lo = antes.Lo };
        }
        private static string Cuatro(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }
        private static RocolaOsClima PideOpenMeteo(double la, double lo)
        {
            string b = Environment.GetEnvironmentVariable("ROCOLA_CLIMA_API");
            string baseUrl = string.IsNullOrEmpty(b) ? "https://api.open-meteo.com" : b.TrimEnd('/');
            // (las coordenadas con hasta 4 decimales, unos 11 m: la rejilla del modelo es de 9 a 25 km, pero Open-Meteo ajusta la temperatura a la altura del punto)
            string url = baseUrl + "/v1/forecast?latitude=" + Cuatro(la) + "&longitude=" + Cuatro(lo)
                + "&current=weather_code,cloud_cover,precipitation,rain,showers,snowfall,wind_speed_10m,wind_direction_10m,temperature_2m,visibility,is_day"
;
            // (la 59, clima_real) en la misma peticion: las capas, las rafagas..., y siete horas de 15 en 15 minutos (con la hora y media de atras, para comparar con lo observado)
            if (RocolaOsCieloReal.Pedida)
                url += ",cloud_cover_low,cloud_cover_mid,cloud_cover_high,wind_gusts_10m,wind_speed_80m,wind_direction_80m,relative_humidity_2m,cape"
                    + "&minutely_15=weather_code,cloud_cover,cloud_cover_low,cloud_cover_mid,cloud_cover_high,precipitation,snowfall,visibility,wind_speed_80m,wind_direction_80m"
                    + ",wind_gusts_10m,relative_humidity_2m,cape,wind_speed_10m&forecast_minutely_15=28&past_minutely_15=6&timeformat=unixtime";
            Interlocked.Increment(ref climaPedidos);
            string e;
            RocolaOsClima c;
            using (JsonDocument d = Pide(url, out e)) c = d != null ? RocolaOsClima.DeOpenMeteo(d.RootElement, DateTime.UtcNow) : null;
            if (c == null)
            {
                string f = e ?? "respuesta sin clima";
                if (f != climaFallo) RocolaOs.Apunta("cielo", "no se pudo pedir el clima: " + f + (ClimaGuardado != null ? " (vale el ultimo hasta las 3 h)" : ""));
                climaFallo = f;
                return null;
            }
            climaFallo = "";
            return c;
        }
    }
}
