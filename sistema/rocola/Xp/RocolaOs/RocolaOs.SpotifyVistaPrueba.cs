// LA ORDEN DE PRUEBA DE LO QUE EL CLIENTE VE DE SPOTIFY (encargo SV; RocolaOs.SpotifyVista.cs): `rocola-xp --prueba-spotify-vista`. Las cuentas puras: la lista
// mezclada de la semana (orden por veces, empates, la sustituida cuenta como tuya, la poda de 7 dias, las explicitas), cuando se apaga y se enciende Spotify (el
// margen y el fundido) y los tiempos de «Cargando de Spotify…» (0,7 s, 1 s minimo, primer sonido, nunca con una tuya). Lo que se ve (tarjetas, pared, franja)
// va en las escenas de Pruebas/RocolaOs/catalogo/prueba.sh y buscador2/sugerencias.sh.
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsSpotifyVistaPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-spotify-vista", Prueba); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
        private static RocolaOsSpDisp.Cand C(string id, int veces, long orden, bool spotify) { return new RocolaOsSpDisp.Cand { Id = id, Veces = veces, Orden = orden, Spotify = spotify }; }
        private static string Ids(List<RocolaOsSpDisp.Cand> l) { string s = ""; foreach (var c in l) s += (s.Length > 0 ? " " : "") + c.Id; return s; }
        private const string U1 = "spotify:track:AAAA1", U2 = "spotify:track:BBBB2", U3 = "spotify:track:CCCC3", U4 = "spotify:track:DDDD4";

        internal static int Prueba(string[] a)
        {
            Console.WriteLine("--prueba-spotify-vista");
            Mezcla(); Semana(); Margen(); Cargando();
            Console.WriteLine();
            Console.WriteLine("RESULTADO: " + bien + " BIEN, " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }

        private static void Mezcla()
        {
            var l = new List<RocolaOsSpDisp.Cand> { C("a", 3, 5, false), C("s1", 5, 1, true), C("b", 5, 2, false), C("s2", 1, 9, true), C("c", 2, 4, false), C("s3", 3, 8, true), C("d", 1, 3, false) };
            var m = RocolaOsSpDisp.Mezcla(l, 5);
            Si("mezcla: por veces (5, 5, 3, 3, 2), lo tuyo antes a igual de veces y 5 filas: " + Ids(m), Ids(m) == "b s1 a s3 c");
            Si("mezcla: nunca mas de las pedidas (2 de 5 -> " + RocolaOsSpDisp.Mezcla(l, 2).Count + ")", RocolaOsSpDisp.Mezcla(l, 2).Count == 2);
            var e = new List<RocolaOsSpDisp.Cand> { C("x", 2, 1, true), C("y", 2, 7, true), C("w", 2, 7, true) };
            Si("empate entre las de Spotify: la pedida hace menos tiempo, y a igual, el id: " + Ids(RocolaOsSpDisp.Mezcla(e, 5)), Ids(RocolaOsSpDisp.Mezcla(e, 5)) == "w y x");
            Si("sin nada, nada", RocolaOsSpDisp.Mezcla(new List<RocolaOsSpDisp.Cand>(), 5).Count == 0);
            // una tuya que suena desde Spotify por calidad entra a la cola con la ruta de tu MP3: no es una pedida de Spotify
            Si("la sustituida (su ruta es la de tu MP3) no es uri de Spotify, asi que no entra a la memoria de Spotify", !RocolaOsSpotify.EsUriDeCancion("/musica/Beatles/Yesterday.mp3"));
        }

        private static void Semana()
        {
            string hoy = "2026-12-04";
            var d = new RocolaOsSpotifySemanaDatos();
            Si("se apunta una pedida de Spotify con su nombre", d.Cuenta(U1, "Tema Uno", "Grupo A", 201000, 0, hoy) && d.DeUri(U1).Titulo == "Tema Uno");
            d.Cuenta(U1, "Tema Uno", "Grupo A", 201000, 0, hoy); d.Cuenta(U2, "Tema Dos", "Grupo B", 180000, 1, "2026-12-01"); d.Cuenta(U3, "Tema | Tres\r\n", "Grupo C", 0, -1, "2026-11-27");
            Si("una uri que no es de cancion no entra", !d.Cuenta("spotify:album:XXXX", "x", "y", 1, 0, hoy) && !d.Cuenta("/musica/a.mp3", "x", "y", 1, 0, hoy));
            var suma = d.Suma(hoy);
            Si("la suma de la semana: 2 veces la 1.a, 1 la 2.a y la de hace 7 dias (27-11) no cuenta", suma[U1] == 2 && suma[U2] == 1 && !suma.ContainsKey(U3));
            Si("el titulo no lleva barras verticales ni saltos de linea", d.DeUri(U3).Titulo == "Tema   Tres");
            string t = d.Texto(hoy);
            var d2 = new RocolaOsSpotifySemanaDatos();
            Si("lo escrito se vuelve a leer igual (cuentas, nombres, duracion y explicita)", d2.Carga(t.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries), hoy, true)
                && d2.Suma(hoy)[U1] == 2 && d2.DeUri(U2).Artista == "Grupo B" && d2.DeUri(U2).Explicita == 1 && d2.DeUri(U1).DuracionMs == 201000);
            Si("lo escrito no lleva la que ya salio de la semana", !t.Contains(U3));
            // la poda de 7 dias: pasan 4 dias y la del 1-12 sale (la ventana va del 2-12 al 8-12)
            Si("la poda de 7 dias: ya no queda la del 1-12 ni su nombre", d.Poda("2026-12-08", true) && !d.Suma("2026-12-08").ContainsKey(U2) && d.DeUri(U2) == null && d.DeUri(U1) != null);
            // el reloj mal puesto no borra la semana (como la de XP)
            var r = new RocolaOsSpotifySemanaDatos(); r.Cuenta(U4, "Tema Cuatro", "Grupo D", 1000, 0, "2026-12-03");
            Si("con el reloj atrasado y sin creer, no se poda", !r.Poda("2000-01-01", false) && r.DeUri(U4) != null);
            // lo escrito a medias (un apagon) no tira nada: las lineas rotas se saltan
            var q = new RocolaOsSpotifySemanaDatos();
            Si("un archivo roto se lee sin tirar lo bueno", q.Carga(new[] { "semana=1", "2026-12-04|1|" + U1, "M|" + U1 + "|100|0|Gr", "M|basura", "2026-12-04|x|" + U2, "M|" + U1 + "|100|0|Grupo|Tema" }, hoy, true)
                && q.Suma(hoy)[U1] == 1 && q.DeUri(U1).Titulo == "Tema");
            Si("sin la cabecera de la semana no es de esta memoria", !new RocolaOsSpotifySemanaDatos().Carga(new[] { "otra cosa" }, hoy, true));
            // (S2) las explicitas: la memoria dice 1 (si) o -1 (no se sabe); Pide ya rechaza lo que no es 0 con el interruptor puesto
            Si("la explicita se recuerda para esconderla (1 si, -1 no se sabe, 0 no)", d2.DeUri(U2).Explicita == 1 && d.DeUri(U1).Explicita == 0);
        }

        private static void Margen()
        {
            // (la 53) apagarse espera 10 s; encenderse, 2 s; con un 429 o la llave rechazada («inmediato»), al momento
            var m = new RocolaOsSpotifyMargen();
            Si("empieza disponible", m.Efectivo && m.Alfa(0) == 1f);
            m.Actualiza(false, 1000);
            Si("a 9,9 s de caerse todavia se ve disponible (margen de 10 s)", m.Actualiza(false, 10900) && m.Alfa(10900) == 1f);
            Si("a los 10 s ya no esta disponible", !m.Actualiza(false, 11000));
            Si("el fundido: a la mitad, entre 1 y la tenue", m.Alfa(11000 + RocolaOsSpotifyMargen.FundidoMs / 2) < 0.9f && m.Alfa(11000 + RocolaOsSpotifyMargen.FundidoMs / 2) > RocolaOsSpotifyMargen.AlfaApagada);
            Si("y acabado, la tenue (" + m.Alfa(12000) + ")", Math.Abs(m.Alfa(12000) - RocolaOsSpotifyMargen.AlfaApagada) < 1e-4);
            // parpadeo: se va 5 s y vuelve: nada cambia
            var p = new RocolaOsSpotifyMargen();
            p.Actualiza(false, 0); p.Actualiza(false, 5000); p.Actualiza(true, 5500); p.Actualiza(true, 7600);
            Si("un corte de 5 s que vuelve no se ve (sin parpadeo ni cambios)", p.Efectivo && p.Version == 0 && p.Alfa(8000) == 1f);
            p.Actualiza(false, 8000);
            Si("y otro que empieza despues cuenta sus 10 s desde su inicio (a 9,9 s sigue disponible)", p.Actualiza(false, 17900) && p.Version == 0);
            Si("pero a los 10 s se ve", !p.Actualiza(false, 18000));
            // con un 429 o la llave rechazada: al momento
            var q = new RocolaOsSpotifyMargen();
            Si("inmediato: apagada en cuanto se sabe (sin esperar 10 s)", !q.Actualiza(false, 1000, true) && q.Version == 1);
            // volver a encender lleva su margen de 2 s
            var v = new RocolaOsSpotifyMargen(); v.Actualiza(false, 0); v.Actualiza(false, 10000);
            Si("apagada", !v.Efectivo);
            Si("vuelve la API a los 20 s: a 1,5 s sigue apagada", !v.Actualiza(true, 20000) && !v.Actualiza(true, 21500));
            Si("a los 2 s se enciende y las tarjetas se aclaran en su sitio (fundido)", v.Actualiza(true, 22000) && v.Alfa(22000) <= RocolaOsSpotifyMargen.AlfaApagada + 1e-4 && v.Alfa(22000 + RocolaOsSpotifyMargen.FundidoMs) >= 0.999f);
            Si("la version sube con cada cambio visible (2 apagados/encendidos = 2 de 2)", v.Version == 2);
            // la logica de verdad con el estado forzado
            RocolaOsSpDisp.Margen.Reinicia(); long t = 0; RocolaOsSpDisp.RelojPrueba = delegate { return t; }; RocolaOsSpDisp.DisponiblePrueba = true;
            bool d0 = RocolaOsSpDisp.Disponible; RocolaOsSpDisp.DisponiblePrueba = false; t = 100; bool d1 = RocolaOsSpDisp.Disponible; t = 5000; bool d1b = RocolaOsSpDisp.Disponible; t = 10200; bool d2 = RocolaOsSpDisp.Disponible;
            Si("Disponible usa el margen (true, true a 0,1 s y a 5 s, false a 10,1 s)", d0 && d1 && d1b && !d2);
            RocolaOsSpDisp.Margen.Reinicia(); RocolaOsSpDisp.DisponiblePrueba = true; t = 20000; bool e0 = RocolaOsSpDisp.Disponible; RocolaOsSpDisp.DisponiblePrueba = false; RocolaOsSpDisp.InmediatoPrueba = true; t = 20100; bool e1 = RocolaOsSpDisp.Disponible; RocolaOsSpDisp.InmediatoPrueba = false;
            Si("con el freno de un 429 (inmediato) se apaga al momento", e0 && !e1);
            RocolaOsSpDisp.DisponiblePrueba = null; RocolaOsSpDisp.RelojPrueba = null; RocolaOsSpDisp.Margen.Reinicia();
        }

        private static void Cargando()
        {
            var c = new RocolaOsSpotifyCargando(); object s1 = new object(), s2 = new object();
            Si("al empezar, no sale", !c.Actualiza(0, s1, true, false));
            Si("a 0,7 s justos, todavia no (debe PASAR de 0,7 s)", !c.Actualiza(700, s1, true, false));
            Si("a 0,75 s sale", c.Actualiza(750, s1, true, false));
            Si("llega el sonido a 0,5 s de salir: se queda (minimo 1 s)", c.Actualiza(1250, s1, true, true));
            Si("a 1 s de salir y con sonido, se va", !c.Actualiza(1750, s1, true, true));
            Si("y no vuelve aunque el sonido se corte", !c.Actualiza(2500, s1, true, false));
            // un sonido antes de 0,7 s: nunca sale
            Si("si suena a 0,4 s, nunca sale", !c.Actualiza(5000, s2, true, false) && !c.Actualiza(5400, s2, true, true) && !c.Actualiza(6500, s2, true, false));
            // una tuya (o la sustituida): nunca
            object s3 = new object();
            Si("con una tuya (o la tuya que suena desde Spotify por calidad), nunca, ni con 10 s de silencio", !c.Actualiza(10000, s3, false, false) && !c.Actualiza(20000, s3, false, false));
            // sigue mientras no suena y se va con el primer sonido pasado el minimo
            object s4 = new object(); c.Actualiza(30000, s4, true, false); c.Actualiza(30800, s4, true, false);
            Si("mientras no suena, sigue (a 5 s)", c.Actualiza(35000, s4, true, false));
            Si("el primer sonido a los 6 s lo quita al momento (ya llevaba mas de 1 s)", !c.Actualiza(36000, s4, true, true));
            // la siguiente cancion empieza de cero
            object s5 = new object();
            Si("otra cancion empieza de cero", !c.Actualiza(36100, s5, true, false) && c.Actualiza(36900, s5, true, false));
            Si("la cancion nula (nada suena) lo quita", !c.Actualiza(37000, null, true, false) && !c.Visible);
            Si("los cuadros del anillo van de 0 a 7 y cambian cada 125 ms", RocolaOsSpotifyCargando.Cuadro(0) == 0 && RocolaOsSpotifyCargando.Cuadro(125) == 1 && RocolaOsSpotifyCargando.Cuadro(1000) == 0);
            RocolaOsSpotifySono.PrimerSonido(U1);
            bool apuntado = RocolaOsSpotifySono.Sono(U1) && !RocolaOsSpotifySono.Sono(U2);
            RocolaOsSpotifySono.Olvida(U1);
            Si("el primer sonido se apunta y se olvida", apuntado && !RocolaOsSpotifySono.Sono(U1));
        }
    }
}
