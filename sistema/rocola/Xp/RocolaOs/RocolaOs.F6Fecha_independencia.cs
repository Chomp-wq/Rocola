// LAS FECHAS NUEVAS: INDEPENDENCIA (13 al 16 de septiembre; Pruebas/Fechas60/maqueta/f/independencia.js). La plaza de Dolores en noche de fiesta. La moneda:
// repica la campana. Elegir: sube un cohete y truena tricolor detras de la portada. Cambia la cancion: giran los rehiletes y cae papel. La musica: los focos
// del kiosco son sus barras.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_independencia : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "independencia"; } }
        internal F6Fecha_independencia()
        {
            nombre = "Independencia"; dias = "13 al 16 de septiembre"; pie = 9; aurora = new[] { C(24, 170, 90), C(248, 242, 228), C(228, 40, 58), C(255, 206, 110) };
            // trenza de liston y papel picado en todas las orillas
            arriba = new RocolaOsF6Viste { img = I.trenza, alto = 27, sube = .60, en = En(barra: .86, buscar: .50, panel: .48, lista: .80, boton: .56, tarjeta: .48, pastilla: .42, marco: .70, casilla: .44, cubo: .88, letras: .48) };
            abajo = new RocolaOsF6Viste { img = I.flecos, alto = 42, sube = .06, en = En(buscar: .42, letras: .54, boton: .40, lista: .60, panel: .42, cubo: .68) };
            gorro = new RocolaOsF6Gorro { img = I.sombrero, alto = 1.12, dy = .38, giro = .10 };
            onda = new uint[] { 0x1fb562, 0xfbf6ea, 0xf0364a };
            cabeza = new RocolaOsF6Cabeza { img = I.rehilete, alto = 32, dy = -1, rueda = true, luz = C(255, 226, 150) };
        }
        internal override void Ajusta() { arriba.sube = D.modo == D.buscador ? .34 : .60; }
        private static double VA(double u, double d, double n) { if (u < d) { u /= d; return n * 2 * D.PI * (u * u * (3 - 2 * u)); } return 0; }
        private static readonly int[] CO = { I.co00, I.co10, I.co20 };
        private static readonly int[] PIC = { I.pic0, I.pic1, I.pic2, I.pic3, I.pic4, I.pic5, I.pic5, I.pic4, I.pic3, I.pic2, I.pic1, I.pic0 };
        private static readonly uint[] CHISPA = { C(255, 214, 110), C(255, 240, 200) }, RUEDA = { C(120, 255, 160), C(255, 244, 220), C(255, 120, 110) };
        private static readonly double[] BROTA = { 14, 222, 430, 638, 846, 1054, 1266 };
        private static readonly int[] PLN = { I.nopal, I.nopal, I.maguey, I.maguey, I.maguey, I.nopal, I.maguey };
        private static readonly double[] PLX = { 474, 262, 146, 704, 806, 1034, 1212 }, PLH = { 66, 82, 64, 54, 46, 72, 86 };
        private static readonly int[] PLV = { 0, 0, 0, 1, 0, 1, 1 };
        private static readonly double[] RHX = { 212, 234, 756, 778, 1148 }, RHH = { 96, 70, 92, 66, 84 };
        private static readonly double[] RZ = { 1.14, 2.28 }, RD = { .86, .64 };
        private static readonly int[] MESN = { I.sandias, I.sombrero, I.jarrito, I.jarrito };
        private static readonly double[] MESX = { 430, 1002, 668, 310 }, MESH = { 40, 48, 32, 30 };
        private static readonly int[] MESV = { 0, 0, 0, 1 };
        private static readonly int[] FN = { I.fuegov, I.fuegob, I.fuegor };
        private static readonly double[] FX = { 62, 116, 170 }, FY = { 64, 96, 62 };

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            double g = .10 * Math.Sin(D.t * .7 + a) + VA(D.Hace(D.cambia), 2.6, 2);
            double T = t == D.lista ? 46 : t == D.panel ? 34 : t == D.buscar ? 38 : t == D.barra ? (D.modo == D.buscador ? 0 : 50) : t == D.cubo ? 54 : 0;
            if (T != 0) for (int j = 0; j < 2; j++) { double X = t == D.barra ? (j == 0 ? 0 : D.W) : (j == 0 ? a + 3 : a + w - 3); D.Sp(I.roseton, X, b + (t == D.barra ? 4 : 1), new() { h = T, giro = X > a + w / 2 ? -g : g, al = (t == D.cubo ? D.qui : 1) * (j == 0 ? RocolaOsF6Ropa.EsquinaIzq : 1) }); }
            // en la pared el sonido sale tambien de la pastilla de los creditos
            if (t == D.barra && D.modo == D.normal) D.Estalla(CO, 1196, b + 26, D.Hace(D.moneda), new() { n = 22, v = 300, g = 430, abre = 176, dur = 1.4, tam = (10, 18), cuadros = 4, sem = D.Veces(D.moneda) * 5 });
            // el sonido de la campana corre por las orillas
            double u = D.Hace(D.moneda);
            if (u < 1.7 && w > 90 && t != D.casilla && t != D.lente) { double p = D.Sv(u / 1.6), W = t == D.barra ? D.W : w, A = t == D.barra ? 0 : a; for (int s = -1; s <= 1; s += 2) D.Luz(A + W * (.5 + s * .5 * p), b, Math.Min(D.modo == D.normal ? 62 : 90, W * .22), C(255, 216, 130), .95 * Math.Sin(Math.PI * D.Lim(u / 1.7)), 13); }
        }

        private static double Cy(double x, bool at, double w, double K, in O A)
        {
            double W = D.W, k = x < W / 2 ? x / w : (x - (W - w)) / w, s = k * 6.9 - 3.45, m = s / 3.45;
            return -14 + (.43 - (.34 - .60 * (1 - m * m))) * K * (at ? 1 : .92) + D.OlaY(x < W / 2 ? k : 1 - k, A with { fase = x < W / 2 ? 0 : 2 });
        }
        // lo que cuelga por detras del papel
        private static void Col(int n, double x, double y, double l, double h, double e) { D.Cuelga(n, x, y, l, new() { h = h * e, hilo = 0xd9b45c }); }
        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .86, W = D.W, w = W / 2 + 26, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), y0 = -14, K = w / 6.9, gira = VA(uc, 2.6, 3); O A = new() { amp = 2.2 + 7 * Math.Exp(-uc * 1.5) * (uc < 9 ? 1 : 0), n = 14 };
            for (int s = 0; s < 2; s++)
            {
                double X1 = s == 1 ? W - 161 : 161, X2 = at ? 333 : 408; if (s == 1) X2 = W - X2;
                Col(I.nido, X1, -6, at ? 130 : 244, 76, e); RocolaOsF6Amarre r = D.Cuelga(I.nido, X2, -6, at ? 152 : 284, new() { h = 1, al = .01, hilo = 0xd9b45c });
                if (!(D.lis >= 1)) D.Sp(I.roseton, r.x, r.y + (at ? 34 : 27), new() { h = at ? 76 : 64, giro = (s == 1 ? -1 : 1) * (gira + .25 * Math.Sin(D.t * .6 + s) + .12 * D.golpe), al = 1 - D.lis });
            }
            // el papel picado: cada hoja se mueve sola; la campana las sacude en ola, del centro a las orillas
            for (int i = 0; i < 12; i++)
            {
                double x = i < 6 ? 118 + i * 86 : W - 118 - (11 - i) * 86, d = Math.Abs(x - W / 2) / W * 2, v = um - d * .75, vc = uc - (1 - d) * .3;
                double sa = (v > 0 && v < 4 ? Math.Exp(-v * 1.5) * Math.Sin(v * 13) : 0) + (vc > 0 && vc < 4 ? Math.Exp(-vc * 1.3) * Math.Sin(vc * 10) : 0), r = D.Racha(x), b = D.suena ? D.b[i % 8] : .2;
                D.Sp(PIC[i], x, Cy(x, at, w, K, A), new() { h = 97 * e, ay = .05, giro = .030 * r + .14 * sa + .035 * b * Math.Sin(D.t * 3 + i), sx = 1 - .10 * Math.Abs(Math.Sin(D.t * .9 + i * 1.7)) - .12 * Math.Abs(sa) });
            }
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? W - w : 0; D.Ondea(I.cuerda, a, y0, w, A with { fase = k * 2, voltea = k == 1 }); int i = 0;
                foreach (var p in D.Puntos(I.cuerda))
                {
                    double X = a + (k == 1 ? 1 - p[0] : p[0]) * w, Y = y0 + p[1] * w * 98 / 690 + D.OlaY(p[0], A with { fase = k * 2 }), ol = D.Ola(um, Math.Abs(X - W / 2) / W * 2, 1.3, .14);
                    D.Luz(X, Y, 11 + 12 * ol, C(255, 206, 120), .62 * D.Late(D.foco, i + k * 20) + .9 * ol); i++;
                }
            }
            // los faroles de las esquinas, en su mensula
            for (int k = 0; k < 2; k++)
            {
                double X = k == 1 ? W + 1 : -1; D.Sp(I.mensula, X, 24, new() { w = 86, ax = 0, ay = .184, voltea = k == 1 });
                D.Cuelga(I.farol, k == 1 ? W - 57 : 57, 27, 1, new() { h = 128 * e, ay = .037, hilo = 0, fase = k * 2, amp = .05, gira = 1.2 }); double Y = 27 + 66 * e, al = D.Late(D.vela, k * 3); D.Luz(k == 1 ? W - 57 : 57, Y, 38 * e, C(255, 180, 84), .85 * al);
            }
            // la campana: se mece desde su eje; el badajo pega en cada vuelta
            double li = D.lisAlza * D.lis; D.Sp(I.herraje, W / 2, 2 - li, new() { h = 66 * e, ay = .40 }); double g = .018 * Math.Sin(D.t * 1.2) + (um < 4.6 ? .58 * Math.Exp(-um * .95) * Math.Sin(um * 6.4) : 0);
            for (int i = 0; i < 4; i++) { double v = um - .24 - i * .49; if (v > 0 && v < .95) D.Sp(I.aro, W / 2, 110 * e, new() { h = (86 + 180 * v) * e, al = .80 * Math.Pow(1 - v / .95, 1.5) * Math.Exp(-i * .45), suma = true, crudo = true }); }
            D.Sp(I.campana, W / 2, 27 * e - li, new() { h = 166 * e, ay = .137, giro = g }); if (um < 3) D.Luz(W / 2 + g * 150, 120 * e, 70 * e, C(255, 214, 130), .5 * Math.Exp(-um * 1.2));
            // el papel que suelta la guirnalda al cambiar la cancion
            if (uc < 3) for (int i = 0; i < 48; i++) { double q = D.Az(i + D.Veces(D.cambia) * 9), v = uc - .35 * D.Az(i * 7.7); if (v <= 0) continue; double X = D.Az(i * 3.1 + D.Veces(D.cambia)) * W + 22 * Math.Sin(v * 3 + i), Y = 70 + v * (120 + 170 * q); D.Vuelta(CO[i % 3], 4, v * (1.2 + q) + q, X, Y, new() { h = 20 + 15 * q, al = D.Lim((3 - uc) / .8) * D.Z(X, Y), giro = v * 3 * (q - .5) + i }); }
        }
        // el cohete: sale del horizonte, pasa por detras de la portada y truena arriba
        private static void Cohete(int n, double x, double y, double tam, double u, double sube = .62)
        {
            if (u < 0 || u > 2.6) return; double b = D.y0 - 10;
            if (u < sube) { double r0 = 1 - u / sube, k0 = 1 - r0 * r0, Y = D.Mez(b, y, k0); for (int j = 0; j < 7; j++) if (Y + j * 13 < D.y0 - 12) D.Luz(x + 3 * Math.Sin(j * 2.1 + u * 30), Y + j * 13, 13 - j * 1.3, C(255, 214, 140), .95 - .12 * j); return; }
            double v = u - sube, k = 1 - Math.Exp(-v * 4.2), al = Math.Pow(D.Lim((1.8 - v) / 1.1), 1.3); if (v < .28) D.Luz(x, y, tam * .62, C(255, 246, 220), .9 * (1 - v / .28));
            D.Sp(n, x, y + 14 * v * v, new() { h = tam * (.22 + .80 * k), al = al, suma = true, crudo = true, giro = x * .01 });
            uint c = n == I.fuegov ? C(120, 255, 160) : n == I.fuegob ? C(255, 250, 235) : C(255, 110, 110);
            if (v > .4) for (int i = 0; i < 9; i++) { double g = i * .698 + x, r = tam * .5 * (.55 + .4 * D.Az(i + x)), p = D.Az(Math.Floor(D.t * 14) + i * 3 + x); D.Luz(x + r * Math.Cos(g), y + r * Math.Sin(g) + 26 * v * v, 9 * p + 2, c, al * p); }
        }
        internal override void Vuela()
        {
            D.Cae(new() { s = CO, cuadros = 4, n = 18, tam = (12, 21), vel = 30, gira = .35, plano = .4, sem = 3 }); D.Chispas(new() { n = 3, c = CHISPA, r = 24 });
            double u = D.Hace(D.elige);
            if (u < 4)
            {
                if (D.modo == D.atraccion) { Cohete(I.fuegov, 470, 214, 214, u); Cohete(I.fuegob, 790, 246, 176, u - .40); Cohete(I.fuegor, 1092, 250, 186, u - .80); }
                else if (D.modo == D.extendido) { Cohete(I.fuegov, 110, 350, 190, u); Cohete(I.fuegob, 470, 598, 140, u - .40); Cohete(I.fuegor, 846, 602, 150, u - .80); }
            }
            // en la pared: brotan rehiletes entre los discos y cae papel por los pasillos
            double c = D.Hace(D.cambia);
            if (c < 3.2 && D.modo == D.normal) for (int i = 0; i < 7; i++)
            {
                double X = BROTA[i], t = c - .08 * i, k = t <= 0 ? 0 : t < 2.3 ? 1 - Math.Exp(-t * 5) * Math.Cos(t * 9) : 1 - D.Sv((t - 2.3) / .4);
                if (k > .03) D.Sp(I.rehilete, X, D.y0 - 16, new() { h = 46 * k, giro = (i % 2 != 0 ? -1 : 1) * 14 * (1 - Math.Exp(-t * 1.1)), al = 1.8 });
                for (int j = 0; j < 4; j++) { double q = D.Az(i * 4.1 + j + D.Veces(D.cambia)), v = c - .9 * q; if (v > 0) D.Vuelta(CO[(i + j) % 3], 4, v * (1.4 + q) + q, X + 5 * Math.Sin(v * 4 + j), 70 + v * (300 + 110 * q), new() { h = 15, al = 1.8 * D.Sv((3.2 - c) / .5), giro = v * 3 * (q - .5) + j }); }
            }
        }
        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .57 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private void Piso()
        {
            bool at = D.modo == D.atraccion; double e = D.e, y0 = D.y0, uc = D.Hace(D.cambia), um = D.Hace(D.moneda);
            D.Pon(I.parroquia, 356, 146, new() { lejos = true, pared = true, sombra = 0 }); D.Foco(.5, .70, 22, C(255, 190, 90), .5, D.vela);
            D.Pon(I.castillo, 64, 182, new() { pared = true, sombra = 0 });
            D.Pon(I.puesto, 592, 132, new() { pared = true, sombra = 0 }); D.Foco(.5, .55, 40, C(255, 186, 90), .55, D.vela);
            D.Pon(I.kiosco, 902, 174, new() { pared = true, sombra = 0 }); D.Foco(.5, .52, 46, C(255, 190, 96), .62, D.vela);
            if (D.modo == D.normal) { D.Pon(I.nopal, 0, 1, new() { pared = true }); D.Pon(I.sombrero, 0, 1, new() { pared = true }); D.Pon(I.maguey, 0, 1, new() { pared = true }); }
            D.Fila();
            if (e == 0 || D.modo == D.normal) return;
            for (int i = 0; i < 7; i++) D.Sp(PLN[i], PLX[i], y0 - 7 * e, new() { h = PLH[i] * e, ay = 1, voltea = PLV[i] != 0 });
            // los rehiletes en su palo: giran con el aire, dan el brinco con el bajo y se sueltan al cambiar la cancion
            for (int i = 0; i < 5; i++)
            {
                double x = RHX[i], H = RHH[i] * e, b = y0 + 2 - D.pie * e; D.Sp(I.palo, x, b, new() { h = H, ay = 1 });
                D.Sp(I.rehilete, x, b - H * .97, new() { h = (52 + 8 * (i % 2 != 0 ? 0 : 1)) * e, giro = (i % 2 != 0 ? -1 : 1) * (D.Reloj(i, .9 + .7 * D.viento) + .35 * D.golpe + VA(uc - i * .12 < 0 ? 99 : uc - i * .12, 2.8, 3)) });
            }
            // las ruedas del castillo
            for (int i = 0; i < 2; i++)
            {
                double z = RZ[i], d = RD[i], cx = 64, Y = y0 + 2 - D.pie * e - (z + .07) / 3.7 * 182 * e, r = d * 182 / 3.7 * e, vv = (i % 2 != 0 ? -1 : 1) * (D.t * .7 + VA(uc, 3, 4) + VA(um - .2 * i < 0 ? 99 : um - .2 * i, 2.2, 3));
                D.Sp(I.girandula, cx, Y, new() { h = r * 1.20, giro = vv });
                double c2 = Math.Max(um < 2.6 ? Math.Sin(Math.PI * D.Lim((um - .2 * i) / 2.3)) : 0, D.suena ? D.b[i * 3] * .7 - .15 : 0);
                if (c2 > .06) for (int k = 0; k < 6; k++) { double g = vv + k * 1.047; D.Luz(cx + r * .55 * Math.Cos(g), Y + r * .55 * Math.Sin(g), (5 + 10 * c2) * e, RUEDA[k % 3], c2); }
            }
            // los focos del kiosco: cada tramo es una banda de la cancion
            double kh = 174 * e, kw = kh * 3.55 / 3.75; RocolaOsF6Punto[] P = D.Puntos(I.kiosco);
            for (int i = 0; i < P.Length; i++)
            {
                double sn = Math.Sin(D.t * 1.8 - i * .5), b = D.suena ? D.b[(int)Math.Floor((double)i / P.Length * 8)] : .35 + .35 * (sn * sn);
                D.Luz(902 + (P[i][0] - .5) * kw, y0 + 2 - D.pie * e - (1 - P[i][1]) * kh, (6 + 7 * b) * e, C(255, 208, 120), .30 + .85 * b + D.Ola(um, .70));
            }
            D.Suelo(I.banqueta, new() { n = 2, sobra = 6, alto = .78 });
            // lo que esta puesto encima de la cantera
            if (at) for (int i = 0; i < 4; i++) { int n = MESN[i]; double x = MESX[i], h = MESH[i]; D.Sombra(x, y0 - 19 * e, h * 1.4 * e, .6); D.Sp(n, x, y0 - (n == I.sombrero ? 12 : 16) * e, new() { h = h * e, ay = 1, voltea = MESV[i] != 0 }); }
        }
        // la campanita que cuelga del marco: repica al mover la eleccion
        internal override void Elegido(double a, double b, double m)
        {
            double k = Math.Max(0, 1 - m / 1.5), u = D.Hace(D.elige);
            if (u < 1.9) for (int i = 0; i < 3; i++) { double v = u - .16 * i; if (v > 0 && v < 1.5) D.Sp(FN[i], a + FX[i], b + FY[i], new() { h = 26 + 74 * (1 - Math.Exp(-v * 4)), al = (1 - v / 1.5) * .95, suma = true, crudo = true }); }
            // la campanita del marco tambien repica con la moneda, con sus anillos de sonido
            double um = D.Hace(D.moneda);
            for (int i = 0; i < 3; i++) { double v = um - .10 - i * .42; if (v > 0 && v < .8) D.Sp(I.aro, a + 16, b + 26, new() { h = 40 + 46 * v, al = .9 * Math.Pow(1 - v / .8, 1.3), suma = true, crudo = true }); }
            D.Sp(I.campana, a + 16, b - 6, new() { h = 58, ay = .137, giro = .05 * Math.Sin(D.t * 1.6) + .55 * k * Math.Sin(m * 13) + (um < 3 ? .62 * Math.Exp(-um * 1.1) * Math.Sin(um * 11) : 0) });
        }
    }
}
