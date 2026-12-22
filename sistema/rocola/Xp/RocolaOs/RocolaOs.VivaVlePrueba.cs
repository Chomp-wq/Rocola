// `rocola-xp --prueba-viva-vle` (la 59, viva_letra): apagada no se usa; puesta, ningun texto sale mas ancho ni mas alto que con la letra de XP;
// lo que Figtree no tiene sale con la de antes; repetir un texto no pide memoria; y lo que cuesta escribir por primera vez.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsVivaVlePrueba
    {
        private static int malas;
        private static void Si(string que, bool bien) { if (!bien) malas++; Console.WriteLine((bien ? "BIEN " : "MAL  ") + que); }

        internal static int Corre(string[] args)
        {
            Func<bool> antes = LetraNueva.Pregunta;
            string[] textos = { "Los Tigres del Norte", "El Corrido del Caballo Blanco que Cruzó Tres Estados sin Detenerse", "¿Qué quieres hacer? ¡Elige!", "ÑANDÚ & CÍA. LO MÁS PEDIDO", "Créditos 8", "0:23 / 0:25", "WWWWWWWW MMMM", "illi ,.;:", "J", "BUSCAR" };
            string[] familias = { "Trebuchet MS", Letras.SinRemates, "Tahoma" };
            float[] tamanos = { 9f, 14f, 21f, 34f };
            try
            {
                using (SKBitmap b = Mapas.Nuevo(16, 16))
                {
                    LetraNueva.Pregunta = () => false; LetraNueva.Olvida();
                    bool igual = true;
                    foreach (string s in textos)
                        using (Letra f = Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), 21f, true))
                        {
                            float baja; SKFont vieja = f.Skia(AjusteLetra.Suave);
                            igual &= ReferenceEquals(LetraNueva.Skia(f, AjusteLetra.Suave, vieja, s, out baja), vieja) && baja == 0f;
                            igual &= ReferenceEquals(LetraGdi.De(f).Para(f, s), LetraGdi.De(f));
                        }
                    Si("apagada: cada texto con la letra de XP (GDI y GDI+)", igual);

                    LetraNueva.Pregunta = () => true; LetraNueva.Olvida();
                    int casos = 0, anchas = 0, altas = 0, nuevas = 0;
                    foreach (string fam in familias)
                        foreach (float px in tamanos)
                            foreach (bool negra in new[] { false, true })
                                foreach (string s in textos)
                                    using (Letra f = Letra.EnPixeles(Letras.Resuelve(fam), px, negra))
                                    {
                                        float baja; SKFont vieja = f.Skia(AjusteLetra.SuaveAjustada);
                                        SKFont n = LetraNueva.Skia(f, AjusteLetra.SuaveAjustada, vieja, s, out baja);
                                        if (!ReferenceEquals(n, vieja)) nuevas++;
                                        casos++;
                                        if (n.MeasureText(s) > vieja.MeasureText(s) + LetraNueva.Holgura(s, px) + 0.01f) anchas++;
                                        LetraGdi g = LetraGdi.De(f), m = g.Para(f, s);
                                        if (m.Extension(s, 0, s.Length) > g.Extension(s, 0, s.Length) + (int)LetraNueva.Holgura(s, g.Ppem)) anchas++;
                                        if (m.Alto != g.Alto || m.Asc != g.Asc) altas++;
                                    }
                    Si(casos + " textos (familias, tamaños, negrita): " + nuevas + " con Figtree, " + anchas + " más anchos que antes", anchas == 0 && nuevas == casos);
                    Si("el alto y el ascenso del renglón son los de XP (" + altas + " distintos)", altas == 0);

                    bool otras = true;
                    foreach (string s in new[] { "Кино", "Άλφα", "夜に駆ける", "∞", "♫", "Casa ★", "uno 🎵" })
                        using (Letra f = Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), 21f, true))
                        {
                            float baja; SKFont vieja = f.Skia(AjusteLetra.Suave);
                            otras &= ReferenceEquals(LetraNueva.Skia(f, AjusteLetra.Suave, vieja, s, out baja), vieja) && ReferenceEquals(LetraGdi.De(f).Para(f, s), LetraGdi.De(f));
                        }
                    Si("lo que Figtree no tiene (ruso, griego, japonés, ∞, ♫, ★, emoji) sale entero con la letra de antes", otras);

                    using (Letra f = Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), 21f, true))
                    {
                        SKFont vieja = f.Skia(AjusteLetra.Suave); float baja;
                        LetraGdi g = LetraGdi.De(f);
                        foreach (string s in textos) { LetraNueva.Skia(f, AjusteLetra.Suave, vieja, s, out baja); g.Para(f, s); }
                        long m0 = GC.GetAllocatedBytesForCurrentThread();
                        for (int i = 0; i < 2000; i++) { string s = textos[i % textos.Length]; LetraNueva.Skia(f, AjusteLetra.Suave, vieja, s, out baja); g.Para(f, s); }
                        long m = GC.GetAllocatedBytesForCurrentThread() - m0;
                        Si("2000 textos repetidos: " + m + " bytes de memoria nueva", m == 0);
                    }

                    // lo que cuesta escribir textos nuevos (cada uno distinto), con la de antes y con la nueva
                    double[] ms = new double[2];
                    for (int vuelta = 0; vuelta < 3; vuelta++)
                        for (int con = 0; con < 2; con++)
                        {
                            bool va = con == 1;
                            LetraNueva.Pregunta = () => va; LetraNueva.Olvida();
                            using (Letra f = Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), 21f, true))
                            using (SKBitmap lienzo = Mapas.Nuevo(700, 40))
                            using (SKCanvas c = new SKCanvas(lienzo))
                            using (SKPaint p = new SKPaint { Color = SKColors.White })
                            {
                                Stopwatch r = Stopwatch.StartNew();
                                for (int i = 0; i < 1500; i++) TextoGdiPlus.Escribe(c, "Canción número " + vuelta + "." + i + " de la banda", f, AjusteLetra.Suave, p, new RectangleF(0, 0, 700, 40), FormatoTexto.SinFormato);
                                double t = r.Elapsed.TotalMilliseconds / 1500;
                                if (vuelta > 0) ms[con] += t / 2;
                            }
                        }
                    Console.WriteLine("escribir un texto nuevo de 35 letras: con la letra de antes " + ms[0].ToString("0.000") + " ms, con Figtree " + ms[1].ToString("0.000") + " ms");
                }
            }
            finally { LetraNueva.Pregunta = antes; LetraNueva.Olvida(); }
            Console.WriteLine(malas == 0 ? "TODO BIEN" : malas + " MAL");
            return malas == 0 ? 0 : 1;
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-viva-vle", Corre); }
    }
}
