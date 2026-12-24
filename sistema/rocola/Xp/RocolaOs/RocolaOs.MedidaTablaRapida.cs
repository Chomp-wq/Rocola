// (la 55, B28) LA COPIA RAPIDA DE rocola_medida_nueva.txt (lo comun y las reglas: RocolaOs.TablasRapida.cs). La tabla es un diccionario
// concurrente: se recorre segun el orden en que llego cada llave (cadena y ruta), asi que la copia guarda las medidas en ese orden (la primera vez
// que cada llave aparecio en el texto) con la medida que quedo al final, y al leerla se meten en ese mismo orden: el diccionario queda igual
// (lo que se suma al recorrerlo y lo que se escribe al compactar salen iguales). Cada medida, campo por campo, con los numeros tal cual
// quedaron al convertirlos del texto. La llave guarda su propia ruta solo si no es la misma que la de su medida (dos rutas que solo cambian
// en mayusculas: la llave se queda con la primera, como al leer el texto).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static partial class RocolaOsMedidaTabla
    {
        private static int cambiosFuera;   // (sube en Pon y al quitar medidas: la tabla en memoria cambio fuera de la lectura)

        // LEER LA TABLA en 't' (la de la rocola o la de una prueba): lo que cubre la copia 'rapida' (null: sin copia) y del 'texto' lo de despues;
        // sin copia que cuadre, el texto entero (con su .bak, como siempre). 'orden' (null: no se lleva): las llaves en el orden en que llegaron.
        // 'lineas' como si se hubiera leido el texto entero; 'desde': los bytes que cubrio la copia (0: ninguno); 'nuevos': los renglones leidos
        // del texto; 'entero' y 'delBak': como RocolaOsTexto.LeeRenglones.
        internal static void CargaTabla(string texto, string rapida, ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva> t, List<RocolaOsClaveMedida> orden,
            out int lineas, out long desde, out int nuevos, out bool entero, out bool delBak)
        {
            RocolaOsVistas vistas = new RocolaOsVistas();   // (la 55, PM) la huella de la B, una copia para toda la tabla (la de la copia y la del texto)
            int rg = 0;
            desde = rapida == null ? 0 : LeeRapida(rapida, texto, t, orden, vistas, out rg);
            int n = 0;
            RocolaOsRenglonTexto al = delegate (ReadOnlySpan<char> l)
            {
                if (l.Length == 0 || l[0] == '#' || l.SequenceEqual(Cabecera)) return;
                n++;
                RocolaOsMedidaNueva m = DeRenglon(l, vistas);
                if (m == null) return;
                RocolaOsClaveMedida k = Clave(m.Ruta, m.Cadena);
                RocolaOsMedidaNueva v; if (m.Cadena == 'B' && t.TryGetValue(k, out v)) Enlaza(m, v);
                // (con 'orden': una llave nueva se anade igual que con el indice, y una que ya estaba se cambia en su sitio: el diccionario queda igual)
                if (orden == null) t[k] = m;
                else if (t.TryAdd(k, m)) orden.Add(k);
                else t[k] = m;
                if (ReferenceEquals(t, tabla)) LlaveSpotify(k);   // (la 59) las de Spotify, aparte (DeSpotify)
            };
            delBak = false;
            try
            {
                if (desde > 0) RocolaOsTexto.LeeRenglonesDesde(texto, desde, al, out entero);
                else RocolaOsTexto.LeeRenglones(texto, al, out entero, out delBak);
            }
            finally { nuevos = n; lineas = rg + n; }
        }

        private static long LeeRapida(string rapida, string texto, ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva> t, List<RocolaOsClaveMedida> orden, RocolaOsVistas vistas, out int rg)
        {
            List<KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva>> l = null;
            long cubre = RocolaOsTablaRapida.Medida.Lee(rapida, texto, out rg, delegate (BinaryReader br, int n)
            {
                l = new List<KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva>>(Math.Min(n, 65536));   // (sin reservar de golpe lo que diga una copia estropeada)
                for (int i = 0; i < n; i++)
                {
                    RocolaOsMedidaNueva m = LeeRec(br, vistas);
                    if (m == null) return false;
                    string kr = m.Ruta; char kc = m.Cadena;
                    if (br.ReadBoolean()) { kr = RocolaOsTablaRapida.LeeRuta(br); kc = br.ReadChar(); if (kr == null) return false; }
                    l.Add(new KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva>(Clave(kr, kc), m));
                }
                return true;
            });
            if (cubre <= 0) { rg = 0; return 0; }
            foreach (KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva> kv in l)
            {
                RocolaOsMedidaNueva v; if (kv.Key.Cadena == 'B' && t.TryGetValue(kv.Key, out v)) Enlaza(kv.Value, v);   // (la 59) la de la tecnica 3 viene justo antes de la suya
                if (orden == null) t[kv.Key] = kv.Value;
                else if (t.TryAdd(kv.Key, kv.Value)) orden.Add(kv.Key);
                else t[kv.Key] = kv.Value;
                if (ReferenceEquals(t, tabla)) LlaveSpotify(kv.Key);
            }
            return cubre;
        }

        // Despues de leer (con la tabla ya cargada): el renglon de la bitacora y, si toca, la copia nueva desde lo que se acaba de leer
        private static void DespuesDeCargar(string rapida, long libre, List<RocolaOsClaveMedida> orden, int lineas, long desde, int nuevos, bool entero, bool delBak, bool compactada, int cambios0, long ms)
        {
            RocolaOsTablaRapida.Medida.Despues(Ruta, rapida, libre, desde, nuevos, entero, delBak, compactada, ms, tabla.Count, "medidas",
                delegate (long largo, out long bytes, out string motivo)
                {
                    return EscribeRapida(rapida, Ruta, largo, tabla, orden, lineas, delegate { return Volatile.Read(ref cambiosFuera) == cambios0; }, out bytes, out motivo);
                });
        }

        // LA COPIA de lo que hay en 't' (recien leida de 'texto', que medía 'largo'): las llaves en el orden en que llegaron
        internal static bool EscribeRapida(string rapida, string texto, long largo, ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva> t, List<RocolaOsClaveMedida> orden, int lineas,
            Func<bool> sigueIgual, out long bytes, out string motivo)
        {
            bytes = 0;
            if (orden == null || orden.Count != t.Count) { motivo = "la tabla no es la que se acaba de leer"; return false; }
            Func<bool> igual = delegate { return t.Count == orden.Count && (sigueIgual == null || sigueIgual()); };
            int otras = 0; foreach (RocolaOsClaveMedida k in orden) { RocolaOsMedidaNueva m; if (t.TryGetValue(k, out m) && m.Otra != null) otras++; }
            return RocolaOsTablaRapida.Medida.Escribe(rapida, texto, largo, lineas, orden.Count + otras, delegate (BinaryWriter w)
            {
                foreach (RocolaOsClaveMedida k in orden)
                {
                    RocolaOsMedidaNueva m;
                    if (!t.TryGetValue(k, out m)) throw new InvalidOperationException("una llave sin medida");
                    if (m.Otra != null) UnRec(w, k, m.Otra);
                    UnRec(w, k, m);
                }
            }, igual, out bytes, out motivo);
        }

        private static void UnRec(BinaryWriter w, RocolaOsClaveMedida k, RocolaOsMedidaNueva m)
        {
            EscribeRec(w, m);
            bool propia = !string.Equals(k.Ruta, m.Ruta, StringComparison.Ordinal) || k.Cadena != m.Cadena;
            w.Write(propia);
            if (propia) { RocolaOsTablaRapida.Cad(w, k.Ruta); w.Write(k.Cadena); }
        }

        // ---------------------------------------------------------------- una medida
        private const int MaxBandas = 4096;
        private static void EscribeRec(BinaryWriter w, RocolaOsMedidaNueva m)
        {
            RocolaOsTablaRapida.Cad(w, m.Ruta); w.Write(m.Cadena); RocolaOsTablaRapida.Cad(w, m.HuellaB);
            w.Write(m.Largo); w.Write(m.Creada); w.Write(m.Escrita); w.Write(m.Alg);
            w.Write(m.Segundos); w.Write(m.Lufs); w.Write(m.TpDb); w.Write(m.PicoDb); w.Write(m.Lra);
            RocolaOsTablaRapida.Floats(w, m.Tercios);
            w.Write(m.CanalMudo); w.Write(m.Invertido); w.Write(m.ContinuaL); w.Write(m.ContinuaR); w.Write(m.ZumbidoHz); w.Write(m.Unix);
            RocolaOsTablaRapida.Floats(w, m.PicosEq);
            w.Write(m.CorteHz);
            RocolaOsTablaRapida.Silencios(w, m.Silencios); w.Write(m.ConSilencios); w.Write(m.ZumbidoMedido);
            w.Write(m.InicioUtil); w.Write(m.FinUtil);
            w.Write(m.Rapida); w.Write(m.Tasa);   // (solo en memoria: al leer el texto quedan en false y 0; se guardan igual, por si acaso)
        }
        private static RocolaOsMedidaNueva LeeRec(BinaryReader br, RocolaOsVistas vistas)
        {
            RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
            m.Ruta = RocolaOsTablaRapida.LeeRuta(br);
            if (m.Ruta == null || m.Ruta.Length == 0) return null;
            m.Cadena = br.ReadChar(); m.HuellaB = RocolaOsTablaRapida.LeeCad(br, vistas);
            m.Largo = br.ReadInt64(); m.Creada = br.ReadInt64(); m.Escrita = br.ReadInt64(); m.Alg = br.ReadInt32();
            m.Segundos = br.ReadDouble(); m.Lufs = br.ReadDouble(); m.TpDb = br.ReadDouble(); m.PicoDb = br.ReadDouble(); m.Lra = br.ReadDouble();
            m.Tercios = RocolaOsTablaRapida.LeeFloats(br, MaxBandas);
            m.CanalMudo = br.ReadInt32(); m.Invertido = br.ReadBoolean(); m.ContinuaL = br.ReadSingle(); m.ContinuaR = br.ReadSingle(); m.ZumbidoHz = br.ReadInt32(); m.Unix = br.ReadInt64();
            m.PicosEq = RocolaOsTablaRapida.LeeFloats(br, MaxBandas);
            m.CorteHz = br.ReadSingle();
            m.Silencios = RocolaOsTablaRapida.LeeSilencios(br); m.ConSilencios = br.ReadBoolean(); m.ZumbidoMedido = br.ReadInt32();
            m.InicioUtil = br.ReadSingle(); m.FinUtil = br.ReadSingle();
            m.Rapida = br.ReadBoolean(); m.Tasa = br.ReadInt32();
            return m;
        }
    }
}
