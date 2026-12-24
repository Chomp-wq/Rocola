// Las parejas en C# de todo1.js, todo2.js y todo3.js: comprueban el motor entero, no van en la rocola.
using System;
using D = Rocola.RocolaOsF6;
using O = Rocola.RocolaOsF6O;
using I = Rocola.F6Fecha_navidad.I;

namespace Rocola
{
    internal sealed class F6Fecha_todo1 : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "todo1"; } }
        internal F6Fecha_todo1()
        {
            nombre = "Todo"; pie = 27;   // el get de hasta afuera se queda con lo que valia al cargar (atraccion); los de adentro si cambian
            arriba = new RocolaOsF6Viste { img = I.nievecap, alto = 27, al = .8, en = En(barra: 1.15, buscar: .95, panel: .8, lista: 1, boton: .62, tarjeta: .6, pastilla: .42, lente: .7, marco: .75, casilla: .5, cubo: 1.25, letras: .5) };
            abajo = new RocolaOsF6Viste { img = I.carambanos, alto = 30, al = .7, en = En(barra: .6, buscar: .75, letras: .55, boton: .5, lista: .8, panel: .7, cubo: 1.1, casilla: .4, pastilla: .3) };
            esquina = new RocolaOsF6Viste { img = I.escarcha, tam = 84, ax = .1, ay = .2, cuales = new[] { 1, 2 }, en = En(barra: 1, lista: .8, panel: .62, buscar: .7, cubo: 1, casilla: .3) };
            gorro = new RocolaOsF6Gorro { img = I.gorro, alto = 1.3, dx = .3, giro = .4 }; onda = new uint[] { 0xff4a55, 0xffffff, 0x123456 };
            cabeza = new RocolaOsF6Cabeza { img = I.estrella, alto = 26, dy = 4, giro = .3, rueda = true, luz = C(1, 220, 150) };
        }
        internal override void Ajusta() { arriba.en[D.casilla] = D.modo == D.normal ? .5 : .1; }
        internal override void AlVestir(int t, double a, double b, double w, double h, double r)
        {
            D.Luz(a + w / 2, b, 20 + r, C(10, 200, 30), .5); D.Sp(I.mono, a + w, b + h, new() { h = 18, al = .7 }); if (t == D.boton || t == D.cubo) D.Tira(I.nieve, a, b + h / 2, w, 9, .5); if (t == D.lente) D.Tira(I.nievecap, a, b, w * .1, 20);
        }
        private static readonly int[] CUELGAN = { I.estrella, I.esferaoro, I.campanas };
        private static readonly O[] COMO = { new() { h = 50 }, new() { h = 44, hilo = 0, gira = 0 }, new() { w = 30, gr = 3, vel = 4, amp = .3 }, new() { esc = .4, ay = .5, ax = .2, fase = 2, giro = .4, al = .6 }, new() { h = 40, hilo = 0xffffff, gira = -2, voltea = true, sx = .5 } };
        internal override void Arriba()
        {
            D.Ondea(I.rama, -20, -30, 700); D.Ondea(I.rama, 600, -20, 700, new() { amp = 9, fase = 1.5, voltea = true, al = .5, n = 5 }); D.Luz(300, 60 + D.OlaY(.3), 12, C(9, 9, 9)); D.Luz(700, 60 + D.OlaY(.4, new() { amp = 9, fase = 1.5 }), 12, C(9, 9, 200), .4, 3);
            for (int i = 0; i < 12; i++) { var p = D.Cuelga(CUELGAN[i % 3], 40 + i * 109.3, -3, i % 4 * 22, COMO[i % 5]); D.Sp(I.mono, p.x, p.y, new() { h = 14, giro = p.g }); }
            D.al *= .5; D.Cuelga(I.estrella, 222, 0, 60, new() { h = 60 }); D.Suelo(I.nieve);
        }
        private static readonly int[] COPO = { I.copo0 }, COPOS = { I.copo0, I.copo0 }, TRES = { I.estrella, I.baston, I.esferaroja }, ROJO = { I.regalorojo }, S1 = { I.esferaoro, I.copo3 }, S2 = { I.mono }, S3 = { I.mono, I.baston }, S4 = { I.estrella, I.mono };
        private static readonly uint[] C1 = { C(1, 1, 1), C(2, 2, 2), C(3, 3, 3) }, C2 = { C(200, 100, 50) };
        internal override void Vuela()
        {
            D.Cae(new() { s = COPO, cuadros = 8, n = 9, tam = (13, 36), posa = 0, plano = 1.5, al = .8 }); D.Cae(new() { s = TRES, n = 14, tam = (10, 40), vel = 70, mece = 0, plano = .7, sem = 40, halo = C(255, 1, 2), posa = 4 });
            D.Cae(new() { s = COPOS, cuadros = 4, n = 7.5, tam = (20, 20), halo = C(3, 4, 5), haloR = 2, haloF = .9, gira = 0, mece = 60 }); D.Cae(new() { s = ROJO, n = 5, tam = (9, 12) });
            D.Sube(new() { s = S1, n = 9, tam = (10, 40) }); D.Sube(new() { s = S2, n = 6, tam = (30, 34), vel = 80, sem = 7, mece = 0, giro = 0, orillas = true, halo = C(7, 8, 9), al = .6, fe = 200 }); D.Sube(new() { s = S3, n = 3, tam = (12, 34), giro = .5, halo = C(7, 8, 200), haloR = 3, haloF = .8 });
            D.Chispas(new() { n = 9, c = C1, sem = 5, al = .8 }); D.Chispas(new() { n = 3, c = C2, r = 60 });
        }
        internal override void Abajo()
        {
            D.Pon(I.arbolnevado, 150, 104, new() { lejos = true, al = .7 }); D.Pon(I.arbol, 62, 176, new() { pared = true }); D.Foco(.5, .06, 34, C(255, 206, 90), .6, D.fijo); D.Foco(.1, .9, 14, C(5, 206, 90), .9, D.vela); D.Foco(.2, .8, 20, C(5, 6, 90), .9, D.foco);
            D.Pon(I.reno, 262, 0, new() { pared = true, sombra = .5, giro = .1 }); D.Pon(I.cascanueces, 402, 116, new() { pared = true, sombra = 0, voltea = true, baja = .2, sx = .7 }); D.Foco(.2, .3, 30, C(255, 0, 0), 1, D.foco); D.Pon(I.casa, 700, 90, new() { pared = true, al = .5, sy = .8 });
            D.Pon(I.muneco, 800, 126, new() { pared = true, voltea = true }); D.Pon(I.baston, 900, 40, new() { pared = true }); D.Pon(I.regalooro, 940, 30, new() { pared = true, lejos = true }); D.Pon(I.regalorojo, 1000, 60, new() { pared = true }); D.Pon(I.regaloverde, 1100, 60, new() { pared = true }); D.Foco(.5, .5, 9, C(0, 0, 1), 1, D.vela); D.Pon(I.reno, 1200, 100); D.Fila();
            D.Pon(I.baston, 500, 50, new() { pared = true }); D.Pon(I.muneco, 540, 50, new() { pared = true }); D.Pon(I.casa, 600, 50, new() { pared = true }); D.Pon(I.casa, 650, 50); D.Fila(); D.Suelo(I.nieve, new() { n = 3, sobra = 0, alto = .6, baja = 9, al = .5 }); D.Suelo(I.nieve);
            double u = D.Hace(D.moneda); D.Estalla(COPO, 640, 400, u, new() { cuadros = 8, n = 9, dur = 2.5, abre = 60, g = 0, tam = (5, 50), sem = D.Veces(D.moneda) }); D.Estalla(S4, 300, 700, D.Hace(D.cambia)); D.Luz(100, 100, 40 * D.Ola(u, .5, .6, .3) + 3, C(4, 4, 4), .5); double q = D.En(D.elige, 3); if (q >= 0) D.Sp(I.casa, 640, 300, new() { h = 200 * q, al = 1 - q });
        }
        internal override void Delante()
        {
            D.Vuelta(I.copo0, 8, -D.t * .3, 900, 200, new() { h = 60, funde = true, al = .9 }); D.Vuelta(I.copo0, 8, D.t * .7, 1000, 200, new() { h = 40, giro = 1 }); D.Vuelta(I.copo0, 8, D.t * .1, 1060, 200, new() { funde = true }); D.Sp(I.casa, 1200, 300, new() { sx = .4, sy = -.6, giro = D.t * .5, h = 90, suma = true }); D.Sp(I.casa, 1200, 500, new() { sx = 0, h = 90 }); D.Sp(I.casa, 1200, 500, new() { w = 60, voltea = true, giro = -1 }); D.Sp(I.casa, -20, 1030, new() { h = 90, al = 3 }); D.Sp(I.casa, 2000, 30, new() { h = 90 }); D.Sp(I.casa, 100, 30, new() { h = .3 });
            D.Sombra(400, 400, 90); D.Sombra(500, 400, 90, .02); D.Espejo(I.casa, 300, 300, 80); D.Espejo(I.casa, 420, 300, 80, new() { voltea = true, al = .5 }); if (D.cu != null) D.Luz(D.cu[0], D.cu[1], 30 + 20 * D.b[2], C(8, 8, 8), D.b[0] + D.b[9] * 9); if (D.portada != null) D.Luz(D.portada[0], D.portada[1], D.portada[2] / 4, C(9, 9, 9), D.portada[3] != 0 ? 1 : .3); D.Tira(I.carambanos, 300, 600, 300, 20); D.Tira(I.carambanos, 300, 640, 3, 20); D.Tira(I.nievecap, 300, 680, 1200, 12, .4); D.Luz(50, D.hora * 20, D.suena ? 20 : 10, C(6, 6, 6), .5 + .1 * D.viento); D.Sp(I.mono, 60, 900, new() { h = 40, al = D.Z(700, 300, 90) }); D.Sp(I.mono, 1000 * D.Mod(-D.t, 3) / 3, D.Lim(D.t, 3, 9), new() { h = 40 });
        }
        internal override void Elegido(double a, double b, double m) { D.Sp(I.mono, a, b, new() { h = 62 - Math.Min(20, m) }); D.Luz(a, b, 30, C(5, 5, 5), D.Late(D.foco, 2)); D.Luz(a, b + 9, 30, C(5, 5, 5), D.Late(D.vela) * D.Late(D.fijo)); }
    }
    internal sealed class F6Fecha_todo2 : RocolaOsF6Fecha
    {
        internal override string Clave { get { return "todo2"; } }
        internal F6Fecha_todo2() { arriba = new RocolaOsF6Viste { img = I.nievecap, alto = 20, sube = 0, en = En(lista: 1) }; esquina = new RocolaOsF6Viste { img = I.escarcha, tam = 50, en = En(barra: 1, marco: 1) }; gorro = new RocolaOsF6Gorro { img = I.gorro }; cabeza = new RocolaOsF6Cabeza { img = I.trineo }; }
        internal override void Abajo() { D.Suelo(I.nieve, new() { n = 3, sobra = 0, alto = .6, baja = 9, al = .5 }); D.Suelo(I.nieve); D.Pon(I.casa, 300, 90, new() { pared = true }); D.Fila(); }
    }
    internal sealed class F6Fecha_todo3 : RocolaOsF6Fecha { internal override string Clave { get { return "todo3"; } } internal F6Fecha_todo3() { pie = 3; onda = new uint[] { 0x0000ff }; } }
}
