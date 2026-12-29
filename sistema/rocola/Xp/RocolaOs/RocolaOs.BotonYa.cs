// EL BOTON SE VE UN CUADRO ANTES (la 67). Con el cambio del cuadro N pedido, el N+1 ya esta dibujado y se esperaba el barrido sin oir las teclas:
// la tecla salia en el N+2. Ahora esa espera (en Kms.Presenta) acaba tambien con una tecla: se atiende, se vuelve a dibujar el N+1 y el viejo se
// tira sin verse. Sin teclas es el mismo camino de siempre. El cuadro rehecho sale en el mismo barrido que el que sustituye, asi que lo que se
// mueve solo (cielo, estrellas, aurora, barras, cubos) se dibuja con la hora de aquel (GpuPanel.MueveMs); si no, daria un saltito al pulsar.
// «boton_ya=0» en rocola_os.txt lo apaga. Vuelve solo al modo de antes: si el nucleo no acepta un cambio de cuadro o pasan 100 ms sin su aviso
// (hasta reabrir), o si un cuadro rehecho llega tarde a su barrido (2 s; y si en media hora son 20 o mas y pasan de 1 de cada 10 rehechos, hasta reabrir).
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Rocola.Pantalla;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraBotonYa()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsBotonYa.Nombre,
                Que = "el boton se ve un cuadro antes: el cuadro que esperaba el barrido se rehace con la tecla",
                DeFabrica = true,
                Arranca = f => RocolaOsBotonYa.Arranca(),
                Vivo = (f, sb) => RocolaOsBotonYa.Renglon(sb),
            });
        }
    }

    internal sealed partial class GpuPanel
    {
        // la hora (ms) de lo que se mueve solo: la de siempre, salvo en el cuadro rehecho por una tecla. No va para atras. Solo el hilo de la pantalla.
        internal static double MueveMs() { return RocolaOsBotonYa.Mueve(AhoraMs()); }
    }

    internal static class RocolaOsBotonYa
    {
        internal const string Nombre = "boton_ya";
        internal const int SinAvisoMs = 100, PausaMs = 2000, PerdidosTope = 20;   // (y ademas mas de 1 de cada 10 rehechos: abrir algo pesado tambien los retrasa, como antes)
        internal const long VentanaPerdidosMs = 30 * 60 * 1000;

        private static IBarrido b;            // la pantalla (se sabe al primer cuadro; null: fuera de pantalla o aun nada)
        private static bool activa, caida;    // boton_ya encendido; caida: ya no se usa hasta reabrir
        private static bool rehaz, armado, manda;
        private static int throttle;
        private static double horaCuadro, atraso, piso;
        private static long pausaHasta, ventanaDesde, vistosPerdidos, sinAvisoAntes;
        private static int enVentana;
        private static long rehechosVentana;
        internal static long Rehechos, Perdidos;
        private static int efd = -1;

        [DllImport("libc")] private static extern int eventfd(uint inicial, int banderas);
        [DllImport("libc")] private static extern unsafe IntPtr read(int fd, void* b, IntPtr n);
        [DllImport("libc")] private static extern unsafe IntPtr write(int fd, void* b, IntPtr n);

        internal static void Arranca()
        {
            if (efd < 0) efd = eventfd(0, 0x800 /* EFD_NONBLOCK */ | 0x80000 /* EFD_CLOEXEC */);
            if (efd < 0) return;
            activa = true; sinAvisoAntes = Kms.CambiosSinAviso;
            PantallaRocola.AlEntrar = Toca;
            PantallaRocola.AntesDeDormir = MandaListo;
            Kms.AlArmado = Armado;
        }

        private static bool Va { get { return activa && !caida && b != null; } }
        private static unsafe void Toca() { ulong v = 1; write(efd, &v, (IntPtr)8); }
        private static unsafe void Vacia() { ulong v; read(efd, &v, (IntPtr)8); }

        // un cuadro quedo dibujado (dentro de Presenta): de ahora en adelante la hora es la de siempre
        internal static void Armado(IBarrido s)
        {
            atraso = 0; armado = true;
            if (b != s) { b = s; vistosPerdidos = s.PerdidosTrasRehacer; }
            if (Va && Environment.TickCount64 >= pausaHasta) Kms.EsperaConTeclas = EsperaBarrido; else Kms.EsperaConTeclas = null;
        }

        // LA ESPERA DEL BARRIDO (dentro de Presenta, y despues si solo era soltar un boton): true si llego (o no hay que seguir esperando), false
        // si hay una tecla que atender. Se vacia el eventfd ANTES de mirar la cola: una tecla que llegue en medio vuelve a tocarlo.
        private static bool EsperaBarrido(IBarrido s)
        {
            if (throttle > 0) return true;   // con video se va a otro paso: el cuadro se manda ya, como antes
            long tope = Environment.TickCount64 + Kms.CambioMaxMs;
            while (Environment.TickCount64 < tope)
            {
                Vacia();
                if (PantallaRocola.HayEntrada) return s.CambioHecho();
                long antes = Environment.TickCount64;
                int r = s.EsperaDos(efd, SinAvisoMs);
                if (r == 1) return true;
                if (r == -1 && Environment.TickCount64 - antes >= SinAvisoMs - 20) { Cae("pasaron " + SinAvisoMs + " ms sin el aviso del cambio de cuadro"); return true; }
            }
            return true;
        }

        private static void MandaListo() { if (b != null && b.HayListo) b.PideListo(); }

        private static void Cae(string por)
        {
            if (caida) return;
            caida = true; Kms.EsperaConTeclas = null;
            RocolaOs.Apunta(Nombre, "se vuelve a lo de antes hasta reabrir la rocola: " + por);
        }

        // (en el hilo de la pantalla, despues de atender una pulsacion)
        internal static void Tecla() { rehaz = true; }

        // ¿el barrido lleva el paso de los cuadros (y no el tope de 15 ms)? Solo si el cuadro anterior se entrego y los avisos llegan.
        internal static bool Manda { get { return manda; } }

        // EN EL BUCLE, ANTES DE CADA CUADRO: true si espero (hay que volver a mirar lo pendiente), false si toca dibujar ya.
        internal static bool Espera(int throttleMs)
        {
            throttle = throttleMs;
            bool habia = armado; armado = false; manda = false; atraso = 0;
            if (b == null) { horaCuadro = GpuPanel.AhoraMs(); return false; }
            Vigila();
            bool va = Va && Environment.TickCount64 >= pausaHasta;
            if (!va) Kms.EsperaConTeclas = null;
            if (b.HayListo)
            {
                if (va && rehaz && throttle <= 0) { rehaz = false; Rehechos++; atraso = GpuPanel.AhoraMs() - horaCuadro; manda = true; return false; }
                if (!va || EsperaBarrido(b)) b.PideListo();
                armado = habia;
                return true;
            }
            rehaz = false;
            horaCuadro = GpuPanel.AhoraMs();
            manda = va && habia && b.UltimoBarridoUs > 0 && Kms.AhoraUs() - b.UltimoBarridoUs < SinAvisoMs * 1000L;
            return false;
        }

        // las dos vueltas solas al modo de antes
        private static void Vigila()
        {
            if (!activa || caida) return;
            if (b.FallosDeCambio > 0) { Cae("el controlador no acepto un cambio de cuadro"); return; }
            if (Kms.CambiosSinAviso > sinAvisoAntes) { Cae("la tarjeta no aviso de un cambio de cuadro"); return; }
            long p = b.PerdidosTrasRehacer;
            if (p == vistosPerdidos) return;
            long ahora = Environment.TickCount64;
            if (ahora - ventanaDesde > VentanaPerdidosMs) { ventanaDesde = ahora; enVentana = 0; rehechosVentana = Rehechos - 1; }
            int nuevos = (int)(p - vistosPerdidos); vistosPerdidos = p;
            Perdidos += nuevos; enVentana += nuevos; pausaHasta = ahora + PausaMs;
            if (enVentana >= PerdidosTope && enVentana * 10L > Rehechos - rehechosVentana) Cae(enVentana + " cuadros rehechos llegaron tarde a su barrido en media hora");
        }

        internal static double Mueve(double ahoraMs)
        {
            double t = ahoraMs - atraso;
            if (t < piso) t = piso;
            return piso = t;
        }

        // /run/rocola-vivo.txt: para comparar en el bar un dia con boton_ya=0 y otro con 1 (con 0 no sale este renglon)
        internal static void Renglon(StringBuilder sb)
        {
            sb.Append("boton_ya=").Append(caida ? "vuelto" : Va ? "1" : "sin_pantalla")
              .Append(" rehechos=").Append(Rehechos.ToString(CultureInfo.InvariantCulture))
              .Append(" tarde=").Append(Perdidos.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
    }
}
