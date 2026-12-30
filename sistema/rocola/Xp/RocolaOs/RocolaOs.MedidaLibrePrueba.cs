// LA PRUEBA DE «MEDIR SOLO CON LA ROCOLA LIBRE» (29-12-2026, RocolaOs.MedidaLibre.cs), con LOS HILOS DE VERDAD del repaso y de la cola, sin pantalla:
//   ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_RUN=... ROCOLA_PANTALLA=fuera:64x64 taskset -c 0,1 rocola-xp --prueba-medida-libre CARPETA
// CARPETA: s01.mp3 ... s16.mp3, todas distintas y largas (200 s), y s08b.mp3 = copia de s08.mp3 con otro nombre (Pruebas/RocolaOs/medida-libre/prueba.sh).
// La referencia de cada una es la medida directa, de un tiron; lo medido con pausas tiene que dar el mismo renglon (menos la hora).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal static class RocolaOsMedidaLibrePrueba
        {
            private static int bien, mal;
            private static volatile bool libre;
            private static string carpeta;
            private static void Es(bool ok, string que, string dato = "") { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }

            [System.Runtime.CompilerServices.ModuleInitializer]
            internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-medida-libre", Corre); }

            private static string S(int i) { return Path.Combine(carpeta, "s" + i.ToString("00", CultureInfo.InvariantCulture) + ".mp3"); }
            private static string Sin(RocolaOsMedidaNueva m)
            {
                if (m == null) return "null";
                StringBuilder sb = new StringBuilder(); RocolaOsMedidaTabla.Renglon(sb, m);
                string[] c = sb.ToString().TrimEnd('\n').Split('\t');
                c[1] = "-"; c[2] = "-"; c[3] = "-"; c[4] = "-"; c[18] = "-";   // ruta, sello y hora
                return string.Join("\t", c);
            }
            private static string Ref(int i, char cad = 'A') { RocolaOsFicha f; return Sin(RocolaOsMideCancion(S(i), cad, 0, null, null, out f)); }
            private static RocolaOsMedidaTrabajo.Pedido Pide(string ruta, char cad = 'A') { return new RocolaOsMedidaTrabajo.Pedido { Ruta = ruta, Cadena = cad }; }
            private static void Repasa(params string[] rutas) { RocolaOsMedidaTrabajo.Repasa(rutas.Select(r => Pide(r)).ToList()); }
            private static bool Espera(Func<bool> c, int ms) { Stopwatch w = Stopwatch.StartNew(); while (!c()) { if (w.ElapsedMilliseconds > ms) return false; Thread.Sleep(2); } return true; }
            private static RocolaOsMedidaNueva Medida(string ruta, char cad = 'A') { return RocolaOsMedidaTabla.Cruda(ruta, cad); }
            private static bool Lista(string ruta, int ms = 60000, char cad = 'A') { return Espera(() => Medida(ruta, cad) != null, ms); }
            // los renglones «medida al entrar a la cola en X ms» de una cancion en la bitacora
            private static int Renglones(string nombre)
            {
                string b = RocolaOs.Datos("rocola_os_bitacora.txt");
                try { return File.Exists(b) ? File.ReadAllLines(b).Count(l => System.Text.RegularExpressions.Regex.IsMatch(l, "medida al entrar a la cola en [0-9]+ ms: " + nombre.Replace(".", "[.]") + ": ")) : 0; }
                catch (IOException) { return 0; }
            }
            private sealed class Mudo : ISalidaNuevaGenerador { public int Genera(float[] mezcla, int cuadros) { return 0; } }

            // el procesador (ms) y los despertares de los hilos que miden
            private static void Hilos(out double cpu, out long despiertos, out int cuantos)
            {
                cpu = 0; despiertos = 0; cuantos = 0;
                foreach (string d in Directory.GetDirectories("/proc/self/task"))
                {
                    try
                    {
                        if (!File.ReadAllText(d + "/comm").StartsWith("RocolaOs:medida", StringComparison.Ordinal)) continue;
                        cuantos++;
                        cpu += long.Parse(File.ReadAllText(d + "/schedstat").Split(' ')[0], CultureInfo.InvariantCulture) / 1e6;
                        foreach (string l in File.ReadAllLines(d + "/status")) if (l.StartsWith("voluntary_ctxt_switches", StringComparison.Ordinal)) despiertos += long.Parse(l.Split(':')[1].Trim(), CultureInfo.InvariantCulture);
                    }
                    catch { }
                }
            }
            private static long Rss() { foreach (string l in File.ReadAllLines("/proc/self/status")) if (l.StartsWith("VmRSS:", StringComparison.Ordinal)) return long.Parse(l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture); return 0; }

            // empieza a medir 'ruta' libre y la deja en pausa a media cancion; devuelve cuanto tardo en parar (ms)
            private static double PausaAMedias(string ruta, int antesMs = 250)
            {
                libre = true; Repasa(ruta); RocolaOsMedidaTrabajo.DespiertaFondo();
                Espera(() => RocolaOsMedidaTrabajo.Trabajando > 0, 10000);
                Thread.Sleep(antesMs);
                libre = false; Stopwatch w = Stopwatch.StartNew();
                while (RocolaOsMedidaTrabajo.EnPausa == 0 && w.ElapsedMilliseconds < 2000) Thread.SpinWait(200);
                return w.Elapsed.TotalMilliseconds;
            }

            private static int Corre(string[] a)
            {
                bien = mal = 0;
                if (a.Length != 1) { Console.Error.WriteLine("uso: rocola-xp --prueba-medida-libre CARPETA"); return 2; }
                carpeta = a[0];
                try { Todo(); }
                catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
                Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
                return mal == 0 ? 0 : 1;
            }

            private static void Todo()
            {
                RocolaOsMedidaTabla.Carga(); RocolaOsFichas.Carga();
                Stopwatch reloj = Stopwatch.StartNew();
                string[] r = new string[17];
                for (int i = 1; i <= 16; i++) r[i] = i == 12 ? Ref(i, 'A') : Ref(i);
                Console.WriteLine("== referencias: 16 medidas de un tiron en " + reloj.ElapsedMilliseconds + " ms; nucleos " + Environment.ProcessorCount + ", hilos libre " + RocolaOsMedidaTrabajo.HilosLibre);

                libre = false; RocolaOsMedidaLibre.Prueba = () => libre;
                RocolaOsMedidaTrabajo.Pedida = true; RocolaOsMedidaTrabajo.SoloCallada = true; RocolaOsMedidaTrabajo.Permitidos = 1;
                RocolaOsMedidaTrabajo.Arranca();
                Thread.Sleep(300);

                Console.WriteLine("== libre / no libre");
                Repasa(S(1)); Thread.Sleep(1500);
                Es(Medida(S(1)) == null && RocolaOsMedidaTrabajo.Trabajando == 0 && RocolaOsMedidaTrabajo.FaltanPorMedir == 1, "no libre: el repaso no toma canciones", "faltan " + RocolaOsMedidaTrabajo.FaltanPorMedir);
                libre = true;
                Es(Lista(S(1)) && Sin(Medida(S(1))) == r[1], "libre: la mide, y es la misma que de un tiron");

                Console.WriteLine("== una pausa a media cancion");
                long rss0 = Rss(), gc0 = GC.GetTotalMemory(true);
                double ms = PausaAMedias(S(2), 600);
                Es(ms < 50, "deja de estar libre a media cancion: se detiene en menos de 50 ms", ms.ToString("0.0", CultureInfo.InvariantCulture) + " ms");
                Thread.Sleep(300);
                double c0, c1; long d0, d1; int n0, n1;
                long gcP = GC.GetTotalMemory(true), rssP = Rss();
                Console.WriteLine("   memoria con la medida a medias: monton vivo +" + ((gcP - gc0) / 1024) + " KB, RSS " + (rssP - rss0) + " KB sobre antes de empezar");
                Hilos(out c0, out d0, out n0); Thread.Sleep(4000); Hilos(out c1, out d1, out n1);
                Es(c1 - c0 < 10 && d1 - d0 <= 12 && Medida(S(2)) == null, "en pausa 4 s: casi sin procesador y como mucho un despertar por segundo cada hilo", "procesador " + (c1 - c0).ToString("0.0", CultureInfo.InvariantCulture) + " ms, " + (d1 - d0) + " despertares entre " + n1 + " hilos");
                long p0 = RocolaOsMedidaTrabajo.Pausas; libre = true; Stopwatch w = Stopwatch.StartNew();
                Es(Espera(() => RocolaOsMedidaTrabajo.EnPausa == 0, 2000) && w.ElapsedMilliseconds <= 1100, "libre otra vez: sigue en un segundo o menos", w.ElapsedMilliseconds + " ms");
                Es(Lista(S(2)) && Sin(Medida(S(2))) == r[2], "acaba donde iba: igual bit a bit que de un tiron");

                Console.WriteLine("== muchas pausas");
                p0 = RocolaOsMedidaTrabajo.Pausas;
                libre = true; Repasa(S(3));
                w = Stopwatch.StartNew();
                while (Medida(S(3)) == null && w.ElapsedMilliseconds < 60000) { Thread.Sleep(70); libre = false; Thread.Sleep(50); libre = true; RocolaOsMedidaTrabajo.Avisa(); }
                Es(Medida(S(3)) != null && RocolaOsMedidaTrabajo.Pausas - p0 >= 8 && Sin(Medida(S(3))) == r[3], "con muchas pausas: igual bit a bit", (RocolaOsMedidaTrabajo.Pausas - p0) + " pausas");

                Console.WriteLine("== la clave en 0: mide con musica");
                libre = false; RocolaOsMedidaTrabajo.SoloCallada = false; Repasa(S(4));
                Es(Lista(S(4)) && Sin(Medida(S(4))) == r[4], "con medida_solo_callada en 0 mide aunque no este libre");

                Console.WriteLine("== lo pedido detiene al repaso (tambien con la clave en 0)");
                Repasa(S(5)); Espera(() => RocolaOsMedidaTrabajo.Trabajando > 0, 10000); Thread.Sleep(300);
                long h0 = RocolaOsMedidaTrabajo.Hechas;
                p0 = RocolaOsMedidaTrabajo.Pausas; RocolaOsMedidaTrabajo.PideYa(Pide(S(6)));
                w = Stopwatch.StartNew();
                Espera(() => RocolaOsMedidaTrabajo.EnPausa > 0, 2000);
                Es(RocolaOsMedidaTrabajo.Pausas > p0 && w.ElapsedMilliseconds < 100, "la cola pide: el repaso se detiene a media cancion", w.ElapsedMilliseconds + " ms");
                Es(Lista(S(6)) && Medida(S(5)) == null, "la pedida acaba primero, sin la del repaso");
                Es(Lista(S(5)) && Sin(Medida(S(5))) == r[5] && Sin(Medida(S(6))) == r[6], "y despues la del repaso, las dos igual bit a bit");

                RocolaOsMedidaTrabajo.SoloCallada = true;
                Console.WriteLine("== urgente (a): piden la que esta en pausa");
                PausaAMedias(S(7)); h0 = RocolaOsMedidaTrabajo.Hechas; long u0 = RocolaOsMedidaTrabajo.Urgentes;
                RocolaOsMedidaTrabajo.PideYa(Pide(S(7)));
                Es(Lista(S(7), 30000) && !libre && RocolaOsMedidaTrabajo.Urgentes == u0 + 1, "sigue enseguida aunque no este libre");
                Thread.Sleep(300);
                Es(Sin(Medida(S(7))) == r[7] && RocolaOsMedidaTrabajo.Hechas == h0 + 1, "igual bit a bit y medida una sola vez", "hechas +" + (RocolaOsMedidaTrabajo.Hechas - h0));
                Es(Espera(() => Renglones("s07.mp3") == 1, 3000), "la acabo el repaso: deja su renglon «medida al entrar a la cola en X ms» en la bitacora", Renglones("s07.mp3") + " renglones");

                Console.WriteLine("== urgente (b): piden otra con el mismo contenido");
                PausaAMedias(S(8)); u0 = RocolaOsMedidaTrabajo.Urgentes;
                string copia = Path.Combine(carpeta, "s08b.mp3");
                RocolaOsMedidaTrabajo.PideYa(Pide(copia));
                Es(Lista(copia, 30000) && Lista(S(8), 5000) && RocolaOsMedidaTrabajo.Urgentes == u0 + 1, "la del repaso sigue y la copia sale de ella, sin esperar los 60 s");
                Es(Sin(Medida(S(8))) == r[8] && Sin(Medida(copia)) == r[8], "las dos igual bit a bit que de un tiron");
                Es(Espera(() => Renglones("s08b.mp3") == 1, 3000), "la copia pedida tambien deja su renglon", Renglones("s08b.mp3") + " renglones");

                Console.WriteLine("== urgente (c): la medida rapida de la que esta en pausa");
                PausaAMedias(S(9));
                RocolaOsMedidaRapida.Pausa();
                string porque; double seg; w = Stopwatch.StartNew();
                RocolaOsMedidaNueva rap = RocolaOsMideRapida(S(9), 'A', new RocolaOsMedidaRapida.Parametros(), null, 60000, out porque, out seg);
                Es(rap != null, "la rapida mide sin quedarse esperando al repaso en pausa", w.ElapsedMilliseconds + " ms, " + porque);
                RocolaOsMedidaTrabajo.PideYa(Pide(S(9))); Thread.Sleep(600);
                Es(Medida(S(9)) == null, "con la rapida puesta, ni la cola ni la urgente avanzan");
                RocolaOsMedidaRapida.Sigue();
                Es(Lista(S(9), 30000) && !libre && Sin(Medida(S(9))) == r[9], "acaba la rapida: la urgente sigue y es igual bit a bit");

                Console.WriteLine("== a los 60 s (aqui 1,5 s) la suelta y vuelve a ser la primera");
                RocolaOsMedidaTrabajo.SueltaMs = 1500;
                PausaAMedias(S(10)); long s0 = RocolaOsMedidaTrabajo.Sueltas, fallidas = RocolaOsMedidaTrabajo.Fallidas;
                Es(Espera(() => RocolaOsMedidaTrabajo.Sueltas == s0 + 1, 5000) && Espera(() => RocolaOsMedidaTrabajo.EnPausa == 0, 2000) && RocolaOsMedidaTrabajo.Fallidas == fallidas, "la suelta, sin contarla como fallida");
                Repasa(S(11), S(10));   // la lista cambio mientras
                Thread.Sleep(1200);
                Es(Medida(S(10)) == null && Medida(S(11)) == null && RocolaOsMedidaTrabajo.FaltanPorMedir == 2, "sigue pendiente (no se pierde) y se cuenta una sola vez", "faltan " + RocolaOsMedidaTrabajo.FaltanPorMedir);
                h0 = RocolaOsMedidaTrabajo.Hechas; libre = true;
                Es(Lista(S(10)) && Medida(S(11)) == null, "al volver a estar libre, la primera es la que habia soltado");
                Es(Lista(S(11)) && Sin(Medida(S(10))) == r[10] && Sin(Medida(S(11))) == r[11] && Espera(() => RocolaOsMedidaTrabajo.Trabajando == 0, 3000) && RocolaOsMedidaTrabajo.Hechas == h0 + 2, "las dos igual bit a bit, sin repetirse", "hechas +" + (RocolaOsMedidaTrabajo.Hechas - h0));
                RocolaOsMedidaTrabajo.SueltaMs = 60000;

                Console.WriteLine("== cambia la curva de la B con una en pausa: sale enseguida");
                var armaAntes = RocolaOsCadenaB.Arma; var huellaAntes = RocolaOsCadenaB.Huella;
                string curva = "curva-1";
                RocolaOsCadenaB.Arma = (rec, x) => null; RocolaOsCadenaB.Huella = () => curva;
                libre = true; RocolaOsMedidaTrabajo.Repasa(new List<RocolaOsMedidaTrabajo.Pedido> { Pide(S(12), 'B') });
                Espera(() => RocolaOsMedidaTrabajo.Trabajando > 0, 10000); Thread.Sleep(250); libre = false;
                Espera(() => RocolaOsMedidaTrabajo.EnPausa > 0, 2000); s0 = RocolaOsMedidaTrabajo.Sueltas;
                curva = "curva-2"; w = Stopwatch.StartNew();
                Es(Espera(() => RocolaOsMedidaTrabajo.Sueltas == s0 + 1, 5000), "en pausa, al cambiar la curva la deja", w.ElapsedMilliseconds + " ms");
                libre = true;
                Es(Lista(S(12), 60000, 'B') && Medida(S(12), 'B').HuellaB == "curva-2", "y la mide con la nueva");
                RocolaOsCadenaB.Arma = armaAntes; RocolaOsCadenaB.Huella = huellaAntes;

                Console.WriteLine("== dos hilos del repaso");
                RocolaOsMedidaTrabajo.Permitidos = 2;
                libre = true; Repasa(S(13), S(14), S(15)); RocolaOsMedidaTrabajo.DespiertaFondo(); RocolaOsMedidaTrabajo.DespiertaFondo();
                Es(Espera(() => RocolaOsMedidaTrabajo.Trabajando == Math.Min(2, RocolaOsMedidaTrabajo.HilosLibre), 10000), "libre: miden " + Math.Min(2, RocolaOsMedidaTrabajo.HilosLibre) + " a la vez", "trabajando " + RocolaOsMedidaTrabajo.Trabajando);
                Thread.Sleep(200); libre = false; w = Stopwatch.StartNew();
                Espera(() => RocolaOsMedidaTrabajo.EnPausa == Math.Min(2, RocolaOsMedidaTrabajo.HilosLibre), 2000);
                Es(w.ElapsedMilliseconds < 100, "los dos se detienen", w.ElapsedMilliseconds + " ms, en pausa " + RocolaOsMedidaTrabajo.EnPausa);
                Hilos(out c0, out d0, out n0); Thread.Sleep(3000); Hilos(out c1, out d1, out n1);
                Es(c1 - c0 < 10, "en pausa, sin procesador", (c1 - c0).ToString("0.0", CultureInfo.InvariantCulture) + " ms, " + (d1 - d0) + " despertares en 3 s");
                libre = true; RocolaOsMedidaTrabajo.Avisa();
                Es(Lista(S(13)) && Lista(S(14)) && Lista(S(15)) && Sin(Medida(S(13))) == r[13] && Sin(Medida(S(14))) == r[14] && Sin(Medida(S(15))) == r[15], "las tres igual bit a bit");
                RocolaOsMedidaTrabajo.Permitidos = 1;

                string N(int i) => Path.Combine(carpeta, "n" + i + ".mp3");
                string R(int i) => Path.Combine(carpeta, "r" + i + ".mp3");
                RocolaOsMedidaTrabajo.Permitidos = 1; RocolaOsMedidaTrabajo.SueltaMs = 60000;

                Console.WriteLine("== la ultima, a medias: no dice «Todas medidas.»");
                PausaAMedias(N(1));
                Es(RocolaOsMedidaTrabajo.EnPausa == 1 && RocolaOsMedidaTrabajo.FaltanPorMedir == 1, "en pausa a media cancion, falta 1", "faltan " + RocolaOsMedidaTrabajo.FaltanPorMedir);
                libre = true; RocolaOsMedidaTrabajo.Avisa();
                Es(Lista(N(1)) && Espera(() => RocolaOsMedidaTrabajo.FaltanPorMedir == 0, 3000), "y medida, ninguna");

                Console.WriteLine("== la que mide la cola con la rocola en uso ya no cuenta como que falta");
                libre = false; Thread.Sleep(300);
                RocolaOsMedidaTrabajo.Repasa(new List<RocolaOsMedidaTrabajo.Pedido> { Pide(R(1)), Pide(R(2)), Pide(R(3)) });
                Es(Espera(() => RocolaOsMedidaTrabajo.FaltanPorMedir == 3, 5000), "tres por medir", "faltan " + RocolaOsMedidaTrabajo.FaltanPorMedir);
                RocolaOsMedidaTrabajo.PideYa(Pide(R(2)));
                Es(Lista(R(2)) && Espera(() => RocolaOsMedidaTrabajo.FaltanPorMedir == 2, 3000) && !libre, "pedida la segunda: faltan 2, sin esperar a quedar libre", "faltan " + RocolaOsMedidaTrabajo.FaltanPorMedir);
                libre = true; RocolaOsMedidaTrabajo.DespiertaFondo();
                Es(Lista(R(1)) && Lista(R(3)) && Espera(() => RocolaOsMedidaTrabajo.FaltanPorMedir == 0, 3000), "las otras dos, al quedar libre");

                Console.WriteLine("== la piden justo cuando el repaso la toma");
                ManualResetEventSlim tomada = new ManualResetEventSlim(false);
                RocolaOsMedidaTrabajo.AlTomar = () => { RocolaOsMedidaTrabajo.AlTomar = null; libre = false; tomada.Set(); Thread.Sleep(200); };
                libre = true; Repasa(N(2)); RocolaOsMedidaTrabajo.DespiertaFondo();
                bool sono = tomada.Wait(5000);
                RocolaOsMedidaTrabajo.PideYa(Pide(N(2)));
                Es(sono && Lista(N(2), 30000) && !libre, "en el hueco entre tomarla y poder marcarla urgente: se mide igual");

                Console.WriteLine("== la piden justo cuando el repaso la suelta");
                RocolaOsMedidaTrabajo.SueltaMs = 400;
                bool pedida = false;
                RocolaOsMedidaTrabajo.AlSoltar = () => { if (Medida(N(3)) != null || libre) return; RocolaOsMedidaTrabajo.AlSoltar = null; pedida = true; RocolaOsMedidaTrabajo.PideYa(Pide(N(3))); Espera(() => RocolaOsMedidaTrabajo.EnCola == 0, 3000); Thread.Sleep(700); };
                PausaAMedias(N(3));
                Es(Lista(N(3), 30000) && !libre && pedida, "se mide aunque no este libre");
                RocolaOsMedidaTrabajo.AlSoltar = null;

                string Q(int i) => Path.Combine(carpeta, "q" + i + ".mp3");
                Console.WriteLine("== la suelta justo entre «la tiene otro» y marcarla urgente");
                libre = false; Thread.Sleep(300); RocolaOsMedidaTrabajo.SueltaMs = 400;
                bool enHueco = false;
                RocolaOsMedidaTrabajo.AntesDeUrgir = () => { RocolaOsMedidaTrabajo.AntesDeUrgir = null; enHueco = Espera(() => RocolaOsMedidaTrabajo.Trabajando == 0 && RocolaOsMedidaTrabajo.EnPausa == 0, 5000); Thread.Sleep(100); };
                PausaAMedias(Q(1));
                RocolaOsMedidaTrabajo.PideYa(Pide(Q(1)));
                Es(Lista(Q(1), 30000) && !libre && enHueco, "la pedida no se pierde: la mide la cola");
                RocolaOsMedidaTrabajo.AntesDeUrgir = null;

                Console.WriteLine("== de la cadena A a la B con una de la A soltada o a medias");
                var arma2 = RocolaOsCadenaB.Arma; var huella2 = RocolaOsCadenaB.Huella;
                RocolaOsCadenaB.Arma = (rec, x) => null; RocolaOsCadenaB.Huella = () => "curva-3";
                List<RocolaOsMedidaTrabajo.Pedido> enB() => new List<RocolaOsMedidaTrabajo.Pedido> { Pide(Q(2), 'B') };
                libre = true; RocolaOsMedidaTrabajo.Repasa(enB()); RocolaOsMedidaTrabajo.DespiertaFondo(); Lista(Q(2), 30000, 'B');
                for (int v = 0; v < 2; v++)
                {
                    int q = 3 + v; RocolaOsMedidaTrabajo.SueltaMs = v == 0 ? 300 : 60000;
                    long s2 = RocolaOsMedidaTrabajo.Sueltas; PausaAMedias(Q(q));
                    if (v == 0) Espera(() => RocolaOsMedidaTrabajo.Sueltas == s2 + 1 && RocolaOsMedidaTrabajo.Trabajando == 0 && RocolaOsMedidaTrabajo.EnPausa == 0, 5000);
                    RocolaOsMedidaTrabajo.Repasa(enB());
                    bool cero = Espera(() => RocolaOsMedidaTrabajo.FaltanPorMedir == 0 && RocolaOsMedidaTrabajo.EnPausa == 0, 3000);
                    libre = true; RocolaOsMedidaTrabajo.DespiertaFondo(); RocolaOsMedidaTrabajo.Avisa(); Thread.Sleep(2500);
                    Es(cero && Medida(Q(q)) == null, (v == 0 ? "soltada" : "en pausa") + " y la lista de la B ya medida: faltan 0 y la de la A no se mide", "faltan " + RocolaOsMedidaTrabajo.FaltanPorMedir);
                }
                RocolaOsCadenaB.Arma = arma2; RocolaOsCadenaB.Huella = huella2;
                RocolaOsMedidaTrabajo.SueltaMs = 60000;

                if (RocolaOsMedidaTrabajo.HilosLibre >= 2)
                {
                    Console.WriteLine("== al acabar de filtrar la lista se despierta al otro hilo");
                    RocolaOsMedidaTrabajo.Permitidos = 2; libre = true; RocolaOsMedidaTrabajo.DespiertaFondo(); Thread.Sleep(1500);   // (los dos dormidos 30 s)
                    RocolaOsMedidaTrabajo.AlFiltrar = () => { RocolaOsMedidaTrabajo.AlFiltrar = null; Thread.Sleep(300); RocolaOsMedidaTrabajo.DespiertaFondo(); Thread.Sleep(300); };
                    Repasa(Q(5), Q(6));
                    Es(Espera(() => RocolaOsMedidaTrabajo.Trabajando == 2, 3000), "el que miro mientras se filtraba tambien empieza", "trabajando " + RocolaOsMedidaTrabajo.Trabajando);
                    Lista(Q(5)); Lista(Q(6));
                    RocolaOsMedidaTrabajo.Permitidos = 1;
                }

                Console.WriteLine("== una que no cabe en un rato libre no estorba siempre");
                libre = false; Thread.Sleep(300); RocolaOsMedidaTrabajo.SueltaMs = 200;
                RocolaOsMedidaTrabajo.Repasa(new List<RocolaOsMedidaTrabajo.Pedido> { Pide(N(4)), Pide(N(5)) });
                int ratos = 0;
                for (int i = 0; i < 3; i++)
                {
                    long s1 = RocolaOsMedidaTrabajo.Sueltas; libre = true; RocolaOsMedidaTrabajo.DespiertaFondo(); RocolaOsMedidaTrabajo.Avisa();
                    Espera(() => RocolaOsMedidaTrabajo.Trabajando > 0, 5000); Thread.Sleep(150); libre = false;
                    if (Espera(() => RocolaOsMedidaTrabajo.Sueltas == s1 + 1, 5000)) ratos++;
                }
                Es(ratos == 3 && Medida(N(4)) == null && Medida(N(5)) == null && RocolaOsMedidaTrabajo.FaltanPorMedir == 2, "tres ratos cortos: soltada tres veces, no se pierde", "ratos " + ratos + ", faltan " + RocolaOsMedidaTrabajo.FaltanPorMedir);
                libre = true; RocolaOsMedidaTrabajo.DespiertaFondo();
                Es(Lista(N(5)) && Medida(N(4)) == null, "a la tercera se va al final: la siguiente rato mide la otra primero");
                Es(Lista(N(4)), "y despues ella");
                // con una lista nueva (la de cada hora) tambien va al final
                Es(RocolaOsMedidaTrabajo.VaAlFinal(N(4)), "en las listas nuevas tambien va al final");
                RocolaOsMedidaTrabajo.SueltaMs = 60000;

                if (RocolaOsMedidaTrabajo.HilosLibre >= 2)
                {
                    Console.WriteLine("== medida_hilos_libre: 1 a media cancion, y de vuelta a 2");
                    RocolaOsMedidaTrabajo.Permitidos = 2; libre = true; Repasa(N(6), N(7)); RocolaOsMedidaTrabajo.DespiertaFondo();
                    Espera(() => RocolaOsMedidaTrabajo.Trabajando == 2, 5000); Thread.Sleep(150);
                    int uno = RocolaOsMedidaTrabajo.LibrePuestos(1);
                    Es(uno == 1 && Espera(() => RocolaOsMedidaTrabajo.EnPausa == 1 && RocolaOsMedidaTrabajo.Trabajando == 1, 1000), "con 1, el segundo se detiene y el primero sigue", "trabajando " + RocolaOsMedidaTrabajo.Trabajando + ", en pausa " + RocolaOsMedidaTrabajo.EnPausa);
                    int dos = RocolaOsMedidaTrabajo.LibrePuestos(2); RocolaOsMedidaTrabajo.Avisa();
                    Es(dos == RocolaOsMedidaTrabajo.HilosLibre && Lista(N(6)) && Lista(N(7)), "con 2 otra vez, acaban las dos");
                }

                Console.WriteLine("== con todo medido no despiertan cada segundo");
                Espera(() => RocolaOsMedidaTrabajo.FaltanPorMedir == 0 && RocolaOsMedidaTrabajo.Trabajando == 0, 5000); libre = false; RocolaOsMedidaTrabajo.DespiertaFondo(); Thread.Sleep(1500);   // (se despiertan ya en uso: sin esto seguian dormidos de antes y no se miraba nada)
                long v0 = RocolaOsMedidaTrabajo.Vueltas; Thread.Sleep(2500); libre = true; Thread.Sleep(2500);
                Es(RocolaOsMedidaTrabajo.Vueltas - v0 <= 1, "en 5 s, con y sin estar libre, ni una vuelta", (RocolaOsMedidaTrabajo.Vueltas - v0) + " vueltas");
                w = Stopwatch.StartNew(); Repasa(N(8));
                Es(Lista(N(8), 8000), "una lista nueva los despierta", w.ElapsedMilliseconds + " ms");

                Console.WriteLine("== huecos esperando: lo que suena se mira, y el archivo se mira otra vez al volver");
                string[] hu = new string[4];
                for (int i = 0; i < 4; i++) { hu[i] = Path.Combine(carpeta, "h" + i + ".mp3"); File.Copy(N(i + 1), hu[i], true); }
                libre = false; int m0 = Volatile.Read(ref RocolaOsHuecos.Mirados);
                RocolaOsHuecos.Repasa(new List<string> { hu[0], hu[1], hu[2] }); Thread.Sleep(1500);
                Es(Volatile.Read(ref RocolaOsHuecos.Mirados) == m0, "no libre: el repaso de huecos espera");
                RocolaOsHuecos.Primero(new List<string> { hu[2] });
                Es(Espera(() => Volatile.Read(ref RocolaOsHuecos.Mirados) == m0 + 1, 4000), "mientras espera, la que suena se mira");
                File.SetLastWriteTimeUtc(hu[0], DateTime.UtcNow.AddDays(-3));
                libre = true;
                Es(Espera(() => Volatile.Read(ref RocolaOsHuecos.Mirados) == m0 + 3, 8000), "libre: las otras dos, sin repetir la que ya se miro");
                long tam, fecha; RocolaOsSelloArchivo.Mira(hu[0], out tam, out _, out fecha);
                string tabla = RocolaOs.Datos("rocola_huecos.txt");
                Es(Espera(() => File.Exists(tabla) && File.ReadAllLines(tabla).Any(l => l.StartsWith(hu[0] + "\t" + tam + "\t" + fecha + "\t", StringComparison.Ordinal)), 3000), "la apuntada lleva la fecha de despues de esperar");
                libre = false;
                RocolaOsHuecos.Primero(new List<string> { hu[3] });
                Es(Espera(() => Volatile.Read(ref RocolaOsHuecos.Mirados) == m0 + 4, 4000), "con el repaso ya acabado, la que entra tambien se mira");
                RocolaOsHuecos.Para();

                Console.WriteLine("== una prueba de sonido no es estar libre");
                RocolaOsMedidaLibre.Prueba = null;
                bool libreAntes = RocolaOsMedidaLibre.Ahora();
                SalidaNueva.Exclusiva = new Mudo(); bool conOtra = RocolaOsMedidaLibre.Ahora(); SalidaNueva.Exclusiva = null;
                RocolaOsTelefonoIdeas.EmpiezaRecorrido("izq"); bool conRuido = RocolaOsMedidaLibre.Ahora(); RocolaOsTelefonoIdeas.ParaRecorrido(null);
                Es(libreAntes && !conOtra && !conRuido && RocolaOsMedidaLibre.Ahora(), "el ruido de las bocinas desde el celular y las pruebas de la salida cuentan como que algo suena", "antes " + libreAntes + ", salida ocupada " + conOtra + ", recorrido " + conRuido);

                Console.WriteLine("== un boton de volumen o el celular (Toco): no esta libre");
                bool antes = RocolaOsMedidaLibre.Ahora(); RocolaOsMedidaLibre.Toco();
                Es(antes && !RocolaOsMedidaLibre.Ahora(), "Toco cuenta");
                RocolaOsMedidaLibre.Prueba = () => libre;

                Console.WriteLine("== cerrar con una en pausa");
                PausaAMedias(S(16));
                w = Stopwatch.StartNew(); RocolaOsMedidaTrabajo.Para();
                Es(Espera(() => { double c; long d; int n; Hilos(out c, out d, out n); return n == 0; }, 3000) && w.ElapsedMilliseconds < 1500, "salen enseguida", w.ElapsedMilliseconds + " ms");
                Console.WriteLine("== total " + reloj.ElapsedMilliseconds / 1000 + " s; fallidas " + RocolaOsMedidaTrabajo.Fallidas + ", pausas " + RocolaOsMedidaTrabajo.Pausas + ", sueltas " + RocolaOsMedidaTrabajo.Sueltas + ", urgentes " + RocolaOsMedidaTrabajo.Urgentes);
            }
        }
    }
}
