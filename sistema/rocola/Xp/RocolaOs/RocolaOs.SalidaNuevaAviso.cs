// LOS AVISOS DE ATRASO FALSOS AL EMPEZAR CADA CANCION (la 59, rendimiento; bitacora del bar: 65 en una noche). La salida llena la tarjeta de
// golpe al arrancar, y la relectura siguiente llega un colchon despues (~300 ms): XP la contaba como un aviso tardio de la salida y el registro de
// errores se llenaba. Los ganchos g1820 y g1821 (Codigo/SalidaSonido.cs) piden aqui el atraso que cuenta para el AVISO; lo que recibe el perfil
// de latencia no cambia (ni el margen, ni la aurora, ni el sonido). `rocola-xp --prueba-aviso-rafaga` lo comprueba con una fuente fingida.
using System;
using System.Globalization;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static partial class SalidaNueva
    {
        internal static int ColchonDePrueba;   // (solo la prueba: como si la salida nueva sonara con este colchon)
        // 'bloques': los pedidos de la salida desde que empezo esta cancion (los de la rafaga son latencia / 50; el siguiente es la primera relectura)
        internal static double AtrasoParaAviso(double atraso, int bloques, int latencia)
        {
            int colchon = ColchonDePrueba > 0 ? ColchonDePrueba : (Va ? RetrasoTarjetaMs : 0);
            return bloques <= latencia / 50 + 1 ? Math.Max(0, atraso - colchon) : atraso;
        }
    }

    internal static class RocolaOsPruebaAvisoRafaga
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-aviso-rafaga", Corre); }
        private sealed class Muda : ISampleProvider
        {
            public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
            public int Read(Span<float> d) { d.Clear(); return d.Length; }
        }
        private static int bien, mal;
        private static void Es(bool ok, string que, string dato) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + "  (" + dato + ")"); }
        // una salida de 300 ms con 6 bloques de 50 ms: la rafaga, la primera relectura 'espera' ms despues y otras; 'pausa' ms a la mitad
        private static FuenteLatenciaAudio Toca(int espera, int pausa)
        {
            FuenteLatenciaAudio f = new FuenteLatenciaAudio(new Muda(), new PerfilLatenciaAudio(false), 300, true);
            float[] b = new float[2205 * 2];
            for (int i = 0; i < 6; i++) f.Read(b, 0, b.Length);
            Thread.Sleep(espera); f.Read(b, 0, b.Length);
            for (int i = 0; i < 4; i++) { Thread.Sleep(40); f.Read(b, 0, b.Length); }
            if (pausa > 0) { Thread.Sleep(pausa); f.Read(b, 0, b.Length); }
            return f;
        }
        private static int Corre(string[] a)
        {
            bien = mal = 0;
            SalidaNueva.ColchonDePrueba = 300;
            FuenteLatenciaAudio f = Toca(350, 0);
            Es(f.Atrasos == 0, "la relectura de despues de la rafaga (350 ms) no es un aviso", "avisos=" + f.Atrasos);
            f = Toca(750, 0);
            Es(f.Atrasos == 1 && f.MaxAtrasoMs >= 350 && f.MaxAtrasoMs < 600, "un atraso de verdad ahi (750 ms) si se apunta, sin el colchon", "avisos=" + f.Atrasos + " peor=" + f.MaxAtrasoMs);
            f = Toca(350, 500);
            Es(f.Atrasos == 1 && f.MaxAtrasoMs >= 420 && f.MaxAtrasoMs < 700, "una pausa de 500 ms a media cancion se apunta como siempre", "avisos=" + f.Atrasos + " peor=" + f.MaxAtrasoMs);
            SalidaNueva.ColchonDePrueba = 0;
            f = Toca(350, 0);
            Es(SalidaNueva.Va || (f.Atrasos == 1 && f.MaxAtrasoMs >= 270), "sin la salida nueva, como XP", "avisos=" + f.Atrasos + " peor=" + f.MaxAtrasoMs);
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
