// LAS FECHAS NUEVAS: DIA DE MUERTOS (Pruebas/Fechas60/maqueta/f/muertos.js). Moneda: una chispa sale de la portada y prende una veladora mas del altar.
// Elegir: brotan cempasuchiles alrededor de la portada. Cambia la cancion: el camino de petalos se ilumina de lado a lado. Musica: las calaveritas bailan y
// abren la quijada con el bajo.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_muertos : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "muertos"; } }
        internal F6Fecha_muertos()
        {
            nombre = "D\u00eda de Muertos"; dias = "1 y 2 de noviembre"; pie = 8; aurora = new[] { C(255, 142, 20), C(156, 62, 226), C(246, 44, 152), C(255, 208, 92) };
            // betun de azucar con gragea en las orillas, flecos de papel picado y una monarca posada
            arriba = new RocolaOsF6Viste { img = I.betun, alto = 29, sube = .56, en = En(barra: .84, buscar: .66, panel: .57, lista: .9, boton: .68, tarjeta: .62, pastilla: .48, marco: .82, casilla: .54, cubo: 1.15, letras: .52) };
            abajo = new RocolaOsF6Viste { img = I.flecos, alto = 27, sube = .04, en = En(buscar: .54, letras: .52, boton: .54, panel: .56, cubo: 1.1) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = .98, dy = .60, dx = 0, giro = .05 };
            onda = new uint[] { 0xff8f1a, 0xf43a9a, 0xa44ae0 };
            cabeza = new RocolaOsF6Cabeza { img = I.calaverita, alto = 36, dy = -3, luz = C(255, 190, 90) };
        }
        private const double AX = 1016, AH = 180;
        private static readonly int[] FL = { I.flor, I.flor2, I.flor };
        private static readonly int[] PAPEL = { I.papela, I.papelb, I.papelc, I.papeld };
        private static readonly int[] PETALO = { I.petalo0 };
        private static readonly double[] CX = { 238, 359, 921, 1042 }, CL = { 112, 104, 104, 112 };
        private static readonly int[] CN = { 2, 3, 3, 2 };
        private static readonly double[] MY = { 238, 760, 252, 784 }, MY2 = { 120, 600, 110, 585 };
        private static readonly int[] CALV = { 0, 1, 1, 0 };
        private static readonly double[] CALX = { 156, 38, 902, 1246 }, CALH = { 70, 58, 56, 66 }, CALF = { 0, 2, 1, 3 };
        private static readonly double[] VEX = { 104, 272, 372, 548, 640, 756, 1196 }, VEH = { 40, 36, 38, 36, 40, 36, 38 };
        private static readonly int[] ORDEN = { 1, 3, 6, 0, 4, 7, 2, 5, 8 };
        private static readonly int[] MONA = { I.monarca1, I.monarca2, I.monarca3, I.monarca2, I.monarca1, I.monarca0 }, MONB = { I.monarca2, I.monarca3, I.monarca3, I.monarca2, I.monarca1, I.monarca1 };
        private static readonly double[] RAMO = { 0, 0, 1.30, .17, -.03, .92, -.02, .20, .96, .30, .02, .66, .01, .36, .62 };
        private static readonly double[] ESQ2 = { -1, -1, 1, -1 }, ESQ4 = { -1, -1, 1, -1, -1, 1, 1, 1 };
        // donde quedo cada veladora del altar (9) y donde van las flores que brotan (se llenan en cada cuadro)
        private static readonly double[] VX = new double[32], VY = new double[32];
        private static readonly double[] BX = new double[64], BY = new double[64], BK = new double[64]; private static int nB;

        private static int Velas()
        {
            double h = AH * D.e, w = h * 248 / 209, B = D.y0 + 2 - D.pie * D.e; RocolaOsF6Punto[] p = D.Puntos(I.altar); int n = Math.Min(p.Length, VX.Length);
            for (int i = 0; i < n; i++) { VX[i] = AX + (p[i][0] - .5) * w; VY[i] = B - (1 - p[i][1]) * h; }
            return n;
        }
        private static int Prendidas() { return Math.Min(9, 3 + D.Veces(D.moneda)); }
        private static double Flama(double x, double y, double h, int i)
        {
            double v = D.b[i % 8], k = (.78 + .55 * v) * (1 + .10 * Math.Sin(D.t * 9 + i * 2.3) + .06 * Math.Sin(D.t * 15.7 + i));
            D.Sp(I.flama, x, y, new() { h = h * k, ay = .92, sx = 1 / Math.Sqrt(k), giro = .10 * Math.Sin(D.t * 3.1 + i) + .10 * D.viento, al = 1, crudo = true }); return k;
        }
        // una calaverita con su quijada suelta: brinca y la abre con el bajo
        private static void Cala(int v, double x, double y, double h, O o)
        {
            double g = D.golpe * (D.suena ? 1 : .0) + (D.suena ? .25 * D.b[2] : .10 * Math.Max(0, Math.Sin(D.t * 1.7 + x))); o.h = h;
            D.Sp(v == 0 ? I.quijadaa : I.quijadab, x, y + h * .085 * g, o); D.Sp(v == 0 ? I.calaveraa : I.calaverab, x, y, o);
        }
        // petalos que salen, caen al camino y ahi se quedan un momento
        private struct Lluvia { internal double sem, n, dur, abre, v, piso; internal (double, double) tam; }
        private static void Llueven(double a, double b, double u, in Lluvia o)
        {
            if (u < 0 || u > o.dur) return; const double g = 430;
            for (int i = 0; i < o.n; i++)
            {
                double q = o.sem + i * 4.13, an = (-90 + (D.Az(q) - .5) * o.abre) * D.PI / 180, v = o.v * (.4 + .6 * D.Az(q + 1)), h = o.tam.Item1 + (o.tam.Item2 - o.tam.Item1) * D.Az(q + 2), vy = -Math.Sin(an) * v, vx = Math.Cos(an) * v, F = o.piso - 7 * D.Az(q + 3), t1 = (vy + Math.Sqrt(vy * vy + 2 * g * Math.Max(1, F - b))) / g, c = Math.Min(u, t1), X = a + vx * c + 8 * Math.Sin(c * 6 + q), Y = b - vy * c + .5 * g * c * c;
                D.Vuelta(I.petalo0, 4, c * 2.2 + D.Az(q + 4), X, Y, new() { h = h * D.Lim(u * 8), al = D.Lim((o.dur - u) * 1.8), giro = q + c * 2, sy = c < t1 ? 1 : .6 });
            }
        }
        // en la pared, con la moneda: junto a los creditos se van prendiendo veladoras, una tras otra
        private static void Prenden(double u)
        {
            if (u > 3.9) return; double abajo = D.H - 1024;   // se mide desde abajo (a 1024x768 el alto de cuentas es 960)
            D.Luz(1195, 948 + abajo, 95, C(255, 186, 84), .8 * D.Lim(u * 8) * D.Lim((1.7 - u) * 1.2), 34);
            if (!D.ocupada) for (int i = 0; i < 6; i++)
            {
                double x = 882 - 56 * i, s = D.Sv((u - .05 * i) / .22) * D.Sv((3.9 - u - .05 * i) / .35), p = D.Sv((u - .30 - .20 * i) / .22), y = 985 + abajo; if (s <= 0) continue;
                D.Sp(i % 2 != 0 ? I.veladora2 : I.veladora, x, y, new() { h = 46 * s, ay = .96 });
                if (p > 0) { double c = Math.Max(0, 1 - (u - .3 - .2 * i) / .9), k = Flama(x, y - 37 * s, (19 + 10 * c) * p * s, i); D.Luz(x, y - 44 * s, (24 + 26 * c) * s, C(255, 180, 80), (.60 * k + .4 * c) * p); }
            }
        }

        private static void Cu(double x, double l, double h, int v, double e, double amp)
        {
            RocolaOsF6Amarre q = D.Cuelga(v == 0 ? I.quijadaa : I.quijadab, x, 24, l, new() { h = h * e, hilo = 0xffe9c8, fase = x, amp = amp, gira = 1 });
            if (D.lis >= 1 && x > D.lisDe && x < D.lisA) return; double g = D.golpe * (D.suena ? 1 : 0);
            D.Sp(v == 0 ? I.calaveraa : I.calaverab, q.x - Math.Sin(q.g) * -h * .05 * g, q.y - h * .05 * g * e, new() { h = h * e, ay = 0, giro = q.g });
        }
        internal override void Arriba()
        {
            double e = D.modo == D.atraccion ? 1 : .88, w = D.W / 2 + 26, uc = D.Hace(D.cambia), raf = Math.Exp(-uc * 1.1); O A = new() { amp = 1.8 + 7 * raf, n = 12 };
            // las hojas de papel picado, cada una con su vaiven y su dobles
            for (int i = 0; i < 10; i++)
            {
                double x = i < 5 ? 56 + 121 * i : D.W - 56 - 121 * (9 - i), u = x < D.W / 2 ? x / w : (D.W - x) / w, s = i * 1.9, ai = .05 + .05 * D.viento + .22 * raf, g = ai * (.7 * Math.Sin(D.t * 1.35 + s) + .8 * D.Racha(x)), y = 10 + 20 * Math.Sin(D.PI * u) + D.OlaY(u, A with { fase = x < D.W / 2 ? 0 : 2 });
                D.Sp(PAPEL[(i * 3) % 4], x, y, new() { h = 106 * e, ay = 0, giro = g, sy = 1 + (.03 + .10 * raf) * Math.Sin(D.t * 2.3 + s) + .05 * D.golpe * (i % 2 != 0 ? 1 : -1) });
            }
            // lo que cuelga entre hoja y hoja
            double am = .05 + .16 * raf;
            Cu(117, 118, 66, 0, e, am); Cu(1163, 118, 66, 1, e, am);
            for (int j = 0; j < 4; j++)
            {
                double x = CX[j], l = CL[j]; int n = CN[j];
                for (int k = 0; k < n; k++) D.Cuelga(FL[(k + n) % 3], x, 24, l + k * 26 * e / (D.modo == D.extendido ? .5 : 1), new() { h = (30 - 4 * k) * e, hilo = k == n - 1 ? 0xffcf7au : 0, fase = x, amp = am, ay = .5 });
            }
            D.Ondea(I.guirnalda, 0, -30, w, A); D.Ondea(I.guirnalda, D.W - w, -30, w, A with { fase = 2, voltea = true });
            // la calavera grande de en medio, entre dos flores
            double b = .03 * Math.Sin(D.t * 1.1) + .03 * D.golpe * (Math.Floor(D.t * 1.5) % 2 != 0 ? 1 : -1);
            for (int s = -1; s <= 1; s += 2) D.Sp(I.flor, 640 + s * 50 * e, 16 * e, new() { h = 62 * e, giro = s * .4 + b });
            Cala(0, 640, 60 * e, 124 * e, new() { giro = b });
            for (int s = -1; s <= 1; s += 2) D.Sp(I.flor2, 640 + s * 30 * e, 8 * e, new() { h = 44 * e, giro = -s * .5 + b });
            D.Sp(I.flor, 640, 2 * e, new() { h = 52 * e, giro = b });
        }
        internal override void Vuela()
        {
            D.Cae(new() { s = PETALO, cuadros = 4, n = 17, tam = (14, 26), vel = 30, gira = .5, mece = 36, sem = 3 });
            // las monarcas que llegan estos dias
            if (D.modo != D.normal) for (int i = 0; i < 4; i++) { double a = D.t * (.13 + .03 * i) + i * 1.9, x = D.W * (.5 + .50 * Math.Sin(a)), y = (D.modo == D.atraccion ? MY[i] : MY2[i]) + 26 * Math.Sin(a * 3.1 + i) + 8 * Math.Sin(D.t * 2.2 + i), al = D.Z(x, y, 34); D.Vuelta(I.monarca0, 6, D.t * (1.5 + .3 * i) + i * .3, x, y, new() { h = 36 + 6 * (i % 3), al = al, giro = .35 * Math.Cos(a) * (i % 2 != 0 ? 1 : -1) + .12 * Math.Sin(D.t * 1.3 + i) }); }
        }
        // cuando sale «Lo mas pedido», la fila del piso se hace chica (como si se hiciera para atras) para no quedar bajo el quinto renglon
        internal override void Abajo() { double k = 1 - .62 * D.Sv(D.lis), e = D.e, p = D.pie; D.e = e * k; D.pie = p / k; Piso(); D.e = e; D.pie = p; }
        private static double Vai(double ba, double f) { return .035 * ba * Math.Sin(D.t * 2.6 + f) + .03 * D.golpe * (Math.Floor(D.t * 2) % 2 != 0 ? 1 : -1); }
        // en la pared, con la moneda, lo que esta parado da un brinquito, uno tras otro
        private static double Salto(bool nor, double um, int q) { return nor && um < 2.4 ? -.55 * Math.Sin(D.PI * D.Lim((um - q * .13) / .45)) : 0; }
        private static void Pone(int n, double x, double h, O o, bool nor, double um, ref int ip) { if (nor && o.pared) o.baja = Salto(nor, um, ip++); D.Pon(n, x, h, o); }
        private void Piso()
        {
            int ip = 0; bool at = D.modo == D.atraccion; double W = D.W, uc = D.Hace(D.cambia), um = D.Hace(D.moneda), e = D.e, B = D.y0 + 2 - D.pie * e, ba = D.suena ? 1 : .35, br = 1 + .035 * D.golpe; bool nor = D.modo == D.normal;
            Pone(I.tumba, 92, 96, new() { lejos = true, sombra = 0 }, nor, um, ref ip);
            Pone(I.iglesia, 226, 156, new() { lejos = true, pared = true, sombra = 0 }, nor, um, ref ip); D.Foco(.5, .80, 26, C(255, 176, 70), .5, D.vela);
            Pone(I.tumba, 402, 86, new() { lejos = true, voltea = true, pared = true, sombra = 0 }, nor, um, ref ip);
            Pone(I.tumba, 1218, 96, new() { lejos = true, voltea = true, sombra = 0 }, nor, um, ref ip);
            Pone(I.florero, 326, 84, new() { sombra = 0 }, nor, um, ref ip); Pone(I.florero, 588, 92, new() { pared = true, sombra = 0 }, nor, um, ref ip);
            Pone(I.altar, AX, AH, new() { sombra = 0, pared = true }, nor, um, ref ip); Pone(I.florero, 1166, 88, new() { voltea = true, sombra = 0 }, nor, um, ref ip);
            Pone(I.charro, 694, 144, new() { sombra = 0, giro = Vai(ba, 0), sy = br, pared = true }, nor, um, ref ip);
            Pone(I.catrina, 818, 154, new() { sombra = 0, giro = Vai(ba, 1.8), sy = br, pared = true }, nor, um, ref ip);
            Pone(I.copal, 500, 64, new() { sombra = 0, pared = true }, nor, um, ref ip); Pone(I.pan, 446, 32, new() { sombra = 0 }, nor, um, ref ip);
            D.Fila();
            if (D.modo != D.normal)
            {
                // el humo del copal sube y se deshace
                for (int i = 0; i < 5; i++) { double u = D.Mod(D.t * .20 + i / 5.0, 1), x = 500 + (14 * Math.Sin(u * 5 + D.t * .5) * u + 30 * D.viento * u * u) * e, y = B - (54 + 104 * u) * e; D.Sp(I.humo, x, y, new() { h = (20 + 46 * u) * e, al = .55 * Math.Sin(D.PI * Math.Min(1, u * 1.05 + .02)), giro = i + u * 1.5 }); }
                D.Luz(500, B - 50 * e, 18 * e, C(255, 120, 40), .5 * D.Late(D.vela, 1));
                // calaveritas del piso: bailan
                for (int i = 0; i < 4; i++) { double x = CALX[i], h = CALH[i], f = CALF[i], y = B - (h * .48 + (D.suena ? 9 * Math.Abs(Math.Sin(D.t * 3.1 + f)) * (.3 + .7 * D.golpe) : 0)) * e; Cala(CALV[i], x, y, h * e, new() { giro = .12 * ba * Math.Sin(D.t * 3.1 + f) }); }
                // veladoras sueltas en el camino, siempre prendidas: cada una con su banda
                for (int i = 0; i < 7; i++)
                {
                    double x = VEX[i], h = VEH[i], o = D.Ola(uc, x / W, .62, .10); D.Sp(i % 2 != 0 ? I.veladora2 : I.veladora, x, B + 1, new() { h = h * e, ay = .96 });
                    double y = B - h * .80 * e, k = Flama(x, y, (19 + 9 * o) * e, i); D.Luz(x, y - 7 * e, (17 + 12 * o) * e, C(255, 176, 74), .62 * k);
                }
                // el altar: las veladoras que ya prendieron las monedas
                int nv = Velas(), n = Prendidas(), nueva = um < 900 && D.Veces(D.moneda) <= 6 ? ORDEN[n - 1] : -1; bool todas = D.Veces(D.moneda) > 6;
                for (int i = 0; i < nv; i++)
                {
                    int j = Array.IndexOf(ORDEN, i); if (j >= n) continue; bool nu = i == nueva; double q = nu ? D.Sv((um - .55) / .35) : 1; if (q <= 0) continue;
                    double c = nu ? Math.Max(0, 1 - (um - .55) / 1.6) : todas ? Math.Max(0, 1 - um / 1.8) : 0, ol = D.Ola(uc, VX[i] / W, .62, .10), k = Flama(VX[i], VY[i], (15 + 15 * c + 7 * ol) * e * q, i + 3);
                    D.Luz(VX[i], VY[i] - 6 * e, (15 + 46 * c + 8 * ol) * e, C(255, 180, 80), (.55 * k + .5 * c) * q);
                }
                if (um > .5 && um < 2.4) D.Luz(AX, B - AH * .45 * e, 118 * e, C(255, 170, 70), .65 * Math.Sin(D.PI * D.Sv((um - .5) / 1.9)), 88 * e);
                // la chispa que sale de la portada y la prende
                double[] P = D.portada;
                if (um < 3 && nv > 0 && P != null)
                {
                    int m = nueva < 0 ? 1 : nueva; double px = VX[m], py = VY[m], x0 = P[0] + P[2] * .55, y0 = D.modo == D.extendido ? D.y0 - 6 : P[1] + P[2] * .35, k = D.Sv(um / .6);
                    if (um < .75) for (int i = 9; i >= 0; i--)
                    {
                        double q = Math.Max(0, k - i * .032), x = D.Mez(x0, px, q), y = D.Mez(y0, py - 6 * e, q) - 150 * e * Math.Sin(D.PI * q), f = D.Lim((.75 - um) * 7);
                        D.Luz(x, y, (i != 0 ? 24 - 1.8 * i : 38) * (.6 + .4 * e), i < 3 ? C(255, 236, 170) : C(255, 170, 60), (1 - .09 * i) * f);
                        if (i % 2 != 0) D.Vuelta(I.petalo0, 4, um * 3 + i * .3, x + 7 * Math.Sin(i * 3 + um * 9), y + 9 * Math.Cos(i * 2 + um * 7) + 3 * i, new() { h = (17 - i * .6) * (.5 + .5 * e), giro = i + um * 5, al = f });
                    }
                    Llueven(px, py - 8 * e, um - .55, new() { n = 18, v = 250 * e + 40, tam = (13 * (.5 + .5 * e), 23 * (.5 + .5 * e)), dur = 2.4, abre = 210, sem = D.Veces(D.moneda) * 7, piso = D.y0 - (at ? 6 : 18) });
                }
            }
            D.Suelo(I.suelo, new() { n = 2, alto = .95 });
            // el camino se ilumina de lado a lado
            if (uc < 2.9)
            {
                double p = uc * .62 - .10, f2 = D.Lim((2.9 - uc) * 1.6); bool nm = D.modo == D.normal; D.Luz(p * W, B - 2 * e, (nm ? 70 : 118), C(255, 190, 80), .95 * f2, nm ? 20 : 44 * e);
                for (int i = 0; i < 8; i++) { double k = (i + .5) / 8, q = p - k; if (q > -.02) D.Luz(k * W, B + (nm ? 0 : 4 * e), nm ? 70 : 92, C(255, 150, 40), .75 * f2 * Math.Min(1, (q + .02) * 8) * Math.Exp(-q * 1.9), nm ? 9 : 19 * e); }
                int NP = nm ? 34 : 58;
                for (int i = 0; i < NP; i++) { double k = (i + .5) / NP, u = (uc - (k + .10) / .62) / (1 + .35 * D.Az(i * 3.3 + 5)); if (u > 0 && u < 1.1) { double s = i * 3.3, x = k * W + (D.Az(s) - .4) * 110 * u, y = B - 6 * e - (170 + 170 * D.Az(s + 1)) * (nm ? .22 : e) * u * (1 - u / 1.12) * 1.9; D.Vuelta(I.petalo0, 4, u * 2 + D.Az(s), x, y, new() { h = (nm ? 12 : 20) + (nm ? 6 : 11) * D.Az(s + 2), giro = u * 4 + s, al = D.Lim((1.1 - u) * 3) }); } }
            }
        }
        private static void Brota(double x, double y, double k, double[] P, double hx, double hy, bool ex)
        {
            if (nB >= BX.Length) return; BX[nB] = P[0] + x * hx * (ex && x > .4 ? .90 : 1); BY[nB] = P[1] + y * hy * (ex && x > .4 && y > 0 ? .80 : 1); BK[nB] = k; nB++;
        }
        // cempasuchiles que brotan alrededor de la portada: salen, abren, se quedan y sueltan sus petalos
        internal override void Delante()
        {
            if (D.modo == D.normal) Prenden(D.Hace(D.moneda)); double u = D.Hace(D.elige); double[] P = D.portada; if (u > 3.6 || P == null) return;
            bool ex = D.modo == D.extendido, nor = D.modo == D.normal; double hx = ex ? 131 : nor ? 104 : 262, hy = ex ? 95 : nor ? 100 : 212, t0 = nor ? 28 : ex ? 33 : 55; nB = 0;
            // ramos en las esquinas y flores salteadas en las orillas, unas grandes y otras chicas
            int sem = D.Veces(D.elige) * 7; double[] E = nor ? ESQ2 : ESQ4;
            for (int c = 0; c < E.Length; c += 2)
            {
                double sx = E[c], sy = E[c + 1], m = ex && sx > 0 ? .55 : 1;
                for (int j = 0; j < RAMO.Length; j += 3) Brota(sx * (1 - RAMO[j] * (ex ? 1.1 : 1)), sy * (1 - RAMO[j + 1] * (ex ? 1.1 : 1)), RAMO[j + 2] * m, P, hx, hy, ex);
            }
            int F = ex ? 3 : nor ? 2 : 4;
            for (int i = 0; i < F; i++) { double x = -.52 + 1.04 * (i + .5 + .5 * (D.Az(sem + i) - .5)) / F; Brota(x, -1 + .03 * D.Az(sem + i + 3), .55 + .55 * D.Az(sem + i + 5), P, hx, hy, ex); if (!nor) Brota(x + .12, 1 - .03 * D.Az(sem + i + 4), .55 + .5 * D.Az(sem + i + 6), P, hx, hy, ex); }
            for (int i = 0; i < 2; i++) { double y = -.32 + .62 * i + .2 * (D.Az(sem + i + 9) - .5); Brota(-1, y, .75 + .35 * D.Az(sem + i), P, hx, hy, ex); Brota(1, y + .1, (ex ? .5 : .8) + .2 * D.Az(sem + i + 2), P, hx, hy, ex); }
            // primero las ramitas, luego las flores
            for (int i = 0; i < nB; i++)
            {
                double x = BX[i], y = BY[i]; if (i % 3 != 0 || ex && x > P[0] + 60) continue; double k = D.Sv((u - .05 - .012 * i) / .4) * D.Lim((3.15 - u) / .4);
                if (k > 0) D.Sp(I.ramita, x, y, new() { h = t0 * 1.05 * k, ay = .72, giro = Math.Atan2(x - P[0], -(y - P[1]) * 1.2) + .3 * (D.Az(i) - .5), al = Math.Min(1, k * 3) });
            }
            for (int i = 0; i < nB; i++)
            {
                double x = BX[i], y = BY[i], k = BK[i], s = i * 2.7 + D.Veces(D.elige), r = u - .06 * ((i * 7) % nB) * .55; if (r <= 0) continue;
                double q = r / .55, cr = q < 1 ? 1 - Math.Pow(1 - q, 3) * Math.Cos(q * 5) : 1, fin = D.Lim((3.0 + .02 * i - u) / .5), h = t0 * k * (.82 + .4 * D.Az(s)) * cr * (.25 + .75 * fin); if (fin <= 0) continue;
                D.Sp(q < .45 ? I.boton : FL[i % 3], x + 4 * (D.Az(s + 1) - .5), y + 4 * (D.Az(s + 2) - .5), new() { h = h, giro = (D.Az(s + 3) - .5) * 2 + .5 * (1 - Math.Min(1, q)), al = Math.Min(1, r * 8) * Math.Min(1, fin * 2) });
                if (u > 2.5 && i % 3 < 2) { double v = u - 2.55, f = s; if (v > 0) D.Vuelta(I.petalo0, 4, v * 1.6 + D.Az(f), x + (D.Az(f + 1) - .5) * 70 * v + 10 * Math.Sin(v * 5 + f), y + 20 * v + 120 * v * v * (ex ? .35 : 1), new() { h = (ex || nor ? 14 : 24), al = D.Lim((3.55 - u) * 2) }); }
            }
        }
        // lo muy propio: una monarca se posa en BUSCAR y otra donde se escribe; flores cosidas en las esquinas
        private static void Mo(double x, double y, double s, double f) { D.Sp(MONA[(int)Math.Floor(D.Mod(D.t * (D.Mod(D.t + f, 7) < 1.2 ? 1.6 : .42) + f, 1) * 6) % 6], x, y, new() { h = s, giro = .25 + .05 * Math.Sin(D.t + f) }); }
        private static void Flor(int n, double x, double y, double h, double giro = double.NaN) { D.Sp(n, x, y, new() { h = h, giro = giro }); }
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.lista && b + h < 880) D.Tira(I.flecos, a + 10, b + h - 0.9, w - 20, 21.6);
            if (t == D.boton) { if (a < 500) Mo(a + w - 16, b + 1, 32, 0); }
            else if (t == D.buscar) { Flor(I.flor, a + w - 8, b + 4, 42, .3); Flor(I.flor2, a + w - 34, b + 1, 30, 1); Mo(a + w - 62, b - 8, 34, 2); }
            else if (t == D.lista) { double q = D.hojas ? 8 : 0; Flor(I.flor, a + w - 4, b + 2 + q, 44, .5); Flor(I.flor2, a + w - 32, b - 4 + q, 32); Flor(I.flor, a + 4, b + h - 2, 40, 1); Flor(I.flor2, a + 30, b + h + 4, 28); }
            else if (t == D.panel) { Flor(I.flor, a + w - 2, b + 2, 36, .4); Flor(I.flor2, a + 2, b + h, 32, .9); }
            else if (t == D.barra)
            {
                if (D.modo == D.normal && D.ocupada) D.Estalla(PETALO, 1196, b + 26, D.Hace(D.moneda), new() { cuadros = 4, n = 24, v = 300, g = 430, abre = 176, dur = 1.6, tam = (12, 20), sem = D.Veces(D.moneda) * 5 });   // (sin lugar para las veladoras)
                double y = b - 6; for (int s = 0; s < 2; s++) { double x = s == 1 ? D.W : 0, d = s == 1 ? -1 : 1; double p = s == 0 ? D.pegado : 0; Flor(I.flor2, x + d * (34 - 24 * p), y + 2 + 13 * p, 34, d * .8); Flor(I.flor, x + d * 6, y, 46, d * .4); }
            }
        }
        // en la pared: una monarca posada en la esquina del disco elegido; si se mueve la eleccion, vuela y se vuelve a posar
        internal override void Elegido(double a, double b, double m)
        {
            if (m < 1.3) { double k = m / 1.3; D.Vuelta(I.monarca0, 6, m * 3.2, a + 10 + 30 * Math.Sin(k * D.PI * 2), b + 4 - 34 * Math.Sin(D.PI * k), new() { h = 52, giro = .5 * Math.Sin(k * 8) }); }
            else D.Sp(MONB[(int)Math.Floor(D.Mod(D.t * .38, 1) * 6)], a + 12, b + 6, new() { h = 50, giro = -.35 + .05 * Math.Sin(D.t * 1.2) });
        }
    }
}
