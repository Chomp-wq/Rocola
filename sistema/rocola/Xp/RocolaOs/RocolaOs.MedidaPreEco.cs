// EL PRE-ECO DE LA FICHA (P2 de «El MP3 al maximo»; RocolaOs.MedidaFicha.cs): la misma cuenta que media el repaso de la cadena vieja (MedidorPreEco
// de Codigo/PreEco.cs, algoritmo 7 de rocola_sonoridad.txt), copiada aqui para que la medida nueva no dependa de nada de la cadena vieja (que se
// borra: decision (3) del dueno del 28-11-2026). Solo mide: los agudos (paso alto de 3 kHz del centro) por bloques de 1 ms en dB; un golpe es un
// bloque que es el mayor 10 ms a cada lado y esta 15 dB sobre el fondo (la mediana de 60 a 40 ms antes), con 40 ms sin buscar otro; su subida es
// lo que tarda en llegar desde 12 dB abajo (hasta 40 ms). Con 8 golpes o mas y la mediana de las subidas de 7 ms o mas, la cancion trae pre-eco.
using System;

namespace Rocola
{
    internal sealed partial class RocolaOsPreEcoMedidor
    {
        internal const double CorteHz = 3000.0, CaidaDb = 12.0, ContrasteDb = 15.0;
        internal const int SubidaMax = 40, GolpesMin = 8, VentanaPico = 10, FondoDesde = 60, FondoHasta = 40, Refractario = 40;
        internal const float SubidaMinMs = 7f;
        private const int Anillo = 128;
        private readonly int canales, largoBloque;
        private readonly double b0, b1, b2, a1, a2;
        private double x1, x2, y1, y2, sumaCuadro, sumaBloque;
        private int fase, enBloque, golpes;
        private readonly double[] edb = new double[Anillo], trabajo = new double[32];
        private long bloques, ultimoGolpe = long.MinValue / 2;
        private readonly int[] subidas = new int[SubidaMax + 1];

        internal RocolaOsPreEcoMedidor(int tasa, int canales)
        {
            this.canales = Math.Max(1, canales);
            largoBloque = Math.Max(8, (int)Math.Round(tasa / 1000.0));
            double w = 2.0 * Math.PI * CorteHz / tasa, c = Math.Cos(w), al = Math.Sin(w) / (2.0 * 0.70710678118654752), a0 = 1.0 + al;
            b0 = (1.0 + c) / 2.0 / a0; b1 = -(1.0 + c) / a0; b2 = (1.0 + c) / 2.0 / a0; a1 = -2.0 * c / a0; a2 = (1.0 - al) / a0;
        }
        internal void Procesa(float[] datos, int desde, int cuantos)
        {
            int ch = canales;
            for (int i = desde, fin = desde + cuantos; i < fin; i++)
            {
                float v = datos[i]; if (!(v >= -8f && v <= 8f)) v = 0f;
                sumaCuadro += v;
                if (++fase < ch) continue;
                fase = 0;
                double x = sumaCuadro; sumaCuadro = 0.0;
                double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                if (y < 1e-30 && y > -1e-30) y = 0.0;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                sumaBloque += y * y;
                if (++enBloque < largoBloque) continue;
                enBloque = 0;
                edb[(int)(bloques % Anillo)] = 10.0 * Math.Log10(sumaBloque / largoBloque + 1e-14);
                sumaBloque = 0.0;
                bloques++;
                Mira();
            }
        }
        private void Mira()
        {
            long k = bloques - 1 - VentanaPico;
            if (k < FondoDesde || k < ultimoGolpe + Refractario) return;
            double e = edb[(int)(k % Anillo)];
            for (long q = k - VentanaPico; q <= k + VentanaPico; q++) if (edb[(int)(q % Anillo)] > e) return;
            int n = 0;
            for (long q = k - FondoDesde; q < k - FondoHasta; q++) trabajo[n++] = edb[(int)(q % Anillo)];
            for (int i = 1; i < n; i++) { double v = trabajo[i]; int w = i - 1; while (w >= 0 && trabajo[w] > v) { trabajo[w + 1] = trabajo[w]; w--; } trabajo[w + 1] = v; }   // (la 65: 20 numeros por insercion, sin NaN: el mismo orden; Array.Sort pedia memoria cada vez en NativeAOT, y va en cada milisegundo con pico)
            double fondo = (n & 1) == 1 ? trabajo[n / 2] : 0.5 * (trabajo[n / 2 - 1] + trabajo[n / 2]);
            if (e < fondo + ContrasteDb) return;
            long j = k;
            while (j > k - SubidaMax && edb[(int)(j % Anillo)] > e - CaidaDb) j--;
            subidas[(int)(k - j)]++; golpes++; ultimoGolpe = k;
        }
        internal bool Resultado(out float subidaMs, out int cuantos)
        {
            subidaMs = float.NaN; cuantos = golpes;
            if (golpes < GolpesMin) return false;
            int mitad = (golpes + 1) / 2, acum = 0;
            for (int s = 0; s <= SubidaMax; s++) { acum += subidas[s]; if (acum >= mitad) { subidaMs = s; return true; } }
            return false;
        }
    }
}
