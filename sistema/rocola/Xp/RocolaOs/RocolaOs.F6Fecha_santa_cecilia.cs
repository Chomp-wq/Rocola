// LAS FECHAS NUEVAS: SANTA CECILIA, DIA DEL MUSICO (Pruebas/Fechas60/maqueta/f/santa_cecilia.js). Todo es musica: el piso es un teclado de piano que toca solo,
// arriba hay un pentagrama de cuerdas doradas con sus notas. Moneda: las trompetas se levantan y tocan fanfarria. Elegir: el disco de vinilo sale de su portada,
// girando, y suelta sus notas. Cambia la cancion: una escala corre por todo el piano y el violin la acompana. Musica: teclas, tubos del organo, acordeon y tarola.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_santa_cecilia : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "santa_cecilia"; } }
        internal F6Fecha_santa_cecilia()
        {
            nombre = "Santa Cecilia, día del músico"; dias = "22 de noviembre"; pie = 28; aurora = new[] { C(255, 190, 76), C(222, 44, 92), C(150, 72, 224), C(255, 236, 196) };
            // teclados de piano en las barras, cenefas de terciopelo con flecos, y brazos de guitarra en botones, tarjetas y portadas
            arriba = new RocolaOsF6Viste { img = I.mastil, alto = 30, sube = .60, en = En(boton: .74, letras: .70, tarjeta: .64, pastilla: .50, marco: .84, casilla: .54, cubo: 1) };
            abajo = new RocolaOsF6Viste { img = I.cenefita, alto = 47, sube = .10, en = En(buscar: .36, letras: .42, boton: .40, panel: .33, cubo: .86) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.12, dy = .60, dx = 0, giro = .07 };
            onda = new uint[] { 0xffc64a, 0xee3458, 0xfff0cc };
            cabeza = new RocolaOsF6Cabeza { img = I.clave, alto = 44, dy = -1, luz = C(255, 196, 90) };
        }
        private const double PZ = 320.0 / 48, VIN0 = 466, VIN1 = 122;
        private static readonly int[] NO_N = { I.negra, I.corchea, I.doble, I.negra, I.corchea, I.negra, I.doble, I.corchea, I.negra, I.doble, I.negra, I.corchea, I.negra, I.doble, I.negra };
        private static readonly double[] NO_X = { 126, 188, 262, 344, 410, 478, 548, 724, 796, 862, 946, 1010, 1082, 1156, 1236 };
        private static readonly double[] NO_L = { -1, -3, 0, 2, 0, -2, -1, -2, 0, -2, 1, 2, 0, -1, 1 };
        private static readonly int[] CNL = { I.corchea, I.negra, I.doble }, CDN = { I.corchea, I.doble, I.negra }, CDNC = { I.corchea, I.doble, I.negra, I.corchea };
        private static readonly uint[] CHISPA = { C(255, 206, 110), C(255, 240, 210) };
        private static readonly int[] huK = new int[8]; private static readonly double[] huA = new double[8]; private static int huN;

        // que tan hundida va la tecla i de N: la musica escoge teclas por banda; al cambiar de cancion corre una escala
        private static void Hunde(int L)
        {
            huN = 0;
            for (int j = 0; j < 8; j++)
            {
                double v = D.suena ? 1.9 : .62, q = D.Reloj(700, v) + j * .37, n = Math.Floor(q), f = q - n; int k = (int)Math.Floor((j + D.Az(n * 7.3 + j * 13.1)) * L / 8); double a = D.Mez(j % 3 == n % 3 ? .75 : 0, D.Lim(D.b[j] * 1.7 - .22), D.musica);
                if (a > .05) { huK[huN] = k; huA[huN] = a * Math.Pow(1 - f, .6); huN++; }
            }
        }
        // el teclado de la orilla (a,b): b es la parte de abajo; h su alto; toca solo. En las barras delgadas las teclas van mas anchas, para que se lean como piano
        private static void Pulsa(int k, double al, double a, double b, double w, double h, double s, int L)
        {
            if (al < .06) return; double x = a + (k + .5) * w / L;
            D.Sp(I.teclab, x, b, new() { h = h, ay = 1, sx = s, al = D.Lim(al * 1.15), crudo = true }); if (h > 32) D.Luz(x, b - h * .45, h * .75, C(255, 176, 64), al * .55);
        }
        private static void Teclado(double a, double b, double w, double h, bool top = false)
        {
            int n = (int)Math.Max(1, D.Round(w / (h * PZ * (h < 27 ? 1.5 : 1)))); double c = w / n, s = c / (h * PZ); int L = n * 14; double uc = D.Hace(D.cambia);
            for (int i = 0; i < n; i++) D.Sp(I.octavas, a + (i + .5) * c, b, new() { h = h, ay = 1, sx = s * 1.002 });
            Hunde(L); for (int i = 0; i < huN; i++) Pulsa(huK[i], huA[i], a, b, w, h, s, L);
            double um = D.Hace(D.moneda); if (um < 2.6 && (D.modo == D.normal || D.sinF)) { double cc = D.Lim(um * 5) * D.Lim((2.6 - um) * 2); for (int j = 0; j < 10; j++) { double q = um * 4.5 - j * .35; if (q > 0 && Math.Floor(q) % 2 == 0) Pulsa((int)Math.Floor(L * (j + .5) / 10), cc * (1 - (q % 1) * .6), a, b, w, h, s, L); } }
            if (uc < 2.4) for (double k = Math.Max(0, Math.Floor((uc * .62 - .22) * L)); k < Math.Min(L, (uc * .62 - .02) * L); k++) Pulsa((int)k, D.Ola(uc, k / L, .62, .045), a, b, w, h, s, L);
            if (top) for (int e = 0; e < 2; e++) D.Sp(I.mejilla, a + e * w, b, new() { h = h * 1.03, ay = 1, voltea = e == 1 });
        }
        // el disco entero (dos mitades) con su etiqueta dando vueltas
        private static void Disco(double x, double y, double R, double g, double al)
        {
            for (int i = 0; i < 2; i++) D.Sp(I.vinil, x, y, new() { w = R * 2, ay = 1 / 1.13, giro = i == 0 ? 0 : D.PI, al = al, crudo = true });
            D.Sp(I.etiqueta, x, y, new() { h = R * .74, giro = g, al = al, crudo = true });
        }
        private static double Onda0(double k) { return -16.2 * Math.Cos(D.PI * 2 * k); }

        internal override void Arriba()
        {
            bool ex = D.modo == D.extendido; double e = ex ? .84 : 1, w = D.W / 2 + 26, uc = D.Hace(D.cambia), um = D.Hace(D.moneda), raf = Math.Exp(-uc * 1.0), li = 1 - D.lis, cy = (ex ? 116 : 138) - 46 * D.lis, G = D.golpe, sy = 1 + .14 * Math.Sin(D.t * .9) + .16 * G + (uc < 6 ? .55 * raf * Math.Sin(uc * 8) : 0);
            O A = new() { amp = 1.2 + 2.4 * raf, n = 16 };
            D.Ondea(I.cenefa, 0, -14, w, A); D.Ondea(I.cenefa, D.W - w, -14, w, A with { fase = 2, voltea = true });
            if (li > .02)
            {
                double m = D.W / 2; O o = new() { w = m + 1, sy = sy, al = li, crudo = true }; D.Sp(I.penta, m / 2, cy, o); D.Sp(I.penta, D.W - m / 2, cy, o with { voltea = true });
                // las notas van sentadas en las cuerdas y brincan cada una con su banda
                for (int i = 0; i < NO_N.Length; i++)
                {
                    int n = NO_N[i]; double x = NO_X[i], l = NO_L[i]; bool iz = x < 640; double k = (iz ? x : D.W - x) / (D.W / 2), y = cy + sy * (Onda0(k) - l * 5.1 * (1 - .16 * Math.Pow(Math.Sin(2 * D.PI * k), 2))), v = D.suena ? D.Lim(D.b[(i * 3) % 8] * 1.25 - .18) : .12 * Math.Max(0, Math.Sin(D.t * 1.1 - i * .8)), ol = Math.Max(D.Ola(uc, x / D.W, .62, .07), D.Ola(um - .3, Math.Abs(x - 640) / 640, .9, .10)), b = Math.Max(v, ol), pe = .15 * sy * Math.Sin(2 * D.PI * k) * (iz ? 1 : -1);
                    if (b > .42) D.Luz(x, y - 12 - 24 * b, 24 * e, C(255, 200, 96), (b - .3) * .9 * li);
                    D.Sp(n, x, y - 24 * b, new() { h = (n == I.negra ? 47 : 50) * e, ax = n == I.doble ? .26 : (n == I.negra ? .45 : .36), ay = .80, giro = pe + .10 * Math.Sin(D.t * 2.1 + i) * (.3 + b), al = li, crudo = true });
                }
                D.Sp(I.clave, 44, cy + sy * Onda0(.07) + 3, new() { crudo = true, h = 104 * e, giro = .03 * Math.Sin(D.t * 1.2) + .05 * G, al = li });
            }
            // el medallon: la lira de Santa Cecilia
            for (int s = -1; s <= 1; s += 2) D.Cuelga(I.borla, 640 + s * 72 * e, 20, ex ? 20 : 16, new() { h = 52 * e, hilo = 0xe8b04a, fase = s, amp = .05 + .12 * raf, gr = 2 });
            D.Sp(I.lira, 640, ex ? 58 : 67, new() { h = (ex ? 112 : 134) * (1 + .03 * G), giro = .02 * Math.Sin(D.t * .9) });
        }

        internal override void Vuela()
        {
            bool at = D.modo == D.atraccion; double u = D.Hace(D.elige);
            D.Sube(new() { s = CNL, n = 6, tam = (20, 34), vel = 18, al = .8, sem = 7 }); D.Chispas(new() { n = 6, c = CHISPA, r = 13 });
            // el disco sale de su portada
            if (at && u < 4.6 && D.portada != null)
            {
                double[] P = D.portada; const double R = 200; double q = u < 1 ? 1 - Math.Pow(1 - u, 3) * Math.Cos(u * 4.2) : 1 - D.Sv((u - 3.5) / 1.0), y = D.Mez(P[1], 258, q);
                D.Sp(I.vinil, P[0], y, new() { w = R * 2, ay = 1 / 1.13, crudo = true }); D.Sp(I.etiqueta, P[0], y, new() { h = R * .725, giro = u * 4.4, crudo = true });
            }
        }

        // cuando sale «Lo mas pedido», la fila del piso se hace chica (como si se hiciera para atras) para no quedar bajo el quinto renglon
        internal override void Abajo()
        {
            double k = 1 - .68 * D.Sv(D.lis), e = D.e, p = D.pie; D.e = e * k; D.pie = k < 1 ? (p + 18 * (1 - k) * e) / (k * e) : p; Piso(); D.e = e; D.pie = p;
        }
        private static double Va(double f, int k, double ba) { return .03 * ba * Math.Sin(D.t * 2.4 + f) + .035 * D.b[k] * Math.Sin(D.t * 5 + f); }
        private static double Br(int k) { return 1 + .03 * D.golpe + .02 * D.b[k]; }
        // uno de la banda, atras de la fila; el que sale en la pared brinca cuando le toca
        private static void Banda(int n, double x, double alto, in O o0, bool nor, double um, ref int ip)
        {
            O o = o0; o.lejos = true; o.al = 1.25; double salto = 0;
            if (nor && o.pared) { if (um < 2.4) salto = -.5 * Math.Sin(D.PI * D.Lim((um - ip * .12) / .45)); ip++; }
            o.baja = 7 / alto + salto; D.Pon(n, x, alto, o);
        }
        private void Piso()
        {
            double ue = D.Hace(D.elige); bool at = D.modo == D.atraccion, nor = D.modo == D.normal; double e = D.e, B = D.y0 + 2 - D.pie * e, G = D.golpe, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), ba = D.suena ? 1 : .3, t = D.t; double[] b = D.b;
            double fue = D.suena ? t * 2.4 : t * 1.0; int ac = I.acordeon0 + (int)Math.Min(3, Math.Floor((.5 + .5 * Math.Sin(fue)) * 4));
            // la fanfarria: tres toques
            double lev = um < 2.7 ? D.Sv(um / .28) * (1 - D.Sv((um - 2.2) / .5)) : 0, toq = um < 2.7 ? Math.Max(0, Math.Sin((um - .35) * 7.4)) * lev * (um > .35 && um < 2.05 ? 1 : 0) : 0;
            int ip = 0;
            Banda(I.gramofono, 66, 152, new() { sombra = 0, pared = true, giro = .012 * Math.Sin(t * 3) * ba, sy = 1 + .03 * G }, nor, um, ref ip);
            Banda(I.atril, 398, 120, new() { sombra = 0 }, nor, um, ref ip);
            Banda(I.arpa, 302, 158, new() { sombra = 0, pared = true, giro = Va(1, 5, ba) * .5 }, nor, um, ref ip);
            Banda(I.organo, 776, 166, new() { sombra = 0, pared = true }, nor, um, ref ip);
            Banda(I.tarola, 936, 86, new() { sombra = 0, pared = true, sy = 1 - .05 * G }, nor, um, ref ip);
            Banda(I.tololoche, 1124, 166, new() { sombra = 0, pared = true, giro = Va(0, 0, ba), sy = Br(0) }, nor, um, ref ip);
            Banda(I.guitarra, 1190, 146, new() { sombra = 0, pared = true, giro = Va(2, 3, ba), sy = Br(2) }, nor, um, ref ip);
            Banda(I.microfono, 1250, 134, new() { sombra = 0 }, nor, um, ref ip);
            Banda(I.metronomo, 650, 62, new() { sombra = 0 }, nor, um, ref ip);
            Banda(I.violin, VIN0, VIN1, new() { sombra = 0, pared = true, giro = Va(3, 6, ba) }, nor, um, ref ip);
            Banda(ac, 186, 88, new() { sombra = 0 }, nor, um, ref ip);
            D.Fila();
            if (!nor)
            {
                // organo: cada tubo con su nota
                RocolaOsF6Punto[] Os = D.Puntos(I.organo); double h = 166 * e, w = h * 235 / 182;
                for (int i = 0; i < Os.Length; i++)
                {
                    RocolaOsF6Punto p = Os[i]; double v = D.suena ? D.Lim(b[Math.Abs(i - 7) % 8] * 1.3 - .12) : .30 * Math.Max(0, Math.Sin(t * 1.3 - i * .55)), o = Math.Max(Math.Max(v, D.Ola(uc, (776 + (p[0] - .5) * w) / D.W, .62, .08)), .9 * Math.Min(1, lev) * (.6 + .4 * toq)); if (o < .06) continue;
                    double x = 776 + (p[0] - .5) * w, y = B - (1 - p[1]) * h; D.Luz(x, y - 22 * e * o, 6 * e, C(255, 214, 130), o, 34 * e); D.Luz(x, y, 8 * e, C(255, 150, 50), o);
                }
                // varilla del metronomo
                D.Sp(I.varilla, 650, B - 16 * e, new() { h = 44 * e, ay = .86, giro = .46 * Math.Sin(t * D.PI * (D.suena ? 1.6 : .9)) });
                // arco del violin
                bool vi = uc < 2.6; double am = (vi ? 30 : (D.suena ? 8 + 22 * b[5] : 7)) * e, ve = vi ? 9 : (D.suena ? 4.2 : 1.4); D.Sp(I.arco, VIN0 + 6 * e + am * Math.Sin(t * ve), B - 41 * e - am * .10 * Math.Sin(t * ve), new() { h = 10.5 * e, giro = -.14 + .04 * Math.Sin(t * ve * .5) });
                // baquetas: una y una
                double gl = D.suena ? G : 0; for (int s = -1; s <= 1; s += 2) { double k = D.suena ? (Math.Floor(t * 4) % 2 == (s > 0 ? 1 : 0) ? gl : .15 * gl) : 0; D.Sp(I.baqueta, 936 + s * 31 * e, B - (88 + 14 * (1 - k)) * e, new() { h = 6.4 * e, ax = .0, ay = .5, voltea = s > 0, giro = s * (-.42 * (1 - k) - .02) }); }
                // trompetas en su cojin
                for (int i = 0; i < 2; i++)
                {
                    double x = i == 0 ? 574 : 1032; int s = i == 0 ? 1 : -1;
                    D.Sp(I.cojin, x, B + 1, new() { h = 35 * e, ay = 1 }); double y = B - (46 + 44 * lev + 5 * toq) * e, g = s * (.46 * lev + .05 * toq); D.Sp(I.trompeta, x, y, new() { h = 45 * e * (1 + .05 * toq), voltea = s < 0, giro = g });
                    if (lev > .05)
                    {
                        double bx = x - s * 58 * e * Math.Cos(g), by = y - 58 * e * Math.Abs(Math.Sin(g)) - 2 * e; D.Luz(bx, by, (16 + 22 * toq) * e, C(255, 214, 120), .55 * lev + .4 * toq);
                        for (int j = 0; j < 8; j++) { double z = j * 3.7 + i * 11, v = um - .38 - .21 * j; if (v < 0 || v > 1.25) continue; double an = (-90 - s * (28 + 34 * (D.Az(z) - .5))) * D.PI / 180, V = (190 + 90 * D.Az(z + 1)) * e, X = bx + Math.Cos(an) * V * v * .9, Y = by + Math.Sin(an) * V * v + .5 * 330 * e * v * v; D.Sp(CNL[j % 3], X, Y, new() { h = (34 + 12 * D.Az(z + 2)) * e * Math.Min(1, v * 6), al = D.Lim((1.25 - v) * 2.5), giro = .5 * Math.Sin(v * 5 + z) }); }
                    }
                }
            }
            // en «ahora suena» el disco sale por delante de los instrumentos, y al final se va, chiquito, al plato del gramofono, que lo toca
            if (D.modo == D.extendido && ue < 4.8 && D.portada != null)
            {
                double q = ue < .9 ? 1 - Math.Pow(1 - ue / .9, 3) * Math.Cos(ue * 4.6) : 1, f = D.Sv((ue - 2.6) / .9), gx = 74, gy = B - 52 * e, R = D.Mez(104, 11, f), x = D.Mez(D.portada[0], gx, f), y = D.Mez(D.Mez(830, 640, q), gy, f) - 70 * Math.Sin(D.PI * f);
                if (f < 1) Disco(x, y, R, ue * 4.4, 1); else for (int i = 0; i < 4; i++) { double v = ue - 3.4 - .22 * i; if (v > 0 && v < 1.2) D.Sp(CDNC[i], 50 - 34 * v + 16 * Math.Sin(v * 4 + i), B - (118 + 70 * v) * e, new() { h = 30 * Math.Min(1, v * 5), al = D.Lim((1.2 - v) * 2.5), giro = .3 * Math.Sin(v * 5 + i) }); }
            }
            if (at) { for (int i = 0; i < 4; i++) D.Espejo(I.octavas, 160 + 320 * i, D.y0 + 3, 48); Teclado(0, D.y0 + 4, D.W, 48); }
            // de cada tecla de la escala brinca una nota
            double un = uc; if (un < 3.4) for (int i = 0; i < 12; i++) { double k = (i + .5) / 12, u = un - (k + .10) / .62; if (u <= 0 || u > 1.1) continue; double x = k * D.W + 20 * Math.Sin(i * 4 + u * 3), y = D.y0 - (20 + 190 * u * (1 - .36 * u)) * (nor ? .42 : e); D.Sp(CNL[i % 3], x, y, new() { h = 42 * (nor ? .62 : e) * Math.Min(1, u * 6), al = D.Lim((1.1 - u) * 2.6), giro = .3 * Math.Sin(u * 6 + i) }); }
        }

        // las notas que suelta el disco: salen de su orilla y se van en fila por arriba de los titulos
        internal override void Delante()
        {
            double u = D.Hace(D.elige), um = D.Hace(D.moneda); bool nor = D.modo == D.normal;
            // en la pared: una trompeta toca su fanfarria junto a los creditos, y la portada elegida se vuelve disco, da sus vueltas y se va a la fila
            if (nor && um < 3.2)
            {
                D.Luz(1195, 948, 95, C(255, 206, 110), .75 * D.Lim(um * 8) * D.Lim((1.6 - um) * 1.2), 34); double l = D.Sv(um / .3) * (1 - D.Sv((um - 2.5) / .6)), q = um > .3 && um < 2.4 ? Math.Max(0, Math.Sin((um - .3) * 7.4)) : 0; if (q > .05) D.Luz(796, 948, 40 * q + 14, C(255, 214, 120), .8 * q);
                D.Sp(I.trompeta, 852 - 6 * q, 956 - 6 * q, new() { h = 44 * (.5 + .5 * l), al = l, giro = .10 + .10 * q });
                for (int i = 0; i < 10; i++) { double v = um - .42 - .19 * i; if (v <= 0 || v > 1.7) continue; double k = v / 1.7; D.Sp(CNL[i % 3], 786 - (250 + 120 * D.Az(i + 5)) * k, 948 - 16 * Math.Sin(k * 7 + i * 1.9), new() { h = (26 + 7 * D.Az(i)) * Math.Min(1, v * 7), al = D.Lim((1.7 - v) * 2.6), giro = .35 * Math.Sin(v * 5 + i) }); }
            }
            if (nor && u < 3.4 && D.portada != null) { double[] P0 = D.portada; double c = D.Sv(u / .35), f = D.Sv((u - 2.2) / .8), R = 92 * c * (1 - .86 * f), x = D.Mez(P0[0], 1010, f), y = D.Mez(P0[1], 946, f) - 120 * Math.Sin(D.PI * f), al = 1 - D.Sv((u - 3.0) / .3); Disco(x, y, Math.Max(2, R), u * 6, al); }
            if (u > 4.8 || D.portada == null) return; double[] P = D.portada; bool ex = D.modo == D.extendido;
            for (int i = 0; i < (nor ? 5 : 9); i++)
            {
                double v = u - .65 - .24 * i; if (v <= 0 || v > 2.3) continue; double q = v / 2.3, z = i * 2.9, x, y, h;
                if (nor) { x = P[0] + (i - 2) * (12 + 30 * q) + 7 * Math.Sin(v * 4 + i); y = P[1] + 34 - 92 * q; h = 30; }
                else if (ex) { x = P[0] + 70 + 940 * q * q + 30 * q; y = 620 - 26 * Math.Sin(q * 9 + i * .3) - 34 * q; h = 30; }
                else { x = P[0] + 190 + 800 * q * (.4 + .6 * q); y = 236 - 14 * Math.Sin(q * 10 + i * .4); h = 40; }
                D.Sp(CDN[i % 3], x, y, new() { h = h * Math.Min(1, v * 4), al = D.Lim(v * 5) * D.Lim((2.3 - v) * 2.2), giro = .22 * Math.Sin(v * 4 + z) });
            }
        }
        // lo muy propio: el teclado de piano corona cada barra, y suena con la musica o al moverse
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.lista && b + h < 880) D.Tira(I.cenefita, a + 10, b + h - 2.6, w - 20, 26.3);
            if (t == D.barra) { if (D.modo != D.atraccion) Teclado(0, D.modo == D.extendido ? b + 5 : b + 13, D.W, D.modo == D.extendido ? 34 : 18); }
            else if (t == D.buscar) Teclado(a + 26, b + 6, w - 52, 20, true); else if (t == D.panel) Teclado(a + 22, b + 5, w - 44, 19, true); else if (t == D.lista) Teclado(a + 24, b + 3, w - 48, D.hojas ? 17 : 26, true);   // (con varias paginas, mas bajo: arriba van «PAGINA 1 / 2» y «SIGUIENTE»)
        }
        // en la pared: una corchea de oro parada en la esquina del disco elegido; brinca con el bajo y da una maroma al moverse
        internal override void Elegido(double a, double b, double m)
        {
            double s = m < .9 ? m / .9 : 1, sal = m < .9 ? 46 * Math.Sin(D.PI * s) : 10 * D.golpe * (D.suena ? 1 : 0); D.Luz(a + 16, b - 10 - sal, 24, C(255, 200, 96), .35 + .35 * D.golpe);
            D.Sp(I.corchea, a + 14, b + 6 - sal, new() { h = 56, ax = .36, ay = .86, giro = (m < .9 ? -D.PI * 2 * (1 - D.Sv(s)) : 0) + .10 * Math.Sin(D.t * 2.3), sy = 1 - .08 * D.golpe });
        }
    }
}
