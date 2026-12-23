// (la 59, textos_59; cliente-uso-11, cliente-diseno-7 y -8, con la palabra «créditos») LOS TEXTOS DEL CLIENTE:
//  - sin nada sonando, la franja invita: moneda «Echa una moneda / y elige las canciones que quieras», o con creditos
//    la nota «Elige tu canción / y aprieta el botón verde»; sin 0:00 ni barra vacia;
//  - las pastillas «1 moneda = N créditos» (N es lo que de verdad da una moneda) y «Créditos 8»;
//  - los avisos y letreros del cliente, con acentos y una sola frase: «Echa una moneda».
// Con la clave en 0 cada funcion devuelve lo de XP tal cual.
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsT59
    {
        // lo que se ve hoy -> como se ve con textos_59 (el texto entero)
        private static readonly string[][] Enteros =
        {
            new[] { "Inserta una moneda", "Echa una moneda" },
            new[] { "Espera un momento y vuelve a intentarlo", "Espera un momento" },   // (23-12-2026) entero no cabia en el aviso: «Espera un momento y vuelve a inten…»
            new[] { "Esa cancion ya va seguida", "Esa canción ya va seguida" },
            new[] { "Reanudando la musica", "Reanudando la música" },
            new[] { "Creditos borrados", "Créditos borrados" },
            new[] { "Carpetas actualizadas: escaneando musica...", "Carpetas actualizadas: escaneando música..." },
            new[] { "Esa no esta en la rocola", "Esa no está en la rocola" },
            new[] { "Se acabo el modo noche: vuelve el volumen de siempre", "Se acabó el modo noche: vuelve el volumen de siempre" },
            new[] { "Vigia de pantalla reactivado", "Vigía de pantalla reactivado" },
            new[] { "Cargando musica...", "Cargando música..." },
            new[] { "toca un boton para elegir", "toca un botón para elegir" },
            new[] { "No encontre musica. Conecta el disco donde este y eligelo en la ventana que se abre.", "No encontré música. Conecta el disco donde esté y elígelo en la ventana que se abre." },
            new[] { "Esperando el disco de musica para restaurar creditos y cola...", "Esperando el disco de música para restaurar créditos y cola..." },
            new[] { "La siguiente cancion la eliges tu", "La siguiente canción la eliges tú" },
            new[] { "LO MAS SONADO", "LO MÁS SONADO" },
            new[] { "ALBUM", "ÁLBUM" },
            new[] { "CANCION", "CANCIÓN" },
        };
        // trozos (al principio o en medio)
        private static readonly string[][] Trozos =
        {
            new[] { "credito devuelto", "crédito devuelto" },
            new[] { "Cancion agregada", "Canción agregada" },
            new[] { "Tu cancion es ", "Tu canción es " },
            new[] { "La ayuda no esta disponible", "La ayuda no está disponible" },
            new[] { "Buscando musica en: ", "Buscando música en: " },
            new[] { " carpetas mas)", " carpetas más)" },
            new[] { "Diagnostico terminado", "Diagnóstico terminado" },
        };

        internal static string Texto(string t)
        {
            if (string.IsNullOrEmpty(t) || !RocolaOsVista59.Textos) return t;
            foreach (string[] p in Enteros) if (t == p[0]) return p[1];
            // «+4 creditos» y «+1 creditos»
            if (t[0] == '+' && t.EndsWith(" creditos", StringComparison.Ordinal))
            {
                string n = t.Substring(1, t.Length - 10);
                return "+" + n + (n == "1" ? " crédito" : " créditos");
            }
            foreach (string[] p in Trozos) if (t.Contains(p[0])) t = t.Replace(p[0], p[1]);
            return t;
        }
        internal static string Encabezado(int count)
        {
            bool a = RocolaOsVista59.Textos;
            return "A CONTINUACI" + (a ? "Ó" : "O") + "N  /  " + count + (count == 1 ? (a ? " CANCIÓN" : " CANCION") : " CANCIONES");
        }
        internal static string Pagina { get { return RocolaOsVista59.Textos ? "Página " : "Pagina "; } }
        internal static string PaginaChica { get { return RocolaOsVista59.Textos ? "página " : "pagina "; } }
        internal static bool SpCaido;   // (D1) callada esperando a Spotify: la franja dice solo eso (RocolaOs.SpotifyEspera.cs)
        internal static string Titulo(string xp, bool hayCreditos) { return SpCaido ? RocolaOsSpDisp.AvisoCorto : !RocolaOsVista59.Textos ? xp : hayCreditos ? "Elige tu canción" : "Echa una moneda"; }
        internal static string Sub(string xp, bool hayCreditos) { return SpCaido ? "" : !RocolaOsVista59.Textos ? xp : hayCreditos ? "y aprieta el botón verde" : "y elige las canciones que quieras"; }
    }

    public partial class Form1
    {
        private partial class PastillaView
        {
            private static bool RocolaOsT59EsMoneda(string e) { return e != null && e.StartsWith("1 moneda = ", StringComparison.Ordinal); }
            // lo lleno de la pastilla: la dorada de la moneda, la morada de la fiesta (RocolaOs.ModoFiesta.cs) y las demas
            private static int RocolaOsT59Alfa(string e) { return RocolaOsT59EsMoneda(e) ? 120 : e != null && (e.StartsWith("Fiesta:", StringComparison.Ordinal) || e.StartsWith("Libres", StringComparison.Ordinal)) ? 205 : 52; }
        }

        // g1903 (Form1.Video.cs, UpdateNowPlayingUI)
        private string RocolaOsT59Nada() { return RocolaOsT59.Titulo("Nada reproduciendose", RocolaOsCredVe > 0); }
        private string RocolaOsT59NadaSub() { return !RocolaOsT59.SpCaido && RocolaOsFiestaLibreVa && RocolaOsVista59.Textos ? "Hoy todas son libres, sin moneda" : RocolaOsT59.Sub("", RocolaOsCredVe > 0); }

        // g2210 (AcabadoGpu.cs, TituloSinPista): «04 Cancion» (dos cifras, la primera cero) es la pista, igual que en el reposo y en el disco
        internal static bool RocolaOsT59SinCero(ref string titulo)
        {
            if (RocolaOsD59b.Limpio(ref titulo)) return true;   // (la 59, dudas_59) «19 Perfidia» en su lugar 19, como en la fila
            if (!RocolaOsVista59.Textos) return false;
            string sin = RocolaOsRep59SinCero(titulo);
            if (sin.Length == titulo.Length) return false;
            titulo = sin; return true;
        }

        // g1904 (Form1.Datos.cs, UpdateCredits): la pastilla y, si no suena nada, lo que dice la franja
        private void RocolaOsT59Pastilla()
        {
            if (RocolaOsFiestaPastilla()) { if (nowPlaying == null && lblNowTop != null && RocolaOsVista59.Textos) { nowFullText = RocolaOsT59Nada(); nowArtista = RocolaOsT59NadaSub(); PositionMejorada(); } return; }
            if (!RocolaOsVista59.Textos) return;
            if (credits <= 0) pastCred.Etiqueta = "1 moneda = " + CreditsPerCoin + (CreditsPerCoin == 1 ? " crédito" : " créditos");
            else pastCred.Etiqueta = "Créditos";
            if (nowPlaying == null && lblNowTop != null) { nowFullText = RocolaOsT59Nada(); nowArtista = RocolaOsT59NadaSub(); PositionMejorada(); }
        }
        private int RocolaOsT59Aire() { return !RocolaOsVista59.Textos ? 0 : ClientSize.Width >= 1280 && ClientSize.Height >= 1024 ? 8 : 6; }   // (a 1024x768, 6: el marco no corta los numeros)
        private int RocolaOsT59Frase(int alto) { return RocolaOsVista59.Textos && alto < 900 ? 3 : 0; }   // (g2540) la frase de la atraccion, 3 puntos arriba de la guia
        private void RocolaOsT59Estado() { if (lblStatus != null && lblStatus.Text.Length > 0) lblStatus.Text = RocolaOsT59.Texto(lblStatus.Text); }

        // la franja sin nada sonando: la que invita (no en la atraccion, que es pantalla limpia)
        private bool RocolaOsT59Sola { get { return nowPlaying == null && RocolaOsVista59.Textos && lblNowTop != null && lblNow != null && miniCube != null; } }

#if ROCOLA_GPU
        // g1906 (Form1.Video.cs, la franja): pinta la invitacion en lugar del titulo, el artista y lo que sigue
        private bool RocolaOsT59Invita(SKCanvas g, AjusteLetra ajuste)
        {
            if (!RocolaOsT59Sola) return false;
            float k = Math.Max(.82f, Math.Min(1.4f, ClientSize.Height / 1024f));
            bool cr = RocolaOsCredVe > 0;
            Rectangle cubo = miniCube.Bounds;
            float lado = Math.Min(cubo.Width, 62f * k);
            float x = cubo.Left + Math.Max(0f, (cubo.Width - lado) / 2f), y = lblNowTop.Top + 4f * k;
            if (cr) RocolaOsDibujaNota(g, x, y, lado, Color.FromArgb(125, 240, 176)); else RocolaOsDibujaMoneda(g, x, y, lado);
            float tx = lblNowTop.Left;
            using (Rocola.Nativo.Letra ft = Rocola.Nativo.Letra.EnPixeles(lblNowTop.Font.Familia, 30f * k, true))
            using (Rocola.Nativo.Letra fs = Rocola.Nativo.Letra.EnPixeles(lblNowTop.Font.Familia, 19f * k, true))
            {
                RocolaOsTextoSombra(g, ajuste, RocolaOsT59.Titulo("", cr), ft, Color.FromArgb(125, 240, 168), tx - 2f, lblNowTop.Top, 600f * k);
                RocolaOsTextoSombra(g, ajuste, RocolaOsFiestaLibreVa && !RocolaOsT59.SpCaido ? "Hoy todas son libres, sin moneda" : RocolaOsT59.Sub("", cr), fs, Color.FromArgb(223, 232, 255), tx, lblNowTop.Top + 40f * k, 600f * k);
            }
            return true;
        }
#endif
        // un renglon con su sombra, sin partir
        internal static void RocolaOsTextoSombra(SKCanvas g, AjusteLetra ajuste, string t, Rocola.Nativo.Letra f, Color c, float x, float y, float ancho)
        {
            FormatoTexto una = new FormatoTexto(); una.Banderas = BanderasTexto.SinPartir; una.Corte = CorteTexto.PuntosPorLetra;
            float alto = f.AltoRenglon + 4f;
            using (SKPaint s = new SKPaint { Color = Color.FromArgb(165, 0, 0, 0).Sk() })
                TextoGdiPlus.Escribe(g, t, f, ajuste, s, new RectangleF(x + 1f, y + 2f, ancho, alto), una, false, false);
            using (SKPaint p = new SKPaint { Color = c.Sk() })
                TextoGdiPlus.Escribe(g, t, f, ajuste, p, new RectangleF(x, y, ancho, alto), una, false, false);
        }

        // la moneda dorada de la maqueta (96 x 96 de diseno)
        internal static void RocolaOsDibujaMoneda(SKCanvas g, float x, float y, float lado)
        {
            int st = g.Save(); g.Translate(x, y); g.Scale(lado / 96f);
            using (SKPaint p = new SKPaint { IsAntialias = true })
            {
                p.Color = new SKColor(0x7d, 0x54, 0x10); g.DrawCircle(48, 50, 42, p);
                p.Color = new SKColor(0xf3, 0xc1, 0x4b); g.DrawCircle(48, 46, 42, p);
                using (SKPath luz = SKPath.ParseSvgPathData("M48 4a42 42 0 0142 42 42 42 0 01-9 26A62 62 0 0030 8 42 42 0 0148 4z")) { p.Color = new SKColor(0xff, 0xe0, 0x8a); g.DrawPath(luz, p); }
                p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 3; p.Color = new SKColor(0xa8, 0x75, 0x1c); g.DrawCircle(48, 46, 32, p);
                p.StrokeWidth = 6; p.StrokeCap = SKStrokeCap.Round; p.StrokeJoin = SKStrokeJoin.Round; p.Color = new SKColor(0x8a, 0x5a, 0x10);
                using (SKPath n = SKPath.ParseSvgPathData("M40 64V31l22-5v31")) g.DrawPath(n, p);
                p.Style = SKPaintStyle.Fill; g.DrawCircle(34, 64, 7, p); g.DrawCircle(56, 58, 7, p);
            }
            g.RestoreToCount(st);
        }

        // la nota de «elige tu canción» (24 x 24 de diseno)
        internal static void RocolaOsDibujaNota(SKCanvas g, float x, float y, float lado, Color c)
        {
            int st = g.Save(); g.Translate(x, y); g.Scale(lado / 24f);
            using (SKPaint p = new SKPaint { IsAntialias = true, Color = c.Sk(), Style = SKPaintStyle.Stroke, StrokeWidth = 2, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round })
            {
                using (SKPath n = SKPath.ParseSvgPathData("M9 18V6l10-2v12")) g.DrawPath(n, p);
                p.Style = SKPaintStyle.Fill; g.DrawCircle(6.5f, 18, 2.8f, p); g.DrawCircle(16.5f, 16, 2.8f, p);
            }
            g.RestoreToCount(st);
        }
    }
}
