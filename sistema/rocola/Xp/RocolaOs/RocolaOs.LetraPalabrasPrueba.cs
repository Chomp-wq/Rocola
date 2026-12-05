// LA ORDEN `rocola-xp --prueba-letra-palabras`: las cuentas puras de la letra palabra por palabra (RocolaOs.LetraPalabras.cs), sin la rocola ni la tarjeta.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraLetraPalabrasPrueba() { RocolaOsOrdenes.Si("--prueba-letra-palabras", RocolaOsLetraPalabrasPrueba); }

        private static int RocolaOsLetraPalabrasPrueba(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (d, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + d); if (ok) bien++; else mal++; };
            Func<double, double, bool> cerca = (x0, y0) => Math.Abs(x0 - y0) < 0.001;

            // 1. el reparto por silabas
            si("Silabas: grupos de vocales (casa 2, a 1, sol 1, mariposa 4, sin vocales 1, con acentos y u con dieresis)",
               RocolaOsLetraPalabras.Silabas("casa") == 2 && RocolaOsLetraPalabras.Silabas("a") == 1 && RocolaOsLetraPalabras.Silabas("sol") == 1
               && RocolaOsLetraPalabras.Silabas("mariposa") == 4 && RocolaOsLetraPalabras.Silabas("psst") == 1 && RocolaOsLetraPalabras.Silabas("canción") == 2
               && RocolaOsLetraPalabras.Silabas("pingüino") == 3);
            string[] pal = RocolaOsLetraPalabras.Tokens("  Ay, que  bonito ");
            si("Tokens: parte por espacios sin vacios", pal.Length == 3 && pal[0] == "Ay," && pal[2] == "bonito" && RocolaOsLetraPalabras.Tokens("").Length == 0);
            double[] ra, rb;
            RocolaOsLetraPalabras.Reparto(new string[] { "uno", "mariposa" }, 10, 20, out ra, out rb);
            si("Reparto: empieza en el inicio, acaba en el fin, sin huecos y la palabra larga dura mas",
               cerca(ra[0], 10) && cerca(rb[1], 20) && cerca(rb[0], ra[1]) && (rb[1] - ra[1]) > (rb[0] - ra[0]) * 1.5);
            double[] sa, sb;
            RocolaOsLetraPalabras.Reparto(new string[] { "si" }, 5, 7, out sa, out sb);
            si("Reparto: un verso de una palabra la lleva de principio a fin", cerca(sa[0], 5) && cerca(sb[0], 7));

            // 2. los tiempos de la letra frente al estimado
            RocolaOsLetra l = new RocolaOsLetra("x", "LRCLIB", true, new double[] { 2, 8, 14 }, new string[] { "hola mundo", "adios", "fin de todo" });
            string[] p2; double[] a2, b2;
            bool real = RocolaOsLetraPalabras.TiemposDe(l, 0, 60, out p2, out a2, out b2);
            si("TiemposDe: sin tiempos de la letra se estima (el primer verso de 2 a 7,6 s: el siguiente menos el respiro)", !real && p2.Length == 2 && cerca(a2[0], 2) && cerca(b2[1], 8 - RocolaOsLetraPalabras.RespiroS));
            l.Palabras = new RocolaOsLetraPal[] { new RocolaOsLetraPal(new double[] { 2.1, 4.0 }, new double[] { 3.9, 6.5 }), null, null };
            real = RocolaOsLetraPalabras.TiemposDe(l, 0, 60, out p2, out a2, out b2);
            si("TiemposDe: con los de la letra se usan esos", real && cerca(a2[1], 4.0) && cerca(b2[1], 6.5));
            l.Palabras = new RocolaOsLetraPal[] { new RocolaOsLetraPal(new double[] { 2.1 }, new double[] { 3.9 }), null, null };
            real = RocolaOsLetraPalabras.TiemposDe(l, 0, 60, out p2, out a2, out b2);
            si("TiemposDe: si no cuadra la cuenta de palabras se estima", !real && a2.Length == 2);
            si("FinVerso: el ultimo dura 4 s", cerca(RocolaOsLetraPalabras.FinVerso(l, 2, 60), 18));
            si("FinVerso: el ultimo no pasa del final de la cancion (cancion de 16 s: acaba a 15,8 s)", cerca(RocolaOsLetraPalabras.FinVerso(l, 2, 16), 15.8));
            RocolaOsLetra vac = new RocolaOsLetra("x", "LRCLIB", true, new double[] { 0, 6, 9 }, new string[] { "uno", "", "dos" });
            si("FinVerso: un renglon vacio cierra el verso justo donde empieza", cerca(RocolaOsLetraPalabras.FinVerso(vac, 0, 60), 6));

            // 3. el llenado y la subida a media palabra
            si("Llenado: 0 antes, 1 despues y la mitad a media palabra",
               RocolaOsLetraPalabras.Llenado(4, 5, 7) == 0f && RocolaOsLetraPalabras.Llenado(8, 5, 7) == 1f && cerca(RocolaOsLetraPalabras.Llenado(6, 5, 7), 0.5));
            si("Sube: 0 antes de decirse y despues de la bajada, 1 en medio de la palabra, entre 0 y 1 al empezar",
               RocolaOsLetraPalabras.Sube(4, 5, 7) == 0f && RocolaOsLetraPalabras.Sube(7.5, 5, 7) == 0f && cerca(RocolaOsLetraPalabras.Sube(6, 5, 7), 1)
               && RocolaOsLetraPalabras.Sube(5.1, 5, 7) > 0f && RocolaOsLetraPalabras.Sube(5.1, 5, 7) < 1f);
            bool rango = true; for (double t = 4; t < 8; t += 0.01) { float s = RocolaOsLetraPalabras.Sube(t, 5, 7); if (s < 0f || s > 1f) rango = false; }
            si("Sube: siempre de 0 a 1", rango);
            si("Palabra muy corta (0,1 s): llena de golpe y sube sin pasar de 1", RocolaOsLetraPalabras.Llenado(5.05, 5, 5.1) > 0.4f && RocolaOsLetraPalabras.Sube(5.05, 5, 5.1) <= 1f);

            // 4. las marcas del LRC mejorado
            si("LimpiaMarcas: quita <mm:ss.xx> y deja un espacio entre palabras", RocolaOsLetraPalabras.LimpiaMarcas("<00:12.30>Hola <00:12.80>mundo<00:13.10>") == "Hola mundo");
            si("LimpiaMarcas: sin marcas, el mismo texto; un < que no es marca se queda", RocolaOsLetraPalabras.LimpiaMarcas("a  b") == "a  b" && RocolaOsLetraPalabras.LimpiaMarcas("x <3 y") == "x <3 y");

            // 5. el YAML de LRCLIB (forma real: lines / text / start_ms / end_ms / words)
            string y = "version: '1.0'\nlines:\n"
                     + "- text: 'Ay, que bonito'\n  start_ms: 1000\n  end_ms: 4000\n  words:\n"
                     + "  - text: 'Ay, '\n    start_ms: 1000\n"
                     + "  - text: 'que '\n    start_ms: 2000\n"
                     + "  - text: bonito\"\n    start_ms: 3000\n"
                     + "- text: 'Don''t stop'\n  start_ms: 4500\n  end_ms: 6000\n  words:\n"
                     + "  - text: 'Don''t '\n    start_ms: 4500\n"
                     + "  - text: stop\n    start_ms: 5200\n"
                     + "- text: tres tres tres\n  start_ms: 7000\n  end_ms: 9000\n  words:\n"
                     + "  - text: 'tres '\n    start_ms: 7000\n"
                     + "plain: |-\n  Ay, que bonito\n";
            RocolaOsLetra ly = RocolaOsLetraPalabras.DeLyricsfile("x", "LRCLIB", y);
            si("YAML: lee los versos con su tiempo", ly != null && ly.Versos.Length >= 3 && cerca(ly.Tiempos[0], 1.0) && ly.Versos[0] == "Ay, que bonito" && cerca(ly.Tiempos[1], 4.5));
            si("YAML: el '' de dentro es una comilla (Don't stop)", ly != null && ly.Versos[1] == "Don't stop");
            si("YAML: las palabras con su inicio y su fin (el fin de cada una es el inicio de la siguiente; el de la ultima, el del verso)",
               ly != null && ly.Palabras != null && ly.Palabras[0] != null && ly.Palabras[0].Ini.Length == 3 && cerca(ly.Palabras[0].Ini[1], 2.0)
               && cerca(ly.Palabras[0].Fin[0], 2.0) && cerca(ly.Palabras[0].Fin[2], 4.0));
            si("YAML: un verso con menos palabras que su texto no las lleva (se estimara)", ly != null && (ly.Palabras.Length < 3 || ly.Palabras[2] == null));
            si("YAML: sin lines o vacio da null", RocolaOsLetraPalabras.DeLyricsfile("x", "LRCLIB", "plain: |-\n  hola\n") == null && RocolaOsLetraPalabras.DeLyricsfile("x", "LRCLIB", "") == null);

            // 6. a /run y de vuelta
            if (ly != null)
            {
                string cuerpo = RocolaOsLetraPalabras.APalabras(ly);
                RocolaOsLetra copia = new RocolaOsLetra("x", "LRCLIB", true, ly.Tiempos, ly.Versos);
                RocolaOsLetraPalabras.DePalabras(copia, cuerpo);
                si("Persistencia: ida y vuelta de los tiempos por palabra (al milisegundo)",
                   copia.Palabras != null && copia.Palabras[0] != null && copia.Palabras[0].Ini.Length == 3 && cerca(copia.Palabras[0].Ini[2], 3.0) && cerca(copia.Palabras[0].Fin[2], 4.0));
            }
            si("Persistencia: una letra sin tiempos por palabra no escribe nada", RocolaOsLetraPalabras.APalabras(new RocolaOsLetra("x", "LRCLIB", true, new double[] { 0 }, new string[] { "a" })) == "");

            // 7. versos de una palabra y palabras largas
            RocolaOsLetra una = new RocolaOsLetra("x", "LRCLIB", true, new double[] { 0, 3 }, new string[] { "Oh", "fin" });
            string[] p3; double[] a3, b3;
            RocolaOsLetraPalabras.TiemposDe(una, 0, 30, out p3, out a3, out b3);
            si("Verso de una palabra: todo el verso es ella (de 0 a 2,6 s)", p3.Length == 1 && cerca(a3[0], 0) && cerca(b3[0], 2.6));
            string larga = "Supercalifragilisticoespialidoso";
            string[] p4; double[] a4, b4;
            RocolaOsLetra lg = new RocolaOsLetra("x", "LRCLIB", true, new double[] { 0 }, new string[] { larga + " ok" });
            RocolaOsLetraPalabras.TiemposDe(lg, 0, 30, out p4, out a4, out b4);
            si("Palabra larga: su tiempo es proporcional a sus silabas (mucho mas que 'ok') y el verso llena sus 4 s",
               p4.Length == 2 && (b4[0] - a4[0]) > (b4[1] - a4[1]) * 4 && cerca(b4[1], 4));

            // 8. la estrella detras del verso: 1 lejos, el minimo (0,5) tocando el recuadro, sin saltos
            si("Estrella: lejos (3 radios del recuadro) no se toca (1), tocandolo baja al minimo y dentro del recuadro tambien",
               RocolaOsLetraEstrella.Objetivo(300, 71) == 1f && cerca(RocolaOsLetraEstrella.Objetivo(71, 71), RocolaOsLetraEstrella.Minimo) && cerca(RocolaOsLetraEstrella.Objetivo(0, 71), RocolaOsLetraEstrella.Minimo));
            bool suave = true; float prev = 1f; for (float d = 300; d >= 0; d -= 0.5f) { float o = RocolaOsLetraEstrella.Objetivo(d, 71); if (o > prev + 1e-6f || prev - o > 0.03f) suave = false; prev = o; }
            si("Estrella: al acercarse baja sin escalon (cada 0,5 px no cambia mas de 0,03) y nunca sube", suave);
            si("Estrella: la distancia a un recuadro (dentro 0, al lado 10, en diagonal 5)", cerca(RocolaOsLetraEstrella.Distancia(5, 5, 0, 0, 10, 10), 0) && cerca(RocolaOsLetraEstrella.Distancia(20, 5, 0, 0, 10, 10), 10) && cerca(RocolaOsLetraEstrella.Distancia(13, 14, 0, 0, 10, 10), 5));
            RocolaOsLetraEstrella.Factor = 0.5f;
            uint c0 = 0xFF336699u, c1 = RocolaOsLetraEstrellaColor(c0);
            RocolaOsLetraEstrella.Factor = 1f;
            si("Estrella: g820 con factor 0,5 deja el color y baja el alfa a la mitad; con 1 devuelve el mismo valor", (c1 & 0xFFFFFFu) == 0x336699u && ((c1 >> 24) == 128u || (c1 >> 24) == 127u) && RocolaOsLetraEstrellaColor(c0) == c0);

            Console.WriteLine("letra palabras: " + bien + " bien y " + mal + " mal");
            // 5. (hallazgo E1) lo que cuesta medir las cajas de las palabras de un verso (2 renglones de 6 palabras, letra de 30 px): informativo, es el trabajo del cuadro del cambio de verso
            try
            {
                string[] verso = { "Ay que bonito es mi pueblo querido", "donde nacio mi corazon sencillo" };
                string[] qm; int[] qf; float[] qx0, qx1;
                RocolaOsLetraMedida.Cajas(verso, 30f, out qm, out qf, out qx0, out qx1);   // (la primera vez carga la letra)
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); const int N = 200;
                for (int i = 0; i < N; i++) RocolaOsLetraMedida.Cajas(verso, 30f, out qm, out qf, out qx0, out qx1);
                double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency / N;
                Console.WriteLine("     Cajas de un verso de " + qm.Length + " palabras: " + ms.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms por llamada (media de " + N + ")");
            }
            catch (Exception e) { Console.WriteLine("     (cajas sin medir: " + e.Message + ")"); }
            return mal == 0 ? 0 : 1;
        }
    }
}
