// LA LETRA ALINEADA CON LA VOZ Y EL PEQUENO ADELANTO (la 55, encargo L; la peticion del dueno del 7-12-2026 «Busca una forma de que las letras de
// las canciones se sincronicen perfectamente con el audio» y su decision «Un pequeno adelanto, Alinear con la voz», AGENTS.md). Solo Rocola OS con
// la letra en el cielo (letra_cielo). Estas cuentas son procesamiento de la senal, sin IA (RocolaOs.LetraAlineaVoz.cs).
//
// EL INTERRUPTOR «Alinear la letra con la voz» (clave `letra_alinea`, ENCENDIDO de fabrica; Ctrl+F3, junto a «Letra palabra por palabra»).
// Encendido:
//   1. DE FONDO, en su hilo «letra_alinea» (nice 19: el de menos prioridad; nunca en el hilo de la pantalla ni en el del sonido), para la cancion
//      que suena y la siguiente de la cola que tengan letra SINCRONIZADA de LRCLIB y sean un MP3 tuyo: se decodifica el MP3 por trozos (como suena:
//      libmpg123 en coma flotante y sin los huecos del codificador; nada se copia entero a memoria) y se saca la curva de la voz del centro; con
//      ella, el desfase global de la letra, el sitio de cada verso y el de cada palabra (RocolaOsAlineaCalcula). SI NO ESTA SEGURA, LA LETRA SE
//      QUEDA COMO VIENE. Lo que sale (solo numeros) se guarda por cancion (ruta, tamano y fecha del archivo, y la huella de la letra: si LRCLIB
//      la cambia, se vuelve a medir) en `rocola_letra_alineada.txt` (en los datos; 3 000 renglones como mucho), tambien lo que no fue seguro,
//      para no medir otra vez. La siguiente de la cola pide su letra a LRCLIB SIN guardarla (la 59, barrido 2: al sonar se usa esa misma contestacion,
//      una sola vez; sin ella se pide como siempre: si sale la misma, ya esta alineada).
//   2. EL ADELANTO: cada verso (y su llenado palabra por palabra) se ilumina `letra_adelanto_ms` (150 de fabrica, de 0 a 400; sin mando propio)
//      antes de su tiempo, como Apple Music, para que el ojo llegue a tiempo (lo aplica el dibujo: RocolaOs.LetraCielo.cs).
//   NO SE ALINEA: la letra del MP3 o la de LRCLIB sin tiempos (no hay nada que alinear); una de Spotify (su audio no esta antes de sonar y medirlo
//   mientras suena pediria tocar el camino del sonido: no se hace); una tuya que suena desde Spotify (sustituida: otro master, otro principio)
//   o que tiene una copia mejor (podria sonar la copia); un video.
// Apagado: ni se mide, ni se adelanta, ni se lee la tabla: todo como antes (la letra de LRCLIB tal cual). La letra ya alineada de lo que suena
// vuelve a la de LRCLIB al momento.
//
// CON IA (la 64, clave `letra_ia`, ENCENDIDA de fabrica por decision del dueno, 26-12-2026; RocolaOs.LetraIa.cs): en este mismo hilo. LO QUE SUENA sin nada guardado: primero la de siempre
// (rapida) y se pone; despues la IA, que la cambia desde el verso siguiente. LA SIGUIENTE: la IA directo y, si no es segura, la de siempre. Lo de la IA
// va a la misma tabla con el algoritmo «3» y la version de rocola-letra (tambien los «no»). Apagada, todo como arriba.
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
        internal static bool Va { get { return RocolaOsLetraSuena.Va && RocolaOs.AjusteSiNo(Clave); } }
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
            // (d60) la huella de su letra (se saca una vez) y si se dejo a medias para medir lo que suena
            private ulong huella; private bool conHuella; internal bool Cedido;
            internal ulong Huella { get { if (!conHuella) { huella = RocolaOsAlineaCalcula.Huella(Letra); conHuella = true; } return huella; } }
            // (la 67) la de lo que recibe la IA, y si ahora mismo esta oyendo
            private ulong deIa; private bool conDeIa; internal volatile bool EnIa;
            internal ulong DeIa { get { if (!conDeIa) { deIa = HuellaIa(Letra); conDeIa = true; } return deIa; } }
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
        // LO DE LA IA de una cancion con una letra (la 64): como Hecha, sobre lo que deje la de siempre en los versos que no da por buenos
        private sealed class HechaIa
        {
            internal string Ruta, Texto; internal ulong Huella, Oyo; internal bool Segura;   // (la 67) Oyo: la huella de lo que recibio (HuellaIa)
            internal RocolaOsLetra Orig, Alin;
            internal RocolaOsLetra De(RocolaOsLetra l, Hecha deSiempre)
            {
                if (!Segura || l == null) return null;
                if (ReferenceEquals(Orig, l) && Alin != null) return Alin;
                RocolaOsLetra a = RocolaOsLetraIa.Aplica(l, deSiempre != null ? deSiempre.De(l) : null, Texto);
                if (a == null) return null;
                Orig = l; Alin = a;
                return a;
            }
        }
        private static readonly List<HechaIa> hechasIa = new List<HechaIa>();   // (las ultimas 8)
        private static bool pedidaIa;                  // lo ultimo que se pidio al sonar, ¿ya contaba con la IA?
        // (la 67) LA HUELLA DE LO QUE LA IA RECIBE (tiempos de renglon y texto, sin las palabras con tiempo de LRCLIB). Solo dice si la IA ya oyo eso mismo: la
        // misma letra con palabras y sin ellas es una sola medida. Lo suyo se guarda, se busca y se pone con la huella entera, como siempre: en los versos
        // que la IA no da por buenos queda la de siempre de ESA letra
        private static ulong HuellaIa(RocolaOsLetra l)
        {
            return RocolaOsAlineaCalcula.Huella(l.Palabras == null ? l : new RocolaOsLetra(l.Ruta, l.Proveedor, l.Sincronizada, l.Tiempos, l.Versos));
        }
        // (con el cerrojo) lo de la IA que ya esta en memoria
        private static HechaIa EnMemoriaIa(string ruta, ulong huella)
        {
            foreach (HechaIa h in hechasIa) if (h.Huella == huella && h.Ruta == ruta) return h;
            return null;
        }
        // (con el cerrojo)
        private static HechaIa GuardaIa(string ruta, ulong huella, ulong oyo, string texto)
        {
            for (int i = hechasIa.Count - 1; i >= 0; i--) if (hechasIa[i].Ruta == ruta && hechasIa[i].Huella == huella) hechasIa.RemoveAt(i);
            HechaIa h = new HechaIa { Ruta = ruta, Huella = huella, Oyo = oyo, Texto = texto, Segura = texto != null && texto.StartsWith("S|", StringComparison.Ordinal) };
            hechasIa.Add(h);
            while (hechasIa.Count > 8) hechasIa.RemoveAt(0);
            return h;
        }
        // ¿falta la IA de esta letra? (encendida y sin nada en memoria)
        private static bool FaltaIa(RocolaOsLetra l)
        {
            if (!RocolaOsLetraIa.Va || !l.Sincronizada) return false;
            ulong u = RocolaOsAlineaCalcula.Huella(l);
            lock (cerrojo) return EnMemoriaIa(l.Ruta, u) == null;
        }
        // (la prueba) como recien abierta
        internal static void Olvida() { lock (cerrojo) { hechas.Clear(); hechasIa.Clear(); } rutaAhora = rutaSiguiente = null; }

        private static readonly object cerrojo = new object();
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static Trabajo ahora, siguiente;       // lo pendiente: la que suena va primero
        private static volatile string rutaAhora, rutaSiguiente, midiendo;
        private static readonly List<Hecha> hechas = new List<Hecha>();   // (las ultimas 8, en memoria)
        private static Thread hilo;
        private static volatile bool parar;
        // lo ultimo que se pidio al sonar (para el interruptor encendido con la cancion ya sonando)
        private static string pedidaRuta; private static bool pedidaSust, pedidaIntentada; private static RocolaOsLetra pedidaLetra;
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
            bool ia = RocolaOsLetraIa.Pedida;
            lock (cerrojo)
            {
                if (ia)
                    foreach (HechaIa h in hechasIa)
                        if (h.Ruta == l.Ruta && ReferenceEquals(h.Orig, l) && h.Alin != null) return h.Alin;
                foreach (Hecha h in hechas)
                    if (h.Ruta == l.Ruta && ReferenceEquals(h.Orig, l) && h.Alin != null) return h.Alin;
            }
            return l;
        }
        // AL EMPEZAR A SONAR (el hilo de la letra, con la letra ya en la mano): la alineada si ya se tiene; si no, se encarga y se devuelve la misma
        internal static RocolaOsLetra AlEmpezar(RocolaOsLetra l, RocolaOsLetraSuena.Pedido p)
        {
            lock (cerrojo) { pedidaRuta = p != null ? p.Ruta : null; pedidaSust = p != null && p.Sustituida; pedidaLetra = l; pedidaIntentada = false; pedidaIa = false; }
            if (l == null || p == null || !Va) return l;
            return Intenta(l, false);
        }
        // EL LATIDO (la pantalla, 1 s): apagado, la letra de LRCLIB; si el interruptor se encendio con la cancion ya sonando, se pide su alineacion
        internal static RocolaOsLetra Revisa(RocolaOsLetra l)
        {
            if (l == null) return null;
            if (!Va) return l.Original ?? l;
            if (l.DeIa && !RocolaOsLetraIa.Pedida)
            {   // (la 64: apagada la IA, vuelve la de siempre si se tiene, o la de LRCLIB y se pide)
                RocolaOsLetra v = EnMemoria(l.Original);
                lock (cerrojo) { pedidaIa = false; pedidaIntentada = v.Original != null; }   // (con la de LRCLIB, se vuelve a pedir la de siempre)
                return v;
            }
            if (pedidaIa && !RocolaOsLetraIa.Pedida) pedidaIa = false;   // (apagada con la IA aun trabajando: al volver a encenderla se pide otra vez)
            if (!l.DeIa && RocolaOsLetraIa.Va)
            {   // (la 64: encendida la IA con la cancion ya sonando)
                bool pide; lock (cerrojo) pide = !pedidaIa && ReferenceEquals(pedidaLetra, l.Original ?? l);
                if (pide)
                {
                    RocolaOsLetra o = l.Original ?? l, n = Intenta(o, true);
                    return n.DeIa ? SiNoMovida(l, RocolaOsLetraIa.Cambia(l, n, RocolaOsLetraSuena.PosVista + AdelantoS)) ?? l : l;   // (la de memoria, ya; si no, la pone el hilo)
                }
            }
            if (l.Original != null) return l;
            lock (cerrojo) { if (pedidaIntentada || !ReferenceEquals(pedidaLetra, l)) return l; }
            return Intenta(l, true);
        }
        // la alineada si ya se sabe (memoria o tabla); si no, se encarga medirla. Desde la pantalla (enPantalla) no se mira el disco: lo de la tabla
        // lo busca el hilo y lo pone al momento
        private static RocolaOsLetra Intenta(RocolaOsLetra l, bool enPantalla)
        {
            string r; bool sust;
            bool conIa = RocolaOsLetraIa.Va;
            lock (cerrojo) { pedidaIntentada = true; pedidaIa = conIa; r = pedidaRuta; sust = pedidaSust; }
            rutaAhora = l.Ruta;
            if (r != l.Ruta || sust) return l;   // (d60: una tuya que suena desde Spotify, tampoco la que se alineo con tu MP3: es otra grabacion)
            RocolaOsLetra m = EnMemoria(l);
            bool faltaIa = conIa && FaltaIa(l);
            if (!ReferenceEquals(m, l) && !faltaIa) return m;
            if (enPantalla)
            {
                lock (cerrojo) ahora = new Trabajo { Ruta = l.Ruta, Mp3 = l.Ruta, Letra = l, Sust = sust };
                Arranca();
                despierta.Set();
                return l;
            }
            if (!Sirve(l, l.Ruta, sust)) return m;
            ulong huella = RocolaOsAlineaCalcula.Huella(l);
            lock (cerrojo)
            {
                Hecha h = Busca(l.Ruta, huella);
                if (h != null)
                {
                    if (!faltaIa) return h.De(l) ?? l;   // (la 64: con IA por hacer, se pone lo de siempre y se encarga)
                    m = h.De(l) ?? l;
                }
                // (d60) si el hilo ya mide ESTA letra (como la siguiente), el mismo lo ve (Cede) y sigue; si mide otra (la de versos que LRCLIB dio primero, o la de
                // otra cancion), la deja. Antes se miraba solo la ruta, y la de palabras se quedaba sin alinear la primera vez
                ahora = new Trabajo { Ruta = l.Ruta, Mp3 = l.Ruta, Letra = l, Sust = sust };
            }
            Arranca();
            despierta.Set();
            return m;
        }
        // LA SIGUIENTE DE LA COLA (el latido; null: no hay): se mide antes de que suene (su letra se pide aqui sin guardarla)
        internal static void Siguiente(RocolaOsLetraSuena.Pedido p)
        {
            string ruta = p != null ? p.Ruta : null;
            if (ruta == rutaSiguiente) return;
            abiertaRuta = null; rutaSiguiente = ruta;
            if (p == null || !Va || p.Mp3 == null || RocolaOsCopias.MejorDe(p.Ruta) != null) return;
            lock (cerrojo) siguiente = new Trabajo { Ruta = p.Ruta, Mp3 = p.Mp3, Pedido = p, Siguiente = true };   // (d60: si ya esta medida lo ve el hilo, con SU letra: puede ser otra que la de antes)
            Arranca();
            despierta.Set();
        }
        // LO QUE SUENA (el latido, al cambiar; null: nada): lo que se mide para otra cancion se deja
        internal static void Suena(string ruta) { rutaAhora = ruta; }
        // (d60) LetraSuena acabo de buscar la de lo que suena: ya puede ir la siguiente
        internal static void Despierta() { if (hilo != null) despierta.Set(); }
        // (d60) RECIEN PUESTA la letra de lo que suena: si el hilo acabo de medirla justo antes de que se pusiera (Publica no la encontro), la alineada ya
        internal static void Repasa(RocolaOsLetra l)
        {
            if (l == null || !l.Sincronizada || l.DeIa || !Va) return;
            RocolaOsLetra o = l.Original ?? l;
            ulong u = RocolaOsAlineaCalcula.Huella(o); Hecha h = null; HechaIa hi = null;
            lock (cerrojo)
            {
                foreach (Hecha x in hechas) if (x.Ruta == o.Ruta && x.Huella == u) h = x;
                hi = EnMemoriaIa(o.Ruta, u);
            }
            if (h != null && l.Original == null) Publica(o.Ruta, u, h);
            if (hi != null) PublicaIa(o.Ruta, u, hi);
        }
        internal static void Para() { parar = true; despierta.Set(); RocolaOsLetraIa.Para(); }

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
        internal static string ClaveDe(string ruta, ulong huella) { return ClaveDe(ruta, huella, Algoritmo.ToString(CultureInfo.InvariantCulture)); }
        internal static string ClaveDe(string ruta, ulong huella, string algoritmo)
        {
            try
            {
                FileInfo fi = new FileInfo(ruta);
                if (!fi.Exists) return null;
                return ruta.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ') + "\t" + fi.Length.ToString(CultureInfo.InvariantCulture) + "\t"
                    + fi.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture) + "\t" + huella.ToString("x16", CultureInfo.InvariantCulture)
                    + "\t" + algoritmo;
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
                Trabajo t; bool espera = false;
                lock (cerrojo)
                {
                    t = ahora;
                    if (t != null) ahora = null;
                    // (d60) la siguiente, cuando ya se sepa la letra de lo que suena: con dos canciones pedidas casi seguidas se empezaba por ella
                    else if (siguiente != null && RocolaOsLetraSuena.EnBusca) espera = true;
                    else { t = siguiente; siguiente = null; }
                }
                if (t == null) { despierta.WaitOne(espera ? 1000 : 30000); continue; }
                if (!Va) continue;
                t.Cedido = false;
                try { Hace(t); }
                catch (Exception ex) { RocolaOs.Falla(Nombre, "alinear " + Path.GetFileName(t.Ruta ?? ""), ex); }
                finally { midiendo = null; }
                // (d60) la siguiente que se dejo a medias por lo que suena vuelve a la fila (su letra ya la tiene: no se pide otra vez), si aun es la siguiente
                if (t.Siguiente && t.Cedido) lock (cerrojo) { if (siguiente == null && t.Ruta == rutaSiguiente) siguiente = t; }
            }
        }
        // ¿sigue haciendo falta? (la que suena o la siguiente; y el interruptor encendido)
        private static bool Sigue(Trabajo t) { return !parar && Va && (t.Ruta == rutaAhora || t.Ruta == rutaSiguiente) && !Cede(t); }
        // (d60) ¿SE DEJA LO QUE SE MIDE? Si llego algo de lo que suena («ahora») y es otra cancion u otra letra. Si es ESTA letra (se media como la siguiente y
        // ya suena), no: se da por atendido y al acabar se pone
        private static bool Cede(Trabajo t)
        {
            lock (cerrojo)
            {
                if (ahora == null) return false;
                if (ahora.Ruta == t.Ruta && t.Letra != null)
                {
                    if (ahora.Huella == t.Huella) { ahora = null; return false; }
                    // (la 67) la IA esta oyendo y la otra letra le daria la misma entrada (llegaron las palabras): no se corta. Se queda pendiente: la atiende
                    // HaceIa mientras espera, o el hilo al acabar (y vale lo que la IA contesto)
                    if (t.EnIa && ahora.DeIa == t.DeIa) return false;
                }
                t.Cedido = true; return true;
            }
        }
        // (la 67) CUANTO VA A DURAR LA SIGUIENTE AL SONAR: lo que dura el lector que el calentador ya abrio para ella (es el que va a sonar, con el silencio del
        // final cortado o no, segun hubiera medida al abrirlo). Con otra duracion LRCLIB puede contestar otro registro, y la IA media la cancion dos veces. Se
        // espera a que este abierto (unos segundos), con tope; si no, se calcula (RocolaOsLetraAlineaDuracion)
        private const int EsperaAbiertaMs = 60000;
        private static volatile string abiertaRuta; private static volatile int abiertaDura;
        internal static void Abierta(string ruta, int dura) { abiertaDura = dura; abiertaRuta = ruta; }   // (el latido; 0: no se va a abrir su MP3)
        internal static bool FaltaAbierta(string ruta) { return ruta == rutaSiguiente && ruta != abiertaRuta; }
        private static int EsperaAbierta(Trabajo t)
        {
            for (long fin = Environment.TickCount64 + EsperaAbiertaMs; t.Ruta != abiertaRuta; Thread.Sleep(250))
                if (Environment.TickCount64 >= fin || t.Ruta == rutaAhora || !Sigue(t)) return 0;
            return abiertaDura;
        }

        private static void Hace(Trabajo t)
        {
            RocolaOsLetra l = t.Letra;
            long t0 = Stopwatch.GetTimestamp();
            if (t.Siguiente)
            {   // la siguiente: su letra (sin guardarla), con la duracion de su MP3 como la abre la cadena
                if (!Sigue(t)) return;
                midiendo = t.Ruta;
                if (l == null) l = t.Letra = RocolaOsLetraSuena.DeMemoria(t.Ruta);   // (d60: la que ya se tiene, sin abrir el MP3)
                if (l == null)
                {
                    int dura = 0;
                    if (t.Pedido.Fundido >= 0)
                    {
                        midiendo = null; dura = EsperaAbierta(t); midiendo = t.Ruta;   // (esperando no se mide nada)
                        if (t.Ruta == rutaAhora) return;   // (ya suena: su letra se pide con la duracion de verdad y se mide como la que suena)
                    }
                    if (!Sigue(t)) return;
                    if (dura <= 0) dura = (int)Math.Round(Form1.RocolaOsLetraAlineaDuracion(t.Mp3, t.Pedido.Fundido));
                    if (dura <= 0 || !Sigue(t)) return;
                    t.Pedido.Duracion = dura;
                    l = t.Letra = RocolaOsLetraSuena.BuscaAdelantada(t.Pedido);
                }
                if (l == null || !Sirve(l, t.Ruta, false)) return;
            }
            else if (!Sirve(l, t.Ruta, t.Sust)) return;
            if (RocolaOsLetraIa.Va && RocolaOsLetraIa.Prepara()) { try { HaceIa(t, l); } finally { RocolaOsLetraIa.Suelta(); } }
            else DeSiempre(t, l, t0);
        }

        // LA 64, CON IA: lo que suena, primero la de siempre y despues la IA; la siguiente, la IA y, si no es segura, la de siempre
        internal static Action PruebaHaceIa;   // (pruebas: un error a media IA)
        private static void HaceIa(Trabajo t, RocolaOsLetra l)
        {
            PruebaHaceIa?.Invoke();
            ulong huella = t.Huella;
            string claveIa = ClaveDe(t.Ruta, huella, RocolaOsLetraIa.Algoritmo);
            if (claveIa == null) return;
            HechaIa hi;
            lock (cerrojo) hi = EnMemoriaIa(t.Ruta, huella);
            if (hi == null)
            {
                string g = RocolaOsLetraAlineaTabla.Lee(claveIa);
                if (g != null) lock (cerrojo) hi = GuardaIa(t.Ruta, huella, t.DeIa, g);
            }
            if (hi != null)
            {
                if (hi.Segura) PublicaIa(t.Ruta, huella, hi); else DeSiempre(t, l, Stopwatch.GetTimestamp());
                return;
            }
            bool siempre = false;   // ¿ya se hizo la de siempre en este trabajo?
            if (!t.Siguiente) { siempre = true; DeSiempre(t, l, Stopwatch.GetTimestamp()); }
            if (!Sigue(t)) return;
            // (la 67) ¿la IA ya oyo esto mismo con la otra version de la letra (con palabras o sin ellas)? Contestaria lo mismo: vale lo que contesto
            string igual = null;
            lock (cerrojo) foreach (HechaIa h in hechasIa) if (h.Ruta == t.Ruta && h.Oyo == t.DeIa) igual = h.Texto;
            if (igual == null && t.DeIa != huella) igual = RocolaOsLetraAlineaTabla.Lee(ClaveDe(t.Ruta, t.DeIa, RocolaOsLetraIa.Algoritmo));
            if (igual != null)
            {
                if (!AnotaIa(t, igual) && !siempre && Sigue(t)) DeSiempre(t, l, Stopwatch.GetTimestamp());
                return;
            }
            midiendo = t.Ruta;
            Trabajo otra = null;   // (la 67) la misma letra con sus palabras, si llego con la IA a medias
            RocolaOsLetraIa.Respuesta r;
            RocolaOsLetraPareja.Paso paso = PasoDe(t);   // (duo-picos: la siguiente, sin prisa: RocolaOs.LetraPareja.cs)
            t.EnIa = true;
            try
            {
                r = RocolaOsLetraIa.Mide(t.Mp3, l, t.Siguiente && t.Ruta != rutaAhora ? 60 : 100, () => Sigue(t), delegate
                {   // (la 67: llego: la de siempre con ella, sin cortar la IA)
                    if (paso != null) paso.Respira();
                    Trabajo o = null;
                    lock (cerrojo) if (ahora != null && ahora.Ruta == t.Ruta && ahora.Huella != t.Huella && ahora.DeIa == t.DeIa) { o = ahora; ahora = null; }
                    if (o != null && Sirve(o.Letra, o.Ruta, o.Sust)) { otra = o; siempre = true; DeSiempre(o, o.Letra, Stopwatch.GetTimestamp()); midiendo = t.Ruta; }
                    // (la siguiente empezo a sonar con la IA a medias: mientras, la de siempre)
                    RocolaOsLetra puesta = RocolaOsLetraSuena.Actual;
                    if (siempre || rutaAhora != t.Ruta || puesta == null || puesta.Ruta != t.Ruta) return;
                    siempre = true; DeSiempre(t, l, Stopwatch.GetTimestamp()); midiendo = t.Ruta;
                });
            }
            finally { t.EnIa = false; }
            if (r != null)
            {
                RocolaOs.Apunta(RocolaOsLetraIa.Nombre, Path.GetFileName(t.Ruta) + (!t.Siguiente ? " (la que suena)" : t.Ruta == rutaAhora ? " (la siguiente, ya sonando)" : " (la siguiente)") + ": "
                    + (r.Segura ? "alineada con IA" : "SIN CAMBIOS (" + r.Texto.Substring(2) + ")") + "; " + r.Resumen);
                bool puesta = AnotaIa(t, r.Texto);
                if (otra != null) AnotaIa(otra, r.Texto);
                if (puesta) return;
            }
            if (!siempre && Sigue(t)) DeSiempre(t, l, Stopwatch.GetTimestamp());
        }
        // LO QUE CONTESTO LA IA para la letra de este trabajo: a la tabla, a la memoria y, si es seguro, a la pantalla (true)
        private static bool AnotaIa(Trabajo t, string texto)
        {
            string clave = ClaveDe(t.Ruta, t.Huella, RocolaOsLetraIa.Algoritmo);
            if (clave != null) RocolaOsLetraAlineaTabla.Pon(clave, texto);
            HechaIa hi;
            lock (cerrojo) hi = GuardaIa(t.Ruta, t.Huella, t.DeIa, texto);
            if (hi.Segura) PublicaIa(t.Ruta, t.Huella, hi);
            return hi.Segura;
        }

        // (duo-picos) solo la siguiente va poco a poco, y solo mientras no suene
        private static RocolaOsLetraPareja.Paso PasoDe(Trabajo t) { return t.Siguiente && t.Ruta != rutaAhora ? new RocolaOsLetraPareja.Paso(() => t.Ruta == rutaAhora) : null; }

        private static void DeSiempre(Trabajo t, RocolaOsLetra l, long t0)
        {
            ulong huella = t.Huella;
            string clave = ClaveDe(t.Ruta, huella);
            if (clave == null) return;
            Hecha h;
            lock (cerrojo) h = Busca(t.Ruta, huella);
            if (h != null) { Publica(t.Ruta, huella, h); return; }
            if (!Sigue(t)) return;
            if (DemoraS > 0)
            {   // (pruebas)
                long fin = Environment.TickCount64 + (long)(DemoraS * 1000);
                while (Environment.TickCount64 < fin) { if (!Sigue(t)) return; Thread.Sleep(100); }
                t0 = Stopwatch.GetTimestamp();
            }
            midiendo = t.Ruta;
            // MEDIR
            long antesMem = GC.GetAllocatedBytesForCurrentThread();
            double total;
            RocolaOsVozCurva c = Form1.RocolaOsLetraAlineaMide(t.Mp3, () => Sigue(t), out total, PasoDe(t));
            if (c == null) return;
            RocolaOsAlineado r;
            try { r = RocolaOsAlineaCalcula.Alinea(c, l, total); }
            finally { c.Dispose(); }
            double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
            long pidio = GC.GetAllocatedBytesForCurrentThread() - antesMem;
            string texto = RocolaOsAlineaCalcula.Texto(l, r);
            RocolaOsLetraAlineaTabla.Pon(clave, texto);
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
                    if (pedidaRuta == ruta && pedidaSust) return null;   // (d60: suena desde Spotify, no tu MP3)
                    if (!ReferenceEquals(h.Orig, actual) && RocolaOsAlineaCalcula.Huella(actual) != huella) return null;
                    return h.De(actual);
                }
            });
        }
        // (revision de la 70) si el dueno ya movio a mano la que se ve, la IA no entra A MEDIA cancion (la mezcla de las dos quedaba movida dos veces, o regresaba): se queda como
        // el la puso, y la de la IA entra la proxima vez, desde el principio. Sin mezcla (aun no se canta nada), entra igual. null: se queda la que esta
        internal static RocolaOsLetra SiNoMovida(RocolaOsLetra vista, RocolaOsLetra nueva) { return nueva != null && nueva.Entera != null && RocolaOsLetraAjuste.Movida(vista) ? null : nueva; }
        // LO DE LA IA a la letra de lo que suena (sin alinear o con la de siempre): desde el verso siguiente al que se canta
        private static void PublicaIa(string ruta, ulong huella, HechaIa h)
        {
            if (h == null || !h.Segura || !RocolaOsLetraIa.Pedida) return;
            double pos = RocolaOsLetraSuena.PosVista + AdelantoS;
            RocolaOsLetraSuena.Alinea(ruta, delegate (RocolaOsLetra actual)
            {
                if (actual == null || actual.DeIa || actual.Ruta != ruta) return null;
                RocolaOsLetra o = actual.Original ?? actual;
                lock (cerrojo)
                {
                    if (pedidaRuta == ruta && pedidaSust) return null;
                    if (!ReferenceEquals(h.Orig, o) && RocolaOsAlineaCalcula.Huella(o) != huella) return null;
                    RocolaOsLetra ia = h.De(o, Busca(ruta, huella));
                    return ia == null ? null : SiNoMovida(actual, RocolaOsLetraIa.Cambia(actual, ia, pos));
                }
            });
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
                    if (!nuevo) SinColaRota(ruta);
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
        // (la 64) UN RENGLON A MEDIAS al final (apagon al escribir): se quita antes de anadir. Pegado al que sigue, su cancion se quedaba con un valor
        // revuelto para siempre (ni IA ni la de siempre)
        private static void SinColaRota(string ruta)
        {
            using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.Read, 1))
            {
                long n = f.Length;
                if (n == 0) return;
                f.Seek(n - 1, SeekOrigin.Begin);
                if (f.ReadByte() == '\n') return;
                long p = n - 1;
                while (p > 0) { f.Seek(p - 1, SeekOrigin.Begin); if (f.ReadByte() == '\n') break; p--; }
                f.SetLength(p);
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
            try
            {
                using (StreamWriter w = new StreamWriter(t, false, Utf8))
                {
                    w.Write("# rocola_letra_alineada.txt: la letra alineada con la voz (RocolaOs.LetraAlinea.cs). Solo numeros.\n");
                    foreach (string s in quedan) { w.Write(s); w.Write('\n'); }
                }
            }
            catch { try { File.Delete(t); } catch { } throw; }   // (la 65, I) con el disco lleno, el de paso a medias no se queda quitando sitio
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
        internal static double RocolaOsLetraAlineaDuracion(string mp3, float fundido = -1f)
        {
            IAudioSource s = null;
            try
            {
                s = ComoEstereo(new RocolaOsFuenteFlotante(mp3, false, false));
                string como; s = RocolaOsSinHuecos(mp3, s, out como);
                // (la 67) SIN EL SILENCIO DEL FINAL si al sonar se le quita (SinSilencios): se le preguntaba a LRCLIB con una duracion aqui y con otra al empezar;
                // contestaba otro registro (otra huella) y la IA media la cancion dos veces
                double total = s.TotalTime.TotalSeconds; MapaSilencios m;
                if (fundido >= 0 && RocolaOsMapaNuevo(mp3, out m))
                {
                    FuenteSinRelleno sr = s as FuenteSinRelleno;
                    if (m.DeEsteArchivo(sr != null ? sr.SegundosCrudos : total))
                    {
                        if (sr != null) m = sr.MapaMusica(m);
                        int tasa = Math.Max(1, s.WaveFormat.SampleRate);
                        PlanSilencios p = PlanSilencios.De(m, tasa, fundido);
                        if (p != null && p.Fin >= 0) total = Math.Min(total, TimeSpan.FromTicks((long)Math.Round((double)p.Fin * TimeSpan.TicksPerSecond / tasa)).TotalSeconds);   // (la cuenta de FuenteSinSilencios.TotalTime)
                    }
                }
                return total;
            }
            catch { return 0; }
            finally { if (s != null) { try { s.Dispose(); } catch { } } }
        }
        // LA CURVA DE LA VOZ DE UN MP3: decodificado por trozos como suena (coma flotante, sin los huecos del codificador). null si no se puede o
        // si 'sigue' dice que ya no hace falta (se mira cada ~2 s de audio)
        internal static RocolaOsVozCurva RocolaOsLetraAlineaMide(string mp3, Func<bool> sigue, out double total, RocolaOsLetraPareja.Paso paso = null)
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
                    if (paso != null) paso.Respira();   // (duo-picos)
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
