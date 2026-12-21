// LAS PRUEBAS DE LOS BUGS NUEVOS DEL SONIDO DE LA 59. Cada una dice BIEN o MAL en cada comprobacion y al final «N bien, M mal» (sale con 1 si hay
// alguna MAL).
//   rocola-xp --prueba-cadena-nueva pedidas     (sonido-1) si el dueno cambia un ajuste del billar que cambia la huella de la B, lo de la cola se
//                           vuelve a pedir a la medida y el repaso se vuelve a mirar; y sin cambiar nada no se pide dos veces. (Tarda unos 10 s.)
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsSonidoPrueba59
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
            private static int Fin() { Console.WriteLine(bien + " bien, " + mal + " mal"); return mal == 0 ? 0 : 1; }

            // ---------------- pedidas (sonido-1)
            internal static int Pedidas()
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));   // (sin construir: solo lo que mira el latido de la medida)
                Unsafe.AsRef(in f.queue) = new List<PlayItem>();
                Unsafe.AsRef(in f.searchIndex) = new List<SearchItem>();
                Unsafe.AsRef(in f.rocolaOsMedidaPedidas) = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                bool antesB = localAuto, antesP = RocolaOsMedidaTrabajo.Pedida;
                try
                {
                    localAuto = true; RocolaOsMedidaTrabajo.Pedida = true; RocolaOsTecnicas.ForzarMono = false;
                    if (!RocolaOsMedidaTabla.Cargada) RocolaOsMedidaTabla.Carga();
                    // la lista del repaso, ya mirada (como despues de un rato prendida): el latido no la rehace
                    f.rocolaOsMedidaTrabajaba = true; f.rocolaOsMedidaCuenta = 0; f.rocolaOsMedidaCadena = 'B'; f.rocolaOsMedidaFotoMs = Environment.TickCount64;
                    f.rocolaOsMedidaUltima = new List<RocolaOsMedidaTrabajo.Pedido> { new RocolaOsMedidaTrabajo.Pedido { Ruta = "/no/esta/otra.mp3", Cadena = 'B' } };
                    f.queue.Add(new PlayItem { Song = new Track { Path = "/no/esta/ebrio.mp3" } });
                    int q0 = RocolaOsMedidaTrabajo.EnCola;
                    string h0 = RocolaOsCadenaB.HuellaAhora;
                    f.RocolaOsLatidoMedida();
                    Si("la de la cola sin medida se pide", RocolaOsMedidaTrabajo.EnCola == q0 + 1);
                    Late(f, 4500, null);
                    Si("sin cambiar nada no se vuelve a pedir", RocolaOsMedidaTrabajo.EnCola == q0 + 1);
                    Si("sin cambiar nada el repaso no se vuelve a mirar", RocolaOsMedidaTrabajo.Pendientes == 0);
                    RocolaOsTecnicas.ForzarMono = true;   // el dueno enciende la tecnica 3
                    Late(f, 8000, delegate { return RocolaOsMedidaTrabajo.EnCola > q0 + 1 && RocolaOsMedidaTrabajo.Pendientes > 0; });
                    Si("la huella de la B cambio con la tecnica 3", RocolaOsCadenaB.HuellaAhora != h0);
                    Si("con otra huella, la de la cola se pide otra vez", RocolaOsMedidaTrabajo.EnCola == q0 + 2);
                    Si("con otra huella, el repaso se vuelve a mirar", RocolaOsMedidaTrabajo.Pendientes == 1);
                    Late(f, 4500, null);
                    Si("y solo una vez", RocolaOsMedidaTrabajo.EnCola == q0 + 2);
                }
                finally { localAuto = antesB; RocolaOsMedidaTrabajo.Pedida = antesP; RocolaOsTecnicas.ForzarMono = null; }
                return Fin();
            }
            private static void Late(Form1 f, int ms, Func<bool> ya)
            {
                long fin = Environment.TickCount64 + ms;
                while (Environment.TickCount64 < fin) { Thread.Sleep(500); f.RocolaOsLatidoMedida(); if (ya != null && ya()) return; }
            }
        }
    }
}
