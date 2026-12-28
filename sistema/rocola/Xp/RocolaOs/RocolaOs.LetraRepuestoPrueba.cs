// `rocola-xp --prueba-letra-repuesto` (la 65): los nombres en coreano, japones, chino, ruso, griego o con emojis no salen con cuadritos; lo que la
// letra de siempre trae sale igual, pixel por pixel, y sin pedir mas memoria.
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA rocola-xp --prueba-letra-repuesto [CARPETA_DE_CAPTURAS]
// (la letra de repuesto: la del sistema, o ROCOLA_LETRA_REPUESTO, o la del repositorio si se corre desde el)
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsPruebaLetraRepuesto
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-letra-repuesto", Prueba); }

        private static int Prueba(string[] args)
        {
            int bien = 0, mal = 0;
            void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROCOLA_LETRA_REPUESTO")) && !File.Exists(LetraRepuesto.Archivo))
                for (DirectoryInfo d = new DirectoryInfo(Environment.CurrentDirectory); d != null; d = d.Parent)
                {
                    string r = Path.Combine(d.FullName, "sistema/board/rocola/rootfs_overlay" + LetraRepuesto.Archivo);
                    if (File.Exists(r)) { Environment.SetEnvironmentVariable("ROCOLA_LETRA_REPUESTO", r); break; }
                }
            Func<bool> antes = LetraRepuesto.Pregunta;
            void Pon(bool va) { LetraRepuesto.Pregunta = () => va; LetraRepuesto.Olvida(); }
            Letra chica = Letra.EnPuntos("Trebuchet MS", 11f), gorda = Letra.EnPuntos("Trebuchet MS", 18f, true);
            // lo que sale pintado: con GDI+ (nuevo) y con GDI (TextRenderer)
            SKBitmap Pinta(string s, bool gdi, Letra f, int ancho = 420)
            {
                SKBitmap b = new SKBitmap(ancho, 48);
                using (SKCanvas c = new SKCanvas(b))
                {
                    c.Clear(SKColors.Black);
                    if (gdi) TextoGdi.Escribe(c, s, f, new Rectangle(2, 2, ancho - 4, 44), Color.White, BanderasGdi.SinPrefijo | BanderasGdi.UnRenglon | BanderasGdi.PuntosAlFinal);
                    else using (SKPaint p = new SKPaint { Color = SKColors.White })
                        TextoGdiPlus.Escribe(c, s, f, AjusteLetra.SuaveAjustada, p, new RectangleF(2, 2, ancho - 4, 44), new FormatoTexto(BanderasTexto.SinPartir) { Corte = CorteTexto.PuntosPorLetra });
                }
                return b;
            }
            bool Igual(SKBitmap a, SKBitmap b) { return a.Bytes.AsSpan().SequenceEqual(b.Bytes); }
            int Derecha(SKBitmap b) { for (int x = b.Width - 1; x >= 0; x--) for (int y = 0; y < b.Height; y++) if (b.GetPixel(x, y).Red > 40) return x; return -1; }
            string SinGlifo(string s)
            {
                SKFont sk = chica.Skia(AjusteLetra.SuaveAjustada);
                string t = LetraNueva.Junta(s); string faltan = "";
                for (int i = 0; i < t.Length; i++)
                {
                    int cp = t[i];
                    if (char.IsHighSurrogate(t[i]) && i + 1 < t.Length && char.IsLowSurrogate(t[i + 1])) { cp = char.ConvertToUtf32(t[i], t[i + 1]); i++; }
                    ushort g; if (LetraRepuesto.De(sk, cp, out g) != null && g == 0) faltan += " U+" + cp.ToString("X4");
                }
                return faltan;
            }
            try
            {
                Pon(true);
                var casos = new (string que, string s)[]
                {
                    ("coreano", "방탄소년단 - 봄날"), ("japones (kana)", "きゃりーぱみゅぱみゅ カタカナ"), ("japones (kanji)", "米津玄師 紅蓮華"), ("chino", "周杰伦 邓丽君 學會"),
                    ("ruso", "Кино - Группа крови"), ("griego", "Βαγγέλης Παπαθανασίου"), ("emoji suelto", "Fiesta \U0001F525\U0001F389"),
                    ("emoji compuesto", "\U0001F468\u200D\U0001F469\u200D\U0001F467 \U0001F44D\U0001F3FD \u2764\uFE0F \U0001F1F2\U0001F1FD 1\uFE0F\u20E3"),
                    ("mezcla", "BTS (방탄소년단) – Éxitos del Año ♥ \U0001F60D"),
                };
                foreach (var k in casos) { string f = SinGlifo(k.s); Si(k.que + ": todas las letras tienen dibujo" + (f == "" ? "" : " (faltan" + f + ")"), f == ""); }
                foreach (bool gdi in new[] { false, true })
                {
                    string como = gdi ? "GDI" : "GDI+";
                    foreach (var k in new[] { ("coreano", "한글"), ("kana", "カナ"), ("kanji", "米津"), ("emoji", "\U0001F525\U0001F389") })
                        using (SKBitmap a = Pinta(k.Item2, gdi, chica))
                        using (SKBitmap cuadros = Pinta("\uFFFF\uFFFF", gdi, chica))
                        using (SKBitmap nada = Pinta(" ", gdi, chica))
                            Si(como + " " + k.Item1 + ": se pinta y no son cuadritos", !Igual(a, cuadros) && !Igual(a, nada));
                    // medir y pintar usan lo mismo: lo pintado cabe en lo medido y llega casi hasta su final
                    foreach (var k in casos)
                    {
                        float ancho = gdi ? TextoGdi.Mide(k.s, chica, new Size(int.MaxValue, int.MaxValue), BanderasGdi.SinPrefijo | BanderasGdi.UnRenglon).Width
                            : TextoGdiPlus.Mide(k.s, chica, AjusteLetra.SuaveAjustada, SizeF.Empty, null).Width;
                        using SKBitmap a = Pinta(k.s, gdi, chica, 700);
                        int d = Derecha(a) - 2;
                        Si(como + " " + k.que + ": mide " + (int)ancho + " y pinta hasta " + d, d <= ancho + 2 && d >= ancho - 20);
                    }
                    Si(como + " cadena vacia y medio surrogate: no lanza y el texto sigue", !Lanza(() => { Pinta("", gdi, chica).Dispose(); Pinta("\uD83D", gdi, chica).Dispose(); })
                        && Igual(Pinta("Juan \uD83D", gdi, chica), Pinta("Juan ", gdi, chica)) && Igual(Pinta("\uDD25Juan", gdi, chica), Pinta("Juan", gdi, chica)));
                    string larga = string.Concat(Enumerable.Repeat("한글カナ米\U0001F525abc ", 30));
                    using (SKBitmap a = Pinta(larga, gdi, chica, 200)) Si(como + " " + larga.Length + " letras: se recorta dentro de su caja (hasta " + Derecha(a) + " de 200)", Derecha(a) > 100 && Derecha(a) < 199);
                }

                // (revision) un nombre copiado de una Mac trae el coreano y los acentos del kana en pedazos: sale igual que el junto, y mide igual
                foreach (bool gdi in new[] { false, true })
                    foreach (var k in new[] { ("coreano", "\u1107\u1169\u11B7\u1102\u1161\u11AF BTS", "\uBD04\uB0A0 BTS"), ("kana", "\u30AB\u3099\u30CF\u309A \u304B\u3099", "\u30AC\u30D1 \u304C") })
                        using (SKBitmap a = Pinta(k.Item2, gdi, chica)) using (SKBitmap b = Pinta(k.Item3, gdi, chica))
                            Si((gdi ? "GDI " : "GDI+ ") + k.Item1 + " en pedazos (de una Mac): sale igual que el junto", Igual(a, b));
                {
                    string mac = "\u1107\u1169\u11B7\u1102\u1161\u11AF \u30AB\u3099x\U0001F44D\U0001F3FDy"; int letras, lineas, todas;
                    TextoGdiPlus.Mide(mac, chica, AjusteLetra.SuaveAjustada, SizeF.Empty, null, out todas, out lineas);
                    bool cuadra = todas == mac.Length; string junto = LetraNueva.Junta(mac); int[] fin = { 3, 6, 7, 9, 10, 11, 12, 15 };
                    for (int n = 1; n <= fin.Length; n++) cuadra &= LetraNueva.Sueltas(mac, junto, n) == fin[n - 1];
                    Si("las letras que caben de un nombre en pedazos se cuentan en el nombre dado (" + junto.Length + " de " + mac.Length + ")", cuadra && junto.Length == 8);
                    TextoGdiPlus.Mide("Juan\uFEFF", chica, AjusteLetra.SuaveAjustada, SizeF.Empty, null, out letras, out lineas);
                    using SKBitmap a = Pinta("\uFEFFJuan", false, chica); using SKBitmap b = Pinta("Juan", false, chica);
                    Si("la marca invisible del principio de un archivo (FEFF) no sale", Igual(a, b) && letras == 5);
                }
                // un texto de varios renglones, uno con tabulador o uno en arabe sigue por el camino de antes: igual y sin pedir mas memoria
                foreach (var k in new[] { ("dos renglones", "La Puerta Negra\nLos Tigres del Norte"), ("con tabulador", "La Puerta\tNegra"), ("arabe", "\u0641\u064A\u0631\u0648\u0632") })
                {
                    long[] bytes = new long[2]; SKBitmap[] m = new SKBitmap[2]; float[] an = new float[2];
                    for (int v = 0; v < 2; v++)
                    {
                        Pon(v == 1);
                        using SKBitmap b = new SKBitmap(420, 90); using SKCanvas c = new SKCanvas(b); using SKPaint p = new SKPaint { Color = SKColors.White };
                        string[] distintos = Enumerable.Range(0, 200).Select(i => k.Item2 + " " + i).ToArray();
                        void Una(string t) { TextoGdiPlus.Escribe(c, t, chica, AjusteLetra.SuaveAjustada, p, new RectangleF(0, 0, 420, 90), null); }
                        for (int i = 0; i < 20; i++) Una(k.Item2 + " 0");
                        long d = GC.GetAllocatedBytesForCurrentThread(); foreach (string t in distintos) Una(t);
                        bytes[v] = GC.GetAllocatedBytesForCurrentThread() - d; m[v] = Pinta(k.Item2, true, chica); an[v] = TextoGdiPlus.Mide(k.Item2, chica, AjusteLetra.SuaveAjustada, SizeF.Empty, null).Width;
                    }
                    Si(k.Item1 + ": igual y sin pedir mas memoria (" + bytes[1] + " bytes contra " + bytes[0] + ")", Igual(m[0], m[1]) && an[0] == an[1] && bytes[1] <= bytes[0] + 2048);
                }
                Pon(true);

                // lo que la letra de siempre trae: igual pixel por pixel, sin pedir mas memoria ni tardar mas
                bool nota = chica.Skia(AjusteLetra.SuaveAjustada).GetGlyph('♫') != 0 && gorda.Skia(AjusteLetra.SuaveAjustada).GetGlyph('♫') != 0;
                string[] normales = { "Los Tigres del Norte - La Puerta Negra", "¿Quieres otra canción? ÁÉÍÓÚÑ " + (nota ? "♫" : "") + " 0123", "José José", "AC/DC & Guns N' Roses" };
                bool iguales = true;
                foreach (bool gdi in new[] { false, true }) foreach (Letra f in new[] { chica, gorda }) foreach (string s in normales)
                {
                    Pon(false); SKBitmap a = Pinta(s, gdi, f); Pon(true); SKBitmap b = Pinta(s, gdi, f);
                    iguales &= Igual(a, b); a.Dispose(); b.Dispose();
                }
                Si("lo de siempre (" + normales.Length + " textos, 2 letras, GDI y GDI+): identico pixel por pixel con y sin la de repuesto", iguales);
                (long bytes, double ms) Cuesta(bool va)
                {
                    Pon(va);
                    using SKBitmap b = new SKBitmap(420, 48);
                    using SKCanvas c = new SKCanvas(b);
                    using SKPaint p = new SKPaint { Color = SKColors.White };
                    void Una() { foreach (string s in normales) { TextoGdiPlus.Mide(s, chica, AjusteLetra.SuaveAjustada, SizeF.Empty, null); TextoGdiPlus.Escribe(c, s, chica, AjusteLetra.SuaveAjustada, p, new RectangleF(0, 0, 420, 40), null); } }
                    for (int i = 0; i < 50; i++) Una();
                    long m = GC.GetAllocatedBytesForCurrentThread(); Stopwatch w = Stopwatch.StartNew();
                    for (int i = 0; i < 2000; i++) Una();
                    return (GC.GetAllocatedBytesForCurrentThread() - m, w.Elapsed.TotalMilliseconds);
                }
                var no = Cuesta(false); var si = Cuesta(true);
                Si("lo de siempre no pide mas memoria: " + si.bytes + " bytes contra " + no.bytes, si.bytes <= no.bytes + 1024);
                Console.WriteLine("      tiempo (8000 textos): " + si.ms.ToString("0") + " ms contra " + no.ms.ToString("0"));

                // lo nuevo, ya visto una vez, se pinta por cuadro sin pedir memoria
                Pon(true);
                {
                    using SKBitmap b = new SKBitmap(420, 48); using SKCanvas c = new SKCanvas(b); using SKPaint p = new SKPaint { Color = SKColors.White };
                    foreach (string coreano in new[] { "방탄소년단 - 봄날", "Coraz\u00F3n \u2764\uFE0F \u1107\u1169\u11B7" })
                    {
                    void Una() { TextoGdiPlus.Escribe(c, coreano, chica, AjusteLetra.SuaveAjustada, p, new RectangleF(0, 0, 420, 40), null); }
                    for (int i = 0; i < 20; i++) Una();
                    long m = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) Una();
                    long por = (GC.GetAllocatedBytesForCurrentThread() - m) / 1000;
                    void Otra() { TextoGdiPlus.Escribe(c, "La Puerta Negra - a", chica, AjusteLetra.SuaveAjustada, p, new RectangleF(0, 0, 420, 40), null); }
                    for (int i = 0; i < 20; i++) Otra();
                    m = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) Otra();
                    long normal = (GC.GetAllocatedBytesForCurrentThread() - m) / 1000;
                    Si("un renglon en coreano " + (coreano[0] == 'C' ? "en pedazos y con emoji " : "") + "ya visto: " + por + " bytes por pintada (uno en espanol: " + normal + ")", por <= normal + 64);
                    }
                }
                // cuatro hilos a la vez (la pantalla y los que hacen portadas), desde el principio: ninguno lanza y todos pintan lo mismo
                {
                    string[] textos = casos.Select(k => k.s).ToArray(); byte[][] deben = textos.Select(t => { using SKBitmap b = Pinta(t, false, chica); return b.Bytes; }).ToArray();
                    byte[][] debenGdi = textos.Select(t => { using SKBitmap b = Pinta(t, true, chica); return b.Bytes; }).ToArray();
                    int raros = 0; string lanzo = null; Pon(true);
                    System.Threading.Thread[] hilos = Enumerable.Range(0, 4).Select(h => new System.Threading.Thread(() =>
                    {
                        try
                        {
                            for (int i = 0; i < 300; i++)
                            {
                                int k = (i + h * 3) % textos.Length; bool gdi = (i + h) % 2 == 0;
                                using Letra suya = Letra.EnPuntos("Trebuchet MS", 11f);
                                using SKBitmap b = Pinta(textos[k], gdi, i % 3 == 0 ? suya : chica);
                                if (!b.Bytes.AsSpan().SequenceEqual(gdi ? debenGdi[k] : deben[k])) System.Threading.Interlocked.Increment(ref raros);
                            }
                        }
                        catch (Exception e) { lanzo = e.ToString(); }
                    })).ToArray();
                    foreach (var h in hilos) h.Start(); foreach (var h in hilos) h.Join();
                    Si("cuatro hilos a la vez pintan lo mismo (" + raros + " distintos" + (lanzo == null ? "" : "; lanzo " + lanzo) + ")", raros == 0 && lanzo == null);
                }
                // lo que tarda la primera vez (abrir las letras y dibujar)
                Pon(true);
                { Stopwatch w = Stopwatch.StartNew(); Pinta("한글 カナ \U0001F525", false, chica).Dispose(); Console.WriteLine("      la primera vez (abre las letras): " + w.Elapsed.TotalMilliseconds.ToString("0.0") + " ms"); }
                // una letra sin cirilico ni griego (la nueva, Figtree): salen de DejaVu
                using (SKData d = SKData.Create(typeof(LetraNueva).Assembly.GetManifestResourceStream("figtree-600.ttf")))
                using (SKTypeface t = SKTypeface.FromData(d))
                using (SKFont sk = new SKFont(t, 20))
                {
                    ushort g; SKFont u = LetraRepuesto.De(sk, 'Ж', out g);
                    Si("una letra sin cirilico lo toma de DejaVu", u != null && u != sk && g != 0);
                    u = LetraRepuesto.De(sk, 0x0628, out g);
                    Si("el arabe se deja como esta", u == sk && g == 0);
                    using SKFont n8 = new SKFont(t, 20) { Embolden = true }; u = LetraRepuesto.De(n8, 0x1D543, out g);
                    Si("lo que la DejaVu negrita no trae sale de la normal", u != null && g != 0);
                }
                if (args.Length > 0)
                {
                    Directory.CreateDirectory(args[0]);
                    foreach (bool va in new[] { false, true })
                    {
                        Pon(va);
                        using SKBitmap h = new SKBitmap(1000, 48 * casos.Length);
                        using (SKCanvas c = new SKCanvas(h))
                        {
                            c.Clear(SKColors.Black);
                            for (int i = 0; i < casos.Length; i++)
                            {
                                using SKBitmap a = Pinta(casos[i].s, false, gorda, 500); using SKBitmap b = Pinta(casos[i].s, true, chica, 500);
                                c.DrawBitmap(a, 0, 48 * i); c.DrawBitmap(b, 500, 48 * i);
                            }
                        }
                        using SKData png = h.Encode(SKEncodedImageFormat.Png, 90);
                        using FileStream fs = File.Create(Path.Combine(args[0], "hoja-" + (va ? "despues" : "antes") + ".png"));
                        png.SaveTo(fs);
                    }
                }
            }
            finally { LetraRepuesto.Pregunta = antes; LetraRepuesto.Olvida(); }
            Console.WriteLine("prueba-letra-repuesto: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static bool Lanza(Action a) { try { a(); return false; } catch (Exception e) { Console.WriteLine("      " + e.Message); return true; } }
    }
}
