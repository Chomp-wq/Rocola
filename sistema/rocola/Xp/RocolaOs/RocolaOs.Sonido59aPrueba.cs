// LAS PRUEBAS DE LA PARTE A DE LOS REVISORES DEL SONIDO (la 59: la medida y los textos). BIEN o MAL por comprobacion; sale con 1 si hay alguna MAL.
//   rocola-xp --prueba-sonido59a                 el puente de la medida (reglas), la hoja con «Golpes sueltos», «Sono mal» y la medida en vivo
//   rocola-xp --prueba-sonido59a CARPETA [N]     ademas, con hasta N canciones .mp3 de la carpeta: se miden con la curva de fabrica y con otras 9, y lo
//                                                puenteado se compara con lo medido de nuevo (sonoridad, pico, ganancia y cuanto pasaria del techo)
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
        internal static void RocolaOsSonido59aRegistra() { RocolaOsOrdenes.ConHilos("--prueba-sonido59a", RocolaOsSonido59a.Corre); }

        private static class RocolaOsSonido59a
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
            private static string N(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
            private static void Pon(string clave, string valor) { if (!RocolaOs.PonAjuste(clave, valor)) throw new InvalidOperationException("no se pudo poner " + clave + "=" + valor); }
            private static readonly string[] Claves = { RocolaOsBillar2.KPasoAlto, RocolaOsBillar2.KInclinacion, RocolaOsBillar2.KClaridadGraves, RocolaOsBillar2.KClaridadAgudos, RocolaOsBillar2.KPunto + "1", RocolaOsBocinasCelular.KCurva, RocolaOsBillar2.KBajo, RocolaOsBillar2.KBajoDb, RocolaOsBillar2.KBajoModo };
            private static void DeFabrica() { foreach (string k in Claves) RocolaOs.PonAjuste(k, ""); }

            internal static int Corre(string[] args)
            {
                RocolaOsMedidaTabla.Carga();
                try
                {
                    DeFabrica();
                    Reglas();
                    MonoVaYViene();
                    Hoja();
                    SonoMal();
                    Vivo();
                    if (args.Length > 0) Canciones(args[0], args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 20);
                }
                finally { DeFabrica(); RocolaOsTecnicas.ForzarMono = null; }
                Console.WriteLine(bien + " bien, " + mal + " mal");
                return mal == 0 ? 0 : 1;
            }

            private static RocolaOsMedidaNueva Inventada(string ruta, string huella)
            {
                float[] t = new float[RocolaOsMedidaNueva.Bandas];
                for (int i = 0; i < t.Length; i++) t[i] = -16f;
                float[] pk = new float[EcualizadorDueno.Bandas];
                for (int i = 0; i < pk.Length; i++) pk[i] = -20f;
                return new RocolaOsMedidaNueva { Ruta = ruta, Cadena = 'B', HuellaB = huella, Segundos = 200, Lufs = -18, TpDb = -6, PicoDb = -6.2, Tercios = t, PicosEq = pk };
            }

            // LA TECNICA 3 encendida y apagada: la medida de antes vuelve a valer sin medir otra vez, tambien despues de cerrar y abrir
            private static void MonoVaYViene()
            {
                string d = RocolaOs.Datos("mono.wav"); File.WriteAllBytes(d, new byte[77]);
                Func<bool, double, RocolaOsMedidaNueva> mide = (mono, lufs) =>
                {
                    RocolaOsTecnicas.ForzarMono = mono; System.Threading.Thread.Sleep(1100);   // (la huella de ahora se guarda un segundo)
                    RocolaOsMedidaNueva m = Inventada(d, RocolaOsCadenaB.HuellaAhora); m.Lufs = lufs; m.Alg = RocolaOsMedidaNueva.Algoritmo;
                    RocolaOsMedidaTabla.Sello(d, out m.Largo, out m.Creada, out m.Escrita); return m;
                };
                Func<bool, RocolaOsMedidaNueva> vale = mono => { RocolaOsTecnicas.ForzarMono = mono; System.Threading.Thread.Sleep(1100); return RocolaOsMedidaTabla.Cruda(d, 'B') is RocolaOsMedidaNueva c && ReferenceEquals(c, RocolaOsMedidaTabla.Valida(d, 'B')) ? c : null; };
                RocolaOsMedidaTabla.Pon(mide(false, -18.0));
                Si("tecnica 3 recien encendida: esa cancion falta por medir", vale(true) == null);
                RocolaOsMedidaTabla.Pon(mide(true, -15.2));
                Si("medida con la tecnica 3: la suya", vale(true) is RocolaOsMedidaNueva a && a.Lufs == -15.2);
                RocolaOsMedidaNueva b = vale(false);
                Si("al apagarla vale otra vez la de antes, al momento (" + (b == null ? "sin medida: iria con la estimacion, mas baja" : N(b.Lufs) + " LUFS") + ")", b != null && b.Lufs == -18.0);
                RocolaOsMedidaTabla.Pon(mide(false, -18.1));
                Si("y si se vuelve a medir, cada una con lo suyo", vale(false) is RocolaOsMedidaNueva e && e.Lufs == -18.1 && vale(true) is RocolaOsMedidaNueva g && g.Lufs == -15.2);
                var t = new System.Collections.Concurrent.ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva>(RocolaOsClaveMedidaIgual.Una);
                int li, nu; long de; bool en, bk; RocolaOsMedidaTabla.CargaTabla(RocolaOsMedidaTabla.Ruta, null, t, null, out li, out de, out nu, out en, out bk);
                RocolaOsMedidaNueva l; t.TryGetValue(new RocolaOsClaveMedida(d, 'B'), out l);
                Si("al leer la tabla otra vez vienen las dos", l != null && l.Lufs == -18.1 && l.Otra != null && l.Otra.Lufs == -15.2 && l.Otra.Otra == null);
                string ra = RocolaOs.Datos("mono.rap"), mo; long by; var or = new List<RocolaOsClaveMedida>(); t.Clear();
                RocolaOsMedidaTabla.CargaTabla(RocolaOsMedidaTabla.Ruta, null, t, or, out li, out de, out nu, out en, out bk);
                bool esc = RocolaOsMedidaTabla.EscribeRapida(ra, RocolaOsMedidaTabla.Ruta, new FileInfo(RocolaOsMedidaTabla.Ruta).Length, t, or, li, null, out by, out mo);
                t.Clear(); or.Clear(); RocolaOsMedidaTabla.CargaTabla(RocolaOsMedidaTabla.Ruta, ra, t, or, out li, out de, out nu, out en, out bk); t.TryGetValue(new RocolaOsClaveMedida(d, 'B'), out l);
                Si("y de la copia rapida tambien (" + (esc ? "leida hasta " + de : "no se escribio: " + mo) + ")", esc && de > 0 && nu == 0 && t.Count == or.Count && l != null && l.Lufs == -18.1 && l.Otra != null && l.Otra.Lufs == -15.2);
                File.Delete(ra); File.WriteAllBytes(d, new byte[78]);
                Si("si cambia el archivo no vale ninguna", vale(false) == null && vale(true) == null);
                RocolaOsTecnicas.ForzarMono = null; File.Delete(d); System.Threading.Thread.Sleep(1100);
            }
            private static void Reglas()
            {
                string h0 = RocolaOsBillar2.Huella();
                Si("la huella de hoy se entiende: paso alto 80, inclinacion -0,75", RocolaOsPuente.Lee(h0) is RocolaOsPuente.Huella l && l.P.PasoAltoHz == 80 && l.P.Inclinacion == -0.75 && l.Cel == null);
                Si("una huella que no se entiende no se puentea", RocolaOsPuente.Lee("sin-piezas") == null && RocolaOsPuente.Lee("piezas") == null && RocolaOsPuente.Lee("b2v1;x;y") == null);
                RocolaOsMedidaNueva m = Inventada("spotify:track:puente1", h0);
                Pon(RocolaOsBillar2.KInclinacion, "-1.25");
                string h1 = RocolaOsBillar2.Huella();
                RocolaOsMedidaNueva p = RocolaOsPuente.Puentea(m, h1);
                Si("inclinacion -1,25: se puentea y baja la sonoridad", p != null && p.Puente && p.Lufs < m.Lufs && p.HuellaB == h1 + RocolaOsPuente.Marca);
                Si("la original no se toca", m.Lufs == -18 && m.HuellaB == h0 && !m.Puente && m.Tercios[0] == -16f);
                double suma = 0; foreach (float v in p.Tercios) suma += Math.Pow(10, v / 10.0);
                double suma0 = 0; foreach (float v in m.Tercios) suma0 += Math.Pow(10, v / 10.0);
                Si("los tercios corregidos suman lo mismo que antes (siguen siendo relativos)", Math.Abs(10 * Math.Log10(suma / suma0)) < 0.01);
                Pon(RocolaOsBillar2.KInclinacion, "-0.25");
                RocolaOsMedidaNueva sube = RocolaOsPuente.Puentea(m, RocolaOsBillar2.Huella());
                Si("si suben los agudos, el pico lleva mas margen (" + N(sube.TpDb - m.TpDb - (sube.Lufs - m.Lufs)) + " dB)", sube.PuenteSobraDb >= RocolaOsPuente.MargenSubeDb - 1e-9 && sube.PuenteSobraDb < 1.0 && Math.Abs(sube.TpCurvaDb - m.TpDb - (sube.Lufs - m.Lufs)) < 1e-6);
                DeFabrica();
                Pon(RocolaOsBillar2.KInclinacion, "-1.5");
                RocolaOsMedidaNueva baja = RocolaOsPuente.Puentea(m, RocolaOsBillar2.Huella());
                Si("si la curva quita, el pico NO baja (sonoridad " + N(baja.Lufs - m.Lufs) + ", pico +" + N(baja.TpDb - m.TpDb) + ")", baja.Lufs < m.Lufs && Math.Abs(baja.TpDb - m.TpDb - RocolaOsPuente.MargenBaseDb) < 1e-6);
                int malas = 0;
                foreach (string mala in new[] { "b2v1;1E+300;-0.75;2;2;-", "b2v1;8;-0.75;2;2;-", "b2v1;-5;-0.75;2;2;-", "b2v1;NaN;-0.75;2;2;-", "b2v1;80;NaN;2;2;-", "b2v1;80;-0.75;20;2;-", "b2v1;80;-0.75;2;2;1;1;1;1E+300;1;1;1;1" })
                    if (RocolaOsPuente.Puentea(Inventada("spotify:track:mala", mala), h0) != null) malas++;
                RocolaOsMedidaNueva sinPico = Inventada("spotify:track:mala2", h0); sinPico.TpDb = double.NaN;
                Si("un renglon danado (huella o pico fuera de sus limites) NO se puentea", malas == 0 && RocolaOsPuente.Puentea(sinPico, RocolaOsBillar2.Huella()) == null);
                DeFabrica();
                Pon(RocolaOsBillar2.KInclinacion, "-1");
                RocolaOsMedidaNueva noche = Inventada("spotify:track:puente2", h0 + RocolaOsMedidaTabla.MarcaNoche);
                RocolaOsMedidaNueva pn = RocolaOsPuente.Puentea(noche, RocolaOsBillar2.Huella());
                Si("la medida de noche de Spotify se puentea y sigue marcada de noche", pn != null && pn.HuellaB.EndsWith(RocolaOsMedidaTabla.MarcaNoche, StringComparison.Ordinal));
                string h2 = RocolaOsBillar2.Huella();
                Si("con el mono por bandas (tecnica 3) NO se puentea", RocolaOsPuente.Puentea(m, h2.Replace(";bv2", ";mb1;bv2")) == null);
                {
                    RocolaOsMedidaNueva igual = RocolaOsPuente.Puentea(Inventada("spotify:track:bajo", h2), h2);
                    bool todos = true;
                    foreach (string otra in new[] { h2.Substring(0, h2.IndexOf(";bv2", StringComparison.Ordinal)), h2.Replace("impares", "pares"), h2.Replace(";-10", ";-6"), h2.Replace(";-10", ";-14") })
                    {
                        RocolaOsMedidaNueva q = RocolaOsPuente.Puentea(Inventada("spotify:track:bajo", h2), otra);
                        todos &= q != null && Math.Abs((q.TpDb - (-6)) - (igual.TpDb - (-6)) - RocolaOsPuente.MargenBajoDb) < 1e-6 && Math.Abs(q.Lufs - igual.Lufs) < 1e-9;
                    }
                    Si("si cambio el bajo virtual (apagado, otro modo u otra mezcla) se puentea con " + N(RocolaOsPuente.MargenBajoDb) + " dB mas de margen", todos);
                    string alto = h2.Replace("b2v1;80;", "b2v1;150;"), altoApagado = alto.Substring(0, alto.IndexOf(";bv2", StringComparison.Ordinal));
                    Func<string, string, double> margen = (de, a) => RocolaOsPuente.Puentea(Inventada("spotify:track:alto", de), a).PuenteSobraDb - RocolaOsPuente.Puentea(Inventada("spotify:track:alto", de), de).PuenteSobraDb;
                    double enc = margen(altoApagado, alto), sub = margen(alto, alto.Replace(";-10", ";-6")), baj = margen(alto, alto.Replace(";-10", ";-14")), apa = margen(alto, altoApagado);
                    Si("paso alto en 150: encender o subir el bajo virtual lleva " + N(enc) + " / " + N(sub) + " dB; bajarlo o apagarlo " + N(baj) + " / " + N(apa),
                        h2.Contains("b2v1;80;") && Math.Abs(enc - RocolaOsPuente.MargenBajoAltoDb) < 1e-6 && Math.Abs(sub - RocolaOsPuente.MargenBajoAltoDb) < 1e-6 && Math.Abs(baj - RocolaOsPuente.MargenBajoDb) < 1e-6 && Math.Abs(apa - RocolaOsPuente.MargenBajoDb) < 1e-6);
                    Si("un bajo virtual fuera de sus limites no se puentea", RocolaOsPuente.Puentea(m, h2.Replace(";-10", ";-40")) == null);
                }
                Si("sin la curva del celular de antes NO se inventa", RocolaOsPuente.Puentea(Inventada("spotify:track:x", h0.Replace(";-;", ";-;cel01234567;")), h2) == null);
                RocolaOsMedidaNueva sinT = Inventada("spotify:track:x", h0); sinT.Tercios = null;
                Si("sin tercios NO se puentea", RocolaOsPuente.Puentea(sinT, h2) == null);

                // en la tabla: se busca y vale, el repaso la sigue contando pendiente, no se escribe
                RocolaOsMedidaTabla.Pon(m);
                System.Threading.Thread.Sleep(1100);   // (la huella de ahora se guarda un segundo)
                RocolaOsMedidaNueva bv = RocolaOsMedidaTabla.Valida(m.Ruta, 'B');
                Si("la tabla da la puente (antes: nada)", bv != null && bv.Puente);
                Si("pero para la cola y el repaso sigue SIN medir", RocolaOsMedidaTabla.Cruda(m.Ruta, 'B') == null);
                Si("una copia de la medida no se lleva su puente", m.Copia().PuenteHecha == null && m.PuenteHecha != null);
                Si("y la puente se reusa (una sola copia por medida y curva)", ReferenceEquals(bv, RocolaOsMedidaTabla.Valida(m.Ruta, 'B')));
                int antes = RocolaOsMedidaTabla.Cuantas;
                string archivo = File.ReadAllText(RocolaOsMedidaTabla.Ruta);
                RocolaOsMedidaTabla.Pon(bv);
                Si("una puente no se escribe en la tabla", RocolaOsMedidaTabla.Cuantas == antes && File.ReadAllText(RocolaOsMedidaTabla.Ruta) == archivo && !archivo.Contains(RocolaOsPuente.Marca));
                Si("la huella puente vale para la estimacion de Spotify y la de la curva vieja no", RocolaOsMedidaTabla.HuellaVale(bv.HuellaB) && !RocolaOsMedidaTabla.HuellaVale(h0));
                RocolaOsMedidaNueva ds = null; foreach (RocolaOsMedidaNueva x in RocolaOsMedidaTabla.DeSpotify('B')) if (x.Ruta == m.Ruta) ds = x;
                Si("la estimacion de Spotify recibe la puenteada", ds != null && ds.Puente);
                string renglon; { System.Text.StringBuilder sb = new System.Text.StringBuilder(); RocolaOsMedidaTabla.Renglon(sb, m); renglon = sb.ToString().TrimEnd('\n'); }
                RocolaOsMedidaNueva leida = RocolaOsMedidaTabla.DeRenglon(renglon);
                Si("el formato de la tabla no cambia y el viejo se lee", leida != null && leida.HuellaB == h0 && !leida.Puente);

                // la curva del celular: se recuerda por su resumen y se puentea con ella
                DeFabrica();
                double[] c = new double[RocolaOsBocinasCurva.Nodos]; for (int i = 0; i < c.Length; i++) c[i] = i > 10 && i < 20 ? -4.0 : 0.0;
                Pon(RocolaOsBocinasCelular.KCurva, RocolaOsBocinasCelular.Texto("2026-12-23", 3, c));
                string hc = RocolaOsBillar2.Huella();
                RocolaOsMedidaNueva conCel = Inventada("spotify:track:puente3", h0);
                RocolaOsMedidaNueva pc = RocolaOsPuente.Puentea(conCel, hc);
                Si("guardar la correccion del celular: se puentea (" + (pc != null ? N(pc.Lufs - conCel.Lufs) + " LU" : "no") + ")", hc.Contains(";cel") && pc != null && pc.Lufs < conCel.Lufs);
                System.Threading.Thread.Sleep(300);
                RocolaOsPuente.Olvida();
                DeFabrica();
                RocolaOsMedidaNueva vuelta = RocolaOsPuente.Puentea(Inventada("spotify:track:puente4", hc), RocolaOsBillar2.Huella());
                Si("y quitarla tambien, con la curva leida de " + RocolaOsPuente.ArchivoCurvas, vuelta != null && vuelta.Lufs > -18);
            }

            private static void Hoja()
            {
                // 20 canciones: 8 caben, 8 les faltan 3 dB (golpes las salva) y 4 les faltan 6 (ni con golpes)
                List<double[]> lp = new List<double[]>();
                for (int i = 0; i < 20; i++) lp.Add(new double[] { -12, -12 + (i < 8 ? 15 : i < 16 ? 19 : 22) });
                RocolaOsTechoNivel.Cuenta sin = RocolaOsTechoNivel.Calcula(lp, -18, -1, 'B'), con = RocolaOsTechoNivel.Calcula(lp, -18, -1, 'B', RocolaOsGolpes.MaxDb);
                Si("sin contar golpes caben 8 de 20 (" + N(sin.CabePct) + " %)", Math.Abs(sin.CabePct - 40) < 0.01);
                Si("contando golpes caben 16 (" + N(con.CabePct) + " %)", Math.Abs(con.CabePct - 80) < 0.01);
                int ns, nc;
                bool os = RocolaOsTechoNivel.OtroNivel(sin, -18, out ns), oc = RocolaOsTechoNivel.OtroNivel(con, -18, out nc);
                Si("sin golpes propone " + ns + "; con golpes " + nc + " (4 dB mas arriba)", os && oc && ns == -23 && nc == -19);
                string tx = RocolaOsTechoNivel.TextoCuantasCaben(con);
                Si("el texto dice que de noche no actua", tx.EndsWith("de noche no actúa.", StringComparison.Ordinal) && !RocolaOsTechoNivel.TextoCuantasCaben(sin).Contains("noche"));
                Console.WriteLine("      " + tx.Replace("\n", " | "));
                Si("solo en modo billar y con la clave puesta", RocolaOsGolpesCuenta('A') == 0 && RocolaOsGolpesCuenta('B') == (RocolaOsGolpes.Puesto ? 4 : 0));
                Si("el nivel que se propone cuenta los golpes en los tres caminos: " + RocolaOsTechoNivel.Propone(con), RocolaOsTechoNivel.Propone(con) == -19 && RocolaOsTechoNivel.Propone(sin) == -23 && RocolaOsTechoNivel.Texto(con).Contains("el nivel -19 LUFS"));
                RocolaOsGolpes.Forzar = false;
                Si("con «Golpes sueltos» apagada, la cuenta de siempre", RocolaOsGolpesCuenta('B') == 0);
                RocolaOsGolpes.Forzar = null;
            }

            private static void SonoMal()
            {
                Func<long, long, string> dice = (r, g) => RocolaOsSonoMal.Resumen(new RocolaOsSonoMal.Ultimos { Canciones = new List<string>(), Redondeadas = r, Golpes = g }, new short[2], 2, 0);
                string s = dice(0, 4410);
                Si("solo golpes: nombra «Golpes sueltos» y no el de la radio", s.Contains("«Golpes sueltos»") && !s.Contains("tipo radio"));
                s = dice(4410, 0);
                Si("solo la tecnica 1: la nombra y no golpes", s.Contains("«Procesamiento tipo radio»") && !s.Contains("Golpes"));
                s = dice(4410, 4410);
                Si("las dos: nombra las dos", s.Contains("Golpes sueltos") && s.Contains("tipo radio"));
                Si("ninguna: «no recorto picos»", dice(0, 0).Contains("no recortó picos"));
            }

            private static void Vivo()
            {
                int a0 = RocolaOsVivo.Version, p0 = RocolaOsBocinasEscucha.Pedidas;
                Si("sin tocar nada se guarda", !RocolaOsMedidaVivoMovida(a0, p0, false));
                RocolaOsBillar2.Precalienta(44100);
                Si("mover un mando del billar (aunque se regrese) no deja guardar", RocolaOsMedidaVivoMovida(a0, p0, false));
                a0 = RocolaOsVivo.Version;
                System.Threading.Interlocked.Increment(ref RocolaOsBocinasEscucha.Pedidas);
                Si("comparar con y sin la correccion no deja guardar", RocolaOsMedidaVivoMovida(a0, p0, false));
                Si("si al empezar ya se comparaba tampoco", RocolaOsMedidaVivoMovida(a0, RocolaOsBocinasEscucha.Pedidas, true));
            }

            private static void Canciones(string carpeta, int max)
            {
                string[] f = Directory.GetFiles(carpeta, "*.mp3"); Array.Sort(f, StringComparer.Ordinal);
                if (f.Length > max) Array.Resize(ref f, max);
                string[][][] cambios = {
                    new[] { new[] { RocolaOsBillar2.KPasoAlto, "100" } }, new[] { new[] { RocolaOsBillar2.KPasoAlto, "60" } },
                    new[] { new[] { RocolaOsBillar2.KInclinacion, "-0.25" } }, new[] { new[] { RocolaOsBillar2.KInclinacion, "-1.25" } },
                    new[] { new[] { RocolaOsBillar2.KClaridadGraves, "0" }, new[] { RocolaOsBillar2.KClaridadAgudos, "0" } },
                    new[] { new[] { RocolaOsBillar2.KClaridadGraves, "4" }, new[] { RocolaOsBillar2.KClaridadAgudos, "3" }, new[] { RocolaOsBillar2.KPasoAlto, "100" }, new[] { RocolaOsBillar2.KInclinacion, "-1" } },
                    new[] { new[] { RocolaOsBillar2.KPunto + "1", "95;92;88;84;82;80;78;74" } },
                    new[] { new[] { RocolaOsBocinasCelular.KCurva, "celular" } },
                    // de aqui en adelante, desde OTRA curva (la de 'desdes'), no desde la de fabrica
                    new[] { new[] { RocolaOsBillar2.KInclinacion, "-1.5" } }, new[] { new[] { RocolaOsBillar2.KInclinacion, "0" } },
                    new[] { new[] { RocolaOsBillar2.KPasoAlto, "50" } }, new string[0][], new string[0][],
                    // EL BAJO VIRTUAL: desde el de fabrica (-10) a -6, -14 y apagado, y de vuelta desde apagado, -6 y -14
                    new[] { new[] { RocolaOsBillar2.KBajoDb, "-6" } }, new[] { new[] { RocolaOsBillar2.KBajoDb, "-14" } }, new[] { new[] { RocolaOsBillar2.KBajo, "0" } },
                    new string[0][], new string[0][], new string[0][],
                    // EL BAJO VIRTUAL CON EL PASO ALTO ARRIBA (desde otra curva, en 'desdes'): encenderlo, subirlo, cambiar su modo; el ultimo, solo el paso alto
                    new[] { new[] { RocolaOsBillar2.KPasoAlto, "110" }, new[] { RocolaOsBillar2.KBajoDb, "-6" } }, new[] { new[] { RocolaOsBillar2.KPasoAlto, "150" }, new[] { RocolaOsBillar2.KBajoDb, "-6" } },
                    new[] { new[] { RocolaOsBillar2.KPasoAlto, "100" }, new[] { RocolaOsBillar2.KBajoDb, "-6" } }, new[] { new[] { RocolaOsBillar2.KPasoAlto, "150" }, new[] { RocolaOsBillar2.KBajoDb, "-6" } },
                    new[] { new[] { RocolaOsBillar2.KPasoAlto, "150" }, new[] { RocolaOsBillar2.KBajoModo, "pares" } }, new[] { new[] { RocolaOsBillar2.KPasoAlto, "150" } } };
                string[] nombres = { "paso alto 100", "paso alto 60", "inclinacion -0,25", "inclinacion -1,25", "sin claridad", "todo junto", "afinacion 1 punto", "correccion del celular",
                    "inclinacion 0 a -1,5", "inclinacion -1,5 a 0", "paso alto 150 a 50", "todo junto a fabrica", "quitar la correccion del celular",
                    "bajo -10 a -6", "bajo -10 a -14", "bajo -10 a apagado", "bajo apagado a -10", "bajo -6 a -10", "bajo -14 a -10",
                    "paso 110, bajo apagado a -6", "paso 150, bajo apagado a -6", "paso 80 a 100, bajo apagado a -6", "paso 150, bajo -10 a -6", "paso 150, bajo impares a pares", "paso alto 80 a 150" };
                double[] cel = new double[RocolaOsBocinasCurva.Nodos];
                for (int i = 0; i < cel.Length; i++) cel[i] = Math.Round(-4.0 * Math.Exp(-Math.Pow((i - 12) / 5.0, 2)) - 2.5 * Math.Exp(-Math.Pow((i - 30) / 4.0, 2)), 1);
                string textoCel = RocolaOsBocinasCelular.Texto("2026-12-23", 3, cel);
                string[][][] desdes = new string[cambios.Length][][];
                desdes[8] = new[] { new[] { RocolaOsBillar2.KInclinacion, "0" } };
                desdes[9] = new[] { new[] { RocolaOsBillar2.KInclinacion, "-1.5" } };
                desdes[10] = new[] { new[] { RocolaOsBillar2.KPasoAlto, "150" } };
                desdes[11] = cambios[5];
                desdes[12] = cambios[7];
                desdes[16] = cambios[15]; desdes[17] = cambios[13]; desdes[18] = cambios[14];
                desdes[19] = new[] { new[] { RocolaOsBillar2.KPasoAlto, "110" }, new[] { RocolaOsBillar2.KBajo, "0" } };
                desdes[20] = new[] { new[] { RocolaOsBillar2.KPasoAlto, "150" }, new[] { RocolaOsBillar2.KBajo, "0" } };
                desdes[21] = cambios[15];
                desdes[22] = cambios[24]; desdes[23] = cambios[24];
                Action<string[][]> poner = l => { DeFabrica(); if (l != null) foreach (string[] kv in l) Pon(kv[0], kv[1] == "celular" ? textoCel : kv[1]); System.Threading.Thread.Sleep(1100); };
                // lo medido «de antes», una vez por cada curva de partida
                Dictionary<string, RocolaOsMedidaNueva[]> medidas = new Dictionary<string, RocolaOsMedidaNueva[]>();
                Func<string[][], RocolaOsMedidaNueva[]> deAntes = l =>
                {
                    poner(l);
                    string h = RocolaOsBillar2.Huella();
                    RocolaOsMedidaNueva[] v;
                    if (medidas.TryGetValue(h, out v)) return v;
                    v = new RocolaOsMedidaNueva[f.Length];
                    for (int i = 0; i < f.Length; i++)
                    {
                        v[i] = RocolaOsUnaPasada(f[i], 'B', 0, null, false, null);
                        if (v[i] != null) { v[i].Ruta = f[i]; v[i].Cadena = 'B'; v[i].HuellaB = h; }
                    }
                    return medidas[h] = v;
                };
                int[][] eqs = { new int[10], new[] { -10, -9, -9, -6, -4, -1, 2, 4, 4, 0 } };
                double[][] niveles = { new[] { -18.0, -1.0 }, new[] { -24.0, -8.0 } };
                double faltaAlto = 0, lAlto = 0, peorL = 0, peorLejos = 0, peorG = 0, peorGA = 0, peorSube = 0, peorSubeLejos = 0, peorPasa = -99, pasaBueno = -99, peorBajoL = 0, peorBajoG = 0, peorBajoPasa = -99;
                for (int k = 0; k < cambios.Length; k++)
                {
                    RocolaOsMedidaNueva[] viejas = deAntes(desdes[k]);
                    poner(cambios[k]);
                    string h1 = RocolaOsBillar2.Huella();
                    double l0 = 0, l1 = 0, p0 = 0, p1 = 0, g0 = 0, g1 = 0, c0 = 0, c1 = 0, sinL0 = 0, sinL1 = 0, pasa = -99;
                    bool primero = true; int n = 0;
                    for (int i = 0; i < f.Length; i++)
                    {
                        if (viejas[i] == null || viejas[i].Muda) continue;
                        RocolaOsMedidaNueva nueva = RocolaOsUnaPasada(f[i], 'B', 0, null, false, null);
                        RocolaOsMedidaNueva p = RocolaOsPuente.Puentea(viejas[i], h1);
                        if (nueva == null || p == null) { Si(nombres[k] + ": " + Path.GetFileName(f[i]) + " se puentea", false); continue; }
                        n++;
                        if (Environment.GetEnvironmentVariable("SOA_DATOS") == "1") Console.WriteLine("DATO;" + k + ";" + i + ";" + N(viejas[i].Lufs) + ";" + N(viejas[i].TpDb) + ";" + N(nueva.Lufs) + ";" + N(nueva.TpDb) + ";" + N(p.Lufs) + ";" + N(p.TpDb));
                        double el = p.Lufs - nueva.Lufs, ep = p.TpDb - nueva.TpDb, sl = viejas[i].Lufs - nueva.Lufs;
                        if (primero) { l0 = l1 = el; p0 = p1 = ep; g0 = 99; g1 = -99; sinL0 = sinL1 = sl; c0 = c1 = nueva.Lufs - viejas[i].Lufs; primero = false; }
                        l0 = Math.Min(l0, el); l1 = Math.Max(l1, el); p0 = Math.Min(p0, ep); p1 = Math.Max(p1, ep);
                        sinL0 = Math.Min(sinL0, sl); sinL1 = Math.Max(sinL1, sl); c0 = Math.Min(c0, nueva.Lufs - viejas[i].Lufs); c1 = Math.Max(c1, nueva.Lufs - viejas[i].Lufs);
                        foreach (int[] eq in eqs)
                        {
                            RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Tasa = 44100 };
                            double dl, dtp, ot, dl2, dtp2;
                            RocolaOsDespuesCon(r, eq, p.Tercios, p.TpDb, p.PicosEq, out dl, out dtp, out ot);
                            RocolaOsDespuesCon(r, eq, nueva.Tercios, nueva.TpDb, nueva.PicosEq, out dl2, out dtp2, out ot);
                            foreach (double[] tc in niveles)
                            {
                                if (Environment.GetEnvironmentVariable("SOA_DATOS") == "1" && tc[0] == -18) Console.WriteLine("EQ;" + k + ";" + Array.IndexOf(eqs, eq) + ";" + N(viejas[i].Lufs) + ";" + N(viejas[i].TpDb) + ";" + N(nueva.Lufs + dl2) + ";" + N(nueva.TpDb + dtp2) + ";" + N(p.Lufs + dl) + ";" + N(p.TpDb + dtp) + ";" + N(p.TpDb));
                                double gp = Math.Min(tc[0] - (p.Lufs + dl), tc[1] - (p.TpDb + dtp)), gn = Math.Min(tc[0] - (nueva.Lufs + dl2), tc[1] - (nueva.TpDb + dtp2));
                                double eg = gp - gn;
                                g0 = Math.Min(g0, eg); g1 = Math.Max(g1, eg);
                                double pico = gp + nueva.TpDb + dtp2 - tc[1];   // cuanto pasa el pico (el que la nueva medida estima) del techo
                                pasa = Math.Max(pasa, pico);
                                pasaBueno = Math.Max(pasaBueno, gn + nueva.TpDb + dtp2 - tc[1]);
                            }
                        }
                    }
                    if (k < 13) peorPasa = Math.Max(peorPasa, pasa);
                    if (k >= 19 && k <= 23) { faltaAlto = Math.Max(faltaAlto, -p0); lAlto = Math.Max(lAlto, -l0); }
                    if (k >= 13 && k < 19) { peorBajoL = Math.Max(peorBajoL, Math.Max(-l0, l1)); peorBajoG = Math.Max(peorBajoG, g1); peorBajoPasa = Math.Max(peorBajoPasa, pasa); }
                    else if (k >= 19) peorBajoPasa = Math.Max(peorBajoPasa, pasa);
                    else if (k < 8) { peorL = Math.Max(peorL, Math.Max(-l0, l1)); peorSube = Math.Max(peorSube, g1); }
                    else { peorLejos = Math.Max(peorLejos, Math.Max(-l0, l1)); peorSubeLejos = Math.Max(peorSubeLejos, g1); }
                    if (nombres[k].StartsWith("afinacion", StringComparison.Ordinal)) peorGA = Math.Max(peorGA, -g0); else peorG = Math.Max(peorG, -g0);
                    Console.WriteLine(nombres[k] + " (" + n + " canciones): la sonoridad cambia de " + N(c0) + " a " + N(c1) + " | error sin puente [" + N(sinL0) + ", " + N(sinL1) + "] | puente: sonoridad [" + N(l0) + ", " + N(l1) + "] pico [" + N(p0) + ", " + N(p1) + "] ganancia [" + N(g0) + ", " + N(g1) + "] | pasa del techo " + N(pasa) + " dB");
                }
                // (la ganancia: lo de MAS esta limitado por el techo; lo de MENOS es el margen de pico, hasta que el repaso mida la cancion de nuevo)
                // (los cambios desde la de fabrica, y aparte los saltos grandes desde otra curva: paso alto de 150 a 50, inclinacion de punta a punta...)
                Si("sonoridad de la puente contra la medida nueva: " + N(peorL) + " dB (tope 0,45: con fragmentos de 30 s la afinacion llega a 0,41)", peorL <= 0.45);
                Si("ganancia de mas contra la de la medida nueva: " + N(peorSube) + " dB (tope 0,35)", peorSube <= 0.35);
                Si("en los saltos grandes: sonoridad " + N(peorLejos) + " dB (tope 0,8), ganancia de mas " + N(peorSubeLejos) + " dB (tope 0,6)", peorLejos <= 0.8 && peorSubeLejos <= 0.6);
                // (lo de menos ya no es un tope: se cambio por cuidar el techo; dura hasta que la cola o el repaso miden la cancion)
                Console.WriteLine("      ganancia de menos, lo peor: " + N(peorG) + " dB; con la afinacion de 8 bandas " + N(peorGA) + " dB");
                Si("bajo virtual (a -6, -14, apagado y de vuelta): sonoridad " + N(peorBajoL) + " dB (tope 0,6: no es lineal), ganancia de mas " + N(peorBajoG) + " (tope 0,6), pasa del techo " + N(peorBajoPasa) + " (tope 0,35 sobre la medida nueva)", peorBajoL <= 0.6 && peorBajoG <= 0.6 && peorBajoPasa <= Math.Max(0.0, pasaBueno) + 0.35);
                Si("bajo virtual con el paso alto arriba: al pico de la puente le faltan " + N(faltaAlto) + " dB (tope 0,05); la sonoridad se queda corta " + N(lAlto) + " dB (tope 1,2: no es lineal)", faltaAlto <= 0.05 && lAlto <= 1.2);
                Si("el techo: la puente pasa " + N(peorPasa) + " dB (con la medida nueva " + N(pasaBueno) + "; tope 0,35)", peorPasa <= Math.Max(0.0, pasaBueno) + 0.35);
            }
        }
    }
}
