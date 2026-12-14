// LOS ADORNOS DE LAS FIESTAS DE DIA (la 55, encargo DD; queja del dueno del 13-12-2026 con una foto del reposo en el bar: «de dia/tarde, las decoraciones de
// festividades se ven oscuras (no todos los elementos, solo a los que estan en la parte de la aurora reactiva, pasa tambien con las cajitas de regalo en
// navidad, y en general me imagino que con cualquier cosa que este en esa zona)»). La clave `fiesta_dia` (1 o 0; rocola_os.txt; de la funcion «fiestas»;
// vale al momento): 1 (DE FABRICA, como la aurora de dia «Como de noche» del 6-12-2026) = de dia y de tarde lo de las fiestas que cae en la zona de la
// aurora y del horizonte va COMO DE NOCHE; 0 = COMO HOY, bit a bit (las pruebas que comparan con XP o con la 51 de dia escriben fiesta_dia=0, como
// escriben aurora_dia=0). De noche (NocheCuadro = 1) las dos son lo mismo.
//   - FI2, la fila del horizonte (RocolaOs.CieloFiestaPinta.cs: flores, foquitos, arbolitos y regalos de Navidad, veladoras, farolitos...): con 0 de dia sus
//     colores bajan hasta el 25 % (`Tono = 1 - 0,75 x dia`) y sus resplandores (el ancho de la fecha sobre la raya y el de cada adorno) hasta el 12 %
//     (`0,12 + 0,88 x noche`), por la regla 3 del 20-11-2026; con 1 van con sus colores enteros y sus resplandores de la noche.
//   - FI1, la aurora con los colores de la fecha (RocolaOs.CieloFiesta.cs, RocolaOsFiestaConLuz; solo SIN musica: con musica la aurora es la de XP): con 0
//     de dia va al 60 % de la luz que XP le dio; con 1, con la luz de la noche (mas que la de XP, con su piso: la de la maqueta del 27-11-2026).
//   - Y POR ESO MISMO, sin tocar nada mas: las luces de la fila que el clima toma (RocolaOsClimaLuces.PonFiesta: solo las de alfa 0,12 o mas, asi que de dia
//     con 0 casi ninguna) vuelven de dia: su brillo en la lluvia, su halo con la neblina, la lluvia o la nieve, y su reflejo en el piso mojado.
// LO QUE NO TOCA (no esta en esa zona, o no se oscurece de dia por la fiesta): lo que flota y el papel picado (RocolaOs.CieloFiestaAmbiente.cs: sus colores
// van enteros de dia y solo sus resplandores bajan a 0,4) y la guirnalda de arriba (RocolaOs.CieloFiestaGuirnalda.cs, igual); los fuegos (solo de noche);
// la raya del horizonte de dia con la fecha (TineRaya: la luminancia de DN5); el piso mojado de la lluvia (RocolaOs.CieloClimaLuz.cs: su brillo de dia a 0,3
// y su color de la raya: es del clima, no de la fiesta, y va DETRAS de la franja «AHORA SUENA»: se dice en el informe DD).
// CUESTA LO MISMO: el mismo dibujo con otro color. Con 1, de dia el tono de la fila ya no cambia cada segundo con la luz (es 1 siempre), asi que las piezas
// guardadas de la fila (CIELO2 de P2) se pegan en vez de armarse de nuevo: se arma MENOS que con 0.
using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsFiestaDia
    {
        internal const string Clave = "fiesta_dia";
        internal const string Que = "las fiestas de DIA (13-12-2026, la 55; de fabrica 1, decision del dueno: «como de noche»): 1 la fila de adornos del horizonte (sus colores y sus resplandores) y la aurora con los colores de la fecha van de dia y de tarde como de noche; 0 como hoy (de dia se oscurecen: la fila al 25 % y sus resplandores al 12 %, la aurora de la fecha al 60 % de la de XP)";
        internal static int Forzado = -1;   // (pruebas: 0 o 1 fijo, sin la clave)

        [ModuleInitializer]
#pragma warning disable CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-fiesta-dia", Prueba); }
#pragma warning restore CA2255
        // `rocola-xp --prueba-fiesta-dia`: las cuentas puras (sale con 0 si todo bien): con la clave en 0 la noche que usa lo de las fiestas es la de verdad
        // BIT A BIT (y la aurora de la fecha sale con la cuenta de antes); con 1, de dia sale lo mismo que de noche (la fila con su tono y sus resplandores
        // enteros, la aurora de la fecha con la luz de la noche); de noche las dos son lo mismo.
        private static int Prueba(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (d, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + d); if (ok) bien++; else mal++; };
            RocolaOsClave c = RocolaOs.ClaveDe(Clave);
            si("la clave «" + Clave + "» declarada en la funcion «fiestas», de fabrica 1 (como de noche) y en vivo", c != null && c.DeFabrica == "1" && c.EnVivo && c.Duena == RocolaOsCielo.FuncionFiestas);
            si("sin ROCOLA_OS (o sin la clave en el archivo) vale la de fabrica: como de noche", RocolaOs.Activo || Pide());
            RocolaOsCieloFoto f0 = new RocolaOsCieloFoto { FiestaComoNoche = false }, f1 = new RocolaOsCieloFoto { FiestaComoNoche = true };
            float[] ns = { 0f, 1e-7f, 0.05f, 0.12f, 0.3f, 0.5f, 0.75f, 0.999999f, 1f, -0.5f, 2f, float.NaN };
            bool igual = true, noche = true;
            foreach (float n in ns)
            {
                igual &= BitConverter.SingleToInt32Bits(Noche(f0, n)) == BitConverter.SingleToInt32Bits(n) && BitConverter.SingleToInt32Bits(Noche(null, n)) == BitConverter.SingleToInt32Bits(n);
                noche &= Noche(f1, n) == 1f;
            }
            si("clave en 0 (o sin foto): la noche de cada cuadro pasa tal cual, bit a bit (" + ns.Length + " valores, con NaN)", igual);
            si("clave en 1: la noche vale 1 a cualquier hora", noche);
            // la fila del horizonte (FI2) con la noche que le toca: el tono y el factor de sus resplandores
            float tono1 = 1f - 0.75f * (1f - Noche(f1, 0f)), luz1 = 0.12f + 0.88f * Noche(f1, 0f);
            float tonoN = 1f - 0.75f * (1f - 1f), luzN = 0.12f + 0.88f * 1f;
            si("FI2 con 1 a mediodia: el tono (" + tono1.ToString("R") + ") y los resplandores (" + luz1.ToString("R") + ") son los de la noche, exactos (1 y 1)", tono1 == tonoN && luz1 == luzN && tono1 == 1f && luz1 == 1f);
            float tono0 = 1f - 0.75f * (1f - Noche(f0, 0f)), luz0 = 0.12f + 0.88f * Noche(f0, 0f);
            si("FI2 con 0 a mediodia: como hoy, el tono al 25 % y los resplandores al 12 %", tono0 == 0.25f && luz0 == 0.12f);
            // la aurora de la fecha (FI1): con 1 de dia sale lo de la noche; con 0, la cuenta de antes
            RocolaOsCieloFoto fotoAntes = RocolaOsCielo.Foto; RocolaOsCieloEscena escAntes = RocolaOsCielo.Escena; float ncAntes = RocolaOsCielo.NocheCuadro, libAntes = RocolaOsCieloFiestas.AuroraLib;
            uint[] xp = { 0x00000000u, 0x00102030u, 0x00305FD0u, 0x0090FFC8u, 0x00FFFFFFu, 0x00804020u, 0x00010101u };
            float[] rgb = { 255f, 0f, 0f, 30f, 200f, 90f, 255f, 255f, 255f };
            bool fi1Dia = true, fi1Antes = true, fi1Noche = true; int n1 = 0;
            for (int lib = 0; lib <= 1; lib++)
                foreach (uint x in xp)
                    for (int k = 0; k + 2 < rgb.Length; k += 3)
                    {
                        RocolaOsCieloFiestas.AuroraLib = lib;
                        RocolaOsCielo.PonParaPrueba(f0, escAntes); RocolaOsCielo.NocheCuadro = 1f; uint deNoche = GpuPanel.RocolaOsFiestaConLuz(rgb[k], rgb[k + 1], rgb[k + 2], x);
                        RocolaOsCielo.PonParaPrueba(f1, escAntes); RocolaOsCielo.NocheCuadro = 1f; fi1Noche &= GpuPanel.RocolaOsFiestaConLuz(rgb[k], rgb[k + 1], rgb[k + 2], x) == deNoche;
                        foreach (float n in new[] { 0f, 0.3f, 0.8f })
                        {
                            RocolaOsCielo.PonParaPrueba(f1, escAntes); RocolaOsCielo.NocheCuadro = n; fi1Dia &= GpuPanel.RocolaOsFiestaConLuz(rgb[k], rgb[k + 1], rgb[k + 2], x) == deNoche;
                            RocolaOsCielo.PonParaPrueba(f0, escAntes); RocolaOsCielo.NocheCuadro = n; uint hoy = GpuPanel.RocolaOsFiestaConLuz(rgb[k], rgb[k + 1], rgb[k + 2], x);
                            // la cuenta de antes de la 55 (copiada de RocolaOsFiestaConLuz tal como estaba)
                            float m = Math.Max((x >> 16) & 255, Math.Max((x >> 8) & 255, x & 255)) / 255f, l = lib;
                            m = Math.Min(1f, (0.08f + 0.06f * l + m * (1.3f + 0.4f * l)) * n + m * 0.6f * (1f - n));
                            uint antes = ((uint)(int)(rgb[k] * m + 0.5f) << 16) | ((uint)(int)(rgb[k + 1] * m + 0.5f) << 8) | (uint)(int)(rgb[k + 2] * m + 0.5f);
                            fi1Antes &= hoy == antes; n1++;
                        }
                    }
            RocolaOsCielo.PonParaPrueba(fotoAntes, escAntes); RocolaOsCielo.NocheCuadro = ncAntes; RocolaOsCieloFiestas.AuroraLib = libAntes;
            si("FI1 con 0: la aurora de la fecha sale con la cuenta de antes, de dia y de tarde (" + n1 + " colores)", fi1Antes);
            si("FI1 con 1: de dia y de tarde sale el color de la noche", fi1Dia);
            si("FI1 de noche: con 0 y con 1 el mismo color", fi1Noche);
            Console.WriteLine("fiestas de dia: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // lo que pide la clave (lo lee la foto del cielo cada segundo; sin ROCOLA_OS, el de fabrica: 1)
        internal static bool Pide()
        {
            if (Forzado >= 0) return Forzado > 0;
            return RocolaOs.AjusteSiNo(Clave);
        }

        // LA NOCHE CON LA QUE SE PINTA lo de las fiestas de la zona de la aurora y del horizonte en este cuadro: la de verdad (fiesta_dia=0: exactamente la
        // misma, bit a bit) o 1 (fiesta_dia=1: como de noche)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float Noche(RocolaOsCieloFoto f, float noche) { return f != null && f.FiestaComoNoche ? 1f : noche; }

        // (pruebas: ROCOLA_FIESTAS_PIEZAS=archivo) las piezas de la fila del horizonte que se armaron y las que se pegaron ya armadas, y los cuadros que pinto
        // la fila: un renglon mas como mucho una vez por segundo, con el reloj de la tarjeta (para ver que con fiesta_dia=1 no se arma mas que con 0)
        private static readonly string piezasArchivo = Environment.GetEnvironmentVariable("ROCOLA_FIESTAS_PIEZAS");
        private static double piezasMs = -1e12; private static long cuadros;
        internal static void ApuntaPiezas(double ms)
        {
            if (piezasArchivo == null) return;
            cuadros++;
            if (ms - piezasMs < 1000.0) return;
            piezasMs = ms;
            try
            {
                File.AppendAllText(piezasArchivo, "ms " + ((long)ms).ToString(System.Globalization.CultureInfo.InvariantCulture) + " cuadros " + cuadros + " armadas " + RocolaOsFiestaHorizonte.PiezasArmadas + " copiadas " + RocolaOsFiestaHorizonte.PiezasCopiadas
                    + " vertices " + RocolaOsFiestaHorizonte.PiezasVertices + " fiesta_dia " + (RocolaOsCielo.Foto != null && RocolaOsCielo.Foto.FiestaComoNoche ? 1 : 0) + "\n");
            }
            catch { }
        }
    }
}
