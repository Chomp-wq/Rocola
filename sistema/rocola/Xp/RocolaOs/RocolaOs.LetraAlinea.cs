// LA LETRA ALINEADA CON LA VOZ Y EL PEQUENO ADELANTO (la 55, encargo L; la peticion del dueno del 7-12-2026 «Busca una forma de que las letras de
// las canciones se sincronicen perfectamente con el audio» y su decision «Un pequeno adelanto, Alinear con la voz», AGENTS.md). Solo Rocola OS con
// la letra en el cielo (letra_cielo). SIN IA: las cuentas son procesamiento de la senal (RocolaOs.LetraAlineaVoz.cs).
//
// EL INTERRUPTOR «Alinear la letra con la voz» (clave `letra_alinea`, ENCENDIDO de fabrica; Ctrl+F3, junto a «Letra palabra por palabra»).
// Encendido:
//   1. DE FONDO, en su hilo «letra_alinea» (nice 19: el de menos prioridad; nunca en el hilo de la pantalla ni en el del sonido), para la cancion
//      que suena y la siguiente de la cola que tengan letra SINCRONIZADA de LRCLIB y sean un MP3 tuyo: se decodifica el MP3 por trozos (como suena:
//      libmpg123 en coma flotante y sin los huecos del codificador; nada se copia entero a memoria) y se saca la curva de la voz del centro; con
//      ella, el desfase global de la letra, el sitio de cada verso y el de cada palabra (RocolaOsAlineaCalcula). SI NO ESTA SEGURA, LA LETRA SE
//      QUEDA COMO VIENE. Lo que sale (solo numeros) se guarda por cancion (ruta, tamano y fecha del archivo, y la huella de la letra: si LRCLIB
//      la cambia, se vuelve a medir) en `rocola_letra_alineada.txt` (en los datos; 3 000 renglones como mucho), tambien lo que no fue seguro,
//      para no medir otra vez. La siguiente de la cola pide su letra a LRCLIB SIN guardarla (al sonar se pide como siempre: la que se ve es
//      siempre la que se pidio al sonar; si sale la misma, ya esta alineada).
//   2. EL ADELANTO: cada verso (y su llenado palabra por palabra) se ilumina `letra_adelanto_ms` (150 de fabrica, de 0 a 400; sin mando propio)
//      antes de su tiempo, como Apple Music, para que el ojo llegue a tiempo (lo aplica el dibujo: RocolaOs.LetraCielo.cs).
//   NO SE ALINEA: la letra del MP3 o la de LRCLIB sin tiempos (no hay nada que alinear); una de Spotify (su audio no esta antes de sonar y medirlo
//   mientras suena pediria tocar el camino del sonido: no se hace); una tuya que suena desde Spotify (sustituida: otro master, otro principio)
//   o que tiene una copia mejor (podria sonar la copia); un video.
// Apagado: ni se mide, ni se adelanta, ni se lee la tabla: todo como antes (la letra de LRCLIB tal cual). La letra ya alineada de lo que suena
// vuelve a la de LRCLIB al momento.
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLetraAlinea
    {
        internal const string Nombre = "letra_alinea", Clave = "letra_alinea", ClaveAdelanto = "letra_adelanto_ms";
        internal const int Algoritmo = 2;              // (si cambian las cuentas, se sube: lo de la tabla de antes se vuelve a medir. 2: 8-12-2026, la suma suave, con voces de verdad)
        internal const int AdelantoMaxMs = 400;

        // ¿ENCENDIDO? (con Rocola OS y la letra del cielo)
        internal static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida("letra_cielo") && RocolaOs.AjusteSiNo(Clave); } }
        // EL ADELANTO (s): 0 con el interruptor apagado
        internal static double AdelantoS
        {
            get
            {
                if (!Va) return 0;
                int ms = RocolaOs.AjusteEntero(ClaveAdelanto);
                return Math.Max(0, Math.Min(AdelantoMaxMs, ms)) / 1000.0;
            }
        }

        // ---------------------------------------------------------------- lo de cada cancion
        private sealed class Trabajo
        {
            internal string Ruta, Mp3;
            internal RocolaOsLetra Letra;              // la de lo que suena (null en la siguiente: se pide aqui)
            internal RocolaOsLetraSuena.Pedido Pedido; // (la siguiente: lo que se le pregunta a LRCLIB)
            internal bool Siguiente, Sust;
        }
        // LO MEDIDO DE UNA CANCION (con una letra: su huella): el renglon de la tabla y, ya armada, la letra alineada de la ultima letra que se uso
        private sealed class Hecha
        {
            internal string Ruta, Texto; internal ulong Huella; internal bool Segura;
            internal RocolaOsLetra Orig, Alin;
            // LA ALINEADA de la letra l (con esta huella): armada una vez por letra
            internal RocolaOsLetra De(RocolaOsLetra l)
            {
                if (!Segura || l == null) return null;
                if (ReferenceEquals(Orig, l) && Alin != null) return Alin;
                RocolaOsLetra a = RocolaOsAlineaCalcula.Aplica(l, RocolaOsAlineaCalcula.DeTexto(l, Texto));
                if (a == null) return null;
                a.Original = l; Orig = l; Alin = a;
                return a;
            }
        }
        private static readonly object cerrojo = new object();
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static Trabajo ahora, siguiente;       // lo pendiente: la que suena va primero
        private static volatile string rutaAhora, rutaSiguiente, midiendo;
        private static readonly List<Hecha> hechas = new List<Hecha>();   // (las ultimas 8, en memoria)
        private static Thread hilo;
        private static volatile bool parar;
        // lo ultimo que se pidio al sonar (para el interruptor encendido con la cancion ya sonando)
        private static string pedidaRuta; private static bool pedidaSust, pedidaIntentada; private static RocolaOsLetra pedidaLetra;
        private static long medidas, seguras, deTabla;
        internal static long Medidas { get { return Interlocked.Read(ref medidas); } }
        internal static bool Midiendo { get { return midiendo != null; } }

        // ---------------------------------------------------------------- (pruebas) la demora y el reloj de los cuadros
        // ROCOLA_LETRA_ALINEA_DEMORA_S: el hilo espera esos segundos antes de medir (para medir con el reposo ya a la vista).
        // ROCOLA_LETRA_ALINEA_RELOJ=archivo: cada cuadro del cielo, un renglon «ms intervalo midiendo» (lo que tardo la pantalla desde el cuadro de
        // antes, midiendo o no), anadido al archivo cada 5 s. Sin las variables no hacen nada.
        private static readonly double DemoraS = DemoraDe(Environment.GetEnvironmentVariable("ROCOLA_LETRA_ALINEA_DEMORA_S"));
        private static double DemoraDe(string e) { double s; return double.TryParse(e, NumberStyles.Float, CultureInfo.InvariantCulture, out s) && s > 0 ? s : 0; }
        private static readonly string relojArchivo = Environment.GetEnvironmentVariable("ROCOLA_LETRA_ALINEA_RELOJ");
        internal static readonly bool Reloj = !string.IsNullOrEmpty(relojArchivo);
        private static StringBuilder relojSb; private static double relojAntes = -1, relojEscrito = -1;
        internal static void Cuadro(double ms)   // (la pantalla, con Reloj)
        {
            if (relojSb == null) relojSb = new StringBuilder(1 << 16);
            if (relojAntes >= 0) relojSb.Append(ms.ToString("0.0", CultureInfo.InvariantCulture)).Append(' ').Append((ms - relojAntes).ToString("0.00", CultureInfo.InvariantCulture)).Append(Midiendo ? " 1\n" : " 0\n");
            relojAntes = ms;
            if (relojEscrito < 0) relojEscrito = ms;
            if (ms - relojEscrito >= 5000) { relojEscrito = ms; try { File.AppendAllText(relojArchivo, relojSb.ToString()); } catch { } relojSb.Clear(); }
        }

        // ---------------------------------------------------------------- desde RocolaOs.LetraSuena.cs
        // LA LETRA DE MEMORIA: la alineada de esta letra si ya se tiene (sin leer nada), o la misma
        internal static RocolaOsLetra EnMemoria(RocolaOsLetra l)
        {
            if (l == null || !l.Sincronizada || l.Original != null || !Va) return l;
            lock (cerrojo)
            {
                foreach (Hecha h in hechas)
                    if (h.Ruta == l.Ruta && ReferenceEquals(h.Orig, l) && h.Alin != null) return h.Alin;
            }
            return l;
        }
        // AL EMPEZAR A SONAR (el hilo de la letra, con la letra ya en la mano): la alineada si ya se tiene; si no, se encarga y se devuelve la misma
        internal static RocolaOsLetra AlEmpezar(RocolaOsLetra l, RocolaOsLetraSuena.Pedido p)
        {
            lock (cerrojo) { pedidaRuta = p != null ? p.Ruta : null; pedidaSust = p != null && p.Sustituida; pedidaLetra = l; pedidaIntentada = false; }
            if (l == null || p == null || !Va) return l;
            return Intenta(l, false);
        }
        // EL LATIDO (la pantalla, 1 s): apagado, la letra de LRCLIB; si el interruptor se encendio con la cancion ya sonando, se pide su alineacion
        internal static RocolaOsLetra Revisa(RocolaOsLetra l)
        {
            if (l == null) return null;
            if (!Va) return l.Original ?? l;
            if (l.Original != null) return l;
            lock (cerrojo) { if (pedidaIntentada || !ReferenceEquals(pedidaLetra, l)) return l; }
            return Intenta(l, true);
        }
        // la alineada si ya se sabe (memoria o tabla); si no, se encarga medirla. Desde la pantalla (enPantalla) no se mira el disco: lo de la tabla
        // lo busca el hilo y lo pone al momento
        private static RocolaOsLetra Intenta(RocolaOsLetra l, bool enPantalla)
        {
            string r; bool sust;
            lock (cerrojo) { pedidaIntentada = true; r = pedidaRuta; sust = pedidaSust; }
            rutaAhora = l.Ruta;
            if (r != l.Ruta) return l;
            RocolaOsLetra m = EnMemoria(l);
            if (!ReferenceEquals(m, l)) return m;
            if (enPantalla)
            {
                lock (cerrojo) ahora = new Trabajo { Ruta = l.Ruta, Mp3 = l.Ruta, Letra = l, Sust = sust };
                Arranca();
                despierta.Set();
                return l;
            }
            if (!Sirve(l, l.Ruta, sust)) return l;
            ulong huella = RocolaOsAlineaCalcula.Huella(l);
            lock (cerrojo)
            {
                Hecha h = Busca(l.Ruta, huella);
                if (h != null) { if (h.Segura) Interlocked.Increment(ref deTabla); return h.De(l) ?? l; }
                if (midiendo == l.Ruta) return l;   // (se esta midiendo como la siguiente: al acabar se pone)
                ahora = new Trabajo { Ruta = l.Ruta, Mp3 = l.Ruta, Letra = l, Sust = sust };
            }
            Arranca();
            despierta.Set();
            return l;
        }
        // LA SIGUIENTE DE LA COLA (el latido; null: no hay): se mide antes de que suene (su letra se pide aqui sin guardarla)
        internal static void Siguiente(RocolaOsLetraSuena.Pedido p)
        {
            string ruta = p != null ? p.Ruta : null;
            if (ruta == rutaSiguiente) return;
            rutaSiguiente = ruta;
            if (p == null || !Va || p.Mp3 == null || RocolaOsCopias.MejorDe(p.Ruta) != null) return;
            lock (cerrojo)
            {
                foreach (Hecha h in hechas) if (h.Ruta == p.Ruta) return;   // (ya medida en la sesion)
                siguiente = new Trabajo { Ruta = p.Ruta, Mp3 = p.Mp3, Pedido = p, Siguiente = true };
            }
            Arranca();
            despierta.Set();
        }
        // LO QUE SUENA (el latido, al cambiar; null: nada): lo que se mide para otra cancion se deja
        internal static void Suena(string ruta) { rutaAhora = ruta; }
        internal static void Para() { parar = true; despierta.Set(); }

        // ¿Se puede alinear? LRCLIB sincronizada, un MP3 tuyo que existe, que no suena desde Spotify ni tiene una copia mejor
        private static bool Sirve(RocolaOsLetra l, string ruta, bool sustituida)
        {
            if (l == null || !l.Sincronizada || l.Proveedor != "LRCLIB" || l.Tiempos == null || ruta == null || sustituida) return false;
            if (ruta.StartsWith("spotify:", StringComparison.Ordinal) || !ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return false;
            try { if (!File.Exists(ruta)) return false; } catch { return false; }
            return RocolaOsCopias.MejorDe(ruta) == null;
        }

        // ---------------------------------------------------------------- lo hecho: en memoria (8) y en la tabla
        // (con el cerrojo) lo de una ruta y una huella: de memoria o de la tabla; null si no se ha medido
        private static Hecha Busca(string ruta, ulong huella)
        {
            for (int i = 0; i < hechas.Count; i++)
                if (hechas[i].Ruta == ruta && hechas[i].Huella == huella)
                {
                    Hecha h = hechas[i]; hechas.RemoveAt(i); hechas.Add(h); return h;
                }
            string clave = ClaveDe(ruta, huella);
            if (clave == null) return null;
            string t = RocolaOsLetraAlineaTabla.Lee(clave);
            if (t == null) return null;
            return Guarda(ruta, huella, t);
        }
        // (con el cerrojo)
        private static Hecha Guarda(string ruta, ulong huella, string texto)
        {
            for (int i = hechas.Count - 1; i >= 0; i--) if (hechas[i].Ruta == ruta && hechas[i].Huella == huella) hechas.RemoveAt(i);
            Hecha h = new Hecha { Ruta = ruta, Huella = huella, Texto = texto, Segura = texto != null && texto.StartsWith("S|", StringComparison.Ordinal) };
            hechas.Add(h);
            while (hechas.Count > 8) hechas.RemoveAt(0);
            return h;
        }
        // LA CLAVE DE LA TABLA: la ruta, el tamano y la fecha del archivo, la huella de la letra y el algoritmo (null si el archivo no se puede mirar)
        internal static string ClaveDe(string ruta, ulong huella)
        {
            try
            {
                FileInfo fi = new FileInfo(ruta);
                if (!fi.Exists) return null;
                return ruta.Replace('\t', ' ').Replace('\n', ' ') + "\t" + fi.Length.ToString(CultureInfo.InvariantCulture) + "\t"
                    + fi.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture) + "\t" + huella.ToString("x16", CultureInfo.InvariantCulture)
                    + "\t" + Algoritmo.ToString(CultureInfo.InvariantCulture);
            }
            catch { return null; }
        }

        // ---------------------------------------------------------------- el hilo
        private static void Arranca()
        {
            lock (cerrojo) { if (hilo == null && !parar) hilo = RocolaOs.Hilo(Nombre, Bucle); }
        }
        private static void Bucle()
        {
            while (!parar)
            {
                Trabajo t;
                lock (cerrojo)
                {
                    t = ahora ?? siguiente;
                    if (t != null && ReferenceEquals(t, ahora)) ahora = null; else siguiente = null;
                }
                if (t == null) { despierta.WaitOne(30000); continue; }
                if (!Va) continue;
                try { Hace(t); }
                catch (Exception ex) { RocolaOs.Falla(Nombre, "alinear " + Path.GetFileName(t.Ruta ?? ""), ex); }
                finally { midiendo = null; }
            }
        }
        // ¿sigue haciendo falta? (la que suena o la siguiente; y el interruptor encendido)
        private static bool Sigue(string ruta) { return !parar && Va && (ruta == rutaAhora || ruta == rutaSiguiente); }

        private static void Hace(Trabajo t)
        {
            RocolaOsLetra l = t.Letra;
            long t0 = Stopwatch.GetTimestamp();
            if (t.Siguiente)
            {   // la siguiente: su letra (sin guardarla), con la duracion de su MP3 como la abre la cadena
                lock (cerrojo) { foreach (Hecha x in hechas) if (x.Ruta == t.Ruta) return; }
                if (!Sigue(t.Ruta)) return;
                midiendo = t.Ruta;
                double dur = Form1.RocolaOsLetraAlineaDuracion(t.Mp3);
                if (dur <= 0 || !Sigue(t.Ruta)) return;
                t.Pedido.Duracion = (int)Math.Round(dur);
                l = RocolaOsLetraSuena.BuscaAdelantada(t.Pedido);
                if (l == null || !Sirve(l, t.Ruta, false)) return;
            }
            else if (!Sirve(l, t.Ruta, t.Sust)) return;
            ulong huella = RocolaOsAlineaCalcula.Huella(l);
            string clave = ClaveDe(t.Ruta, huella);
            if (clave == null) return;
            Hecha h;
            lock (cerrojo) h = Busca(t.Ruta, huella);
            if (h != null) { if (h.Segura) Interlocked.Increment(ref deTabla); Publica(t.Ruta, huella, h); return; }
            if (!Sigue(t.Ruta)) return;
            if (DemoraS > 0)
            {   // (pruebas)
                long fin = Environment.TickCount64 + (long)(DemoraS * 1000);
                while (Environment.TickCount64 < fin) { if (!Sigue(t.Ruta)) return; Thread.Sleep(100); }
                t0 = Stopwatch.GetTimestamp();
            }
            midiendo = t.Ruta;
            // MEDIR
            long antesMem = GC.GetAllocatedBytesForCurrentThread();
            double total;
            RocolaOsVozCurva c = Form1.RocolaOsLetraAlineaMide(t.Mp3, () => Sigue(t.Ruta), out total);
            if (c == null) return;
            RocolaOsAlineado r;
            try { r = RocolaOsAlineaCalcula.Alinea(c, l, total); }
            finally { c.Dispose(); }
            Interlocked.Increment(ref medidas);
            double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
            long pidio = GC.GetAllocatedBytesForCurrentThread() - antesMem;
            string texto = RocolaOsAlineaCalcula.Texto(l, r);
            RocolaOsLetraAlineaTabla.Pon(clave, texto);
            if (r.Seguro) Interlocked.Increment(ref seguras);
            RocolaOs.Apunta(Nombre, Path.GetFileName(t.Ruta) + (t.Siguiente ? " (la siguiente)" : "") + ": "
                + (r.Seguro ? "alineada: desfase " + Math.Round(r.Global * 1000).ToString("0", CultureInfo.InvariantCulture) + " ms, " + r.Movidos + " versos movidos a la voz, "
                    + r.ConPalabras + " con sus palabras a sus silabas (confianza " + r.Confianza + ", " + r.Cuadran + " de " + r.Versos + " versos cuadran)"
                    : "SIN CAMBIOS (" + r.Porque + ")")
                + "; medida en " + ms.ToString("0", CultureInfo.InvariantCulture) + " ms, " + (pidio / 1024).ToString(CultureInfo.InvariantCulture) + " KB pedidos");
            lock (cerrojo) h = Guarda(t.Ruta, huella, texto);
            Publica(t.Ruta, huella, h);
        }
        // LO MEDIDO A LA LETRA DE LO QUE SUENA, si es esa cancion y esa letra (de LRCLIB, sin alinear todavia)
        private static void Publica(string ruta, ulong huella, Hecha h)
        {
            if (h == null || !h.Segura || !Va) return;
            RocolaOsLetraSuena.Alinea(ruta, delegate (RocolaOsLetra actual)
            {
                if (actual == null || actual.Original != null || actual.Ruta != ruta) return null;
                lock (cerrojo)
                {
                    if (!ReferenceEquals(h.Orig, actual) && RocolaOsAlineaCalcula.Huella(actual) != huella) return null;
                    return h.De(actual);
                }
            });
        }

        // (la prueba y el estado) lo que lleva la sesion
        internal static string Resumen()
        {
            return "medidas=" + Medidas.ToString(CultureInfo.InvariantCulture) + " seguras=" + Interlocked.Read(ref seguras).ToString(CultureInfo.InvariantCulture)
                + " de_la_tabla=" + Interlocked.Read(ref deTabla).ToString(CultureInfo.InvariantCulture);
        }
    }

    // ---------------------------------------------------------------- LA TABLA: rocola_letra_alineada.txt (en los datos)
    // Un renglon por cancion medida: «ruta TAB tamano TAB fecha TAB huella TAB algoritmo TAB lo medido» (solo numeros: RocolaOsAlineaCalcula.Texto).
    // Un indice en memoria (la huella de 64 bits de la clave -> donde empieza su renglon: unos 24 bytes por cancion). Se anade al final; si pasa de
    // 3 500 renglones se rehace con los 3 000 mas nuevos (un renglon por clave: el ultimo). Solo el hilo «letra_alinea» (y la prueba) la tocan.
    internal static class RocolaOsLetraAlineaTabla
    {
        internal const int Tope = 3000, Holgura = 500;
        private static readonly object cerrojo = new object();
        private static Dictionary<ulong, long> indice;
        private static string indiceDe;
        private static int renglones;
        private static readonly Encoding Utf8 = new UTF8Encoding(false);
        internal static string RutaOverride;   // (la prueba)
        internal static string Ruta { get { return RutaOverride ?? RocolaOs.Datos("rocola_letra_alineada.txt"); } }

        private static ulong HuellaClave(byte[] b, int o, int n)
        {
            ulong h = 14695981039346656037UL;
            for (int i = o; i < o + n; i++) { h ^= b[i]; h *= 1099511628211UL; }
            return h;
        }
        // (con el cerrojo) el indice del archivo de ahora: se arma recorriendo sus bytes (sin un string por renglon)
        private static void Indice()
        {
            string ruta = Ruta;
            if (indice != null && indiceDe == ruta) return;
            indice = new Dictionary<ulong, long>(); indiceDe = ruta; renglones = 0;
            if (!File.Exists(ruta)) return;
            byte[] buf = ArrayPool<byte>.Shared.Rent(1 << 16);
            byte[] lin = ArrayPool<byte>.Shared.Rent(1 << 14);
            try
            {
                using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1))
                {
                    long pos = 0, ini = 0; int n, largo = 0, tabs = 0, finClave = -1; bool larga = false;
                    while ((n = f.Read(buf, 0, buf.Length)) > 0)
                    {
                        for (int i = 0; i < n; i++, pos++)
                        {
                            byte b = buf[i];
                            if (b == (byte)'\n')
                            {
                                if (!larga && finClave > 0 && lin[0] != (byte)'#') { indice[HuellaClave(lin, 0, finClave)] = ini; renglones++; }
                                ini = pos + 1; largo = 0; tabs = 0; finClave = -1; larga = false;
                                continue;
                            }
                            if (finClave < 0 && b == (byte)'\t' && ++tabs == 5) finClave = largo;
                            if (largo < lin.Length) lin[largo++] = b; else if (finClave < 0) larga = true;
                        }
                    }
                }
            }
            catch { indice = new Dictionary<ulong, long>(); renglones = 0; }
            finally { ArrayPool<byte>.Shared.Return(buf); ArrayPool<byte>.Shared.Return(lin); }
        }
        // LO GUARDADO de una clave (lo de despues de la clave) o null
        internal static string Lee(string clave)
        {
            lock (cerrojo)
            {
                try
                {
                    Indice();
                    byte[] k = Utf8.GetBytes(clave);
                    long donde;
                    if (!indice.TryGetValue(HuellaClave(k, 0, k.Length), out donde)) return null;
                    using (FileStream f = new FileStream(Ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096))
                    {
                        f.Seek(donde, SeekOrigin.Begin);
                        using (StreamReader sr = new StreamReader(f, Utf8))
                        {
                            string s = sr.ReadLine();
                            if (s == null || !s.StartsWith(clave + "\t", StringComparison.Ordinal)) return null;
                            return s.Substring(clave.Length + 1);
                        }
                    }
                }
                catch { return null; }
            }
        }
        // GUARDA lo de una clave (un renglon al final)
        internal static void Pon(string clave, string valor)
        {
            lock (cerrojo)
            {
                try
                {
                    Indice();
                    string ruta = Ruta;
                    bool nuevo = !File.Exists(ruta);
                    byte[] lin = Utf8.GetBytes((nuevo ? "# rocola_letra_alineada.txt: la letra alineada con la voz (RocolaOs.LetraAlinea.cs). Solo numeros.\n" : "")
                        + clave + "\t" + valor.Replace('\n', ' ') + "\n");
                    long donde;
                    using (FileStream f = new FileStream(ruta, FileMode.Append, FileAccess.Write, FileShare.Read, 4096))
                    {
                        donde = f.Position + (nuevo ? Utf8.GetByteCount("# rocola_letra_alineada.txt: la letra alineada con la voz (RocolaOs.LetraAlinea.cs). Solo numeros.\n") : 0);
                        f.Write(lin, 0, lin.Length);
                    }
                    byte[] k = Utf8.GetBytes(clave);
                    indice[HuellaClave(k, 0, k.Length)] = donde; renglones++;
                    if (renglones > Tope + Holgura) Recorta();
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsLetraAlinea.Nombre, "guardar en rocola_letra_alineada.txt", ex); }
            }
        }
        // (con el cerrojo) LOS 3 000 MAS NUEVOS, uno por clave (el ultimo)
        private static void Recorta()
        {
            string ruta = Ruta, t = ruta + ".t";
            List<string> l = new List<string>();
            foreach (string s in File.ReadLines(ruta, Utf8)) if (s.Length > 0 && s[0] != '#') l.Add(s);
            HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            List<string> quedan = new List<string>();
            for (int i = l.Count - 1; i >= 0 && quedan.Count < Tope; i--)
            {
                string s = l[i]; int c = 0, tabs = 0;
                for (; c < s.Length; c++) if (s[c] == '\t' && ++tabs == 5) break;
                if (vistas.Add(s.Substring(0, c))) quedan.Add(s);
            }
            quedan.Reverse();
            using (StreamWriter w = new StreamWriter(t, false, Utf8))
            {
                w.Write("# rocola_letra_alineada.txt: la letra alineada con la voz (RocolaOs.LetraAlinea.cs). Solo numeros.\n");
                foreach (string s in quedan) { w.Write(s); w.Write('\n'); }
            }
            File.Move(t, ruta, true);
            indice = null; Indice();
        }
        // (la prueba) olvidar el indice (otro archivo)
        internal static void Olvida() { lock (cerrojo) { indice = null; indiceDe = null; renglones = 0; } }
        internal static int Renglones { get { lock (cerrojo) { Indice(); return renglones; } } }
    }

    public partial class Form1
    {
        // LA DURACION DE UN MP3 como la abre la cadena nueva (coma flotante y sin huecos): la que se le manda a LRCLIB para la siguiente. 0 si no se puede
        internal static double RocolaOsLetraAlineaDuracion(string mp3)
        {
            IAudioSource s = null;
            try
            {
                s = ComoEstereo(new RocolaOsFuenteFlotante(mp3, false, false));
                string como; s = RocolaOsSinHuecos(mp3, s, out como);
                return s.TotalTime.TotalSeconds;
            }
            catch { return 0; }
            finally { if (s != null) { try { s.Dispose(); } catch { } } }
        }
        // LA CURVA DE LA VOZ DE UN MP3: decodificado por trozos como suena (coma flotante, sin los huecos del codificador). null si no se puede o
        // si 'sigue' dice que ya no hace falta (se mira cada ~2 s de audio)
        internal static RocolaOsVozCurva RocolaOsLetraAlineaMide(string mp3, Func<bool> sigue, out double total)
        {
            total = 0;
            IAudioSource s = null; RocolaOsVozCurva c = null; float[] buf = null; bool bien = false;
            try
            {
                s = ComoEstereo(new RocolaOsFuenteFlotante(mp3, false, false));
                string como; s = RocolaOsSinHuecos(mp3, s, out como);
                total = s.TotalTime.TotalSeconds;
                int tasa = s.WaveFormat.SampleRate, ch = s.WaveFormat.Channels;
                c = new RocolaOsVozCurva(tasa, ch, total);
                buf = ArrayPool<float>.Shared.Rent(8192 * ch);
                int lote = 8192 * ch - (8192 * ch) % ch, k; long leidas = 0, mira = 0;
                while ((k = s.Read(buf, 0, lote)) > 0)
                {
                    c.Procesa(buf, 0, k);
                    leidas += k;
                    if (leidas - mira >= 2L * tasa * ch) { mira = leidas; if (sigue != null && !sigue()) return null; }
                    if (leidas > (long)RocolaOsVozCurva.MaxSegundos * tasa * ch) break;
                }
                bien = true;
                return c;
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsLetraAlinea.Nombre, "decodificar " + Path.GetFileName(mp3), ex); return null; }
            finally
            {
                if (buf != null) ArrayPool<float>.Shared.Return(buf);
                if (s != null) { try { s.Dispose(); } catch { } }
                if (!bien && c != null) c.Dispose();
            }
        }
    }
}
