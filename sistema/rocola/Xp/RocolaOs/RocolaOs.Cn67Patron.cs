// EL PATRON DE ESTRELLAS QUE CAMBIA CADA MINUTO Y EL CIELO MAS LIMPIO CON MUSICA (la 67; el dueno, 29-12-2026: «quiero que regrese el cambio de
// patron de estrellas cada minuto [...] deberia haber pocas grandes, algunas medianas y muchas chicas, y hacer que el cielo se vea más limpio en
// general durante la reproducción de canciones»). Cada minuto las estrellas del catalogo giran a otro lugar del cielo y se funden con las de antes
// (el cielo nunca se queda vacio); el polvo de la Via Lactea no se mueve, que va pegado a ella. Las grandes y las medianas ya no son «las 30 y las
// 105 mas brillantes», que caian amontonadas: de las que quedan a la vista se escogen pocas y separadas, y solo esas se mandan a la tarjeta.
// Clave «cielo_patron» (1 de fabrica; 0: el cielo de la 66, igual). La perilla «patron» de XP dice cada cuanto: un minuto, tres o nunca.
using System;
using System.Runtime.Intrinsics;

namespace Rocola
{
    internal static class RocolaOsCnPatron
    {
        internal const string Clave = "cielo_patron", ClaveLimpio = "cielo_limpio";
        internal static bool Encendido = true;
        internal static int Limpio = 1;                       // con musica: 0 como en la 66, 1 mas limpio, 2 el mas limpio
        internal static int Relevo = 2;                       // la perilla de XP: 2 cada minuto, 1 cada tres, 0 nunca
        internal const int Grandes = 7, Medianas = 24, Tope = Grandes + Medianas;
        internal const double Cruce = 2.5;                    // lo que dura el cambio

        internal sealed class Uno
        {
            internal readonly float[] R = new float[9], In = new float[9];      // el giro (por columnas) y la camara ya girada
            internal readonly float[] De = new float[9]; internal float Cam;    // como estaba el cielo cuando se escogieron, y a que altura miraba la camara
            internal readonly float[] Sale = new float[Tope * 4]; internal int N; internal bool Subir;
            internal readonly int Lugar; internal Uno(int lugar) { Lugar = lugar; }
        }
        internal static Uno Ahora = new Uno(0), Antes = new Uno(1);
        internal static bool Hay; internal static float Va = 1f;                // 1: solo el de ahora
        private static double lleva; private static int vez;
        internal static void Olvida() { Hay = false; Va = 1f; lleva = 0; }

