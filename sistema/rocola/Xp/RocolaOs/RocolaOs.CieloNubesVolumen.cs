// LAS NUBES CON VOLUMEN (la 59, «Cielo, luna y vidrio», aprobada el 22-12-2026). Clave nubes_volumen (con nubes=1; en 0, las ocho manchas de la 58).
//
// LOS RECURSOS (RocolaOs/Recursos/nube-*.png, hechos con nubes de verdad en 3D): cada cumulo y cada franja de «manto» en dos PNG: -a (R cubierta, G luz de la
// izquierda, B luz de arriba) y -b (R luz de la derecha, G y B luz de detras). Un hilo de fondo (nice 19) los TINE con los colores de la hora y del clima y los
// junta en UNA sola imagen (atlas) que se sube un pedazo por cuadro. Asi TODAS las nubes, los cirros y las orillas van en UN SOLO dibujo.
// LO QUE SE VE sale de RocolaOsCieloReal (continuo): Bajas = cuantos cumulos y de que tamano; Medias y Total = la franja de manto (que entonces sustituye a
// los cumulos); Altas = cirros; Espesor = de blanca a gris oscura; Desarrollo = torres mas altas; viento = la deriva.
// Cada nube es una rejilla de celdas (las vacias no se pintan): con ella se oscurece detras de la letra y se desvanece junto al horizonte.
using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // LAS IMAGENES: donde va cada una en el atlas, el tenido (hilo de fondo) y la subida (hilo de la pantalla, un pedazo por cuadro)
    internal static unsafe class RocolaOsNubesAtlas
    {
        internal const int Ancho = 1024, Alto = 1132;
        // 0 y 1: manto; 2 a 6: cumulos; 7: cirro; 8 y 9: orilla del manto (a la mitad); 10 a 14: orilla de los cumulos (a la mitad)
        internal const int Manto = 0, Cumulo = 2, Cirro = 7, OrillaManto = 8, OrillaCumulo = 10, Piezas = 15;
        private static readonly int[,] R = {
            { 0, 0, 1024, 177 }, { 0, 179, 1024, 205 },
            { 0, 386, 448, 121 }, { 450, 386, 448, 151 }, { 0, 539, 448, 133 }, { 450, 539, 448, 146 }, { 0, 687, 448, 171 },
            { 450, 687, 512, 160 },
            { 0, 860, 510, 89 }, { 512, 860, 510, 103 },
            { 0, 965, 224, 61 }, { 226, 965, 224, 76 }, { 452, 965, 224, 67 }, { 678, 965, 224, 73 }, { 0, 1043, 224, 86 } };
        private static readonly string[] Nombres = { "nube-manto1", "nube-manto2", "nube-cumulo1", "nube-cumulo2", "nube-cumulo3", "nube-cumulo4", "nube-cumulo5", "nube-cirro" };
        // la rejilla de cada pieza (columnas, filas): las orillas usan la de su nube
        internal static int Gx(int p) { p = Base(p); return p < Cumulo ? 16 : (p == Cirro ? 8 : 8); }
        internal static int Gy(int p) { p = Base(p); return p == Cirro ? 3 : 4; }
        internal static int Base(int p) { return p >= OrillaCumulo ? p - OrillaCumulo + Cumulo : (p >= OrillaManto ? p - OrillaManto : p); }
        internal static int W(int p) { return R[p, 2]; }
        internal static int H(int p) { return R[p, 3]; }
        internal static float U(int p, float f) { return (R[p, 0] + 0.5f + f * (R[p, 2] - 1)) / Ancho; }
        internal static float V(int p, float f) { return (R[p, 1] + 0.5f + f * (R[p, 3] - 1)) / Alto; }
        internal static readonly ulong[] Ocupadas = new ulong[8];       // las celdas de cada pieza que tienen algo
        internal static readonly float[] Tope = new float[Piezas];      // por cuanto multiplicar para que la pieza no pase de la luminancia 0,17 (detras de la letra)

        // LOS COLORES DE UN TENIDO: 5 luces (izquierda, arriba, derecha, detras-izq, detras-der) x 3, ambiente arriba y abajo x 3, y 5 de la orilla x 3
        internal const int Colores = 36;
        private static readonly float[] pedido = new float[Colores];
        private static IntPtr lienzo;                      // el atlas tenido (B, G, R, A)
        private static int estado;                         // 0 libre; 1 el hilo tiñe; 2 hay que subir
        private static int subida;
        private static readonly AutoResetEvent aviso = new AutoResetEvent(false);
        private static Thread hilo;
        private static bool fallo;
        internal static uint Textura;
        internal static bool Lista;                        // ya subida entera al menos una vez
        internal static int Tenidos, Subidas;              // (pruebas)
        internal static bool Fallo { get { return fallo; } }
        internal static bool Libre { get { return Volatile.Read(ref estado) == 0 && !fallo; } }

        internal static void Pide(float[] colores)
        {
            if (!Libre) return;
            Array.Copy(colores, pedido, Colores);
            if (hilo == null) hilo = RocolaOs.Hilo("nubes59", Bucle);
            Volatile.Write(ref estado, 1);
            aviso.Set();
        }
        // (23-12-2026) CON EL ESTILO «NUEVO» ESTAS NUBES YA NO SE PINTAN: quien pasa del «Anterior» al «Nuevo» dejaba cargado todo lo suyo (la textura, 4,6 MB en la
        // tarjeta; los PNG abiertos y el lienzo, mas de 10 MB de memoria). Se suelta (RocolaOsCnSueltaNubes) y, si se vuelve al «Anterior», se hace otra vez como
        // al prender. En el hilo de la pantalla; con el hilo de fondo tinendo se deja para el cuadro siguiente. true = ya no queda nada
        internal static long SueltaTarjeta, SueltaMemoria;  // (la bitacora) lo ultimo que se solto, en bytes
        internal static bool Cargado { get { return Textura != 0 || lienzo != IntPtr.Zero || planoA != null; } }
        internal static bool Suelta()
        {
            if (Volatile.Read(ref estado) == 1) return false;   // (en 0 y en 2 el hilo de fondo solo espera)
            SueltaTarjeta = TexturasGl.Bytes; SueltaMemoria = lienzo != IntPtr.Zero ? Piezas1(Piezas) : 0;
            foreach (byte[][] x in new[] { planoA, planoB }) if (x != null) foreach (byte[] y in x) if (y != null) SueltaMemoria += y.Length;
            if (Textura != 0) { TexturasGl.Borra(Textura); Textura = 0; }
            SueltaTarjeta -= TexturasGl.Bytes;
            Lista = false; subida = 0;
            if (lienzo != IntPtr.Zero) { NativeMemory.Free((void*)lienzo); lienzo = IntPtr.Zero; }
            planoA = planoB = null;
            Volatile.Write(ref estado, 0);
            return true;
        }
        // una pieza por cuadro, en el hilo de la pantalla
        internal static void Sube()
        {
            if (Volatile.Read(ref estado) != 2) return;
            if (Textura == 0 || !TexturasGl.Existe(Textura))
            {
                Textura = TexturasGl.Nueva(Ancho, Alto); Lista = false; subida = 0;
                if (Textura == 0) { fallo = true; Volatile.Write(ref estado, 0); return; }
            }
            int p = subida;
            byte* origen = (byte*)lienzo + Piezas1(p);
            TexturasGl.Sube(Textura, R[p, 0], R[p, 1], R[p, 2], R[p, 3], (IntPtr)origen);
            Subidas++;
            if (++subida >= Piezas) { subida = 0; Lista = true; Volatile.Write(ref estado, 0); }
        }
        // las piezas van una tras otra en el lienzo (cada una con sus filas seguidas, como las pide glTexSubImage2D)
        private static long Piezas1(int p) { long o = 0; for (int i = 0; i < p; i++) o += (long)R[i, 2] * R[i, 3] * 4; return o; }

        // (pruebas) teñir en este hilo y mirar un punto de una pieza (0xAARRGGBB)
        internal static void TenirAqui(float[] c) { Array.Copy(c, pedido, Colores); Abre(); Tine(); }
        internal static uint Punto(int p, int x, int y) { byte* d = (byte*)lienzo + Piezas1(p) + (long)(y * R[p, 2] + x) * 4; return (uint)(d[3] << 24 | d[2] << 16 | d[1] << 8 | d[0]); }

        // ---------- el hilo ----------
        private static byte[][] planoA, planoB;            // los PNG abiertos (R, G, B, A)
        private static void Bucle()
        {
            while (true)
            {
                aviso.WaitOne();   // (los PNG abiertos, unos 6 MB, se quedan: volver a abrirlos en cada cambio de color adelantaba la limpieza de memoria)
                if (Volatile.Read(ref estado) != 1) continue;
                try
                {
                    Abre();
                    Tine();
                    Tenidos++;
                    Volatile.Write(ref estado, 2);
                }
                catch (Exception ex) { fallo = true; Volatile.Write(ref estado, 0); RocolaOs.Apunta("cielo", "las nubes con volumen fallan (" + ex.Message + "): sin ellas"); }
            }
        }
        private static byte[] Abre(string nombre, int w, int h)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre))
            {
                if (s == null) throw new FileNotFoundException(nombre);
                using (SKBitmap b = SKBitmap.Decode(s, new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul)))
                {
                    byte[] d = new byte[w * h * 4];
                    Marshal.Copy(b.GetPixels(), d, 0, d.Length);
                    return d;
                }
            }
        }
        private static void Abre()
        {
            if (planoA != null) return;
            planoA = new byte[8][]; planoB = new byte[8][];
            for (int i = 0; i < 8; i++)
            {
                int w = R[i, 2], h = R[i, 3];
                if (i == Cirro) planoA[i] = Abre(Nombres[i] + ".png", w, h);
                else { planoA[i] = Abre(Nombres[i] + "-a.png", w, h); planoB[i] = Abre(Nombres[i] + "-b.png", w, h); }
                // las celdas con algo (con 2 px de margen)
                int gx = Gx(i), gy = Gy(i); ulong m = 0;
                for (int c = 0; c < gx * gy; c++)
                {
                    int x0 = Math.Max(0, (c % gx) * w / gx - 2), x1 = Math.Min(w, (c % gx + 1) * w / gx + 2), y0 = Math.Max(0, (c / gx) * h / gy - 2), y1 = Math.Min(h, (c / gx + 1) * h / gy + 2);
                    bool hay = false;
                    for (int y = y0; y < y1 && !hay; y++) for (int x = x0; x < x1; x++) if (planoA[i][(y * w + x) * 4] > 3) { hay = true; break; }
                    if (hay) m |= 1UL << c;
                }
                Ocupadas[i] = m;
            }
        }
        private static void Tine()
        {
            if (lienzo == IntPtr.Zero) lienzo = (IntPtr)NativeMemory.Alloc((nuint)Piezas1(Piezas));
            float[] c = pedido;
            for (int p = 0; p <= Cirro; p++)
            {
                byte* d = (byte*)lienzo + Piezas1(p);
                int w = R[p, 2], h = R[p, 3];
                byte[] a = planoA[p], b = planoB[p];
                float maximo = 0f;
                for (int y = 0; y < h; y++)
                {
                    float t = h > 1 ? y / (float)(h - 1) : 0f;
                    float ar = c[15] + (c[18] - c[15]) * t, ag = c[16] + (c[19] - c[16]) * t, ab = c[17] + (c[20] - c[17]) * t;
                    for (int x = 0; x < w; x++, d += 4)
                    {
                        int o = (y * w + x) * 4;
                        float r, g, bl, al;
                        if (p == Cirro)
                        {   // gris = alfa: del color de la luz de arriba y el ambiente
                            al = Math.Min(1f, a[o] / 255f * 1.35f);
                            r = c[3] + c[15] * 1.6f + c[0] * 0.4f; g = c[4] + c[16] * 1.6f + c[1] * 0.4f; bl = c[5] + c[17] * 1.6f + c[2] * 0.4f;
                        }
                        else
                        {
                            al = a[o] / 255f;
                            float l0 = a[o + 1] / 255f, l1 = a[o + 2] / 255f, l2 = b[o] / 255f, l3 = b[o + 1] / 255f, l4 = b[o + 2] / 255f, k = 0.45f + 0.55f * l1;
                            r = l0 * c[0] + l1 * c[3] + l2 * c[6] + l3 * c[9] + l4 * c[12] + ar * k;
                            g = l0 * c[1] + l1 * c[4] + l2 * c[7] + l3 * c[10] + l4 * c[13] + ag * k;
                            bl = l0 * c[2] + l1 * c[5] + l2 * c[8] + l3 * c[11] + l4 * c[14] + ab * k;
                        }
                        if (r > 1f) r = 1f; if (g > 1f) g = 1f; if (bl > 1f) bl = 1f;
                        if (al > 0.3f) { float l = 0.2126f * r + 0.7152f * g + 0.0722f * bl; if (l > maximo) maximo = l; }
                        d[0] = (byte)(bl * 255f + 0.5f); d[1] = (byte)(g * 255f + 0.5f); d[2] = (byte)(r * 255f + 0.5f); d[3] = (byte)(al * 255f + 0.5f);
                    }
                }
                // la luminancia 0,17 (lineal) es 0,45 en la pantalla
                Tope[p] = maximo > 0.45f ? 0.45f / maximo : 1f;
            }
            // las orillas (de las luces de detras), a la mitad: color = lo que mas brilla, alfa = cubierta x brillo^1,5
            for (int p = OrillaManto; p < Piezas; p++)
            {
                int q = Base(p);
                byte* d = (byte*)lienzo + Piezas1(p);
                int w = R[p, 2], h = R[p, 3], W0 = R[q, 2], H0 = R[q, 3];
                byte[] a = planoA[q], b = planoB[q];
                for (int y = 0; y < h; y++)
                {
                    int yy = y * H0 / h;
                    for (int x = 0; x < w; x++, d += 4)
                    {
                        int o = (yy * W0 + x * W0 / w) * 4;
                        float l0 = a[o + 1] / 255f, l1 = a[o + 2] / 255f, l2 = b[o] / 255f, l3 = b[o + 1] / 255f, l4 = b[o + 2] / 255f;
                        float r = l0 * c[21] + l1 * c[24] + l2 * c[27] + l3 * c[30] + l4 * c[33];
                        float g = l0 * c[22] + l1 * c[25] + l2 * c[28] + l3 * c[31] + l4 * c[34];
                        float bl = l0 * c[23] + l1 * c[26] + l2 * c[29] + l3 * c[32] + l4 * c[35];
                        if (r > 1f) r = 1f; if (g > 1f) g = 1f; if (bl > 1f) bl = 1f;
                        float m = Math.Max(r, Math.Max(g, bl)), al = a[o] / 255f * m * (float)Math.Sqrt(m), k = m > 0.001f ? 255f / m : 0f;
                        d[0] = (byte)(bl * k + 0.5f); d[1] = (byte)(g * k + 0.5f); d[2] = (byte)(r * k + 0.5f); d[3] = (byte)(al * 255f + 0.5f);
                    }
                }
                Tope[p] = 1f;
            }
        }

        // ---------- los colores de la hora y del clima ----------
        // Los cuatro casos aprobados (tabla E de la maqueta): izquierda, arriba, derecha, detras-izq, detras-der; ambiente arriba y abajo; orilla
        private static readonly float[] EDia = { .62f,.64f,.62f, .34f,.36f,.38f, .05f,.06f,.08f, .10f,.10f,.10f, 0,0,0,  .24f,.33f,.48f, .17f,.25f,.40f,  0,0,0, 0,0,0, 0,0,0, .9f,.88f,.8f, .2f,.2f,.2f };
        private static readonly float[] ETarde = { .62f,.30f,.20f, .10f,.07f,.16f, .02f,.02f,.05f, .78f,.40f,.18f, .05f,.02f,.04f,  .17f,.12f,.28f, .25f,.10f,.20f,  0,0,0, 0,0,0, 0,0,0, 1f,.62f,.25f, 0,0,0 };
        private static readonly float[] ENoche = { .10f,.13f,.22f, .10f,.13f,.21f, .02f,.03f,.06f, .05f,.07f,.12f, .05f,.07f,.12f,  .035f,.055f,.12f, .03f,.04f,.095f,  0,0,0, 0,0,0, 0,0,0, .62f,.74f,1f, .62f,.74f,1f };
        private static readonly float[] ELluvia = { .05f,.07f,.11f, .15f,.19f,.27f, .04f,.05f,.09f, 0,0,0, 0,0,0,  .055f,.075f,.125f, .03f,.04f,.075f,  .35f,.4f,.62f, 0,0,0, .35f,.4f,.62f, .5f,.55f,.8f, .5f,.55f,.8f };
        // los espejos: izquierda con derecha y detras-izq con detras-der (en las luces y en la orilla)
        private static void Mezcla(float[] dst, float[] e, float peso, float derecha)
        {
            if (peso <= 0f) return;
            for (int i = 0; i < Colores; i++)
            {
                int j = i;
                if (i < 15) { int g = i / 3; j = i + (g == 0 ? 6 : g == 2 ? -6 : g == 3 ? 3 : g == 4 ? -3 : 0); }
                else if (i >= 21) { int g = (i - 21) / 3; j = i + (g == 0 ? 6 : g == 2 ? -6 : g == 3 ? 3 : g == 4 ? -3 : 0); }
                dst[i] += (e[i] + (e[j] - e[i]) * derecha) * peso;
            }
        }
        // solAlt en grados; derecha: 0 el astro a la izquierda, 1 a la derecha; luna 0 a 1; espesor 0 a 1; raya: el color de la hora (0 sin)
        internal static void ColoresDe(float[] dst, double solAlt, float derecha, float luna, float espesor, uint raya)
        {
            Array.Clear(dst, 0, Colores);
            float dia = RocolaOsCieloAstros.Paso(solAlt, 3, 24), tarde = RocolaOsCieloAstros.Paso(solAlt, -8, 0) * (1f - dia), noche = Math.Max(0f, 1f - dia - tarde);
            float nublado = RocolaOsCieloAstros.Paso(espesor, 0.22, 0.62), claro = 1f - nublado;
            float kn = 0.65f + 0.35f * Math.Min(1f, luna * 1.6f);   // sin luna, la noche mas apagada
            Mezcla(dst, EDia, dia * claro, derecha);
            Mezcla(dst, ETarde, tarde * claro, derecha);             // (como los demas, escrito con el sol a la izquierda)
            Mezcla(dst, ENoche, noche * claro * kn, derecha);
            // cerrado: el caso de lluvia, mas claro de dia que de noche, y mas negro en la tormenta
            float kl = (1f + 1.3f * dia + 0.5f * tarde) * (1f - 0.35f * RocolaOsCieloAstros.Paso(espesor, 0.68, 0.92));
            Mezcla(dst, ELluvia, nublado * kl, derecha);
            // de dia el cielo cerrado es gris, no azul
            float gris = 0.6f * dia * nublado;
            if (gris > 0f)
                for (int i = 0; i < 21; i += 3)
                {
                    float l = 0.3f * dst[i] + 0.55f * dst[i + 1] + 0.15f * dst[i + 2];
                    for (int k = 0; k < 3; k++) dst[i + k] += (l - dst[i + k]) * gris;
                }
            // con el cielo cerrado la orilla es la luz del relampago por dentro: clara, venga de donde venga
            for (int i = 21; i < Colores; i += 3)
            { dst[i] += (0.8f - dst[i]) * nublado; dst[i + 1] += (0.86f - dst[i + 1]) * nublado; dst[i + 2] += (1f - dst[i + 2]) * nublado; }
            // con el astro al centro (ni a la izquierda ni a la derecha) lo de los lados llega de arriba: si no, a mediodia las nubes saldrian grises
            float centro = 0.5f * (1f - Math.Abs(derecha * 2f - 1f));
            for (int i = 0; i < 3; i++) dst[3 + i] += centro * (dst[i] + dst[6 + i]);
            if (raya != 0 && tarde > 0f)
            {   // el color de la raya de la hora tine la luz del atardecer (a medias)
                float kr = 0.5f * tarde * claro, mr = ((raya >> 16) & 255) / 255f, mg = ((raya >> 8) & 255) / 150f, mb = (raya & 255) / 80f;
                for (int i = 0; i < 15; i += 3)
                {
                    dst[i] *= 1f + (Math.Min(1.2f, mr) - 1f) * kr; dst[i + 1] *= 1f + (Math.Min(1.4f, mg) - 1f) * kr; dst[i + 2] *= 1f + (Math.Min(1.6f, mb) - 1f) * kr;
                }
            }
        }
    }

    // LAS NUBES CON VOLUMEN (la mitad nueva del pintor de las nubes)
    internal sealed partial class RocolaOsCieloNubes
    {
        internal static bool Volumen;                       // este cuadro va con las nubes nuevas
        private const int Cumulos = 10, MantoBase = 11;     // casillas 0 a 9: cumulos; 11 a 13: las franjas de manto (para el rayo y las estrellas)
        private static readonly float[] vw = new float[Max], vh = new float[Max];
        private static readonly int[] vp = new int[Max];
        private static readonly float[] mantoX = new float[3], mantoY = new float[3], mantoW = new float[3], mantoH = new float[3], mantoA = new float[3];
        private static readonly int[] mantoP = { 0, 1, 0 };
        private static float cirroA, mantoTapa, mantoHasta;
        private const float CirroMin = 0.07f;
        private static float alfaEntra; private static double entraMs = -1;
        private static float carril = float.NaN, carrilPaso = 1f;
        private static Tarjeta.Vtx[] bv9 = new Tarjeta.Vtx[12000]; private static int nv9;
        // lo de cada pieza en este cuadro (para oscurecer detras de la letra)
        private static float calmaK, anchoP, hzP, altoP, reposoK, letraK;   // reposoK: cuanto del cielo entero; letraK: cuanta letra hay a la vista
        private static float ultimoPedido = -1e9f;
        private static readonly float[] colores = new float[RocolaOsNubesAtlas.Colores];
        private static readonly int[] firma = new int[RocolaOsNubesAtlas.Colores];
        // el rayo (lo apunta ArmaLuzVolumen; lo pinta PintaVolumen)
        private static int rayoK = -1; private static float rayoA; private static double rayoMs = -1, cuadroMs;

        internal static void PruebaPon(float anchoPantalla, float horizonte, float calma) { Volumen = true; alfaEntra = 1f; calmaK = calma; atrK = listaK = 0f; anchoP = anchoPantalla; hzP = horizonte; altoP = horizonte / 0.868f; reposoK = 0f; letraK = 0f; }
        internal static void PruebaLetra(float cuanta) { reposoK = 1f; letraK = cuanta; }
        internal static void PruebaSinPasado() { oscureceListo = false; faseLista = false; carril = float.NaN; }
        internal static float PruebaOscuro(float x, float y) { return OscuroEn(x, y, 0f, 0f); }
        internal static void PruebaCapas(float[] x) { for (int j = 0; j < 3; j++) x[j] = mantoX[j]; x[3] = (float)faseCirro * 1.45f * anchoP; }
        // CUANTO HAY QUE OSCURECER EN UN PUNTO (0 nada, 1 todo): detras de los textos y avisos. En el cielo entero (reposo) la columna de la letra solo cuenta
        // si hay letra a la vista; en lo demas, las zonas de siempre del clima
        internal static float Detras(float x, float y)
        {
            float pr = 0f;
            if (reposoK < 1f) pr = Math.Min(1f, RocolaOsClimaLuces.Proteccion(x, y) * 1.8f) * (1f - reposoK);
            if (reposoK > 0f && letraK > 0f)
            {
                float sx = anchoP / 1024f, sy = altoP / 768f, borde = 60f * sy;
                float dx = Math.Max(0f, Math.Max(185f * sx - x, x - 1020f * sx)), dy = Math.Max(0f, Math.Max(72f * sy - y, y - 380f * sy));
                float d = Math.Max(dx, dy);
                if (d < borde) pr = Math.Max(pr, reposoK * letraK * (1f - d / borde));
            }
            return pr;
        }
        // cuanto manto (0 nada, 1 cerrado): de las nubes medias o de un cielo casi todo tapado
        internal static float MantoDe(float medias, float total) { return Math.Max(RocolaOsCieloAstros.Paso(medias, 0.32, 0.85) * RocolaOsCieloAstros.Paso(total, 0.55, 0.85), RocolaOsCieloAstros.Paso(total, 0.74, 0.98)); }
        // cuantos cumulos (continuo): el manto los va sustituyendo
        internal static float CumulosDe(float bajas, float manto) { return Math.Min(Cumulos, bajas < 0.35f ? bajas * 10f : 3.5f + (bajas - 0.35f) * 11f) * (1f - 0.95f * manto); }

        private static void LoDelCielo(RocolaOsCieloFoto f, out float bajas, out float medias, out float altas, out float total, out float espesor, out float desarrollo)
        {
            if (f.ClimaReal && RocolaOsCieloReal.Listo)
            {
                bajas = RocolaOsCieloReal.Bajas; medias = RocolaOsCieloReal.Medias; altas = RocolaOsCieloReal.Altas; total = RocolaOsCieloReal.Total;
                espesor = RocolaOsCieloReal.Espesor; desarrollo = RocolaOsCieloReal.Desarrollo;
                if (!f.ClimaSabido) bajas = 0.3f;   // sin saber el clima: unas pocas de adorno, como siempre
            }
            else
            {   // con los nueve tipos de la 58
                total = RocolaOsCieloClimaVista.Nubes; espesor = RocolaOsCieloClimaVista.Gris;
                bajas = total * 0.75f; medias = total * 0.6f * RocolaOsCieloAstros.Paso(espesor, 0.2, 0.4); altas = 0.2f * (1f - total);
                desarrollo = RocolaOsCieloClimaVista.Tormenta;
                if (!f.ClimaSabido || !f.ClimaVa) bajas = 0.3f;
            }
        }

        // donde esta cada nube en este cuadro (lo mismo que Coloca, con las nuevas)
        internal static void ColocaVolumen(RocolaOsCieloFoto f, int ancho, int alto, float hz, float calma)
        {
            float bajas, medias, altas, total, espesor, desarrollo;
            LoDelCielo(f, out bajas, out medias, out altas, out total, out espesor, out desarrollo);
            float manto = MantoDe(medias, total), cuantos = CumulosDe(bajas, manto);
            double corrido = Corrido(true);
            float alfa = 0.95f * (0.5f + 0.5f * calma) * alfaEntra;
            Visibles = 0;
            float grande = 1.07f - 0.3f * RocolaOsCieloAstros.Paso(CumulosDe(bajas, 0f), 3.5, 8.0);   // lo tapado crece siempre con el porcentaje: mas nubes y casi igual de grandes
            for (int k = 0; k < Cumulos; k++)
            {
                float vis = RocolaOsCieloAstros.Paso(cuantos - k, 0.0, 1.0);
                bool lejos = k % 3 == 2;
                int p = RocolaOsNubesAtlas.Cumulo + (k * 3 + 1) % 5;
                float w = (0.19f + 0.14f * Azar(k, 11)) * ancho * (0.82f + 0.3f * Math.Min(1f, bajas)) * (lejos ? 0.62f : 1f) * (0.35f + 0.65f * vis) * grande;
                float h = w * RocolaOsNubesAtlas.H(p) / RocolaOsNubesAtlas.W(p) * (0.85f + 0.4f * desarrollo) * (0.82f + 0.36f * Azar(k, 14));
                float span = ancho + 1.4f * w;
                double x = (fase[k] = Vuelta(fase[k] + corrido * (lejos ? 0.55f : 1f) / span)) * span;
                float y = (lejos ? 0.52f + 0.22f * Azar(k, 13) : 0.11f + 0.46f * Azar(k, 13)) * hz;
                if (k == 0)
                {   // la que pasa frente al sol o a la luna: a su altura, y cambia de altura de a poco (al abrir un disco o al cambiar del sol a la luna no brinca)
                    float quiere = LaneY > 0f ? Math.Min(LaneY + 0.12f * h, 0.74f * hz) : y;
                    carril = float.IsNaN(carril) ? quiere : carril + (quiere - carril) * carrilPaso;
                    y = carril;
                }
                vp[k] = p; vw[k] = w; vh[k] = h;
                Cx[k] = (float)x - 0.7f * w; Cy[k] = y; Rx[k] = w * 0.45f; Ry[k] = h * 0.227f;
                Al[k] = vis * alfa * (lejos ? 0.8f : 1f);
                if (Al[k] > 0.01f) Visibles++;
            }
            Al[10] = 0f; vw[10] = 0f;
            // las franjas de manto: la de arriba tapa la orilla de la pantalla; las de atras mas lentas y tenues
            mantoTapa = 0f; mantoHasta = 0f;
            for (int j = 0; j < 3; j++)
            {
                float a = Math.Max(0f, Math.Min(1f, manto * 2.4f - j * 0.7f));
                int p = mantoP[j];
                float w = (j == 0 ? 1.45f : j == 1 ? 1.3f : 1.16f) * ancho, h = (j == 0 ? 0.2f : j == 1 ? 0.185f : 0.16f) * alto * (0.82f + 0.18f * espesor);
                h *= 0.69f + 0.31f * RocolaOsCieloAstros.Paso(total, 0.86, 1.0);   // con poco menos que cerrado, franjas mas delgadas (no pasar de lo de la 58)
                float y = (j == 0 ? 0.09f : j == 1 ? 0.30f : 0.51f) * hz - (1f - a) * 0.5f * h;   // (se enciman y llegan hasta abajo: un techo, no rayas)
                double x = (faseManto[j] = Vuelta(faseManto[j] + corrido * (j == 0 ? 1.25f : j == 1 ? 0.8f : 0.5f) / w)) * w;
                mantoX[j] = (float)x - w; mantoY[j] = y; mantoW[j] = w; mantoH[j] = h;
                mantoA[j] = a * (j == 0 ? 1f : j == 1 ? 0.92f : 0.75f) * (0.72f + 0.28f * espesor) * (0.5f + 0.5f * calma) * alfaEntra;
                if (mantoA[j] > mantoTapa) mantoTapa = mantoA[j];
                if (mantoA[j] > 0.05f) mantoHasta = Math.Max(mantoHasta, y + 0.4f * h);
                int s = MantoBase + j;
                Cx[s] = ancho * (j == 0 ? 0.3f : j == 1 ? 0.68f : 0.5f); Cy[s] = Math.Max(y, 0.05f * hz); Rx[s] = ancho * 0.15f; Ry[s] = h * 0.2f;
                Al[s] = mantoA[j]; vw[s] = 0f;
                if (Al[s] > 0.01f) Visibles++;
            }
            cirroA = RocolaOsCieloAstros.Paso(altas, 0.04, 0.7) * (1f - manto) * 0.55f * (0.5f + 0.5f * calma) * alfaEntra;
            faseCirro = Vuelta(faseCirro + corrido * 0.3 / (1.45 * ancho));   // (su vuelta: el ancho de la pantalla mas el de un cirro)
            if (cirroA < CirroMin) cirroA = 0f;   // casi invisibles no se pintan: cuestan lo mismo que los que se ven
            if (cirroA > 0f && Visibles == 0) Visibles = 1;
            ArmaCobertura();
        }

        private void PreparaVolumen(GpuPanel p, RocolaOsCieloFoto f, RocolaOsCieloEscena e)
        {
            cuadroMs = e.Ms;
            carrilPaso = 1f - (float)Math.Exp(-Math.Max(0.0, Math.Min(0.25, e.Dt)) / 0.9);
            RocolaOsNubesAtlas.Sube();
            // ¿hay que volver a tenir? (cuando la luz cambio lo bastante para notarse, y como mucho cada 1,5 s)
            if (RocolaOsNubesAtlas.Libre && (e.Ms - ultimoPedido > 1500.0 || !RocolaOsNubesAtlas.Lista))
            {
                bool delSol = RocolaOsCieloClimaVista.Sol >= RocolaOsCieloClimaVista.Luna || f.SolAlt > -8;
                double alt = delSol ? f.SolAlt : f.LunaAlt, az = delSol ? f.SolAz : f.LunaAz;
                float ax, ay; RocolaOsCieloAstros.Proyecta(RocolaOsCieloAstros.Este(alt, az), alt, e.Ancho, e.Horizonte, out ax, out ay);
                float derecha = Math.Max(0f, Math.Min(1f, 0.5f + (ax - 0.5f * e.Ancho) / (0.55f * e.Ancho)));
                float espesor = f.ClimaReal && RocolaOsCieloReal.Listo ? RocolaOsCieloReal.Espesor : RocolaOsCieloClimaVista.Gris;
                RocolaOsNubesAtlas.ColoresDe(colores, f.SolAlt, derecha, RocolaOsCieloClimaVista.Luna, espesor, f.Raya);
                bool cambia = false;
                for (int i = 0; i < colores.Length; i++) { int q = (int)(colores[i] * 40f + 0.5f); if (Math.Abs(q - firma[i]) > 1 || !RocolaOsNubesAtlas.Lista) cambia = true; }
                if (cambia)
                {
                    for (int i = 0; i < colores.Length; i++) firma[i] = (int)(colores[i] * 40f + 0.5f);
                    RocolaOsNubesAtlas.Pide(colores); ultimoPedido = (float)e.Ms;
                }
            }
            // entran en 2 s cuando las texturas estan listas (sin salto); si vienen del estilo «Nuevo», ya las tapa la foto que se va: enteras desde el principio
            if (!RocolaOsNubesAtlas.Lista) { alfaEntra = 0f; entraMs = -1; }
            else
            {
                if (entraMs < 0) entraMs = p.CnTapado ? e.Ms - 2000.0 : e.Ms;
                alfaEntra = (float)Math.Min(1.0, (e.Ms - entraMs) / 2000.0);
            }
            RocolaOsClimaLuces.ZonasDe(e);
            anchoP = e.Ancho; hzP = e.Horizonte; altoP = e.Alto;
            Form1 r = RocolaOs.LaRocola;
            Oscurece(e, e.Modo == 4 && r != null ? r.RocolaOsAtrLista() : 0f);
            letraK = p.RocolaOsLetraAlfaAhora;
            ColocaVolumen(f, e.Ancho, e.Alto, e.Horizonte, e.Calma);
        }

        // CUANTO SE OSCURECEN, sin escalones: cada numero va hacia lo que toca en unas decimas (0,3 s), para que al empezar una cancion, tocar un boton o
        // entrar la atraccion ninguna nube cambie de gris a blanco en un cuadro. calmaK: alguien elige o la pared a la vista (baja con el reposo, no de golpe);
        // atrK y listaK: la columna de textos de la atraccion y la pagina de lo mas pedido.
        private static float atrK, listaK;
        private static bool oscureceListo;
        internal static void Oscurece(RocolaOsCieloEscena e, float lista)
        {
            float calma = Math.Max(0f, Math.Min(1f, (1f - e.Calma) / 0.65f));
            if (e.Pared && e.Modo != 4) calma = Math.Max(calma, 1f - RocolaOsCieloAstros.Paso(e.Reposo, 0.1, 0.6));
            float reposo = (e.Modo == 1 || e.Pared) && e.Modo != 4 ? RocolaOsCieloAstros.Paso(e.Reposo, 0.3, 0.7) : 0f;
            float k = oscureceListo ? 1f - (float)Math.Exp(-Math.Max(0.0, e.Dt) / 0.3) : 1f;
            oscureceListo = true;
            calmaK += (calma - calmaK) * k; reposoK += (reposo - reposoK) * k;
            atrK += ((e.Modo == 4 ? 1f : 0f) - atrK) * k; listaK += (lista - listaK) * k;
        }
        // lo oscuro de un punto de una pieza cuyas celdas miden cw x ch
        private static float OscuroEn(float x, float y, float cw, float ch)
        {
            float pr = calmaK;
            if (pr < 1f) pr = Math.Max(pr, Detras(x, y));
            if (pr < 1f && atrK > 0.001f)
            {
                RectangleF c = Form1.ColumnaEscaparate((int)anchoP, (int)altoP);
                pr = Math.Max(pr, atrK * Caja(x, y, c.X, c.Y, c.Right, c.Bottom, cw, ch));
                if (listaK > 0.001f)
                {
                    RectangleF pag; float cabW, cabH, filasY, filaH;
                    Form1.GeometriaTop((int)anchoP, (int)altoP, out pag, out cabW, out cabH, out filasY, out filaH);
                    pr = Math.Max(pr, atrK * listaK * Caja(x, y, pag.X, pag.Y, pag.Right, pag.Bottom, cw, ch));
                }
            }
            return pr;
        }
        // 1 en el rectangulo y a una celda de el (asi toda celda que lo toque queda oscura entera), y de ahi se desvanece en 80 px (de 768)
        private static float Caja(float x, float y, float x0, float y0, float x1, float y1, float cw, float ch)
        {
            float dx = Math.Max(0f, Math.Max(x0 - x, x - x1) - cw), dy = Math.Max(0f, Math.Max(y0 - y, y - y1) - ch);
            return Math.Max(0f, 1f - Math.Max(dx, dy) / (80f * altoP / 768f));
        }

        // ---------- la malla ----------
        private const int MaxPuntos = 17 * 6;
        private static readonly uint[] col9 = new uint[MaxPuntos];
        private static float Onda(int i, int gx) { double a = 2 * Math.PI * i / gx; return (float)(0.11 * Math.Sin(2 * a + 1.3) + 0.07 * Math.Sin(5 * a)); }
        // detras de las letras las nubes bajan hacia el azul del cielo (multiplicar por un gris parejo las volvia cafes)
        private static uint Oscurecido(int osc)
        {
            if (osc >= 255) return 0x00FFFFFFu;
            int k = 255 - osc, r = Math.Max(0, 255 - k * 118 / 100), g = 255 - k * 102 / 100, b = 255 - k * 62 / 100;
            return ((uint)r << 16) | ((uint)Math.Max(0, g) << 8) | (uint)b;
        }
        private static void P9(float x, float y, float u, float v, uint c) { bv9[nv9].X = x; bv9[nv9].Y = y; bv9[nv9].Z = 0f; bv9[nv9].Rhw = 1f; bv9[nv9].Color = c; bv9[nv9].U = u; bv9[nv9].V = v; nv9++; }
        // UNA PIEZA en (x0, y0, w, h): alfa en sus puntos = a x (lo del horizonte) x (lo del circulo: modo 2, la orilla encendida; 3, el
        // rayo, por columnas alrededor de cx); detras de la letra se oscurece hasta el tope de la pieza
        private static void Pieza(int p, float x0, float y0, float w, float h, float a, int modo, float cx, float cy, float radio)
        {
            if (a <= 0.01f || x0 >= anchoP || x0 + w <= 0f) return;
            int q = RocolaOsNubesAtlas.Base(p), gx = RocolaOsNubesAtlas.Gx(p), gy = RocolaOsNubesAtlas.Gy(p);
            ulong m = RocolaOsNubesAtlas.Ocupadas[q];
            float tope = RocolaOsNubesAtlas.Tope[p];
            bool franja = q < RocolaOsNubesAtlas.Cumulo;
            for (int j = 0; j <= gy; j++)
            {
                float y = y0 + h * j / gy;
                float fondo = q < RocolaOsNubesAtlas.Cumulo ? 1f : RocolaOsCieloAstros.Paso((hzP * 0.93f - y) / (hzP * 0.2f), 0.0, 1.0);
                for (int i = 0; i <= gx; i++)
                {
                    float x = x0 + w * i / gx;
                    float al = a * fondo;
                    if (modo != 0)
                    {
                        float dx = x - cx, dy = modo == 3 ? 0f : y - cy, d = (float)Math.Sqrt(dx * dx + dy * dy) / radio;
                        float t = d >= 1f ? 0f : 1f - d; al *= t * t;
                    }
                    int osc = 255;
                    if (tope < 1f)
                    {
                        osc = (int)(255f * (1f - OscuroEn(x, y, w / gx, h / gy) * (1f - tope)) + 0.5f);
                    }
                    if (franja && j >= gy - 1) al *= j == gy ? 0f : 0.55f;   // la orilla de abajo se desvanece: sin raya recta
                    int ia = (int)(al * 255f + 0.5f); if (ia > 255) ia = 255;
                    col9[j * (gx + 1) + i] = ((uint)ia << 24) | Oscurecido(osc);
                }
            }
            for (int j = 0; j < gy; j++)
                for (int i = 0; i < gx; i++)
                {
                    if ((m & (1UL << (j * gx + i))) == 0) continue;
                    float xa = x0 + w * i / gx, xb = x0 + w * (i + 1) / gx;
                    if (xb <= 0f || xa >= anchoP) continue;
                    int o = j * (gx + 1) + i;
                    uint c00 = col9[o], c10 = col9[o + 1], c01 = col9[o + gx + 1], c11 = col9[o + gx + 2];
                    if (((c00 | c10 | c01 | c11) >> 24) == 0 || nv9 + 6 > bv9.Length) continue;
                    float ya = y0 + h * j / gy, yb = y0 + h * (j + 1) / gy, ya2 = ya, yb2 = yb;
                    if (franja)
                    {   // ondulada: cada columna de la mitad de abajo sube o baja (la misma en las dos orillas de la pieza: no se ve la union)
                        float o1 = Onda(i, gx) * h, o2 = Onda(i + 1, gx) * h, kj = j >= gy - 2 ? (j - (gy - 3)) / 3f : 0f, kk = j + 1 >= gy - 2 ? (j + 1 - (gy - 3)) / 3f : 0f;
                        ya += o1 * kj; ya2 += o2 * kj; yb += o1 * kk; yb2 += o2 * kk;
                    }
                    float ua = RocolaOsNubesAtlas.U(p, (float)i / gx), ub = RocolaOsNubesAtlas.U(p, (float)(i + 1) / gx), va = RocolaOsNubesAtlas.V(p, (float)j / gy), vb = RocolaOsNubesAtlas.V(p, (float)(j + 1) / gy);
                    P9(xa, ya, ua, va, c00); P9(xb, ya2, ub, va, c10); P9(xb, yb2, ub, vb, c11);
                    P9(xa, ya, ua, va, c00); P9(xb, yb2, ub, vb, c11); P9(xa, yb, ua, vb, c01);
                }
        }
        // LO QUE VA DELANTE DE LA LUNA: solo el cuadrito de la pieza que la rodea (con su misma imagen), en 8 x 8 para que se desvanezca en circulo
        private const int Lado = 8;
        private static void Recorte(int p, float x0, float y0, float w, float h, float a, float cx, float cy, float radio)
        {
            float xa = Math.Max(x0, cx - radio), xb = Math.Min(x0 + w, cx + radio), ya = Math.Max(y0, cy - radio), yb = Math.Min(y0 + h, cy + radio);
            if (a <= 0.01f || xa >= xb || ya >= yb) return;
            float tope = RocolaOsNubesAtlas.Tope[p];
            bool manto = RocolaOsNubesAtlas.Base(p) < RocolaOsNubesAtlas.Cumulo;
            for (int j = 0; j <= Lado; j++)
            {
                float y = ya + (yb - ya) * j / Lado;
                float fondo = manto ? 1f : RocolaOsCieloAstros.Paso((hzP * 0.93f - y) / (hzP * 0.2f), 0.0, 1.0);
                for (int i = 0; i <= Lado; i++)
                {
                    float x = xa + (xb - xa) * i / Lado, dx = x - cx, dy = y - cy;
                    float al = a * fondo * (1f - RocolaOsCieloAstros.Paso(Math.Sqrt(dx * dx + dy * dy) / radio, 0.55, 1.0));
                    int osc = 255;
                    if (tope < 1f) osc = (int)(255f * (1f - OscuroEn(x, y, (xb - xa) / Lado, (yb - ya) / Lado) * (1f - tope)) + 0.5f);
                    int ia = (int)(al * 255f + 0.5f); if (ia > 255) ia = 255;
                    col9[j * (Lado + 1) + i] = ((uint)ia << 24) | Oscurecido(osc);
                }
            }
            for (int j = 0; j < Lado; j++)
                for (int i = 0; i < Lado; i++)
                {
                    int o = j * (Lado + 1) + i;
                    uint c00 = col9[o], c10 = col9[o + 1], c01 = col9[o + Lado + 1], c11 = col9[o + Lado + 2];
                    if (((c00 | c10 | c01 | c11) >> 24) == 0 || nv9 + 6 > bv9.Length) continue;
                    float x1 = xa + (xb - xa) * i / Lado, x2 = xa + (xb - xa) * (i + 1) / Lado, y1 = ya + (yb - ya) * j / Lado, y2 = ya + (yb - ya) * (j + 1) / Lado;
                    float u1 = RocolaOsNubesAtlas.U(p, (x1 - x0) / w), u2 = RocolaOsNubesAtlas.U(p, (x2 - x0) / w), v1 = RocolaOsNubesAtlas.V(p, (y1 - y0) / h), v2 = RocolaOsNubesAtlas.V(p, (y2 - y0) / h);
                    P9(x1, y1, u1, v1, c00); P9(x2, y1, u2, v1, c10); P9(x2, y2, u2, v2, c11);
                    P9(x1, y1, u1, v1, c00); P9(x2, y2, u2, v2, c11); P9(x1, y2, u1, v2, c01);
                }
        }
        private static void Franja(int j, int p, float a, int modo, float cx, float cy, float radio)
        {
            for (float x = mantoX[j]; x < anchoP; x += mantoW[j]) Pieza(p, x, mantoY[j] - 0.5f * mantoH[j], mantoW[j], mantoH[j], a, modo, cx, cy, radio);
        }
        private static void Cumulo9(int k, int p, float a, int modo, float cx, float cy, float radio) { Pieza(p, Cx[k] - 0.5f * vw[k], Cy[k] - 0.5f * vh[k], vw[k], vh[k], a, modo, cx, cy, radio); }
        private static bool Toca(int k, float x, float y, float r) { return Al[k] > 0.01f && Math.Abs(x - Cx[k]) < 0.5f * vw[k] + r && Math.Abs(y - Cy[k]) < 0.5f * vh[k] + r; }

        // LA MALLA de la capa de atras (luna = false) o de lo que pasa delante de la luna o del sol. Devuelve los triangulos.
        internal static int ArmaVolumen(bool delante, float ax, float ay, float aR, float fuerza)
        {
            nv9 = 0;
            if (!delante)
            {
                if (cirroA > 0f)
                {   // uno; el segundo solo cuando hay muchas nubes altas
                    float w = 0.45f * anchoP, h = w * 160f / 512f * 0.7f, span = anchoP + w;
                    for (int i = 0; i < (cirroA > 0.45f ? 2 : 1); i++)
                    {
                        float x = (float)Vuelta(faseCirro + i * 0.55 + 0.12) * span;
                        Pieza(RocolaOsNubesAtlas.Cirro, x - w, (i == 0 ? 0.04f : 0.22f) * hzP, w, h, cirroA * (i == 0 ? 1f : 0.7f), 0, 0, 0, 1);
                    }
                }
                Franja(2, mantoP[2], mantoA[2], 0, 0, 0, 1);
                for (int k = 2; k < Cumulos; k += 3) Cumulo9(k, vp[k], Al[k], 0, 0, 0, 1);   // los lejanos
                Franja(1, mantoP[1], mantoA[1], 0, 0, 0, 1);
                for (int k = 0; k < Cumulos; k++) if (k % 3 != 2) Cumulo9(k, vp[k], Al[k], 0, 0, 0, 1);
                Franja(0, mantoP[0], mantoA[0], 0, 0, 0, 1);
            }
            else
            {
                // la nube tapa la luna de verdad: otra vez, solo el cuadrito que la rodea (la capa ConLaLuna va encima de la luna)
                float r = aR * 2f;
                for (int k = 0; k < Cumulos; k++)
                    if (Toca(k, ax, ay, aR)) Recorte(vp[k], Cx[k] - 0.5f * vw[k], Cy[k] - 0.5f * vh[k], vw[k], vh[k], Al[k] * 1.12f, ax, ay, r);
                for (int j = 1; j >= 0; j--)
                {
                    if (mantoA[j] <= 0.01f) continue;
                    for (float x = mantoX[j]; x < anchoP; x += mantoW[j]) Recorte(mantoP[j], x, mantoY[j] - 0.5f * mantoH[j], mantoW[j], mantoH[j], mantoA[j] * 1.12f, ax, ay, r);
                }
            }
            // LA ORILLA ENCENDIDA (en la capa que este detras del astro). De noche, como en la maqueta: toda la nube se enciende segun lo lejos que este
            // de la luna (0,95 x e^-(d/330)^2, con un minimo en todas); al atardecer 0,34 en todas; de dia solo las que pasan junto al sol
            fuerza *= 1f - mantoTapa;   // con el cielo cerrado no hay orilla que encender
            if (fuerza > 0.02f || (!delante && tardeK > 0.02f))
            {
                float r = aR * 5f, esc = 330f * altoP / 1024f;
                for (int k = 0; k < Cumulos; k++)
                {
                    if (Al[k] <= 0.01f) continue;
                    float tapa = 1f - 0.8f * OscuroEn(Cx[k], Cy[k], 0f, 0f);
                    int orilla = vp[k] - RocolaOsNubesAtlas.Cumulo + RocolaOsNubesAtlas.OrillaCumulo;
                    if (delante)
                    {
                        float dx = 0.8f * (Cx[k] - ax) / esc, dy = (Cy[k] - ay) / esc;
                        float a = fuerza * Al[k] * tapa * Math.Max(0.14f, (float)Math.Exp(-(dx * dx + dy * dy)));
                        if (a > 0.03f) Cumulo9(k, orilla, a, 0, 0, 0, 1);
                    }
                    else if (tardeK > 0.02f) Cumulo9(k, orilla, (0.34f + (Toca(k, ax, ay, aR * 2f) ? 0.3f : 0f)) * tardeK * (1f - mantoTapa) * Al[k] * tapa, 0, 0, 0, 1);
                    else if (Toca(k, ax, ay, aR * 2f)) Cumulo9(k, orilla, fuerza * Al[k] * (1f - 0.8f * RocolaOsClimaLuces.Proteccion(ax, ay)), 2, ax, ay, r);
                }
            }
            return nv9 / 3;
        }
        internal static Tarjeta.Vtx[] MallaVolumen { get { return bv9; } }

        private static float tardeK;   // cuanto es la hora del atardecer o el amanecer (la orilla de todas las nubes)
        private static void PintaVolumen(GpuStarfield st, RocolaOsCieloEscena e, RocolaOsCieloFoto f, int capa)
        {
            if (!RocolaOsNubesAtlas.Lista) { if (capa == RocolaOsCieloCapa.TrasNieblas) RocolaOsCieloNubesRelampago.Pinta(st, e, f); return; }
            float ax = 0, ay = 0, aR = 1, fuerza = 0;
            int tris;
            tardeK = RocolaOsCieloAstros.Paso(f.SolAlt, -8, 0) * (1f - RocolaOsCieloAstros.Paso(f.SolAlt, 3, 24));
            if (capa == RocolaOsCieloCapa.TrasNieblas)
            {
                if (RocolaOsCieloClimaVista.Sol >= 0.05f && f.DN2 && !RocolaOsCieloAstros.ConPortadas(e))
                {
                    RocolaOsCieloAstros.Proyecta(RocolaOsCieloAstros.Este(f.SolAlt, f.SolAz), f.SolAlt, e.Ancho, e.Horizonte, out ax, out ay);
                    if (ay <= e.Horizonte) { aR = Math.Max(10f, e.Alto * RocolaOsCieloSol.RadioDelAlto); fuerza = 0.8f * RocolaOsCieloClimaVista.Sol; }
                }
                tris = ArmaVolumen(false, ax, ay, aR, fuerza);
            }
            else if (capa == RocolaOsCieloCapa.ConLaLuna)
            {
                float luna = Math.Max(RocolaOsCieloClimaVista.Luna, RocolaOsCielo.NocheCuadro * 0.7f);
                if (RocolaOsCieloClimaVista.Luna <= 0.02f && RocolaOsCielo.NocheCuadro < 0.3f) return;
                if (RocolaOsCielo59.TapaAstro <= 0.02f) return;   // (cielo cerrado: la luna no se ve, no hay que taparla ni encender orillas)
                if (!RocolaOsCieloLuna.LunaDeAhora(e, out ax, out ay, out aR)) return;
                fuerza = 0.95f * luna * (0.4f + 0.6f * (float)Math.Max(0.0, Math.Min(1.0, f.LunaLuz)));
                tris = ArmaVolumen(true, ax, ay, aR, fuerza);
            }
            else return;
            if (tris > 0) st.DrawTexturedBatch((IntPtr)RocolaOsNubesAtlas.Textura, bv9, tris);
            if (capa != RocolaOsCieloCapa.TrasNieblas) return;
            RocolaOsCieloNubesRelampago.Pinta(st, e, f);
            // EL RELAMPAGO POR DENTRO: la orilla de esa franja (o de ese cumulo) encendida, solo alrededor del rayo
            if (rayoK >= 0 && rayoMs == cuadroMs)
            {
                nv9 = 0;
                float a = Math.Min(1f, rayoA * 2.2f);
                if (rayoK >= MantoBase)
                {   // una sola franja (la de arriba queda casi tapada por los adornos: entonces la de en medio), poco rato y poca area
                    int j = Math.Max(1, rayoK - MantoBase);
                    Franja(j, mantoP[j] + RocolaOsNubesAtlas.OrillaManto, a, 3, Cx[rayoK], 0, 0.19f * e.Ancho);
                }
                else Cumulo9(rayoK, vp[rayoK] - RocolaOsNubesAtlas.Cumulo + RocolaOsNubesAtlas.OrillaCumulo, a, 0, 0, 0, 1);
                if (nv9 > 0) st.DrawTexturedBatch((IntPtr)RocolaOsNubesAtlas.Textura, bv9, nv9 / 3);
                rayoK = -1;
            }
        }

        // LA LUZ DE UNA NUBE NUEVA (un rayo, un fuego): un resplandor suave del tamano de la nube (para DrawMeshAdd con MallaLuz); el rayo ademas la enciende por dentro
        private static int ArmaLuzVolumen(int k, uint rgb, float a, float sesgo)
        {
            if (rgb == 0xBEBEFA && sesgo == 0f) { rayoK = k; rayoA = a; rayoMs = cuadroMs; a *= 0.55f; }
            const int n = 12;
            float rx = Rx[k] * (k >= MantoBase ? 1.1f : 1.5f), ry = Math.Max(Ry[k] * (k >= MantoBase ? 2f : 3f), Rx[k] * (k >= MantoBase ? 0.4f : 0.6f));
            uint c0 = ColorL(rgb, a), c1 = ColorL(rgb, 0f);
            for (int s = 0; s < n; s++)
            {
                double t1 = s * 2 * Math.PI / n, t2 = (s + 1) * 2 * Math.PI / n;
                PL(Cx[k], Cy[k], c0);
                PL(Cx[k] + rx * (float)Math.Cos(t1), Cy[k] + ry * (float)Math.Sin(t1), c1);
                PL(Cx[k] + rx * (float)Math.Cos(t2), Cy[k] + ry * (float)Math.Sin(t2), c1);
            }
            return nvL / 3;
        }
    }

    public partial class Form1
    {
        internal float RocolaOsAtrLista() { return 1f - UiAlfaAtraccion(); }   // cuanto de la lista de lo mas pedido hay en la atraccion
    }

    internal sealed partial class GpuPanel
    {
        internal float RocolaOsLetraAlfaAhora { get { return letraVa ? Math.Min(1f, letraAlfa) : 0f; } }   // cuanta letra hay en el cielo (la del cuadro de antes)
    }
}
