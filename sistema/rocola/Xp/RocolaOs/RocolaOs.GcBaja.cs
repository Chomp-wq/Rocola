// ROCOLA OS (la 53, A2; PLAN_53_MEMORIA.md): «LAS RECOLECCIONES GRANDES, FUERA DE CUANDO ALGUIEN ELIGE» DE VERDAD CON LA LIMPIEZA DE SERVIDOR.
// XP (Codigo/Optimizaciones.cs, 24-10-2026) pide GCLatencyMode.LowLatency mientras alguien elige (un boton hace menos de 10 s o el diagnostico), con topes de
// 5 min y 128 MB. Desde la 49 la rocola usa la limpieza de memoria DE SERVIDOR (RocolaXp.csproj: ServerGarbageCollection, por los cortes del sonido), y esa
// IGNORA LowLatency (el GC solo lo acepta con la de estacion): el seguro no hacia nada y la limpieza grande que para TODO el programa podia caer a media tecla.
// Con la de servidor (y la de fondo, ConcurrentGarbageCollection) se pide SustainedLowLatency: las limpiezas grandes que paran todo esperan; las de fondo
// (generacion 2 en paralelo) y las chicas siguen. Con DOTNET_gcServer=0 (la de estacion), LowLatency como antes. Los topes de XP no cambian.
// No cambia nada de lo que se ve ni de lo que suena: solo cuando la limpieza para el programa. Automatico, sin interruptor.
//   rocola-xp --prueba-gc-baja   pide el modo como lo pide XP, lo vuelve a leer (que el GC lo tomo) y lo deja como estaba
//                                (y, de paso, A6 y A7: el tope del recorte de /run segun la memoria y los hilos de portadas segun los nucleos)
using System;
using System.Runtime;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        // g940: el modo «baja» que XP pide al elegir
        internal static GCLatencyMode RocolaOsLatenciaBaja()
        {
            return GCSettings.IsServerGC ? GCLatencyMode.SustainedLowLatency : GCLatencyMode.LowLatency;
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaGcBaja() { RocolaOsOrdenes.Si("--prueba-gc-baja", RocolaOsPruebaGcBaja); }

        private static int RocolaOsPruebaGcBaja(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = delegate (string q, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + q); if (ok) bien++; else mal++; };
            GCLatencyMode antes = GCSettings.LatencyMode;
            Console.WriteLine("limpieza de memoria: " + (GCSettings.IsServerGC ? "de servidor" : "de estacion") + ", modo de antes " + antes);
            int previo; bool leido = LeeLatenciaGc(out previo);
            si("XP lee el modo de antes (" + (GCLatencyMode)previo + ")", leido && previo == (int)antes);
            // lo de antes (la 52): LowLatency tal cual
            GCSettings.LatencyMode = GCLatencyMode.LowLatency;
            GCLatencyMode conLow = GCSettings.LatencyMode;
            Console.WriteLine("      la 52 pedia LowLatency y quedaba: " + conLow);
            GCSettings.LatencyMode = antes;
            // lo de ahora: el camino de XP (PonLatenciaGc(-1), g940)
            bool puso = PonLatenciaGc(-1);
            GCLatencyMode ahora = GCSettings.LatencyMode;
            Console.WriteLine("      la 53 pide " + RocolaOsLatenciaBaja() + " y queda: " + ahora);
            si("el modo «baja» queda puesto de verdad (" + ahora + ")", puso && ahora == RocolaOsLatenciaBaja());
            if (GCSettings.IsServerGC) si("con la de servidor es SustainedLowLatency (la de la 52 no se tomaba: " + conLow + ")", ahora == GCLatencyMode.SustainedLowLatency);
            else si("con la de estacion es LowLatency, como antes", ahora == GCLatencyMode.LowLatency && conLow == GCLatencyMode.LowLatency);
            // y vuelve como estaba (QuitaGcBaja pone el de antes por su numero)
            bool quito = PonLatenciaGc(previo);
            si("al dejar de elegir vuelve al de antes (" + GCSettings.LatencyMode + ")", quito && GCSettings.LatencyMode == antes);
            // una limpieza chica y una grande con el modo puesto no truenan
            PonLatenciaGc(-1);
            byte[][] basura = new byte[64][]; for (int i = 0; i < basura.Length; i++) basura[i] = new byte[200000];
            GC.Collect(0); GC.Collect(2, GCCollectionMode.Optimized, false);
            si("con el modo puesto se puede limpiar (gen0 " + GC.CollectionCount(0) + ", gen2 " + GC.CollectionCount(2) + ")", basura[63].Length == 200000);
            PonLatenciaGc(previo);
            // (A6) el tope del recorte de /run de Spotify segun /proc/meminfo; (A7) los hilos de portadas segun los nucleos
            const long MB = 1024L * 1024, GBkb = 1024L * 1024;
            si("A6: el A4 (2 442 MB en total) recorta a 60 MB", RocolaOsSpotifyCatalogoRecorte.TopeSegunMemoria(2442L * 1024, 900L * 1024) == 60 * MB);
            si("A6: con 8 GB y mucha disponible, 150 MB como antes", RocolaOsSpotifyCatalogoRecorte.TopeSegunMemoria(8 * GBkb, 4 * GBkb) == 150 * MB);
            si("A6: con 8 GB pero menos de 512 MB disponibles, 60 MB", RocolaOsSpotifyCatalogoRecorte.TopeSegunMemoria(8 * GBkb, 400L * 1024) == 60 * MB);
            si("A6: sin poder leer la memoria (-1), 150 MB como antes", RocolaOsSpotifyCatalogoRecorte.TopeSegunMemoria(-1, -1) == 150 * MB);
            long memT, memD; RocolaOsSpotifyCatalogoRecorte.LeeMemoria(out memT, out memD);
            si("A6: /proc/meminfo se lee (total " + memT / 1024 + " MB, disponible " + memD / 1024 + " MB; tope aqui " + RocolaOsSpotifyCatalogoRecorte.TopeSegunMemoria(memT, memD) / MB + " MB)", memT > 0 && memD >= 0);
            si("A6: el recorte va cada 10 min", RocolaOsSpotifyCatalogoRecorte.CadaMs == 600000);
            int nuc = Environment.ProcessorCount;
            si("A7: con " + nuc + " nucleos, " + RocolaOsPgPortadas.Hilos + " hilos de portadas de la pared y " + RocolaOsSpotifyCatalogoPortadas.Hilos + " de Spotify (con menos de 4: 4 y 3; con 4 o mas: 12 y 6)",
                nuc >= 4 ? RocolaOsPgPortadas.Hilos == 12 && RocolaOsSpotifyCatalogoPortadas.Hilos == 6 : RocolaOsPgPortadas.Hilos == 4 && RocolaOsSpotifyCatalogoPortadas.Hilos == 3);
            Console.WriteLine();
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
