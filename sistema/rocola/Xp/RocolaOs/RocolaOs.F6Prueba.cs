// --prueba-fechas60: LAS FECHAS NUEVAS, SIN LA ROCOLA. Con las 22: el calendario las conoce, la hoja abre y mide lo que dicen los datos, los datos existen; y con
// las ya hechas: las seis pantallas con los cuatro sucesos a 60 cuadros, a 1280x1024 y a 1024x768, sin un numero roto, sin pasarse del arreglo y con CERO memoria
// por cuadro. Dos fechas el mismo dia; y en la tarjeta de verdad (fuera de la pantalla): abrir, cambiar sin que falte nunca una puesta, apagar, prender, la tarjeta
// que se reinicia y una hoja rota (vuelven los adornos de la 59).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe class RocolaOsF6Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-fechas60", Corre); }
        private static int bien, mal;
        private static void Ve(bool si, string que) { if (si) bien++; else mal++; if (!si) Console.WriteLine("  MAL   " + que); }
        private static void Va(string que) { Console.WriteLine("  " + que); }

        private static int Corre(string[] a)
        {
            bien = mal = 0;
            Dias(); Hojas(); Motor(a.Length > 0 ? a[0] : null); Azar(a.Length > 0 ? a[0] : null); Tarjeta();
            Console.WriteLine("--prueba-fechas60: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ---------- QUE FECHA TOCA
        private static RocolaOsFiesta F(string c) { return new RocolaOsFiesta(c, c, new uint[] { 0xFFFFFFFF }, "", "", ""); }
        private static void Dia(string espera, int mes, int dia, bool propias, params string[] c)
        {
            RocolaOsFiesta[] f = new RocolaOsFiesta[c.Length]; for (int i = 0; i < c.Length; i++) f[i] = F(c[i]);
            string s = RocolaOsF6Vista.Escoge(f, propias, new DateTime(2026, mes, dia, 21, 0, 0)) ?? "ninguna";
            Ve(s == espera, "el " + dia + "-" + mes + " con " + string.Join("+", c) + (propias ? "+cumpleanos" : "") + ": toca " + espera + " y salio " + s);
        }
        private static void Dias()
        {
            HashSet<string> hay = new HashSet<string>(RocolaOsF6Fechas.Claves), vistas = new HashSet<string>(); int dobles = 0;
            for (DateTime d = new DateTime(2026, 1, 1, 20, 0, 0); d.Year < 2031; d = d.AddDays(1))
            {
                RocolaOsCalendarioHoy h = RocolaOsCalendario.De(d, RocolaOsFechasArchivo.Vacio);
                foreach (RocolaOsFiesta x in h.Fiestas) { if (vistas.Add(x.Clave)) Ve(hay.Contains(x.Clave), "la fiesta «" + x.Clave + "» del calendario tiene fecha nueva"); }
                string s = RocolaOsF6Vista.Escoge(h.Fiestas, false, d);
                Ve(h.Fiestas.Length == 0 ? s == null : s != null, "el " + d.ToString("yyyy-MM-dd") + " (" + h.Nombres + ") toca una"); if (h.Fiestas.Length > 1) dobles++;
            }
            Va("cinco anos del calendario: " + vistas.Count + " fiestas distintas, " + dobles + " dias con dos");
            Dia("ninguna", 3, 3, false); Dia("cumple", 3, 3, true); Dia("cumple", 3, 3, false, "propia");
            Dia("navidad", 12, 24, true, "navidad"); Dia("navidad", 12, 25, false, "navidad", "propia"); Dia("navidad", 12, 25, true, "propia", "navidad");
            Dia("posadas", 12, 18, true, "posadas"); Dia("cumple", 12, 10, true, "navidad"); Dia("cumple", 5, 10, true, "madres"); Dia("cumple", 2, 14, false, "amor", "propia");
            Dia("candelaria", 2, 2, false, "carnaval", "candelaria"); Dia("candelaria", 2, 2, false, "candelaria", "carnaval"); Dia("amor", 2, 14, false, "carnaval", "amor"); Dia("carnaval", 2, 16, false, "carnaval");
            Dia("cumple", 2, 16, true, "carnaval"); Dia("guadalupana", 12, 12, false, "guadalupana", "navidad");
            // el adorno de arriba a la izquierda de los resultados se quita mientras sale «Resultados de ...» y vuelve poco a poco, sin parpadear al escribir
            double r0 = RocolaOsF6Ropa.Rotulo(true, 1000), r1 = RocolaOsF6Ropa.Rotulo(false, 1016), r2 = RocolaOsF6Ropa.Rotulo(false, 1425), r3 = RocolaOsF6Ropa.Rotulo(false, 1600);
            Ve(r0 == 0 && r1 == 0 && r2 > 0 && r2 < 1 && r3 == 1, "el adorno de la esquina con el renglon: " + r0 + ", recien quitado " + r1 + ", volviendo " + r2 + " y entero " + r3);
        }

        // ---------- LAS HOJAS
        private static void Hojas()
        {
            int hechas = 0; long bytes = 0; double ms = 0;
            foreach (string c in RocolaOsF6Fechas.Claves)
            {
                try
                {
                    RocolaOsF6Fecha f = RocolaOsF6Fechas.Nueva(c); Ve(f != null && f.Clave == c, c + ": existe y se llama asi"); if (f.Hecha) hechas++;
                    RocolaOsF6Hoja h = RocolaOsF6Hoja.Lee(c); long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    byte* p = RocolaOsF6Carga.Imagen(RocolaOsF6Hoja.Recurso(c), h.Ancho, h.Alto, false); ms += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                    bool premul = true; long llenos = 0; int n = h.Ancho * h.Alto; bytes += n * 4L;
                    for (int i = 0; i < n; i++) { byte* q = p + i * 4L; if (q[3] != 0) llenos++; if (q[0] > q[3] || q[1] > q[3] || q[2] > q[3]) premul = false; }
                    NativeMemory.Free(p);
                    Ve(premul && llenos > n / 10, c + ": la hoja abre (" + h.Ancho + "x" + h.Alto + "), multiplicada por su transparencia y con algo pintado");
                    bool dentro = h.Imagenes.Length > 3 && h.Ancho <= 2048 && h.Alto <= 2048;
                    foreach (RocolaOsF6Imagen q in h.Imagenes) dentro &= q.X >= 0 && q.Y >= 0 && q.X + q.W <= h.Ancho && q.Y + q.H <= h.Alto && q.N >= 2 && q.FW > 0 && q.FH > 0;
                    Ve(dentro, c + ": sus " + h.Imagenes.Length + " imagenes caben en la hoja");
                }
                catch (Exception ex) { Ve(false, c + ": " + ex.Message); }
            }
            Va("22 hojas: " + bytes / 1048576 + " MB en total si estuvieran todas (se abre una), " + (ms / 22).ToString("0") + " ms cada una; hechas " + hechas);
        }

        // ---------- EL MOTOR: seis pantallas, sucesos y nada de memoria
        private static void Motor(string solo)
        {
            double[] bandas = new double[8]; double[] onda = new double[64]; int esquinas = 0;
            foreach (string c in RocolaOsF6Fechas.Claves)
            {
                if (solo != null && solo != c) continue;
                RocolaOsF6Fecha f = RocolaOsF6Fechas.Nueva(c); if (!f.Hecha) continue;
                RocolaOsF6Hoja h = RocolaOsF6Hoja.Lee(c); RocolaOsF6.PonFecha(f, h); RocolaOsF6.Olvida();
                int maxV = 0, maxI = 0; long pedida = 0; int roto = 0; double t = 1000; long per0 = RocolaOsF6.Perdidos; string cae = null; long ticks = 0; int cuadros = 0;
                try
                {
                    for (int vuelta = 0; vuelta < 2; vuelta++)          // la primera calienta (compila y llena); la segunda se mide
                        for (int alto = 0; alto < 2; alto++)
                            for (int m = 0; m < 6; m++)
                                for (int i = 0; i < 150; i++)
                                {
                                    t += 1 / 60.0;
                                    RocolaOsF6Estado o = new RocolaOsF6Estado { modo = m, alto = alto == 0 ? 1024 : 960, k = alto == 0 ? 1 : .8, rayaPared = alto == 0 ? 921 : 860, rayaSuena = alto == 0 ? 697 : 655, reposo = m == 1 ? Math.Min(1, i / 30.0) : 0, hora = (i / 150.0) * 24, y0 = alto == 0 ? (m == 1 ? 697 : 921) : (m == 1 ? 655 : 860), ca = i < 60 ? 1 : .35, viento = i / 50.0, golpe = i % 30 < 4 ? 1 : 0, suena = i > 20,
                                        quieta = i > 40 && i < 120, lista = m == 0 && i > 130, hayElegida = m == 2, elegidaX = 300 + i, elegidaY = 400, elegidaL = 200, ambR = .4, ambG = .45, ambB = .6, noche = .8, ta = 0, ll = 0 };
                                    for (int j = 0; j < 8; j++) bandas[j] = .5 + .5 * Math.Sin(t * (1 + j));
                                    for (int j = 0; j < 64; j++) onda[j] = .5;
                                    long m0 = GC.GetAllocatedBytesForCurrentThread(), k0 = System.Diagnostics.Stopwatch.GetTimestamp();
                                    RocolaOsF6.Cuadro(t, o, bandas);
                                    if (i % 37 == 5) RocolaOsF6.Pasa(i / 37);
                                    RocolaOsF6.Tras(); RocolaOsF6.Arriba();
                                    for (int q = 0; q < RocolaOsF6.TIPOS; q++) RocolaOsF6.Viste(q, 100 + q * 60, 200, 300, 80, 12);
                                    RocolaOsF6.Cubo(119, 259, 424, 424); RocolaOsF6.Gorro(1100, 200, 60, t, .1); RocolaOsF6.Avance(300, 950, 700, .4, 0x8060FF, m == 1, onda); RocolaOsF6.Delante();
                                    if (vuelta == 1) { pedida += GC.GetAllocatedBytesForCurrentThread() - m0; ticks += System.Diagnostics.Stopwatch.GetTimestamp() - k0; cuadros++; }
                                    int nV = RocolaOsF6.nV, nI = RocolaOsF6.nI; maxV = Math.Max(maxV, nV); maxI = Math.Max(maxI, nI);
                                    if (nI % 3 != 0) roto++;
                                    if (i % 7 == 0)
                                    {
                                        for (int j = 0; j < nV; j++) { RocolaOsF6Vtx v = RocolaOsF6.V[j]; if (!float.IsFinite(v.X) || !float.IsFinite(v.Y) || v.U < -.01f || v.U > 1.01f || v.V < -.01f || v.V > 1.01f) roto++; }
                                        for (int j = 0; j < nI; j++) if (RocolaOsF6.I[j] >= nV) roto++;
                                    }
                                }
                }
                catch (Exception ex) { cae = ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace; }
                Ve(cae == null, c + ": las seis pantallas y los cuatro sucesos sin caerse" + (cae == null ? "" : " " + cae));
                Ve(roto == 0, c + ": ningun punto roto (" + roto + ")"); Ve(RocolaOsF6.Perdidos == per0, c + ": todo cupo en el arreglo"); Ve(pedida == 0, c + ": cero memoria por cuadro (pidio " + pedida + " bytes en " + cuadros + " cuadros)");
                if (cae == null)
                {   // el panel de los resultados: con «Resultados de ...» puesto, ningun triangulo de la fecha toca donde empiezan sus letras
                    RocolaOsF6.Olvida(); RocolaOsF6Estado o = new RocolaOsF6Estado { modo = RocolaOsF6.buscador, alto = 1024, k = 1, rayaPared = 921, rayaSuena = 697, hora = 21, y0 = 921, ambR = .4, ambG = .45, ambB = .6, noche = .8 };
                    RocolaOsF6.Cuadro(t + 100, o, bandas); int con = TocaRotulo(0), sin = TocaRotulo(1); if (sin > 0) esquinas++;
                    Ve(con == 0, c + ": nada detras del principio de «Resultados de ...» (" + con + " triangulos; sin el renglon, " + sin + ")");
                }
                Va(c + ": hasta " + maxV + " puntos y " + maxI / 3 + " triangulos por cuadro; " + (ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, cuadros)).ToString("0.000") + " ms de cuentas");
            }
            if (solo == null) Ve(esquinas > 8, "sin el renglon el adorno de esa esquina sale como siempre (en " + esquinas + " fechas llega a esas letras)");
            RocolaOsF6.PonFecha(null, null);
        }
        // cuantos triangulos del panel de los resultados (el de 1280x1024) tocan la caja de las primeras letras del renglon, con la esquina puesta (1) o quitada (0)
        private static int TocaRotulo(double esquina)
        {
            float K = RocolaOsF6Vista.K, a = 645, b = 158; int n = 0;
            RocolaOsF6.Limpia(); RocolaOsF6Ropa.EsquinaIzq = esquina; RocolaOsF6Ropa.Pon(RocolaOsF6.panel, a * K, b * K, 627 * K, 730 * K, 18 * K, 1f, RocolaOsF6Ropa.Todo, 6, 0); RocolaOsF6Ropa.EsquinaIzq = 1;
            for (int i = 0; i + 2 < RocolaOsF6.nI; i += 3)
            {
                RocolaOsF6Vtx p = RocolaOsF6.V[RocolaOsF6.I[i]], q = RocolaOsF6.V[RocolaOsF6.I[i + 1]], r = RocolaOsF6.V[RocolaOsF6.I[i + 2]];
                if (Math.Max(p.X, Math.Max(q.X, r.X)) > a + 16 && Math.Min(p.X, Math.Min(q.X, r.X)) < a + 28 && Math.Max(p.Y, Math.Max(q.Y, r.Y)) > b + 11 && Math.Min(p.Y, Math.Min(q.Y, r.Y)) < b + 22) n++;
            }
            return n;
        }

        // ---------- AL AZAR: lo que la maqueta nunca hizo. Pantallas que cambian a media entrada, sucesos encimados, la raya en cualquier sitio, el reloj de semanas prendida o
        // de un cuadro larguisimo, la musica en cero o al maximo, el viento y la lluvia de golpe y pantallas de otra forma: sin caerse, sin un punto roto y sin pedir memoria
        private static void Azar(string solo)
        {
            double[] bandas = new double[8], onda = new double[64], zonas = new double[20]; int total = 0, maxV = 0; long per0 = RocolaOsF6.Perdidos;
            foreach (string c in RocolaOsF6Fechas.Claves)
            {
                if (solo != null && solo != c) continue;
                RocolaOsF6Fecha f = RocolaOsF6Fechas.Nueva(c); if (!f.Hecha) continue;
                Random z = new Random(60); RocolaOsF6.PonFecha(f, RocolaOsF6Hoja.Lee(c)); RocolaOsF6.Olvida(); double t = 5; int m = 0, roto = 0; string cae = null; long pedida = 0;
                double y1 = 921, y2 = 697, alto = 1024, rep = 0;
                try
                {
                    for (int i = 0; i < 4000; i++, total++)
                    {
                        if (i == 2000) t = 86400.0 * 40;                                     // cuarenta dias prendida
                        double dt = z.Next(60) == 0 ? z.NextDouble() * 9 : z.Next(9) == 0 ? 0 : 1 / 60.0; t += dt;
                        if (z.Next(25) == 0) m = z.Next(6);
                        if (z.Next(300) == 0) { alto = 1280 * (new[] { .5625, .6, .75, .8, 1.0 })[z.Next(5)]; y1 = alto * .9; y2 = alto * .68; }
                        rep = m == 1 ? Math.Min(1, rep + z.NextDouble() * .2) : Math.Max(0, rep - z.NextDouble() * .2);
                        for (int j = 0; j < 8; j++) bandas[j] = z.Next(3) == 0 ? 0 : z.Next(3) == 0 ? 1 : z.NextDouble();
                        for (int j = 0; j < 64; j++) onda[j] = z.NextDouble(); for (int j = 0; j < 20; j++) zonas[j] = j % 5 == 4 ? z.NextDouble() : z.NextDouble() * 1280;
                        RocolaOsF6Estado o = new RocolaOsF6Estado { modo = m, alto = alto, k = z.Next(2) == 0 ? 1 : .8, rayaPared = y1, rayaSuena = y2, reposo = rep, y0 = z.Next(20) == 0 ? 40 + z.NextDouble() * (alto - 50) : y1 + (y2 - y1) * rep, hora = z.NextDouble() * 24, 
                            ca = z.NextDouble(), viento = z.NextDouble() * 4.6 - .6, golpe = z.NextDouble(), suena = z.Next(2) == 0, quieta = z.Next(2) == 0, lista = z.Next(4) == 0, hayElegida = z.Next(3) > 0, elegidaX = z.NextDouble() * 1280, elegidaY = z.NextDouble() * alto, elegidaL = 200, 
                            hayPortada = z.Next(2) == 0, portadaX = z.NextDouble() * 1280, portadaY = z.NextDouble() * alto, portadaL = z.NextDouble() * 500, zonas = zonas, nZonas = z.Next(5), ambR = z.NextDouble(), ambG = z.NextDouble(), ambB = z.NextDouble(), 
                            noche = z.NextDouble(), dia = z.NextDouble(), ta = z.NextDouble(), ll = z.Next(2) == 0 ? 0 : z.NextDouble() };
                        long m0 = GC.GetAllocatedBytesForCurrentThread();
                        RocolaOsF6.Cuadro(t, o, bandas); for (int q = z.Next(8) == 0 ? z.Next(9) : 0; q > 0; q--) RocolaOsF6.Pasa(z.Next(4));
                        RocolaOsF6.Limpia(); RocolaOsF6.Tras(); RocolaOsF6.Arriba();
                        for (int q = 0; q < RocolaOsF6.TIPOS; q++) RocolaOsF6.Viste(q, z.NextDouble() * 1400 - 100, z.NextDouble() * alto, z.Next(6) == 0 ? 3 : z.NextDouble() * 1300, z.Next(6) == 0 ? 2 : z.NextDouble() * 500, z.NextDouble() * 40);
                        if (z.Next(9) == 0) RocolaOsF6.cu = null; else RocolaOsF6.Cubo(z.NextDouble() * 900, z.NextDouble() * 600, z.NextDouble() * 500, z.NextDouble() * 500);
                        RocolaOsF6.Gorro(z.NextDouble() * 1280, z.NextDouble() * alto, 8 + z.NextDouble() * 200, t, z.NextDouble() * 6 - 3); RocolaOsF6.Avance(300, 950, 700, z.NextDouble(), 0x8060FF, m == 1, onda);
                        RocolaOsF6.Delante(); RocolaOsF6.DelanteDe(z.Next(6));
                        if (i > 500) pedida += GC.GetAllocatedBytesForCurrentThread() - m0;
                        int nV = RocolaOsF6.nV, nI = RocolaOsF6.nI; if (nI % 3 != 0) roto++; if (nV > maxV) maxV = nV;
                        for (int j = 0; j < nV; j++) { ref RocolaOsF6Vtx v = ref RocolaOsF6.V[j]; if (!float.IsFinite(v.X) || !float.IsFinite(v.Y) || !(v.U > -.01f && v.U < 1.01f && v.V > -.01f && v.V < 1.01f)) roto++; }
                        for (int j = 0; j < nI; j++) if (RocolaOsF6.I[j] >= nV) roto++;
                    }
                }
                catch (Exception ex) { cae = ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace; }
                Ve(cae == null, c + ": al azar, sin caerse" + (cae == null ? "" : " " + cae)); Ve(roto == 0, c + ": al azar, ningun punto roto (" + roto + ")"); Ve(pedida == 0, c + ": al azar, cero memoria por cuadro (" + pedida + ")");
            }
            RocolaOsF6.PonFecha(null, null); Va("al azar: " + total + " cuadros, hasta " + maxV + " puntos en uno, " + (RocolaOsF6.Perdidos - per0) + " dibujos que no cupieron");
        }

        // ---------- LA HOJA EN LA TARJETA
        private static bool Espera(string clave, Func<bool> listo, Func<bool> siempre)
        {
            for (int i = 0; i < 6000; i++) { RocolaOsF6Carga.Paso(clave); if (siempre != null && !siempre()) return false; if (listo()) return true; Thread.Sleep(2); }
            return false;
        }
        private static void Tarjeta()
        {
            using (FueraDePantalla p = new FueraDePantalla(64, 64))
            {
                RocolaOsF6Fecha f; RocolaOsF6Hoja h; int tex0 = 0;
                Ve(Espera("navidad", () => RocolaOsF6Carga.Pendiente, () => RocolaOsF6Carga.Textura == 0), "la hoja de Navidad se abre y sube por partes, y no se usa hasta que esta entera");
                RocolaOsF6Carga.Cambia(out f, out h); uint nav = RocolaOsF6Carga.Textura;
                Ve(nav != 0 && f.Clave == "navidad" && h.Clave == "navidad" && RocolaOsF6Carga.Puesta == "navidad" && !RocolaOsF6Carga.Trabaja, "Navidad queda puesta");
                Ve(Espera("cumple", () => RocolaOsF6Carga.Pendiente, () => RocolaOsF6Carga.Textura == nav && RocolaOsF6Carga.Puesta == "navidad" && TexturasGl.Existe(nav)), "a medianoche: Navidad sigue puesta hasta que la otra esta entera");
                RocolaOsF6Carga.Cambia(out f, out h); Ve(f.Clave == "cumple" && !TexturasGl.Existe(nav) && TexturasGl.Existe(RocolaOsF6Carga.Textura), "cambia y suelta la de antes");
                RocolaOsF6Carga.Paso("navidad"); RocolaOsF6Carga.Paso("reyes");          // pide una y luego otra a media carga
                Ve(Espera("reyes", () => RocolaOsF6Carga.Pendiente, null), "cambiar de idea a media carga"); RocolaOsF6Carga.Cambia(out f, out h); Ve(f.Clave == "reyes" && RocolaOsF6Carga.Puesta == "reyes", "queda la ultima que se pidio");
                uint r = RocolaOsF6Carga.Textura; TexturasGl.Borra(r);                     // (como si la tarjeta se reiniciara)
                RocolaOsF6Carga.Paso("reyes"); Ve(RocolaOsF6Carga.Puesta == null, "la tarjeta se reinicio: no se usa la hoja perdida");
                Ve(Espera("reyes", () => RocolaOsF6Carga.Pendiente, null), "y se vuelve a abrir"); RocolaOsF6Carga.Cambia(out f, out h); r = RocolaOsF6Carga.Textura;
                RocolaOsF6Carga.Paso(null); Ve(RocolaOsF6Carga.Textura == 0 && RocolaOsF6Carga.Puesta == null && !TexturasGl.Existe(r), "apagadas: la hoja se suelta");
                RocolaOsF6Carga.PruebaRota = "navidad";
                Ve(Espera("navidad", () => RocolaOsF6Carga.Rota != null, () => !RocolaOsF6Carga.Pendiente) && !RocolaOsF6Carga.Trabaja && RocolaOsF6Carga.Textura == 0, "una hoja rota se dice y no se usa (vuelven los adornos de la 59)");
                int ab = RocolaOsF6Carga.Abiertas; for (int i = 0; i < 50; i++) RocolaOsF6Carga.Paso("navidad"); Ve(RocolaOsF6Carga.Abiertas == ab, "y no se vuelve a pedir en cada cuadro");
                RocolaOsF6Carga.PruebaRota = null; RocolaOsF6Carga.Paso(null); RocolaOsF6Carga.Rota = null;
                Ve(Espera("navidad", () => RocolaOsF6Carga.Pendiente, null), "apagar y prender la vuelve a probar"); RocolaOsF6Carga.Suelta();
                Ve(RocolaOsF6Carga.Textura == 0 && !RocolaOsF6Carga.Trabaja, "y al final no queda nada"); tex0 = (int)GlMas.GetError(); Ve(tex0 == 0, "sin errores de OpenGL (" + tex0 + ")");
            }
            Va("la hoja en la tarjeta: abrir, medianoche, cambiar de idea, reiniciar la tarjeta, apagar, rota y prender");
        }
    }
}
#endif
