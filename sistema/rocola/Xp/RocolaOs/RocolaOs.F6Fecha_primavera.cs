// LAS FECHAS NUEVAS: LA PRIMAVERA (Pruebas/Fechas60/maqueta/f/primavera.js). Moneda: brota y se abre un girasol que se queda en el jardin. Elegir: de atras de la portada
// sale una parvada de monarcas. Cambia la cancion: una ola de viento acuesta el pasto y se lleva los petalos. La musica: los girasoles cabecean, cada uno con su banda.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_primavera : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "primavera"; } }
        internal F6Fecha_primavera()
        {
            pie = 7; nombre = "Primavera"; dias = "21 de marzo"; aurora = new[] { C(255, 122, 120), C(120, 222, 110), C(255, 214, 84), C(120, 190, 255) };
            arriba = new RocolaOsF6Viste { img = I.hiedra, alto = 31, sube = .62, en = En(barra: .77, buscar: .66, panel: .62, lista: .88, boton: .68, letras: .48, tarjeta: .60, pastilla: .50, marco: .80, casilla: .53, cubo: 1) };
            abajo = new RocolaOsF6Viste { img = I.guias, alto = 36, sube = .06, en = En(buscar: .46, letras: .46, boton: .44, panel: .46, cubo: .86) };
            esquina = new RocolaOsF6Viste { img = I.rincon, tam = 74, ax = .22, ay = .24, en = En(lista: .95, panel: .7, buscar: .6), cuales = new[] { 0, 1 } };
            gorro = new RocolaOsF6Gorro { img = I.corona, alto = .62, dy = .50, giro = .06 };
            onda = new uint[] { 0x8fe35c, 0x58c048, 0xffa9c8 };
            cabeza = new RocolaOsF6Cabeza { img = I.catarina0, alto = 25, dy = -7, luz = C(255, 190, 150) };
        }
        private static readonly int[] PETALO = { I.petalo0 }, FLORES = { I.floramarilla, I.florrosa, I.florblanca, I.florfucsia }, RAFAGA = { I.florrosa, I.floramarilla, I.florblanca },
            CAEN = { I.petalo0, I.floramarilla, I.petalo2, I.florblanca, I.florfucsia };
        // los textos que libre() respeta: con la lista, en la atraccion y en «ahora suena»
        private static readonly double[] LIBRE_LISTA = { 60, 120, 1000, 880 }, LIBRE_AT = { 616, 326, 1262, 722 },
            LIBRE_EX = { 205, 90, 1275, 540, 20, 702, 240, 732, 292, 740, 640, 876, 655, 700, 1262, 1024, 284, 980, 420, 1020 };
        // donde descansan las mariposas
        private static readonly double[] P_AT = { 66, 730, 300, 840, 598, 762, 760, 820, 1000, 790, 1216, 742, 1250, 300, 1120, 196, 30, 300, 210, 214 },
            P_OT = { 66, 560, 250, 622, 470, 640, 760, 630, 1010, 606, 1216, 560, 1262, 330, 1140, 150, 30, 330, 150, 170 };
        private static readonly double[] MH = { 46, 30, 40, 28 }; private static readonly int[] MI = { 0, 3, 5, 7 };
        private static readonly double[] C_AT = { 330, 196, 0, 812, 196, 0, 1096, 178, 1, 190, 176, 0 }, C_OT = { 322, 162, 0, 812, 162, 0, 1090, 158, 1, 190, 158, 0 };
        private static readonly int[] COLIBRI = { 0, 1, 2, 1 };
        private static readonly double[] SX = { 604, 1018, 546, 722 }, SH = { 138, 138, 128, 134 };

        private static int Ping(double u, int n) { double v = ((u % 1) + 1) % 1 * 2 * (n - 1); return (int)D.Round(v > n - 1 ? 2 * (n - 1) - v : v); }
        // una mariposa: monarca (5 cuadros) o azulita (3); f: que tan rapido aletea (0 = posada, abre y cierra despacio)
        private static void Mari(bool monarca, double a, double b, double h, double f, double giro, double al = double.NaN)
        {
            int n = monarca ? 5 : 3; D.Sp((monarca ? I.monarca0 : I.azulita0) + Ping(f, n), a, b, new O { h = h, giro = giro, al = al });
        }
        // la rafaga de cuando cambia la cancion: va de izquierda a derecha; devuelve cuanto se acuesta lo que esta en a
        private static double Soplo(double a) { double u = D.Hace(D.cambia); if (u > 3.4) return 0; double d = u - .15 - a / D.W * 1.15; return d < 0 ? 0 : Math.Exp(-d * 1.9) * Math.Sin(Math.Min(1, d * 5) * 1.57) * (1 + .35 * Math.Sin(d * 9)); }
        // cuanto se ve algo que vuela por delante: solo se apaga sobre los textos (la portada si se puede cruzar)
        private static double Libre(double a, double b)
        {
            bool at = D.modo == D.atraccion; double[] Q = D.lis > .5 ? LIBRE_LISTA : (at ? LIBRE_AT : LIBRE_EX); double v = 1;
            for (int i = 0; i < Q.Length; i += 4) { double dx = Math.Max(Math.Max(Q[i] - a, 0), a - Q[i + 2]), dy = Math.Max(Math.Max(Q[i + 1] - b, 0), b - Q[i + 3]); v *= D.Sv(Math.Sqrt(dx * dx + dy * dy) / 34); }
            return v;
        }
        // petalos y florecitas que brincan, caen al pasto, rebotan tantito y ahi se quedan un momento
        private static void Sueltan(int[] l, double a, double b, double u, int nn, double vv, double t0, double t1_, double dur, double abre, double sem, double piso)
        {
            if (u < 0 || u > dur) return; const double g = 620; double F0 = piso;
            for (int i = 0; i < nn; i++)
            {
                double q = sem + i * 4.13, an = (-90 + (D.Az(q) - .5) * abre) * D.PI / 180, v = vv * (.45 + .55 * D.Az(q + 1)), h = t0 + (t1_ - t0) * D.Az(q + 2), vy = -Math.Sin(an) * v, vx = Math.Cos(an) * v, F = F0 - 6 * D.Az(q + 3), t1 = (vy + Math.Sqrt(vy * vy + 2 * g * Math.Max(1, F - b))) / g, c = Math.Min(u, t1), d = Math.Max(0, u - t1), X = a + vx * (c + .10 * (1 - Math.Exp(-4 * d))), Y = d != 0 ? F - 10 * Math.Abs(Math.Sin(d * 7)) * Math.Exp(-4 * d) : b - vy * c + .5 * g * c * c;
                D.Sp(l[i % l.Length], X, Y, new O { h = h * D.Lim(u * 7), al = D.Lim((dur - u) * 1.8), giro = q + c * 5 * (D.Az(q + 4) - .5), sy = d != 0 ? .6 : 1 });
            }
        }
        private static double Mece(double a, int i, double k = 1) { return .030 * D.Racha(a) * (.5 + .5 * D.ca) + .018 * Math.Sin(D.t * 1.3 + i * 1.9) * D.ca + (D.suena ? .055 * (D.b[i % 8] - .35) * (i % 2 != 0 ? 1 : -1) : 0) * k + .42 * Soplo(a) * k; }
        // un girasol parado: tallo y cabeza aparte, para que cabecee con su banda. ab: 0 a 4 (que tan abierto)
        private static void Girasol(double a, double by, double h, int i, double mira = 0, int ab = 4, double sy = 1, double tt = 0)
        {
            double g = Mece(a, i, .55);
            D.Sp(I.tallo, a, by, new O { h = h * sy, ay = .985, giro = g * .6, voltea = i % 2 == 1 }); double L = h * sy * .93, X = a + Math.Sin(g * .6) * L, Y = by - Math.Cos(g * .6) * L, no = D.suena ? D.b[i % 8] : .3, T = h * D.Or(tt, .60) * (ab == 4 ? 1 : .86);
            D.Sp(I.girasol0 + ab, X + mira * 4, Y + 3 * no, new O { h = T * (1 + .05 * no), giro = g * 1.3 + .10 * Math.Sin(D.t * 1.1 + i) + (D.suena ? .16 * (no - .4) * (i % 2 != 0 ? 1 : -1) : 0) + mira * .22, sy = 1 - .13 * no });
        }
        // se abren florecitas alrededor de una pastilla de la barra (la de los creditos con la moneda, la de la cola al elegir)
        private static void Brotan(double a, double b, double w, double h, double u)
        {
            if (u > 3.2) return;
            for (int i = 0; i < 9; i++) { double k = i / 8.0, v = u - .09 * i, s = D.Lim(v / .35) * D.Lim((3.2 - u) / .6); D.Sp(FLORES[i % 4], a + 6 + (w - 12) * k, b + (i % 2 != 0 ? h + 1 : -1), new O { h = 19 * s * (1 + .25 * Math.Sin(D.PI * D.Lim(v / .5))), giro = (1 - s) * 2 + i }); }
        }
        // en la pared, con la moneda: junto a los creditos se van abriendo girasoles, uno tras otro, y sueltan petalos
        private static void Abren(double u)
        {
            if (u > 3.4) return;
            for (int i = 0; i < 14; i++) { double q = i * 3.7, d = u - .5 - .09 * i; if (d <= 0 || d > 1.9) continue; D.Vuelta(I.petalo0, 6, d * 1.3 + D.Az(q), 868 - 60 * (i % 5) - (60 + 110 * D.Az(q + 1)) * d, 950 + 22 * Math.Sin(d * 2.4 + q), new O { h = 15 + 9 * D.Az(q + 2), giro = d * 2 + q, al = D.Lim(d * 5) * D.Lim((1.9 - d) * 2) }); }
            for (int i = 0; i < 5; i++) { double v = u - .16 * i, f = D.Lim((3.4 - u - .08 * (4 - i)) / .45), s = D.Lim(v / .3) * f; if (v <= 0 || s <= 0) continue; D.Sp(I.girasol0 + (int)Math.Floor(D.Lim((v - .1) / .6) * 4.01), 872 - 62 * i, 955, new O { h = (58 - 4 * i) * s * (1 + .12 * Math.Sin(D.PI * D.Lim((v - .5) / .4))), giro = (1 - D.Lim(v / .8)) * -1.6 + .12 * Math.Sin(D.t * 2 + i) }); }
        }
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.lista && b + h < 880) D.Tira(I.guias, a + 10, b + h - 1.6, w - 20, 27.0);
            double x = D.t;
            if (t == D.boton && a < 600) { double f = D.Hace(D.elige) < 1.2 || D.Hace(D.mueve) < .5 ? x * 2.6 : .12 + .10 * Math.Sin(x * 1.5) + (Math.Sin(x * .7) > .8 ? x * 1.2 % 1 * .4 : 0); Mari(true, a + w - D.Hueco(94), b + h * .50, 40 * D.Cabe(36), f, .16); }
            else if (t == D.boton) { double v = (x * .045) % 1, k = v < .5 ? v * 2 : 2 - v * 2; D.Sp(I.catarina0 + (int)(Math.Floor(x * 5) % 2), a + w - D.Hueco(87) + 34 * (k - .5) * D.Cabe(90), b + h - 14, new O { h = 23, voltea = v >= .5 }); }
            else if (t == D.buscar) Mari(true, a + w - 70, b - 2, 46, .13 + .11 * Math.Sin(x * 1.4), .14);
            else if (t == D.lista) { double v = (x * .02) % 1, k = v < .5 ? v * 2 : 2 - v * 2; D.Sp(I.catarina0 + (int)(Math.Floor(x * 5) % 2), a + w * (.15 + .7 * k), b - 12, new O { h = 22, voltea = v >= .5, al = D.EntreHojas(.15 + .7 * k) }); Mari(false, D.EnHojas(a + w - 96, a, w), b - 8, 34, .2 + .18 * Math.Sin(x * 1.2), -.1); }
            else if (t == D.panel) Mari(false, a + w - 70, b - 6, 34, .2 + .18 * Math.Sin(x * 1.2), -.1);
            else if (t == D.barra && D.sinF) { Brotan(1124, 931, 142, 34, D.Hace(D.moneda)); Brotan(916, 931, 197, 34, D.Hace(D.elige)); }
            else if (t == D.cubo && D.qui > .02) { double k = D.Sv(D.qui * 1.1), X = a + w * .80; Mari(true, X + (1 - k) * 90, b - 8 - (1 - k) * 70, 62, k < .98 ? x * 3 : .12 + .11 * Math.Sin(x * 1.6), .10 + (1 - k) * .4, D.Lim(D.qui * 3)); }
        }
        private static void Cu(int n, double X, double y, double l, double h, double e, double s, bool voltea = false) { D.Cuelga(n, X, y, l, new O { h = h * e, hilo = 0, gira = 1.15, amp = .055 + .30 * s, voltea = voltea }); }
        private static double M(int i) { return 1 + (D.suena ? .045 * D.b[i] : 0); }
        internal override void Arriba()
        {
            double e = D.modo == D.atraccion ? 1 : .82, w = D.W / 2 - 46, s = Math.Exp(-D.Hace(D.cambia) * 1.3); O A = new() { amp = 2.6 + 13 * s, n = 14 };
            Cu(I.glicina, 262, 58, 4, 150 * M(1), e, s); Cu(I.glicinablanca, 352, 78, 4, 122 * M(3), e, s); Cu(I.glicina, 446, 74, 4, 134 * M(5), e, s, true);
            Cu(I.glicina, 838, 74, 4, 134 * M(4), e, s, true); Cu(I.glicinablanca, 934, 78, 4, 122 * M(2), e, s); Cu(I.glicina, 1022, 58, 4, 150 * M(6), e, s);
            for (int k = 0; k < 2; k++) D.Ondea(I.rama, k == 1 ? D.W - w - 58 : 58, -24, w, A with { fase = k * 2, voltea = k == 1 });
            for (int i = 0; i < 2; i++) { double g = .022 * D.Racha(i == 1 ? 1200 : 60) + .02 * Math.Sin(D.t * .9 + i * 2) + .07 * s * (i == 1 ? 1 : -1); D.Sp(I.cascada, i == 1 ? D.W + 4 : -4, -14, new O { h = 200 * e, ax = .02, ay = .02, voltea = i == 1, giro = g }); }
            D.Sp(I.ramillete, D.W / 2, -12, new O { h = 134 * e, ay = .12, giro = .016 * Math.Sin(D.t * 1.1) + .05 * s });
        }
        internal override void Vuela()
        {
            double x = D.t; bool at = D.modo == D.atraccion; double y0 = D.y0, so = D.Hace(D.cambia);
            D.Cae(new() { s = PETALO, cuadros = 6, n = 15, tam = (13, 27), vel = 27, gira = .22, mece = 34, sem = 5 });
            // las semillas de diente de leon, que se las lleva el aire
            int nv = (int)D.Round(6 * D.cuota);
            for (int i = 0; i < nv; i++) { double q = i * 7.7, v = 9 + 7 * D.Az(q), X = D.Mod(D.Az(q + 1) * D.W + D.Reloj(i, v * (1 + D.viento * .4)) + 260 * (so < 3 ? 1 - Math.Exp(-so * 1.4) : 1), D.W + 80) - 40, Y = y0 - 90 - D.Az(q + 2) * (y0 - 300) + 26 * Math.Sin(x * .4 + q); D.Sp(I.vilano, X, Y, new O { h = 26 + 14 * D.Az(q + 3), giro = .35 + .25 * Math.Sin(x * .7 + q), al = .9 * D.Z(X, Y) }); }
            // la rafaga: petalos que cruzan con el viento
            if (so < 2.6)
            {
                int nr = (int)D.Round(60 * D.cuota);
                for (int i = 0; i < nr; i++)
                {
                    double q = i * 3.3 + D.Veces(D.cambia) * 17, d = so - .5 * D.Az(q), X = -60 + d * (620 + 420 * D.Az(q + 1)), Y = y0 - 24 - Math.Pow(D.Az(q + 2), 1.3) * (at ? 330 : 230) - 40 * Math.Sin(d * 3 + q);
                    O o = new() { h = 20 + 20 * D.Az(q + 3), giro = d * 3 + q, al = D.Z(X, Y, 30) * D.Lim((2.6 - so) * 2) };
                    if (d > 0) { if (i % 4 != 0) D.Vuelta(I.petalo0, 6, d * 1.6 + D.Az(q), X, Y, o); else D.Sp(RAFAGA[(i >> 2) % 3], X, Y, o); }
                }
            }
            if (D.modo == D.normal) { for (int i = 0; i < 2; i++) { double X = D.Mod(x * (16 + 7 * i) + i * 600, D.W + 120) - 60, Y = 560 + 150 * Math.Sin(x * .21 + i * 3) + 30 * Math.Sin(x * 1.3 + i); Mari(true, X, Y, 44, x * 1.7 + i * .4, .3); } return; }
            // las mariposas van de flor en flor: descansan y vuelan a la siguiente
            double[] P = at ? P_AT : P_OT; int np = P.Length / 2;
            for (int j = 0; j < 4; j++)
            {
                bool mon = j == 0 || j == 2; double h = MH[j]; int i = MI[j];
                double T = 7.2 + i * .45; long n = (long)Math.Floor(x / T + i * .31); double u = (x / T + i * .31) % 1;
                int ia = (int)((n * 3 + i) % np) * 2, ib = (int)((n * 3 + 3 + i) % np) * 2;
                double k = D.Sv(D.Lim((u - .42) / .58)); bool vu = u > .42; double ar = Math.Sin(D.PI * k), X = D.Mez(P[ia], P[ib], k) + 22 * ar * Math.Sin(x * 2.3 + i), Y = D.Mez(P[ia + 1], P[ib + 1], k) - 70 * ar + 13 * ar * Math.Sin(x * 4.1 + i * 2);
                Mari(mon, X, Y, h * D.Mez(1, D.e < 1 ? .86 : 1, 1), vu ? x * 3.1 + i * .3 : .12 + .11 * Math.Sin(x * 1.4 + i), vu ? .45 * Math.Sign(P[ib] - P[ia]) * ar + .1 : .10 * Math.Sin(i), D.Z(X, Y, 40));
            }
            // el colibri prueba las glicinas
            {
                double[] Cc = at ? C_AT : C_OT; const double T = 6.5; long n = (long)Math.Floor(x / T); double u = (x / T) % 1; int ia = (int)(n % 4) * 3, ib = (int)((n + 1) % 4) * 3;
                double k = D.Sv(D.Lim((u - .72) / .28)), X = D.Mez(Cc[ia], Cc[ib], k) + 3 * Math.Sin(x * 2.1), Y = D.Mez(Cc[ia + 1], Cc[ib + 1], k) + 4 * Math.Sin(x * 1.7) + 34 * Math.Sin(D.PI * k); bool iz = k > 0 && k < 1 ? Cc[ib] < Cc[ia] : Cc[ia + 2] != 0;
                D.Sp(I.colibri0 + COLIBRI[(int)(Math.Floor(x * 22) % 4)], X, Y, new O { h = at ? 78 : 62, voltea = iz, giro = (iz ? 1 : -1) * (.10 - .35 * Math.Sin(D.PI * k)), al = D.lis > .5 ? 0 : D.Z(X, Y, 26) });
            }
        }
        // cuando sale «Lo mas pedido» todo el jardin se achica, para no estorbar el quinto renglon
        internal override void Abajo()
        {
            double k = 1 - .52 * D.Sv(D.lis), e = D.e, p = D.pie; D.e = e * k; D.pie = p / k; Jardin(); D.e = e; D.pie = p;
        }
        private static void Flor(int n, double x, double alto, double al = double.NaN, bool lejos = false, bool pared = false, bool voltea = false, double baja = double.NaN, double giro = double.NaN)
        { D.Pon(n, x, alto, new O { sombra = 0, lejos = lejos, pared = pared, voltea = voltea, al = al, baja = baja, giro = giro }); }
        private void Jardin()
        {
            bool at = D.modo == D.atraccion, no = D.modo == D.normal; double e = D.e, y = D.y0 + 2 - D.pie * (no ? .3 : e);
            // en la pared van ordenadas de izquierda a derecha, con los dos tallos de las orillas
            if (no) Flor(I.tallo, 62, 150, pared: true);
            if (no) { Flor(I.mata, 164, 72, giro: Mece(164, 6, .7)); Flor(I.arbolamarillo, 222, 172, 1.2, true, giro: Mece(222, 1, .22)); Flor(I.tulipanrosa, 300, 100, pared: true, giro: Mece(300, 3)); Flor(I.tulipanamarillo, 356, 84, giro: Mece(356, 2)); Flor(I.cerca, 420, 104, 1.25, true); }
            else { Flor(I.arbolamarillo, 222, 172, 1.2, true, giro: Mece(222, 1, .22)); Flor(I.cerca, 420, 104, 1.25, true); Flor(I.arbolrosa, 1078, 143, 1.2, true, giro: Mece(1078, 2, .22)); Flor(I.tulipanrosa, 300, 100, pared: true, giro: Mece(300, 3)); Flor(I.mata, 164, 72, giro: Mece(164, 6, .7)); Flor(I.tulipanamarillo, 356, 84, giro: Mece(356, 2)); }
            Flor(I.hongos, 476, 96, pared: true, baja: -.10);
            Flor(I.tulipancoral, 668, 98, pared: true, giro: Mece(668, 5)); Flor(I.caracol, 770, 80, baja: -.20); Flor(I.regadera, 888, 112, pared: true, baja: -.12); Flor(I.tulipanamarillo, 978, 94, pared: true, voltea: true, giro: Mece(978, 0));
            if (no) { Flor(I.arbolrosa, 1078, 143, 1.2, true, giro: Mece(1078, 2, .22)); Flor(I.tallo, 1218, 150, pared: true); }
            D.Fila();
            if (no)
            {
                double u = D.Hace(D.moneda), v = u < 3 ? u : 9, cr = 1 + .55 * Math.Sin(D.PI * D.Lim(v / 2.8)); int ab = v > 1 ? 4 : (int)Math.Floor(D.Lim((v - .1) / .6) * 4.01);
                for (int j = 0; j < 2; j++) { double X = j == 0 ? 14 : 1266; int i = j == 0 ? 0 : 5; D.Sp(I.girasol0 + ab, X, y - 34 - 2 * D.b[i], new O { h = 27 * cr, giro = .25 * (D.b[i] - .4) + .3 * Soplo(X) + (v < 1 ? (1 - v) * 2 : 0) }); }
            }
            else
            {   // los girasoles del jardin miran al que acaba de brotar
                double u = D.Hace(D.moneda); int n = D.Veces(D.moneda); double nu = n != 0 ? SX[(n - 1) % 4] : 0;
                Girasol(56, y, 166 * e, 0, Mira(u, nu, 56)); Girasol(110, y, 122 * e, 3, Mira(u, nu, 110)); Girasol(1230, y, 160 * e, 5, Mira(u, nu, 1230)); Girasol(1174, y, 124 * e, 2, Mira(u, nu, 1174));
                for (int j = Math.Max(1, n - 4); j <= n; j++)
                {
                    double X = SX[(j - 1) % 4], h0 = SH[(j - 1) % 4], v = j == n ? u : 9, ult = j == n - 4 ? 1 - D.Lim(u / .6) : 1; if (j == n - 4 && u > .6) continue;
                    double cr = v < 3 ? D.Lim(v / .85) : 1, sy = (1 - (1 - cr) * (1 - cr) * (1 - cr)) * (1 + .10 * Math.Sin(D.PI * D.Lim((v - .55) / .7))) * ult; int ab = v >= 3 ? 4 : (int)Math.Floor(D.Lim((v - .55) / .75) * 4.01);
                    if (v < 3.2) D.Luz(X, y - h0 * e * sy * .93, 130 * e * Math.Sin(D.PI * D.Lim((v - .3) / 1.9)), C(255, 214, 90), .8);
                    Girasol(X, y, h0 * e, j + 1, 0, ab, Math.Max(.05, sy), .66);
                    if (v < 3.2) Sueltan(CAEN, X, y - h0 * e * .80, v - .55, 22, 320 * e + 40, 19, 30, 2.6, 220, j * 7, D.y0 - (at ? 16 : 26));
                }
                // la abeja ronda a los girasoles
                double q = D.t * .5; bool m = Math.Floor(q / 7) % 2 != 0; double ax = (m ? 1200 : 84) + 58 * Math.Sin(q * 2.1), ay = y - (196 + 24 * Math.Sin(q * 3.7)) * e;
                D.Sp(I.abeja, ax + 2 * Math.Sin(D.t * 31), ay + 1.6 * Math.Sin(D.t * 37), new O { h = 24 * Math.Max(.8, e), voltea = Math.Cos(q * 2.1) < 0, giro = .12 * Math.Sin(q * 4), al = .35 + .65 * D.Lim(Math.Abs(((q / 7) % 1) - .5) < .47 ? 1 : 0) });
            }
            // las matitas de pasto alto: son las que se acuestan con el viento
            if (!no) for (int i = 0; i < 10; i++) { double a = (i + .5) * D.W / 10 + 34 * Math.Sin(i * 2.7), h = (40 + 14 * D.Az(i)) * (at ? 1 : .74); D.Sp(I.brizna, a, D.y0 - 4, new O { h = h, ay = .96, voltea = i % 3 == 1, giro = Math.Min(.82, Mece(a, i, 1.2) * 1.3 + .35 * Soplo(a)) }); }
            if (at) D.Suelo(I.pasto, new() { n = 2, baja = 4, sobra = 14, alto = .80 });
            // la catarina que cruza el prado
            if (at) { double v = (D.t * .012) % 1; D.Sp(I.catarina0 + (int)(Math.Floor(D.t * 5) % 2), -30 + v * 1340, D.y0 - 15 + 3 * Math.Sin(v * 40), new O { h = 20 }); }
        }
        private static double Mira(double u, double nu, double a) { return u < 3.4 ? Math.Sign(nu - a) * Math.Sin(D.PI * D.Lim(u / 3.4)) : 0; }
        // la parvada: sale de atras de la portada, por sus cuatro orillas, y se va por los huecos que dejan los textos
        internal override void Delante()
        {
            double u = D.Hace(D.elige); bool no = D.modo == D.normal;
            if (no) { double v = D.Hace(D.moneda); Brotan(1124, 931, 142, 34, v); Brotan(916, 931, 197, 34, u); Abren(v); }
            if (u > 3.2 || D.portada == null) return;
            bool at = D.modo == D.atraccion; double cx = D.portada[0], cy = D.portada[1], s = D.portada[2]; int N = no ? 9 : 22; double m = s / 2;
            for (int i = 0; i < N; i++)
            {
                double q = i * 5.3 + D.Veces(D.elige) * 13, d = u - .045 * i; if (d <= 0) continue;
                int l = i % 4; double A0, A1, B0, B1;
                if (l == 0) { A0 = cx - m + s * D.Az(q + 1); A1 = cy - m; } else if (l == 1) { A0 = cx + m; A1 = cy - m * .6 + s * .5 * D.Az(q + 1); } else if (l == 2) { A0 = cx - m + s * D.Az(q + 1); A1 = cy + m; } else { A0 = cx - m; A1 = cy - m * .5 + s * .6 * D.Az(q + 1); }
                if (no) { B0 = cx + (D.Az(q + 2) - .5) * 330; B1 = cy - 150 - 90 * D.Az(q + 3); }
                else if (at) { if (i % 3 == 0) { B0 = 660 + 600 * D.Az(q + 2); B1 = 205 + 100 * D.Az(q + 3); } else if (i % 3 == 1) { B0 = 640 + 600 * D.Az(q + 2); B1 = 745 + 90 * D.Az(q + 3); } else { B0 = -60 + 520 * D.Az(q + 2); B1 = 60 + 190 * D.Az(q + 3); } }
                else { if (i % 3 == 0) { B0 = -40 + 230 * D.Az(q + 2); B1 = 200 + 260 * D.Az(q + 3); } else if (i % 3 == 1) { B0 = 500 + 760 * D.Az(q + 2); B1 = 575 + 70 * D.Az(q + 3); } else { B0 = 30 + 400 * D.Az(q + 2); B1 = 560 + 90 * D.Az(q + 3); } }
                double k = D.Sv(D.Lim(d / 2.3)), e = (1 - k) * (1 - k), f = 2 * k * (1 - k), C0 = A0 + (l == 1 ? 90 : (l == 3 ? -90 : 0)) * (no ? .5 : 1), C1 = A1 + (l == 2 ? 80 : -120) * (no ? .5 : 1), X = e * A0 + f * C0 + k * k * B0 + 15 * Math.Sin(d * 5 + q) * k, Y = e * A1 + f * C1 + k * k * B1 + 15 * Math.Sin(d * 7 + q) * k;
                Mari(i % 4 != 3, X, Y, (no ? 44 : 62) * (.75 + .5 * D.Az(q + 4)) * D.Lim(.25 + d * 1.6), d * (3.1 + D.Az(q + 5)) + i * .2, Math.Max(-.7, Math.Min(.7, (B0 - A0) * .0016)), D.Lim(d * 6) * D.Lim((3.1 - u) * 1.6) * (no ? 1 : Libre(X, Y)));
            }
        }
        // la mariposa que se posa en la esquina del disco elegido: cuando se mueve la eleccion llega volando
        internal override void Elegido(double a, double b, double m)
        {
            double k = D.Sv(D.Lim(m / .75)), X = a + 20 - (1 - k) * 86, Y = b + 3 - (1 - k) * 54 + (1 - k) * k * 60;
            D.Sp(I.florfucsia, a + 7, b + 9, new O { h = 27 * D.Mez(.6, 1, D.Lim(m / .4)), giro = .4 }); D.Sp(I.florrosa, a + 2, b + 30, new O { h = 18 * D.Mez(.6, 1, D.Lim((m - .1) / .4)) });
            Mari(true, X + 12, Y - 4 + .3 * D.marcoBaja, 50, k < 1 ? D.t * 3.4 : .12 + .12 * Math.Sin(D.t * 1.6), -.22 + (1 - k) * .7);
        }
    }
}
