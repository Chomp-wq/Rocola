// LO QUE QUEDA DE LA HOJITA «BIBLIOTECA» DE LA ANTIGUA VENTANA DE CTRL+F4 (P2 de «El MP3 al maximo», aprobado por el dueno el 28-11-2026; CADENA_NUEVA_A.md): lo que
// dicen las fichas de calidad de las canciones (RocolaOs.MedidaFicha.cs), para saber que archivos conviene reemplazar; hoy se ve en Ctrl+F3 -> Sonido -> La
// biblioteca (RocolaOs.UnicaSonido.cs). Aqui quedan el enlace de la ficha con la regla de las dos copias y las dos cuentas, puras sobre lo que se les da (tambien las usa la prueba):
//   RocolaOsBibliotecaResumen   cuantas fichas; con que se codificaron (LAME, ffmpeg, FhG, iTunes, sin etiqueta; cuantas «sin bloques cortos», como shine) y a
//     cuantos kbps; lo roto (tramos tapados, CRC de la musica, descargas cortadas), los «falsos 320», los agudos cortados, los huecos y el pre-eco;
//     lo que la cadena arregla sola (el enfasis, el mono metido en estereo, el retumbe bajo 20 Hz); cuantas caben enteras al nivel y techo elegidos.
//   RocolaOsPeorSuenan   las que mas veces se piden x lo que les falta (su Defecto), con lo que les pasa.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsEnlazaFichaDeCopias()
        {
            // la regla de las dos copias (P3, RocolaOs.CadenaNuevaCopias.cs) lee los danos, el «falso 320», el corte y los huecos de la ficha
            RocolaOsCopias.Ficha = r =>
            {
                RocolaOsFicha f = RocolaOsFichas.Valida(r);
                return f == null ? null : new RocolaOsCopiaFicha { Danos = f.Danada ? 1 : 0, Falsa = f.Falso ? 1 : 0, CorteHz = f.CorteHz, Huecos = f.HuecosDb >= RocolaOsHuecos.UmbralDb ? 1 : 0 };
            };
        }

        internal static List<KeyValuePair<RocolaOsFicha, int>> RocolaOsPeorSuenan(ICollection<RocolaOsFicha> fichas, Dictionary<string, int> veces, int cuantas)
        {
            List<KeyValuePair<RocolaOsFicha, int>> l = new List<KeyValuePair<RocolaOsFicha, int>>();
            // (la 59) solo se guardan las 'cuantas' mejores, en su orden: no hace falta ordenar todas
            Comparison<KeyValuePair<RocolaOsFicha, int>> antes = (a, b) =>
            {
                double pa = Math.Max(1, a.Value) * a.Key.Defecto, pb = Math.Max(1, b.Value) * b.Key.Defecto;
                int r = pb.CompareTo(pa);
                return r != 0 ? r : string.Compare(a.Key.Ruta, b.Key.Ruta, StringComparison.OrdinalIgnoreCase);
            };
            foreach (RocolaOsFicha f in fichas)
            {
                if (f == null || f.Alg != RocolaOsFicha.Algoritmo || f.Defecto <= 0) continue;
                int v = 0; if (veces != null && f.Ruta != null) veces.TryGetValue(f.Ruta, out v);
                KeyValuePair<RocolaOsFicha, int> nueva = new KeyValuePair<RocolaOsFicha, int>(f, v);
                if (l.Count >= cuantas && (cuantas <= 0 || antes(nueva, l[l.Count - 1]) >= 0)) continue;
                int i = l.Count; while (i > 0 && antes(nueva, l[i - 1]) < 0) i--;
                l.Insert(i, nueva);
                if (l.Count > cuantas) l.RemoveAt(l.Count - 1);
            }
            return l;
        }

    }
}
