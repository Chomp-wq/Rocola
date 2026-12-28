// (la 65) Le dice a Nativo/LetraRepuesto.cs si va la letra de repuesto (coreano, japones, chino, emojis... en vez de cuadritos). Clave
// «letra_repuesto» (rocola_os.txt), encendida de fabrica; con 0, o sin ROCOLA_OS, como antes. Se pregunta una vez: cambiarla vale al reabrir.
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsLetraRepuesto
    {
        internal const string Funcion = "letra_repuesto";
        internal static bool Puesta() { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "los nombres en coreano, japonés, chino o con emojis salen con sus letras y no con cuadritos (la 65)",
                DeFabrica = true,
            });
            Rocola.Nativo.LetraRepuesto.Pregunta = Puesta;
        }
    }
}
