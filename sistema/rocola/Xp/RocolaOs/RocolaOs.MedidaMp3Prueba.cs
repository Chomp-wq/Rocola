// LA ORDEN DE PRUEBA DE «EL MP3 AL MAXIMO» (Pruebas/RocolaOs/cadena-nueva/mp3.sh; CADENA_NUEVA_A.md). No hace nada en la rocola:
// `rocola-xp --prueba-medida-mp3 ...` corre aqui y acaba el programa. Cada renglon de resultado empieza por su parte en mayusculas y lleva
// «clave=valor» para que el guion compruebe.
//   ficha MP3...         la medida entera (cadena A) con su ficha: los tramos rotos, los CRC, el enfasis, el mono, el retumbe, el corte, los huecos...
//   suena MP3...         lo que SONARIA: la medida (con su ficha) y luego la cancion por el camino de la reproduccion (la tapa en lo que sale del
//                        descompresor, sin huecos, la cadena A con los arreglos de la ficha) a su ganancia; lo que sale, medido
//   estima MP3...        la estimacion de lo nunca medido (P10): el ReplayGain 2 de un TXXX y el de la etiqueta LAME
//   clave MP3...         la clave del contenido de cada archivo (P11)
//   silencios MP3...     el mapa de silencios, el zumbido y lo util de lo crudo en el renglon (y leidos otra vez, y de un renglon de antes)
//   estimab MP3          la B sin medir (con su A, o con la mediana de B - A) y Spotify con su propia medida de XP
//   tapa                 la tapa con senales inventadas: un seno con un estallido y un hueco mudo (repite lo de antes), uno al principio (a cero)
//   filtros              la respuesta del des-enfasis (frente a la analogica de 50/15 us) y del paso alto de 20 Hz
//   picoreal             el pico real 8x de senos cerca de Nyquist con fases al azar (con 4x se leian hasta 0,56 dB bajos) y lo que cuesta
//   costo MP3            lo que cuesta la primera pasada con la revision y el analisis frente a una pasada sin ellos (ms de procesador por s)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsMedidaMp3Prueba
        {
            private static string N(double v, string f = "0.000") { return double.IsNegativeInfinity(v) ? "-inf" : double.IsNaN(v) ? "nan" : v.ToString(f, CultureInfo.InvariantCulture); }
            internal static int Corre(string[] a)
            {
                try
                {
                    if (a.Length >= 2 && a[0] == "ficha") { for (int i = 1; i < a.Length; i++) Ficha(a[i]); return 0; }
                    if (a.Length >= 2 && a[0] == "suena") { for (int i = 1; i < a.Length; i++) Suena(a[i]); return 0; }
                    if (a.Length >= 2 && a[0] == "estima") { for (int i = 1; i < a.Length; i++) Estima(a[i]); return 0; }
                    if (a.Length >= 2 && a[0] == "clave") { for (int i = 1; i < a.Length; i++) Clave(a[i]); return 0; }
                    if (a.Length >= 2 && a[0] == "silencios") { for (int i = 1; i < a.Length; i++) Silencios(a[i]); return 0; }
                    if (a.Length == 2 && a[0] == "estimab") return EstimaB(a[1]);
                    if (a.Length == 2 && a[0] == "sondas") return Sondas(a[1]);
                    if (a.Length == 1 && a[0] == "tapa") return Tapa();
                    if (a.Length == 1 && a[0] == "filtros") return Filtros();
                    if (a.Length == 1 && a[0] == "picoreal") return PicoReal();
                    if (a.Length == 2 && a[0] == "costo") return Costo(a[1]);
                    if (a.Length == 2 && a[0] == "partes") return Partes(a[1]);
                    if (a.Length >= 2 && a[0] == "perfil") { for (int i = 1; i < a.Length; i++) Perfil(a[i]); return 0; }
                }
                catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
                Console.Error.WriteLine("uso: rocola-xp --prueba-medida-mp3 ficha MP3... | suena MP3... | estima MP3... | clave MP3... | tapa | filtros | picoreal | costo MP3");
                return 2;
            }
            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
            private struct Timespec { public long Seg; public long Nseg; }
            [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")]
            private static extern int ClockGettime(int reloj, out Timespec t);
            private static double CpuMs() { Timespec t; return ClockGettime(3, out t) == 0 ? t.Seg * 1000.0 + t.Nseg / 1e6 : Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency; }
            private static float[] LeeTodo(ISampleProvider s)
            {
                List<float> l = new List<float>(1 << 20);
                float[] b = new float[8192]; int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) for (int i = 0; i < n; i++) l.Add(b[i]);
                return l.ToArray();
            }
            private static RocolaOsMedidaNueva MideArreglo(float[] x, int tasa)
            {
                RocolaOsMedidor m = new RocolaOsMedidor(tasa); m.Procesa(x, 0, x.Length);
                RocolaOsMedidaNueva r = new RocolaOsMedidaNueva(); m.Cierra(r); return r;
            }
            private static string Lin(RocolaOsFicha f)
            {
                if (f == null) return "ficha=no";
                return "tramos=" + f.TramosN + " malos=" + f.CuadrosMalos + " crc_con=" + f.CrcCon + " crc_mal=" + f.CrcMal + " crc_musica=" + f.CrcMusica
                    + " cortada=" + (f.Cortada ? 1 : 0) + " fin=" + f.Fin + " enfasis=" + f.Enfasis + " mono=" + (f.Mono ? 1 : 0) + " lado_db=" + N(f.LadoDb, "0.0")
                    + " sub=" + (f.Subsonico ? 1 : 0) + " sub_db=" + N(f.SubDb, "0.0") + " corte=" + N(f.CorteHz, "0") + " corte_mp3=" + N(f.CorteMp3Hz, "0")
                    + " parpadeo=" + N(f.ParpadeoPct, "0.0") + " huecos_pct=" + N(f.HuecosPct, "0.00") + " huecos_db=" + N(f.HuecosDb, "0.0") + " falso=" + (f.Falso ? 1 : 0)
                    + " preeco=" + (f.PreEco ? 1 : 0) + " kbps=" + f.Kbps + " vbr=" + (f.Vbr ? 1 : 0) + " version=" + f.Version + " tasa=" + f.Tasa + " modos=" + f.Modos
                    + " cod=" + (f.Codificador ?? "-").Replace(' ', '_') + " ajuste=" + (f.Ajuste ?? "-").Replace(' ', '_') + " sin_cortos=" + (f.SinCortos ? 1 : 0)
                    + " sin_marcas=" + (f.SinMarcas ? 1 : 0) + " clave=" + f.Clave + " plr=" + N(f.Plr, "0.0") + " defecto=" + N(f.Defecto, "0.0")
                    + " renglon_campos=" + Campos(f);
            }
            private static int Campos(RocolaOsFicha f) { StringBuilder sb = new StringBuilder(); f.Renglon(sb); RocolaOsFicha g = RocolaOsFicha.DeRenglon(sb.ToString().TrimEnd('\n')); return g == null ? -1 : sb.ToString().TrimEnd('\n').Split('\t').Length; }

            // ---------------- ficha
            private static void Ficha(string ruta)
            {
                double c0 = CpuMs();
                RocolaOsFicha f;
                RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, 'A', 0, null, null, out f);
                double cpu = CpuMs() - c0;
                if (m == null) { Console.WriteLine("FICHA " + Path.GetFileName(ruta) + " fallo=si"); return; }
                Console.WriteLine("FICHA " + Path.GetFileName(ruta) + " lufs=" + N(m.Lufs, "0.00") + " tp=" + N(m.TpDb, "0.00") + " segundos=" + N(m.Segundos, "0.00")
                    + " cpu_ms=" + N(cpu, "0") + " " + Lin(f));
            }

            // ---------------- suena: lo que sonaria por el camino de la reproduccion
            private static void Suena(string ruta)
            {
                RocolaOsFicha f;
                RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, 'A', 0, null, null, out f);
                if (m == null) { Console.WriteLine("SUENA " + Path.GetFileName(ruta) + " fallo=si"); return; }
                double g = RocolaOsG(m.Lufs, m.TpDb);
                RocolaOsFuenteFlotante ff = new RocolaOsFuenteFlotante(ruta, false, false, null, f);
                IAudioSource s = ComoEstereo(ff);
                string como; s = RocolaOsSinHuecos(ruta, s, out como);
                RocolaOsReceta r = new RocolaOsReceta { Cadena = 'A', Ruta = ruta, Tasa = s.WaveFormat.SampleRate, CanalMudo = m.CanalMudo, Invertido = m.Invertido, ContinuaL = m.ContinuaL, ContinuaR = m.ContinuaR };
                r.Mp3 = f != null ? f.Arreglos() : null;
                float[] y;
                try
                {
                    ISampleProvider x = r.Anota(new RocolaOsPiezaEntrada(s, null, false));
                    x = RocolaOsNucleo(r, x, 0);
                    x = r.Anota(new RocolaOsEqDuenoPieza(x, null, false, null));
                    x = r.Anota(new RocolaOsGananciaPieza(x, null, g));
                    y = LeeTodo(x);
                }
                finally { s.Dispose(); }
                RocolaOsMedidaNueva o = MideArreglo(y, r.Tasa);
                string sale = Environment.GetEnvironmentVariable("ROCOLA_CN_SALIDA");
                if (!string.IsNullOrEmpty(sale))
                    using (WaveFileWriter w = new WaveFileWriter(Path.Combine(sale, Path.GetFileNameWithoutExtension(ruta) + ".suena.wav"), WaveFormat.CreateIeeeFloatWaveFormat(r.Tasa, 2))) w.WriteSamples(y, 0, y.Length);
                Console.WriteLine("SUENA " + Path.GetFileName(ruta) + " lufs=" + N(m.Lufs, "0.00") + " tp=" + N(m.TpDb, "0.00") + " g=" + N(g, "0.00")
                    + " sale_lufs=" + N(o.Lufs, "0.00") + " sale_tp=" + N(o.TpDb, "0.00") + " tapados=" + (ff.Tapa != null ? ff.Tapa.Tapados : 0)
                    + " repetidos=" + (ff.Tapa != null ? ff.Tapa.Repetidos : 0) + " a_cero=" + (ff.Tapa != null ? ff.Tapa.ACero : 0) + " piezas=" + Piezas(r) + " " + Lin(f));
            }
            private static string Piezas(RocolaOsReceta r) { StringBuilder sb = new StringBuilder(); foreach (IRocolaOsPieza p in r.Piezas) { if (sb.Length > 0) sb.Append(','); sb.Append(p.GetType().Name.Replace("RocolaOs", "")); } return sb.ToString(); }

            // ---------------- estima y clave
            private static void Estima(string ruta)
            {
                double l, tp; string como;
                bool rg = RocolaOsEstimaEtiqueta(ruta, false, out l, out tp, out como);
                string a = rg ? "rg2=1 rg2_lufs=" + N(l, "0.00") + " rg2_tp=" + N(tp, "0.00") : "rg2=0";
                bool la = RocolaOsEstimaEtiqueta(ruta, true, out l, out tp, out como);
                string b = la ? "lame=1 lame_lufs=" + N(l, "0.00") + " lame_tp=" + N(tp, "0.00") : "lame=0";
                Console.WriteLine("ESTIMA " + Path.GetFileName(ruta) + " " + a + " " + b);
            }
            // ---------------- silencios: el mapa, el zumbido y lo util de lo crudo, en el renglon (fase 2 del borrado de la cadena vieja)
            private static void Silencios(string ruta)
            {
                RocolaOsFicha f;
                RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, 'A', 0, null, null, out f);
                if (m == null) { Console.WriteLine("SILENCIOS " + Path.GetFileName(ruta) + " fallo=si"); return; }
                RocolaOsFichas.PonEnMemoria(f);
                StringBuilder sb = new StringBuilder(); RocolaOsMedidaTabla.Renglon(sb, m);
                string renglon = sb.ToString().TrimEnd('\n');
                string[] c = renglon.Split('\t');
                RocolaOsMedidaNueva v = RocolaOsMedidaTabla.DeRenglon(renglon);
                // un renglon de antes (21 campos): sin mapa y sin el zumbido propio
                RocolaOsMedidaNueva viejo = RocolaOsMedidaTabla.DeRenglon(string.Join("\t", c, 0, 21));
                StringBuilder fb = new StringBuilder(); f.Renglon(fb);
                RocolaOsFicha fv = RocolaOsFicha.DeRenglon(fb.ToString().TrimEnd('\n'));
                string[] fc = fb.ToString().TrimEnd('\n').Split('\t');
                RocolaOsFicha fvieja = RocolaOsFicha.DeRenglon(string.Join("\t", fc, 0, RocolaOsFicha.Campos));
                MapaSilencios mn; bool hay = RocolaOsMapaNuevo(ruta, out mn);
                Console.WriteLine("SILENCIOS " + Path.GetFileName(ruta) + " campos=" + c.Length + " mapa=" + c[21] + " zumbido_medido=" + c[22] + " zumbido=" + c[16] + " utiles=" + c[23]
                    + " lee_mapa=" + (v != null && v.ConSilencios ? RocolaOsMedidaNueva.SilenciosTexto(true, v.Silencios) : "-") + " lee_zumbido=" + (v != null ? v.ZumbidoMedido : -9)
                    + " lee_utiles=" + (v != null ? N(v.InicioUtil, "0.0") + ";" + N(v.FinUtil, "0.0") : "-")
                    + " viejo_mapa=" + (viejo != null && viejo.ConSilencios ? 1 : 0) + " viejo_zumbido=" + (viejo != null ? viejo.ZumbidoMedido : -9)
                    + " ficha_mapa=" + (fv != null && fv.ConSilencios ? RocolaOsMedidaNueva.SilenciosTexto(true, fv.Silencios) : "-") + " ficha_zumbido=" + (fv != null ? fv.ZumbidoHz : -9)
                    + " ficha_vieja_zumbido=" + (fvieja != null ? fvieja.ZumbidoHz : -9) + " ficha_vieja_mapa=" + (fvieja != null && fvieja.ConSilencios ? 1 : 0)
                    + " mapa_nuevo=" + (hay ? RocolaOsMedidaNueva.SilenciosTexto(true, mn) : "-") + " lufs=" + N(m.Lufs, "0.00"));
            }
            // ---------------- estimab: la B sin medir (con su A, o con lo que la B le hace a una media) y Spotify con su propia medida de XP
            private static int EstimaB(string mp3)
            {
                // seis canciones inventadas con las dos medidas: la B 2 dB mas baja y con el pico 0,5 dB mas alto
                for (int i = 0; i < 6; i++)
                {
                    string ruta = "/no/existe/par" + i + ".mp3";
                    RocolaOsMedidaNueva a = new RocolaOsMedidaNueva { Ruta = ruta, Cadena = 'A', Largo = 1000 + i, Escrita = 7, Lufs = -12.0 - i, TpDb = -1.0 - 0.1 * i };
                    RocolaOsMedidaNueva b = new RocolaOsMedidaNueva { Ruta = ruta, Cadena = 'B', Largo = 1000 + i, Escrita = 7, Lufs = a.Lufs - 2.0, TpDb = a.TpDb + 0.5 };
                    RocolaOsMedidaTabla.Pon(a); RocolaOsMedidaTabla.Pon(b);
                }
                double dl, dtp; int n = RocolaOsDiferenciaB(out dl, out dtp);
                Console.WriteLine("ESTIMAB pares=" + n + " dl=" + N(dl, "0.00") + " dtp=" + N(dtp, "0.00"));
                // la B de una cancion sin ninguna medida nueva: la estimacion de lo de XP (aqui -8/+3 supuestos) mas la diferencia
                double l = -8.0, tp = 3.0; string como = "supuesta";
                RocolaOsEstimaParaB(new RocolaOsReceta { Cadena = 'B' }, "/no/existe/sin.mp3", ref l, ref tp, ref como);
                Console.WriteLine("ESTIMAB sin_a lufs=" + N(l, "0.00") + " tp=" + N(tp, "0.00"));
                double la = -8.0, ta = 3.0; string ca = "supuesta";
                RocolaOsEstimaParaB(new RocolaOsReceta { Cadena = 'A' }, "/no/existe/sin.mp3", ref la, ref ta, ref ca);
                Console.WriteLine("ESTIMAB cadena_a lufs=" + N(la, "0.00") + " tp=" + N(ta, "0.00"));
                // la B de una cancion con su medida A (un MP3 de verdad, medido en la A)
                RocolaOsMedidaNueva ma = RocolaOsMideCancion(mp3, 'A', 0, null, null);
                if (ma == null) { Console.WriteLine("ESTIMAB con_a fallo=si"); return 1; }
                RocolaOsMedidaTabla.Pon(ma);
                double lb = -8.0, tb = 3.0; string cb = "supuesta";
                RocolaOsEstimaParaB(new RocolaOsReceta { Cadena = 'B' }, mp3, ref lb, ref tb, ref cb);
                Console.WriteLine("ESTIMAB con_a a_lufs=" + N(ma.Lufs, "0.00") + " a_tp=" + N(ma.TpDb, "0.00") + " lufs=" + N(lb, "0.00") + " tp=" + N(tb, "0.00"));
                // Spotify: la suya en la tabla de XP (por su id) antes que la mediana
                string id = "4uLU6hMCjMI75M1A2tKUQC", uri = "spotify:track:" + id;
                RocolaOsSpotifyNivela.Tabla[id] = new RocolaOsSpotifyNivela.Medida { Lkfs = -9.5f, PicoDb = -0.3f };
                double ls, ts; string cs;
                bool suya = RocolaOsSpotifySuya(new RocolaOsReceta { Cadena = 'A', Ruta = uri }, out ls, out ts, out cs);
                Console.WriteLine("ESTIMAB spotify suya=" + (suya ? 1 : 0) + " lufs=" + N(ls, "0.00") + " tp=" + N(ts, "0.00"));
                bool otra = RocolaOsSpotifySuya(new RocolaOsReceta { Cadena = 'A', Ruta = "spotify:track:0000000000000000000000" }, out ls, out ts, out cs);
                Console.WriteLine("ESTIMAB spotify_otra suya=" + (otra ? 1 : 0));
                bool sb_ = RocolaOsSpotifySuya(new RocolaOsReceta { Cadena = 'B', Ruta = uri }, out ls, out ts, out cs);
                Console.WriteLine("ESTIMAB spotify_b suya=" + (sb_ ? 1 : 0) + " lufs=" + N(ls, "0.00") + " tp=" + N(ts, "0.00"));
                return 0;
            }
            private static void Clave(string ruta)
            {
                RocolaOsInfoMp3 i = RocolaOsInfoMp3.Lee(ruta);
                Console.WriteLine("CLAVE " + Path.GetFileName(ruta) + " clave=" + (i.Clave ?? "-") + " cortada=" + (i.Cortada ? 1 : 0) + " enfasis=" + i.Enfasis
                    + " cod=" + (i.Codificador.Length > 0 ? i.Codificador.Replace(' ', '_') : "-") + " ajuste=" + (i.Ajuste.Length > 0 ? i.Ajuste.Replace(' ', '_') : "-")
                    + " marca=" + (i.Marca ?? "-") + " crc_musica=" + i.RevisaCrcMusica(ruta) + " paso_bajo=" + i.PasoBajoHz);
            }

            // ---------------- la tapa
            private sealed class DeArreglo : ISampleProvider
            {
                private readonly float[] d; private int p; private readonly WaveFormat f;
                internal DeArreglo(float[] datos, int tasa) { d = datos; f = WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2); }
                public WaveFormat WaveFormat { get { return f; } }
                System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
                public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
            }
            private static int Tapa()
            {
                int tasa = 44100, n = tasa * 4;
                float[] x = new float[2 * n];
                for (int i = 0; i < n; i++) { float v = (float)(0.3 * Math.Sin(2 * Math.PI * 440 * i / tasa)); x[2 * i] = v; x[2 * i + 1] = v; }
                float[] limpio = (float[])x.Clone();
                // un estallido de 2 cuadros a 1 s (1e3: lo de un cuadro roto), un hueco mudo de 30 ms a 2 s, y basura en los primeros 2 ms
                long a1 = tasa, z1 = tasa + 2304, a2 = 2 * tasa, z2 = 2 * tasa + 1323, a3 = 0, z3 = 88;
                for (long i = a1; i < z1; i++) { x[2 * i] = 1000f; x[2 * i + 1] = float.NaN; }
                for (long i = a2; i < z2; i++) { x[2 * i] = 0; x[2 * i + 1] = 0; }
                for (long i = a3; i < z3; i++) { x[2 * i] = 0.9f; x[2 * i + 1] = -0.9f; }
                RocolaOsTapa t = new RocolaOsTapa(new List<long> { a3, z3, a1, z1, a2, z2 }, 3 * tasa + 22050, tasa, 2);
                float[] y = (float[])x.Clone();
                for (int o = 0; o < y.Length; o += 1000) t.Aplica(y, o, Math.Min(1000, y.Length - o));
                double pico = 0, salto = 0, cola = 0; bool raro = false;
                for (int i = 0; i < y.Length; i++) { if (!(y[i] >= -1 && y[i] <= 1)) raro = true; pico = Math.Max(pico, Math.Abs(y[i])); }
                for (int i = 2; i < y.Length; i += 2) salto = Math.Max(salto, Math.Abs(y[i] - y[i - 2]));
                for (long i = 3 * tasa + 22050; i < n; i++) cola = Math.Max(cola, Math.Abs(y[2 * i]));
                // el seno de 440 a 0,3 sube como mucho 0,3 * 2 pi 440 / 44100 = 0,019 por muestra: un salto mayor es un chasquido
                double eDentro = 0; int nd = 0;
                for (long i = a1; i < z1; i++) { eDentro += y[2 * i] * y[2 * i]; nd++; }
                double rmsDentro = Math.Sqrt(eDentro / nd);
                Console.WriteLine("TAPA pico=" + N(pico, "0.0000") + " salto_max=" + N(salto, "0.0000") + " raro=" + (raro ? 1 : 0) + " rms_en_el_estallido=" + N(rmsDentro, "0.000")
                    + " cola_tras_el_corte=" + N(cola, "0.0000") + " tapados=" + t.Tapados + " repetidos=" + t.Repetidos + " a_cero=" + t.ACero);
                // y con un salto (como saltar un silencio largo): la posicion nueva, sin lo de antes: el tramo que viene se tapa a cero
                RocolaOsTapa t2 = new RocolaOsTapa(new List<long> { a1, z1 }, -1, tasa, 2);
                float[] y2 = (float[])x.Clone();
                t2.Salta(a1 - 100);
                for (long i = a1 - 100; i < z1 + 1000; i += 500) t2.Aplica(y2, (int)(2 * i), (int)(2 * Math.Min(500, z1 + 1000 - i)));
                double pico2 = 0; for (long i = a1 - 100; i < z1 + 1000; i++) pico2 = Math.Max(pico2, Math.Abs(y2[2 * i]));
                Console.WriteLine("TAPASALTO pico=" + N(pico2, "0.0000") + " a_cero=" + t2.ACero + " repetidos=" + t2.Repetidos);
                return 0;
            }

            // ---------------- los filtros
            private static int Filtros()
            {
                foreach (int tasa in new int[] { 44100, 48000, 32000 })
                {
                    StringBuilder sb = new StringBuilder("FILTROS desenfasis" + tasa);
                    double peor = 0;
                    foreach (double hz in new double[] { 100, 1000, 3183, 5000, 10000, 14000 })
                    {
                        double d = RocolaOsDesEnfasis.Db(tasa, hz);
                        double w = 2 * Math.PI * hz, an = 10 * Math.Log10((1 + Math.Pow(w * RocolaOsDesEnfasis.Tau2, 2)) / (1 + Math.Pow(w * RocolaOsDesEnfasis.Tau1, 2)));
                        sb.Append(" d").Append((int)hz).Append('=').Append(N(d, "0.00")).Append(" a").Append((int)hz).Append('=').Append(N(an, "0.00"));
                        if (hz <= 10000) peor = Math.Max(peor, Math.Abs(d - an));
                    }
                    sb.Append(" peor_hasta_10k=").Append(N(peor, "0.00"));
                    Console.WriteLine(sb.ToString());
                }
                Console.WriteLine("FILTROS subsonico d10=" + N(RocolaOsSubsonico.Db(44100, 10), "0.00") + " d20=" + N(RocolaOsSubsonico.Db(44100, 20), "0.00")
                    + " d30=" + N(RocolaOsSubsonico.Db(44100, 30), "0.00") + " d40=" + N(RocolaOsSubsonico.Db(44100, 40), "0.00") + " d100=" + N(RocolaOsSubsonico.Db(44100, 100), "0.000"));
                return 0;
            }

            // ---------------- el pico real 8x
            private static int PicoReal()
            {
                int tasa = 44100; Random rnd = new Random(3);
                double peor = double.MinValue, alto = double.MinValue;
                // (17 640 Hz = 0,4 de la tasa: sus puntos caen en 10 fases por ciclo con 4x y en 20 con 8x; con la fase pi/2 - pi/10 los picos quedan justo
                // entre dos puntos de 4x, -0,44 dB, y sobre uno de 8x; y los demas, con fases al azar)
                foreach (double hz in new double[] { 17640, 15000, 17000, 19000, 20000 })
                    for (int v = 0; v < 8; v++)
                    {
                        double fase = hz == 17640 ? Math.PI / 2 - Math.PI / 10 - 2 * Math.PI * hz * 441 / tasa : rnd.NextDouble() * 2 * Math.PI;
                        if (hz == 17640 && v > 0) break;
                        int n = tasa; float[] x = new float[2 * n];
                        for (int i = 0; i < n; i++) { double e = i < 441 ? i / 441.0 : i >= n - 441 ? (n - 1 - i) / 441.0 : 1.0; float s = (float)(e * 0.5 * Math.Sin(2 * Math.PI * hz * i / tasa + fase)); x[2 * i] = s; x[2 * i + 1] = s; }
                        RocolaOsMedidaNueva m = MideArreglo(x, tasa);
                        peor = Math.Max(peor, -6.0206 - m.TpDb); alto = Math.Max(alto, m.TpDb + 6.0206);
                    }
                // lo que cuesta medir (ruido rosa, 60 s): ms de procesador por segundo de musica
                float[] r = RocolaOsCadenaNuevaPruebaRosa(tasa, 60);
                double mejor = double.MaxValue;
                for (int k = 0; k < 5; k++) { double c0 = CpuMs(); MideArreglo(r, tasa); mejor = Math.Min(mejor, CpuMs() - c0); }
                Console.WriteLine("PICOREAL sobre=" + RocolaOsMedidor.Sobre + " peor_bajo_db=" + N(peor, "0.000") + " peor_alto_db=" + N(alto, "0.000") + " medidor_ms_por_s=" + N(mejor / 60.0, "0.000"));
                return 0;
            }

            // ---------------- partes: lo que cuesta cada pieza de la ficha (ms de procesador por segundo de musica)
            private static int Partes(string mp3)
            {
                RocolaOsFuenteFlotante f = new RocolaOsFuenteFlotante(mp3, false, false);
                float[] x; int tasa = f.WaveFormat.SampleRate, ch = f.WaveFormat.Channels;
                try { x = LeeTodo(f); } finally { f.Dispose(); }
                double seg = x.Length / (double)ch / tasa, mA = 1e9, mI = 1e9, mR = 1e9, mM = 1e9;
                for (int k = 0; k < 3; k++)
                {
                    double c0 = CpuMs(); RocolaOsAnalisisMp3 an = new RocolaOsAnalisisMp3(tasa, ch); for (int o = 0; o < x.Length; o += 8192) an.Procesa(x, o, Math.Min(8192, x.Length - o)); int g; an.Tramos(out g); mA = Math.Min(mA, CpuMs() - c0);
                    c0 = CpuMs(); RocolaOsInfoMp3 i = RocolaOsInfoMp3.Lee(mp3); i.RevisaCrcMusica(mp3); mI = Math.Min(mI, CpuMs() - c0);
                    c0 = CpuMs(); RocolaOsMedidor me = new RocolaOsMedidor(tasa); float[] y = ch == 2 ? x : null; if (y != null) me.Procesa(y, 0, y.Length); mM = Math.Min(mM, CpuMs() - c0);
                    c0 = CpuMs(); RevisaArchivo(mp3); mR = Math.Min(mR, CpuMs() - c0);
                }
                Console.WriteLine("PARTES " + Path.GetFileName(mp3) + " analisis_ms_por_s=" + N(mA / seg, "0.00") + " info_ms_por_s=" + N(mI / seg, "0.00")
                    + " revision_ms_por_s=" + N(mR / seg, "0.00") + " medidor_ms_por_s=" + N(mM / seg, "0.00") + " sobre=" + RocolaOsMedidor.Sobre);
                return 0;
            }
            private static void RevisaArchivo(string mp3)
            {
                byte[] b = File.ReadAllBytes(mp3); RocolaOsHuecosMp3 l = new RocolaOsHuecosMp3(1) { ConLsf = true };
                int i = 0; if (b.Length > 10 && b[0] == 'I' && b[1] == 'D' && b[2] == '3') i = 10 + ((b[6] & 0x7F) << 21 | (b[7] & 0x7F) << 14 | (b[8] & 0x7F) << 7 | (b[9] & 0x7F));
                byte[] q = new byte[4096]; RocolaOsCuadroMp3 c;
                while (i + 4 <= b.Length) { if (!RocolaOsCuadroMp3.Lee(b, i, b.Length, out c) || i + c.Largo > b.Length) { i++; continue; } Buffer.BlockCopy(b, i, q, 0, c.Largo); l.Cuadro(q, c.Largo, null, false); RocolaOsCrcMp3.CuadroBien(q, c.Largo, c); i += c.Largo; }
            }

            // ---------------- sondas: las del EQ del dueno con AVX (sin AVX2: el A4 y el A10) frente a la escalar, bit a bit, y lo que cuestan
            private static int Sondas(string mp3)
            {
                RocolaOsFuenteFlotante f = new RocolaOsFuenteFlotante(mp3, false, false);
                float[] x; int tasa = f.WaveFormat.SampleRate;
                try { x = LeeTodo(f); } finally { f.Dispose(); }
                double seg = x.Length / 2.0 / tasa, tv = 1e9, te = 1e9;
                float[] pv = null, pe = null;
                for (int k = 0; k < 3; k++)
                {
                    RocolaOsMedidor.SinVectores = false; bool con = RocolaOsMedidor.ConVectores;
                    double c0 = CpuMs(); RocolaOsMedidor m = new RocolaOsMedidor(tasa); for (int o = 0; o < x.Length; o += 8192) m.Procesa(x, o, Math.Min(8192, x.Length - o));
                    RocolaOsMedidaNueva r = new RocolaOsMedidaNueva(); m.Cierra(r); tv = Math.Min(tv, CpuMs() - c0); pv = r.PicosEq;
                    RocolaOsMedidor.SinVectores = true;
                    c0 = CpuMs(); m = new RocolaOsMedidor(tasa); for (int o = 0; o < x.Length; o += 8192) m.Procesa(x, o, Math.Min(8192, x.Length - o));
                    r = new RocolaOsMedidaNueva(); m.Cierra(r); te = Math.Min(te, CpuMs() - c0); pe = r.PicosEq;
                    RocolaOsMedidor.SinVectores = false;
                    if (k == 0) Console.WriteLine("SONDAS avx=" + (System.Runtime.Intrinsics.X86.Avx.IsSupported ? 1 : 0) + " avx2=" + (System.Runtime.Intrinsics.X86.Avx2.IsSupported ? 1 : 0) + " vector256=" + (System.Runtime.Intrinsics.Vector256.IsHardwareAccelerated ? 1 : 0) + " con_vectores=" + (con ? 1 : 0));
                }
                bool iguales = pv != null && pe != null && pv.Length == pe.Length;
                for (int b = 0; iguales && b < pv.Length; b++) if (BitConverter.SingleToInt32Bits(pv[b]) != BitConverter.SingleToInt32Bits(pe[b])) iguales = false;
                Console.WriteLine("SONDAS " + Path.GetFileName(mp3) + " iguales=" + (iguales ? 1 : 0) + " medidor_vectores_ms_por_s=" + N(tv / seg, "0.00") + " medidor_escalar_ms_por_s=" + N(te / seg, "0.00"));
                return 0;
            }
            // ---------------- perfil: donde se va el tiempo de la medida de una cancion (ms de procesador por segundo de musica, la mejor de 3)
            private static double Lee(ISampleProvider s) { float[] b = new float[RocolaOsMideBloque]; long n = 0; int k; while ((k = s.Read(b, 0, b.Length)) > 0) n += k; return n; }
            private static void Perfil(string mp3)
            {
                double dec = 1e9, nuc = 1e9, med = 1e9, pri = 1e9, todo = 1e9, seg = 0;
                for (int v = 0; v < 3; v++)
                {
                    double c0 = CpuMs();
                    IAudioSource s = RocolaOsAbreParaMedir(mp3, null, null); double n = Lee(s); s.Dispose(); dec = Math.Min(dec, CpuMs() - c0); seg = n / 2 / 44100.0;
                    c0 = CpuMs();
                    s = RocolaOsAbreParaMedir(mp3, null, null);
                    RocolaOsReceta r = new RocolaOsReceta { Cadena = 'A', Ruta = mp3, Tasa = s.WaveFormat.SampleRate, Midiendo = true };
                    Lee(RocolaOsNucleo(r, new RocolaOsPiezaEntrada(s, null, true), 0)); s.Dispose(); nuc = Math.Min(nuc, CpuMs() - c0);
                    c0 = CpuMs(); RocolaOsUnaPasada(mp3, 'A', 0, null, true, null, null, null); med = Math.Min(med, CpuMs() - c0);
                    c0 = CpuMs(); RocolaOsMedidaCruda cr = new RocolaOsMedidaCruda { Info = RocolaOsInfoMp3.Lee(mp3) }; RocolaOsMedidaNueva m = RocolaOsUnaPasada(mp3, 'A', 0, null, true, null, new RocolaOsFicha(), cr); RocolaOsArmaFicha(mp3, 0, 0, 0, cr, m); pri = Math.Min(pri, CpuMs() - c0);
                    c0 = CpuMs(); RocolaOsFicha f; RocolaOsMideCancion(mp3, 'A', 0, null, null, out f); todo = Math.Min(todo, CpuMs() - c0);
                }
                seg = Math.Max(1e-3, seg);
                Console.WriteLine("PERFIL " + Path.GetFileName(mp3) + " segundos=" + N(seg, "0.0") + " decodificar=" + N(dec / seg, "0.00") + " cadena=" + N((nuc - dec) / seg, "0.00")
                    + " medidor=" + N((med - nuc) / seg, "0.00") + " ficha=" + N((pri - med) / seg, "0.00") + " todo=" + N(todo / seg, "0.00")
                    + " veces_tiempo_real=" + N(seg * 1000 / todo, "0") + " canciones_por_hora_4min=" + N(3600.0 / (todo / seg * 240 / 1000), "0"));
            }

            // ---------------- costo
            private static int Costo(string mp3)
            {
                double conF = double.MaxValue, sinF = double.MaxValue, seg = 0;
                for (int k = 0; k < 5; k++)
                {
                    double c0 = CpuMs();
                    RocolaOsMedidaCruda cr = new RocolaOsMedidaCruda { Info = RocolaOsInfoMp3.Lee(mp3) };
                    RocolaOsMedidaNueva m = RocolaOsUnaPasada(mp3, 'A', 0, null, true, null, new RocolaOsFicha(), cr);
                    RocolaOsArmaFicha(mp3, 0, 0, 0, cr, m);
                    conF = Math.Min(conF, CpuMs() - c0); seg = m.Segundos;
                    c0 = CpuMs();
                    RocolaOsUnaPasada(mp3, 'A', 0, null, true, null, null, null);
                    sinF = Math.Min(sinF, CpuMs() - c0);
                }
                Console.WriteLine("COSTO " + Path.GetFileName(mp3) + " con_ficha_ms_por_s=" + N(conF / seg, "0.00") + " sin_ficha_ms_por_s=" + N(sinF / seg, "0.00")
                    + " de_mas_ms_por_s=" + N((conF - sinF) / seg, "0.00") + " veces_tiempo_real=" + N(seg * 1000.0 / conF, "0"));
                return 0;
            }
        }
        // (el ruido rosa de la prueba de la cadena nueva, sin depender de su clase privada)
        internal static float[] RocolaOsCadenaNuevaPruebaRosa(int tasa, double seg)
        {
            Random rnd = new Random(7);
            int n = (int)(tasa * seg); float[] x = new float[2 * n];
            for (int ch = 0; ch < 2; ch++)
            {
                double b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0;
                for (int i = 0; i < n; i++)
                {
                    double w = rnd.NextDouble() * 2 - 1;
                    b0 = 0.99886 * b0 + w * 0.0555179; b1 = 0.99332 * b1 + w * 0.0750759; b2 = 0.96900 * b2 + w * 0.1538520;
                    b3 = 0.86650 * b3 + w * 0.3104856; b4 = 0.55000 * b4 + w * 0.5329522; b5 = -0.7616 * b5 - w * 0.0168980;
                    x[2 * i + ch] = (float)(0.05 * (b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362)); b6 = w * 0.115926;
                }
            }
            return x;
        }

#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaMedidaMp3() { RocolaOsOrdenes.Si("--prueba-medida-mp3", RocolaOsMedidaMp3Prueba.Corre); }
    }
}
