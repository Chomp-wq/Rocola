// LOS HUECOS DE UN MP3, LEIDOS DEL PROPIO MP3 (R1, «rellenar los huecos de los MP3 viejos»; FASE11_relleno-huecos.md). En XP no se pudo
// (AUDIO_R2_Y_SEPARACION_VOZ_MODEST_2026-10-31.md, §2): el ACM de Windows no dice que bandas vinieron vacias, y mirando el sonido ya
// descomprimido no se distinguen de los valles normales. Aqui se le pregunta al MP3: este lector entiende la capa III de MPEG-1 (44,1, 48
// y 32 kHz) lo justo para saber, en cada granulo (576 muestras, 13 ms a 44,1 kHz) y en cada banda de factores de escala, si el codificador
// la mando A CERO, y con que paso de cuantizacion: la informacion lateral, el deposito de bits, los factores de escala y los valores de
// Huffman (RocolaOsHuecosTablas). El sonido lo sigue dando libmpg123 (o NLayer): este lector no lo sustituye, solo le SUMA el relleno.
//
// EL RELLENO (como el «noise filling» del AAC y el «gap filling» del MPEG-H, pero sobre lo que da el descompresor): en un granulo largo
// (los cortos, los mixtos y los de estereo de intensidad no se tocan), de 3 kHz para arriba y por debajo de la ultima linea con algo de
// ese canal (su corte en ese granulo), lo que el codificador mando A CERO se rellena con ruido, en el dominio del propio MP3 (L/R, o M/S si
// viene asi: cada canal con lo suyo, y lo que era casi mono sigue casi mono). Dos clases de hueco (BuscaHuecos):
//   - LINEAS A CERO en una banda que trae algo: valian menos que medio paso de su banda (por eso salieron cero); van con un ruido de
//     LineaPaso (0,1) pasos de amplitud eficaz, 20 dB bajo el paso: por debajo del error que el propio codificador dio por tapado (el de
//     un ruido parejo de +-medio paso es 0,29 pasos), y nunca a mas de 6 dB bajo lo que traen las lineas con algo de esa banda. Los huecos
//     de un MP3 son casi todos de estos (unos 80 Hz: dos lineas; AUDIO_R2_..._2026-10-31.md): con bandas enteras solas no se arreglaba casi
//     nada (shine 128, del 19 al 18 % de lo que se oye 15 dB por debajo; con las lineas, al 5 %);
//   - UNA BANDA ENTERA A CERO con algo en la de debajo y en una de las dos de encima (un hueco de como mucho dos bandas), corta (hasta 4
//     granulos, 52 ms, entera; se apaga hasta el 8: desde ahi ya es la musica, no un hueco): la media geometrica de la energia por linea de
//     sus vecinas, 6 dB por debajo, y como mucho la de un ruido parejo de +-medio paso.
// El relleno pasa por la misma sintesis del MP3 (alias, IMDCT con la ventana del granulo, inversion de frecuencia, banco polifasico) y
// cae justo en su granulo y en su banda, con el mismo retardo que lo de libmpg123. Se suma a lo que dio el descompresor.
// Modo «Propio» (solo las pruebas): sintetiza la cancion entera, no solo el relleno, para comprobar contra libmpg123 que este lector y su
// sintesis dicen lo mismo que el descompresor de verdad (la misma cancion, la misma escala y el mismo momento).
// (28-11-2026, la medida nueva: CADENA_NUEVA_A.md, «El MP3 al maximo») TAMBIEN REVISA: con ConLsf entiende ademas MPEG-2 y MPEG-2.5 (una sola
// tanda de 576 por cuadro, la informacion lateral y los factores de escala de ISO/IEC 13818-3, como libmpg123) y cada cuadro deja en «Error»
// lo que tiene de imposible (Err*: big_values de mas de 288, las tablas 4 y 14 que no existen, el bloque de tipo 0 con cambio de ventana, los
// factores de escala o el Huffman que no caben en lo que dice la informacion lateral, mas datos de los que trae el cuadro o un deposito que no
// hay): lo usa RocolaOsRevisaMp3 (RocolaOs.MedidaMp3.cs) para encontrar los cuadros rotos. El relleno (R1) no cambia: sin ConLsf, solo MPEG-1.
using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Rocola
{
    internal sealed partial class RocolaOsHuecosMp3
    {
        internal const double DesdeHz = 3000.0;            // los huecos de mas abajo casi no existen (menos del 1 % entre 0,5 y 2 kHz) y se oirian
        internal const double NivelBajoVecinasDb = 6.0;    // el relleno, por debajo de la media de sus vecinas
        internal const int GranulosEnteros = 4, GranulosMax = 8;   // hasta 4 granulos entero; desde el 8, nada
        internal const int AnchoMax = 2;                   // un hueco de como mucho dos bandas

        // ---------- lo que se cuenta (para la medida del repaso y para las pruebas) ----------
        internal long Cuadros, CuadrosRaros, Granulos, GranulosLargos, Candidatas, Huecos, Rellenos;
        internal long SaltadasTonales, SuavizadasParpadeo, RellenosIntensidad;   // B4 (29-11-2026)
        internal double EnergiaAltos, EnergiaRelleno;        // lo que traen las bandas de 3 kHz al corte, y lo que les pondria el relleno
        internal double RellenoDb { get { return EnergiaAltos > 0 && EnergiaRelleno > 0 ? 10 * Math.Log10(EnergiaRelleno / EnergiaAltos) : -99; } }
        internal bool Propio;                                // (pruebas) sintetiza todo, no solo el relleno
        // ---------- la revision (la medida nueva) y B4 (MPEG-2/2.5 tambien en el relleno) ----------
        internal bool ConLsf = true;                         // B4 (29-11-2026): MPEG-1, MPEG-2 y MPEG-2.5 tambien en el relleno
        internal const int ErrBigValues = 1, ErrTabla = 2, ErrBloque = 4, ErrFactores = 8, ErrHuffman = 16, ErrExceso = 32, ErrDeposito = 64;
        internal int Error;                                  // lo imposible del ultimo cuadro (Err*, 0: nada)
        internal long CuadrosMalos;                          // cuadros con algo imposible
        internal readonly long[] PorError = new long[7];     // cuantos de cada (el bit 0 = ErrBigValues...)
        internal long GranulosCortos, GranulosVentana;       // con bloques cortos; con cambio de ventana (cortos, de entrada o de salida)
        internal readonly int[] HistUltima = new int[577];   // la ultima linea con algo de cada granulo largo con musica (el corte del codificador)
        internal long SaltosUltima;                          // granulos largos seguidos cuya ultima linea se mueve 1,5 kHz o mas (el agudo que parpadea)
        private int ultimaAntes = -1;
        internal int TasaActual { get { return tasaIdx >= 0 ? RocolaOsHuecosTablas.Tasa9[tasaIdx] : 0; } }
        internal float PropioEscala = 1f;                    // (pruebas) y por cuanto (-1: el envuelto debe dejar casi silencio)

        // ---------- el cuadro ----------
        private int canales, tasaIdx = -1, modo, modoExt;
        private readonly byte[] deposito = new byte[2048 + 4096];
        private int depositoN;
        private readonly byte[] datos = new byte[8192];      // los datos principales de este cuadro, desde main_data_begin
        private int bitPos, bitFin;
        // la informacion lateral, por granulo y canal
        private readonly int[,] part23 = new int[2, 2], bigValues = new int[2, 2], ganancia = new int[2, 2], scfComp = new int[2, 2], tipo = new int[2, 2];
        private readonly bool[,] mixto = new bool[2, 2], preflag = new bool[2, 2], escalaSf = new bool[2, 2], count1B = new bool[2, 2];
        private readonly int[,,] tablaSel = new int[2, 2, 3], subGanancia = new int[2, 2, 3];
        private readonly int[,] region0 = new int[2, 2], region1 = new int[2, 2], reg1 = new int[2, 2], reg2 = new int[2, 2];
        private readonly bool[,] ventanaSw = new bool[2, 2];
        private readonly bool[,] scfsi = new bool[2, 4];
        private readonly int[][] sfLarga = { new int[22], new int[22] };
        private readonly int[][,] sfCorta = { new int[13, 3], new int[13, 3] };
        // el espectro de un granulo
        private readonly int[][] valor = { new int[576], new int[576] };   // los enteros de Huffman
        private readonly float[][] xr = { new float[576], new float[576] }; // lo que se sintetiza (el relleno, o todo con Propio)
        private readonly double[][] energia = { new double[22], new double[22] };
        private readonly double[][] paso2 = { new double[22], new double[22] };   // el paso de cada banda, al cuadrado
        private readonly int[][] corrida = { new int[22], new int[22] };         // cuantos granulos lleva cada banda a cero
        private readonly double[][] nivelAntes = { new double[22], new double[22] };   // B4: energia de relleno del granulo anterior (anti-parpadeo)
        private readonly int[][] ausente = { new int[22], new int[22] };               // B4: granulos desde la ultima vez activa de cada banda
        private readonly int[] isMax = new int[22];                                    // B4: tope ilegal de is_pos en MPEG-2/2.5 (0 si 0 bits)
        private readonly bool[] tonal = new bool[576];                                 // B4: lineas tonales del canal actual
        private readonly bool[] bandaTonal = new bool[22];                             // (la 59) bandas con alguna linea tonal
        private readonly double[] eLin = new double[576];                              // B4: energia sin escala de cada linea del canal actual
        private uint azar = 0x9E3779B9u;
        // la sintesis, por canal de salida
        private readonly float[][] solape = { new float[576], new float[576] };
        private readonly float[][] vbuf = { new float[2048], new float[2048] };   // (doble: cada V va en p y en p+1024, y se lee sin dar la vuelta)
        private readonly int[] vPos = new int[2];
        private readonly int[] quieto = { 99, 99 };     // franjas de 32 sin nada que sintetizar (desde 16 la salida es cero sin calcular)
        private readonly float[][] tiempo = { new float[576], new float[576] };   // la salida de la IMDCT: [sb*18 + t]
        private readonly bool[] solapeConAlgo = new bool[2];

        // tablas que se calculan una vez
        private static readonly float[] pot43 = new float[8207 + 16];
        private static readonly float[] cos36 = new float[18 * 40],   // (por columnas: cos36[k*40 + i], i = 0..35 y 4 de relleno, para los vectores)
            cos12 = new float[12 * 6], dct32 = new float[32 * 32];
        private static readonly float[][] ventanas = new float[4][];
        private static readonly float[] ventanaCorta = new float[12];
        private static readonly float[] cs = new float[8], ca = new float[8];
        static RocolaOsHuecosMp3()
        {
            for (int i = 0; i < pot43.Length; i++) pot43[i] = (float)Math.Pow(i, 4.0 / 3.0);
            for (int i = 0; i < pot86.Length; i++) pot86[i] = (double)pot43[i] * pot43[i];
            for (int i = 0; i < 36; i++) for (int k = 0; k < 18; k++) cos36[k * 40 + i] = (float)Math.Cos(Math.PI / 72.0 * (2 * i + 1 + 18) * (2 * k + 1));
            for (int i = 0; i < 12; i++) for (int k = 0; k < 6; k++) cos12[i * 6 + k] = (float)Math.Cos(Math.PI / 24.0 * (2 * i + 1 + 6) * (2 * k + 1));
            for (int j = 0; j < 32; j++) for (int k = 0; k < 32; k++) dct32[k * 32 + j] = (float)Math.Cos(j * (2 * k + 1) * Math.PI / 64.0);   // (por columnas)
            for (int t = 0; t < 4; t++) ventanas[t] = new float[36];
            for (int i = 0; i < 36; i++) ventanas[0][i] = (float)Math.Sin(Math.PI / 36.0 * (i + 0.5));
            for (int i = 0; i < 36; i++)
            {
                ventanas[1][i] = i < 18 ? ventanas[0][i] : i < 24 ? 1f : i < 30 ? (float)Math.Sin(Math.PI / 12.0 * (i - 18 + 0.5)) : 0f;
                ventanas[3][i] = i < 6 ? 0f : i < 12 ? (float)Math.Sin(Math.PI / 12.0 * (i - 6 + 0.5)) : i < 18 ? 1f : ventanas[0][i];
            }
            for (int i = 0; i < 12; i++) ventanaCorta[i] = (float)Math.Sin(Math.PI / 12.0 * (i + 0.5));
            double[] ci = { -0.6, -0.535, -0.33, -0.185, -0.095, -0.041, -0.0142, -0.0037 };
            for (int i = 0; i < 8; i++) { double r = Math.Sqrt(1 + ci[i] * ci[i]); cs[i] = (float)(1 / r); ca[i] = (float)(ci[i] / r); }
        }

        internal RocolaOsHuecosMp3(uint semilla) { azar = semilla == 0 ? 0x9E3779B9u : semilla; for (int c = 0; c < 2; c++) for (int b = 0; b < 22; b++) ausente[c][b] = 99; }

        // AL SALTAR (el Reset del descompresor): sin deposito ni memoria de la sintesis
        internal void Reinicia()
        {
            depositoN = 0; ultimaAntes = -1;
            for (int c = 0; c < 2; c++)
            {
                Array.Clear(solape[c], 0, 576); Array.Clear(vbuf[c], 0, 2048); Array.Clear(corrida[c], 0, 22);
                Array.Clear(nivelAntes[c], 0, 22);
                for (int b = 0; b < 22; b++) ausente[c][b] = 99;
                quieto[c] = 99; solapeConAlgo[c] = false;
            }
        }

        // UN CUADRO: los bytes del cuadro entero (desde la cabecera). Deja en «salida» (intercalado, 1152 por canal) lo que hay que sumar y
        // devuelve cuantas muestras por canal (1152), o 0 si no es un cuadro que este lector entienda (otra capa, MPEG-2/2.5, o roto): quien
        // llama suma ceros. conSintesis = false: solo cuenta (la medida del repaso; no gasta en la sintesis).
        internal int Cuadro(byte[] b, int largo, float[] salida, bool conSintesis)
        {
            Cuadros++; Error = 0;
            if (b == null || largo < 4 || b[0] != 0xFF || (b[1] & 0xE0) != 0xE0) { CuadrosRaros++; return 0; }
            int version = (b[1] >> 3) & 3, capa = (b[1] >> 1) & 3;
            bool crc = (b[1] & 1) == 0;
            int kbpsIdx = b[2] >> 4, ti = (b[2] >> 2) & 3;
            bool lsf = version != 3;
            if (capa != 1 || ti == 3 || kbpsIdx == 0 || kbpsIdx == 15 || version == 1 || (lsf && !ConLsf)) { CuadrosRaros++; return 0; }   // MPEG-1 capa III (con ConLsf, tambien 2 y 2.5)
            int sf = version == 3 ? ti : version == 2 ? 3 + ti : 6 + ti;
            modo = b[3] >> 6; modoExt = (b[3] >> 4) & 3;
            int ch = modo == 3 ? 1 : 2, ngr = lsf ? 1 : 2;
            if (tasaIdx != sf || canales != ch) { Reinicia(); tasaIdx = sf; canales = ch; }
            int lateral = lsf ? (ch == 1 ? 9 : 17) : (ch == 1 ? 17 : 32), inicio = 4 + (crc ? 2 : 0);
            if (largo < inicio + lateral) { CuadrosRaros++; return 0; }
            // la informacion lateral
            bitPos = 0;
            int mdb = lsf ? LeeLateral2(b, inicio, ch) : LeeLateral(b, inicio, ch);
            // los datos principales: lo que pide del deposito y lo de este cuadro
            int propio = largo - inicio - lateral;
            bool vale = mdb <= depositoN && mdb + propio <= datos.Length;
            if (vale)
            {
                Buffer.BlockCopy(deposito, depositoN - mdb, datos, 0, mdb);
                Buffer.BlockCopy(b, inicio + lateral, datos, mdb, propio);
            }
            // el deposito para los siguientes: los ultimos bytes de datos (main_data_begin es de 9 bits: 511 como mucho; en MPEG-2, de 8)
            if (propio > 0)
            {
                if (depositoN + propio > deposito.Length) { int q = depositoN + propio - deposito.Length; Buffer.BlockCopy(deposito, q, deposito, 0, depositoN - q); depositoN -= q; }
                Buffer.BlockCopy(b, inicio + lateral, deposito, depositoN, propio); depositoN += propio;
                if (depositoN > 1024) { Buffer.BlockCopy(deposito, depositoN - 1024, deposito, 0, 1024); depositoN = 1024; }
            }
            if (salida != null) Array.Clear(salida, 0, 576 * ngr * ch);
            if (!vale) { Error |= ErrDeposito; Cuenta(); CuadrosRaros++; DosGranulosVacios(salida, ch, ngr, conSintesis); return 576 * ngr; }   // (tras un salto: sin lo de antes no se lee; como libmpg123, suena lo que suene)
            int total = (mdb + propio) * 8, pos = 0, pide = 0;
            for (int gr = 0; gr < ngr; gr++) for (int c = 0; c < ch; c++) pide += part23[gr, c];
            if (pide > total) Error |= ErrExceso;   // la informacion lateral pide mas bits de los que hay
            for (int gr = 0; gr < ngr; gr++)
            {
                Granulos++;
                bool intensidad = modo == 1 && (modoExt & 1) != 0, ms = modo == 1 && (modoExt & 2) != 0;
                for (int c = 0; c < ch; c++)
                {
                    int ini = pos; bitPos = ini; bitFin = Math.Min(ini + part23[gr, c], total);
                    if (bitFin < ini) bitFin = ini;
                    if (lsf) LeeFactores2(c, intensidad && c == 1); else LeeFactores(gr, c);
                    if (bitPos > ini + part23[gr, c]) Error |= ErrFactores;   // los factores de escala ya no caben
                    if (DeAntes) LeeHuffman(gr, c); else if (!LeeHuffman67(gr, c)) LeeHuffmanRapido(gr, c);
                    pos = ini + part23[gr, c];
                    if (tipo[gr, c] == 2) GranulosCortos++;
                    if (ventanaSw[gr, c]) GranulosVentana++;
                }
                bool largoTodo = true;
                for (int c = 0; c < ch; c++) if (tipo[gr, c] == 2) largoTodo = false;
                if (DeAntes) Recuantiza(gr, ch); else RecuantizaRapido(gr, ch, conSintesis || Propio ? 0 : Math.Max(0, PrimeraBanda() - 1));
                if (largoTodo) CuentaUltima(ch);
                int isBound = 22;
                if (intensidad && ch == 2 && largoTodo)
                {
                    short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
                    for (int sfb = 0; sfb < 22; sfb++) if (bl[sfb] >= ultima[1]) { isBound = sfb; break; }
                }
                if (largoTodo) { GranulosLargos++; BuscaHuecos(ch, ms, intensidad, isBound, conSintesis || Propio); }
                else for (int c = 0; c < ch; c++) { Array.Clear(corrida[c], 0, 22); Array.Clear(nivelAntes[c], 0, 22); }
                if (!conSintesis) continue;
                // lo que se sintetiza: el relleno (ya en xr) o, con Propio, todo
                if (Propio) { for (int c = 0; c < ch; c++) EspectroEntero(gr, c); if (intensidad && !largoTodo) CuadrosRaros++; }
                AplicaEstereo(ch, ms, intensidad && largoTodo, lsf, isBound);
                for (int c = 0; c < ch; c++) Sintetiza(gr, c, salida, ch);
            }
            Cuenta();
            return 576 * ngr;
        }
        private void Cuenta()
        {
            if (Error == 0) return;
            CuadrosMalos++;
            for (int k = 0; k < PorError.Length; k++) if ((Error & (1 << k)) != 0) PorError[k]++;
        }
        // el corte del codificador en este granulo largo: la ultima linea con algo (de los dos canales)
        private void CuentaUltima(int ch)
        {
            int u = 0;
            for (int c = 0; c < ch; c++) if (ultima[c] > u) u = ultima[c];
            if (u <= 0) { ultimaAntes = -1; return; }
            HistUltima[Math.Min(576, u)]++;
            double hz = RocolaOsHuecosTablas.Tasa9[tasaIdx] / 2.0 / 576.0;
            if (ultimaAntes > 0 && Math.Abs(u - ultimaAntes) * hz >= 1500.0) SaltosUltima++;
            ultimaAntes = u;
        }

        private void DosGranulosVacios(float[] salida, int ch, int ngr, bool conSintesis)
        {
            if (!conSintesis) return;
            for (int gr = 0; gr < ngr; gr++)
                for (int c = 0; c < ch; c++) { Array.Clear(xr[c], 0, 576); tipo[gr, c] = 0; mixto[gr, c] = false; Sintetiza(gr, c, salida, ch); }
        }

        // ---------- la lectura de bits ----------
        private byte[] fuente;
        private int Bits(int n)
        {
            // (28-11-2026, la medida mas rapida) hasta 24 bits de una vez, con una ventana de 32 (lo mismo que de bit en bit)
            int p0 = bitPos, i0 = p0 >> 3;
            if (n <= 24 && i0 + 3 < fuente.Length)
            {
                uint w = (uint)(fuente[i0] << 24 | fuente[i0 + 1] << 16 | fuente[i0 + 2] << 8 | fuente[i0 + 3]);
                bitPos = p0 + n;
                return n == 0 ? 0 : (int)((w << (p0 & 7)) >> (32 - n));
            }
            int v = 0;
            for (int i = 0; i < n; i++)
            {
                int p = bitPos++;
                int bit = (fuente[p >> 3] >> (7 - (p & 7))) & 1;
                v = (v << 1) | bit;
            }
            return v;
        }
        private int Bit()
        {
            int p = bitPos++;
            if (p >= bitFin) return 0;
            return (fuente[p >> 3] >> (7 - (p & 7))) & 1;
        }

        private int LeeLateral(byte[] b, int inicio, int ch)
        {
            fuente = b; bitPos = inicio * 8;
            int mdb = Bits(9);
            Bits(ch == 1 ? 5 : 3);
            for (int c = 0; c < ch; c++) for (int g = 0; g < 4; g++) scfsi[c, g] = Bits(1) == 1;
            for (int gr = 0; gr < 2; gr++)
                for (int c = 0; c < ch; c++)
                {
                    part23[gr, c] = Bits(12); int bv = Bits(9); if (bv > 288) { Error |= ErrBigValues; bv = 288; } bigValues[gr, c] = bv;
                    ganancia[gr, c] = Bits(8); scfComp[gr, c] = Bits(4);
                    bool ventana = Bits(1) == 1;
                    ventanaSw[gr, c] = ventana;
                    if (ventana)
                    {
                        tipo[gr, c] = Bits(2); mixto[gr, c] = Bits(1) == 1;
                        for (int r = 0; r < 2; r++) tablaSel[gr, c, r] = Bits(5);
                        tablaSel[gr, c, 2] = 0;
                        for (int w = 0; w < 3; w++) subGanancia[gr, c, w] = Bits(3);
                        region0[gr, c] = (tipo[gr, c] == 2 && !mixto[gr, c]) ? 8 : 7; region1[gr, c] = 36;
                        reg1[gr, c] = 36; reg2[gr, c] = 576;
                        if (tipo[gr, c] == 0) { Error |= ErrBloque; tipo[gr, c] = 1; }   // (un cuadro roto: la norma lo prohibe; que no se lea como largo de los de siempre)
                    }
                    else
                    {
                        tipo[gr, c] = 0; mixto[gr, c] = false;
                        for (int r = 0; r < 3; r++) tablaSel[gr, c, r] = Bits(5);
                        for (int w = 0; w < 3; w++) subGanancia[gr, c, w] = 0;
                        region0[gr, c] = Bits(4); region1[gr, c] = Bits(3);
                        Regiones(gr, c);
                    }
                    preflag[gr, c] = Bits(1) == 1; escalaSf[gr, c] = Bits(1) == 1; count1B[gr, c] = Bits(1) == 1;
                }
            fuente = datos;
            return mdb;
        }
        // las regiones de la zona grande de un bloque largo sin cambio de ventana (como la lectura de siempre: hasta la banda 22, el final)
        private void Regiones(int gr, int c)
        {
            short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
            int a = Math.Min(22, region0[gr, c] + 1), z = Math.Min(22, region0[gr, c] + region1[gr, c] + 2);
            reg1[gr, c] = bl[a]; reg2[gr, c] = bl[z];
        }
        // LA INFORMACION LATERAL DE MPEG-2 Y MPEG-2.5 (ISO/IEC 13818-3; como III_get_side_info de libmpg123 con lsf): un granulo, main_data_begin
        // de 8 bits, scalefac_compress de 9 y sin scfsi ni preflag (preflag sale de los factores de escala)
        private int LeeLateral2(byte[] b, int inicio, int ch)
        {
            fuente = b; bitPos = inicio * 8;
            int mdb = Bits(8);
            Bits(ch == 1 ? 1 : 2);
            bool mpeg25 = tasaIdx >= 6;
            for (int c = 0; c < ch; c++)
            {
                int gr = 0;
                part23[gr, c] = Bits(12); int bv = Bits(9); if (bv > 288) { Error |= ErrBigValues; bv = 288; } bigValues[gr, c] = bv;
                ganancia[gr, c] = Bits(8); scfComp[gr, c] = Bits(9);
                bool ventana = Bits(1) == 1;
                ventanaSw[gr, c] = ventana;
                if (ventana)
                {
                    tipo[gr, c] = Bits(2); mixto[gr, c] = Bits(1) == 1;
                    for (int r = 0; r < 2; r++) tablaSel[gr, c, r] = Bits(5);
                    tablaSel[gr, c, 2] = 0;
                    for (int w = 0; w < 3; w++) subGanancia[gr, c, w] = Bits(3);
                    if (tipo[gr, c] == 0) { Error |= ErrBloque; tipo[gr, c] = 1; }
                    if (!mpeg25) { reg1[gr, c] = tipo[gr, c] == 2 ? 36 : 54; reg2[gr, c] = 576; }
                    else
                    {
                        int r0c = (tipo[gr, c] == 2 && !mixto[gr, c]) ? 5 : 7;
                        reg1[gr, c] = RocolaOsHuecosTablas.BandasLargas[tasaIdx][r0c + 1]; reg2[gr, c] = 576;
                    }
                }
                else
                {
                    tipo[gr, c] = 0; mixto[gr, c] = false;
                    for (int r = 0; r < 3; r++) tablaSel[gr, c, r] = Bits(5);
                    for (int w = 0; w < 3; w++) subGanancia[gr, c, w] = 0;
                    region0[gr, c] = Bits(4); region1[gr, c] = Bits(3);
                    Regiones(gr, c);
                }
                preflag[gr, c] = false; escalaSf[gr, c] = Bits(1) == 1; count1B[gr, c] = Bits(1) == 1;
            }
            fuente = datos;
            return mdb;
        }

        // los factores de escala (MPEG-1)
        private void LeeFactores(int gr, int c)
        {
            int s1 = RocolaOsHuecosTablas.Slen1[scfComp[gr, c]], s2 = RocolaOsHuecosTablas.Slen2[scfComp[gr, c]];
            int[] L = sfLarga[c]; int[,] S = sfCorta[c];
            if (tipo[gr, c] == 2)
            {
                if (mixto[gr, c])
                {
                    for (int sfb = 0; sfb < 8; sfb++) L[sfb] = BitsAcotados(s1);
                    for (int sfb = 3; sfb < 12; sfb++) for (int w = 0; w < 3; w++) S[sfb, w] = BitsAcotados(sfb < 6 ? s1 : s2);
                }
                else for (int sfb = 0; sfb < 12; sfb++) for (int w = 0; w < 3; w++) S[sfb, w] = BitsAcotados(sfb < 6 ? s1 : s2);
                for (int w = 0; w < 3; w++) S[12, w] = 0;
                return;
            }
            int[] desde = { 0, 6, 11, 16, 21 };
            for (int g = 0; g < 4; g++)
            {
                if (gr == 1 && scfsi[c, g]) continue;   // los del granulo 0, que ya estan en L
                int n = g < 2 ? s1 : s2;
                for (int sfb = desde[g]; sfb < desde[g + 1]; sfb++) L[sfb] = BitsAcotados(n);
            }
            L[21] = 0;
        }
        // los factores de escala de MPEG-2/2.5 (como III_get_scale_factors_2 de libmpg123; un granulo)
        private readonly int[] scfLsf = new int[48];
        private void LeeFactores2(int c, bool iStereo)
        {
            const int gr = 0;
            int sc = scfComp[gr, c];
            int slen = iStereo ? RocolaOsHuecosTablas.ISlen2[(sc >> 1) & 255] : RocolaOsHuecosTablas.NSlen2[sc & 511];
            preflag[gr, c] = ((slen >> 15) & 1) != 0;
            int n = 0;
            if (tipo[gr, c] == 2) { n++; if (mixto[gr, c]) n++; }
            byte[] pnt = RocolaOsHuecosTablas.Stab[n][Math.Min(5, (slen >> 12) & 7)];
            int k = 0, sl = slen;
            if (iStereo) Array.Clear(isMax, 0, 22);
            for (int i = 0; i < 4; i++)
            {
                int num = sl & 7; sl >>= 3;
                int tope = num > 0 ? (1 << num) - 1 : 0;
                for (int j = 0; j < pnt[i] && k < scfLsf.Length; j++)
                {
                    if (iStereo && tipo[gr, c] != 2 && k < 21) isMax[k] = tope;
                    scfLsf[k++] = num > 0 ? BitsAcotados(num) : 0;
                }
            }
            int[] L = sfLarga[c]; int[,] S = sfCorta[c];
            if (tipo[gr, c] != 2) { for (int sfb = 0; sfb < 21; sfb++) L[sfb] = sfb < k ? scfLsf[sfb] : 0; L[21] = 0; return; }
            if (!mixto[gr, c]) { for (int sfb = 0; sfb < 12; sfb++) for (int w = 0; w < 3; w++) { int q = sfb * 3 + w; S[sfb, w] = q < k ? scfLsf[q] : 0; } }
            else
            {
                for (int sfb = 0; sfb < 6; sfb++) L[sfb] = sfb < k ? scfLsf[sfb] : 0;
                for (int sfb = 3; sfb < 12; sfb++) for (int w = 0; w < 3; w++) { int q = 6 + (sfb - 3) * 3 + w; S[sfb, w] = q < k ? scfLsf[q] : 0; }
            }
            for (int w = 0; w < 3; w++) S[12, w] = 0;
        }
        private int BitsAcotados(int n)
        {
            if (n == 0) return 0;
            if (bitPos + n <= bitFin && n <= 24 && (bitPos >> 3) + 3 < fuente.Length) return Bits(n);   // (todo dentro: de una vez)
            int v = 0;
            for (int i = 0; i < n; i++) v = (v << 1) | Bit();
            return v;
        }

        // los valores de Huffman: la region grande (tres tablas) y la de cuatro valores
        private void LeeHuffman(int gr, int c)
        {
            int[] v = valor[c];
            Array.Clear(v, 0, 576);
            int r1 = reg1[gr, c], r2 = reg2[gr, c];
            int grandes = bigValues[gr, c] * 2, i = 0;
            while (i < grandes && bitPos < bitFin)
            {
                int t = i < r1 ? tablaSel[gr, c, 0] : i < r2 ? tablaSel[gr, c, 1] : tablaSel[gr, c, 2];
                if (t == 4 || t == 14) Error |= ErrTabla;   // (no existen: un cuadro roto)
                int arbol = RocolaOsHuecosTablas.ArbolDeTabla[t];
                if (arbol < 0) { v[i] = 0; v[i + 1] = 0; i += 2; continue; }
                int xy = Simbolo(arbol), x = xy >> 4, y = xy & 15, lb = RocolaOsHuecosTablas.LinBits[t];
                if (lb > 0 && x == 15) x += BitsAcotados(lb);
                if (x != 0 && Bit() == 1) x = -x;
                if (lb > 0 && y == 15) y += BitsAcotados(lb);
                if (y != 0 && Bit() == 1) y = -y;
                v[i] = x; v[i + 1] = y; i += 2;
            }
            if (i < grandes || bitPos > bitFin) Error |= ErrHuffman;   // la zona grande no cabe en lo que dice part2_3_length
            int arbol1 = count1B[gr, c] ? 16 : 15;
            while (i + 4 <= 576 && bitPos < bitFin)
            {
                int vwxy = Simbolo(arbol1);
                int a = (vwxy >> 3) & 1, bb = (vwxy >> 2) & 1, x = (vwxy >> 1) & 1, y = vwxy & 1;
                if (a != 0 && Bit() == 1) a = -1;
                if (bb != 0 && Bit() == 1) bb = -1;
                if (x != 0 && Bit() == 1) x = -1;
                if (y != 0 && Bit() == 1) y = -1;
                if (bitPos > bitFin) break;   // se paso del final: ese cuarteto no es de verdad (como libmpg123)
                v[i] = a; v[i + 1] = bb; v[i + 2] = x; v[i + 3] = y; i += 4;
            }
        }
        // un simbolo con el arbol de la norma (la forma de dist10). (27-11-2026) Primero una tabla por los 8 bits de delante: los codigos de hasta 8 bits
        // (casi todos) salen de una vez, con el mismo simbolo y los mismos bits gastados que andar el arbol; los largos, y el final de la region (donde
        // Bit() da 0 pasado bitFin), andan el arbol como siempre. El costo de este lector con un MP3 de 320 kbps pasaba de 15 ms por segundo de cancion.
        private const int RapidaBits = 8;
        private static readonly ushort[][] Rapida = ArmaRapida();
        private static ushort[][] ArmaRapida()
        {
            ushort[][] t = new ushort[RocolaOsHuecosTablas.Arboles.Length][];
            for (int a = 0; a < t.Length; a++)
            {
                t[a] = new ushort[1 << RapidaBits];
                for (int w = 0; w < (1 << RapidaBits); w++)
                {
                    int usados, sim;
                    if (Anda(RocolaOsHuecosTablas.Arboles[a], w, out usados, out sim)) t[a][w] = (ushort)((usados << 8) | sim);   // (usados de 1 a 8: nunca 0)
                }
            }
            return t;
        }
        // anda el arbol con los 8 bits de «w» (el primero, el de mas peso): true si llega a una hoja dentro de ellos
        private static bool Anda(byte[] h, int w, out int usados, out int sim)
        {
            int nodos = h.Length / 2, p = 0; usados = 0; sim = 0;
            for (int vueltas = 0; vueltas < 64; vueltas++)
            {
                if (p < 0 || p >= nodos) return false;
                if (h[2 * p] == 0) { sim = h[2 * p + 1]; return usados > 0; }
                if (usados >= RapidaBits) return false;
                int bit = (w >> (RapidaBits - 1 - usados)) & 1; usados++;
                if (bit == 1) { while (p < nodos && h[2 * p + 1] >= 250) p += h[2 * p + 1]; if (p >= nodos) return false; p += h[2 * p + 1]; }
                else { while (p < nodos && h[2 * p] >= 250) p += h[2 * p]; if (p >= nodos) return false; p += h[2 * p]; }
            }
            return false;
        }
        private int Simbolo(int arbol)
        {
            int pos = bitPos;
            if (pos + RapidaBits <= bitFin)
            {
                int i = pos >> 3, o = pos & 7;
                int w = (fuente[i] << 8) | (i + 1 < fuente.Length ? fuente[i + 1] : 0);
                ushort e = Rapida[arbol][(w >> (8 - o)) & 0xFF];
                if (e != 0) { bitPos = pos + (e >> 8); return e & 0xFF; }
            }
            byte[] h = RocolaOsHuecosTablas.Arboles[arbol];
            int nodos = h.Length / 2, p = 0;
            for (int vueltas = 0; vueltas < 64; vueltas++)
            {
                if (p < 0 || p >= nodos) return 0;
                if (h[2 * p] == 0) return h[2 * p + 1];
                if (Bit() == 1) { while (p < nodos && h[2 * p + 1] >= 250) p += h[2 * p + 1]; if (p >= nodos) return 0; p += h[2 * p + 1]; }
                else { while (p < nodos && h[2 * p] >= 250) p += h[2 * p]; if (p >= nodos) return 0; p += h[2 * p]; }
            }
            return 0;
        }

        // ---------- LA LECTURA RAPIDA (la 59): las mismas cuentas que LeeHuffman y Recuantiza, con lo de cada granulo en variables y la tabla de
        // codigos de corrido. Los de antes se quedan para compararlos (`rocola-xp --prueba-vec59`); ninguna instruccion especial.
        // DeAntes vuelve a la lectura, la recuantizacion y las sumas de antes, NO a la busqueda de tonos: esa es la nueva en los dos casos (se
        // compara con el programa de antes).
        internal bool DeAntes;                               // (la prueba)
        private static readonly ushort[] RapidaPlana = ArmaPlana();   // Rapida, un arbol detras de otro
        private static ushort[] ArmaPlana()
        {
            ushort[] t = new ushort[Rapida.Length << RapidaBits];
            for (int a = 0; a < Rapida.Length; a++) Array.Copy(Rapida[a], 0, t, a << RapidaBits, 1 << RapidaBits);
            return t;
        }
        private static readonly double[] pot86 = new double[8207 + 16];   // pot43 al cuadrado, en doble: (double)p * p (se llena con pot43)

        private static readonly double[] cuartos = ArmaCuartos();   // 2^(q/4) para q de -1024 a 63 (los pasos que puede pedir un MP3)
        private static double[] ArmaCuartos() { double[] t = new double[1088]; for (int i = 0; i < t.Length; i++) t[i] = Math.Pow(2.0, 0.25 * (i - 1024)); return t; }

        // LeeHuffman. Solo se lee un bit si va antes de bitFin, y bitFin no pasa de los datos (ni de su largo)
        private unsafe void LeeHuffmanRapido(int gr, int c)
        {
            byte[] f = fuente;
            int p = bitPos, fin = bitFin, largo = f.Length;
            if (f != datos || fin > largo * 8 || p < 0) { LeeHuffman(gr, c); return; }
            int[] v = valor[c];
            Array.Clear(v, 0, 576);
            int r1 = reg1[gr, c], r2 = reg2[gr, c], t0 = tablaSel[gr, c, 0], t1 = tablaSel[gr, c, 1], t2 = tablaSel[gr, c, 2];
            int grandes = bigValues[gr, c] * 2, i = 0;
            fixed (byte* d = f)
            fixed (int* o = v)
            fixed (ushort* tab = RapidaPlana)
            {
                while (i < grandes && p < fin)
                {
                    int t = i < r1 ? t0 : i < r2 ? t1 : t2;
                    if (t == 4 || t == 14) Error |= ErrTabla;
                    int arbol = RocolaOsHuecosTablas.ArbolDeTabla[t];
                    if (arbol < 0) { o[i] = 0; o[i + 1] = 0; i += 2; continue; }
                    int xy = SimboloRapido(d, largo, tab, arbol, ref p, fin), x = xy >> 4, y = xy & 15, lb = RocolaOsHuecosTablas.LinBits[t];
                    if (lb > 0 && x == 15) { bitPos = p; x += BitsAcotados(lb); p = bitPos; }
                    if (x != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) x = -x; p++; }
                    if (lb > 0 && y == 15) { bitPos = p; y += BitsAcotados(lb); p = bitPos; }
                    if (y != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) y = -y; p++; }
                    o[i] = x; o[i + 1] = y; i += 2;
                }
                if (i < grandes || p > fin) Error |= ErrHuffman;
                int arbol1 = count1B[gr, c] ? 16 : 15;
                while (i + 4 <= 576 && p < fin)
                {
                    int vwxy = SimboloRapido(d, largo, tab, arbol1, ref p, fin);
                    int a = (vwxy >> 3) & 1, bb = (vwxy >> 2) & 1, x = (vwxy >> 1) & 1, y = vwxy & 1;
                    if (a != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) a = -1; p++; }
                    if (bb != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) bb = -1; p++; }
                    if (x != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) x = -1; p++; }
                    if (y != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) y = -1; p++; }
                    if (p > fin) break;
                    o[i] = a; o[i + 1] = bb; o[i + 2] = x; o[i + 3] = y; i += 4;
                }
            }
            bitPos = p;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private unsafe int SimboloRapido(byte* d, int largo, ushort* tab, int arbol, ref int p, int fin)
        {
            int q = p;
            if (q + RapidaBits <= fin)
            {
                int i = q >> 3;
                int w = (d[i] << 8) | (i + 1 < largo ? d[i + 1] : 0);
                int e = tab[(arbol << RapidaBits) + ((w >> (8 - (q & 7))) & 0xFF)];
                if (e != 0) { p = q + (e >> 8); return e & 0xFF; }
            }
            bitPos = q;
            int sim = Simbolo(arbol);   // (los codigos largos y el final de la region, como siempre)
            p = bitPos;
            return sim;
        }

        // Recuantiza, sin un salto por linea y con el cuadrado de pot43 ya hecho
        // (la 64, medir con menos procesador) 'primera': sin sintesis (la revision de la medida) solo se miran las bandas que la busqueda de huecos lee: la
        // primera sobre 3 kHz y la de debajo; las de mas abajo (las que mas lineas traen) no se suman
        private unsafe void RecuantizaRapido(int gr, int ch, int primera)
        {
            short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
            for (int c = 0; c < ch; c++)
            {
                int[] v = valor[c];
                int mult = escalaSf[gr, c] ? 4 : 2;              // en cuartos: 1 o 0,5
                int gan = ganancia[gr, c] - 210;
                bool pre = preflag[gr, c];
                int[] L = sfLarga[c], cuantos = conAlgo[c];
                double[] en = energia[c], pa = paso2[c];
                fixed (int* o = v)
                fixed (double* p86 = pot86, lin = lin67[c])
                {
                    int tope = 576; double[] cruda = cruda67[c];
                    while (tope > 0 && o[tope - 1] == 0) tope--;
                    ultima[c] = tope;
                    for (int sfb = primera; sfb < 22; sfb++)
                    {
                        double e = 0; int n = 0;
                        for (int i = bl[sfb], z = Math.Min((int)bl[sfb + 1], tope); i < z; i++)
                        {
                            int a = o[i], signo = a >> 31;
                            a = (a ^ signo) - signo;
                            double el = p86[a]; lin[i] = el;
                            e += el;                 // (una linea a cero suma 0)
                            n += (-a) >>> 31;
                        }
                        cruda[sfb] = e;
                        double g = cuartos[1024 + gan - mult * (L[sfb] + (pre ? RocolaOsHuecosTablas.Pretab[sfb] : 0))];
                        en[sfb] = e * g * g; pa[sfb] = g * g; cuantos[sfb] = n;
                    }
                }
                Array.Clear(xr[c], 0, 576);
            }
        }

        // ---------- la energia y el paso de cada banda (solo granulos largos; con Propio, el espectro entero) ----------
        private void Recuantiza(int gr, int ch)
        {
            short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
            for (int c = 0; c < ch; c++)
            {
                int[] v = valor[c];
                double mult = escalaSf[gr, c] ? 1.0 : 0.5;
                ultima[c] = 0;
                for (int sfb = 0; sfb < 22; sfb++)
                {
                    double e = 0; int n = 0;
                    for (int i = bl[sfb]; i < bl[sfb + 1]; i++) { int a = v[i]; if (a != 0) { float p = pot43[a < 0 ? -a : a]; e += (double)p * p; n++; ultima[c] = i + 1; } }
                    double g = Math.Pow(2.0, 0.25 * (ganancia[gr, c] - 210) - mult * (sfLarga[c][sfb] + (preflag[gr, c] ? RocolaOsHuecosTablas.Pretab[sfb] : 0)));
                    energia[c][sfb] = e * g * g; paso2[c][sfb] = g * g; conAlgo[c][sfb] = n;
                }
                Array.Clear(xr[c], 0, 576);
            }
        }

        // ---------- los huecos y el relleno (en el dominio del MP3: L/R, o M/S si viene asi; cada canal con lo suyo) ----------
        // Dos clases de hueco, de 3 kHz para arriba y por debajo de la ultima linea con algo de ese canal en ese granulo:
        //   LINEAS A CERO en una banda que trae algo: el codificador las dejo en cero porque eran menores que medio paso; van con un ruido
        //     de LineaPaso pasos de amplitud eficaz (lo que el propio codificador dio por tapado: su error de cuantizacion es de ese orden), y
        //     nunca a mas de 6 dB bajo lo que traen las lineas con algo de esa banda;
        //   UNA BANDA ENTERA A CERO con algo debajo y algo en una de las dos de encima, corta (hasta 4 granulos entera, se apaga hasta el 8):
        //     la media geometrica de sus vecinas, 6 dB por debajo, y como mucho el ruido parejo de +-medio paso.
        internal static double LineaPaso = LineaPasoDe();
        private static double LineaPasoDe()
        {
            string v = Environment.GetEnvironmentVariable("ROCOLA_HUECOS_PASO");   // (solo para afinar en las pruebas)
            double d;
            return v != null && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) && d >= 0 && d <= 0.5 ? d : 0.1;
        }
        private readonly int[] ultima = new int[2];
        private int PrimeraBanda()
        {
            short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
            double tasa = RocolaOsHuecosTablas.Tasa9[tasaIdx], hzPorLinea = tasa / 2.0 / 576.0, desdeHz = Math.Min(DesdeHz, tasa * 0.25);
            int desde = 0;
            while (desde < 21 && bl[desde] * hzPorLinea < desdeHz) desde++;
            return desde;
        }
        private readonly int[][] conAlgo = { new int[22], new int[22] };
        private void BuscaHuecos(int ch, bool ms, bool intensidad, int isBound, bool rellena)
        {
            short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
            double tasa = RocolaOsHuecosTablas.Tasa9[tasaIdx];
            double hzPorLinea = tasa / 2.0 / 576.0;
            int desde = PrimeraBanda();
            double bajo = Math.Pow(10.0, -NivelBajoVecinasDb / 10.0), cuant = 1.0 / 12.0, linea = LineaPaso * LineaPaso;
            for (int c = 0; c < ch; c++)
            {
                int[] v = valor[c]; float[] x = xr[c];
                double[] eLin = DeAntes ? this.eLin : lin67[c];   // (la 67: cada linea, ya al cuadrado desde que se recuantizo)
                int fin = ultima[c];
                if (fin <= 0)
                {
                    Array.Clear(corrida[c], 0, 22); Array.Clear(nivelAntes[c], 0, 22);
                    for (int b = 0; b < 22; b++) ausente[c][b] = 99;
                    continue;
                }
                // Con estereo de intensidad, las bandas desde isBound las lleva solo el canal 0 (AplicaEstereo las reparte a L y R)
                int sfbTope = (intensidad && c == 1) ? Math.Min(20, isBound - 1) : 20;
                // B4 (1): detectar lineas tonales fuertes (acordeon, metales, voz) para no rellenar en sus +-2 vecinas
                int iniTonal = bl[desde];
                if (fin > iniTonal) Array.Clear(tonal, iniTonal, fin - iniTonal);
                for (int sfb = desde; sfb <= sfbTope && bl[sfb] < fin; sfb++)
                {
                    int a = bl[sfb], z = Math.Min(bl[sfb + 1], fin), ancho = z - a, n = conAlgo[c][sfb];
                    // (la 64) sin lineas a cero en la banda no hay nada que rellenar: nadie lee sus tonos (ni eLin, ni bandaTonal)
                    if (n <= 0 || (n == ancho && !DeAntes)) continue;
                    double eSum = 0;
                    if (DeAntes)
                        for (int i = a; i < z; i++) { int av = v[i]; double el = av == 0 ? 0.0 : (double)pot43[av < 0 ? -av : av] * pot43[av < 0 ? -av : av]; eLin[i] = el; eSum += el; }
                    else eSum = cruda67[c][sfb];   // (ya sumada al recuantizar: las mismas lineas en el mismo orden)
                    double eBanda = eSum / ancho, cuatro = 4.0 * eBanda;
                    bool hayTonal = false;
                    for (int i = a; i < z; i++)
                    {
                        double e = eLin[i];
                        if (!(e >= cuatro) || v[i] == 0) continue;   // (casi ninguna: las vecinas solo se miran en las que pasan)
                        // En MDCT un tono real (acordeon, metal, voz) puede repartirse en 2 lineas vecinas: comparar contra la media de la banda y +-2 lineas
                        double vec2 = 0.5 * ((i - 2 >= a ? eLin[i - 2] : 0.0) + (i + 2 < z ? eLin[i + 2] : 0.0));
                        if (vec2 == 0.0 || e >= 8.0 * vec2)
                        { tonal[i] = true; hayTonal = true; }
                    }
                    bandaTonal[sfb] = hayTonal;
                }
                // (la banda 21, sobre ~16 kHz, no trae factor de escala: sin paso no se sabe cuanto pudo haber)
                for (int sfb = desde; sfb <= sfbTope; sfb++)
                {
                    bool bandaAlta = bl[sfb] * hzPorLinea >= 6000.0;
                    if (bl[sfb] >= fin)
                    {
                        // B4 (2): banda alta que parpadea (el corte bajo 1-3 granulos): apaga suave en vez de cortar en seco
                        ausente[c][sfb]++;
                        if (bandaAlta && ausente[c][sfb] <= 3 && nivelAntes[c][sfb] > 1e-16 && sfb > 0 && (conAlgo[c][sfb - 1] > 0 || nivelAntes[c][sfb - 1] > 1e-16))
                        {
                            int a = bl[sfb], z = bl[sfb + 1], ancho = z - a;
                            double td = nivelAntes[c][sfb] * 0.45;
                            if (conAlgo[c][sfb - 1] > 0) td = Math.Min(td, bajo * energia[c][sfb - 1] / (bl[sfb] - bl[sfb - 1]));
                            else td = Math.Min(td, nivelAntes[c][sfb - 1]);   // la de abajo tambien suavizandose: nunca mas que ella
                            if (paso2[c][sfb] > 0) td = Math.Min(td, cuant * paso2[c][sfb]);
                            if (td > 1e-16)
                            {
                                nivelAntes[c][sfb] = td;
                                // (no se suma a EnergiaRelleno: la banda esta sobre el corte y no entra en EnergiaAltos ni en Candidatas; sumarla subia RellenoDb de mas)
                                SuavizadasParpadeo++;
                                if (rellena)
                                {
                                    float ampd = (float)(Math.Sqrt(td) * 1.7320508);
                                    for (int i = a; i < z; i++) x[i] = ampd * Azar();
                                    Rellenos++;
                                    if (intensidad && c == 0 && sfb >= isBound) RellenosIntensidad++;
                                }
                                continue;
                            }
                        }
                        nivelAntes[c][sfb] = 0; corrida[c][sfb] = 0;
                        continue;
                    }
                    int a0 = bl[sfb], z0 = Math.Min(bl[sfb + 1], fin), ancho0 = z0 - a0, n0 = conAlgo[c][sfb];
                    Candidatas += ancho0; EnergiaAltos += energia[c][sfb];
                    if (n0 > 0)
                    {
                        corrida[c][sfb] = 0; ausente[c][sfb] = 0;
                        int ceros = ancho0 - n0;   // (todas las lineas con algo van antes de «fin»)
                        if (ceros <= 0) { nivelAntes[c][sfb] *= 0.5; continue; }
                        // B4 (1): excluir energia de picos tonales de la referencia y saltar ceros pegados (+-2) a lineas tonales
                        double eFondo = 0; int nFondo = 0, llenables = 0;
                        double g2 = paso2[c][sfb];
                        if (!bandaTonal[sfb] && !DeAntes)
                        {
                            // sin tonos en la banda: todo lo que trae algo cuenta (una linea a cero suma +0) y todo lo que esta a cero se rellena
                            for (int i = a0; i < z0; i++) eFondo += eLin[i] * g2;
                            nFondo = n0; llenables = ancho0 - n0;
                        }
                        else for (int i = a0; i < z0; i++)
                        {
                            if (v[i] != 0) { if (!tonal[i]) { eFondo += eLin[i] * g2; nFondo++; } }
                            else
                            {
                                bool cerca = false;
                                int j0 = i - 2 < a0 ? a0 : i - 2, j1 = i + 2 >= z0 ? z0 - 1 : i + 2;
                                for (int j = j0; j <= j1; j++) if (tonal[j]) { cerca = true; break; }
                                if (cerca) SaltadasTonales++; else llenables++;
                            }
                        }
                        if (llenables <= 0) { nivelAntes[c][sfb] *= 0.5; continue; }
                        Huecos += llenables;
                        double eRef = nFondo > 0 ? (eFondo / nFondo) : (energia[c][sfb] / n0 * 0.25);
                        double t = Math.Min(linea * g2, bajo * eRef);
                        if (!(t > 0)) { nivelAntes[c][sfb] *= 0.5; continue; }
                        if (bandaAlta && nivelAntes[c][sfb] > 0 && t > nivelAntes[c][sfb] * 2.0) { t = nivelAntes[c][sfb] + 0.5 * (t - nivelAntes[c][sfb]); SuavizadasParpadeo++; }
                        nivelAntes[c][sfb] = t;
                        EnergiaRelleno += t * llenables;
                        if (!rellena) continue;
                        float amp = (float)(Math.Sqrt(t) * 1.7320508);   // ruido parejo de varianza 1, por la amplitud
                        for (int i = a0; i < z0; i++)
                        {
                            if (v[i] != 0) continue;
                            bool cerca = false;
                            int j0 = i - 2 < a0 ? a0 : i - 2, j1 = i + 2 >= z0 ? z0 - 1 : i + 2;
                            for (int j = j0; j <= j1; j++) if (tonal[j]) { cerca = true; break; }
                            if (!cerca) x[i] = amp * Azar();
                        }
                        Rellenos++;
                        if (intensidad && c == 0 && sfb >= isBound) RellenosIntensidad++;
                        continue;
                    }
                    corrida[c][sfb]++; ausente[c][sfb]++;
                    int racha = corrida[c][sfb];
                    if (sfb == 0 || conAlgo[c][sfb - 1] == 0) { nivelAntes[c][sfb] *= 0.5; continue; }   // nada debajo
                    int arriba = -1;
                    for (int k = 1; k <= AnchoMax && sfb + k <= 21 && bl[sfb + k] < fin; k++) if (conAlgo[c][sfb + k] > 0) { arriba = sfb + k; break; }
                    if (arriba < 0) { nivelAntes[c][sfb] *= 0.5; continue; }   // nada arriba: es el corte, no un hueco
                    if (racha >= GranulosMax) { nivelAntes[c][sfb] *= 0.5; continue; }
                    double sube = racha == 1 ? 0.75 : 1.0;   // B4 (2): entrada suave al primer granulo en cero
                    double apaga = racha <= GranulosEnteros ? 1.0 : (double)(GranulosMax - racha) / (GranulosMax - GranulosEnteros);
                    Huecos += ancho0;
                    double ab = energia[c][sfb - 1] / (bl[sfb] - bl[sfb - 1]), ar = energia[c][arriba] / (bl[arriba + 1] - bl[arriba]);
                    double tb = Math.Min(bajo * Math.Sqrt(ab * ar), cuant * paso2[c][sfb]) * sube * sube * apaga * apaga;
                    if (!(tb > 0)) { nivelAntes[c][sfb] *= 0.5; continue; }
                    nivelAntes[c][sfb] = tb;
                    EnergiaRelleno += tb * ancho0;
                    if (!rellena) continue;
                    float ampb = (float)(Math.Sqrt(tb) * 1.7320508);
                    for (int i = a0; i < z0; i++) x[i] = ampb * Azar();
                    Rellenos++;
                    if (intensidad && c == 0 && sfb >= isBound) RellenosIntensidad++;
                }
                for (int sfb = 0; sfb < desde; sfb++) { corrida[c][sfb] = 0; nivelAntes[c][sfb] = 0; ausente[c][sfb] = 0; }
                for (int sfb = sfbTope + 1; sfb < 22; sfb++) { corrida[c][sfb] = 0; nivelAntes[c][sfb] = 0; ausente[c][sfb] = 99; }
            }
        }
        // B4 (4): reconstruccion estereo (M/S e intensidad de MPEG-1 y MPEG-2/2.5) respetando el reparto de canales en las bandas de intensidad
        private void AplicaEstereo(int ch, bool ms, bool intensidad, bool lsf, int isBound)
        {
            if (ch != 2 || (!ms && !intensidad)) return;
            short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
            int limMs = intensidad ? bl[Math.Min(22, isBound)] : 576;
            if (ms)
                for (int i = 0; i < limMs; i++)
                {
                    float m = xr[0][i], s = xr[1][i];
                    xr[0][i] = (m + s) * 0.70710678f; xr[1][i] = (m - s) * 0.70710678f;
                }
            if (!intensidad) return;
            for (int sfb = isBound; sfb < 22; sfb++)
            {
                int a = bl[sfb], z = bl[sfb + 1];
                // la ultima banda larga (21) no transmite su is_pos: usa el de la 20 (libmpg123), tambien para el tope ilegal de LSF
                int sfbPos = sfb > 20 ? 20 : sfb;
                int posIs = sfLarga[1][sfbPos];
                bool ilegal = !lsf ? posIs >= 7 : (isMax[sfbPos] > 0 && posIs >= isMax[sfbPos]);
                if (ilegal)
                {
                    if (ms)
                        for (int i = a; i < z; i++)
                        {
                            float m = xr[0][i], s = xr[1][i];
                            xr[0][i] = (m + s) * 0.70710678f; xr[1][i] = (m - s) * 0.70710678f;
                        }
                    continue;
                }
                float kL, kR;
                CoefIntensidad(lsf, posIs, scfComp[0, 1] & 1, out kL, out kR);
                for (int i = a; i < z; i++) { float v0 = xr[0][i]; xr[0][i] = v0 * kL; xr[1][i] = v0 * kR; }
            }
        }
        // Los dos factores (canal 0 y canal 1) con que el estereo de intensidad reparte el valor crudo de una banda, como III_i_stereo de libmpg123
        // SIN su factor de M/S (libmpg123 lo mete en la decuantizacion; aqui el M/S es explicito y la decuantizacion no lo lleva).
        // MPEG-1: kL = r/(1+r), kR = 1/(1+r), r = tan(is_pos*pi/12) (6: todo a la izquierda).
        // LSF: base = 2^(-0.25*(j+1)), j = bit bajo del scalefac_compress original de 9 bits del canal derecho; impar: kL = base^((is_pos+1)/2), kR = 1;
        // par > 0: kL = 1, kR = base^(is_pos/2); 0: 1 y 1.
        internal static void CoefIntensidad(bool lsf, int posIs, int j, out float kL, out float kR)
        {
            if (!lsf)
            {
                if (posIs == 6) { kL = 1f; kR = 0f; }
                else { double r = Math.Tan(posIs * (Math.PI / 12.0)); kL = (float)(r / (1.0 + r)); kR = (float)(1.0 / (1.0 + r)); }
                return;
            }
            double io = 0.25 * ((j & 1) + 1);
            if (posIs == 0) { kL = 1f; kR = 1f; }
            else if ((posIs & 1) == 1) { kL = (float)Math.Pow(2.0, -io * ((posIs + 1) >> 1)); kR = 1f; }
            else { kL = 1f; kR = (float)Math.Pow(2.0, -io * (posIs >> 1)); }
        }
        private float Azar()
        {
            uint x = azar; x ^= x << 13; x ^= x >> 17; x ^= x << 5; azar = x;
            return (int)x * (1.0f / 2147483648.0f);
        }

        // (Propio) el espectro entero del granulo, recuantizado (y ordenado como lo espera la sintesis en los cortos)
        private readonly float[] orden = new float[576];
        private void EspectroEntero(int gr, int c)
        {
            int[] v = valor[c]; float[] x = xr[c];
            double mult = escalaSf[gr, c] ? 1.0 : 0.5;
            EspectroEnteroSinEscala(gr, c, v, x, mult);
            if (PropioEscala != 1f) for (int i = 0; i < 576; i++) x[i] *= PropioEscala;
        }
        private void EspectroEnteroSinEscala(int gr, int c, int[] v, float[] x, double mult)
        {
            if (tipo[gr, c] != 2)
            {
                short[] bl = RocolaOsHuecosTablas.BandasLargas[tasaIdx];
                for (int sfb = 0; sfb < 22; sfb++)
                {
                    float g = (float)Math.Pow(2.0, 0.25 * (ganancia[gr, c] - 210) - mult * (sfLarga[c][sfb] + (preflag[gr, c] ? RocolaOsHuecosTablas.Pretab[sfb] : 0)));
                    for (int i = bl[sfb]; i < bl[sfb + 1]; i++) { int a = v[i]; x[i] = a == 0 ? 0f : (a < 0 ? -pot43[-a] : pot43[a]) * g; }
                }
                return;
            }
            if (mixto[gr, c]) { CuadrosRaros++; Array.Clear(x, 0, 576); return; }   // (mixtos: LAME no los hace; aqui no se sintetizan)
            short[] bs = RocolaOsHuecosTablas.BandasCortas[tasaIdx];
            int pos = 0;
            for (int sfb = 0; sfb < 13; sfb++)
            {
                int ancho = bs[sfb + 1] - bs[sfb];
                for (int w = 0; w < 3; w++)
                {
                    float g = (float)Math.Pow(2.0, 0.25 * (ganancia[gr, c] - 210 - 8 * subGanancia[gr, c, w]) - mult * sfCorta[c][sfb, w]);
                    for (int j = 0; j < ancho; j++, pos++)
                    {
                        int a = v[pos]; float val = a == 0 ? 0f : (a < 0 ? -pot43[-a] : pot43[a]) * g;
                        int f = bs[sfb] + j;           // la linea de la ventana w
                        orden[3 * f + w] = val;       // la sintesis la quiere por subbanda: [sb*18 + 3k + w]
                    }
                }
            }
            Array.Copy(orden, x, 576);
        }

        // ---------- la sintesis del MP3 (alias, IMDCT, inversion y banco polifasico) ----------
        private readonly float[] franja = new float[32];
        private void Sintetiza(int gr, int c, float[] salida, int ch)
        {
            float[] x = xr[c], ov = solape[c], tt = tiempo[c];
            int bt = tipo[gr, c];
            bool algo = false;
            for (int i = 0; i < 576; i++) if (x[i] != 0f) { algo = true; break; }
            if (!algo && !solapeConAlgo[c])
            {
                // nada que sintetizar ni que soltar: solo el banco, si aun le queda algo
                if (quieto[c] >= 16) { quieto[c] += 18; return; }
                Array.Clear(tt, 0, 576);
            }
            else
            {
                if (bt != 2)
                    for (int sb = 1; sb < 32; sb++)
                        for (int i = 0; i < 8; i++)
                        {
                            int a = sb * 18 - 1 - i, b = sb * 18 + i;
                            float bu = x[a], bd = x[b];
                            x[a] = bu * cs[i] - bd * ca[i]; x[b] = bd * cs[i] + bu * ca[i];
                        }
                bool solapeQueda = false;
                float[] res = imdct;
                for (int sb = 0; sb < 32; sb++)
                {
                    int o = sb * 18;
                    bool hay = false;
                    for (int k = 0; k < 18; k++) if (x[o + k] != 0f) { hay = true; break; }
                    if (!hay) Array.Clear(res, 0, 36);
                    else if (bt != 2)
                    {
                        float[] w = ventanas[bt];
                        Imdct36(x, o, res);
                        for (int i = 0; i < 36; i++) res[i] *= w[i];
                    }
                    else
                    {
                        Array.Clear(res, 0, 36);
                        for (int w = 0; w < 3; w++)
                            for (int i = 0; i < 12; i++)
                            {
                                float s = 0f;
                                for (int k = 0; k < 6; k++) s += x[o + 3 * k + w] * cos12[i * 6 + k];
                                res[6 + 6 * w + i] += s * ventanaCorta[i];
                            }
                    }
                    for (int i = 0; i < 18; i++)
                    {
                        float v = res[i] + ov[o + i];
                        if ((sb & 1) == 1 && (i & 1) == 1) v = -v;
                        tt[o + i] = v;
                        float sig = res[18 + i]; ov[o + i] = sig;
                        if (sig != 0f) solapeQueda = true;
                    }
                }
                solapeConAlgo[c] = solapeQueda;
            }
            // el banco polifasico: 18 franjas de 32 muestras
            float[] V = vbuf[c];
            for (int t = 0; t < 18; t++)
            {
                bool hay = false;
                for (int sb = 0; sb < 32; sb++) { float v = tt[sb * 18 + t]; franja[sb] = v; if (v != 0f) hay = true; }
                if (hay) quieto[c] = 0; else quieto[c]++;
                int p = vPos[c] = (vPos[c] - 64) & 1023;
                if (!hay) { Array.Clear(V, p, 64); Array.Clear(V, p + 1024, 64); }
                else
                {
                    // V[i] = suma de cos((16+i)(2k+1)pi/64) S[k], i = 0..63, sale de los 32 de la DCT-II de S (C[j], j = 0..31): C[32] = 0,
                    // C[64-j] = -C[j] y C[64+m] = -C[m]. La mitad de cuentas que con la matriz de 64 (y con vectores)
                    Dct32(franja, dctSal);
                    for (int i = 0; i < 64; i++)
                    {
                        float v = i < 16 ? dctSal[i + 16] : i == 16 ? 0f : i < 48 ? -dctSal[48 - i] : -dctSal[i - 48];
                        V[p + i] = v; V[p + 1024 + i] = v;
                    }
                }
                if (quieto[c] >= 16) continue;   // todo el banco en cero: la salida tambien
                float[] D = RocolaOsHuecosTablas.Ventana;
                int baseOut = (gr * 576 + t * 32) * ch + c;
                // las 32 salidas a la vez: la del punto j suma V[p + 128h + j] D[64h + j] y V[p + 128h + 96 + j] D[64h + 32 + j], h = 0..7
                Ventana32(V, p, sale32);
                if (salida != null) for (int j = 0; j < 32; j++) salida[baseOut + j * ch] = sale32[j];
            }
        }
        private readonly float[] dctSal = new float[32], sale32 = new float[32];
        private readonly float[] imdct = new float[40];

        // LAS TRES CUENTAS GRANDES, con vectores de 4 (SSE: lo que tiene el A4 sin AVX2) y las sumas en registros
        private static void Dct32(float[] s, float[] c)   // c[j] = suma de cos(j(2k+1)pi/64) s[k], j = 0..31
        {
            Vector128<float> a0 = default, a1 = default, a2 = default, a3 = default, a4 = default, a5 = default, a6 = default, a7 = default;
            ref float m = ref MemoryMarshal.GetArrayDataReference(dct32);
            for (int k = 0; k < 32; k++)
            {
                float sk = s[k];
                if (sk == 0f) continue;
                Vector128<float> v = Vector128.Create(sk); nuint o = (nuint)(k * 32);
                a0 += v * Vector128.LoadUnsafe(ref m, o); a1 += v * Vector128.LoadUnsafe(ref m, o + 4);
                a2 += v * Vector128.LoadUnsafe(ref m, o + 8); a3 += v * Vector128.LoadUnsafe(ref m, o + 12);
                a4 += v * Vector128.LoadUnsafe(ref m, o + 16); a5 += v * Vector128.LoadUnsafe(ref m, o + 20);
                a6 += v * Vector128.LoadUnsafe(ref m, o + 24); a7 += v * Vector128.LoadUnsafe(ref m, o + 28);
            }
            ref float r = ref MemoryMarshal.GetArrayDataReference(c);
            a0.StoreUnsafe(ref r, 0); a1.StoreUnsafe(ref r, 4); a2.StoreUnsafe(ref r, 8); a3.StoreUnsafe(ref r, 12);
            a4.StoreUnsafe(ref r, 16); a5.StoreUnsafe(ref r, 20); a6.StoreUnsafe(ref r, 24); a7.StoreUnsafe(ref r, 28);
        }
        private static void Ventana32(float[] V, int p, float[] sale)   // sale[j] = suma de V[p+128h+j] D[64h+j] + V[p+128h+96+j] D[64h+32+j]
        {
            Vector128<float> a0 = default, a1 = default, a2 = default, a3 = default, a4 = default, a5 = default, a6 = default, a7 = default;
            ref float vv = ref MemoryMarshal.GetArrayDataReference(V);
            ref float dd = ref MemoryMarshal.GetArrayDataReference(RocolaOsHuecosTablas.Ventana);
            for (int h = 0; h < 8; h++)
            {
                nuint q = (nuint)(p + h * 128), d = (nuint)(h * 64), q2 = q + 96, d2 = d + 32;
                a0 += Vector128.LoadUnsafe(ref vv, q) * Vector128.LoadUnsafe(ref dd, d) + Vector128.LoadUnsafe(ref vv, q2) * Vector128.LoadUnsafe(ref dd, d2);
                a1 += Vector128.LoadUnsafe(ref vv, q + 4) * Vector128.LoadUnsafe(ref dd, d + 4) + Vector128.LoadUnsafe(ref vv, q2 + 4) * Vector128.LoadUnsafe(ref dd, d2 + 4);
                a2 += Vector128.LoadUnsafe(ref vv, q + 8) * Vector128.LoadUnsafe(ref dd, d + 8) + Vector128.LoadUnsafe(ref vv, q2 + 8) * Vector128.LoadUnsafe(ref dd, d2 + 8);
                a3 += Vector128.LoadUnsafe(ref vv, q + 12) * Vector128.LoadUnsafe(ref dd, d + 12) + Vector128.LoadUnsafe(ref vv, q2 + 12) * Vector128.LoadUnsafe(ref dd, d2 + 12);
                a4 += Vector128.LoadUnsafe(ref vv, q + 16) * Vector128.LoadUnsafe(ref dd, d + 16) + Vector128.LoadUnsafe(ref vv, q2 + 16) * Vector128.LoadUnsafe(ref dd, d2 + 16);
                a5 += Vector128.LoadUnsafe(ref vv, q + 20) * Vector128.LoadUnsafe(ref dd, d + 20) + Vector128.LoadUnsafe(ref vv, q2 + 20) * Vector128.LoadUnsafe(ref dd, d2 + 20);
                a6 += Vector128.LoadUnsafe(ref vv, q + 24) * Vector128.LoadUnsafe(ref dd, d + 24) + Vector128.LoadUnsafe(ref vv, q2 + 24) * Vector128.LoadUnsafe(ref dd, d2 + 24);
                a7 += Vector128.LoadUnsafe(ref vv, q + 28) * Vector128.LoadUnsafe(ref dd, d + 28) + Vector128.LoadUnsafe(ref vv, q2 + 28) * Vector128.LoadUnsafe(ref dd, d2 + 28);
            }
            ref float r = ref MemoryMarshal.GetArrayDataReference(sale);
            a0.StoreUnsafe(ref r, 0); a1.StoreUnsafe(ref r, 4); a2.StoreUnsafe(ref r, 8); a3.StoreUnsafe(ref r, 12);
            a4.StoreUnsafe(ref r, 16); a5.StoreUnsafe(ref r, 20); a6.StoreUnsafe(ref r, 24); a7.StoreUnsafe(ref r, 28);
        }
        private static void Imdct36(float[] x, int o, float[] res)   // res[i] = suma de x[o+k] cos(pi/72 (2i+1+18)(2k+1)), i = 0..35 (y 4 de relleno)
        {
            Vector128<float> a0 = default, a1 = default, a2 = default, a3 = default, a4 = default, a5 = default, a6 = default, a7 = default, a8 = default, a9 = default;
            ref float m = ref MemoryMarshal.GetArrayDataReference(cos36);
            for (int k = 0; k < 18; k++)
            {
                float xk = x[o + k];
                if (xk == 0f) continue;
                Vector128<float> v = Vector128.Create(xk); nuint b = (nuint)(k * 40);
                a0 += v * Vector128.LoadUnsafe(ref m, b); a1 += v * Vector128.LoadUnsafe(ref m, b + 4); a2 += v * Vector128.LoadUnsafe(ref m, b + 8);
                a3 += v * Vector128.LoadUnsafe(ref m, b + 12); a4 += v * Vector128.LoadUnsafe(ref m, b + 16); a5 += v * Vector128.LoadUnsafe(ref m, b + 20);
                a6 += v * Vector128.LoadUnsafe(ref m, b + 24); a7 += v * Vector128.LoadUnsafe(ref m, b + 28); a8 += v * Vector128.LoadUnsafe(ref m, b + 32);
                a9 += v * Vector128.LoadUnsafe(ref m, b + 36);
            }
            ref float r = ref MemoryMarshal.GetArrayDataReference(res);
            a0.StoreUnsafe(ref r, 0); a1.StoreUnsafe(ref r, 4); a2.StoreUnsafe(ref r, 8); a3.StoreUnsafe(ref r, 12); a4.StoreUnsafe(ref r, 16);
            a5.StoreUnsafe(ref r, 20); a6.StoreUnsafe(ref r, 24); a7.StoreUnsafe(ref r, 28); a8.StoreUnsafe(ref r, 32); a9.StoreUnsafe(ref r, 36);
        }
    }
}
