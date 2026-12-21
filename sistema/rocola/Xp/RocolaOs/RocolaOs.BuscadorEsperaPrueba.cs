// LA ORDEN DE PRUEBA DE LO DE SPOTIFY EN EL BUSCADOR NUEVO (encargo S; RocolaOs.BuscadorEspera.cs): `rocola-xp --prueba-buscador-spotify`. Lo que se puede comprobar sin
// la rocola entera: que tu artista se reconozca aunque el nombre no sea igual («Beatles» = «The Beatles»), y como puntua el motor lo que contesta Spotify (el
// artista, una cancion, un disco, lo que no tiene que ver, y que su puesto en la respuesta haga de fama). Lo demas (los tiempos, las casillas, el orden de la lista
// y que no se mueva nada al llegar) va en la bateria Pruebas/RocolaOs/catalogo/prueba.sh, escenas espera, espera1080 y viejo.
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsBuscadorEsperaPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-buscador-spotify", Prueba); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }

        internal static int Prueba(string[] a)
        {
            Console.WriteLine("--prueba-buscador-spotify");
            // tu artista, aunque el nombre no sea idéntico
            Si("«The Beatles» y «Beatles» son el mismo artista", Form1.RocolaOsSpClaveArtista("The Beatles") == Form1.RocolaOsSpClaveArtista("Beatles"));
            Si("«Los Bukis» y «bukis» tambien (sin acentos ni mayusculas)", Form1.RocolaOsSpClaveArtista("Los Bukis") == Form1.RocolaOsSpClaveArtista("bukis"));
            Si("«José José» no pierde su segunda palabra", Form1.RocolaOsSpClaveArtista("José José") == "josejose");
            Si("«El Buki» y «Los Bukis» no son el mismo (la clave solo quita los articulos de delante)", Form1.RocolaOsSpClaveArtista("El Buki") != Form1.RocolaOsSpClaveArtista("Los Bukis"));
            Si("un nombre que es solo un articulo («El») no se queda vacio", Form1.RocolaOsSpClaveArtista("El").Length > 0);
            Si("sin nombre, nada", Form1.RocolaOsSpClaveArtista(null).Length == 0);
            // como puntua el motor lo que contesta Spotify
            B2Puntos art = RocolaOsBuscador2.Puntua("los imbentados", new B2Cosa { Tipo = 0, Titulo = "Los Inventados", Puesto = 0 });
            Si("«los imbentados» casa con el artista «Los Inventados» (relevancia " + art.Relevancia.ToString("0.00") + ")", art.Casa && art.Relevancia >= Form1.RocolaOsSpRelMinima);
            B2Puntos otra = RocolaOsBuscador2.Puntua("los imbentados", new B2Cosa { Tipo = 2, Titulo = "Tema Sencillo", Artista = "Trio Imaginario", Puesto = 0 });
            Si("y no con una cancion que no tiene que ver (casa " + otra.Casa + ", relevancia " + otra.Relevancia.ToString("0.00") + ")", !otra.Casa || otra.Relevancia < Form1.RocolaOsSpRelMinima);
            B2Puntos c0 = RocolaOsBuscador2.Puntua("inventad", new B2Cosa { Tipo = 2, Titulo = "Cancion Inventada 3", Artista = "Los Inventados", Puesto = 0 });
            B2Puntos c5 = RocolaOsBuscador2.Puntua("inventad", new B2Cosa { Tipo = 2, Titulo = "Cancion Inventada 3", Artista = "Los Inventados", Puesto = 5 });
            Si("el puesto en la respuesta de Spotify hace de fama (la 1.a vale " + c0.Puntos.ToString("0") + "; la 6.a, " + c5.Puntos.ToString("0") + ")", c0.Puntos > c5.Puntos && Math.Abs(c0.Relevancia - c5.Relevancia) < 1e-9);
            B2Puntos t = RocolaOsBuscador2.Puntua("inventad", new B2Cosa { Tipo = 2, Titulo = "Cancion Inventada 3", Artista = "Los Inventados", Puesto = 0 });
            B2Puntos o = RocolaOsBuscador2.Puntua("inventad", new B2Cosa { Tipo = 2, Titulo = "Tema Tema de Mentira", Artista = "Los Inventados", Puesto = 0 });
            Si("lo escrito en el titulo vale mas que solo en el artista (" + t.Relevancia.ToString("0.00") + " contra " + o.Relevancia.ToString("0.00") + ")", t.Relevancia > o.Relevancia);
            La59DiscoDeArtista();
            Form1.RocolaOsPruebaDoradoBiblioteca(Si);   // (la 59, pantalla-3)
            Revision2Dic();
            Console.WriteLine();
            Console.WriteLine("RESULTADO: " + bien + " BIEN, " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }

        // (la 59, punto 8) un disco del catalogo sin id solo se toma si es de ESE artista (antes bastaba el nombre del disco)
        private static void La59DiscoDeArtista()
        {
            Func<string, string[], RocolaOsSpotifyCatalogoDisco> d = (junto, sueltos) => new RocolaOsSpotifyCatalogoDisco { Nombre = "Grandes Éxitos", Artista = junto, ArtistasSueltos = sueltos };
            Si("8: «Creedence Clearwater Revival» no es «Creed»", !RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Creedence Clearwater Revival", null), "Creed"));
            Si("8: «Creed» si es «Creed»", RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Creed", null), "Creed"));
            Si("8: «Grandes Éxitos» de «Los Temerarios» no es de «Los Yonic's»", !RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Los Temerarios", new[] { "Los Temerarios" }), "Los Yonic's"));
            Si("8: sin acentos ni articulos: «Los Bukis» es «Bukis» y «Rocío Dúrcal» es «Rocio Durcal»", RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Los Bukis", null), "Bukis") && RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Rocío Dúrcal", null), "Rocio Durcal"));
            Si("8: un disco de dos («Rocío Dúrcal, Juan Gabriel») es de «Rocío Dúrcal & Juan Gabriel» (el catalogo los junta)", RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Rocío Dúrcal, Juan Gabriel", new[] { "Rocío Dúrcal", "Juan Gabriel" }), "Rocío Dúrcal & Juan Gabriel"));
            Si("8: un nombre con coma («Earth, Wind & Fire») es el mismo aunque Spotify junte con «, »", RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Earth, Wind & Fire", new[] { "Earth, Wind & Fire" }), "Earth, Wind & Fire") && RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Earth, Wind & Fire", null), "Earth, Wind & Fire"));
            Si("8: «Selena y Los Dinos» en el catalogo y solo «Selena» en Spotify: es suyo", RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Selena", new[] { "Selena" }), "Selena y Los Dinos"));
            RocolaOsSpotifyCatalogoDisco bm = d("Robert Nesta y Compañía", null); bm.ArtistasIds = new[] { "id-bob" };
            Si("8: el mismo id de Spotify manda aunque el nombre sea otro; con otro id y otro nombre, no", RocolaOsSpotifyCatalogoApi.DiscoDeArtista(bm, "Bob Marley", "id-bob") && !RocolaOsSpotifyCatalogoApi.DiscoDeArtista(bm, "Bob Marley", "id-otro") && !RocolaOsSpotifyCatalogoApi.DiscoDeArtista(bm, "Bob Marley"));
            Si("8: sin id, «Bob Marley & The Wailers» es «Bob Marley» y «KC & The Sunshine Band» es «KC and the Sunshine Band»; «Creedence & The Band» no es «Creed»",
                RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Bob Marley & The Wailers", null), "Bob Marley") && RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("KC & The Sunshine Band", null), "KC and the Sunshine Band") && !RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Creedence & The Band", null), "Creed"));
            Si("8: sin artista en el catalogo no se puede saber: vale (como antes)", RocolaOsSpotifyCatalogoApi.DiscoDeArtista(d("Quien Sea", null), ""));
        }

        // (2-12-2026) LAS PIEZAS DE LA REVISION DE LA API, EL CATALOGO EN MEMORIA Y EL BUSCADOR (paquete C) que se pueden probar sin la rocola entera; lo demas (las respuestas
        // tardias, el 403 y el 400 de las llaves, la portada callada, la pared recorrida, el teclear despacio...) va en las escenas de Pruebas/RocolaOs/catalogo/prueba.sh.
        // Las de la memoria en disco piden ROCOLA_IA_DATOS (una carpeta de prueba: la escena «unidades» de esa bateria); sin ella se saltan. La del tope del 429 va la ULTIMA
        // (deja a la API frenando el resto del proceso)
        private static void Revision2Dic()
        {
            // C12: la espera segun el ritmo con que se teclea
            Si("C12: a 100 ms entre letras (un teclado) o a 500 (el umbral) se espera lo de siempre, " + RocolaOsSpotifyCatalogoApi.EsperaBuscadorNuevoMs + " ms", RocolaOsSpotifyCatalogoApi.EsperaTrasTeclaMs(100) == RocolaOsSpotifyCatalogoApi.EsperaBuscadorNuevoMs && RocolaOsSpotifyCatalogoApi.EsperaTrasTeclaMs(500) == RocolaOsSpotifyCatalogoApi.EsperaBuscadorNuevoMs);
            Si("C12: a mas de 500 ms entre letras (las flechas de la rocola, casi 1 s por letra) se espera " + RocolaOsSpotifyCatalogoApi.EsperaTeclaLentaMs + " ms desde la ultima", RocolaOsSpotifyCatalogoApi.EsperaTrasTeclaMs(501) == RocolaOsSpotifyCatalogoApi.EsperaTeclaLentaMs && RocolaOsSpotifyCatalogoApi.EsperaTrasTeclaMs(900) == RocolaOsSpotifyCatalogoApi.EsperaTeclaLentaMs);
            // C14: las fusiones de pedidos iguales tienen tope
            int pedidos, resp;
            RocolaOsSpotifyCatalogoApi.PruebaJunta(8, out pedidos, out resp);
            Si("C14: 8 pedidos iguales se juntan en uno y los 8 reciben su respuesta (" + pedidos + " pedido, " + resp + " respuestas)", pedidos == 1 && resp == 8);
            RocolaOsSpotifyCatalogoApi.PruebaJunta(20, out pedidos, out resp);
            Si("C14: 20 pedidos iguales: ninguno lleva mas de " + (RocolaOsSpotifyCatalogoApi.TopeFusiones + 1) + " juntos (3 pedidos, y las 20 respuestas; salio " + pedidos + " y " + resp + ")", pedidos == 3 && resp == 20);
            // spotify-7: la cola del catalogo sale por niveles (abrir o buscar, la ficha, lo de fondo) y lo que espera 5 s sube
            string orden = RocolaOsSpotifyCatalogoApi.PruebaOrden(new[] { new[] { 2, 0 }, new[] { 2, 0 }, new[] { 1, 0 }, new[] { 2, 0 }, new[] { 2, 0 }, new[] { 0, 0 } });
            Si("spotify-7: lo recien abierto (el 6.o en llegar) sale primero, luego la ficha y el fondo en su orden (" + orden + ")", orden == "520134");
            orden = RocolaOsSpotifyCatalogoApi.PruebaOrden(new[] { new[] { 2, 11000 }, new[] { 1, 0 }, new[] { 2, 6000 }, new[] { 0, 0 } });
            Si("spotify-7: lo de fondo que lleva 5 s sube un nivel y 10 s dos: no se queda sin salir (" + orden + ")", orden == "0312");
            // C11 y C10: el diccionario de lo aprendido
            bool sincAntes = RocolaOsBuscador2.Sincrono; RocolaOsBuscador2.Sincrono = true;
            RocolaOsBuscador2Dic.OlvidaAprendido();
            long podas0 = RocolaOsBuscador2Dic.Podas;
            B2Aprendido[] a1 = new B2Aprendido[21999];
            for (int i = 0; i < a1.Length; i++) a1[i] = new B2Aprendido { Tipo = 2, Nombre = "tema numero " + i, De = "artista " + (i % 31) };
            RocolaOsBuscador2Dic.Aprende(a1);
            Si("C11: con 21 999 nombres (dentro del tope y su holgura) no se poda: ninguna ordenacion del diccionario, y al indice entran " + RocolaOsBuscador2Dic.MaxAprendidos, RocolaOsBuscador2Dic.Podas == podas0 && RocolaOsBuscador2Dic.AprendidosCuenta == RocolaOsBuscador2Dic.MaxAprendidos);
            B2Aprendido[] a2 = new B2Aprendido[300]; for (int i = 0; i < a2.Length; i++) a2[i] = new B2Aprendido { Tipo = 2, Nombre = "otro tema " + i, De = "artista " + (i % 31) };
            RocolaOsBuscador2Dic.Aprende(a2);
            Si("C11: pasados el tope y su holgura se poda UNA vez (" + (RocolaOsBuscador2Dic.Podas - podas0) + ") y quedan " + RocolaOsBuscador2Dic.MaxAprendidos, RocolaOsBuscador2Dic.Podas == podas0 + 1 && RocolaOsBuscador2Dic.AprendidosCuenta == RocolaOsBuscador2Dic.MaxAprendidos);
            RocolaOsBuscador2Dic.OlvidaAprendido(); podas0 = RocolaOsBuscador2Dic.Podas;
            List<KeyValuePair<B2Aprendido[], long>> lotes = new List<KeyValuePair<B2Aprendido[], long>>();
            for (int k = 0; k < 1500; k++) { B2Aprendido[] l = new B2Aprendido[25]; for (int i = 0; i < l.Length; i++) l[i] = new B2Aprendido { Tipo = 2, Nombre = "cancion " + k + " " + i, De = "artista " + (k % 97) }; lotes.Add(new KeyValuePair<B2Aprendido[], long>(l, 0)); }
            RocolaOsBuscador2Dic.AprendeLotes(lotes);
            Si("C11: las 1 500 busquedas del arranque (37 500 nombres) se aprenden en UNA pasada: " + (RocolaOsBuscador2Dic.Podas - podas0) + " poda (antes, una por busqueda)", RocolaOsBuscador2Dic.Podas == podas0 + 1 && RocolaOsBuscador2Dic.AprendidosCuenta == RocolaOsBuscador2Dic.MaxAprendidos);
            RocolaOsBuscador2Dic.OlvidaAprendido();
            RocolaOsSpotifyCatalogoBusqueda vieja = new RocolaOsSpotifyCatalogoBusqueda { Consulta = "x", Tomada = Environment.TickCount64 - (long)TimeSpan.FromDays(8).TotalMilliseconds };
            vieja.Artistas.Add(new RocolaOsSpotifyCatalogoArtista { Id = "a1", Nombre = "Artista Viejisimo" });
            RocolaOsSpotifyAprendeNombres.Llego(vieja);
            RocolaOsBuscador2Dic.ReconstruyeAprendido();
            Si("C10: lo aprendido de una busqueda guardada hace 8 dias NO rejuvenece al leerla (queda " + RocolaOsBuscador2Dic.AprendidosCuenta + ": ya paso de los 7 dias)", RocolaOsBuscador2Dic.AprendidosCuenta == 0);
            RocolaOsSpotifyCatalogoBusqueda reciente = new RocolaOsSpotifyCatalogoBusqueda { Consulta = "y", Tomada = Environment.TickCount64 - (long)TimeSpan.FromDays(6).TotalMilliseconds };
            reciente.Artistas.Add(new RocolaOsSpotifyCatalogoArtista { Id = "a2", Nombre = "Artista Reciente" });
            RocolaOsSpotifyAprendeNombres.Llego(reciente);
            RocolaOsBuscador2Dic.ReconstruyeAprendido();
            long hoy = RocolaOsBuscador2Dic.AprendidosCuenta;
            long reloj0 = DateTime.UtcNow.Ticks; RocolaOsBuscador2Dic.Reloj = () => reloj0 + TimeSpan.FromDays(1.5).Ticks;
            RocolaOsBuscador2Dic.ReconstruyeAprendido();
            Si("C10: la de hace 6 dias se aprende con sus 6 dias: sirve hoy (" + hoy + ") y 1,5 dias despues ya no (" + RocolaOsBuscador2Dic.AprendidosCuenta + ")", hoy == 1 && RocolaOsBuscador2Dic.AprendidosCuenta == 0);
            RocolaOsBuscador2Dic.Reloj = () => DateTime.UtcNow.Ticks; RocolaOsBuscador2Dic.OlvidaAprendido(); RocolaOsBuscador2.Sincrono = sincAntes;
            // C10 y C13: la memoria en disco (con ROCOLA_IA_DATOS)
            if (!RocolaOsSpotifyMemoria.Activa) Console.WriteLine("      (sin ROCOLA_IA_DATOS: se saltan las de la memoria en disco)");
            else Memoria();
            // S2 (2-12-2026): ocultar las canciones explicitas y la memoria de 7 dias de las paredes de artista (RocolaOs.SpotifyExplicitasPrueba.cs)
            RocolaOsSpotifyExplicitasPrueba.Corre(Si);
            // C5: un Retry-After enorme topa a 24 h (la ULTIMA: deja a la API frenando el resto del proceso)
            using (System.Net.Http.HttpResponseMessage r = new System.Net.Http.HttpResponseMessage((System.Net.HttpStatusCode)429))
            {
                r.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromDays(40));
                RocolaOsSpotifyCatalogoApi.Frenada(r);
            }
            long falta = RocolaOsSpotifyCatalogoApi.FrenaRestanteMs;
            Si("C5: un Retry-After de 40 dias frena como mucho 24 h (" + (falta / 3600000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " h)", RocolaOsSpotifyCatalogoApi.Frena && falta > 23 * 3600000L && falta <= 24 * 3600000L + 5000);
        }
        private static void Memoria()
        {
            string dir = RocolaOsSpotifyMemoria.CarpetaDePrueba;
            RocolaOsSpotifyCatalogoBusqueda b = new RocolaOsSpotifyCatalogoBusqueda { Consulta = "c10a" };
            b.Canciones.Add(new RocolaOsSpotifyCatalogoCancion { Id = "t1", Uri = "spotify:track:t1", Titulo = "Tema", Artista = "Artista", Disco = "Disco", DiscoId = "d1", DiscoUri = "spotify:album:d1", DuracionMs = 1000, Numero = 1 });
            RocolaOsSpotifyMemoria.GuardaBusqueda("c10a", b);
            string f = null; DateTime nuevo = DateTime.MinValue;
            foreach (string x in System.IO.Directory.GetFiles(dir, "busqueda-*.txt")) { DateTime t = System.IO.File.GetLastWriteTimeUtc(x); if (t > nuevo) { nuevo = t; f = x; } }
            Si("C10: la busqueda se guardo (" + (f == null ? "sin archivo" : System.IO.Path.GetFileName(f)) + ")", f != null);
            if (f == null) return;
            System.IO.File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-6.9));
            RocolaOsSpotifyCatalogoBusqueda l = RocolaOsSpotifyMemoria.Busqueda("c10a", "c10a", false);
            double dias = l == null ? -1 : (Environment.TickCount64 - l.Tomada) / 86400000.0;
            Si("C10: lo leido del disco lleva la fecha con la que se guardo (hace " + dias.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " dias, no 0): el buscador nuevo lo tira a los 7, no a los 14", l != null && dias > 6.8 && dias < 7.0);
            System.IO.File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-13));
            Si("C10: vencida hace 13 dias (menos de 2 veces los 7) aun se sirve si no hay red, y con red no", RocolaOsSpotifyMemoria.Busqueda("c10a", "c10a", true) != null && RocolaOsSpotifyMemoria.Busqueda("c10a", "c10a", false) == null);
            System.IO.File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-15));
            Si("C10: de hace 15 dias (mas de 2 veces los 7) ya no se sirve ni sin red (antes valia hasta 49 dias)", RocolaOsSpotifyMemoria.Busqueda("c10a", "c10a", true) == null);
            // C13: con el reloj del equipo mal no se limpia nada
            RocolaOsSpotifyMemoria.GuardaBusqueda("c10b", b);
            string g = null; DateTime n2 = DateTime.MinValue;
            foreach (string x in System.IO.Directory.GetFiles(dir, "busqueda-*.txt")) { DateTime t = System.IO.File.GetLastWriteTimeUtc(x); if (x != f && t > n2) { n2 = t; g = x; } }
            if (g == null) { Si("C13: la 2.a busqueda se guardo", false); return; }
            System.IO.File.SetLastWriteTimeUtc(g, DateTime.UtcNow.AddDays(-40));
            RocolaOsSpotifyMemoria.AhoraUtc = () => new DateTime(1970, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            RocolaOsSpotifyMemoria.Limpia();
            Si("C13: con el reloj del equipo en 1970 la limpieza no borra nada (el archivo de hace 40 dias sigue)", System.IO.File.Exists(g));
            RocolaOsSpotifyMemoria.AhoraUtc = () => DateTime.UtcNow;
            RocolaOsSpotifyMemoria.Limpia();
            Si("C13: con la hora buena si (el de hace 40 dias, mas de 2 veces su vida, se borra y la limpieza no gasto su plazo con el reloj malo)", !System.IO.File.Exists(g));
            LeerDeUna();
        }
        // (2-12-2026, R6) las busquedas guardadas al arrancar: leerlas, aprenderlas y soltarlas de una en una deja el MISMO diccionario que leerlas todas y aprenderlas de golpe, y no
        // tiene las 1 500 vivas a la vez
        private static void LeerDeUna()
        {
            string dir = RocolaOsSpotifyMemoria.CarpetaDePrueba;
            foreach (string x in System.IO.Directory.GetFiles(dir, "busqueda-*.txt")) System.IO.File.Delete(x);
            const int N = 1500, POR = 25;
            for (int k = 0; k < N; k++)
            {
                RocolaOsSpotifyCatalogoBusqueda b = new RocolaOsSpotifyCatalogoBusqueda { Consulta = "r6-" + k };
                for (int i = 0; i < POR; i++)
                    b.Canciones.Add(new RocolaOsSpotifyCatalogoCancion { Id = "t" + k + "_" + i, Uri = "spotify:track:t" + k + "_" + i, Titulo = "Tema " + (i % 7 == 0 ? "Compartido " + (k % 40) : "Unico " + k + " " + i) + " ñandú", Artista = "Artista " + (k % 97) + " Ángel", Disco = "Disco " + (k % 211), DiscoId = "d" + (k % 211), DiscoUri = "spotify:album:d" + (k % 211), DuracionMs = 1000, Numero = i + 1 });
                if (k % 5 == 0) b.Artistas.Add(new RocolaOsSpotifyCatalogoArtista { Id = "a" + k, Uri = "spotify:artist:a" + k, Nombre = "Solista " + (k % 300) });
                RocolaOsSpotifyMemoria.GuardaBusqueda("r6-" + k, b);
            }
            string[] archivos = System.IO.Directory.GetFiles(dir, "busqueda-*.txt");
            Si("R6: se guardaron " + N + " busquedas de " + POR + " canciones para la prueba (" + archivos.Length + " archivos)", archivos.Length == N);
            for (int i = 0; i < archivos.Length; i++) System.IO.File.SetLastWriteTimeUtc(archivos[i], DateTime.UtcNow.AddMinutes(-(1 + i)));   // (cada una con su hora: el orden de lectura es el de siempre)
            bool sinc = RocolaOsBuscador2.Sincrono; RocolaOsBuscador2.Sincrono = true;
            long ahora = DateTime.UtcNow.Ticks;
            // 1) como antes: todas leidas y vivas, aprendidas de golpe
            RocolaOsBuscador2Dic.OlvidaAprendido();
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); long m0 = GC.GetTotalMemory(true);
            List<RocolaOsSpotifyCatalogoBusqueda> todas = RocolaOsSpotifyMemoria.BusquedasGuardadas(1500);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); long vivasTodas = GC.GetTotalMemory(true) - m0;
            List<KeyValuePair<B2Aprendido[], long>> lotes = new List<KeyValuePair<B2Aprendido[], long>>(todas.Count);
            foreach (RocolaOsSpotifyCatalogoBusqueda b in todas) lotes.Add(new KeyValuePair<B2Aprendido[], long>(RocolaOsSpotifyAprendeNombres.Nombres(b), RocolaOsSpotifyAprendeNombres.EdadTicks(b)));
            int leidasTodas = todas.Count; todas = null;
            RocolaOsBuscador2Dic.AprendeLotes(lotes, ahora);
            lotes = null;
            List<string> a = RocolaOsBuscador2Dic.VuelcaAprendido(); List<string> ia = RocolaOsBuscador2Dic.VuelcaIndiceAprendido();
            // 2) como ahora: cada una se lee, se aprende y se suelta antes de leer la siguiente
            RocolaOsBuscador2Dic.OlvidaAprendido();
            List<WeakReference> vistasRef = new List<WeakReference>(); int vistas = 0, maxVivas = 0;
            int leidasUna = RocolaOsSpotifyMemoria.BusquedasGuardadas(1500, delegate (RocolaOsSpotifyCatalogoBusqueda b)
            {
                RocolaOsBuscador2Dic.AprendeLotes(new List<KeyValuePair<B2Aprendido[], long>> { new KeyValuePair<B2Aprendido[], long>(RocolaOsSpotifyAprendeNombres.Nombres(b), RocolaOsSpotifyAprendeNombres.EdadTicks(b)) }, ahora);
                vistasRef.Add(new WeakReference(b));
                if (++vistas % 150 == 0)
                {
                    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    int vivas = 0; for (int i = 0; i < vistasRef.Count; i++) if (vistasRef[i].IsAlive) vivas++;
                    maxVivas = Math.Max(maxVivas, vivas);
                }
            });
            List<string> bb = RocolaOsBuscador2Dic.VuelcaAprendido(); List<string> ib = RocolaOsBuscador2Dic.VuelcaIndiceAprendido();
            // lo que se ve (sugerir y corregir) sale del indice: tiene que ser el mismo, cosa por cosa y en el mismo orden. El diccionario puede guardar, de una en una, hasta su holgura (2 000) mas de
            // lo mas viejo antes de podarse: esas no entran al indice (solo las 20 000 mas nuevas)
            bool igual = ia.Count == ib.Count && ia.Count > 0; int dif = -1;
            for (int i = 0; igual && i < ia.Count; i++) if (ia[i] != ib[i]) { igual = false; dif = i; }
            // el diccionario: las mismas fichas (lo normalizado y la edad, esta con un margen: sale de la hora de lectura) para cada una de las que quedaron de golpe (de una en una pueden quedar
            // hasta 2 000 mas, las mas viejas)
            Dictionary<string, string> porClaveB = new Dictionary<string, string>();
            foreach (string f in bb) porClaveB[f.Substring(0, f.IndexOf('\t'))] = f;
            bool igualDic = a.Count > 0 && bb.Count >= a.Count; int difDic = 0;
            foreach (string f in a)
            {
                string g; if (!porClaveB.TryGetValue(f.Substring(0, f.IndexOf('\t')), out g)) { igualDic = false; difDic++; continue; }
                int ua = f.LastIndexOf('\t'), ub = g.LastIndexOf('\t'); long ta, tb; long.TryParse(f.Substring(ua + 1), out ta); long.TryParse(g.Substring(ub + 1), out tb);
                if (f.Substring(0, ua) != g.Substring(0, ub) || Math.Abs(ta - tb) > TimeSpan.FromSeconds(5).Ticks) { igualDic = false; difDic++; }
            }
            Si("R6: leidas " + leidasTodas + " de golpe y " + leidasUna + " de una en una, el indice de lo aprendido (" + ia.Count + " nombres) es el mismo, en el mismo orden" + (igual ? "" : " (difiere en " + dif + ")"), igual && leidasTodas == leidasUna && leidasUna == N);
            Si("R6: y las fichas del diccionario (lo normalizado, el nombre, el de y el disco; " + a.Count + " de golpe y " + bb.Count + " de una en una: sin podar antes de pasar de 22 000) son las mismas" + (igualDic ? "" : " (difieren " + difDic + ")"), igualDic);
            Console.WriteLine("      memoria viva de las busquedas leidas: todas a la vez " + (vivasTodas / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB; de una en una, como mucho " + maxVivas + " de las " + N + " vivas en las 10 veces que se miro");
            Si("R6: de una en una no quedan vivas las " + N + " busquedas (como mucho " + maxVivas + " a la vez; de golpe, todas: " + (vivasTodas / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB)", maxVivas <= 2);
            RocolaOsBuscador2Dic.OlvidaAprendido(); RocolaOsBuscador2.Sincrono = sinc;
            foreach (string x in System.IO.Directory.GetFiles(dir, "busqueda-*.txt")) System.IO.File.Delete(x);
        }
    }
}
