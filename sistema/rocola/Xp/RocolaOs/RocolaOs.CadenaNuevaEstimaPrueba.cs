// ROCOLA OS (encargo N de sistema-49, 4-12-2026): LAS PRUEBAS Y LA CUENTA DE NIVELES de la estimacion que aprende (RocolaOs.CadenaNuevaEstima.cs).
//   rocola-xp --prueba-cadena-nueva estimada   cuentas con tablas inventadas: el percentil, el minimo, bibliotecas viejas suaves y masters fuertes,
//                                              el riesgo (cuantas saldrian mas FUERTES que su medida) con validacion cruzada
//   rocola-xp --cuenta-niveles [A|B]           con ROCOLA_DATOS apuntando a una carpeta con rocola_medida_nueva.txt (y, si estan, rocola_os.txt, rocola_config.txt
//                                              con el ecualizador del dueno y rocola_volumen.txt de XP): para cada nivel de -16 a -24 LUFS, que parte de la
//                                              biblioteca cabe entera, cuantas quedan mas bajas y cuanto como mucho, y cuantas faltan por medir.
//                                              LA MISMA CUENTA que «La biblioteca» de Ctrl+F3 -> Sonido (RocolaOsTechoNivel.Calcula y RocolaOsTechoLp). Solo lee.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraCuentaNiveles() { RocolaOsOrdenes.Si("--cuenta-niveles", RocolaOsCuentaNiveles.Corre); }

        private static class RocolaOsCuentaNiveles
        {
            private static string D(double v, string f = "0.0") { return v.ToString(f, CultureInfo.InvariantCulture); }
            internal static int Corre(string[] a)
            {
                char cadena = a.Length > 0 && a[0].Equals("B", StringComparison.OrdinalIgnoreCase) ? 'B' : 'A';
                // el ecualizador del dueno, de rocola_config.txt (como lo lee la rocola)
                int[] eq = new int[EcualizadorDueno.Bandas];
                string cfg = RocolaOs.Datos("rocola_config.txt");
                if (File.Exists(cfg))
                    foreach (string s in File.ReadAllLines(cfg))
                    {
                        if (cadena == 'B' && s.StartsWith("eq_dueno_billar=", StringComparison.Ordinal)) EqDuenoLee(s.Substring(16), eq);
                        else if (cadena == 'A' && s.StartsWith("eq_dueno=", StringComparison.Ordinal)) EqDuenoLee(s.Substring(9), eq);
                    }
                bool agudos = RocolaOsCadenasNuevas.Agudos && cadena == 'A';
                double c = RocolaOsCadenasNuevas.C, tAhora = RocolaOsCadenasNuevas.T;
                RocolaOsMedidaTabla.Carga();
                List<double[]> lp = RocolaOsTechoLp(cadena, eq, agudos);
                int medidasTodas = RocolaOsMedidaTabla.Cuantas;
                // cuantas faltan: las que conoce XP (rocola_volumen.txt) y no tienen medida nueva
                int conocidas = 0, faltan = 0;
                string vol = RocolaOs.Datos("rocola_volumen.txt");
                if (File.Exists(vol))
                {
                    Dictionary<string, float> lc = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase), du = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                    ReadLoudCache(vol, lc, du);
                    foreach (string ruta in lc.Keys) { conocidas++; if (RocolaOsMedidaTabla.Busca(ruta, cadena) == null) faltan++; }
                }
                bool eqHay = false; foreach (int m in eq) if (m != 0) eqHay = true;
                Console.WriteLine("CUENTA cadena=" + cadena + " techo=" + D(c, "0") + " nivel_ahora=" + D(tAhora, "0") + " medidas_tuyas=" + lp.Count + " medidas_en_la_tabla=" + medidasTodas
                    + " ecualizador=" + (eqHay ? "puesto" : "plano") + " agudos=" + (agudos ? 1 : 0));
                if (File.Exists(vol)) Console.WriteLine("FALTAN conocidas_por_XP=" + conocidas + " sin_medida_nueva=" + faltan);
                else Console.WriteLine("FALTAN sin_rocola_volumen.txt: no se sabe cuantas hay (solo estan las " + lp.Count + " medidas)");
                if (lp.Count == 0) { Console.WriteLine("SIN medidas tuyas con esa cadena: no hay nada que contar"); return 0; }
                RocolaOsTechoNivel.Cuenta k0 = RocolaOsTechoNivel.Calcula(lp, tAhora, c, cadena);
                Console.WriteLine("PLR95 " + D(k0.Plr95) + " dB (entre el pico real y la sonoridad, el 95 % de las canciones); nivel que cabria al 95 %: " + RocolaOsTechoNivel.Propone(c, k0.Plr95) + " LUFS" + (k0.Tipico ? " (con lo tipico: menos de 20 medidas)" : ""));
                for (int t = -16; t >= -24; t--)
                {
                    RocolaOsTechoNivel.Cuenta k = RocolaOsTechoNivel.Calcula(lp, t, c, cadena);
                    Console.WriteLine("NIVEL " + t + " caben=" + D(k.CabePct) + "% caben_n=" + (k.N - k.NoCaben) + " no_caben=" + k.NoCaben + " hasta=" + D(k.HastaDb) + " mediana=" + D(k.MedianaDb) + (t == (int)tAhora ? "  <- el de ahora" : ""));
                }
                // lo que aprenderia la estimacion de las que faltan, con lo mismo medido (solo lo que se sabe sin los datos de XP: «sin nada»)
                List<RocolaOsAprendida.Par> pares = new List<RocolaOsAprendida.Par>();
                foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.Tuyas(cadena))
                    if (!m.Muda) pares.Add(new RocolaOsAprendida.Par { L = m.Lufs, Tp = m.TpDb, Lkfs = double.NaN, PicoXp = double.NaN, LRms = double.NaN });
                RocolaOsAprendida ap = RocolaOsAprendida.Calcula(pares, tAhora, c, cadena, 0);
                Console.WriteLine("ESTIMADA_SIN_NADA " + (double.IsNaN(ap.GNada) ? "con menos de " + RocolaOsAprendida.Minimo + " medidas: -10 dB como antes" : D(ap.GNada) + " dB (percentil 10 de las ganancias de " + ap.NGan + ") en vez de -10 dB a ciegas"));
                return 0;
            }
        }

        // ---------- --prueba-cadena-nueva estimada
        private static class RocolaOsEstimadaPrueba
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
            private static string D(double v, string f = "0.0") { return v.ToString(f, CultureInfo.InvariantCulture); }
            private static double G(double l, double tp, double t = -18, double c = -1) { return Math.Min(t - l, c - tp); }

            // una biblioteca: n canciones medidas (l, tp) con ruido; XP las midio con su integrada (l - dl, pico tp - dp) y K-RMS (l - dr)
            private static List<RocolaOsAprendida.Par> Biblioteca(int n, double l0, double tp0, double dl, double dp, double dr, int semilla, bool conXp)
            {
                Random rnd = new Random(semilla);
                List<RocolaOsAprendida.Par> v = new List<RocolaOsAprendida.Par>();
                for (int i = 0; i < n; i++)
                {
                    double l = l0 + (rnd.NextDouble() - 0.5) * 6, tp = Math.Min(tp0 + (rnd.NextDouble() - 0.5) * 4, l + 18);
                    RocolaOsAprendida.Par p = new RocolaOsAprendida.Par { L = l, Tp = tp, Lkfs = double.NaN, PicoXp = double.NaN, LRms = double.NaN };
                    if (conXp) { p.Lkfs = l - dl + (rnd.NextDouble() - 0.5) * 1.0; p.PicoXp = tp - dp + (rnd.NextDouble() - 0.5) * 1.0; p.LRms = l - dr + (rnd.NextDouble() - 0.5) * 3.0; }
                    v.Add(p);
                }
                return v;
            }
            internal static int Corre()
            {
                bien = mal = 0;
                double l, tp; string como; bool ap;
                // 1) el percentil
                List<double> d = new List<double>(); for (int i = 1; i <= 100; i++) d.Add(i);
                Si("el percentil 90 de 1..100 es 90 y el 10 es 10", RocolaOsAprendida.Pct(d, 0.90) == 90 && RocolaOsAprendida.Pct(d, 0.10) == 10);
                Si("el percentil de una lista vacia es NaN", double.IsNaN(RocolaOsAprendida.Pct(new List<double>(), 0.9)));
                // 2) con menos del minimo (29), lo de siempre
                RocolaOsAprendida poco = RocolaOsAprendida.Calcula(Biblioteca(29, -16, -3, 0.5, 1, 0, 1, true), -18, -1, 'A', 0);
                RocolaOsEstimaConAprendida(poco, 'i', -15.5, -4, -18, -1, out l, out tp, out como, out ap);
                Si("29 parejas (menos del minimo de 30): la integrada de XP + su pico + 3 dB, como hoy (" + D(l) + ", " + D(tp) + ")", !ap && l == -15.5 && tp == -1.0);
                RocolaOsEstimaConAprendida(poco, 'n', 0, double.NaN, -18, -1, out l, out tp, out como, out ap);
                Si("29 medidas y nada de XP: -8 LUFS y +3 dBTP, como hoy (-10 dB a ciegas)", !ap && l == -8.0 && tp == 3.0 && G(l, tp) == -10.0);
                RocolaOsEstimaConAprendida(null, 'r', -14.0, double.NaN, -18, -1, out l, out tp, out como, out ap);
                Si("sin lo aprendido (null): el K-RMS de XP y +3 dBTP, como hoy", !ap && l == -14.0 && tp == 3.0);
                // 3) una biblioteca de canciones viejas y suaves (-16 LUFS, pico -3 dBTP): las que no tienen NADA salen mucho mejor que -10 dB
                RocolaOsAprendida viejas = RocolaOsAprendida.Calcula(Biblioteca(412, -16, -3, 0.0, 1.0, 0.0, 2, false), -18, -1, 'A', 0);
                RocolaOsEstimaConAprendida(viejas, 'n', 0, double.NaN, -18, -1, out l, out tp, out como, out ap);
                double gv = G(l, tp);
                Console.WriteLine("      viejas y suaves: sin nada ahora " + D(gv) + " dB (antes -10,0); " + como);
                Si("viejas y suaves: sin nada, la ganancia es de -4,5 a +0,5 dB, no -10 (" + D(gv) + ")", ap && gv > -4.5 && gv < 0.5);
                Si("   y el texto dice de donde sale: aprendido de 412 medidas, percentil 10 de sus ganancias", como.StartsWith("aprendido de 412 medidas (percentil 10 de sus ganancias): ", StringComparison.Ordinal));
                // 4) una biblioteca de masters modernos fuertes (-7 LUFS, pico +1): NO se sube por encima de lo prudente
                RocolaOsAprendida fuertes = RocolaOsAprendida.Calcula(Biblioteca(300, -7, 1, 0.0, 1.0, 0.0, 3, false), -18, -1, 'A', 0);
                RocolaOsEstimaConAprendida(fuertes, 'n', 0, double.NaN, -18, -1, out l, out tp, out como, out ap);
                double gf = G(l, tp);
                int masBajaQue = 0; foreach (RocolaOsAprendida.Par p in Biblioteca(300, -7, 1, 0.0, 1.0, 0.0, 3, false)) if (G(p.L, p.Tp) < gf - 1e-9) masBajaQue++;
                Console.WriteLine("      masters fuertes: sin nada ahora " + D(gf) + " dB; " + masBajaQue + " de 300 de verdad llevarian menos");
                Si("masters fuertes: la estimacion no sube (" + D(gf) + " dB, nunca mas que -10) y solo el " + D(100.0 * masBajaQue / 300) + " % saldria mas alto que su medida", gf <= -10.0 + 1e-9 && masBajaQue <= 30);
                // 5) con la integrada de XP y su pico: aprende cuanto se equivoca
                RocolaOsAprendida conXp = RocolaOsAprendida.Calcula(Biblioteca(500, -14, -2, -0.4, 0.5, 0.0, 4, true), -18, -1, 'A', 0);
                RocolaOsEstimaConAprendida(conXp, 'i', -14.0, -2.5, -18, -1, out l, out tp, out como, out ap);
                Console.WriteLine("      integrada de XP: " + como);
                Si("integrada de XP con pico: la sonoridad suma lo aprendido (" + D(conXp.DlInteg) + " LU) y el pico +" + D(conXp.DtpPico) + " dB en vez de +3", ap && Math.Abs(l - (-14.0 + conXp.DlInteg)) < 1e-9 && Math.Abs(tp - (-2.5 + conXp.DtpPico)) < 1e-9 && conXp.DtpPico < 3.0);
                Si("   y el texto dice «aprendido de la biblioteca» con su percentil 90 y su cantidad (500)", como.Contains("aprendido de la biblioteca") && como.Contains("percentil 90 de 500"));
                RocolaOsEstimaConAprendida(conXp, 'i', -14.0, double.NaN, -18, -1, out l, out tp, out como, out ap);
                Si("integrada de XP sin pico: el pico sale del percentil de lo medido (" + D(tp) + "), no +3", ap && Math.Abs(tp - conXp.TpAbs) < 1e-9);
                RocolaOsEstimaConAprendida(conXp, 'r', -14.0, double.NaN, -18, -1, out l, out tp, out como, out ap);
                Si("K-RMS: la sonoridad suma lo aprendido (" + D(conXp.DlRms) + " LU) y el pico es el de lo medido (" + D(tp) + ")", ap && Math.Abs(l - (-14.0 + conXp.DlRms)) < 1e-9);
                // 6) cambia el nivel o el techo: la ganancia sin nada deja de valer hasta que se rehaga (no da una ganancia de otro nivel)
                RocolaOsEstimaConAprendida(viejas, 'n', 0, double.NaN, -21, -1, out l, out tp, out como, out ap);
                Si("si el nivel cambio (-21) y lo aprendido es de -18, no se usa para «nada» (hasta que se rehaga de fondo)", !ap && l == -8.0);
                // 7) lo aprendido no se toca: otra cuenta es otro objeto (la que ya suena no cambia al llegar medidas nuevas)
                double gAntes = viejas.GNada; int nAntes = viejas.NGan;
                RocolaOsAprendida otra = RocolaOsAprendida.Calcula(Biblioteca(100, -9, 0, 0, 1, 0, 5, false), -18, -1, 'A', 1);
                Si("una cuenta nueva (otra biblioteca) no cambia la anterior ni sus cifras", viejas.GNada == gAntes && viejas.NGan == nAntes && !ReferenceEquals(viejas, otra) && otra.GNada != gAntes);
                // 8) datos basura (NaN, infinitos) no entran ni rompen
                List<RocolaOsAprendida.Par> sucia = Biblioteca(100, -16, -3, 0, 1, 0, 6, true);
                sucia.Add(new RocolaOsAprendida.Par { L = double.NaN, Tp = 0, Lkfs = 0, PicoXp = 0, LRms = 0 });
                sucia.Add(new RocolaOsAprendida.Par { L = -14, Tp = double.PositiveInfinity, Lkfs = double.NegativeInfinity, PicoXp = double.NaN, LRms = double.NaN });
                RocolaOsAprendida su = RocolaOsAprendida.Calcula(sucia, -18, -1, 'A', 0);
                Si("las medidas con NaN o infinito no cuentan (100 buenas, 102 en la lista: " + su.NGan + ")", su.NGan == 100 && !double.IsNaN(su.GNada) && !double.IsInfinity(su.GNada));
                // 9) las cotas de cordura: un dato de XP absurdo (+30 dB) no manda la estimacion a otro mundo
                RocolaOsAprendida loca = RocolaOsAprendida.Calcula(Biblioteca(100, -16, -3, -30, -30, -30, 7, true), -18, -1, 'A', 0);
                Si("si XP se equivocara 30 dB, lo aprendido se acota (sonoridad " + D(loca.DlInteg) + ", pico " + D(loca.DtpPico) + ", K-RMS " + D(loca.DlRms) + ")", loca.DlInteg <= 6 && loca.DtpPico <= 6 && loca.DlRms <= 6);
                // 10) EL RIESGO (validacion cruzada): se aprende de la mitad de una biblioteca mezclada y se estima la otra mitad;
                //     cuantas saldrian mas FUERTES que su propia medida y cuanto como mucho, con lo aprendido frente a las constantes de hoy
                Random r = new Random(11);
                List<RocolaOsAprendida.Par> mezcla = new List<RocolaOsAprendida.Par>();
                mezcla.AddRange(Biblioteca(700, -15, -3, 0.0, 1.0, 0.0, 21, true));   // viejas y suaves
                mezcla.AddRange(Biblioteca(500, -10, -0.5, 0.0, 1.0, 0.0, 22, true)); // normales
                mezcla.AddRange(Biblioteca(300, -7.5, 0.8, 0.0, 1.0, 0.0, 23, true)); // masters fuertes
                List<RocolaOsAprendida.Par> aprende = new List<RocolaOsAprendida.Par>(), prueba = new List<RocolaOsAprendida.Par>();
                foreach (RocolaOsAprendida.Par p in mezcla) (r.Next(2) == 0 ? aprende : prueba).Add(p);
                RocolaOsAprendida kk = RocolaOsAprendida.Calcula(aprende, -18, -1, 'A', 0);
                string[] nombres = { "integrada de XP", "K-RMS", "nada de XP" };
                for (int tipo = 0; tipo < 3; tipo++)
                {
                    int masFuerte = 0, masFuerteHoy = 0, n = 0; double peor = 0, peorHoy = 0, sumaMejora = 0;
                    foreach (RocolaOsAprendida.Par p in prueba)
                    {
                        double verdad = G(p.L, p.Tp), el, etp, hl, htp; string c2; bool a2;
                        if (tipo == 0) { RocolaOsEstimaConAprendida(kk, 'i', p.Lkfs, p.PicoXp, -18, -1, out el, out etp, out c2, out a2); RocolaOsEstimaConAprendida(null, 'i', p.Lkfs, p.PicoXp, -18, -1, out hl, out htp, out c2, out a2); }
                        else if (tipo == 1) { RocolaOsEstimaConAprendida(kk, 'r', p.LRms, double.NaN, -18, -1, out el, out etp, out c2, out a2); RocolaOsEstimaConAprendida(null, 'r', p.LRms, double.NaN, -18, -1, out hl, out htp, out c2, out a2); }
                        else { RocolaOsEstimaConAprendida(kk, 'n', 0, double.NaN, -18, -1, out el, out etp, out c2, out a2); RocolaOsEstimaConAprendida(null, 'n', 0, double.NaN, -18, -1, out hl, out htp, out c2, out a2); }
                        double g = G(el, etp), gh = G(hl, htp);
                        n++; sumaMejora += g - gh;
                        if (g > verdad + 0.05) { masFuerte++; peor = Math.Max(peor, g - verdad); }
                        if (gh > verdad + 0.05) { masFuerteHoy++; peorHoy = Math.Max(peorHoy, gh - verdad); }
                    }
                    Console.WriteLine("      riesgo con " + nombres[tipo] + " (biblioteca mezclada, " + n + " de prueba): ahora " + masFuerte + " mas fuertes que su medida (" + D(100.0 * masFuerte / n) + " %, hasta +" + D(peor) + " dB); hoy " + masFuerteHoy + " (" + D(100.0 * masFuerteHoy / n) + " %, hasta +" + D(peorHoy) + " dB); sube de media " + D(sumaMejora / n) + " dB");
                    Si("riesgo (" + nombres[tipo] + "): el 15 % o menos sale mas fuerte que su medida y a lo mas 6 dB", 100.0 * masFuerte / n <= 15.0 && peor <= 6.0);
                }
                // 11) (revision del orquestador) la B solo se salta lo que ParaB le suma si aprendio las DOS cosas para ese dato
                List<RocolaOsAprendida.Par> sinPico = Biblioteca(40, -16, -3, 0, 1, 0, 8, true);
                for (int i = 0; i < sinPico.Count; i++) { RocolaOsAprendida.Par p = sinPico[i]; p.PicoXp = double.NaN; sinPico[i] = p; }
                RocolaOsAprendida mitad = RocolaOsAprendida.Calcula(sinPico, -18, -1, 'B', 0);
                Si("la B con la sonoridad de XP aprendida y sin picos de XP: con pico NO es entera (se usa la A y lo que la B le hace), sin pico si; «nada» solo con el mismo nivel",
                    !RocolaOsAprendidaEntera(mitad, 'i', true, -18, -1) && RocolaOsAprendidaEntera(mitad, 'i', false, -18, -1) && RocolaOsAprendidaEntera(mitad, 'r', false, -18, -1)
                    && RocolaOsAprendidaEntera(mitad, 'n', false, -18, -1) && !RocolaOsAprendidaEntera(mitad, 'n', false, -21, -1) && !RocolaOsAprendidaEntera(null, 'n', false, -18, -1));
                // 12) (la 53, A3) LA CUENTA NUEVA (arreglos reusados y seleccion) DA LO MISMO, BIT A BIT, que la de antes (listas y ordenar), con tablas grandes y raras
                Comparaciones();
                // 13) (la 53, A3) cuando se rehace: lo mismo con otro nivel o sin cuenta; con el mismo, cada 60 s o con el 1 % de medidas nuevas (no antes de 5 s)
                {
                    RocolaOsAprendida k0 = new RocolaOsAprendida { Version = 1000, T = -18, C = -1 };
                    Si("sin cuenta hecha: a los 300 ms, como antes", !RocolaOsAprendidaToca(null, 1, 100000, -18, -1, 300) && RocolaOsAprendidaToca(null, 1, 100000, -18, -1, 301));
                    Si("otro nivel u otro techo: a los 300 ms, como antes", RocolaOsAprendidaToca(k0, 1000, 100000, -21, -1, 301) && RocolaOsAprendidaToca(k0, 1000, 100000, -18, -2, 301));
                    Si("nada nuevo: no se rehace nunca", !RocolaOsAprendidaToca(k0, 1000, 100000, -18, -1, 3600000));
                    Si("pocas nuevas (999 de 100 000): no antes de 60 s", !RocolaOsAprendidaToca(k0, 1999, 100000, -18, -1, 59999) && RocolaOsAprendidaToca(k0, 1001, 100000, -18, -1, 60001));
                    Si("el 1 % nuevo (1 000 de 100 000): a los 5 s", !RocolaOsAprendidaToca(k0, 2000, 100000, -18, -1, 5000) && RocolaOsAprendidaToca(k0, 2000, 100000, -18, -1, 5001));
                    Si("con pocas medidas (50), una nueva basta (a los 5 s)", RocolaOsAprendidaToca(k0, 1001, 50, -18, -1, 5001));
                }
                Console.WriteLine();
                Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal");
                return mal == 0 ? 0 : 1;
            }

            // LA CUENTA DE ANTES (la 52), TAL CUAL: la referencia de la comparacion
            private static double PctOrdenando(List<double> v, double p)
            {
                if (v == null || v.Count == 0) return double.NaN;
                v.Sort();
                return v[Math.Max(0, Math.Min(v.Count - 1, (int)Math.Ceiling(p * v.Count) - 1))];
            }
            private static double Acota(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
            private static bool Fin(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
            internal static RocolaOsAprendida CalculaOrdenando(List<RocolaOsAprendida.Par> pares, double t, double c, char cadena, int version)
            {
                RocolaOsAprendida k = new RocolaOsAprendida { Cadena = cadena, Version = version, T = t, C = c };
                List<double> dli = new List<double>(), dtp = new List<double>(), dlr = new List<double>(), tpa = new List<double>(), gan = new List<double>();
                foreach (RocolaOsAprendida.Par p in pares)
                {
                    if (!Fin(p.L) || !Fin(p.Tp)) continue;
                    tpa.Add(p.Tp);
                    gan.Add(Math.Min(t - p.L, c - p.Tp));
                    if (Fin(p.Lkfs)) { dli.Add(p.L - p.Lkfs); if (Fin(p.PicoXp)) dtp.Add(p.Tp - p.PicoXp); }
                    if (Fin(p.LRms)) dlr.Add(p.L - p.LRms);
                }
                int min = RocolaOsAprendida.Minimo;
                k.NInteg = dli.Count; k.NPico = dtp.Count; k.NRms = dlr.Count; k.NAbs = tpa.Count; k.NGan = gan.Count;
                k.DlInteg = k.NInteg >= min ? Acota(PctOrdenando(dli, RocolaOsAprendida.Percentil), -3, 6) : 0;
                k.DtpPico = k.NPico >= min ? Acota(PctOrdenando(dtp, RocolaOsAprendida.Percentil), -3, 6) : RocolaOsEstimaPicoDb;
                k.DlRms = k.NRms >= min ? Acota(PctOrdenando(dlr, RocolaOsAprendida.Percentil), -6, 6) : 0;
                k.TpAbs = k.NAbs >= min ? Acota(PctOrdenando(tpa, RocolaOsAprendida.Percentil), -6, 6) : RocolaOsEstimaPicoDb;
                k.GNada = k.NGan >= min ? Acota(PctOrdenando(gan, RocolaOsAprendida.PercentilGan), -20, 6) : double.NaN;
                return k;
            }
            private static bool Igual(double a, double b) { return BitConverter.DoubleToInt64Bits(a) == BitConverter.DoubleToInt64Bits(b); }
            private static bool Iguales(RocolaOsAprendida a, RocolaOsAprendida b)
            {
                return a.NInteg == b.NInteg && a.NPico == b.NPico && a.NRms == b.NRms && a.NAbs == b.NAbs && a.NGan == b.NGan && Igual(a.DlInteg, b.DlInteg) && Igual(a.DtpPico, b.DtpPico)
                    && Igual(a.DlRms, b.DlRms) && Igual(a.TpAbs, b.TpAbs) && Igual(a.GNada, b.GNada) && a.T == b.T && a.C == b.C && a.Cadena == b.Cadena && a.Version == b.Version;
            }
            // un numero raro: redondeado a 0,1 (muchos empates), ceros con signo, NaN, infinitos, enormes, desnormales
            private static double Raro(Random r, double centro, int modo)
            {
                switch (modo)
                {
                    case 0: return centro + (r.NextDouble() - 0.5) * 8;
                    case 1: return Math.Round(centro + (r.NextDouble() - 0.5) * 4, 1);           // muchos empates
                    case 2: return r.Next(3) == 0 ? -0.0 : (r.Next(2) == 0 ? 0.0 : Math.Round(centro, 0));   // +0/-0 por todos lados
                    case 3: { int q = r.Next(12); return q == 0 ? double.NaN : q == 1 ? double.PositiveInfinity : q == 2 ? double.NegativeInfinity : q == 3 ? 1e300 : q == 4 ? double.Epsilon : centro + r.Next(3); }
                    default: return centro;                                                        // todos iguales
                }
            }
            private static void Comparaciones()
            {
                int casos = 0, iguales = 0; string primero = null;
                int[] tamanos = { 0, 1, 29, 30, 31, 99, 100, 1000, 30001, 118000 };
                double[][] niveles = { new[] { -18.0, -1.0 }, new[] { -21.0, -1.0 }, new[] { 0.0, 0.0 }, new[] { -18.0, -0.0 } };
                for (int modo = 0; modo < 5; modo++)
                    foreach (int n in tamanos)
                        for (int semilla = 0; semilla < (n > 30000 ? 1 : 3); semilla++)
                        {
                            Random r = new Random(1000 * modo + 7 * n + semilla);
                            List<RocolaOsAprendida.Par> pares = new List<RocolaOsAprendida.Par>(n);
                            for (int i = 0; i < n; i++)
                            {
                                int m = modo == 4 && r.Next(10) == 0 ? r.Next(4) : modo;
                                RocolaOsAprendida.Par p = new RocolaOsAprendida.Par { L = Raro(r, -14, m), Tp = Raro(r, -2, m), Lkfs = double.NaN, PicoXp = double.NaN, LRms = double.NaN };
                                if (r.Next(4) != 0) p.Lkfs = Raro(r, -14, m);
                                if (r.Next(3) != 0) p.PicoXp = Raro(r, -2, m);
                                if (r.Next(2) == 0) p.LRms = Raro(r, -14, m);
                                if (modo == 2 && r.Next(2) == 0) { p.Lkfs = p.L; p.PicoXp = p.Tp; }   // diferencias en cero exacto
                                pares.Add(p);
                            }
                            foreach (double[] tc in niveles)
                            {
                                casos++;
                                RocolaOsAprendida vieja = CalculaOrdenando(pares, tc[0], tc[1], 'A', n);
                                RocolaOsAprendida nueva = RocolaOsAprendida.Calcula(pares, tc[0], tc[1], 'A', n);
                                if (Iguales(vieja, nueva)) iguales++;
                                else if (primero == null) primero = "modo " + modo + ", " + n + " medidas, nivel " + D(tc[0]) + ": GNada " + D(vieja.GNada, "R") + " / " + D(nueva.GNada, "R") + ", TpAbs " + D(vieja.TpAbs, "R") + " / " + D(nueva.TpAbs, "R");
                            }
                        }
                Si("la cuenta nueva da lo mismo BIT A BIT que la de antes: " + iguales + " de " + casos + " tablas (de 0 a 118 000 medidas, con empates, +0/-0, NaN, infinitos)" + (primero == null ? "" : "; la primera distinta: " + primero), iguales == casos);
                // el percentil suelto, contra ordenar: muchas listas chicas y raras (todas las posiciones del percentil)
                int pc = 0, pi = 0; double[] apoyo = new double[64];
                Random rr = new Random(5);
                for (int vez = 0; vez < 20000; vez++)
                {
                    int n = 1 + rr.Next(40), modo = rr.Next(5);
                    double[] v = new double[n]; List<double> l = new List<double>(n);
                    for (int i = 0; i < n; i++) { v[i] = Raro(rr, 0, modo == 4 ? 2 : modo); l.Add(v[i]); }
                    double p = rr.NextDouble();
                    pc++; if (Igual(PctOrdenando(l, p), RocolaOsAprendida.Pct(v, n, p, apoyo))) pi++;
                }
                Si("el percentil por seleccion = el de ordenar en " + pi + " de " + pc + " listas chicas y raras", pi == pc);
                // lo que se gana: el tiempo y la memoria de una cuenta con 118 000 medidas (las del bar)
                List<RocolaOsAprendida.Par> grande = new List<RocolaOsAprendida.Par>();
                Random rg = new Random(9);
                for (int i = 0; i < 118000; i++) grande.Add(new RocolaOsAprendida.Par { L = Raro(rg, -12, 1), Tp = Raro(rg, -1, 1), Lkfs = Raro(rg, -12, 1), PicoXp = Raro(rg, -2, 1), LRms = Raro(rg, -12, 1) });
                RocolaOsAprendida.Calcula(grande, -18, -1, 'A', 0); CalculaOrdenando(grande, -18, -1, 'A', 0);
                long b0 = GC.GetAllocatedBytesForCurrentThread(); var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 5; i++) CalculaOrdenando(grande, -18, -1, 'A', 0);
                double msV = sw.Elapsed.TotalMilliseconds / 5; long bV = (GC.GetAllocatedBytesForCurrentThread() - b0) / 5;
                b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
                for (int i = 0; i < 5; i++) RocolaOsAprendida.Calcula(grande, -18, -1, 'A', 0);
                double msN = sw.Elapsed.TotalMilliseconds / 5; long bN = (GC.GetAllocatedBytesForCurrentThread() - b0) / 5;
                Console.WriteLine("      una cuenta con 118 000 medidas: antes " + D(msV, "0.0") + " ms y " + D(bV / 1048576.0, "0.00") + " MB reservados; ahora " + D(msN, "0.0") + " ms y " + D(bN / 1048576.0, "0.000") + " MB");
                Si("la cuenta nueva no reserva memoria grande (" + bN + " bytes)", bN < 4096);
            }
        }
    }
}
