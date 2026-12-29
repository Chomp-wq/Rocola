// rocola-xp --prueba-tono68 [renglones] (la 68): la tabla del tono.
//   - El lector nuevo (sin partir renglones) acepta los mismos renglones y con los mismos numeros que el de antes, con renglones raros (\r\n, cortados, campos de mas,
//     repetidos, NaN, uno mas largo que el bloque, caracteres con acentos); y se apunta cuanta memoria pide cada uno.
//   - La suma llevada al dia da el mismo objetivo, bit a bit, que recorrer toda la tabla, al leerla y despues de guardar canciones nuevas y cambiadas.
//   - Adelanta, con la tecnica encendida, deja la tabla leida; mientras la lee un hilo de fondo va a la prioridad del programa y despues vuelve a la suya.
//   - Con la maquina ocupada (2 hilos sin parar por procesador), quien la pide a media lectura espera poco: se compara con «como antes» (sin subir la prioridad).
// Pide ROCOLA_DATOS (una carpeta vacia).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsTono68Prueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-tono68", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static float Azar(Random r)
        {
            int k = r.Next(20);
            if (k == 0) return 0f;
            if (k == 1) return (float)((r.NextDouble() - 0.5) * 0.4);   // (cerca de 0 dB)
            return (float)(-80.0 + r.NextDouble() * 100.0);
        }
        private static string Datos(Random r)
        {
            StringBuilder sb = new StringBuilder();
            for (int b = 0; b < 8; b++) { if (b > 0) sb.Append(';'); sb.Append(Azar(r).ToString("0.0", CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }
        private static bool Iguales(float[] a, float[] b)
        {
            if (a == null || b == null) return a == null && b == null;
            for (int i = 0; i < 8; i++) if (BitConverter.SingleToInt32Bits(a[i]) != BitConverter.SingleToInt32Bits(b[i])) return false;
            return true;
        }

        // un hilo de fondo (nice 10) la lee y, ya leyendo, este (el que hace de pantalla) pide una cancion: cuanto espera y con que prioridad se leyo
        private static double PideALaMitad(bool comoAntes, out int leyendo, out int despues, out int suya)
        {
            RocolaOsTonoTabla.Reinicia();
            ManualResetEventSlim empezo = new ManualResetEventSlim(false);
            int n1 = int.MinValue, n2 = int.MinValue, n0 = int.MinValue;
            RocolaOsTonoTabla.SinSubir = comoAntes;
            RocolaOsTonoTabla.AlLeer = delegate { n1 = PrioridadHilo.NiceDelHilo(PrioridadHilo.Este()); empezo.Set(); };
            Thread fondo = RocolaOs.Hilo("prueba-tono", delegate { n0 = PrioridadHilo.NiceDelHilo(PrioridadHilo.Este()); RocolaOsTonoTabla.Adelanta(); n2 = PrioridadHilo.NiceDelHilo(PrioridadHilo.Este()); });
            empezo.Wait(20000);
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            RocolaOsTonoTabla.De("/x/sin-fin.mp3");
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            fondo.Join(60000);
            RocolaOsTonoTabla.AlLeer = null; RocolaOsTonoTabla.SinSubir = false;
            leyendo = n1; despues = n2; suya = n0; return ms;
        }
        private static void Prioridad(int cuantas)
        {
            int normal = PrioridadHilo.Nice(ThreadPriority.Normal), leyendo, despues, suya;
            PideALaMitad(false, out leyendo, out despues, out suya);
            Si("el hilo de fondo (nice " + suya + ") la lee a nice " + leyendo + " (el del programa: " + normal + ") y vuelve a " + despues, suya > normal && leyendo == normal && despues == suya);
            Si("queda leida por el adelanto (" + RocolaOsTonoTabla.Cargados + ")", RocolaOsTonoTabla.Cargados == cuantas);
            bool sigue = true;
            Thread[] carga = new Thread[2 * Environment.ProcessorCount];
            for (int i = 0; i < carga.Length; i++) { carga[i] = new Thread(delegate () { while (Volatile.Read(ref sigue)) { } }) { IsBackground = true }; carga[i].Start(); }
            double antes, ahora;
            try
            {
                antes = PideALaMitad(true, out leyendo, out despues, out suya);
                ahora = PideALaMitad(false, out leyendo, out despues, out suya);
            }
            finally { Volatile.Write(ref sigue, false); foreach (Thread t in carga) t.Join(); }
            Console.WriteLine("con la maquina ocupada, pedirla a media lectura espera: como antes " + antes.ToString("0", CultureInfo.InvariantCulture) + " ms, ahora " + ahora.ToString("0", CultureInfo.InvariantCulture) + " ms");
            Si("ahora espera menos de la mitad y menos de 3 s", ahora < antes / 2 && ahora < 3000);
        }

        private static int Corre(string[] a)
        {
            int n = a.Length > 1 ? int.Parse(a[1], CultureInfo.InvariantCulture) : 38000;
            Random r = new Random(68);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                string ruta = "/musica/Artista " + (i % 700) + " - Canción número " + (i % (n - n / 20)) + ".mp3";   // (una de cada 20 repetida: manda la ultima)
                sb.Append(ruta).Append('\t').Append(100000 + i).Append('\t').Append(639000000000000000L + i).Append('\t').Append(639000000000000000L + 2 * i).Append('\t').Append(Datos(r));
                int k = r.Next(400);
                if (k == 1) sb.Append("\textra\tmas");
                sb.Append(k == 2 ? "\r\n" : k == 3 ? "\r" : "\n");
                if (k == 4) sb.Append("corta\t1\t2\n");
                if (k == 5) sb.Append("\n");
                if (k == 6) sb.Append("/x/nan.mp3\t1\t2\t3\tNaN;1;1;1;1;1;1;1\n");
                if (k == 7) sb.Append("/x/nueve.mp3\t1\t2\t3\t1;1;1;1;1;1;1;1;1\n");
                if (k == 8) sb.Append("/x/malo.mp3\tz\t2\t3\t1;1;1;1;1;1;1;1\n");
            }
            sb.Append("/x/").Append(new string('a', 40000)).Append(".mp3\t1\t2\t3\t-1.0;-2.0;-3.0;-4.0;-5.0;-6.0;-7.0;-8.0\n");
            sb.Append("/x/sin-fin.mp3\t1\t2\t3\t-1.0;-2.0;-3.0;-4.0;-5.0;-6.0;-7.0;-8.0");   // (el ultimo, sin fin de renglon)
            File.WriteAllText(RocolaOsTonoTabla.RutaArchivo, sb.ToString(), new UTF8Encoding(true));

            long pideAntes; List<string> antes = RocolaOsTonoTabla.VolcadoDeAntes(out pideAntes);
            RocolaOsTecnicas.ForzarTono = true;
            RocolaOsTonoTabla.Reinicia();
            long m0 = GC.GetAllocatedBytesForCurrentThread(); int g0 = GC.CollectionCount(0); long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            RocolaOsTonoTabla.Adelanta();
            Si("con la tecnica encendida, Adelanta deja la tabla leida", RocolaOsTonoTabla.Cargados > 0);
            int cuantas = RocolaOsTonoTabla.Cuantas;
            long pide = GC.GetAllocatedBytesForCurrentThread() - m0;
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            List<string> ahora = RocolaOsTonoTabla.Volcado();
            bool mismas = antes.Count == ahora.Count;
            for (int i = 0; mismas && i < antes.Count; i++) mismas = antes[i] == ahora[i];
            Si("los mismos " + cuantas + " renglones, con los mismos numeros, que partiendolos (antes " + antes.Count + ")", mismas);
            Console.WriteLine("memoria pedida al leer: antes " + (pideAntes >> 10) + " KB, ahora " + (pide >> 10) + " KB; " + ms.ToString("0", CultureInfo.InvariantCulture) + " ms, " + (GC.CollectionCount(0) - g0) + " limpiezas");
            Si("pide menos de la mitad", pide * 2 < pideAntes);
            Prioridad(cuantas);

            Si("al leerla: el objetivo de la suma, bit a bit el de recorrer la tabla", Iguales(RocolaOsTonoTabla.Objetivo(), RocolaOsTonoTabla.ObjetivoEntero()) && RocolaOsTonoTabla.Objetivo() != null);
            // canciones nuevas y cambiadas (con archivos de verdad: Guarda mira su sello)
            string dir = Path.Combine(Path.GetDirectoryName(RocolaOsTonoTabla.RutaArchivo), "tono68-canciones"); Directory.CreateDirectory(dir);
            int distintas = 0;
            for (int i = 0; i < 2000; i++)
            {
                string f = Path.Combine(dir, (i % 1200) + ".mp3");
                if (i < 1200) File.WriteAllText(f, "x" + i);
                long l, c, e; if (!RocolaOsMedidaTabla.Sello(f, out l, out c, out e)) { Si("sello de " + f, false); break; }
                float[] d = new float[8]; for (int b = 0; b < 8; b++) d[b] = (float)Math.Round(Azar(r), 1);
                RocolaOsTonoTabla.Guarda(f, l, c, e, d);
                if (i % 97 == 0) { RocolaOsTonoTabla.OlvidaObjetivo(); if (!Iguales(RocolaOsTonoTabla.Objetivo(), RocolaOsTonoTabla.ObjetivoEntero())) distintas++; }
            }
            RocolaOsTonoTabla.OlvidaObjetivo();
            if (!Iguales(RocolaOsTonoTabla.Objetivo(), RocolaOsTonoTabla.ObjetivoEntero())) distintas++;
            Si("tras 2000 canciones guardadas (800 cambiadas): el objetivo sigue igual bit a bit (" + distintas + " distintos)", distintas == 0);
            float[] con = RocolaOsTonoTabla.Objetivo();
            RocolaOsTonoTabla.Reinicia(); RocolaOsTonoTabla.OlvidaObjetivo();
            Si("releida del archivo (con lo guardado al final): el mismo objetivo", Iguales(RocolaOsTonoTabla.Objetivo(), con));
            RocolaOsTecnicas.ForzarTono = null;
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
