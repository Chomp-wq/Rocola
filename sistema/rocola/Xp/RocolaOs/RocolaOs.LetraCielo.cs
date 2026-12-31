// LA LETRA EN EL CIELO DEL ESTADO EXTENDIDO (K6; FASE11_letras.md, §7). 27-11-2026: el dueno pidio que se vea COMO LA LETRA DE APPLE MUSIC («Te dije que la
// letra de las canciones debia verse como las de Apple Music»); sustituye la maqueta 3 (dos renglones centrados que se llenan de ambar, el siguiente en
// lavanda). Solo Rocola OS, solo la tarjeta (el dibujo por procesador sigue congelado). Interruptor: letra_cielo= (la funcion de RocolaOs.LetraSuena.cs,
// que ya pide la letra de lo que suena a LRCLIB o al MP3; encendida de fabrica). La FUENTE no se toca: esto lee RocolaOsLetraSuena.Actual.
//
// LO QUE SE VE (en el reposo con musica, en el cielo libre sobre la raya del horizonte):
//   - una COLUMNA de versos alineados a la izquierda, en letra grande y negrita (la de los titulos de XP, 0,052 del alto) con aire entre versos; un verso
//     largo se PARTE en renglones (hasta 4), no se achica. Su borde izquierdo queda a la derecha de donde puede estar la estrella en su extremo izquierdo
//     (se calcula con lo mismo que la dibuja); arriba y abajo se desvanece; DESDE EL 4-12-2026 LA LETRA VA DELANTE DE TODO: ni la estrella ni la luna la
//     atenuan (la estrella se pone mas tenue y un velo suave la apoya donde pasa por detras del verso, y se enciende palabra por palabra: RocolaOs.LetraPalabrasPinta.cs);
//   - el verso que se canta, BLANCO opaco con sombra suave (regla 3) hacia el tercio de arriba; los demas, blanco translucido y un poco desenfocado, mas
//     cuanto mas lejos (se hornean dos mapas por verso, nitido y desenfocado, y se mezclan con el alfa); se ve el anterior arriba y varios de los que siguen;
//   - al cambiar de verso la columna entera sube con un resorte critico (sin rebote, ~0,55 s), con un retraso de ~35 ms por verso hacia abajo; el nuevo pasa de
//     translucido a opaco, de desenfocado a nitido y crece de 0,96 a 1 desde su borde izquierdo (todo sale de la posicion de cada verso: alfa, desenfoque y
//     tamano son funciones de su distancia al sitio del verso que se canta);
//   - un tramo sin voz de mas de 5 s (renglon vacio del LRC, o antes del primer verso): en el sitio del verso, TRES PUNTOS que respiran uno tras otro; se van
//     justo antes del siguiente verso. Si es corto, nada;
//   - la letra del MP3 (sin tiempos), como Apple con la no sincronizada: todos los versos igual de visibles (0,85, sin desenfoque ni verso resaltado) y la
//     columna se desliza despacio y continua, repartida por la duracion de la cancion;
//   - «Letra: LRCLIB» (o «Letra: el MP3»), chiquito, abajo a la derecha del cielo;
//   - no sale con el disco abierto, la pared, el buscador, la ayuda, Ctrl+F3 (la ventana de ajustes), la atraccion ni con un video: solo con el reposo abierto (idleBlend,
//     de 0,55 a 1); si se abre alguno con el reposo aun a la vista, se va en 0,15 s. No se atenua con la calma.
//
// COMO SE PINTA: cada verso se hornea UNA vez, en Prepara (fuera del cuadro; Direct3D no deja crear texturas con la escena abierta): el texto partido en
// renglones, blanco con su sombra negra (el color y el alfa los ponen los vertices) y, aparte, el mismo mapa desenfocado. Como mucho DOS horneados por cuadro.
// Nada de memoria nueva por cuadro: los vertices son arreglos fijos y las posiciones, resortes por verso en arreglos del tamano de la letra (una vez por letra).
//
// Ganchos: g380 (el dibujo, en RenderFrame, tras el buscador con portadas) y g381 (Prepara, tras el paso del reposo, antes de abrir el cuadro).
// Sin ROCOLA_OS o con letra_cielo=0, los dos salen sin tocar nada.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // LAS COSAS DE LA COLUMNA de una letra: los versos con texto y, entre ellos, los tramos sin voz largos (tres puntos). Pura: la prueba la recorre.
    internal sealed class RocolaOsLetraItems
    {
        internal int N;
        internal double[] Ini, Fin;     // desde que tiempo y hasta cual (Fin: el comienzo del siguiente, o el final de la cancion)
        internal int[] Verso;           // el indice en Letra.Versos; -1: los tres puntos
        internal bool Sinc;
    }

    // LA CUENTA DE LO QUE SE VE EN CADA INSTANTE (pura, sin dibujar nada)
    internal static class RocolaOsLetraModelo
    {
        // lo que tarda el cambio de verso (0,55 s; ROCOLA_LETRA_CAMBIO_S, solo para las pruebas: con las capturas que paran el cuadro casi un segundo no se
        // puede ver un cambio de medio segundo, y uno de 3 s si)
        internal static readonly double CambioS = CambioDe(Environment.GetEnvironmentVariable("ROCOLA_LETRA_CAMBIO_S"));
        private static double CambioDe(string e) { double v; return double.TryParse(e, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0.05 && v <= 10 ? v : 0.55; }
        internal const double SinVozS = 5;         // un tramo sin voz de mas de esto lleva los tres puntos
        internal const double PuntosEntraS = 0.5, PuntosSalenS = 0.45;
        internal const double RetrasoS = 0.035;    // el retraso de cada verso hacia abajo (con el cambio de 0,55 s; crece y baja con el)
        internal const float AlfaMp3 = 0.85f;      // la letra sin tiempos: todos igual de visibles

        internal static float Suave(double t) { if (t <= 0) return 0; if (t >= 1) return 1; return (float)(t * t * (3 - 2 * t)); }
        internal static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        // LOS VERSOS DE LA COLUMNA. total: la duracion de la cancion (0 si no se sabe)
        internal static RocolaOsLetraItems Arma(RocolaOsLetra l, double total)
        {
            RocolaOsLetraItems r = new RocolaOsLetraItems();
            bool sinc = l.Sincronizada && l.Tiempos != null && l.Tiempos.Length == l.Versos.Length;
            List<double> ini = new List<double>(); List<int> vs = new List<int>();
            int n = l.Versos.Length;
            if (!sinc)
            {
                for (int i = 0; i < n; i++) if (l.Versos[i].Length > 0) { ini.Add(0); vs.Add(i); }
            }
            else
            {
                if (n > 0 && l.Versos[0].Length > 0 && l.Tiempos[0] > SinVozS) { ini.Add(0); vs.Add(-1); }   // antes del primer verso (sin renglon vacio que lo diga)
                for (int i = 0; i < n; i++)
                {
                    if (l.Versos[i].Length > 0) { ini.Add(l.Tiempos[i]); vs.Add(i); continue; }
                    if (i > 0 && l.Versos[i - 1].Length == 0) continue;       // (un renglon vacio tras otro: cuenta el primero)
                    int sig = -1; for (int k = i + 1; k < n; k++) if (l.Versos[k].Length > 0) { sig = k; break; }
                    if (sig < 0) continue;                                    // (el vacio del final no es un tramo sin voz)
                    if (l.Tiempos[sig] - l.Tiempos[i] > SinVozS) { ini.Add(l.Tiempos[i]); vs.Add(-1); }
                }
            }
            r.N = ini.Count; r.Sinc = sinc; r.Ini = ini.ToArray(); r.Verso = vs.ToArray(); r.Fin = new double[r.N];
            for (int k = 0; k < r.N; k++) r.Fin[k] = k + 1 < r.N ? r.Ini[k + 1] : (total > r.Ini[k] + 1 ? total : r.Ini[k] + 6);
            return r;
        }
        // (la 55, encargo L) dos columnas con las mismas cosas (los mismos versos y tramos sin voz, en el mismo orden): la letra alineada cambia sin rehornear
        internal static bool MismaForma(RocolaOsLetraItems a, RocolaOsLetraItems b)
        {
            if (a == null || b == null || a.N != b.N || a.Sinc != b.Sinc) return false;
            for (int k = 0; k < a.N; k++) if (a.Verso[k] != b.Verso[k]) return false;
            return true;
        }
        // (la 64) la letra cambio de tiempos a media cancion y la columna ya no tiene las mismas cosas (salen o se van tramos sin voz): donde queda cada una
        // de 'a' en 'b'. Los versos, por su numero; -1: la que se fue (unos puntos)
        internal static int[] Mapa(RocolaOsLetraItems a, RocolaOsLetraItems b)
        {
            int[] m = new int[a.N];
            int j = 0, antes = -1;
            for (int k = 0; k < a.N; k++)
            {
                m[k] = -1;
                if (a.Verso[k] < 0)
                {   // (unos puntos: los que esten justo despues del mismo verso)
                    int q = antes + 1;
                    if (q < b.N && b.Verso[q] < 0) m[k] = q;
                    continue;
                }
                while (j < b.N && b.Verso[j] != a.Verso[k]) j++;
                if (j >= b.N) { j = 0; continue; }
                m[k] = antes = j;
            }
            return m;
        }
        // LA COSA DE AHORA: la ultima que ya empezo (-1 antes de la primera)
        internal static int Actual(RocolaOsLetraItems it, double pos)
        {
            int lo = 0, hi = it.N - 1, i = -1;
            while (lo <= hi) { int m = (lo + hi) >> 1; if (it.Ini[m] <= pos) { i = m; lo = m + 1; } else hi = m - 1; }
            return i;
        }
        // lo visibles que estan los tres puntos de la cosa k en pos (0 a 1): entran 0,5 s despues de empezar y se van 0,45 s antes del siguiente verso
        internal static float PuntosVis(RocolaOsLetraItems it, int k, double pos)
        {
            if (k < 0 || k >= it.N || it.Verso[k] >= 0) return 0f;
            return Suave((pos - it.Ini[k]) / PuntosEntraS) * Suave((it.Fin[k] - pos) / PuntosSalenS);
        }
        // el brillo (0 a 1) del punto i (0 a 2) al tiempo t: crecen e iluminan uno tras otro, cada 2,6 s
        internal static float PuntoBrillo(double t, int i)
        {
            double ph = t / 2.6 - 0.16 * i;
            return (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * ph));
        }

        // LO QUE SE VE DE UN VERSO SEGUN SU DISTANCIA AL SITIO DEL QUE SE CANTA (d en versos de un renglon; negativo: arriba)
        internal static float AlfaD(float d)
        {
            float a = Math.Abs(d);
            float s = Suave(Math.Min(1f, a));
            if (d > 0f && RocolaOsDudas59.Va)
            {   // (dudas_59) el renglon que sigue se lee: casi entero; del segundo en adelante, como antes
                if (d <= 1f) return Lerp(1f, SigueAlfa, s);
                return Lerp(SigueAlfa, 0.38f * (1f - 0.20f * Suave(1f / 3f)), Suave(Math.Min(1f, d - 1f))) * (d > 2f ? 1f - 0.14f * Suave((d - 2f) / 2f) : 1f);
            }
            if (d < 0f) return Lerp(1f, 0.34f, s) * (1f - 0.55f * Suave((a - 1f) / 1.2f));   // (el de arriba, y los que ya pasaron, se apagan)
            float v = Lerp(1f, 0.38f, s);
            if (d > 1f) v *= 1f - 0.20f * Suave((d - 1f) / 3f);                               // (los de abajo, un poco menos cuanto mas lejos)
            return v;
        }
        internal static float BlurD(float d)
        {
            float a = Math.Abs(d);
            if (d > 0f && d <= 1f && RocolaOsDudas59.Va) return 0f;   // (dudas_59) el que sigue, sin desenfocar
            if (d > 1f && d < 2f && RocolaOsDudas59.Va) return (0.45f + 0.55f / 1.6f) * Suave(d - 1f);   // (hasta lo que ya tenia a distancia 2: sin salto)
            if (a <= 1f) return 0.45f * Suave(a);
            return 0.45f + 0.55f * Math.Min(1f, (a - 1f) / 1.6f);
        }
        internal const float SigueAlfa = 0.86f;   // (dudas_59) lo que se ve el renglon que sigue (el que se canta, 1)
        // (dudas_59) su color: blanco azulado, para que no le quite la vista al que se canta
        internal static uint TinteD(float d)
        {
            if (d <= 0f || !RocolaOsDudas59.Va) return 0xFFFFFFu;
            float s = Suave(Math.Min(1f, d));
            return ((uint)Lerp(255f, 205f, s) << 16) | ((uint)Lerp(255f, 210f, s) << 8) | (uint)Lerp(255f, 236f, s);
        }
        internal static float EscalaD(float d) { return 1f - 0.04f * Suave(Math.Min(1f, Math.Abs(d))); }
        // el desvanecido de arriba y de abajo de la columna: 0 fuera, 1 en el cuerpo (suave)
        internal static float Mascara(float y, float top, float bot, float fade)
        { return Suave((y - top) / fade) * Suave((bot - y) / fade); }
        // el resorte critico: x hacia meta con la frecuencia w (1/s) y velocidad v, paso dt: sin rebote, cierra solo
        internal static void Resorte(ref float x, ref float v, float meta, float w, float dt)
        {
            float rel = x - meta, e = (float)Math.Exp(-w * dt), k = v + w * rel;
            x = meta + (rel + k * dt) * e; v = (v - w * k * dt) * e;
        }
        // la posicion (en versos) de la letra sin tiempos: se reparte por la duracion de la cancion (0 al empezar; el ultimo verso al acabar)
        internal static double Reparto(int renglones, double pos, double total)
        {
            if (renglones <= 0 || total <= 1) return 0;
            double p = pos / total * (renglones - 1);
            return p < 0 ? 0 : p > renglones - 1 ? renglones - 1 : p;
        }
    }

    // UN VERSO HORNEADO: el nitido (TexA) y el desenfocado (TexN)
    internal sealed class RocolaOsLetraLinea
    {
        internal IntPtr TexA, TexN; internal float UA, VA, UN, VN; internal int WA, HA, WN, HN;
        internal Rectangle CajaA, CajaN;   // (la 60) el rectangulo de cada mapa que tiene algo (texeles): lo unico que se pinta (RocolaOs.Tarjeta60.cs)
        internal GpuStarfield De;
        internal SKBitmap Pend;     // el mapa DESENFOCADO ya horneado (por el hilo de fondo), guardado hasta que el cuadro siguiente cree su textura
        internal volatile bool Pedido, Descartada, Fallo;   // (30-11-2026, rendimiento) en manos del hilo de fondo / soltada mientras tanto / el horneado fallo (no se pide otra vez)
        internal void Suelta()
        {
            Descartada = true;
            if (Pend != null) { Pend.Dispose(); Pend = null; }
            if (De != null) { if (TexA != IntPtr.Zero) Tarjeta.Suelta(TexA); if (TexN != IntPtr.Zero) Tarjeta.Suelta(TexN); }
            TexA = TexN = IntPtr.Zero;
        }
    }

    // (30-11-2026, rendimiento) UN ENCARGO AL HILO DE FONDO: dibujar y desenfocar el verso (solo mapas de bits, sin OpenGL). Lo recoge el hilo de la pantalla.
    internal sealed class RocolaOsLetraTrabajo
    {
        internal RocolaOsLetraLinea Ln; internal int Gen; internal string[] Lineas; internal float Px; internal int Ancho; internal bool Blur;
        internal SKBitmap Nitido, Borroso; internal float MsD, MsB; internal Rectangle CajaA, CajaN;
        internal void Libera() { if (Nitido != null) { Nitido.Dispose(); Nitido = null; } if (Borroso != null) { Borroso.Dispose(); Borroso = null; } }
    }

    internal static class RocolaOsLetraHornea
    {
        private static FormatoTexto Formato()
        {
            FormatoTexto sf = new FormatoTexto(); sf.Banderas = BanderasTexto.SinPartir; sf.Vertical = Alinea.Centro; sf.Horizontal = Alinea.Cerca; sf.Corte = CorteTexto.PuntosPorLetra;
            return sf;
        }
        internal static float AltoRenglon(float px) { return px * 1.2f; }
        internal static int Margen(float px) { return (int)Math.Ceiling(px * 0.42f) + 4; }

        // EL TEXTO PARTIDO EN RENGLONES (alineados a la izquierda, hasta 4; el ultimo con puntos si sobra): palabra a palabra con la medida de la letra de XP
        internal static string[] Parte(string texto, float px, int anchoMax)
        {
            AjusteLetra ajuste = AjusteLetra.SuaveAjustada; FormatoTexto sf = Formato();
            List<string> r = new List<string>();
            string[] pal = texto.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px, true))
            {
                f.Pareja = true;
                string lin = "";
                for (int i = 0; i < pal.Length; i++)
                {
                    string cand = lin.Length == 0 ? pal[i] : lin + " " + pal[i];
                    if (lin.Length > 0 && TextoGdiPlus.Mide(cand, f, ajuste, SizeF.Empty, sf).Width > anchoMax)
                    {
                        if (r.Count == 3) { lin = lin + " " + string.Join(" ", pal, i, pal.Length - i); break; }   // el ultimo renglon se queda con lo que sobra (los puntos lo cortan)
                        r.Add(lin); lin = pal[i];
                    }
                    else lin = cand;
                }
                if (lin.Length > 0) r.Add(lin);
                if (r.Count > 1 && RocolaOsDudas59.Va) { Parejo(r, pal, f, ajuste, sf, anchoMax); Enlaces(r, f, ajuste, sf, anchoMax); }
            }
            if (r.Count == 0) r.Add("");
            return r.ToArray();
        }

        // (dudas_59) LOS RENGLONES PAREJOS: el ancho mas angosto que da la misma cuenta de renglones (y ninguna palabra sola si se puede)
        private static void Parejo(List<string> r, string[] pal, Rocola.Nativo.Letra f, AjusteLetra ajuste, FormatoTexto sf, int anchoMax)
        {
            int lo = anchoMax / (r.Count + 1), hi = anchoMax, n = r.Count;
            while (lo < hi)
            {
                int m = (lo + hi) / 2;
                if (Voraz(pal, m, f, ajuste, sf, n).Count <= n) hi = m; else lo = m + 1;
            }
            List<string> nuevo = Voraz(pal, hi, f, ajuste, sf, n);
            if (nuevo.Count != n) return;
            for (int i = n - 1; i > 0; i--)
            {   // una palabra sola: se le pasa la ultima del renglon de arriba (si le quedan al menos dos y cabe)
                if (nuevo[i].IndexOf(' ') >= 0) continue;
                int c = nuevo[i - 1].LastIndexOf(' ');
                if (c < 0 || nuevo[i - 1].IndexOf(' ') == c) continue;
                string abajo = nuevo[i - 1].Substring(c + 1) + " " + nuevo[i];
                if (TextoGdiPlus.Mide(abajo, f, ajuste, SizeF.Empty, sf).Width > anchoMax) continue;
                nuevo[i] = abajo; nuevo[i - 1] = nuevo[i - 1].Substring(0, c);
            }
            r.Clear(); r.AddRange(nuevo);
        }
        // (dudas_59) un renglon no acaba en palabrita de enlace (de, la, a, que...): pasa al de abajo si cabe y arriba quedan al menos dos palabras
        private const string Sueltas = " de la el y a que mi tu su un una en o e con por los las del al me te se lo le sin ni ";
        private static void Enlaces(List<string> r, Rocola.Nativo.Letra f, AjusteLetra ajuste, FormatoTexto sf, int anchoMax)
        {
            for (int i = 0; i + 1 < r.Count; i++)
                while (true)
                {
                    int c = r[i].LastIndexOf(' ');
                    if (c < 0 || r[i].IndexOf(' ') == c) break;
                    string p = r[i].Substring(c + 1);
                    if (Sueltas.IndexOf(" " + p + " ", StringComparison.OrdinalIgnoreCase) < 0) break;
                    string abajo = p + " " + r[i + 1];
                    if (TextoGdiPlus.Mide(abajo, f, ajuste, SizeF.Empty, sf).Width > anchoMax) break;
                    r[i + 1] = abajo; r[i] = r[i].Substring(0, c);
                }
        }
        // 'tope': con uno mas ya se sabe que no caben (Parejo solo mira si pasa), y se deja de medir. (la 65) Sin esto, una letra entera en un solo verso
        // se media completa una vez por cada ancho que se prueba, en el hilo de la pantalla
        private static List<string> Voraz(string[] pal, int ancho, Rocola.Nativo.Letra f, AjusteLetra ajuste, FormatoTexto sf, int tope)
        {
            var r = new List<string>(); string lin = "";
            foreach (string p in pal)
            {
                string cand = lin.Length == 0 ? p : lin + " " + p;
                if (lin.Length > 0 && TextoGdiPlus.Mide(cand, f, ajuste, SizeF.Empty, sf).Width > ancho) { r.Add(lin); lin = p; if (r.Count > tope) return r; }
                else lin = cand;
            }
            if (lin.Length > 0) r.Add(lin);
            return r;
        }

        // LO QUE MIDE UN TEXTO de una linea (el credito: su mapa no lleva mas ancho que el)
        internal static int AnchoDe(string texto, float px)
        {
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px, true))
                return (int)Math.Ceiling(TextoGdiPlus.Mide(texto, f, AjusteLetra.SuaveAjustada, SizeF.Empty, Formato()).Width) + 2;
        }
        // EL MAPA DE UN VERSO: los renglones en blanco con su sombra negra (una nube y un filo), la letra de los titulos de XP (Trebuchet MS en negrita)
        internal static SKBitmap Dibuja(string[] lineas, float px, int anchoMax)
        {
            AjusteLetra ajuste = AjusteLetra.SuaveAjustada; FormatoTexto sf = Formato();
            string fam = Letras.Resuelve("Trebuchet MS");
            float lh = AltoRenglon(px); int pad = Margen(px);
            int w = anchoMax + 2 * pad + 12, h = (int)Math.Ceiling(lh * lineas.Length) + 2 * pad;
            SKBitmap bmp = Mapas.Nuevo(w, h);
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(fam, px, true))
            using (SKBitmap negro = Mapas.Nuevo(w, h))
            {
                f.Pareja = true;
                using (SKCanvas c = new SKCanvas(negro))
                using (SKPaint pn = new SKPaint { Color = new SKColor(0, 0, 0, 255) })
                    for (int i = 0; i < lineas.Length; i++)
                        TextoGdiPlus.Escribe(c, lineas[i], f, ajuste, pn, new RectangleF(pad, pad + i * lh, anchoMax + 12, lh), sf);
                using (SKCanvas g = new SKCanvas(bmp))
                {
                    float dy = Math.Max(1.5f, px * 0.06f), sig = Math.Max(2.2f, px * 0.085f);
                    using (SKBitmap nubeB = Mapas.Nuevo(w, h))
                    {   // (la nube se desenfoca una vez y se pone dos veces: lo mismo que desenfocarla dos veces, con la mitad del trabajo)
                        using (SKCanvas cn = new SKCanvas(nubeB))
                        using (SKImageFilter fn = SKImageFilter.CreateBlur(sig, sig))
                        using (SKPaint nube = new SKPaint { ImageFilter = fn })
                            cn.DrawBitmap(negro, 0, 0, nube);
                        g.DrawBitmap(nubeB, 0, dy); g.DrawBitmap(nubeB, 0, dy);
                    }
                    using (SKImageFilter ff = SKImageFilter.CreateBlur(1.0f, 1.0f))
                    using (SKPaint filo = new SKPaint { ImageFilter = ff })
                        g.DrawBitmap(negro, 0, dy * 0.8f, filo);
                    using (SKPaint blanco = new SKPaint { Color = new SKColor(255, 255, 255, 255) })
                        for (int i = 0; i < lineas.Length; i++)
                            TextoGdiPlus.Escribe(g, lineas[i], f, ajuste, blanco, new RectangleF(pad, pad + i * lh, anchoMax + 12, lh), sf);
                }
            }
            return bmp;
        }
        // EL MISMO MAPA, DESENFOCADO
        internal static SKBitmap Desenfoca(SKBitmap nitido, float px)
        {
            SKBitmap r = Mapas.Nuevo(nitido.Width, nitido.Height);
            float s = Math.Max(2.2f, px * 0.075f);
            using (SKCanvas c = new SKCanvas(r))
            using (SKImageFilter fb = SKImageFilter.CreateBlur(s, s))
            using (SKPaint p = new SKPaint { ImageFilter = fb })
                c.DrawBitmap(nitido, 0, 0, p);
            return r;
        }
        // UN PUNTO (de los tres): un disco blanco con borde suave y su sombra
        internal static SKBitmap Punto(int d)
        {
            int pad = Math.Max(4, d / 3), w = d + 2 * pad;
            SKBitmap bmp = Mapas.Nuevo(w, w);
            using (SKCanvas g = new SKCanvas(bmp))
            {
                float c = w / 2f;
                using (SKImageFilter fs = SKImageFilter.CreateBlur(d * 0.12f, d * 0.12f))
                using (SKPaint sombra = new SKPaint { Color = new SKColor(0, 0, 0, 200), IsAntialias = true, ImageFilter = fs })
                    g.DrawCircle(c, c + d * 0.07f, d / 2f, sombra);
                using (SKPaint blanco = new SKPaint { Color = new SKColor(255, 255, 255, 255), IsAntialias = true })
                    g.DrawCircle(c, c, d / 2f, blanco);
            }
            return bmp;
        }
    }

    // LA ROCOLA (Form1): lo de XP que la letra necesita saber (en la pantalla)
    public partial class Form1
    {
        // lo que suena es una cancion con la letra puesta: su ruta, o null
        internal string RocolaOsLetraRuta() { return nowPlaying != null && !nowPlaying.IsVideo && !videoOn ? rocolaOsLetraRuta : null; }
        // ¿se puede ver la letra? (nada de eso abierto: el reposo ya exige que nadie toque nada, pero se abre algo con el reposo aun a la vista)
        internal bool RocolaOsLetraPermite()
        {
            return !attractOn && !searchOpen && !configMode && !ajustesAbiertos && !AsistenteVisible && !(panelSongs != null && panelSongs.Visible);
        }
        // la posicion (la que se oye) y la duracion de lo que suena, en segundos
        // (la 59, letra_a_tiempo) una de Spotify (o tuya que suena desde Spotify): donde va LA CANCION, sin el silencio de la espera ni los huecos
        internal double RocolaOsLetraPos()
        {
            IAudioSource r = reader;
            RocolaOsFuenteSpotify sp = r as RocolaOsFuenteSpotify ?? (r as RocolaOsFuenteCalidad)?.Nucleo;
            if (sp == null || !RocolaOsLetraSuena.ATiempo) return PosicionActual();
            try
            {
                double t;
                if (!PosicionPorReloj(out t)) t = r.CurrentTime.TotalSeconds - sp.CasaSeg - RetrasoAudible() / 1000.0;
                return sp.LetraDonde(t);
            }
            catch { return PosicionActual(); }
        }
        // para la bitacora: UNA vez por cancion de Spotify, lo que se espero, lo recortado y los huecos (para mirarlo en el bar)
        private RocolaOsFuenteSpotify rocolaOsLetraSp;
        private void RocolaOsLetraApunta(IAudioSource r)
        {
            RocolaOsFuenteSpotify sp = r as RocolaOsFuenteSpotify ?? (r as RocolaOsFuenteCalidad)?.Nucleo;
            if (ReferenceEquals(sp, rocolaOsLetraSp)) return;
            RocolaOsFuenteSpotify antes = rocolaOsLetraSp; rocolaOsLetraSp = sp;
            if (antes == null || antes.CuadrosSonido == 0 || !RocolaOsLetraSuena.ATiempo) return;
            double espera, recorte, huecos; antes.LetraCuentas(out espera, out recorte, out huecos);
            RocolaOs.Apunta("letra", "espera " + espera.ToString("0.0", CultureInfo.InvariantCulture) + " s, recortado " + recorte.ToString("0.00", CultureInfo.InvariantCulture)
                + " s, huecos " + huecos.ToString("0.0", CultureInfo.InvariantCulture) + " s; la letra iba en el s "
                + antes.LetraFin.ToString("0.00", CultureInfo.InvariantCulture) + " de " + (antes.CancionMs / 1000.0).ToString("0.00", CultureInfo.InvariantCulture));
        }
        internal double RocolaOsLetraTotal()
        {
            try { IAudioSource r = reader; return r != null ? r.TotalTime.TotalSeconds : 0; } catch { return 0; }
        }
        // g380 y g381 (la tarjeta): sin ROCOLA_OS o con la letra apagada, nada
        internal static bool RocolaOsLetraCielo { get { return RocolaOsLetraSuena.Va; } }   // (la 68: al momento)
    }

    internal sealed partial class GpuPanel
    {
        private const int LetraMaxPz = 16;
        private readonly Dictionary<int, RocolaOsLetraLinea> letraLineas = new Dictionary<int, RocolaOsLetraLinea>();
        private RocolaOsLetra letraDe;                 // la letra que tienen horneada las lineas
        private RocolaOsLetraItems letraIt;
        private RocolaOsLetraLinea letraPend;           // el verso al que le falta la textura del mapa desenfocado (el cuadro siguiente la crea)
        // (30-11-2026, rendimiento) el horneado en un hilo de fondo: la generacion sube al soltar todo (otra cancion, otro tamano, quitar la letra) y lo viejo se descarta
        private volatile int letraGen;
        private readonly object letraCola = new object();
        private readonly List<RocolaOsLetraTrabajo> letraPorHacer = new List<RocolaOsLetraTrabajo>();
        private readonly Queue<RocolaOsLetraTrabajo> letraListos = new Queue<RocolaOsLetraTrabajo>();
        private System.Threading.Thread letraHilo;
        private int letraEnCurso;                       // los encargos de esta generacion que el cuadro aun no ha recogido (solo el hilo de la pantalla)
        private GpuStarfield letraEstrellas;
        private int letraAncho, letraAlto; private float letraK = RocolaOsFv2.LetraXp;   // (la 55, FV2, F7) el tamano del verso con que se hornearon las lineas
        private IntPtr letraCreditoTex; private float letraCreditoU, letraCreditoV; private int letraCreditoW, letraCreditoH; private string letraCreditoTexto;
        private GpuStarfield letraCreditoDe;
        private IntPtr letraPuntoTex; private float letraPuntoU, letraPuntoV; private int letraPuntoW;
        // lo de cada cosa de la columna (indice k + 1: el -1 es el sitio vacio de antes del primer verso)
        private string[][] letraRen; private float[] letraY, letraVel; private bool[] letraOk;
        private int letraCurNew = int.MinValue, letraCurOld; private double letraCambioMs = -1e9;
        private double letraPos, letraMedidoMs = -1e9; private bool letraTienePos;
        private float letraIdle, letraPermite;         // 0 a 1: lo abierto del reposo; y si nada de lo otro esta abierto
        private double letraClock = -1;
        private bool letraVa;                          // lo que decidio Prepara para este cuadro
        private float letraAlfa, letraMov;
        // la geometria de la columna (la pone Prepara en cada cuadro)
        private float gL, gR, gTop, gBot, gAnc, gPx, gLh, gGap, gFade, gNom, gSt, letraBot; private int gPad, gAncho;
        // lo que se dibuja (Prepara lo deja listo para Pinta)
        private readonly int[] letraPzK = new int[LetraMaxPz]; private readonly float[] letraPzY = new float[LetraMaxPz], letraPzS = new float[LetraMaxPz], letraPzA = new float[LetraMaxPz], letraPzB = new float[LetraMaxPz], letraPzP = new float[LetraMaxPz];
        private int letraN;
        private readonly Tarjeta.Vtx[] letraBatch = new Tarjeta.Vtx[6 * 120];
        private int letraBatchN;
        private readonly float[] letraYs = new float[16], letraXs = new float[28];
        private StreamWriter letraLog; private bool letraLogProbado, letraGeoAnotada; private double letraLogMs = -1e9;
        private int letraHorneados;                    // (la prueba)
        private float letraMsHornea, letraMsBlur, letraMsSube;   // (la prueba) lo que tardo lo mas caro de cada paso desde la ultima linea del log
        private float letraAncSuave = float.NaN; private double letraAncMs;
        private float letraBajoLuna = float.NaN;   // (1-12-2026, luna B) el ancla bajo la luna con su histeresis de 2 px (solo el hilo de la pantalla)
        private float letraCurY;                       // (la prueba) donde esta el verso que se canta

        // LA GEOMETRIA de la columna: todo en proporcion al alto y al ancho. El borde izquierdo queda a la derecha de la estrella en el extremo izquierdo de su
        // recorrido (su centro minimo mas su radio y medio): la cuenta es la de StarTravelCenter con el tamano que la dibuja DrawDetailedMoon en el reposo.
        private void LetraGeometria(bool sinc)
        {
            float H = Height, W = Width;
            float rStar = DetailedMoonDiameter(Height, 1f) * MoonSceneScale(1f, true) * .5f;
            float mx = Math.Min(W * .45f, Math.Max(12f, rStar * 1.65f));
            gL = (float)Math.Round(Math.Min(W * .45f, mx + rStar * 1.05f));   // (26-11-2026 el dueno: mas ancha; el borde roza el de la estrella en su extremo izquierdo)
            gR = (float)Math.Round(W - W * .015f);
            gTop = (float)Math.Round(H * .105f);
            gSt = StatusPanelTop(Height, uiBotH, idleH, 1f);   // (el panel con el reposo del todo abierto: la columna no se mueve mientras el panel sube)
            gBot = (float)Math.Round(Math.Min(gSt - H * .045f, H * .48f));   // (28-11-2026: mas arriba, para dejar libre la aurora que sube de la raya del horizonte)
            if (gBot < gTop + H * .2f) gBot = gTop + H * .2f;
            gPx = Math.Max(18f, H * RocolaOsFv2.LetraK); gLh = RocolaOsLetraHornea.AltoRenglon(gPx); gGap = gLh * .5f; gNom = gLh + gGap;   // (la 55, FV2, F7) con la letra grande, el verso mide .066 del alto en vez de .052
            gPad = RocolaOsLetraHornea.Margen(gPx);
            gAncho = Math.Max(120, (int)(gR - gL));
            gFade = (gBot - gTop) * .15f;
            float bajoLuna;
            if (!RocolaOsCieloLuna.EsB)
            {
                float mcx, mcy, mr; Form1.SitioLuna(Width, Height, out mcx, out mcy, out mr);
                bajoLuna = mcy + mr + H * .008f;   // (28-11-2026: el verso que se canta empieza justo bajo la luna de XP, que la columna mas ancha ya no esquiva por los lados)
                letraBajoLuna = float.NaN;
            }
            else
            {   // (1-12-2026, luna B) la luna va por el cielo: el verso empieza bajo ella SOLO si cae dentro de la columna y bajarlo no pasa del 45 % de su alto; si no,
                // el ancla de siempre (la letra se atenua cerca del disco, LetraAlfaEn). Se mueve centesimas de pixel por cuadro: solo se cambia si se movio mas de 2 px.
                bajoLuna = float.NegativeInfinity;
                float mcx, mcy, mr;
                if (RocolaOsCieloLuna.LunaDeAhora(RocolaOsCielo.Escena, out mcx, out mcy, out mr) && mcx + mr > gL && mcx - mr < gR)
                {
                    float v = mcy + mr + H * .008f;
                    if (v <= gTop + (gBot - gTop) * .45f)
                    {
                        if (!float.IsNaN(letraBajoLuna) && Math.Abs(v - letraBajoLuna) <= 2f) v = letraBajoLuna;
                        bajoLuna = letraBajoLuna = v;
                    }
                    else letraBajoLuna = float.NaN;
                }
                else letraBajoLuna = float.NaN;
            }
            gAnc = Math.Max(gTop + (gBot - gTop) * (sinc ? .22f : .10f), bajoLuna);
            if (RocolaOsCieloLuna.EsB)
            {   // (1-12-2026, luna B) cuando la luna entra o sale de la columna el ancla no salta: se acerca a su sitio en ~0,3 s
                double ms = AhoraMs();
                if (float.IsNaN(letraAncSuave) || ms - letraAncMs > 500) letraAncSuave = gAnc;
                else letraAncSuave += (gAnc - letraAncSuave) * (float)(1.0 - Math.Exp(-Math.Max(0, ms - letraAncMs) / 1000.0 / 0.1));
                letraAncMs = ms; gAnc = letraAncSuave;
            }
            else letraAncSuave = float.NaN;
        }
        private float LetraPitch(int k)
        {
            if (k < 0 || letraIt == null || k >= letraIt.N || letraIt.Verso[k] < 0) return gLh * .9f + gGap;
            return Math.Max(1, letraRen[k + 1] != null ? letraRen[k + 1].Length : 1) * gLh + gGap;
        }
        // lo que hay de la cosa k (su borde de arriba) a la c: lo que se baja si la c esta en su sitio
        // (dudas_59) la distancia con que se decide como se ve el renglon k: si el que se canta ocupa dos o tres lineas, el que sigue queda mas abajo en
        // pixeles pero sigue siendo «el que sigue»: a los de abajo se les quita ese alto de mas
        private float LetraVistaD(int k, float y)
        {
            float d = (y - gAnc) / gNom;
            if (d <= 0f || !RocolaOsDudas59.Va || letraCurNew < 0 || k < letraCurNew) return d;
            float s = Math.Min(d, 1f);
            return k == letraCurNew ? s : Math.Max(s, d - (LetraPitch(letraCurNew) - gNom) / gNom);
        }
        // (dudas_59) hasta donde llega la columna para la pieza k: el verso que sigue no se apaga por abajo aunque tenga dos renglones (la columna se
        // alarga lo que ocupe); del siguiente en adelante, como antes, y sin saltos entre uno y otro
        private float LetraPie(int k, float y, float alto, bool sinc)
        {
            if (!sinc || !RocolaOsDudas59.Va) return gBot;
            float pide = Math.Min(y + alto + gFade + gPad, gSt) - gBot;
            if (pide <= 0f) return gBot;
            return gBot + pide * RocolaOsLetraModelo.Suave(Math.Max(0f, Math.Min(1f, 2f - LetraVistaD(k, y))));
        }
        private float LetraRel(int k, int c)
        {
            float r = 0;
            if (k >= c) { for (int j = c; j < k; j++) r += LetraPitch(j); }
            else { for (int j = k; j < c; j++) r -= LetraPitch(j); }
            return r;
        }
        private void LetraMide(int k, RocolaOsLetra l)
        {
            if (k < 0 || k >= letraIt.N || letraRen[k + 1] != null) return;
            int v = letraIt.Verso[k];
            letraRen[k + 1] = v < 0 ? new string[] { "" } : RocolaOsLetraHornea.Parte(l.Versos[v], gPx, gAncho);
            if (v >= 0 && letraAn != null) { try { letraAn[k + 1] = RocolaOsLetraMedida.Ancho(letraRen[k + 1], gPx); } catch { letraAn[k + 1] = gAncho; } }   // (4-12-2026) lo que ocupa su texto: el velo no pasa de ahi
        }

        // g381: lo vivo de cada cuadro (antes de abrirlo: aqui se hornea y se sube)
        internal void RocolaOsLetraPrepara()
        {
            bool seVeia = letraVa;   // (la 65, letra_dia) si en el cuadro anterior ya se veia
            letraVa = false;
            bool va = Form1.RocolaOsLetraCielo;
            if (stars == null || (!va && letraEstF >= 1f)) { LetraLibera(); letraEstF = 1f; RocolaOsLetraEstrella.Factor = 1f; return; }
            Form1 r = RocolaOs.LaRocola;
            RocolaOsLetra l = va ? RocolaOsLetraSuena.Actual : null;   // (la 68: recien apagada, la estrella recobra su luz con suavidad)
            double ms = AhoraMs();
            if (RocolaOsLetraAlinea.Reloj) RocolaOsLetraAlinea.Cuadro(ms);   // (la 55, pruebas: ROCOLA_LETRA_ALINEA_RELOJ)
            double dt = letraClock < 0 ? 0 : Math.Max(0, Math.Min(0.25, (ms - letraClock) / 1000.0)); letraClock = ms;
            string ruta = r != null ? r.RocolaOsLetraRuta() : null;
            if (r == null || l == null || l.Versos.Length == 0 || ruta == null || l.Ruta != ruta || idleBlend <= 0.001f)
            {   // (no se ve: el reposo cerrado, otra cancion o sin letra)
                letraIdle = 0; letraPermite = 1;
                if (idleBlend <= 0.001f || l == null || ruta == null || l.Ruta != ruta) LetraLibera();
                letraTienePos = false; letraCurNew = int.MinValue; letraN = 0;
                LetraEstrellaPrepara(dt, false, 0f, 0f, 0f, 0f);
                return;
            }
            // (la 55, encargo L) LA LETRA ALINEADA CON LA VOZ de la que ya se ve (o la de LRCLIB al apagar el interruptor): los mismos versos con otros
            // tiempos; si la columna tiene las mismas cosas (versos y tramos sin voz), solo cambian los tiempos: nada se suelta ni se vuelve a hornear
            if (letraDe != null && !ReferenceEquals(letraDe, l) && ReferenceEquals(letraDe.Versos, l.Versos) && ReferenceEquals(letraEstrellas, stars)
                && letraAncho == Width && letraAlto == Height && letraIt != null)
            {
                RocolaOsLetraItems ni = RocolaOsLetraModelo.Arma(l, r.RocolaOsLetraTotal());
                if (RocolaOsLetraModelo.MismaForma(ni, letraIt)) { letraIt = ni; letraDe = l; letraCajas = null; }
                else if (ni.Sinc && letraIt.Sinc && ni.N > 0) { LetraAcomoda(ni); letraDe = l; }   // (la 64: sin soltar lo horneado; antes la columna parpadeaba)
            }
            if (!ReferenceEquals(letraEstrellas, stars) || letraAncho != Width || letraAlto != Height || !ReferenceEquals(letraDe, l) || letraK != RocolaOsFv2.LetraK)
            {
                LetraLibera(); letraEstrellas = stars; letraAncho = Width; letraAlto = Height; letraDe = l; letraK = RocolaOsFv2.LetraK;
                letraTienePos = false; letraCurNew = int.MinValue; letraPermite = 1;
                letraIt = RocolaOsLetraModelo.Arma(l, r.RocolaOsLetraTotal());
                int nn = letraIt.N + 2;
                letraRen = new string[nn][]; letraY = new float[nn]; letraVel = new float[nn]; letraOk = new bool[nn]; letraAn = new float[nn];
            }
            RocolaOsLetraItems it = letraIt;
            // el reposo abierto (de 0,55 a 1) y que no haya nada abierto encima (se va en 0,15 s)
            letraIdle = RocolaOsLetraModelo.Suave((idleBlend - 0.55) / 0.45);
            float permiteMeta = r.RocolaOsLetraPermite() ? 1f : 0f;
            letraPermite += (permiteMeta - letraPermite) * (float)(1.0 - Math.Exp(-dt / 0.05));
            if (Math.Abs(letraPermite - permiteMeta) < 0.01f) letraPermite = permiteMeta;
            if (permiteMeta == 0f)
            {   // se fue: se deja ir lo que habia sin volver a calcular nada
                letraAlfa = letraIdle * letraPermite;
                letraVa = letraN > 0 && letraAlfa > 0.004f;
                LetraEstrellaPrepara(dt, false, 0f, 0f, 0f, 0f);
                return;
            }
            if (it.N == 0) { letraN = 0; LetraEstrellaPrepara(dt, false, 0f, 0f, 0f, 0f); return; }
            // la posicion: la que se oye, medida a lo mas cada 50 ms y suavizada entre una medida y otra
            double total = r.RocolaOsLetraTotal();
            bool mide = ms - letraMedidoMs >= 50; double medido = 0;
            if (mide) { medido = r.RocolaOsLetraPos(); letraMedidoMs = ms; }
            // (la 59: con letra_a_tiempo, tambien se suma dt en el cuadro en que se mide; RocolaOs.LetraPalabras.cs)
            letraPos = RocolaOsLetraPalabras.Suaviza(letraPos, letraTienePos, medido, mide, dt, mide && RocolaOsLetraSuena.ATiempo);
            if (mide) letraTienePos = true;
            double pos = letraPos;
            if (it.Sinc) { double adelanto = RocolaOsLetraAlinea.AdelantoS; if (adelanto > 0) pos += adelanto; }   // (la 55, encargo L: el pequeno adelanto; apagado, 0)
            letraPosFrame = pos;
            LetraGeometria(it.Sinc);
            int cur, lo, hi; float frac = 0f;
            letraMov = 0f;
            if (it.Sinc)
            {
                cur = RocolaOsLetraModelo.Actual(it, pos);
                if (letraCurNew == int.MinValue) { letraCurNew = letraCurOld = cur; letraCambioMs = -1e9; Array.Clear(letraOk, 0, letraOk.Length); }
                else if (cur != letraCurNew)
                {
                    if (Math.Abs(cur - letraCurNew) > 5) { letraCurNew = letraCurOld = cur; letraCambioMs = -1e9; Array.Clear(letraOk, 0, letraOk.Length); }
                    else { letraCurOld = letraCurNew; letraCurNew = cur; letraCambioMs = ms; }
                }
                lo = Math.Max(-1, Math.Min(letraCurOld, letraCurNew) - 3); hi = Math.Min(it.N - 1, Math.Max(letraCurOld, letraCurNew) + 9);
                for (int k = Math.Max(0, lo); k <= hi; k++) LetraMide(k, l);
                double el = (ms - letraCambioMs) / 1000.0;
                double stag = RocolaOsLetraModelo.RetrasoS * RocolaOsLetraModelo.CambioS / 0.55;
                float omega = (float)(5.9 / RocolaOsLetraModelo.CambioS);
                for (int k = lo; k <= hi; k++)
                {
                    if (k < 0) continue;
                    double delay = letraCurNew > letraCurOld && k > letraCurOld ? stag * Math.Min(8, k - letraCurOld) : 0;
                    int ca = el >= delay ? letraCurNew : letraCurOld;
                    float meta = gAnc + LetraRel(k, ca);
                    if (!letraOk[k + 1]) { letraY[k + 1] = meta; letraVel[k + 1] = 0f; letraOk[k + 1] = true; }
                    else RocolaOsLetraModelo.Resorte(ref letraY[k + 1], ref letraVel[k + 1], meta, omega, (float)dt);
                    letraMov = Math.Max(letraMov, Math.Abs(letraY[k + 1] - meta));
                }
                if (lo - 1 >= 0) letraOk[lo] = false; if (hi + 2 < letraOk.Length) letraOk[hi + 2] = false;   // (los que salen de la ventana vuelven a su sitio al entrar)
            }
            else
            {   // sin tiempos (la del MP3, o la plainLyrics de LRCLIB): la columna baja despacio y continua, repartida por la cancion
                double p = RocolaOsLetraModelo.Reparto(it.N, pos, total);
                cur = (int)Math.Floor(p); frac = (float)(p - cur);
                lo = Math.Max(0, cur - 3); hi = Math.Min(it.N - 1, cur + 9);
                for (int k = lo; k <= hi; k++) LetraMide(k, l);
                for (int k = lo; k <= hi; k++) letraY[k + 1] = gAnc + LetraRel(k, cur) - frac * LetraPitch(cur);
                letraCurNew = cur;
            }
            // lo que se ve: lo que cae dentro de la columna (con sus alfas, desenfoques y tamanos segun su sitio)
            letraAlfa = letraIdle * letraPermite;
            letraN = 0; letraCurY = float.NaN;
            RocolaOsLetraDia.Paso(ms, seVeia);
            for (int k = Math.Max(0, lo); k <= hi && letraN < LetraMaxPz; k++)
            {
                float y = letraY[k + 1];
                float alto = Math.Max(1, letraRen[k + 1].Length) * gLh;
                if (y + alto < gTop - gPad || y > gBot + gPad) continue;
                float d = (y - gAnc) / gNom, a, b, s, pv = 0f;
                if (it.Sinc)
                {
                    float dv = LetraVistaD(k, y); a = RocolaOsLetraDia.Verso(dv, RocolaOsLetraModelo.AlfaD(dv)); b = RocolaOsLetraModelo.BlurD(dv); s = RocolaOsLetraModelo.EscalaD(d);
                    if (it.Verso[k] < 0) { if (k != letraCurNew) continue; pv = RocolaOsLetraModelo.PuntosVis(it, k, pos); if (pv <= 0.004f) continue; }
                    if (k == letraCurNew) letraCurY = y;
                }
                else { a = RocolaOsLetraModelo.AlfaMp3; b = 0f; s = 1f; if (k == cur) letraCurY = y; }
                letraPzK[letraN] = k; letraPzY[letraN] = y; letraPzS[letraN] = s; letraPzA[letraN] = a; letraPzB[letraN] = b; letraPzP[letraN] = pv; letraN++;
            }
            // lo horneado: el dibujo y el desenfoque van en un hilo de fondo (30-11-2026, rendimiento); aqui, en el orden de lo que se ve (el que se canta, los que
            // siguen, el anterior), se encarga lo que falte y se crea UNA textura por cuadro (primero la desenfocada que quedo pendiente, despues la nitida del primero listo)
            int hechos = 0, baseK = Math.Max(0, cur);
            if (letraPend != null) { RocolaOsLetraLinea pl = letraPend; letraPend = null; if (pl.Pend != null) LetraSubeBorroso(pl); hechos++; }
            RocolaOsLetraTrabajo tr; bool viejo;
            while (LetraRecoge(hechos < 1, out tr, out viejo))
            {
                if (tr.Gen == letraGen && letraEnCurso > 0) letraEnCurso--;
                tr.Ln.Pedido = false;
                if (viejo || tr.Nitido == null || letraEstrellas == null) { if (!viejo && tr.Nitido == null) tr.Ln.Fallo = true; tr.Libera(); continue; }
                LetraSube(tr); hechos++;
            }
            for (int q = 0; q < 12 && letraEnCurso < 2; q++)
            {
                int k = baseK + (q == 0 ? 0 : q <= 7 ? q : -(q - 7));
                if (k < lo || k > hi || k < 0 || k >= it.N || it.Verso[k] < 0) continue;
                RocolaOsLetraLinea ln = LetraLinea(k);
                if (ln.TexA == IntPtr.Zero && !ln.Pedido && !ln.Fallo) LetraPide(ln, k, it.Sinc);
            }
            if (hechos < 1 && LetraTienePuntos() && letraPuntoTex == IntPtr.Zero) { LetraHorneaPunto(); hechos++; }
            if (hechos < 1 && (letraVeloTex == IntPtr.Zero || !ReferenceEquals(letraVeloDe, letraEstrellas))) { LetraHorneaVelo(); hechos++; }
            if (hechos < 1 && (letraCreditoTex == IntPtr.Zero || letraCreditoTexto == null || !string.Equals(letraCreditoProv, l.Proveedor ?? "", StringComparison.Ordinal))) LetraHorneaCredito(l);   // (la 55, B12) sin armar el texto «Letra: ...» en cada cuadro: se compara el proveedor
            if (letraCreditoTex != IntPtr.Zero) LetraRotuloSitio(letraCreditoW - 2 * RocolaOsLetraHornea.Margen(letraCreditoPx) - 12);
            // (4-12-2026) palabra por palabra: las palabras del verso que se canta (una vez por verso)
            if (it.Sinc && cur >= 0 && RocolaOs.AjusteSiNo("letra_palabras")) { try { LetraCajasPrepara(cur, l, total); } catch { letraCajas = null; } }
            else letraCajas = null;
            // las que ya no hacen falta (lejos del verso de ahora) se sueltan
            if (letraLineas.Count > 14) LetraRecorta(baseK);
            letraVa = letraN > 0 && letraAlfa > 0.004f;
            {   // (4-12-2026) la estrella mas tenue mientras pasa por detras del verso que se canta
                int kc = it.Sinc ? letraCurNew : cur;
                bool hayCur = letraVa && !float.IsNaN(letraCurY) && kc >= 0 && kc < it.N && it.Verso[kc] >= 0 && letraRen[kc + 1] != null;
                LetraEstrellaPrepara(dt, hayCur, letraCurY, hayCur ? letraRen[kc + 1].Length * gLh : 0f, hayCur ? letraAn[kc + 1] : 0f, letraAlfa);
            }
            LetraAnota(ms, letraPos, cur, letraCurY, letraMov);   // (la posicion que se oye, sin el adelanto)
        }
        // (la 64) la columna con otras cosas: los versos ya horneados, sus sitios y su velocidad pasan a su lugar nuevo; nada se suelta ni se vuelve a hornear
        private void LetraAcomoda(RocolaOsLetraItems ni)
        {
            int[] m = RocolaOsLetraModelo.Mapa(letraIt, ni);
            int nn = ni.N + 2;
            string[][] ren = new string[nn][]; float[] y = new float[nn], vel = new float[nn], an = new float[nn]; bool[] ok = new bool[nn];
            for (int k = 0; k < letraIt.N; k++)
                if (m[k] >= 0) { int a = k + 1, b = m[k] + 1; ren[b] = letraRen[a]; y[b] = letraY[a]; vel[b] = letraVel[a]; an[b] = letraAn[a]; ok[b] = letraOk[a]; }
            List<KeyValuePair<int, RocolaOsLetraLinea>> lineas = new List<KeyValuePair<int, RocolaOsLetraLinea>>(letraLineas);
            letraLineas.Clear();
            foreach (KeyValuePair<int, RocolaOsLetraLinea> kv in lineas)
                if (kv.Key >= 0 && kv.Key < m.Length && m[kv.Key] >= 0) letraLineas[m[kv.Key]] = kv.Value;
                else kv.Value.Suelta();
            letraCurNew = LetraPasa(m, letraCurNew); letraCurOld = LetraPasa(m, letraCurOld);
            letraRen = ren; letraY = y; letraVel = vel; letraAn = an; letraOk = ok; letraIt = ni; letraCajas = null; letraN = 0;
        }
        // la cosa de ahora en la columna nueva: la misma, o el ultimo verso de antes de ella que sigue
        private static int LetraPasa(int[] m, int k)
        {
            if (k == int.MinValue) return k;
            for (int i = Math.Min(k, m.Length - 1); i >= 0; i--) if (m[i] >= 0) return m[i];
            return -1;
        }
        private bool LetraTienePuntos() { if (letraIt == null) return false; for (int k = 0; k < letraIt.N; k++) if (letraIt.Verso[k] < 0) return true; return false; }
        private RocolaOsLetraLinea LetraLinea(int k)
        {
            RocolaOsLetraLinea ln;
            if (letraLineas.TryGetValue(k, out ln)) return ln;
            ln = new RocolaOsLetraLinea { De = letraEstrellas };
            letraLineas[k] = ln;
            return ln;
        }
        // (30-11-2026, rendimiento) el encargo de un verso al hilo de fondo
        private void LetraPide(RocolaOsLetraLinea ln, int k, bool conBlur)
        {
            RocolaOsLetraTrabajo t = new RocolaOsLetraTrabajo { Ln = ln, Gen = letraGen, Lineas = letraRen[k + 1], Px = gPx, Ancho = gAncho, Blur = conBlur };
            ln.Pedido = true; letraEnCurso++;
            lock (letraCola)
            {
                letraPorHacer.Add(t);
                if (letraHilo == null) letraHilo = RocolaOs.Hilo("letra-hornea", LetraHiloCorre);   // (5-12-2026, la 48.1: AL FONDO, nice 19, como lo demas de fondo: con 2 nucleos el sonido y la pantalla van primero. Antes un escalon bajo la pantalla (nice -1) para que la medida de las canciones no lo retrasara; el verso se pide con el anterior sonando: le sobra tiempo aunque comparta el nucleo con la medida)
                System.Threading.Monitor.Pulse(letraCola);
            }
        }
        // el hilo de fondo: solo SKBitmap (la letra de cada encargo es suya); se va solo tras 30 s sin encargos (la 60; eran 3 s: con versos largos se
        // abria un hilo nuevo por verso, y abrirlo espera en el hilo de la pantalla: 0,5 a 2 ms)
        private void LetraHiloCorre()
        {
            while (true)
            {
                RocolaOsLetraTrabajo t;
                lock (letraCola)
                {
                    while (letraPorHacer.Count == 0)
                        if (!System.Threading.Monitor.Wait(letraCola, 30000) && letraPorHacer.Count == 0) { letraHilo = null; return; }
                    t = letraPorHacer[0]; letraPorHacer.RemoveAt(0);
                }
                if (t.Gen == letraGen && !t.Ln.Descartada)
                {
                    try
                    {
                        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                        t.Nitido = RocolaOsLetraHornea.Dibuja(t.Lineas, t.Px, t.Ancho); t.CajaA = RocolaOsTrozos60.Caja(t.Nitido);
                        long t1 = System.Diagnostics.Stopwatch.GetTimestamp(); t.MsD = Ms(t1 - t0);
                        if (t.Blur && t.Gen == letraGen && !t.Ln.Descartada)
                        {
                            t.Borroso = RocolaOsLetraHornea.Desenfoca(t.Nitido, t.Px); t.CajaN = RocolaOsTrozos60.Caja(t.Borroso);
                            t.MsB = Ms(System.Diagnostics.Stopwatch.GetTimestamp() - t1);
                        }
                    }
                    catch { t.Libera(); }
                }
                lock (letraCola) letraListos.Enqueue(t);
            }
        }
        // lo que el hilo de fondo dejo listo: los viejos (otra generacion o linea soltada) siempre salen; uno bueno solo si puede (una textura por cuadro)
        private bool LetraRecoge(bool puede, out RocolaOsLetraTrabajo t, out bool viejo)
        {
            t = null; viejo = false;
            lock (letraCola)
            {
                if (letraListos.Count == 0) return false;
                RocolaOsLetraTrabajo h = letraListos.Peek();
                bool v = h.Gen != letraGen || h.Ln.Descartada;
                if (!v && !puede) return false;
                t = letraListos.Dequeue(); viejo = v; return true;
            }
        }
        // la textura del mapa nitido (y, si la letra lleva tiempos, el desenfocado queda para el cuadro siguiente)
        private void LetraSube(RocolaOsLetraTrabajo t)
        {
            GpuStarfield st = letraEstrellas; RocolaOsLetraLinea ln = t.Ln; SKBitmap bmp = t.Nitido;
            long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
            float u, v; IntPtr tex = st.CreateOverlay(bmp, out u, out v);
            letraMsHornea = Math.Max(letraMsHornea, t.MsD); letraMsBlur = Math.Max(letraMsBlur, t.MsB); letraMsSube = Math.Max(letraMsSube, Ms(System.Diagnostics.Stopwatch.GetTimestamp() - t1));
            ln.TexA = tex; ln.UA = u; ln.VA = v; ln.WA = bmp.Width; ln.HA = bmp.Height; ln.CajaA = t.CajaA; ln.CajaN = t.CajaN; letraHorneados++;
            t.Nitido = null; bmp.Dispose();
            if (t.Borroso != null) { ln.Pend = t.Borroso; t.Borroso = null; letraPend = ln; }
        }
        // la textura del mapa desenfocado, ya horneado
        private void LetraSubeBorroso(RocolaOsLetraLinea ln)
        {
            GpuStarfield st = letraEstrellas; SKBitmap bl = ln.Pend; ln.Pend = null;
            if (st == null || bl == null) { if (bl != null) bl.Dispose(); return; }
            ln.TexN = st.CreateOverlay(bl, out ln.UN, out ln.VN); ln.WN = bl.Width; ln.HN = bl.Height; letraHorneados++;
            bl.Dispose();
        }
        private static float Ms(long ticks) { return (float)(ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency); }
        private void LetraHorneaPunto()
        {
            GpuStarfield st = letraEstrellas; if (st == null) return;
            int d = Math.Max(8, (int)Math.Round(Height * .02f));
            SKBitmap bmp = RocolaOsLetraHornea.Punto(d);
            letraPuntoTex = st.CreateOverlay(bmp, out letraPuntoU, out letraPuntoV); letraPuntoW = bmp.Width; bmp.Dispose(); letraHorneados++;
        }
        private string letraCreditoProv = "";
        private static string LetraCreditoTexto(RocolaOsLetra l) { return "Letra: " + (l.Proveedor ?? ""); }
        private void LetraHorneaCredito(RocolaOsLetra l)
        {
            GpuStarfield st = letraEstrellas; if (st == null) return;
            string t = LetraCreditoTexto(l);
            if (letraCreditoTex != IntPtr.Zero) Tarjeta.Suelta(letraCreditoTex);
            letraCreditoTex = IntPtr.Zero;
            float px = Math.Max(11f, Height * 0.0175f); letraCreditoPx = px;
            SKBitmap bmp = RocolaOsLetraHornea.Dibuja(new string[] { t }, px, RocolaOsLetraHornea.AnchoDe(t, px));
            letraCreditoTex = st.CreateOverlay(bmp, out letraCreditoU, out letraCreditoV); letraCreditoW = bmp.Width; letraCreditoH = bmp.Height;
            bmp.Dispose(); letraCreditoDe = st; letraCreditoTexto = t; letraCreditoProv = l.Proveedor ?? ""; letraHorneados++;
        }
        private void LetraRecorta(int cur)
        {
            List<int> fuera = null;
            foreach (KeyValuePair<int, RocolaOsLetraLinea> kv in letraLineas)
                if (kv.Key < cur - 4 || kv.Key > cur + 11) { if (fuera == null) fuera = new List<int>(); fuera.Add(kv.Key); }
            if (fuera == null) return;
            foreach (int k in fuera) { letraLineas[k].Suelta(); letraLineas.Remove(k); }
        }
        private void LetraLibera()
        {
            // (30-11-2026, rendimiento) otra generacion: lo pendiente y lo listo del hilo de fondo se descarta (los mapas sin recoger se liberan; lo que el hilo
            // tenga entre manos llega viejo y se libera al recogerlo)
            letraGen++; letraEnCurso = 0;
            lock (letraCola)
            {
                letraPorHacer.Clear();
                while (letraListos.Count > 0) letraListos.Dequeue().Libera();
            }
            if (letraLineas.Count > 0) { foreach (RocolaOsLetraLinea ln in letraLineas.Values) ln.Suelta(); letraLineas.Clear(); }
            if (letraCreditoTex != IntPtr.Zero) { Tarjeta.Suelta(letraCreditoTex); letraCreditoTex = IntPtr.Zero; }
            if (letraPuntoTex != IntPtr.Zero) { Tarjeta.Suelta(letraPuntoTex); letraPuntoTex = IntPtr.Zero; }
            if (letraVeloTex != IntPtr.Zero) { Tarjeta.Suelta(letraVeloTex); letraVeloTex = IntPtr.Zero; }
            letraCajas = null; letraAn = null; letraRotW = -1; letraRotuloCabe = false;
            letraCreditoTexto = null; letraVa = false; letraN = 0; letraDe = null; letraIt = null; letraEstrellas = null; letraPend = null;
            letraRen = null; letraY = null; letraVel = null; letraOk = null; letraCurNew = int.MinValue;
        }

        // g380: lo que se ve (dentro del cuadro)
        internal void RocolaOsLetraPinta()
        {
            if (!letraVa || letraN <= 0 || letraAlfa <= 0.004f) return;
            GpuStarfield st = letraEstrellas; if (st == null || !ReferenceEquals(st, stars)) return;
            // donde esta la estrella (y la luna) en este cuadro: el velo oscuro de detras del verso va ahi (4-12-2026: la letra ya no se atenua cerca de ellas)
            LetraEstrellaSitio();
            RocolaOsLetraItems it = letraIt;
            for (int q = 0; q < letraN; q++)
            {
                int k = letraPzK[q]; float y = letraPzY[q], s = letraPzS[q], aTot = letraPzA[q] * letraAlfa;
                if (aTot <= 0.004f) continue;
                letraBot = LetraPie(k, y, it.Verso[k] < 0 ? gLh : Math.Max(1, letraRen[k + 1].Length) * gLh, it.Sinc);
                if (it.Verso[k] < 0)
                {   // los tres puntos: en el sitio del verso, respirando uno tras otro
                    if (letraPuntoTex == IntPtr.Zero) continue;
                    float dd = letraPuntoW; double t = AhoraMs() / 1000.0; float gp = letraPzP[q];
                    float cy = y + gLh * .5f, paso = Height * .02f * 2.2f;
                    for (int i = 0; i < 3; i++)
                    {
                        float br = RocolaOsLetraModelo.PuntoBrillo(t, i);
                        float sz = dd * (1f + .35f * br) * (.7f + .3f * gp);
                        float cx = gL + Height * .02f * .5f + i * paso;
                        LetraCaja(st, letraPuntoTex, cx - sz / 2, cy - sz / 2, cx + sz / 2, cy + sz / 2, letraPuntoU, letraPuntoV, aTot * gp * (.40f + .55f * br));
                    }
                    continue;
                }
                RocolaOsLetraLinea ln;
                if (!letraLineas.TryGetValue(k, out ln) || ln.TexA == IntPtr.Zero) continue;
                float alto = Math.Max(1, letraRen[k + 1].Length) * gLh;
                float bw = letraPzB[q];
                if (ln.TexN == IntPtr.Zero) bw = 0f;
                // el mapa mide el texto mas el margen: el texto empieza en gL, a la escala s desde su borde izquierdo y desde el centro del bloque
                float cyb = y + alto * .5f;
                float x0 = gL - gPad * s, x1 = x0 + ln.WA * s, y0 = cyb - ln.HA * s * .5f, y1 = cyb + ln.HA * s * .5f;
                // (4-12-2026) el velo suave detras del verso, solo donde pasa la estrella o la luna
                LetraVelo(st, y0 + gPad * s, alto * s, letraAn != null ? letraAn[k + 1] : gAncho, s, aTot);
                RocolaOsLetraCajas cj = letraCajas;
                if (it.Sinc && k == letraCurNew && cj != null && cj.K == k)
                {   // (4-12-2026) palabra por palabra: el verso que se canta, cada palabra con su llenado
                    LetraPalabras(st, ln, cj, x0, y0, s, aTot);
                    continue;
                }
                // (la 65, letra_dia) de dia, los que ya se cantaron se quedan dorados al irse (y el que se canta, si no va palabra por palabra)
                if (it.Sinc)
                {   // (el que se canta entero se dora mientras sube a su sitio, sin golpe)
                    float dv = LetraVistaD(k, letraPzY[q]); letraTinte = RocolaOsLetraModelo.TinteD(dv);
                    if (RocolaOsLetraDia.K > 0f && (k < letraCurNew || (k == letraCurNew && cj == null))) letraTinte = RocolaOsLetraDia.Color(k < letraCurNew ? 1f : RocolaOsLetraDia.Llega(dv), letraTinte);
                }
                LetraRecorte(ln, x0, y0, s);
                if (bw < 0.995f) LetraCaja(st, ln.TexA, x0, y0, x1, y1, ln.UA, ln.VA, aTot * (1f - bw));
                if (bw > 0.005f) LetraCaja(st, ln.TexN, x0, y0, x1, y1, ln.UN, ln.VN, aTot * bw);
                letraTinte = 0xFFFFFFu; recLn = null;
            }
            // «Letra: LRCLIB»: en la fila de AHORA SUENA del panel (lo pinta la capa de antes de la ficha, ya con el panel debajo) o, si no cabe o no hay capas, abajo a la derecha
            if (letraCreditoTex != IntPtr.Zero && ReferenceEquals(letraCreditoDe, st) && !LetraRotuloLejos)
            {
                float x1 = Width - Width * 0.014f, y1 = gSt - Height * 0.004f;
                DibujaRotulo(st, x1 - letraCreditoW, y1 - letraCreditoH, letraAlfa);
            }
        }
        private readonly Tarjeta.Vtx[] letraQuad = new Tarjeta.Vtx[6];
        private float starLx, starLy, starLr, moonLx, moonLy, moonLr;
        // el alfa de la columna en y: el desvanecido de arriba y abajo (4-12-2026: nada mas; ni la estrella ni la luna la atenuan, la letra va delante de todo)
        private float LetraAlfaEn(float y) { return RocolaOsLetraModelo.Mascara(y, gTop, letraBot, gFade); }
        // UNA CAJA con su mapa (blanco): recortada a la columna y partida en tiras (el desvanecido); el alfa de cada esquina sale de LetraAlfaEn. a: el alfa de todo.
        private void LetraCaja(GpuStarfield st, IntPtr tex, float x0, float y0, float x1, float y1, float u1, float v1, float a)
        {
            if (a <= 0.004f || x1 <= x0 || y1 <= y0) return;
            letraTx[0] = x0; letraTa[0] = 1f; letraTx[1] = x1; letraTa[1] = 1f;
            LetraTira(st, tex, x0, y0, 1f, x1 - x0, y1 - y0, u1, v1, letraTx, letraTa, 2, y0, y1, 0f, a);
            LetraRemata(st);
        }
        private uint LetraCol(float y, float a)
        {
            int al = (int)Math.Max(0, Math.Min(255, 255f * a * LetraAlfaEn(y) + 0.5f));
            return ((uint)al << 24) | letraTinte;
        }
        private uint letraTinte = 0xFFFFFFu;
        private static Tarjeta.Vtx LetraVt(float x, float y, float u, float v, uint c) { Tarjeta.Vtx r = new Tarjeta.Vtx(); r.X = x - 0.5f; r.Y = y - 0.5f; r.Z = 0; r.Rhw = 1; r.Color = c; r.U = u; r.V = v; return r; }

        // (las pruebas: ROCOLA_LETRA_LOG=archivo: una linea por cuadro como mucho cada 50 ms, con la hora de pared, la posicion, la cosa de la columna, donde esta
        // el verso que se canta (y) y cuanto le falta a lo que se mueve (mov, en pixeles))
        private void LetraAnota(double ms, double pos, int cur, float ycur, float mov)
        {
            if (!letraLogProbado)
            {
                letraLogProbado = true;
                string ruta = Environment.GetEnvironmentVariable("ROCOLA_LETRA_LOG");
                if (!string.IsNullOrEmpty(ruta)) { try { letraLog = new StreamWriter(ruta, true, new System.Text.UTF8Encoding(false)); letraLog.AutoFlush = true; } catch { letraLog = null; } }
            }
            if (letraLog == null || ms - letraLogMs < 50) return;
            letraLogMs = ms;
            try
            {
                if (!letraGeoAnotada)
                {   // (la primera linea dice donde esta la columna, para que la prueba mida contra eso)
                    letraGeoAnotada = true;
                    letraLog.WriteLine("geo L=" + gL.ToString("0", CultureInfo.InvariantCulture) + " R=" + gR.ToString("0", CultureInfo.InvariantCulture) + " T=" + gTop.ToString("0", CultureInfo.InvariantCulture)
                        + " B=" + gBot.ToString("0", CultureInfo.InvariantCulture) + " A=" + gAnc.ToString("0", CultureInfo.InvariantCulture) + " px=" + gPx.ToString("0.0", CultureInfo.InvariantCulture)
                        + " lh=" + gLh.ToString("0.0", CultureInfo.InvariantCulture) + " nom=" + gNom.ToString("0.0", CultureInfo.InvariantCulture));
                }
                letraLog.WriteLine(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture) + " pos=" + pos.ToString("0.000", CultureInfo.InvariantCulture)
                    + " cosa=" + cur.ToString(CultureInfo.InvariantCulture) + " y=" + ycur.ToString("0.0", CultureInfo.InvariantCulture) + " mov=" + mov.ToString("0.0", CultureInfo.InvariantCulture)
                    + " idle=" + letraIdle.ToString("0.00", CultureInfo.InvariantCulture) + " piezas=" + letraN.ToString(CultureInfo.InvariantCulture)
                    + " estrella=" + RocolaOsLetraEstrella.Factor.ToString("0.000", CultureInfo.InvariantCulture) + " horneados=" + letraHorneados.ToString(CultureInfo.InvariantCulture)
                    + " ms_dibuja=" + letraMsHornea.ToString("0.0", CultureInfo.InvariantCulture) + " ms_borra=" + letraMsBlur.ToString("0.0", CultureInfo.InvariantCulture) + " ms_sube=" + letraMsSube.ToString("0.0", CultureInfo.InvariantCulture) + " dia=" + RocolaOsLetraDia.K.ToString("0.00", CultureInfo.InvariantCulture));
                letraMsHornea = letraMsBlur = letraMsSube = 0f;
            }
            catch { }
        }
    }
}
