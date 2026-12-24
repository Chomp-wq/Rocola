// ROCOLA OS (la 55, claude/55-telefono, B29 «Algo pasó» -> «Sonó mal»): EL ANILLO DE LOS ULTIMOS 20 SEGUNDOS DE LO QUE SALIO AL CONVERTIDOR.
// Un arreglo de 20 s x 44 100 Hz x 2 canales en 16 bits (3,4 MB) que se RESERVA una sola vez, al encenderse la clave algo_paso (desde el latido,
// en el hilo de la pantalla), y se suelta al apagarla. El hilo de la salida nueva (tiempo real) lo llena tras cada periodo con lo que acaba de
// mezclar (la mezcla final en coma flotante, ya con el volumen del dueno y la proteccion: lo que se cuantiza y va a la tarjeta), pasado a 16 bits
// con un redondeo simple: SIN pedir memoria, SIN cerrojos y SIN esperar a nadie (una lectura volatil del arreglo, un bucle y una escritura
// volatil de la posicion). Con la clave apagada el arreglo es null y el hilo solo hace esa lectura y sigue.
// Quien guarda (otro hilo) copia el anillo entero en orden, del mas viejo al mas nuevo; si el hilo de la salida escribe mientras se copia, lo
// de la juntura (unos ms) puede salir mezclado: para oir «como sono» basta.
using System;
using System.Threading;

namespace Rocola
{
    internal static partial class SalidaNueva
    {
        internal const int AnilloSeg = 20;
        private static volatile short[] anillo;
        private static int anilloPos;        // donde va la siguiente muestra (la escribe solo el hilo de la salida)
        private static long anilloEscritas;  // muestras escritas desde que se reservo (para saber si ya se lleno una vuelta)

        internal static bool AnilloReservado { get { return anillo != null; } }

        // (hilo de la pantalla) reservar una vez; soltar
        internal static void AnilloReserva()
        {
            if (anillo != null) return;
            short[] a = new short[Tasa * Canales * AnilloSeg];
            Volatile.Write(ref anilloPos, 0); Interlocked.Exchange(ref anilloEscritas, 0);
            anillo = a;
        }
        internal static void AnilloSuelta() { anillo = null; }

        // (el hilo de la salida, tras cada periodo) n cuadros estereo de m: sin pedir memoria ni bloquear
        internal static void AnilloLlena(float[] m, int n)
        {
            short[] a = anillo;
            if (a == null) return;
            int pos = Volatile.Read(ref anilloPos), largo = a.Length, total = n * 2;
            if (pos >= largo) pos = 0;
            for (int i = 0; i < total; )
            {   // (la 60) hasta el final de lo pedido o la vuelta del anillo, seguido
                int seguidas = Math.Min(total - i, largo - pos), k = 0;
                unsafe { fixed (float* pm = &m[i]) fixed (short* pa = &a[pos]) k = A16DeGolpe(pm, pa, seguidas); }   // (RocolaOs.SalidaNuevaVectores.cs)
                for (; k < seguidas; k++)
                {
                    float v = m[i + k] * 32767f;
                    int s = (int)(v >= 0f ? v + 0.5f : v - 0.5f);
                    if (s > 32767) s = 32767; else if (s < -32768) s = -32768;
                    a[pos + k] = (short)s;
                }
                i += seguidas; pos += seguidas; if (pos == largo) pos = 0;
            }
            Volatile.Write(ref anilloPos, pos);
            Interlocked.Add(ref anilloEscritas, total);
        }

        // (otro hilo) la copia en orden, del mas viejo al mas nuevo: las muestras validas (0 si no hay anillo o no salio nada)
        internal static int AnilloCopia(out short[] datos)
        {
            datos = null;
            short[] a = anillo;
            if (a == null) return 0;
            long escritas = Interlocked.Read(ref anilloEscritas);
            if (escritas <= 0) return 0;
            int pos = Volatile.Read(ref anilloPos), largo = a.Length;
            if (pos >= largo) pos = 0;
            if (escritas < largo)
            {
                int n = (int)escritas & ~1;
                datos = new short[n];
                Array.Copy(a, Math.Max(0, pos - n), datos, 0, n);
                return n;
            }
            datos = new short[largo];
            Array.Copy(a, pos, datos, 0, largo - pos);
            Array.Copy(a, 0, datos, largo - pos, pos);
            return largo;
        }
    }
}
