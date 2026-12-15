// (la 55, B28) LA COPIA RAPIDA DE rocola_ficha.txt (lo comun y las reglas: RocolaOs.TablasRapida.cs). Dos diccionarios concurrentes: las fichas por
// ruta (tabla) y por contenido (porClave, para reconocer un archivo movido). Cada uno se recorre segun el orden en que llegaron sus llaves, y el de
// contenido puede quedarse con una ficha que la de su ruta ya piso (otro renglon mas nuevo de la misma ruta con otro contenido). Asi que la copia
// guarda: las fichas (cada objeto una vez: las de la tabla en su orden y despues las que solo estan en porClave), las llaves de la tabla en el orden
// en que llegaron (con el numero de su ficha) y las de porClave igual. Al leerla se meten en ese orden: los dos diccionarios quedan iguales.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static partial class RocolaOsFichas
    {
        private static int cambiosFuera;   // (sube en Pon y PonEnMemoria: la tabla en memoria cambio fuera de la lectura)

        // LEER LA TABLA en 't' y 'pc' (las de la rocola o las de una prueba), como RocolaOsMedidaTabla.CargaTabla
        internal static void CargaTabla(string texto, string rapida, ConcurrentDictionary<string, RocolaOsFicha> t, ConcurrentDictionary<string, RocolaOsFicha> pc,
            List<string> ordenT, List<string> ordenC, out int lineas, out long desde, out int nuevos, out bool entero, out bool delBak)
        {
            RocolaOsVistas vistas = new RocolaOsVistas();   // (la 55, PM) el codificador y su ajuste: una copia de cada uno para toda la tabla
            int rg = 0;
            desde = rapida == null ? 0 : LeeRapida(rapida, texto, t, pc, ordenT, ordenC, vistas, out rg);
            int n = 0;
            RocolaOsRenglonTexto al = delegate (ReadOnlySpan<char> l)
            {
                if (l.Length == 0 || l[0] == '#' || l.SequenceEqual(Cabecera)) return;
                n++;
                RocolaOsFicha f = RocolaOsFicha.DeRenglon(l, vistas);
                if (f == null) return;
                Mete(t, ordenT, f.Ruta, f);
                if (f.Clave != null && f.Clave != "-") Mete(pc, ordenC, f.Clave, f);
            };
            delBak = false;
            try
            {
                if (desde > 0) RocolaOsTexto.LeeRenglonesDesde(texto, desde, al, out entero);
                else RocolaOsTexto.LeeRenglones(texto, al, out entero, out delBak);
            }
            finally { nuevos = n; lineas = rg + n; }
        }
        // (con 'orden': una llave nueva entra igual que con el indice, y una que ya estaba se cambia en su sitio: el diccionario queda igual)
        private static void Mete(ConcurrentDictionary<string, RocolaOsFicha> d, List<string> orden, string k, RocolaOsFicha f)
        {
            if (orden == null) d[k] = f;
            else if (d.TryAdd(k, f)) orden.Add(k);
            else d[k] = f;
        }

        private static long LeeRapida(string rapida, string texto, ConcurrentDictionary<string, RocolaOsFicha> t, ConcurrentDictionary<string, RocolaOsFicha> pc,
            List<string> ordenT, List<string> ordenC, RocolaOsVistas vistas, out int rg)
        {
            List<RocolaOsFicha> fichas = null;
            List<KeyValuePair<string, int>> llavesT = null;
            List<int> llavesC = null;
            long cubre = RocolaOsTablaRapida.Ficha.Lee(rapida, texto, out rg, delegate (BinaryReader br, int n)
            {
                fichas = new List<RocolaOsFicha>(Math.Min(n, 65536));   // (sin reservar de golpe lo que diga una copia estropeada)
                for (int i = 0; i < n; i++) { RocolaOsFicha f = LeeRec(br, vistas); if (f == null) return false; fichas.Add(f); }
                int nt = br.ReadInt32();
                if (nt < 0 || nt > n) return false;
                llavesT = new List<KeyValuePair<string, int>>(Math.Min(nt, 65536));
                for (int i = 0; i < nt; i++)
                {
                    int j = br.ReadInt32();
                    if (j < 0 || j >= n) return false;
                    string k = fichas[j].Ruta;
                    if (br.ReadBoolean()) { k = RocolaOsTablaRapida.LeeRuta(br); if (k == null) return false; }
                    llavesT.Add(new KeyValuePair<string, int>(k, j));
                }
                int nc = br.ReadInt32();
                if (nc < 0 || nc > n) return false;
                llavesC = new List<int>(Math.Min(nc, 65536));
                for (int i = 0; i < nc; i++)
                {
                    int j = br.ReadInt32();
                    if (j < 0 || j >= n || fichas[j].Clave == null) return false;
                    llavesC.Add(j);
                }
                return true;
            });
            if (cubre <= 0) { rg = 0; return 0; }
            foreach (KeyValuePair<string, int> kv in llavesT) Mete(t, ordenT, kv.Key, fichas[kv.Value]);
            foreach (int j in llavesC) Mete(pc, ordenC, fichas[j].Clave, fichas[j]);
            return cubre;
        }

        private static void DespuesDeCargar(string rapida, long libre, List<string> ordenT, List<string> ordenC, int lineas, long desde, int nuevos, bool entero, bool delBak, bool compactada, int cambios0, long ms)
        {
            RocolaOsTablaRapida.Ficha.Despues(Ruta, rapida, libre, desde, nuevos, entero, delBak, compactada, ms, tabla.Count, "fichas",
                delegate (long largo, out long bytes, out string motivo)
                {
                    return EscribeRapida(rapida, Ruta, largo, tabla, porClave, ordenT, ordenC, lineas, delegate { return Volatile.Read(ref cambiosFuera) == cambios0; }, out bytes, out motivo);
                });
        }

        // LA COPIA de lo que hay en 't' y 'pc' (recien leidas de 'texto', que media 'largo')
        internal static bool EscribeRapida(string rapida, string texto, long largo, ConcurrentDictionary<string, RocolaOsFicha> t, ConcurrentDictionary<string, RocolaOsFicha> pc,
            List<string> ordenT, List<string> ordenC, int lineas, Func<bool> sigueIgual, out long bytes, out string motivo)
        {
            bytes = 0;
            if (ordenT == null || ordenC == null || ordenT.Count != t.Count || ordenC.Count != pc.Count) { motivo = "la tabla no es la que se acaba de leer"; return false; }
            // cada ficha una vez, con su numero: las de la tabla en su orden y despues las que solo estan en porClave
            List<RocolaOsFicha> fichas = new List<RocolaOsFicha>(t.Count + 16);
            Dictionary<RocolaOsFicha, int> num = new Dictionary<RocolaOsFicha, int>(t.Count + 16, ReferenceEqualityComparer.Instance);
            int[] jt = new int[ordenT.Count], jc = new int[ordenC.Count];
            for (int i = 0; i < ordenT.Count; i++)
            {
                RocolaOsFicha f;
                if (!t.TryGetValue(ordenT[i], out f)) { motivo = "una llave sin ficha"; return false; }
                int j; if (!num.TryGetValue(f, out j)) { j = fichas.Count; fichas.Add(f); num[f] = j; }
                jt[i] = j;
            }
            for (int i = 0; i < ordenC.Count; i++)
            {
                RocolaOsFicha f;
                if (!pc.TryGetValue(ordenC[i], out f) || f.Clave == null) { motivo = "una llave sin ficha"; return false; }
                int j; if (!num.TryGetValue(f, out j)) { j = fichas.Count; fichas.Add(f); num[f] = j; }
                jc[i] = j;
            }
            Func<bool> igual = delegate { return t.Count == ordenT.Count && pc.Count == ordenC.Count && (sigueIgual == null || sigueIgual()); };
            return RocolaOsTablaRapida.Ficha.Escribe(rapida, texto, largo, lineas, fichas.Count, delegate (BinaryWriter w)
            {
                foreach (RocolaOsFicha f in fichas) EscribeRec(w, f);
                w.Write(jt.Length);
                for (int i = 0; i < jt.Length; i++)
                {
                    w.Write(jt[i]);
                    bool propia = !string.Equals(ordenT[i], fichas[jt[i]].Ruta, StringComparison.Ordinal);
                    w.Write(propia);
                    if (propia) RocolaOsTablaRapida.Cad(w, ordenT[i]);
                }
                w.Write(jc.Length);
                for (int i = 0; i < jc.Length; i++) w.Write(jc[i]);
            }, igual, out bytes, out motivo);
        }

        // ---------------------------------------------------------------- una ficha
        private const int MaxTramos = 1 << 22;
        private static void EscribeRec(BinaryWriter w, RocolaOsFicha f)
        {
            RocolaOsTablaRapida.Cad(w, f.Ruta); w.Write(f.Largo); w.Write(f.Creada); w.Write(f.Escrita); w.Write(f.Alg);
            RocolaOsTablaRapida.Cad(w, f.Clave); RocolaOsTablaRapida.Cad(w, f.Codificador); RocolaOsTablaRapida.Cad(w, f.Ajuste);
            w.Write(f.Version); w.Write(f.Tasa); w.Write(f.Kbps); w.Write(f.Canales);
            w.Write(f.Vbr); w.Write(f.SinCortos); w.Write(f.SinMarcas); w.Write(f.Mp3); w.Write(f.Modos);
            w.Write(f.CorteHz); w.Write(f.CorteMp3Hz); w.Write(f.ParpadeoPct); w.Write(f.HuecosPct); w.Write(f.HuecosDb); w.Write(f.PreEcoMs);
            w.Write(f.Falso); w.Write(f.PreEco); w.Write(f.CuadrosMalos); w.Write(f.CrcCon); w.Write(f.CrcMal); w.Write(f.CrcMusica); w.Write(f.Cortada); w.Write(f.Enfasis);
            w.Write(f.LadoDb); w.Write(f.SubDb); w.Write(f.Plr); w.Write(f.ConAna);
            w.Write(f.CanalMudo); w.Write(f.Invertido); w.Write(f.ContinuaL); w.Write(f.ContinuaR); w.Write(f.Mono); w.Write(f.Subsonico); w.Write(f.Fin);
            List<long> tr = f.TramosSiHay;
            if (tr == null) w.Write(-1);
            else { w.Write(tr.Count); for (int i = 0; i < tr.Count; i++) w.Write(tr[i]); }
            w.Write(f.Unix); RocolaOsTablaRapida.Silencios(w, f.Silencios); w.Write(f.ConSilencios); w.Write(f.ZumbidoHz);
        }
        private static RocolaOsFicha LeeRec(BinaryReader br, RocolaOsVistas vistas)
        {
            RocolaOsFicha f = new RocolaOsFicha();
            f.Ruta = RocolaOsTablaRapida.LeeRuta(br);
            if (f.Ruta == null) return null;
            f.Largo = br.ReadInt64(); f.Creada = br.ReadInt64(); f.Escrita = br.ReadInt64(); f.Alg = br.ReadInt32();
            f.Clave = RocolaOsTablaRapida.LeeCad(br, null); f.Codificador = RocolaOsTablaRapida.LeeCad(br, vistas); f.Ajuste = RocolaOsTablaRapida.LeeCad(br, vistas);
            f.Version = br.ReadInt32(); f.Tasa = br.ReadInt32(); f.Kbps = br.ReadInt32(); f.Canales = br.ReadInt32();
            f.Vbr = br.ReadBoolean(); f.SinCortos = br.ReadBoolean(); f.SinMarcas = br.ReadBoolean(); f.Mp3 = br.ReadBoolean(); f.Modos = br.ReadInt32();
            f.CorteHz = br.ReadSingle(); f.CorteMp3Hz = br.ReadSingle(); f.ParpadeoPct = br.ReadSingle(); f.HuecosPct = br.ReadSingle(); f.HuecosDb = br.ReadSingle(); f.PreEcoMs = br.ReadSingle();
            f.Falso = br.ReadBoolean(); f.PreEco = br.ReadBoolean(); f.CuadrosMalos = br.ReadInt32(); f.CrcCon = br.ReadInt32(); f.CrcMal = br.ReadInt32(); f.CrcMusica = br.ReadInt32(); f.Cortada = br.ReadBoolean(); f.Enfasis = br.ReadInt32();
            f.LadoDb = br.ReadSingle(); f.SubDb = br.ReadSingle(); f.Plr = br.ReadSingle(); f.ConAna = br.ReadBoolean();
            f.CanalMudo = br.ReadInt32(); f.Invertido = br.ReadBoolean(); f.ContinuaL = br.ReadSingle(); f.ContinuaR = br.ReadSingle(); f.Mono = br.ReadBoolean(); f.Subsonico = br.ReadBoolean(); f.Fin = br.ReadInt64();
            int nt = br.ReadInt32();
            if (nt < -1 || nt > MaxTramos) return null;
            if (nt >= 0) { List<long> tr = f.Tramos; for (int i = 0; i < nt; i++) tr.Add(br.ReadInt64()); }   // (de uno en uno, como al leer el texto)
            f.Unix = br.ReadInt64(); f.Silencios = RocolaOsTablaRapida.LeeSilencios(br); f.ConSilencios = br.ReadBoolean(); f.ZumbidoHz = br.ReadInt32();
            return f;
        }
    }
}
