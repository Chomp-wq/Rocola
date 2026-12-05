// LETRAS MAS GRANDES EN LAS TARJETAS DEL BUSCADOR (Rocola OS; peticion del dueno del 5-12-2026, con una foto del bar a 1280x1024: «a la gente les cuesta
// leer»; y «cuando se busca un artista [...] saldra que solo tiene un disco, mejor que ya no salga ese dato y aprovecha para hacer mas grande el nombre
// del artista y el texto Artista en esa casilla»). Funcion «buscador_letra», encendida de fabrica; apagada o sin ROCOLA_OS, las tarjetas de XP tal cual.
//   1. Las tarjetas de ARTISTA (tuyas y de Spotify) ya no llevan el renglon «N discos · M canciones»: el rotulo ARTISTA y el nombre son mas grandes
//      y quedan centrados en la tarjeta.
//   2. En todas las tarjetas de resultados (artista, disco, cancion, video, las de Spotify y las casillas «BUSCANDO EN SPOTIFY») el rotulo, el titulo y el
//      renglon de abajo salen mas grandes (lo que ya tenia XP: 11, 17 y 12 px a la escala 1; ahora 12, 18 y 14; el artista: 14 y 23). La tarjeta, su
//      portada y todo lo demas no cambian de tamano ni de sitio; un nombre que no cabe lleva puntos suspensivos como siempre.
// Las letras se hacen una vez por medida de pantalla (con las de XP, AseguraFuentes): nada por cuadro. Ganchos: g900 (las letras), g901 (sin la cuenta),
// g902 y g903 (las letras del artista, solo durante su tarjeta).
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsBuscadorLetra
    {
        internal const string Funcion = "buscador_letra";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "letras mas grandes en las tarjetas de resultados del buscador y artistas sin la cuenta de discos (5-12-2026)",
                DeFabrica = true,
            });
        }
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }
        // tamanos a la escala 1 (px): rotulo, titulo, renglon de abajo; y del artista: rotulo y nombre
        internal const float Tipo = 12f, Titulo = 18f, Sub = 14f, ArtistaTipo = 14f, ArtistaNombre = 23f;
    }

    public partial class Form1
    {
        private partial class SearchOverlay
        {
            private Rocola.Nativo.Letra rocolaOsFnTipoA, rocolaOsFnTitA;   // las del artista
            private Rocola.Nativo.Letra rocolaOsGuTipo, rocolaOsGuTit;     // las normales mientras dura la tarjeta de un artista
            private bool rocolaOsEnArtista;

            // g900: tras hacer las letras de XP, las tres de las tarjetas pasan a las grandes (y se hacen las del artista)
            private void RocolaOsLetraGrande(float s)
            {
                if (rocolaOsFnTipoA != null) { rocolaOsFnTipoA.Dispose(); rocolaOsFnTipoA = null; }
                if (rocolaOsFnTitA != null) { rocolaOsFnTitA.Dispose(); rocolaOsFnTitA = null; }
                if (!RocolaOsBuscadorLetra.Activa) return;
                if (fnTipo != null) fnTipo.Dispose();
                if (fnTitulo != null) fnTitulo.Dispose();
                if (fnSub != null) fnSub.Dispose();
                fnTipo = Letra(RocolaOsBuscadorLetra.Tipo * s, 10f, true, false);
                fnTitulo = Letra(RocolaOsBuscadorLetra.Titulo * s, 13f, true, false);
                fnSub = Letra(RocolaOsBuscadorLetra.Sub * s, 11f, false, false);
                rocolaOsFnTipoA = Letra(RocolaOsBuscadorLetra.ArtistaTipo * s, 11f, true, false);
                rocolaOsFnTitA = Letra(RocolaOsBuscadorLetra.ArtistaNombre * s, 15f, true, false);
            }
            // g901: la cuenta de discos y canciones de un artista ya no se ensena
            private static bool RocolaOsSinCuenta() { return RocolaOsBuscadorLetra.Activa; }
            // g902: al empezar la tarjeta, si es de un artista, sus letras grandes (se devuelven en g903)
            private void RocolaOsArtistaLetras(SearchItem it)
            {
                if (rocolaOsFnTitA == null || it == null || it.Kind != 0 || rocolaOsEnArtista) return;
                rocolaOsEnArtista = true; rocolaOsGuTipo = fnTipo; rocolaOsGuTit = fnTitulo;
                fnTipo = rocolaOsFnTipoA; fnTitulo = rocolaOsFnTitA;
            }
            // g903: al acabar la tarjeta, las de siempre
            private void RocolaOsArtistaVuelve()
            {
                if (!rocolaOsEnArtista) return;
                rocolaOsEnArtista = false; fnTipo = rocolaOsGuTipo; fnTitulo = rocolaOsGuTit; rocolaOsGuTipo = null; rocolaOsGuTit = null;
            }
        }
    }
}
