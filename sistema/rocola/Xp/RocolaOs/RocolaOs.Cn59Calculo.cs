// EL CIELO NUEVO DE LA 59, LAS CUENTAS DEL AIRE (traducidas de la maqueta, cielo.src.js): la tabla de lo que queda del sol (T), la luz multiple (M) y
// las bovedas de 36 x 36 de la luz del sol y de la luna. Sin tarjeta. Se hacen en UN hilo de fondo (nice 19) solo cuando el sol, la luna o la bruma se
// movieron lo suficiente, en dos juegos que se turnan (sin memoria nueva). Las cuentas van en double y se guardan en float, como en la maqueta.
using System;
using System.Threading;

namespace Rocola
{
    // UN JUEGO: las tablas y las cuatro bovedas de un sol, una luna y una bruma
    internal sealed class RocolaOsCnJuego
    {
        internal const int NM = 160, NH = 40, MU = 20, MH = 12, NX = 36, NY = 36;
        internal readonly float[] TT = new float[NM * NH * 3], MM = new float[MU * MH * 3];
        internal readonly float[] SA = new float[NX * NY * 4], SB = new float[NX * NY * 4], LA = new float[NX * NY * 4], LB = new float[NX * NY * 4];
        internal double AlS = double.NaN, AlL = double.NaN, Bruma = double.NaN;   // con que se hicieron (NaN: nada)
    }

    // LAS CUENTAS DEL AIRE (una instancia por quien calcula: lleva sus cajones de trabajo)
    internal sealed class RocolaOsCnAire
    {
        private const int NM = RocolaOsCnJuego.NM, NH = RocolaOsCnJuego.NH, MU = RocolaOsCnJuego.MU, MH = RocolaOsCnJuego.MH, NX = RocolaOsCnJuego.NX, NY = RocolaOsCnJuego.NY;
        private const double Rg = 6360, Rt = 6460, PI = Math.PI;
        private static readonly double HH = Math.Sqrt(Rt * Rt - Rg * Rg);
        private double bruma = 1;                                   // «haze» de la maqueta
        private double d0, d1, d2;                                  // las tres densidades
        private double e0, e1, e2;                                  // lo que apaga el aire
        private readonly double[] s3 = new double[3], p3 = new double[3];
        private readonly double[] dr = new double[24 * 3];

        internal RocolaOsCnAire()
        {
            for (int i = 0; i < 24; i++)
            {
                double z = 1 - 2 * (i + .5) / 24, f = i * 2.399963, r = Math.Sqrt(1 - z * z);
                dr[i * 3] = r * Math.Cos(f); dr[i * 3 + 1] = z; dr[i * 3 + 2] = r * Math.Sin(f);
            }
        }
        internal static double Lim(double v, double a = 0, double b = 1) { return v < a ? a : v > b ? b : v; }
        internal static double Su(double a, double b, double v) { v = Lim((v - a) / (b - a)); return v * v * (3 - 2 * v); }

