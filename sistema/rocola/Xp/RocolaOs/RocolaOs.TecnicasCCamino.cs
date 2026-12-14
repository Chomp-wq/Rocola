// ROCOLA OS (la 55, TEC): LA TECNICA 13, EL CAMINO HASTA EL SU-1. SOLO MIRA: comprueba y deja a la vista (un renglon en Ctrl+F3 -> Bocinas y el detalle en su hoja)
// que la musica llega al convertidor USB sin conversiones escondidas: por hw: directo (sin plug ni dmix), a la frecuencia exacta (44 100 Hz: sin el remuestreo de
// ALSA) y en el formato mas ancho que acepta la tarjeta (S32_LE: los 24 bits utiles, sin bajarlos a 16), comparado con lo que dice el nucleo del aparato
// (/proc/asound/cardN/stream0: los formatos y las frecuencias que acepta; y pcmNp/sub0/hw_params: lo que ALSA abrio de verdad) y la guia corta de las perillas.
// Por el codigo, la salida nueva ya pide todo exacto (RocolaOs.SalidaNuevaAlsa.cs: set_rate_resample 0, el formato elegido por la tarjeta, nombre hw:); si la
// tarjeta no lo acepta, el respaldo lo apunta (SalidaNueva.Respaldo) y este renglon lo dice: no hay conversion escondida que arreglar, y lo que no se puede
// (una tarjeta que solo da 48 kHz) se dice tal cual. No cambia ni un byte de lo que suena.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    internal sealed class RocolaOsCaminoInfo
    {
        internal bool Ok;                                 // sin ningun «OJO»
        internal string Linea = "";                       // el renglon de la pagina
        internal readonly List<string> Detalle = new List<string>();   // lo que dice la hoja
    }

    internal static class RocolaOsTecnicasCamino
    {
        // de /proc/asound/cardN/stream0 (la seccion Playback): los formatos y las frecuencias que acepta, de todos sus Altset
        internal static void ParseaStream0(string[] ls, out HashSet<string> formatos, out HashSet<int> tasas)
        {
            formatos = new HashSet<string>(); tasas = new HashSet<int>();
            bool enPlay = false;
            foreach (string l0 in ls)
            {
                string l = l0.Trim();
                if (l0.Length > 0 && !char.IsWhiteSpace(l0[0])) { enPlay = l.StartsWith("Playback:", StringComparison.Ordinal); continue; }
                if (!enPlay) continue;
                if (l.StartsWith("Format:", StringComparison.Ordinal)) formatos.Add(l.Substring(7).Trim());
                else if (l.StartsWith("Rates:", StringComparison.Ordinal))
                {
                    foreach (string t in l.Substring(6).Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        int n; int a = t.IndexOf('-');
                        if (a > 0) { int lo, hi; if (int.TryParse(t.Substring(0, a), NumberStyles.None, CultureInfo.InvariantCulture, out lo) && int.TryParse(t.Substring(a + 1), NumberStyles.None, CultureInfo.InvariantCulture, out hi)) { if (lo <= 44100 && 44100 <= hi) tasas.Add(44100); tasas.Add(lo); tasas.Add(hi); } }
                        else if (int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out n)) tasas.Add(n);
                    }
                }
            }
        }
        // de .../pcmNp/sub0/hw_params: «format: S32_LE», «rate: 44100 (44100/1)»; null si esta cerrada
        internal static void ParseaHwParams(string[] ls, out string formato, out int tasa)
        {
            formato = null; tasa = 0;
            foreach (string l0 in ls)
            {
                string l = l0.Trim();
                if (l.StartsWith("format:", StringComparison.Ordinal)) formato = l.Substring(7).Trim();
                else if (l.StartsWith("rate:", StringComparison.Ordinal)) { string r = l.Substring(5).Trim(); int e = r.IndexOf(' '); int.TryParse(e > 0 ? r.Substring(0, e) : r, NumberStyles.None, CultureInfo.InvariantCulture, out tasa); }
            }
        }

        // LA CUENTA (pura): lo que abrio la salida y lo que dice el nucleo
        internal static RocolaOsCaminoInfo Evalua(bool abierta, string pcm, string respaldo, int formato, int tasa, bool usb, string tarjeta, string controlHw,
            HashSet<string> formatosTarjeta, HashSet<int> tasasTarjeta, string hwFormato, int hwTasa)
        {
            RocolaOsCaminoInfo c = new RocolaOsCaminoInfo();
            if (!abierta) { c.Linea = "Sin tarjeta abierta ahora: no hay camino que comprobar."; c.Detalle.Add(c.Linea); return c; }
            bool ok = true;
            string quien = (tarjeta.Length > 0 ? tarjeta : pcm) + (usb ? " (USB)" : "");
            string nf = SalidaNuevaPcm.NombreFormato(formato);
            bool directo = pcm.StartsWith("hw:", StringComparison.Ordinal) && (respaldo ?? "").Length == 0;
            c.Detalle.Add("Salida: " + quien + " por " + pcm + (directo ? " (directo: sin plug ni dmix)." : "."));
            if (!directo) { ok = false; c.Detalle.Add("OJO: la salida no es directa" + ((respaldo ?? "").Length > 0 ? " (" + respaldo + ")" : "") + ": ALSA puede estar convirtiendo la frecuencia o el formato."); }
            c.Detalle.Add("Formato y frecuencia con los que abrió: " + nf + " a " + tasa.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ') + " Hz.");
            if (tasa != 44100) { ok = false; c.Detalle.Add("OJO: la música va a 44 100 Hz y la tarjeta abrió a " + tasa + ": alguien la está remuestreando."); }
            if (formatosTarjeta != null && formatosTarjeta.Count > 0)
            {
                string ancho = formatosTarjeta.Contains("S32_LE") ? "S32_LE" : formatosTarjeta.Contains("S24_3LE") ? "S24_3LE" : formatosTarjeta.Contains("S24_LE") ? "S24_LE" : "S16_LE";
                c.Detalle.Add("La tarjeta dice que acepta: " + string.Join(", ", new List<string>(formatosTarjeta)) + (tasasTarjeta != null && tasasTarjeta.Count > 0 ? "; frecuencias " + Lista(tasasTarjeta) : "") + ".");
                if (nf != ancho && formatosTarjeta.Contains("S32_LE") && formato != SalidaNuevaPcm.S32_LE) { ok = false; c.Detalle.Add("OJO: la tarjeta acepta S32_LE y la rocola abrió " + nf + ": se están perdiendo bits."); }
                else if (nf != "S32_LE" && !formatosTarjeta.Contains("S32_LE")) c.Detalle.Add("(El formato más ancho que da esta tarjeta es " + ancho + ": lo da la tarjeta, no hay conversión de más.)");
                if (tasasTarjeta != null && tasasTarjeta.Count > 0 && !tasasTarjeta.Contains(44100)) { ok = false; c.Detalle.Add("OJO: la tarjeta no acepta 44 100 Hz: ALSA tiene que remuestrear (con 'plug' lo hace mal)."); }
            }
            else if (usb) c.Detalle.Add("(El núcleo no dio la lista de formatos de la tarjeta: no se pudo comparar.)");
            if (hwFormato != null)
            {
                c.Detalle.Add("ALSA dice que tiene abierto: " + hwFormato + (hwTasa > 0 ? " a " + hwTasa + " Hz" : "") + ".");
                if ((hwFormato != nf && hwFormato.Length > 0) || (hwTasa > 0 && hwTasa != tasa)) { ok = false; c.Detalle.Add("OJO: lo que ALSA abrió no es lo que la rocola pidió."); }
            }
            if (controlHw != null && controlHw.Length > 0) c.Detalle.Add("Volumen de la tarjeta: " + controlHw + ".");
            c.Ok = ok;
            c.Linea = ok
                ? "Camino directo al " + (usb ? "convertidor USB" : "sonido") + ": " + nf + " a 44 100 Hz por " + (pcm.StartsWith("hw:", StringComparison.Ordinal) ? "hw:" : pcm) + ", sin conversiones."
                : "OJO con el camino: " + PrimerOjo(c.Detalle);
            return c;
        }
        private static string PrimerOjo(List<string> d) { foreach (string s in d) if (s.StartsWith("OJO: ", StringComparison.Ordinal)) return s.Substring(5); return "mira el detalle."; }
        private static string Lista(HashSet<int> t) { List<int> l = new List<int>(t); l.Sort(); List<string> s = new List<string>(); foreach (int v in l) s.Add(v.ToString(CultureInfo.InvariantCulture)); return string.Join(", ", s); }

        // LA GUIA DE LAS PERILLAS
        internal static readonly string[] Guia =
        {
            "En la rocola: el volumen digital (los botones) se queda como lo pongas; ya no hay otro volumen en el camino.",
            "En el SMSL SU-1: no tiene perilla de volumen (salida fija de 2 V): no hay nada que tocar.",
            "En el amplificador: las perillas de la rocola (A y B) casi al tope, subidas por igual hasta donde quieras oír el local sin que se prenda la luz de recorte.",
            "Las perillas de micrófono, en cero si no se usan: cada una abierta suma ruido.",
            "Si falta volumen con las perillas casi al tope, sube el nivel en la rocola (Ctrl+F3 → Bocinas → Volumen fijo), nunca el amplificador más allá del recorte.",
        };

        // LO DE AHORA (se vuelve a leer cada 3 s como mucho: son archivos chicos de /proc)
        private static RocolaOsCaminoInfo ultimo; private static long ultimoMs = long.MinValue;
        internal static RocolaOsCaminoInfo Ahora()
        {
            long ahora = Environment.TickCount64;
            RocolaOsCaminoInfo u = ultimo;
            if (u != null && ahora - ultimoMs < 3000) return u;
            string raiz = null; try { raiz = Environment.GetEnvironmentVariable("ROCOLA_ASOUND"); } catch { }
            if (string.IsNullOrEmpty(raiz)) raiz = "/proc/asound";
            HashSet<string> fs = null; HashSet<int> ts = null; string hf = null; int ht = 0;
            int t = SalidaNueva.TarjetaNumero, d = SalidaNueva.Dispositivo;
            if (SalidaNueva.Abierta && t >= 0)
            {
                try
                {
                    string s0 = Path.Combine(raiz, "card" + t.ToString(CultureInfo.InvariantCulture), "stream0");
                    if (File.Exists(s0)) ParseaStream0(File.ReadAllLines(s0), out fs, out ts);
                    string hp = Path.Combine(raiz, "card" + t.ToString(CultureInfo.InvariantCulture), "pcm" + Math.Max(0, d).ToString(CultureInfo.InvariantCulture) + "p", "sub0", "hw_params");
                    if (File.Exists(hp)) { string[] l = File.ReadAllLines(hp); if (l.Length > 1) ParseaHwParams(l, out hf, out ht); }
                }
                catch { }
            }
            u = Evalua(SalidaNueva.Abierta, SalidaNueva.PcmNombre ?? "", SalidaNueva.Respaldo ?? "", SalidaNueva.FormatoAbierto, SalidaNueva.TasaAbierta, SalidaNueva.TarjetaUsb,
                SalidaNueva.TarjetaNombre ?? "", SalidaNueva.ControlHw ?? "", fs, ts, hf, ht);
            ultimo = u; ultimoMs = ahora;
            return u;
        }
    }
}
