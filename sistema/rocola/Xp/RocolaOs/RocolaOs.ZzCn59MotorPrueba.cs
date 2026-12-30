// rocola-xp --prueba-cn-motor [carpeta]: el motor de la tarjeta del cielo nuevo, solo, en un contexto de OpenGL sin pantalla. Compila todo, pinta
// 8 horas x 6 climas en los tres niveles sin errores de GL, suelta y rehace, y no pide memoria por cuadro. Con carpeta, deja un PPM por hora.
// Los numeros del cielo se ponen a mano (no depende de las cuentas de RocolaOs.Cn59Calculo.cs). No mira lo que el dispositivo restaura: eso se ve
// en la rocola entera.
#if ROCOLA_GPU
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe partial class RocolaOsCnMotorPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-cn-motor", Prueba); RocolaOsOrdenes.ConHilos("--prueba-cn-fotos", Fotos); }

        // el fondo como se ve en la pantalla (el dispositivo lo guarda con el rojo y el azul cambiados y el renglon de arriba primero)
        private static void Foto(string ruta, int w, int h)
        {
            byte[] p = new byte[w * h * 4], q = new byte[w * h * 3];
            GL.BindFramebuffer(GL.FRAMEBUFFER, fondo);
            fixed (byte* b = p) GL.ReadPixels(0, 0, w, h, GL.RGBA, GL.UNSIGNED_BYTE, b);
            for (int i = 0, k = 0; i < p.Length; i += 4) { q[k++] = p[i + 2]; q[k++] = p[i + 1]; q[k++] = p[i]; }
            using FileStream s = File.Create(ruta);
            s.Write(System.Text.Encoding.ASCII.GetBytes("P6\n" + w + " " + h + "\n255\n")); s.Write(q);
        }

        // --prueba-cn-fotos CARPETA [filtro] [nivel] [cuantas] [66]: el cielo solo (sin pared ni adornos), con las cuentas de verdad, a 1280x1024. Una foto por hora
        // y clima (y mas, corriendo las nubes, con cuantas). filtro: solo las que lo lleven en el nombre («nublado», «12-», «noche»...). Para comparar cambios
        private static int Fotos(string[] a)
        {
            const int w = 1280, h = 1024;
            string carpeta = a.Length > 0 ? a[0] : "."; string filtro = a.Length > 1 ? a[1] : ""; int nivel = a.Length > 2 ? int.Parse(a[2]) : 1, cuantas = a.Length > 3 ? int.Parse(a[3]) : 1;
            Directory.CreateDirectory(carpeta);
            if (a.Length > 4 && a[4] == "66") { RocolaOsCnPatron.Encendido = false; RocolaOsCnPatron.Limpio = 0; }   // (cielo_patron=0 y cielo_limpio=0: sale igual que la 66)
            using FueraDePantalla p = new FueraDePantalla(w, h);
            int id = 0; GL.GetIntegerv(0x8CA6, &id); fondo = (uint)id;
            RocolaOsCnDatos.Pide(); while (RocolaOsCnDatos.Listos == null && !RocolaOsCnDatos.Fallo) Thread.Sleep(20);
            Tarjeta.Vtx[] q = new Tarjeta.Vtx[6]; float x1 = w - .5f, y1 = h - .5f;
            q[0].X = -.5f; q[0].Y = -.5f; q[1].X = x1; q[1].Y = -.5f; q[2].X = x1; q[2].Y = y1;
            q[3].X = -.5f; q[3].Y = -.5f; q[4].X = x1; q[4].Y = y1; q[5].X = -.5f; q[5].Y = y1;
            dado = new RocolaOsCnMotor.Dado { Fondo = fondo, W = w, H = h, Trozos = q, Vertices = 6, LunaTex = 0, LunaU = 1, LunaV = 1, LunaEscala = 1, Modo = 1, Dt = .1f, Base = -1 };
            double ms = 0;
            foreach (int hora in new[] { 7, 9, 12, 15, 17, 18, 20, 23, 3 })
                foreach (string clima in new[] { "despejado", "poco", "medio", "claro", "nublado", "lluvia" })
                {
                    string nombre = (hora >= 19 || hora < 6 ? "noche-" : "dia-") + hora + "-" + clima;
                    if (filtro.Length > 0 && !nombre.Contains(filtro, StringComparison.Ordinal)) continue;
                    RocolaOsCieloReal.Reinicia(); RocolaOsCn.ReiniciaNubes();
                    RocolaOsCieloFoto f = RocolaOsCielo.HazFoto(false);
                    f.Lat = 20.67; f.Lon = -103.35; f.Utc = new DateTime(2026, 12, 24, 6, 30, 0, DateTimeKind.Utc).AddHours(hora);
                    f.DN6 = f.CL2 = f.CL3 = f.CL4 = true; f.ClimaSabido = f.ClimaReal = true; f.Real = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar(clima));
                    var e = new RocolaOsCieloEscena { Ancho = w, Alto = h, Horizonte = 834, Modo = 1, Calma = 1, Dt = .0166 };
                    RocolaOsCnCuadro c = RocolaOsCn.Cuadro; c.Listo = false;
                    for (int k = 0; k < 4000 && !c.Listo; k++) { e.Ms = ms += 16.6; RocolaOsCn.CalculaCon(null, e, f); Thread.Sleep(1); }
                    for (int n = 0; n < cuantas; n++)
                    {
                        for (int k = 0; k < 90; k++) { e.Ms = ms += 16.6; RocolaOsCn.CalculaCon(null, e, f); Cuadro(nivel); }
                        Foto(Path.Combine(carpeta, nombre + (cuantas > 1 ? "-" + n : "") + ".ppm"), w, h);
                        for (int k = 0; k < 4000 && n + 1 < cuantas; k++) { e.Ms = ms += 95; RocolaOsCn.CalculaCon(null, e, f); }
                    }
                    Console.WriteLine("  " + nombre);
                }
            return GlMas.GetError() == 0 ? 0 : 1;
        }

        private static int buenas, malas;
        private static void Ve(bool si, string que) { if (si) buenas++; else malas++; Console.WriteLine((si ? "  bien  " : "  MAL   ") + que); }
        private const int W = 640, H = 512;

        private static void Pon(int hora, int clima)
        {
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            // la altura del sol a las 0, 3, 6, 9, 12, 15, 18 y 21
            float[] alt = { -70, -40, -2, 35, 58, 40, 2, -35 };
            float a = alt[hora], dia = Math.Clamp((a + 6) / 18f, 0, 1), noche = 1 - dia;
            float[] tapa = { 0, .05f, 1, 1, 1, .5f }, nube = { .17f, .44f, 1.28f, 1.5f, 1.36f, .45f };
            c.Cam[0] = 1.05f; c.Cam[1] = .82f; c.Cam[2] = .35f; c.Cam[3] = .3f;
            Tres(c.Sol, .2f, (float)Math.Sin(a * Math.PI / 180), .9f); Tres(c.Luna, -.4f, .45f, .8f); Tres(c.Astro, .2f, .5f, .85f);
            Tres(c.LuzNube, 2 * dia + .05f, 1.9f * dia + .06f, 1.8f * dia + .1f); Tres(c.TS, dia, dia * .93f, dia * .85f); Tres(c.TL, .9f, .9f, .85f);
            Tres(c.CS, dia, dia, dia); Tres(c.CL, .2f, .2f, .25f); Tres(c.Az, .2f * dia, .35f * dia, .7f * dia); Tres(c.Ah, .5f * dia, .55f * dia, .65f * dia);
            c.Ex[0] = 1; c.Ex[1] = noche; c.Ex[2] = 0; c.Ex[3] = .12f;
            c.W[0] = clima == 0 ? .3f : .8f; c.W[1] = clima == 5 ? 1 : 0; c.W[2] = clima >= 3 ? 2.6f : 1; c.W[3] = tapa[clima];
            c.Nube[0] = nube[clima]; c.Nube[1] = clima >= 2 ? .85f : 0; c.Nube[2] = 1.8f; c.Nube[3] = .3f;
            c.Vi[0] = .004f; c.Vi[1] = .001f;
            for (int i = 0; i < 9; i++) c.Eq[i] = c.In[i] = i % 4 == 0 ? 1 : 0;
            c.SolXy[0] = .5f; c.SolXy[1] = .2f + .7f * dia; c.LunaXy[0] = .83f; c.LunaXy[1] = .7f; c.Fa[0] = 1; c.Fa[1] = -1; c.Fa[2] = noche; c.Fa[3] = 0;
            c.Fase = .6f; c.Rayo = clima == 4 && hora % 2 == 0 ? .8f : 0; c.RayoX = .4f; c.RayoY = .8f; c.Lluvia = clima == 3 || clima == 4 ? .8f : 0;
            c.Blanco = 1; c.Estrellas = noche; c.LunaTapa = .05f; c.SolGrados = a; c.T = 100 + hora * 3600; c.Horizonte = .1f; c.Latido = 0;
            for (int i = 0; i < 4; i++)
            {
                if (c.Boveda[i] == null) c.Boveda[i] = new float[RocolaOsCnCuadro.Nx * RocolaOsCnCuadro.Ny * 4];
                float k = i < 2 ? dia : .02f;
                for (int q = 0; q < c.Boveda[i].Length; q += 4) { c.Boveda[i][q] = .08f * k; c.Boveda[i][q + 1] = .16f * k; c.Boveda[i][q + 2] = .36f * k; c.Boveda[i][q + 3] = 1; }
                c.BovedaVer[i]++;
            }
            c.Listo = true; c.Salto = false;
        }
        private static void Tres(float[] v, float a, float b, float c) { v[0] = a; v[1] = b; v[2] = c; }

        private static uint fondo;
        private static RocolaOsCnMotor.Dado dado;
        private static bool Cuadro(int nivel) { bool ok = RocolaOsCnMotor.Cuadro(dado, nivel, true); return ok; }
        private static int Hasta(int nivel)
        {
            for (int i = 1; i <= 400; i++) { if (Cuadro(nivel) && RocolaOsCnMotor.Lista && RocolaOsCnMotor.NivelHecho == nivel) return i; if (RocolaOsCnMotor.NoPuede) break; }
            return -1;
        }
        private static double Luz()
        {
            byte[] p = new byte[W * 4];
            GL.BindFramebuffer(GL.FRAMEBUFFER, fondo);
            double s = 0; int n = 0;
            fixed (byte* q = p)
                for (int y = H / 4; y < H; y += H / 8) { GL.ReadPixels(0, y, W, 1, GL.RGBA, GL.UNSIGNED_BYTE, q); for (int x = 0; x < W * 4; x += 4) { s += (p[x] + p[x + 1] + p[x + 2]) / 3.0; n++; } }
            return s / n / 255;
        }

        private static ulong HuellaDelFondo()
        {
            byte[] p = new byte[W * H * 4]; GL.BindFramebuffer(GL.FRAMEBUFFER, fondo);
            fixed (byte* q = p) GL.ReadPixels(0, 0, W, H, GL.RGBA, GL.UNSIGNED_BYTE, q);
            ulong s = 14695981039346656037; foreach (byte v in p) s = (s ^ v) * 1099511628211; return s;
        }

        // cuantas cosas de la tarjeta hay vivas (texturas, programas, imagenes y listas): para ver que al cambiar y al soltar no queda nada de mas
        [System.Runtime.InteropServices.DllImport("libGLESv2.so.2")] private static extern byte glIsTexture(uint t);
        [System.Runtime.InteropServices.DllImport("libGLESv2.so.2")] private static extern byte glIsProgram(uint t);
        [System.Runtime.InteropServices.DllImport("libGLESv2.so.2")] private static extern byte glIsFramebuffer(uint t);
        [System.Runtime.InteropServices.DllImport("libGLESv2.so.2")] private static extern byte glIsBuffer(uint t);
        private static string Vivas()
        {
            int t = 0, p = 0, fb = 0, b = 0;
            GL.UseProgram(0);   // (un programa borrado vive mientras este puesto)
            for (uint i = 1; i < 2000; i++) { t += glIsTexture(i); p += glIsProgram(i); fb += glIsFramebuffer(i); b += glIsBuffer(i); }
            GlMas.GetError();
            return t + " texturas, " + p + " programas, " + fb + " imagenes, " + b + " listas";
        }

        // la luz de un punto (x, y de 0 a 1, y desde arriba)
        private static double LuzEn(float x, float y)
        {
            byte* p = stackalloc byte[4];
            GL.BindFramebuffer(GL.FRAMEBUFFER, fondo);
            GL.ReadPixels((int)(x * W), (int)(y * H), 1, 1, GL.RGBA, GL.UNSIGNED_BYTE, p);
            return (p[0] + p[1] + p[2]) / 765.0;
        }

        internal static int Prueba(string[] a)
        {
            buenas = malas = 0;
            string carpeta = a.Length > 0 ? a[0] : null;   // (a trae solo lo que va detras de la orden)
            using FueraDePantalla f = new FueraDePantalla(W, H);
            Console.WriteLine("  " + f.Descripcion + ", " + GL.Texto(GL.VERSION));
            int id = 0; GL.GetIntegerv(0x8CA6, &id); fondo = (uint)id;
            RocolaOsCnDatos.Pide();
            Stopwatch r = Stopwatch.StartNew();
            while (RocolaOsCnDatos.Listos == null && !RocolaOsCnDatos.Fallo && r.ElapsedMilliseconds < 60000) Thread.Sleep(20);
            Ve(RocolaOsCnDatos.Listos != null, "los datos abren en " + r.ElapsedMilliseconds + " ms (" + (RocolaOsCnDatos.Listos == null ? 0 : RocolaOsCnDatos.Listos.Todas) + " estrellas)");
            if (RocolaOsCnDatos.Listos == null) return 1;
            {   // el rizo de las nubes: r y b, los del mapa; g y a, los mismos sin cuestas fuertes (de un punto al de al lado, dando la vuelta en las orillas)
                RocolaOsCnDatos t = RocolaOsCnDatos.Listos; int w = t.MapaW, h = t.MapaH, distintos = 0, cr = 0, cb = 0, cuestaMapa = 0; long cambio = 0;
                Stopwatch u = Stopwatch.StartNew(); byte[] z = RocolaOsCnDatos.RizoDe(t.Mapa, w, h); long tardo = u.ElapsedMilliseconds;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y * w + x) * 4, d = (y * w + (x + 1) % w) * 4, v = ((y + 1) % h * w + x) * 4;
                        if (z[i] != t.Mapa[i] || z[i + 2] != t.Mapa[i + 2] || z[i] != t.Rizo[i] || z[i + 1] != t.Rizo[i + 1] || z[i + 2] != t.Rizo[i + 2] || z[i + 3] != t.Rizo[i + 3]) distintos++;
                        cambio += Math.Abs(z[i] - z[i + 1]) + Math.Abs(z[i + 2] - z[i + 3]);
                        cr = Math.Max(cr, Math.Max(Math.Abs(z[i + 1] - z[d + 1]), Math.Abs(z[i + 1] - z[v + 1]))); cb = Math.Max(cb, Math.Max(Math.Abs(z[i + 3] - z[d + 3]), Math.Abs(z[i + 3] - z[v + 3])));
                        cuestaMapa = Math.Max(cuestaMapa, Math.Max(Math.Abs(z[i] - z[d]), Math.Abs(z[i] - z[v])));
                    }
                uint suma = 2166136261; foreach (byte b in z) suma = (suma ^ b) * 16777619;
                Ve(distintos == 0 && cr <= RocolaOsCnDatos.CuestaR && cb <= RocolaOsCnDatos.CuestaB && cuestaMapa > 3 * cr, "el rizo de las nubes no se dobla: cuesta mayor " + cr + " y " + cb + " (la del mapa, " + cuestaMapa + "); cambia " + (cambio / (2.0 * w * h)).ToString("0.0") + " de 255 en promedio, en " + tardo + " ms, huella " + suma.ToString("x8"));
            }
            Tarjeta.Vtx[] q = new Tarjeta.Vtx[6];
            float x1 = W - .5f, y1 = H - .5f;
            q[0].X = -.5f; q[0].Y = -.5f; q[1].X = x1; q[1].Y = -.5f; q[2].X = x1; q[2].Y = y1;
            q[3].X = -.5f; q[3].Y = -.5f; q[4].X = x1; q[4].Y = y1; q[5].X = -.5f; q[5].Y = y1;
            uint luna; byte* blanca = stackalloc byte[4 * 4]; for (int i = 0; i < 16; i++) blanca[i] = 220;
            GL.GenTextures(1, &luna); GL.BindTexture(GL.TEXTURE_2D, luna); GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.RGBA, 2, 2, 0, GL.RGBA, GL.UNSIGNED_BYTE, blanca);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MIN_FILTER, (int)GL.LINEAR);
            dado = new RocolaOsCnMotor.Dado { Fondo = fondo, W = W, H = H, Trozos = q, Vertices = 6, LunaTex = luna, LunaU = 1, LunaV = 1, LunaEscala = 1, Modo = 1, Dt = .016f, Base = -1 };

            Pon(4, 1);
            string sinNada = Vivas();
            r.Restart();
            // al prender: ningun cuadro lento pegado a otro (aqui, como si todos tardaran), y el degradado a la vista desde el primero
            {
                RocolaOsCnMotor.LentoMs = 0; Cuadro(-1);
                int seguidos = 0, peor = 0, hechos = 0, primera = -1, cielo = -1, tarde = 0; double msPeor = 0; int i = 0;
                Stopwatch u = new Stopwatch();
                for (; i < 3000 && hechos < RocolaOsCnMotor.Programas; i++)
                {
                    u.Restart(); bool ok = Cuadro(1); GL.Finish(); double ms = u.Elapsed.TotalMilliseconds;
                    if (ok && primera < 0) primera = i;
                    if (cielo < 0 && RocolaOsCnMotor.Lista) cielo = i;
                    if (RocolaOsCnMotor.Compilo) { hechos++; seguidos++; if (cielo >= 0) tarde++; msPeor = Math.Max(msPeor, ms); } else seguidos = 0;
                    peor = Math.Max(peor, seguidos);
                }
                Ve(peor <= 1 && hechos == RocolaOsCnMotor.Programas, "al prender, " + hechos + " programas en " + i + " cuadros (" + tarde + " ya con el cielo puesto), como mucho " + peor + " seguidos (el que mas tardo, " + msPeor.ToString("0") + " ms)");
                Ve(primera == 0 && cielo > 0, "el degradado se ve desde el primer cuadro y el cielo entra en el " + cielo);
                RocolaOsCnMotor.LentoMs = 6; Cuadro(-1);
                Ve(Vivas() == sinNada, "y se suelta todo");
                r.Restart();
            }
            // (la 60) adelantados mientras se leen las tablas del arranque: despues ningun cuadro compila, el cielo entra antes y se ve igual, punto por punto
            {
                int[] entra = new int[2], compilan = new int[2]; ulong[] huella = new ulong[2];   // (Vueltas a cero: los rayos se pintan una vuelta si y otra no)
                for (int con = 0; con < 2; con++)
                {
                    RocolaOsCnMotor.Vueltas = 0; int van = 0; if (con == 1) { while (RocolaOsCnMotor.Adelanta(1)) van++; Ve(RocolaOsCnMotor.Completo && GlMas.GetError() == 0, "adelantar compila los " + RocolaOsCnMotor.Programas + " programas (en " + (van + 1) + " pasos)"); }
                    int i = 0; for (; i < 600 && !RocolaOsCnMotor.Lista; i++) { Cuadro(1); if (RocolaOsCnMotor.Compilo) compilan[con]++; }
                    entra[con] = i;
                    for (int k = 0; k < 400; k++) { Cuadro(1); if (RocolaOsCnMotor.Compilo) compilan[con]++; if (k == 60 || k == 399) huella[con] = huella[con] * 31 + HuellaDelFondo(); }
                    Cuadro(-1);
                }
                Ve(compilan[1] == 0 && compilan[0] > 0 && entra[1] < entra[0], "adelantados, ningun cuadro compila (sin adelantar, " + compilan[0] + ") y el cielo entra en el " + entra[1] + " (antes, en el " + entra[0] + ")");
                Ve(huella[0] == huella[1], "y se ve igual, punto por punto (" + huella[0].ToString("x16") + " / " + huella[1].ToString("x16") + ")");
                r.Restart();
            }
            // (24-12-2026) los que faltan no se compilan mientras alguien toca los botones (caian al mover la eleccion o al abrir un disco): con una pausa, si; y si
            // nadie para nunca, a los cinco minutos tambien (aqui, al minuto)
            {
                int dedo = 100; RocolaOsCnMotor.TeclaDePrueba = () => dedo;
                int tope = RocolaOsCnMotor.TocaMax; RocolaOsCnMotor.TocaMax = 3 * RocolaOsCnMotor.LibresMax; RocolaOsCnMotor.LentoMs = 0; int i = 0, tocando = 0, conPausa = 0, siempre = -1;
                while (i++ < 3000 && !(Cuadro(0) && RocolaOsCnMotor.Lista && RocolaOsCnMotor.NivelHecho == 0)) { }
                for (i = 0; i < 3 * RocolaOsCnMotor.LibresMax - 100; i++) { Cuadro(0); if (RocolaOsCnMotor.Compilo) tocando++; }
                dedo = RocolaOsCnMotor.PausaMs; for (i = 0; i < 3000 && !RocolaOsCnMotor.Completo; i++) { Cuadro(0); if (RocolaOsCnMotor.Compilo) conPausa++; }
                Ve(tocando == 0 && conPausa > 0 && RocolaOsCnMotor.Completo, "tocando los botones " + (3 * RocolaOsCnMotor.LibresMax - 100) + " cuadros se compilan " + tocando + " de los que faltan; con una pausa, los " + conPausa + " en " + i + " cuadros");
                Cuadro(-1); dedo = 100; i = 0;
                while (i++ < 3000 && !(Cuadro(0) && RocolaOsCnMotor.Lista && RocolaOsCnMotor.NivelHecho == 0)) { }
                for (i = 0; i < 9000 && !RocolaOsCnMotor.Completo; i++) { Cuadro(0); if (RocolaOsCnMotor.Compilo && siempre < 0) siempre = i; }
                Ve(siempre >= 3 * RocolaOsCnMotor.LibresMax - 100 && RocolaOsCnMotor.Completo, "sin parar nunca de tocar: el primero en el cuadro " + siempre + " y todos listos en el " + i);
                RocolaOsCnMotor.TocaMax = tope; RocolaOsCnMotor.TeclaDePrueba = null; RocolaOsCnMotor.LentoMs = 6; Cuadro(-1); r.Restart();
            }
            for (int nivel = 0; nivel < 3; nivel++)
            {
                RocolaOsCnMotor.Vistas = 0;
                int n = Hasta(nivel);
                Ve(n > 0, "nivel " + nivel + ": compila, sube y pinta (a los " + n + " cuadros, " + r.ElapsedMilliseconds + " ms)");
                if (n < 0) { Console.WriteLine("  motivo: " + RocolaOsCnMotor.Motivo); return 1; }
                int errores = 0; double medio = 0, media = 0, sol = 0, lejos = 0;
                for (int clima = 0; clima < 6; clima++)
                    for (int hora = 0; hora < 8; hora++)
                    {
                        Pon(hora, clima);
                        dado.Modo = clima == 5 ? 2 : 1;
                        for (int k = 0; k < (dado.Modo == 2 ? 26 : 18); k++) Cuadro(nivel);
                        if (GlMas.GetError() != 0) errores++;
                        double l = Luz();
                        if (clima == 0 && hora == 4) { medio = l; sol = LuzEn(.5f, .1f); lejos = Math.Max(LuzEn(.04f, .1f), LuzEn(.96f, .1f)); }
                        if (clima == 0 && hora == 0) media = l;
                        if (carpeta != null && nivel == 2 && clima == 1) { Directory.CreateDirectory(carpeta); Foto(Path.Combine(carpeta, "cn-" + (hora * 3) + ".ppm"), W, H); }
                    }
                dado.Modo = 1;
                int fr = nivel == 0 ? 14 : 18;
                Ve(RocolaOsCnMotor.Vistas == (1 << fr) - 1, "nivel " + nivel + ": se pintan las " + fr + " franjas de nubes (bits " + Convert.ToString(RocolaOsCnMotor.Vistas, 2) + ")");
                Ve(errores == 0, "nivel " + nivel + ": 8 horas x 6 climas sin errores de GL (" + errores + " con error)");
                Ve(sol > lejos + .1, "nivel " + nivel + ": el sol es un disco y no una franja de lado a lado (en el sol " + sol.ToString("0.00") + ", a su altura en las orillas " + lejos.ToString("0.00") + ")");
                Ve(medio > media + .1, "nivel " + nivel + ": el mediodia (" + medio.ToString("0.00") + ") sale mas claro que la medianoche (" + media.ToString("0.00") + ")");
            }
            // soltar y rehacer
            RocolaOsCnMotor.Suelta();
            int otra = Hasta(1);
            Ve(otra > 0 && GlMas.GetError() == 0, "soltar todo y rehacer: vuelve a pintar a los " + otra + " cuadros, sin errores");
            // (la 60) el cielo estirado por franjas, cada una con el programa mas corto, contra todo con el completo: los mismos puntos, con el horizonte quieto o
            // moviendose y con letras sin vidrio debajo a varias alturas
            {
                for (int i = 0; i < 3000 && !RocolaOsCnMotor.Completo; i++) Cuadro(1);
                byte[] entero = new byte[W * H * 4], franjas = new byte[W * H * 4]; int casos = 0, distintos = 0; float b0 = dado.Base;
                void Lee(byte[] a, bool todo, float x, float y)
                {
                    RocolaOsCnMotor.EstiraEntero = todo; RocolaOsCnMotor.EstiraPrueba(dado, x, y); GL.BindFramebuffer(GL.FRAMEBUFFER, fondo);
                    fixed (byte* p = a) GL.ReadPixels(0, 0, W, H, GL.RGBA, GL.UNSIGNED_BYTE, p);
                }
                foreach (float b in new[] { -1f, .02f, .13f, .4f })
                    foreach (var (x, y) in new[] { (0f, 0f), (0f, .03f), (-.012f, 0f), (.27f, .21f), (-.4f, -.13f), (.08f, -.07f), (1e-5f, 0f), (.9f, .2f) })
                    { dado.Base = b; Lee(entero, true, x, y); Lee(franjas, false, x, y); casos++; if (!entero.AsSpan().SequenceEqual(franjas)) distintos++; }
                dado.Base = b0; RocolaOsCnMotor.EstiraEntero = false;
                Ve(distintos == 0 && RocolaOsCnMotor.Completo && GlMas.GetError() == 0, "el cielo estirado por franjas da los mismos puntos que entero: " + casos + " casos, " + distintos + " distintos");
            }
            // cambiar de nivel: no se deja de ensenar ni un cuadro (nada de ver el cielo de antes en medio) y la memoria vuelve a ser la misma
            Pon(4, 1);
            for (int i = 0; i < 80 || (i < 3000 && !RocolaOsCnMotor.Completo); i++) Cuadro(1);   // (y con todos los programas ya compilados)
            string en1 = Vivas(); double luz1 = Luz();
            foreach (int nivel in new[] { 2, 0, 1 })
            {
                int huecos = 0, hasta = 0; double peor = 1;
                for (int i = 0; i < 200 && (i < 2 || !RocolaOsCnMotor.Asentado || RocolaOsCnMotor.NivelHecho != nivel); i++, hasta = i)
                {
                    if (!Cuadro(nivel)) huecos++;
                    peor = Math.Min(peor, Luz());
                }
                Ve(huecos == 0 && peor > luz1 * .7 && RocolaOsCnMotor.NivelHecho == nivel && RocolaOsCnMotor.Asentado, "cambio al nivel " + nivel + " en " + hasta + " cuadros: " + huecos + " sin cielo nuevo, lo mas oscuro " + peor.ToString("0.00") + " (antes " + luz1.ToString("0.00") + ")");
            }
            Ve(Vivas() == en1, "ida y vuelta de nivel: en la tarjeta hay lo mismo (" + en1 + " / " + Vivas() + ")");
            Ve(!Cuadro(-1) && !RocolaOsCnMotor.Tiene && Vivas() == sinNada, "estilo anterior: se suelta todo (" + sinNada + " / " + Vivas() + ")");
            Ve(Hasta(1) > 0, "y vuelve el nuevo");
            for (int i = 0; i < 80 || (i < 3000 && !RocolaOsCnMotor.Completo); i++) Cuadro(1);   // (y con todos los programas ya compilados)
            Ve(Vivas() == en1, "ida y vuelta de estilo: en la tarjeta hay lo mismo (" + en1 + " / " + Vivas() + ")");
            // sin memoria por cuadro
            Pon(0, 1);
            for (int i = 0; i < 40; i++) Cuadro(1);
            long pedido = long.MaxValue;   // (dos tandas y vale la menor: algo que se arma una sola vez no es memoria por cuadro)
            for (int v = 0; v < 2; v++)
            {
                long antes = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 120; i++) Cuadro(1);
                pedido = Math.Min(pedido, GC.GetAllocatedBytesForCurrentThread() - antes);
            }
            Ve(pedido == 0, "memoria pedida en 120 cuadros: " + pedido + " bytes");
            int vueltas = RocolaOsCnMotor.Vueltas, franjasN = 0, franjasC = 0, peorC = 0;
            for (int i = 0; i < 120; i++) { Cuadro(1); franjasN += RocolaOsCnMotor.FranjasNube; franjasC += RocolaOsCnMotor.FranjasC; peorC = Math.Max(peorC, RocolaOsCnMotor.FranjasC); }
            Ve(franjasN >= 100 && franjasN <= 120 && franjasC == 120 && peorC == 2, "repartido: en 120 cuadros, " + franjasN + " franjas de nube y " + franjasC + " del cielo entero (como mucho " + peorC + " por cuadro), " + (RocolaOsCnMotor.Vueltas - vueltas) + " imagenes");
            RocolaOsCnMotor.Suelta();
            Ve(GlMas.GetError() == 0, "al soltar, sin errores");
            Console.WriteLine("cn-motor: " + buenas + " bien, " + malas + " mal");
            return malas == 0 ? 0 : 1;
        }
    }
}
#endif
