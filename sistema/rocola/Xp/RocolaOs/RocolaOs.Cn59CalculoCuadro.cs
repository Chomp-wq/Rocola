// EL CIELO NUEVO DE LA 59, LAS CUENTAS DE CADA CUADRO (la parte de `calcula` y `cuadro` de la maqueta): de donde estan el sol y la luna, el clima, la
// escena y la musica salen todos los numeros que pinta el motor (RocolaOsCnCuadro) y la luz para los demas (RocolaOsCn.Luz). Sin tarjeta y sin memoria
// nueva por cuadro. Las bovedas las hace el hilo de fondo (RocolaOs.Cn59Calculo.cs).
using System;

namespace Rocola
{
    // EL CLIMA DE LA MAQUETA (C): cu cuanta nube, es que tan cerrada, gr espesor, ci cirros, ll lluvia, ne niebla, ha bruma del aire, vi viento
    internal struct RocolaOsCnClima { internal double Cu, Es, Gr, Ci, Ll, Ne, Ha, Vi; }
    // LOS ASTROS COMO LOS USA LA MAQUETA: la altura que se dibuja (rad; lo alto se acerca para que quepa), el avance (-1 sale, 0 lo mas alto, 1 se mete) y la luna
    internal struct RocolaOsCnAstros { internal double AlSol, AzSol, AlLuna, AzLuna, Fase; internal bool Crece; }

    // TODO LO QUE ENTRA EN UN CUADRO
    internal struct RocolaOsCnEntrada
    {
        internal RocolaOsCnAstros A;
        internal double Lst, Hora;          // hora sideral del lugar (rad) y la hora local (0 a 24)
        internal double Lat;                // grados
        internal double T, Dt;              // segundos
        internal double Ho, Oscuro, Agua;   // horizonte (0 arriba, 1 abajo), cuanto se oscurece, 1 con agua y -1 sin ella
        internal double DirX;               // hacia donde sopla en la pantalla (-1 a 1)
        internal double Soplo;              // la rafaga de ahora (0 a algo: cuanto mas deprisa)
        internal double Ancho, Alto;        // pantalla
        internal RocolaOsCnClima C;
        internal double Rayo, RayoX, RayoY;
        internal double Ritmo, Latido;
        internal bool SinLuna;              // «sin luna» en los ajustes, o luna nueva: ni disco ni luz
        internal double Eclipse;            // la parte de la luna tapada (0 a 1): alumbra menos
    }

    // LA CALMA DEL CIELO NUEVO (N10): con la calma en 1 todo vale 1 (o 0) exacto y el cielo sale igual, pixel por pixel
    internal static class RocolaOsCnCalma
    {
        // cuanto se esta calmando: 0 nadie elige, 1 calmado del todo (0,35)
        internal static float Cuanto(float c) { return c >= 1f ? 0f : Math.Min(1f, (1f - RocolaOsCielo.CalmaDe(c)) / .65f); }
        // las estrellas finas y la Via Lactea bajan menos (al 47 %): que se sigan adivinando
        internal static float Fina(float c) { return 1f - .53f * Cuanto(c); }
    }

    internal static partial class RocolaOsCn
    {
        private const double PI = Math.PI, G = Math.PI / 180;
        private static double Lim(double v, double a = 0, double b = 1) { return RocolaOsCnAire.Lim(v, a, b); }
        private static double Su(double a, double b, double v) { return RocolaOsCnAire.Su(a, b, v); }
        private static double Mez(double a, double b, double k) { return a + (b - a) * k; }

        private static readonly double[] T1 = new double[3], T2 = new double[3], TN = new double[3], TM = new double[3], med = new double[3], amb = new double[3], hor = new double[3], mL = new double[3], lx = new double[3], ly = new double[3];
        private static double movidoX = 11.3, movidoY = 4.1;

        internal static void ReiniciaNubes() { movidoX = 11.3; movidoY = 4.1; }

