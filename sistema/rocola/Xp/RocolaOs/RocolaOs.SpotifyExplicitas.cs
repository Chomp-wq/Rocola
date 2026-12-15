// OCULTAR LAS CANCIONES EXPLICITAS DE SPOTIFY (Rocola OS, modo Spotify; la lista del dueno del 2-12-2026, numero 9: «en un billar con familias quiero poder
// esconderlas»; FASE11_catalogo.md, «Ocultar las canciones explicitas»). Spotify marca cada cancion con «explicit» y hasta hoy el programa lo ignoraba.
//
// LA CLAVE: spotify_sin_explicitas= en rocola_os.txt (0 de fabrica: todo como siempre; Ctrl+F3 -> Spotify -> «Ocultar las canciones explicitas de Spotify»;
// vale al momento: la siguiente busqueda, el siguiente disco que se abre y la siguiente pared ya salen sin ellas; lo que ya esta en pantalla no se rehace).
//
// QUE SE ESCONDE (solo canciones de Spotify; tu musica y la sustitucion invisible -tu MP3 sonando desde su misma grabacion- NO cambian):
//   - los resultados del buscador (el orden y las casillas de lo demas no cambian: lo que entra donde iba una escondida es lo siguiente de la lista de siempre);
//   - la lista de un disco o lista de Spotify (el disco sale con las demas; si TODAS lo son, al abrirlo avisa «Este disco solo tiene canciones explícitas» y no se abre);
//   - el disco dorado «Lo mejor de ARTISTA» (con una excepcion: una explicita que tienes TU en MP3 sigue en su sitio, suena desde tu archivo);
//   - los atajos «Tus mas escuchadas» y «Escuchado hace poco», y las tarjetas de Genius.
// NUNCA SE PIDE NI SE COBRA: ademas del filtro, la pedida de una explicita se rechaza donde se pide (RocolaOsSpotifyCatalogoPide y RocolaOsSpotifyPide), sin
// cobrar, por si queda una lista vieja en pantalla.
//
// LO QUE NO SE SABE NO SE ENSENA NI SE ESCONDE A CIEGAS: cada cancion guarda su «explicit» (1, 0 o -1 «no se sabe»; la memoria en disco, en un campo mas al final
// de la linea de la cancion). Lo guardado ANTES de esta version (o lo que Spotify conteste sin el campo) es -1:
//   - con el interruptor encendido, una busqueda, un disco o una pagina con alguna cancion sin saber NO se sirve de memoria ni del disco: se vuelve a pedir a
//     Spotify (una peticion mas, una sola vez por cosa; con la red caida o frenada se sirve la vieja y lo que no se sabe NO sale);
//   - una cancion -1 nunca sale mientras el interruptor este encendido.
// Apagado, nada de esto se mira: ni se compara, ni se vuelve a pedir nada, ni cambia ninguna lista.
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsSpotifyExplicitas
    {
        internal const string Clave = "spotify_sin_explicitas";
        // (pruebas) -1 = lo que diga rocola_os.txt; 0 apagada; 1 encendida
        internal static volatile int ForzadaPrueba = -1;
        private static int sinCampo, avisado;

        // ¿esta encendido el interruptor? (la clave de rocola_os.txt; se lee a cada vez: lo que cambia Ctrl+F3 vale al momento)
        internal static bool Encendida
        {
            get
            {
                int f = ForzadaPrueba;
                if (f >= 0) return f == 1;
                try { return RocolaOs.AjusteSiNo(Clave); } catch { return false; }
            }
        }

        // lo que dice Spotify: 1 / 0 / -1 (sin el campo o con otra cosa)
        internal static int DeJson(JsonElement t)
        {
            JsonElement e;
            if (t.ValueKind == JsonValueKind.Object && t.TryGetProperty("explicit", out e))
            {
                if (e.ValueKind == JsonValueKind.True) return 1;
                if (e.ValueKind == JsonValueKind.False) return 0;
            }
            // Spotify no dijo «explicit»: con el interruptor encendido esas canciones no saldrian (no se sabe); se apunta UNA vez para que se vea en la bitacora
            if (Interlocked.Increment(ref sinCampo) == 1 && Interlocked.Exchange(ref avisado, 1) == 0)
                RocolaOs.Apunta("spotify_catalogo", "Spotify contesto una cancion sin el campo «explicit»: con «Ocultar las canciones explicitas» encendido esas no saldrian (no se sabe si lo son)");
            return -2;   // (S2) -2: Spotify NO lo dijo en esta respuesta (volver a pedir no serviria de nada); -1: lo guardado de antes en el disco (ahi si se vuelve a pedir)
        }
        internal static int SinCampo { get { return Volatile.Read(ref sinCampo); } }

        // ¿esta cancion se esconde AHORA? (encendido y no se sabe que NO es explicita)
        internal static bool Oculta(RocolaOsSpotifyCatalogoCancion c) { return c != null && ((Encendida && c.Explicita != 0) || RocolaOsAliasEsconder.Spotify(c.Uri, c.DiscoUri)); }   // (la 55, X10) o escondida por el dueno desde el telefono (RocolaOs.Dueno55Esconder.cs)
        // lo mismo con el interruptor ya leido (para los bucles)
        internal static bool Oculta(RocolaOsSpotifyCatalogoCancion c, bool encendida) { return c != null && ((encendida && c.Explicita != 0) || RocolaOsAliasEsconder.Spotify(c.Uri, c.DiscoUri)); }
        // la que de verdad se sabe explicita (para el diccionario del buscador: no se sugiere lo que luego no sale)
        internal static bool EsExplicita(RocolaOsSpotifyCatalogoCancion c) { return c != null && Encendida && c.Explicita == 1; }

        // ¿alguna de la lista no se sabe? (la lista de antes de esta version, leida del disco)
        internal static bool HayDesconocidas(List<RocolaOsSpotifyCatalogoCancion> l)
        {
            if (l == null) return false;
            for (int i = 0; i < l.Count; i++) if (l[i] != null && l[i].Explicita == -1) return true;   // solo lo del disco de antes: lo que Spotify no dijo (-2) no se pide otra vez en cada busqueda
            return false;
        }

        // cuantas de la lista se esconden ahora (para la bitacora)
        internal static int CuantasOcultas(List<RocolaOsSpotifyCatalogoCancion> l)
        {
            if (l == null || !Encendida) return 0;
            int n = 0;
            for (int i = 0; i < l.Count; i++) if (l[i] != null && l[i].Explicita != 0) n++;
            return n;
        }
    }
}
