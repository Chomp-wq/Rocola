// EL ECUALIZADOR DEL DUENO, LA PARTE DE LA PANTALLA (17 de noviembre de 2026; la etapa esta en EcualizadorDueno.cs).
//
// DOS MEMORIAS: una curva para el sonido normal (eq_dueno=) y otra para el modo billar (eq_dueno_billar=), cada una con diez numeros en dB
// separados por ';' (punto decimal, un decimal; de -12 a 12 en pasos de 0,5; si faltan o vienen mal, 0). La cadena arma la del modo que este
// puesto (el guardado: durante «Comparar a ciegas» el modo cambia en vivo pero el ecualizador NO, LocalAutoAGuardar) y, si el modo cambia,
// AplicaBocinas la lleva a la que suena y a la preparada con la rampa de la etapa. Se guardan siempre (SaveConfigPrefs).
//
// LO QUE USA LA VENTANA (todo en el hilo de la pantalla):
//   EqDuenoMedios(billar) / EqDuenoPuesto()      las 10 bandas en medios de dB (copia)
//   EqDuenoDb(billar, banda)                     una banda en dB
//   EqDuenoCambiaBanda(banda, db)                cambia una banda del modo puesto y se oye al momento (la que suena y la preparada)
//   EqDuenoCero(billar)                          pone en 0 todas las bandas de un modo
//   EqDuenoPreganDb(billar)                      el margen DE LA QUE SUENA (dB, 0 o negativa; sin su huella, el maximo)
//   EqDuenoPreganMaxDb(billar)                   lo maximo que sube la curva, con el signo cambiado (la preganancia sin huella)
//   EqDuenoSinCambia / EqDuenoSinTermina         «Escuchar sin el ecualizador» (15 s, no se guarda; EqDuenoSinPuesto, EqDuenoSinSegundos)
//   EqDuenoRespuesta(billar, hz)                 la curva del dueno (dB, sin preganancia) en esas frecuencias
//   EqDuenoFijoRespuesta(hz)                     LO QUE YA HACE LA ROCOLA en el modo puesto, aproximado (para dibujar de fondo)
//   EqDuenoModoBillar                            ¿el modo puesto es el billar?
using System;
using System.Drawing; using Rocola.Nativo; using SkiaSharp;   // EN LINUX: la curva del ecualizador dibuja con SkiaSharp directo y las funciones nativas (Xp/Nativo), sin GDI+; de System.Drawing quedan los tipos de valor (Color, Rectangle, PointF, SizeF)
// EN LINUX: (XP) using System.Drawing.Drawing2D;
// EN LINUX: (XP) using System.Windows.Forms;

namespace Rocola
{
    public partial class Form1
    {
        // Medios de dB de cada banda, por modo (de fabrica todo 0: la cadena sale bit a bit como antes).
        private static readonly int[] eqDuenoNormal = new int[EcualizadorDueno.Bandas];
        private static readonly int[] eqDuenoBillar = new int[EcualizadorDueno.Bandas];

        // El modo del ecualizador: el billar guardado (no el que «Comparar a ciegas» cambia en vivo).
        internal bool EqDuenoModoBillar { get { return localAuto; } }   // ROCOLA OS g603: (XP) internal bool EqDuenoModoBillar { get { return LocalAutoAGuardar; } } — el ecualizador del dueno con la cadena nueva (la etapa de la cadena de XP, su margen por cancion y lo fijo del local y del billar viejo se borraron el 28-11-2026)
        private int[] EqDuenoArreglo(bool billar) { return billar ? (RocolaOsEqAuto.Puesto ? RocolaOsEqAuto.Retoques : eqDuenoBillar) : eqDuenoNormal; }   // ROCOLA OS g2495: (XP) private int[] EqDuenoArreglo(bool billar) { return billar ? eqDuenoBillar : eqDuenoNormal; } — (la 59) con el ecualizador automatico, los mandos del billar editan los retoques (RocolaOs/RocolaOs.EqAuto.cs; apagado, lo de siempre)

        internal int[] EqDuenoMedios(bool billar) { return (int[])EqDuenoArreglo(billar).Clone(); }
        internal double EqDuenoDb(bool billar, int banda) { return banda < 0 || banda >= EcualizadorDueno.Bandas ? 0.0 : EqDuenoArreglo(billar)[banda] * 0.5; }

