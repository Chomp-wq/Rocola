// LAS CUENTAS DE TODA LA BIBLIOTECA, POCO A POCO (duo-picos, 31-12-2026; el dueno: «Quiero trabajo parejo, no solo poco»). Cada cancion de Spotify deja su medida al acabar, y con eso, JUSTO
// al empezar la que sigue, un hilo de fondo vuelve a contar LO TIPICO de toda la biblioteca medida (40 medianas de las 118 000 del bar) con un nucleo al 100 %. Igual las parejas A y B, y
// lo aprendido (cada minuto, si algo cambio). Nadie espera esas cuentas: mientras salen se usa la de antes, que es como ya estaba hecho. Ahora trabajan un pedacito y descansan.
//   cuentas_parejas = 1 (de fabrica): al 10 % de un nucleo     0: de un jalon, como en la 68
// Los numeros que salen son los mismos bit a bit. La PRIMERA cuenta, la que si se espera, va a toda velocidad como siempre (solo descansa el hilo que llamo a Empieza).
using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsCuentasParejas
    {
        internal const string Clave = "cuentas_parejas";
        internal const int Uso = 10;   // por ciento de un nucleo
        internal static bool? PruebaVa;
        internal static bool Va { get { return PruebaVa ?? RocolaOs.Encendida(Clave); } }

        // lo que toca descansar tras trabajar `us` microsegundos
        internal static int Descanso(double us) { return us <= 0 ? 0 : (int)Math.Min(100, Math.Ceiling(us * (100 - Uso) / Uso / 1000)); }

        [ThreadStatic] private static long marca;   // el procesador de ESTE hilo al acabar el ultimo descanso (ns); 0: este hilo no descansa
        internal static long Descansos;             // (las pruebas)
        // al principio del hilo de fondo (un hilo nuevo por cuenta, que muere al acabar: no hay que quitar la marca)
        internal static void Empieza() { marca = Va ? Math.Max(1, Form1.RocolaOsProcesadorHiloNs()) : 0; }
        // entre pedacito y pedacito
        internal static void Respira()
        {
            if (marca == 0) return;
            double us = (Form1.RocolaOsProcesadorHiloNs() - marca) / 1000.0;
            if (us < 300) return;
            Interlocked.Increment(ref Descansos);
            Thread.Sleep(Descanso(us));
            marca = Math.Max(1, Form1.RocolaOsProcesadorHiloNs());
        }
        // lo mismo desde un bucle por cancion: mira el reloj una de cada 256
        internal static void Respira(int n) { if ((n & 255) == 0) Respira(); }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Clave, DeFabrica = true,
                Que = "las cuentas de fondo de toda la biblioteca medida (lo tipico, las parejas A y B, lo aprendido) van poco a poco (1) o de un jalon al empezar la cancion (0)",
            });
            RocolaOsOrdenes.ConHilos("--prueba-cuentas-parejas", Form1.RocolaOsPruebaCuentasParejas);
        }
    }
}
