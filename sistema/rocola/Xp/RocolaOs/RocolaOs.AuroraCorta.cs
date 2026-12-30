// (la 68) LOS PUNTOS DE LA AURORA EN 8 BYTES. De los 28 bytes de cada punto de las dos mallas de la aurora (las lineas que vibran y el relleno, ya con
// indices) en cada cuadro solo cambian la altura y el color. La x, que solo cambia con la malla, se guarda en la tarjeta (como los indices); la altura y
// el color van en un arreglo corto de 8 bytes por punto. Lo mismo en la tarjeta: un programa de puntos igual al de siempre (SombreadoresTarjeta) con la
// x y la altura por separado, y el mismo de color. La imagen es la misma, byte por byte (--prueba-aurora-idx y --prueba-aurora-relleno).
//
// CUANDO SIGUE EL CAMINO DE SIEMPRE (28 bytes): con la vineta por puntos, la media resolucion, la cinta, la traza, el medidor o la calibracion sin
// decidir (RocolaOsIdxAcepta), o si el programa no compila o OpenGL da un error: se copian la altura y el color a los puntos largos (la x y lo fijo ya
// estan puestos) y se dibuja como antes.
#if ROCOLA_GPU
using System;
using Rocola.Pantalla;

namespace Rocola
{
    internal struct RocolaOsPuntoCorto { internal float Y; internal uint Color; }

    internal sealed unsafe partial class DispositivoTarjeta
    {
        private uint cortoProg; private int cortoM = -1, cortoAncho = -1, cortoAlto = -1; private bool cortoMalo; private int cortoComprobados;
        private readonly uint[] cortoX = new uint[2]; private readonly object[] cortoDe = new object[2]; private readonly int[] cortoVersion = new int[2], cortoN = new int[2];
        private float[] cortoTemp;
        private const string FuenteCortos =
            "attribute float p; attribute vec4 c; attribute float t0;\nuniform vec2 m;\n" +
            "varying vec4 vc; varying vec4 ve; varying vec2 vt0; varying vec2 vt1;\n" +
            "void main() {\n  vec4 q = vec4(p, t0, 0.0, 1.0);\n  float w = 1.0 / q.w;\n" +
            "  gl_Position = vec4(((q.xy + 0.5) * m - 1.0) * w, 0.0, w);\n" +
            "  vc = c; ve = vec4(0.0); vt0 = vec2(0.0); vt1 = vec2(0.0);\n}\n";

        // con el dispositivo y con los indices fijos (IdxFijosSuelta)
        private void CortosSuelta()
        {
            for (int k = 0; k < 2; k++) { uint b = cortoX[k]; if (b != 0) GlMas.DeleteBuffers(1, &b); cortoX[k] = 0; cortoDe[k] = null; }
            if (cortoProg != 0) { GlMas.DeleteProgram(cortoProg); cortoProg = 0; }
        }
        internal bool RocolaOsCortosAcepta(int nPuntos, int tris) { return !cortoMalo && !VinetaPuntos && !enMedia && RocolaOsIdxAcepta(nPuntos, tris); }

