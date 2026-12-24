// LAS FECHAS NUEVAS: NOCHE DE BRUJAS (Pruebas/Fechas60/maqueta/f/halloween.js). Moneda: las calabazas se rien en ola y avientan dulces. Elegir: un fantasma
// sale de atras de la portada. Cambia la cancion: los murcielagos de la rama se sueltan y cruzan. El bajo: late la luz de las calabazas y hierve el caldero.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_halloween : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "halloween"; } }
        internal F6Fecha_halloween()
        {
            nombre = "Noche de Brujas"; dias = "31 de octubre"; pie = 9; aurora = new[] { C(255, 122, 24), C(158, 74, 246), C(112, 226, 48), C(255, 178, 64) };
            // baba verde que escurre de las barras, telaranas en las esquinas y aranas que bajan
            arriba = new RocolaOsF6Viste { img = I.baba, alto = 32, sube = .42, en = En(barra: .80, buscar: .80, panel: .68, lista: .88, boton: .62, tarjeta: .56, pastilla: .44, marco: .78, casilla: .50, cubo: 1.15, letras: .46) };
            abajo = new RocolaOsF6Viste { img = I.chorros, alto = 34, sube = .10, en = En(buscar: .62, letras: .50, boton: .48, panel: .55, cubo: 1.05) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.08, dy = .56, dx = 0, giro = .06 };
            onda = new uint[] { 0xff8a1c, 0xa35bff, 0x7be83a };
            cabeza = new RocolaOsF6Cabeza { img = I.calabaza, alto = 30, dy = -3, rueda = true, luz = C(255, 150, 40) };
        }
        private static readonly int[] CALN = { I.calabaza, I.calabazalta, I.calabaza, I.calabazalta, I.calabaza };
        private static readonly double[] CALX = { 40, 372, 738, 1006, 1238 }, CALH = { 84, 82, 96, 88, 92 };
        private const int N6 = 6;
        private static readonly int[] HOJA = { I.hoja0 };
        private static readonly uint[] CHISPA = { C(255, 150, 50), C(150, 240, 70), C(190, 110, 255) };
        private static readonly double[] MCX = { -46, 6, 58 }, MCY = { 0, 8, -2 }, MCH = { 72, 92, 64 }, MCF = { .4, 1.7, 3 };
        private static readonly double[] VLX = { 430, 958 }, VLH = { 52, 50 };
        private static readonly int[] TRES = { I.calabaza, I.calabazalta, I.calabaza };
        private static readonly double[] TH = { 60, 56, 50 };

        // cuanto se rie la calabaza que esta en x (0 = seria)
        private static double Risa(double x) { double u = D.Hace(D.moneda) - x / D.W * .75; return u < 0 || u > 2.1 ? 0 : Math.Min(1, u * 8) * Math.Min(1, (2.1 - u) * 3); }
        private static int Bate(double s, double f = 0) { return I.murci0 + (int)Math.Floor(D.Mod(D.t * (1.6 + .5 * D.Az(s)) + f + D.Az(s + 1), 1) * N6) % N6; }
        // dulces que salen volando, caen al piso, rebotan y ahi se quedan un momento (nunca se van al agua)
        private struct Dulces { internal double sem, n, dur, abre, lado, v, piso; internal (double, double) tam; }
        private static readonly int[] DULCES = { I.dulce1, I.dulce2 };
        private static void Avientan(double a, double b, double u, in Dulces o)
        {
            if (u < 0 || u > o.dur) return; const double g = 640;
            for (int i = 0; i < o.n; i++)
            {
                double q = o.sem + i * 4.13, an = (-90 + (D.Az(q) - .5) * o.abre + o.lado) * D.PI / 180, v = o.v * (.50 + .50 * D.Az(q + 1)), h = o.tam.Item1 + (o.tam.Item2 - o.tam.Item1) * D.Az(q + 2), vy = -Math.Sin(an) * v, vx = Math.Cos(an) * v, F = o.piso - h * .40 - 5 * D.Az(q + 3), t1 = (vy + Math.Sqrt(vy * vy + 2 * g * Math.Max(1, F - b))) / g, w = g * t1 - vy, T2 = t1 + .72 * w / g;
                double X, Y, r;
                if (u < t1) { Y = b - vy * u + .5 * g * u * u; X = a + vx * u; r = q + u * 7 * (D.Az(q + 4) - .5); }
                else { double d = Math.Min(u, T2) - t1; Y = F - .36 * w * d + .5 * g * d * d; X = a + vx * (t1 + .5 * d); r = q + t1 * 7 * (D.Az(q + 4) - .5) * (1 - d / (T2 - t1)); }
                D.Sp(i % 2 != 0 ? I.dulce1 : I.dulce2, X, Y, new() { h = h * D.Lim(u * 8), al = D.Lim((o.dur - u) * 2), giro = r });
            }
        }

        private static void Far(double x, double l, double f, double e, double w, double sac, in O A)
        {
            RocolaOsF6Amarre q = D.Cuelga(I.farol, x, 46 + Yr(x, w, A), l, new() { h = 92 * e, hilo = 0x6d6482, gr = 1.8, fase = f, amp = .05 + .12 * sac });
            if (q.g == 0 && D.lis >= 1) return; double X = q.x - Math.Sin(q.g * 1.5) * 48 * e, Z = q.y + Math.Cos(q.g) * 50 * e; D.Luz(X, Z, 30 * e, C(255, 176, 74), .72 * D.Late(D.vela, x));
        }
        private static double Yr(double x, double w, in O A) { double u = x < D.W / 2 ? x / w : (D.W - x) / w; return D.OlaY(u, A with { fase = x < D.W / 2 ? 0 : 2 }); }
        internal override void Arriba()
        {
            double w = D.W / 2 + 26, um = D.Hace(D.moneda), uc = D.Hace(D.cambia), sac = Math.Exp(-uc * 1.8), e = D.modo == D.atraccion ? 1 : .86; O A = new() { amp = 1.6 + 9 * sac, n = 12 };
            D.Sp(I.telarana, 0, 0, new() { h = 148 * e, ax = 0, ay = 0, al = .9 }); D.Sp(I.telarana, D.W, 0, new() { h = 148 * e, ax = 0, ay = 0, al = .9, voltea = true });
            // lo que cuelga va detras de la rama: sale de ella
            Far(196, 44, .3, e, w, sac, A); Far(1086, 44, 2.1, e, w, sac, A);
            D.Cuelga(I.arana, 322, 44 + Yr(322, w, A), 58 + 26 * Math.Sin(D.t * .5) + 30 * D.golpe * .4, new() { h = 54 * e, hilo = 0xdfe6fb, gr = 1.1, ay = .08 });
            D.Cuelga(I.arana, 958, 44 + Yr(958, w, A), 66 + 30 * Math.Sin(D.t * .43 + 2), new() { h = 46 * e, hilo = 0xdfe6fb, gr = 1.1, ay = .08 });
            D.Cuelga(I.arana, 1212, 30, 96 + 34 * Math.Sin(D.t * .37 + 4), new() { h = 38 * e, hilo = 0xdfe6fb, gr = 1, ay = .08 });
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? D.W - w : 0; O o = A with { fase = k * 2, voltea = k == 1 }; D.Ondea(I.rama, a, -30, w, o); var (fw, fh) = D.Mide(I.rama); double h = w * fh / fw; int i = 0;
                foreach (var p in D.Puntos(I.rama))
                {
                    bool cal = i % 3 == 1; double u = k == 1 ? 1 - p[0] : p[0], X = a + u * w, yy = -30 + p[1] * h + D.OlaY(u, o), ol = D.Ola(um, X / D.W);
                    D.Luz(X, yy, (cal ? 15 : 8) + 13 * ol, cal ? C(255, 142, 34) : i % 3 == 0 ? C(150, 70, 255) : C(110, 232, 40), cal ? .42 + .5 * D.golpe + .8 * ol : .75 * D.Late(D.foco, i + k * 20) + .8 * ol); i++;
                }
            }
            // la familia de murcielagos que duerme colgada en medio: se suelta con el cambio de cancion y regresa
            double f = uc < 6.2 ? D.Sv((uc - 5.2) / 1) : 1;
            for (int i = 0; i < 3; i++) { double x = D.W / 2 + MCX[i], g = .05 * Math.Sin(D.t * 1.3 + MCF[i]) + .10 * D.Racha(x) * .4; if (f > 0) D.Sp(I.murcicuelga, x, -6 + MCY[i] - (1 - f) * 60, new() { h = MCH[i] * e, ay = .03, giro = g, al = f, voltea = i == 1 }); }
        }
        internal override void Vuela()
        {
            D.Cae(new() { s = HOJA, cuadros = 6, n = 15, tam = (18, 34), vel = 34, gira = .35, mece = 44, sem = 4 }); D.Chispas(new() { n = 4, c = CHISPA, r = 20 });
            // un fantasmita que ronda entre las lapidas, al fondo
            if (D.modo != D.normal) { double a = D.t * .16, x = D.W * (.55 + .27 * Math.Sin(a)), y = D.y0 - (112 + 16 * Math.Sin(D.t * .8)) * D.e, ap = D.Hace(D.elige) < 4 ? 0 : 1; D.Sp(I.fantasma, x, y, new() { h = 74 * D.e, al = .55 * ap * D.Z(x, y - 20), voltea = Math.Cos(a) > 0, giro = .06 * Math.Sin(D.t * 1.1) }); }
            // tres murcielagos lejos, dando vueltas
            for (int i = 0; i < 3; i++) { double a = D.t * (.20 + .05 * i) + i * 2.1, x = D.W * (.5 + .52 * Math.Sin(a)), y = (D.modo == D.atraccion ? 250 : 150) + 60 * Math.Sin(a * 1.9 + i) + i * 22, h = 26 + 7 * i; D.Sp(Bate(i * 3.7), x, y, new() { h = h, al = .9 * D.Z(x, y), giro = .14 * Math.Cos(a) }); }
            // el fantasma que sale de atras de la portada
            double u = D.Hace(D.elige); double[] P = D.portada;
            if (u < 3.6 && D.modo != D.normal && P != null)
            {
                bool ex = D.modo == D.extendido; double x0 = ex ? P[0] + 20 : P[0] + 70, y0 = ex ? D.y0 + 66 : 300, y1 = ex ? D.y0 - 66 : 196, s = D.Sv(u / .75), v = D.Sv((u - 1.35) / 2.1), x = x0 + (ex ? 1010 : 800) * v * v * (1 - .0) + 22 * Math.Sin(u * 3.2) * (1 - v), y = y0 + (y1 - y0) * s + (ex ? -18 : 42) * Math.Sin(D.PI * v) - (ex ? 20 : 26) * v + 7 * Math.Sin(u * 4.2), h = (ex ? 112 : 150) * (.7 + .3 * s), al = D.Lim((3.6 - u) / .8);
                D.Luz(x, y, h * .55, C(150, 214, 255), .34 * al * s);
                for (int i = 0; i < 2; i++) D.Sp(I.niebla, x0 + (i == 1 ? 70 : -60) + (i == 1 ? 26 : -30) * u, (ex ? D.y0 - 10 : 262) - 16 * u, new() { h = 44 + 18 * u, al = .8 * D.Sv(u / .5) * D.Lim((2.4 - u) / 1.2), voltea = i == 1, sx = .8 });
                D.Sp(I.fantasma, x, y, new() { h = h, al = .96 * al, voltea = v <= .02, giro = .10 * Math.Sin(u * 3) + .20 * Math.Sin(D.PI * v) });
            }
        }
        // cuando sale «Lo mas pedido», la fila del piso se hace chica (como si se hiciera para atras) para no quedar bajo el quinto renglon
        internal override void Abajo() { double k = 1 - .50 * D.Sv(D.lis), e = D.e, p = D.pie; D.e = e * k; D.pie = p / k; Piso(); D.e = e; D.pie = p; }
        private void Piso()
        {
            double W = D.W; bool at = D.modo == D.atraccion; double um = D.Hace(D.moneda);
            D.Pon(I.cerca, 290, 58, new() { lejos = true, sombra = 0 }); D.Pon(I.cerca, 926, 56, new() { lejos = true, sombra = 0 }); D.Pon(I.lapidacuervo, 300, 98, new() { lejos = true, pared = true, sombra = 0 });
            D.Pon(I.casa, 1118, 178, new() { pared = true, sombra = .6 }); D.Pon(I.arbol, 116, 180, new() { sombra = .5 });
            D.Pon(I.lapida, 222, 82, new() { sombra = 0 }); D.Pon(I.lapidacuervo, 904, 104, new() { voltea = true, sombra = 0 }); D.Pon(I.lapida, 838, 64, new() { lejos = true, giro = .05, sombra = 0 }); D.Pon(I.escoba, 560, 104, new() { giro = -.17, sombra = 0 });
            D.Pon(I.caldero, 490, 112, new() { sombra = 0 }); D.Pon(I.gato, 656, 96, new() { sombra = 0 }); D.Pon(I.velas, 430, 52, new() { sombra = 0 }); D.Pon(I.velas, 958, 50, new() { voltea = true, sombra = 0 });
            D.Pon(I.calabazita, 784, 36, new() { sombra = 0 }); D.Pon(I.calabazita, 86, 34, new() { voltea = true, sombra = 0 }); D.Pon(I.calabazita, 1196, 38, new() { sombra = 0 });
            // las calabazas (serias o muertas de risa)
            for (int i = 0; i < 5; i++)
            {
                double x = CALX[i], r = Risa(x), u = um - x / W * .75; int n = CALN[i];
                D.Pon(n == I.calabaza && r > .25 ? I.calabazarie : n, x, CALH[i], new() { pared = true, voltea = i % 2 == 1, giro = r * .085 * Math.Sin(u * 34 + i), sy = 1 + r * .07 * Math.Abs(Math.Sin(u * 17 + i)), sombra = 0 });
            }
            D.Fila();
            if (D.modo != D.normal)
            {
                double e = D.e, B = D.y0 + 2 - D.pie * e;
                // el buho en la lapida: parpadea y voltea con la musica
                D.Sp(D.Mod(D.t, 4.7) < .16 || D.Mod(D.t + 1.9, 7.3) < .14 ? I.buhocierra : I.buho, 222, B - 70 * e, new() { h = 58 * e, ay = .98, giro = .07 * Math.Sin(D.t * .9) * (D.suena ? 1.6 : 1) });
                // la luz de cada calabaza sigue el bajo
                for (int i = 0; i < 5; i++) { double x = CALX[i], h = CALH[i], r = Risa(x); D.Luz(x, B - h * e * .36, h * e * (.38 + .16 * r), C(255, 142, 30), .30 + .62 * D.golpe + .5 * r + .05 * Math.Sin(D.t * 7 + i * 2)); }
                // ventanas de la casa: cada una con su banda
                RocolaOsF6Punto[] pc = D.Puntos(I.casa);
                for (int i = 0; i < pc.Length; i++) { double h = 178 * e, w = h * 199 / 212, X = 1118 + (pc[i][0] - .5) * w, Y = B - (1 - pc[i][1]) * h, k = D.b[i % 8], ti = Math.Sin(D.t * 13 + i * 5) * Math.Sin(D.t * 2.3 + i * 3) > .82 ? .35 : 1; D.Luz(X, Y, 17 * e, C(255, 170, 60), (.40 + .62 * k) * ti); }
                // el gato: ojos que brillan
                double gw = 96 * e, gh = 96 * e; if (D.Mod(D.t, 5.3) > .18) foreach (var p in D.Puntos(I.gato)) D.Luz(656 + (p[0] - .5) * gw, B - (1 - p[1]) * gh, 8 * e, C(190, 255, 60), .75);
                for (int j = 0; j < 2; j++)
                {
                    double x = VLX[j], h = VLH[j]; int i = 0;
                    foreach (var p in D.Puntos(I.velas)) { double w = h * e * 82 / 84, q = x == 958 ? 1 - p[0] : p[0]; D.Luz(x + (q - .5) * w, B - (1 - p[1]) * h * e, 10 * e, C(255, 180, 80), .6 * D.Late(D.vela, i + x)); i++; }
                }
                // el caldero hierve: mas burbujas con mas musica
                double cx = 490, cy = B - 90 * e; D.Luz(cx, cy, 42 * e, C(110, 240, 50), .28 + .34 * D.golpe, 30 * e); D.Luz(cx, B - 8 * e, 40 * e, C(255, 130, 40), .4 * D.Late(D.vela, 3), 15 * e);
                for (int i = 0; i < 7; i++) { double s = i * 4.7, P = 1.5 + 1.1 * D.Az(s), n = Math.Floor(D.t / P + D.Az(s + 1)), u = D.Mod(D.t / P + D.Az(s + 1), 1), k = .35 + .65 * D.b[i], x = cx + (D.Az(s + n) - .5) * 74 * e + 5 * Math.Sin(u * 9 + s), y = cy - u * (26 + 54 * k) * e, r = (7 + 12 * k) * e * (u > .92 ? 1 + (u - .92) * 7 : 1); D.Sp(I.burbuja, x, y, new() { h = r, al = u > .92 ? (1 - u) / .08 : Math.Min(1, u * 8) }); }
                // dulces que avientan al reirse
                if (um < 4) for (int i = 0; i < 5; i++) { double x = CALX[i], h = CALH[i], u = um - x / W * .75 - .12; if (u > 0) Avientan(x, B - h * e * .6, u, new() { n = 6, v = (390 + 40 * (i % 2)) * (.45 + .55 * e), tam = (20 * (.5 + .5 * e), 29 * (.5 + .5 * e)), dur = 2.3, abre = 96, sem = i * 17 + D.Veces(D.moneda) * 5, piso = D.y0 - (at ? 4 : 18) }); }
            }
            D.Suelo(I.suelo, new() { n = 2, alto = .8 });
        }
        // la nube de murcielagos: sale de la rama, pasa por delante de la portada y se va por arriba de los titulos
        internal override void Delante()
        {
            double u = D.Hace(D.cambia), um = D.Hace(D.moneda);
            // en la pared: junto a los creditos se asoman tres calabazas, se rien y avientan sus dulces
            if (D.modo == D.normal && um < 3.3)
            {
                double pie0 = D.H - 1024;   // lo de junto a los creditos se mide desde abajo (a 1024x768 el alto de cuentas es 960)
                D.Luz(1195, 948 + pie0, 95, C(255, 150, 40), .8 * D.Lim(um * 8) * D.Lim((1.7 - um) * 1.2), 34);
                if (!D.ocupada) for (int i = 0; i < 3; i++)
                {
                    int n = TRES[i]; double v = um - .14 * i, s = D.Sv(v / .25) * D.Sv((3.3 - um - .06 * i) / .3), x = 868 - 66 * i, h = TH[i], ri = v > .3 && v < 2.3 ? 1 : 0, b = 984 + pie0; if (v <= 0 || s <= 0) continue; double sal = v < .5 ? 22 * Math.Sin(D.PI * v / .5) : 0;
                    D.Luz(x, b - h * .42 - sal, h * .7 * s, C(255, 142, 30), .5 + .3 * ri); D.Sp(n == I.calabaza && ri != 0 ? I.calabazarie : n, x, b - sal, new() { h = h * s, ay = .94, giro = ri * .09 * Math.Sin(v * 30 + i), sy = 1 + ri * .07 * Math.Abs(Math.Sin(v * 15 + i)) });
                    Avientan(x, b - h * .6, v - .35, new() { n = 4, v = 235, tam = (20, 25), dur = 2.3, abre = 80, lado = -52, sem = i * 13 + D.Veces(D.moneda) * 5, piso = 986 + pie0 });
                }
            }
            if (u < 3)
            {
                bool nor = D.modo == D.normal, ex = D.modo == D.extendido; int n = nor ? 8 : 17; double W = D.W;
                for (int i = 0; i < n; i++)
                {
                    double s = i * 5.3 + D.Veces(D.cambia) * 3, k = (u - .45 * D.Az(s)) / (1.7 + .7 * D.Az(s + 1)); if (k <= 0 || k >= 1) continue; double x = -90 + (W + 180) * Math.Pow(k, 1.12), d = (D.Az(s + 2) - .5), q = D.Sv((x - 330) / 250); double y = ex ? D.y0 - 70 - 70 * D.Az(s + 2) + 26 * Math.Sin(k * 7 + s) : nor ? D.Mez(860, 150, k) + d * 260 : D.Mez(470 + d * 300, 262 + d * 70, q); y += 14 * Math.Sin(u * 9 + s); double h = (nor ? 34 : ex ? 38 : 50) + (nor ? 16 : ex ? 24 : 44) * D.Az(s + 3);
                    D.Sp(Bate(s, u * 2.2), x, y, new() { h = h, al = Math.Min(Math.Min(1, k * 9), (1 - k) * 9), giro = -.22 * Math.Cos(k * 5 + s) });
                }
            }
            // en la pared el fantasma sale del disco elegido
            double w = D.Hace(D.elige);
            if (w < 2.2 && D.modo == D.normal && D.portada != null) { double a = D.portada[0], b = D.portada[1], k = D.Sv(w / 2.2); D.Sp(I.fantasma, a + 20 * Math.Sin(w * 4), b - 40 - 150 * k, new() { h = 96, al = .9 * Math.Min(Math.Min(1, w * 4), (2.2 - w) * 2), giro = .12 * Math.Sin(w * 4) }); }
        }
        // lo muy propio: aranas que bajan de la barra de letras por entre los discos, y de donde se escribe
        private static void Baja(double x, double y, double l, double s, double f) { D.Cuelga(I.arana, x, y, l * (.55 + .45 * Math.Sin(D.t * .45 + f)), new() { h = s, hilo = 0xe4eafc, gr = 1.1, ay = .08, amp = .10, fase = f }); }
        // telaranas en los rincones donde no hay letras; detras de un numero, apenas se notan
        private static void Te(double X, double Y, double s, bool v, bool ab = false, double al = .85) { D.Sp(I.telita, X, Y, new() { h = s, ax = 0, ay = 0, voltea = v, sy = ab ? -1 : 1, al = al }); }
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.lista && b + h < 880) D.Tira(I.chorros, a + 10, b + h - 2.5, w - 20, 25.2);
            if (t == D.letras) { Baja(222, b + h, 74, 30, 0); Baja(846, b + h, 120, 34, 2.4); } else if (t == D.buscar) Baja(a + w - 70, b + h, 86, 40, 1); else if (t == D.lista && w > 300) Baja(a + 14, b + h, 30, 34, 3);
            if (t == D.barra)
            {
                if (D.modo != D.extendido) Te(0, b, 62, false);
                if (D.modo == D.normal && D.ocupada) D.Estalla(DULCES, 1196, b + 26, D.Hace(D.moneda), new() { n = 18, v = 300, g = 430, abre = 176, dur = 1.6, tam = (16, 22), sem = D.Veces(D.moneda) * 5 });   // (sin lugar para las calabazas)
            }
            else if (t == D.buscar) { Te(a + w, b, 46, true); Te(a + w, b + h, 46, true, true); }
            else if (t == D.lista) { Te(a, b, 72, false, false, .34); Te(a + w, b, 72, true, false, .34); }
            else if (t == D.panel) { Te(a + w, b + h, 40, true, true); Te(a, b + h, 40, false, true); }
        }
        // en la pared: un murcielago dormido cuelga de la esquina del disco elegido; al mover la eleccion se despierta, aletea y se vuelve a colgar
        internal override void Elegido(double a, double b, double m)
        {
            if (m < 1.15) { double k = m / 1.15; D.Sp(Bate(1, m * 4), a + 22 + 20 * Math.Sin(k * 6), b + 6 - 26 * Math.Sin(D.PI * k), new() { h = 50, giro = .2 * Math.Sin(k * 9) }); }
            else D.Sp(I.murcicuelga, a + 20, b + 1, new() { h = 58, ay = .03, giro = .06 * Math.Sin(D.t * 1.4) });
        }
    }
}
