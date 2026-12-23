// (la 59; el dueno, 22-12-2026) EL DISCO COMO UN TOP (clave disco_pedidas, encendida). Al ENTRAR a un disco sus canciones salen de la mas
// pedida a la menos; las que nadie ha pedido, despues, y los empates, en el orden del disco. Las 3 primeras llevan medalla (oro, plata,
// bronce) y un tinte de su metal; los demas numeros, circulo azul (en cola, verde), y la que suena su pastilla «SONANDO». Sin veces.
// Solo se ordena songItems (NUNCA a.Tracks) y se queda fijo mientras el disco esta abierto: si llegan mas canciones, van al final.
// Ni videos ni «Lo mas sonado». «Lo mejor de ARTISTA» (dorado o no) no se ordena, pero lleva los mismos circulos y letreros. Las cuentas, una sola funcion para la lista y la ficha rapida: las tuyas
// las de la ficha (songCounts) y las de Spotify sus ultimos 7 dias. Con la clave en 0, como antes.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsDp
    {
        internal const string F = "disco_pedidas_59", K = "disco_pedidas";
        internal const string Renglon = "Las más pedidas van primero";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F,
                Que = "el disco como un top (la 59): las mas pedidas primero, con oro, plata y bronce",
                DeFabrica = true,
                Claves = new[] { RocolaOsClave.SiNo(K, true, true, "dentro del disco, las canciones de la mas pedida a la menos, con medallas en las 3 primeras") },
            });
        }

        internal static bool Puesta { get { return RocolaOs.Activo && RocolaOs.Encendida(F) && RocolaOs.AjusteSiNo(K); } }

        // los tres metales (brillo, cuerpo, sombra y la tinta del numero), el azul y el verde de la que esta en cola
        private static readonly SKColor[][] metal =
        {
            new[] { new SKColor(255, 233, 163), new SKColor(233, 172, 44), new SKColor(154, 100, 16), new SKColor(59, 37, 2), new SKColor(255, 200, 80) },
            new[] { new SKColor(255, 255, 255), new SKColor(195, 204, 216), new SKColor(127, 138, 156), new SKColor(28, 36, 48), new SKColor(205, 218, 238) },
            new[] { new SKColor(255, 211, 173), new SKColor(207, 131, 73), new SKColor(132, 69, 28), new SKColor(46, 20, 3), new SKColor(226, 140, 80) },
        };
        internal static SKColor Tinte(int puesto) { return metal[puesto][4]; }
        internal const int Azul = 3, Verde = 4;

        // un circulo con su numero: tipo 0 a 2, medalla; Azul o Verde, el numero blanco
        internal static void Circulo(SKCanvas g, float cx, float cy, float r, int tipo, int numero, string familia)
        {
            bool medalla = tipo < 3;
            using (SKPaint p = new SKPaint { IsAntialias = true })
            {
                p.Color = SKColors.White;
                using (SKShader s = medalla
                    ? SKShader.CreateRadialGradient(new SKPoint(cx - .32f * r, cy - .44f * r), 1.8f * r, new[] { metal[tipo][0], metal[tipo][1], metal[tipo][2] }, new[] { 0f, .52f, 1f }, SKShaderTileMode.Clamp)
                    : SKShader.CreateLinearGradient(new SKPoint(cx, cy - r), new SKPoint(cx, cy + r),
                        tipo == Verde ? new[] { new SKColor(63, 207, 124), new SKColor(31, 143, 80) } : new[] { new SKColor(111, 134, 245), new SKColor(68, 86, 196) }, null, SKShaderTileMode.Clamp))
                { p.Shader = s; g.DrawCircle(cx, cy, r, p); p.Shader = null; }
                float borde = medalla ? 2f : 1.5f;
                p.Style = SKPaintStyle.Stroke; p.StrokeWidth = borde;
                p.Color = medalla ? new SKColor(255, 255, 255, 90) : tipo == Verde ? new SKColor(200, 255, 220, 153) : new SKColor(190, 205, 255, 140);
                g.DrawCircle(cx, cy, r - borde / 2, p);
                p.Style = SKPaintStyle.Fill;
                p.Color = medalla ? metal[tipo][3] : SKColors.White;
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, r * (numero < 100 ? 1.13f : .9f), true))
                {
                    var cen = new FormatoTexto { Banderas = BanderasTexto.SinPartir, Horizontal = Alinea.Centro, Vertical = Alinea.Centro };
                    TextoGdiPlus.Escribe(g, numero.ToString(), f, AjusteLetra.Suave, p, new RectangleF(cx - r - 4, cy - r, 2 * r + 8, 2 * r), cen, false, false);
                }
            }
        }
    }

    public partial class Form1
    {
        // del disco abierto: donde estaba en el disco cada renglon (null: sin ordenar)
        private int[] rocolaOsDpOrig;

        // las veces de cada ruta: las de la ficha (songCounts); las de Spotify, las de sus ultimos 7 dias (songCounts no las cuenta)
        internal IDictionary<string, int> RocolaOsDpCuentas(IList<string> rutas)
        {
            Dictionary<string, int> d = null, semana = null;
            foreach (string r in rutas)
            {
                if (r == null || !r.StartsWith("spotify:track:", StringComparison.Ordinal)) continue;
                if (d == null)
                {
                    d = new Dictionary<string, int>(songCounts, StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        DateTime ahora = DateTime.Now;
                        RocolaOsSpSemanaAsegura(ahora);
                        semana = spSemana.Suma(spSemana.Cuentas.Efectivo(ClaveNoche(ahora), RocolaOsRelojCreible(ahora)));
                    }
                    catch (Exception ex) { RocolaOs.Falla(RocolaOsDp.F, "las veces de Spotify", ex); }
                }
                int n, i = r.IndexOf('#');
                d.Remove(r);
                if (semana != null && semana.TryGetValue(i < 0 ? r : r.Substring(0, i), out n)) d[r] = n;
            }
            return d ?? songCounts;
        }

        // un disco de canciones de los de siempre (ni videos ni «Lo mas sonado»)
        private bool RocolaOsDpVa(Album a)
        {
            return RocolaOsDp.Puesta && a != null && a.TrackInfo == null && !a.IsTop && !a.TopIsVideo && currentLetter != VideoMark;
        }

        // «Lo mejor de ARTISTA», con su disco dorado o sin el: ya es una lista de lo mejor y se sigue completando sola
        private bool RocolaOsDpLoMejor(Album a)
        {
            return RocolaOsDoradoEs(a) || (a != null && rocolaOsSpCancionesDe != null && rocolaOsSpCancionesDe.ContainsKey(a));
        }

        // Llegaron canciones de Spotify con el disco abierto. Si ya habia lista, no se vuelve a ordenar: las que estan se quedan en
        // su sitio y con su medalla (se buscan por su ruta), las nuevas van al final y el cursor sigue en su cancion. Si solo estaba
        // «Cargando canciones…» (o con la clave apagada), como al entrar.
        private void RocolaOsDpLlena(Album a)
        {
            bool habia = songList != null && songList.dpLetreros && songItems.Count > 0 && !RocolaOsFichaEsFila(songItems[0] as Track);
            if (!habia)
            {
                songItems.Clear();
                for (int i = 0; i < a.Tracks.Count; i++) songItems.Add(a.Tracks[i]);
                RocolaOsDpOrdena(a);
                songSel = 0;
                return;
            }
            int n = a.Tracks.Count, medallas = 0, sel = -1;
            var orden = new List<int>(n);
            var puesta = new bool[n];
            for (int k = 0; k < songItems.Count; k++)
            {
                string ruta = (songItems[k] as Track)?.Path;
                int i = 0;
                while (i < n && (puesta[i] || a.Tracks[i].Path != ruta)) i++;
                if (i == n) continue;
                puesta[i] = true;
                if (k < songList.dpMedallas) medallas++;
                if (k == songSel) sel = orden.Count;
                orden.Add(i);
            }
            for (int i = 0; i < n; i++) if (!puesta[i]) orden.Add(i);
            songItems.Clear();
            foreach (int i in orden) songItems.Add(a.Tracks[i]);
            if (sel >= 0) songSel = sel;
            rocolaOsDpOrig = orden.ToArray();
            songList.dpMedallas = medallas;
            rocolaOsD59De = null; rocolaOsD59TituloDe = null; songList.Datos++;
        }

        // al entrar al disco: el orden y lo que llevara pintado, que se quedan fijos mientras esta abierto
        private void RocolaOsDpOrdena(Album a)
        {
            if (songList == null) return;
            rocolaOsDpOrig = null;
            songList.dpLetreros = gpuEnabled && RocolaOsDpVa(a);
            songList.dpMedallas = 0;
            int n = songItems.Count;
            if (songList.dpLetreros && !RocolaOsDpLoMejor(a) && n > 1)
            {
                var antes = songItems.ToArray();
                var rutas = new string[n];
                for (int i = 0; i < n; i++) rutas[i] = (antes[i] as Track)?.Path;
                IDictionary<string, int> cuentas = RocolaOsDpCuentas(rutas);
                var veces = new int[n];
                for (int i = 0; i < n; i++) if (rutas[i] != null) cuentas.TryGetValue(rutas[i], out veces[i]);
                int pedidas = veces.Count(v => v > 0);
                if (pedidas > 0)
                {
                    rocolaOsDpOrig = Enumerable.Range(0, n).OrderByDescending(i => veces[i]).ToArray();   // estable: empates, como en el disco
                    for (int k = 0; k < n; k++) songItems[k] = antes[rocolaOsDpOrig[k]];
                    songList.dpMedallas = Math.Min(3, pedidas);
                }
            }
            // lo guardado por lugar en la lista se rehace: los nombres, el titulo y la pagina horneada
            rocolaOsD59De = null; rocolaOsD59TituloDe = null; songList.Datos++;
        }

        // ------------------------------------------------------------------ la ficha rapida de la pared: sus numeros 1, 2 y 3, de metal
        private static bool rocolaOsDpFichaMetal;
        private IDictionary<string, int> RocolaOsDpCuentasFicha(Album a, IList<string> rutas)
        {
            rocolaOsDpFichaMetal = RocolaOsDpVa(a) && !RocolaOsDpLoMejor(a);
            return rocolaOsDpFichaMetal ? RocolaOsDpCuentas(rutas) : songCounts;
        }
        private static bool RocolaOsDpFicha(SKCanvas g, int k, RectangleF rc, int[] veces, string familia)
        {
            if (!rocolaOsDpFichaMetal || veces == null || k > 2 || k >= veces.Length || veces[k] <= 0) return false;
            RocolaOsDp.Circulo(g, rc.Left + rc.Width / 2, rc.Top + rc.Height / 2, rc.Width / 2 + 1, k, k + 1, familia);
            return true;
        }

        // ------------------------------------------------------------------ la lista del disco (se hornea con la pagina)
        private partial class SongListView
        {
            internal bool dpLetreros;      // circulos azules y los letreros (tambien sin pedidas y en el dorado)
            internal int dpMedallas;       // cuantas de las primeras llevan medalla (0: el disco no sale como top)
            private readonly Dictionary<int, SKBitmap> dpCirculos = new Dictionary<int, SKBitmap>();
            private float dpRad; private string dpFamilia;

            // EL TINTE DEL METAL bajo el renglon, que se apaga a la derecha. Con la lista transparente la pagina se compone quitandole el color
            // de fondo exacto, asi que un tinte mezclado dentro saldria como mancha del color del genero: va DEBAJO de la pagina, al componerla
            // (g2387 a g2389). Con la lista opaca, dentro de la pagina (g2383).
            private int dpVisto, dpPrevio;   // la primera cancion de la pagina de ahora y de la que se va (para el hojeo)
            // LAS MEDALLAS, igual: su orilla suave mezclada con el fondo que se quita dejaba puntitos oscuros. Con la lista
            // transparente van debajo, sobre su tinte y con su sombra, y la pagina no pinta nada en su sitio (salvo la elegida).
            private bool DpPorDebajo { get { return RocolaOs.LaRocola?.cancionesTransparentes ?? true; } }

            private void RocolaOsDpTinte(SKCanvas g, int idx, Rectangle r)
            {
                if (idx >= dpMedallas || DpPorDebajo) return;
                RocolaOsDpPintaTinte(g, idx, r);
            }
            // los tintes de la pagina de ahora o de la que se va, corrida (dx, dy) como ella
            private void RocolaOsDpDebajo(SKCanvas g, bool laQueSeVa, float dx, float dy)
            {
                if (PageStart != dpVisto) { dpPrevio = dpVisto; dpVisto = PageStart; }
                int arranque = laQueSeVa ? dpPrevio : PageStart;
                for (int idx = arranque; idx < dpMedallas && idx < arranque + RowsPerPage; idx++)
                    RocolaOsDpPintaTinte(g, idx, new Rectangle((int)dx, (idx - arranque) * RowH + (int)dy, Width, RowH));
            }
            private void RocolaOsDpPintaTinte(SKCanvas g, int idx, Rectangle r)
            {
                var caja = new SKRect(r.X + 5, r.Y + 2, r.Right - 5, r.Bottom - 3);
                SKColor c = RocolaOsDp.Tinte(idx);
#if ROCOLA_GPU
                int recorte = -1; if (pintandoGpu) { recorte = g.Save(); RecortaAlCristal(g); }
#endif
                using (SKShader s = SKShader.CreateLinearGradient(new SKPoint(caja.Left, 0), new SKPoint(caja.Right, 0), new[] { c.WithAlpha(82), c.WithAlpha(13), c.WithAlpha(0) }, new[] { 0f, .62f, 1f }, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { IsAntialias = true, Shader = s })
                    g.DrawRoundRect(caja, 12, 12, p);
                if (DpPorDebajo)
                {
                    float rad = Math.Min(11f, RowH * 0.34f);
#if ROCOLA_GPU
                    if ((Vivo & VivoGrande) != 0) rad = RadioGrande(RowH);
#endif
                    RocolaOsDpPintaCirculo(g, Filtro.Bilineal, false, false, idx, idx, rad, r.X, r.Y + RowH * 0.5f, true);
                }
#if ROCOLA_GPU
                if (recorte != -1) g.RestoreToCount(recorte);
#endif
            }

            // LA QUE SUENA Y ADEMAS ESTA EN COLA: la pastilla ambar solo con sus barritas, sin «SONANDO», para que el nombre quepa
            private int RocolaOsDpSonandoCorta(SKCanvas g, Filtro filtro, bool copia, bool medio, int idx, ref float xMarca, float cy, int hCola)
            {
                int barra = Math.Max(2, (int)Math.Round(hCola * .12f)), hueco = Math.Max(1, (int)Math.Round(hCola * .08f));
                int ancho = 4 * barra + 3 * hueco, pad = (int)(hCola * .5f), wp = ancho + 2 * pad;
                float alto = (float)Math.Round(hCola * .56f);
                xMarca -= wp;
                int px = (int)xMarca, py = (int)(cy - hCola * 0.5f);
                SKBitmap pas = Pastilla(true, wp, hCola);
                if (pas != null) Imagenes.Pinta(g, pas, new SKRect(0, 0, pas.Width, pas.Height), new SKRect(px, py, px + pas.Width, py + pas.Height), filtro, medio, copia);
#if ROCOLA_GPU
                if ((Vivo & VivoEq) != 0)   // las barritas que se mueven las pone la tarjeta, como en la pastilla larga
                {
                    eqIdx = idx; eqX = px + pad; eqW = ancho; eqH = alto; eqBarra = barra; eqHueco = hueco;
                }
                else
#endif
                {
                    float[] h = { .45f, .9f, .65f, 1f };
                    using (SKPaint p = new SKPaint { IsAntialias = true, Color = SonAmbar.Sk() })
                        for (int k = 0; k < 4; k++) g.DrawRect(px + pad + k * (barra + hueco), cy + alto / 2f - alto * h[k], barra, alto * h[k], p);
                }
                xMarca -= 8;
                return wp + 8;
            }

            // el circulo nuevo (con dpLetreros, el de XP y su numero no se pintan)
            private void RocolaOsDpCirculo(SKCanvas g, Filtro filtro, bool medio, bool copia, int idx, float rad, float cy, bool enCola)
            {
                if (!dpLetreros || (idx < dpMedallas && idx != Sel && DpPorDebajo)) return;
                RocolaOsDpPintaCirculo(g, filtro, medio, copia, idx, idx < dpMedallas ? idx : enCola ? RocolaOsDp.Verde : RocolaOsDp.Azul, rad, 0, cy, false);
            }
            private void RocolaOsDpPintaCirculo(SKCanvas g, Filtro filtro, bool medio, bool copia, int idx, int tipo, float rad, int x, float cy, bool sombra)
            {
                if (rad != dpRad || dpFamilia != Font.Familia)
                {
                    foreach (SKBitmap v in dpCirculos.Values) v.Dispose();
                    dpCirculos.Clear(); dpRad = rad; dpFamilia = Font.Familia;
                }
                int clave = idx * 16 + tipo + (sombra ? 8 : 0);
                SKBitmap b;
                if (!dpCirculos.TryGetValue(clave, out b))
                {
                    float r = tipo < 3 ? rad * 1.2f : rad + 1;
                    int lado = 2 * ((int)Math.Ceiling(r) + (sombra ? 9 : 1));
                    dpCirculos[clave] = b = Mapas.Nuevo(lado, lado);
                    using (SKCanvas t = new SKCanvas(b))
                    {
                        t.Clear(SKColors.Transparent);
                        if (sombra)   // la de la maqueta: 2 px abajo, difusa
                            using (SKMaskFilter m = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3f))
                            using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 115), MaskFilter = m })
                                t.DrawCircle(lado / 2f, lado / 2f + 2, r, p);
                        RocolaOsDp.Circulo(t, lado / 2f, lado / 2f, r, tipo, idx + 1, dpFamilia);
                    }
                }
                int px = x + (int)(16 + rad) - b.Width / 2, py = (int)Math.Round(cy) - b.Height / 2;
                Imagenes.Pinta(g, b, new SKRect(0, 0, b.Width, b.Height), new SKRect(px, py, px + b.Width, py + b.Height), filtro, medio, copia);
            }
        }
    }
}
