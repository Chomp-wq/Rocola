// ROCOLA OS (la 59): `rocola-xp --prueba-nubes59`, las nubes con volumen sin pantalla: el tenido en los cuatro casos aprobados y sin saltos entre ellos; el manto
// se repite sin costura; el AREA que pintan contra la de las nubes de la 58, por clima (por capas, Total de 0 a 100 %), en 1280x1024 y 1024x768; lo que queda
// detras de la letra; cuantos cumulos y manto segun el clima; y cero memoria por cuadro. `--prueba-nubes59 tabla` ademas escribe la tabla del area.
using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsNubes59Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-nubes59", Prueba); }
        private static int bien, mal;
        private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "bien  " : "MAL   ") + que); }
        private static readonly CultureInfo ci = CultureInfo.InvariantCulture;

        // el area (millones de puntos) de una malla de triangulos recortada a la pantalla
        private static double Area(Tarjeta.Vtx[] v, int tris, float w, float h)
        {
            double total = 0;
            float[] x = new float[9], y = new float[9], bx = new float[9], by = new float[9];
            for (int t = 0; t < tris; t++)
            {
                int n = 3;
                for (int i = 0; i < 3; i++) { x[i] = v[t * 3 + i].X; y[i] = v[t * 3 + i].Y; }
                for (int l = 0; l < 4 && n > 0; l++)
                {
                    int m = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float x1 = x[i], y1 = y[i], x2 = x[(i + 1) % n], y2 = y[(i + 1) % n];
                        float d1 = l == 0 ? x1 : l == 1 ? w - x1 : l == 2 ? y1 : h - y1, d2 = l == 0 ? x2 : l == 1 ? w - x2 : l == 2 ? y2 : h - y2;
                        if (d1 >= 0) { bx[m] = x1; by[m] = y1; m++; }
                        if ((d1 >= 0) != (d2 >= 0)) { float k = d1 / (d1 - d2); bx[m] = x1 + (x2 - x1) * k; by[m] = y1 + (y2 - y1) * k; m++; }
                    }
                    n = m; Array.Copy(bx, x, n); Array.Copy(by, y, n);
                }
                double s = 0; for (int i = 0; i < n; i++) s += (double)x[i] * y[(i + 1) % n] - (double)x[(i + 1) % n] * y[i];
                total += Math.Abs(s) * 0.5;
            }
            return total / 1e6;
        }

        private static RocolaOsCieloEscena Escena(int ancho, int alto, int modo, bool pared, float reposo)
        {
            RocolaOsCieloEscena e = new RocolaOsCieloEscena();
            e.Ancho = ancho; e.Alto = alto; e.Horizonte = alto * 0.868f; e.Calma = 1f; e.Modo = modo; e.Pared = pared; e.Reposo = reposo; e.Dt = 1.0 / 60.0;
            return e;
        }
        // 8 h de deriva a 12 km/h; luego, 6 minutos a 60 cuadros con el suavizado de 90 s hacia 15 km/h y mas nubes bajas, y despues el viento al reves
        private static void Corren(bool volumen)
        {
            const int w = 1280, h = 1024; const float hz = 889f;
            RocolaOsCieloFoto f = Foto(true);
            RocolaOsCieloEscena e = Escena(w, h, 1, true, 1f);
            RocolaOsCielo.PonParaPrueba(f, e);
            Pon(0.30f, 0.6f, 0.5f, 0.6f, 0.2f, 0f);
            RocolaOsCieloClimaVista.Nubes = 0.6f; RocolaOsCieloClimaVista.AlfaNube = 0.8f;
            RocolaOsCieloNubes.PruebaPon(w, hz, 0f);
            float viento = 12f, dir = -1f, bajas = 0.30f, velMax = 0f;
            float[] antes = new float[24], capas = new float[4];
            RocolaOsCieloClimaVista.Recorrido = -8 * 3600 * RocolaOsCieloClimaVista.VelocidadPx(12f, true);
            double peor = 0, dt = 1.0 / 60.0, k = 1 - Math.Exp(-dt / 90.0); int quien = -1;
            for (int i = 0; i < 60 * 360; i++)
            {
                viento += (float)((15f - viento) * k); bajas += (float)((0.45f - bajas) * k); if (i > 60 * 180) dir += (float)((1f - dir) * k);
                RocolaOsCieloReal.Bajas = bajas;
                RocolaOsCieloClimaVista.Viento = viento; RocolaOsCieloClimaVista.DirX = dir;
                RocolaOsCieloClimaVista.Avanza(dt, 1f, viento, true, dir);
                if (volumen) RocolaOsCieloNubes.ColocaVolumen(f, w, h, hz, 1f); else RocolaOsCieloNubes.Coloca(w, hz, 1f);
                if (volumen) RocolaOsCieloNubes.PruebaCapas(capas);
                int n = volumen ? 14 : RocolaOsCieloNubes.Cx.Length;
                for (int c = 0; c < n; c++)
                {
                    float x = c < 10 || !volumen ? RocolaOsCieloNubes.Cx[c] : capas[c - 10];
                    float d = Math.Abs(x - antes[c]); antes[c] = x;
                    if (i == 0 || d > 0.4f * w) continue;   // (dio la vuelta)
                    if (d * 60f > peor) { peor = d * 60f; quien = c; }
                }
                velMax = Math.Max(velMax, RocolaOsCieloClimaVista.VelocidadPx(viento, true));
            }
            RocolaOsCielo.PonParaPrueba(null, e);
            Si((volumen ? "nubes con volumen" : "nubes de la 58 con clima_real") + ": 8 h encendida y cambia el viento, ninguna corre (la mas rapida " + peor.ToString("0.0", ci) + " px/s, la " + quien + "; el viento, " + velMax.ToString("0.0", ci) + ")", peor <= 2.0 * velMax);
        }
        // la atraccion: cada punto de la columna de sus textos, con la malla interpolada como la tarjeta y la imagen de la nube
        private static void Atraccion(int w, int h)
        {
            float hz = h * 0.868f;
            RocolaOsCieloFoto f = Foto(true);
            Pon(0.6f, 0.2f, 0.3f, 0.6f, 0.1f, 0f);
            RocolaOsCieloEscena e = Escena(w, h, 4, false, 0f);
            RocolaOsClimaLuces.ZonasDe(e);
            RocolaOsCieloNubes.PruebaPon(w, hz, 0f);
            RocolaOsCieloNubes.PruebaSinPasado(); RocolaOsCieloNubes.Oscurece(e, 0f);
            System.Drawing.RectangleF col = Form1.ColumnaEscaparate(w, h);
            double peor = 0; int puntos = 0;
            for (int i = 0; i < 60; i++)
            {
                RocolaOsCieloClimaVista.Recorrido = -i * 97.0;
                RocolaOsCieloNubes.ColocaVolumen(f, w, h, hz, 1f);
                int tris = RocolaOsCieloNubes.ArmaVolumen(false, 0, 0, 1, 0);
                Tarjeta.Vtx[] v = RocolaOsCieloNubes.MallaVolumen;
                for (int t = 0; t < tris; t++)
                {
                    Tarjeta.Vtx a = v[t * 3], b = v[t * 3 + 1], d = v[t * 3 + 2];
                    int p = -1;
                    float um = (a.U + b.U + d.U) / 3f, vm = (a.V + b.V + d.V) / 3f;
                    for (int q = 0; q < 8 && p < 0; q++)
                        if (um >= RocolaOsNubesAtlas.U(q, 0f) && um <= RocolaOsNubesAtlas.U(q, 1f) && vm >= RocolaOsNubesAtlas.V(q, 0f) && vm <= RocolaOsNubesAtlas.V(q, 1f)) p = q;
                    if (p < 0) continue;   // (los cirros van aparte: se ven tenues)
                    for (int m = 0; m <= 6; m++)
                        for (int n = 0; n <= 6 - m; n++)
                        {
                            float l1 = m / 6f, l2 = n / 6f, l0 = 1f - l1 - l2;
                            float x = a.X * l0 + b.X * l1 + d.X * l2, y = a.Y * l0 + b.Y * l1 + d.Y * l2;
                            if (x < col.X || x > col.Right || y < col.Y || y > col.Bottom) continue;
                            float fx = (a.U * l0 + b.U * l1 + d.U * l2 - RocolaOsNubesAtlas.U(p, 0f)) / (RocolaOsNubesAtlas.U(p, 1f) - RocolaOsNubesAtlas.U(p, 0f));
                            float fy = (a.V * l0 + b.V * l1 + d.V * l2 - RocolaOsNubesAtlas.V(p, 0f)) / (RocolaOsNubesAtlas.V(p, 1f) - RocolaOsNubesAtlas.V(p, 0f));
                            uint q = RocolaOsNubesAtlas.Punto(p, Math.Max(0, Math.Min(RocolaOsNubesAtlas.W(p) - 1, (int)(fx * RocolaOsNubesAtlas.W(p)))), Math.Max(0, Math.Min(RocolaOsNubesAtlas.H(p) - 1, (int)(fy * RocolaOsNubesAtlas.H(p)))));
                            if ((q >> 24) < 80) continue;
                            double o = (((a.Color >> 16) & 255) * l0 + ((b.Color >> 16) & 255) * l1 + ((d.Color >> 16) & 255) * l2) / 255.0;
                            double lum = 0.2126 * Lin(((q >> 16) & 255) * o) + 0.7152 * Lin(((q >> 8) & 255) * o) + 0.0722 * Lin((q & 255) * o);
                            puntos++; if (lum > peor) peor = lum;
                        }
                }
            }
            Si(w + "x" + h + " atraccion de dia: en la columna de sus textos lo mas claro es " + peor.ToString("0.000", ci) + " (tope 0,17; " + puntos + " puntos con nube)", puntos > 1000 && peor <= 0.175);
        }

        private static RocolaOsCieloFoto Foto(bool nubesBajas)
        {
            RocolaOsCieloFoto f = new RocolaOsCieloFoto();
            f.DN6 = true; f.ClimaSabido = true; f.ClimaVa = true; f.ClimaReal = true; f.SolAlt = 40; f.SolAz = 200;
            return f;
        }
        private static void Pon(float bajas, float medias, float altas, float total, float espesor, float desarrollo)
        {
            RocolaOsCieloReal.Bajas = bajas; RocolaOsCieloReal.Medias = medias; RocolaOsCieloReal.Altas = altas; RocolaOsCieloReal.Total = total;
            RocolaOsCieloReal.Espesor = espesor; RocolaOsCieloReal.Desarrollo = desarrollo; RocolaOsCieloReal.Listo = true;
            RocolaOsCieloClimaVista.Viento = 12f; RocolaOsCieloClimaVista.DirX = -1f;
        }
        // lo que pintaban las nubes de la 58 con esa nubosidad (el promedio de 12 momentos de la deriva)
        private static double AreaVieja(float nubes, int ancho, int alto, float hz)
        {
            double a = 0;
            RocolaOsCieloFoto f = Foto(false);
            RocolaOsCieloEscena e = new RocolaOsCieloEscena(); e.Ancho = ancho; e.Alto = alto; e.Horizonte = hz; e.Calma = 1f;
            for (int i = 0; i < 12; i++)
            {
                RocolaOsCieloClimaVista.Nubes = nubes; RocolaOsCieloClimaVista.AlfaNube = 0.8f; RocolaOsCieloClimaVista.Deriva = i * 37.3; RocolaOsCieloClimaVista.Sol = 1f; RocolaOsCieloClimaVista.Luna = 0f;
                RocolaOsCieloNubes.Coloca(ancho, hz, 1f);
                int t = RocolaOsCieloNubes.Arma(f, e, -1f, -1f, 0f);
                a += Area(RocolaOsCieloNubes.Malla, t, ancho, alto);
            }
            return a / 12;
        }
        private static double AreaNueva(float bajas, float medias, float altas, float total, float espesor, float desarrollo, int ancho, int alto, float hz)
        {
            double a = 0;
            Pon(bajas, medias, altas, total, espesor, desarrollo);
            RocolaOsCieloFoto f = Foto(true);
            RocolaOsCieloNubes.PruebaSinPasado();   // (cada combinacion desde el mismo sitio)
            for (int i = 0; i < 12; i++)
            {
                RocolaOsCieloClimaVista.Recorrido = -i * 403.0;
                RocolaOsCieloNubes.PruebaPon(ancho, hz, 0f);
                RocolaOsCieloNubes.ColocaVolumen(f, ancho, alto, hz, 1f);
                int t = RocolaOsCieloNubes.ArmaVolumen(false, 0, 0, 1, 0);
                a += Area(RocolaOsCieloNubes.MallaVolumen, t, ancho, alto);
            }
            return a / 12;
        }

        internal static int Prueba(string[] args)
        {
            bool tabla = args.Length > 1 && Array.IndexOf(args, "tabla") >= 0;
            float[] c = new float[RocolaOsNubesAtlas.Colores], d = new float[RocolaOsNubesAtlas.Colores];
            // ---- los cuatro casos aprobados (la tabla E) ----
            RocolaOsNubesAtlas.ColoresDe(c, 40, 0f, 0f, 0f, 0);
            Si("de dia con el sol a la izquierda: la luz de la izquierda (.62,.64,.62) y arriba (.34,.36,.38)", Cerca(c, 0, .62f, .64f, .62f) && Cerca(c, 3, .34f, .36f, .38f) && Cerca(c, 15, .24f, .33f, .48f) && Cerca(c, 30, .9f, .88f, .8f));
            RocolaOsNubesAtlas.ColoresDe(c, 0, 1f, 0f, 0f, 0);
            Si("al atardecer con el sol a la derecha: derecha (.62,.30,.20) y detras-derecha (.78,.40,.18)", Cerca(c, 6, .62f, .30f, .20f) && Cerca(c, 12, .78f, .40f, .18f) && Cerca(c, 33, 1f, .62f, .25f));
            RocolaOsNubesAtlas.ColoresDe(c, -20, 0f, 1f, 0f, 0);
            Si("de noche con la luna a la izquierda: izquierda (.10,.13,.22) y la orilla azul palida detras", Cerca(c, 0, .10f, .13f, .22f) && Cerca(c, 15, .035f, .055f, .12f) && Cerca(c, 30, .62f, .74f, 1f));
            RocolaOsNubesAtlas.ColoresDe(c, -20, 0f, 1f, 0.65f, 0);
            Si("lluvia de noche: sobre todo de arriba (.15,.19,.27)", Cerca(c, 3, .15f, .19f, .27f) && Cerca(c, 0, .05f, .07f, .11f) && Cerca(c, 15, .055f, .075f, .125f));
            // sin saltos al bajar el sol, al moverse el astro y al cerrarse
            float salto = 0f;
            RocolaOsNubesAtlas.ColoresDe(d, -30, 0f, 0.5f, 0f, 0xFF9050);
            for (float alt = -30f; alt <= 60f; alt += 0.25f) { RocolaOsNubesAtlas.ColoresDe(c, alt, 0.3f, 0.5f, 0f, 0xFF9050); if (alt > -30f) for (int i = 0; i < c.Length; i++) salto = Math.Max(salto, Math.Abs(c[i] - d[i])); Array.Copy(c, d, c.Length); }
            for (float e = 0f; e <= 1f; e += 0.01f) { RocolaOsNubesAtlas.ColoresDe(c, 10, 0.5f, 0.5f, e, 0); if (e > 0f) for (int i = 0; i < c.Length; i++) salto = Math.Max(salto, Math.Abs(c[i] - d[i])); Array.Copy(c, d, c.Length); }
            Si("sin saltos entre los casos (lo mas que cambia en un paso: " + salto.ToString("0.000", ci) + ")", salto < 0.08f);

            // ---- el atlas: el manto se repite sin costura y las celdas vacias ----
            RocolaOsNubesAtlas.ColoresDe(c, -20, 0f, 1f, 0.65f, 0);
            RocolaOsNubesAtlas.TenirAqui(c);
            for (int p = 0; p < 2; p++)
            {
                int w = RocolaOsNubesAtlas.W(p), h = RocolaOsNubesAtlas.H(p); double costura = 0, dentro = 0;
                for (int y = 0; y < h; y++) { costura += Dif(RocolaOsNubesAtlas.Punto(p, w - 1, y), RocolaOsNubesAtlas.Punto(p, 0, y)); dentro += Dif(RocolaOsNubesAtlas.Punto(p, w / 2, y), RocolaOsNubesAtlas.Punto(p, w / 2 + 1, y)); }
                Si("manto " + (p + 1) + " se repite sin costura (salto en la union " + (costura / h).ToString("0.00", ci) + ", entre dos columnas de dentro " + (dentro / h).ToString("0.00", ci) + ")", costura < dentro * 2.5 + h * 3);
            }
            int llenas = 0, todas = 0;
            for (int p = 2; p < 7; p++) { ulong m = RocolaOsNubesAtlas.Ocupadas[p]; for (int i = 0; i < 32; i++) { todas++; if ((m & (1UL << i)) != 0) llenas++; } }
            Si("las celdas sin nube no se pintan: se pintan " + llenas + " de " + todas, llenas < todas * 0.85 && llenas > todas * 0.4);

            // ---- cuantos cumulos y cuanto manto ----
            Si("sin nubes bajas, ningun cumulo; crece sin escalones", RocolaOsCieloNubes.CumulosDe(0f, 0f) == 0f && Math.Abs(RocolaOsCieloNubes.CumulosDe(0.41f, 0f) - RocolaOsCieloNubes.CumulosDe(0.4f, 0f)) < 0.14f && RocolaOsCieloNubes.CumulosDe(1f, 0f) > 8f);
            Si("el manto aparece desde medias 0,32 y se cierra hacia 0,85 (" + RocolaOsCieloNubes.MantoDe(0.3f, 0.3f) + " / " + RocolaOsCieloNubes.MantoDe(0.9f, 0.9f) + ")", RocolaOsCieloNubes.MantoDe(0.3f, 0.3f) == 0f && RocolaOsCieloNubes.MantoDe(0.9f, 0.9f) == 1f && RocolaOsCieloNubes.MantoDe(0f, 1f) == 1f);

            // ---- el AREA contra las nubes de la 58, clima por clima ----
            int[,] res = { { 1280, 1024 }, { 1024, 768 } };
            for (int r = 0; r < 2; r++)
            {
                int ancho = res[r, 0], alto = res[r, 1]; float hz = alto * 0.868f;
                double peor = 0; string donde = "";
                for (int t = 0; t <= 10; t++)
                {
                    float total = t / 10f;
                    // la 58 con ese total: despejado (minimo 0,12), poco nublado (0,40) o, desde 0,65, nublado (0,85), como hace su Objetivo
                    double vieja = AreaVieja(total < 0.2f ? Math.Max(0.12f, total) : total < 0.65f ? Math.Max(0.40f, total) : Math.Max(0.85f, total), ancho, alto, hz);
                    // las combinaciones de capas con ese total: solo bajas, solo medias, solo altas, bajas y medias, todo; finas y gruesas; planas y en torres
                    float[,] capas = { { total, 0, 0 }, { 0, total, 0 }, { 0, 0, total }, { total * 0.75f, total * 0.6f, 0 }, { total, total, total }, { total * 0.8f, 0, total * 0.35f } };
                    double mayor = 0; string cual = "";
                    for (int k = 0; k < 6; k++)
                        foreach (float esp in new float[] { 0f, 1f })
                            foreach (float des in new float[] { 0f, 1f })
                            {
                                double n = AreaNueva(capas[k, 0], capas[k, 1], capas[k, 2], total, esp, des, ancho, alto, hz);
                                if (n > mayor) { mayor = n; cual = "bajas " + capas[k, 0].ToString("0.00", ci) + " medias " + capas[k, 1].ToString("0.00", ci) + " altas " + capas[k, 2].ToString("0.00", ci) + " espesor " + esp + " torres " + des; }
                            }
                    if (tabla) Console.WriteLine("TABLA " + ancho + " total " + total.ToString("0.0", ci) + " antes " + vieja.ToString("0.000", ci) + " nuevo(peor) " + mayor.ToString("0.000", ci) + " (" + cual + ")");
                    if (mayor - vieja > peor) { peor = mayor - vieja; donde = "total " + total.ToString("0.0", ci) + ": " + mayor.ToString("0.000", ci) + " contra " + vieja.ToString("0.000", ci) + " (" + cual + ")"; }
                }
                // los nueve tipos de siempre, como los ve la 58
                foreach (RocolaOsClimaTipo tipo in new RocolaOsClimaTipo[] { RocolaOsClimaTipo.Despejado, RocolaOsClimaTipo.PocoNublado, RocolaOsClimaTipo.Nublado, RocolaOsClimaTipo.Neblina, RocolaOsClimaTipo.Llovizna, RocolaOsClimaTipo.Lluvia, RocolaOsClimaTipo.Aguacero, RocolaOsClimaTipo.Tormenta, RocolaOsClimaTipo.Nieve })
                {
                    RocolaOsClima cl = RocolaOsClima.Forzar(RocolaOsClima.NombreDe(tipo));
                    if (cl == null) continue;
                    RocolaOsCieloFoto f = Foto(false); f.Clima = cl;
                    float nu, gr, ll, ni, nb, to; RocolaOsCieloClimaVista.Objetivo(f, out nu, out gr, out ll, out ni, out nb, out to);
                    RocolaOsCieloMuestra m = RocolaOsCieloMuestra.De(cl);
                    double vieja = AreaVieja(nu, ancho, alto, hz), nueva = AreaNueva(m.Bajas, m.Medias, m.Altas, m.Total, m.Espesor, m.Desarrollo, ancho, alto, hz);
                    Console.WriteLine("AREA " + ancho + " " + tipo + " antes " + vieja.ToString("0.000", ci) + " Mpx, nuevo " + nueva.ToString("0.000", ci));
                    if (nueva - vieja > peor) { peor = nueva - vieja; donde = tipo + ": " + nueva.ToString("0.000", ci) + " contra " + vieja.ToString("0.000", ci); }
                }
                Si(ancho + "x" + alto + ": las nubes nuevas nunca pintan mas que las de la 58 con ese clima" + (peor > 0.005 ? " (se pasa en " + donde + ")" : ""), peor <= 0.005);
            }

            // ---- detras de la letra (en la pared entera, en el reposo por zonas) no pasa de 0,17 ----
            {
                Pon(0.7f, 0.6f, 0.2f, 0.9f, 0.3f, 0f);
                RocolaOsNubesAtlas.ColoresDe(c, 40, 0f, 0f, 0.1f, 0); RocolaOsNubesAtlas.TenirAqui(c);
                double peorL = 0;
                for (int p = 0; p < 8; p++)
                    for (int y = 0; y < RocolaOsNubesAtlas.H(p); y += 2)
                        for (int x = 0; x < RocolaOsNubesAtlas.W(p); x += 2)
                        {
                            uint q = RocolaOsNubesAtlas.Punto(p, x, y); if ((q >> 24) < 80) continue;
                            double k = RocolaOsNubesAtlas.Tope[p];
                            double l = 0.2126 * Lin(((q >> 16) & 255) * k) + 0.7152 * Lin(((q >> 8) & 255) * k) + 0.0722 * Lin((q & 255) * k);
                            if (l > peorL) peorL = l;
                        }
                Si("con el tope de cada pieza, lo mas claro de una nube de dia queda en " + peorL.ToString("0.000", ci) + " (tope 0,17)", peorL <= 0.171);
            }

            // ---- en el cielo entero (reposo): con letra se oscurece su columna; sin letra las nubes quedan claras ----
            {
                RocolaOsCieloNubes.PruebaPon(1280, 889, 0f);
                RocolaOsCieloNubes.PruebaLetra(0f); float sin = RocolaOsCieloNubes.Detras(700, 300);
                RocolaOsCieloNubes.PruebaLetra(1f); float con = RocolaOsCieloNubes.Detras(700, 300), fuera = RocolaOsCieloNubes.Detras(60, 300);
                Si("cielo entero: sin letra no se oscurece (" + sin.ToString("0.00", ci) + "), con letra su columna del todo (" + con.ToString("0.00", ci) + ") y a su izquierda no (" + fuera.ToString("0.00", ci) + ")", sin == 0f && con > 0.99f && fuera == 0f);
            }

            // ---- ocho horas encendida y cambia el viento, la nubosidad y el sentido: nadie corre ----
            foreach (bool volumen in new bool[] { true, false }) Corren(volumen);

            // ---- la atraccion de dia: la columna de sus textos, ya interpolada, no pasa de 0,17 ----
            {
                RocolaOsNubesAtlas.ColoresDe(c, 40, 0f, 0f, 0.1f, 0); RocolaOsNubesAtlas.TenirAqui(c);
                for (int r = 0; r < 2; r++) Atraccion(res[r, 0], res[r, 1]);
            }

            // ---- el oscurecido no salta (reposo de 0 a 1 de golpe y poco a poco, la atraccion, alguien elige) ----
            {
                RocolaOsCieloNubes.PruebaPon(1280, 889, 0f);
                RocolaOsCieloNubes.PruebaSinPasado();
                RocolaOsCieloEscena[] pasos = { Escena(1280, 1024, 1, true, 0f), Escena(1280, 1024, 1, true, 0.19f), Escena(1280, 1024, 1, true, 0.21f), Escena(1280, 1024, 1, true, 1f),
                    Escena(1280, 1024, 4, false, 0f), Escena(1280, 1024, 1, true, 1f), Escena(1280, 1024, 1, true, 0f), Escena(1280, 1024, 1, true, 1f) };
                float[] px = { 100, 640, 900, 900 }, py = { 100, 200, 400, 620 };
                float[] antesP = new float[4]; double peor = 0; bool primero = true;
                RocolaOsClimaLuces.ZonasDe(pasos[0]);
                for (int s = 0; s < pasos.Length + 1; s++)
                    for (int i = 0; i < 90; i++)
                    {   // el ultimo: el reposo de 0 a 1 en 90 cuadros
                        RocolaOsCieloEscena e = s < pasos.Length ? pasos[s] : Escena(1280, 1024, 1, true, i / 89f);
                        if (s == pasos.Length && i == 0) { e.Reposo = 0f; }
                        RocolaOsClimaLuces.ZonasDe(pasos[0]);   // (las zonas del clima, quietas: aqui se mira lo de las nubes)
                        RocolaOsCieloNubes.Oscurece(e, 0f);
                        for (int p = 0; p < 4; p++)
                        {
                            float v = RocolaOsCieloNubes.PruebaOscuro(px[p], py[p]);
                            if (!primero) peor = Math.Max(peor, Math.Abs(v - antesP[p]) * 0.6 * 255);   // (0,6: lo mas que baja el brillo, con tope 0,4)
                            antesP[p] = v;
                        }
                        primero = false;
                    }
                Si("el oscurecido no salta: lo mas que cambia el brillo en un cuadro es " + peor.ToString("0.0", ci) + " de 255 (tope 10)", peor <= 10.0);
            }

            // ---- cero memoria por cuadro ----
            {
                Pon(0.5f, 0.6f, 0.5f, 0.8f, 0.4f, 0.3f);
                RocolaOsCieloFoto f = Foto(true); f.Real = RocolaOsCieloMuestra.SinSaber;
                RocolaOsCieloNubes.PruebaPon(1280, 889, 0.3f);
                for (int i = 0; i < 20; i++) { RocolaOsCieloNubes.ColocaVolumen(f, 1280, 1024, 889, 1f); RocolaOsCieloNubes.ArmaVolumen(false, 300, 300, 30, 0.8f); RocolaOsCieloNubes.ArmaVolumen(true, 300, 300, 30, 0.8f); }
                long antes = GC.GetAllocatedBytesForCurrentThread();
                RocolaOsCieloEscena at = Escena(1280, 1024, 4, false, 0f);
                RocolaOsCieloNubes.PruebaSinPasado(); RocolaOsCieloNubes.Oscurece(at, 0.5f);
                antes = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 500; i++) { RocolaOsCieloClimaVista.Recorrido = -i * 10.0; RocolaOsCieloNubes.Oscurece(at, 0.5f); RocolaOsCieloNubes.ColocaVolumen(f, 1280, 1024, 889, 1f); RocolaOsCieloNubes.ArmaVolumen(false, 300, 300, 30, 0.8f); RocolaOsCieloNubes.ArmaVolumen(true, 300, 300, 30, 0.8f); RocolaOsCieloNubes.ArmaLuz(2, 0xBEBEFA, 0.3f, 0f); }
                long n = GC.GetAllocatedBytesForCurrentThread() - antes;
                Si("500 cuadros sin pedir memoria (" + n + " bytes)", n < 2000);
            }
            Console.WriteLine("nubes59: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static bool Cerca(float[] c, int i, float r, float g, float b) { return Math.Abs(c[i] - r) < 0.012f && Math.Abs(c[i + 1] - g) < 0.012f && Math.Abs(c[i + 2] - b) < 0.012f; }
        private static double Dif(uint a, uint b) { return (Math.Abs((int)(a >> 24) - (int)(b >> 24)) + Math.Abs((int)((a >> 16) & 255) - (int)((b >> 16) & 255)) + Math.Abs((int)((a >> 8) & 255) - (int)((b >> 8) & 255))) / 3.0; }
        private static double Lin(double v) { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
    }
}
