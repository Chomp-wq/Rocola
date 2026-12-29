// LA AURORA QUE VIBRA, opcion «G» de la presentacion del 27-11-2026 («la G es increible, esa sera»; maqueta aurora.html, drawFusion): la aurora de
// hoy (sus 8 bandas, su forma de lomas que suben con las frecuencias, su filo de neon arriba y la raya del horizonte abajo) y POR DENTRO siete
// lineas de luz que ondulan con la musica. Solo Rocola OS, solo la tarjeta (el dibujo por procesador sigue congelado). Funcion «aurora_vibra»
// (rocola_os.txt, ENCENDIDA de fabrica; su interruptor esta en Ctrl+F3 -> Cielo -> Aurora y nebulosas; vale al siguiente arranque).
//
// LO QUE HACE (FASE11_aurora-vibra.md):
//   - EL CUERPO es el de XP (AurMalla), tal cual (alfa .46+.48v: a la altura del .38+.42v de la maqueta).
//   - LAS LINEAS: 7 (fracciones 0, .17, .33, .5, .67, .84 y 1 de la altura de la aurora en cada x; la de abajo es la raya del horizonte, la de
//     arriba el filo de neon: las dos SUSTITUYEN a las de XP, que no se arman: g500). Cada una es una cinta de 4 bandas (dos bordes, dos halos y
//     un nucleo claro que se aclara hacia el blanco) sumando luz; su ondulacion es la de la maqueta: suma por banda de senos con longitudes de
//     onda 920 a 38 px y amplitudes 26 a 2,6 px por la energia de cada una de las ocho bandas (los MISMOS datos que la aurora de hoy: au.B):
//     graves anchas y lentas, agudos finas y rapidas. El color es el de la columna (el pie del grave al agudo, hacia la punta el de su
//     cortina: los colores de la cancion y los de las fiestas FI1, ya puestos por g128), el brillo el de la raya (aurLi, con la luz de la hora
//     de DN5: la regla 3 no se toca) a la del filo (aurNi), y la calma (regla 5) lo baja y aquieta al 35 % mientras alguien elige.
//   - LA BRUMA de la raya (una franja de luz que sube 46 px y se desvanece) y EL REFLEJO bajo el horizonte son los de hoy (el reflejo lee
//     aurHs, aurNc y aurNi, que no cambian).
//   - La malla de las lineas se rehace con la de la aurora (cada muestra de la onda) y se dibuja cada cuadro: dos llamadas mas (la bruma y las
//     lineas) y ninguna del brillo de XP (el filo y la raya no se arman), de modo que el costo en la tarjeta es de unos miles de vertices mas.
// SIN ROCOLA_OS, con la funcion apagada (aurora_vibra=0) o con el cielo vivo apagado (sus cuatro funciones): la aurora de XP exacta.
using System;
using System.Runtime.CompilerServices;
using System.Text;
using System.Diagnostics;

namespace Rocola
{
    internal static class RocolaOsAuroraVibra
    {
        internal const string Funcion = "aurora_vibra";
        internal const int Lineas = 7;
        internal const float CuerpoK = 1.35f;   // el relleno de la aurora de hoy se ve mas (la maqueta lo muestra bien lleno)
        internal static readonly float[] Fraccion = { 0f, .17f, .33f, .5f, .67f, .84f, 1f };
        internal static readonly float[] Onda = { 920f, 620f, 400f, 260f, 160f, 100f, 62f, 38f };       // las longitudes de onda de la maqueta (px)
        internal static readonly float[] Amp = { 26f, 22f, 17f, 13f, 9f, 6f, 4f, 2.6f };               // y sus amplitudes (px) a la energia 1
        internal static readonly float[] Quieta = { .30f, .34f, .38f, .34f, .30f, .28f, .26f, .24f };   // la energia del reposo sin musica (la de la maqueta, STEADY)