        private void Ext(double h)
        {
            d0 = Math.Exp(-h / 8); d1 = Math.Exp(-h / 1.2) * bruma; d2 = Math.Max(0, 1 - Math.Abs(h - 25) / 15);
            e0 = 5.802e-3 * d0 + 4.44e-3 * d1 + .65e-3 * d2; e1 = 13.558e-3 * d0 + 4.44e-3 * d1 + 1.881e-3 * d2; e2 = 33.1e-3 * d0 + 4.44e-3 * d1 + .085e-3 * d2;
        }
        private void HaceT(float[] TT)
        {
            for (int j = 0; j < NH; j++)
            {
                double rho = HH * j / (NH - 1), r = Math.Sqrt(rho * rho + Rg * Rg);
                for (int i = 0; i < NM; i++)
                {
                    double dm = Rt - r, dM = rho + HH, d = Math.Max(1e-3, dm + (dM - dm) * i / (NM - 1)), mu = Lim((HH * HH - rho * rho - d * d) / (2 * r * d), -1, 1);
                    double a = 0, b = 0, c = 0;
                    const int N = 40;
                    for (int k = 0; k < N; k++)
                    {
                        double u = (k + .5) / N, t = d * u * u, w = 2 * u * d / N, h = Math.Max(0, Math.Sqrt(r * r + t * t + 2 * r * t * mu) - Rg);
                        Ext(h); a += e0 * w; b += e1 * w; c += e2 * w;
                    }
                    int q = (j * NM + i) * 3; TT[q] = (float)Math.Exp(-a); TT[q + 1] = (float)Math.Exp(-b); TT[q + 2] = (float)Math.Exp(-c);
                }
            }
        }
        // lo que queda de la luz del sol a la altura h, con el sol a mu (0 si lo tapa el mundo). Puro (lee solo la tabla): lo usa tambien la pantalla
        internal static void LuzEn(float[] TT, double h, double mu, double[] o)
        {
            double r = Rg + Math.Max(h, 1e-3), rho = Math.Sqrt(r * r - Rg * Rg), mh = -rho / r, v = Su(mh - .0075, mh + .0075, mu);
            if (v <= 0) { o[0] = o[1] = o[2] = 0; return; }
            mu = Math.Max(mu, mh + 1e-4);
            double d = -r * mu + Math.Sqrt(Math.Max(0, r * r * (mu * mu - 1) + Rt * Rt)), dm = Rt - r, x = Lim((d - dm) / (rho + HH - dm)) * (NM - 1), y = rho / HH * (NH - 1);
            int i = (int)Math.Min(NM - 2, x), j = (int)Math.Min(NH - 2, y); double fx = x - i, fy = y - j;
            int q = (j * NM + i) * 3, p = NM * 3; double A = (1 - fx) * (1 - fy) * v, B = fx * (1 - fy) * v, C = (1 - fx) * fy * v, D = fx * fy * v;
            for (int k = 0; k < 3; k++) o[k] = TT[q + k] * A + TT[q + 3 + k] * B + TT[q + p + k] * C + TT[q + p + 3 + k] * D;
        }
        private void HaceM(RocolaOsCnJuego s)
        {
            float[] MM = s.MM;
            Span<double> L = stackalloc double[3], F = stackalloc double[3], T = stackalloc double[3], sc = stackalloc double[3];
            for (int j = 0; j < MH; j++)
            {
                double h0 = .05 + 60 * ((double)j / (MH - 1)) * ((double)j / (MH - 1)), r = Rg + h0;
                for (int i = 0; i < MU; i++)
                {
                    double ms = -.35 + 1.35 * i / (MU - 1), sx = Math.Sqrt(Math.Max(0, 1 - ms * ms));
                    L.Clear(); F.Clear();
                    for (int n = 0; n < 24; n++)
                    {
                        double v0 = dr[n * 3], mu = dr[n * 3 + 1], q = r * r * (mu * mu - 1), d = -r * mu + Math.Sqrt(Math.Max(0, q + Rt * Rt)); bool suelo = false;
                        if (mu < 0 && q + Rg * Rg > 0) { d = -r * mu - Math.Sqrt(q + Rg * Rg); suelo = true; }
                        const int N = 14; T[0] = T[1] = T[2] = 1;
                        for (int k = 0; k < N; k++)
                        {
                            double u = (k + .5) / N, t = d * u * u, w = 2 * u * d / N, rr = Math.Sqrt(r * r + t * t + 2 * r * t * mu), h = Math.Max(0, rr - Rg);
                            Ext(h);
                            double drr = d0, dmi = d1;
                            LuzEn(s.TT, h, (r * ms + t * (v0 * sx + mu * ms)) / rr, s3);
                            sc[0] = 5.802e-3 * drr + 3.996e-3 * dmi; sc[1] = 13.558e-3 * drr + 3.996e-3 * dmi; sc[2] = 33.1e-3 * drr + 3.996e-3 * dmi;
                            for (int c = 0; c < 3; c++)
                            {
                                double xc = c == 0 ? e0 : c == 1 ? e1 : e2, e = Math.Exp(-xc * w), g = (1 - e) / Math.Max(1e-9, xc) * T[c] * sc[c];
                                L[c] += g * s3[c] / (4 * PI); F[c] += g; T[c] *= e;
                            }
                        }
                        if (suelo)
                        {
                            double mg = (r * ms + d * (v0 * sx + mu * ms)) / Rg;
                            LuzEn(s.TT, 0, mg, s3);
                            for (int c = 0; c < 3; c++) L[c] += T[c] * s3[c] * Math.Max(0, mg) * .25 / PI;
                        }
                    }
                    int qq = (j * MU + i) * 3;
                    for (int c = 0; c < 3; c++) MM[qq + c] = (float)(L[c] / 24 / (1 - Math.Min(.96, F[c] / 24)));
                }
            }
        }
        private static void Multi(float[] MM, double h, double mu, double[] o)
        {
            double y = Math.Sqrt(Lim((h - .05) / 60)) * (MH - 1), x = Lim((mu + .35) / 1.35) * (MU - 1);
            int i = (int)Math.Min(MU - 2, x), j = (int)Math.Min(MH - 2, y); double a = x - i, b = y - j; int q = (j * MU + i) * 3, p = MU * 3;
            for (int c = 0; c < 3; c++) o[c] = (MM[q + c] * (1 - a) + MM[q + 3 + c] * a) * (1 - b) + (MM[q + p + c] * (1 - a) + MM[q + p + 3 + c] * a) * b;
        }
        // la boveda para un astro a la altura al: NX rumbos (0 = hacia el astro) por NY alturas (0 = horizonte)
        private void Boveda(RocolaOsCnJuego s, double al, float[] A, float[] B)
        {
            double ms = Math.Sin(al), sx = Math.Cos(al), r = Rg + .6;
            Span<double> T = stackalloc double[3], a = stackalloc double[3], b = stackalloc double[3];
            for (int j = 0; j < NY; j++)
            {
                double q0 = (double)j / (NY - 1), el = q0 * q0 * PI / 2 + .002, mu = Math.Sin(el), ce = Math.Cos(el), d = -r * mu + Math.Sqrt(r * r * (mu * mu - 1) + Rt * Rt);
                for (int i = 0; i < NX; i++)
                {
                    double ca = Math.Cos((double)i / (NX - 1) * PI), cs = ce * ca * sx + mu * ms, pr = 3 / (16 * PI) * (1 + cs * cs);
                    T[0] = T[1] = T[2] = 1; a.Clear(); b.Clear();
                    const int N = 20;
                    for (int k = 0; k < N; k++)
                    {
                        double u = (k + .5) / N, t = d * u * u, w = 2 * u * d / N, rr = Math.Sqrt(r * r + t * t + 2 * r * t * mu), h = rr - Rg;
                        Ext(h);
                        double dy = d0, dm = d1 * 3.996e-3, mz = (r * ms + t * cs) / rr;
                        LuzEn(s.TT, h, mz, s3); Multi(s.MM, h, mz, p3);
                        for (int c = 0; c < 3; c++)
                        {
                            double xc = c == 0 ? e0 : c == 1 ? e1 : e2, ry = (c == 0 ? 5.802e-3 : c == 1 ? 13.558e-3 : 33.1e-3) * dy, ex = Math.Exp(-xc * w), g = (1 - ex) / Math.Max(1e-9, xc) * T[c];
                            a[c] += g * (ry * pr * s3[c] + (ry + dm) * p3[c]); b[c] += g * dm * s3[c]; T[c] *= ex;
                        }
                    }
                    int q = (j * NX + i) * 4;
                    A[q] = (float)a[0]; A[q + 1] = (float)a[1]; A[q + 2] = (float)a[2]; A[q + 3] = 1f;
                    B[q] = (float)b[0]; B[q + 1] = (float)b[1]; B[q + 2] = (float)b[2]; B[q + 3] = 1f;
                }
            }
        }
        internal const double SinSol = -.32;   // (18 grados bajo la raya: de ahi para abajo las bovedas del sol van en cero)
        // LLEVA EL JUEGO a ese sol, luna y bruma (solo lo que cambio). Sin memoria nueva.
        internal void Calcula(RocolaOsCnJuego s, double alS, double alL, double haze)
        {
            if (haze != s.Bruma) { bruma = haze; HaceT(s.TT); HaceM(s); s.Bruma = haze; s.AlS = s.AlL = double.NaN; }
            bruma = haze;
            if (alS != s.AlS)
            {
                if (alS > SinSol) Boveda(s, alS, s.SA, s.SB); else { Array.Clear(s.SA); Array.Clear(s.SB); }
                s.AlS = alS;
            }
            if (alL != s.AlL)
            {
                if (alL > -.05) Boveda(s, Math.Max(.001, alL), s.LA, s.LB); else { Array.Clear(s.LA); Array.Clear(s.LB); }
                s.AlL = alL;
            }
        }
    }

