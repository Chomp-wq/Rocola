// EL ECUALIZADOR DEL DUENO (17 de noviembre de 2026): diez bandas, de 31 Hz a 16 kHz, de -12 a +12 dB en pasos de 0,5 dB, para que el
// dueno ajuste a mano el sonido de la rocola (el mueble si sabe hacer bajo). Va al FINAL de la cadena, justo DESPUES de «que el bombo no
// hunda la voz» y ANTES del limitador de pico real (Form1.Sonido.cs, ArmaCadena): es la correccion de las bocinas, igual que el limitador,
// asi que «Escuchar sin mejoras» y la comparacion a ciegas NO la quitan.
//
// LAS BANDAS: 31 Hz es un estante de graves (low shelf), 16 kHz un estante de agudos (high shelf) y las otras ocho, campanas (peaking)
// con Q = 1,41 (una octava). Todo biquad de las notas de Robert Bristow-Johnson en coma doble, como SalaLocal. Una banda en 0 dB no se calcula;
// una banda por encima de 0,45 de la frecuencia de muestreo no se pone. Uno o dos canales a 8 kHz o mas; con otro numero, pasa tal cual.
//
// CON TODAS LAS BANDAS EN 0 PASA TAL CUAL, bit a bit: Quieta() es verdadera y la etapa ni toca la muestra (ni multiplica por 1).
//
// EN VIVO Y SIN CHASQUIDO. Los cambios llegan desde la ventana mientras suena (Ajusta, con enteros de medio dB: atomicos tambien en 32 bits).
// Cada banda va de su valor de ahora a su objetivo con una rampa de 12 dB cada 50 ms (como TonoSeg de SalaLocal), y los coeficientes se
// recalculan por bloques de 32 cuadros mientras la banda se mueve (y solo entonces). Una banda que acaba de llegar a 0 dB sigue 0,35 s
// con coeficientes de identidad (el filtro asienta su memoria) y solo despues se salta; una banda que arranca de 0 toma su memoria del
// continuo de la musica (la ganancia de continua del filtro por la muestra), asi que no hay escalon al encenderla.
//
// SIN RASPAR (PREGANANCIA AUTOMATICA). Lo que el ecualizador sube llegaria mas fuerte al limitador y lo raspa; delante de los filtros va una
// ganancia de -(lo maximo que sube la curva entera de las 10 bandas juntas), calculada con la respuesta en magnitud sobre 200 puntos
// logaritmicos de 20 Hz a 20 kHz (PreganDb). Solo si ese maximo es mayor que 0 dB; si todo esta en 0 o solo baja, la preganancia es 0 dB
// y no se aplica. Tambien va con su rampa (misma velocidad) y entre cuadros se interpola muestra a muestra. La ventana la ensena (PreganDb).
//
// EL MARGEN SEGUN LA CANCION (E3, 17-11-2026). Lo maximo que sube la curva solo llega entero a una cancion que trae mucho de esa banda: una
// cancion sin graves no sube nada con +6 dB en 63 Hz y bajarla 6 dB seria bajarle el volumen en balde. Con la huella de tono de la cancion
// (los dB por banda del EQ automatico, EqCentros, mas lo que ese EQ le corrige) se calcula cuanto sube DE VERDAD (PreganCancionDb): la suma
// de las amplitudes de sus ocho bandas pasadas por la curva, contra la suma sin pasar, en dB, con un 25 % de seguridad hacia el maximo; lo que
// sobre lo frena el limitador de pico real que va detras. Sin huella (pesos null), el maximo de siempre. En un disco continuo, la preganancia
// heredada va a la de la cancion nueva a 2 dB por segundo (RampaPreLentaDbSeg) y no se oye un salto de volumen al cambiar de pista; en cuanto
// el dueno mueve un mando vuelve a la rampa rapida.
//
// DISCO CONTINUO (Sigue, como GraveMono y SalaLocal): la pista que entra sin pausa hereda la memoria de los filtros, las ganancias de las
// bandas, la preganancia y las colas de la anterior (Hereda); si lo que pide la nueva es otra cosa, la rampa lo lleva sin escalon. El
// cebado de delante pasa tal cual (EtapaPorCuadros). Cuesta lo de cinco multiplicaciones por banda activa y canal; con todo en cero, nada.
using System;
using NAudio.Wave;

