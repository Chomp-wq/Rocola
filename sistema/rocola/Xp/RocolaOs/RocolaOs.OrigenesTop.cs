// DE QUE DISCO SALIO CADA CANCION, SIN TRES OBJETOS POR CANCION (la 60, 24-12-2026). «Lo mas sonado» busca la ruta de cada pedida en el indice que se arma con la
// biblioteca. XP guardaba por cancion una lista, su arreglo y un objeto (con 118 000 canciones, 354 000 objetos y 16,6 MB vivos toda la sesion). Aqui son
// cinco arreglos (1,9 MB): las pistas en su orden (Orden es su lugar), donde empieza cada disco y las cadenas de un casillero por la huella de la ruta.
// Lo elegido es lo mismo (las que tienen esa ruta, sin mirar mayusculas; el orden lo pone quien llama, por Orden). Prueba: --prueba-origenes-top.
using System;
using System.Collections.Generic;

namespace Rocola
{
    public partial class Form1
    {
        private sealed class RocolaOsOrigenes
        {
            private readonly Track[] pista; private readonly Album[] disco; private readonly int[] empieza, casilla, sigue;   // (casilla y sigue: lugar + 1; 0, nadie)
            private static int Huella(string ruta) { return StringComparer.OrdinalIgnoreCase.GetHashCode(ruta); }
            internal RocolaOsOrigenes(List<Album> lista)
            {
                int n = 0;
                disco = lista.ToArray(); empieza = new int[disco.Length];
                for (int i = 0; i < disco.Length; i++) { empieza[i] = n; n += disco[i].Tracks.Count; }
                pista = new Track[n]; sigue = new int[n];
                casilla = new int[System.Numerics.BitOperations.RoundUpToPowerOf2((uint)Math.Max(16, n))];
                n = 0;
                for (int i = 0; i < disco.Length; i++)
                    foreach (Track t in disco[i].Tracks)
                    {
                        if (t != null && t.Path != null) { int c = Huella(t.Path) & (casilla.Length - 1); pista[n] = t; sigue[n] = casilla[c]; casilla[c] = n + 1; }
                        n++;
                    }
            }
            // las que tienen esa ruta, a la lista
            internal void Agrega(string ruta, List<OrigenTop> a)
            {
                for (int i = casilla[Huella(ruta) & (casilla.Length - 1)]; i != 0; i = sigue[i - 1])
                    if (string.Equals(pista[i - 1].Path, ruta, StringComparison.OrdinalIgnoreCase))
                    {
                        int d = Array.BinarySearch(empieza, i - 1); if (d < 0) d = ~d - 1;
                        while (d + 1 < empieza.Length && empieza[d + 1] == i - 1) d++;   // (los discos vacios empiezan donde el que sigue)
                        a.Add(new OrigenTop { Pista = pista[i - 1], Disco = disco[d], Orden = i - 1 });
                    }
            }
        }
    }
}
