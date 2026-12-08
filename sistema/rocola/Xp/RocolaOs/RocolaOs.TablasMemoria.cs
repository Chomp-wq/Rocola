// LAS TABLAS DE ROCOLA OS CON MENOS MEMORIA (la 55, encargo PM; MEMORIA-R2-1 a, HUECOS3 y HUECOS5 de la segunda ronda). En el bar las tablas de las
// copias y de los huecos ya tienen 118 000 renglones y la de la medida y la de las fichas van camino de lo mismo: lo que viven toda la sesion es lo que
// la limpieza de memoria tiene que copiar al prender (la pausa que corto el sonido a los 31 y 37 s de prender) y lo que sigue ocupando despues.
// Aqui lo comun de las cinco tablas (rocola_medida_nueva.txt, rocola_ficha.txt, rocola_huecos.txt, rocola_copias.txt y rocola_letras_mp3.txt):
//   (1) UNA SOLA CADENA POR RUTA: la ruta de cada renglon pasa por el mismo almacen de rutas que la biblioteca (el Pool de Form1.Biblioteca.cs, con su
//       cerrojo: seguro desde cualquier hilo; guarda referencias debiles, asi que una ruta que ya nadie usa se puede recoger). Si la biblioteca ya leyo
//       esa ruta (el Track), la tabla se queda con LA MISMA cadena; si la tabla llega primero, la biblioteca se queda con la de la tabla.
//   (2) LAS CADENAS QUE SE REPITEN dentro de una tabla (la huella de la B, el codificador, el artista...): una copia de cada una mientras se lee
//       (RocolaOsVistas; se busca por el texto del renglon, sin crear la cadena si ya esta).
// NADA CAMBIA lo que se lee ni lo que se escribe (solo quien es dueno de cada cadena): lo prueba --prueba-tablas (RocolaOs.TablasPrueba.cs).
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        // la ruta de la biblioteca (Form1.Biblioteca.cs: Pool, rutasCompartidas): una cadena con el mismo texto, la que ya este si alguien la tiene
        internal static string RocolaOsRutaCompartida(string s) { return Pool(s); }
    }

    internal static class RocolaOsRutas
    {
        // la ruta de un renglon, compartida con la biblioteca y las demas tablas (vacia: «», como ToString de un trozo vacio)
        internal static string De(ReadOnlySpan<char> s) { return s.Length == 0 ? "" : Form1.RocolaOsRutaCompartida(s.ToString()); }
        internal static string De(string s) { return string.IsNullOrEmpty(s) ? s : Form1.RocolaOsRutaCompartida(s); }
    }

    // LAS CADENAS QUE SE REPITEN al leer una tabla: una sola copia de cada texto. Como RocolaOsTexto.Cad («» y «-» sin reservar nada), pero lo que ya
    // salio en otro renglon devuelve la misma cadena (buscada por el trozo del renglon: no se crea la cadena si ya esta). Solo vive mientras se lee la
    // tabla (lo crea y lo suelta quien la lee; no es para varios hilos a la vez).
    internal sealed class RocolaOsVistas
    {
        private readonly Dictionary<string, string> vistas = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> porTexto;
        internal RocolaOsVistas() { porTexto = vistas.GetAlternateLookup<ReadOnlySpan<char>>(); }
        internal string De(ReadOnlySpan<char> s)
        {
            if (s.Length == 0) return "";
            if (s.Length == 1 && s[0] == '-') return "-";
            string v;
            if (porTexto.TryGetValue(s, out v)) return v;
            v = s.ToString(); vistas[v] = v;
            return v;
        }
        // (sin almacen: RocolaOsTexto.Cad, una cadena nueva)
        internal static string De(RocolaOsVistas v, ReadOnlySpan<char> s) { return v != null ? v.De(s) : RocolaOsTexto.Cad(s); }
    }
}
