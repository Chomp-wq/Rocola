// LA GANANCIA DE LA CADENA NUEVA (CADENA_NUEVA.md §1.2, §5): UNA por cancion (o por disco), decidida antes de sonar y fija toda la cancion.
//   g (dB) = min(T - L', C - TP')
//   T = nivel_lufs (-18 de fabrica), C = techo_dbtp (-1). L' y TP' = lo medido de la salida de la cadena a ganancia 1 (RocolaOsMedidaNueva) MAS
//   lo que le hara lo que va despues y no se midio: el ecualizador del dueno de esa memoria (para L', con el espectro de tercios de la cancion
//   por la curva, con la ponderacion K, y sin espectro el tipico de la biblioteca; para TP', lo que sube de verdad su pico con los picos de las
//   sondas de la cancion y la respuesta al impulso de la curva: RocolaOs.CadenaNuevaPicos.cs, a1 del 28-11-2026; hasta entonces, lo maximo de la
//   curva), el tono parejo si esta puesto (lo maximo de su curva) y, con agudos_mp3, medio dB mas de pico. Las que no caben quedan mas bajas (no hay limitador). Sin la medida: una ESTIMACION CONSERVADORA de las
//   tablas viejas de XP (su LKFS y su pico + 3 dB), fija toda la cancion; sin nada, -8 LUFS y +3 dBTP.
// DISCOS (la racha de hoy, NivelDisco.cs, con sus reglas: dos pistas medidas o mas, la mitad del disco y la propia cancion; no en los
// recopilatorios, con mas de 5 dB entre la mas fuerte y la mas baja): una sola ganancia del disco con L' = la media de energia de sus pistas
// (por lo que duran) y TP' = el mayor. (28-11-2026) El modo (por disco o cancion por cancion) lo decide la PRIMERA pista de la racha y las demas
// lo siguen (b10); y la que entra SIN PAUSA detras de la anterior del mismo disco lleva la ganancia de la que suena mientras quepa en su techo
// (a3: sin escalon; la regla de los recopilatorios no parte un disco continuo).
// SPOTIFY: su medida (de la cadena nueva, hecha mientras sono entera) o, la primera vez, una FIJA ESTIMADA de las de Spotify ya medidas (la
// mediana de su L' y de su TP' con 1,5 dB de margen; con menos de 5, las de rocola_spotify_niveles.txt de XP con su pico de muestra + 2 dB).
// LA SUSTITUCION INVISIBLE: la medida de la version de Spotify o, sin ella, la de tu MP3.
// NADA MAS mueve el nivel: ni limitador, ni preganancias, ni el margen E3, ni el parejo del billar, ni el «al limite». Un toque en Ctrl+F3 no
// cambia la ganancia de la que suena (la cadena nueva no tiene LevelTap que ApplyNormNow toque). El modo noche va aparte (el reloj).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    public partial class Form1
    {
        internal const double RocolaOsAgudosMargenDb = 0.5, RocolaOsSpotifyMargenDb = 1.5, RocolaOsEstimaPicoDb = 3.0;
        internal const int RocolaOsSpotifyMinimo = 5;

        // la ponderacion K (dB) en el centro de cada tercio, a esa tasa (para estimar lo que cambia la sonoridad)
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, double[]> rocolaOsKwPorTasa = new System.Collections.Concurrent.ConcurrentDictionary<int, double[]>();
        internal static double[] RocolaOsKPesoDb(int tasa)
        {
            return rocolaOsKwPorTasa.GetOrAdd(tasa, delegate (int t)
            {
                double[] e1 = MedidorBs1770.Estante(t), e2 = MedidorBs1770.PasoAlto(t);
                double[] k = new double[RocolaOsMedidaNueva.Bandas];
                for (int b = 0; b < k.Length; b++)
                {
                    double f = RocolaOsMedidaNueva.Hz(b);
                    k[b] = f < 0.5 * t ? EcualizadorDueno.MagDb(e1, 0, 2 * Math.PI * f / t) + EcualizadorDueno.MagDb(e2, 0, 2 * Math.PI * f / t) : -200;
                }
                return k;
            });
        }
        private static double[] RocolaOsHzTercios()
        {
            double[] hz = new double[RocolaOsMedidaNueva.Bandas];
            for (int b = 0; b < hz.Length; b++) hz[b] = RocolaOsMedidaNueva.Hz(b);
            return hz;
        }
        // LO QUE SUBE LA SONORIDAD una curva (dB por tercio) sobre una cancion con ese espectro (dB por tercio, relativo): puro. Sin espectro (28-11-2026,
        // a1), el TIPICO de la biblioteca (la mediana de los tercios medidos con esa cadena) y, sin nada medido, el de un ruido rosa; ya no lo
        // maximo que sube la curva (que daba por hecho que toda la musica estaba en la banda subida).
        internal static double RocolaOsDeltaL(float[] tercios, double[] curva, int tasa, char cadena = 'A')
        {
            if (curva == null) return 0.0;
            if (tercios == null || tercios.Length < RocolaOsMedidaNueva.Bandas)
            {
                float[] tt, tp; RocolaOsPicosEq.Tipico(cadena, out tt, out tp);
                tercios = tt ?? RocolaOsPicosEq.Rosa;
            }
            double[] kw = RocolaOsKPesoDb(tasa);
            double sin = 0, con = 0;
            for (int b = 0; b < RocolaOsMedidaNueva.Bandas; b++)
            {
                double p = Math.Pow(10.0, (tercios[b] + kw[b]) / 10.0);
                sin += p; con += p * Math.Pow(10.0, curva[b] / 10.0);
            }
            return sin > 0 ? 10.0 * Math.Log10(con / sin) : 0.0;
        }
        // LO MAXIMO QUE SUBE una curva de biquads entre 20 Hz y 20 kHz (200 puntos logaritmicos): para TP' del tono parejo, conservador
        internal static double RocolaOsMaxSube(Func<double[], double[]> respuesta, int tasa)
        {
            double tope = Math.Min(20000.0, 0.49 * tasa);
            double[] hz = new double[200];
            for (int i = 0; i < hz.Length; i++) hz[i] = 20.0 * Math.Exp(Math.Log(tope / 20.0) * i / (hz.Length - 1));
            double[] r = respuesta(hz);
            double mx = 0; foreach (double v in r) if (v > mx) mx = v;
            return mx;
        }

        // LO QUE LE AÑADE A L Y A TP lo que va despues de lo medido (el EQ del dueno, el tono parejo, los agudos). 'tpDb' es el pico real antes del
        // EQ del dueno y 'picos' los de las sondas de esa cancion (null: los tipicos): con ellos, lo que sube de verdad su pico (RocolaOsPicosEq,
        // a1 del 28-11-2026; hasta entonces, lo maximo de la curva). 'otros': lo del tono parejo y los agudos (sin el EQ del dueno).
        private void RocolaOsDespues(RocolaOsReceta r, float[] tercios, double tpDb, float[] picos, out double dl, out double dtp, out double otros)
        {
            RocolaOsDespuesCon(r, RocolaOsEqBarras(r), tercios, tpDb, picos, out dl, out dtp, out otros);
        }
        internal static void RocolaOsDespuesCon(RocolaOsReceta r, int[] eq, float[] tercios, double tpDb, float[] picos, out double dl, out double dtp, out double otros)
        {
            dl = 0; dtp = 0; otros = 0;
            int tasa = r.Tasa;
            bool hayEq = false; if (eq != null) foreach (int m in eq) if (m != 0) hayEq = true;
            double[] hzT = RocolaOsHzTercios();
            // (la 59) con «grave limpio» o la nota, UNA sola curva (ecualizador + tono parejo + grave): sumar las partes por separado dejaria de mas
            double[] junta = r.Cadena == 'B' && RocolaOsGrave.PicoDb(tercios, tasa) > 0.0 ? RocolaOsGrave.CurvaDb(tercios, tasa, hzT) : null;
            double dlEq = 0;   // lo que suma SOLO el ecualizador del dueno
            if (hayEq)
            {
                double[] ce = EcualizadorDueno.Respuesta(eq, tasa, hzT);
                if (r.TonoDb != null) dlEq = RocolaOsDeltaL(tercios, ce, tasa, r.Cadena);
                if (junta != null) for (int i = 0; i < junta.Length; i++) junta[i] += ce[i];
                else dl += RocolaOsDeltaL(tercios, ce, tasa, r.Cadena);
                float[] tt, tipicos = null;
                if (picos == null) RocolaOsPicosEq.Tipico(r.Cadena, out tt, out tipicos);
                dtp += RocolaOsPicosEq.SubeDb(eq, tasa, tpDb, picos, tipicos);
            }
            if (r.TonoDb != null)
            {
                double[] g = TonoParejoGanancias(r.TonoDb, tasa);
                double[] ct = TonoParejoRespuesta(g, tasa, hzT);
                if (junta != null) for (int i = 0; i < junta.Length; i++) junta[i] += ct[i];
                else dl += RocolaOsDeltaL(tercios, ct, tasa, r.Cadena);
                otros += RocolaOsMaxSube(h => TonoParejoRespuesta(g, tasa, h), tasa);
            }
            if (r.Agudos) otros += RocolaOsAgudosMargenDb;
            if (junta != null) { dl += RocolaOsDeltaL(tercios, junta, tasa, r.Cadena); otros += RocolaOsGrave.PicoDb(tercios, tasa); }
            dtp += otros;
            if (r.Cadena == 'B' && (junta != null || r.TonoDb != r.TonoEnteroDb && r.TonoEnteroDb != null)) RocolaOsTopaGrave(r, eq, hayEq, tercios, tpDb, picos, ref dl, ref dtp, ref otros);
            // (la 59) DE NOCHE la tecnica 25 tampoco sube por la GANANCIA: al bajar otras bandas la cancion queda menos sonora, la ganancia subiria y con
            // ella el grave (hasta 1,6 dB). No suena mas fuerte que sin la 25 (con grave limpio o nota, «sin la 25» es el ecualizador mas esa pieza).
            if (r.Cadena == 'B' && r.TonoDb != null && RocolaOsGrave.DeNoche)
            {
                if (junta != null)
                {
                    double[] sin = RocolaOsGrave.CurvaDb(tercios, tasa, hzT);
                    if (hayEq) { double[] ce = EcualizadorDueno.Respuesta(eq, tasa, hzT); for (int i = 0; i < sin.Length; i++) sin[i] += ce[i]; }
                    dlEq = RocolaOsDeltaL(tercios, sin, tasa, r.Cadena);
                }
                if (dl < dlEq) dl = dlEq;
            }
        }
        // (la 59) CON «GRAVE LIMPIO» O LA NOTA, EL GRAVE NUNCA QUEDA MAS FUERTE QUE APAGADO: se hace tambien la cuenta de apagado (sin la pieza y con el
        // tono parejo entero) y la ganancia no puede pasar de aquella mas lo que quita la curva en el punto de 40 a 180 Hz donde menos quita. De noche,
        // ademas, no sube nada (vecinos). Con dl y dtp por debajo de esos topes, g = min(g, g_apagado + margen).
        private static void RocolaOsTopaGrave(RocolaOsReceta r, int[] eq, bool hayEq, float[] tercios, double tpDb, float[] picos, ref double dl, ref double dtp, ref double otros)
        {
            int tasa = r.Tasa;
            float[] entero = r.TonoEnteroDb ?? r.TonoDb;
            double[] hzT = RocolaOsHzTercios(), hzG = RocolaOsGrave.GraveHz;
            double dl0 = 0, dtp0 = 0;
            if (hayEq)
            {
                float[] tt, tipicos = null;
                if (picos == null) RocolaOsPicosEq.Tipico(r.Cadena, out tt, out tipicos);
                dl0 += RocolaOsDeltaL(tercios, EcualizadorDueno.Respuesta(eq, tasa, hzT), tasa, r.Cadena);
                dtp0 += RocolaOsPicosEq.SubeDb(eq, tasa, tpDb, picos, tipicos);
            }
            double[] quita = RocolaOsGrave.CurvaDb(tercios, tasa, hzG);
            for (int i = 0; i < quita.Length; i++) quita[i] = -quita[i];
            if (entero != null)
            {
                double[] g0 = TonoParejoGanancias(entero, tasa);
                dl0 += RocolaOsDeltaL(tercios, TonoParejoRespuesta(g0, tasa, hzT), tasa, r.Cadena);
                dtp0 += RocolaOsMaxSube(h => TonoParejoRespuesta(g0, tasa, h), tasa);
                double[] a = TonoParejoRespuesta(g0, tasa, hzG), b = r.TonoDb != null ? TonoParejoRespuesta(TonoParejoGanancias(r.TonoDb, tasa), tasa, hzG) : new double[hzG.Length];
                for (int i = 0; i < quita.Length; i++) quita[i] += a[i] - b[i];
            }
            if (r.Agudos) dtp0 += RocolaOsAgudosMargenDb;
            double margen = double.MaxValue; foreach (double v in quita) margen = Math.Min(margen, v);
            if (RocolaOsNocheAhora < 0.999f || RocolaOsNocheQuitaGrave() || RocolaOsGrave.DeNoche) margen = Math.Min(margen, 0.0);
            if (dl < dl0 - margen) dl = dl0 - margen;
            if (dtp < dtp0 - margen) { otros += dtp0 - margen - dtp; dtp = dtp0 - margen; }
        }
        private static double RocolaOsG(double l, double tp)
        {
            double g = Math.Max(RocolaOsCadenasNuevas.GananciaMinDb, Math.Min(RocolaOsCadenasNuevas.GananciaMaxDb, Math.Min(RocolaOsCadenasNuevas.T - l, RocolaOsCadenasNuevas.C - tp)));
            if (double.IsNaN(g) || double.IsInfinity(g)) g = 0;   // (30-11-2026, revision) un NaN de la medida o la estimacion dejaria toda la salida en silencio
            return g;
        }
        private static string RocolaOsD1(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        // lo de esta cancion para el tope del EQ y el disco continuo (RocolaOsReceta: TpAntesEqDb, PicosEq, DtpOtrosDb, TechoDb)
        private static double RocolaOsAnota(RocolaOsReceta r, double l, double tpAntes, float[] picos, double dtp, double otros)
        {
            double tp = tpAntes + dtp;
            r.PicoRealDb = RocolaOsPicoDe(r);   // (la 59, pico_real) medido de verdad, si lo hay
            if (!double.IsNaN(r.PicoRealDb)) tp = r.PicoRealDb;
            r.LDb = l;
            r.TpAntesEqDb = tpAntes; r.PicosEq = picos; r.DtpOtrosDb = otros; r.TechoDb = RocolaOsCadenasNuevas.C - tp;
            RocolaOsGolpesAnota(r, l, tp);   // (la 59)
            return RocolaOsG(l, tp);
        }
        // el pico guardado de esta cancion con este ajuste (con su margen), solo de dia y con pico_real; NaN: la cuenta de siempre
        private static double RocolaOsPicoDe(RocolaOsReceta r)
        {
            if (r.Cadena != 'B' || r.Midiendo || r.Ruta == null || !RocolaOsPicoReal.Puesto || RocolaOsEqAutoDeNoche()) return double.NaN;
            return RocolaOsPicoReal.Busca(r.Ruta, RocolaOsPicoReal.Huella(r, RocolaOsEqBarras(r))) + RocolaOsPicoReal.MargenDb;
        }

        // LA GANANCIA DE ESTA CANCION en esta receta (en dB); r.Como dice de donde salio. En el hilo de la pantalla. 'anterior': la que suena, si esta
        // entra SIN PAUSA detras de ella (la siguiente pista del mismo disco, en el relevo; null si no).
        private double RocolaOsGananciaNueva(RocolaOsReceta r, Track t, Track original, bool sombra, RocolaOsArmada anterior = null)
        {
            double g = RocolaOsGananciaSuya(r, t, original, sombra);
            // EL DISCO CONTINUO (a3 del 28-11-2026): la que entra sin pausa lleva la MISMA ganancia que la que suena (la del disco, si la racha va por
            // disco; si no, la de la pista anterior), mientras quepa en su techo: sin escalon en el cambio de pista. La regla de los recopilatorios
            // no parte un disco continuo.
            RocolaOsGananciaPieza ga = anterior != null ? anterior.Ganancia : null;
            if (ga != null && anterior.Receta != null && anterior.Receta.Cadena == r.Cadena && !double.IsNaN(r.TechoDb))
            {
                double gAnt = ga.EfectivaDb;
                double gc = Math.Max(RocolaOsCadenasNuevas.GananciaMinDb, Math.Min(gAnt, r.TechoDb));
                r.GolpesDb = RocolaOsGolpesContinuo(r.GolpesDb, r.TechoDb, gAnt, gc, ga.Golpes, DateTime.Now);   // (la 59) la misma que la anterior tambien con los golpes
                r.Como = "disco continuo: la de la anterior, " + RocolaOsD1(gAnt) + " dB" + (gc < gAnt - 1e-9 ? " bajada a su techo (" + RocolaOsD1(gc) + ")" : "") + "; la suya seria " + RocolaOsD1(g) + " (" + r.Como + ")";
                return gc;
            }
            return g;
        }

        // la suya (sin el disco continuo): la racha, lo medido, la sustitucion, Spotify, la estimacion
        private double RocolaOsGananciaSuya(RocolaOsReceta r, Track t, Track original, bool sombra)
        {
            double dl, dtp, ot;
            bool spotify = (t.Path ?? "").StartsWith("spotify:", StringComparison.Ordinal);
            // 1) DISCO EN RACHA (no con Spotify ni en la sustitucion): el modo (por disco o cancion por cancion) lo decide la PRIMERA pista de la
            //    racha (b10 del 28-11-2026: antes, si la 2 se pedia con la 1 ya sonando, la 1 iba por pista y la 2 por disco)
            if (!sombra && !spotify && original != null && original.Path != null)
            {
                double gd;
                if (RocolaOsRacha(r, original, t.Path, out gd)) return gd;
            }
            // 2) LO MEDIDO de esta cancion
            if (r.Medida != null)
            {
                if (r.Medida.Muda) { r.Como = (r.Como.Length > 0 ? r.Como + "; " : "") + "medida: muda"; r.TechoDb = RocolaOsCadenasNuevas.C; return 0.0; }
                RocolaOsDespues(r, r.Medida.Tercios, r.Medida.TpDb, r.Medida.PicosEq, out dl, out dtp, out ot);
                r.Como = (r.Como.Length > 0 ? r.Como + "; " : "") + "medida " + RocolaOsD1(r.Medida.Lufs) + " LUFS, " + RocolaOsD1(r.Medida.TpDb) + " dBTP" + (dl != 0 || dtp != 0 ? " (despues +" + RocolaOsD1(dl) + " LU, +" + RocolaOsD1(dtp) + " dB de pico)" : "");
                return RocolaOsAnota(r, r.Medida.Lufs + dl, r.Medida.TpDb, r.Medida.PicosEq, dtp, ot);
            }
            // 3) LA SUSTITUCION: la de tu MP3
            if (sombra && original != null && original.Path != null)
            {
                RocolaOsMedidaNueva mp3 = RocolaOsMedidaTabla.Valida(original.Path, r.Cadena);
                if (mp3 != null && mp3.Alg == RocolaOsMedidaNueva.Algoritmo && !mp3.Muda)
                {
                    RocolaOsDespues(r, mp3.Tercios, mp3.TpDb, mp3.PicosEq, out dl, out dtp, out ot);
                    r.Como = "la de Spotify sin medir: con la medida de tu MP3 (" + RocolaOsD1(mp3.Lufs) + " LUFS, " + RocolaOsD1(mp3.TpDb) + " dBTP)";
                    // (55, SP, B7) lo de Spotify llega normalizado por Soloist: mas bajo que tu MP3 (RocolaOs.SustituidaNivel.cs); sustituida_nivel=0 = como antes
                    if (RocolaOsSustituidaNivel.Activa)
                    {
                        // (la 58) llega a una sonoridad casi fija: la mediana de las de Spotify medidas; con el MP3 danado, sin su pico ni sus picos
                        RocolaOsSustituidaNivel.Supuesta su = RocolaOsSustituidaNivel.FijaActiva ? RocolaOsSustituidaNivel.Supone(RocolaOsSustituidaNivel.NivelDe(r.Cadena), mp3.Lufs, mp3.TpCurvaDb) : null;
                        if (su != null)
                        {
                            float[] pk = su.Danado ? null : mp3.PicosEq;
                            if (su.Danado) RocolaOsDespues(r, mp3.Tercios, su.Tp, null, out dl, out dtp, out ot);
                            r.Como += "; lo de Spotify llega " + su.Como;
                            return RocolaOsAnota(r, su.L + dl, su.Tp, pk, dtp, ot);
                        }
                        RocolaOsSustituidaNivel.Delta sd = RocolaOsSustituidaNivel.De(r.Cadena);
                        r.Como += "; lo de Spotify llega normalizado: " + sd.Como;
                        return RocolaOsAnota(r, mp3.Lufs + sd.L + dl, mp3.TpDb + sd.Tp, mp3.PicosEq, dtp, ot);
                    }
                    return RocolaOsAnota(r, mp3.Lufs + dl, mp3.TpDb, mp3.PicosEq, dtp, ot);
                }
            }
            // 4) SPOTIFY LA PRIMERA VEZ: fija, estimada de las de Spotify medidas
            if (spotify && !sombra)
            {
                double l, tp; string como;
                RocolaOsSpotifyEstimada(r, out l, out tp, out como);
                RocolaOsDespues(r, null, tp, null, out dl, out dtp, out ot);
                r.Como = "Spotify la primera vez: fija, estimada (" + como + ")";
                return RocolaOsAnota(r, l + dl, tp, null, dtp, ot);
            }
            // 5) SIN MEDIR: las tablas viejas de XP, conservador
            string p = sombra && original != null ? original.Path : t.Path;
            double le, tpe; string ce;
            bool[] deB = new bool[1];
            RocolaOsEstimaVieja(p, out le, out tpe, out ce, r.Cadena, deB);
            RocolaOsEstimaParaB(r, p, ref le, ref tpe, ref ce, deB[0]);   // (28-11-2026: la B, con su A medida o con lo que la curva le hace a una media; RocolaOs.MedidaArreglos.cs)
            RocolaOsDespues(r, null, tpe, null, out dl, out dtp, out ot);
            r.Como = (r.Como.Length > 0 ? r.Como + "; " : "") + "sin medir: " + ce;
            return RocolaOsAnota(r, le + dl, tpe, null, dtp, ot);
        }

        // LA RACHA (b10): la carpeta de la racha que va y el modo que decidio su primera pista. true con la ganancia del disco si va por disco; false
        // si va cancion por cancion (r.Como lo dice) o no hay racha.
        private string rocolaOsRachaCarpeta; private bool rocolaOsRachaDisco;
        private int[] rocolaOsRachaBarras;   // (la 59) las barras automaticas de la primera pista: con ellas se cuenta el disco (son las que van a sonar)
        private bool RocolaOsRacha(RocolaOsReceta r, Track original, string ruta, out double g)
        {
            g = 0;
            string carpeta = CarpetaDe(original.Path);
            if (string.IsNullOrEmpty(carpeta)) return false;
            // la que sono (o suena) justo antes de esta, como RachaDeDisco
            PlayItem np = nowPlaying, antes = null;
            if (np != null && ReferenceEquals(np.Song, original)) antes = sonoAntes;
            else if (queue.Count > 0 && queue[0] != null && ReferenceEquals(queue[0].Song, original)) antes = np;
            bool sigue = rocolaOsRachaCarpeta != null && string.Equals(rocolaOsRachaCarpeta, carpeta, StringComparison.OrdinalIgnoreCase) && MismaCarpeta(antes, carpeta);
            List<Track> disco = RachaDeDisco(original);
            bool medida = r.Medida != null && !r.Medida.Muda;
            if (!sigue)
            {   // la PRIMERA de la racha (o suelta): decide el modo con las reglas de siempre
                rocolaOsRachaBarras = r.BarrasAuto;
                bool porDisco = disco != null && medida && RocolaOsGananciaDisco(r, disco, ruta, true, out g);
                rocolaOsRachaCarpeta = carpeta; rocolaOsRachaDisco = porDisco; rocolaOsRachaBarras = r.BarrasAuto;
                return porDisco;
            }
            if (rocolaOsRachaDisco && disco != null && medida && RocolaOsGananciaDisco(r, disco, ruta, false, out g)) return true;
            if (!rocolaOsRachaDisco) r.Como = "la racha va cancion por cancion (lo decidio su primera pista)";
            return false;
        }

        // la estimacion conservadora de lo que XP ya sabe: su integrada (LKFS, del decodificado de 16 bits) y su pico + 3 dB; sin integrada, su
        // estimacion K-RMS (sin picos: +3 dBTP); sin nada, -8 LUFS y +3 dBTP
        private void RocolaOsEstimaVieja(string ruta, out double l, out double tp, out string como, char cadena = 'A', bool[] deB = null)
        {
            // (4-12-2026, encargo N) lo de XP sigue siendo el dato; el error de cada dato se APRENDE de la biblioteca (RocolaOs.CadenaNuevaEstima.cs).
            // Con la B se aprende de sus propias medidas si hay bastantes (deB[0]: entonces ya cuenta lo que la B le hace: no se suma otra vez) y, si no,
            // de las de la A (y la B le suma lo suyo despues, como antes).
            RocolaOsAprendida k = RocolaOsAprendidaDe(cadena);
            bool propia = cadena == 'B';
            if (cadena == 'B' && (k == null || (k.NAbs < RocolaOsAprendida.Minimo && k.NInteg < RocolaOsAprendida.Minimo && k.NRms < RocolaOsAprendida.Minimo && k.NGan < RocolaOsAprendida.Minimo)))
            { k = RocolaOsAprendidaDe('A'); propia = false; }
            double t = RocolaOsCadenasNuevas.T, c = RocolaOsCadenasNuevas.C; bool ap;
            l = -8.0; tp = RocolaOsEstimaPicoDb; como = "nada de XP: -8 LUFS y +3 dBTP supuestos";
            if (ruta != null)
            {
                SonoridadIntegrada s = new SonoridadIntegrada(); bool hay;
                lock (integCerrojo) hay = integCache != null && integCache.TryGetValue(ruta, out s);
                if (hay && s.Valida && !s.Muda && !float.IsNaN(s.Lkfs))
                {
                    // (revision del orquestador, 4-12-2026) lo de la B solo vale si salen DE ELLA la sonoridad y el pico: con la mitad aprendida de la B
                    // y la otra mitad de la constante, ParaB ya no le sumaria a esa otra mitad lo que la B le hace (el pico de la B se quedaba corto)
                    if (propia && !RocolaOsAprendidaEntera(k, 'i', s.ConPicos, t, c)) { k = RocolaOsAprendidaDe('A'); propia = false; }
                    RocolaOsEstimaConAprendida(k, 'i', s.Lkfs, s.ConPicos ? s.PicoDb : double.NaN, t, c, out l, out tp, out como, out ap);
                    if (deB != null) deB[0] = propia && ap;
                    return;
                }
                if (RocolaOsEstimaEtiqueta(ruta, false, out l, out tp, out como)) return;   // (P10: el ReplayGain 2 del MP3, antes que el K-RMS; RocolaOs.MedidaArreglos.cs)
                float rms;
                if (loudCache != null && loudCache.TryGetValue(ruta, out rms) && rms > 1e-5f)
                {
                    if (propia && !RocolaOsAprendidaEntera(k, 'r', false, t, c)) { k = RocolaOsAprendidaDe('A'); propia = false; }
                    RocolaOsEstimaConAprendida(k, 'r', 2.32 + 20.0 * Math.Log10(rms), double.NaN, t, c, out l, out tp, out como, out ap);
                    if (deB != null) deB[0] = propia && ap;
                    return;
                }
                if (RocolaOsEstimaEtiqueta(ruta, true, out l, out tp, out como)) return;   // (P10: el de la etiqueta LAME)
            }
            if (propia && !RocolaOsAprendidaEntera(k, 'n', false, t, c)) { k = RocolaOsAprendidaDe('A'); propia = false; }
            RocolaOsEstimaConAprendida(k, 'n', 0, double.NaN, t, c, out l, out tp, out como, out ap);
            if (deB != null) deB[0] = propia && ap;
        }

        // SPOTIFY LA PRIMERA VEZ: la mediana de las de Spotify medidas en la cadena nueva (L' con su espectro por lo que va despues); con menos de 5, las
        // de XP (rocola_spotify_niveles.txt: LKFS y pico de muestra + 2 dB); sin nada, -8 LUFS y +1 dBTP
        private void RocolaOsSpotifyEstimada(RocolaOsReceta r, out double l, out double tp, out string como)
        {
            // (la 59, PENDIENTE-59 punto 1; bitacora del bar del 19-12-2026: 3 de 13 de Spotify sin medir usaron «la suya medida por XP» y salieron 1,5 a 3,4 dB
            // bajo el objetivo; las 10 con la mediana de abajo salieron como los MP3) con spotify_primera_fija, primero la mediana de las de Spotify medidas
            // en la cadena nueva; la de XP de esa cancion solo si aun no hay bastantes medidas. 0 = lo de la 58 (la de XP primero), bit a bit
            bool fija = RocolaOsCadenaNuevaSpotify.PrimeraFija;
            if (!fija && RocolaOsSpotifySuya(r, out l, out tp, out como)) return;   // (28-11-2026: ESA cancion medida por XP, antes que la mediana; RocolaOs.MedidaArreglos.cs)
            List<double> ls = new List<double>(), tps = new List<double>();
            // (la 59) con la B, primero solo las de la curva de ahora (medidas o puenteadas); con menos de las necesarias, todas como antes
            List<double> lv = new List<double>(), tv = new List<double>();
            foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.DeSpotify(r.Cadena))
            {
                if (m.Muda) continue;
                ls.Add(m.Lufs); tps.Add(m.TpCurvaDb);   // (la 59) sin el margen de las puenteadas: aqui abajo se pone el de siempre
                if (r.Cadena != 'B' || RocolaOsMedidaTabla.HuellaVale(m.HuellaB)) { lv.Add(m.Lufs); tv.Add(m.TpCurvaDb); }
            }
            if (lv.Count >= RocolaOsSpotifyMinimo) { ls = lv; tps = tv; }
            if (ls.Count >= RocolaOsSpotifyMinimo)
            {
                l = RocolaOsMediana(ls); tp = RocolaOsMediana(tps) + RocolaOsSpotifyMargenDb;
                como = "mediana de " + ls.Count + " de Spotify medidas: " + RocolaOsD1(l) + " LUFS, " + RocolaOsD1(tp - RocolaOsSpotifyMargenDb) + " dBTP + " + (RocolaOsDudas59.Va ? "1.5" : "1,5") + " dB";
                return;
            }
            if (fija && RocolaOsSpotifySuya(r, out l, out tp, out como)) return;   // (la 59: con menos de las necesarias, la de XP de esa cancion como antes)
            ls.Clear(); tps.Clear();
            foreach (RocolaOsSpotifyNivela.Medida m in RocolaOsSpotifyNivela.Tabla.Values)
            {
                if (float.IsNaN(m.Lkfs) || float.IsInfinity(m.Lkfs) || m.Lkfs < -60f) continue;
                ls.Add(m.Lkfs); tps.Add(m.PicoDb);
            }
            if (ls.Count >= RocolaOsSpotifyMinimo)
            {
                l = RocolaOsMediana(ls); tp = RocolaOsMediana(tps) + 2.0;
                como = "mediana de " + ls.Count + " medidas por XP: " + RocolaOsD1(l) + " LKFS, pico " + RocolaOsD1(tp - 2.0) + " + 2 dB";
                return;
            }
            l = -8.0; tp = 1.0; como = "sin bastantes medidas: -8 LUFS y +1 dBTP supuestos";
        }
        internal static double RocolaOsMediana(List<double> v)
        {
            if (v == null || v.Count == 0) return double.NaN;
            List<double> s = new List<double>(v); s.Sort();
            int n = s.Count;
            return n % 2 == 1 ? s[n / 2] : 0.5 * (s[n / 2 - 1] + s[n / 2]);
        }

        // (la 59, fallas 9) en la cuenta del disco, cada pista con SU tono (tecnica 25): antes iban todas con el de la que suena y la ganancia
        // del disco cambiaba de una pista a otra. Como al armar (RocolaOs.CadenaNueva.cs)
        private void RocolaOsTonoDePista(RocolaOsReceta r, string ruta)
        {
            if (r.Cadena == 'A') { r.TonoDb = RocolaOsTonoPedidoNuevo(ruta); return; }
            if (r.BarrasAuto != null) return;   // (la 59) con el ecualizador automatico la 25 no va en la B
            r.TonoEnteroDb = RocolaOsTonoPedidoNuevo(ruta);
            r.TonoDb = RocolaOsGrave.SinGrave(r.TonoEnteroDb);
        }

        // EL DISCO: la ganancia unica de la racha (como GananciaDeDisco, con las medidas nuevas)
        private bool RocolaOsGananciaDisco(RocolaOsReceta r, List<Track> pistas, string ruta, bool recopilatorio, out double g)
        {
            g = 0;
            double peso = 0, pot = 0, tpMax = -200; int medidas = 0; bool esta = false;
            double lMin = double.MaxValue, lMax = double.MinValue;
            foreach (Track tr in pistas)
            {
                if (tr == null || tr.Path == null) continue;
                RocolaOsMedidaNueva m = string.Equals(tr.Path, ruta, StringComparison.OrdinalIgnoreCase) ? r.Medida : RocolaOsMedidaTabla.Busca(tr.Path, r.Cadena);
                if (m == null || m.Alg != RocolaOsMedidaNueva.Algoritmo || m.Muda) continue;
                double dl, dtp, ot;
                float[] tono = r.TonoDb, entero = r.TonoEnteroDb;
                int[] barras = r.BarrasAuto;
                bool otra = !string.Equals(tr.Path, ruta, StringComparison.OrdinalIgnoreCase);
                if (otra && barras != null) r.BarrasAuto = rocolaOsRachaBarras ?? barras;   // (la 59) en el disco seguido suenan las de la primera
                if (RocolaOsTecnicas.TonoNuevo && otra) RocolaOsTonoDePista(r, tr.Path);
                RocolaOsDespues(r, m.Tercios, m.TpDb, m.PicosEq, out dl, out dtp, out ot);
                r.BarrasAuto = barras; r.TonoDb = tono; r.TonoEnteroDb = entero;
                double real = otra ? double.NaN : RocolaOsPicoDe(r);   // (la 59, pico_real) el de esta; las demas, la cuenta
                if (!double.IsNaN(real)) dtp = real - m.TpDb;
                if (!otra) { r.TpAntesEqDb = m.TpDb; r.PicosEq = m.PicosEq; r.DtpOtrosDb = ot; r.TechoDb = RocolaOsCadenasNuevas.C - (m.TpDb + dtp); r.PicoRealDb = real; }
                double lp = m.Lufs + dl, w = Math.Max(1.0, m.Segundos);
                pot += w * Math.Pow(10.0, lp / 10.0); peso += w; medidas++;
                if (m.Segundos >= 30) { if (m.Lufs < lMin) lMin = m.Lufs; if (m.Lufs > lMax) lMax = m.Lufs; }
                tpMax = Math.Max(tpMax, m.TpDb + dtp);
                if (string.Equals(tr.Path, ruta, StringComparison.OrdinalIgnoreCase)) esta = true;
            }
            if (!esta || medidas < 2 || medidas * 2 < pistas.Count || !(peso > 0)) return false;
            if (recopilatorio && lMax > lMin && lMax - lMin > DispersionDiscoDb) return false;   // recopilatorio: cancion por cancion (solo al decidir el modo de la racha, en su primera pista: b10)
            double l = 10.0 * Math.Log10(pot / peso);
            g = RocolaOsG(l, tpMax); RocolaOsGolpesAnota(r, l, tpMax);   // (la 59)
            r.LDb = l;
            r.Como = "el disco (" + medidas + " de " + pistas.Count + " pistas medidas): " + RocolaOsD1(l) + " LUFS, pico real " + RocolaOsD1(tpMax) + " dBTP";
            return true;
        }

        // EL TONO PAREJO de una cancion (tono_parejo): lo que su huella de tono (rocola_eq.txt de XP, 8 bandas) se aparta del objetivo (el de XP:
        // la media de las sanas o su IA), a la mitad, y de +-3 dB como mucho; nada por encima de su corte de agudos; una cancion muy lejos del
        // objetivo se toca menos (como XP: queria sonar asi). null si no tiene huella o no hay objetivo.
        private float[] RocolaOsTonoPedido(string ruta)
        {
            float[] c;
            if (ruta == null || eqAvg == null || eqCache == null) return null;
            if (!eqCache.TryGetValue(ruta, out c) || c == null || c.Length < EqLen || c[EqFingerprint] != EqVersionOriginal) return null;
            float[] meta = eqAvg;
            float corte = c[EqCut];
            double dif = 0; int nb = 0;
            for (int b = 0; b < 8; b++) { if (corte > 100f && EqCentros[b] > corte / 1.25f) continue; dif += Math.Abs(meta[b] - c[b]); nb++; }
            if (nb == 0) return null;
            dif /= nb;
            double fuerza = dif <= 3.0 ? 0.5 : Math.Max(0.25, 0.5 - 0.05 * (dif - 3.0));
            float[] p = new float[8]; bool algo = false;
            for (int b = 0; b < 8; b++)
            {
                if (corte > 100f && EqCentros[b] > corte / 1.25f) continue;   // por encima del corte no hay musica que subir
                double v = fuerza * (meta[b] - c[b]);
                v = Math.Max(-RocolaOsTonoMaxDb, Math.Min(RocolaOsTonoMaxDb, v));
                if (Math.Abs(v) < 0.1) v = 0;
                p[b] = (float)v; if (v != 0) algo = true;
            }
            return algo ? p : null;
        }
    }

    // (la 59, PENDIENTE-59 punto 1) la clave de «Spotify la primera vez: la cuenta fija»; la declara la funcion de la sustitucion (RocolaOs.Calidad.cs)
    internal static class RocolaOsCadenaNuevaSpotify
    {
        internal const string ClavePrimeraFija = "spotify_primera_fija";
        internal static bool PrimeraFija { get { return RocolaOs.Activo && RocolaOs.AjusteSiNo(ClavePrimeraFija); } }
    }
}
