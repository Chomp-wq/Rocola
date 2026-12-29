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
        private static int Lee(string orden, string clave, string valor, string revuelto = null)
        {
            int antes = RocolaOsTelPreLee.Leidas;
            Dictionary<string, string> q = new Dictionary<string, string> { { clave, valor } };
            if (revuelto != null) q["revuelto"] = revuelto;
            RocolaOsTelPreLee.Antes(orden, q);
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
            int f0 = RocolaOsTelPreLee.Fechas, d = Lee("api/c59/pon-disco", "clave", "d"), fe = RocolaOsTelPreLee.Fechas - f0;
            Si("poner un disco: lee la primera (" + d + ") y de las demas mira la fecha (" + fe + " de 69, tope 59)", d == 1 && fe == 59);
            d = Lee("api/c59/pon-disco", "clave", "d", "1");
            Si("poner un disco revuelto: cualquiera puede sonar primero, las lee todas (" + d + " de 70, tope 60)", d == 60);
            // lo del revisor: mas de 200 discos ensenados (con «Clear» el de antes se perdia y la pantalla volvia a esperar)
            List<string> una = new List<string> { rutas[0] };
            foreach (int cuantos in new[] { 199, 250, RocolaOsTelPreLee.TopeDiscos - 1 })
            {
                RocolaOsTelPreLee.Disco("antes" + cuantos, una);
                for (int i = 0; i < cuantos; i++) RocolaOsTelPreLee.Disco("m" + cuantos + "-" + i, una);
                Si("tras ensenar " + cuantos + " discos mas, el de antes sigue apuntado", Lee("api/c59/pon-disco", "clave", "antes" + cuantos) == 1);
            }
            for (int i = 0; i < 2 * RocolaOsTelPreLee.TopeDiscos; i++) RocolaOsTelPreLee.Disco("z" + i, una);
            Si("los muy viejos se tiran (no crece sin fin)", Lee("api/c59/pon-disco", "clave", "m199-0") == 0);
            RocolaOsTelPreLee.Cancion("vieja", rutas[0]);
            for (int i = 0; i < RocolaOsTelPreLee.TopeCanciones - 1; i++) RocolaOsTelPreLee.Cancion("c" + i, rutas[0]);
            Si("las canciones igual: tras " + (RocolaOsTelPreLee.TopeCanciones - 1) + " mas, la de antes sigue", Lee("api/pedir/poner", "id", "vieja") == 1);
            Si("las demas ordenes no leen nada", Lee("api/pedir/saltar", "id", "uno") == 0 && Lee("api/volumen", "id", "uno") == 0);
            RocolaOsTelPreLee.Antes("api/pedir/poner", null);
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
