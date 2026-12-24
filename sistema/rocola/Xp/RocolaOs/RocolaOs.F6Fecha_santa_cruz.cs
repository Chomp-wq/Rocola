// LAS FECHAS NUEVAS: LA SANTA CRUZ (Pruebas/Fechas60/maqueta/f/santa_cruz.js), el dia de los albaniles: la obra de fiesta. La moneda: suben los cohetes de vara y
// truenan en flor. Elegir: florecen la cruz y la orilla de la portada. Cambia la cancion: una ola acomoda la hilada de ladrillos, la garrucha sube su cubeta y la
// revolvedora da vueltas. La musica: cada foco de obra es una parte de la cancion.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_santa_cruz : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "santa_cruz"; } }
        internal F6Fecha_santa_cruz()
        {
            // pie: en la maqueta es «get pie()» del objeto de hasta afuera y se queda con lo que valia al cargar (atraccion): siempre 27
            pie = 27; nombre = "Santa Cruz"; dias = "3 de mayo"; aurora = new[] { C(234, 40, 140), C(255, 200, 60), C(40, 166, 240), C(255, 132, 44) };
            arriba = new RocolaOsF6Viste { img = I.hilada, alto = 29, sube = .55, en = En(barra: .90, buscar: .54, panel: .52, lista: .80, boton: .58, tarjeta: .48, pastilla: .42, marco: .72, casilla: .44, cubo: .92, letras: .50) };
            abajo = new RocolaOsF6Viste { img = I.crepe, alto = 44, sube = .05, en = En(buscar: .44, letras: .38, boton: .40, lista: .56, panel: .46, cubo: .74) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 62, ax = .253, ay = .253, cuales = CUALES, en = En(lista: 1, panel: .80, buscar: .66, tarjeta: .50, letras: .54, cubo: 1.1) };
            gorro = new RocolaOsF6Gorro { img = I.casco, alto = .80, dy = .52, giro = .10 };
            onda = new uint[] { 0xf02a8c, 0xffd03a, 0x2ea8ee };
            cabeza = new RocolaOsF6Cabeza { img = I.carretilla, alto = 37, dy = -10, luz = C(255, 214, 130) };
        }
        // en la maqueta cambian con la pantalla: get sube() y get barra()
        internal override void Ajusta()
        {
            arriba.sube = D.modo == D.buscador ? .34 : .55; arriba.en[D.barra] = D.modo == D.buscador ? .72 : .90;
        }
        private static readonly int[] CUALES = { 0, 1 }, PETALOS = { I.pe00, I.pe10, I.pe20 };
        private static readonly uint[] CHISPA = { C(255, 214, 120), C(255, 190, 220) };
        private static readonly double[] FOCO_X = { 92, 208, 432, 548 }, FOCO_L = { 66, 88, 88, 62 };
        private static readonly int[] PARED = { I.cruz, I.tabiques, I.revol0, I.cohetes, I.carretilla, I.radio, I.monton };
        private static readonly double[] PASILLOS = { 14, 222, 430, 638, 846, 1054, 1266 };
        private static readonly int[] CRUZ_F = { 4, 1, 2, 3, 1, 4, 0, 2 }; private static readonly double[] CRUZ_H = { 34, 34, 40, 24, 32, 32, 46, 36 };

        private static double VA(double q, double d, double n) { double u = q; if (!(u >= 0 && u < d)) return 0; u /= d; return n * 2 * Math.PI * (u * u * (3 - 2 * u)); }
        private static double Pop(double u, double d = .55) { if (u <= 0) return 0; u /= d; return u >= 1 ? 1 : 1 + 2.4 * Math.Pow(u - 1, 3) + 1.4 * Math.Pow(u - 1, 2); }
        // la ola que levanta ladrillos: k de 0 a 1, u segundos desde que empezo; devuelve cuanto va brincando (0 a 1)
        private static double Brinco(double u, double k) { double v = (u - .15 - k * 1.5) / .5; return v > 0 && v < 1 ? Math.Sin(Math.PI * v) : 0; }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            double um = D.Hace(D.moneda), uc = D.Hace(D.cambia), A = t == D.barra ? 0 : a, W = t == D.barra ? D.W : w, H = t == D.barra || t == D.cubo ? 23 : (t == D.buscar || t == D.panel || t == D.letras ? 13 : (t == D.lista ? 20 : 0));
            // al cambiar la cancion los ladrillos brincan y se vuelven a acomodar, con su polvito
            if (H != 0 && uc < 2.3 && !(t == D.cubo && D.qui < .5))
            {
                bool q0 = t == D.barra && D.modo != D.extendido; int n = (int)Math.Max(6, D.Round(W / (H * 2.55))); double q = W / n;
                for (int i = 0; i < n; i++)
                {
                    double k = (i + .5) / n, j = Brinco(uc, k), x = A + (i + .5) * q; if (j > .01) D.Sp(I.ladrillo, x, q0 ? b + H * .18 : b - H * .12 - j * H * (t == D.letras ? .7 : 1.5), new() { h = H * 1.05, giro = (i % 2 != 0 ? 1 : -1) * (q0 ? .16 : .5) * j });
                    double v = uc - .65 - k * 1.5; if (v > 0 && v < .45 && i % 2 != 0 && !q0) D.Sp(I.polvo0 + (i >> 1) % 2, x, b - H * .3 - 8 * v, new() { h = H * (.9 + 2.4 * v), al = .75 * (1 - v / .45) });
                }
            }
            // con la moneda truena una florecita en cada punta
            if (t == D.barra && D.modo == D.normal && um < 1.8)
            {
                double v = um - .05, u = v / 1.2; if (u > 0 && u < 1) D.Sp(I.florluz, 1196, b + 28, new() { h = 150 * (1 - Math.Pow(1 - u, 3)), al = Math.Pow(1 - u, .8), suma = true, crudo = true, giro = u * .6 });
                D.Estalla(PETALOS, 1196, b + 26, um, new() { n = 26, v = 300, g = 430, abre = 176, dur = 1.5, tam = (12, 20), cuadros = 4 });
            }
            if (um < 1.5 && (t == D.buscar || t == D.lista || t == D.panel || t == D.boton || t == D.cubo || t == D.barra))
                for (int s = 0; s < 2; s++) { double v = um - .55 - s * .15, u = v / .9; if (u > 0 && u < 1) D.Sp(I.florluz, A + (s == 1 ? W - 8 : 8), b + 2, new() { h = (t == D.cubo ? 130 : (t == D.boton ? 48 : 66)) * (1 - Math.Pow(1 - u, 3)), al = Math.Pow(1 - u, .8), suma = true, crudo = true, giro = s + u * .5 }); }
        }

        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .84, W = D.W, w = 666, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), y0 = at ? 17 : 13, tr = um > .7 && um < 4 ? .22 * Math.Exp(-(um - .7) * 1.3) : 0; O A = new() { amp = 2.2 + 5 * (uc < 6 ? Math.Exp(-uc * 1.3) : 0), n = 14 };
            // los focos de obra: ocho, uno por cada parte de la cancion, colgados del andamio
            for (int i = 0; i < 4; i++)
            {
                double X = FOCO_X[i], l = FOCO_L[i];
                for (int s = 0; s < 2; s++)
                {
                    int j = s == 1 ? 7 - i : i; double b = D.suena ? D.b[j] : .30 + .25 * Math.Pow(Math.Sin(D.t * 1.3 - j * .8), 2), x = s == 1 ? W - X : X;
                    RocolaOsF6Amarre r = D.Cuelga(I.foco, x, at ? 22 : 16, at ? l : l * 2.1, new() { h = 74 * e, ay = .17, hilo = 0x454b5c, gr = 2.2, fase = j * 1.3, amp = .05 + .05 * b + tr, gira = 1.1 });
                    double k = x > D.lisDe && x < D.lisA ? 1 - D.lis : 1; D.Luz(r[0] - Math.Sin(r[2]) * 30 * e, r[1] + 38 * e, (15 + 23 * b) * e, C(255, 206, 120), (.30 + .95 * b) * k);
                }
            }
            // la plomada y la cuchara
            D.Cuelga(I.plomada, at ? 320 : 374, 20, at ? 100 : 200, new() { h = 72 * e, ay = .09, hilo = 0xf4f4f0, gr = 1.4, amp = .035 + tr, gira = 1 }); D.Cuelga(I.cuchara, at ? W - 320 : W - 374, 20, at ? 82 : 176, new() { h = 96 * e, ay = .03, hilo = 0xd9b77a, gr = 1.8, amp = .045 + tr, gira = 1 });
            // las guirnaldas de papel crepe
            for (int k = 0; k < 2; k++) D.Ondea(I.guia, k == 1 ? W - w + 13 : -13, y0 + 2, w, A with { fase = k * 2, voltea = k == 1 });
            for (int k = 0; k < 2; k++) D.Sp(I.andamio, k == 1 ? W - W / 4 : W / 4, -9, new() { w = W / 2 + 4, ay = 0, sy = at ? .88 : .76, voltea = k == 1 });
            for (int k = 0; k < 2; k++) D.Cuelga(k == 1 ? I.cascoam : I.cascoaz, k == 1 ? W - 44 : 44, 16, at ? 8 : 6, new() { h = 80 * e, ay = .09, hilo = 0, amp = .06 + tr, fase = k * 2, gira = 1.2 });
            // la garrucha: la soga corre, la rueda gira y la cubeta de flores sube y baja
            double rr = 25 * e, cx = W / 2 - rr, cy = 48 * e, sube = uc < 3.4 ? Math.Sin(Math.PI * D.Sv(uc / 3.4)) : 0, dl = 58 * sube * e + 2.5 * D.golpe, L = at ? 66 : 58 * e; D.Sp(I.roldana, cx, cy, new() { h = 60 * e, giro = dl / rr });
            D.Cuelga(I.flor1, cx - rr, cy, (at ? 1 : 2) * (30 * e + dl * .9), new() { h = 26 * e, ay = .5, hilo = 0xe6c484, gr = 2.6, amp = .05, fase = 1 }); D.Sp(I.garrucha, cx, 2, new() { h = 80 * e, ay = .10 });
            D.Cuelga(I.cubeta, W / 2, cy, (at ? 1 : 2) * Math.Max(4, L - dl), new() { h = 114 * e, ay = .02, hilo = 0xe6c484, gr = 3, amp = .035 + tr + .05 * sube, gira = 1.3 });
        }

        // el cohete de vara: sube con su cola de chispas y truena en flor
        private static void Cohete(double x0, double x, double y, double tam, double u, double sube = .72, double h = 96)
        {
            if (u < 0 || u > 2.9) return; double b = D.y0 - 60 * D.e;
            if (u < sube)
            {
                double kk = 1 - Math.Pow(1 - u / sube, 1.8), Xc = D.Mez(x0, x, kk), Yc = D.Mez(b, y, kk), g = Math.Atan2(x - x0, b - y);
                for (int j = 0; j < 6; j++) D.Luz(Xc - Math.Sin(g) * (j * 12 + h * .1) + 3 * Math.Sin(j * 2.3 + u * 31), Yc + j * 13 + h * .10, 19 - j * 2.2, C(255, 206, 120), 1 - .13 * j); D.Sp(I.cohete, Xc, Yc, new() { h = h, ay = .12, giro = g }); return;
            }
            double v = u - sube, k = 1 - Math.Exp(-v * 4.4), al = Math.Pow(D.Lim((2.1 - v) / 1.2), 1.2); if (v < .25) D.Luz(x, y, tam * .5, C(255, 240, 220), .85 * (1 - v / .25)); D.Sp(I.florluz, x, y + 10 * v * v, new() { h = tam * (.16 + .86 * k), al = al, suma = true, crudo = true, giro = x * .01 + .25 * v });
            if (v > .15) for (int i = 0; i < 10; i++) { double q = D.Az(i + x), g = i * .628 + x, R = tam * .42 * (.6 + .5 * q) * (1 - Math.Exp(-v * 3)), X = x + R * Math.Cos(g) + 14 * Math.Sin(v * 3 + i), Y = y + R * Math.Sin(g) * .8 + 46 * v * v + 22 * v; D.Vuelta(I.pe00 + (i % 3) * 4, 4, v * (1.1 + q) + q, X, Y, new() { h = 12 + 7 * q, al = al * D.Z(X, Y, 30), giro = v * 3 * (q - .5) + i }); }
        }
        internal override void Vuela()
        {
            double u = D.Hace(D.moneda); D.Cae(new() { s = PETALOS, cuadros = 4, n = 12, tam = (11, 19), vel = 24, gira = .3, plano = .4, sem = 9 }); D.Chispas(new() { n = 3, c = CHISPA, r = 20 });
            if (u < 4.5)
            {
                if (D.modo == D.atraccion) { Cohete(1224, 1196, 262, 182, u); Cohete(610, 606, 268, 150, u - .35, .8); Cohete(50, 46, 300, 170, u - .75); }
                else if (D.modo == D.extendido) { Cohete(1206, 1232, 606, 150, u, .5, 52); Cohete(60, 104, 380, 190, u - .3, .7, 58); Cohete(80, 300, 612, 130, u - .8, .6, 52); }
            }
        }
        // las flores que brotan por la orilla: (a,b,w,h) la portada; n flores de tamano tam
        private static void Florece(double a, double b, double w, double h, int n, double tam, double u, double dur = 4.6)
        {
            if (u < 0 || u > dur) return; double P = 2 * (w + h);
            for (int i = 0; i < n; i++)
            {
                double k = (i + .5) / n, s, X, Y;   // empieza abajo en medio y sube por los dos lados
                s = (k * P + w / 2 + h + w / 2) % P;
                if (s < w) { X = a + s; Y = b; } else if (s < w + h) { X = a + w; Y = b + s - w; } else if (s < 2 * w + h) { X = a + w - (s - w - h); Y = b + h; } else { X = a; Y = b + h - (s - 2 * w - h); }
                double v = u - Math.Min(k, 1 - k) * 1.7, q = Pop(v, .6) * D.Lim((dur - u - .25 * D.Az(i)) / .45), z = D.Az(i * 3.3); if (q <= .01) continue;
                D.Sp(I.flor0 + (i * 2 % 5), X + (z - .5) * 8, Y + (D.Az(i + 7) - .5) * 8, new() { h = tam * (.78 + .44 * z) * q * (1 + .06 * D.golpe), giro = (1 - q) * 2.2 + z * 6 + .06 * Math.Sin(D.t * 1.2 + i) });
            }
        }
        internal override void Delante()
        {
            double u = D.Hace(D.elige); if (u < 4.7) { if (D.modo == D.atraccion && D.cu != null) Florece(D.cu[0], D.cu[1], D.cu[2], D.cu[3], 22, 60, u); else if (D.modo == D.extendido) Florece(40, 781, 218, 218, 14, 40, u); }
        }

        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.Or(D.lis, 0)); if (q > 0) { D.e = e * (1 - .68 * q); D.pie = p * (1 + .1 * q) * e / D.e; }
            Obra(); D.e = e; D.pie = p;
        }
        private void Obra()
        {
            bool at = D.modo == D.atraccion; double W = D.W, e = D.e, y0 = D.y0, uc = D.Hace(D.cambia), ue = D.Hace(D.elige), um = D.Hace(D.moneda), p = y0 + 2 - D.pie * e;
            if (D.modo == D.normal)
            {
                double q = uc < 4.2 ? D.Lim(uc * 4) * D.Lim((4.2 - uc) / .6) : 0; for (int i = 0; i < PARED.Length; i++) D.Pon(PARED[i], 0, 1, new() { pared = true, al = 1 - q }); D.Fila();
                // con la cancion nueva caen ladrillos por los pasillos de la pared y se apilan sobre la barra
                if (q > 0) for (int i = 0; i < PASILLOS.Length; i++) for (int j = 0; j < 5; j++)
                {
                    double x = PASILLOS[i], v = uc - .12 - i * .09 - j * .24, z = D.Az(i * 7 + j); if (v <= 0) continue; double F = y0 - 1 - j * 11.4, Y = F - 760 * Math.Max(0, 1 - Math.Pow(v / .62, 2)), c = v > .62 ? 4 * Math.Sin(Math.Min(1, (v - .62) / .16) * Math.PI) : 0;
                    D.Sp(I.ladrillo, x + (z - .5) * 3, Y - c, new() { h = 14, ay = 1, al = D.Lim((4.2 - uc) / .6), giro = v < .62 ? (z - .5) * 5 * (1 - v / .62) : (z - .5) * .08 }); double w = v - .6; if (w > 0 && w < .4) D.Sp(I.polvo0 + j % 2, x, F - 3, new() { h = 14 + 34 * w, al = .8 * (1 - w / .4) });
                }
                return;
            }
            D.Pon(I.obra, 322, 142, new() { lejos = true, sombra = 0 }); D.Pon(I.monton, 58, 104, new() { sombra = 0 }); D.Pon(I.mesa, 1078, 78, new() { sombra = .9 }); D.Fila();
            foreach (var q in D.Puntos(I.obra)) { double h = 142 * e, w = h * 5.7 / 3; D.Luz(322 + (q[0] - .5) * w, p - 7 * e - (1 - q[1]) * h, 36 * e, C(255, 190, 96), .55 * D.Late(D.vela, q[0] * 9)); }
            D.Sp(I.tabiques, 182, p + 2, new() { h = 60 * e, ay = 1 });
            // la revolvedora: siempre da vueltas despacito; con la cancion nueva agarra vuelo
            double gi = D.t * .55 + (D.suena ? .10 * D.golpe : 0) + VA(uc, 3.2, 3.2) / 1.05, te = uc < 3.2 ? .9 * Math.Sin(D.t * 41) * Math.Sin(Math.PI * uc / 3.2) : 0; D.Sombra(808, p, 96 * e, .6); D.Vuelta(I.revol0, 6, gi, 808, p + 3 + te, new() { h = 112 * e, ay = 1 });
            // los costales y la grabadora, que brinca con el bajo
            D.Sombra(938, p, 100 * e, .6); D.Sp(I.costales, 938, p + 2, new() { h = 60 * e, ay = 1 }); double g = D.golpe; D.Sp(I.radio, 934, p - (50 + 3.2 * g) * e, new() { h = 54 * e * (1 + .03 * g), ay = 1, giro = .03 * Math.Sin(D.t * 7) * g });
            D.Sombra(1206, p, 60 * e, .6); D.Sp(I.cohetes, 1206, p + 3, new() { h = 138 * e, ay = 1, giro = um < .6 ? .02 * Math.Sin(D.t * 50) : 0 });
            // la cruz florida: sus flores respiran con el bajo; al pedir una cancion se cierran y vuelven a brotar una por una
            double H = (at ? 170 : 178) * e, wc = H * 2.5 / 3.3, X = 620; D.Sombra(X, p, 84 * e, .6); D.Sp(I.cruz, X, p + 3, new() { h = H, ay = 1 }); if (ue < 4) D.Luz(X, p - H * .62, H * .62, C(255, 214, 170), .5 * Math.Sin(Math.PI * D.Lim(ue / 3.6)));
            RocolaOsF6Punto[] P = D.Puntos(I.cruz);
            for (int i = 0; i < P.Length; i++) { RocolaOsF6Punto q = P[i]; double v = ue < 9 ? Math.Max(0, 1 - ue * 7) + Pop(ue - .18 - i * .14, .6) : 1; if (v > .02) D.Sp(I.flor0 + CRUZ_F[i % 8], X + (q[0] - .5) * wc, p + 3 - (1 - q[1]) * H, new() { h = CRUZ_H[i % 8] * e * v * (1 + .07 * g * (i % 2 != 0 ? 1 : .4)), giro = i * 1.3 + (1 - Math.Min(1, v)) * 2 + .05 * Math.Sin(D.t * .9 + i) }); }
            D.Sombra(500, p, 96 * e, .6); D.Sp(I.carretilla, 500, p + 3, new() { h = 62 * e, ay = 1 });
            D.Suelo(I.tierra, new() { n = 2, sobra = 4, alto = .78 });
            // la hilada de ladrillos de adelante, que se acomoda en ola
            if (at)
            {
                const int n = 17; double q = W / n;
                for (int i = 0; i < n; i++)
                {
                    double k = (i + .5) / n, j = Brinco(uc, k), z = D.Az(i * 5.1); D.Sp(I.ladrillo, (i + .5) * q, y0 - 10 - j * (46 + 16 * z), new() { h = q * .94 / .81 * 41.7 / 76, sy = .88, giro = (z - .5) * .05 + (i % 2 != 0 ? 1 : -1) * 1.0 * j, al = 1 });
                    double v = uc - .65 - k * 1.5; if (v > 0 && v < .6) D.Sp(I.polvo0 + (i % 2), (i + .5) * q, y0 - 14 - 14 * v, new() { h = 34 + 70 * v, al = .8 * (1 - v / .6) });
                }
            }
        }
        // la plomada que cuelga del marco: se mece al mover, y el marco florece al pedir
        internal override void Elegido(double a, double b, double m)
        {
            double u = D.Hace(D.elige), k = Math.Max(0, 1 - m / 2.2); Florece(a + 3, b + 3, 220, 204, 16, 36, u, 3.6); D.Sp(I.plomada, a + 12, b + 6, new() { h = 74, ay = .0, giro = .04 * Math.Sin(D.t * 1.6) + .75 * k * k * Math.Sin(m * 6.5) }); D.Sp(I.flor0, a + 12, b + 6, new() { h = 36, giro = .5 + 6.283 * (m < .8 ? D.Sv(m / .8) : 0) });
        }
    }
}
