// (la 55, B28) LA COPIA RAPIDA DE rocola_huecos.txt (lo comun y las reglas: RocolaOs.TablasRapida.cs). La tabla es un diccionario normal (solo la
// toca el hilo de los huecos): se recorre en el orden en que llego cada ruta, asi que la copia guarda los renglones en ese orden con lo que quedo
// al final de cada uno, y al leerla se meten en ese orden: el diccionario queda igual.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    internal static partial class RocolaOsHuecos
    {
        // LEER LA TABLA en 'd' (la de la rocola o la de una prueba), como RocolaOsMedidaTabla.CargaTabla
        internal static void CargaTabla(string texto, string rapida, Dictionary<string, Entrada> d, out int lineas, out long desde, out int nuevos, out bool entero, out bool delBak)
        {
            int rg = 0;
            desde = rapida == null ? 0 : LeeRapida(rapida, texto, d, out rg);
            int n = 0;
            RocolaOsRenglonTexto al = delegate (ReadOnlySpan<char> l)
            {
                n++;
                Span<int> ini = stackalloc int[16], fin = stackalloc int[16];
                int nc = RocolaOsTexto.Campos(l, '\t', ini, fin);
                if (nc < 8) return;
                Entrada x = new Entrada();
                long.TryParse(l.Slice(ini[1], fin[1] - ini[1]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Tam);
                long.TryParse(l.Slice(ini[2], fin[2] - ini[2]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Fecha);
                int.TryParse(l.Slice(ini[3], fin[3] - ini[3]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Alg);
                long.TryParse(l.Slice(ini[4], fin[4] - ini[4]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Cuadros);
                long.TryParse(l.Slice(ini[5], fin[5] - ini[5]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Candidatas);
                long.TryParse(l.Slice(ini[6], fin[6] - ini[6]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Huecos);
                int.TryParse(l.Slice(ini[7], fin[7] - ini[7]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.DecimasDb);
                d[RocolaOsRutas.De(l.Slice(ini[0], fin[0] - ini[0]))] = x;   // (la 55, PM) la misma cadena que la ruta de la biblioteca
            };
            delBak = false;
            try
            {
                if (desde > 0) RocolaOsTexto.LeeRenglonesDesde(texto, desde, al, out entero);
                else RocolaOsTexto.LeeRenglones(texto, al, out entero, out delBak);
            }
            finally { nuevos = n; lineas = rg + n; }
        }

        private static long LeeRapida(string rapida, string texto, Dictionary<string, Entrada> d, out int rg)
        {
            List<KeyValuePair<string, Entrada>> l = null;
            long cubre = RocolaOsTablaRapida.Huecos.Lee(rapida, texto, out rg, delegate (BinaryReader br, int n)
            {
                l = new List<KeyValuePair<string, Entrada>>(Math.Min(n, 65536));   // (sin reservar de golpe lo que diga una copia estropeada)
                for (int i = 0; i < n; i++)
                {
                    string r = RocolaOsTablaRapida.LeeRuta(br);
                    if (r == null) return false;
                    Entrada x = new Entrada();
                    x.Tam = br.ReadInt64(); x.Fecha = br.ReadInt64(); x.Alg = br.ReadInt32(); x.Cuadros = br.ReadInt64(); x.Candidatas = br.ReadInt64(); x.Huecos = br.ReadInt64(); x.DecimasDb = br.ReadInt32();
                    l.Add(new KeyValuePair<string, Entrada>(r, x));
                }
                return true;
            });
            if (cubre <= 0) { rg = 0; return 0; }
            foreach (KeyValuePair<string, Entrada> kv in l) d[kv.Key] = kv.Value;
            return cubre;
        }

        private static void DespuesDeCargar(string rapida, long libre, int lineas, long desde, int nuevos, bool entero, bool delBak, bool compactada, long ms)
        {
            RocolaOsTablaRapida.Huecos.Despues(Ruta, rapida, libre, desde, nuevos, entero, delBak, compactada, ms, porRuta.Count, "archivos",
                delegate (long largo, out long bytes, out string motivo) { return EscribeRapida(rapida, Ruta, largo, porRuta, lineas, out bytes, out motivo); });
        }

        // LA COPIA de lo que hay en 'd' (recien leida de 'texto', que media 'largo'), en su orden
        internal static bool EscribeRapida(string rapida, string texto, long largo, Dictionary<string, Entrada> d, int lineas, out long bytes, out string motivo)
        {
            return RocolaOsTablaRapida.Huecos.Escribe(rapida, texto, largo, lineas, d.Count, delegate (BinaryWriter w)
            {
                foreach (KeyValuePair<string, Entrada> kv in d)
                {
                    Entrada x = kv.Value;
                    RocolaOsTablaRapida.Cad(w, kv.Key);
                    w.Write(x.Tam); w.Write(x.Fecha); w.Write(x.Alg); w.Write(x.Cuadros); w.Write(x.Candidatas); w.Write(x.Huecos); w.Write(x.DecimasDb);
                }
            }, null, out bytes, out motivo);
        }
    }
}
