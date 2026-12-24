// LAS FECHAS NUEVAS: LA CLASE BASE DE UNA FECHA. Cada fecha es una clase (RocolaOs.F6Fecha_CLAVE.cs) pasada de la maqueta (Pruebas/Fechas60/maqueta/f/CLAVE.js)
// linea por linea; como se pasa, en Pruebas/Fechas60/LEEME.md. Aqui: lo que toda fecha dice de si misma, las opciones de cada dibujo y la lista de las 22.
using System;

namespace Rocola
{
    // LAS OPCIONES DE UN DIBUJO: lo que en la maqueta es {h:62, ay:.16, giro:.2}. Lo que no se pone queda «sin poner» (NaN), que es lo mismo que en la maqueta:
    // cada funcion pone entonces su valor de fabrica. Se escribe new(){ h = 62, ay = .16, giro = .2 }; {...o, al:.5} es o with { al = .5 }.
    internal struct RocolaOsF6O
    {
        internal const double No = double.NaN;
        internal const uint HiloDeFabrica = 0xFF000000u;
        // de todos: alto o ancho (o escala), ancla, aplastar, transparencia y giro
        public double h = No, w = No, esc = No, ax = No, ay = No, sx = No, sy = No, al = No, giro = No;
        public bool voltea, suma, crudo, funde;
        // lo que cuelga y lo que ondea
        public double fase = No, amp = No, vel = No, gira = No, gr = No;
        public uint hilo = HiloDeFabrica;      // el color del hilo; 0 = sin hilo
        public int n;                          // ondea y suelo: en cuantos pedazos
        // el suelo y la fila
        public double sobra = No, alto = No, baja = No, sombra = No;
        public bool lejos, pared;
        public RocolaOsF6O() { }
    }
    // lo que cae (cae): s es la lista de imagenes; tam, de que alto a que alto
    internal struct RocolaOsF6Cae
    {
        public int[] s; public int cuadros; public double n; public (double, double) tam;
        public double vel, gira, plano, sem;   // 0 = sin poner (en la maqueta van con ||)
        public double mece = double.NaN, posa = double.NaN, al = double.NaN;
        public uint halo; public double haloR, haloF;   // halo:[color, radio, fuerza]; 0 = sin halo
        public RocolaOsF6Cae() { }
    }
    // lo que sube (sube)
    internal struct RocolaOsF6Sube
    {
        public int[] s; public double n; public (double, double) tam;
        public double vel, sem, fe;
        public double mece = double.NaN, al = double.NaN, giro = double.NaN;
        public bool orillas;
        public uint halo; public double haloR, haloF;
        public RocolaOsF6Sube() { }
    }
    internal struct RocolaOsF6Chispas
    {
        public double n, sem, r; public uint[] c; public double al = double.NaN;
        public RocolaOsF6Chispas() { }
    }
    // un estallido (estalla)
    internal struct RocolaOsF6Estalla
    {
        public double n, dur, v, abre, sem; public int cuadros; public double g = double.NaN; public (double, double) tam;
        public RocolaOsF6Estalla() { }
    }
    // donde quedo el amarre de lo que cuelga (en la maqueta [x, y, angulo])
    internal readonly struct RocolaOsF6Amarre
    {
        internal readonly double x, y, g;
        internal RocolaOsF6Amarre(double x, double y, double g) { this.x = x; this.y = y; this.g = g; }
        internal double this[int i] { get { return i == 0 ? x : (i == 1 ? y : g); } }
    }
    // LO QUE VISTE lo que ya existe: una orilla de arriba, una de abajo o las esquinas. en[tipo] es su escala en cada cosa (0 = ahi no va)
    internal sealed class RocolaOsF6Viste
    {
        internal int img; internal double alto, sube = double.NaN, al = double.NaN;
        internal double tam, ax, ay; internal int[] cuales;      // solo las esquinas
        internal double[] en = new double[RocolaOsF6.TIPOS];
    }
    internal sealed class RocolaOsF6Gorro { internal int img; internal double alto, dx, dy = double.NaN, giro; }
    internal sealed class RocolaOsF6Cabeza { internal int img; internal double alto, dy, giro; internal uint luz = 0xFFFFFF; internal bool rueda; }

