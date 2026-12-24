// fechas60: comprueba y mide el motor de las fechas nuevas sin la rocola (ver LEEME.md)
//   node volcador.js CLAVE | fechas60 compara CLAVE [cuantas]   compara dibujo por dibujo contra la maqueta y ensena las primeras diferencias
//   ROCOLA_SUAVE=1 node volcador.js CLAVE | fechas60 suave CLAVE [cuantas]   lo mismo como corre en la rocola (relojes que se suman), con la calma y el viento fijos
//   fechas60 brinca CLAVE [cuantas]                              la rocola de verdad (calma, viento, pantallas y raya que se mueven): que nada salte ni salga de golpe
//   node volcador.js CLAVE | fechas60 mide CLAVE                 lo que gasta por pantalla: puntos pintados, vertices, dibujos, microsegundos y memoria pedida
//   node volcador.js CLAVE | fechas60 vertices CLAVE CARPETA ESCENA CUADRO ...   deja en archivos los vertices de esos cuadros (los pinta foto.py)
//   fechas60 lista                                               que fechas ya estan hechas
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using D = Rocola.RocolaOsF6;

namespace Rocola
{
    internal static partial class Programa
    {
        private static readonly string[] MODOS = { "atraccion", "extendido", "normal", "disco", "buscador", "ayuda" }, SUC = { "moneda", "elige", "cambia", "mueve" },
            TIPOS = { "barra", "letras", "boton", "buscar", "panel", "lista", "tarjeta", "pastilla", "lente", "marco", "cubo", "casilla" }, QUE = { "tras", "arriba", "delante", "viste", "cubo", "gorro", "avance" };
        private static readonly double[] ONDA = Onda(), bandas = new double[8];
        private static double[] Onda()
        {
            double[] o = new double[136];
            for (int i = 0; i < 136; i++) { double u = i / 136.0, s = u < .06 ? .22 : u < .28 ? .5 : u < .42 ? .88 : u < .6 ? .55 : u < .76 ? .95 : u < .84 ? .4 : u < .95 ? 1 : .25; o[i] = D.Lim(s * (.62 + .38 * Math.Abs(Math.Sin(i * 1.7) * Math.Cos(i * .61))) + .1 * D.Az(i + 400), .1, 1); }
            return o;
        }
        // ---- el chorro de numeros del volcador
        private static Stream ent; private static readonly byte[] buf = new byte[1 << 20]; private static int bi, bn; private static readonly double[] a = new double[64]; private static int na;
        private static double Num() { while (bn - bi < 8) { Array.Copy(buf, bi, buf, 0, bn - bi); bn -= bi; bi = 0; int k = ent.Read(buf, bn, buf.Length - bn); if (k <= 0) throw new EndOfStreamException("el volcador se corto"); bn += k; } double v = BitConverter.ToDouble(buf, bi); bi += 8; return v; }
        private static int Sigue() { int c = (int)Num(); na = (int)Num(); for (int i = 0; i < na; i++) a[i] = Num(); return c; }
        private static bool S(double v) { return v != 0; }
        private static string F(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        private static int Main(string[] g)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            if (g.Length == 0) { Console.WriteLine("fechas60 lista | compara CLAVE | suave CLAVE | brinca CLAVE | mide CLAVE | vertices CLAVE CARPETA ESCENA CUADRO..."); return 2; }
            if (g[0] == "lista") { foreach (string c in RocolaOsF6Fechas.Claves) Console.WriteLine((RocolaOsF6Fechas.Nueva(c).Hecha ? "hecha      " : "pendiente  ") + c); return 0; }
            string k = g[1]; RocolaOsF6Fecha f = Nueva(k); if (f == null) { Console.WriteLine("no hay fecha " + k); return 2; }
            if (!f.Hecha) { Console.WriteLine(k + ": todavia no se pasa de la maqueta"); return 3; }
            RocolaOsF6Hoja h = RocolaOsF6Hoja.Lee(Motor(k) ? "navidad" : k); ent = Console.OpenStandardInput(); D.DeTajo = g[0] == "compara" || g[0] == "vertices"; D.RelojDeTajo = g[0] == "suave";
            if (g[0] == "brinca") return Brinca(k, f, h, g.Length > 2 ? int.Parse(g[2]) : 3);
            if (g[0] == "compara" || g[0] == "suave") return Compara(k, f, h, g.Length > 2 ? int.Parse(g[2]) : 3);
            if (g[0] == "mide") return Mide(k, f, h);
            if (g[0] == "vertices") return Vertices(k, f, h, g);
            return 2;
        }
        // todo1, todo2 y todo3 (motor/) no son fechas: comprueban el motor entero con la hoja de la Navidad
        private static bool Motor(string k) { return k.StartsWith("todo"); }
        private static RocolaOsF6Fecha Nueva(string k) { return k == "todo1" ? new F6Fecha_todo1() : k == "todo2" ? new F6Fecha_todo2() : k == "todo3" ? new F6Fecha_todo3() : RocolaOsF6Fechas.Nueva(k); }
        private static RocolaOsF6Estado Estado()
        {
            for (int i = 0; i < 8; i++) bandas[i] = a[20 + i];
            return new RocolaOsF6Estado { modo = (int)a[1], hora = a[2], y0 = a[3], ca = a[4], viento = a[5], golpe = a[6], suena = S(a[7]), quieta = S(a[8]), lista = S(a[9]), hayElegida = S(a[10]), elegidaX = a[11], elegidaY = a[12], elegidaL = a[13], ambR = a[14], ambG = a[15], ambB = a[16], noche = a[17], ta = a[18], ll = a[19], dia = a[34] };
        }
        private static bool noHubo;
        private static void Pinta()
        {
            switch ((int)a[0])
            {
                case 0: D.Tras(); break; case 1: D.Arriba(); break; case 2: D.Delante(); break;
                case 3: D.Viste((int)a[1], a[2], a[3], a[4], a[5], a[6], na > 7 ? a[7] : 1); break;
                case 4: D.Cubo(a[1], a[2], a[3], a[4]); break; case 5: D.Gorro(a[1], a[2], a[3], a[4], a[5]); break;
                case 6: noHubo = !D.Avance(a[1], a[2], a[3], a[4], (uint)a[5], S(a[6]), ONDA); break;
            }
        }
        private static string DiQue() { string s = QUE[(int)a[0]]; if (s == "viste") s += " " + TIPOS[(int)a[1]]; for (int i = s.StartsWith("viste") ? 2 : 1; i < na; i++) s += (i < 3 && s.IndexOf('(') < 0 ? " (" : ", ") + F(a[i]); return s.IndexOf('(') >= 0 ? s + ")" : s; }

