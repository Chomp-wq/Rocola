// `rocola-xp --prueba-latencia-botones` (la 55, B27, 15-12-2026; RocolaOs.LatenciaBotones.cs): la medida de los botones con un reloj fingido.
// Que cada tecla se le cuente al primer cuadro presentado DESPUES de atenderla y se mida hasta que ese cuadro se ve (no el que ya iba en camino);
// los cambios de pantalla (1 = el siguiente barrido; 2 = un cuadro de mas, el que ya estaba en camino); las partes (atender, dibujar,
// presentar); un cuadro que no se presento (-1) deja la tecla «sin verse»; que no se atore si se llena; los percentiles; el renglon de la bitacora
// (solo cada 30 min y con botones) y el de rocola-vivo.txt; la lectura del aviso del cambio de pagina de KMS (Kms.HoraDelCambio) con un aviso
// armado a mano; y que apagada no cuenta. No necesita ROCOLA_OS, datos ni pantalla.
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Pantalla;

namespace Rocola
{
    internal static class RocolaOsLatenciaBotonesPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-latencia-botones", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static long reloj;
        private static RocolaOsLatenciaBotones.Cuenta T { get { return RocolaOsLatenciaBotones.Total; } }

        private static int Corre(string[] a)
        {
            try
            {
                Simple();
                CuadroEnCamino();
                SinVerse();
                Llena();
                Percentiles();
                Renglones();
                Apagada();
                AvisoKms();
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { RocolaOsLatenciaBotones.ReiniciaParaPrueba(); }
            Console.WriteLine("resumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Nueva()
        {
            RocolaOsLatenciaBotones.ReiniciaParaPrueba();
            reloj = 1000000;
            RocolaOsLatenciaBotones.Ahora = delegate { return reloj; };
            RocolaOsLatenciaBotones.Arranca();
        }

        // una tecla del nucleo a 1,000 s, atendida a 1,0015, su cuadro a presentar a 1,005 y visto en el barrido de 1,020
        private static void Simple()
        {
            Nueva();
            Si("al arrancar se enganchan los avisos (antes de presentar y cuando se ve)", CompositorPantalla.AlPresentar != null && Kms.AlVerse != null);
            reloj = 1001500; RocolaOsLatenciaBotones.Atendida(1000000);
            Si("atendida queda en camino", RocolaOsLatenciaBotones.EnCaminoAhora == 1);
            reloj = 1005000; RocolaOsLatenciaBotones.AlPresentar(true);
            RocolaOsLatenciaBotones.AlVerse(1020000);
            Si("vista: un boton contado y nada en camino", T.N == 1 && RocolaOsLatenciaBotones.EnCaminoAhora == 0);
            Si("el total es del evento al barrido (20 ms) y es el mayor", T.MayorUs == 20000 && T.Total[20] == 1);
            Si("las partes: atender 1 ms, dibujar 3 ms, presentar 15 ms", T.Atender[1] == 1 && T.Dibujar[3] == 1 && T.Presentar[15] == 1);
            Si("salio en el siguiente cambio de pantalla (1)", T.Cambios[0] == 1 && T.Cambios[1] == 0);
            Si("la pantalla dice kms", RocolaOsLatenciaBotones.Pantalla().StartsWith("kms", StringComparison.Ordinal));
        }

        // con un cuadro ya en camino (presentado y aun no visto), la tecla va en el siguiente: se ve en el segundo cambio
        private static void CuadroEnCamino()
        {
            Nueva();
            reloj = 1000000; RocolaOsLatenciaBotones.AlPresentar(true);        // el cuadro A (sin la tecla) ya va en camino
            reloj = 1002000; RocolaOsLatenciaBotones.Atendida(1001000);        // la tecla se atiende despues
            reloj = 1004000; RocolaOsLatenciaBotones.AlPresentar(true);        // el cuadro B (ya con la tecla)
            RocolaOsLatenciaBotones.AlVerse(1016667);                          // se ve A: la tecla aun no
            Si("al verse el cuadro de antes la tecla sigue en camino", T.N == 0 && RocolaOsLatenciaBotones.EnCaminoAhora == 1);
            RocolaOsLatenciaBotones.AlVerse(1033333);                          // se ve B
            Si("se cuenta con el cuadro que la lleva (32,3 ms)", T.N == 1 && T.MayorUs == 32333);
            Si("cambios de pantalla: 2 (el cuadro de mas)", T.Cambios[1] == 1 && T.Cambios[0] == 0);
            // fuera de pantalla
            reloj = 1040000; RocolaOsLatenciaBotones.Atendida(1039000); RocolaOsLatenciaBotones.AlPresentar(false); RocolaOsLatenciaBotones.AlVerse(1045000);
            Si("fuera de pantalla tambien cuenta y lo dice", T.N == 2 && RocolaOsLatenciaBotones.Pantalla() == "fuera de pantalla");
            // dos teclas en el mismo cuadro
            reloj = 1050000; RocolaOsLatenciaBotones.Atendida(1049000); reloj = 1051000; RocolaOsLatenciaBotones.Atendida(1050500);
            reloj = 1052000; RocolaOsLatenciaBotones.AlPresentar(false); RocolaOsLatenciaBotones.AlVerse(1060000);
            Si("dos teclas en un cuadro: las dos", T.N == 4 && RocolaOsLatenciaBotones.EnCaminoAhora == 0);
        }

        private static void SinVerse()
        {
            Nueva();
            reloj = 1001000; RocolaOsLatenciaBotones.Atendida(1000000);
            RocolaOsLatenciaBotones.AlPresentar(true); RocolaOsLatenciaBotones.AlVerse(-1);
            Si("un cuadro que no se presento: la tecla queda sin verse (no se cuenta)", T.N == 0 && T.SinVerse == 1 && RocolaOsLatenciaBotones.EnCaminoAhora == 0);
            RocolaOsLatenciaBotones.Atendida(0);
            Si("una tecla sin hora no entra", RocolaOsLatenciaBotones.EnCaminoAhora == 0);
            // un aviso de mas (sin cuadro presentado) no descuadra lo siguiente
            RocolaOsLatenciaBotones.AlVerse(1100000);
            reloj = 1200000; RocolaOsLatenciaBotones.Atendida(1199000); RocolaOsLatenciaBotones.AlPresentar(true); RocolaOsLatenciaBotones.AlVerse(1210000);
            Si("un aviso de mas no descuadra el siguiente cuadro", T.N == 1 && T.MayorUs == 11000);
        }

        private static void Llena()
        {
            Nueva();
            for (int i = 0; i < 40; i++) { reloj = 1000000 + i * 1000; RocolaOsLatenciaBotones.Atendida(reloj - 500); }
            Si("con 40 teclas sin cuadro quedan 32 en camino y 8 sin verse", RocolaOsLatenciaBotones.EnCaminoAhora == 32 && T.SinVerse == 8);
            RocolaOsLatenciaBotones.AlPresentar(false); RocolaOsLatenciaBotones.AlVerse(1100000);
            Si("y el siguiente cuadro las cuenta todas", T.N == 32 && RocolaOsLatenciaBotones.EnCaminoAhora == 0);
            reloj = 2000000; RocolaOsLatenciaBotones.Atendida(1000000); RocolaOsLatenciaBotones.AlPresentar(false); RocolaOsLatenciaBotones.AlVerse(2000000);
            Si("1 s de latencia: cubo de 500 o mas y el mayor exacto", T.Total[RocolaOsLatenciaBotones.Cubos - 1] == 1 && T.MayorUs == 1000000);
        }

        private static void Percentiles()
        {
            long[] c = new long[RocolaOsLatenciaBotones.Cubos];
            for (int i = 1; i <= 100; i++) c[i]++;   // 1..100 ms, una de cada
            Si("p50 de 1..100 ms = 50", RocolaOsLatenciaBotones.Percentil(c, 100, .5) == 50);
            Si("p95 de 1..100 ms = 95", RocolaOsLatenciaBotones.Percentil(c, 100, .95) == 95);
            Si("sin datos: -1", RocolaOsLatenciaBotones.Percentil(c, 0, .5) == -1);
            long[] d = new long[RocolaOsLatenciaBotones.Cubos]; d[7] = 1;
            Si("con uno solo, p50 y p95 son ese", RocolaOsLatenciaBotones.Percentil(d, 1, .5) == 7 && RocolaOsLatenciaBotones.Percentil(d, 1, .95) == 7);
        }

        private static void Renglones()
        {
            Nueva();
            Si("el primer latido solo empieza la ventana", RocolaOsLatenciaBotones.Late(0) == null);
            Si("sin botones a los 30 min no hay renglon", RocolaOsLatenciaBotones.Late(RocolaOsLatenciaBotones.VentanaMs) == null);
            for (int i = 0; i < 20; i++)
            {
                reloj = 2000000 + i * 100000; RocolaOsLatenciaBotones.Atendida(reloj - 1000);
                RocolaOsLatenciaBotones.AlPresentar(true); RocolaOsLatenciaBotones.AlVerse(reloj + (i < 19 ? 20000 : 40000));
            }
            long t0 = RocolaOsLatenciaBotones.VentanaMs;
            Si("antes de los 30 min no hay renglon", RocolaOsLatenciaBotones.Late(t0 + 1000) == null);
            string r = RocolaOsLatenciaBotones.Late(t0 * 2);
            Console.WriteLine("      " + r);
            Si("a los 30 min: el renglon con botones, p50, p95 y el mayor", r != null && r.StartsWith("(30 min) 20 botones: de la tecla al cuadro visto p50 21 ms, p95 21 ms, el mayor 41.0 ms", StringComparison.Ordinal));
            Si("y las partes, los cambios y la pantalla", r != null && r.Contains("por partes (p50): atender 1 ms, dibujar 0 ms, presentar 20 ms") && r.Contains("1 -> 20, 2 -> 0") && r.EndsWith("sin verse 0; pantalla kms (cambio de pagina sin esperar)", StringComparison.Ordinal));
            Si("la ventana se vacia; el total no", RocolaOsLatenciaBotones.Ventana.N == 0 && T.N == 20);
            StringBuilder sb = new StringBuilder(); RocolaOsLatenciaBotones.Renglones(sb);
            string v = sb.ToString();
            Console.WriteLine("      " + v.Replace("\n", " | "));
            Si("rocola-vivo.txt: botones_latencia, partes y cambios", v.Contains("botones_latencia=20 21 21 41.0\n") && v.Contains("botones_latencia_partes=atender 1 dibujar 0 presentar 20\n") && v.Contains("botones_latencia_cambios=20/0/0/0 sin_verse=0 pantalla=kms-sin-esperar\n"));
            RocolaOsLatenciaBotones.ReiniciaParaPrueba(); RocolaOsLatenciaBotones.Arranca();
            sb.Clear(); RocolaOsLatenciaBotones.Renglones(sb);
            Si("sin botones: botones_latencia=0", sb.ToString().StartsWith("botones_latencia=0\nbotones_latencia_cambios=0/0/0/0", StringComparison.Ordinal));
        }

        private static void Apagada()
        {
            Nueva();
            RocolaOsLatenciaBotones.Apaga();
            Si("apagada: suelta los avisos", CompositorPantalla.AlPresentar == null && Kms.AlVerse == null);
            reloj = 1001000; RocolaOsLatenciaBotones.Atendida(1000000); RocolaOsLatenciaBotones.AlPresentar(true); RocolaOsLatenciaBotones.AlVerse(1020000);
            Si("apagada no cuenta nada", T.N == 0 && RocolaOsLatenciaBotones.EnCaminoAhora == 0);
            StringBuilder sb = new StringBuilder(); RocolaOsLatenciaBotones.Renglones(sb);
            Si("apagada no escribe en rocola-vivo.txt", sb.Length == 0);
        }

        // el aviso del cambio de pagina armado a mano: un drm_event_vblank (tipo 2, largo 32) tras un evento de otro tipo
        private static unsafe void AvisoKms()
        {
            byte[] b = new byte[64];
            BitConverter.GetBytes(1u).CopyTo(b, 0); BitConverter.GetBytes(32u).CopyTo(b, 4);    // un aviso de barrido (DRM_EVENT_VBLANK = 1)
            BitConverter.GetBytes(10u).CopyTo(b, 16); BitConverter.GetBytes(5u).CopyTo(b, 20);
            BitConverter.GetBytes(2u).CopyTo(b, 32); BitConverter.GetBytes(32u).CopyTo(b, 36);   // el del cambio de pagina
            BitConverter.GetBytes(1234u).CopyTo(b, 48); BitConverter.GetBytes(567890u).CopyTo(b, 52);
            fixed (byte* p = b)
            {
                Si("Kms.HoraDelCambio: la hora del aviso del cambio de pagina (1234,567890 s)", Kms.HoraDelCambio(p, 64) == 1234567890L);
                Si("Kms.HoraDelCambio: sin el del cambio, -1", Kms.HoraDelCambio(p, 32) == -1);
                Si("Kms.HoraDelCambio: cortado, -1", Kms.HoraDelCambio(p, 40) == -1 && Kms.HoraDelCambio(p, 0) == -1);
            }
            long a = Kms.AhoraUs(); System.Threading.Thread.Sleep(20); long d = Kms.AhoraUs() - a;
            Si("Kms.AhoraUs avanza en microsegundos (20 ms dormido: " + d + " us)", d >= 19000 && d < 200000);
        }
    }
}