    internal abstract class RocolaOsF6Fecha
    {
        internal abstract string Clave { get; }
        internal virtual bool Hecha { get { return true; } }     // las que todavia no se pasan de la maqueta dicen false: el comparador y la rocola se las saltan
        internal string nombre, dias;
        internal double pie;                                     // cuanto se levanta del horizonte lo que esta parado (su suelo le tapa los pies)
        internal uint[] aurora, onda;                            // colores 0xRRGGBB
        internal RocolaOsF6Viste arriba, abajo, esquina;
        internal RocolaOsF6Gorro gorro;
        internal RocolaOsF6Cabeza cabeza;
        internal bool suOrilla;                                  // la orilla de la barra la pinta ella en AlVestir (y no «arriba»)

        // antes de cada cuadro, con el estado ya puesto: aqui va lo que en la maqueta cambia segun la pantalla (get pie(), get barra())
        internal virtual void Ajusta() { }
        internal virtual void Arriba() { }
        internal virtual void Vuela() { }
        internal virtual void Abajo() { }
        internal virtual void Delante() { }
        internal virtual void Elegido(double a, double b, double m) { }
        internal virtual void AlVestir(int t, double a, double b, double w, double h, double r) { }

        // los colores: '255,206,120' es C(255, 206, 120) (se queda en un numero al compilar)
        protected static uint C(int r, int g, int b) { return (uint)(r << 16 | g << 8 | b); }
        // en:{barra:1.15, buscar:.95 ...} es En(barra: 1.15, buscar: .95 ...)
        protected static double[] En(double barra = 0, double letras = 0, double boton = 0, double buscar = 0, double panel = 0, double lista = 0, double tarjeta = 0,
            double pastilla = 0, double lente = 0, double marco = 0, double cubo = 0, double casilla = 0)
        {
            double[] e = new double[RocolaOsF6.TIPOS];
            e[RocolaOsF6.barra] = barra; e[RocolaOsF6.letras] = letras; e[RocolaOsF6.boton] = boton; e[RocolaOsF6.buscar] = buscar; e[RocolaOsF6.panel] = panel; e[RocolaOsF6.lista] = lista;
            e[RocolaOsF6.tarjeta] = tarjeta; e[RocolaOsF6.pastilla] = pastilla; e[RocolaOsF6.lente] = lente; e[RocolaOsF6.marco] = marco; e[RocolaOsF6.cubo] = cubo; e[RocolaOsF6.casilla] = casilla;
            return e;
        }
    }

    // LAS 22. Una fecha nueva solo se escribe en su propio archivo: aqui ya estan todas.
    internal static class RocolaOsF6Fechas
    {
        internal static readonly string[] Claves = { "amor", "anio_nuevo", "bandera", "candelaria", "carnaval", "cumple", "guadalupana", "halloween", "independencia", "madres", "maestro",
            "muertos", "mujer", "navidad", "nino", "padre", "posadas", "primavera", "revolucion", "reyes", "santa_cecilia", "santa_cruz" };
        internal static RocolaOsF6Fecha Nueva(string clave)
        {
            switch (clave)
            {
                case "amor": return new F6Fecha_amor();
                case "anio_nuevo": return new F6Fecha_anio_nuevo();
                case "bandera": return new F6Fecha_bandera();
                case "candelaria": return new F6Fecha_candelaria();
                case "carnaval": return new F6Fecha_carnaval();
                case "cumple": return new F6Fecha_cumple();
                case "guadalupana": return new F6Fecha_guadalupana();
                case "halloween": return new F6Fecha_halloween();
                case "independencia": return new F6Fecha_independencia();
                case "madres": return new F6Fecha_madres();
                case "maestro": return new F6Fecha_maestro();
                case "muertos": return new F6Fecha_muertos();
                case "mujer": return new F6Fecha_mujer();
                case "navidad": return new F6Fecha_navidad();
                case "nino": return new F6Fecha_nino();
                case "padre": return new F6Fecha_padre();
                case "posadas": return new F6Fecha_posadas();
                case "primavera": return new F6Fecha_primavera();
                case "revolucion": return new F6Fecha_revolucion();
                case "reyes": return new F6Fecha_reyes();
                case "santa_cecilia": return new F6Fecha_santa_cecilia();
                case "santa_cruz": return new F6Fecha_santa_cruz();
                default: return null;
            }
        }
    }
}
