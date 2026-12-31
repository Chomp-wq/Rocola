// (la 55, encargo FV4, 14-12-2026) LO QUE SE GUARDA PARA F21 Y F27: cada pedida YA COBRADA (g1510, en AddItem, justo despues de `credits--`) apunta
// que cancion fue, a que hora y en que «tanda». Una tanda es lo que se pide con los mismos creditos o seguido: la pedida entra en la tanda de la
// anterior si llega hasta 10 min despues, o hasta 60 min despues si a la anterior le quedaban creditos. SOLO RUTAS O IDS DE SPOTIFY Y NUMEROS: nada
// de quien pidio, ni nombres, ni nada de personas. Los videos no se apuntan.
// El archivo (en los datos de la rocola) es rocola_pedidas.txt, compacto y con tope:
//     pedidas=1
//     c|<numero>|<ruta o spotify:track:ID>        (cada cancion una vez)
//     p|<aaaaMMddHHmm>|<tanda>|<numero>           (cada pedida: la hora de la rocola, la tanda y su cancion)
// Tope: las locales, 8 semanas; las de Spotify, 7 dias (como rocola_semana_spotify.txt); y nunca mas de 4000 pedidas (se van las mas viejas).
// Se escribe con EscribeSeguro (con su .bak), detras, cuando hubo algo nuevo (el latido, 1 s) y al cerrar. Con el reloj sin creer (atrasado), no se apunta.
// Lo que sacan F21 (Juntas) y F27 (ParaHora) son cuentas sobre esto, sin hilos: en el hilo de la pantalla, y solo al pedir o al tocar el atajo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static partial class RocolaOsPedidas
    {
        internal const int Tope = 4000, DiasLocal = 56, DiasSpotify = 7;
        internal const int TandaSeguidaMin = 10, TandaCreditosMin = 60;
        internal const int JuntasDesde = 2;            // F21: una cancion sale si se pidio junto con esta en 2 tandas distintas o mas
        internal const int HoraDesdePedidas = 12, HoraDesdeCanciones = 6;   // F27: a esta hora hacen falta 12 pedidas y 6 canciones distintas; si no, la semana

        internal struct Pedida { public int Min, Tanda, Id; }   // Min: minutos desde el 1-1-2000 (hora de la rocola)
        private static readonly object cerrojo = new object();
        private static readonly List<string> claves = new List<string>();
        private static readonly Dictionary<string, int> ids = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly List<Pedida> pedidas = new List<Pedida>();
        private static int tanda, quedabanCreditos;
        internal static int Version;
        internal static bool Sucio, Cargado;
        private static readonly DateTime Cero = new DateTime(2000, 1, 1);

        internal static int Minuto(DateTime t) { return (int)Math.Floor((t - Cero).TotalMinutes); }
        internal static DateTime DeMinuto(int m) { return Cero.AddMinutes(m); }
        internal static bool EsSpotify(string k) { return k != null && k.StartsWith("spotify:", StringComparison.Ordinal); }
        internal static int Cuantas { get { lock (cerrojo) return pedidas.Count; } }

        internal static void Limpia()
        {
            lock (cerrojo) { claves.Clear(); ids.Clear(); pedidas.Clear(); tanda = 0; quedabanCreditos = 0; Version++; Sucio = false; Cargado = false; }
        }

        // una pedida ya cobrada: su cancion, la hora y los creditos que quedaron despues de cobrarla
        internal static void Apunta(string clave, DateTime cuando, int creditosQuedan)
        {
            if (string.IsNullOrEmpty(clave) || clave.IndexOf('\n') >= 0 || clave.IndexOf('\r') >= 0) return;
            lock (cerrojo)
            {
                int m = Minuto(cuando);
                bool misma = false;
                if (pedidas.Count > 0)
                {
                    int dif = m - pedidas[pedidas.Count - 1].Min;
                    misma = dif >= 0 && (dif <= TandaSeguidaMin || (quedabanCreditos > 0 && dif <= TandaCreditosMin));
                }
                if (!misma) tanda++;
                int id;
                if (!ids.TryGetValue(clave, out id)) { id = claves.Count; claves.Add(clave); ids[clave] = id; }
                pedidas.Add(new Pedida { Min = m, Tanda = tanda, Id = id });
                quedabanCreditos = creditosQuedan;
                Recorta(m);
                Version++; Sucio = true;
            }
        }

        private static void Recorta(int ahora)
        {
            int limL = ahora - DiasLocal * 1440, limS = ahora - DiasSpotify * 1440;
            int quita = Math.Max(0, pedidas.Count - Tope);
            // (la 65, I) LA HORA ADELANTADA (el BIOS en 2027 o 2038) hacia viejas TODAS las pedidas: bastaba prender una vez asi para perder las 8 semanas, y se
            // guardaba. Si por la edad se fuera mas de la mitad de las locales (y mas de 50), esa vez no se tiran: con la hora buena no pasa (cada dia vence un dia), y
            // tras un cierre largo se van solas cuando hay pedidas nuevas o por el tope. Las de Spotify, como siempre, a los 7 dias.
            int loc = 0, viejas = 0;
            if (pedidas.Count > 50 && pedidas[0].Min < limL) for (int i = 0; i < pedidas.Count; i++) if (!EsSpotify(claves[pedidas[i].Id])) { loc++; if (pedidas[i].Min < limL) viejas++; }
            if (viejas > 50 && viejas > loc / 2) { limL = int.MinValue; if (quita == 0 && !HaySpotifyViejo(limS)) return; }
            if (quita == 0 && pedidas.Count > 0 && pedidas[0].Min >= limL && !HaySpotifyViejo(limS)) return;
            List<Pedida> l = new List<Pedida>(pedidas.Count);
            for (int i = 0; i < pedidas.Count; i++)
            {
                Pedida p = pedidas[i];
                if (i < quita) continue;
                if (p.Min < limL) continue;
                if (p.Min < limS && EsSpotify(claves[p.Id])) continue;
                l.Add(p);
            }
            pedidas.Clear(); pedidas.AddRange(l);
        }
        private static bool HaySpotifyViejo(int limS)
        {
            for (int i = 0; i < pedidas.Count && pedidas[i].Min < limS; i++) if (EsSpotify(claves[pedidas[i].Id])) return true;
            return false;
        }

        // ---------------------------------------------------------------- el archivo
        internal static string Texto()
        {
            lock (cerrojo)
            {
                StringBuilder sb = new StringBuilder(64 + pedidas.Count * 26);
                sb.Append("pedidas=1\n");
                Dictionary<int, int> nuevo = new Dictionary<int, int>();
                foreach (Pedida p in pedidas)
                    if (!nuevo.ContainsKey(p.Id)) { int n = nuevo.Count; nuevo[p.Id] = n; sb.Append("c|").Append(n).Append('|').Append(claves[p.Id]).Append('\n'); }
                foreach (Pedida p in pedidas)
                    sb.Append("p|").Append(DeMinuto(p.Min).ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture)).Append('|').Append(p.Tanda).Append('|').Append(nuevo[p.Id]).Append('\n');
                return sb.ToString();
            }
        }
        internal static void Carga(string[] lineas, DateTime ahora)
        {
            lock (cerrojo)
            {
                claves.Clear(); ids.Clear(); pedidas.Clear(); tanda = 0; quedabanCreditos = 0;
                Dictionary<int, int> deArchivo = new Dictionary<int, int>();
                if (lineas != null && lineas.Length > 0 && lineas[0].Trim() == "pedidas=1")
                    foreach (string ln in lineas)
                    {
                        try
                        {
                            if (ln.StartsWith("c|", StringComparison.Ordinal))
                            {
                                string[] pp = ln.Split(new[] { '|' }, 3); int n;
                                if (pp.Length < 3 || pp[2].Length == 0 || !int.TryParse(pp[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) continue;
                                int id; if (!ids.TryGetValue(pp[2], out id)) { id = claves.Count; claves.Add(pp[2]); ids[pp[2]] = id; }
                                deArchivo[n] = id;
                            }
                            else if (ln.StartsWith("p|", StringComparison.Ordinal))
                            {
                                string[] pp = ln.Split('|'); DateTime t; int td, n, id;
                                if (pp.Length < 4 || !DateTime.TryParseExact(pp[1], "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) continue;
                                if (!int.TryParse(pp[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out td) || !int.TryParse(pp[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) continue;
                                if (!deArchivo.TryGetValue(n, out id)) continue;
                                pedidas.Add(new Pedida { Min = Minuto(t), Tanda = td, Id = id });
                                if (td > tanda) tanda = td;
                            }
                        }
                        catch { }
                    }
                pedidas.Sort((a, b) => a.Min.CompareTo(b.Min));
                int antes = pedidas.Count;
                Recorta(Minuto(ahora));
                Cargado = true; Version++; Sucio = pedidas.Count != antes;
            }
        }

        // ---------------------------------------------------------------- F21: lo que se pide junto con esta (en tandas distintas)
        internal static List<string> Juntas(string clave, int max, Func<string, bool> sirve)
        {
            List<string> r = new List<string>();
            if (string.IsNullOrEmpty(clave)) return r;
            lock (cerrojo)
            {
                int id; if (!ids.TryGetValue(clave, out id)) return r;
                HashSet<int> tandas = new HashSet<int>();
                foreach (Pedida p in pedidas) if (p.Id == id) tandas.Add(p.Tanda);
                if (tandas.Count < JuntasDesde) return r;
                Dictionary<int, HashSet<int>> con = new Dictionary<int, HashSet<int>>();
                Dictionary<int, int> ultima = new Dictionary<int, int>();
                foreach (Pedida p in pedidas)
                {
                    if (p.Id == id || !tandas.Contains(p.Tanda)) continue;
                    HashSet<int> s; if (!con.TryGetValue(p.Id, out s)) { s = new HashSet<int>(); con[p.Id] = s; }
                    s.Add(p.Tanda); ultima[p.Id] = p.Min;
                }
                List<int> cand = new List<int>();
                foreach (KeyValuePair<int, HashSet<int>> kv in con) if (kv.Value.Count >= JuntasDesde) cand.Add(kv.Key);
                cand.Sort((a, b) => { int c = con[b].Count.CompareTo(con[a].Count); return c != 0 ? c : ultima[b].CompareTo(ultima[a]); });
                foreach (int c in cand)
                {
                    if (r.Count >= max) break;
                    string k = claves[c];
                    bool ok = true; try { ok = sirve == null || sirve(k); } catch { ok = false; }
                    if (ok) r.Add(k);
                }
            }
            return r;
        }

        // ---------------------------------------------------------------- F27: las mas pedidas este dia de la semana a esta hora (una hora antes y una despues)
        // El dia es el de la noche (la de las 2 de la manana del sabado cuenta como viernes, como la cuenta de la noche: 8 h atras). null si hay pocos datos.
        internal static List<string> ParaHora(DateTime ahora, int n, Func<string, bool> sirve)
        {
            lock (cerrojo)
            {
                DayOfWeek dia = ahora.AddHours(-8).DayOfWeek; int hora = ahora.Hour;
                int lim = Minuto(ahora) - DiasLocal * 1440;
                Dictionary<int, int> cuenta = new Dictionary<int, int>(), ultima = new Dictionary<int, int>();
                int total = 0;
                foreach (Pedida p in pedidas)
                {
                    if (p.Min < lim) continue;
                    DateTime t = DeMinuto(p.Min);
                    if (t.AddHours(-8).DayOfWeek != dia) continue;
                    int dh = Math.Abs(t.Hour - hora); if (dh > 12) dh = 24 - dh;
                    if (dh > 1) continue;
                    int c; cuenta.TryGetValue(p.Id, out c); cuenta[p.Id] = c + 1; ultima[p.Id] = p.Min; total++;
                }
                if (total < HoraDesdePedidas || cuenta.Count < HoraDesdeCanciones) return null;
                List<int> ord = new List<int>(cuenta.Keys);
                ord.Sort((a, b) => { int c = cuenta[b].CompareTo(cuenta[a]); return c != 0 ? c : ultima[b].CompareTo(ultima[a]); });
                List<string> r = new List<string>();
                foreach (int id in ord)
                {
                    if (r.Count >= n) break;
                    bool ok = true; try { ok = sirve == null || sirve(claves[id]); } catch { ok = false; }
                    if (ok) r.Add(claves[id]);
                }
                return r.Count >= n ? r : null;
            }
        }

        internal static void Vivo(StringBuilder sb)
        {
            // (la 70) al abrir, el hilo que lee el archivo tiene el candado todo ese rato, a prioridad baja, y la pantalla lo esperaba en su primer latido («vida»). Sin leer no hay nada que contar
            if (!Volatile.Read(ref Cargado)) { sb.Append("pedidas guardadas: 0 (0 de Spotify), tandas hasta la 0, sin leer el archivo\n"); return; }
            lock (cerrojo)
            {
                int sp = 0; foreach (Pedida p in pedidas) if (EsSpotify(claves[p.Id])) sp++;
                sb.Append("pedidas guardadas: ").Append(pedidas.Count).Append(" (").Append(sp).Append(" de Spotify), tandas hasta la ").Append(tanda)
                  .Append(Cargado ? "" : ", sin leer el archivo").Append(Sucio ? ", por guardar" : "").Append('\n');
            }
        }
    }

    public partial class Form1
    {
        private static long pedidasGuardaVer; private static readonly object pedidasGuardaLock = new object();
        internal static string RocolaOsPedidasArchivo() { return RutaDatos("rocola_pedidas.txt"); }

        private void RocolaOsPedidasCarga()
        {
            if (RocolaOsPedidas.Cargado) return;
            lock (pedidasCargaLock)
            {
                if (RocolaOsPedidas.Cargado) return;   // (el hilo de fondo la acaba de leer: no se vuelve a cargar encima de lo apuntado)
                string[] l = null; string ruta = null;
                try { ruta = RocolaOsPedidasArchivo(); l = LeeLineasSeguro(ruta); } catch { }
                // (REV55) si el archivo esta pero no se pudo leer (ni su .bak), lo de esta sesion se queda en memoria y NO se guarda: no se pisan las 8 semanas
                try { if (l == null && ruta != null && File.Exists(ruta) && new FileInfo(ruta).Length > 0) { pedidasNoPisar = true; RocolaOs.Apunta(RocolaOsFv4.FPedidas, "rocola_pedidas.txt no se pudo leer: lo de esta sesion no se guarda (no se pisa el archivo)"); } } catch { }
                RocolaOsPedidas.Carga(l, DateTime.Now);
            }
        }
        private static readonly object pedidasCargaLock = new object();
        private static volatile bool pedidasNoPisar;
        private int pedidasCargaFondo;   // 0 = aun no se encargo la lectura de fondo
        // (FAB, 15-12-2026) la PRIMERA lectura de rocola_pedidas.txt, la del latido, va en un hilo de fondo (nice 19): en el hilo de la pantalla
        // salia de unos 34 ms. Quien necesita lo leido AHORA (apuntar una pedida, el buscador) sigue llamando a RocolaOsPedidasCarga, que espera
        // al cerrojo si el hilo ya esta leyendo, asi nada se carga dos veces.
        private void RocolaOsPedidasCargaFondo()
        {
            if (RocolaOsPedidas.Cargado || System.Threading.Interlocked.Exchange(ref pedidasCargaFondo, 1) != 0) return;
            RocolaOs.Hilo("pedidas-carga", delegate { RocolaOsPedidasCarga(); });   // (RocolaOs.Hilo ya lo arranca)
        }

        // g1510 (AddItem, despues de `credits--`): la pedida ya cobrada. Nunca truena; con las claves apagadas, nada.
        private void RocolaOsPedidaApunta(PlayItem it, int creditosQuedan)
        {
            RocolaOsAdvPuso(it);   // (la 59) «No me acuerdo quien canta» aprende de lo que se cobra (no de la fiesta ni del telefono)
            try
            {
                if (rocolaOsFiestaPoniendo || !RocolaOsFv4.Guardar && !RocolaOsFv4.Juntas) return;
                if (it == null || it.IsVideo || it.Song == null || string.IsNullOrEmpty(it.Song.Path)) return;
                DateTime ahora = DateTime.Now;
                RocolaOsPedidasCarga();
                if (RocolaOsFv4.Guardar && RocolaOsRelojCreible(ahora)) RocolaOsPedidas.Apunta(it.Song.Path, ahora, creditosQuedan);
                RocolaOsJuntasAlPedir(it.Song.Path);   // F21 (RocolaOs.PedidasVista.cs): si el buscador esta abierto, las 3 que se piden junto (con lo ya guardado, aunque ya no se guarde)
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv4.FPedidas, "apuntar la pedida", ex); }
        }

        // el latido de la funcion (1 s, hilo de la pantalla)
        internal void RocolaOsPedidasLatido()
        {
            try
            {
                if (RocolaOsFv4.Guardar)
                {
                    if (!RocolaOsPedidas.Cargado) RocolaOsPedidasCargaFondo();
                    else if (RocolaOsPedidas.Sucio) RocolaOsPedidasGuarda(true);
                }
                RocolaOsSemanaMarcaLatido();   // F22 (RocolaOs.PedidasVista.cs)
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv4.FPedidas, "latido", ex); }
        }

        internal void RocolaOsPedidasGuarda(bool enFondo)
        {
            if (!RocolaOsPedidas.Cargado || !RocolaOsPedidas.Sucio || pedidasNoPisar) return;
            RocolaOsPedidas.Sucio = false;
            string texto, ruta = RocolaOsPedidasArchivo();
            try { texto = RocolaOsPedidas.Texto(); } catch { RocolaOsPedidas.Sucio = true; return; }
            long ver = System.Threading.Interlocked.Increment(ref pedidasGuardaVer);
            System.Action guarda = delegate
            {
                try
                {
                    lock (pedidasGuardaLock)
                    {
                        if (ver != System.Threading.Interlocked.Read(ref pedidasGuardaVer)) return;
                        EscribeSeguro(ruta, texto);
                    }
                }
                catch { }
            };
            if (enFondo) GuardaDetras(guarda); else guarda();
        }
    }
}
