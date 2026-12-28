// LAS FECHAS NUEVAS: VESTIR LO QUE YA EXISTE (la 60). La nieve sobre la barra de abajo, BUSCAR, AYUDA, las letras, las casillas y el marco de la pared, lo que
// cuelga de las letras, la escarcha de las esquinas... Aqui estan las cuentas comunes; cada pantalla, en RocolaOs.F6VistePared.cs, RocolaOs.F6VisteBarra.cs y
// RocolaOs.F6VisteResto.cs. Son las mismas formulas de RocolaOsF6.Viste (el motor, igual a la maqueta aprobada), pero por partes: en la rocola los textos van
// dentro de la misma imagen que la caja, y para que NINGUN TEXTO QUEDE TAPADO unas partes van antes que esa imagen y otras despues, y con un tope de alto.
//   Todo entra en PUNTOS DE LA PANTALLA (los rectangulos que la rocola ya calculo) y aqui se pasa a los del motor (1280 de ancho). Nada pide memoria.
#if ROCOLA_GPU
using System;

namespace Rocola
{
    internal static class RocolaOsF6Ropa
    {
        // (28-12-2026) el adorno de arriba a la izquierda de una caja no se pinta (0) mientras tenga delante un renglon («Resultados de ...»). Se quita al
        // momento y vuelve poco a poco, tras 0,3 s sin renglon: al escribir va y viene de una letra a otra y el adorno no parpadea
        internal static double EsquinaIzq = 1;
        private static long rotuloVisto = long.MinValue / 2;
        internal static double Rotulo(bool hay, long ms) { if (hay) rotuloVisto = ms; return hay ? 0 : Math.Max(0, Math.Min(1, (ms - rotuloVisto - 300) / 250.0)); }
        internal const int Arriba = 1, Abajo = 2, Esquinas = 4, Suyo = 8, Todo = 15;   // Suyo: lo que cada fecha pinta por su cuenta en esa caja (AlVestir)
        private const double Libre = 1e9;
        private static readonly int[] dos = { 0, 1 }, cuatro = { 0, 1, 2, 3 };

        // LA TIRA QUE NO CABE NI UNA VEZ se corta (Tira, «una») y en la union con su punta queda un escalon: aqui se le baja el alto lo que haga falta para que quepa
        private static double SinCorte(int img, double w, double H)
        {
            double tope = w / (.7 * RocolaOsF6.Largo(img)); return H <= tope ? H : Math.Max(tope, H * .5);
        }

        // hay con que vestir ese tipo de caja en la fecha de hoy
        internal static bool Hay { get { return RocolaOsF6Vista.Va && RocolaOsF6.Fecha != null; } }

