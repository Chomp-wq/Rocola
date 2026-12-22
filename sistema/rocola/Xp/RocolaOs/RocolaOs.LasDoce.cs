// ROCOLA OS (la 59, fiesta-6 e infinito-11; decision F5): LAS 12 DE NOCHEBUENA (clave `noche_buena_12`, encendida de fabrica).
// El 24 de diciembre a las 24:00: 40 segundos de fuegos (los mismos de Ano Nuevo, RocolaOs.CieloFiestaFuegos.cs: solo en el reposo y la atraccion,
// detras de todo texto y al 35 % si alguien esta eligiendo) con «¡Feliz Navidad!» en el cielo, y la primera cancion que escoja el infinito despues de
// las 12 es una navidena conocida, la que mas pegue con lo que suena. No corta nada ni se mete delante de lo pagado o puesto a mano.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsDoce
    {
        internal const string Clave = "noche_buena_12";
        internal const int Segundos = 40, HorasCancion = 3;
        // hasta cuando pueden salir: si a las 12 alguien esta eligiendo, los 40 s esperan al reposo, hasta las 00:10
        internal const int Ventana = 600 + Segundos;
        internal static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(Clave); } }
        // ¿esos fuegos son los de las 12?
        internal static bool Es(DateTime inicio) { return Va && inicio.Month == 12 && inicio.Day == 25 && inicio.TimeOfDay == TimeSpan.Zero; }
        internal static double Dura(DateTime inicio) { return Es(inicio) ? Segundos : RocolaOsCalendario.FuegosMinutos * 60; }
        // cuanto tiempo despues de su hora siguen siendo «los proximos» (las 12: la ventana; los demas, lo que duran)
        internal static double Vigente(DateTime inicio) { return Es(inicio) ? Ventana : Dura(inicio); }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = Clave, DeFabrica = true, Que = "a las 12 de Nochebuena: 40 s de fuegos con «¡Feliz Navidad!» y una navidena del infinito" });
        }
    }

    public partial class Form1
    {
        private int rocolaOsDoceHecha, rocolaOsDoceMirada;   // el ano en que ya sono la navidena de las 12, y en que ya se tiraron las pensadas
        // la hora de verdad (o la de ROCOLA_CIELO_FECHA en las pruebas)
        private static bool RocolaOsDoceHora(DateTime t) { return t.Month == 12 && t.Day == 25 && t.Hour < RocolaOsDoce.HorasCancion; }
        // (se apunta en un archivo: cada reapertura de la madrugada metia otra)
        private static string RocolaOsDoceArchivo() { return System.IO.Path.Combine(CarpetaDatos, "rocola_doce.txt"); }
        private bool rocolaOsDoceLeida;
        private void RocolaOsDoceLee()
        {
            if (rocolaOsDoceLeida) return;
            rocolaOsDoceLeida = true;
            try { int a; if (System.IO.File.Exists(RocolaOsDoceArchivo()) && int.TryParse(System.IO.File.ReadAllText(RocolaOsDoceArchivo()).Trim(), out a)) rocolaOsDoceHecha = a; } catch { }
        }
        internal void RocolaOsDoceLatido()
        {
            DateTime t = RocolaOsCielo.AhoraLocal();
            if (RocolaOsDoceHora(t)) { RocolaOsDoceLee(); if (rocolaOsDoceHecha == t.Year) return; }
            if (!RocolaOsDoce.Va || !RocolaOsDoceHora(t) || rocolaOsDoceMirada == t.Year) return;
            rocolaOsDoceMirada = t.Year;
            if (!RocolaOsInfEncendido) return;
            RocolaOsInfTiraPensadas(false); RocolaOsInfQuitaLaElegida();   // (lo pensado antes de las 12 ya no: se escoge otra vez)
            RocolaOs.Apunta(RocolaOsInfFuncion, "las 12 de Nochebuena: la proxima que escoja el infinito es navidena");
        }
        // (RocolaOsInfPide) toca la navidena de las 12 (solo una: si ya hay una pensada, no se piden mas)
        private void RocolaOsDocePide(InfPedido ped, List<InfEleccion> pensadas)
        {
            DateTime t = RocolaOsCielo.AhoraLocal();
            if (!RocolaOsDoce.Va || !RocolaOsDoceHora(t)) return;
            RocolaOsDoceLee();   // (al reabrir de madrugada el infinito escoge antes del primer latido: sin leer se repetia)
            if (rocolaOsDoceHecha == t.Year) return;
            foreach (InfEleccion e in pensadas) if (e.Pieza.Navidena) return;
            ped.TocaNavidad = true; ped.NavidadForzada = true;
        }
        private void RocolaOsDocePuso()
        {
            DateTime t = RocolaOsCielo.AhoraLocal();
            if (!RocolaOsDoceHora(t)) return;
            rocolaOsDoceHecha = t.Year;
            string f = RocolaOsDoceArchivo(), v = t.Year.ToString();
            System.Threading.ThreadPool.QueueUserWorkItem(x => { try { System.IO.File.WriteAllText(f, v); } catch { } });
        }
    }

    // «¡Feliz Navidad!» encima de los fuegos: se dibuja UNA vez a una textura
    internal static class RocolaOsDoceLetrero
    {
        private static IntPtr tex; private static GpuStarfield de; private static float tw, th, u, v;
        private static readonly Tarjeta.Vtx[] q = new Tarjeta.Vtx[6];
        internal static void Pinta(GpuStarfield st, float cx, float cy, float ancho, float alfa)
        {
            if (alfa <= 0.01f) return;
            if (tex == IntPtr.Zero || !ReferenceEquals(de, st)) Hornea(st, ancho);
            if (tex == IntPtr.Zero) return;
            float x = cx - tw * 0.5f, y = cy - th * 0.5f;
            uint c = ((uint)(255f * Math.Min(1f, alfa)) << 24) | 0xFFFFFFu;
            q[0] = Vt(x, y, 0, 0, c); q[1] = Vt(x + tw, y, u, 0, c); q[2] = Vt(x + tw, y + th, u, v, c); q[5] = Vt(x, y + th, 0, v, c);
            q[3] = q[0]; q[4] = q[2];
            st.DrawQuad(tex, q);
        }
        private static Tarjeta.Vtx Vt(float x, float y, float uu, float vv, uint c) { Tarjeta.Vtx r = new Tarjeta.Vtx(); r.X = x - 0.5f; r.Y = y - 0.5f; r.Z = 0; r.Rhw = 1; r.Color = c; r.U = uu; r.V = vv; return r; }
        private static void Hornea(GpuStarfield st, float ancho)
        {
            Form1 f = RocolaOs.LaRocola;
            const string t = "¡Feliz Navidad!";
            float px = ancho * 0.074f;
            using (Letra letra = Letra.EnPixeles(f != null ? f.Font.Familia : "DejaVu Sans", px, true))
            using (SKBitmap bmp = Mapas.Nuevo((int)(ancho * 0.72f), (int)(px * 1.7f)))
            using (SKCanvas g = new SKCanvas(bmp))
            {
                g.Clear(SKColors.Transparent);
                FormatoTexto una = new FormatoTexto(); una.Banderas = BanderasTexto.SinPartir; una.Horizontal = Alinea.Centro;
                RectangleF caja = new RectangleF(0, px * 0.2f, bmp.Width, px * 1.4f);
                AjusteLetra ajuste = AjusteLetra.Suave;
                // (un halo dorado suave y la sombra: que se lea sobre el cielo y los fuegos)
                using (SKPaint h = new SKPaint { Color = new SKColor(255, 196, 80, 22) })
                    for (int k = 0; k < 16; k++)
                    {
                        double an = k * Math.PI / 8; float ra = px * ((k & 1) == 0 ? 0.11f : 0.065f);
                        TextoGdiPlus.Escribe(g, t, letra, ajuste, h, new RectangleF(caja.X + (float)Math.Cos(an) * ra, caja.Y + (float)Math.Sin(an) * ra, caja.Width, caja.Height), una, false, false);
                    }
                using (SKPaint s = new SKPaint { Color = new SKColor(0, 0, 0, 170) })
                    TextoGdiPlus.Escribe(g, t, letra, ajuste, s, new RectangleF(caja.X + 3, caja.Y + 4, caja.Width, caja.Height), una, false, false);
                using (SKPaint p = new SKPaint { Color = SKColors.White })
                    TextoGdiPlus.Escribe(g, t, letra, ajuste, p, caja, una, false, false);
                tex = st.CreateOverlay(bmp, out u, out v); de = st; tw = bmp.Width; th = bmp.Height;
            }
        }
    }
}
