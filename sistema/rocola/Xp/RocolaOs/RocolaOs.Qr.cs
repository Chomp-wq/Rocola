// ROCOLA OS (sistema-49, encargo TE, 4-12-2026): EL GENERADOR DE QR de la seccion «Telefono» de Ctrl+F3. En el programa no habia ninguno, y nada se baja de internet:
// este archivo es un PUERTO a C# (solo el modo de bytes, los versiones 1 a 40 y los niveles L, M, Q y H; sin ECI ni modos mixtos) del «QR Code generator library» de
// Project Nayuki (https://www.nayuki.io/page/qr-code-generator-library), cuya idea y cuyo orden de pasos sigue (los patrones fijos, el relleno en zigzag, las
// mascaras y las cuatro reglas de penalizacion de la norma ISO/IEC 18004).
//
// Copyright (c) Project Nayuki. (MIT License)
// https://www.nayuki.io/page/qr-code-generator-library
// Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in
// the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of
// the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
// - The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
// - The Software is provided "as is", without warranty of any kind, express or implied, including but not limited to the warranties of merchantability, fitness
//   for a particular purpose and noninfringement. In no event shall the authors or copyright holders be liable for any claim, damages or other liability, whether
//   in an action of contract, tort or otherwise, arising from, out of or in connection with the Software or the use or other dealings in the Software.
//
// «QR Code» es una marca registrada de DENSO WAVE INCORPORATED.
using System;
using System.Collections.Generic;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsQr
    {
        // nivel de correccion de errores: L 7 %, M 15 %, Q 25 %, H 30 %
        internal const int L = 0, M = 1, Q = 2, H = 3;
        private static readonly int[] bitsFormato = { 1, 0, 3, 2 };   // los dos bits del nivel L, M, Q, H en la informacion de formato
        private static readonly sbyte[][] eccPorBloque =
        {
            new sbyte[] { -1, 7, 10, 15, 20, 26, 18, 20, 24, 30, 18, 20, 24, 26, 30, 22, 24, 28, 30, 28, 28, 28, 28, 30, 30, 26, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
            new sbyte[] { -1, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28 },
            new sbyte[] { -1, 13, 22, 18, 26, 18, 24, 18, 22, 20, 24, 28, 26, 24, 20, 30, 24, 28, 28, 26, 30, 28, 30, 30, 30, 30, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
            new sbyte[] { -1, 17, 28, 22, 16, 22, 28, 26, 26, 24, 28, 24, 28, 22, 24, 24, 30, 28, 28, 26, 28, 30, 24, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
        };
        private static readonly sbyte[][] numBloques =
        {
            new sbyte[] { -1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 4, 4, 4, 4, 4, 6, 6, 6, 6, 7, 8, 8, 9, 9, 10, 12, 12, 12, 13, 14, 15, 16, 17, 18, 19, 19, 20, 21, 22, 24, 25 },
            new sbyte[] { -1, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49 },
            new sbyte[] { -1, 1, 1, 2, 2, 4, 4, 6, 6, 8, 8, 8, 10, 12, 16, 12, 17, 16, 18, 21, 20, 23, 23, 25, 27, 29, 34, 34, 35, 38, 40, 43, 45, 48, 51, 53, 56, 59, 62, 65, 68 },
            new sbyte[] { -1, 1, 1, 2, 4, 4, 4, 5, 6, 8, 8, 11, 11, 16, 16, 18, 16, 19, 21, 25, 25, 25, 34, 30, 32, 35, 37, 40, 42, 45, 48, 51, 54, 57, 60, 63, 66, 70, 74, 77, 81 },
        };

        // EL CODIGO: una matriz de lado 17 + 4 * version (true = modulo oscuro). 
        // (el nivel no se sube: asi la version es la menor posible, que es el tamano del QR en la pantalla de 1024x768). Devuelve null si no cabe ni en la version 40.
        internal static bool[,] Codifica(string texto, int nivel, out int version, out int mascara)
        {
            byte[] datos = Encoding.UTF8.GetBytes(texto ?? "");
            version = 0; mascara = -1;
            int ver = 1;
            for (; ; ver++)
            {
                if (ver > 40) return null;
                int cap = NumDatos(ver, nivel) * 8;
                int usados = 4 + (ver < 10 ? 8 : 16) + datos.Length * 8;
                if (usados <= cap) break;
            }
            // los bits: modo de bytes (0100), cuantos, los bytes, el final, el relleno
            List<bool> bits = new List<bool>();
            Pon(bits, 0x4, 4); Pon(bits, datos.Length, ver < 10 ? 8 : 16);
            foreach (byte b in datos) Pon(bits, b, 8);
            int capBits = NumDatos(ver, nivel) * 8;
            Pon(bits, 0, Math.Min(4, capBits - bits.Count));
            Pon(bits, 0, (8 - bits.Count % 8) % 8);
            for (int pad = 0xEC; bits.Count < capBits; pad ^= 0xEC ^ 0x11) Pon(bits, pad, 8);
            byte[] cw = new byte[bits.Count / 8];
            for (int i = 0; i < bits.Count; i++) if (bits[i]) cw[i >> 3] |= (byte)(0x80 >> (i & 7));
            byte[] todo = ConEcc(cw, ver, nivel);

            int size = ver * 4 + 17;
            bool[,] m = new bool[size, size], fun = new bool[size, size];
            DibujaFijos(m, fun, ver, size);
            DibujaCodewords(m, fun, todo, size);
            int mejor = 0; long peor = long.MaxValue;
            for (int k = 0; k < 8; k++)
            {
                Mascara(m, fun, k, size);
                DibujaFormato(m, fun, nivel, k, size);
                long p = Penalidad(m, size);
                if (p < peor) { mejor = k; peor = p; }
                Mascara(m, fun, k, size);   // (la mascara es su propia inversa)
            }
            Mascara(m, fun, mejor, size);
            DibujaFormato(m, fun, nivel, mejor, size);
            version = ver; mascara = mejor;
            return m;
        }
        internal static bool[,] Codifica(string texto, int nivel) { int v, k; return Codifica(texto, nivel, out v, out k); }

        // cuantos bytes caben en una version y nivel
        internal static int CapacidadBytes(int ver, int nivel) { int bits = NumDatos(ver, nivel) * 8 - 4 - (ver < 10 ? 8 : 16); return bits < 0 ? 0 : bits / 8; }

        private static void Pon(List<bool> l, int v, int n) { for (int i = n - 1; i >= 0; i--) l.Add(((v >> i) & 1) != 0); }
        private static int NumRaw(int ver)
        {
            int r = (16 * ver + 128) * ver + 64;
            if (ver >= 2) { int na = ver / 7 + 2; r -= (25 * na - 10) * na - 55; if (ver >= 7) r -= 36; }
            return r;
        }
        private static int NumDatos(int ver, int nivel) { return NumRaw(ver) / 8 - eccPorBloque[nivel][ver] * numBloques[nivel][ver]; }

        // ---------- Reed-Solomon sobre GF(2^8) con 0x11D ----------
        private static int Mul(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; }
            return z;
        }
        private static byte[] Divisor(int grado)
        {
            byte[] r = new byte[grado]; r[grado - 1] = 1;
            int raiz = 1;
            for (int i = 0; i < grado; i++)
            {
                for (int j = 0; j < grado; j++) { r[j] = (byte)Mul(r[j], raiz); if (j + 1 < grado) r[j] ^= r[j + 1]; }
                raiz = Mul(raiz, 0x02);
            }
            return r;
        }
        private static byte[] Resto(byte[] datos, int ini, int largo, byte[] divisor)
        {
            byte[] r = new byte[divisor.Length];
            for (int k = 0; k < largo; k++)
            {
                int factor = datos[ini + k] ^ r[0];
                Array.Copy(r, 1, r, 0, r.Length - 1); r[r.Length - 1] = 0;
                for (int i = 0; i < r.Length; i++) r[i] ^= (byte)Mul(divisor[i], factor);
            }
            return r;
        }
        private static byte[] ConEcc(byte[] datos, int ver, int nivel)
        {
            int nb = numBloques[nivel][ver], eccLen = eccPorBloque[nivel][ver], raw = NumRaw(ver) / 8;
            int cortos = nb - raw % nb, largoCorto = raw / nb;
            byte[] div = Divisor(eccLen);
            byte[][] bloques = new byte[nb][];
            for (int i = 0, k = 0; i < nb; i++)
            {
                int ld = largoCorto - eccLen + (i < cortos ? 0 : 1);
                byte[] ecc = Resto(datos, k, ld, div);
                byte[] b = new byte[largoCorto + 1];
                Array.Copy(datos, k, b, 0, ld);
                Array.Copy(ecc, 0, b, b.Length - eccLen, eccLen);   // (en un bloque corto queda un hueco antes del ecc: no se usa)
                bloques[i] = b; k += ld;
            }
            byte[] res = new byte[raw];
            int n = 0;
            for (int i = 0; i < bloques[0].Length; i++)
                for (int j = 0; j < nb; j++)
                    if (i != largoCorto - eccLen || j >= cortos) res[n++] = bloques[j][i];
            return res;
        }

        // ---------- los patrones fijos ----------
        private static void Fijo(bool[,] m, bool[,] fun, int x, int y, bool oscuro) { m[y, x] = oscuro; fun[y, x] = true; }
        private static int[] PosAlineacion(int ver, int size)
        {
            if (ver == 1) return new int[0];
            int na = ver / 7 + 2;
            int paso = ver == 32 ? 26 : (ver * 4 + na * 2 + 1) / (na * 2 - 2) * 2;
            int[] r = new int[na]; r[0] = 6;
            for (int i = na - 1, pos = size - 7; i >= 1; i--, pos -= paso) r[i] = pos;
            return r;
        }
        private static void DibujaFijos(bool[,] m, bool[,] fun, int ver, int size)
        {
            for (int i = 0; i < size; i++) { Fijo(m, fun, 6, i, i % 2 == 0); Fijo(m, fun, i, 6, i % 2 == 0); }
            Buscador(m, fun, 3, 3, size); Buscador(m, fun, size - 4, 3, size); Buscador(m, fun, 3, size - 4, size);
            int[] al = PosAlineacion(ver, size); int na = al.Length;
            for (int i = 0; i < na; i++)
                for (int j = 0; j < na; j++)
                {
                    if ((i == 0 && j == 0) || (i == 0 && j == na - 1) || (i == na - 1 && j == 0)) continue;
                    for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) Fijo(m, fun, al[i] + dx, al[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                }
            DibujaFormato(m, fun, 0, 0, size);   // (de relleno: el de verdad se pone al final)
            if (ver >= 7)
            {
                int rem = ver;
                for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
                int bits = ver << 12 | rem;
                for (int i = 0; i < 18; i++)
                {
                    bool b = ((bits >> i) & 1) != 0; int a = size - 11 + i % 3, c = i / 3;
                    Fijo(m, fun, a, c, b); Fijo(m, fun, c, a, b);
                }
            }
        }
        private static void Buscador(bool[,] m, bool[,] fun, int x, int y, int size)
        {
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int d = Math.Max(Math.Abs(dx), Math.Abs(dy)), xx = x + dx, yy = y + dy;
                    if (xx >= 0 && xx < size && yy >= 0 && yy < size) Fijo(m, fun, xx, yy, d != 2 && d != 4);
                }
        }
        private static void DibujaFormato(bool[,] m, bool[,] fun, int nivel, int mascara, int size)
        {
            int datos = bitsFormato[nivel] << 3 | mascara, rem = datos;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int bits = (datos << 10 | rem) ^ 0x5412;
            for (int i = 0; i <= 5; i++) Fijo(m, fun, 8, i, Bit(bits, i));
            Fijo(m, fun, 8, 7, Bit(bits, 6)); Fijo(m, fun, 8, 8, Bit(bits, 7)); Fijo(m, fun, 7, 8, Bit(bits, 8));
            for (int i = 9; i < 15; i++) Fijo(m, fun, 14 - i, 8, Bit(bits, i));
            for (int i = 0; i < 8; i++) Fijo(m, fun, size - 1 - i, 8, Bit(bits, i));
            for (int i = 8; i < 15; i++) Fijo(m, fun, 8, size - 15 + i, Bit(bits, i));
            Fijo(m, fun, 8, size - 8, true);
        }
        private static bool Bit(int v, int i) { return ((v >> i) & 1) != 0; }

        private static void DibujaCodewords(bool[,] m, bool[,] fun, byte[] datos, int size)
        {
            int i = 0;
            for (int der = size - 1; der >= 1; der -= 2)
            {
                if (der == 6) der = 5;
                for (int vert = 0; vert < size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = der - j; bool arriba = ((der + 1) & 2) == 0; int y = arriba ? size - 1 - vert : vert;
                        if (!fun[y, x] && i < datos.Length * 8) { m[y, x] = Bit(datos[i >> 3], 7 - (i & 7)); i++; }
                    }
            }
        }
        private static void Mascara(bool[,] m, bool[,] fun, int k, int size)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool inv;
                    switch (k)
                    {
                        case 0: inv = (x + y) % 2 == 0; break;
                        case 1: inv = y % 2 == 0; break;
                        case 2: inv = x % 3 == 0; break;
                        case 3: inv = (x + y) % 3 == 0; break;
                        case 4: inv = (x / 3 + y / 2) % 2 == 0; break;
                        case 5: inv = x * y % 2 + x * y % 3 == 0; break;
                        case 6: inv = (x * y % 2 + x * y % 3) % 2 == 0; break;
                        default: inv = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                    }
                    if (inv && !fun[y, x]) m[y, x] = !m[y, x];
                }
        }

        // ---------- las cuatro reglas de penalizacion (solo deciden que mascara se usa; cualquiera da un codigo valido) ----------
        private static long Penalidad(bool[,] m, int size)
        {
            long r = 0; int oscuros = 0;
            // regla 1: cinco o mas modulos seguidos del mismo color, por renglones y por columnas
            for (int pasada = 0; pasada < 2; pasada++)
                for (int a = 0; a < size; a++)
                {
                    bool color = false; int corrida = 0;
                    for (int b = 0; b < size; b++)
                    {
                        bool v = pasada == 0 ? m[a, b] : m[b, a];
                        if (pasada == 0 && v) oscuros++;
                        if (b > 0 && v == color) { corrida++; if (corrida == 5) r += 3; else if (corrida > 5) r++; }
                        else { corrida = 1; color = v; }
                    }
                }
            // regla 2: bloques de 2x2 del mismo color
            for (int y = 0; y < size - 1; y++)
                for (int x = 0; x < size - 1; x++)
                {
                    bool c = m[y, x];
                    if (c == m[y, x + 1] && c == m[y + 1, x] && c == m[y + 1, x + 1]) r += 3;
                }
            // regla 3: 1:1:3:1:1 con cuatro claros a un lado, por renglones y por columnas
            for (int pasada = 0; pasada < 2; pasada++)
                for (int a = 0; a < size; a++)
                    for (int b = 0; b + 11 <= size; b++)
                        if (Seq(m, pasada, a, b, true)) r += 40;
                        else if (Seq(m, pasada, a, b, false)) r += 40;
            // regla 4: que tan lejos de la mitad esta la cantidad de modulos oscuros
            int total = size * size;
            int k = (int)((Math.Abs((long)oscuros * 20 - (long)total * 10) + total - 1) / total) - 1;
            r += Math.Max(0, k) * 10;
            return r;
        }
        private static bool Seq(bool[,] m, int pasada, int a, int b, bool alReves)
        {
            // 1 0 1 1 1 0 1 con 0000 delante (o detras)
            int[] p = alReves ? new[] { 0, 0, 0, 0, 1, 0, 1, 1, 1, 0, 1 } : new[] { 1, 0, 1, 1, 1, 0, 1, 0, 0, 0, 0 };
            for (int i = 0; i < 11; i++)
            {
                bool v = pasada == 0 ? m[a, b + i] : m[b + i, a];
                if ((v ? 1 : 0) != p[i]) return false;
            }
            return true;
        }

        // ---------- EL LECTOR DE PRUEBA: lee de vuelta una matriz (la informacion de formato con su BCH, la mascara, el zigzag, el reparto en bloques y que la correccion de errores
        // de CADA bloque cuadre) y devuelve el texto de bytes que lleva, o null si algo no cuadra. Solo para --prueba-telefono: es una comprobacion APARTE de la que hizo el generador.
        internal static string Decodifica(bool[,] m, out string problema)
        {
            problema = null;
            int size = m.GetLength(0);
            if (size < 21 || size > 177 || (size - 17) % 4 != 0) { problema = "tamano raro"; return null; }
            int ver = (size - 17) / 4;
            // la informacion de formato, la primera copia
            int bits = 0;
            for (int i = 0; i <= 5; i++) if (m[i, 8]) bits |= 1 << i;
            if (m[7, 8]) bits |= 1 << 6; if (m[8, 8]) bits |= 1 << 7; if (m[8, 7]) bits |= 1 << 8;
            for (int i = 9; i < 15; i++) if (m[8, 14 - i]) bits |= 1 << i;
            int fmt = bits ^ 0x5412, datosF = fmt >> 10, rem = datosF;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            if (rem != (fmt & 0x3FF)) { problema = "el BCH del formato no cuadra"; return null; }
            int nivel = -1; for (int k = 0; k < 4; k++) if (bitsFormato[k] == (datosF >> 3)) nivel = k;
            int masc = datosF & 7;
            // la segunda copia debe decir lo mismo
            int bits2 = 0;
            for (int i = 0; i < 8; i++) if (m[8, size - 1 - i]) bits2 |= 1 << i;
            for (int i = 8; i < 15; i++) if (m[size - 15 + i, 8]) bits2 |= 1 << i;
            if (bits2 != bits) { problema = "las dos copias del formato no coinciden"; return null; }
            bool[,] mm = (bool[,])m.Clone(), fun = new bool[size, size];
            DibujaFijos(new bool[size, size], fun, ver, size);
            Mascara(mm, fun, masc, size);
            // el zigzag
            List<bool> bs = new List<bool>();
            for (int der = size - 1; der >= 1; der -= 2)
            {
                if (der == 6) der = 5;
                for (int vert = 0; vert < size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = der - j; bool arriba = ((der + 1) & 2) == 0; int y = arriba ? size - 1 - vert : vert;
                        if (!fun[y, x]) bs.Add(mm[y, x]);
                    }
            }
            int raw = NumRaw(ver) / 8;
            if (bs.Count < raw * 8) { problema = "faltan modulos"; return null; }
            byte[] cw = new byte[raw];
            for (int i = 0; i < raw * 8; i++) if (bs[i]) cw[i >> 3] |= (byte)(0x80 >> (i & 7));
            // de-intercalar
            int nb = numBloques[nivel][ver], eccLen = eccPorBloque[nivel][ver], cortos = nb - raw % nb, largoCorto = raw / nb;
            byte[][] datos = new byte[nb][], ecc = new byte[nb][];
            for (int i = 0; i < nb; i++) { datos[i] = new byte[largoCorto - eccLen + (i < cortos ? 0 : 1)]; ecc[i] = new byte[eccLen]; }
            int p = 0;
            for (int i = 0; i < largoCorto + 1; i++)
                for (int j = 0; j < nb; j++)
                {
                    if (i == largoCorto - eccLen && j < cortos) continue;   // (el hueco de un bloque corto)
                    if (i < datos[j].Length) datos[j][i] = cw[p++];
                    else { int ei = i - (largoCorto - eccLen + 1); if (ei >= 0 && ei < eccLen) ecc[j][ei] = cw[p++]; }
                }
            byte[] div = Divisor(eccLen);
            List<byte> todo = new List<byte>();
            for (int i = 0; i < nb; i++)
            {
                byte[] r = Resto(datos[i], 0, datos[i].Length, div);
                for (int k = 0; k < eccLen; k++) if (r[k] != ecc[i][k]) { problema = "la correccion de errores del bloque " + i + " no cuadra"; return null; }
                todo.AddRange(datos[i]);
            }
            // los datos: modo de bytes
            List<bool> db = new List<bool>(); foreach (byte b in todo) for (int k = 7; k >= 0; k--) db.Add(((b >> k) & 1) != 0);
            int q = 0; Func<int, int> leer = n2 => { int v = 0; for (int k = 0; k < n2; k++) v = (v << 1) | (db[q++] ? 1 : 0); return v; };
            if (leer(4) != 4) { problema = "no es modo de bytes"; return null; }
            int largo = leer(ver < 10 ? 8 : 16);
            byte[] t = new byte[largo]; for (int i = 0; i < largo; i++) t[i] = (byte)leer(8);
            return Encoding.UTF8.GetString(t);
        }

        // el codigo como texto (para las pruebas y las bitacoras: «#» oscuro, «.» claro; con el margen de 4 claros de la norma si margen = true)
        internal static string ComoTexto(bool[,] m, bool margen)
        {
            int n = m.GetLength(0), q = margen ? 4 : 0;
            StringBuilder sb = new StringBuilder();
            for (int y = -q; y < n + q; y++)
            {
                for (int x = -q; x < n + q; x++) sb.Append(x >= 0 && y >= 0 && x < n && y < n && m[y, x] ? '#' : '.');
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
