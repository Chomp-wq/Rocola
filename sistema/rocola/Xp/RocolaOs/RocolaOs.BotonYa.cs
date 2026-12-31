// EL BOTON SE VE UN CUADRO ANTES (la 67). Con el cambio del cuadro N pedido, el N+1 ya esta dibujado y se esperaba el barrido sin oir las teclas:
// la tecla salia en el N+2. Ahora esa espera (en Kms.Presenta) acaba tambien con una tecla: se atiende, se vuelve a dibujar el N+1 y el viejo se
// tira sin verse. Sin teclas es el mismo camino de siempre. El cuadro rehecho sale en el mismo barrido que el que sustituye, asi que lo que se
// mueve solo (cielo, estrellas, aurora, barras, cubos) se dibuja con la hora de aquel (GpuPanel.MueveMs); si no, daria un saltito al pulsar.
// SIN PERDER BARRIDOS: atender una tecla puede tardar (abrir un disco, armar una cancion). Mientras, el cuadro listo no se queda esperando: EL GUARDIA,
// un hilo que solo despierta con teclas, lo manda si llega el ultimo momento bueno antes de su barrido, y la tecla sale en el siguiente, como antes.
// Y solo se rehace si queda tiempo de sobra (DibujoMinMs y MargenMs). Las medidas salen de una cuenta con reloj virtual (20 000 teclas; la 66 contra esto).
// «boton_ya=0» en rocola_os.txt lo apaga. Vuelve solo al modo de antes: si el nucleo no acepta un cambio de cuadro o pasan 100 ms sin su aviso
// (hasta reabrir), o si un cuadro rehecho llega tarde a su barrido (2 s; y si en media hora son 20 o mas y pasan de 1 de cada 10 rehechos, hasta reabrir).
// APAGADO DE FABRICA DESDE LA 69 (30-12-2026). Con esto encendido hay a veces un cuadro en pantalla, otro pedido, otro listo y otro dibujandose: la rocola
// estrena la CUARTA imagen de Mesa a media funcion; sin esto nunca pasa de tres. En el bar, con la 67, una imagen de cada cuatro se quedo congelada con el
// buscador ya cerrado (parpadeo hasta cambiar la resolucion; el video del dueno). La causa dentro de la Radeon no se ha demostrado, pero sin la cuarta
// imagen ese parpadeo de una de cada cuatro no puede darse. No volver a encenderlo de fabrica sin probarlo semanas en el A4.
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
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
                DeFabrica = false,   // (la 69: apagado; vea arriba)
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
        internal const int SinAvisoMs = 100, PausaMs = 2000, PerdidosTope = 20;   // (y ademas mas de 1 de cada 10 rehechos)
        internal const double MargenMs = 5;   // lo que hay que dejarle a la tarjeta antes del barrido (en el A4, 95 de cada 100 cuadros: 4 a 4,9 ms)
        internal const double DibujoMinMs = 12, Memoria = .98;   // lo que se cuenta que costara rehacerlo: lo que ha costado el cuadro de ESA tecla (abrir un disco, mucho; una flecha, poco): el mayor, que se olvida poco a poco, y nunca menos de 12 ms
        internal const long VentanaPerdidosMs = 30 * 60 * 1000;

        private static IBarrido b;            // la pantalla (se sabe al primer cuadro; null: fuera de pantalla o aun nada)
        private static bool activa, caida;    // boton_ya encendido; caida: ya no se usa hasta reabrir
        private static bool rehaz, rehace, trasRehacer;
        private static int throttle;
        private static double horaCuadro, empezoMs, atraso, piso;
        private static readonly double[] costoDe = new double[256];   // por tecla
        private static int tecla = -1;        // la del cuadro que sigue (con varias, la que mas suele costar)
        private static long pausaHasta, ventanaDesde, vistosPerdidos, sinAvisoAntes;
        private static int enVentana;
        private static long rehechosVentana;
        internal static long Rehechos, Perdidos, DelGuardia;
        private static int efd = -1;
        private static readonly AutoResetEvent alGuardia = new AutoResetEvent(false);
        private static volatile bool vela;

        [DllImport("libc")] private static extern int eventfd(uint inicial, int banderas);
        [DllImport("libc")] private static extern unsafe IntPtr read(int fd, void* b, IntPtr n);
        [DllImport("libc")] private static extern unsafe IntPtr write(int fd, void* b, IntPtr n);
        [DllImport("libc")] private static extern int usleep(uint us);

        internal static void Arranca()
        {
            if (efd < 0) efd = eventfd(0, 0x800 /* EFD_NONBLOCK */ | 0x80000 /* EFD_CLOEXEC */);
            if (efd < 0) return;
            RocolaOs.Hilo("boton", ThreadPriority.Normal, Guardia);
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
            if (tecla >= 0) { costoDe[tecla] = Math.Max(GpuPanel.AhoraMs() - empezoMs, costoDe[tecla] * Memoria); tecla = -1; }
            trasRehacer = rehace; atraso = 0;
            if (b != s) { b = s; vistosPerdidos = s.PerdidosTrasRehacer; }
            if (Va && Environment.TickCount64 >= pausaHasta) Kms.EsperaConTeclas = EsperaBarrido; else Kms.EsperaConTeclas = null;
        }

        // LA ESPERA DEL BARRIDO (dentro de Presenta, y despues si solo era soltar un boton): true si llego (o no hay que seguir esperando), false
        // si hay una tecla que atender. Se vacia el eventfd ANTES de mirar la cola: una tecla que llegue en medio vuelve a tocarlo.
        private static bool EsperaBarrido(IBarrido s)
        {
            if (throttle > 0) return true;   // con video se va a otro paso: el cuadro se manda ya, como antes
            lock (s.Turno)
            {
                if (!s.HayListo) return true;   // (el guardia lo acaba de mandar)
                vela = false;
                long tope = Environment.TickCount64 + Kms.CambioMaxMs;
                while (Environment.TickCount64 < tope)
                {
                    Vacia();
                    if (PantallaRocola.HayEntrada)
                    {
                        if (s.CambioHecho()) return true;
                        vela = true; alGuardia.Set();
                        return false;
                    }
                    long antes = Environment.TickCount64;
                    int r = s.EsperaDos(efd, SinAvisoMs);
                    if (r == 1) return true;
                    if (r == -1 && Environment.TickCount64 - antes >= SinAvisoMs - 20) { Cae("pasaron " + SinAvisoMs + " ms sin el aviso del cambio de cuadro"); return true; }
                }
                return true;
            }
        }

        // EL GUARDIA: con una tecla atendiendose y un cuadro listo, espera hasta MargenMs antes del barrido de ese cuadro; si para entonces el hilo de la
        // pantalla no lo ha sustituido, lo manda el. Asi, por lento que sea lo que abre la tecla, no se repite un barrido que antes no se repetia.
        private static void Guardia()
        {
            while (true)
            {
                alGuardia.WaitOne();
                while (vela)
                {
                    double falta;
                    lock (b.Turno) falta = vela ? LeFalta() : 0;
                    if (falta > 0) usleep((uint)(falta * 1000));
                }
            }
        }
        // (con el turno) los ms que faltan para el ultimo momento bueno; 0: ya no hay nada que velar
        private static double LeFalta()
        {
            if (b.HayListo)
            {
                double falta = Queda() - MargenMs;
                if (falta > .1) return falta;
                if (!b.CambioHecho()) return 1;   // el cuadro anterior va tarde: no se puede pedir otro cambio hasta que se vea
                b.PideListo(); DelGuardia++;
            }
            vela = false;
            return 0;
        }
        // los ms que faltan para el barrido en que tiene que salir el cuadro listo: el que sigue al del cuadro anterior
        private static double Queda()
        {
            double periodo = b.PeriodoUs;
            return (b.UltimoBarridoUs + (b.CambioHecho() ? periodo : periodo * 2) - Kms.AhoraUs()) / 1000;
        }

        private static void MandaListo() { if (b != null && b.HayListo) b.PideListo(); }

        private static void Cae(string por)
        {
            if (caida) return;
            caida = true; Kms.EsperaConTeclas = null;
            RocolaOs.Apunta(Nombre, "se vuelve a lo de antes hasta reabrir la rocola: " + por);
        }

        // (en el hilo de la pantalla, despues de atender una pulsacion)
        internal static void Tecla(int t) { rehaz = true; t &= 0xFF; if (tecla < 0 || costoDe[t] > costoDe[tecla]) tecla = t; }

        // el cuadro que toca es el rehecho: ocupa el lugar de uno que ya estaba en la agenda, asi que ni espera el tope de 15 ms ni aparta otro sitio
        // (GpuPanel.OnIdle y AgendaCuadro). Los demas cuadros van con el tope de siempre.
        internal static bool Rehace { get { return rehace; } }

        // EN EL BUCLE, ANTES DE CADA CUADRO: true si espero (hay que volver a mirar lo pendiente), false si toca dibujar ya.
        internal static bool Espera(int throttleMs)
        {
            throttle = throttleMs;
            rehace = false; atraso = 0;
            if (b == null) { horaCuadro = empezoMs = GpuPanel.AhoraMs(); return false; }
            Vigila();
            bool va = Va && Environment.TickCount64 >= pausaHasta;
            if (!va) Kms.EsperaConTeclas = null;
            if (b.HayListo)
            {
                if (va && rehaz && throttle <= 0)
                {
                    rehaz = false;
                    if (!Alcanza()) { b.PideListo(); return true; }
                    Rehechos++; empezoMs = GpuPanel.AhoraMs(); atraso = empezoMs - horaCuadro; rehace = true;
                    return false;
                }
                if (!va || EsperaBarrido(b)) b.PideListo();
                return true;
            }
            rehaz = false;
            horaCuadro = empezoMs = GpuPanel.AhoraMs();
            if (trasRehacer)   // el que sigue a un rehecho empieza algo tarde: lo que se mueve solo, con la hora del barrido, que es cuando habria empezado
            {
                double tarde = (Kms.AhoraUs() - b.UltimoBarridoUs) / 1000.0;
                if (tarde > 0 && tarde < b.PeriodoUs / 1000) { atraso = tarde; horaCuadro -= tarde; }
            }
            return false;
        }

        // ¿cabe dibujarlo otra vez y que la tarjeta lo acabe antes de su barrido? Si no, se manda el que ya estaba y la tecla sale en el siguiente, como
        // antes: rehacerlo perderia el barrido y la tecla se veria igual de tarde.
        private static bool Alcanza() { lock (b.Turno) return b.HayListo && Queda() > Math.Max(DibujoMinMs, tecla < 0 ? 0 : costoDe[tecla]) + MargenMs; }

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
              .Append(" guardia=").Append(DelGuardia.ToString(CultureInfo.InvariantCulture))
              .Append(" tarde=").Append(Perdidos.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
    }
}
