// (la 59, DIB-2) EL RELLENO DE LA AURORA CON PUNTOS COMPARTIDOS. XP arma la cortina y el suelo como una lista: cada cruce de la rejilla se
// escribe hasta 6 veces (144 columnas x 10 franjas x 6 = 8 640 vertices). Aqui cada cruce se escribe UNA vez (unos 2 300) y los
// triangulos van por indices, en el MISMO orden y con los mismos vertices que AurMallaVisible (Codigo/D3D9Star.cs): la misma imagen, byte por
// byte, con menos cuentas (la vineta y la escala van por punto) y menos que subir. Si el camino de los indices no vale (pruebas con traza o
// cinta, el medidor de Ctrl+F3, la calibracion sin decidir o ROCOLA_AURORA_IDX=0) se arma la lista de XP. --prueba-aurora-relleno lo compara.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using Rocola.Pantalla;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private Tarjeta.Vtx[] rellenoP;
        private ushort[] rellenoIdx;
        private int rellenoPuntos;
        private bool rellenoConIdx, rellenoDicho;

        private int rellenoCols, rellenoSalto;
        private float rellenoAncho;
        private bool rellenoSuelo;
        private RocolaOsRellenoRejilla rellenoRejilla;

        // LA REJILLA A LO ANCHO: cada punto con su x y su columna, y en cada celda cual es su punto izquierdo y cual el derecho. El borde derecho
        // de una celda (x0 + paso*salto) y el izquierdo de la siguiente (i*paso) a veces difieren en la ultima cifra: en esas van los DOS
        // puntos, para que la lista salga byte por byte igual que la de XP.
        private sealed class RocolaOsRellenoRejilla
        {
            public readonly float[] X; public readonly int[] Col, Izq, Der; public readonly int Ancho;
            public readonly uint[] Color; public Tarjeta.Vtx[] HechoEn; public int HechoFilas, Version;   // (la 60) los colores de una fila, y en que arreglo estan ya la x y lo fijo
            public RocolaOsRellenoRejilla(int cols, int salto, float ancho)
            {
                int celdas = cols / salto, n = 0;
                float[] x = new float[celdas * 2 + 1]; int[] col = new int[celdas * 2 + 1];
                Izq = new int[celdas]; Der = new int[celdas];
                float paso = ancho / cols;
                for (int c = 0; c < celdas; c++)
                {
                    int i = c * salto;
                    float izq = i * paso, der = izq + paso * salto;
                    if (c == 0 || BitConverter.SingleToInt32Bits(x[n - 1]) != BitConverter.SingleToInt32Bits(izq)) { x[n] = izq; col[n] = i; n++; }
                    Izq[c] = n - 1;
                    x[n] = der; col[n] = i + salto; Der[c] = n++;
                }
                Ancho = n; X = new float[n]; Col = new int[n]; Color = new uint[cols + 1];
                Array.Copy(x, X, n); Array.Copy(col, Col, n);
            }
        }

        private int RocolaOsRellenoArma(in GpuAurora au, int salto, bool suelo)
        {
            if (rellenoRejilla == null || rellenoCols != AurCols || rellenoSalto != salto || rellenoAncho != Width || rellenoSuelo != suelo || rellenoIdx == null)
            {
                rellenoRejilla = new RocolaOsRellenoRejilla(AurCols, salto, Width);
                rellenoIdx = RocolaOsRellenoIndices(rellenoRejilla, suelo);
                rellenoCols = AurCols; rellenoSalto = salto; rellenoAncho = Width; rellenoSuelo = suelo;
            }
            int puntos = rellenoRejilla.Ancho * (AurFilas + 1 + (suelo ? AurSuelo + 1 : 0));
            rellenoConIdx = stars.RocolaOsIdxAcepta(puntos, rellenoIdx.Length / 3);
            if (!rellenoConIdx) return AurMallaVisible(aurV, aurHs, aurCortina, aurSueloC, aurA, aurR, Width, au.BaseY, Height, salto, suelo);
            if (rellenoP == null || rellenoP.Length < puntos + 2) rellenoP = new Tarjeta.Vtx[puntos + 2];   // (+2: la vineta y la escala van de tres en tres)
            rellenoPuntos = puntos;
            // (la 68) en 8 bytes si el dibujo lo va a admitir (RocolaOs.AuroraCorta.cs)
            rellenoCortoUsa = null;
            if (stars.RocolaOsCortosAcepta(puntos, rellenoIdx.Length / 3)) { if (rellenoCorto == null || rellenoCorto.Length < rellenoP.Length) rellenoCorto = new RocolaOsPuntoCorto[rellenoP.Length]; rellenoCortoUsa = rellenoCorto; }
            RocolaOsRellenoPuntos(rellenoP, rellenoRejilla, aurHs, aurCortina, aurSueloC, aurA, aurR, au.BaseY, Height, suelo, rellenoCortoUsa);
            return rellenoIdx.Length;
        }

        private void RocolaOsRellenoPinta(int n)
        {
            if (!rellenoConIdx) { stars.DrawMesh(aurV, n / 3); return; }
            if (rellenoCortoUsa != null)
            {
                if (stars.RocolaOsDibujaCortos(rellenoP, rellenoRejilla, rellenoRejilla.Version, rellenoCortoUsa, rellenoPuntos, rellenoIdx, n / 3, 3)) return;
                RocolaOsAlargaPuntos(rellenoP, rellenoCortoUsa, rellenoPuntos); rellenoCortoUsa = null;
            }
            if (stars.RocolaOsDrawMeshIdx(rellenoP, rellenoPuntos, rellenoIdx, n / 3))
            {
                if (!rellenoDicho) { rellenoDicho = true; RocolaOs.Apunta("andamio", "aurora: relleno con indices, " + rellenoPuntos + " puntos en lugar de " + n); }
                return;
            }
            for (int i = 0; i < n; i++) aurV[i] = rellenoP[rellenoIdx[i]];   // (no se pudo: la lista de siempre, con los mismos vertices)
            stars.DrawMesh(aurV, n / 3);
        }

        // los puntos, fila por fila: las del suelo (si va) del horizonte hacia abajo y luego las de la cortina del horizonte hacia arriba.
        // (la 60, pan) Los mismos, bit por bit, con menos: la x y lo que nunca cambia se escriben una vez por malla (la rejilla recuerda en que arreglo), los
        // colores van de cuatro en cuatro y por columna (los dos puntos de una orilla llevan el mismo) y el peso de cada franja sale de una tabla
        private static readonly float[] rellenoPeso = RellenoPesos();
        private static float[] RellenoPesos() { float[] p = new float[AurFilas + 1]; for (int j = 0; j <= AurFilas; j++) p[j] = AurBaja((float)j / AurFilas); return p; }
        private static unsafe void RocolaOsRellenoPuntos(Tarjeta.Vtx[] v, RocolaOsRellenoRejilla g, float[] hCol, uint[] cCortina, uint[] cSuelo, float[] aCol, float[] rCol,
                                                  float baseY, float alturaPanel, bool suelo, RocolaOsPuntoCorto[] corto = null)
        {
            int puntos = AurCols + 1, filas = AurFilas + 1 + (suelo ? AurSuelo + 1 : 0);
            float borde = (alturaPanel > baseY) ? alturaPanel : baseY;
            float hondo = borde - baseY;
            if (corto != null && corto.Length < filas * g.Ancho || v.Length < filas * g.Ancho || hCol.Length < puntos || aCol.Length < puntos || rCol.Length < puntos || cCortina.Length < (AurFilas + 1) * puntos || suelo && cSuelo.Length < (AurSuelo + 1) * puntos || g.Color.Length < puntos)
                throw new ArgumentException("el relleno de la aurora no cabe");
            if (!ReferenceEquals(g.HechoEn, v) || g.HechoFilas < filas)
            {
                for (int j = 0, k = 0; j < filas; j++) for (int q = 0; q < g.Ancho; q++) AurV3(ref v[k++], g.X[q], 0f, 0u);
                g.HechoEn = v; g.HechoFilas = filas; g.Version = ++RocolaOsVibraVersionX;
            }
            fixed (Tarjeta.Vtx* pv = v) fixed (float* h = hCol, a = aCol, r = rCol) fixed (uint* cor = cCortina, sue = cSuelo, c = g.Color) fixed (int* col = g.Col)
            {
                if (corto != null) { fixed (RocolaOsPuntoCorto* pc = corto) RocolaOsRellenoCorto(pc, g.Ancho, h, a, r, cor, sue, c, col, puntos, baseY, hondo, suelo); return; }
                Tarjeta.Vtx* o = pv;
                for (int j = 0; suelo && j <= AurSuelo; j++)
                {
                    float s = (float)j / AurSuelo, m = AurSueloAlfa(s), y = baseY + hondo * s - 0.5f;
                    RellenoColores(sue + j * puntos, a, null, m, 0f, puntos, c);
                    for (int q = 0; q < g.Ancho; q++, o++) { o->Y = y; o->Color = c[col[q]]; }
                }
                for (int j = 0; j <= AurFilas; j++)
                {
                    float f = (float)j / AurFilas;
                    RellenoColores(cor + j * puntos, a, r, rellenoPeso[j], AurRampa(f), puntos, c);
                    for (int q = 0; q < g.Ancho; q++, o++) { int i = col[q]; o->Y = baseY - h[i] * f - 0.5f; o->Color = c[i]; }
                }
            }
        }
        // (la 68) lo mismo en 8 bytes por punto: la MISMA cuenta que arriba (--prueba-aurora-relleno las compara)
        private static unsafe void RocolaOsRellenoCorto(RocolaOsPuntoCorto* o, int ancho, float* h, float* a, float* r, uint* cor, uint* sue, uint* c, int* col, int puntos, float baseY, float hondo, bool suelo)
        {
            for (int j = 0; suelo && j <= AurSuelo; j++)
            {
                float s = (float)j / AurSuelo, m = AurSueloAlfa(s), y = baseY + hondo * s - 0.5f;
                RellenoColores(sue + j * puntos, a, null, m, 0f, puntos, c);
                for (int q = 0; q < ancho; q++, o++) { o->Y = y; o->Color = c[col[q]]; }
            }
            for (int j = 0; j <= AurFilas; j++)
            {
                float f = (float)j / AurFilas;
                RellenoColores(cor + j * puntos, a, r, rellenoPeso[j], AurRampa(f), puntos, c);
                for (int q = 0; q < ancho; q++, o++) { int i = col[q]; o->Y = baseY - h[i] * f - 0.5f; o->Color = c[i]; }
            }
        }
        // AurArgb(color, a*m) o, con r, AurArgb(color, a*m*(1 + (r-1)*rampa))
        private static unsafe void RellenoColores(uint* de, float* a, float* r, float m, float rampa, int puntos, uint* c)
        {
            int i = 0;
            Vector128<float> vm = Vector128.Create(m), vr = Vector128.Create(rampa), uno = Vector128<float>.One;
            for (; i + 4 <= puntos; i += 4)
            {
                Vector128<float> w = Vector128.Load(a + i) * vm;
                if (r != null) w *= uno + (Vector128.Load(r + i) - uno) * vr;
                Vector128.Store(RocolaOsCuentas.Argb(Vector128.Load(de + i), w), c + i);
            }
            for (; i < puntos; i++) c[i] = AurArgb(de[i], r != null ? a[i] * m * (1f + (r[i] - 1f) * rampa) : a[i] * m);
        }

        private static ushort[] RocolaOsRellenoIndices(RocolaOsRellenoRejilla g, bool suelo)
        {
            int cols = g.Izq.Length, w = g.Ancho, n = 0, fila0 = 0;
            ushort[] x = new ushort[cols * (AurFilas + (suelo ? AurSuelo : 0)) * 6];
            for (int j = 0; suelo && j < AurSuelo; j++)
                for (int c = 0; c < cols; c++)
                {
                    int l0 = j * w + g.Izq[c], r0 = j * w + g.Der[c], l1 = l0 + w, r1 = r0 + w;
                    x[n++] = (ushort)l0; x[n++] = (ushort)r0; x[n++] = (ushort)l1; x[n++] = (ushort)r0; x[n++] = (ushort)r1; x[n++] = (ushort)l1;
                }
            if (suelo) fila0 = AurSuelo + 1;
            for (int j = 0; j < AurFilas; j++)
                for (int c = 0; c < cols; c++)
                {
                    int l0 = (fila0 + j) * w + g.Izq[c], r0 = (fila0 + j) * w + g.Der[c], l1 = l0 + w, r1 = r0 + w;
                    x[n++] = (ushort)l1; x[n++] = (ushort)r1; x[n++] = (ushort)l0; x[n++] = (ushort)r1; x[n++] = (ushort)r0; x[n++] = (ushort)l0;
                }
            return x;
        }

        // `rocola-xp --prueba-aurora-relleno`: los puntos con sus indices dan la MISMA lista que AurMallaVisible, byte por byte
        internal static int RocolaOsRellenoPrueba(string[] args)
        {
            int casos = 0, malos = 0; long lista = 0, unicos = 0; int cols0 = RocolaOsAuroraSuave.Cols;
            Random az = new Random(59);
            try
            {
                foreach (int c in RocolaOsAuroraSuave.ColsDe)
                    for (int vuelta = 0; vuelta < 40; vuelta++)
                    {
                        RocolaOsAuroraSuave.Cols = c;
                        int puntos = c + 1, salto = 1 + (vuelta & 1); bool suelo = (vuelta & 2) != 0;
                        float[] h = new float[puntos], a = new float[puntos], r = new float[puntos];
                        uint[] cor = new uint[(AurFilas + 1) * puntos], su = new uint[(AurSuelo + 1) * puntos];
                        for (int i = 0; i < puntos; i++) { h[i] = (float)az.NextDouble() * 320f; a[i] = (float)az.NextDouble(); r[i] = (float)az.NextDouble() * 2f; }
                        for (int i = 0; i < cor.Length; i++) cor[i] = (uint)az.Next(0x1000000);
                        for (int i = 0; i < su.Length; i++) su[i] = (uint)az.Next(0x1000000);
                        float ancho = vuelta % 3 == 0 ? 1280f : vuelta % 3 == 1 ? 1024f : 1366f, baseY = 500f + az.Next(400) + (float)az.NextDouble(), alto = vuelta % 3 == 0 ? 1024f : 768f;
                        Tarjeta.Vtx[] l = new Tarjeta.Vtx[(AurFilas + AurSuelo) * c * 6];
                        int n = AurMallaVisible(l, h, cor, su, a, r, ancho, baseY, alto, salto, suelo);
                        RocolaOsRellenoRejilla g = new RocolaOsRellenoRejilla(c, salto, ancho);
                        Tarjeta.Vtx[] p = new Tarjeta.Vtx[g.Ancho * (AurFilas + 1 + (suelo ? AurSuelo + 1 : 0))];
                        RocolaOsRellenoPuntos(p, g, h, cor, su, a, r, baseY, alto, suelo);
                        ushort[] x = RocolaOsRellenoIndices(g, suelo);
                        bool igual = x.Length == n;
                        // (la 68) en 8 bytes por punto: la altura y el color, bit a bit
                        RocolaOsPuntoCorto[] corto = new RocolaOsPuntoCorto[p.Length]; Tarjeta.Vtx[] p2 = new Tarjeta.Vtx[p.Length];
                        RocolaOsRellenoRejilla g2 = new RocolaOsRellenoRejilla(c, salto, ancho);
                        RocolaOsRellenoPuntos(p2, g2, h, cor, su, a, r, baseY, alto, suelo, corto);
                        for (int i = 0; igual && i < p.Length; i++)
                            igual = BitConverter.SingleToInt32Bits(corto[i].Y) == BitConverter.SingleToInt32Bits(p[i].Y) && corto[i].Color == p[i].Color
                                && BitConverter.SingleToInt32Bits(p2[i].X) == BitConverter.SingleToInt32Bits(p[i].X) && p2[i].Rhw == 1f && p2[i].Z == 0f && p2[i].U == 0f && p2[i].V == 0f;
                        for (int i = 0; igual && i < n; i++)
                        {
                            Tarjeta.Vtx u = l[i], v = p[x[i]];
                            igual = BitConverter.SingleToInt32Bits(u.X) == BitConverter.SingleToInt32Bits(v.X) && BitConverter.SingleToInt32Bits(u.Y) == BitConverter.SingleToInt32Bits(v.Y)
                                && u.Z == v.Z && u.Rhw == v.Rhw && u.Color == v.Color && u.U == v.U && u.V == v.V;
                        }
                        casos++; lista += n; unicos += p.Length; if (!igual) malos++;
                    }
            }
            finally { RocolaOsAuroraSuave.Cols = cols0; }
            Console.WriteLine((malos == 0 ? "BIEN" : "MAL ") + ": " + casos + " casos, " + malos + " distintos; vertices con la lista " + lista + ", con los indices " + unicos);
            return malos == 0 ? 0 : 1;
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRellenoRegistra() { RocolaOsOrdenes.Si("--prueba-aurora-relleno", RocolaOsRellenoPrueba); }
    }
}
