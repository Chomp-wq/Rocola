// (la 55, CL, parte (e)) EL TOPE DE PORTADAS EN MEMORIA QUE SIGUE A LA MEMORIA QUE DE VERDAD HAY. XP guarda en memoria 1 000 portadas (unos 266 MB) en
// una maquina de 3,5 GB o mas y 220 (unos 67 MB) en una mas chica (Form1.TopeDePortadasPara): un salto. En el bar Linux ve 2 442 MB (el BIOS sin el
// «Memory Hole Remapping»); si el dueno lo activa, veria unos 3,3-3,4 GB y XP seguiria en 220. Aqui (gancho g1313), con Rocola OS, una cuenta continua
// con la memoria total que ve Linux (MemTotal de /proc/meminfo, lo que ya le pasa XP: Equipo.Memoria): 220 hasta 2,5 GB (el bar de hoy queda IGUAL, con
// margen por si el nucleo ve unos MB mas o menos), 1 000 desde 3,5 GB (igual que XP) y entre los dos una recta. Con 64 bits (en 32, lo de XP: 220).
//   2 442 MB (el bar hoy) -> 220    3 300 MB -> 834    3 400 MB -> 917    3 500 MB o mas -> 1 000
// Sin Rocola OS, lo de XP tal cual.
using System;

namespace Rocola
{
    public partial class Form1
    {
        internal const ulong RocolaOsTopeDesdeMb = 2560, RocolaOsTopeHastaMb = 3500;
        internal const int RocolaOsTopeMin = 220, RocolaOsTopeMax = 1000;
        private static int RocolaOsTopePortadas(ulong ramMb)
        {
            if (!RocolaOs.Activo) return (IntPtr.Size >= 8 && ramMb >= 3500) ? 1000 : 220;   // lo de XP
            return RocolaOsTopePortadasCuenta(ramMb, IntPtr.Size >= 8);
        }
        internal static int RocolaOsTopePortadasCuenta(ulong ramMb, bool de64)
        {
            if (!de64 || ramMb <= RocolaOsTopeDesdeMb) return RocolaOsTopeMin;
            if (ramMb >= RocolaOsTopeHastaMb) return RocolaOsTopeMax;
            return RocolaOsTopeMin + (int)((ramMb - RocolaOsTopeDesdeMb) * (ulong)(RocolaOsTopeMax - RocolaOsTopeMin) / (RocolaOsTopeHastaMb - RocolaOsTopeDesdeMb));
        }
    }
}
