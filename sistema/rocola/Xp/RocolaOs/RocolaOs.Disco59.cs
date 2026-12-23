// (la 59, disco_59; maqueta r-disco aprobada) EL DISCO ABIERTO: el nombre entero sin el numero repetido (y si no cabe, letra mas
// chica antes de deslizarse), el titulo con sus datos sobre una sombra, la duracion chica, las marcas sobre fondo oscuro, las
// barritas en el circulo de la que suena y los botones grandes. Solo cambia lo que se dibuja: ni rutas ni nombres que usa la cola.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsD59
    {
        // ------------------------------------------------------------------ el numero de pista
        // «01 Titulo», «01 - Titulo», «1. Titulo», «1-01 Titulo»: devuelve el numero (o -1), donde empieza el titulo y si el
        // separador es mas que un espacio
        internal static int Pista(string s, out int desde, out bool conSigno, out int cifras)
        {
            desde = 0; conSigno = false; cifras = 0;
            if (string.IsNullOrEmpty(s)) return -1;
            int i = 0;
            if (s.Length > 4 && char.IsDigit(s[0]) && s[1] == '-' && char.IsDigit(s[2]) && char.IsDigit(s[3])) i = 2;   // disco-pista
            int ini = i;
            while (i < s.Length && char.IsDigit(s[i])) i++;
            cifras = i - ini;
            if (cifras < 1 || cifras > 3 || i >= s.Length) return -1;
            int n = int.Parse(s.AsSpan(ini, cifras));
            bool espacio = false;
            while (i < s.Length && s[i] == ' ') { i++; espacio = true; }
            if (i < s.Length && (s[i] == '-' || s[i] == '.' || s[i] == ')' || s[i] == '_' || s[i] == '–'))
            {
                if (s[i] == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])) return -1;   // «3.14»
                i++; conSigno = true;
                while (i < s.Length && s[i] == ' ') i++;
            }
            else if (!espacio) return -1;                                                  // «1979», «2Pac»
            if (i >= s.Length || s[i] == '%') return -1;                                    // «100 % Mexicano»
            desde = i;
            return n;
        }

        // los nombres de un disco como se ven: sin el numero solo si es seguro que lo es (coincide con su lugar, o todas lo traen)
        internal static string[] Limpia(IList<string> nombres)
        {
            int total = nombres.Count;
            var num = new int[total]; var desde = new int[total]; var signo = new bool[total]; var cifras = new int[total];
            int conNumero = 0, enSuLugar = 0; var vistos = new HashSet<int>(); bool distintos = true;
            for (int i = 0; i < total; i++)
            {
                num[i] = Pista(nombres[i], out desde[i], out signo[i], out cifras[i]);
                if (num[i] < 0 || (!signo[i] && cifras[i] < 2)) continue;
                conNumero++;
                if (num[i] == i + 1) enSuLugar++;
                if (!vistos.Add(num[i])) distintos = false;
            }
            bool todas = total >= 3 && conNumero == total && distintos;
            var sale = new string[total];
            for (int i = 0; i < total; i++)
            {
                bool quita = num[i] >= 0 && (signo[i] || cifras[i] >= 2)
                    && (todas || (num[i] == i + 1 && (signo[i] || enSuLugar >= 2 || total == 1)));   // (un disco de una cancion: su «01»)
                sale[i] = quita ? nombres[i].Substring(desde[i]) : nombres[i];
            }
            return sale;
        }
    }

    public partial class Form1
    {
        private Album rocolaOsD59De; private int rocolaOsD59Cuantas = -1; private string[] rocolaOsD59Nombres;

        // el disco abierto lleva lo nuevo: no los de videos, ni los de «lo mas sonado» ni el dorado (tienen su rotulo)
        private bool RocolaOsD59Va(Album a)
        {
            return a != null && RocolaOsVista59.Disco && gpuEnabled && a.TrackInfo == null && !a.IsTop && currentLetter != VideoMark && (!RocolaOsDoradoEs(a) || RocolaOsDudas59.Va);
        }

        // g1930 (Form1.cs, songList.GetText)
        private string RocolaOsD59Nombre(int i, string deXp)
        {
            if (!RocolaOsVista59.Disco || currentAlbum == null || currentAlbum.TrackInfo != null || currentAlbum.IsTop || i < 0 || i >= songItems.Count) return deXp;
            if (RocolaOsFichaEsFila(songItems[i] as Track)) return deXp;   // (23-12-2026) «Cargando canciones…» no se guarda: ese texto cambia, y con una sola cancion (la misma cuenta) se quedaba puesto en su lugar
            if (!ReferenceEquals(rocolaOsD59De, currentAlbum) || rocolaOsD59Cuantas != songItems.Count)
            {
                var n = new string[songItems.Count];
                // se limpian en el orden del disco (el numero de pista se compara con su lugar) aunque la lista salga como top
                int[] orig = rocolaOsDpOrig != null && rocolaOsDpOrig.Length == n.Length ? rocolaOsDpOrig : null;
                for (int k = 0; k < n.Length; k++) n[orig != null ? orig[k] : k] = songItems[k].ToString();
                string[] limpios = RocolaOsD59.Limpia(n);
                rocolaOsD59Nombres = new string[n.Length];
                for (int k = 0; k < n.Length; k++) rocolaOsD59Nombres[k] = limpios[orig != null ? orig[k] : k];
                rocolaOsD59De = currentAlbum; rocolaOsD59Cuantas = songItems.Count;
            }
            return rocolaOsD59Nombres[i];
        }

        // ------------------------------------------------------------------ las letras de la lista
        private partial class SongListView
        {
            private readonly Dictionary<int, Rocola.Nativo.Letra> rocolaOsD59Letras = new Dictionary<int, Rocola.Nativo.Letra>();
            private float rocolaOsD59DurDe;

            private Rocola.Nativo.Letra RocolaOsD59A(int centesimas)   // la letra de la lista, al tanto por ciento pedido
            {
                int clave = (int)(Font.Tamano * centesimas);
                Rocola.Nativo.Letra l;
                if (!rocolaOsD59Letras.TryGetValue(clave, out l))
                {
                    float t = clave / 100f;
                    rocolaOsD59Letras[clave] = l = Font.UnidadPixel ? Rocola.Nativo.Letra.EnPixeles(Font.Familia, t, Font.Negrita) : Rocola.Nativo.Letra.EnPuntos(Font.Familia, t, Font.Negrita);
                }
                return l;
            }

            internal void RocolaOsD59Olvida() { durCuerpo = -1f; }   // se toco el interruptor: el hueco de la duracion se mide otra vez

            // g1931: la letra del nombre: la de siempre; si no cabe, hasta un 74 %; si ni asi, la de siempre (y se desliza)
            private Rocola.Nativo.Letra RocolaOsD59Letra(AjusteLetra ajuste, string texto, int ancho)
            {
                if (!RocolaOsVista59.Disco || RocolaOsD59Cabe(ajuste, texto, Font, ancho)) return Font;
                for (int pc = 92; pc >= 72; pc -= 4)
                {
                    Rocola.Nativo.Letra l = RocolaOsD59A(pc);
                    if (RocolaOsD59Cabe(ajuste, texto, l, ancho)) return l;
                }
                return Font;
            }
            // se mide como lo mide lo que desliza (TextoConCinta: con el aire de GDI+): con la otra medida una letra «cabia» y aun asi deslizaba
            private static bool RocolaOsD59Cabe(AjusteLetra ajuste, string texto, Rocola.Nativo.Letra f, int ancho)
            { return AnchoTexto(ajuste, texto, f) <= ancho && TextoGdiPlus.Mide(texto ?? "", f, ajuste, SizeF.Empty, null).Width <= ancho - 1; }
            // g1932 y g1933: la duracion, mas chica
            private Rocola.Nativo.Letra RocolaOsD59LetraDur() { return RocolaOsVista59.Disco ? RocolaOsD59A(72) : Font; }

            // g1934 y g1935: las barritas de la que suena, dentro del circulo del numero. true = ya esta (no se pinta lo de XP)
            private bool RocolaOsD59Barras(SKCanvas g, int idx, float rad, float cy, bool quietas)
            {
                if (!RocolaOsVista59.Disco || dpLetreros) return false;   // (disco_pedidas: la que suena lleva su pastilla y conserva el numero)
                float barra = Math.Max(2f, (float)Math.Round(rad * .2f)), hueco = Math.Max(1f, (float)Math.Round(rad * .12f));
                float ancho = 4 * barra + 3 * hueco, alto = (float)Math.Round(rad * .95f);
                float x = (float)Math.Round(16 + rad - ancho / 2f);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(8, 12, 24, 195) }) g.DrawCircle(16 + rad, cy, rad, p);
                if (quietas)   // sin ecualizador: cuatro barritas quietas
                {
                    float[] h = { .45f, .9f, .65f, 1f };
                    using (SKPaint p = new SKPaint { IsAntialias = true, Color = SonAmbar.Sk() })
                        for (int k = 0; k < 4; k++) g.DrawRect(x + k * (barra + hueco), cy + alto / 2f - alto * h[k], barra, alto * h[k], p);
                }
                else { eqIdx = idx; eqX = x; eqW = ancho; eqH = alto; eqBarra = (int)barra; eqHueco = (int)hueco; }
                return true;
            }
        }

        // ------------------------------------------------------------------ el titulo del disco con sus datos
        private SKBitmap rocolaOsD59Titulo; private Album rocolaOsD59TituloDe; private int rocolaOsD59TituloW, rocolaOsD59TituloH, rocolaOsD59TituloN;

        // cuantas canciones hay de verdad: el renglon «Cargando canciones…» (o «Spotify no disponible ahora») no cuenta. Contandolo, el titulo decia «1 canción» de
        // un disco vacio, y al llegar una sola el numero no cambiaba y el titulo no se rehacia
        private int RocolaOsD59Cuantas { get { return songItems.Count == 1 && RocolaOsFichaEsFila(songItems[0] as Track) ? 0 : songItems.Count; } }
        private string RocolaOsD59DatosDorado { get { int n = RocolaOsD59Cuantas; return (n == 0 ? "" : n == 1 ? "1 canción · " : n + " canciones · ") + "Las más conocidas"; } }

        // se pinta (en coordenadas de panelSongs) despues de lblAlbum, que con esto va transparente
        private void RocolaOsD59PintaTitulo(SKCanvas g)
        {
            Album a = currentAlbum;
            if (!RocolaOsD59Va(a) || songList == null || panelSongs == null) return;
            int ancho = Math.Max(200, songList.Left - 36);
            if (RocolaOsDudas59.Va && RocolaOsDoradoNombre(a) != null && songItems.Count <= 10) ancho = Math.Max(ancho, (int)(650 * RocolaOsD59Escala()));   // (dudas_59) el dorado no tiene paginas: el nombre grande puede pasar por donde iba «PAGINA 1/2»
            int alto = (int)(200 * RocolaOsD59Escala());
            if (rocolaOsD59Titulo == null || !ReferenceEquals(rocolaOsD59TituloDe, a) || rocolaOsD59TituloW != ancho || rocolaOsD59TituloH != alto || rocolaOsD59TituloN != RocolaOsD59Cuantas)
            {
                if (rocolaOsD59Titulo != null) rocolaOsD59Titulo.Dispose();
                rocolaOsD59Titulo = RocolaOsD59HorneaTitulo(a, ancho, alto);
                rocolaOsD59TituloDe = a; rocolaOsD59TituloW = ancho; rocolaOsD59TituloH = alto; rocolaOsD59TituloN = RocolaOsD59Cuantas;
            }
            // arriba de los botones no: 68 px (a 1024 de alto) desde el borde de la ventana
            g.DrawBitmap(rocolaOsD59Titulo, 26 - panelSongs.Left - 12, (int)(74 * RocolaOsD59Escala()) - panelSongs.Top - 12);
        }
        private float RocolaOsD59Escala() { return Math.Max(.78f, Math.Min(1.4f, ClientSize.Height / 1024f)); }

        private SKBitmap RocolaOsD59HorneaTitulo(Album a, int ancho, int alto)
        {
            float k = RocolaOsD59Escala();
            string nombre = !string.IsNullOrEmpty(a.Name) ? a.Name : a.Artist ?? "";
            string artista = !string.IsNullOrEmpty(a.Name) ? a.Artist ?? "" : "";
            string datos = RocolaOsD59Datos(a);
            string dorado = RocolaOsDudas59.Va ? RocolaOsDoradoNombre(a) : null;   // (dudas_59) el disco dorado, con el mismo encabezado
            if (dorado != null) { nombre = "Lo mejor de " + dorado; artista = dorado; datos = RocolaOsD59DatosDorado; }
            string familia = lblAlbum.Font.Familia;
            AjusteLetra aj = AjusteLetra.SuaveAjustada;
            // el nombre: en un renglon hasta 26 px; si no, en dos a 28
            float px = 35f * k;
            while (px > 27f * k && RocolaOsD59Ancho(nombre, familia, px, aj) > ancho) px -= 1.5f * k;
            var renglones = new List<string>();
            if (RocolaOsD59Ancho(nombre, familia, px, aj) <= ancho) renglones.Add(nombre);
            else
            {
                px = 28f * k;
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, px, true))
                {
                    renglones.AddRange(RocolaOsDosRenglones(nombre, f, aj, ancho));
                }
            }
            SKBitmap letras = Mapas.Nuevo(ancho + 24, alto);
            using (SKCanvas g = new SKCanvas(letras))
            {
                float y = 12;
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, px, true))
                    foreach (string r in renglones) { RocolaOsD59Escribe(g, aj, r, f, Color.White, 12, y, ancho); y += px * 1.14f; }
                y += (renglones.Count > 1 ? 0f : 6f * k);
                if (artista.Length > 0)
                    using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, 23f * k, true)) { RocolaOsD59Escribe(g, aj, artista, f, Color.FromArgb(213, 236, 140), 13, y, ancho); y += 31f * k; }
                if (datos.Length > 0)
                {
                    float pd = 17f * k;
                    while (pd > 13f * k && RocolaOsD59Ancho(datos, familia, pd, aj) > ancho) pd -= 1f;
                    using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, pd, true)) RocolaOsD59Escribe(g, aj, datos, f, Color.FromArgb(214, 223, 238), 13, y, ancho);
                    y += 23f * k;
                }
                if (songList.dpMedallas > 0)   // (disco_pedidas) solo cuando de verdad se ordeno
                {
                    float pt = 19f * k;
                    while (pt > 13f * k && RocolaOsD59Ancho(RocolaOsDp.Renglon, familia, pt, aj) > ancho) pt -= 1f;
                    using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, pt, true)) RocolaOsD59Escribe(g, aj, RocolaOsDp.Renglon, f, Color.FromArgb(255, 210, 122), 13, y, ancho);
                }
            }
            // la sombra es de la letra, difusa: el cielo y la luna no cambian
            SKBitmap sale = Mapas.Nuevo(ancho + 24, alto);
            using (SKCanvas g = new SKCanvas(sale))
            using (SKImageFilter sombra = SKImageFilter.CreateDropShadowOnly(0, 2, 5f, 5f, new SKColor(0, 0, 0, 235)))
            using (SKPaint p = new SKPaint { ImageFilter = sombra })
            {
                g.DrawBitmap(letras, 0, 0, p);
                g.DrawBitmap(letras, 0, 0, p);
                g.DrawBitmap(letras, 0, 0);
            }
            letras.Dispose();
            return sale;
        }
        private static float RocolaOsD59Ancho(string t, string familia, float px, AjusteLetra aj)
        {
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, px, true)) return TextoGdiPlus.Mide(t, f, aj, SizeF.Empty, null).Width;
        }
        private static void RocolaOsD59Escribe(SKCanvas g, AjusteLetra aj, string t, Rocola.Nativo.Letra f, Color c, float x, float y, float ancho)
        {
            FormatoTexto una = new FormatoTexto(); una.Banderas = BanderasTexto.SinPartir; una.Corte = CorteTexto.PuntosPorLetra;
            using (SKPaint p = new SKPaint { Color = c.Sk() }) TextoGdiPlus.Escribe(g, t, f, aj, p, new RectangleF(x, y, ancho, f.AltoRenglon + 4f), una, false, false);
        }

        // un texto en dos renglones por palabras; el segundo, con puntos si tampoco cabe
        internal static List<string> RocolaOsDosRenglones(string t, Rocola.Nativo.Letra f, AjusteLetra aj, float ancho)
        {
            var sale = new List<string>();
            string[] p = (t ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string uno = ""; int i = 0;
            for (; i < p.Length; i++)
            {
                string prueba = uno.Length == 0 ? p[i] : uno + " " + p[i];
                if (uno.Length > 0 && TextoGdiPlus.Mide(prueba, f, aj, SizeF.Empty, null).Width > ancho) break;
                uno = prueba;
            }
            sale.Add(uno);
            if (i < p.Length) sale.Add(string.Join(" ", p, i, p.Length - i));
            return sale;
        }

        // «1994 · 12 canciones · 41 min · Regional»: lo que no se sabe, no sale
        private string RocolaOsD59Datos(Album a)
        {
            var l = new List<string>(4);
            Dictionary<string, int> anios = RocolaOsAnios.Publicado;
            if (anios != null)
            {
                var votos = new Dictionary<int, int>(); int anio = 0, mas = 0;
                foreach (Track t in a.Tracks)
                {
                    int dato; if (t.Path == null || !anios.TryGetValue(t.Path, out dato)) continue;
                    int y = RocolaOsAnios.AnioDe(dato); if (y == 0) continue;
                    int v; votos.TryGetValue(y, out v); votos[y] = ++v;
                    if (v > mas) { mas = v; anio = y; }
                }
                if (anio > 0) l.Add(anio.ToString());
            }
            int n = a.Tracks.Count;
            if (n > 0) l.Add(n == 1 ? "1 canción" : n + " canciones");
            float total = 0f; bool todas = n > 0;
            foreach (Track t in a.Tracks)
            {
                float s = SegundosDe(t.Path);
                if (s <= 0f) { todas = false; break; }
                total += s;
            }
            if (todas && total >= 30f) l.Add(Math.Max(1, (int)Math.Round(total / 60f)) + " min");
            foreach (Track t in a.Tracks)
            {
                string gen = GeneroDeCancion(t, a);
                if (!string.IsNullOrEmpty(gen) && gen != "Otros") { l.Add(RocolaOsGenero.Visto(gen)); break; }
            }
            return string.Join(" · ", l);
        }
    }
}
