// EL MOTOR DE LA TARJETA DEL CIELO NUEVO (la 59, maqueta «El cielo vivo»). Pinta, dentro del cuadro y en lugar del cielo de antes:
//   a) las nubes (FN) en su imagen, UNA franja por cuadro, mezclada con lo que habia; b) los rayos entre ellas (FG), 1 de cada 8 cuadros;
//   c) todo junto (FC) a la mitad de la pantalla en 4 franjas, con los numeros congelados al empezar la vuelta: al acabar hay imagen nueva y la
//      pantalla mezcla la de antes y la nueva segun lo que va (un dibujo opaco, con los huecos de las portadas); d) la luna a resolucion entera,
//   e) las estrellas como puntos y f) el relampago al momento. La cuesta de cada cuadro es siempre la misma.
// Los programas se compilan y las texturas se suben de uno en uno, sin atorar; mientras tanto (al prender) se ve un degradado del color de la hora
// que se funde en el cielo nuevo, nunca el de antes (primero solo lo que ese cuadro necesita; los demas programas, ya con el cielo puesto). El que tarda en
// compilar deja despues cuadros libres, para que no haya varios lentos seguidos (con la memoria de Mesa ya hecha no tarda, y no se espera). Si la tarjeta no puede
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
    internal static unsafe partial class RocolaOsCnMotor
    {
        // lo que le da el panel en cada cuadro
        internal struct Dado
        {
            internal uint Fondo; internal int W, H;                     // el fondo (framebuffer) y su medida
            internal Tarjeta.Vtx[] Trozos; internal int Vertices;       // la pantalla menos las portadas
            internal uint LunaTex; internal float LunaU, LunaV, LunaEscala, Oro;
            internal int Modo, Relevo; internal float Dt;
            internal float Base;   // (uv desde abajo) por debajo van las letras sin vidrio: el cielo se oscurece; -1 nada
            internal float Dia0;   // cuanto es de dia (0 a 1), para el degradado del arranque
            internal bool EnVivo;  // se viene del estilo anterior con la rocola andando: sin degradado (el anterior se sigue viendo hasta que este lista)
            internal System.Numerics.Vector4 Letreros; internal float LetrerosK;   // la caja de los letreros de la atraccion (0 a 1, y desde arriba) y cuanto se ven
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
        private const int Normales = 8, NVariantes = Normales + 2;   // (las dos ultimas, la noche cerrada sin agua y con ella)
        private static readonly Prog[] progN = new Prog[3], progC = new Prog[NVariantes];
        private static Prog progG, progE, progEstira, progRayo, progLuna, progGr, progSola, progLetras;
        private static int compilados;                 // cuantos van (uno por cuadro)
        private static bool sinCerrada;                // los de la noche cerrada no compilan aqui: no se vuelve a probar
        private static bool sinLetras;                 // ni el de estirar con letras: ese cielo se estira entero con el programa completo
        internal const int Programas = 3 + NVariantes + 8;
        private static uint vboGr;
        private static int nGrandes, nCatalogo;
        private static readonly uint[] vboPat = new uint[2];   // (la 67) las escogidas del patron de ahora y del de antes
        private static uint texF, texD, texM, texRz, texVL, vboE, texGr, fboGr;
        private static readonly uint[] texN = new uint[2], fboN = new uint[2];   // la imagen de nubes que se ve (iN) y la que se esta pintando
        private static readonly uint[] texB = new uint[4], texC = new uint[3], fboC = new uint[3];
        private static readonly int[] verB = new int[4];
        private static int subidos;                    // texturas fijas subidas (una por cuadro)
        private static int nivelHecho = -1, anchoHecho, altoHecho, cw, ch;
        private static int nEstrellas;
        // la vuelta
        private static int iPrev = -1, iCur = -1, iSig, paso, vuelta = 4, partes = 4, franjas, variante;
        private static int modo;                       // la escena de ahora y cuanto es de dia (la sombra detras de las letras sin vidrio)
        private static float dia;
        private static uint texVieja;                  // lo que se veia: se queda en la pantalla mientras se rehacen las imagenes (cambio de nivel)
        private static bool arrancado;                 // ya se puso el degradado del arranque
        private static bool deArranque;                // lo que se esta fundiendo es ese degradado: la luna y las estrellas entran con el
        private static float mezcla;                   // de la vieja a la nueva (0 a 1)
        // EL HORIZONTE CON QUE SE PINTO cada imagen: si la escena cambio (pared, reposo), se ensenan corridas al de ahora (sin sol doble ni raya)
        private static readonly float[] horC = new float[3];
        private static float horVieja;
        // las nubes: iN la imagen entera que se ve (-1: aun ninguna), hechasN franjas de la que se pinta, vueltaN cuantas van, nuevas desde el ultimo salto,
        // prisa vueltas que faltan de prisa. Los numeros de cada imagen (camara, viento, nubes) se congelan al empezarla y se quedan con ella
        private static int iN = -1, hechasN, vueltaN, nuevas, prisa;
        private static int debeN;       // (la 68) las franjas de nube que llevaria la imagen que se pinta yendo de una en una (ver «las nubes» en Cuadro)
        private static int cieloSombra; // (la 68) la sombra (bits de uAc) con que se pinto la pareja de franjas del cielo
        internal static int Parejas = 2; // (--prueba-cn-franjas) 0: de una en una, como la 67; 1: de dos en dos sin mirar nada; 3: sin repintar la sombra; 4: con las nubes sin la cuenta; 2: lo que va
        private static readonly RocolaOsCnCuadro[] fotoN = { new RocolaOsCnCuadro(), new RocolaOsCnCuadro() };
        private static readonly RocolaOsCnCuadro foto = new RocolaOsCnCuadro();
        private static float* tri;                     // el triangulo que llena la imagen
        private static bool noPuede, probado;
        internal static bool NoPuede { get { return noPuede; } }
        internal static bool Lista { get { return !noPuede && iCur >= 0 && nivelHecho >= 0; } }
        internal static int NivelHecho { get { return nivelHecho; } }
        internal static bool Cubre { get { return Lista || (!noPuede && texVieja != 0); } }   // hay cielo nuevo que ensenar
        internal static bool Asentado { get { return Lista && prisa <= 0 && texVieja == 0; } }   // (la medida: ya no se rehacen las nubes de prisa)
        internal static object Dueno;   // el dispositivo que lo pinta (la ventana de prueba F12 no le suelta lo suyo al cerrarse)
        internal static bool Tiene { get { return compilados > 0 || subidos > 0; } }
        // LOS PROGRAMAS SIN TIRONES SEGUIDOS: tras uno que tardo, cuadros libres (pocos mientras aun no hay cielo; casi un segundo ya con el puesto)
        internal const int LibresAntes = 2, LibresDespues = 45, LibresMax = 1200;
        internal static double LentoMs = 6;            // desde cuanto se nota (las pruebas lo ponen en 0)
        private static int libres, aplazado;           // cuantos cuadros faltan; cuantos se lleva esperando a que dejen de elegir
        internal const int PausaMs = 3000;             // cuanto hace que nadie toca un boton para compilar uno de los que faltan (con 1500 caia justo cuando acaban de leer la lista recien abierta)
        internal static int TocaMax = 15 * LibresMax;  // y si nadie para nunca: cinco minutos (con uno, a quien llevaba un minuto eligiendo le caian todos seguidos; el que de verdad haga falta no espera: Urgente)
        internal static Func<int> TeclaDePrueba;
        private static int TeclaHaceMs() { Func<int> p = TeclaDePrueba; if (p != null) return p(); Form1 r = RocolaOs.LaRocola; return r == null ? int.MaxValue : r.RocolaOsTeclaHaceMs(); }
        internal static bool Compilo;                  // (pruebas) en este cuadro se compilo uno
        internal static bool Completo { get { return compilados >= Programas; } }
        private static float lunaVe;                   // la luna se hornea de fondo: cuando llega, entra suave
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
            for (int i = 0; i < 2; i++) { Borra(ref texN[i]); BorraF(ref fboN[i]); }
            for (int i = 0; i < 3; i++) { Borra(ref texC[i]); BorraF(ref fboC[i]); }
            iPrev = iCur = -1; iSig = 0; paso = franjas = 0; iN = -1; hechasN = vueltaN = nuevas = 0; nivelHecho = -1;
        }
        internal static void Suelta()
        {
            SueltaImagenes(); Borra(ref texVieja); arrancado = false;
            for (int i = 0; i < 3; i++) if (progN[i] != null) { GlMas.DeleteProgram(progN[i].P); progN[i] = null; }
            for (int i = 0; i < NVariantes; i++) if (progC[i] != null) { GlMas.DeleteProgram(progC[i].P); progC[i] = null; }
            foreach (Prog p in new[] { progG, progE, progEstira, progRayo, progLuna, progGr, progSola, progLetras }) if (p != null) GlMas.DeleteProgram(p.P);
            progG = progE = progEstira = progRayo = progLuna = progGr = progSola = progLetras = null; compilados = 0;
            Borra(ref texF); Borra(ref texD); Borra(ref texM); Borra(ref texRz); Borra(ref texVL); Borra(ref texGr); BorraF(ref fboGr);
            for (int i = 0; i < 4; i++) { Borra(ref texB[i]); verB[i] = 0; }
            if (vboE != 0) { uint b = vboE; GlMas.DeleteBuffers(1, &b); vboE = 0; }
            if (vboGr != 0) { uint b = vboGr; GlMas.DeleteBuffers(1, &b); vboGr = 0; }
            for (int i = 0; i < 2; i++) if (vboPat[i] != 0) { uint b = vboPat[i]; GlMas.DeleteBuffers(1, &b); vboPat[i] = 0; }
            RocolaOsCnPatron.Olvida(); RocolaOsCnLista.Suelta();
            subidos = 0; libres = aplazado = 0; lunaVe = 0f;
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
            string[] nom = { "uA", "uB", "uC", "uE", "uN", "uGr", "uM", "uVL", "uF", "uD", "uP", "uQ", "uLT", "uRz" };
            int[] uni = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1, 2, 11 };
            for (int i = 0; i < nom.Length; i++) { int l = GL.GetUniformLocation(p, nom[i]); if (l >= 0) GL.Uniform1i(l, uni[i]); }
            return r;
        }
        // el programa i, ya compilado?
        private static bool Hay(int i)
        {
            if (i < 3) return progN[i] != null;
            if (i < 3 + NVariantes) return progC[i - 3] != null || sinCerrada && i >= 3 + Normales;
            switch (i - 3 - NVariantes) { case 0: return progG != null; case 1: return progE != null; case 2: return progEstira != null; case 3: return progRayo != null; case 5: return progGr != null; case 6: return progSola != null; case 7: return progLetras != null || sinLetras; default: return progLuna != null; }
        }
        // el que hace falta para ensenar el cielo (-1: ya estan); luego los demas
        private static int Urgente(int nivel, int v)
        {
            if (!Hay(nivel)) return nivel;
            if (v >= 0 && !Hay(3 + v)) return 3 + v;
            for (int k = 3 + NVariantes; k < Programas; k++) if (!Hay(k)) return k;
            return -1;
        }
        // lo que queda por compilar con el cielo ya puesto: primero lo que se puede ver en seguida (la noche cerrada y el agua del reposo), luego lo demas
        private static int Falta(int v)
        {
            if (v >= 0)
            {
                bool cerrada = (v & 3) == 3; int agua = v >> 2;
                if (cerrada && !Hay(3 + Normales + agua)) return 3 + Normales + agua;
                if (!Hay(3 + (v ^ 4))) return 3 + (v ^ 4);
                if (cerrada && !Hay(3 + Normales + 1 - agua)) return 3 + Normales + 1 - agua;
            }
            for (int k = 0; k < Programas; k++) if (!Hay(k)) return k;
            return -1;
        }
        private static void CompilaUno(int i)
        {
            if (Hay(i)) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Prog p;
            if (i < 3) p = progN[i] = Enlaza("nubes " + i, RocolaOsCnGlsl.VsImagen, RocolaOsCnGlsl.Fn(Niveles[i].Pasos, Niveles[i].Luces));
            else if (i < 3 + NVariantes) { int v = i - 3; p = progC[v] = Enlaza("cielo " + v, RocolaOsCnGlsl.VsImagen, v < Normales ? RocolaOsCnGlsl.Fc((v & 1) != 0, (v & 2) != 0, (v & 4) != 0) : RocolaOsCnGlsl.Fc(true, true, v > Normales, true)); }
            else switch (i - 3 - NVariantes)
            {
                case 0: p = progG = Enlaza("rayos", RocolaOsCnGlsl.VsImagen, RocolaOsCnGlsl.Fg()); break;
                case 1: p = progE = Enlaza("estrellas", RocolaOsCnGlsl.VsEstrellas, RocolaOsCnGlsl.FsEstrellas); break;
                case 2: p = progEstira = Enlaza("estirar", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsEstira); break;
                case 3: p = progRayo = Enlaza("relampago", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsRayo); break;
                case 5: p = progGr = Enlaza("grandes", RocolaOsCnGlsl.VsGrandes, RocolaOsCnGlsl.FsGrandes); break;
                case 6: p = progSola = Enlaza("estirar sola", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsEstiraSola); break;
                case 7: p = progLetras = Enlaza("estirar con letras", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsEstiraLetras); break;
                default: p = progLuna = Enlaza("luna", RocolaOsCnGlsl.VsPantalla, RocolaOsCnGlsl.FsLuna); break;
            }
            if (p == null && i >= 3 + Normales && i < 3 + NVariantes) { sinCerrada = true; return; }   // (los de la noche cerrada solo ahorran: sin ellos, el de siempre)
            if (p == null && i == 3 + NVariantes + 7) { sinLetras = true; return; }   // (ese tambien: sin el, Pantalla estira todo con el completo)
            if (p == null) { Falla("un sombreador no compila"); return; }
            Calienta(p);
            compilados++; Compilo = true;
            if (System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds >= LentoMs) libres = iCur >= 0 ? LibresDespues : LibresAntes;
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
                    nGrandes = d.Grandes.Length / 4; nCatalogo = d.Catalogo; RocolaOsCnGrandes.Olvida(); RocolaOsCnPatron.Olvida();
                    for (int i = 0; i < 2; i++) { uint q; GL.GenBuffers(1, &q); vboPat[i] = q; GL.BindBuffer(GL.ARRAY_BUFFER, q); GL.BufferData(GL.ARRAY_BUFFER, (IntPtr)(RocolaOsCnPatron.Tope * 16), null, GlMas.DYNAMIC_DRAW); }
                    GL.BindBuffer(GL.ARRAY_BUFFER, 0); RocolaOsCnLista.Nace(d.Todas, d.Catalogo);
                    break;
                default:
                    if (!Imagen(160, 128, out texGr, out fboGr)) { Falla("no se crea una imagen"); return; }
                    fixed (byte* p = d.Rizo) texRz = Textura2D(d.MapaW, d.MapaH, (int)GL.RGBA, GL.RGBA, GL.UNSIGNED_BYTE, p, GlMas.REPEAT, GlMas.REPEAT, true);
                    break;
            }
            if (GlMas.GetError() != 0) { Falla("no se crea una textura"); return; }
            subidos++;
        }

        private const int MirroredRepeat = 0x8370;
        // la luna y las nubes: (su radio, 0 sin luna; cuanto es cielo nublado: 0 pocas nubes, 1 nublado)
        private static void LunaNubes(Prog p, RocolaOsCnCuadro c)
        {
            float k = Math.Max(0f, Math.Min(1f, (c.Nube[0] - .6f) / .5f));
            GL.Uniform2f(p.U("uCm"), c.Fa[2] > .01f ? c.LunaTapa : 0f, k * k * (3f - 2f * k));
        }
        private static bool ImagenesDe(int nivel, int w, int h, RocolaOsCnDatos d)
        {
            if (iCur >= 0) { Borra(ref texVieja); horVieja = horC[iCur]; texVieja = texC[iCur]; texC[iCur] = 0; mezcla = 0; }   // (lo que se ve no se suelta todavia)
            SueltaImagenes();
            GL.ActiveTexture(GL.TEXTURE0 + 10);
            while (GlMas.GetError() != 0) { }
            Nivel v = Niveles[nivel];
            cw = Math.Max(16, w / v.Div); ch = Math.Max(16, h / v.Div);
            bool ok = Imagen(v.Nw, v.Nh, out texN[0], out fboN[0]) && Imagen(v.Nw, v.Nh, out texN[1], out fboN[1]);
            // (las nubes se corren con el viento: fuera de su orilla siguen en espejo, no la ultima columna estirada)
            for (int i = 0; i < 2 && ok; i++) { GL.BindTexture(GL.TEXTURE_2D, texN[i]); GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_S, MirroredRepeat); GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_T, MirroredRepeat); }
            for (int i = 0; i < 3 && ok; i++) ok = Imagen(cw, ch, out texC[i], out fboC[i]);
            Borra(ref texVL);
            byte[] vl = d.Lactea;
            fixed (byte* p = vl) texVL = Textura2D(d.LacteaW, d.LacteaH, (int)GL.RGBA, GL.RGBA, GL.UNSIGNED_BYTE, p, GlMas.REPEAT, GL.CLAMP_TO_EDGE, false);
            nEstrellas = nivel == 0 ? (d.Catalogo + d.Todas) / 2 : d.Todas;   // (el ligero: la mitad del polvo, en puntos; horneado en la imagen salia en manchas)
            if (!ok || GlMas.GetError() != 0) { Falla("no se crean las imagenes"); return false; }
            nivelHecho = nivel; anchoHecho = w; altoHecho = h; prisa = 1;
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
        // UNA IMAGEN A MEDIAS NUNCA SE VE: se pinta por franjas en la otra imagen, con los numeros congelados al empezarla, y solo entera pasa a ser la que se
        // ve (al empezar la vuelta del cielo). Cada franja se promedia con la imagen anterior CORRIDA a donde el viento y la camara la llevan ahora: asi el
        // promedio quita el grano y no embarra, vaya la rocola a 60 cuadros o a 5
        private static void Nubes(RocolaOsCnCuadro ahora, int cuantas)
        {
            Nivel v = Niveles[nivelHecho];
            int en = iN == 0 ? 1 : 0;
            RocolaOsCnCuadro c = fotoN[en];
            if (hechasN == 0)
            {
                Copia(ahora.Cam, c.Cam); c.Cam[0] *= MargenNube; c.Cam[1] *= MargenNube;   // (mas ancha que la pantalla: el viento no la saca de su orilla)
                Copia(ahora.Vi, c.Vi); Copia(ahora.Nube, c.Nube); Copia(ahora.Astro, c.Astro); Copia(ahora.LuzNube, c.LuzNube); c.T = ahora.T;
            }
            GL.BindFramebuffer(GL.FRAMEBUFFER, fboN[en]); GL.Viewport(0, 0, v.Nw, v.Nh);
            if (c.Nube[0] < .02f) { GL.ClearColor(0, 0, 0, 0); GL.Clear(GL.COLOR_BUFFER_BIT); hechasN = v.Fr; return; }
            Prog p = progN[nivelHecho];
            GL.UseProgram(p.P);
            Camara(p, c); V3(p, "uSol", c.Astro); V3(p, "uLa", c.LuzNube); V4(p, "uCl", c.Nube); GL.Uniform2f(p.U("uVi"), c.Vi[0], c.Vi[1]);
            GL.Uniform1f(p.U("uMo"), (float)(c.T * .012 % 4096));
            GL.Uniform1f(p.U("uJ"), (float)(vueltaN * .61803 % 1)); GL.Uniform1f(p.U("uTo"), TopeNube(c.Nube[0], c.Nube[1]));
            GL.Uniform1f(p.U("uAl"), iN < 0 || nuevas == 0 ? 1f : Math.Max(NubeNueva, 1f / (nuevas + 1)));
            Corrida(p, c);
            GL.Enable(GL.SCISSOR_TEST);
            int alto = (v.Nh + v.Fr - 1) / v.Fr;
            for (int i = 0; i < cuantas && hechasN < v.Fr; i++)
            {
                // (el paso sin divisores comunes con Fr, para que salgan todas las franjas: con 14, 7 solo daba la 0 y la 7)
                int f = (hechasN * (v.Fr % 7 == 0 ? 5 : 7)) % v.Fr;
                Vistas |= 1 << f;
                GL.Scissor(0, f * alto, v.Nw, alto);
                Llena(); hechasN++; FranjasNube++;
            }
            GL.Disable(GL.SCISSOR_TEST);
        }
        // (la 67) LO MAS ALTO QUE LLEGA UNA NUBE, en partes del espesor, con esa cantidad de nube: las cuentas de «dens» con lo mas que puede dar el mapa (r y b
        // en 1). De ahi para arriba «dens» da cero justo. Con el cielo despejado o pocas nubes es de la mitad para abajo; con mucha nube pasa de 1 (no corta)
        internal static bool NubeCorta = true;   // (las pruebas: sin cortar)
        internal static float TopeNube(float cu, float es)
        {
            if (!NubeCorta) return 9f;
            float k = Math.Max(0f, Math.Min(1f, cu / (.36f + (.5f - .36f) * es))), f = .26f + .74f * (k * k * .6f + k * .4f);
            return f + (1f - f) * es + .58f * (.10f + .24f * es) + .004f;
        }
        private const float MargenNube = 1.08f;
        private const float NubeNueva = .3f;   // cuanto pesa la vuelta nueva en el promedio
        // de donde sale ahora cada punto de la imagen de nubes que se ve: su camara y lo que ha soplado el viento desde entonces
        private static void Corrida(Prog p, RocolaOsCnCuadro c)
        {
            RocolaOsCnCuadro n = iN < 0 ? c : fotoN[iN];
            V4(p, "uCv", n.Cam);
            GlMas.Uniform3f(p.U("uDv"), c.Vi[0] - n.Vi[0], c.Vi[1] - n.Vi[1], 1f / (c.Nube[3] + .3f * c.Nube[2]));
        }
        // la imagen terminada pasa a ser la que se ve (solo al empezar una vuelta del cielo: sus franjas usan todas la misma)
        private static void EstrenaNubes()
        {
            if (hechasN < Niveles[nivelHecho].Fr) return;
            iN = iN == 0 ? 1 : 0; hechasN = 0; vueltaN++; nuevas++; if (prisa > 0) prisa--;
            Ata(4, GL.TEXTURE_2D, texN[iN]);
        }
        private static void Rayos(RocolaOsCnCuadro c)
        {
            GL.BindFramebuffer(GL.FRAMEBUFFER, fboGr); GL.Viewport(0, 0, 160, 128);
            GL.UseProgram(progG.P); Camara(progG, c); Corrida(progG, c);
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
            f.Fase = c.Fase; f.RayoX = c.RayoX; f.RayoY = c.RayoY; f.Lluvia = c.Lluvia; f.Blanco = c.Blanco; f.Ritmo = c.Ritmo; f.T = c.T; f.Horizonte = c.Horizonte; f.LunaTapa = c.LunaTapa; Copia(c.Nube, f.Nube); f.Calma = c.Calma;
            variante = Variante(f.Ex[1], f.Fa[2], f.W[3], f.Fa[1], f.Horizonte);
            // (toda la vuelta con el mismo programa; si el de la noche cerrada aun no se compila, el de siempre: la imagen es la misma)
            if (Cerrada(c, f) && progC[Normales + (variante >> 2)] != null) variante = Normales + (variante >> 2);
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
        private static int Variante(float noche, float luna, float tapado, float agua, float hor) { return (noche > .002f || luna > .002f ? 1 : 0) | (tapado < .97f ? 2 : 0) | (agua > 0 && hor > .002f ? 4 : 0); }
        // LA NOCHE CERRADA: con las bovedas del sol en cero y su luz y la del aire en cero justo, nada de lo del sol se nota: va el programa que no lo calcula
        private static bool Cerrada(RocolaOsCnCuadro c, RocolaOsCnCuadro f) { return (variante & 3) == 3 && c.SinSol && f.Sol[1] < -.25f && Cero(f.TS) && Cero(f.CS) && Cero(f.Az) && Cero(f.Ah); }
        private static bool Cero(float[] v) { return v[0] == 0f && v[1] == 0f && v[2] == 0f; }
        private static void Copia(float[] de, float[] a) { Array.Copy(de, a, de.Length); }
        private static float Sombra() { return modo == 4 ? dia : modo == 1 ? -dia : 0f; }
        internal static int SombraOtra;   // (--prueba-cn-franjas) franjas repintadas por cambiar la sombra
        // (la 68) cuantas franjas de nube pintar en este cuadro. `van`: las que pintaria la 67; `debe`: las que llevaria. La primera de una imagen (que
        // congela sus numeros) y la ultima (que la deja lista para estrenar) van en el mismo cuadro que en la 67; entre medias, sin prisa, de dos en dos
        internal static int CuantasNubes(int hechas, ref int debe, int van, bool parejas, int paso, int fr)
        {
            debe = Math.Min(fr, (hechas == 0 ? 0 : debe) + van);
            return parejas && van == 1 && (paso & 1) == 0 && hechas > 0 && debe < fr ? 0 : debe - hechas;
        }
        private static void Todo(int franja, int cuantas = 1)   // (`cuantas` de las `partes` franjas del cielo entero, seguidas)
        {
            RocolaOsCnCuadro c = foto;
            CompilaUno(3 + variante);
            Prog p = progC[variante];
            if (p == null) return;
            for (int i = 0; i < 4; i++) Ata(i, GL.TEXTURE_2D, texB[i]);
            GL.BindFramebuffer(GL.FRAMEBUFFER, fboC[iSig]); GL.Viewport(0, 0, cw, ch);
            GL.UseProgram(p.P);
            Camara(p, c); Corrida(p, c); V3(p, "uSol", c.Sol); V3(p, "uLun", c.Luna); V3(p, "uTS", c.TS); V3(p, "uTL", c.TL); V3(p, "uCS", c.CS); V3(p, "uCL", c.CL);
            V3(p, "uAz", c.Az); V3(p, "uAh", c.Ah); GlMas.Uniform3f(p.U("uAc"), Sombra(), c.Lluvia, c.Blanco); V4(p, "uEx", c.Ex); V4(p, "uW", c.W);
            GlMas.Uniform4f(p.U("uRa"), c.Ritmo, c.RayoX, c.RayoY, c.Fase);
            M3(p, "uEq", c.Eq);
            fixed (float* m = c.Musica) GlMas.Uniform4fv(p.U("uMu"), 3, m);
            V4(p, "uNa", c.GasA); V4(p, "uNb", c.GasB);
            GL.Uniform2f(p.U("uAs"), c.SolXy[0], c.SolXy[1]); GL.Uniform2f(p.U("uAl"), c.LunaXy[0], c.LunaXy[1]); GL.Uniform2f(p.U("uVi"), c.Vi[0], c.Vi[1]);
            V4(p, "uFa", c.Fa); LunaNubes(p, c);
            GlMas.Uniform4f(p.U("uCq"), c.Calma, RocolaOsCielo.CuerpoDe(c.Calma), RocolaOsCnCalma.Fina(c.Calma), RocolaOsCnCalma.Cuanto(c.Calma));
            GL.Uniform1f(p.U("uT"), (float)(c.T % 10000));   // (10000: todos los movimientos repiten sin salto)
            GL.Uniform1f(p.U("uHo"), c.Horizonte); GL.Uniform1f(p.U("uAsp"), anchoHecho / (float)altoHecho);
            int alto = (ch + partes - 1) / partes;
            GL.Enable(GL.SCISSOR_TEST);
            for (int i = 0; i < cuantas; i++) { GL.Scissor(0, (franja + i) * alto, cw, alto); Llena(); FranjasC++; }
            GL.Disable(GL.SCISSOR_TEST);
        }

        // la tarjeta puede? (una vez)
        private static bool Sirve()
        {
            if (probado) return !noPuede;
            probado = true;
            string v = GL.Texto(GL.VERSION);   // «OpenGL ES 3.1 Mesa ...»
            int i = v.IndexOf("ES ", StringComparison.Ordinal);
            if (i < 0 || v.Length < i + 4 || v[i + 3] < '3') { Falla("OpenGL «" + v + "», hace falta ES 3.0"); return false; }
            return true;
        }

        // ------------------------------------------------------------ EL CUADRO
        // Devuelve true si pinto el cielo en el fondo (si no, sigue el de antes). quiere: el nivel (0 ligero, 1 medio, 2 alto); pinta: si ya toca ensenarlo
        internal static bool Cuadro(in Dado d, int quiere, bool pinta)
        {
            if (noPuede) return false;
            FranjasNube = FranjasC = 0; Compilo = false;
            if (quiere < 0) { Suelta(); return false; }   // (la medida dijo «el de antes»: se suelta todo)
            if (!Sirve()) return false;
            if (!arrancado)
            {
                CompilaUno(3 + NVariantes + 2);   // (el de estirar: con el se ensena el degradado)
                if (noPuede) return false;
                arrancado = true; if (!d.EnVivo) Degradado(d.Dia0);
            }
            RocolaOsCnDatos datos = RocolaOsCnDatos.Listos;
            if (datos == null) { RocolaOsCnDatos.Pide(); if (RocolaOsCnDatos.Fallo) Falla("no abren los datos"); return noPuede ? false : Vieja(d, pinta); }
            // (mientras falte algo, un paso por cuadro; solo lo que hace falta)
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            int v0 = c.Listo ? Variante(c.Ex[1], c.Fa[2], c.W[3], c.Fa[1], c.Horizonte) : -1;
            int falta1 = Urgente(quiere, v0);
            if (iCur < 0 && libres > 0 && (falta1 >= 0 || subidos < 5)) { libres--; return Vieja(d, pinta); }   // (el de antes tardo: este cuadro, libre)
            // (ya con el cielo puesto, el que haga falta -la vuelta que viene, otro detalle- se compila y el cuadro se pinta igual)
            if (falta1 >= 0) { CompilaUno(falta1); if (noPuede) return false; if (iCur < 0) return Vieja(d, pinta); }
            if (subidos < 5) { SubeUno(datos); return noPuede ? false : Vieja(d, pinta); }
            if (!c.Listo) return Vieja(d, pinta);
            if (nivelHecho != quiere || anchoHecho != d.W || altoHecho != d.H)
            {
                if (anchoHecho > 0 && (anchoHecho != d.W || altoHecho != d.H)) { SueltaImagenes(); Borra(ref texVieja); }
                if (!ImagenesDe(quiere, d.W, d.H, datos) || texVieja == 0) return false;
            }
            modo = d.Modo; dia = RocolaOsCn.Luz.Hay ? RocolaOsCn.Luz.Dia : 0f;
            if (c.Salto) { prisa = 3; nuevas = 0; hechasN = 0; }   // (la hora o el clima saltaron: la imagen empieza otra vez, sin promediar con lo de antes)
            // las texturas, cada una en su unidad
            Ata(4, GL.TEXTURE_2D, texN[iN < 0 ? 0 : iN]); Ata(5, GL.TEXTURE_2D, texGr); Ata(6, GL.TEXTURE_2D, texM); Ata(11, GL.TEXTURE_2D, texRz); Ata(7, GL.TEXTURE_2D, texVL);
            Ata(8, GlMas.TEXTURE_3D, texF); Ata(9, GlMas.TEXTURE_3D, texD);
            GL.EnableVertexAttribArray(0);
            GL.Disable(GL.BLEND); GL.Disable(GL.SCISSOR_TEST);
            GlMas.ColorMask(1, 1, 1, 1);
            // a) las nubes
            // (la primera, dos franjas por cuadro; de prisa tras un salto, o si la camara subio y arriba falta nube: cuatro; si no, una. Acabada, espera a que la estrenen)
            bool falta = iN >= 0 && c.Cam[2] > fotoN[iN].Cam[2] + .02f;
            // (la 68) Cambiar de imagen y de programa cuesta mas que la franja: con el cielo ya puesto, en vez de una franja de nube en cada cuadro van DOS en
            // los pasos impares de la vuelta y, con la vuelta de 4, DOS del cielo en los pares. La imagen que se ensena es la misma en todos los cuadros: las
            // nubes se estrenan en el mismo (el numero de franjas es par) y la del cielo no se ensena hasta estar entera. La primera (iCur < 0), como siempre.
            // (la 68) Se lleva la cuenta de las que habria pintado una por una: con la camara subiendo o tras un salto se pintan de golpe las que se deban y la
            // imagen se acaba en el MISMO cuadro que antes; y la primera franja de cada imagen (que congela sus numeros) va en el cuadro de siempre.
            bool parejas = iCur >= 0 && (Niveles[nivelHecho].Fr & 1) == 0 && Parejas > 0;
            int van = iN < 0 ? 2 : prisa > 0 || falta ? 4 : 1, fr = Niveles[nivelHecho].Fr;
            if (Parejas == 1 || Parejas == 4) { if (van == 1 && parejas) van = (paso & 1) == 1 ? 2 : 0; if (van > 0 && hechasN < fr) Nubes(c, van); }
            else if (hechasN < fr) { int n = CuantasNubes(hechasN, ref debeN, van, parejas, paso, fr); if (n > 0) Nubes(c, n); }
            if (iN < 0) { EstrenaNubes(); if (iN < 0) return Vieja(d, pinta); }
            // b) los rayos entre las nubes (solo al empezar la vuelta del cielo, como las nubes: a media vuelta partian el resplandor en dos)
            // c) todo junto, repartido en la vuelta
            // (la primera imagen, tambien una franja por cuadro: hasta entonces sigue el cielo de antes. El ligero da la vuelta en 8 y no en 4)
            if (iCur < 0)
            {
                if (franjas == 0) { vuelta = partes = 4; EstrenaNubes(); Rayos(c); Foto(c); horC[iSig] = foto.Horizonte; }
                Todo(franjas++);
                if (noPuede) return false;   // (un sombreador no compilo: ya se solto todo y desde el cuadro que viene pinta el cielo anterior)
                if (franjas < partes) return Vieja(d, pinta);
                iPrev = iCur = iSig; iSig = 1; paso = 0; franjas = 0; Vueltas++;
            }
            else
            {
                if (paso == 0) { vuelta = d.Modo == 2 ? 12 : nivelHecho == 0 ? 8 : 4; partes = Math.Min(8, vuelta); franjas = 0; EstrenaNubes(); if (vuelta >= 8 || (Vueltas & 1) == 0) Rayos(c); Foto(c); horC[iSig] = foto.Horizonte; }
                // (la 68) con la vuelta de 4 las franjas del cielo van de dos en dos en los pasos pares. Lo unico que no esta congelado en la foto es la sombra de
                // las letras (la escena y cuanto es de dia): si cambio entre un paso y el siguiente, la segunda de la pareja se pinta otra vez en su paso,
                // con la de ahora, que es la que la habria usado yendo de una en una
                if (vuelta == 4 && Parejas > 0)
                {
                    if (franjas < partes && (paso & 1) == 0 && (franjas & 1) == 0) { Todo(franjas, 2); franjas += 2; cieloSombra = BitConverter.SingleToInt32Bits(Sombra()); }
                    else if ((Parejas == 2 || Parejas == 4) && (paso & 1) == 1 && paso < partes && franjas == paso + 1 && BitConverter.SingleToInt32Bits(Sombra()) != cieloSombra) { Todo(paso); SombraOtra++; }
                    if (noPuede) return false;
                }
                else if (franjas < partes && paso >= franjas * vuelta / partes) { Todo(franjas++); if (noPuede) return false; }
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
            // (ya con el cielo puesto, los programas que faltan, de uno en uno y espaciados; mientras alguien elige se espera, hasta 20 segundos)
            if (libres > 0) libres--;
            else if (compilados < Programas && prisa <= 0)
            {
                bool ya = v0 >= 0 && (v0 & 3) == 3 && !Hay(3 + Normales + (v0 >> 2));   // (el de la noche cerrada no espera: ahorra trabajo desde ahora)
                // (ni en medio de las teclas: compilar uno tarda uno o varios cuadros y caia justo al mover la eleccion o al abrir un disco. Con una pausa de tres
                // segundos, uno; y si alguien no para de tocar, a los cinco minutos se compilan igual)
                bool toca = TeclaHaceMs() < PausaMs && ++aplazado <= TocaMax;
                int f = !toca && (ya || c.Calma > .99f || ++aplazado > LibresMax) ? Falta(v0) : -1;
                if (f >= 0) { CompilaUno(f); if (noPuede) return false; GL.BindFramebuffer(GL.FRAMEBUFFER, d.Fondo); }
            }
            if (!pinta) return false;
            if (texVieja != 0 && (mezcla += d.Dt / .8f) < 1f) Pantalla(d, texVieja, texC[a], mezcla, horVieja, horC[a], deArranque ? mezcla : 1f);
            else { Borra(ref texVieja); deArranque = false; Pantalla(d, texC[de], texC[a], k, horC[de], horC[a], 1f); }
            return true;
        }
        // AL PRENDER: un degradado del color de la hora (se ve mientras compila y sube) que luego se funde en el cielo
        private static void Degradado(float dia)
        {
            const int n = 32;
            byte* p = stackalloc byte[n * 4];
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f);   // 0 abajo, 1 arriba
                for (int q = 0; q < 3; q++)
                {
                    float noche = q == 0 ? 36 + (8 - 36) * k : q == 1 ? 52 + (14 - 52) * k : 96 + (40 - 96) * k;
                    float hoy = q == 0 ? 150 + (60 - 150) * k : q == 1 ? 178 + (96 - 178) * k : 212 + (156 - 212) * k;
                    p[i * 4 + q] = (byte)(noche + (hoy - noche) * dia);
                }
                p[i * 4 + 3] = 0;   // (la 69) el alfa del cielo es CERO: FsEstiraSola y FsEstiraLetras lo suman
            }
            GL.ActiveTexture(GL.TEXTURE0 + 10);
            texVieja = Textura2D(1, n, (int)GL.RGBA, GL.RGBA, GL.UNSIGNED_BYTE, p, GL.CLAMP_TO_EDGE, GL.CLAMP_TO_EDGE, false);
            horVieja = RocolaOsCn.Cuadro.Horizonte; mezcla = 0; deArranque = true;
        }
        private static bool Vieja(in Dado d, bool pinta)
        {
            if (texVieja == 0 || !pinta) return false;
            GL.EnableVertexAttribArray(0); GL.Disable(GL.BLEND); GL.Disable(GL.SCISSOR_TEST);
            Pantalla(d, texVieja, texVieja, 1f, horVieja, horVieja, deArranque ? 0f : 1f);
            return true;
        }

        internal static bool EstiraEntero;   // (la prueba) toda la pantalla con el programa completo, como antes de la 60
        internal static void EstiraPrueba(in Dado d, float dyDe, float dyA)
        {
            float h = RocolaOsCn.Cuadro.Horizonte; GL.EnableVertexAttribArray(0); GL.Disable(GL.BLEND); GL.Disable(GL.SCISSOR_TEST);
            Pantalla(d, texC[iPrev], texC[iCur], .37f, h - dyDe, h - dyA, 1f);
        }
        private static void Estira(Prog p, in Dado d, float mx, float my, float k, float dyDe, float dyA)
        {
            GL.UseProgram(p.P); GL.Uniform2f(p.U("m"), mx, my); GL.Uniform1f(p.U("uK"), k); GL.Uniform2f(p.U("uDy"), dyDe, dyA);
            if (!ReferenceEquals(p, progSola)) GL.Uniform1f(p.U("uBase"), d.Base);
        }
        // (la 60) las franjas de renglones del estirado (0 arriba): [0, alto) y [bajo, H) con el programa completo (ahi se asoma la orilla de una de las dos
        // vueltas, con dos renglones de sobra), [alto, corte) sin letras sin vidrio debajo y [corte, bajo) con ellas
        internal static void Franjas(int H, float baseY, float dyDe, float dyA, out int alto, out int corte, out int bajo)
        {
            float mas = Math.Max(0f, Math.Max(dyDe, dyA)), menos = Math.Min(0f, Math.Min(dyDe, dyA));
            alto = menos < 0f ? Math.Max(0, Math.Min(H, (int)Math.Ceiling(-menos * H) + 2)) : 0;
            bajo = mas > 0f ? Math.Max(alto, Math.Min(H, (int)Math.Floor(H * (1f - mas)) - 2)) : H;
            corte = Math.Max(alto, Math.Min(bajo, baseY < -.5f ? H : (int)(H * (1f - baseY - .035f)) - 2));
        }
        private static void Pantalla(in Dado d, uint de, uint a, float k, float horDe, float horA, float entra)
        {
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            GL.BindFramebuffer(GL.FRAMEBUFFER, d.Fondo); GL.Viewport(0, 0, d.W, d.H); (Dueno as DispositivoTarjeta)?.RocolaOsHuecoPon();   // (la 68)
            GlMas.ColorMask(1, 1, 1, 0);
            float mx = 2f / d.W, my = 2f / d.H;
            // el cielo estirado, opaco, con los huecos de las portadas
            Ata(0, GL.TEXTURE_2D, de); Ata(1, GL.TEXTURE_2D, a);
            // (la 60) en franjas, cada una con el programa mas corto que da los mismos puntos: el completo, solo donde se asoma una orilla (el horizonte movido)
            float dyDe = c.Horizonte - horDe, dyA = c.Horizonte - horA; int alto1, corte, bajo;
            if (progSola != null && progLetras != null && !EstiraEntero) Franjas(d.H, d.Base, dyDe, dyA, out alto1, out corte, out bajo); else { alto1 = corte = bajo = 0; }
            fixed (Tarjeta.Vtx* p = d.Trozos)
            {
                GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, sizeof(Tarjeta.Vtx), (IntPtr)p);
                if (d.Vertices > 0)
                {
                    GL.Enable(GL.SCISSOR_TEST);
                    if (alto1 > 0 || bajo < d.H)
                    {
                        Estira(progEstira, d, mx, my, k, dyDe, dyA);
                        if (alto1 > 0) { GL.Scissor(0, 0, d.W, alto1); GL.DrawArrays(GL.TRIANGLES, 0, d.Vertices); }
                        if (bajo < d.H) { GL.Scissor(0, bajo, d.W, d.H - bajo); GL.DrawArrays(GL.TRIANGLES, 0, d.Vertices); }
                    }
                    if (bajo > corte) { Estira(progLetras, d, mx, my, k, dyDe, dyA); GL.Scissor(0, corte, d.W, bajo - corte); GL.DrawArrays(GL.TRIANGLES, 0, d.Vertices); }
                    if (corte > alto1) { Estira(progSola, d, mx, my, k, dyDe, dyA); GL.Scissor(0, alto1, d.W, corte - alto1); GL.DrawArrays(GL.TRIANGLES, 0, d.Vertices); }
                    GL.Disable(GL.SCISSOR_TEST);
                }
            }
            float* q = stackalloc float[12];
            lunaVe = d.LunaTex == 0 ? 0f : Math.Min(1f, lunaVe + d.Dt / .6f);
            // f) el relampago, sin esperar la vuelta (de arriba al horizonte)
            if (c.Rayo > .004f && progRayo != null)
            {
                Cuadrito(q, -.5f, -.5f, d.W - .5f, d.H * (1f - c.Horizonte));
                GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE);
                GL.UseProgram(progRayo.P); GL.Uniform2f(progRayo.U("m"), mx, my);
                GlMas.Uniform4f(progRayo.U("uR"), c.Rayo, c.RayoX, c.RayoY, d.W / (float)d.H);
                GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, 8, (IntPtr)q); GL.DrawArrays(GL.TRIANGLES, 0, 6);
            }
            // d) la luna, a resolucion entera
            if (entra > 0f && c.Fa[2] > .01f && d.LunaTex != 0 && c.LunaTapa > 0 && progLuna != null)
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
                    GlMas.Uniform4f(l.U("uK"), c.Fa[2] * RocolaOsCielo.CuerpoDe(c.Calma) * entra * lunaVe, c.Ex[1], d.LunaU, d.LunaV);
                    GlMas.Uniform3f(l.U("uTint"), 1f, 1f - .2f * d.Oro, 1f - .5f * d.Oro);
                    Camara(l, c); Corrida(l, c); LunaNubes(l, c);
                    GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, 8, (IntPtr)q); GL.DrawArrays(GL.TRIANGLES, 0, 6);
                }
            }
            // e) las estrellas, una por una
            if (entra > 0f && c.Estrellas > .003f && progE != null && vboE != 0)
            {
                GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE);
                Prog e = progE;
                GL.UseProgram(e.P); M3(e, "uIn", c.In); Camara(e, c); Corrida(e, c);
                GL.Uniform1f(e.U("uTop"), modo == 1 ? 1f : 0f); Letreros(e, d); GL.Uniform1f(e.U("uCf"), RocolaOsCnCalma.Fina(c.Calma) * entra); GL.Uniform1f(e.U("uTa"), c.W[3]);
                GlMas.Uniform4f(e.U("uS"), (float)(c.T % 4096), c.Estrellas * (1f + .22f * c.Fa[2]), d.W / 1280f, 1f);   // (con luna se siguen viendo)
                GlMas.Uniform4f(e.U("uAl"), c.LunaXy[0], c.LunaXy[1], c.LunaTapa, d.W / (float)d.H);
                GL.BindBuffer(GL.ARRAY_BUFFER, vboE);
                GL.VertexAttribPointer(0, 4, GL.FLOAT, 0, 16, IntPtr.Zero);
                if (!RocolaOsCnPatron.Encendido) RocolaOsCnLista.Polvo.Pinta(c.In, c.Cam, 0, nEstrellas);
                else LasDelPatron(d, c, e, entra);
                GL.BindBuffer(GL.ARRAY_BUFFER, 0);
                if (RocolaOsCnGrandes.Encendido && progGr != null) { if (RocolaOsCnPatron.Encendido) LasEscogidas(d, c, entra); else LasGrandes(d, c, entra); }
            }
            GL.Disable(GL.BLEND);
        }
        private static void Letreros(Prog p, in Dado d) { GlMas.Uniform4f(p.U("uTx"), d.Letreros.X, d.Letreros.Y, d.Letreros.Z, d.Letreros.W); GL.Uniform1f(p.U("uKx"), d.LetrerosK); }
        // las grandes y medianas, encima de las finas (RocolaOs.Cn59Grandes.cs)
        private static void LasGrandes(in Dado d, RocolaOsCnCuadro c, float entra)
        {
            RocolaOsCnGrandes.Corte(RocolaOsCnDatos.Listos.Grandes, c.In, c.Cam, d.Dt);
            Prog g = progGr;
            GL.UseProgram(g.P); M3(g, "uIn", c.In); Camara(g, c); Corrida(g, c);
            GlMas.Uniform4f(g.U("uS"), (float)(c.T % 4096), c.Estrellas, d.W / 1280f, d.Base);
            GL.Uniform1f(g.U("uTop"), modo == 1 ? 1f : 0f); Letreros(g, d); GL.Uniform1f(g.U("uCf"), c.Calma * entra); GL.Uniform1f(g.U("uTa"), c.W[3]);
            GlMas.Uniform4f(g.U("uAl"), c.LunaXy[0], c.LunaXy[1], c.LunaTapa, d.W / (float)d.H);
            GlMas.Uniform4f(g.U("uMs"), RocolaOsCnGrandes.Graves, RocolaOsCnGrandes.Agudos, RocolaOsCnGrandes.CorteG, RocolaOsCnGrandes.CorteM);
            V4(g, "uGe", RocolaOsCnGrandes.Genero); V4(g, "uPo", RocolaOsCnGrandes.Portada);
            GL.BindBuffer(GL.ARRAY_BUFFER, vboGr);
            GL.VertexAttribPointer(0, 4, GL.FLOAT, 0, 16, IntPtr.Zero);
            GL.DrawArrays(GlMas.POINTS, 0, nGrandes);
            GL.BindBuffer(GL.ARRAY_BUFFER, 0);
        }
        // (la 67) el polvo en su sitio; las del catalogo, con el giro de este minuto (y las de antes mientras se funden)
        private static void LasDelPatron(in Dado d, RocolaOsCnCuadro c, Prog e, float entra)
        {
            RocolaOsCnLista.Polvo.Pinta(c.In, c.Cam, nCatalogo, nEstrellas);   // (solo las que quedan a la vista: RocolaOs.Cn67Lista.cs)
            RocolaOsCnPatron.Relevo = d.Relevo;
            RocolaOsCnPatron.Paso(RocolaOsCnDatos.Listos.Grandes, c.In, c.Cam, d.Dt);
            float k = RocolaOsCnPatron.Suave(RocolaOsCnPatron.Va), cf = RocolaOsCnCalma.Fina(c.Calma) * entra;
            if (k < 1f) { M3(e, "uIn", RocolaOsCnPatron.Antes.In); GL.Uniform1f(e.U("uCf"), cf * (1f - k)); RocolaOsCnLista.Catalogo[RocolaOsCnPatron.Antes.Lugar].Pinta(RocolaOsCnPatron.Antes.In, c.Cam, 0, nCatalogo); }
            if (k > 0f) { M3(e, "uIn", RocolaOsCnPatron.Ahora.In); GL.Uniform1f(e.U("uCf"), cf * k); RocolaOsCnLista.Catalogo[RocolaOsCnPatron.Ahora.Lugar].Pinta(RocolaOsCnPatron.Ahora.In, c.Cam, 0, nCatalogo); }
        }
        private static void LasEscogidas(in Dado d, RocolaOsCnCuadro c, float entra)
        {
            Prog g = progGr;
            GL.UseProgram(g.P); Camara(g, c); Corrida(g, c);
            GlMas.Uniform4f(g.U("uS"), (float)(c.T % 4096), c.Estrellas, d.W / 1280f, d.Base);
            GL.Uniform1f(g.U("uTop"), modo == 1 ? 1f : 0f); Letreros(g, d); GL.Uniform1f(g.U("uTa"), c.W[3]);
            GlMas.Uniform4f(g.U("uAl"), c.LunaXy[0], c.LunaXy[1], c.LunaTapa, d.W / (float)d.H);
            GlMas.Uniform4f(g.U("uMs"), RocolaOsCnGrandes.Graves, RocolaOsCnGrandes.Agudos * (float)RocolaOsCnPatron.Pulso, RocolaOsCnPatron.CorteG, RocolaOsCnPatron.CorteM);
            V4(g, "uGe", RocolaOsCnGrandes.Genero); V4(g, "uPo", RocolaOsCnGrandes.Portada);
            float k = RocolaOsCnPatron.Suave(RocolaOsCnPatron.Va);
            if (k < 1f) Escogidas(g, RocolaOsCnPatron.Antes, c.Calma * entra * (1f - k));
            if (k > 0f) Escogidas(g, RocolaOsCnPatron.Ahora, c.Calma * entra * k);
            GL.BindBuffer(GL.ARRAY_BUFFER, 0);
        }
        private static void Escogidas(Prog g, RocolaOsCnPatron.Uno u, float cf)
        {
            if (u.N == 0) return;
            M3(g, "uIn", u.In); GL.Uniform1f(g.U("uCf"), cf);
            GL.BindBuffer(GL.ARRAY_BUFFER, vboPat[u.Lugar]);
            if (u.Subir) { u.Subir = false; fixed (float* p = u.Sale) GL.BufferData(GL.ARRAY_BUFFER, (IntPtr)(RocolaOsCnPatron.Tope * 16), p, GlMas.DYNAMIC_DRAW); }
            GL.VertexAttribPointer(0, 4, GL.FLOAT, 0, 16, IntPtr.Zero);
            GL.DrawArrays(GlMas.POINTS, 0, u.N);
        }
        private static void Cuadrito(float* q, float x0, float y0, float x1, float y1)
        {
            q[0] = x0; q[1] = y0; q[2] = x1; q[3] = y0; q[4] = x1; q[5] = y1;
            q[6] = x0; q[7] = y0; q[8] = x1; q[9] = y1; q[10] = x0; q[11] = y1;
        }
    }
}
#endif