        // el valor de la boveda M (36 x 36 x RGBA) a un rumbo a y una altura e
        private static void Lee(float[] M, double a, double e, double[] o)
        {
            const int NX = RocolaOsCnJuego.NX, NY = RocolaOsCnJuego.NY;
            double x = Lim(a / PI) * (NX - 1), y = Math.Sqrt(Lim(e / (PI / 2))) * (NY - 1);
            int i = (int)Math.Min(NX - 2, x), j = (int)Math.Min(NY - 2, y); double f = x - i, g = y - j; int q = (j * NX + i) * 4;
            for (int c = 0; c < 3; c++) o[c] = (M[q + c] * (1 - f) + M[q + 4 + c] * f) * (1 - g) + (M[q + NX * 4 + c] * (1 - f) + M[q + NX * 4 + 4 + c] * f) * g;
        }
        // la luz de la boveda del sol (aire mas el resplandor alrededor de el)
        private static void Mie(float[] a, float[] b, double z, double e, double al, double[] o)
        {
            const double g = .78;
            double cs = Math.Cos(e) * Math.Cos(al) * Math.Cos(z) + Math.Sin(e) * Math.Sin(al), p = (1 - g * g) / Math.Pow(1 + g * g - 2 * g * cs, 1.5) * .0796;
            Lee(a, z, e, lx); Lee(b, z, e, ly);
            for (int c = 0; c < 3; c++) o[c] = lx[c] + ly[c] * p;
        }
        private static double Lum(double r, double g, double b) { return r * .2126 + g * .7152 + b * .0722; }
        private static void Pon(float[] d, double a, double b, double c) { d[0] = (float)a; d[1] = (float)b; d[2] = (float)c; }
        private static void Pon4(float[] d, double a, double b, double c, double e) { d[0] = (float)a; d[1] = (float)b; d[2] = (float)c; d[3] = (float)e; }
        private static double Tmv(double v, double ex)
        {
            double x = v * ex; x = x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14);
            return Math.Pow(Lim(x), 1 / 2.2);
        }
        private static void Rumbo(double al, double az, float[] o) { o[0] = (float)(Math.Cos(al) * Math.Sin(az)); o[1] = (float)Math.Sin(al); o[2] = (float)(Math.Cos(al) * Math.Cos(az)); }

