// ROCOLA OS (la 55, encargo de claude/55-telefono): F35, LOS ANUNCIOS DEL BAR (clave anuncio_bar, apagada de fabrica). Las maquetas aprobadas:
// Pruebas/RocolaOs/maquetas-55/f35-*.png y lo que el dueno eligio al final de TEXTOS.md.
//   En el telefono (solo el DUENO): «Y mas» -> «Anuncios del bar»: encendido, el texto (hasta 60 letras, solo texto), los dias, desde y hasta, y «Guardar».
//   UNO A LA VEZ: se guarda en rocola_anuncio_bar.txt de los datos (no lleva nada de nadie: el texto, los dias y las horas).
//   En la rocola, con su etiqueta «AVISO DEL BAR» y su borde dorado:
//     - en la atraccion, entre los avisos que se turnan cada 5 s bajo la ficha del disco (un mensajero del escaparate, gancho g136 de siempre: su
//       turno queda en blanco en la textura de XP y aqui se pinta la capsula en ese sitio, con el mismo fundido);
//     - en el reposo con musica, arriba al centro (la capa «antes del estado», gancho g138 de siempre).
//   Nunca mientras alguien elige (la calma del cielo: RocolaOsCieloEscena.Eligiendo); se va y vuelve con un fundido.
// Sin ganchos nuevos. Lo que pide memoria (la imagen de la capsula) se hace solo cuando cambia el texto o el alto de la pantalla, fuera del cuadro
// (Prepara); en cada cuadro solo se mira un numero y se dibuja un cuadro con su textura. El horario se mira una vez por segundo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // lo guardado (una foto que no cambia: la pantalla la lee sin cerrojo)
    internal sealed class RocolaOsAnuncioDatos
    {
        internal bool Encendido;
        internal string Texto = "";
        internal int Dias = 0x7F;          // bit 0 lunes ... bit 6 domingo
        internal int Desde = 18 * 60, Hasta = 21 * 60;   // minutos del dia; Desde == Hasta: todo el dia
    }

    internal static class RocolaOsAnuncioBar
    {
        internal const string Clave = "anuncio_bar", Archivo = "rocola_anuncio_bar.txt";
        internal const int MaxLetras = 60;
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsTelefono.Nombre) && RocolaOs.AjusteSiNo(Clave); } }

        private static readonly object cerrojo = new object();
        private static RocolaOsAnuncioDatos datos;
        internal static int Version;   // sube al guardar (la pantalla vuelve a hornear)
        internal static string RutaPrueba;   // (pruebas) otro archivo

        private static string Ruta { get { return RutaPrueba ?? RocolaOs.Datos(Archivo); } }

        internal static RocolaOsAnuncioDatos Datos
        {
            get
            {
                RocolaOsAnuncioDatos d = Volatile.Read(ref datos);
                if (d != null && !lectura.Toca(true)) return d;
                lock (cerrojo) { if (lectura.Toca(datos != null)) Volatile.Write(ref datos, Carga()); return datos; }
            }
        }
        // (la 65, K-1) si el anuncio no se pudo leer se vuelve a leer a los 2 s y al cambiarlo; antes no salia hasta reabrir, y cambiar solo la hora borraba el texto
        private static readonly RocolaOsNoPisa lectura = new RocolaOsNoPisa(RocolaOsTelefono.Nombre);
        private static RocolaOsAnuncioDatos ParaCambiar()
        {
            RocolaOsAnuncioDatos d = Datos;
            lock (cerrojo) if (lectura.Mala) { Volatile.Write(ref datos, d = Carga()); lectura.Aparta(Ruta, true); }
            return d;
        }

        private static RocolaOsAnuncioDatos Carga()
        {
            RocolaOsAnuncioDatos d = new RocolaOsAnuncioDatos();
            try
            {
                string r = Ruta;
                foreach (string l in lectura.Lee(r))
                {
                    int e = l.IndexOf('='); if (e <= 0) continue;
                    string k = l.Substring(0, e).Trim(), v = l.Substring(e + 1);
                    int n;
                    switch (k)
                    {
                        case "encendido": d.Encendido = v.Trim() == "1"; break;
                        case "texto": d.Texto = Limpia(v); break;
                        case "dias": if (int.TryParse(v.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n)) d.Dias = n & 0x7F; break;
                        case "desde": if (Minutos(v.Trim(), out n)) d.Desde = n; break;
                        case "hasta": if (Minutos(v.Trim(), out n)) d.Hasta = n; break;
                    }
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "leer el anuncio del bar", ex); }
            return d;
        }

        // «18:00» o «1080» -> minutos del dia
        internal static bool Minutos(string s, out int m)
        {
            m = 0; if (string.IsNullOrEmpty(s)) return false;
            int dp = s.IndexOf(':'), h, mi;
            if (dp > 0)
            {
                if (!int.TryParse(s.Substring(0, dp), NumberStyles.None, CultureInfo.InvariantCulture, out h) || !int.TryParse(s.Substring(dp + 1), NumberStyles.None, CultureInfo.InvariantCulture, out mi)) return false;
                if (h < 0 || h > 23 || mi < 0 || mi > 59) return false;
                m = h * 60 + mi; return true;
            }
            if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out m)) return false;
            return m >= 0 && m < 24 * 60;
        }
        internal static string Hora(int m) { return (m / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (m % 60).ToString("00", CultureInfo.InvariantCulture); }

        // EL TEXTO QUE LLEGA DEL TELEFONO ES SOLO TEXTO: sin saltos ni caracteres de control o de formato (ni los que voltean el texto), los espacios
        // juntos en uno, y como mucho 60 letras (letras de verdad: un acento o un emoji cuentan uno)
        internal static string Limpia(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder b = new StringBuilder(s.Length);
            bool esp = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                UnicodeCategory cat = char.GetUnicodeCategory(c);
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { b.Append(c).Append(s[i + 1]); i++; esp = false; }
                    continue;
                }
                if (char.IsLowSurrogate(c)) continue;
                if (char.IsWhiteSpace(c) || cat == UnicodeCategory.Control) { if (!esp && b.Length > 0) { b.Append(' '); esp = true; } continue; }
                if (cat == UnicodeCategory.Format || cat == UnicodeCategory.PrivateUse || cat == UnicodeCategory.OtherNotAssigned
                    || cat == UnicodeCategory.LineSeparator || cat == UnicodeCategory.ParagraphSeparator) continue;
                b.Append(c); esp = false;
            }
            string t = b.ToString().Trim();
            StringInfo si = new StringInfo(t);
            if (si.LengthInTextElements > MaxLetras) t = si.SubstringByTextElements(0, MaxLetras).TrimEnd();
            return t;
        }

        // si sale a esta hora (los dias son los del inicio del horario: «viernes de 22:00 a 02:00» sigue el sabado de madrugada)
        internal static bool Sale(RocolaOsAnuncioDatos d, DateTime ahora)
        {
            if (d == null || !d.Encendido || d.Texto.Length == 0 || d.Dias == 0) return false;
            int m = ahora.Hour * 60 + ahora.Minute;
            int hoy = ((int)ahora.DayOfWeek + 6) % 7, ayer = (hoy + 6) % 7;   // 0 lunes
            if (d.Desde == d.Hasta) return (d.Dias & (1 << hoy)) != 0;
            if (d.Desde < d.Hasta) return (d.Dias & (1 << hoy)) != 0 && m >= d.Desde && m < d.Hasta;
            return ((d.Dias & (1 << hoy)) != 0 && m >= d.Desde) || ((d.Dias & (1 << ayer)) != 0 && m < d.Hasta);
        }

        // lo de la pantalla: una vez por segundo (no en cada cuadro)
        private static long saleMs = long.MinValue / 2; private static bool saleAhora; private static string saleTexto = "";
        internal static bool SaleAhora(out string texto)
        {
            long t = Environment.TickCount64;
            if (t - saleMs >= 1000)
            {
                saleMs = t;
                bool on = false; string tx = "";
                try { if (Activa) { RocolaOsAnuncioDatos d = Datos; if (Sale(d, DateTime.Now)) { on = true; tx = d.Texto; } } } catch { }
                saleAhora = on; saleTexto = tx;
            }
            texto = saleTexto; return saleAhora;
        }
        internal static void Despierta() { saleMs = long.MinValue / 2; }

        // ---------------------------------------------------------------- guardar (en el hilo de la pantalla, desde la orden del telefono)
        internal static string Guarda(RocolaOsAnuncioDatos d)
        {
            StringBuilder b = new StringBuilder();
            b.Append("# El anuncio del bar (Rocola OS, F35): lo guarda el telefono del dueno. Solo texto.\n");
            b.Append("encendido=").Append(d.Encendido ? "1" : "0").Append('\n');
            b.Append("texto=").Append(d.Texto).Append('\n');
            b.Append("dias=").Append(d.Dias.ToString(CultureInfo.InvariantCulture)).Append('\n');
            b.Append("desde=").Append(Hora(d.Desde)).Append('\n');
            b.Append("hasta=").Append(Hora(d.Hasta)).Append('\n');
            try { RocolaOsTelefonoIdeas.EscribeAtomico(Ruta, b.ToString()); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar el anuncio del bar", ex); return "No se pudo guardar en la rocola."; }
            lock (cerrojo) Volatile.Write(ref datos, d);
            Interlocked.Increment(ref Version); Despierta();
            return null;
        }

        private static readonly string[] DiaLargo = { "lunes", "martes", "miércoles", "jueves", "viernes", "sábado", "domingo" };
        // «Viernes y sábado, de 18:00 a 21:00.»
        internal static string Resumen(RocolaOsAnuncioDatos d)
        {
            List<string> l = new List<string>();
            for (int i = 0; i < 7; i++) if ((d.Dias & (1 << i)) != 0) l.Add(DiaLargo[i]);
            string dias = l.Count == 7 ? "Todos los días" : l.Count == 0 ? "Ningún día" : l.Count == 5 && d.Dias == 0x1F ? "De lunes a viernes"
                : l.Count == 1 ? l[0] : string.Join(", ", l.GetRange(0, l.Count - 1)) + " y " + l[l.Count - 1];
            dias = char.ToUpperInvariant(dias[0]) + dias.Substring(1);
            return dias + (d.Desde == d.Hasta ? ", todo el día." : ", de " + Hora(d.Desde) + " a " + Hora(d.Hasta) + ".");
        }

        // "anuncio":{...}, en el estado (solo con la clave encendida)
        internal static void Estado(StringBuilder b)
        {
            RocolaOsAnuncioDatos d = Datos;
            b.Append("\"anuncio\":{\"on\":").Append(d.Encendido ? "true" : "false").Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(d.Texto))
                .Append(",\"dias\":").Append(d.Dias.ToString(CultureInfo.InvariantCulture)).Append(",\"desde\":").Append(d.Desde.ToString(CultureInfo.InvariantCulture))
                .Append(",\"hasta\":").Append(d.Hasta.ToString(CultureInfo.InvariantCulture)).Append(",\"sale\":").Append(Sale(d, DateTime.Now) ? "true" : "false")
                .Append(",\"max\":").Append(MaxLetras.ToString(CultureInfo.InvariantCulture)).Append("},");
        }

        // la orden api/t55/anuncio (on, texto, dias, desde, hasta); en el hilo de la pantalla
        internal static string Orden(string nombre, Dictionary<string, string> q)
        {
            if (!Activa) return "Los anuncios del bar están apagados en esta rocola.";
            RocolaOsAnuncioDatos a = ParaCambiar(), d = new RocolaOsAnuncioDatos { Encendido = a.Encendido, Texto = a.Texto, Dias = a.Dias, Desde = a.Desde, Hasta = a.Hasta };
            string v; int n;
            if (q.TryGetValue("on", out v)) d.Encendido = v == "1";
            if (q.TryGetValue("texto", out v)) d.Texto = Limpia(v);
            if (q.TryGetValue("dias", out v)) { if (!int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 0 || n > 0x7F) return "Los días no valen."; d.Dias = n; }
            if (q.TryGetValue("desde", out v)) { if (!Minutos(v, out n)) return "La hora de inicio no vale."; d.Desde = n; }
            if (q.TryGetValue("hasta", out v)) { if (!Minutos(v, out n)) return "La hora de fin no vale."; d.Hasta = n; }
            if (d.Encendido && d.Texto.Length == 0) return "Escribe el anuncio antes de encenderlo.";
            string mal = Guarda(d);
            if (mal != null) return mal;
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» guardo el anuncio del bar: " + (d.Encendido ? "encendido" : "apagado") + ", «" + d.Texto + "», " + Resumen(d));
            return null;
        }

        // ---------------------------------------------------------------- la imagen de la capsula
        internal static readonly SKColor Oro = new SKColor(233, 196, 106);
        // la etiqueta «AVISO DEL BAR» arriba y la capsula con el borde dorado, la nota y el texto; para una pantalla de alto h y un ancho maximo
        internal static SKBitmap Dibuja(string texto, int h, int anchoMax, out float altoCapsula)
        {
            float px = Math.Max(13f, h * 0.024f), pe = Math.Max(8f, px * 0.46f);
            using (Rocola.Nativo.Letra fn = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px, true))
            using (Rocola.Nativo.Letra fe = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), pe, true))
            using (SKPaint blanco = new SKPaint { Color = new SKColor(250, 246, 236) })
            using (SKPaint oro = new SKPaint { Color = Oro })
            {
                AjusteLetra ajuste = AjusteLetra.SuaveAjustada;
                FormatoTexto sf = new FormatoTexto(); sf.Banderas = BanderasTexto.SinPartir; sf.Vertical = Alinea.Centro; sf.Corte = CorteTexto.PuntosPorLetra;
                FormatoTexto cen = new FormatoTexto(sf); cen.Horizontal = Alinea.Centro;
                float alt = (float)Math.Ceiling(px * 2.05f), pad = px * 0.9f, nota = px * 0.9f, gap = px * 0.55f;
                float tw = (float)Math.Ceiling(TextoGdiPlus.Mide(texto, fn, ajuste, SizeF.Empty, sf).Width) + 2f;
                float maxTw = Math.Max(px * 4f, anchoMax - pad * 2f - nota - gap - 4f);
                if (tw > maxTw) tw = maxTw;
                string etiqueta = "A V I S O   D E L   B A R";
                float ew = (float)Math.Ceiling(TextoGdiPlus.Mide(etiqueta, fe, ajuste, SizeF.Empty, sf).Width) + 2f;
                float eh = (float)Math.Ceiling(pe * 1.7f);
                int w = (int)Math.Ceiling(Math.Max(pad + nota + gap + tw + pad, ew)) + 4, hh = (int)Math.Ceiling(eh + alt) + 3;
                SKBitmap bmp = Mapas.Nuevo(w, hh);
                using (SKCanvas g = new SKCanvas(bmp))
                {
                    g.Clear(SKColors.Transparent);
                    TextoGdiPlus.Escribe(g, etiqueta, fe, ajuste, oro, new RectangleF(0, 0, w, eh), cen);
                    float y0 = eh + 1.5f, r = alt / 2f;
                    SKRect rc = new SKRect(1.5f, y0, w - 1.5f, y0 + alt);
                    using (SKPaint fondo = new SKPaint { IsAntialias = true, Color = new SKColor(14, 16, 30, 222) }) g.DrawRoundRect(rc, r, r, fondo);
                    using (SKPaint borde = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1.4f, px * 0.075f), Color = Oro }) g.DrawRoundRect(rc, r, r, borde);
                    float x0 = (w - (pad + nota + gap + tw + pad)) / 2f;
                    Nota(g, x0 + pad + nota * 0.5f, y0 + alt / 2f, nota);
                    TextoGdiPlus.Escribe(g, texto, fn, ajuste, blanco, new RectangleF(x0 + pad + nota + gap, y0, tw + 2f, alt), sf);
                }
                altoCapsula = alt;
                return bmp;
            }
        }
        // la nota musical dorada (sin depender de la letra)
        private static void Nota(SKCanvas g, float cx, float cy, float t)
        {
            using (SKPaint p = new SKPaint { IsAntialias = true, Color = Oro })
            using (SKPaint s = new SKPaint { IsAntialias = true, Color = Oro, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1.4f, t * 0.11f), StrokeCap = SKStrokeCap.Round })
            {
                float rx = t * 0.26f, ry = t * 0.19f, hx = cx - t * 0.1f, hy = cy + t * 0.28f;
                g.Save(); g.Translate(hx, hy); g.RotateDegrees(-20f); g.DrawOval(new SKRect(-rx, -ry, rx, ry), p); g.Restore();
                float sx = hx + rx * 0.92f, sTop = cy - t * 0.42f;
                g.DrawLine(sx, hy - ry * 0.2f, sx, sTop, s);
                using (SKPath f = new SKPath()) { f.MoveTo(sx, sTop); f.QuadTo(sx + t * 0.34f, sTop + t * 0.12f, sx + t * 0.24f, sTop + t * 0.42f); g.DrawPath(f, s); }
            }
        }
    }

    // EL MENSAJERO: con el anuncio a la vista, un turno mas entre los avisos del escaparate (al final); su renglon en la textura de XP queda vacio
    internal sealed class RocolaOsAnuncioMensajero : RocolaOsCieloMensajero
    {
        internal const string Hueco = " ";
        internal static int Indice = -1;   // el turno del anuncio en la lista de ahora (-1: ninguno)
        internal RocolaOsAnuncioMensajero() { Quien = "F35 el anuncio del bar"; Orden = 990; }
        internal override void Pon(List<string> mensajes, RocolaOsCieloFoto f)
        {
            Indice = -1;
            string t; if (!RocolaOsAnuncioBar.SaleAhora(out t)) return;
            mensajes.Add(Hueco); Indice = mensajes.Count - 1;
        }
    }

    // EL PINTOR: la capsula en el turno del anuncio (atraccion) y arriba al centro (reposo con musica)
    internal sealed class RocolaOsAnuncioPintor : RocolaOsCieloPintor
    {
        private IntPtr tex; private float u, v; private int bw, bh, alto, ancho, ver = -1; private float altoCap; private string texto = ""; private GpuStarfield de;
        private float calma = 1f;   // 0 mientras alguien elige
        private bool hay; private string textoAhora = "";
        private readonly Tarjeta.Vtx[] quad = new Tarjeta.Vtx[6];
        internal RocolaOsAnuncioPintor() { Quien = "F35 el anuncio del bar"; Orden = 990; }

        internal override void Prepara(GpuPanel p)
        {
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            hay = RocolaOsAnuncioBar.SaleAhora(out textoAhora);
            float meta = hay && !e.Eligiendo ? 1f : 0f;
            calma += (meta - calma) * (float)(1.0 - Math.Exp(-e.Dt / (meta > calma ? 0.6 : 0.12)));
            if (Math.Abs(calma - meta) < 0.004f) calma = meta;
            if (!hay) return;
            GpuStarfield st = p.RocolaOsEstrellas; if (st == null) return;
            int h = e.Alto, w = e.Ancho, vv = Volatile.Read(ref RocolaOsAnuncioBar.Version);
            if (tex != IntPtr.Zero && ReferenceEquals(de, st) && textoAhora == texto && h == alto && w == ancho && vv == ver) return;
            SKBitmap bmp = RocolaOsAnuncioBar.Dibuja(textoAhora, h, Math.Max(200, (int)(w * 0.6f)), out altoCap);
            int bw2 = bmp.Width, bh2 = bmp.Height;
            if (tex != IntPtr.Zero && ReferenceEquals(de, st) && bw == bw2 && bh == bh2) { if (!st.UpdateOverlay(tex, bmp, out u, out v)) { Tarjeta.Suelta(tex); tex = IntPtr.Zero; } }
            else if (tex != IntPtr.Zero) { Tarjeta.Suelta(tex); tex = IntPtr.Zero; }
            if (tex == IntPtr.Zero) tex = st.CreateOverlay(bmp, out u, out v);
            bmp.Dispose();
            de = st; bw = bw2; bh = bh2; texto = textoAhora; alto = h; ancho = w; ver = vv;
        }

        internal override void Pinta(GpuPanel p, int capa)
        {
            if (!hay || calma <= 0.004f || tex == IntPtr.Zero) return;
            GpuStarfield st = p.RocolaOsEstrellas; if (st == null || !ReferenceEquals(st, de)) return;
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            float x, y, a;
            if (capa == RocolaOsCieloCapa.Escaparate)
            {
                float mx, my, mh, ma;
                if (!p.RocolaOsAnuncioTurno(RocolaOsAnuncioMensajero.Indice, out mx, out my, out mh, out ma)) return;
                x = mx; y = my + mh * 0.5f - (bh - altoCap * 0.5f); a = ma;
            }
            else
            {
                if (e.Modo == 4 || e.Reposo <= 0.004f) return;
                x = (e.Ancho - bw) * 0.5f; y = e.Alto * 0.115f; a = Math.Min(1f, e.Reposo) * p.RocolaOsAnuncioReposo();   // (no con la de los controles: en el reposo vale 0)
            }
            a *= calma;
            if (a <= 0.004f) return;
            uint al = (uint)Math.Max(0, Math.Min(255, (int)(255f * a + 0.5f)));
            p.RocolaOsPastillaQuad(quad, x, y, x + bw, y + bh, u, v, (al << 24) | 0x00FFFFFFu);
            st.DrawQuad(tex, quad);
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsAnuncioPintor pi = new RocolaOsAnuncioPintor();
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.Escaparate, pi);
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDelEstado, pi);
            RocolaOsCielo.PonMensajero(new RocolaOsAnuncioMensajero());
        }
    }

    internal sealed partial class GpuPanel
    {
        // el turno del anuncio a la vista en el escaparate: donde va el renglon de los avisos y con que alfa (la del mensaje, la de la vitrina y la de la escena)
        internal bool RocolaOsAnuncioTurno(int indice, out float x, out float y, out float alto, out float alfa)
        {
            x = y = alto = alfa = 0f;
            GpuAtraccion a = atrCuadro;
            if (indice < 0 || !a.Has || !a.Vitrina || a.Msgs == null || a.MsgFila != indice || a.MsgA <= .003f) return false;
            x = a.MsgX; y = a.MsgY + a.MsgDy; alto = a.MsgH;
            alfa = Math.Max(0f, Math.Min(1f, a.MsgA * a.VitrinaA)) * SceneAlpha() * ControlsOpacity;
            return true;
        }
        // en el reposo con musica los controles se apagan (ControlsOpacity = 1 - idleBlend): el anuncio va con el reposo mismo, como la franja «AHORA SUENA»
        internal float RocolaOsAnuncioReposo() { return SceneAlpha(); }
    }
}
