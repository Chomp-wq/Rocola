// rocola-xp --prueba-hilo-fijo: EL HILO QUE ESPERA (RocolaOs.HiloFijo.cs) y lo que Ctrl+F3 -> Actualizar lee de fondo con el (RocolaOs.Actualiza.cs). Pide ROCOLA_DATOS,
// ROCOLA_RUN y ROCOLA_DISCO. Un disco que no contesta se imita con una tuberia sin nadie que escriba: abrirla se queda esperando.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsHiloFijoPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-hilo-fijo", a => Corre()); }
        [DllImport("libc", EntryPoint = "mkfifo", CharSet = CharSet.Ansi)] private static extern int Tuberia(string ruta, uint modo);
        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static bool Espera(Func<bool> si, int ms) { Stopwatch r = Stopwatch.StartNew(); while (!si()) { if (r.ElapsedMilliseconds > ms) return false; Thread.Sleep(20); } return true; }

        private static int Corre()
        {
            // 1. los mandados: en orden, todos en el mismo hilo, y uno que lanza no se lleva a los demas
            RocolaOsHiloFijo h = new RocolaOsHiloFijo("prueba-hilo-fijo"); int hechos = 0, orden = 0; int[] quien = new int[200];
            for (int i = 0; i < 200; i++)
            {
                int k = i;
                h.Encarga(delegate { quien[k] = Environment.CurrentManagedThreadId; if (k == orden) orden++; Interlocked.Increment(ref hechos); if (k % 7 == 0) throw new IOException("a proposito"); });
            }
            Si("200 mandados, 29 que lanzan: se hacen todos", Espera(() => Volatile.Read(ref hechos) == 200, 5000));
            Si("en orden y en un solo hilo", orden == 200 && Array.TrueForAll(quien, q => q == quien[0]));
            // 2. dos a la vez desde ocho hilos
            hechos = 0; Thread[] t = new Thread[8];
            for (int i = 0; i < t.Length; i++) { t[i] = new Thread(() => { for (int k = 0; k < 2000; k++) h.Encarga(delegate { Interlocked.Increment(ref hechos); }); }); t[i].Start(); }
            foreach (Thread x in t) x.Join();
            Si("ocho hilos pidiendo a la vez: 16000 de 16000", Espera(() => Volatile.Read(ref hechos) == 16000, 5000));
            // 3. sistema.txt en un disco que no contesta: «Lo ultimo» de la bitacora, que esta en otro disco, sigue al dia
            string osd = Path.Combine(Form1.RocolaOsActualiza.Disco, "rocola-os"), st = Path.Combine(osd, "sistema.txt"), bit = Form1.RocolaOsActualiza.ArchivoBitacora;
            Directory.CreateDirectory(osd); File.WriteAllText(st, ""); File.WriteAllText(bit, "2026-12-30 10:00:00 sistema: el primero\n");
            Form1.RocolaOsActualiza.UltimoSuceso("7"); int antes = Form1.RocolaOsActualiza.Bitacora(4).Count;
            File.Delete(st); bool hay = Tuberia(st, 0x180) == 0; Thread.Sleep(2200);
            Form1.RocolaOsActualiza.UltimoSuceso("7"); Thread.Sleep(200);   // (este se queda esperando a la tuberia)
            File.AppendAllText(bit, "2026-12-30 10:00:05 sistema: el segundo\n");
            Stopwatch r = Stopwatch.StartNew(); bool vio = Espera(() => Form1.RocolaOsActualiza.Bitacora(4).Count == antes + 1, 6000);
            Si("con sistema.txt atorado, la bitacora se pone al dia" + (vio ? " en " + r.ElapsedMilliseconds + " ms" : ": 6 segundos y sigue la vieja"), hay && antes == 1 && vio);
            // 4. y cuando el disco contesta, sistema.txt tambien
            using (Process p = Process.Start(new ProcessStartInfo("/bin/sh", "-c \"echo > '" + st + "'\""))) p.WaitForExit(5000);
            File.Delete(st); File.WriteAllText(st, DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " el sistema 7 quedo bien\n");
            Si("el disco vuelve: lo de sistema.txt se lee otra vez", Espera(() => { var s = Form1.RocolaOsActualiza.UltimoSuceso("7"); return s != null && s.Bien; }, 8000));
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
