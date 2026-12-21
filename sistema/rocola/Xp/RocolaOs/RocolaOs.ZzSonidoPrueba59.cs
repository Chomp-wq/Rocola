// LAS PRUEBAS DE LOS BUGS NUEVOS DEL SONIDO DE LA 59. Cada una dice BIEN o MAL en cada comprobacion y al final «N bien, M mal» (sale con 1 si hay
// alguna MAL).
//   rocola-xp --prueba-cadena-nueva pedidas     (sonido-1) si el dueno cambia un ajuste del billar que cambia la huella de la B, lo de la cola se
//                           vuelve a pedir a la medida y el repaso se vuelve a mirar; y sin cambiar nada no se pide dos veces. (Tarda unos 10 s.)
//   rocola-xp --prueba-cadena-nueva vivotono    (sonido-3) en la A, la medida en vivo de una que suena con el tono parejo o el DSEE (que van antes
//                           del medidor) no se guarda: se contarian dos veces; sin ellos, y en la B, se guarda como siempre.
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

            // ---------------- vivotono (sonido-3)
            private sealed class Suena : ISampleProvider   // un tono de 1 kHz y 31 s
            {
                private int c; private readonly int total;
                internal Suena(double seg) { total = (int)(seg * 44100); }
                public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
                public int Read(Span<float> d)
                {
                    int n = Math.Min(d.Length / 2, total - c);
                    for (int i = 0; i < n; i++, c++) d[2 * i] = d[2 * i + 1] = 0.2f * (float)Math.Sin(2 * Math.PI * 1000.0 * c / 44100.0);
                    return n * 2;
                }
            }
            private static bool SeGuarda(char cadena, bool tono, bool dsee)
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                RocolaOsReceta r = new RocolaOsReceta { Cadena = cadena, Ruta = "spotify:track:prueba59", Tasa = 44100, TonoDb = tono ? new float[] { 3, 2, 1, 0, 0, 0, 0, 0 } : null };
                ISampleProvider x = new Suena(31);
                RocolaOsArmada arm = new RocolaOsArmada { Receta = r, Sbr = dsee ? new SpectralTap(x) : null };
                arm.Vivo = new RocolaOsMedidorVivo(x);
                f.RocolaOsMedidaVivoPrepara(arm, r.Ruta, null, true);
                RocolaOsMedidaNueva m; while (RocolaOsMedidaTrabajo.Vivas.TryDequeue(out m)) { }
                float[] b = new float[8192]; while (arm.Vivo.Read(b, 0, b.Length) > 0) { }
                bool hay = false; while (RocolaOsMedidaTrabajo.Vivas.TryDequeue(out m)) hay |= m.Ruta == r.Ruta && m.Cadena == cadena;
                return hay;
            }
            internal static int VivoTono()
            {
                Si("la A sin tono ni agudos: la medida en vivo se guarda, como siempre", SeGuarda('A', false, false));
                Si("la A con el tono parejo: no se guarda (el tono va antes del medidor y la ganancia lo suma otra vez)", !SeGuarda('A', true, false));
                Si("la A con el DSEE de los agudos: no se guarda", !SeGuarda('A', false, true));
                Si("la B con el tono (va despues del medidor): se guarda, como siempre", SeGuarda('B', true, false));
                return Fin();
            }
        }
    }
}
