// LAS FECHAS NUEVAS: ANIO NUEVO (Pruebas/Fechas60/maqueta/f/anio_nuevo.js), 31 de diciembre y 1 de enero. La moneda: truena el corcho de la sidra. Elegir: una
// uva brinca de la copa y cae en el brindis (son doce). Cambia la cancion: dan las doce, cohetes y serpentinas. La musica: la esfera de espejos da vueltas y
// avienta sus luces con los graves.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_anio_nuevo : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "anio_nuevo"; } }
        private const double RX = 880, HX = 1214, CX = 486, BX = 628, RH = 182;
        internal F6Fecha_anio_nuevo()
        {
            pie = 10; nombre = "Año Nuevo"; dias = "31 de diciembre y 1 de enero"; aurora = new[] { C(255, 202, 92), C(70, 120, 255), C(250, 240, 214), C(150, 110, 255) };
            // LO QUE YA EXISTE: diamantina que se junta encima de las barras y portadas, cortinilla de tiras metalicas abajo, abanicos de oro en las esquinas y
            // burbujas de sidra que suben por dentro de los vidrios; por la barra de la cancion avanza una copa
            arriba = new RocolaOsF6Viste { img = I.brillacap, alto = 34, sube = .70, en = En(buscar: .64, panel: .54, lista: .74, cubo: 1.12) }; suOrilla = true;
            abajo = new RocolaOsF6Viste { img = I.flecometal, alto = 44, sube = .08, en = En(buscar: .44, letras: .40, lista: .58, panel: .40, cubo: .92) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 92, al = .72, en = En(lista: .62, panel: .50, buscar: .50) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.02, dy = .60, giro = .16, dx = .06 };
            onda = new uint[] { 0xffd36a, 0xfff6dc, 0x7fa6ff };
            cabeza = new RocolaOsF6Cabeza { img = I.copita, alto = 37, dy = -5, luz = C(255, 196, 80) };
        }
        private static readonly int[] FO = { I.foil00, I.foil10 };
        private static readonly double[] BUR_EX = { 392, 652, 430, 600, 540, 470, 660, 384, 575, 505, 628, 410, 560 }, BUR = { 402, 470, 548, 610, 690, 752, 820, 876, 440 };
        private static readonly int[] MONEDA_S = { I.foil00, I.foil14, I.foil01, I.estrellita }, UVA_S = { I.uva, I.burbuja, I.uva, I.foil00 }, CAMBIA_S = { I.foil00, I.estrellita, I.foil13, I.foil02 },
            UVA_ES = { I.burbuja, I.foil01, I.burbuja, I.estrellita }, CORCHO_S = { I.foil00, I.burbuja, I.foil02, I.estrellita, I.foil11 }, DELANTE_S = { I.foil00, I.foil10, I.estrellita, I.foil04, I.foil14 };
        private static readonly int[] SERP = { I.serpentina0, I.serpentina1, I.serpentina2 }, FUEGO = { I.fuego0, I.fuego1 };
        private static readonly uint[] LUCES = { C(255, 236, 186), C(176, 204, 255), C(255, 214, 130) };
        // los cohetes: x, y, tamano, color
        private static readonly double[] COH_AT = { 1118, 262, 150, 0, 770, 256, 112, 1, 956, 244, 150, 0, 1206, 430, 118, 1 }, COH = { 232, 390, 140, 0, 1130, 300, 132, 1, 660, 420, 130, 0, 1180, 440, 110, 1 };
        private static readonly double[] SERP_XA = { 36, 1246, 1160, 104, 1204 }, SERP_X = { 36, 1246, 212, 1090, 330 }, SERP_LA = { 236, 250, 196, 186, 206 }, SERP_L = { 200, 216, 170, 176, 150 };
        private static readonly double[] COPA_X = { 222, 200, BX + 8, 1200 }, COPA_Y = { 142, 72, 112, 60 };

        // una serpentina que se desenrolla desde arriba y se va
        private static void Sale(double u, double X, double Y, int i, double L)
        {
            double k = D.Sv(u / .7), f = D.Lim((3.6 - u) / .8); if (u < 0 || f <= 0) return;
            D.Sp(SERP[i % 3], X + 5 * Math.Sin(D.t * 1.6 + i), Y + Math.Pow(Math.Max(0, u - 2.4), 2) * 90, new() { h = L, ay = 0, sy = k, al = f, giro = .07 * Math.Sin(D.t * 1.3 + i * 2) });
        }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            bool ex = D.modo == D.extendido;
            if (t == D.barra)
            {
                D.Tira(I.brillacap, a, b - (ex ? 20 : 6), w, ex ? 31 : 20);
                // las burbujas suben por el vidrio de la barra
                int n = ex ? 13 : 9; double H = ex ? 300 : 92, Y1 = b + H + 6;
                for (int i = 0; i < n; i++)
                {
                    double s = i * 3.7 + 1, v = (ex ? 34 : 15) * (.6 + .8 * D.Az(s)) * (1 + (D.suena ? .9 * D.b[i % 8] : 0) * .3), u = D.Mod(D.Az(s + 2) + D.Reloj(i, v / H), 1), X = (ex ? BUR_EX : BUR)[i] + 5 * Math.Sin(D.t * 1.4 + s);
                    D.Sp(I.burbuja, X, Y1 - u * (H - 12), new() { h = (ex ? 11 : 9) + 7 * D.Az(s + 4), al = .55 * D.Lim(u * 6) * D.Lim((1 - u) * 4) });
                }
                if (!ex)
                {
                    double u = D.Hace(D.moneda), v = D.Hace(D.elige);
                    if (u < 1.5)
                    {
                        D.Sp(I.espuma, 1195, b + 17, new() { h = 42 * D.Sv(u / .22) * (1 - .25 * D.Sv(u / 1.5)), ay = 1, al = D.Lim((1.5 - u) / .6) });
                        D.Estalla(MONEDA_S, 1195, b + 6, u, new() { n = 10, v = 290, g = 620, tam = (11, 17), dur = 1.3, abre = 110, sem = D.Veces(D.moneda) * 5 });
                        D.Sp(I.corcho, 1195 - 70 * u, b - 8 - 330 * u + 420 * u * u, new() { h = 24, giro = u * 9, al = D.Lim((1.4 - u) / .3) });
                    }
                    if (v < 1.3) D.Estalla(UVA_S, 1013, b + 16, v, new() { n = 12, v = 285, g = 640, tam = (15, 22), dur = 1.3, abre = 110, sem = D.Veces(D.elige) * 7 });
                }
                return;
            }
            double k = t == D.boton ? 16 : t == D.letras ? 14 : t == D.tarjeta ? 15 : t == D.pastilla ? 11 : t == D.marco ? 20 : t == D.casilla ? 13 : 0; if (k == 0) return;
            double m = t == D.casilla ? 0 : Math.Min(r, h / 2) * .55; D.Tira(I.brillachica, a + m, b - k * .62, w - 2 * m, k);
        }

        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double W = D.W, w = W / 2 + 5; var (fw, fh) = D.Mide(I.cortina); double h = w * fh / fw, uc = D.Hace(D.cambia), ag = uc < 3 ? Math.Exp(-uc * 1.2) : 0, Y0 = at ? -13 : -24, ver = 1 - D.lis, m = D.golpe;
            // la esfera cuelga de en medio; gira despacio y mas con la musica
            double by = at ? 132 : 98, R = at ? 132 : 104, sw = .02 * Math.Sin(D.t * .8), bx = 640 + (by + 50) * sw;
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? W - w : 0; O o = new() { amp = 2 + 7 * ag, n = 16, fase = k * 2, voltea = k == 1 }; D.Ondea(I.cortina, a, Y0, w, o);
                int i = 0;
                foreach (var p in D.Puntos(I.cortina))
                {
                    double u = k == 1 ? 1 - p[0] : p[0], b = D.b[(i * 3 + k) % 8], q = D.suena ? .95 * b * b : .6 * Math.Pow(Math.Max(0, Math.Sin(D.t * 1.1 + i * 2.3 + k)), 8);
                    if (q > .22) D.Luz(a + u * w, Y0 + p[1] * h + D.OlaY(u, o), 8 + 8 * q, C(255, 238, 190), q);
                    i++;
                }
            }
            if (ver <= 0) Mono(at, Y0);
            if (ver > 0)
            {
                D.Sp(I.cadena, bx - (by - 20) * sw, 20, new() { h = by - R * .42 - 16, ay = 0, al = ver, giro = -sw });
                Mono(at, Y0);
                D.Luz(bx, by, R * (.62 + .20 * m), C(190, 214, 255), (.24 + .34 * m) * ver);
                D.Vuelta(I.bola0, 8, D.t * .42, bx, by, new() { funde = true, h = R * 1.05, al = ver, giro = -sw });
                for (int i = 0; i < 3; i++)
                {
                    double g = D.t * 1.7 + i * 2.1, q = .35 + .65 * Math.Pow(Math.Max(0, Math.Sin(g)), 3);
                    D.Luz(bx + R * .30 * Math.Cos(i * 2.2 + .6), by + R * .26 * Math.Sin(i * 2.6 - .8), R * .16 * q + 5, C(255, 255, 255), .9 * q * ver);
                }
            }
        }
        private static void Mono(bool at, double Y0) { D.Sp(I.mono, 640, Y0 + (at ? 38 : 34), new() { h = at ? 84 : 72, ay = .36, giro = .03 * Math.Sin(D.t * .9) }); }

        internal override void Vuela()
        {
            bool at = D.modo == D.atraccion; double by = at ? 132 : 98, m = D.golpe;
            // las luces de la esfera caminan por el cielo, como en el salon
            int n = at ? 14 : (D.modo == D.extendido ? 12 : 6); double ue = D.Hace(D.elige), uz = Math.Min(ue - .7, D.Hace(D.cambia) - 1), fl = uz > 0 && uz < 2.4 ? Math.Sin(D.PI * uz / 2.4) : 0, G = D.Reloj(20, .16 + (D.suena ? .10 : 0)) + (uz > 0 ? 1.1 * D.Sv(uz / 2.4) : 0);
            for (int i = 0; i < n; i++)
            {
                double a = i * 2.399 + G * (i % 2 != 0 ? 1 : .8), f = .34 + .66 * ((i * .618) % 1), X = 640 + Math.Cos(a) * 760 * f, Y = by + 20 + (.5 + .5 * Math.Sin(a)) * 620 * f, k = D.Z(X, Y) * (D.suena ? .28 + .80 * D.b[i % 8] : .40) * (.7 + .6 * m) * (1 + 1.6 * fl);
                if (k > .07) D.Luz(X, Y, 13 + 8 * f, LUCES[i % 3], 1.05 * k, (13 + 8 * f) * .62);
            }
            D.Cae(new() { s = FO, cuadros = 5, n = 16, tam = (9, 15), vel = 40, gira = .9, sem = 4, posa = 4 });
            // las doce: cohetes en el cielo libre y serpentinas
            double u = D.Hace(D.cambia);
            if (u < 6 && D.modo != D.normal)
            {
                double[] P = at ? COH_AT : COH;
                for (int i = 0; i < 4; i++)
                {
                    double p0 = P[i * 4], p1 = P[i * 4 + 1], p2 = P[i * 4 + 2]; int p3 = (int)P[i * 4 + 3];
                    double v = u - 1.1 - i * .85; if (v < -.45 || v > 1.5) continue;
                    if (v < 0) { double k1 = 1 + v / .45; D.Luz(p0 + (1 - k1) * 22, D.Mez(D.y0 - 60, p1, k1 * (2 - k1)), 5, C(255, 226, 160), .9, 13); continue; }
                    double k = 1 - Math.Exp(-v * 4.2), al = D.Lim((1.5 - v) / .9);
                    D.Luz(p0, p1, p2 * (.34 + .36 * k), p3 != 0 ? C(120, 160, 255) : C(255, 206, 110), .55 * al * Math.Exp(-v * 1.4));
                    D.Sp(FUEGO[p3], p0, p1 + 16 * v * v, new() { h = p2 * 1.32 * (.18 + .82 * k), suma = true, crudo = true, al = al * (.88 + .12 * Math.Sin(D.t * 31 + i)) });
                }
                for (int i = 0; i < 5; i++) Sale(u - 1.0 - i * .13, (at ? SERP_XA : SERP_X)[i], -20, i, (at ? SERP_LA : SERP_L)[i]);
            }
        }

        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .56 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private void Piso()
        {
            bool at = D.modo == D.atraccion, n = D.modo == D.normal; double e = D.e, uc = D.Hace(D.cambia), um = D.Hace(D.moneda), ue = D.Hace(D.elige), gy = D.y0 + 2 - D.pie * e, ch = ue > .62 && ue < 1.9 ? Math.Sin((ue - .62) * 13) * .10 * (1 - (ue - .62) / 1.28) : 0;
            D.Pon(I.ciudad, 340, 82, new() { lejos = true, sombra = 0 }); D.Pon(I.ciudad, 1010, 76, new() { lejos = true, sombra = 0, voltea = true });
            if (n) D.Pon(I.gorro, 0, 0, new() { pared = true });
            D.Pon(I.gorros, 62, 100, new() { pared = true }); D.Pon(I.torre, 222, 146, new() { pared = true }); D.Pon(I.espantas, 360, 50, new() { sombra = .8 }); D.Pon(I.compotera, CX, 96);
            D.Pon(I.brindis, BX, 124, new() { pared = true, giro = ch }); D.Pon(I.gorro, 752, 84); D.Pon(I.reloj, n ? 0 : RX, RH, new() { pared = true }); D.Pon(I.maletas, 1050, 116, new() { pared = true }); D.Pon(I.hielera, HX, 152, new() { pared = true });
            D.Fila();
            if (n && uc < 4) for (int i = 0; i < 12; i++)
            {
                double v = uc - .15 - i * .17, X = 60 + i * 106; if (v < 0 || v > 1.4) continue;
                if (v < .8) D.Luz(X, D.y0 - 4, 42 * (1 - .35 * v), C(255, 214, 110), (1 - v / .8) * Math.Exp(-v * 1.6));
                D.Estalla(CAMBIA_S, X, D.y0 - 3, v, new() { n = 9, v = 235, g = 560, tam = (13, 20), dur = 1.3, abre = 70, sem = i * 9 + D.Veces(D.cambia) });
            }
            if (!n)
            {   // la cara del reloj alumbra; las manecillas marcan las once cincuenta y cinco y dan las doce cuando cambia la cancion
                RocolaOsF6Punto[] P = D.Puntos(I.reloj); double P01 = P.Length > 0 ? P[0][1] : .37;
                double rh = RH * e, X = RX, Y = gy - (1 - P01) * rh, dan = uc < 8 ? D.Sv(uc / 1.05) * (1 - D.Sv((uc - 5.6) / 1.9)) : 0, to = uc > 1.05 && uc < 5.4 ? Math.Pow(Math.Max(0, Math.Sin((uc - 1.05) * D.PI * 2 / .72)), 3) : 0, mh = rh / 4.35 * 1.6;
                D.Luz(X, Y, rh * (.34 + .16 * to), C(255, 222, 150), .42 + .10 * D.golpe + .48 * to); D.Sp(I.horas, X, Y, new() { h = mh * 1.15, giro = -.065 * (1 - dan), crudo = true }); D.Sp(I.minutos, X, Y, new() { h = mh * 1.10, giro = -.5236 * (1 - dan), crudo = true });
                // las doce uvas: se van acabando
                RocolaOsF6Punto[] U = D.Puntos(I.compotera); var (cw, cht) = D.Mide(I.compotera); double k = 96 * e / cht; int dada = D.Veces(D.elige); double quedan = 12 - D.Mod(dada, 12), uh = 23 * e;
                if (U.Length >= 12)
                {
                    for (int i = 0; i < quedan; i++)
                    {
                        double nu = dada > 0 && quedan == 12 ? D.Lim((ue - 1.4 - i * .06) * 4) : 1;
                        D.Sp(I.uva, CX + (U[i][0] - .5) * cw * k, gy - (1 - U[i][1]) * 96 * e - (1 - D.Sv(nu)) * 30 * e, new() { h = uh, al = nu, giro = (D.Az(i) - .5) * .8 });
                    }
                    if (ue < 1 && dada > 0)
                    {
                        int i = (int)(quedan % 12); double x0 = CX + (U[i][0] - .5) * cw * k, y0 = gy - (1 - U[i][1]) * 96 * e, x1 = BX - 12 * e, y1 = gy - 104 * e, q = ue / .78;
                        for (int j = 5; j > 0; j--)
                        {
                            double z = q - j * .055;
                            if (z > 0 && z < 1) D.Sp(I.estrellita, D.Mez(x0, x1, z), D.Mez(y0, y1, z) - 4 * 118 * e * z * (1 - z), new() { h = (17 - 2.2 * j) * e + 2, al = .9 - .13 * j, giro = j + ue * 5 });
                        }
                        if (q < 1) { double v0 = D.Mez(x0, x1, q), v1 = D.Mez(y0, y1, q) - 4 * 118 * e * q * (1 - q); D.Luz(v0, v1, 30 * e, C(220, 255, 140), .5); D.Sp(I.uva, v0, v1, new() { h = uh * (1 + .5 * Math.Sin(D.PI * q)), giro = q * 7 }); }
                    }
                    if (ue > .72 && ue < 3.8 && dada > 0)
                    {
                        double v = ue - .72, f = Math.Exp(-v * 2.6);
                        D.Luz(BX, gy - 112 * e, 104 * e, C(255, 214, 120), .95 * f); D.Luz(BX, gy - 112 * e, 150 * e * (1 - .5 * f), C(255, 240, 200), .8 * f, 3); D.Luz(BX, gy - 112 * e, 3, C(255, 240, 200), .8 * f, 96 * e * (1 - .5 * f));
                        D.Sp(I.espuma, BX - 20 * e, gy - 98 * e, new() { h = 52 * e * D.Sv(v / .2) * (1 - .8 * D.Sv(v / 1.6)), ay = 1, giro = .12, al = D.Lim((1.6 - v) / .7) });
                        for (int j = 0; j < 11; j++)
                        {
                            double w = v - j * .13, T = 2.0; if (w < 0 || w > T) continue; double kk = w / T;
                            D.Sp(I.burbuja, BX + (D.Az(j + dada) - .5) * 64 * e + 9 * Math.Sin(w * 4 + j), gy - 116 * e - (at ? 330 : 250) * kk * (.55 + .45 * D.Az(j * 3 + 1)), new() { h = (9 + 9 * D.Az(j + 4)) * (at ? 1 : .85), al = Math.Min(1, kk * 8) * Math.Pow(1 - kk, .7) });
                        }
                    }
                    if (ue > .70 && ue < 2) D.Estalla(UVA_ES, BX - 18 * e, gy - 106 * e, ue - .70, new() { n = 16, v = 330 * e, g = 520 * e, tam = (9 * e + 2, 17 * e + 2), dur = 1.2, abre = 120, sem = dada * 3 });
                }
                // el corcho y la espuma
                RocolaOsF6Punto[] B = D.Puntos(I.hielera); double B0 = B.Length > 0 ? B[0][0] : .7, B1 = B.Length > 0 ? B[0][1] : .12; var (hw, hh) = D.Mide(I.hielera);
                double hk = 152 * e / hh, bx = HX + (B0 - .5) * hw * hk, by = gy - (1 - B1) * 152 * e, ca = .2, H1 = 31 * e;
                if (um < 4)
                {
                    double v = um, vx = -62 * e, vy = -690 * e, g = 820 * e, piso = D.y0 - 7 * e, T = (-vy + Math.Sqrt(vy * vy + 2 * g * (piso - by))) / g, cx, cy, gi;
                    if (v < T) { cx = bx + vx * v; cy = by - 10 * e + vy * v + .5 * g * v * v; gi = v * 11; }
                    else { double q = Math.Min(v - T, .5); cx = bx + vx * T - 60 * e * q; cy = piso - Math.Abs(Math.Sin(q * D.PI * 2)) * 22 * e * (1 - q * 2); gi = T * 11 + q * 4; }
                    D.Sp(I.corcho, cx, cy, new() { h = H1, giro = gi, al = D.Lim((4 - v) / .6) });
                    if (v < 2.1)
                    {
                        double f = D.Sv(v / .16) * (1 - .45 * D.Sv((v - .4) / 1.7));
                        D.Sp(I.espuma, bx + 9 * e * f, by + 3 * e, new() { h = 140 * e * f, crudo = true, ay = 1, giro = ca + .05 * Math.Sin(D.t * 16), al = D.Lim((2.1 - v) / .8) });
                        D.Luz(bx, by - 20 * e, 80 * e * Math.Exp(-v * 2.2), C(255, 226, 150), .8 * Math.Exp(-v * 1.8));
                        D.Estalla(CORCHO_S, bx, by - 8 * e, v, new() { n = 24, v = 560 * e, g = 620 * e, tam = (9 * e + 2, 16 * e + 2), dur = 2, abre = 58, sem = D.Veces(D.moneda) * 5 });
                    }
                }
                double nu2 = um < 4 ? D.Sv((um - 3.4) / .6) : 1; if (nu2 > 0) D.Sp(I.corcho, bx, by - 7 * e, new() { h = H1, giro = ca, al = nu2 });
                // brillitos en las copas
                for (int i = 0; i < 4; i++)
                {
                    double q = Math.Pow(Math.Max(0, Math.Sin(D.t * .9 + i * 1.7)), 10);
                    if (q > .05) { double X1 = COPA_X[i], Y1 = gy - COPA_Y[i] * e; D.Luz(X1, Y1, 13 * q * e + 2, C(255, 255, 240), q, 1.6); D.Luz(X1, Y1, 1.6, C(255, 255, 240), q, 13 * q * e + 2); }
                }
            }
            if (at) D.Suelo(I.confetis, new() { n = 2, sobra = 20, alto = .72 });
        }

        internal override void Delante()
        {
            if (D.modo != D.normal || D.portada == null) return; double q0 = D.portada[0], q1 = D.portada[1], u = D.Hace(D.elige);
            if (u < 1.6) D.Estalla(DELANTE_S, q0, q1 - 96, u, new() { n = 22, v = 330, g = 360, tam = (11, 18), dur = 1.6, abre = 150, sem = D.Veces(D.elige) * 7 });
        }
        // en la esquina del disco elegido cuelga una esfera chiquita: da vueltas rapido cuando se mueve la eleccion
        internal override void Elegido(double a, double b, double m)
        {
            double k = Math.Exp(-Math.Min(m, 9) * 1.6), g = .10 * Math.Sin(D.t * 1.9) + .30 * k * Math.Sin(m * 9), L = 22;
            a += 14; b -= 2;
            double X = a + Math.Sin(-g) * L, Y = b + Math.Cos(g) * L; D.Sp(I.cadena, a, b - 6, new() { h = L * .8, ay = 0, giro = g }); D.Luz(X, Y, 30 + 18 * k, C(200, 220, 255), .35 + .4 * k);
            D.Vuelta(I.bola0, 8, D.t * .5 + 3.2 * (1 - k), X, Y, new() { h = 46, giro = g });
        }
    }
}
