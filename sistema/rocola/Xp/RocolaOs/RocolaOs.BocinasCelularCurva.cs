// ROCOLA OS (encargo D de sistema-49, 4-12-2026; CADENA_NUEVA_B.md, «Corregir las bocinas con el celular»): LA CURVA FIJA que sale de las
// grabaciones. Solo cuentas: de las respuestas del local (RocolaOs.BocinasCelularMide.cs, una por lugar) a la correccion que entra en la curva del
// billar (RocolaOs.Billar2Curva.cs: C = T + A + V + D, donde D es esta y sustituye a A cuando se usa; nunca las dos).
//
// LOS NODOS: 41 puntos de 1/6 de octava de 100 Hz a 10,16 kHz (f = 100 * 2^(i/6)). Cada respuesta se suaviza a 1/6 de octava (la ventana de
// un nodo es de f*2^(-1/12) a f*2^(1/12): los nodos se tocan sin pisarse); entre nodos, media curva de coseno en octavas, como la afinacion de
// 8 bandas. Con un FIR de 2K+1 coeficientes (50 ms a 80 Hz) la resolucion del grave es de ~10 Hz: la de 1/6 de octava de 100 Hz.
// LA BANDA DE CONFIANZA es la de un celular: de 100 Hz a 10 kHz (donde su microfono mide parejo: abajo corta el grave y arriba cierra los
// agudos, y subir lo que el celular no oye seria peor). Fuera de ella la correccion es 0; dentro de la primera y de la ultima media octava
// (3 nodos) se va a 0 con media curva de coseno (el ancho del taper TaperNodos), asi la curva no tiene escalones.
//
// LA CUENTA (de la respuesta promedio de los lugares, R, en dB, con la parte media -500 Hz a 2 kHz- en 0):
//   1. e(f) = R(f) - T(f): lo que el local se aparta de lo que la rocola quiere. T es la curva objetivo (la inclinacion del dueno:
//      RocolaOsBillar2Curva.Objetivo) con su parte media tambien en 0. (La claridad de la voz V no se corrige: es un gusto de la curva.)
//   2. SOBRE TODO RECORTA: lo que sobra por mas de 1 dB (DeadbandDb) se quita al 70 % con un lugar, 75 % con dos y 80 % con tres o mas (la
//      misma regla que la afinacion de 8 bandas: con mas lugares se sabe mas), con tope de -8 dB (suave: -8*tanh(x/8)).
//   3. SUBE POCO: lo que falta por mas de 2 dB se sube a la MITAD de lo que se pasa, con tope de +2,5 dB (suave: 2,5*tanh(x/2,5)). El tope es
//      2,5 y no 3 porque una subida gasta margen del techo de la cancion (la ganancia por cancion es fija: lo que sube un EQ se paga en
//      volumen de toda la cancion) y porque lo que falta en la medida puede ser el microfono, no el local.
//   4. UN HUECO NO SE SUBE: un nodo que queda 3 dB por debajo de la media de su octava (+-6 nodos) es un hueco estrecho (una cancelacion de
//      la nave: cambia con donde uno se pare) y no se sube; lo ancho (un tweeter que no llega) si.
//   5. DONDE LOS LUGARES NO SE PARECEN no se sube y se recorta a la mitad: si la respuesta de un nodo cambia mas de 4 dB (desviacion tipica)
//      de un lugar a otro, no es del local sino de donde uno se para.
//   6. DONDE SE OYE POCO sobre el ruido (menos de 8 dB; de 8 a 16 la correccion se va quitando) la correccion se va a 0: no se corrige lo que no se mide.
//   7. SUAVE: [1 2 1]/4 entre nodos, el taper de los bordes, la parte media en 0 (se resta lo que quede de media entre 500 Hz y 2 kHz, con el
//      taper: la voz no cambia de nivel) y a decimas de dB; tope de -8 a +2,5 dB.
// Un ecualizador FIJO: nunca se mueve a media cancion. El nivel de cada cancion lo sigue poniendo su ganancia fija (la medida se rehace sola,
// la huella de la curva del billar cambia: RocolaOsBillar2Params.Huella).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rocola
{
    internal sealed class RocolaOsBocinasResultado
    {
        internal double[] Hz, Respuesta, Objetivo, Desvio, Correccion;   // por nodo (dB); Respuesta y Objetivo con la parte media en 0. Correccion = x(e): lo que la correccion MUEVE frente a lo que la rocola quiere (lo que ve el dueno)
        internal double[] Guardar;                                        // D = x(e) - w*T: lo que se GUARDA y entra en la curva del billar (que ya suma T): R + T + D = R + x(e) ~ T
        internal string[] Motivo;                                         // por que un nodo no se corrige del todo («hueco», «poca senal»...) o ""
        internal List<double[]> PorLugar;                                 // la respuesta de cada lugar (dB, parte media en 0)
        internal int Lugares;
        internal double[] SnrMin;                                         // la peor senal sobre ruido de los lugares, por nodo
        internal double MaxCorte, MaxSube;                                // lo que mas baja y lo que mas sube (dB)
    }

    internal static class RocolaOsBocinasCurva
    {
        internal const int Nodos = 41, TaperNodos = 3;
        internal const double Base = 100.0;
        internal const double DeadbandCorteDb = 1.0, DeadbandSubeDb = 2.0, MaxCorteDb = 8.0, MaxSubeDb = 2.5, HuecoDb = 3.0, DispersionMaxDb = 4.0;
        internal const double MaxGuardadaDb = 15.0;   // lo que vale una curva guardada (D = x(e) - T: x(e) no pasa de -8/+2,5 y T es de unos 5 dB como mucho)
        internal const double SnrCeroDb = 8.0, SnrPlenoDb = 16.0;
        internal const double CorteFuerzaUno = 0.70, CorteFuerzaTres = 0.80, SubeFuerza = 0.5;
        internal static double NodoHz(int i) { return Base * Math.Pow(2.0, i / 6.0); }
        // el taper de un nodo: 0 en los dos de las orillas, 1 desde el 4.o, media curva de coseno
        internal static double Taper(int i)
        {
            int d = Math.Min(i, Nodos - 1 - i);
            if (d >= TaperNodos) return 1.0;
            if (d <= 0) return 0.0;
            return 0.5 * (1.0 - Math.Cos(Math.PI * d / TaperNodos));
        }
        internal static bool DentroDeLaBanda(int i) { return i >= 0 && i < Nodos; }

        // LA CORRECCION EN CUALQUIER FRECUENCIA (dB): media curva de coseno entre nodos; fuera de los nodos, 0
        internal static double Interpola(double f, double[] c)
        {
            if (c == null || c.Length != Nodos || f <= 0) return 0.0;
            if (f <= Base || f >= NodoHz(Nodos - 1)) return 0.0;
            double u = 6.0 * Math.Log(f / Base, 2.0);
            int i = (int)Math.Floor(u); if (i >= Nodos - 1) i = Nodos - 2;
            double t = u - i, w = 0.5 * (1.0 - Math.Cos(Math.PI * t));
            return c[i] + (c[i + 1] - c[i]) * w;
        }

        // ---------------------------------------------------------------- LA CUENTA
        internal static RocolaOsBocinasResultado Calcula(List<RocolaOsBocinasMedicion> lugares, double inclinacionDbPorOct)
        {
            List<RocolaOsBocinasMedicion> v = new List<RocolaOsBocinasMedicion>();
            foreach (RocolaOsBocinasMedicion m in lugares) if (m != null && m.Ok && m.Db != null && m.Db.Length == Nodos) v.Add(m);
            if (v.Count == 0) return null;
            int n = Nodos, k = v.Count;
            RocolaOsBocinasResultado r = new RocolaOsBocinasResultado { Lugares = k, Hz = new double[n], Respuesta = new double[n], Objetivo = new double[n], Desvio = new double[n],
                Correccion = new double[n], Motivo = new string[n], PorLugar = new List<double[]>(), SnrMin = new double[n] };
            // la respuesta de cada lugar (parte media en 0) y su promedio en dB (lo que se repite en todos los asientos manda)
            double[] media = new double[n], desv = new double[n];
            foreach (RocolaOsBocinasMedicion m in v) r.PorLugar.Add(RocolaOsBocinasMide.Media500a2k(m.Db));
            for (int i = 0; i < n; i++)
            {
                double s = 0; foreach (double[] d in r.PorLugar) s += d[i];
                media[i] = s / k;
                double q = 0; foreach (double[] d in r.PorLugar) q += (d[i] - media[i]) * (d[i] - media[i]);
                desv[i] = k > 1 ? Math.Sqrt(q / (k - 1)) : 0.0;
                double sn = double.MaxValue; foreach (RocolaOsBocinasMedicion m in v) sn = Math.Min(sn, m.SnrDb != null && m.SnrDb.Length == n ? m.SnrDb[i] : 99.0);
                r.SnrMin[i] = sn;
                r.Hz[i] = NodoHz(i);
            }
            double[] resp = RocolaOsBocinasMide.Media500a2k(media);
            double[] obj = new double[n];
            for (int i = 0; i < n; i++) obj[i] = RocolaOsBillar2Curva.Objetivo(r.Hz[i], inclinacionDbPorOct);
            obj = RocolaOsBocinasMide.Media500a2k(obj);
            for (int i = 0; i < n; i++) { r.Respuesta[i] = resp[i]; r.Objetivo[i] = obj[i]; r.Desvio[i] = resp[i] - obj[i]; r.Motivo[i] = ""; }
            // los huecos: contra la media de la octava de alrededor (+-6 nodos, sin el propio)
            double fuerzaCorte = k <= 1 ? CorteFuerzaUno : (k == 2 ? 0.5 * (CorteFuerzaUno + CorteFuerzaTres) : CorteFuerzaTres);
            double[] c = new double[n];
            for (int i = 0; i < n; i++)
            {
                double e = r.Desvio[i], x = 0.0;
                bool hueco = false;
                {
                    double s = 0; int q = 0;
                    for (int j = Math.Max(0, i - 6); j <= Math.Min(n - 1, i + 6); j++) if (j != i) { s += r.Desvio[j]; q++; }
                    hueco = q > 0 && e < s / q - HuecoDb;
                }
                double dispersa = k >= 2 && desv[i] > DispersionMaxDb ? 1.0 : 0.0;
                if (e > DeadbandCorteDb)
                {
                    double q = fuerzaCorte * (e - DeadbandCorteDb);
                    x = -MaxCorteDb * Math.Tanh(q / MaxCorteDb);
                    if (dispersa > 0) { x *= 0.5; r.Motivo[i] = "los lugares no se parecen: se corrige a la mitad"; }
                }
                else if (e < -DeadbandSubeDb)
                {
                    if (hueco) { r.Motivo[i] = "hueco estrecho: no se sube"; }
                    else if (dispersa > 0) { r.Motivo[i] = "los lugares no se parecen: no se sube"; }
                    else
                    {
                        double q = SubeFuerza * (-e - DeadbandSubeDb);
                        x = MaxSubeDb * Math.Tanh(q / MaxSubeDb);
                    }
                }
                double w = (r.SnrMin[i] - SnrCeroDb) / (SnrPlenoDb - SnrCeroDb);
                w = Math.Max(0.0, Math.Min(1.0, w));
                if (w < 1.0 && x != 0.0) { x *= w; if (r.Motivo[i].Length == 0) r.Motivo[i] = "se oyó poco sobre el ruido: se corrige menos"; }
                c[i] = x;
            }
            c = Suave(c);
            for (int i = 0; i < n; i++) c[i] *= Taper(i);
            // la parte media en 0 (la voz no cambia de nivel): lo que quede de media entre 500 Hz y 2 kHz se resta, con el taper
            {
                double s = 0; int q = 0;
                for (int i = 0; i < n; i++) if (r.Hz[i] >= 500 && r.Hz[i] <= 2000) { s += c[i]; q++; }
                double m = q > 0 ? s / q : 0.0;
                if (Math.Abs(m) > 0.05) for (int i = 0; i < n; i++) c[i] -= m * Taper(i);
            }
            for (int i = 0; i < n; i++)
            {
                double x = Math.Max(-MaxCorteDb, Math.Min(MaxSubeDb, c[i]));
                x = Math.Round(x * 10.0) / 10.0;
                c[i] = x == 0.0 ? 0.0 : x;   // (sin -0)
                if (c[i] < r.MaxCorte) r.MaxCorte = c[i];
                if (c[i] > r.MaxSube) r.MaxSube = c[i];
            }
            r.Correccion = c;
            // LO QUE SE GUARDA. La curva del billar ya suma la inclinacion del dueno (T): si D fuera x(e), lo que se oiria en el local seria R + T + x(e) = 2T
            // (T dos veces). Por eso D = x(e) - w*T (T con la parte media en 0, la misma de e; w, el taper de las orillas, con el que x(e) va a 0 fuera de la
            // banda): dentro de la banda R + T + D = R + x(e) ~ T, y fuera R + T, como sin correccion. Si el dueno cambia la inclinacion despues, D ~ -R y
            // lo que se oye sigue la T nueva. Los topes de -8 y +2,5 dB son de x(e); D guardada puede pasar de +2,5 donde T baja.
            double[] g = new double[n];
            for (int i = 0; i < n; i++)
            {
                double d = Math.Max(-MaxGuardadaDb, Math.Min(MaxGuardadaDb, c[i] - Taper(i) * obj[i]));
                d = Math.Round(d * 10.0) / 10.0;
                g[i] = d == 0.0 ? 0.0 : d;
            }
            r.Guardar = g;
            return r;
        }
        private static double[] Suave(double[] c)
        {
            int n = c.Length; double[] y = new double[n];
            for (int i = 0; i < n; i++) y[i] = (c[Math.Max(0, i - 1)] + 2.0 * c[i] + c[Math.Min(n - 1, i + 1)]) / 4.0;
            return y;
        }

        // ---------------------------------------------------------------- rocola_os.txt: «bocinas_celular_curva=d1;d2;...» (41 enteros en decimas de dB)
        internal static string Texto(double[] c)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Nodos; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(((int)Math.Round(c[i] * 10.0)).ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }
        internal static double[] Lee(string texto)
        {   // (la curva guardada D lleva ya el -T: puede pasar de +2,5 donde T baja; el tope de la curva del billar (CurvaMaxDb) sigue mandando)
            if (string.IsNullOrEmpty(texto)) return null;
            string[] p = texto.Split(';');
            if (p.Length != Nodos) return null;
            double[] c = new double[Nodos];
            for (int i = 0; i < Nodos; i++)
            {
                int d;
                if (!int.TryParse(p[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out d) || d < -(int)(MaxGuardadaDb * 10) || d > (int)(MaxGuardadaDb * 10)) return null;
                c[i] = d / 10.0;
            }
            return c;
        }
        internal static bool TextoVale(string t) { return t != null && (t.Length == 0 || Lee(t) != null); }
        // UNA HUELLA CORTA de la curva (para la de la medida de cada cancion: 8 cifras hexadecimales del FNV-1a de las decimas de dB)
        internal static string Huella(double[] c)
        {
            if (c == null) return "";
            uint h = 2166136261u;
            for (int i = 0; i < c.Length; i++)
            {
                int d = (int)Math.Round(c[i] * 10.0);
                h = (h ^ (uint)(d & 0xFF)) * 16777619u; h = (h ^ (uint)((d >> 8) & 0xFF)) * 16777619u;
            }
            return h.ToString("x8", CultureInfo.InvariantCulture);
        }
    }
}
