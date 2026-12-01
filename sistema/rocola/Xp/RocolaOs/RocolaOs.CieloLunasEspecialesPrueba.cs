// ROCOLA OS (1-12-2026): LA PRUEBA DE LAS LUNAS ESPECIALES. `rocola-xp --prueba-lunas-especiales [CARPETA]`, sin tarjeta ni reloj: la tabla de eclipses, la
// sombra de la Tierra en el eclipse del 26-6-2029 (total) y en el del 12-1-2028 (casi nada), el tipo sangre de «Tus fechas», la distancia de la luna, el tamano,
// la luna dorada, lo forzado (ROCOLA_CIELO_LUNA_TIPO) y el horno con sombra. Con una carpeta guarda un PNG de cada luna sobre un fondo azul noche.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsCieloLunasEspecialesPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-lunas-especiales", Prueba); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static DateTime U(string s) { return DateTime.SpecifyKind(DateTime.Parse(s, CultureInfo.InvariantCulture), DateTimeKind.Utc); }
        private static string F(double v) { return v.ToString("0.000", CultureInfo.InvariantCulture); }
        private static RocolaOsLunaEsp Esp(DateTime utc, DateTime local, double alt, bool camino, RocolaOsFechasArchivo fe, string forzado)
        { return RocolaOsCieloLunaEsp.Calcula(utc, local, 0.5, 1.0, alt, camino, fe, forzado); }

        private static void Guarda(string carpeta, string nombre, RocolaOsLunaEsp e, double fase)
        {
            if (carpeta == null) return;
            Directory.CreateDirectory(carpeta);
            using (SKBitmap b = RocolaOsCieloLunaReal.Hornea(192, fase, e))
            using (SKBitmap fondo = new SKBitmap(232, 232)) using (SKCanvas cv = new SKCanvas(fondo))
            {
                cv.Clear(new SKColor(0x14, 0x1a, 0x40)); cv.DrawBitmap(b, 20, 20);
                using (SKImage im = SKImage.FromBitmap(fondo)) using (SKData dt = im.Encode(SKEncodedImageFormat.Png, 100))
                    File.WriteAllBytes(Path.Combine(carpeta, "luna-esp-" + nombre + ".png"), dt.ToArray());
            }
        }

        internal static int Prueba(string[] a)
        {
            string carpeta = a.Length > 0 ? a[0] : null;
            if (!RocolaOsCieloLunaReal.CargaMapas()) { Console.WriteLine("MAL   los mapas no cargan"); return 1; }
            // ---- la tabla ----
            RocolaOsCieloLunaEsp.Eclipse[] t = RocolaOsCieloLunaEsp.Tabla;
            int tot = t.Count(x => x.Total), par = t.Count(x => !x.Total);
            Console.WriteLine("      tabla: " + t.Length + " eclipses, " + tot + " totales y " + par + " parciales");
            Si("la tabla se lee entera (22 eclipses: los renglones de comentario no cuentan)", t.Length == 22 && tot + par == 22 && tot > 0 && par > 0);
            Si("la hora del maximo es TD - 73 s (2029-06-26 03:23:22 TD = 03:22:09 UT)", t.Any(x => x.MaxUt == U("2029-06-26T03:22:09")));
            // ---- el eclipse total del 26-6-2029 ----
            DateTime max = U("2029-06-26T03:22:09"), loc0 = max.AddHours(-6);
            RocolaOsLunaEsp antes = Esp(max.AddMinutes(-140), loc0.AddMinutes(-140), 30, true, null, "");
            RocolaOsLunaEsp medio = Esp(max.AddMinutes(-70), loc0.AddMinutes(-70), 30, true, null, "");
            RocolaOsLunaEsp enMax = Esp(max, loc0, 30, true, null, "");
            RocolaOsLunaEsp despues = Esp(max.AddMinutes(140), loc0.AddMinutes(140), 30, true, null, "");
            Console.WriteLine("      2029-06-26: -140 min sombra=" + antes.Sombra + "; -70 min cubierta " + F(medio.Cubierta) + " rojo " + F(medio.Rojo) + "; maximo cubierta " + F(enMax.Cubierta) + " rojo " + F(enMax.Rojo) + "; +140 min sombra=" + despues.Sombra);
            Si("26-6-2029: antes del parcial no hay sombra ni rojo", !antes.Sombra && antes.Rojo == 0f && antes.Llave == 0);
            Si("26-6-2029: a mitad del parcial la sombra cubre parte de la luna (y el rojo crece con ella)", medio.Sombra && medio.Cubierta > 0.05f && medio.Cubierta < 0.99f && medio.Rojo > 0f && medio.Rojo < 0.99f);
            Si("26-6-2029: en el maximo la fraccion cubierta es 1 y el rojo vale 1 (q de la clave por 1)", enMax.Cubierta == 1f && enMax.Rojo == 1f && enMax.Llave != 0);
            Si("26-6-2029: despues del parcial, nada", !despues.Sombra && despues.Rojo == 0f);
            // el rojo sube y baja suave: nunca salta de un minuto al siguiente mas de 0,2
            double salto = 0, ant = 0; int dentro = 0;
            for (int m = -130; m <= 130; m++)
            {
                RocolaOsLunaEsp e = Esp(max.AddMinutes(m), loc0.AddMinutes(m), 30, true, null, "");
                if (m > -130) salto = Math.Max(salto, Math.Abs(e.Rojo - ant));
                ant = e.Rojo; if (e.Rojo >= 0.999f) dentro++;
            }
            Console.WriteLine("      el rojo: salto mayor de un minuto al siguiente " + F(salto) + "; minutos con la luna entera en la sombra " + dentro + " (la tabla dice 102 de total)");
            Si("26-6-2029: el rojo sube y baja suave, y la totalidad dura lo que dice la tabla (102 min, a 12 min)", salto < 0.2 && Math.Abs(dentro - 102) <= 12);
            // ---- el eclipse parcial chico del 12-1-2028 (magnitud 0,066): nunca rojo ----
            DateTime max2 = U("2028-01-12T04:13:00"); bool hubo = false; double rojoMax = 0;
            for (int m = -120; m <= 120; m++) { RocolaOsLunaEsp e = Esp(max2.AddMinutes(m), max2.AddMinutes(m - 360), 30, true, null, ""); hubo |= e.Sombra; rojoMax = Math.Max(rojoMax, e.Rojo); }
            Console.WriteLine("      2028-01-12: la sombra toca=" + hubo + ", rojo mayor " + F(rojoMax));
            Si("12-1-2028 (magnitud 0,066): la sombra apenas toca y nunca hay rojo en lo demas", hubo && rojoMax == 0.0);
            // ---- «Tus fechas»: sangre ----
            RocolaOsFechasArchivo fe = RocolaOsFechasArchivo.Lee("# mis fechas\n15-03;sangre;\n");
            Si("el renglon «15-03;sangre;» vale (sin texto)", fe.Renglones.Length == 1 && fe.Renglones[0].Tipo == "sangre");
            DateTime n23 = new DateTime(2027, 3, 15, 23, 0, 0), n12 = new DateTime(2027, 3, 15, 12, 0, 0), n3 = new DateTime(2027, 3, 16, 3, 0, 0), n19 = new DateTime(2027, 3, 15, 19, 5, 0), n6 = new DateTime(2027, 3, 16, 7, 0, 0);
            Si("sangre: a las 23:00 de su dia hay luna de sangre entera", RocolaOsCieloLunaEsp.RampaSangre(n23, fe) == 1.0);
            Si("sangre: a las 12:00 de su dia no", RocolaOsCieloLunaEsp.RampaSangre(n12, fe) == 0.0);
            Si("sangre: a las 3:00 del dia siguiente si", RocolaOsCieloLunaEsp.RampaSangre(n3, fe) == 1.0);
            Si("sangre: a las 7:00 del dia siguiente no", RocolaOsCieloLunaEsp.RampaSangre(n6, fe) == 0.0);
            double r19 = RocolaOsCieloLunaEsp.RampaSangre(n19, fe);
            Si("sangre: a las 19:05 va entrando (a medias, 10 min de rampa: " + F(r19) + ")", Math.Abs(r19 - 0.5) < 0.01);
            RocolaOsLunaEsp s23 = Esp(n23.ToUniversalTime(), n23, 30, false, fe, ""), s12 = Esp(n12.ToUniversalTime(), n12, 30, false, fe, ""), s19 = Esp(n19.ToUniversalTime(), n19, 30, false, fe, "");
            Si("sangre: la luna se ve llena y roja de noche (rojo " + F(s23.Rojo) + "), de dia nada, y entrando va a medias (rojo " + F(s19.Rojo) + ")",
                s23.FaseFija && s23.Rojo == 1f && s23.Cubierta == 1f && s12.Rojo == 0f && !s12.FaseFija && s19.Rojo > 0f && s19.Rojo < 1f);
            // ---- la distancia de la luna ----
            double minP = 1e9, maxA = 0; DateTime cuando = default(DateTime);
            for (int h = 0; h < 72; h++) { double d = RocolaOsCieloLunaEsp.DistanciaKm(U("2025-11-04T12:00:00").AddHours(h)); if (d < minP) { minP = d; cuando = U("2025-11-04T12:00:00").AddHours(h); } }
            for (int h = 0; h < 96; h++) maxA = Math.Max(maxA, RocolaOsCieloLunaEsp.DistanciaKm(U("2025-10-19T12:00:00").AddHours(h)));
            Console.WriteLine("      distancia: perigee de nov 2025 " + minP.ToString("0", CultureInfo.InvariantCulture) + " km (" + cuando.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) + " UT; la de verdad ~356 900 el 5-11 a las 22 UT); apogeo de oct 2025 " + maxA.ToString("0", CultureInfo.InvariantCulture) + " km (la de verdad ~406 400)");
            Si("la distancia: el perigeo de noviembre de 2025 sale entre 355 500 y 359 500 km", minP > 355500 && minP < 359500);
            Si("la distancia: el apogeo de octubre de 2025 sale entre 404 500 y 407 000 km", maxA > 404500 && maxA < 407000);
            // ---- el tamano ----
            Si("el tamano: 357 000 km va al tope de 1,14; 405 500 al de 0,90; 384 400 es 1,00", RocolaOsCieloLunaEsp.EscalaDe(357000) == 1.14f && RocolaOsCieloLunaEsp.EscalaDe(405500) == 0.90f && Math.Abs(RocolaOsCieloLunaEsp.EscalaDe(384400) - 1f) < 1e-6f);
            float e1 = RocolaOsCieloLunaEsp.EscalaDe(370000), e2 = RocolaOsCieloLunaEsp.EscalaDe(400000);
            Si("el tamano: entre medias sigue la distancia (370 000 km: " + F(e1) + "; 400 000 km: " + F(e2) + ")", e1 > 1.0f && e1 < 1.14f && e2 < 1.0f && e2 > 0.9f);
            RocolaOsLunaEsp sp = RocolaOsCieloLunaEsp.Calcula(U("2025-11-05T22:00:00"), U("2025-11-05T16:00:00"), 0.5, 1.0, 30, true, null, "");
            RocolaOsLunaEsp nosp = RocolaOsCieloLunaEsp.Calcula(U("2025-11-05T22:00:00"), U("2025-11-05T16:00:00"), 0.5, 0.5, 30, true, null, "");
            Si("superluna: llena y a menos de 361 000 km si (escala " + F(sp.Escala) + "); a media luz no", sp.Super && sp.Escala > 1.1f && !nosp.Super);
            // ---- la luna dorada ----
            Si("la dorada: 0 grados 1,00; 6 grados 0,50; 20 grados 0,00", RocolaOsCieloLunaEsp.OroDe(0) == 1f && Math.Abs(RocolaOsCieloLunaEsp.OroDe(6) - 0.5f) < 1e-5f && RocolaOsCieloLunaEsp.OroDe(20) == 0f);
            Si("la dorada: solo con la luna en su camino real (sin el, Oro = 0)", Esp(max, loc0, 0, false, null, "").Oro == 0f && Esp(max, loc0, 0, true, null, "").Oro == 1f);
            // ---- lo forzado ----
            RocolaOsLunaEsp fs = Esp(max, loc0, 30, true, null, "sangre"), fp = Esp(max, loc0, 30, true, null, "parcial"), fu = Esp(max, loc0, 30, true, null, "super"), fd = Esp(max, loc0, 60, true, null, "dorada");
            Si("forzada «sangre»: totalidad (rojo 1, cubierta 1, luna llena)", fs.Rojo == 1f && fs.Cubierta == 1f && fs.FaseFija);
            Si("forzada «parcial»: media luna en la sombra, sin rojo (cubierta " + F(fp.Cubierta) + ")", fp.Rojo == 0f && fp.Cubierta > 0.1f && fp.Cubierta < 0.9f && fp.FaseFija);
            Si("forzada «super»: tamano 1,14, llena y con su halo grande", fu.Escala == 1.14f && fu.Super && fu.FaseFija);
            Si("forzada «dorada»: dorada entera aunque el sol no este bajo", fd.Oro == 1f);
            // ---- sin luna_real o con la clave apagada: nada ----
            RocolaOsCieloFoto sinReal = new RocolaOsCieloFoto(); sinReal.Cielo = true; sinReal.LunaReal = false;
            Si("con luna_real apagada no hay luna especial (el estado es null)", RocolaOsCieloLunaEsp.Calcula(sinReal) == null);
            Si("sin ROCOLA_OS y sin foto el tamano es el de siempre (x 1)", Form1.RocolaOsLunaEscala() == 1f && RocolaOsCieloLuna.RojoDeSangre == 0f);
            // ---- el horno con sombra ----
            byte[] sinS, conS, conS2, tot128;
            using (SKBitmap b = RocolaOsCieloLunaReal.Hornea(128, 0.5)) sinS = b.GetPixelSpan().ToArray();
            using (SKBitmap b = RocolaOsCieloLunaReal.Hornea(128, 0.5, medio)) conS = b.GetPixelSpan().ToArray();
            using (SKBitmap b = RocolaOsCieloLunaReal.Hornea(128, 0.5, medio)) conS2 = b.GetPixelSpan().ToArray();
            using (SKBitmap b = RocolaOsCieloLunaReal.Hornea(128, 0.5, enMax)) tot128 = b.GetPixelSpan().ToArray();
            Si("horno: dos horneadas con la misma sombra dan los mismos bytes, y con otra sombra otros", conS.SequenceEqual(conS2) && !conS.SequenceEqual(sinS));
            double rr = 0, gg = 0, bb = 0; int nn = 0;
            for (int i = 0; i < tot128.Length; i += 4) if (tot128[i + 3] > 200) { bb += tot128[i]; gg += tot128[i + 1]; rr += tot128[i + 2]; nn++; }
            Console.WriteLine("      luna de sangre entera: color medio (premultiplicado) " + (rr / nn).ToString("0") + "," + (gg / nn).ToString("0") + "," + (bb / nn).ToString("0"));
            Si("horno: en la totalidad la luna es cobriza (rojo > 2 x verde > 2 x azul)", nn > 3000 && rr > 2 * gg && gg > 1.2 * bb);
            bool premult = true;
            for (int i = 0; i < conS.Length; i += 4) if (conS[i] > conS[i + 3] || conS[i + 1] > conS[i + 3] || conS[i + 2] > conS[i + 3]) premult = false;
            Si("horno: ningun canal pasa del alfa con la sombra", premult);
            Guarda(carpeta, "normal", null, 0.5); Guarda(carpeta, "parcial-forzada", fp, 0.5); Guarda(carpeta, "sangre", fs, 0.5); Guarda(carpeta, "eclipse-medio", medio, 0.5);
            Console.WriteLine(bien + " BIEN, " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
