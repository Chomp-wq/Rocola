// ROCOLA OS (la 59, revision del sonido, parte B): --prueba-sonido59b. La fuente de Spotify de VERDAD con un anillo en una carpeta temporal,
// el retraso de la tecnica 9, el adelanto al volver la tarjeta, el relevo de una tecnica y la firma con el techo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraSonido59b() { RocolaOsOrdenes.ConHilos("--prueba-sonido59b", RocolaOsPruebaSonido59b.Corre); }

        private static class RocolaOsPruebaSonido59b
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
            private static string N(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }

            internal static int Corre(string[] a)
            {
                bien = mal = 0;
                if (a.Length > 0) { RocolaOsNocheGraveMedida.Corre(a[0]); return 0; }
                Adelanto(); Spotify(); Retardo(); RetardoPrimeraVez(); Vivo(); DiscoTono(); NocheSinGrave();
                Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
                return mal == 0 ? 0 : 1;
            }

            // (A3) la tecnica 25 en un disco seguido: cada pista con SU tono en la cuenta, asi la ganancia del disco es la misma suene la pista que suene
            private static void DiscoTono()
            {
                string d = Path.Combine(Path.GetTempPath(), "sonido59b-disco-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(d);
                bool? antes = RocolaOsTecnicas.ForzarTono; RocolaOsTecnicas.ForzarTono = true;
                try
                {
                    float[][] tonos = { new float[] { 8f, 6f, 0f, 0f, 0f, 0f, -2f, -4f }, new float[] { -8f, -6f, 0f, 0f, 0f, 2f, 0f, -2f }, new float[] { 0f, 0f, 0f, 0f, 0f, -6f, -6f, -8f } };
                    List<Track> pistas = new List<Track>();
                    for (int i = 0; i < 33; i++)   // (30 para que haya objetivo, mas las 3 del disco)
                    {
                        string ruta = Path.Combine(d, "c" + i.ToString(CultureInfo.InvariantCulture) + ".mp3"); File.WriteAllText(ruta, "x" + i);
                        long largo, creada, escrita; RocolaOsMedidaTabla.Sello(ruta, out largo, out creada, out escrita);
                        RocolaOsTonoTabla.Guarda(ruta, largo, creada, escrita, i < 3 ? tonos[i] : new float[8]);
                        if (i >= 3) continue;
                        float[] t = new float[RocolaOsMedidaNueva.Bandas]; for (int k = 0; k < t.Length; k++) t[k] = -16f;
                        float[] pk = new float[EcualizadorDueno.Bandas]; for (int k = 0; k < pk.Length; k++) pk[k] = -20f;
                        RocolaOsMedidaTabla.Pon(new RocolaOsMedidaNueva { Ruta = ruta, Cadena = 'B', HuellaB = RocolaOsBillar2.Huella(), Segundos = 200, Lufs = -14 - i, TpDb = -3, PicoDb = -3.2, Tercios = t, PicosEq = pk });
                        pistas.Add(new Track { Path = ruta });
                    }
                    Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                    double[] g = new double[3]; float[][] suyos = new float[3][]; bool sale = true, vuelve = true;
                    for (int i = 0; i < 3; i++)
                    {
                        RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, Medida = RocolaOsMedidaTabla.Busca(pistas[i].Path, 'B') };
                        f.RocolaOsTonoDePista(r, pistas[i].Path);
                        float[] td = r.TonoDb, te = r.TonoEnteroDb;
                        sale &= f.RocolaOsGananciaDisco(r, pistas, pistas[i].Path, false, out g[i]);
                        vuelve &= ReferenceEquals(r.TonoDb, td) && ReferenceEquals(r.TonoEnteroDb, te);
                        suyos[i] = td;
                    }
                    bool distintos = suyos[0] != null && suyos[1] != null && suyos[2] != null && suyos[0][0] != suyos[1][0] && suyos[1][5] != suyos[2][5];
                    Si("disco seguido: las tres pistas piden tonos distintos (tecnica 25)", sale && distintos);
                    Si("la ganancia del disco es la misma suene la que suene (" + N(g[0]) + " / " + N(g[1]) + " / " + N(g[2]) + " dB)", sale && Math.Abs(g[0] - g[1]) < 1e-9 && Math.Abs(g[0] - g[2]) < 1e-9);
                    Si("la cuenta del disco no le cambia el tono a la que suena", vuelve);
                }
                finally { RocolaOsTecnicas.ForzarTono = antes; RocolaOsTonoTabla.Reinicia(); try { Directory.Delete(d, true); } catch { } }
            }

            // (A4) de noche (y desde 10 minutos antes) la tecnica 25 solo puede BAJAR en 50 y 158 Hz; de dia, el mismo pedido
            private static void NocheSinGrave()
            {
                bool? antes = RocolaOsGrave.ForzarNoche, limpio = RocolaOsGrave.ForzarLimpio;
                try
                {
                    RocolaOsGrave.ForzarLimpio = false;
                    float[] sube = { 2.5f, 3f, -1f, 0f, 1f, 0f, 0f, 2f }, baja = { -2f, -1f, 1f, 0f, 0f, 0f, 0f, 0f };
                    RocolaOsGrave.ForzarNoche = false;
                    Si("de dia: el mismo pedido de la 25", ReferenceEquals(RocolaOsGrave.SinGrave(sube), sube) && ReferenceEquals(RocolaOsGrave.SinGrave(baja), baja));
                    RocolaOsGrave.ForzarNoche = true;
                    float[] n = RocolaOsGrave.SinGrave(sube);
                    bool resto = true; for (int i = 2; i < 8; i++) resto &= n[i] == sube[i];
                    Si("de noche: 50 y 158 Hz no suben (" + N(n[0]) + " / " + N(n[1]) + "), lo demas igual y el pedido no se toca", n[0] == 0f && n[1] == 0f && resto && sube[0] == 2.5f);
                    Si("de noche: si solo bajaban, el mismo", ReferenceEquals(RocolaOsGrave.SinGrave(baja), baja));
                    // la cuenta de la ganancia: con esas bandas en 0 la cancion no queda mas fuerte que como iba
                    float[] t = new float[RocolaOsMedidaNueva.Bandas]; for (int k = 0; k < t.Length; k++) t[k] = -16f;
                    int[] eq = { -7, -9, -9, -3, -3, -1, 2, 3, 3, 0 };
                    RocolaOsReceta hoy = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, TonoDb = sube, TonoEnteroDb = sube };
                    RocolaOsReceta noche = new RocolaOsReceta { Cadena = 'B', Tasa = 44100, TonoDb = n, TonoEnteroDb = sube };
                    double dl, dtp, ot, dl2, dtp2; RocolaOsDespuesCon(hoy, eq, t, -3, null, out dl, out dtp, out ot); RocolaOsDespuesCon(noche, eq, t, -3, null, out dl2, out dtp2, out ot);
                    Si("de noche la ganancia no sube frente a como iba", RocolaOsG(-14 + dl2, -3 + dtp2) <= RocolaOsG(-14 + dl, -3 + dtp) + 1e-9);
                    // LA GANANCIA: una cancion flaca (la 25 le sube 50 y 158 y le baja lo demas) queda menos sonora sin su subida; de noche la ganancia no lo devuelve
                    float[] flaca = { 8f, 6f, -8f, -8f, -6f, -6f, -4f, -4f };
                    foreach (bool conLimpio in new[] { false, true })
                    {
                        RocolaOsGrave.ForzarLimpio = conLimpio;
                        float[] tc = (float[])t.Clone(); if (conLimpio) for (int k = 4; k <= 8; k++) tc[k] = -6f;   // (cargada de grave: el estante se pone)
                        double[] g = new double[3];   // con la 25 de noche, sin la 25 de noche, con la 25 de dia
                        for (int i = 0; i < 3; i++)
                        {
                            RocolaOsGrave.ForzarNoche = i < 2;
                            RocolaOsReceta rr = new RocolaOsReceta { Cadena = 'B', Tasa = 44100 };
                            if (i != 1) { rr.TonoEnteroDb = flaca; rr.TonoDb = RocolaOsGrave.SinGrave(flaca); }
                            RocolaOsDespuesCon(rr, eq, tc, -20, null, out dl, out dtp, out ot);
                            g[i] = RocolaOsG(-14 + dl, -20 + dtp);
                        }
                        string con = conLimpio ? ", con grave limpio" : "";
                        Si("de noche la 25 no sube la ganancia sobre no tenerla" + con + " (" + N(g[0]) + " contra " + N(g[1]) + " dB)", g[0] <= g[1] + 1e-9);
                        if (!conLimpio) Si("de dia la ganancia de la 25 es la de siempre (" + N(g[2]) + " dB, mas que sin ella)", g[2] > g[1] + 0.3);
                    }
                }
                finally { RocolaOsGrave.ForzarNoche = antes; RocolaOsGrave.ForzarLimpio = limpio; }
                TimeSpan diez = TimeSpan.FromMinutes(10);
                bool on = nocheOn; int de = nocheDesde, ha = nocheHasta; string min = RocolaOs.Ajuste("noche_desde_min");
                try
                {
                    nocheOn = true; nocheDesde = 23; nocheHasta = 7; RocolaOs.PonAjuste("noche_desde_min", "0"); rocolaOsNocheMin = -1;
                    DateTime d = new DateTime(2026, 12, 23);
                    Si("«de noche» empieza 10 minutos antes (22:45 no, 22:55 si, 03:00 si)", !RocolaOsGolpesDeNoche(d.AddHours(22.75), diez) && RocolaOsGolpesDeNoche(d.AddHours(22).AddMinutes(55), diez) && RocolaOsGolpesDeNoche(d.AddHours(3), diez));
                }
                finally { nocheOn = on; nocheDesde = de; nocheHasta = ha; RocolaOs.PonAjuste("noche_desde_min", min); rocolaOsNocheMin = -1; }
            }

            private static void Adelanto()
            {
                RocolaOsAdelanto a = default(RocolaOsAdelanto); a.Empieza();
                bool antes = a.Toca(false, 0) || a.Toca(false, 5000) || a.Toca(true, 5200) || a.Toca(true, 5400);
                Si("tarjeta cerrada o recien abierta: no se adelanta", !antes);
                Si("abierta 0,4 s: se reintenta ya (antes, hasta 10 s despues)", a.Toca(true, 5600));
                a.Empieza();
                bool otra = false; for (long t = 6000; t < 15400; t += 200) otra |= a.Toca(true, t);
                Si("una que abre y se cae: no se adelanta otra vez antes de 10 s", !otra);
                bool despues = false; for (long t = 15600; t < 17000; t += 200) despues |= a.Toca(true, t);
                Si("pasados los 10 s vuelve a adelantar", despues);
                a = default(RocolaOsAdelanto); a.Empieza(); a.Toca(true, 100); a.Toca(false, 300);
                Si("si parpadea, la cuenta de 0,4 s empieza de nuevo", !a.Toca(true, 600));
            }

            // ------------------------------------------------------------ Spotify
            private sealed class Anillo : IDisposable
            {
                private readonly FileStream f; private long escrito;
                internal Anillo(string ruta)
                {
                    RocolaOsSpotifyAnillo an = new RocolaOsSpotifyAnillo(ruta);
                    if (!an.Abre()) throw new InvalidOperationException("anillo: " + an.UltimoError);
                    RocolaOsSpotify.Anillo = an;
                    f = new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, 1);
                }
                internal void Frecuencia(int hz) { f.Position = RocolaOsSpotifyAnillo.OFrecuencia; f.Write(BitConverter.GetBytes(hz)); f.Flush(); }
                internal long Escrito { get { return escrito; } }
                internal void Escribe(float[] d, int desde, int cuadros)
                {
                    byte[] b = new byte[8];
                    for (int i = 0; i < cuadros; i++)
                    {
                        BitConverter.TryWriteBytes(b, d[(desde + i) * 2]); BitConverter.TryWriteBytes(b.AsSpan(4), d[(desde + i) * 2 + 1]);
                        f.Position = RocolaOsSpotifyAnillo.Cabecera + (escrito % RocolaOsSpotifyAnillo.Capacidad) * 8; f.Write(b); escrito++;
                    }
                    f.Position = RocolaOsSpotifyAnillo.OEscrito; f.Write(BitConverter.GetBytes(escrito)); f.Flush();
                }
                public void Dispose() { f.Dispose(); }
            }
            private static float[] Tono(double hz, int tasa, int cuadros, double amp)
            {
                float[] d = new float[cuadros * 2];
                for (int i = 0; i < cuadros; i++) d[i * 2] = d[i * 2 + 1] = (float)(amp * Math.Sin(2 * Math.PI * hz * i / tasa + 0.7));
                return d;
            }
            // una fuente de verdad, ya «sonando» y pasado el arranque sin hueco, a 44,1 kHz declarados
            private static RocolaOsFuenteSpotify Fuente(Anillo an, int n)
            {
                an.Frecuencia(44100);
                RocolaOsFuenteSpotify s = new RocolaOsFuenteSpotify("spotify:track:prueba" + n, "Prueba", 200000);
                float[] b = new float[882];
                s.Read(b.AsSpan());
                RocolaOsSpotifyPeticion p = RocolaOsSpotify.Actual;
                p.EscritoAlPedir = an.Escrito; Volatile.Write(ref p.Fase, RocolaOsSpotifyPeticion.Suena);
                for (int i = 0; i < 44100 * RocolaOsFuenteSpotify.ArranqueSinHuecoMs / 1000 / 441 + 2; i++) s.Read(b.AsSpan());
                return s;
            }
            private static void Lee(RocolaOsFuenteSpotify s, List<float> sale, int cuadros) { float[] b = new float[cuadros * 2]; s.Read(b.AsSpan()); sale.AddRange(b); }
            private static double Salto(IList<float> y, int desde, int hasta) { double m = 0; for (int i = desde + 1; i < hasta; i++) m = Math.Max(m, Math.Abs(y[i * 2] - y[i * 2 - 2])); return m; }

            private static void Spotify()
            {
                string d = Path.Combine(Path.GetTempPath(), "sonido59b-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(d);
                try
                {
                    using (Anillo an = new Anillo(Path.Combine(d, "sonido.anillo")))
                    {
                        float[] x = Tono(440, 44100, 30000, 0.5);
                        double paso = 0.5 * 2 * Math.Sin(Math.PI * 440 / 44100);
                        // sin huecos: bit a bit
                        RocolaOsFuenteSpotify s = Fuente(an, 1);
                        List<float> y = new List<float>();
                        an.Escribe(x, 0, 20000);
                        for (int i = 0; i < 20; i++) Lee(s, y, 1000);
                        bool igual = true; for (int i = 0; i < 40000; i++) igual &= BitConverter.SingleToInt32Bits(y[i]) == BitConverter.SingleToInt32Bits(x[i]);
                        Si("Spotify sin huecos: bit a bit lo que llego", igual);
                        s.Dispose();
                        // huecos: a media lectura, justo al borde, y uno con solo 50 cuadros antes
                        foreach (int[] c in new[] { new[] { 4400, 1000 }, new[] { 4000, 1000 }, new[] { 4050, 1000 }, new[] { 4001, 64 } })
                        {
                            int hay = c[0], bloque = c[1];
                            s = Fuente(an, 100 + hay);
                            y = new List<float>();
                            an.Escribe(x, 0, hay);
                            for (int i = 0; i < (hay + 3000) / bloque; i++) Lee(s, y, bloque);
                            int antes = y.Count / 2;
                            an.Escribe(x, hay, 6000);
                            for (int i = 0; i < 3000 / bloque; i++) Lee(s, y, bloque);
                            double seco = 0;   // sin el arreglo: el escalon entre la ultima muestra y el cero, o entre el cero y la que vuelve
                            seco = Math.Max(Math.Abs(x[(hay - 1) * 2]), Math.Abs(x[hay * 2]));
                            double m = Salto(y, 0, y.Count / 2);
                            Si("hueco de Spotify (" + hay + " cuadros, lecturas de " + bloque + "): salto mayor " + N(m) + " (el del tono " + N(paso) + "; en seco " + N(seco) + ")", m <= paso * 3.0);
                            bool calla = true; for (int i = antes - 500; i < antes; i++) calla &= y[i * 2] == 0f;
                            bool vuelve = true; for (int i = antes + 300; i < antes + 2000; i++) vuelve &= BitConverter.SingleToInt32Bits(y[i * 2]) == BitConverter.SingleToInt32Bits(x[(hay + i - antes) * 2]);
                            Si("hueco: en medio, silencio; 5 ms despues de volver, otra vez bit a bit", calla && vuelve);
                            s.Dispose();
                        }
                        // Soloist cambia a 48 kHz con la fuente ya abierta a 44,1
                        foreach (double hz in new[] { 1000.0, 8000.0, 10000.0 })
                        {
                            s = Fuente(an, (int)hz);
                            an.Frecuencia(48000);
                            float[] z = Tono(hz, 48000, 40000, 0.5);
                            an.Escribe(z, 0, 40000);
                            y = new List<float>();
                            for (int i = 0; i < 30; i++) Lee(s, y, 1000);
                            double sc = 0, ss = 0, cc = 0, yc = 0, ys = 0, total = 0;
                            for (int i = 2000; i < 28000; i++)
                            {
                                double co = Math.Cos(2 * Math.PI * hz * i / 44100), se = Math.Sin(2 * Math.PI * hz * i / 44100), v = y[i * 2];
                                cc += co * co; ss += se * se; sc += se * co; yc += v * co; ys += v * se; total += v * v;
                            }
                            double det = cc * ss - sc * sc, A = (yc * ss - ys * sc) / det, B = (ys * cc - yc * sc) / det, res = 0;
                            for (int i = 2000; i < 28000; i++) { double q = y[i * 2] - A * Math.Cos(2 * Math.PI * hz * i / 44100) - B * Math.Sin(2 * Math.PI * hz * i / 44100); res += q * q; }
                            double nivel = 20 * Math.Log10(Math.Sqrt(A * A + B * B) / 0.5), ruido = 10 * Math.Log10(Math.Max(1e-30, res) / total);
                            Si("48 kHz a media cancion, " + N(hz) + " Hz: nivel " + N(nivel) + " dB, lo que sobra " + N(ruido) + " dB (antes a 8 kHz: -1,4 y -27)", Math.Abs(nivel) < 0.05 && ruido < -80);
                            s.Dispose();
                        }
                        Si("la tasa de Spotify se apunta la primera vez y al cambiar", RocolaOsSpotify.NotaTasa(48000) && !RocolaOsSpotify.NotaTasa(48000) && RocolaOsSpotify.NotaTasa(44100));
                    }
                }
                finally { RocolaOsSpotify.Anillo = null; try { Directory.Delete(d, true); } catch { } }
            }

            // ------------------------------------------------------------ la tecnica 9
            private static void Retardo()
            {
                const int T = 44100;
                float[] x = Tono(200, T, 5 * T, 0.5), y = (float[])x.Clone();
                double paso = 0.5 * 2 * Math.Sin(Math.PI * 200 / T);
                int[][] cambios = { new[] { 0, 0, 0 }, new[] { T, 441, 1 }, new[] { 2 * T, 882, 1 }, new[] { 3 * T, 882, 0 }, new[] { 4 * T, 0, 0 } };
                RocolaOsRetardoCanal.Pon(0, 0);
                float[] b = new float[882];
                for (int off = 0; off < 5 * T; off += 441)
                {
                    foreach (int[] c in cambios) if (c[0] == off) RocolaOsRetardoCanal.Cambia(c[1], c[2]);
                    Array.Copy(y, off * 2, b, 0, 882); RocolaOsRetardoCanal.Aplica(b, 441); Array.Copy(b, 0, y, off * 2, 882);
                }
                double mi = 0, md = 0, floja = 1;
                for (int i = 1; i < 5 * T; i++) { mi = Math.Max(mi, Math.Abs(y[i * 2] - y[i * 2 - 2])); md = Math.Max(md, Math.Abs(y[i * 2 + 1] - y[i * 2 - 1])); }
                for (int i = 0; i + 441 <= 5 * T; i += 441) { double e = 0; for (int j = 0; j < 441; j++) e += y[(i + j) * 2 + 1] * (double)y[(i + j) * 2 + 1]; floja = Math.Min(floja, Math.Sqrt(e / 441) / (0.5 / Math.Sqrt(2))); }
                Si("tecnica 9 en vivo: sin saltos (izquierdo " + N(mi) + ", derecho " + N(md) + "; el del tono " + N(paso) + ")", mi <= paso * 1.05 && md <= paso * 1.05);
                Si("tecnica 9 en vivo: el canal nunca se calla (su nivel mas bajo " + N(floja) + " del tono)", floja > 0.95);
                bool r = true; for (int i = T + 1323; i < 2 * T; i++) r &= y[i * 2 + 1] == x[(i - 441) * 2 + 1] && y[i * 2] == x[i * 2];
                bool l = true; for (int i = 3 * T + 882; i < 4 * T; i++) l &= y[i * 2] == x[(i - 882) * 2] && y[i * 2 + 1] == x[i * 2 + 1];
                bool fin = true; for (int i = 4 * T + 882; i < 5 * T; i++) fin &= y[i * 2] == x[i * 2] && y[i * 2 + 1] == x[i * 2 + 1];
                Si("ya puesto, bit a bit el canal retrasado; al quitarlo, bit a bit la entrada", r && l && fin);
                RocolaOsRetardoCanal.Pon(0, 0);
            }

            // la primera vez que se enciende despues de abrir la rocola: sin pedir nada, se abre la tarjeta (Vacia), suena 1 s y se enciende
            private static void RetardoPrimeraVez()
            {
                const int T = 44100;
                float[] x = Tono(200, T, 2 * T, 0.5), y = (float[])x.Clone();
                double paso = 0.5 * 2 * Math.Sin(Math.PI * 200 / T);
                RocolaOsRetardoCanal.SinPedir(); RocolaOsRetardoCanal.Vacia();
                float[] b = new float[882];
                for (int off = 0; off < 2 * T; off += 441)
                {
                    if (off == T) RocolaOsRetardoCanal.Cambia(1323, 1);
                    Array.Copy(y, off * 2, b, 0, 882); RocolaOsRetardoCanal.Aplica(b, 441); Array.Copy(b, 0, y, off * 2, 882);
                }
                double md = 0, floja = 1;
                for (int i = 1; i < 2 * T; i++) md = Math.Max(md, Math.Abs(y[i * 2 + 1] - y[i * 2 - 1]));
                for (int i = 0; i + 441 <= 2 * T; i += 441) { double e = 0; for (int j = 0; j < 441; j++) e += y[(i + j) * 2 + 1] * (double)y[(i + j) * 2 + 1]; floja = Math.Min(floja, Math.Sqrt(e / 441) / (0.5 / Math.Sqrt(2))); }
                bool puesto = true; for (int i = T + 3 * 1323; i < 2 * T; i++) puesto &= y[i * 2 + 1] == x[(i - 1323) * 2 + 1];
                Si("tecnica 9 encendida por primera vez: salto " + N(md) + " (el del tono " + N(paso) + "), nivel mas bajo " + N(floja) + ", y queda puesta", md <= paso * 1.05 && floja > 0.95 && puesto);
                RocolaOsRetardoCanal.Pon(0, 0);
            }

            // ------------------------------------------------------------ fallas 9
            private sealed class Fija : ISampleProvider
            {
                private int p; private readonly float[] d = Tono(300, 44100, 3 * 44100, 0.4);
                public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
                public int Read(Span<float> destino) { return Puente.Lee(Read, destino); }
                public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
            }
            private static void Vivo()
            {
                string firma = "a";
                RocolaOsVivoTramo w = (RocolaOsVivoTramo)RocolaOsVivoTramo.Envuelve(new Fija(), null, "prueba59b", RocolaOsVivo.HolguraPieza, () => firma, (e, primera) => e);
                float[] b = new float[882];
                for (int i = 0; i < 30; i++) w.Read(b, 0, 882);
                w.PruebaSinMargen = true; firma = "b"; RocolaOsVivo.Cambio();
                Stopwatch sw = Stopwatch.StartNew();
                while (w.Cambios == 0 && sw.ElapsedMilliseconds < 20000) { if (w.Read(b, 0, 882) <= 0) break; Thread.Sleep(5); }
                Si("un relevo sin margen se vuelve a intentar en la misma cancion", !w.PruebaSinMargen && w.Cambios == 1);

                RocolaOs.PonAjuste(RocolaOsTecnicasC.KTopeDb, "-6");
                RocolaOsTecnicasB.ForzarRadio = 1; RocolaOsTecnicasC.ForzarTope = false;
                string f0 = RocolaOsTecnicasB.Firma(); RocolaOsTecnicasC.ForzarTope = true; string f1 = RocolaOsTecnicasB.Firma();
                Si("bajar el techo a media cancion cambia la firma de la tecnica 1 (" + f0 + " / " + f1 + ")", f0 != f1);
                RocolaOsTecnicasB.ForzarRadio = 0; f1 = RocolaOsTecnicasB.Firma(); RocolaOsTecnicasC.ForzarTope = false;
                Si("con la tecnica 1 apagada el techo no la cambia", f1 == RocolaOsTecnicasB.Firma());
                RocolaOsTecnicasB.ForzarRadio = null; RocolaOsTecnicasC.ForzarTope = null;
            }
        }
    }
}
