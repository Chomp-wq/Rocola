// LA FICHA Y EL LETRERO DE UN DISCO DE SPOTIFY SIN SU LISTA (6-12-2026; la peticion del dueno: «en una pared de discos virtual, en la ficha que aparece
// encima de un disco para decir que canciones contiene, esta ficha saldra con cero canciones [...] nunca debe faltar informacion»).
// LA CAUSA: g52 (RocolaOsSpotifyCatalogoElegido, RocolaOs.SpotifyCatalogo.cs) pedia las canciones del disco elegido con el freno de la revision del
// 2-12-2026 (una cada 3 s y 6 por pared); los demas discos se quedaban con Tracks vacio y XP (CuentaDisco, PantallaVivaGpu.cs) cuenta Tracks.Count:
// «0 canciones» y una lista vacia. Ahora el elegido se pide YA y, mientras la lista no esta, la ficha y el letrero dicen la verdad:
//   - con el numero de canciones si el disco lo trajo (total_tracks de la respuesta de los discos de un artista o de la busqueda): «N canciones»;
//   - si no, «Cargando canciones…»; y si no se puede (sin llave, sin red, 429 o la peticion fallo): «Spotify no disponible ahora» (el aviso de siempre).
// Y la lista de la ficha dice en su cabecera lo mismo («CARGANDO CANCIONES…»). Al llegar la lista, XP vuelve a contar (generoVer, duracionesVer).
// Tres ganchos de una linea en Codigo/PantallaVivaGpu.cs (g910: CuentaDisco, g911: TextoFoco, g912: la cabecera de la lista de PintaFicha).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        private readonly HashSet<Album> rocolaOsSpFichaFallo = new HashSet<Album>();   // los elegidos cuya peticion no llego (se vuelven a pedir a los 15 s)
        private Album rocolaOsFichaUltimo; private int rocolaOsFichaUltimoEstado;
        // lo que dice el hueco de la lista ahora: 0 nada (de XP), 1 cargando, 2 no disponible, 3 «sin canciones» (acabo sin ninguna), y los numeros de canciones que se sabian
        private static volatile int rocolaOsFichaEstado; private static volatile int rocolaOsFichaTotal;

        // 0 = lo de XP; 1 = «Cargando»; 2 = «Spotify no disponible ahora». Y cuantas canciones trae (0 = no se sabe)
        private int RocolaOsFichaEstadoDe(Album a, out int total)
        {
            total = 0;
            if (a == null || !RocolaOsSpotifyCatalogoVa || !RocolaOsEsSpotify(a) || a.Tracks.Count > 0 || RocolaOsPgEsDelCatalogo(a)) return 0;
            RocolaOsSpotifyCatalogoDisco d;
            if (!rocolaOsSpDeDisco.TryGetValue(a, out d) || d.Canciones != null) return 0;   // (con la lista y sin canciones: todas escondidas, lo de XP)
            total = d.NumCanciones > 0 ? d.NumCanciones : 0;
            if (!RocolaOsSpotifyCatalogoApi.HayLlave || rocolaOsSpFichaFallo.Contains(a)) return 2;
            if (RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.SinRed) return 2;
            RocolaOsSpotifyCancionesDe cd;
            long t;
            // («canciones»: su peticion termino sin traer nada)
            if (d.Tipo == "canciones" && rocolaOsSpCancionesDe != null && rocolaOsSpCancionesDe.TryGetValue(a, out cd) && !cd.Pidiendo && cd.Siguiente == 0
                && rocolaOsSpPedidoElegido != null && rocolaOsSpPedidoElegido.TryGetValue(a, out t)) return 2;
            // (7-12-2026, la 55, E1) la peticion ACABO y no dejo ninguna (todas de otro artista, todas explicitas escondidas o Spotify no dio nada): ya no «Cargando» para siempre
            // (la 59, punto 6) «No hay canciones» solo si tambien se miraron sus discos (o no tiene): si no se pudo completar (el tope de peticiones), «no disponible ahora»
            if (d.Tipo == "canciones" && rocolaOsSpCancionesDe != null && rocolaOsSpCancionesDe.TryGetValue(a, out cd) && cd.Acabado && !cd.Pidiendo && a.Tracks.Count == 0) return cd.SinMasDiscos ? 3 : 2;
            return 1;
        }
        // al mirar el disco elegido (cada cuadro, desde g52): si cambio lo que la ficha va a decir, XP la vuelve a hacer
        private void rocolaOsFichaPonEstado(Album a)
        {
            int total, e = RocolaOsFichaEstadoDe(a, out total);
            int clave = e * 100000 + total;
            if (ReferenceEquals(a, rocolaOsFichaUltimo) && clave == rocolaOsFichaUltimoEstado) return;
            rocolaOsFichaUltimo = a; rocolaOsFichaUltimoEstado = clave;
            duracionesVer++; generoVer++;
            if (e != 0) RocolaOs.Apunta("spotify_ficha", "«" + a.Name + "»: la ficha dice " + RocolaOsFichaTextoDe(e, total));   // (las pruebas miran que nunca diga «0 canciones»)
        }
        internal const string RocolaOsFichaSinCanciones = "No hay canciones de este artista en Spotify";
        private static string RocolaOsFichaTextoDe(int e, int n)
        {
            string c = n.ToString(CultureInfo.InvariantCulture) + (n == 1 ? " canción" : " canciones");
            if (e == 3) return RocolaOsFichaSinCanciones;
            if (e == 2) return n > 0 ? c + " · Spotify no disponible ahora" : "Spotify no disponible ahora";
            return n > 0 ? c : "Cargando canciones…";
        }

        // g910 (CuentaDisco): el disco que se esta contando (las canciones que de verdad trae ya vienen en `canciones`)
        private void RocolaOsFichaMarca(Album a, int canciones)
        {
            int total, e = canciones > 0 ? 0 : RocolaOsFichaEstadoDe(a, out total);
            if (e == 0) { rocolaOsFichaEstado = 0; rocolaOsFichaTotal = 0; return; }
            RocolaOsFichaEstadoDe(a, out total);
            rocolaOsFichaEstado = e; rocolaOsFichaTotal = total;
        }
        // g911 (TextoFoco): «N canciones» de XP, o lo que toca mientras no esta la lista
        internal static string RocolaOsFichaTexto(int canciones)
        {
            int e = rocolaOsFichaEstado, n = rocolaOsFichaTotal;
            if (canciones <= 0 && e != 0) return RocolaOsFichaTextoDe(e, n);
            return canciones + (canciones == 1 ? " canción" : " canciones");
        }
        // g912 (PintaFicha): el titulo de la lista; sin filas y esperando, dice que carga
        internal static string RocolaOsFichaCabecera(string[] filas, string cabecera)
        {
            if (filas != null && filas.Length > 0 || rocolaOsFichaEstado == 0) return cabecera;
            return rocolaOsFichaEstado == 2 ? "SPOTIFY NO DISPONIBLE AHORA" : rocolaOsFichaEstado == 3 ? "NO HAY CANCIONES EN SPOTIFY" : "CARGANDO CANCIONES…";
        }

        // ================================================ EL RENGLON DEL DISCO ABIERTO (6-12-2026)
        // Un disco de Spotify abierto cuyas canciones aun no llegan no deja la lista vacia: lleva UN renglon tenue («Cargando canciones…» o, si la
        // peticion fallo, hay freno del 429 o no hay red, «Spotify no disponible ahora»), con la letra de las filas. No es una cancion: PONER y las
        // flechas no hacen nada y no cobran (g42, RocolaOsSpotifyCatalogoPone). Lo decide el mismo estado de la ficha; al llegar la lista, XP la
        // vuelve a poner entera (LlegoDisco) y la fila elegida es la primera cancion.
        internal const string RocolaOsFichaFilaRuta = "spotify:track:·cargando";
        private static readonly Track rocolaOsFichaFila = new Track { Path = RocolaOsFichaFilaRuta, Title = "", Artist = "", Album = "" };
        private static bool RocolaOsFichaEsFila(Track t) { return t != null && ReferenceEquals(t, rocolaOsFichaFila); }
        // g913 (EnterAlbum): despues de poner las canciones del disco (si no hay ninguna aun, el renglon)
        private void RocolaOsFichaFilaCarga(Album a)
        {
            RocolaOsDpOrdena(a);   // (la 59, disco_pedidas) la lista recien llena, como un top (RocolaOs.DiscoPedidas.cs)
            if (songItems.Count > 0 || a == null) return;
            int total, e = RocolaOsPgEsDelCatalogo(a) ? (rocolaOsPgAbriendo.Contains(a) ? 1 : 2) : RocolaOsFichaEstadoDe(a, out total);   // (23-12-2026) los de la pared con el catalogo tambien: su lista viene en camino o no llego
            if (e == 0) return;
            PonTextoFila(e);
            songItems.Add(rocolaOsFichaFila);
            RocolaOs.Apunta("spotify_ficha", "«" + a.Name + "»: abierto, el renglon dice " + RocolaOsFichaFilaTexto(e));
        }
        private static void PonTextoFila(int e)
        {
            lock (RocolaOsSpotifyCatalogoNombres.PorRuta) RocolaOsSpotifyCatalogoNombres.PorRuta[RocolaOsFichaFilaRuta] = RocolaOsFichaFilaTexto(e);
        }
        private static string RocolaOsFichaFilaTexto(int e) { return e == 2 ? RocolaOsSpDisp.Aviso : e == 3 ? "Sin canciones en Spotify" : "Cargando canciones…"; }   // (el renglon de dentro va en letra de fila: el texto largo de la ficha no cabria)
        private void RocolaOsFichaFilaRepinta() { songList.EsperaVer++; songList.Datos++; songList.OlvidaPagina(); songList.Invalidate(); }   // el texto del renglon cambio: entra en las firmas de lo horneado
        // cambio el estado (fallo, freno): el renglon de la lista abierta lo dice
        private void RocolaOsFichaFilaRefresca(Album a)
        {
            if (panelSongs == null || !panelSongs.Visible || !ReferenceEquals(currentAlbum, a) || songItems.Count != 1 || !ReferenceEquals(songItems[0] as Track, rocolaOsFichaFila)) return;
            int total, e = RocolaOsFichaEstadoDe(a, out total);
            if (e == 0) return;
            PonTextoFila(e);
            RocolaOs.Apunta("spotify_ficha", "«" + a.Name + "»: abierto, el renglon dice " + RocolaOsFichaFilaTexto(e));
            RocolaOsFichaFilaRepinta();
        }
    }
}