        // ---------- compara
        private const double LUGAR = .05, ALFA = .004;
        private static Apunte Maqueta()
        {
            Apunte p = default; p.q = (Que)(int)a[0];
            switch (p.q)
            {
                case Que.Imagen: p.n = (int)a[1]; p.a = a[2]; p.b = a[3]; p.c = a[4]; p.d = a[5]; p.x0 = a[6]; p.y0 = a[7]; p.x1 = a[8]; p.y1 = a[9]; p.x2 = a[10]; p.y2 = a[11]; p.al = a[12]; p.suma = S(a[13]); p.crudo = S(a[14]); break;
                case Que.Brillo: p.x0 = a[1]; p.y0 = a[2]; p.a = a[3]; p.b = a[4]; p.n = (int)a[5]; p.al = a[6]; break;
                case Que.Sombra: p.x0 = a[1]; p.y0 = a[2]; p.a = a[3]; p.b = a[4]; p.al = a[5]; break;
                case Que.Hilo: p.x0 = a[1]; p.y0 = a[2]; p.x1 = a[3]; p.y1 = a[4]; p.a = a[5]; p.n = (int)a[6]; p.al = a[7]; break;
                case Que.Rayita: p.x0 = a[1]; p.y0 = a[2]; p.a = a[3]; p.b = a[4]; p.n = (int)a[5]; p.al = a[6]; break;
            }
            return p;
        }
        private static bool Igual(in Apunte m, in Apunte c, out string por)
        {
            por = m.q != c.q ? "otra clase de dibujo" : m.n != c.n ? (m.q == Que.Imagen ? "otra imagen" : "otro color") : null; if (por != null) return false;
            double d = 0; void Ve(double x, double y) { double v = Math.Abs(x - y); if (!(v <= d)) d = double.IsNaN(v) ? 1e9 : v; }
            Ve(m.a, c.a); Ve(m.b, c.b); Ve(m.c, c.c); Ve(m.d, c.d); if (d > LUGAR) { por = (m.q == Que.Imagen ? "otro pedazo de la imagen" : "otro tamano") + ", por " + F(d); return false; }
            Ve(m.x0, c.x0); Ve(m.y0, c.y0); Ve(m.x1, c.x1); Ve(m.y1, c.y1); Ve(m.x2, c.x2); Ve(m.y2, c.y2); if (d > LUGAR) { por = "otro lugar, por " + F(d) + " puntos"; return false; }
            if (!(Math.Abs(m.al - c.al) <= ALFA)) { por = "otra transparencia"; return false; }
            if (m.q == Que.Imagen && RocolaOsF6.Hoja.Imagenes[m.n].Cruda == (m.crudo ? 0 : 1)) { por = "la hoja no la trae " + (m.crudo ? "cruda" : "con tinta") + " (falta en CRUDAS o DOBLES de hojas.py)"; return false; }
            if (m.suma != c.suma) { por = "suma luz en uno y en otro no"; return false; } if (m.crudo != c.crudo) { por = "crudo en uno y en otro no"; return false; }
            return true;
        }
        private static string Di(in Apunte p, RocolaOsF6Hoja h)
        {
            string al = "  al " + F(p.al);
            switch (p.q)
            {
                case Que.Imagen: { RocolaOsF6Imagen q = h.Imagenes[p.n]; double w = Math.Sqrt((p.x1 - p.x0) * (p.x1 - p.x0) + (p.y1 - p.y0) * (p.y1 - p.y0)), l = Math.Sqrt((p.x2 - p.x0) * (p.x2 - p.x0) + (p.y2 - p.y0) * (p.y2 - p.y0)); return "imagen " + q.Nombre + "  centro " + F((p.x1 + p.x2) / 2) + ", " + F((p.y1 + p.y2) / 2) + "  mide " + F(w) + " x " + F(l) + " (cuadro completo " + F(w / p.c * q.FW) + " x " + F(l / p.d * q.FH) + ")  giro " + F(Math.Atan2(p.y1 - p.y0, p.x1 - p.x0)) + ((p.x1 - p.x0) * (p.y2 - p.y0) - (p.y1 - p.y0) * (p.x2 - p.x0) < 0 ? " volteada" : "") + (p.c < q.W - .01 || p.d < q.H - .01 ? "  (pedazo " + F(p.a) + ", " + F(p.b) + " de " + F(p.c) + " x " + F(p.d) + ")" : "") + al + (p.suma ? " suma" : "") + (p.crudo ? " crudo" : ""); }
                case Que.Brillo: return "brillo " + Rgb(p.n) + "  en " + F(p.x0) + ", " + F(p.y0) + "  radio " + F(p.a) + (p.a != p.b ? " x " + F(p.b) : "") + al;
                case Que.Sombra: return "sombra  en " + F(p.x0 + p.a / 2) + ", " + F(p.y0 + p.b / 2) + "  ancho " + F(p.a) + al;
                case Que.Hilo: return "hilo " + Rgb(p.n) + "  de " + F(p.x0) + ", " + F(p.y0) + " a " + F(p.x1) + ", " + F(p.y1) + "  grueso " + F(p.a) + al;
                default: return "rayita " + Rgb(p.n) + "  en " + F(p.x0) + ", " + F(p.y0) + "  de " + F(p.a) + " x " + F(p.b) + al;
            }
        }
        private static string Rgb(int c) { return (c >> 16 & 255) + "," + (c >> 8 & 255) + "," + (c & 255); }

