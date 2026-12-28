// ROCOLA OS (la 65, J-1): LA MESA DE LA MEDIDA DE FONDO. Cada cancion que se mide arma sus piezas (el tramo del billar, el bajo virtual, el medidor):
// ~1 MB de arreglos que se tiraban al acabarla, y eso es lo que hace parar a la limpieza de memoria de .NET mientras se mide. Aqui el hilo de fondo
// GUARDA esos arreglos de una cancion a la siguiente: se entregan en ceros (como recien pedidos) y del largo exacto.
//   - Solo en el hilo que llamo a Abre (los del repaso) y solo entre Empieza y Acaba (una pasada, RocolaOsUnaPasada): fuera de ahi D/F/LD son «new».
//   - Lo pedido en una pasada vuelve a la mesa al acabar ella: nada de lo que se arma en una pasada le sobrevive (el resultado lleva sus propios arreglos).
//   - Suelta: sin canciones que medir, no se queda con nada.
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsMesaMedida
    {
        private sealed class Caja<T>
        {
            private readonly List<T[]> libres = new List<T[]>(32), dadas = new List<T[]>(32);
            internal bool Hay { get { return libres.Count > 0; } }
            internal T[] Toma(int n)
            {
                for (int i = libres.Count - 1; i >= 0; i--)
                    if (libres[i].Length == n)
                    {
                        T[] a = libres[i]; int u = libres.Count - 1; libres[i] = libres[u]; libres.RemoveAt(u);
                        Array.Clear(a); dadas.Add(a); return a;
                    }
                T[] b = new T[n]; dadas.Add(b); return b;
            }
            internal void Recoge() { if (libres.Count > 64) libres.Clear(); libres.AddRange(dadas); dadas.Clear(); }
        }
        private sealed class Mesa { internal bool Abierta; internal Caja<double> D = new Caja<double>(); internal Caja<float> F = new Caja<float>(); internal List<double> Ld; internal List<int> Li; internal bool LdDada, LiDada; }
        [ThreadStatic] private static Mesa mesa;

        internal static void Abre() { if (mesa == null) mesa = new Mesa(); }
        internal static void Suelta() { Mesa m = mesa; if (m != null && !m.Abierta && (m.D.Hay || m.F.Hay || m.Ld != null || m.Li != null)) mesa = new Mesa(); }   // (sin nada guardado, nada: se llama cada segundo)
        internal static void Cierra() { mesa = null; }
        internal static bool Empieza() { Mesa m = mesa; if (m == null || m.Abierta) return false; m.Abierta = true; return true; }
        internal static void Acaba() { Mesa m = mesa; if (m == null) return; m.D.Recoge(); m.F.Recoge(); m.LdDada = m.LiDada = false; m.Abierta = false; }

        internal static double[] D(int n) { Mesa m = mesa; return m != null && m.Abierta ? m.D.Toma(n) : new double[n]; }
        internal static float[] F(int n) { Mesa m = mesa; return m != null && m.Abierta ? m.F.Toma(n) : new float[n]; }
        internal static List<double> ListaD(int n)
        {
            Mesa m = mesa; if (m == null || !m.Abierta || m.LdDada) return new List<double>(n);
            if (m.Ld == null) m.Ld = new List<double>(n); else m.Ld.Clear();
            m.LdDada = true; return m.Ld;
        }
        internal static List<int> ListaI(int n)
        {
            Mesa m = mesa; if (m == null || !m.Abierta || m.LiDada) return new List<int>(n);
            if (m.Li == null) m.Li = new List<int>(n); else m.Li.Clear();
            m.LiDada = true; return m.Li;
        }
    }
}
