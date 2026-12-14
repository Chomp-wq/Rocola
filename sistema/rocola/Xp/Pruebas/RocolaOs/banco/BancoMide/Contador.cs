// LOS CONTADORES DE LA TARJETA DEL BANCO (la 55, encargo B; prueba): cuenta lo que la rocola le manda a OpenGL SIN tocar el codigo del programa.
// envuelve_gl.py cambia, en la COPIA de trabajo que compila.sh arma (nunca en el repositorio), las llamadas a Clear, DrawArrays, TexImage2D,
// TexSubImage2D, VertexAttribPointer, BindBuffer, BufferData, BufferSubData, BindFramebuffer, Viewport, ReadPixels y DrawElements (Consola/Pantalla/Gl.cs y
// Nativo/GlMas.cs) por unas que primero llaman aqui. Todo se cuenta solo con Banco.Activo (lo enciende Mide.cs); apagado, un «if».
// (la 55, PG) DrawElements (la malla G de la aurora con indices) se cuenta igual que DrawArrays, leyendo los vertices por sus indices: los Mpx no bajan
// sin que cambie lo que se pinta. Y EL AREA SE MIDE 1 CUADRO DE CADA ROCOLA_BANCO_AREA_CADA (10 de fabrica; 1 = cada cuadro, como antes) y vale por
// ellos: leer cada vertice de cada dibujo era el 6-8 % del hilo de la pantalla que el banco mide (revision R2, PANTALLA3). Los dibujos, las tiras y los
// triangulos se siguen contando todos (sin leer vertices); el area y las «grandes» de las listas de triangulos, con la muestra. Necesita el cuadro de
// ahora (CuadroDe, lo pone Mide.cs); sin el, cada cuadro.
// LO QUE SE MIDE (la tarjeta de aqui no es la del bar: el tiempo no sirve, los Mpx y las pasadas si):
//   dibujos / triangulos / Mpx de las listas de triangulos (lo que la rocola dibuja con su «Direct3D»: cielo, aurora, nebulosas, portadas...)
//   tiras / Mpx de las tiras (el compositor: una por capa que pone en la pantalla)
//   grandes = dibujos que cubren la mitad de la vista o mas (cada uno es una «pasada a pantalla completa» para una tarjeta de poco relleno)
//   limpias / Mpx de glClear; subidas de texturas (llamadas y MB); lecturas de pixeles (MB); cambios de framebuffer
// El area es la de los triangulos con cada vertice recortado a la vista (aproximado: no mira lo tapado ni el recorte fino). Los vertices
// salen de la memoria del programa (los de XP, XYZRHW: x e y en puntos de pantalla) o, si hay un bufer enlazado, de una COPIA suya que se hace
// al subirlo (glBufferData/glBufferSubData) solo mientras se mide.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Rocola.Pantalla
{
    internal static unsafe class Banco
    {
        internal static volatile bool Activo;
        private static readonly object cerrojo = new object();
        internal static long Dibujos, Triangulos, Grandes, Tiras, Limpias, Subidas, Lecturas, Fbos, Reservas;
        internal static double MpxTriangulos, MpxTiras, MpxLimpias, MbSubidos, MbLeidos, MbReservados;
        private static uint fbo, bufer, bufElem; private static int vw = 1280, vh = 1024;
        internal static Func<int> CuadroDe;   // (Mide.cs) el numero del cuadro de ahora
        internal static readonly int AreaCada = LeeCada();
        private static int LeeCada() { int n; string v = Environment.GetEnvironmentVariable("ROCOLA_BANCO_AREA_CADA"); return !string.IsNullOrEmpty(v) && int.TryParse(v, out n) && n >= 1 ? n : 10; }
        // cuanto vale el area de un dibujo de este cuadro: AreaCada en el cuadro de la muestra, 0 en los demas (1 sin muestra)
        private static int Peso() { Func<int> c = CuadroDe; if (c == null || AreaCada <= 1) return 1; return c() % AreaCada == 0 ? AreaCada : 0; }
        private static IntPtr a0Ptr; private static int a0Paso, a0N; private static uint a0Tipo, a0Bufer;
        private static readonly Dictionary<uint, byte[]> sombra = new Dictionary<uint, byte[]>();

        // (Mide.cs) los numeros de ahora, en el orden de Nombres
        internal static double[] Foto() { lock (cerrojo) return new double[] { Dibujos, Triangulos, MpxTriangulos, Grandes, Tiras, MpxTiras, Limpias, MpxLimpias, Subidas, MbSubidos, Lecturas, MbLeidos, Fbos, Reservas, MbReservados }; }
        internal static readonly string[] Nombres = { "dibujos", "triangulos", "mpx_tri", "grandes", "tiras", "mpx_tiras", "limpias", "mpx_limpias", "subidas", "mb_subidos", "lecturas", "mb_leidos", "fbos", "reservas", "mb_reservados" };

        internal static void Viewport(int x, int y, int w, int h) { vw = w; vh = h; }
        internal static void BindFramebuffer(uint d, uint f) { fbo = f; if (Activo) Interlocked.Increment(ref Fbos); }
        internal static void BindBuffer(uint d, uint b) { if (d == 0x8892) bufer = b; else if (d == 0x8893) bufElem = b; }
        internal static void BufferData(uint d, IntPtr tam, void* datos, uint uso)
        {
            if (!Activo || d != 0x8892 || bufer == 0) return;
            lock (cerrojo)
            {
                long n = (long)tam; if (n <= 0 || n > 256L * 1024 * 1024) return;
                byte[] s; if (!sombra.TryGetValue(bufer, out s) || s.Length != n) { s = new byte[n]; sombra[bufer] = s; }
                if (datos != null) Marshal.Copy((IntPtr)datos, s, 0, (int)n);
            }
        }
        internal static void BufferSubData(uint d, IntPtr desp, IntPtr tam, void* datos)
        {
            if (!Activo || d != 0x8892 || bufer == 0 || datos == null) return;
            lock (cerrojo)
            {
                byte[] s; long o = (long)desp, n = (long)tam;
                if (!sombra.TryGetValue(bufer, out s) || o < 0 || n < 0 || o + n > s.Length) return;
                Marshal.Copy((IntPtr)datos, s, (int)o, (int)n);
            }
        }
        internal static void VertexAttribPointer(uint i, int n, uint tipo, byte normal, int paso, IntPtr desp)
        {
            if (i != 0) return;
            a0Ptr = desp; a0Paso = paso; a0N = n; a0Tipo = tipo; a0Bufer = bufer;
        }
        internal static void Clear(uint mascara)
        {
            if (!Activo) return;
            lock (cerrojo) { Limpias++; MpxLimpias += vw * (double)vh / 1e6; }
        }
        internal static void ReadPixels(int x, int y, int w, int h, uint formato, uint tipo, void* datos)
        {
            if (!Activo) return;
            lock (cerrojo) { Lecturas++; MbLeidos += w * (double)h * 4 / 1048576.0; }
        }
        private static double Bytes(int w, int h, uint formato)
        { return w * (double)h * (formato == 0x190A ? 2 : formato == 0x1907 ? 3 : 4); }
        internal static void TexImage2D(uint d, int nivel, int interno, int w, int h, int borde, uint formato, uint tipo, void* datos)
        {
            if (!Activo) return;
            lock (cerrojo)
            {
                if (datos != null) { Subidas++; MbSubidos += Bytes(w, h, formato) / 1048576.0; }
                else { Reservas++; MbReservados += Bytes(w, h, formato) / 1048576.0; }
            }
        }
        internal static void TexSubImage2D(uint d, int nivel, int x, int y, int w, int h, uint formato, uint tipo, void* datos)
        {
            if (!Activo) return;
            lock (cerrojo) { Subidas++; MbSubidos += Bytes(w, h, formato) / 1048576.0; }
        }
        private static bool Xy(int idx, byte* b, long largo, out float x, out float y)
        {
            x = y = 0; long o = (long)idx * a0Paso; if (o < 0 || o + 8 > largo) return false;
            x = *(float*)(b + o); y = *(float*)(b + o + 4);
            if (float.IsNaN(x) || float.IsNaN(y)) return false;
            if (x < 0) x = 0; else if (x > vw) x = vw;
            if (y < 0) y = 0; else if (y > vh) y = vh;
            return true;
        }
        internal static void DrawArrays(uint modo, int primero, int n)
        {
            if (!Activo) return;
            try { Cuenta(modo, primero, n, 0, null); } catch { }
        }
        // (la 55, PG) glDrawElements: los vertices por sus indices (u8, u16 o u32 de la memoria del programa; con un bufer de indices puesto, sin area)
        internal static void DrawElements(uint modo, int n, uint tipo, void* indices)
        {
            if (!Activo) return;
            try { Cuenta(modo, 0, n, tipo, bufElem == 0 ? indices : null); } catch { }
        }
        // (la 55, EXT) el volcado de dibujos: una linea por dibujo medido (los cuadros de la muestra), con las 4 llamadas de arriba, para saber QUE pinta cada Mpx
        private static readonly System.IO.StreamWriter volcado = AbreVolcado();
        private static System.IO.StreamWriter AbreVolcado()
        { string r = Environment.GetEnvironmentVariable("ROCOLA_BANCO_DIBUJOS"); if (string.IsNullOrEmpty(r)) return null; try { return new System.IO.StreamWriter(r, true) { AutoFlush = false }; } catch { return null; } }
        private static void VuelcaDibujo(uint modo, int n, int tris, double px)
        {
            try
            {
                System.Diagnostics.StackTrace st = new System.Diagnostics.StackTrace(3, false); string s = "";
                for (int i = 0; i < st.FrameCount && i < 5; i++) { System.Reflection.MethodBase m = st.GetFrame(i).GetMethod(); s += (i > 0 ? " < " : "") + (m == null ? "?" : (m.DeclaringType != null ? m.DeclaringType.Name + "." : "") + m.Name); }
                int c = CuadroDe == null ? 0 : CuadroDe();
                volcado.WriteLine(c + "\t" + (modo == 5 ? "tira" : "tri") + "\t" + tris + "\t" + (px / 1e6).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "\t" + s);
                if (c % 5 == 0) volcado.Flush();
            }
            catch { }
        }
        private static int Indice(uint tipo, void* ix, int k) { return tipo == 0x1403 ? ((ushort*)ix)[k] : tipo == 0x1405 ? (int)((uint*)ix)[k] : ((byte*)ix)[k]; }
        private static void Cuenta(uint modo, int primero, int n, uint tipoIdx, void* ix)
        {
            bool tira = modo == 5; if (modo != 4 && !tira) return;
            bool porIndices = tipoIdx != 0;
            lock (cerrojo)
            {
                Dibujos++; if (tira) Tiras++;
                if (a0Tipo != 0x1406 || a0N < 2 || a0Paso <= 0 || n < 3) return;   // (solo posiciones de coma flotante: lo de la rocola)
                int pasos0 = tira ? n - 2 : n / 3;
                int peso = tira ? 1 : Peso();   // (las tiras del compositor son pocas y baratas: todas)
                if (peso == 0 || (porIndices && ix == null)) { Triangulos += pasos0; return; }
                double px = 0, vista = vw * (double)vh; int tris = 0, grandes = 0;
                byte* b; long largo; GCHandle h = default(GCHandle);
                if (a0Bufer != 0)
                {
                    byte[] s; if (!sombra.TryGetValue(a0Bufer, out s)) return;
                    h = GCHandle.Alloc(s, GCHandleType.Pinned); b = (byte*)h.AddrOfPinnedObject() + (long)a0Ptr; largo = s.Length - (long)a0Ptr;
                }
                else { b = (byte*)a0Ptr; largo = long.MaxValue; }
                try
                {
                    int pasos = pasos0;
                    for (int t = 0; t < pasos; t++)
                    {
                        int i0 = primero + (tira ? t : t * 3);
                        float x0, y0, x1, y1, x2, y2;
                        int v0 = i0, v1 = i0 + 1, v2 = i0 + 2;
                        if (porIndices) { v0 = Indice(tipoIdx, ix, i0); v1 = Indice(tipoIdx, ix, i0 + 1); v2 = Indice(tipoIdx, ix, i0 + 2); }
                        if (!Xy(v0, b, largo, out x0, out y0) || !Xy(v1, b, largo, out x1, out y1) || !Xy(v2, b, largo, out x2, out y2)) continue;
                        double a = Math.Abs((x1 - x0) * (double)(y2 - y0) - (x2 - x0) * (double)(y1 - y0)) * 0.5;
                        px += a; tris++; if (!tira && a >= vista * 0.5) grandes++;
                    }
                }
                finally { if (h.IsAllocated) h.Free(); }
                if (tira && px >= vista * 0.5) grandes++;
                if (volcado != null && (peso > 1 || AreaCada <= 1 || tira)) VuelcaDibujo(modo, n, tris, px);   // (la 55, EXT) ROCOLA_BANCO_DIBUJOS=ARCHIVO: cada dibujo medido, con de donde se llamo
                Triangulos += tira ? tris : pasos0; Grandes += grandes * (long)peso;
                if (tira) MpxTiras += px / 1e6; else MpxTriangulos += px * peso / 1e6;
            }
        }
    }
}
