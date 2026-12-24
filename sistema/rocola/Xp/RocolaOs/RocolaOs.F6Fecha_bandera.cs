// LAS FECHAS NUEVAS: EL DIA DE LA BANDERA (Pruebas/Fechas60/maqueta/f/bandera.js). Gala en la plaza: rasos tricolores en su galeria de oro. La moneda: redobla el tambor
// y levantan el vuelo las palomas. Elegir: baja la escarapela y condecora la portada. Cambia la cancion: dos palomas cruzan con un liston tricolor y las banderas
// saludan. La musica: cada banda ondea su bandera.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_bandera : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "bandera"; } }
        internal F6Fecha_bandera()
        {
            pie = 28; nombre = "Día de la Bandera"; dias = "24 de febrero"; aurora = new[] { C(20, 160, 84), C(250, 246, 236), C(222, 36, 58), C(255, 206, 112) };
            arriba = new RocolaOsF6Viste { img = I.liston, alto = 25, sube = .56, en = En(barra: .84, buscar: .56, panel: .54, lista: .80, boton: .56, tarjeta: .46, pastilla: .42, marco: .72, casilla: .44, cubo: .92, letras: .50) };
            abajo = new RocolaOsF6Viste { img = I.canelon, alto = 42, sube = .05, en = En(buscar: .44, letras: .56, boton: .42, lista: .60, panel: .46, cubo: .78) };
            esquina = new RocolaOsF6Viste { img = I.ramita, tam = 50, ax = .07, ay = .07, en = En(lista: 1, panel: .84, buscar: .60, tarjeta: .48, letras: .48) };
            gorro = new RocolaOsF6Gorro { img = I.chaco, alto = 1.30, dy = .52, giro = .06 };
            onda = new uint[] { 0x17a85a, 0xfbf6ea, 0xee2f4a };
            cabeza = new RocolaOsF6Cabeza { img = I.escarapela, alto = 32, dy = -1, rueda = true, luz = C(255, 226, 150) };
        }
        internal override void Ajusta() { arriba.sube = D.modo == D.buscador ? .34 : .56; }

        private static readonly uint[] CHISPA = { C(255, 220, 130), C(255, 248, 230) };
        private static readonly double[] J = { 8, 324, 640, 956, 1272 }, EST_X = { 166, 482 };
        private static readonly double[] UNO = { 1 }, MENOS = { -1 }, DOS = { -1, 1 };
        private static readonly double[] BX = { 88, 262, 944, 1116 }; private static readonly int[] BI = { 0, 2, 3, 5 };
        private static readonly double[] LX = { 372, 908, 36, 1244 }, LH = { 92, 92, 118, 118 };
        private static readonly double[] QX = { 548, 580, 700, 736, 470 };

        private static double Redoble(double u) { return u < 0 || u > 2.1 ? 0 : Math.Pow(1 - u / 2.1, .5); }

        // el brillo del oro pulido recorre cada barandal con la moneda
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            double u = D.Hace(D.moneda);
            // en la pared las palomas salen de la pastilla de los creditos y cruzan el hueco de la barra
            if (t == D.barra && D.modo == D.normal && u < 2.6) for (int i = 0; i < 6; i++) { double v = u - .13 * i; if (v <= 0) continue; double X = 1000 - (250 + 60 * D.Az(i + 3)) * v, Y = b + 52 - 16 * D.Az(i) + 10 * Math.Sin(v * 4 + i * 2) - 10 * (i % 3), al = D.Lim(v * 6) * D.Lim((X - 470) / 90); if (al > .02) Paloma(X, Y, 30 + 10 * D.Az(i + 7), i * .29, true, .06, al); }
            if (u < 1.5 && w > 90 && t != D.casilla && t != D.lente) { double p = D.Sv(u / 1.3), W = t == D.barra ? D.W : w, A = t == D.barra ? 0 : a; D.Luz(A + W * p, b, Math.Min(100, W * .2), C(255, 226, 150), .95 * Math.Sin(Math.PI * D.Lim(u / 1.5)), 13); }
        }
        // una bandera en su asta: (x,b) el pie, H el alto del asta, h el de la tela; cada quien ondea a su paso y saluda (se inclina) cuando le toca
        private static void Band(double x, double b, double H, double h, int i, double saluda, int asta = -1)
        {
            double um = D.Hace(D.moneda); bool v = false; double k = D.suena ? D.b[i % 8] : .25, g = saluda * (v ? -1 : 1), n = D.Reloj(i, .85 + .5 * D.viento + .10 * (i % 3)) + i * .37 + 1.8 * (D.Veces(D.moneda) - Math.Exp(-um * 1.1)) + .10 * k * Math.Sin(D.t * 2.2 + i), dx = v ? -1 : 1;
            D.Sp(asta < 0 ? I.astita : asta, x, b, new O { h = H, ay = 1, giro = g }); double p = asta >= 0 ? .115 : .075, X = x + Math.Sin(g) * H * (1 - p) + dx * .8, Y = b - Math.Cos(g) * H * (1 - p);
            D.Vuelta(I.bandera0, 8, n, X, Y, new O { funde = true, h = h * (1 + .07 * k), ax = .038, ay = .10, voltea = v, giro = g + (v ? -1 : 1) * (.02 * D.Racha(x) - .05 * k) });
        }
        private static void Paloma(double x, double y, double h, double f, bool voltea, double giro = 0, double al = 1)
        { D.Sp(I.paloma0 + (int)Math.Floor(D.Mod(D.t * 2.6 + f, 1) * 6), x, y, new O { h = h, voltea = voltea, giro = giro, al = al, crudo = true }); }

        private static double Pasa(double x) { double uc = D.Hace(D.cambia), d = uc * 560 - x - 60; return uc < 4 && d > 0 && d < 620 ? Math.Exp(-d / 190) * Math.Sin(d * .035) : 0; }

        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .84, W = D.W, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), ue = D.Hace(D.elige), y0 = at ? 14 : 12;
            double vib = um < 2.2 ? Math.Exp(-um * 1.6) * Math.Sin(D.t * 34) : 0;
            // estandartes detras de los rasos
            for (int k = 0; k < 2; k++) for (int q = 0; q < 2; q++)
            {
                double l = q == 0 ? (at ? 56 : 104) : (at ? 48 : 92), h = q == 0 ? 168 : 150, X = EST_X[q]; int i = k == 1 ? 7 - q * 2 : q * 2; double b = D.suena ? D.b[i] : .2;
                D.Cuelga(I.banderola, k == 1 ? W - X : X, 2, l, new O { h = h * e, hilo = 0, ay = .03, fase = X * .02 + k * 2, amp = .022 + .05 * b, gira = 1.1, giro = .10 * Pasa(k == 1 ? W - X : X) });
            }
            // los rasos: cada uno respira solo y la ola del cambio los infla al pasar
            for (int i = 0; i < 4; i++) { double c = (J[i] + J[i + 1]) / 2, w = J[i + 1] - J[i] + 10, p = Pasa(c); D.Sp(I.swag, c, y0 - 2, new O { w = w, ay = .055, sx = 1 - .012 * Math.Sin(D.t * .7 + i), sy = (at ? .80 : .70) * (1 + .035 * Math.Sin(D.t * .9 + i * 1.9) * (1 + D.viento) + .03 * D.golpe + .16 * p) + .006 * vib }); }
            for (int k = 0; k < 2; k++) D.Sp(I.cornisa, k == 1 ? W - W / 4 - 1 : W / 4 + 1, -3, new O { w = W / 2 + 4, ay = 0, sy = at ? .80 : .72, voltea = k == 1 });
            // borlas y escarapelas en cada amarre
            for (int i = 0; i < 5; i++) if (i != 2) foreach (double s in i == 0 ? UNO : (i == 4 ? MENOS : DOS))
                D.Cuelga(I.borla, J[i] + s * (i % 4 != 0 ? 30 : 20), y0 + 4, at ? 14 : 10, new O { h = (i % 4 != 0 ? 86 : 104) * e, ay = .04, hilo = 0xe0a63a, gr = 3, fase = i + s * .7, amp = .05 + (D.suena ? .10 * D.b[i + 2] : 0) + .2 * Math.Abs(Pasa(J[i])), gira = 1.2 });
            for (int i = 1; i < 4; i += 2) D.Sp(I.escarapela, J[i], y0 + 13 * e, new O { h = 78 * e, giro = .10 * Math.Sin(D.t * .7 + i) + (i == 1 ? 1 : -1) * (uc < 2.4 ? 6.283 * D.Sv(uc / 2.4) : 0) });
            // la grande del centro, con sus colas
            double yc = y0 - D.lisAlza * D.lis; D.Sp(I.colas, W / 2, yc + 24 * e, new O { h = 128 * e, ay = 0, giro = .035 * Math.Sin(D.t * .9) + .02 * D.Racha(W / 2) + .10 * Pasa(W / 2), sx = 1 + .03 * Math.Sin(D.t * 1.3) });
            D.Sp(I.escarapela, W / 2, yc + 22 * e, new O { h = (124 + 5 * D.golpe) * e * (ue < 1.8 ? .35 + .65 * D.Sv((ue - .7) / 1.1) : 1), giro = .06 * Math.Sin(D.t * .6) });
            D.Luz(W / 2, yc + 22 * e, 22 * e, C(255, 226, 150), .35 + .4 * D.golpe);
        }
        // la escarapela que condecora: sale del centro de arriba, viene dando vueltas y se prende en la esquina de la portada
        private static void Condecora(double x0, double y0, double x, double y, double h, double u, double dur = 5)
        {
            if (u < 0 || u > dur) return;
            double k = D.Sv(u / .95), X = D.Mez(x0, x, k), Y = D.Mez(y0, y, k) - 70 * Math.Sin(Math.PI * k), v = u - .95, pr = v > 0 ? 1 + .28 * Math.Exp(-v * 6) * Math.Cos(v * 22) : 1.25 - .25 * k, al = D.Lim((dur - u) / .5), c = Math.Cos(k * Math.PI * 4);
            if (v > 0) { D.Sp(I.colas, X, Y + h * .10, new O { h = h * 1.12, ay = 0, giro = .05 * Math.Sin(D.t * 1.4) + .5 * Math.Exp(-v * 3) * Math.Sin(v * 9), al = al }); if (v < .9) D.Sp(I.aro, X, Y, new O { h = h * (1 + 1.25 * v), al = .9 * (1 - v / .9), suma = true, crudo = true }); }
            D.Sp(I.escarapela, X, Y, new O { h = h * pr, sx = v > 0 ? 1 : Math.Max(.12, Math.Abs(c)), al = al });
            if (v > 0 && v < 1.2) D.Luz(X, Y, h * .8, C(255, 236, 180), .8 * (1 - v / 1.2));
        }
        internal override void Delante()
        {
            double u = D.Hace(D.elige);
            if (u < 5) { if (D.modo == D.atraccion && D.cu != null) Condecora(640, 40, D.cu[0] + D.cu[2] - 20, D.cu[1] + 36, 88, u); else if (D.modo == D.extendido) Condecora(640, 36, 60, 812, 78, u); }
        }
        // el liston que llevan dos palomas
        private static void Lleva(double uc, double y, double L, double h, double al = 1)
        {
            double p = uc / 4.2; if (p < 0 || p > 1) return;
            double X = D.Mez(-60, D.W + L + 120, p), Y = y + 10 * Math.Sin(uc * 2.6);
            D.Ondea(I.cinta, X - L - h * .6, Y - L * .58 / 6.2 / 2 - h * .02, L, new O { amp = h * .13, n = 16, al = al });
            Paloma(X + h * .20, Y - h * .34, h, 0, false, -.05, al); Paloma(X - L * .52, Y - h * .52 + h * .13 * Math.Sin(D.t * 1.15 + 3.5), h * .92, .4, false, -.05, al);
        }
        internal override void Vuela()
        {
            double uc = D.Hace(D.cambia); D.Chispas(new() { n = 3, c = CHISPA, r = 22 });
            if (uc < 4.3) { if (D.modo == D.atraccion) Lleva(uc, 292, 430, 64); else if (D.modo == D.extendido) Lleva(uc, 572, 380, 58); else Lleva(uc, D.y0 - 22, 250, 44, 1.8); }
        }
        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .60 * q); D.pie = p * e / D.e; }
            Plaza(); D.e = e; D.pie = p;
        }
        private static double Sal(double x) { double uc = D.Hace(D.cambia), d = uc * (D.W + 490) / 4.2 - 60 - x, v = (d - 60) / 120; return uc < 4.3 ? .34 * Math.Exp(-(v * v)) : 0; }
        private void Plaza()
        {
            bool at = D.modo == D.atraccion; double W = D.W, e = D.e, y0 = D.y0, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), re = Redoble(um), pie = y0 + 2 - D.pie * e;
            if (D.modo == D.normal)
            {
                D.Pon(I.laurelito, 0, 1, new() { pared = true, al = 1 }); D.Pon(I.tambor, 0, 1, new() { pared = true, al = 1 }); D.Pon(I.farola, 0, 1, new() { pared = true, al = 0 });
                D.Pon(I.farola, 0, 1, new() { pared = true, al = 1 }); D.Pon(I.farola, 0, 1, new() { pared = true, al = 0 }); D.Pon(I.tambor, 0, 1, new() { pared = true, al = 1 }); D.Pon(I.laurelito, 0, 1, new() { pared = true, al = 1 });
                D.Fila();
                double sa = uc < 3 ? .3 * Math.Sin(uc * 4) * Math.Exp(-uc) : 0; Band(417, y0 + 1, 42, 17, 1, sa); Band(833, y0 + 1, 42, 17, 4, sa); return;
            }
            D.Pon(I.palacio, 640, 106, new() { lejos = true, sombra = 0 }); D.Pon(I.farola, 430, 156, new() { sombra = 0 }); D.Pon(I.farola, 850, 156, new() { sombra = 0, voltea = true }); D.Fila();
            for (int i = 0; i < 4; i++) D.Sp(I.laurelito, LX[i], pie, new O { h = LH[i] * e, ay = 1 });
            for (int j = 0; j < 2; j++)
            {
                double x = j == 0 ? 430 : 850; RocolaOsF6Punto[] P = D.Puntos(I.farola);
                for (int i = 0; i < P.Length; i++) { double h = 156 * e, w = h * 1.9 / 3.9; D.Luz(x + (P[i][0] - .5) * w, pie - (1 - P[i][1]) * h, (21 + 5 * D.golpe) * e, C(255, 214, 140), .66); }
            }
            // las banderas: tres de cada lado y la grande en medio de la plaza
            for (int j = 0; j < 4; j++) Band(BX[j], pie + 1, 124 * e, 64 * e, BI[j], Sal(BX[j]));
            D.Sp(I.pedestal, 640, pie + 2, new O { h = 40 * e, ay = 1 }); Band(640, pie - 35 * e, (at ? 133 : 152) * e, (at ? 76 : 82) * e, 6, 0, I.asta);
            D.Sp(I.valla, 526, pie + 3, new O { h = 38 * e, ay = 1 }); D.Sp(I.valla, 754, pie + 3, new O { h = 38 * e, ay = 1, voltea = true });
            D.Suelo(I.grada, new() { n = 2, sobra = 4, alto = .80 });
            // las palomas del piso: picotean y se van con el redoble; luego regresan
            for (int i = 0; i < 5; i++) { double x = QX[i], v = um < 900 ? D.Lim((um - 4.5 - i * .25) * 1.6) : 1, pk = Math.Max(0, Math.Sin(D.t * .9 + i * 2.1) - .72) * 3.2; if (um < .12 + .05 * i || v > 0) D.Sp(I.palomaq, x, (at ? y0 - 21 * e : y0 - 2) + (i % 2) * 4 * e, new O { h = 27 * e, ay = 1, voltea = i % 2 == 0, giro = (i % 2 == 0 ? -1 : 1) * .55 * pk, al = um < .2 ? 1 : v }); }
            // las palomas de la plaza levantan el vuelo con el redoble y se van a los dos lados, por delante de todo
            if (um < 3.4) for (int i = 0; i < 14; i++)
            {
                double s = i % 2 != 0 ? 1 : -1, v = um - .10 - .07 * i * (.6 + .5 * D.Az(i * 3.3)); if (v < 0) continue;
                double X = 640 + s * (30 + 90 * D.Az(i)) + s * (120 + 230 * D.Az(i + 4)) * v * (.7 + .75 * v), Y = D.y0 - 26 * e - (118 * D.Az(i + 9) + 44) * e * (1 - Math.Exp(-v * 2.4)) + 9 * Math.Sin(v * 5 + i) * e, al = D.Lim(v * 7) * D.Lim((3.3 - um) / .5) * D.Z(X, Y - 10, 14);
                if (al > .02 && X > -60 && X < W + 60) Paloma(X, Y, (58 + 30 * D.Az(i + 2)) * e * (.80 + .10 * v), i * .31, s < 0, -s * .16 * Math.Exp(-v * 1.2), al);
            }
            // al frente, sobre la grada: el tambor con sus baquetas y la corneta
            double y = at ? y0 - 19 * e : y0 - 4, k = e * (at ? 1 : 1.05), tx = 186, ty = y, bo = re > 0 ? 1.6 * Math.Abs(Math.Sin(um * 38)) * re : 1.6 * D.golpe;
            D.Sombra(tx, y - 2, 104 * k, .7); D.Sp(I.tambor, tx, y + 3 - bo, new O { h = 84 * k, ay = 1, sy = 1 + .03 * bo / 1.6 });
            for (int s = -1; s <= 1; s += 2) { double g = re > 0 ? .55 * re * Math.Abs(Math.Sin(um * 19 + (s > 0 ? 1.57 : 0))) : .30 * D.golpe * (s > 0 ? 1 : .4) + .05 * Math.Sin(D.t * 1.1 + s); D.Sp(I.baqueta, tx + s * 46 * k, ty - (98 + bo) * k, new O { h = 70 * k, ay = .12, giro = s * (1.02 + g) }); }
            if (re > 0) D.Luz(tx, y - 66 * k, (34 + 30 * re) * k, C(255, 232, 170), .55 * re);
            D.Sombra(1064, y - 2, 120 * k, .7); D.Sp(I.corneta, 1064, y + 4 - .8 * D.golpe, new O { h = 80 * k, ay = 1 });
            if (uc < 1.6) { double l = Math.Sin(Math.PI * uc / 1.6); D.Luz(1064 + 60 * k, y - 58 * k, (30 + 34 * l) * k, C(255, 226, 150), .9 * l); }
        }
        // la escarapela prendida en la esquina del marco: da su vuelta al mover y otra mas grande al pedir
        internal override void Elegido(double a, double b, double m)
        {
            double u = D.Hace(D.elige), k = m < 1 ? 6.283 * D.Sv(m) : 0, r = u < 1.3 ? 1 + .8 * Math.Sin(Math.PI * u / 1.3) : 1;
            D.Sp(I.colas, a + 14, b + 12, new O { h = 62, ay = 0, giro = .10 + .05 * Math.Sin(D.t * 1.5) + .35 * Math.Max(0, 1 - m / 1.4) * Math.Sin(m * 11) });
            if (u < 1.2) D.Sp(I.aro, a + 14, b + 12, new O { h = 50 + 190 * u, al = .9 * (1 - u / 1.2), suma = true, crudo = true });
            D.Sp(I.escarapela, a + 14, b + 12, new O { h = 50 * r, giro = k + (u < 1.3 ? 6.283 * D.Sv(u / 1.3) : 0) });
        }
    }
}
