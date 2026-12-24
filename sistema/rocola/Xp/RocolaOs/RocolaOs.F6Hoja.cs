// LAS FECHAS NUEVAS (la 60; el dueno aprobo la maqueta de las 22 el 24-12-2026): LA HOJA de una fecha. Cada fecha lleva UNA imagen con todo lo suyo
// (RocolaOs/Recursos/fechas/CLAVE.webp, recurso «f6-CLAVE.webp») y sus datos en un solo archivo para las 22 (fechas.txt, recurso «f6-fechas.txt»; lo hace
// Pruebas/Fechas60/hojas.py): donde esta cada imagen en la hoja, su tamano completo, su malla recortada y sus puntos de luz. Aqui solo se leen esos datos;
// la imagen la abre quien pinta (y le pasa Aclara antes de subirla). Se lee una vez, al poner la fecha (fuera del hilo de la pantalla); en cada cuadro no se busca nada por nombre.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace Rocola
{
    // un punto de luz de una imagen: x, y de 0 a 1 de su cuadro completo (se puede leer p[0], p[1] como en la maqueta)
    internal readonly struct RocolaOsF6Punto
    {
        internal readonly double x, y;
        internal RocolaOsF6Punto(double x, double y) { this.x = x; this.y = y; }
        internal double this[int i] { get { return i == 0 ? x : y; } }
    }

    // una imagen de la hoja, en puntos de la hoja: donde esta (X, Y, W, H), donde empieza dentro de su cuadro completo (OX, OY) y el cuadro completo (FW, FH)
    internal struct RocolaOsF6Imagen
    {
        internal double X, Y, W, H, OX, OY, FW, FH;
        internal int M, N;              // su malla: N columnas desde M en MX, MT, MB
        internal double Sobra;          // que parte del rectangulo NO se pinta con la malla (0 a 1)
        internal double B0, B1, B2, B3, B4, B5, B6, B7;   // el reflejo del piso: de donde a donde hay imagen en cada una de sus cuatro rebanadas (de abajo a arriba)
        internal double CX, CY;         // donde esta la copia que se pinta cruda (sin la tinta de la hora); casi siempre es la misma
        internal int Cruda;             // 0: solo se pinta con tinta · 1: solo cruda · 2: de las dos maneras (va dos veces en la hoja). Para las pruebas
        internal string Nombre;         // solo para las pruebas y la bitacora
    }

    internal sealed class RocolaOsF6Hoja
    {
        internal string Clave; internal int Ancho, Alto;
        internal RocolaOsF6Imagen[] Imagenes;
        internal RocolaOsF6Punto[][] Puntos;            // por imagen; las que no tienen, un arreglo vacio
        internal float[] MX, MT, MB;                    // las mallas: x de cada columna, su orilla de arriba y la de abajo (en puntos de la hoja, desde la esquina de la imagen)
        // los cuatro pedazos blancos: el brillo redondo (128x128), la sombra de contacto (128x32), un cuadrito lleno (4x4) y una raya de un punto de ancho (1x4)
        internal double BrilloX, BrilloY, SombraX, SombraY, BlancoX, BlancoY, RayaX, RayaY;

        internal static string Recurso(string clave) { return "f6-" + clave + ".webp"; }

        internal static RocolaOsF6Hoja Lee(string clave)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("f6-fechas.txt"))
            {
                if (s == null) throw new InvalidDataException("no esta f6-fechas.txt");
                using (StreamReader r = new StreamReader(s)) return Lee(clave, r);
            }
        }
        internal static RocolaOsF6Hoja Lee(string clave, TextReader r)
        {
            RocolaOsF6Hoja h = null; List<RocolaOsF6Imagen> im = new List<RocolaOsF6Imagen>(); List<RocolaOsF6Punto[]> pu = new List<RocolaOsF6Punto[]>();
            List<float> mx = new List<float>(), mt = new List<float>(), mb = new List<float>(); string l;
            while ((l = r.ReadLine()) != null)
            {
                if (l.Length < 2 || l[1] != ' ') continue;
                if (l[0] == 'F') { if (h != null) break; string[] f = l.Split(' '); if (f[1] == clave) h = new RocolaOsF6Hoja { Clave = clave, Ancho = (int)N(f[2]), Alto = (int)N(f[3]) }; continue; }
                if (h == null) continue;
                string[] p = l.Split(' ');
                if (l[0] == 'E')
                {
                    double x = N(p[2]), y = N(p[3]);
                    if (p[1] == "brillo") { h.BrilloX = x; h.BrilloY = y; } else if (p[1] == "sombra") { h.SombraX = x; h.SombraY = y; }
                    else if (p[1] == "blanco") { h.BlancoX = x; h.BlancoY = y; } else if (p[1] == "raya") { h.RayaX = x; h.RayaY = y; }
                }
                else if (l[0] == 'I')
                {
                    RocolaOsF6Imagen q = new RocolaOsF6Imagen { Nombre = p[1], X = N(p[2]), Y = N(p[3]), W = N(p[4]), H = N(p[5]), OX = N(p[6]), OY = N(p[7]), FW = N(p[8]), FH = N(p[9]), M = mx.Count }; q.CX = q.X; q.CY = q.Y;
                    q.B0 = N(p[10]); q.B1 = N(p[11]); q.B2 = N(p[12]); q.B3 = N(p[13]); q.B4 = N(p[14]); q.B5 = N(p[15]); q.B6 = N(p[16]); q.B7 = N(p[17]);
                    double area = 0;
                    for (int i = 18; i + 2 < p.Length; i += 3)
                    {
                        mx.Add((float)N(p[i])); mt.Add((float)N(p[i + 1])); mb.Add((float)N(p[i + 2])); int c = mx.Count - 1;
                        if (c > q.M) area += (mx[c] - mx[c - 1]) * (mb[c] - mt[c] + mb[c - 1] - mt[c - 1]) / 2.0;
                    }
                    q.N = mx.Count - q.M; q.Sobra = Math.Max(0, 1 - area / (q.W * q.H)); im.Add(q); pu.Add(Array.Empty<RocolaOsF6Punto>());
                }
                else if (l[0] == 'C') { RocolaOsF6Imagen q = im[im.Count - 1]; q.CX = N(p[1]); q.CY = N(p[2]); q.Cruda = p[3] == "1" ? 2 : 1; im[im.Count - 1] = q; }
                else if (l[0] == 'P')
                {
                    RocolaOsF6Punto[] a = new RocolaOsF6Punto[(p.Length - 1) / 2];
                    for (int i = 0; i < a.Length; i++) a[i] = new RocolaOsF6Punto(N(p[1 + 2 * i]), N(p[2 + 2 * i]));
                    pu[pu.Count - 1] = a;
                }
            }
            if (h == null) throw new InvalidDataException("no hay hoja de " + clave);
            h.Imagenes = im.ToArray(); h.Puntos = pu.ToArray(); h.MX = mx.ToArray(); h.MT = mt.ToArray(); h.MB = mb.ToArray();
            return h;
        }
        // ANTES DE SUBIR LA HOJA A LA TARJETA, una sola vez: aclara lo medio transparente igual que la maqueta al ponerle la tinta de la hora (los pelitos de las ramas,
        // el humo y la escarcha salian un poco mas claros, y asi se aprobo): el color queda 1 - alfa * (1 - color). «puntos» es la hoja abierta en RGBA de 8 bits con el
        // color YA multiplicado por su transparencia (premultiplicada) y «paso» los bytes de un renglon. Lo que solo se pinta crudo no se toca. No pide memoria
        internal void Aclara(Span<byte> puntos, int paso)
        {
            for (int i = 0; i < Imagenes.Length; i++)
            {
                ref readonly RocolaOsF6Imagen q = ref Imagenes[i]; if (q.Cruda == 1) continue;
                for (int y = (int)q.Y; y < (int)(q.Y + q.H); y++)
                {
                    Span<byte> f = puntos.Slice(y * paso + (int)q.X * 4, (int)q.W * 4);
                    for (int x = 0; x < f.Length; x += 4) { int a = f[x + 3]; if (a == 0 || a == 255) continue; for (int c = 0; c < 3; c++) f[x + c] = (byte)((a * (f[x + c] + 255 - a) + 127) / 255); }
                }
            }
        }
        private static double N(string s) { return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }
    }
}