        // un paso por cuadro; true si toca subir las escogidas
        internal static void Paso(float[] estrellas, float[] giro, float[] cam, double dt)
        {
            if (!(dt > 0)) dt = 0; else if (dt > 1) dt = 1;
            lleva += dt;
            // («nunca»: el mismo giro, pero cada diez minutos se vuelven a escoger las que quedan a la vista: el cielo va dando la vuelta)
            double cada = Relevo >= 2 ? 60 : Relevo == 1 ? 180 : 600;
            // (el dia entero sin dibujarlas, o el reloj que se corrige: las escogidas ya no caen en la pantalla. Otras de una vez, sin fundir con las que se fueron)
            if (Hay && Lejos(giro, Ahora.De) > Salto) Hay = false;
            Por(giro, Ahora.R, Ahora.In);
            // (al entrar al reposo el horizonte sube y se salian por arriba tres de las siete, hasta un minuto -o diez, en «nunca»-: ya quieta la camara, se escogen otra vez
            // con el mismo giro. Las finas ni se mueven y las que siguen a la vista tampoco: solo se funden las que faltaban)
            bool otra = Hay && Va >= 1f && lleva < cada - 2 * Cruce && cam[2] == camAntes && cam[2] != Ahora.Cam && Faltan(Ahora, cam); camAntes = cam[2];
            if (!Hay || lleva >= cada || otra)
            {
                Uno v = Antes; Antes = Ahora; Ahora = v;
                if (!otra && (Relevo > 0 || vez == 0)) vez++;
                Giro(Ahora.R, vez); Por(giro, Ahora.R, Ahora.In); Array.Copy(giro, Ahora.De, 9); Ahora.Cam = cam[2];
                Escoge(estrellas, Ahora, cam);
                Va = Hay ? 0f : 1f; Hay = true; if (!otra) lleva = 0;
            }
            if (Va < 1f) { Va = Math.Min(1f, Va + (float)(dt / Cruce)); Por(giro, Antes.R, Antes.In); }
        }
        private static float camAntes = -9f;
        // con la camara de ahora, ya no se ven dos de las grandes o seis de las medianas? (una vez por cada altura en que se queda quieta)
        private static bool Faltan(Uno u, float[] cam)
        {
            u.Cam = cam[2]; int g = 0, m = 0; float x, y;
            for (int i = 0; i < u.N; i++) if (Donde(u.Sale, i, u.In, cam, out x, out y)) { if (u.Sale[i * 4 + 2] < CorteG) g++; else m++; }
            return g < Grandes - 1 || m < Medianas - 5;
        }
        // donde cae la estrella i de una lista (0 a 1, desde abajo) con ese giro: false si no se ve
        internal static bool Donde(float[] e, int i, float[] g, float[] cam, out float x, out float y)
        {
            float ra = e[i * 4], d = e[i * 4 + 1], dx = MathF.Cos(d) * MathF.Cos(ra), dy = MathF.Cos(d) * MathF.Sin(ra), dz = MathF.Sin(d), vy = g[1] * dx + g[4] * dy + g[7] * dz;
            float vx = g[0] * dx + g[3] * dy + g[6] * dz, vz = g[2] * dx + g[5] * dy + g[8] * dz, cz = vz * cam[3] + vy * cam[2]; x = y = 0f; if (vy < .03f || cz < .05f) return false;
            x = vx / cz / cam[0] + .5f; y = (vy * cam[3] - vz * cam[2]) / cz / cam[1] + .5f; return x > 0f && x < 1f && y > 0f && y < 1f;
        }
        internal static float Suave(float k) { return k * k * (3f - 2f * k); }
        // cuanto ha girado el cielo entre dos camaras (la norma de la diferencia: 1,4 por radian). En diez minutos, 0,06; Salto son ocho grados, media hora
        private const float Salto = .2f;
        private static float Lejos(float[] a, float[] b) { float s = 0f; for (int i = 0; i < 9; i++) { float d = a[i] - b[i]; s += d * d; } return MathF.Sqrt(s); }

        // un giro parejo en todas direcciones (cuaternion al azar), siempre el mismo para la misma vez
        internal static void Giro(float[] r, int n)
        {
            ulong s = (ulong)n * 0x9E3779B97F4A7C15UL + 0x1234567UL;
            double Az() { s ^= s >> 30; s *= 0xBF58476D1CE4E5B9UL; s ^= s >> 27; s *= 0x94D049BB133111EBUL; s ^= s >> 31; double v = (s >> 11) / 9007199254740992.0; s += 0x9E3779B97F4A7C15UL; return v; }
            double a = Az(), b = Az() * 2 * Math.PI, c = Az() * 2 * Math.PI, p = Math.Sqrt(1 - a), q = Math.Sqrt(a);
            double x = p * Math.Sin(b), y = p * Math.Cos(b), z = q * Math.Sin(c), w = q * Math.Cos(c);
            r[0] = (float)(1 - 2 * (y * y + z * z)); r[1] = (float)(2 * (x * y + z * w)); r[2] = (float)(2 * (x * z - y * w));
            r[3] = (float)(2 * (x * y - z * w)); r[4] = (float)(1 - 2 * (x * x + z * z)); r[5] = (float)(2 * (y * z + x * w));
            r[6] = (float)(2 * (x * z + y * w)); r[7] = (float)(2 * (y * z - x * w)); r[8] = (float)(1 - 2 * (x * x + y * y));
        }
        internal static void Por(float[] a, float[] b, float[] s)
        {
            for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) s[j * 3 + i] = a[i] * b[j * 3] + a[3 + i] * b[j * 3 + 1] + a[6 + i] * b[j * 3 + 2];
        }

