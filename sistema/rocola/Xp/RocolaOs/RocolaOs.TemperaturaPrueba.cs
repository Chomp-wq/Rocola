// `rocola-xp --prueba-temperatura` (la 55, B24, 15-12-2026; RocolaOs.Temperatura.cs): la temperatura con una carpeta hwmon fingida (ROCOLA_HWMON).
// Que encuentre solo los sensores k10temp y radeon (el procesador primero) con su umbral (temp1_crit, si no temp1_max, menos 5 °C; sin limite no
// avisa); que el aviso salga solo tras MAS de 2 minutos seguidos arriba del umbral (una bajada en medio vuelve a empezar la cuenta), que diga el pico,
// que al enfriarse cambie a «se calentó» y se quede una hora; los renglones de la bitacora (cada 30 min, al cambiar la noche, el calor); la maxima
// de la noche en el diario (un campo AL FINAL del renglon: la version de antes sigue leyendo sus campos; sin temperatura el renglon sale como antes)
// y en el JSON del telefono; rocola-vivo.txt; y sin sensores, que los busque otra vez a los 10 min. No necesita ROCOLA_OS ni datos: carpetas propias
// que se borran al acabar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTemperaturaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-temperatura", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static readonly string Horas = "0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,3,7,0";

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-temperatura-" + Guid.NewGuid().ToString("N"));
            string antes = Environment.GetEnvironmentVariable("ROCOLA_HWMON");
            try
            {
                string hw = Path.Combine(dir, "hwmon"), diario = Path.Combine(dir, "datos");
                Directory.CreateDirectory(hw); Directory.CreateDirectory(diario);
                Environment.SetEnvironmentVariable("ROCOLA_HWMON", hw);
                RocolaOsDiarioNoche.ReiniciaParaPrueba(diario);
                SinSensores(hw);
                Sensores(hw);
                Calor(hw);
                Bitacora(hw);
                Diario(diario);
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally
            {
                RocolaOsTemperatura.Reinicia(); RocolaOsDiarioNoche.ReiniciaParaPrueba(null);
                Environment.SetEnvironmentVariable("ROCOLA_HWMON", antes);
                try { Directory.Delete(dir, true); } catch { }
            }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Sensor(string hw, string carpeta, string nombre, int? mil, int? max, int? crit)
        {
            string d = Path.Combine(hw, carpeta); Directory.CreateDirectory(d);
            File.WriteAllText(Path.Combine(d, "name"), nombre + "\n");
            if (mil.HasValue) File.WriteAllText(Path.Combine(d, "temp1_input"), mil.Value.ToString(CultureInfo.InvariantCulture) + "\n");
            if (max.HasValue) File.WriteAllText(Path.Combine(d, "temp1_max"), max.Value.ToString(CultureInfo.InvariantCulture) + "\n");
            if (crit.HasValue) File.WriteAllText(Path.Combine(d, "temp1_crit"), crit.Value.ToString(CultureInfo.InvariantCulture) + "\n");
        }
        private static void Pon(string hw, string carpeta, int mil) { File.WriteAllText(Path.Combine(hw, carpeta, "temp1_input"), mil.ToString(CultureInfo.InvariantCulture) + "\n"); }
        private static DateTime T(int dia, int hora, int min, int seg = 0) { return new DateTime(2026, 12, dia, hora, min, seg); }
        private static bool Tiene(List<string> l, string que) { foreach (string x in l) if (x.Contains(que)) return true; return false; }
        private static string Junta(List<string> l) { return l.Count == 0 ? "(nada)" : string.Join(" | ", l); }

        // ---------------------------------------------------------------- sin sensores: nada, y se buscan otra vez a los 10 min
        private static void SinSensores(string hw)
        {
            Console.WriteLine("== sin sensores");
            RocolaOsTemperatura.Reinicia();
            Sensor(hw, "hwmon0", "acpitz", 40000, null, 95000);   // otro sensor: no se mira
            string r = RocolaOsTemperatura.Busca(0);
            Si("sin k10temp ni radeon no hay sensores (" + r + ")", RocolaOsTemperatura.Sensores.Count == 0 && r.Contains("sin sensores"));
            List<string> l = RocolaOsTemperatura.Lee(30000, T(14, 21, 0));
            Si("sin sensores la lectura no hace nada", l.Count == 0 && RocolaOsTemperatura.MaxNocheDec == -1);
            StringBuilder sb = new StringBuilder(); RocolaOsTemperatura.Renglones(sb);
            Si("rocola-vivo.txt dice que no hay (" + sb.ToString().Trim() + ")", sb.ToString() == "temperatura=sin_sensores max_noche=- aviso=0\n");
            Sensor(hw, "hwmon1", "k10temp", 45000, 70000, null);
            l = RocolaOsTemperatura.Lee(9L * 60 * 1000, T(14, 21, 9));
            Si("a los 9 min aun no se busca otra vez", RocolaOsTemperatura.Sensores.Count == 0 && l.Count == 0);
            l = RocolaOsTemperatura.Lee(10L * 60 * 1000, T(14, 21, 10));
            Si("a los 10 min se busca otra vez y lo encuentra (" + Junta(l) + ")", RocolaOsTemperatura.Sensores.Count == 1 && Tiene(l, "k10temp") && RocolaOsTemperatura.MaxNocheDec == 450);
        }

        // ---------------------------------------------------------------- los sensores y su umbral
        private static void Sensores(string hw)
        {
            Console.WriteLine("== los sensores y su umbral");
            Sensor(hw, "hwmon2", "radeon", 50000, 100000, 120000);
            Sensor(hw, "hwmon3", "radeon", 51000, null, null);       // sin limite: no avisa
            Sensor(hw, "hwmon4", "k10temp", null, 70000, null);      // sin temp1_input: no sirve
            RocolaOsTemperatura.Reinicia();
            string r = RocolaOsTemperatura.Busca(0);
            IList<RocolaOsTemperatura.Sensor> s = RocolaOsTemperatura.Sensores;
            Si("tres sensores, el procesador primero (" + r + ")", s.Count == 3 && s[0].Nombre == "k10temp" && s[1].Nombre == "radeon" && s[2].Nombre == "radeon");
            Si("k10temp: sin temp1_crit, temp1_max menos 5 °C = 65.0", s.Count == 3 && s[0].UmbralDec == 650);
            Si("radeon: temp1_crit (120) antes que temp1_max (100), menos 5 = 115.0", s.Count == 3 && s[1].UmbralDec == 1150);
            Si("un sensor sin limite no avisa (umbral -1)", s.Count == 3 && s[2].UmbralDec == -1);
            Si("la bitacora dice lo del Tctl", r.Contains("Tctl"));
            Directory.Delete(Path.Combine(hw, "hwmon3"), true); Directory.Delete(Path.Combine(hw, "hwmon4"), true);
            RocolaOsTemperatura.Reinicia(); RocolaOsTemperatura.Busca(0);
            List<string> l = RocolaOsTemperatura.Lee(0, T(14, 21, 0));
            StringBuilder sb = new StringBuilder(); RocolaOsTemperatura.Renglones(sb);
            Si("rocola-vivo.txt con lo de ahora y el umbral (" + sb.ToString().Trim() + ")", sb.ToString() == "temperatura=k10temp 45.0/65.0 radeon 50.0/115.0 max_noche=45.0 aviso=0\n");
            Si("la maxima de la noche es la del procesador, no la de la tarjeta", RocolaOsTemperatura.MaxNocheDec == 450);
        }

        // ---------------------------------------------------------------- el calor: mas de 2 minutos seguidos arriba del umbral
        private static void Calor(string hw)
        {
            Console.WriteLine("== el aviso del calor");
            RocolaOsTemperatura.Reinicia(); RocolaOsTemperatura.Busca(0);
            long ms = 0; DateTime t0 = T(14, 22, 0);
            List<string> l;
            Pon(hw, "hwmon1", 66000);
            for (int i = 0; i <= 3; i++) { l = RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); ms += 30000; }   // 0, 30, 60, 90 s arriba
            Pon(hw, "hwmon1", 64000);
            l = RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); ms += 30000;                                    // 120 s: abajo
            Si("arriba 90 s y luego abajo: sin aviso", RocolaOsTemperatura.Aviso == null && !RocolaOsTemperatura.Caliente);
            Pon(hw, "hwmon1", 66500);
            long sube = ms;
            bool antesDeTiempo = false;
            while (ms - sube <= 120000) { l = RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); if (RocolaOsTemperatura.Aviso != null) antesDeTiempo = true; ms += 30000; }
            Si("la bajada vuelve a empezar la cuenta: a los 2 min justos aun no hay aviso", !antesDeTiempo);
            l = RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); ms += 30000;
            string[] av = RocolaOsTemperatura.Aviso;
            Si("a los 2 min 30 s: el aviso en rojo y el renglon de la bitacora (" + Junta(l) + ")", av != null && av[0] == "temperatura" && RocolaOsTemperatura.Caliente && Tiene(l, "CALOR: k10temp en 66.5"));
            Si("el aviso dice el pico, desde cuando y el umbral (" + (av != null ? av[1] + " / " + av[2] : "") + ")",
                av != null && av[1] == "La rocola se está calentando" && av[2].Contains("66.5 °C") && av[2].Contains("22:02") && av[2].Contains("65.0 °C") && av[3].Contains("ventilador"));
            Pon(hw, "hwmon1", 68500);
            l = RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); ms += 30000;
            Si("si sube mas, el aviso dice el pico nuevo y no repite el renglon", RocolaOsTemperatura.Aviso != null && RocolaOsTemperatura.Aviso[2].Contains("68.5 °C") && !Tiene(l, "CALOR"));
            Pon(hw, "hwmon1", 60000);
            l = RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); long enfrio = ms; ms += 30000;
            av = RocolaOsTemperatura.Aviso;
            Si("al bajar: renglon «se enfrio» y el aviso dice «se calentó» con el pico (" + Junta(l) + ")",
                Tiene(l, "se enfrio") && Tiene(l, "68.5") && av != null && av[1] == "La rocola se calentó" && av[2].Contains("68.5 °C") && av[2].Contains("Ya bajó") && !RocolaOsTemperatura.Caliente);
            while (ms - enfrio < 60L * 60 * 1000) { RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); ms += 30000; }
            Si("el aviso se queda una hora", RocolaOsTemperatura.Aviso != null);
            RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); ms += 30000;
            Si("pasada la hora se quita", RocolaOsTemperatura.Aviso == null);
            // la tarjeta tambien avisa
            Pon(hw, "hwmon2", 116000);
            for (int i = 0; i < 6; i++) { RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms)); ms += 30000; }
            av = RocolaOsTemperatura.Aviso;
            Si("la tarjeta de video arriba de su umbral tambien avisa (" + (av != null ? av[2] : "") + ")", av != null && av[2].StartsWith("La tarjeta de video", StringComparison.Ordinal) && av[2].Contains("115.0 °C"));
            Pon(hw, "hwmon2", 50000);
            RocolaOsTemperatura.Lee(ms, t0.AddMilliseconds(ms));
            // sin limite, ni a 100 °C
            RocolaOsTemperatura.Reinicia();
            File.Delete(Path.Combine(hw, "hwmon2", "temp1_crit")); File.Delete(Path.Combine(hw, "hwmon2", "temp1_max")); File.Delete(Path.Combine(hw, "hwmon1", "temp1_max"));
            RocolaOsTemperatura.Busca(0);
            Pon(hw, "hwmon1", 100000); Pon(hw, "hwmon2", 100000);
            for (long m = 0; m <= 10L * 60 * 1000; m += 30000) RocolaOsTemperatura.Lee(m, t0.AddMilliseconds(m));
            Si("sin limite del nucleo no hay aviso aunque llegue a 100 °C (solo la bitacora y el diario)", RocolaOsTemperatura.Aviso == null && RocolaOsTemperatura.MaxNocheDec == 1000);
            File.WriteAllText(Path.Combine(hw, "hwmon1", "temp1_max"), "70000\n"); File.WriteAllText(Path.Combine(hw, "hwmon2", "temp1_crit"), "120000\n");
            Pon(hw, "hwmon1", 45000); Pon(hw, "hwmon2", 50000);
        }

        // ---------------------------------------------------------------- la bitacora cada 30 min y al cambiar la noche
        private static void Bitacora(string hw)
        {
            Console.WriteLine("== la bitacora");
            RocolaOsTemperatura.Reinicia(); RocolaOsTemperatura.Busca(0);
            DateTime t0 = T(15, 7, 0);
            List<string> l = RocolaOsTemperatura.Lee(0, t0);
            Si("la primera lectura no escribe nada", l.Count == 0);
            List<string> todos = new List<string>();
            for (long m = 30000; m < 30L * 60 * 1000; m += 30000) todos.AddRange(RocolaOsTemperatura.Lee(m, t0.AddMilliseconds(m)));
            Si("antes de 30 min, nada", todos.Count == 0);
            Pon(hw, "hwmon1", 52300);
            l = RocolaOsTemperatura.Lee(30L * 60 * 1000, t0.AddMinutes(30));
            Si("a los 30 min: lo de ahora y la maxima (" + Junta(l) + ")", l.Count == 1 && l[0].Contains("k10temp 52.3 °C") && l[0].Contains("radeon 50.0 °C") && l[0].Contains("la maxima de la noche 52.3 °C (k10temp)"));
            Pon(hw, "hwmon1", 40000);
            l = RocolaOsTemperatura.Lee(61L * 60 * 1000, T(15, 8, 1));
            Si("al cambiar la noche (8 de la manana): la maxima de la que acabo (" + Junta(l) + ")", Tiene(l, "la maxima de la noche 2026-12-14: 52.3 °C (k10temp)"));
            Si("y la nueva noche empieza con la lectura de ahora", RocolaOsTemperatura.MaxNocheDec == 400);
        }

        // ---------------------------------------------------------------- el diario de la noche
        private static void Diario(string dir)
        {
            Console.WriteLine("== el diario de la noche");
            string ruta = Path.Combine(dir, RocolaOsDiarioNoche.Archivo);
            File.WriteAllText(ruta, "# de antes\n"
                + "N|2026-12-07|10|8|1|2|" + Horas + "\n"                                  // de antes de la 55
                + "N|2026-12-08|4|2|0|0|" + Horas + "|5|200|100|0|0|0\n"                   // de la 55 sin telefono
                + "N|2026-12-09|4|2|0|0|" + Horas + "|5|200|100|0|0|0|3\n"                 // con el telefono
                + "N|2026-12-10|4|2|0|0|" + Horas + "|5|200|100|0|0|0|0|613\n"             // con temperatura
                + "N|2026-12-11|4|2|0|0|" + Horas + "|5|200|100|0|0|0|0|x\n", new UTF8Encoding(false));   // temperatura rota
            RocolaOsDiarioNoche.ReiniciaParaPrueba(dir);
            List<RocolaOsDiarioNoche.Noche> ns = RocolaOsDiarioNoche.Noches();
            RocolaOsDiarioNoche.Noche n7 = ns.Find(n => n.Dia == "2026-12-07"), n8 = ns.Find(n => n.Dia == "2026-12-08"), n9 = ns.Find(n => n.Dia == "2026-12-09"),
                n10 = ns.Find(n => n.Dia == "2026-12-10"), n11 = ns.Find(n => n.Dia == "2026-12-11");
            Si("lee las cinco noches", ns.Count == 5);
            Si("sin el campo, la temperatura queda en «no se supo»", n7 != null && n7.TempMaxDec == -1 && n8 != null && n8.TempMaxDec == -1 && n9 != null && n9.TempMaxDec == -1 && n9.DesdeTel == 3);
            Si("con el campo, la lee (61.3 °C)", n10 != null && n10.TempMaxDec == 613 && n10.DesdeTel == 0);
            Si("un campo roto queda en «no se supo»", n11 != null && n11.TempMaxDec == -1);

            // una lectura antes de que haya noche espera aparte; luego entra
            RocolaOsDiarioNoche.ApuntaTemperatura(T(14, 21, 0), 480);
            Si("la temperatura sola no crea una noche", RocolaOsDiarioNoche.Noches().Count == 5 && RocolaOsDiarioNoche.Pendiente() != null && RocolaOsDiarioNoche.Pendiente().TempMaxDec == 480);
            RocolaOsDiarioNoche.Sono(T(14, 21, 1));
            RocolaOsDiarioNoche.ApuntaTemperatura(T(14, 22, 0), 455);
            RocolaOsDiarioNoche.ApuntaTemperatura(T(14, 23, 0), 512);
            RocolaOsDiarioNoche.ApuntaTemperatura(T(15, 7, 0), 490);
            RocolaOsDiarioNoche.Noche n14 = RocolaOsDiarioNoche.Noches().Find(n => n.Dia == "2026-12-14");
            Si("la noche se queda con la mas alta (51.2)", n14 != null && n14.TempMaxDec == 512);

            RocolaOsDiarioNoche.Guarda(true);
            string[] ls = File.ReadAllLines(ruta);
            string r7 = Array.Find(ls, x => x.StartsWith("N|2026-12-07|", StringComparison.Ordinal)), r9 = Array.Find(ls, x => x.StartsWith("N|2026-12-09|", StringComparison.Ordinal)),
                r14 = Array.Find(ls, x => x.StartsWith("N|2026-12-14|", StringComparison.Ordinal));
            Si("sin temperatura, el renglon sale como antes (" + r7 + ")", r7 != null && r7.EndsWith("|" + Horas + "|-1|-1|-1|0|0|0", StringComparison.Ordinal));
            Si("con el telefono y sin temperatura, como antes (" + r9 + ")", r9 != null && r9.EndsWith("|0|0|0|3", StringComparison.Ordinal));
            string[] c = r14 == null ? new string[0] : r14.Split('|');
            Si("con temperatura: el campo va AL FINAL, detras de las del telefono (0) (" + r14 + ")", c.Length == 15 && c[13] == "0" && c[14] == "512");
            // lo que hace la version de antes con ese renglon: lee 13 campos de salud y el del telefono; el de mas no le estorba
            int tel; Si("la version de antes lee bien el del telefono (0) y no ve la temperatura", c.Length >= 14 && int.TryParse(c[13], NumberStyles.None, CultureInfo.InvariantCulture, out tel) && tel == 0);
            RocolaOsDiarioNoche.ReiniciaParaPrueba(dir);
            RocolaOsDiarioNoche.Noche r = RocolaOsDiarioNoche.Noches().Find(n => n.Dia == "2026-12-14");
            Si("guardada y leida otra vez, sigue igual", r != null && r.TempMaxDec == 512 && r.Sonaron == 1);
            StringBuilder s = new StringBuilder(); RocolaOsDiarioNoche.Json(s);
            string js = s.ToString();
            Si("el JSON del telefono la dice en la salud («temp_max»:51.2)", js.Contains("\"temp_max\":51.2"));
            Si("la noche sin nada de salud sigue sin «salud» en el JSON", !js.Contains("{\"dia\":\"2026-12-07\"") || !Entre(js, "\"2026-12-07\"", "salud"));
        }
        // ¿aparece 'que' en el objeto de la noche que empieza en 'desde'?
        private static bool Entre(string js, string desde, string que)
        {
            int i = js.IndexOf(desde, StringComparison.Ordinal); if (i < 0) return false;
            int f = js.IndexOf("{\"dia\":", i + 1, StringComparison.Ordinal); if (f < 0) f = js.Length;
            return js.IndexOf(que, i, f - i, StringComparison.Ordinal) >= 0;
        }
    }
}
