// rocola-xp --prueba-prelee68 (la 68): lo que el hilo del servidor del celular deja leido antes de encargar «poner» o «poner un disco». Que la pantalla ya no espera al disco se mide
// aparte (con un disco lento de mentira en la rocola entera); aqui: que la orden lee lo que toca, que no falla con lo que ya no esta y que las otras ordenes no leen nada.
// Pide ROCOLA_DATOS (una carpeta vacia).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsPreLee68Prueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-prelee68", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static int Lee(string orden, string clave, string valor)
        {
            int antes = RocolaOsTelPreLee.Leidas;
            RocolaOsTelPreLee.Antes(orden, new Dictionary<string, string> { { clave, valor } });
            return RocolaOsTelPreLee.Leidas - antes;
        }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Environment.GetEnvironmentVariable("ROCOLA_DATOS"), "prelee68"); Directory.CreateDirectory(dir);
            List<string> rutas = new List<string>();
            for (int i = 0; i < 70; i++) { string f = Path.Combine(dir, i + ".mp3"); File.WriteAllBytes(f, new byte[i == 1 ? 50 : 40000]); rutas.Add(f); }
            RocolaOsTelPreLee.Cancion("uno", rutas[0]); RocolaOsTelPreLee.Cancion("corta", rutas[1]); RocolaOsTelPreLee.Cancion("borrada", Path.Combine(dir, "no.mp3"));
            RocolaOsTelPreLee.Disco("d", rutas);
            Si("poner: lee la pedida", Lee("api/pedir/poner", "id", "uno") == 1);
            Si("poner: una de menos de 128 bytes tambien, sin fallar", Lee("api/pedir/poner", "id", "corta") == 1);
            Si("poner: una que ya no esta, nada (la pantalla dira que no esta)", Lee("api/pedir/poner", "id", "borrada") == 0);
            Si("poner: un id que no se conoce, nada", Lee("api/pedir/poner", "id", "otro") == 0);
            int d = Lee("api/c59/pon-disco", "clave", "d");
            Si("poner un disco: lee sus canciones (" + d + " de 70, tope 60)", d == 60);
            Si("las demas ordenes no leen nada", Lee("api/pedir/saltar", "id", "uno") == 0 && Lee("api/volumen", "id", "uno") == 0);
            RocolaOsTelPreLee.Antes("api/pedir/poner", null);
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
