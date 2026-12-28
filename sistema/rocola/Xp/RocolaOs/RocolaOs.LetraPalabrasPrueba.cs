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

        // (la 59, letra_a_tiempo) las cuentas puras: tramos de Spotify, suavizado, verso con hueco, palabras sanas, cambiar de letra y la mejor de la lista
        // (orden aparte: se registra DESPUES de las claves de la letra, RocolaOs.LetraSuena.cs)
        internal static int RocolaOsLetraATiempoPrueba(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (d, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + d); if (ok) bien++; else mal++; };
            Func<double, double, bool> cerca = (x0, y0) => Math.Abs(x0 - y0) < 0.001;
            // tramos: 1,3 s de espera, sonido hasta 11,3 (cancion 0..10), hueco de 2 s, sigue (cancion 10..)
            RocolaOsLetraTramos t = new RocolaOsLetraTramos();
            si("Tramos: sin sonido aun, donde va a empezar", cerca(t.Donde(0.7, 0), 0) && cerca(t.Donde(0.7, 30), 30));
            for (int i = 0; i < 100; i++) t.Nota(1.3 + i * 0.1, 1.4 + i * 0.1, -1.3);
            for (int i = 0; i < 50; i++) t.Nota(13.3 + i * 0.1, 13.4 + i * 0.1, -3.3);
            si("Tramos: la espera del principio no es cancion (se oye 5 de lo entregado = 3,7 de la cancion; antes del sonido, 0)", cerca(t.Donde(5, 0), 3.7) && cerca(t.Donde(1.0, 0), 0));
            si("Tramos: en el hueco la letra se queda quieta y despues sigue sin el", cerca(t.Donde(12, 0), 10) && cerca(t.Donde(13.2, 0), 10) && cerca(t.Donde(15, 0), 11.7));
            // seek a 100 s: el anillo se vacia y el tramo nuevo lleva otra suma
            t.Nota(20, 20.1, 80);
            si("Tramos: tras adelantar, la cancion nueva; antes de oirse el salto, la de antes", cerca(t.Donde(20.05, 0), 100.05) && cerca(t.Donde(15, 0), 11.7));
            for (int i = 0; i < 100; i++) t.Nota(21 + i, 21.5 + i, -i);
            si("Tramos: con mas huecos de los que caben, no se sale (no negativo)", t.Donde(0, 0) >= 0 && cerca(t.Donde(120.2, 0), 21.2));

            // suavizado a 60 cuadros, midiendo cada 4 (66 ms)
            Func<bool, double> atraso = aTiempo =>
            {
                double pos = 0, real = 0, peor = 0; bool tiene = false;
                for (int i = 0; i < 600; i++)
                {
                    real = i / 60.0; bool mide = i % 4 == 0;
                    pos = RocolaOsLetraPalabras.Suaviza(pos, tiene, real, mide, i == 0 ? 0 : 1 / 60.0, aTiempo); tiene = true;
                    if (i > 300) peor = Math.Max(peor, real - pos);
                }
                return peor;
            };
            si("Suavizado: con letra_a_tiempo no va atras (antes, 50 ms)", atraso(true) < 0.001 && atraso(false) > 0.045);

            // verso con un solo detras
            double[] ti = { 0, 2, 4, 6, 8, 10, 12, 40 };
            string[] ve = new string[8]; for (int i = 0; i < 8; i++) ve[i] = "mi casa bonita";
            RocolaOsLetra so = new RocolaOsLetra("x", "LRCLIB", true, ti, ve);
            string[] pal; double[] a1, b1;
            RocolaOsLetraPalabras.TiemposDe(so, 6, 60, out pal, out a1, out b1);
            si("Verso con 28 s de solo detras: no se estira (acaba antes de 2,6 s; los demas duran 2)", b1[b1.Length - 1] - 12 < 2.6 && b1[b1.Length - 1] - 12 > 1.5);
            RocolaOsLetra pocos = new RocolaOsLetra("x", "LRCLIB", true, new double[] { 0, 30 }, new string[] { "mi casa bonita", "fin" });
            RocolaOsLetraPalabras.TiemposDe(pocos, 0, 60, out pal, out a1, out b1);
            si("Con pocos versos no hay ritmo: como antes", cerca(b1[b1.Length - 1], RocolaOsLetraPalabras.FinVerso(pocos, 0, 60)));

            // palabras sanas
            Func<double, double[], RocolaOsLetra> conPal = (corre, dur) =>
            {
                int n = 6; double[] tv = new double[n]; string[] vv = new string[n]; RocolaOsLetraPal[] pp = new RocolaOsLetraPal[n];
                for (int v = 0; v < n; v++)
                {
                    tv[v] = 10 + v * 5 + corre; vv[v] = "verso numero " + v + " largo";
                    double[] ini = new double[dur.Length], fin = new double[dur.Length]; double x = tv[v];
                    for (int i = 0; i < dur.Length; i++) { ini[i] = x; x += dur[i] * (1 + 0.07 * ((v + i) % 3)); fin[i] = x; }
                    pp[v] = new RocolaOsLetraPal(ini, fin);
                }
                return new RocolaOsLetra("x", "LRCLIB", true, tv, vv) { Palabras = pp };
            };
            RocolaOsLetra lrc = conPal(0, new double[] { 0.4, 0.7, 0.2, 0.9 });
            si("Palabras sanas: las normales", RocolaOsLetraPalabras.Sanas(lrc, lrc));
            si("Palabras sanas: no las de menos de 60 ms", !RocolaOsLetraPalabras.Sanas(conPal(0, new double[] { 0.4, 0.02, 0.2, 0.9 }), lrc));
            si("Palabras sanas: no las de mas de 3 s", !RocolaOsLetraPalabras.Sanas(conPal(0, new double[] { 0.4, 0.7, 3.5, 0.9 }), lrc));
            si("Palabras sanas: no las corridas 0,5 s de sus versos; 0,2 s si", !RocolaOsLetraPalabras.Sanas(conPal(0.5, new double[] { 0.4, 0.7, 0.2, 0.9 }), lrc)
               && RocolaOsLetraPalabras.Sanas(conPal(0.2, new double[] { 0.4, 0.7, 0.2, 0.9 }), lrc));
            RocolaOsLetra cuenta = conPal(0, new double[] { 0.5, 0.5, 0.5, 0.5 });
            foreach (RocolaOsLetraPal p in cuenta.Palabras) for (int i = 0; i < 4; i++) { p.Ini[i] = i * 0.5; p.Fin[i] = i * 0.5 + 0.5; }
            si("Palabras sanas: no las que salen de una cuenta (todas iguales)", !RocolaOsLetraPalabras.Sanas(cuenta, null));

            // cambiar de letra sin que brinque
            si("Cambiar: solo antes del primer verso de las dos (o si no habia)", RocolaOsLetraSuena.SePuedeCambiar(null, lrc, 50) && RocolaOsLetraSuena.SePuedeCambiar(lrc, lrc, 3)
               && !RocolaOsLetraSuena.SePuedeCambiar(lrc, lrc, 9) && !RocolaOsLetraSuena.SePuedeCambiar(lrc, lrc, 30));

            // la mejor de la lista
            RocolaOsLetraSuena.Pedido pd = new RocolaOsLetraSuena.Pedido { Ruta = "x", Titulo = "Cancion Uno", Artista = "Grupo Dos", Disco = "Disco", Duracion = 100 };
            Func<string, string, double, string, string> reg = (tit, art, d, verso) => "{\"trackName\":\"" + tit + "\",\"artistName\":\"" + art + "\",\"duration\":" + d.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"syncedLyrics\":\"[00:10.00] " + verso + "\"}";
            Func<string, string> mejor = lista => { RocolaOsLetra m = RocolaOsLetraSuena.LaMejor(pd, "[" + lista + "]", "Cancion Uno", "Grupo Dos", null); return m == null ? "" : m.Versos[0]; };
            si("La mejor: la duracion mas cercana (2 s como mucho), no la de otra", mejor(reg("Cancion Uno", "Grupo Dos", 101.5, "lejos") + "," + reg("Cancion Uno", "Grupo Dos", 100.4, "cerca")) == "cerca"
               && mejor(reg("Cancion Uno", "Grupo Dos", 103, "lejos")) == "" && mejor(reg("Otra", "Grupo Dos", 100, "otra")) == "" && mejor(reg("Cancion Uno", "Nadie", 100, "otro")) == "");
            si("La mejor: en vivo, remix, acustico y karaoke tienen que coincidir", mejor(reg("Cancion Uno (En Vivo)", "Grupo Dos", 100, "vivo")) == ""
               && mejor(reg("Cancion Uno - Remix", "Grupo Dos", 100, "mezcla")) == "" && mejor(reg("Cancion Uno (Karaoke)", "Grupo Dos", 100, "pista")) == "");
            Console.WriteLine("letra a tiempo: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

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

            // 4b. (la 65, letra_dia) DE DIA: lo cantado se distingue de lo que falta, sobre los cielos de dia; de noche, las mismas cuentas de antes
            {
                float k0 = RocolaOsLetraDia.K;
                RocolaOsLetraDia.Paso(0, false, true, 0f); bool noche = RocolaOsLetraDia.K == 0f;
                for (int i = 0; i <= 20; i++)
                {
                    float c = i / 20f, n = 0.42f + 0.58f * c;
                    noche &= RocolaOsLetraDia.Alfa(c, n) == n && RocolaOsLetraDia.Color(c, 0xFFFFFFu) == 0xFFFFFFu && RocolaOsLetraDia.Color(c, 0xCDD2ECu) == 0xCDD2ECu;
                    noche &= RocolaOsLetraDia.Verso(1f, c) == RocolaOsCnLz.Verso(c) && RocolaOsLetraDia.Verso(-1f, c) == RocolaOsCnLz.Verso(c);
                }
                si("De noche no cambia nada: la alfa, el color y los versos, iguales que antes", noche);
                RocolaOsLetraDia.Paso(0, true, true, 0.34f); bool holg = RocolaOsLetraDia.K == 0f;
                double t0 = 0; Action<float, int> pasa = (dia, ms) => { for (int i = 0; i < ms / 16; i++) RocolaOsLetraDia.Paso(t0 += 16, true, true, dia); };
                pasa(0.36f, 700); holg &= RocolaOsLetraDia.K > 0.4f && RocolaOsLetraDia.K < 0.55f; pasa(0.30f, 1000); holg &= RocolaOsLetraDia.K == 1f; pasa(0.24f, 1600); holg &= RocolaOsLetraDia.K == 0f;
                si("Entra con 0,35 de dia, sale con 0,25 y tarda segundo y medio (sin ir y venir)", holg);
                RocolaOsLetraDia.Paso(t0 += 60000, false, true, 1f); bool saltos = RocolaOsLetraDia.K == 1f; RocolaOsLetraDia.Paso(t0 += 16, true, false, 1f);
                saltos &= RocolaOsLetraDia.K > 0.98f; pasa(1f, 1600); RocolaOsLetraDia.Paso(t0, false, false, 1f); saltos &= RocolaOsLetraDia.K == 0f;
                si("Si la letra no se ve, se pone de una vez; con la clave en 0, nunca", saltos);
                // sin palabra por palabra, el verso se dora al subir a su sitio: del color del que sigue al dorado, sin golpe
                {
                    float kk = RocolaOsLetraDia.K; RocolaOsLetraDia.K = 1f; Func<float, uint> col = dv => RocolaOsLetraDia.Color(RocolaOsLetraDia.Llega(dv), RocolaOsLetraModelo.TinteD(dv)); int salto = 0;
                    for (int i = 100; i > 0; i--) { uint tA = col(i / 100f), tB = col((i - 1) / 100f); for (int q = 0; q < 24; q += 8) salto = Math.Max(salto, Math.Abs((int)((tA >> q) & 255) - (int)((tB >> q) & 255))); }
                    si("De dia y con el verso entero: empieza con el color del que sigue, acaba dorado y nunca salta (" + salto + " de 255 por cada centesima)", col(1f) == RocolaOsLetraModelo.TinteD(1f) && col(0f) == RocolaOsLetraDia.Oro && salto <= 6);
                    RocolaOsLetraDia.K = kk;
                }
                // cuanto hay de dia sin el cielo nuevo (estilo «Anterior»): a la misma hora que el nuevo; con las estrellas todavia fuera (el sol a -9) o sin los
                // colores del dia (cielo_sol=0), es de noche. (La clave va puesta a mano: esta orden corre antes de que se registren todas)
                {
                    RocolaOsCieloFoto f0 = RocolaOsCielo.Foto; RocolaOsCieloEscena e0 = RocolaOsCielo.Escena; bool cv = RocolaOsCn.Va; RocolaOsCn.Va = false;
                    Func<bool, double, float> con = (colores, sol) =>
                    {
                        RocolaOsCieloFoto f = new RocolaOsCieloFoto { DN1 = colores, SolAlt = sol }; RocolaOsCieloDia.Pesos(sol, false, f.Pesos);
                        RocolaOsCielo.PonParaPrueba(f, e0); RocolaOsLetraDia.Paso(t0 += 16, false, true, RocolaOsLetraDia.Luz()); return RocolaOsLetraDia.K;
                    };
                    string k = con(true, -9) + " " + con(true, -3) + " " + con(true, 0) + " " + con(true, 60) + " " + con(false, 60);
                    RocolaOsCielo.PonParaPrueba(null, e0); RocolaOsLetraDia.Paso(t0 += 16, false, true, RocolaOsLetraDia.Luz()); k += " " + RocolaOsLetraDia.K;
                    RocolaOsCielo.PonParaPrueba(f0, e0); RocolaOsCn.Va = cv;
                    si("Con el cielo «Anterior»: dorado con el sol fuera, y blanco con el sol a -9 grados, sin los colores del dia o sin cielo (" + k + ")", k == "0 0 1 1 0 0");
                }
                // lo que se separan los dos colores ya pintados (la distancia entre ellos, de 0 a 441), tambien con el reflejo del vidrio encima
                RocolaOsLetraDia.Paso(0, false, true, 1f);
                Func<uint, uint, float, float, double> separa = (cielo, cant, aFalta, velo) =>
                {
                    double d2 = 0;
                    for (int q = 0; q < 24; q += 8) { double f = (cielo >> q) & 255, v0 = f + (255 - f) * aFalta, v1 = (cant >> q) & 255, d = (v1 - v0) * (1 - velo); d2 += d * d; }
                    return Math.Sqrt(d2);
                };
                double peor = 1e9, peorAntes = 1e9;
                foreach (uint cielo in new uint[] { 0x4A78B8, 0x6FA3C8, 0xE8D8A8, 0xC8B090, 0x5C6B7C, 0xBFD8E4 })
                {
                    peor = Math.Min(peor, separa(cielo, RocolaOsLetraDia.Color(1f, 0xFFFFFFu), RocolaOsLetraDia.Alfa(0f, 0.62f), 0.38f));
                    peorAntes = Math.Min(peorAntes, separa(cielo, 0xFFFFFF, 0.62f, 0.38f));
                }
                si("De dia, lo cantado y lo que falta se separan por lo menos 100 en el peor cielo (" + peor.ToString("0") + "; en la 64, " + peorAntes.ToString("0") + ")", peor >= 100 && peorAntes < 40);
                si("De dia, lo que falta y el renglon que sigue se leen (0,86 de blanco) y lo cantado va entero", Math.Abs(RocolaOsLetraDia.Alfa(0f, 0.62f) - 0.86f) < 1e-4f && RocolaOsLetraDia.Alfa(1f, 1f) == 1f
                    && Math.Abs(RocolaOsLetraDia.Verso(1f, RocolaOsLetraModelo.SigueAlfa) - RocolaOsLetraModelo.SigueAlfa) < 1e-4f);
                RocolaOsLetraDia.K = k0;
            }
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
