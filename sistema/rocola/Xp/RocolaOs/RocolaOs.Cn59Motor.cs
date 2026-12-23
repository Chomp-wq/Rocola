// EL MOTOR DE LA TARJETA DEL CIELO NUEVO (la 59, maqueta «El cielo vivo»). Pinta, dentro del cuadro y en lugar del cielo de antes:
//   a) las nubes (FN) en su imagen, UNA franja por cuadro, mezclada con lo que habia; b) los rayos entre ellas (FG), 1 de cada 8 cuadros;
//   c) todo junto (FC) a la mitad de la pantalla en 4 franjas, con los numeros congelados al empezar la vuelta: al acabar hay imagen nueva y la
//      pantalla mezcla la de antes y la nueva segun lo que va (un dibujo opaco, con los huecos de las portadas); d) la luna a resolucion entera,
//   e) las estrellas como puntos y f) el relampago al momento. La cuesta de cada cuadro es siempre la misma.
// Los programas se compilan y las texturas se suben de uno en uno, sin atorar; mientras tanto sigue el cielo de antes. Si la tarjeta no puede
// (menos de OpenGL ES 3.0, no compila, no hay memoria), el cielo nuevo no va en toda la sesion y queda el de antes. El estado de OpenGL lo deja
// como estaba quien lo llama (RocolaOs.Cn59MotorPanel.cs).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe class RocolaOsCnMotor
    {
        // lo que le da el panel en cada cuadro
        internal struct Dado
        {
            internal uint Fondo; internal int W, H;                     // el fondo (framebuffer) y su medida
            internal Tarjeta.Vtx[] Trozos; internal int Vertices;       // la pantalla menos las portadas
            internal uint LunaTex; internal float LunaU, LunaV, LunaEscala, Oro;
            internal int Modo; internal float Dt;
            internal float Base;   // (uv desde abajo) por debajo van las letras sin vidrio: el cielo se oscurece; -1 nada
        }
        private struct Nivel { internal int Nw, Nh, Pasos, Luces, Fr, Div; }
        private static readonly Nivel[] Niveles = {
            new Nivel { Nw = 400, Nh = 300, Pasos = 26, Luces = 3, Fr = 14, Div = 3 },
            new Nivel { Nw = 512, Nh = 384, Pasos = 34, Luces = 4, Fr = 18, Div = 2 },
            new Nivel { Nw = 640, Nh = 480, Pasos = 46, Luces = 5, Fr = 18, Div = 2 } };
        private sealed class Prog
        {
            internal uint P;
            private readonly Dictionary<string, int> u = new Dictionary<string, int>();
            internal int U(string n) { int l; if (!u.TryGetValue(n, out l)) u[n] = l = GL.GetUniformLocation(P, n); return l; }
        }
        private const int NVariantes = 8;
        private static readonly Prog[] progN = new Prog[3], progC = new Prog[NVariantes];
        private static Prog progG, progE, progEstira, progRayo, progLuna, progGr;
        private static int compilados;                 // cuantos van (uno por cuadro)
        private const int Programas = 3 + NVariantes + 6;
        private static uint vboGr;
        private static int nGrandes;
        private static uint texF, texD, texM, texVL, vboE, texGr, fboGr, texN, fboN, texRen;
        private static readonly uint[] texB = new uint[4], texC = new uint[3], fboC = new uint[3];
        private static readonly int[] verB = new int[4];
        private static int subidos;                    // texturas fijas subidas (una por cuadro)
        private static int nivelHecho = -1, anchoHecho, altoHecho, cw, ch;
        private static int nEstrellas;
        // la vuelta
        private static int n0, iPrev = -1, iCur = -1, iSig, paso, vuelta = 4, franjas, variante;
        private static double sucio = 2, tiempo;
        private static uint texVieja;                  // lo que se veia: se queda en la pantalla mientras se rehacen las imagenes (cambio de nivel)
        private static float mezcla;                   // de la vieja a la nueva (0 a 1)
        private static int cuenta;
        private static readonly RocolaOsCnCuadro foto = new RocolaOsCnCuadro();
        private static float* tri;                     // el triangulo que llena la imagen
        private static bool noPuede, probado;
        internal static bool NoPuede { get { return noPuede; } }
        internal static bool Lista { get { return !noPuede && iCur >= 0 && nivelHecho >= 0; } }
        internal static int NivelHecho { get { return nivelHecho; } }
        internal static bool Cubre { get { return Lista || (!noPuede && texVieja != 0); } }   // hay cielo nuevo que ensenar
        internal static bool Asentado { get { return Lista && sucio <= 0 && texVieja == 0; } }   // (la medida: ya no se rehacen las nubes de prisa)
        internal static bool Tiene { get { return compilados > 0 || subidos > 0; } }
        // (pruebas y medidas) cuanto se ha pintado en el cuadro de ahora
        internal static int Vueltas, FranjasNube, FranjasC, Vistas;   // (Vistas: un bit por franja de nube pintada)
        internal static string Motivo = "";

        private static void Falla(string que)
        {
            if (noPuede) return;
            noPuede = true; Motivo = que;
            RocolaOs.Apunta("cielo", "el nuevo no puede en esta tarjeta (" + que + "): queda el de antes en esta sesion");
            Suelta();
        }

        // ------------------------------------------------------------ soltar (dispositivo reiniciado o cambio de nivel)
        private static void Borra(ref uint t) { if (t != 0) { uint x = t; GL.DeleteTextures(1, &x); t = 0; } }
        private static void BorraF(ref uint f) { if (f != 0) { uint x = f; GlMas.DeleteFramebuffers(1, &x); f = 0; } }
        private static void SueltaImagenes()
        {
            Borra(ref texN); BorraF(ref fboN);
            for (int i = 0; i < 3; i++) { Borra(ref texC[i]); BorraF(ref fboC[i]); }
            iPrev = iCur = -1; iSig = 0; paso = franjas = n0 = 0; nivelHecho = -1;
        }
        internal static void Suelta()
        {
            SueltaImagenes(); Borra(ref texVieja);
            for (int i = 0; i < 3; i++) if (progN[i] != null) { GlMas.DeleteProgram(progN[i].P); progN[i] = null; }
            for (int i = 0; i < NVariantes; i++) if (progC[i] != null) { GlMas.DeleteProgram(progC[i].P); progC[i] = null; }
            foreach (Prog p in new[] { progG, progE, progEstira, progRayo, progLuna, progGr }) if (p != null) GlMas.DeleteProgram(p.P);
            progG = progE = progEstira = progRayo = progLuna = progGr = null; compilados = 0;
            Borra(ref texF); Borra(ref texD); Borra(ref texM); Borra(ref texVL); Borra(ref texGr); BorraF(ref fboGr);
            for (int i = 0; i < 4; i++) { Borra(ref texB[i]); verB[i] = 0; }
            if (vboE != 0) { uint b = vboE; GlMas.DeleteBuffers(1, &b); vboE = 0; }
            if (vboGr != 0) { uint b = vboGr; GlMas.DeleteBuffers(1, &b); vboGr = 0; }
            subidos = 0;
        }

        // ------------------------------------------------------------ programas
        private static uint Sombra(uint tipo, string fuente, out string error)
        {
            error = null;
            uint s = GL.CreateShader(tipo);
            byte[] b = Encoding.ASCII.GetBytes(fuente);
            fixed (byte* pb = b) { byte* f = pb; int largo = b.Length; GL.ShaderSource(s, 1, &f, &largo); }
            GL.CompileShader(s);
            int ok; GL.GetShaderiv(s, GL.COMPILE_STATUS, &ok);
            if (ok != 0) return s;
            byte* log = stackalloc byte[1024]; int n; GL.GetShaderInfoLog(s, 1024, &n, log);
            error = Marshal.PtrToStringAnsi((IntPtr)log, Math.Max(0, n));
            GlMas.DeleteShader(s);
            return 0;
        }
        private static Prog Enlaza(string nombre, string vs, string fs)
        {
            string e1, e2;
            uint v = Sombra(GL.VERTEX_SHADER, vs, out e1), f = v == 0 ? 0 : Sombra(GL.FRAGMENT_SHADER, fs, out e2);
            if (v == 0 || f == 0) { if (v != 0) GlMas.DeleteShader(v); Console.Error.WriteLine("Cielo nuevo, " + nombre + ": " + (e1 ?? "el fragmento no compila")); return null; }
            uint p = GL.CreateProgram();
            GL.AttachShader(p, v); GL.AttachShader(p, f);
            GL.BindAttribLocation(p, 0, nombre == "estrellas" || nombre == "grandes" ? "e" : "p");
            GL.LinkProgram(p);
            GlMas.DeleteShader(v); GlMas.DeleteShader(f);
            int ok; GL.GetProgramiv(p, GL.LINK_STATUS, &ok);
            if (ok == 0) { byte* log = stackalloc byte[1024]; int n; GlMas.GetProgramInfoLog(p, 1024, &n, log); Console.Error.WriteLine("Cielo nuevo, " + nombre + " no enlaza: " + Marshal.PtrToStringAnsi((IntPtr)log, Math.Max(0, n))); GlMas.DeleteProgram(p); return null; }
            Prog r = new Prog { P = p };
            GL.UseProgram(p);
            // cada muestreador, en su unidad de siempre
            string[] nom = { "uA", "uB", "uC", "uE", "uN", "uGr", "uM", "uVL", "uF", "uD", "uP", "uQ", "uLT" };
            int[] uni = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1, 2 };
            for (int i = 0; i < nom.Length; i++) { int l = GL.GetUniformLocation(p, nom[i]); if (l >= 0) GL.Uniform1i(l, uni[i]); }
            return r;
        }
        private static void CompilaUno()
        {
            int i = compilados;
            Prog p;
            if (i < 3) p = progN[i] = Enlaza("nubes " + i, RocolaOsCnGlsl.VsImagen, RocolaOsCnGlsl.Fn(Niveles[i].Pasos, Niveles[i].Luces));
            else if (i < 3 + NVariantes) { int v = i - 3; p = progC[v] = Enlaza("cielo " + v, RocolaOsCnGlsl.VsImagen, RocolaOsCnGlsl.Fc((v & 1) != 0, (v & 2) != 0, (v & 4) != 0)); }
            else switch (i - 3 - NVariantes)
            {
                case 0: p = progG = Enlaza("rayos", RocolaOsCnGlsl.VsImagen, RocolaOsCnGlsl.Fg()); break;
                case 1: p = progE = Enlaza("estrellas", RocolaOsCnGlsl.VsEstrellas, RocolaOsCnGlsl.FsEstrellas); break;
                case 2: p = progEstira = Enlaza("estirar", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsEstira); break;
                case 3: p = progRayo = Enlaza("relampago", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsRayo); break;
                case 5: p = progGr = Enlaza("grandes", RocolaOsCnGlsl.VsGrandes, RocolaOsCnGlsl.FsGrandes); break;
                default: p = progLuna = Enlaza("luna", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsLuna); break;
            }
            if (p == null) { Falla("un sombreador no compila"); return; }
            Calienta(p);
            compilados++;
        }

        // el primer dibujo de cada programa, aqui (1 punto en una imagen aparte): la tarjeta acaba de compilarlo ahora y no a media pantalla despues
        private static void Calienta(Prog p)
        {
            uint t, f;
            GL.ActiveTexture(GL.TEXTURE0 + 10);
            bool ok = Imagen(4, 4, out t, out f);
            if (ok)
            {
                GL.Disable(GL.BLEND); GL.Viewport(0, 0, 4, 4);
                GL.Enable(GL.SCISSOR_TEST); GL.Scissor(0, 0, 1, 1);
                GL.EnableVertexAttribArray(0); GL.UseProgram(p.P);
                Llena();
                GL.Disable(GL.SCISSOR_TEST);
            }
            BorraF(ref f); Borra(ref t);
            while (GlMas.GetError() != 0) { }
        }

        // ------------------------------------------------------------ texturas
        private static uint Textura2D(int w, int h, int interno, uint formato, uint tipo, void* datos, uint envS, uint envT, bool mip)
        {
            uint t; GL.GenTextures(1, &t);
            GL.BindTexture(GL.TEXTURE_2D, t);
            GL.TexImage2D(GL.TEXTURE_2D, 0, interno, w, h, 0, formato, tipo, datos);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_S, (int)envS); GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_T, (int)envT);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MAG_FILTER, (int)GL.LINEAR);
            if (mip) { GL.GenerateMipmap(GL.TEXTURE_2D); GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MIN_FILTER, (int)GL.LINEAR_MIPMAP_LINEAR); }
            else GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MIN_FILTER, (int)GL.LINEAR);
            return t;
        }
        private static uint Textura3D(int nx, int ny, int nz, byte[] d)
        {
            uint t; GL.GenTextures(1, &t);
            GL.BindTexture(GlMas.TEXTURE_3D, t);
            GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1);
            fixed (byte* p = d) GlMas.TexImage3D(GlMas.TEXTURE_3D, 0, (int)GlMas.R8, nx, ny, nz, 0, GlMas.RED, GL.UNSIGNED_BYTE, p);
            GL.PixelStorei(GL.UNPACK_ALIGNMENT, 4);
            GL.TexParameteri(GlMas.TEXTURE_3D, GL.TEXTURE_MIN_FILTER, (int)GL.LINEAR); GL.TexParameteri(GlMas.TEXTURE_3D, GL.TEXTURE_MAG_FILTER, (int)GL.LINEAR);
            GL.TexParameteri(GlMas.TEXTURE_3D, GL.TEXTURE_WRAP_S, (int)GlMas.REPEAT); GL.TexParameteri(GlMas.TEXTURE_3D, GL.TEXTURE_WRAP_T, (int)GlMas.REPEAT);
            GL.TexParameteri(GlMas.TEXTURE_3D, GlMas.TEXTURE_WRAP_R, (int)GlMas.REPEAT);
            return t;
        }
        private static bool Imagen(int w, int h, out uint tex, out uint fbo)
        {
            tex = Textura2D(w, h, (int)GlMas.RGBA8, GL.RGBA, GL.UNSIGNED_BYTE, null, GL.CLAMP_TO_EDGE, GL.CLAMP_TO_EDGE, false);
            uint f; GL.GenFramebuffers(1, &f); fbo = f;
            GL.BindFramebuffer(GL.FRAMEBUFFER, f);
            GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.COLOR_ATTACHMENT0, GL.TEXTURE_2D, tex, 0);
            bool ok = GL.CheckFramebufferStatus(GL.FRAMEBUFFER) == GL.FRAMEBUFFER_COMPLETE;
            if (ok) { GL.ClearColor(0, 0, 0, 0); GL.Clear(GL.COLOR_BUFFER_BIT); }
            return ok;
        }
        private static void SubeUno(RocolaOsCnDatos d)
        {
            GL.ActiveTexture(GL.TEXTURE0 + 10);
            while (GlMas.GetError() != 0) { }
            switch (subidos)
            {
                case 0: texF = Textura3D(128, 64, 128, d.Forma); break;
                case 1: texD = Textura3D(32, 32, 32, d.Detalle); break;
                case 2: fixed (byte* p = d.Mapa) texM = Textura2D(d.MapaW, d.MapaH, (int)GL.RGBA, GL.RGBA, GL.UNSIGNED_BYTE, p, GlMas.REPEAT, GlMas.REPEAT, true); break;
                case 3:
                    uint b; GL.GenBuffers(1, &b); vboE = b; GL.BindBuffer(GL.ARRAY_BUFFER, b);
                    fixed (float* p = d.Estrellas) GL.BufferData(GL.ARRAY_BUFFER, (IntPtr)(d.Todas * 16), p, GlMas.STATIC_DRAW);
                    uint g; GL.GenBuffers(1, &g); vboGr = g; GL.BindBuffer(GL.ARRAY_BUFFER, g);
                    fixed (float* p = d.Grandes) GL.BufferData(GL.ARRAY_BUFFER, (IntPtr)(d.Grandes.Length * 4), p, GlMas.STATIC_DRAW);
                    nGrandes = d.Grandes.Length / 4; RocolaOsCnGrandes.Olvida();
                    GL.BindBuffer(GL.ARRAY_BUFFER, 0);
                    break;
                default:
                    if (!Imagen(160, 128, out texGr, out fboGr)) { Falla("no se crea una imagen"); return; }
                    break;
            }
            if (GlMas.GetError() != 0) { Falla("no se crea una textura"); return; }
            subidos++;
        }

        private static bool ImagenesDe(int nivel, int w, int h, RocolaOsCnDatos d)
        {
            if (iCur >= 0) { Borra(ref texVieja); texVieja = texC[iCur]; texC[iCur] = 0; mezcla = 0; }   // (lo que se ve no se suelta todavia)
            SueltaImagenes();
            GL.ActiveTexture(GL.TEXTURE0 + 10);
            while (GlMas.GetError() != 0) { }
            Nivel v = Niveles[nivel];
            cw = Math.Max(16, w / v.Div); ch = Math.Max(16, h / v.Div);
            bool ok = Imagen(v.Nw, v.Nh, out texN, out fboN);
            for (int i = 0; i < 3 && ok; i++) ok = Imagen(cw, ch, out texC[i], out fboC[i]);
            Borra(ref texVL);
            byte[] vl = d.Lactea;
            fixed (byte* p = vl) texVL = Textura2D(d.LacteaW, d.LacteaH, (int)GL.RGBA, GL.RGBA, GL.UNSIGNED_BYTE, p, GlMas.REPEAT, GL.CLAMP_TO_EDGE, false);
            nEstrellas = nivel == 0 ? (d.Catalogo + d.Todas) / 2 : d.Todas;   // (el ligero: la mitad del polvo, en puntos; horneado en la imagen salia en manchas)
            if (!ok || GlMas.GetError() != 0) { Falla("no se crean las imagenes"); return false; }
            nivelHecho = nivel; anchoHecho = w; altoHecho = h; sucio = .8;
            return true;
        }

        // ------------------------------------------------------------ uniformes
        private static void V3(Prog p, string n, float[] a) { GlMas.Uniform3f(p.U(n), a[0], a[1], a[2]); }
        private static void V4(Prog p, string n, float[] a) { GlMas.Uniform4f(p.U(n), a[0], a[1], a[2], a[3]); }
        private static void M3(Prog p, string n, float[] a) { fixed (float* f = a) GlMas.UniformMatrix3fv(p.U(n), 1, 0, f); }
        private static void Camara(Prog p, RocolaOsCnCuadro c) { V4(p, "uCam", c.Cam); GL.Uniform2f(p.U("uCen"), .5f, .5f); }
        private static void Ata(int unidad, uint destino, uint t) { GL.ActiveTexture(GL.TEXTURE0 + (uint)unidad); GL.BindTexture(destino, t); }

        private static void Llena()   // el triangulo que cubre la imagen
        {
            if (tri == null) { tri = (float*)NativeMemory.Alloc(6 * sizeof(float)); tri[0] = -1; tri[1] = -1; tri[2] = 3; tri[3] = -1; tri[4] = -1; tri[5] = 3; }
            GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, 8, (IntPtr)tri);
            GL.DrawArrays(GL.TRIANGLES, 0, 3);
        }

        // ------------------------------------------------------------ las imagenes de en medio
        private static void Nubes(RocolaOsCnCuadro c, int cuantas, float alfaFija)
        {
            Nivel v = Niveles[nivelHecho];
            Prog p = progN[nivelHecho];
            GL.BindFramebuffer(GL.FRAMEBUFFER, fboN); GL.Viewport(0, 0, v.Nw, v.Nh);
            if (c.Nube[0] < .02f) { GL.ClearColor(0, 0, 0, 0); GL.Clear(GL.COLOR_BUFFER_BIT); n0 += cuantas; return; }
            GL.UseProgram(p.P);
            Camara(p, c); V3(p, "uSol", c.Astro); V3(p, "uLa", c.LuzNube); V4(p, "uCl", c.Nube); GL.Uniform2f(p.U("uVi"), c.Vi[0], c.Vi[1]);
            GL.Uniform1f(p.U("uMo"), (float)(c.T * .012 % 4096));
            GL.Enable(GL.SCISSOR_TEST); GL.Enable(GL.BLEND);
            GL.BlendFunc(GlMas.CONSTANT_ALPHA, GlMas.ONE_MINUS_CONSTANT_ALPHA);
            int alto = (v.Nh + v.Fr - 1) / v.Fr;
            for (int i = 0; i < cuantas; i++)
            {
                // (el paso sin divisores comunes con Fr, para que salgan todas las franjas: con 14, 7 solo daba la 0 y la 7)
                int n = n0 % v.Fr, f = (n * (v.Fr % 7 == 0 ? 5 : 7)) % v.Fr, vu = n0 / v.Fr;
                Vistas |= 1 << f;
                float al = alfaFija >= 0 ? (vu == 0 ? 1f : alfaFija) : 1f / (vu + 1);
                GlMas.BlendColor(0, 0, 0, al);
                GL.Uniform1f(p.U("uJ"), (float)(vu * .61803 % 1));
                GL.Scissor(0, f * alto, v.Nw, alto);
                Llena(); n0++; FranjasNube++;
            }
            GL.Disable(GL.SCISSOR_TEST); GL.Disable(GL.BLEND);
        }
        private static void Rayos(RocolaOsCnCuadro c)
        {
            GL.BindFramebuffer(GL.FRAMEBUFFER, fboGr); GL.Viewport(0, 0, 160, 128);
            GL.UseProgram(progG.P); Camara(progG, c);
            float[] q = c.SolGrados > -6 ? c.SolXy : c.LunaXy;
            GL.Uniform2f(progG.U("uAs"), q[0], q[1]);
            Llena();
        }
        // los numeros de la vuelta, congelados (y las bovedas subidas)
        private static void Foto(RocolaOsCnCuadro c)
        {
            RocolaOsCnCuadro f = foto;
            Copia(c.Cam, f.Cam); Copia(c.Sol, f.Sol); Copia(c.Luna, f.Luna); Copia(c.TS, f.TS); Copia(c.TL, f.TL); Copia(c.CS, f.CS); Copia(c.CL, f.CL);
            Copia(c.Az, f.Az); Copia(c.Ah, f.Ah); Copia(c.Ex, f.Ex); Copia(c.W, f.W); Copia(c.Vi, f.Vi); Copia(c.Eq, f.Eq); Copia(c.SolXy, f.SolXy);
            Copia(c.LunaXy, f.LunaXy); Copia(c.Fa, f.Fa); Copia(c.Musica, f.Musica); Copia(c.GasA, f.GasA); Copia(c.GasB, f.GasB);
            f.Fase = c.Fase; f.RayoX = c.RayoX; f.RayoY = c.RayoY; f.Lluvia = c.Lluvia; f.Blanco = c.Blanco; f.Ritmo = c.Ritmo; f.T = c.T; f.Horizonte = c.Horizonte;
            variante = (f.Ex[1] > .002f || f.Fa[2] > .002f ? 1 : 0) | (f.W[3] < .97f ? 2 : 0) | (f.Fa[1] > 0 && f.Horizonte > .002f ? 4 : 0);
            GL.ActiveTexture(GL.TEXTURE0 + 10);
            for (int i = 0; i < 4; i++)
                if (texB[i] == 0 || verB[i] != c.BovedaVer[i])
                    fixed (float* p = c.Boveda[i])
                    {
                        if (texB[i] == 0) texB[i] = Textura2D(RocolaOsCnCuadro.Nx, RocolaOsCnCuadro.Ny, (int)GlMas.RGBA16F, GL.RGBA, GL.FLOAT, p, GL.CLAMP_TO_EDGE, GL.CLAMP_TO_EDGE, false);
                        else { GL.BindTexture(GL.TEXTURE_2D, texB[i]); GL.TexSubImage2D(GL.TEXTURE_2D, 0, 0, 0, RocolaOsCnCuadro.Nx, RocolaOsCnCuadro.Ny, GL.RGBA, GL.FLOAT, p); }
                        verB[i] = c.BovedaVer[i];
                    }
        }
        private static void Copia(float[] de, float[] a) { Array.Copy(de, a, de.Length); }
        private static void Todo(int franja)
        {
            RocolaOsCnCuadro c = foto;
            Prog p = progC[variante];
            for (int i = 0; i < 4; i++) Ata(i, GL.TEXTURE_2D, texB[i]);
            GL.BindFramebuffer(GL.FRAMEBUFFER, fboC[iSig]); GL.Viewport(0, 0, cw, ch);
            GL.UseProgram(p.P);
            Camara(p, c); V3(p, "uSol", c.Sol); V3(p, "uLun", c.Luna); V3(p, "uTS", c.TS); V3(p, "uTL", c.TL); V3(p, "uCS", c.CS); V3(p, "uCL", c.CL);
            V3(p, "uAz", c.Az); V3(p, "uAh", c.Ah); GlMas.Uniform3f(p.U("uAc"), 0, c.Lluvia, c.Blanco); V4(p, "uEx", c.Ex); V4(p, "uW", c.W);
            GlMas.Uniform4f(p.U("uRa"), c.Ritmo, c.RayoX, c.RayoY, c.Fase);
            M3(p, "uEq", c.Eq);
            fixed (float* m = c.Musica) GlMas.Uniform4fv(p.U("uMu"), 3, m);
            V4(p, "uNa", c.GasA); V4(p, "uNb", c.GasB);
            GL.Uniform2f(p.U("uAs"), c.SolXy[0], c.SolXy[1]); GL.Uniform2f(p.U("uAl"), c.LunaXy[0], c.LunaXy[1]); GL.Uniform2f(p.U("uVi"), c.Vi[0], c.Vi[1]);
            V4(p, "uFa", c.Fa);
            GL.Uniform1f(p.U("uT"), (float)(c.T % 10000));   // (10000: todos los movimientos repiten sin salto) GL.Uniform1f(p.U("uHo"), c.Horizonte); GL.Uniform1f(p.U("uAsp"), anchoHecho / (float)altoHecho);
            int alto = (ch + 3) / 4;
            GL.Enable(GL.SCISSOR_TEST); GL.Scissor(0, franja * alto, cw, alto);
            Llena(); FranjasC++;
            GL.Disable(GL.SCISSOR_TEST);
        }

        // ------------------------------------------------------------ EL CUADRO
        // Devuelve true si pinto el cielo en el fondo (si no, sigue el de antes). quiere: el nivel (0 ligero, 1 medio, 2 alto); pinta: si ya toca ensenarlo
        internal static bool Cuadro(in Dado d, int quiere, bool pinta)
        {
            if (noPuede) return false;
            FranjasNube = FranjasC = 0;
            if (quiere < 0) { Suelta(); return false; }   // (la medida dijo «el de antes»: se suelta todo)
            if (!probado)
            {
                probado = true;
                string v = GL.Texto(GL.VERSION);   // «OpenGL ES 3.1 Mesa ...»
                int i = v.IndexOf("ES ", StringComparison.Ordinal);
                if (i < 0 || v.Length < i + 4 || v[i + 3] < '3') { Falla("OpenGL «" + v + "», hace falta ES 3.0"); return false; }
            }
            RocolaOsCnDatos datos = RocolaOsCnDatos.Listos;
            if (datos == null) { RocolaOsCnDatos.Pide(); if (RocolaOsCnDatos.Fallo) Falla("no abren los datos"); return false; }
            // (mientras falte algo, un paso por cuadro y sigue el cielo de antes)
            if (compilados < Programas) { CompilaUno(); return false; }
            if (subidos < 5) { SubeUno(datos); return false; }
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            if (!c.Listo) return false;
            if (nivelHecho != quiere || anchoHecho != d.W || altoHecho != d.H)
            {
                if (anchoHecho != d.W || altoHecho != d.H) { SueltaImagenes(); Borra(ref texVieja); }
                if (!ImagenesDe(quiere, d.W, d.H, datos) || texVieja == 0) return false;
            }
            cuenta++;
            if (c.Salto) sucio = 2;
            Nivel v2 = Niveles[nivelHecho];
            // las texturas, cada una en su unidad
            Ata(4, GL.TEXTURE_2D, texN); Ata(5, GL.TEXTURE_2D, texGr); Ata(6, GL.TEXTURE_2D, texM); Ata(7, GL.TEXTURE_2D, texVL);
            Ata(8, GlMas.TEXTURE_3D, texF); Ata(9, GlMas.TEXTURE_3D, texD);
            GL.EnableVertexAttribArray(0);
            GL.Disable(GL.BLEND); GL.Disable(GL.SCISSOR_TEST);
            GlMas.ColorMask(1, 1, 1, 1);
            // a) las nubes
            bool nubesEnteras = n0 >= v2.Fr;
            if (!nubesEnteras) Nubes(c, Math.Min(2, v2.Fr - n0), -1);
            else
            {
                int cuantas = sucio > 0 ? 4 : 1;
                sucio = Math.Max(0, sucio - d.Dt);
                Nubes(c, cuantas, sucio > 0 ? .55f : .22f);
            }
            if (n0 < v2.Fr) return Vieja(d, pinta);
            // b) los rayos entre las nubes
            if (cuenta % 8 == 1 || (iCur < 0 && franjas == 0)) Rayos(c);
            // c) todo junto, repartido en la vuelta
            // (la primera imagen, tambien una franja por cuadro: hasta entonces sigue el cielo de antes. El ligero da la vuelta en 8 y no en 4)
            if (iCur < 0)
            {
                if (franjas == 0) { vuelta = 4; Foto(c); }
                Todo(franjas++);
                if (franjas < 4) return Vieja(d, pinta);
                iPrev = iCur = iSig; iSig = 1; paso = 0; franjas = 0; Vueltas++;
            }
            else
            {
                if (paso == 0) { vuelta = d.Modo == 2 ? 12 : nivelHecho == 0 ? 8 : 4; franjas = 0; Foto(c); }
                if (franjas < 4 && paso >= franjas * vuelta / 4) Todo(franjas++);
                paso++;
            }
            float k = Math.Min(1f, paso / (float)vuelta);
            int de = iPrev, a = iCur;
            if (paso >= vuelta)   // la nueva ya esta entera: el cuadro que viene empieza a mezclarse
            {
                k = 1f;
                int libre = 3 - iCur - iSig;
                iPrev = iCur; iCur = iSig; iSig = libre; paso = 0; Vueltas++;
            }
            if (!pinta) return false;
            if (texVieja != 0 && (mezcla += d.Dt / .8f) < 1f) Pantalla(d, texVieja, texC[a], mezcla);
            else { Borra(ref texVieja); Pantalla(d, texC[de], texC[a], k); }
            return true;
        }
        private static bool Vieja(in Dado d, bool pinta)
        {
            if (texVieja == 0 || !pinta) return false;
            Pantalla(d, texVieja, texVieja, 1f);
            return true;
        }

        private static void Pantalla(in Dado d, uint de, uint a, float k)
        {
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            GL.BindFramebuffer(GL.FRAMEBUFFER, d.Fondo); GL.Viewport(0, 0, d.W, d.H);
            GlMas.ColorMask(1, 1, 1, 0);
            float mx = 2f / d.W, my = 2f / d.H;
            // el cielo estirado, opaco, con los huecos de las portadas
            Ata(0, GL.TEXTURE_2D, de); Ata(1, GL.TEXTURE_2D, a);
            GL.UseProgram(progEstira.P); GL.Uniform2f(progEstira.U("m"), mx, my); GL.Uniform1f(progEstira.U("uK"), k); GL.Uniform1f(progEstira.U("uBase"), d.Base);
            fixed (Tarjeta.Vtx* p = d.Trozos)
            {
                GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, sizeof(Tarjeta.Vtx), (IntPtr)p);
                if (d.Vertices > 0) GL.DrawArrays(GL.TRIANGLES, 0, d.Vertices);
            }
            float* q = stackalloc float[12];
            // f) el relampago, sin esperar la vuelta (de arriba al horizonte)
            if (c.Rayo > .004f)
            {
                Cuadrito(q, -.5f, -.5f, d.W - .5f, d.H * (1f - c.Horizonte));
                GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE);
                GL.UseProgram(progRayo.P); GL.Uniform2f(progRayo.U("m"), mx, my);
                GlMas.Uniform4f(progRayo.U("uR"), c.Rayo, c.RayoX, c.RayoY, d.W / (float)d.H);
                GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, 8, (IntPtr)q); GL.DrawArrays(GL.TRIANGLES, 0, 6);
            }
            // d) la luna, a resolucion entera
            if (c.Fa[2] > .01f && d.LunaTex != 0 && c.LunaTapa > 0)
            {
                float r = .052f * d.LunaEscala, cx = c.LunaXy[0] * d.W, cy = (1 - c.LunaXy[1]) * d.H, rp = r * d.H * 1.04f;
                if (cx > -rp && cx < d.W + rp && cy > -rp && cy < d.H + rp)
                {
                    Cuadrito(q, cx - rp - .5f, cy - rp - .5f, cx + rp - .5f, cy + rp - .5f);
                    Ata(2, GL.TEXTURE_2D, d.LunaTex);
                    GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE_MINUS_SRC_ALPHA);
                    Prog l = progLuna;
                    GL.UseProgram(l.P); GL.Uniform2f(l.U("m"), mx, my);
                    GlMas.Uniform4f(l.U("uL"), c.LunaXy[0], c.LunaXy[1], r, d.W / (float)d.H);
                    GlMas.Uniform4f(l.U("uK"), c.Fa[2], c.Ex[1], d.LunaU, d.LunaV);
                    GlMas.Uniform3f(l.U("uTint"), 1f, 1f - .2f * d.Oro, 1f - .5f * d.Oro);
                    GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, 8, (IntPtr)q); GL.DrawArrays(GL.TRIANGLES, 0, 6);
                }
            }
            // e) las estrellas, una por una
            if (c.Estrellas > .003f)
            {
                GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE);
                Prog e = progE;
                GL.UseProgram(e.P); M3(e, "uIn", c.In); Camara(e, c);
                GlMas.Uniform4f(e.U("uS"), (float)(c.T % 4096), c.Estrellas, d.W / 1280f, 1f);
                GlMas.Uniform4f(e.U("uAl"), c.LunaXy[0], c.LunaXy[1], c.LunaTapa, d.W / (float)d.H);
                GL.BindBuffer(GL.ARRAY_BUFFER, vboE);
                GL.VertexAttribPointer(0, 4, GL.FLOAT, 0, 16, IntPtr.Zero);
                GL.DrawArrays(GlMas.POINTS, 0, nEstrellas);
                GL.BindBuffer(GL.ARRAY_BUFFER, 0);
                if (RocolaOsCnGrandes.Encendido) LasGrandes(d, c);
            }
            GL.Disable(GL.BLEND);
        }
        // las grandes y medianas, encima de las finas (RocolaOs.Cn59Grandes.cs)
        private static void LasGrandes(in Dado d, RocolaOsCnCuadro c)
        {
            RocolaOsCnGrandes.Corte(RocolaOsCnDatos.Listos.Grandes, c.In, c.Cam, d.Dt);
            Prog g = progGr;
            GL.UseProgram(g.P); M3(g, "uIn", c.In); Camara(g, c);
            GlMas.Uniform4f(g.U("uS"), (float)(c.T % 4096), c.Estrellas, d.W / 1280f, d.Base);
            GlMas.Uniform4f(g.U("uAl"), c.LunaXy[0], c.LunaXy[1], c.LunaTapa, d.W / (float)d.H);
            GlMas.Uniform4f(g.U("uMs"), RocolaOsCnGrandes.Graves, RocolaOsCnGrandes.Agudos, RocolaOsCnGrandes.CorteG, RocolaOsCnGrandes.CorteM);
            V4(g, "uGe", RocolaOsCnGrandes.Genero); V4(g, "uPo", RocolaOsCnGrandes.Portada);
            GL.BindBuffer(GL.ARRAY_BUFFER, vboGr);
            GL.VertexAttribPointer(0, 4, GL.FLOAT, 0, 16, IntPtr.Zero);
            GL.DrawArrays(GlMas.POINTS, 0, nGrandes);
            GL.BindBuffer(GL.ARRAY_BUFFER, 0);
        }
        private static void Cuadrito(float* q, float x0, float y0, float x1, float y1)
        {
            q[0] = x0; q[1] = y0; q[2] = x1; q[3] = y0; q[4] = x1; q[5] = y1;
            q[6] = x0; q[7] = y0; q[8] = x1; q[9] = y1; q[10] = x0; q[11] = y1;
        }
    }
}
#endif
