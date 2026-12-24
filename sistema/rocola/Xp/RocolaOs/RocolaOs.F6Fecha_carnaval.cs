// LAS FECHAS NUEVAS: EL CARNAVAL (Pruebas/Fechas60/maqueta/f/carnaval.js). La moneda: el antifaz grande guina y los lanzaconfeti truenan. Elegir: un abanico de plumas
// se abre detras de la portada. Cambia la cancion: serpentinas desde las esquinas. La musica: tocan la tambora y las maracas.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_carnaval : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "carnaval"; } }
        internal F6Fecha_carnaval()
        {
            pie = 9; nombre = "Carnaval"; dias = "Martes de carnaval"; aurora = new[] { C(255, 40, 150), C(20, 200, 215), C(255, 200, 40), C(140, 60, 235) };
            // LO QUE YA EXISTE: una boa de plumas con su collar se acuesta sobre las barras y las portadas; abajo cuelgan collares con piedras; volutas de oro en
            // las esquinas; una pluma en cada boton; la cancion avanza con un antifaz
            arriba = new RocolaOsF6Viste { img = I.boacap, alto = 28, sube = .66, en = En(barra: 1.02, buscar: .49, panel: .44, lista: .9, boton: .58, tarjeta: .58, pastilla: .40, marco: .72, casilla: .46, cubo: 1, letras: .52) };
            abajo = new RocolaOsF6Viste { img = I.colgantes, alto = 34, sube = .10, en = En(buscar: .44, letras: .50, lista: .72, panel: .44, cubo: .8) };
            esquina = new RocolaOsF6Viste { img = I.voluta, tam = 62, al = .95, en = En(barra: 1, lista: .85, panel: .60, buscar: .54) };
            gorro = new RocolaOsF6Gorro { img = I.penacho, alto = 1.42, dy = .50 };
            onda = new uint[] { 0xff3fa0, 0xffd034, 0x25d3e0, 0xa066ff };
            cabeza = new RocolaOsF6Cabeza { img = I.mascarita, alto = 25, dy = -1, luz = C(255, 120, 200) };
        }
        internal override void Ajusta() { esquina.en[D.barra] = D.modo == D.extendido ? 0 : 1; }

        private static readonly int[] CF = { I.cf0, I.ct0, I.ca0, I.cm0 }, PL = { I.plumaf, I.plumaa, I.plumat }, SERP = { I.serpf, I.serpt, I.serpa };
        private static readonly uint[] CHISPA = { C(255, 120, 200), C(120, 240, 250), C(255, 225, 120) }, ORILLA = { C(255, 170, 220), C(160, 240, 250), C(255, 230, 150) }, CARRO = { C(255, 220, 150), C(255, 150, 210), C(150, 240, 250) };
        private static readonly int[] ORDEN = { 0, 4, 1, 3, 2 }, MASC = { I.mascturq, I.mascrombo, I.mascfuc, I.mascturq };
        private static readonly double[] MASCX = { 135, 410, 870, 1145 }, MASCL = { 96, 88, 88, 96 }, PLG = { 2.10, 2.72 }, PLH = { 182, 168 }, BAJAN = { 14, 222, 430, 638, 846, 1054, 1266 };

        // el tocado de comparsa que se levanta detras de una portada: (a,b) es la mitad de su orilla de arriba, w su ancho, h lo que asoma. Los del centro salen primero
        // (la maqueta ordena 0..4 por lejania al centro: 0,4,1,3,2)
        private static void Tocado(double a, double b, double w, double h, double u)
        {
            const int n = 5; const double c = (n - 1) / 2.0;
            foreach (int j in ORDEN)
            {
                double d = (j - c) / c, t = u - .10 * Math.Abs(j - c), k = t <= 0 ? 0 : (t < 2.7 ? 1 - Math.Exp(-t * 6) * Math.Cos(t * 9) : 1 - D.Sv((t - 2.7) / .45)); if (k <= .02) continue;
                double H = h * (1.12 - .14 * d * d), g = .52 * d * Math.Min(1.1, k) + .025 * Math.Sin(D.t * 2.4 + j * 1.3);
                D.Sp(j % 2 != 0 ? I.ramo1 : I.ramo0, a + d * w * .44, b + 4 + H * (1 - k), new O { h = H, ay = 1, giro = g, voltea = j > c });
            }
        }
        // lo que brinca: sale de (a,b), cae, bota en el piso F y se queda un momento. tam es el lado (cada cosa guarda su forma); Z lo apaga al llegar a un texto
        private static void Bota(int[] s, double a, double b, double F, double u, double nn, double kk, double gg, double vv, double t0, double t1_, double dur, double abre, bool plano, double sem, int cuadros)
        {
            double d = dur; if (u < 0 || u >= d) return;
            int n = (int)D.Round(nn * Math.Min(1, D.cuota + .2)); double k = D.Or(kk, 1), g = gg * k;
            for (int i = 0; i < n; i++)
            {
                double q = sem + i * 4.13; int c = s[i % s.Length]; var (fw, fh) = D.Mide(c);
                double an = (-90 + (D.Az(q) - .5) * abre) * D.PI / 180, v = vv * k * (.45 + .55 * D.Az(q + 1)), h = (t0 + (t1_ - t0) * D.Az(q + 2)) * k * Math.Sqrt(fh / fw), f = F - h * .35 - (i % 4) * 2 * k;
                double vy = Math.Sin(an) * v, t = u, Y0 = b, X = a + Math.Cos(an) * v * Math.Min(u, 1.5) * (1 - .16 * Math.Min(u, 1.5)), Y = f; bool en = true;
                for (int r = 0; r < 3; r++) { double w = Math.Sqrt(Math.Max(0, vy * vy + 2 * g * (f - Y0))), t1 = (w - vy) / g; if (t < t1) { Y = Y0 + vy * t + .5 * g * t * t; en = false; break; } t -= t1; vy = -w * .42; Y0 = f; }
                O op = new() { h = h, al = D.Lim((d - u) / (d * .25)) * D.Lim(u * 14) * D.Z(X, Y, 14), giro = (en && plano ? 0 : Math.Min(u, 1.3) * 7 * (D.Az(q + 4) - .5) + q) };
                if (cuadros != 0) D.Vuelta(c, cuadros, (en ? 0 : u * (1 + D.Az(q + 3))) + D.Az(q), X, Y, op); else D.Sp(c, X, Y, op);
            }
        }
        private static double Vaiven(int q, double d) { double u = D.Hace(q); return u >= d ? 0 : D.Sv(u / .45) * D.Sv((d - u) / .5); }

        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .86, w = D.W / 2 + 26, sac = Math.Exp(-D.Hace(D.cambia) * 1.8), um = D.Hace(D.moneda); O A = new() { amp = 2.6 + 12 * sac, n = 14 };
            // plumas que salen de las dos esquinas, detras de la boa
            for (int k = 0; k < 2; k++) for (int i = 0; i < 2; i++) { double g = PLG[i], gi = (k == 1 ? -1 : 1) * (g + .05 * D.Racha(k * 1200 + i * 60) + .03 * Math.Sin(D.t * 1.3 + i)); D.Sp(PL[i * 2], k == 1 ? D.W + 10 : -10, -14 + 6 * i, new O { h = PLH[i] * e, ay = 1, giro = gi, voltea = k == 1 }); }
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? D.W - w : 0; O o = A with { fase = k * 2, voltea = k == 1 }; D.Ondea(I.boa, a, -32, w, o); var (fw, fh) = D.Mide(I.boa); double h = w * fh / fw;
                RocolaOsF6Punto[] P = D.Puntos(I.boa);
                for (int i = 0; i < P.Length; i++) { double u = k == 1 ? 1 - P[i][0] : P[i][0], X = a + u * w, Y = -32 + P[i][1] * h + D.OlaY(u, o), ol = D.Ola(um - .25, X / D.W); D.Luz(X, Y, 9 + 15 * ol, i % 3 == 1 ? C(255, 235, 190) : C(255, 170, 220), .20 + .9 * ol + .35 * D.golpe * D.Az(i + k * 20)); }
            }
            for (int j = 0; j < 4; j++)
            {
                double x = MASCX[j], l = MASCL[j], y = 48 + (x > 400 && x < 900 ? 20 : 0) + D.OlaY(x < 640 ? x / w : 1 - (x - 640) / w, A);
                D.Cuelga(MASC[j], x, y, at ? l : l * 1.7, new O { h = 72 * e, ay = .56, hilo = 0xe6c05a, gira = 1.2 });
            }
            // el antifaz grande: cuelga del centro y guina cuando cae la moneda
            double gg = um < 2.4 ? .10 * Math.Sin(um * 9) * Math.Exp(-um * 1.6) : 0, H1 = 206 * e, W1 = H1 * 4.4 / 3.5, cx = D.W / 2, Y0 = -26 * e; D.Sp(I.granmascara, cx, Y0, new O { h = H1, ay = 0, giro = gg + .012 * Math.Sin(D.t * .9) });
            RocolaOsF6Punto[] p = D.Puntos(I.granmascara);
            if (p.Length != 0 && um < 1.5)
            {
                RocolaOsF6Punto q = p[1]; double X = cx + (q[0] - .5) * W1, Y = Y0 + q[1] * H1, sn = Math.Sin(D.PI * Math.Min(1, um / .75)), k = sn * sn;
                D.Luz(X, Y, 64 * k, C(255, 245, 215), k); D.Luz(X, Y, 96 * k, C(255, 250, 230), k, 2.4); D.Luz(X, Y, 2.4, C(255, 250, 230), k, 70 * k);
                double r = D.Sv(um / 1.2); D.Luz(cx + (r - .5) * W1 * .9, Y0 + H1 * (.72 - .10 * r), 30, C(255, 255, 255), .55 * Math.Sin(D.PI * r));
            }
            D.Luz(cx, Y0 + (p.Length > 2 ? p[2][1] : .6) * H1, 16, C(140, 245, 255), .35 + .6 * D.golpe);
            // al guinar, su penacho sacude papelitos que llueven a los dos lados (se apagan antes de los textos)
            if (um < 3.2)
            {
                int n = at ? 36 : 30;
                for (int i = 0; i < n; i++)
                {
                    double q = i * 4.13 + D.Veces(D.moneda) * 11, t = um - .10 - .35 * D.Az(q); if (t < 0) continue;
                    double v = (i % 2 != 0 ? 1 : -1) * (90 + 430 * D.Az(q + 1)), X = cx + (v > 0 ? 70 : -70) * e + v * t * (1 - .13 * t), Y = (60 + 70 * D.Az(q + 5)) * e - (60 + 150 * D.Az(q + 2)) * t + (at ? 270 : 90) * t * t, al = D.Sv((3.2 - um) / .7) * (at ? D.Z(X, Y, 46) : D.Sv((230 - Y) / 60));
                    D.Vuelta(CF[i % 4], 6, t * (.9 + D.Az(q + 3)) + D.Az(q), X, Y, new O { h = 17 + 16 * D.Az(q + 4), al = al, giro = t * 3 * (D.Az(q + 6) - .5) + q });
                }
            }
            // serpentinas que lanzan desde las esquinas cuando cambia la cancion
            double uc = D.Hace(D.cambia);
            if (uc < 2.8) for (int i = 0; i < 9; i++)
            {
                double n = D.Veces(D.cambia) * 5, z = D.Az(i * 2.7 + n); bool de = i % 2 != 0; double t = uc - .42 * D.Az(i * 1.9 + n); if (t <= 0) continue;
                double vx = (de ? -1 : 1) * (210 + 400 * z), vy = 40 + 150 * D.Az(i + 4 + n) - 90 * z, X = (de ? D.W + 10 : -10) + vx * t * (1 - .12 * t), Y = (24 + 46 * D.Az(i + 8) + vy * t + 62 * t * t) * (at ? 1 : .62), an = Math.Atan2(vy + 124 * t, vx * (1 - .24 * t)), l = Math.Min(1, .10 + t * 1.25), al = D.Sv((2.8 - uc) / .8) * (at ? Math.Min(D.Z(X, Y), D.Z(X - (de ? -110 : 110), Y + 10)) : D.Sv((176 - Y) / 44));
                D.Sp(SERP[i % 3], X, Y, new O { w = (190 + 90 * z) * e, ax = 1, sx = l, giro = an + .16 * Math.Sin(t * 5 + i), al = al });
            }
        }
        internal override void Vuela()
        {
            double[] P = D.portada; double ue = D.Hace(D.elige);
            D.Cae(new() { s = CF, cuadros = 6, n = 30, tam = (9, 17), vel = 44, gira = .55, mece = 20, sem = 3 }); D.Cae(new() { s = PL, n = 5, tam = (44, 72), vel = 17, mece = 62, gira = 0, sem = 40 }); D.Chispas(new() { n = 3, c = CHISPA, r = 24 });
            if (ue < 3.6 && P != null && D.modo == D.atraccion) Tocado(P[0], P[1] - P[2] / 2, D.cu != null ? D.cu[2] : P[2], 100, ue);
            // en la pared las serpentinas bajan por los pasillos que dejan los discos
            double uc = D.Hace(D.cambia);
            if (uc < 3.2 && D.modo == D.normal) for (int i = 0; i < 7; i++)
            {
                double X = BAJAN[i], t = uc - .5 * D.Az(i * 2.3 + D.Veces(D.cambia)); if (t <= 0) continue;
                double Y = 60 + (330 + 90 * D.Az(i + 5)) * t;
                D.Sp(SERP[i % 3], X + 3 * Math.Sin(t * 6 + i), Y, new O { w = 210, giro = D.PI / 2, sy = .52 + .10 * Math.Sin(t * 7 + i), al = 1.8 * D.Lim((D.y0 + 60 - Y) / 90) * D.Sv((3.2 - uc) / .5) });
            }
        }
        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .62 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Comparsa(); D.e = e; D.pie = p;
        }
        private static double Ma(int i, double s) { return .20 * s + .24 * (D.suena ? 1 : .25) * Math.Min(1, D.b[i]) * Math.Sin(D.t * 19 + i); }
        private static double Vv(int i) { return .022 * Math.Sin(D.t * 1.1 + i) + .03 * (D.suena ? D.b[i] : 0) * Math.Sin(D.t * 3 + i); }
        private void Comparsa()
        {
            double um = D.Hace(D.moneda), g = D.golpe, re = um < .5 ? Math.Sin(D.PI * um / .5) : 0, so = D.modo == D.normal ? 0 : .5;
            D.Pon(I.carro, 1010, 165, new() { lejos = true, sombra = so });
            D.Pon(I.jarron, 58, 166, new() { sombra = so, pared = true, giro = Vv(0), voltea = true }); D.Pon(I.maraca, 138, 86, new() { sombra = so, giro = Ma(6, -1) }); D.Pon(I.maracb, 150, 92, new() { sombra = so, giro = Ma(5, 1), pared = true });
            D.Pon(I.tambora, 262, 134, new() { sombra = so, pared = true, sy = 1 - .035 * g }); D.Pon(I.trompeta, 380, 142, new() { sombra = so, pared = true, giro = .012 * Math.Sin(D.t * 2) }); D.Pon(I.bufon, 480, 74, new() { sombra = so });
            D.Pon(I.canon, 592, 92, new() { sombra = so, pared = true, sy = 1 - .16 * re }); D.Pon(I.mascpie, 690, 150, new() { sombra = so, pared = true }); D.Pon(I.joyas, 762, 42, new() { sombra = so }); D.Pon(I.maraca, 838, 88, new() { sombra = so, giro = Ma(5, -1) });
            D.Pon(I.maracb, 850, 82, new() { sombra = so, giro = Ma(6, 1) });
            D.Pon(I.bufon, 1132, 66, new() { sombra = so }); D.Pon(I.canon, 1168, 84, new() { sombra = so, sy = 1 - .16 * re, voltea = true }); D.Pon(I.jarron, 1226, 166, new() { sombra = so, pared = true, giro = Vv(2) });
            D.Fila();
            // la tambora: el mazo se apoya a un lado y le pega con el bajo
            if (D.modo != D.normal)
            {
                double h = 78 * D.e, X = 262 + 62 * D.e, Y = D.y0 - 2; D.Sp(I.mazo, X, Y, new O { h = h, ay = .96, giro = .34 - .62 * (D.suena ? D.Sv(g * 1.3) : .0) }); if (g > .2) D.Luz(262 - 8 * D.e, Y - 52 * D.e, 46 * D.e, C(255, 200, 150), .35 * g);
                double w = 168 * 4.3 / 3.3 * D.e; RocolaOsF6Punto[] P = D.Puntos(I.carro);
                for (int i = 0; i < P.Length; i++) D.Luz(1010 + (P[i][0] - .5) * w, D.y0 + 2 - 14 * D.e - (1 - P[i][1]) * 168 * D.e, (i > 14 ? 16 : 9) * D.e + 6 * D.Ola(um, .79), CARRO[i % 3], .55 * D.Late(D.foco, i * 1.4));
            }
            D.Suelo(I.monton, new() { n = 2, alto = .66 });
            // los lanzaconfeti
            if (um < 2.4 && D.modo != D.normal) for (int j = 0; j < 2; j++)
            {
                double x = j == 0 ? 592 : 1168, s = j == 0 ? 1 : -1, v = j == 0 ? 720 : 640, X = x + s * 22 * D.e, Y = D.y0 - 80 * D.e;
                D.Luz(X, Y, 110 * (1 - um / 2.4), C(255, 235, 190), um < .35 ? .9 * (1 - um / .35) : 0);
                Bota(CF, X, Y, D.y0 - 4 * D.e, um, s > 0 ? 26 : 20, D.e, 980, v * .80, 16, 30, 2.8, 150, true, x + D.Veces(D.moneda) * 7, 6);
            }
        }
        // de cerca: una pluma en cada boton (se mece y se eriza al mover); en «ahora suena» el abanico se abre detras de la portada chica; con la moneda corre un brillo
        // por los collares
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.boton) { bool de = a > 600; double s = de ? 1 : -1, g = s * (1.02 + .10 * D.Racha(a) + .05 * Math.Sin(D.t * 1.7 + a) + .12 * Math.Exp(-D.Hace(D.mueve) * 3) * Math.Sin(D.t * 18)); D.Sp(de ? I.plumat : I.plumaf, de ? a + w - 9 : a + 9, b + h * .62, new O { h = de ? 52 : 62, ay = 1, giro = g, voltea = !de }); }
            double um = D.Hace(D.moneda);
            if (um < 1.6 && (t == D.barra || t == D.letras || t == D.buscar)) for (int i = 0; i < 14; i++) { double X = a + w * (i + .5) / 14, o = D.Ola(um, D.Lim(X / D.W), .95, .09); if (o > .05) D.Luz(X, b, 26, ORILLA[i % 3], .8 * o); }
            // en la pared, con la moneda, unos papelitos saltan de atras de la pastilla de los creditos
            if (t == D.barra && D.modo == D.normal && um < 1.5) D.Estalla(CF, 1196, b + 26, um, new() { n = 34, cuadros = 6, v = 300, g = 430, tam = (11, 18), abre = 176, dur = 1.4, sem = D.Veces(D.moneda) * 7 });
            if (t == D.barra && D.modo == D.extendido && D.Hace(D.elige) < 3.6) { double[] P = D.portada; Tocado(P[0] - 6, P[1] - P[2] / 2 + 2, P[2] * .84, 54, D.Hace(D.elige)); }
        }
        // en la esquina del disco elegido: un abanico chico que se cierra al mover y se vuelve a abrir, con su antifaz
        internal override void Elegido(double a, double b, double m)
        {
            double k = D.Sv(m / .55), e = Vaiven(D.elige, 2), sp = 64 + 40 * e;
            for (int i = 0; i < 5; i++) { int j = ORDEN[i]; double g = (192 + (j - 2) * sp / 4 * k + 2 * Math.Sin(D.t * 2 + j) + 10 * Math.Exp(-m * 2) * Math.Sin(m * 14)) * D.PI / 180; D.Sp(PL[j % 3], a + 15, b + 20, new O { h = 52 + 8 * e, ay = 1, giro = g }); }
            D.Sp(I.mascarita, a + 20, b + 16, new O { h = 26, giro = -.30 + .22 * Math.Exp(-m * 3) * Math.Sin(m * 20) });
            // al pedirla, un antifaz con su tocado de plumas se le planta enfrente al disco y suelta papel
            double u = D.Hace(D.elige);
            if (u < 2.5)
            {
                double X = a + 113, Y = b + 122, r = Salta(u, 0), p = Salta(u, .12);
                D.Estalla(CF, X, Y - 20, u - .25, new() { n = 20, cuadros = 6, v = 270, g = 380, abre = 320, dur = 1.6, tam = (9, 15), sem = D.Veces(D.elige) * 3 });
                for (int i = 0; i < 3; i++) { int j = i == 0 ? -1 : (i == 1 ? 1 : 0); if (p > .03) D.Sp(j != 0 ? I.ramo1 : I.ramo0, X + j * 32, Y - 6 + Math.Abs(j) * 10, new O { h = 74 * p, ay = 1, giro = j * .72 * p, voltea = j > 0 }); }
                if (r > .03) D.Sp(I.mascfuc, X, Y, new O { h = 72 * r, giro = .05 * Math.Sin(u * 9) });
            }
        }
        private static double Salta(double u, double k) { double t = u - k; return t <= 0 ? 0 : (u < 2.1 ? 1 - Math.Exp(-t * 6) * Math.Cos(t * 9) : 1 - D.Sv((u - 2.1) / .35)); }
    }
}
