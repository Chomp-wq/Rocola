// (la 59, celular nuevo) LA MISMA ORDEN NO SE HACE DOS VECES. La pagina le pone a cada toque un numero (tq) y, si se pierde la respuesta, la
// vuelve a mandar con el MISMO: durante 60 s la rocola contesta lo mismo sin poner, saltar, quitar, mover ni meter el disco otra vez. El
// numero vale solo para ese telefono y esa ruta. Sin tq (la pagina de antes) o sin celular_nuevo, como siempre. Solo en memoria: si la
// rocola se reabre justo entre hacer la orden y contestarla, y la pagina la reenvia 1.5 s despues y ya la alcanza, se haria otra vez
// (ventana muy corta; nadie paga de mas, lo del telefono crea y gasta su propio credito).
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsC59Repetida
    {
        internal const int Dura = 60000;
        private sealed class E { internal long Desde; internal bool Listo; internal int Codigo; internal string Cuerpo, Mal; }
        private static readonly Dictionary<string, E> hechas = new Dictionary<string, E>(StringComparer.Ordinal);

        internal delegate string Hace(out int codigo, out string mal, out Action despues);

        // quien: el telefono. Repetida: lo guardado y despues = null. Un «demasiado rapido» (429) no se guarda: no se hizo nada.
        internal static string Una(string quien, string ruta, string tq, long ahora, Hace hace, out int codigo, out string mal, out Action despues)
        {
            despues = null;
            if (string.IsNullOrEmpty(tq) || tq.Length > 40) return hace(out codigo, out mal, out despues);
            string k = quien + "|" + ruta + "|" + tq;
            E e;
            lock (hechas)
            {
                if (!hechas.TryGetValue(k, out e) || (e.Listo && ahora - e.Desde >= Dura))
                {
                    if (hechas.Count >= 64) Limpia(ahora);
                    e = new E { Desde = ahora }; hechas[k] = e;
                }
                else
                {
                    // la primera aun va en camino (la rocola contesta en 4 s o menos)
                    while (!e.Listo && Monitor.Wait(hechas, 6000)) { }
                    codigo = e.Listo ? e.Codigo : 503; mal = e.Listo ? e.Mal : "La rocola no contesta.";
                    return e.Listo ? e.Cuerpo : null;
                }
            }
            string c = null; codigo = 503; mal = "La rocola no contesta.";
            try { c = hace(out codigo, out mal, out despues); }
            finally
            {
                lock (hechas)
                {
                    e.Codigo = codigo; e.Mal = mal; e.Cuerpo = c; e.Listo = true;
                    if (codigo == 429) hechas.Remove(k);
                    Monitor.PulseAll(hechas);
                }
            }
            return c;
        }
        private static void Limpia(long ahora)
        {
            List<string> viejas = new List<string>();
            foreach (KeyValuePair<string, E> x in hechas) if (x.Value.Listo && ahora - x.Value.Desde >= Dura) viejas.Add(x.Key);
            foreach (string k in viejas) hechas.Remove(k);
            if (hechas.Count >= 256) hechas.Clear();   // (con tope: hasta 5 telefonos y 5 ordenes por segundo)
        }
    }
}
