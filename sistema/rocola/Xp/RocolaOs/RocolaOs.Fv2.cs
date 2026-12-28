// LO QUE SE VE DE LA PARED, LOS DISCOS Y LA LETRA (la 55, encargo FV2; decisiones del dueno del 9-12-2026, F1-F9 de AGENTS.md: «Me gustan todas»).
// ES VISUAL: cada cosa lleva SU clave en rocola_os.txt, APAGADA DE FABRICA hasta que el dueno apruebe las capturas (/root/rocola-trabajo/v55/VIS/FV2), y
// su mando en Ctrl+F3 (Pantalla -> La pared y el disco, y Cielo -> En reposo con musica). Con las cuatro apagadas la rocola sale IGUAL que la base
// (las casillas, la ficha, el titulo del disco, la atraccion y la letra: las mismas claves y los mismos bytes). Sin ROCOLA_OS, XP tal cual.
//
//   F3  pared_letra_grande   LETRAS MAS GRANDES en la pared y el disco: el rotulo bajo cada portada de la pared crece hasta donde le da la holgura de la
//                            casilla (con el monitor del bar, 1280x1024 5:4, sobra alto; a 1024x768 no sobra y queda como XP: la portada y todo lo demas NO se
//                            mueven, solo el rotulo se estira hacia abajo en lo que sobra); la ficha de arriba de un disco y el titulo del disco abierto crecen
//                            un poco. (La lista de canciones del disco abierto ya es la «lista grande» de XP, con la letra de un tercio de la fila.)
//   F4  disco_nuevo          «NUEVO» en los discos recien agregados (las ultimas 2 semanas, por cuando aparecieron en la biblioteca: no sale en todo el primer
//                            dia, la primera vez se apunta lo que ya hay como viejo) y en la atraccion el aviso «Musica nueva: N discos esta semana».
//   F5  portada_dibujada     una PORTADA DIBUJADA para los discos que no tienen (el color de su genero y el nombre), en vez de la generica.
//   F7  letra_grande         LA LETRA EN GRANDE cuando nadie elige (estilo karaoke): el verso que se canta mas grande en el reposo.
// Ganchos g1470 a g1489 (Codigo/); la logica: RocolaOs.Fv2*.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsFv2
    {
        internal const string Pared = "pared_letra_grande", Nuevo = "disco_nuevo", Dibujada = "portada_dibujada", Letra = "letra_grande", Base = "fv2";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Pared, DeFabrica = true,
                Que = "letras mas grandes en la pared y en el disco abierto: el rotulo bajo la portada, la ficha y el titulo (F3, 9-12-2026)",
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Nuevo, DeFabrica = true,
                Que = "«NUEVO» en los discos agregados en las ultimas 2 semanas y «Musica nueva: N discos esta semana» en la atraccion (F4, 9-12-2026)",
                AlCerrar = (f, razon) => RocolaOsFv2NuevoTabla.Cierra(),
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Dibujada, DeFabrica = true,
                Que = "una portada dibujada con el color del genero y el nombre para los discos que no tienen (F5, 9-12-2026)",
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Letra, DeFabrica = false,
                Que = "el verso que se canta, mas grande en el reposo, estilo karaoke (F7, 9-12-2026)",
            });
            // (sin efecto visible: el latido que pone al dia, con las otras apagadas, lo que dejaron de antes -el titulo del disco-)
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Base, DeFabrica = true,
                Que = "lo comun de las letras grandes, el «Nuevo» y la portada dibujada (encargo FV2): solo el latido que deshace lo que se apaga",
                Latido = f => f.RocolaOsFv2Late(),
            });
        }
        // (valen al momento: se lee la clave de rocola_os.txt, que el mando de Ctrl+F3 cambia sin reabrir la rocola)
        private static readonly RocolaOs.SiNoVivo paredSi = new RocolaOs.SiNoVivo(Pared), nuevoSi = new RocolaOs.SiNoVivo(Nuevo);   // (la 65: se preguntan por casilla y por cuadro)
        internal static bool ParedActiva { get { return RocolaOs.Activo && paredSi.Vale; } }
        internal static bool NuevoActivo { get { return RocolaOs.Activo && nuevoSi.Vale; } }
        internal static bool DibujadaActiva { get { return RocolaOs.Activo && RocolaOs.AjusteSiNo(Dibujada); } }
        internal static bool LetraActiva { get { return RocolaOs.Activo && RocolaOs.AjusteSiNo(Letra); } }

        // ------------------------------------------------------------------ F3: el rotulo de la casilla
        // El alto que se le da al rotulo (XP: 38 px, dos renglones de 10 puntos). La portada y su sitio NO cambian (Geometry sigue centrando con 38): el rotulo
        // solo crece hacia abajo, en lo que le sobra a la casilla, dejando 4 px antes de la fila de abajo. Con un monitor sin holgura (1024x768) = 38.
        internal const int RotuloXp = 38;
        private static int ultimoAlto = RotuloXp;
        internal static volatile int AltoActual;     // el que se dio la ultima vez (0: el de XP): lo mira la clave de la casilla
        internal static int RotuloAlto(int cw, int ch, int labelH)
        {
            int alto = labelH;
            if (labelH == RotuloXp && cw >= 4 && ch >= 4 && ParedActiva) alto = Calcula(cw, ch);
            AltoActual = alto == RotuloXp ? 0 : alto;
            if (alto != ultimoAlto) { ultimoAlto = alto; if (alto != RotuloXp) RocolaOs.Apunta(Pared, "el rotulo de la casilla (" + cw + "x" + ch + " px) pasa de 38 a " + alto + " px"); }
            return alto;
        }
        // la cuenta pura (las pruebas la miran): el rotulo de una casilla de cw x ch
        internal static int Calcula(int cw, int ch)
        {
            const int gap = 3, padX = 8, padY = 6;
            int side = Math.Min(cw - 2 * padX, ch - RotuloXp - gap - 2 * padY);
            if (side < 10) side = 10;
            int blockH = side + gap + RotuloXp;
            int arriba = Math.Max(padY, (ch - blockH) / 2);
            int abajo = ch - arriba - blockH;
            int extra = Math.Min(abajo - 4, 22);
            return extra < 6 ? RotuloXp : RotuloXp + extra;
        }
        internal static float RotuloEscala(int cw, int ch) { return RotuloAlto(cw, ch, RotuloXp) / (float)RotuloXp; }
        // ¿la letra del rotulo que ya se hizo es de otra medida?
        internal static bool LetraVieja(Rocola.Nativo.Letra f, int cw, int ch) { return f != null && Math.Abs(f.Puntos - 10f * RotuloEscala(cw, ch)) > 0.01f; }

        // ------------------------------------------------------------------ F3: la ficha y el titulo del disco
        internal const float FichaMas = 1.08f;
        internal static float FichaK { get { return ParedActiva ? FichaMas : 1f; } }
        internal const float TituloXp = 16f, TituloGrande = 20f;
        internal static float TituloPuntos { get { return ParedActiva ? TituloGrande : TituloXp; } }

        // ------------------------------------------------------------------ F7: el verso en grande (la altura de la letra del cielo respecto de la pantalla)
        internal const float LetraXp = .052f, LetraGrande = .066f;
        internal static float LetraK { get { return LetraActiva ? LetraGrande : LetraXp; } }
    }

    public partial class Form1
    {
        // g1473: el titulo del disco abierto (lblAlbum, 16 puntos), un poco mas grande; apagado, el de XP
        private void RocolaOsFv2Titulo()
        {
            try
            {
                if (!RocolaOs.Activo || lblAlbum == null) return;
                float quiero = RocolaOsFv2.TituloPuntos;
                if (Math.Abs(lblAlbum.Font.Puntos - quiero) > 0.01f) lblAlbum.Font = Bold(quiero);
            }
            catch { }
        }
        // ------------------------------------------------------------------ la clave de la casilla: lo que cambia su dibujo
        private sealed class RocolaOsFv2ClaveDe { internal string De, Clavea; internal int Alto; internal bool Nuevo; }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Album, RocolaOsFv2ClaveDe> rocolaOsFv2Claves = new System.Runtime.CompilerServices.ConditionalWeakTable<Album, RocolaOsFv2ClaveDe>();   // (por referencia y sin retener el disco: un armado nuevo de la biblioteca suelta los de antes)
        // la clave de XP (k) y, si la casilla se dibuja distinta por algo de esto, otra que lo dice (una sola cadena por disco: se pide en cada cuadro)
        private static string RocolaOsFv2ClaveCasilla(Album a, string k)
        {
            if (k == null) return k;
            int alto = RocolaOsFv2.AltoActual;
            bool nuevo = RocolaOsFv2.NuevoActivo && RocolaOsFv2NuevoTabla.EsNuevo(a == null ? null : a.Folder);
            if (alto == 0 && !nuevo) return k;
            RocolaOsFv2ClaveDe c;
            if (!rocolaOsFv2Claves.TryGetValue(a, out c)) { c = new RocolaOsFv2ClaveDe(); rocolaOsFv2Claves.Add(a, c); }
            if (!ReferenceEquals(c.De, k) || c.Alto != alto || c.Nuevo != nuevo) { c.De = k; c.Alto = alto; c.Nuevo = nuevo; c.Clavea = k + "\u0001v2:" + alto + (nuevo ? "n" : ""); }
            return c.Clavea;
        }
        // el latido (1 s): lo que se apago vuelve a lo de XP aunque no se haya vuelto a hacer el reparto de la ventana
        internal void RocolaOsFv2Late()
        {
            RocolaOsFv2Titulo();
            RocolaOsFv2NuevoLate();
        }
    }
}
