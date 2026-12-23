// «ESTILO DEL CIELO» (la 59, el dueno, 22-12-2026): LA REGLA, sin tarjeta ni relojes, para poder probarla con tiempos inventados.
// La medida escoge solo el DETALLE del cielo nuevo, nunca el estilo: el nivel mas alto cuyo cuadro entero cabe en 60 por segundo (con margen);
// si ninguno, el ligero. Solo si ni el ligero sostiene 30, medido dos veces en ratos distintos, queda el anterior. La guardia baja el detalle con
// la misma regla. «peor» = el mayor de los dos p95 (tarjeta y procesador, que se miran aparte porque trabajan a la vez).
using System;
using System.Globalization;

namespace Rocola
{
    internal sealed class RocolaOsCnRegla
    {
        internal const float Tope60 = 15f;       // para escoger: 16,6 ms menos lo que cuesta poner el cuadro en la pantalla
        internal const float Baja60 = 16.6f;     // para la guardia: ya no llega (la holgura evita que suba y baje)
        internal const float Tope30 = 33.3f;
        internal const int SinMedir = 9, Anterior = -1;
        internal readonly int[] Medido = { SinMedir, SinMedir };   // pared, reposo: 0 ligero, 1 medio, 2 alto, -1 el anterior
        internal readonly int[] Fallos = { 0, 0 };                 // veces seguidas que ni el ligero llego a 30
        internal readonly long[] Cuando = { 0, 0 };                // (segundos) de la ultima

        // el nivel que toca: el menor de lo medido; sin medir, ligero
        internal int Nivel()
        {
            int m = Math.Min(Medido[0], Medido[1]);
            return m == SinMedir ? 0 : m;
        }
        // tras medir un nivel: vale la pena probar el de arriba
        internal static bool Sube(int nivel, float peor) { return nivel < 2 && peor <= Tope60; }
        // con los niveles medidos de abajo arriba
        internal static int Elige(float[] peor, int medidos)
        {
            if (!(peor[0] <= Tope30)) return Anterior;
            int n = 0;
            while (n + 1 < medidos && peor[n + 1] <= Tope60 && peor[n] <= Tope60) n++;
            return n;
        }
        internal bool PuedeMedir(int s, long ahora, long entre) { return Medido[s] == SinMedir && Nivel() >= 0 && (Fallos[s] == 0 || ahora - Cuando[s] >= entre); }
        internal void Medida(int s, int elegido, long ahora, long entre)
        {
            if (elegido != Anterior) { Medido[s] = elegido; Fallos[s] = 0; return; }
            if (Fallos[s] == 0) { Fallos[s] = 1; Cuando[s] = ahora; }                              // una: sigue el ligero y se vuelve a mirar
            else if (ahora - Cuando[s] >= entre) { Medido[s] = Anterior; Fallos[s] = 2; }          // dos en ratos distintos
        }
        // en uso normal: solo baja
        internal void Guardia(float peor, long ahora, long entre)
        {
            int n = Nivel();
            if (n < 0) return;
            if (n > 0) { if (peor > Baja60) Medido[0] = Medido[1] = n - 1; }
            else if (peor > Tope30) Medida(0, Anterior, ahora, entre);
            else Fallos[0] = 0;
        }
        internal void Olvida() { for (int s = 0; s < 2; s++) { Medido[s] = SinMedir; Fallos[s] = 0; Cuando[s] = 0; } }

        // cielo_nuevo_medido: «v2 1280x1024 pared reposo fallos cuando fallos cuando»
        internal void Lee(string texto, string pantalla)
        {
            Olvida();
            string[] p = (texto ?? "").Split(' ');
            if (p.Length < 8 || p[0] != "v2" || p[1] != pantalla) return;
            for (int s = 0; s < 2; s++)
            {
                if (int.TryParse(p[2 + s], out int m) && ((m >= -1 && m <= 2) || m == SinMedir)) Medido[s] = m;
                int.TryParse(p[4 + 2 * s], out Fallos[s]); long.TryParse(p[5 + 2 * s], out Cuando[s]);
            }
        }
        internal string Texto(string pantalla)
        {
            return string.Format(CultureInfo.InvariantCulture, "v2 {0} {1} {2} {3} {4} {5} {6}", pantalla, Medido[0], Medido[1], Fallos[0], Cuando[0], Fallos[1], Cuando[1]);
        }
        internal static string Nombre(int nivel) { return nivel == 0 ? "ligero" : nivel == 1 ? "medio" : nivel == 2 ? "alto" : "ninguno"; }
    }
}
