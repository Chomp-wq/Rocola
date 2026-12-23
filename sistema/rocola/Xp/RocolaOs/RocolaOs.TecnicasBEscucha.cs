// LA PRUEBA QUE EL DUENO ESCUCHA, de las tecnicas 1, 4 y 5 (TEB): `rocola-xp --escucha-tecnicas-b ...`, hecha como `--escucha-tecnicas-a` (RocolaOs.TecnicasEscucha.cs): un trozo de una cancion por la
// cadena B REAL (el modo billar, con los ajustes del bar: rocola_os.txt y rocola_config.txt en ROCOLA_DATOS, el ecualizador del billar, el nivel de -24; DE DIA, sin el modo noche) y
// por las tecnicas pedidas, a un WAV de coma flotante (de ahi se pasa a MP3 de 192 kbps con ffmpeg). Las tres tecnicas van DESPUES de la medida y la ganancia sale de lo mismo, asi que cada
// version suena al nivel que le da su ganancia fija (la 1 si mueve el nivel, a proposito).
//   --escucha-tecnicas-b elige CARPETA_MP3        para cada cancion: lo dinamica que es, cuanto mas bajita es su intro, y cuanto bajaria la 4 (media y mayor) y la 1 (lo que sube y baja)
//   --escucha-tecnicas-b SALIDA.wav CANCION.mp3 DESDE_S DURA_S BANDERAS     BANDERAS: «base» o una lista separada por comas de r1, r2, r3 (la 1 en su grado), reactivo (la 4), curva (la 5)
//                                                 (la 59) limpio1, limpio2, limpio3 (el grave limpio en poco, medio o mucho), nota=HZ y cuanto=1..3 (la nota que retumba), sinbv (callar el bajo virtual)
//                                                 y vol=-10 (el volumen del dueno que ve la 5 y que se APLICA a lo que sale, como la salida de la rocola: asi el archivo suena tan
//                                                 bajo como sonaria con ese volumen). Ejemplo: «curva,vol=-20» es la 5 con el volumen en -20 dB; «vol=-20» solo es lo mismo sin la 5.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraEscuchaTecnicasB() { RocolaOsOrdenes.Si("--escucha-tecnicas-b", RocolaOsEscuchaTecnicasB); }

        private static int RocolaOsEscuchaTecnicasB(string[] a)
        {
            if (!RocolaOs.Activo) { Console.Error.WriteLine("falta ROCOLA_OS=1"); return 2; }
            RocolaOsGrave.ForzarNoche = false;   // (la 59) siempre «de dia», corra a la hora que corra (tambien «grave»)
            if (a.Length >= 2 && a[0] == "elige") return RocolaOsEscuchaEligeB(a[1]);
            if (a.Length >= 2 && a[0] == "grave") return RocolaOsEscuchaGraveB(a[1]);   // (la 59)
            if (a.Length < 5) { Console.Error.WriteLine("uso: rocola-xp --escucha-tecnicas-b SALIDA.wav CANCION.mp3 DESDE_S DURA_S BANDERAS|elige DIR   (con ROCOLA_OS=1 y ROCOLA_DATOS)"); return 2; }
            string salida = a[0], ruta = a[1];
            double desde = double.Parse(a[2], CultureInfo.InvariantCulture), dura = double.Parse(a[3], CultureInfo.InvariantCulture);
            int radio = 0; bool reactivo = false, curva = false; int? vol = null;
            (bool Limpio, int Grado, int NotaHz, int Cuanto) grave = (false, 0, 0, 0);
            foreach (string b in a[4].Split(','))
            {
                if (b == "r1") radio = 1; else if (b == "r2") radio = 2; else if (b == "r3") radio = 3;
                else if (b == "reactivo") reactivo = true; else if (b == "curva") curva = true;
                else if (b.StartsWith("vol=", StringComparison.Ordinal)) vol = int.Parse(b.Substring(4), CultureInfo.InvariantCulture);
                // (la 59) «el grave»: limpio1..limpio3 (poco, medio, mucho), nota=HZ (la que retumba) y cuanto=1..3
                else if (b.Length == 7 && b.StartsWith("limpio", StringComparison.Ordinal)) { grave.Limpio = true; grave.Grado = b[6] - '1'; }
                else if (b == "sinbv") RocolaOsGrave.ForzarCallaBajo = true;
                else if (b.StartsWith("nota=", StringComparison.Ordinal)) grave.NotaHz = int.Parse(b.Substring(5), CultureInfo.InvariantCulture);
                else if (b.StartsWith("cuanto=", StringComparison.Ordinal)) grave.Cuanto = int.Parse(b.Substring(7), CultureInfo.InvariantCulture) - 1;
            }
            RocolaOsGrave.ForzarLimpio = grave.Limpio; RocolaOsGrave.ForzarGrado = grave.Grado;
            RocolaOsGrave.ForzarNota = grave.NotaHz > 0; RocolaOsGrave.ForzarNotaHz = grave.NotaHz; RocolaOsGrave.ForzarCuanto = grave.Cuanto;
            RocolaOsTecnicasB.ForzarRadio = radio; RocolaOsTecnicasB.ForzarReactivo = reactivo; RocolaOsTecnicasB.ForzarVolumen = curva;
            RocolaOsTecnicasB.ForzarVolumenDb = vol ?? 0;
            string cfg = Path.Combine(CarpetaDatos, "rocola_config.txt");
            if (File.Exists(cfg))
                foreach (string l in File.ReadAllLines(cfg)) { string s = l.Trim(); if (s.StartsWith("eq_dueno_billar=")) EqDuenoLee(s.Substring(16), eqDuenoBillar); }
            RocolaOsFicha ficha;
            RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, 'B', 0, null, null, out ficha);
            if (m == null) { Console.Error.WriteLine("no se pudo medir " + ruta); return 3; }
            if (ficha != null) RocolaOsFichas.PonEnMemoria(ficha);
            ficha = RocolaOsFichas.Valida(ruta) ?? ficha;
            IAudioSource s0 = RocolaOsAbreParaMedir(ruta, null, ficha);
            if (s0 == null) { Console.Error.WriteLine("no se pudo abrir " + ruta); return 3; }
            RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = ruta, Tasa = s0.WaveFormat.SampleRate, Medida = m };
            r.CanalMudo = m.CanalMudo; r.Invertido = m.Invertido; r.ContinuaL = m.ContinuaL; r.ContinuaR = m.ContinuaR; r.ZumbidoHz = m.ZumbidoHz;
            r.Mp3 = RocolaOsArreglosDe(ruta);
            r.GraveTercios = m.Tercios;
            RocolaOsEscuchaTonoB(r, ruta);   // (la 59) con la tecnica 25 (tecnica_tono_parejo_nuevo en rocola_os.txt y su tabla: --escucha-tecnicas tabla)
            int[] eq = (int[])eqDuenoBillar.Clone();
            double dl, dtp, ot;
            RocolaOsDespuesCon(r, eq, m.Tercios, m.TpDb, m.PicosEq, out dl, out dtp, out ot);
            double g = m.Muda ? 0.0 : RocolaOsG(m.Lufs + dl, m.TpDb + dtp);
            r.GananciaDb = g; r.TechoDb = RocolaOsCadenasNuevas.C - (m.TpDb + dtp);
            GraveMono.NocheMezcla = 0f; SalaLocal.GravesNocheDb = 0f; RocolaOsPublicaNoche(1f);   // (de dia)
            ISampleProvider x = RocolaOsA441Pon(s0, r, false);
            x = r.Anota(new RocolaOsPiezaEntrada(x, null, false));
            if (r.ZumbidoHz > 0) x = RocolaOsZumbidoPon(x, r.ZumbidoHz);
            x = r.Anota(new RocolaOsArreglosFijos(x, r));
            x = RocolaOsArreglosNuevos(r, x);
            ISampleProvider b2 = RocolaOsCadenaB.Arma(r, x);
            x = b2 ?? r.Anota(new RocolaOsPiezaDePaso(x));
            if (r.TonoDb != null) x = r.Anota(new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r.Tasa)));
            { RocolaOsGraveLimpio gr = RocolaOsGraveLimpio.Crea(x, r.GraveTercios); if (gr != null) x = r.Anota(gr); }   // (la 59)
            x = r.Anota(new RocolaOsEqDuenoPieza(x, null, true, eq));
            RocolaOsGananciaPieza ga = null;
            x = RocolaOsTecnicasB.Pon(r, x, delegate { if (ga == null) return 1.0; double gg = ga.Ganancia, tt = ga.TopeLin; return tt < gg ? tt : gg; }, RocolaOsTecnicasB.Holgura(r));
            ga = r.Anota(new RocolaOsGananciaPieza(x, null, g)); ga.ConNoche = true; x = ga;
            int tasa = x.WaveFormat.SampleRate;
            long ini = (long)Math.Round(desde * tasa), largo = (long)Math.Round(dura * tasa);
            float aten = vol.HasValue ? (float)Math.Pow(10.0, vol.Value / 20.0) : 1f;   // el volumen del dueno, que la salida aplica DESPUES de la cadena
            float[] pcm = new float[largo * 2];
            float[] bl = new float[8192]; long cuadro = 0; int hechos = 0; int n;
            while ((n = x.Read(bl, 0, bl.Length)) > 0)
            {
                for (int k = 0; k + 1 < n; k += 2, cuadro++) if (cuadro >= ini && hechos < pcm.Length) { pcm[hechos++] = bl[k] * aten; pcm[hechos++] = bl[k + 1] * aten; }
                if (hechos >= pcm.Length) break;
            }
            s0.Dispose();
            using (FileStream fs = File.Create(salida)) EscribeWavFlotante(fs, pcm, hechos, tasa);
            double pico = 0, s2 = 0; for (int i = 0; i < hechos; i += 2) { pico = Math.Max(pico, Math.Abs(pcm[i])); s2 += (double)pcm[i] * pcm[i]; }
            Console.WriteLine("ESCUCHA-TECNICAS-B " + Path.GetFileName(salida) + " grave=" + (RocolaOsGrave.Firma().Length > 0 ? RocolaOsGrave.Firma() : "no") + " baja_estante=" + RocolaOsGrave.BajaEstante(m.Tercios, grave.Grado, r.Tasa).ToString("0.0", CultureInfo.InvariantCulture) + " tasa=" + tasa + " muestras=" + (hechos / 2) + " ganancia_db=" + g.ToString("0.00", CultureInfo.InvariantCulture)
                + " medida=" + m.Lufs.ToString("0.0", CultureInfo.InvariantCulture) + "LUFS/" + m.TpDb.ToString("0.0", CultureInfo.InvariantCulture) + "dBTP"
                + " radio=" + radio + " reactivo=" + (reactivo ? 1 : 0) + " curva=" + (curva ? 1 : 0) + " vol=" + (vol ?? 0)
                + " pico_dbfs=" + (20.0 * Math.Log10(Math.Max(1e-9, pico))).ToString("0.0", CultureInfo.InvariantCulture) + " eficaz_dbfs=" + (10.0 * Math.Log10(Math.Max(1e-18, s2 / Math.Max(1, hechos / 2)))).ToString("0.0", CultureInfo.InvariantCulture));
            return 0;
        }

        // para elegir las canciones de la prueba: lo dinamica que es cada una, su intro y lo que haria la 4 y la 1 en sus primeros 90 s
        // (la 59) lo que le hace «grave limpio» a la ganancia de cada cancion, con el nivel, el techo y el ecualizador de ROCOLA_DATOS
        private static int RocolaOsEscuchaGraveB(string dir)
        {
            string cfg = Path.Combine(CarpetaDatos, "rocola_config.txt");
            if (File.Exists(cfg))
                foreach (string l in File.ReadAllLines(cfg)) { string s = l.Trim(); if (s.StartsWith("eq_dueno_billar=")) EqDuenoLee(s.Substring(16), eqDuenoBillar); }
            int[] eq = (int[])eqDuenoBillar.Clone();
            CultureInfo ci = CultureInfo.InvariantCulture;
            // primero se miden todas: de paso queda su tono (la tecnica 25 pide 30 canciones para tener objetivo)
            var medidas = new List<(string ruta, RocolaOsMedidaNueva m, RocolaOsFicha ficha)>();
            foreach (string ruta in Directory.GetFiles(dir, "*.mp3"))
            {
                RocolaOsFicha fi;
                RocolaOsMedidaNueva mm = RocolaOsMideCancion(ruta, 'B', 0, null, null, out fi);
                if (mm != null && !mm.Muda) medidas.Add((ruta, mm, fi));
            }
            foreach (var (ruta, m, ficha) in medidas)
            {
                RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = ruta, Tasa = 44100 };
                string linea = "GRAVE " + Path.GetFileName(ruta) + "\t" + m.Lufs.ToString("0.00", ci) + "\t" + m.TpDb.ToString("0.00", ci);
                GraveMono.NocheMezcla = 0f; SalaLocal.GravesNocheDb = 0f; RocolaOsPublicaNoche(1f);
                RocolaOsGrave.ForzarLimpio = true; RocolaOsGrave.ForzarNota = false; RocolaOsGrave.ForzarNotaHz = 0;
                RocolaOsEscuchaTonoB(r, ruta);
                float[] pcm = RocolaOsEscuchaSinEstanteB(r, ruta, m, ficha, eq);
                double picoSin = RocolaOsEscuchaPicoB(pcm, r.Tasa, null, 0).pico;
                // y como suena apagado (el tono entero), para comparar lo que de verdad sale
                r.TonoDb = r.TonoEnteroDb;
                var apag = RocolaOsEscuchaPicoB(RocolaOsEscuchaSinEstanteB(r, ruta, m, ficha, eq), r.Tasa, null, 0);
                double gApag = 0;
                for (int g = -1; g < 3; g++)
                {
                    RocolaOsGrave.ForzarLimpio = g >= 0; RocolaOsGrave.ForzarGrado = Math.Max(0, g);
                    r.TonoDb = RocolaOsGrave.SinGrave(r.TonoEnteroDb);
                    double dl, dtp, ot;
                    RocolaOsDespuesCon(r, eq, m.Tercios, m.TpDb, m.PicosEq, out dl, out dtp, out ot);
                    double porNivel = RocolaOsCadenasNuevas.T - (m.Lufs + dl), porTecho = RocolaOsCadenasNuevas.C - (m.TpDb + dtp);
                    linea += "\t" + RocolaOsG(m.Lufs + dl, m.TpDb + dtp).ToString("0.00", ci) + "\t" + (porTecho < porNivel ? 1 : 0) + "\t" + dl.ToString("0.00", ci)
                        + "\t" + (g < 0 ? 0.0 : RocolaOsGrave.BajaEstante(m.Tercios, g, 44100)).ToString("0.00", ci);
                    double ganancia = RocolaOsG(m.Lufs + dl, m.TpDb + dtp);
                    if (g < 0) gApag = ganancia;
                    // MEDIDO en lo que sale: lo que cambia el pico real al poner el estante (contra lo reservado), lo que cambian la sonoridad y el grave de 40 a
                    // 180 Hz frente a apagado, con su ganancia
                    var on = g < 0 ? apag : RocolaOsEscuchaPicoB(pcm, r.Tasa, m.Tercios, g);
                    linea += "\t" + (g < 0 ? 0.0 : on.pico - picoSin).ToString("0.00", ci) + "\t" + (on.lufs + ganancia - apag.lufs - gApag).ToString("0.00", ci)
                        + "\t" + (on.grave + ganancia - apag.grave - gApag).ToString("0.00", ci);
                }
                Console.WriteLine(linea);
            }
            RocolaOsGrave.Suelta();
            return 0;
        }

        private static void RocolaOsEscuchaTonoB(RocolaOsReceta r, string ruta)
        {
            if (!RocolaOsTecnicas.TonoNuevo) return;
            r.TonoEnteroDb = RocolaOsTonoPedidoNuevo(ruta);
            r.TonoDb = RocolaOsGrave.SinGrave(r.TonoEnteroDb);
        }
        // la cancion entera por la cadena B (con su tono y el ecualizador del dueno), sin el estante y sin ganancia
        private static float[] RocolaOsEscuchaSinEstanteB(RocolaOsReceta r, string ruta, RocolaOsMedidaNueva m, RocolaOsFicha ficha, int[] eq)
        {
            IAudioSource s0 = RocolaOsAbreParaMedir(ruta, null, ficha);
            if (s0 == null) return new float[0];
            using (s0)
            {
                RocolaOsReceta r2 = new RocolaOsReceta { Cadena = 'B', Ruta = ruta, Tasa = r.Tasa, Medida = m };
                r2.CanalMudo = m.CanalMudo; r2.Invertido = m.Invertido; r2.ContinuaL = m.ContinuaL; r2.ContinuaR = m.ContinuaR; r2.ZumbidoHz = m.ZumbidoHz; r2.Mp3 = RocolaOsArreglosDe(ruta);
                ISampleProvider x = RocolaOsA441Pon(s0, r2, false);
                x = r2.Anota(new RocolaOsPiezaEntrada(x, null, false));
                if (r2.ZumbidoHz > 0) x = RocolaOsZumbidoPon(x, r2.ZumbidoHz);
                x = r2.Anota(new RocolaOsArreglosFijos(x, r2));
                x = RocolaOsArreglosNuevos(r2, x);
                x = RocolaOsCadenaB.Arma(r2, x) ?? r2.Anota(new RocolaOsPiezaDePaso(x));
                if (r.TonoDb != null) x = r2.Anota(new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r2.Tasa)));
                x = r2.Anota(new RocolaOsEqDuenoPieza(x, null, true, eq));
                var v = new List<float>(); float[] b = new float[8192]; int n;
                while ((n = x.Read(b, 0, b.Length)) > 0) for (int i = 0; i < n; i++) v.Add(b[i]);
                return v.ToArray();
            }
        }
        private static (double pico, double lufs, double grave) RocolaOsEscuchaPicoB(float[] pcm, int tasa, float[] tercios, int grado)
        {
            ISampleProvider x = new RocolaOsEscuchaOrigenB(pcm, tasa);
            if (tercios != null) x = RocolaOsGraveLimpio.Crea(x, tercios) ?? x;
            RocolaOsMedidorVivo v = new RocolaOsMedidorVivo(x);
            RocolaOsBq a1 = RocolaOsBq.PasoAlto(40, 0.7071, tasa), a2 = a1, b1 = RocolaOsBq.PasoBajo(180, 0.7071, tasa), b2 = b1;
            double e = 0;
            float[] b = new float[8192]; int n;
            while ((n = v.Read(b, 0, b.Length)) > 0) for (int i = 0; i < n; i += 2) { double y = b2.Proc(b1.Proc(a2.Proc(a1.Proc(b[i])))); e += y * y; }
            RocolaOsMedidaNueva m = new RocolaOsMedidaNueva(); v.Medidor.Cierra(m);
            return (m.TpDb, m.Lufs, 10.0 * Math.Log10(e + 1e-20));
        }

        private static int RocolaOsEscuchaEligeB(string dir)
        {
            foreach (string ruta in Directory.GetFiles(dir, "*.mp3"))
            {
                IAudioSource s = RocolaOsAbreParaMedir(ruta);
                if (s == null || s.WaveFormat.SampleRate != 44100) { if (s != null) s.Dispose(); continue; }
                try
                {
                    int tasa = 44100; float[] b = new float[8192]; List<float> v = new List<float>(); long total = 0; int n;
                    while ((n = s.Read(b, 0, b.Length)) > 0) { for (int i = 0; i + 1 < n; i += 2) v.Add(0.5f * (b[i] + b[i + 1])); total += n / 2; if (total > 90L * tasa) break; }
                    if (v.Count < 40 * tasa) continue;
                    float[] m = v.ToArray(); float[] e = new float[2 * m.Length]; for (int i = 0; i < m.Length; i++) { e[2 * i] = m[i]; e[2 * i + 1] = m[i]; }
                    // lo dinamica: el nivel de cada 3 s (paso alto de 100 Hz): la diferencia entre el percentil 90 y el 10; la intro: los primeros 10 s frente al resto
                    RocolaOsBq h = RocolaOsBq.PasoAlto(100.0, 0.7071, tasa); int ven = 3 * tasa; List<double> niv = new List<double>(); double acc = 0; int c = 0; double accIntro = 0, accResto = 0; long ci = 0, cr = 0;
                    for (int i = 0; i < m.Length; i++)
                    {
                        double y = h.Proc(m[i]); double q = y * y; acc += q; c++; if (c == ven) { niv.Add(10.0 * Math.Log10(acc / ven + 1e-20)); acc = 0; c = 0; }
                        if (i < 10 * tasa) { accIntro += q; ci++; } else { accResto += q; cr++; }
                    }
                    niv.Sort(); double p10 = niv[(int)(niv.Count * 0.1)], p90 = niv[(int)(niv.Count * 0.9)];
                    double intro = 10.0 * Math.Log10(accIntro / Math.Max(1, ci) + 1e-20) - 10.0 * Math.Log10(accResto / Math.Max(1, cr) + 1e-20);
                    double tt = 10.0 * Math.Log10((accIntro + accResto) / (ci + cr) + 1e-20) + RocolaOsRadio.OffsetLufsDb;
                    RocolaOsReactivoEq re = new RocolaOsReactivoEq(new RocolaOsEscuchaOrigenB(e, tasa)); float[] bb = new float[8192]; while (re.Read(bb, 0, bb.Length) > 0) { }
                    RocolaOsRadio ra = new RocolaOsRadio(new RocolaOsEscuchaOrigenB(e, tasa), 3, () => 1.0, tt, -1.0); while (ra.Read(bb, 0, bb.Length) > 0) { }
                    Console.WriteLine("ELIGE " + Path.GetFileName(ruta) + " dinamica_p90-p10=" + (p90 - p10).ToString("0.0", CultureInfo.InvariantCulture) + "dB intro_vs_resto=" + intro.ToString("0.0", CultureInfo.InvariantCulture)
                        + "dB eq_reactivo_medio=" + re.MediaD3.ToString("0.00", CultureInfo.InvariantCulture) + "/" + re.MediaDS.ToString("0.00", CultureInfo.InvariantCulture) + "dB mayor=" + re.MaxD3.ToString("0.0", CultureInfo.InvariantCulture) + "/" + re.MaxDS.ToString("0.0", CultureInfo.InvariantCulture)
                        + "dB radio_nivel=" + ra.MinNivelDb.ToString("0.0", CultureInfo.InvariantCulture) + ".." + ra.MaxNivelDb.ToString("0.0", CultureInfo.InvariantCulture) + "dB radio_bandas_media=" + ra.MediaBajadaDb(0).ToString("0.00", CultureInfo.InvariantCulture) + "/" + ra.MediaBajadaDb(1).ToString("0.00", CultureInfo.InvariantCulture) + "/" + ra.MediaBajadaDb(2).ToString("0.00", CultureInfo.InvariantCulture)
                        + "dB mayor=" + ra.MaxBajada[0].ToString("0.0", CultureInfo.InvariantCulture) + "/" + ra.MaxBajada[1].ToString("0.0", CultureInfo.InvariantCulture) + "/" + ra.MaxBajada[2].ToString("0.0", CultureInfo.InvariantCulture) + "dB");
                }
                finally { s.Dispose(); }
            }
            return 0;
        }
        private sealed class RocolaOsEscuchaOrigenB : ISampleProvider
        {
            private readonly float[] d; private int p; private readonly WaveFormat f;
            internal RocolaOsEscuchaOrigenB(float[] datos, int tasa) { d = datos; f = WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2); }
            public WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> lp_; public int Read(Span<float> destino) { return Puente.Lee(lp_ ??= Read, destino); }
            public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
        }
    }
}
