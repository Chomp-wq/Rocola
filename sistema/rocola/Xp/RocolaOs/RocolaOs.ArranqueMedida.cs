// CUANTO TARDA CADA PASO DEL ARRANQUE (la 53, Q3). En la bitacora del bar, 25 de las 65 «Pantalla parada» son «en: el arranque: mostrarse» de 518 a 906 ms, EN CADA
// apertura, y no se sabe que pasa en ellas: la marca de lo que hacia la pantalla se toma una vez, a los 150 ms, y el resto no tiene nombre. Esto SOLO MIDE (nada se
// mueve de sitio ni se decide distinto): unos ganchos de una linea en OnShown y SigueArranque (Codigo/Form1.cs, g1060-g1068) llaman a Paso(nombre) al acabar cada
// paso, y al acabar el ultimo se apunta UNA vez en la bitacora de Rocola OS («arranque: ...») y queda en /run/rocola-vivo.txt (que no se recorta como la bitacora):
//   arranque_ms=<lo que tardo cada paso>  (antes: desde que nacio el proceso hasta OnShown; mostrarse: el resto de OnShown; espera_tablas: lo que esperaron las tablas
//   del arranque; tablas, respaldo, distribucion, tarjeta -crear el dispositivo y compilar los sombreadores-, musica -arrancar el escaneo- y teclas).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsArranque
    {
        private static readonly List<KeyValuePair<string, double>> pasos = new List<KeyValuePair<string, double>>();
        private static long ultimo; private static bool empezado, acabado;
        private static string resumen;
        internal static string Resumen { get { return resumen; } }

        // al acabar un paso (todos en el hilo de la pantalla, uno tras otro): lo que tardo desde la marca anterior
        internal static void Paso(string nombre)
        {
            try
            {
                long ahora = Stopwatch.GetTimestamp();
                if (acabado) return;
                if (!empezado)
                {
                    empezado = true;
                    double antes = 0;
                    try { antes = Math.Max(0, (DateTime.UtcNow - Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalMilliseconds); } catch { }
                    pasos.Add(new KeyValuePair<string, double>("antes", antes));
                    ultimo = ahora;
                    return;
                }
                pasos.Add(new KeyValuePair<string, double>(nombre, (ahora - ultimo) * 1000.0 / Stopwatch.Frequency));
                ultimo = ahora;
                if (nombre == "teclas") Acaba();
            }
            catch { }
        }
        private static void Acaba()
        {
            acabado = true;
            StringBuilder sb = new StringBuilder(); double total = 0;
            foreach (KeyValuePair<string, double> p in pasos)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append(p.Key).Append(':').Append(((long)Math.Round(p.Value)).ToString(CultureInfo.InvariantCulture));
                total += p.Value;
            }
            resumen = sb.ToString();
            RocolaOs.Apunta("arranque", "ms de cada paso: " + resumen.Replace(":", " ").Replace(",", "; ") + "; en total " + ((long)Math.Round(total)).ToString(CultureInfo.InvariantCulture) + " ms desde que nacio el programa");
        }
        // para rocola-vivo.txt
        internal static void Vivo(StringBuilder sb)
        {
            string r = resumen;
            if (r != null) sb.Append("arranque_ms=").Append(r).Append('\n');
        }
    }

    public partial class Form1
    {
        // lo que llaman los ganchos g1060-g1068 de Codigo/Form1.cs
        private static void RocolaOsArranquePaso(string paso)
        {
            RocolaOsArranque.Paso(paso);
            if (paso != "mostrarse") return;
            RocolaOsConfigLeida = true;
#if ROCOLA_GPU
            Form1 r = RocolaOs.LaRocola;   // (la 60) mientras se leen las tablas, los programas del cielo nuevo (RocolaOs.Cn59Adelanta.cs)
            if (r != null) try { r.RocolaOsAdelantaElCielo(); } catch (Exception ex) { RocolaOs.Falla("cielo nuevo", "adelantar sus programas (se compilan despues)", ex); }
#endif
        }
        // (14-12-2026, la 55) «mostrarse» (g1061, Codigo/Form1.cs) va en OnShown DESPUES de LoadConfigPrefs: desde aqui rocola_config.txt ya esta leido y guardarlo
        // (SaveConfigPrefs) no lo pisa con los valores de fabrica. Antes de esto (RocolaOs.Arranca, g21) la configuracion de XP AUN NO SE HA LEIDO.
        internal static volatile bool RocolaOsConfigLeida;
    }
}
