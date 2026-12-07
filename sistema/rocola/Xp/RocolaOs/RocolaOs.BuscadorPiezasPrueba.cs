// LA PRUEBA DE LO QUE LA 53 DEJO DE REHACER EN EL BUSCADOR Y EN LA GUIRNALDA (encargo S: B13, B16, B17 y B19; PLAN_53_MEMORIA.md): `rocola-xp --prueba-buscador-piezas`.
// Lo que se puede comprobar punto por punto sin la rocola entera:
//   B13  las barras que brillan de las casillas «BUSCANDO EN SPOTIFY» con el pincel y el contorno guardados salen con LOS MISMOS BYTES que con objetos nuevos (como
//        antes), en muchos tamanos, sitios y fases, varias seguidas con el mismo pincel; y entre dos cuadros todo punto que cambia cae dentro de los rectangulos que
//        se suben (las barras de los dos cuadros con su margen);
//   B17  «Cargando de Spotify…» girando: entre dos giros todo punto que cambia cae dentro del recuadro del anillo (lo unico que se repinta), en varios tamanos y
//        sitios con fraccion, y con el lienzo corrido como el de la franja;
//   B16  la regla de «la misma grabacion» con lo normalizado recordado da lo mismo que calculandolo cada vez, en miles de parejas (titulos con version, numeros,
//        acentos, artistas con «feat.», «&», «y»...), y la segunda vuelta ya sale de la memoria;
//   B19  la guirnalda de Navidad con lo quieto de cada tramo guardado da la MISMA malla (vertice a vertice y en orden) y los mismos brillos que armandola entera,
//        cuadro a cuadro, con el reloj, el alfa, la caida y el tamano cambiando.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaBuscadorPiezas() { RocolaOsOrdenes.Si("--prueba-buscador-piezas", RocolaOsPruebaBuscadorPiezas); }

        private static int rbpBien, rbpMal;
        private static void RbpSi(string que, bool ok) { if (ok) rbpBien++; else rbpMal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }

        // la barra como se pintaba hasta la 52 (objetos nuevos en cada una)
        private static void RbpBarraAntes(SKCanvas g, Rectangle b, float fase, bool medio, bool copia)
        {
            SKColor oscuro = new SKColor(80, 100, 170, 140), claro = new SKColor(150, 175, 255, 215);
            float ancho = 2f * b.Width;
            float x0 = b.X - fase * ancho;
            using (SKShader deg = SKShader.CreateLinearGradient(new SKPoint(x0, 0), new SKPoint(x0 + ancho, 0), new SKColor[] { oscuro, claro, oscuro }, new float[] { 0f, 0.5f, 1f }, SKShaderTileMode.Repeat))
            using (SKPaint pb = new SKPaint { IsAntialias = true, Shader = deg })
            using (SKPath bp = ContornoRedondo(b, Math.Max(1, b.Height / 2)))
                Pixel.Rellena(g, bp, pb, true, medio, copia);
        }
        private static byte[] RbpPinta(int w, int h, Action<SKCanvas> pinta)
        {
            using (SKBitmap bm = new SKBitmap(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul)))
            using (SKCanvas c = new SKCanvas(bm))
            {
                c.Clear(SKColors.Transparent);
                pinta(c);
                c.Flush();
                return bm.Bytes;
            }
        }
        // cuantos puntos difieren entre a y b fuera de los rectangulos, y cuantos en total
        private static void RbpFuera(byte[] a, byte[] b, int w, int h, IList<Rectangle> dentro, out long fuera, out long distintos)
        {
            fuera = 0; distintos = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    if (a[i] == b[i] && a[i + 1] == b[i + 1] && a[i + 2] == b[i + 2] && a[i + 3] == b[i + 3]) continue;
                    distintos++;
                    bool ok = false;
                    foreach (Rectangle r in dentro) if (r.Contains(x, y)) { ok = true; break; }
                    if (!ok) fuera++;
                }
        }

        internal static int RocolaOsPruebaBuscadorPiezas(string[] args)
        {
            Console.WriteLine("--prueba-buscador-piezas");
            rbpBien = rbpMal = 0;
            // ---------------------------------------------------------------- B13: las barras
            {
                long casos = 0, distintos = 0;
                SKPaint pincel = new SKPaint { IsAntialias = true };
                Dictionary<Rectangle, SKPath> contornos = new Dictionary<Rectangle, SKPath>();
                int[] anchos = { 3, 17, 60, 147, 211, 330 }, altos = { 4, 7, 10, 13, 19 };
                for (int ia = 0; ia < anchos.Length; ia++)
                    for (int ih = 0; ih < altos.Length; ih++)
                        for (int k = 0; k < 9; k++)
                        {
                            Rectangle b1 = new Rectangle(5 + k, 6 + 2 * k, anchos[ia], altos[ih]);
                            Rectangle b2 = new Rectangle(b1.X, b1.Bottom + 3 + k % 3, Math.Max(2, anchos[ia] / 2 + k), altos[ih]);
                            float fase = (k * 0.137f + ia * 0.051f) % 1f;
                            bool medio = k % 4 == 3;
                            int w = b1.Right + 12, h = b2.Bottom + 12;
                            byte[] antes = RbpPinta(w, h, delegate (SKCanvas c) { RbpBarraAntes(c, b1, fase, medio, false); RbpBarraAntes(c, b2, fase, medio, false); });
                            byte[] ahora = RbpPinta(w, h, delegate (SKCanvas c) { RocolaOsBrillaBarraPinta(c, b1, fase, medio, false, pincel, contornos); RocolaOsBrillaBarraPinta(c, b2, fase, medio, false, pincel, contornos); });
                            casos++;
                            bool igual = antes.Length == ahora.Length;
                            for (int i = 0; igual && i < antes.Length; i++) igual = antes[i] == ahora[i];
                            if (!igual) distintos++;
                        }
                RbpSi("B13: las barras con el pincel y el contorno guardados, los MISMOS BYTES que con objetos nuevos (" + casos + " imagenes de dos barras, " + distintos + " distintas)", distintos == 0 && casos > 200);
                // entre dos cuadros (otra fase y, a ratos, otro sitio: la lista se corrio), lo que cambia cae en las barras de los dos con su margen
                long fueraTot = 0, distTot = 0;
                for (int k = 0; k < 40; k++)
                {
                    int dy = k % 5 == 4 ? 37 : 0;
                    Rectangle[] a1 = { new Rectangle(20, 30, 180, 10), new Rectangle(20, 45, 115, 10), new Rectangle(250, 30, 180, 10), new Rectangle(250, 45, 115, 10) };
                    Rectangle[] a2 = new Rectangle[a1.Length];
                    for (int i = 0; i < a1.Length; i++) { a2[i] = a1[i]; a2[i].Offset(0, dy); }
                    float f1 = k * 0.0311f % 1f, f2 = (k * 0.0311f + 0.03f) % 1f;
                    byte[] p1 = RbpPinta(460, 120, delegate (SKCanvas c) { foreach (Rectangle r in a1) RocolaOsBrillaBarraPinta(c, r, f1, false, false, pincel, contornos); });
                    byte[] p2 = RbpPinta(460, 120, delegate (SKCanvas c) { foreach (Rectangle r in a2) RocolaOsBrillaBarraPinta(c, r, f2, false, false, pincel, contornos); });
                    List<Rectangle> sube = new List<Rectangle>();
                    foreach (Rectangle r in a1) sube.Add(Rectangle.Inflate(r, SearchOverlay.RocolaOsP3Margen, SearchOverlay.RocolaOsP3Margen));
                    foreach (Rectangle r in a2) sube.Add(Rectangle.Inflate(r, SearchOverlay.RocolaOsP3Margen, SearchOverlay.RocolaOsP3Margen));
                    long fuera, dist; RbpFuera(p1, p2, 460, 120, sube, out fuera, out dist);
                    fueraTot += fuera; distTot += dist;
                }
                RbpSi("B13: entre dos cuadros, lo que cambia cae dentro de las barras que se suben (" + distTot + " puntos cambiaron, " + fueraTot + " fuera)", fueraTot == 0 && distTot > 1000);
                pincel.Dispose(); foreach (SKPath p in contornos.Values) p.Dispose();
            }
            // ---------------------------------------------------------------- B17: el anillo de «Cargando de Spotify…»
            {
                long fueraTot = 0, distTot = 0, casos = 0;
                foreach (int px in new[] { 11, 14, 17, 20, 22 })
                    foreach (float fx in new[] { 0f, 0.25f, 0.5f, 0.75f })
                        foreach (int top in new[] { 0, 683 })
                        {
                            float x = 40f + fx + px, cy = top + 30f + fx * 0.6f;
                            Rectangle anillo = RocolaOsCargandoAnillo(x, cy, px); anillo.Offset(0, -top);
                            byte[] primero = null;
                            for (int cuadro = 0; cuadro < 8; cuadro++)
                            {
                                int c0 = cuadro;
                                byte[] img = RbpPinta(420, 70, delegate (SKCanvas c) { c.Translate(0, -top); RocolaOsCargandoDibuja(c, AjusteLetra.SuaveAjustada, false, false, x, cy, px, 400f, Color.FromArgb(206, 220, 246), c0); });
                                if (primero == null) { primero = img; continue; }
                                long fuera, dist; RbpFuera(primero, img, 420, 70, new[] { anillo }, out fuera, out dist);
                                fueraTot += fuera; distTot += dist; casos++;
                            }
                        }
                RbpSi("B17: «Cargando de Spotify…» girando, lo que cambia cae dentro del recuadro del anillo (" + casos + " giros comparados, " + distTot + " puntos cambiaron, " + fueraTot + " fuera)", fueraTot == 0 && distTot > 1000);
            }
            // ---------------------------------------------------------------- B16: la misma grabacion, con lo normalizado recordado
            {
                string[] titulos = { "Amor Eterno", "Amor eterno (En Vivo)", "Amor Eterno - Remastered 2009", "Amor Eterno [Live]", "Amor Eterno - En Vivo Desde Bellas Artes", "AMOR ETERNO",
                    "Ámor Etérno", "Amor Eterno - Versión Acústica", "02 Amor Eterno", "Amor Eterno (Remix)", "La Bikina", "La Bikina - 1990", "", null, "Querida (Karaoke)", "Querida",
                    "Querida - Instrumental", "El Triste", "El triste (Sinfónico)", "Hasta Que Te Conocí - Radio Edit", "Hasta que te conocí" };
                string[] artistas = { "Juan Gabriel", "juan gabriel", "Juan Gabriel & Rocío Dúrcal", "Rocío Dúrcal y Juan Gabriel", "Juan Gabriel feat. Mariachi Vargas", "Mariachi Vargas",
                    "José José", "Jose Jose", "Los Tigres del Norte", "Tigres del Norte", "", null, "Juan Gabriel, Rocío Dúrcal", "Juan Gabriel / Rocío Dúrcal", "The Beatles" };
                int[] durs = { 0, 180000, 181500, 183100, 240000 };
                long casos = 0, distintas = 0, iguales = 0;
                long c0 = RocolaOsMezclaMemo.Calculos, r0 = RocolaOsMezclaMemo.Recordados;
                for (int vuelta = 0; vuelta < 2; vuelta++)
                    foreach (string tl in titulos) foreach (string al in artistas) foreach (string ts in titulos) foreach (string ars in new[] { "Juan Gabriel", "Rocío Dúrcal, Juan Gabriel", "José José", "Mariachi Vargas de Tecalitlán" })
                                    foreach (int dl in durs)
                                    {
                                        int ds = 181000;
                                        bool antes = RbpMismaAntes(dl, tl, al, ts ?? "", ars, ds), ahora = RocolaOsMezclaMemo.Misma(dl, tl, al, ts ?? "", ars, ds);
                                        casos++; if (antes != ahora) distintas++; else if (antes) iguales++;
                                    }
                RbpSi("B16: «la misma grabacion» con lo normalizado recordado da lo mismo (" + casos + " parejas, " + iguales + " de ellas la misma, " + distintas + " distintas)", distintas == 0 && iguales > 50);
                long calc = RocolaOsMezclaMemo.Calculos - c0, rec = RocolaOsMezclaMemo.Recordados - r0;
                RbpSi("B16: lo normalizado se calcula una vez por nombre y despues se recuerda (" + calc + " calculos, " + rec + " de la memoria)", calc > 0 && calc < 200 && rec > calc * 20);
            }
            // ---------------------------------------------------------------- B19: la guirnalda de Navidad
            {
                long copiados, armados;
                string mal = RocolaOsFiestaAmbiente.PruebaPino(400, out copiados, out armados);
                RbpSi("B19: la guirnalda con lo quieto de cada tramo guardado, la MISMA malla y los mismos brillos que armandola entera, 400 cuadros (" + (mal ?? "iguales") + "; " + copiados + " tramos copiados)", mal == null && copiados > 10000);
            }
            // ---------------------------------------------------------------- LA MEDIDA: el procesador del hilo (CLOCK_THREAD_CPUTIME_ID), lo mejor de 3 vueltas
            if (Array.IndexOf(args, "mide") >= 0 || Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_MIDE") == "1")
            {
                Console.WriteLine("-- la medida (procesador del hilo, lo mejor de 3 vueltas)");
                // B13: un cuadro de las cuatro casillas «BUSCANDO EN SPOTIFY» a 1280x1024 (dos barras cada una), con objetos nuevos y con los guardados
                {
                    Rectangle[] bs = new Rectangle[8];
                    for (int i = 0; i < 4; i++) { bs[2 * i] = new Rectangle(20 + 300 * i, 40, 236, 13); bs[2 * i + 1] = new Rectangle(20 + 300 * i, 60, 150, 13); }
                    SKPaint pincel = new SKPaint { IsAntialias = true }; Dictionary<Rectangle, SKPath> contornos = new Dictionary<Rectangle, SKPath>();
                    double antes = double.MaxValue, ahora = double.MaxValue; const int N = 400;
                    using (SKBitmap bm = new SKBitmap(new SKImageInfo(1240, 100, SKColorType.Bgra8888, SKAlphaType.Premul)))
                    using (SKCanvas c = new SKCanvas(bm))
                        for (int v = 0; v < 3; v++)
                        {
                            long t = RocolaOsPgMide.CpuNs();
                            for (int f = 0; f < N; f++) { float fa = f * 0.0137f % 1f; foreach (Rectangle r in bs) RbpBarraAntes(c, r, fa, false, false); }
                            antes = Math.Min(antes, (RocolaOsPgMide.CpuNs() - t) / (double)N);
                            t = RocolaOsPgMide.CpuNs();
                            for (int f = 0; f < N; f++) { float fa = f * 0.0137f % 1f; foreach (Rectangle r in bs) RocolaOsBrillaBarraPinta(c, r, fa, false, false, pincel, contornos); }
                            ahora = Math.Min(ahora, (RocolaOsPgMide.CpuNs() - t) / (double)N);
                        }
                    pincel.Dispose(); foreach (SKPath p in contornos.Values) p.Dispose();
                    Console.WriteLine("MIDE  B13: pintar las 8 barras de un cuadro: antes " + (antes / 1000.0).ToString("0.0") + " us, ahora " + (ahora / 1000.0).ToString("0.0") + " us (sin contar la subida a la tarjeta)");
                }
                // B16: una mezcla de una busqueda (12 canciones tuyas contra 10 de Spotify), 30 busquedas seguidas con los mismos nombres
                {
                    string[] tl = { "Amor Eterno", "02 Querida", "La Bikina", "El Triste (En Vivo)", "Hasta Que Te Conocí", "Se Me Olvidó Otra Vez", "No Tengo Dinero", "Abrázame Muy Fuerte",
                        "Te Lo Pido Por Favor", "Yo No Nací Para Amar", "Debo Hacerlo", "Caray" };
                    string[] ts = { "Amor Eterno - En Vivo", "Querida", "La Bikina - Remastered", "El Triste", "Hasta Que Te Conocí", "Se Me Olvidó Otra Vez (Live)", "No Tengo Dinero",
                        "Abrázame Muy Fuerte - Versión Acústica", "Te Lo Pido Por Favor", "Caray" };
                    double antes = double.MaxValue, ahora = double.MaxValue; const int N = 30; int pares = 0;
                    for (int v = 0; v < 3; v++)
                    {
                        long t = RocolaOsPgMide.CpuNs();
                        for (int b = 0; b < N; b++) foreach (string a in tl) foreach (string s in ts) { if (RbpMismaAntes(181000, a, "Juan Gabriel", s, "Juan Gabriel, Rocío Dúrcal", 181500)) pares++; }
                        antes = Math.Min(antes, (RocolaOsPgMide.CpuNs() - t) / (double)N);
                        t = RocolaOsPgMide.CpuNs();
                        for (int b = 0; b < N; b++) foreach (string a in tl) foreach (string s in ts) { if (RocolaOsMezclaMemo.Misma(181000, a, "Juan Gabriel", s, "Juan Gabriel, Rocío Dúrcal", 181500)) pares++; }
                        ahora = Math.Min(ahora, (RocolaOsPgMide.CpuNs() - t) / (double)N);
                    }
                    Console.WriteLine("MIDE  B16: «la misma grabacion» en una busqueda (120 parejas): antes " + (antes / 1000.0).ToString("0.0") + " us, ahora " + (ahora / 1000.0).ToString("0.0") + " us (" + pares + ")");
                }
                // B19: la guirnalda de pino de un cuadro a 1280x1024, colgada y quieta
                {
                    double antes, ahora; RocolaOsFiestaAmbiente.MidePino(300, out antes, out ahora);
                    Console.WriteLine("MIDE  B19: armar la guirnalda de Navidad de un cuadro (1280x1024): antes " + (antes / 1000.0).ToString("0.0") + " us, ahora " + (ahora / 1000.0).ToString("0.0") + " us");
                }
            }
            Console.WriteLine("--prueba-buscador-piezas: " + rbpBien + " bien, " + rbpMal + " mal");
            return rbpMal == 0 ? 0 : 1;
        }
        // RocolaOsMismaPorDatos (RocolaOs.SpotifyRepetida.cs) tal cual, con la duracion de la tuya ya dada
        private static bool RbpMismaAntes(int dl, string tituloLocal, string artistaLocal, string ts, string ars, int ds)
        {
            if (ds <= 0 || dl <= 0 || Math.Abs(ds - dl) > RocolaOsSpotify.CopiaToleranciaMs) return false;
            string bl = RocolaOsCalidad.TituloBase(tituloLocal), bs = RocolaOsCalidad.TituloBase(ts);
            if (bl.Length == 0 || bl != bs || RocolaOsCalidad.MarcasDe(tituloLocal) != RocolaOsCalidad.MarcasDe(ts)) return false;
            return RocolaOsCalidad.MismoArtista(artistaLocal, RocolaOsCalidad.PartesArtista(ars)) || RocolaOsCalidad.MismoArtista(ars, RocolaOsCalidad.PartesArtista(artistaLocal));
        }
    }
}
