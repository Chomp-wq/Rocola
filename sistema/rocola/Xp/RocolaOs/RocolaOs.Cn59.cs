// EL CIELO NUEVO DE LA 59 («El cielo vivo», maqueta aprobada el 22-12-2026). LA PIEZA COMUN: las claves, lo que el calculo le da al motor de la tarjeta y la
// LUZ que le toca a todo lo demas (discos, vidrio, estrella, adornos). Quien hace que:
//   RocolaOs.Cn59Calculo*.cs  la hora, el sol, la luna, las estrellas, el aire, la exposicion y el clima de verdad: llena RocolaOsCnCuadro y Luz (sin tarjeta)
//   RocolaOs.Cn59Motor*.cs    los programas de la tarjeta y las imagenes: pinta el cielo entero en lugar del de antes
//   RocolaOs.Cn59Luz*.cs      la luz del cielo sobre los elementos, y los detalles (gotas, rayo, pajaros, fugaces, viento)
// Con cielo_nuevo=0 (estilo «Anterior»), o si la tarjeta no puede, o si ni el ligero sostiene 30, el cielo es el de siempre, pixel por pixel.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    // LO DE UN CUADRO (uno solo, se reusa: nada de memoria nueva por cuadro). Los nombres y las cuentas son los de la maqueta (los uniformes de FN, FG, FC y VE);
    // las coordenadas de pantalla, como alla: x de 0 a 1 de izquierda a derecha, y de 0 ABAJO a 1 arriba.
    internal sealed class RocolaOsCnCuadro
    {
        internal const int Nx = 36, Ny = 36;
        internal readonly float[] Cam = new float[4];                       // uCam: tangentes (x, y), seno y coseno de la inclinacion
        internal readonly float[] Sol = new float[3], Luna = new float[3];  // uSol, uLun: rumbo
        internal readonly float[] Astro = new float[3], LuzNube = new float[3];   // uSol y uLa del programa de las nubes
        internal readonly float[] TS = new float[3], TL = new float[3], CS = new float[3], CL = new float[3];   // uTS, uTL, uCS, uCL
        internal readonly float[] Az = new float[3], Ah = new float[3];     // uAz, uAh
        internal readonly float[] Ex = new float[4];                        // uEx: exposicion, noche, luna, oscuro
        internal readonly float[] W = new float[4];                         // uW: cirros, niebla, bruma, tapado
        internal readonly float[] Nube = new float[4];                      // uCl: cuanta, que tan cerrada, espesor, alto
        internal readonly float[] Vi = new float[2];                        // uVi: lo que se han movido las nubes
        internal readonly float[] Eq = new float[9], In = new float[9];     // uEq y uIn (por columnas): de la pantalla al cielo de las estrellas y al reves
        internal readonly float[] SolXy = new float[2], LunaXy = new float[2];   // uAs, uAl: donde caen en la pantalla
        internal readonly float[] Fa = new float[4];                        // uFa: crece (1 o -1), agua (1 si, -1 no), luna a la vista, Via Lactea
        internal float Fase;                                                // uRa.w: 2 x lo iluminado - 1
        internal float Rayo, RayoX, RayoY;                                  // uAc.r y uRa.yz
        internal float Lluvia, Blanco = 1f;                                 // uAc.g y uAc.b
        internal float Estrellas, LunaTapa;                                 // uS.y (brillo) y uAl.z (el hueco de la luna)
        internal float Calma = 1f;                                          // 1 normal; 0,35 mientras alguien elige (N10): solo apaga, no cambia la luz de los demas
        internal float SolGrados;                                           // la altura del sol (grados): de quien son los rayos entre las nubes
        internal double T;                                                  // segundos (los movimientos lentos)
        internal float Horizonte;                                           // uHo: 0 abajo, 1 arriba
        // LA MUSICA (la esencia): tres luces bajo las nubes (r, g, b, x), cuanto pegan, el gas del genero y el de la portada, y el golpe en las estrellas
        internal readonly float[] Musica = new float[12];                   // uMu
        internal float Ritmo;                                               // uRa.x
        internal readonly float[] GasA = new float[4], GasB = new float[4]; // uNa (genero), uNb (portada)
        internal float Latido;
        // LAS BOVEDAS (sol: 0 y 1; luna: 2 y 3), Nx x Ny x RGBA: las calcula un hilo de fondo. El motor las sube cuando cambia su numero (una por cuadro)
        internal readonly float[][] Boveda = new float[4][];
        internal readonly int[] BovedaVer = new int[4];
        internal bool SinSol;                                               // las dos bovedas del sol estan en cero (el sol a mas de 18 grados bajo la raya)
        internal bool Listo;                                                // ya hay bovedas y todo tiene valor
        internal bool Salto;                                                // la hora o el clima saltaron («Ver como se veria», primer cuadro): que las nubes se rehagan de prisa
    }

    // LA LUZ QUE LES TOCA A LOS DEMAS (la de la maqueta: LZ). x, y de 0 a 1 con y de ARRIBA a abajo; los colores, de 0 a 1.
    internal struct RocolaOsCnLuz
    {
        internal bool Hay;             // false: el cielo nuevo no va, nadie cambia nada
        internal float X, Y;           // donde esta el sol (o la luna)
        internal float R, G, B, K;     // su color y cuanta luz da
        internal float Ar, Ag, Ab;     // el color de la sombra (lo que da el cielo)
        internal float Rayo;           // el relampago (0 a 1)
        internal float Dia, Noche, Tapado, Lluvia, Viento, Niebla, SolGrados;
    }

    internal static partial class RocolaOsCn
    {
        internal const string Clave = "cielo_nuevo", ClaveLuz = "cielo_nuevo_luz", ClaveNivel = "cielo_nuevo_nivel", Funcion = "cielo_nuevo_59";   // (distinta de la clave «cielo_nuevo»)
        internal static readonly RocolaOsCnCuadro Cuadro = new RocolaOsCnCuadro();
        internal static RocolaOsCnLuz Luz;                // la del cuadro de ahora
        internal static bool Encendido, LuzEncendida;     // las claves, leidas en el Latido (nada de buscarlas por cuadro)
        internal static bool Caido;                       // fallo una vez: el de antes hasta reabrir
        internal static bool Va;                          // este cuadro lo pinta el cielo nuevo (lo pone el motor al empezar el cuadro)
        internal static bool LuzVa { get { return Va && LuzEncendida && Luz.Hay; } }
        internal static int NivelPedido;                  // 0: el que midio la rocola; 1 ligero, 2 medio, 3 alto

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "el cielo nuevo: el aire, las nubes con volumen, la luna y las estrellas de verdad a cada hora y con cada clima, y su luz en toda la rocola",
                DeFabrica = true,
                Claves = new[] {
                    RocolaOsClave.SiNo(Clave, true, true, "estilo del cielo (1: el nuevo; 0: el anterior)"),
                    RocolaOsClave.SiNo(ClaveLuz, true, true, "la luz del cielo sobre los discos, el vidrio, la estrella y los adornos"),
                    RocolaOsClave.Entero(ClaveNivel, 0, 0, 3, true, "que tan detallado: 0 el que mide la rocola, 1 ligero, 2 medio, 3 alto"),
                    RocolaOsClave.SiNo(RocolaOsCnGrandes.Clave, true, true, "estrellas grandes que siguen la musica (solo con el estilo nuevo)"),
                    RocolaOsClave.SiNo(RocolaOsCnPatron.Clave, true, true, "otras estrellas cada minuto, con pocas grandes y separadas (solo con el estilo nuevo)"),
                    RocolaOsClave.Entero(RocolaOsCnPatron.ClaveLimpio, 1, 0, 2, true, "el cielo mientras suena musica: 0 como en la 66, 1 mas limpio, 2 el mas limpio") },
                Latido = f => Lee(),
            });
        }
        internal static bool Leido;
        internal static void Lee()
        {
            Leido = RocolaOs.Activo;
            Encendido = RocolaOs.Activo && RocolaOs.AjusteSiNo(Clave); LuzEncendida = RocolaOs.AjusteSiNo(ClaveLuz); NivelPedido = RocolaOs.AjusteEntero(ClaveNivel);
            RocolaOsCnGrandes.Encendido = RocolaOs.AjusteSiNo(RocolaOsCnGrandes.Clave);
            RocolaOsCnPatron.Encendido = RocolaOs.AjusteSiNo(RocolaOsCnPatron.Clave); RocolaOsCnPatron.Limpio = RocolaOs.AjusteEntero(RocolaOsCnPatron.ClaveLimpio);
        }
    }
}
