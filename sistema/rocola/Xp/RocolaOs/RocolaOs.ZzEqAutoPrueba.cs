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
        internal static void RocolaOsRegistraEqAutoPrueba() { RocolaOsOrdenes.ConHilos("--prueba-eq-auto", RocolaOsPruebaEqAuto.Corre); RocolaOsOrdenes.ConHilos("--prueba-eq-auto-huella", RocolaOsPruebaEqAuto.Huella); RocolaOsOrdenes.ConHilos("--prueba-eq-auto-cuesta", RocolaOsPruebaEqAuto.Cuesta); }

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
            private static void Medida(string ruta, float[] tercios, double lufs, double tp, float[] picos = null)
            {
                long l, c, e; RocolaOsMedidaTabla.Sello(ruta, out l, out c, out e);
                RocolaOsMedidaTabla.Pon(new RocolaOsMedidaNueva
                {
                    Ruta = ruta, Cadena = 'B', Largo = l, Creada = c, Escrita = e, Alg = RocolaOsMedidaNueva.Algoritmo, HuellaB = RocolaOsCadenaB.HuellaAhora,
                    Lufs = lufs, TpDb = tp, PicoDb = tp, PicosEq = picos, Tercios = tercios, Segundos = 60,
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
                    Rampa();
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
                Si("de fabrica: el automatico encendido y el golpe de verdad apagado", RocolaOs.ClaveDe(RocolaOsEqAuto.Clave).DeFabrica == "1" && RocolaOs.ClaveDe(RocolaOsPicoReal.Clave).DeFabrica == "0");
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
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0");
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

                Fallas(f, d, x, uno, dos);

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

            // lo que encontro la revision (23-12-2026)
            private static double[] Curva(RocolaOsArmada a) { return EcualizadorDueno.Respuesta(RocolaOsEqBarras(a.Receta), 44100, RocolaOsEqAuto.NocheHz); }
            // ninguna frecuencia de 40 a 280 Hz pasa de la de hoy (sus barras guardadas; las canciones de la prueba no tienen tono) - 0,5 dB
            private static bool BajoHoy(RocolaOsArmada a)
            {
                double[] c = Curva(a), h = EcualizadorDueno.Respuesta(eqDuenoBillar, 44100, RocolaOsEqAuto.NocheHz);
                for (int i = 0; i < c.Length; i++) if (c[i] > h[i] - 0.48) return false;
                return true;
            }
            private static double Vol(RocolaOsArmada a) { return a.Ganancia.ArmadaDb; }
            // la que entra sin pausa detras de 'ant' (como el relevo del mismo disco)
            private static CadenaCancion Detras(Form1 f, CadenaCancion ant, string ruta, float[] x)
            {
                f.cadenaSonando = ant; f.corteNocheRelevo = 0f;
                try { return Arma(f, ruta, x); } finally { f.corteNocheRelevo = -1f; f.cadenaSonando = null; }
            }
            // lo que suena de verdad: la ganancia con su tope y los golpes
            private static double Total(RocolaOsArmada a) { return a.Ganancia.EfectivaDb + a.Ganancia.Golpes.Db; }
            // 145 discos de tres al azar (medidas inventadas con semilla fija; o las de una tabla, la ruta en ROCOLA_EQAUTO_TABLA): suena la segunda, la tercera
            // esta preparada, y se enciende o se apaga el automatico. El salto de la union no puede quedar mayor que antes de tocarlo
            private static void Saltos(Form1 f, string d, float[] x)
            {
                Random az = new Random(60); List<string> r = new List<string>();
                string tabla = Environment.GetEnvironmentVariable("ROCOLA_EQAUTO_TABLA");
                if (tabla != null)
                    foreach (string l in File.ReadLines(tabla))
                    {
                        RocolaOsMedidaNueva m = l.StartsWith("B\t", StringComparison.Ordinal) ? RocolaOsMedidaTabla.DeRenglon(l) : null;
                        if (m == null || m.Muda) continue;
                        string p = Path.Combine(d, "s" + r.Count + ".wav"); File.WriteAllBytes(p, new byte[100 + r.Count]); Medida(p, m.Tercios, m.Lufs, m.TpDb, m.PicosEq); r.Add(p);
                    }
                else
                    for (int i = 0; i < 60; i++)
                    {
                        float[] t = new float[RocolaOsMedidaNueva.Bandas]; double g = az.NextDouble() * 24 - 12, a = az.NextDouble() * 16 - 8;
                        for (int k = 0; k < t.Length; k++) t[k] = (float)(-15 + g * Math.Max(0, 1 - k / 10.0) + a * Math.Max(0, (k - 17) / 12.0) + az.NextDouble() * 6 - 3);
                        double lufs = -24 + az.NextDouble() * 12; string p = Path.Combine(d, "s" + i + ".wav"); File.WriteAllBytes(p, new byte[100 + i]);
                        Medida(p, t, lufs, Math.Min(1.0, lufs + 9 + az.NextDouble() * 9)); r.Add(p);
                    }
                foreach (bool enciende in new[] { true, false })
                {
                    int peores = 0, bajan = 0; double antes = 0, ahora = 0, masBaja = 0; bool barras = true, vuelve = true;
                    for (int v = 0; v < 145; v++)
                    {
                        RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, enciende ? "0" : "1");
                        CadenaCancion c1 = Arma(f, r[az.Next(r.Count)], x), c2 = Detras(f, c1, r[az.Next(r.Count)], x), c3 = Detras(f, c2, r[az.Next(r.Count)], x);
                        RocolaOsArmada a2 = RocolaOsArmadaDe(c2), a3 = RocolaOsArmadaDe(c3);
                        if (!a2.Seguida || !a3.Seguida) continue;
                        Saca(c2.Salida, 8820); Saca(c3.Salida, 8820);
                        double t2 = Total(a2), t3 = Total(a3), s0 = t2 - t3;
                        f.cadenaSonando = c2; f.cadenaPreparada = c3;
                        RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, enciende ? "1" : "0"); f.RocolaOsEqAutoCambio();
                        Saca(c2.Salida, 44100); Saca(c3.Salida, 44100);
                        double s1 = Total(a2) - Total(a3);
                        if (Math.Abs(s1) > Math.Abs(s0) + 0.1) peores++;
                        if (Total(a2) < t2 - 0.1) { bajan++; masBaja = Math.Max(masBaja, t2 - Total(a2)); }
                        antes = Math.Max(antes, Math.Abs(s0)); ahora = Math.Max(ahora, Math.Abs(s1));
                        barras &= T(a2.Receta.BarrasAuto) == T(a3.Receta.BarrasAuto);
                        RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, enciende ? "0" : "1"); f.RocolaOsEqAutoCambio();
                        Saca(c2.Salida, 44100); Saca(c3.Salida, 44100);
                        vuelve &= Math.Abs(Total(a2) - t2) < 0.02 && Math.Abs(Total(a3) - t3) < 0.02;
                        f.cadenaSonando = f.cadenaPreparada = null;
                    }
                    Si((enciende ? "ENCENDER" : "APAGAR") + " con la siguiente preparada en 145 discos seguidos de " + r.Count + " canciones: el salto de la union crece en " + peores + " (el peor, de " + N(antes) + " a " + N(ahora) + " dB); la que suena baja en " + bajan + " (como mucho " + N(masBaja) + " dB)", peores == 0);
                    Si("y las barras de la union son las mismas, y al regresarlo cada una vuelve a su volumen", barras && vuelve);
                }
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1");
            }
            // MOVER SEIS BARRAS 4 dB DE GOLPE: lo que se oye aparte del tono (se le quita el tono de 1 kHz con un corte exacto), sobre el tono
            private static void Rampa()
            {
                int n = 44100 * 3; double w = 2 * Math.PI * 1000 / 44100; float[] x = new float[2 * n];
                for (int i = 0; i < n; i++) x[2 * i] = x[2 * i + 1] = (float)(0.25 * Math.Sin(w * i));
                double[] sale = new double[2]; double ahora = RocolaOsEqDuenoPieza.RampaSeg, quieto = 0, fin = 0;
                for (int v = 0; v < 2; v++)
                {
                RocolaOsEqDuenoPieza.RampaSeg = v == 0 ? EcualizadorDueno.RampaSeg : ahora;   // (la de antes y la de ahora)
                int[] van = { -7, -9, -9, -3, -3, -1, 2, 3, 3, 0 };
                RocolaOsEqDuenoPieza e = new RocolaOsEqDuenoPieza(new FuenteS(x), null, true, van) { Pide = () => van };
                float[] y0 = Saca(e, 2 * 44100);
                van = (int[])van.Clone(); foreach (int b in new[] { 0, 1, 2, 7, 8, 9 }) van[b] += 8;
                float[] y1 = Saca(e, 2 * 88200);
                Func<float[], int, int, double> resto = (y, de, a) => { double m = 0; for (int i = Math.Max(2, de); i < a; i++) m = Math.Max(m, Math.Abs(y[2 * i] - 2 * Math.Cos(w) * y[2 * i - 2] + y[2 * i - 4])); return 20 * Math.Log10(m / 0.25); };
                quieto = resto(y0, 22050, 44100); sale[v] = resto(y1, 0, 88200); fin = resto(y1, 66150, 88200);
                }
                RocolaOsEqDuenoPieza.RampaSeg = ahora;
                Si("mover seis barras 4 dB de golpe: lo que se oye aparte del tono, " + N(sale[1]) + " dB (con la rampa de antes " + N(sale[0]) + "; quieto " + N(quieto) + ", ya asentado " + N(fin) + ")", sale[1] < sale[0] - 10 && fin < -120);
            }
            private sealed class FuenteS : ISampleProvider
            {
                private readonly float[] d; private int p; internal FuenteS(float[] datos) { d = datos; }
                public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
                public int Read(Span<float> o) { int n = Math.Min(o.Length, d.Length - p); d.AsSpan(p, n).CopyTo(o); p += n; return n; }
            }
            private static void Fallas(Form1 f, string d, float[] x, string uno, string dos)
            {
                // 'uno' cargada de grave (le baja mucho), 'dos' flaca (le sube): de flaca a cargada es el caso malo
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1"); Noche(f, false);
                CadenaCancion a = Arma(f, dos, x);
                Noche(f, true);
                CadenaCancion b = Detras(f, a, uno, x);
                RocolaOsArmada ab = RocolaOsArmadaDe(b);
                Si("disco seguido de dia a noche: la que entra de noche no pasa de hoy aunque herede las barras de la flaca (" + T(ab.Receta.BarrasAuto) + " / " + T(RocolaOsArmadaDe(a).Receta.BarrasAuto) + ")",
                    ab.Seguida && BajoHoy(ab));
                Noche(f, false);
                CadenaCancion a2 = Arma(f, dos, x), b2 = Detras(f, a2, uno, x);
                Si("disco seguido de flaca a cargada de dia: las mismas barras y la misma ganancia o menos (techo)",
                    T(RocolaOsArmadaDe(b2).Receta.BarrasAuto) == T(RocolaOsArmadaDe(a2).Receta.BarrasAuto) && Vol(RocolaOsArmadaDe(b2)) <= Vol(RocolaOsArmadaDe(a2)) + 1e-6);

                // LA NOCHE ENTRA DE GOLPE con dos armadas de dia
                f.cadenaSonando = a2; f.cadenaPreparada = b2;
                double va = Vol(RocolaOsArmadaDe(a2)), vb = Vol(RocolaOsArmadaDe(b2));
                Noche(f, true); RocolaOsNocheAhora = 0.8f; f.RocolaOsEqAutoLatido();
                Si("la noche entra de golpe: las dos se rehacen sin pasar de hoy y sin subir (" + N(va) + " -> " + N(Vol(RocolaOsArmadaDe(a2))) + ", " + N(vb) + " -> " + N(Vol(RocolaOsArmadaDe(b2))) + ")",
                    BajoHoy(RocolaOsArmadaDe(a2)) && BajoHoy(RocolaOsArmadaDe(b2)) && Vol(RocolaOsArmadaDe(a2)) <= va + 1e-9 && Vol(RocolaOsArmadaDe(b2)) <= vb + 1e-9);
                Noche(f, false); f.RocolaOsEqAutoLatido();
                Si("y al salir de golpe vuelven como estaban", Math.Abs(Vol(RocolaOsArmadaDe(a2)) - va) < 1e-6 && Math.Abs(Vol(RocolaOsArmadaDe(b2)) - vb) < 1e-6);

                // SIN EL AUTOMATICO y con la 25: la noche que entra rehace el tramo del tono en la que ya suena
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0"); RocolaOsTecnicas.ForzarTono = true; f.RocolaOsEqAutoLatido();
                int ver = RocolaOsVivo.Version; Noche(f, true); RocolaOsNocheAhora = 0.8f; f.RocolaOsEqAutoLatido();
                Si("sin el automatico, al entrar la noche se rehacen los tramos (la 25 deja de subir grave)", RocolaOsVivo.Version != ver && RocolaOsGrave.DeNoche);
                Noche(f, false); f.RocolaOsEqAutoLatido(); RocolaOsTecnicas.ForzarTono = null; RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1");

                // INTERRUPTOR EN DISCO SEGUIDO (la segunda suena, la tercera preparada)
                CadenaCancion c1 = Arma(f, uno, x), c2 = Detras(f, c1, dos, x), c3 = Detras(f, c2, uno, x);
                f.cadenaSonando = c2; f.cadenaPreparada = c3;
                double v2 = Vol(RocolaOsArmadaDe(c2)), v3 = Vol(RocolaOsArmadaDe(c3)), t2 = Total(RocolaOsArmadaDe(c2));
                string b0 = T(RocolaOsArmadaDe(c2).Receta.BarrasAuto);
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0"); f.RocolaOsEqAutoCambio();
                Si("apagado en disco seguido: la que suena conserva el volumen que heredo, con sus golpes (" + N(t2) + " -> " + N(Total(RocolaOsArmadaDe(c2))) + ") y la preparada no sube (" + N(Total(RocolaOsArmadaDe(c3))) + ")",
                    Math.Abs(Total(RocolaOsArmadaDe(c2)) - t2) < 1e-6 && Total(RocolaOsArmadaDe(c3)) <= t2 + 1e-6 && Vol(RocolaOsArmadaDe(c3)) <= Vol(RocolaOsArmadaDe(c2)) + 1e-6);
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1"); f.RocolaOsEqAutoCambio();
                Si("y al volver a encender, las mismas barras y ganancias de antes", T(RocolaOsArmadaDe(c2).Receta.BarrasAuto) == b0 && T(RocolaOsArmadaDe(c3).Receta.BarrasAuto) == b0
                    && Math.Abs(Vol(RocolaOsArmadaDe(c2)) - v2) < 1e-6 && Math.Abs(Vol(RocolaOsArmadaDe(c3)) - v3) < 1e-6);
                // encender a media cancion una que entro apagada en disco seguido
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0");
                c1 = Arma(f, uno, x); c2 = Detras(f, c1, dos, x); c3 = Detras(f, c2, uno, x);
                f.cadenaSonando = c2; f.cadenaPreparada = c3; v2 = Vol(RocolaOsArmadaDe(c2));
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1"); f.RocolaOsEqAutoCambio();
                Si("encendido en disco seguido: la union sigue con las mismas barras, la que suena a su volumen", Math.Abs(Vol(RocolaOsArmadaDe(c2)) - v2) < 1e-6
                    && T(RocolaOsArmadaDe(c2).Receta.BarrasAuto) == T(RocolaOsArmadaDe(c3).Receta.BarrasAuto) && Vol(RocolaOsArmadaDe(c3)) <= Vol(RocolaOsArmadaDe(c2)) + 1e-6);

                Saltos(f, d, x);

                // LA TECNICA 1 recorta con la ganancia de ahora
                RocolaOsArmada r2 = RocolaOsArmadaDe(c2);
                Si("la tecnica 1 usa la ganancia de ahora", Math.Abs(20 * Math.Log10(r2.Ganancia.Ahora) - r2.Ganancia.ArmadaDb) < 1e-4);
                f.cadenaSonando = null; f.cadenaPreparada = null;

                // GRAVE LIMPIO encendido: de noche se sigue armando, y encima de el las barras quedan 0,5 dB bajo las suyas
                RocolaOs.PonAjuste(RocolaOsGrave.KLimpio, "1");
                Noche(f, true);
                CadenaCancion g1 = Arma(f, uno, x);
                Si("de noche con «Grave limpio»: su estante se sigue armando y las barras no pasan de las suyas", RocolaOsGrave.Limpio && BajoHoy(RocolaOsArmadaDe(g1)));
                RocolaOs.PonAjuste(RocolaOsGrave.KLimpio, "0"); Noche(f, false);

                // DATOS ROTOS: la curva fija, por la cadena B
                string fija = T(RocolaOsEqAuto.Fija);
                float[] mal = Tercios(5, 0); mal[6] = float.NaN; float[] mal2 = Tercios(5, 0); mal2[14] = float.PositiveInfinity;
                bool rotos = T(RocolaOsEqAuto.Barras(mal, null, 0)) == fija && T(RocolaOsEqAuto.Barras(mal2, null, 0)) == fija;
                string roto = Path.Combine(d, "roto.wav"); File.WriteAllBytes(roto, new byte[150]); Medida(roto, mal, -14, -3);
                CadenaCancion r = f.RocolaOsCadenaNueva(new Track { Path = roto }, new Fuente(x), false, 0); f.publicacionAudio++;
                RocolaOsArmada ar = RocolaOsArmadaDe(r);
                Si("un tercio roto: la curva fija, con la cadena B (no el respaldo)", rotos && !ar.Respaldo && T(ar.Receta.BarrasAuto) == fija && double.IsFinite(Vol(ar)));
                RocolaOs.PonAjuste(RocolaOsEqAuto.KMeta, "-12,-6,-8,-8,-9.9,-11.5,-14.5,1e30");
                Si("una meta rara no se usa", RocolaOsEqAuto.Meta(false)[7] == RocolaOsEqAuto.Fabrica[7]);
                RocolaOs.PonAjuste(RocolaOsEqAuto.KMeta, "");

                // LOS RETOQUES no se borran al mover el sonido normal con el modo billar apagado
                RocolaOs.PonAjuste(RocolaOsEqAuto.KRetoques, "0,0,0,0,0,0,0,1,0,0");
                localAuto = false; f.EqDuenoCambiaBanda(3, 1.5); RocolaOsEqAuto.GuardaRetoques(); f.EqDuenoCero(false); RocolaOsEqAuto.GuardaRetoques(); localAuto = true;
                Si("con el modo billar apagado los retoques no se tocan", RocolaOs.Ajuste(RocolaOsEqAuto.KRetoques) == "0,0,0,0,0,0,0,1,0,0");
                RocolaOs.PonAjuste(RocolaOsEqAuto.KRetoques, "0,0,0,0,0,0,0,0,0,0");
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1");
            }

            // LA HUELLA CON EL ENCENDIDO (--prueba-eq-auto-huella): lo que sale de tres canciones inventadas (medida, Spotify sin medir y de noche)
            internal static int Huella(string[] a)
            {
                string d = Path.Combine(Path.GetTempPath(), "eqauto-h-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(d);
                bool local = localAuto, noche = nocheOn;
                try
                {
                    localAuto = true; nocheOn = false; RocolaOsNocheAhora = 1f; RocolaOsGolpes.ForzarCerca = false;
                    for (int i = 0; i < EcualizadorDueno.Bandas; i++) eqDuenoBillar[i] = new[] { -7, -9, -9, -3, -3, -1, 2, 3, 3, 0 }[i];
                    RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1"); RocolaOs.PonAjuste(RocolaOsEqAuto.KRetoques, "0,0,0,0,0,0,0,0,0,0"); RocolaOs.PonAjuste(RocolaOsEqAuto.KMeta, "");
                    string uno = Path.Combine(d, "uno.wav"); File.WriteAllBytes(uno, new byte[100]);
                    RocolaOsCadenasNuevas.Apunta("prueba"); RocolaOsMedidaTabla.Carga(); Medida(uno, Tercios(9, -3), -14, -3);
                    Form1 f = Rocola(); float[] x = Musica(6);
                    ulong todas = 14695981039346656037UL;
                    foreach (string que in new[] { "medida", "spotify", "noche" })
                    {
                        Noche(f, que == "noche");
                        CadenaCancion c = Arma(f, que == "spotify" ? "spotify:track:0000000000000000000001" : uno, x);
                        float[] y = Saca(c.Salida, 88200 * 5);
                        ulong h = 14695981039346656037UL;
                        foreach (float v in y) { uint b = BitConverter.SingleToUInt32Bits(v); for (int k = 0; k < 32; k += 8) { h ^= (b >> k) & 255; h *= 1099511628211UL; } }
                        todas = (todas ^ h) * 1099511628211UL;
                        Console.WriteLine("HUELLA eq-auto " + que + " " + h.ToString("x16", CultureInfo.InvariantCulture) + " barras " + T(RocolaOsArmadaDe(c).Receta.BarrasAuto) + " ganancia " + N(RocolaOsArmadaDe(c).Ganancia.ArmadaDb));
                    }
                    Console.WriteLine("HUELLA eq-auto todas juntas " + todas.ToString("x16", CultureInfo.InvariantCulture));
                    return 0;
                }
                finally
                {
                    Noche(Rocola(), false); localAuto = local; nocheOn = noche; RocolaOsNocheAhora = 1f; RocolaOsGolpes.ForzarCerca = null;
                    try { Directory.Delete(d, true); } catch { }
                }
            }

            // LO QUE CUESTA QUE SUENE (--prueba-eq-auto-cuesta CANCION...; la 67), con los ajustes de rocola_os.txt: la cadena entera de la B, armada como al sonar y leida de 25 en
            // 25 ms, en ms de procesador de su hilo por segundo de musica (lo mejor de 5), la huella de lo que sale (para compararla con otro programa) y medir su pico.
            // Tuya, y de Spotify la primera, la segunda y la tercera vez
            internal static int Cuesta(string[] a)
            {
                bool local = localAuto, noche = nocheOn;
                try
                {
                    localAuto = true; nocheOn = false; RocolaOsNocheAhora = 1f; RocolaOsGolpes.ForzarCerca = false;
                    RocolaOsMedidaTabla.Carga(); RocolaOsPicoReal.Carga();
                    float[] b = new float[2 * 1102];
                    foreach (string mp3 in a)
                    {
                        if (!File.Exists(mp3)) continue;
                        Form1 f = Rocola(); string nombre = Path.GetFileNameWithoutExtension(mp3);
                        float[] x; IAudioSource s = RocolaOsAbreParaMedir(mp3, null, null); using (s) x = Saca(s, 2 * 44100 * 60);
                        Medida(mp3, Tercios(2, 0), -14, 0.5);
                        foreach (string que in new[] { "tuya", "spotify-1", "spotify-2", "spotify-3" })
                        {
                            string ruta = que == "tuya" ? mp3 : "spotify:track:" + nombre; double mejor = double.MaxValue; string h = null; RocolaOsArmada arm = null; long antes = RocolaOsPicoReal.Medidas;
                            for (int v = 0; v < 5; v++)
                            {
                                CadenaCancion c = Arma(f, ruta, x); arm = RocolaOsArmadaDe(c);
                                using (System.Security.Cryptography.IncrementalHash sha = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256))
                                {
                                    long gasta = 0; int n;
                                    for (int k = 0; k < x.Length / b.Length; k++)   // (sin llegar al final: lo medido no se guarda y las cinco van iguales)
                                    {
                                        long t0 = RocolaOsCartasFirma.CpuNs(); n = c.Salida.Read(b, 0, b.Length); gasta += RocolaOsCartasFirma.CpuNs() - t0;
                                        if (n > 0 && v == 0) sha.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan(0, n)));
                                    }
                                    mejor = Math.Min(mejor, gasta / 1e6 / (x.Length / 88200.0));
                                    if (v == 0) h = Convert.ToHexString(sha.GetHashAndReset(), 0, 6);
                                }
                            }
                            Console.WriteLine("CUESTA " + nombre + " " + que + " " + mejor.ToString("0.000", CultureInfo.InvariantCulture) + " ms/s, sale " + h + ", ganancia " + arm.Ganancia.ArmadaDb.ToString("R", CultureInfo.InvariantCulture) + (arm.Pico != null ? ", con medidor del pico" : ""));
                            if (que == "tuya") continue;
                            // y ahora entera, para que quede medida como al sonar
                            bool lleva = arm.Pico != null; Saca(Arma(f, ruta, x).Salida, x.Length + 88200);
                            RocolaOsMedidaNueva m; while (RocolaOsMedidaTrabajo.Vivas.TryDequeue(out m)) RocolaOsMedidaTabla.Pon(m);
                            for (int i = 0; lleva && i < 200 && RocolaOsPicoReal.Medidas == antes; i++) System.Threading.Thread.Sleep(20);
                        }
                        RocolaOsReceta r = f.RocolaOsPicoReceta(mp3); int[] eq = RocolaOsEqBarras(r); double tp = 0, cpu = double.MaxValue;
                        for (int v = 0; v < 2; v++) { long t0 = RocolaOsCartasFirma.CpuNs(); tp = RocolaOsPicoMide(mp3, r, eq); cpu = Math.Min(cpu, (RocolaOsCartasFirma.CpuNs() - t0) / 1e6); }
                        Console.WriteLine("CUESTA " + nombre + " medir su pico " + cpu.ToString("0", CultureInfo.InvariantCulture) + " ms, " + tp.ToString("R", CultureInfo.InvariantCulture) + " dBTP");
                    }
                    return 0;
                }
                finally { localAuto = local; nocheOn = noche; RocolaOsGolpes.ForzarCerca = null; }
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
                EnCola(f, d, x);
                TresVeces(f, x);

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
            // (la 67) la cola de verdad: se mide lo que hace falta; con las barras moviendose no, y quietas otra vez si
            private static void EnCola(Form1 f, string d, float[] x)
            {
                string otra = Path.Combine(d, "cola.wav");
                using (WaveFileWriter w = new WaveFileWriter(otra, new WaveFormat(44100, 16, 2))) w.WriteSamples(x, 0, 44100 * 2 * 5);
                Medida(otra, Tercios(2, 0), -26, 2);
                long antes = RocolaOsPicoReal.Medidas;
                Func<long, bool> llega = n => { for (int i = 0; i < 200 && RocolaOsPicoReal.Medidas < antes + n; i++) System.Threading.Thread.Sleep(50); return RocolaOsPicoReal.Medidas == antes + n; };
                f.queue.Add(new PlayItem { Song = new Track { Path = otra } });
                f.RocolaOsPicoRealMira(10000);
                Si("la de la cola se mide", llega(1));
                int guardada = eqDuenoBillar[6]; eqDuenoBillar[6] += 3;
                f.RocolaOsPicoRealMira(20000);
                System.Threading.Thread.Sleep(600);
                Si("con las barras moviendose no se mide", RocolaOsPicoReal.Medidas == antes + 1 && RocolaOsPicoReal.Pendientes == 0);
                f.RocolaOsPicoRealMira(30000);
                Si("con las barras quietas, con las nuevas", llega(2));
                eqDuenoBillar[6] = guardada; f.queue.Clear(); f.RocolaOsPicoRealMira(40000);
            }
            // (la 67) la misma de Spotify cuatro veces, entera y de dia: la primera va con la curva fija, la segunda con sus barras (otra huella: se mide otra vez) y desde
            // la tercera ya tiene su dato: no lleva medidor, y suena y sale con la misma ganancia que con el (la huella es para compararla con el programa de antes)
            private static void TresVeces(Form1 f, float[] x)
            {
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "1");
                const string ruta = "spotify:track:laMismaCuatroVeces";
                bool[] lleva = new bool[4]; double[] g = new double[4]; string[] h = new string[4];
                for (int v = 0; v < 4; v++)
                {
                    long antes = RocolaOsPicoReal.Medidas;
                    CadenaCancion c = Arma(f, ruta, x); RocolaOsArmada a = RocolaOsArmadaDe(c);
                    lleva[v] = a.Pico != null; g[v] = a.Ganancia.ArmadaDb;
                    h[v] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(Saca(c.Salida, x.Length + 88200).AsSpan())), 0, 6);
                    RocolaOsMedidaNueva m; while (RocolaOsMedidaTrabajo.Vivas.TryDequeue(out m)) RocolaOsMedidaTabla.Pon(m);   // (lo que hace el hilo de la medida)
                    for (int i = 0; lleva[v] && i < 200 && RocolaOsPicoReal.Medidas == antes; i++) System.Threading.Thread.Sleep(20);
                    Console.WriteLine("HUELLA spotify vez " + (v + 1) + ": " + h[v] + " ganancia " + g[v].ToString("R", CultureInfo.InvariantCulture) + " barras " + T(a.Receta.BarrasAuto) + (lleva[v] ? " con" : " sin") + " medidor del pico");
                }
                Si("la misma de Spotify: medidor del pico las dos primeras veces y desde la tercera ya no; desde ahi suena igual y con la misma ganancia (" + N(g[2]) + " dB)",
                    lleva[0] && lleva[1] && !lleva[2] && !lleva[3] && g[2] == g[3] && h[2] == h[3]);
                RocolaOs.PonAjuste(RocolaOsEqAuto.Clave, "0");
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
