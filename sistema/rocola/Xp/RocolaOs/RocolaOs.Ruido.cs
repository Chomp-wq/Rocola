// EL RUIDO ELECTRICO (la 69, 31-12-2026; el dueno: «debemos disminuir el ruido eléctrico de cualquier manera posible»). Junta todo lo que en el equipo cambia
// solo de velocidad y de corriente: el procesador que se duerme (RocolaOs.ProcesadorParejo.cs), los ratos libres (RocolaOs.Relleno.cs) y aqui el reloj de la
// Radeon, el turbo del procesador y el enlace del disco. Todo por archivos de /sys, en un hilo de fondo. Lo que habia antes se guarda en RUN
// (rocola-energia.txt): aunque la rocola se caiga, la siguiente lo devuelve. De fabrica no toca nada.
// COMPARAR DE OIDO (la hoja «ruido» de Bocinas, RocolaOs.RuidoHoja.cs): cada paso pone una mezcla SIN guardarla; mientras, el repaso de la biblioteca espera.
// Con la tarjeta lenta, el procesador mas lento o los nucleos ocupados, si los cuadros se quedan abajo de 50 por segundo durante 15 s (sin video, sin la
// ventana abierta y pasados 2 minutos de abrir), eso se suelta solo hasta que se cambie el ajuste. Tras calentarse el equipo, 20 minutos sin forzar nada: soltarlo y
// volver cada poco seria justo lo que sube y baja.
// Para las pruebas: ROCOLA_SYS_CPU, ROCOLA_SYS_DRM y ROCOLA_SYS_SCSI (las carpetas de /sys).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsRuido
    {
        internal const string ClaveTarjeta = "tarjeta_fija", ClaveFijo = "procesador_fijo";
        internal struct Paso { internal int Despierto, Tarjeta, Fijo; internal string Nombre; }
        private static Paso P(int d, int t, int f, string n) { return new Paso { Despierto = d, Tarjeta = t, Fijo = f, Nombre = n }; }
        internal static readonly Paso[] Pasos =
        {
            P(0, 0, 0, "Como siempre"),
            P(1, 0, 0, "Procesador despierto a medias"),
            P(2, 0, 0, "Procesador despierto del todo"),
            P(3, 0, 0, "Un núcleo siempre ocupado"),
            P(4, 0, 0, "Los dos núcleos siempre ocupados"),
            P(4, 1, 0, "Los dos núcleos y la tarjeta de video fija, lenta"),
            P(4, 2, 0, "Los dos núcleos y la tarjeta de video fija, rápida"),
            P(4, 1, 1, "Los dos núcleos, tarjeta lenta y sin turbo"),
            P(4, 1, 2, "Los dos núcleos, tarjeta lenta y procesador más lento"),
        };

        // ---------- lo que se quiere ----------
        private static int paso = -1;   // comparando: el paso; -1 = lo guardado
        internal static bool Comparando { get { return Volatile.Read(ref paso) >= 0; } }
        internal static int PasoAhora { get { return Volatile.Read(ref paso); } }
        internal static void Compara(int k)
        {
            k = Math.Max(-1, Math.Min(Pasos.Length - 1, k));
            if (k == paso) return;
            Volatile.Write(ref paso, k); tarjetaNoPuede = false; lentos = 0; pasoMs = Environment.TickCount64;
            RocolaOs.Apunta(RocolaOsProcesadorParejo.Clave, k < 0 ? "comparar de oido: se acabo, queda lo guardado" : "comparar de oido: paso " + (k + 1) + ", " + Pasos[k].Nombre);
            RocolaOsMedidaTrabajo.Avisa();
            Late();
        }
        internal static void Guarda()
        {
            int k = PasoAhora; if (k < 0) return;
            RocolaOs.PonAjuste(RocolaOsProcesadorParejo.Clave, Pasos[k].Despierto.ToString(CultureInfo.InvariantCulture));
            RocolaOs.PonAjuste(ClaveTarjeta, Pasos[k].Tarjeta.ToString(CultureInfo.InvariantCulture));
            RocolaOs.PonAjuste(ClaveFijo, Pasos[k].Fijo.ToString(CultureInfo.InvariantCulture));
            RocolaOs.Apunta(RocolaOsProcesadorParejo.Clave, "el dueno dejo el paso " + (k + 1) + ": " + Pasos[k].Nombre);
            Compara(-1);
        }
        // el paso que es igual a lo guardado (-1: otra mezcla)
        internal static int PasoGuardado()
        {
            int d = RocolaOs.AjusteEntero(RocolaOsProcesadorParejo.Clave), t = RocolaOs.AjusteEntero(ClaveTarjeta), f = RocolaOs.AjusteEntero(ClaveFijo);
            return Array.FindIndex(Pasos, q => q.Despierto == d && q.Tarjeta == t && q.Fijo == f);
        }

        // ---------- el latido (1 s, hilo de la pantalla) ----------
        private static long cuadros, cuadrosAntes, antesMs; private static int lentos, mezclaAntes = -1; private static bool enganchado;
        internal const long ReposoMs = 20 * 60000; private static long reposoHasta; private static readonly long naciMs = Environment.TickCount64;
        internal static bool PintaAlTope; internal static bool Reposando { get { return reposoHasta != 0; } }
        private static volatile bool tarjetaNoPuede;
        private static long noPuedeMs; private static int noPuedeVeces;   // cuando se solto y cuantas veces van
        internal const long ReintentoMs = 20 * 60000L;
        internal static bool TarjetaNoPuede { get { return tarjetaNoPuede; } }
        internal static void Late() { Late(RocolaOsTemperatura.Caliente, Environment.TickCount64); }
        internal static long OlvidoMs = 10 * 60000; private static long pasoMs;   // (la hoja olvidada abierta: a los 10 minutos sin tocar nada vuelve lo guardado)
        internal static void Late(bool caliente, long ahoraMs)
        {
            if (Comparando && Environment.TickCount64 - pasoMs > OlvidoMs) { Compara(-1); return; }
            int k = PasoAhora;
            int d = k >= 0 ? Pasos[k].Despierto : RocolaOs.AjusteEntero(RocolaOsProcesadorParejo.Clave);
            int t = k >= 0 ? Pasos[k].Tarjeta : RocolaOs.AjusteEntero(ClaveTarjeta), f = k >= 0 ? Pasos[k].Fijo : RocolaOs.AjusteEntero(ClaveFijo);
            if (caliente) reposoHasta = ahoraMs + ReposoMs; else if (reposoHasta != 0 && ahoraMs < reposoHasta) caliente = true; else reposoHasta = 0;
            int q = d * 100 + t * 10 + f;
            if (q != mezclaAntes) { mezclaAntes = q; tarjetaNoPuede = false; lentos = 0; noPuedeVeces = 0; }
            // (barrido 70) un rato lento no lo deja suelto toda la noche: a los 20 min se vuelve a poner (si vuelve a ir lento, a los 40 y luego cada hora)
            if (tarjetaNoPuede && !Comparando && !caliente && ahoraMs - noPuedeMs >= Math.Min(noPuedeVeces, 3) * ReintentoMs)
            {
                tarjetaNoPuede = false; lentos = 0; antesMs = 0;
                RocolaOs.Apunta(RocolaOsProcesadorParejo.Clave, "se vuelve a poner lo que se solto porque la pantalla iba lenta");
            }
            if ((t == 1 || f == 2 || (d >= 3 && !caliente)) && !tarjetaNoPuede && PintaAlTope && (Comparando || Environment.TickCount64 - naciMs > 120000)) Vigila(ahoraMs); else { antesMs = 0; lentos = 0; }
            if (tarjetaNoPuede) { if (t == 1) t = 0; if (f == 2) f = 1; d = Math.Min(d, 2); }
            RocolaOsProcesadorParejo.Mira(d, caliente, ahoraMs);
            if (caliente) { if (t == 2) t = 0; }   // (lo lento enfria: se queda)
            Pide(d > 0 || t > 0 || f > 0, t, f);
        }
        // LENTA PERO QUE ALCANCE: menos de 50 cuadros por segundo 15 s seguidos y se suelta
        private static void Vigila(long ahoraMs)
        {
            if (!enganchado) { enganchado = true; Action antes = Anfitrion.AlComponer; Anfitrion.AlComponer = delegate { cuadros++; if (antes != null) antes(); }; }
            CuentaCuadros(cuadros, ahoraMs);
        }
        internal static void CuentaCuadros(long van, long ahoraMs)
        {
            if (antesMs != 0 && ahoraMs - antesMs >= 500)
            {
                double porSeg = (van - cuadrosAntes) * 1000.0 / (ahoraMs - antesMs);
                lentos = porSeg < 50 ? lentos + 1 : 0;
                if (lentos >= 15)
                {
                    tarjetaNoPuede = true; lentos = 0; noPuedeMs = ahoraMs; noPuedeVeces++;
                    RocolaOs.Apunta(RocolaOsProcesadorParejo.Clave, "la pantalla no alcanza (" + porSeg.ToString("0", CultureInfo.InvariantCulture) + " cuadros por segundo): se suelta lo que la frena");
                }
            }
            else if (antesMs != 0) return;
            cuadrosAntes = van; antesMs = ahoraMs;
        }

        // ---------- los archivos de /sys, en su hilo ----------
        private static readonly object cerrojo = new object();
        private static int pedido = -1, hecho = -1; private static bool trabajando;
        internal static volatile int TarjetaPuesta, FijoPuesto;
        internal static volatile string Problema = "";
        private static void Pide(bool algo, int t, int f)
        {
            int q = (algo ? 1 : 0) + t * 10 + f * 100;
            lock (cerrojo)
            {
                if (q == pedido) return;
                pedido = q;
                if (trabajando) return;
                trabajando = true;
            }
            RocolaOs.Hilo("procesador-parejo:sys", delegate
            {
                while (true)
                {
                    int p; lock (cerrojo) { p = pedido; if (p == hecho) { trabajando = false; return; } }
                    try { Pon(p % 10 != 0, p / 10 % 10, p / 100); } catch (Exception ex) { RocolaOs.Falla(RocolaOsProcesadorParejo.Clave, "los archivos de energia", ex); }
                    lock (cerrojo) hecho = p;
                }
            });
        }
        // al cerrar la rocola se queda como estaba el equipo (si solo se reabre, la siguiente lo vuelve a poner)
        internal static void Cierra() { Volatile.Write(ref paso, -1); lock (cerrojoSys) { try { Pon(false, 0, 0); } catch { } cerrado = true; } }
        private static bool cerrado;   // (con cerrojoSys: lo que venia en camino ya no se pone)

        private static string Dir(string variable, string de) { return Environment.GetEnvironmentVariable(variable) ?? de; }
        private static string Lee(string a) { try { return File.ReadAllText(a).Trim(); } catch { return null; } }
        private static bool deMentira;   // (la prueba: archivos de verdad, que si se acortan)
        private static bool Escribe(string a, string v)
        {
            try { using (FileStream f = new FileStream(a, FileMode.Open, FileAccess.Write, FileShare.ReadWrite, 0)) { if (deMentira) f.SetLength(0); f.Write(System.Text.Encoding.ASCII.GetBytes(v + "\n")); } return true; } catch { return false; }
        }
        private static string Guardado { get { return RocolaOs.Run("rocola-energia.txt"); } }
        private static readonly object cerrojoSys = new object();
        internal static void Pon(bool algo, int tarjeta, int fijo)
        {
            lock (cerrojoSys)
            {
                if (cerrado) return;
                // lo que se quiere ahora: archivo -> valor
                List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
                string cpu = Dir("ROCOLA_SYS_CPU", "/sys/devices/system/cpu"), drm = Dir("ROCOLA_SYS_DRM", "/sys/class/drm"), scsi = Dir("ROCOLA_SYS_SCSI", "/sys/class/scsi_host");
                if (algo) try { foreach (string h in Directory.GetDirectories(scsi)) { string a = h + "/link_power_management_policy"; if (File.Exists(a)) l.Add(new KeyValuePair<string, string>(a, "max_performance")); } } catch { }
                bool hayTarjeta = false;
                for (int i = 0; i < 4; i++) { string a = drm + "/card" + i + "/device/power_dpm_force_performance_level"; if (!File.Exists(a)) continue; hayTarjeta = true; if (tarjeta > 0) l.Add(new KeyValuePair<string, string>(a, tarjeta == 1 ? "low" : "high")); break; }
                bool hayTurbo = File.Exists(cpu + "/cpufreq/boost");
                if (fijo > 0 && hayTurbo) l.Add(new KeyValuePair<string, string>(cpu + "/cpufreq/boost", "0"));
                if (fijo == 2)
                    for (int c = 0; c < 64; c++)
                    {
                        string d = cpu + "/cpu" + c + "/cpufreq/"; if (!File.Exists(d + "scaling_max_freq")) { if (!Directory.Exists(cpu + "/cpu" + c)) break; continue; }
                        string v = TresCuartos(Lee(d + "scaling_available_frequencies"), Lee(d + "cpuinfo_max_freq")); if (v != null) l.Add(new KeyValuePair<string, string>(d + "scaling_max_freq", v));
                    }
                // lo de antes, que se devuelve
                Dictionary<string, string> antes = new Dictionary<string, string>(StringComparer.Ordinal);
                try { if (File.Exists(Guardado)) foreach (string s in File.ReadAllLines(Guardado)) { int i = s.LastIndexOf('='); if (i > 0) antes[s.Substring(0, i)] = s.Substring(i + 1); } } catch { }
                HashSet<string> quiero = new HashSet<string>(StringComparer.Ordinal); foreach (KeyValuePair<string, string> x in l) quiero.Add(x.Key);
                List<string> devueltos = new List<string>();
                foreach (KeyValuePair<string, string> x in antes) if (!quiero.Contains(x.Key) && (Lee(x.Key) == x.Value || Escribe(x.Key, x.Value) || !File.Exists(x.Key))) devueltos.Add(x.Key);
                foreach (string x in devueltos) antes.Remove(x);
                foreach (KeyValuePair<string, string> x in l) if (!antes.ContainsKey(x.Key)) { string v = Lee(x.Key); if (!string.IsNullOrEmpty(v)) antes[x.Key] = v; }
                // (primero se apunta lo de antes y despues se cambia: una caida en medio no lo pierde)
                try { if (antes.Count == 0) File.Delete(Guardado); else { List<string> s = new List<string>(); foreach (KeyValuePair<string, string> x in antes) s.Add(x.Key + "=" + x.Value); File.WriteAllLines(Guardado, s); } } catch { }
                List<string> mal = new List<string>();
                foreach (KeyValuePair<string, string> x in l) { if (Lee(x.Key) == x.Value) continue; if (!Escribe(x.Key, x.Value) || Lee(x.Key) != x.Value) mal.Add(Path.GetFileName(x.Key)); }
                bool malTarjeta = tarjeta > 0 && (!hayTarjeta || mal.Contains("power_dpm_force_performance_level")), malFijo = fijo > 0 && (mal.Contains("boost") || mal.Contains("scaling_max_freq") || (!hayTurbo && fijo == 1));
                Problema = malTarjeta && malFijo ? "Este equipo no deja fijar la tarjeta ni el procesador." : malTarjeta ? "Este equipo no deja fijar la tarjeta de video." : malFijo ? "Este equipo no deja fijar el procesador." : "";
                int tp = malTarjeta ? 0 : tarjeta, fp = malFijo ? 0 : fijo;
                if (tp != TarjetaPuesta || fp != FijoPuesto || mal.Count > 0)
                    RocolaOs.Apunta(RocolaOsProcesadorParejo.Clave, "tarjeta de video " + (tp == 1 ? "fija, lenta" : tp == 2 ? "fija, rapida" : "a su velocidad de siempre") + "; procesador " + (fp == 1 ? "sin turbo" : fp == 2 ? "sin turbo y mas lento" : "como siempre") + (mal.Count > 0 ? "; no se dejaron: " + string.Join(", ", mal) : ""));
                TarjetaPuesta = tp; FijoPuesto = fp;
            }
        }
        // la velocidad mas alta que no pasa del 78 % de la mayor (el A4: 3,7 GHz -> cerca de 2,8)
        internal static string TresCuartos(string lista, string mayor)
        {
            long max, v, mejor = 0; if (lista == null || !long.TryParse(mayor, NumberStyles.None, CultureInfo.InvariantCulture, out max)) return null;
            foreach (string s in lista.Split(' ', StringSplitOptions.RemoveEmptyEntries)) if (long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v * 100 <= max * 78 && v > mejor) mejor = v;
            return mejor > 0 ? mejor.ToString(CultureInfo.InvariantCulture) : null;
        }

        // --prueba-ruido CARPETA : con un /sys de mentira y el relleno de verdad
        internal static int Prueba(string[] a)
        {
            int bien = 0, mal = 0; Action<bool, string> es = (v, q) => { if (v) bien++; else mal++; Console.WriteLine((v ? "BIEN  " : "MAL   ") + q); };
            Func<Func<bool>, bool> espera = q => { for (int i = 0; i < 100; i++) { if (q()) return true; Thread.Sleep(50); } return q(); };
            deMentira = true; string d = a[0], cpu = d + "/cpu", drm = d + "/drm", scsi = d + "/scsi";
            Action<string, string> pon = (r, v) => { Directory.CreateDirectory(Path.GetDirectoryName(r)); File.WriteAllText(r, v + "\n"); };
            string dpm = drm + "/card0/device/power_dpm_force_performance_level", boost = cpu + "/cpufreq/boost", sata = scsi + "/host3/link_power_management_policy", m0 = cpu + "/cpu0/cpufreq/scaling_max_freq", m1 = cpu + "/cpu1/cpufreq/scaling_max_freq";
            pon(dpm, "auto"); pon(boost, "1"); pon(sata, "med_power_with_dipm"); pon(d + "/latencia", "");
            foreach (string c in new[] { "0", "1" }) { pon(cpu + "/cpu" + c + "/cpufreq/scaling_max_freq", "3700000"); pon(cpu + "/cpu" + c + "/cpufreq/cpuinfo_max_freq", "3700000"); pon(cpu + "/cpu" + c + "/cpufreq/scaling_available_frequencies", "3700000 3400000 2800000 2300000 1800000"); }
            Environment.SetEnvironmentVariable("ROCOLA_SYS_CPU", cpu); Environment.SetEnvironmentVariable("ROCOLA_SYS_DRM", drm); Environment.SetEnvironmentVariable("ROCOLA_SYS_SCSI", scsi); Environment.SetEnvironmentVariable("ROCOLA_CPU_LATENCIA", d + "/latencia");
            Func<string, string, string, string, bool> esta = (x, y, z, w) => espera(() => Lee(dpm) == x && Lee(boost) == y && Lee(m0) == z && Lee(m1) == z && Lee(sata) == w);
            const string S = "med_power_with_dipm", M = "max_performance";
            Late(false, 1000); es(esta("auto", "1", "3700000", S) && !File.Exists(Guardado) && RocolaOsRelleno.Andando == 0, "de fabrica: no se toca nada");
            Compara(0); es(Comparando && esta("auto", "1", "3700000", S), "paso 1 (como siempre): nada");
            Compara(3); es(espera(() => RocolaOsRelleno.Andando == 1) && esta("auto", "1", "3700000", M), "paso 4: un nucleo ocupado y el disco sin dormirse");
            Compara(4); es(espera(() => RocolaOsRelleno.Andando == Environment.ProcessorCount), "paso 5: todos los nucleos (" + Environment.ProcessorCount + ")");
            Compara(5); es(esta("low", "1", "3700000", M) && espera(() => TarjetaPuesta == 1), "paso 6: tarjeta lenta");
            Compara(6); es(esta("high", "1", "3700000", M), "paso 7: tarjeta rapida");
            Compara(7); es(esta("low", "0", "3700000", M), "paso 8: sin turbo");
            Compara(8); es(esta("low", "0", "2800000", M), "paso 9: y mas lento (2,8 GHz de 3,7)");
            es(RocolaOs.AjusteEntero(RocolaOsProcesadorParejo.Clave) == 0 && RocolaOs.AjusteEntero(ClaveTarjeta) == 0, "comparar no guarda nada");
            Late(true, 2000); es(espera(() => RocolaOsRelleno.Andando == 0) && esta("low", "0", "2800000", M), "caliente: se suelta el relleno; lo lento, que enfria, se queda");
            Late(false, 3000); Thread.Sleep(300); es(RocolaOsRelleno.Andando == 0, "ya frio, pero hace un segundo: todavia no (iria y vendria)");
            Late(false, 2001 + ReposoMs); es(espera(() => RocolaOsRelleno.Andando > 0), "20 minutos despues: vuelve");
            Compara(-1); es(esta("auto", "1", "3700000", S) && espera(() => RocolaOsRelleno.Andando == 0 && !File.Exists(Guardado)), "al salir sin guardar: todo como estaba");
            Compara(7); Guarda(); es(!Comparando && PasoGuardado() == 7 && esta("low", "0", "3700000", M), "«Dejar este»: queda guardado y puesto");
            Compara(3); OlvidoMs = -1; Late(false, 3500); es(!Comparando, "la hoja olvidada: vuelve sola lo guardado"); OlvidoMs = 600000;
            // los cuadros con la tarjeta lenta
            long t = 100000; antesMs = 0; lentos = 0; CuentaCuadros(0, t); for (int i = 1; i <= 14; i++) CuentaCuadros(i * 40, t + i * 1000);
            es(!TarjetaNoPuede, "14 s a 40 cuadros: todavia no"); CuentaCuadros(14 * 40 + 60, t + 15000);
            for (int i = 1; i <= 14; i++) CuentaCuadros(620 + i * 40, t + 15000 + i * 1000); es(!TarjetaNoPuede, "un segundo bueno en medio: cuenta de nuevo");
            CuentaCuadros(620 + 15 * 40, t + 30000); es(TarjetaNoPuede, "15 s seguidos a 40: no alcanza"); Late(false, 4000); es(esta("auto", "0", "3700000", M) && RocolaOsProcesadorParejo.Puesto == 2 && espera(() => RocolaOsRelleno.Andando == 0), "y se suelta lo que frena, no lo demas");
            // (barrido 70) un rato lento no lo deja suelto toda la noche
            long fue = t + 30000; Late(false, fue + ReintentoMs - 1); es(TarjetaNoPuede, "a los 19 min sigue suelto");
            Late(false, fue + ReintentoMs); es(!TarjetaNoPuede && esta("low", "0", "3700000", M), "a los 20 min se vuelve a poner solo");
            antesMs = 0; long t2 = fue + ReintentoMs + 1000; for (int i = 0; i <= 15; i++) CuentaCuadros(i * 40, t2 + i * 1000);
            Late(false, t2 + 15000 + ReintentoMs); es(TarjetaNoPuede, "la segunda vez espera el doble: a los 20 min todavia no");
            Late(false, t2 + 15000 + 2 * ReintentoMs); es(!TarjetaNoPuede, "y a los 40, si");
            // con calor, los cuadros lentos no son culpa del relleno (ya se solto)
            Compara(4); PintaAlTope = true; long t3 = t2 + 3 * ReintentoMs; for (int i = 0; i < 40; i++) Late(true, t3 + i * 1000); PintaAlTope = false;
            es(!TarjetaNoPuede && RocolaOsRelleno.Andando == 0, "caliente y lenta: no se le echa la culpa a «Maximo»");
            Late(false, t3 + 40000 + ReposoMs); es(espera(() => RocolaOsRelleno.Andando == Environment.ProcessorCount), "y ya fria, a los 20 min, vuelve"); Compara(-1); reposoHasta = 0;
            // una caida: otra rocola devuelve lo de antes
            RocolaOs.PonAjuste(RocolaOsProcesadorParejo.Clave, ""); RocolaOs.PonAjuste(ClaveTarjeta, ""); RocolaOs.PonAjuste(ClaveFijo, "");
            es(File.Exists(Guardado), "lo de antes esta apuntado en RUN"); lock (cerrojo) { pedido = hecho = -1; }
            Late(false, 5000); es(esta("auto", "1", "3700000", S) && espera(() => !File.Exists(Guardado)), "la rocola que abre despues de una caida, con todo en 0, lo devuelve");
            // no se deja
            File.Delete(dpm); Compara(5); es(espera(() => Problema.Length > 0) && RocolaOsRelleno.Andando >= 0, "sin ese archivo: lo dice (" + Problema + ")"); Compara(-1); espera(() => RocolaOsRelleno.Andando == 0);
            // el relleno que no abre
            Environment.SetEnvironmentVariable("ROCOLA_RELLENO_PROGRAMA", "/bin/false"); Compara(3); es(espera(() => RocolaOsRelleno.NoSePudo), "un relleno que no anda: tres intentos y se deja"); Compara(-1);
            Environment.SetEnvironmentVariable("ROCOLA_RELLENO_PROGRAMA", null); Compara(3); es(espera(() => RocolaOsRelleno.Andando == 1), "y al volver a elegirlo se intenta otra vez");
            RocolaOsRelleno.Cierra(); es(espera(() => RocolaOsRelleno.Andando == 0), "al cerrar: se acaba"); Cierra(); es(esta2(sata, S), "y todo queda como estaba");
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static bool esta2(string a, string v) { return Lee(a) == v; }
    }
}