        private static int Compara(string k, RocolaOsF6Fecha f, RocolaOsF6Hoja h, int cuantas)
        {
            D.Apuntando = true; long dibujos = 0, cuadros = 0, mal = 0; int escena = 0, enEscena = 0, dichas = 0; string estado = "", que = "", ultimos = ""; List<Apunte> maq = new List<Apunte>(); Dictionary<string, int> porQue = new Dictionary<string, int>();
            void Falla(string s) { mal++; if (dichas < cuantas) { dichas++; Console.WriteLine("DIFERENCIA " + dichas + " en " + k + "\n  escena " + escena + ", cuadro " + enEscena + ": " + estado + "\n  pintando: " + que + (s.StartsWith("  ") ? "\n" : "\n  ") + s); } }
            void Cuenta(string q) { porQue.TryGetValue(q, out int n); porQue[q] = n + 1; }
            while (true)
            {
                int c = Sigue(); if (c == 9) break;
                if (c == 1) { escena = (int)a[0]; enEscena = -1; ultimos = ""; D.PonFecha(f, h); D.Olvida(); }
                else if (c == 3) { D.Pasa((int)a[0]); ultimos += (ultimos == "" ? "" : ", ") + SUC[(int)a[0]] + " en t=" + F(D.t); }
                else if (c == 2)
                {
                    cuadros++; enEscena++; RocolaOsF6Estado o = Estado(); D.Cuadro(a[0], o, bandas);
                    estado = MODOS[o.modo] + ", t=" + F(a[0]) + ", hora " + F(o.hora) + (o.suena ? ", con musica" : ", sin musica") + ", viento " + F(o.viento) + (o.lista ? ", con la lista" : "") + (o.quieta ? ", portada quieta" : "") + (ultimos == "" ? "" : "; sucesos: " + ultimos); que = "(el estado)";
                    if (Math.Abs(D.al - a[28]) > 1e-9 || Math.Abs(D.lis - a[29]) > 1e-9 || Math.Abs(D.qui - a[30]) > 1e-9) Falla("al, lis, qui: maqueta " + a[28] + " " + a[29] + " " + a[30] + "  C# " + D.al + " " + D.lis + " " + D.qui);
                    if (Math.Abs(D.TinteR * 255 - a[31]) + Math.Abs(D.TinteG * 255 - a[32]) + Math.Abs(D.TinteB * 255 - a[33]) > .01) Falla("la tinta: maqueta " + a[31] + " " + a[32] + " " + a[33] + "  C# " + D.TinteR * 255 + " " + D.TinteG * 255 + " " + D.TinteB * 255);
                }
                else if (c == 4) { que = DiQue(); maq.Clear(); D.nApuntes = 0; noHubo = false; int v0 = D.nV; Pinta(); string v = Vertices(h, v0); if (v != null) { Falla("los vertices: " + v); Cuenta("vertices mal"); } }
                else if (c == 5) { if ((int)a[0] == 9) { if (!noHubo) Falla("la maqueta no cambia la barra de la cancion y C# si"); else noHubo = false; } else maq.Add(Maqueta()); }
                else if (c == 6)
                {
                    if (noHubo) Falla("C# no cambia la barra de la cancion y la maqueta si");
                    int n = Math.Max(maq.Count, D.nApuntes); dibujos += n;
                    for (int i = 0; i < n; i++)
                    {
                        if (i >= maq.Count) { Falla("dibujo " + (i + 1) + ": en C# sobra (la maqueta pinta " + maq.Count + " y C# " + D.nApuntes + ")\n    C#      " + Di(D.Apuntes[i], h)); Cuenta("sobra"); break; }
                        if (i >= D.nApuntes) { Falla("dibujo " + (i + 1) + ": en C# falta (la maqueta pinta " + maq.Count + " y C# " + D.nApuntes + ")\n    maqueta " + Di(maq[i], h)); Cuenta("falta"); break; }
                        if (Igual(maq[i], D.Apuntes[i], out string por)) continue;
                        Falla("dibujo " + (i + 1) + " de " + maq.Count + ": " + por + "\n    maqueta " + Di(maq[i], h) + "\n    C#      " + Di(D.Apuntes[i], h) + (i > 0 ? "\n    (el de antes, igual: " + Di(maq[i - 1], h) + ")" : ""));
                        Cuenta((maq[i].q == Que.Imagen ? h.Imagenes[maq[i].n].Nombre : maq[i].q.ToString()) + ": " + (por.IndexOf(", por") > 0 ? por.Substring(0, por.IndexOf(", por")) : por)); break;   // la primera de cada llamada: las demas suelen venir de esa
                    }
                }
            }
            if (D.Perdidos > 0) { mal++; Console.WriteLine("NO CUPIERON " + D.Perdidos + " dibujos en el arreglo de vertices"); }
            foreach (KeyValuePair<string, int> p in porQue) Console.WriteLine("  " + p.Value + " llamadas con " + p.Key);
            Console.WriteLine((mal == 0 ? "IGUAL " : "MAL ") + k + (D.DeTajo ? "" : " (suave)") + ": " + dibujos + " dibujos en " + cuadros + " cuadros, y sus vertices" + (peorOnda + peorTira > 0 ? " (la guirnalda, a " + F(peorOnda) + " puntos de la mitad de cada rebanada; las orillas, a " + F(peorTira) + ")" : "") + (mal > 0 ? ", " + mal + " diferencias" : ""));
            return mal == 0 ? 0 : 1;
        }
    }
}
