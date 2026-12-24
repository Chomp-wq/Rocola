// LAS FECHAS NUEVAS: EL DIA DE LA MUJER (Pruebas/Fechas60/maqueta/f/mujer.js). La moneda: se abren flores por toda la guirnalda, de en medio hacia los lados. Elegir: de
// atras de la portada salen flores que dibujan en el cielo el simbolo de la mujer. Cambia la cancion: la jacaranda suelta sus flores. La musica: cada mata de lavanda
// se mece con su parte del sonido, de los graves a los agudos.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_mujer : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "mujer"; } }
        internal F6Fecha_mujer()
        {
            pie = 11; nombre = "Día de la Mujer"; dias = "8 de marzo"; aurora = new[] { C(160, 110, 255), C(206, 150, 255), C(120, 190, 140), C(236, 226, 255) };
            // en la maqueta la escala de la barra pregunta por DECO.modo, que no existe: siempre es .72
            arriba = new RocolaOsF6Viste { img = I.jacacap, alto = 37, sube = .68, en = En(barra: .72, buscar: .62, panel: .56, lista: .76, boton: .60, tarjeta: .60, pastilla: .40, marco: .80, casilla: .47, cubo: 1.22, letras: .48) };
            abajo = new RocolaOsF6Viste { img = I.jacabajo, alto = 34, sube = .10, en = En(buscar: .5, letras: .40, boton: .46, lista: .62, panel: .48, cubo: 1.05) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 98, ax = .36, ay = .38, cuales = new[] { 0 }, en = En(lista: .95, panel: .80) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = .62, dy = .42 };
            onda = new uint[] { 0xa878ff, 0xefe6ff };
            cabeza = new RocolaOsF6Cabeza { img = I.blanca, alto = 30, dy = 0, luz = C(255, 226, 150) };
        }
        // la fila: [x, alto, imagen]; las matas de lavanda: [x, alto, imagen, banda]
        private static readonly double[] LX = { 194, 318, 508, 672, 812, 982, 1100 }, LH = { 88, 66, 92, 68, 94, 72, 90 };
        private static readonly int[] LI = { I.lavanda0, I.lavanda1, I.lavanda1, I.lavanda0, I.lavanda0, I.lavanda0, I.lavanda1 }, LB = { 0, 1, 2, 3, 4, 6, 7 };
        // el simbolo de la mujer en 34 puntos (aro, palo y travesano), con el aro de radio 1 y centro en 0,0
        private static readonly double[] VX = new double[34], VY = new double[34];
        static F6Fecha_mujer()
        {
            int n = 0;
            for (int i = 0; i < 20; i++) { VX[n] = Math.Sin(i / 10.0 * Math.PI); VY[n] = -Math.Cos(i / 10.0 * Math.PI); n++; }
            for (int i = 1; i <= 8; i++) { VX[n] = 0; VY[n] = 1 + 1.95 * i / 8; n++; }
            foreach (double x in new[] { -.78, -.52, -.26, .26, .52, .78 }) { VX[n] = x; VY[n] = 2.10; n++; }
        }
        // las flores de la moneda: [x, orilla de abajo de la guirnalda] medidas en la imagen de la rama (0 a 1)
        private static readonly double[] OX = { .045, .136, .227, .318, .409, .5, .591, .682, .773, .864, .955 }, OY = { .52, .73, .80, .76, .79, .91, .83, .75, .77, .74, .47 };
        private static readonly int[] FL = { I.blanca, I.violetaf, I.mimo }, FLOR = { I.flor0 }, SALEN = { I.blanca, I.flor2, I.mimo };
        private static readonly uint[] CHISPA = { C(214, 190, 255), C(246, 240, 255) };
        private static readonly double[] CM = { 1112, 1148, 1186 }, CQ = { 1, .84, .64 };

        // las flores que se abren con la moneda; se quedan 12 s y se cierran. d: que tan lejos de en medio (0 a 1)
        private static double Abre(double d)
        {
            double u = D.Hace(D.moneda) - .15 - .9 * d; if (u < 0 || u > 13) return 0; if (u > 12) return 1 - D.Sv(u - 12);
            return u < .55 ? D.Sv(u / .4 > 1 ? 1 : u / .4) * (1 + .30 * Math.Sin(D.PI * Math.Min(1, u / .55))) : 1;
        }
        private static double Sacude(double x) { double u = D.Hace(D.cambia) - .10 - .55 * Math.Abs(x / D.W - .5) * 2; return u < 0 || u > 3 ? 0 : Math.Exp(-u * 1.5); }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.barra) cabeza.alto = 28 * (1 + .30 * D.golpe);
            if (t == D.cubo) D.Sp(I.esquina, a - 3, b - 3, new O { h = 96 * (.86 + .14 * D.Sv(D.qui)), ax = .36, ay = .37, al = D.Sv(D.qui) });
            // al echar la moneda, las orillas tambien florecen
            if ((t == D.barra || t == D.letras || t == D.buscar) && D.Hace(D.moneda) < 14) { int n = (int)D.Round(w / 130); for (int i = 0; i < n; i++) { double u = (i + .5) / n, s = Abre(Math.Abs((a + w * u) / D.W - .5) * 2); if (s > .02) D.Sp(FL[i % 3], a + w * u, b + (t == D.barra && D.modo != D.extendido ? 2 : -3), new O { h = (t == D.barra ? 34 : 24) * s, giro = (1 - s) * 2 + i }); } }
        }
        private static void Cu(int n, double x, double y, double l, double h, double e, bool lu = false)
        {
            RocolaOsF6Amarre r = D.Cuelga(n, x, y, l, new O { h = h * e, hilo = 0xcdb6f2, fase = x * .013, amp = .05 + .40 * Sacude(x) });
            if (lu) D.Luz(r[0] - Math.Sin(r[2]) * h * .62 * e, r[1] + h * .68 * e, 26 * e, C(190, 150, 255), .42 * D.Late(D.vela, x));
        }
        internal override void Arriba()
        {
            double w = D.W / 2 + 10, e = D.modo == D.atraccion ? 1 : .86, uc = D.Hace(D.cambia); O A = new() { amp = 2.4 + 9 * Sacude(640), n = 14 };
            for (int k = 0; k < 2; k++) D.Ondea(I.rama, k == 1 ? D.W - w : 0, -70, w, A with { fase = k * 2, voltea = k == 1 });
            Cu(I.frasco, 108, 88, 40, 78, e, true); Cu(I.colgajo, 208, 84, 30, 100, e); Cu(I.dijev, 334, 96, 26, 100, e); Cu(I.frasco, 456, 84, 44, 78, e, true); Cu(I.frasco, 824, 84, 44, 78, e, true); Cu(I.dijev, 946, 96, 26, 100, e); Cu(I.colgajo, 1072, 84, 30, 100, e); Cu(I.frasco, 1172, 88, 40, 78, e, true);
            // en medio, el simbolo de la mujer hecho de flores
            double g = .016 * Math.Sin(D.t * 1.2) + .010 * D.viento * D.Racha(640) + .045 * Math.Exp(-uc * 1.1) * Math.Sin(uc * 5), um = D.Hace(D.moneda), pu = um < 2 ? 1 + .05 * Math.Exp(-um * 2.4) * Math.Sin(um * 9) : 1;
            if (um < 3) D.Luz(640, 78 * e, 120 * e, C(214, 180, 255), .6 * Math.Exp(-um * 1.1) * D.Lim(um * 6));
            D.Sp(I.corona, 640, -7, new O { h = 240 * e * pu * (1 - .40 * D.Sv(D.lis)), ay = 0, giro = g });
            // las flores que se abren con la moneda, por la orilla de abajo de la guirnalda y otras mas arriba
            if (um < 14) for (int k = 0; k < 2; k++) for (int i = 0; i < 19; i++)
            {
                bool ab = i < 11; double o0 = ab ? OX[i] : (OX[i - 11] + OX[i - 10]) / 2, o1 = ab ? OY[i] : (OY[i - 11] + OY[i - 10]) / 2 - .24, u = o0, x = k == 1 ? D.W - w * u : w * u, s = Abre(Math.Abs(x / D.W - .5) * 2);
                if (s < .02 || Math.Abs(x - 640) < 70 * e) continue;
                double y = -70 + o1 * w * .297 - (ab ? 16 : 0) + D.OlaY(u, A with { fase = k * 2 }), q = D.Az(i * 3.1 + k * 7);
                if (s > 1.02) D.Luz(x, y, 28, C(255, 240, 214), .9 * (s - 1) / .3);
                D.Sp(FL[(i + k) % 3], x, Math.Max(12, y), new O { h = (ab ? 42 + 10 * q : 32 + 8 * q) * s * e, giro = (1 - Math.Min(1, s)) * 2.4 + .12 * Math.Sin(D.t * 1.3 + i) + q });
            }
        }
        internal override void Vuela()
        {
            D.Cae(new() { s = FLOR, cuadros = 6, n = 14, tam = (18, 32), vel = 30, gira = .45, mece = 26, sem = 3 }); D.Chispas(new() { n = 4, c = CHISPA, r = 14 });
            // la jacaranda suelta sus flores
            double u = D.Hace(D.cambia);
            if (u < 4.4 && D.modo != D.normal) for (int i = 0; i < 52; i++)
            {
                double q = D.Az(i * 1.9 + D.Veces(D.cambia) * 13), x0 = D.W * (i + D.Az(i * 3.7)) / 52, v = u - .55 * Math.Abs(x0 / D.W - .5) * 2 - .9 * D.Az(i * 4.3); if (v < 0 || v > 3.2) continue;
                double fin = D.y0 - 8 + 18 * q * (D.modo == D.atraccion ? 1 : 0), y0 = 60 + 70 * D.Az(i * 2.3), y = Math.Min(fin, y0 + 30 * v + (D.modo == D.extendido ? 72 : 96) * v * v), x = x0 + (26 * Math.Sin(v * 2.4 + i) + 60 * D.viento * v) * D.Lim(v * 2), al = D.Lim(v * 8) * D.Lim((3.2 - v) * 1.6) * D.Z(x, Math.Min(y, D.y0 - 36), 46);
                if (al > .03) { double h = 26 + 20 * D.Az(i * 2.7); if (i % 5 == 2) D.Sp(I.mimo, x, y, new O { h = h * .95, al = al, giro = v * 1.6 * (q - .5) + i }); else D.Vuelta(I.flor0, 6, (y < fin ? v * (1.0 + .8 * q) : 1) + q, x, y, new O { h = h, al = al, giro = v * 1.2 * (q - .5) }); }
            }
        }
        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .56 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Jardin(); D.e = e; D.pie = p;
        }
        private void Jardin()
        {
            double[] P = D.portada; double u = D.Hace(D.elige); bool at = D.modo == D.atraccion;
            // las flores que salen de atras de la portada: vuelan al cielo libre de la derecha, dibujan el simbolo de la mujer, brillan y caen
            if (at || D.modo == D.extendido)
            {
                if (u < 5.4 && (P != null || !at))
                {
                    double L = P != null ? P[2] : 210, X = at ? P[0] : 210, T = at ? P[1] - L * .40 : D.y0 - 10, R0 = at ? 82 : 62, cy = at ? 338 : 352, cx = 1112, q = 1;
                    for (int m = 0; m < 3; m++) { cx = CM[m]; q = CQ[m]; if (D.Z(cx - R0 * q - 18, cy, 26) > .9 && D.Z(cx - R0 * q - 18, cy - R0 * q, 26) > .9) break; }
                    double R = R0 * q;
                    for (int i = 0; i < 34; i++)
                    {
                        double v = u - .10 - .028 * ((i * 7) % 34); if (v < 0) continue;
                        double k = D.Sv(v / 1.0), fx = u - 3.5 - .02 * ((i * 5) % 34), ca = Math.Max(0, fx), x1 = cx + VX[i] * R, y1 = cy + VY[i] * R * .92 + 3 * Math.Sin(D.t * 1.6 + i);
                        double x = D.Mez(X + (i % 2 != 0 ? 1 : -1) * L * .22 * D.Az(i * 3.3), x1, k) + (D.Az(i * 5.1) - .5) * 150 * Math.Sin(D.PI * k) + ca * 30 * (D.Az(i * 2.9) - .5), y = D.Mez(T, y1, k) - (at ? 150 : 120) * Math.Sin(D.PI * k) * (.7 + .6 * D.Az(i * 7.7)) + 130 * ca * ca;
                        double al = D.Lim(v * 6) * D.Lim((1.5 - ca) * 1.6) * (k > .97 && ca == 0 ? 1 : Math.Max(.0, D.Z(x, Math.Min(y, D.y0 - 40), 20))); if (al <= .03) continue;
                        double b = k >= 1 && ca == 0 ? .5 + .5 * Math.Sin(D.t * 5 - i * .55) : 0; D.Luz(x, y, (24 + 10 * b) * q, C(206, 160, 255), .55 * al * (.5 + .5 * k));
                        int tipo = i < 20 ? (i % 5 == 0 ? I.blanca : (i % 5 == 3 ? I.mimo : -1)) : (i < 28 ? (i % 4 == 3 ? I.mimo : -1) : (i % 3 == 0 ? I.blanca : -1));
                        double h = ((tipo == I.blanca ? 34 : 30) + 5 * b) * (.45 + .55 * D.Lim(v * 2)) * Math.Max(.72, q) * (at ? 1 : .84);
                        if (tipo >= 0) D.Sp(tipo, x, y, new O { h = h, al = al, giro = v * .9 + i, crudo = true });
                        else D.Vuelta(I.flor0, 6, k < 1 || ca != 0 ? v * 1.3 + D.Az(i) : .34, x, y, new O { h = h, al = al, giro = (1 - k) * 3 + i * .9, crudo = true });
                    }
                }
            }
            else
            {
                if (P != null) D.Estalla(SALEN, P[0], P[1] - P[2] * .42, u, new() { n = 16, v = 250, g = 430, tam = (24, 36), dur = 1.7, abre = 170, sem = D.Veces(D.elige) * 5 });
                // en la pared, al cambiar la cancion, las flores van cayendo sobre la barra por atras de los titulos
                double uc = D.Hace(D.cambia);
                if (uc < 4) for (int i = 0; i < 22; i++)
                {
                    double q = D.Az(i * 1.9 + D.Veces(D.cambia) * 13), v = uc - 1.1 * D.Az(i * 4.3); if (v < 0 || v > 2.6) continue;
                    double fin = D.y0 - 10 - 10 * q, y = Math.Min(fin, D.y0 - 84 + 20 * v + 70 * v * v), x = D.W * (i + D.Az(i * 3.7)) / 22 + 14 * Math.Sin(v * 2.4 + i) * (y < fin ? 1 : .3), al = D.Lim(v * 7) * D.Lim((2.6 - v) * 2);
                    if (i % 4 == 1) D.Sp(I.mimo, x, y, new O { h = 30, al = al, giro = q * 3 + (y < fin ? v : 0) }); else D.Vuelta(I.flor0, 6, (y < fin ? v * (1.2 + .8 * q) : 0) + q, x, y, new O { h = 28 + 12 * q, al = al, giro = q * 2 });
                }
            }
            // las jacarandas van aparte (su reflejo se veia como una franja suelta); se sacuden al soltar sus flores
            bool no = D.modo == D.normal; double PI_ = D.y0 + 2 - D.pie * D.e;
            if (!no) { Arbol(94, 182, false, PI_); Arbol(1186, 182, true, PI_); }
            if (!no) for (int i = 0; i < 7; i++)
            {
                double qx = LX[i], b = D.suena ? D.b[LB[i]] : .25, h = LH[i] * D.e * (1 + .10 * b), g = .05 * Math.Sin(D.t * 1.1 + i * 1.3) + .03 * D.viento * D.Racha(qx) + (D.suena ? .17 * b * Math.Sin(D.t * 2.6 + i * 1.1) : 0) + .20 * Sacude(qx) * Math.Sin(D.Hace(D.cambia) * 7 + i), y = PI_;
                D.Sombra(qx, y - 1, h * .8, .6); D.Sp(LI[i], qx, y, new O { h = h, ay = 1, giro = g * .6, sx = 1 + .02 * b }); if (b > .45 && D.suena) D.Luz(qx + g * h * .5, y - h * .72, 24 * D.e, C(196, 160, 255), .55 * (b - .35));
            }
            if (no) D.Pon(I.arbol, 94, 182, new() { pared = true });
            D.Pon(I.macetav, 262, 72); D.Pon(I.bici, 394, 128, new() { pared = true }); D.Pon(I.jaula, 604, 156, new() { pared = true }); D.Pon(I.regadera, 728, 112, new() { pared = true }); D.Pon(I.libros, 906, 94); D.Pon(I.macetav, 1034, 66, new() { voltea = true });
            if (no) D.Pon(I.arbol, 1186, 182, new() { pared = true, voltea = true });
            D.Fila(); D.Suelo(I.piso, new() { n = 2, alto = .49, sobra = 6, baja = 8 });
        }
        private static void Arbol(double x, double alto, bool voltea, double PI_)
        {
            D.Sombra(x, PI_ - 1, alto * .55 * D.e, .7); D.Sp(I.arbol, x, PI_, new O { h = alto * D.e, ay = 1, voltea = voltea, giro = .030 * Sacude(x) * Math.Sin(D.Hace(D.cambia) * 16) + .006 * Math.Sin(D.t * .8 + x) });
        }
        // en la pared: el simbolo de oro con amatistas cuelga de la esquina del disco elegido; al mover se mece
        internal override void Elegido(double a, double b, double m)
        {
            double k = Math.Max(0, 1 - m / 1.4), g = .09 * Math.Sin(D.t * 1.6) + .5 * k * Math.Sin(m * 9);
            D.Luz(a + 20 - Math.Sin(g) * 20, b + 20, 26, C(190, 130, 255), .35 + .4 * D.golpe); D.Sp(I.dijev, a + 20, b - 6, new O { h = 70, ay = .03, giro = g });
        }
    }
}
