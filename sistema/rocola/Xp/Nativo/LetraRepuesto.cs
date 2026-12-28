// (la 65) LA LETRA DE REPUESTO: lo que la letra de siempre NO trae (coreano, japones, chino, emojis; y cirilico, griego o simbolos en las
// letras que no los tengan) salia como un cuadrito. Ahora, solo en ese caso, esa letra se toma de DejaVu Sans y, si tampoco, de
// rocola-repuesto.ttf (recorte de Noto Sans JP, KR, SC y Noto Emoji, licencia OFL; sistema/board/rocola/rootfs_overlay/usr/share/rocola/letras).
// Un texto que la letra de siempre trae entero sigue por el camino de antes: solo se mira si algun glifo salio en 0. El arabe y el hebreo se
// dejan como estan (sin unir las letras ni escribir de derecha a izquierda saldrian mal). Las letras se abren la primera vez que hacen falta
// (Skia las mapea: no se cargan en memoria). Clave «letra_repuesto» (RocolaOs/RocolaOs.LetraRepuesto.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SkiaSharp;

namespace Rocola.Nativo
{
    internal static class LetraRepuesto
    {
        // quien dice si va; sin nadie (o sin ROCOLA_OS), como en XP
        internal static Func<bool> Pregunta;
        private static int va = -1;
        internal static bool Va { get { if (va < 0) va = Pregunta != null && Pregunta() ? 1 : 0; return va == 1; } }
        private static readonly object llave = new object();
        // (pruebas) vuelve a preguntar y a abrir
        internal static void Olvida() { lock (llave) { va = -1; tipos = null; quien.Clear(); fuentes.Clear(); hechos.Clear(); limpios.Clear(); } }

        // ---------------------------------------------------------------- lo que no se ensena
        // Las partes de un emoji compuesto que sin armarlas saldrian sueltas (de una familia queda la primera persona; sin tono de piel; sin
        // los marcadores invisibles) y la mitad suelta de un par sustituto. Las banderas quedan como sus dos letras en cuadro.
        // cuantas letras de 's' desde 'i' sobran (0: se queda)
        internal static int Sobra(string s, int i)
        {
            char c = s[i];
            if (c < '\u200D') return 0;
            if ((c >= '\uFE00' && c <= '\uFE0F') || c == '\u20E3' || c == '\uFEFF') return 1;   // (FEFF: la marca invisible del principio de un archivo)
            if (c == '\u200D')
            {
                if (i == 0 || !(char.IsLowSurrogate(s[i - 1]) || (s[i - 1] >= '\u2300' && s[i - 1] <= '\u2BFF') || s[i - 1] == '\uFE0F')) return 0;
                if (i + 1 >= s.Length) return 1;
                if (char.IsHighSurrogate(s[i + 1])) return i + 2 < s.Length && char.IsLowSurrogate(s[i + 2]) ? 3 : 2;
                return s[i + 1] >= '\u2300' && s[i + 1] <= '\u2BFF' ? 2 : 1;
            }
            if (!char.IsSurrogate(c)) return 0;
            if (char.IsLowSurrogate(c)) return i > 0 && char.IsHighSurrogate(s[i - 1]) ? 0 : 1;
            if (i + 1 >= s.Length || !char.IsLowSurrogate(s[i + 1])) return 1;
            int cp = char.ConvertToUtf32(c, s[i + 1]);
            return (cp >= 0x1F3FB && cp <= 0x1F3FF) || (cp >= 0xE0000 && cp <= 0xE01EF) ? 2 : 0;
        }
        // Un nombre copiado de una Mac trae el coreano y los acentos del kana en pedazos (como los acentos sueltos de LetraNueva.Junta): la letra
        // que hacen 'a' y el pedazo 'b' que la sigue; '\0' si no hacen ninguna
        internal static char Unida(char a, char b)
        {
            if (b >= '\u1161' && b <= '\u1175') return a >= '\u1100' && a <= '\u1112' ? (char)(0xAC00 + ((a - 0x1100) * 21 + (b - 0x1161)) * 28) : '\0';
            if (b >= '\u11A8' && b <= '\u11C2') return a >= '\uAC00' && a <= '\uD7A3' && (a - 0xAC00) % 28 == 0 ? (char)(a + (b - 0x11A7)) : '\0';
            if ((b != '\u3099' && b != '\u309A') || a < '\u3041' || a > '\u30FE') return '\0';
            int k = a >= '\u30A1' ? a - 0x60 : a;   // (el katakana va en el mismo orden que el hiragana)
            if (k >= 0x306F && k <= 0x307B && (k - 0x306F) % 3 == 0) return (char)(a + (b == '\u3099' ? 1 : 2));   // ha hi fu he ho
            if (b == '\u309A') return '\0';
            if (k == 0x3046) return (char)(a + 0x4E);   // u
            return (k >= 0x304B && k <= 0x3061 && k % 2 == 1) || k == 0x3064 || k == 0x3066 || k == 0x3068 || k == 0x309D ? (char)(a + 1) : '\0';   // ka..chi, tsu, te, to
        }
        // el texto sin lo que sobra y con sus pedazos juntos; si no hay nada de eso, el mismo (sin pedir memoria; el limpio se hace una vez)
        private static readonly Dictionary<string, string> limpios = new Dictionary<string, string>(StringComparer.Ordinal);
        internal static string Limpia(string s)
        {
            if (s == null) return s;
            int i = 0; while (i < s.Length && (s[i] < '\u1161' || (Sobra(s, i) == 0 && (i == 0 || Unida(s[i - 1], s[i]) == '\0')))) i++;
            if (i == s.Length || !Va) return s;
            string ya; lock (llave) if (limpios.TryGetValue(s, out ya)) return ya;
            StringBuilder b = new StringBuilder(s.Length).Append(s, 0, i);
            while (i < s.Length)
            {
                int n = Sobra(s, i); if (n > 0) { i += n; continue; }
                char u = b.Length > 0 ? Unida(b[b.Length - 1], s[i]) : '\0';
                if (u != '\0') b[b.Length - 1] = u; else b.Append(s[i]);
                i++;
            }
            ya = b.ToString();
            lock (llave) { if (limpios.Count > 600) limpios.Clear(); limpios[s] = ya; }
            return ya;
        }

