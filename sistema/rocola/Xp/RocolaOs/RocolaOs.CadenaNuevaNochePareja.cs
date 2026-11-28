// P9 «LA NOCHE PAREJA ENTRE CANCIONES» (decision del dueno del 28-11-2026 sobre «El MP3 al maximo»; CADENA_NUEVA_A.md, «Las mejoras del
// 28-11-2026»). De noche, ademas del volumen (FactorNoche: los mismos dB para todas), el estante de graves de noche (SalaLocal: -8 dB en 120 Hz
// de fabrica, 12 de madrugada) y el corte del grave (80 Hz, Butterworth de cuarto orden en fase lineal, mezclado: GraveMono.DeNoche en la A; en
// la B, dentro de su paso alto si pasa de el) le quitan mas sonoridad a una cancion con mucho grave que a una sin el: medido en la revision
// (scratchpad mejoras-audio/revision/s5_noche.py), una cumbia aplastada pierde 3,3 LU y un bolero 0,8. Asi, de noche, las canciones dejaban de
// sonar parejas.
//   LA CUENTA (al armar cada cancion, en la pantalla, con su espectro en tercios de la medida nueva y la ponderacion K): cuanto le quitan esos
//   filtros (dL de la cancion) y cuanto a la TIPICA (la mediana de los tercios medidos de la biblioteca, RocolaOsPicosEq.Tipico; con menos de 3
//   medidas no hay tipica y no se compensa), para cada punto de la noche: los graves de noche de 0 a 12 dB (de medio en medio) y la mezcla del
//   corte de 0 a 1 (de 0,1 en 0,1), una tabla de 25 x 11. La compensacion es la MITAD de la diferencia: (dL tipica - dL cancion) / 2 (para no
//   devolverle el grave a los vecinos: la cumbia sigue bajando mas que el bolero, la mitad de lo de antes), de +-3 dB como mucho, y nunca deja la
//   cancion mas fuerte que de dia (el factor de la noche por la compensacion no pasa de 1).
//   EN EL HILO DEL SONIDO solo se LEE: los graves y la mezcla que publica el reloj de la pantalla (PublicaNoche, g466: SalaLocal.GravesNocheDb y
//   GraveMono.NocheMezcla, volatile) y la tabla ya hecha, interpolada. Sigue la misma rampa de una hora (y la de la madrugada, y «Probar»): nada
//   sigue a la musica. De dia (los dos en 0) el factor es exactamente 1: bit a bit como sin esto.
//   EL DISCO CONTINUO (a3): la que entra sin pausa detras de la anterior del mismo disco lleva la misma tabla que la que suena (sin escalon).
// Sin medida (Spotify la primera vez, una sin medir) o sin tipica: sin compensacion (lo de antes).
using System;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private sealed class RocolaOsNochePareja
        {
            internal const double GPaso = 0.5, GMax = 12.0, MPaso = 0.1;
            internal const int NG = 25, NM = 11;
            internal const double Parte = 0.5, TopeDb = 3.0;
            private readonly float[] db = new float[NG * NM];   // la compensacion (dB) en cada punto de la noche
            internal double CompletaDb { get { return db[NG * NM - 1]; } }   // con la noche entera (12 dB de graves y el corte entero)
            internal double En(double g, double m) { return 20.0 * Math.Log10(Factor((float)g, (float)m)); }
            internal double DlCancion8, DlTipica8;              // (la bitacora y las pruebas) lo que quitan 8 dB de graves y el corte entero

            // el factor (lineal) con esos graves de noche (dB) y esa mezcla del corte: exactamente 1 de dia
            internal float Factor(float g, float m)
            {
                if (!(g > 0f) && !(m > 0f)) return 1f;
                double x = Math.Max(0.0, Math.Min(GMax, g)) / GPaso, y = Math.Max(0.0, Math.Min(1.0, m)) / MPaso;
                int i = Math.Min(NG - 2, (int)x), j = Math.Min(NM - 2, (int)y);
                double fx = x - i, fy = y - j;
                double a = db[i * NM + j], b = db[(i + 1) * NM + j], c = db[i * NM + j + 1], d = db[(i + 1) * NM + j + 1];
                double v = (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
                return (float)Math.Pow(10.0, v / 20.0);
            }
            // lo de ahora (el hilo del sonido: solo lee lo que publica el reloj)
            internal float Factor() { return Factor(SalaLocal.GravesNocheDb, GraveMono.NocheMezcla); }

            // LA TABLA de una cancion: 'corte' da, por frecuencia, la amplitud del corte entero frente al dia (1 donde no corta); null si no hay
            internal static RocolaOsNochePareja Para(float[] tercios, float[] tipicos, int tasa, Func<double, double> corte)
            {
                if (tercios == null || tipicos == null || tercios.Length < RocolaOsMedidaNueva.Bandas || tipicos.Length < RocolaOsMedidaNueva.Bandas) return null;
                int B = RocolaOsMedidaNueva.Bandas;
                double[] kw = RocolaOsKPesoDb(tasa);
                double[] pc = new double[B], pt = new double[B];
                double sc = 0, st = 0;
                for (int b = 0; b < B; b++)
                {
                    if (kw[b] < -150) continue;
                    pc[b] = Math.Pow(10.0, (tercios[b] + kw[b]) / 10.0); sc += pc[b];
                    pt[b] = Math.Pow(10.0, (tipicos[b] + kw[b]) / 10.0); st += pt[b];
                }
                if (!(sc > 0) || !(st > 0)) return null;
                double[][] sh = Estantes(tasa);
                double[] hp = new double[B];
                for (int b = 0; b < B; b++) { double f = RocolaOsMedidaNueva.Hz(b); hp[b] = corte != null ? Math.Max(0.0, Math.Min(1.0, corte(f))) : 1.0; }
                RocolaOsNochePareja r = new RocolaOsNochePareja();
                double[] a2 = new double[B];
                for (int j = 0; j < NM; j++)
                {
                    double m = j * MPaso;
                    for (int b = 0; b < B; b++) { double a = (1.0 - m) + m * hp[b]; a2[b] = a * a; }
                    for (int i = 0; i < NG; i++)
                    {
                        double[] s = sh[i];
                        double ec = 0, et = 0;
                        for (int b = 0; b < B; b++) { double w = s[b] * a2[b]; ec += pc[b] * w; et += pt[b] * w; }
                        double dlc = 10.0 * Math.Log10(Math.Max(1e-30, ec / sc)), dlt = 10.0 * Math.Log10(Math.Max(1e-30, et / st));
                        double v = (i == 0 && j == 0) ? 0.0 : Parte * (dlt - dlc);
                        r.db[i * NM + j] = (float)Math.Max(-TopeDb, Math.Min(TopeDb, v));
                        if (i == 16 && j == NM - 1) { r.DlCancion8 = dlc; r.DlTipica8 = dlt; }
                    }
                }
                return r;
            }
            // el estante de graves de noche (el de SalaLocal: RBJ en 120 Hz, Q 0,7071) en potencia, por tercio, para cada punto de 0 a 12 dB
            private static readonly object cerrojo = new object();
            private static double[][] estantes; private static int estantesTasa;
            private static double[][] Estantes(int tasa)
            {
                lock (cerrojo)
                {
                    if (estantes != null && estantesTasa == tasa) return estantes;
                    double w = 2.0 * Math.PI * SalaLocal.GravesHz / tasa;
                    double[][] e = new double[NG][];
                    double[] c = new double[5];
                    for (int i = 0; i < NG; i++)
                    {
                        e[i] = new double[RocolaOsMedidaNueva.Bandas];
                        if (i == 0) { for (int b = 0; b < e[i].Length; b++) e[i][b] = 1.0; continue; }
                        SalaLocal.Estante(false, -i * GPaso, Math.Sin(w), Math.Cos(w), out c[0], out c[1], out c[2], out c[3], out c[4]);
                        for (int b = 0; b < e[i].Length; b++)
                        {
                            double f = RocolaOsMedidaNueva.Hz(b);
                            e[i][b] = f < 0.5 * tasa ? Math.Pow(10.0, EcualizadorDueno.MagDb(c, 0, 2.0 * Math.PI * f / tasa) / 10.0) : 1.0;
                        }
                    }
                    estantes = e; estantesTasa = tasa;
                    return e;
                }
            }
        }

        // LA DE ESTA CANCION en esta receta (en la pantalla, al armarla): su medida, la tipica de la biblioteca y el corte de noche de su cadena (la A:
        // el de GraveMono.DeNoche; la B: el de dentro de su paso alto, frente al de dia). null: sin compensacion.
        private RocolaOsNochePareja RocolaOsNocheParejaDe(RocolaOsReceta r, float corteNocheHz)
        {
            try
            {
                if (r == null || r.Medida == null || r.Medida.Muda || r.Medida.Tercios == null) return null;
                float[] tt, tp; RocolaOsPicosEq.Tipico(r.Cadena, out tt, out tp);
                if (tt == null) return null;
                Func<double, double> corte = null;
                if (r.Cadena == 'A')
                {
                    if (corteNocheHz > 0f) { double fc = corteNocheHz; corte = f => RocolaOsBillar2Curva.PasoAlto(f, fc); }
                }
                else
                {
                    RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes();
                    double n = NocheCorteHz();
                    if (p.ConPasoAlto && n > p.PasoAltoHz)
                    {
                        double pa = p.PasoAltoHz; int o = p.Orden;
                        corte = f => { double d = RocolaOsBillar2Curva.PasoAlto(f, pa, o); return d > 1e-9 ? RocolaOsBillar2Curva.PasoAlto(f, n, o) / d : 0.0; };
                    }
                }
                return RocolaOsNochePareja.Para(r.Medida.Tercios, tt, r.Tasa, corte);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "la noche pareja (sin ella)", ex); return null; }
        }
    }
}
