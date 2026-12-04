// LA CALMA DE LOS EFECTOS MIENTRAS EL CLIENTE USA LA ROCOLA (4-12-2026; el dueno: «con el buscador abierto [...] mientras el cliente este usando la
// rocola deben bajar la intensidad de efectos para no molestar a la vista, en este caso identifique que la aurora boreal no baja su intensidad, pero
// podria haber mas efectos que no sigan esta norma»; la regla 5 del 20-11-2026: todo al 35 % mientras alguien elige). Encargo C de la 49.
//
// HABIA DOS CALMAS que no coincidian:
//   - la de Rocola OS (RocolaOsCielo.Escena.Calma, de 1 a 0,35: RocolaOsCieloEligiendo) la seguian la aurora G, las nebulosas, las nubes, la lluvia,
//     la luz del clima y las fiestas;
//   - la de XP (bgDim, Form1.cs: «sonando algo Y un boton hace menos de 10 s») atenua el CUERPO de la aurora, las estrellas (y las del anochecer, que
//     la multiplican), las fugaces, el latido y el brillo de la luna de XP, pero no miraba el buscador abierto y sin musica no bajaba nunca.
// Ahora, con Rocola OS y el cielo vivo, la de XP tambien baja cuando RocolaOsCieloEligiendo (g720: solo el OBJETIVO de bgDim; la suavidad, la misma
// de XP) y a esa se le suman el sol, el resplandor de la luna, el rojo de la luna de sangre y los resplandores de la superluna y la luna dorada,
// que no seguian ninguna (RocolaOs.CieloSol.cs, CieloLuna.cs y CieloLunasEspecialesPinta.cs leen RocolaOsCielo.CalmaDe y CuerpoDe).
// Sin ROCOLA_OS o con el cielo vivo apagado, XP tal cual. Con nadie eligiendo la calma vale 1 exacto y todo sale bit a bit como antes.
//
// OJO CON LA ESTRELLA: XP agranda y realza la estrella (MoonEmphasis(Dim)) cuando el fondo baja (navegando con musica la estrella pasa a primer plano).
// Si el fondo bajara tambien por «eligiendo» sin musica, la estrella cambiaria de tamano con solo abrir el buscador: eso NO es calmar un efecto. Por
// eso la estrella (y lo que se coloca alrededor de ella: la letra del cielo, la luz del clima) lee RocolaOsDimEstrella, que devuelve la atenuacion
// que XP habria dado SIN esta calma extra (g721 y g722 en las dos lineas de Codigo/; las de RocolaOs/ llaman a lo mismo).
using System;

namespace Rocola
{
    internal static partial class RocolaOsCielo
    {
        // true: la calma de XP cuenta «eligiendo» (Rocola OS con el cielo vivo encendido y su nucleo en pie)
        internal static bool CalmaXpVale
        {
            get { RocolaOsCieloFoto f = Foto; return RocolaOs.Activo && f != null && f.Cielo && !NucleoCaido; }
        }
        // la calma que se le aplica a un efecto de este cuadro: de 0,35 a 1 (una escena sin poner, con 0, o un NaN valen 1: normal)
        internal static float CalmaDe(float c) { return c >= (float)CalmaMinima - 0.001f && c <= 1f ? c : 1f; }
        // la de los CUERPOS (el disco del sol y el de la luna, que tienen que seguir viendose): como la regla de XP para la luna (0,6 + 0,4 x atenuacion)
        internal static float CuerpoDe(float c) { c = CalmaDe(c); return c >= 1f ? 1f : 0.6f + 0.4f * c; }
    }

    public partial class Form1
    {
        // lo que habria valido bgDim con la regla de XP sola (la misma suavidad: 0,12 por latido y se pega a menos de 0,01)
        private float rocolaOsDimXp = 1f;
        // g720 (el latido de la pantalla, dimTgt): 'xp' es el objetivo de XP; con Rocola OS y el cielo vivo baja tambien a BgDimLevel mientras alguien elige
        // (buscador, ayuda, Ctrl+F3, un disco abierto, las paredes del buscador o un boton hace menos de 15 s), con o sin musica. En la atraccion no.
        internal float RocolaOsDimTgt(float xp)
        {
            rocolaOsDimXp += (xp - rocolaOsDimXp) * 0.12f;
            if (Math.Abs(rocolaOsDimXp - xp) < 0.01f) rocolaOsDimXp = xp;
            if (xp > BgDimLevel && !attractOn && RocolaOsCielo.CalmaXpVale && RocolaOsEligiendoXp()) return BgDimLevel;
            return xp;
        }
        // lo de arriba, pero sin contar los primeros 15 s de arrancar (lastInput se estrena con la hora de abrir y nadie ha tocado nada: no es «eligiendo»)
        private readonly DateTime rocolaOsArranque = DateTime.Now;
        private bool RocolaOsEligiendoXp()
        {
            if (lastInput > rocolaOsArranque) return RocolaOsCieloEligiendo();
            return searchOpen || ajustesAbiertos || AsistenteVisible || (panelSongs != null && panelSongs.Visible) || (currentLetter == RocolaOsSpotifyParedMarca && rocolaOsSpPared != null);
        }
        // (pruebas, ROCOLA_CIELO_CALMA_XP=1) lo que anota el registro de la calma: la atenuacion de verdad (bgDim) y la de XP sola
        internal string RocolaOsDimLinea()
        {
            return " dim=" + bgDim.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " dimxp=" + rocolaOsDimXp.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
        }
        // g721 y g722 (la estrella de XP): la atenuacion que da XP sin la calma de arriba; la misma 'dim' si no va
        internal static float RocolaOsDimEstrella(float dim)
        {
            if (!RocolaOsCielo.CalmaXpVale) return dim;
            Form1 r = RocolaOs.LaRocola;
            return r == null ? dim : Math.Max(dim, r.rocolaOsDimXp);
        }
    }
}
