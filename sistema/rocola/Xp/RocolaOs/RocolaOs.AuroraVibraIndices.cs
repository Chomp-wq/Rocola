// LA MALLA G DE LA AURORA CON INDICES (la 55, encargo PG; el hallazgo PANTALLA1 de la revision R2, «CIELO4 solo la G»). AUTOMATICO, sin interruptor:
// NO CAMBIA LO QUE SE VE.
//
// LO DE ANTES: las siete lineas de la aurora que vibra (RocolaOs.AuroraVibra.cs, RocolaOsVibraArma) se armaban como una LISTA de triangulos: cada
// cuadrito de cada banda, 6 vertices de 28 bytes (AurBanda), unos 25 900 vertices (708 KB) a 1280x1024 con la suavidad de fabrica, rehechos con cada
// muestra de la onda (60 por segundo con musica) y mandados a la tarjeta (DrawMeshAdd -> glDrawArrays) en CADA cuadro.
// LO DE AHORA: cada punto de la malla UNA vez (~5 400 puntos: los de una columna son los mismos para el cuadrito de su izquierda y el de su derecha;
// las x son enteros exactos) y los triangulos como INDICES u16 (RocolaOsVibraArmaIdx), en el MISMO ORDEN y con los MISMOS tres vertices, bit a bit
// (--prueba-aurora-idx lo comprueba en cientos de mallas: anchos, pasos, suavidades, calmas, luces de dia). Se dibujan con DrawMeshAddIdx: el mismo
// estado que DrawMeshAdd (sin textura, el color del vertice, sumando luz), lo que Draw hace antes de dibujar aplicado a los PUNTOS (la imagen intermedia,
// EscalaMedia, y la vineta punto por punto, Vinetea: las dos son funciones de cada vertice por separado) y glDrawElements con los puntos por el mismo
// camino que elige la calibracion de XP (verticesModo: de la memoria del programa o del anillo del bufer de vertices).
// glDrawElements de una lista de triangulos es, por la especificacion de OpenGL, lo mismo que glDrawArrays de la lista expandida.
//
// EL CAMINO DE SIEMPRE, POR CONSTRUCCION: si se graba la cinta de la tarjeta (CintaTarjeta.Graba), con la traza o los dibujos saltados (TrazaTarjeta),
// mirando los errores de OpenGL (ROCOLA_ERRORES_GL), contando el area (CuentaArea: el medidor y el diagnostico), con una textura dividida, mientras la
// calibracion de XP no decidio (y el dibujo seria uno de los suyos), con ROCOLA_AURORA_IDX=0 o con mas de 65 535 puntos: la malla se EXPANDE a la lista
// de siempre (una vez por malla) y se llama a DrawMeshAdd. Si algo falla (una excepcion o un error de OpenGL en los primeros dibujos), se vuelve al
// camino de siempre el resto de la sesion y se apunta UNA vez en la bitacora.
// (Pruebas) ROCOLA_AURORA_IDX_ALTERNA=S: cada S segundos se cambia de camino y la bitacora dice el procesador del hilo de la pantalla de cada uno.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Threading;
using Rocola.Pantalla;

namespace Rocola
{
    internal static partial class RocolaOsVibraIndices
    {
        internal static readonly bool Apagado = Environment.GetEnvironmentVariable("ROCOLA_AURORA_IDX") == "0";
        private static readonly double alternaMs = LeeAlterna();
        private static double LeeAlterna()
        {
            double s; string v = Environment.GetEnvironmentVariable("ROCOLA_AURORA_IDX_ALTERNA");
            return !string.IsNullOrEmpty(v) && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out s) && s > 0 ? s * 1000.0 : 0;
        }
        private static volatile bool fallo;
        internal static bool NoVale { get { return Apagado || fallo; } }
        // si la malla que se arma ahora va con indices
        internal static bool Usa
        {
            get
            {
                if (NoVale) return false;
                if (alternaMs > 0) return ((long)(PantallaRocola.AhoraMs / alternaMs) & 1) == 0;
                return true;
            }
        }
        // algo fallo: el resto de la sesion, el camino de siempre (y una sola linea en la bitacora)
        internal static void Falla(string que)
        {
            if (fallo) return;
            fallo = true;
            try { RocolaOs.Apunta(RocolaOsAuroraVibra.Funcion, "la malla con indices fallo (" + que + "): el resto de la sesion se dibuja como antes"); } catch { }
        }
        internal static long Dibujados, Expandidos;   // (vivo.txt) cuadros dibujados por indices y por la lista de siempre
        internal static int UltimosPuntos, UltimosIndices;
        internal static string Vivo()
        {
            return "camino=" + (NoVale ? "lista" : "indices") + " puntos=" + UltimosPuntos.ToString(CultureInfo.InvariantCulture)
                + " con_indices=" + Dibujados.ToString(CultureInfo.InvariantCulture) + " con_lista=" + Expandidos.ToString(CultureInfo.InvariantCulture)
                + " bytes_cuadro=" + (UltimosPuntos > 0 ? UltimosPuntos * Tarjeta.VtxSize + UltimosIndices * 2 : UltimosIndices * Tarjeta.VtxSize).ToString(CultureInfo.InvariantCulture);
        }

        // ---- (pruebas) ROCOLA_AURORA_IDX_ALTERNA: el procesador del hilo de la pantalla con cada camino, en la misma corrida ----
        [DllImport("libc", EntryPoint = "clock_gettime")] private static extern unsafe int ClockGetTime(int reloj, long* ts);
        private static unsafe long CpuNs() { long* ts = stackalloc long[2]; return ClockGetTime(3, ts) == 0 ? ts[0] * 1000000000L + ts[1] : 0; }   // CLOCK_THREAD_CPUTIME_ID
        private static long alternaVentana = -1, alternaCpu0, alternaCuadros; private static bool alternaConIdx;
        // una vez por cuadro, en el hilo de la pantalla (RocolaOsVibraPinta)
        internal static void Cuadro()
        {
            if (alternaMs <= 0) return;
            long v = (long)(PantallaRocola.AhoraMs / alternaMs);
            if (v != alternaVentana)
            {
                long cpu = CpuNs();
                if (alternaVentana >= 0 && alternaCuadros > 0)
                    RocolaOs.Apunta(RocolaOsAuroraVibra.Funcion, "(alterna) camino=" + (alternaConIdx ? "indices" : "lista") + " cuadros=" + alternaCuadros
                        + " cpu_pantalla_ms=" + ((cpu - alternaCpu0) / 1e6).ToString("0.0", CultureInfo.InvariantCulture)
                        + " ms_por_cuadro=" + ((cpu - alternaCpu0) / 1e6 / alternaCuadros).ToString("0.000", CultureInfo.InvariantCulture));
                alternaVentana = v; alternaCpu0 = cpu; alternaCuadros = 0; alternaConIdx = Usa;
            }
            alternaCuadros++;
        }