        // x, y, w, h, r: la caja y su esquina redonda. alfa: la transparencia con que se esta pintando. sube y cuelga: lo mas que lo de arriba puede salirse por
        // encima y lo de abajo por debajo (en puntos del motor): lo de arriba se achica; en el marco no, se baja. reposo: 0 la barra de siempre, 1 la de «ahora suena»
        internal static void Pon(int tipo, float x, float y, float w, float h, float r, float alfa, int partes = Todo, double sube = Libre, double cuelga = Libre, float reposo = 0f)
        {
            RocolaOsF6Fecha f = RocolaOsF6.Fecha; if (f == null || alfa <= .01f || w < 4f || h < 2f) return;
            double k = RocolaOsF6Vista.K, a = x / k, b = y / k, c = w / k, d = h / k, e = r / k, al = RocolaOsF6.al;
            if (al <= .01) return;
            RocolaOsF6.al = al * (alfa > 1f ? 1f : alfa);
            RocolaOsF6Viste q = f.abajo;
            if ((partes & Abajo) != 0 && q != null && q.en[tipo] != 0 && cuelga > 3)
            {
                double H = q.alto * q.en[tipo], s = RocolaOsF6.Ni(q.sube, .12), m = tipo == RocolaOsF6.barra ? 0 : Math.Min(e, c * .1) * .8;
                if (tipo != RocolaOsF6.barra) H = SinCorte(q.img, c - 2 * m, H);
                if (H * (1 - s) > cuelga) H = cuelga / (1 - s);
                RocolaOsF6.Tira(q.img, a + m, (tipo == RocolaOsF6.barra ? b : b + d) - H * s, c - 2 * m, H, RocolaOsF6.Ni(q.al, 1));
            }
            q = f.arriba;
            if ((partes & Arriba) != 0 && q != null && q.en[tipo] != 0 && (sube > 2 || tipo == RocolaOsF6.marco))
            {
                double H = q.alto * q.en[tipo], s = RocolaOsF6.Ni(q.sube, .7), m = tipo == RocolaOsF6.barra || tipo == RocolaOsF6.casilla || tipo == RocolaOsF6.cubo ? 0 : Math.Min(e, d / 2) * .55;
                if (tipo != RocolaOsF6.barra) H = SinCorte(q.img, c - 2 * m, H);
                else
                {   // en la franja de siempre las letras empiezan 15 puntos abajo de su orilla: lo que entra se queda en 17 (en la maqueta la franja es 5 puntos mas alta)
                    s = RocolaOsF6.Mez(.36, s, reposo); double t = RocolaOsF6.Mez(17, 1000, reposo * reposo); if (H * (1 - s) > t) H = t / (1 - s);
                }
                if (H * s > sube) { if (tipo == RocolaOsF6.marco) { RocolaOsF6.marcoBaja = H * s - sube; s = sube / H; } else H = sube / s; }
                RocolaOsF6.Tira(q.img, a + m, b - H * s, c - 2 * m, H, RocolaOsF6.Ni(q.al, 1));
            }
            q = f.esquina;
            if ((partes & Esquinas) != 0 && q != null && q.en[tipo] != 0)
            {
                bool barra = tipo == RocolaOsF6.barra; double T = q.tam * q.en[tipo], X = barra ? 0 : a, W = barra ? RocolaOsF6.W : c, z = barra ? 0 : e * .2;   // z: hacia adentro, para que no asome por fuera de la esquina redonda
                double baja = tipo == RocolaOsF6.lista && sube < Libre ? Math.Max(0, T * RocolaOsF6.Ni(q.ay, 0) - z - sube) : 0;      // con varias paginas, el ramo no tapa la flecha de «ANTERIOR»
                int[] cu = q.cuales ?? (barra ? dos : cuatro); RocolaOsF6O o = new RocolaOsF6O { h = T, ax = q.ax, ay = q.ay, al = RocolaOsF6.Ni(q.al, 1) };
                double al0 = o.al;
                for (int j = 0; j < cu.Length; j++) { bool de = cu[j] % 2 == 1, ab = cu[j] > 1; o.voltea = de; o.sy = ab ? -1 : 1; o.al = cu[j] == 0 ? al0 * EsquinaIzq : al0; if (o.al > 0) RocolaOsF6.Sp(q.img, X + (de ? W - z : z), b + (ab ? d - z : z + baja), o); }
            }
            if ((partes & Suyo) != 0)
            {   // Año Nuevo, Reyes, la Candelaria, la Guadalupana y las Posadas pintan ellas mismas la orilla de casi todo: con el mismo tope que las demas
                bool barra = tipo == RocolaOsF6.barra, marco = tipo == RocolaOsF6.marco;
                if (sube < Libre && (barra || marco || tipo == RocolaOsF6.tarjeta || tipo == RocolaOsF6.pastilla || tipo == RocolaOsF6.boton)) RocolaOsF6.PonTope(b - sube, b, marco || barra, barra ? 17 : Libre);
                f.AlVestir(tipo, a, b, c, d, e); RocolaOsF6.QuitaTope();
            }
            RocolaOsF6.al = al;
        }
    }

    // LOS PINTORES: lo que va en una capa que la rocola ya tiene (sin gancho nuevo)
    internal sealed class RocolaOsF6PintorRopa : RocolaOsCieloPintor
    {
        private readonly int cual;
        private RocolaOsF6PintorRopa(int cual, string quien, int orden) { this.cual = cual; Quien = quien; Orden = orden; }
        internal override void Pinta(GpuPanel p, int capa)
        {
            if (!RocolaOsF6Ropa.Hay) return;
            if (cual == 0) p.RocolaOsF6Pared(); else if (cual == 1) p.RocolaOsF6Paneles(); else if (cual == 2) p.RocolaOsF6Atraccion(); else if (cual == 3) p.RocolaOsF6Detras(); else p.RocolaOsF6Delante();
        }
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaInterfaz, new RocolaOsF6PintorRopa(0, "fechas nuevas: la pared", 100));
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaInterfaz, new RocolaOsF6PintorRopa(1, "fechas nuevas: el buscador", RocolaOsCieloOrden.Vidrio + 98));
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.Escaparate, new RocolaOsF6PintorRopa(2, "fechas nuevas: el escaparate", 100));
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDelEstado, new RocolaOsF6PintorRopa(3, "fechas nuevas: detras de ahora suena", RocolaOsCieloOrden.Vidrio + 98));
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaFicha, new RocolaOsF6PintorRopa(4, "fechas nuevas: delante", -10));
        }
    }
}
#endif
