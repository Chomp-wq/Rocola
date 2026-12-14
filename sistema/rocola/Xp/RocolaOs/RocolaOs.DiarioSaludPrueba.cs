// `rocola-xp --prueba-diario-salud` (la 55, B3, 14-12-2026; RocolaOs.TelefonoIdeas.cs, RocolaOsDiarioNoche): el resumen diario de salud en el diario
// de la noche. Que lea las noches de antes de la 55 (sin salud: «no se supo») y las guarde con los campos nuevos sin perder nada; que lo que el
// programa de antes lee del renglon siga en su lugar; la mayor pausa y la memoria maxima de la noche; lo ultimo que se supo de lo que falta por medir;
// las estimadas sumadas, su promedio y la mas baja; que la salud de un rato sin noche no cree una noche vacia y entre a la noche cuando esta se crea
// (y que la de otro dia no se cuele); el cambio de noche a las 8 de la manana; que un campo roto no tumbe la noche; que el JSON del telefono la diga
// solo cuando se supo algo; que la pausa de cada limpieza de .NET cuente una sola vez; y el latido de verdad (Salud) con la foto de la memoria y una
// cancion estimada anotada por la salud de la salida, sin contarla dos veces. Usa una carpeta temporal propia (no necesita ROCOLA_OS ni datos) y la
// borra.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsDiarioSaludPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-diario-salud", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static readonly string Horas = "0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,3,7,0";

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-diario-salud-" + Guid.NewGuid().ToString("N"));
            string spAntes = RocolaOsSpotifyDiario.RutaPrueba;
            try
            {
                Directory.CreateDirectory(dir);
                RocolaOsSpotifyDiario.RutaPrueba = Path.Combine(dir, "sin-diario-de-spotify.txt");   // (el JSON lo mira: aqui no hay)
                RocolaOsDiarioNoche.ReiniciaParaPrueba(dir);
                Pausas();
                Noches(dir);
                Latido();
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { RocolaOsDiarioNoche.ReiniciaParaPrueba(null); RocolaOsSpotifyDiario.RutaPrueba = spAntes; try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static DateTime T(int dia, int hora, int min) { return new DateTime(2026, 12, dia, hora, min, 0); }
        private static RocolaOsDiarioNoche.Noche Busca(string dia) { return RocolaOsDiarioNoche.Noches().Find(n => n.Dia == dia); }
        private static string Ver(RocolaOsDiarioNoche.Noche n)
        {
            return n == null ? "(no esta)" : "pausa " + n.PausaMs + ", memoria " + n.MemoriaMb + ", faltan " + n.Faltan + ", estimadas " + n.Estimadas + " (suma " + n.EstimadasSumaDec + ", peor " + n.EstimadasPeorDec + ")";
        }
        private static bool Salud(RocolaOsDiarioNoche.Noche n, int pausa, int memoria, int faltan, int estimadas, long suma, int peor)
        {
            return n != null && n.PausaMs == pausa && n.MemoriaMb == memoria && n.Faltan == faltan && n.Estimadas == estimadas && n.EstimadasSumaDec == suma && n.EstimadasPeorDec == peor;
        }

        // ---------------------------------------------------------------- la pausa de cada limpieza cuenta una sola vez
        private static void Pausas()
        {
            Console.WriteLine("== la pausa de la limpieza de memoria (RocolaOsMemoria)");
            RocolaOsMemoria.TomaPausaNocheTicks();
            GC.Collect();
            RocolaOsMemoria.Toma(false);
            long p1 = RocolaOsMemoria.TomaPausaNocheTicks();
            Si("despues de una limpieza, la foto la ve (" + p1 + " ticks)", p1 >= 0);
            Si("tomada, ya no esta (-1)", RocolaOsMemoria.TomaPausaNocheTicks() == -1);
            int c0 = GC.CollectionCount(0);
            RocolaOsMemoria.Toma(false);
            long p3 = RocolaOsMemoria.TomaPausaNocheTicks();
            bool sinNueva = GC.CollectionCount(0) == c0;
            Si("otra foto sin limpieza nueva no la cuenta otra vez" + (sinNueva ? "" : " (hubo una limpieza de por medio: no se puede ver aqui)"), !sinNueva || p3 == -1);
            GC.Collect();
            RocolaOsMemoria.Toma(false);
            Si("una limpieza nueva si", RocolaOsMemoria.TomaPausaNocheTicks() >= 0);
        }

        // ---------------------------------------------------------------- el diario: las noches de antes, la salud, el cambio de noche, guardar y leer
        private static void Noches(string dir)
        {
            Console.WriteLine("== el diario de la noche con la salud");
            string ruta = Path.Combine(dir, RocolaOsDiarioNoche.Archivo);
            File.WriteAllText(ruta, "# el diario de la noche (de la 54)\n"
                + "N|2026-12-07|1|1|0|0|" + Horas + "|x|300|y|2|-10|-8\n"          // de la 55 con campos rotos
                + "N|2026-12-08|4|2|0|0|" + Horas + "|5|200|100|0|-70|-9\n"        // sin estimadas: la suma y la peor no valen
                + "N|2026-12-09|10|8|1|2|" + Horas + "\n", new UTF8Encoding(false)); // de antes de la 55
            RocolaOsDiarioNoche.ReiniciaParaPrueba(dir);
            List<RocolaOsDiarioNoche.Noche> l = RocolaOsDiarioNoche.Noches();
            Si("lee las tres noches", l.Count == 3);
            RocolaOsDiarioNoche.Noche n9 = Busca("2026-12-09");
            Si("la de antes de la 55 queda con lo suyo y la salud en «no se supo» (" + Ver(n9) + ")",
                n9 != null && n9.Sonaron == 10 && n9.Monedas == 8 && n9.Devueltas == 1 && n9.Cortes == 2 && n9.Horas[22] == 7 && Salud(n9, -1, -1, -1, 0, 0, 0));
            Si("un campo roto queda en «no se supo» y los demas se leen (" + Ver(Busca("2026-12-07")) + ")", Salud(Busca("2026-12-07"), -1, 300, -1, 2, -10, -8));
            Si("sin estimadas, la suma y la mas baja quedan en cero (" + Ver(Busca("2026-12-08")) + ")", Salud(Busca("2026-12-08"), 5, 200, 100, 0, 0, 0));

            // un rato sin noche: la salud espera aparte
            RocolaOsDiarioNoche.ApuntaSalud(T(10, 21, 0), 7, 300, 5000, new List<double> { -2.0, -4.5, double.NaN });
            Si("la salud sola no crea una noche vacia", RocolaOsDiarioNoche.Noches().Count == 3 && Busca("2026-12-10") == null);
            RocolaOsDiarioNoche.Noche p = RocolaOsDiarioNoche.Pendiente();
            Si("espera aparte, con su dia (" + Ver(p) + "; el NaN no cuenta)", p != null && p.Dia == "2026-12-10" && Salud(p, 7, 300, 5000, 2, -65, -45));
            RocolaOsDiarioNoche.Sono(T(10, 21, 1));
            RocolaOsDiarioNoche.Noche n10 = Busca("2026-12-10");
            Si("al sonar la primera, la noche se crea con la salud que esperaba (" + Ver(n10) + ")", n10 != null && n10.Sonaron == 1 && Salud(n10, 7, 300, 5000, 2, -65, -45) && RocolaOsDiarioNoche.Pendiente() == null);

            // la mayor pausa y memoria; lo ultimo de lo que falta; las estimadas sumadas
            RocolaOsDiarioNoche.ApuntaSalud(T(10, 21, 2), 3, 250, -1, null);
            Si("una pausa y una memoria menores no bajan nada, y «no se supo» no borra lo que falta (" + Ver(Busca("2026-12-10")) + ")", Salud(Busca("2026-12-10"), 7, 300, 5000, 2, -65, -45));
            RocolaOsDiarioNoche.ApuntaSalud(T(10, 23, 30), 12, 420, 4980, new List<double> { 1.0, -0.05 });
            Si("las mayores suben, lo que falta es lo ultimo y las estimadas se suman (-0,05 dB redondea a -0,1) (" + Ver(Busca("2026-12-10")) + ")", Salud(Busca("2026-12-10"), 12, 420, 4980, 4, -56, -45));

            // el cambio de noche a las 8 de la manana
            RocolaOsDiarioNoche.ApuntaSalud(T(11, 7, 59), 15, -1, -1, null);
            Si("a las 7:59 sigue siendo la noche anterior", Busca("2026-12-10") != null && Busca("2026-12-10").PausaMs == 15 && RocolaOsDiarioNoche.Pendiente() == null);
            RocolaOsDiarioNoche.ApuntaSalud(T(11, 8, 0), 2, 200, 4900, null);
            p = RocolaOsDiarioNoche.Pendiente();
            Si("a las 8:00 ya es otra noche (espera aparte: aun no suena nada)", p != null && p.Dia == "2026-12-11" && Busca("2026-12-10").PausaMs == 15 && RocolaOsDiarioNoche.Noches().Count == 4);
            RocolaOsDiarioNoche.ApuntaSalud(T(12, 20, 0), 4, 180, 4800, new List<double> { -3.0 });
            RocolaOsDiarioNoche.Sono(T(12, 20, 30));
            RocolaOsDiarioNoche.Noche n12 = Busca("2026-12-12");
            Si("la salud de una noche en que no sono nada no se cuela en la siguiente (" + Ver(n12) + ")", Busca("2026-12-11") == null && Salud(n12, 4, 180, 4800, 1, -30, -30));

            // guardar y volver a leer
            RocolaOsDiarioNoche.Guarda(true);
            string[] ls = File.ReadAllLines(ruta);
            string r9 = Array.Find(ls, x => x.StartsWith("N|2026-12-09|", StringComparison.Ordinal)), r10 = Array.Find(ls, x => x.StartsWith("N|2026-12-10|", StringComparison.Ordinal));
            Si("el archivo trae la explicacion de los campos nuevos", ls.Length > 0 && ls[0].StartsWith("#", StringComparison.Ordinal) && ls[0].Contains("memoria maxima"));
            Si("la noche de antes se guarda con la salud en «no se supo» (" + r9 + ")", r9 != null && r9.EndsWith("|" + Horas + "|-1|-1|-1|0|0|0", StringComparison.Ordinal));
            Si("la noche nueva se guarda con su salud (" + r10 + ")", r10 != null && r10.EndsWith("|15|420|4980|4|-56|-45", StringComparison.Ordinal));
            string[] c = r10 == null ? new string[0] : r10.Split('|');
            int x0;
            Si("lo que lee el programa de antes sigue en su lugar (7 campos o mas, las 24 horas en el septimo)", c.Length == 13 && c[0] == "N" && int.TryParse(c[2], NumberStyles.None, CultureInfo.InvariantCulture, out x0) && x0 == 1
                && c[6].Split(',').Length == 24);
            List<RocolaOsDiarioNoche.Noche> antes = RocolaOsDiarioNoche.Noches();
            RocolaOsDiarioNoche.ReiniciaParaPrueba(dir);
            List<RocolaOsDiarioNoche.Noche> despues = RocolaOsDiarioNoche.Noches();
            bool iguales = antes.Count == despues.Count;
            for (int i = 0; iguales && i < antes.Count; i++)
            {
                RocolaOsDiarioNoche.Noche x = antes[i], y = despues[i];
                iguales = x.Dia == y.Dia && x.Sonaron == y.Sonaron && x.Monedas == y.Monedas && x.Devueltas == y.Devueltas && x.Cortes == y.Cortes && string.Join(",", x.Horas) == string.Join(",", y.Horas)
                    && Salud(y, x.PausaMs, x.MemoriaMb, x.Faltan, x.Estimadas, x.EstimadasSumaDec, x.EstimadasPeorDec);
            }
            Si("al volver a leer, todo queda igual (" + despues.Count + " noches)", iguales && despues.Count == 5);

            // el JSON del telefono
            StringBuilder s = new StringBuilder();
            RocolaOsDiarioNoche.Json(s);
            string j = s.ToString();
            Console.WriteLine("      " + j.Substring(0, Math.Min(j.Length, 400)) + (j.Length > 400 ? "..." : ""));
            Si("el JSON dice la salud de la noche (promedio -1,4 dB, la mas baja -4,5)",
                j.Contains("{\"dia\":\"2026-12-10\"") && j.Contains("\"salud\":{\"pausa_ms\":15,\"memoria_mb\":420,\"faltan\":4980,\"estimadas\":4,\"estimadas_db\":-1.4,\"estimadas_peor_db\":-4.5}"));
            int i9 = j.IndexOf("{\"dia\":\"2026-12-09\"", StringComparison.Ordinal), i8 = j.IndexOf("{\"dia\":\"2026-12-08\"", StringComparison.Ordinal);
            Si("y nada de salud en la noche en que no se supo nada", i9 >= 0 && i8 > i9 && j.Substring(i9, i8 - i9).IndexOf("salud", StringComparison.Ordinal) < 0);
            Si("sin estimadas, sin promedio ni la mas baja", j.Contains("\"salud\":{\"pausa_ms\":5,\"memoria_mb\":200,\"faltan\":100,\"estimadas\":0}"));
            int abre = 0, cierra = 0; foreach (char ch in j) { if (ch == '{' || ch == '[') abre++; else if (ch == '}' || ch == ']') cierra++; }
            Si("el JSON cierra todo lo que abre", abre == cierra && abre > 0);
        }

        // ---------------------------------------------------------------- el latido de verdad: la foto de la memoria y una cancion estimada
        private static void Latido()
        {
            Console.WriteLine("== el latido (RocolaOsDiarioNoche.Salud)");
            RocolaOsDiarioNoche.Sono(T(13, 22, 0));
            Si("la noche nueva empieza sin salud", Salud(Busca("2026-12-13"), -1, -1, -1, 0, 0, 0));
            GC.Collect();
            RocolaOsMemoria.RenglonesParaPrueba();   // (deja la foto como la deja su hilo cada 15 s)
            RocolaOsMemoria.Foto f = RocolaOsMemoria.Ultima;
            int mb = f == null || f.RssKb <= 0 ? -1 : (int)((f.RssKb + 512) / 1024);
            SalidaNueva.AnotaSalidaDeCancion(new SalidaNueva.SalidaDeCancion { Nombre = "estimada.mp3", Lufs = -12.5, T = -10, Tipo = 'e' });
            SalidaNueva.AnotaSalidaDeCancion(new SalidaNueva.SalidaDeCancion { Nombre = "medida.mp3", Lufs = -10.2, T = -10, Tipo = 'c' });
            RocolaOsDiarioNoche.Salud(T(13, 22, 5));
            RocolaOsDiarioNoche.Noche n = Busca("2026-12-13");
            Si("la memoria de la foto (" + mb + " MB) y una pausa vista (" + Ver(n) + ")", n != null && mb > 0 && n.MemoriaMb == mb && n.PausaMs >= 0);
            Si("lo que falta por medir: aqui no hay repaso, «no se supo»", n != null && n.Faltan == -1);
            Si("solo la estimada cuenta, con lo que salio respecto al objetivo (-2,5 dB)", n != null && n.Estimadas == 1 && n.EstimadasSumaDec == -25 && n.EstimadasPeorDec == -25);
            RocolaOsDiarioNoche.Salud(T(13, 22, 6));
            Si("al segundo siguiente no se cuenta otra vez", Busca("2026-12-13") != null && Busca("2026-12-13").Estimadas == 1);
        }
    }
}