        // ------------------------------------------------------------ las escogidas: de la mas brillante a la menos, y separadas
        private static float[] mags = new float[0], xs, ys; private static int[] quien;
        private static readonly float[] ex = new float[Tope], ey = new float[Tope];
        private static void Escoge(float[] e, Uno u, float[] cam)
        {
            int tope = e.Length / 4, n = 0;
            if (mags.Length < tope) { mags = new float[tope]; xs = new float[tope]; ys = new float[tope]; quien = new int[tope]; }
            float[] g = u.In;
            if (fila.Length < tope) fila = new int[tope];   // (una vez; lo mas que se ha visto a la vista son 268)
            int k = RocolaOsCnRumbos.De(e).AlaVista(g, cam, .03f, .97f, .38f, .97f, fila, xs, ys);
            for (int q = 0; q < k; q++)
            {
                int i = fila[q]; if (e[i * 4] > 6.2832f) continue;
                mags[n] = e[i * 4 + 2]; xs[n] = xs[q] * 1.25f; ys[n] = ys[q]; quien[n] = n; fila[n] = i; n++;   // (la fila de cada una, junto a su lugar)
            }
            new Span<float>(mags, 0, n).Sort(new Span<int>(quien, 0, n), PorMagnitud);
            int ya = 0;
            Toma(e, u, n, ref ya, Grandes, .27f, .50f, .4f, 2.9f);
            Toma(e, u, n, ref ya, Tope, .115f, .38f, 3.55f, 4.15f);
            u.N = ya; u.Subir = true;
        }
        private static int[] fila = new int[1024];
        internal static float[] Prueba(float[] e, float[] giro, float[] cam, out int n) { Uno u = new Uno(0); Array.Copy(giro, u.In, 9); Escoge(e, u, cam); n = u.N; return u.Sale; }   // (--prueba-cielo67)
        private static readonly Comparison<float> PorMagnitud = (p, q) => p.CompareTo(q);
        private static void Toma(float[] e, Uno u, int n, ref int ya, int hasta, float lejos, float suelo, float m0, float m1)
        {
            int desde = ya;
            for (int vuelta = 0; vuelta < 4 && ya < hasta; vuelta++, lejos *= .78f)
                for (int k = 0; k < n && ya < hasta; k++)
                {
                    int q = quien[k]; if (q < 0 || ys[q] < suelo) continue;
                    bool cerca = false;
                    for (int j = 0; j < ya && !cerca; j++) { float dx = ex[j] - xs[q], dy = ey[j] - ys[q]; cerca = dx * dx + dy * dy < lejos * lejos; }
                    if (cerca) continue;
                    ex[ya] = xs[q]; ey[ya] = ys[q]; int i = fila[q] * 4;
                    // su tamano, por su lugar entre las escogidas (el sombreador lo saca de la magnitud)
                    u.Sale[ya * 4] = e[i]; u.Sale[ya * 4 + 1] = e[i + 1]; u.Sale[ya * 4 + 2] = m0 + (m1 - m0) * (ya - desde) / Math.Max(1, hasta - desde - 1); u.Sale[ya * 4 + 3] = e[i + 3];
                    ya++; quien[k] = -1;
                }
        }
        internal const float CorteG = 3.25f, CorteM = 4.5f;

