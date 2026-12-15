// (la 55, encargo FV3, 14-12-2026) PARA QUIEN NO SABE USAR LA ROCOLA NI EL BUSCADOR: F6, F18 y F14 (AGENTS.md: las decisiones del 9-12-2026; la pantalla tactil, F10 y F19, NO se hace).
// ESTO CAMBIA LO QUE SE VE: cada una es una funcion con su clave en rocola_os.txt, APAGADA DE FABRICA (vale al reabrir la rocola; su mando va en Ctrl+F3 -> Pantalla ->
// «Para quien no sabe usarla»); con todas apagadas la rocola sale igual que la base. Nada cambia en como se cobra ni en la cola; nada suena sin creditos.
//   F6  guia_atraccion   EN LA ATRACCION, de vez en cuando (unos 12 s despues de entrar y luego cada ~70 s, nunca encima de la lista de «lo mas pedido»), una tarjeta con una
//                        animacion corta de 3 pasos: 1 la moneda, 2 las flechas, 3 el VERDE para elegir. SIN abrir la estrella. 3,5 s por paso, con fundido entre pasos.
//   F18 necesitas_ayuda  si alguien echo moneda y en 20 s no ha elegido nada (ni abrio un disco ni el buscador, y sin botones desde hace 6 s) LA ESTRELLA (sin cara) aparece y
//                        en su globo, en letras grandes, «¿Necesitas ayuda?» con los dos botones dibujados: VERDE = SI y ROJO = NO. Con SI se abren EL BUSCADOR JUNTO CON EL
//                        ASISTENTE (su guia de «Escribe el nombre»: excepcion expresa del dueno a la regla de que con el buscador abierto la estrella no se abre). Con NO (o sin
//                        contestar 20 s, o tocando fuera del globo) se va y no vuelve a preguntar con esos creditos (la tanda acaba al llegar a 0). Mientras sale, avisa a
//                        «elige todas de una vez» (F20) con RocolaOsAvisoGrande para que no se encimen.
//   F14 teclado_facil    EL BUSCADOR CON UN TECLADO MAS FACIL: las letras en orden ABC (3 filas de 9, con la Ñ), mas grandes, solo las que se usan (sin los numeros: el teclado
//                        de la computadora los sigue escribiendo), y las sugerencias de abajo en GRANDE (3 renglones de letra mas grande) desde 2 letras (con 0 o 1, «lo mas pedido de la
//                        semana»). Cabe a 1024x768.
// COMO SE DIBUJA: F6 es una tarjeta propia horneada una vez (tres imagenes, una por paso) y pintada por la tarjeta grafica como un cuadro de textura con alfa (g1452/g1453/g1454
// de FV1 llaman a las piezas de aqui); F18 es el globo del asistente de XP con otro dibujo (RocolaOs.Asistente.cs llama a RocolaOsFv3AyudaPinta); F14 cambia las teclas del
// buscador al abrirse (g1490, g1491, g1492). Lo que se guarda: nada.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    internal sealed class RocolaOsGuiaTarjeta
    {
        internal volatile bool Has;
        internal readonly SKBitmap[] Bmp = new SKBitmap[3]; internal int Ver;
        internal float X, Y;
        internal double Desde, Salida = -1, Fin;   // el reloj del panel (GpuPanel.AhoraMs)
    }

    internal static class RocolaOsFv3
    {
        internal const string F6 = "guia_atraccion", F18 = "necesitas_ayuda", F14 = "teclado_facil";
        internal static readonly RocolaOsGuiaTarjeta Guia = new RocolaOsGuiaTarjeta();
        internal static bool Activa(string f) { return RocolaOs.Activo && RocolaOs.Encendida(f); }
        // los tiempos (el dueno los puede cambiar)
        internal const double GuiaPasoMs = 3500, GuiaEntraMs = 350, GuiaSaleMs = 350, GuiaFundeMs = 300;
        internal const double GuiaPrimeraMs = 12000, GuiaRepiteMs = 70000;
        internal const int AyudaEsperaMs = 20000, AyudaQuietoMs = 6000, AyudaSinRespuestaMs = 20000, AyudaArranqueMs = 15000;
        // F14: cuantas letras hacen falta para las sugerencias de abajo y cuantos renglones llevan (grandes)
        internal const int SugMinLetrasFacil = 2, SugMaxFacil = 3;
        private static int facil = -1;
        internal static bool TecladoFacil { get { if (facil < 0) facil = Activa(F14) ? 1 : 0; return facil == 1; } }
        internal static int SugMinLetras { get { return TecladoFacil ? SugMinLetrasFacil : 1; } }
        internal static int SugMax(int deSiempre) { return TecladoFacil ? Math.Min(deSiempre, SugMaxFacil) : deSiempre; }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F6, DeFabrica = false,
                Que = "en la atraccion, de vez en cuando, una guia de 3 pasos (moneda, flechas, verde) sin abrir la estrella (F6, 9-12-2026)",
                Latido = f => f.RocolaOsFv3GuiaLatido(),
                AlCerrar = (f, r) => { if (Guia.Ver > 0) RocolaOs.Apunta(F6, "la guia salio " + Guia.Ver + " veces en la sesion"); },
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F18, DeFabrica = false,
                Que = "con una moneda y 20 s sin elegir nada, la estrella pregunta «¿Necesitas ayuda?» (verde = si, rojo = no); con si abre el buscador y el asistente juntos (F18, 9-12-2026)",
                Latido = f => f.RocolaOsFv3AyudaLatido(),
                AlCerrar = (f, r) => f.RocolaOsFv3AyudaCierra(),
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F14, DeFabrica = false,
                Que = "el buscador con las letras en orden ABC y mas grandes, sin los numeros, y las sugerencias grandes desde 2 letras (F14, 9-12-2026)",
            });
        }
    }

    public partial class Form1
    {
        // ======================================================================================================
        //  F6: la guia de 3 pasos en la atraccion
        // ======================================================================================================
        private double rocolaOsGuiaProxima; private bool rocolaOsGuiaEnAtr;
        internal void RocolaOsFv3GuiaLatido()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (!attractOn || !atrVivo || !gpuEnabled || gpuPanel == null) { rocolaOsGuiaEnAtr = false; return; }
            double ahora = GpuPanel.AhoraMs();
            if (!rocolaOsGuiaEnAtr) { rocolaOsGuiaEnAtr = true; rocolaOsGuiaProxima = ahora + RocolaOsFv3.GuiaPrimeraMs; }
            if (t.Has) return;
            if (t.Fin > 0 && t.Fin + RocolaOsFv3.GuiaRepiteMs > rocolaOsGuiaProxima) rocolaOsGuiaProxima = t.Fin + RocolaOsFv3.GuiaRepiteMs;
            if (ahora < rocolaOsGuiaProxima) return;
            if (searchOpen || configMode || ajustesAbiertos || AsistenteVisible || videoOn || !AvisoClaro()) return;
            double total = 3 * RocolaOsFv3.GuiaPasoMs + RocolaOsFv3.GuiaSaleMs;
            if (HayTopNoche())   // (la lista de «lo mas pedido» ocupa la pantalla 15 s de cada 45: la guia sale en lo libre, con 1,5 s de aire)
            {
                double ciclo = VitrinaMs + TopMs, tt = (ahora - atrDesde) % ciclo;
                if (tt < 2500 || tt + total + 1500 > VitrinaMs) return;
            }
            try { RocolaOsFv3GuiaHornea(t); t.Desde = ahora; t.Salida = -1; t.Fin = 0; t.Has = true; }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv3.F6, "sacar la guia", ex); rocolaOsGuiaProxima = ahora + RocolaOsFv3.GuiaRepiteMs; }
        }

        // cada cuadro (GpuPanel): ¿sigue la guia? Con un boton (la atraccion se va), el buscador, la estrella, Ctrl+F3 o un video, no.
        internal bool RocolaOsFv3GuiaSigue()
        {
            return attractOn && !searchOpen && !configMode && !ajustesAbiertos && !AsistenteVisible && !videoOn;
        }

        private static bool rocolaOsGuiaFam; private static string rocolaOsGuiaFamilia;
        private void RocolaOsFv3GuiaHornea(RocolaOsGuiaTarjeta t)
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            float s = Math.Max(.6f, Math.Min(1.5f, Math.Min(W / 1280f, H / 1024f)));
            int cw = (int)Math.Min(W - 40, Math.Round(980 * s)), ch = (int)Math.Round(124 * s);
            string fam = Letras.Resuelve("Trebuchet MS");
            string[] titulos = { "Mete una moneda", "Mueve las flechas", "Pulsa VERDE" };
            string[] subs = { "Te da créditos para elegir", "Elige un disco y una canción", "Y tu canción entra a la cola" };
            for (int i = 0; i < 3; i++)
            {
                SKBitmap b = RocolaOsFv3GuiaPinta(cw, ch, s, fam, titulos, subs, i);
                if (t.Bmp[i] != null) t.Bmp[i].Dispose();
                t.Bmp[i] = b;
            }
            t.Ver++;
            t.X = (W - cw) / 2f; t.Y = H * .81f - ch / 2f;
        }

        private static SKBitmap RocolaOsFv3GuiaPinta(int w, int h, float s, string fam, string[] titulos, string[] subs, int activo)
        {
            SKBitmap bmp = Mapas.Nuevo(w, h);
            using (SKCanvas g = new SKCanvas(bmp))
            {
                g.Clear(Color.Transparent.Sk());
                bool suave = true, copia = false, medio = false; AjusteLetra aj = AjusteLetra.SuaveAjustada;
                RectangleF todo = new RectangleF(1.5f, 1.5f, w - 3.5f, h - 3.5f);
                using (SKPath p = RutaRedonda(todo, 16f * s))
                {
                    using (SKPaint fondo = new SKPaint { Color = Color.FromArgb(238, 11, 19, 40).Sk() }) Pixel.Rellena(g, p, fondo, suave);
                    using (SKPaint halo = new SKPaint { Color = Color.FromArgb(40, 101, 206, 255).Sk(), StrokeWidth = 4f }) Pixel.Traza(g, p, halo, suave);
                    using (SKPaint borde = new SKPaint { Color = Color.FromArgb(200, 120, 170, 235).Sk(), StrokeWidth = 1.5f }) Pixel.Traza(g, p, borde, suave);
                }
                float pad = 20f * s, cab = 30f * s, hueco = 10f * s;
                float colW = (w - 2 * pad - 2 * hueco) / 3f, colH = h - cab - 12f * s - 6f * s;
                using (Rocola.Nativo.Letra fCab = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(10f, 13f * s), true))
                using (SKPaint azul = new SKPaint { Color = Color.FromArgb(150, 215, 255).Sk() })
                {
                    string cabTxt = "¿CÓMO SE USA?";
                    float x0 = pad; float cyC = (cab + 4f * s) * .5f + 2f * s;
                    for (int i = 0; i < cabTxt.Length; i++)
                    {
                        string ch = cabTxt.Substring(i, 1);
                        float cwid = TextoGdiPlus.Mide(ch, fCab, aj, SizeF.Empty, null).Width;
                        if (ch != " ") TextoGdiPlus.Escribe(g, ch, fCab, aj, azul, new RectangleF(x0, cyC - fCab.AltoRenglon / 2f, cwid + 4f, fCab.AltoRenglon), null, copia, medio);
                        x0 += cwid + 2.2f * s;
                    }
                }
                // la letra: la misma para los tres, la mas grande que deje caber el titulo mas largo
                float icono = Math.Min(colH - 18f * s, 56f * s);
                float libre = colW - 12f * s - icono - 10f * s - 10f * s;
                float px = Math.Max(11f, 23f * s);
                while (px > 11f)
                {
                    bool cabe = true;
                    using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(fam, px, true))
                        for (int i = 0; i < 3; i++) if (TextoGdiPlus.Mide(titulos[i], f, aj, SizeF.Empty, null).Width > libre) cabe = false;
                    if (cabe) break;
                    px -= 1f;
                }
                using (Rocola.Nativo.Letra fT = Rocola.Nativo.Letra.EnPixeles(fam, px, true))
                using (Rocola.Nativo.Letra fS = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(10f, px * .68f), false))
                using (SKPaint blanco = new SKPaint { Color = Color.FromArgb(246, 248, 255).Sk() })
                using (SKPaint tenue = new SKPaint { Color = Color.FromArgb(168, 190, 224).Sk() })
                using (SKPaint tenueS = new SKPaint { Color = Color.FromArgb(150, 170, 205).Sk() })
                using (SKPaint claro = new SKPaint { Color = Color.FromArgb(200, 222, 255).Sk() })
                {
                    FormatoTexto fc = new FormatoTexto(FormatoTexto.TipograficoCompartido); fc.Banderas |= BanderasTexto.SinPartir; fc.Corte = CorteTexto.Nada;
                    fc.Horizontal = Alinea.Cerca; fc.Vertical = Alinea.Centro;
                    for (int i = 0; i < 3; i++)
                    {
                        bool on = i == activo;
                        RectangleF col = new RectangleF(pad + i * (colW + hueco), cab + 4f * s, colW, colH);
                        using (SKPath p = RutaRedonda(col, 12f * s))
                        {
                            using (SKPaint f = new SKPaint { Color = (on ? Color.FromArgb(235, 42, 87, 130) : Color.FromArgb(120, 28, 42, 68)).Sk() }) Pixel.Rellena(g, p, f, suave);
                            using (SKPaint b = new SKPaint { Color = (on ? Color.FromArgb(150, 235, 188) : Color.FromArgb(90, 113, 150)).Sk(), StrokeWidth = on ? 2.4f : 1f }) Pixel.Traza(g, p, b, suave);
                        }
                        // el numero del paso (una chapita) y el icono
                        float ix = col.X + 12f * s, cy = col.Y + col.Height / 2f;
                        RocolaOsFv3Icono(g, i, ix, (int)Math.Round(cy), (int)Math.Round(icono), on, aj);
                        float tx = ix + icono + 10f * s, tw = col.Right - 10f * s - tx;
                        float yT = cy - px * .62f, hT = px * 1.25f, yS = cy + px * .62f, hS = px * .95f;
                        TextoGdiPlus.Escribe(g, titulos[i], fT, aj, on ? blanco : tenue, new RectangleF(tx, yT - hT * .5f, tw, hT), fc, copia, medio);
                        TextoGdiPlus.Escribe(g, subs[i], fS, aj, on ? claro : tenueS, new RectangleF(tx, yS - hS * .1f, tw + 6f * s, hS), fc, copia, medio);
                        // el paso, chiquito arriba a la izquierda del icono
                        using (Rocola.Nativo.Letra fN = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(10f, 12.5f * s), true))
                            TextoGdiPlus.Escribe(g, (i + 1).ToString(), fN, aj, on ? claro : tenueS, new RectangleF(col.X + 6f * s, col.Y + 3f * s, 16f * s, 16f * s), null, copia, medio);
                    }
                }
            }
            return bmp;
        }

        // el dibujo de cada paso: la moneda, las flechas (arriba, abajo y a los lados) y el boton verde
        private static void RocolaOsFv3Icono(SKCanvas g, int paso, float x, int cy, int d, bool on, AjusteLetra aj)
        {
            bool suave = true, copia = false, medio = false;
            float a = on ? 1f : .78f;
            if (paso == 0)
            {
                RectangleF r = new RectangleF(x, cy - d / 2f, d, d);
                using (SKPaint oro = new SKPaint { Color = Color.FromArgb((int)(255 * a), 236, 192, 66).Sk() }) Pixel.RellenaOvalo(g, r, oro, suave, medio, copia);
                using (SKPaint borde = new SKPaint { Color = Color.FromArgb((int)(255 * a), 176, 124, 26).Sk(), StrokeWidth = Math.Max(2f, d * .07f) }) Pixel.TrazaOvalo(g, r, borde, suave, medio, copia);
                RectangleF ri = new RectangleF(x + d * .2f, cy - d * .3f, d * .6f, d * .6f);
                using (SKPaint borde2 = new SKPaint { Color = Color.FromArgb((int)(210 * a), 176, 124, 26).Sk(), StrokeWidth = Math.Max(1.2f, d * .04f) }) Pixel.TrazaOvalo(g, ri, borde2, suave, medio, copia);
                using (SKPaint brillo = new SKPaint { Color = Color.FromArgb((int)(150 * a), 255, 244, 200).Sk() }) Pixel.RellenaOvalo(g, new RectangleF(x + d * .24f, cy - d * .36f, d * .22f, d * .16f), brillo, suave, medio, copia);
            }
            else if (paso == 1)
            {
                Color rojo = Color.FromArgb(228, 72, 72), amar = Color.FromArgb(242, 206, 72);
                int k = (int)Math.Round(d * .32f), g1 = Math.Max(2, (int)Math.Round(d * .04f));
                float cx = x + d / 2f;
                TeclaFlecha(g, suave, aj, copia, medio, cx - k / 2f, cy - k - g1 / 2, k, rojo, 0);
                TeclaFlecha(g, suave, aj, copia, medio, cx - k / 2f, cy + (g1 + 1) / 2, k, rojo, 1);
                TeclaFlecha(g, suave, aj, copia, medio, cx - k - k / 2f - g1, cy + (g1 + 1) / 2 + k / 2, k, amar, 2);
                TeclaFlecha(g, suave, aj, copia, medio, cx + k / 2f + g1, cy + (g1 + 1) / 2 + k / 2, k, amar, 3);
            }
            else CtrlDot(g, suave, aj, copia, medio, x, cy, d, Color.FromArgb(70, 200, 105));
        }

        // ======================================================================================================
        //  F18: «¿Necesitas ayuda?» en el globo de la estrella
        // ======================================================================================================
        private static bool rocolaOsF18;                       // la estrella esta preguntando «¿Necesitas ayuda?»
        private int rocolaOsF18Desde, rocolaOsF18Base, rocolaOsF18Prev = -1, rocolaOsF18Arranque;
        private long rocolaOsF18T0; private bool rocolaOsF18Espera, rocolaOsF18Tanda;
        internal static bool RocolaOsF18Pregunta { get { return rocolaOsF18; } }

        internal void RocolaOsFv3AyudaLatido()
        {
            int c = credits;
            if (rocolaOsF18Arranque == 0) { rocolaOsF18Arranque = Environment.TickCount; if (rocolaOsF18Arranque == 0) rocolaOsF18Arranque = 1; }
            if (rocolaOsF18)
            {
                // (resolver) cerrada sin que dijera que si (la despedida, ROJO, tocar fuera, otra ayuda): ya no pregunta
                if (!asistenteVisible && !AsistenteRegresando) { RocolaOsFv3AyudaFin("se cerro sin contestar"); return; }
                if (asistenteMision == 0 && asistenteAdiosTick == 0 && unchecked(Environment.TickCount - asistenteActividadTick) >= RocolaOsFv3.AyudaSinRespuestaMs)
                { asistenteAdiosTick = Environment.TickCount == 0 ? 1 : Environment.TickCount; AnimaAsistente(AsistenteGestoGpu.Despedir); }   // 20 s sin contestar: se despide sola
                return;
            }
            bool arrancando = unchecked(Environment.TickCount - rocolaOsF18Arranque) < RocolaOsFv3.AyudaArranqueMs;
            if (rocolaOsF18Prev < 0 || arrancando) { rocolaOsF18Prev = c; rocolaOsF18Base = asistentePedidos; if (c <= 0) rocolaOsF18Tanda = false; return; }
            if (c <= 0) { rocolaOsF18Espera = false; rocolaOsF18Tanda = false; }
            else if (c > rocolaOsF18Prev)
            {   // llego una moneda: empieza a contar (con la tanda ya preguntada no vuelve a preguntar mientras queden creditos)
                if (rocolaOsF18Prev <= 0) rocolaOsF18Tanda = false;
                rocolaOsF18T0 = Environment.TickCount64; rocolaOsF18Base = asistentePedidos; rocolaOsF18Espera = true;
            }
            rocolaOsF18Prev = c;
            if (!rocolaOsF18Espera || rocolaOsF18Tanda || c <= 0) return;
            if (asistentePedidos != rocolaOsF18Base) { rocolaOsF18Espera = false; return; }   // ya eligio algo: no hace falta
            if (Environment.TickCount64 - rocolaOsF18T0 < RocolaOsFv3.AyudaEsperaMs) return;
            // nadie elige: sin buscador, disco, ayuda, ajustes, atraccion ni video, y sin botones desde hace un rato; ni otro aviso grande (F20)
            if (searchOpen || EnDisco || configMode || ajustesAbiertos || attractOn || videoOn || AsistenteVisible || arranqueEnEspera || !AvisoClaro()) return;
            if (RocolaOsEnLoDelBuscador() || RocolaOsAvisoGrande.Otro("ayuda") || RocolaOsFv.Todas.Has || MotivoSinAyuda() != null) return;
            if ((DateTime.Now - lastInput).TotalMilliseconds < RocolaOsFv3.AyudaQuietoMs) return;
            try
            {
                rocolaOsF18 = true; rocolaOsF18Desde = Environment.TickCount; rocolaOsF18Tanda = true; rocolaOsF18Espera = false;
                AbreAsistente();
                if (!asistenteVisible) { rocolaOsF18 = false; return; }
                RocolaOsAvisoGrande.Pone("ayuda", true);
                RocolaOs.Apunta(RocolaOsFv3.F18, "la estrella pregunta «¿Necesitas ayuda?» (" + c + " creditos, " + (Environment.TickCount64 - rocolaOsF18T0) / 1000 + " s despues de la moneda)");
            }
            catch (Exception ex) { rocolaOsF18 = false; RocolaOsAvisoGrande.Pone("ayuda", false); RocolaOs.Falla(RocolaOsFv3.F18, "preguntar", ex); }
        }

        private void RocolaOsFv3AyudaFin(string como)
        {
            rocolaOsF18 = false;
            RocolaOsAvisoGrande.Pone("ayuda", false);
            RocolaOs.Apunta(RocolaOsFv3.F18, "dijo que no (" + como + "): no vuelve a preguntar con estos creditos");
        }
        internal void RocolaOsFv3AyudaCierra() { if (rocolaOsF18) { rocolaOsF18 = false; RocolaOsAvisoGrande.Pone("ayuda", false); } }

        // VERDE en la pregunta: SI. Abre el buscador junto con el asistente (su guia de buscar). true = lo atendio
        private bool RocolaOsFv3AyudaSi()
        {
            if (!rocolaOsF18) return false;
            rocolaOsF18 = false;
            RocolaOsAvisoGrande.Pone("ayuda", false);
            RocolaOs.Apunta(RocolaOsFv3.F18, "dijo que si: el buscador y la guia de buscar");
            try
            {
                if (!searchOpen) OpenSearch();   // el buscador, junto con la estrella (excepcion expresa del dueno a «con el buscador abierto la estrella no se abre»)
                EmpiezaMision(MisionBuscar);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv3.F18, "abrir el buscador con la estrella", ex); }
            return true;
        }
        // ROJO en la pregunta: NO. false = que XP guarde la estrella como siempre
        private bool RocolaOsFv3AyudaNo()
        {
            if (!rocolaOsF18) return false;
            RocolaOsFv3AyudaFin("ROJO");
            return false;
        }

        // el globo de la pregunta (RocolaOs.Asistente.cs: g80): «¿Necesitas ayuda?» en letras grandes y los dos botones dibujados
        internal static SKBitmap RocolaOsFv3AyudaPinta(int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            SKBitmap bmp = Mapas.Nuevo(w, h);
            string fam = Letras.Resuelve("Trebuchet MS");
            using (SKCanvas g = new SKCanvas(bmp))
            using (Rocola.Nativo.Letra pequeno = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(10, Math.Min(18, h * .034f)), true))
            using (Rocola.Nativo.Letra cuerpo = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(13, Math.Min(23, h * .046f))))
            using (SKPaint blanco = new SKPaint { Color = Color.FromArgb(246, 248, 255).Sk() })
            using (SKPaint tenue = new SKPaint { Color = Color.FromArgb(185, 206, 234).Sk() })
            using (SKPaint azul = new SKPaint { Color = Color.FromArgb(150, 215, 255).Sk() })
            {
                g.Clear(Color.Transparent.Sk()); bool suave = true, copia = false, medio = false; AjusteLetra aj = AjusteLetra.Suave;
                using (SKPath borde = AsistenteGloboCamino(w, h))
                using (SKShader degradado = DegradadoV(new Rectangle(0, 0, w, h), Color.FromArgb(252, 24, 42, 74), Color.FromArgb(248, 10, 18, 37), medio)) using (SKPaint vidrio = new SKPaint { Shader = degradado })
                using (SKPaint halo = new SKPaint { Color = Color.FromArgb(35, 101, 206, 255).Sk(), StrokeWidth = 5f })
                using (SKPaint brillo = new SKPaint { Color = Color.FromArgb(220, 142, 215, 255).Sk(), StrokeWidth = 1.8f })
                { Pixel.Traza(g, borde, halo, suave, medio, copia); Pixel.Rellena(g, borde, vidrio, suave, medio, copia); Pixel.Traza(g, borde, brillo, suave, medio, copia); }
                int x = AsistenteGloboMargen(w), tw = Math.Max(1, w - x - Math.Max(12, w / 20));
                TextoGdiPlus.Escribe(g, "¡HOLA!", pequeno, aj, azul, new RectangleF(x, h * .045f, tw, h * .06f), null, copia, medio);
                // la pregunta, en letras GRANDES: la mas grande que quepa a lo ancho (hasta el 14 % del alto del globo)
                float px = Math.Max(24f, Math.Min(66f, h * .15f));
                Rocola.Nativo.Letra fT = null;
                try
                {
                    while (true)
                    {
                        if (fT != null) fT.Dispose();
                        fT = Rocola.Nativo.Letra.EnPixeles(fam, px, true);
                        if (px <= 22f || TextoGdiPlus.Mide("¿Necesitas ayuda?", fT, aj, SizeF.Empty, null).Width <= tw) break;
                        px -= 2f;
                    }
                    TextoGdiPlus.Escribe(g, "¿Necesitas ayuda?", fT, aj, blanco, new RectangleF(x, h * .11f, tw, h * .20f), null, copia, medio);
                }
                finally { if (fT != null) fT.Dispose(); }
                TextoGdiPlus.Escribe(g, "Te explico cómo poner tu canción.", cuerpo, aj, tenue, new RectangleF(x, h * .31f, tw, h * .12f), null, copia, medio);
                // los dos botones: VERDE = SI, ROJO = NO (grandes, uno encima del otro, como las opciones de siempre)
                Color rojo = Color.FromArgb(228, 72, 72), verdeC = Color.FromArgb(70, 200, 105);
                Rectangle r0 = AsistenteOpcionRect(w, h, 0), r1 = AsistenteOpcionRect(w, h, 1);
                r0.Height = (int)Math.Round(r0.Height * 1.25f); r1.Y = r0.Bottom + Math.Max(6, h / 70); r1.Height = r0.Height;
                string[] rot = { "SÍ", "NO" }, sub = { "Abre el buscador y te guío", "Gracias, ya sé" };
                Rectangle[] rs = { r0, r1 };
                Color[] col = { verdeC, rojo };
                using (Rocola.Nativo.Letra fGrande = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(20f, Math.Min(40f, r0.Height * .62f)), true))
                using (Rocola.Nativo.Letra fSub = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(12f, Math.Min(21f, r0.Height * .30f)), false))
                {
                    FormatoTexto fc = new FormatoTexto(); fc.Vertical = Alinea.Centro; fc.Banderas = BanderasTexto.SinPartir;
                    for (int i = 0; i < 2; i++)
                    {
                        Rectangle r = rs[i];
                        bool si = i == 0;
                        using (SKPath camino = ContornoRedondo(r, Math.Min(16, r.Height / 3)))
                        using (SKPaint relleno = new SKPaint { Color = (si ? Color.FromArgb(235, 28, 78, 62) : Color.FromArgb(150, 28, 42, 68)).Sk() })
                        using (SKPaint contorno = new SKPaint { Color = (si ? Color.FromArgb(150, 235, 188) : Color.FromArgb(110, 150, 170, 210)).Sk(), StrokeWidth = si ? 2f : 1.2f })
                        { Pixel.Rellena(g, camino, relleno, suave, medio, copia); Pixel.Traza(g, camino, contorno, suave, medio, copia); }
                        int d = Math.Max(16, (int)Math.Round(r.Height * .66f));
                        float dx = r.Left + 12;
                        CtrlDot(g, suave, aj, copia, medio, dx, r.Top + r.Height / 2, d, col[i]);
                        float tx = dx + d + 14;
                        TextoGdiPlus.Escribe(g, rot[i], fGrande, aj, blanco, new RectangleF(tx, r.Top, Math.Max(1, fGrande.Tamano * 2.2f), r.Height), fc, copia, medio);
                        float tx2 = tx + fGrande.Tamano * 1.9f + 8;
                        TextoGdiPlus.Escribe(g, sub[i], fSub, aj, tenue, new RectangleF(tx2, r.Top, Math.Max(1, r.Right - tx2 - 10), r.Height), fc, copia, medio);
                    }
                }
                int ld = Math.Max(12, Math.Min(26, (int)(h * .046f))), lcy = (int)(h * .955f);
                float lx = x; Color azulC = Color.FromArgb(150, 215, 255);
                lx = CtrlDot(g, suave, aj, copia, medio, lx, lcy, ld, verdeC) + 6;
                lx = CtrlTxt(g, suave, aj, copia, medio, pequeno, "sí", lx, lcy, azulC) + ld;
                lx = CtrlDot(g, suave, aj, copia, medio, lx, lcy, ld, rojo) + 6;
                CtrlTxt(g, suave, aj, copia, medio, pequeno, "no", lx, lcy, azulC);
            }
            return bmp;
        }

        // el mando de Ctrl+F3 -> Pantalla -> «Para quien no sabe usarla» (RocolaOs.UnicaPantalla.cs)
        private UnicaTarjeta[] UnicaFv3Tarjetas()
        {
            return new[]
            {
                UnicaTarjeta.Nueva("PARA QUIEN NO SABE USARLA", unicaCVerde2, 0,
                    UnicaB.Funcion("Guía en la atracción", "Cada tanto, 3 pasos: moneda, flechas y VERDE.", RocolaOsFv3.F6, nuevo: true),
                    UnicaB.Funcion("«¿Necesitas ayuda?»", "La estrella lo pregunta si echan moneda y no eligen. VERDE sí, ROJO no.", RocolaOsFv3.F18, nuevo: true),
                    UnicaB.Funcion("Teclado fácil en el buscador", "Letras en orden ABC, más grandes, y sugerencias grandes.", RocolaOsFv3.F14, nuevo: true)),
            };
        }
    }

    // la tarjeta grafica: sube, pinta y suelta la guia (F6; las llaman FV1: RocolaOsFvPrepara, RocolaOsFvPinta y RocolaOsFvSuelta)
    internal sealed partial class GpuPanel
    {
        private readonly IntPtr[] fv3Tex = new IntPtr[3]; private int fv3Ver = -1;
        private readonly int[] fv3Bw = new int[3], fv3Bh = new int[3]; private readonly float[] fv3U = new float[3], fv3V = new float[3];
        private readonly Tarjeta.Vtx[] fv3Quad = new Tarjeta.Vtx[6];

        private void RocolaOsFv3Prepara()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (!t.Has || (t.Ver == fv3Ver && fv3Tex[0] != IntPtr.Zero)) return;
            for (int i = 0; i < 3; i++)
                if (t.Bmp[i] != null) fv3Tex[i] = Upload(fv3Tex[i], ref fv3Bw[i], ref fv3Bh[i], t.Bmp[i], out fv3U[i], out fv3V[i]);
            fv3Ver = t.Ver;
        }

        private void Fv3Caja(int i, RocolaOsGuiaTarjeta t, float alfa)
        {
            int a = (int)(alfa * 255f + .5f); if (a > 255) a = 255;
            if (a <= 0 || fv3Tex[i] == IntPtr.Zero || t.Bmp[i] == null) return;
            SetTexQuadA(fv3Quad, t.X, t.Y, t.X + t.Bmp[i].Width, t.Y + t.Bmp[i].Height, fv3U[i], fv3V[i], ((uint)a << 24) | 0x00FFFFFFu);
            stars.DrawQuad(fv3Tex[i], fv3Quad);
        }

        private void RocolaOsFv3Pinta()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (!t.Has || fv3Tex[0] == IntPtr.Zero) return;
            Form1 f = RocolaOs.LaRocola; if (f == null) return;
            double ahora = AhoraMs(), u = ahora - t.Desde;
            bool sigue = f.RocolaOsFv3GuiaSigue() && u < 3 * RocolaOsFv3.GuiaPasoMs;
            if (!sigue && t.Salida < 0) t.Salida = ahora;
            float env = Math.Min(1f, (float)(u / RocolaOsFv3.GuiaEntraMs));
            if (t.Salida >= 0) env = Math.Min(env, 1f - (float)((ahora - t.Salida) / RocolaOsFv3.GuiaSaleMs));
            if (t.Salida >= 0 && env <= 0f) { t.Has = false; t.Fin = ahora; return; }
            int paso = (int)Math.Max(0, Math.Min(2, Math.Floor(u / RocolaOsFv3.GuiaPasoMs)));
            float x = (float)((u - paso * RocolaOsFv3.GuiaPasoMs) / RocolaOsFv3.GuiaFundeMs);
            if (paso > 0 && x < 1f) { Fv3Caja(paso - 1, t, env); Fv3Caja(paso, t, env * Math.Max(0f, x)); }   // (de un paso al siguiente, el viejo debajo y el nuevo apareciendo)
            else Fv3Caja(paso, t, env);
        }

        private void RocolaOsFv3Suelta()
        {
            for (int i = 0; i < 3; i++) { if (fv3Tex[i] != IntPtr.Zero) { Tarjeta.Suelta(fv3Tex[i]); fv3Tex[i] = IntPtr.Zero; } fv3Bw[i] = fv3Bh[i] = 0; }
            fv3Ver = -1;
        }
    }

    // F14: las teclas del buscador (g1490: al abrirse, g1491: donde va cada una, g1492: la letra de las teclas)
    public partial class Form1
    {
        private partial class SearchOverlay
        {
            private bool tfFacil;   // las teclas de ahora son las del teclado facil

            // g1490 (ReiniciaNuevo, que corre cada vez que se abre el buscador): las teclas de XP o las del teclado facil, segun la funcion
            internal void RocolaOsTeclasRehaz()
            {
                bool quiero = nuevo && RocolaOsFv3.TecladoFacil;
                if (quiero != tfFacil)
                {
                    rows.Clear();
                    if (quiero)
                    {
                        AddRow("ABCDEFGHI"); AddRow("JKLMNÑOPQ"); AddRow("RSTUVWXYZ");
                        List<SearchKey> sp = new List<SearchKey>();
                        sp.Add(new SearchKey { Kind = KKind.Space, Label = "ESPACIO" });
                        sp.Add(new SearchKey { Kind = KKind.Back, Label = "BORRAR" });
                        rows.Add(sp);
                    }
                    else BuildKeys();
                    tfFacil = quiero;
                    fnS = -1f;   // la letra de las teclas se hace otra vez (g1492)
                    repW = -1;   // y el reparto
                    SelRow = quiero ? 0 : 1; SelCol = 0;
                }
                else if (tfFacil) { SelRow = 0; SelCol = 0; }   // (al abrir el buscador empieza en la A)
            }
            internal bool RocolaOsTeclasFacilActiva { get { return tfFacil; } }
            // g1492: el tamano de la letra de las teclas (24 px a escala 1; en el facil, mas grande)
            internal float RocolaOsTeclaPx(float deSiempre) { return tfFacil ? deSiempre * 1.35f : deSiempre; }

            // g1491 (LayoutKeysNuevo): donde va cada tecla del teclado facil: 3 filas de 9 letras y ESPACIO y BORRAR, repartidas en TODO el alto del teclado (mas altas que las de siempre).
            // false = las de XP
            private bool RocolaOsTeclasFacil(RepartoBusca r)
            {
                if (!tfFacil || rows.Count < 2) return false;
                int n = rows.Count;
                int h = Math.Max(4, (r.Teclado.Height - (n - 1) * r.Hueco) / n);
                for (int f = 0; f < n; f++)
                {
                    List<SearchKey> fila = rows[f];
                    int y = r.Teclado.Y + f * (h + r.Hueco);
                    if (f < n - 1)
                    {
                        int c = fila.Count, w = Math.Max(4, (r.Teclado.Width - (c - 1) * r.Hueco) / c);
                        int ancho = c * w + (c - 1) * r.Hueco, x0 = r.Teclado.X + (r.Teclado.Width - ancho) / 2;
                        for (int i = 0; i < c; i++) fila[i].R = new RectangleF(x0 + i * (w + r.Hueco), y, w, h);
                    }
                    else
                    {
                        int total = r.Teclado.Width - r.HuecoFila4 * (fila.Count - 1), x = r.Teclado.X;
                        int primera = (fila.Count == 2) ? (int)Math.Round(total * 340f / 562f) : total / Math.Max(1, fila.Count);
                        for (int i = 0; i < fila.Count; i++)
                        {
                            int w = (fila.Count == 2 && i == 1) ? total - primera : primera;
                            fila[i].R = new RectangleF(x, y, w, h);
                            x += w + r.HuecoFila4;
                        }
                    }
                }
                return true;
            }
        }
    }
}
