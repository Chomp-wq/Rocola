// EL CIELO VIVO DE ROCOLA OS: LAS LUNAS ESPECIALES (1-12-2026; maqueta CIELO_NOCHE/maqueta-nebulosas-y-luna.html, funciones luna(R,p,tipo), brillo() y
// el final de pinta()). Encima de la luna de verdad (luna_real, RocolaOs.CieloLunaReal.cs) y con el cielo vivo:
//   LUNA DE SANGRE y ECLIPSE PARCIAL: los eclipses de verdad (tabla de la NASA, eclipses.tsv embebida: 22 de 2026 a 2040). La sombra de la Tierra es
//     un circulo de 2,6 radios de la luna; su centro pasa a dmin = 3,6 - 2 magnitud del centro de la luna y se mueve en linea recta (de arriba a la
//     izquierda hacia abajo a la derecha). Lo que cae dentro de la sombra se ve cobrizo (la luna se hornea con ese estado, RocolaOsCieloLunaReal.Hornea)
//     y, en los TOTALES, el cielo se tine de rojo (multiplicando, capa TrasFondo) y la luna lleva un resplandor rojo.
//   «TUS FECHAS» con el tipo sangre («DD-MM;sangre;»): esa noche (de las 19:00 a las 6:00 del dia siguiente) la luna es de sangre entera, entrando y
//     saliendo en 10 minutos, este llena o no (es un capricho del dueno).
//   SUPERLUNA: el tamano de la luna sigue su distancia real (serie corta de Meeus), exagerado al doble y acotado de 0,90 a 1,14; casi llena y a menos
//     de 361 000 km, su halo crece.
//   LUNA DORADA: con la luna en su camino real, bajo 12 grados se tine de dorado hasta el horizonte (color de vertice: no se rehornea).
// Claves: lunas_especiales (encendida) y luna_sangre_rojo (0 a 100, 70). Apagada la clave, sin ROCOLA_OS, con cielo=0 o con luna_real=0: la luna es la de
// hoy EXACTA. Para pruebas y capturas ROCOLA_CIELO_LUNA_TIPO=sangre|parcial|super|dorada fuerza ese estado.
// Ganchos: g654 (SitioLuna: el tamano). El resto va por archivos de Rocola OS (la foto del cielo, el horno, los pintores).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace Rocola
{
    // EL ESTADO DE LA LUNA ESPECIAL EN UNA FOTO DEL CIELO (null si nada especial y sin tamano: la foto sin cielo, sin luna_real o con la clave apagada)
    internal sealed class RocolaOsLunaEsp
    {
        internal float Escala = 1f;      // el tamano (1 = el de siempre)
        internal bool Super;             // superluna: casi llena y cerca
        internal bool FaseFija;          // la luna se ve llena (sangre de «Tus fechas» o forzada)
        internal bool Sombra;            // la sombra de la Tierra toca la luna: se hornea con ella
        internal float Cx, Cy;           // el centro de la sombra, en radios de la luna desde su centro (x a la derecha, y hacia abajo), a 1/32
        internal float Cubierta;         // la fraccion del disco dentro de la sombra (0 a 1), a 1/32
        internal float Rojo;             // 0 a 1: cuanto se tine lo demas (solo en los totales): la fraccion cubierta
        internal float Oro;              // 0 a 1: cuanto se dora la luna (solo con la luna en su camino real y baja)
        internal int Llave;              // 0 sin sombra; si no, un numero que cambia cuando la luna horneada tiene que cambiar
        internal string Que = "";        // para la bitacora y las pruebas: «eclipse total», «eclipse parcial», «sangre de Tus fechas», «forzada: sangre»...
    }

    internal static class RocolaOsCieloLunaEsp
    {
        internal const double RadioSombra = 2.62, Toca = 3.62;   // radios de la luna: la sombra y a cuanto toca el borde de la luna
        private const double DiagX = 0.70710678, DiagY = 0.70710678;

        // ---------- la tabla de eclipses (eclipses.tsv, embebida) ----------
        internal sealed class Eclipse { internal DateTime MaxUt; internal bool Total; internal double Mag, ParcialMin, TotalMin; }
        private static Eclipse[] tabla; private static readonly object candado = new object();
        internal static Eclipse[] Tabla
        {
            get
            {
                lock (candado)
                {
                    if (tabla != null) return tabla;
                    List<Eclipse> l = new List<Eclipse>();
                    try
                    {
                        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("eclipses.tsv"))
                        using (StreamReader r = new StreamReader(s))
                            l = Lee(r.ReadToEnd());
                    }
                    catch (Exception ex) { RocolaOs.Apunta("cielo", "las lunas especiales: no se pudo leer la tabla de eclipses (" + ex.Message + ")"); }
                    tabla = l.ToArray();
                    return tabla;
                }
            }
        }
        internal static List<Eclipse> Lee(string texto)
        {
            List<Eclipse> l = new List<Eclipse>();
            foreach (string linea in texto.Replace("\r\n", "\n").Split('\n'))
            {
                string t = linea.Trim();
                if (t.Length == 0 || t[0] == '#') continue;
                string[] p = t.Split('\t');
                if (p.Length < 5) continue;
                DateTime td; double mag, par, tot;
                if (!DateTime.TryParse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out td)) continue;
                if (!double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out mag) || !double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out par)
                    || !double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out tot)) continue;
                l.Add(new Eclipse { MaxUt = DateTime.SpecifyKind(td.AddSeconds(-73), DateTimeKind.Utc), Total = p[1].Trim() == "total", Mag = mag, ParcialMin = par, TotalMin = tot });   // UT = TD - 73 s
            }
            return l;
        }

        // ---------- la cuenta de la sombra ----------
        // la fraccion del disco de la luna (radio 1) que cubre la sombra (radio RadioSombra) a la distancia d de centro a centro
        internal static double Cubre(double d)
        {
            const double r1 = 1.0, r2 = RadioSombra;
            if (d >= r1 + r2) return 0;
            if (d <= r2 - r1) return 1;
            double a1 = Math.Acos(Math.Max(-1, Math.Min(1, (d * d + r1 * r1 - r2 * r2) / (2 * d * r1))));
            double a2 = Math.Acos(Math.Max(-1, Math.Min(1, (d * d + r2 * r2 - r1 * r1) / (2 * d * r2))));
            double k = (-d + r1 + r2) * (d + r1 - r2) * (d - r1 + r2) * (d + r1 + r2);
            double area = r1 * r1 * a1 + r2 * r2 * a2 - 0.5 * Math.Sqrt(Math.Max(0, k));
            return Math.Max(0, Math.Min(1, area / Math.PI));
        }
        // el centro de la sombra para un eclipse en el instante utc: distancia dmin al centro de la luna en el maximo, y en linea recta
        internal static void Sombra(Eclipse e, DateTime utc, out double cx, out double cy, out double d)
        {
            double dmin = Math.Max(0.0, 3.6 - 2.0 * e.Mag);
            double v = Math.Sqrt(Math.Max(0.0, 3.6 * 3.6 - dmin * dmin)) / Math.Max(1.0, e.ParcialMin / 2.0);   // radios por minuto
            double s = v * (utc - e.MaxUt).TotalMinutes;
            cx = DiagX * s + DiagY * dmin; cy = DiagY * s - DiagX * dmin;
            d = Math.Sqrt(dmin * dmin + s * s);
        }
        // el eclipse (de la tabla) que toca la luna en ese instante, o null
        internal static Eclipse EclipseDe(DateTime utc, out double cx, out double cy, out double d)
        {
            cx = cy = 0; d = 99;
            foreach (Eclipse e in Tabla)
            {
                double m = (utc - e.MaxUt).TotalMinutes;
                if (Math.Abs(m) > e.ParcialMin / 2.0 + 15.0) continue;
                Sombra(e, utc, out cx, out cy, out d);
                if (d < Toca + 0.05) return e;
            }
            return null;
        }

        // ---------- la distancia de la luna (km): la serie corta de Meeus (Astronomical Algorithms, cap. 47) ----------
        internal static double DistanciaKm(DateTime utc)
        {
            double T = (utc - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays / 36525.0, g = Math.PI / 180;
            double D = (297.8502042 + 445267.1115168 * T) * g, M = (357.5291092 + 35999.0502909 * T) * g, Mp = (134.9634114 + 477198.8676313 * T) * g, F = (93.2720993 + 483202.0175273 * T) * g;
            double e = 1.0 - 0.002516 * T;
            return 385000.56 - 20905.355 * Math.Cos(Mp) - 3699.111 * Math.Cos(2 * D - Mp) - 2955.968 * Math.Cos(2 * D) - 569.925 * Math.Cos(2 * Mp)
                + 48.888 * e * Math.Cos(M) - 3.149 * Math.Cos(2 * F) + 246.158 * Math.Cos(2 * D - 2 * Mp) - 152.138 * e * Math.Cos(2 * D - M - Mp)
                - 170.733 * Math.Cos(2 * D + Mp) - 204.586 * e * Math.Cos(2 * D - M) - 129.620 * e * Math.Cos(Mp - M) + 108.743 * Math.Cos(D) + 104.755 * e * Math.Cos(M + Mp);
        }
        // el tamano: el doble de lo que cambia la distancia, de 0,90 a 1,14
        internal static float EscalaDe(double km)
        {
            double s = 1.0 + 2.0 * (384400.0 / km - 1.0);
            return (float)Math.Max(0.90, Math.Min(1.14, s));
        }
        // lo dorada: 0 sobre 12 grados, 1 en el horizonte (o debajo), con smoothstep
        internal static float OroDe(double alturaGrados)
        {
            double t = (alturaGrados - 0.0) / 12.0; if (!(t > 0)) return 1f; if (t >= 1) return 0f;
            return 1f - (float)(t * t * (3 - 2 * t));
        }

        // ---------- los tipos de «Tus fechas» (sangre) ----------
        // (la ramp 0 a 1 de la noche de sangre de ese dia: 10 minutos al empezar a las 19:00 y 10 al acabar a las 6:00; 0 fuera de la noche)
        internal static double RampaSangre(DateTime local, RocolaOsFechasArchivo archivo)
        {
            if (archivo == null) return 0;
            double mejor = 0;
            foreach (RocolaOsFechasArchivo.Renglon r in archivo.Renglones)
            {
                if (r.Tipo != "sangre") continue;
                for (int atras = 0; atras <= 1; atras++)
                {
                    DateTime dia = local.Date.AddDays(-atras);
                    bool es = r.Dia == dia.Day && r.Mes == dia.Month || (r.Dia == 29 && r.Mes == 2 && dia.Month == 2 && dia.Day == 28 && !DateTime.IsLeapYear(dia.Year));
                    if (!es) continue;
                    DateTime ini = dia.AddHours(19), fin = dia.AddDays(1).AddHours(6);
                    if (local < ini || local > fin) continue;
                    double a = Math.Min((local - ini).TotalMinutes / 10.0, (fin - local).TotalMinutes / 10.0);
                    mejor = Math.Max(mejor, Math.Max(0, Math.Min(1, a)));
                }
            }
            return mejor;
        }

        // ---------- lo forzado para pruebas y capturas ----------
        private static bool tipoLeido; private static string tipoForzado = "";
        internal static string TipoForzado
        {
            get
            {
                if (!tipoLeido) { tipoLeido = true; string v = Environment.GetEnvironmentVariable("ROCOLA_CIELO_LUNA_TIPO"); tipoForzado = (v ?? "").Trim().ToLowerInvariant(); }
                return tipoForzado;
            }
        }

        private static float Cuarto(double v) { return (float)(Math.Round(v * 32.0) / 32.0); }
        private static int Llave(float cx, float cy, float w) { unchecked { return ((int)Math.Round(cx * 32) * 73856093 ^ (int)Math.Round(cy * 32) * 19349663 ^ (int)Math.Round(w * 32) * 83492791) | 1; } }

        // EL ESTADO DE ESTA FOTO (HazFoto lo llama con la hora del cielo). null con la clave apagada, sin cielo vivo o sin luna_real.
        internal static RocolaOsLunaEsp Calcula(RocolaOsCieloFoto f)
        {
            if (!f.Cielo || !f.LunaReal || !RocolaOs.AjusteSiNo("lunas_especiales")) return null;
            return Calcula(f.Utc, f.Local, f.LunaFase, f.LunaLuz, f.LunaAlt, f.DN3B, RocolaOsCielo.Fechas, TipoForzado);
        }
        // (la cuenta sin foto: la prueba la llama con lo que quiera)
        internal static RocolaOsLunaEsp Calcula(DateTime utc, DateTime local, double fase, double luz, double alt, bool camino, RocolaOsFechasArchivo fechas, string forzado)
        {
            RocolaOsLunaEsp e = new RocolaOsLunaEsp();
            double km = DistanciaKm(utc);
            e.Escala = EscalaDe(km);
            e.Super = luz > 0.97 && km < 361000.0;
            e.Oro = camino ? OroDe(alt) : 0f;
            double cx = 0, cy = 0, d = 99, rojo = 0;
            bool sombra = false;
            if (forzado == "sangre") { cx = cy = 0; d = 0; rojo = 1; sombra = true; e.FaseFija = true; e.Que = "forzada: sangre"; }
            else if (forzado == "parcial") { cx = -1.75; cy = -1.85; d = Math.Sqrt(cx * cx + cy * cy); sombra = true; e.FaseFija = true; e.Que = "forzada: eclipse parcial"; }
            else if (forzado == "super") { e.Escala = 1.14f; e.Super = true; e.FaseFija = true; e.Que = "forzada: superluna"; }
            else if (forzado == "dorada") { e.Oro = camino ? 1f : 0f; e.Que = "forzada: dorada"; }
            else
            {
                double rampa = RampaSangre(local, fechas);
                if (rampa > 0)
                {
                    double q = rampa * rampa * (3 - 2 * rampa);
                    d = 3.6 * (1.0 - q); cx = -DiagX * d; cy = -DiagY * d;   // entra por arriba a la izquierda y se centra
                    sombra = true; e.FaseFija = true; e.Que = "sangre de Tus fechas";
                    rojo = 1;   // (se multiplica por la fraccion cubierta mas abajo)
                }
                else
                {
                    Eclipse ec = EclipseDe(utc, out cx, out cy, out d);
                    if (ec != null) { sombra = true; rojo = ec.Total ? 1 : 0; e.Que = ec.Total ? "eclipse total" : "eclipse parcial"; }
                }
            }
            if (e.Que.Length == 0 && e.Super) e.Que = "superluna";
            if (sombra)
            {
                double cub = Cubre(d);
                e.Sombra = cub > 0 || d < 3.74;
                e.Cx = Cuarto(cx); e.Cy = Cuarto(cy); e.Cubierta = Cuarto(cub);
                e.Rojo = (float)(rojo * cub);
                e.Llave = e.Sombra ? Llave(e.Cx, e.Cy, e.Cubierta) : 0;
            }
            return e;
        }

        // ---------- lo que lee el resto del cielo ----------
        // el factor (0 a 1) del rojo de ESTE cuadro: q * fraccion cubierta (solo totales) * la noche, y con la luna en su camino real, que este sobre el horizonte
        internal static float RojoObjetivo(RocolaOsCieloFoto f)
        {
            if (f == null || f.Esp == null || f.Esp.Rojo <= 0f) return 0f;
            int pct = RocolaOs.AjusteEntero("luna_sangre_rojo"); if (pct < 0) pct = 0; if (pct > 100) pct = 100;
            float k = RocolaOsCielo.NocheCuadro;
            if (f.DN3B) k *= RocolaOsCieloAstros.Paso(f.LunaAlt, -2.0, 4.0);
            return pct / 100f * f.Esp.Rojo * k;
        }
    }
}
