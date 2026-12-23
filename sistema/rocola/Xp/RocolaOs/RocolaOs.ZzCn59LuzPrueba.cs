// --prueba-cn-luz: las cuentas de la luz del cielo nuevo en los demas (RocolaOs.Cn59Luz.cs). Sin pantalla.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsCnLuzPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-cn-luz", a => Corre()); }

        private static int mal;
        private static void Mira(bool bien, string que) { Console.WriteLine((bien ? "  bien  " : "  MAL   ") + que); if (!bien) mal++; }
        private static int R(uint c) { return (int)(c >> 16) & 255; }
        private static int G(uint c) { return (int)(c >> 8) & 255; }
        private static int B(uint c) { return (int)c & 255; }

        private static int Corre()
        {
            mal = 0;
            RocolaOsCnLuz antes = RocolaOsCn.Luz; bool va = RocolaOsCn.Va, luz = RocolaOsCn.LuzEncendida;
            RocolaOsCnLz.Ancho = 1280; RocolaOsCnLz.Alto = 1024;
            // apagado: nada cambia ni un bit
            foreach (int caso in new[] { 0, 1, 2 })
            {
                RocolaOsCn.Va = caso != 0; RocolaOsCn.LuzEncendida = caso != 1;
                RocolaOsCn.Luz = new RocolaOsCnLuz { Hay = caso != 2, X = .3f, Y = .2f, R = 1f, G = .5f, B = .2f, K = 1f, Dia = 1f, Viento = 3f, Rayo = 1f, Tapado = 1f };
                Mira(!RocolaOsCnLz.Va && RocolaOsCnLz.Nieve(0xEAF4FF) == 0xEAF4FFu && RocolaOsCnLz.Rafaga(12.3) == 1f && RocolaOsCnLz.SinDecir(.42f) == .42f
                    && RocolaOsCnLz.Verso(.38f) == .38f && RocolaOsCnLz.Fugaz(.7f) == (caso == 1 ? 0f : .7f),   // (solo la luz apagada: el cielo nuevo va, y con nublado cerrado no hay fugaces)
                    "apagado (" + (caso == 0 ? "sin cielo nuevo" : caso == 1 ? "cielo_nuevo_luz=0" : "Hay=false") + "): nieve, viento y letra iguales; las fugaces, segun el cielo");
            }
            RocolaOsCn.Va = true; RocolaOsCn.LuzEncendida = true;
            // atardecer: astro naranja a la derecha, sombra azul
            RocolaOsCn.Luz = new RocolaOsCnLuz { Hay = true, X = .9f, Y = .6f, R = 1f, G = .55f, B = .3f, K = .9f, Ar = .3f, Ag = .25f, Ab = .55f, Dia = .3f, Viento = 1f };
            uint frente = 0xFFFFFFFFu, lado = 0xFF808080u;
            float ux, uy; RocolaOsCnLz.Hacia(640, 500, out ux, out uy);
            uint cl = RocolaOsCnLz.Cubo(lado, .35f, .94f, ux), cs = RocolaOsCnLz.Cubo(lado, .35f, -.94f, ux);
            Mira(R(cl) > R(cs) + 40 && R(cl) >= B(cl), "cubo: la cara del lado del astro mas clara (" + R(cl) + " contra " + R(cs) + ") y calida (rojo " + R(cl) + ", azul " + B(cl) + ")");
            Mira(B(cs) > R(cs), "cubo: la cara en sombra toma el azul del cielo");
            uint cf = RocolaOsCnLz.Cubo(frente, 1f, 0f, ux);
            Mira(R(cf) >= 235 && G(cf) >= 215 && B(cf) >= 205 && (cf >> 24) == 255, "cubo de frente: la portada se sigue viendo con sus colores (" + R(cf) + "," + G(cf) + "," + B(cf) + ")");
            uint pl = RocolaOsCnLz.Plana(0xFF000000u | 0xFFFFFFu, 1f), ps = RocolaOsCnLz.Plana(0xFFFFFFFFu, -1f);
            Mira(R(pl) > R(ps) + 15 && R(ps) > 170, "portada plana: un degradado suave (" + R(pl) + " a " + R(ps) + ")");
            Mira((RocolaOsCnLz.Plana(0x80FFFFFFu, 0f) >> 24) == 0x80, "la opacidad no cambia");
            uint e1 = RocolaOsCnLz.Estrella(0xFF909090u, 1f), e0 = RocolaOsCnLz.Estrella(0xFF909090u, -1f);
            Mira(R(e1) > R(e0) + 80 && R(e1) > B(e1), "estrella: la cara que mira al astro brilla dorada (" + R(e1) + "," + B(e1) + " contra " + R(e0) + ")");
            uint k0 = RocolaOsCnLz.Canto(0f, 1f), k1 = RocolaOsCnLz.Canto(.6f, 1f), k2 = RocolaOsCnLz.Canto(1f, 1f);
            Mira((k0 >> 24) > 200 && (k1 >> 24) < 50 && (k2 >> 24) > 90 && R(k0) > B(k0) && B(k2) > R(k2), "canto del vidrio: fuerte y calido del lado del astro, suave a la mitad, el azul del cielo enfrente");
            RocolaOsCn.Luz.Rayo = 1f;
            uint ry = RocolaOsCnLz.Cubo(lado, 1f, 0f, ux);
            Mira(B(ry) > R(ry) + 30, "con relampago el cubo se ve azulado (" + R(ry) + "," + B(ry) + ")");
            RocolaOsCn.Luz.Rayo = 0f;
            Mira(RocolaOsCnLz.SinDecir(.42f) > .45f && RocolaOsCnLz.Verso(.38f) > .39f && RocolaOsCnLz.Verso(1f) == 1f, "de dia, lo que no se canta un poco mas claro; lo que se canta igual");
            Mira(RocolaOsCnLz.Fugaz(1f) == 0f, "fugaces: ninguna al atardecer");
            RocolaOsCn.Luz.Noche = 1f; RocolaOsCn.Luz.Tapado = .1f;
            Mira(RocolaOsCnLz.Fugaz(1f) == 1f, "fugaces: las de XP de noche despejada");
            float min = 9, max = 0; for (double t = 0; t < 100; t += .1) { float r = RocolaOsCnLz.Rafaga(t); min = Math.Min(min, r); max = Math.Max(max, r); }
            Mira(max - min > .1f && min > .5f, "el viento llega en rafagas (" + min.ToString("0.00") + " a " + max.ToString("0.00") + ")");
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            uint s = 0;
            for (int i = 0; i < 100000; i++)
            {
                RocolaOsCnLz.Hacia(i % 1280, i % 1024, out ux, out uy);
                s ^= RocolaOsCnLz.Cubo(frente, .5f, .8f, ux) ^ RocolaOsCnLz.Plana(frente, uy) ^ RocolaOsCnLz.Estrella(lado, ux) ^ RocolaOsCnLz.Canto(uy, 1f) ^ RocolaOsCnLz.Nieve(0xFFFFFF);
            }
            long pedida = GC.GetAllocatedBytesForCurrentThread() - b0;
            Mira(pedida < 1000 && s != 1u, "sin memoria por cuadro (" + pedida + " bytes en 100000 vueltas)");
            RocolaOsCn.Luz = antes; RocolaOsCn.Va = va; RocolaOsCn.LuzEncendida = luz;
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "HAY " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
