// LA ORDEN DE PRUEBA DE LO DE SPOTIFY EN EL BUSCADOR NUEVO (encargo S; RocolaOs.BuscadorEspera.cs): `rocola-xp --prueba-buscador-spotify`. Lo que se puede comprobar sin
// la rocola entera: que tu artista se reconozca aunque el nombre no sea igual («Beatles» = «The Beatles»), y como puntua el motor lo que contesta Spotify (el
// artista, una cancion, un disco, lo que no tiene que ver, y que su puesto en la respuesta haga de fama). Lo demas (los tiempos, las casillas, el orden de la lista
// y que no se mueva nada al llegar) va en la bateria Pruebas/RocolaOs/catalogo/prueba.sh, escenas espera, espera1080 y viejo.
using System;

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
            Console.WriteLine();
            Console.WriteLine("RESULTADO: " + bien + " BIEN, " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
