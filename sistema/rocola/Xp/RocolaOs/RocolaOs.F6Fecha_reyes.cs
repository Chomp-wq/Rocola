// LAS FECHAS NUEVAS: DIA DE REYES (Pruebas/Fechas60/maqueta/f/reyes.js), 6 de enero. La moneda: la estrella guia avienta su rayo a la portada. Elegir: se abre el
// cofre con luz de oro y saltan monedas y piedras. Cambia la cancion: la caravana aprieta el paso y avanza un tramo. La musica: las piedras del manto brillan
// cada una con su banda.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_reyes : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "reyes"; } }
        private const double EX = 1050, EY = 206, CX = 318, CARR = 510;
        internal F6Fecha_reyes()
        {
            pie = 12; nombre = "Día de Reyes"; dias = "6 de enero"; aurora = new[] { C(168, 96, 255), C(255, 200, 96), C(236, 84, 132), C(96, 150, 255) };
            // LO QUE YA EXISTE: las barras, botones y portadas se vuelven coronas: arriba una cresteria de oro con piedras, perlas y terciopelo; abajo cuelga
            // filigrana de oro con gotas de piedra; roleos con su rubi en las esquinas; por la barra de la cancion camina un camello
            arriba = new RocolaOsF6Viste { img = I.coronacap, alto = 38, sube = .80, en = En(buscar: .51, panel: .37, lista: .64, cubo: 1.0) }; suOrilla = true;
            abajo = new RocolaOsF6Viste { img = I.filigrana, alto = 52, sube = .06, en = En(buscar: .28, letras: .34, lista: .40, panel: .26, cubo: .70) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 92, al = .86, en = En(lista: .60, panel: .48, buscar: .50) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = .66, dy = .56, giro = .05 };
            onda = new uint[] { 0xffd36a, 0xcaa2ff, 0xff9db6 };
            cabeza = new RocolaOsF6Cabeza { img = I.camellito0, alto = 44, dy = -6, luz = C(255, 206, 120) };
        }
        // el camellito que camina por la cancion
        internal override void Ajusta() { cabeza.img = I.camellito0 + (int)(Math.Floor(D.t * 2.6) % 6); }

        // monedas (que giran en 3D) y piedras que saltan. La primera de TES y cada segunda es la moneda
        private static readonly int[] TES = { I.moneda0, I.gema0, I.moneda0, I.gema1, I.moneda0, I.gema2, I.moneda0, I.gema3 };
        private static void Tesoro(double a, double b, double u, int n, double v, double g, double tam0, double tam1, double dur, double abre, double sem, double piso = 0)
        {
            if (u < 0 || u >= dur) return;
            for (int i = 0; i < n; i++)
            {
                double q = sem + i * 4.13, an = (-90 + (D.Az(q) - .5) * abre) * D.PI / 180, w = v * (.4 + .6 * D.Az(q + 1)), t = u - i * .018; if (t < 0) continue;
                double X = a + Math.Cos(an) * w * t, Y = b + Math.Sin(an) * w * t + .5 * g * t * t;
                if (piso != 0)
                {
                    double S = Math.Sin(an) * w, P = piso - 3 - 9 * D.Az(q + 6), tp = (-S + Math.Sqrt(S * S + 2 * g * Math.Max(1, P - b))) / g;
                    if (t > tp) { double f = t - tp, v1 = (S + g * tp) * .42, T = 2 * v1 / g; Y = f < T ? P - v1 * f + .5 * g * f * f : P; X = a + Math.Cos(an) * w * (tp + (1 - Math.Exp(-f * 2.2)) * .30); }
                }
                double al = D.Lim((dur - u) / (dur * .35)), h = D.Mez(tam0, tam1, D.Az(q + 2)); int c = TES[i % 8];
                if (c == I.moneda0) D.Vuelta(I.moneda0, 5, t * (1.4 + D.Az(q + 3)) + D.Az(q), X, Y, new() { h = h, al = al, giro = t * 3 * (D.Az(q + 4) - .5) });
                else D.Sp(c, X, Y, new() { h = h, al = al, giro = t * 6 * (D.Az(q + 4) - .5) });
            }
        }
        // lo que lleva caminado la caravana, en puntos: sola va despacio y cada cancion nueva le da un tramo
        private static double Camino()
        {
            int n = D.Veces(D.cambia); double u = D.Hace(D.cambia); return D.t * 22 + (n != 0 ? CARR / 3 * 2 * (n - 1) + CARR / 3 * 2 * D.Sv(u / 4.6) : 0);
        }
        // el paso de cada Rey sale de lo caminado entre el largo de su paso, que cambia con el tamano de la pantalla: se va sumando, para que las patas no
        // brinquen mientras se pasa de una pantalla a otra (de tajo, como la maqueta, la cuenta directa)
        private readonly double[] fasePaso = new double[3], caminado = new double[3], cuando = new double[3];
        private double Fase(int c, double d, double paso)
        {
            if (D.DeTajo || D.t - cuando[c] > .5 || D.t < cuando[c]) fasePaso[c] = d / paso; else fasePaso[c] += (d - caminado[c]) / paso;
            caminado[c] = d; cuando[c] = D.t; return fasePaso[c];
        }
        // los tres Reyes: el cuerpo es una imagen y cada pata son dos (muslo y cana) que giran. l: su alto en unidades, c: lo que hay al centro, L: muslo y cana,
        // z: la cadera, P: [x de la cadera, su tiempo, del lado de alla] de las cuatro patas
        private sealed class Bes { internal int cuerpo, cana, canaf, muslo, muslof; internal bool elefante; internal double l, c0, c1, z, L0, L1, A, R0, R1; internal double[] P; }
        private static readonly Bes ELEFANTE = new Bes { elefante = true, cuerpo = I.elefante, cana = I.elefantecana, canaf = I.elefantecanaf, muslo = I.elefantemuslo, muslof = I.elefantemuslof,
            l = 4.45, c0 = .30, c1 = 2.18, z = 1.22, L0 = .60, L1 = .56, A = .26, R0 = .22, R1 = .22, P = new double[] { .68, .5, 1, -.56, .75, 1, .62, 0, 0, -.62, .25, 0 } };
        private static readonly Bes CAMELLO = new Bes { cuerpo = I.camello, cana = I.camellocana, canaf = I.camellocanaf, muslo = I.camellomuslo, muslof = I.camellomuslof,
            l = 4.15, c0 = .12, c1 = 2.02, z = 1.36, L0 = .68, L1 = .70, A = .40, R0 = .30, R1 = .42, P = new double[] { .52, .5, 1, -.56, .75, 1, .46, 0, 0, -.62, .25, 0 } };
        private static readonly Bes CABALLO = new Bes { cuerpo = I.caballo, cana = I.caballocana, canaf = I.caballocanaf, muslo = I.caballomuslo, muslof = I.caballomuslof,
            l = 3.80, c0 = .10, c1 = 1.86, z = 1.28, L0 = .62, L1 = .66, A = .42, R0 = .55, R1 = .55, P = new double[] { .64, .5, 1, -.64, 0, 1, .60, 0, 0, -.70, .5, 0 } };
        private static readonly Bes[] TRES = { ELEFANTE, CAMELLO, CABALLO };
        private static void Bestia(Bes q, double X, double piso, double h, double fase, double al = 1)
        {
            double U = h / q.l; Span<double> w = stackalloc double[8]; double alto = double.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                double v = (fase + q.P[i * 3 + 1]) * D.PI * 2, a = q.A * Math.Sin(v);
                w[i * 2] = a; w[i * 2 + 1] = a - (q.P[i * 3] > 0 ? q.R0 : q.R1) * Math.Max(0, Math.Cos(v));
                alto = Math.Max(alto, q.L0 * Math.Cos(w[i * 2]) + q.L1 * Math.Cos(w[i * 2 + 1]));
            }
            alto += .02; double Y = piso - alto * U;
            // Y: la altura de la cadera; el cuerpo sube y baja solo con el paso
            Pata(q, 0, w[0], w[1], X, Y, U, al); Pata(q, 1, w[2], w[3], X, Y, U, al); if (q.elefante) { Pata(q, 2, w[4], w[5], X, Y, U, al); Pata(q, 3, w[6], w[7], X, Y, U, al); }
            D.Sp(q.cuerpo, X, Y - (q.c1 - q.z) * U, new() { h = h, al = al });
            if (!q.elefante) { Pata(q, 2, w[4], w[5], X, Y, U, al); Pata(q, 3, w[6], w[7], X, Y, U, al); }
        }
        private static void Pata(Bes q, int i, double a, double k, double X, double Y, double U, double al)
        {
            bool f = q.P[i * 3 + 2] != 0; double x = X + (q.P[i * 3] - q.c0) * U, m = q.L0 + .6, c = q.L1 + .6;
            D.Sp(f ? q.canaf : q.cana, x + Math.Sin(a) * q.L0 * U, Y + Math.Cos(a) * q.L0 * U, new() { h = c * U, ay = .3 / c, giro = -k, al = al });
            D.Sp(f ? q.muslof : q.muslo, x, Y, new() { h = m * U, ay = .3 / m, giro = -a, al = al });
        }
        private static void Guia(double X, double Y, double R, double g, double f = 1)
        {
            double m = D.golpe, p = .5 + .5 * Math.Sin(D.t * 1.3);
            D.Luz(X, Y, R * (.92 + .10 * p + .25 * m), C(255, 214, 130), (.42 + .12 * p + .30 * m) * f); D.Luz(X, Y, R * (1.35 + .3 * m), C(255, 236, 190), .50 * f, R * .045);
            D.Luz(X, Y, R * .045, C(255, 236, 190), .50 * f, R * (1.5 + .3 * m)); D.Sp(I.guia, X, Y, new() { h = R * 1.18, giro = g, crudo = true, al = f });
        }

        // polvo de oro dentro del vidrio: x, y, banda
        private static readonly double[] POLVO_EX = { 640, 745, 3, 452, 872, 6, 520, 930, 2, 590, 880, 5, 418, 948, 1, 560, 975, 4, 640, 940, 7, 330, 905, 0 },
            POLVO = { 420, 936, 1, 486, 966, 4, 560, 940, 6, 640, 972, 2, 712, 942, 5, 790, 964, 0, 868, 938, 3 };
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            bool ex = D.modo == D.extendido;
            if (t == D.barra)
            {
                D.Tira(I.coronacap, a, b - (ex ? 27 : 15), w, ex ? 36 : 23);
                double[] S = ex ? POLVO_EX : POLVO;
                for (int i = 0; i * 3 < S.Length; i++) D.Sp(I.estrellita, S[i * 3], S[i * 3 + 1], new() { h = 14 + 5 * (i % 3), al = .28 + .28 * Math.Sin(D.t * 1.2 + i * 1.9) + .5 * (D.suena ? D.b[(int)S[i * 3 + 2]] : 0), giro = .3 * Math.Sin(D.t * .5 + i) });
                if (!ex)
                {
                    double u = D.Hace(D.moneda), v = D.Hace(D.elige); if (v < 1.2) Tesoro(1013, b + 16, v, 12, 290, 640, 14, 20, 1.2, 105, D.Veces(D.elige) * 7);
                    if (u < 2)
                    {
                        double f = D.Sv(u / .3) * D.Sv((2 - u) / .5), Y = b + 26 - 18 * D.Sv(u / .5); D.Luz(1195, Y, 58 * f, C(255, 214, 130), .7 * f); D.Sp(I.guia, 1195, Y, new() { h = 50 * f, giro = u * 1.1, crudo = true, al = f });
                        for (int i = 0; i < 8; i++)
                        {
                            double q = D.Lim((u - .25) / 1.1), g = i * D.PI / 4 + .4, k = q > 0 && q < 1 ? (1 - q) : 0;
                            if (k > 0) D.Sp(I.estrellita, 1195 + Math.Cos(g) * 74 * q, b - 6 - 10 * D.Az(i) * q, new() { h = 13 * k + 3, al = k, giro = q * 3 });
                        }
                    }
                }
                return;
            }
            double kk = t == D.boton ? 20 : t == D.letras ? 16 : t == D.tarjeta ? 18 : t == D.pastilla ? 14 : t == D.marco ? 22 : t == D.casilla ? 14 : 0; if (kk == 0) return;
            double m = t == D.casilla ? 0 : Math.Min(r, h / 2) * .55; D.Tira(I.coronachica, a + m, b - kk * .74, w - 2 * m, kk);
        }

        // las tres coronas colgadas: x, largo, cual, alto
        private static readonly double[] CORONAS = { 230, 26, 0, 86, 435, 40, 1, 80, 845, 30, 2, 84 };
        private static readonly int[] CORONA = { I.corona0, I.corona1, I.corona2 };
        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .84, W = D.W, w = W / 2 + 26; var (fw, fh) = D.Mide(I.manto); double h = w * fh / fw, uc = D.Hace(D.cambia), ag = uc < 3 ? Math.Exp(-uc * 1.3) : 0, Y0 = at ? -24 : -40;
            // la estrella guia va en el lugar de la cuarta corona
            double X = at ? EX : 1146, Y = at ? EY : 168, um = D.Hace(D.moneda), gi = .06 * Math.Sin(D.t * .6) + (um < 1.4 ? D.Sv(um / 1.4) * D.PI / 2 : 0);
            D.Sp(I.cola, X, Y, new() { w = (at ? 225 : 190) * (1 + .10 * D.golpe), ax = 1, giro = -.42, voltea = true, crudo = true, suma = true, al = .80 + .12 * Math.Sin(D.t * 1.7) });
            Guia(X, Y, (at ? 84 : 64) * (1 + (um < 1.2 ? .30 * Math.Sin(D.PI * um / 1.2) : 0) + (uc < 2.6 ? .34 * Math.Sin(D.PI * uc / 2.6) : 0)), gi + (uc < 2.6 ? D.Sv(uc / 2.6) * D.PI / 2 : 0));
            for (int i = 0; i < 3; i++)
            {
                double c0 = CORONAS[i * 4], c1 = CORONAS[i * 4 + 1], c3 = CORONAS[i * 4 + 3]; int c2 = (int)CORONAS[i * 4 + 2];
                double oz = D.Ola(uc - .25, c0 / W, .62, .13); if (oz > .05 && (D.lis < 1 || c0 < D.lisDe)) D.Luz(c0, Y0 + 128 + c1 * (at ? 1 : .5) + c3 * e * .4, c3 * e * .95, C(255, 214, 120), .75 * oz);
                RocolaOsF6Amarre p = D.Cuelga(CORONA[c2], c0, Y0 + 118, c1, new() { h = c3 * e, hilo = 0, amp = .05, gira = 1.2, ay = -.02 });
                // las dos cadenitas que la cargan
                if (D.lis < 1 || c0 < D.lisDe) D.Sp(I.cadenas, c0, Y0 + 100, new() { h = c1 * (at ? 1 : .5) + 18 + 20 * e, ay = 0, giro = p[2], al = c0 > D.lisDe && c0 < D.lisA ? 1 - D.lis : 1 });
            }
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? W - w : 0; O o = new() { amp = 1.4 + 5 * ag, n = 22, fase = k * 2, voltea = k == 1 }; D.Ondea(I.manto, a, Y0, w, o);
                int i = 0;
                foreach (var p in D.Puntos(I.manto))
                {
                    double u = k == 1 ? 1 - p[0] : p[0], b = D.b[(i * 3 + k) % 8], q = D.suena ? .10 + 1.0 * b * b : .5 * Math.Pow(Math.Max(0, Math.Sin(D.t * 1.1 + i * 1.7 + k)), 6);
                    double z = Math.Max(q, 1.25 * D.Ola(uc, (a + u * w) / W, .62, .10)); if (z > .18) D.Luz(a + u * w, Y0 + p[1] * h + D.OlaY(u, o), 12 + 20 * z, C(255, 232, 190), .85 * Math.Min(1, z));
                    i++;
                }
            }
            // el rayo de la moneda: de la estrella a la esquina de la portada (en «ahora suena», por la orilla derecha hasta el tablero, para no cruzar la letra)
            if (um < 1.7 && D.portada != null)
            {
                double x1 = at ? 590 : 1266, y1 = at ? 262 : D.y0 - 4, d = Math.Sqrt((x1 - X) * (x1 - X) + (y1 - Y) * (y1 - Y)), g = Math.Atan2(y1 - Y, x1 - X), k = D.Sv(um / .38), al = D.Lim((1.7 - um) / .8) * (at ? 1 : .75);
                D.Sp(I.rayo, X, Y, new() { w = d * k + 20, ax = .02, giro = g, suma = true, crudo = true, al = al });
                if (um > .3)
                {
                    double q = (um - .3) / 1.4; D.Luz(x1, y1, (at ? 86 : 62) * (1.2 - q), C(255, 222, 150), .9 * (1 - q));
                    for (int i = 0; i < 12; i++)
                    {
                        double f = i / 12.0, t = um - .3 - f * .55; if (t < 0 || t > .7) continue; double s = Math.Sin(D.PI * t / .7);
                        if (at) D.Sp(I.estrellita, x1 - f * 520, y1 - 6 - 26 * t, new() { h = 20 * s + 2, al = s, giro = t * 4 + i }); else D.Sp(I.estrellita, x1 - f * 1230, y1 - 10 - 18 * t, new() { h = 18 * s + 2, al = s, giro = t * 4 + i });
                    }
                }
            }
        }

        private static readonly uint[] CHISPA = { C(255, 220, 130), C(255, 244, 214), C(220, 180, 255) };
        private static readonly int[] CAEN = { I.estrellita };
        internal override void Vuela()
        {
            D.Chispas(new() { n = 9, c = CHISPA, r = 26 });
            D.Cae(new() { s = CAEN, n = 9, tam = (8, 14), vel = 17, mece = 14, posa = 3, sem = 12, plano = .15 });
        }

        private static readonly int[] COFRE = { I.cofre0, I.cofre1, I.cofre2, I.cofre3 };
        private static readonly double[] ALTOS = { 46, 43, 40 }, PASOS = { 23, 21, 22 }, CARAVANA = { 0, 138, 70, 1, 130, 63, 2, 121, 66 };   // cual, alto, largo del paso

        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .56 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private static double CaminoY(double x) { return D.y0 - 26 - 5 * Math.Sin(x * .012); }
        private void Piso()
        {
            bool at = D.modo == D.atraccion, n = D.modo == D.normal; double e = D.e, gy = D.y0 + 2 - D.pie * e, ue = D.Hace(D.elige), uc = D.Hace(D.cambia);
            int ab = ue < 3.6 ? (int)Math.Min(3, D.Round(3 * D.Sv(ue / .42) * D.Sv((3.6 - ue) / .5))) : 0;
            // en la pared, al cambiar de cancion la caravana entera cruza por encima de la barra, detras de los titulos
            if (n && uc < 6.4) for (int i = 0; i < 3; i++)
            {
                double X = -60 + uc * 225 - i * 66;
                if (X > -40 && X < 1320) { D.Luz(X - 22, D.y0 - 8, 16, C(240, 204, 150), .5); Bestia(TRES[i], X, D.y0 - 7, ALTOS[i], uc * 225 / PASOS[i] * .5 + i * .3, D.Lim((6.4 - uc) / .4)); }
            }
            // en la pared: al caer la moneda, la estrella guia sale de Creditos y cruza por encima de la barra hasta la portada que suena, regando estrellitas
            {
                double u = D.Hace(D.moneda);
                if (n && u < 3.2)
                {
                    double X = 1190 - 660 * Math.Min(u, 2.6) * (.7 + .3 * u);
                    if (X > -60) { D.Sp(I.cola, X + 4, CaminoY(X), new() { w = 210, ax = 1, voltea = true, crudo = true, suma = true, al = .9 * D.Lim(u * 4), giro = -.04 }); Guia(X, CaminoY(X), 30, -u * 2.2, D.Lim(u * 6)); }
                    for (int i = 0; i < 18; i++)
                    {
                        double x = 1170 - 66 * i, d = x - X; if (d < 14) continue; double v = d / 760, al = D.Lim((1 - v / 1.35) * 1.8);
                        if (al > .03) D.Sp(I.estrellita, x + 6 * Math.Sin(i * 4), CaminoY(x) + (D.Az(i * 2.7) - .5) * 26 + 16 * v, new() { h = (15 + 7 * D.Az(i)) * (1 + .4 * Math.Exp(-v * 5)), al = al * (.65 + .35 * Math.Sin(D.t * 9 + i * 2)), giro = v * 3 + i });
                    }
                }
            }
            if (!n)
            {
                var (dw, dh) = D.Mide(I.dunas); double H1 = 60 * e;
                for (int k = 0; k < 2; k++) D.Sp(I.dunas, k == 1 ? 965 : 315, gy - 1, new() { h = H1, ay = 1, sx = 672 / (dw * H1 / dh), voltea = k == 1, al = .92 });
                // la caravana, por su camino libre entre la rosca y las palmeras: van repartidos, asi siempre estan los tres
                double d = Camino(), e1 = e * (at ? 1 : 1.12);
                for (int c = 0; c < 3; c++)
                {
                    double q1 = CARAVANA[c * 3], q2 = CARAVANA[c * 3 + 1], q3 = CARAVANA[c * 3 + 2];
                    double v = D.Mod(d + (2 - q1) * CARR / 3 + 118, CARR), X = 790 + v * .965, al = D.Sv(v / 40) * D.Sv((CARR - v) / 44), pz = gy - 19 * e, h = q2 * e1;
                    D.Sombra(X, pz, h * .68, .8 * al); Bestia(TRES[c], X, pz, h, Fase(c, d, q3 * e1) + q1 * .31, al);
                    if (uc < 4.8)
                    {
                        double f = Math.Sin(D.PI * uc / 4.8) * al;
                        for (int j = 0; j < 5; j++) { double t = D.Mod(D.t * 1.5 + j * .2 + q1 * .1, 1); D.Luz(X - (20 + 44 * t) * e, pz - (3 + 20 * t) * e, (8 + 16 * t) * e, C(240, 204, 150), .42 * f * (1 - t)); }
                        for (int j = 0; j < 4; j++) { double t = D.Mod(D.t * .7 + j * .25 + q1 * .13, 1); D.Sp(I.estrellita, X + (D.Az(j + q1 * 5) - .6) * 80 * e, pz - (20 + 110 * t) * e, new() { h = 16 * Math.Sin(D.PI * t) * e + 2, al = f * Math.Sin(D.PI * t), giro = t * 5 + j }); }
                    }
                }
            }
            if (n)
            {
                D.Pon(I.mirra, 0, 0, new() { pared = true }); D.Pon(I.corona0, 0, 0, new() { pared = true }); D.Pon(I.cofre0, 0, 0, new() { pared = true }); D.Pon(I.zapatos, 0, 0, new() { pared = true });
                D.Pon(I.rosca, 0, 0, new() { pared = true }); D.Pon(I.corona1, 0, 0, new() { pared = true }); D.Pon(I.incienso, 0, 0, new() { pared = true });
            }
            else
            {
                D.Pon(I.palmeras, 58, 168, new() { lejos = true }); D.Pon(I.palmeras, 1222, 182, new() { lejos = true, voltea = true }); D.Pon(I.incienso, 196, 124); D.Foco(.5, .62, 34, C(255, 140, 60), .5, D.vela);
                D.Pon(COFRE[ab], CX, 128); D.Pon(I.mirra, 432, 120); D.Pon(I.zapatos, 540, 80, new() { sombra = .85 }); D.Pon(I.rosca, 676, 102, new() { sombra = .8 });
            }
            D.Fila();
            if (!n)
            {   // el humo del incienso
                RocolaOsF6Punto[] P = D.Puntos(I.incienso); double I1 = P.Length > 0 ? P[0][1] : .2, iy = gy - (1 - I1) * 124 * e;
                for (int i = 0; i < 3; i++) { double t = D.Mod(D.t * .16 + i / 3.0, 1); D.Sp(I.humo, 196 + 10 * Math.Sin(D.t * .7 + i * 2) * t, iy - 4 * e - 34 * t * e, new() { h = (46 + 54 * t) * e * (1 + .25 * D.golpe), ay = 1, al = .62 * Math.Sin(D.PI * t), voltea = i % 2 == 1 }); }
                if (ue < 3.6)
                {
                    double f = D.Sv(ue / .4) * D.Sv((3.6 - ue) / .6), Y = gy - 72 * e;
                    D.Luz(CX, Y, 120 * e * f, C(255, 206, 96), .75 * f * (.9 + .1 * Math.Sin(D.t * 9))); D.Luz(CX, Y - 30 * e, 40 * e * f, C(255, 240, 190), .6 * f, 96 * e * f);
                    Tesoro(CX, Y, ue - .18, 30, 560 * e, 760 * e, 16 * e + 3, 25 * e + 3, 3.2, 96, D.Veces(D.elige) * 7, gy + 2);
                }
            }
            if (at) D.Suelo(I.arena, new() { n = 2, sobra = 20, alto = .68 });
        }

        internal override void Delante()
        {
            if (D.modo != D.normal || D.portada == null) return; double q0 = D.portada[0], q1 = D.portada[1], u = D.Hace(D.elige);
            Tesoro(q0, q1 - 92, u, 16, 300, 420, 15, 22, 1.5, 140, D.Veces(D.elige) * 7);
        }
        // la estrella guia chiquita en la esquina del disco elegido: da un giro y destella cuando se mueve la eleccion
        internal override void Elegido(double a, double b, double m)
        {
            double k = D.Lim(m * 9) * Math.Exp(-Math.Min(m, 9) * 1.7); Guia(a + 8, b + 2, 44 + 16 * k, D.Sv(m / .9) * D.PI / 2 + .10 * Math.Sin(D.t * .9), 1);
        }
    }
}
