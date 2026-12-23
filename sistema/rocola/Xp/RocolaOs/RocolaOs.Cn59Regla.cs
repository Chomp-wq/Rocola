// «ESTILO DEL CIELO» (la 59, el dueno, 22-12-2026): LA REGLA, sin tarjeta ni relojes, para poder probarla con tiempos inventados.
// La medida escoge solo el DETALLE del cielo nuevo, nunca el estilo: el nivel mas alto cuyo cuadro entero cabe en 60 por segundo (con margen);
// si ninguno, el ligero. Solo si ni el ligero sostiene 30, medido dos veces en ratos distintos, queda el anterior (y otro dia se vuelve a mirar).
// La guardia baja el detalle con la misma regla, pero un tropiezo pasajero no cuenta: hacen falta tres malas seguidas, separadas (o una bajo 30
// cuadros). LO QUE BAJO PUEDE VOLVER A SUBIR: tras un buen rato se vuelve a medir el de arriba, y solo sube si cabe; cada vez que no cabe, o que
// despues de subir hay que bajarlo otra vez, se espera el doble (de 20 minutos a unas 10 horas): asi no sube y baja a cada rato.
// «peor» = el mayor de los dos p95 (tarjeta y procesador, que se miran aparte porque trabajan a la vez).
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
        internal const int MalasParaBajar = 3, VecesTope = 5;
        internal const long OtroDia = 15 * 3600;  // (segundos) lo del «anterior» se vuelve a mirar, al prender, pasado este rato
        internal readonly int[] Medido = { SinMedir, SinMedir };   // pared, reposo: 0 ligero, 1 medio, 2 alto, -1 el anterior
        internal readonly int[] Fallos = { 0, 0 };                 // veces seguidas que ni el ligero llego a 30
        internal readonly long[] Cuando = { 0, 0 };                // (segundos) de la ultima
        internal int Malas;                                        // muestras malas seguidas de la guardia (no se guarda)
        internal int Veces;                                        // cuantas veces no se pudo con el de arriba: alarga la espera
        internal long Desde;                                       // (segundos) del ultimo cambio o intento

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
            if (elegido != Anterior) { Medido[s] = elegido; Fallos[s] = 0; Desde = ahora; return; }
            if (Fallos[s] == 0) { Fallos[s] = 1; Cuando[s] = ahora; }                              // una: sigue el ligero y se vuelve a mirar
            else if (ahora - Cuando[s] >= entre) { Medido[s] = Anterior; Fallos[s] = 2; Cuando[s] = ahora; }   // dos en ratos distintos
        }
        // lo que hay que esperar para volver a probar el de arriba (un reloj que salto para atras no lo deja esperando para siempre)
        internal long Espera(long entre) { return entre << Math.Min(VecesTope, Math.Max(0, Veces)); }
        // ¿ya toca probar el de arriba en esta pantalla? (solo la que manda: la del nivel mas bajo; con un tropiezo a medias, no)
        internal bool PuedeSubir(int s, long ahora, long entre)
        {
            int n = Nivel();
            return n >= 0 && n < 2 && Malas == 0 && Medido[s] == n && (ahora < Desde || ahora - Desde >= Espera(entre));
        }
        // tras probar el de arriba: sube si cabe; si no, se queda y la que viene tarda el doble. Con musica la pared nunca se queda quieta (a los 15 s sin tocar
        // sale el reposo): si esperara a probar tambien la pared, en una noche con musica seguida no volvia a subir. Asi que el reposo, que es lo que mas
        // pesa, sube las dos; la pared la cuida la guardia, que tambien mira mientras eligen
        internal void Subida(int s, float peor, long ahora)
        {
            if (peor <= Tope60)
            {
                int n = Medido[s]; Medido[s] = Math.Min(2, n + 1); Malas = 0;
                if (s == 1 && Medido[0] == n) Medido[0] = Medido[1];
                if (Medido[1 - s] < Medido[s]) return;   // (cupo en la pared: falta el reposo, sin esperar)
            }
            else Veces = Math.Min(VecesTope, Veces + 1);
            Desde = ahora;
        }
        // en uso normal: baja con tres malas seguidas (o con una bajo 30 cuadros)
        internal void Guardia(float peor, long ahora, long entre)
        {
            int n = Nivel();
            if (n < 0) return;
            if (n == 0) Malas = 0;   // (en el ligero no se cuentan: que no quede una colgada si llego aqui por la medida de la otra pantalla)
            if (n > 0)
            {
                if (peor <= Baja60)
                {
                    Malas = 0;
                    if (n == 2 && Veces > 0 && ahora - Desde >= 3 * Espera(entre)) { Veces = 0; Desde = ahora; }   // (lleva mucho rato bien en el alto: se olvida)
                    return;
                }
                if (++Malas < MalasParaBajar && peor <= Tope30) return;
                Medido[0] = Medido[1] = n - 1; Malas = 0; Desde = ahora; Veces = Math.Min(VecesTope, Veces + 1);
            }
            else if (peor > Tope30) Medida(0, Anterior, ahora, entre);
            else Fallos[0] = 0;
        }
        internal void Olvida() { for (int s = 0; s < 2; s++) { Medido[s] = SinMedir; Fallos[s] = 0; Cuando[s] = 0; } Malas = Veces = 0; Desde = 0; }

        // cielo_nuevo_medido: «v2 1280x1024 pared reposo fallos cuando fallos cuando veces desde» (sin las dos ultimas tambien vale)
        internal void Lee(string texto, string pantalla, long ahora = 0)
        {
            Olvida();
            string[] p = (texto ?? "").Split(' ');
            if (p.Length < 8 || p[0] != "v2" || p[1] != pantalla) return;
            bool otra = false;
            for (int s = 0; s < 2; s++)
            {
                if (int.TryParse(p[2 + s], out int m) && ((m >= -1 && m <= 2) || m == SinMedir)) Medido[s] = m;
                int.TryParse(p[4 + 2 * s], out Fallos[s]); long.TryParse(p[5 + 2 * s], out Cuando[s]);
                // «el anterior» de otro dia: se vuelve a mirar (si vuelve a fallar una vez, se queda)
                if (Medido[s] == Anterior && ahora - Cuando[s] >= OtroDia) { Medido[s] = SinMedir; Fallos[s] = 1; otra = true; }
            }
            if (otra) for (int s = 0; s < 2; s++) if (Medido[s] > 0) Medido[s] = SinMedir;   // (desde el ligero: no con el medio o el alto que cupo en la otra pantalla)
            if (p.Length >= 10) { int.TryParse(p[8], out Veces); long.TryParse(p[9], out Desde); Veces = Math.Max(0, Math.Min(VecesTope, Veces)); }
        }
        internal string Texto(string pantalla)
        {
            return string.Format(CultureInfo.InvariantCulture, "v2 {0} {1} {2} {3} {4} {5} {6} {7} {8}", pantalla, Medido[0], Medido[1], Fallos[0], Cuando[0], Fallos[1], Cuando[1], Veces, Desde);
        }
        internal static string Nombre(int nivel) { return nivel == 0 ? "ligero" : nivel == 1 ? "medio" : nivel == 2 ? "alto" : "ninguno"; }
    }
}
