// (la 55, PG; pruebas: el banco) LA RAM QUE VE EL TOPE DE PORTADAS EN MEMORIA. XP guarda en memoria hasta 1 000 portadas en una maquina de 3,5 GB o mas y
// 220 en una mas chica (Form1.TopeDePortadasPara). La maquina de las pruebas tiene 16 GB y el bar 2 442 MB para Linux: el banco guardaba 1 000 portadas de
// 256 KB que el bar no tiene (la revision R2, MEMORIA-R2-5 y -6). Con ROCOLA_RAM_MB=N (un entero de 64 o mas) el tope se decide como si la maquina tuviera
// N MB; sin la variable (en el bar), con la RAM de verdad: lo de siempre. Solo lo usa ese tope (gancho g1201 en Codigo/Form1.cs).
using System;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        private static ulong RocolaOsRamDePrueba(ulong ramMb)
        {
            ulong n; string v = Environment.GetEnvironmentVariable("ROCOLA_RAM_MB");
            if (!string.IsNullOrEmpty(v) && ulong.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 64) return n;
            return ramMb;
        }
    }
}