        [ModuleInitializer]
#pragma warning disable CA2255
        internal static void Registra()
#pragma warning restore CA2255
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "la aurora que vibra: la aurora de hoy con siete lineas de luz por dentro que ondulan con la musica (opcion G, 27-11-2026)",
                DeFabrica = true,
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.Entero(RocolaOsAuroraDia.Clave, 4, 0, 4, true, "la aurora de DIA (5-12-2026, la 52; de fabrica 4, decision del dueno: «Como de noche»): 0 como hoy, 1 lineas a .45 de su luz, 2 ademas el cuerpo sin atenuar, 3 las lineas de abajo a .65 bajando hasta .15 arriba, bruma a .45 y el cuerpo sin atenuar, 4 de dia como de noche (luz 1 y el cuerpo entero)"),
                    RocolaOsClave.Entero(RocolaOsAuroraSuave.Clave, 1, 0, 2, true, "la suavidad de la aurora (4-12-2026; de fabrica 1, decision del dueno): 0 como hoy (144 trozos y una linea cada 12 px), 1 suave (216 y 9 px), 2 muy suave (288 y 6 px); vale al momento"),
                },
                Latido = f => Late(),
                Vivo = (f, sb) => Vivo(sb),
                AlCerrar = (f, razon) => { if (Armados > 0) RocolaOs.Apunta(Funcion, "armadas " + Armados + " mallas, " + (TotalMs / Armados).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms de media y " + UltimosVertices + " vertices la ultima"); },
            });
            RocolaOsCielo.PonAurora(new RocolaOsVibraCuerpo());
            RocolaOsOrdenes.Si("--prueba-aurora-vibra", Prueba);
        }

        // Si la aurora de este cuadro es la de G (la funcion encendida y el cielo vivo en marcha). Sin ROCOLA_OS, false.
        internal static bool Toma { get { return RocolaOs.Activo && RocolaOsCielo.Va && RocolaOs.Encendida(Funcion); } }

        private static bool ultimo;
        private static void Late()
        {
            RocolaOsAuroraDia.Lee();
            bool t = Toma;
            if (t == ultimo) return;
            ultimo = t;
            unchecked { RocolaOsCieloDia.FirmaAuroraExtra += 4099; }   // la malla de la aurora se rehace (el brillo de XP entra o sale)
        }

        // lo que dice /run/rocola-vivo.txt
        internal static int UltimosVertices; internal static double UltimoArmadoMs, TotalMs; internal static long Armados;
        private static void Vivo(StringBuilder sb)
        {
            sb.Append("aurora_vibra=").Append(Toma ? "1" : "0").Append(" lineas=").Append(Lineas).Append(" vertices=").Append(UltimosVertices)
              .Append(" armados=").Append(Armados).Append(" ultimo_ms=").Append(UltimoArmadoMs.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append(' ').Append(RocolaOsAuroraSuave.Vivo())
              .Append(' ').Append(RocolaOsVibraIndices.Vivo()).Append('\n');   // (la 55, PG) el camino de la malla y lo que manda por cuadro
        }

        // La orden `rocola-xp --prueba-aurora-vibra`: el costo de armar la malla de G contra la de XP (la del brillo mas el relleno), con datos inventados.
        private static int Prueba(string[] a)
        {
            // (la 55, P2, CIELO3) Math.SinCos da EXACTAMENTE lo mismo que Math.Sin y Math.Cos por separado (los angulos de la aurora y muchos mas, bit a bit)
            int distintos = 0; ulong sem = 88172645463325252UL;
            for (int k = 0; k < 400000; k++)
            {
                sem ^= sem << 13; sem ^= sem >> 7; sem ^= sem << 17;
                double th = k < 100000 ? ((double)(float)(((sem >> 11) % 2000000) / 1000.0 - 1000.0)) : (((sem >> 11) % 2000000000UL) / 1000.0 - 1000000.0) * (k % 2 == 0 ? 1.0 : 1e-3);
                var sc1 = Math.SinCos(th); double s1 = sc1.Sin, c1 = sc1.Cos;
                if (BitConverter.DoubleToInt64Bits(s1) != BitConverter.DoubleToInt64Bits(Math.Sin(th)) || BitConverter.DoubleToInt64Bits(c1) != BitConverter.DoubleToInt64Bits(Math.Cos(th))) distintos++;
            }
            Console.WriteLine((distintos == 0 ? "BIEN " : "MAL  ") + "Math.SinCos igual a Math.Sin y Math.Cos en 400 000 angulos (distintos: " + distintos + ")");
            if (distintos != 0) return 1;
            return GpuPanel.RocolaOsVibraBanco();
        }
    }

    // El cuerpo de la aurora a la intensidad de la maqueta (la de XP, con su alfa por CuerpoK: la columna ya tiene su alfa, aurA)
    internal sealed class RocolaOsVibraCuerpo : RocolaOsCieloAurora
    {
        internal RocolaOsVibraCuerpo() { Quien = "AV la aurora que vibra"; Orden = RocolaOsCieloOrden.Fiestas + 50; }
        internal override bool Activo { get { return RocolaOsAuroraVibra.Toma; } }
        internal override void Columna(GpuPanel p, int i, float fx, float nivel, bool suelo, int puntos) { p.RocolaOsVibraColumna(i); }
        internal override void Columnas(GpuPanel p, int puntos, float[] fx, float[] nivel, bool suelo) { p.RocolaOsVibraColumnas(puntos); }
    }

    internal sealed partial class GpuPanel
    {
        private Tarjeta.Vtx[] vibV, vibBr; private int vibN, vibBrN; private bool vibListo; private float vibCalma = 1f; private int vibAncho; private float vibEje;
        // (la 55, PG) la malla con indices (RocolaOs.AuroraVibraIndices.cs): los puntos (vibPN > 0: la malla de ahora va asi), los indices (vibN de ellos) y
        // si vibV ya tiene la lista expandida de esta malla (para el camino de siempre: la cinta, la traza, el medidor...)
        private Tarjeta.Vtx[] vibP; private ushort[] vibI; private int vibPN; private bool vibExp;
        private readonly float[] vibE = new float[8];
        internal void RocolaOsVibraColumna(int i) { if (aurA != null && i >= 0 && i < aurA.Length) { float a = aurA[i] * (1f + (RocolaOsAuroraVibra.CuerpoK - 1f) * RocolaOsAuroraDia.PesoCuerpo(RocolaOsCielo.NocheCuadro)); aurA[i] = a > 1f ? 1f : a; } }
        [ThreadStatic] private static float[] vAmp, vFase, vK2, vYy, vKk; [ThreadStatic] private static uint[] vTonos, vNucleos; [ThreadStatic] private static double[] vSinT, vCosT, vSdl, vCdl; [ThreadStatic] private static float[] vSpan0, vK0; [ThreadStatic] private static int[] vCol;   // (30-11-2026, rendimiento) lo que solo depende de la columna   // (para no pedir memoria en cada malla)

        // g500 (DrawAurora, el brillo): si lo arma Rocola OS (las lineas de G) en lugar del filo y la raya de XP
        private bool RocolaOsVibraToma() { return RocolaOsAuroraVibra.Toma; }

        // g501 (DrawAurora, despues del brillo de XP): la bruma de la raya y las siete lineas (rehacer: la aurora se rehizo en este cuadro)
        private void RocolaOsVibraPinta(GpuAurora au, bool rehacer)
        {
            if (!RocolaOsAuroraVibra.Toma || aurHs == null || aurLc == null || aurNc == null || aurLi == null || aurNi == null || stars == null) return;
            float ejeY = au.BaseY - AurLineaAlza;
            // (encargo C de la 49) un cambio de la calma cuenta como cambio de la malla: la luz de las lineas la sigue (solo mientras la calma se mueve)
            float calmaAhora = RocolaOsCielo.Escena.Calma; if (!(calmaAhora > 0f)) calmaAhora = 0f; else if (calmaAhora > 1f) calmaAhora = 1f;
            if (rehacer || !vibListo || vibAncho != Width || vibEje != ejeY || calmaAhora != vibCalma)
            {
                vibCalma = calmaAhora;
                long t0 = Stopwatch.GetTimestamp();
                int paso = RocolaOsAuroraSuave.Paso(AuroraLigera);   // (AU, 4-12-2026) 12 px (16 con AuroraLigera) como hoy; mas junto con la suavidad de la aurora
                int segs = (int)Math.Ceiling((Width + 16f) / paso);
                int nv = RocolaOsAuroraVibra.Lineas * segs * 30;
                // (la 55, PG) con indices: los puntos una vez y los triangulos por indices u16 (la misma malla, bit a bit); si no, la lista de siempre
                bool conIdx = RocolaOsVibraIndices.Usa;
                int np = conIdx ? RocolaOsVibraPuntos(segs) : 0;
                if (conIdx && !stars.RocolaOsIdxAcepta(np, RocolaOsVibraTris(segs))) conIdx = false;   // (la cinta, el medidor, la calibracion...: la lista de siempre, sin expandir)
                if (conIdx)
                {
                    if (vibP == null || vibP.Length < np + 2) vibP = new Tarjeta.Vtx[np + 2];
                    if (vibI == null || vibI.Length != nv) vibI = new ushort[nv];   // (la 60) otra malla, otro arreglo: sus indices quedan en la tarjeta (IdxFijos)
                }
                else if (vibV == null || vibV.Length < nv) vibV = new Tarjeta.Vtx[nv];
                if (vibBr == null) vibBr = new Tarjeta.Vtx[AurLineaCols * 12];
                float calma = RocolaOsCielo.Escena.Calma; if (!(calma > 0f)) calma = 0f; else if (calma > 1f) calma = 1f;
                // la energia de cada banda: la de la musica (o la quieta del reposo sin ella, segun cuanto hay de reposo)
                float rep = au.Calma < 0f ? 0f : (au.Calma > 1f ? 1f : au.Calma);
                for (int b = 0; b < 8; b++)
                {
                    float v = au.B != null && b < au.B.Length ? au.B[b] : 0f;
                    if (!(v > 0f)) v = 0f; else if (v > 1f) v = 1f;
                    vibE[b] = v * (1f - rep) + RocolaOsAuroraVibra.Quieta[b] * 0.5f * rep;
                }
                double ts = MueveMs() / 1000.0;
                // de dia (la regla 3: el texto blanco a 4,5:1) las lineas suman .15 de la luz y el cuerpo no sube; de noche, entera
                // (5-12-2026, la 52) `aurora_dia` cambia ese .15 de dia (0 = como hoy, bit a bit); de noche siempre 1
                float luz = RocolaOsAuroraDia.Luz(RocolaOsCielo.NocheCuadro, false), luzArriba = RocolaOsAuroraDia.Luz(RocolaOsCielo.NocheCuadro, true);
                if (conIdx)
                {
                    // (la 68) en 8 bytes si el dibujo lo va a admitir (RocolaOs.AuroraCorta.cs)
                    vibCortoUsa = null;
                    if (stars.RocolaOsCortosAcepta(np, RocolaOsVibraTris(segs))) { if (vibCorto == null || vibCorto.Length < vibP.Length) vibCorto = new RocolaOsPuntoCorto[vibP.Length]; vibCortoUsa = vibCorto; }
                    vibPN = RocolaOsVibraArmaIdx(vibP, vibI, out vibN, aurHs, aurLc, aurNc, aurLi, aurNi, Width, ejeY, vibE, ts, calma, paso, luz, au.Alto, au.Dim, luzArriba, vibCortoUsa); vibExp = false;
                }
                else { vibN = RocolaOsVibraArma(vibV, aurHs, aurLc, aurNc, aurLi, aurNi, Width, ejeY, vibE, ts, calma, paso, luz, au.Alto, au.Dim, luzArriba); vibPN = 0; }
                RocolaOsVibraIndices.UltimosPuntos = vibPN; RocolaOsVibraIndices.UltimosIndices = vibN;
                vibBrN = RocolaOsVibraBruma(vibBr, aurLc, aurLi, Width, ejeY, calma, RocolaOsAuroraDia.LuzBruma(RocolaOsCielo.NocheCuadro), aurHs, au.Alto, au.Dim);
                vibListo = true; vibAncho = Width; vibEje = ejeY;
                RocolaOsAuroraVibra.UltimosVertices = vibN + vibBrN; RocolaOsAuroraVibra.Armados++;
                RocolaOsAuroraVibra.UltimoArmadoMs = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency; RocolaOsAuroraVibra.TotalMs += RocolaOsAuroraVibra.UltimoArmadoMs;
                if (RocolaOsAuroraVibra.Armados == 200) RocolaOs.Apunta(RocolaOsAuroraVibra.Funcion, "armadas 200 mallas: " + (RocolaOsAuroraVibra.TotalMs / 200.0).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms de media");
                if (RocolaOsAuroraVibra.Armados == 1) RocolaOs.Apunta(RocolaOsAuroraVibra.Funcion, "la primera malla de G: " + (vibN + vibBrN) + " vertices, armada en " + RocolaOsAuroraVibra.UltimoArmadoMs.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms");
            }
            if (vibBrN >= 3) stars.DrawMeshAdd(vibBr, vibBrN / 3);
            RocolaOsVibraIndices.Cuadro();
            if (vibN >= 3)
            {
                // (la 55, PG) con indices si el dispositivo puede (y nada pide el camino de siempre); si no, la lista de siempre (expandida una vez por malla)
                if (vibPN > 0 && vibCortoUsa != null && stars.RocolaOsDibujaCortos(vibP, vibP, RocolaOsVibraVersionX, vibCortoUsa, vibPN, vibI, vibN / 3, 2)) { RocolaOsVibraIndices.Dibujados++; return; }
                if (vibPN > 0 && vibCortoUsa != null) { RocolaOsAlargaPuntos(vibP, vibCortoUsa, vibPN); vibCortoUsa = null; }
                if (vibPN > 0 && stars.RocolaOsDrawMeshAddIdx(vibP, vibPN, vibI, vibN / 3)) RocolaOsVibraIndices.Dibujados++;
                else
                {
                    if (vibPN > 0 && !vibExp)
                    {
                        if (vibV == null || vibV.Length < vibN) vibV = new Tarjeta.Vtx[vibN];
                        RocolaOsVibraExpande(vibV, vibP, vibI, vibN); vibExp = true;
                    }
                    if (vibPN > 0) RocolaOsVibraIndices.Expandidos++;
                    stars.DrawMeshAdd(vibV, vibN / 3);
                }
            }
        }

        // LA BRUMA DE LA RAYA (la de hoy: una franja que sube 46 px desde la raya y se desvanece sin borde duro): dos bandas por columna (el tercio
        // de arriba apagado, el resto a .4 y al pie entera). Devuelve cuantos vertices.
        internal static int RocolaOsVibraBruma(Tarjeta.Vtx[] v, uint[] cPie, float[] bRaya, float ancho, float ejeY, float calma, float luz = 1f, float[] hs = null, float alto = 400f, float dim = 1f)
        {
            int n = 0;
            float yPie = ejeY + 3f, yTop = yPie - 46f, yMed = yTop + 0.55f * 46f;
            float paso = ancho / AurLineaCols; int salto = AurCols / AurLineaCols;
            uint cI = 0, cmI = 0, cpI = 0;
            for (int i = 0; i <= AurLineaCols; i++)
            {
                int c = i * salto;
                float lv = hs == null ? 0.5f : (hs[c] / alto - 0.2f) / 0.8f; if (lv < 0f) lv = 0f; else if (lv > 1f) lv = 1f; float a = (0.9f + 0.3f * lv) * (0.8f + 0.2f * dim) * 0.5f * calma * luz; if (a > 1f) a = 1f;
                uint rgb = cPie[c] & 0x00FFFFFFu;
                uint cT = AurArgb(rgb, 0f), cM = AurArgb(rgb, a * 0.4f), cP = AurArgb(rgb, a);
                if (i > 0)
                {
                    float x0 = (i - 1) * paso, x1 = i * paso;
                    n = AurBanda(v, n, x0, x1, yTop, yTop, yMed, yMed, cI, cT, cmI, cM);
                    n = AurBanda(v, n, x0, x1, yMed, yMed, yPie, yPie, cmI, cM, cpI, cP);
                }
                cI = cT; cmI = cM; cpI = cP;
            }
            return n;
        }

        // LAS SIETE LINEAS (la geometria de drawFusion de la maqueta). hs: la altura de la aurora en cada columna (aurHs); cPie y cPunta: el color del pie
        // y de la punta de cada columna; bRaya y bFilo: su brillo (de la raya y del filo); ancho; ejeY: la raya del horizonte de XP; e: la energia de
        // cada una de las ocho bandas (0 a 1); t: segundos; calma: 1 normal, 0,35 eligiendo; paso: de cuantos px a cuantos se arma la curva.
        // Devuelve cuantos vertices (30 por tramo en la de arriba y la de abajo, 24 en las de en medio: 5 o 4 bandas de 6).
        internal static int RocolaOsVibraArma(Tarjeta.Vtx[] v, float[] hs, uint[] cPie, uint[] cPunta, float[] bRaya, float[] bFilo, float ancho, float ejeY,
            float[] e, double t, float calma, int paso, float luz = 1f, float alto = 400f, float dim = 1f, float luzArriba = -1f)
        {
            float[] amp = vAmp ?? (vAmp = new float[8]), fase = vFase ?? (vFase = new float[8]), k2 = vK2 ?? (vK2 = new float[8]);
            double dos = 2.0 * Math.PI;
            for (int b = 0; b < 8; b++)
            {
                amp[b] = RocolaOsAuroraVibra.Amp[b] * e[b] * (0.35f + 0.65f * calma);
                // la maqueta: ph = t * (.35 + .62 b) * (b impar ? 1 : -1) * 2pi / (WL/60) * .35
                double ph = t * (0.35 + 0.62 * b) * ((b & 1) == 1 ? 1 : -1) * dos / (RocolaOsAuroraVibra.Onda[b] / 60.0) * 0.35;
                fase[b] = (float)(ph - dos * Math.Floor(ph / dos));
                k2[b] = (float)(dos / RocolaOsAuroraVibra.Onda[b]);
            }
            int segs = (int)Math.Ceiling((ancho + 16f) / paso);
            int n = 0;
            if (vYy == null || vYy.Length < segs + 1) { vYy = new float[segs + 1]; vKk = new float[segs + 1]; vTonos = new uint[segs + 1]; vNucleos = new uint[segs + 1]; }
            float[] yy = vYy, kk = vKk; uint[] tonos = vTonos, nucleos = vNucleos;
            // (30-11-2026, rendimiento) lo que no depende de la linea se hace UNA vez por columna: la fase de cada banda (seno y coseno de k2*x + fase), la altura de la
            // curva (AurCurvaH), la columna de color y el brillo; cada linea saca su seno por la suma de angulos con el seno y coseno precalculados de li*0.45 + b*1.9
            // (la misma matematica; la diferencia es solo la del redondeo a float del angulo que antes se hacia: del orden de 1e-5 px)
            if (vSinT == null || vSinT.Length < 8 * (segs + 1)) { vSinT = new double[8 * (segs + 1)]; vCosT = new double[8 * (segs + 1)]; }
            if (vSdl == null)
            {
                vSdl = new double[8 * RocolaOsAuroraVibra.Lineas]; vCdl = new double[8 * RocolaOsAuroraVibra.Lineas];
                for (int li = 0; li < RocolaOsAuroraVibra.Lineas; li++)
                    for (int b = 0; b < 8; b++) { double d = (double)(li * 0.45f + b * 1.9f); vSdl[li * 8 + b] = Math.Sin(d); vCdl[li * 8 + b] = Math.Cos(d); }
            }
            if (vSpan0 == null || vSpan0.Length < segs + 1) { vSpan0 = new float[segs + 1]; vK0 = new float[segs + 1]; vCol = new int[segs + 1]; }
            double[] sinT = vSinT, cosT = vCosT, sdl = vSdl, cdl = vCdl; float[] span0 = vSpan0, k0 = vK0; int[] cols = vCol;
            for (int j = 0; j <= segs; j++)
            {
                float x = -8f + j * paso;
                float p = x / ancho * AurCols; if (p < 0f) p = 0f; else if (p > AurCols) p = AurCols;
                int i = (int)p; float u = p - i; if (i >= AurCols) { i = AurCols; u = 0f; }
                float sp = AurCurvaH(hs, i, u) - AurLineaAlza; if (sp < 0f) sp = 0f; span0[j] = sp;
                int c = (int)(p + 0.5f); if (c > AurCols) c = AurCols; cols[j] = c;
                float lv = (hs[c] / alto - 0.2f) / 0.8f; if (lv < 0f) lv = 0f; else if (lv > 1f) lv = 1f;
                k0[j] = (0.9f + 0.3f * lv) * (0.8f + 0.2f * dim);
                for (int b = 0; b < 8; b++) { double th = (double)(k2[b] * x + fase[b]); var sc = Math.SinCos(th); sinT[j * 8 + b] = sc.Sin; cosT[j * 8 + b] = sc.Cos; }   // (la 55, P2, CIELO3) una llamada por par (da lo mismo que Sin y Cos por separado: lo comprueba --prueba-aurora-vibra)
            }
            float nucleoBlanco = RocolaOsCieloFiestas.NucleoBlanco();   // (5-12-2026) en la Navidad sin musica el nucleo lleva menos blanco: el rojo y el verde no salen rosa y menta
            for (int li = RocolaOsAuroraVibra.Lineas - 1; li >= 0; li--)
            {
                float f = RocolaOsAuroraVibra.Fraccion[li]; bool arriba = li == RocolaOsAuroraVibra.Lineas - 1, abajo = li == 0;
                float amL = arriba ? 0.55f : (0.75f - 0.2f * f); if (abajo) amL = 1f;
                float ond = (abajo ? 1f : 0.8f) * (1f - li * 0.06f);
                float al = arriba ? 1f : (abajo ? 0.95f : 0.55f + 0.25f * f);
                float coreA0 = arriba ? 0.88f : (abajo ? 0.9f : 0.62f), haloA0 = coreA0 * 0.45f;   // (el halo, un tercio del nucleo, como el filo de XP: AurNeonHalo)
                float blanco = arriba ? 0.45f : (abajo ? 0.5f : 0.28f);
                float hw = arriba ? 13f : (abajo ? 11f : 4.5f), mh = arriba ? 5f : (abajo ? 4f : 1.8f), cw = arriba ? 1.6f : (abajo ? 1.4f : 0f);   // medio ancho del resplandor, del cuerpo del halo y del nucleo (arriba y abajo, como el filo y la raya de XP: 1,6 y 1,4 px de nucleo)
                float luzL = luzArriba < 0f ? luz : luz + (luzArriba - luz) * f;   // (la 52) la luz de esta linea: la de abajo a la de arriba segun su altura en la aurora
                // la altura, el color y el brillo de cada punto
                for (int j = 0; j <= segs; j++)
                {
                    float span = span0[j];
                    float w = 0f;
                    int o = j * 8, od = li * 8;
                    for (int b = 0; b < 8; b++) w += amp[b] * (float)(sinT[o + b] * cdl[od + b] + cosT[o + b] * sdl[od + b]);   // sin(th + d) = sin th cos d + cos th sin d
                    float y = ejeY - 1f - span * f + w * amL * ond;
                    if (!abajo && y > ejeY - 3f) y = ejeY - 3f;
                    yy[j] = y;
                    int c = cols[j];
                    uint tono = AurLerpRgb(cPie[c], cPunta[c], f);
                    tonos[j] = tono; nucleos[j] = AurNeon(tono, blanco * nucleoBlanco);
                    // como drawFusion: una base siempre visible y lo que sube con la energia de la columna (su altura), sin seguir a aurLi/aurNi hasta apagarse
                    float k = k0[j];
                    kk[j] = k * al * (calma >= 1f ? 1f : calma) * luzL;   // (encargo C de la 49: la calma baja la LUZ de las lineas al 35 % como todo lo demas; antes solo a .7; con calma 1 igual que antes, el movimiento baja ademas por su amplitud)
                }
                // el perfil de la cinta (de arriba a abajo): borde apagado, halo, [nucleo parejo si cw > 0], halo, borde apagado
                for (int j = 1; j <= segs; j++)
                {
                    float x0 = -8f + (j - 1) * paso, x1 = x0 + paso;
                    float yl = yy[j - 1], yr = yy[j];
                    uint l0 = AurArgb(tonos[j - 1], 0f), l1 = AurArgb(tonos[j - 1], Math.Min(1f, haloA0 * kk[j - 1])), l2 = AurArgb(nucleos[j - 1], Math.Min(1f, coreA0 * kk[j - 1]));
                    uint r0 = AurArgb(tonos[j], 0f), r1 = AurArgb(tonos[j], Math.Min(1f, haloA0 * kk[j])), r2 = AurArgb(nucleos[j], Math.Min(1f, coreA0 * kk[j]));
                    if (cw > 0f)
                    {
                        n = AurBanda(v, n, x0, x1, yl - hw, yr - hw, yl - mh, yr - mh, l0, r0, l1, r1);
                        n = AurBanda(v, n, x0, x1, yl - mh, yr - mh, yl - cw, yr - cw, l1, r1, l2, r2);
                        n = AurBanda(v, n, x0, x1, yl - cw, yr - cw, yl + cw, yr + cw, l2, r2, l2, r2);
                        n = AurBanda(v, n, x0, x1, yl + cw, yr + cw, yl + mh, yr + mh, l2, r2, l1, r1);
                        n = AurBanda(v, n, x0, x1, yl + mh, yr + mh, yl + hw, yr + hw, l1, r1, l0, r0);
                    }
                    else
                    {
                        n = AurBanda(v, n, x0, x1, yl - hw, yr - hw, yl - mh, yr - mh, l0, r0, l1, r1);
                        n = AurBanda(v, n, x0, x1, yl - mh, yr - mh, yl, yr, l1, r1, l2, r2);
                        n = AurBanda(v, n, x0, x1, yl, yr, yl + mh, yr + mh, l2, r2, l1, r1);
                        n = AurBanda(v, n, x0, x1, yl + mh, yr + mh, yl + hw, yr + hw, l1, r1, l0, r0);
                    }
                }
            }
            return n;
        }

        // EL BANCO: `rocola-xp --prueba-aurora-vibra`: cuanto cuesta armar la malla de G contra la de XP (el relleno y el brillo), con datos inventados
        // (una aurora de 1024 px con ocho bandas moviendose), y cuantos vertices manda a la tarjeta cada una. 1000 vueltas de cada una tras calentar.
        internal static int RocolaOsVibraBanco()
        {
            int puntos = AurCols + 1;
            float[] hs = new float[puntos], ni = new float[puntos], li = new float[puntos], r = new float[puntos], a = new float[puntos];
            uint[] cp = new uint[puntos], cn = new uint[puntos], cor = new uint[(AurFilas + 1) * puntos], suelo = new uint[(AurSuelo + 1) * puntos];
            for (int i = 0; i < puntos; i++)
            {
                float fx = (float)i / AurCols;
                hs[i] = 120f + 90f * (float)Math.Sin(fx * 7.0) + 40f * (float)Math.Sin(fx * 23.0);
                ni[i] = 0.55f; li[i] = 0.75f; r[i] = 1f; a[i] = 0.6f;
                cp[i] = 0x00305FD0u; cn[i] = 0x0090FFC8u;
                for (int k = 0; k <= AurFilas; k++) cor[k * puntos + i] = AurLerpRgb(cp[i], cn[i], (float)k / AurFilas);
                for (int k = 0; k <= AurSuelo; k++) suelo[k * puntos + i] = cp[i];
            }
            float[] e = { .9f, .8f, .7f, .6f, .5f, .4f, .3f, .2f };
            Tarjeta.Vtx[] vg = new Tarjeta.Vtx[RocolaOsAuroraVibra.Lineas * 100 * 30], vb = new Tarjeta.Vtx[AurLineaCols * 12];
            Tarjeta.Vtx[] vx = new Tarjeta.Vtx[(AurFilas + AurSuelo) * AurCols * 6], vh = new Tarjeta.Vtx[AurBrilloVtx];
            int nG = 0, nB = 0, nX = 0, nH = 0; int vueltas = 1000;
            for (int paso = 12; paso <= 16; paso += 4)
            {
                for (int w = 0; w < 100; w++) nG = RocolaOsVibraArma(vg, hs, cp, cn, li, ni, 1024, 640, e, w * 0.03, 1f, paso);
                long t0 = Stopwatch.GetTimestamp();
                for (int w = 0; w < vueltas; w++) { nG = RocolaOsVibraArma(vg, hs, cp, cn, li, ni, 1024, 640, e, w * 0.03, 1f, paso); nB = RocolaOsVibraBruma(vb, cp, li, 1024, 640, 1f); }
                double msG = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency / vueltas;
                Console.WriteLine("G paso " + paso + " px: " + msG.ToString("0.000") + " ms por malla, " + (nG + nB) + " vertices (" + (nG + nB) / 3 + " triangulos), 2 llamadas de dibujo");
            }
            for (int w = 0; w < 100; w++) { nX = AurMallaVisible(vx, hs, cor, suelo, a, r, 1024, 640, 768, 1, true); nH = AurBrilloConHalo(vh, hs, cn, ni, cp, li, 1024, 640, 1, false); }
            long t1 = Stopwatch.GetTimestamp();
            for (int w = 0; w < vueltas; w++) { nX = AurMallaVisible(vx, hs, cor, suelo, a, r, 1024, 640, 768, 1, true); nH = AurBrilloConHalo(vh, hs, cn, ni, cp, li, 1024, 640, 1, false); }
            double msX = (Stopwatch.GetTimestamp() - t1) * 1000.0 / Stopwatch.Frequency / vueltas;
            Console.WriteLine("XP (relleno + brillo): " + msX.ToString("0.000") + " ms por malla, " + (nX + nH) + " vertices (" + (nX + nH) / 3 + " triangulos), 2 llamadas de dibujo (relleno " + nX + " + brillo " + nH + ")");
            long t2 = Stopwatch.GetTimestamp();
            for (int w = 0; w < vueltas; w++) nH = AurBrilloConHalo(vh, hs, cn, ni, cp, li, 1024, 640, 1, false);
            double msH = (Stopwatch.GetTimestamp() - t2) * 1000.0 / Stopwatch.Frequency / vueltas;
            Console.WriteLine("XP solo el brillo (lo que G sustituye): " + msH.ToString("0.000") + " ms, " + nH + " vertices");
            return 0;
        }
    }
}
