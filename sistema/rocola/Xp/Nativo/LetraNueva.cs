// (la 59, «Mas viva», viva_letra) LA LETRA NUEVA, FIGTREE, en lugar de las letras de XP. Solo cambian los DIBUJOS de las letras: el alto del
// renglon, el ascenso y las cajas siguen siendo los de la letra de XP (Letra.Cara), y ningun texto sale mas ancho que antes (si Figtree sale
// mas ancha se aprieta un poco de lado y, si no basta, se hace mas chica). Lo que Figtree no tiene (otros alfabetos, ♫, ★) sale ENTERO con la
// letra de antes. Courier (ancho fijo) no cambia. La clave se lee la primera vez que se escribe algo: cambiarla vale al volver a abrir.
using System;
using System.Collections.Generic;
using SkiaSharp;

namespace Rocola.Nativo
{
    public static class LetraNueva
    {
        // quien dice si va (RocolaOs/RocolaOs.VivaLetra.cs); sin nadie, la letra de XP
        public static Func<bool> Pregunta;
        private static int va = -1;
        public static bool Va { get { if (va < 0) va = Pregunta != null && Pregunta() ? 1 : 0; return va == 1; } }
        // (pruebas) vuelve a preguntar
        public static void Olvida() { lock (llave) { va = -1; elegidas.Clear(); } }

        internal const float Grande = 1.05f;                 // (la de la maqueta: peso 800, 1,05 de tamano)
        private const float SxMin = 0.86f;                   // lo mas que se aprieta de lado antes de achicar
        private const string Muestra = "Los Tigres del Norte - La Puerta Negra 0123 ¿Quieres otra canción? ÁÑ";
        private static readonly object llave = new object();
        private static SKTypeface t600, t800;
        private static float capFig = 0.70f;

