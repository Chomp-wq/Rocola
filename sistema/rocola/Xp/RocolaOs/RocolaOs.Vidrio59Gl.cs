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

        // capturar: se copia el fondo (tal como esta: solo el cielo). todo: los cuatro pasos de golpe (la primera vez).
        internal void V59Avanza(bool capturar, bool todo)
        {
            if (V59NoPuede || (CintaTarjeta.Graba && CintaTarjeta.Fuera) || dev == IntPtr.Zero || lost || !inScene || enMedia || fondoFbo == 0 || sombreadores == null) return;
            if (!capturar && v59Paso == 0) return;
            int qw = Math.Max(1, (fondoAncho + 3) / 4), qh = Math.Max(1, (fondoAlto + 3) / 4), ew = (qw + 1) / 2, eh = (qh + 1) / 2, tw = (ew + 1) / 2, th = (eh + 1) / 2;
            if (v59W != fondoAncho || v59H != fondoAlto)
            {
                V59Suelta();
                if (!RocolaOsTextura(ref v59Q, ref v59Qf, qw, qh) || !RocolaOsTextura(ref v59E, ref v59Ef, ew, eh) ||
                    !RocolaOsTextura(ref v59T, ref v59Tf, tw, th) || !RocolaOsTextura(ref v59O, ref v59Of, ew, eh)) { V59NoPuede = true; V59Suelta(); return; }
                v59W = fondoAncho; v59H = fondoAlto; todo = capturar;
            }
            if (capturar) v59Paso = 1;
            do
            {
                if (v59Paso == 1) V59Copia(fondoTex, v59Qf, qw, qh);
                else if (v59Paso == 2) V59Copia(v59Q, v59Ef, ew, eh);
                else if (v59Paso == 3) V59Copia(v59E, v59Tf, tw, th);
                else { V59Copia(v59T, v59Of, ew, eh); V59Lista = true; V59Hechas++; v59Paso = 0; break; }
                v59Paso++;
            }
            while (todo);
            Junta();
            PonDestino(fondoFbo, fondoAncho, fondoAlto);
        }
        private void V59Copia(uint de, uint aF, int w, int h)
        {
            RocolaOsDestino(aF, w, h);
            RocolaOsCuadro(0, 0, w, h, 0f, 0f, 1f, 1f, 0xFFFFFFFFu);
            Tex((IntPtr)de); TssModulate(); Blend(1); Draw(rocolaOsQuad, 2);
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
        internal void V59Avanza(bool capturar, bool todo) { if (Ok) gpu.V59Avanza(capturar, todo); }
        internal void V59Malla(Tarjeta.Vtx[] v, int tris, bool mezcla) { if (Ok) gpu.V59Malla(v, tris, mezcla); }
        internal bool V59Lista { get { return Ok && gpu.V59Lista; } }
        internal bool V59NoPuede { get { return gpu != null && gpu.V59NoPuede; } }
        internal int V59Hechas { get { return gpu != null ? gpu.V59Hechas : 0; } }
    }
}
#endif
