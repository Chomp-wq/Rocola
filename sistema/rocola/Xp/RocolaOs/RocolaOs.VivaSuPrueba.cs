// (la 59, «Rocola mas viva», AHORA SUENA) la prueba: `rocola-xp --prueba-viva-vsu` (necesita ROCOLA_OS=1 y una carpeta de datos propia).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsVsPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-viva-vsu", Corre); }

        private static int bien, mal;
        private static void Ve(bool ok, string que) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); }

        private static int Corre(string[] a)
        {
            // curvas
            Ve(RocolaOsViva.Rebota(0) < .001f && RocolaOsViva.Rebota(1) == 1f && RocolaOsViva.Suave(0) == 0 && RocolaOsViva.Suave(1) == 1, "las curvas empiezan y acaban donde deben");
            Ve(RocolaOsVs.DeDb(-999) == 1 && RocolaOsVs.DeDb(0) == 255 && RocolaOsVs.DeDb(-20) < RocolaOsVs.DeDb(-10), "de dB a byte");
            Ve(RocolaOsVs.Alto(0, 200) == 0.1f && RocolaOsVs.Alto(200, 200) == 1f && RocolaOsVs.Alto(180, 200) < 1f && RocolaOsVs.Alto(1, 200) >= .14f, "el alto de las barritas");
            short[] forma = new short[400]; for (int i = 0; i < forma.Length; i++) forma[i] = (short)(i < 200 ? -300 : -100);
            byte[] f = RocolaOsVs.DeCopias(forma);
            Ve(f != null && f.Length == RocolaOsVs.N && f[10] < f[RocolaOsVs.N - 10] && RocolaOsVs.DeCopias(null) == null, "la forma de las copias a 240 barritas");
            // la nota sostenida
            Ve(RocolaOsLetraPalabras.Sostiene(1.5, 1, 2) == 0.5 && RocolaOsLetraPalabras.Sostiene(1.2, 1, 1.5) < 0 && RocolaOsLetraPalabras.Sostiene(2.5, 1, 2) < 0, "solo brilla la palabra larga mientras se dice");
            // el guardado: se anade, se relee, un renglon a medias se arregla y el tope limpia
            string ruta = RocolaOs.Datos("prueba_ondas.bin"); File.Delete(ruta);
            Dictionary<ulong, byte[]> d = new Dictionary<ulong, byte[]>(); List<ulong> o = new List<ulong>();
            byte[] una = new byte[RocolaOsVs.N]; una[5] = 77;
            RocolaOsVs.Apunta(ruta, d, o, 1, una); RocolaOsVs.Apunta(ruta, d, o, 2, una);
            using (FileStream s = new FileStream(ruta, FileMode.Append)) s.Write(new byte[9], 0, 9);
            RocolaOsVs.Apunta(ruta, d, o, 3, una);
            Dictionary<ulong, byte[]> d2 = new Dictionary<ulong, byte[]>(); List<ulong> o2 = new List<ulong>();
            RocolaOsVs.Lee(ruta, d2, o2);
            Ve(d2.Count == 3 && d2[3][5] == 77 && new FileInfo(ruta).Length == 3 * (8 + RocolaOsVs.N), "se guarda, se relee y un renglon cortado se arregla");
            for (ulong h = 10; h < 10 + RocolaOsVs.Tope + RocolaOsVs.Holgura + 5; h++) RocolaOsVs.Apunta(ruta, d, o, h, una);
            d2.Clear(); o2.Clear(); RocolaOsVs.Lee(ruta, d2, o2);
            Ve(d2.Count <= RocolaOsVs.Tope + RocolaOsVs.Holgura && d2.Count >= RocolaOsVs.Tope && !d2.ContainsKey(1), "el tope quita las mas viejas (" + d2.Count + ")");
            File.Delete(ruta);
            // en vivo: cero memoria por nivel, y cambiar rapido de cancion no deja restos
            RocolaOsVs.Empieza("prueba-a", null);
            for (int i = 0; i < 100; i++) RocolaOsVs.Nivel(i / 100.0, .1f);
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100000; i++) RocolaOsVs.Nivel((i % 1000) / 1000.0, .05f + (i & 7) * .01f);
            long pide = GC.GetAllocatedBytesForCurrentThread() - antes;
            Ve(pide < 1000, "sin memoria por nivel (" + pide + " B en 100 000)");
            for (int i = 0; i < 50; i++) RocolaOsVs.Empieza("prueba-" + i, null);
            Ve(RocolaOsVs.Llenas(RocolaOsVs.Viva) == 0 && RocolaOsVs.Entera == null, "cambiar rapido empieza limpio");
            RocolaOsVs.Empieza(null, null);
            foreach (int[] t in new[] { new[] { 1280, 330 }, new[] { 1024, 246 }, new[] { 1366, 246 }, new[] { 1920, 346 } })
                for (int n = 1; n <= 12; n++)
                {
                    float x, y, lado, ar = RocolaOsRep59.Arriba(t[0], t[1]), ab = RocolaOsRep59.Abajo(t[1]); RocolaOsRep59.Tarjeta1(t[0], t[1], n, out x, out y, out lado);
                    bool cabe = true;
                    if (n <= 3) { float y0, alto, hueco; RocolaOsRep59.Fila(t[0], t[1], n, out y0, out alto, out hueco); cabe = y0 >= ar - .5f && y0 + alto * n + hueco * (n - 1) <= ab + 1f; }
                    Ve(cabe && x > t[0] * .52f && y >= ar - 1f && lado >= 12 && y + lado <= ab + 1f, "la fila de " + n + " cabe entre el letrero y la barra a " + t[0] + " (portada 1: " + x + "," + y + "," + lado + "; de " + ar + " a " + ab + ")");
                }
            // (25-12-2026) con mas de doce en la fila se pintan doce: la nieve de las tarjetas y el relevo van en las mismas cajas
            foreach (int n in new[] { 13, 30, 110 }) for (int i = 0; i < 12; i++)
            {
                float x, y, w1, h1, x2, y2, w2, h2; RocolaOsRep59.Celda(1280, 330, n, i, out x, out y, out w1, out h1); RocolaOsRep59.Celda(1280, 330, 12, i, out x2, out y2, out w2, out h2);
                Ve(x == x2 && y == y2 && w1 == w2 && h1 == h2, "con " + n + " en la fila la tarjeta " + (i + 1) + " va donde se pinta");
            }
            Console.WriteLine("viva-vsu: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
