// `rocola-xp --prueba-tarjeta60 [gl]` (la 60): el panel del reposo, la pagina de canciones y los versos de la letra, pintados enteros (como antes) y sin
// lo vacio (RocolaOs.Tarjeta60.cs), con la rocola de verdad fuera de pantalla: el fondo tiene que salir igual punto por punto.
#if ROCOLA_GPU
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using Rocola.Pantalla;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTarjeta60() { RocolaOsOrdenes.Si("--prueba-tarjeta60", a => new GpuPanel().Tarjeta60Prueba()); }

        private static unsafe SKBitmap Tarjeta60Imagen(Random az, int w, int h, int textos)
        {
            SKBitmap b = Mapas.Nuevo(w, h);
            using (SKCanvas c = new SKCanvas(b))
            {
                FormatoTexto sf = new FormatoTexto(); sf.Banderas = BanderasTexto.SinPartir;
                for (int i = 0; i < textos; i++)
                    using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), 12 + az.Next(30), true))
                    using (SKPaint p = new SKPaint { Color = new SKColor((byte)az.Next(256), (byte)az.Next(256), (byte)az.Next(256), (byte)az.Next(60, 256)) })
                        TextoGdiPlus.Escribe(c, "Renglon inventado " + az.Next(9999), f, AjusteLetra.SuaveAjustada, p, new RectangleF(az.Next(-40, w), az.Next(-20, h), 500, 60), sf);
                using (SKPaint p = new SKPaint { Color = new SKColor(200, 180, 255, 60), IsAntialias = true }) c.DrawRoundRect(az.Next(w / 2) + .3f, az.Next(h / 2) + .7f, 150.5f, 40.2f, 9, 9, p);
            }
            // puntos sueltos justo en las orillas de los cuadros de 16 y de la imagen
            uint* q = (uint*)b.GetPixels(); int paso = b.RowBytes / 4;
            for (int i = 0; i < 40; i++)
            {
                int x = Math.Min(w - 1, Math.Max(0, az.Next(w / 16 + 1) * 16 - az.Next(3))), y = Math.Min(h - 1, Math.Max(0, az.Next(h / 16 + 1) * 16 - az.Next(3))); uint al = (uint)(1 + az.Next(255));
                q[y * paso + x] = al << 24 | (uint)az.Next((int)al + 1) << 16 | (uint)az.Next((int)al + 1) << 8 | (uint)az.Next((int)al + 1);
            }
            return b;
        }
        private int Tarjeta60Prueba()
        {
            int malas = 0, buenas = 0, W = 1280, H = 1024; Random az = new Random(60);
            void Ve(bool ok, string s) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + s); if (ok) buenas++; else malas++; }
            object contexto = new FueraDePantalla(W, H); GC.KeepAlive(contexto);
            SetBounds(0, 0, W, H); stars = new GpuStarfield(IntPtr.Zero, W, H, 7);
            if (!stars.Ok) { Ve(false, "la tarjeta fuera de pantalla"); return 1; }
            DispositivoTarjeta d = stars.Dispositivo;
            SKBitmap ruido = Mapas.Nuevo(W, H); unsafe { uint* q = (uint*)ruido.GetPixels(); for (int i = 0; i < W * H; i++) q[i] = 0xFF000000u | (uint)az.Next(1 << 24); }
            float ru, rv; IntPtr rt = stars.CreateOverlay(ruido, out ru, out rv); Tarjeta.Vtx[] fondoQ = new Tarjeta.Vtx[6]; SetTexQuadA(fondoQ, 0, 0, W, H, ru, rv, 0xFFFFFFFFu);
            byte[] Pinta(bool entero, Action que)
            {
                RocolaOsTrozos60.Entero = entero; d.BeginFrame(); d.DrawOpaqueQuad(rt, fondoQ); que(); d.EndFrame(); RocolaOsTrozos60.Entero = false;
                int w2, h2; return d.LeeFondo(out w2, out h2);
            }
            // {puntos distintos, el mayor, puntos en que la pieza pinta algo}
            byte[] limpio = Pinta(true, () => { });
            int[] Compara(Action que)
            {
                byte[] x = Pinta(true, que), y = Pinta(false, que); int dif = 0, may = 0, algo = 0;
                for (int i = 0; i < x.Length; i += 4)
                {
                    int m = Math.Max(Math.Abs(x[i] - y[i]), Math.Max(Math.Abs(x[i + 1] - y[i + 1]), Math.Abs(x[i + 2] - y[i + 2]))); if (m > 0) { dif++; may = Math.Max(may, m); }
                    if (x[i] != limpio[i] || x[i + 1] != limpio[i + 1] || x[i + 2] != limpio[i + 2]) algo++;
                }
                return new int[] { dif, may, algo };
            }

            // 1) el panel del reposo, recien subido y despues de retocar una zona (el reloj)
            int malos = 0, casos = 0, peor = 0, usados = 0; double fr = 0, miraMs = 0;
            uiBotTex = IntPtr.Zero; idleBlend = 1f;
            for (int i = 0; i < 16; i++)
            {
                SKBitmap b = Tarjeta60Imagen(az, W, i % 4 == 3 ? 260 : 327, i % 5 == 0 ? 40 : 4);
                IdlePanelVersion++; IdlePanelDirty = Rectangle.Empty; SubeEstadoExtendido(b);
                for (int paso = 0; paso < 2; paso++)
                {
                    if (paso == 1)
                    {
                        Rectangle z = new Rectangle(az.Next(W - 200), az.Next(b.Height - 40), 1 + az.Next(180), 1 + az.Next(36));
                        using (SKCanvas c = new SKCanvas(b)) using (SKPaint p = new SKPaint { Color = new SKColor(255, 240, 200, 180), BlendMode = SKBlendMode.Src }) c.DrawRect(z.X, z.Y, z.Width, z.Height, p);
                        IdlePanelVersion++; IdlePanelDirty = z; SubeEstadoExtendido(b);
                    }
                    else { long t0 = Stopwatch.GetTimestamp(); estado60.MiraTodo(); miraMs += Stopwatch.GetElapsedTime(t0).TotalMilliseconds; }
                    float py = H - idleH; TeselasVisibles t = estado60.Dame(b, 1e9);
                    int[] r = Compara(() => { SetTexQuadA(adornoQuad, 0, py, W, py + idleH, idleU, idleV, 0xFFFFFFFFu); RocolaOsEstadoPinta60(py); });
                    casos++; if (t != null) { usados++; fr += t.Fraccion; }
                    if (r[0] != 0 || r[2] == 0) { malos++; peor = Math.Max(peor, r[0]); }
                }
                idleLastBmp = null; b.Dispose();
            }
            Ve(malos == 0 && usados > casos / 2, "el panel del reposo: " + casos + " casos (" + usados + " a trozos, el " + (100 * fr / Math.Max(1, usados)).ToString("0") + " % de sus puntos), distintos " + malos + " (el peor " + peor + " puntos); mirarlo entero "
                + (miraMs / 16).ToString("0.000") + " ms");

            // 2) la pagina de canciones con su fila elegida
            malos = casos = peor = usados = 0; fr = 0; SKBitmap pg = null; Rectangle vidrio = new Rectangle(540, 226, 670, 690);
            GetPieza = i => pg; GetPiezaRect = i => i == 0 ? vidrio : Rectangle.Empty;
            for (int i = 0; i < 16; i++)
            {
                Rectangle page = new Rectangle(545 + az.Next(8), 232 + az.Next(8), 640 + az.Next(12), 640 + az.Next(24)); if (pg != null) pg.Dispose();
                pg = Tarjeta60Imagen(az, page.Width, page.Height, 2 + i % 10); RocolaOsPiezaSube60(1, pg); pagina60.MiraTodo(); piezaVer[1] = i;
                for (int k = 0; k < 3; k++)
                {
                    Rectangle sel = k == 2 ? Rectangle.Empty : new Rectangle(page.X, page.Y + az.Next(page.Height - 60), page.Width, 70); uint tinte = k == 1 ? (uint)az.Next(256) << 24 | 0xFFFFFFu : 0xFFFFFFFFu;
                    TeselasVisibles t = pagina60.Dame(pg, 1e9);
                    int[] r = Compara(() => DrawSongPage(page, sel, 1, tinte)); casos++; if (t != null) { usados++; fr += t.Fraccion; }
                    if (r[0] != 0 || (r[2] == 0 && tinte >> 24 > 20)) { malos++; peor = Math.Max(peor, r[0]); }
                }
            }
            Ve(malos == 0 && usados > casos / 2, "la pagina de canciones: " + casos + " casos (" + usados + " a trozos, el " + (100 * fr / Math.Max(1, usados)).ToString("0") + " %), distintos " + malos + " (el peor " + peor + " puntos)");

            // 3) los versos: nitidos y borrosos, a su escala y a medio punto, y el que se canta palabra por palabra con sus palabras subidas
            malos = casos = peor = 0; double area = 0, areaRec = 0;
            string[] textos = { "Vámonos", "Y tus manos buscan la noche", "Bésame despacio en la noche lenta que se va", "Que la luna espera junto a la ventana de jazmín y gaviotas ligeras" };
            letraEstrellas = stars; gLh = 1f;
            for (int i = 0; i < 24; i++)
            {
                gPx = 34 + az.Next(24); gLh = RocolaOsLetraHornea.AltoRenglon(gPx); gPad = RocolaOsLetraHornea.Margen(gPx); gAncho = 700 + az.Next(250); gTop = 60; letraBot = 640; gFade = 90;
                string[] ren = RocolaOsLetraHornea.Parte(textos[i % 4], gPx, gAncho);
                RocolaOsLetraLinea ln = new RocolaOsLetraLinea { De = stars };
                RocolaOsLetraTrabajo tr = new RocolaOsLetraTrabajo { Ln = ln, Nitido = RocolaOsLetraHornea.Dibuja(ren, gPx, gAncho) }; tr.CajaA = RocolaOsTrozos60.Caja(tr.Nitido);
                tr.Borroso = RocolaOsLetraHornea.Desenfoca(tr.Nitido, gPx); tr.CajaN = RocolaOsTrozos60.Caja(tr.Borroso); LetraSube(tr); LetraSubeBorroso(ln);
                area += ln.WA * ln.HA * 2; areaRec += ln.CajaA.Width * ln.CajaA.Height + ln.CajaN.Width * ln.CajaN.Height;
                RocolaOsLetraCajas cj = new RocolaOsLetraCajas { K = 0, Filas = ren.Length, DeLaLetra = true }; string[] pm; int[] fila; float[] cx0, cx1;
                RocolaOsLetraMedida.Cajas(ren, gPx, out pm, out fila, out cx0, out cx1); cj.Pal = pm; cj.Fila = fila; cj.X0 = cx0; cj.X1 = cx1; cj.A = new double[pm.Length]; cj.B = new double[pm.Length];
                for (int k = 0; k < pm.Length; k++) { cj.A[k] = k * .4; cj.B[k] = k * .4 + .38; }
                for (int k = 0; k < 6; k++)
                {
                    float x0 = 100 + (float)az.NextDouble() * 260, y0 = 20 + (float)az.NextDouble() * 520, s = .9f + (float)az.NextDouble() * .12f, al = .05f + (float)az.NextDouble() * .95f, bw = (float)az.NextDouble(); letraPosFrame = az.NextDouble() * .4 * pm.Length; bool canta = k >= 3;
                    int[] r = Compara(() =>
                    {
                        if (canta) { LetraPalabras(stars, ln, cj, x0, y0, s, al); return; }
                        LetraRecorte(ln, x0, y0, s);
                        LetraCaja(stars, ln.TexA, x0, y0, x0 + ln.WA * s, y0 + ln.HA * s, ln.UA, ln.VA, al * (1 - bw)); LetraCaja(stars, ln.TexN, x0, y0, x0 + ln.WA * s, y0 + ln.HA * s, ln.UN, ln.VN, al * bw); recLn = null;
                    });
                    casos++; if (r[0] != 0 || r[2] == 0) { malos++; peor = Math.Max(peor, r[0]); }
                }
                ln.Suelta();
            }
            Ve(malos == 0, "los versos de la letra: " + casos + " casos, distintos " + malos + " (el peor " + peor + " puntos); su rectangulo escrito es el " + (100 * areaRec / area).ToString("0") + " % del mapa");
            Console.WriteLine(malas == 0 ? "TODO BIEN (" + buenas + ")" : malas + " MAL de " + (buenas + malas));
            return malas == 0 ? 0 : 1;
        }
    }
}
#endif
