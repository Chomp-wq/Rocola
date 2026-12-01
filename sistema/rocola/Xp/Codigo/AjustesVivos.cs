// CTRL+F3: DEPENDENCIAS VIVAS Y GUARDADO AL MOMENTO (A1 y A2, 13-10-2026).
//
// Peticion del usuario: «Haz A1 y A2» (AJUSTES_CTRL_F3_REVISION_MODEST_2026-10-13.md).
//
// A2. Lo tocado se guardaba al cerrar la ventana; si se iba la luz con ella abierta (en un bar pasa), se perdia.
//     Ahora se guarda en cuanto se deja quieto medio segundo, detras de la pantalla, por el mismo camino seguro
//     de siempre (EscribeSeguro). Al cerrar se guarda otra vez, como antes.
using System;
using System.Collections.Generic;
using System.Drawing;

namespace Rocola
{
    public partial class Form1
    {
        // Si ahora mismo se dibuja con tarjeta grafica.
        private bool HayTarjeta()
        {
#if ROCOLA_GPU
            return gpuEnabled;
#else
            return false;
#endif
        }
        // ------------------------------- A2: GUARDAR AL MOMENTO -------------------------------
        // Cada guardado lleva su turno. El que llega tarde (uno de detras que se adelanto otro mas nuevo, como el de
        // cerrar la ventana) no pisa al nuevo: se salta.
        // Estaticos: el candado existe aunque el formulario se arme sin constructor (pruebas), y hay un solo archivo.
        private static readonly object configEscribe = new object();
        private static long configTurno, configEscrito;
        private volatile string f3Guardado;  // confirmado por el escritor, nunca solo por haberlo encolado
        private string f3Visto;
        private int f3Guardando;             // como mucho un trabajo pendiente por ventana
        private volatile bool f3Reintenta;
        private int f3FalloTick;
        internal const int ConfigReintentoMs = 2000;

        private void EscribeConfigEnTurno(string texto, long turno)
        {
            lock (configEscribe)
            {
                if (turno <= configEscrito) return;
                EscribeSeguro(ConfigFile, texto);
                configEscrito = turno;
                f3Guardado = texto;   // tambien si lo guardo el cierre o SaveConfigPrefs, no solo el latido
            }
        }

        // En la primera apertura se parte de las preferencias cargadas. Reabrir no debe olvidar un fallo ni un
        // trabajo pendiente: se conserva lo confirmado por el escritor (incluidos los guardados al cerrar).
        private void EmpiezaGuardadoAlMomento()
        {
            try
            {
                f3Visto = TextoConfig();
                if (f3Guardado == null && !f3Reintenta) f3Guardado = f3Visto;
            }
            catch { f3Visto = null; }
        }

        // Cada medio segundo con la ventana abierta. Si los ajustes cambiaron y llevan medio segundo quietos (una barra que
        // se arrastra no escribe en cada paso), se guardan detras de la pantalla. Devuelve si mando guardar.
        private bool GuardaAlMomento()
        {
            string t;
            try { t = TextoConfig(); } catch { return false; }
            if (t == f3Guardado) { f3Visto = t; return false; }
            if (t != f3Visto) { f3Visto = t; return false; }   // aun se esta moviendo
            // Un fallo transitorio no confirma el texto. Reintentar desde el latido, con pausa y sin llenar la cola
            // ni dormir al escritor compartido con los otros datos de la Rocola.
            if (f3Reintenta && unchecked(Environment.TickCount - f3FalloTick) < ConfigReintentoMs) return false;
            if (System.Threading.Interlocked.CompareExchange(ref f3Guardando, 1, 0) != 0) return false;
            long turno = System.Threading.Interlocked.Increment(ref configTurno);
            GuardaDetras(delegate
            {
                try
                {
                    EscribeConfigEnTurno(t, turno);   // un turno antiguo se salta sin confirmar su texto
                    f3Reintenta = false;
                }
                catch { f3FalloTick = Environment.TickCount; f3Reintenta = true; }
                finally { System.Threading.Interlocked.Exchange(ref f3Guardando, 0); }
            });
            return true;
        }
    }
}
