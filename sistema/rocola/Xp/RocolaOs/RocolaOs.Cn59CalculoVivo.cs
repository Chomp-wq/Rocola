// EL CIELO NUEVO DE LA 59, DE DONDE SALEN LOS DATOS (lo de cada cuadro en el hilo de la pantalla): la hora y el lugar de la foto del cielo, el clima de
// verdad ya suavizado, la escena, la musica (los mismos datos que mueven la aurora y las nebulosas) y la tormenta. Lo llama el motor:
// RocolaOsCn.Calcula(p, escena). Sin memoria nueva por cuadro (los astros solo al cambiar la foto, una vez por segundo).
using System;

namespace Rocola
{
    internal static partial class RocolaOsCn
    {
        private static readonly RocolaOsCnHilo hiloAire = new RocolaOsCnHilo();
        private static RocolaOsCieloFoto fotoVista;
        private static RocolaOsCnAstros astros; private static double lst, horaL, latL;
        private static bool saltoPendiente = true, primero = true;
        private static double hoLiso = -1, oscuroLiso, aguaLisa, vistoHa = -1, quietaHa, ultimoCu, ultimoLl;

        // LA CUENTA CONTINUA DE LAS NUBES Y EL AIRE desde la muestra del clima (los tipos de ROCOLA_CLIMA salen como los seis climas de la maqueta)
        private static double Tramo(double v, ReadOnlySpan<double> x, ReadOnlySpan<double> y)
        {
            if (!(v > x[0])) return y[0];
            for (int i = 1; i < x.Length; i++) if (v <= x[i]) return y[i - 1] + (y[i] - y[i - 1]) * (v - x[i - 1]) / (x[i] - x[i - 1]);
            return y[y.Length - 1];
        }
        internal static RocolaOsCnClima Clima(double bajas, double medias, double altas, double espesor, double desarrollo, double lluviaMm, double bruma, double viento, double tormenta)
        {
            RocolaOsCnClima C;
            double t = 1 - (1 - Lim(bajas)) * (1 - Lim(medias));       // lo tapado por debajo de los cirros
            double des = Lim(desarrollo), br = Lim(bruma);
            C.Ll = Tramo(lluviaMm, stackalloc double[] { 0, .2, .8, 2, 4 }, stackalloc double[] { 0, .2, .4, .55, 1 });
            double mojado = Math.Min(1, C.Ll / .55);
            C.Cu = Tramo(t, stackalloc double[] { 0, .035, .32, .88, 1 }, stackalloc double[] { .06, .17, .44, 1.28, 1.36 }) + .19 * mojado * (1 - des) * Su(.5, .9, t);
            double es = Tramo(t, stackalloc double[] { .4, .88, 1 }, stackalloc double[] { 0, .86, .92 });
            C.Es = Math.Max(Mez(es, .66, des * Su(.6, 1, t)), .7 * br);
            double gr = Tramo(t, stackalloc double[] { .035, .32, .88, 1 }, stackalloc double[] { 1.7, 2.0, 1.7, 1.75 }) + .45 * mojado * (1 - des) + .12 * Lim(espesor - .5, 0, .5);
            C.Gr = Mez(Mez(gr, 3.2, des), 1.2, br * br);
            double ci = Tramo(altas, stackalloc double[] { 0, .02, .14, .5, .8, 1 }, stackalloc double[] { .26, .30, .62, .8, .9, .95 });
            C.Ci = Math.Max(Math.Max(ci, .8 * Su(.4, .86, t) + .1 * des), .35 * br);
            C.Ne = Math.Max(Su(.3, 1, br), .16 * mojado * (1 - .25 * des));
            double ha = Math.Max(Tramo(t, stackalloc double[] { .035, .32, .88 }, stackalloc double[] { .8, 1.0, 1.6 }), Mez(.8, 4.5, br * br));
            C.Ha = Mez(ha, Math.Max(ha, 2.6), mojado);
            // el viento de verdad (a 12 km/h, el de cada clima de la maqueta)
            double base_ = Tramo(t, stackalloc double[] { .035, .32, .88 }, stackalloc double[] { 1.0, 1.4, 1.6 });
            base_ = Mez(Mez(base_, 2.6, mojado), 4.2, Lim(tormenta));
            base_ = Mez(base_, .4, br * br);
            C.Vi = base_ * Lim(.55 + .0375 * viento, .55, 3);
            return C;
        }

