// LA TRAZA DE LA MEMORIA POR CUADRO (la 55, B12, encargo MC): HERRAMIENTA SOLO DE PRUEBA. Con ROCOLA_MEMCUADRO_TRAZA=1 (nunca en la rocola
// normal: sin la variable no se arma nada) un EventListener del GC de .NET apunta el AllocationTick (un evento cada ~100 KB que pide un hilo, con el
// tipo del objeto que cruzo el umbral) SOLO del hilo de la pantalla y lo cuenta por tipo y por escena; cada 60 s y al cerrar escribe la tabla en
// «$ROCOLA_RUN/memcuadro-traza.txt» (o la salida de errores). Sirve para saber QUE tipo se pide en cada escena; la medida «memoria-cuadro»
// (RocolaOs.MemoriaCuadro.cs) dice CUANTO. Ademas ROCOLA_MEMCUADRO_PARTES=1 deja que el compositor apunte lo que pide cada tramo del cuadro
// (MemoriaCuadroTraza.Parte): ver los puntos que lo llaman.
using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal sealed class RocolaOsMemoriaCuadroTraza : EventListener
    {
        internal static RocolaOsMemoriaCuadroTraza Actual;
        [DllImport("libc", EntryPoint = "gettid")] private static extern int Gettid();
        private static int tidPantalla;
        private static readonly object cerrojo = new object();
        private static readonly Dictionary<string, long> porTipo = new Dictionary<string, long>();
        private static readonly Dictionary<string, long> cuentaTipo = new Dictionary<string, long>();
        private static long ultimaEscritura;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            Pedida = Environment.GetEnvironmentVariable("ROCOLA_MEMCUADRO_TRAZA") == "1";
        }
        internal static bool Pedida;

        // el hilo de la pantalla lo avisa en su primer cuadro
        internal static void EsteEsLaPantalla() { tidPantalla = Gettid(); if (Actual == null) Actual = new RocolaOsMemoriaCuadroTraza(); }

        protected override void OnEventSourceCreated(EventSource es)
        {
            if (es.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(es, EventLevel.Verbose, (EventKeywords)0x1);
        }
        protected override void OnEventWritten(EventWrittenEventArgs e)
        {
            lock (cerrojo) { string n = "evento:" + e.EventName + " tid" + (((long)e.OSThreadId == tidPantalla) ? "=pantalla" : ""); long vv; cuentaTipo.TryGetValue(n, out vv); cuentaTipo[n] = vv + 1; porTipo[n] = 0; }
            if (e.EventName == null || !e.EventName.StartsWith("GCAllocationTick")) return;
            if (tidPantalla == 0 || (long)e.OSThreadId != tidPantalla) return;
            string tipo = "?"; long cuanto = 100000;
            for (int i = 0; i < e.PayloadNames.Count; i++)
            {
                string n = e.PayloadNames[i];
                if (n == "TypeName") tipo = e.Payload[i] as string ?? "?";
                else if (n == "AllocationAmount64") { try { cuanto = Convert.ToInt64(e.Payload[i], CultureInfo.InvariantCulture); } catch { } }
            }
            string escena = RocolaOsMemoriaCuadro.EscenaDeAhora;
            string k = escena + "\t" + tipo;
            lock (cerrojo)
            {
                long v; porTipo.TryGetValue(k, out v); porTipo[k] = v + cuanto;
                cuentaTipo.TryGetValue(k, out v); cuentaTipo[k] = v + 1;
            }
        }

        internal static void Escribe()
        {
            if (Actual == null) return;
            StringBuilder sb = new StringBuilder();
            lock (cerrojo)
            {
                List<KeyValuePair<string, long>> l = new List<KeyValuePair<string, long>>(porTipo);
                l.Sort((a, b) => b.Value.CompareTo(a.Value));
                foreach (KeyValuePair<string, long> p in l)
                    sb.Append(p.Key).Append('\t').Append(p.Value.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(cuentaTipo[p.Key].ToString(CultureInfo.InvariantCulture)).Append('\n');
            }
            string run = Environment.GetEnvironmentVariable("ROCOLA_RUN");
            try { File.WriteAllText(string.IsNullOrEmpty(run) ? "/tmp/memcuadro-traza.txt" : Path.Combine(run, "memcuadro-traza.txt"), "escena\ttipo\tbytes_muestreados\tticks\n" + sb); } catch { }
        }
        internal static void Late(long ahoraMs)
        {
            if (Actual == null) return;
            if (ahoraMs - ultimaEscritura > 20000) { ultimaEscritura = ahoraMs; Escribe(); }
        }
    }
}
