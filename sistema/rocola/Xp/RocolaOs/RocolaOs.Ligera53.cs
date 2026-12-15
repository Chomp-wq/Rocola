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
        internal static bool Si { get { return RocolaOsAuroraSuave.Ligera(); } }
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

namespace Rocola
{
    public partial class Form1
    {
        // (la 53) LAS COMPROBACIONES de la calidad (las llama --prueba-unica con una rocola «vacia»; deja todo como estaba): el renglon grande de Equipo dice la calidad
        // puesta con las cuatro palabras de siempre, «a mano» cuando los ajustes no son los de ninguna, y «Ligera» apaga los cuatro vidrios que desenfocan (y salir de
        // «Ligera» los devuelve; si el dueno enciende uno a mano mientras tanto, manda el)
        internal void RocolaOsPruebaCalidad(Action<string, bool> si)
        {
            string[] claves = RocolaOsLigera53.ClavesVidrio;
            string[] antesV = new string[claves.Length];
            for (int i = 0; i < claves.Length; i++) antesV[i] = RocolaOs.Ajuste(claves[i]);
            int nv0 = nieblasNiv, rv0 = relevoNiv, fg0 = fugacesNiv; float ed0 = estrellasDens, am0 = auroraAmount; bool eg0 = estrellaEspejo;
            bool[] ah0 = new bool[NombreAhorro.Length]; for (int i = 0; i < ah0.Length; i++) ah0[i] = LeeAhorro(i);
            try
            {
                for (int i = 0; i < claves.Length; i++) RocolaOs.PonAjuste(claves[i], "1");
                string[] esperado = { "Ahora: Alta (lo más vistoso)", "Ahora: Media (equilibrada)", "Ahora: Baja (más sencilla)", "Ahora: Ligera (lo más fluido)" };
                Func<bool, bool> todos = encendidos => { foreach (string c in claves) if (RocolaOs.AjusteSiNo(c) != encendidos) return false; return true; };
                UnicaCalidadPon(3);
                si("calidad: con «Ligera» el renglon grande de Equipo dice «" + esperado[3] + "» (dice «" + UnicaCalidadTextoAhora() + "»)", UnicaCalidadTextoAhora() == esperado[3]);
                si("calidad: «Ligera» apaga los cuatro vidrios que desenfocan", todos(false));
                UnicaCalidadPon(0);
                si("calidad: de «Ligera» a «Alta» el renglon dice «" + esperado[0] + "» (dice «" + UnicaCalidadTextoAhora() + "»)", UnicaCalidadTextoAhora() == esperado[0]);
                si("calidad: de «Ligera» a «Alta» vuelven los cuatro vidrios que ella apago", todos(true));
                for (int k = 1; k <= 2; k++)
                {
                    UnicaCalidadPon(k);
                    si("calidad: con la eleccion " + k + " el renglon dice «" + esperado[k] + "» (dice «" + UnicaCalidadTextoAhora() + "»)", UnicaCalidadTextoAhora() == esperado[k]);
                    si("calidad: «" + esperado[k] + "» no toca los vidrios (siguen encendidos)", todos(true));
                }
                // de «Ligera» a «Media» con un vidrio que el dueno volvio a encender a mano: manda el
                UnicaCalidadPon(3); RocolaOs.PonAjuste("vidrio_lista", "1"); UnicaCalidadPon(1);
                si("calidad: lo que el dueno encendio a mano en «Ligera» sigue encendido al salir de ella, y los demas vuelven", RocolaOs.AjusteSiNo("vidrio_lista") && todos(true));
                // a mano: un efecto que no es el de ningun preset
                // (la 55, EXT3) «LA ALTA MAS LIGERA»: en «Alta» los dos ahorros se ponen sin dejar de ser «Alta»; volver a elegir «Alta» los conserva; venir de otra calidad, no
                UnicaCalidadPon(0);
                si("calidad: «Alta» pura: grano y fondo apagados", !granoVineta && !fondoCapa && !cieloMedia && UnicaCalidadTextoAhora() == esperado[0]);
                si("calidad: «Alta» deja los dos interruptores en su sitio (sin motivo para el gris)", UnicaAltaLigeraMotivo() == null);
                PonAhorro(1, true);
                si("calidad: «Alta» con el grano en una pasada sigue diciendo «Alta»", UnicaCalidadTextoAhora() == esperado[0]);
                PonAhorro(0, true); PonAhorro(2, true);
                si("calidad: «Alta» con grano y fondo en una capa sigue diciendo «Alta»", UnicaCalidadTextoAhora() == esperado[0]);
                UnicaCalidadPon(0);
                si("calidad: volver a elegir «Alta» conserva lo que el dueno puso (grano y fondo)", granoVineta && fondoCapa && cieloMedia && UnicaCalidadTextoAhora() == esperado[0]);
                UnicaCalidadPon(1);
                si("calidad: «Media» los lleva puestos y los dos interruptores siguen disponibles", granoVineta && fondoCapa && UnicaAltaLigeraMotivo() == null);
                UnicaCalidadPon(0);
                si("calidad: de «Media» a «Alta» los ahorros salen (lo de siempre del preset)", !granoVineta && !fondoCapa && !cieloMedia);
                UnicaCalidadPon(2);
                si("calidad: con «Baja» los dos interruptores van en gris diciendo por que", UnicaAltaLigeraMotivo() != null && granoVineta && fondoCapa);
                UnicaCalidadPon(3);
                si("calidad: con «Ligera» los dos interruptores van en gris diciendo por que", UnicaAltaLigeraMotivo() != null && UnicaCalidadTextoAhora() == esperado[3]);
                UnicaCalidadPon(0);
                nieblasNiv = nieblasNiv == NivMedio ? NivBajo : NivMedio;
                si("calidad: con un ajuste que no es de ningun preset dice «a mano»", UnicaCalidadTextoAhora() == "Ahora: a mano (no coincide con ninguna)");
            }
            finally
            {
                for (int i = 0; i < ah0.Length; i++) PonAhorro(i, ah0[i]);
                nieblasNiv = nv0; relevoNiv = rv0; fugacesNiv = fg0; estrellasDens = ed0; auroraAmount = am0; estrellaEspejo = eg0;
                for (int i = 0; i < claves.Length; i++) RocolaOs.PonAjuste(claves[i], antesV[i] ?? "");
            }
        }
    }
}
