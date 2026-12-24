// LAS FECHAS NUEVAS: EL DIA DEL AMOR (Pruebas/Fechas60/maqueta/f/amor.js), 14 de febrero. La moneda: el corazon grande da un latido fuerte y sale un anillo de
// corazoncitos. Elegir: de atras de la portada sale una carta, se abre y vuelan corazones. Cambia la cancion: una rafaga de petalos cruza la pantalla y se mece
// todo lo que cuelga. La musica: los corazones de vidrio laten, cada uno con su parte del sonido, y el grande con el bajo.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_amor : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "amor"; } }
        private static readonly int[] ESQ0 = { 0 }, COR = { I.cor0, I.cor1, I.cor2, I.cor3, I.cor4, I.cor5 }, SOBRE = { I.sobre0, I.sobre1, I.sobre2 };
        internal F6Fecha_amor()
        {
            pie = 11; nombre = "Día del Amor"; dias = "14 de febrero"; aurora = new[] { C(255, 64, 104), C(255, 140, 176), C(196, 30, 84), C(255, 206, 214) };
            // en la maqueta la escala de la barra es un «get» que mira DECO.modo, que no existe: vale .68 en todas las pantallas, y asi se aprobo
            arriba = new RocolaOsF6Viste { img = I.rosacap, alto = 36, sube = .66, en = En(barra: .68, buscar: .68, panel: .60, lista: .9, boton: .56, tarjeta: .56, pastilla: .40, marco: .80, casilla: .43, cubo: 1.35, letras: .46) };
            abajo = new RocolaOsF6Viste { img = I.rosabajo, alto = 34, sube = .12, en = En(buscar: .5, letras: .40, boton: .44, lista: .75, panel: .46, cubo: 1.2) };
            esquina = new RocolaOsF6Viste { img = I.esquina, tam = 96, ax = .36, ay = .38, cuales = ESQ0, en = En(lista: .95, panel: .80) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.05, dy = .50 };
            onda = new uint[] { 0xff4a78, 0xffd3de };
            cabeza = new RocolaOsF6Cabeza { img = I.cor0, alto = 26, dy = 0, luz = C(255, 110, 150) };
        }
        // el latido: dos golpecitos (pum-pum) desde que empezo, u en segundos
        private static double Latido(double u) { return u < 0 ? 0 : Math.Exp(-Math.Pow((u - .10) / .075, 2)) + .62 * Math.Exp(-Math.Pow((u - .36) / .09, 2)); }
        // la rafaga que pasa al cambiar: de 0 a 1 en x
        private static double Rafaga(double x) { double u = D.Hace(D.cambia) - .15 - .7 * x / D.W; return u < 0 || u > 2.4 ? 0 : Math.Exp(-u * 1.7) * Math.Min(1, u * 6); }
        // un corazoncito que se mece de lado a lado, sin ponerse nunca de canto
        private static void Cora(double u, double x, double y, in O o) { D.Sp(COR[(int)D.Round(2.5 + 2.49 * Math.Sin(u * 2 * D.PI))], x, y, o); }
        // el contorno de un corazon en 22 puntos parejos (a la misma distancia uno de otro), de -1 a 1: x, y
        private static readonly double[] CONT = Contorno();
        private static (double, double) Forma(double t) { return (Math.Pow(Math.Sin(t), 3), (13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t) - 1.5) / 16); }
        private static double[] Contorno()
        {
            const int n = 22, N = 600; double[] P = new double[n * 2], s = new double[N + 1]; var a = Forma(0);
            for (int i = 1; i <= N; i++) { var b = Forma((double)i / N * 2 * Math.PI); double dx = b.Item1 - a.Item1, dy = b.Item2 - a.Item2; s[i] = s[i - 1] + Math.Sqrt(dx * dx + dy * dy); a = b; }
            for (int i = 0, j = 0; i < n; i++) { double q = s[N] * i / n; while (s[j] < q) j++; var f = Forma((double)j / N * 2 * Math.PI); P[i * 2] = f.Item1; P[i * 2 + 1] = f.Item2; }
            return P;
        }

        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            if (t == D.barra) cabeza.alto = 25 * (1 + .38 * D.golpe);
            if (t == D.cubo) D.Sp(I.esquina, a - 3, b - 3, new() { h = 88 * (.86 + .14 * D.Sv(D.qui)), ax = .46, ay = .44, al = D.Sv(D.qui) });
        }

        internal override void Arriba()
        {
            double amp = 2.4 + 10 * Rafaga(640), w = D.W / 2 + 26, e = D.modo == D.atraccion ? 1 : .86, um = D.Hace(D.moneda);
            for (int k = 0; k < 2; k++) D.Ondea(I.rama, k == 1 ? D.W - w : 0, -52, w, new() { amp = amp, n = 14, fase = k * 2, voltea = k == 1 });
            double el = D.Hace(D.elige), sube = D.modo == D.atraccion && D.portada != null && el < 3.6 ? D.Sv(el / .35) * (1 - D.Sv((el - 3.1) / .5)) : 0;
            Colgado(I.sobrecito, 116, 104, 30, 62, 0, false, e, um, sube); Colgado(I.vidriorosa, 214, 92, 46, 74, 1, true, e, um, sube); Colgado(I.vidriorojo, 338, 104, 34, 72, 2, true, e, um, sube);
            Colgado(I.vidriorosa, 466, 94, 50, 70, 3, true, e, um, sube); Colgado(I.vidriorojo, 812, 94, 54, 72, 4, true, e, um, sube); Colgado(I.vidriorosa, 940, 104, 32, 72, 5, true, e, um, sube);
            Colgado(I.vidriorojo, 1064, 92, 48, 74, 6, true, e, um, sube); Colgado(I.sobrecito, 1166, 104, 28, 62, 0, false, e, um, sube);
            // el corazon grande: late en su lugar, colgado del centro
            double g = (.022 + .04 * Math.Exp(-um)) * Math.Sin(D.t * 1.25) + .012 * D.viento * D.Racha(640), la = um < 2 ? Latido(um - .12) : 0, s = 1 + .055 * (D.suena ? 1.6 * D.golpe : Latido(D.Mod(D.t, 1.35))) + .24 * la,
                H = 172 * e, L = e < 1 ? 66 : 84, X = D.W / 2 - Math.Sin(g) * L, Y = -6 + L * Math.Cos(g) - D.lisAlza * D.lis, al = 1 - D.lis * 0;
            D.Luz(X, Y + 4, (64 + 64 * la) * e, C(255, 50, 90), .36 + .5 * la); D.Sp(I.corazon, X, Y, new() { h = H * s, ay = .52, giro = g * 1.4, al = al });
            // la moneda: del corazon grande brota otro dibujado con corazoncitos de perla; late con el (pum-pum) y se va volando hacia los lados, por la guirnalda
            if (um < 3)
            {
                int n = 22; double R = 130 * e * (.35 + .65 * D.Sv((um - .12) / .42)) * (1 + .10 * Latido(um - .80) + .07 * Latido(um - 1.45)), cy = e < 1 ? 84 : 104;
                for (int i = 0; i < n; i++)
                {
                    double v = um - .12 - .012 * Math.Abs(i - n / 2.0); if (v < 0) continue;
                    double va = D.Sv((um - 1.75 - .02 * (i % 5)) / 1.15), x = X + R * CONT[i * 2] * (1 + 2.5 * va), y = cy - R * CONT[i * 2 + 1] * (1 - .45 * va) - 26 * va, a = D.Lim(v * 7) * (1 - D.Sv((va - .55) / .45)); if (a < .03) continue;
                    D.Luz(x, y, (24 + 10 * Latido(um - .80)) * e, C(255, 120, 160), .55 * a);
                    D.Sp(I.corb, x, y, new() { h = (i % 2 != 0 ? 25 : 31) * e * (1 + .22 * Latido(um - .80)), al = a, giro = .16 * Math.Sin(um * 5 + i * 2), crudo = true });
                }
            }
        }
        private static void Colgado(int n, double x, double y, double l, double h, int i, bool late, double e, double um, double sube)
        {
            if (sube != 0 && Math.Abs(x - D.portada[0]) < 150) y -= 74 * sube;
            double b = late ? (D.suena ? .20 * D.b[i] : .05 * Latido(D.Mod(D.t + i * .11, 1.35))) : 0, o = um < 3 ? .25 * D.Ola(um - .25, Math.Abs(x - 640) / 700, 1.2, .15) : 0;
            D.Cuelga(n, x, y, l, new() { h = h * e * (1 + b + o), hilo = 0xe8b19a, fase = x * .013, amp = .05 + .45 * Rafaga(x) });
        }

        private static readonly int[] PETALO = { I.petalo0 };
        private static readonly uint[] CHISPA = { C(255, 170, 190), C(255, 226, 210) };
        internal override void Vuela()
        {
            D.Cae(new() { s = PETALO, cuadros = 6, n = 15, tam = (15, 30), vel = 30, gira = .35, mece = 34, sem = 3 });
            if (D.modo != D.normal) for (int i = 0; i < 2; i++)
            {
                double H = D.Raya - 190, v = D.Mod(D.t * (11 + 3 * i) + (i != 0 ? .62 : .30) * H, H), k = v / H, h = (i != 0 ? 84 : 72) * (1 - .25 * k) * Math.Max(.85, D.e), x = (i != 0 ? D.W - 30 : 30) + 7 * Math.Sin(D.t * .45 + i * 2.3), y = D.y0 - 90 - k * (D.y0 - 190);   // se cuenta hasta la raya quieta: la que se mueve solo lo estira
                D.Sp(I.globocor, x, y, new() { h = h, al = D.Lim(k * 9) * D.Lim((1 - k) * 12), giro = .07 * Math.Sin(D.t * .7 + i) });
            }
            D.Chispas(new() { n = 4, c = CHISPA, r = 15 });
            // la rafaga: petalos que cruzan de lado a lado dando vueltas
            double u = D.Hace(D.cambia);
            if (u < 3.4 && D.modo != D.normal) for (int i = 0; i < 46; i++)
            {
                double q = D.Az(i * 1.9 + D.Veces(D.cambia) * 13), v = u - .9 * D.Az(i * 4.3); if (v < 0 || v > 2.4) continue;
                double k = v / 2.4, x = -60 + (D.W + 160) * (k * (.75 + .5 * q)), y = D.Mez(70, D.y0 - 60, D.Az(i * 7.7)) + 70 * Math.Sin(k * 5 + i) * (.4 + q) + 40 * k, al = D.Lim(k * 7) * D.Lim((1 - k) * 4) * Math.Max(.0, D.Z(x, Math.Min(y, D.y0 - 36), 50));
                if (al > .03) D.Vuelta(I.petalo0, 6, v * (1.1 + q) + q, x, y, new() { h = 22 + 26 * D.Az(i * 2.7), al = al, giro = v * 2.4 * (q - .4) + i });
            }
        }

        // con «Lo mas pedido» en la pantalla, lo del piso se aleja y se achica para que se lea el ultimo renglon
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .60 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private static void Farola(double x, bool voltea)
        {
            D.Pon(I.farola, x, 182, new() { pared = true, voltea = voltea }); D.Foco(.19, .18, 30, C(255, 196, 130), .6, D.vela); D.Foco(.81, .18, 30, C(255, 196, 130), .6, D.vela);
        }
        private void Piso()
        {
            double[] P = D.portada; double u = D.Hace(D.elige); bool at = D.modo == D.atraccion;
            // la carta que sale de atras de la portada
            if (u < 3.5 && (P != null || !at))
            {
                bool ex = D.modo == D.extendido; double L = P != null && !ex ? P[2] : 200, X = ex ? 196 : (P != null ? P[0] : 640), Y = ex ? D.y0 : (P != null ? P[1] - L / 2 : 700), H = Math.Max(74, L * .32),
                    sale = u < .4 ? D.Sv(u / .4) * (1 + .22 * Math.Sin(D.PI * u / .4)) : (u > 2.9 ? 1 - D.Sv((u - 2.9) / .5) : 1);
                int k = u < .42 ? 0 : u < .56 ? 1 : u < 2.75 ? 2 : u < 2.85 ? 1 : 0; double y = Y + H * .62 - H * (ex ? 2.55 : 1.0) * sale;
                bool ch = !at;
                for (int i = 0; i < 24; i++)
                {
                    double v = u - (D.modo == D.normal ? .05 : .56) - .05 * i; if (v < 0 || v > 2.5) continue;
                    double q = D.Az(i * 3.3 + D.Veces(D.elige) * 5), w = D.Az(i * 5.7), kk = v / 2.5, la = (i % 2 != 0 ? 1 : -1) * (.25 + .75 * q), x = X + la * (ch ? 170 : (L < 360 ? 240 : 430)) * (1 - Math.Exp(-v * 1.9)) + 10 * Math.Sin(v * 4 + i),
                        yy = y - H * .2 - (ch ? 110 : 78) * (.45 + .75 * w) * Math.Sin(Math.Min(1.9, v * 2.6)) + (ch ? 46 : 96) * v * v * .8, al = D.Lim(v * 7) * D.Lim((1 - kk) * 2.6) * (ch ? 1 : Math.Max(.0, D.Z(x, yy, 40)));
                    if (al > .03) Cora(v * (.4 + .3 * q) + q, x, yy, new() { h = (26 + 24 * D.Az(i * 2.1)) * (ch ? .72 : 1) * (.6 + .4 * D.Lim(v * 3)), al = al, giro = .3 * Math.Sin(v * 3 + i), crudo = true });
                }
                if (D.modo != D.normal) { D.Luz(X, y, H * .72, C(255, 150, 170), .5 * Math.Sin(D.PI * D.Lim(u / 3.2))); D.Sp(SOBRE[k], X, y, new() { h = H, giro = .05 * Math.Sin(u * 7) * Math.Exp(-u * 1.4) }); }
            }
            // el globo amarrado a la mano del osito
            if (D.modo != D.normal) { double h = 156 * D.e, g = .07 * Math.Sin(D.t * .9) + .05 * D.viento * D.Racha(330) + .35 * Rafaga(330); D.Sp(I.globocor, 352, D.y0 - 24 * D.e, new() { h = h, ay = .985, giro = g }); }
            // en la pared, por atras de los titulos: con la moneda late sobre la barra una hilera de corazones, de Creditos hacia el otro lado; al cambiar la
            // cancion la rafaga de petalos corre por ahi
            if (D.modo == D.normal)
            {
                double m = D.Hace(D.moneda), uc = D.Hace(D.cambia);
                if (m < 4.2) for (int i = 0; i < 12; i++)
                {
                    double x = 1222 - 105 * i, v = m - .09 * i; if (v < 0 || v > 2.9) continue;
                    double s = D.Sv(v / .22) * (1 - D.Sv((v - 2.3) / .6)), la = Latido(v - .10) + .8 * Latido(v - 1.35);
                    D.Luz(x, D.y0 - 26, (23 + 17 * la) * s, C(255, 60, 100), .7 * s); Cora(.5 + .10 * Math.Sin(v * 4 + i), x, D.y0 - 22 - 5 * la, new() { h = (30 + 13 * la) * s, crudo = true });
                }
                if (uc < 3.2) for (int i = 0; i < 20; i++)
                {
                    double q = D.Az(i * 1.9 + D.Veces(D.cambia) * 13), v = uc - .9 * D.Az(i * 4.3); if (v < 0 || v > 2.2) continue;
                    double k = v / 2.2, x = -40 + (D.W + 120) * k * (.78 + .45 * q), y = D.y0 - 14 - 52 * D.Az(i * 7.7) - 16 * Math.Sin(k * 9 + i) * q;
                    D.Vuelta(I.petalo0, 6, v * (1.1 + q) + q, x, y, new() { h = 24 + 16 * D.Az(i * 2.7), al = D.Lim(k * 8) * D.Lim((1 - k) * 5), giro = v * 2.4 * (q - .4) + i });
                }
            }
            Farola(64, false);
            D.Pon(I.banca, 188, 82); D.Pon(I.oso, 300, 116, new() { pared = true }); D.Pon(I.topiario, 436, 156, new() { pared = true }); D.Pon(I.chocolates, 540, 74); D.Pon(I.buzon, 716, 156, new() { pared = true });
            D.Pon(I.copas, 818, 116, new() { pared = true }); D.Pon(I.ramo, 922, 134, new() { pared = true });
            if (D.modo != D.extendido) D.Pon(I.chocolates, 1016, 60, new() { voltea = true });
            D.Pon(I.banca, 1106, 82, new() { voltea = true }); Farola(1218, true);
            D.Fila(); D.Suelo(I.petalos, new() { n = 2, alto = .62, baja = 8 });
            // las burbujas de las copas suben con los agudos
            if (D.modo != D.normal)
            {
                double h = 116 * D.e;
                for (int i = 0; i < 7; i++) { double v = D.Mod(D.t * (.35 + .1 * (i % 3)) + i * .37, 1); D.Luz(818 + (i % 2 != 0 ? 1 : -1) * 20 * D.e + 6 * Math.Sin(v * 6 + i), D.y0 - h * .86 - v * 44 * D.e, 3.4 * (1 - v * .5), C(255, 214, 220), Math.Sin(D.PI * v) * (.35 + .6 * (D.suena ? D.b[6] : .4))); }
            }
            // los cisnes: en la atraccion nadan en el agua del piso y sus cuellos hacen un corazon; al echar la moneda se juntan
            if (D.modo == D.extendido || at)
            {
                double s0 = D.modo == D.extendido ? 622 : 624 + 14 * Math.Sin(D.t * .21), s1 = D.modo == D.extendido ? D.y0 - 5 : D.y0 + 66, s2 = D.modo == D.extendido ? 64 : 92;
                double ju = D.Lim(1 - D.Hace(D.moneda) / 4), d = s2 * (.475 + (at ? .07 * (1 - ju) * (.5 + .5 * Math.Sin(D.t * .4)) : 0));
                for (int k = -1; k < 2; k += 2)
                {
                    double x = s0 + k * d, y = s1 + (at ? 1.6 * Math.Sin(D.t * 1.1 + k) : 0);
                    if (at) { D.Luz(x, y - 1, s2 * .62, C(190, 205, 255), .22, 3.2); D.Luz(s0 + k * (d + 16), y + 7, s2 * .8, C(190, 205, 255), .12, 2.4); D.Espejo(I.cisne, x, y - 3, s2, new() { voltea = k > 0 }); }
                    D.Sp(I.cisne, x, y, new() { h = s2, ay = 1, voltea = k > 0 });
                }
            }
        }
        // en la pared: un candado de corazon cuelga de la esquina del disco elegido y se mece al mover
        internal override void Elegido(double a, double b, double m)
        {
            double k = Math.Max(0, 1 - m / 1.4); D.Sp(I.dije, a + 20, b - 2, new() { h = 62 * (1 + .10 * D.golpe), ay = .05, giro = .10 * Math.Sin(D.t * 1.6) + .55 * k * Math.Sin(m * 10) });
        }
    }
}
