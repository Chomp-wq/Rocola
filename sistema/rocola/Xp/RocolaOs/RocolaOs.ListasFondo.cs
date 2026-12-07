// UN HILO DE FONDO PARA ARMAR LAS LISTAS DE LA BIBLIOTECA ENTERA (la 53, Q2). Despues de cada armado de la biblioteca, el repaso de la medida, el de las
// copias repetidas y el de las letras y los huecos de los MP3 necesitan cada uno su lista de las ~118 000 canciones. ANTES las armaba el hilo de la pantalla
// (un latido de 1 s cada una: un conjunto de hash, un orden de dos millones de comparaciones y 118 000 objetos; 120-200 ms cada una en la maquina de pruebas, el
// triple en el A4, ~40 MB en total, la mitad en el monton de objetos grandes). AHORA la pantalla solo toma la foto barata (searchIndex.ToArray(): ~1 MB, un
// milisegundo) y este hilo (nice 19, «listas-fondo») arma las mismas listas, en el mismo orden, y se las da a quien las repasa.
// Los trabajos van por clave («medida», «copias», «letras», «huecos»): uno de cada clase a la vez (el latido no pide otro mientras el suyo no acaba) y, si por
// lo que sea llegara otro con la misma clave antes de empezar el anterior, gana el ultimo.
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsListasFondo
    {
        private static readonly object cerrojo = new object();
        private static readonly Dictionary<string, Action> pendientes = new Dictionary<string, Action>(StringComparer.Ordinal);
        private static readonly List<string> orden = new List<string>();
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static Thread hilo;
        // (la 53, Q5) LA PASADA «POR SI ACASO» de los cuatro repasos (la medida, las copias, las letras y los huecos de los MP3: un stat de las 118 000 canciones cada
        // uno, ~470 000 por hora en un NTFS con la memoria al 97 %): ahora cada 24 horas. Lo que entra nuevo lo ve el armado de la biblioteca (cambia la cuenta) y
        // lo que suena o espera en la cola se mide al pedirlo (RocolaOsMedidaMira, con el sello del archivo): lo unico que tarda hasta un dia es un archivo cambiado
        // a mano sin que nadie lo pida ni la biblioteca se vuelva a armar.
        internal const long PasadaCadaMs = 24L * 3600000L;
        internal static long Hechos;   // (para las pruebas y rocola-vivo)
        internal static void Encarga(string clave, Action trabajo)
        {
            lock (cerrojo)
            {
                if (!pendientes.ContainsKey(clave)) orden.Add(clave);
                pendientes[clave] = trabajo;
                if (hilo == null) hilo = RocolaOs.Hilo("listas-fondo", Corre);
            }
            despierta.Set();
        }
        private static void Corre()
        {
            while (true)
            {
                despierta.WaitOne();
                while (true)
                {
                    string clave; Action t;
                    lock (cerrojo)
                    {
                        if (orden.Count == 0) break;
                        clave = orden[0]; orden.RemoveAt(0);
                        t = pendientes[clave]; pendientes.Remove(clave);
                    }
                    try { t(); Interlocked.Increment(ref Hechos); }
                    catch (Exception ex) { RocolaOs.Falla("listas-fondo", "armar la lista «" + clave + "»", ex); }
                }
            }
        }
    }
}
