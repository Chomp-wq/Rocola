// ROCOLA OS (la 55, encargo SP, B7): LA SUSTITUIDA NO SUENA BAJA LA PRIMERA VEZ. Soloist entrega lo de Spotify normalizado (sus versiones miden de
// -15 a -17 LUFS en la B contra los -10 de los MP3 del bar; no hay opcion documentada para quitarlo: su --help no trae nada y modificarlo esta
// prohibido por los terminos) y la sustitucion invisible, la PRIMERA vez (sin la medida de la version de Spotify), usaba la medida de TU MP3: la
// ganancia se calculaba para un -10 y lo que sale es un -15, hasta ~5 dB mas bajo.
//
// LO QUE HACE (clave sustituida_nivel=1, de fabrica; 0 = como antes, bit a bit): para esa primera vez la medida de tu MP3 se corrige con lo que
// la rocola APRENDE de las parejas que ya tienen las dos medidas (la de tu MP3 y la de la version de Spotify, medida en vivo cuando sono entera):
// la MEDIANA de (sonoridad de Spotify - sonoridad del MP3) y la de los picos. Con menos de 5 parejas, una constante prudente (-3 dB, la mitad de lo
// tipico). Siempre PRUDENTE: la correccion se queda un dB corta (nunca sube mas de lo que dice la mediana menos 1 dB), nunca es positiva (jamas
// baja una), tiene tope de 8 dB, y el pico de Spotify que se supone es el del MP3 mas la correccion MENOS fuerte de las dos (la de la sonoridad
// o la del pico), asi que el techo C = -1 dBTP sigue mandando como con una medida entera. Sigue siendo UNA ganancia FIJA por cancion decidida
// antes de su primer cuadro; en cuanto la version de Spotify suena entera se guarda SU medida y desde la siguiente vez manda esa, como hoy.
// (Una pedida de Spotify sin medida, no sustituida, ya usa la mediana de las de Spotify medidas: no cambia.)
//
// Se recalcula como mucho cada 2 min (al arrancar la cancion, en el hilo de la pantalla: unos cientos de busquedas en memoria, sin disco).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rocola
{
    internal static class RocolaOsSustituidaNivel
    {
        internal const string Clave = "sustituida_nivel";
        internal const int Minimo = 5;
        internal const double ConstanteDb = -3.0, MargenDb = 1.0, TopeDb = 8.0, VigenciaMs = 120000;

        internal sealed class Delta { internal double L, Tp; internal int N; internal string Como; }
        private static readonly object cerrojo = new object();
        private static Delta a, b; private static long aMs = long.MinValue, bMs = long.MinValue;

        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.AjusteSiNo(Clave); } }

        // lo que se le suma (dB, <= 0) a la sonoridad y al pico de tu MP3 para suponer los de su version de Spotify
        internal static Delta De(char cadena)
        {
            lock (cerrojo)
            {
                long ahora = Environment.TickCount64;
                if (cadena == 'B') { if (b == null || ahora - bMs > VigenciaMs) { b = Calcula('B'); bMs = ahora; } return b; }
                if (a == null || ahora - aMs > VigenciaMs) { a = Calcula('A'); aMs = ahora; }
                return a;
            }
        }
        internal static void Olvida() { lock (cerrojo) { a = null; b = null; aMs = long.MinValue; bMs = long.MinValue; } }

        // la cuenta (pura: se prueba con listas)
        internal static Delta Cuenta(List<double> dl, List<double> dtp)
        {
            Delta d = new Delta { N = dl.Count };
            if (dl.Count >= Minimo)
            {
                double ml = Form1.RocolaOsMediana(dl), mt = dtp.Count >= Minimo ? Form1.RocolaOsMediana(dtp) : ml;
                double l = Math.Max(-TopeDb, Math.Min(0.0, ml + MargenDb));
                double t = Math.Max(-TopeDb, Math.Min(0.0, mt + MargenDb));
                d.L = l; d.Tp = Math.Max(l, t);
                d.Como = "aprendida de " + dl.Count + " parejas medidas: " + D1(ml) + " dB de sonoridad (" + D1(mt) + " de pico), prudente " + D1(l) + " dB";
            }
            else
            {
                d.L = ConstanteDb; d.Tp = ConstanteDb;
                d.Como = "pocas parejas medidas (" + dl.Count + "): " + D1(ConstanteDb) + " dB supuestos";
            }
            return d;
        }
        private static string D1(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

        // `rocola-xp --prueba-sustituida-nivel`: la cuenta pura
        internal static int Prueba(string[] args)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = delegate (string d, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + d); if (ok) bien++; else mal++; };
            Delta d0 = Cuenta(new List<double>(), new List<double>());
            si("sin parejas: la constante prudente (-3 dB en sonoridad y pico)", d0.L == ConstanteDb && d0.Tp == ConstanteDb && d0.N == 0);
            Delta d4 = Cuenta(new List<double> { -5, -5, -5, -5 }, new List<double> { -5, -5, -5, -5 });
            si("4 parejas (menos de 5): la constante", d4.L == ConstanteDb);
            List<double> l = new List<double> { -5.2, -4.8, -5.5, -6.0, -4.9, -5.1 }, t = new List<double> { -5.0, -5.0, -5.0, -5.0, -5.0, -5.0 };
            Delta d6 = Cuenta(l, t);
            si("6 parejas: la mediana (-5,15) menos un dB de prudencia = -4,15", Math.Abs(d6.L - (-4.15)) < 1e-9 && d6.N == 6);
            si("el pico supuesto nunca baja mas que la sonoridad (el techo manda)", d6.Tp >= d6.L - 1e-12);
            Delta dp = Cuenta(new List<double> { -5, -5, -5, -5, -5 }, new List<double> { -1, -1, -1, -1, -1 });
            si("si los picos de Spotify bajan menos que la sonoridad, el pico se supone mas alto (gana menos): Tp = 0", dp.Tp == 0.0 && dp.L == -4.0);
            Delta dm = Cuenta(new List<double> { 2, 3, 2.5, 2, 3 }, new List<double> { 2, 3, 2.5, 2, 3 });
            si("si Spotify saliera MAS fuerte que tu MP3: 0 (nunca se baja una)", dm.L == 0.0 && dm.Tp == 0.0);
            Delta dg = Cuenta(new List<double> { -15, -15, -15, -15, -15 }, new List<double> { -15, -15, -15, -15, -15 });
            si("tope de " + TopeDb + " dB", dg.L == -TopeDb);
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }

        private static Delta Calcula(char cadena)
        {
            List<double> dl = new List<double>(), dtp = new List<double>();
            try
            {
                // lo medido de Spotify por id, y su pareja (la tuya)
                Dictionary<string, RocolaOsMedidaNueva> sp = new Dictionary<string, RocolaOsMedidaNueva>(StringComparer.Ordinal);
                foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.DeSpotify(cadena))
                {
                    if (m.Muda || m.Segundos < 30 || double.IsInfinity(m.Lufs) || (cadena == 'B' && m.HuellaB != RocolaOsCadenaB.HuellaAhora)) continue;
                    sp[m.Ruta] = m;
                }
                if (sp.Count > 0)
                    foreach (KeyValuePair<string, RocolaOsCalidad.Pareja> kv in RocolaOsCalidad.Pares)
                    {
                        RocolaOsCalidad.Pareja p = kv.Value;
                        if (p == null || p.Id == null || p.Verif < 0) continue;
                        RocolaOsMedidaNueva s;
                        if (!sp.TryGetValue(p.Uri, out s)) continue;
                        RocolaOsMedidaNueva t = RocolaOsMedidaTabla.Busca(p.Ruta, cadena);
                        if (t == null || t.Alg != RocolaOsMedidaNueva.Algoritmo || t.Muda || t.Segundos < 30 || double.IsInfinity(t.Lufs)) continue;
                        dl.Add(s.Lufs - t.Lufs); dtp.Add(s.TpDb - t.TpDb);
                    }
            }
            catch { dl.Clear(); dtp.Clear(); }
            return Cuenta(dl, dtp);
        }
    }
}