        [ModuleInitializer]
#pragma warning disable CA2255
        internal static void Registra()
#pragma warning restore CA2255
        {
            RocolaOsOrdenes.Si("--prueba-aurora-idx", GpuPanel.RocolaOsVibraIdxPrueba);
        }
    }

    internal sealed unsafe partial class DispositivoTarjeta
    {
        private int idxComprobados;
        // LA MALLA PLANA SUMANDO LUZ, CON INDICES (DrawMeshAdd con los puntos una vez y los triangulos como indices u16). True: dibujada (o no habia que
        // dibujar nada, como DrawMeshAdd con el dispositivo perdido). False: el que llama expande la lista y llama a DrawMeshAdd (el camino de siempre).
        // SI EL CAMINO DE LOS INDICES VALE AHORA para una malla de nPuntos puntos y tris triangulos (sin tocar nada). Lo pregunta RocolaOsVibraPinta al
        // ARMAR la malla: si no vale, la arma como lista (RocolaOsVibraArma, la de siempre) y no hay que expandir nada en cada cuadro (el medidor y el
        // diagnostico de Ctrl+F3, con CuentaArea, miden el mismo trabajo que antes). Lo que no se sabe que da lo mismo: no.
        internal bool RocolaOsIdxAcepta(int nPuntos, int tris)
        {
            if (RocolaOsVibraIndices.NoVale || CintaTarjeta.Graba || TrazaTarjeta.Activa || erroresGl) return false;
            if (nPuntos <= 0 || nPuntos > 65535 || tris < JuntaMaxTris) return false;
            if (dev == IntPtr.Zero || lost || CuentaArea) return false;
            // (la calibracion de XP aun sin decidir: sus dibujos de prueba, y el primero que la empieza, van como siempre)
            if (!verticesSinSoporte && tris * 3 <= 196608 && verticesModo == 0 && (verticesPruebaTris == 0 || verticesPruebaTris == tris)) return false;
            return true;
        }
        // (la 60, pan) LOS INDICES, UNA VEZ EN LA TARJETA. 'fijos': quien llama no vuelve a escribir en ese arreglo (con otra malla, otro arreglo): sus indices van
        // a un bufer de la tarjeta la primera vez y los cuadros siguientes no se mandan (eran 67 KB por cuadro entre las dos mallas, y Mesa los recorria enteros
        // para saber que puntos mandar). Uno por mezcla (las lineas suman luz, el relleno va encima). Sin bufer, como antes.
        private readonly ushort[][] idxFijosDe = new ushort[2][]; private readonly int[] idxFijosN = new int[2]; private readonly uint[] idxFijosBufer = new uint[2];
        private uint IdxFijos(ushort[] idx, int n, int mezcla)
        {
            int k = mezcla == 2 ? 0 : 1;
            if (ReferenceEquals(idxFijosDe[k], idx) && idxFijosN[k] == n) return idxFijosBufer[k];
            uint b = idxFijosBufer[k];
            if (b == 0) { GL.GenBuffers(1, &b); idxFijosBufer[k] = b; if (b == 0) return 0; }
            GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, b);
            while (GlMas.GetError() != 0) { }
            fixed (ushort* p = idx) GL.BufferData(GlMas.ELEMENT_ARRAY_BUFFER, (IntPtr)(n * 2), p, GlMas.STATIC_DRAW);
            GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, 0);
            if (GlMas.GetError() != 0) { idxFijosDe[k] = null; return 0; }   // (sin memoria en la tarjeta: este cuadro, con los indices de aqui)
            idxFijosDe[k] = idx; idxFijosN[k] = n;
            return b;
        }
        // con el dispositivo (SueltaFondo): si no, cada dispositivo nuevo dejaba estos dos buferes en la tarjeta
        private void IdxFijosSuelta()
        {
            CortosSuelta();   // (la 68: la x y el programa de los puntos cortos)
            for (int k = 0; k < 2; k++) { uint b = idxFijosBufer[k]; if (b != 0) GlMas.DeleteBuffers(1, &b); idxFijosBufer[k] = 0; idxFijosDe[k] = null; }
        }
        internal bool RocolaOsDrawMeshAddIdx(Tarjeta.Vtx[] puntos, int nPuntos, ushort[] idx, int tris, int mezcla = 2, bool fijos = false)
        {
            // lo que no se sabe que da lo mismo (antes de tocar ningun estado)
            if (puntos == null || idx == null || (long)tris * 3 > idx.Length || !inScene || !RocolaOsIdxAcepta(nPuntos, tris)) return false;
            int trisP = (nPuntos + 2) / 3;   // (EscalaMedia y Vinetea trabajan de tres en tres: los puntos llevan dos de holgura)
            if ((long)trisP * 3 > puntos.Length) return false;
            // el camino de los vertices: el mismo que tomaria DrawFisico con la lista (Triangulos de la memoria del programa o el anillo del bufer)
            bool cliente = verticesSinSoporte || tris * 3 > 196608 || verticesModo != 2;
            // el estado de DrawMeshAdd, en su orden
            Tex(IntPtr.Zero); TssDiffuse(); Blend(mezcla);   // (2: sumando luz, como DrawMeshAdd; 3: encima, como DrawMesh)
            if (lost) return true;   // (DrawMeshAdd no dibujaria nada)
            if (TexturasDivididasGpu.Busca(texturaLogica) != null) return false;
            // lo que Draw hace antes de dibujar, a los puntos (funciones de cada vertice por separado)
            Tarjeta.Vtx[] p = puntos;
            if (enMedia) { p = EscalaMedia(puntos, trisP); if (p == null) return false; }
            else if (VinetaPuntos) { p = Vinetea(puntos, trisP); if (p == null) return false; }
            Pedidos++;
            Junta();   // (DrawFisico: lo grande va despues de lo que quedara pendiente)
            bool comprueba = idxComprobados < 3;
            try
            {
                if (comprueba) while (GlMas.GetError() != 0) { }
                uint enTarjeta = fijos ? IdxFijos(idx, tris * 3, mezcla) : 0;
                fixed (Tarjeta.Vtx* pp = p)
                fixed (ushort* pi = idx)
                {
                    if (!cliente && !IdxDeBufer(pp, nPuntos, pi, tris, enTarjeta)) cliente = true;   // (sin bufer: como DibujaVertices, a la memoria del programa)
                    if (cliente) sombreadores.TriangulosIndices((IntPtr)pp, pi, tris * 3, destAncho, destAlto, enTarjeta);
                }
                if (comprueba)
                {
                    idxComprobados++;
                    uint e = GlMas.GetError();
                    if (e != 0) { Pedidos--; RocolaOsVibraIndices.Falla("OpenGL dio el error 0x" + e.ToString("x") + (cliente ? "" : " con el bufer")); return false; }
                }
                Envios++;
                return true;
            }
            catch (Exception ex)
            {
                try { GL.BindBuffer(GL.ARRAY_BUFFER, 0); } catch { }
                Pedidos--;
                RocolaOsVibraIndices.Falla(ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }
        // DibujaVertices con los puntos: el mismo anillo (DYNAMIC, DISCARD al volver al principio, NOOVERWRITE despues). False: no hay bufer.
        private bool IdxDeBufer(Tarjeta.Vtx* pp, int n, ushort* pi, int tris, uint enTarjeta)
        {
            if (verticesGpu == IntPtr.Zero || n > verticesCap)
            {
                LiberaVertices();
                verticesCap = Math.Max(49152, n);
                verticesGpu = CreaBuferVertices(verticesCap * Tarjeta.VtxSize);
                if (verticesGpu == IntPtr.Zero) { LiberaVertices(); verticesSinSoporte = true; return false; }
            }
            if (verticesPos + n > verticesCap) verticesPos = 0;
            SubeVertices((uint)verticesGpu, verticesPos * Tarjeta.VtxSize, n * Tarjeta.VtxSize, (IntPtr)pp, verticesPos == 0);
            GL.BindBuffer(GL.ARRAY_BUFFER, (uint)verticesGpu);
            try { sombreadores.TriangulosIndicesDeBufer(verticesPos, pi, tris * 3, destAncho, destAlto, enTarjeta); }
            finally { GL.BindBuffer(GL.ARRAY_BUFFER, 0); }
            verticesPos += n;
            return true;
        }
        // (pruebas, --prueba-aurora-idx) el camino de los vertices que decidiria la calibracion, y los contadores
        internal void RocolaOsIdxPruebaModo(int modo, int pruebaTris) { verticesModo = modo; verticesPruebaTris = pruebaTris; }
        internal string RocolaOsIdxCuenta() { return Pedidos + "/" + Envios + "/" + Cambios; }
    }

    internal sealed partial class GpuStarfield
    {
        // (RocolaOsVibraPinta) True: hecho (sin dispositivo no hay nada que dibujar, como DrawMeshAdd). False: el que llama dibuja la lista de siempre.
        internal bool RocolaOsDrawMeshAddIdx(Tarjeta.Vtx[] puntos, int nPuntos, ushort[] idx, int tris) { return !Ok || gpu.RocolaOsDrawMeshAddIdx(puntos, nPuntos, idx, tris, 2, true); }
        internal bool RocolaOsDrawMeshIdx(Tarjeta.Vtx[] puntos, int nPuntos, ushort[] idx, int tris) { return !Ok || gpu.RocolaOsDrawMeshAddIdx(puntos, nPuntos, idx, tris, 3, true); }
        internal bool RocolaOsIdxAcepta(int nPuntos, int tris) { return Ok && gpu.RocolaOsIdxAcepta(nPuntos, tris); }
    }

    internal sealed partial class GpuPanel
    {
        // cuantos puntos tiene la malla con 'segs' tramos: las lineas de arriba y de abajo 6 filas por columna, las de en medio 5
        internal static int RocolaOsVibraPuntos(int segs) { return (segs + 1) * (5 * RocolaOsAuroraVibra.Lineas + 2); }
        // y cuantos triangulos: por tramo, 5 bandas de 2 en la de arriba y la de abajo y 4 en las de en medio
        internal static int RocolaOsVibraTris(int segs) { return segs * (2 * 10 + (RocolaOsAuroraVibra.Lineas - 2) * 8); }

        // RocolaOsVibraArma CON INDICES: la MISMA cuenta (si se cambia una, cambiar la otra: --prueba-aurora-idx lo comprueba bit a bit), pero cada punto de
        // cada columna se escribe UNA vez (por linea, columna a columna, de arriba abajo) y los triangulos van por indices en el MISMO orden y con los mismos
        // vertices que AurBanda (por banda: izquierda arriba, derecha arriba, izquierda abajo, derecha arriba, derecha abajo, izquierda abajo). El punto de la
        // columna j es el de la derecha del tramo j y el de la izquierda del tramo j+1: su x (-8 + j*paso con paso entero) es un entero exacto en float, igual
        // por los dos lados, y su altura y sus colores salen de la misma columna. Devuelve cuantos puntos; nIdx, cuantos indices (= los vertices de antes).
        //
        // (la 60, pan) CON MENOS TRABAJO Y LOS MISMOS PUNTOS, BIT POR BIT: los senos de dos en dos (RocolaOsCuentas), las lineas de cuatro en cuatro columnas,
        // y en cada muestra solo se escribe lo que cambia (la altura y el color de cada punto): el ancho, la z, la w, la textura y los indices solo dependen
        // de cuantos tramos hay y se escriben cuando eso cambia. 'v' e 'idx' son de quien llama: no se tocan fuera de aqui (se recuerdan por su referencia).
        [ThreadStatic] private static Tarjeta.Vtx[] vHechoV; [ThreadStatic] private static ushort[] vHechoI; [ThreadStatic] private static int vHechoSegs, vHechoPaso, vHechoISegs;
        [ThreadStatic] private static double[] vS; [ThreadStatic] private static float[] vF; [ThreadStatic] private static uint[] vU; [ThreadStatic] private static int vLargo;
        internal static unsafe int RocolaOsVibraArmaIdx(Tarjeta.Vtx[] v, ushort[] idx, out int nIdx, float[] hs, uint[] cPie, uint[] cPunta, float[] bRaya, float[] bFilo, float ancho, float ejeY,
            float[] e, double t, float calma, int paso, float luz = 1f, float alto = 400f, float dim = 1f, float luzArriba = -1f, RocolaOsPuntoCorto[] corto = null)
        {
            float[] amp = vAmp ?? (vAmp = new float[8]), fase = vFase ?? (vFase = new float[8]), k2 = vK2 ?? (vK2 = new float[8]);
            double dos = 2.0 * Math.PI;
            for (int b = 0; b < 8; b++)
            {
                amp[b] = RocolaOsAuroraVibra.Amp[b] * e[b] * (0.35f + 0.65f * calma);
                double ph = t * (0.35 + 0.62 * b) * ((b & 1) == 1 ? 1 : -1) * dos / (RocolaOsAuroraVibra.Onda[b] / 60.0) * 0.35;
                fase[b] = (float)(ph - dos * Math.Floor(ph / dos));
                k2[b] = (float)(dos / RocolaOsAuroraVibra.Onda[b]);
            }
            int segs = (int)Math.Ceiling((ancho + 16f) / paso), puntos = segs + 1, m = RocolaOsCuentas.De4(puntos), np = RocolaOsVibraPuntos(segs);
            nIdx = 3 * RocolaOsVibraTris(segs);
            if (v.Length < np || idx.Length < nIdx || np > 65536 || corto != null && corto.Length < np) throw new ArgumentException("la malla de la aurora no cabe");
            if (vSdl == null)
            {
                vSdl = new double[8 * RocolaOsAuroraVibra.Lineas]; vCdl = new double[8 * RocolaOsAuroraVibra.Lineas];
                for (int li = 0; li < RocolaOsAuroraVibra.Lineas; li++)
                    for (int b = 0; b < 8; b++) { double d = (double)(li * 0.45f + b * 1.9f); vSdl[li * 8 + b] = Math.Sin(d); vCdl[li * 8 + b] = Math.Cos(d); }
            }
            if (vS == null || vLargo != m) { vS = new double[16 * m]; vF = new float[11 * m]; vU = new uint[5 * m]; vLargo = m; }
            if (!ReferenceEquals(vHechoI, idx) || vHechoISegs != segs) { RocolaOsVibraIdxFijos(idx, segs); vHechoI = idx; vHechoISegs = segs; }
            fixed (RocolaOsPuntoCorto* cor = corto) fixed (Tarjeta.Vtx* pv = v) fixed (double* pd = vS, sdl0 = vSdl, cdl0 = vCdl) fixed (float* pf = vF) fixed (uint* pu = vU)
            {
                if (!ReferenceEquals(vHechoV, v) || vHechoSegs != segs || vHechoPaso != paso)
                {
                    int k = 0;
                    for (int li = RocolaOsAuroraVibra.Lineas - 1; li >= 0; li--)
                    {
                        int filas = li == 0 || li == RocolaOsAuroraVibra.Lineas - 1 ? 6 : 5;
                        for (int j = 0; j <= segs; j++) { float xc = -8f + j * paso; for (int f = 0; f < filas; f++) AurV3(ref pv[k++], xc, 0f, 0u); }
                    }
                    vHechoV = v; vHechoSegs = segs; vHechoPaso = paso; RocolaOsVibraVersionX++;
                }
                // lo que no depende de la linea, una vez por columna
                double* sinT = pd, cosT = pd + 8 * m;
                float* span0 = pf, k0 = pf + m, y = pf + 2 * m, w = pf + 3 * m, xf = pf + 4 * m, r0 = pf + 5 * m, g0 = pf + 6 * m, b0 = pf + 7 * m, dr = pf + 8 * m, dg = pf + 9 * m, db = pf + 10 * m;
                uint* c0 = pu, c1 = pu + m, c2 = pu + 2 * m, pie = pu + 3 * m, punta = pu + 4 * m;
                for (int j = 0; j <= segs; j++)
                {
                    float x = -8f + j * paso;
                    float p = x / ancho * AurCols; if (p < 0f) p = 0f; else if (p > AurCols) p = AurCols;
                    int i = (int)p; float u = p - i; if (i >= AurCols) { i = AurCols; u = 0f; }
                    float sp = AurCurvaH(hs, i, u) - AurLineaAlza; if (sp < 0f) sp = 0f; span0[j] = sp;
                    int c = (int)(p + 0.5f); if (c > AurCols) c = AurCols;
                    float lv = (hs[c] / alto - 0.2f) / 0.8f; if (lv < 0f) lv = 0f; else if (lv > 1f) lv = 1f;
                    k0[j] = (0.9f + 0.3f * lv) * (0.8f + 0.2f * dim);
                    xf[j] = x; pie[j] = cPie[c]; punta[j] = cPunta[c];
                }
                for (int j = puntos; j < m; j++) { span0[j] = span0[segs]; k0[j] = k0[segs]; xf[j] = xf[segs]; pie[j] = pie[segs]; punta[j] = punta[segs]; }
                for (int j = 0; j < m; j += 4)
                {
                    Vector128<float> r, g, bl, r1, g1, bl1;
                    RocolaOsCuentas.Canales(Vector128.Load(pie + j), out r, out g, out bl); RocolaOsCuentas.Canales(Vector128.Load(punta + j), out r1, out g1, out bl1);
                    r.Store(r0 + j); g.Store(g0 + j); bl.Store(b0 + j); (r1 - r).Store(dr + j); (g1 - g).Store(dg + j); (bl1 - bl).Store(db + j);
                }
                VibraSenos(xf, m, segs, paso, k2, fase, sinT, cosT);   // (la 67: con tabla)
                float nucleoBlanco = RocolaOsCieloFiestas.NucleoBlanco(), calmaL = calma >= 1f ? 1f : calma;
                Vector128<float> uno = Vector128<float>.One, v255 = Vector128.Create(255f);
                Vector128<double> margen = Vector128.Create(RocolaOsCuentas.Margen);
                Tarjeta.Vtx* o = pv; RocolaOsPuntoCorto* q = cor;
                for (int li = RocolaOsAuroraVibra.Lineas - 1; li >= 0; li--)
                {
                    float f = RocolaOsAuroraVibra.Fraccion[li]; bool arriba = li == RocolaOsAuroraVibra.Lineas - 1, abajo = li == 0;
                    float amL = arriba ? 0.55f : (0.75f - 0.2f * f); if (abajo) amL = 1f;
                    float ond = (abajo ? 1f : 0.8f) * (1f - li * 0.06f);
                    float al = arriba ? 1f : (abajo ? 0.95f : 0.55f + 0.25f * f);
                    float coreA0 = arriba ? 0.88f : (abajo ? 0.9f : 0.62f), haloA0 = coreA0 * 0.45f;
                    float blanco = arriba ? 0.45f : (abajo ? 0.5f : 0.28f);
                    float hw = arriba ? 13f : (abajo ? 11f : 4.5f), mh = arriba ? 5f : (abajo ? 4f : 1.8f), cw = arriba ? 1.6f : (abajo ? 1.4f : 0f);
                    float luzL = luzArriba < 0f ? luz : luz + (luzArriba - luz) * f;
                    // la onda de esta linea: la suma de las ocho bandas, en su orden
                    double* sd = sdl0 + li * 8, cd = cdl0 + li * 8;
                    for (int j = 0; j < m; j += 4)
                    {
                        Vector128<float> sw = Vector128<float>.Zero, malo = Vector128<float>.Zero;
                        for (int b = 0; b < 8; b++)
                        {
                            Vector128<double> vc = Vector128.Create(cd[b]), vs = Vector128.Create(sd[b]);
                            double* sb = sinT + b * m + j, cb = cosT + b * m + j;
                            Vector128<double> d0 = Vector128.Load(sb) * vc + Vector128.Load(cb) * vs, d1 = Vector128.Load(sb + 2) * vc + Vector128.Load(cb + 2) * vs;
                            Vector128<float> fa = Vector128.Narrow(d0 - margen, d1 - margen), fb = Vector128.Narrow(d0 + margen, d1 + margen);
                            malo |= fa ^ fb;
                            sw += Vector128.Create(amp[b]) * fa;
                        }
                        sw.Store(w + j);
                        if (malo.AsInt32() != Vector128<int>.Zero) RocolaOsVibraOndaExacta(w, j, Math.Min(j + 3, segs), li, amp, fase, k2, paso);   // (la 67: solo esas cuatro columnas)
                    }
                    float bn = blanco * nucleoBlanco; if (bn > 1f) bn = 1f;
                    Vector128<float> vF0 = Vector128.Create(f), eje1 = Vector128.Create(ejeY - 1f), eje3 = Vector128.Create(ejeY - 3f), vAm = Vector128.Create(amL), vOnd = Vector128.Create(ond), vBn = Vector128.Create(bn);
                    Vector128<float> vAl = Vector128.Create(al), vCal = Vector128.Create(calmaL), vLuz = Vector128.Create(luzL), vHalo = Vector128.Create(haloA0), vCore = Vector128.Create(coreA0);
                    for (int j = 0; j < m; j += 4)
                    {
                        Vector128<float> yy = eje1 - Vector128.Load(span0 + j) * vF0 + Vector128.Load(w + j) * vAm * vOnd;
                        if (!abajo) yy = Vector128.ConditionalSelect(Vector128.GreaterThan(yy, eje3), eje3, yy);
                        yy.Store(y + j);
                        // AurLerpRgb y AurNeon
                        Vector128<float> r = Vector128.Truncate(Vector128.Load(r0 + j) + Vector128.Load(dr + j) * vF0), g = Vector128.Truncate(Vector128.Load(g0 + j) + Vector128.Load(dg + j) * vF0), bl = Vector128.Truncate(Vector128.Load(b0 + j) + Vector128.Load(db + j) * vF0);
                        Vector128<uint> tono = RocolaOsCuentas.Junta(r, g, bl), nucleo = bn <= 0f ? tono : RocolaOsCuentas.Junta(r + (v255 - r) * vBn, g + (v255 - g) * vBn, bl + (v255 - bl) * vBn);
                        Vector128<float> kk = Vector128.Load(k0 + j) * vAl * vCal * vLuz, h = vHalo * kk, c = vCore * kk;
                        tono.Store(c0 + j);   // (AurArgb con alfa 0)
                        RocolaOsCuentas.Argb(tono, Vector128.ConditionalSelect(Vector128.GreaterThan(h, uno), uno, h)).Store(c1 + j);
                        RocolaOsCuentas.Argb(nucleo, Vector128.ConditionalSelect(Vector128.GreaterThan(c, uno), uno, c)).Store(c2 + j);
                    }
                    // los puntos: columna a columna, sus filas de arriba abajo (con nucleo parejo, cw > 0: 6; sin el: 5): solo su altura y su color
                    if (cor != null)   // (la 68: en 8 bytes; la MISMA cuenta que abajo)
                    {
                        if (cw > 0f)
                            for (int j = 0; j <= segs; j++, q += 6)
                            {
                                float yv = y[j]; uint k = c0[j], k1 = c1[j], kn = c2[j];
                                q[0].Y = yv - hw - 0.5f; q[0].Color = k; q[1].Y = yv - mh - 0.5f; q[1].Color = k1; q[2].Y = yv - cw - 0.5f; q[2].Color = kn;
                                q[3].Y = yv + cw - 0.5f; q[3].Color = kn; q[4].Y = yv + mh - 0.5f; q[4].Color = k1; q[5].Y = yv + hw - 0.5f; q[5].Color = k;
                            }
                        else
                            for (int j = 0; j <= segs; j++, q += 5)
                            {
                                float yv = y[j]; uint k = c0[j], k1 = c1[j];
                                q[0].Y = yv - hw - 0.5f; q[0].Color = k; q[1].Y = yv - mh - 0.5f; q[1].Color = k1; q[2].Y = yv - 0.5f; q[2].Color = c2[j];
                                q[3].Y = yv + mh - 0.5f; q[3].Color = k1; q[4].Y = yv + hw - 0.5f; q[4].Color = k;
                            }
                    }
                    else if (cw > 0f)
                        for (int j = 0; j <= segs; j++, o += 6)
                        {
                            float yv = y[j]; uint k = c0[j], k1 = c1[j], kn = c2[j];
                            o[0].Y = yv - hw - 0.5f; o[0].Color = k; o[1].Y = yv - mh - 0.5f; o[1].Color = k1; o[2].Y = yv - cw - 0.5f; o[2].Color = kn;
                            o[3].Y = yv + cw - 0.5f; o[3].Color = kn; o[4].Y = yv + mh - 0.5f; o[4].Color = k1; o[5].Y = yv + hw - 0.5f; o[5].Color = k;
                        }
                    else
                        for (int j = 0; j <= segs; j++, o += 5)
                        {
                            float yv = y[j]; uint k = c0[j], k1 = c1[j];
                            o[0].Y = yv - hw - 0.5f; o[0].Color = k; o[1].Y = yv - mh - 0.5f; o[1].Color = k1; o[2].Y = yv - 0.5f; o[2].Color = c2[j];
                            o[3].Y = yv + mh - 0.5f; o[3].Color = k1; o[4].Y = yv + hw - 0.5f; o[4].Color = k;
                        }
                }
                return cor != null ? (int)(q - cor) : (int)(o - pv);
            }
        }
        // la onda de una linea con Math.Sin y Math.Cos (la cuenta de la 59): solo si alguna de sus sumas cae justo entre dos floats
        internal static int VibraExactas;   // (pruebas)
        // (la 67) EL SENO Y EL COSENO DE LAS OCHO ONDAS, CON TABLA. El angulo es el FLOAT a = k2*x + fase; k2*x (tambien float) no cambia mientras no cambie la malla: su
        // seno y su coseno se guardan. Con la fase del cuadro: sen(p + f) por la suma de angulos, y lo que se perdio al redondear a (e = a - p - f, exacto; menos de
        // una cienmilesima) por su serie: el tercer termino ya no llega a 1e-16. El error queda en 1e-15, como el de Seno2, y cabe en el margen que se comprueba despues.
        [ThreadStatic] private static double[] vTabS, vTabC; [ThreadStatic] private static float[] vTabP; [ThreadStatic] private static int vTabM, vTabSegs, vTabPaso;
        private static unsafe void VibraSenos(float* xf, int m, int segs, int paso, float[] k2, float[] fase, double* sinT, double* cosT)
        {
            if (vTabP == null || vTabM != m || vTabSegs != segs || vTabPaso != paso)
            {
                if (vTabP == null || vTabM != m) { vTabP = new float[8 * m]; vTabS = new double[8 * m]; vTabC = new double[8 * m]; }
                for (int b = 0; b < 8; b++) for (int j = 0; j < m; j++) { float p = k2[b] * xf[j]; vTabP[b * m + j] = p; vTabS[b * m + j] = Math.Sin((double)p); vTabC[b * m + j] = Math.Cos((double)p); }
                vTabM = m; vTabSegs = segs; vTabPaso = paso;
            }
            Vector128<double> me = Vector128.Create(0.5);
            fixed (float* p0 = vTabP) fixed (double* s0 = vTabS, c0 = vTabC)
                for (int b = 0; b < 8; b++)
                {
                    (double sf, double cf) = Math.SinCos((double)fase[b]);
                    Vector128<double> vs = Vector128.Create(sf), vc = Vector128.Create(cf), fd = Vector128.Create((double)fase[b]); Vector128<float> vf = Vector128.Create(fase[b]);
                    float* pp = p0 + b * m; double* ps = s0 + b * m, pc = c0 + b * m, sb = sinT + b * m, cb = cosT + b * m;
                    for (int j = 0; j < m; j += 4)
                    {
                        Vector128<float> p = Vector128.Load(pp + j), a = p + vf;   // (en float, como k2*x + fase)
                        Vector128<double> e = (Vector128.WidenLower(a) - Vector128.WidenLower(p)) - fd, s = Vector128.Load(ps + j), c = Vector128.Load(pc + j), h = e * me;
                        Vector128<double> s1 = s * vc + c * vs, c1 = c * vc - s * vs;
                        (s1 + e * (c1 - h * s1)).Store(sb + j); (c1 - e * (s1 + h * c1)).Store(cb + j);
                        e = (Vector128.WidenUpper(a) - Vector128.WidenUpper(p)) - fd; s = Vector128.Load(ps + j + 2); c = Vector128.Load(pc + j + 2); h = e * me;
                        s1 = s * vc + c * vs; c1 = c * vc - s * vs;
                        (s1 + e * (c1 - h * s1)).Store(sb + j + 2); (c1 - e * (s1 + h * c1)).Store(cb + j + 2);
                    }
                }
        }
        private static unsafe void RocolaOsVibraOndaExacta(float* w, int desde, int segs, int li, float[] amp, float[] fase, float[] k2, int paso)
        {
            VibraExactas++;
            for (int j = desde; j <= segs; j++)
            {
                float x = -8f + j * paso, s = 0f;
                for (int b = 0; b < 8; b++) { double th = (double)(k2[b] * x + fase[b]); s += amp[b] * (float)(Math.Sin(th) * vCdl[li * 8 + b] + Math.Cos(th) * vSdl[li * 8 + b]); }
                w[j] = s;
            }
        }
        // los triangulos: linea a linea, tramo a tramo y banda a banda, como AurBanda. Solo dependen de cuantos tramos hay
        private static void RocolaOsVibraIdxFijos(ushort[] idx, int segs)
        {
            int ni = 0, base0 = 0;
            for (int li = RocolaOsAuroraVibra.Lineas - 1; li >= 0; li--)
            {
                int filas = li == 0 || li == RocolaOsAuroraVibra.Lineas - 1 ? 6 : 5;
                for (int j = 1; j <= segs; j++)
                {
                    int L = base0 + (j - 1) * filas, R = L + filas;
                    for (int b = 0; b < filas - 1; b++)
                    {
                        idx[ni] = (ushort)(L + b); idx[ni + 1] = (ushort)(R + b); idx[ni + 2] = (ushort)(L + b + 1);
                        idx[ni + 3] = (ushort)(R + b); idx[ni + 4] = (ushort)(R + b + 1); idx[ni + 5] = (ushort)(L + b + 1);
                        ni += 6;
                    }
                }
                base0 += (segs + 1) * filas;
            }
        }

        // la lista de siempre a partir de los puntos y los indices (el camino de siempre y las pruebas): v[k] = puntos[idx[k]]
        internal static unsafe void RocolaOsVibraExpande(Tarjeta.Vtx[] v, Tarjeta.Vtx[] puntos, ushort[] idx, int nIdx)
        {
            if (nIdx > v.Length || nIdx > idx.Length) throw new ArgumentOutOfRangeException(nameof(nIdx));
            int n = puntos.Length;
            fixed (Tarjeta.Vtx* d = v) fixed (Tarjeta.Vtx* p = puntos) fixed (ushort* ix = idx)
                for (int k = 0; k < nIdx; k++) { int i = ix[k]; if (i >= n) throw new IndexOutOfRangeException(); d[k] = p[i]; }
        }

        // ---------------------------------------------------------------- la orden de prueba
        // rocola-xp --prueba-aurora-idx [mide] [gl [ANCHOxALTO]]
        //   (siempre) la malla con indices, expandida, es la de antes BIT A BIT en muchas mallas (anchos, las tres suavidades con sus pasos y los de
        //             «Ligera», calmas, luces de dia, alturas y colores al azar); los indices no se salen de los puntos; los puntos caben en u16
        //   mide      armar antes y ahora (y expandir), mediana de 7 tandas intercaladas, y los bytes que se mandan por cuadro
        //   gl        (con OpenGL: fuera de pantalla, llvmpipe o GALLIUM_DRIVER=softpipe) el fondo del dispositivo dibujado con la lista (DrawMeshAdd) y con los
        //             indices (DrawMeshAddIdx), BYTE A BYTE, sobre un cielo, con los vertices de la memoria del programa y del bufer, con la vineta punto por
        //             punto y en la imagen intermedia; y los casos en que el camino nuevo se niega (calibracion, area, ROCOLA_AURORA_IDX=0...)
        internal static int RocolaOsVibraIdxPrueba(string[] a)
        {
            bool mide = Array.IndexOf(a, "mide") >= 0, gl = Array.IndexOf(a, "gl") >= 0;
            int bien = 0, mal = 0;
            Action<bool, string> si = (ok, que) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            int colsAntes = RocolaOsAuroraSuave.Cols;
            try
            {
                ulong sem = 0x9E3779B97F4A7C15UL;
                Func<float> rnd = () => { sem ^= sem << 13; sem ^= sem >> 7; sem ^= sem << 17; return (sem >> 11) / (float)(1UL << 53); };
                // (1) BIT A BIT
                int mallas = 0, distintas = 0, malIdx = 0, maxPuntos = 0; long vertices = 0;
                int[] anchos = { 1024, 1280, 1920, 800, 1366, 1023, 1600 };
                int[] pasos = { 12, 9, 6, 16, 8 };
                foreach (int cols in RocolaOsAuroraSuave.ColsDe)
                {
                    RocolaOsAuroraSuave.Cols = cols;
                    int puntosCol = cols + 1;
                    float[] hs = new float[puntosCol], li = new float[puntosCol], ni = new float[puntosCol];
                    uint[] cp = new uint[puntosCol], cn = new uint[puntosCol];
                    foreach (int ancho in anchos)
                        foreach (int paso in pasos)
                            for (int w = 0; w < 6; w++)
                            {
                                for (int i = 0; i < puntosCol; i++)
                                {
                                    hs[i] = w == 0 ? 0f : 20f + 380f * rnd(); li[i] = rnd(); ni[i] = rnd();
                                    cp[i] = (uint)(rnd() * 16777215f); cn[i] = (uint)(rnd() * 16777215f);
                                }
                                float[] e = new float[8]; for (int b = 0; b < 8; b++) e[b] = w == 1 ? 0f : rnd();
                                double t = rnd() * 5000.0;
                                float calma = w % 3 == 0 ? 1f : (w % 3 == 1 ? 0.35f : rnd());
                                float luz = w == 2 ? 0.15f : (w == 4 ? 0.45f : 1f);
                                float luzArriba = w == 3 ? 0.9f : (w == 5 ? 0.15f : -1f);
                                float dim = w == 4 ? 0.3f : 1f, alto = w == 5 ? 300f : 400f, eje = 520f + 300f * rnd();
                                int segs = (int)Math.Ceiling((ancho + 16f) / paso);
                                int nv = RocolaOsAuroraVibra.Lineas * segs * 30, np = RocolaOsVibraPuntos(segs);
                                Tarjeta.Vtx[] antes = new Tarjeta.Vtx[nv], p = new Tarjeta.Vtx[np + 2], exp = new Tarjeta.Vtx[nv];
                                ushort[] idx = new ushort[nv];
                                int nA = RocolaOsVibraArma(antes, hs, cp, cn, li, ni, ancho, eje, e, t, calma, paso, luz, alto, dim, luzArriba);
                                int nIdx; int nP = RocolaOsVibraArmaIdx(p, idx, out nIdx, hs, cp, cn, li, ni, ancho, eje, e, t, calma, paso, luz, alto, dim, luzArriba);
                                mallas++; vertices += nA; if (nP > maxPuntos) maxPuntos = nP;
                                bool ok = nIdx == nA && nP == np && nP <= 65535 && nIdx == 3 * RocolaOsVibraTris(segs);
                                for (int k = 0; ok && k < nIdx; k++) if (idx[k] >= nP) { ok = false; malIdx++; }
                                if (ok)
                                {
                                    RocolaOsVibraExpande(exp, p, idx, nIdx);
                                    ok = MemoryMarshal.AsBytes(new ReadOnlySpan<Tarjeta.Vtx>(antes, 0, nA)).SequenceEqual(MemoryMarshal.AsBytes(new ReadOnlySpan<Tarjeta.Vtx>(exp, 0, nIdx)));
                                }
                                // (la 68) y en 8 bytes por punto: la altura y el color, bit a bit los de los puntos largos
                                RocolaOsPuntoCorto[] corto = new RocolaOsPuntoCorto[np + 2]; Tarjeta.Vtx[] p2 = new Tarjeta.Vtx[np + 2]; int nIdx2;
                                if (RocolaOsVibraArmaIdx(p2, idx, out nIdx2, hs, cp, cn, li, ni, ancho, eje, e, t, calma, paso, luz, alto, dim, luzArriba, corto) != nP || nIdx2 != nIdx) ok = false;
                                for (int k = 0; ok && k < nP; k++) ok = BitConverter.SingleToInt32Bits(corto[k].Y) == BitConverter.SingleToInt32Bits(p[k].Y) && corto[k].Color == p[k].Color
                                    && BitConverter.SingleToInt32Bits(p2[k].X) == BitConverter.SingleToInt32Bits(p[k].X) && p2[k].Rhw == 1f && p2[k].Z == 0f && p2[k].U == 0f && p2[k].V == 0f;
                                if (!ok) distintas++;
                            }
                }
                RocolaOsAuroraSuave.Cols = colsAntes;
                si(distintas == 0, "la malla con indices, expandida, es la de antes BIT A BIT: " + mallas + " mallas (3 suavidades x 7 anchos x 5 pasos x 6 casos: calmas, luces de dia, sin musica, sin aurora), " + vertices + " vertices; distintas: " + distintas + (malIdx > 0 ? " (indices fuera: " + malIdx + ")" : ""));
                si(maxPuntos <= 65535, "los puntos caben en indices de 16 bits (el mayor: " + maxPuntos + " puntos)");

                // (2) LO QUE CUESTA ARMARLA Y LO QUE SE MANDA
                if (mide) Mide(rnd);
                // (3) EN LA TARJETA
                if (gl) EnLaTarjeta(a, si, rnd);
                if (Array.IndexOf(a, "medir") >= 0) MideCortos(rnd);
            }
            finally { RocolaOsAuroraSuave.Cols = colsAntes; }
            Console.WriteLine("--prueba-aurora-idx: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Mide(Func<float> rnd)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            foreach (int[] caso in new[] { new[] { 1280, 9, 216 }, new[] { 1024, 9, 216 }, new[] { 1280, 12, 144 }, new[] { 1920, 9, 216 } })
            {
                int ancho = caso[0], paso = caso[1]; RocolaOsAuroraSuave.Cols = caso[2];
                int puntosCol = caso[2] + 1;
                float[] hs = new float[puntosCol], li = new float[puntosCol], ni = new float[puntosCol]; uint[] cp = new uint[puntosCol], cn = new uint[puntosCol];
                for (int i = 0; i < puntosCol; i++)
                {
                    float fx = (float)i / caso[2];
                    hs[i] = 120f + 90f * (float)Math.Sin(fx * 7.0) + 40f * (float)Math.Sin(fx * 23.0);
                    ni[i] = 0.55f; li[i] = 0.75f; cp[i] = 0x00305FD0u + (uint)(i * 3); cn[i] = 0x0090FFC8u - (uint)(i * 5);
                }
                float[] e = { .9f, .8f, .7f, .6f, .5f, .4f, .3f, .2f };
                int segs = (int)Math.Ceiling((ancho + 16f) / paso);
                int nv = RocolaOsAuroraVibra.Lineas * segs * 30, np = RocolaOsVibraPuntos(segs);
                Tarjeta.Vtx[] vg = new Tarjeta.Vtx[nv], vp = new Tarjeta.Vtx[np + 2], ve = new Tarjeta.Vtx[nv]; ushort[] idx = new ushort[nv];
                int nG = 0, nP = 0, nIdx = 0;
                for (int w = 0; w < 300; w++) { nG = RocolaOsVibraArma(vg, hs, cp, cn, li, ni, ancho, 640, e, w * 0.03, 1f, paso); nP = RocolaOsVibraArmaIdx(vp, idx, out nIdx, hs, cp, cn, li, ni, ancho, 640, e, w * 0.03, 1f, paso); }
                const int tandas = 7, vueltas = 300;
                double[] tA = new double[tandas], tB = new double[tandas], tE = new double[tandas];
                for (int r = 0; r < tandas; r++)
                {
                    long s0 = Stopwatch.GetTimestamp();
                    for (int w = 0; w < vueltas; w++) nG = RocolaOsVibraArma(vg, hs, cp, cn, li, ni, ancho, 640, e, w * 0.03, 1f, paso);
                    tA[r] = (Stopwatch.GetTimestamp() - s0) * 1000.0 / Stopwatch.Frequency / vueltas;
                    s0 = Stopwatch.GetTimestamp();
                    for (int w = 0; w < vueltas; w++) nP = RocolaOsVibraArmaIdx(vp, idx, out nIdx, hs, cp, cn, li, ni, ancho, 640, e, w * 0.03, 1f, paso);
                    tB[r] = (Stopwatch.GetTimestamp() - s0) * 1000.0 / Stopwatch.Frequency / vueltas;
                    s0 = Stopwatch.GetTimestamp();
                    for (int w = 0; w < vueltas; w++) RocolaOsVibraExpande(ve, vp, idx, nIdx);
                    tE[r] = (Stopwatch.GetTimestamp() - s0) * 1000.0 / Stopwatch.Frequency / vueltas;
                }
                double[] sA = (double[])tA.Clone(), sB = (double[])tB.Clone(); Array.Sort(sA); Array.Sort(sB); Array.Sort(tE);
                Console.WriteLine("MIDE  " + ancho + " px, paso " + paso + ", " + caso[2] + " trozos: armar la lista " + sA[tandas / 2].ToString("0.0000", ci) + " ms (" + nG + " vertices, " + (nG * 28 / 1024) + " KB)"
                    + "; con indices " + sB[tandas / 2].ToString("0.0000", ci) + " ms (" + nP + " puntos " + (nP * 28 / 1024) + " KB + " + nIdx + " indices " + (nIdx * 2 / 1024) + " KB = " + ((nP * 28 + nIdx * 2) / 1024) + " KB por cuadro)"
                    + " -> " + (100.0 * (sB[tandas / 2] - sA[tandas / 2]) / sA[tandas / 2]).ToString("+0;-0", ci) + " %; expandir (solo el camino de siempre) " + tE[tandas / 2].ToString("0.0000", ci) + " ms");
                Console.WriteLine("      tandas lista: " + string.Join(" ", Array.ConvertAll(tA, x => x.ToString("0.000", ci))) + " | indices: " + string.Join(" ", Array.ConvertAll(tB, x => x.ToString("0.000", ci))));
            }
        }

        [StructLayout(LayoutKind.Sequential)] private struct HoraCpu { public long S, N; }
        [DllImport("libc.so.6", EntryPoint = "clock_gettime")] private static extern int RelojCpu(int cual, out HoraCpu t);
        private static long CpuHilo() { RelojCpu(3, out HoraCpu t); return t.S * 1000000000L + t.N; }
        // (la 68) «medir»: procesador del hilo por cuadro armando y mandando las dos mallas (la de las lineas, sumando, y otra encima) con puntos de 28
        // bytes y de 8, alternados en la misma corrida y con 9 ms dormidos entre cuadros (como en la rocola: repitiendo en caliente no se nota)
        private static void MideCortos(Func<float> rnd)
        {
            const int W = 1280, H = 1024, cols = 216, paso = 9, Tandas = 120;
            object contexto = eglGetCurrentContext() == IntPtr.Zero ? new FueraDePantalla(W, H) : null;
            DispositivoTarjeta d = new DispositivoTarjeta(IntPtr.Zero, W, H);
            RocolaOsAuroraSuave.Cols = cols;
            float[] hs = new float[cols + 1], li = new float[cols + 1], ni = new float[cols + 1]; uint[] cp = new uint[cols + 1], cn = new uint[cols + 1];
            for (int i = 0; i <= cols; i++) { hs[i] = 60f + 300f * rnd(); li[i] = rnd(); ni[i] = rnd(); cp[i] = (uint)(rnd() * 16777215f); cn[i] = (uint)(rnd() * 16777215f); }
            float[] e = new float[8]; for (int b = 0; b < 8; b++) e[b] = 0.3f + 0.7f * rnd();
            int segs = (int)Math.Ceiling((W + 16f) / paso), np = RocolaOsVibraPuntos(segs);
            Tarjeta.Vtx[] largo = new Tarjeta.Vtx[np + 2], x = new Tarjeta.Vtx[np + 2]; ushort[] idx = new ushort[RocolaOsAuroraVibra.Lineas * segs * 30];
            RocolaOsPuntoCorto[] corto = new RocolaOsPuntoCorto[np + 2];
            d.RocolaOsIdxPruebaModo(2, 1);
            double[] dif = new double[Tandas], u = new double[Tandas], v = new double[Tandas];
            double t0 = 0;
            for (int t = -4; t < Tandas; t++)
                for (int k = 0; k < 2; k++)
                {
                    bool cortos = ((t & 1) ^ k) != 0; long suma = 0;
                    for (int n = 0; n < 16; n++)
                    {
                        Thread.Sleep(9); long a = CpuHilo();
                        int nIdx, nP = RocolaOsVibraArmaIdx(cortos ? x : largo, idx, out nIdx, hs, cp, cn, li, ni, W, H * 0.75f, e, t0 += .016, 1f, paso, 1f, 400f, 1f, -1f, cortos ? corto : null);
                        d.BeginFrame();
                        foreach (int mezcla in new[] { 2, 3 })
                            if (!cortos) d.RocolaOsDrawMeshAddIdx(largo, nP, idx, nIdx / 3, mezcla, true);
                            else d.RocolaOsDibujaCortos(x, x, GpuPanel.RocolaOsVibraVersionX, corto, nP, idx, nIdx / 3, mezcla);
                        d.EndFrame();
                        suma += CpuHilo() - a;
                    }
                    if (t >= 0) { if (cortos) v[t] = suma / 16000.0; else u[t] = suma / 16000.0; }
                }
            for (int t = 0; t < Tandas; t++) dif[t] = v[t] - u[t];
            Array.Sort(dif); Array.Sort(u); Array.Sort(v);
            Console.WriteLine("puntos, us de procesador del hilo por cuadro (" + GL.Texto(GL.RENDERER) + "; medianas de " + Tandas + " tandas; " + np + " puntos por malla, " + (np * 28 / 1024) + " KB contra " + (np * 8 / 1024) + " KB): de 28 bytes " +
                u[Tandas / 2].ToString("0.0") + ", de 8 bytes " + v[Tandas / 2].ToString("0.0") + ", diferencia por parejas " + dif[Tandas / 2].ToString("0.0") + " (del 25 al 75 %: " + dif[Tandas / 4].ToString("0.0") + " a " + dif[3 * Tandas / 4].ToString("0.0") + ")");
            d.Dispose(); GC.KeepAlive(contexto);
        }

        [DllImport("libEGL.so.1")] private static extern IntPtr eglGetCurrentContext();
        private static void EnLaTarjeta(string[] a, Action<bool, string> si, Func<float> rnd)
        {
            int W = 1280, H = 1024;
            int k0 = Array.IndexOf(a, "gl");
            if (k0 + 1 < a.Length && a[k0 + 1].Contains('x')) { string[] m = a[k0 + 1].Split('x'); W = int.Parse(m[0], CultureInfo.InvariantCulture); H = int.Parse(m[1], CultureInfo.InvariantCulture); }
            object contexto = null;
            if (eglGetCurrentContext() == IntPtr.Zero) contexto = new FueraDePantalla(W, H);
            GC.KeepAlive(contexto);
            DispositivoTarjeta d = new DispositivoTarjeta(IntPtr.Zero, W, H);
            if (!d.Ok) { si(false, "el dispositivo de la tarjeta fuera de pantalla"); return; }
            Console.WriteLine("      tarjeta: " + GL.Texto(GL.RENDERER) + ", " + W + "x" + H);
            // un cielo de fondo (opaco, un degradado) que tapa todo
            Tarjeta.Vtx[] cielo = new Tarjeta.Vtx[6];
            Action<int, float, float, uint> cv = (i, x, y, c) => { cielo[i].X = x - 0.5f; cielo[i].Y = y - 0.5f; cielo[i].Z = 0f; cielo[i].Rhw = 1f; cielo[i].Color = c; cielo[i].U = cielo[i].V = 0f; };
            cv(0, 0, 0, 0xFF101840u); cv(1, W, 0, 0xFF203060u); cv(2, 0, H, 0xFF050810u); cv(3, W, 0, 0xFF203060u); cv(4, W, H, 0xFF100818u); cv(5, 0, H, 0xFF050810u);
            // en la imagen intermedia, un cielo con margen: la tapa entera (su fila y su columna de sobra tambien), sin restos del cuadro de antes
            Tarjeta.Vtx[] cieloM = (Tarjeta.Vtx[])cielo.Clone();
            for (int i = 0; i < 6; i++) { cieloM[i].X = cieloM[i].X < W / 2 ? -64.5f : W + 63.5f; cieloM[i].Y = cieloM[i].Y < H / 2 ? -64.5f : H + 63.5f; }
            // (un cuadro de calentar: el primero del dispositivo pone sus estados por primera vez; y acaba sumando luz como cada caso: los dos cuadros de
            // cada caso empiezan con el mismo estado y cuentan los mismos cambios)
            d.BeginFrame(); d.DrawSkyN(cielo, 2); d.DrawMeshAdd(cielo, 2); d.EndFrame();
            int casos = 0, distintos = 0, negados = 0; string primero = null; int maxDif = 0;
            int[] cols = { 216, 144, 288 }; int[] pasos = { 9, 12, 6 };
            for (int m = 0; m < 3; m++)
            {
                RocolaOsAuroraSuave.Cols = cols[m];
                int pc = cols[m] + 1, paso = pasos[m];
                float[] hs = new float[pc], li = new float[pc], ni = new float[pc]; uint[] cp = new uint[pc], cn = new uint[pc];
                for (int i = 0; i < pc; i++) { hs[i] = 60f + 300f * rnd(); li[i] = rnd(); ni[i] = rnd(); cp[i] = (uint)(rnd() * 16777215f); cn[i] = (uint)(rnd() * 16777215f); }
                float[] e = new float[8]; for (int b = 0; b < 8; b++) e[b] = 0.3f + 0.7f * rnd();
                int segs = (int)Math.Ceiling((W + 16f) / paso);
                Tarjeta.Vtx[] p = new Tarjeta.Vtx[RocolaOsVibraPuntos(segs) + 2], lista = new Tarjeta.Vtx[RocolaOsAuroraVibra.Lineas * segs * 30]; ushort[] idx = new ushort[lista.Length];
                int nIdx; int nP = RocolaOsVibraArmaIdx(p, idx, out nIdx, hs, cp, cn, li, ni, W, H * 0.75f, e, 12.5 + m, m == 1 ? 0.35f : 1f, paso, 1f, 400f, 1f, m == 2 ? 0.5f : -1f);
                RocolaOsVibraExpande(lista, p, idx, nIdx);
                int tris = nIdx / 3;
                foreach (int modo in new[] { 1, 2 })
                    foreach (string extra in new[] { "", "vineta", "media" })
                    {
                        d.RocolaOsIdxPruebaModo(modo, 1);
                        string[] cuenta = new string[3];   // (la 60: el tercero, con los indices ya en la tarjeta)
                        byte[][] fondo = new byte[3][];
                        bool negado = false;
                        for (int camino = 0; camino < 3; camino++)
                        {
                            d.VinetaPuntos = extra == "vineta";
                            d.EmpiezaCuenta(false);
                            d.BeginFrame();
                            d.DrawSkyN(cielo, 2);
                            bool media = extra == "media" && d.EmpiezaMedia(W, H, 2);
                            if (media) d.DrawSkyN(cieloM, 2);
                            if (camino == 0) d.DrawMeshAdd(lista, tris);
                            else if (!d.RocolaOsDrawMeshAddIdx(p, nP, idx, tris, 2, camino == 2)) { negado = true; d.DrawMeshAdd(lista, tris); }
                            if (media)
                            {
                                d.TerminaMedia();
                                Tarjeta.Vtx[] q = new Tarjeta.Vtx[6]; int mw = DispositivoTarjeta.MediaLado(W, 2), mh = DispositivoTarjeta.MediaLado(H, 2);
                                float u1 = mw / (float)Pow2Prueba(mw), v1 = mh / (float)Pow2Prueba(mh);
                                Action<int, float, float, float, float> qv = (i, x, y, u, v) => { q[i].X = x - 0.5f; q[i].Y = y - 0.5f; q[i].Z = 0f; q[i].Rhw = 1f; q[i].Color = 0xFFFFFFFFu; q[i].U = u; q[i].V = v; };
                                qv(0, 0, 0, 0, 0); qv(1, W, 0, u1, 0); qv(2, 0, H, 0, v1); qv(3, W, 0, u1, 0); qv(4, W, H, u1, v1); qv(5, 0, H, 0, v1);
                                d.DibujaMedia(q, 2);
                            }
                            cuenta[camino] = d.RocolaOsIdxCuenta();
                            d.VinetaPuntos = false;
                            d.EndFrame();
                            int w2, h2; fondo[camino] = d.LeeFondo(out w2, out h2);
                        }
                        casos++;
                        if (negado) negados++;
                        int dif = 0, mayor = 0;
                        if (fondo[0] == null || fondo[1] == null || fondo[0].Length != fondo[1].Length) dif = -1;
                        else for (int i = 0; i < fondo[0].Length; i++) { int x = Math.Abs(fondo[0][i] - fondo[1][i]); if (x != 0) { dif++; if (x > mayor) mayor = x; } }
                        if (dif == 0 && (fondo[2] == null || !fondo[0].AsSpan().SequenceEqual(fondo[2]))) dif = -2;
                        if (dif != 0 || negado || cuenta[0] != cuenta[1] || cuenta[0] != cuenta[2])
                        {
                            distintos++; if (mayor > maxDif) maxDif = mayor;
                            Console.WriteLine("      distinto: malla " + m + ", " + (modo == 1 ? "memoria" : "bufer") + (extra != "" ? ", " + extra : "") + ": " + dif + " bytes (el mayor " + mayor + ")" + (negado ? ", NEGADO" : "") + ", cuentas " + cuenta[0] + " y " + cuenta[1]);
                            primero = primero ?? ("malla " + m + ", " + (modo == 1 ? "memoria" : "bufer") + (extra != "" ? ", " + extra : "") + ": " + dif + " bytes distintos (el mayor " + mayor + ")" + (negado ? ", NEGADO" : "") + ", cuentas " + cuenta[0] + " y " + cuenta[1]);
                        }
                    }
            }
            // (la 68) los puntos en 8 bytes: el mismo fondo, sumando (las lineas) y encima (el relleno); con la vineta por puntos o la imagen intermedia, no se toman
            int casosC = 0, distintosC = 0, tomados = 0;
            for (int m = 0; m < 3; m++)
            {
                RocolaOsAuroraSuave.Cols = cols[m];
                int pc = cols[m] + 1, paso = pasos[m];
                float[] hs = new float[pc], li = new float[pc], ni = new float[pc]; uint[] cp = new uint[pc], cn = new uint[pc];
                for (int i = 0; i < pc; i++) { hs[i] = 60f + 300f * rnd(); li[i] = rnd(); ni[i] = rnd(); cp[i] = (uint)(rnd() * 16777215f); cn[i] = (uint)(rnd() * 16777215f); }
                float[] e = new float[8]; for (int b = 0; b < 8; b++) e[b] = 0.3f + 0.7f * rnd();
                int segs = (int)Math.Ceiling((W + 16f) / paso), np = RocolaOsVibraPuntos(segs);
                Tarjeta.Vtx[] p = new Tarjeta.Vtx[np + 2], p2 = new Tarjeta.Vtx[np + 2], lista = new Tarjeta.Vtx[RocolaOsAuroraVibra.Lineas * segs * 30]; ushort[] idx = new ushort[lista.Length];
                RocolaOsPuntoCorto[] corto = new RocolaOsPuntoCorto[np + 2];
                int nIdx; RocolaOsVibraArmaIdx(p, idx, out nIdx, hs, cp, cn, li, ni, W, H * 0.75f, e, 12.5 + m, m == 1 ? 0.35f : 1f, paso, 1f, 400f, 1f, m == 2 ? 0.5f : -1f);
                RocolaOsVibraExpande(lista, p, idx, nIdx);
                int nP = RocolaOsVibraArmaIdx(p2, idx, out nIdx, hs, cp, cn, li, ni, W, H * 0.75f, e, 12.5 + m, m == 1 ? 0.35f : 1f, paso, 1f, 400f, 1f, m == 2 ? 0.5f : -1f, corto);
                int tris = nIdx / 3;
                foreach (int modo in new[] { 1, 2 })
                    foreach (int mezcla in new[] { 2, 3 })
                    {
                        d.RocolaOsIdxPruebaModo(modo, 1);
                        byte[][] fondo = new byte[2][];
                        for (int camino = 0; camino < 2; camino++)
                        {
                            d.EmpiezaCuenta(false); d.BeginFrame(); d.DrawSkyN(cielo, 2);
                            if (camino == 1 && d.RocolaOsDibujaCortos(p2, p2, GpuPanel.RocolaOsVibraVersionX, corto, nP, idx, tris, mezcla)) tomados++;
                            else if (mezcla == 2) d.DrawMeshAdd(lista, tris); else d.DrawMesh(lista, tris);

                            d.EndFrame();
                            int w2, h2; fondo[camino] = d.LeeFondo(out w2, out h2);
                        }
                        casosC++;
                        if (fondo[0] == null || !fondo[0].AsSpan().SequenceEqual(fondo[1])) distintosC++;
                    }
                d.BeginFrame(); d.DrawSkyN(cielo, 2);
                d.VinetaPuntos = true; bool v1 = d.RocolaOsDibujaCortos(p2, p2, GpuPanel.RocolaOsVibraVersionX, corto, nP, idx, tris, 2); d.VinetaPuntos = false;
                bool med = d.EmpiezaMedia(W, H, 2), v2 = d.RocolaOsDibujaCortos(p2, p2, GpuPanel.RocolaOsVibraVersionX, corto, nP, idx, tris, 2);
                if (med) d.TerminaMedia(); d.EndFrame();
                if (v1 || med && v2) distintosC++;
            }
            si(distintosC == 0 && tomados == casosC, "los puntos en 8 bytes: " + casosC + " casos (3 mallas x memoria/bufer x sumando/encima), tomados " + tomados + ", distintos " + distintosC + " (byte a byte contra la lista); con la vineta por puntos o la imagen intermedia no se toman");
            si(distintos == 0, "el fondo de la tarjeta con la lista (glDrawArrays) y con los indices (glDrawElements) IGUAL BYTE A BYTE: " + casos + " casos (3 mallas x memoria/bufer x nada/vineta/imagen intermedia), distintos " + distintos + (primero != null ? " (" + primero + ")" : "") + "; pedidos/envios/cambios iguales");
            // los casos en que el camino nuevo se niega (y no toca nada)
            {
                int segs = (int)Math.Ceiling((W + 16f) / 9);
                Tarjeta.Vtx[] p = new Tarjeta.Vtx[RocolaOsVibraPuntos(segs) + 2]; ushort[] idx = new ushort[RocolaOsAuroraVibra.Lineas * segs * 30];
                int pc = RocolaOsAuroraSuave.Cols + 1; float[] hs = new float[pc], uno = new float[pc]; uint[] c = new uint[pc];
                for (int i = 0; i < pc; i++) { hs[i] = 200f; uno[i] = 1f; c[i] = 0x00FF8040u; }
                int nIdx; int nP = RocolaOsVibraArmaIdx(p, idx, out nIdx, hs, c, c, uno, uno, W, H * 0.75f, new float[] { 1, 1, 1, 1, 1, 1, 1, 1 }, 1.0, 1f, 9);
                int tris = nIdx / 3;
                d.BeginFrame(); d.DrawSkyN(cielo, 2);
                d.RocolaOsIdxPruebaModo(0, tris); bool r1 = d.RocolaOsDrawMeshAddIdx(p, nP, idx, tris);
                d.RocolaOsIdxPruebaModo(0, 0); bool r2 = d.RocolaOsDrawMeshAddIdx(p, nP, idx, tris);
                d.RocolaOsIdxPruebaModo(1, 1); d.CuentaArea = true; bool r3 = d.RocolaOsDrawMeshAddIdx(p, nP, idx, tris); d.CuentaArea = false;
                bool r4 = d.RocolaOsDrawMeshAddIdx(p, nP, idx, 20);
                bool r5 = d.RocolaOsDrawMeshAddIdx(p, 70000, idx, tris);
                d.EndFrame();
                bool r6 = d.RocolaOsDrawMeshAddIdx(p, nP, idx, tris);   // (fuera de la escena)
                si(!r1 && !r2 && !r3 && !r4 && !r5 && !r6, "el camino nuevo se niega (el que llama dibuja la lista de siempre) con un dibujo de la calibracion de XP, antes de que decida, contando el area, con una malla chica, con mas de 65 535 puntos y fuera de la escena");
                si(negados == 0, "y no se nego en los " + casos + " casos de arriba");
            }
            d.Dispose();
        }
        private static int Pow2Prueba(int v) { int p = 1; while (p < v) p <<= 1; return p; }
    }
}
