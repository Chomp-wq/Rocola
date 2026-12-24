// LAS FECHAS NUEVAS: CUMPLEANOS Y FECHAS PROPIAS (Pruebas/Fechas60/maqueta/f/cumple.js). La moneda: alguien sopla, se apagan las velas del pastel, se prenden otra
// vez una por una y truena el confeti. Elegir: se inflan globos en la orilla de la portada, truenan y sueltan caramelos. Cambia la cancion: se sueltan los globos y
// se inflan otros. La musica: cada globo y cada letra rebota con su banda.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_cumple : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "cumple"; } }
        internal F6Fecha_cumple()
        {
            nombre = "Cumpleaños y fechas propias"; dias = "Los días que el dueño escoja"; pie = 16; aurora = new[] { C(255, 84, 128), C(255, 200, 70), C(70, 190, 255), C(150, 100, 255) };
            // LO QUE YA EXISTE: betun que se junta encima y escurre de barras, botones y portadas; flores de crema con cereza en las esquinas; la cancion la avanza un
            // pastelito con su velita
            arriba = new RocolaOsF6Viste { img = I.glaseado, alto = 40, sube = .52, en = En(barra: .86, buscar: .51, panel: .47, lista: .75, boton: .50, tarjeta: .46, pastilla: .34, marco: .60, casilla: .31, cubo: 1.0, letras: .38) };
            abajo = new RocolaOsF6Viste { img = I.goteo, alto = 30, sube = .12, en = En(buscar: .46, letras: .46, lista: .75, panel: .52, cubo: 1.05, boton: .36) };
            esquina = new RocolaOsF6Viste { img = I.roseta, tam = 40, al = 1, ax = .30, ay = .42, en = En(lista: .80, panel: .66, buscar: .60) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.15, dy = .60, giro = .12 };
            onda = new uint[] { 0xff5a8c, 0xffc93c, 0x46bdff };
            cabeza = new RocolaOsF6Cabeza { img = I.pastelito, alto = 38, dy = -6, luz = C(255, 206, 120) };
        }
        // el betun de la barra es mas delgado en «ahora suena»
        internal override void Ajusta() { arriba.en[D.barra] = D.modo == D.extendido ? .56 : .86; }

        private static readonly int[] GL = { I.globor, I.globoa, I.globoc, I.globom, I.globoo };
        private static readonly int[] PA = { I.LF, I.LE, I.LL, I.LI, I.LC, I.LI, I.LD, I.LA, I.LD, I.LE, I.LS };
        private static readonly int[] CONFETI = { I.dr0, I.da0, I.dc0 }, CARAMELOS = { I.dulcer, I.dulcec, I.dulcea };
        private static readonly double[] ANCHOS = new double[11], LADOS = { .965, .03, .90, .60 }, PARED = { 14, 222, 430, 638, 846, 1054, 1266 };
        // los dos racimos de globos: [x, alto, globo] de cada uno
        private static readonly double[] RX = { 58, 1214 };
        private static readonly double[][] RQ =
        {
            new double[] { -28, -116, 68, 0 }, new double[] { 30, -122, 70, 2 }, new double[] { -40, -72, 60, 3 }, new double[] { 38, -76, 60, 1 }, new double[] { 0, -90, 78, 4 },
            new double[] { 28, -116, 70, 1 }, new double[] { -30, -122, 68, 0 }, new double[] { 40, -74, 60, 2 }, new double[] { -38, -78, 60, 4 }, new double[] { 0, -90, 78, 3 },
        };
        // los globos de la portada: [x, cuando, alto, cuando truena]
        private static readonly double[][] B_GRANDE = { new double[] { -.42, .0, 1, .72 }, new double[] { -.19, .16, .82, 1.06 } };

        // cuanto arde la vela i si hace u segundos que cayo la moneda: soplan, se apagan de izquierda a derecha y se prenden de nuevo
        private static double Arde(double u, int i)
        {
            if (u > 4) return 1; double a = .16 + i * .07, p = 1.25 + i * .17; if (u < a) return 1; if (u < a + .18) return 1 - (u - a) / .18; if (u < p) return 0; double q = (u - p) / .5; return q < 1 ? 1.45 * D.Sv(q / .5) - .45 * D.Sv((q - .5) / .5) : 1;
        }
        // un globo que se infla: 0 a 1 con un rebote al final
        private static double Infla(double t) { return t <= 0 ? 0 : (t > 1.3 ? 1 : 1 - Math.Exp(-t * 4.2) * Math.Cos(t * 8.5)); }
        // el soplido: 0 a 1 mientras alguien sopla las velas
        private static double Soplo(double u) { return u < 1.1 ? Math.Sin(D.PI * Math.Min(1, u / 1.1)) : 0; }

        // lo que brinca: sale de (a,b), cae, bota en el piso F y se queda un momento. tam es el lado (cada cosa guarda su forma); zq: como se apaga al llegar a un texto
        private const int Z_TEXTOS = 0, Z_NADA = 1, Z_PORTADA = 2;
        private struct Bota
        {
            internal double dur, n, k, g, v, t0, t1, abre, sem; internal int cuadros, zq; internal bool plano;
        }
        private static void Brinca(int[] s, double a, double b, double F, double u, in Bota o)
        {
            double d = o.dur; if (u < 0 || u >= d) return; int n = (int)D.Round(o.n * Math.Min(1, D.cuota + .2)); double k = D.Or(o.k, 1), g = o.g * k;
            for (int i = 0; i < n; i++)
            {
                double q = o.sem + i * 4.13; int c = s[i % s.Length]; var (fw, fh) = D.Mide(c); double an = (-90 + (D.Az(q) - .5) * o.abre) * D.PI / 180, v = o.v * k * (.45 + .55 * D.Az(q + 1)), h = (o.t0 + (o.t1 - o.t0) * D.Az(q + 2)) * k * Math.Sqrt(fh / fw), f = F - h * .35 - (i % 4) * 2 * k;
                double vy = Math.Sin(an) * v, t = u, Y0 = b, X = a + Math.Cos(an) * v * Math.Min(u, 1.5) * (1 - .16 * Math.Min(u, 1.5)), Y = f; bool en = true;
                for (int r = 0; r < 3; r++) { double w = Math.Sqrt(Math.Max(0, vy * vy + 2 * g * (f - Y0))), t1 = (w - vy) / g; if (t < t1) { Y = Y0 + vy * t + .5 * g * t * t; en = false; break; } t -= t1; vy = -w * .42; Y0 = f; }
                double z = o.zq == Z_NADA ? 1 : (o.zq == Z_PORTADA ? D.Sv(Math.Sqrt(Math.Pow(Math.Max(0, 606 - X), 2) + Math.Pow(Math.Max(Math.Max(0, 300 - Y), Y - 734), 2)) / 40 + (X < 606 || Y < 300 || Y > 734 ? .35 : 0)) : D.Z(X, Y, 14));
                O op = new() { h = h, al = D.Lim((d - u) / (d * .25)) * D.Lim(u * 14) * z, giro = (en && o.plano ? 0 : Math.Min(u, 1.3) * 7 * (D.Az(q + 4) - .5) + q) };
                if (o.cuadros != 0) D.Vuelta(c, o.cuadros, (en ? 0 : u * (1 + D.Az(q + 3))) + D.Az(q), X, Y, op); else D.Sp(c, X, Y, op);
            }
        }

        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .84, w = D.W / 2 + .5, uc = D.Hace(D.cambia), so = Soplo(D.Hace(D.moneda)), sac = Math.Exp(-uc * 1.7) + .9 * so, Y0 = at ? -20 : -34; O A = new() { amp = 2 + 8 * sac, n = 14 };
            // las letras de globo: cuelgan de su hilo y cada una rebota con su banda
            double T = 0; for (int i = 0; i < PA.Length; i++) { var (fw, fh) = D.Mide(PA[i]); ANCHOS[i] = fw / fh * 90 * e + 1; T += ANCHOS[i]; }
            double X = D.W / 2 - T / 2;
            for (int i = 0; i < PA.Length; i++)
            {
                int s = D.suena ? 1 : 0; double b = D.b[i % 8], xx = X + ANCHOS[i] / 2, ol = D.Ola(D.Hace(D.moneda) - 1.5, i / 10.0, .8, .12); X += ANCHOS[i];
                D.Cuelga(PA[i], xx, 40 * e, at ? (78 + 14 * Math.Sin(D.PI * i / 10)) : (118 + 20 * Math.Sin(D.PI * i / 10)), new() { h = (90 + 8 * s * b + 12 * ol) * e, hilo = 0xfff0d8, gr = 1.1, ay = .02, amp = .05 + .10 * sac, gira = 1.1, vel = 1.4, fase = i * .35, giro = -.30 * so * Math.Sin(D.Hace(D.moneda) * 9 - i * .5) });
                if (ol > .05) D.Luz(xx, (at ? 168 : 176) * (at ? 1 : .92), 56 * e * ol, C(255, 236, 180), .75 * ol);
            }
            for (int k = 0; k < 2; k++) D.Ondea(I.arco, k == 1 ? D.W - w : 0, Y0, w, A with { fase = k * 2, voltea = k == 1 });
        }

        // la vuelta de los globos sueltos se cuenta con la raya quieta de la pantalla (D.Raya); la de verdad (y0) solo estira el recorrido, para que no salten
        internal override void Vuela()
        {
            int n = D.modo == D.atraccion ? 4 : (D.modo == D.extendido ? 3 : 2);   // globos sueltos que suben con su hilo por las orillas
            for (int i = 0; i < n; i++)
            {
                double v = 20 * (.8 + .5 * D.Az(i + 3)), H1 = D.Raya + 190, q = D.Mod(D.Az(i * 3.1 + 1) * H1 + D.t * v, H1), b = D.y0 + 110 - q * (D.y0 + 190) / H1, lado = LADOS[i], a = lado * D.W + 16 * Math.Sin(D.t * .6 + i * 2) + 30 * D.viento * D.Racha(i * 200), al = D.Z(a, b, 80); if (al < .02) continue; double g = .10 * Math.Sin(D.t * .8 + i);
                D.Sp(I.hilo, a - g * 30, b + 30, new() { h = 62, ay = 0, al = al * .8, giro = g * 1.4 }); D.Sp(GL[(i * 2 + 1) % 4], a, b, new() { h = 74, al = al, giro = g });
            }
            double uc = D.Hace(D.cambia); D.Cae(new() { s = CONFETI, cuadros = 6, n = 12, tam = (8, 13), vel = 34, gira = .5, sem = 5, plano = 1 });
            // al cambiar la cancion se sueltan muchos globos y suben hasta perderse (detras de los textos casi no se ven)
            if (uc < 4.6)
            {
                int N = D.modo == D.atraccion ? 13 : (D.modo == D.extendido ? 11 : 10); bool t9 = D.modo == D.normal;
                for (int i = 0; i < N; i++)
                {
                    double s = i * 3.7 + D.Veces(D.cambia) * 17, t = uc - .9 * D.Az(s); if (t < 0) continue;
                    double X = t9 ? PARED[(i * 3 + D.Veces(D.cambia)) % 7] + 4 * Math.Sin(t * 2.2 + i * 2) : (i + .5 + .5 * (D.Az(s + 1) - .5)) / N * D.W + 16 * Math.Sin(t * 2.2 + i * 2), Y = D.y0 + 30 - (t9 ? 170 : 250) * t - (t9 ? 60 : 70) * t * t, al = (t9 ? 1.8 : Math.Max(D.Z(X, Y, 40), .22)) * D.Lim((D.y0 - Y) / 20 + .2) * D.Lim((4.6 - uc) / .6), H1 = t9 ? 46 : 60 + 22 * D.Az(s + 2), g = .12 * Math.Sin(t * 2.6 + i); if (Y < -60) continue;
                    D.Sp(I.hilo, X - g * 24, Y + H1 * .44, new() { h = H1 * .8, ay = 0, al = al * .8 * D.Lim((D.y0 - 6 - Y - H1 * 1.24) / 20), giro = g * 1.4 }); D.Sp(GL[i % 5], X, Y, new() { h = H1, al = al, giro = g });
                }
            }
        }

        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .66 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private static double Sal(int i) { return 1 + .05 * (D.suena ? 1 : 0) * D.b[i] * Math.Sin(D.t * 9 + i); }
        private void Piso()
        {
            bool at = D.modo == D.atraccion; double e = D.e, y0 = D.y0, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), yb = y0 + 2 - D.pie * e; int s = D.suena ? 1 : 0; double[] b = D.b;
            if (D.modo != D.normal)
            {   // dos racimos de globos amarrados a un regalo: rebotan con sus bandas
                for (int k = 0; k < 2; k++) for (int i = 0; i < 5; i++)
                {
                    double r0 = RX[k]; double[] q = RQ[k * 5 + i]; int j = (i + k * 3) % 8; int g3 = (int)q[3];
                    double bo = s * b[j] * 12 + 3 * Math.Sin(D.t * 1.5 + i * 1.7 + k), v9 = uc - .9 - i * .16 - k * .1, f = v9 > 0 ? Infla(v9) : 0, sw = 14 * (.5 * D.Racha(r0) + .5 * Math.Sin(D.t * .9 + i)) * (.5 + .5 * D.ca) + 24 * Soplo(um - .15 * k), X = r0 + (q[0] + sw) * e, Y = yb + (q[1] - bo - 14) * e, H0 = q[2] * e, H1 = H0 * f, x1 = r0, y1 = yb - 44 * e, x0 = X, y9 = Y + H1 * .46, L = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y9) * (y1 - y9));
                    if (uc < 3)
                    {
                        double t = Math.Max(0, uc - i * .07 - k * .05), Yo = Y - 150 * t - 190 * t * t, Xo = X + 9 * Math.Sin(t * 2.4 + i), al = D.Lim((3 - uc) * 2);
                        if (Yo > -90) { D.Sp(I.hilo, Xo, Yo + H0 * .44, new() { h = H0 * .9, ay = 0, al = al * .8, giro = .1 * Math.Sin(t * 3 + i) }); D.Sp(GL[g3], Xo, Yo, new() { h = H0, al = al, giro = .02 * sw + .06 * (q[0] / 30) }); }
                    }
                    if (f > .02) { D.Sp(I.hilo, x0, y9, new() { h = L, ay = 0, sx = .6 * 70 / Math.Max(L, 20), giro = Math.Atan2(x0 - x1, y1 - y9), al = .8 }); D.Sp(GL[g3], X, Y, new() { h = H1, giro = .02 * sw + .06 * (q[0] / 30), sx = 1 + .05 * s * b[j], sy = 1 - .04 * s * b[j] }); }
                }
            }
            D.Pon(I.regalob, 58, 76); D.Pon(I.chicles, 146, 146, new() { pared = true }); D.Pon(I.regaloa, 216, 74); D.Pon(I.regaloc, 268, 56, new() { pared = true }); D.Pon(I.nieves, 376, 176, new() { pared = true });
            D.Pon(I.palomitas, 486, 92, new() { pared = true, sy = Sal(2) }); D.Pon(I.pastel, 640, 198, new() { pared = true }); D.Pon(I.copa, 776, 100, new() { pared = true }); D.Pon(I.regalob, 854, 96); D.Pon(I.regaloa, 914, 66);
            D.Pon(I.algodon, 1010, 152, new() { pared = true, giro = .012 * Math.Sin(D.t * 1.3) }); D.Pon(I.regaloc, 1106, 62); D.Pon(I.regaloa, 1214, 74);
            D.Fila();
            D.Suelo(I.crema, new() { n = 3, sobra = 2, baja = 4 });
            // las velas del pastel
            if (D.modo != D.normal)
            {
                RocolaOsF6Punto[] p = D.Puntos(I.pastel); double h = 198 * e, w = h * 2.95 / 4.15, by = y0 + 2 - D.pie * e, so = um < .7 ? Math.Sin(D.PI * um / .7) : 0;
                for (int i = 0; i < p.Length; i++)
                {
                    RocolaOsF6Punto q = p[i]; double X = 640 + (q[0] - .5) * w, Y = by - (1 - q[1]) * h, k = Arde(um, i), te = .9 + .12 * Math.Sin(D.t * 9 + i * 3) + .10 * s * b[i + 1];
                    if (k > .02) { D.Luz(X, Y - 9 * e, 26 * e * Math.Min(1.3, k), C(255, 190, 90), .62 * Math.Min(1, k) * te); D.Sp(I.flama, X, Y + 1, new() { h = 27 * e * k * te, ay = .94, crudo = true, giro = .10 * Math.Sin(D.t * 3 + i) + .9 * so + .10 * D.Racha(X) }); }
                    // el humito al apagarse
                    double t = um - .30 - i * .07; if (t > 0 && t < 1.5) for (int j = 0; j < 3; j++) { double v = t - j * .16; if (v > 0 && v < 1.1) D.Sp(I.humo, X + (14 * v + 5 * Math.Sin(v * 7 + i)) * e, Y - 46 * v * e, new() { h = (9 + 24 * v) * e, al = .55 * (1 - v / 1.1) }); }
                    // la chispa al prender
                    double c = um - 1.25 - i * .17; if (c > 0 && c < .45) D.Luz(X, Y - 9 * e, 36 * e * Math.Sin(D.PI * c / .45), C(255, 232, 170), .75);
                }
                // el soplido: rayas de aire que cruzan de izquierda a derecha sobre el pastel
                if (um < 1.1) for (int j = 0; j < 7; j++) { double q = (um - j * .05) / .75; if (q <= 0 || q >= 1) continue; double k = Math.Sin(D.PI * q); D.Luz(640 + (-330 + 660 * q) * e + 30 * j - 90, by - (150 - 22 * j) * e + 8 * Math.Sin(q * 9 + j), 120 * e * k, C(226, 240, 255), .55 * k, 3.2 * e); }
                // y al prenderse otra vez truena el confeti
                Brinca(CONFETI, 640, by - h * .80, by + 8 * e, um - 1.45, new Bota { cuadros = 6, n = 66, v = 520, k = e, t0 = 13, t1 = 23, dur = 2.9, abre = 178, g = 1050, plano = true, sem = D.Veces(D.moneda) * 7 });
            }
        }

        // de cerca: una flor de crema con su velita al lado de cada boton; las velitas se apagan y se prenden con la moneda, y se agachan cuando se mueve la eleccion
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            double um = D.Hace(D.moneda), m = D.Hace(D.mueve);
            if (t == D.boton)
            {
                bool de = a > 600; double X = de ? a + w + 12 : a - 13; int i = de ? 4 : 0; double k = Arde(um, i), Y = b + h - 10; D.Sp(I.velita, X, Y, new() { h = 46, ay = .95 });
                RocolaOsF6Punto[] P = D.Puntos(I.velita); double py = P.Length > 0 ? P[0][1] : .1, y = Y - 46 * (.95 - py);
                if (k > .02) { D.Luz(X, y - 7, 20 * k, C(255, 190, 90), .6 * Math.Min(1, k)); D.Sp(I.flama, X, y + 1, new() { h = 19 * k * (.92 + .10 * Math.Sin(D.t * 9 + i)), ay = .94, crudo = true, giro = .08 * Math.Sin(D.t * 3 + i) + .7 * Math.Exp(-m * 3.5) * Math.Sin(m * 14) + (um < .5 ? .8 * Math.Sin(D.PI * um / .5) : 0) }); }
                D.Sp(I.roseta, X, Y + 1, new() { h = 23 });
            }
            if (t == D.barra && D.modo == D.normal && um < 1.6) D.Estalla(CONFETI, 1196, b + 26, um, new() { cuadros = 6, n = 34, v = 300, g = 430, tam = (8, 14), abre = 176, dur = 1.4, sem = D.Veces(D.moneda) * 7 });
        }

        // al pedir una cancion: un globo se infla en la orilla de la portada, truena y suelta estrellas
        internal override void Delante()
        {
            double u = D.Hace(D.elige); double[] P = D.portada; if (u > 3.2 || P == null) return;
            bool n = D.modo != D.atraccion, ex = D.modo == D.extendido; double S = P[2]; int v = D.Veces(D.elige); const double hb = 126;
            int cuantos = n ? 1 : 2;
            for (int j = 0; j < cuantos; j++)
            {
                double q0 = n ? 0 : B_GRANDE[j][0], q1 = n ? 0 : B_GRANDE[j][1], q2 = n ? (ex ? .74 : .62) * S : B_GRANDE[j][2], q3 = n ? .72 : B_GRANDE[j][3];
                double t0 = u - q1, X = P[0] + q0 * S, Y = n ? P[1] + S * .40 : P[1] - S / 2 - 4, H1 = n ? q2 : hb * q2, tr = q3 - q1, cy = Y - H1 * .56; int c = v + 1 + j * 2; if (t0 <= 0) continue;
                if (t0 < tr) { double k = D.Sv(t0 / .5) * (1 + .05 * Math.Sin(t0 * 26)) + (t0 > .5 ? .10 * (t0 - .5) / .22 : 0); D.Sp(GL[c % 4], X, Y, new() { h = H1 * Math.Max(.05, k), ay = .985, giro = .05 * Math.Sin(t0 * 18 + j) }); continue; }
                double t = t0 - tr; if (t < .28) { double k = t / .28; D.Luz(X, cy, H1 * (.5 + .5 * k), C(255, 240, 200), 1 - k); }
                if (t < .55) for (int i = 0; i < 7; i++) { double an = D.PI * 2 * i / 7 + v + j, rr = H1 * (.25 + 1.5 * t); D.Sp(I.trozo, X + Math.Cos(an) * rr, cy + Math.Sin(an) * rr + 300 * t * t, new() { h = 20, giro = an + t * 9, al = 1 - t / .55 }); }
                Brinca(CARAMELOS, X, cy, n ? P[1] + S / 2 + 6 : D.y0 - 10, t, new Bota { n = j != 0 ? 9 : 13, v = n ? 250 : 330, t0 = n ? 16 : 28, t1 = n ? 24 : 42, dur = n ? 1.6 : 2.6, abre = ex ? 60 : 130, g = n ? 520 : 980, plano = true, sem = v * 13 + j * 77, zq = n ? Z_NADA : Z_PORTADA });
            }
        }
        // en la esquina del disco elegido: el mono dorado con sus rizos, el disco es un regalo
        internal override void Elegido(double a, double b, double m) { D.Sp(I.monoesq, a + 14, b + 8, new() { h = 92, ay = .30, giro = -.10 + .03 * Math.Sin(D.t * 1.7) + .40 * Math.Exp(-m * 2.2) * Math.Sin(m * 11) }); }
    }
}