        // ---------------------------------------------------------------- de que letra sale cada una
        private static SKTypeface[] tipos;   // [1] DejaVu Sans, [2] DejaVu Sans Bold, [3] la de repuesto
        private static readonly Dictionary<int, int> quien = new Dictionary<int, int>();   // codigo -> lo que dice Quien
        private static readonly string[] DeDejaVu = { "/usr/share/fonts/truetype/dejavu/DejaVuSans", "/usr/share/fonts/dejavu/DejaVuSans" };
        internal const string Archivo = "/usr/share/rocola/letras/rocola-repuesto.ttf";
        private static SKTypeface Abre(string ruta) { try { return ruta != null && File.Exists(ruta) ? SKTypeface.FromFile(ruta) : null; } catch { return null; } }
        private static void Abre()
        {
            if (tipos != null) return;
            SKTypeface[] t = new SKTypeface[4];
            foreach (string d in DeDejaVu) { if (t[1] == null) t[1] = Abre(d + ".ttf"); if (t[2] == null) t[2] = Abre(d + "-Bold.ttf"); }
            string e = Environment.GetEnvironmentVariable("ROCOLA_LETRA_REPUESTO");
            t[3] = Abre(string.IsNullOrEmpty(e) ? Archivo : e);
            tipos = t;
        }
        private static bool SinArreglo(int cp) { return cp < 0x20 || (cp >= 0x590 && cp <= 0x8FF) || (cp >= 0xFB1D && cp <= 0xFDFF) || (cp >= 0xFE70 && cp <= 0xFEFF); }
        // si a 's' le falta alguna letra que aqui se arregla ('g': sus glifos en la letra de siempre). Un salto de renglon, un tabulador o el arabe
        // tambien salen en 0 y no cuentan: esos textos siguen por el camino de antes
        internal static unsafe bool Falta(string s, ushort* g, int n)
        {
            for (int i = 0, k = 0; i < s.Length && k < n; i++, k++)
            {
                int cp = s[i];
                if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { cp = char.ConvertToUtf32(s[i], s[i + 1]); i++; }
                if (g[k] == 0 && !SinArreglo(cp)) return Va;
            }
            return false;
        }
        // 1 DejaVu, 3 repuesto (el coreano), 5 repuesto sin engordar (los kanji muy cargados se empastaban en negrita), 0 nadie (queda el cuadrito), -1 no se pinta (media pareja suelta, o un emoji que nadie trae). Con la llave puesta
        private static int Quien(int cp)
        {
            int k;
            if (quien.TryGetValue(cp, out k)) return k;
            Abre();
            if (cp >= 0xD800 && cp <= 0xDFFF) k = -1;
            else if (SinArreglo(cp)) k = 0;
            else if (tipos[1] != null && tipos[1].GetGlyph(cp) != 0) k = 1;
            else if (tipos[3] != null && tipos[3].GetGlyph(cp) != 0) k = (cp >= 0x1100 && cp <= 0x11FF) || (cp >= 0x3131 && cp <= 0x318E) || cp >= 0xAC00 && cp <= 0xD7A3 ? 3 : 5;
            else k = cp >= 0x1F000 ? -1 : 0;
            quien[cp] = k;
            return k;
        }
        private static readonly Dictionary<(SKFont, int), SKFont> fuentes = new Dictionary<(SKFont, int), SKFont>();
        // la letra de repuesto 'k' con el tamano y el modo de 'como' (y negrita si ella lo es)
        private static SKFont Fuente(SKFont como, int k)
        {
            SKFont f;
            if (fuentes.TryGetValue((como, k), out f)) return f;
            SKTypeface t = como.Typeface;   // (no se suelta: es la misma de quien pide)
            bool gorda = como.Embolden || (t != null && t.FontWeight >= 600);
            SKTypeface tf = k == 1 && gorda && tipos[2] != null ? tipos[2] : tipos[k == 4 ? 1 : k == 5 ? 3 : k];   // (4: la DejaVu normal, engordada)
            f = new SKFont(tf, como.Size, como.ScaleX, como.SkewX);
            f.Edging = como.Edging; f.Hinting = como.Hinting; f.Subpixel = como.Subpixel; f.LinearMetrics = como.LinearMetrics;
            f.Embolden = gorda && (k == 3 || tf == tipos[1]);
            if (fuentes.Count > 600) fuentes.Clear();
            fuentes[(como, k)] = f;
            return f;
        }
        // la letra y el glifo con que sale 'cp' cuando lo pedido es 'sk'; null: no se pinta
        internal static SKFont De(SKFont sk, int cp, out ushort g)
        {
            g = cp >= 0xD800 && cp <= 0xDFFF ? (ushort)0 : sk.GetGlyph(cp);
            if (g != 0) return sk;
            lock (llave)
            {
                int k = Quien(cp);
                if (k < 0) return null;
                if (k == 0) return sk;
                SKFont f = Fuente(sk, k);
                g = f.GetGlyph(cp);
                if (g == 0 && k == 1) { f = Fuente(sk, 4); g = f.GetGlyph(cp); }   // (la DejaVu negrita no trae todo lo de la normal)
                return f;
            }
        }
        private static readonly ushort[] uno = new ushort[1];
        private static readonly float[] anchoUno = new float[1];
        // el ancho de 'cp' (el de GDI, letra por letra); -1 si nadie lo trae: el del cuadrito, como antes
        internal static float Ancho(SKFont sk, int cp)
        {
            lock (llave)
            {
                ushort g; SKFont f = De(sk, cp, out g);
                if (f == null) return 0f;
                if (g == 0) return -1f;
                uno[0] = g; f.GetGlyphWidths(uno.AsSpan(), anchoUno.AsSpan(), Span<SKRect>.Empty);
                return anchoUno[0];
            }
        }

