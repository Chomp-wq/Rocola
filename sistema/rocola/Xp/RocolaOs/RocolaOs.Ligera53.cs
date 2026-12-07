// ROCOLA OS (la 53, decision del dueno del 7-12-2026, encargo O): «LIGERA» ALIGERA TAMBIEN LO DE ROCOLA OS. Hasta la 52, la calidad «Ligera» de Ctrl+F3 -> Equipo
// solo aligeraba lo de XP y la aurora (RocolaOsAuroraSuave.Ligera); el dueno vio el 5-12 que la rocola se trababa en el A4 a 1280x1024 y que lo propio del cielo vivo no
// bajaba nada. Con «Ligera» (y SOLO con ella: con «Alta», «Media» y «Baja» todo sale como antes, byte a byte):
//   (a) los cuatro vidrios que desenfocan (vidrio_ficha, vidrio_franja, vidrio_lista, vidrio_buscador) se apagan AL ELEGIR «Ligera» (RocolaOsLigera53.PonVidrios, desde
//       Form1.UnicaCalidadPon): son claves guardadas, asi que si el dueno enciende uno a mano despues, manda el; al salir de «Ligera» se vuelven a encender los que ella apago
//       y nadie encendio otra vez (solo en memoria: tras reabrir la rocola no se acuerda);
//   (b) las nebulosas con UNA sola version por capa (RocolaOsNebulosasCuenta.KLigera): la natural o la tenida con el color de la cancion, no las dos sumadas: de 4
//       cuadrilateros de pantalla a 2 con musica (sin musica ya eran 2); solo hay las dos a la vez un momento, al pasar de una a otra;
//   (c) las fiestas y el clima con menos adornos: la mitad de lo que flota, de lo que cae (confeti, petalos, copos de la nieve de una fiesta), de la lluvia y de la nieve del
//       clima, y de las chispas de los fuegos del Grito y de Ano Nuevo (con ellas, la mitad de sus destellos); la fila del horizonte, el papel picado, lo que cuelga y lo que
//       dice la fecha se quedan; la letra del cielo NO cambia.
// Se lee de lo mismo que la suavidad de la aurora (RocolaOsAuroraSuave.Ligera: lo que dice Ctrl+F3 -> Equipo, a lo mas cada 5 s; LigeraForzada para las pruebas).
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsLigera53
    {
        // ¿esta puesta «Ligera»? (sin Rocola OS o sin la rocola, no)
        internal static bool Si { get { return RocolaOs.Activo && RocolaOsAuroraSuave.Ligera(); } }
        // la mitad de n (hacia arriba), sin bajar de 1 si n lo era
        internal static int Mitad(int n) { return n <= 1 ? n : (n + 1) / 2; }
        internal static int Cuenta(int n) { return Si ? Mitad(n) : n; }

        internal static readonly string[] ClavesVidrio = { "vidrio_ficha", "vidrio_franja", "vidrio_lista", "vidrio_buscador" };
        private static readonly List<string> apagadasPorLigera = new List<string>();
        // al ELEGIR «Ligera»: apaga los cuatro vidrios que desenfocan (los que estaban encendidos se recuerdan para volver a ponerlos al salir de «Ligera»)
        internal static void PonVidrios(bool ligera)
        {
            try
            {
                if (ligera)
                {
                    apagadasPorLigera.Clear();
                    foreach (string k in ClavesVidrio)
                        if (RocolaOs.AjusteSiNo(k)) { apagadasPorLigera.Add(k); RocolaOs.PonAjuste(k, "0"); }
                    if (apagadasPorLigera.Count > 0) RocolaOs.Apunta("calidad", "«Ligera»: se apagan los vidrios que desenfocan (" + string.Join(", ", apagadasPorLigera.ToArray()) + ")");
                }
                else if (apagadasPorLigera.Count > 0)
                {
                    List<string> vuelven = new List<string>();
                    foreach (string k in apagadasPorLigera) if (!RocolaOs.AjusteSiNo(k)) { RocolaOs.PonAjuste(k, "1"); vuelven.Add(k); }   // (los que el dueno ya volvio a encender a mano ni se tocan)
                    apagadasPorLigera.Clear();
                    if (vuelven.Count > 0) RocolaOs.Apunta("calidad", "se sale de «Ligera»: vuelven los vidrios que ella apago (" + string.Join(", ", vuelven.ToArray()) + ")");
                }
            }
            catch (Exception ex) { RocolaOs.Falla("calidad", "los vidrios con la calidad Ligera", ex); }
        }
    }
}
