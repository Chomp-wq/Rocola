// (la 59, rend-pantalla-1) GUARDAR SIN QUE LA PANTALLA ESPERE AL DISCO. La pantalla arma el texto y este escribe en un hilo de fondo (por la
// cola de XP: WaitDataWrites la espera al cerrar). Por cada archivo hay un numero de version: solo vale el ultimo guardado encargado (un texto
// viejo que siga en la cola no puede pisar al nuevo ni al que se escribio directo al cerrar). Sin rocola (pruebas, o al cerrar) se escribe aqui.
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsEscribeDetras
    {
        private sealed class DeRuta { internal readonly object Cerrojo = new object(); internal long Ver; }
        private static readonly Dictionary<string, DeRuta> rutas = new Dictionary<string, DeRuta>(StringComparer.Ordinal);
        // (solo pruebas) se llama en el hilo que escribe, antes de escribir
        internal static Action<string> AntesPrueba;

        // cola: la de la rocola (RocolaOsGuardaDetras: escribe detras) o null (escribe ya). falla: se llama sin ningun cerrojo de aqui tomado
        internal static void Guarda(Action<Action> cola, string ruta, Action escribe, Action<Exception> falla)
        {
            DeRuta d; long ver;
            lock (rutas)
            {
                if (!rutas.TryGetValue(ruta, out d)) rutas[ruta] = d = new DeRuta();
                ver = ++d.Ver;
            }
            Action trabajo = delegate
            {
                try
                {
                    lock (d.Cerrojo)
                    {
                        lock (rutas) if (ver != d.Ver) return;
                        AntesPrueba?.Invoke(ruta);
                        escribe();
                    }
                }
                catch (Exception ex) { falla(ex); }
            };
            if (cola == null) trabajo(); else cola(trabajo);
        }
    }
}
