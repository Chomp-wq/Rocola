// ROCOLA OS (la 65, peticion del dueno: «abrir lo del QR de la rocola desde mi celular para re vincular mi celular, no tengo mi teclado»): EL QR EN LA PANTALLA.
// Clave `qr_en_pantalla` (de fabrica 1; con 0 no hay orden ni botones). El celular del DUENO pide «api/c59/enlaza-qr?que=este|otro|quita» y la rocola dibuja un
// recuadro ENCIMA DE TODO (dos capas propias del compositor: el recuadro, horneado una vez, y el reloj, una vez por segundo). La provisional dura 3 minutos, sirve
// una vez y SIEMPRE enlaza de dueno (RocolaOs.Telefono.cs). La llave no se apunta ni se contesta al celular, y con el QR a la vista no se manda la foto de la
// pantalla. ROJO lo cierra; las flechas y el VERDE no hacen nada; moneda, SALTAR y volumen como siempre. Sin el recuadro a la vista, cero trabajo de mas.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsQrRocola
    {
        internal const string Clave = "qr_en_pantalla";
        private const int ListoMs = 4000;
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsTelefono.Nombre) && RocolaOs.AjusteSiNo(Clave); } }

        private static byte[] prov;            // la provisional que se ve (null: ya no hay QR)
        private static string url, que, pidio; // pidio: el nombre del telefono que lo pidio
        private static long listoHasta;
        private static SKBitmap fondo, reloj; private static Rectangle sitioReloj;
        private static int verFondo, verReloj, segPintado;
        private static readonly CapaPantalla capaFondo = new CapaPantalla(), capaReloj = new CapaPantalla();
        private static readonly object claveFondo = new object(), claveReloj = new object();
        private static Reloj tic;
        private static Form1 forma;
        internal static bool ALaVista { get { return fondo != null; } }
        internal static bool Listo { get { return listoHasta != 0; } }
        internal static string Url { get { return url; } }   // (solo las pruebas)

        // ---------------------------------------------------------------- las ordenes (en el hilo de la pantalla)
        internal static string Orden(Form1 f, RocolaOsC59Pide p)
        {
            if (!Activa) return p.No(404, "Esto está apagado en esta rocola.");
            string q = p.Dato("que");
            if (q == "quita")
            {
                if (ALaVista && !Listo) Cierra("desde el teléfono «" + p.Nombre + "»");
                return "\"ok\":1," + f.RocolaOsTelefonoCuerpo();
            }
            if (q != "este" && q != "otro") return p.No(400, "Falta qué enlazar.");
            if (Hoja.Activa != null || f.RocolaOsQrOcupada) return p.No(409, "La rocola tiene abierta una ventana de ajustes. Ciérrala y vuelve a pedirlo.");
            if (RocolaOsTelefono.Direccion == null) return p.No(409, "La rocola no tiene red: sin ella no se puede enlazar un teléfono.");
            string reemplaza = null;
            if (q == "este")
            {
                foreach (RocolaOsTelefonoEnlazado t in RocolaOsTelefono.Lista()) if (string.Equals(t.Nombre, p.Nombre, StringComparison.OrdinalIgnoreCase)) reemplaza = t.Hash;
                if (reemplaza == null) return p.No(409, "Este celular ya no está enlazado.");
            }
            string llave, motivo;
            byte[] h = RocolaOsTelefono.NuevaProvisionalDePantalla(reemplaza, out llave, out motivo);
            if (h == null) return p.No(409, motivo);
            string u = RocolaOsTelefono.UrlDeEnlace(llave);
            if (u == null) { RocolaOsTelefono.AnulaDePantalla(h); return p.No(409, "La rocola no tiene red: sin ella no se puede enlazar un teléfono."); }
            forma = f; prov = h; url = u; que = q; pidio = p.Nombre; listoHasta = 0;
            try { Hornea(null); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "dibujar el QR en la pantalla", ex); Suelta(); RocolaOsTelefono.AnulaDePantalla(h); return p.No(500, "No se pudo dibujar el QR."); }
            if (tic == null) { tic = new Reloj(); tic.Interval = 200; tic.Tick += delegate { Late(); }; }
            tic.Start();
            f.RocolaOsQrSeEnsena();
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "el teléfono «" + p.Nombre + "» pidió el QR en la pantalla (" + (q == "este" ? "para volver a enlazarse" : "para enlazar otro celular") + "; dura 3 minutos)");
            PantallaRocola.HayQueComponer();
            return "\"ok\":1," + f.RocolaOsTelefonoCuerpo();
        }

        // lo que va en el estado del dueno: «enlazaQr» existe solo con la clave encendida
        internal static void Estado(StringBuilder b)
        {
            if (!Activa) return;
            string n; int seg = prov == null ? 0 : RocolaOsTelefono.DePantalla(prov, out n);
            b.Append("\"enlazaQr\":{\"seg\":").Append(Math.Max(0, seg).ToString(CultureInfo.InvariantCulture)).Append(",\"listo\":").Append(Listo || seg < 0 ? "1" : "0")
                .Append(",\"que\":\"").Append(que ?? "").Append("\"},");
        }

        // ---------------------------------------------------------------- el tiempo (solo mientras esta a la vista)
        internal static void Late()
        {
            if (!ALaVista) { if (tic != null) tic.Stop(); return; }
            if (Hoja.Activa != null || forma.RocolaOsQrOcupada) { Cierra("se abrió una ventana de la rocola"); return; }
            forma.RocolaOsQrSigueAhi();
            long ahora = Environment.TickCount64;
            if (Listo) { if (ahora >= listoHasta) Suelta(); return; }
            string nom; int seg = RocolaOsTelefono.DePantalla(prov, out nom);
            if (seg < 0)
            {
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "se enlazó el teléfono «" + nom + "» con el QR de la pantalla");
                listoHasta = ahora + ListoMs;
                try { Hornea("Listo, ya quedó enlazado"); } catch { Suelta(); }
                PantallaRocola.HayQueComponer();
                return;
            }
            if (seg == 0 || !Activa) { Cierra(seg == 0 ? "pasaron los 3 minutos o hay otro QR" : "se apagó"); return; }
            if (fondo.Width != PantallaRocola.Ancho || fondo.Height != PantallaRocola.Alto) { Hornea(null); PantallaRocola.HayQueComponer(); }
            else if (seg != segPintado) { PintaReloj(seg); PantallaRocola.HayQueComponer(); }
        }

        internal static void Cierra(string porque)
        {
            if (!ALaVista) return;
            if (!Listo) { RocolaOsTelefono.AnulaDePantalla(prov); RocolaOs.Apunta(RocolaOsTelefono.Nombre, "se quitó el QR de la pantalla (" + porque + "; lo pidió «" + pidio + "»)"); }
            Suelta();
        }
        private static void Suelta()
        {
            prov = null; url = null; listoHasta = 0;
            if (tic != null) tic.Stop();
            SKBitmap a = fondo, b = reloj; fondo = null; reloj = null; capaFondo.Mapa = null; capaReloj.Mapa = null;
            if (a != null) a.Dispose(); if (b != null) b.Dispose();
            forma.RocolaOsQrSeQuito();
            PantallaRocola.HayQueComponer();
        }

        // ---------------------------------------------------------------- las capas
        internal static void Capas(List<CapaPantalla> salida)
        {
            if (fondo == null) return;
            if (Hoja.Activa != null) { Cierra("se abrió una ventana de la rocola"); return; }
            capaFondo.Clave = claveFondo; capaFondo.Mapa = fondo; capaFondo.Version = verFondo; capaFondo.Rect = new Rectangle(0, 0, fondo.Width, fondo.Height); capaFondo.Tipo = "vista";
            salida.Add(capaFondo);
            if (reloj == null || Listo) return;
            capaReloj.Clave = claveReloj; capaReloj.Mapa = reloj; capaReloj.Version = verReloj; capaReloj.Rect = sitioReloj; capaReloj.Tipo = "vista";
            salida.Add(capaReloj);
        }

        // ---------------------------------------------------------------- el dibujo
        private static readonly SKColor Caja = new SKColor(0x17, 0x13, 0x2E), Borde = new SKColor(0x8A, 0x5C, 0xF0);
        // el recuadro entero (una vez); con 'listo', solo ese letrero
        private static void Hornea(string listo)
        {
            int w = PantallaRocola.Ancho, h = PantallaRocola.Alto;
            bool grande = h >= 900;
            bool[,] m = listo == null ? RocolaOsQr.Codifica(url, RocolaOsQr.M) : null;
            int n = m == null ? 0 : m.GetLength(0) + 8;   // (4 modulos de margen por lado)
            int mod = n == 0 ? 0 : Math.Max(2, (int)Math.Round((grande ? 420.0 : 340.0) / n)), lado = n * mod;
            float tit = grande ? 46 : 40, txt = grande ? 30 : 26, hora = grande ? 46 : 40;
            int alto = listo != null ? (int)(tit * 3) : 24 + (int)(tit * 1.3f) + 12 + lado + 12 + (int)(txt * 1.35f) * 2 + (int)(hora * 1.3f) + (int)(txt * 1.35f) + 20;
            int ancho = Math.Min(w - 20, Math.Max(lado + 120, grande ? 760 : 660));
            SKBitmap b = new SKBitmap(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
            using (SKCanvas g = new SKCanvas(b))
            {
                g.Clear(new SKColor(0, 0, 0, 215));
                SKRect r = SKRect.Create((w - ancho) / 2, (h - alto) / 2, ancho, alto);
                using (SKPaint p = new SKPaint { Color = Caja, IsAntialias = true }) g.DrawRoundRect(r, 24, 24, p);
                using (SKPaint p = new SKPaint { Color = Borde, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4 }) g.DrawRoundRect(r, 24, 24, p);
                float y = r.Top + 24;
                if (listo != null) Texto(g, listo, tit, true, SKColors.White, r.Left, r.Top, r.Width, r.Height);
                else
                {
                    Texto(g, "Enlazar un celular", tit, true, SKColors.White, r.Left, y, r.Width, tit * 1.3f); y += (int)(tit * 1.3f) + 12;
                    int x0 = (w - lado) / 2, y0 = (int)y;
                    using (SKPaint p = new SKPaint { Color = SKColors.White, IsAntialias = false }) g.DrawRect(x0, y0, lado, lado, p);
                    using (SKPaint p = new SKPaint { Color = SKColors.Black, IsAntialias = false })
                        for (int j = 0; j < n - 8; j++)
                            for (int i = 0; i < n - 8; i++)
                                if (m[j, i]) g.DrawRect(x0 + (i + 4) * mod, y0 + (j + 4) * mod, mod, mod, p);
                    y += lado + 12;
                    Texto(g, "Escanéalo con la cámara de tu celular", txt, false, SKColors.White, r.Left, y, r.Width, txt * 1.35f); y += (int)(txt * 1.35f);
                    Texto(g, "Solo para el dueño", txt, true, new SKColor(0xC4, 0xAE, 0xFF), r.Left, y, r.Width, txt * 1.35f); y += (int)(txt * 1.35f);
                    sitioReloj = new Rectangle((w - 240) / 2, (int)y, 240, (int)(hora * 1.3f)); y += sitioReloj.Height;
                    Texto(g, "ROJO: cerrar", txt, true, new SKColor(0xFF, 0x7A, 0x7A), r.Left, y, r.Width, txt * 1.35f);
                }
                g.Flush();
            }
            if (fondo != null) fondo.Dispose();
            fondo = b; verFondo++;
            if (listo == null) PintaReloj(RocolaOsTelefono.DePantalla(prov, out _));
        }
        private static void PintaReloj(int seg)
        {
            if (seg < 0) seg = 0;
            segPintado = seg;
            if (reloj == null || reloj.Width != sitioReloj.Width || reloj.Height != sitioReloj.Height)
            {
                if (reloj != null) reloj.Dispose();
                reloj = new SKBitmap(new SKImageInfo(sitioReloj.Width, sitioReloj.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            }
            using (SKCanvas g = new SKCanvas(reloj))
            {
                g.Clear(Caja);
                Texto(g, (seg / 60).ToString(CultureInfo.InvariantCulture) + ":" + (seg % 60).ToString("00", CultureInfo.InvariantCulture), sitioReloj.Height / 1.3f, true, SKColors.White, 0, 0, sitioReloj.Width, sitioReloj.Height);
                g.Flush();
            }
            verReloj++;
        }
        private static void Texto(SKCanvas g, string s, float px, bool negrita, SKColor color, float x, float y, float w, float h)
        {
            using (Letra f = Letra.EnPixeles(forma.RocolaOsQrFamilia, px, negrita))
            using (SKPaint p = new SKPaint { Color = color, IsAntialias = true })
                TextoGdiPlus.Escribe(g, s, f, AjusteLetra.DelSistema, p, new RectangleF(x, y, w, h), new FormatoTexto { Horizontal = Alinea.Centro, Vertical = Alinea.Centro });
        }
    }

    public partial class Form1
    {
        internal string RocolaOsQrFamilia { get { return this.Font.Familia; } }
        internal bool RocolaOsQrOcupada { get { return configMode; } }
        private bool rocolaOsQrTragaRojo;   // el ROJO que cerro el QR, apretado: sus repeticiones no borran lo escrito
        // al salir: que ningun ROJO que ya estaba apretado abra el menu por detras
        internal void RocolaOsQrSeEnsena() { rocolaOsRojo = 0; RocolaOsQrSigueAhi(); }
        // los relojes de «salir solo» esperan: al cerrarse, todo sigue donde estaba
        internal void RocolaOsQrSigueAhi()
        {
            lastInput = DateTime.Now; lastInputTick = Environment.TickCount;
            searchLastActivity = lastInput; rocolaOsLetrasActividad = Environment.TickCount64;   // (los que llevan su propia cuenta: el buscador escrito, la reja de letras y el globo de la estrella)
            if (asistenteVisible) asistenteActividadTick = Environment.TickCount;
        }
        // se quito solo (o desde el celular): un VERDE que ya venia en camino no elige a ciegas lo que aparece detras
        internal void RocolaOsQrSeQuito() { RocolaOsAbrioSolo(); }
        private bool RocolaOsQrTecla(Tecla k, bool repetida)
        {
            if (rocolaOsQrTragaRojo && IsBack(k)) { if (repetida) return true; rocolaOsQrTragaRojo = false; }
            if (!RocolaOsQrRocola.ALaVista || IsCoin(k) || IsSkip(k)) return false;
            if (IsBack(k)) { if (!repetida) { rocolaOsQrTragaRojo = true; rocolaOsRojo = 0; RocolaOsQrRocola.Cierra("con el botón rojo"); abrioSoloMs = 0; } return true; }
            return IsOK(k) || k == keyUp || k == keyDown || k == keyLeft || k == keyRight;
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraQrPantalla()
        {
            RocolaOsC59.Orden("enlaza-qr", false, (f, p) => RocolaOsQrRocola.Orden(f, p));
            RocolaOsC59.Estados.Add((f, b, enc) => { if (!enc) RocolaOsQrRocola.Estado(b); });
        }
    }
}
