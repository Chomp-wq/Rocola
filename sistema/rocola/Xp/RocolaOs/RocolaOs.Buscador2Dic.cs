// EL BUSCADOR NUEVO, EL DICCIONARIO (B8; Rocola OS, encargo M): lo que sirve para SUGERIR y CORREGIR sin internet, aparte de la biblioteca del disco (que es
// el indice mismo de los resultados). Dos indices mas del mismo tipo (B2Indice):
//   - EL CATALOGO ABIERTO de la pared (RocolaOsPgDescarga.Actual: 44 014 artistas con su fama y su genero y 182 418 discos): se indexa en un hilo de
//     fondo (nice 19) cuando llega un catalogo nuevo o cambia; solo lee el byte[] del catalogo (no copia nombres: guarda donde empieza cada uno para
//     mostrarlo). Nunca es un resultado de la busqueda: solo da sugerencias y correcciones. Sin catalogo bajado, sin este indice.
//   - LO APRENDIDO de lo que Spotify contesto (RocolaOsBuscador2.Aprende): en memoria, como mucho 7 dias y 20 000 nombres, nada al disco. Se rehace en
//     un hilo de fondo unos 1,5 s despues del ultimo Aprende.
// Con RocolaOsBuscador2.Sincrono (las pruebas, que corren en un inicializador sin otros hilos) todo se arma en el momento.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsBuscador2Dic
    {
        internal const int MaxAprendidos = 20000;
        internal static readonly TimeSpan VidaAprendido = TimeSpan.FromDays(7);

        // ---------- el catalogo ----------
        private static object catDe; private static bool catArmando;
        private static object catFallo; private static long catFalloMs; // LA 53 (B1): el catalogo que fallo al indexarse no se reintenta en cada consulta
        internal static long CatalogoMs; internal static long CatalogoBytes;
        // se llama seguido y es barato: si el catalogo de la pared cambio (o llego), lo indexa
        internal static void Mira()
        {
            Form1.RocolaOsPgCatalogo c = null;
            try { c = Form1.RocolaOsPgDescarga.Actual; } catch { }
            if (ReferenceEquals(c, Volatile.Read(ref catDe))) { MiraAprendido(); return; }
            if (c != null && ReferenceEquals(c, Volatile.Read(ref catFallo)) && Environment.TickCount64 - Volatile.Read(ref catFalloMs) < 600000) { MiraAprendido(); return; }
            if (c == null) { Volatile.Write(ref catDe, null); RocolaOsBuscador2.PonCatalogo(null); MiraAprendido(); return; }
            lock (typeof(RocolaOsBuscador2Dic))
            {
                if (catArmando) { MiraAprendido(); return; }
                catArmando = true;
            }
            Form1.RocolaOsPgCatalogo cat = c;
            Action trabajo = delegate
            {
                try { ArmaCatalogo(cat); }
                catch (Exception ex) { Volatile.Write(ref catFalloMs, Environment.TickCount64); Volatile.Write(ref catFallo, cat); RocolaOs.Falla(RocolaOsBuscador2.Funcion, "indexar el catalogo (no se reintenta en 10 min)", ex); }
                finally { lock (typeof(RocolaOsBuscador2Dic)) catArmando = false; }
            };
            if (RocolaOsBuscador2.Sincrono) trabajo(); else RocolaOs.Hilo("buscador2-catalogo", trabajo);
            MiraAprendido();
        }
        internal static void ArmaCatalogo(Form1.RocolaOsPgCatalogo cat)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            // (la 55, P2) el diccionario ya armado de ESTE catalogo (por su sha) se lee del disco en vez de armarse de nuevo (3,9 s y 30 MB de objetos en el A4 en cada arranque)
            B2Indice ix = null; bool deCache = false;
            if (!RocolaOsBuscador2.Sincrono) ix = RocolaOsBuscador2Cache.Lee(Cache(), cat.Sha, cat.Datos.Length);
            if (ix != null) { deCache = true; PonNombres(ix, cat.Datos); }
            else ix = ArmaDe(cat.Datos);
            Volatile.Write(ref catDe, cat);
            if (RocolaOsBusca65.VaMejor) ix.Artista65("a", false);   // (la 65: aqui, de fondo, y no en la primera tecla)
            RocolaOsBuscador2.PonCatalogo(ix);
            CatalogoMs = (long)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
            CatalogoBytes = ix.Bytes();
            RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el catalogo en el diccionario: " + ix.N + " cosas (artistas y discos), " + ix.NPal + " palabras, " + CatalogoMs + " ms" + (deCache ? " (leido ya armado del disco)" : "") + ", unos "
                + (CatalogoBytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB");
            if (!deCache && !RocolaOsBuscador2.Sincrono && cat.Sha != null && cat.Sha.Length > 0 && !DatosGrandes.Contenida) RocolaOsBuscador2Cache.Guarda(Cache(), cat.Sha, cat.Datos.Length, ix);
        }
        private static string Cache() { return System.IO.Path.Combine(Form1.RocolaOsPgDescarga.Carpeta, RocolaOsBuscador2Cache.Nombre); }

        // LOS NOMBRES DE UN CATALOGO (el formato I8 de RocolaOs.ParedGenerosCatalogo.cs: A artista, D disco de su artista) puestos en un indice.
        // Una linea «A» lleva nombre, genero y fama; una «D», el nombre del disco. La fama (un numero grande: oyentes) se lleva a 0 a 150 por su logaritmo.
        internal static B2Indice ArmaDe(byte[] d)
        {
            B2Indice.Armador a = new B2Indice.Armador();
            List<int> ini = new List<int>(262144), largo = new List<int>(262144);
            int[] lim = new int[16];
            int pos = 0, n = d.Length; bool cabecera = false;
            int art = -1; string artNorm = "", genNorm = ""; float famaArt = 0;
            while (pos < n)
            {
                int fin = Array.IndexOf(d, (byte)'\n', pos);
                if (fin < 0) fin = n;
                int f = fin;
                if (f > pos && d[f - 1] == (byte)'\r') f--;
                if (f > pos + 1)
                {
                    if (!cabecera) cabecera = true;   // (la linea de cabecera: «#rocola-catalogo...»)
                    else if (d[pos + 1] == (byte)'\t' && (d[pos] == (byte)'A' || d[pos] == (byte)'D'))
                    {
                        int k = Campos(d, pos, f, lim);
                        if (k >= 2 && lim[3] > lim[2])
                        {
                            int s = lim[2], l = lim[3] - lim[2];
                            string nombre = Encoding.UTF8.GetString(d, s, l);
                            string nn = MotorBusqueda.Normaliza(nombre);
                            if (d[pos] == (byte)'A')
                            {
                                if (nn.Length == 0) art = -1;
                                else
                                {
                                    string g = k > 2 ? Encoding.UTF8.GetString(d, lim[4], lim[5] - lim[4]) : "";
                                    long fama = 0; if (k > 3) long.TryParse(Encoding.UTF8.GetString(d, lim[6], lim[7] - lim[6]), NumberStyles.Integer, CultureInfo.InvariantCulture, out fama);
                                    genNorm = MotorBusqueda.Normaliza(g); artNorm = nn;
                                    famaArt = (float)Math.Min(150.0, 25.0 * Math.Log10(1.0 + Math.Max(0L, fama)));
                                    art = a.Agrega(0, famaArt, false, nn, null, null, genNorm);
                                    ini.Add(s); largo.Add(l);
                                }
                            }
                            else if (art >= 0 && nn.Length > 0)
                            {
                                int disco = a.Agrega(1, famaArt * 0.9f, false, nn, artNorm, null, genNorm);
                                a.PonDueno(disco, art);
                                ini.Add(s); largo.Add(l);
                            }
                        }
                    }
                }
                pos = fin + 1;
            }
            B2Indice ix = a.Cierra();
            ix.OrigIni = ini.ToArray(); ix.OrigLargo = largo.ToArray();
            PonNombres(ix, d);
            return ix;
        }
        // quien le pone nombre a cada cosa del catalogo: sus bytes en el archivo (donde empieza y cuanto mide cada nombre)
        internal static void PonNombres(B2Indice ix, byte[] d)
        {
            int[] si = ix.OrigIni, sl = ix.OrigLargo;
            ix.NombreDe = i => Encoding.UTF8.GetString(d, si[i], sl[i]).Trim();
            ix.DeDe = i => ix.Tipo[i] == 0 ? null : (ix.Dueno[i] >= 0 ? Encoding.UTF8.GetString(d, si[ix.Dueno[i]], sl[ix.Dueno[i]]).Trim() : null);
        }
        // los campos de un renglon [ini, fin): sus limites (inicio, fin de cada uno)
        private static int Campos(byte[] b, int ini, int fin, int[] lim)
        {
            int n = 0, s = ini;
            for (int i = ini; i <= fin && n * 2 + 1 < lim.Length; i++)
                if (i == fin || b[i] == (byte)'\t') { lim[n * 2] = s; lim[n * 2 + 1] = i; n++; s = i + 1; }
            return n;
        }

        // ---------- lo aprendido de Spotify ----------
        // (2-12-2026, R3) cada uno lleva ya normalizados su nombre, su «de» y su disco: la reconstruccion del indice no los vuelve a normalizar (hasta 20 000 x 4 cuentas cada vez)
        // Orden: el numero de orden en que entro (el diccionario no guarda el orden al borrar y volver a meter, y las que se aprenden en el mismo instante tienen la misma edad: para ordenar y podar siempre igual)
        // (no cambia una vez hecho: al aprender de nuevo lo mismo se pone otro en su sitio, asi el indice se arma fuera del cerrojo con una foto de referencias)
        private sealed class Ap { internal B2Aprendido A; internal long Ticks, Orden; internal string N0, ND, NDisco; }
        private static long aprOrden;
        private static readonly object cerrojoA = new object();
        private static readonly Dictionary<string, Ap> aprendido = new Dictionary<string, Ap>(StringComparer.Ordinal);
        private static bool aprSucio, aprEnEspera; private static long aprUltimoCambioMs;
        // (2-12-2026, R3) el indice de lo aprendido no se rehace antes de EsperaEntreIndices desde que se empezo el anterior (la ultima peticion pendiente si se atiende, al vencer)
        internal static long EsperaEntreIndicesMs = 10000;
        private static long aprUltimaReconstruccionMs = long.MinValue / 2;
        // (R3) la lista de apoyo de la reconstruccion, reusada (con 20 000 nombres su arreglo pasa de 85 000 bytes y cae en el monton de objetos grandes: no hay que reservarlo cada vez)
        private static readonly List<Ap> vivosTmp = new List<Ap>();
        // (2-12-2026, C11) lo que cuenta es lo que entra al indice: como mucho MaxAprendidos (el diccionario aguanta HolguraAprendidos mas antes de podarse)
        internal static long AprendidosCuenta { get { lock (cerrojoA) return Math.Min(aprendido.Count, MaxAprendidos); } }
        internal const int HolguraAprendidos = 2000;
        internal static long Podas;   // (las pruebas) cuantas veces se ordeno el diccionario entero para podarlo
        internal static Func<long> Reloj = delegate { return DateTime.UtcNow.Ticks; };   // (las pruebas lo adelantan para ver caducar lo aprendido)

        internal static void Aprende(B2Aprendido[] nombres) { Aprende(nombres, 0); }
        // edadTicks: cuanto hace que Spotify contesto esos nombres (lo guardado en el disco no rejuvenece al arrancar: su vida de 7 dias cuenta desde que se contesto; C10)
        internal static void Aprende(B2Aprendido[] nombres, long edadTicks)
        {
            if (nombres == null || nombres.Length == 0) return;
            AprendeLotes(new List<KeyValuePair<B2Aprendido[], long>> { new KeyValuePair<B2Aprendido[], long>(nombres, edadTicks) });
        }
        // VARIOS LOTES DE UNA VEZ (2-12-2026, C11): al arrancar se aprenden hasta 1 500 busquedas guardadas en el disco (unos 25 nombres cada una); una sola pasada, un solo cerrojo
        // y, como mucho, una poda, y no una poda por busqueda
        internal static void AprendeLotes(IList<KeyValuePair<B2Aprendido[], long>> lotes) { AprendeLotes(lotes, Reloj()); }
        // (2-12-2026, R6) `ahora` aparte: lo que se aprende de una en una al arrancar (lee, aprende y suelta cada busqueda guardada) usa el mismo instante para todas, como cuando se aprendian de golpe
        internal static void AprendeLotes(IList<KeyValuePair<B2Aprendido[], long>> lotes, long ahora)
        {
            if (lotes == null || lotes.Count == 0) return;
            try
            {
                lock (cerrojoA)
                {
                    foreach (KeyValuePair<B2Aprendido[], long> lote in lotes)
                    {
                        if (lote.Key == null) continue;
                        long cuando = ahora - Math.Max(0L, lote.Value);
                        foreach (B2Aprendido x in lote.Key)
                        {
                            if (string.IsNullOrWhiteSpace(x.Nombre)) continue;
                            int tipo = x.Tipo < 0 ? 0 : x.Tipo > 2 ? 2 : x.Tipo;
                            string nombreN = MotorBusqueda.Normaliza(x.Nombre), deN = tipo == 0 ? "" : MotorBusqueda.Normaliza(x.De ?? "");
                            string k = tipo + "|" + nombreN + "|" + deN;
                            Ap p; bool existe = aprendido.TryGetValue(k, out p);
                            if (existe && p.Ticks > cuando) continue;   // (lo mas nuevo que se sabe de ese nombre manda)
                            Ap q = new Ap { Orden = existe ? p.Orden : ++aprOrden, Ticks = cuando, A = new B2Aprendido { Tipo = tipo, Nombre = x.Nombre.Trim(), De = x.De == null ? null : x.De.Trim(), Disco = x.Disco } };
                            // (R3) lo normalizado que usa el indice: el de los textos ya recortados (si recortar no cambia nada, la cuenta de la clave vale)
                            q.N0 = q.A.Nombre.Length == x.Nombre.Length ? nombreN : MotorBusqueda.Normaliza(q.A.Nombre);
                            q.ND = tipo == 0 ? null : (q.A.De == null ? deN : (q.A.De.Length == (x.De ?? "").Length ? deN : MotorBusqueda.Normaliza(q.A.De)));
                            q.NDisco = tipo == 2 ? MotorBusqueda.Normaliza(x.Disco ?? "") : null;
                            aprendido[k] = q;
                        }
                    }
                    if (aprendido.Count > MaxAprendidos + HolguraAprendidos)
                    {   // (C11) solo al pasar del tope y su holgura: lo mas viejo sale primero, hasta quedar en el tope (antes, con mas de 20 000, CADA Aprende copiaba y ordenaba todo)
                        Podas++;
                        List<KeyValuePair<string, Ap>> l = new List<KeyValuePair<string, Ap>>(aprendido);
                        // (R6) lo mas viejo primero y, a igual edad, lo que entro despues: siempre salen las mismas, vengan de golpe o de una en una
                        l.Sort(delegate (KeyValuePair<string, Ap> a, KeyValuePair<string, Ap> b) { int c = a.Value.Ticks.CompareTo(b.Value.Ticks); return c != 0 ? c : b.Value.Orden.CompareTo(a.Value.Orden); });
                        for (int i = 0; i < l.Count - MaxAprendidos; i++) aprendido.Remove(l[i].Key);
                    }
                    aprSucio = true; aprUltimoCambioMs = Environment.TickCount64;
                }
                if (RocolaOsBuscador2.Sincrono) { ReconstruyeAprendido(); return; }
                ProgramaAprendido();
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsBuscador2.Funcion, "aprender", ex); }
        }
        // (R3) cuanto falta (ms) para rehacer el indice: 1,5 s tras el ultimo cambio y `espera` tras el indice anterior (lo que tarde mas)
        internal static long FaltaParaReconstruir(long ahora, long ultimoCambioMs, long ultimaReconstruccionMs, long espera)
        {
            return Math.Max(1500 - (ahora - ultimoCambioMs), espera - (ahora - ultimaReconstruccionMs));
        }
        private static void ProgramaAprendido()
        {
            lock (cerrojoA) { if (aprEnEspera) return; aprEnEspera = true; }
            RocolaOs.Hilo("buscador2-aprendido", delegate
            {
                try
                {
                    while (true)
                    {
                        long falta;
                        lock (cerrojoA) falta = FaltaParaReconstruir(Environment.TickCount64, aprUltimoCambioMs, aprUltimaReconstruccionMs, EsperaEntreIndicesMs);
                        // (6-12-2026, la 53, A5) ni con el buscador abierto (o una de sus paredes): rehacerlo eran ~16 MB y medio procesador cada 10 s mientras se teclea, y
                        // las sugerencias no cambian a media busqueda; lo aprendido entra al cerrarse (el buscador se cierra solo al minuto sin tocar)
                        if (falta <= 0) { if (!BuscadorEnUso()) break; AplazadasPorElBuscador++; falta = 500; }
                        Thread.Sleep((int)Math.Min(falta, 1500));
                    }
                    ReconstruyeAprendido();
                }
                finally { lock (cerrojoA) aprEnEspera = false; }
            });
        }
        // (la 53, A5) ¿alguien esta en el buscador o en una de sus paredes? (sin la rocola, como antes: no)
        internal static Func<bool> BuscadorEnUso = delegate { Form1 f = RocolaOs.LaRocola; return f != null && f.RocolaOsBuscadorEnUso; };
        internal static long AplazadasPorElBuscador;   // (las pruebas y la medida) cuantas vueltas de 0,5 s espero el indice a que se cerrara el buscador
        // por si el ultimo Aprende quedo sin construir (se llama con Mira)
        private static void MiraAprendido()
        {
            bool hace; lock (cerrojoA) hace = aprSucio && !aprEnEspera;
            if (hace) { if (RocolaOsBuscador2.Sincrono) ReconstruyeAprendido(); else ProgramaAprendido(); }
        }
        internal static void ReconstruyeAprendido()
        {
            Ap[] foto;
            lock (cerrojoA)
            {
                aprUltimaReconstruccionMs = Environment.TickCount64;
                long limite = Reloj() - VidaAprendido.Ticks;
                List<string> viejos = null;
                List<Ap> vivos = vivosTmp; vivos.Clear();
                foreach (KeyValuePair<string, Ap> kv in aprendido)
                {
                    if (kv.Value.Ticks < limite) { if (viejos == null) viejos = new List<string>(); viejos.Add(kv.Key); }
                    else vivos.Add(kv.Value);
                }
                if (viejos != null) foreach (string k in viejos) aprendido.Remove(k);
                // (C11) al indice entran como mucho MaxAprendidos: los mas nuevos (el diccionario puede llevar hasta HolguraAprendidos de mas antes de podarse)
                // (R6) en el orden en que entraron (el diccionario, tras borrar, rellena los huecos y ya no lo lleva); y si pasan del tope, las mas nuevas, a igual edad las que entraron antes
                vivos.Sort(delegate (Ap x, Ap y) { return x.Orden.CompareTo(y.Orden); });
                if (vivos.Count > MaxAprendidos) { vivos.Sort(delegate (Ap x, Ap y) { int c = y.Ticks.CompareTo(x.Ticks); return c != 0 ? c : x.Orden.CompareTo(y.Orden); }); vivos.RemoveRange(MaxAprendidos, vivos.Count - MaxAprendidos); }
                foto = vivos.ToArray();   // (R3) el unico arreglo grande que se reserva: lo usan los nombres del indice mientras viva
                vivos.Clear();
                aprSucio = false;
            }
            if (foto.Length == 0) { RocolaOsBuscador2.PonAprendido(null); return; }
            B2Indice.Armador a = new B2Indice.Armador();
            // (las cosas con nombre vacio no entran: se anota de cual era cada una de las que si, en orden; con todas, no hace falta)
            int[] cuales = null; int c = 0;
            for (int i = 0; i < foto.Length; i++)
            {
                Ap v = foto[i];
                if (v.N0.Length == 0) { if (cuales == null) { cuales = new int[foto.Length]; for (int j = 0; j < i; j++) cuales[j] = j; } continue; }
                a.Agrega(v.A.Tipo, 40f, false, v.N0, v.A.Tipo == 0 ? null : v.ND, v.A.Tipo == 2 ? v.NDisco : null, null);
                if (cuales != null) cuales[c] = i;
                c++;
            }
            B2Indice ix = a.Cierra();
            if (cuales == null) { ix.NombreDe = i => foto[i].A.Nombre; ix.DeDe = i => ix.Tipo[i] == 0 ? null : foto[i].A.De; }
            else { ix.NombreDe = i => foto[cuales[i]].A.Nombre; ix.DeDe = i => ix.Tipo[i] == 0 ? null : foto[cuales[i]].A.De; }
            if (RocolaOsBusca65.VaMejor) ix.Artista65("a", false);
            RocolaOsBuscador2.PonAprendido(ix);
        }
        // (las pruebas) lo aprendido, en el orden del diccionario: «clave TAB nombre TAB de TAB disco TAB N0 TAB ND TAB NDisco TAB cuando»
        internal static List<string> VuelcaAprendido()
        {
            List<string> r = new List<string>();
            lock (cerrojoA)
                foreach (KeyValuePair<string, Ap> kv in aprendido)
                    r.Add(kv.Key + "\t" + kv.Value.A.Nombre + "\t" + kv.Value.A.De + "\t" + kv.Value.A.Disco + "\t" + kv.Value.N0 + "\t" + kv.Value.ND + "\t" + kv.Value.NDisco + "\t" + kv.Value.Ticks);
            return r;
        }
        // (las pruebas) el indice de lo aprendido tal como se armo: «tipo | nombre | de» de cada cosa
        internal static List<string> VuelcaIndiceAprendido()
        {
            List<string> r = new List<string>();
            B2Indice ix = RocolaOsBuscador2.Aprendido;
            if (ix != null) for (int i = 0; i < ix.N; i++) r.Add(ix.Tipo[i] + "|" + ix.NombreDe(i) + "|" + ix.DeDe(i));
            return r;
        }
        // las pruebas: olvida todo lo aprendido
        internal static void OlvidaAprendido() { lock (cerrojoA) { aprendido.Clear(); aprSucio = false; } RocolaOsBuscador2.PonAprendido(null); }
    }
}
