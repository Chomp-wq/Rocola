// `rocola-xp --prueba-fv4` (la 55, encargo FV4, 14-12-2026): las pruebas de F8, F9, lo que se guarda de las pedidas, F21, F22 y F27.
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA_NUEVA ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-fv4
// Con una carpeta de datos nueva: todas las claves ENCENDIDAS de fabrica (la 55, FAB) y la orden las apaga para empezar (y con ellas nada se apunta); F8 encuentra «noche» escrito sin la c y lleva a su
// mando; F9 abre la ventana en «De un vistazo» solo con su clave; las pedidas: tandas seguidas y de creditos, el archivo (solo rutas o ids de Spotify y
// numeros), leerlo de vuelta, los dias y el tope; F21 (juntas en 2 tandas, sin las que no sirven); F27 (dia de la noche y hora, y sin datos null);
// F22 (desde 3, el texto sin pedir memoria). El Form1 es uno sin construir, como --prueba-unica. Va al final por orden alfabetico (ve todas las secciones).
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsFv4Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-fv4", Form1.RocolaOsPruebaFv4); }
    }

    public partial class Form1
    {
        private static int fv4Bien, fv4Mal;
        private static void Fv4Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) fv4Bien++; else fv4Mal++; }

        internal static int RocolaOsPruebaFv4(string[] a)
        {
            Fv4Si("Rocola OS encendido (ROCOLA_OS=1)", RocolaOs.Activo);
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));

            // ---- 0) de fabrica: todo ENCENDIDO (la 55, FAB: lo eligio el dueno el 15-12-2026); para lo que sigue se apaga todo, como antes
            Fv4Si("de fabrica: F8 encendido", RocolaOsFv4.Buscar);
            Fv4Si("de fabrica: F9 encendido", RocolaOsFv4.Vistazo);
            Fv4Si("de fabrica: se guarda lo que se pide", RocolaOsFv4.Guardar);
            Fv4Si("de fabrica: F21, F22 y F27 encendidos", RocolaOsFv4.Juntas && RocolaOsFv4.Semana && RocolaOsFv4.Hora);
            foreach (string k in new[] { RocolaOsFv4.KBuscar, RocolaOsFv4.KVistazo, RocolaOsFv4.KGuardar, RocolaOsFv4.KJuntas, RocolaOsFv4.KSemana, RocolaOsFv4.KHora }) RocolaOs.PonAjuste(k, "0");
            Fv4Si("apagadas a mano: F8, F9, guardar, F21, F22 y F27 apagados", !RocolaOsFv4.Buscar && !RocolaOsFv4.Vistazo && !RocolaOsFv4.Guardar && !RocolaOsFv4.Juntas && !RocolaOsFv4.Semana && !RocolaOsFv4.Hora);
            RocolaOsPedidas.Limpia();
            f.RocolaOsPedidaApunta(new PlayItem { Song = new Track { Path = "/musica/a.mp3" } }, 1);
            Fv4Si("apagado: pedir una cancion no apunta nada", RocolaOsPedidas.Cuantas == 0 && !System.IO.File.Exists(RocolaOsPedidasArchivo()));
            bool truena = false; try { f.RocolaOsPedidaApunta(null, 0); } catch { truena = true; }
            Fv4Si("apuntar nunca truena (ni con una pedida nula)", !truena);

            // ---- 1) F8: buscar un ajuste
            Fv4Si("normaliza: «Noche Ácida, Música» -> «" + UnicaNormaliza("Noche Ácida, Música") + "» (sin acentos, sin la c: la C es la moneda)", UnicaNormaliza("Noche Ácida, Música") == "nohe aida musia");
            UnicaVentana v = new UnicaVentana(f);
            int nIdx = v.PruebaIndice();
            Fv4Si("el indice de F8 tiene " + nIdx + " cosas", nIdx > 100);
            Fv4Si("con F9 apagado la ventana abre en la primera seccion, como siempre (" + v.Dlg.Text + ")", !v.Dlg.Text.EndsWith("De un vistazo"));
            List<string> r = v.PruebaBusca("nohe");
            Fv4Si("«nohe» encuentra " + r.Count + (r.Count > 0 ? ", la primera: " + r[0] : ""), r.Count > 0 && UnicaNormaliza(r[0].Split('|')[0]).Contains("nohe"));
            List<string> r2 = v.PruebaBusca("noche");
            Fv4Si("«noche» (si alguien la escribe con c) da lo mismo que «nohe»", string.Join("\n", r) == string.Join("\n", r2));
            Fv4Si("«zzqxw» no encuentra nada", v.PruebaBusca("zzqxw").Count == 0);
            List<string> rv = v.PruebaBusca("volumen");
            Fv4Si("«volumen» encuentra " + rv.Count, rv.Count > 0);
            if (r.Count > 0)
            {
                string pieza = r[0].Split('|')[2].Trim();
                string va = v.PruebaVa("nohe", 0);
                Fv4Si("elegir el primero de «nohe» lleva a la pagina de su mando: " + va, va.EndsWith(" | " + pieza));
            }
            int malos = 0, apagados = 0; string malo = "";
            foreach (string q in new[] { "volumen", "spotify", "hora", "pantalla", "disco", "letra" })
            {
                List<string> rq = v.PruebaBusca(q);
                for (int k = 0; k < rq.Count && k < 12; k++)
                {
                    string pz = rq[k].Split('|')[2].Trim();
                    string va = v.PruebaVa(q, k);
                    if (va.Contains("(apagado)")) apagados++;
                    if (!va.EndsWith(" " + pz)) { malos++; if (malo.Length == 0) malo = q + " #" + k + ": " + rq[k] + " -> " + va; Console.WriteLine("      no llega: " + q + " #" + k + ": " + rq[k] + " -> " + va); }
                }
            }
            Fv4Si("cada resultado de 6 busquedas lleva a la pagina de su mando (" + malos + " que no" + (malo.Length > 0 ? "; " + malo : "") + "; " + apagados + " estan apagados con este Form1 sin construir: se ensenan sin foco)", malos == 0);
            // en la misma ventana: lo que un interruptor acaba de ensenar se encuentra, y lo que esconde ya no
            const string hf = "Viernes y s\u00e1bado desde las";
            Predicate<string> esHf = x => x.StartsWith(hf, StringComparison.Ordinal);
            bool antesHf = v.PruebaBusca("viernes").Exists(esHf);
            RocolaOs.PonAjuste("noche_finde", "1");
            bool conHf = v.PruebaBusca("viernes").Exists(esHf);
            RocolaOs.PonAjuste("noche_finde", "0");
            bool sinHf = v.PruebaBusca("viernes").Exists(esHf);
            Fv4Si("\u00ab" + hf + "\u00bb con \u00abOtro horario\u00bb apagado, encendido y apagado: " + antesHf + ", " + conHf + ", " + sinHf, !antesHf && conHf && !sinHf);
            v.Dispose();

            // ---- 2) F9: con su clave, la ventana abre en «De un vistazo»
            RocolaOs.PonAjuste(RocolaOsFv4.KVistazo, "1"); RocolaOs.PonAjuste(RocolaOsFv4.KBuscar, "1");
            Fv4Si("encendidos F8 y F9", RocolaOsFv4.Vistazo && RocolaOsFv4.Buscar);
            UnicaVentana v2 = new UnicaVentana(f);
            Fv4Si("con F9 la ventana abre en «De un vistazo» (" + v2.Dlg.Text + ")", v2.Dlg.Text.EndsWith("De un vistazo"));
            Fv4Si("y tiene la caja de buscar (F8)", v2.Dlg.PiezaLlamada("UnicaBuscar") != null);
            Fv4Si("y su boton en la columna", v2.Dlg.PiezaLlamada("UnicaSeccion:vistazo") != null);
            v2.VaASeccion(0);
            Fv4Si("de ahi se va a la primera seccion (" + v2.Dlg.Text + ")", !v2.Dlg.Text.EndsWith("De un vistazo"));
            v2.Dispose();
            RocolaOs.PonAjuste(RocolaOsFv4.KVistazo, "0"); RocolaOs.PonAjuste(RocolaOsFv4.KBuscar, "0");
            UnicaVentana v3 = new UnicaVentana(f);
            Fv4Si("apagados otra vez: ni caja ni boton", v3.Dlg.PiezaLlamada("UnicaBuscar") == null && v3.Dlg.PiezaLlamada("UnicaSeccion:vistazo") == null);
            v3.Dispose();

            // ---- 3) lo que se guarda
            DateTime t0 = new DateTime(2026, 12, 11, 22, 0, 0);   // un viernes en la noche
            RocolaOsPedidas.Limpia();
            RocolaOsPedidas.Apunta("/m/A.mp3", t0, 2);
            RocolaOsPedidas.Apunta("/m/B.mp3", t0.AddMinutes(3), 1);
            RocolaOsPedidas.Apunta("spotify:track:0abcDEF123", t0.AddMinutes(5), 0);
            RocolaOsPedidas.Apunta("/m/C.mp3", t0.AddMinutes(30), 0);       // 25 min sin creditos: otra tanda
            RocolaOsPedidas.Apunta("/m/D.mp3", t0.AddMinutes(100), 3);
            RocolaOsPedidas.Apunta("/m/E.mp3", t0.AddMinutes(150), 2);      // 50 min, pero quedaban creditos: la misma tanda
            RocolaOsPedidas.Apunta("/m/F.mp3", t0.AddMinutes(230), 1);      // 80 min: otra
            string tx = RocolaOsPedidas.Texto();
            string[] ls = tx.TrimEnd('\n').Split('\n');
            List<string> ps = new List<string>(); foreach (string l in ls) if (l.StartsWith("p|")) ps.Add(l);
            Fv4Si("7 pedidas apuntadas", RocolaOsPedidas.Cuantas == 7 && ps.Count == 7);
            string tandas = ""; foreach (string l in ps) tandas += l.Split('|')[2] + " ";
            Fv4Si("tandas: seguidas (10 min) y con creditos (60 min): " + tandas.Trim(), tandas.Trim() == "1 1 1 2 3 3 4");
            bool soloDatos = ls[0] == "pedidas=1";
            foreach (string l in ls)
            {
                if (l == "pedidas=1") continue;
                string[] c = l.Split('|');
                if (c[0] == "c") { if (c.Length != 3 || !(c[2].StartsWith("/") || c[2].StartsWith("spotify:track:"))) soloDatos = false; }
                else if (c[0] == "p") { if (c.Length != 4) soloDatos = false; foreach (string n in new[] { c[1], c[2], c[3] }) foreach (char ch in n) if (ch < '0' || ch > '9') soloDatos = false; }
                else soloDatos = false;
            }
            Fv4Si("el archivo solo tiene rutas o ids de Spotify y numeros", soloDatos);
            RocolaOsPedidas.Carga(ls, t0.AddMinutes(240));
            Fv4Si("leido de vuelta da el mismo archivo", RocolaOsPedidas.Texto() == tx);
            RocolaOsPedidas.Carga(ls, t0.AddDays(8));
            Fv4Si("a los 8 dias se va lo de Spotify (7 dias) y lo tuyo se queda (" + RocolaOsPedidas.Cuantas + ")", RocolaOsPedidas.Cuantas == 6 && !RocolaOsPedidas.Texto().Contains("spotify:"));
            RocolaOsPedidas.Carga(ls, t0.AddDays(57));
            Fv4Si("a los 57 dias no queda nada (56 dias)", RocolaOsPedidas.Cuantas == 0);
            // (la 65, I) la hora adelantada: 8 semanas de pedidas no se tiran por prender una vez en 2038
            RocolaOsPedidas.Limpia();
            for (int i = 0; i < 800; i++) RocolaOsPedidas.Apunta(i % 10 == 9 ? "spotify:track:x" + i : "/m/r" + (i % 90) + ".mp3", t0.AddMinutes(i * 72), 0);
            string[] ocho = RocolaOsPedidas.Texto().Split('\n'); DateTime fin = t0.AddMinutes(800 * 72);
            RocolaOsPedidas.Carga(ocho, new DateTime(2038, 1, 1)); int en2038 = RocolaOsPedidas.Cuantas; RocolaOsPedidas.Apunta("/m/r1.mp3", new DateTime(2038, 1, 1, 0, 5, 0), 0);
            string[] luego = RocolaOsPedidas.Texto().Split('\n'); RocolaOsPedidas.Carga(luego, fin);
            Fv4Si("con la hora en 2038 se quedan las 720 locales (" + en2038 + ") y con la hora buena siguen (" + RocolaOsPedidas.Cuantas + ")", en2038 == 720 && RocolaOsPedidas.Cuantas == 721);
            RocolaOsPedidas.Carga(ocho, fin.AddDays(20));
            Fv4Si("20 dias cerrado: vence lo de antes de 8 semanas, como siempre (" + RocolaOsPedidas.Cuantas + ")", RocolaOsPedidas.Cuantas > 400 && RocolaOsPedidas.Cuantas < 720);
            RocolaOsPedidas.Carga(new[] { "otra cosa", "p|x|y|z" }, t0);
            Fv4Si("un archivo raro no truena y queda vacio", RocolaOsPedidas.Cuantas == 0);
            RocolaOsPedidas.Limpia();
            for (int i = 0; i < 4100; i++) RocolaOsPedidas.Apunta("/m/t" + (i % 300) + ".mp3", t0.AddMinutes(i), 0);
            int bytes = RocolaOsPedidas.Texto().Length;
            Fv4Si("tope: de 4100 quedan " + RocolaOsPedidas.Cuantas + " (el archivo: " + bytes / 1024 + " KB)", RocolaOsPedidas.Cuantas == RocolaOsPedidas.Tope && bytes < 200 * 1024);

            // ---- 4) F21: lo que se pide junto (2 tandas distintas o mas)
            RocolaOsPedidas.Limpia();
            DateTime t1 = t0;
            Action<string[]> tanda = ks => { foreach (string k in ks) { RocolaOsPedidas.Apunta(k, t1, 0); t1 = t1.AddMinutes(2); } t1 = t1.AddMinutes(30); };
            tanda(new[] { "/m/A.mp3", "/m/B.mp3", "/m/C.mp3" });
            tanda(new[] { "/m/A.mp3", "/m/B.mp3" });
            tanda(new[] { "/m/A.mp3", "/m/C.mp3", "/m/D.mp3" });
            tanda(new[] { "/m/B.mp3", "/m/A.mp3", "/m/X.mp3" });
            tanda(new[] { "/m/A.mp3", "/m/D.mp3" });
            List<string> j = RocolaOsPedidas.Juntas("/m/A.mp3", 3, null);
            Fv4Si("con A: " + string.Join(", ", j) + " (B en 3 tandas, C y D en 2, X en 1: no)", string.Join(",", j) == "/m/B.mp3,/m/D.mp3,/m/C.mp3");
            List<string> j2 = RocolaOsPedidas.Juntas("/m/A.mp3", 3, k => k != "/m/B.mp3");
            Fv4Si("sin las que no sirven (en la cola, sin disco): " + string.Join(", ", j2), string.Join(",", j2) == "/m/D.mp3,/m/C.mp3");
            Fv4Si("con X (una sola tanda): nada", RocolaOsPedidas.Juntas("/m/X.mp3", 3, null).Count == 0);
            Fv4Si("una que nunca se pidio: nada", RocolaOsPedidas.Juntas("/m/nunca.mp3", 3, null).Count == 0);

            // ---- 5) F27: este dia de la noche y esta hora
            RocolaOsPedidas.Limpia();
            DateTime vie = new DateTime(2026, 12, 4, 22, 10, 0);   // viernes
            for (int s = 0; s < 3; s++)
                for (int i = 0; i < 6; i++)
                    for (int rep = 0; rep < 6 - i; rep++) RocolaOsPedidas.Apunta("/m/h" + i + ".mp3", vie.AddDays(-7 * s).AddMinutes(i * 7 + rep), 0);
            RocolaOsPedidas.Apunta("/m/otro-dia.mp3", vie.AddDays(-1), 0);   // jueves: no cuenta
            DateTime sab1 = new DateTime(2026, 12, 12, 0, 30, 0);   // sabado 0:30 = la noche del viernes, a una hora y media de las 22:xx: fuera
            DateTime vie23 = new DateTime(2026, 12, 11, 23, 0, 0);
            List<string> ph = RocolaOsPedidas.ParaHora(vie23, 6, null);
            Fv4Si("viernes 23:00: " + (ph == null ? "null" : string.Join(", ", ph)), ph != null && ph.Count == 6 && ph[0] == "/m/h0.mp3" && ph[5] == "/m/h5.mp3" && !ph.Contains("/m/otro-dia.mp3"));
            Fv4Si("sabado 0:30 (noche del viernes, fuera de la hora): pocos datos, null", RocolaOsPedidas.ParaHora(sab1, 6, null) == null);
            Fv4Si("jueves 23:00: null", RocolaOsPedidas.ParaHora(new DateTime(2026, 12, 10, 23, 0, 0), 6, null) == null);
            Fv4Si("si no hay 6 que sirvan: null", RocolaOsPedidas.ParaHora(vie23, 6, k => k != "/m/h5.mp3") == null);
            Fv4Si("titulo: «" + RocolaOsParaHoraTitulo(sab1) + "»", RocolaOsParaHoraTitulo(sab1) == "Los viernes a esta hora");
            RocolaOsPedidas.Limpia();

            // ---- 6) F22: desde 3, y sin pedir memoria al dibujar
            RocolaOsSemanaMarcaPrueba(null);
            Fv4Si("apagada: 0", RocolaOsSemanaVeces("/m/A.mp3") == 0);
            RocolaOsSemanaMarcaPrueba(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { "/m/A.mp3", 2 }, { "/m/B.mp3", 3 }, { "spotify:track:0abc", 11 } });
            Fv4Si("2 veces: no sale; 3: sale; Spotify 11: sale", RocolaOsSemanaVeces("/m/A.mp3") == 0 && RocolaOsSemanaVeces("/m/b.MP3") == 3 && RocolaOsSemanaVeces("spotify:track:0abc") == 11);
            Fv4Si("el texto: «" + RocolaOsSemanaTexto(3) + "»", RocolaOsSemanaTexto(3) == "3× ESTA SEMANA" && ReferenceEquals(RocolaOsSemanaTexto(3), RocolaOsSemanaTexto(3)));
            Fv4Si("la corta, para las tarjetas angostas: «" + RocolaOsSemanaCorto(9) + "»", RocolaOsSemanaCorto(9) == "9× SEMANA" && ReferenceEquals(RocolaOsSemanaCorto(9), RocolaOsSemanaCorto(9)));
            int suma = 0;
            for (int i = 0; i < 1000; i++) suma += RocolaOsSemanaVeces("/m/b.MP3") + RocolaOsSemanaTexto(11).Length + RocolaOsSemanaCorto(11).Length;
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100000; i++) suma += RocolaOsSemanaVeces("/m/b.MP3") + RocolaOsSemanaTexto(11).Length + RocolaOsSemanaCorto(11).Length + RocolaOsSemanaVeces("/m/nada.mp3");
            long pedido = GC.GetAllocatedBytesForCurrentThread() - antes;
            Fv4Si("100 000 vueltas de lo que se mira al dibujar piden " + pedido + " B (una sola vez, no por vuelta)", pedido < 1000 && suma > 0);
            RocolaOsSemanaMarcaPrueba(null);

            Console.WriteLine(fv4Mal == 0 ? "TODO BIEN: " + fv4Bien + " bien, 0 mal" : "HAY MAL: " + fv4Bien + " bien, " + fv4Mal + " mal");
            return fv4Mal == 0 ? 0 : 1;
        }
    }
}
