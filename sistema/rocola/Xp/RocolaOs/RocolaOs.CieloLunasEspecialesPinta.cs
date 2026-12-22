// LAS LUNAS ESPECIALES: LO QUE SE PINTA (RocolaOs.CieloLunasEspeciales.cs tiene las cuentas). Un pintor en dos capas:
//   ConLaLuna (despues de la luna): el resplandor rojo de la luna de sangre (255,64,36 hasta 17 radios), el de la superluna (214,224,250 hasta 5) y el dorado.
//   TrasFondo (despues de todo el cielo: degradado, nebulosas, aurora, estrellas, nubes, fugaces, vineta y grano; antes de las portadas y la interfaz):
//     LA LUZ ROJA EN TODO LO DEMAS, un cuadrilatero a pantalla completa con mezcla de MULTIPLICAR (destino x color: BlendFunc(DST_COLOR, ZERO)) de
//     (1; 1 - 0,26 q; 1 - 0,31 q), con q = luna_sangre_rojo x la fraccion de la luna dentro de la sombra (solo en los eclipses totales) x la noche. Solo
//     OSCURECE (nunca sube un canal): el texto blanco de arriba se lee igual o mejor (regla 3). Las portadas y la interfaz se pintan despues: no se tinen
//     (el vidrio de la franja ya deja pasar el cielo teñido).
// RocolaOsCieloLuna.RojoDeSangre (0 a 1, suavizado) es lo que lee el resto del cielo (las nebulosas nuevas, para llevar su color al rojo): 0 si no hay
// luna de sangre o la clave esta apagada.
using System;
using System.Runtime.CompilerServices;
using Rocola.Pantalla;

namespace Rocola
{
    internal sealed partial class RocolaOsCieloLuna
    {
        private static float rojoSuave;
        // 0 a 1: q (luna_sangre_rojo) por la fraccion de totalidad, ya suavizado (1 s); 0 sin luna de sangre
        internal static float RojoDeSangre { get { return rojoSuave; } }
        internal static void PonRojoParaPrueba(float v) { rojoSuave = v; }
    }

    internal sealed class RocolaOsCieloLunaEspPintor : RocolaOsCieloPintor
    {
        internal RocolaOsCieloLunaEspPintor() { Quien = "lunas especiales"; Orden = RocolaOsCieloOrden.Luna + 10; }
        private bool vieneDeCero = true;

