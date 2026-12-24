// «fechas60 brinca»: LA ROCOLA DE VERDAD, no la maqueta. A 60 cuadros por segundo y con horas de prendida: alguien toca botones (la calma baja a .35 en .4 s y vuelve en
// 3 s), el viento cambia, se abre y se cierra «ahora suena» (la raya sube y baja con el), va y viene la atraccion con su lista, y se abre un disco. En cada
// cuadro cada imagen tiene que tener su pareja cerca en el cuadro de antes: si algo salta de lugar, sale o se va de golpe, se dice. Los sucesos no van aqui (un
// estallido si sale de golpe). Lo que ES asi (una rueda que cruza de prisa, una tecla que se prende, una pagina que se voltea) brinca igual con la pantalla, la calma y
// el viento quietos: se corre antes asi y no se cuenta. Al final lo corre otra vez «de tajo», como la maqueta: ahi TIENE que haber brincos, o la prueba no sirve.
using System;
using System.Collections.Generic;
using D = Rocola.RocolaOsF6;

namespace Rocola
{
    internal static partial class Programa
    {
        private const double LEJOS = 14, SEVE = .14, ALTO = 1024, PARED = 921.4, SUENA = 697.6;
        private static readonly Apunte[] ya = new Apunte[8192];
        private static double brX, brY;
        private static void Centro(in Apunte p) { if (p.q == Que.Imagen) { brX = (p.x1 + p.x2) / 2; brY = (p.y1 + p.y2) / 2; } else { brX = p.x0; brY = p.y0; } }
        private static bool Pareja(in Apunte p, Apunte[] l, int n, double cerca, double alfa)
        {
            Centro(p); double x = brX, y = brY, m = 1e9, a = 0;
            for (int i = 0; i < n; i++) { if (l[i].q != p.q) continue; Centro(l[i]); double dx = brX - x, dy = brY - y, d = dx * dx + dy * dy; if (d < cerca * cerca) { m = Math.Min(m, d); a = Math.Max(a, l[i].al); } }
            return m < 1e9 && p.al - a < alfa;
        }
        // que pantalla y cuanto de reposo hay en el segundo s
        private static int Guion(double s, out bool elige, out bool abre, out bool li)
        {
            elige = s > 3 && s < 4.5 || s > 12 && s < 13 || s > 27.2 && s < 30; abre = s > 6 && s < 12 || s > 14 && s < 14.4 || s > 15 && s < 19; li = s > 23 && s < 26;
            return s > 20 && s < 27.2 || s > 34 && s < 34.2 || s > 35 ? D.atraccion : s > 30 && s < 32 ? D.disco : D.normal;
        }
        private static readonly HashSet<long> asiEs = new HashSet<long>(); private static long asi; private static readonly int[] asiVeces = new int[1000]; private const int SIEMPRE = 5;     // cuadro * 1000 + imagen; y cuantas veces cada imagen: la que brinca SIEMPRE o mas con todo quieto es asi (las teclas de un piano que toca solo)
        private static long Recorre(RocolaOsF6Fecha f, RocolaOsF6Hoja h, bool tajo, int cuantas, out long imagenes, int fija = -1)     // fija: siempre esa pantalla, con calma y viento quietos
        {
            D.DeTajo = tajo; D.Apuntando = true; D.PonFecha(f, h); D.Olvida(); long mal = 0; imagenes = 0; int dichas = 0, nYa = 0; double paso = 1, reposo = 0, y0a = 0, rea = 0, ea = 1; const double DT = 1 / 60.0;
            for (int i = 0; i < 38 * 60; i++)
            {
                double s = i * DT, t = 7300.123 + s; bool elige, abre, li; int m = Guion(s, out elige, out abre, out li);
                paso = D.Lim(paso + (elige ? -DT / .4 : DT / 3)); double ca = .35 + .65 * D.Sv(paso), fin = abre && m == D.normal ? 1 : 0; reposo += (fin - reposo) * (1 - Math.Exp(-DT * (fin > 0 ? 3.5 : 9))); if (Math.Abs(fin - reposo) < .001) reposo = fin;
                double y0 = PARED + (SUENA - PARED) * reposo; if (m == D.normal && reposo > .5) m = D.extendido;
                double viento = .5 + .45 * Math.Sin(s * .8); if (fija >= 0) { m = fija; ca = 1; viento = .5; reposo = m == D.extendido ? 1 : 0; y0 = m == D.extendido ? SUENA : PARED; }
                RocolaOsF6Estado o = new RocolaOsF6Estado { modo = m, hora = 21, y0 = y0, ca = ca, viento = viento, suena = m != D.atraccion, golpe = m == D.atraccion ? 0 : .3 + .3 * Math.Sin(s * 5), quieta = li ? false : s % 6 > 1.2, lista = li && m == D.atraccion,
                    hayElegida = m == D.normal, elegidaX = 326, elegidaY = 239, elegidaL = 200, ambR = .1, ambG = .15, ambB = .33, noche = 1, reposo = reposo, rayaPared = PARED, rayaSuena = SUENA };
                for (int j = 0; j < 8; j++) bandas[j] = .3 + .25 * Math.Sin(s * (1.3 + j * .4) + j);
                D.Cuadro(t, o, bandas); D.nApuntes = 0; D.Tras(); D.Arriba();
                double cerca = LEJOS + 1.3 * Math.Abs(y0 - y0a) + 900 * Math.Abs(D.e - ea), alfa = .34 + .022 * Math.Abs(y0 - y0a), seve = SEVE + 2.2 * Math.Abs(reposo - rea); y0a = y0; rea = reposo; ea = D.e;   // (de una pantalla a otra todo crece o se achica, y lo que esta lejos de su ancla camina con eso; «ahora suena» se cierra de prisa: en un cuadro baja una septima parte, y lo que cae sale de la zona de los textos, que se apaga en 60 puntos)
                if (i > 60)
                    for (int lado = 0; lado < 2; lado++)
                    {
                        Apunte[] A = lado == 0 ? D.Apuntes : ya, B = lado == 0 ? ya : D.Apuntes; int nA = lado == 0 ? D.nApuntes : nYa, nB = lado == 0 ? nYa : D.nApuntes;
                        for (int j = 0; j < nA; j++)
                        {
                            if (A[j].q != Que.Imagen || A[j].al < seve) continue; Centro(A[j]); if (brX < 2 || brX > D.W - 2 || brY < 2 || brY > ALTO - 2) continue; imagenes++;   // (lo que asoma por la orilla de la pantalla no cuenta)
                            if (Pareja(A[j], B, nB, cerca, alfa)) continue; if (fija >= 0) { asiEs.Add(i * 1000L + A[j].n); asiVeces[A[j].n]++; continue; }
                            if (!tajo && (asiVeces[A[j].n] >= SIEMPRE || asiEs.Contains(i * 1000L + A[j].n) || asiEs.Contains((i - 1) * 1000L + A[j].n) || asiEs.Contains((i + 1) * 1000L + A[j].n))) { asi++; continue; } mal++;
                            if (dichas < cuantas) { dichas++; Console.WriteLine("  " + F(s) + " s, pantalla " + MODOS[m] + ", reposo " + F(reposo) + ", calma " + F(ca) + (lado == 0 ? ": sale de golpe  " : ": se va de golpe  ") + Di(A[j], h)); }
                        }
                    }
                nYa = D.nApuntes; Array.Copy(D.Apuntes, ya, nYa);
            }
            return mal;
        }
        // D.Reloj: con la velocidad fija da t * vel; si cambia, nunca avanza en un cuadro mas que la velocidad de ese cuadro; y cada numero lleva su cuenta
        private static bool RelojBien(RocolaOsF6Fecha f, RocolaOsF6Hoja h)
        {
            D.DeTajo = false; D.Apuntando = false; D.PonFecha(f, h); double antes = 0; bool bien = true;
            for (int i = 0; i < 3000; i++)
            {
                double t = 90000.7 + i / 60.0, v = 1 + Math.Sin(i * .05); D.Cuadro(t, new RocolaOsF6Estado { modo = D.normal, y0 = PARED, ca = 1, ambR = .1, ambG = .1, ambB = .3 }, bandas);
                double fijo = D.Reloj(900, .7), r = D.Reloj(901, v); bien &= Math.Abs(fijo - t * .7) < 1e-6 && D.Reloj(901, v) == r && (i == 0 || Math.Abs(r - antes - v / 60) < 1e-6); antes = r;
            }
            return bien;
        }
        private static int Brinca(string k, RocolaOsF6Fecha f, RocolaOsF6Hoja h, int cuantas)
        {
            if (!RelojBien(f, h)) { Console.WriteLine("BRINCA " + k + ": D.Reloj no lleva bien la cuenta"); return 1; }
            asiEs.Clear(); Array.Clear(asiVeces); asi = 0; for (int m = D.atraccion; m <= D.normal; m++) Recorre(f, h, false, 0, out _, m);
            long n, mal = Recorre(f, h, false, cuantas, out n), tajo = Recorre(f, h, true, 0, out _);
            Console.WriteLine((mal == 0 ? "SIN BRINCOS " : "BRINCA ") + k + ": " + mal + " de " + n + " imagenes en 2280 cuadros" + (asi > 0 ? ", sin contar " + asi + " que asi son" : "") + " (de tajo, como la maqueta, serian " + tajo + (tajo == 0 && n > 0 ? ": ESTA PRUEBA NO SIRVE" : "") + ")");
            return mal == 0 && (tajo > 0 || n == 0) ? 0 : 1;
        }
    }
}
