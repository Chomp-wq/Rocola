// (la 59, pantalla-3) LA PRUEBA DEL DISCO DORADO ARMADO CON LA BIBLIOTECA ARMANDOSE (parte de `rocola-xp --prueba-buscador-spotify`): sin la rocola entera, con un Form1 sin
// arrancar y solo lo que usa la casilla del dorado. Mientras se arma la biblioteca tus canciones de ese artista no estan; el disco se marca y, ya con la biblioteca lista,
// al abrir otra vez su pared se arma de nuevo y encuentra tu cancion (antes se quedaba con las de Spotify toda la sesion)
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        internal static void RocolaOsPruebaDoradoBiblioteca(Action<string, bool> si)
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            f.rocolaOsSpDiscos = new Dictionary<string, Album>(StringComparer.Ordinal);
            f.rocolaOsSpDeDisco = new Dictionary<Album, RocolaOsSpotifyCatalogoDisco>();
            Album mio = new Album { Folder = "/musica/Sendero/Otro Disco", Name = "Otro Disco", Artist = "Sendero", Letter = 'S' };
            mio.Tracks.Add(new Track { Path = "/musica/Sendero/Otro Disco/01 Canto Firme 1.mp3", Title = "Canto Firme 1", Artist = "Sendero", Album = "Otro Disco" });
            f.albums = new List<Album> { mio };

            // 1) la biblioteca se esta armando: la primera pagina llega y tus canciones aun no estan
            f.libBuilding = true;
            Album a = f.RocolaOsSpotifyCancionesAlbum("art68", "Sendero", null);
            RocolaOsSpotifyCancionesDe c = f.rocolaOsSpCancionesDe[a];
            f.RocolaOsDoradoArmaTuyas(c);
            si("pantalla-3: armado con la biblioteca armandose: sin tus canciones y marcado para rehacerse", c.Tuyas != null && c.Tuyas.Count == 0 && c.SinBiblioteca);
            a.Tracks.Add(new Track { Path = "spotify:track:can96801", Title = "Canto Firme 1", Artist = "Sendero" });   // (entro como de Spotify)
            Album a1 = f.RocolaOsSpotifyCancionesAlbum("art68", "Sendero", null);
            si("pantalla-3: con la biblioteca aun armandose, abrirlo otra vez no lo rehace", ReferenceEquals(a1, a) && ReferenceEquals(f.rocolaOsSpCancionesDe[a], c) && a.Tracks.Count == 1);

            // 2) ya con la biblioteca lista: abrir otra vez su pared lo arma de nuevo (el mismo disco, sin lo de antes) y ahora si encuentra tu cancion
            f.libBuilding = false;
            Album a2 = f.RocolaOsSpotifyCancionesAlbum("art68", "Sendero", null);
            RocolaOsSpotifyCancionesDe c2 = f.rocolaOsSpCancionesDe[a2];
            si("pantalla-3: con la biblioteca lista se arma otra vez (el mismo disco, vacio, con su estado nuevo)", ReferenceEquals(a2, a) && !ReferenceEquals(c2, c) && a.Tracks.Count == 0);
            f.RocolaOsDoradoArmaTuyas(c2);
            si("pantalla-3: y ahora encuentra tu cancion de ese artista (suena desde tu MP3)", c2.Tuyas != null && c2.Tuyas.Count == 1 && !c2.SinBiblioteca);
            Album a3 = f.RocolaOsSpotifyCancionesAlbum("art68", "Sendero", null);
            si("pantalla-3: armado con la biblioteca lista, ya no se vuelve a rehacer", ReferenceEquals(a3, a) && ReferenceEquals(f.rocolaOsSpCancionesDe[a], c2));

            // 3) marcado pero pidiendo algo a Spotify: se espera (no se tira lo que esta llegando)
            f.libBuilding = true;
            Album b = f.RocolaOsSpotifyCancionesAlbum("art70", "Lluvia Breve", null);
            RocolaOsSpotifyCancionesDe cb = f.rocolaOsSpCancionesDe[b];
            f.RocolaOsDoradoArmaTuyas(cb);
            cb.Pidiendo = true;
            f.libBuilding = false;
            f.RocolaOsSpotifyCancionesAlbum("art70", "Lluvia Breve", null);
            si("pantalla-3: marcado pero pidiendo: no se rehace hasta que llegue", ReferenceEquals(f.rocolaOsSpCancionesDe[b], cb));
        }
    }
}
