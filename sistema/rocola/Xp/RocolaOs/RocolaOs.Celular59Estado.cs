// (la 59, celular nuevo) AL REABRIRSE se conserva QUIEN PUSO cada cancion del celular y EL ORDEN DE ANTES del aleatorio. Van en
// rocola_estado.txt como renglones de mas al final, que un programa de antes se salta: «quien=N|nombre» y «orden=N|K», con N el numero
// (desde 0) del renglon sonando=/cola= al que se refieren. Con celular_nuevo=0 no se escribe nada (el archivo es el de siempre).
using System;
using System.Collections.Generic;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        // g2164 (Codigo/Form1.Datos.cs, SaveState): el texto del estado, con lo de mas
        private string RocolaOsC59EstadoEscribe(string texto) { return RocolaOsEstadoMarca(C59EstadoEscribe(texto)); }   // (y sus renglones de «entero»: RocolaOs.EstadoVivo.cs)
        private string C59EstadoEscribe(string texto)
        {
            if (!RocolaOsC59.Activa) return texto;
            try
            {
                // lo de ahora son los ULTIMOS renglones: la que suena (si se guarda) y la cola
                List<PlayItem> ahora = new List<PlayItem>();
                if (nowPlaying != null && !EsMudaDiag(nowPlaying) && RocolaOsCasaSeGuarda(nowPlaying)) ahora.Add(nowPlaying);
                foreach (PlayItem it in queue) if (RocolaOsCasaSeGuarda(it)) ahora.Add(it);
                int renglones = 0;
                foreach (string s in texto.Split('\n')) if (s.StartsWith("sonando=", StringComparison.Ordinal) || s.StartsWith("cola=", StringComparison.Ordinal)) renglones++;
                int primero = renglones - ahora.Count;
                if (primero < 0) return texto;
                StringBuilder b = new StringBuilder(texto);
                // lo de antes del apagon que aun no se restaura: sus renglones de mas valen igual (van primero en el archivo)
                string[] antes = EstadoPorRestaurar();
                if (antes != null) foreach (string s in antes) if (s.StartsWith("quien=", StringComparison.Ordinal) || s.StartsWith("orden=", StringComparison.Ordinal)) b.Append(s).Append("\r\n");
                for (int i = 0; i < ahora.Count; i++)
                {
                    TfMarca m = TfDe(ahora[i], false);
                    if (m != null && m.Tel && m.Quien.Length > 0) b.Append("quien=").Append(primero + i).Append('|').Append(m.Quien.Replace('\r', ' ').Replace('\n', ' ')).Append("\r\n");
                    int k = c59Orden != null ? c59Orden.IndexOf(ahora[i]) : -1;
                    if (k >= 0) b.Append("orden=").Append(primero + i).Append('|').Append(k).Append("\r\n");
                }
                return b.ToString();
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar quien puso cada una", ex); return texto; }
        }

        // g2165 (RestoreState, con lo ya armado): se le devuelve a cada una su nombre y el orden de antes
        private void RocolaOsC59EstadoLee(string[] lineas, PlayItem sonando, List<PlayItem> cola)
        {
            if (!RocolaOsC59.Activa) return;
            try
            {
                List<PlayItem> libres = new List<PlayItem>(cola);
                Dictionary<int, PlayItem> de = new Dictionary<int, PlayItem>();
                int n = 0;
                foreach (string s in lineas)
                {
                    bool ahora = s.StartsWith("sonando=", StringComparison.Ordinal);
                    if (!ahora && !s.StartsWith("cola=", StringComparison.Ordinal)) continue;
                    string v = s.Substring(s.IndexOf('=') + 1);
                    if (v.Length >= 3 && v[1] == '|')
                    {
                        string ruta = v.Substring(2);
                        if (ahora && sonando != null && string.Equals(sonando.PathKey(), ruta, StringComparison.OrdinalIgnoreCase)) de[n] = sonando;
                        else if (!ahora)
                        {
                            // en orden: las que no se pudieron armar no estan en la lista
                            int j = libres.FindIndex(x => string.Equals(x.PathKey(), ruta, StringComparison.OrdinalIgnoreCase));
                            if (j >= 0) { de[n] = libres[j]; libres.RemoveAt(j); }
                        }
                    }
                    n++;
                }
                SortedDictionary<int, PlayItem> orden = new SortedDictionary<int, PlayItem>();
                foreach (string s in lineas)
                {
                    bool quien = s.StartsWith("quien=", StringComparison.Ordinal);
                    if (!quien && !s.StartsWith("orden=", StringComparison.Ordinal)) continue;
                    int raya = s.IndexOf('|'), i, k; PlayItem it;
                    if (raya < 0 || !int.TryParse(s.Substring(6, raya - 6), out i) || !de.TryGetValue(i, out it)) continue;
                    if (quien) { TfMarca m = TfDe(it, false); if (m != null && m.Tel) m.Quien = s.Substring(raya + 1); }
                    else if (int.TryParse(s.Substring(raya + 1), out k)) orden[k] = it;
                }
                if (orden.Count > 0)
                {
                    c59Orden = new List<PlayItem>(orden.Values);
                    // tras un apagon /run viene vacio: hay orden guardado porque el aleatorio estaba encendido; sin esto no habria como regresarlo
                    C59ModosLee();
                    if (c59Aleatorio == 0) { c59Aleatorio = 1; C59ModosGuarda(); }
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "devolver quien puso cada una", ex); }
        }
    }
}
