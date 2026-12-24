// LAS FECHAS NUEVAS: EL DIA DE LAS MADRES (Pruebas/Fechas60/maqueta/f/madres.js). La moneda: el ramo de en medio, que esta en boton, se abre en flor. Elegir: de la
// portada sale una lluvia de petalos y rositas. Cambia la cancion: un liston de raso va cayendo en ondas por la orilla de la mesa y se amarra con monos. La musica:
// las perlas brillan en ola, de los graves a los agudos.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_madres : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "madres"; } }
        internal F6Fecha_madres()
        {
            pie = 11; nombre = "Día de las Madres"; dias = "10 de mayo"; aurora = new[] { C(255, 150, 178), C(255, 176, 140), C(255, 236, 226), C(150, 206, 150) };
            // en la maqueta barra es «DECO.modo==='extendido'?1.12:.70», y DECO.modo no existe: siempre sale .70 (asi la aprobo el dueno)
            arriba = new RocolaOsF6Viste { img = I.perlacap, alto = 34, sube = .70, en = En(barra: .70, buscar: .58, panel: .53, lista: .80, boton: .66, tarjeta: .62, pastilla: .38, marco: .80, casilla: .45, cubo: 1.18, letras: .48) };
            abajo = new RocolaOsF6Viste { img = I.encaje, alto = 34, sube = .04, en = En(buscar: .46, letras: .42, boton: .56, lista: .8, panel: .44, cubo: 1.24) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 96, ax = .36, ay = .38, cuales = CUALES, en = En(lista: .95, panel: .80) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = .74, dy = .36 };
            onda = new uint[] { 0xff8fb0, 0xfff0ea };
            cabeza = new RocolaOsF6Cabeza { img = I.rosita, alto = 28, dy = 0, luz = C(255, 170, 190) };
        }
        private static readonly int[] CUALES = { 0 }, PETALO = { I.petalo0 };
        private static readonly uint[] CHISPA = { C(255, 226, 220), C(255, 244, 232) };
        // la fila: que, donde, que alto y si va volteada (todas salen en la pared menos la primera taza)
        private static readonly int[] FILA = { I.jarron, I.taza, I.regalo, I.tetera, I.pastel, I.ramo0, I.marco, I.taza, I.joyero, I.regalo, I.jarron };
        private static readonly double[] FILA_X = { 64, 172, 262, 376, 496, 640, 778, 876, 970, 1090, 1216 }, FILA_H = { 164, 62, 104, 92, 144, 180, 136, 58, 104, 96, 164 };
        private static readonly bool[] FILA_P = { true, false, true, false, true, true, true, false, true, false, true }, FILA_V = { false, false, false, false, false, false, false, true, false, true, true };

        // el ramo: 0 en boton, 1 a medio abrir, 2 en flor; se queda abierto 14 s y se vuelve a cerrar despacio
        private static double Abierto() { double u = D.Hace(D.moneda); return u < .10 ? 0 : (u < .95 ? 2 * D.Sv((u - .10) / .85) : (u < 14 ? 2 : (u < 17 ? 2 * (1 - D.Sv((u - 14) / 3)) : 0))); }
        private static void Vapor(double x, double y, double h, int i, double al)
        {
            for (int k = 0; k < 2; k++) { double u = D.Mod(D.t * .16 + k * .5 + i * .37, 1); D.Sp(I.vapor0 + ((i + k) % 2), x + (6 * Math.Sin(D.t * .6 + i + k * 2) + 22 * D.Racha(x) * u) * D.e, y - h * .42 * u, new() { h = h * (.75 + .5 * u), ay = 1, al = Math.Sin(D.PI * u) * al, sx = 1 + .6 * u, voltea = k == 1 }); }
        }
        // los petalos y rositas que salen de la portada al elegir: suben por atras de ella y caen por delante. cual: 0 los que van por atras, 1 los que ya caen
        private static void Lluvia(int cual)
        {
            double[] P = D.portada; double u = D.Hace(D.elige); bool at = D.modo == D.atraccion; if (u > 4.6 || !(P != null || !at)) return;
            bool ex = D.modo == D.extendido, ch = !at && !ex; double L = P != null && !ex ? P[2] : 210, X = ex ? 300 : (P != null ? P[0] : 640), T = ex ? D.y0 - 20 : (P != null ? P[1] - L / 2 : 690); int n = ex ? 40 : (ch ? 26 : 58);
            for (int i = 0; i < n; i++)
            {
                double v = u - .034 * i; if (v < 0 || v > 2.9) continue; int cae = at && v > .55 ? 1 : 0; if (cae != cual) continue;
                double q = D.Az(i * 3.3 + D.Veces(D.elige) * 5), w = D.Az(i * 5.7), kk = v / 2.9, la = (i % 2 != 0 ? 1 : -1) * (.06 + .94 * q), x = X + la * (ex ? 300 : (ch ? 170 : 330)) * (1 - Math.Exp(-v * 1.5)) + 18 * Math.Sin(v * 2.6 + i) * D.Lim(v * 2), y = T + 10 - (ex ? 330 : (ch ? 120 : 150)) * (.5 + .6 * w) * (1 - Math.Exp(-v * 3.4)) + (ex ? 40 + 22 * w : (ch ? 34 : 84 + 56 * w)) * v * v, al = D.Lim(v * 8) * D.Lim((1 - kk) * 3) * (ch || (cae != 0 && x > X - L / 2 && x < X + L / 2 + 110) ? 1 : Math.Max(0, D.Z(x, Math.Min(y, D.y0 - 40), 30))); if (al <= .03) continue;
                double h = (26 + 24 * D.Az(i * 2.1)) * (ch ? .75 : 1); if (i % 4 == 2) D.Sp(I.rosita, x, y, new() { h = h * 1.2, giro = v * 1.6 * (q - .5) + i, al = al }); else D.Vuelta(I.petalo0, 6, v * (.6 + .7 * q) + q, x, y, new() { h = h, al = al, giro = v * 1.5 * (q - .4) + i });
            }
        }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.cubo) D.Sp(I.esquina, a - 3, b - 3, new() { h = 90 * (.86 + .14 * D.Sv(D.qui)), ax = .46, ay = .44, al = D.Sv(D.qui) });
            // un brillo que corre por el hilo de perlas de las orillas
            if (t == D.barra || t == D.letras || t == D.buscar || t == D.lista || t == D.cubo)
            {
                int n = w > 900 ? 3 : (w > 400 ? 2 : 1), largo = t == D.barra || t == D.lista ? 5 : (t == D.cubo ? 4 : 6);   // largo: las letras del nombre de la cosa (t.length)
                for (int i = 0; i < n; i++) { double u = D.Mod(D.t * .10 + (double)i / n + (largo * .13), 1); D.Luz(a + w * (.03 + .94 * u), b + (t == D.barra ? 6 : -3), 13, C(255, 240, 232), .85 * Math.Sin(D.PI * u) * (D.suena ? .45 + .75 * D.b[(int)Math.Min(7, Math.Floor(u * 8))] : .7), 7); }
            }
        }
        private static void C_(int n, double x, double y, double l, double h, double e, double uc, double am = .05)
        {
            D.Cuelga(n, x, y, l, new() { h = h * e, hilo = 0xf3c9b4, fase = x * .013, amp = am * (1 + 3 * Math.Exp(-Math.Max(0, uc - .3 - x / D.W) * 1.6) * (uc > .3 + x / D.W ? 1 : 0)) });
        }
        internal override void Arriba()
        {
            O A = new() { amp = 2.4, n = 14 }; double w = D.W / 2 + 10, e = D.modo == D.atraccion ? 1 : .86; var (fw, fh) = D.Mide(I.rama); double h = w * fh / fw, um = D.Hace(D.moneda), uc = D.Hace(D.cambia);
            for (int k = 0; k < 2; k++)
            {
                O o = A with { fase = k * 2, voltea = k == 1 }; double a = k == 1 ? D.W - w : 0; D.Ondea(I.rama, a, -60, w, o);
                // las perlas brillan en ola: cada tramo de la pantalla es una banda; al echar la moneda, una ola grande
                RocolaOsF6Punto[] P = D.Puntos(I.rama);
                for (int i = 0; i < P.Length; i++)
                {
                    RocolaOsF6Punto p = P[i]; double u = k == 1 ? 1 - p[0] : p[0], X = a + u * w, Y = -60 + p[1] * h + D.OlaY(u, o), q = X / D.W, ol = um < 3 ? D.Ola(um - .3, Math.Abs(q - .5) * 2, 1.1, .16) : 0;
                    int bi = (int)Math.Min(7, Math.Floor(q * 8)); double v = D.suena ? Math.Pow(bi < 0 ? double.NaN : D.b[bi], 1.3) * (.55 + .45 * Math.Sin(D.t * 3 - q * 14 + i)) : .5 * Math.Pow(.5 + .5 * Math.Sin(D.t * 1.1 - q * 9 + i * .7), 4), z = Math.Min(1, v + ol); if (z > .06) D.Luz(X, Y, 11 + 9 * z, C(255, 232, 224), .85 * z);
                }
            }
            C_(I.gota, 112, 100, 34, 66, e, uc); C_(I.ramito, 206, 92, 34, 92, e, uc); C_(I.tarjeton, 336, 98, 34, 76, e, uc); C_(I.gota, 452, 96, 42, 66, e, uc); C_(I.gota, 828, 96, 42, 66, e, uc); C_(I.tarjeton, 944, 98, 34, 76, e, uc); C_(I.ramito, 1074, 92, 34, 92, e, uc); C_(I.gota, 1168, 100, 34, 66, e, uc);
            // el camafeo grande de en medio
            double g = .020 * Math.Sin(D.t * 1.2) + .012 * D.viento * D.Racha(640) + .05 * Math.Exp(-uc * 1.1) * Math.Sin(uc * 5), L = e < 1 ? 60 : 74, H = 182 * e, Xc = 640 - Math.Sin(g) * L, Yc = L * Math.Cos(g) - 4 - D.lisAlza * D.lis; D.Luz(Xc, Yc + 58 * e, 52 * e, C(255, 190, 190), .20 + .3 * (D.suena ? D.golpe : .3)); D.Sp(I.camafeo, Xc, Yc, new() { h = H, ay = .46, giro = g * 1.4 }); double um2 = D.Mod(D.t * .22, 1); if (um2 < .5) D.Luz(Xc - 46 * e + 184 * e * um2, Yc - 20 * e + 30 * um2, 34 * e, C(255, 250, 244), .5 * Math.Sin(D.PI * um2 * 2));
        }
        internal override void Vuela() { D.Cae(new() { s = PETALO, cuadros = 6, n = 16, tam = (14, 28), vel = 28, gira = .32, mece = 36, sem = 3 }); D.Chispas(new() { n = 4, c = CHISPA, r = 15 }); }

        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.Or(D.lis, 0)); if (q > 0) { D.e = e * (1 - .56 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Mesa(); D.e = e; D.pie = p;
        }
        private static double Ti(double c, int i) { return D.Sv((c - .05 - .24 * i) / .42) * (1 - D.Sv((c - 3.7 - .16 * i) / .5)); }
        private void Mesa()
        {
            bool at = D.modo == D.atraccion; double ab = Abierto(), um = D.Hace(D.moneda);
            Lluvia(0);
            // el ramo que se abre
            double pop = um < 2.2 ? 1 + .12 * Math.Sin(D.PI * D.Lim((um - .1) / .9)) + .035 * Math.Exp(-um * 2.2) * Math.Sin(um * 13) : 1;
            if (at || D.modo == D.extendido) { if (um < 5) D.Luz(640, D.y0 - 122 * D.e, 96 * D.e, C(255, 190, 200), .7 * Math.Exp(-um * .9) * D.Lim(um * 5)); }
            for (int i = 0; i < FILA.Length; i++)
            {
                int n = FILA[i]; double h = FILA_H[i]; if (i == 5) { n = ab >= 1.5 ? I.ramo2 : (ab >= .5 ? I.ramo1 : I.ramo0); h = h * pop * (1 + .03 * ab); }
                D.Pon(n, FILA_X[i], h, new() { pared = FILA_P[i], voltea = FILA_V[i] });
            }
            D.Fila();
            if (um < 2.8 && D.modo != D.normal) for (int i = 0; i < 30; i++)
            {
                double v = um - .30 - .018 * i; if (v < 0 || v > 2) continue; double q = D.Az(i * 2.9 + D.Veces(D.moneda) * 3), an = (-90 + (q - .5) * 200) * D.PI / 180, R = (100 + 120 * D.Az(i * 4.1)) * D.e * (1 - Math.Exp(-v * 2.6)), x = 640 + Math.Cos(an) * R * 2.3, y = D.y0 - 122 * D.e + Math.Sin(an) * R * .62 + 44 * v * v, al = D.Lim((2 - v) * 1.6) * Math.Max(0, D.Z(x, y, 14)); if (al < .03) continue;
                if (i % 3 == 0) D.Sp(I.perla, x, y, new() { h = 13 + 5 * q, al = al }); else D.Vuelta(I.petalo0, 6, v + q, x, y, new() { h = 22 + 14 * q, al = al, giro = v * 2 + i });
            }
            // en la pared, por atras de los titulos: con la moneda florecen rosas grandes sobre la barra, una tras otra
            if (D.modo == D.normal && um < 4) for (int i = 0; i < 11; i++)
            {
                double x = 1222 - 116 * i, v = um - .09 * i; if (v < 0 || v > 2.8) continue; double k = D.Sv(v / .5) * (1 - D.Sv((v - 2.2) / .6)), b = 1 + .18 * Math.Sin(D.PI * D.Lim(v / .7)); D.Luz(x, D.y0 - 20, 23 * k, C(255, 170, 190), .55 * k);
                D.Sp(i % 3 == 1 ? I.monito : I.rosita, x, D.y0 - (i % 3 == 1 ? 12 : 20), new() { h = (i % 3 == 1 ? 50 : 44) * k * b, giro = 1.2 * (1 - k) * (i % 2 != 0 ? 1 : -1) });
            }
            D.Suelo(I.piso, new() { n = 2, alto = .72, sobra = 3, baja = 14 });
            if (D.modo != D.normal) { Vapor(168, D.y0 - (11 + 56) * D.e, 54 * D.e, 1, .55); Vapor(880, D.y0 - (11 + 52) * D.e, 50 * D.e, 2, .5); Vapor(330, D.y0 - (11 + 74) * D.e, 40 * D.e, 4, .4); }
            // el liston que adorna la mesa: cae onda por onda de izquierda a derecha, cada onda se amarra con su mono; al final se suelta y se va igual. En «ahora suena»
            // y en la pared no cabe la onda (ahi hay letras): van los monos, amarrados uno tras otro sobre la orilla de la barra
            double c = D.Hace(D.cambia);
            if (c < 5.4)
            {
                const int n = 5; double an = D.W / n, ca = c - .05;
                if (at) for (int i = 0; i < n; i++) { double k = Ti(c, i); if (k <= .02) continue; double x = (i + .5) * an, y = D.y0 + 9, reb = 1 + .16 * Math.Exp(-(ca - .24 * i - .40) * 3) * Math.Sin((ca - .24 * i - .40) * 11) * (ca - .24 * i > .40 ? 1 : 0); D.Sp(I.feston, x, y, new() { h = an / 258 * 78 * 1.02, sy = k * reb, ay = .10, sx = .35 + .65 * k }); }
                int m = at ? n + 1 : 9;
                for (int i = 0; i < m; i++)
                {
                    double v = ca - (at ? .24 * i - .02 : .13 * i), k = D.Sv(v / .30) * (1 - D.Sv((c - (at ? 3.7 : 2.9) - (at ? .16 : .09) * i) / .45)); if (k <= .02) continue; double x = at ? i * an : D.W * (i + .5) / m, b = 1 + .25 * Math.Exp(-v * 4) * Math.Sin(v * 14), h = (at ? 62 : (D.modo == D.extendido ? 50 : 44)) * k * b;
                    D.Sp(I.monograndote, at ? D.Lim(x, 34, D.W - 34) : x, at ? D.y0 + 16 : D.y0 - (D.modo == D.extendido ? 16 : 14), new() { h = h, giro = .10 * Math.Sin(D.t * 2 + i) * Math.Exp(-v * .8) + (1 - k) * .8 * (i % 2 != 0 ? 1 : -1) });
                }
            }
        }
        // lo que cae por delante de la portada
        internal override void Delante() { if (D.modo == D.atraccion) Lluvia(1); }
        // en la pared: un monito con su perla cuelga de la esquina del disco elegido
        internal override void Elegido(double a, double b, double m)
        {
            double k = Math.Max(0, 1 - m / 1.4), g = .09 * Math.Sin(D.t * 1.5) + .5 * k * Math.Sin(m * 9); D.Sp(I.monito, a + 16, b + 2, new() { h = 66, ay = .22, giro = g }); D.Luz(a + 16 - Math.Sin(g) * 36, b + 36, 12, C(255, 240, 232), .4 + .5 * D.golpe);
        }
    }
}
