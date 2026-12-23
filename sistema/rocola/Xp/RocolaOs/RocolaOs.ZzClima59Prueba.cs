// LA ORDEN DE PRUEBA DEL CLIMA DE VERDAD DE LA 59 (Zz: despues de todo): las respuestas de Open-Meteo (una con todo, una vieja sin los campos nuevos y una rota),
// METAR de varios cielos, la continuidad en 3 horas, el cambio de 359 a 1 grados, la caducidad, rocola_clima.txt y la lluvia continua. Sin red.
//   rocola-xp --prueba-clima59
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Rocola
{
    internal static class RocolaOsZzClima59Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-clima59", Prueba); }

        private static int malas;
        private static void Si(string que, bool bien) { Console.WriteLine((bien ? "BIEN  " : "MAL   ") + que); if (!bien) malas++; }
        private static readonly DateTime Ahora = new DateTime(2026, 9, 10, 20, 0, 0, DateTimeKind.Utc);
        private static string N(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        // una respuesta de Open-Meteo como la de verdad: «actual» y 34 pasos de 15 minutos desde hora y media atras; por paso, lo que de f(campo, paso)
        private static string Respuesta(Func<int, int, double> f, bool nuevos)
        {
            string[] n = RocolaOsCieloSerie.Nombres;
            StringBuilder sb = new StringBuilder("{\"current\":{\"time\":" + RocolaOsCieloSerie.Unix(Ahora) + ",\"precipitation\":0,\"rain\":0,\"showers\":0,\"temperature_2m\":22,\"is_day\":1,\"wind_speed_10m\":10,\"wind_direction_10m\":200");
            for (int k = 0; k < n.Length - 1; k++)
                if (nuevos || k == RocolaOsCieloSerie.Codigo || k == RocolaOsCieloSerie.Total || k == RocolaOsCieloSerie.Vis) sb.Append(",\"").Append(n[k]).Append("\":").Append(N(f(k, 6)));
            sb.Append('}');
            if (nuevos)
            {
                sb.Append(",\"minutely_15\":{\"time\":[");
                for (int i = 0; i < 34; i++) sb.Append(i > 0 ? "," : "").Append(RocolaOsCieloSerie.Unix(Ahora) + (i - 6) * 900);
                sb.Append(']');
                for (int k = 0; k < n.Length; k++)
                {
                    sb.Append(",\"").Append(n[k]).Append("\":[");
                    for (int i = 0; i < 34; i++) sb.Append(i > 0 ? "," : "").Append(N(f(k, i)));
                    sb.Append(']');
                }
                sb.Append('}');
            }
            return sb.Append('}').ToString();
        }
        private static double Base(int k, int i)
        {
            switch (k)
            {
                case RocolaOsCieloSerie.Codigo: return 2; case RocolaOsCieloSerie.Total: return 40; case RocolaOsCieloSerie.Bajas: return 30; case RocolaOsCieloSerie.Medias: return 10;
                case RocolaOsCieloSerie.Altas: return 20; case RocolaOsCieloSerie.Vis: return 25000; case RocolaOsCieloSerie.Viento: return 15; case RocolaOsCieloSerie.Dir: return 200;
                case RocolaOsCieloSerie.Rafaga: return 25; case RocolaOsCieloSerie.Humedad: return 50; case RocolaOsCieloSerie.V10: return 10; default: return 0;
            }
        }
        private static RocolaOsClima Om(string json) { using (JsonDocument d = JsonDocument.Parse(json)) return RocolaOsClima.DeOpenMeteo(d.RootElement, Ahora); }
        private static RocolaOsMetarObs Metar(string clouds, string extra, DateTime cuando)
        {
            string j = "{\"icaoId\":\"MMGL\",\"obsTime\":" + RocolaOsCieloSerie.Unix(cuando) + ",\"lat\":20.52,\"lon\":-103.31,\"temp\":20,\"wspd\":5,\"wdir\":210,\"visib\":7,\"clouds\":" + clouds + extra + "}";
            using (JsonDocument d = JsonDocument.Parse(j)) return RocolaOsMetar.Lee(d.RootElement);
        }
        private static RocolaOsCieloMuestra Con(string clouds, string extra, RocolaOsClima om)
        {
            return RocolaOsCieloMuestra.De(Metar(clouds, extra, Ahora).AClima(om, Ahora, 12f), Ahora);
        }
        private static bool Cerca(float a, float b) { return Math.Abs(a - b) < 0.02f; }

        private static double Area(bool nieve, float cuanta, double dt, float largo, float vel, float alfa, float soplo)
        {
            double suma = 0;
            for (int q = 0; q < 200; q++)
            {
                int t = RocolaOsCieloLluvia.Arma(1280, 884f, 1024f, nieve ? 0f : cuanta, nieve ? cuanta : 0f, -1f, 12f, 1f, 0f, 0.137, largo, vel, alfa, soplo);
                Tarjeta.Vtx[] v = RocolaOsCieloLluvia.Malla;
                for (int i = 0; i < t * 3; i += 3) suma += Math.Abs((v[i + 1].X - v[i].X) * (v[i + 2].Y - v[i].Y) - (v[i + 2].X - v[i].X) * (v[i + 1].Y - v[i].Y)) * 0.5;
            }
            return suma / 200 / 1e6;
        }

        internal static int Prueba(string[] a)
        {
            // ---- las respuestas ----
            RocolaOsClima todo = Om(Respuesta((k, i) => Base(k, i), true));
            RocolaOsCieloMuestra m = RocolaOsCieloMuestra.De(todo, Ahora);
            Si("con todo: 35 pasos o menos, capas 30/10/20, viento de 80 m 15, rafaga 25: " + RocolaOsCieloDatos.Describe(m),
                todo.Serie != null && todo.Serie.T.Length == 34 && Cerca(m.Bajas, 0.3f) && Cerca(m.Medias, 0.1f) && Cerca(m.Altas, 0.2f) && Cerca(m.Total, 0.4f) && m.Viento == 15f && m.Rafaga == 25f && m.Direccion == 200f && m.Bruma < 0.01f && m.Tormenta == 0f);
            RocolaOsClima viejo = Om(Respuesta((k, i) => Base(k, i), false));
            RocolaOsCieloMuestra mv = RocolaOsCieloMuestra.De(viejo, Ahora);
            Si("la respuesta vieja (sin capas): sin serie y los numeros de su tipo, como antes", viejo.Serie == null && viejo.Tipo == RocolaOsClimaTipo.PocoNublado && Cerca(mv.Total, 0.4f) && Cerca(mv.Bajas, 0.32f));
            Si("respuestas rotas: nada (ni caida)", Om("{}") == null && Om("{\"current\":5}") == null && Om("[1]") == null);
            RocolaOsClima rara = Om("{\"current\":{\"weather_code\":3,\"cloud_cover_low\":null},\"minutely_15\":{\"time\":[\"x\",null],\"cloud_cover_low\":[1]}}");
            Si("una serie rota no estorba", rara != null && RocolaOsCieloMuestra.De(rara, Ahora).Total >= 0f);
            // la lluvia de 15 minutos, por 4; con mucha energia en el aire y lluvia, tormenta posible
            RocolaOsClima llueve = Om(Respuesta((k, i) => k == RocolaOsCieloSerie.Mm ? 1.5 : k == RocolaOsCieloSerie.Cape ? 2000 : k == RocolaOsCieloSerie.Codigo ? 63 : k == RocolaOsCieloSerie.Bajas ? 100 : Base(k, i), true));
            RocolaOsCieloMuestra ml = RocolaOsCieloMuestra.De(llueve, Ahora);
            Si("1,5 mm en 15 min = 6 mm/h; cape 2000: tormenta posible (0,45), nube gruesa y crecida: " + RocolaOsCieloDatos.Describe(ml), Cerca(ml.LluviaMm, 6f) && Cerca(ml.Tormenta, 0.45f) && ml.Espesor > 0.6f && ml.Desarrollo > 0.9f);
            // la serie se interpola
            RocolaOsClima sube = Om(Respuesta((k, i) => k == RocolaOsCieloSerie.Bajas ? i * 3 : k == RocolaOsCieloSerie.Dir ? (i <= 6 ? 359 : 1) : Base(k, i), true));
            float b6 = RocolaOsCieloMuestra.De(sube, Ahora).Bajas, b7 = RocolaOsCieloMuestra.De(sube, Ahora.AddMinutes(15)).Bajas, bm = RocolaOsCieloMuestra.De(sube, Ahora.AddMinutes(7.5)).Bajas;
            Si("entre dos pasos de 15 minutos, a la mitad: " + N(b6) + " " + N(bm) + " " + N(b7), Cerca(b6, 0.18f) && Cerca(bm, 0.195f) && Cerca(b7, 0.21f));
            float dd = RocolaOsCieloMuestra.De(sube, Ahora.AddMinutes(7.5)).Direccion;
            Si("de 359 a 1 grados pasa por 0, no por 180: " + N(dd), dd < 1.5f || dd > 358.5f);

            // sin codigo o sin visibilidad en los pasos valen los del tiempo de ahora (antes, cielo limpio: la neblina sin bruma y la tormenta sin relampagos)
            Func<int, bool, RocolaOsClima> sinDatos = (ahora, sin) =>
            {
                string j = Respuesta((k, i) => k == RocolaOsCieloSerie.Codigo ? ahora : Base(k, i), true);
                if (!sin) return Om(j);
                int p = j.IndexOf("\"minutely_15\"", StringComparison.Ordinal);
                string cola = j.Substring(p);
                foreach (int k in new[] { RocolaOsCieloSerie.Codigo, RocolaOsCieloSerie.Vis })
                    cola = System.Text.RegularExpressions.Regex.Replace(cola, "\"" + RocolaOsCieloSerie.Nombres[k] + "\":\\[[^\\]]*\\]", "\"" + RocolaOsCieloSerie.Nombres[k] + "\":[" + string.Join(",", System.Linq.Enumerable.Repeat("null", 34)) + "]");
                return Om(j.Substring(0, p) + cola);
            };
            RocolaOsCieloMuestra neb = RocolaOsCieloMuestra.De(sinDatos(45, true), Ahora), tor = RocolaOsCieloMuestra.De(sinDatos(95, true), Ahora);
            Si("sin codigo ni visibilidad en los pasos, con neblina ahora: hay bruma (" + N(neb.Bruma) + "); con tormenta ahora: tormenta " + N(tor.Tormenta), neb.Bruma > 0f && tor.Tormenta > 0.99f && tor.Desarrollo > 0.99f);
            Si("con todos los datos la cuenta no cambia (neblina 0,6 y tormenta 1 de su codigo)", Cerca(RocolaOsCieloMuestra.De(sinDatos(45, false), Ahora).Bruma, 0.6f) && Cerca(RocolaOsCieloMuestra.De(sinDatos(95, false), Ahora).Tormenta, 1f));

            // «El cielo sigue el clima de verdad» (clima_real) no le quita los datos al estilo «Nuevo» (cielo_nuevo), que pinta con ellos
            if (RocolaOs.Activo)
            {
                string cr = RocolaOs.Ajuste(RocolaOsCieloReal.Clave), cn = RocolaOs.Ajuste(RocolaOsCn.Clave);
                RocolaOs.PonAjuste(RocolaOsCieloReal.Clave, "0"); RocolaOs.PonAjuste(RocolaOsCn.Clave, "1");
                bool conNuevo = RocolaOsCieloReal.Pedida && RocolaOsMetar.Vigencia == RocolaOsMetar.RealMin;
                RocolaOs.PonAjuste(RocolaOsCn.Clave, "0");
                Si("clima_real=0: con el cielo nuevo se piden las capas igual; con el anterior no", conNuevo && !RocolaOsCieloReal.Pedida && RocolaOsMetar.Vigencia == RocolaOsMetar.FrescoMin);
                RocolaOs.PonAjuste(RocolaOsCieloReal.Clave, cr ?? "1"); RocolaOs.PonAjuste(RocolaOsCn.Clave, cn ?? "1");
            }
            else Console.WriteLine("(sin ROCOLA_OS=1 no se mira lo de clima_real con el cielo nuevo)");

            // ---- los METAR ----
            RocolaOsCieloMuestra few = Con("[{\"cover\":\"FEW\",\"base\":2500}]", "", todo), sct = Con("[{\"cover\":\"SCT\",\"base\":8000}]", "", todo);
            RocolaOsCieloMuestra bkn = Con("[{\"cover\":\"BKN\",\"base\":3000}]", "", todo), ovc = Con("[{\"cover\":\"OVC\",\"base\":1500}]", "", todo);
            Si("FEW a 2500 pies (observador): bajas 19 y sin medias; las altas, del pronostico", Cerca(few.Bajas, 0.19f) && few.Medias < 0.01f && Cerca(few.Altas, 0.2f));
            Si("SCT a 8000 pies (2,4 km): va a las medias (44) y las bajas quedan en 0: " + RocolaOsCieloDatos.Describe(sct), Cerca(sct.Medias, 0.44f) && sct.Bajas < 0.01f);
            Si("BKN 75, OVC 100; mas tapado, mas gruesa: " + N(few.Espesor) + " " + N(bkn.Espesor) + " " + N(ovc.Espesor), Cerca(bkn.Bajas, 0.75f) && Cerca(ovc.Bajas, 1f) && Cerca(ovc.Total, 1f) && few.Espesor < bkn.Espesor && bkn.Espesor < ovc.Espesor);
            RocolaOsCieloMuestra cb = Con("[{\"cover\":\"SCT\",\"base\":3000}]", ",\"rawOb\":\"MMGL 101945Z 21005KT 7SM SCT030CB 20/15 A3000\"", todo);
            RocolaOsCieloMuestra ts = Con("[{\"cover\":\"BKN\",\"base\":3000,\"type\":\"CB\"}]", ",\"wxString\":\"+TSRA\"", todo);
            RocolaOsCieloMuestra vc = Con("[{\"cover\":\"SCT\",\"base\":3000}]", ",\"wxString\":\"VCTS\"", todo);
            Si("CB: torres y tormenta a medias; TS: tormenta; VCTS: a medias y sin lluvia", cb.Desarrollo > 0.99f && Cerca(cb.Tormenta, 0.5f) && ts.Tormenta > 0.99f && ts.LluviaMm > 5f && Cerca(vc.Tormenta, 0.5f) && vc.LluviaMm == 0f);
            RocolaOsCieloMuestra hz = Con("[{\"cover\":\"SCT\",\"base\":8000}]", ",\"rawOb\":\"MMGL 101945Z 28007KT 7SM SCT080 18/13 A3014 RMK 8/080 HZY\"", todo);
            RocolaOsCieloMuestra br = Con("[]", ",\"wxString\":\"BR\"", todo);
            Si("la bruma se ve aunque la visibilidad sea buena: HZY " + N(hz.Bruma) + ", BR " + N(br.Bruma), hz.Bruma >= 0.35f && br.Bruma >= 0.4f);
            RocolaOsClima conCirros = Om(Respuesta((k, i) => k == RocolaOsCieloSerie.Altas ? 80 : k == RocolaOsCieloSerie.Bajas ? 50 : Base(k, i), true));
            RocolaOsCieloMuestra cav = Con("[]", ",\"cover\":\"CAVOK\"", conCirros), auto = Con("[{\"cover\":\"CLR\"}]", ",\"rawOb\":\"KDEN 101953Z AUTO 20012KT 10SM CLR\"", conCirros);
            Si("CAVOK y el automatico (CLR) quitan las bajas pero no los cirros del pronostico", cav.Bajas < 0.01f && Cerca(cav.Altas, 0.8f) && auto.Bajas < 0.01f && Cerca(auto.Altas, 0.8f) && cav.Total > 0.3f);
            // lo observado pesa entero 70 min y a los 120 ya no
            RocolaOsClima obs = Metar("[{\"cover\":\"OVC\",\"base\":1500}]", "", Ahora).AClima(todo, Ahora, 12f);
            float o0 = RocolaOsCieloMuestra.De(obs, Ahora).Bajas, o95 = RocolaOsCieloMuestra.De(obs, Ahora.AddMinutes(95)).Bajas, o121 = RocolaOsCieloMuestra.De(obs, Ahora.AddMinutes(121)).Bajas;
            Si("el peso de lo observado baja: 0 min " + N(o0) + ", 95 min " + N(o95) + ", 121 min " + N(o121), Cerca(o0, 1f) && Cerca(o95, 0.65f) && Cerca(o121, 0.3f));

            // ---- continuidad: 3 horas en pasos de 5 s (pronostico cambiante y lo observado) ----
            RocolaOsClima var = Om(Respuesta((k, i) => k == RocolaOsCieloSerie.Bajas ? (i % 2 == 0 ? 10 : 90) : k == RocolaOsCieloSerie.Mm ? (i % 3 == 0 ? 2 : 0) : k == RocolaOsCieloSerie.Dir ? (i * 100) % 360
                : k == RocolaOsCieloSerie.Vis ? (i % 2 == 0 ? 800 : 24000) : k == RocolaOsCieloSerie.Codigo ? 2 : Base(k, i), true));
            RocolaOsClima varObs = Metar("[{\"cover\":\"BKN\",\"base\":1500}]", ",\"wxString\":\"RA\"", Ahora).AClima(var, Ahora, 12f);
            float peor = 0f, peorDir = 0f; RocolaOsCieloMuestra antes = null;
            for (int s = 0; s <= 3 * 3600; s += 5)
            {
                RocolaOsCieloMuestra x = RocolaOsCieloMuestra.De(varObs, Ahora.AddSeconds(s));
                if (antes != null)
                {
                    foreach (float d in new[] { x.Bajas - antes.Bajas, x.Medias - antes.Medias, x.Altas - antes.Altas, x.Total - antes.Total, x.Espesor - antes.Espesor, x.Bruma - antes.Bruma,
                        x.Tormenta - antes.Tormenta, x.Desarrollo - antes.Desarrollo, (x.LluviaMm - antes.LluviaMm) / 10f, (x.Rafaga - antes.Rafaga) / 50f })
                        peor = Math.Max(peor, Math.Abs(d));
                    peorDir = Math.Max(peorDir, Math.Abs(RocolaOsCieloSerie.Corto(x.Direccion - antes.Direccion)));
                }
                antes = x;
            }
            Si("3 h cada 5 s: el mayor salto " + N(peor) + " (de 1) y " + N(peorDir) + " grados", peor < 0.03f && peorDir < 2f);

            // ---- la caducidad y el archivo ----
            Si("vale 3 horas", todo.Vigente(Ahora.AddHours(2.9)) && !todo.Vigente(Ahora.AddHours(3.1)));
            string texto = obs.Texto(20.62, -103.24);
            RocolaOsClima leido = RocolaOsClima.DeTexto(texto);
            RocolaOsCieloMuestra l1 = RocolaOsCieloMuestra.De(obs, Ahora.AddMinutes(20)), l2 = leido == null ? null : RocolaOsCieloMuestra.De(leido, Ahora.AddMinutes(20));
            Si("rocola_clima.txt ida y vuelta (" + texto.Length + " letras): el mismo cielo", l2 != null && texto.Length < 4000 && Cerca(l1.Bajas, l2.Bajas) && Cerca(l1.Altas, l2.Altas) && Cerca(l1.Espesor, l2.Espesor) && Cerca(l1.Rafaga, l2.Rafaga));
            RocolaOsClima ant = RocolaOsClima.DeTexto("medida=2026-09-10T20:00:00Z\ncodigo=3\nnubes=90\nlluvia=0\nviento=8\ndireccion=100\nlat=20.62\nlon=-103.24\n");
            Si("el archivo de antes se sigue leyendo", ant != null && ant.Serie == null && ant.Obs == null && RocolaOsCieloMuestra.De(ant, Ahora).Total > 0.85f);
            RocolaOsClima mal = RocolaOsClima.DeTexto(texto + "s=xx,1\nobs=a\n");
            Si("renglones rotos: se saltan", mal != null);

            // ---- forzar y las muestras de «Ver como se veria» ----
            RocolaOsCieloMuestra fz = RocolaOsCieloMuestra.Encima(RocolaOsCieloMuestra.SinSaber, "bajas=0.4;medias=0;altas=0.2;espesor=0.1;viento=12;rafaga=20;direccion=-90;roto;x=1");
            Si("ROCOLA_CIELO_REAL: " + RocolaOsCieloDatos.Describe(fz), Cerca(fz.Bajas, 0.4f) && Cerca(fz.Total, 0.46f) && fz.Rafaga == 20f && fz.Direccion == 270f && fz.Sabida);
            RocolaOsCieloMuestra claro = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar("claro")), oscuro = RocolaOsCieloMuestra.De(RocolaOsClima.Forzar("oscuro"));
            Si("nublado claro y oscuro no se ven igual", claro.Espesor < 0.2f && oscuro.Espesor > 0.7f && claro.Altas > 0.9f && oscuro.Bajas > 0.9f && RocolaOsClima.Forzar("pocas") != null && RocolaOsClima.Forzar("medio") != null);

            // ---- la clave con el estilo «Nuevo»: cuenta solo si el nuevo de verdad anda ----
            string antesReal = RocolaOs.Ajuste(RocolaOsCieloReal.Clave), antesCn = RocolaOs.Ajuste(RocolaOsCn.Clave); bool caido = RocolaOsCn.Caido;
            RocolaOs.PonAjuste(RocolaOsCieloReal.Clave, "0"); RocolaOs.PonAjuste(RocolaOsCn.Clave, "1"); RocolaOsCn.Caido = false;
            bool valeConNuevo = RocolaOsCieloReal.Pedida;
            RocolaOsCn.Caido = true;
            Si("clima_real=0: con el nuevo andando vale igual; si el nuevo se cayo, apagarla quita el clima de verdad", valeConNuevo && !RocolaOsCieloReal.Pedida);
            RocolaOsCn.Caido = caido; RocolaOs.PonAjuste(RocolaOsCieloReal.Clave, antesReal); RocolaOs.PonAjuste(RocolaOsCn.Clave, antesCn);

            // ---- la lluvia continua ----
            bool sigue = true; float ant2 = 0f;
            for (float mm = 0f; mm <= 30f; mm += 0.05f) { float c = RocolaOsCieloAgua.CuantaLluvia(mm); if (c < ant2 || c - ant2 > 0.08f) sigue = false; ant2 = c; }
            Si("las rayas crecen con los mm sin escalones y acaban en 1", sigue && ant2 == 1f);
            Si("nunca mas rayas que las del tipo de la 58: llovizna 0,3; lluvia de 2 mm 0,61; aguacero 1; tormenta 0,9", RocolaOsCieloAgua.CuantaLluvia(0.3f) <= 0.3f && RocolaOsCieloAgua.CuantaLluvia(2f) <= 0.61f && RocolaOsCieloAgua.CuantaLluvia(8f) <= 1f && RocolaOsCieloAgua.CuantaLluvia(10f) <= 0.9f);
            double ini = -1, ult = -1; bool bien = true; int veces = 0;
            for (double s = 0; s < 3600; s += 0.05)
            {
                bool va = RocolaOsCieloReal.Soplo(s) > 0f;
                if (va && ini < 0) { ini = s; if (ult >= 0 && (ini - ult < 9.9 || ini - ult > 25.1)) bien = false; ult = ini; veces++; }
                if (!va && ini >= 0) { if (s - ini < 1.8 || s - ini > 4.1) bien = false; ini = -1; }
            }
            Si("las rafagas: cada 10 a 25 s y de 2 a 4 s (" + veces + " en una hora)", bien && veces > 150);

            // ---- lo que encontro la revision ----
            // al acabar «Ver como se veria» deja de llover en segundos (60 cuadros por segundo)
            RocolaOsCieloReal.Reinicia();
            RocolaOsCieloFoto despejado = new RocolaOsCieloFoto { ClimaSabido = true, Clima = viejo, Real = new RocolaOsCieloMuestra { Sabida = true } };
            RocolaOsCieloFoto tormenta = new RocolaOsCieloFoto { VerComo = true, Real = new RocolaOsCieloMuestra { Sabida = true, LluviaMm = 10f } };
            RocolaOsCieloFoto salta = new RocolaOsCieloFoto { Salto = true, ClimaSabido = true, Clima = viejo, Real = despejado.Real };
            void Corre(RocolaOsCieloFoto ft, double seg) { for (int i = 0; i < (int)(seg * 60); i++) RocolaOsCieloReal.Actualiza(ft, 1f / 60f); }
            Corre(despejado, 30); Corre(tormenta, 30);
            float llovia = RocolaOsCieloReal.LluviaMm;
            Corre(salta, 1); Corre(despejado, 9);
            Si("10 s despues de quitar «tormenta»: de " + N(llovia) + " a " + N(RocolaOsCieloReal.LluviaMm) + " mm/h", llovia > 9.9f && RocolaOsCieloReal.LluviaMm < 0.02f);
            // el clima guardado llega despues del primer cuadro: entra en segundos
            RocolaOsCieloReal.Reinicia();
            RocolaOsCieloFoto sinSaber = new RocolaOsCieloFoto(), agua = new RocolaOsCieloFoto { ClimaSabido = true, Clima = viejo, Real = new RocolaOsCieloMuestra { Sabida = true, LluviaMm = 8f } };
            Corre(sinSaber, 1); Corre(agua, 10);
            Si("el clima guardado tras un primer cuadro sin saber: " + N(RocolaOsCieloReal.LluviaMm) + " mm/h a los 10 s", RocolaOsCieloReal.LluviaMm > 7.9f);
            Corre(agua, 5); Corre(despejado, 1);
            Si("y despues el clima de verdad sigue cambiando despacio: " + N(RocolaOsCieloReal.LluviaMm), RocolaOsCieloReal.LluviaMm > 7.8f);
            // la inclinacion de la lluvia al cruzar el sur y el norte
            foreach (var (de, hasta) in new[] { (170f, 200f), (10f, 340f) })
            {
                RocolaOsCieloReal.Reinicia();
                RocolaOsCieloFoto v1 = new RocolaOsCieloFoto { ClimaSabido = true, Clima = viejo, Real = new RocolaOsCieloMuestra { Sabida = true, LluviaMm = 5f, Viento = 25f, Rafaga = 25f, Direccion = de } };
                RocolaOsCieloFoto v2 = new RocolaOsCieloFoto { ClimaSabido = true, Clima = viejo, Real = v1.Real.Copia() }; v2.Real.Direccion = hasta;
                Corre(v1, 20);
                float ant3 = RocolaOsCieloReal.DirX, salto = 0f, x0 = ant3;
                for (int i = 0; i < 300 * 60; i++) { RocolaOsCieloReal.Actualiza(v2, 1f / 60f); salto = Math.Max(salto, Math.Abs(RocolaOsCieloReal.DirX - ant3)); ant3 = RocolaOsCieloReal.DirX; }
                Si("viento de " + N(de) + " a " + N(hasta) + " grados: la inclinacion va de " + N(x0) + " a " + N(ant3) + " sin saltos (el mayor por cuadro " + salto.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + ")", x0 * ant3 < 0f && salto < 0.01f);
            }
            // el reporte nuevo entra de a poco: cerrado cada hora con pronostico despejado
            RocolaOsClima limpio = Om(Respuesta((k, i) => k == RocolaOsCieloSerie.Total || k == RocolaOsCieloSerie.Bajas || k == RocolaOsCieloSerie.Medias || k == RocolaOsCieloSerie.Altas ? 0 : Base(k, i), true));
            RocolaOsClima uno = Metar("[{\"cover\":\"OVC\",\"base\":1500}]", "", Ahora).AClima(limpio, Ahora, 12f);
            RocolaOsClima dos = Metar("[{\"cover\":\"OVC\",\"base\":1500}]", "", Ahora.AddMinutes(60)).AClima(limpio, Ahora.AddMinutes(60), 12f);
            dos.Obs.Enlaza(uno.Obs, RocolaOsCieloSerie.Unix(Ahora.AddMinutes(115)));
            float previo = RocolaOsCieloMuestra.De(uno, Ahora.AddMinutes(115)).Bajas, escalon = 0f, b = previo;
            for (int s = 0; s <= 900; s += 5) { float x = RocolaOsCieloMuestra.De(dos, Ahora.AddMinutes(115).AddSeconds(s)).Bajas; escalon = Math.Max(escalon, Math.Abs(x - b)); b = x; }
            Si("al llegar el reporte nuevo las bajas pasan de " + N(previo) + " a " + N(b) + " sin escalon (el mayor en 5 s: " + N(escalon) + ")", b > previo + 0.3f && escalon < 0.03f);
            // lo observado pesa entero 70 min y se apaga hasta los 120
            var bj = new System.Collections.Generic.List<float>();
            foreach (int edad in new[] { 5, 35, 69, 71, 95, 119, 121 }) bj.Add(RocolaOsCieloMuestra.De(uno, Ahora.AddMinutes(edad)).Bajas);
            Si("bajas segun la edad del reporte (5, 35, 69, 71, 95, 119, 121 min): " + string.Join(" ", bj.ConvertAll(v => N(v))),
                Cerca(bj[0], bj[2]) && Cerca(bj[1], bj[2]) && bj[3] < bj[2] && bj[3] > 0.9f * bj[2] && Cerca(bj[4], 0.5f * bj[2]) && bj[5] < 0.05f && bj[6] < 0.001f && bj[2] > 0.5f);
            // sin METAR esta vez (503): lo observado que aun vale se queda
            uno.La = 20.67; uno.Lo = -103.35;
            RocolaOsClima r20 = RocolaOsCielo.Retiene(uno, limpio, 20.67, -103.35, Ahora.AddMinutes(20)), r121 = RocolaOsCielo.Retiene(uno, limpio, 20.67, -103.35, Ahora.AddMinutes(121));
            Si("METAR 503 con observacion de 20 min: se conserva (" + r20.Fuente + " " + r20.Estacion + "); con 121 min o en otro lugar: el pronostico",
                r20.Obs == uno.Obs && r20.Fuente == "metar" && r20.Estacion == uno.Estacion && r121 == limpio && RocolaOsCielo.Retiene(uno, limpio, 21.0, -103.35, Ahora.AddMinutes(20)) == limpio);
            // las medias que el reporte descarta, con 90 % de medias en el pronostico
            RocolaOsClima manto = Om(Respuesta((k, i) => k == RocolaOsCieloSerie.Medias || k == RocolaOsCieloSerie.Total ? 90 : k == RocolaOsCieloSerie.Bajas || k == RocolaOsCieloSerie.Altas ? 0 : Base(k, i), true));
            RocolaOsCieloMuestra skc = Con("[]", ",\"cover\":\"SKC\"", manto), clr = Con("[{\"cover\":\"CLR\"}]", ",\"rawOb\":\"KDEN 101953Z AUTO 20012KT 10SM CLR\"", manto);
            RocolaOsCieloMuestra cok = Con("[]", ",\"cover\":\"CAVOK\"", manto), poc = Con("[{\"cover\":\"FEW\",\"base\":2000}]", "", manto), tapa = Con("[{\"cover\":\"OVC\",\"base\":1500}]", "", manto);
            Si("medias con 90 % de pronostico: SKC " + N(skc.Medias) + " (total " + N(skc.Total) + "), CLR " + N(clr.Medias) + ", CAVOK " + N(cok.Medias) + ", FEW " + N(poc.Medias) + " (total " + N(poc.Total) + "), OVC " + N(tapa.Medias),
                skc.Medias < 0.01f && skc.Total < 0.01f && Cerca(clr.Medias, 0.54f) && Cerca(cok.Medias, 0.9f) && poc.Medias < 0.01f && Cerca(poc.Total, 0.19f) && Cerca(tapa.Medias, 0.9f));
            // el nombre sale de lo que se pinta, con margen
            RocolaOsCieloMuestra nada = new RocolaOsCieloMuestra();
            RocolaOsClima pedido = Om(Respuesta((k, i) => k == RocolaOsCieloSerie.Mm ? (i <= 8 ? 2 : 0) : k == RocolaOsCieloSerie.Codigo ? (i <= 8 ? 65 : 0) : k == RocolaOsCieloSerie.Total || k == RocolaOsCieloSerie.Bajas || k == RocolaOsCieloSerie.Medias || k == RocolaOsCieloSerie.Altas ? (i <= 8 ? 100 : 0) : Base(k, i), true));
            RocolaOsClimaTipo ya = RocolaOsCieloNombre.De(RocolaOsCieloMuestra.De(pedido, Ahora), RocolaOsClimaTipo.SinSaber), luego = RocolaOsCieloNombre.De(RocolaOsCieloMuestra.De(pedido, Ahora.AddHours(1.5)), ya);
            Si("sin internet, con la serie: el nombre pasa de «" + RocolaOsClima.NombreDe(ya) + "» a «" + RocolaOsClima.NombreDe(luego) + "»", ya == RocolaOsClimaTipo.Aguacero && luego == RocolaOsClimaTipo.Despejado);
            RocolaOsCieloMuestra justo = new RocolaOsCieloMuestra { Total = 0.7f };
            Si("el nombre no parpadea: con 70 % de nubes sigue el que estaba", RocolaOsCieloNombre.De(justo, RocolaOsClimaTipo.Nublado) == RocolaOsClimaTipo.Nublado && RocolaOsCieloNombre.De(justo, RocolaOsClimaTipo.PocoNublado) == RocolaOsClimaTipo.PocoNublado && RocolaOsCieloNombre.De(nada, RocolaOsClimaTipo.Nublado) == RocolaOsClimaTipo.Despejado);
            // la neblina ligera (BR) se ve como en la 58
            Si("la franja con BR: " + N(RocolaOsCieloAgua.Franja(br.Bruma, 0f)) + "; con calima (HZY): " + N(RocolaOsCieloAgua.Franja(hz.Bruma, 0f)) + "; BR se llama neblina",
                Cerca(RocolaOsCieloAgua.Franja(br.Bruma, 0f), 0.6f) && RocolaOsCieloAgua.Franja(hz.Bruma, 0f) < 0.01f && RocolaOsCieloNombre.De(br, RocolaOsClimaTipo.SinSaber) == RocolaOsClimaTipo.Neblina);
            RocolaOsCieloReal.Reinicia();

            // ---- lo que rellena la lluvia (Mpx por cuadro a 1280x1024, media de 200 cuadros): la de la 58 por su tipo frente a la continua con los mismos mm ----
            RocolaOsClimaLuces.Limpia();
            foreach (var (que, mm, deAntes, nieve) in new[] { ("llovizna", 0.3f, 0.30f, false), ("lluvia", 2f, 0.61f, false), ("aguacero", 8f, 1f, false), ("tormenta", 10f, 0.9f, false), ("nieve", 1f, 0.6f, true) })
            {
                float k = Math.Min(1f, mm / 6f), incl = Math.Abs(RocolaOsCieloLluvia.Inclina(-1f, 12f) - 0.35f);   // (con la rafaga mas fuerte)
                double va = Area(nieve, deAntes, 0f, 1f, 1f, 1f, 0f);
                double nu = Area(nieve, nieve ? RocolaOsCieloAgua.CuantaNieve(mm) : RocolaOsCieloAgua.CuantaLluvia(mm), 0f,
                                 (0.55f + 0.45f * k) / (float)Math.Sqrt(1f + incl * incl), 0.7f + 0.3f * k, 1f, 0.35f);
                Si(que + " de " + N(mm) + " mm/h: rellena " + N(va) + " Mpx la de la 58 y " + N(nu) + " la continua", nu <= va * 1.01 + 0.0005);
            }

            Console.WriteLine(malas == 0 ? "TODO BIEN" : malas + " MAL");
            return malas == 0 ? 0 : 1;
        }
    }
}
