// `rocola-xp --prueba-vigia-ligero [PARADAS]` (la 60, 24-12-2026; RocolaOs.VigiaLigero.cs): el vigia sin toques contra el de los toques de XP,
// los dos a la vez sobre el mismo bucle de la pantalla (sin rocola: solo PantallaRocola.Corre, con un reloj de 42 ms y el «dibujo» esperando de 8
// en 8 ms, como en el bar). Un hilo encarga paradas de largo al azar (20 a 700 ms), solas y en racimos, dentro de un encargo, de un reloj y del
// dibujo. Tiene que salir: ninguna parada que viera el toque se pierde, ninguna inventada, lo que dura (igual o hasta 60 ms mas: el toque la
// cuenta desde que llega), el mismo «que hacia», y una larga dice «(y sigue parada)» antes de acabar. No necesita ROCOLA_OS ni datos.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsVigiaLigeroPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-vigia-ligero", Corre); }   // (con hilos: espera al reloj)

        private const int Umbral = 150, Sigue = 1000;
        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private struct Vista { internal long Fin; internal int Ms; internal string Que; }

        private static int Corre(string[] a)
        {
            int cuantas = 40; if (a.Length > 0) int.TryParse(a[a.Length - 1], out cuantas); if (cuantas < 1) cuantas = 40;
            List<Vista> toque = new List<Vista>(), ligero = new List<Vista>(), hechas = new List<Vista>();
            bool fin = false; int enDibujo = 0, enReloj = 0;
            long despiertosToque = 0;

            // el de los toques (el Bucle de VigiaPantalla, sin la rocola)
            Thread viejo = new Thread((ThreadStart)delegate
            {
                ManualResetEvent atendido = new ManualResetEvent(false); Action t = delegate { atendido.Set(); };
                while (!Volatile.Read(ref fin))
                {
                    Thread.Sleep(25); atendido.Reset(); long t0 = Environment.TickCount64; string que = null; bool dicho = false; despiertosToque++;
                    PantallaRocola.Encola(null, t);
                    while (!atendido.WaitOne(25))
                    {
                        if (Volatile.Read(ref fin)) return;
                        int lleva = (int)(Environment.TickCount64 - t0);
                        if (que == null && lleva >= Umbral) que = VigiaPantalla.QueHace(lleva);
                        if (!dicho && lleva >= Sigue) { dicho = true; Mete(toque, lleva, que + " (y sigue parada)"); }
                    }
                    int total = (int)(Environment.TickCount64 - t0);
                    if (total >= Umbral) Mete(toque, total, que ?? VigiaPantalla.QueHace(total));
                }
            });
            Thread nuevo = new Thread((ThreadStart)delegate
            { RocolaOsVigiaLigero.Vigila(delegate { return true; }, Umbral, Sigue, delegate (int ms, string que) { Mete(ligero, ms, que); }, delegate { return Volatile.Read(ref fin); }); });

            EventHandler dibuja = delegate
            {
                while (!Volatile.Read(ref fin) && !PantallaRocola.HayPendientes)
                {
                    int d = Interlocked.Exchange(ref enDibujo, 0);
                    if (d > 0) { Para(hechas, "el dibujo " + d, d); continue; }
                    PantallaRocola.EsperaPendientes(8);
                }
            };
            Reloj r = new Reloj("prueba-vigia-ligero", null); r.Interval = 42;
            r.Tick += delegate { int d = Interlocked.Exchange(ref enReloj, 0); if (d > 0) Para(hechas, "un reloj " + d, d); };
            Thread manda = new Thread((ThreadStart)delegate
            {
                Random x = new Random(60); Thread.Sleep(600);
                for (int i = 0; i < cuantas; i++)
                {
                    int d = x.Next(20, 700);
                    if (i % 4 == 0) Interlocked.Exchange(ref enDibujo, d);
                    else if (i % 4 == 1) Interlocked.Exchange(ref enReloj, d);
                    else if (i % 4 == 2) PantallaRocola.Encola(null, delegate { Para(hechas, "un encargo " + d, d); });
                    else for (int k = 0; k < 3; k++) { int e = d / 3; PantallaRocola.Encola(null, delegate { Para(hechas, "un racimo " + e, e); }); }   // (tres seguidos en la cola)
                    Thread.Sleep(d + 260 + x.Next(0, 60));
                }
                PantallaRocola.Encola(null, delegate { Para(hechas, "una larga", 1700); });
                Thread.Sleep(2300);
                Volatile.Write(ref fin, true); PantallaRocola.Despierta();
            });
            foreach (Thread h in new Thread[] { viejo, nuevo, manda }) { h.IsBackground = true; h.Start(); }
            r.Start(); PantallaRocola.Libre += dibuja;
            try { PantallaRocola.Corre(delegate { return !Volatile.Read(ref fin); }); } finally { PantallaRocola.Libre -= dibuja; r.Stop(); }
            nuevo.Join(1000); viejo.Join(1000); PantallaRocola.MideParadas(0, null);

            int perdidas = 0, inventadas = 0, distintas = 0, masLargas = 0, peor = 0, comunes = 0, sigueT = 0, sigueL = 0;
            List<Vista> t2 = SinSigue(toque, ref sigueT), l2 = SinSigue(ligero, ref sigueL);
            foreach (Vista v in t2)
            {
                bool hay = false;
                foreach (Vista w in l2)
                {
                    if (Math.Abs(w.Fin - v.Fin) > 220) continue;   // (el ligero la cuenta hasta 100 ms despues de que acabo)
                    hay = true; comunes++;
                    int dif = w.Ms - v.Ms; if (Math.Abs(dif) > Math.Abs(peor)) peor = dif;
                    if (dif < -20 || dif > 60) { masLargas++; Console.WriteLine("      dura distinto: toque " + v.Ms + " [" + v.Que + "], ligero " + w.Ms + " [" + w.Que + "]"); }
                    if (Nombre(w.Que) != Nombre(v.Que)) { distintas++; Console.WriteLine("      distinta: toque [" + v.Que + "], ligero [" + w.Que + "]"); }
                    break;
                }
                if (!hay) { perdidas++; Console.WriteLine("      perdida: " + v.Ms + " " + v.Que); }
            }
            foreach (Vista w in l2)
            {
                bool hay = false; foreach (Vista h in hechas) if (w.Fin - h.Fin >= -30 && w.Fin - h.Fin < 220) hay = true;
                if (!hay) { inventadas++; Console.WriteLine("      inventada: " + w.Ms + " " + w.Que); }
            }
            Console.WriteLine("paradas hechas " + hechas.Count + "; vistas de " + Umbral + " ms o mas: con toques " + t2.Count + ", sin toques " + l2.Count + "; comunes " + comunes + "; la mayor diferencia " + peor + " ms");
            Si("el de los toques vio alguna", t2.Count > 0);
            Si("ninguna parada que viera el toque se pierde", perdidas == 0);
            Si("ninguna inventada", inventadas == 0);
            Si("duran lo mismo (hasta 60 ms mas)", masLargas == 0);
            Si("dicen que hacia la pantalla igual", distintas == 0);
            Si("la larga dice que sigue parada, una vez cada uno", sigueT == 1 && sigueL == 1);
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static void Para(List<Vista> hechas, string que, int ms)
        { VigiaPantalla.Hace(que); Thread.Sleep(ms); Mete(hechas, ms, que); }
        private static void Mete(List<Vista> l, int ms, string que) { Vista v; v.Fin = Environment.TickCount64; v.Ms = ms; v.Que = que; lock (l) l.Add(v); }
        private static List<Vista> SinSigue(List<Vista> l, ref int cuantas)
        { List<Vista> r = new List<Vista>(); lock (l) foreach (Vista v in l) if (v.Que.EndsWith("(y sigue parada)", StringComparison.Ordinal)) cuantas++; else r.Add(v); return r; }
        private static string Nombre(string q) { int i = q.IndexOf(" (empezo", StringComparison.Ordinal); return i > 0 ? q.Substring(0, i) : q; }
    }
}
