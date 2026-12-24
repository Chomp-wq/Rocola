// EL VIGIA DE LA PANTALLA, SIN TOQUES (24-12-2026). El de XP (Codigo/MedidasBitacora.cs, VigiaPantalla) le manda a la pantalla un encargo cada
// 25 ms y espera a que lo atienda: su hilo despierta unas 90 veces por segundo y la pantalla 40 mas, toda la noche, para apuntar las raras veces
// en que tarda 150 ms o mas. Era el hilo de fondo que mas trabajaba con la rocola quieta. Aqui la pantalla lleva sola la hora hasta la que esta
// al dia (Nativo/PantallaRocola.cs, «al dia») y este hilo solo la mira diez veces por segundo:
//   - una parada que ya acabo la deja apuntada la pantalla, con lo que duro de verdad y lo que hacia (ninguna se escapa por caer entre dos
//     miradas, y dura lo que duro: el toque la contaba desde que llegaba, hasta 25 ms de menos);
//   - una que sigue se ve desde aqui: a los 150 ms se apunta que hacia y a los 10 s se dice «(y sigue parada)», como el de antes.
// Los renglones, los umbrales y quien los escribe (ApuntaParada) son los mismos. Sin Rocola OS, el vigia de XP.
// Lo llama el hilo del vigia (gancho g2750). Prueba: rocola-xp --prueba-vigia-ligero (RocolaOs.VigiaLigeroPrueba.cs).
using System;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsVigiaLigero
    {
        internal const int MiraMs = 100;
        // true si se encargo el (y ya acabo: la rocola se cierra); false: sigue el de XP
        internal static bool Corre(Form1 pantalla, int umbral, Action<int, string> avisa, Func<bool> parar)
        {
            if (!RocolaOs.Activo) return false;
            Vigila(delegate { return !pantalla.IsDisposed && pantalla.IsHandleCreated; }, umbral, VigiaPantalla.SigueParadaMs, avisa, parar);
            return true;
        }
        internal static void Vigila(Func<bool> hayVentana, int umbral, int sigueMs, Action<int, string> avisa, Func<bool> parar)
        {
            string que = null; bool midiendo = false, dichoQueSigue = false;
            while (!parar())
            {
                Thread.Sleep(MiraMs);
                if (parar()) break;
                try { if (!hayVentana()) continue; } catch { continue; }
                if (!midiendo) { midiendo = true; PantallaRocola.MideParadas(umbral, VigiaPantalla.QueHace); continue; }   // (desde que hay ventana, como los toques)
                PantallaRocola.Parada p = PantallaRocola.RecogeParada();
                if (p != null)
                {
                    try { avisa(p.Ms, que ?? p.Que); } catch { }   // (lo que hacia cuando se paro, si se alcanzo a ver desde aqui)
                    que = null; dichoQueSigue = false; continue;
                }
                int lleva = PantallaRocola.LlevaParada;
                if (lleva < umbral) { que = null; dichoQueSigue = false; continue; }
                if (que == null) que = VigiaPantalla.QueHace(lleva);
                if (!dichoQueSigue && lleva >= sigueMs) { dichoQueSigue = true; try { avisa(lleva, que + " (y sigue parada)"); } catch { } }
            }
        }
    }
}
