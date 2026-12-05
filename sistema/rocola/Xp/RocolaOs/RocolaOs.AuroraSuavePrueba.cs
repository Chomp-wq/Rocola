// LA ORDEN `rocola-xp --prueba-aurora-suave` (sistema-49, encargo AU): comprobaciones y costo de la suavidad de la aurora (RocolaOs.AuroraSuave.cs), con
// datos inventados y sin pantalla. Comprueba (BIEN/MAL por cada una): que con 144 trozos la media de la silueta es la de XP y no se toca nada; que con
// 216 y 288 la media abarca el MISMO ancho en pixeles (la forma es la misma, solo mas fina); que la malla de la cortina llega de un borde a otro sin huecos
// ni costuras en cada nivel; que las lineas de la aurora G cubren toda la pantalla; y mide lo que cuesta armar cada pieza en cada nivel.
//   ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-aurora-suave
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsAuroraSuavePrueba
    {
        [ModuleInitializer]
#pragma warning disable CA2255
        internal static void Registra()
#pragma warning restore CA2255
        {
            RocolaOsOrdenes.Si("--prueba-aurora-suave", a => GpuPanel.RocolaOsSuavePrueba());
        }
    }

    internal sealed partial class GpuPanel
    {
        private static int sBien, sMal;
        private static void SiSuave(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) sBien++; else sMal++; }

        // la silueta de prueba: tres lomas anchas y una punta fina, en funcion de la posicion en pantalla (0 a 1), para poder muestrearla con cualquier malla
        private static float SiluetaSuave(float fx)
        {
            float h = 150f + 70f * (float)Math.Sin(fx * 9.0) + 30f * (float)Math.Sin(fx * 31.0);
            float d = (fx - 0.62f) / 0.012f; h += 90f * (float)Math.Exp(-d * d);
            return h;
        }

        // cuanto queda del pico de una loma fina (una campana de 7 px de sigma) tras la media de la silueta con la malla que vale: con el mismo ancho en
        // pixeles que hoy, queda lo mismo (una media mas estrecha la dejaria mas alta)
        private static float PicoSuave(int cols)
        {
            float[] src = new float[cols + 1], dst = new float[cols + 1];
            float px = 1024f / cols; int mitad = cols / 2;
            for (int i = 0; i <= cols; i++) { float d = (i - mitad) * px / 7f; src[i] = 100f * (float)Math.Exp(-0.5 * d * d); }
            AurSuaviza(src, dst);
            return dst[mitad];
        }

        internal static int RocolaOsSuavePrueba()
        {
            sBien = 0; sMal = 0;
            int[] cols = RocolaOsAuroraSuave.ColsDe;
            float ancho = 1024f, baseY = 640f;
            int vueltas = 400;
            try
            {
                SiSuave("sin el cielo vivo, el nivel de los ajustes es 0 y los trozos son los de XP (144)", RocolaOsAuroraSuave.ColsAhora() == 144 && cols[0] == 144);
                SiSuave("de fabrica la suavidad es Suave (1) cuando la clave no esta en el archivo (sin clave en rocola_os.txt)", RocolaOsAuroraSuave.NivelClave() == 1 && (RocolaOs.ClaveDe(RocolaOsAuroraSuave.Clave) == null || RocolaOs.ClaveDe(RocolaOsAuroraSuave.Clave).DeFabrica == "1"));
                RocolaOsAuroraSuave.LigeraForzada = 1; bool l1 = RocolaOsAuroraSuave.Ligera(), n1 = RocolaOsAuroraSuave.NivelAjuste() == 0 && RocolaOsAuroraSuave.NivelClave() == 1;
                RocolaOsAuroraSuave.LigeraForzada = 0; bool l0 = !RocolaOsAuroraSuave.Ligera();
                RocolaOsAuroraSuave.LigeraForzada = -1;
                SiSuave("con «Calidad de la imagen: Ligera» la suavidad que vale es 0 (Como hoy) y el mando conserva lo guardado (1)", l1 && n1 && l0);
                SiSuave("el paso de las lineas de la aurora G: 12, 9 y 6 px (16, 12 y 8 con AuroraLigera)", PasosBien());
                for (int nivel = 0; nivel < 3; nivel++)
                {
                    int c = cols[nivel]; RocolaOsAuroraSuave.Cols = c;
                    string nom = "[" + (nivel == 0 ? "Como hoy" : nivel == 1 ? "Suave" : "Muy suave") + ", " + c + " trozos] ";
                    int puntos = c + 1;
                    SiSuave(nom + "AurCols, AurContCols y AurBrilloVtx siguen al nivel", AurCols == c && AurContCols == 2 * c && AurBrilloVtx == (4 * 2 * c + 5 * 36) * 6);
                    // la media de la silueta
                    float[] hs = new float[puntos], liso = new float[puntos], xp = new float[puntos];
                    for (int i = 0; i < puntos; i++) hs[i] = SiluetaSuave((float)i / c);
                    AurSuaviza(hs, liso);
                    if (nivel == 0)
                    {
                        // la de XP, escrita aqui tal cual (1-4-6-4-1 sobre cinco columnas): igual bit a bit
                        int nn = c; bool igual = true;
                        for (int i = 0; i <= nn; i++)
                        {
                            int ia = i - 2; if (ia < 0) ia = 0; int ib = i - 1; if (ib < 0) ib = 0; int ic = i + 1; if (ic > nn) ic = nn; int id = i + 2; if (id > nn) id = nn;
                            float v = (hs[ia] + 4f * hs[ib] + 6f * hs[i] + 4f * hs[ic] + hs[id]) * 0.0625f;
                            if (BitConverter.SingleToInt32Bits(v) != BitConverter.SingleToInt32Bits(liso[i])) igual = false;
                        }
                        SiSuave(nom + "la media de la silueta es la de XP, bit a bit", igual);
                    }
                    else
                    {
                        float[] h144 = new float[145], l144 = new float[145];
                        RocolaOsAuroraSuave.Cols = 144;
                        for (int i = 0; i <= 144; i++) h144[i] = SiluetaSuave(i / 144f);
                        AurSuaviza(h144, l144);
                        RocolaOsAuroraSuave.Cols = c;
                        // la misma silueta alisada, vista a cada pixel: la media fina debe dar lo de la gruesa (la forma no cambia), con una diferencia de pocos px de alto
                        float dif = 0f;
                        for (int i = 4; i <= c - 4; i++)
                        {
                            float p = i * 144f / c; int i0 = (int)p; float u = p - i0; float gr = i0 >= 144 ? l144[144] : l144[i0] + (l144[i0 + 1] - l144[i0]) * u;
                            dif = Math.Max(dif, Math.Abs(gr - liso[i]));
                        }
                        SiSuave(nom + "la silueta alisada coincide con la de hoy (mayor diferencia " + dif.ToString("0.00") + " px de alto, la forma mide 300)", dif < 4f);
                        float f = PicoSuave(c); RocolaOsAuroraSuave.Cols = 144; float f0 = PicoSuave(144); RocolaOsAuroraSuave.Cols = c;
                        SiSuave(nom + "una loma fina de 7 px queda al mismo pico que hoy (" + f.ToString("0.0") + " frente a " + f0.ToString("0.0") + " de 100)", Math.Abs(f - f0) < f0 * 0.05f);
                        float[] k = new float[puntos], kd = new float[puntos]; for (int i = 0; i < puntos; i++) k[i] = 123.5f;
                        AurSuaviza(k, kd); bool cte = true; for (int i = 0; i < puntos; i++) if (Math.Abs(kd[i] - 123.5f) > 0.01f) cte = false;
                        SiSuave(nom + "una altura pareja queda pareja (la media no sube ni baja nada)", cte);
                    }
                    // las tablas de pesos de las ocho bandas
                    PerfilColumna[] ps = RocolaOsPerfil(false), pd = RocolaOsPerfil(true);
                    SiSuave(nom + "las tablas de pesos por columna tienen " + puntos + " renglones", ps.Length == puntos && pd.Length == puntos);
                    float[] b8 = { .9f, .1f, .8f, .2f, .7f, .3f, .6f, .4f }; bool perf = true;
                    for (int i = 0; i <= c; i++) { float v = AurPerfilColumna(b8, i, false), w = AurPerfilColumna(b8, i, true); if (!(v >= 0f && v <= 1f && w >= 0f && w <= 1f)) perf = false; }
                    SiSuave(nom + "el perfil de las ocho bandas da de 0 a 1 en todas las columnas", perf);
                    // la malla de la cortina: sin huecos ni costuras
                    uint[] cor = new uint[(AurFilas + 1) * puntos], suelo = new uint[(AurSuelo + 1) * puntos];
                    float[] a = new float[puntos], r = new float[puntos];
                    for (int i = 0; i < puntos; i++) { a[i] = 0.6f; r[i] = 1f; for (int q = 0; q <= AurFilas; q++) cor[q * puntos + i] = 0x00305FD0u; for (int q = 0; q <= AurSuelo; q++) suelo[q * puntos + i] = 0x00305FD0u; }
                    Tarjeta.Vtx[] vx = new Tarjeta.Vtx[(AurFilas + AurSuelo) * c * 6];
                    foreach (int salto in new[] { 1, 2 })
                    {
                        int n = AurMallaVisible(vx, liso, cor, suelo, a, r, ancho, baseY, 768f, salto, true);
                        bool cubre = n == (AurFilas + AurSuelo) * (c / salto) * 6;
                        // cada fila (de c/salto celdas): el borde derecho de una celda es el izquierdo de la siguiente, de 0 a ancho
                        bool costura = true; int celdas = c / salto; float paso = ancho / c * salto;
                        for (int fila = 0; fila < AurFilas + AurSuelo && costura; fila++)
                            for (int q = 0; q < celdas; q++)
                            {
                                int o = (fila * celdas + q) * 6;
                                float x0 = vx[o].X + 0.5f, x1 = vx[o + 1].X + 0.5f;
                                if (Math.Abs(x0 - q * paso) > 0.01f || Math.Abs(x1 - (q + 1) * paso) > 0.01f) { costura = false; break; }
                            }
                        SiSuave(nom + "la malla del relleno (salto " + salto + ") tiene " + n + " vertices, las celdas se tocan y van de 0 a " + ancho, cubre && costura);
                    }
                    // el contorno y la raya de XP (cuando no manda la aurora G)
                    uint[] cn = new uint[puntos], cl = new uint[puntos]; float[] ni = new float[puntos], li = new float[puntos];
                    for (int i = 0; i < puntos; i++) { cn[i] = 0x0090FFC8u; cl[i] = 0x00305FD0u; ni[i] = 0.55f; li[i] = 0.75f; }
                    Tarjeta.Vtx[] vh = new Tarjeta.Vtx[AurBrilloVtx];
                    int nh = AurBrilloConHalo(vh, liso, cn, ni, cl, li, ancho, baseY, 1, false);
                    float xmax = 0f, xmin = 1e9f; for (int i = 0; i < nh; i++) { xmax = Math.Max(xmax, vh[i].X + 0.5f); xmin = Math.Min(xmin, vh[i].X + 0.5f); }
                    SiSuave(nom + "el filo y la raya de XP (" + nh + " vertices) cubren de 0 a " + ancho, nh > 0 && Math.Abs(xmax - ancho) < 0.01f && Math.Abs(xmin) < 0.01f);
                    // las lineas de la aurora G con el paso de este nivel
                    float[] e = { .9f, .8f, .7f, .6f, .5f, .4f, .3f, .2f };
                    Tarjeta.Vtx[] vg = new Tarjeta.Vtx[RocolaOsAuroraVibra.Lineas * 200 * 30], vb = new Tarjeta.Vtx[AurLineaCols * 12];
                    int pasoG = RocolaOsAuroraSuave.Paso(false);
                    int nG = RocolaOsVibraArma(vg, liso, cl, cn, li, ni, ancho, baseY, e, 1.0, 1f, pasoG);
                    float gmax = float.MinValue, gmin = float.MaxValue; bool finito = true;
                    for (int i = 0; i < nG; i++) { gmax = Math.Max(gmax, vg[i].X); gmin = Math.Min(gmin, vg[i].X); if (float.IsNaN(vg[i].Y) || float.IsInfinity(vg[i].Y)) finito = false; }
                    int nB = RocolaOsVibraBruma(vb, cl, li, ancho, baseY, 1f);
                    SiSuave(nom + "las siete lineas (paso " + pasoG + " px, " + nG + " vertices) cubren toda la pantalla y no traen NaN", nG > 0 && gmin <= 0f && gmax >= ancho && finito && nB > 0);
                    // el reflejo bajo el horizonte
                    Tarjeta.Vtx[] vr = new Tarjeta.Vtx[c * 6 + 64];
                    int nr = Form1.AurReflejo(vr, liso, cn, ni, c, ancho, baseY - 14f, 120f);
                    SiSuave(nom + "el reflejo bajo el horizonte se arma (" + nr + " vertices)", nr > 0 && nr <= vr.Length);
                }

                // ---- lo que cuesta armar cada pieza (esta maquina, JIT; mediana de 5 tandas de " + vueltas + " vueltas tras calentar)
                Console.WriteLine("-- costo (esta maquina, una malla de 1024 px; milisegundos por malla, mediana de 5 tandas de " + vueltas + ")");
                Console.WriteLine("nivel            trozos  media   relleno(vert)  relleno+filo XP(vert)  G lineas(vert)  G ligera(vert)  reflejo(vert)");
                for (int nivel = 0; nivel < 3; nivel++)
                {
                    int c = cols[nivel]; RocolaOsAuroraSuave.Cols = c; int puntos = c + 1;
                    float[] hs = new float[puntos], liso = new float[puntos], ni = new float[puntos], li = new float[puntos], a = new float[puntos], r = new float[puntos];
                    uint[] cn = new uint[puntos], cl = new uint[puntos], cor = new uint[(AurFilas + 1) * puntos], suelo = new uint[(AurSuelo + 1) * puntos];
                    for (int i = 0; i < puntos; i++)
                    {
                        hs[i] = SiluetaSuave((float)i / c); ni[i] = 0.55f; li[i] = 0.75f; r[i] = 1f; a[i] = 0.6f; cn[i] = 0x0090FFC8u; cl[i] = 0x00305FD0u;
                        for (int q = 0; q <= AurFilas; q++) cor[q * puntos + i] = AurLerpRgb(cl[i], cn[i], (float)q / AurFilas);
                        for (int q = 0; q <= AurSuelo; q++) suelo[q * puntos + i] = cl[i];
                    }
                    float[] e = { .9f, .8f, .7f, .6f, .5f, .4f, .3f, .2f };
                    Tarjeta.Vtx[] vx = new Tarjeta.Vtx[(AurFilas + AurSuelo) * c * 6], vh = new Tarjeta.Vtx[AurBrilloVtx], vg = new Tarjeta.Vtx[RocolaOsAuroraVibra.Lineas * 300 * 30], vb = new Tarjeta.Vtx[AurLineaCols * 12], vr = new Tarjeta.Vtx[c * 6 + 64];
                    int nX = 0, nH = 0, nG = 0, nGl = 0, nB = 0, nR = 0;
                    int pn = RocolaOsAuroraSuave.Paso(false), pl = RocolaOsAuroraSuave.Paso(true);
                    double msS = Mide(vueltas, () => { AurSuaviza(hs, liso); AurSuaviza(liso, hs); AurSuaviza(hs, liso); });
                    double msX = Mide(vueltas, () => { nX = AurMallaVisible(vx, liso, cor, suelo, a, r, 1024, 640, 768, 1, true); });
                    double msH = Mide(vueltas, () => { nH = AurBrilloConHalo(vh, liso, cn, ni, cl, li, 1024, 640, 1, false); });
                    double msG = Mide(vueltas, () => { nG = RocolaOsVibraArma(vg, liso, cl, cn, li, ni, 1024, 640, e, 1.0, 1f, pn); nB = RocolaOsVibraBruma(vb, cl, li, 1024, 640, 1f); });
                    double msGl = Mide(vueltas, () => { nGl = RocolaOsVibraArma(vg, liso, cl, cn, li, ni, 1024, 640, e, 1.0, 1f, pl); });
                    double msR = Mide(vueltas, () => { nR = Form1.AurReflejo(vr, liso, cn, ni, c, 1024, 626, 120); });
                    Console.WriteLine((nivel == 0 ? "Como hoy       " : nivel == 1 ? "Suave          " : "Muy suave      ") + "  " + c + "   media " + msS.ToString("0.000") + "  relleno " + msX.ToString("0.000") + " (" + nX + ")  filo XP " + msH.ToString("0.000") + " (" + nH + ")  G " + msG.ToString("0.000") + " (" + (nG + nB) + ")  G ligera " + msGl.ToString("0.000") + " (" + nGl + ")  reflejo " + msR.ToString("0.000") + " (" + nR + ")");
                }
            }
            finally { RocolaOsAuroraSuave.Cols = 144; }
            Console.WriteLine(sBien + " BIEN, " + sMal + " MAL");
            return sMal == 0 ? 0 : 1;
        }

        private static bool PasosBien()
        {
            int[] n = { 12, 9, 6 }, l = { 16, 12, 8 }; bool ok = true;
            try
            {
                for (int i = 0; i < 3; i++) { RocolaOsAuroraSuave.Cols = RocolaOsAuroraSuave.ColsDe[i]; if (RocolaOsAuroraSuave.Paso(false) != n[i] || RocolaOsAuroraSuave.Paso(true) != l[i]) ok = false; }
            }
            finally { RocolaOsAuroraSuave.Cols = 144; }
            return ok;
        }

        // la mediana de 5 tandas de 'vueltas' llamadas (tras calentar), en ms por llamada
        private static double Mide(int vueltas, Action f)
        {
            for (int w = 0; w < 100; w++) f();
            double[] t = new double[5];
            for (int k = 0; k < 5; k++)
            {
                long t0 = Stopwatch.GetTimestamp();
                for (int w = 0; w < vueltas; w++) f();
                t[k] = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency / vueltas;
            }
            Array.Sort(t);
            return t[2];
        }
    }
}
