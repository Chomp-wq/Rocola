// UN HILO QUE YA ESTA Y ESPERA, para los mandados chicos que la pantalla pide una y otra vez (la 67, tercera vuelta). Crear un hilo obliga a la pantalla a esperar a que arranque;
// despertar uno que espera, no. Cada HiloFijo lleva UN mandado a la vez (quien lo pide ya se cuida de no pedir otro mientras el suyo no acaba) y no comparte hilo con nadie: un
// disco que tarda no deja esperando a «rocola-vivo.txt» ni a las listas. Nace con el primer mandado, de fondo (nice 19) como los de RocolaOs.Hilo.
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    internal sealed class RocolaOsHiloFijo
    {
        private readonly string nombre; private readonly object cj = new object(); private readonly Queue<Action> cola = new Queue<Action>(); private Thread hilo;
        internal RocolaOsHiloFijo(string nombre) { this.nombre = nombre; }
        internal void Encarga(Action trabajo)
        {
            lock (cj) { if (hilo == null) hilo = RocolaOs.Hilo(nombre, Corre); cola.Enqueue(trabajo); Monitor.Pulse(cj); }   // (si el hilo no puede nacer, lanza y no deja nada en la cola)
        }
        private void Corre()
        {
            while (true)
            {
                Action t;
                lock (cj) { while (cola.Count == 0) Monitor.Wait(cj); t = cola.Dequeue(); }
                try { t(); } catch (Exception ex) { RocolaOs.Falla(nombre, "hacer el mandado", ex); }
            }
        }
    }
}