        private static RocolaOsCnJuego hazDe; private static double hazAlS, hazAlL, hazBruma, hazSol, hazLuna;   // (la 65) de que son T1, T2, TN, TM, med, amb, hor y mL
        // TODO EL CUADRO. s: el juego de bovedas y tablas de ahora. Llena c (menos las bovedas y la musica) y lz
        internal static void Haz(in RocolaOsCnEntrada x, RocolaOsCnJuego s, RocolaOsCnCuadro c, ref RocolaOsCnLuz lz)
        {
            RocolaOsCnClima C = x.C; RocolaOsCnAstros a = x.A;
            double ASP = x.Ancho / x.Alto, TX0 = Math.Tan(42 * G), TY = TX0 / ASP, ho = x.Ho, pit = Math.Atan((ho - .5) * 2 * TY), sp = Math.Sin(pit), cp = Math.Cos(pit), cam0 = TX0 * 2, cam1 = TY * 2;
            Pon4(c.Cam, cam0, cam1, sp, cp);
            Rumbo(a.AlSol, a.AzSol, c.Sol); Rumbo(a.AlLuna, a.AzLuna, c.Luna);
            APantalla(c.Sol, sp, cp, cam0, cam1, c.SolXy); APantalla(c.Luna, sp, cp, cam0, cam1, c.LunaXy);
            double gs = a.AlSol / G, gl = a.AlLuna / G;
            double noche = 1 - Su(-15, -4.5, gs), lunaOn = x.SinLuna ? 0 : Su(-1.2, 2, gl);
            double ta = Su(.45, .95, C.Cu) * (.35 + .65 * C.Es);
            // (la 65) lo que solo depende de la boveda y de donde estan el sol y la luna, una vez por cada foto del cielo y no por cuadro (54 lecturas de la boveda,
            // con sus potencias y cosenos): lo que trae una boveda lo deciden sus tres numeros (AlS, AlL y Bruma)
            if (!ReferenceEquals(s, hazDe) || s.AlS != hazAlS || s.AlL != hazAlL || s.Bruma != hazBruma || a.AlSol != hazSol || a.AlLuna != hazLuna)
            {
                hazDe = null;
                RocolaOsCnAire.LuzEn(s.TT, .6, Math.Sin(Math.Max(a.AlSol, -.018)), T1);
                RocolaOsCnAire.LuzEn(s.TT, 2.6, Math.Sin(a.AlSol), TN);
                RocolaOsCnAire.LuzEn(s.TT, .6, Math.Sin(Math.Max(.01, a.AlLuna)), T2);
                RocolaOsCnAire.LuzEn(s.TT, 2.6, Math.Sin(Math.Max(.02, a.AlLuna)), TM);
                // los promedios de la boveda: el aire, el cielo de arriba y el horizonte (para la exposicion y la luz)
                med[0] = med[1] = med[2] = amb[0] = amb[1] = amb[2] = hor[0] = hor[1] = hor[2] = mL[0] = mL[1] = mL[2] = 0;
                for (int i = 0; i < 9; i++)
                {
                    double e = i < 3 ? .12 : i < 6 ? .35 : .75, z = i % 3 == 0 ? .3 : i % 3 == 1 ? 1.2 : 2.2;
                    Mie(s.SA, s.SB, z, e, a.AlSol, mie_); for (int k = 0; k < 3; k++) med[k] += mie_[k] / 9;
                    Lee(s.SA, z, e + .3, mie_); for (int k = 0; k < 3; k++) amb[k] += mie_[k] / 9;
                    Lee(s.LA, z, e, mie_); for (int k = 0; k < 3; k++) mL[k] += mie_[k] / 9;
                }
                for (int i = 0; i < 3; i++)
                {
                    Mie(s.SA, s.SB, i == 0 ? .5 : i == 1 ? 1.6 : 2.8, .05, a.AlSol, mie_);
                    for (int k = 0; k < 3; k++) hor[k] += mie_[k] / 3;
                }
                hazAlS = s.AlS; hazAlL = s.AlL; hazBruma = s.Bruma; hazSol = a.AlSol; hazLuna = a.AlLuna; hazDe = s;
            }
            // la exposicion, como la pupila: de dia se cierra, al anochecer se abre hasta un tope
            double kl = .42 * a.Fase * lunaOn * noche * (1 - .6 * Lim(x.Eclipse)), dia = Su(-7, 9, gs), key = Mez(.115, .185, dia) * (1 + .12 * ta);
            double Ex = Math.Min(3400, key * (1 - .36 * C.Ll) / Math.Max(1e-6, Lum(med[0], med[1], med[2])));
            double kn = 1 - .62 * ta;
            Pon(c.CS, TN[0] * .085 * kn, TN[1] * .085 * kn, TN[2] * .085 * kn);
            double kc = kl * .55 / Ex * (1 - .5 * ta);
            Pon(c.CL, TM[0] * .62 * kc, TM[1] * .76 * kc, TM[2] * 1.12 * kc);
            double Lk = kl * .0085 / Math.Max(1e-6, Lum(mL[0], mL[1], mL[2]) + 1e-5) / Ex * 3.2;
            double az0 = amb[0] * 1.12, az1 = amb[1] * 1.12, az2 = amb[2] * 1.12, am = Lum(az0, az1, az2), up = 1 + .25 * ta - .55 * ta * C.Ll;
            Pon(c.Az, Mez(az0, am * 1.0, .86 * ta) * up, Mez(az1, am * 1.02, .86 * ta) * up, Mez(az2, am * 1.08, .86 * ta) * up);
            double kt = 1.5 * (1 - ta) * (gs > -3 ? 1 : Su(-9, -3, gs));
            Pon(c.TS, T1[0] * kt, T1[1] * kt, T1[2] * kt);
            double kz = Su(0, 16, gl);
            Pon(c.TL, Mez(1, 1, kz), Mez(.72, .97, kz), Mez(.44, .9, kz));
            double kh = 1 - .5 * ta;
            Pon(c.Ah, hor[0] * kh, hor[1] * kh, hor[2] * kh);
            // las nubes miran al sol, o a la luna de noche (un paso suave entre los dos)
            double m = gs >= -3.5 ? 1 : Math.Max(Su(-4.9, -3.5, gs), 1 - Su(0, .04, lunaOn * noche));
            double ax = Mez(c.Luna[0], c.Sol[0], m), ay = Mez(c.Luna[1], c.Sol[1], m), az = Mez(c.Luna[2], c.Sol[2], m), an = Math.Sqrt(ax * ax + ay * ay + az * az);
            if (an < 1e-6) { ax = c.Sol[0]; ay = c.Sol[1]; az = c.Sol[2]; an = 1; }
            ax /= an; ay /= an; az /= an;
            Pon(c.Astro, ax, ay, az);
            double k4 = Su(4, 26, gs > -4.2 ? gs : -9), vx = ax + Lim(ax / .006, -1, 1) * .55 * k4, vy = Math.Max(-.03, ay) + .18 * k4, vz = az * (1 - .85 * k4), vn = Math.Sqrt(vx * vx + vy * vy + vz * vz);
            Pon(c.LuzNube, vx / vn, vy / vn, vz / vn);
            // las nubes se mueven con el viento de verdad
            double vivo = C.Vi * (1 + x.Soplo);
            movidoX += x.Dt * vivo * .030 * -x.DirX; movidoY -= x.Dt * vivo * .006;
            c.Vi[0] = (float)movidoX; c.Vi[1] = (float)movidoY;
            Pon4(c.Nube, C.Cu, C.Es, C.Gr, Mez(1.45, .95, C.Es));
            // las estrellas: del cielo de verdad a la camara; de noche mira al sureste y sigue despacio a Orion
            double hn = ((x.Hora - 12) % 24 + 24) % 24, caz = (112 + (hn - 7) * 8.5) * G, st = x.Lst, la = x.Lat * G, cl = Math.Cos(la), sl = Math.Sin(la);
            // columnas: este, arriba, norte -> camara (x derecha, y arriba, z al frente)
            for (int i = 0; i < 3; i++)
            {
                double ra = i == 1 ? PI / 2 : 0, de = i == 2 ? PI / 2 : 0, H = st - ra, ex = -Math.Cos(de) * Math.Sin(H), yy = Math.Sin(de) * sl + Math.Cos(de) * Math.Cos(H) * cl, n = Math.Sin(de) * cl - Math.Cos(de) * Math.Cos(H) * sl;
                double X = ex * Math.Cos(caz) - n * Math.Sin(caz), Z = ex * Math.Sin(caz) + n * Math.Cos(caz);
                c.In[i * 3] = (float)X; c.In[i * 3 + 1] = (float)yy; c.In[i * 3 + 2] = (float)Z;
                c.Eq[i] = (float)X; c.Eq[3 + i] = (float)yy; c.Eq[6 + i] = (float)Z;
            }
            c.Rayo = (float)x.Rayo; c.RayoX = (float)x.RayoX; c.RayoY = (float)x.RayoY;
            c.Lluvia = (float)C.Ll; c.Blanco = (float)Mez(1, .8, ta);
            Pon4(c.Ex, Ex, noche, Lk, x.Oscuro);
            Pon4(c.W, C.Ci, C.Ne, C.Ha, ta);
            c.Fase = (float)(2 * a.Fase - 1);
            Pon4(c.Fa, a.Crece ? 1 : -1, x.Agua, lunaOn * Mez(.55 * Su(5, 16, gl), 1, noche), noche * (1 - .45 * lunaOn * a.Fase) * RocolaOsCnPatron.Lactea);
            double es_ = Su(.25, 1, noche);
            c.Estrellas = (float)(es_ * (1 - .26 * lunaOn * a.Fase) * (1 - .5 * C.Ne) * (1 + x.Latido));
            c.LunaTapa = lunaOn > 0 ? .052f : 0f;
            c.SolGrados = (float)gs;
            c.T = x.T;
            c.Horizonte = (float)(1 - ho);
            c.Ritmo = (float)x.Ritmo; c.Latido = (float)x.Latido;

            // ---- la luz que les toca a los discos, los vidrios y las letras (un paso suave de la del sol a la de la luna) ----
            double ms = Su(-6, -4.5, gs);
            double wl = c.LunaXy[0] > -8 ? Su(.02, .2, lunaOn) : 0;   // sin luna a la vista, la luz de noche viene de arriba (sin brincos)
            double deX = Mez(.5, c.LunaXy[0], wl), deY = Mez(.9, c.LunaXy[1], wl);
            double qr = .50 * .62 * a.Fase * lunaOn, qg = .62 * .62 * a.Fase * lunaOn, qb = .95 * .62 * a.Fase * lunaOn, mxL = Math.Max(.02, Math.Max(qr, Math.Max(qg, qb)));
            double sr = Tmv(TN[0] * .055, Ex), sg = Tmv(TN[1] * .055, Ex), sb = Tmv(TN[2] * .055, Ex), mxS = Math.Max(.02, Math.Max(sr, Math.Max(sg, sb)));
            double kS = mxS * (1 - .8 * ta) * Su(-5, 3, gs), kL = mxL * (1 - .8 * ta);
            lz.Hay = true;
            lz.X = (float)Mez(deX, c.SolXy[0], ms); lz.Y = (float)(1 - Mez(deY, c.SolXy[1], ms));
            lz.R = (float)Mez(qr / mxL, sr / mxS, ms); lz.G = (float)Mez(qg / mxL, sg / mxS, ms); lz.B = (float)Mez(qb / mxL, sb / mxS, ms);
            lz.K = (float)Mez(kL, kS, ms);
            lz.Ar = (float)Math.Max(Tmv(amb[0] * 1.2, Ex), .10 * noche);
            lz.Ag = (float)Math.Max(Tmv(amb[1] * 1.2, Ex), .15 * noche);
            lz.Ab = (float)Math.Max(Tmv(amb[2] * 1.2, Ex), .33 * noche);
            lz.Rayo = (float)x.Rayo; lz.Dia = (float)dia; lz.Noche = (float)noche; lz.Tapado = (float)ta; lz.Lluvia = (float)C.Ll; lz.Viento = (float)vivo;
            lz.Niebla = (float)C.Ne; lz.SolGrados = (float)gs;
        }
        private static readonly double[] mie_ = new double[3];
        private static void APantalla(float[] v, double sp, double cp, double cam0, double cam1, float[] o)
        {
            double y = v[1] * cp - v[2] * sp, z = v[2] * cp + v[1] * sp;
            if (z < .02) { o[0] = -9; o[1] = -9; return; }
            o[0] = (float)(v[0] / z / cam0 + .5); o[1] = (float)(y / z / cam1 + .5);
        }

