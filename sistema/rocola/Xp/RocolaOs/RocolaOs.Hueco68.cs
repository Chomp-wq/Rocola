// (la 68) EL HUECO DE LA TARJETA. En el reposo asentado la franja «AHORA SUENA» (un tercio de la pantalla) es la imagen borrosa, opaca, que se rehace cada
// 66 ms: tres de cada cuatro cuadros lo que se pinta debajo (cielo, aurora, velo...) nadie lo ve ni lo lee. En esos cuadros la tarjeta se salta esos puntos
// ANTES de hacer cuentas, leer texturas o tocar la memoria (GL_EXT_window_rectangles; la Radeon del bar lo trae). Se pone al empezar a pintar la pantalla
// del cielo nuevo (RocolaOsCnMotor.Pantalla) y se quita justo antes del vidrio (RocolaOsVidrioEstado). La imagen es la misma: el vidrio tapa de sobra el
// hueco (queda 3 puntos por dentro) con la MISMA imagen borrosa que iba a reusar. Sin la extension, o si la prueba de arranque no sale exacta, todo se
// pinta como antes.
//
// OJO: nada nuevo puede LEER el fondo de la tarjeta entre el cielo y la franja «AHORA SUENA» sin anadirlo a las condiciones de RocolaOsVidrioQuieto
// (hoy lo leen: el vidrio de la ficha y de la lista de un disco, los paneles de vidrio y la foto del cambio de estilo; en todos esos cuadros no hay hueco).
//
// ROCOLA_PRUEBA_HUECO=0: apagado (para medir). =1: sin la prueba de arranque (el simulador de la tarjeta no pinta de verdad).
#if ROCOLA_GPU
using System;
using System.Runtime.InteropServices;
using Rocola.Pantalla;

namespace Rocola
{
    internal sealed unsafe partial class DispositivoTarjeta
    {
        [DllImport("libEGL.so.1", EntryPoint = "eglGetProcAddress")] private static extern IntPtr HuecoBusca(byte* nombre);
        private const uint HuecoExclusivo = 0x8F11u;   // GL_EXCLUSIVE_EXT
        private static int huecoHay = -1;
        private static delegate* unmanaged<uint, int, int*, void> huecoGl;
        private static bool huecoPuesto;
        private int huecoX, huecoY, huecoW, huecoH;
        internal static int HuecosPuestos;   // (pruebas)

