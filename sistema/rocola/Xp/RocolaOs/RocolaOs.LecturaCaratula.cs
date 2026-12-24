// ROCOLA OS (la 59, rendimiento): EL ARREGLO DONDE SE LEE CADA PORTADA, DE UN LECTOR AL SIGUIENTE. Cada lector de caratulas tenia el suyo (lecturaCaratula, 256 KB o
// lo que mida la mas grande que leyo), pero a los 2 s sin trabajo el lector termina y el arreglo se tiraba con el: cada pagina de la pared pedia otros nuevos, y
// eran lo que MAS memoria grande pedia la rocola andando (71 arreglos y 35 MB en 5 min hojeando); cada pocos MB de esos, .NET hace una limpieza completa. Ahora el
// lector que termina deja el suyo aqui y el siguiente lo toma. Los bytes que se leen y lo que se decodifica son los mismos: solo cambia de donde sale el arreglo.
// NUNCA LO TIENEN DOS: se toma y se deja con un cambio atomico, y solo lo deja el lector que ya termina (g2701), que no vuelve a tocarlo.
using System;
using System.Numerics;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal const int LecturaGuardaMax = 1024 * 1024;   // (uno mas grande, de una portada original enorme, no se guarda: 4 MB en total como mucho)
        private static readonly byte[][] lecturasLibres = new byte[4][];
        internal static int LecturasNuevas;                  // (las pruebas) cuantos se pidieron de verdad
        // uno de 'n' bytes o mas para este hilo ('mio': el que ya tenia, que se le quedo chico)
        internal static byte[] RocolaOsLecturaPide(int n, byte[] mio)
        {
            for (int i = 0; i < lecturasLibres.Length; i++)
            {
                byte[] b = Interlocked.Exchange(ref lecturasLibres[i], null);
                if (b == null) continue;
                if (b.Length >= n) { RocolaOsLecturaGuarda(mio); return b; }
                RocolaOsLecturaGuarda(b);
            }
            Interlocked.Increment(ref LecturasNuevas);
            byte[] nuevo = new byte[(int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(n, 256 * 1024))];   // (256, 512 KB, 1 o 2 MB: que el siguiente un poco mayor tambien quepa)
            RocolaOsLecturaGuarda(mio);
            return nuevo;
        }
        private static void RocolaOsLecturaGuarda(byte[] b)
        {
            if (b == null || b.Length > LecturaGuardaMax) return;
            for (int i = 0; i < lecturasLibres.Length; i++)
            {
                byte[] a = Volatile.Read(ref lecturasLibres[i]);
                if (a != null && a.Length >= b.Length) continue;
                b = Interlocked.Exchange(ref lecturasLibres[i], b);   // (lleno: se quedan los mas grandes, que valen para todas; el que sale sigue buscando lugar y, si no hay, se tira)
                if (b == null) return;
            }
        }
        // el lector que termina (g2701): deja el suyo
        internal static void RocolaOsLecturaDeja() { byte[] b = lecturaCaratula; lecturaCaratula = null; RocolaOsLecturaGuarda(b); }

        // LA ETIQUETA DEL GENERO DE LA CANCION QUE SUENA (g2702): el cielo la pregunta en cada cuadro y GenreLabel arma ~20 listas de palabras cada vez. Es una cuenta que solo
        // depende del texto: se guarda la ultima (un solo objeto que no cambia: vale desde cualquier hilo)
        private sealed class EtiquetaDeUna { internal string De, Es; }
        private static EtiquetaDeUna ultimaEtiqueta;
        internal static string RocolaOsEtiquetaDe(string genero)
        {
            EtiquetaDeUna e = Volatile.Read(ref ultimaEtiqueta);
            if (e != null && e.De == genero) return e.Es;
            e = new EtiquetaDeUna { De = genero, Es = GenreLabel(genero) };
            Volatile.Write(ref ultimaEtiqueta, e);
            return e.Es;
        }
    }
}
