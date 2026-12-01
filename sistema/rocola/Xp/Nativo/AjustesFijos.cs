// LO QUE QUEDO DE LA VENTANA DE AJUSTES DE XP (1-12-2026, ventana unica de ajustes, etapa 3): la cadencia de las animaciones, que dejo de tener
// mando (anim_ondas_fps= y anim_cubos_fps= se ignoran: valen siempre 60, el valor de fabrica) y vivia en Codigo/FluidezAnimaciones.cs, que se
// borro con la ventana. Lo leen FluidezGpu.cs y AplicaEfectosGpu.
using System;

namespace Rocola
{
    public partial class Form1
    {
        private int animOndasFps = 60;
        private int animCubosFps = 60;

        internal static int NormalizaFluidezAnimacion(int fps)
        { return fps == 24 || fps == 50 || fps == 60 ? fps : 60; }
    }
}
