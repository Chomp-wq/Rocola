// LA LETRA DELANTE DE TODO Y PALABRA POR PALABRA: EL DIBUJO (sistema-49, encargo L, 4-12-2026; las decisiones del dueno sobre la maqueta de la letra,
// OBRA_49/maquetas/letra). Lo que hay aqui, todo dentro de lo de RocolaOs.LetraCielo.cs (la tarjeta; sin ganchos nuevos salvo el de la estrella):
//   1. LA LETRA POR ENCIMA DE TODO: ya no se atenua cerca de la estrella ni de la luna (LetraAlfaEn solo deja el desvanecido de arriba y abajo).
//   2. CUIDAR LA LECTURA CON LA ESTRELLA DETRAS, las dos formas: (a) un VELO oscuro suave detras del verso SOLO donde esta la estrella (o la luna): un
//      cuadrilatero con una textura radial horneada una vez (64 x 64), alfa hasta 0,45, que se desvanece en los bordes del verso; (b) la estrella MAS
//      TENUE mientras pasa por detras del verso que se canta (RocolaOsLetraEstrella.Factor, de 1 a 0,5, con cambio suave; el gancho g820 de
//      Codigo/LunaGpu.cs y g821 de Codigo/Estrella3dGpu.cs lo leen; sin letra o con la letra apagada vale 1 exacto y no cambia nada).
//   3. PALABRA POR PALABRA (forma C de la maqueta): en el verso que se canta cada palabra se llena de izquierda a derecha mientras se dice (borde suave
//      de ~10 px), y la que se esta diciendo sube un poco (0,07 de lo alto de la letra) y brilla (un halo con el mapa desenfocado). El mapa del verso NO
//      se hornea por palabra: es el mismo mapa nitido pintado en tiras por palabra con el alfa que le toca (0,42 sin decir, 1 dicha). Interruptor
//      `letra_palabras` (encendido de fabrica): apagado, el verso entero como siempre. La letra del MP3 (sin tiempos) no lleva palabra por palabra.
//   4. EL ROTULO «Letra: LRCLIB» en la fila de «A H O R A   S U E N A» del panel del reposo, chico y tenue (el 60 % de lo de antes); si no cabe ahi
//      (o el cielo vivo esta apagado y no hay capa donde pintarlo), en su sitio de antes, abajo a la derecha.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // LO QUE LA LETRA LE PIDE A LA ESTRELLA (g820/g821: el factor de su brillo)
    internal static class RocolaOsLetraEstrella
    {
        internal const float Minimo = 0.5f;            // lo mas tenue que se pone la estrella detras del verso
        internal static volatile float Factor = 1f;    // 1: como siempre (sin letra, o la letra apagada, o la estrella lejos del verso)
        // la estrella cerca de lo escrito: 1 lejos, Minimo con el disco tocando el recuadro del verso; d = distancia del centro al recuadro, r = su radio
        internal static float Objetivo(float d, float r)
        { return RocolaOsLetraModelo.Lerp(1f, Minimo, 1f - RocolaOsLetraModelo.Suave((d - r) / Math.Max(1f, r * 0.6f))); }
        // la distancia de un punto a un recuadro (0 dentro)
        internal static float Distancia(float px, float py, float x0, float y0, float x1, float y1)
        {
            float dx = Math.Max(Math.Max(x0 - px, 0f), px - x1), dy = Math.Max(Math.Max(y0 - py, 0f), py - y1);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }

    public partial class Form1
    {
        // g820 (Codigo/LunaGpu.cs, el color de la estrella): el mismo color con el alfa por el factor de la letra (1: el mismo valor, sin tocar nada);
        // el alfa de la estrella 2D sale de aqui y el de la estrella 3D de g821
        internal static uint RocolaOsLetraEstrellaColor(uint color)
        {
            float f = RocolaOsLetraEstrella.Factor * GpuPanel.RocolaOsEstrellaVela;
            if (f >= 0.999f) return color;
            uint a = (uint)(((color >> 24) & 255u) * Math.Max(0f, f) + 0.5f);
            return (a << 24) | (color & 0xFFFFFFu);
        }
    }

    // LAS PALABRAS DE UN VERSO CON SU SITIO (en pixeles del mapa, desde el borde izquierdo del texto) Y SU TIEMPO
    internal sealed class RocolaOsLetraCajas
    {
        internal int K;                 // el verso (la cosa de la columna)
        internal string[] Pal;
        internal int[] Fila;            // el renglon de cada palabra
        internal float[] X0, X1;        // de donde a donde se ve cada palabra, desde el borde izquierdo del texto (con el margen de la letra)
        internal double[] A, B;         // cuando empieza y cuando acaba de decirse
        internal bool DeLaLetra;        // true: los tiempos los trae la letra
        internal int Filas;
    }

    // LA MEDIDA DE LAS PALABRAS DENTRO DEL MAPA DE UN VERSO (con la misma letra y el mismo formato con que se dibuja)
    internal static class RocolaOsLetraMedida
    {
        private static FormatoTexto Formato(bool sinMargen)
        {
            FormatoTexto sf = new FormatoTexto(); sf.Banderas = BanderasTexto.SinPartir; sf.Vertical = Alinea.Centro; sf.Horizontal = Alinea.Cerca; sf.Corte = CorteTexto.PuntosPorLetra;
            sf.SinMargen = sinMargen; return sf;
        }
        // el margen de la izquierda que GDI+ le deja al texto (1/6 de letra en el formato normal): lo que mide de mas el normal sobre el tipografico, entre dos
        internal static float MargenIzq(Rocola.Nativo.Letra f)
        {
            AjusteLetra aj = AjusteLetra.SuaveAjustada;
            float a = TextoGdiPlus.Mide("M", f, aj, SizeF.Empty, Formato(false)).Width, b = TextoGdiPlus.Mide("M", f, aj, SizeF.Empty, Formato(true)).Width;
            return Math.Max(0f, (a - b) * 0.5f);
        }
        // CADA PALABRA DE LOS RENGLONES: donde empieza y donde acaba (px desde el borde izquierdo del texto, ya con el margen), y su renglon
        internal static void Cajas(string[] lineas, float px, out string[] pal, out int[] fila, out float[] x0, out float[] x1)
        {
            AjusteLetra aj = AjusteLetra.SuaveAjustada; FormatoTexto sf = Formato(true);
            List<string> ps = new List<string>(); List<int> fs = new List<int>(); List<float> a = new List<float>(), b = new List<float>();
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px, true))
            {
                f.Pareja = true;
                float L = MargenIzq(f);
                for (int r = 0; r < lineas.Length; r++)
                {
                    string[] t = RocolaOsLetraPalabras.Tokens(lineas[r]);
                    string pre = "";
                    for (int j = 0; j < t.Length; j++)
                    {
                        pre = j == 0 ? t[0] : pre + " " + t[j];
                        float fin = TextoGdiPlus.Mide(pre, f, aj, SizeF.Empty, sf).Width, w = TextoGdiPlus.Mide(t[j], f, aj, SizeF.Empty, sf).Width;
                        ps.Add(t[j]); fs.Add(r); a.Add(L + fin - w); b.Add(L + fin);
                    }
                }
            }
            pal = ps.ToArray(); fila = fs.ToArray(); x0 = a.ToArray(); x1 = b.ToArray();
        }
        // LO QUE MIDE DE ANCHO EL MAS ANCHO DE LOS RENGLONES (lo que se ve del texto, margen incluido)
        internal static float Ancho(string[] lineas, float px)
        {
            AjusteLetra aj = AjusteLetra.SuaveAjustada; FormatoTexto sf = Formato(true); float m = 0f;
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px, true))
            {
                f.Pareja = true;
                float L = MargenIzq(f);
                foreach (string l in lineas) if (l.Length > 0) m = Math.Max(m, L + TextoGdiPlus.Mide(l, f, aj, SizeF.Empty, sf).Width);
            }
            return m;
        }
    }

    // EL PINTOR DEL ROTULO en la capa de antes de la ficha (despues del panel del reposo): el panel lo pinta XP encima de la letra y taparia el rotulo
    internal sealed class RocolaOsLetraRotuloPintor : RocolaOsCieloPintor
    {
        internal RocolaOsLetraRotuloPintor() { Quien = "la letra: su rotulo"; Orden = RocolaOsCieloOrden.Nucleo + 20; }
        internal override void Pinta(GpuPanel p, int capa) { p.RocolaOsLetraRotulo(); }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaFicha, new RocolaOsLetraRotuloPintor()); }
    }

    internal sealed partial class GpuPanel
    {
        // ---------------------------------------------------------------- lo vivo de las palabras
        private RocolaOsLetraCajas letraCajas;                     // las palabras del verso que se canta (null: sin palabra por palabra)
        private double letraPosFrame;                              // la posicion de la letra en este cuadro (la de Prepara, para Pinta)
        private float[] letraAn;                                   // lo que mide de ancho cada verso (px a escala 1)
        private float letraEstF = 1f;                              // el factor de la estrella, suavizado
        private IntPtr letraVeloTex; private GpuStarfield letraVeloDe;
        private bool letraRotuloCabe;                              // true: el rotulo cabe en la fila de AHORA SUENA (si ademas hay capas, lo pinta la capa y no abajo a la derecha)
        private float letraRotCasaX = -1;                           // donde empieza con la marquita de la musica de la casa delante (-1: no cabe)
        private float letraRotX, letraRotY;                        // donde empieza el texto del rotulo en el panel (px de pantalla; la y es el centro del renglon)
        private int letraRotW = -1, letraRotH, letraRotI; private string letraRotTexto;   // (Width, Height, idleH y el texto) para los que se calculo
        private readonly float[] letraVx = new float[4], letraVy = new float[4];
        internal bool LetraRotuloLejos { get { return letraRotuloCabe && RocolaOsCielo.Va; } }
        private readonly float[] letraTx = new float[10], letraTa = new float[10];

        // ---------------------------------------------------------------- lo de la estrella y la luna en este cuadro
        private void LetraEstrellaSitio()
        {
            float emph = LunaProtagonista ? Math.Max(MoonEmphasis(Form1.RocolaOsDimEstrella(Dim), true), idleBlend) : 0;
            float sr = DetailedMoonDiameter(Height, emph) * MoonSceneScale(idleBlend, LunaActiva) * .5f;
            PointF sc = LunaActiva ? StarSceneCenter() : DetailedMoonCenter(Width, Height, moonMotionTime, idleBlend, IdleRise, false);
            starLx = Math.Max(sr, Math.Min(Width - sr, sc.X)); starLy = Math.Max(sr, Math.Min(StatusTopY - sr, sc.Y)); starLr = sr;
            if (!RocolaOsCieloLuna.EsB) Form1.SitioLuna(Width, Height, out moonLx, out moonLy, out moonLr);
            else if (!RocolaOsCieloLuna.LunaDeAhora(RocolaOsCielo.Escena, out moonLx, out moonLy, out moonLr)) moonLr = 0f;
        }
        // EL FACTOR DE LA ESTRELLA (Prepara, cada cuadro): tenue mientras el disco toca el recuadro del verso que se canta; cambio suave (0,3 s al bajar, 0,15 al volver)
        private void LetraEstrellaPrepara(double dt, bool hay, float y, float alto, float ancho, float alfaLetra)
        {
            float meta = 1f;
            if (hay)
            {
                LetraEstrellaSitio();
                float d = RocolaOsLetraEstrella.Distancia(starLx, starLy, gL - gPx * 0.3f, y, gL + ancho + gPx * 0.3f, y + alto);
                meta = 1f - (1f - RocolaOsLetraEstrella.Objetivo(d, starLr)) * Math.Max(0f, Math.Min(1f, alfaLetra));
            }
            float tau = meta < letraEstF ? 0.3f : 0.15f;
            letraEstF += (meta - letraEstF) * (float)(1.0 - Math.Exp(-Math.Max(0.0, dt) / tau));
            if (Math.Abs(letraEstF - meta) < 0.004f) letraEstF = meta;
            RocolaOsLetraEstrella.Factor = letraEstF;
        }

        // ---------------------------------------------------------------- las palabras del verso que se canta
        // (Prepara) las cajas de las palabras del verso k, una vez por verso: la medida (con la letra de XP) y el tiempo de cada una
        private void LetraCajasPrepara(int k, RocolaOsLetra l, double total)
        {
            if (letraCajas != null && letraCajas.K == k) return;
            letraCajas = null;
            if (letraRen == null || k < 0 || k >= letraIt.N || letraIt.Verso[k] < 0 || letraRen[k + 1] == null) return;
            int v = letraIt.Verso[k];
            if (l.Versos[v].Length > 600) return;   // (la 65) toda la letra en un solo verso (en pantalla caben unas 160): medirla palabra por palabra crece al cuadrado y para la pantalla (4000 letras: 0,1 s o mas); va el verso entero
            string[] pal; double[] a, b;
            bool deLa = RocolaOsLetraPalabras.TiemposDe(l, v, total, out pal, out a, out b);
            RocolaOsLetraCajas c = new RocolaOsLetraCajas { K = k, A = a, B = b, DeLaLetra = deLa, Filas = letraRen[k + 1].Length };
            string[] pm; int[] fila; float[] x0, x1;
            RocolaOsLetraMedida.Cajas(letraRen[k + 1], gPx, out pm, out fila, out x0, out x1);
            if (pm.Length != pal.Length) return;   // (el verso partido no cuadra con sus palabras: sin palabra por palabra, el verso entero)
            c.Pal = pm; c.Fila = fila; c.X0 = x0; c.X1 = x1;
            letraCajas = c;
        }

        // (Pinta) EL VERSO QUE SE CANTA, PALABRA POR PALABRA. x0, y0: donde cae la esquina de arriba a la izquierda del mapa en pantalla; s: su escala; aTot: su alfa.
        // Primero todas las tiras del mapa nitido (cada palabra con su alfa), despues el halo de la que se dice (otra textura: otro envio)
        private void LetraPalabras(GpuStarfield st, RocolaOsLetraLinea ln, RocolaOsLetraCajas c, float x0, float y0, float s, float aTot)
        {
            double t = letraPosFrame;
            float h = Math.Max(3f, gPx * 0.12f) * s, pad = gPad;
            float suben = gPx * RocolaOsLetraPalabras.SubeEm * s;
            // (la 65) entre dos renglones se corta donde no hay letra ni orilla: la «g» con su filo negro baja hasta 1,23 de la letra y el acento de una mayuscula de
            // abajo empieza en 1,26. Cortando justo en 1,2, a la «g» se le movia la punta al subir la palabra de abajo
            float corte = gPx * 0.04f;
            bool halo = false;
            LetraRecorte(ln, x0, y0, s);
            for (int pasada = 0; pasada < 2; pasada++)
            {
                letraDiaPal = pasada == 0 && RocolaOsLetraDia.K > 0f;   // (la 65) de dia, lo cantado en dorado
                if (pasada == 1 && (!halo || ln.TexN == IntPtr.Zero)) break;
                if (pasada == 1) letraTinte = RocolaOsLetraDia.Color(1f, 0xFFFFFFu);
                for (int r = 0; r < c.Filas; r++)
                {
                    float by0 = r == 0 ? y0 : y0 + (pad + r * gLh + corte) * s, by1 = r == c.Filas - 1 ? y0 + ln.HA * s : y0 + (pad + (r + 1) * gLh + corte) * s;
                    int j0 = -1, j1 = -1;
                    for (int j = 0; j < c.Pal.Length; j++) if (c.Fila[j] == r) { if (j0 < 0) j0 = j; j1 = j; }
                    if (j0 < 0) { if (pasada == 0) LetraBanda(st, ln, x0, y0, s, 0f, ln.WA, by0, by1, letraDiaPal ? aTot : aTot * RocolaOsCnLz.SinDecir(RocolaOsLetraPalabras.AlfaSinDecir)); continue; }
                    for (int j = j0; j <= j1; j++)
                    {
                        float tx0 = x0 + (pad + c.X0[j]) * s, tx1 = x0 + (pad + c.X1[j]) * s;
                        float izq = j == j0 ? x0 : (x0 + (pad + c.X1[j - 1]) * s + tx0) * 0.5f, der = j == j1 ? x0 + ln.WA * s : (tx1 + x0 + (pad + c.X0[j + 1]) * s) * 0.5f;
                        float sube = RocolaOsLetraPalabras.Sube(t, c.A[j], c.B[j]);
                        float up = suben * sube;
                        // (la 59, viva_notas) la palabra que el cantante sostiene: sube un poco mas y brilla mientras dura
                        double nk = RocolaOsViva.Notas && c.DeLaLetra ? RocolaOsLetraPalabras.Sostiene(t, c.A[j], c.B[j]) : -1;
                        if (nk >= 0)
                        {
                            float arco = (float)Math.Sin(Math.PI * nk);
                            up = Math.Max(up, arco * 5f * s);
                            if (pasada == 0) LetraNota(st, tx0, tx1, (by0 + by1) * 0.5f - up, (float)nk, arco * (.8f + .2f * (float)Math.Sin(t * 9.0)) * aTot, s);
                        }
                        if (pasada == 1)
                        {   // el halo: el mapa desenfocado, mas tenue hacia los lados
                            if (sube <= 0.01f) continue;
                            float m = gPx * 0.35f * s;
                            letraTx[0] = tx0 - m; letraTa[0] = 0f; letraTx[1] = tx0; letraTa[1] = 0.5f * sube; letraTx[2] = tx1; letraTa[2] = 0.5f * sube; letraTx[3] = tx1 + m; letraTa[3] = 0f;
                            LetraTira(st, ln.TexN, x0, y0, s, ln.WN, ln.HN, ln.UN, ln.VN, letraTx, letraTa, 4, by0, by1, up, aTot);
                            continue;
                        }
                        if (sube > 0.01f) halo = true;
                        float p = RocolaOsLetraPalabras.Llenado(t, c.A[j], c.B[j]);
                        float centro = tx0 - h + p * (tx1 - tx0 + 2 * h);   // (el borde suave va de centro - h a centro + h: con p = 0 queda todo a la izquierda del texto, con p = 1 a la derecha)
                        // los puntos de la tira: el borde izquierdo de su caja, el texto, el borde suave y el borde derecho; la alfa de cada uno
                        float gI = p > 0.0005f ? 1f : 0f, gD = p >= 0.9995f ? 1f : 0f;
                        int n = 0;
                        letraTx[n] = izq; letraTa[n++] = Mezcla(gI);
                        letraTx[n] = tx0; letraTa[n++] = Mezcla(Cobertura(tx0, centro, h));
                        float ca = Math.Max(tx0, Math.Min(tx1, centro - h)), cb = Math.Max(tx0, Math.Min(tx1, centro + h));
                        if (ca > letraTx[n - 1] + 0.01f && ca < tx1 - 0.01f) { letraTx[n] = ca; letraTa[n++] = Mezcla(Cobertura(ca, centro, h)); }
                        if (cb > letraTx[n - 1] + 0.01f && cb < tx1 - 0.01f) { letraTx[n] = cb; letraTa[n++] = Mezcla(Cobertura(cb, centro, h)); }
                        if (tx1 > letraTx[n - 1] + 0.01f) { letraTx[n] = tx1; letraTa[n++] = Mezcla(Cobertura(tx1, centro, h)); }
                        if (der > letraTx[n - 1] + 0.01f) { letraTx[n] = der; letraTa[n++] = Mezcla(gD); }
                        if (n < 2) continue;
                        LetraTira(st, ln.TexA, x0, y0, s, ln.WA, ln.HA, ln.UA, ln.VA, letraTx, letraTa, n, by0, by1, up, aTot);
                    }
                }
                LetraRemata(st);
            }
            recLn = null; letraDiaPal = false; letraTinte = 0xFFFFFFu;
        }
        // el brillo de la nota sostenida (debajo de las letras): una luz calida que avanza con la voz y otra azulada sobre la palabra
        private void LetraNota(GpuStarfield st, float tx0, float tx1, float cy, float k, float br, float s)
        {
            float an = tx1 - tx0;
            if (br <= .01f || cy < gTop || cy > letraBot) return;
            st.GlowBatchBegin(2);
            st.GlowBatchAdd(tx0 + an * k, cy, an * .55f + 30f * s, 48f * s, ((uint)(153f * Math.Min(1f, br)) << 24) | 0x00FFECC8u);
            st.GlowBatchAdd(tx0 + an * .5f, cy, an * .75f, 40f * s, ((uint)(107f * Math.Min(1f, br)) << 24) | 0x00BECDFFu);
            st.GlowBatchEnd();
        }
        // lo que se ve de la parte de una palabra: 0 sin decir (0,42) a 1 dicha
        private float Mezcla(float cobertura) { return letraDiaPal ? cobertura : MezclaNoche(cobertura); }   // (la 65: de dia, la alfa y el color los pone RocolaOs.LetraDia.cs)
        private static float MezclaNoche(float cobertura) { float a = RocolaOsCnLz.SinDecir(RocolaOsLetraPalabras.AlfaSinDecir); return a + (1f - a) * cobertura; }
        // cuanto de la palabra esta dicho en x (0 a 1), con el borde suave de 2 h centrado en 'centro' (lo dicho queda a la izquierda)
        private static float Cobertura(float x, float centro, float h) { return Math.Max(0f, Math.Min(1f, (centro + h - x) / (2f * h))); }
        // una banda de un renglon sin palabras (lo que sobra): todo con la alfa de lo no dicho
        private void LetraBanda(GpuStarfield st, RocolaOsLetraLinea ln, float x0, float y0, float s, float desde, float hasta, float ya, float yb, float mult)
        {
            letraTx[0] = x0 + desde * s; letraTx[1] = x0 + hasta * s; letraTa[0] = letraTa[1] = letraDiaPal ? 0f : 1f;
            LetraTira(st, ln.TexA, x0, y0, s, ln.WA, ln.HA, ln.UA, ln.VA, letraTx, letraTa, 2, ya, yb, 0f, mult);
        }

        // ---------------------------------------------------------------- una tira de un mapa
        // UNA TIRA de la textura: de xs[0] a xs[n-1] con la alfa al[i] en cada punto xs[i], en las y de ya a yb (sin subir; 'up' sube lo dibujado y NO lo que
        // se toma del mapa), recortada a la columna y partida en tiras por el desvanecido de arriba y abajo. X0, Y0, esc: donde cae el mapa en pantalla y su escala
        private void LetraTira(GpuStarfield st, IntPtr tex, float X0, float Y0, float esc, float anchoMapa, float altoMapa, float uMax, float vMax, float[] xs, float[] al, int n,
            float ya, float yb, float up, float mult)
        {
            if (n < 2 || mult <= 0.004f) return;
            if (letraBatchN > 0 && letraTexPend != tex) LetraManda(st, letraTexPend);
            if (up > recSube) recSube = up; if (up < recBaja) recBaja = up;
            float yaC = Math.Max(ya - up, gTop), ybC = Math.Min(yb - up, letraBot);
            if (ybC <= yaC) return;
            int ny = LetraCortes(yaC, ybC);
            float du = uMax / (anchoMapa * esc), dv = vMax / (altoMapa * esc);
            for (int j = 0; j + 1 < ny; j++)
            {
                float yt = letraYs[j], yu = letraYs[j + 1];
                float va = (yt + up - Y0) * dv, vb = (yu + up - Y0) * dv;
                for (int i = 0; i + 1 < n; i++)
                {
                    float xa = xs[i], xb = xs[i + 1];
                    if (xb <= xa) continue;
                    if (letraBatchN + 6 > letraBatch.Length) LetraManda(st, tex);
                    float ua = (xa - X0) * du, ub = (xb - X0) * du;
                    uint c00 = LetraDiaCol(yt, mult, al[i]), c10 = LetraDiaCol(yt, mult, al[i + 1]), c11 = LetraDiaCol(yu, mult, al[i + 1]), c01 = LetraDiaCol(yu, mult, al[i]);
                    Tarjeta.Vtx[] q = letraBatch; int o = letraBatchN;
                    q[o] = LetraVt(xa, yt, ua, va, c00); q[o + 1] = LetraVt(xb, yt, ub, va, c10); q[o + 2] = LetraVt(xb, yu, ub, vb, c11);
                    q[o + 3] = q[o]; q[o + 4] = q[o + 2]; q[o + 5] = LetraVt(xa, yu, ua, vb, c01);
                    letraBatchN += 6;
                }
            }
            // (lo que quede sin mandar se manda al acabar la pieza: LetraRemata; con otra textura antes, arriba)
            letraTexPend = tex;
        }
        private IntPtr letraTexPend;
        private void LetraRemata(GpuStarfield st)
        {
            if (letraBatchN > 0 && letraTexPend != IntPtr.Zero) LetraManda(st, letraTexPend);
            letraBatchN = 0; letraTexPend = IntPtr.Zero; recSube = recBaja = 0f;
        }
        // (la 60) SOLO LO QUE TIENE ALGO: el mapa de un verso mide el ancho de la columna y su margen; la tarjeta recorta lo pendiente al rectangulo escrito
        // (con un texel del filtrado y un punto de sobra, y lo que suben las palabras). El dibujo es el mismo: dentro del recorte sale igual, bit a bit
        private RocolaOsLetraLinea recLn; private float recX, recY, recS, recSube, recBaja;
        private void LetraRecorte(RocolaOsLetraLinea ln, float x0, float y0, float s) { recLn = ln; recX = x0; recY = y0; recS = s; recSube = recBaja = 0f; }
        private void LetraManda(GpuStarfield st, IntPtr tex)
        {
            int n = letraBatchN / 3; letraBatchN = 0;
            if (recLn == null || RocolaOsTrozos60.Entero) { st.DrawTexturedBatch(tex, letraBatch, n); return; }
            Rectangle c = tex == recLn.TexA ? recLn.CajaA : recLn.CajaN;
            if (c.Width <= 0) return;
            bool recorta = st.Dispositivo.RocolaOsRecorta((int)Math.Floor(recX + (c.Left - 1) * recS) - 1, (int)Math.Floor(recY + (c.Top - 1) * recS - recSube) - 1,
                (int)Math.Ceiling(recX + (c.Right + 1) * recS) + 1, (int)Math.Ceiling(recY + (c.Bottom + 1) * recS - recBaja) + 1);
            st.DrawTexturedBatch(tex, letraBatch, n);
            if (recorta) st.Dispositivo.RocolaOsRecortaFin();
        }
        // los cortes en y del desvanecido de arriba y de abajo de la columna (llena letraYs; devuelve cuantos puntos)
        private int LetraCortes(float ya, float yb)
        {
            int ny = 0; letraYs[ny++] = ya;
            for (int q = 1; q <= 4; q++) { float yy = gTop + gFade * q / 4f; if (yy > ya + 0.5f && yy < yb - 0.5f) letraYs[ny++] = yy; }
            for (int q = 4; q >= 1; q--) { float yy = letraBot - gFade * q / 4f; if (yy > letraYs[ny - 1] + 0.5f && yy < yb - 0.5f) letraYs[ny++] = yy; }
            letraYs[ny++] = yb;
            return ny;
        }

        // ---------------------------------------------------------------- el velo bajo el verso
        private void LetraHorneaVelo()
        {
            GpuStarfield st = letraEstrellas; if (st == null) return;
            SKBitmap bmp = LetraVeloMapa(false);
            float u, v; letraVeloTex = st.CreateOverlay(bmp, out u, out v); letraVeloU = u; letraVeloV = v; letraVeloDe = st; bmp.Dispose(); letraHorneados++;
        }
        // (la 60) los puntos se escriben directo en el mapa (premultiplicado: negro con su alfa); SKBitmap.SetPixel armaba un lienzo por punto: 4 ms de una vez al
        // entrar al modo extendido. 'comoAntes': la prueba (--prueba-memo-mallas) compara los dos mapas byte a byte.
        internal static unsafe SKBitmap LetraVeloMapa(bool comoAntes)
        {
            const int N = 64;
            SKBitmap bmp = Mapas.Nuevo(N, N); byte* p = (byte*)bmp.GetPixels(); int paso = bmp.RowBytes; if (p == null) comoAntes = true;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f, rn = (float)Math.Sqrt(dx * dx + dy * dy);
                    // (una meseta hasta 0,55 del radio y de ahi se desvanece suave hasta 0 en el borde: donde esta el cuerpo, el velo entero)
                    float f = rn < 0.55f ? 1f : 1f - RocolaOsLetraModelo.Suave((rn - 0.55f) / 0.45f);
                    byte a = (byte)Math.Max(0, Math.Min(255, (int)(255f * f + 0.5f)));
                    if (comoAntes) bmp.SetPixel(x, y, new SKColor(0, 0, 0, a)); else *(uint*)(p + y * paso + x * 4) = (uint)a << 24;
                }
            return bmp;
        }
        private float letraVeloU, letraVeloV;
        // EL VELO DE UN VERSO: donde el disco (cx, cy, radio R) cae dentro del recuadro del verso (xa a xb, ya a yb), con los bordes del recuadro que se desvanecen
        private void LetraVeloUno(GpuStarfield st, float cx, float cy, float R, float alfa, float xa, float xb, float ya, float yb, float fx, float fy)
        {
            float x0 = Math.Max(xa, cx - R), x1 = Math.Min(xb, cx + R), y0 = Math.Max(ya, cy - R), y1 = Math.Min(yb, cy + R);
            if (x1 <= x0 + 0.5f || y1 <= y0 + 0.5f) return;
            y0 = Math.Max(y0, gTop); y1 = Math.Min(y1, letraBot);
            if (y1 <= y0 + 0.5f) return;
            // (los puntos de la rejilla: los bordes y donde acaban los desvanecidos de los lados del verso)
            float[] xs = letraVx, ys = letraVy; int nx = 0, ny = 0;
            xs[nx++] = x0; if (xa + fx > x0 + 0.5f && xa + fx < x1 - 0.5f) xs[nx++] = xa + fx; if (xb - fx > xs[nx - 1] + 0.5f && xb - fx < x1 - 0.5f) xs[nx++] = xb - fx; xs[nx++] = x1;
            ys[ny++] = y0; if (ya + fy > y0 + 0.5f && ya + fy < y1 - 0.5f) ys[ny++] = ya + fy; if (yb - fy > ys[ny - 1] + 0.5f && yb - fy < y1 - 0.5f) ys[ny++] = yb - fy; ys[ny++] = y1;
            float du = letraVeloU / (2f * R), dv = letraVeloV / (2f * R);
            letraBatchN = 0;
            for (int j = 0; j + 1 < ny; j++)
                for (int i = 0; i + 1 < nx; i++)
                {
                    float xA = xs[i], xB = xs[i + 1], yT = ys[j], yU = ys[j + 1];
                    uint c00 = VeloCol(xA, yT, alfa, xa, xb, ya, yb, fx, fy), c10 = VeloCol(xB, yT, alfa, xa, xb, ya, yb, fx, fy), c11 = VeloCol(xB, yU, alfa, xa, xb, ya, yb, fx, fy), c01 = VeloCol(xA, yU, alfa, xa, xb, ya, yb, fx, fy);
                    float ua = (xA - (cx - R)) * du, ub = (xB - (cx - R)) * du, va = (yT - (cy - R)) * dv, vb = (yU - (cy - R)) * dv;
                    Tarjeta.Vtx[] q = letraBatch; int o = letraBatchN;
                    q[o] = LetraVt(xA, yT, ua, va, c00); q[o + 1] = LetraVt(xB, yT, ub, va, c10); q[o + 2] = LetraVt(xB, yU, ub, vb, c11);
                    q[o + 3] = q[o]; q[o + 4] = q[o + 2]; q[o + 5] = LetraVt(xA, yU, ua, vb, c01);
                    letraBatchN += 6;
                }
            if (letraBatchN > 0) st.DrawTexturedBatch(letraVeloTex, letraBatch, letraBatchN / 3);
            letraBatchN = 0;
        }
        private uint VeloCol(float x, float y, float alfa, float xa, float xb, float ya, float yb, float fx, float fy)
        {
            float a = alfa * RocolaOsLetraModelo.Suave((x - xa) / fx) * RocolaOsLetraModelo.Suave((xb - x) / fx) * RocolaOsLetraModelo.Suave((y - ya) / fy) * RocolaOsLetraModelo.Suave((yb - y) / fy)
                * RocolaOsLetraModelo.Mascara(y, gTop, letraBot, gFade);
            return ((uint)Math.Max(0, Math.Min(255, (int)(255f * a + 0.5f))) << 24) | 0xFFFFFFu;
        }
        // EL VELO DE LA ESTRELLA (y el de la luna) detras de un verso: y es su borde de arriba; alto, lo que mide; ancho, lo que mide de ancho el texto (a escala 1); s, la escala; a, su alfa
        private void LetraVelo(GpuStarfield st, float y, float alto, float ancho, float s, float a)
        {
            if (letraVeloTex == IntPtr.Zero || !ReferenceEquals(letraVeloDe, st) || a <= 0.01f) return;
            float xa = gL - gPx * 0.3f, xb = gL + ancho * s + gPx * 0.3f, ya = y - gLh * 0.15f, yb = y + alto + gLh * 0.15f, fx = gPx * 0.45f, fy = gLh * 0.4f;
            LetraVeloUno(st, starLx, starLy, starLr * 1.6f, 0.45f * a, xa, xb, ya, yb, fx, fy);
            if (moonLr > 0f) LetraVeloUno(st, moonLx, moonLy, moonLr * 1.6f, 0.35f * a, xa, xb, ya, yb, fx, fy);
        }

        // ---------------------------------------------------------------- el rotulo «Letra: ...»
        // DONDE VA EL ROTULO EN LA FILA DE «A H O R A   S U E N A»: a la derecha del rotulo de XP (el del panel: su letra de 15 x escala px en (24, 12)); cabe o no
        // (se calcula una vez por tamano de pantalla, de panel y de texto)
        private void LetraRotuloSitio(float textoAncho)
        {
            if (letraRotW == Width && letraRotH == Height && letraRotI == idleH && ReferenceEquals(letraRotTexto, letraCreditoTexto)) return;
            letraRotW = Width; letraRotH = Height; letraRotI = idleH; letraRotTexto = letraCreditoTexto; letraRotuloCabe = false; letraRotCasaX = -1;
            try
            {
                if (idleH < 40 || Width < 200) return;
                float scale = Math.Max(.8f, Math.Min(1.3f, idleH / 260f));
                int split = (int)(Width * .52f);
                float labelW;
                using (Rocola.Nativo.Letra small = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), 15 * scale, true))
                {
                    FormatoTexto line = new FormatoTexto(); line.Corte = CorteTexto.PuntosPorLetra; line.Banderas = BanderasTexto.SinPartir;
                    labelW = TextoGdiPlus.Mide("A H O R A   S U E N A", small, AjusteLetra.SuaveAjustada, SizeF.Empty, line).Width;
                }
                if (RocolaOsVista59.Reposo) labelW = GpuPanel.IdleCoverRect(Width, idleH).Right + 20 - 24 - 12 * scale;   // (la 59) el letrero grande va encima de la portada: esta fila empieza donde el titulo
                float x = 24 + labelW + 15 * scale * 0.9f;
                if (x + textoAncho > split - 16) return;
                letraRotX = x; letraRotY = RocolaOsVista59.Reposo ? RocolaOsRep59.LetreroY(Width, idleH) : 12 + 15 * scale * 0.6f;   // (el centro del renglon del rotulo de XP: su letra mide 15 x escala y arranca en y = 12)
                letraRotuloCabe = true;
                // (la sesion al juntar con la musica de la casa, 5-12-2026) con «★ Puesta por la casa» en la misma fila (g833: empieza a 16 x escala del rotulo
                // de XP y mide su texto + 20 x escala), el rotulo de la letra va detras de ella; si ahi no cabe, no se pinta mientras suene la de la casa
                using (Rocola.Nativo.Letra small = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), 15 * scale, true))
                {
                    float mw = TextoGdiPlus.Mide(RocolaOsCasaPildora.Marquita, small, AjusteLetra.SuaveAjustada, SizeF.Empty, null).Width + 20 * scale;
                    float xc = 24 + labelW + 16 * scale + mw + 15 * scale * 0.9f;
                    letraRotCasaX = xc + textoAncho > split - 16 ? -1 : xc;
                }
            }
            catch { letraRotuloCabe = false; }
        }
        // lo que dibuja la capa de antes de la ficha: el rotulo, si va en el panel (el panel lo pinta XP justo antes)
        internal void RocolaOsLetraRotulo()
        {
            if (!letraVa || letraAlfa <= 0.004f || !LetraRotuloLejos || letraCreditoTex == IntPtr.Zero) return;
            GpuStarfield st = letraEstrellas; if (st == null || !ReferenceEquals(st, stars) || !ReferenceEquals(letraCreditoDe, st)) return;
            float a = Math.Min(1f, idleBlend) * letraAlfa;
            if (a <= 0.004f) return;
            float pad = RocolaOsLetraHornea.Margen(letraCreditoPx);
            float rx = letraRotX;
            if (RocolaOsCasaReg.EnPantalla) { if (letraRotCasaX < 0) return; rx = letraRotCasaX; }   // (la marquita «★ Puesta por la casa» va antes)
            float x = rx - pad, yc = StatusTopY + letraRotY;
            DibujaRotulo(st, x, yc - letraCreditoH * 0.5f, a * 0.6f);
        }
        // el rotulo (su mapa ya horneado) con su esquina de arriba a la izquierda en (x, y)
        private void DibujaRotulo(GpuStarfield st, float x, float y, float alfa)
        {
            int a = (int)(190f * alfa + 0.5f); if (a <= 0) return;
            uint c = ((uint)Math.Min(255, a) << 24) | 0xDDE4FFu;
            letraQuad[0] = LetraVt(x, y, 0, 0, c); letraQuad[1] = LetraVt(x + letraCreditoW, y, letraCreditoU, 0, c);
            letraQuad[2] = LetraVt(x + letraCreditoW, y + letraCreditoH, letraCreditoU, letraCreditoV, c); letraQuad[5] = LetraVt(x, y + letraCreditoH, 0, letraCreditoV, c);
            letraQuad[3] = letraQuad[0]; letraQuad[4] = letraQuad[2];
            st.DrawQuad(letraCreditoTex, letraQuad);
        }
        private float letraCreditoPx;
    }
}