        internal static SKTypeface Tipo(bool gorda)
        {
            lock (llave)
            {
                if (t600 == null) { t600 = Carga("figtree-600.ttf"); t800 = Carga("figtree-800.ttf"); }
                return gorda ? t800 : t600;
            }
        }
        private static SKTypeface Carga(string nombre)
        {
            using (System.IO.Stream s = typeof(LetraNueva).Assembly.GetManifestResourceStream(nombre))
            using (SKData d = SKData.Create(s))
                return SKTypeface.FromData(d);
        }
        // 800 donde va negrita o texto grande; 600 en lo normal
        internal static bool Gorda(bool negrita, float px) { return negrita || px >= 22f; }
        internal static bool Cambia(string familia)
        {
            return Va && !string.Equals(familia, Letras.AnchoFijo, StringComparison.OrdinalIgnoreCase) && !string.Equals(familia, Letras.ConRemates, StringComparison.OrdinalIgnoreCase);
        }
        // una o dos letras (las teclas, las letras de la pared) no se achican por salir un poco mas anchas: les sobra sitio
        internal static float Holgura(string s, float px) { return s.Length <= 2 ? px * 0.4f : 0f; }
        // (la 65) LOS ACENTOS SUELTOS. Un nombre copiado de una Mac trae la «e» y su acento por separado (U+0301): Figtree no tiene el acento suelto y el texto entero
        // salia con la letra de antes; y al resaltar lo buscado, unos pedazos median con una letra y otros con la otra (quedaban encimados: «JoseJose»). Aqui se juntan solo
        // para medir y pintar (el nombre guardado no cambia). Sin acentos sueltos, o con uno que no tiene letra hecha, el mismo texto, sin pedir memoria
        private static readonly string[] Juntas = { "\u0300AÀEÈIÌOÒUÙaàeèiìoòuù", "\u0301AÁEÉIÍOÓUÚYÝaáeéiíoóuúyýCĆNŃSŚZŹcćnńsśzź", "\u0302AÂEÊIÎOÔUÛaâeêiîoôuû", "\u0303AÃNÑOÕaãnñoõ", "\u0308AÄEËIÏOÖUÜYŸaäeëiïoöuüyÿ",
            "\u030AAÅaå", "\u030CCČEĚRŘSŠZŽcčeěrřsšzž", "\u0327CÇcç" };
        internal static string Junta(string s)
        {
            int i = 0; if (s == null) return s; s = LetraRepuesto.Limpia(s);
            while (i < s.Length && (s[i] < '\u0300' || s[i] > '\u036F')) i++;
            if (i == s.Length || !Va) return s;
            System.Text.StringBuilder b = new System.Text.StringBuilder(s.Length);
            foreach (char c in s)
            {
                char hecha = c >= '\u0300' && c <= '\u036F' && b.Length > 0 ? Hecha(b[b.Length - 1], c) : '\0';
                if (hecha != '\0') b[b.Length - 1] = hecha; else b.Append(c);
            }
            return b.Length == s.Length ? s : b.ToString();
        }
        private static char Hecha(char letra, char acento)
        {
            foreach (string j in Juntas) if (j[0] == acento) { for (int k = 1; k + 1 < j.Length; k += 2) if (j[k] == letra) return j[k + 1]; break; }
            return '\0';
        }
        // cuantas letras de 's' son las primeras 'n' de su texto junto (los out de Mide se comparan con el largo del que se dio)
        internal static int Sueltas(string s, string junto, int n)
        {
            if (ReferenceEquals(s, junto) || n >= junto.Length) return ReferenceEquals(s, junto) ? n : s.Length;
            int i = 0; for (int k = 0; k < n; k++) { while (i < s.Length && LetraRepuesto.Va && LetraRepuesto.Sobra(s, i) > 0) i += LetraRepuesto.Sobra(s, i); if (i >= s.Length) break; char x = s[i++]; while (i < s.Length && x != junto[k]) { x = LetraRepuesto.Unida(x, s[i++]); if (x == '\0') break; } }
            return Math.Min(i, s.Length);
        }
        // si Figtree tiene TODAS las letras del texto
        internal static bool Cubre(string s)
        {
            SKTypeface t = Tipo(false);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c <= ' ' || c == '\u00a0') continue;
                if (char.IsSurrogate(c) || t.GetGlyph(c) == 0) return false;
            }
            return true;
        }
        // cuanto baja la linea base para que las mayusculas queden centradas donde estaban las de la letra de antes (en pixeles; capNueva = em nuevo)
        internal static float Baja(SKTypeface viejo, float pxViejo, float pxNuevo)
        {
            int upem = Letras.U16(viejo, "head", 18), cap = Letras.U16(viejo, "OS/2", 0) >= 2 ? Letras.S16(viejo, "OS/2", 88) : 0;
            float capViejo = upem > 0 && cap > 0 ? cap / (float)upem : 0.716f;
            return (capFig * pxNuevo - capViejo * pxViejo) * 0.5f;
        }

        // ---------------------------------------------------------------- el texto de GDI+
        internal struct Eleccion { public SKFont Letra; public float Baja; }
        // (una eleccion por cara, tamano, ajuste y texto: se mide una sola vez y despues no pide memoria)
        private static readonly Dictionary<(Cara, float, int, bool, string), Eleccion> elegidas = new Dictionary<(Cara, float, int, bool, string), Eleccion>();
        private static readonly Dictionary<(bool, float, float, int, bool), SKFont> fuentes = new Dictionary<(bool, float, float, int, bool), SKFont>();
        private static SKFont Fuente(bool gorda, float px, float sx, AjusteLetra h, bool cursiva, SKFont como)
        {
            var k = (gorda, px, sx, (int)h, cursiva);
            SKFont f;
            if (fuentes.TryGetValue(k, out f)) return f;
            f = new SKFont(Tipo(gorda), px, sx, cursiva ? -0.25f : 0f);
            f.Edging = como.Edging; f.Hinting = como.Hinting; f.Subpixel = como.Subpixel; f.LinearMetrics = como.LinearMetrics;
            fuentes[k] = f;
            return f;
        }
        // (la 65) mientras se pinta un renglon por pedazos (lo escrito, resaltado): el renglon entero. La medida se escoge por texto (Elige), y cada pedazo salia con la suya:
        // la letra siguiente se encimaba («Ag José» con «j» escrita)
        [ThreadStatic] internal static string Entero;
        // la letra de Skia con la que se mide y se escribe 's' en lugar de 'vieja' (la de XP de f); devuelve vieja si no toca
        internal static SKFont Skia(Letra f, AjusteLetra h, SKFont vieja, string s, out float baja)
        {
            baja = 0f;
            if (string.IsNullOrEmpty(s) || f.SinNueva || !Cambia(f.Familia)) return vieja; if (Entero != null) s = Junta(Entero);
            lock (llave)
            {
                var k = (f.Cara, f.Px, (int)h, f.Pareja, s);
                Eleccion e;
                if (!elegidas.TryGetValue(k, out e))
                {
                    if (elegidas.Count > 3000) elegidas.Clear();
                    e = Elige(f, h, vieja, s);
                    elegidas[k] = e;
                }
                baja = e.Baja;
                return e.Letra ?? vieja;
            }
        }
        private static Eleccion Elige(Letra f, AjusteLetra h, SKFont vieja, string s)
        {
            if (!Cubre(s)) return new Eleccion();
            bool gorda = Gorda(f.Negrita, f.Px);
            float px = f.Px * Grande, sx = 1f;
            // pareja (la letra de la cancion, que se pinta palabra por palabra): la misma medida para todos los textos de esa letra
            string mide = f.Pareja ? Muestra : s;
            float antes = vieja.MeasureText(mide) + Holgura(mide, f.Px);
            float ahora = Fuente(gorda, px, 1f, h, f.Cursiva, vieja).MeasureText(mide);
            if (ahora > antes && antes > 0f)
            {
                float r = antes / ahora;
                sx = MathF.Max(SxMin, MathF.Floor(r * 50f) / 50f);       // (de 2 % en 2 %, siempre hacia abajo)
                if (r < sx) px = MathF.Floor(px * r / sx * 4f) / 4f;
                // (con el ajuste a los pixeles los anchos no van parejos: se comprueba)
                for (int i = 0; i < 12 && Fuente(gorda, px, sx, h, f.Cursiva, vieja).MeasureText(mide) > antes; i++) px -= 0.25f;
            }
            return new Eleccion { Letra = Fuente(gorda, px, sx, h, f.Cursiva, vieja), Baja = Baja(f.Cara.Tipo, f.Px, px) };
        }
    }
}
