// rocola-xp --prueba-cielo67 QUE [clima] [hora] [modo] [cuadros]: los ahorros del cielo de la 67 dan LO MISMO que antes.
// QUE: lista (las estrellas a la vista) o nube (la tira de nubes cortada): el cielo solo, dos veces con los mismos numeros, y cuantos puntos cambian;
//      fundido: el cambio de patron cuadro a cuadro, que se funde y no parpadea;
//      patron (sin tarjeta): 2 000 patrones, cuantas grandes y medianas quedan a la vista y que tan separadas; la perilla de cada cuanto, y el cielo que salta de hora;
//      cuentas (las estrellas que caen en la pantalla, el contorno de los vidrios, la malla de los adornos, bit por bit, contra la cuenta de antes escrita aqui) y lo que cuesta cada una.
//      La aurora: --prueba-aurora-idx y --prueba-aurora-cuentas
#if ROCOLA_GPU
using System;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Threading;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe class RocolaOsCielo67Prueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-cielo67", Prueba); }
        private const int W = 640, H = 512;
        private static uint fondo;
        private static RocolaOsCieloFoto FotoDe(int hora, double mas, string clima)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.HazFoto(false);
            f.Lat = 20.67; f.Lon = -103.35; f.Utc = new DateTime(2026, 12, 29, 6, 0, 0, DateTimeKind.Utc).AddHours(hora).AddSeconds(mas);
            f.DN6 = f.CL2 = f.CL3 = f.CL4 = true; f.ClimaSabido = f.ClimaReal = true; f.Real = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar(clima));
            return f;
        }
        // LAS ESTRELLAS: en cada cuadro la misma pantalla dos veces, con todas y con la lista. El reloj del cielo y el del patron corren a un segundo por cuadro; la
        // escena cambia cada 100 cuadros (el horizonte sube y baja)
        private static int Lista(RocolaOsCnMotor.Dado dado, string clima, int hora, int cuadros)
        {
            RocolaOsCnMotor.Cuadro(dado, -1, true); while (RocolaOsCnMotor.Adelanta(2)) { }
            RocolaOsCieloFoto f = FotoDe(hora, 0, clima); RocolaOsCnCuadro c = RocolaOsCn.Cuadro; double ms = 100000;
            var e = new RocolaOsCieloEscena { Ancho = W, Alto = H, Horizonte = 417, Modo = 1, Calma = 1, Dt = .25, Ms = ms };
            for (int k = 0; k < 6000 && !c.Listo; k++) { RocolaOsCn.CalculaCon(null, e, f); Thread.Sleep(1); }
            for (int k = 0; k < 900 && !RocolaOsCnMotor.Lista; k++) { RocolaOsCn.CalculaCon(null, e, f); RocolaOsCnMotor.Cuadro(dado, 0, true); }
            byte[] x = new byte[W * H * 4], y = new byte[W * H * 4]; long malos = 0, tot = 0, todas = 0, lista = 0; int peor = 0, sin = 0, conLista = 0, minimo = int.MaxValue, maximo = 0;
            var quieto = dado; quieto.Dt = 0; dado.Dt = 1f;
            for (int k = 0; k < cuadros; k++)
            {
                if (k % 10 == 0) f = FotoDe(hora, k, clima);
                // (y lo que puede pasar en medio: otro detalle, del estilo nuevo al anterior y de vuelta -o la tarjeta que se pierde: se suelta todo igual-, la hora que salta)
                int nivel = k / 70 % 3; if (k >= 230) f = FotoDe(hora, k + 5400, clima);
                if (k == 150) { RocolaOsCnMotor.Cuadro(dado, -1, true); while (RocolaOsCnMotor.Adelanta(2)) { } }
                if (k == 150 || k % 70 == 0) for (int q = 0; q < 900 && (q < 4 || !RocolaOsCnMotor.Lista || RocolaOsCnMotor.NivelHecho != nivel); q++) RocolaOsCnMotor.Cuadro(quieto, nivel, true);
                e.Modo = k / 100 % 2 == 0 ? 1 : 4; e.Horizonte = k / 100 % 2 == 0 ? 417 : 300; dado.Modo = quieto.Modo = e.Modo; e.Dt = .0166; e.Ms = ms += 16.6;
                RocolaOsCn.CalculaCon(null, e, f); RocolaOsCnLista.Encendida = true; RocolaOsCnMotor.Cuadro(dado, nivel, true);
                RocolaOsCnLista.Vertices = RocolaOsCnLista.Dibujos = 0; RocolaOsCnLista.Encendida = false; RocolaOsCnMotor.EstiraPrueba(quieto, 0, 0); Lee(x); int a = RocolaOsCnLista.Vertices;
                RocolaOsCnLista.Vertices = 0; RocolaOsCnLista.Encendida = true; RocolaOsCnMotor.EstiraPrueba(quieto, 0, 0); Lee(y); int b = RocolaOsCnLista.Vertices;
                todas += a; lista += b; if (b == a) sin++; else { conLista++; minimo = Math.Min(minimo, b); maximo = Math.Max(maximo, b); }
                for (int z = 0; z < x.Length; z += 4) { int m = Math.Max(Math.Abs(x[z] - y[z]), Math.Max(Math.Abs(x[z + 1] - y[z + 1]), Math.Abs(x[z + 2] - y[z + 2]))); if (m > 0) { malos++; peor = Math.Max(peor, m); } }
                tot += W * H;
            }
            Console.WriteLine("  las estrellas, " + clima + " " + hora + " h, " + cuadros + " cuadros (" + cuadros + " s de cielo, un patron cada 60): puntos distintos " + malos + " de " + tot + " (el mayor " + peor + "); vertices por cuadro " + todas / cuadros + " -> " + lista / cuadros + " (con lista de " + minimo + " a " + maximo + "; " + sin + " cuadros con alguna entera, estrellas " + c.Estrellas.ToString("0.00") + "); error de GL " + GlMas.GetError());
            return malos == 0 ? 0 : 1;
        }
        // EL CAMBIO DE PATRON, CUADRO A CUADRO (60 por segundo): cuanta luz de estrellas hay (con ellas menos sin ellas) antes, mientras se funden y despues, y lo mas que
        // cambia un punto de un cuadro al siguiente. Un fundido: ni baja a oscuras ni brinca mas de lo que ya titilan
        private static int Fundido(RocolaOsCnMotor.Dado dado, string clima, int hora)
        {
            RocolaOsCnMotor.Cuadro(dado, -1, true); while (RocolaOsCnMotor.Adelanta(2)) { }
            RocolaOsCieloFoto f = FotoDe(hora, 0, clima); RocolaOsCnCuadro c = RocolaOsCn.Cuadro; double ms = 100000;
            var e = new RocolaOsCieloEscena { Ancho = W, Alto = H, Horizonte = 417, Modo = 1, Calma = 1, Dt = .25, Ms = ms };
            for (int k = 0; k < 6000 && !c.Listo; k++) { RocolaOsCn.CalculaCon(null, e, f); Thread.Sleep(1); }
            for (int k = 0; k < 900 && !RocolaOsCnMotor.Lista; k++) { RocolaOsCn.CalculaCon(null, e, f); RocolaOsCnMotor.Cuadro(dado, 0, true); }
            byte[] x = new byte[W * H * 4], y = new byte[W * H * 4], sin = new byte[W * H * 4]; double[] luz = new double[2], menos = { 1e18, 1e18 }, mas = new double[2]; int[] n = new int[2], brinco = new int[2]; double[] mueve = new double[2];
            float es = c.Estrellas; c.Estrellas = 0; dado.Dt = 1f / 60; RocolaOsCnMotor.EstiraPrueba(dado, 0, 0); Lee(sin); c.Estrellas = es;
            RocolaOsCnPatron.Olvida(); bool hay = false; var largo = dado; largo.Dt = 1f; for (int k = 0; k < 57; k++) RocolaOsCnMotor.EstiraPrueba(largo, 0, 0);
            for (int k = 0; k < 420; k++)   // siete segundos: tres antes, dos y medio de fundido y lo que sigue
            {
                c.T += 1.0 / 60; RocolaOsCnMotor.EstiraPrueba(dado, 0, 0); Lee(y); int cual = RocolaOsCnPatron.Va < 1f ? 1 : 0; double s = 0, m = 0; int p = 0;
                for (int z = 0; z < y.Length; z += 4) { for (int q = 0; q < 3; q++) { s += y[z + q] - sin[z + q]; int d = Math.Abs(y[z + q] - x[z + q]); m += d; if (d > p) p = d; } }
                luz[cual] += s; n[cual]++; menos[cual] = Math.Min(menos[cual], s); mas[cual] = Math.Max(mas[cual], s); if (hay) { brinco[cual] = Math.Max(brinco[cual], p); mueve[cual] = Math.Max(mueve[cual], m / s); }
                byte[] t = x; x = y; y = t; hay = true;
            }
            double q0 = luz[0] / n[0], q1 = luz[1] / Math.Max(1, n[1]);
            Console.WriteLine("  el cambio de patron: " + n[1] + " cuadros de fundido de " + (n[0] + n[1]) + "; la luz de las estrellas, " + (q1 / q0).ToString("0.00") + " de la de siempre (de " + (menos[1] / q0).ToString("0.00") + " a " + (mas[1] / q0).ToString("0.00") + "; sin cambio, de " + (menos[0] / q0).ToString("0.00") + " a " + (mas[0] / q0).ToString("0.00") + "); de un cuadro al siguiente se mueve como mucho el " + (mueve[1] * 100).ToString("0.0") + " % de la luz (titilando, " + (mueve[0] * 100).ToString("0.0") + ") y un punto " + brinco[1] + " niveles (" + brinco[0] + ")");
            bool bien = n[1] > 140 && n[1] < 160 && menos[1] > .8 * menos[0] && mas[1] < 1.2 * mas[0] && mueve[1] < .035 && brinco[1] <= brinco[0] + 12; Console.WriteLine(bien ? "  BIEN" : "  MAL"); return bien ? 0 : 1;
        }
        private static void Lee(byte[] d) { GL.BindFramebuffer(GL.FRAMEBUFFER, fondo); fixed (byte* b = d) GL.ReadPixels(0, 0, W, H, GL.RGBA, GL.UNSIGNED_BYTE, b); }

        private static int Prueba(string[] a)
        {
            string que = a.Length > 0 ? a[0] : "nube", clima = a.Length > 1 ? a[1] : "despejado"; int hora = a.Length > 2 ? int.Parse(a[2]) : 22, modo = a.Length > 3 ? int.Parse(a[3]) : 1, cuadros = a.Length > 4 ? int.Parse(a[4]) : 320;
            if (que == "cuentas") return Cuentas();
            if (que == "patron") return Patron();
            using FueraDePantalla p = new FueraDePantalla(W, H);
            int id = 0; GL.GetIntegerv(0x8CA6, &id); fondo = (uint)id;
            RocolaOsCnDatos.Pide(); while (RocolaOsCnDatos.Listos == null && !RocolaOsCnDatos.Fallo) Thread.Sleep(20);
            Tarjeta.Vtx[] q = new Tarjeta.Vtx[6]; float x1 = W - .5f, y1 = H - .5f;
            q[0].X = -.5f; q[0].Y = -.5f; q[1].X = x1; q[1].Y = -.5f; q[2].X = x1; q[2].Y = y1; q[3].X = -.5f; q[3].Y = -.5f; q[4].X = x1; q[4].Y = y1; q[5].X = -.5f; q[5].Y = y1;
            var dado = new RocolaOsCnMotor.Dado { Fondo = fondo, W = W, H = H, Trozos = q, Vertices = 6, LunaU = 1, LunaV = 1, LunaEscala = 1, Modo = modo, Relevo = 2, Dt = .25f, Base = -1 };
            RocolaOsCnMotor.LentoMs = 1e9;
            if (que == "lista") return Lista(dado, clima, hora, cuadros);
            if (que == "fundido") return Fundido(dado, clima, hora);
            return Nubes(dado, clima, hora, modo, cuadros);
        }
        // LAS NUBES: el cielo entero dos veces desde cero, con los numeros quietos (la misma hora, el mismo viento): sin cortar y cortada
        private static int Nubes(RocolaOsCnMotor.Dado dado, string clima, int hora, int modo, int cuadros)
        {
            RocolaOsCieloFoto f = FotoDe(hora, 0, clima); RocolaOsCnCuadro c = RocolaOsCn.Cuadro; double ms = 100000;
            var e = new RocolaOsCieloEscena { Ancho = W, Alto = H, Horizonte = modo == 4 ? 440 : 417, Modo = modo, Calma = 1, Dt = .25, Ms = ms };
            for (int k = 0; k < 6000 && !c.Listo; k++) { RocolaOsCn.CalculaCon(null, e, f); Thread.Sleep(1); }
            for (int k = 0; k < 400; k++) { e.Ms = ms += 250; RocolaOsCn.CalculaCon(null, e, f); Thread.Sleep(1); }
            c.Salto = false; dado.Dt = .1f; RocolaOsCnPatron.Encendido = false;   // (el patron de estrellas cambia de una pasada a la otra: aqui solo cuentan las nubes)
            const int Cada = 9; byte[][] v = new byte[cuadros / Cada][]; byte[] d = new byte[W * H * 4]; long malos = 0, tot = 0, movidos = 0; int peor = 0;
            for (int con = 0; con < 2; con++)
            {
                RocolaOsCnMotor.NubeCorta = con == 1; RocolaOsCnMotor.Cuadro(dado, -1, true);
                while (RocolaOsCnMotor.Adelanta(2)) { }
                for (int k = 0; k < cuadros; k++)
                {
                    RocolaOsCnMotor.Cuadro(dado, 2, true);
                    int i = k / Cada; if (k % Cada != Cada - 1 || i >= v.Length) continue;
                    if (con == 0) { Lee(v[i] = new byte[W * H * 4]); if (i > 0) for (int z = 0; z < d.Length; z += 4) if (v[i][z] != v[i - 1][z]) movidos++; continue; }
                    Lee(d); tot += W * H;
                    for (int z = 0; z < d.Length; z += 4) { int m = Math.Max(Math.Abs(d[z] - v[i][z]), Math.Max(Math.Abs(d[z + 1] - v[i][z + 1]), Math.Abs(d[z + 2] - v[i][z + 2]))); if (m > 0) { malos++; peor = Math.Max(peor, m); } }
                }
            }
            Console.WriteLine("  las nubes, " + clima + " " + hora + " h, modo " + modo + ": nube " + c.Nube[0].ToString("0.000") + ", tope " + RocolaOsCnMotor.TopeNube(c.Nube[0], c.Nube[1]).ToString("0.00") + "; puntos distintos " + malos + " de " + tot + " (el mayor " + peor + "; de una foto a la otra cambian " + movidos + "); vueltas " + RocolaOsCnMotor.Vueltas + ", error de GL " + GlMas.GetError());
            return malos == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------ EL PATRON: cuantas quedan a la vista, separadas, y que pasa cuando el cielo salta
        private static readonly float[] aqui = new float[2];
        private static bool Donde(float[] s, int i, float[] g, float[] cam) { return RocolaOsCnPatron.Donde(s, i, g, cam, out aqui[0], out aqui[1]); }
        private static bool Grande(float[] s, int i) { return s[i * 4 + 2] < RocolaOsCnPatron.CorteG; }
        private static void Cuantas(float[] s, int n, float[] g, float[] cam, out int gr, out int me) { gr = me = 0; for (int i = 0; i < n; i++) if (Donde(s, i, g, cam)) { if (Grande(s, i)) gr++; else me++; } }
        private static DateTime utcCielo;
        private static readonly double[] suelos = { .905, .68, .80, .84 };   // el horizonte: la pared, el reposo con su franja, y otros dos
        private static void Cielo(ref RocolaOsCieloEscena e, DateTime utc, int suelo, bool grande)
        {
            RocolaOsCieloFoto f = FotoDe(22, 0, "despejado"); f.Utc = utcCielo = utc; e.Ancho = grande ? 1280 : 1024; e.Alto = grande ? 1024 : 768; e.Horizonte = (float)(e.Alto * suelos[suelo]); e.Modo = 1; e.Calma = 1; e.Dt = .25;
            for (int k = 0; k < 9; k++) { e.Ms += 250; RocolaOsCn.CalculaCon(null, e, f); }
        }
        private static int Patron()
        {
            malas = 0; Random az = new Random(67); RocolaOsCnCuadro c = RocolaOsCn.Cuadro; RocolaOsCieloEscena e = new RocolaOsCieloEscena { Ms = 100000 }; DateTime ini = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            RocolaOsCnDatos.Pide(); while (RocolaOsCnDatos.Listos == null && !RocolaOsCnDatos.Fallo) Thread.Sleep(20);
            if (RocolaOsCnDatos.Listos == null) { Di(false, "los datos no abren"); return 1; }
            for (int k = 0; k < 6000 && !c.Listo; k++) { Cielo(ref e, ini, 0, true); Thread.Sleep(1); }
            float[] est = RocolaOsCnDatos.Listos.Grandes, r = new float[9], g = new float[9], g2 = new float[9];
            // (1) 2 000 patrones: cuantas y que tan separadas, en cualquier noche del ano, en las dos pantallas y con los cuatro horizontes
            int pocasG = 0, pocasM = 0, fuera = 0, luna = 0, conLuna = 0; double cercaG = 9, cercaT = 9, sumaM = 0; int menosM = 99; int[] queda = new int[8], peor = { 99, 99, 99, 99, 99, 99, 99, 99 }; double[] t = { 1, 3, 10 };
            for (int i = 0; i < 2000; i++)
            {
                DateTime u = ini.AddDays(az.Next(365)).AddHours(1 + az.NextDouble() * 11); int su = i % 4; bool gr = i / 4 % 2 == 0;
                Cielo(ref e, u, su, gr); RocolaOsCnPatron.Giro(r, 1 + az.Next(100000)); RocolaOsCnPatron.Por(c.In, r, g);
                int n, nG = 0, nM = 0; float[] s = RocolaOsCnPatron.Prueba(est, g, c.Cam, out n); double asp = e.Ancho / (double)e.Alto; float[] px = new float[n], py = new float[n];
                for (int j = 0; j < n; j++)
                {
                    if (!Donde(s, j, g, c.Cam) || aqui[1] < (Grande(s, j) ? .5f : .38f) - .001f) fuera++;
                    px[j] = aqui[0]; py[j] = aqui[1]; if (Grande(s, j)) nG++; else nM++;
                    for (int q = 0; q < j; q++) { double d = Math.Sqrt((px[j] - px[q]) * (px[j] - px[q]) * asp * asp + (py[j] - py[q]) * (py[j] - py[q])); cercaT = Math.Min(cercaT, d); if (Grande(s, j)) cercaG = Math.Min(cercaG, d); }
                    if (c.LunaTapa > 0 && Grande(s, j)) { conLuna++; double lx = (px[j] - c.LunaXy[0]) * asp, ly = py[j] - c.LunaXy[1]; if (lx * lx + ly * ly < c.LunaTapa * c.LunaTapa * 2.1) luna++; }
                }
                if (nG != RocolaOsCnPatron.Grandes) pocasG++; if (nM < RocolaOsCnPatron.Medianas) pocasM++; menosM = Math.Min(menosM, nM); sumaM += nM;
                // lo que queda a la vista al minuto, a los tres y a los diez, y al pasar de una pantalla a otra
                for (int q = 0; q < 5; q++)
                {
                    if (q < 3) Cielo(ref e, u.AddMinutes(t[q]), su, gr); else Cielo(ref e, u, q == 3 ? 0 : 1, gr);
                    if (q >= 3 && su != (q == 3 ? 1 : 0)) continue;
                    int a, b; RocolaOsCnPatron.Por(c.In, r, g2); Cuantas(s, n, g2, c.Cam, out a, out b); queda[q] += a; peor[q] = Math.Min(peor[q], a);
                }
            }
            Console.WriteLine("  2000 patrones: con menos de 7 grandes " + pocasG + "; con menos de 24 medianas " + pocasM + " (la que menos, " + menosM + "; de media " + (sumaM / 2000).ToString("0.0") + "); fuera de su sitio " + fuera + "; las grandes mas juntas a " + cercaG.ToString("0.000") + " del alto de la pantalla y las demas a " + cercaT.ToString("0.000"));
            Console.WriteLine("  grandes que siguen a la vista: al minuto " + (queda[0] / 2000.0).ToString("0.00") + " (la peor " + peor[0] + "), a los 3 " + (queda[1] / 2000.0).ToString("0.00") + " (" + peor[1] + "), a los 10 " + (queda[2] / 2000.0).ToString("0.00") + " (" + peor[2] + "); del reposo a la pared " + (queda[3] / 500.0).ToString("0.00") + " (" + peor[3] + "), de la pared al reposo " + (queda[4] / 500.0).ToString("0.00") + " (" + peor[4] + "); con luna, tapadas " + luna + " de " + conLuna);
            Di(pocasG == 0 && fuera == 0 && menosM >= 18 && cercaG > .15 && cercaT > .05, "siempre 7 grandes y unas 24 medianas, separadas y en su sitio");
            // (1c) mas limpio con musica: sube con la cancion y, al acabarse la ultima, baja en segundo y medio y no de golpe; entera sin musica
            float musAntes = RocolaOsCnPatron.Musica, musSalta = 0, musVa; int musTarda = 0; RocolaOsCnPatron.Musica = 0;
            for (int k = 0; k <= 60; k++) RocolaOsCnPatron.Suena(k / 60.0, 1.0 / 60);
            bool musSube = RocolaOsCnPatron.Musica == 1f;
            for (musVa = 1f; RocolaOsCnPatron.Musica > 0f && musTarda < 600; musTarda++) { RocolaOsCnPatron.Suena(0, 1.0 / 60); musSalta = Math.Max(musSalta, musVa - RocolaOsCnPatron.Musica); musVa = RocolaOsCnPatron.Musica; }
            RocolaOsCnPatron.Musica = musAntes;
            Di(musSube && musSalta < .012f && musTarda >= 89 && musTarda <= 92, "mas limpio con musica: al acabarse la ultima cancion el cielo vuelve en " + musTarda + " cuadros, lo mas " + (musSalta * 100).ToString("0.0") + " % en uno");
            // (1b) de la pared al reposo y de vuelta, con el patron andando: a los tres segundos, otra vez las siete (con el mismo giro) y sin adelantar el minuto
            int peorAntes = 99, peorLuego = 99, peorM = 99, giros = 0;
            for (int i = 0; i < 300; i++)
            {
                RocolaOsCnPatron.Olvida(); RocolaOsCnPatron.Relevo = i % 3; Cielo(ref e, ini.AddDays(az.Next(365)).AddHours(1 + az.NextDouble() * 11), 0, i % 2 == 0);
                for (int k = 0; k < 100; k++) RocolaOsCnPatron.Paso(est, c.In, c.Cam, .1);
                float r0 = RocolaOsCnPatron.Ahora.R[0]; int a, b;
                for (int v = 0; v < 2; v++)
                {
                    Cielo(ref e, utcCielo, v == 0 ? 1 : 0, i % 2 == 0); RocolaOsCnPatron.Uno u = RocolaOsCnPatron.Ahora; RocolaOsCnPatron.Paso(est, c.In, c.Cam, .1);
                    Cuantas(u.Sale, u.N, RocolaOsCnPatron.Ahora == u ? u.In : RocolaOsCnPatron.Antes.In, c.Cam, out a, out b); if (v == 0) peorAntes = Math.Min(peorAntes, a);
                    for (int k = 0; k < 30; k++) RocolaOsCnPatron.Paso(est, c.In, c.Cam, .1);
                    u = RocolaOsCnPatron.Ahora; Cuantas(u.Sale, u.N, u.In, c.Cam, out a, out b); peorLuego = Math.Min(peorLuego, a); peorM = Math.Min(peorM, b); if (u.R[0] != r0 || RocolaOsCnPatron.Va < 1f) giros++;
                }
            }
            Di(peorLuego >= 6 && peorM >= 19 && giros == 0, "de la pared al reposo y de vuelta, 300 veces: recien subida la camara quedan como poco " + peorAntes + " grandes; tres segundos despues, " + peorLuego + " y " + peorM + " medianas; con otro patron, " + giros);
            // (2) el cielo que salta: estrellas escogidas hace horas (el dia entero sin dibujarlas, el reloj que se corrige)
            foreach (int rel in new[] { 2, 1, 0 })
            {
                RocolaOsCnPatron.Olvida(); RocolaOsCnPatron.Relevo = rel; int cambios = 0, menos = 99, malos = 0; double dt = .1;
                DateTime u = ini.AddDays(40).AddHours(3); Cielo(ref e, u, 0, true); RocolaOsCnPatron.Uno va = null;
                for (int k = 0; k < 13000; k++)   // 21 minutos de cielo quieto en su hora
                {
                    if (k % 100 == 0) Cielo(ref e, u.AddSeconds(k * dt), 0, true);
                    RocolaOsCnPatron.Paso(est, c.In, c.Cam, dt); if (!ReferenceEquals(va, RocolaOsCnPatron.Ahora)) { va = RocolaOsCnPatron.Ahora; cambios++; }
                }
                foreach (double h in new[] { 13.0, 5, .7, -4, 48.5, 2400 })
                {
                    u = u.AddHours(h); Cielo(ref e, u, 0, true); RocolaOsCnPatron.Paso(est, c.In, c.Cam, dt); int a, b; Cuantas(RocolaOsCnPatron.Ahora.Sale, RocolaOsCnPatron.Ahora.N, RocolaOsCnPatron.Ahora.In, c.Cam, out a, out b);
                    menos = Math.Min(menos, a); if (a < 6) malos++;
                    for (int k = 0; k < 40; k++) RocolaOsCnPatron.Paso(est, c.In, c.Cam, dt);   // (cuatro segundos despues)
                }
                int esperados = rel == 2 ? 22 : rel == 1 ? 8 : 3;
                Di(cambios == esperados && malos == 0, "la perilla en " + rel + ": en 21,7 minutos escoge " + cambios + " veces (debe ser " + esperados + "); tras un salto de horas quedan como poco " + menos + " grandes a la vista (saltos con menos de 6: " + malos + " de 6)");
            }
            Console.WriteLine(malas == 0 ? "TODO BIEN" : "FALLAN " + malas); return malas == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------ LAS CUENTAS, contra la de antes
        private static int malas;
        private static void Di(bool bien, string que) { if (!bien) malas++; Console.WriteLine((bien ? "  BIEN  " : "  MAL   ") + que); }
        private static bool Igual(ReadOnlySpan<float> a, ReadOnlySpan<float> b) { return MemoryMarshal.Cast<float, int>(a).SequenceEqual(MemoryMarshal.Cast<float, int>(b)); }
        private static int Cuentas()
        {
            malas = 0; Random az = new Random(67); Func<double, double, double> R = (a, b) => a + (b - a) * az.NextDouble();
            RocolaOsCnDatos.Pide(); while (RocolaOsCnDatos.Listos == null && !RocolaOsCnDatos.Fallo) Thread.Sleep(20);
            if (RocolaOsCnDatos.Listos == null) { Di(false, "los datos no abren"); return 1; }
            // (1) las que caen en la pantalla
            float[] e = RocolaOsCnDatos.Listos.Grandes, g = new float[9], cam = new float[4], sx = new float[e.Length / 4], sy = new float[sx.Length]; int[] cual = new int[sx.Length]; int mal = 0, mas = 0, rep = 0;
            for (int i = 0; i < 3000; i++)
            {
                RocolaOsCnPatron.Giro(g, i + 1); double tx = Math.Tan(42 * Math.PI / 180), ty = tx / (i % 2 == 0 ? 1.25 : 4.0 / 3), pit = Math.Atan((R(.45, 1) - .5) * 2 * ty);
                cam[0] = (float)(2 * tx); cam[1] = (float)(2 * ty); cam[2] = (float)Math.Sin(pit); cam[3] = (float)Math.Cos(pit);
                int n = RocolaOsCnRumbos.De(e).AlaVista(g, cam, .03f, .97f, .38f, .97f, cual, sx, sy), k = 0; bool bien = true;
                for (int j = 0; j < sx.Length; j++)
                {
                    float ra = e[j * 4], de = e[j * 4 + 1], dx = MathF.Cos(de) * MathF.Cos(ra), dy = MathF.Cos(de) * MathF.Sin(ra), dz = MathF.Sin(de), vy = g[1] * dx + g[4] * dy + g[7] * dz;
                    if (vy < .08f) continue;
                    float vx = g[0] * dx + g[3] * dy + g[6] * dz, vz = g[2] * dx + g[5] * dy + g[8] * dz, cz = vz * cam[3] + vy * cam[2]; if (cz < .05f) continue;
                    float qx = vx / cz / cam[0] + .5f, qy = (vy * cam[3] - vz * cam[2]) / cz / cam[1] + .5f; if (qx < .03f || qx > .97f || qy < .38f || qy > .97f) continue;
                    if (k >= n || cual[k] != j || sx[k] != qx || sy[k] != qy) bien = false; k++;
                }
                if (!bien || k != n) mal++; mas = Math.Max(mas, n);
                int n1, n2; float[] p1 = (float[])RocolaOsCnPatron.Prueba(e, g, cam, out n1).Clone(), p2 = RocolaOsCnPatron.Prueba(e, g, cam, out n2); if (n1 != n2 || n1 > RocolaOsCnPatron.Tope || !Igual(p1, p2)) rep++;
            }
            Di(mal == 0 && rep == 0, "las estrellas que caen en la pantalla en 3000 patrones: distintos " + mal + " (lo mas, " + mas + "); escogidas que no se repiten " + rep);
            { int n = 0; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); for (int i = 0; i < 2000; i++) { g[0] = -g[0]; RocolaOsCnPatron.Prueba(e, g, cam, out n); } Console.WriteLine("        escoger un patron entero cuesta " + (System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds / 2).ToString("0.0") + " us (una vez por minuto, en un cuadro)"); }
            // (2) el contorno de los vidrios
            int N = RocolaOsVidrio.MaxPuntos; float[] x0 = new float[N], y0 = new float[N], x1 = new float[N], y1 = new float[N]; mal = 0;
            for (int i = 0; i < 200000; i++)
            {
                float x = (float)R(-50, 1300), y = (float)R(-50, 1050), w = (float)R(1, 900), h = (float)R(1, 300), r = i % 7 == 0 ? (float)R(0, 2) : i % 5 == 0 ? 400f : (float)R(0, 60); if (i % 3 == 0) { x = (int)x; y = (int)y; w = (int)w; h = (int)h; r = (int)r; }
                int n1 = RocolaOsVidrio.Contorno(x, y, w, h, r, x1, y1), n0 = 0; float rr = Math.Min(r, Math.Min(w, h) * 0.5f);
                for (int q = 0; q < 4; q++)
                {
                    float cx = q == 0 || q == 3 ? x + rr : x + w - rr, cy = q == 0 || q == 1 ? y + rr : y + h - rr;
                    if (rr < 1.2f) { x0[n0] = q == 0 || q == 3 ? x : x + w; y0[n0++] = q == 0 || q == 1 ? y : y + h; continue; }
                    for (int k = 0; k <= RocolaOsVidrio.SegEsquina; k++) { double a = Math.PI * (1.0 + q * 0.5) + (Math.PI * 0.5) * k / RocolaOsVidrio.SegEsquina; x0[n0] = cx + (float)Math.Cos(a) * rr; y0[n0++] = cy + (float)Math.Sin(a) * rr; }
                }
                if (n0 != n1 || !Igual(x0.AsSpan(0, n0), x1.AsSpan(0, n1)) || !Igual(y0.AsSpan(0, n0), y1.AsSpan(0, n1))) mal++;
            }
            Di(mal == 0, "el contorno de 200000 vidrios: distintos " + mal);
            // (3) la malla de los adornos y los triangulos que se quitan
            mal = 0;
            for (int i = 0; i < 3000; i++)
            {
                int nV = az.Next(1, 400) * 4, nI = nV / 4 * 6; RocolaOsF6Vtx[] a = new RocolaOsF6Vtx[nV], b; ushort[] ia = new ushort[nI], ib;
                for (int q = 0; q < nV; q += 4) { double cx = R(-200, 1500), cy = R(-200, 1200), w = R(1, 200), h = R(1, 200); for (int j = 0; j < 4; j++) { a[q + j].X = (float)(cx + (j & 1) * w); a[q + j].Y = (float)(cy + (j >> 1) * h); a[q + j].U = (float)R(0, 1); a[q + j].V = (float)R(0, 1); a[q + j].C = (uint)az.NextInt64(0, 1L << 32); } }
                for (int q = 0, k = 0; q < nV; q += 4) { ia[k++] = (ushort)q; ia[k++] = (ushort)(q + 1); ia[k++] = (ushort)(q + 2); ia[k++] = (ushort)(q + 2); ia[k++] = (ushort)(q + 1); ia[k++] = (ushort)(q + 3); }
                b = (RocolaOsF6Vtx[])a.Clone(); ib = (ushort[])ia.Clone(); float kk = i % 2 == 0 ? 1f : .8f; uint m = i % 3 == 0 ? 256u : (uint)az.Next(0, 256);
                for (int q = 0; q < nV; q++) { ref RocolaOsF6Vtx p = ref a[q]; p.X = p.X * kk - .5f; p.Y = p.Y * kk - .5f; uint c = p.C, rb = c & 0x00FF00FFu, ga = (c >> 8) & 0x00FF00FFu; if (m < 256) { rb = (rb * m >> 8) & 0x00FF00FFu; ga = (ga * m >> 8) & 0x00FF00FFu; } p.C = rb >> 16 | rb << 16 | ga << 8; }
                RocolaOsF6Malla.Malla(b, nV, kk, m); float g0x = 1, g0y = 1, g1x = 0, g1y = 0; if (i % 4 == 0) { g0x = 300; g0y = 200; g1x = 900; g1y = 800; }
                int na = 0;
                for (int q = 0; q + 2 < nI; q += 3)
                {
                    RocolaOsF6Vtx p = a[ia[q]], u = a[ia[q + 1]], r = a[ia[q + 2]]; float X0 = Math.Min(p.X, Math.Min(u.X, r.X)), X1 = Math.Max(p.X, Math.Max(u.X, r.X)), Y0 = Math.Min(p.Y, Math.Min(u.Y, r.Y)), Y1 = Math.Max(p.Y, Math.Max(u.Y, r.Y));
                    if (X1 < 0 || Y1 < 0 || X0 > 1280 || Y0 > 1024 || X0 >= g0x && X1 <= g1x && Y0 >= g0y && Y1 <= g1y) continue; ia[na] = ia[q]; ia[na + 1] = ia[q + 1]; ia[na + 2] = ia[q + 2]; na += 3;
                }
                int nb = RocolaOsF6Malla.Poda(b, ib, nI, 1280, 1024, g0x, g0y, g1x, g1y);
                if (na != nb || !ia.AsSpan(0, na).SequenceEqual(ib.AsSpan(0, nb)) || !MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.AsSpan()))) mal++;
            }
            Di(mal == 0, "la malla de los adornos (lugar, color y lo que se quita), 3000 al azar: distintos " + mal);
            // lo que cuesta (us): antes y ahora
            {
                double Cuesta(int veces, Action q) { double mejor = 1e9; for (int r = 0; r < 7; r++) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); for (int i = 0; i < veces; i++) q(); mejor = Math.Min(mejor, System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds * 1000 / veces); } return mejor; }
                double c0 = Cuesta(20000, () => { int n0 = 0; for (int q = 0; q < 4; q++) for (int k = 0; k <= RocolaOsVidrio.SegEsquina; k++) { double a = Math.PI * (1.0 + q * 0.5) + (Math.PI * 0.5) * k / RocolaOsVidrio.SegEsquina; x0[n0] = 100 + (float)Math.Cos(a) * 16; y0[n0++] = 100 + (float)Math.Sin(a) * 16; } });
                double c1 = Cuesta(20000, () => RocolaOsVidrio.Contorno(100, 100, 300, 200, 16, x1, y1));
                double suma = 0;
                RocolaOsF6Vtx[] vs = new RocolaOsF6Vtx[4000]; ushort[] ix = new ushort[6000]; for (int i = 0; i < vs.Length; i++) { vs[i].X = (float)R(0, 1280); vs[i].Y = (float)R(0, 1024); } for (int i = 0; i < ix.Length; i++) ix[i] = (ushort)(i * 2 / 3);
                double m0 = Cuesta(300, () => { for (int q = 0; q < vs.Length; q++) { ref RocolaOsF6Vtx p = ref vs[q]; p.X = p.X * 1f - .5f; p.Y = p.Y * 1f - .5f; uint c = p.C, rb = c & 0x00FF00FFu, ga = (c >> 8) & 0x00FF00FFu; rb = (rb * 200 >> 8) & 0x00FF00FFu; ga = (ga * 200 >> 8) & 0x00FF00FFu; p.C = rb >> 16 | rb << 16 | ga << 8; } });
                double m1 = Cuesta(300, () => RocolaOsF6Malla.Malla(vs, vs.Length, 1f, 200));
                double o0 = Cuesta(300, () => { int n = 0; for (int i = 0; i + 2 < ix.Length; i += 3) { ref RocolaOsF6Vtx p = ref vs[ix[i]]; ref RocolaOsF6Vtx q = ref vs[ix[i + 1]]; ref RocolaOsF6Vtx r = ref vs[ix[i + 2]]; float X0 = Math.Min(p.X, Math.Min(q.X, r.X)), X1 = Math.Max(p.X, Math.Max(q.X, r.X)), Y0 = Math.Min(p.Y, Math.Min(q.Y, r.Y)), Y1 = Math.Max(p.Y, Math.Max(q.Y, r.Y)); if (X1 < -9e9f || Y1 < -9e9f || X0 > 1280 || Y0 > 1024) continue; n += 3; } suma += n; });
                double o1 = Cuesta(300, () => suma += RocolaOsF6Malla.Poda(vs, ix, ix.Length, 1280, 1024, 1, 1, 0, 0));
                double a0, a1, b0, b1; GpuPanel.RocolaOsMideSenos(Cuesta, out a0, out a1, out b0, out b1);
                Console.WriteLine("  MIDE (us por cuadro, antes -> ahora) los senos de las columnas de la aurora " + a0.ToString("0.0") + " -> " + a1.ToString("0.0") + "; los de sus lineas " + b0.ToString("0.0") + " -> " + b1.ToString("0.0"));
                Console.WriteLine("  MIDE (us, antes -> ahora) un contorno de vidrio " + c0.ToString("0.00") + " -> " + c1.ToString("0.00") + "; la malla de 4000 puntos " + m0.ToString("0.0") + " -> " + m1.ToString("0.0") + "; quitar los que no se ven " + o0.ToString("0.0") + " -> " + o1.ToString("0.0") + (suma == 1.5 ? "." : ""));
            }
            Console.WriteLine(malas == 0 ? "TODO BIEN" : "FALLAN " + malas); return malas == 0 ? 0 : 1;
        }
    }

    internal sealed unsafe partial class GpuPanel
    {
        // los senos de la aurora, 216 trozos: como en la 66 (cada uno con su cuenta) y con tabla
        internal static void RocolaOsMideSenos(Func<int, Action, double> cuesta, out double a0, out double a1, out double b0, out double b1)
        {
            int m = 220, segs = 217, paso = 6; double[] x = new double[m], s = new double[8 * m], c = new double[8 * m]; float[] xf = new float[m], f = new float[m], k2 = new float[8], fase = new float[8]; double[] por = { 1.7, 2.9, 17.9, 9.3, 3.7, 1.3, 2.3 };
            for (int j = 0; j < m; j++) { x[j] = j / 60.0; xf[j] = -8f + j * paso; } for (int b = 0; b < 8; b++) { k2[b] = .004f + b * .003f; fase[b] = b * 1.1f; }
            fixed (double* px = x, ps = s, pc = c) fixed (float* pxf = xf, pf = f)
            {
                double* qx = px, qs = ps, qc = pc; float* qxf = pxf, qf = pf; double t = 0; var tabla = new RocolaOsTablaSenos(por);
                a0 = cuesta(2000, () => { t += .016; for (int i = 0; i < 7; i++) RocolaOsCuentas.SenosF(qx, por[i], t * .11, qf, m); });
                a1 = cuesta(2000, () => { t += .016; tabla.De(qx, m); for (int i = 0; i < 7; i++) tabla.F(qx, i, t * .11, qf); });
                b0 = cuesta(2000, () =>
                {
                    for (int b = 0; b < 8; b++)
                    {
                        fase[b] += .01f; Vector128<float> vk = Vector128.Create(k2[b]), vf = Vector128.Create(fase[b]); double* sb = qs + b * m, cb = qc + b * m;
                        for (int j = 0; j < m; j += 4)
                        {
                            Vector128<float> a = vk * Vector128.Load(qxf + j) + vf; Vector128<double> ss, cc;
                            RocolaOsCuentas.Seno2(Vector128.WidenLower(a), out ss, out cc); ss.Store(sb + j); cc.Store(cb + j); RocolaOsCuentas.Seno2(Vector128.WidenUpper(a), out ss, out cc); ss.Store(sb + j + 2); cc.Store(cb + j + 2);
                        }
                    }
                });
                b1 = cuesta(2000, () => { for (int b = 0; b < 8; b++) fase[b] += .01f; VibraSenos(qxf, m, segs, paso, k2, fase, qs, qc); });
            }
        }
    }
}
#endif
