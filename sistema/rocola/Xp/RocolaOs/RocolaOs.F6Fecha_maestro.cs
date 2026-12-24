// LAS FECHAS NUEVAS: EL DIA DEL MAESTRO (Pruebas/Fechas60/maqueta/f/maestro.js). La moneda: suena la campana de la escuela. Elegir: se abre el libro y salen
// brincando las letras. Cambia la cancion: gira el globo terraqueo y en el pizarron se borra lo escrito y el gis escribe otra cosa. La musica: suben y bajan los
// lapices de colores y las cuentas del abaco, uno por banda, y el buho lleva el ritmo.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_maestro : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "maestro"; } }
        internal F6Fecha_maestro()
        {
            pie = 14; nombre = "Día del Maestro"; dias = "15 de mayo"; aurora = new[] { C(64, 196, 140), C(255, 206, 84), C(255, 110, 96), C(96, 176, 255) };
            arriba = new RocolaOsF6Viste { img = I.regla, alto = 33, sube = .76, en = En(barra: .78, buscar: .56, panel: .48, lista: .9, boton: .56, letras: .48, tarjeta: .52, pastilla: .40, marco: .66, casilla: .44, cubo: 1.05) };
            abajo = new RocolaOsF6Viste { img = I.cordon, alto = 38, sube = .10, en = En(buscar: .40, letras: .50, boton: .44, panel: .40, cubo: 1) };
            esquina = new RocolaOsF6Viste { img = I.cantonera, tam = 62, ax = .12, ay = .12, en = En(lista: 1, panel: .8, buscar: .7), cuales = CUALES };
            gorro = new RocolaOsF6Gorro { img = I.birrete, alto = .92, dy = .50, giro = .07 };
            onda = new uint[] { 0xffd24a, 0xff6a5c, 0x57d39a, 0x7cc4ff };
            cabeza = new RocolaOsF6Cabeza { img = I.lapizcab, alto = 62, dy = -3, luz = C(255, 232, 160), giro = .02 };
        }
        private static readonly int[] CUALES = { 0, 1 }, LETRAS = { I.letra0, I.letra1, I.letra2, I.letra3, I.letra4, I.letra5, I.letra6, I.letra7 };
        private static readonly int[] SUBEN = { I.ga, I.gn, I.gb, I.ge, I.gm, I.gc, I.gp, I.gz };
        private static readonly int[] BOTE_O = { 1, 4, 2, 0, 5, 3 }, H1N = { 1, 5, 2 }, H0N = { 4, 0, 3 };
        private static readonly int[] PARED = { I.letra0, I.manzana, I.letra1, I.escuadra, I.taza, I.campana, I.letra2 };
        private static readonly double[] HOJAS_K = { .395, .595, .795 };
        private const double PI2 = Math.PI * 2;

        // letras que saltan, caen, rebotan en el escritorio y se quedan un momento
        private static void Saltan(double a, double b, double u, int n, double V, double tam0, double tam1, double dur, double sem, double abre, double piso)
        {
            if (u < 0 || u > dur) return; const double g = 720; double f = piso;
            for (int i = 0; i < n; i++)
            {
                double q = D.Or(sem, 0) + i * 4.13, an = (-90 + (D.Az(q) - .5) * abre) * D.PI / 180, v = V * (.45 + .55 * D.Az(q + 1)), h = tam0 + (tam1 - tam0) * D.Az(q + 2), vy = -Math.Sin(an) * v, vx = Math.Cos(an) * v, F = f - h * .42, t0 = .05 * i, w0 = u - t0; if (w0 < 0) continue;
                double t1 = (vy + Math.Sqrt(vy * vy + 2 * g * Math.Max(1, F - b))) / g, w = g * t1 - vy, T2 = t1 + .70 * w / g, X, Y, r = (D.Az(q + 3) - .5) * 9;
                if (w0 < t1) { Y = b - vy * w0 + .5 * g * w0 * w0; X = a + vx * w0; r *= 1 - w0 / t1; }
                else if (w0 < T2) { double d = w0 - t1; Y = F - .35 * w * d + .5 * g * d * d; X = a + vx * (t1 + .5 * d); r = .3 * Math.Sin(d * 12); }
                else { Y = F; X = a + vx * (t1 + .5 * (T2 - t1)); r = 0; }
                D.Sp(LETRAS[i % LETRAS.Length], X, Y, new() { h = h * D.Lim(w0 * 6), al = D.Lim((dur - u) * 2.2) * (D.modo == D.atraccion && X > 604 ? D.Lim((Y - h * .5 - 704) / 12) : 1), giro = r });
            }
        }
        // la campana con su badajo: a,b es de donde cuelga y H su alto; u: segundos desde que echaron la moneda
        private static void Campana(double a, double b, double H, double u)
        {
            double k = u < 4.5 ? Math.Exp(-u * .55) * D.Lim((4.5 - u) * 2) : 0, g = .50 * k * Math.Sin(u * 8.2) + .025 * Math.Sin(D.t * 1.2) + (D.suena ? .02 * D.golpe : 0), gb = -.66 * k * Math.Sin(u * 8.2 - .7) + .02 * Math.Sin(D.t * 1.2);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) { double v = u - .10 - .38 * i; if (v <= 0 || v > 1.05) continue; D.Sp(I.son, a + s * H * (.44 + .72 * v), b + H * .60, new() { h = H * (.46 + .72 * v), voltea = s < 0, al = .85 * D.Lim(v * 8) * D.Lim((1.05 - v) * 2), crudo = true }); }
            D.Luz(a + H * .05, b + H * .6, H * .62 * D.Lim(u * 8), C(255, 216, 120), .7 * D.Lim((2 - u) * .8));
            double py = H * .571; D.Sp(I.badajo, a - Math.Sin(g) * py, b + Math.Cos(g) * py, new() { h = H * .464, ay = .077, giro = g + gb }); D.Sp(I.campana, a, b, new() { h = H, ay = 0, giro = g });
        }
        // el buho sabio: cuerpo y cabeza aparte, para que lleve el ritmo, voltee y parpadee
        private static void Buho(double a, double b, double h, double al = 1, double q = 0)
        {
            double x = D.t + q; bool p = D.Mod(x, 5.3) < .13 || D.Mod(x, 8.1) < .13; double um = D.Hace(D.moneda), sal = um < .9 ? Math.Abs(Math.Sin(um * 7)) * (1 - um / .9) * .10 * h : 0, g = (D.suena ? .10 * Math.Sin(x * 3.1) * (.35 + D.b[2]) : .05 * Math.Sin(x * .9)) + .10 * D.Racha(200), y = b - sal;
            D.Sp(I.buho, a, y, new() { h = h, ay = .941, al = al, sy = 1 - .02 * (D.suena ? D.golpe : 0) }); D.Sp(p ? I.buhocara1 : I.buhocara0, a, y - h * .41 + (D.suena ? h * .018 * D.golpe : 0), new() { h = h, ay = .531, giro = g, al = al });
        }
        // el globo terraqueo: quieto con Mexico al frente; cuando algo pasa le dan vuelo y se va parando
        private static double Frena(double u, double d, double n) { return u < d ? n * (1 - Math.Pow(1 - u / d, 3)) : n; }
        private static double VueltaG() { double c = D.Hace(D.cambia), m = D.Hace(D.elige); return Frena(c, 4.4, 3) + Frena(m, 2.6, 1); }
        private static void Globo(double a, double b, double h, double al)
        {
            double s = h / 3.5; D.Sp(I.soporte, a, b, new() { h = h, ay = .974, al = al }); double v = D.Mod(VueltaG() + .0, 1) * 12; int i = (int)Math.Floor(v); double k = v - i, cy = b - h * (.974 - .443); D.Sp(I.mundo0 + (i % 12), a, cy, new() { h = 2.16 * s, al = al }); if (k > .06) D.Sp(I.mundo0 + ((i + 1) % 12), a, cy, new() { h = 2.16 * s, al = al * k });
        }
        // lo del pizarron: se borra y se vuelve a escribir
        private static void Gis(int tt, int k, double o, double x, double cy, double H1, double al) { if (o > .02) D.Sp(I.gis00 + tt * 6 + k, x, cy, new() { h = H1, al = al * o }); }
        private static void Pizarron(double a, double b, double h, double al)
        {
            D.Sp(I.pizarron, a, b, new() { h = h, ay = .985, al = al }); int n = D.Veces(D.cambia); double u = D.Hace(D.cambia), s = h / 3.66, W = 192 * s / 48.6, H1 = 103 * s / 48.6, cx = a, cy = b - h * (.985 - .385), x0 = cx - W / 2;
            if (u >= 2.9 || n == 0) { for (int k = 0; k < 6; k++) Gis(n % 3, k, 1, x0 + W * ((k + .5) / 6), cy, H1, al); return; }
            double e = D.Lim(u / .95), w = D.Lim((u - 1.05) / 1.6); for (int k = 0; k < 6; k++) { Gis((n + 2) % 3, k, D.Lim((k + .6) / 6 * 8 - e * 8 + .6), x0 + W * ((k + .5) / 6), cy, H1, al); Gis(n % 3, k, D.Lim(w * 6 - k), x0 + W * ((k + .5) / 6), cy, H1, al); }
            if (e < 1)
            {
                double x = x0 + W * e, y = cy + H1 * .30 * Math.Sin(u * 26);
                for (int i = 0; i < 7; i++) { double v = u - .10 * i; if (v > 0) D.Sp(I.polvo0 + (i % 2), x0 + W * D.Lim(v / .95) + 8 * Math.Sin(i * 3), cy + H1 * .30 * Math.Sin(v * 26) + 26 * (u - v) * 2, new() { h = 34 * h / 178 * (1 + .4 * i), al = .55 * (1 - i / 7.0) * al }); }
                D.Sp(I.borrador, x, y, new() { h = 22 * h / 178, giro = .25 * Math.Sin(u * 26), al = al });
            }
            else if (w > 0 && w < 1) { double x = x0 + W * w, y = cy + H1 * .32 * Math.Sin(u * 34); D.Sp(I.polvo0, x, y + 8, new() { h = 22 * h / 178, al = .5 * al }); D.Sp(I.tiza, x + 6 * h / 178, y - 7 * h / 178, new() { h = 22 * h / 178, al = al, giro = .12 * Math.Sin(u * 34) }); }
        }
        // el bote de lapices: cada uno sube con su banda; con la moneda brincan todos
        private static void Bote(double a, double b, double h, double al)
        {
            double s = h / 1.7, um = D.Hace(D.moneda); D.Sp(I.bote, a, b, new() { h = h, ay = .955, al = al });
            for (int j_ = 0; j_ < 6; j_++) { int i = BOTE_O[j_]; double q = (i - 2.5) / 2.5, B = D.suena ? D.b[i + 1] : .30 + .16 * Math.Sin(D.t * 1.1 + i * 1.7), j = um < 1.4 ? .35 * Math.Abs(Math.Sin(um * 9 + i)) * (1 - um / 1.4) : 0; D.Sp(I.lapiz0 + i, a + q * .34 * s, b - (.62 + .50 * B + j - (i % 2 != 0 ? .10 : 0)) * s, new() { h = 2.9 * s, ay = .955, giro = q * .20, al = al }); }
            D.Sp(I.botefrente, a, b, new() { h = h, ay = .955, al = al });
        }
        // el abaco: en cada alambre tres cuentas fijas y tres que corren con su banda
        private static void Abaco(double a, double b, double h, double al)
        {
            double s = h / 2.7; D.Sp(I.abaco, a, b, new() { h = h, ay = .957, al = al });
            for (int i = 0; i < 5; i++) { double y = b - (.957 * 2.7 - (2.57 - (2.02 - .38 * i))) * s, B = D.Mez(.5 + .5 * Math.Sin(D.t * .7 + i * 1.3), D.b[i + 1], D.musica); D.Sp(I.cuentas0 + i, a - .67 * s, y, new() { h = .42 * s, al = al }); D.Sp(I.cuentas0 + i, a + (.67 - .62 * D.Lim(B)) * s, y, new() { h = .42 * s, al = al }); }
        }
        private static void Libro(double a, double b, double h)
        {
            double u = D.Hace(D.elige); D.Sombra(a, b - 2, h * 1.12, .6); D.Sp(I.abierto, a, b, new() { h = h, ay = .970 });
            if (u < 1.7) { double f = u * 7.5; int k = (int)Math.Floor(f); if (k < 12) D.Sp(I.pagina0 + (k % 4), a, b, new() { h = h, ay = .970, al = u > 1.5 ? (1.7 - u) * 5 : 1 }); D.Luz(a, b - h * .42, h * .95 * D.Lim(u * 5), C(255, 226, 140), .75 * D.Lim(1.7 - u)); }
            else if (D.suena && D.Mod(D.t, 9) < .54) D.Sp(I.pagina0 + (int)Math.Floor(D.Mod(D.t, 9) / .135), a, b, new() { h = h, ay = .970 });
        }
        private static void Taza(double a, double b, double h, double al = 1)
        {
            D.Sp(I.taza, a, b, new() { h = h, ay = .95, al = al });
            for (int i = 0; i < 2; i++) { double u = D.Mod(D.t * .22 + i * .5, 1); D.Sp(I.vapor, a - h * .12 + 5 * Math.Sin(D.t * .9 + i * 2), b - h * .80 - h * .62 * u, new() { h = h * (.75 + .5 * u), al = al * .75 * Math.Sin(D.PI * u), voltea = i > 0, giro = .10 * Math.Sin(D.t * .7 + i) }); }
        }
        // en la pared: la campanita cuelga de la regla junto a los creditos, y las letras brincan sobre la cola
        private static void Avisan()
        {
            double u = D.Hace(D.moneda), v = D.Hace(D.elige), c = D.Hace(D.cambia);
            if (u < 2.8) { double s = D.Sv(D.Lim(u / .25)) * D.Sv(D.Lim((2.8 - u) / .4)); D.Luz(1195, 948, 95, C(255, 206, 110), .8 * D.Lim(u * 8) * D.Lim((1.7 - u) * 1.2), 34); if (!D.ocupada) Campana(806, 921, 8 + 62 * s, Math.Max(0, u - .15)); }
            if (v < 2.6) for (int i = 0; i < 5; i++) { double w = v - .13 * i; if (w <= 0 || w > 1.9) continue; double k = w / 1.9; D.Sp(LETRAS[(i + D.Veces(D.elige) * 3) % 8], 930 + 168 * i / 4, 921 - Math.Abs(Math.Sin(k * D.PI * 3)) * (1 - k) * 22, new() { h = 23 * D.Lim(w * 6) * D.Lim((1.9 - w) * 5), giro = .35 * Math.Sin(w * 8 + i) }); }
            if (c < 1.6) { double k = D.Sv(c / 1.6), x = -40 + k * (D.W + 80); for (int i = 0; i < 6; i++) D.Sp(I.polvo0 + (i % 2), x - 26 * i - 10, 918 - 6 * i, new() { h = 26 + 7 * i, al = .5 * (1 - i / 6.0) }); D.Sp(I.borrador, x, 914 + 2 * Math.Sin(c * 30), new() { h = 26, giro = .05 * Math.Sin(c * 30) }); }
        }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.lista && b + h < 880) D.Tira(I.cordon, a + 10, b + h - 3.0, w - 20, 30.4); double x = D.t;
            if (t == D.boton) { if (a < 600) D.Sp(I.manzana, a + w - D.Hueco(96), b + h - 8, new() { h = 38 * D.Cabe(30), ay = .93, giro = .10 * Math.Sin(x * 1.7) + (D.suena ? .06 * D.golpe : 0) }); else Buho(a + w - D.Hueco(88), b + h - 7, 56 * D.Cabe(28), 1, 2); }
            else if (t == D.lista)
            {
                Buho(D.EnHojas(a + w - 74, a, w), b - 15, 70, 1, 1); double L0 = D.hojas ? a + w * .258 - 31 : a + 74;   // (con varias paginas, en los huecos de sus letreros)
                for (int i = 0; i < 3; i++) D.Sp(LETRAS[i], L0 + 31 * i, b - 28 - (D.suena ? 7 * D.b[i + 1] : 2 * Math.Sin(x * 1.5 + i)), new() { h = 31, giro = .10 * Math.Sin(x * 1.3 + i) });
            }
            else if (t == D.buscar) { double k = .5 - .5 * Math.Cos(x * .5); D.Sp(I.lapizcab, a + w * .70 + w * .2 * k, b - 12 + 3 * Math.Sin(x * 9), new() { h = 74 }); }
            else if (t == D.panel) D.Sp(I.manzana, a + w - 64, b - 12, new() { h = 34, ay = .93, giro = .08 * Math.Sin(x * 1.4) });
            else if (t == D.barra && D.sinF) Avisan();
            else if (t == D.barra && D.modo == D.normal && D.ocupada) D.Estalla(LETRAS, 1196, b + 26, D.Hace(D.moneda), new() { n = 16, v = 300, g = 430, abre = 176, dur = 1.6, tam = (13, 20), sem = D.Veces(D.moneda) * 5 });   // (sin lugar para la campana)
            else if (t == D.cubo && D.qui > .02)
            {
                double k = D.Lim(D.qui * 1.4), y = 1 - D.Sv(k);
                for (int i = 0; i < 3; i++) D.Sp(LETRAS[i], a + w * (.07 + .075 * i), b - 32 - (60 + 20 * i) * y - (D.suena ? 8 * D.b[i + 1] : 3 * Math.Sin(x * 1.5 + i)), new() { h = 38, al = k, giro = .08 * Math.Sin(x * 1.2 + i) });
                D.Sp(I.manzana, a + w * .88, b - 14 - 80 * y, new() { h = 48, ay = .93, al = k, giro = .06 * Math.Sin(x * 1.1) });
            }
        }
        private static double Yc(double k, double w) { return -30 + w * 1.5 / 6.9 * (.18 + .613 * (1 - Math.Pow(2 * k - 1, 2))); }
        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .80, w = D.W / 2 + 6, x = D.t, s = Math.Exp(-D.Hace(D.cambia) * 1.4), um = Math.Exp(-D.Hace(D.moneda) * 1.6); O A = new() { amp = 2.4 + 9 * s, n = 14 };
            for (int k = 0; k < 2; k++) D.Ondea(I.rama, k == 1 ? D.W - w : 0, -30, w, A with { fase = k * 2, voltea = k == 1 });
            // los dibujos de los ninos, prendidos con pinza: cada uno se mece con su banda
            for (int i = 0; i < 3; i++)
            {
                double k = HOJAS_K[i];
                for (int j = 0; j < 2; j++)
                {
                    double X = j == 1 ? D.W - k * w : k * w; int n = j == 1 ? H1N[i] : H0N[i]; double B = D.suena ? D.b[(i + j * 4) % 8] : 0;
                    D.Cuelga(I.hoja0 + n, X, Yc(k, w) - 7 + D.OlaY(k, A with { fase = j * 2 }), 0, new() { h = (at ? 118 : 100), ay = .03, hilo = 0, amp = .07 + .20 * s + .10 * um, gira = 1.2, giro = (j == 1 ? -1 : 1) * (.07 - .10 * i / 2) + .06 * (B - .4) * (i % 2 != 0 ? 1 : -1) });
                }
            }
            // la campana de la escuela, en medio
            if (D.lis < 1) { double al = D.al; D.al = al * (1 - D.lis); Campana(D.W / 2, -14, at ? 168 : 132, D.Hace(D.moneda)); D.al = al; }
            // las escuadras a la izquierda y el reloj del salon a la derecha, que da la hora de verdad
            D.Cuelga(I.transportador, 158 * e, -14, 0, new() { h = 112 * e, ay = .06, hilo = 0, amp = .05, gira = 1.3 }); D.Cuelga(I.escuadra, 88 * e, -14, 0, new() { h = 186 * e, ay = .05, hilo = 0, amp = .045, gira = 1.2, fase = 2 });
            double H = 170 * e, cx = D.W - 74 * e, cy = H * .573 - 6, u = H / 3, hr = D.hora; D.Sp(I.reloj, cx, cy, new() { h = H, ay = .573 }); D.Sp(I.manecilla, cx, cy, new() { h = u * .68, ay = .88, sx = 1.5, giro = PI2 * D.Mod(hr / 12, 1) }); D.Sp(I.manecilla, cx, cy, new() { h = u * .98, ay = .88, giro = PI2 * D.Mod(hr, 1) }); D.Sp(I.manecilla, cx, cy, new() { h = u * .90, ay = .88, sx = .4, giro = PI2 * D.Mod(Math.Floor(x) / 60 + .0, 1) });
        }
        internal override void Vuela() { D.Sube(new() { s = SUBEN, n = 12, tam = (26, 48), vel = 20, mece = 24, sem = 17, giro = .22, al = .95, fe = 46 }); }
        internal override void Abajo()
        {
            bool at = D.modo == D.atraccion, no = D.modo == D.normal; double e = D.e;
            if (no) { for (int i = 0; i < PARED.Length; i++) D.Pon(PARED[i], 0, 0, new() { pared = true }); D.Fila(); return; }
            double y = D.y0 - (at ? 19 : 9), vl = 1 - (at ? D.lis : 0); if (at) D.Suelo(I.mesa, new() { n = 2, baja = 5, sobra = 6, alto = .88 });
            double pb = 1122 + (at ? 37 * D.Sv(D.lis) : 0); Pizarron(pb, y - 6 * e, 182 * e, 1); D.Sombra(pb, y - 6 * e, 130 * e, .4);
            D.Sombra(92, y, 104 * e, .6); Globo(92, y, 166 * e, 1);
            if (vl > .01)
            {
                D.Sombra(236, y, 150 * e, .6 * vl); D.Sp(I.libros, 236, y + 2, new() { h = 78 * e, ay = .985, al = vl }); Buho(232, y - 64 * e, 136 * e, vl);
                D.Sombra(372, y, 64 * e, .6 * vl); Bote(372, y + 2, 80 * e, vl); D.Sombra(922, y, 130 * e, .6 * vl); D.Sp(I.libros, 922, y + 2, new() { h = 66 * e, ay = .985, al = vl, voltea = true }); D.Sp(I.manzana, 930, y - 54 * e, new() { h = 58 * e, ay = .93, al = vl });
            }
            D.Sombra(480, y, 100 * e, .6 * vl); if (vl > .01) Abaco(480, y + 2, 114 * e, vl); Libro(640, y + 7 * e, 148 * e); D.Sombra(796, y, 66 * e, .6); Taza(796, y + 2, 58 * e);
        }
        internal override void Delante()
        {
            if (D.modo == D.normal) { Avisan(); return; }
            double u = D.Hace(D.elige); bool at = D.modo == D.atraccion; double e = D.e; if (u < 3.2) Saltan(640, D.y0 - 70 * e, u - .12, 15, 540 * e + 70, 34, 54, 3, D.Veces(D.elige) * 9, 104, D.y0 - (at ? 14 : 8));
        }
        // le ponen su estrella con 10 al disco elegido: baja el sello, la marca y se va
        internal override void Elegido(double a, double b, double m)
        {
            double k = D.Lim((m - .20) / .22), g = -.22 + .05 * Math.Sin(D.t * 1.6); if (k > 0) D.Sp(I.diez, a + 4, b + 4, new() { h = 56 * (k + .45 * Math.Sin(D.PI * k)), giro = g });
            if (m < .62) { double p = m < .2 ? D.Sv(m / .2) : (m < .3 ? 1 : 1 - D.Sv((m - .3) / .32)), y = -58 * (1 - p); D.Sp(I.sello, a + 4, b + 14 + y, new() { h = 58, ay = .92, al = D.Lim(m * 12) * D.Lim((.62 - m) * 7), giro = .10 * (1 - p) }); }
        }
    }
}