        // ---------- los astros, con las cuentas del programa (RocolaOsAstro) puestas como las usa la maqueta ----------
        private static double Vis(double al, double k) { double g = al / G; return (g < 8 ? g : 8 + (g - 8) * k) * G; }   // lo alto se acerca un poco
        // del rumbo de verdad al avance de la maqueta: el angulo horario entre el que tiene al salir
        private static void Avance(double altG, double azG, double latG, out double av)
        {
            double al = altG * G, az = azG * G, la = latG * G;
            double sd = Math.Sin(la) * Math.Sin(al) + Math.Cos(la) * Math.Cos(al) * Math.Cos(az), de = Math.Asin(Lim(sd, -1, 1));
            double H = Math.Atan2(-Math.Sin(az) * Math.Cos(al), Math.Sin(al) * Math.Cos(la) - Math.Cos(al) * Math.Cos(az) * Math.Sin(la));
            double hs = Math.Acos(Lim(-Math.Tan(la) * Math.Tan(de), -1, 1));
            av = hs > 1e-4 ? H / hs : 0;
        }
        internal static RocolaOsCnAstros Astros(DateTime utc, double lat, double lon)
        {
            double aS, zS, aL, zL, fase, avS, avL;
            RocolaOsAstro.Sol(utc, lat, lon, out aS, out zS);
            RocolaOsAstro.Luna(utc, lat, lon, out aL, out zL, out fase);
            Avance(aS, zS, lat, out avS); Avance(aL, zL, lat, out avL);
            return new RocolaOsCnAstros
            {
                AlSol = Vis(aS * G, .86), AzSol = avS * 30 * G,
                AlLuna = Vis(aL * G, .52) - .6 * G, AzLuna = avL * 31 * G,
                Fase = RocolaOsAstro.Iluminada(fase), Crece = fase < .5,
            };
        }
        // la hora sideral del lugar (rad)
        internal static double Sideral(DateTime utc, double lon)
        {
            double d = (utc - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays;
            return ((280.46061837 + 360.98564736629 * d + lon) % 360 + 360) % 360 * G;
        }
    }
}
