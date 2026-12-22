// (la 59, encargo USO) las claves de RocolaOs.UsoBotones.cs. En archivo aparte y con este nombre a proposito: --prueba-unica corre desde su
// propio ModuleInitializer y solo ve las funciones registradas en archivos que van antes por nombre.
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsUso
    {
        internal const string F = "uso_botones";
        internal const string KMenu = "menu_rojo", KAvisos = "avisos_arriba", KDetalles = "uso_59";
        internal const int ToqueMs = 600;       // el toque de ROJO dura menos que esto (mantenerlo es la guia del rojo)
        internal const int MenuToqueMs = 2000;  // con menu_rojo no hay guia del rojo mantenido: quien aprieta despacio tambien tiene su menu
        internal const int ReboteDespiertaMs = 2000;   // el menu abierto al despertar la atraccion: un segundo ROJO seguido no lo cierra
        internal const int ReboteMs = 300;      // recien abierto el menu, un ROJO mas es el rebote del boton y no lo cierra
        internal const int BorradoEsperaMs = 700;               // tras borrar la ultima letra, un toque mas no cierra el buscador
        internal const int ParedRegresaMs = 60000, DiscoConCreditosSecs = 75;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F,
                Que = "como se usa con los botones (la 59): el menu del boton rojo, los avisos arriba sin tapar y los detalles de la pared, el buscador y la ayuda",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(KMenu, true, true, "ROJO solo, en los discos, abre un menu: buscar, ir a una letra o aprender a moverse"),
                    RocolaOsClave.SiNo(KAvisos, true, true, "los avisos de la pared salen arriba a la derecha sin tapar las letras ni el buscador, 5 s"),
                    RocolaOsClave.SiNo(KDetalles, true, true, "derecha en el ultimo disco pasa de pagina, ROJO cierra el buscador vacio, la pared vuelve a Lo mas sonado, 75 s en el disco con creditos y mas"),
                },
                Latido = f => f.RocolaOsUsoLatido(),
            });
        }

        private static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(F); } }
        internal static bool Menu { get { return Va && RocolaOs.AjusteSiNo(KMenu); } }
        internal static bool Avisos { get { return Va && RocolaOs.AjusteSiNo(KAvisos); } }
        internal static bool Detalles { get { return Va && RocolaOs.AjusteSiNo(KDetalles); } }
    }
}
