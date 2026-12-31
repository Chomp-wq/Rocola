// EL PROCESADOR DESPIERTO (la 68, 31-12-2026). El dueno oyo un ruido electrico fuerte en las bocinas con la 67 y lo encontro con el: con la rocola sola (el
// repaso midiendo la biblioteca, carga pareja) no se oia; al tocar una tecla (el repaso se pausa, 29-12-2026) empezaba, y con «Medir tu música solo con la
// rocola libre» apagado (carga pareja otra vez) se quito: «Era eso!». Lo que se oye no es cuanto trabaja el procesador sino que se DUERMA Y DESPIERTE en cada cuadro.
//   procesador_despierto = 0 (de fabrica): como siempre
//                          1: no se duerme hondo (solo el reposo ligero, el estado 1)
//                          2: no se duerme nunca (espera girando: el consumo es parejo; calienta y gasta algo mas)
//                          3 y 4 (la 69): ademas, uno o los dos nucleos trabajando en los ratos libres (RocolaOs.Relleno.cs). Con 4 la carga no sube ni baja
//   (la 69) y lo demas que cambia solo de velocidad y de corriente: `tarjeta_fija` (el reloj de la Radeon: 0 = sube y baja sola, 1 = fijo y lento, 2 = fijo y
//   rapido), `procesador_fijo` (0 = con turbo, 1 = sin turbo, 2 = sin turbo y a unas tres cuartas partes). Con cualquiera puesto, el disco tampoco se duerme.
// COMO: /dev/cpu_dma_latency del nucleo de Linux. Mientras el archivo este abierto con un numero escrito, el nucleo no usa reposos que tarden mas que eso en
// despertar; con 0, solo el estado «POLL». Al cerrarlo (o si la rocola se cae) el nucleo vuelve solo a lo de siempre. No toca la velocidad ni el turbo.
// Con el equipo muy caliente (RocolaOsTemperatura.Caliente) se suelta, y se vuelve a sujetar cuando se enfria. Al minuto de cambiarlo la bitacora dice en que
// reposos paso el tiempo: asi se sabe si en el A4 hizo efecto. NO PROBADO en el A4 (la maquina de pruebas no tiene reposos que quitar).
// Para las pruebas: ROCOLA_CPU_LATENCIA (el archivo) y ROCOLA_SYS_CPU (la carpeta de /sys).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsProcesadorParejo
    {
        internal const string Clave = "procesador_despierto";
        private static string Archivo { get { return Environment.GetEnvironmentVariable("ROCOLA_CPU_LATENCIA") ?? "/dev/cpu_dma_latency"; } }
        private static string Sys { get { return Environment.GetEnvironmentVariable("ROCOLA_SYS_CPU") ?? "/sys/devices/system/cpu"; } }

        private static FileStream abierto; private static int puesto, fallo = -1;
        private static Dictionary<string, long> antes; private static long antesMs;
        internal static int Puesto { get { return abierto != null ? puesto : 0; } }

        // (el latido, 1 s, en el hilo de la pantalla) lo que diga la clave; caliente, suelto
        internal static void Mira(int nivel, bool caliente, long ahoraMs)
        {
            int quiere = Math.Min(2, nivel);
            RocolaOsRelleno.Quiere(caliente ? 0 : nivel == 3 ? 1 : nivel >= 4 ? Environment.ProcessorCount : 0);
            if (antes != null && ahoraMs - antesMs >= 60000) { Dictionary<string, long> a = antes; antes = null; Dice("en el ultimo minuto: " + Reposos(a, Lee())); }
            int va = caliente ? 0 : quiere;
            if (va == Puesto) { if (va == 0 && quiere == 0) fallo = -1; return; }
            if (va != 0 && va == fallo) return;   // (no se pudo: no se insiste cada segundo)
            Suelta();
            if (va == 0) { Dice(quiere != 0 ? "el equipo esta muy caliente: se suelta mientras se enfria" : "apagado: el procesador descansa como siempre"); antes = Lee(); antesMs = ahoraMs; return; }
            int us = va == 2 ? 0 : Estado1();
            try
            {
                FileStream f = new FileStream(Archivo, FileMode.Open, FileAccess.Write, FileShare.ReadWrite, 0);
                try { f.Write(BitConverter.GetBytes(us), 0, 4); } catch { f.Dispose(); throw; }
                abierto = f; puesto = va; fallo = -1;
                Dice((va == 2 ? "no se duerme nunca" : "no se duerme hondo") + " (" + us.ToString(CultureInfo.InvariantCulture) + " us)");
                antes = Lee(); antesMs = ahoraMs;
            }
            catch (Exception ex) { fallo = va; Dice("no se pudo (" + ex.GetType().Name + "): se queda como siempre"); }
        }
        internal static void Suelta() { FileStream f = abierto; abierto = null; puesto = 0; if (f != null) try { f.Dispose(); } catch { } }
        private static void Dice(string s) { RocolaOs.Apunta(Clave, s); }

        // lo que tarda en despertar el reposo ligero (el estado 1); sin dato, 1 us
        private static int Estado1()
        {
            try { int v; if (int.TryParse(File.ReadAllText(Sys + "/cpu0/cpuidle/state1/latency").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out v)) return Math.Max(1, v); } catch { }
            return 1;
        }
        // el tiempo (us) en cada reposo, sumados los nucleos
        internal static Dictionary<string, long> Lee()
        {
            Dictionary<string, long> d = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int c = 0; c < Environment.ProcessorCount; c++)
                for (int e = 0; e < 10; e++)
                    try
                    {
                        string b = Sys + "/cpu" + c.ToString(CultureInfo.InvariantCulture) + "/cpuidle/state" + e.ToString(CultureInfo.InvariantCulture);
                        if (!Directory.Exists(b)) break;
                        string n = File.ReadAllText(b + "/name").Trim(); long t = long.Parse(File.ReadAllText(b + "/time").Trim(), CultureInfo.InvariantCulture), ya;
                        d[n] = (d.TryGetValue(n, out ya) ? ya : 0) + t;
                    }
                    catch { }
            return d;
        }
        internal static string Reposos(Dictionary<string, long> a, Dictionary<string, long> b)
        {
            if (b.Count == 0) return "este equipo no dice en que reposos pasa el tiempo";
            StringBuilder s = new StringBuilder();
            foreach (KeyValuePair<string, long> k in b)
            {
                long x; a.TryGetValue(k.Key, out x);
                s.Append(s.Length > 0 ? ", " : "").Append(k.Key).Append(' ').Append(((k.Value - x) / 1e6).ToString("0.0", CultureInfo.InvariantCulture)).Append(" s");
            }
            return s.ToString();
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "procesador-parejo", Que = "que el procesador no se duerma y despierte en cada cuadro (el ruido electrico de las bocinas)", DeFabrica = true, Siempre = true,
                Claves = new[] { RocolaOsClave.Entero(Clave, 0, 0, 4, true, "0 = descansa como siempre; 1 = sin el reposo hondo; 2 = no se duerme nunca (consumo parejo, calienta algo mas); 3 = y un nucleo siempre ocupado; 4 = y todos"),
                    RocolaOsClave.Entero(RocolaOsRuido.ClaveTarjeta, 0, 0, 2, true, "el reloj de la tarjeta de video: 0 = sube y baja sola; 1 = fijo y lento; 2 = fijo y rapido"),
                    RocolaOsClave.Entero(RocolaOsRuido.ClaveFijo, 0, 0, 2, true, "la velocidad del procesador: 0 = con turbo; 1 = sin turbo; 2 = sin turbo y a unas tres cuartas partes") },
                Latido = f => { RocolaOsRuido.PintaAlTope = f.RocolaOsPintaAlTope(); RocolaOsRuido.Late(); },
                Vivo = (f, sb) => sb.Append("procesador_despierto=").Append(Puesto).Append(" relleno=").Append(RocolaOsRelleno.Andando).Append(" tarjeta_fija=").Append(RocolaOsRuido.TarjetaPuesta).Append(" procesador_fijo=").Append(RocolaOsRuido.FijoPuesto).Append('\n'),
                ParaAlCerrar = r => { Suelta(); RocolaOsRelleno.Cierra(); RocolaOsRuido.Cierra(); },
            });
            RocolaOsOrdenes.Si("--prueba-procesador-parejo", Prueba);
            RocolaOsOrdenes.ConHilos("--prueba-ruido", RocolaOsRuido.Prueba);
        }

        // --prueba-procesador-parejo CARPETA : con un /sys y un archivo de mentira; si /dev/cpu_dma_latency se puede abrir, tambien con el de verdad
        private static int Prueba(string[] a)
        {
            int bien = 0, mal = 0; Action<bool, string> es = (v, q) => { if (v) bien++; else mal++; Console.WriteLine((v ? "BIEN  " : "MAL   ") + q); };
            string d = a[0], arch = Path.Combine(d, "latencia"), st = Path.Combine(d, "sys/cpu0/cpuidle/state");
            for (int i = 0; i < 3; i++) { Directory.CreateDirectory(st + i); File.WriteAllText(st + i + "/name", i == 0 ? "POLL\n" : "C" + i + "\n"); File.WriteAllText(st + i + "/time", (i * 1000000) + "\n"); File.WriteAllText(st + i + "/latency", (i * 7) + "\n"); }
            File.WriteAllBytes(arch, new byte[0]);
            Environment.SetEnvironmentVariable("ROCOLA_CPU_LATENCIA", arch); Environment.SetEnvironmentVariable("ROCOLA_SYS_CPU", Path.Combine(d, "sys"));
            Func<int> dice = () => { byte[] b = new byte[4]; using (FileStream f = new FileStream(arch, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) return f.Read(b, 0, 4) == 4 ? BitConverter.ToInt32(b, 0) : -1; };
            Mira(0, false, 0); es(Puesto == 0 && dice() == -1, "apagado: no se abre ni se escribe nada");
            Mira(1, false, 1000); es(Puesto == 1 && dice() == 7, "1: lo que tarda el reposo ligero (7 us)");
            Mira(2, false, 2000); es(Puesto == 2 && dice() == 0, "2: 0 us");
            Mira(2, true, 3000); es(Puesto == 0, "caliente: se suelta");
            Mira(2, false, 4000); es(Puesto == 2, "ya frio: se vuelve a sujetar");
            Dictionary<string, long> x = Lee(); File.WriteAllText(st + "0/time", "59000000\n");
            es(Reposos(x, Lee()) == "POLL 59.0 s, C1 0.0 s, C2 0.0 s", "dice en que reposos paso el tiempo: " + Reposos(x, Lee()));
            Mira(0, false, 5000); es(Puesto == 0, "0: se suelta");
            Environment.SetEnvironmentVariable("ROCOLA_CPU_LATENCIA", Path.Combine(d, "no-hay"));
            Mira(2, false, 6000); Mira(2, false, 7000); es(Puesto == 0 && !File.Exists(Path.Combine(d, "no-hay")), "sin el archivo del nucleo: se queda como siempre, sin crearlo");
            Mira(0, false, 8000);
            const string verdad = "/dev/cpu_dma_latency";
            Func<int> nucleo = () => { byte[] b = new byte[4]; using (FileStream f = new FileStream(verdad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 0)) return f.Read(b, 0, 4) == 4 ? BitConverter.ToInt32(b, 0) : -1; };
            int libre; try { libre = nucleo(); } catch (Exception ex) { Console.WriteLine("(el de verdad no se puede abrir aqui: " + ex.GetType().Name + ")"); libre = -1; }
            if (libre >= 0)
            {
                Environment.SetEnvironmentVariable("ROCOLA_CPU_LATENCIA", verdad);
                Mira(2, false, 9000); es(Puesto == 2 && nucleo() == 0, "el nucleo de verdad: con 2 queda en 0 us");
                Mira(0, false, 10000); es(nucleo() == libre, "y al soltarlo vuelve a lo de antes (" + libre + ")");
            }
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
