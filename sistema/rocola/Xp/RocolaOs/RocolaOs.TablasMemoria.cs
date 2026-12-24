// LAS TABLAS DE ROCOLA OS CON MENOS MEMORIA (la 55, encargo PM; MEMORIA-R2-1 a, HUECOS3 y HUECOS5 de la segunda ronda). En el bar las tablas de las
// copias y de los huecos ya tienen 118 000 renglones y la de la medida y la de las fichas van camino de lo mismo: lo que viven toda la sesion es lo que
// la limpieza de memoria tiene que copiar al prender (la pausa que corto el sonido a los 31 y 37 s de prender) y lo que sigue ocupando despues.
// Aqui lo comun de las cinco tablas (rocola_medida_nueva.txt, rocola_ficha.txt, rocola_huecos.txt, rocola_copias.txt y rocola_letras_mp3.txt):
//   (1) UNA SOLA CADENA POR RUTA: la ruta de cada renglon pasa por el mismo almacen de rutas que la biblioteca (el Pool de Form1.Biblioteca.cs, con su
//       cerrojo: seguro desde cualquier hilo; guarda referencias debiles, asi que una ruta que ya nadie usa se puede recoger). Si la biblioteca ya leyo
//       esa ruta (el Track), la tabla se queda con LA MISMA cadena; si la tabla llega primero, la biblioteca se queda con la de la tabla.
//   (2) LAS CADENAS QUE SE REPITEN dentro de una tabla (la huella de la B, el codificador, el artista...): una copia de cada una mientras se lee
//       (RocolaOsVistas; se busca por el texto del renglon, sin crear la cadena si ya esta).
//   (3) LA LLAVE DE LA TABLA DE LA MEDIDA sin la cadena «A|ruta» (RocolaOsClaveMedida): la cadena (A o B) y la ruta juntas en una llave que no
//       reserva nada, con el MISMO numero de dispersion que .NET le daba a «A|ruta» (RocolaOsHashOic): el diccionario recorre sus renglones en el
//       MISMO orden que antes (lo que se escribe al compactar y lo que se suma al recorrerla salen iguales).
// NADA CAMBIA lo que se lee ni lo que se escribe (solo quien es dueno de cada cadena): lo prueba --prueba-tablas (RocolaOs.TablasPrueba.cs).
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        // la ruta de la biblioteca (Form1.Biblioteca.cs: Pool, rutasCompartidas): una cadena con el mismo texto, la que ya este si alguien la tiene
        internal static string RocolaOsRutaCompartida(string s) { return Pool(s); }
        internal static string RocolaOsRutaDeTrozo(ReadOnlySpan<char> s) { return rutasCompartidas.Comparte(s); }
        private sealed partial class PoolRutas
        {
            // (la 60) LA RUTA DE UN RENGLON, buscada por su trozo: si ya esta, la misma cadena que daria Comparte(string) sin crear otra (cada tabla creaba al arrancar
            // unos 24 MB de rutas que morian ahi mismo, porque las tenia la tabla de antes); si no esta, se crea y se guarda como siempre. El numero de dispersion
            // de un trozo es el de su cadena (string.GetHashCode).
            internal string Comparte(ReadOnlySpan<char> s)
            {
                if (s.Length == 0) return "";
                uint hash = unchecked((uint)string.GetHashCode(s));
                hash ^= hash >> 16; hash = unchecked(hash * 0x7feb352dU); hash ^= hash >> 15;   // (como Comparte)
                lock (candado)
                    for (Entrada e = cubetas[(int)(hash & (uint)(cubetas.Length - 1))]; e != null; e = e.Siguiente)
                    {
                        string viva = e.Target as string;
                        if (viva != null && s.SequenceEqual(viva)) return viva;
                    }
                return Comparte(s.ToString());
            }
        }
    }

    internal static class RocolaOsRutas
    {
        // la ruta de un renglon, compartida con la biblioteca y las demas tablas (vacia: «», como ToString de un trozo vacio)
        internal static string De(ReadOnlySpan<char> s) { return Form1.RocolaOsRutaDeTrozo(s); }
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

    internal static class RocolaOsTablasTexto
    {
        // EL MAPA DE SILENCIOS de un campo, sin cadenas (como RocolaOsMedidaNueva.LeeSilencios de RocolaOsTexto.Cad(campo): «» o «-» sin mapa; si no son
        // cinco con «;», sin mapa; cada uno con MapaSilencios.Lee: «-» es -1, si no un numero de 0 a 36 000; y que el mapa cuadre)
        internal static bool Silencios(ReadOnlySpan<char> t, out MapaSilencios s)
        {
            s = MapaSilencios.Mudo(0f);
            if (t.Length == 0 || (t.Length == 1 && t[0] == '-')) return false;
            if (RocolaOsTexto.Cuantos(t, ';') != 5) return false;
            ReadOnlySpan<char> resto = t;
            float a, b, c, d, e;
            if (!Numero(RocolaOsTexto.Siguiente(resto, ';', out resto), out a) || !Numero(RocolaOsTexto.Siguiente(resto, ';', out resto), out b)
                || !Numero(RocolaOsTexto.Siguiente(resto, ';', out resto), out c) || !Numero(RocolaOsTexto.Siguiente(resto, ';', out resto), out d)
                || !Numero(RocolaOsTexto.Siguiente(resto, ';', out resto), out e)) return false;
            s.Desde = a; s.Hasta = b; s.HuecoDesde = c; s.HuecoHasta = d; s.Dura = e;
            return s.Valido;
        }
        // (MapaSilencios.Lee de un trozo)
        private static bool Numero(ReadOnlySpan<char> t, out float v)
        {
            v = -1f;
            if (t.Length == 1 && t[0] == '-') return true;
            return float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && v >= 0f && v <= 36000f;
        }
    }

    // LA LLAVE DE LA TABLA DE LA MEDIDA: la cadena (A o B) y la ruta. Antes era la cadena «A|ruta» (Clave): una copia mas de cada ruta por renglon
    // (~240 bytes) y una cadena nueva en cada busqueda. Va dentro del nodo del diccionario: no reserva nada.
    internal readonly struct RocolaOsClaveMedida
    {
        internal readonly string Ruta;
        internal readonly char Cadena;
        internal RocolaOsClaveMedida(string ruta, char cadena) { Ruta = ruta; Cadena = cadena; }
    }
    // LO MISMO QUE COMPARAR «A|ruta» CON StringComparer.OrdinalIgnoreCase: igualdad sin mayusculas (la cadena y la ruta; el «|» del medio separa
    // en el mismo sitio a las dos) y el mismo numero de dispersion que daba esa cadena con el comparador sin azar que ConcurrentDictionary usa por
    // dentro con las llaves de texto (el de .NET 10; comprobado contra .NET con todas las rutas en --prueba-tablas)
    internal sealed class RocolaOsClaveMedidaIgual : IEqualityComparer<RocolaOsClaveMedida>
    {
        internal static readonly RocolaOsClaveMedidaIgual Una = new RocolaOsClaveMedidaIgual();
        public bool Equals(RocolaOsClaveMedida a, RocolaOsClaveMedida b)
        {
            if (a.Cadena != b.Cadena && !MemoryExtensions.Equals(new ReadOnlySpan<char>(in a.Cadena), new ReadOnlySpan<char>(in b.Cadena), StringComparison.OrdinalIgnoreCase)) return false;
            return string.Equals(a.Ruta, b.Ruta, StringComparison.OrdinalIgnoreCase);
        }
        public int GetHashCode(RocolaOsClaveMedida k) { return RocolaOsHashOic.DeCadenaYRuta(k.Cadena, k.Ruta); }
    }

    // EL NUMERO DE DISPERSION SIN AZAR DE ORDINALIGNORECASE de .NET 10 (string.GetNonRandomizedHashCodeOrdinalIgnoreCase(ReadOnlySpan<char>),
    // String.Comparison.cs): el que usa ConcurrentDictionary<string, ...> con StringComparer.OrdinalIgnoreCase (NonRandomizedStringEqualityComparer).
    // De dos en dos letras como un uint (la primera en los 16 bits bajos), dos sumas de djb2 con «| 0x20» para no mirar las mayusculas; si aparece
    // una letra que no es ASCII, lo que falta se pasa a mayusculas (en modo invariante, como Ordinal.ToUpperOrdinal) y se sigue con un «\0» detras.
    [SkipLocalsInit]
    internal static unsafe class RocolaOsHashOic
    {
        private const uint Minusculas = 0x0020_0020u;
        // el de (cadena + "|" + ruta), sin armar esa cadena: con todo ASCII, de cuatro en cuatro directo sobre la ruta (el primer trozo es la cadena, «|»
        // y las dos primeras letras de la ruta; despues, la ruta desde la tercera); con algo que no es ASCII (o una ruta de menos de dos letras), la
        // cuenta entera sobre una copia de «cadena|ruta» (De, que sigue con lo de mayusculas)
        internal static int DeCadenaYRuta(char cadena, string ruta)
        {
            int n = ruta.Length;
            if (cadena <= 0x7f && n >= 2)
            {
                uint h1 = (5381 << 16) + 5381, h2 = h1;
                bool ascii = true;
                fixed (char* r = ruta)
                {
                    uint q0 = Unsafe.ReadUnaligned<uint>(r);
                    if ((q0 & 0xFF80FF80u) != 0) ascii = false;
                    else
                    {
                        h1 = Paso(h1, cadena | ((uint)'|' << 16)); h2 = Paso(h2, q0);
                        int i = 2, falta = n - 2;
                        while (falta >= 4)
                        {
                            ulong q = Unsafe.ReadUnaligned<ulong>(r + i);
                            if ((q & 0xFF80FF80FF80FF80UL) != 0) { ascii = false; break; }
                            h1 = Paso(h1, (uint)q); h2 = Paso(h2, (uint)(q >> 32));
                            falta -= 4; i += 4;
                        }
                        if (ascii)
                        {
                            if (falta == 3)
                            {
                                uint p0 = Unsafe.ReadUnaligned<uint>(r + i), p1 = r[i + 2];
                                if (((p0 | p1) & 0xFF80FF80u) != 0) ascii = false; else { h1 = Paso(h1, p0); h2 = Paso(h2, p1); }
                            }
                            else if (falta == 2)
                            {
                                uint p0 = Unsafe.ReadUnaligned<uint>(r + i);
                                if ((p0 & 0xFF80FF80u) != 0) ascii = false; else h2 = Paso(h2, p0);
                            }
                            else if (falta == 1)
                            {
                                uint p0 = r[i];
                                if (p0 > 0x7f) ascii = false; else h2 = Paso(h2, p0);
                            }
                        }
                    }
                }
                if (ascii) return (int)(h1 + (h2 * 1566083941));
            }
            int largo = n + 2;
            char[] prestado = null;
            Span<char> b = largo <= 320 ? stackalloc char[320] : (prestado = ArrayPool<char>.Shared.Rent(largo));
            b[0] = cadena; b[1] = '|'; ruta.AsSpan().CopyTo(b.Slice(2));
            int h = De(b.Slice(0, largo));
            if (prestado != null) ArrayPool<char>.Shared.Return(prestado);
            return h;
        }
        private static uint Par(ReadOnlySpan<char> s, int i) { return s[i] | ((uint)s[i + 1] << 16); }
        private static uint Paso(uint h, uint p) { return (BitOperations.RotateLeft(h, 5) + h) ^ (p | Minusculas); }
        internal static int De(ReadOnlySpan<char> s)
        {
            uint h1 = (5381 << 16) + 5381, h2 = h1;
            int i = 0, falta = s.Length;
            while (falta >= 4)
            {
                uint p0 = Par(s, i), p1 = Par(s, i + 2);
                if (((p0 | p1) & 0xFF80FF80u) != 0) return Lento(h1, h2, s.Slice(i));
                h1 = Paso(h1, p0); h2 = Paso(h2, p1);
                falta -= 4; i += 4;
            }
            switch (falta)
            {
                case 3:
                    {
                        uint p0 = Par(s, i), p1 = s[i + 2];
                        if (((p0 | p1) & 0xFF80FF80u) != 0) return Lento(h1, h2, s.Slice(i));
                        h1 = Paso(h1, p0); h2 = Paso(h2, p1);
                        break;
                    }
                case 2:
                    {
                        uint p0 = Par(s, i);
                        if ((p0 & 0xFF80FF80u) != 0) return Lento(h1, h2, s.Slice(i));
                        h2 = Paso(h2, p0);
                        break;
                    }
                case 1:
                    {
                        uint p0 = s[i];
                        if (p0 > 0x7f) return Lento(h1, h2, s.Slice(i));
                        h2 = Paso(h2, p0);
                        break;
                    }
            }
            return (int)(h1 + (h2 * 1566083941));
        }
        // (GetNonRandomizedHashCodeOrdinalIgnoreCaseSlow) lo que falta en mayusculas, con un «\0» detras, de cuatro en cuatro
        private static int Lento(uint h1, uint h2, ReadOnlySpan<char> str)
        {
            int largo = str.Length;
            char[] prestado = null;
            Span<char> b = (uint)largo < 256 ? stackalloc char[256] : (prestado = ArrayPool<char>.Shared.Rent(largo + 1));
            str.ToUpperInvariant(b);   // (en modo invariante, como Ordinal.ToUpperOrdinal: InvariantModeCasing.ToUpper)
            b[largo] = '\0';
            int i = 0;
            while (largo > 2) { largo -= 4; h1 = Paso(h1, Par(b, i)); h2 = Paso(h2, Par(b, i + 2)); i += 4; }
            if (largo > 0) h2 = Paso(h2, Par(b, i));
            if (prestado != null) ArrayPool<char>.Shared.Return(prestado);
            return (int)(h1 + (h2 * 1566083941));
        }
    }
}
