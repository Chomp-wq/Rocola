// (la 59, «Mas viva», viva_letra) Le dice a Nativo/LetraNueva.cs si va la letra nueva. Se pregunta una vez, al escribir el primer texto:
// cambiar el interruptor vale al volver a abrir la rocola (lo horneado con la otra letra no se rehace).
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsVivaLetra
    {
        internal static bool Puesta() { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsViva.F) && RocolaOs.AjusteSiNo("viva_letra"); }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { Rocola.Nativo.LetraNueva.Pregunta = Puesta; }
    }
}
