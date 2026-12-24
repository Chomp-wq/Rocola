// LAS FECHAS NUEVAS: EL DIA DEL PADRE (Pruebas/Fechas60/maqueta/f/padre.js). La moneda: el trofeo brilla y suelta estrellas. Elegir: se abre el regalo de la
// corbata. Cambia la cancion: el coche clasico arranca, da la vuelta y se estaciona. La musica: vibran las cuerdas de la guitarra y se mece la herramienta.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;

namespace Rocola
{
    internal sealed partial class F6Fecha_padre : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "padre"; } }
        internal F6Fecha_padre()
        {
            nombre = "D\u00eda del Padre"; dias = "Tercer domingo de junio"; pie = 15; aurora = new[] { C(40, 96, 235), C(240, 184, 76), C(110, 170, 255), C(196, 120, 60) };
            // LO QUE YA EXISTE: un cinturon de cuero encima de las barras, con hebilla, costura y tachuelas; cadena de reloj con dijes abajo; esquineros de laton
            // como de baul; corbatin y llave en los botones; la cancion es una carretera y la avanza el coche
            arriba = new RocolaOsF6Viste { img = I.cuerocap, alto = 27, sube = .60, en = En(barra: 1.10, buscar: .76, panel: .68, lista: .95, boton: .62, tarjeta: .60, pastilla: .44, marco: .78, casilla: .50, cubo: 1.02, letras: .56) };
            abajo = new RocolaOsF6Viste { img = I.leontina, alto = 30, sube = .10, en = En(buscar: .56, letras: .52, lista: .85, panel: .50, cubo: .95) };
            esquina = new RocolaOsF6Viste { img = I.esquinero, tam = 52, al = 1, en = En(barra: 1, lista: .86, panel: .70, buscar: .62) };
            gorro = new RocolaOsF6Gorro { img = I.sombrero, alto = .92, dy = .56, giro = -.10 };
            onda = new uint[] { 0xffc65a, 0xffe9bd, 0x5e9bff };
            cabeza = new RocolaOsF6Cabeza { img = I.cochecito, alto = 27, dy = -7, luz = C(255, 214, 140) };
        }
        private static readonly int[] CO = { I.corbazul, I.corbvino, I.corboro, I.corbrombo, I.corbpetroleo };
        private static readonly int[] ESTRE = { I.estre }, REGALA = { I.corbatin, I.corbvino, I.corbatin, I.corboro, I.corbatin, I.corbrombo };
        private static readonly double[] LX = { 70, 146, 284, 360, 500, 780, 920, 996, 1134, 1210 }, LH = { 136, 126, 132, 122, 126, 126, 122, 132, 126, 136 };
        private static readonly int[] LC = { 0, 1, 3, 2, 4, 1, 0, 2, 4, 3 };
        private static readonly double[] PT = { 26, 33, 29 }, PQ = { .10, .52, .80 }, PY = { 262, 292, 590 }, PH = { 46, 38, 42 };
        private static readonly uint[] CHISPA = { C(255, 214, 120), C(150, 190, 255) };
        private static readonly int[] HN = { I.martillo, I.llave, I.serrucho, I.desarmador, I.llave };
        private static readonly double[] HX = { -1.10, -.55, 0, .55, 1.10 }, HH = { 66, 64, 72, 60, 56 };

        // lo que brinca en la mesa: sale de (a,b), cae, bota dos veces en el piso F y se queda un momento. tam es el lado (cada cosa guarda su forma); se apaga si llega a un texto
        private struct BotaO { internal double sem, n, k, g, v, dur, abre; internal (double, double) tam; }
        private static void Bota(int[] s, double a, double b, double F, double u, in BotaO o)
        {
            double d = o.dur; if (u < 0 || u >= d) return;
            int n = (int)D.Round(o.n * Math.Min(1, D.cuota + .2)); double k = D.Or(o.k, 1), g = o.g * k;
            for (int i = 0; i < n; i++)
            {
                double q = o.sem + i * 4.13; int c = s[i % s.Length]; var (fw, fh) = D.Mide(c);
                double an = (-90 + (D.Az(q) - .5) * o.abre) * D.PI / 180, v = o.v * k * (.45 + .55 * D.Az(q + 1)), L = (o.tam.Item1 + (o.tam.Item2 - o.tam.Item1) * D.Az(q + 2)) * k, h = L * Math.Sqrt(fh / fw), f = F - h * .35 - (i % 4) * 2 * k;
                double vy = Math.Sin(an) * v, t = u, Y0 = b, X = a + Math.Cos(an) * v * Math.Min(u, 1.5) * (1 - .16 * Math.Min(u, 1.5)), Y = f;
                for (int r = 0; r < 3; r++) { double w = Math.Sqrt(Math.Max(0, vy * vy + 2 * g * (f - Y0))), t1 = (w - vy) / g; if (t < t1) { Y = Y0 + vy * t + .5 * g * t * t; break; } t -= t1; vy = -w * .42; Y0 = f; }
                D.Sp(c, X, Y, new() { h = h, al = D.Lim((d - u) / (d * .25)) * D.Lim(u * 14) * D.Z(X, Y, 14), giro = Math.Min(u, 1.3) * 7 * (D.Az(q + 4) - .5) + q });
            }
        }
        // el coche da la vuelta a la manzana. Devuelve [x, corriendo de 0 a 1, 1 si va de regreso por la calle de atras]: se va por la derecha, pasa al fondo hacia la
        // izquierda, y entra otra vez a estacionarse. u: cuanto hace que cambio la cancion
        private const double FIN = 5.6;
        private static (double, double, double) Ruta(double u, double x0)
        {
            double S = D.W + 160 - x0; if (u > FIN) return (x0, 0, 0); if (u < 1.4) { double q = u / 1.4; return (x0 + S * q * q * q, q, 0); }
            if (u < 1.55) return (-400, 0, 0); if (u < 3.35) { double q = (u - 1.55) / 1.8; return (D.W + 90 - (D.W + 180) * q, 1, 1); }
            double p = (u - 3.35) / (FIN - 3.35), e = 1 - Math.Pow(1 - p, 2.6); return (-170 + (x0 + 170) * e, 1 - p, 0);
        }

        internal override void Arriba()
        {
            bool at = D.modo == D.atraccion; double e = at ? 1 : .84, w = D.W / 2 + 14, sac = Math.Exp(-D.Hace(D.cambia) * 1.8), um = D.Hace(D.moneda), Y0 = -20; O A = new() { amp = 2 + 7 * sac, n = 14 };
            // las corbatas cuelgan de la correa; van detras de ella
            for (int i = 0; i < 10; i++)
            {
                double qx = LX[i]; int k = qx < 640 ? 0 : 1; double u = k == 1 ? (D.W - qx) / w : qx / w, t = ((u * 6.9) % 2.3) / 2.3 * 2 - 1, Y = Y0 + (.455 - (.18 - .44 * (1 - t * t))) * w / 6.9 + D.OlaY(u, A with { fase = k * 2 });
                D.Cuelga(CO[LC[i]], qx, Y - 4, at ? 4 : 8, new() { h = LH[i] * e, hilo = 0, ay = .05, amp = .075 + .05 * sac, vel = 1.5 + .2 * D.Az(i), gira = 1.7, sx = .88 + .12 * Math.Cos(D.t * .7 + i * 1.9) });
            }
            for (int k = 0; k < 2; k++)
            {
                double a = k == 1 ? D.W - w : 0; O o = A with { fase = k * 2, voltea = k == 1 }; D.Ondea(I.correa, a, Y0, w, o); var (fw, fh) = D.Mide(I.correa); double h = w * fh / fw; int i = 0;
                foreach (var p in D.Puntos(I.correa))
                {
                    double u = k == 1 ? 1 - p[0] : p[0], X = a + u * w, Y = Y0 + p[1] * h + D.OlaY(u, o), ol = D.Ola(um, X / D.W), q = D.suena ? .55 + .45 * D.b[i % 8] : .62 + .10 * Math.Sin(D.t * 1.3 + i);
                    D.Luz(X, Y, 22 + 13 * ol, C(255, 176, 84), .66 * q + .8 * ol); i++;
                }
            }
            // el corbatin grande y, colgado de el, el reloj de bolsillo que lleva el compas
            double g = .018 * Math.Sin(D.t * 1.0) + .10 * sac * Math.Sin(D.t * 8);
            D.Sp(I.relojon, D.W / 2, 80 * e, new() { h = 152 * e, ay = .02, al = 1 - D.lis, giro = (D.suena ? .20 : .09) * (.4 + .6 * D.ca) * Math.Sin(D.t * D.PI) + .12 * sac * Math.Sin(D.t * 9) });
            D.Sp(I.corbatin, D.W / 2, 52 * e, new() { h = 138 * e, giro = g });
        }
        // avioncitos de papel que planean de lado a lado
        private static double Vy(int i, double a) { return PY[i] * (D.y0 / 912) + 46 * Math.Sin(a * 8.5 + i * 2) + 16 * Math.Sin(a * 21 + i); }
        internal override void Vuela()
        {
            for (int i = 0; i < 3; i++)
            {
                double P = PT[i], q = D.Mod(D.t / P + PQ[i], 1); int de = i == 1 ? -1 : 1;
                double X = D.W / 2 + de * (q - .5) * (D.W + 260), Y = Vy(i, q), an = Math.Atan2(Vy(i, q + .004) - Vy(i, q - .004), .008 * (D.W + 260)) * 1.1;
                D.Sp(I.avion, X, Y, new() { h = PH[i], giro = de * an, voltea = de < 0, al = D.Z(X, Y, 90) });
            }
            D.Chispas(new() { n = 3, c = CHISPA, r = 24 });
        }
        // con la lista «Lo mas pedido» la fila se hace chica: detras de sus renglones no queda nada
        internal override void Abajo()
        {
            double e = D.e, p = D.pie, q = D.Sv(D.lis); if (q > 0) { D.e = e * (1 - .66 * q); D.pie = p * (1 + 1.1 * q) * e / D.e; }
            Piso(); D.e = e; D.pie = p;
        }
        private static double V(int k, int s) { return .05 * Math.Sin(D.t * 1.4 + k * 1.9) + .17 * s * Math.Min(1, D.b[k]) * Math.Sin(D.t * 6.2 + k * 2.1); }
        private void Piso()
        {
            bool at = D.modo == D.atraccion; double e = D.e, y0 = D.y0, um = D.Hace(D.moneda), ue = D.Hace(D.elige), g = D.golpe; double[] b = D.b; int s = D.suena ? 1 : 0;
            if (D.modo != D.normal)
            {   // el coche va por la calle de atras: el piso le tapa el filo de las llantas
                var (cx, co, re) = Ruta(D.Hace(D.cambia), 868); double h = 92 * e, w = h * 2.45, by = y0 - D.pie * e - (at ? 11 * e : 1), giro = cx / (17 * e);
                if (re != 0) { double H = 54 * e, W1 = H * 2.45, Y = by - 13 * e; D.Sombra(cx, Y, W1 * .9, .4); D.Sp(I.cochecito, cx, Y, new() { h = H, ay = .94, voltea = true, al = .9 }); D.Luz(cx - W1 * .46, Y - H * .42, 60 * e, C(255, 226, 160), .5, 18 * e); }
                else if (cx > -300)
                {
                    D.Sombra(cx, by, w * .9, .5); double bo = .8 * Math.Sin(D.t * (co > 0 ? 30 : 3)) * (co > 0 ? 1 : .3 * s); D.Sp(I.coche, cx, by + bo, new() { h = h, ay = .94, giro = -.02 * co });
                    RocolaOsF6Punto[] pc = D.Puntos(I.coche);
                    for (int i = 0; i < pc.Length && i < 2; i++) D.Sp(I.rueda, cx + (pc[i][0] - .5) * w, by - (.94 - pc[i][1]) * h, new() { h = 39 * e, giro = giro });
                    RocolaOsF6Punto f = pc[2]; D.Luz(cx + (f[0] - .5) * w, by - (.94 - f[1]) * h, 26 * e, C(255, 230, 170), .45 + .4 * co); if (co > 0) D.Luz(cx + (f[0] - .5) * w + 70 * e, by - (.94 - f[1]) * h + 6, 100 * e, C(255, 226, 160), .40 * Math.Min(1, co * 3), 26 * e);
                }
                // humito del escape
                double uc = D.Hace(D.cambia);
                if (uc < 6.4) for (int i = 0; i < 9; i++) { double t0 = i < 4 ? i * .16 : 3.6 + (i - 4) * .26, t = uc - t0; if (t < 0 || t > 1.5) continue; double x0 = Ruta(t0, 868).Item1 - w * .5; D.Sp(I.humo, x0 - 16 * t, by - 14 * e - 30 * t, new() { h = (16 + 34 * t) * e, al = .62 * (1 - t / 1.5), giro = t + i }); }
            }
            D.Suelo(I.tarima, new() { n = 2, sobra = 0, baja = 3 });
            const double T = 250, TH = 150;
            if (D.modo != D.normal) D.Sp(I.taller, T, y0 + 2 - D.pie * e, new() { h = TH * e, ay = 1 });
            D.Pon(I.guitarra, 64, 186, new() { pared = true, giro = .004 * s * g * Math.Sin(D.t * 60) }); D.Pon(I.barril, 146, 112, new() { pared = true });
            D.Pon(I.balon, 388, 42, new() { pared = true, giro = .5 * Math.Sin(D.t * .5), ay = 1 });
            D.Pon(I.caja, 446, 54); D.Pon(I.triangulo, 722, 68); D.Pon(I.trofeo, 632, 172, new() { pared = true, sy = um < .6 ? 1 + .05 * Math.Sin(um * 16) * (1 - um / .6) : 1 });
            D.Pon(I.asador, 1034, 140, new() { pared = true, sombra = .6 }); D.Foco(.44, .52, 40, C(255, 96, 30), .55, D.vela);
            D.Pon(I.sillon, 1142, 138, new() { sombra = .8 }); D.Pon(I.lampara, 1232, 190, new() { pared = true }); D.Foco(.5, .24, 60, C(255, 186, 100), .60, D.fijo);
            D.Fila();
            if (D.modo != D.normal)
            {   // la herramienta cuelga de sus ganchos y se mece con la cancion
                double h = TH * e, w = h * 3.6 / 2.75, yb = y0 + 2 - D.pie * e;
                for (int i = 0; i < 5; i++) D.Sp(HN[i], T + HX[i] / 3.6 * w, yb - h * (1 - .262), new() { h = HH[i] * e, ay = .03, giro = V(i, s) });
                // las cuerdas que vibran
                RocolaOsF6Punto[] p = D.Puntos(I.guitarra); double gh = 186 * e, gw = gh * 1.85 / 4.05;
                if (s != 0 && p.Length > 2) for (int i = 0; i < 3; i++) { double X = 64 + (p[0][0] - .5) * gw + (i - 1) * 3 * e + 1.2 * Math.Sin(D.t * 70 + i * 2) * b[2 + i], Y = yb - (1 - p[2][1]) * gh; D.Luz(X + gw * .06, Y, 3.2 * e, C(255, 236, 180), .75 * Math.Min(1, b[2 + i]), 58 * e); }
                // el humo del asador (la maqueta lo baja de dia segun lz.dia; el motor no recibe ese dato)
                for (int i = 0; i < 4; i++) { double q = D.Mod(D.t * .16 + i / 4.0, 1); D.Sp(I.humo, 1024 + 22 * q * Math.Sin(q * 5 + i) + 30 * D.viento * q, yb - 78 * e - 96 * e * q, new() { h = (18 + 36 * q) * e, al = .34 * Math.Sin(D.PI * q) * (D.dia > .5 ? .8 : 1), giro = q * 2 + i }); }
            }
            else
            {   // en la pared el coche cruza por encima de la barra, detras de los nombres
                double u = D.Hace(D.cambia);
                if (u < 2.8) { double X = -60 + (D.W + 120) * u / 2.8, H = 46; D.Sp(I.cochecito, X, D.y0 - 1 + .7 * Math.Sin(D.t * 30), new() { h = H, ay = .94 }); D.Luz(X + H * 1.1, D.y0 - H * .42, 70, C(255, 226, 160), .6, 22); for (int i = 1; i < 5; i++) D.Sp(I.humo, X - H * 1.2 - i * 20, D.y0 - 8 - i * 3, new() { h = 10 + i * 4, al = .5 - .1 * i, giro = i + D.t }); }
            }
            if (D.modo != D.normal)
            {
                double yb = y0 + 2 - D.pie * e;   // el trofeo brilla
                RocolaOsF6Punto[] tp = D.Puntos(I.trofeo);
                if (um < 2.6 && tp.Length > 0)
                {
                    double th = 172 * e, X = 632, Y = yb - (1 - tp[0][1]) * th, k = Math.Sin(D.PI * Math.Min(1, um / 1.6));
                    D.Luz(X, Y, 88 * e * k, C(255, 220, 130), .8 * k); D.Luz(X, Y, 150 * e * k, C(255, 244, 210), .8 * k, 3); D.Luz(X, Y, 3, C(255, 244, 210), .8 * k, 110 * e * k);
                    Bota(ESTRE, X, yb - th * .80, yb + 4 * e, um, new() { n = 30, v = 470, k = e, tam = (18, 38), dur = 2.7, abre = 172, g = 1150, sem = D.Veces(D.moneda) * 9 });
                }
                // el regalo de la corbata: la tapa salta, salen estrellas, corbatines y bigotes, y se vuelve a cerrar
                {
                    double X = 538, rh = 64 * e, rw = rh * 1.9 / 1.72, th = rw * 1.05 / 1.9, yT = yb - rh * .86; D.Sombra(X, yb - 1, rw * .95, .5);
                    double k = ue < 3 ? (ue < .5 ? D.Sv(ue / .35) : ue < 2.4 ? 1 : 1 - D.Sv((ue - 2.4) / .45)) : 0; if (k > 0) D.Luz(X, yT, 70 * e * k, C(255, 214, 130), .8 * k);
                    if (ue < 2.6) Bota(REGALA, X, yT, yb + 4 * e, ue - .12, new() { n = 13, v = 520, k = e, tam = (34, 48), dur = 2.5, abre = 160, g = 1150, sem = D.Veces(D.elige) * 13 });
                    D.Sp(I.regalo, X, yb, new() { h = rh, ay = 1 }); D.Sp(I.tapa, X + 26 * e * k, yT - (46 * k + 10 * Math.Sin(D.PI * k) + 3 * k * Math.Sin(D.t * 5)) * e, new() { h = th, ay = .70, giro = .42 * k });
                }
            }
        }
        // de cerca: el corbatin prendido del boton BUSCAR y la llave que cuelga de AYUDA; un destello corre por las tachuelas con la moneda
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            double um = D.Hace(D.moneda), m = D.Hace(D.mueve);
            if (t == D.boton)
            {
                if (a > 600) D.Sp(I.llave, a + w + 13, b + 7, new() { h = 50, ay = .03, giro = .10 * D.Racha(a) + .05 * Math.Sin(D.t * 2.1) + .5 * Math.Exp(-m * 2.2) * Math.Sin(m * 9) });
                else D.Sp(I.corbatin, a - 3, b + 16, new() { h = 30, giro = -.32 + .05 * Math.Sin(D.t * 1.6) + .25 * Math.Exp(-m * 3) * Math.Sin(m * 16) });
            }
            if (um < 1.6 && (t == D.barra || t == D.letras || t == D.buscar)) for (int i = 0; i < 16; i++) { double X = a + w * (i + .5) / 16, o = D.Ola(um, D.Lim(X / D.W), .95, .08); if (o > .05) D.Luz(X, b - 2, 22, C(255, 226, 150), .95 * o); }
            if (t == D.barra && D.modo == D.normal && um < 1.6) { double k = Math.Sin(D.PI * Math.Min(1, um / 1.2)); D.Luz(1196, b + 32, 120 * k, C(255, 214, 130), .7 * k, 40); D.Estalla(ESTRE, 1196, b + 26, um, new() { n = 22, v = 300, g = 430, tam = (12, 22), abre = 176, dur = 1.3, sem = D.Veces(D.moneda) * 7 }); }
        }
        // al pedir una cancion la portada se pone corbata: cae desde su orilla de arriba, rebota, se mece y se vuelve a subir
        internal override void Delante()
        {
            double u = D.Hace(D.elige); double[] P = D.portada; if (u > 3 || P == null) return; double S = P[2]; bool ex = D.modo == D.extendido;
            double top = P[1] - S / 2 + (ex ? 0 : D.modo == D.normal ? 12 : 2), k = u < 2.45 ? 1 - Math.Exp(-u * 5) * Math.Cos(u * 9) : 1 - D.Sv((u - 2.45) / .5), h = S * (D.modo == D.normal ? .68 : .64);
            D.Sp(I.corbatota, P[0], top, new() { h = h, ay = .10, sy = Math.Max(.02, k), giro = .10 * Math.Sin(u * 4.2) * Math.Exp(-u * .9), al = Math.Min(1, u * 9) * D.Sv((3 - u) / .18) });
        }
        // en la esquina del disco elegido: el reloj de bolsillo, que oscila cuando se mueve la eleccion
        internal override void Elegido(double a, double b, double m) { D.Sp(I.reloj, a + 15, b - 3, new() { h = 80, ay = .02, giro = .06 * Math.Sin(D.t * 1.9) + .55 * Math.Exp(-m * 1.5) * Math.Sin(m * 6.5) }); }
    }
}
