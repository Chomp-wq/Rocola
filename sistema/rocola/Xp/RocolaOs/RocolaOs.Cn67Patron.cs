// EL PATRON DE ESTRELLAS QUE CAMBIA CADA MINUTO Y EL CIELO MAS LIMPIO CON MUSICA (la 67; el dueno, 29-12-2026: «quiero que regrese el cambio de
// patron de estrellas cada minuto [...] deberia haber pocas grandes, algunas medianas y muchas chicas, y hacer que el cielo se vea más limpio en
// general durante la reproducción de canciones»). Cada minuto las estrellas del catalogo giran a otro lugar del cielo y se funden con las de antes
// (el cielo nunca se queda vacio); el polvo de la Via Lactea no se mueve, que va pegado a ella. Las grandes y las medianas ya no son «las 30 y las
// 105 mas brillantes», que caian amontonadas: de las que quedan a la vista se escogen pocas y separadas, y solo esas se mandan a la tarjeta.
// Clave «cielo_patron» (1 de fabrica; 0: el cielo de la 66, igual). La perilla «patron» de XP dice cada cuanto: un minuto, tres o nunca.
using System;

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
            if (!Hay || lleva >= cada)
            {
                Uno v = Antes; Antes = Ahora; Ahora = v;
                if (Relevo > 0 || !Hay) vez++;
                Giro(Ahora.R, vez); Por(giro, Ahora.R, Ahora.In);
                Escoge(estrellas, Ahora, cam);
                Va = Hay ? 0f : 1f; Hay = true; lleva = 0;
            }
            else Por(giro, Ahora.R, Ahora.In);
            if (Va < 1f) { Va = Math.Min(1f, Va + (float)(dt / Cruce)); Por(giro, Antes.R, Antes.In); }
        }
        internal static float Suave(float k) { return k * k * (3f - 2f * k); }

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
        private static void Por(float[] a, float[] b, float[] s)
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
            for (int i = 0; i < tope; i++)
            {
                float ra = e[i * 4], de = e[i * 4 + 1];
                if (ra > 6.2832f) continue;
                float dx = MathF.Cos(de) * MathF.Cos(ra), dy = MathF.Cos(de) * MathF.Sin(ra), dz = MathF.Sin(de);
                float vy = g[1] * dx + g[4] * dy + g[7] * dz;
                if (vy < .08f) continue;
                float vx = g[0] * dx + g[3] * dy + g[6] * dz, vz = g[2] * dx + g[5] * dy + g[8] * dz, cz = vz * cam[3] + vy * cam[2];
                if (cz < .05f) continue;
                float qx = vx / cz / cam[0] + .5f, qy = (vy * cam[3] - vz * cam[2]) / cz / cam[1] + .5f;
                if (qx < .03f || qx > .97f || qy < .38f || qy > .97f) continue;
                mags[n] = e[i * 4 + 2]; xs[n] = qx * 1.25f; ys[n] = qy; quien[n] = n; n++;
                // (la fila de cada una, junto a su lugar)
                fila[n - 1 < fila.Length ? n - 1 : Crece(n)] = i;
            }
            new Span<float>(mags, 0, n).Sort(new Span<int>(quien, 0, n), PorMagnitud);
            int ya = 0;
            Toma(e, u, n, ref ya, Grandes, .27f, .50f, .4f, 2.9f);
            Toma(e, u, n, ref ya, Tope, .115f, .38f, 3.55f, 4.15f);
            u.N = ya; u.Subir = true;
        }
        private static int[] fila = new int[1024];
        private static int Crece(int n) { Array.Resize(ref fila, Math.Max(n, fila.Length * 2)); return n - 1; }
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
        internal static double Gas { get { return Queda(.45, .18); } }
        internal static double Lactea { get { return Queda(.72, .50); } }
        internal static double Pulso { get { return Queda(.45, .25); } }
        private static double Queda(double uno, double dos) { return Limpio <= 0 ? 1 : 1 + ((Limpio == 1 ? uno : dos) - 1) * Musica; }
    }
}
