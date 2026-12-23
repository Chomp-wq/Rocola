// (la 59, encargo ROJ) NINGUN LETRERO ENSENA UNA COMBINACION DE BOTONES. Con menu_rojo=1 (RocolaOs.UsoBotones.cs) el ROJO apretado solo abre el menu
// «¿Que quieres hacer?», asi que la guia de la atraccion, las frases de la atraccion, la estrella y las casillas dicen el ROJO solo. Con menu_rojo=0,
// todo lo de antes, letra por letra. Las combinaciones siguen sirviendo siempre.
// Ganchos: g2220 a g2233 (AtraccionGpu.cs, AsistenteGuiaRocola.cs, AsistenteRocola.cs, AyudaCasillaGpu.cs, Form1.Buscador.cs, BuscadorPortadasGpu.cs).
namespace Rocola
{
    internal static class RocolaOsRojoSolo
    {
        internal static bool Va { get { return RocolaOsUso.Menu; } }
        // cerrar el buscador con el ROJO solo (con la casilla vacia) es de uso_59
        internal static bool Busca { get { return RocolaOsUso.Menu && RocolaOsUso.Detalles; } }

        internal static string Di(string solo, string antes) { return Va ? solo : antes; }
        internal static string DiBusca(string solo, string antes) { return Busca ? solo : antes; }

        // las casillas de arriba: el ROJO solo, centrado donde iban «rojo + flecha» (la casilla no cambia de tamano)
        internal static int Corre(int d) { return Va ? (int)(d * 0.9f) / 2 + 8 : 0; }
        // lo que se corre todo para que icono, palabra y boton rojo queden centrados (sin la flecha quedaban cargados a la izquierda)
        internal static int Centra(int ancho, float contenido) { return Va ? System.Math.Max(0, (int)((ancho - contenido) / 2f) - 11) : 0; }

        // lo que dice la estrella al terminar, al irse y al pie de la guia. «en los discos»: es donde el ROJO abre el menu
        internal const string TituloCola = "¡Canción en la cola!";   // «¡Tu canción está en la cola!» salia cortado en el globo
        internal static string LogroAprender { get { return Di("Cuando quieras, pon una canción. Si me necesitas: aprieta el botón rojo en los discos.", "Cuando quieras, pon una canción. Si me necesitas: ROJO + ABAJO."); } }
        internal static string LogroCancion { get { return Di("Ya va en camino. Si me necesitas otra vez: aprieta el botón rojo en los discos.", "Ya va en camino. Si me necesitas otra vez: ROJO + ABAJO."); } }
        internal static string LogroArtista { get { return Di("El ROJO siempre te regresa. En los discos, también abre la ayuda.", "El ROJO siempre te regresa. Si me necesitas otra vez: ROJO + ABAJO."); } }
        internal static string LogroSpotify { get { return Di("Es de Spotify y suena como las tuyas. Si me necesitas: aprieta el rojo en los discos.", "Es de Spotify y suena como las tuyas. Si me necesitas otra vez: ROJO + ABAJO."); } }
        internal static string Adios { get { return Di("Aquí estaré cuando me necesites: aprieta el botón rojo en los discos.", "Aquí estaré cuando me necesites: ROJO + ABAJO, o la casilla AYUDA."); } }
        internal static bool RojoAbreMenu;   // lo apunta el dibujo del globo (RocolaOs.AsistentePinta.cs)
        internal static string PieGuia { get { return Di(RojoAbreMenu ? "El rojo dos veces: guardar la ayuda" : "Se guarda sola si no la usas", "ROJO + ABAJO: guardar la ayuda"); } }
    }
}
