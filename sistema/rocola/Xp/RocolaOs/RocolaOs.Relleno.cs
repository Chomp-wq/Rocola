// EL RELLENO (la 69, 31-12-2026; el dueno: «si el procesador trabaja a un ritmo constante sin fluctuaciones, el ruido eléctrico disminuye»). Medido aqui con la
// rocola entera: el procesador trabaja 2 ms y descansa 14, sesenta veces por segundo, y eso sube y baja justo en lo que se oye (60, 120, 180 Hz...). Con un
// programita que ocupa los ratos libres de cada nucleo, la carga no se mueve. Es `rocola-letra --relleno N` (Letra/src/relleno.rs): otro proceso, en
// SCHED_IDLE, que cede al instante; dentro de la rocola no puede ir porque la limpieza de memoria tendria que esperar a un hilo que nunca tiene turno.
// Lo abre y lo cuida un hilo propio que no se acaba mientras el vive (el nucleo mata al hijo cuando muere el HILO que lo abrio: PR_SET_PDEATHSIG).
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsRelleno
    {
        private static readonly object cerrojo = new object();
        private static int quiere; private static bool cerrado; private static Process vivo; private static Thread cuida; private static int andando, fallas;
        internal static int Andando { get { return Volatile.Read(ref andando); } }
        internal static bool NoSePudo { get { return Volatile.Read(ref fallas) >= FallasMax; } }
        private const int FallasMax = 3;

        // (desde el latido, cada segundo) cuantos nucleos se quieren ocupados
        internal static void Quiere(int n)
        {
            lock (cerrojo)
            {
                if (cerrado || n == quiere) return;
                quiere = n; fallas = 0;
                Mata(vivo);   // (el hilo lo ve salir y abre el nuevo, o se acaba)
                if (n > 0 && cuida == null) cuida = RocolaOs.Hilo("procesador-parejo:relleno", Cuida);
            }
        }
        internal static void Cierra() { lock (cerrojo) { cerrado = true; quiere = 0; Mata(vivo); } }
        internal static void PruebaAbre() { lock (cerrojo) cerrado = false; }
        private static void Mata(Process p) { if (p != null) try { p.Kill(); } catch { } }

        private static void Cuida()
        {
            while (true)
            {
                int n;
                lock (cerrojo) { n = quiere; if (n == 0 || fallas >= FallasMax) { cuida = null; return; } }
                long t0 = Environment.TickCount64; string mal = null, mio = null;
                try
                {
                    string p = Environment.GetEnvironmentVariable("ROCOLA_RELLENO_PROGRAMA");
                    if (p == null)
                    {
                        if (!RocolaOsLetraIa.Procesador("/proc/cpuinfo")) mal = "este procesador no tiene AVX y FMA";
                        else if ((p = RocolaOsLetraIa.Saca(RocolaOs.Run("rocola-relleno"))) == null) mal = "este programa se compilo sin rocola-letra"; else mio = p;   // (su copia: la IA saca y borra la suya)
                    }
                    if (mal == null)
                        using (Process x = new Process())
                        {
                            x.StartInfo = new ProcessStartInfo(p) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, CreateNoWindow = true };
                            x.StartInfo.ArgumentList.Add("--relleno"); x.StartInfo.ArgumentList.Add(n.ToString(CultureInfo.InvariantCulture));
                            for (int i = 0; ; i++)
                                try { x.Start(); break; }
                                catch (Win32Exception ex) when (ex.NativeErrorCode == 26 && i < 5) { Thread.Sleep(50); }   // («Text file busy»: otro hilo lo esta abriendo recien escrito)
                            if (mio != null) try { File.Delete(mio); } catch { }   // (lo que corre sigue corriendo)
                            try
                            {
                                lock (cerrojo) { vivo = x; if (quiere != n) Mata(x); }
                                string r = x.StandardOutput.ReadLine();
                                if (r != null && r.StartsWith("relleno ", StringComparison.Ordinal))
                                {
                                    Volatile.Write(ref andando, n);
                                    RocolaOs.Apunta(RocolaOsProcesadorParejo.Clave, "relleno: " + n + (n == 1 ? " nucleo siempre ocupado" : " nucleos siempre ocupados") + " (cede en cuanto alguien lo necesita)");
                                }
                                x.WaitForExit();
                            }
                            finally { lock (cerrojo) vivo = null; Volatile.Write(ref andando, 0); }
                            if (Environment.TickCount64 - t0 < 60000) mal = "se cerro solo (codigo " + x.ExitCode + ")"; else mal = "";
                        }
                }
                catch (Exception ex) { mal = ex.GetType().Name + ": " + ex.Message; }
                bool insiste;
                lock (cerrojo)
                {
                    if (quiere != n) continue;   // (lo cerro la rocola: no es una falla)
                    if (mal.Length > 0) fallas++; else fallas = 1;
                    insiste = fallas < FallasMax;
                }
                RocolaOs.Apunta(RocolaOsProcesadorParejo.Clave, "el relleno no sigue: " + (mal.Length > 0 ? mal : "se cerro solo") + (insiste ? "; se intenta otra vez" : "; se queda sin el hasta que se cambie el ajuste"));
                if (insiste) Thread.Sleep(1000);
            }
        }
    }
}
