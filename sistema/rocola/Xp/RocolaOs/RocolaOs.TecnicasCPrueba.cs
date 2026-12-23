// LA ORDEN DE PRUEBA DE LAS TECNICAS DEL EQUIPO (TEC: 9, 10, 11 y 13; RocolaOs.TecnicasC*.cs): `rocola-xp --prueba-tecnicas-c [PARTE...]`, con grabaciones SINTETICAS
// (cuentas; nada se oyo) y un /proc/asound simulado. Partes: neutro (apagadas, todo igual), retardo (la linea de retardo y la medida de los clics), tope (las
// rafagas y donde empieza la distorsion), graves (el paso alto, el recorte y el bajo virtual) y camino (la tecnica 13).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rocola
{
    // (la 59, sonido-2) para la prueba del retraso: abre la salida como el motor (AbreLaTarjeta) y la cierra. true si algo abrio
    internal static partial class SalidaNueva
    {
        internal static bool PruebaAbreYCierra() { bool ok = AbreLaTarjeta(false); if (ok) Cierra("prueba", false); return ok; }
        // (--prueba-tecnicas-c) un periodo de la mezcla de verdad, sin fuentes: con la prueba a solas puesta o sin ella; false sin tarjeta
        private sealed class PruebaCallada : ISalidaNuevaGenerador { public int Genera(float[] m, int cuadros) { return cuadros; } }
        internal static bool PruebaMezclaTrasPrueba(int n, out float[] sale)
        {
            sale = null;
            if (!AbreLaTarjeta(false)) return false;
            try
            {
                cerosQuedan = 0;
                Exclusiva = new PruebaCallada(); Mezcla(n, 0);
                Exclusiva = null; Mezcla(n, n);
                sale = new float[n * 2]; Array.Copy(mezcla, sale, n * 2);
            }
            finally { Exclusiva = null; Cierra("prueba", false); }
            return true;
        }
    }

    internal static class RocolaOsTecnicasCPrueba
    {
        private static int bien, mal;
        private static string N(double v, string f = "0.00") { return v.ToString(f, CultureInfo.InvariantCulture); }
        private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
        private static void Info(string que) { Console.WriteLine("INFO  " + que); }

        internal static int Corre(string[] a)
        {
            bien = 0; mal = 0;
            if (a.Length == 0) a = new[] { "neutro", "retardo", "tope", "graves", "camino" };
            foreach (string p in a)
            {
                Console.WriteLine("== " + p);
                switch (p)
                {
                    case "neutro": Neutro(); break;
                    case "retardo": Retardo(); break;
                    case "tope": Tope(); break;
                    case "graves": Graves(); break;
                    case "camino": Camino(); break;
                    default: Console.Error.WriteLine("parte desconocida: " + p); return 2;
                }
            }
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- apagadas = lo de siempre
        private static void Neutro()
        {
            foreach (string k in new[] { RocolaOsTecnicasC.KRetardo, RocolaOsTecnicasC.KTope, RocolaOsTecnicasC.KPasoAlto })
            {
                RocolaOsClave c = RocolaOs.ClaveDe(k);
                Si("la clave " + k + " existe y viene apagada", c != null && c.DeFabrica == "0");
            }
            Si("el paso alto efectivo es el de siempre (80)", RocolaOsTecnicasC.PasoAltoEfectivo(80) == 80 && RocolaOsTecnicasC.PasoAltoEfectivo(100) == 100);
            Si("sin la tecnica 11 no hay recorte de agudos", RocolaOsTecnicasC.RecorteAgudosHz == 0.0);
            Si("sin la tecnica 10 el techo efectivo es el de la hoja", RocolaOsTecnicasC.TechoEfectivo(-1.0) == -1.0 && RocolaOsTecnicasC.TechoEfectivo(-3.0) == -3.0);
            RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes();
            Si("la huella de la B de fabrica no trae nada del recorte (" + p.Huella() + ")", !p.Huella().Contains(";ar") && p.PasoAltoHz == 80 && p.AgudosRecorteHz == 0.0);
            RocolaOsTecnicasC.ForzarTope = true;
            Si("con la tecnica 10 encendida el techo es el menor de los dos (tope -1 de fabrica)", RocolaOsTecnicasC.TechoEfectivo(0.0) == RocolaOsTecnicasC.TopeDb && RocolaOsTecnicasC.TechoEfectivo(-20.0) == -20.0);
            RocolaOsTecnicasC.ForzarTope = null;
            bool todas = true;
            foreach (string id in new[] { "retardo_zonas", "tope_amplificador", "paso_alto_bocinas" })
            {
                bool esta = false;
                foreach (RocolaOsTecnica t in RocolaOsTecnicas.Todas()) if (t.Id == id && t.Ayuda != null && t.Ayuda.Length > 40 && t.Que != null && t.Que.Length > 10) esta = true;
                todas &= esta;
            }
            Si("las tres tecnicas salen en el apartado con su descripcion", todas);
            RocolaOsBillar2Params q = new RocolaOsBillar2Params();
            double[] a = new double[40]; for (int i = 0; i < a.Length; i++) a[i] = RocolaOsBillar2Curva.CurvaDb(100.0 * Math.Pow(2, i / 6.0), q);
            RocolaOsBillar2Params q2 = new RocolaOsBillar2Params { AgudosRecorteHz = 0.0 };
            bool igual = true; for (int i = 0; i < a.Length; i++) igual &= a[i] == RocolaOsBillar2Curva.CurvaDb(100.0 * Math.Pow(2, i / 6.0), q2);
            Si("la curva del billar con el recorte en 0 es bit a bit la de siempre", igual && q.Huella() == q2.Huella());
        }

        // ---------------------------------------------------------------- la tecnica 9
        private static float[] Grab(int tasa, double seg, Func<double, double> ruido) { return new float[(int)(seg * tasa)]; }
        private static void Pon(float[] y, float[] h, double t, double amp, int tasa) { int a = (int)Math.Round(t * tasa); for (int i = 0; i < h.Length; i++) if (a + i < y.Length) y[a + i] += (float)(h[i] * amp); }
        private static float[] Clics(int tasa, double dMs, double latencia, double ruidoAmp, bool soloRuido)
        {
            float[] y = new float[(int)((RocolaOsTecnicasSenal.ClicsSegundos + 1.5) * tasa)], h = RocolaOsTecnicasSenal.Chirp(tasa);
            Random r = new Random(7);
            if (!soloRuido)
                for (int p = 0; p < RocolaOsTecnicasSenal.Parejas; p++)
                {
                    double tl = RocolaOsTecnicasSenal.ClicInicio + p * RocolaOsTecnicasSenal.ClicCada + latencia, tr = tl + RocolaOsTecnicasSenal.ClicSepara + dMs / 1000.0;
                    Pon(y, h, tl, 0.3, tasa); Pon(y, h, tl + 0.060, 0.12, tasa);     // el directo y un eco de la sala 8 dB mas bajo, 60 ms despues
                    Pon(y, h, tr, 0.2, tasa); Pon(y, h, tr + 0.045, 0.08, tasa);
                }
            for (int i = 0; i < y.Length; i++) y[i] += (float)((r.NextDouble() - 0.5) * 2 * ruidoAmp);
            return y;
        }
        private static void Retardo()
        {
            // la linea de retardo: un impulso por un canal sale exactamente d cuadros despues, por el otro no, y partido en bloques raros da lo mismo
            int d = 100;
            RocolaOsRetardoCanal.Pon(d, 1);
            float[] x = new float[2 * 1000]; x[2 * 10] = 1f; x[2 * 10 + 1] = 0.5f; x[2 * 300 + 1] = -0.25f;
            float[] y = (float[])x.Clone();
            int[] trozos = { 37, 200, 1, 99, 663 }; int off = 0; float[] bloque;
            foreach (int t in trozos) { bloque = new float[t * 2]; Array.Copy(y, off * 2, bloque, 0, t * 2); RocolaOsRetardoCanal.Aplica(bloque, t); Array.Copy(bloque, 0, y, off * 2, t * 2); off += t; }
            bool izq = true, der = true;
            for (int cl = 0; cl < 1000; cl++) { izq &= y[cl * 2] == x[cl * 2]; der &= y[cl * 2 + 1] == (cl >= d ? x[(cl - d) * 2 + 1] : 0f); }
            Si("el canal izquierdo no se toca (retraso en el derecho)", izq);
            Si("el derecho sale exactamente 100 cuadros despues, partido en trozos raros", der);
            // (la 59, sonido-2) al abrir la tarjeta otra vez el anillo va en ceros: antes soltaba de golpe lo de antes de cerrarla
            bloque = new float[2 * d]; for (int i = 0; i < bloque.Length; i++) bloque[i] = 0.5f;
            RocolaOsRetardoCanal.Aplica(bloque, d);
            bool abrio = SalidaNueva.PruebaAbreYCierra();
            bloque = new float[2 * d]; RocolaOsRetardoCanal.Aplica(bloque, d);
            bool calla = true; for (int i = 0; i < bloque.Length; i++) calla &= bloque[i] == 0f;
            if (abrio) Si("al abrir la tarjeta el canal retrasado sale en silencio (nada de lo de antes)", calla);
            else Info("sin ALSA en esta maquina: no se comprueba el retraso al abrir la tarjeta");
            // (la 59) musica, prueba a solas (como «Tocar los clics») y musica: el canal retrasado no suelta lo de antes de la prueba
            RocolaOsRetardoCanal.Pon(d, 1);
            bloque = new float[2 * 3 * d]; for (int i = 0; i < bloque.Length; i++) bloque[i] = 0.5f;
            RocolaOsRetardoCanal.Aplica(bloque, 3 * d);
            float[] sale;
            if (SalidaNueva.PruebaMezclaTrasPrueba(2 * d, out sale))
            {
                bool cero = true; for (int i = 0; i < sale.Length; i++) cero &= sale[i] == 0f;
                Si("despues de una prueba a solas el canal retrasado sale en silencio (nada de la musica de antes)", cero);
            }
            else Info("sin ALSA en esta maquina: no se comprueba lo de la prueba a solas");
            RocolaOsRetardoCanal.Pon(0, 0);
            Si("con el retraso en 0 el motor no lo llama", RocolaOsRetardoCanal.Cuadros == 0);
            Si("0,5 ms son 22 cuadros y 40 ms 1 764", RocolaOsTecnicasC.RetardoCuadros(1) == 22 && RocolaOsTecnicasC.RetardoCuadros(80) == 1764 && RocolaOsTecnicasC.RetardoTexto(25) == (RocolaOsDudas59.Va ? "12.5 ms" : "12,5 ms") && RocolaOsTecnicasC.RetardoTexto(80) == (RocolaOsDudas59.Va ? "40.0 ms" : "40,0 ms"));
            // la medida de los clics: la derecha llega 12,5 ms tarde, con 0,3 s de latencia del celular, un eco y ruido
            foreach (int tasa in new[] { 48000, 44100 })
            {
                RocolaOsClicsResultado r = RocolaOsTecnicasAnalisis.AnalizaClics(Clics(tasa, 12.5, 0.31, 0.01, false), tasa);
                Si("clics a " + tasa + " Hz: 8 parejas, la derecha llega " + N(r.DMs) + " ms tarde (12,5), se retrasa la izquierda " + r.Medios + " (25 medios)", r.Ok && r.Parejas == 8 && Math.Abs(r.DMs - 12.5) < 0.1 && r.Canal == 0 && r.Medios == 25);
            }
            RocolaOsClicsResultado n = RocolaOsTecnicasAnalisis.AnalizaClics(Clics(48000, -7.0, 0.2, 0.01, false), 48000);
            Si("clics: la derecha llega 7 ms ANTES: se retrasa la derecha 14 medios (" + N(n.DMs) + " ms)", n.Ok && n.Canal == 1 && n.Medios == 14 && Math.Abs(n.DMs + 7.0) < 0.1);
            RocolaOsClicsResultado z = RocolaOsTecnicasAnalisis.AnalizaClics(Clics(48000, 0.1, 0.2, 0.01, false), 48000);
            Si("clics: si llegan juntos no se propone retraso (" + N(z.DMs) + " ms)", z.Ok && z.Medios == 0);
            RocolaOsClicsResultado m = RocolaOsTecnicasAnalisis.AnalizaClics(Clics(48000, 0, 0, 0.05, true), 48000);
            Si("clics: una grabacion con solo ruido no sirve y lo dice (" + m.Mensaje.Substring(0, Math.Min(40, m.Mensaje.Length)) + "...)", !m.Ok && m.Mensaje.Length > 20);
            RocolaOsClicsResultado g = RocolaOsTecnicasAnalisis.AnalizaClics(Clics(48000, 55.0, 0.2, 0.01, false), 48000);
            Si("clics: 55 ms no entra en el tope de 40 y se avisa", !g.Ok);
            // la senal
            float[] c = RocolaOsTecnicasSenal.Clics();
            double izqE = 0, derE = 0; for (int i = 0; i < c.Length; i += 2) { izqE += c[i] * c[i]; derE += c[i + 1] * c[i + 1]; }
            Si("la senal de los clics: la misma energia por cada lado y la primera pareja con la izquierda primero", Math.Abs(izqE / derE - 1) < 1e-6 && c[(int)(1.0 * 44100 + 100) * 2] != 0 && c[(int)(1.0 * 44100 + 100) * 2 + 1] == 0);
        }

        // ---------------------------------------------------------------- la tecnica 10
        // la senal de las rafagas por un «amplificador» que recorta fuerte desde «umbralDb» (con la latencia del celular y ruido); mic sat = el microfono satura
        private static float[] Grabacion(double umbralDb, double ruidoAmp, double ganancia)
        {
            float[] s = RocolaOsTecnicasSenal.Rafagas(); int tasa = RocolaOsTecnicasSenal.Tasa;
            int lat = (int)(0.37 * tasa); float[] y = new float[s.Length / 2 + lat + tasa];
            double u = Math.Pow(10.0, umbralDb / 20.0); Random r = new Random(3);
            for (int i = 0; i < s.Length / 2; i++)
            {
                double v = s[i * 2];
                if (umbralDb < 0) v = Math.Max(-u, Math.Min(u, v)) ;
                y[i + lat] = (float)(v * ganancia + (r.NextDouble() - 0.5) * 2 * ruidoAmp);
            }
            return y;
        }
        private static void Tope()
        {
            int tasa = RocolaOsTecnicasSenal.Tasa;
            float[] limpia = Grabacion(0, 0.0005, 0.5);
            RocolaOsEscaleraResultado l = RocolaOsTecnicasAnalisis.AnalizaEscalera(limpia, tasa);
            Si("rafagas: sin recorte en ningun escalon no se acusa ninguno (" + l.Mensaje + ")", l.Ok && l.Primero < 0);
            // el amplificador recorta desde -8 dBFS: los escalones -18...-9 limpios; -8 sin recorte aun (justo), -7 en adelante recortados
            RocolaOsEscaleraResultado r = RocolaOsTecnicasAnalisis.AnalizaEscalera(Grabacion(-8.0, 0.0005, 0.5), tasa);
            Info("rafagas: recorta desde -8 dBFS; la grabacion acusa el escalon " + (r.Primero + 1) + " (" + (r.Primero >= 0 ? RocolaOsTecnicasAnalisis.Niveles(r.Primero) : "-") + " dBFS): " + r.Como);
            Si("rafagas: la distorsion se encuentra en el escalon 11 u 12 (-8 o -7 dBFS)", r.Ok && (r.Primero == 10 || r.Primero == 11));
            // un amplificador que recorta muy fuerte desde -12
            RocolaOsEscaleraResultado r2 = RocolaOsTecnicasAnalisis.AnalizaEscalera(Grabacion(-12.0, 0.0005, 0.5), tasa);
            Si("rafagas: recortando desde -12 dBFS se acusa el escalon 7 u 8 (el " + (r2.Primero + 1) + ")", r2.Ok && (r2.Primero == 6 || r2.Primero == 7));
            // sin las marcas
            float[] mudo = new float[tasa * 30];
            Si("rafagas: una grabacion sin las marcas no sirve y lo dice", !RocolaOsTecnicasAnalisis.AnalizaEscalera(mudo, tasa).Ok);
            Si("las rafagas suben 1 dB por escalon y la ultima es -5 dBFS", RocolaOsTecnicasSenal.NivelDelEscalon(0) == -18 && RocolaOsTecnicasSenal.NivelDelEscalon(13) == -5);
            Si("«¡Ya raspa!»: antes de los escalones no apunta; a medio escalon 3, el 3; recien empezado el 3, todavia el 2; al final, el 14",
                RocolaOsTecnicasSenal.EscalonQueRaspo(3.0) == 0 && RocolaOsTecnicasSenal.EscalonQueRaspo(10.5) == 3 && RocolaOsTecnicasSenal.EscalonQueRaspo(9.1) == 2 && RocolaOsTecnicasSenal.EscalonQueRaspo(100) == 14);
            // tarde: tocar hasta 2,9 s despues de que raspo la rafaga de 1 kHz del escalon 3 (empieza en el segundo 10) sigue apuntando el 3
            bool tarde = true; for (double dt = 0.6; dt <= 2.9; dt += 0.1) tarde &= RocolaOsTecnicasSenal.EscalonQueRaspo(10.0 + dt) == 3;
            Si("«¡Ya raspa!» tocado hasta 2,9 s tarde apunta el escalon que raspo, nunca uno mas alto; en la primera pausa no apunta nada", tarde
                && RocolaOsTecnicasSenal.EscalonQueRaspo(12.9) == 3 && RocolaOsTecnicasSenal.EscalonQueRaspo(4.5) == 0);
            int k; int e = RocolaOsTecnicasSenal.EscaloDe(4.1, out k); int e2 = RocolaOsTecnicasSenal.EscaloDe(5.1, out k);
            Si("el reloj de la hoja: a los 4,1 s la rafaga de 80 Hz del escalon 1; a los 5,1 la de 1 kHz", e == 0 && QueEn(4.1) == 1 && QueEn(5.1) == 2 && QueEn(4.8) == 0 && e2 == 0);
            // el techo con la tecnica 10: el menor
            RocolaOsTecnicasC.ForzarTope = true;
            Si("la tecnica 10 baja el techo y nunca lo sube", RocolaOsTecnicasC.TechoEfectivo(-1.0) <= -1.0);
            RocolaOsTecnicasC.ForzarTope = null;
            // al apagar el tope vuelve el nivel de antes, salvo que alguien lo haya movido despues
            if (RocolaOs.Activo)
            {
                Func<string, string, string> apaga = (nivel, antes) =>
                {
                    RocolaOs.PonAjuste(RocolaOsTecnicasC.KTope, "0"); RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, nivel); RocolaOs.PonAjuste(RocolaOsTecnicasC.KNivelAntes, antes);
                    RocolaOsTecnicasC.DevuelveNivel();
                    return (int)RocolaOsCadenasNuevas.T + "|" + RocolaOs.Ajuste(RocolaOsTecnicasC.KNivelAntes);
                };
                string v1 = apaga("-30", "-24,-30"), v2 = apaga("-27", "-24,-30");
                Si("apagar el tope devuelve el nivel de antes (" + v1 + "); si despues se movio a mano, se respeta (" + v2 + ")", v1 == "-24|" && v2 == "-27|");
                RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, ""); RocolaOs.PonAjuste(RocolaOsTecnicasC.KTope, "");
            }
            // los picos de la senal de las rafagas no pasan de -1 dBFS (la prueba no es mas fuerte que lo que la rocola puede mandar)
            float[] s = RocolaOsTecnicasSenal.Rafagas(); float mx = 0; foreach (float v in s) mx = Math.Max(mx, Math.Abs(v));
            float m80 = 0, m1k = 0; int ini = (int)(RocolaOsTecnicasSenal.EscaloInicio * tasa) * 2, medio = (int)(0.5 * tasa) * 2;
            for (int q = 0; q < medio; q++) { m80 = Math.Max(m80, Math.Abs(s[ini + q])); m1k = Math.Max(m1k, Math.Abs(s[ini + 2 * medio + q])); }
            Si("la rafaga de 80 Hz va 10 dB por debajo de la de 1 kHz (" + N(20 * Math.Log10(m80 / m1k), "0.00") + " dB)", Math.Abs(20 * Math.Log10(m80 / m1k) + 10.0) < 0.1);
            Si("la senal no pasa de -1 dBFS (" + N(20 * Math.Log10(mx), "0.00") + ")", mx <= 0.9f);
        }
        private static int QueEn(double s) { int k; RocolaOsTecnicasSenal.EscaloDe(s, out k); return k; }

        // ---------------------------------------------------------------- la tecnica 11
        private static void Graves()
        {
            Si("el paso alto que sale de cada eleccion: aun no se 0; 80; 100; 125; ninguno -> 150",
                RocolaOsTecnicasSenal.PasoAltoDeTono(0) == 0 && RocolaOsTecnicasSenal.PasoAltoDeTono(1) == 80 && RocolaOsTecnicasSenal.PasoAltoDeTono(2) == 100
                && RocolaOsTecnicasSenal.PasoAltoDeTono(3) == 125 && RocolaOsTecnicasSenal.PasoAltoDeTono(4) == 150);
            Si("el tono que suena a cada segundo: 80 Hz de 1 a 4 s, pausa, 100 Hz desde 5 s", RocolaOsTecnicasSenal.TonoDe(2.0) == 0 && RocolaOsTecnicasSenal.TonoDe(4.5) == -1 && RocolaOsTecnicasSenal.TonoDe(6.0) == 1);
            float[] tn = RocolaOsTecnicasSenal.Tonos(); float mt = 0; foreach (float v in tn) mt = Math.Max(mt, Math.Abs(v));
            Si("los tonos no pasan de -24 dBFS (" + N(20 * Math.Log10(mt), "0.00") + ")", mt <= 0.0632f && mt > 0.06f);
            // el recorte suave solo baja
            bool soloBaja = true, menos3 = Math.Abs(RocolaOsTecnicasC.RecorteDb(10000, 10000) + 3.0103) < 0.001, poco = RocolaOsTecnicasC.RecorteDb(1000, 10000) > -0.01;
            for (double f = 20; f < 20000; f *= 1.05) soloBaja &= RocolaOsTecnicasC.RecorteDb(f, 9000) <= 0.0;
            Si("el recorte de agudos nunca sube, vale -3 dB en su frecuencia y casi nada una decada abajo", soloBaja && menos3 && poco);
            // la huella y la curva
            RocolaOsBillar2Params p0 = new RocolaOsBillar2Params(), p1 = new RocolaOsBillar2Params { AgudosRecorteHz = 10000 }, p2 = new RocolaOsBillar2Params { PasoAltoHz = 100 };
            Si("el recorte y otro paso alto cambian la huella (y a 80 Hz sin recorte no)", p0.Huella() != p1.Huella() && p0.Huella() != p2.Huella() && p1.Huella().Contains(";ar10000") && p0.Huella() == new RocolaOsBillar2Params().Huella());
            Si("la curva con el recorte baja en 15 kHz y no toca 1 kHz", RocolaOsBillar2Curva.CurvaDb(15000, p1) < RocolaOsBillar2Curva.CurvaDb(15000, p0) - 3.0 && Math.Abs(RocolaOsBillar2Curva.CurvaDb(1000, p1) - RocolaOsBillar2Curva.CurvaDb(1000, p0)) < 0.01);
            // el diseno con otro paso alto: el bajo virtual toma lo de debajo del corte nuevo
            p0.BajoVirtual = true; p2.BajoVirtual = true;
            RocolaOsBillar2Diseno d0 = RocolaOsBillar2Diseno.Para(44100, p0), d2 = RocolaOsBillar2Diseno.Para(44100, p2);
            Si("con el paso alto en 100 Hz el diseno sigue con su bajo virtual (" + (d0.Bajo != null ? d0.Bajo.Bandas : 0) + " bandas a 80 Hz, " + (d2.Bajo != null ? d2.Bajo.Bandas : 0) + " a 100) y el filtro es mas corto (" + d0.K + " > " + d2.K + ")",
                d0.Bajo != null && d2.Bajo != null && d2.Bajo.Bandas >= d0.Bajo.Bandas && d2.K < d0.K);
            double a80 = RocolaOsBillar2Curva.TotalDb(70.0, p0, false), a100 = RocolaOsBillar2Curva.TotalDb(70.0, p2, false);
            Si("a 70 Hz el paso alto de 100 quita mucho mas que el de 80 (" + N(a80, "0.0") + " contra " + N(a100, "0.0") + " dB)", a100 < a80 - 3.0);
            // el corte de noche (80) con un paso alto de 100 queda sin efecto: el diseno de noche es el mismo
            RocolaOsBillar2Params n = p2.Copia(); n.NocheHz = 80;
            Si("el corte de noche de 80 Hz con el paso alto en 100 no cambia nada (sin diseno de noche)", RocolaOsBillar2Diseno.Para(44100, n).Noche == null);
            RocolaOsBillar2Params nc = p2.Copia(); nc.NocheHz = 80; nc.NocheForma = 1;
            Si("la cuna de noche sigue al paso alto nuevo (CunaDb en 100 Hz es -12; en 212,5 es 0)", Math.Abs(RocolaOsBillar2Curva.CunaDb(100, 100) + 12.0) < 1e-9 && Math.Abs(RocolaOsBillar2Curva.CunaDb(212.5, 100)) < 1e-9 && RocolaOsBillar2Diseno.Para(44100, nc).NocheRel != null);
        }

        // ---------------------------------------------------------------- la tecnica 13
        private const string Stream0Su1 =
            "SMSL SU-1 at usb-0000:00:12.2-1, high speed : USB Audio\n\nPlayback:\n  Status: Running\n    Interface = 1\n    Altset = 1\n    Momentary freq = 44100 Hz (0x2c.0000)\n  Interface 1\n    Altset 1\n      Format: S32_LE\n      Channels: 2\n      Endpoint: 0x01 (1 OUT) (ASYNC)\n      Rates: 44100, 48000, 88200, 96000, 176400, 192000\n    Altset 2\n      Format: S16_LE\n      Channels: 2\n      Rates: 44100, 48000\n\nCapture:\n  Status: Stop\n";
        private static void Camino()
        {
            HashSet<string> fs; HashSet<int> ts;
            RocolaOsTecnicasCamino.ParseaStream0(Stream0Su1.Split('\n'), out fs, out ts);
            Si("lee del nucleo los formatos y las frecuencias que acepta el SU-1 simulado", fs.Contains("S32_LE") && fs.Contains("S16_LE") && ts.Contains(44100) && ts.Contains(192000));
            string hf; int ht;
            RocolaOsTecnicasCamino.ParseaHwParams("access: RW_INTERLEAVED\nformat: S32_LE\nsubformat: STD\nchannels: 2\nrate: 44100 (44100/1)\nperiod_size: 882\n".Split('\n'), out hf, out ht);
            Si("lee lo que ALSA tiene abierto (S32_LE a 44100)", hf == "S32_LE" && ht == 44100);
            RocolaOsCaminoInfo bien1 = RocolaOsTecnicasCamino.Evalua(true, "hw:CARD=SU1,DEV=0", "", SalidaNuevaPcm.S32_LE, 44100, true, "SMSL SU-1", "ninguno (la tarjeta no tiene control de volumen)", fs, ts, hf, ht);
            Si("todo directo: sin conversiones (" + bien1.Linea + ")", bien1.Ok && bien1.Linea.StartsWith("Camino directo"));
            RocolaOsCaminoInfo plug = RocolaOsTecnicasCamino.Evalua(true, "plughw:CARD=SU1,DEV=0", "respaldo: la misma por plughw (ALSA convierte)", SalidaNuevaPcm.S32_LE, 44100, true, "SMSL SU-1", "", fs, ts, hf, ht);
            Si("si pasa por plughw lo dice (" + plug.Linea + ")", !plug.Ok && plug.Linea.StartsWith("OJO"));
            RocolaOsCaminoInfo s16 = RocolaOsTecnicasCamino.Evalua(true, "hw:CARD=SU1,DEV=0", "", SalidaNuevaPcm.S16_LE, 44100, true, "SMSL SU-1", "", fs, ts, "S16_LE", 44100);
            Si("si abre a 16 bits y la tarjeta acepta 32, se pierden bits y lo dice", !s16.Ok && s16.Detalle.Exists(x => x.Contains("se están perdiendo bits")));
            RocolaOsCaminoInfo r48 = RocolaOsTecnicasCamino.Evalua(true, "hw:CARD=SU1,DEV=0", "", SalidaNuevaPcm.S32_LE, 48000, true, "SMSL SU-1", "", fs, ts, "S32_LE", 48000);
            Si("si abre a 48 kHz lo dice", !r48.Ok);
            HashSet<int> sin441 = new HashSet<int> { 48000, 96000 };
            RocolaOsCaminoInfo no441 = RocolaOsTecnicasCamino.Evalua(true, "hw:CARD=SU1,DEV=0", "", SalidaNuevaPcm.S32_LE, 44100, true, "SMSL SU-1", "", fs, sin441, hf, ht);
            Si("si la tarjeta no acepta 44,1 kHz lo dice", !no441.Ok);
            HashSet<string> solo16 = new HashSet<string> { "S16_LE" };
            RocolaOsCaminoInfo placa = RocolaOsTecnicasCamino.Evalua(true, "hw:0,0", "", SalidaNuevaPcm.S16_LE, 44100, false, "HDA Intel", "", solo16, ts, null, 0);
            Si("una tarjeta que solo da 16 bits no es culpa de la rocola (sin OJO)", placa.Ok);
            RocolaOsCaminoInfo cerrada = RocolaOsTecnicasCamino.Evalua(false, "", "", 0, 0, false, "", "", null, null, null, 0);
            Si("sin tarjeta abierta dice que no hay camino", cerrada.Linea.Contains("Sin tarjeta"));
            Si("la guia de las perillas trae lo del amplificador y el microfono", RocolaOsTecnicasCamino.Guia.Length >= 4 && string.Join(" ", RocolaOsTecnicasCamino.Guia).Contains("micrófono"));
        }
    }
}
