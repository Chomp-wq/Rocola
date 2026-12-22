// (la 59, maqueta «Rocola mas viva» aprobada el 22-12-2026) LAS MEJORAS DE COMO SE VE Y SE MUEVE LA ROCOLA: cada una con SU CLAVE de
// rocola_os.txt, encendida de fabrica, y su interruptor en Ctrl+F3 > Pantalla > Mas viva. Con la clave en 0 esa parte queda como antes, pixel por
// pixel. Aqui solo estan las claves, los interruptores y las cuentas de movimiento que comparten; el dibujo de cada zona, en RocolaOs.Viva*.cs.
// El dibujo lee los campos de aqui (sin buscar en los ajustes en cada cuadro): los pone el latido, una vez por segundo. Vez sube cuando cambia
// alguno: lo que este horneado con otra clave se rehace.
using System;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsViva
    {
        internal const string F = "viva_59";
        internal static bool Cubos, Marco, Ola, Brillo, Chispas, Lista, Piso, Onda, Ritmo, Relevo, Festejo, Notas, Moneda, Giro, Ficha, Top, Vidrio, Luz, Filas, Vuela, Estrella, Opcion, Letra;
        internal static int Vez;            // sube cuando cambia algun interruptor
        private static int antes = -1;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F,
                Que = "la rocola mas viva (la 59): como se ve y se mueve cada pantalla; cada cosa con su clave, encendidas de fabrica",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo("viva_cubos", true, true, "los cubos siguen girando, con la portada completa y cuadrada"),
                    RocolaOsClave.SiNo("viva_marco", true, true, "el marco de luz se desliza de un disco a otro y su halo respira"),
                    RocolaOsClave.SiNo("viva_ola", true, true, "al cambiar de pagina los discos llegan en ola"),
                    RocolaOsClave.SiNo("viva_brillo", true, true, "un reflejo pasa de vez en cuando por una portada y el disco que suena lleva barritas"),
                    RocolaOsClave.SiNo("viva_chispas", true, true, "al echar la moneda salen chispas"),
                    RocolaOsClave.SiNo("viva_lista", true, true, "la lista entra renglon tras renglon y la elegida se desliza"),
                    RocolaOsClave.SiNo("viva_piso", true, true, "la portada del disco abierto se refleja en el piso"),
                    RocolaOsClave.SiNo("viva_onda", true, true, "la barra de lo que suena es la forma de la cancion"),
                    RocolaOsClave.SiNo("viva_ritmo", true, true, "la portada late y la estrella baila con la musica"),
                    RocolaOsClave.SiNo("viva_relevo", true, true, "la portada de la siguiente viaja de la fila a su lugar"),
                    RocolaOsClave.SiNo("viva_festejo", true, true, "cuando empieza una pedida el aviso salta con chispas y una ola de luz"),
                    RocolaOsClave.SiNo("viva_notas", true, true, "en la letra, la palabra que el cantante sostiene brilla"),
                    RocolaOsClave.SiNo("viva_moneda", true, true, "sin fila, la moneda que invita da vueltas"),
                    RocolaOsClave.SiNo("viva_giro", true, true, "en la atraccion el disco gira a la siguiente portada y el halo toma su color"),
                    RocolaOsClave.SiNo("viva_ficha", true, true, "en la atraccion el nombre entra por partes y el mensaje va en una pastilla"),
                    RocolaOsClave.SiNo("viva_top", true, true, "la lista de lo mas pedido se mueve y brilla"),
                    RocolaOsClave.SiNo("viva_vidrio", true, true, "el buscador lleva un fondo oscuro detras del teclado y de los resultados"),
                    RocolaOsClave.SiNo("viva_luz", true, true, "la luz va de tecla en tecla y el buscador vacio invita a escribir"),
                    RocolaOsClave.SiNo("viva_filas", true, true, "la busqueda en Spotify brilla parejo y los resultados suben suave, sin parpadear"),
                    RocolaOsClave.SiNo("viva_vuela", true, true, "al poner una cancion su portada vuela a la fila"),
                    RocolaOsClave.SiNo("viva_estrella", true, true, "la estrella de la ayuda lleva brazos con volumen, guantes y zapatos, y senala (sin cara)"),
                    RocolaOsClave.SiNo("viva_opcion", true, true, "en la ayuda la opcion elegida se desliza"),
                    RocolaOsClave.SiNo("viva_letra", true, true, "la letra nueva (Figtree), mas facil de leer de lejos"),
                },
                Latido = f => Lee(),
            });
        }

        // los campos, de rocola_os.txt (el latido, 1 s); cambio = alguno es otro
        internal static bool Lee()
        {
            bool va = RocolaOs.Activo && RocolaOs.Encendida(F);
            int n = 0;
            Cubos = va && RocolaOs.AjusteSiNo("viva_cubos"); if (Cubos) n |= 1 << 0;
            Marco = va && RocolaOs.AjusteSiNo("viva_marco"); if (Marco) n |= 1 << 1;
            Ola = va && RocolaOs.AjusteSiNo("viva_ola"); if (Ola) n |= 1 << 2;
            Brillo = va && RocolaOs.AjusteSiNo("viva_brillo"); if (Brillo) n |= 1 << 3;
            Chispas = va && RocolaOs.AjusteSiNo("viva_chispas"); if (Chispas) n |= 1 << 4;
            Lista = va && RocolaOs.AjusteSiNo("viva_lista"); if (Lista) n |= 1 << 5;
            Piso = va && RocolaOs.AjusteSiNo("viva_piso"); if (Piso) n |= 1 << 6;
            Onda = va && RocolaOs.AjusteSiNo("viva_onda"); if (Onda) n |= 1 << 7;
            Ritmo = va && RocolaOs.AjusteSiNo("viva_ritmo"); if (Ritmo) n |= 1 << 8;
            Relevo = va && RocolaOs.AjusteSiNo("viva_relevo"); if (Relevo) n |= 1 << 9;
            Festejo = va && RocolaOs.AjusteSiNo("viva_festejo"); if (Festejo) n |= 1 << 10;
            Notas = va && RocolaOs.AjusteSiNo("viva_notas"); if (Notas) n |= 1 << 11;
            Moneda = va && RocolaOs.AjusteSiNo("viva_moneda"); if (Moneda) n |= 1 << 12;
            Giro = va && RocolaOs.AjusteSiNo("viva_giro"); if (Giro) n |= 1 << 13;
            Ficha = va && RocolaOs.AjusteSiNo("viva_ficha"); if (Ficha) n |= 1 << 14;
            Top = va && RocolaOs.AjusteSiNo("viva_top"); if (Top) n |= 1 << 15;
            Vidrio = va && RocolaOs.AjusteSiNo("viva_vidrio"); if (Vidrio) n |= 1 << 16;
            Luz = va && RocolaOs.AjusteSiNo("viva_luz"); if (Luz) n |= 1 << 17;
            Filas = va && RocolaOs.AjusteSiNo("viva_filas"); if (Filas) n |= 1 << 18;
            Vuela = va && RocolaOs.AjusteSiNo("viva_vuela"); if (Vuela) n |= 1 << 19;
            Estrella = va && RocolaOs.AjusteSiNo("viva_estrella"); if (Estrella) n |= 1 << 20;
            Opcion = va && RocolaOs.AjusteSiNo("viva_opcion"); if (Opcion) n |= 1 << 21;
            Letra = va && RocolaOs.AjusteSiNo("viva_letra"); if (Letra) n |= 1 << 22;
            if (n == antes) return false;
            antes = n; Vez++;
            return true;
        }

        // LAS CUENTAS DE MOVIMIENTO (las mismas de la maqueta). k: de 0 a 1.
        internal static float Lim(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        internal static float Mez(float a, float b, float k) { return a + (b - a) * k; }
        internal static float Frena(float k) { k = 1f - Lim(k); return 1f - k * k * k; }                                                // sale rapido y llega despacio
        internal static float Suave(float k) { k = Lim(k); return k * k * (3f - 2f * k); }                                              // empieza y acaba despacio
        internal static float Rebota(float k) { k = Lim(k); return k >= 1f ? 1f : 1f - MathF.Exp(-6f * k) * MathF.Cos(9f * k); }        // llega, se pasa un poco y vuelve
        // cuanto va de un movimiento que empezo en t0 (Environment.TickCount64) y dura ms: de 0 a 1
        internal static float Va(long t0, int ms) { return t0 == 0 || ms <= 0 ? 1f : Lim((Environment.TickCount64 - t0) / (float)ms); }
    }

    public partial class Form1
    {
        // Ctrl+F3 > Pantalla > Mas viva
        private UnicaTarjeta[] UnicaPantallaViva(UnicaCtx u)
        {
            return new[]
            {
                UnicaTarjeta.Nueva("LA PARED", unicaCVerde2, 0,
                    UnicaB.Os("Portadas completas en los cubos", null, "viva_cubos", nuevo: true),
                    UnicaB.Os("El marco de luz viaja", null, "viva_marco", nuevo: true),
                    UnicaB.Os("La página cambia en ola", null, "viva_ola", nuevo: true),
                    UnicaB.Os("Reflejo y barritas en las portadas", null, "viva_brillo", nuevo: true),
                    UnicaB.Os("La moneda saca chispas", null, "viva_chispas", nuevo: true)),
                UnicaTarjeta.Nueva("UN DISCO ABIERTO", unicaCLila2, 0,
                    UnicaB.Os("La lista entra en escalera", null, "viva_lista", nuevo: true),
                    UnicaB.Os("El disco se refleja en el piso", null, "viva_piso", nuevo: true)),
                UnicaTarjeta.Nueva("LA AYUDA", unicaCAzul2, 0,
                    UnicaB.Os("La estrella, con brazos y guantes", null, "viva_estrella", nuevo: true),
                    UnicaB.Os("La opción elegida se desliza", null, "viva_opcion", nuevo: true)),
                UnicaTarjeta.Nueva("TODA LA ROCOLA", unicaCAmbar, 0,
                    UnicaB.Os("Letra más clara", null, "viva_letra", nuevo: true)),
                UnicaTarjeta.Nueva("LO QUE SUENA", unicaCVerde2, 1,
                    UnicaB.Os("La barra es la onda de la canción", null, "viva_onda", nuevo: true),
                    UnicaB.Os("La portada late y la estrella baila", null, "viva_ritmo", nuevo: true),
                    UnicaB.Os("La siguiente viaja a su lugar", null, "viva_relevo", nuevo: true),
                    UnicaB.Os("Festejo cuando empieza tu canción", null, "viva_festejo", nuevo: true),
                    UnicaB.Os("Las palabras largas brillan", null, "viva_notas", nuevo: true),
                    UnicaB.Os("La moneda da vueltas para invitar", null, "viva_moneda", nuevo: true)),
                UnicaTarjeta.Nueva("CUANDO NADIE LA USA", unicaCLila2, 1,
                    UnicaB.Os("El disco gira y la luz toma su color", null, "viva_giro", nuevo: true),
                    UnicaB.Os("El nombre entra por partes", null, "viva_ficha", nuevo: true),
                    UnicaB.Os("«Lo más pedido», con más vida", null, "viva_top", nuevo: true)),
                UnicaTarjeta.Nueva("EL BUSCADOR", unicaCAzul2, 1,
                    UnicaB.Os("Fondo oscuro detrás de las letras", null, "viva_vidrio", nuevo: true),
                    UnicaB.Os("La luz se desliza de tecla en tecla", null, "viva_luz", nuevo: true),
                    UnicaB.Os("Los resultados suben suave", null, "viva_filas", nuevo: true),
                    UnicaB.Os("La portada vuela a la fila", null, "viva_vuela", nuevo: true)),
            };
        }
    }
}
