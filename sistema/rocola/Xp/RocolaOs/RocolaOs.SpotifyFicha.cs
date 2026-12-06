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
        // lo que dice el hueco de la lista ahora: 0 nada (de XP), 1 cargando, 2 no disponible, y los numeros de canciones que se sabian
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
        private static string RocolaOsFichaTextoDe(int e, int n)
        {
            string c = n.ToString(CultureInfo.InvariantCulture) + (n == 1 ? " canción" : " canciones");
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
            return rocolaOsFichaEstado == 2 ? "SPOTIFY NO DISPONIBLE AHORA" : "CARGANDO CANCIONES…";
        }
    }
}