        // ---------------------------------------------------------------- un renglon entero (el texto de GDI+)
        // (una vez por letra y texto: despues ni se mide ni se pide memoria)
        private sealed class Hecho { internal float[] Anchos; internal float Total; internal SKTextBlob Tira; }
        private static readonly Dictionary<(SKFont, string), Hecho> hechos = new Dictionary<(SKFont, string), Hecho>();
        private static Hecho Renglon(SKFont sk, string s)
        {
            lock (llave)
            {
                Hecho h;
                if (hechos.TryGetValue((sk, s), out h)) return h;
                List<float> anchos = new List<float>(s.Length);
                h = new Hecho();
                using (SKTextBlobBuilder b = new SKTextBlobBuilder())
                {
                    float x = 0f;
                    for (int i = 0; i < s.Length; i++)
                    {
                        int cp = s[i];
                        if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { cp = char.ConvertToUtf32(s[i], s[i + 1]); i++; }
                        ushort g; SKFont f = De(sk, cp, out g);
                        float w = 0f;
                        if (f != null)
                        {
                            uno[0] = g; f.GetGlyphWidths(uno.AsSpan(), anchoUno.AsSpan(), Span<SKRect>.Empty); w = anchoUno[0];
                            b.AddPositionedRun(new ReadOnlySpan<ushort>(uno), f, new ReadOnlySpan<SKPoint>(new[] { new SKPoint(x, 0f) }));
                        }
                        anchos.Add(w); x += w;
                    }
                    h.Total = x;
                    h.Tira = b.Build();
                }
                h.Anchos = anchos.ToArray();
                if (hechos.Count > 600) hechos.Clear();   // (las tiras las suelta el recolector: otro hilo puede estar pintando una)
                hechos[(sk, s)] = h;
                return h;
            }
        }
        // los anchos de cada letra (un par sustituto es una), como TiraSkia.Anchos; devuelve cuantas
        internal static int Anchos(SKFont sk, string s, ref float[] anchos)
        {
            float[] a = Renglon(sk, s).Anchos;
            if (anchos == null || anchos.Length < a.Length) anchos = new float[Math.Max(64, a.Length)];
            Array.Copy(a, anchos, a.Length);
            return a.Length;
        }
        internal static float Mide(SKFont sk, string s) { return Renglon(sk, s).Total; }
        internal static void Dibuja(SKCanvas c, string s, float x, float y, SKFont sk, SKPaint p)
        {
            Hecho h = Renglon(sk, s);
            if (h.Tira != null) c.DrawText(h.Tira, x, y, p);
            GC.KeepAlive(h);
        }
    }
}