    // LOS DOS JUEGOS Y SU HILO. La pantalla pide (Pide) y recoge (Recoge); mientras el hilo trabaja solo toca el juego que la pantalla no mira.
    internal sealed class RocolaOsCnHilo
    {
        private readonly RocolaOsCnJuego[] juegos = { new RocolaOsCnJuego(), new RocolaOsCnJuego() };
        private readonly AutoResetEvent pide = new AutoResetEvent(false);
        private double qS, qL, qB; private RocolaOsCnJuego qEn;     // el encargo (lo escribe la pantalla antes de Set)
        private RocolaOsCnJuego hecho;
        private bool arrancado, pidiendo;
        internal RocolaOsCnJuego Ahora;                             // el que mira la pantalla (null: aun no hay)
        // cuanto se tiene que mover el sol para rehacer su boveda (rad): junto al horizonte, donde la exposicion cambia deprisa, menos (sin escalones de brillo)
        internal static double PasoSol(double al) { return al > -.2 && al < .25 ? .001 : .0026; }
        internal double UltimoMs;                                   // cuanto tardo el ultimo (para la bitacora y las pruebas)
        internal bool Ocupado { get { return pidiendo; } }
        internal void Pide(double alS, double alL, double haze)
        {
            if (pidiendo) return;
            if (!arrancado) { arrancado = true; RocolaOs.Hilo("cielo-nuevo-aire", Trabaja); }
            qEn = Ahora == juegos[0] ? juegos[1] : juegos[0]; qS = alS; qL = alL; qB = haze;
            pidiendo = true; pide.Set();
        }
        // si hay uno nuevo, pasa a ser el de ahora. Devuelve el que se miraba antes (null si no habia) y true
        internal bool Recoge(out RocolaOsCnJuego antes)
        {
            antes = Ahora;
            RocolaOsCnJuego h = Volatile.Read(ref hecho);
            if (h == null) return false;
            hecho = null; Ahora = h; pidiendo = false;
            return true;
        }
        private void Trabaja()
        {
            RocolaOsCnAire aire = new RocolaOsCnAire();
            var reloj = new System.Diagnostics.Stopwatch();
            while (true)
            {
                pide.WaitOne();
                RocolaOsCnJuego en = qEn;
                reloj.Restart();
                aire.Calcula(en, qS, qL, qB);
                UltimoMs = reloj.Elapsed.TotalMilliseconds;
                Volatile.Write(ref hecho, en);
            }
        }
    }
}
