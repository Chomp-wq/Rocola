// LAS FECHAS NUEVAS: LA GUADALUPANA, 12 de diciembre (Pruebas/Fechas60/maqueta/f/guadalupana.js), con respeto y sin dibujarla. La moneda: se prende una veladora y
// su luz sube hecha estrella hasta el manto, donde se queda encendida. Elegir: se abre el ayate y caen las rosas. Cambia la cancion: crecen los rayos de oro y salen
// las palomas. La musica: las estrellas del manto titilan, cada una con su banda.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_guadalupana : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "guadalupana"; } }
        internal F6Fecha_guadalupana()
        {
            nombre = "Día de Guadalupe"; dias = "12 de diciembre"; pie = 11; aurora = new[] { C(58, 112, 226), C(255, 204, 104), C(244, 92, 140), C(92, 206, 214) };
            // moldura de oro con rosas encima; abajo cuelga el manto con sus estrellas; una rosa con roleos de oro en las esquinas
            arriba = new RocolaOsF6Viste { img = I.moldura, alto = 31, sube = .72, en = En(buscar: .58, panel: .50, lista: .80, cubo: 1.08) }; suOrilla = true;
            abajo = new RocolaOsF6Viste { img = I.mantilla, alto = 34, sube = .10, en = En(buscar: .50, letras: .50, lista: .70, panel: .46, cubo: 1.10) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 86, al = .78, en = En(lista: .62, panel: .50, buscar: .56) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = .62, dy = .50, giro = .04 };
            onda = new uint[] { 0xffd36a, 0xffe9b0, 0x6fa4ff };
            cabeza = new RocolaOsF6Cabeza { img = I.rosa0, alto = 31, dy = 0, luz = C(255, 150, 180), rueda = true };
        }
        private static readonly int[] RO = { I.rosa0, I.rosa1, I.rosa2 }, VC = { I.velroja, I.velclara, I.velverde };
        private static readonly int[] ORD = { 3, 9, 13, 1, 5, 11, 0, 6, 14, 8, 2, 10, 4, 12, 7 };
        private static readonly int[] ROSAS_Y_PETALOS = { I.rosa0, I.petalo00, I.rosa1, I.petalo13, I.rosa2, I.petalo04 };
        private static readonly int[] PETALOS = { I.petalo00, I.petalo10 };
        private static readonly uint[] CHISPA = { C(255, 220, 130), C(255, 244, 214) };
        private static readonly double[][] ESTRELLITAS_EX =
        {
            new double[] { 640, 725, 15 }, new double[] { 452, 872, 13 }, new double[] { 520, 930, 18 }, new double[] { 590, 880, 11 }, new double[] { 418, 948, 10 }, new double[] { 560, 975, 12 }, new double[] { 640, 940, 14 },
        };
        private static readonly double[][] ESTRELLITAS =
        {
            new double[] { 420, 936, 11 }, new double[] { 486, 966, 15 }, new double[] { 560, 940, 12 }, new double[] { 640, 972, 17 }, new double[] { 712, 942, 11 }, new double[] { 790, 964, 14 }, new double[] { 868, 938, 12 },
        };
        private static readonly double[][] COLGANTES =
        {
            new double[] { 107, 30, 56 }, new double[] { 320, 44, 60 }, new double[] { 486, 24, 54 }, new double[] { 794, 24, 54 }, new double[] { 960, 52, 54 }, new double[] { 1173, 26, 58 },
        };
        private static readonly double[] CIRIO_X = { 30, 990, 1248 }, CIRIO_H = { 172, 150, 176 };

        // rosas que caen de (a,b) al piso, dan un botecito, ruedan un poco y se quedan
        private static void Caen(double a, double b, double u, int n, double sem, double piso, double dur = 4.4)
        {
            if (u < 0 || u > dur) return;
            for (int i = 0; i < n; i++)
            {
                double s = sem + i * 2.71, t = u - i * .07; if (t < 0) continue; double vx = (D.Az(s) - .5) * 520 * D.e + 10, vy = -(90 + 290 * D.Az(s + 1)) * D.e, g = 760, h = (34 + 20 * D.Az(s + 2)) * (.35 + .65 * D.e), y1 = piso - h * .34 + 10 * D.Az(s + 5) * D.e, T1 = (-vy + Math.Sqrt(vy * vy + 2 * g * Math.Max(1, y1 - b))) / g, v2 = (vy + g * T1) * .20, T2 = 2 * v2 / g, X, Y;
                if (t < T1) { X = a + vx * t; Y = b + vy * t + .5 * g * t * t; } else if (t < T1 + T2) { double q = t - T1; X = a + vx * (T1 + .5 * q); Y = y1 - v2 * q + .5 * g * q * q; } else { X = a + vx * (T1 + .5 * T2) + vx * .16 * (1 - Math.Exp(-(t - T1 - T2) * 2.2)); Y = y1; }
                D.Sp(RO[(i + (int)sem) % 3], X, Y, new() { h = h, giro = (X - a) / (h * .6) + s, al = D.Lim((dur - u) / .9) * D.Lim(t * 9) });
            }
        }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            bool ex = D.modo == D.extendido;
            if (t == D.barra)
            {
                D.Tira(I.moldura, a, b - (ex ? 20 : 9), w, ex ? 32 : 23); double[][] S = ex ? ESTRELLITAS_EX : ESTRELLITAS;
                for (int i = 0; i < S.Length; i++) D.Sp(I.estrellita, S[i][0], S[i][1], new() { h = S[i][2] * 1.35, al = .30 + .30 * Math.Sin(D.t * 1.1 + i * 1.9) + .45 * (D.suena ? D.b[i] : 0) });
                if (!ex)
                {   // con la moneda arden tres llamitas sobre los creditos; al elegir saltan rosas de atras de la cola
                    double v = D.Hace(D.elige); if (v < 1.1) D.Estalla(ROSAS_Y_PETALOS, 1013, 934, v, new() { n = 14, v = 270, g = 600, tam = (15, 24), dur = 1.1, abre = 125, sem = D.Veces(D.elige) * 5 });
                    double u = D.Hace(D.moneda); if (u < 2.4)
                    {
                        double f = D.Sv(u / .25) * D.Sv((2.4 - u) / .6), Y = b + 17; D.Luz(1195, Y - 20, 52 * f, C(255, 190, 90), .85 * f * D.Late(D.vela));
                        for (int k = -1; k <= 1; k++) D.Sp(I.flama, 1195 + k * 30, Y, new() { h = (k != 0 ? 27 : 38) * f * (1 + .07 * Math.Sin(D.t * 13 + k * 2)), ay = 1, crudo = true, giro = .05 * Math.Sin(D.t * 7 + k) });
                    }
                }
                return;
            }
            double kk = t == D.boton ? 19 : (t == D.letras ? 16 : (t == D.tarjeta ? 17 : (t == D.pastilla ? 13 : (t == D.marco ? 22 : (t == D.casilla ? 14 : 0))))); if (kk == 0) return;
            double m = t == D.casilla ? 0 : Math.Min(r, h / 2) * .55; D.Tira(I.molduchica, a + m, b - kk * .66, w - 2 * m, kk);
        }

        internal override void Arriba()
        {
            double um = D.Hace(D.moneda); int nm = D.Veces(D.moneda); bool at = D.modo == D.atraccion; double e = at ? 1 : .86, W = D.W, w = W / 2 + 26; var (fw, fh) = D.Mide(I.manto); double h = w * fh / fw, uc = D.Hace(D.cambia), Y0 = at ? -27 : -36, ag = uc < 3 ? Math.Exp(-uc * 1.3) : 0;
            foreach (double[] f in COLGANTES) D.Cuelga(I.estrella, f[0], Y0 + 84, f[1], new() { h = f[2] * e, hilo = 0xe2bb62, amp = .05, gira = 1.4 });
            for (int j = 0; j < 2; j++)
            {
                double X = j == 0 ? 213 : 1067, L = at ? 10 : 16; RocolaOsF6Amarre p = D.Cuelga(I.lampara, X, Y0 + 101, L, new() { h = 112 * e, hilo = 0xd9ac4c, amp = .032, gira = 1 });
                D.Luz(p[0], p[1] + 112 * e * .37, (34 + 30 * Math.Max(0, 1 - Math.Abs(D.Hace(D.moneda) - .6) * 1.4)) * e, C(255, 96, 60), .7 * D.Late(D.vela, X));
            }
            // la luz de la veladora sube por la orilla, hecha estrella con su estela, hasta el manto
            if (um > .35 && um < 2.7)
            {
                double v = D.Sv((um - .35) / 1.35), f = um < 1.7 ? 1 : D.Lim((2.7 - um) / 1); var (X, Y) = Camino(v, at, e);
                for (int j = 9; j > 0; j--) { double z = D.Sv((um - .35 - j * .07) / 1.35); if (z > .01 && z < .99) { var (px, py) = Camino(z, at, e); D.Sp(I.estrellita, px + 4 * Math.Sin(j * 2.4), py, new() { h = (20 - 1.7 * j) * e + 3, al = .95 - .09 * j, giro = um * 3 + j }); } }
                D.Luz(X, Y, (58 + (um > 1.7 ? 50 * (1 - f) : 0)) * e, C(255, 218, 130), .95 * f); D.Sp(I.estrella, X, Y, new() { h = (at ? 56 : 46) * (um > 1.7 ? f : 1), giro = um * 2.2, al = f, crudo = true });
            }
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? W - w : 0; O o = new() { amp = 1.5 + 5 * ag, n = 22, fase = k * 2, voltea = k == 1 }; D.Ondea(I.manto, a, Y0, w, o);
                RocolaOsF6Punto[] P = D.Puntos(I.manto);
                for (int i = 0; i < P.Length; i++)
                {
                    RocolaOsF6Punto p = P[i]; double u = k == 1 ? 1 - p[0] : p[0], X = a + u * w, b = D.b[(i * 3 + k) % 8], q = D.suena ? .10 + 1.05 * b * b : .16 + .5 * Math.Pow(Math.Max(0, Math.Sin(D.t * 1.3 + i * 2.1 + k)), 6);
                    double fija = nm > 0 && ((i * 5 + k * 3) % 31) < Math.Min(nm, 20) ? .62 : 0, z = Math.Min(1, Math.Max(Math.Max(q, fija), 1.2 * D.Ola(um - 1.75, X / W, .80, .11)));
                    if (z > .2) D.Luz(X, Y0 + p[1] * h + D.OlaY(u, o), 5 + 9 * z, C(255, 226, 150), z);
                }
            }
        }
        // por donde sube la luz de la veladora
        private static (double, double) Camino(double q, bool at, double e)
        {
            double r = 1 - q, A0 = 250, A1 = D.y0 - 88 * e, B0 = at ? -40 : 20, B1 = at ? 640 : 470, C0 = at ? 66 : 96, C1 = at ? 52 : 40;
            return (r * r * A0 + 2 * r * q * B0 + q * q * C0, r * r * A1 + 2 * r * q * B1 + q * q * C1);
        }

        private static void Paloma(double q, double k, double s, bool at)
        {
            if (q < 0 || q > 1) return; double X = at ? D.Mez(420, 1360, q) : D.Mez(-60, 1350, q), Y = at ? D.Mez(276, 214, D.Sv(q * 1.6)) + 13 * k - 26 * Math.Sin(q * 5 + k) : D.y0 - D.Mez(60, 120, q) - 24 * k - 14 * Math.Sin(q * 6 + k);
            D.Vuelta(I.vuela0, 6, D.t * (1.9 + .3 * k) + k * .37, X, Y, new() { h = s, giro = -.10 + .10 * Math.Cos(q * 5 + k) });
        }
        internal override void Vuela()
        {
            D.Cae(new() { s = PETALOS, cuadros = 6, n = 15, tam = (13, 21), vel = 27, gira = .28, sem = 6, posa = 5 }); D.Chispas(new() { n = 6, c = CHISPA, r = 24 });
            // las palomas: salen de atras de la portada y se van por arriba a la derecha; de vez en cuando pasa una sola
            bool at = D.modo == D.atraccion; double u = D.Hace(D.cambia);
            if (D.modo != D.normal) { for (int k = 0; k < 3; k++) Paloma((u - .25 - k * .32) / 3.4, k, (at ? 74 : 58) - k * 8, at); double m = D.Mod(D.t + 9, 34) / 6; if (u > 5 && m < 1) Paloma(m, .6, at ? 62 : 50, at); }
        }

        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .56 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private static void Llama(double X, double Y, double H1, int i, double f = 1)
        {
            D.Luz(X, Y - H1 * .42, H1 * .92 * f, C(255, 178, 84), .62 * f * D.Late(D.vela, i)); D.Sp(I.flama, X, Y, new() { h = H1 * f * (1 + .06 * Math.Sin(D.t * 12 + i * 2)), ay = 1, crudo = true, giro = .05 * Math.Sin(D.t * 5.3 + i * 1.7) + .03 * D.Racha(X) });
        }
        private void Piso()
        {
            bool at = D.modo == D.atraccion, n = D.modo == D.normal; double e = D.e, uc = D.Hace(D.cambia), um = D.Hace(D.moneda), ue = D.Hace(D.elige), RX = 770, piso = D.y0 - 6 * e;
            // los rayos nacen del horizonte, detras del templo; crecen cuando cambia la cancion
            if (!n)
            {
                double g = uc < 3.4 ? Math.Sin(D.PI * Math.Pow(D.Lim(uc / 3.4), .62)) : 0; if (g > .02) D.Sp(I.haz, RX, piso, new() { h = (100 + 108 * g) * e, ay = 1, suma = true, crudo = true, al = .85 * g });
                D.Sp(I.rayos, RX, piso, new() { h = 135 * e * (1 + (at ? .10 : .24) * g + .008 * D.golpe), ay = 1, al = .92 });
            }
            if (n)
            {
                D.Pon(I.cirio, 0, 0, new() { pared = true }); D.Pon(I.florero, 0, 0, new() { pared = true }); D.Pon(I.ayate, 0, 0, new() { pared = true }); D.Pon(I.basilica, 0, 0, new() { pared = true }); D.Pon(I.maguey, 0, 0, new() { pared = true }); D.Pon(I.florero, 0, 0, new() { pared = true, voltea = true }); D.Pon(I.cirio, 0, 0, new() { pared = true });
            }
            else
            {
                D.Pon(I.maguey, 610, 76, new() { lejos = true, sombra = .6 }); D.Pon(I.maguey, 926, 70, new() { lejos = true, sombra = .6, voltea = true });
                D.Pon(I.basilica, RX, 136, new() { pared = true, sombra = .7 }); D.Foco(.5, .88, 26, C(255, 180, 90), .5, D.vela);
                D.Pon(I.cirio, 30, 172, new() { pared = true }); D.Pon(I.florero, 98, 128, new() { pared = true }); D.Pon(I.gradas, 250, 92, new() { sombra = .8 });
                D.Pon(I.ayate, 452, 172, new() { pared = true, sombra = .7, giro = ue < 1.6 ? .045 * Math.Sin(ue * 17) * Math.Pow(1 - ue / 1.6, 1.5) : 0 });
                D.Pon(I.cirio, 990, 150); D.Pon(I.florero, 1056, 120, new() { pared = true, voltea = true }); D.Pon(I.maguey, 1156, 100, new() { pared = true }); D.Pon(I.cirio, 1248, 176, new() { pared = true });
            }
            D.Fila();
            if (n && uc < 4.6) for (int k = 0; k < 3; k++) { double q = (uc - k * .42) / 3.6; if (q > 0 && q < 1) D.Vuelta(I.vuela0, 6, D.t * (1.9 + .3 * k) + k * .37, D.Mez(-50, 1330, q), D.y0 - 20 - 7 * Math.Sin(q * 9 + k), new() { h = 50 - 5 * k, giro = -.06 * Math.Cos(q * 9 + k) }); }
            // en la pared: la luz de la veladora de Creditos va encendiendo, una tras otra, las estrellas del manto a lo largo de la barra, por atras de los titulos
            if (n && um < 4.4) for (int i = 0; i < 13; i++)
            {
                double v = um - .35 - .085 * i; if (v < 0 || v > 3) continue; double s = D.Sv(v / .25) * (1 + .45 * Math.Exp(-v * 4) * (v > .1 ? 1 : 0)), al = D.Lim((3 - v) / .7), t = .5 + .5 * Math.Sin(D.t * 5 + i * 1.9), X = 1236 - 100 * i, Y = D.y0 - 24 - 7 * Math.Sin(i * 2.1);
                D.Luz(X, Y, (19 + 6 * t) * s, C(255, 214, 120), (.45 + .35 * t) * al); D.Sp(I.estrella, X, Y, new() { h = (33 + 7 * (i % 2)) * s, giro = .10 * Math.Sin(D.t * 1.4 + i) + (1 - D.Sv(v / .5)) * 1.6, al = al, crudo = true });
            }
            if (!n)
            {   // las veladoras de las gradas y las llamas
                RocolaOsF6Punto[] G = D.Puntos(I.gradas); double gh = 92 * e, gw = gh * 238 / 94, gy = D.y0 + 2 - D.pie * e; int pon = Math.Min(15, 6 + D.Veces(D.moneda)); double vh = 35 * e;
                for (int i = G.Length - 1; i >= 0; i--)
                {
                    RocolaOsF6Punto p = G[i]; double X = 250 + (p[0] - .5) * gw, Y = gy - (1 - p[1]) * gh + 2 * e; int k = Array.IndexOf(ORD, i); D.Sp(VC[i % 3], X, Y, new() { h = vh, ay = .98 });
                    if (k < pon) { double nu = k == pon - 1 && um < 9 ? D.Sv((um - .1) / .5) : 1, fl = um < 2.2 && (k == pon - 1) ? Math.Max(0, 1 - Math.Abs(um - .45) * 1.5) : 0; if (nu > 0) Llama(X, Y - vh * .80, 22 * e * (1 + .7 * fl), i, nu); if (fl > 0) D.Luz(X, Y - vh, 70 * e * fl, C(255, 214, 130), .85 * fl); }
                }
                if (um < 2.4 && um > .1)
                {
                    int i = ORD[pon - 1]; double px = i < G.Length ? G[i][0] : .5, py = i < G.Length ? G[i][1] : .5, X = 250 + (px - .5) * gw, Y = gy - (1 - py) * gh - vh;
                    for (int k = 0; k < 5; k++) { double q = um - .2 - k * .09; if (q > 0 && q < 1.5) D.Sp(I.estrellita, X + (D.Az(k) - .5) * 70 * e + 10 * Math.Sin(q * 4 + k), Y - q * (58 + 30 * D.Az(k + 3)) * e, new() { h = (9 + 6 * D.Az(k + 6)), al = D.Lim(q * 6) * (1 - q / 1.5), giro = q * 2 + k }); }
                }
                RocolaOsF6Punto[] Q = D.Puntos(I.cirio); double qy = Q.Length > 0 ? Q[0][1] : .14;
                for (int i = 0; i < 3; i++) Llama(CIRIO_X[i], gy - (1 - qy) * CIRIO_H[i] * e + 2 * e, 30 * e, i * 3);
            }
            if (at) D.Suelo(I.rosal, new() { n = 2, sobra = 20, alto = .51 });
            // el ayate se abre: las rosas caen, botan y ruedan por el piso
            if (!n)
            {
                double u = D.Hace(D.elige); int sem = D.Veces(D.elige) * 13;
                if (u < 4.8) { if (u < 1.5) { double f = Math.Sin(D.PI * u / 1.5); D.Luz(452, D.y0 - 100 * e, 108 * e * f, C(255, 214, 150), .8 * f); } Caen(452, D.y0 - (at ? 128 : 112) * e, u, 30, sem, D.y0 - (at ? 16 : 4), 4.8); }
            }
        }
        internal override void Delante()
        {
            if (D.modo != D.normal || D.portada == null) return; double[] q = D.portada; double u = D.Hace(D.elige);
            if (u < 1.9) D.Estalla(RO, q[0], q[1] - 104, u, new() { n = 18, v = 330, g = 560, tam = (22, 36), dur = 1.9, abre = 140, sem = D.Veces(D.elige) * 7 });
        }
        // una paloma posada en la esquina del disco elegido: aletea cuando se mueve la eleccion
        internal override void Elegido(double a, double b, double m)
        {
            a -= 1.5 * D.marcoBaja; b += .3 * D.marcoBaja;   // (del segundo renglon en adelante la paloma se corre al hueco: no toca el titulo de arriba)
            double u = Math.Min(m, D.Hace(D.elige));
            if (u < 1) { double k = Math.Sin(D.PI * u); D.Vuelta(I.vuela0, 6, D.t * 2.6, a + 16, b - 16 - 20 * k, new() { h = 74, giro = -.12 * k }); }
            else D.Sp(I.paloma, a + 18, b - 1 + .6 * Math.Sin(D.t * 1.4), new() { h = 33, ay = .97 });
        }
    }
}
