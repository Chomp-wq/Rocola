// (la 59, vidrio_nuevo) LA IMAGEN BORROSA DEL CIELO, una sola para todo el vidrio: la tarjeta copia lo ya pintado del cielo a 1/4, a 1/8,
// a 1/16 y la vuelve a 1/8 (el estirado la suaviza: cuatro copias chicas, sin tomas). Cada paso va en un cuadro distinto. Los paneles
// la estiran opaca (RocolaOs.Vidrio59.cs).
#if ROCOLA_GPU
using System;
using Rocola.Pantalla;

namespace Rocola
{
    internal sealed partial class DispositivoTarjeta
    {
        private uint v59Q, v59Qf, v59E, v59Ef, v59T, v59Tf, v59O, v59Of;   // 1/4, 1/8, 1/16 y la que se ve
        private int v59W, v59H, v59Paso;   // la medida del fondo y el paso que toca (0 nada pendiente)
        internal bool V59Lista;            // hay imagen borrosa que ensenar
        internal bool V59NoPuede;
        internal int V59Hechas;            // (pruebas) cuantas imagenes enteras van

        // franja: copiar ese trozo del fondo (tal como esta: solo el cielo) a 1/4; con la ultima franja siguen las copias chicas, una
        // por cuadro (todo: de golpe). La ultima copia lleva horneados el tinte, el brillo y las franjas; 'hornear' la repite sola.
        internal void V59Avanza(bool franja, int x0, int y0, int x1, int y1, bool ultima, bool todo, bool hornear, RocolaOsVidrio59.Panel[] v, int n, float noche)
        {
            if (V59NoPuede || (CintaTarjeta.Graba && CintaTarjeta.Fuera) || dev == IntPtr.Zero || lost || !inScene || enMedia || fondoFbo == 0 || sombreadores == null) return;
            if (!franja && v59Paso == 0 && !(hornear && V59Lista)) return;
            int qw = Math.Max(1, (fondoAncho + 3) / 4), qh = Math.Max(1, (fondoAlto + 3) / 4), ew = (qw + 1) / 2, eh = (qh + 1) / 2, tw = (ew + 1) / 2, th = (eh + 1) / 2;
            if (v59W != fondoAncho || v59H != fondoAlto)
            {
                V59Suelta();
                if (!RocolaOsTextura(ref v59Q, ref v59Qf, qw, qh) || !RocolaOsTextura(ref v59E, ref v59Ef, ew, eh) ||
                    !RocolaOsTextura(ref v59T, ref v59Tf, tw, th) || !RocolaOsTextura(ref v59O, ref v59Of, ew, eh)) { V59NoPuede = true; V59Suelta(); return; }
                v59W = fondoAncho; v59H = fondoAlto;
            }
            if (franja)
            {
                float fx = qw / (float)fondoAncho, fy = qh / (float)fondoAlto;
                RocolaOsDestino(v59Qf, qw, qh);
                RocolaOsCuadro(x0 * fx, y0 * fy, x1 * fx, y1 * fy, x0 / (float)fondoAncho, y0 / (float)fondoAlto, x1 / (float)fondoAncho, y1 / (float)fondoAlto, 0xFFFFFFFFu);
                Tex((IntPtr)fondoTex); TssModulate(); Blend(1); Draw(rocolaOsQuad, 2);
                if (ultima) v59Paso = 2;
            }
            else if (v59Paso == 0) v59Paso = 4;
            bool primera = !franja;   // con franja, las copias chicas empiezan en el cuadro siguiente
            while (v59Paso != 0 && (todo || primera))
            {
                primera = false;
                if (v59Paso == 2) { V59Copia(v59Q, v59Ef, ew, eh, 0xFFFFFFFFu); v59Paso = 3; }
                else if (v59Paso == 3) { V59Copia(v59E, v59Tf, tw, th, 0xFFFFFFFFu); v59Paso = 4; }
                else
                {
                    float k = Math.Min(1f, RocolaOsVidrio59.Brillo(noche) / RocolaOsVidrio59.Dentro);
                    V59Copia(v59T, v59Of, ew, eh, 0xFF000000u | ((uint)(k * 0.92f * 255f) << 16) | ((uint)(k * 0.96f * 255f) << 8) | (uint)(k * 255f));
                    V59Reflejos(ew / (float)fondoAncho, eh / (float)fondoAlto, ew, eh, v, n);
                    V59Lista = true; V59Hechas++; v59Paso = 0;
                }
            }
            Junta();
            PonDestino(fondoFbo, fondoAncho, fondoAlto);
        }
        private void V59Copia(uint de, uint aF, int w, int h, uint color)
        {
            RocolaOsDestino(aF, w, h);
            RocolaOsCuadro(0, 0, w, h, 0f, 0f, 1f, 1f, color);
            Tex((IntPtr)de); TssModulate(); Blend(1); Draw(rocolaOsQuad, 2);
        }
        // sobre la copia chica: el tinte, y en cada panel el brillo de arriba y dos franjas inclinadas que se apagan hacia abajo
        private readonly Tarjeta.Vtx[] v59R = new Tarjeta.Vtx[6];
        private void V59Reflejos(float fx, float fy, int w, int h, RocolaOsVidrio59.Panel[] v, int n)
        {
            float d = RocolaOsVidrio59.Dentro;
            int tr = RocolaOsVidrio59.TinteR, tg = RocolaOsVidrio59.TinteG, tb = RocolaOsVidrio59.TinteB;
            if (RocolaOsCn.LuzVa)   // (cielo nuevo) el tinte se arrima a la luz de la hora
            { RocolaOsCnLuz z = RocolaOsCn.Luz; tr += (int)((z.Ar * 110f - tr) * .30f); tg += (int)((z.Ag * 110f - tg) * .30f); tb += (int)((z.Ab * 120f - tb) * .30f); }
            uint tinte = ((uint)(RocolaOsVidrio59.TinteAlfa * 255f + 0.5f) << 24) | ((uint)(tr / d) << 16)
                | ((uint)(tg / d) << 8) | (uint)(tb / d);
            V59Plano(0, 0, w, 0, w, h, 0, h, tinte, tinte);
            uint blanco = ((uint)(RocolaOsVidrio59.BrilloAlfa * 255f) << 24) | 0x00FFFFFFu, raya = ((uint)(RocolaOsVidrio59.FranjaAlfa * 255f) << 24) | 0x00FFFFFFu;
            float s = Math.Max(0.8f, fondoAlto / 1024f);
            for (int q = 0; q < n; q++)
            {
                RocolaOsVidrio59.Panel p = v[q];
                float x0 = p.X * fx, y0 = p.Y * fy, x1 = (p.X + p.W) * fx, alto = Math.Min(p.H, 170f * s) * fy;
                V59Plano(x0, y0, x1, y0, x1, y0 + alto, x0, y0 + alto, blanco, 0x00FFFFFFu);
                if (p.H <= 45f * s) continue;
                float l = Math.Min(p.H, 520f * s), abajo = y0 + l * fy;
                for (int i = 0; i < 2; i++)
                {
                    float x = p.X + p.W * (i == 0 ? 0.12f : 0.33f), a = p.W * (i == 0 ? 0.17f : 0.05f);
                    float der = Math.Min(p.X + p.W, x + l * 0.5f + a), izq = Math.Min(der, x + l * 0.5f);
                    // los dos cantos inclinados, desvanecidos un pixel y pico de la imagen chica (al estirarla salian en escalones)
                    const float f = 1.3f;
                    float ai = izq * fx, ad = der * fx, bd = (x + a) * fx, bi = x * fx;
                    V59Franja(ai - f, y0, ai + f, y0, bi + f, abajo, bi - f, abajo, 0x00FFFFFFu, raya, 0x00FFFFFFu, 0x00FFFFFFu);
                    V59Franja(ai + f, y0, ad - f, y0, bd - f, abajo, bi + f, abajo, raya, raya, 0x00FFFFFFu, 0x00FFFFFFu);
                    V59Franja(ad - f, y0, ad + f, y0, bd + f, abajo, bd - f, abajo, raya, 0x00FFFFFFu, 0x00FFFFFFu, 0x00FFFFFFu);
                }
            }
        }
        private void V59Plano(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, uint arriba, uint abajo)
        {
            Tarjeta.Vtx[] q = v59R;
            RocolaOsPonV(ref q[0], ax, ay, 0, 0, arriba); RocolaOsPonV(ref q[1], bx, by, 0, 0, arriba); RocolaOsPonV(ref q[2], cx, cy, 0, 0, abajo);
            RocolaOsPonV(ref q[3], ax, ay, 0, 0, arriba); RocolaOsPonV(ref q[4], cx, cy, 0, 0, abajo); RocolaOsPonV(ref q[5], dx, dy, 0, 0, abajo);
            Tex(IntPtr.Zero); TssDiffuse(); Blend(3); Draw(q, 2);
        }

