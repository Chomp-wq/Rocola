// LAS FECHAS NUEVAS: LA NAVIDAD (Pruebas/Fechas60/maqueta/f/navidad.js). La moneda: una ola de luz recorre los focos y las campanas repican. Elegir: se abre un
// regalo y salen estrellas doradas. Cambia la cancion: la guirnalda se sacude y suelta nieve. El bajo: los focos laten.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_navidad : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "navidad"; } }
        internal F6Fecha_navidad()
        {
            nombre = "Navidad"; dias = "Diciembre"; pie = 9; aurora = new[] { C(226, 52, 82), C(52, 214, 120), C(240, 196, 96), C(222, 226, 255) };
            // LO QUE YA EXISTE: nieve encima de las barras, los botones y las portadas; carambanos abajo; escarcha en las esquinas del vidrio; la barra de la
            // cancion es un baston de dulce y la avanza un trineo; la estrella lleva su gorro
            arriba = new RocolaOsF6Viste { img = I.nievecap, alto = 27, sube = .72, en = En(barra: 1.15, buscar: .95, panel: .8, lista: 1, boton: .62, tarjeta: .6, pastilla: .42, marco: .75, casilla: .5, cubo: 1.25, letras: .5) };
            abajo = new RocolaOsF6Viste { img = I.carambanos, alto = 30, sube = .10, en = En(buscar: .75, letras: .55, boton: .5, lista: .8, panel: .7, cubo: 1.1) };
            esquina = new RocolaOsF6Viste { img = I.escarcha, tam = 84, al = .62, en = En(barra: 1, lista: .8, panel: .62, buscar: .7) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.0, dy = .62, giro = .10 };
            onda = new uint[] { 0xff4a55, 0xfff4ee };
            cabeza = new RocolaOsF6Cabeza { img = I.trineo, alto = 30, dy = -6, luz = C(255, 220, 150) };
        }
        private static readonly uint[] FOCOS = { C(255, 206, 120), C(255, 110, 80), C(255, 206, 120), C(110, 200, 255) }, CHISPA = { C(255, 214, 110), C(255, 240, 200) };
        private static readonly int[] COPO = { I.copo0 }, SALEN = { I.estrella, I.copo1, I.estrella, I.esferaroja };
        private static readonly double[] RX = { 602, 716, 560 }, RH = { 66, 72, 58 };

        internal override void Arriba()
        {
            double e = D.modo == D.atraccion ? 1 : .86, w = D.W / 2 + 26, sac = Math.Exp(-D.Hace(D.cambia) * 1.6), um = D.Hace(D.moneda); O A = new() { amp = 2.4 + 16 * sac, n = 14 };
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? D.W - w : 0; O o = A with { fase = k * 2, voltea = k == 1 }; D.Ondea(I.rama, a, -30, w, o); var (fw, fh) = D.Mide(I.rama); double h = w * fh / fw; int i = 0;
                foreach (var p in D.Puntos(I.rama)) { double u = k == 1 ? 1 - p[0] : p[0], X = a + u * w, Y = -30 + p[1] * h + D.OlaY(u, o), ol = D.Ola(um, X / D.W); D.Luz(X, Y, 13 + 16 * ol, C(255, 206, 120), .62 * D.Late(D.foco, i + k * 20) + .9 * ol); i++; }
            }
            Cu(I.estrella, 210, 96, 52, 74, e); Cu(I.esferaroja, 330, 122, 26, 70, e); Cu(I.copogrande, 455, 96, 64, 76, e, 3); Cu(I.esferaoro, 832, 100, 58, 70, e); Cu(I.estrella, 948, 122, 24, 66, e); Cu(I.esferablanca, 1072, 92, 56, 66, e);
            double r = Math.Max(0, 1 - um / 2.6); O re = new() { h = 150 * e, hilo = 0, amp = .05 + .42 * r, vel = r > 0 ? 7 : 1.2 }; D.Cuelga(I.campanas, 64, -6, 20, re with { fase = 0 }); D.Cuelga(I.campanas, D.W - 64, -6, 20, re with { fase = 1.4, voltea = true });
            D.Sp(I.mono, D.W / 2, -14, new() { h = 150 * e, ay = .10, giro = .02 * Math.Sin(D.t * 1.1) });
            // la nieve que suelta la guirnalda
            double uc = D.Hace(D.cambia); if (uc < 2.6) for (int i = 0; i < 26; i++) { double q = D.Az(i + D.Veces(D.cambia) * 9), X = D.Az(i * 3.1) * D.W, Y = 80 + uc * (120 + 190 * q); D.Sp(I.copo0 + i % 8, X + 14 * Math.Sin(uc * 3 + i), Y, new() { h = 12 + 16 * q, al = (1 - uc / 2.6) * D.Z(X, Y), giro = uc * 2 + i }); }
        }
        private static void Cu(int n, double x, double y, double l, double h, double e, double gira = double.NaN) { D.Cuelga(n, x, y, l, new() { h = h * e, hilo = 0xd9b45c, gira = gira }); }

        internal override void Vuela() { D.Cae(new() { s = COPO, cuadros = 8, n = 24, tam = (13, 36), vel = 30, gira = .12, sem = 3 }); D.Chispas(new() { n = 7, c = CHISPA, r = 23 }); }

        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .5 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private void Piso()
        {
            D.Pon(I.arbolnevado, 150, 104, new() { lejos = true }); D.Pon(I.arbolnevado, 640, 96, new() { lejos = true }); D.Pon(I.arbolnevado, 1016, 100, new() { lejos = true, voltea = true });
            D.Pon(I.arbol, 62, 176, new() { pared = true }); D.Foco(.5, .06, 34, C(255, 206, 90), .6, D.fijo);
            D.Pon(I.regaloverde, 118, 54); D.Pon(I.regalorojo, 146, 44);
            D.Pon(I.reno, 262, 128); D.Foco(.93, .36, 18, C(255, 70, 50), .7, D.fijo); D.Foco(.45, .5, 54, C(255, 200, 110), .26, D.fijo);
            D.Pon(I.cascanueces, 402, 116, new() { pared = true }); D.Pon(I.baston, 446, 64); D.Pon(I.regalooro, 560, 58); D.Pon(I.regalorojo, 602, 66, new() { pared = true }); D.Pon(I.regaloverde, 716, 72, new() { pared = true });
            D.Pon(I.baston, 806, 64, new() { voltea = true }); D.Pon(I.cascanueces, 850, 116); D.Pon(I.muneco, 944, 126, new() { pared = true });
            D.Pon(I.casa, 1092, 146, new() { pared = true }); D.Foco(.31, .55, 34, C(255, 186, 80), .55, D.vela); D.Foco(.69, .55, 34, C(255, 186, 80), .55, D.vela);
            D.Pon(I.regalooro, 1168, 46); D.Pon(I.arbol, 1224, 180, new() { pared = true, voltea = true }); D.Foco(.5, .06, 34, C(255, 206, 90), .6, D.fijo);
            D.Fila();
            D.Suelo(I.nieve, new() { n = 2 });
            if (D.modo != D.normal)
            {
                RocolaOsF6Punto[] P = D.Puntos(I.arbol); double um = D.Hace(D.moneda);
                for (int i = 0; i < P.Length && i < 18; i++) for (int k = 0; k < 2; k++) { double h = (k == 1 ? 180 : 176) * D.e, w = h * 158 / 215, X = (k == 1 ? 1224 : 62) + ((k == 1 ? 1 - P[i][0] : P[i][0]) - .5) * w; D.Luz(X, D.y0 + 2 - 9 * D.e - (1 - P[i][1]) * h, 9 + 8 * D.Ola(um, X / D.W), FOCOS[i % 4], .5 * D.Late(D.foco, i * 1.3 + k * 9)); }
            }
            // un regalo que se abre al pedir una cancion
            double u = D.Hace(D.elige); int v = D.Veces(D.elige) % 3; if (u < 2.2) { double y = D.y0 - RH[v] * D.e; D.Luz(RX[v], y, 120 * Math.Sin(D.PI * Math.Min(1, u / 1.4)), C(255, 222, 130), .8 * (1 - u / 2.2)); D.Estalla(SALEN, RX[v], y, u, new() { n = 20, v = 430 * D.e + 120, tam = (12, 26), dur = 2.1, sem = D.Veces(D.elige) * 11 }); }
        }
        // en la pared: el mono con su cascabel en la esquina del disco elegido; repica cuando se mueve la eleccion
        internal override void Elegido(double a, double b, double m) { double k = Math.Max(0, 1 - m / 1.3); D.Sp(I.mono, a + 20, b + 2, new() { h = 62, ay = .16, giro = -.22 + .35 * k * Math.Sin(m * 16) }); }
    }
}