        // ------------------------------------------------------------ mas limpio con musica: cuanto queda de cada cosa (w: cuanto es de la cancion)
        internal static float Musica;                         // lo deja RocolaOsCn.Musica
        // al empezar la cancion «w» sube solo; al acabarse la ultima cae a cero de golpe, y la Via Lactea volvia entera en cuatro cuadros: aqui baja en segundo y medio
        internal static void Suena(double w, double dt) { Musica = (float)Math.Max(Math.Max(0, w), Musica - Math.Max(0, Math.Min(.25, dt)) / 1.5); }
        internal static double Gas { get { return Queda(.45, .18); } }
        internal static double Lactea { get { return Queda(.72, .50); } }
        internal static double Pulso { get { return Queda(.45, .25); } }
        private static double Queda(double uno, double dos) { return Limpio <= 0 ? 1 : 1 + ((Limpio == 1 ? uno : dos) - 1) * Musica; }
    }

    // HACIA DONDE CAE CADA ESTRELLA CANDIDATA (el punto de la esfera de su rumbo y su altura): antes, cuatro o cinco senos por cada una de las 4 000, todas de una vez en
    // el hilo de la pantalla, en el cuadro en que cambiaba el patron. Se hace una vez al leer los datos (hilo de fondo) y aqui solo se gira y se mira si queda a la
    // vista, de cuatro en cuatro, con las mismas cuentas en float y en el mismo orden. (Escoger un patron: de 87 a 18 us aqui, de una vez en un cuadro)
    internal sealed unsafe class RocolaOsCnRumbos
    {
        private float[] de; private float[] x, y, z; private int n;
        private static volatile RocolaOsCnRumbos hecho;
        internal static RocolaOsCnRumbos De(float[] e)
        {
            RocolaOsCnRumbos r = hecho; if (r != null && ReferenceEquals(r.de, e)) return r;
            int n = e.Length / 4, m = RocolaOsCuentas.De4(n); r = new RocolaOsCnRumbos { de = e, n = n, x = new float[m], y = new float[m], z = new float[m] };
            for (int i = 0; i < n; i++) { float ra = e[i * 4], d = e[i * 4 + 1]; r.x[i] = MathF.Cos(d) * MathF.Cos(ra); r.y[i] = MathF.Cos(d) * MathF.Sin(ra); r.z[i] = MathF.Sin(d); }
            hecho = r; return r;
        }
        // las que caen en la pantalla entre x0..x1 y y0..y1: su lugar en la lista y donde quedan. (cual, sx y sy: con lugar para todas)
        internal int AlaVista(float[] g, float[] cam, float x0, float x1, float y0, float y1, int[] cual, float[] sx, float[] sy)
        {
            int k = 0; if (cual.Length < n || sx.Length < n || sy.Length < n) throw new ArgumentException("no caben");
            Vector128<float> g0 = Vector128.Create(g[0]), g1 = Vector128.Create(g[1]), g2 = Vector128.Create(g[2]), g3 = Vector128.Create(g[3]), g4 = Vector128.Create(g[4]), g5 = Vector128.Create(g[5]), g6 = Vector128.Create(g[6]), g7 = Vector128.Create(g[7]), g8 = Vector128.Create(g[8]);
            Vector128<float> c0 = Vector128.Create(cam[0]), c1 = Vector128.Create(cam[1]), c2 = Vector128.Create(cam[2]), c3 = Vector128.Create(cam[3]), me = Vector128.Create(.5f), vMin = Vector128.Create(.08f), cMin = Vector128.Create(.05f);
            Vector128<float> a0 = Vector128.Create(x0), a1 = Vector128.Create(x1), b0 = Vector128.Create(y0), b1 = Vector128.Create(y1);
            float* qx = stackalloc float[4], qy = stackalloc float[4];
            fixed (float* px = x, py = y, pz = z)
                for (int i = 0; i < n; i += 4)
                {
                    Vector128<float> dx = Vector128.Load(px + i), dy = Vector128.Load(py + i), dz = Vector128.Load(pz + i);
                    Vector128<float> vy = g1 * dx + g4 * dy + g7 * dz, no = Vector128.LessThan(vy, vMin);
                    if (no.ExtractMostSignificantBits() == 15) continue;
                    Vector128<float> vx = g0 * dx + g3 * dy + g6 * dz, vz = g2 * dx + g5 * dy + g8 * dz, cz = vz * c3 + vy * c2;
                    Vector128<float> ex = vx / cz / c0 + me, ey = (vy * c3 - vz * c2) / cz / c1 + me;
                    no |= Vector128.LessThan(cz, cMin) | Vector128.LessThan(ex, a0) | Vector128.GreaterThan(ex, a1) | Vector128.LessThan(ey, b0) | Vector128.GreaterThan(ey, b1);
                    uint si = ~no.ExtractMostSignificantBits() & 15; if (si == 0) continue;
                    ex.Store(qx); ey.Store(qy);
                    for (int j = 0; j < 4 && i + j < n; j++) if ((si >> j & 1) != 0) { cual[k] = i + j; sx[k] = qx[j]; sy[k] = qy[j]; k++; }
                }
            return k;
        }
    }
}