        internal override void Prepara(GpuPanel p)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto; RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            float objetivo = RocolaOsCieloLunaEsp.RojoObjetivo(f);
            float actual = RocolaOsCieloLuna.RojoDeSangre;
            if (vieneDeCero) { vieneDeCero = false; actual = objetivo; }
            else actual += (objetivo - actual) * (float)(1.0 - Math.Exp(-Math.Max(0.0, e.Dt) / 1.0));
            if (Math.Abs(actual - objetivo) < 0.002f) actual = objetivo;
            RocolaOsCieloLuna.PonRojoParaPrueba(actual);
        }
        internal override void Pinta(GpuPanel p, int capa)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto; RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (f == null || f.Esp == null || e.Ancho < 64 || e.Alto < 64) return;
            // (4-12-2026, la calma) el rojo en todo lo demas y los resplandores bajan con la calma (35 % mientras alguien elige); con calma 1, exacto
            float calma = RocolaOsCielo.CalmaDe(e.Calma);
            float rojo = RocolaOsCieloLuna.RojoDeSangre * calma;
            if (capa == RocolaOsCieloCapa.TrasFondo)
            {
                if (rojo < 0.004f) return;
                uint g = (uint)Math.Round(255.0 * (1.0 - 0.26 * rojo)), b = (uint)Math.Round(255.0 * (1.0 - 0.31 * rojo));
                p.RocolaOsMultiplica(e.Ancho, e.Alto, 0xFF000000u | 0x00FF0000u | (g << 8) | b);
                return;
            }
            if (capa != RocolaOsCieloCapa.ConLaLuna) return;
            float noche = RocolaOsCielo.NocheCuadro;
            if (noche <= 0.01f || RocolaOsCieloAstros.ConPortadas(e)) return;   // de dia no, y en la pared (con texto) tampoco
            float cx, cy, r;
            if (!RocolaOsCieloLuna.LunaDeAhora(e, out cx, out cy, out r)) return;
            if (f.LunaNueva) { float x0, y0, r0; Form1.SitioLuna(e.Ancho, e.Alto, out x0, out y0, out r0); r = Math.Min(r, r0); }   // (la 59) con la luna mas grande, estos brillos miden lo de antes (se rellena igual)
            if (rojo >= 0.004f) p.RocolaOsLunaGlow(cx, cy, r * 17f, 0xFF4024u, 0.30f * rojo * noche);
            if (f.Esp.Super) p.RocolaOsLunaGlow(cx, cy, r * 5f, 0xD6E0FAu, 0.26f * noche * calma);
            if (f.Esp.Oro > 0.01f) p.RocolaOsLunaGlow(cx, cy, r * 3.6f, 0xFFB05Au, 0.16f * f.Esp.Oro * noche * calma);
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsCieloLunaEspPintor p = new RocolaOsCieloLunaEspPintor();
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.ConLaLuna, p);
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasFondo, p);
        }
    }

    public partial class Form1
    {
        // g654 (SitioLuna): el tamano de la luna segun su distancia (lunas especiales); 1 si no va
        internal static float RocolaOsLunaEscala()
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            return f != null && f.Esp != null ? f.Esp.Escala : 1f;
        }
    }

    internal sealed partial class GpuPanel
    {
        private readonly Tarjeta.Vtx[] rocolaOsMulQuad = new Tarjeta.Vtx[6];
        // un resplandor sumado (DrawGlow): rgb, y su alfa de 0 a 1 en el centro
        internal void RocolaOsLunaGlow(float cx, float cy, float r, uint rgb, float alfa)
        {
            if (stars == null || !stars.Ok || !(alfa > 0.002f)) return;
            uint a = (uint)Math.Max(0, Math.Min(255, (int)(255f * alfa + 0.5f)));
            stars.DrawGlow(cx, cy, r, (a << 24) | (rgb & 0x00FFFFFFu));
        }
        // la pantalla entera por un color (mezcla de multiplicar)
        internal void RocolaOsMultiplica(int ancho, int alto, uint argb)
        {
            if (stars == null || !stars.Ok) return;
            SetTexQuadA(rocolaOsMulQuad, 0f, 0f, ancho, alto, 0f, 0f, argb);
            stars.RocolaOsMultiplica(rocolaOsMulQuad);
        }
    }

#if ROCOLA_GPU
    internal sealed partial class GpuStarfield
    {
        internal void RocolaOsMultiplica(Tarjeta.Vtx[] cuadro) { if (Ok && gpu != null) gpu.RocolaOsMultiplica(cuadro); }
    }
    internal sealed partial class DispositivoTarjeta
    {
        // UN CUADRILATERO CON MEZCLA DE MULTIPLICAR: el destino por el color del vertice (DST_COLOR, ZERO). Se manda lo pendiente antes y despues, y se
        // deja la mezcla normal puesta (la que el resto de lo que pinta XP da por hecha).
        internal void RocolaOsMultiplica(Tarjeta.Vtx[] v)
        {
            if (CintaTarjeta.Graba && CintaTarjeta.Fuera) return;
            if (dev == IntPtr.Zero || lost || !inScene) return;
            Tex(IntPtr.Zero); TssDiffuse(); Blend(3);
            Junta();
            GL.BlendFunc(GlMas.DST_COLOR, GlMas.ZERO);
            Draw(v, 2);
            Junta();
            GL.BlendFunc(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA);
        }
    }
#endif
}
