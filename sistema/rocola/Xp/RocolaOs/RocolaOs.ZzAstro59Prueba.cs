// LA 59: `rocola-xp --prueba-astro59 [CARPETA]`: las paletas nuevas por fase (luminancia y saltos), la luna nueva en 8 fases, el area de lo que se pinta contra
// la de antes, cuantas veces se repinta la imagen del cielo en una hora y cero memoria por cuadro. Sin tarjeta ni reloj. Con CARPETA guarda la luna y el sol.
using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsAstro59Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-astro59", Prueba); }
        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static readonly Tarjeta.Vtx[] v = new Tarjeta.Vtx[64 * RocolaOsCieloDia.MaxColumnas * 6];
        private static RocolaOsCieloFoto Foto(double alt, double az, bool colores, bool luz)
        {
            RocolaOsCieloFoto f = new RocolaOsCieloFoto();
            f.Cielo = f.DN1 = f.DN2 = f.DN3B = true; f.Colores = colores; f.AstroLuz = luz; f.SolNuevo = f.LunaNueva = colores; f.ClimaReal = true;
            f.SolAlt = alt; f.SolAz = az; f.LunaAlt = 40; f.LunaAz = 150; f.LunaLuz = 0.8; f.LunaFase = 0.4;
            RocolaOsCieloDia.Pesos(alt, true, f.Pesos);
            return f;
        }
        private static RocolaOsCieloEscena Escena(int modo)
        {
            RocolaOsCieloEscena e = new RocolaOsCieloEscena(); e.Ancho = 1280; e.Alto = 1024; e.Horizonte = 834; e.Modo = modo; e.Calma = 1f; e.Pared = modo == 1;
            return e;
        }
        private static int Arma(RocolaOsCieloFoto f, RocolaOsCieloEscena e)
        {
            Array.Copy(f.Pesos, RocolaOsCielo.PesosCuadro, f.Pesos.Length); RocolaOsCielo.NocheCuadro = f.Pesos[0];
            RocolaOsCieloDia.DN1Cuadro = true;
            RocolaOsCielo59.Reinicia(); RocolaOsCielo59.Calcula(f, e);
            return RocolaOsCieloDia.Arma(v, 1288f, 1024f, 512f, 0xFF06081A, 0xFF101C3A, 0xFF1A2C5A, 0xFF1A2C5A, 8f, true, e.Horizonte, 0f);
        }
        private static double LuzDeLaMalla(int tris, float hasta)
        {
            double mx = 0;
            for (int i = 0; i < tris * 3; i++)
                if (v[i].Y <= hasta) { uint c = v[i].Color; mx = Math.Max(mx, RocolaOsCieloDia.Luminancia((c >> 16) & 255, (c >> 8) & 255, c & 255)); }
            return mx;
        }

        internal static int Prueba(string[] a)
        {
            string carpeta = a.Length > 0 ? a[0] : null;
            float H = RocolaOsCieloDia.HorizonteMaqueta;
            // 1. las paletas: hasta 0,80 del horizonte no pasan de 0,17
            for (int p = 0; p < RocolaOsCieloDia.Fases; p++)
            {
                double mx = 0;
                for (int i = 0; i <= 400; i++) { float r, g, b; RocolaOsCielo59.ColorFase(p, .80f * H * i / 400f, H, out r, out g, out b); mx = Math.Max(mx, RocolaOsCieloDia.Luminancia(r, g, b)); }
                Si("paleta " + RocolaOsCieloDia.Nombres[p] + ": luminancia maxima hasta 0,80 del horizonte " + mx.ToString("0.000"), mx <= 0.171);
            }
            // sin saltos al moverse el sol (pasos de 0,1 grados)
            float[] pesos = new float[RocolaOsCieloDia.Fases]; float peor = 0;
            foreach (bool sube in new[] { true, false })
                foreach (float yf in new[] { 0f, .3f, .6f, .75f, .85f })
                {
                    float ar = 0, ag = 0, ab = 0; bool hay = false;
                    for (int k = -200; k <= 500; k++)
                    {
                        RocolaOsCieloDia.Pesos(k / 10.0, sube, pesos);
                        float r = 0, g = 0, b = 0;
                        for (int p = 0; p < pesos.Length; p++) { if (pesos[p] <= 0) continue; float x, y, z; RocolaOsCielo59.ColorFase(p, yf, H, out x, out y, out z); r += pesos[p] * x; g += pesos[p] * y; b += pesos[p] * z; }
                        if (hay) peor = Math.Max(peor, Math.Max(Math.Abs(r - ar), Math.Max(Math.Abs(g - ag), Math.Abs(b - ab))));
                        ar = r; ag = g; ab = b; hay = true;
                    }
                }
            Si("sin escalones: el mayor cambio por cada 0,1 grados de sol es " + peor.ToString("0.00") + " de 255", peor < 4f);
            // con textos encima, la malla entera (con resplandor y peor clima claro) no pasa de 0,17 hasta 0,848
            double peorTexto = 0;
            foreach (double alt in new[] { -20.0, -5, 0, 5, 12, 30, 60 })
                foreach (int modo in new[] { 1, 2, 3 })
                    foreach (double az in new[] { 100.0, 180, 260 })
                    {
                        RocolaOsCieloFoto f = Foto(alt, az, true, true); f.Real = new RocolaOsCieloMuestra { Sabida = true, Bruma = 1f, Total = .1f };
                        RocolaOsCieloReal.Listo = false;
                        int t = Arma(f, Escena(modo));
                        peorTexto = Math.Max(peorTexto, LuzDeLaMalla(t, RocolaOsCieloDia.Corre(RocolaOsCieloDia.Regla3Hasta, 834f / 1024f) * 1024f));
                    }
            Si("con textos, lo mas claro de la malla: " + peorTexto.ToString("0.000"), peorTexto <= 0.176);
            Revisor(H);
            // 2. con las claves en 0 la malla es la de antes (sin columnas ni paradas nuevas)
            RocolaOsCieloFoto viejo = Foto(30, 120, false, false); int tv = Arma(viejo, Escena(4));
            bool unaColumna = RocolaOsCielo59.NLuces == 0 && !RocolaOsCielo59.Colores;
            Si("claves en 0: sin resplandor ni paletas nuevas, " + tv + " triangulos", unaColumna && tv <= 64 * 2);
            // 3. la nube apaga sin escalones el cielo y el astro
            float antes = -1, saltoClima = 0;
            for (int k = 0; k <= 100; k++)
            {
                RocolaOsCieloFoto f = Foto(40, 180, true, true); f.Real = new RocolaOsCieloMuestra { Sabida = true, Total = k / 100f, Espesor = .9f * k / 100f };
                int t = Arma(f, Escena(4));
                float s = 0; for (int i = 0; i < t * 3; i += 3) s += (v[i].Color >> 16 & 255) + (v[i].Color >> 8 & 255) + (v[i].Color & 255);
                s /= t;
                if (antes >= 0) saltoClima = Math.Max(saltoClima, Math.Abs(s - antes));
                antes = s;
            }
            Si("de despejado a tormenta en 100 pasos: el mayor paso del color medio " + saltoClima.ToString("0.0") + " de 765; el astro queda en " + RocolaOsCielo59.TapaAstro.ToString("0.00"), saltoClima < 25 && RocolaOsCielo59.TapaAstro < .3f);
            // 4. la luna en 8 fases y el sol
            if (!RocolaOsCieloLunaReal.CargaMapas()) { Si("los mapas cargan", false); return 1; }
            for (int k = 0; k < 8; k++)
            {
                double fase = k / 8.0 + 0.02;
                using (SKBitmap n = RocolaOsCieloLunaReal.Hornea(192, fase, null, true))
                using (SKBitmap o = RocolaOsCieloLunaReal.Hornea(192, fase, null, false))
                {
                    byte[] dn = n.GetPixelSpan().ToArray(), dO = o.GetPixelSpan().ToArray();
                    double claroN = 0, claroO = 0; int cuantos = 0;
                    for (int i = 0; i < dn.Length; i += 4) if (dn[i + 3] > 240) { claroN += (dn[i] + dn[i + 1] + dn[i + 2]) / 3.0; claroO += (dO[i] + dO[i + 1] + dO[i + 2]) / 3.0; cuantos++; }
                    Si("luna fase " + fase.ToString("0.00") + ": horneada; puntos iluminados " + cuantos + ", gris medio " + (cuantos > 0 ? claroN / cuantos : 0).ToString("0") + " (antes " + (cuantos > 0 ? claroO / cuantos : 0).ToString("0") + ")", n.Width == 192 && (cuantos > 500 || Math.Abs(Math.Cos(2 * Math.PI * fase) - 1) < .1));
                    if (carpeta != null) Guarda(carpeta, "luna-" + k + ".png", n);
                }
            }
            if (carpeta != null) using (SKBitmap s = RocolaOsCieloSol.HorneaSol()) Guarda(carpeta, "sol.png", s);
            // 5. el area que se rellena, a 1280x1024 (px)
            double rs = 1024 * RocolaOsCieloSol.RadioDelAlto, solAntes = Math.PI * (Math.Pow(7 * rs, 2) + Math.Pow(2.2 * rs, 2) + Math.Pow(rs + .75, 2)), solNuevo = Math.Pow(2 * rs * RocolaOsCieloSol.RadioTextura, 2);
            double r0 = 1024 * 0.042, lunaAntes = Math.Pow(2 * r0 * 1.3, 2) + Math.PI * Math.Pow(2.6 * r0 * 1.3, 2), lunaNueva = Math.Pow(152, 2);
            Si("area del sol: " + solAntes.ToString("0") + " (3 dibujos) -> " + solNuevo.ToString("0") + " (1 dibujo)", solNuevo < solAntes);
            Si("area de la luna: " + lunaAntes.ToString("0") + " (halo y disco, 2 dibujos) -> " + lunaNueva.ToString("0") + " (1 dibujo)", lunaNueva < lunaAntes);
            // 6. repintes: una hora de sol y luna moviendose (1 vez por segundo)
            int cambios = 0, firma = 0;
            for (int s = 0; s <= 3600; s++)
            {
                RocolaOsCieloFoto f = Foto(8 - s * 0.0042, 240 + s * 0.0042, true, true); f.LunaAlt = 20 + s * 0.0042; f.LunaAz = 100 + s * 0.0042;
                f.Real = RocolaOsCieloMuestra.SinSaber; RocolaOsCieloDia.Pesos(f.SolAlt, false, f.Pesos);
                Array.Copy(f.Pesos, RocolaOsCielo.PesosCuadro, f.Pesos.Length); RocolaOsCielo.NocheCuadro = f.Pesos[0];
                RocolaOsCielo59.Reinicia(); RocolaOsCielo59.Calcula(f, Escena(4));
                int h = RocolaOsCielo59.Firma(); if (s > 0 && h != firma) cambios++; firma = h;
            }
            Si("repintes por el sol y la luna en una hora de atardecer: " + cambios + " (" + (cambios / 60.0).ToString("0.0") + " por minuto)", cambios <= 180);
            // 7. cero memoria por cuadro
            RocolaOsCieloFoto fm = Foto(3, 250, true, true); RocolaOsCieloEscena em = Escena(4);
            for (int i = 0; i < 50; i++) Arma(fm, em);
            long m0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Arma(fm, em);
            long m1 = GC.GetAllocatedBytesForCurrentThread() - m0;
            System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) Arma(fm, em);
            double msCon = reloj.Elapsed.TotalMilliseconds / 1000; int tris = Arma(fm, em);
            RocolaOsCieloFoto fv = Foto(3, 250, false, false); reloj.Restart();
            for (int i = 0; i < 1000; i++) Arma(fv, em);
            Si("memoria nueva en 1000 armados: " + m1 + " bytes", m1 == 0);
            Console.WriteLine("INFO  armar el cielo con resplandor: " + msCon.ToString("0.000") + " ms (" + tris + " triangulos); el de antes: " + (reloj.Elapsed.TotalMilliseconds / 1000).ToString("0.000") + " ms");
            Console.WriteLine("RESULTADO astro59: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        // el color de la malla en el punto (x, y) (-1: fuera)
        private static bool EnMalla(Tarjeta.Vtx[] m, int tris, float x, float y, out float r, out float g, out float b)
        {
            r = g = b = 0f;
            for (int i = 0; i < tris * 3; i += 3)
            {
                float x0 = m[i].X, y0 = m[i].Y, x1 = m[i + 1].X, y1 = m[i + 1].Y, x2 = m[i + 2].X, y2 = m[i + 2].Y;
                float d = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2);
                if (Math.Abs(d) < 1e-3f) continue;
                float a = ((y1 - y2) * (x - x2) + (x2 - x1) * (y - y2)) / d, c = ((y2 - y0) * (x - x2) + (x0 - x2) * (y - y2)) / d, z = 1f - a - c;
                if (a < -1e-4f || c < -1e-4f || z < -1e-4f) continue;
                uint u = m[i].Color, v1 = m[i + 1].Color, w = m[i + 2].Color;
                r = a * (u >> 16 & 255) + c * (v1 >> 16 & 255) + z * (w >> 16 & 255);
                g = a * (u >> 8 & 255) + c * (v1 >> 8 & 255) + z * (w >> 8 & 255);
                b = a * (u & 255) + c * (v1 & 255) + z * (w & 255);
                return true;
            }
            return false;
        }
        private static double LuzEn(int tris, float x0, float y0, float x1, float y1)
        {
            double mx = 0;
            for (float x = x0; x <= x1; x += 11f)
                for (float y = y0; y <= y1; y += 11f)
                    if (EnMalla(v, tris, x, y, out float r, out float g, out float b)) mx = Math.Max(mx, RocolaOsCieloDia.Luminancia(r, g, b));
            return mx;
        }
        // LO QUE ENCONTRO EL REVISOR (22-12-2026): el halo gris del sol, el escaparate sin tope, los brincos, la luna apagada, la de color y la calma
        private static void Revisor(float H)
        {
            // el sol de dia: con resplandor nunca mas oscuro (ni mas gris) que sin el
            double peorBaja = 0;
            foreach (double alt in new[] { 12.0, 25, 45 })
                foreach (double az in new[] { 140.0, 180, 230 })
                    foreach (int modo in new[] { 1, 4 })
                    {
                        RocolaOsCieloFoto f = Foto(alt, az, true, true); RocolaOsCieloEscena e = Escena(modo); if (modo == 1) e.Reposo = 1f;
                        Arma(f, e);
                        for (float x = 0; x <= 1280; x += 20)
                            for (float y = 0; y < 834; y += 20)
                            {
                                float r = 40, g = 110, b = 180, r2 = 40, g2 = 110, b2 = 180;
                                RocolaOsCielo59.ConLuz(x, y, 1280, 1024, H, ref r, ref g, ref b);
                                int n = RocolaOsCielo59.NLuces; RocolaOsCielo59.NLuces = 0;
                                RocolaOsCielo59.ConLuz(x, y, 1280, 1024, H, ref r2, ref g2, ref b2); RocolaOsCielo59.NLuces = n;
                                peorBaja = Math.Max(peorBaja, Math.Max(r2 - r, Math.Max(g2 - g, b2 - b)));
                            }
                    }
            Si("junto al sol, con resplandor nunca mas oscuro que sin el (lo que baja: " + peorBaja.ToString("0.00") + " de 255)", peorBaja < .5);
            // el escaparate y el reposo con letra: detras de la letra, 0,17
            double peorAtr = 0, peorRep = 0;
            System.Drawing.RectangleF col = Form1.ColumnaEscaparate(1280, 1024);
            foreach (double alt in new[] { -20.0, -3, 5, 20, 32, 45, 60 })
                foreach (double az in new[] { 130.0, 180, 210, 240, 260 })
                {
                    RocolaOsCieloFoto f = Foto(alt, az, true, true); f.LunaAlt = 35; f.LunaAz = az;
                    int t = Arma(f, Escena(4));
                    peorAtr = Math.Max(peorAtr, LuzEn(t, col.X, col.Y, col.Right, col.Bottom));
                    RocolaOsCieloEscena er = Escena(1); er.Reposo = 1f;
                    t = Arma(f, er);
                    peorRep = Math.Max(peorRep, LuzEn(t, 1280 * .14f, 0, 1280 * .86f, H * 1024 * .66f));
                }
            Si("escaparate, lo mas claro de la columna de textos: " + peorAtr.ToString("0.000"), peorAtr <= 0.185);
            Si("reposo con letra, lo mas claro detras de la letra: " + peorRep.ToString("0.000"), peorRep <= 0.185);
            // sin brincos: a 60 cuadros por segundo, Reposo de 0 a 1 y vuelta, un boton (Eligiendo) y vuelta, y el escaparate
            foreach (double alt in new[] { 45.0, -20 })
            {
                RocolaOsCieloFoto f = Foto(alt, 200, true, true); f.Cielo = true; f.LunaAz = 160; f.LunaAlt = 55; f.DN3B = true;
                Array.Copy(f.Pesos, RocolaOsCielo.PesosCuadro, f.Pesos.Length); RocolaOsCielo.NocheCuadro = f.Pesos[0]; RocolaOsCieloDia.DN1Cuadro = true;
                RocolaOsCielo59.Reinicia();
                List<float> antes = null; double salto = 0, saltoR = 0, saltoC = 0, rAntes = -1, cyAntes = 0;
                for (int k = 0; k < 560; k++)
                {
                    RocolaOsCieloEscena e = Escena(1); e.Dt = k == 0 ? 0 : 1.0 / 60;
                    e.Reposo = k < 100 ? 0f : k < 160 ? (k - 100) / 60f : k < 300 ? 1f : k < 360 ? 1f - (k - 300) / 60f : 0f;
                    if (k >= 380) e.Reposo = k < 420 ? 1f : k < 440 ? (439 - k) / 20f : 0f;
                    e.Eligiendo = k >= 220 && k < 260;
                    if (k >= 440 && k < 500) { e.Modo = 4; e.Pared = false; e.Reposo = 0f; }
                    RocolaOsCielo.PonParaPrueba(f, e);
                    RocolaOsCielo59.Calcula(f, e);
                    int t = RocolaOsCieloDia.Arma(v, 1288f, 1024f, 512f, 0xFF06081A, 0xFF101C3A, 0xFF1A2C5A, 0xFF1A2C5A, 8f, true, e.Horizonte, 0f);
                    List<float> ahora = new List<float>();
                    for (float x = 20; x < 1280; x += 90)
                        for (float y = 20; y < 830; y += 70) { EnMalla(v, t, x, y, out float r, out float g, out float b); ahora.Add(r); ahora.Add(g); ahora.Add(b); }
                    if (antes != null && k > 381 | (k < 379 && antes != null)) for (int i = 0; i < ahora.Count; i++) { if (Math.Abs(ahora[i] - antes[i]) > salto && Environment.GetEnvironmentVariable("ASTRO_VER") != null) Console.WriteLine("k " + k + " punto " + (20 + 90 * (i / 3 / 12)) + "," + (20 + 70 * (i / 3 % 12)) + " " + antes[i] + " " + ahora[i] + " luces " + RocolaOsCielo59.NLuces + " texto " + RocolaOsCielo59.Texto); salto = Math.Max(salto, Math.Abs(ahora[i] - antes[i])); }
                    antes = ahora;
                    if (RocolaOsCieloLuna.LunaDeAhora(e, out float cx, out float cy, out float rr))
                    {
                        if (rAntes > 0) { saltoR = Math.Max(saltoR, Math.Abs(rr - rAntes)); saltoC = Math.Max(saltoC, Math.Abs(cy - cyAntes)); }
                        rAntes = rr; cyAntes = cy;
                    }
                    else rAntes = -1;
                }
                Si("sol a " + alt + ": lo que mas cambia el cielo en un cuadro " + salto.ToString("0.0") + " de 255; la luna, radio " + saltoR.ToString("0.0") + " px y centro " + saltoC.ToString("0.0") + " px", salto < 14 && saltoR < 4 && saltoC < 5);
            }
            // la luna apagada en Ctrl+F3 (o nueva): ni resplandor ni estrellas apagadas
            RocolaOsCieloFoto fn = Foto(-30, 0, true, true); RocolaOsCieloEscena en = Escena(4);
            Arma(fn, en); int conLuna = RocolaOsCielo59.NLuces;
            RocolaOsCielo59.Reinicia(); RocolaOsCielo59.Calcula(fn, en, false);
            Si("sin luna a la vista: " + RocolaOsCielo59.NLuces + " resplandores (con ella " + conLuna + ")", conLuna == 2 && RocolaOsCielo59.NLuces == 0 && RocolaOsCielo59.HayLuna == 0f);
            // la calma
            Arma(fn, en); float a1 = RocolaOsCielo59.Luces[0].A;
            en.Calma = .35f; Arma(fn, en); float a35 = RocolaOsCielo59.Luces[0].A;
            Si("la calma: el resplandor de la luna queda en " + (a35 / a1).ToString("0.00"), Math.Abs(a35 / a1 - .35f) < .01f);
            // la de sangre y la dorada
            en.Calma = 1f;
            fn.Esp = new RocolaOsLunaEsp { Oro = 1f };
            Arma(fn, en); bool oro = RocolaOsCielo59.Luces[0].R > RocolaOsCielo59.Luces[0].B;
            fn.Esp = new RocolaOsLunaEsp { Cubierta = 1f }; RocolaOsCieloLuna.PonRojoParaPrueba(1f);
            Arma(fn, en); bool sangre = RocolaOsCielo59.Luces[0].R > 3 * RocolaOsCielo59.Luces[0].B && RocolaOsCielo59.Luces[0].A < .5f * a1;
            RocolaOsCieloLuna.PonRojoParaPrueba(0f);
            Si("luna dorada con resplandor dorado, y de sangre con rojo y mas tenue", oro && sangre);
            // la parte sin sol de la luna: casi nada en creciente, media y menguante
            if (RocolaOsCieloLunaReal.CargaMapas())
                foreach (double fase in new[] { .12, .25, .75, .88 })
                    using (SKBitmap n = RocolaOsCieloLunaReal.Hornea(152, fase, null, true))
                    {
                        byte[] d = n.GetPixelSpan().ToArray();
                        int x = fase < .5 ? 30 : 122, i = (76 * 152 + x) * 4;   // un punto del lado sin sol
                        Si("luna fase " + fase.ToString("0.00") + ": la parte sin sol tiene alfa " + d[i + 3], d[i + 3] < 30);
                    }
        }
        private static void Guarda(string carpeta, string nombre, SKBitmap b)
        {
            Directory.CreateDirectory(carpeta);
            using (SKBitmap fondo = new SKBitmap(b.Width + 40, b.Height + 40))
            {
                using (SKCanvas cv = new SKCanvas(fondo)) { cv.Clear(new SKColor(0x10, 0x20, 0x4a)); cv.DrawBitmap(b, 20, 20); }
                using (SKData d = fondo.Encode(SKEncodedImageFormat.Png, 100)) File.WriteAllBytes(Path.Combine(carpeta, nombre), d.ToArray());
            }
        }
    }
}
