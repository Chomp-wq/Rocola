// VIGILAR LA TEMPERATURA (la 55, B24, 15-12-2026). Una funcion de Rocola OS, «temperatura» (encendida de fabrica con ROCOLA_OS=1;
// «temperatura=0» en rocola_os.txt la apaga). No cambia nada de lo que se ve ni de lo que se oye: solo escribe la bitacora, el diario de la noche,
// rocola-vivo.txt y, si la computadora se calienta de verdad, un aviso en rojo en el telefono.
//
// POR QUE: la computadora del bar (AMD A4-6300) vive en un mueble cerrado; con el ventilador lleno de polvo el procesador se calienta, baja su reloj
// solo (cortes del sonido, la pantalla a tirones) y al final se apaga de golpe. Nadie lo ve hasta que pasa.
//
// QUE LEE: los sensores del nucleo en /sys/class/hwmon/hwmonN/ cuyo «name» es «k10temp» (el procesador; el lanzador carga el modulo si no esta)
// o «radeon» (la tarjeta de video del mismo chip). De cada uno, temp1_input (milesimas de grado) y su limite: temp1_crit, o si no hay, temp1_max.
// El umbral es ese limite MENOS 5 °C; un sensor sin limite no avisa (solo la bitacora y el diario). Se lee cada 30 s desde el latido de Rocola OS
// (el hilo de la pantalla; sin hilos nuevos): dos archivos chiquitos. Los sensores se buscan al arrancar y, si no hay ninguno, otra vez cada 10 min.
// OJO: en esta familia de AMD (15h) el k10temp da «Tctl», un valor de control que no son grados reales (puede ir varios grados arriba o abajo de la
// temperatura de verdad); el limite que da el nucleo esta en la misma escala, por eso se compara contra el y no contra un numero fijo.
//
// DONDE SE VE: (1) la bitacora: al arrancar, los sensores con su umbral; cada 30 min, lo de ahora y la maxima de la noche; al cambiar la noche (8 de
// la manana) la maxima de la que acabo; cuando empieza y cuando acaba el calor; (2) el diario de la noche (rocola_diario_noche.txt): la maxima de la
// noche del procesador (o de la tarjeta si no hay procesador), en decimas de grado, en un campo AL FINAL del renglon (la version de antes lee los
// campos que conoce y no ve este); (3) rocola-vivo.txt: «temperatura=k10temp 45.1/65.0 radeon 50.0/115.0 max_noche=52.3 aviso=0»; (4) si un sensor
// pasa de su umbral durante mas de 2 minutos seguidos, el aviso en rojo «La rocola se está calentando» en el telefono, que se queda una hora despues
// de enfriarse (para que el dueño lo vea aunque no estuviera mirando).
// La prueba: rocola-xp --prueba-temperatura (RocolaOs.TemperaturaPrueba.cs), con una carpeta hwmon fingida (ROCOLA_HWMON).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTemperatura()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsTemperatura.Nombre,
                Que = "lee la temperatura del procesador y de la tarjeta de video cada 30 s (bitacora, diario de la noche y aviso en el telefono si se calienta)",
                DeFabrica = true,
                Arranca = f => RocolaOsTemperatura.Arranca(),
                Latido = f => RocolaOsTemperatura.Late(),
                Vivo = (f, sb) => RocolaOsTemperatura.Renglones(sb),
                AlCerrar = (f, razon) => RocolaOsTemperatura.AlCerrar(),
            });
        }
    }

    internal static class RocolaOsTemperatura
    {
        internal const string Nombre = "temperatura";
        internal const long CadaMs = 30000, BuscaOtraVezMs = 10L * 60 * 1000, BitacoraMs = 30L * 60 * 1000, CalorMs = 2L * 60 * 1000, AvisoDespuesMs = 60L * 60 * 1000;
        internal const int MargenDec = 50;   // 5 °C bajo el limite del nucleo
        // la carpeta de los sensores (ROCOLA_HWMON: una fingida, solo para las pruebas)
        internal static string Raiz { get { string e = Environment.GetEnvironmentVariable("ROCOLA_HWMON"); return string.IsNullOrEmpty(e) ? "/sys/class/hwmon" : e; } }

        internal sealed class Sensor
        {
            internal string Nombre, Carpeta;
            internal int UmbralDec = -1;              // el limite del nucleo menos 5 °C, en decimas; -1: no avisa
            internal int AhoraDec = -1;               // la ultima lectura (decimas; -1: no se pudo leer)
            internal long SobreDesdeMs = long.MinValue;   // desde cuando esta arriba del umbral (MinValue: no lo esta)
        }
        private static readonly List<Sensor> sensores = new List<Sensor>();
        private static long proximaMs = long.MinValue, buscadoMs = long.MinValue, bitacoraMs = long.MinValue;
        private static string noche;                  // la noche de la maxima (AtraccionSemanaDatos.ClaveDia)
        private static int maxNocheDec = -1; private static string maxNocheSensor;
        // el aviso (lo lee el telefono desde otro hilo: un arreglo nuevo cada vez que cambia)
        private static volatile string[] aviso;
        private static bool caliente;                 // hay calor de mas ahora (algun sensor arriba del umbral > 2 min)
        private static long enfrioMs = long.MinValue; // cuando se enfrio (el aviso se queda una hora)
        private static int calorPicoDec; private static string calorSensor; private static int calorUmbralDec; private static DateTime calorDesde;

        internal static IList<Sensor> Sensores { get { return sensores; } }
        internal static int MaxNocheDec { get { return maxNocheDec; } }
        internal static bool Caliente { get { return caliente; } }
        // {id, titulo, detalle, que hacer} o null (para Form1.IdeasAvisos)
        internal static string[] Aviso { get { return aviso; } }

        internal static void Arranca()
        {
            Reinicia();
            long ms = Environment.TickCount64;
            primerRenglon = Busca(ms); proximaMs = ms;
        }
        // (pruebas) todo como recien prendida
        internal static void Reinicia()
        {
            sensores.Clear(); proximaMs = long.MinValue; buscadoMs = long.MinValue; bitacoraMs = long.MinValue;
            primerRenglon = null; noche = null; maxNocheDec = -1; maxNocheSensor = null; aviso = null; caliente = false; enfrioMs = long.MinValue;
            calorPicoDec = 0; calorSensor = null; calorUmbralDec = 0; calorDesde = default(DateTime);
        }

        // ---------------------------------------------------------------- buscar los sensores
        internal static string Busca(long ahoraMs)
        {
            buscadoMs = ahoraMs;
            sensores.Clear();
            try
            {
                string raiz = Raiz;
                if (Directory.Exists(raiz))
                {
                    List<string> ds = new List<string>(Directory.GetDirectories(raiz));
                    ds.Sort(StringComparer.Ordinal);
                    foreach (string d in ds)
                    {
                        string n = LeeTexto(Path.Combine(d, "name"));
                        if (n != "k10temp" && n != "radeon") continue;
                        if (!File.Exists(Path.Combine(d, "temp1_input"))) continue;
                        Sensor s = new Sensor { Nombre = n, Carpeta = d };
                        int lim = LeeMil(Path.Combine(d, "temp1_crit"));
                        if (lim <= 0) lim = LeeMil(Path.Combine(d, "temp1_max"));
                        if (lim > MargenDec) s.UmbralDec = lim - MargenDec;
                        sensores.Add(s);
                    }
                    List<Sensor> orden = sensores.FindAll(x => x.Nombre == "k10temp"); orden.AddRange(sensores.FindAll(x => x.Nombre != "k10temp"));   // el procesador primero
                    sensores.Clear(); sensores.AddRange(orden);
                }
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "buscar los sensores", ex); }
            string r;
            if (sensores.Count == 0) r = "sin sensores de temperatura (k10temp o radeon) en " + Raiz + ": se busca otra vez en 10 min";
            else
            {
                StringBuilder sb = new StringBuilder("sensores:");
                foreach (Sensor s in sensores) sb.Append(' ').Append(s.Nombre).Append(" (").Append(s.UmbralDec >= 0 ? "avisa desde " + Grados(s.UmbralDec) : "sin limite del nucleo: no avisa").Append(')');
                if (sensores[0].Nombre == "k10temp") sb.Append("; el k10temp de esta familia da «Tctl»: no son grados reales");
                r = sb.ToString();
            }
            return r;
        }
        private static string LeeTexto(string ruta) { try { return File.Exists(ruta) ? File.ReadAllText(ruta).Trim() : null; } catch { return null; } }
        // milesimas de grado del archivo -> decimas (-1 si no hay o no se lee)
        private static int LeeMil(string ruta)
        {
            string t = LeeTexto(ruta); long v;
            if (t == null || !long.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) return -1;
            if (v < -50000 || v > 200000) return -1;
            return (int)Math.Round(v / 100.0, MidpointRounding.AwayFromZero);
        }
        internal static string Grados(int dec) { return (dec / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + " °C"; }

        // ---------------------------------------------------------------- el latido (1 s, hilo de la pantalla): lee cada 30 s
        private static string primerRenglon;   // lo que encontro al arrancar (va a la bitacora en el primer latido)
        internal static void Late()
        {
            long ms = Environment.TickCount64;
            if (primerRenglon != null) { RocolaOs.Apunta(Nombre, primerRenglon); primerRenglon = null; }
            if (ms < proximaMs) return;
            foreach (string r in Lee(ms, DateTime.Now)) RocolaOs.Apunta(Nombre, r);
        }
        private static readonly List<string> nada = new List<string>();
        // UNA LECTURA (las pruebas la llaman con su reloj): los renglones para la bitacora
        internal static List<string> Lee(long ms, DateTime t)
        {
            proximaMs = ms + CadaMs;
            List<string> salida = null;
            if (sensores.Count == 0)
            {
                if (ms - buscadoMs < BuscaOtraVezMs) return nada;
                string b = Busca(ms);
                if (sensores.Count == 0) return nada;
                (salida ??= new List<string>()).Add(b);
            }
            // la noche: al cambiar, la maxima de la que acabo
            string dia = t.Year >= 2026 ? AtraccionSemanaDatos.ClaveDia(t) : null;
            if (dia != null && dia != noche)
            {
                if (noche != null && maxNocheDec >= 0) (salida ??= new List<string>()).Add("la maxima de la noche " + noche + ": " + Grados(maxNocheDec) + " (" + maxNocheSensor + ")");
                noche = dia; maxNocheDec = -1; maxNocheSensor = null;
            }
            // leer
            int principal = -1; string principalNombre = null;
            foreach (Sensor s in sensores)
            {
                s.AhoraDec = LeeMil(Path.Combine(s.Carpeta, "temp1_input"));
                if (s.AhoraDec >= 0 && principalNombre == null) { principal = s.AhoraDec; principalNombre = s.Nombre; }
            }
            if (principal > maxNocheDec)
            {
                maxNocheDec = principal; maxNocheSensor = principalNombre;
                RocolaOsDiarioNoche.ApuntaTemperatura(t, principal);
            }
            // el calor de mas: un sensor arriba de su umbral mas de 2 minutos seguidos
            bool ahoraCaliente = false; Sensor peor = null;
            foreach (Sensor s in sensores)
            {
                if (s.UmbralDec < 0 || s.AhoraDec < 0) { s.SobreDesdeMs = long.MinValue; continue; }
                if (s.AhoraDec >= s.UmbralDec) { if (s.SobreDesdeMs == long.MinValue) s.SobreDesdeMs = ms; }
                else s.SobreDesdeMs = long.MinValue;
                if (s.SobreDesdeMs != long.MinValue && ms - s.SobreDesdeMs > CalorMs) { ahoraCaliente = true; if (peor == null || s.AhoraDec - s.UmbralDec > peor.AhoraDec - peor.UmbralDec) peor = s; }
            }
            if (ahoraCaliente)
            {
                if (!caliente)
                {
                    caliente = true; calorSensor = peor.Nombre; calorUmbralDec = peor.UmbralDec; calorPicoDec = peor.AhoraDec;
                    calorDesde = t.AddMilliseconds(-(ms - peor.SobreDesdeMs));
                    (salida ??= new List<string>()).Add("CALOR: " + peor.Nombre + " en " + Grados(peor.AhoraDec) + ", arriba de " + Grados(peor.UmbralDec) + " desde hace mas de 2 min: aviso en el telefono (limpiar el ventilador)");
                }
                else if (peor.AhoraDec > calorPicoDec && peor.Nombre == calorSensor) calorPicoDec = peor.AhoraDec;
                enfrioMs = long.MinValue;
                PonAviso(true);
            }
            else if (caliente)
            {
                caliente = false; enfrioMs = ms;
                (salida ??= new List<string>()).Add("se enfrio: " + Ahora() + "; el pico fue " + Grados(calorPicoDec) + " (" + calorSensor + "); el aviso se queda una hora");
                PonAviso(false);
            }
            else if (aviso != null && enfrioMs != long.MinValue && ms - enfrioMs >= AvisoDespuesMs) { aviso = null; enfrioMs = long.MinValue; }
            // cada 30 min, lo de ahora
            if (bitacoraMs == long.MinValue) bitacoraMs = ms;
            else if (ms - bitacoraMs >= BitacoraMs)
            {
                bitacoraMs = ms;
                (salida ??= new List<string>()).Add("ahora " + Ahora() + "; la maxima de la noche " + (maxNocheDec >= 0 ? Grados(maxNocheDec) + " (" + maxNocheSensor + ")" : "no se supo"));
            }
            return salida ?? nada;
        }
        private static string Ahora()
        {
            StringBuilder sb = new StringBuilder();
            foreach (Sensor s in sensores) sb.Append(sb.Length > 0 ? ", " : "").Append(s.Nombre).Append(' ').Append(s.AhoraDec >= 0 ? Grados(s.AhoraDec) : "sin leer");
            return sb.ToString();
        }
        private static void PonAviso(bool sigue)
        {
            string quien = calorSensor == "radeon" ? "La tarjeta de video" : "El procesador";
            string desde = calorDesde.ToString("HH:mm", CultureInfo.InvariantCulture);
            string d = sigue
                ? quien + " está en " + Grados(calorPicoDec) + " desde las " + desde + " (más de 2 minutos arriba de " + Grados(calorUmbralDec) + ")."
                : quien + " llegó a " + Grados(calorPicoDec) + " (desde las " + desde + ", más de 2 minutos arriba de " + Grados(calorUmbralDec) + "). Ya bajó.";
            aviso = new[] { "temperatura", sigue ? "La rocola se está calentando" : "La rocola se calentó", d,
                "Qué hacer: con la rocola apagada, limpia el ventilador y las rejillas de la computadora y revisa que le entre aire al mueble." };
        }

        // ---------------------------------------------------------------- rocola-vivo.txt
        internal static void Renglones(StringBuilder sb)
        {
            sb.Append("temperatura=");
            if (sensores.Count == 0) sb.Append("sin_sensores");
            for (int i = 0; i < sensores.Count; i++)
            {
                Sensor s = sensores[i];
                if (i > 0) sb.Append(' ');
                sb.Append(s.Nombre).Append(' ').Append(s.AhoraDec >= 0 ? (s.AhoraDec / 10.0).ToString("0.0", CultureInfo.InvariantCulture) : "-").Append('/')
                  .Append(s.UmbralDec >= 0 ? (s.UmbralDec / 10.0).ToString("0.0", CultureInfo.InvariantCulture) : "-");
            }
            sb.Append(" max_noche=").Append(maxNocheDec >= 0 ? (maxNocheDec / 10.0).ToString("0.0", CultureInfo.InvariantCulture) : "-")
              .Append(" aviso=").Append(caliente ? '1' : '0').Append('\n');
        }
        internal static void AlCerrar()
        {
            if (sensores.Count > 0 && maxNocheDec >= 0) RocolaOs.Apunta(Nombre, "al cerrar: " + Ahora() + "; la maxima de la noche " + Grados(maxNocheDec) + " (" + maxNocheSensor + ")");
        }
    }
}
