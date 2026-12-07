// EL BUSCADOR, MENOS TRABAJO POR TECLA Y POR CUADRO (version 53, B12, B14 -la parte de la tarjeta grafica-, B20 y B21 de PLAN_53_MEMORIA.md). AUTOMATICO, sin
// interruptor: lo que se ve es LO MISMO, byte a byte.
//   B12 (ganchos g962 en Codigo/BuscadorPortadasGpu.cs, Miniatura, y g963 en Codigo/Form1.Portadas.cs, el trabajador de las portadas): la miniatura de la portada
//       de cada tarjeta (la portada escalada al cuadrado de la tarjeta, Escala) se hacia en el hilo de la pantalla al hornear las tarjetas. Ahora, con el buscador
//       con portadas abierto, el trabajador que acaba de leer una portada la escala ahi mismo (con la MISMA Escala, sobre el MISMO mapa que despues publica: antes de
//       que nadie mas lo vea) al lado que esta usando el buscador, y la deja a la mano; Miniatura la toma si es de ese mapa y de ese lado. Si no esta (la portada ya
//       estaba en memoria, otro lado, o el buscador cerrado), Escala en el hilo de la pantalla como siempre.
//   B14 (gancho g964 en Codigo/BuscadorLigeroGpu.cs, SubeUi): la linea «Resultados de «…» (escribiste «…»)» tiene su propio trozo en la imagen quieta del buscador
//       (RocolaOs.BuscadorSugerenciasQuieto.cs); aqui se sube a la tarjeta ese segundo trozo, ademas del del panel. Si no se puede, la imagen entera como siempre.
//   B20: la memoria de letras de Skia (los glifos ya hechos) de 2 MB a 16 MB, una vez al arrancar: las letras grandes de las tarjetas (la 51) la vaciaban y cada
//       hornada volvia a rasterizar los glifos. No cambia ningun punto (es solo donde se guardan).
//   B21 (gancho g961 en Codigo/BuscadorPortadasGpu.cs, FirmaPieza): la firma de la casilla de lo escrito, que se pide en cada cuadro, armaba el texto «N resultados»
//       (n.ToString("#,0") y sumas de cadenas) solo para sacarle su hash. Ahora el hash se recuerda mientras no cambie nada de lo que entra en ese texto (la lista, su
//       tamano y su primera tarjeta, la consulta, el total, el modo de atajo, la espera de Spotify y si esta disponible -que se sigue preguntando en cada cuadro, como
//       antes: su margen de 2 s avanza al preguntar-); el numero que entra en la firma es EXACTAMENTE el de antes (el hash de ese mismo texto).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsBuscadorLigero53
    {
        internal const long LetrasSkia = 16L * 1024 * 1024;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void MemoriaDeLetras()
        {
            // B20: una vez, al arrancar (no cambia ningun punto)
            try { SKGraphics.SetFontCacheLimit(LetrasSkia); } catch { }
        }
        internal static string MemoriaDeLetrasTexto()
        {
            try { return "memoria de letras de Skia: " + (SKGraphics.GetFontCacheUsed() / 1024) + " KB usados de " + (SKGraphics.GetFontCacheLimit() / 1024) + " KB, " + SKGraphics.GetFontCacheCountUsed() + " glifos"; }
            catch { return ""; }
        }
    }

    public partial class Form1
    {
        // ---------------------------------------------------------------- B12: las miniaturas del buscador, hechas en el hilo de las portadas
        private sealed class RocolaOsMiniHecha { internal SKBitmap De, Mini; internal int Lado; }
        private static readonly object rocolaOsMiniCj = new object();
        private static readonly List<RocolaOsMiniHecha> rocolaOsMinis = new List<RocolaOsMiniHecha>();
        private const int RocolaOsMinisTope = 24;              // (lo que espera a ser tomado: 12 tarjetas por pantalla y la fila que sigue; la 53, B4: de 48 a 24)
        private static long rocolaOsMiniHechas, rocolaOsMiniTomadas;

        // g963 (Form1.Portadas.cs, el trabajador): la portada recien leida, ANTES de publicarla en la cache (nadie mas la tiene todavia)
        private void RocolaOsMiniPrepara(SKBitmap thumb)
        {
            SearchOverlay so = searchOverlay;
            int lado = so != null ? so.RocolaOsLadoMinis : -1;   // el lado de sus miniaturas (lo pone el hilo de la pantalla en Miniatura; leerlo de otro hilo solo puede dar uno viejo: entonces no se usa)
            if (thumb == null || lado < 4 || !gpuEnabled || !searchOpen || searchOverlay == null || !searchOverlay.Nuevo || !RocolaOs.Activo) return;
            SKBitmap m;
            try { m = SearchOverlay.Escala(thumb, lado); } catch { return; }
            lock (rocolaOsMiniCj)
            {
                rocolaOsMinis.Add(new RocolaOsMiniHecha { De = thumb, Mini = m, Lado = lado });
                rocolaOsMiniHechas++;
                while (rocolaOsMinis.Count > RocolaOsMinisTope) { rocolaOsMinis[0].Mini.Dispose(); rocolaOsMinis.RemoveAt(0); }
            }
        }
        // g962 (BuscadorPortadasGpu.cs, Miniatura, en el hilo de la pantalla): la ya hecha de ESE mapa y ESE lado, o null (Escala como siempre)
        private static SKBitmap RocolaOsMiniToma(SKBitmap img, int lado)
        {
            if (img == null) return null;
            lock (rocolaOsMiniCj)
            {
                for (int i = 0; i < rocolaOsMinis.Count; i++)
                {
                    RocolaOsMiniHecha h = rocolaOsMinis[i];
                    if (!ReferenceEquals(h.De, img)) continue;
                    rocolaOsMinis.RemoveAt(i);
                    if (h.Lado == lado) { rocolaOsMiniTomadas++; return h.Mini; }
                    h.Mini.Dispose(); return null;
                }
            }
            return null;
        }
        // la 53 (B4): con el buscador cerrado nadie las va a tomar (el latido de 1 s, RocolaOsCartasSuelta): se sueltan, con sus miniaturas y sin tocar las portadas (no son nuestras)
        internal static void RocolaOsMiniSuelta()
        {
            lock (rocolaOsMiniCj)
            {
                if (rocolaOsMinis.Count == 0) return;
                for (int i = 0; i < rocolaOsMinis.Count; i++) { try { rocolaOsMinis[i].Mini.Dispose(); } catch { } }
                rocolaOsMinis.Clear();
            }
        }
        internal static string RocolaOsMiniTexto()
        {
            lock (rocolaOsMiniCj) return rocolaOsMiniHechas == 0 ? "" : "miniaturas hechas en el hilo de las portadas " + rocolaOsMiniHechas + ", usadas " + rocolaOsMiniTomadas;
        }

        internal static long RocolaOsCuentaRecordada() { return SearchOverlay.RocolaOsCuRecordados; }
        internal static long RocolaOsCuentaCalculada() { return SearchOverlay.RocolaOsCuCalculos; }

        // ---------------------------------------------------------------- B14: el segundo trozo (la linea «Resultados de») que sube la tarjeta
        private Rectangle rocolaOsUiExtra;       // lo pone RocolaOsSugSubida (g699) al decir el trozo del panel; lo toma SubeUi (g964) justo despues
        internal Rectangle RocolaOsUiExtraToma() { Rectangle z = rocolaOsUiExtra; rocolaOsUiExtra = Rectangle.Empty; return z; }

        private partial class SearchOverlay
        {
            internal int RocolaOsLadoMinis { get { return miniaturasLado; } }
            // g962
            private static SKBitmap RocolaOsMiniPrevia(SKBitmap img, int lado) { return RocolaOsMiniToma(img, lado); }

            // ---------------------------------------------------------------- B21: el hash del texto de la casilla de lo escrito, recordado
            private bool rocolaOsCuHay, rocolaOsCuActivo, rocolaOsCuDisp, rocolaOsCuBuscando, rocolaOsCuReserv;
            private object rocolaOsCuLista, rocolaOsCuPrimero, rocolaOsCuEspera;
            private int rocolaOsCuN, rocolaOsCuKind, rocolaOsCuTotal, rocolaOsCuHash;
            private string rocolaOsCuModo, rocolaOsCuQuery, rocolaOsCuTotalDe;
            internal static long RocolaOsCuCalculos, RocolaOsCuRecordados;
            // g961 (FirmaPieza, casilla de lo escrito): lo mismo que daba Mix(h, TextoCuenta()): el hash del texto (0 si es null)
            internal int RocolaOsCuentaFirma()
            {
                bool activo = RocolaOs.Activo;
                bool disp = !activo || RocolaOsSpDisp.Disponible;   // (se pregunta en cada cuadro, como antes)
                List<SearchItem> lista = Results;
                int nl = lista != null ? lista.Count : -1;
                SearchItem p0 = nl > 0 ? lista[0] : null;
                int kind = p0 != null ? p0.Kind : -1;
                bool buscando = RocolaOsBuscando();
                if (rocolaOsCuHay && activo == rocolaOsCuActivo && disp == rocolaOsCuDisp && buscando == rocolaOsCuBuscando && RocolaOsReservando == rocolaOsCuReserv
                    && ReferenceEquals(lista, rocolaOsCuLista) && nl == rocolaOsCuN && ReferenceEquals(p0, rocolaOsCuPrimero) && kind == rocolaOsCuKind
                    && ReferenceEquals(rocolaOsEsperaLista, rocolaOsCuEspera) && TotalResultados == rocolaOsCuTotal
                    && string.Equals(ModoAtajo, rocolaOsCuModo, StringComparison.Ordinal) && string.Equals(Query, rocolaOsCuQuery, StringComparison.Ordinal)
                    && string.Equals(TotalDe, rocolaOsCuTotalDe, StringComparison.Ordinal))
                { RocolaOsCuRecordados++; return rocolaOsCuHash; }
                string t = TextoCuenta();
                RocolaOsCuCalculos++;
                rocolaOsCuHash = t == null ? 0 : t.GetHashCode();
                rocolaOsCuHay = true; rocolaOsCuActivo = activo; rocolaOsCuDisp = disp; rocolaOsCuBuscando = buscando; rocolaOsCuReserv = RocolaOsReservando;
                rocolaOsCuLista = lista; rocolaOsCuN = nl; rocolaOsCuPrimero = p0; rocolaOsCuKind = kind; rocolaOsCuEspera = rocolaOsEsperaLista; rocolaOsCuTotal = TotalResultados;
                rocolaOsCuModo = ModoAtajo; rocolaOsCuQuery = Query; rocolaOsCuTotalDe = TotalDe;
                return rocolaOsCuHash;
            }
        }
    }

    internal sealed partial class GpuPanel
    {
        // g964 (BuscadorLigeroGpu.cs, SubeUi): ademas del trozo que dijo GetUiCambio, el segundo trozo de esa misma hornada (la linea «Resultados de»); false si no
        // se pudo subir (entonces la imagen va entera, como siempre)
        private bool RocolaOsSubeOtroTrozo(SKBitmap ub)
        {
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return true;
            Rectangle z = f.RocolaOsUiExtraToma();
            if (z.IsEmpty) return true;
            if (!new Rectangle(0, 0, ub.Width, ub.Height).Contains(z)) return false;
            return stars.UpdateOverlayRegion(uiTex, ub, z);
        }
    }
}
#endif
