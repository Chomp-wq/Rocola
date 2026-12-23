// rocola-xp --prueba-cn-grandes [carpeta]: LAS ESTRELLAS GRANDES del cielo nuevo. Cuantas quedan a la vista en enero, abril, julio y octubre (21:00 y
// 02:00, Guadalajara), el corte sin saltos, el golpe de graves, las medianas con los agudos, la calma al elegir, sin memoria por cuadro, el dibujo en
// los tres niveles sin errores de GL (mas luz y mas grandes con el golpe), cuanto cuesta, y la forma de la fugaz. Sin rocola, fuera de pantalla.
#if ROCOLA_GPU
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe class RocolaOsCnGrandesPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-cn-grandes", Corre); }

        private const double Lat = 20.67, Lon = -103.35;
        private static int malas;
        private static void Di(bool bien, string que) { if (!bien) malas++; Console.WriteLine((bien ? "BIEN " : "MAL  ") + que); }
        private static string F(double v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }

        // el cuadro de verdad de una noche (hora local de Guadalajara, UTC-6)
        private static readonly RocolaOsCnAire aire = new RocolaOsCnAire();
        private static readonly RocolaOsCnJuego juego = new RocolaOsCnJuego();
        private static void Noche(DateTime local, int w, int h, double nubes = 0)
        {
            DateTime utc = DateTime.SpecifyKind(local.AddHours(6), DateTimeKind.Utc);
            RocolaOsCnAstros A = RocolaOsCn.Astros(utc, Lat, Lon);
            RocolaOsCnClima C = RocolaOsCn.Clima(nubes, 0, 0, .5, 0, 0, 0, 8, 0);
            aire.Calcula(juego, A.AlSol, A.AlLuna, C.Ha);
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro; RocolaOsCnLuz lz = new RocolaOsCnLuz();
            var x = new RocolaOsCnEntrada { A = A, Lst = RocolaOsCn.Sideral(utc, Lon), Hora = local.TimeOfDay.TotalHours, Lat = Lat, T = 120, Dt = .016, Ho = 915.0 / 1024 - .012,
                Oscuro = .1, Agua = -1, DirX = -1, Ancho = w, Alto = h, C = C };
            RocolaOsCn.Haz(x, juego, c, ref lz);
            c.Boveda[0] = juego.SA; c.Boveda[1] = juego.SB; c.Boveda[2] = juego.LA; c.Boveda[3] = juego.LB;
            for (int i = 0; i < 4; i++) c.BovedaVer[i]++;
            c.Listo = true; c.Salto = false;
        }

        internal static int Corre(string[] a)
        {
            malas = 0;
            string carpeta = a.Length > 0 && !a[^1].StartsWith("--") ? a[^1] : null;
            RocolaOsCnDatos.Pide();
            Stopwatch r = Stopwatch.StartNew();
            while (RocolaOsCnDatos.Listos == null && !RocolaOsCnDatos.Fallo && r.ElapsedMilliseconds < 60000) Thread.Sleep(20);
            RocolaOsCnDatos d = RocolaOsCnDatos.Listos;
            if (d == null) { Di(false, "los datos no abren"); return 1; }
            Di(true, "candidatas a grande o mediana: " + d.Grandes.Length / 4 + " (de " + d.Catalogo + " del catalogo)");
            Cuantas(d);
            Musica();
            Memoria(d);
            Fugaz();
            Dibujo(carpeta);
            Console.WriteLine(malas == 0 ? "TODO BIEN" : "FALLAN " + malas);
            return malas == 0 ? 0 : 1;
        }

        private static void Cuantas(RocolaOsCnDatos d)
        {
            float[] mags = new float[d.Grandes.Length / 4];
            foreach (var (w, h) in new[] { (1280, 1024), (1024, 768) })
                foreach (int mes in new[] { 1, 4, 7, 10 })
                    foreach (int hora in new[] { 21, 2 })
                    {
                        Noche(new DateTime(2027, mes, mes == 1 ? 8 : 15, hora, 0, 0), w, h);
                        RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
                        RocolaOsCnGrandes.Olvida(); RocolaOsCnGrandes.Corte(d.Grandes, c.In, c.Cam, .016);
                        int n = RocolaOsCnGrandes.ALaVista(d.Grandes, c.In, c.Cam, mags), g = 0, m = 0;
                        for (int i = 0; i < n; i++) if (mags[i] < RocolaOsCnGrandes.CorteG) g++; else if (mags[i] < RocolaOsCnGrandes.CorteM) m++;
                        Di(g >= 25 && g <= 40 && m >= 90 && m <= 120, w + "x" + h + " mes " + mes + " a las " + hora + ":00: " + g + " grandes (hasta mag " + F(RocolaOsCnGrandes.CorteG) + ") y " + m + " medianas (hasta " + F(RocolaOsCnGrandes.CorteM) + "), de " + n + " a la vista");
                    }
            // sin saltos: de enero a julio sin olvidar, cuadro a cuadro
            Noche(new DateTime(2027, 1, 8, 21, 0, 0), 1280, 1024);
            RocolaOsCnGrandes.Olvida(); RocolaOsCnGrandes.Corte(d.Grandes, RocolaOsCn.Cuadro.In, RocolaOsCn.Cuadro.Cam, .016);
            Noche(new DateTime(2027, 7, 15, 2, 0, 0), 1280, 1024);
            double peor = 0, desde = RocolaOsCnGrandes.CorteM;
            for (int i = 0; i < 1200; i++)
            {
                float g0 = RocolaOsCnGrandes.CorteG, m0 = RocolaOsCnGrandes.CorteM;
                RocolaOsCnGrandes.Corte(d.Grandes, RocolaOsCn.Cuadro.In, RocolaOsCn.Cuadro.Cam, .016);
                peor = Math.Max(peor, Math.Max(Math.Abs(RocolaOsCnGrandes.CorteG - g0), Math.Abs(RocolaOsCnGrandes.CorteM - m0)));
            }
            Di(peor < .02, "al cambiar el cielo de golpe, el corte se mueve como mucho " + F(peor) + " de magnitud por cuadro (medianas " + F(desde) + " a " + F(RocolaOsCnGrandes.CorteM) + ")");
        }

        private static readonly float[] bandas = new float[8];
        private static double[] Tramo(double golpe, float altas, bool suena, double calma, int cuadros)
        {
            bandas[5] = bandas[6] = bandas[7] = altas;
            double[] s = new double[cuadros * 2];
            for (int i = 0; i < cuadros; i++)
            {
                RocolaOsCnGrandes.Musica(golpe, bandas, true, suena, 0xFFD77819, 0xFF23C3D2, calma, 1 / 60.0);
                s[i * 2] = RocolaOsCnGrandes.Graves; s[i * 2 + 1] = RocolaOsCnGrandes.Agudos;
            }
            return s;
        }
        private static void Musica()
        {
            Tramo(0, 0, true, 1, 600);
            double antes = RocolaOsCnGrandes.Graves;
            double en = Tramo(1, 0, true, 1, 1)[0];
            double q = Tramo(0, 0, true, 1, 15)[28], s = Tramo(0, 0, true, 1, 60)[118];
            Di(antes < .01 && en > .95 && q > .2 && q < .5 && s < .02, "golpe de graves: antes " + F(antes) + ", en el golpe " + F(en) + ", 0,25 s despues " + F(q) + ", 1,25 s despues " + F(s));
            double[] sost = Tramo(.8, 0, true, 1, 600);
            Di(sost[1198] < .3, "un bajo sostenido no las deja grandes: a los 10 s queda en " + F(sost[1198]));
            Tramo(0, 0, true, 1, 600);
            double[] ag = Tramo(0, .7f, true, 1, 30);
            double ag1 = ag[59], grave = ag[58], ag2 = Tramo(0, 0, true, 1, 60)[119];
            Di(ag1 > .9 && grave < .05 && ag2 < .05, "las medianas con los agudos: " + F(ag1) + " (graves " + F(grave) + "), 1 s sin agudos " + F(ag2));
            Tramo(0, 0, true, .35, 120);
            double[] c = Tramo(1, .7f, true, .35, 1);
            double cg = c[0]; double ca = Tramo(0, .7f, true, .35, 60)[119];
            Di(cg < .001 && ca < .001, "mientras alguien elige no crecen ni chispean: golpe " + F(cg) + ", agudos " + F(ca));
            float c35 = .35f;
            Di(RocolaOsCnCalma.Cuanto(1f) == 0f && RocolaOsCnCalma.Fina(1f) == 1f && RocolaOsCielo.CuerpoDe(1f) == 1f, "con calma 1 todos los factores valen 1 (o 0) exacto");
            Di(Math.Abs(RocolaOsCnCalma.Cuanto(c35) - 1f) < 1e-6f && Math.Abs(RocolaOsCnCalma.Fina(c35) - .47f) < 1e-6f && Math.Abs(RocolaOsCielo.CalmaDe(c35) - .35f) < 1e-6f && Math.Abs(RocolaOsCielo.CuerpoDe(c35) - .74f) < 1e-6f,
                "con calma 0,35: grandes " + F(RocolaOsCielo.CalmaDe(c35)) + ", finas y Via Lactea " + F(RocolaOsCnCalma.Fina(c35)) + ", disco de la luna y el sol " + F(RocolaOsCielo.CuerpoDe(c35)));
            double[] no = Tramo(1, .7f, false, 1, 240);
            Di(no[478] < .01 && no[479] < .01, "sin musica solo titilan: graves " + F(no[478]) + ", agudos " + F(no[479]));
        }

        private static void Memoria(RocolaOsCnDatos d)
        {
            Noche(new DateTime(2027, 1, 8, 21, 0, 0), 1280, 1024);
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            void Uno(int i) { RocolaOsCnGrandes.Musica((i % 30) / 30.0, bandas, true, true, 0xFFD77819, 0xFF23C3D2, 1, 1 / 60.0); RocolaOsCnGrandes.Corte(d.Grandes, c.In, c.Cam, 1 / 60.0); }
            for (int i = 0; i < 200; i++) Uno(i);
            Stopwatch r = new Stopwatch();
            long antes = GC.GetAllocatedBytesForCurrentThread();
            r.Start();
            for (int i = 0; i < 1800; i++) Uno(i);
            r.Stop();
            long pedido = GC.GetAllocatedBytesForCurrentThread() - antes;
            Di(pedido == 0, "memoria pedida en 1800 cuadros (musica y cortes): " + pedido + " bytes; " + F(r.Elapsed.TotalMilliseconds / 1800) + " ms de procesador por cuadro");
            RocolaOsCnGrandes.Olvida();
            r.Restart(); for (int i = 0; i < 100; i++) { RocolaOsCnGrandes.Olvida(); RocolaOsCnGrandes.Corte(d.Grandes, c.In, c.Cam, .016); }
            Di(r.Elapsed.TotalMilliseconds / 100 < 5, "contar las que se ven (una vez cada 1,5 s): " + F(r.Elapsed.TotalMilliseconds / 100) + " ms");
        }

        private static void Fugaz()
        {
            Tarjeta.Vtx[] de = new Tarjeta.Vtx[24], a = new Tarjeta.Vtx[2 * RocolaOsCnFugazForma.Por];
            de[0].X = 100; de[0].Y = 101; de[1].X = 100; de[1].Y = 99; de[2].X = 40; de[2].Y = 69; de[5].X = 40; de[5].Y = 71; de[0].Color = 0xE6FFFFFF;
            for (int i = 12; i < 24; i++) de[i] = de[i - 12];
            int n = RocolaOsCnFugazForma.Haz(de, 24, a);
            float ancho = Math.Abs(a[6].Y - a[7].Y) + Math.Abs(a[6].X - a[7].X);
            Di(n == 4 * RocolaOsCnFugazForma.Por / 2 && ancho < 4 && a[8].Color >> 24 == 0, "fugaz: " + n + " vertices, trazo de " + F(ancho) + " px que acaba en transparente");
        }

        private static void Dibujo(string carpeta)
        {
            const int W = 1280, H = 1024;
            using FueraDePantalla f = new FueraDePantalla(W, H);
            int id = 0; GL.GetIntegerv(0x8CA6, &id); uint fondo = (uint)id;
            Console.WriteLine("     " + f.Descripcion);
            Tarjeta.Vtx[] q = new Tarjeta.Vtx[6];
            float x1 = W - .5f, y1 = H - .5f;
            q[0].X = -.5f; q[0].Y = -.5f; q[1].X = x1; q[1].Y = -.5f; q[2].X = x1; q[2].Y = y1;
            q[3].X = -.5f; q[3].Y = -.5f; q[4].X = x1; q[4].Y = y1; q[5].X = -.5f; q[5].Y = y1;
            var dado = new RocolaOsCnMotor.Dado { Fondo = fondo, W = W, H = H, Trozos = q, Vertices = 6, LunaEscala = 1, Modo = 1, Dt = 0f, Base = -1 };
            Noche(new DateTime(2027, 1, 8, 21, 0, 0), W, H);
            byte[] px = new byte[W * H * 4];
            (double luz, int claros) Mide()
            {
                GL.BindFramebuffer(GL.FRAMEBUFFER, fondo);
                fixed (byte* p = px) GL.ReadPixels(0, 0, W, H, GL.RGBA, GL.UNSIGNED_BYTE, p);
                double s = 0; int n = 0;
                for (int i = 0; i < px.Length; i += 4) { int v = (px[i] + px[i + 1] + px[i + 2]) / 3; s += v; if (v > 140) n++; }
                return (s / (W * H), n);
            }
            void Con(bool si, float graves, float agudos)
            {
                RocolaOsCnGrandes.Encendido = si; RocolaOsCnGrandes.Graves = graves; RocolaOsCnGrandes.Agudos = agudos;
                RocolaOsCnMotor.Cuadro(dado, RocolaOsCnMotor.NivelHecho, true);
            }
            for (int nivel = 0; nivel < 3; nivel++)
            {
                int i = 0; while (i++ < 600 && !(RocolaOsCnMotor.Cuadro(dado, nivel, true) && RocolaOsCnMotor.NivelHecho == nivel)) if (RocolaOsCnMotor.NoPuede) break;
                dado.Dt = .1f; for (int k = 0; k < 60; k++) RocolaOsCnMotor.Cuadro(dado, nivel, true); dado.Dt = 0f;
                if (RocolaOsCnMotor.NoPuede) { Di(false, "nivel " + nivel + ": " + RocolaOsCnMotor.Motivo); return; }
                Con(false, 0, 0); var sin = Mide();
                Con(true, 0, 0); var quieto = Mide(); if (carpeta != null) { Directory.CreateDirectory(carpeta); f.Captura(Path.Combine(carpeta, "quieto-" + nivel + ".ppm")); }
                Con(true, 1, 0); var golpe = Mide(); if (carpeta != null) f.Captura(Path.Combine(carpeta, "golpe-" + nivel + ".ppm"));
                Con(true, 0, 1); var voz = Mide();
                Con(true, 0, 0); var baja = Mide();
                uint e = GlMas.GetError();
                Di(e == 0, "nivel " + nivel + ": error de GL " + e);
                Di(quieto.claros > sin.claros * 1.15 && golpe.claros > quieto.claros * 1.15 && golpe.luz > quieto.luz && voz.luz > quieto.luz && Math.Abs(baja.claros - quieto.claros) < 3 + quieto.claros / 100,
                    "nivel " + nivel + ": puntos claros sin grandes " + sin.claros + ", quietas " + quieto.claros + ", en el golpe " + golpe.claros + ", con agudos " + voz.claros + ", al bajar " + baja.claros
                    + "; luz media " + F(sin.luz) + " / " + F(quieto.luz) + " / " + F(golpe.luz) + " / " + F(voz.luz));
                // el costo, alternando
                var t = new double[2];
                for (int ronda = 0; ronda < 6; ronda++)
                    for (int si = 0; si < 2; si++)
                    {
                        Con(si == 1, .3f, .3f); GL.Finish();
                        Stopwatch r = Stopwatch.StartNew();
                        for (int k = 0; k < 10; k++) Con(si == 1, .3f, .3f);
                        GL.Finish();
                        t[si] += r.Elapsed.TotalMilliseconds / 60;
                    }
                Di(true, "nivel " + nivel + ": el cuadro en esta maquina (sin tarjeta grafica de verdad) sin grandes " + F(t[0]) + " ms, con ellas " + F(t[1]) + " ms");
            }
            // con pocas nubes de dia y la noche sin luna: nadie elige (calma 1) y alguien elige (0,35)
            foreach (var (nombre, cuando, nubes) in new[] { ("dia", new DateTime(2026, 12, 24, 13, 0, 0), .35), ("noche", new DateTime(2027, 1, 8, 22, 0, 0), 0.0) })
            {
                Noche(cuando, W, H, nubes);
                double[] luz = new double[2]; int[] cl = new int[2];
                for (int z = 0; z < 2; z++)
                {
                    RocolaOsCn.Cuadro.Calma = z == 0 ? 1f : .35f; //calma
                    dado.Dt = .1f; for (int k = 0; k < 90; k++) { RocolaOsCnGrandes.Graves = RocolaOsCnGrandes.Agudos = 0; RocolaOsCnMotor.Cuadro(dado, 2, true); } dado.Dt = 0f;
                    (luz[z], cl[z]) = Mide(); if (carpeta != null) f.Captura(Path.Combine(carpeta, nombre + "-" + z + ".ppm"));
                }
                RocolaOsCn.Cuadro.Calma = 1f; //calma
                Di(luz[1] < luz[0] && cl[1] < cl[0] / 2 + 50, nombre + ": mientras alguien elige, luz media " + F(luz[0]) + " a " + F(luz[1]) + ", puntos claros " + cl[0] + " a " + cl[1]); //calma
            }
            RocolaOsCnGrandes.Encendido = true;
            RocolaOsCnMotor.Suelta();
            Di(GlMas.GetError() == 0, "al soltar, sin errores");
        }
    }
}
#endif
