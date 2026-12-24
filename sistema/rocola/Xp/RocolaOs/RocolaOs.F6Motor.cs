// LAS FECHAS NUEVAS: EL MOTOR. Es deco.js, el pintor de la maqueta que el dueno aprobo el 24-12-2026, pasado a C# funcion por funcion y con los mismos nombres
// (Pruebas/Fechas60/maqueta/deco.js). SOLO CUENTAS: no toca OpenGL ni la rocola. Cada cuadro recibe el estado (pantalla, hora, luz, musica, calma, lista, portada
// elegida) y llena un arreglo de vertices que se reusa (RocolaOs.F6MotorMalla.cs); quien pinta manda ese arreglo a la tarjeta con UNA hoja y UNA mezcla:
//   alfa premultiplicado, (ONE, ONE_MINUS_SRC_ALPHA); lo que suma luz lleva en 0 el alfa de su vertice. La tinta de la hora va en el color del vertice.
// Todo en puntos de cuentas: siempre 1280 de ancho, y el alto el que toque (1024 en el bar, 960 a 1024x768). Se usa SOLO desde el hilo de la pantalla. Cero
// memoria por cuadro. Que es igual a la maqueta se comprueba dibujo por dibujo con Pruebas/Fechas60 (LEEME.md).
//
// En orden, por cuadro: Cuadro(t, estado) · Pasa(suceso), si paso algo (DESPUES de Cuadro: se apunta a esa hora) · Tras() (detras de todo: lo que flota y la
// fila del piso) · Arriba() (la guirnalda) · Viste/Cubo/Gorro/Avance con cada cosa de la rocola segun se pinta · Delante(). Entre una y otra, nI dice hasta
// donde van los indices: cada tramo es un solo dibujo.
//
// EN LA ROCOLA NADA BRINCA (la maqueta cambia de pantalla de tajo, y su calma y su viento no se mueven): Tras y Arriba pintan mientras se cambia de pantalla
// las dos, una yendose y otra entrando; y lo que cae y sube usa relojes que se van sumando. Con DeTajo (solo las pruebas) es como la maqueta.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    // lo que la rocola le dice al motor en cada cuadro
    internal struct RocolaOsF6Estado
    {
        internal int modo;                       // RocolaOsF6.atraccion, extendido, normal, disco, buscador, ayuda
        internal double hora, y0, ca, viento, golpe;   // la hora (0 a 24), la raya del horizonte (la de este cuadro, tambien mientras se mueve), la calma (1 = suelto), el viento (0 = nada) y el golpe del bajo (0 a 1)
        internal bool suena, quieta, lista;      // hay cancion; la portada del escaparate esta quieta; se ve «Lo mas pedido»
        internal bool hayElegida; internal double elegidaX, elegidaY, elegidaL;   // el centro y el lado del disco elegido en la pared
        internal double ambR, ambG, ambB, noche, ta, ll, dia;   // la luz del cielo: color de la sombra, cuanta noche, que tan NUBLADO (Luz.Tapado; no es el atardecer), cuanta lluvia y cuanto dia (Luz.Dia)
        // LO DE LA ROCOLA DE VERDAD. En 0 (sin poner) vale lo de la maqueta
        internal double alto, k;                 // el alto de la pantalla en puntos de cuentas (0 = 1024) y cuantos pixeles mide un punto (0 = 1; solo para escoger malla o rectangulo)
        internal double rayaPared, rayaSuena;    // donde queda la raya cuando ya no se mueve: en la pared (y la atraccion) y en «ahora suena». Las dos, siempre (0 = la y0 de la primera vez que se vio)
        internal double reposo;                  // cuanto lleva abierto «ahora suena» (0 a 1): con modo normal o extendido, de ahi sale la mezcla. 0 con extendido = no se dijo: tarda Cambio segundos
        internal bool hayPortada; internal double portadaX, portadaY, portadaL;   // el centro y el lado de la portada de la atraccion o de «ahora suena» (las de la pared van en elegida...)
        internal double[] zonas; internal int nZonas;   // donde hay textos: de cinco en cinco, izquierda, arriba, derecha, abajo y cuanto se apaga ahi lo que flota (0 a 1). El arreglo se copia: se puede reusar. null = las de la maqueta (con el alto de esta pantalla)
    }

    internal static partial class RocolaOsF6
    {
        internal const double W = 1280, PI = Math.PI;
        internal static double H = 1024;                               // el alto de la pantalla en puntos de cuentas
        // las pantallas
        internal const int atraccion = 0, extendido = 1, normal = 2, disco = 3, buscador = 4, ayuda = 5;
        // LO QUE PASA EN LA ROCOLA: echaron una moneda, pidieron una cancion, empieza la siguiente, movieron la eleccion
        internal const int moneda = 0, elige = 1, cambia = 2, mueve = 3;
        // LO QUE SE VISTE: la barra de abajo (y el tablero de «ahora suena»), las letras, BUSCAR y AYUDA, donde se escribe, el teclado y los resultados, las
        // canciones del disco, lo que sigue, «En cola» y «Creditos», lo elegido, el marco del disco elegido, la portada del escaparate y cada portada de la pared
        internal const int barra = 0, letras = 1, boton = 2, buscar = 3, panel = 4, lista = 5, tarjeta = 6, pastilla = 7, lente = 8, marco = 9, cubo = 10, casilla = 11, TIPOS = 12;
        // como late una luz: fija, vela (tiembla) o foco (prende en ola y late con la musica)
        internal const int fijo = 0, vela = 1, foco = 2;

        // ---------- el estado, con los nombres de la maqueta
        internal static double t, hora = 12, dia, ca = 1, viento, golpe, y0 = 912, e = 1, al = 1, pie, lis, qui, cuota = 1;
        internal static int modo; internal static bool suena, sinF;
        internal static readonly double[] b = new double[16];          // las 8 bandas de la musica (lo que pasa de 8 vale 0)
        internal static double[] portada;                              // [centro x, centro y, lado, quieta] o null
        internal static double[] cu;                                   // la caja del cubo del escaparate [x, y, ancho, alto], o null si todavia no sale
        private static readonly double[] cu0 = new double[4];
        private static double[] zonas = new double[ZONAS * 5]; private static int nZonas;
        private static double lt, desde = -1;
        private static double tr = 1, tg = 1, tb = 1;                  // la tinta de la hora
        internal static double TinteR { get { return tr; } } internal static double TinteG { get { return tg; } } internal static double TinteB { get { return tb; } }
        internal static RocolaOsF6Fecha Fecha; internal static RocolaOsF6Hoja Hoja;
        private static RocolaOsF6Imagen[] ima = Array.Empty<RocolaOsF6Imagen>();

        // ---------- las cuentas chicas
        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Lim(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Lim(double v, double a, double b) { return v < a ? a : (v > b ? b : v); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] internal static double Mez(double a, double b, double k) { return a + (b - a) * k; }
        internal static double Sv(double v) { v = Lim(v); return v * v * (3 - 2 * v); }
        // el azar de siempre: el mismo numero da siempre lo mismo (de 0 a 1). Con double: con float sale otro
        internal static double Az(double n) { double s = Math.Sin(n * 127.1 + 311.7) * 43758.5453; return s - Math.Floor(s); }
        internal static double Mod(double v, double m) { return ((v % m) + m) % m; }
        internal static double Round(double v) { return Math.Floor(v + .5); }      // el Math.round de la maqueta (el de C# redondea los medios al par)
        // EL HUECO DE BUSCAR Y AYUDA, entre la palabra y el boton rojo (lo da quien viste: en la rocola la palabra es mas larga que en la maqueta y lo que va ahi la
        // tapaba). huecoX: su centro, desde la orilla derecha del boton; huecoW: cuanto mide. En 0, lo de la maqueta
        internal static double huecoX, huecoW;
        internal static double Hueco(double maqueta) { return huecoW > 0 ? huecoX : maqueta; }
        internal static double Cabe(double ancho) { return huecoW <= 0 ? 1 : huecoW < 20 ? 0 : Math.Min(1, (huecoW - 3) / ancho); }   // (0: no cabe, no va)
        // en el buscador de la rocola el renglon de «Mover, Poner, Borrar» queda pegado a la barra: 0 lejos, 1 pegado (entra y sale poco a poco; en la maqueta, 0)
        internal static double pegado;
        // la tarjeta de lo que sigue («en ~8 min») esta puesta en medio de la barra y tapa lo que salga ahi: la moneda se festeja en «Creditos» (en la maqueta, nunca)
        internal static bool ocupada;
        internal static double Or(double v, double d) { return v == 0 || double.IsNaN(v) ? d : v; }     // v || d
        internal static double Ni(double v, double d) { return double.IsNaN(v) ? d : v; }               // v ?? d

        // ---------- LO QUE CAMBIA DE FUERZA NO BRINCA (suave) Y EL VAIVEN LLEVA SU PROPIA CUENTA (fase). La maqueta los guarda en un diccionario de texto
        // (pantalla + que es + cual); aqui es una tabla fija con la misma llave. Lo que lleva mas de medio segundo sin usarse vuelve a empezar, igual que si no
        // estuviera: por eso se puede sacar de la tabla cuando se llena.
        private const int CUPO = 1024;
        private static double[] suV = new double[CUPO], suT = new double[CUPO], suK = new double[CUPO], suV2 = new double[CUPO], suT2 = new double[CUPO], suK2 = new double[CUPO];
        private static int[] suQ = new int[CUPO], suQ2 = new int[CUPO]; private static int suN;
        private static int Lugar(double[] ks, int[] qs, int q, double k, out bool nuevo)
        {
            long x = BitConverter.DoubleToInt64Bits(k) * unchecked((long)0x9E3779B97F4A7C15) + q * 0x5851F42D4C957F2D;
            int i = (int)((ulong)x >> 54);
            while (true)
            {
                if (qs[i] == 0) { nuevo = true; return i; }
                if (qs[i] == q && ks[i] == k) { nuevo = false; return i; }
                i = (i + 1) & (CUPO - 1);
            }
        }
        private static int Guardado(int que, double k, out bool nuevo)
        {
            k += 0.0;    // -0 es 0
            int q = 1 + modo * 4 + que, i = Lugar(suK, suQ, q, k, out nuevo);
            if (!nuevo) return i;
            if (suN >= CUPO * 3 / 4)
            {
                Array.Clear(suQ2); suN = 0;
                for (int j = 0; j < CUPO; j++) if (suQ[j] != 0 && t - suT[j] >= 0 && t - suT[j] <= .5 && suN < CUPO / 2) { bool _n; int m = Lugar(suK2, suQ2, suQ[j], suK[j], out _n); suQ2[m] = suQ[j]; suK2[m] = suK[j]; suV2[m] = suV[j]; suT2[m] = suT[j]; suN++; }
                (suQ, suQ2) = (suQ2, suQ); (suK, suK2) = (suK2, suK); (suV, suV2) = (suV2, suV); (suT, suT2) = (suT2, suT);
                i = Lugar(suK, suQ, q, k, out nuevo);
            }
            suQ[i] = q; suK[i] = k; suN++;
            return i;
        }
        private static double Suave(int que, double k, double v)
        {
            bool nuevo; int i = Guardado(que, k, out nuevo);
            if (nuevo) { suV[i] = v; suT[i] = t; return v; }
            double d = t - suT[i];
            if (d != 0) { suV[i] = d < 0 || d > .5 ? v : suV[i] + (v - suV[i]) * (1 - Math.Exp(-d / (v > suV[i] ? .11 : .05))); suT[i] = t; }
            return suV[i];
        }
        private static double Fase(double k, double vel)
        {
            bool nuevo; int i = Guardado(2, k, out nuevo);
            if (nuevo) { suV[i] = t * vel; suT[i] = t; return suV[i]; }
            double d = t - suT[i];
            if (d != 0) { suV[i] = d < 0 || d > .5 ? t * vel : suV[i] + d * vel; suT[i] = t; }
            return suV[i];
        }
        // UN RELOJ QUE PUEDE CAMBIAR DE VELOCIDAD SIN BRINCAR: donde la maqueta dice D.t*(algo que cambia: el viento, si hay musica, una banda), aqui es Reloj(cual, algo).
        // «cual» es un numero propio de esa cosa (0, 1, 2... dentro de su fecha). Con la velocidad fija da t * vel
        internal static double Reloj(int cual, double vel)
        {
            if (DeTajo || RelojDeTajo) return t * vel;
            bool nuevo; int i = Guardado(3, cual, out nuevo); double d = t - suT[i];
            if (nuevo || d < 0 || d > 5) suV[i] = t * vel; else suV[i] += d * vel;
            suT[i] = t; return suV[i];
        }
        private static double AmpO(in RocolaOsF6O o) { return Suave(0, Or(o.fase, 0), Ni(o.amp, 2.2)) * (.35 + .65 * ca) * (1 + viento * .5); }

        // ---------- LOS SUCESOS
        private static readonly int[] evN = new int[4]; private static readonly double[] evT = new double[4];
        // con «Lo mas pedido» no cuelga nada entre estas dos x. Lo de fabrica es lo de la maqueta; en la rocola la lista es mas ancha (lo pone RocolaOsF6Vista)
        internal static double lisDe = 290, lisA = 990, lisAlza, marcoBaja;   // (marcoBaja: lo que se bajo la orilla del disco elegido por el titulo del de arriba o por las letras: su adorno baja con ella)  (lisAlza: lo que sube el adorno de en medio para no pegarse al titulo de la lista; en la maqueta 0)
        internal static void Pasa(int q) { if (q == elige && lis > .5) return; evN[q]++; evT[q] = t; }
        internal static void Olvida() { Array.Clear(evN); }
        internal static double Hace(int q) { return evN[q] > 0 ? t - evT[q] : 999; }    // segundos desde la ultima vez (999 si nunca)
        internal static int Veces(int q) { return evN[q]; }                             // cuantas van
        internal static double En(int q, double d) { double h = Hace(q); return h >= 0 && h < d ? h / d : -1; }   // de 0 a 1 mientras dura; -1 si ya acabo

        // ---------- PONER UNA FECHA. La hoja se lee antes (RocolaOsF6Hoja.Lee, fuera del hilo de la pantalla); esto es solo cambiar los apuntadores
        internal static void PonFecha(RocolaOsF6Fecha f, RocolaOsF6Hoja h)
        {
            Fecha = f; Hoja = h; ima = h == null ? Array.Empty<RocolaOsF6Imagen>() : h.Imagenes; desde = -1; tr = tg = tb = 1; Array.Clear(suQ); suN = 0;
            PreparaHoja(); Limpia();
        }
        internal static bool Listo { get { return Fecha != null && Hoja != null; } }
        internal static RocolaOsF6Punto[] Puntos(int n) { return Hoja.Puntos[n]; }

        // la tinta de la hora: el color de la sombra del cielo, muy rebajado, para que la hoja se vea de esa hora (en pasos de 1/40, como la maqueta)
        private static double Canal(double v, double m, double ka, double n, double z) { double w = Mez(v / m, 1, .74); w *= ka; w *= Mez(1, .94, n) * z; return Round(Round(Lim(w) * 40) / 40 * 255) / 255; }
        private static void Tine(in RocolaOsF6Estado o)
        {
            double m = Math.Max(Math.Max(o.ambR, o.ambG), Math.Max(o.ambB, .01)), z = Mez(1, .92, o.ll);
            tr = Canal(o.ambR, m, 1, o.noche, z); tg = Canal(o.ambG, m, Mez(1, .90, o.ta), o.noche, z); tb = Canal(o.ambB, m, Mez(1, .80, o.ta), o.noche, z);
        }

        // ---------- ANTES DE CADA CUADRO
        internal static void Cuadro(double ahora, in RocolaOsF6Estado o, ReadOnlySpan<double> bandas)
        {
            Limpia(); Ga = luzK = 1; t = ahora; modo = o.modo; hora = o.hora; dia = o.dia; y0 = o.y0; ca = o.ca; viento = o.viento; golpe = o.golpe; suena = o.suena; H = o.alto > 0 ? o.alto : 1024; costoV = o.k > 0 ? COSTO_V / (o.k * o.k) : COSTO_V;
            for (int i = 0; i < 8; i++) b[i] = i < bandas.Length ? bandas[i] : 0;
            if (Fecha == null) return;
            Tine(o); bool empieza = desde < 0 || t < desde; if (empieza) desde = t;
            double pasado = Math.Max(0, t - (lt == 0 ? t : lt));
            lis = Lim(lis + (o.lista ? 1 : -1) * pasado / .5); qui = Lim(qui + (o.quieta ? .55 : -3) * pasado); lt = t;
            musica = empieza || DeTajo || RelojDeTajo ? (suena ? 1 : 0) : Lim(musica + (suena ? 1 : -1) * pasado / .5);
            al = Sv((t - desde) / .9); Relojes(pasado, empieza); Cambia(o, pasado, empieza);
            // la portada y los textos de esta pantalla (se guardan por pantalla: la que se va conserva los suyos)
            double[] p = portadaDe[modo]; hayPortadaDe[modo] = true;
            if (modo > extendido) { p[0] = o.elegidaX; p[1] = o.elegidaY; p[2] = o.elegidaL; p[3] = 0; hayPortadaDe[modo] = o.hayElegida; }
            else
            {
                if (o.hayPortada) { p[0] = o.portadaX; p[1] = o.portadaY; p[2] = o.portadaL; } else DeFabrica(modo, p);
                p[3] = modo == atraccion && o.quieta ? 1 : 0;
            }
            if (o.zonas != null) { nZonas = Math.Min(Math.Min(o.nZonas, ZONAS), o.zonas.Length / 5); Array.Copy(o.zonas, zonasDe[modo], nZonas * 5); nZonasDe[modo] = nZonas; }
            else ZonasDeFabrica(modo, DeTajo ? (o.lista ? 1 : 0) : lis);     // la lista entra en medio segundo; la maqueta cambiaba sus zonas de tajo
            EnPantalla(modo);
        }
        // LO DE LA MAQUETA: la portada de la atraccion y de «ahora suena», y donde hay textos (lo que flota se apaga ahi)
        private static void DeFabrica(int m, double[] p) { double j = H / 1024; if (m == extendido) { p[0] = 149; p[1] = 890 * j; p[2] = 218 * j; } else { p[0] = 332; p[1] = 470 * j; p[2] = 424 * j; } }
        private static void ZonasDeFabrica(int m, double lista)
        {
            zonas = zonasDe[m]; nZonas = 0;
            if (m == extendido) Zona(205, 84, 1275, 548, .88);
            else if (m == atraccion) { if (lista > 0) Zona(60, 120, 1000, 880, lista); if (lista < 1) { Zona(612, 330, 1262, 724, 1 - lista); Zona(96, 236, 568, 752, .6 * (1 - lista)); } }
            else { Zona(0, 0, W, 138, 1); Zona(0, 812, W, 940, .7); }
            nZonasDe[m] = nZonas;
        }
        private const int ZONAS = 12;
        private static void Zona(double a, double b, double c, double d, double k) { int i = nZonas++ * 5; double j = H / 1024; zonas[i] = a; zonas[i + 1] = b * j; zonas[i + 2] = c; zonas[i + 3] = d * j; zonas[i + 4] = k; }

        // ---------- LOS RELOJES QUE SE SUMAN: lo que cae y lo que sube va a la velocidad de la calma, y el viento lo empuja. Si se multiplicaran por el reloj (como en la
        // maqueta, donde no cambian) todo saltaria de lugar cada vez que alguien toca un boton
        internal static double tCalma, tViento;
        internal static double musica;                 // 0 sin cancion y 1 con cancion, y tarda medio segundo en pasar: para un LUGAR que en la maqueta cambia de tajo con D.suena
        internal static bool DeTajo;                   // SOLO PRUEBAS: como la maqueta, sin mezclar pantallas y con reloj por velocidad
        internal static bool RelojDeTajo;              // SOLO PRUEBAS: nada mas Reloj como la maqueta (con «suave» la musica entra y sale, y una velocidad que cambia no puede dar lo mismo)
        private const int HN = 128; private static readonly double[] hT = new double[HN], hC = new double[HN], hV = new double[HN]; private static int hN, hI; private static double cIni, vIni;   // los relojes de los ultimos 12 segundos, cada decima, y con que calma y que viento empezaron
        private static double Calma { get { return .45 + .55 * ca; } }
        private static void Relojes(double pasado, bool empieza)
        {
            if (empieza || DeTajo) { cIni = Calma; vIni = viento; tCalma = t * cIni; tViento = t * vIni; hN = 0; } else { tCalma += pasado * Calma; tViento += pasado * viento; }
            if (hN > 0 && t - hT[hI] < .1) return;
            hI = (hI + 1) % HN; if (hN < HN) hN++; hT[hI] = t; hC[hI] = tCalma; hV[hI] = tViento;
        }
        // a que hora (y con que viento) iba el reloj de la calma en c: para saber cuando se poso cada copo
        private static void CuandoIba(double c, out double tt, out double tv)
        {
            double t1 = t, c1 = tCalma, v1 = tViento;
            for (int i = 0, j = hI; i < hN; i++, j = (j + HN - 1) % HN)
            {
                if (hC[j] <= c) { double f = c1 > hC[j] ? (c - hC[j]) / (c1 - hC[j]) : 1; tt = hT[j] + (t1 - hT[j]) * f; tv = hV[j] + (v1 - hV[j]) * f; return; }
                t1 = hT[j]; c1 = hC[j]; v1 = hV[j];
            }
            double d = (c1 - c) / cIni; tt = t1 - d; tv = v1 - d * vIni;
        }

        // ---------- DE UNA PANTALLA A OTRA. Al abrir y cerrar «ahora suena» manda lo que lleva abierto (reposo); a la atraccion, de regreso, al disco y al buscador, Cambio
        // segundos. Mientras tanto Tras y Arriba pintan las dos: la que se va y la que entra
        internal const double Cambio = .35;
        private static int destino, antes; private static double avance = 1, luzK = 1;
        private static readonly double[] rayaDe = new double[6]; private static double raya = 912;   // de cada pantalla, la raya con que se cuenta el recorrido de lo que cae y sube
        internal static double Raya { get { return raya; } }     // la de esta pantalla, para las fechas que suben algo por su cuenta
        private static readonly double[][] portadaDe = { new double[4], new double[4], new double[4], new double[4], new double[4], new double[4] }; private static readonly bool[] hayPortadaDe = new bool[6];
        private static readonly double[][] zonasDe = { new double[ZONAS * 5], new double[ZONAS * 5], new double[ZONAS * 5], new double[ZONAS * 5], new double[ZONAS * 5], new double[ZONAS * 5] }; private static readonly int[] nZonasDe = new int[6];
        private static void Cambia(in RocolaOsF6Estado o, double pasado, bool empieza)
        {
            int m = modo; bool dos = m == normal || m == extendido;
            if (empieza || DeTajo)
            {
                destino = antes = m; avance = 1;
                if (empieza) for (int i = 0; i < 6; i++) { rayaDe[i] = 0; ZonasDeFabrica(i, 0); if (hayPortadaDe[i] = i < normal) { DeFabrica(i, portadaDe[i]); portadaDe[i][3] = 0; } }
            }
            else if (m != destino)
            {   // si vuelve la que se iba, sigue desde donde estaba; si llega una tercera, se va la que mas se veia
                if (avance < 1 && m == antes) { antes = destino; avance = 1 - avance; } else { if (avance >= .5) antes = destino; avance = 0; }
                destino = m;
            }
            else if (avance < 1) avance = Math.Min(1, avance + Math.Min(pasado, .1) / Cambio);
            if (!DeTajo && dos && o.reposo > 0 && (avance >= 1 || antes == normal || antes == extendido)) { antes = m == normal ? extendido : normal; avance = Lim(m == extendido ? o.reposo : 1 - o.reposo); }
            // (unos puntos mas o menos solo estiran el recorrido; volver a contarlo cambiaria todo de lugar)
            if (DeTajo) rayaDe[m] = y0; else for (int i = 0; i < 6; i++) { double r = i == extendido ? o.rayaSuena : o.rayaPared; if (r > 0 && Math.Abs(r - rayaDe[i]) > 40) rayaDe[i] = r; }
        }
        // cuanto se ve el fondo de una pantalla en este cuadro (0 a 1): para apagar y prender con lo mismo lo que se pinte aparte
        internal static double Peso(int pantalla) { return pantalla == destino ? (antes == destino ? 1 : avance) : (pantalla == antes && avance < 1 ? 1 - avance : 0); }
        // (a 1024x768 hay 960 puntos de alto y no 1024: del mensaje de la atraccion al piso caben 150 y no 205; las cosas van mas chicas para no quedar detras de el)
        private static double DeE(int m) { return m == atraccion ? (H < 1000 ? .80 : 1) : (m == extendido ? .74 : .26); }
        // LO QUE SIGUE ES DE ESTA PANTALLA (los tamanos y las orillas de la fecha dependen de ella). Al abrir y cerrar «ahora suena» se visten las dos franjas en el mismo
        // cuadro: antes de vestir la de «ahora suena», EnPantalla(extendido); antes de la chica, EnPantalla(normal); y al acabar, EnPantalla de la que habia (lo que regresa)
        internal static int EnPantalla(int m)
        {
            int habia = modo; if (Fecha == null) return habia;
            modo = m; sinF = m >= disco; cuota = m == atraccion ? 1 : (m == extendido ? .8 : .5); e = DeE(destino); if (avance < 1) e = Mez(DeE(antes), e, avance);
            portada = hayPortadaDe[m] ? portadaDe[m] : null; zonas = zonasDe[m]; nZonas = nZonasDe[m]; if (!(rayaDe[m] > 0)) rayaDe[m] = y0; raya = rayaDe[m];
            Fecha.Ajusta(); pie = Fecha.pie; return habia;
        }

        // ---------- LAS CAPAS
        // detras de todo, delante de la aurora: lo que flota y la fila del horizonte (solo en la atraccion, «ahora suena» y la pared)
        internal static void Tras() { Capa(true); }
        // arriba: la guirnalda y las esquinas (no va en la pared: ahi estan los botones)
        internal static void Arriba() { Capa(false); }
        // la que se va y la que entra. Las imagenes no dejan hueco a la mitad (como una vuelta con funde) y las luces suman siempre lo mismo
        private static void Capa(bool tras)
        {
            if (Fecha == null) return;
            int m = modo; if (avance >= 1 || antes == m) { if (m < disco || DeTajo) Una(tras); return; }
            double a = al, k = avance, q0 = m < disco ? Math.Min(1, 2 - 2 * k) : 1 - k, q1 = antes < disco ? Math.Min(1, 2 * k) : k;
            if (antes < disco && q0 > 0) { EnPantalla(antes); al = a * q0; luzK = (1 - k) / q0; Una(tras); }
            if (m < disco && q1 > 0) { EnPantalla(m); al = a * q1; luzK = k / q1; Una(tras); }
            al = a; luzK = 1; EnPantalla(m);
        }
        private static void Una(bool tras)
        {
            double a = al; Ga = 1;
            if (tras) { if (modo == normal) al = a * .55; Fecha.Vuela(); al = a; Fecha.Abajo(); }
            else if (modo != normal && !sinF) { Fecha.Arriba(); al = a; }
            Ga = 1;
        }
        // delante de las portadas y de la barra (lo que se posa en una portada, lo que cruza): poquito y sin tapar textos
        internal static void Delante() { DelanteDe(modo); }
        // lo de delante de UNA pantalla, tambien de la que se va (con lo que todavia se ve; no pinta nada si ya no esta): cada una va en su capa
        internal static void DelanteDe(int m)
        {
            if (Fecha == null) return;
            double q = m == modo && !(avance < 1 && antes != m) ? 1 : Peso(m), a = al; if (q <= 0) return;
            int habia = modo; if (m != modo) EnPantalla(m); al = a * q; Ga = 1;
            if (modo == normal && portada != null) { Fecha.Elegido(portada[0] - 113, portada[1] - 113, Hace(mueve)); Ga = 1; }
            if (!sinF) { Fecha.Delante(); Ga = 1; }
            al = a; if (habia != modo) EnPantalla(habia);
        }

        // VISTE LO QUE YA EXISTE: tipo es barra, letras, boton...; (a, b, w, h) su caja, r su esquina redonda y ga la transparencia con que se esta pintando
        internal static void Viste(int tipo, double a, double b, double w, double h, double r, double ga = 1)
        {
            if (Fecha == null || al <= .01) return;
            Ga = ga; double q1 = tipo == cubo ? qui : 1;
            RocolaOsF6Viste q = Fecha.abajo;
            if (q != null && q.en[tipo] != 0 && !(tipo == lista && b + h > 880))
            {
                double H1 = q.alto * q.en[tipo], m = tipo == barra ? 0 : Math.Min(r, w * .1) * .8;
                Tira(q.img, a + m, (tipo == barra ? b : b + h) - H1 * Ni(q.sube, .12), w - 2 * m, H1, Ni(q.al, 1) * q1);
            }
            q = Fecha.arriba;
            if (q != null && q.en[tipo] != 0)
            {
                double H1 = q.alto * q.en[tipo], m = tipo == barra || tipo == casilla || tipo == cubo ? 0 : Math.Min(r, h / 2) * .55;
                Tira(q.img, a + m, b - H1 * (tipo == barra && modo != extendido ? .22 : Ni(q.sube, .7)), w - 2 * m, H1, Ni(q.al, 1) * q1);
            }
            q = Fecha.esquina;
            if (q != null && q.en[tipo] != 0)
            {
                double T = q.tam * q.en[tipo], X = tipo == barra ? 0 : a, W1 = tipo == barra ? W : w;
                int[] c = q.cuales ?? (tipo == barra ? dosEsquinas : cuatroEsquinas); RocolaOsF6O o = new RocolaOsF6O { h = T, ax = q.ax, ay = q.ay, al = Ni(q.al, 1) * ga * q1 };
                for (int j = 0; j < c.Length; j++) { bool de = c[j] % 2 == 1, ab = c[j] > 1; o.voltea = de; o.sy = ab ? -1 : 1; Sp(q.img, X + (de ? W1 : 0), b + (ab ? h : 0), o); }
            }
            Fecha.AlVestir(tipo, a, b, w, h, r); Ga = ga;
        }
        private static readonly int[] dosEsquinas = { 0, 1 }, cuatroEsquinas = { 0, 1, 2, 3 };
        // la portada del escaparate (su caja, tambien mientras gira)
        internal static void Cubo(double a, double b, double w, double h) { cu = cu0; cu0[0] = a; cu0[1] = b; cu0[2] = w; cu0[3] = h; if (qui > .01) Viste(cubo, a, b, w, h, 0); }

        // LA BARRA DE LA CANCION: (a, b) su principio, w su largo, k cuanto va (0 a 1), c el color de lo que ya sono si la fecha no trae los suyos, gr la grande de
        // «ahora suena» y onda la forma. Devuelve false si la fecha no la cambia (se pinta la de siempre)
        internal static bool Avance(double a, double b, double w, double k, uint c, bool gr, ReadOnlySpan<double> onda)
        {
            if (Fecha == null || onda.Length == 0) return false;
            uint[] o = Fecha.onda; RocolaOsF6Cabeza z = Fecha.cabeza; if (o == null && z == null) return false;
            int n = (int)Math.Floor(w / 6); double h = gr ? 21 : 15; Ga = 1;
            for (int i = 0; i < n; i++) { double u = (double)i / n, v = onda[(int)Math.Floor(u * onda.Length)] * h + 2; if (u < k) Rayita(a + i * 6, b - v / 2, 3.7, v, o != null ? o[i / 3 % o.Length] : c, 1); else Rayita(a + i * 6, b - v / 2, 3.7, v, 0xD6E2FF, .27); }
            double p = a + w * k;
            if (z != null) { double H1 = Or(z.alto, 30) * (gr ? 1.15 : 1); Luz(p, b, H1 * .7, z.luz, .35 + .2 * golpe); Sp(z.img, p, b + z.dy, new RocolaOsF6O { h = H1, giro = z.rueda ? p / (H1 * .5) : .10 * Math.Sin(t * 2.2) + z.giro }); }
            else Rayita(p - 1.5, b - h * .62, 3, h * 1.24, 0xFFFFFF, 1);
            return true;
        }
        // EL GORRO de la estrella ayudante (sin cara): (a, b) su centro, R su radio, g su vuelta e incl lo que se inclina. Se angosta con ella y nunca se voltea de cabeza
        internal static void Gorro(double a, double b, double R, double g, double incl)
        {
            RocolaOsF6Gorro o = Fecha == null ? null : Fecha.gorro; if (o == null) return;
            double c = Math.Cos(g), dx = o.dx * R * c, dy = -R * Ni(o.dy, .80), ci = Math.Cos(incl), si = Math.Sin(incl), s = c < 0 ? -1 : 1;
            Sp(o.img, a + dx * ci - dy * si, b + dx * si + dy * ci, new RocolaOsF6O { h = R * Or(o.alto, .8), ay = 1, sx = Math.Max(.34, Math.Abs(c)) * s, giro = incl + o.giro * s });
        }
    }
}
