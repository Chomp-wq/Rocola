// LAS FECHAS NUEVAS: EL MOTOR, LO QUE SE DIBUJA (deco.js pasado a C#, los mismos nombres): sp, luz, ondea, cuelga, vuelta, tira, suelo, espejo, sombra, fila,
// cae, sube, chispas, estalla, ola, late y z. Cada funcion hace las cuentas de la maqueta y deja sus vertices con las de RocolaOs.F6MotorMalla.cs.
// Los Apunta... son solo de las pruebas (metodos parciales: en la rocola no existen y el compilador quita la llamada).
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static partial class RocolaOsF6
    {
        // la transparencia que trae puesta el lienzo: en la maqueta casi todo la pone de nuevo y la deja en 1, y las orillas (tira) la multiplican
        private static double Ga = 1;
        private static readonly RocolaOsF6O nada = new RocolaOsF6O();

        // la medida de una imagen (el cuadro completo que se renderizo, en puntos de la rocola)
        internal static (double, double) Mide(int n) { return (ima[n].FW, ima[n].FH); }
        internal static double Largo(int n) { return ima[n].W / (double)ima[n].H; }      // cuantas veces su alto mide el largo de una tira

        // cuanto de una caja cae en la pantalla
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool Fuera(double a, double b, double w, double h) { return !(Math.Min(W, a + w) - Math.Max(0, a) > 0 && Math.Min(H, b + h) - Math.Max(0, b) > 0); }

        // PINTA LA IMAGEN n con su ancla (ax, ay: 0 a 1 del cuadro completo) en (a, b). o: h (alto) | w (ancho) | esc, giro, al, ax, ay, voltea, sx (aplasta a lo
        // ancho), sy (aplasta a lo alto, ya girada), suma (suma luz), crudo (sin la tinta de la hora)
        internal static void Sp(int n, double a, double b) { Sp(n, a, b, nada); }
        internal static void Sp(int n, double a, double b, in RocolaOsF6O o)
        {
            double A = Ni(o.al, 1) * al; if (A <= .004 || parte == SoloTiras) return;
            if (o.h <= .3) return;
            ref readonly RocolaOsF6Imagen q = ref ima[n];
            double s = !double.IsNaN(o.h) ? o.h / q.FH : (o.w != 0 && !double.IsNaN(o.w) ? o.w / q.FW : Or(o.esc, 1)), ax = Ni(o.ax, .5), ay = Ni(o.ay, .5), sy = Ni(o.sy, 1), sx = Ni(o.sx, 1); if (o.voltea) sx = -sx;
            double L = (q.OX - ax * q.FW) * s, U = (q.OY - ay * q.FH) * s, w = q.W * s, h = q.H * s, g = Or(o.giro, 0), mx = (L + w / 2) * sx, my = U + h / 2, c = 1, z = 0;
            if (g != 0) (z, c) = Math.SinCos(g);
            double ca_ = Math.Abs(c), za = Math.Abs(z), aw = w * Math.Abs(sx), bw = aw * ca_ + h * za, bh = aw * za + h * ca_, cx = a + mx * c - my * z, cy = b + mx * z + my * c;
            if (Fuera(cx - bw / 2, cy - bh / 2, bw, bh) || !(w * h * Math.Abs(sx * sy) > 1e-6)) return;     // (de canto no se ve)
            // la matriz: gira, aplasta a lo ancho y, si se pide, aplasta a lo alto de la pantalla
            double m0 = c * sx, m1 = z * sx, m2 = -z, m3 = c;
            if (sy != 1) { double k = sy - 1, p0 = 1 + k * z * z, p1 = k * z * c, p3 = 1 + k * c * c, n0 = m0 * p0 + m2 * p1, n1 = m1 * p0 + m3 * p1; m2 = m0 * p1 + m2 * p3; m3 = m1 * p1 + m3 * p3; m0 = n0; m1 = n1; }
            A = Lim(A); ApuntaImagen(n, 0, 0, q.W, q.H, m0, m1, m2, m3, a, b, L, U, w, h, A, o.suma, o.crudo);
            Imagen(q, m0, m1, m2, m3, a, b, L, U, s, Tinta(A, o.suma, o.crudo), w * h * Math.Abs(sx * sy), o.crudo);
        }

        // UN BRILLO REDONDO que suma luz: c es su color y ry su alto si no es redondo
        internal static void Luz(double a, double b, double r, uint c, double fuerza = 1, double ry = 0)
        {
            fuerza *= al * luzK; if (fuerza <= .01) return; if (ry == 0 || double.IsNaN(ry)) ry = r;
            if (Fuera(a - r, b - ry, 2 * r, 2 * ry)) return;
            fuerza = Lim(fuerza); ApuntaLuz(a, b, r, ry, c, fuerza); Brillo(a, b, r, ry, Color(c, fuerza, true)); Ga = 1;
        }

        // UNA TIRA LARGA (guirnalda, listones) que se mece; (a, b) es su esquina de arriba a la izquierda y w su ancho. La maqueta la pega en n rebanadas, cada
        // una corrida lo que le toca a su mitad; aqui es una sola malla con la misma onda en cada orilla de columna: pasa por los mismos lugares, sin escalones
        internal static void Ondea(int n, double a, double b, double w) { Ondea(n, a, b, w, nada); }
        internal static void Ondea(int n, double a, double b, double w, in RocolaOsF6O o)
        {
            ref readonly RocolaOsF6Imagen q = ref ima[n];
            double s = w / q.FW, am = AmpO(o), A = Ni(o.al, 1) * al, f = Or(o.fase, 0); if (A <= .004) return;
            A = Lim(A); ApuntaOndea(n, a, b, w, s, o.n != 0 ? o.n : 12, am, f, o.voltea, A);
            Onda(q, a, b, w, s, am, f, o.voltea, Tinta(A, false, false)); Ga = 1;
        }
        // a que alto esta esa tira en k (0 a 1 a lo ancho): para que lo que cuelga se mueva con ella
        internal static double OlaY(double k) { return OlaY(k, nada); }
        internal static double OlaY(double k, in RocolaOsF6O o) { return AmpO(o) * Math.Sin(t * 1.15 + k * 7 + Or(o.fase, 0)) * Math.Sin(PI * k); }

        // LA RAFAGA que va pasando por la pantalla (de -1 a 1) en ese lugar: todo lo que cuelga la usa, asi se mece junto
        internal static double Racha(double a) { return Math.Sin(t * .55 - a * .0042) * .6 + Math.Sin(t * .23 - a * .0021 + 1.3) * .4; }

        // LA SOMBRA DE CONTACTO bajo algo parado en el piso
        internal static void Sombra(double a, double b, double w, double fuerza = 1)
        {
            fuerza *= al; if (fuerza <= .02) return;
            double h = w * .16; fuerza = Lim(fuerza); ApuntaSombra(a - w / 2, b - h / 2, w, h, fuerza);
            Recto(a - w / 2, b - h / 2, w, h, Hoja.SombraX, Hoja.SombraY, 128, 32, Color(0x040614, fuerza, false)); Ga = 1;
        }

        // EL REFLEJO de algo parado en el piso (solo en la atraccion, donde el piso brilla): de cabeza, aplastado, se va apagando y tiembla poquito
        internal static void Espejo(int n, double a, double b, double h) { Espejo(n, a, b, h, nada); }
        internal static void Espejo(int n, double a, double b, double h, in RocolaOsF6O o)
        {
            double A = Ni(o.al, 1) * al; if (modo != atraccion || A <= .004) return;
            ref readonly RocolaOsF6Imagen q = ref ima[n];
            double s = h / q.FH, w = q.W * s, hh = q.H * s, L = (q.OX - .5 * q.FW) * s, sx = o.voltea ? -1 : 1, x0, x1;
            const double ap = .42, f = .18;
            for (int i = 0; i < 4; i++)
            {
                double ai = A * (i == 0 ? .30 : (i == 1 ? .20 : (i == 2 ? .11 : .05))), X = a + Math.Sin(t * 1.7 + i * 1.4 + a) * (.5 + i * .6), Y = b + hh * ap * f * (i + 1), alto = hh * ap * f + .6, sy = q.H * (1 - (i + 1) * f);
                ApuntaImagen(n, 0, sy, q.W, q.H * f, sx, 0, 0, -1, X, Y, L, 0, w, alto, ai, false, false);
                if (i == 0) { x0 = q.B0; x1 = q.B1; } else if (i == 1) { x0 = q.B2; x1 = q.B3; } else if (i == 2) { x0 = q.B4; x1 = q.B5; } else { x0 = q.B6; x1 = q.B7; }
                if (x1 > x0) Rebanada(q, X, Y, sx, L, s, x0, x1, sy, q.H * f, alto, Tinta(ai, false, false));
            }
        }

        // UNA FRANJA DE SUELO (nieve, pasto, petalos) que tapa los pies de lo que esta parado: n imagenes a lo ancho, una si y otra no volteada
        internal static void Suelo(int nom) { Suelo(nom, nada); }
        internal static void Suelo(int nom, in RocolaOsF6O o)
        {
            if (modo != atraccion && Fecha.arriba != null && Fecha.arriba.en[barra] != 0) return;
            int n = o.n != 0 ? o.n : 2; ref readonly RocolaOsF6Imagen q = ref ima[nom];
            double w = W / n + Ni(o.sobra, 28), h = w * q.FH / q.FW * Or(o.alto, 1) * (modo == normal ? .42 : (modo == extendido ? .8 : 1));
            for (int i = 0; i < n; i++) Sp(nom, (i + .5) * W / n, y0 + Ni(o.baja, 3), new RocolaOsF6O { h = h, ay = 1, sx = w / (h * q.FW / q.FH), voltea = i % 2 == 1, al = Ni(o.al, 1) });
        }

        // el tope de las tiras (solo en la rocola, mientras una fecha viste algo por su cuenta: RocolaOs.F6Viste.cs): ninguna empieza arriba de tope. Con baja se
        // recorre entera hacia abajo (sin pasar de entra puntos adentro de la orilla); sin ella se achica lo que haga falta
        private static double tope = double.NegativeInfinity, topeOrilla, topeEntra; private static bool topeBaja;
        internal static void PonTope(double y, double orilla, bool baja, double entra) { tope = y; topeOrilla = orilla; topeBaja = baja; topeEntra = entra; }
        internal static void QuitaTope() { tope = double.NegativeInfinity; }
        // LA LISTA CON VARIAS PAGINAS (en la maqueta siempre es de una): encima van «ANTERIOR», «PAGINA 1 / 2» y «SIGUIENTE». Lo que esta quieto en su orilla de arriba se
        // pone en el hueco de la derecha, y lo que corre por ella solo se ve en los dos huecos
        internal static bool hojas;
        internal static double EnHojas(double antes, double a, double w) { return hojas ? a + w * .742 : antes; }
        internal static double EntreHojas(double u) { return hojas ? Lim((.062 - Math.Abs(Math.Abs(u - .5) - .243)) / .03) : 1; }
        // de lo que una fecha viste por su cuenta, que se pinta: todo, solo las tiras, o todo menos las tiras (en «ahora suena» lo que flota va detras de las letras)
        internal const int SoloTiras = 1, SinTiras = 2; internal static int parte;
        // UNA ORILLA (nieve, betun, flores, flecos): la imagen n a lo largo de w puntos con alto h; sus puntas (12 % de cada lado) no se estiran y lo de en medio se
        // repite en espejo, asi nunca se ve la union
        internal static void Tira(int n, double a, double b, double w, double h, double fuerza = 1)
        {
            if (parte == SinTiras) return;
            if (b < tope && b < topeOrilla) { if (topeBaja) marcoBaja = Math.Max(marcoBaja, tope - b); h = topeBaja ? Math.Min(h, topeOrilla + topeEntra - tope) : h * (topeOrilla - tope) / (topeOrilla - b); b = tope; }
            if (!(h > .3)) return;     // (casi sin alto no se ve, y sus pedazos serian miles)
            ref readonly RocolaOsF6Imagen q = ref ima[n]; const double f = .12;
            double s = h / q.H, ew = Math.Min(q.W * f * s, w * .5), mw = q.W * (1 - 2 * f) * s, L = w - 2 * ew, A = Lim(fuerza * al); if (A <= .01 || w < 4) return;
            bool una = L < mw * .6; double Q = L / mw, fl = Math.Floor(Q), cl = Math.Ceiling(Q); int N = una ? 1 : (int)Math.Max(1, Q > 1 && fl >= 1 && Q / fl < cl / Q ? fl : cl);
            A *= Ga; ApuntaTira(n, a, b, w, h, ew, L, s, una, N, A);
            Orilla(q, a, b, w, h, ew, L, s, una, N, Tinta(A, false, false));
        }

        // ALGO QUE CUELGA de un hilo en (a, b) y se mece como pendulo: largo del hilo, y lo demas como Sp. Devuelve donde quedo su amarre [x, y, angulo]
        internal static RocolaOsF6Amarre Cuelga(int n, double a, double b, double largo) { return Cuelga(n, a, b, largo, nada); }
        internal static RocolaOsF6Amarre Cuelga(int n, double a, double b, double largo, in RocolaOsF6O o0)
        {
            RocolaOsF6O o = o0;
            if (modo == extendido) largo *= .5;
            if (lis > 0 && a > lisDe && a < lisA) { if (lis >= 1) return new RocolaOsF6Amarre(a, b, 0); o.al = Ni(o.al, 1) * (1 - lis); }
            double f = Ni(o.fase, a * .013), k = Round(a), am = Suave(1, k, Ni(o.amp, .05)) * (.35 + .65 * ca) * (1 + viento), ra = Racha(a);
            double g = am * (.62 * Math.Sin(Fase(k, Or(o.vel, 1.3) * Math.Sqrt(70 / (largo + 50))) + f) + .9 * ra) + .03 * viento * (1 + ra), X = a + largo * Math.Sin(-g), Y = b + largo * Math.Cos(g);
            if (o.hilo != 0 && largo > 1) { uint c = o.hilo == RocolaOsF6O.HiloDeFabrica ? 0xC9A86A : o.hilo; double A = Lim(Ni(o.al, 1) * al * .8), gr = Or(o.gr, 1.3); ApuntaHilo(a, b, X, Y, gr, c, A); Hilo(a, b, X, Y, gr, Color(c, A, false)); Ga = 1; }
            if (double.IsNaN(o.ay)) o.ay = 0; o.giro = g * Ni(o.gira, 1.5) + Or(o.giro, 0); Sp(n, X, Y, o);
            return new RocolaOsF6Amarre(X, Y, g);
        }

        // UN CUADRO DE UNA VUELTA en 3D ya renderizada: n imagenes seguidas desde base0; u es la vuelta (0 a 1, se repite). Con funde se mezcla con la que sigue
        internal static void Vuelta(int base0, int n, double u, double a, double b) { Vuelta(base0, n, u, a, b, nada); }
        internal static void Vuelta(int base0, int n, double u, double a, double b, in RocolaOsF6O o)
        {
            double v = Mod(u, 1) * n; int i = (int)Math.Floor(v) % n; if (!o.funde) { Sp(base0 + i, a, b, o); return; }
            double k = v - Math.Floor(v), A = Ni(o.al, 1); RocolaOsF6O p = o; p.al = A * Math.Min(1, 2 - 2 * k); Sp(base0 + i, a, b, p); p.al = A * Math.Min(1, 2 * k); Sp(base0 + (i + 1) % n, a, b, p);
        }

        // cuanto se ve algo ahi: 1 en el cielo libre y baja a 0 sobre los textos (para lo que flota)
        internal static double Z(double a, double b, double fe = 60)
        {
            double v = 1;
            for (int i = 0; i < nZonas; i++)
            {
                int j = i * 5; double dx = Math.Max(Math.Max(zonas[j] - a, 0), a - zonas[j + 2]), dy = Math.Max(Math.Max(zonas[j + 1] - b, 0), b - zonas[j + 3]), d2 = dx * dx + dy * dy;
                if (d2 < fe * fe) v *= 1 - zonas[j + 4] * (1 - Sv(Math.Sqrt(d2) / fe));
            }
            return v * Sv((y0 - b) / 34);
        }

        // LO QUE CAE por todo el cielo (nieve, petalos, confeti). s: las imagenes; cuadros: si cada una es una vuelta de n cuadros; n: cuantas (en la atraccion);
        // tam: de que alto a que alto; vel: puntos por segundo; mece: vaiven; gira: vueltas por segundo; plano: giro en el plano. Se posa en el piso y se deshace.
        // El recorrido va con el reloj de la calma y se cuenta hasta la raya fija de la pantalla (raya); lo que la de verdad se mueva (y0) solo lo estira
        internal static void Cae(in RocolaOsF6Cae o)
        {
            int n = (int)Round(o.n * cuota); double piso = y0, vel = Or(o.vel, 32), mece = Ni(o.mece, 24), Al = Ni(o.al, 1), gi = Or(o.gira, .25), pos = (o.posa == 0 ? 0 : Or(o.posa, 2.6)) * (DeTajo ? Calma : 1);
            for (int i = 0; i < n; i++)
            {
                double s = o.sem + i * 7.31, a0 = Az(s), a3 = Az(s + 3), ta = Mez(o.tam.Item1, o.tam.Item2, Math.Pow(Az(s + 1), 1.5)), v = vel * (.6 + .8 * Az(s + 2)) * (.7 + .3 * ta / o.tam.Item2);
                double fin = raya - 1 + (modo == atraccion ? 16 * Az(s + 11) : 0), h = fin + 50, rest = pos * v, u = Mod(Az(s + 5) * (h + rest) + tCalma * v, h + rest), b = Math.Min(u, h) - 50, cay = Math.Min(1, (h - u) / 26), tt = t, tv = tViento; bool en = u > h;
                if (en) { if (DeTajo) { tt = t - (u - h) / (v * Calma); tv = tt * viento; } else CuandoIba(tCalma - (u - h) / v, out tt, out tv); }
                if (piso != raya) b = (b + 50) * (h + piso - raya) / h - 50;
                double a = Mod(a3 * (W + 120) + tv * 14 * (.5 + a0) + mece * Math.Sin(tt * (.35 + .4 * Az(s + 4)) + s) + 18 * viento * Racha(a3 * W), W + 120) - 60, A = Z(a, Math.Min(b, piso - 34)) * Al;
                if (en) A *= Lim((h + rest - u) / (rest * .6)); if (A <= .01) continue;
                int c = o.s[i % o.s.Length]; double g = o.plano * (Az(s + 6) - .5) * 2 * tt + s;
                if (o.halo != 0 && !en) Luz(a, b, ta * Or(o.haloR, 1.4), o.halo, A * Or(o.haloF, .3));
                RocolaOsF6O q = new RocolaOsF6O { h = ta, al = A, sy = en ? .42 : Mez(.42, 1, Lim(cay)), giro = o.cuadros != 0 ? (o.plano != 0 ? g : 0) + Math.Sin(tt * .7 + s) * .35 : (o.plano != 0 ? g : .18 * Math.Sin(tt * .9 + s)) };
                if (o.cuadros != 0) Vuelta(c, o.cuadros, tt * gi * (Az(s + 7) > .5 ? 1 : -1) * (.6 + .8 * Az(s + 8)) + Az(s + 9), a, b, q); else Sp(c, a, b, q);
            }
        }
        // LO QUE SUBE despacio (globos, farolitos, corazones, notas)
        internal static void Sube(in RocolaOsF6Sube o)
        {
            int n = (int)Round(o.n * cuota); double h = raya + 160, sem = Or(o.sem, 50), vel = Or(o.vel, 24), mece = Ni(o.mece, 18), fe = Or(o.fe, 60), Al = Ni(o.al, 1), gi = Ni(o.giro, .10);
            for (int i = 0; i < n; i++)
            {
                double s = sem + i * 5.17, ta = Mez(o.tam.Item1, o.tam.Item2, Az(s + 1)), v = vel * (.7 + .6 * Az(s + 2)), a3 = Az(s + 3), lado = o.orillas ? (i % 2 != 0 ? Mez(.80, .99, a3) : Mez(.01, .20, a3)) : a3;
                double a = lado * W + mece * Math.Sin(t * (.4 + .3 * Az(s + 4)) + s), b = y0 + 80 - Mod(Az(s + 5) * h + tCalma * v, h) * (y0 + 160) / h, A = Z(a, b, fe) * Al; if (A <= .01) continue;
                if (o.halo != 0) Luz(a, b, ta * Or(o.haloR, 1), o.halo, A * Or(o.haloF, .3) * (1 + .5 * golpe));
                Sp(o.s[i % o.s.Length], a, b, new RocolaOsF6O { h = ta, al = A, giro = gi * Math.Sin(t * .8 + s) });
            }
        }
        // DESTELLOS DE CUATRO PUNTAS que prenden y apagan (dos brillos finos cruzados y su nucleo)
        internal static void Chispas(in RocolaOsF6Chispas o)
        {
            int n = (int)Round(o.n * cuota); double sem = Or(o.sem, 90), R = Or(o.r, 22), Al = Ni(o.al, 1);
            for (int i = 0; i < n; i++)
            {
                double s = sem + i * 3.77, P = 2.2 + 3 * Az(s), a1 = Az(s + 1), q = Math.Floor(t / P + a1), u = Mod(t / P + a1, 1), a = Az(s + q * 1.7 + 2) * W, b = Az(s + q * 2.3 + 3) * (y0 - 60) + 20, k = Math.Sin(PI * Lim(u * 1.6)); k = k * k * Z(a, b) * Al;
                if (k <= .02) continue; double r = R * (.6 + .7 * Az(s + 4)); uint c = o.c[(int)((i + (long)q) % o.c.Length)];
                Luz(a, b, r * k + 4, c, k, 1.8); Luz(a, b, 1.8, c, k, r * k + 4); Luz(a, b, r * .42, c, k * .7);
            }
        }

        // ---------- LA FILA sobre la raya del horizonte. En la maqueta es una lista de [nombre, x, alto, {opciones, luces:[...]}]; aqui se va poniendo cosa por cosa
        // (Pon, y despues sus luces con Foco) y al final Fila() la pinta y la vacia. alto 0 = «a la medida de la pared». Opciones: lejos (va atras, mas palido y un
        // poco mas arriba), pared (sale en la pared de discos: hasta siete), sombra = 0 (sin sombra), baja (parte de su alto que se hunde).
        internal struct Puesto { internal int n, l0, l1; internal double x, h; internal RocolaOsF6O o; }
        private struct LuzDe { internal double dx, dy, r, f; internal uint c; internal int quien; }
        internal static readonly Puesto[] fila = new Puesto[64]; internal static int nFila;
        private static readonly LuzDe[] luces = new LuzDe[256]; private static int nLuces;
        internal static void Pon(int n, double x, double alto) { Pon(n, x, alto, nada); }
        internal static void Pon(int n, double x, double alto, in RocolaOsF6O o)
        {
            if (nFila >= fila.Length) { Perdidos++; return; }
            ref Puesto p = ref fila[nFila++]; p.n = n; p.x = x; p.h = alto; p.o = o; p.l0 = p.l1 = nLuces;
        }
        // una luz de lo ultimo que se puso: (dx, dy) de 0 a 1 de su cuadro, radio, color, fuerza y como late (fijo, vela, foco)
        internal static void Foco(double dx, double dy, double r, uint c, double fuerza, int quien)
        {
            if (nFila == 0 || nLuces >= luces.Length) { Perdidos++; return; }
            ref LuzDe l = ref luces[nLuces++]; l.dx = dx; l.dy = dy; l.r = r; l.c = c; l.f = fuerza; l.quien = quien; fila[nFila - 1].l1 = nLuces;
        }
        private static readonly double[] enPared = { 14, 222, 430, 638, 846, 1054, 1266 };
        internal static void Fila()
        {
            int N = nFila;
            if (modo == normal)
            {   // en la pared solo siete, angostas y repartidas entre los discos
                int m = 0; for (int i = 0; i < nFila; i++) if (fila[i].o.pared) m++;
                int k = 0; for (int i = 0; i < nFila && k < 7; i++) if (fila[i].o.pared) { if (k != i) fila[k] = fila[i]; fila[k].x = enPared[m == 7 ? k : (int)Round(k * 6.0 / Math.Max(1, m - 1))]; fila[k].h = 0; k++; }
                N = k;
            }
            for (int i = 0; i < N; i++)
            {
                ref Puesto p = ref fila[i]; ref readonly RocolaOsF6Imagen q = ref ima[p.n]; double fw = q.FW, fh = q.FH, h0 = p.h, a = p.x; bool lejos = p.o.lejos, voltea = p.o.voltea; double somb = p.o.sombra;
                double h = h0 != 0 ? h0 * e : Math.Min(40, 27 * fh / fw), w = h * fw / fh, by = y0 + 2 + Or(p.o.baja, 0) * h - ((lejos ? 7 : 0) + pie) * (h0 != 0 ? e : .3), A = Ni(p.o.al, 1) * (lejos ? .80 : 1);
                if (!lejos) Espejo(p.n, a, by - 1, h, new RocolaOsF6O { voltea = voltea, al = A });
                if (somb != 0) Sombra(a, by - 1, w * Or(somb, .95), .75 * A);
                if (double.IsNaN(p.o.h)) p.o.h = h; if (double.IsNaN(p.o.ay)) p.o.ay = 1; p.o.al = A; Sp(p.n, a, by, p.o);
                if (h0 != 0) for (int j = p.l0; j < p.l1; j++) { ref LuzDe l = ref luces[j]; Luz(a + ((voltea ? 1 - l.dx : l.dx) - .5) * w, by - (1 - l.dy) * h, l.r * e, l.c, l.f * Late(l.quien, i * 1.7 + (j - p.l0) * .9)); }
            }
            nFila = nLuces = 0;
        }

        // UN ESTALLIDO desde (a, b): n piezas de la lista s que salen, caen con gravedad y se desvanecen. u: segundos desde que empezo; abre: abanico en grados
        internal static void Estalla(int[] s, double a, double b, double u) { Estalla(s, a, b, u, new RocolaOsF6Estalla()); }
        internal static void Estalla(int[] s, double a, double b, double u, in RocolaOsF6Estalla o)
        {
            double d = Or(o.dur, 1.8); if (u < 0 || u >= d) return;
            int n = (int)Round(Or(o.n, 20) * Math.Min(1, cuota + .2)); double abre = Or(o.abre, 130), V = Or(o.v, 420), G = Ni(o.g, 560), t0 = o.tam.Item2 != 0 ? o.tam.Item1 : 14, t1 = o.tam.Item2 != 0 ? o.tam.Item2 : 26, A = Lim((d - u) / (d * .35));
            for (int i = 0; i < n; i++)
            {
                double q = o.sem + i * 4.13, an = (-90 + (Az(q) - .5) * abre) * PI / 180, v = V * (.35 + .65 * Az(q + 1)), X = a + Math.Cos(an) * v * u * (1 - .18 * u), Y = b + Math.Sin(an) * v * u + .5 * G * u * u, h = Mez(t0, t1, Az(q + 2)); int c = s[i % s.Length];
                if (o.cuadros != 0) Vuelta(c, o.cuadros, u * (1 + Az(q + 3)) + Az(q), X, Y, new RocolaOsF6O { h = h, al = A, giro = u * 4 * (Az(q + 4) - .5) });
                else Sp(c, X, Y, new RocolaOsF6O { h = h, al = A, giro = u * 6 * (Az(q + 4) - .5) + q });
            }
        }
        // UNA OLA DE LUZ que recorre de lado a lado: de 0 a 1, cuanto enciende en k (0 a 1 a lo ancho) si van u segundos
        internal static double Ola(double u, double k, double vel = 1.1, double an = .10) { if (u < 0 || u > 5) return 0; double d = (k - (u * vel - .1)) / an; return Math.Exp(-d * d); }
        internal static double Late(int q, double f = 0)
        {
            if (q == vela) return .80 + .12 * Math.Sin(t * 9 + f * 3) + .08 * Math.Sin(t * 14.3 + f * 5);
            if (q == foco) { double k = .5 + .5 * Math.Sin(t * 2.1 - f * 1.1); return (.42 + .58 * k * k) * (1 + .6 * golpe); }
            return 1 + .25 * golpe;
        }

        // ---------- solo para las pruebas (Pruebas/Fechas60/Apunta.cs)
        static partial void ApuntaImagen(int n, double sx, double sy, double sw, double sh, double m0, double m1, double m2, double m3, double tx, double ty, double L, double U, double w, double h, double al, bool suma, bool crudo);
        static partial void ApuntaLuz(double a, double b, double rx, double ry, uint c, double al);
        static partial void ApuntaSombra(double a, double b, double w, double h, double al);
        static partial void ApuntaHilo(double x0, double y0, double x1, double y1, double gr, uint c, double al);
        static partial void ApuntaRayita(double a, double b, double w, double h, uint c, double al);
        static partial void ApuntaOndea(int n, double a, double b, double w, double s, int N, double am, double fase, bool voltea, double al);
        static partial void ApuntaTira(int n, double a, double b, double w, double h, double ew, double L, double s, bool una, int N, double al);
    }
}
