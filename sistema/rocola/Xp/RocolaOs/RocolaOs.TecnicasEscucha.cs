// LA PRUEBA QUE EL DUENO ESCUCHA, de las tecnicas 3, 23 y 25 (TEA): `rocola-xp --escucha-tecnicas-a ...`, hecha como `--escucha-noche` (RocolaOs.NocheForma.cs): un trozo de
// una cancion por la cadena B REAL (el modo billar, con los ajustes del bar: rocola_os.txt y rocola_config.txt en ROCOLA_DATOS, el ecualizador del billar, el nivel
// de -24; DE DIA, sin el modo noche), con cada tecnica apagada o encendida, a un WAV de coma flotante (de ahi se pasa a MP3 de 192 kbps con ffmpeg). Cada version
// se MIDE con sus propias tecnicas (la medida y la ganancia son las que daria la rocola con la tecnica encendida).
//   --escucha-tecnicas-a llena CARPETA_MP3        anota el TONO de cada cancion de la carpeta en rocola_tono_nuevo.txt (de ROCOLA_DATOS): el promedio de ESA biblioteca es el objetivo
//   --escucha-tecnicas-a elige CARPETA_MP3        para cada cancion, cuanto repone el mono por bandas (la ganancia media y la mayor de las bandas) y cuanto se aparta su tono
//   --escucha-tecnicas-a SALIDA.wav CANCION.mp3 DESDE_S DURA_S BANDERAS     BANDERAS: «base» o una lista separada por comas de mono, zumbido, tono y z60 (z60: poner el
//                                                 zumbido de 60 Hz aunque la medida no lo viera: para la prueba de la 23 con un zumbido sumado a mano; z0: no quitarlo)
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
        internal static void RocolaOsRegistraEscuchaTecnicas() { RocolaOsOrdenes.Si("--escucha-tecnicas-a", RocolaOsEscuchaTecnicas); }

        private static int RocolaOsEscuchaTecnicas(string[] a)
        {
            if (!RocolaOs.Activo) { Console.Error.WriteLine("falta ROCOLA_OS=1"); return 2; }
            if (a.Length >= 2 && a[0] == "llena") return RocolaOsEscuchaLlena(a[1]);
            if (a.Length >= 2 && a[0] == "elige") return RocolaOsEscuchaElige(a[1]);
            if (a.Length < 5) { Console.Error.WriteLine("uso: rocola-xp --escucha-tecnicas-a SALIDA.wav CANCION.mp3 DESDE_S DURA_S BANDERAS|llena DIR|elige DIR   (con ROCOLA_OS=1 y ROCOLA_DATOS)"); return 2; }
            string salida = a[0], ruta = a[1];
            double desde = double.Parse(a[2], CultureInfo.InvariantCulture), dura = double.Parse(a[3], CultureInfo.InvariantCulture);
            string banderas = a[4];
            bool mono = false, zumbido = false, tono = false, z60 = false, z0 = false;
            foreach (string b in banderas.Split(',')) { if (b == "mono") mono = true; else if (b == "zumbido") zumbido = true; else if (b == "tono") tono = true; else if (b == "z60") z60 = true; else if (b == "z0") z0 = true; }
            RocolaOsTecnicas.ForzarMono = mono; RocolaOsTecnicas.ForzarZumbido = zumbido; RocolaOsTecnicas.ForzarTono = tono;
            // lo del bar que es de XP: el ecualizador del dueno del billar
            string cfg = Path.Combine(CarpetaDatos, "rocola_config.txt");
            if (File.Exists(cfg))
                foreach (string l in File.ReadAllLines(cfg)) { string s = l.Trim(); if (s.StartsWith("eq_dueno_billar=")) EqDuenoLee(s.Substring(16), eqDuenoBillar); }
            RocolaOsFicha ficha;
            RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, 'B', z60 ? 60 : 0, null, null, out ficha);
            if (m == null) { Console.Error.WriteLine("no se pudo medir " + ruta); return 3; }
            if (ficha != null) RocolaOsFichas.PonEnMemoria(ficha);
            ficha = RocolaOsFichas.Valida(ruta) ?? ficha;
            IAudioSource s0 = RocolaOsAbreParaMedir(ruta, null, ficha);
            if (s0 == null) { Console.Error.WriteLine("no se pudo abrir " + ruta); return 3; }
            RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = ruta, Tasa = s0.WaveFormat.SampleRate, Medida = m };
            r.CanalMudo = m.CanalMudo; r.Invertido = m.Invertido; r.ContinuaL = m.ContinuaL; r.ContinuaR = m.ContinuaR; r.ZumbidoHz = z60 ? 60 : z0 ? 0 : m.ZumbidoHz;
            r.Mp3 = RocolaOsArreglosDe(ruta);
            if (RocolaOsTecnicas.TonoNuevo) r.TonoDb = RocolaOsTonoPedidoNuevo(ruta);
            int[] eq = (int[])eqDuenoBillar.Clone();
            double dl, dtp, ot;
            RocolaOsDespuesCon(r, eq, m.Tercios, m.TpDb, m.PicosEq, out dl, out dtp, out ot);
            double g = m.Muda ? 0.0 : RocolaOsG(m.Lufs + dl, m.TpDb + dtp);
            r.GananciaDb = g;
            GraveMono.NocheMezcla = 0f; SalaLocal.GravesNocheDb = 0f; RocolaOsPublicaNoche(1f);   // (de dia)
            ISampleProvider x = RocolaOsA441Pon(s0, r, false);
            x = r.Anota(new RocolaOsPiezaEntrada(x, null, false));
            if (r.ZumbidoHz > 0) x = RocolaOsZumbidoPon(x, r.ZumbidoHz);
            x = r.Anota(new RocolaOsArreglosFijos(x, r));
            x = RocolaOsArreglosNuevos(r, x);
            ISampleProvider b2 = RocolaOsCadenaB.Arma(r, x);
            x = b2 ?? r.Anota(new RocolaOsPiezaDePaso(x));
            if (r.TonoDb != null) x = r.Anota(new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r.Tasa)));
            x = r.Anota(new RocolaOsEqDuenoPieza(x, null, true, eq));
            RocolaOsGananciaPieza ga = r.Anota(new RocolaOsGananciaPieza(x, null, g)); ga.ConNoche = true; x = ga;
            int tasa = x.WaveFormat.SampleRate;
            long ini = (long)Math.Round(desde * tasa), largo = (long)Math.Round(dura * tasa);
            float[] pcm = new float[largo * 2];
            float[] bl = new float[8192]; long cuadro = 0; int hechos = 0; int n;
            while ((n = x.Read(bl, 0, bl.Length)) > 0)
            {
                for (int k = 0; k + 1 < n; k += 2, cuadro++) if (cuadro >= ini && hechos < pcm.Length) { pcm[hechos++] = bl[k]; pcm[hechos++] = bl[k + 1]; }
                if (hechos >= pcm.Length) break;
            }
            s0.Dispose();
            using (FileStream fs = File.Create(salida)) EscribeWavFlotante(fs, pcm, hechos, tasa);
            Console.WriteLine("ESCUCHA-TECNICAS " + Path.GetFileName(salida) + " tasa=" + tasa + " muestras=" + (hechos / 2) + " ganancia_db=" + g.ToString("0.00", CultureInfo.InvariantCulture)
                + " medida=" + m.Lufs.ToString("0.0", CultureInfo.InvariantCulture) + "LUFS/" + m.TpDb.ToString("0.0", CultureInfo.InvariantCulture) + "dBTP"
                + " mono=" + (mono ? 1 : 0) + " zumbido=" + (zumbido ? 1 : 0) + " zumbido_hz=" + r.ZumbidoHz + " zumbido_medido=" + m.ZumbidoMedido + " tono=" + (r.TonoDb != null ? EqDuenoTextoF(r.TonoDb) : "no") + " eq_billar=" + EqDuenoTexto(eqDuenoBillar));
            return 0;
        }
        private static string EqDuenoTextoF(float[] v) { string s = ""; for (int i = 0; i < v.Length; i++) s += (i > 0 ? ";" : "") + v[i].ToString("0.0", CultureInfo.InvariantCulture); return s; }

        // el tono de cada cancion de la carpeta (la parte de MP3 abre y lee sin la cadena: solo decodificar)
        private static int RocolaOsEscuchaLlena(string dir)
        {
            int hechas = 0;
            foreach (string ruta in Directory.GetFiles(dir, "*.mp3"))
            {
                if (RocolaOsTonoTabla.Tiene(ruta)) continue;
                long l, c, e; if (!RocolaOsMedidaTabla.Sello(ruta, out l, out c, out e)) continue;
                IAudioSource s = RocolaOsAbreParaMedir(ruta);
                if (s == null) continue;
                try
                {
                    RocolaOsTonoAcum ac = new RocolaOsTonoAcum(s.WaveFormat.SampleRate); float[] b = new float[8192]; int n;
                    while ((n = s.Read(b, 0, b.Length)) > 0) ac.Procesa(b, 0, n);
                    RocolaOsTonoTabla.Guarda(ruta, l, c, e, ac); hechas++;
                }
                finally { s.Dispose(); }
            }
            float[] o = RocolaOsTonoTabla.Objetivo();
            Console.WriteLine("LLENA " + hechas + " canciones; en la tabla " + RocolaOsTonoTabla.Cuantas + "; objetivo " + (o == null ? "no hay" : EqDuenoTextoF(o)));
            return 0;
        }

        // para elegir las canciones de la prueba: cuanto repone el mono por bandas y cuanto se aparta el tono de cada una
        private static int RocolaOsEscuchaElige(string dir)
        {
            foreach (string ruta in Directory.GetFiles(dir, "*.mp3"))
            {
                IAudioSource s = RocolaOsAbreParaMedir(ruta);
                if (s == null || s.WaveFormat.SampleRate != 44100) { if (s != null) s.Dispose(); continue; }
                try
                {
                    int tasa = 44100; float[] b = new float[8192]; List<float> v = new List<float>(); long total = 0; int n;
                    while ((n = s.Read(b, 0, b.Length)) > 0) { total += n / 2; if (total > 20L * tasa && total <= 60L * tasa) for (int i = 0; i < n; i++) v.Add(b[i]); if (total > 60L * tasa) break; }
                    if (v.Count < 20 * tasa) continue;
                    RocolaOsBillar2Params p = new RocolaOsBillar2Params { BajoVirtual = true, MonoBandas = true };
                    RocolaOsBillar2Tramo t = new RocolaOsBillar2Tramo(new RocolaOsEscuchaOrigen(v.ToArray(), tasa), RocolaOsBillar2Diseno.Para(tasa, p), false, null);
                    float[] c = new float[4096]; double suma = 0; int lect = 0, mayor3 = 0;
                    while (t.Read(c, 0, c.Length) > 0) { double mx = t.MonoBandasMaxDb; suma += mx; lect++; if (mx > 2.0) mayor3++; }
                    float[] d = RocolaOsTonoTabla.De(ruta), meta = RocolaOsTonoTabla.Objetivo(); string dif = "?";
                    if (d != null && meta != null)
                    {
                        float[] pedido = RocolaOsTonoPedidoDe(d, meta, 0f);
                        double mxp = 0; if (pedido != null) foreach (float q in pedido) mxp = Math.Max(mxp, Math.Abs(q)); dif = mxp.ToString("0.0", CultureInfo.InvariantCulture);
                    }
                    Console.WriteLine("ELIGE " + Path.GetFileName(ruta) + " mono_max_medio=" + (suma / Math.Max(1, lect)).ToString("0.00", CultureInfo.InvariantCulture) + " bloques_con_mas_de_2dB=" + (100 * mayor3 / Math.Max(1, lect)) + "% tono_mayor_correccion=" + dif);
                }
                finally { s.Dispose(); }
            }
            return 0;
        }
        private sealed class RocolaOsEscuchaOrigen : ISampleProvider
        {
            private readonly float[] d; private int p; private readonly WaveFormat f;
            internal RocolaOsEscuchaOrigen(float[] datos, int tasa) { d = datos; f = WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2); }
            public WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> lp_; public int Read(Span<float> destino) { return Puente.Lee(lp_ ??= Read, destino); }
            public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
        }
    }
}
