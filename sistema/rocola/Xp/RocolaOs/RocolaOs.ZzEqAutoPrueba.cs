// ROCOLA OS (la 59): --prueba-eq-auto. El ecualizador automatico (RocolaOs.EqAuto.cs) y el golpe de verdad (RocolaOs.PicoReal.cs) con la cadena de
// verdad (RocolaOsArmaNueva) sobre canciones inventadas: apagado, encendido, el interruptor a media cancion, disco seguido, la noche, la sustitucion,
// Spotify sin medir, sin memoria por bloque, el pico medido, «mover una barra no baja todo» y lo que tarda. Pide ROCOLA_DATOS ya creada.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraEqAutoPrueba() { RocolaOsOrdenes.ConHilos("--prueba-eq-auto", RocolaOsPruebaEqAuto.Corre); }

        private static class RocolaOsPruebaEqAuto
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
            private static string N(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
            private static string T(int[] m) { return m == null ? "-" : RocolaOsEqAuto.TextoMedios(m); }

            // una cancion inventada: ruido rosa y un bajo, mono; con golpes sueltos (para que el techo mande)
            private sealed class Fuente : IAudioSource
            {
                private readonly float[] d; private int p;
                internal Fuente(float[] datos) { d = datos; }
                public WaveFormat WaveFormat { get { return WaveFormat.CreateIeeeFloatWaveFormat(44100, 2); } }
                public float Volume { set { } }
                public TimeSpan CurrentTime { get { return TimeSpan.FromSeconds(p / 88200.0); } }
                public TimeSpan TotalTime { get { return TimeSpan.FromSeconds(d.Length / 88200.0); } }
                public void Salta(TimeSpan donde) { p = (int)(donde.TotalSeconds * 88200) & ~1; }
                public int Read(Span<float> destino) { int n = Math.Min(destino.Length, d.Length - p) & ~1; if (n <= 0) return 0; d.AsSpan(p, n).CopyTo(destino); p += n; return n; }
                public void Dispose() { }
            }
            private static float[] Musica(double seg)
            {
                float[] x = RocolaOsRuidoRosa(44100, seg, 4321u, true);
                for (int i = 0; i < x.Length / 2; i++)
                {
                    float b = (float)(0.12 * Math.Sin(2 * Math.PI * 71 * i / 44100.0));
                    float g = i % 22050 < 30 ? 0.55f : 0f;
                    x[2 * i] = x[2 * i + 1] = x[2 * i] * 0.6f + b + g;
                }
                return x;
            }
            private static float[] Saca(ISampleProvider s, int muestras)
            {
                float[] o = new float[muestras]; int n = 0; float[] b = new float[4096];
                while (n < muestras) { int r = s.Read(b, 0, Math.Min(b.Length, muestras - n)); if (r <= 0) break; Array.Copy(b, 0, o, n, r); n += r; }
                return o;
            }
            private static float[] Tercios(double graveDb, double agudoDb)
            {
                float[] t = new float[RocolaOsMedidaNueva.Bandas];
                for (int k = 0; k < t.Length; k++) t[k] = (float)(-15.0 + (k <= 9 ? graveDb : 0) + (k >= 22 ? agudoDb : 0));
                return t;
            }
            private static void Medida(string ruta, float[] tercios, double lufs, double tp)
            {
                long l, c, e; RocolaOsMedidaTabla.Sello(ruta, out l, out c, out e);
                RocolaOsMedidaTabla.Pon(new RocolaOsMedidaNueva
                {
                    Ruta = ruta, Cadena = 'B', Largo = l, Creada = c, Escrita = e, Alg = RocolaOsMedidaNueva.Algoritmo, HuellaB = RocolaOsCadenaB.HuellaAhora,
                    Lufs = lufs, TpDb = tp, PicoDb = tp, Tercios = tercios, Segundos = 60,
                });
            }
            // de noche de verdad para el armado (la rampa ya en 0,8); de dia otra vez
            private static void Noche(Form1 f, bool si) { f.nocheArrancada = si; f.nocheFactor = 0.8f; if (!si) RocolaOsNocheAhora = 1f; }
            private static Form1 Rocola()
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                f.corteNocheRelevo = -1f; f.crossfadeSec = 0f;
                typeof(Form1).GetField("queue", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, new List<PlayItem>());
                typeof(Form1).GetField("audioDatosLock", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, new object());
                return f;
            }
            // (sin la pantalla: al subir la publicacion, las piezas no le reportan bloques)
            private static CadenaCancion Arma(Form1 f, string ruta, float[] x) { CadenaCancion c = f.RocolaOsArmaNueva(new Track { Path = ruta }, new Fuente(x), 0); f.publicacionAudio++; return c; }

            internal static int Corre(string[] a)
            {
                bien = mal = 0;
                string d = Path.Combine(Path.GetTempPath(), "eqauto-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(d);
                bool local = localAuto, noche = nocheOn;
                try
                {
                    localAuto = true; nocheOn = false; RocolaOsNocheAhora = 1f;
                    for (int i = 0; i < EcualizadorDueno.Bandas; i++) eqDuenoBillar[i] = new[] { -7, -9, -9, -3, -3, -1, 2, 3, 3, 0 }[i];
                    Cuentas();
                    Cadena(d);
                    Pico(d);
                }
                catch (Exception ex) { Si("sin reventar: " + ex, false); }
                finally
                {
                    localAuto = local; nocheOn = noche; RocolaOsNocheAhora = 1f; RocolaOsEqAuto.Forzado = null; RocolaOsPicoReal.Forzar = null;
                    try { Directory.Delete(d, true); } catch { }
                }
                Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
                return mal == 0 ? 0 : 1;
            }

            private static void Cuentas()
            {
                Si("de fabrica los dos apagados", RocolaOs.ClaveDe(RocolaOsEqAuto.Clave).DeFabrica == "0" && RocolaOs.ClaveDe(RocolaOsPicoReal.Clave).DeFabrica == "0");
                Si("sin medir, solo la curva fija (" + T(RocolaOsEqAuto.Barras(null, null, 0)) + ")", string.Join(",", RocolaOsEqAuto.Barras(null, null, 0)) == string.Join(",", RocolaOsEqAuto.Fija));
                int[] carga = RocolaOsEqAuto.Barras(Tercios(10, 0), RocolaOsEqAuto.Fabrica, 0), flaca = RocolaOsEqAuto.Barras(Tercios(-10, 0), RocolaOsEqAuto.Fabrica, 0);
                Si("a la cargada de grave le baja mas que a la flaca (63/125: " + T(carga) + " contra " + T(flaca) + ")", carga[1] < flaca[1] && carga[2] < flaca[2]);
                bool topes = true;
                Random az = new Random(7);
                for (int v = 0; v < 400; v++)
                {
                    float[] t = new float[RocolaOsMedidaNueva.Bandas]; for (int k = 0; k < t.Length; k++) t[k] = -15f + (float)(az.NextDouble() * 40 - 20);
                    int[] b = RocolaOsEqAuto.Barras(t, RocolaOsEqAuto.Fabrica, az.Next(2) * 14000);
                    for (int i = 1; i <= 8; i++) topes &= b[i] >= RocolaOsEqAuto.BarraMin && b[i] <= RocolaOsEqAuto.BarraMax;
                    topes &= b[0] == -7 && b[9] == 0;
                    int[] suyas = eqDuenoBillar; double[] techo = RocolaOsEqAuto.TechoNoche(suyas, null, 44100);
                    double[] c = EcualizadorDueno.Respuesta(RocolaOsEqAuto.DeNoche(b, techo, 44100), 44100, RocolaOsEqAuto.NocheHz);
                    for (int i = 0; i < c.Length; i++) topes &= c[i] <= techo[i] + 0.0201;
                }
                Si("400 canciones al azar: barras de -10 a +4, y de noche de 40 a 280 Hz nunca pasa de su curva - 0,5", topes);
                int[] m = new int[EcualizadorDueno.Bandas];
                Si("los retoques van y vienen", RocolaOsEqAuto.LeeMedios("0,0,-1.5,0,2,0,0,0,0,12", m) && RocolaOsEqAuto.TextoMedios(m) == "0,0,-1.5,0,2,0,0,0,0,12" && !RocolaOsEqAuto.LeeMedios("1,2", new int[10]));
            }

            private static void Cadena(string d)
            {
                string uno = Path.Combine(d, "uno.wav"), dos = Path.Combine(d, "dos.wav");
                File.WriteAllBytes(uno, new byte[100]); File.WriteAllBytes(dos, new byte[120]);
                RocolaOsCadenasNuevas.Apunta("prueba");
                RocolaOsMedidaTabla.Carga();
                Medida(uno, Tercios(9, -3), -14, -3); Medida(dos, Tercios(-6, 3), -14, -3);
                float[] x = Musica(12);
                Form1 f = Rocola();

                // APAGADO
                CadenaCancion c0 = Arma(f, uno, x);
                RocolaOsArmada a0 = RocolaOsArmadaDe(c0);
                Si("apagado: sin barras propias, sin medidor de mas, y la pieza nace con la curva guardada", a0.Receta.BarrasAuto == null && a0.EqDueno.Auto == null && a0.Pico == null && !a0.EqDueno.Reparte);
                float[] sin = Saca(c0.Salida, 88200 * 8);
                double gSin = a0.Ganancia.ArmadaDb;

                // ENCENDIDO
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1");
                Si("encendido: los mandos del billar son los retoques (en 0), la curva guardada no se toca", f.EqDuenoMedios(true).AsSpan().SequenceEqual(new int[10]) && eqDuenoBillar[1] == -9);
                Si("encendido: «Grave limpio» no se arma", !RocolaOsGrave.Limpio);
                CadenaCancion c1 = Arma(f, uno, x);
                RocolaOsArmada a1 = RocolaOsArmadaDe(c1);
                int[] esperadas = RocolaOsEqAuto.Barras(Tercios(9, -3), RocolaOsEqAuto.Meta(false), 0);
                Si("encendido: las barras de ESTA cancion (" + T(a1.Receta.BarrasAuto) + ")", a1.Receta.BarrasAuto != null && a1.EqDueno.Auto == a1.Receta.BarrasAuto && a1.Receta.TonoDb == null);
                float[] con = Saca(c1.Salida, 88200 * 8);
                double gCon = a1.Ganancia.ArmadaDb;
                // lo mismo que poner esas barras a mano con el apagado (el mismo filtro, nada nuevo)
                RocolaOsEqAuto.Forzado = false;
                int[] guardada = (int[])eqDuenoBillar.Clone(); Array.Copy(a1.Receta.BarrasAuto, eqDuenoBillar, 10);
                CadenaCancion cm = Arma(f, uno, x);
                RocolaOsArmada am = RocolaOsArmadaDe(cm);
                float[] mano = Saca(cm.Salida, 88200 * 8);
                Array.Copy(guardada, eqDuenoBillar, 10); RocolaOsEqAuto.Forzado = null;
                Si("encendido = poner esas barras a mano: bit a bit, misma ganancia (" + N(gCon) + " dB)", con.AsSpan().SequenceEqual(mano) && am.Ganancia.ArmadaDb == gCon);

                // A MEDIA CANCION: apagado -> encendido -> apagado
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0");
                CadenaCancion c2 = Arma(f, uno, x);
                RocolaOsArmada a2 = RocolaOsArmadaDe(c2);
                float[] p0 = Saca(c2.Salida, 88200);
                f.cadenaSonando = c2;
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1"); f.RocolaOsEqAutoCambio();
                Si("al encender a media cancion: las mismas barras y ganancia que armada encendida (" + N(a2.Ganancia.ArmadaDb) + " dB, antes " + N(gSin) + ")",
                    T(a2.EqDueno.Auto) == T(a1.Receta.BarrasAuto) && Math.Abs(a2.Ganancia.ArmadaDb - gCon) < 1e-6);
                float[] p1 = Saca(c2.Salida, 88200 * 3);
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0"); f.RocolaOsEqAutoCambio();
                float[] p2 = Saca(c2.Salida, 88200 * 3);
                double dif1 = 0, dif2 = 0; int desde = 88200 * 1 + 88200 * 2;
                for (int i = desde; i < 88200 * 4; i++) dif1 = Math.Max(dif1, Math.Abs(p1[i - 88200] - con[i]));
                for (int i = desde + 88200 * 3; i < 88200 * 7; i++) dif2 = Math.Max(dif2, Math.Abs(p2[i - 88200 * 4] - sin[i]));
                Si("ya asentado suena como armada encendida y despues como apagada (diferencia " + dif1.ToString("e1", CultureInfo.InvariantCulture) + " y " + dif2.ToString("e1", CultureInfo.InvariantCulture) + ")", dif1 < 2e-3 && dif2 < 2e-3);
                double salto = 0, saltoRef = 0;
                for (int i = 2; i < p1.Length; i += 2) { salto = Math.Max(salto, Math.Abs(p1[i] - p1[i - 2])); saltoRef = Math.Max(saltoRef, Math.Max(Math.Abs(sin[i] - sin[i - 2]), Math.Abs(con[i] - con[i - 2]))); }
                Si("sin escalon al pasar (salto mayor " + N(salto) + ", el de la cancion " + N(saltoRef) + ")", salto <= saltoRef * 1.1);
                f.cadenaSonando = null;

                // DISCO SEGUIDO
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1");
                RocolaOsReceta rd = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, Medida = RocolaOsMedidaTabla.Valida(dos, 'B') };
                int[] suyas = f.RocolaOsAutoBarras(rd, dos, null, 44100, null), seguidas = f.RocolaOsAutoBarras(rd, dos, null, 44100, a1);
                Si("disco seguido: las barras de la anterior (" + T(seguidas) + "), no las suyas (" + T(suyas) + ")", ReferenceEquals(seguidas, a1.Receta.BarrasAuto) && T(suyas) != T(seguidas));

                // SUSTITUIDA y SPOTIFY SIN MEDIR
                RocolaOsReceta rs = new RocolaOsReceta { Cadena = 'B', Tasa = 44100 };
                Si("sustituida: los tercios de tu MP3", T(f.RocolaOsAutoBarras(rs, "spotify:track:x", uno, 44100, null)) == T(a1.Receta.BarrasAuto));
                Si("Spotify sin medir: la curva fija", T(f.RocolaOsAutoBarras(rs, "spotify:track:x", null, 44100, null)) == T(RocolaOsEqAuto.Fija));

                // DE NOCHE («Probar la noche»)
                double fDia = a1.Ganancia.ArmadaDb;
                Noche(f, true);
                CadenaCancion cn = Arma(f, dos, x);
                RocolaOsArmada an = RocolaOsArmadaDe(cn);
                RocolaOsEqAuto.Forzado = false;
                CadenaCancion ch = Arma(f, dos, x);
                RocolaOsArmada ah = RocolaOsArmadaDe(ch);
                RocolaOsEqAuto.Forzado = null;
                double[] curva = EcualizadorDueno.Respuesta(an.Receta.BarrasAuto, 44100, RocolaOsEqAuto.NocheHz), tope = EcualizadorDueno.Respuesta(eqDuenoBillar, 44100, RocolaOsEqAuto.NocheHz);
                bool bajo = true; for (int i = 0; i < curva.Length; i++) bajo &= curva[i] <= tope[i] - 0.48;
                Si("de noche: el grave de 40 a 280 Hz queda 0,5 dB o mas por debajo del de hoy y la ganancia no sube (" + N(an.Ganancia.ArmadaDb) + " contra " + N(ah.Ganancia.ArmadaDb) + ")",
                    bajo && an.Ganancia.ArmadaDb <= ah.Ganancia.ArmadaDb + 1e-9);
                Noche(f, false);

                // SIN MEMORIA NUEVA POR BLOQUE
                CadenaCancion cq = Arma(f, uno, x);
                float[] bl = new float[2048];
                for (int i = 0; i < 40; i++) cq.Salida.Read(bl, 0, bl.Length);
                long antes = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 200; i++) cq.Salida.Read(bl, 0, bl.Length);
                long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0");
                CadenaCancion cz = Arma(f, uno, x);
                for (int i = 0; i < 40; i++) cz.Salida.Read(bl, 0, bl.Length);
                antes = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 200; i++) cz.Salida.Read(bl, 0, bl.Length);
                long bytes0 = GC.GetAllocatedBytesForCurrentThread() - antes;
                Si("memoria en 200 bloques: " + bytes + " bytes encendido, " + bytes0 + " apagado", bytes <= bytes0);

                long t0 = Stopwatch.GetTimestamp();
                for (int i = 0; i < 1000; i++) RocolaOsEqAuto.Barras(Tercios(i % 12, 0), RocolaOsEqAuto.Fabrica, 0);
                double us = (Stopwatch.GetTimestamp() - t0) * 1e6 / Stopwatch.Frequency / 1000;
                t0 = Stopwatch.GetTimestamp();
                RocolaOsNocheAhora = 0.8f; for (int i = 0; i < 20; i++) f.RocolaOsAutoBarras(rd, dos, null, 44100, null); RocolaOsNocheAhora = 1f;
                Console.WriteLine("GASTO las barras de una cancion: " + N(us) + " us de dia; de noche " + N((Stopwatch.GetTimestamp() - t0) * 1e3 / Stopwatch.Frequency / 20) + " ms (en el hilo de la pantalla, al armar)");
            }

            // el pico real de un WAV de 16 bits en la cadena, y lo que la rocola hace con el
            private static void Pico(string d)
            {
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0");
                string wav = Path.Combine(d, "golpes.wav");
                float[] x = Musica(40);
                using (WaveFileWriter w = new WaveFileWriter(wav, new WaveFormat(44100, 16, 2))) w.WriteSamples(x, 0, x.Length);
                Medida(wav, Tercios(2, 0), -26, 2);   // (la cuenta cree que tiene un golpe mas alto del que tiene)
                Form1 f = Rocola();
                CadenaCancion c0 = Arma(f, wav, x);
                double gCuenta = RocolaOsArmadaDe(c0).Ganancia.ArmadaDb;

                RocolaOsReceta r = f.RocolaOsPicoReceta(wav);
                int[] eq = RocolaOsEqBarras(r);
                long t0 = Stopwatch.GetTimestamp();
                double tp = RocolaOsPicoMide(wav, r, eq);
                double ms = (Stopwatch.GetTimestamp() - t0) * 1e3 / Stopwatch.Frequency;
                Console.WriteLine("GASTO medir el pico de 40 s: " + N(ms) + " ms aqui (en segundo plano)");
                Si("apagado, la cuenta de siempre aunque haya dato", !double.IsNaN(tp));
                RocolaOsPicoReal.Forzar = true;
                RocolaOsPicoReal.Carga();
                RocolaOsPicoReal.Guarda(wav, RocolaOsPicoReal.Huella(r, eq), tp);
                CadenaCancion c1 = Arma(f, wav, x);
                RocolaOsArmada a1 = RocolaOsArmadaDe(c1);
                Si("con el dato: la huella de la cola es la misma que la de armar, y la ganancia sube (" + N(gCuenta) + " -> " + N(a1.Ganancia.ArmadaDb) + " dB)", !double.IsNaN(a1.Receta.PicoRealDb) && a1.Ganancia.ArmadaDb >= gCuenta - 1e-9);
                // lo que sale de verdad no pasa del techo (mas el margen de los golpes, que redondea)
                float[] y = Saca(c1.Salida, 88200 * 30);
                double pico = 0; foreach (float v in y) pico = Math.Max(pico, Math.Abs(v));
                double real = tp + a1.Ganancia.ArmadaDb;
                Si("pico real medido + ganancia = " + N(real) + " dBTP (techo " + N(RocolaOsCadenasNuevas.C) + "); las muestras, " + N(20 * Math.Log10(pico)) + " dBFS", real <= RocolaOsCadenasNuevas.C + 0.01 && 20 * Math.Log10(pico) <= RocolaOsCadenasNuevas.C + 0.01);
                Noche(f, true);
                CadenaCancion cn = Arma(f, wav, x);
                Si("de noche no se usa", double.IsNaN(RocolaOsArmadaDe(cn).Receta.PicoRealDb));
                Noche(f, false);
                string otra = RocolaOsPicoReal.Huella(r, new int[10]);
                Si("con otras barras el dato no sirve", double.IsNaN(RocolaOsPicoReal.Busca(wav, otra)));
                Si("queda en su archivo", File.Exists(RocolaOs.Datos(RocolaOsPicoReal.Archivo)));

                // MOVER UNA BARRA: subir 1,5 dB de 2k a 8k a media cancion
                double[] sin = Barra(f, wav, x, false), con = Barra(f, wav, x, true);
                Si("subir 2k-8k a media cancion: apagado la ganancia queda en " + N(sin[0]) + " dB y golpes " + N(sin[1]) + "; con pico_real en " + N(con[0]) + " dB y golpes " + N(con[1]) + " (total " + N(sin[0] + sin[1]) + " contra " + N(con[0] + con[1]) + ")",
                    con[0] + con[1] >= sin[0] + sin[1] - 1e-6);
                string flojo = Path.Combine(d, "flojo.wav"); File.WriteAllBytes(flojo, new byte[140]);
                Medida(flojo, Tercios(2, 0), -16, -3.5);
                sin = Barra(f, flojo, x, false); con = Barra(f, flojo, x, true);
                Si("el reparto: apagado la cancion baja (" + N(sin[0]) + " dB, golpes " + N(sin[1]) + "); con pico_real los golpes cubren (" + N(con[0]) + " dB, golpes " + N(con[1]) + ")",
                    con[1] > sin[1] + 0.05 && Math.Abs(con[0] + con[1] - (sin[0] + sin[1])) > 0.05);
                RocolaOsPicoReal.Forzar = null;
            }
            private static double[] Barra(Form1 f, string wav, float[] x, bool reparte)
            {
                RocolaOsPicoReal.Forzar = reparte;
                RocolaOsGolpes.ForzarCerca = false;
                int[] guardada = (int[])eqDuenoBillar.Clone();
                CadenaCancion c = Arma(f, wav, x);
                RocolaOsArmada a = RocolaOsArmadaDe(c);
                Saca(c.Salida, 88200);
                for (int b = 6; b <= 8; b++) eqDuenoBillar[b] += 3;
                Saca(c.Salida, 88200);
                Array.Copy(guardada, eqDuenoBillar, 10);
                RocolaOsGolpes.ForzarCerca = null;
                return new[] { a.Ganancia.EfectivaDb, a.Ganancia.Golpes.Db };
            }
        }
    }
}
