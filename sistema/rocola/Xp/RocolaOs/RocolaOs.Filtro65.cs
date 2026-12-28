// (la 65) LOS FILTROS DEL BUSCADOR: Todo, Canciones, Discos, Artistas. La logica (el dibujo y los botones van aparte). Clave «busca_filtros» (rocola_os.txt), encendida;
// apagada, sin botones. El filtro vale para TODO lo encontrado (lo tuyo mas alla de las 40 y los 10 de cada tipo que Spotify ya contesto) y no pide nada: rehace la
// lista con lo que ya se tiene (RocolaOs.Orden65.cs).
#if ROCOLA_GPU
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsBusca65
    {
        internal const string Mejor = "busca_mejor", Filtros = "busca_filtros";
        internal static bool? PruebaMejor;   // (las pruebas: comparar el orden nuevo con el de la 64 sin reabrir)
        internal static bool VaMejor { get { return PruebaMejor ?? RocolaOs.Encendida(Mejor); } }
        internal static bool? PruebaFiltros;   // («busca_filtros» la registra quien la dibuja: RocolaOs.Filtro65Pinta.cs)
        internal static bool VaFiltros { get { return PruebaFiltros ?? RocolaOs.Encendida(Filtros); } }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = Mejor, Que = "el orden nuevo del buscador: todas las palabras, dos nombres, el mismo nombre por quien es y de todo en la primera pantalla", DeFabrica = true });
            RocolaOsOrdenes.Si("--prueba-busca65", RocolaOsBusca65Prueba.Prueba);
        }
    }

    public partial class Form1
    {
        internal const int F65Todo = 0, F65Canciones = 1, F65Discos = 2, F65Artistas = 3;
        private int rocolaOsF65;                              // el filtro puesto (vuelve a 0 al cambiar lo escrito)
        private readonly int[] rocolaOsF65Cuenta = new int[4];   // cuantos hay de cada uno (Todo = lo que dice la casilla)
        private readonly int[] rocolaOsF65Loc = new int[4], rocolaOsF65Sp = new int[4];   // lo tuyo y lo de Spotify, por separado

        internal static int RocolaOsF65Kind(int f) { return f == F65Canciones ? 2 : f == F65Discos ? 1 : 0; }   // el Kind de la tarjeta

        // las cuatro cuentas suman: Todo = Canciones + Discos + Artistas (y es lo mismo que dice la casilla)
        private bool RocolaOsF65Hay
        {
            get
            {
                if (!RocolaOs.Activo || !RocolaOsBusca65.VaFiltros || !rocolaOsB2Mando || searchOverlay == null
                    || string.IsNullOrEmpty(searchOverlay.Query) || searchOverlay.ModoAtajo != null) return false;
                List<SearchItem> r = searchOverlay.Results;
                if (r != null && r.Count > 0 && r[0] != null && r[0].Kind == 3) return false;   // (la tarjeta de creditos secretos)
                rocolaOsF65Cuenta[F65Canciones] = rocolaOsF65Loc[F65Canciones] + rocolaOsF65Sp[F65Canciones] + rocolaOsLetrasMetidas;
                rocolaOsF65Cuenta[F65Discos] = rocolaOsF65Loc[F65Discos] + rocolaOsF65Sp[F65Discos];
                rocolaOsF65Cuenta[F65Artistas] = rocolaOsF65Loc[F65Artistas] + rocolaOsF65Sp[F65Artistas];
                rocolaOsF65Cuenta[F65Todo] = rocolaOsF65Cuenta[F65Canciones] + rocolaOsF65Cuenta[F65Discos] + rocolaOsF65Cuenta[F65Artistas];
                return rocolaOsF65Cuenta[F65Todo] > 0;
            }
        }

        private void RocolaOsF65SoloLoDelFiltro(List<SearchItem> res) { if (rocolaOsF65 != F65Todo) res.RemoveAll(x => x == null || x.Kind != RocolaOsF65Kind(rocolaOsF65)); }

        private System.Func<int, List<SearchItem>> rocolaOsF65PruebaLista;   // (--prueba-filtros65: la lista de cada filtro, sin motor ni biblioteca)

        private void RocolaOsF65Pon(int f)
        {
            if (f < F65Todo || f > F65Artistas || f == rocolaOsF65 || !RocolaOsF65Hay) return;
            rocolaOsF65 = f;
            searchOverlay.SelResult = 0;
            if (rocolaOsF65PruebaLista != null) searchOverlay.Results = rocolaOsF65PruebaLista(f);
            else RecomputeResults(searchOverlay.Query);   // con lo que ya se tiene: lo de Spotify sale de la memoria
            searchOverlay.SelResult = 0;
            searchOverlay.DatosVer++;
            searchOverlay.Invalidate();
        }
    }
}
#endif