        // 'x': los puntos largos (de ellos solo se leen las x, una vez por malla: 'de' y 'version' dicen cual es). 'cortos': altura y color de cada punto.
        // False: no se dibujo nada; quien llama copia a los largos y sigue como antes.
        internal bool RocolaOsDibujaCortos(Tarjeta.Vtx[] x, object de, int version, RocolaOsPuntoCorto[] cortos, int n, ushort[] idx, int tris, int mezcla)
        {
            if (!inScene || (long)tris * 3 > idx.Length || n > x.Length || n > cortos.Length || !RocolaOsCortosAcepta(n, tris)) return false;
            Tex(IntPtr.Zero); TssDiffuse(); Blend(mezcla);
            if (lost) return true;   // (como el camino de siempre: no se dibuja nada)
            if (TexturasDivididasGpu.Busca(texturaLogica) != null) return false;
            uint enTarjeta = IdxFijos(idx, tris * 3, mezcla);
            if (enTarjeta == 0) return false;
            Junta();
            bool comprueba = cortoComprobados < 3;
            if (comprueba) while (GlMas.GetError() != 0) { }
            if (cortoProg == 0)
            {
                cortoProg = sombreadores.EnlazaCortos(FuenteCortos, out cortoM); cortoAncho = cortoAlto = -1;
                if (cortoProg == 0) { cortoMalo = true; RocolaOsVibraIndices.FallaCortos("el programa de los puntos cortos no compilo"); return false; }
            }
            int k = mezcla == 2 ? 0 : 1;
            if (!ReferenceEquals(cortoDe[k], de) || cortoVersion[k] != version || cortoN[k] != n)
            {
                uint b = cortoX[k]; if (b == 0) { GL.GenBuffers(1, &b); cortoX[k] = b; }
                if (b == 0) return false;
                if (cortoTemp == null || cortoTemp.Length < n) cortoTemp = new float[n];   // (solo al cambiar de malla)
                for (int i = 0; i < n; i++) cortoTemp[i] = x[i].X;
                GL.BindBuffer(GL.ARRAY_BUFFER, b); fixed (float* f = cortoTemp) GL.BufferData(GL.ARRAY_BUFFER, (IntPtr)(n * 4), f, GlMas.STATIC_DRAW); GL.BindBuffer(GL.ARRAY_BUFFER, 0);
                cortoDe[k] = de; cortoVersion[k] = version; cortoN[k] = n;
            }
            GL.UseProgram(cortoProg);
            // (otro programa puesto: el siguiente dibujo de color o de textura lo vuelve a poner)
            sombreadores.Olvida(); stTss = 0;
            if (cortoAncho != destAncho || cortoAlto != destAlto) { GL.Uniform2f(cortoM, 2f / destAncho, 2f / destAlto); cortoAncho = destAncho; cortoAlto = destAlto; }
            fixed (RocolaOsPuntoCorto* q = cortos)
            {
                GL.BindBuffer(GL.ARRAY_BUFFER, cortoX[k]); GL.VertexAttribPointer(0, 1, GL.FLOAT, 0, 4, IntPtr.Zero); GL.BindBuffer(GL.ARRAY_BUFFER, 0); GL.EnableVertexAttribArray(0);
                GL.VertexAttribPointer(1, 4, GL.UNSIGNED_BYTE, 1, 8, (IntPtr)((byte*)q + 4)); GL.EnableVertexAttribArray(1);
                GL.VertexAttribPointer(2, 1, GL.FLOAT, 0, 8, (IntPtr)q); GL.EnableVertexAttribArray(2);
                GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, enTarjeta); GlMas.DrawElements(GL.TRIANGLES, tris * 3, GlMas.UNSIGNED_SHORT, null); GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, 0);
            }
            if (comprueba)
            {
                cortoComprobados++;
                uint e = GlMas.GetError();
                if (e != 0) { cortoMalo = true; RocolaOsVibraIndices.FallaCortos("OpenGL dio el error 0x" + e.ToString("x")); return false; }
            }
            Pedidos++; Envios++;
            return true;
        }
    }

    internal sealed unsafe partial class SombreadoresTarjeta
    {
        // el programa de los puntos cortos: otro de puntos y el mismo de color (0 = no se pudo)
        internal uint EnlazaCortos(string puntos, out int lugarM)
        {
            lugarM = -1;
            uint v = Sombreador(GL.VERTEX_SHADER, puntos); if (v == 0) return 0;
            uint antes = vertices; vertices = v; Programa p = Enlaza(FuenteColor); vertices = antes; GlMas.DeleteShader(v);
            puesto = null;
            if (p == null) return 0;
            lugarM = p.LugarM; return p.Nombre;
        }
    }

    internal static partial class RocolaOsVibraIndices
    {
        private static bool falloCortos;
        internal static void FallaCortos(string que)
        {
            if (falloCortos) return;
            falloCortos = true;
            try { RocolaOs.Apunta(RocolaOsAuroraVibra.Funcion, "los puntos cortos de la aurora fallaron (" + que + "): el resto de la sesion se mandan los de siempre"); } catch { }
        }
    }

    internal sealed partial class GpuStarfield
    {
        internal bool RocolaOsCortosAcepta(int nPuntos, int tris) { return Ok && gpu.RocolaOsCortosAcepta(nPuntos, tris); }
        internal bool RocolaOsDibujaCortos(Tarjeta.Vtx[] x, object de, int version, RocolaOsPuntoCorto[] cortos, int n, ushort[] idx, int tris, int mezcla)
        { return !Ok || gpu.RocolaOsDibujaCortos(x, de, version, cortos, n, idx, tris, mezcla); }
    }

    internal sealed partial class GpuPanel
    {
        // la altura y el color, a los puntos largos (el resto ya esta puesto): para el camino de siempre
        private static void RocolaOsAlargaPuntos(Tarjeta.Vtx[] v, RocolaOsPuntoCorto[] c, int n) { for (int i = 0; i < n; i++) { v[i].Y = c[i].Y; v[i].Color = c[i].Color; } }
        // las veces que se ha escrito de nuevo lo fijo de las mallas (cambia la x: la de la tarjeta se vuelve a mandar)
        internal static int RocolaOsVibraVersionX;
        private RocolaOsPuntoCorto[] vibCorto, vibCortoUsa, rellenoCorto, rellenoCortoUsa;   // (…Usa != null: la malla de ahora va en corto)
    }
}
#endif
