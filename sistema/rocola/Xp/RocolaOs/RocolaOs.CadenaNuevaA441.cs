// P6 «TODO A 44,1 kHz AL ENTRAR» (decision del dueno del 28-11-2026 sobre «El MP3 al maximo»: «Haz todo lo del sonido, de la forma que mas me
// recomiendas»; CADENA_NUEVA_A.md, «Las mejoras del 28-11-2026»). Los MP3 de otra frecuencia (22,05 y 32 kHz de los de internet viejo, 48 kHz,
// 11,025...) se convierten a 44 100 Hz al PRINCIPIO de la cadena nueva, con el sinc de la rocola (RemuestreoContinuo de XP, Codigo/SinPausa.cs:
// ventana de Blackman-Harris de 96 cuadros por lado, plano hasta el 47 % de la tasa menor), SIN limitador. Asi todo lo de despues (los arreglos,
// los graves al centro, la B, el EQ del dueno, la ganancia, la noche) trabaja a 44,1 kHz, la medida tambien (RocolaOsUnaPasada) y la salida nueva
// ya no convierte musica (antes lo hacia el motor al final; con la salida de hoy, el plughw de ALSA, que pierde 6 dB a 10 kHz).
//   - SIN RETARDO: el sinc va centrado (lee hasta 96 cuadros por delante) y da ceil(entrada * 44100 / tasa) cuadros: el fundido de XP se cuenta en
//     cuadros de 44,1 kHz (RocolaOsFundido).
//   - EL DISCO CONTINUO: la pieza de la que entra sigue al convertidor de la que acaba (RemuestreoContinuo.Sigue: la de antes se para donde su
//     ventana aun estaria entera y la de despues sigue con su anillo y su cuenta; lo mismo que un solo convertidor para las dos). Si la que iba a
//     seguir se retira sin empezar (g463), NoSigue: la de antes acaba entera.
//   - LA TABLA de cada par de tasas: en la pantalla, la que ya este hecha (la calientan la salida nueva y el relevo); si no, se hace ahi mismo (unos
//     milisegundos, una vez); en la medida, en su hilo.
//   - EL RELEVO SIN PAUSA con la salida nueva (g445, RocolaOsSalidaNuevaRelevoConvierte): la siguiente de 22,05 kHz detras de una a 44,1 (o dos
//     pistas de un disco de 22,05, que ahora salen las dos a 44,1) ya no cierra y abre la salida: su cadena sale a 44,1 como la que suena.
// Lo que no se puede convertir (menos de 11 025 Hz, otra disposicion de canales, fuera del presupuesto del sinc) va como venia: la convierte la
// salida, como antes. Solo la cadena nueva; sin ella, nada cambia.
using System;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        internal const int RocolaOsTasaCadena = 44100;

        // LA PIEZA: el convertidor de XP, sin limitador, como una pieza de la cadena nueva (el disco continuo por su Sigue)
        internal sealed class RocolaOsA441 : IRocolaOsPieza
        {
            private readonly RemuestreoContinuo conv;
            internal readonly int TasaEntrada;
            internal RocolaOsA441(ISampleProvider s, double[] tabla)
            {
                TasaEntrada = s.WaveFormat.SampleRate;
                WaveFormat d = FormatoAudio.Flotante(RocolaOsTasaCadena, 2, FormatoAudio.Mascara(s.WaveFormat));
                conv = tabla != null ? new RemuestreoContinuo(s, d, 0, tabla) : new RemuestreoContinuo(s, d, 0);
            }
            public WaveFormat WaveFormat { get { return conv.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count) { return conv.Read(buffer, offset, count); }
            public void Sigue(IRocolaOsPieza anterior) { RocolaOsA441 p = anterior as RocolaOsA441; if (p != null && !ReferenceEquals(p, this)) conv.Sigue(p.conv); }
            internal void NoSigue() { conv.NoSigue(); }
        }

        // ¿A que tasa trabaja la cadena con lo que entra a esa? 44 100 si se puede convertir (o ya lo es); si no, la suya.
        internal static int RocolaOsTasaDe(WaveFormat f)
        {
            if (f == null || f.SampleRate == RocolaOsTasaCadena) return f != null ? f.SampleRate : RocolaOsTasaCadena;
            if (f.Channels != 2 || f.SampleRate < 11025) return f.SampleRate;
            try { return RemuestreoContinuo.SePuede(f, FormatoAudio.Flotante(RocolaOsTasaCadena, 2, FormatoAudio.Mascara(f))) ? RocolaOsTasaCadena : f.SampleRate; }
            catch { return f.SampleRate; }
        }

        // LA ENTRADA DE LA CADENA a 44,1 kHz (anotada en la receta). 'enLaPantalla': con la tabla ya hecha si la hay (si no, se hace aqui, una vez).
        // Si no se puede, lo de entrada tal cual (y r.Tasa la suya).
        internal static ISampleProvider RocolaOsA441Pon(ISampleProvider s, RocolaOsReceta r, bool enLaPantalla)
        {
            if (s == null || RocolaOsTasaDe(s.WaveFormat) != RocolaOsTasaCadena || s.WaveFormat.SampleRate == RocolaOsTasaCadena) return s;
            try
            {
                double[] tabla = null;
                WaveFormat d = FormatoAudio.Flotante(RocolaOsTasaCadena, 2, FormatoAudio.Mascara(s.WaveFormat));
                if (enLaPantalla) tabla = RemuestreoContinuo.CapturaTabla(s.WaveFormat, d);   // (la que ya este; si no, empieza a calentarla para la proxima)
                RocolaOsA441 p = new RocolaOsA441(s, tabla);
                if (r != null) { r.Anota(p); r.Tasa = RocolaOsTasaCadena; }
                return p;
            }
            catch (Exception ex)
            {
                RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "convertir a 44,1 kHz (va a su frecuencia: la convierte la salida)", ex);
                if (r != null) r.Tasa = s.WaveFormat.SampleRate;
                return s;
            }
        }

        // g445 (RocolaOsSalidaNuevaRelevoConvierte): con la cadena nueva, ¿la siguiente ('de', su lector) saldra de su cadena al formato de la que
        // suena ('a')? Si: la convierte su cadena a 44,1 kHz y el relevo sin pausa puede seguir sin cerrar la salida.
        internal static bool RocolaOsA441Releva(WaveFormat de, WaveFormat a)
        {
            if (!RocolaOsCadenasNuevas.Suena || de == null || a == null || a.SampleRate != RocolaOsTasaCadena || de.SampleRate == RocolaOsTasaCadena) return false;
            if (a.Encoding != WaveFormatEncoding.IeeeFloat && a.Encoding != WaveFormatEncoding.Extensible) return false;
            return RocolaOsTasaDe(de) == RocolaOsTasaCadena && RemuestreoContinuo.MismoLayout(de, a);
        }
    }
}
