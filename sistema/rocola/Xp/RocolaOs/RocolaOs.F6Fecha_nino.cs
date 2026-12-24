// LAS FECHAS NUEVAS: EL DIA DEL NINO (Pruebas/Fechas60/maqueta/f/nino.js). La moneda: silba el tren y echa humo de algodon. Elegir: de la caja sorpresa brinca el
// resorte con su estrella. Cambia la cancion: el tren da la vuelta completa. La musica: rebota la pelota, gira el trompo, se mecen el caballito y los globos, y
// brincan los cubos con letras, uno por banda.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_nino : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "nino"; } }
        internal F6Fecha_nino()
        {
            pie = 15; nombre = "Día del Niño"; dias = "30 de abril"; aurora = new[] { C(255, 84, 84), C(255, 206, 60), C(74, 160, 255), C(96, 214, 110) };
            arriba = new RocolaOsF6Viste { img = I.bloques, alto = 31, sube = .70, en = En(barra: .82, buscar: .62, panel: .58, lista: .95, boton: .62, letras: .50, tarjeta: .56, pastilla: .46, marco: .78, casilla: .50, cubo: 1.1) };
            abajo = new RocolaOsF6Viste { img = I.cuentas, alto = 32, sube = .06, en = En(buscar: .50, letras: .48, boton: .44, panel: .46, cubo: 1.05) };
            esquina = new RocolaOsF6Viste { img = I.crayones, tam = 66, ax = .17, ay = .17, en = En(lista: 1, panel: .8, buscar: .7), cuales = CUALES };
            gorro = new RocolaOsF6Gorro { img = I.gorra0, alto = .84, dy = .56, giro = .08 };
            onda = new uint[] { 0xff5148, 0xffd02e, 0x42a5ff, 0x54cf66 };
            cabeza = new RocolaOsF6Cabeza { img = I.locomini, alto = 30, dy = -9, luz = C(255, 220, 150) };
        }
        private static readonly int[] CUALES = { 0, 1 }, BURBUJA = { I.burbuja }, SALTAN = { I.pelota, I.cubosabc, I.yoyo, I.monito, I.pelota, I.canicas };
        // 'D','I2','A','','D','E','L','','N','I','N2','O'
        private static readonly int[] LET = { I.cuboD, I.cuboI2, I.cuboA, -1, I.cuboD, I.cuboE, I.cuboL, -1, I.cuboN, I.cuboI, I.cuboN2, I.cuboO };
        private static readonly int[] TREN = { I.loco, I.vagona, I.vagonb, I.vagonc }; private static readonly double[] TREN_D = { 0, 122, 228, 334 }, TREN_H = { 96, 84, 84, 84 };
        private static readonly int[] PASA = { I.vagonc, I.vagonb, I.vagona, I.loco }; private static readonly double[] PASA_D = { 127, 88, 49, 0 }, PASA_H = { 38, 38, 38, 46 };
        private static readonly int[] LTREN = { I.loco, I.vagonb, I.vagona }; private static readonly double[] LTREN_D = { 0, -44, -84 }, LTREN_H = { 34, 26, 26 };
        private static readonly double[] REHX_H = { 88, 72, 72 };
        private const double L = 1840;   // lo que recorre el tren en una vuelta

        // en el escaparate la locomotora va y viene sin tapar al robot; al cambiar de cancion da la vuelta completa
        private static (double, double) DondeTren()
        {
            double u = D.Mod(D.t / 46, 1), k = u < .5 ? D.Sv(u * 2) : D.Sv(2 - u * 2), b = 470 + 650 * k, c = D.Hace(D.cambia); if (c >= 3.6) return (b, b);
            double p = b + L * D.Sv(c / 3.6); return (D.Mod(p, L), p);
        }
        private static void Humo(double a, double b, double t, double k, int n, double h, double al = 1)
        {
            for (int i = 0; i < n; i++) { double u = D.Mod(t * k + (double)i / n, 1), s = i * 3.1 + Math.Floor(t * k + (double)i / n) * 1.7; D.Sp(I.humo0 + i % 2, a - 26 * u * u * (1 + D.viento) + 9 * Math.Sin(u * 5 + s), b - h * 1.9 * u, new() { h = h * (.35 + .95 * u), al = al * D.Lim(u * 7) * Math.Pow(1 - u, .8), giro = s + u }); }
        }
        // juguetes que saltan, caen, rebotan en el piso y se quedan quietos antes de irse
        private static void Saltan(double a, double b, double u, int n, double V, double t0, double t1tam, double dur, double sem, double abre, double piso)
        {
            if (u < 0 || u > dur) return; const double g = 720; double f = piso;
            for (int i = 0; i < n; i++)
            {
                double q = D.Or(sem, 0) + i * 4.13, an = (-90 + (D.Az(q) - .5) * abre) * D.PI / 180, v = V * (.45 + .55 * D.Az(q + 1)), h = t0 + (t1tam - t0) * D.Az(q + 2), vy = -Math.Sin(an) * v, vx = Math.Cos(an) * v, F = f - h * .45, t1 = (vy + Math.Sqrt(vy * vy + 2 * g * Math.Max(1, F - b))) / g, w = g * t1 - vy, T2 = t1 + .76 * w / g; double Y, X;
                if (u < t1) { Y = b - vy * u + .5 * g * u * u; X = a + vx * u; }
                else if (u < T2) { double d = u - t1; Y = F - .38 * w * d + .5 * g * d * d; X = a + vx * (t1 + .6 * d); }
                else { Y = F; X = a + vx * (t1 + .6 * (T2 - t1)) + vx * .25 * (1 - Math.Exp(-2 * (u - T2))); }
                D.Sp(SALTAN[i % SALTAN.Length], X, Y, new() { h = h, al = D.Lim((dur - u) * 2.2) * (D.modo == D.atraccion && X > 604 ? D.Lim((Y - h * .5 - 704) / 12) : 1), giro = (X - a) / (h * .6) + q });
            }
        }
        private void Gorra() { gorro.img = I.gorra0 + (int)Math.Floor(D.Mod(D.t * (D.suena ? 7 + 5 * D.b[6] : 3), 1) * 4); }
        private static int Trompo(double x) { return I.trompo0 + (int)Math.Floor(D.Mod(x, 1) * 4); }
        // brincan pelotitas y bloques en la orilla de una pastilla de la barra
        private static void Brincan(double a, double b, double w, double u)
        {
            if (u > 2.6) return;
            for (int i = 0; i < 5; i++)
            {
                double v = u - .12 * i; if (v <= 0 || v > 1.9) continue; double k = v / 1.9, y = Math.Abs(Math.Sin(k * Math.PI * 3)) * (1 - k) * 24;
                D.Sp(i % 2 != 0 ? I.monito : I.pelota, a + 14 + (w - 28) * i / 4, b - 8 - y, new() { h = (i % 2 != 0 ? 11 : 15) * D.Lim(v * 6) * D.Lim((1.9 - v) * 5), giro = v * 6 + i });
            }
        }
        // en la pared, con la moneda: el tren de madera pasa por la barra de la rocola, frena junto a los creditos y silba
        private static double AlTren(double X, double u) { return D.Lim((X - 392) / 40) * D.Lim((4.4 - u) * 2.2); }
        private static void PasaTren(double u)
        {
            if (u > 4.4) return; D.Luz(1195, 948, 95, C(255, 226, 150), .8 * D.Lim(u * 8) * D.Lim((1.7 - u) * 1.2), 34);
            double k = D.Lim(u / 1.9), v = 1 - Math.Pow(1 - k, 2.2), a = 470 + 396 * v, y = 985, pr = 396 * v;
            for (int j = 0; j < 40; j++)
            {
                double t0 = j < 28 ? 1.9 * (1 - Math.Pow(1 - j / 28.0, 1 / 2.2)) : 1.9 + .09 * (j - 28), w = u - t0; if (w <= 0 || w > 1.5) continue;
                double t = w / 1.5, a0 = 470 + 396 * (1 - Math.Pow(1 - D.Lim(t0 / 1.9), 2.2)) + 19, X = a0 - 26 * t, Y = y - 48 - 6 * Math.Pow(t, .6) + 3 * Math.Sin(j * 2.3);
                D.Sp(I.humo0 + j % 2, X, Y, new() { h = 13 + 17 * t, al = .95 * D.Lim(w * 9) * D.Lim((1 - t) * 1.6) * AlTren(X, u), giro = j + t });
            }
            for (int i = 0; i < 4; i++)
            {
                int n = PASA[i]; double d = PASA_D[i], h = PASA_H[i], X = a - d, A = AlTren(X, u); if (A <= 0) continue;
                var (fw, fh) = D.Mide(n); double w = h * fw / fh, Y = y - Math.Abs(Math.Sin(pr * .12 + d)) * 1.1; RocolaOsF6Punto[] P = D.Puntos(n); D.Sp(n, X, Y, new() { h = h, ay = .935, al = A });
                for (int j = 0; j < P.Length && j < (n == I.loco ? 3 : 2); j++) D.Sp(I.rueda, X + (P[j][0] - .5) * w, y - 6, new() { h = h * .30, giro = pr / 6.5, al = A });
            }
        }
        // un papalote con su cola de monitos y su hilo hasta (c,d)
        private static void Papalote(int n, double a, double b, double h, double c, double d, int i)
        {
            double x = D.t, X = a + 16 * Math.Sin(x * .5 + i) + 22 * D.viento * D.Racha(a), Y = b + 10 * Math.Sin(x * .77 + i * 2), g = .16 * Math.Sin(x * .62 + i) + .12 * (i != 0 ? 1 : -1), al = D.Z(X, Y, 30); if (al < .02) return;
            double px = X - Math.Sin(g) * -h * .10, py = Y + h * .08, dx = c - px, dy = d - py, l = Math.Sqrt(dx * dx + dy * dy);
            D.Sp(I.hilo, px, py, new() { h = l, ay = 0, sx = 1.4 / (l * .06), giro = -Math.Atan2(dx, dy), al = .38 * al });
            double qx = X - Math.Sin(g) * h * .45, qy = Y + Math.Cos(g) * h * .45;
            for (int k = 0; k < 6; k++) { double w = .55 * Math.Sin(x * 2.6 - k * .75 + i) * (.4 + k * .12) + .25 * (i != 0 ? -1 : 1); qx += Math.Sin(w) * h * .135; qy += Math.Cos(w) * h * .135; D.Sp(I.monito, qx, qy, new() { h = h * .125, giro = -w, al = al }); }
            D.Sp(n, X, Y, new() { h = h, giro = g, al = al });
        }
        // la fila de juguetes: en el escaparate todo va atras y un poco mas fuerte
        private static void Pone(int n, double x, double alto, O o)
        {
            if (D.modo == D.atraccion) { if (double.IsNaN(o.al)) o.al = 1.25; o.lejos = true; }
            D.Pon(n, x, alto, o);
        }
        private static double B(int i, double x) { return D.suena ? D.b[i] : .25 + .12 * Math.Sin(x * 1.3 + i); }
        private void Juguetes(double ch)
        {
            bool at = D.modo == D.atraccion, no = D.modo == D.normal; double e = D.e, x = D.t; if (!no) D.pie = (at ? 34 : 20) / ch;
            if (at) D.Suelo(I.tapete, new() { n = 2, baja = 6, sobra = 4 });
            double y = D.y0 + 2 - D.pie * (no ? .3 : e);
            if (!no) Pone(I.castillo, 1052 + (at ? 40 * D.Sv(D.lis) : 0), at ? 160 : 172, new() { lejos = true, al = 1.25 });
            Pone(I.oso, 84, 150, new() { pared = true, giro = .03 * Math.Sin(x * 1.4) + (D.suena ? .05 * (B(1, x) - .4) : 0) });
            Pone(I.cubosabc, 196, 82, new() { pared = true });
            Pone(I.robot, 1206, 152, new() { pared = true, giro = .035 * Math.Sin(x * 2.1) * (D.suena ? 1 + B(3, x) : .6) }); D.Foco(.5, .07, 20, C(255, 90, 70), .8 * (.5 + B(5, x)), D.foco);
            Pone(I.balero, 466, 104, new() { pared = true, giro = .05 * Math.Sin(x * 1.1) });
            if (no) Pone(I.caja, 604, 102, new() { pared = true });
            Pone(Trompo(x * (5 + 8 * B(4, x))), 712, 70, new() { pared = true, giro = .12 * Math.Sin(x * 3.1) * (1.3 - B(4, x)) });
            Pone(I.canicas, 918, 28, new());
            if (no) Pone(I.pelota, 900, 60, new() { pared = true });
            D.Fila();
            if (no) return;
            // el caballito se mece sobre su balancin
            double g = .10 * Math.Sin(x * 2.2) * (D.suena ? .6 + 1.1 * B(2, x) : .7); D.Sombra(330, y, 130 * e, .5); D.Sp(I.caballito, 330 + g * 40 * e, y + 2, new() { h = 140 * e, ay = 1, giro = g });
            // la pelota rebota con el bajo y se aplasta al caer
            double p = D.Mez(Math.Abs(Math.Sin(x * 2.6)), Math.Pow(D.Lim(1 - D.golpe), .5), D.musica), al = Math.Sin(D.PI * D.Lim(D.suena ? p * .92 : .5)) * 0 + p, H1 = al * 46 * e, X = 820 + 20 * Math.Sin(x * .6); D.Sombra(X, y, 58 * e * (1 - .3 * al), .7 * (1 - .5 * al)); D.Sp(I.pelota, X, y - 29 * e * (.86 + .14 * al) - H1, new() { h = 58 * e, giro = x * .9, sy = .84 + .16 * D.Lim(al * 4) });
            // el tren: locomotora y tres vagones; las ruedas giran lo que avanza
            var (a, pr) = DondeTren(); double yt = D.y0 - (at ? 9 : 14), um = D.Hace(D.moneda);
            for (int i = 0; i < 4; i++)
            {
                int n = TREN[i]; double d = TREN_D[i], h = TREN_H[i], c = D.Mod(a - d * e * .98, L), Xt = c > L - 120 ? c - L : c; if (Xt < -110 || Xt > D.W + 110) continue;
                double hh = h * .98 * e; var (fw, fh) = D.Mide(n); double w = hh * fw / fh, brinca = Math.Abs(Math.Sin(pr * .09 + i * 1.3)) * 1.2 + (um < 1.6 ? 3 * Math.Abs(Math.Sin(um * 14 + i)) * (1 - um / 1.6) : 0), Y = yt - brinca; RocolaOsF6Punto[] P = D.Puntos(n); D.Sombra(Xt, yt + 1, w * .95, .6);
                D.Sp(n, Xt, Y, new() { h = hh, ay = .935 }); for (int j = 0; j < P.Length && j < (n == I.loco ? 3 : 2); j++) D.Sp(I.rueda, Xt + (P[j][0] - .5) * w, yt - 13.5 * e, new() { h = 29 * e, giro = pr / (14 * e) });
                if (n != I.loco) continue;
                double cx = Xt + (P[3][0] - .5) * w, cy = Y - (.935 - P[3][1]) * hh; bool cr = D.Hace(D.cambia) < 3.6; Humo(cx, cy, x, cr ? .9 : .42, cr ? 7 : 3, (cr ? 40 : 24) * e, cr ? .95 : .8); D.Luz(Xt + (P[4][0] - .5) * w, Y - (.935 - P[4][1]) * hh, 30 * e, C(255, 232, 170), .7 + .3 * D.golpe);
                if (um < 3.7)
                {   // silba: chorro de humo de algodon por la chimenea y dos vaporcitos a los lados
                    for (int j = 0; j < 18; j++) { double v = um - .085 * j; if (v <= 0 || v > 2.1) continue; double t = v / 2.1, z = D.Az(j + D.Veces(D.moneda) * 5); D.Sp(I.humo0 + j % 2, cx - (20 * t + 250 * Math.Pow(t, 1.5)) * e + (z - .5) * 30 * t, cy - (16 + (58 + 26 * z) * (1 - Math.Pow(1 - t, 2.2))) * e, new() { h = (24 + 50 * t) * e * (.8 + .4 * z), al = D.Lim(v * 9) * D.Lim((2.1 - v) * 1.3) * .95, giro = z * 6 + t }); }
                    for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 4; j++) { double v = um - .12 * j; if (v <= 0 || v > 1) continue; D.Sp(I.humo0 + j % 2, Xt + w * .30 + s * (24 + 90 * v) * e, yt - 10 * e - 16 * v, new() { h = (14 + 24 * v) * e, al = (1 - v) * .9 }); }
                    D.Luz(cx, cy - 20, 70 * e * D.Lim(um * 6), C(255, 226, 150), .6 * D.Lim(1.4 - um));
                }
            }
            // la caja sorpresa, delante de la via
            if (D.Hace(D.elige) >= 3 || !at) { D.Sombra(572, D.y0 + 1, 84 * e, .7); D.Sp(I.caja, 572, D.y0 + 3 - (at ? 0 : 18), new() { h = 112 * e, ay = 1 }); }
        }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.lista && b + h < 880) D.Tira(I.cuentas, a + 10, b + h - 1.5, w - 20, 25.6); double x = D.t; Gorra();
            if (t == D.boton)
            {
                if (a < 600)
                {   // una pelota que rebota en BUSCAR
                    double f = D.suena ? 1 - D.golpe * .8 : .5 + .5 * Math.Sin(x * 2.4), y = Math.Abs(Math.Sin(x * 3.1)); D.Sp(I.pelota, a + w - D.Hueco(96), b + h - 21 - 15 * y * (D.suena ? f : 1), new() { h = 27 * D.Cabe(28), giro = x * 1.6, sy = 1 - .18 * (1 - y) });
                }
                else D.Sp(Trompo(x * 9), a + w - D.Hueco(88), b + h - 8, new() { h = 38 * D.Cabe(28), ay = 1, giro = .13 * Math.Sin(x * 3.3) });
            }
            else if (t == D.lista)
            {   // un trenecito corre por encima de la lista
                double k = D.Mod(x * .05, 1), A = D.Sv(D.Lim(k * 9)) * D.Sv(D.Lim((1 - k) * 9));
                for (int i = 0; i < 3; i++)
                {
                    int n = LTREN[i]; double d = LTREN_D[i], q = LTREN_H[i], X = a + 40 + k * (w - 80) + d, v = A * D.EntreHojas((X - a) / w);
                    if (X > a + 16 && v > 0) { var (fw, fh) = D.Mide(n); RocolaOsF6Punto[] P = D.Puntos(n); D.Sp(n, X, b - 19, new() { h = q, ay = .935, al = v }); for (int j = 0; j < P.Length && j < (n == I.loco ? 3 : 2); j++) D.Sp(I.rueda, X + (P[j][0] - .5) * q * fw / fh, b - 23, new() { h = q * .32, giro = k * (w - 80) / 5, al = v }); }
                }
            }
            else if (t == D.buscar) D.Sp(Trompo(x * 9), a + w - 90, b - 9, new() { h = 34, ay = 1, giro = .13 * Math.Sin(x * 3.3) });
            else if (t == D.panel) D.Sp(I.pelota, a + w - 70, b - 20 - 13 * Math.Abs(Math.Sin(x * 3)), new() { h = 26, giro = x * 1.6 });
            else if (t == D.barra && (D.sinF || D.ocupada && D.modo == D.normal))
            {
                double u = D.Hace(D.moneda); if (!D.ocupada) PasaTren(u);
                else if (u < 1.7) { D.Luz(1195, 948, 95, C(255, 226, 150), .8 * D.Lim(u * 8) * D.Lim((1.7 - u) * 1.2), 34); D.Estalla(SALTAN, 1196, b + 26, u, new() { n = 16, v = 300, g = 430, abre = 176, dur = 1.6, tam = (14, 22), sem = D.Veces(D.moneda) * 5 }); }   // (sin lugar para el tren)
                if (D.sinF) Brincan(916, 931, 197, D.Hace(D.elige));
            }
            else if (t == D.cubo && D.qui > .02) { double k = D.Lim(D.qui * 1.4); D.Sp(Trompo(x * 9), a + w * .84, b - 15 - 60 * (1 - D.Sv(k)), new() { h = 58, ay = 1, giro = .12 * Math.Sin(x * 3.3), al = k }); D.Sp(I.cubosabc, a + w * .13, b - 14 - 70 * (1 - D.Sv(k)), new() { h = 54, ay = 1, al = k }); }
        }

        private static double Alza(double X, double w) { double u = Math.Abs(X - D.W / 2) / (D.W / 2), k = (u * D.W / 2) / w; return -30 + 184 * (.052 + .515 * (1 - Math.Pow(2 * k - 1, 2))); }
        internal override void Arriba()
        {
            double e = D.modo == D.atraccion ? 1 : .80, w = D.W / 2 + 6, s = Math.Exp(-D.Hace(D.cambia) * 1.4), x = D.t; O A = new() { amp = 2.6 + 11 * s, n = 14 };
            for (int k = 0; k < 2; k++) D.Ondea(I.rama, k == 1 ? D.W - w : 0, -30, w, A with { fase = k * 2, voltea = k == 1 });
            // rehiletes que giran con el aire y mas rapido con la musica
            for (int q = 0; q < 3; q++)
            {
                double X = q == 0 ? D.W / 2 : (q == 1 ? 206 : D.W - 206), h = REHX_H[q], Y = X == D.W / 2 ? 18 : Alza(X, w) + 4;
                D.Sp(I.rehilete, X, Y, new() { h = h * e, giro = x * (1.1 + .3 * q) * (q == 1 ? -1 : 1) + (D.suena ? .5 * Math.Sin(x * .8 + q) : 0) + 8 * (1 - Math.Exp(-Math.Min(9, D.Hace(D.cambia)) * .9)) });
            }
            // cubos de madera con letras que dicen DIA DEL NINO: cada uno brinca con su banda
            for (int i = 0; i < LET.Length; i++)
            {
                if (LET[i] < 0 || D.lis >= 1) continue; double X = D.W / 2 + (i - 5.5) * (e == 1 ? 66 : 58), Y = Alza(X, w) + (i == 5 || i == 6 ? 10 : 0);
                D.Cuelga(LET[i], X, Y, 8 + (e == 1 ? 30 : 18) * (i % 2) + (D.suena ? 16 * D.b[i % 8] * e : 3 * Math.Sin(x * 1.2 + i)), new() { h = 82 * e, al = 1 - D.Or(D.lis, 0), hilo = 0xf0dcb0, gr = 2, gira = 1.2, amp = .06 + .22 * s });
            }
            // los globos que se fueron al techo: rebotan contra el con el bajo
            for (int i = 0; i < 2; i++) D.Sp(I.globos, i == 1 ? D.W + 6 : -6, -16 + (D.suena ? -7 * D.b[i] : 3 * Math.Sin(x * .9 + i)), new() { h = 236 * e, ax = .0, ay = .02, voltea = i == 1, giro = .022 * D.Racha(i == 1 ? 1200 : 60) + .015 * Math.Sin(x * .8 + i) });
        }

        internal override void Vuela()
        {
            Gorra(); bool at = D.modo == D.atraccion; double y0 = D.y0, x = D.t;
            D.Sube(new() { s = BURBUJA, n = 13, tam = (18, 46), vel = 26, mece = 26, sem = 41, giro = .3, al = .95, fe = 40 });
            if (D.modo == D.normal) return;
            if (at) { double kp = 1 - .5 * D.Sv(D.Or(D.lis, 0)); Papalote(I.papalote1, 1196, 286, 108, 1168, y0 - 20 - 66 * kp, 1); Papalote(I.papalote2, 42, 330, 80, 104, y0 - 20 - 100 * kp, 0); }
            else Papalote(I.papalote2, 92, 330, 86, 98, y0 - 78, 0);
            // un avioncito de papel que cruza planeando
            double k = D.Mod(x / 11, 1), X = -60 + k * (D.W + 120), Y = (at ? 232 : 250) + 34 * Math.Sin(k * 9) - 26 * k; D.Sp(I.avion, X, Y, new() { h = 30, giro = .30 * Math.Cos(k * 9) - .12, al = D.lis > .5 ? 0 : Math.Max(.0, D.Z(X, Y, 26)) });
        }

        // en la lista «Lo mas pedido» toda la jugueteria se hace chica para no estorbar el quinto renglon
        internal override void Abajo()
        {
            double k = D.modo == D.atraccion ? 1 - .5 * D.Sv(D.Or(D.lis, 0)) : 1, e = D.e, p = D.pie; D.e = e * k; Juguetes(k); D.e = e; D.pie = p;
        }

        // el resorte brinca por delante de la portada con su estrella, avienta juguetes y se vuelve a guardar. En la pared sale por la pastilla de la cola
        internal override void Delante()
        {
            double u = D.Hace(D.elige); bool no = D.modo == D.normal; if (no) { if (!D.ocupada) PasaTren(D.Hace(D.moneda)); Brincan(916, 931, 197, u); }
            if (u >= 3 || D.portada == null) return; double e = D.e; bool at = D.modo == D.atraccion;
            if (no) { double sy0 = u < .1 ? .1 : (u < 2.2 ? 1 + .4 * Math.Exp(-u * 2.2) * Math.Cos(u * 13) : Math.Max(.05, 1 - (u - 2.2) / .4)); if (u < 2.6) D.Sp(I.resorte, 1055, 936, new() { h = 60, ay = 1, sy = sy0, giro = .2 * Math.Sin(u * 7) * Math.Exp(-u) }); return; }
            double X = 572, y = D.y0 + 3 - (at ? 0 : 18), sy = u < .12 ? .12 : (u < 2.45 ? 1 + .42 * Math.Exp(-(u - .12) * 2.1) * Math.Cos((u - .12) * 13) : Math.Max(.12, 1 - (u - 2.45) / .32)); bool ab = u > .06 && u < 2.8; double g = .16 * Math.Sin(u * 7) * Math.Exp(-u * .9);
            D.Sombra(X, D.y0 + 1, 84 * e, .7); D.Sp(ab ? I.cajaabierta : I.caja, X, y, new() { h = 112 * e, ay = 1 }); if (!ab) return; double h = (at ? 205 : 150) * e; D.Sp(I.resorte, X, y - 42 * e, new() { h = h, ay = .985, sy = sy, giro = g }); D.Sp(I.cajafrente, X, y, new() { h = 112 * e, ay = 1 });
            double Y = y - 42 * e - h * .74 * Math.Min(1.2, sy); D.Luz(X + g * h * .7, Y, 96 * e * D.Lim(u * 5), C(255, 224, 120), .7 * D.Lim(1.5 - u)); Saltan(X, Y + 20 * e, u - .12, 17, 430 * e + 50, 17, 30, 2.8, D.Veces(D.elige) * 9, 150, D.y0 - (at ? 3 : 20));
        }
        // el yoyo que cuelga de la esquina del disco elegido: sube y baja; al mover la eleccion se suelta hasta abajo y regresa
        internal override void Elegido(double a, double b, double m)
        {
            double k = m < 1.6 ? Math.Abs(Math.Sin(m * 3.93)) * (m < .8 ? 1 : .5) : .10 + .08 * Math.Sin(D.t * 1.7), l = 10 + 74 * k; D.Sp(I.hilo, a + 8, b + 2, new() { h = l, ay = 0, sx = 1.6 / (l * .06), al = .9 }); D.Sp(I.yoyo, a + 8, b + 2 + l + 14, new() { h = 36, giro = l * .13 }); D.Sp(I.monito, a + 9, b + 4, new() { h = 19, giro = -.2 });
        }
    }
}