namespace Rocola
{
    internal static class EcualizadorDueno   // ROCOLA OS g561: (XP) internal sealed class EcualizadorDueno : EtapaPorCuadros — solo las cuentas de la curva del dueno (las usan las cadenas nuevas: RocolaOs/RocolaOs.CadenaNueva*.cs); la etapa de la cadena de XP se borro el 28-11-2026
    {
        internal const int Bandas = 10;
        internal static readonly double[] Hz = { 31.0, 63.0, 125.0, 250.0, 500.0, 1000.0, 2000.0, 4000.0, 8000.0, 16000.0 };
        internal const int MediosMax = 24;                  // +-12 dB en pasos de medio dB
        internal const double Q = 1.41, QEstante = 0.7071;  // campana de una octava; los estantes como los del local (SalaLocal.TonoQ)
        internal const double RampaDb = 12.0, RampaSeg = 0.05, ColaSeg = 0.35;
        internal const double RampaPreLentaDbSeg = 2.0;      // la preganancia heredada de la pista anterior de un disco continuo: dB por segundo
        internal const double SeguridadPre = 0.25;           // de lo que falta hasta el maximo, cuanto se baja de mas
        internal const int Bloque = 32;                     // cuadros entre recalculos de coeficientes
        internal const int PuntosCurva = 200;
        internal const double CurvaMinHz = 20.0, CurvaMaxHz = 20000.0;

        // ---- Lo que ve la ventana y las pruebas (puro) ----

        // Medios de dB acotados a +-12 dB.
        internal static int Acota(int medios) { return medios > MediosMax ? MediosMax : (medios < -MediosMax ? -MediosMax : medios); }

        // ¿Se pone esta banda a esta frecuencia de muestreo? (0,45 de la frecuencia, como el resto de las etapas.)
        internal static bool Vale(int banda, int tasa) { return banda >= 0 && banda < Bandas && Hz[banda] < 0.45 * tasa; }

        // Coeficientes (normalizados, a0 = 1) de la banda con 'db' dB: b0 b1 b2 a1 a2 en c[o..o+4].
        internal static void Coef(int banda, double db, int tasa, double[] c, int o)
        {
            double A = Math.Pow(10.0, db / 40.0), w0 = 2.0 * Math.PI * Hz[banda] / tasa, sen = Math.Sin(w0), cos = Math.Cos(w0);
            double b0, b1, b2, a0, a1, a2;
            if (banda == 0 || banda == Bandas - 1)
            {
                double k = 2.0 * Math.Sqrt(A) * (sen / (2.0 * QEstante)), Am = A - 1.0, Ap = A + 1.0;
                if (banda == 0)
                {   // estante de graves
                    b0 = A * (Ap - Am * cos + k); b1 = 2.0 * A * (Am - Ap * cos); b2 = A * (Ap - Am * cos - k);
                    a0 = Ap + Am * cos + k; a1 = -2.0 * (Am + Ap * cos); a2 = Ap + Am * cos - k;
                }
                else
                {   // estante de agudos
                    b0 = A * (Ap + Am * cos + k); b1 = -2.0 * A * (Am + Ap * cos); b2 = A * (Ap + Am * cos - k);
                    a0 = Ap - Am * cos + k; a1 = 2.0 * (Am - Ap * cos); a2 = Ap - Am * cos - k;
                }
            }
            else
            {   // campana
                double al = sen / (2.0 * Q);
                b0 = 1.0 + al * A; b1 = -2.0 * cos; b2 = 1.0 - al * A; a0 = 1.0 + al / A; a1 = -2.0 * cos; a2 = 1.0 - al / A;
            }
            c[o] = b0 / a0; c[o + 1] = b1 / a0; c[o + 2] = b2 / a0; c[o + 3] = a1 / a0; c[o + 4] = a2 / a0;
        }

