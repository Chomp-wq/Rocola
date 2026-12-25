// ROCOLA OS (la 59, revision del sonido del 23-12-2026, parte B): tres arreglos chicos de la salida y de Spotify. Sin fallas no cambian nada.
using System;

namespace Rocola
{
    // LA TARJETA VOLVIO (fallas 2). La cancion que esperaba el aparato reintentaba a los 0,5, 2, 2, 10 y 10 s aunque el motor ya lo hubiera abierto:
    // hasta 10 s de silencio de mas. Ahora, si al caer la cancion la tarjeta esta cerrada, se mira cada 200 ms y se reintenta cuando lleva 0,4 s
    // abierta. Como mucho una vez cada 10 s: una USB que abre y se cae no gasta los reintentos de la cancion mas de prisa que antes.
    internal struct RocolaOsAdelanto
    {
        internal const long EstableMs = 400, CadaMs = 10000;
        private long abiertaDesde, ultimo;
        private bool ya;
        internal bool Puede(long ahora) { return !ya || ahora - ultimo >= CadaMs; }
        internal void Empieza() { abiertaDesde = -1; }
        internal bool Toca(bool abierta, long ahora)
        {
            if (!abierta || !Puede(ahora)) { abiertaDesde = -1; return false; }
            if (abiertaDesde < 0) abiertaDesde = ahora;
            if (ahora - abiertaDesde < EstableMs) return false;
            ya = true; ultimo = ahora; abiertaDesde = -1;
            return true;
        }
    }

    public partial class Form1
    {
        private Reloj rocolaOsMiraTarjeta;
        private RocolaOsAdelanto rocolaOsAdelanto;
        // gancho g2420 (Codigo/SalidaSonido.cs, SalidaCaida, ya con la espera puesta)
        private void RocolaOsSalidaEsperaTarjeta()
        {
            if (!SalidaNueva.Va || SalidaNueva.Abierta) return;   // (no es la tarjeta cerrada: el reintento de siempre)
            if (rocolaOsMiraTarjeta == null) { rocolaOsMiraTarjeta = new Reloj(); rocolaOsMiraTarjeta.Interval = 200; rocolaOsMiraTarjeta.Tick += RocolaOsMiraTarjeta_Tick; }
            rocolaOsAdelanto.Empieza();
            rocolaOsMiraTarjeta.Start();
        }
        private void RocolaOsMiraTarjeta_Tick(object sender, EventArgs e)
        {
            if (reintentoCancion == null) { rocolaOsMiraTarjeta.Stop(); return; }   // (ya reintento, se salto o se cancelo)
            if (!rocolaOsAdelanto.Toca(SalidaNueva.Abierta && !SalidaNueva.Caida, Environment.TickCount64)) return;
            rocolaOsMiraTarjeta.Stop();
            RocolaOs.Apunta(SalidaNueva.NombreFuncion, "la tarjeta volvio: la cancion que esperaba sigue ya");
            ReintentoSalida_Tick(reintentoSalida, EventArgs.Empty);
        }
    }

    // EL HUECO DE SPOTIFY (fallas 7): cuando faltan datos a media cancion se rellenaba con ceros de golpe y se volvia a media onda (un chasquido).
    // Aqui: lo ultimo que llego baja en 5 ms (o, si ya se habia entregado, se sigue desde su ultima muestra bajando a cero) y lo que vuelve sube
    // en 5 ms. Sin huecos no toca ni una muestra. En el hilo del sonido: solo cuentas, sin pedir memoria.
    internal struct RocolaOsHuecoSuave
    {
        private bool enHueco;
        private int sube, cola;          // cuadros ya subidos (+1; 0 = no sube) y ya puestos de la cola que baja
        private float ultL, ultR;
        private bool pega;               // (la pausa del modo fiesta) lo que viene se pega a lo ultimo entregado, sin hueco: se cruzan en 5 ms
        internal void Pega() { if (!enHueco) { enHueco = true; pega = true; cola = int.MaxValue / 2; } }
        // d: la lectura entera (dos canales), con ceros desde el cuadro n; n: los cuadros que llegaron
        internal void Pasa(Span<float> d, int n, int hz)
        {
            int cuadros = d.Length / 2, r = Math.Max(1, hz / 200);
            if (pega && n == 0 && enHueco) { pega = false; cola = 0; }   // (no habia nada que pegar: lo ultimo baja en 5 ms, como en cualquier hueco)
            if (n > 0 && enHueco) { enHueco = false; sube = 1; }
            if (sube > 0)
            {
                for (int i = 0; i < n && sube > 0; i++)
                {
                    float g = sube / (float)(r + 1);
                    d[i * 2] *= g; d[i * 2 + 1] *= g;
                    if (pega) { d[i * 2] += ultL * (1f - g); d[i * 2 + 1] += ultR * (1f - g); }
                    if (++sube > r) { sube = 0; pega = false; }
                }
            }
            if (n >= cuadros) { if (n > 0) { ultL = d[n * 2 - 2]; ultR = d[n * 2 - 1]; } return; }
            if (!enHueco)
            {
                enHueco = true; sube = 0; cola = 0;
                if (n >= r)
                {   // lo que llego aun esta aqui: sus ultimos 5 ms bajan
                    for (int k = 0; k < r; k++) { float g = (r - 1 - k) / (float)r; int i = n - r + k; d[i * 2] *= g; d[i * 2 + 1] *= g; }
                    ultL = ultR = 0f; cola = r;
                }
                else if (n > 0) { ultL = d[n * 2 - 2]; ultR = d[n * 2 - 1]; }
            }
            for (int i = n; i < cuadros && cola < r; i++, cola++)
            {
                float g = 1f - (cola + 1) / (float)r;
                d[i * 2] = ultL * g; d[i * 2 + 1] = ultR * g;
            }
        }
    }
}
