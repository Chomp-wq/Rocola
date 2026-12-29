// (la 67) Los votos de genero por artista (RecalculaGenerosArtista, en Codigo/Form1.Biblioteca.cs) se rehacen cientos de veces al cambiar la biblioteca:
// pedian un diccionario por artista cada vez, en el hilo de la pantalla. Ahora son los mismos, vaciados. Un diccionario vaciado se llena otra vez en orden de
// llegada: el desempate (gana el primero que alcanza el maximo) no cambia. Solo el hilo de la pantalla.
using System;
using System.Collections.Generic;
namespace Rocola
{
    public partial class Form1
    {
        private readonly Dictionary<string, Dictionary<string, int>> rocolaOsVotos = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<Dictionary<string, int>> rocolaOsVotosDe = new List<Dictionary<string, int>>();
        private int rocolaOsVotosUsados;
        private Dictionary<string, Dictionary<string, int>> RocolaOsVotos() { rocolaOsVotos.Clear(); rocolaOsVotosUsados = 0; return rocolaOsVotos; }
        private Dictionary<string, int> RocolaOsVotosDe()
        {
            if (rocolaOsVotosUsados == rocolaOsVotosDe.Count) rocolaOsVotosDe.Add(new Dictionary<string, int>());
            Dictionary<string, int> d = rocolaOsVotosDe[rocolaOsVotosUsados++];
            d.Clear();
            return d;
        }
    }
}
