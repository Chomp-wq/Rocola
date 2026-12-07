// «INTERPRETA» DE LO ESCRITO, ANTES Y EN OTRO HILO (la 53, B15; PLAN_53_MEMORIA.md). La busqueda con Spotify del buscador nuevo (RocolaOs.BuscadorEspera.cs) le pregunta
// al diccionario del motor (RocolaOsBuscador2.Interpreta: la biblioteca, el catalogo abierto de 226 000 nombres y lo aprendido de Spotify) que se le manda a Spotify, y
// eso corria en el hilo de la pantalla en el momento de posarse lo escrito, a veces esperando el cerrojo del indice que otro hilo tenia tomado. Interpreta ya guarda
// sus 16 ultimas respuestas (de la misma generacion de los indices): aqui se le pide ANTES, en un hilo aparte, para que al posarse ya este hecha y la pantalla solo la
// lea. NADA CAMBIA en lo que se pregunta ni cuando: el hilo de la pantalla sigue llamando a Interpreta en el mismo sitio y con lo mismo (si el hilo de aqui ya lo
// calculo, lo toma; si aun calcula, lo espera como mucho los 10 ms de siempre; si no, lo calcula como antes) y la pregunta a Spotify sale a los 400 ms de la ultima
// tecla con lo escrito ya corregido, como siempre. AL TECLEAR DEPRISA (g981, AlTeclearBusqueda): lo escrito se posa 220 ms despues de la ultima tecla; a los 150 ms
// sin otra tecla, este hilo interpreta lo escrito (las letras de en medio de una tanda no: solo la ultima). Una tecla tras una pausa (la que se posa en el acto: las
// flechas de la rocola) no espera nada: ahi no hay tiempo de adelantarse y sigue como antes (lo que se ve en ese mismo instante -todo de golpe de memoria o las
// casillas reservadas- depende de lo que diga Interpreta: sacarlo de ahi cambiaria lo que se ve unos cuadros). (Se probo tambien calcularlo en el hilo del catalogo
// al llegar la respuesta, antes del encargo a la pantalla: ese hilo va a nice 19 y con la maquina ocupada retrasaba la llegada; no se quedo.)
// El hilo es de un nivel normal (no de fondo: la pantalla puede esperarlo hasta 10 ms) y solo guarda el ultimo pedido.
using System;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsInterpretaFondo
    {
        internal const int QuietoMs = 150;   // cuanto tiene que llevar quieto lo escrito antes de interpretarlo (la posa es a los 220)
        private static readonly object cj = new object();
        private static string pedido; private static long pedidoMs;
        private static Thread hilo;
        internal static long Pedidos, Hechos;   // (las pruebas y la medida)

        // lo escrito acaba de cambiar (o la respuesta de Spotify llego): que se interprete cuando lleve QuietoMs quieto (0: ya)
        internal static void Pide(string escrito, int esperaMs)
        {
            if (escrito == null || !RocolaOs.Activo || !RocolaOsBuscador2.Activa || RocolaOsBuscador2.Local == null) return;
            string t = escrito.Trim();
            if (t.Length == 0) return;
            lock (cj)
            {
                pedido = t; pedidoMs = Environment.TickCount64 + Math.Max(0, esperaMs);
                Pedidos++;
                if (hilo == null) hilo = RocolaOs.Hilo("buscador-interpreta", ThreadPriority.Normal, Corre);
                Monitor.Pulse(cj);
            }
        }
        private static void Corre()
        {
            while (true)
            {
                string q;
                lock (cj)
                {
                    while (true)
                    {
                        if (pedido == null) { Monitor.Wait(cj); continue; }
                        long falta = pedidoMs - Environment.TickCount64;
                        if (falta > 0) { Monitor.Wait(cj, (int)Math.Min(falta, 1000)); continue; }   // (otra tecla mueve el plazo: se vuelve a mirar)
                        break;
                    }
                    q = pedido; pedido = null;
                }
                try { RocolaOsBuscador2.Interpreta(q); Interlocked.Increment(ref Hechos); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsBuscador2.Funcion, "interpretar de antemano", ex); }
            }
        }
    }

    public partial class Form1
    {
        // g981 (Form1.Biblioteca.cs, AlTeclearBusqueda): una tecla que NO se posa en el acto (ya = false): lo escrito se interpreta de antemano, a los 150 ms sin otra
        private void RocolaOsInterpretaAdelanta(bool ya)
        {
            if (ya || searchOverlay == null || !searchOverlay.Nuevo || !rocolaOsB2Listo) return;
            if (!RocolaOsSpotifyCatalogoVa && !RocolaOsSugerencias.Activa) return;   // (sin Spotify ni sugerencias nadie le pregunta a Interpreta)
            RocolaOsInterpretaFondo.Pide(searchOverlay.Escrito, RocolaOsInterpretaFondo.QuietoMs);
        }
    }
}
