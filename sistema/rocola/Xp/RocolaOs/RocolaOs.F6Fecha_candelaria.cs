// LAS FECHAS NUEVAS: LA CANDELARIA (Pruebas/Fechas60/maqueta/f/candelaria.js), 2 de febrero. La moneda: baja una chispa del farol y prende una vela mas del
// candelabro (hasta las cinco; luego se apagan con su humito y vuelve a empezar). Elegir: sube un globo de cantoya de atras de la portada. Cambia la cancion:
// pasa el aire, las llamas se acuestan una tras otra y se vuelven a parar. La musica: la altura de cada llama es una banda del sonido.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_candelaria : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "candelaria"; } }
        // una cosa de la fila: su imagen, x, alto, si va atras, volteada, si sale en la pared y en que lugar de ella
        private readonly struct Cosa
        {
            internal readonly int n, lugar; internal readonly double x, h; internal readonly bool lejos, voltea, pared;
            internal Cosa(int n, double x, double h, bool lejos = false, bool voltea = false, int lugar = -1) { this.n = n; this.x = x; this.h = h; this.lejos = lejos; this.voltea = voltea; this.lugar = lugar; pared = lugar >= 0; }
        }
        // las ocho velas del ecualizador, de graves a agudos (su lugar en la lista es su banda), y el candelabro
        private static readonly Cosa[] VE = { new Cosa(I.cirioalto, 158, 136, lugar: 1), new Cosa(I.ciriorojo, 208, 92), new Cosa(I.palmatoria, 446, 116, lugar: 2), new Cosa(I.ciriomiel, 812, 80, lugar: 4),
            new Cosa(I.cirioalto, 874, 126, voltea: true), new Cosa(I.ciriorojo, 1086, 82), new Cosa(I.ciriorojo, 1120, 58, voltea: true), new Cosa(I.ciriorojo, 1158, 112, lugar: 6) };
        private static readonly Cosa CA = new Cosa(I.candelabro, 632, 184, lugar: 3);
        private static readonly Cosa CAPILLA = new Cosa(I.capilla, 520, 112, lejos: true), ALCATRACES = new Cosa(I.alcatraces, 60, 146, lugar: 0), CANASTA = new Cosa(I.canasta, 300, 110), JARRITO = new Cosa(I.jarrito, 386, 66),
            PLATO = new Cosa(I.plato, 736, 60), TAMALERA = new Cosa(I.tamalera, 1010, 122, lugar: 5), JARRITO2 = new Cosa(I.jarrito2, 930, 66), ALCATRACES2 = new Cosa(I.alcatraces, 1224, 146, voltea: true);
        private static readonly Cosa[] FILA = { CAPILLA, ALCATRACES, VE[0], VE[1], CANASTA, JARRITO, VE[2], CA, PLATO, VE[3], VE[4], VE[5], TAMALERA, JARRITO2, VE[6], VE[7], ALCATRACES2 };
        private static readonly double[] EN_PARED = { 14, 222, 430, 638, 846, 1054, 1266 };
        private static readonly int[] DE_CANDELABRO = { 4, 2, 3, 0, 1 }, ESQ0 = { 0 }, FLAMA = { I.flama0, I.flama1, I.flama2, I.flama3, I.flama4 }, VAPOR = { I.vapor0, I.vapor1 };

        internal F6Fecha_candelaria()
        {
            pie = 11; nombre = "Día de la Candelaria"; dias = "2 de febrero"; aurora = new[] { C(255, 150, 58), C(222, 58, 52), C(255, 206, 128), C(255, 240, 214) };
            arriba = new RocolaOsF6Viste { img = I.ceracap, alto = 52, sube = .75, en = En(buscar: .45, panel: .45, lista: .66, cubo: 1.12) }; suOrilla = true;
            abajo = new RocolaOsF6Viste { img = I.ceragotas, alto = 30, sube = .12, en = En(buscar: .48, letras: .40, boton: .5, lista: .66, panel: .50, cubo: 1.15) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 92, ax = .16, ay = .16, en = En(lista: .9, panel: .8, buscar: .72), cuales = ESQ0 };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.3, dy = .45 };
            onda = new uint[] { 0xffb13d, 0xfff0cc };
            cabeza = new RocolaOsF6Cabeza { img = I.flama0, alto = 34, dy = -8, luz = C(255, 170, 70) };
        }

        // el aire que pasa al cambiar la cancion: cuanto se acuesta una llama en x (0 parada, 1 acostada); despues rebota poquito
        private static double Aire(double x)
        {
            double u = D.Hace(D.cambia) - .10 - .75 * x / D.W; if (u < 0 || u > 2.6) return 0; return u < .22 ? D.Sv(u / .22) : Math.Exp(-(u - .22) * 2.4) * Math.Cos((u - .22) * 7.5);
        }
        // una llama en (x,y) de alto h; i la hace distinta. Siempre de pie sobre su pabilo, con su brillo
        private static void Llama(double x, double y, double h, double i, double al = 1, double br = 1)
        {
            double a = Aire(x), t = D.t, q = Math.Floor(t * 9 + i * 3.7) % 8, k = q > 4 ? 8 - q : q, g = 1.12 * a + .05 * Math.Sin(t * 2.1 + i * 2) + .07 * D.viento * (1 + D.Racha(x)),
                s = (1 + .22 * Math.Abs(a) + .55 * Math.Exp(-Math.Pow((D.Hace(D.cambia) - 1.5 - .75 * x / D.W) / .4, 2))) * (1 + .05 * Math.Sin(t * 7.3 + i * 5));
            if (br != 0) D.Luz(x + h * .3 * Math.Sin(g), y - h * .45, h * .51 * br, C(255, 168, 70), .62 * al * (.85 + .15 * Math.Sin(t * 9 + i * 3)));
            D.Sp(FLAMA[(int)k], x, y + h * .05, new() { h = h * s, ay = 1, giro = g, al = al, crudo = true });
        }
        // donde quedo el punto k de una cosa de la fila (la misma cuenta que hace el motor). false: no esta en esta pantalla o no tiene ese punto
        private bool Pab(in Cosa o, int k, out double X, out double Y)
        {
            X = Y = 0; var (fw, fh) = D.Mide(o.n); double x = o.x, h0 = o.h;
            if (D.modo == D.normal) { if (!o.pared) return false; x = EN_PARED[o.lugar]; h0 = 0; }
            double h = h0 != 0 ? h0 * D.e : Math.Min(40, 27 * fh / fw), sx = x, sy = D.y0 + 2 - ((o.lejos ? 7 : 0) + D.pie) * (h0 != 0 ? D.e : .3), sw = h * fw / fh;
            RocolaOsF6Punto[] P = D.Puntos(o.n); if (k >= P.Length) return false;
            X = sx + ((o.voltea ? 1 - P[k][0] : P[k][0]) - .5) * sw; Y = sy - (1 - P[k][1]) * h; return true;
        }
        private static void Vapor(double x, double y, double h, int i, double al)
        {
            // el segundo humito es solo del tamano entero; en la rocola el tamano cambia poco a poco y el entra y sale igual (de tajo, como la maqueta, de golpe)
            double dos = D.DeTajo ? (D.e < 1 ? 0 : 1) : D.Lim((D.e - .74) / .26);
            for (int k = 0; k < (dos > 0 ? 2 : 1); k++)
            {
                double u = D.Mod(D.t * .16 + k * .5 + i * .37, 1), a = Math.Sin(D.PI * u) * al * (k == 0 ? 1 : dos);
                D.Sp(VAPOR[(i + k) % 2], x + (6 * Math.Sin(D.t * .6 + i + k * 2) + 22 * D.Racha(x) * u) * D.e, y - h * .42 * u, new() { h = h * (.75 + .5 * u), ay = 1, al = a, sx = 1 + .6 * u, voltea = k == 1 });
            }
        }

        // velitas prendidas sobre lo que ya existe: en las esquinas libres de los paneles
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.barra) { bool ex = D.modo == D.extendido; double H = ex ? 47 : 26; D.Tira(I.ceracap, a, b - H * .75 + (ex ? 2 : 4), w, H); return; }
            double k = t == D.boton ? 17 : t == D.letras ? 18 : t == D.tarjeta ? 24 : t == D.pastilla ? 19 : t == D.marco ? 32 : t == D.casilla ? 22 : 0;
            if (k != 0) { double m = t == D.casilla ? 0 : Math.Min(r, h / 2) * .55; D.Tira(I.cerachica, a + m, b - k * .785, w - 2 * m, k); return; }
            double V0, V1;
            if (t == D.lista) { V0 = -34; V1 = 22; } else if (t == D.panel) { V0 = -30; V1 = 18; } else if (t == D.buscar) { V0 = -40; V1 = 16; } else return;
            double x = t == D.lista ? D.EnHojas(a + w + V0, a, w) : a + w + V0, H2 = V1, y = b + 3; D.Sp(I.velita, x, y, new() { h = H2, ay = 1 }); Llama(x, y - H2 * .86, H2 * 1.05, 0 + w);
        }

        internal override void Arriba()
        {
            double w = D.W / 2 + 26, e = D.modo == D.atraccion ? 1 : .86, um = D.Hace(D.moneda);
            for (int k = 0; k < 2; k++) D.Ondea(I.rama, k == 1 ? D.W - w : 0, -72, w, new() { amp = 2.2, n = 14, fase = k * 2, voltea = k == 1 });
            double el = D.Hace(D.elige), sb = D.modo == D.atraccion && D.portada != null && el < 4 ? D.Sv(el / .35) * (1 - D.Sv((el - 3.3) / .6)) : 0;
            Vaso(I.vasoambar, 214, 92, 44, 66, 0, e, um, sb); Vaso(I.vasorojo, 338, 108, 34, 62, 1, e, um, sb); Vaso(I.vasoambar, 462, 92, 58, 64, 2, e, um, sb);
            Vaso(I.vasorojo, 818, 92, 60, 64, 3, e, um, sb); Vaso(I.vasoambar, 942, 108, 32, 62, 4, e, um, sb); Vaso(I.vasorojo, 1066, 92, 46, 66, 5, e, um, sb);
            D.Cuelga(I.mazorcas, 56, -14, 6, new() { h = 152 * e, hilo = 0, amp = .035, fase = 0 }); D.Cuelga(I.mazorcas, D.W - 56, -14, 6, new() { h = 152 * e, hilo = 0, amp = .035, fase = 1.6, voltea = true });
            // el farol del centro: se mece y al caer la moneda da un golpe de luz
            double g = Math.Max(0, 1 - um / 1.2); RocolaOsF6Amarre q = D.Cuelga(I.farol, D.W / 2, -28, 24, new() { h = 170 * e, hilo = 0, amp = .03 + .10 * g, fase = .4 });
            double F0 = q[0], F1 = q[1] + 170 * e * .62; D.Luz(F0, F1, (46 + 84 * g) * e, C(255, 170, 70), (.45 + .5 * g) * D.Late(D.vela, 9) * (1 - D.lis * .6));
        }
        private static void Vaso(int n, double x, double y, double l, double h, int i, double e, double um, double sb)
        {
            if (sb != 0 && Math.Abs(x - D.portada[0]) < 240) y -= 66 * sb;
            RocolaOsF6Amarre p = D.Cuelga(n, x, y, l, new() { h = h * e, hilo = 0xd9b45c, fase = x * .013, amp = .05 + .42 * Math.Abs(Aire(x)) });
            if (D.lis < 1 || x < D.lisDe || x > D.lisA) D.Luz(p[0], p[1] + h * e * .55, h * e * .37, n == I.vasorojo ? C(255, 96, 50) : C(255, 176, 80), (.52 + .2 * D.b[i % 8] + (um < 3 ? .8 * D.Ola(Math.Max(0, um - .5), Math.Abs(x - 640) / 700, 1.1, .18) : 0)) * D.Late(D.vela, i) * (x > D.lisDe && x < D.lisA ? 1 - D.lis : 1));
        }

        private static readonly double[] GLOBO_V = { .10, .62, .66, .20 }, GLOBO_H = { 58, 50, 42, 54 };
        private static readonly uint[] CHISPA = { C(255, 196, 100), C(255, 232, 180) };
        internal override void Vuela()
        {
            if (D.modo != D.normal) for (int i = 0; i < 4; i++)
            {
                int de = i % 2; double H = D.Raya - 150, v = D.Mod(D.t * (9 + 2 * i) + GLOBO_V[i] * H, H), k = v / H, h = GLOBO_H[i] * (1 - .35 * k), x = (de != 0 ? D.W - 30 : 30) + 9 * Math.Sin(D.t * .45 + i * 2.3), y = D.y0 - 40 - k * (D.y0 - 150), al = D.Lim(k * 9) * D.Lim((1 - k) * 15);
                D.Luz(x, y + h * .22, h * .60, C(255, 140, 56), .62 * al); D.Sp(I.globo, x, y, new() { h = h, al = al, giro = .05 * Math.Sin(D.t * .6 + i), crudo = true });
            }
            D.Chispas(new() { n = 4, c = CHISPA, r = 15 });
        }

        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .56 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        // los globos de cantoya: cuando sale, x, tamano, cuanto se abre
        private static readonly double[] SALEN = { 0, 0, 1, 10, .22, -.34, .70, -150, .40, .36, .74, 190, .75, .16, .54, 320, .95, -.16, .50, -70 };
        private void Piso()
        {
            double u = D.Hace(D.elige);
            // los globos de cantoya que suben de atras de la portada
            if (u < 5)
            {
                double[] P = D.portada; int n = D.Veces(D.elige); double L = P != null ? P[2] : 200;
                for (int i = 0; i < 5; i++)
                {
                    double q0 = SALEN[i * 4], q1 = SALEN[i * 4 + 1], q2 = SALEN[i * 4 + 2], q3 = SALEN[i * 4 + 3], v = u - q0, du = 3.9; if (v < 0 || v > du) continue;
                    double k = v / du, H0 = P != null ? Math.Max(64, L * .33) : 90, h = H0 * q2 * (1 - .45 * k), x = (P != null ? P[0] : 640) + q1 * L + q3 * (L < 300 ? .32 : 1) * k * k + 18 * Math.Sin(v * 1.7 + i * 2 + n), y = D.Mez(P != null ? P[1] - L * .5 + h * .30 : 700, -50, k * (1.25 - .25 * k)), al = D.Lim(v * 5) * D.Lim((1 - k) * 3);
                    D.Luz(x, y + h * .24, h * .62, C(255, 140, 56), .72 * al); D.Sp(I.globo, x, y, new() { h = h, al = al, giro = .09 * Math.Sin(v * 2.1 + i), crudo = true });
                }
            }
            // lo que se lleva el aire: petalos blancos, hojitas de maiz y chispas de las velas
            double uc = D.Hace(D.cambia);
            if (uc < 2.6) for (int i = 0; i < (D.modo == D.normal ? 7 : 22); i++)
            {
                double q = D.Az(i + D.Veces(D.cambia) * 7), v = uc - .75 * D.Az(i * 2.3) - .05; if (v < 0 || v > 1.9) continue;
                double k = v / 1.9, x = D.W * (D.Az(i * 5.1) * .75 - .05) + (430 + 260 * q) * D.Sv(k * .9 + .05) * 1.3, y = D.y0 - (22 + 92 * D.Az(i * 3.7)) * D.e - 52 * D.e * Math.Sin(D.PI * k) * q + 30 * Math.Sin(v * 4 + i) * D.e * .5, al = D.Lim(1.8 * Math.Sin(D.PI * Math.Min(1, k * 1.02))) * D.Z(x, Math.Min(y, D.y0 - 34));
                if (i % 3 == 2) D.Luz(x, y, 7 * (1 - k) + 2, C(255, 190, 90), al); else D.Sp(i % 3 != 0 ? I.hojita : I.petalo, x, y, new() { h = (i % 3 == 1 ? 19 : 20) * Math.Max(.6, D.e), al = al, giro = v * 5 * (q - .3) + i });
            }
            // en la pared: al caer la moneda y al cambiar la cancion se levanta sobre la barra una hilera de llamas, por atras de los titulos; la moneda las
            // prende del centro a las orillas y el aire las acuesta una tras otra
            if (D.modo == D.normal)
            {
                double m = D.Hace(D.moneda);
                for (int i = 0; i < 11; i++)
                {
                    double x = 118 + 104 * i, a = m < 4 ? D.Ola(Math.Max(0, m - .10), Math.Abs(x - 640) / 700, .9, .34) : 0, b = uc < 3.4 ? D.Sv(uc / .3) * (1 - D.Sv((uc - 2.3) / .9)) : 0, f = Math.Max(a, b);
                    if (f > .03) { D.Luz(x, D.y0 - 20, 20 * f, C(255, 160, 60), .7 * f); Llama(x, D.y0 + 2, 52 * f, i * 2.3, Math.Min(1, f * 1.6), 0); }
                }
            }
            for (int i = 0; i < FILA.Length; i++)
            {
                ref readonly Cosa c = ref FILA[i];
                D.Pon(c.n, c.x, c.h, new() { lejos = c.lejos, voltea = c.voltea, pared = c.pared });
                if (c.n == I.capilla) D.Foco(.5, .80, 24, C(255, 150, 60), .35, D.vela);
            }
            D.Fila();
            if (D.modo != D.normal)
            {
                Humea(TAMALERA, 0, .62, 82); Humea(TAMALERA, 3, .5, 66, 1); Humea(JARRITO, 1, .55, 56); Humea(JARRITO2, 2, .55, 56); Humea(PLATO, 5, .4, 42);
            }
            if (D.modo == D.atraccion) D.Suelo(I.semillas, new() { n = 2, alto = .45, baja = 8 });
            // las ocho velas: cada llama es una banda
            double um = D.Hace(D.moneda), esc = D.modo == D.normal ? .30 : D.e;
            for (int i = 0; i < VE.Length; i++)
            {
                double b = D.suena ? D.b[i] : .30 + .16 * Math.Sin(D.t * .8 + i * 1.3), ol = um < 4 ? D.Ola(Math.Max(0, um - .75), Math.Abs(VE[i].x - CA.x) / 700 + .05, 1.3, .16) : 0; int n = VE[i].n == I.ciriomiel ? 3 : 1;
                for (int j = 0; j < n; j++) if (Pab(VE[i], j, out double px, out double py)) Llama(px, py, (n > 1 ? 27 : 36) * esc * (.80 + 1.05 * b + 1.1 * ol), i * 3 + j, 1, n > 1 ? (j == 1 ? 1.35 : 0) : 1);
            }
            // el candelabro: una vela mas por cada moneda
            int nm = D.Veces(D.moneda), ya = nm != 0 ? (nm - 1) % 4 + 2 : 1;
            for (int j = 0; j < 5; j++)
            {
                if (!Pab(CA, DE_CANDELABRO[j], out double p0, out double p1)) continue;
                bool nueva = nm > 0 && j == ya - 1 && um < 30; double pr = j < ya ? (nueva ? D.Sv((um - .62) / .35) : 1) : 0;
                if (ya == 2 && nm > 1 && j > 1 && um < 2.6 && D.modo != D.normal) D.Sp(I.vapor0, p0, p1 - 14 * D.e * um, new() { h = 40 * D.e * (1 + um * .4), ay = 1, al = .6 * Math.Max(0, 1 - um / 2.6) });
                if (pr > .02)
                {
                    double sal = nueva ? 1 + 1.1 * Math.Exp(-(um - .62) * 2.2) * (um > .62 ? 1 : 0) : 1, b = D.suena ? D.golpe : .35;
                    Llama(p0, p1, 32 * esc * sal * pr * (.95 + .35 * b), 40 + j, 1, 1.15);
                    if (nueva && um > .6 && um < 2.4) D.Luz(p0, p1 - 14 * esc, 112 * esc * Math.Sin(D.PI * D.Lim((um - .6) / 1.8)), C(255, 190, 96), .8);
                }
                // la chispa que baja del farol hasta el pabilo
                if (nueva && um < .66)
                {
                    double F0 = D.modo == D.normal ? p0 - 120 : D.W / 2, F1 = D.modo == D.normal ? p1 - 150 : 120 * D.e + 20, k = um / .62;
                    for (int q = 0; q < 7; q++)
                    {
                        double kk = Math.Max(0, k - q * .045), x = D.Mez(F0, p0, D.Sv(kk)) + 34 * esc * Math.Sin(kk * D.PI * 2), y = D.Mez(F1, p1 - 6, kk * kk * .7 + kk * .3);
                        D.Luz(x, y, (q != 0 ? 14 : 26) * (1 - q * .09) * (D.modo == D.normal ? .5 : 1), q != 0 ? C(255, 170, 70) : C(255, 236, 190), .95 - q * .12);
                    }
                }
            }
        }
        private void Humea(in Cosa o, int i, double al, double h, int j = 0) { if (Pab(o, j, out double x, out double y)) Vapor(x, y + 6 * D.e, h * D.e, i, al); }

        // las velitas paradas en la portada del escaparate mientras esta quieta
        internal override void Delante()
        {
            if (D.modo != D.atraccion || D.qui < .02 || D.cu == null) return; double a = D.cu[0], b = D.cu[1], w = D.cu[2], al = D.Sv(D.qui);
            for (int i = 0; i < 2; i++) { double x = a + w * (i == 0 ? .035 : .955), H = i == 0 ? 34 : 30; D.Sp(I.velita, x, b + 2, new() { h = H, ay = 1, al = al }); Llama(x, b + 2 - H * .86, H * 1.2 * al, 60 + i, al, .8); }
        }
        // en la pared: la palmatoria parada en la esquina del disco elegido; al mover la eleccion la llama se queda atras
        internal override void Elegido(double a, double b, double m)
        {
            a -= Math.Min(10, .4 * D.marcoBaja);   // (si la orilla bajo, se corre al hueco entre los dos titulos de arriba)
            double k = Math.Max(0, 1 - m / 1.1), g = .75 * k * Math.Sin(m * 9 + 1.2); D.Sp(I.palmatoria, a + 30, b + 15, new() { h = 58, ay = 1 });
            double t = D.t; RocolaOsF6Punto[] P = D.Puntos(I.palmatoria); double p0 = P.Length > 0 ? P[0][0] : .45, p1 = P.Length > 0 ? P[0][1] : .2, x = a + 30 + (p0 - .5) * 49, y = b + 15 - (1 - p1) * 58;
            D.Luz(x, y - 9, 30, C(255, 170, 70), .6); D.Sp(FLAMA[(int)(Math.Floor(t * 9) % 5)], x, y + 2, new() { h = 27 * (1 - .25 * k), ay = 1, giro = g + .05 * Math.Sin(t * 2), crudo = true });
        }
    }
}
