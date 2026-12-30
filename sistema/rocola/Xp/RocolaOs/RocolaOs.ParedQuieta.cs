// (la 68) LA PARED QUE NO SE VE. Con «ahora suena» abierto del todo (el reposo asentado, dos de cada tres cuadros en el bar) la pared va transparente y no
// se pinta (casillas, portadas, halo, contorno y cubos salen con opacidad cero), pero en cada cuadro se volvia a pedir su rejilla y a preparar la pagina
// de al lado. Cuando ya no le queda nada por hacer se arma 1 de cada 30 cuadros; entre medias queda la de antes, que nadie ve.
//
// Solo se calla ASENTADA: tras 120 cuadros armados sin que cambie nada (casillas, portadas, previas, texturas subidas, tambien las de la pagina de al
// lado) y sin subidas pendientes. Vuelve a armarse en el cuadro siguiente si cambia la pagina o la lista (RefreshAlbums), si llega una portada o si se
// va a soltar alguna (la basura de portadas: releer la biblioteca, la cache llena): la rejilla nunca apunta a una portada ya soltada. Lo demas (la
// marca de «en la cola») lo recoge el cuadro de cada medio segundo, que la despierta. Al tocar un boton el reposo deja de ser el destino y la pared se
// arma en ESE cuadro, antes de pintar. Con ShowAlbum: sin pared (buscador, un disco abierto) la cuenta de casillas queda en cero, como siempre.
//
// ROCOLA_PRUEBA_PARED (solo para probar; Pruebas/RocolaOs/pared-quieta): «mira» apunta en la bitacora; «siempre» ademas no calla nunca (como la 67);
// «sinaviso» no despierta con ningun aviso (para ver que la prueba lo caza); «relee@S» y «pagina@S» releen la biblioteca o pasan de pagina a los S s.
#if ROCOLA_GPU
using System;
using System.Runtime.CompilerServices;
using System.Threading;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private const int ParedQuietaCada = 30, ParedAsienta = 120;
        private int paredCuadros, paredIguales, paredHuella, paredVistos, paredAncho, paredAlto, paredPerdidas;
        private static int paredCambios;
        internal static void RocolaOsParedCambio() { if (!ParedPruebaPide("sinaviso")) Interlocked.Increment(ref paredCambios); }
        internal bool RocolaOsParedCallada { get; private set; }

        internal static readonly string ParedPrueba = Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_PARED");
        internal static bool ParedPruebaPide(string que) { return ParedPrueba != null && ParedPrueba.Contains(que, StringComparison.Ordinal); }

        // al empezar el cuadro (antes de tocar la rejilla): true = este cuadro no se arma
        private bool RocolaOsParedCalla()
        {
            bool puede = RocolaOs.Activo && ShowAlbum && IdleExpandTarget && idleBlend >= 1f && WallOpacity <= 0f && gridN > 0 && stars != null;
            int cambios = Volatile.Read(ref paredCambios);
            if (!puede || cambios != paredVistos || paredAncho != Width || paredAlto != Height || paredPerdidas != stars.Perdidas) paredIguales = 0;
            else if (!RocolaOsParedCallada)   // lo que dejo el cuadro armado de antes
            {
                int h = RocolaOsParedHuella();
                if (h != paredHuella) { paredHuella = h; paredIguales = 0; } else if (paredIguales < ParedAsienta) paredIguales++;
            }
            bool calla = puede && paredIguales >= ParedAsienta && ++paredCuadros < ParedQuietaCada;
            if (ParedPrueba != null) { RocolaOsParedMira(puede, calla); calla &= !ParedPruebaPide("siempre"); }
            if (calla) return RocolaOsParedCallada = true;
            paredCuadros = 0; paredVistos = cambios; paredAncho = Width; paredAlto = Height;
            paredPerdidas = stars != null ? stars.Perdidas : 0;
            return RocolaOsParedCallada = false;
        }

        // lo que cambia mientras a la pared le queda algo por hacer (sin pedir memoria)
        private int RocolaOsParedHuella()
        {
            unchecked
            {
                int h = gridN * 31 + cellTexCache.Count;
                h = h * 31 + nativeCovers.Count; h = h * 31 + lodTextures.Count;
                h = h * 31 + (CoverControl != null && CoverControl.PendingUpload ? 1 : 0);
                for (int i = 0; i < gridN; i++)
                {
                    h = h * 31 + RuntimeHelpers.GetHashCode(gridBuf[i].Key); h = h * 31 + RuntimeHelpers.GetHashCode(gridBuf[i].Bmp);
                    h = h * 31 + RuntimeHelpers.GetHashCode(gridBuf[i].FullCover); h = h * 31 + RuntimeHelpers.GetHashCode(gridBuf[i].Preview);
                    h = h * 31 + gridTex[i].GetHashCode(); h = h * 31 + nativeGridTex[i].GetHashCode();
                }
                return h;
            }
        }

        // ------------------------------------------------------------ la prueba (ROCOLA_PRUEBA_PARED)
        private int miraCuadros, miraCallados, miraSoltadas, miraHuella, miraSale = -1;
        private long miraCambio, miraProgreso;
        private bool miraPodia;
        internal void RocolaOsParedPruebaCambio(string que)
        {
            miraCambio = miraProgreso = Environment.TickCount64;
            RocolaOs.Apunta("pared", "prueba: " + que);
        }
        private static bool Suelta(SKBitmap b) { return b != null && b.Handle == IntPtr.Zero; }
        private void RocolaOsParedMira(bool puede, bool calla)
        {
            long ahora = Environment.TickCount64;
            // las casillas que este cuadro va a usar sin volver a pedirlas: ninguna puede apuntar a algo soltado
            if (calla && !ParedPruebaPide("siempre"))
            {
                miraCallados++;
                for (int i = 0; i < gridN; i++) if (Suelta(gridBuf[i].Preview) || Suelta(gridBuf[i].FullCover) || Suelta(gridBuf[i].Bmp)) miraSoltadas++;
            }
            // cuanto tarda en quedar lista tras un cambio: hasta el ultimo cuadro en que todavia se movio algo
            int h = gridN > 0 ? RocolaOsParedHuella() : 0;
            if (h != miraHuella) { miraHuella = h; miraProgreso = ahora; }
            if (miraCambio != 0 && ahora - miraProgreso > 3000) { RocolaOs.Apunta("pared", "prueba: lista a los " + (miraProgreso - miraCambio) + " ms del cambio"); miraCambio = 0; }
            // al salir del reposo: en ese cuadro y los 3 siguientes, cuantas casillas visibles tienen ya su textura al dia (es lo que se va a pintar)
            if (miraPodia && !puede) miraSale = 0;
            miraPodia = puede;
            if (miraSale >= 0)
            {
                if (miraSale > 0)   // (el estado que dejo el cuadro anterior: ya armado)
                {
                    int con = 0, dia = 0;
                    for (int i = 0; i < gridN; i++)
                    {
                        if (gridTex[i] != IntPtr.Zero) con++;
                        CellTex t = null; if (gridBuf[i].Key != null) cellTexCache.TryGetValue(gridBuf[i].Key, out t);
                        if (t != null && ReferenceEquals(t.Bmp, gridBuf[i].Bmp) && (!gridBuf[i].Direct || gridBuf[i].FullCover == null || nativeGridTex[i] != IntPtr.Zero)) dia++;
                    }
                    RocolaOs.Apunta("pared", "prueba: sale del reposo, cuadro " + miraSale + ": " + gridN + " casillas, " + con + " con textura, " + dia + " al dia, opacidad " + (WallOpacity > 0f ? "visible" : "cero"));
                }
                if (++miraSale > 4) miraSale = -1;
            }
            if (++miraCuadros % 100 == 0) RocolaOs.Apunta("pared", "prueba: " + miraCuadros + " cuadros, " + miraCallados + " sin armar, " + miraSoltadas + " casillas apuntando a portadas ya soltadas (ahora: puede " + puede + ", expandida " + IdleExpandTarget + ", " + idleBlend.ToString("0.00") + ", opacidad " + WallOpacity.ToString("0.00") + ")");
        }
    }

    public partial class Form1
    {
        private long paredPruebaT0; private int paredPruebaHecho;
        // ROCOLA_PRUEBA_PARED: releer la biblioteca o pasar de pagina en pleno reposo, sin tocar un boton
        private void RocolaOsParedPruebaHora()
        {
            if (GpuPanel.ParedPrueba == null || gpuPanel == null) return;
            if (paredPruebaT0 == 0) paredPruebaT0 = Environment.TickCount64;
            string[] pasos = GpuPanel.ParedPrueba.Split(',');
            if (paredPruebaHecho >= pasos.Length) return;
            string[] p = pasos[paredPruebaHecho].Split('@');
            if (p.Length < 2) { paredPruebaHecho++; return; }
            if (Environment.TickCount64 - paredPruebaT0 < 1000L * int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture)) return;
            paredPruebaHecho++;
            if (p[0] == "relee") { gpuPanel.RocolaOsParedPruebaCambio("se relee la biblioteca"); StartScan(AllMusicRoots()); }
            else if (p[0] == "pagina") { gpuPanel.RocolaOsParedPruebaCambio("se pasa de pagina"); page++; selAlbumIndex = page * PageSize; RefreshAlbums(); }
        }
    }
}
#endif

namespace Rocola
{
    public partial class Form1
    {
        private void RocolaOsParedCambia()   // cambio la pagina o la lista, o llego una portada: la pared callada se arma en el cuadro siguiente
        {
#if ROCOLA_GPU
            if (RocolaOs.Activo) GpuPanel.RocolaOsParedCambio();
#endif
        }
        // una portada de la basura se acaba de soltar: la rejilla se arma en el cuadro siguiente, antes de volver a usarse (mismo hilo que el dibujo)
        private void RocolaOsParedSoltada()
        {
#if ROCOLA_GPU
            GpuPanel.RocolaOsParedCambio();
#endif
        }
        private void RocolaOsParedPrueba()   // solo con ROCOLA_PRUEBA_PARED
        {
#if ROCOLA_GPU
            RocolaOsParedPruebaHora();
#endif
        }
    }
}
