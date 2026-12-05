// LA SUAVIDAD DE LA AURORA (sistema-49, encargo AU; peticion del dueno del 4-12-2026: «mas subdivisiones en la aurora boreal para que se vea mas
// suave, como un setting grafico»). Un mando en Ctrl+F3 -> Cielo -> Aurora y nebulosas («Suavidad de la aurora»: Como hoy / Suave / Muy suave) que
// escribe la clave `aurora_suave` (0, 1 o 2; rocola_os.txt; vale al momento, sin reabrir la rocola). Solo Rocola OS con el cielo vivo en marcha: sin
// ROCOLA_OS, con el cielo vivo apagado, con la clave en 0 o con «Calidad de la imagen: Ligera» ES la aurora de hoy, bit a bit. De fabrica: 1 (Suave).
//
// QUE CAMBIA (y nada mas: los colores, la forma, la musica y la calma son los de hoy):
//   - LA MALLA DE XP (el relleno de la cortina, su silueta, el reflejo bajo el horizonte): AurCols, los trozos a lo ancho. Hoy 144; Suave 216;
//     Muy suave 288 (AurContCols, el contorno, es siempre el doble). Es una constante de Codigo/D3D9Star.cs que pasa a leerse de aqui (g800 a g802);
//     al cambiar el nivel la rocola rehace sus arreglos sola, en el cuadro siguiente (RocolaOsAuroraSuaveCambia, colgada de g129).
//   - LA MEDIA QUE REDONDEA LA SILUETA (AurSuaviza, g803): hoy 1-4-6-4-1 sobre CINCO columnas vecinas. Con la malla mas fina, cinco columnas
//     abarcan menos pantalla y los valles saldrian mas puntiagudos: la media se toma entonces cada 1,5 o 2 columnas (el mismo ancho en pixeles que
//     hoy), interpolando; asi la forma es la misma y solo se ve mas fina.
//   - LAS TABLAS DE PESOS POR COLUMNA de las ocho bandas (g804): se arman para el numero de trozos que vale.
//   - LAS LINEAS DE LA AURORA G: un tramo cada 12 px hoy (16 con «AuroraLigera»); Suave 9 (12) y Muy suave 6 (8).
// Lo que cuesta cada nivel esta medido en FASE11_aurora-vibra.md (apartado del 4-12-2026) y en OBRA_49/maquetas/aurora/index.html.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rocola
{
    internal static class RocolaOsAuroraSuave
    {
        internal const string Clave = "aurora_suave";
        // los trozos de la malla a lo ancho (lo que lee AurCols) y el paso de las lineas, por nivel (0 Como hoy, 1 Suave, 2 Muy suave)
        internal static readonly int[] ColsDe = { 144, 216, 288 };
        private static readonly int[] PasoNormal = { 12, 9, 6 }, PasoLigera = { 16, 12, 8 };
        // el que vale en este cuadro (lo pone el hilo del dibujo, una vez por cuadro, con la malla y sus arreglos; 144 hasta que el cielo diga otra cosa)
        internal static int Cols = 144;

        // el nivel que guarda el archivo de ajustes (lo que ensena el mando)
        internal static int NivelClave()
        {
            if (RocolaOs.ClaveDe(Clave) == null) return 1; // sin declarar (una orden de pruebas sola): la de fabrica
            int n = RocolaOs.AjusteEntero(Clave);
            return n < 0 || n > 2 ? 1 : n;
        }
        // el que vale de verdad: 0 sin ROCOLA_OS o con el cielo vivo apagado (la aurora de XP exacta)
        internal static int NivelAjuste() { return !RocolaOs.Activo || !RocolaOsCielo.Va || Ligera() ? 0 : NivelClave(); }

        // «Calidad de la imagen: Ligera» (Ctrl+F3 -> Equipo; el preset Performance de XP): la suavidad que vale vuelve a «Como hoy» (decision del
        // 4-12-2026; el mando sigue ensenando lo guardado). Se pregunta a la ventana como ella misma sabe cual esta puesta (UnicaCalidadAhora), a lo
        // mas cada 5 s (o ya, al cambiar el mando de calidad); LigeraForzada (-1 no, 0 / 1) es para las pruebas.
        internal static int LigeraForzada = -1;
        private static long ligeraT; private static bool ligera;
        // (revision 51, E6) lo cambia el mando de calidad (UnicaCalidadPon): se vuelve a preguntar ya; si no, cada 5 s (era cada 0,5 s en el hilo de dibujo)
        internal static void LigeraOlvida() { ligeraT = 0; }
        internal static bool Ligera()
        {
            if (LigeraForzada >= 0) return LigeraForzada == 1;
            long t = Environment.TickCount64;
            if (ligeraT != 0 && t - ligeraT < 5000) return ligera;
            ligeraT = t;
            Form1 f = RocolaOs.LaRocola;
            bool v = false;
            try { v = f != null && f.RocolaOsCalidadLigera(); } catch { }
            ligera = v;
            return v;
        }
        internal static int ColsAhora() { return ColsDe[NivelAjuste()]; }
        // el nivel de los trozos que valen ahora (de la malla en uso)
        internal static int NivelDeCols(int cols) { for (int i = 0; i < ColsDe.Length; i++) if (ColsDe[i] == cols) return i; return 0; }
        // de cuantos px a cuantos se arman las lineas de la aurora G con la malla en uso
        internal static int Paso(bool ligera) { int n = NivelDeCols(Cols); return ligera ? PasoLigera[n] : PasoNormal[n]; }

        // lo que dice /run/rocola-vivo.txt (lo llama RocolaOsAuroraVibra.Vivo)
        internal static string Vivo() { return "aurora_suave=" + NivelDeCols(Cols).ToString(CultureInfo.InvariantCulture) + " trozos=" + Cols.ToString(CultureInfo.InvariantCulture); }
    }

    internal sealed partial class GpuPanel
    {
        private int suaveUsada = 144;

        // g129 (DrawAurora, al empezar): si cambio el nivel de la suavidad. Cambia los trozos (AurCols) y deja sin arreglos lo que depende de ellos: el
        // mismo cuadro los rehace con la nueva medida (DrawAurora arma todo si aurH es null). true: la aurora se tiene que rehacer ya.
        private bool RocolaOsAuroraSuaveCambia()
        {
            int c = RocolaOsAuroraSuave.ColsAhora();
            if (c == suaveUsada) return false;
            suaveUsada = c; RocolaOsAuroraSuave.Cols = c;
            aurH = null; aurHs = null; aurA = null; aurR = null; aurNi = null; aurLi = null; aurNc = null; aurLc = null; aurCortina = null; aurSueloC = null;
            aurBaseOk = false; aurMallaOk = false; aurDibujada = false;
            reflejoV = null; reflejoListo = false;
            vibListo = false;
            return true;
        }

        // g804: las tablas de pesos de las ocho bandas por columna, para los trozos que valen (en reposo, los de siempre: 144)
        private sealed class SuavePerfiles { internal int Cols; internal PerfilColumna[] Suave, Definido; }
        private static SuavePerfiles suavePerfiles;
        private static PerfilColumna[] RocolaOsPerfil(bool definido)
        {
            SuavePerfiles p = suavePerfiles; int c = AurCols;
            if (p == null || p.Cols != c)
            {
                p = new SuavePerfiles { Cols = c, Suave = PreparaPerfilColumnas(false), Definido = PreparaPerfilColumnas(true) };
                suavePerfiles = p;
            }
            return definido ? p.Definido : p.Suave;
        }

        // g803: la media 1-4-6-4-1 que redondea la silueta, con la malla fina. false con 144 trozos: corre la de XP, sin tocarla.
        private static bool RocolaOsAurSuaviza(float[] src, float[] dst)
        {
            int n = AurCols;
            if (n == 144) return false;
            float s = n / 144f;
            for (int i = 0; i <= n; i++)
            {
                float a = Muestra(src, i - 2f * s, n), b = Muestra(src, i - s, n), c = Muestra(src, i + s, n), d = Muestra(src, i + 2f * s, n);
                dst[i] = (a + 4f * b + 6f * src[i] + 4f * c + d) * 0.0625f;
            }
            return true;
        }
        // el valor entre dos columnas (la posicion se acota a 0..n, como los indices de la media de XP)
        private static float Muestra(float[] v, float pos, int n)
        {
            if (!(pos > 0f)) return v[0];
            if (pos >= n) return v[n];
            int i = (int)pos; float u = pos - i;
            return u <= 0f ? v[i] : v[i] + (v[i + 1] - v[i]) * u;
        }
    }
}
