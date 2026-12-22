// PROVISIONAL (rama d59-vmo): al juntar gana el RocolaOs.Cn59Calculo*.cs de la rama d59-vca. Es un traslado de las cuentas de la maqueta
// (S/cielos/cielo.src.js: aire, boveda, astros y «cuadro») para poder ver el motor de la tarjeta; sin musica ni lunas especiales.
using System;
using System.Threading;

namespace Rocola
{
    internal static partial class RocolaOsCn
    {
        private const int Nm = 160, Nh = 40, Mu = 20, Mh = 12, Nx = RocolaOsCnCuadro.Nx, Ny = RocolaOsCnCuadro.Ny;
        private const double G = Math.PI / 180, Rg = 6360, Rt = 6460, Lat = 20.67 * G, Lon = -103.35;
        private static readonly double Hh = Math.Sqrt(Rt * Rt - Rg * Rg);

        // ---- el aire (en el hilo de fondo) ----
        private sealed class Aire
        {
            private readonly float[] tt = new float[Nm * Nh * 3], mm = new float[Mu * Mh * 3];
            private double haze = 1;
            private void Ext(double h, double[] d, double[] o)
            {
                d[0] = Math.Exp(-h / 8); d[1] = Math.Exp(-h / 1.2) * haze; d[2] = Math.Max(0, 1 - Math.Abs(h - 25) / 15);
                o[0] = 5.802e-3 * d[0] + 4.44e-3 * d[1] + .65e-3 * d[2]; o[1] = 13.558e-3 * d[0] + 4.44e-3 * d[1] + 1.881e-3 * d[2]; o[2] = 33.1e-3 * d[0] + 4.44e-3 * d[1] + .085e-3 * d[2];
            }
            private void HazT()
            {
                double[] d = new double[3], e = new double[3];
                for (int j = 0; j < Nh; j++)
                {
                    double rho = Hh * j / (Nh - 1), r = Math.Sqrt(rho * rho + Rg * Rg);
                    for (int i = 0; i < Nm; i++)
                    {
                        double dm = Rt - r, dM = rho + Hh, x = Math.Max(1e-3, dm + (dM - dm) * i / (Nm - 1)), mu = Lim((Hh * Hh - rho * rho - x * x) / (2 * r * x), -1, 1);
                        double a = 0, b = 0, c = 0; const int N = 40;
                        for (int k = 0; k < N; k++)
                        {
                            double u = (k + .5) / N, t = x * u * u, w = 2 * u * x / N, h = Math.Max(0, Math.Sqrt(r * r + t * t + 2 * r * t * mu) - Rg);
                            Ext(h, d, e); a += e[0] * w; b += e[1] * w; c += e[2] * w;
                        }
                        int q = (j * Nm + i) * 3; tt[q] = (float)Math.Exp(-a); tt[q + 1] = (float)Math.Exp(-b); tt[q + 2] = (float)Math.Exp(-c);
                    }
                }
            }
            internal void Luz(double h, double mu, double[] o)
            {
                double r = Rg + Math.Max(h, 1e-3), rho = Math.Sqrt(r * r - Rg * Rg), mh = -rho / r, v = Su(mh - .0075, mh + .0075, mu);
                if (v <= 0) { o[0] = o[1] = o[2] = 0; return; }
                mu = Math.Max(mu, mh + 1e-4);
                double d = -r * mu + Math.Sqrt(Math.Max(0, r * r * (mu * mu - 1) + Rt * Rt)), dm = Rt - r, x = Lim((d - dm) / (rho + Hh - dm), 0, 1) * (Nm - 1), y = rho / Hh * (Nh - 1);
                int i = Math.Min(Nm - 2, (int)x), j = Math.Min(Nh - 2, (int)y); double fx = x - i, fy = y - j; int q = (j * Nm + i) * 3, p = Nm * 3;
                double A = (1 - fx) * (1 - fy) * v, B = fx * (1 - fy) * v, C = (1 - fx) * fy * v, D = fx * fy * v;
                for (int k = 0; k < 3; k++) o[k] = tt[q + k] * A + tt[q + 3 + k] * B + tt[q + p + k] * C + tt[q + p + 3 + k] * D;
            }
            private void HazM()
            {
                const int nd = 24; double[,] dr = new double[nd, 3];
                for (int i = 0; i < nd; i++) { double z = 1 - 2 * (i + .5) / nd, f = i * 2.399963, s = Math.Sqrt(1 - z * z); dr[i, 0] = s * Math.Cos(f); dr[i, 1] = z; dr[i, 2] = s * Math.Sin(f); }
                double[] d3 = new double[3], x3 = new double[3], s3 = new double[3], l = new double[3], fm = new double[3], tr = new double[3], sc = new double[3];
                for (int j = 0; j < Mh; j++)
                {
                    double h0 = .05 + 60 * Math.Pow(j / (double)(Mh - 1), 2), r = Rg + h0;
                    for (int i = 0; i < Mu; i++)
                    {
                        double ms = -.35 + 1.35 * i / (Mu - 1), sx = Math.Sqrt(Math.Max(0, 1 - ms * ms));
                        Array.Clear(l, 0, 3); Array.Clear(fm, 0, 3);
                        for (int n = 0; n < nd; n++)
                        {
                            double mu = dr[n, 1], q = r * r * (mu * mu - 1), d = -r * mu + Math.Sqrt(Math.Max(0, q + Rt * Rt)); bool suelo = false;
                            if (mu < 0 && q + Rg * Rg > 0) { d = -r * mu - Math.Sqrt(q + Rg * Rg); suelo = true; }
                            const int N = 14; tr[0] = tr[1] = tr[2] = 1;
                            for (int k = 0; k < N; k++)
                            {
                                double u = (k + .5) / N, t = d * u * u, w = 2 * u * d / N, rr = Math.Sqrt(r * r + t * t + 2 * r * t * mu), h = Math.Max(0, rr - Rg);
                                Ext(h, d3, x3); double de = d3[0], dmi = d3[1];
                                Luz(h, (r * ms + t * (dr[n, 0] * sx + mu * ms)) / rr, s3);
                                sc[0] = 5.802e-3 * de + 3.996e-3 * dmi; sc[1] = 13.558e-3 * de + 3.996e-3 * dmi; sc[2] = 33.1e-3 * de + 3.996e-3 * dmi;
                                for (int c = 0; c < 3; c++) { double e = Math.Exp(-x3[c] * w), g = (1 - e) / Math.Max(1e-9, x3[c]) * tr[c] * sc[c]; l[c] += g * s3[c] / (4 * Math.PI); fm[c] += g; tr[c] *= e; }
                            }
                            if (suelo) { double mg = (r * ms + d * (dr[n, 0] * sx + mu * ms)) / Rg; Luz(0, mg, s3); for (int c = 0; c < 3; c++) l[c] += tr[c] * s3[c] * Math.Max(0, mg) * .25 / Math.PI; }
                        }
                        int m = (j * Mu + i) * 3; for (int c = 0; c < 3; c++) mm[m + c] = (float)(l[c] / nd / (1 - Math.Min(.96, fm[c] / nd)));
                    }
                }
            }
            private void Multi(double h, double mu, double[] o)
            {
                double y = Math.Sqrt(Lim((h - .05) / 60, 0, 1)) * (Mh - 1), x = Lim((mu + .35) / 1.35, 0, 1) * (Mu - 1);
                int i = Math.Min(Mu - 2, (int)x), j = Math.Min(Mh - 2, (int)y); double a = x - i, b = y - j; int q = (j * Mu + i) * 3, p = Mu * 3;
                for (int c = 0; c < 3; c++) o[c] = (mm[q + c] * (1 - a) + mm[q + 3 + c] * a) * (1 - b) + (mm[q + p + c] * (1 - a) + mm[q + p + 3 + c] * a) * b;
            }
            internal void Hazlo(double ha) { haze = ha; HazT(); HazM(); }
            internal void Boveda(double al, float[] A, float[] B)
            {
                double ms = Math.Sin(al), sx = Math.Cos(al), r = Rg + .6;
                double[] P = new double[3], tr = new double[3], d3 = new double[3], x3 = new double[3], s3 = new double[3], ry = new double[3];
                for (int j = 0; j < Ny; j++)
                {
                    double e = Math.Pow(j / (double)(Ny - 1), 2) * Math.PI / 2 + .002, mu = Math.Sin(e), ce = Math.Cos(e), d = -r * mu + Math.Sqrt(r * r * (mu * mu - 1) + Rt * Rt);
                    for (int i = 0; i < Nx; i++)
                    {
                        double ca = Math.Cos(i / (double)(Nx - 1) * Math.PI), cs = ce * ca * sx + mu * ms, pr = 3 / (16 * Math.PI) * (1 + cs * cs); tr[0] = tr[1] = tr[2] = 1;
                        int q = (j * Nx + i) * 4; const int N = 20;
                        for (int k = 0; k < N; k++)
                        {
                            double u = (k + .5) / N, t = d * u * u, w = 2 * u * d / N, rr = Math.Sqrt(r * r + t * t + 2 * r * t * mu), h = rr - Rg;
                            Ext(h, d3, x3); double de = d3[0], dm = d3[1] * 3.996e-3, mz = (r * ms + t * cs) / rr;
                            Luz(h, mz, s3); Multi(h, mz, P); ry[0] = 5.802e-3 * de; ry[1] = 13.558e-3 * de; ry[2] = 33.1e-3 * de;
                            for (int c = 0; c < 3; c++) { double ex = Math.Exp(-x3[c] * w), g = (1 - ex) / Math.Max(1e-9, x3[c]) * tr[c]; A[q + c] += (float)(g * (ry[c] * pr * s3[c] + (ry[c] + dm) * P[c])); B[q + c] += (float)(g * dm * s3[c]); tr[c] *= ex; }
                        }
                        A[q + 3] = B[q + 3] = 1;
                    }
                }
            }
        }