        // |H| en dB de un biquad normalizado a la frecuencia angular w.
        internal static double MagDb(double[] c, int o, double w)
        {
            double c1 = Math.Cos(w), s1 = Math.Sin(w), c2 = Math.Cos(2.0 * w), s2 = Math.Sin(2.0 * w);
            double nr = c[o] + c[o + 1] * c1 + c[o + 2] * c2, ni = -(c[o + 1] * s1 + c[o + 2] * s2);
            double dr = 1.0 + c[o + 3] * c1 + c[o + 4] * c2, di = -(c[o + 3] * s1 + c[o + 4] * s2);
            double d = dr * dr + di * di;
            if (d < 1e-300) return 0.0;
            return 10.0 * Math.Log10((nr * nr + ni * ni) / d);
        }

        // La respuesta en magnitud (dB) de las diez bandas juntas (medios de dB) a cada frecuencia de 'hz', a esa frecuencia de muestreo.
        // Sin preganancia: es la curva que el dueno dibuja.
        internal static double[] Respuesta(int[] medios, int tasa, double[] hz)
        {
            double[] r = new double[hz.Length];
            double[] c = new double[5];
            for (int b = 0; b < Bandas; b++)
            {
                int m = (medios != null && b < medios.Length) ? Acota(medios[b]) : 0;
                if (m == 0 || !Vale(b, tasa)) continue;
                Coef(b, m * 0.5, tasa, c, 0);
                for (int i = 0; i < hz.Length; i++)
                {
                    double f = hz[i];
                    if (f <= 0.0 || f >= 0.5 * tasa) continue;
                    r[i] += MagDb(c, 0, 2.0 * Math.PI * f / tasa);
                }
            }
            return r;
        }

        // La preganancia, en dB (0 o negativa): lo maximo que sube la curva, con el signo cambiado; 0 si la curva no sube (o todo en 0).
        internal static double PreganDb(int[] medios, int tasa)
        {
            bool alguna = false;
            if (medios != null) for (int b = 0; b < Bandas && b < medios.Length; b++) if (medios[b] != 0 && Vale(b, tasa)) { alguna = true; break; }
            if (!alguna) return 0.0;
            double tope = Math.Min(CurvaMaxHz, 0.49 * tasa);
            double[] hz = new double[PuntosCurva];
            double razon = Math.Log(tope / CurvaMinHz);
            for (int i = 0; i < PuntosCurva; i++) hz[i] = CurvaMinHz * Math.Exp(razon * i / (PuntosCurva - 1));
            double[] r = Respuesta(medios, tasa, hz);
            double max = r[0];
            for (int i = 1; i < r.Length; i++) if (r[i] > max) max = r[i];
            return max > 0.0 ? -max : 0.0;
        }

        // La preganancia de ESTA cancion, en dB (0 o negativa). 'pesos' son las ocho amplitudes de su huella de tono (una por banda de
        // Form1.EqCentros, ya con la correccion del EQ automatico); null (o algo que no sirve) = sin huella: el maximo de siempre (PreganDb).
        internal static double PreganCancionDb(int[] medios, int tasa, float[] pesos)
        {
            double pm = PreganDb(medios, tasa);
            if (pesos == null || pesos.Length < 8) return pm;
            double suma = 0.0;
            for (int b = 0; b < 8; b++)
            {
                float a = pesos[b];
                if (float.IsNaN(a) || float.IsInfinity(a) || a < 0f) return pm;
                suma += a;
            }
            if (!(suma > 0.0)) return pm;
            double max = -pm;
            if (!(max > 0.0)) return 0.0;
            float[] cen = Form1.EqCentros;
            double[] hz = new double[8];
            for (int b = 0; b < 8; b++) hz[b] = cen[b];
            double[] g = Respuesta(medios, tasa, hz);
            double con = 0.0;
            for (int b = 0; b < 8; b++) con += pesos[b] * Math.Pow(10.0, g[b] / 20.0);
            double sube = 20.0 * Math.Log10(con / suma);
            if (double.IsNaN(sube) || sube < 0.0) sube = 0.0; else if (sube > max) sube = max;
            double s = sube + SeguridadPre * (max - sube);
            return -s;
        }
    }
}
