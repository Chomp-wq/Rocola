// rocola-xp --claves: todas las claves de rocola_os.txt, una por renglon, separadas por tabulador:
//   nombre, de fabrica, que valores valen, que hace
// (con hilos: espera a que TODAS las funciones hayan registrado las suyas)
// La usan las baterias (Pruebas/RocolaOs/claves/) para apagar TODO lo nuevo de una version y comprobar que asi queda como la anterior.
using System;

namespace Rocola
{
    internal static class RocolaOsClavesLista
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--claves", Corre); }
        private static int Corre(string[] a)
        {
            foreach (string n in RocolaOs.NombresDeClaves())
            {
                RocolaOsClave c = RocolaOs.ClaveDe(n);
                Console.WriteLine(n + "\t" + c.DeFabrica.Replace('\t', ' ') + "\t" + c.Tipo + "\t" + (c.Que ?? "").Replace('\t', ' ').Replace('\n', ' '));
            }
            return 0;
        }
    }
}