        private static double Lim(double v, double a, double b) { return v < a ? a : v > b ? b : v; }
        private static double Mez(double a, double b, double k) { return a + (b - a) * k; }
        private static double Su(double a, double b, double v) { v = Lim((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }

        // ---- el clima de la maqueta ----
        private struct Clima { internal double Cu, Es, Gr, Ci, Ll, Ne, Ha, Vi; internal Clima(double cu, double es, double gr, double ci, double ll, double ne, double ha, double vi) { Cu = cu; Es = es; Gr = gr; Ci = ci; Ll = ll; Ne = ne; Ha = ha; Vi = vi; } }
        private static Clima cl = new Clima(.44, 0, 2, .62, 0, 0, 1, 1.4);
        private static bool clListo;
        private static Clima Meta(RocolaOsClimaTipo t)
        {
            switch (t)
            {
                case RocolaOsClimaTipo.PocoNublado: return new Clima(.44, 0, 2.0, .62, 0, 0, 1, 1.4);
                case RocolaOsClimaTipo.Nublado: return new Clima(1.28, .86, 1.7, .8, 0, 0, 1.6, 1.6);
                case RocolaOsClimaTipo.Llovizna: case RocolaOsClimaTipo.Lluvia: case RocolaOsClimaTipo.Aguacero: return new Clima(1.5, .9, 2.2, .8, .55, .16, 2.6, 2.6);
                case RocolaOsClimaTipo.Tormenta: return new Clima(1.36, .66, 3.2, .9, 1, .12, 2.6, 4.2);
                case RocolaOsClimaTipo.Neblina: return new Clima(.45, .7, 1.2, .35, 0, 1, 4.5, .4);
                default: return new Clima(.17, 0, 1.7, .30, 0, 0, .8, 1);
            }
        }

        // ---- las bovedas, en su hilo ----
        private static readonly object candado = new object();
        private static double pedSol = -9, pedLuna = -9, pedHaze = 1;
        private static float[][] listas = new float[4][];
        private static bool hayListas;
        private static Thread hilo;
        private static readonly AutoResetEvent hay = new AutoResetEvent(false);
        private static void Fondo()
        {
            Aire a = new Aire(); double haze = -1, hs = -9, hl = -9;
            while (true)
            {
                hay.WaitOne();
                double s, l, h; lock (candado) { s = pedSol; l = pedLuna; h = pedHaze; }
                try
                {
                    if (Math.Abs(haze - h) > .01) { haze = h; a.Hazlo(h); hs = hl = -9; }
                    float[][] n = new float[4][];
                    if (Math.Abs(hs - s) > .0026) { hs = s; n[0] = new float[Nx * Ny * 4]; n[1] = new float[Nx * Ny * 4]; if (s > -.32) a.Boveda(s, n[0], n[1]); }
                    if (Math.Abs(hl - l) > .004) { hl = l; n[2] = new float[Nx * Ny * 4]; n[3] = new float[Nx * Ny * 4]; if (l > -.05) a.Boveda(Math.Max(.001, l), n[2], n[3]); }
                    lock (candado) { for (int i = 0; i < 4; i++) if (n[i] != null) listas[i] = n[i]; hayListas = true; }
                }
                catch (Exception ex) { RocolaOs.Falla("cielo nuevo", "las bovedas", ex); }
            }
        }

        // ---- los astros ----
        private static void Ecu(double l, double b, double d, out double ra, out double de)
        {
            double e = (23.439 - 4e-7 * d) * G, x = Math.Cos(b) * Math.Cos(l), y = Math.Cos(b) * Math.Sin(l), z = Math.Sin(b);
            ra = Math.Atan2(y * Math.Cos(e) - z * Math.Sin(e), x); de = Math.Asin(y * Math.Sin(e) + z * Math.Cos(e));
        }
        private static void Astro(double ra, double de, double lst, out double al, out double av)
        {
            double ha = (lst - ra) % (2 * Math.PI); if (ha > Math.PI) ha -= 2 * Math.PI; if (ha < -Math.PI) ha += 2 * Math.PI;
            al = Math.Asin(Math.Sin(Lat) * Math.Sin(de) + Math.Cos(Lat) * Math.Cos(de) * Math.Cos(ha));
            av = ha / Math.Acos(Lim(-Math.Tan(Lat) * Math.Tan(de), -1, 1));
        }
        private static double Vis(double al, double k) { double g = al / G; return (g < 8 ? g : 8 + (g - 8) * k) * G; }

        private static readonly double[] t1 = new double[3], tn = new double[3], t2 = new double[3], tm = new double[3];
        private static readonly double[] med = new double[3], amb = new double[3], hor = new double[3], oa = new double[3], ob = new double[3], medl = new double[3];
        private static Aire aireLuz;
        private static double mover, msAntes = -1;

        private static void Lee(float[] M, double a, double e, double[] o)
        {
            double x = Lim(a / Math.PI, 0, 1) * (Nx - 1), y = Math.Sqrt(Lim(e / (Math.PI / 2), 0, 1)) * (Ny - 1);
            int i = Math.Min(Nx - 2, (int)x), j = Math.Min(Ny - 2, (int)y); double f = x - i, g = y - j; int q = (j * Nx + i) * 4;
            for (int c = 0; c < 3; c++) o[c] = (M[q + c] * (1 - f) + M[q + 4 + c] * f) * (1 - g) + (M[q + Nx * 4 + c] * (1 - f) + M[q + Nx * 4 + 4 + c] * f) * g;
        }
        private static double Lum(double[] c) { return c[0] * .2126 + c[1] * .7152 + c[2] * .0722; }

        // EL CUADRO (en el hilo de la pantalla, sin pedir memoria)
        internal static void Calcula(GpuPanel p, in RocolaOsCieloEscena e)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            RocolaOsCnCuadro c = Cuadro;
            if (f == null || e.Ancho < 64 || e.Alto < 64) return;
            if (hilo == null) { hilo = new Thread(PrioridadHilo.Con(Fondo)) { IsBackground = true, Name = "cielo nuevo: bovedas" }; PrioridadHilo.Pon(hilo, ThreadPriority.Lowest); hilo.Start(); }
            double ms = e.Ms, dt = msAntes < 0 ? 0 : Math.Max(0, Math.Min(.25, (ms - msAntes) / 1000)); msAntes = ms;
            double t = ms / 1000; c.T = t;
            RocolaOsClimaTipo tipo = f.ClimaSabido ? f.Clima.Tipo : RocolaOsClimaTipo.Despejado;
            Clima m = Meta(tipo); double k = clListo ? 1 - Math.Exp(-dt * 2.2) : 1; clListo = true;
            c.Salto = f.Salto || k == 1;
            cl.Cu = Mez(cl.Cu, m.Cu, k); cl.Es = Mez(cl.Es, m.Es, k); cl.Gr = Mez(cl.Gr, m.Gr, k); cl.Ci = Mez(cl.Ci, m.Ci, k);
            cl.Ll = Mez(cl.Ll, m.Ll, k); cl.Ne = Mez(cl.Ne, m.Ne, k); cl.Ha = Mez(cl.Ha, m.Ha, k); cl.Vi = Mez(cl.Vi, m.Vi, k);

            double h = f.Local.TimeOfDay.TotalHours;
            double jd = f.Utc.Ticks / (double)TimeSpan.TicksPerDay - 621355968000000000.0 / TimeSpan.TicksPerDay + 2440587.5, d = jd - 2451545;
            double lst = ((280.46061837 + 360.98564736629 * d + Lon) % 360 + 360) % 360 * G;
            double gg = (357.529 + .98560028 * d) * G, qq = 280.459 + .98564736 * d, ls = (qq + 1.915 * Math.Sin(gg) + .02 * Math.Sin(2 * gg)) * G;
            double L = (218.316 + 13.176396 * d) * G, M = (134.963 + 13.064993 * d) * G, Fm = (93.272 + 13.22935 * d) * G, Dm = (297.85 + 12.190749 * d) * G;
            double lm = L + G * (6.289 * Math.Sin(M) + 1.274 * Math.Sin(2 * Dm - M) + .658 * Math.Sin(2 * Dm) + .214 * Math.Sin(2 * M) - .186 * Math.Sin(gg) - .114 * Math.Sin(2 * Fm)), bm = G * 5.128 * Math.Sin(Fm);
            Ecu(ls, 0, d, out double sra, out double sde); Ecu(lm, bm, d, out double lra, out double lde);
            Astro(sra, sde, lst, out double sal, out double sav); Astro(lra, lde, lst, out double lal, out double lav);
            double el = Math.Acos(Math.Cos(bm) * Math.Cos(lm - ls)), fase = Lim((1 - Math.Cos(el)) / 2, 0, 1); bool crece = Math.Sin(lm - ls) > 0;
            double solAl = Vis(sal, .86), solAz = sav * 30 * G, lunAl = Vis(lal, .52) - .6 * G, lunAz = lav * 31 * G, gs = solAl / G, gl = lunAl / G;

            double ta = Su(.45, .95, cl.Cu) * (.35 + .65 * cl.Es);
            double haze = cl.Ha;
            lock (candado)
            {
                bool pide = Math.Abs(pedSol - solAl) > .0026 || Math.Abs(pedLuna - lunAl) > .004 || Math.Abs(pedHaze - haze) > (m.Ha == cl.Ha ? 0 : .3);
                if (pide) { pedSol = solAl; pedLuna = lunAl; if (Math.Abs(pedHaze - haze) > .01) pedHaze = haze; hay.Set(); }
                if (hayListas) { hayListas = false; for (int i = 0; i < 4; i++) if (listas[i] != null && !ReferenceEquals(c.Boveda[i], listas[i])) { c.Boveda[i] = listas[i]; c.BovedaVer[i]++; } }
            }
            if (c.Boveda[0] == null || c.Boveda[1] == null || c.Boveda[2] == null || c.Boveda[3] == null) { c.Listo = false; return; }
            if (aireLuz == null) { aireLuz = new Aire(); aireLuz.Hazlo(1); }

            double asp = e.Ancho / (double)e.Alto, tx = Math.Tan(42 * G), ty = tx / asp;
            double ho = Lim(e.Horizonte > 1 ? e.Horizonte / e.Alto : .86, .4, 1.0), pi = Math.Atan((ho - .5) * 2 * ty), sp = Math.Sin(pi), cp = Math.Cos(pi);
            c.Cam[0] = (float)(tx * 2); c.Cam[1] = (float)(ty * 2); c.Cam[2] = (float)sp; c.Cam[3] = (float)cp;
            double sx = Math.Cos(solAl) * Math.Sin(solAz), sy = Math.Sin(solAl), sz = Math.Cos(solAl) * Math.Cos(solAz);
            double lx = Math.Cos(lunAl) * Math.Sin(lunAz), ly = Math.Sin(lunAl), lz = Math.Cos(lunAl) * Math.Cos(lunAz);
            Pant(sx, sy, sz, sp, cp, c.Cam, c.SolXy); Pant(lx, ly, lz, sp, cp, c.Cam, c.LunaXy);
            double noche = 1 - Su(-15, -4.5, gs), lunaOn = Su(-1.2, 2, gl);
            aireLuz.Luz(.6, Math.Sin(Math.Max(solAl, -.018)), t1); aireLuz.Luz(2.6, Math.Sin(solAl), tn);
            aireLuz.Luz(.6, Math.Sin(Math.Max(.01, lunAl)), t2); aireLuz.Luz(2.6, Math.Sin(Math.Max(.02, lunAl)), tm);

            // lo de las bovedas: el promedio de 9 puntos
            Array.Clear(med, 0, 3); Array.Clear(amb, 0, 3); Array.Clear(hor, 0, 3); Array.Clear(medl, 0, 3);
            for (int i = 0; i < 9; i++)
            {
                double ev = i < 3 ? .12 : i < 6 ? .35 : .75, z = i % 3 == 0 ? .3 : i % 3 == 1 ? 1.2 : 2.2;
                Mie(c.Boveda[0], c.Boveda[1], z, ev, solAl, oa, ob); for (int q = 0; q < 3; q++) med[q] += oa[q] / 9;
                Lee(c.Boveda[0], z, ev + .3, oa); for (int q = 0; q < 3; q++) amb[q] += oa[q] / 9;
                Lee(c.Boveda[2], z, ev, oa); for (int q = 0; q < 3; q++) medl[q] += oa[q] / 9;
            }
            for (int i = 0; i < 3; i++) { Mie(c.Boveda[0], c.Boveda[1], i == 0 ? .5 : i == 1 ? 1.6 : 2.8, .05, solAl, oa, ob); for (int q = 0; q < 3; q++) hor[q] += oa[q] / 3; }
            double kl = .42 * fase * lunaOn * noche;
            double dia = Su(-7, 9, gs), key = Mez(.115, .185, dia) * (1 + .12 * ta), ex = Math.Min(3400, key * (1 - .36 * cl.Ll) / Math.Max(1e-6, Lum(med)));
            double kn = 1 - .62 * ta, sc = .085;
            for (int i = 0; i < 3; i++)
            {
                c.CS[i] = (float)(tn[i] * sc * kn);
                c.CL[i] = (float)(tm[i] * (i == 0 ? .62 : i == 1 ? .76 : 1.12) * kl * .55 / ex * (1 - .5 * ta));
            }
            double lk = kl * .0085 / Math.Max(1e-6, Lum(medl) + 1e-5) / ex * 3.2;
            double am = (amb[0] * .2126 + amb[1] * .7152 + amb[2] * .0722) * 1.12;
            for (int i = 0; i < 3; i++)
            {
                double az = amb[i] * 1.12, az2 = Mez(az, am * (i == 0 ? 1.0 : i == 1 ? 1.02 : 1.08), .86 * ta) * (1 + .25 * ta - .55 * ta * cl.Ll);
                c.Az[i] = (float)az2; c.Ah[i] = (float)(hor[i] * (1 - .5 * ta));
                c.TS[i] = (float)(t1[i] * 1.5 * (1 - ta) * (gs > -3 ? 1 : Su(-9, -3, gs)));
                c.TL[i] = (float)Mez(i == 0 ? 1 : i == 1 ? .72 : .44, i == 0 ? 1 : i == 1 ? .97 : .9, Su(0, 16, gl));
            }
            c.Sol[0] = (float)sx; c.Sol[1] = (float)sy; c.Sol[2] = (float)sz; c.Luna[0] = (float)lx; c.Luna[1] = (float)ly; c.Luna[2] = (float)lz;
            bool conSol = gs > -4.2 || lunaOn * noche < .02;
            double ax = conSol ? sx : lx, ay = conSol ? sy : ly, az3 = conSol ? sz : lz;
            c.Astro[0] = (float)ax; c.Astro[1] = (float)ay; c.Astro[2] = (float)az3;
            {
                double kk = Su(4, 26, gs > -4.2 ? gs : -9), vx = ax + (ax < 0 ? -.55 : .55) * kk, vy = Math.Max(-.03, ay) + .18 * kk, vz = az3 * (1 - .85 * kk), n = Math.Sqrt(vx * vx + vy * vy + vz * vz);
                c.LuzNube[0] = (float)(vx / n); c.LuzNube[1] = (float)(vy / n); c.LuzNube[2] = (float)(vz / n);
            }
            c.Ex[0] = (float)ex; c.Ex[1] = (float)noche; c.Ex[2] = (float)lk; c.Ex[3] = e.Pared ? .12f : 0f;
            c.W[0] = (float)cl.Ci; c.W[1] = (float)cl.Ne; c.W[2] = (float)cl.Ha; c.W[3] = (float)ta;
            c.Nube[0] = (float)cl.Cu; c.Nube[1] = (float)cl.Es; c.Nube[2] = (float)cl.Gr; c.Nube[3] = (float)Mez(1.45, .95, cl.Es);
            mover += dt * cl.Vi;
            c.Vi[0] = (float)(11.3 + mover * .030); c.Vi[1] = (float)(4.1 - mover * .006);
            // las estrellas: del cielo de verdad a la camara
            double hn = ((h - 12) % 24 + 24) % 24, caz = (112 + (hn - 7) * 8.5) * G, clat = Math.Cos(Lat), slat = Math.Sin(Lat);
            Span<double> col = stackalloc double[9];
            for (int i = 0; i < 3; i++)
            {
                double ra = i == 1 ? Math.PI / 2 : 0, de = i == 2 ? Math.PI / 2 : 0, H = lst - ra, x = -Math.Cos(de) * Math.Sin(H), y = Math.Sin(de) * slat + Math.Cos(de) * Math.Cos(H) * clat, n = Math.Sin(de) * clat - Math.Cos(de) * Math.Cos(H) * slat;
                col[i * 3] = x * Math.Cos(caz) - n * Math.Sin(caz); col[i * 3 + 1] = y; col[i * 3 + 2] = x * Math.Sin(caz) + n * Math.Cos(caz);
            }
            for (int i = 0; i < 9; i++) c.In[i] = (float)col[i];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) c.Eq[i * 3 + j] = (float)col[j * 3 + i];
            c.Fa[0] = crece ? 1 : -1; c.Fa[1] = e.Horizonte > 1 && e.Horizonte < e.Alto - 4 && !e.Pared ? 1 : -1;
            c.Fa[2] = (float)(lunaOn * Mez(.55 * Su(5, 16, gl), 1, noche)); c.Fa[3] = (float)(noche * (1 - .45 * lunaOn * fase));
            c.Fase = (float)(2 * fase - 1);
            c.Lluvia = (float)cl.Ll; c.Blanco = (float)Mez(1, .8, ta);
            c.Estrellas = (float)(Su(.25, 1, noche) * (1 - .26 * lunaOn * fase) * (1 - .5 * cl.Ne));
            c.LunaTapa = lunaOn > 0 ? .052f : 0f;
            c.SolGrados = (float)gs; c.Horizonte = (float)(1 - ho);
            c.Listo = true;

            // la luz para los demas (la LZ de la maqueta)
            RocolaOsCnLuz lu = new RocolaOsCnLuz { Hay = true, Dia = (float)dia, Noche = (float)noche, Tapado = (float)ta, Lluvia = (float)cl.Ll, Viento = (float)cl.Vi, Niebla = (float)cl.Ne, SolGrados = (float)gs, Rayo = c.Rayo };
            float[] de2 = gs > -5 ? c.SolXy : c.LunaXy;
            lu.X = lunaOn > .1 || gs > -5 ? de2[0] : .5f; lu.Y = 1 - (lunaOn > .1 || gs > -5 ? de2[1] : .9f);
            double qr, qg, qb;
            if (gs > -5) { qr = Tono(tn[0] * .055, ex); qg = Tono(tn[1] * .055, ex); qb = Tono(tn[2] * .055, ex); }
            else { double kq = .62 * fase * lunaOn; qr = .50 * kq; qg = .62 * kq; qb = .95 * kq; }
            double mx = Math.Max(.02, Math.Max(qr, Math.Max(qg, qb)));
            lu.R = (float)(qr / mx); lu.G = (float)(qg / mx); lu.B = (float)(qb / mx); lu.K = (float)(mx * (1 - .8 * ta) * (gs > -5 ? Su(-5, 3, gs) : 1));
            lu.Ar = (float)Math.Max(Tono(amb[0] * 1.2, ex), .10 * noche); lu.Ag = (float)Math.Max(Tono(amb[1] * 1.2, ex), .15 * noche); lu.Ab = (float)Math.Max(Tono(amb[2] * 1.2, ex), .33 * noche);
            Luz = lu;
        }
        private static double Tono(double v, double ex) { double x = v * ex; x = x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14); return Math.Pow(Lim(x, 0, 1), 1 / 2.2); }
        private static void Pant(double x, double y, double z, double sp, double cp, float[] cam, float[] o)
        {
            double yy = y * cp - z * sp, zz = z * cp + y * sp;
            if (zz < .02) { o[0] = o[1] = -9; return; }
            o[0] = (float)(x / zz / cam[0] + .5); o[1] = (float)(yy / zz / cam[1] + .5);
        }
        private static void Mie(float[] A, float[] B, double z, double e, double al, double[] o, double[] tmp)
        {
            double cs = Math.Cos(e) * Math.Cos(al) * Math.Cos(z) + Math.Sin(e) * Math.Sin(al), g = .78, p = (1 - g * g) / Math.Pow(1 + g * g - 2 * g * cs, 1.5) * .0796;
            Lee(A, z, e, o); Lee(B, z, e, tmp);
            for (int i = 0; i < 3; i++) o[i] += tmp[i] * p;
        }
    }
}