        // LA MUSICA (la esencia): las mismas ocho bandas ya suavizadas de la aurora y la misma medida de las nebulosas
        private static readonly RocolaOsNebulosasMusica musica = new RocolaOsNebulosasMusica();
        private static readonly float[] bandas = new float[8];
        private static double gp;
        private static readonly double[] col = new double[5 * 3];
        // un color 0xRRGGBB a todo su brillo (vivo() de la maqueta) en col[i]
        private static void Vivo(int i, uint argb)
        {
            double r = (argb >> 16) & 255, g = (argb >> 8) & 255, b = argb & 255, k = 235 / Math.Max(1, Math.Max(r, Math.Max(g, b)));
            col[i * 3] = Math.Min(1, r * k / 255); col[i * 3 + 1] = Math.Min(1, g * k / 255); col[i * 3 + 2] = Math.Min(1, b * k / 255);
        }
        private static void Mezcla(int d, int a, int b, double k) { for (int i = 0; i < 3; i++) col[d * 3 + i] = Mez(col[a * 3 + i], col[b * 3 + i], k); }

        // llena Cuadro.Musica y los dos gases; devuelve ritmo y latido. hay: si hay aurora; prendidas: nebulosas_musica; reac: nebulosas_reaccion
        internal static void Musica(bool hay, float reposo, bool suena, uint genero, uint portada, uint[] fecha, bool prendidas, int reac, double calma, double dia, double dt,
            float[] bs, out double ritmo, out double latido)
        {
            RocolaOsCnCuadro c = Cuadro;
            musica.Paso(hay ? bs : null, hay, reposo, dt);
            ritmo = latido = 0;
            RocolaOsCnPatron.Suena(suena ? musica.W : 0, dt);   // (la 67: mas limpio con musica; aqui, para que valga igual sin las nebulosas de la musica)
            if (!prendidas) { Array.Clear(c.Musica); Array.Clear(c.GasA); Array.Clear(c.GasB); gp = 0; return; }
            double w = suena ? Math.Max(musica.W, 0) : 0;   // cuanto es de la cancion y cuanto de la fecha (sin escalones)
            double fz = 0; if (hay) for (int i = 0; i < 8; i++) fz += Lim(bs[i]) / 8;
            gp = Math.Max(musica.Golpe, gp * Math.Exp(-dt * 7));
            double r = reac <= 0 ? .5 : reac == 1 ? .75 : 1, golpe = gp * r, rit = .45 + .75 * golpe;
            // los cinco colores de la maqueta: del genero y la portada con musica, los de la fecha sin ella (o los de XP si no es fiesta)
            Vivo(0, genero); Vivo(2, portada); Mezcla(1, 0, 2, .5); Mezcla(3, 2, 0, .35);
            for (int i = 0; i < 3; i++) col[4 * 3 + i] = Mez(col[i], 1, .12);
            double sinMusica = 1 - w;
            if (fecha != null && fecha.Length > 0 && sinMusica > 0)
            {
                Span<double> m = stackalloc double[15];
                col.AsSpan().CopyTo(m);
                for (int i = 0; i < 5; i++) Vivo(i, fecha[i % fecha.Length]);
                for (int i = 0; i < 15; i++) col[i] = Mez(m[i], col[i], sinMusica);
            }
            for (int i = 0; i < 3; i++)
            {
                int cs = i == 0 ? 0 : i + 1;
                double v = Mez(.25, hay ? Lim(bs[i * 3]) : .25, w);
                c.Musica[i * 4] = (float)(col[cs * 3] * v * rit); c.Musica[i * 4 + 1] = (float)(col[cs * 3 + 1] * v * rit); c.Musica[i * 4 + 2] = (float)(col[cs * 3 + 2] * v * rit);
                c.Musica[i * 4 + 3] = (float)(.16 + .34 * i);
            }
            double kg = calma;   // (N10: sin pisos, al 35 % de verdad)
            for (int i = 0; i < 3; i++) { c.GasA[i] = (float)Mez(col[1 * 3 + i], col[i], w); c.GasB[i] = (float)Mez(col[3 * 3 + i], col[2 * 3 + i], w); }
            c.GasA[3] = (float)(Mez(.30, .55 + .75 * fz * r + .55 * golpe, w) * kg);
            c.GasB[3] = (float)(Mez(.22, .45 + .7 * fz * r + 1.05 * golpe, w) * kg);
            ritmo = 1.15 * (.42 + .58 * (1 - dia)) * calma;
            c.GasA[3] *= (float)RocolaOsCnPatron.Gas; c.GasB[3] *= (float)RocolaOsCnPatron.Gas;
            latido = .55 * golpe * calma * w * RocolaOsCnPatron.Pulso;
        }

