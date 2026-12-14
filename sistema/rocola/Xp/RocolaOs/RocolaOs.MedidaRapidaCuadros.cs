// ROCOLA OS (la 55, encargo MR): SOLO PARA LAS PRUEBAS, los tiempos de cada cuadro mientras se prepara una cancion (¿la medida rapida le quita
// cuadros a la pantalla?). Con ROCOLA_MR_CUADROS=ARCHIVO (sin ella no hace nada: ni se engancha): antes de cada cuadro (Anfitrion.AlComponer, en el hilo
// de la pantalla, encadenado a lo que ya hubiera) apunta la hora en un arreglo ya reservado (sin memoria por cuadro) y al cerrarse escribe un renglon por
// cuadro («C ms») y las horas en que empezo y acabo cada espera de una cancion sin medir («R ms_inicio ms_fin»: la medida rapida, o la espera de P10
// sin ella), en ms desde el arranque. Va con la funcion de prueba «mr-cuadros» (solo con ROCOLA_OS=lista que la nombre).
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMrCuadros()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "mr-cuadros",
                Que = "solo para las pruebas de la medida rapida: los tiempos de cada cuadro (ROCOLA_MR_CUADROS=archivo)",
                DeFabrica = false, SoloEnLaLista = true,
                Arranca = f => RocolaOsMrCuadros.Arranca(),
                AlCerrar = (f, r) => RocolaOsMrCuadros.Escribe(),
            });
        }
    }

    internal static class RocolaOsMrCuadros
    {
        private static string archivo;
        private static long[] cuadros, rapidas;
        private static int n, nr;
        private static long t0;
        private static Action previo;
        internal static bool Activo { get { return archivo != null; } }
        internal static void Arranca()
        {
            string a = Environment.GetEnvironmentVariable("ROCOLA_MR_CUADROS");
            if (string.IsNullOrEmpty(a) || archivo != null) return;
            cuadros = new long[1 << 18]; rapidas = new long[256];
            t0 = Stopwatch.GetTimestamp();
            previo = Anfitrion.AlComponer;
            Anfitrion.AlComponer = Cuadro;
            archivo = a;
        }
        private static void Cuadro()
        {
            Action p = previo; if (p != null) p();
            int i = n; if (i < cuadros.Length) { cuadros[i] = Stopwatch.GetTimestamp(); n = i + 1; }
        }
        // (el hilo que abre: al empezar y al acabar cada medida rapida)
        internal static void Rapida(bool empieza)
        {
            if (archivo == null) return;
            int i = Interlocked.Increment(ref nr) - 1;
            if (i < rapidas.Length) rapidas[i] = Stopwatch.GetTimestamp();
        }
        private static string Ms(long t) { return ((t - t0) * 1000.0 / Stopwatch.Frequency).ToString("0.000", CultureInfo.InvariantCulture); }
        internal static void Escribe()
        {
            if (archivo == null) return;
            try
            {
                StringBuilder sb = new StringBuilder(n * 12 + 256);
                int k = Math.Min(n, cuadros.Length);
                for (int i = 0; i < k; i++) sb.Append("C ").Append(Ms(cuadros[i])).Append('\n');
                int m = Math.Min(Volatile.Read(ref nr), rapidas.Length);
                for (int i = 0; i + 1 < m; i += 2) sb.Append("R ").Append(Ms(rapidas[i])).Append(' ').Append(Ms(rapidas[i + 1])).Append('\n');
                File.WriteAllText(archivo, sb.ToString());
            }
            catch { }
        }
    }
}
