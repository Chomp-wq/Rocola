// (la 59, celular nuevo) LA MISMA ORDEN NO SE HACE DOS VECES. La pagina le pone a cada toque un numero (tq) y, si se pierde la respuesta, la
// vuelve a mandar con el MISMO: durante 60 s la rocola contesta lo mismo sin poner, saltar, quitar, mover ni meter el disco otra vez. El
// numero vale solo para ese telefono y esa ruta. Sin tq (la pagina de antes) o sin celular_nuevo, como siempre.
// (cel-1) la que ya empezo y va lenta contesta «sigue»: la pagina pregunta por su toque con «sabe=1» (solo se pregunta: con «sabe» NUNCA se hace nada).
// (cel-2, 23-12-2026) SI LA ROCOLA SE REABRE A MEDIA ORDEN. Antes los toques vivian solo en memoria y la que reenviaba la pagina se hacia otra vez
// (dos discos, dos saltos). Ahora el hilo de la pantalla apunta en /run (memoria, no toca el disco: rocola-c59-toques) «E» ANTES de hacer la orden y
// «H» al acabarla. Al reabrir se leen: una «H» contesta que ya quedo, y una «E» sin «H» (se cerro a la mitad: no se sabe hasta donde llego) NO se
// repite: dice la verdad y que se mire. Un renglon: letra, huella del toque, cuando (ms desde que prendio el equipo), codigo y motivo.
// (24-12-2026) Y SI SE PUEDE SABER, SE DICE. La «E» lleva ademas la hora en que empezo. Las ordenes de la fila (poner, un disco, quitar, mover, saltar...)
// viven en rocola_estado.txt, que dice de cuando es: si lo que se encontro guardado al reabrir es de ANTES de la orden, no quedo nada de ella y se
// contesta «no quedo, puedes repetirlo». Si es de despues pudo quedar entera o a medias: se queda lo de arriba. (Sin saberlo de cierto -aun no se habia
// restaurado lo de antes, u otra orden que no es de la fila-, tambien lo de arriba.)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal sealed class RocolaOsC59Toque
    {
        internal string K; internal long Desde, Hora; internal bool Empezo, Listo, DeAntes; internal int Codigo; internal string Cuerpo, Mal;
        internal void Empieza() { RocolaOsC59Repetida.Empezo(this); }
        internal void Acaba(int codigo, string mal, string cuerpo) { RocolaOsC59Repetida.Acabo(this, codigo, mal, cuerpo); }
    }

    internal static class RocolaOsC59Repetida
    {
        internal const int Dura = 60000, EsperaMs = 10000;   // (la pagina espera 12 s)
        internal const string AMedias = "La rocola se reabrió mientras lo hacía. Mira si ya quedó antes de repetir.", NoSeSabe = "No se sabe si quedó. Mira la rocola antes de repetir.",
            NoQuedo = "La rocola se reabrió antes de hacerlo y no quedó. Puedes repetirlo.";
        private static readonly Dictionary<string, RocolaOsC59Toque> hechas = new Dictionary<string, RocolaOsC59Toque>(StringComparer.Ordinal);
        private static string Archivo { get { return RocolaOs.Run("rocola-c59-toques"); } }
        private static bool leido, falloDicho; private static int renglones;

        internal delegate string Hace(RocolaOsC59Toque toque, out int codigo, out string mal, out Action despues);

        // quien: el telefono. Repetida: lo guardado y despues = null (codigo 200 sin cuerpo: ya quedo, antes de reabrirse la rocola). Un «demasiado
        // rapido» (429) no se guarda: no se hizo nada. codigo Sigue (RocolaOsTelefonoMando): ya empezo y no ha acabado.
        internal static string Una(string quien, string ruta, string tq, long ahora, Hace hace, out int codigo, out string mal, out Action despues, bool sabe = false)
        {
            despues = null;
            if (string.IsNullOrEmpty(tq) || tq.Length > 40)
            {
                if (sabe) { codigo = 409; mal = NoSeSabe; return null; }   // (tambien si acaban de apagar celular_nuevo: preguntar nunca hace nada)
                return hace(null, out codigo, out mal, out despues);
            }
            string k = Huella(quien + "|" + ruta + "|" + tq);
            RocolaOsC59Toque e;
            lock (hechas)
            {
                Lee(ahora);
                if (!hechas.TryGetValue(k, out e) || ((e.Listo || e.DeAntes) && ahora - e.Desde >= Dura))
                {
                    if (sabe) { codigo = 409; mal = NoSeSabe; return null; }
                    if (hechas.Count >= 64) Limpia(ahora);
                    e = new RocolaOsC59Toque { K = k, Desde = ahora }; hechas[k] = e;
                }
                else
                {
                    if (e.DeAntes && !e.Listo) { codigo = 409; mal = SeSabeQueNo(e.Hora, Form1.RocolaOsEstadoDe, ruta) ? NoQuedo : AMedias; return null; }
                    // la primera aun va en camino
                    long hasta = Environment.TickCount64 + EsperaMs, falta;
                    while (!e.Listo && (falta = hasta - Environment.TickCount64) > 0) Monitor.Wait(hechas, (int)falta);
                    codigo = e.Listo ? e.Codigo : RocolaOsTelefonoMando.Sigue; mal = e.Listo ? e.Mal : RocolaOsTelefonoMando.YaVa;
                    return e.Listo ? e.Cuerpo : null;
                }
            }
            string c = null; codigo = 503; mal = "La rocola no contesta.";
            try { c = hace(e, out codigo, out mal, out despues); }
            finally
            {
                lock (hechas)
                {
                    if (codigo != RocolaOsTelefonoMando.Sigue && !e.Listo) { e.Codigo = codigo; e.Mal = mal; e.Cuerpo = c; e.Listo = true; }   // (Sigue: el resultado lo deja Acabo)
                    if (codigo == 429) hechas.Remove(k);
                    Monitor.PulseAll(hechas);
                }
            }
            return c;
        }

        // en el hilo de la pantalla, justo antes de hacerla
        internal static void Empezo(RocolaOsC59Toque e)
        {
            Form1 f = RocolaOs.LaRocola; long hora = f != null && f.RocolaOsEstadoRestaurado ? DateTime.Now.Ticks : 0;   // (0: lo de antes aun no se restaura y se sigue guardando con su hora vieja: no se sabria)
            lock (hechas) { if (e.Empezo || e.Listo) return; e.Empezo = true; e.Hora = hora; Apunta('E', e); }   // (Listo: la repetida que se junto cuando la primera ya acababa; una «E» despues de su «H» diria que quedo a medias)
        }
        // lo guardado que encontro esta rocola al abrir (de) es de antes de que empezara (hora) esa orden de la fila: no quedo
        internal static bool SeSabeQueNo(long hora, long de, string ruta) { return hora > 0 && de > 0 && de < hora && RocolaOsTelefonoMando.EsDeLaFila(ruta); }
        // en el hilo de la pantalla, al acabarla (haya o no quien espere la respuesta)
        internal static void Acabo(RocolaOsC59Toque e, int codigo, string mal, string cuerpo)
        {
            lock (hechas)
            {
                if (!e.Listo) { e.Codigo = codigo; e.Mal = mal; e.Cuerpo = cuerpo; e.Listo = true; e.Desde = Environment.TickCount64; }
                Apunta('H', e);
                Monitor.PulseAll(hechas);
            }
        }
        private static void Limpia(long ahora)
        {
            List<string> viejas = new List<string>();
            foreach (KeyValuePair<string, RocolaOsC59Toque> x in hechas) if ((x.Value.Listo || x.Value.DeAntes) && ahora - x.Value.Desde >= Dura) viejas.Add(x.Key);
            foreach (string k in viejas) hechas.Remove(k);
            if (hechas.Count < 256) return;   // (con tope: hasta 5 telefonos y 5 ordenes por segundo; la que aun se esta haciendo no se olvida)
            viejas.Clear(); foreach (KeyValuePair<string, RocolaOsC59Toque> x in hechas) if (x.Value.Listo) viejas.Add(x.Key);
            foreach (string k in viejas) hechas.Remove(k);
        }

        // ---------------------------------------------------------------- el archivo de /run (con hechas tomado)
        private static string Huella(string s)
        {
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(s)), 0, 12);
        }
        private static string Renglon(char que, RocolaOsC59Toque e)
        {
            return que + "\t" + e.K + "\t" + e.Desde.ToString(CultureInfo.InvariantCulture) + "\t" + (que == 'H' ? e.Codigo : 0).ToString(CultureInfo.InvariantCulture) + "\t"
                + (que == 'H' ? (e.Mal ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ') : e.Hora.ToString(CultureInfo.InvariantCulture)) + "\n";
        }
        private static void Apunta(char que, RocolaOsC59Toque e)
        {
            try
            {
                if (renglones >= 400)   // (se junta: solo lo que aun vale)
                {
                    StringBuilder b = new StringBuilder(); renglones = 0; long ahora = Environment.TickCount64;
                    foreach (RocolaOsC59Toque x in hechas.Values) if ((x.Empezo || x.DeAntes) && !ReferenceEquals(x, e) && ahora - x.Desde < Dura) { b.Append(Renglon(x.Listo ? 'H' : 'E', x)); renglones++; }
                    File.WriteAllText(Archivo + ".n", b.ToString()); File.Move(Archivo + ".n", Archivo, true);
                }
                File.AppendAllText(Archivo, Renglon(que, e)); renglones++;
            }
            catch (Exception ex) { if (!falloDicho) { falloDicho = true; RocolaOs.Falla(RocolaOsTelefono.Nombre, "apuntar los toques en /run", ex); } }   // (una vez; sigue valiendo lo de la memoria)
        }
        private static void Lee(long ahora)
        {
            if (leido) return;
            leido = true;
            try
            {
                if (!File.Exists(Archivo)) return;
                foreach (string l in File.ReadAllLines(Archivo))
                {
                    renglones++;
                    string[] c = l.Split('\t'); long d; int cod;
                    if (c.Length != 5 || (c[0] != "E" && c[0] != "H") || c[1].Length != 24 || !long.TryParse(c[2], NumberStyles.None, CultureInfo.InvariantCulture, out d) || !int.TryParse(c[3], NumberStyles.None, CultureInfo.InvariantCulture, out cod)) continue;
                    if (ahora - d >= Dura || d > ahora + Dura) { hechas.Remove(c[1]); continue; }   // (viejo, o de otro arranque del equipo)
                    if (cod == 429) { hechas.Remove(c[1]); continue; }
                    long hora; bool h = c[0] == "H"; if (h || !long.TryParse(c[4], NumberStyles.None, CultureInfo.InvariantCulture, out hora)) hora = 0;
                    hechas[c[1]] = new RocolaOsC59Toque { K = c[1], Desde = d, Hora = hora, Empezo = true, DeAntes = true, Listo = h, Codigo = cod, Mal = h && c[4].Length > 0 ? c[4] : null };
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "leer los toques de /run", ex); }
        }
        // (solo las pruebas) como si el programa se cerrara y se abriera otra vez
        internal static void ReabrePrueba() { lock (hechas) { hechas.Clear(); leido = false; renglones = 0; } }
    }
}