        internal static bool RocolaOsHuecoHay()
        {
            if (huecoHay >= 0) return huecoHay == 1;
            huecoHay = 0;
            string prueba = Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_HUECO");
            try
            {
                IntPtr f = IntPtr.Zero, lib;
                string ext = Marshal.PtrToStringUTF8(GL.GetString(GlMas.EXTENSIONS)) ?? "";
                if (prueba == "1" && NativeLibrary.TryLoad("libGLESv2.so.2", out lib)) NativeLibrary.TryGetExport(lib, "glWindowRectanglesEXT", out f);
                if (f == IntPtr.Zero && ext.Contains("GL_EXT_window_rectangles"))
                    fixed (byte* n = "glWindowRectanglesEXT\0"u8) f = HuecoBusca(n);
                if (f != IntPtr.Zero && prueba != "0" && (prueba == "1" || HuecoSirve((delegate* unmanaged<uint, int, int*, void>)f))) { huecoGl = (delegate* unmanaged<uint, int, int*, void>)f; huecoHay = 1; }
            }
            catch (Exception ex) { RocolaOs.Falla("tarjeta", "el hueco de la tarjeta", ex); }
            if (RocolaOs.Activo) RocolaOs.Apunta("tarjeta", huecoHay == 1 ? "lo que tapa el vidrio de «ahora suena» ya no se pinta (window_rectangles)" : "sin window_rectangles: detras del vidrio de «ahora suena» se pinta todo, como antes");
            return huecoHay == 1;
        }
        // LA PRUEBA, al arrancar y antes de usarlo: una imagen de 32x32, el hueco en medio y todo de blanco. Si no sale exacto, no se usa
        private static bool HuecoSirve(delegate* unmanaged<uint, int, int*, void> f)
        {
            const int N = 32, X = 5, Y = 9, W = 14, H = 17;
            uint t = TexturasGl.Nueva(N, N), b = t == 0 ? 0 : TexturasGl.Framebuffer(t, true);
            if (b == 0) { if (t != 0) TexturasGl.Borra(t); return false; }
            int antes = 0; GL.GetIntegerv(GL.FRAMEBUFFER_BINDING, &antes);
            byte* mascara = stackalloc byte[4]; GlMas.GetBooleanv(GlMas.COLOR_WRITEMASK, mascara); bool recorte = GlMas.IsEnabled(GL.SCISSOR_TEST) != 0;
            byte* p = stackalloc byte[N * N * 4]; int* r = stackalloc int[4]; r[0] = X; r[1] = Y; r[2] = W; r[3] = H;
            GL.BindFramebuffer(GL.FRAMEBUFFER, b); GlMas.ColorMask(1, 1, 1, 1); GL.Disable(GL.SCISSOR_TEST);
            f(HuecoExclusivo, 1, r); GL.ClearColor(1, 1, 1, 1); GL.Clear(GL.COLOR_BUFFER_BIT); f(HuecoExclusivo, 0, null);
            GL.ReadPixels(0, 0, N, N, GL.RGBA, GL.UNSIGNED_BYTE, p);
            GlMas.ColorMask(mascara[0], mascara[1], mascara[2], mascara[3]); if (recorte) GL.Enable(GL.SCISSOR_TEST);
            GL.BindFramebuffer(GL.FRAMEBUFFER, (uint)antes); TexturasGl.BorraFramebuffer(b); TexturasGl.Borra(t);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    if ((p[(y * N + x) * 4 + 1] > 127) == (x >= X && x < X + W && y >= Y && y < Y + H)) return false;
            return true;
        }
        // antes de abrir el cuadro: donde no hace falta pintar (0,0 arriba a la izquierda, como la textura del fondo); w = 0: en ningun sitio
        internal void RocolaOsHuecoPide(int x, int y, int w, int h) { huecoX = x; huecoY = y; huecoW = w; huecoH = h; if (w <= 0) rocolaOsFija = -1; }
        internal void RocolaOsHuecoPon()
        {
            if (huecoW <= 0 || huecoH <= 0 || huecoPuesto || huecoHay != 1) return;
            int* r = stackalloc int[4]; r[0] = huecoX; r[1] = huecoY; r[2] = huecoW; r[3] = huecoH;
            huecoGl(HuecoExclusivo, 1, r); huecoPuesto = true; HuecosPuestos++;
        }
        // Quitarlo de mas nunca cambia la imagen (solo se deja de ahorrar): por eso quien pinta en otra imagen lo quita sin mas
        internal static void RocolaOsHuecoFuera() { if (huecoPuesto) { huecoGl(HuecoExclusivo, 0, null); huecoPuesto = false; } }
        internal void RocolaOsHuecoQuita() { huecoW = 0; if (huecoPuesto) { Junta(); RocolaOsHuecoFuera(); } }
        // Si el cuadro llega a la pantalla con el hueco puesto es que la franja no se pinto (no deberia pasar): no se vuelve a usar
        private void RocolaOsHuecoFinDeCuadro()
        {
            if (!huecoPuesto) return;
            RocolaOsHuecoQuita(); huecoHay = 0;
            RocolaOs.Apunta("tarjeta", "el vidrio de «ahora suena» no llego a pintarse sobre su hueco: el resto de la sesion se pinta todo");
        }
    }
    internal sealed partial class GpuStarfield
    {
        internal bool RocolaOsHuecoSePuede { get { return Ok && DispositivoTarjeta.RocolaOsHuecoHay(); } }
        internal void RocolaOsHuecoPide(int x, int y, int w, int h) { if (Ok) gpu.RocolaOsHuecoPide(x, y, w, h); }
        internal void RocolaOsHuecoNada() { if (gpu != null) gpu.RocolaOsHuecoPide(0, 0, 0, 0); }
        internal void RocolaOsHuecoQuita() { if (gpu != null) gpu.RocolaOsHuecoQuita(); }
    }
}
#endif
