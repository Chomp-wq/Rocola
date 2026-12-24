// LAS FECHAS NUEVAS: LAS POSADAS (Pruebas/Fechas60/maqueta/f/posadas.js). La moneda: el palo le pega a la pinata grande, se mece y suelta dulces. Elegir: la pinata
// se rompe, los dulces ruedan por el piso y baja otra. Cambia la cancion: los faroles se apagan y prenden en cadena. Los agudos: chispean las luces de bengala.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_posadas : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "posadas"; } }
        internal F6Fecha_posadas()
        {
            nombre = "Posadas"; dias = "16 al 23 de diciembre"; pie = 10; aurora = new[] { C(240, 34, 126), C(255, 170, 40), C(18, 181, 189), C(122, 47, 192) };
            // un brazo de pinata encima de cada barra y portada, flecos de papel de china abajo, papel picado en las esquinas del vidrio
            arriba = new RocolaOsF6Viste { img = I.flecocap, alto = 25, sube = .62, en = En(buscar: .70, panel: .60, lista: .72, cubo: 1.16) }; suOrilla = true;
            abajo = new RocolaOsF6Viste { img = I.flecos, alto = 30, sube = .06, en = En(buscar: .50, letras: .56, boton: .46, lista: .6, panel: .44, cubo: .95) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 84, al = .42, en = En(barra: .9, lista: .8, panel: .50, buscar: .50) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = .86, dy = .52, giro = .06 };
            onda = new uint[] { 0xff4a9a, 0xffd23a, 0x2ad0d6, 0xb06cf0 };
            cabeza = new RocolaOsF6Cabeza { img = I.pinatarueda, alto = 31, dy = -1, luz = C(255, 214, 120), rueda = true };
        }
        private static readonly int[] DU = { I.dulce0, I.cacahuate, I.dulce1, I.mandarina, I.dulce2, I.cacahuate, I.dulce3 };
        private static readonly int[] PAPELITOS = { I.papelito00, I.papelito10, I.papelito20 };
        private static readonly uint[] CHISPA = { C(255, 214, 110), C(255, 150, 200) };
        // los faroles: [farol apagado (el prendido es el que sigue), x, y, hilo] y el color de su luz
        private static readonly int[] F_N = { I.farolambar0, I.farolturq0, I.farolrosa0, I.farolmorado0, I.farolambar0, I.farolrosa0 };
        private static readonly double[] F_X = { 268, 391, 514, 766, 889, 1012 }, F_Y = { 66, 82, 92, 92, 82, 66 }, F_L = { 50, 54, 38, 38, 30, 62 };
        private static readonly uint[] F_C = { C(255, 150, 50), C(60, 220, 220), C(255, 80, 140), C(170, 100, 255), C(255, 150, 50), C(255, 80, 140) };
        private static readonly int[] FAROLITOS = { I.farolrosa0, I.farolambar0, I.farolturq0, I.farolmorado0, I.farolambar0, I.farolrosa0, I.farolturq0, I.farolambar0, I.farolmorado0, I.farolrosa0 };
        private static readonly double[][] VAPOR = { new double[] { 392, 126, 60, .15 }, new double[] { 474, 62, 30, .0 } };

        // dulces que salen de (a,b), rebotan en el piso, ruedan y se quedan un rato
        private static void Ruedan(double a, double b, double u, int n0, int sem, double piso, double fuerza = 1, double dur = 4.2)
        {
            if (u < 0 || u > dur) return; int n = (int)D.Round(n0 * Math.Min(1, D.cuota + .25));
            for (int i = 0; i < n; i++)
            {
                double s = sem + i * 3.31, vx = (D.Az(s) - .5) * 430 * fuerza, vy = -(60 + 330 * D.Az(s + 1)) * fuerza, g = 980, h = 16 + 15 * D.Az(s + 2), y1 = piso - h * .38 + 9 * D.Az(s + 5);
                // el tiempo en que toca el piso, y dos rebotes
                double T1 = (-vy + Math.Sqrt(vy * vy + 2 * g * (y1 - b))) / g, v2 = (vy + g * T1) * .34, T2 = 2 * v2 / g, v3 = v2 * .36, T3 = 2 * v3 / g, X, Y, w = (vx > 0 ? 1 : -1) * (3 + 4 * D.Az(s + 3));
                if (u < T1) { X = a + vx * u; Y = b + vy * u + .5 * g * u * u; }
                else if (u < T1 + T2) { double q = u - T1; X = a + vx * T1 + vx * .62 * q; Y = y1 - v2 * q + .5 * g * q * q; }
                else if (u < T1 + T2 + T3) { double q = u - T1 - T2; X = a + vx * (T1 + .62 * T2) + vx * .45 * q; Y = y1 - v3 * q + .5 * g * q * q; }
                else { double q = 1 - Math.Exp(-(u - T1 - T2 - T3) * 1.7); X = a + vx * (T1 + .62 * T2 + .45 * T3) + vx * .24 * q; Y = y1; }
                double an = (X - a) / (h * .5); D.Sp(DU[(i + sem) % 7], X, Y, new() { h = h, giro = an + (u < T1 ? w * u * .4 : w * T1 * .4), al = D.Lim((dur - u) / .8) });
            }
        }
        // cad: cuanto esta prendido lo que esta en x (0 a 1); des: el destello cuando se prende
        private static double T0(double x) { return .30 + x / 1280 * 1.75; }
        private static double Cad(double x) { double u = D.Hace(D.cambia); return u > 5 ? 1 : (u < .18 ? 1 - u / .18 : D.Sv((u - T0(x)) / .16)); }
        private static double Des(double x) { double u = D.Hace(D.cambia) - T0(x); return u < 0 || u > 1.1 ? 0 : Math.Min(1, u * 9) * Math.Exp(-u * 3.2); }

        // lo angosto lleva la misma orilla de tiras mas anchas, para que se distingan los colores
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.barra)
            {
                bool e = D.modo == D.extendido; D.Tira(I.flecocap, a, b - (e ? 17 : 3), w, e ? 27 : 19);
                // de atras de las pastillas de creditos y de la cola saltan dulces
                double u = D.Hace(D.moneda); if (!e && u < 1) D.Estalla(DU, 1195, 934, u, new() { n = 9, v = 255, g = 640, tam = (15, 22), dur = 1, abre = 110, sem = D.Veces(D.moneda) * 5 });
                double v = D.Hace(D.elige); if (!e && v < 1.1) D.Estalla(DU, 1013, 934, v, new() { n = 13, v = 275, g = 640, tam = (15, 22), dur = 1.1, abre = 120, sem = D.Veces(D.elige) * 5 + 2 });
                return;
            }
            double k = t == D.boton ? 17 : (t == D.letras ? 14 : (t == D.tarjeta ? 14 : (t == D.pastilla ? 12 : (t == D.marco ? 19 : (t == D.casilla ? 12 : 0))))); if (k == 0) return;
            double m = t == D.casilla ? 0 : Math.Min(r, h / 2) * .55; D.Tira(I.flecochico, a + m, b - k * .66, w - 2 * m, k);
        }

        // el palo: entra por la derecha, pega y se va
        private static void Pega(double u, double e, double S, double Y0, double L)
        {
            if (u < -.05 || u > .75) return; double k = u < .16 ? D.Sv(u / .16) : 1 - D.Sv((u - .22) / .45), an = D.Mez(-1.05, .10, k), px = D.W + 40 - 22 * k, py = Y0 + L + S * .80;
            if (k > 0) D.Sp(I.palo, px, py, new() { w = 200 * e, ax = .96, ay = .5, giro = -an * -1, al = D.Lim(k * 4) });
        }
        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .86, W = D.W, w = W / 2 + 26, um = D.Hace(D.moneda), ue = D.Hace(D.elige), YP = at ? -37 : -44; var (fw, fh) = D.Mide(I.picado); double h = w * fh / fw; O A = new() { amp = 2.6, n = 12 };
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? W - w : 0; O o = A with { fase = k * 2, voltea = k == 1 }; D.Ondea(I.picado, a, YP, w, o);
                RocolaOsF6Punto[] P = D.Puntos(I.picado);
                for (int i = 0; i < P.Length; i++) { RocolaOsF6Punto p = P[i]; double u = k == 1 ? 1 - p[0] : p[0], X = a + u * w, q = Cad(X), z = Des(X), Y = YP + p[1] * h + D.OlaY(u, o); D.Luz(X, Y, 11 + 26 * z, C(255, 206, 120), q * .66 * D.Late(D.foco, i + k * 9) + z); }
            }
            // los faroles: se apagan de golpe y se prenden en cadena
            for (int i = 0; i < F_N.Length; i++)
            {
                double fx = F_X[i], on = Cad(fx), fl = Des(fx), H1 = 100 * e; O o = new() { h = H1, hilo = 0xcaa56a, amp = .055 + .14 * fl };
                RocolaOsF6Amarre p = D.Cuelga(F_N[i], fx, F_Y[i], F_L[i], o with { al = on >= .99 ? 0 : 1 }); D.Cuelga(F_N[i] + 1, fx, F_Y[i], F_L[i], o with { al = on });
                double y = p[1] + H1 * .50, hi = D.lis != 0 && fx > D.lisDe && fx < D.lisA ? 1 - D.lis : 1; D.Luz(p[0] - H1 * .5 * Math.Sin(p[2] * 1.5), y, (22 + 52 * fl) * e, F_C[i], hi * on * (.44 * D.Late(D.vela, i * 1.3) + .10 * D.b[2 + i % 4] + .5 * fl));
            }
            // las pinatas: la de la derecha es la que recibe
            double S = at ? 192 : 168, X0 = 1138, Y0 = -6, L = at ? 16 : 12, golpea = um < 3 ? Math.Exp(-um * 1.15) * Math.Sin(um * 6.4) * .55 : 0;
            D.Cuelga(I.pinata2, 132, -6, L, new() { h = S * .90, hilo = 0xcaa56a, amp = .05, gira = 1.15, fase = 2 });
            bool rota = ue < 7, esta = true; double baja = 0, g = 0;
            if (rota) { if (ue < .22) g = .18 * Math.Sin(ue * 60) * ue / .22; else if (ue < 1.9) esta = false; else { double q = D.Lim((ue - 1.9) / 1.3), c = 1 - Math.Exp(-q * 5.5) * Math.Cos(q * 10); baja = -(S + 60) * (1 - c); } }
            if (esta) D.Cuelga(I.pinata, X0, Y0 + baja, L, new() { h = S, hilo = 0xcaa56a, amp = .045, gira = 1, fase = .6, giro = golpea + g });
            // el palo entra por la derecha, pega y se va
            Pega(um, e, S, Y0, L); Pega(ue, e, S, Y0, L);
            if (um < .42 && um > .12) D.Luz(X0 - 8, Y0 + L + S * .76, 64 * (1 - Math.Abs(um - .2) * 3), C(255, 226, 150), .8 * (1 - (um - .12) / .3));
            Ruedan(X0 - 6, Y0 + L + S * .62, um - .15, 9, D.Veces(D.moneda) * 17, D.y0 + 2, .75, 3.2);
            // rota: vuelan los picos y los tiestos, llueven los dulces
            double ur = ue - .2; if (ur >= 0 && ur < 4.4)
            {
                double cy = Y0 + L + S * .56; if (ur < .5) D.Luz(X0, cy, 150 * Math.Sin(D.PI * Math.Min(1, ur / .5 + .12)), C(255, 226, 150), .8 * (1 - ur / .5));
                for (int i = 0; i < 7; i++) { double an = D.PI / 2 + (i + .5) * 2 * D.PI / 7, v = 210 + 80 * D.Az(i), x1 = X0 + Math.Cos(an) * (S * .26 + v * ur * (1 - .16 * ur)), y1 = cy - Math.Sin(an) * (S * .26 + v * ur * .5) + 430 * ur * ur; if (ur < 1.5) D.Sp(I.pico0 + i % 3, x1, y1, new() { h = S * .34, giro = -an - D.PI / 2 + ur * (i % 2 != 0 ? 3 : -3.4), al = D.Lim((1.5 - ur) / .35) * D.Z(x1, y1) }); }
                for (int i = 0; i < 6; i++) { double v = (D.Az(i + 40) - .5) * 420, x1 = X0 + v * ur, y1 = cy - 120 * D.Az(i + 9) * ur * 2 + 560 * ur * ur; if (ur < 1.3) D.Sp(I.tiesto, x1, y1, new() { h = 18 + 12 * D.Az(i), giro = ur * 7 * (D.Az(i + 3) - .5) + i, al = D.Lim((1.3 - ur) / .3) }); }
                Ruedan(X0, cy, ur, 30, D.Veces(D.elige) * 31, D.y0 + 3, 1.15, 4.4);
            }
        }

        internal override void Vuela() { D.Cae(new() { s = PAPELITOS, cuadros = 5, n = 16, tam = (11, 19), vel = 26, gira = .35, plano = .10, sem = 4, posa = 5 }); D.Chispas(new() { n = 5, c = CHISPA, r = 22 }); }

        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .56 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        // la luz de una vela o ventana de lo que esta en x: se apaga y se prende con la cadena
        private static void LuzC(double x, double dx, double dy, double r, uint c, double f) { double q = Cad(x), z = Des(x); D.Foco(dx, dy, r * (1 + 1.5 * z), c, f * q + 1.0 * z, D.vela); }
        private void Piso()
        {
            bool at = D.modo == D.atraccion, n = D.modo == D.normal; double uc = D.Hace(D.cambia);
            D.Pon(I.pueblo, 690, 76, new() { lejos = true, sombra = 0 });
            D.Pon(I.farolvara, 30, 164, new() { pared = true }); LuzC(30, .5, .21, 27, C(255, 180, 90), .8);
            D.Pon(I.nopal, 110, 114, new() { pared = true }); D.Pon(I.canasta, 208, 90, new() { baja = -.04 });
            D.Pon(I.velitas, 292, 84, new() { baja = -.12 }); LuzC(292, .24, .43, 15, C(255, 170, 80), .7); LuzC(292, .51, .24, 17, C(255, 170, 80), .8); LuzC(292, .77, .50, 15, C(255, 170, 80), .7);
            D.Pon(I.olla, 392, 126, new() { pared = true }); LuzC(392, .5, .86, 25, C(255, 96, 30), .6);
            D.Pon(I.jarrito, 474, 50, new() { baja = -.30 });
            D.Pon(I.bengalas, 596, 96, new() { pared = true }); D.Pon(I.peregrinos, 724, 132); LuzC(724, .77, .30, 30, C(255, 180, 90), .65);
            D.Pon(I.farolvara, 846, 172, new() { pared = true }); LuzC(846, .5, .21, 27, C(255, 180, 90), .8);
            D.Pon(I.posada, 1010, 178, new() { pared = true }); LuzC(1010, .39, .82, 34, C(255, 170, 70), .5); LuzC(1010, .69, .66, 26, C(255, 170, 70), .45);
            D.Pon(I.jarrito, 1138, 48, new() { baja = -.25 }); D.Pon(I.nopal, 1234, 118, new() { pared = true, voltea = true });
            D.Fila();
            // en la pared: farolitos que se prenden en cadena por encima de la barra, detras de los titulos
            if (n && uc < 5.4) for (int i = 0; i < FAROLITOS.Length; i++)
            {
                double X = 64 + i * 128, q = Cad(X), z = Des(X), al = D.Lim((5.4 - uc) / .8) * D.Lim(uc / .2);
                D.Sp(FAROLITOS[i] + (q > .5 ? 1 : 0), X + 3 * Math.Sin(D.t * 1.6 + i), D.y0 - 47, new() { h = 46, ay = 0, al = al, giro = .07 * Math.Sin(D.t * 1.9 + i) + .4 * z * Math.Sin(uc * 17) }); if (q > 0) D.Luz(X, D.y0 - 26, (26 + 34 * z), C(255, 190, 110), al * (.45 * q + z));
            }
            // en la pared: al caer la moneda se asoma una pinata atras de Creditos, le pegan y sus dulces brincan por toda la barra, por atras de los titulos
            {
                double u = D.Hace(D.moneda); if (n && u < 4.4)
                {
                    double s = D.Sv(u / .3) * D.Sv((2.6 - u) / .5), g = u > .45 ? .55 * Math.Exp(-(u - .45) * 1.5) * Math.Sin((u - .45) * 10) : 0; if (s > .02) D.Sp(I.pinata, 1034, D.y0 - 62, new() { h = 66 * s, ay = .02, giro = g });
                    if (u > .45) for (int i = 0; i < 20; i++)
                    {
                        double v = u - .5 - .045 * i, q = D.Az(i * 3.3 + D.Veces(D.moneda)), du = 1.5 + .9 * q; if (v < 0 || v > du) continue; int dir = i % 3 == 2 ? 1 : -1; double X = 1040 + dir * (30 + (dir > 0 ? 150 : 430) * (.35 + .65 * q)) * v / 1.1, b = Math.Abs(Math.Sin(v * (5.2 + q * 1.6))) * Math.Exp(-v * .9);
                        D.Sp(DU[i % DU.Length], X, D.y0 - 12 - 46 * b, new() { h = 21 + 5 * q, giro = dir * v * 5 + i, al = D.Lim(v * 9) * D.Lim((du - v) * 3) });
                    }
                }
            }
            if (at) D.Suelo(I.musgo, new() { n = 2, sobra = 20, alto = .48 });
            // el vapor del ponche y las luces de bengala
            if (!n)
            {
                double e = D.e;
                for (int i = 0; i < 2; i++) { double[] v = VAPOR[i]; for (int k = 0; k < 2; k++) { double u = D.Mod(D.t * .22 + k * .5 + v[3], 1); D.Sp(I.vapor, v[0] + 5 * Math.Sin(D.t * .8 + i + k * 3), D.y0 - (9 + v[1] * .93) * e - u * 34 * e, new() { h = v[2] * e * (.7 + .6 * u), ay = 1, al = .85 * Math.Sin(D.PI * u), sx = k != 0 ? -1 : 1 }); } }
            }
            RocolaOsF6Punto[] P = D.Puntos(I.bengalas); double bh = (n ? 0 : 96) * D.e;
            if (bh != 0)
            {
                double ag = D.suena ? .45 * (D.b[5] + D.b[6] + D.b[7]) / 1.6 : .45, f = Math.Floor(D.t * 14);
                for (int i = 0; i < P.Length; i++)
                {
                    RocolaOsF6Punto p = P[i]; double X = 596 + (p[0] - .5) * bh * 82 / 111, Y = D.y0 + 2 - 10 * D.e - (1 - p[1]) * bh, r = (28 + 38 * ag * (.7 + .5 * D.Az(f + i * 7))) * D.e * 1.15;
                    D.Sp(I.chispa0 + (int)((f + i) % 3), X, Y, new() { h = r * 1.9 * (1 + .5 * Des(596)), suma = true, crudo = true, giro = D.Az(f * 1.3 + i) * 6.28, al = .95 * Math.Max(.12, Cad(596)) }); D.Luz(X, Y, r * .62, C(255, 200, 110), .5 + .3 * ag);
                    for (int k = 0; k < 4; k++) { double s = i * 9 + k * 2.3, u = D.Mod(D.t * 1.5 + D.Az(s), 1), v = Math.Floor(D.t * 1.5 + D.Az(s)), a = (D.Az(s + v) - .5) * 70 * D.e * (.6 + ag); D.Luz(X + a * u, Y - (20 * D.Az(s + v + 1) - 46 * u) * u * D.e, 2.6, C(255, 220, 150), .95 * (1 - u)); }
                }
            }
        }
        // en la pared: la pinatita del disco elegido suelta dulces al pedir y se mece al mover
        internal override void Delante()
        {
            if (D.modo != D.normal || D.portada == null) return; double u = D.Hace(D.elige); double[] q = D.portada;
            if (u < 1.7) D.Estalla(DU, q[0] - 96, q[1] - 84, u - .08, new() { n = 15, v = 300, g = 620, tam = (15, 25), dur = 1.5, abre = 210, sem = D.Veces(D.elige) * 7 });
        }
        internal override void Elegido(double a, double b, double m)
        {
            double k = Math.Max(0, 1 - m / 1.6), u = D.Hace(D.elige), r = u < 1.8 ? Math.Max(0, 1 - u / 1.8) : 0;
            D.Sp(I.pinatita, a + 10, b - 8, new() { h = 64, ay = .02, giro = -.06 + .05 * Math.Sin(D.t * 1.5) + .42 * k * k * Math.Sin(m * 9) + .5 * r * r * Math.Sin(u * 13) });
        }
    }
}
