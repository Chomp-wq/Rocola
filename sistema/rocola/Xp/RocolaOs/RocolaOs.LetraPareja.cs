// LA LETRA DE LA SIGUIENTE, POCO A POCO (duo-picos, 31-12-2026; el dueno: «Quiero trabajo parejo, no solo poco»). Al empezar cada cancion, el hilo «letra_alinea»
// se pone a preparar la letra de la SIGUIENTE de la fila: decodifica el MP3 entero de un jalon (una o dos veces), con un nucleo al 100 %, mientras la rocola
// esta casi descansando. Esa letra se necesita hasta que acabe la que suena: ahora trabaja un pedacito y descansa, y ocupa un 10 % de un nucleo.
//   letra_pareja = 1: asi     0 (DE FABRICA): de un jalon, como en la 68
// APAGADA porque SOLA NO GANA (medido con NativeAOT y 2 nucleos: 12 subidas de golpe por cancion contra 11): lo que manda es la IA, que trabaja en golpes de 200 ms.
// Va junto con el cambio de Letra/src/uso.rs (PEDAZO de 200 a 2 ms): con los dos, casi no quedan subidas de golpe. Los numeros: INFORME-DUO.md.
// SIN PRISA NO QUIERE DECIR TARDE: en cuanto la siguiente empieza a sonar, o si a la que suena le falta menos de un minuto, va a toda velocidad como siempre. Lo que ya suena
// nunca espera (lo descansado no se recupera: si la saltan en los primeros segundos, la letra de la nueva se acomoda un poco despues). Lo que sale es lo mismo, cifra por cifra: solo cambia cuando se trabaja.
// NO reparte lo de la IA (`rocola-letra`, otro proceso): sus descansos son suyos (Letra/src/uso.rs).
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLetraPareja
    {
        internal const string Clave = "letra_pareja";
        internal const double FaltaMinS = 60;   // con menos que esto de la que suena, deprisa
        internal static bool? PruebaVa;
        internal static bool Va { get { return PruebaVa ?? RocolaOs.Encendida(Clave); } }

        private static long acabaMs;   // cuando acaba lo que suena (Environment.TickCount64); 0: no se sabe
        // (el latido, 1 s) lo que le falta a lo que suena; menos de 0: no se sabe
        internal static void Falta(double s) { Volatile.Write(ref acabaMs, s < 0 ? 0 : Environment.TickCount64 + (long)(s * 1000)); }
        internal static bool HayTiempo { get { long a = Volatile.Read(ref acabaMs); return a != 0 && a - Environment.TickCount64 >= (long)(FaltaMinS * 1000); } }

        internal static long Descansos, DescansoMs;   // (las pruebas y la bitacora)

        // EL PASO de un trabajo: se llama despues de cada pedacito (en su mismo hilo); descansa lo que toque si no hay prisa
        internal sealed class Paso
        {
            private readonly Func<bool> prisa; private long marca;
            internal Paso(Func<bool> prisa) { this.prisa = prisa; marca = Form1.RocolaOsProcesadorHiloNs(); }
            internal void Respira()
            {
                long t = Form1.RocolaOsProcesadorHiloNs(); double us = (t - marca) / 1000.0; marca = t;
                if (us < 50 || !Va || !HayTiempo || prisa()) return;
                int ms = RocolaOsCuentasParejas.Descanso(us); if (ms <= 0) return;
                Interlocked.Increment(ref Descansos); Interlocked.Add(ref DescansoMs, ms);
                Thread.Sleep(ms);
                marca = Form1.RocolaOsProcesadorHiloNs();
            }
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Clave, DeFabrica = false,
                Que = "la letra de la siguiente cancion se prepara poco a poco (1) o de un jalon al empezar la que suena (0): menos subidas de golpe del procesador",
            });
            RocolaOsOrdenes.Si("--prueba-letra-pareja", RocolaOsLetraParejaPrueba.Corre);
        }
    }
}