        private void V59Franja(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, uint ca, uint cb, uint cc, uint cd)
        {
            Tarjeta.Vtx[] q = v59R;
            RocolaOsPonV(ref q[0], ax, ay, 0, 0, ca); RocolaOsPonV(ref q[1], bx, by, 0, 0, cb); RocolaOsPonV(ref q[2], cx, cy, 0, 0, cc);
            RocolaOsPonV(ref q[3], ax, ay, 0, 0, ca); RocolaOsPonV(ref q[4], cx, cy, 0, 0, cc); RocolaOsPonV(ref q[5], dx, dy, 0, 0, cd);
            Tex(IntPtr.Zero); TssDiffuse(); Blend(3); Draw(q, 2);
        }

        // los triangulos de un panel con la imagen borrosa (opaca si mezcla es false)
        internal void V59Malla(Tarjeta.Vtx[] v, int tris, bool mezcla)
        {
            if (!V59Lista || dev == IntPtr.Zero || lost || tris <= 0) return;
            Tex((IntPtr)v59O); TssModulate(); Blend(mezcla ? 3 : 1); Draw(v, tris);
        }

        internal void V59Suelta()
        {
            RocolaOsSueltaPar(ref v59Q, ref v59Qf); RocolaOsSueltaPar(ref v59E, ref v59Ef);
            RocolaOsSueltaPar(ref v59T, ref v59Tf); RocolaOsSueltaPar(ref v59O, ref v59Of);
            v59W = v59H = v59Paso = 0; V59Lista = false;
        }
    }

    internal sealed partial class GpuStarfield
    {
        internal void V59Avanza(bool franja, int x0, int y0, int x1, int y1, bool ultima, bool todo, bool hornear, RocolaOsVidrio59.Panel[] v, int n, float noche) { if (Ok) gpu.V59Avanza(franja, x0, y0, x1, y1, ultima, todo, hornear, v, n, noche); }
        internal void V59Malla(Tarjeta.Vtx[] v, int tris, bool mezcla) { if (Ok) gpu.V59Malla(v, tris, mezcla); }
        internal bool V59Lista { get { return Ok && gpu.V59Lista; } }
        internal bool V59NoPuede { get { return gpu != null && gpu.V59NoPuede; } }
        internal int V59Hechas { get { return gpu != null ? gpu.V59Hechas : 0; } }
    }
}
#endif
