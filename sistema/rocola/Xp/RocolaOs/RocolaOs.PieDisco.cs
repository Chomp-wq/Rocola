// (la 59, cliente-diseno-bug-1) El pie de la ficha del disco decia «Entrar para ver las 1» en un disco de una sola cancion.
namespace Rocola
{
    internal static class RocolaOsPieDisco
    {
        internal static string Texto(int total)
        {
            if (total == 1 && RocolaOs.Activo) return "Entrar para ver la canción";
            return total > 0 ? ("Entrar para ver las " + total) : "Entrar al disco";
        }
    }
}