        // ---- ESCUCHAR SIN EL ECUALIZADOR (E1, 17-11-2026): una herramienta de la hoja, no se guarda ----
        // Hasta cuando esta quitado (Environment.TickCount, distinto de 0 siempre); 0 = no. La comparacion es con signo, como ProbandoNoche.
        private int eqDuenoSinHasta;
        internal const int EqDuenoSinMs = 15000;
        internal bool EqDuenoSinPuesto { get { int h = eqDuenoSinHasta; return h != 0 && unchecked(Environment.TickCount - h) < 0; } }
        internal int EqDuenoSinSegundos { get { int h = eqDuenoSinHasta; return EqDuenoSinPuesto ? Math.Max(1, unchecked(h - Environment.TickCount) / 1000 + 1) : 0; } }
        // Un toque lo quita (con la rampa normal, en la que suena y en la preparada); otro lo vuelve a poner.
        internal void EqDuenoSinCambia()
        {
            if (EqDuenoSinPuesto) { EqDuenoSinTermina(); return; }
            eqDuenoSinHasta = unchecked(Environment.TickCount + EqDuenoSinMs) | 1;
        }
        // Lo vuelve a poner (si estaba quitado o se le acabo el tiempo): no hace nada si no lo habia quitado.
        internal void EqDuenoSinTermina()
        {
            if (eqDuenoSinHasta == 0) return;
            eqDuenoSinHasta = 0;
        }

        // Cambia una banda del modo puesto (dB, a medio dB) y la lleva ya a la cancion que suena y a la preparada.
        internal void EqDuenoCambiaBanda(int banda, double db)
        {
            if (banda < 0 || banda >= EcualizadorDueno.Bandas || double.IsNaN(db) || double.IsInfinity(db)) return;
            eqDuenoSinHasta = 0;   // mover un deslizador vuelve a poner el ecualizador (AplicaEqDueno lleva la curva)
            EqDuenoArreglo(EqDuenoModoBillar)[banda] = EcualizadorDueno.Acota((int)Math.Round(db * 2.0, MidpointRounding.AwayFromZero));
        }

        // Todas las bandas de un modo en 0 (si es el puesto, se oye al momento).
        internal void EqDuenoCero(bool billar)
        {
            int[] a = EqDuenoArreglo(billar);
            for (int i = 0; i < a.Length; i++) a[i] = 0;
            eqDuenoSinHasta = 0;
        }

        // La frecuencia de muestreo con la que se calculan las curvas: la de la salida, o 44,1 kHz si aun no suena nada.
        private int EqDuenoTasa()
        {
            return 44100;   // la cadena nueva sale siempre a 44,1 kHz   // ROCOLA OS g604: (XP) return frecuenciaSalida > 0 ? frecuenciaSalida : 44100; — el ecualizador del dueno con la cadena nueva (la etapa de la cadena de XP, su margen por cancion y lo fijo del local y del billar viejo se borraron el 28-11-2026)
        }

        internal double[] EqDuenoRespuesta(bool billar, double[] hz) { return EcualizadorDueno.Respuesta(EqDuenoArreglo(billar), EqDuenoTasa(), hz); }

        internal double[] EqDuenoFijoRespuesta(double[] hz)
        {
            double[] r = new double[hz.Length];
            return r;
        }

        // ---- La configuracion: eq_dueno= y eq_dueno_billar= ----
        // «0.0;0.0;1.5;...» (10 numeros, punto decimal, ';'). Lo que falta o viene mal es 0; todo acotado a -12..12 dB.
        internal static void EqDuenoLee(string texto, int[] destino)
        {
            string[] p = (texto ?? "").Split(';');
            for (int i = 0; i < destino.Length; i++)
            {
                double v;
                if (i < p.Length && double.TryParse(p[i].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)
                    && !double.IsNaN(v) && !double.IsInfinity(v))
                    destino[i] = EcualizadorDueno.Acota((int)Math.Round(Math.Max(-100.0, Math.Min(100.0, v)) * 2.0, MidpointRounding.AwayFromZero));
                else destino[i] = 0;
            }
        }
        internal static string EqDuenoTexto(int[] medios)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < medios.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append((medios[i] * 0.5).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }
    }
}
