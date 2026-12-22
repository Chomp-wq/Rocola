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
//
// (LA 58, 18-12-2026, a pedido del dueno: «Hazlo en la 58», que la primera vez no salga bajita y que no use la medida de un MP3 danado; clave
// sustituida_nivel_fija=1, de fabrica; 0 = lo de la 55 de arriba, bit a bit). LO QUE ENSENO LA BITACORA DEL BAR DEL 17-12-2026: lo de Spotify
// NO llega «tu MP3 menos tantos dB»: llega casi siempre a LA MISMA sonoridad (Soloist lo normaliza a un nivel fijo). En la B, las 252 de Spotify
// medidas: mediana -15,5 LUFS, el 90 % entre -16,3 y -14,9, la mas fuerte -14,45; las 31 parejas de esa bitacora: mediana -15,5 y 0,35 dB de
// desviacion, mientras que la diferencia contra el MP3 se desvia 2,0 dB (de -6,6 a +2,6: un MP3 bajito, «Ebrio De Amor» a -17,7, llega MAS
// fuerte de Spotify, -15,1, y la cuenta de la 55 lo subia 6 dB de mas; uno fuerte, «Ese Loco Soy Yo» a -9,4, llega a -15,3 y salia bajito).
// AHORA, con 10 o mas de Spotify medidas en esa cadena: la sonoridad supuesta es LA MEDIANA de las de Spotify medidas (sin el dB de prudencia:
// la mas fuerte de la bitacora queda 1 dB arriba, y el tope de la tecnica 10 esta para eso); el pico supuesto es el de tu MP3 bajado lo mismo
// que baja su sonoridad (el mismo «volumen» que le aplica Spotify) MAS 0,5 dB. EL MP3 DANADO: si ese pico supuesto sale mas alto que el mas
// alto de todas las de Spotify medidas mas 1 dB (algo que nunca se ha visto: «Entre Canibales», con 9,9 dBTP y sus picos casi 10 dB arriba del
// maximo, daba +3,5 contra +1,3 de la mas alta), la medida de tu MP3 no se usa para nada: el pico supuesto es el percentil 90 de los de
// Spotify, y lo que sube el ecualizador se cuenta con los picos tipicos, como una de Spotify sin pareja. Con menos de 10, lo de la 55.
// Con las 31 parejas de la bitacora (simulado: nivel -24, techo -8, el ecualizador como +3,8 dB de pico): la mediana de lo que sale contra lo
// que daria la medida de verdad pasa de -1,2 dB a -0,6, las que salen mas de 1 dB abajo de 18 a 8 y las de mas de 1 dB arriba de 5 a 2 (con
// la 55 hasta +6,2; ahora hasta +1,3); «Entre Canibales» de -7,4 dB a +0,5.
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
        internal static void Olvida() { lock (cerrojo) { a = null; b = null; aMs = long.MinValue; bMs = long.MinValue; na = null; nb = null; naMs = long.MinValue; nbMs = long.MinValue; } }

        // ---------- (la 58) lo de Spotify llega a una sonoridad casi fija ----------
        internal const string ClaveFija = "sustituida_nivel_fija";
        internal const int MinimoSpotify = 10;
        internal const double MargenPicoDb = 0.5, CreiblePicoDb = 1.0, PercentilPicoDanado = 0.90;
        internal static bool FijaActiva { get { return Activa && RocolaOs.AjusteSiNo(ClaveFija); } }
        // lo medido de las de Spotify de esa cadena: la mediana de su sonoridad, el pico mas alto y el percentil 90 de los picos
        internal sealed class Nivel { internal double L, TpMax, Tp90; internal int N; }
        // lo que se supone de la version de Spotify de tu MP3
        internal sealed class Supuesta { internal double L, Tp; internal bool Danado; internal string Como; }
        private static Nivel na, nb; private static long naMs = long.MinValue, nbMs = long.MinValue;
        internal static Nivel NivelDe(char cadena)
        {
            lock (cerrojo)
            {
                long ahora = Environment.TickCount64;
                if (cadena == 'B') { if (nb == null || ahora - nbMs > VigenciaMs) { nb = CalculaNivel('B'); nbMs = ahora; } return nb; }
                if (na == null || ahora - naMs > VigenciaMs) { na = CalculaNivel('A'); naMs = ahora; }
                return na;
            }
        }
        // la cuenta del nivel (pura: se prueba con listas)
        internal static Nivel CuentaNivel(List<double> ls, List<double> tps)
        {
            Nivel n = new Nivel { N = ls.Count, L = double.NaN, TpMax = double.NaN, Tp90 = double.NaN };
            if (ls.Count == 0 || tps.Count != ls.Count) return n;
            n.L = Form1.RocolaOsMediana(ls);
            double mx = double.NegativeInfinity; foreach (double v in tps) if (v > mx) mx = v;
            n.TpMax = mx;
            n.Tp90 = RocolaOsAprendida.Pct(new List<double>(tps), PercentilPicoDanado);
            return n;
        }
        // LA SUPOSICION (pura): null si no hay bastantes de Spotify medidas (entonces, lo de la 55)
        internal static Supuesta Supone(Nivel n, double lMp3, double tpMp3)
        {
            if (n == null || n.N < MinimoSpotify || double.IsNaN(n.L) || double.IsNaN(n.TpMax)) return null;
            Supuesta s = new Supuesta { L = n.L };
            double tp = tpMp3 + (n.L - lMp3);
            if (double.IsNaN(tp) || double.IsInfinity(tp) || tp > n.TpMax + CreiblePicoDb)
            {
                s.Danado = true; s.Tp = n.Tp90;
                s.Como = "casi siempre a la misma sonoridad, mediana de " + n.N + " de Spotify medidas: " + D1(n.L) + " LUFS; tu MP3 parece danado (con su pico de "
                    + D1(tpMp3) + " dBTP la de Spotify tendria " + D1(tp) + ", mas que la mas alta medida, " + D1(n.TpMax) + "): no se usa su medida, el pico es el percentil 90 de las de Spotify, " + D1(n.Tp90) + " dBTP";
                return s;
            }
            s.Tp = tp + MargenPicoDb;
            s.Como = "casi siempre a la misma sonoridad, mediana de " + n.N + " de Spotify medidas: " + D1(n.L) + " LUFS; el pico, el de tu MP3 bajado lo mismo ("
                + D1(tp) + " dBTP) + " + D1(MargenPicoDb) + " dB";
            return s;
        }
        private static Nivel CalculaNivel(char cadena)
        {
            List<double> ls = new List<double>(), tps = new List<double>();
            try
            {
                foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.DeSpotify(cadena))
                {
                    if (m.Muda || m.Segundos < 30 || double.IsInfinity(m.Lufs) || double.IsNaN(m.Lufs) || double.IsNaN(m.TpDb) || double.IsInfinity(m.TpDb)) continue;
                    if (cadena == 'B' && !RocolaOsMedidaTabla.HuellaVale(m.HuellaB)) continue;
                    ls.Add(m.Lufs); tps.Add(m.TpDb);
                }
            }
            catch { ls.Clear(); tps.Clear(); }
            return CuentaNivel(ls, tps);
        }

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
            // (la 58) la sonoridad casi fija de lo de Spotify; el nivel de la B en la bitacora del bar del 17-12-2026 (252 de Spotify medidas)
            Nivel nv = new Nivel { N = 252, L = -15.5, TpMax = 1.28, Tp90 = -1.56 };
            si("la 58: con menos de " + MinimoSpotify + " de Spotify medidas no supone nada (queda lo de la 55)", Supone(new Nivel { N = 9, L = -15.5, TpMax = 1.28, Tp90 = -1.56 }, -9.4, 2.7) == null && Supone(null, -9.4, 2.7) == null);
            Nivel cn = CuentaNivel(new List<double> { -15, -16, -15.5, -14.5, -16.5 }, new List<double> { -3, -2, 1, -4, -1 });
            si("la 58: el nivel es la mediana de la sonoridad y el pico mas alto", cn.N == 5 && Math.Abs(cn.L - (-15.5)) < 1e-9 && cn.TpMax == 1.0);
            Supuesta s1 = Supone(nv, -9.4, 2.7);   // «Ese Loco Soy Yo»: de Spotify midio -15,3 LUFS y -2,6 dBTP
            si("la 58: un MP3 fuerte (-9,4 LUFS, 2,7 dBTP) se supone a -15,5 LUFS y -2,9 dBTP (de Spotify midio -15,3 y -2,6)", s1 != null && !s1.Danado && s1.L == -15.5 && Math.Abs(s1.Tp - (-2.9)) < 1e-9);
            Supuesta s2 = Supone(nv, -17.7, -4.2);   // «Ebrio De Amor»: de Spotify -15,1 LUFS, MAS fuerte que el MP3
            si("la 58: un MP3 bajito (-17,7 LUFS) tambien se supone a -15,5 (de Spotify midio -15,1; la 55 lo suponia a -21,3)", s2 != null && !s2.Danado && s2.L == -15.5 && Math.Abs(s2.Tp - (-1.5)) < 1e-9);
            Supuesta s3 = Supone(nv, -9.1, 9.9);   // «Entre Canibales»: el MP3 danado (9,9 dBTP); de Spotify -15,3 y -1,05
            si("la 58: un MP3 con un pico imposible (9,9 dBTP) es danado: su pico no se usa, el percentil 90 de las de Spotify", s3 != null && s3.Danado && s3.Tp == -1.56 && s3.L == -15.5);
            Supuesta s4 = Supone(nv, -9.1, double.NaN);
            si("la 58: un MP3 sin pico (NaN) tambien es danado", s4 != null && s4.Danado && s4.Tp == -1.56);
            Supuesta s5 = Supone(nv, -10.9, 2.6);   // «40 Y 20»: el supuesto -3,3, justo abajo de la mas alta + 1 dB
            si("la 58: un pico alto pero posible no es danado", s5 != null && !s5.Danado);
            // las 31 parejas de esa bitacora (tu MP3: LUFS y dBTP; la de Spotify: LUFS y dBTP), con nivel -24 y techo -8
            double[][] pares = new double[][]
            {
                new double[] { -14.4, -3.3, -15.13, -2.51 },   // Gualberto Castro - Que Mal Amada Estas
                new double[] { -14.1, 1.8, -15.64, -1.56 },   // Jeanette - Un Dia Es Un Dia
                new double[] { -12.1, 1.2, -15.76, -3.24 },   // Los Babys - Carino
                new double[] { -13.1, 2.3, -15.82, -3.84 },   // Stayin' Alive
                new double[] { -10.4, 1.2, -15.67, -4.41 },   // Maldito Duende
                new double[] { -10.1, -0.2, -16.09, -5.25 },   // 01 - Bark at the Moon
                new double[] { -10.8, 0.3, -15.04, -4.89 },   // Venezia
                new double[] { -11.9, 0.4, -15.48, -3.13 },   // 03 - Dreamer
                new double[] { -10.1, 1.0, -15.51, -4.53 },   // En La Ciudad De La Furia
                new double[] { -10.2, 3.0, -15.49, -4.16 },   // Dancing In The Dark
                new double[] { -9.7, 2.4, -15.46, -3.74 },   // Yo Que No Vivo Sin Ti
                new double[] { -11.4, 2.7, -15.72, -2.10 },   // Por Debajo De La Mesa
                new double[] { -11.3, 2.3, -16.63, -3.58 },   // Suave
                new double[] { -10.6, 3.4, -15.49, -2.93 },   // Hoy El Aire Huele A Ti
                new double[] { -12.2, -0.2, -15.28, -3.16 },   // Nunca Voy A Olvidarte
                new double[] { -10.8, 1.1, -15.38, -3.79 },   // Si Tu Te Atreves
                new double[] { -10.3, 4.1, -15.52, -1.50 },   // La Media Vuelta
                new double[] { -14.9, -2.2, -15.63, -3.08 },   // 06-Vida de Bohemio
                new double[] { -15.1, -1.3, -15.45, -1.97 },   // 11-Que Te Importa
                new double[] { -13.3, -0.6, -16.07, -3.08 },   // 04-Una Limosna
                new double[] { -17.7, -4.2, -15.14, -1.63 },   // Ebrio De Amor (En Vivo)
                new double[] { -10.3, 1.5, -15.01, -3.64 },   // El Aguitado (En Vivo)
                new double[] { -10.8, 0.2, -15.61, -4.70 },   // 04-Is This Love (2017 Remaster)
                new double[] { -11.0, 4.5, -15.89, -2.94 },   // Bye Bye
                new double[] { -11.2, 0.7, -15.22, -3.42 },   // 12-Crimen
                new double[] { -10.9, -0.1, -15.36, -4.12 },   // Iberia Sumergida
                new double[] { -9.1, 9.9, -15.27, -1.05 },   // Entre Canibales
                new double[] { -9.3, 1.2, -15.87, -5.26 },   // 14-I Feel You
                new double[] { -9.4, 2.7, -15.33, -2.63 },   // Ese Loco Soy Yo
                new double[] { -10.9, 2.6, -15.33, -0.33 },   // 40 Y 20
                new double[] { -10.2, 0.8, -15.00, -5.36 },   // Nacimos Para Amarnos - Los Tukas
            };
            List<double> eNueva = new List<double>(), eVieja = new List<double>(), pdl = new List<double>(), pdtp = new List<double>();
            foreach (double[] p in pares) { pdl.Add(p[2] - p[0]); pdtp.Add(p[3] - p[1]); }
            Delta dv = Cuenta(pdl, pdtp);
            Func<double, double, double> g = (gl, gtp) => Math.Min(-24 - gl, -8 - gtp);
            int danados = 0; double peorL = 0;
            foreach (double[] p in pares)
            {
                Supuesta su = Supone(nv, p[0], p[1]);
                if (su.Danado) danados++;
                peorL = Math.Max(peorL, Math.Abs(su.L - p[2]));
                eNueva.Add(g(su.L, su.Tp) - g(p[2], p[3])); eVieja.Add(g(p[0] + dv.L, p[1] + dv.Tp) - g(p[2], p[3]));
            }
            double mn = Form1.RocolaOsMediana(eNueva), mv = Form1.RocolaOsMediana(eVieja), loN = double.MaxValue, hiN = double.MinValue, loV = double.MaxValue, hiV = double.MinValue;
            foreach (double v in eNueva) { loN = Math.Min(loN, v); hiN = Math.Max(hiN, v); }
            foreach (double v in eVieja) { loV = Math.Min(loV, v); hiV = Math.Max(hiV, v); }
            Console.WriteLine("      (31 parejas: lo que sale contra la medida de verdad, la 58: mediana " + D1(mn) + " dB, de " + D1(loN) + " a " + D1(hiN) + "; la 55: mediana " + D1(mv) + ", de " + D1(loV) + " a " + D1(hiV) + ")");
            si("la 58, con las 31 parejas de la bitacora: solo «Entre Canibales» sale danado y la sonoridad supuesta queda a menos de 1,2 dB de la medida en todas", danados == 1 && peorL < 1.2);
            si("la 58, con las 31 parejas: la ganancia sale a medio dB de la de verdad en la mediana, nunca 1,5 dB abajo ni 1 dB arriba", Math.Abs(mn) <= 0.5 && loN > -1.5 && hiN < 1.0);
            si("la 58, con las 31 parejas: mejor que la 55 (mediana mas cerca de 0 y menos desviada)", Math.Abs(mn) < Math.Abs(mv) && loN > loV && hiN < hiV);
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
                    if (m.Muda || m.Segundos < 30 || double.IsInfinity(m.Lufs) || (cadena == 'B' && !RocolaOsMedidaTabla.HuellaVale(m.HuellaB))) continue;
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
