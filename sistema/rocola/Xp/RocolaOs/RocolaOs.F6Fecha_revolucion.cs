// LAS FECHAS NUEVAS: LA REVOLUCION (Pruebas/Fechas60/maqueta/f/revolucion.js). La estacion del tren en 1910. La moneda: silba la locomotora y echa vapor. Elegir:
// vuelan los sombreros y caen. Cambia la cancion: el tren sale, cruza la pantalla y vuelve a parar en la estacion. La musica: la chimenea resopla con el bajo.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_revolucion : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "revolucion"; } }
        internal F6Fecha_revolucion()
        {
            nombre = "Revolución"; dias = "20 de noviembre"; pie = 17; aurora = new[] { C(214, 60, 44), C(244, 214, 150), C(58, 158, 104), C(240, 170, 70) };
            // las barras son la via del tren con sus topes, flecos de rebozo y esquinas de fierro
            arriba = new RocolaOsF6Viste { img = I.via, alto = 27, sube = .52, en = En(barra: .92, buscar: .47, panel: .43, lista: .80, boton: .58, tarjeta: .48, pastilla: .42, marco: .74, casilla: .46, cubo: .96, letras: .52) };
            abajo = new RocolaOsF6Viste { img = I.fleco, alto = 44, sube = .05, en = En(buscar: .44, letras: .54, boton: .42, lista: .58, panel: .50, cubo: .76) };
            esquina = new RocolaOsF6Viste { img = I.escuadra, tam = 44, ax = .045, ay = .045, al = .95, en = En(lista: .95, panel: .80, buscar: .62, tarjeta: .50, boton: .52, letras: .46) };
            gorro = new RocolaOsF6Gorro { img = I.sombrero, alto = 1.02, dy = .44, giro = .08 };
            onda = new uint[] { 0xd8453a, 0xf4e2b6, 0xc98a34 };
            cabeza = new RocolaOsF6Cabeza { img = I.mini, alto = 38, dy = -8, luz = C(255, 206, 120) };
        }
        internal override void Ajusta() { arriba.sube = D.modo == D.buscador ? .30 : .52; }

        private static double Ea(double u, double a, double b) { u = (u - a) / (b - a); u = u < 0 ? 0 : (u > 1 ? 1 : u); return u * u * (3 - 2 * u); }
        // cuanto se ha corrido el tren: arranca hacia la derecha, sale, entra por la izquierda y frena donde estaba
        private static double Corre(double u, double L) { return u < 0 || u > 4.3 ? 0 : (u < 1.5 ? L * Math.Pow(u / 1.5, 2.2) : -L * Math.Pow(1 - (u - 1.5) / 2.8, 2.4)); }
        private readonly struct Eje { internal readonly int n; internal readonly double o, fw, fh, ax, ay; internal Eje(int n, double o, double fw, double fh, double ax, double ay) { this.n = n; this.o = o; this.fw = fw; this.fh = fh; this.ax = ax; this.ay = ay; } }
        private static readonly Eje[] EJES = { new Eje(I.loco, 0, 4.5, 2.95, .3844, .9407), new Eje(I.tender, -2.75, 1.9, 1.9, .5, .9105), new Eje(I.vagon, -5.5, 3.5, 2.1, .5, .9524), new Eje(I.plataforma, -8.63, 2.75, 1.75, .5, .957) };
        private static readonly Eje[] TRENCITO = { new Eje(I.mini, 0, 4.5, 2.95, .3844, .9407), EJES[1], EJES[2], EJES[3] };
        private static readonly double[][] RU =
        {
            new[] { -.72, .42 }, new[] { .14, .42 }, new[] { 1.24, .23 }, new[] { 2.0, .23 }, new[] { -3.41, .23 }, new[] { -2.99, .23 }, new[] { -2.51, .23 }, new[] { -2.09, .23 },
            new[] { -6.68, .23 }, new[] { -6.16, .23 }, new[] { -4.84, .23 }, new[] { -4.32, .23 }, new[] { -9.59, .23 }, new[] { -9.11, .23 }, new[] { -8.15, .23 }, new[] { -7.67, .23 },
        };
        private static readonly int[] COLGADOS = { I.pic1, I.pal0, I.pic0, I.pal1, I.pic2, I.pal0 };
        private static readonly int[] EN_PARED = { I.organo, I.guitarra, I.estacion, I.huacal, I.tinaco, I.maguey, I.lechera };
        private static readonly uint[] CHISPA = { C(255, 206, 120), C(255, 240, 210) };

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            double um = D.Hace(D.moneda), uc = D.Hace(D.cambia);
            if (um < 1.9 && (t == D.buscar || t == D.lista || t == D.panel || t == D.boton || t == D.barra || t == D.cubo))
            {
                double A = t == D.barra ? 0 : a, W1 = t == D.barra ? D.W : w;
                for (int i = 0; i < 4; i++)
                {
                    double v = um - .16 * (i >> 1) - .1, u = v / 1.4; if (u <= 0 || u >= 1) continue; int s = i % 2;
                    D.Sp(I.humo0 + s, A + (s == 1 ? W1 - 10 : 10) + (s == 1 ? 1 : -1) * (-6 + 26 * u) * (t == D.barra ? -1 : 1), b - 8 - 34 * u - 6 * (i >> 1), new() { h = (30 + 58 * u) * (t == D.cubo ? 1.5 : 1), al = .95 * (1 - u) * (t == D.cubo ? D.qui : 1), giro = u * (s == 1 ? 1 : -1) });
                }
            }
            // en la pared silba tambien la pastilla de los creditos
            if (t == D.barra && D.modo == D.normal && um < 1.9) for (int i = 0; i < 9; i++) { double u = (um - .09 * i) / 1.05; if (u > 0 && u < 1) D.Sp(I.humo0 + i % 2, 1196 + (i - 4) * 17 + (i - 4) * 16 * u, b + 22 - 34 * u, new() { h = 20 + 38 * u, al = 1.0 * Math.Pow(1 - u, 1.1), crudo = true, giro = u + i }); }
            // un trencito cruza por encima de la barra al cambiar la cancion (donde no se ve el grande)
            double T = w > 600 ? (t == D.lista ? 34 : (t == D.panel ? 22 : 0)) : 0;
            if (T != 0 && uc < 3.4)
            {
                double p = uc / 3.2, X = a + w * p, S = T / 2.95;
                if (p < 1) foreach (Eje j in TRENCITO) { double x = X + j.o * S; if (x > a + S && x < a + w - S) D.Sp(j.n, x, b - T * .30, new() { h = j.fh * S, ax = j.ax, ay = j.ay, al = Math.Min(Math.Min(1, (x - a) / 60), (a + w - x) / 60) }); }
                if (p > .02 && p < .98) for (int i = 0; i < 3; i++) { double q = D.Mod(D.t * 1.4 + i / 3.0, 1); D.Sp(I.humo0 + (i % 2), X + 1.7 * S - 46 * q, b - T * 1.15 - 14 * q, new() { h = 8 + 18 * q, al = .7 * (1 - q) }); }
            }
        }

        // la soga: por donde pasa en x
        private static double Cy(double x, double w, double y0, double K, in O A)
        {
            double k = x < D.W / 2 ? x / w : 1 - (x - (D.W - w)) / w, s = k * 6.9 - 3.45;
            return y0 + (.44 - (.36 - .50 * (1 - Math.Pow(s / 3.45, 2)))) * K + D.OlaY(k, A with { fase = x < D.W / 2 ? 0 : 2 });
        }
        private static void Col(int n, double x, double y, double l, double h, double e, double amp, double ay) { D.Cuelga(n, x, y, l, new() { h = h * e, hilo = 0xc79a5b, gr = 1.6, amp = amp, ay = ay }); }
        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .86, W = D.W, w = W / 2 + 26, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), y0 = at ? 14 : 8, K = w / 6.9, pita = um < 5 ? Math.Exp(-um * .9) : 0; O A = new() { amp = 1.8 + 5 * (uc < 6 ? Math.Exp(-uc * 1.2) : 0), n = 12 };
            // ristras y mazorcas, colgadas del alero por detras del papel
            for (int s = 0; s < 2; s++)
            {
                double b0 = D.suena ? D.b[s == 1 ? 7 : 0] * .10 : 0, b2 = D.suena ? D.b[s == 1 ? 5 : 2] * .10 : 0, b3 = D.suena ? D.b[s == 1 ? 4 : 3] * .10 : 0;
                double x1 = 161, x2 = at ? 333 : 376, x3 = 505; if (s == 1) { x1 = W - x1; x2 = W - x2; x3 = W - x3; }
                Col(I.ristra, x1, 20, at ? 96 : 2 * 84, 104, e, .05 + b0 + .25 * pita, .02);
                Col(I.mazorcas, x2, 20, at ? 134 : 2 * 112, 72, e, .05 + b2 + .2 * pita, .03);
                Col(I.ristra, x3, 20, at ? 90 : 2 * 78, 92, e, .05 + b3 + .25 * pita, .02);
            }
            // la soga con papel picado y paliacates: cada quien se mueve por su cuenta
            for (int i = 0; i < 12; i++)
            {
                int j = i < 6 ? i : 11 - i, n = COLGADOS[j]; double x = i < 6 ? 118 + i * 86 : W - 118 - (11 - i) * 86; bool p = n == I.pic0 || n == I.pic1 || n == I.pic2; double r = D.Racha(x), d = Math.Max(0, 1 - Math.Abs(uc * 620 - x - 120) / 260) * (uc < 3 ? 1 : 0), g = .032 * r + .16 * d * Math.Sin(D.t * 11 + i) + .03 * pita * Math.Sin(D.t * 9 + i);
                D.Sp(n, x, Cy(x, w, y0, K, A) - 1, new() { h = (p ? 96 : 88) * e, ay = p ? .05 : .06, giro = g, sx = 1 - .09 * Math.Abs(Math.Sin(D.t * .8 + i * 1.7)) - .15 * d });
            }
            for (int k = 0; k < 2; k++) D.Ondea(I.soga, k == 1 ? W - w : 0, y0, w, A with { fase = k * 2, voltea = k == 1 });
            for (int k = 0; k < 2; k++) D.Sp(I.alero, k == 1 ? W - w : 0, -6, new() { w = w, ax = 0, ay = 0, sy = at ? .76 : .70 });
            // los faroles de la via: rojo y verde
            for (int k = 0; k < 2; k++)
            {
                double X = k == 1 ? W - 46 : 46, b = D.suena ? D.b[k == 1 ? 5 : 1] : .3;
                D.Cuelga(k == 1 ? I.farolverde : I.farolrojo, X, 24 * e, 2, new() { h = 118 * e, ay = .02, hilo = 0, fase = k * 1.6, amp = .05 + .30 * pita, vel = 1.3 + 3 * (pita > .05 ? 1 : 0), gira = 1.2 });
                D.Luz(X, (24 + 61) * e, (30 + 12 * b) * e, k == 1 ? C(80, 255, 150) : C(255, 90, 60), .50 + .45 * b + .4 * pita);
            }
            // el reloj de la estacion da la hora de verdad; las manecillas dan dos vueltas al cambiar la cancion
            {
                double re = 164 * e, s = re / 3.0, Y = -10 + 1.74 * s, hr = D.hora, m = hr % 1 + 2 * Ea(uc, 0, 2.6);
                D.Sp(I.reloj, W / 2, -10, new() { h = re, ay = 0 }); D.Sp(I.hora, W / 2, Y, new() { h = .86 * s, ay = .767, giro = 2 * Math.PI * (hr + 12 * Ea(uc, 0, 2.6)) / 12 }); D.Sp(I.minuto, W / 2, Y, new() { h = 1.1 * s, ay = .818, giro = 2 * Math.PI * m });
            }
        }

        // el tren: x es donde queda el eje de la locomotora, y la corona del riel, S puntos por unidad
        private static void Tren(double x, double y, double S, double dx, double vel, double al = 1)
        {
            double um = D.Hace(D.moneda), g = D.golpe; bool mo = Math.Abs(vel) > 4; double oy = mo ? .8 * Math.Sin(D.t * 31) : -.9 * g, o0 = x + dx + (mo ? 0 : 2 * g);
            foreach (Eje j in EJES) { double X = o0 + j.o * S; if (X < -2.4 * S || X > D.W + 2.6 * S) continue; D.Sp(j.n, X, y + oy * (j.o != 0 ? .6 : 1), new() { h = j.fh * S, ax = j.ax, ay = j.ay, al = al }); }
            foreach (double[] q in RU) { double o = q[0], r = q[1], X = o0 + o * S; if (X < -20 || X > D.W + 20) continue; D.Sp(r > .3 ? I.rueda : I.ruedita, X, y - r * S, new() { h = (r > .3 ? 1 : .52) * (r / (r > .3 ? .47 : .235)) * S, giro = (dx + (mo ? 0 : 2 * g)) / (r * S), al = al }); }
            double th = (dx + (mo ? 0 : 2 * g)) / (.42 * S) + .6, bx = o0 - .29 * S + .20 * S * Math.Cos(th), by = y - .42 * S + .20 * S * Math.Sin(th); D.Sp(I.biela, bx, by, new() { h = .24 * S, al = al });
            // faro, vapor y humo
            double F0 = o0 + 2.24 * S, F1 = y - 1.79 * S; bool pi = um < 2.4; D.Luz(F0, F1, (15 + 4 * g) * S / 47 + (pi ? 26 * Math.Exp(-um * 1.6) : 0), C(255, 232, 170), .9);
            double cx = o0 + 1.72 * S, cy = y - 2.52 * S; int n = mo ? 9 : 6;
            for (int i = 0; i < n; i++)
            {
                double u = D.Mod(D.t * (mo ? 1.1 : .55) + (double)i / n, 1), dr = Math.Max(-420, Math.Min(420, vel * u * .9)), Y = cy - u * 62 * S / 47 - 8 * Math.Sin(u * 3);
                D.Sp(I.humo0 + (i % 2), cx - dr - u * (12 + 30 * D.viento) - 6 * Math.Sin(u * 5 + i), Y, new() { h = (13 + 36 * u) * S / 47, al = al * Math.Pow(1 - u, 1.2) * Math.Min(1, u * 7) * (mo ? .95 : .82 + .30 * g), giro = u * 1.4 + i });
            }
            // la moneda: el silbato arriba y, abajo, los cilindros echan una nube que corre por el anden
            if (pi)
            {
                for (int i = 0; i < 8; i++) { double u = um - i * .13; if (u <= 0 || u >= 1) continue; double X = o0 + .32 * S + 10 * Math.Sin(i * 2 + u * 4), Y = y - 2.15 * S - (80 * u + 26 * Math.Sqrt(u)) * S / 47; D.Sp(I.humo0 + (i % 2), X, Y, new() { h = (18 + 70 * u) * S / 47, al = Math.Pow(1 - u, 1.1) * D.Z(X, Y - 20 * u, 24), crudo = true, giro = u + i }); }
                if (um < 2.6) for (int i = 0; i < 13; i++) { double u = (um - .06 - .07 * i) / 1.5; if (u <= 0 || u >= 1) continue; double k = D.Az(i * 3.1); int s = i % 4 == 3 ? 1 : -1; double X = o0 + (1.5 - .5 * k) * S + s * (s > 0 ? 70 : 120 + 420 * k) * Math.Sqrt(u) * S / 47, Y = y - (.22 + .70 * k * u) * S - 16 * u; D.Sp(I.humo0 + ((i + 1) % 2), X, Y, new() { h = (36 + (74 + 44 * k) * Math.Sqrt(u)) * S / 47, al = Math.Min(1, u * 9) * Math.Pow(1 - u, .9), crudo = true, giro = u * s - i }); }
            }
        }
        // un sombrero que vuela dando vueltas: sale de y0, sube H y cae otra vez ahi
        private static void Vuelo(double x, double x2, double y, double H, double u, double h, double T = 1.5)
        {
            if (u < 0 || u > T) return; double p = u / T;
            D.Sp(I.volado0 + (int)Math.Floor(D.Mod(p * 8 * 1.5 + .5, 8)) % 8, D.Mez(x, x2, p), y - 4 * H * p * (1 - p), new() { h = h, giro = .5 * Math.Sin(p * 6) });
        }

        internal override void Vuela()
        {
            double u = D.Hace(D.elige);
            if (u < 3)
            {
                if (D.modo == D.atraccion) { Vuelo(250, 150, 330, 190, u, 92); Vuelo(330, 356, 330, 226, u - .22, 104, 1.6); Vuelo(410, 540, 330, 186, u - .44, 92); }
                else if (D.modo == D.extendido) { Vuelo(60, 120, D.y0 + 10, 300, u, 76, 1.8); Vuelo(130, 60, D.y0 + 10, 220, u - .35, 64, 1.6); }
            }
            D.Chispas(new() { n = 4, c = CHISPA, r = 22 });
        }

        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .64 * q); D.pie = p * (1 + .6 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private void Piso()
        {
            bool at = D.modo == D.atraccion; double W = D.W, e = D.e, y0 = D.y0, uc = D.Hace(D.cambia), ue = D.Hace(D.elige);
            if (D.modo == D.normal)
            {
                foreach (int n in EN_PARED) D.Pon(n, 0, 1, new() { pared = true });
                D.Fila(); if (uc < 4) { const double S0 = 15; Tren(D.Mez(-40, W + 190, uc / 3.8), y0, S0, 0, 360); }
                return;
            }
            D.Pon(I.molino, 618, 148, new() { lejos = true, sombra = 0, al = 1 - D.lis }); D.Pon(I.tinaco, 958, 172, new() { lejos = true, sombra = 0, al = 1 - D.lis }); D.Pon(I.organo, 66, 112, new() { sombra = 0 }); D.Pon(I.estacion, 392, 152, new() { sombra = 0 });
            D.Fila();
            D.Sp(I.maguey, 160, y0 - (D.pie - 2) * e, new() { h = 70 * e, ay = 1 }); D.Sp(I.organo, 1224, y0 - (D.pie - 2) * e, new() { h = 84 * e, ay = 1, voltea = true }); D.Sp(I.maguey, 640, y0 - (D.pie - 2) * e, new() { h = 48 * e, ay = 1, voltea = true });
            double mo0 = 618, mo1 = y0 + 2 - (D.pie + 7) * e - (3.24 + .05) / 3.5 * 148 * e; D.Sp(I.aspas, mo0, mo1, new() { h = 62 * e, giro = D.Reloj(0, .8 + 1.4 * D.viento) + 6.283 * Ea(uc, 0, 2.4), al = .85 * (1 - D.lis) });
            foreach (RocolaOsF6Punto p in D.Puntos(I.estacion)) { double h = 152 * e, w = h * 4.7 / 2.85; D.Luz(392 + (p[0] - .5) * w, y0 - (D.pie + 1) * e - (1 - p[1]) * h, 34 * e, C(255, 184, 86), .42 * D.Late(D.vela, p[0] * 9)); }
            // lo que espera en el anden
            D.Sp(I.lechera, 246, y0 - (D.pie - 3) * e, new() { h = 42 * e, ay = 1, giro = 0 }); D.Sp(I.guitarra, 578, y0 - (D.pie - 3) * e, new() { h = 92 * e, ay = 1, giro = .16 }); D.Sp(I.huacal, 540, y0 - (D.pie - 3) * e, new() { h = 46 * e, ay = 1, giro = 0 });
            Vuelo(541, 541, y0 - (D.pie + 39) * e, 120 * e, ue - .15, 64 * e); if (ue < .15 || ue > 1.65) D.Sp(I.sombrero, 541, y0 - (D.pie + 33) * e, new() { h = 36 * e, ay = 1, giro = ue < 2.4 ? .10 * Math.Exp(-(ue - 1.65) * 3) * Math.Sin((ue - 1.65) * 16) : 0 });
            D.Suelo(I.balasto, new() { n = 2, sobra = 6, alto = .86 });
            double S = 47 * e, x = 1262 - 2.66 * S, dx = Corre(uc, 1420), v = (Corre(uc + .02, 1420) - Corre(Math.Max(0, uc - .02), 1420)) / .04; Tren(x, at ? y0 - 27 : y0 - 13, S, dx, uc > 4.3 || Math.Abs(v) > 5000 ? 0 : v);
        }
        // el sombrero colgado en la esquina del marco: se mece al mover y brinca al pedir la cancion
        internal override void Elegido(double a, double b, double m)
        {
            double k = Math.Max(0, 1 - m / 1.3), u = D.Hace(D.elige); if (u < 1.3) { Vuelo(a + 18, a + 18, b + 6, 74, u, 62, 1.3); return; }
            D.Sp(I.sombrero, a + 18, b + 14, new() { h = 40, ay = .86, giro = -.30 + .04 * Math.Sin(D.t * 1.5) + .42 * k * Math.Sin(m * 12) });
        }
    }
}