        // EL CUADRO (una vez por cuadro, en el hilo de la pantalla, despues de RocolaOsCielo.Cuadro)
        internal static void Calcula(GpuPanel p, in RocolaOsCieloEscena e) { CalculaCon(p, e, RocolaOsCielo.Foto); }
        internal static void CalculaCon(GpuPanel p, in RocolaOsCieloEscena e, RocolaOsCieloFoto f)
        {
            RocolaOsCnCuadro c = Cuadro;
            if (f == null || e.Ancho <= 0 || e.Alto <= 0) { Luz.Hay = false; c.Listo = false; return; }
            double dt = e.Dt;
            c.Salto = false;
            if (!ReferenceEquals(f, fotoVista))
            {
                if (fotoVista == null || f.Salto && !fotoVista.Salto || f.Salto) saltoPendiente = true;
                fotoVista = f; latL = f.Lat;
                astros = Astros(f.Utc, f.Lat, f.Lon);
                lst = Sideral(f.Utc, f.Lon);
                horaL = f.Local.TimeOfDay.TotalHours;
            }
            RocolaOsCieloReal.SiNadie(f, e.Ms, dt);
            RocolaOsCnClima C = Clima(RocolaOsCieloReal.Bajas, RocolaOsCieloReal.Medias, RocolaOsCieloReal.Altas, RocolaOsCieloReal.Espesor, RocolaOsCieloReal.Desarrollo,
                f.CL2 ? RocolaOsCieloReal.LluviaMm : 0, f.CL4 ? RocolaOsCieloReal.Bruma : 0, RocolaOsCieloReal.Viento, RocolaOsCieloReal.Tormenta);
            if (!f.DN6) { C.Cu = 0; C.Ci = 0; C.Es = 0; }
            if (Math.Abs(C.Cu - ultimoCu) > .25 || Math.Abs(C.Ll - ultimoLl) > .25) saltoPendiente = true;
            ultimoCu = C.Cu; ultimoLl = C.Ll;

            // las bovedas: se piden cuando el sol o la luna se movieron, o cambio la bruma
            RocolaOsCnJuego antes;
            if (hiloAire.Recoge(out antes))
            {
                RocolaOsCnJuego s = hiloAire.Ahora;
                if (antes == null || antes.Bruma != s.Bruma || antes.AlS != s.AlS) { c.BovedaVer[0]++; c.BovedaVer[1]++; }
                if (antes == null || antes.Bruma != s.Bruma || antes.AlL != s.AlL) { c.BovedaVer[2]++; c.BovedaVer[3]++; }
                c.Boveda[0] = s.SA; c.Boveda[1] = s.SB; c.Boveda[2] = s.LA; c.Boveda[3] = s.LB;
                if (saltoPendiente) { c.Salto = true; saltoPendiente = false; }
            }
            if (Math.Abs(C.Ha - vistoHa) > .002) { vistoHa = C.Ha; quietaHa = 0; } else quietaHa += dt;
            RocolaOsCnJuego j = hiloAire.Ahora;
            if (!hiloAire.Ocupado)
            {
                double haze = j == null ? C.Ha : j.Bruma;
                if (j != null && (Math.Abs(C.Ha - haze) > .3 || quietaHa > 2 && Math.Abs(C.Ha - haze) > .03)) haze = C.Ha;
                if (j == null || haze != j.Bruma || Math.Abs(astros.AlSol - j.AlS) > RocolaOsCnHilo.PasoSol(astros.AlSol) || Math.Abs(astros.AlLuna - j.AlL) > .004) hiloAire.Pide(astros.AlSol, astros.AlLuna, haze);
                else if (saltoPendiente) { c.Salto = true; saltoPendiente = false; }
            }
            j = hiloAire.Ahora;
            if (j == null) { Luz.Hay = false; c.Listo = false; return; }
            c.SinSol = j.AlS <= RocolaOsCnAire.SinSol;

            // la escena: el horizonte, cuanto se oscurece y el agua, sin golpes (0,4 s)
            double ho = Lim(e.Horizonte / e.Alto - .012);
            double tono = e.Modo == 4 ? .40 : e.Modo == 3 ? .22 : .176;   // (la tabla de la maqueta: atraccion, disco, pared y buscador)
            tono = Mez(tono, .10, Lim(e.Reposo));
            double agua = e.Modo == 4 || e.Reposo > .5f ? 1 : -1;
            double kl = primero ? 1 : 1 - Math.Exp(-dt / .13);
            if (hoLiso < 0) hoLiso = ho;
            hoLiso += (ho - hoLiso) * kl; oscuroLiso += (tono - oscuroLiso) * kl; aguaLisa = agua;

            // la musica
            bool hay = false; float reposo = 1; uint genero = 0xFF8C78FF, portada = 0xFF8C78FF; bool suena = false;
            if (p != null)
            {
                hay = p.RocolaOsNebAudio(bandas, out reposo); genero = p.NebColor; portada = p.NebColor2;
                Form1 r = RocolaOs.LaRocola; suena = r != null && r.RocolaOsFiestaSuena();
            }
            uint[] fecha = f.FI1 && f.Hoy.Fiestas.Length > 0 ? f.Hoy.Fiestas[0].Colores : null;
            double ritmo, latido;
            Musica(hay, reposo, suena, genero, portada, fecha, RocolaOsNebulosas.Toma, RocolaOsNebulosas.Reaccion, e.Calma, RocolaOsCnAire.Su(-7, 9, astros.AlSol / G), dt, bandas, out ritmo, out latido);
            RocolaOsCnGrandes.Musica(musica.Golpe, bandas, hay, suena, genero, portada, e.Calma, dt);

            // la tormenta: el mismo momento que las gotas y los discos (RocolaOs.CieloLluvia.cs)
            float fuerte = f.ClimaReal ? RocolaOsCieloReal.Tormenta : RocolaOsCieloClimaVista.Tormenta;
            float rx = 0, ry = 0;
            float rayo = f.CL3 && f.ClimaSabido ? RocolaOsCieloNubesRelampago.PasoCn(e.Ms / 1000.0, fuerte, e.Calma, (float)(1 - hoLiso), out rx, out ry) : RocolaOsCieloNubesRelampago.QuitaCn();

            double soplo = 0;
            if (RocolaOsCieloReal.Rafaga > RocolaOsCieloReal.Viento) soplo = RocolaOsCieloReal.Soplo(e.Ms / 1000.0) * Lim((RocolaOsCieloReal.Rafaga - RocolaOsCieloReal.Viento) / Math.Max(4f, RocolaOsCieloReal.Viento));
            var x = new RocolaOsCnEntrada
            {
                A = astros, Lst = lst, Hora = horaL, Lat = latL, T = e.Ms / 1000.0, Dt = dt, Ho = hoLiso, Oscuro = oscuroLiso, Agua = aguaLisa,
                DirX = RocolaOsCieloReal.DirX, Soplo = soplo, Ancho = e.Ancho, Alto = e.Alto, C = C, Rayo = rayo, RayoX = rx, RayoY = ry, Ritmo = ritmo, Latido = latido,
                SinLuna = (p != null && !p.LunaDelCielo) || astros.Fase < Form1.LunaMinima,
                Eclipse = f.Esp != null ? f.Esp.Cubierta : 0,
            };
            Haz(x, j, c, ref Luz);
            c.LunaTapa *= Form1.RocolaOsLunaEscala();
            c.Calma = RocolaOsCielo.CalmaDe(e.Calma);
            c.Listo = true; primero = false;
        }
    }
}
