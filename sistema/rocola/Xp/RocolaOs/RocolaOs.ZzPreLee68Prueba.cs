// rocola-xp --prueba-prelee68 (la 68): lo que el hilo del servidor del celular deja leido antes de encargar «poner» o «poner un disco». Que la pantalla ya no espera al disco se mide
// aparte (con un disco lento de mentira en la rocola entera); aqui: que la orden lee lo que toca, que no falla con lo que ya no esta y que las otras ordenes no leen nada.
// Pide ROCOLA_DATOS (una carpeta vacia).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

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
        // dos ordenes seguidas: la primera tarda 300 ms en leer antes de encargar; la segunda llega 100 ms despues y no lee nada. Devuelve en que orden entraron a la cola
        private static string Entran(bool conTurno, string ordenA = "api/c59/pon-disco", string ordenB = "api/pedir/poner")
        {
            string cola = ""; object c = new object();
            Thread Orden(string que, string orden, int leeMs)
            {
                RocolaOsTelTurno t = conTurno && RocolaOsTelefonoMando.ConTurno(orden) ? RocolaOsTelTurno.Toma() : null;
                Thread h = new Thread(() =>
                {
                    Thread.Sleep(leeMs);
                    RocolaOsTelefonoMando.CorrePrueba("tel\n" + que + conTurno + ordenB + "\n", que2 => { lock (c) cola += que; que2(); return true; }, () => "ok", null, out _, out _, out _, null, t);
                    t?.Suelta();
                });
                h.Start(); return h;
            }
            Thread a = Orden("A", ordenA, 300); Thread.Sleep(100); Thread b = Orden("B", ordenB, 0); a.Join(); b.Join();
            return cola;
        }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Environment.GetEnvironmentVariable("ROCOLA_DATOS"), "prelee68"); Directory.CreateDirectory(dir);
            List<string> rutas = new List<string>();
            for (int i = 0; i < 100; i++) { string f = Path.Combine(dir, i + ".mp3"); File.WriteAllBytes(f, new byte[i == 1 ? 50 : 40000]); rutas.Add(f); }
            RocolaOsTelPreLee.Cancion("uno", rutas[0]); RocolaOsTelPreLee.Cancion("corta", rutas[1]); RocolaOsTelPreLee.Cancion("borrada", Path.Combine(dir, "no.mp3"));
            RocolaOsTelPreLee.Disco("d", rutas);
            int caben = Form1.RocolaOsTelEntranDeUnDisco;
            Si("poner: lee la pedida", Lee("api/pedir/poner", "id", "uno") == 1);
            Si("poner: una de menos de 128 bytes tambien, sin fallar", Lee("api/pedir/poner", "id", "corta") == 1);
            Si("poner: una que ya no esta, nada (la pantalla dira que no esta)", Lee("api/pedir/poner", "id", "borrada") == 0);
            Si("poner: un id que no se conoce, nada", Lee("api/pedir/poner", "id", "otro") == 0);
            int f0 = RocolaOsTelPreLee.Fechas, d = Lee("api/c59/pon-disco", "clave", "d"), fe = RocolaOsTelPreLee.Fechas - f0;
            Si("poner un disco: lee la primera (" + d + ") y de las demas mira la fecha (" + fe + " de 99, tope " + (caben - 1) + ": la fila mas una)", caben == RocolaOsTelefonoPedir.FilaMaxima + 1 && d == 1 && fe == caben - 1);
            // revuelto: el servidor escoge el orden, lo manda con la orden y mira justo las que van a entrar. Un disco con huecos (las impares no estan) para saber cuales miro
            List<string> huecos = new List<string>(); for (int i = 0; i < 100; i++) huecos.Add(i % 2 == 0 ? rutas[i] : Path.Combine(dir, "no" + i + ".mp3"));
            RocolaOsTelPreLee.Disco("h", huecos);
            bool igual = true, otro = false; string antes = null;
            for (int v = 0; v < 8; v++)
            {
                Dictionary<string, string> q = new Dictionary<string, string> { { "clave", "h" }, { "revuelto", "1" }, { RocolaOsTelPreLee.Semilla, "puesta por el telefono" } };
                int l0 = RocolaOsTelPreLee.Leidas, f1 = RocolaOsTelPreLee.Fechas;
                RocolaOsTelPreLee.Antes("api/c59/pon-disco", q);
                string s; int sem; if (!q.TryGetValue(RocolaOsTelPreLee.Semilla, out s) || !int.TryParse(s, out sem)) { igual = false; break; }
                List<string> pantalla = new List<string>(huecos); RocolaOsTelPreLee.Revuelve(pantalla, sem);   // (lo que hace la pantalla con la semilla)
                int primera = File.Exists(pantalla[0]) ? 1 : 0, demas = 0; for (int i = 1; i < caben; i++) if (File.Exists(pantalla[i])) demas++;
                igual &= RocolaOsTelPreLee.Leidas - l0 == primera && RocolaOsTelPreLee.Fechas - f1 == demas;
                if (antes != null && antes != s) otro = true; antes = s;
            }
            Si("poner un disco revuelto: el servidor escoge el orden y mira las que van a entrar en el orden de la pantalla (8 veces)", igual && otro);
            f0 = RocolaOsTelPreLee.Fechas; d = Lee("api/c59/pon-disco", "clave", "d", "1"); fe = RocolaOsTelPreLee.Fechas - f0;
            Si("poner un disco revuelto: lee una (" + d + ") y de las demas mira la fecha (" + fe + ", tope " + (caben - 1) + ")", d == 1 && fe == caben - 1);
            string hasta = RocolaOs.Ajuste(Form1.RocolaOsFiestaClaveHasta) ?? "";
            RocolaOs.PonAjuste(Form1.RocolaOsFiestaClaveHasta, DateTime.Now.AddHours(2).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
            f0 = RocolaOsTelPreLee.Fechas; d = Lee("api/c59/pon-disco", "clave", "d", "1"); fe = RocolaOsTelPreLee.Fechas - f0;
            Si("en fiesta caben 80: mira 81 (" + (d + fe) + ")", Form1.RocolaOsFiestaVa && d == 1 && fe == 80);
            RocolaOs.PonAjuste(Form1.RocolaOsFiestaClaveHasta, hasta);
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
            string sin = Entran(false), con = Entran(true);
            Si("sin turno la segunda se colaba (" + sin + "); con turno entran como llegaron (" + con + ")", sin == "BA" && con == "AB");
            foreach (string o in new[] { "api/c59/aleatorio", "api/c59/repetir", "api/c59/inf/sube", "api/c59/inf/quita", "api/c59/inf/esta-no" })
            {
                string e = Entran(true, "api/c59/pon-disco", o);
                Si("«" + o + "» no se adelanta al disco (" + e + ") y sigue sin ser de las de la fila", e == "AB" && RocolaOsTelefonoMando.ConTurno(o) && !RocolaOsTelefonoMando.EsDeLaFila(o));
            }
            Si("el volumen no toma turno", !RocolaOsTelefonoMando.ConTurno("api/volumen") && Entran(true, "api/c59/pon-disco", "api/volumen") == "BA");
            RocolaOsTelTurno atorada = RocolaOsTelTurno.Toma(), sigue = RocolaOsTelTurno.Toma();
            long t0 = Environment.TickCount64; sigue.Espera(); long ms = Environment.TickCount64 - t0;
            atorada.Suelta(); sigue.Suelta();
            Si("una atorada no detiene a las demas mas de " + RocolaOsTelTurno.TopeMs + " ms (" + ms + ")", ms >= RocolaOsTelTurno.TopeMs - 50 && ms < RocolaOsTelTurno.TopeMs + 2000);
            Si("las demas ordenes no leen nada", Lee("api/pedir/saltar", "id", "uno") == 0 && Lee("api/volumen", "id", "uno") == 0);
            RocolaOsTelPreLee.Antes("api/pedir/poner", null);
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
