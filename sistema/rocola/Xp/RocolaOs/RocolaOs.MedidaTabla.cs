// LA MEDIDA NUEVA: LA TABLA, LA MEDIDA AL ENTRAR A LA COLA, EL REPASO DE FONDO Y LA MEDIDA EN VIVO (cadena de sonido nueva, CADENA_NUEVA.md
// §1.2 y §5; el medidor, RocolaOs.Medida.cs; los datos, RocolaOs.MedidaNueva.cs).
//
// LA TABLA: rocola_medida_nueva.txt en la carpeta de datos (aparte de las tablas de XP: nunca se escriben las de XP). Un renglon por cancion y
// cadena, con el SELLO del archivo como rocola_fuentes.txt (largo, creada, escrita: si el archivo cambia, lo medido ya no vale):
//   ROCOLA-MEDIDA-NUEVA v1
//   cadena TAB ruta TAB largo TAB creada TAB escrita TAB algoritmo TAB huellaB TAB segundos TAB lufs TAB dbtp TAB pico TAB lra TAB mudo TAB
//   invertido TAB continuaL TAB continuaR TAB zumbido TAB tercios (30, en decimas de dB, con «;») TAB unix TAB picos del EQ del dueno (10, en
//   decimas de dBFS, con «;») TAB corte de agudos (Hz). (Los dos ultimos desde el 28-11-2026: 21 campos; un renglon de 19 se lee sin ellos.)
//   Y desde el 28-11-2026 (para borrar el repaso de XP en la fase 2; 24 campos, uno de 21 se lee sin ellos): TAB el mapa de silencios de lo crudo
//   («desde;hasta;hueco_desde;hueco_hasta;dura» en s, «-» lo que no hay, como el algoritmo 3 de XP; «-» entero: sin mapa) TAB el zumbido que busco
//   la medida nueva en lo crudo (-1 no lo busco, 0 no hay, 50 o 60; «zumbido» de arriba es el que se le quito al medir) TAB donde empieza y acaba
//   de verdad («inicio;fin» en s, bloques de 400 ms a menos de 20 LU de la integrada, como InicioUtil/FinUtil del algoritmo 6; «-» no se sabe).
// Solo numeros y la ruta (o «spotify:track:ID»). Se anaden renglones; al leerla, si sobra mas de un tercio, se reescribe con el ultimo de cada
// una (con EscribeSeguro de XP). Algoritmo 0 = solo los arreglos (medida en vivo que pidio un arreglo: la siguiente vez se mide con el puesto).
//
// QUIEN MIDE (solo si la cadena nueva suena, o si alguien la pide: Pedida):
//   - LA COLA: cada segundo el latido mira lo que suena y la cola; una cancion tuya sin medida valida se mide ya (hilo «medida_nueva-cola», por
//     debajo de la musica y de la pantalla: la prioridad por debajo de lo normal de XP), por delante del repaso. Si no da tiempo, suena con la
//     estimacion conservadora (RocolaOs.CadenaNuevaGanancia.cs), fija toda la cancion, y la siguiente vez ya va medida.
//   - EL REPASO DE FONDO (hilo «medida_nueva-fondo», nice 19: por debajo del repaso de XP): toda la biblioteca, las mas pedidas primero
//     (songCounts de XP, y a igualdad las de hace menos), 50 ms de pausa entre una y otra.
//   - EN VIVO (Spotify, o una que sono sin medida): RocolaOsMedidorVivo; si sono entera (97 % y 30 s o mas, desde el principio), se guarda.
// Cada medida: la cancion entera decodificada en coma flotante y pasada por la cadena (A, o B con las piezas del billar) a ganancia 1 y sin el
// ecualizador del dueno; si pide un arreglo (canal mudo, invertido, continua), otra pasada con el arreglo puesto.
// (28-11-2026, «El MP3 al maximo»: CADENA_NUEVA_A.md) LA PRIMERA PASADA ARMA TAMBIEN LA FICHA de la cancion (RocolaOs.MedidaFicha.cs): cada
// cuadro a la revision y lo que sale del descompresor al analisis (RocolaOs.MedidaMp3.cs); si trae cuadros rotos, una descarga cortada, mono
// metido en estereo, retumbe bajo 20 Hz o enfasis, la segunda pasada los lleva puestos (la tapa, el fundido, el mono, el paso alto, el
// des-enfasis: RocolaOs.MedidaArreglos.cs) y lo medido es lo que suena. Con la ficha ya hecha, una sola pasada con lo suyo. Antes de medir, si
// otro archivo con el MISMO CONTENIDO ya tiene ficha (se movio o se le cambiaron las etiquetas), se pasa todo sin medir (P11). EL REPASO DE
// FONDO, de fabrica, solo mide con la rocola libre y con un hilo por nucleo (RocolaOs.MedidaLibre.cs); con medida_solo_callada=0, callada: sin pausa; sonando o con alguien eligiendo, deja
// la mitad del tiempo libre entre una y otra (30-11-2026, A10: con 4 nucleos o mas, DOS a la vez tambien con musica; con menos, uno).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static partial class RocolaOsMedidaTabla
    {
        internal const string Archivo = "rocola_medida_nueva.txt";
        internal const string Cabecera = "ROCOLA-MEDIDA-NUEVA v1";
        // (la 55, PM: RocolaOs.TablasMemoria.cs) la llave es la cadena y la ruta sin armar «A|ruta» (antes Clave: una cadena por renglon y por busqueda),
        // comparadas igual (sin mayusculas) y con el mismo numero de dispersion: el diccionario se recorre en el mismo orden que antes
        private static readonly ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva> tabla = new ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva>(RocolaOsClaveMedidaIgual.Una);
        private static volatile bool cargada;
        internal static bool Cargada { get { return cargada; } }
        internal static int Cuantas { get { return tabla.Count; } }
        internal static int Version;   // sube con cada medida nueva (lo tipico de la biblioteca se rehace)
        private static RocolaOsClaveMedida Clave(string ruta, char cadena) { return new RocolaOsClaveMedida(ruta, cadena); }
        internal static string Ruta { get { return RocolaOs.Datos(Archivo); } }

        // (la 59) la medida de Spotify hecha con la noche quitando grave lleva esta marca tras la huella: vale como las demas, y se rehace de dia
        internal const string MarcaNoche = "~noche";
        internal static bool HuellaVale(string h)
        {
            string ya = RocolaOsCadenaB.HuellaAhora;
            if (h == null || ya == null) return h == ya;   // (como comparando los textos enteros)
            if (!h.StartsWith(ya, StringComparison.Ordinal)) return false;
            // (la 59, rendimiento) lo que va detras de la huella, sin armar tres textos por medida: con las 118 000 medidas con otra curva eran ~50 MB por vuelta
            ReadOnlySpan<char> x = h.AsSpan(ya.Length);
            if (x.StartsWith(RocolaOsPuente.Marca, StringComparison.Ordinal)) x = x.Slice(RocolaOsPuente.Marca.Length);
            return x.Length == 0 || x.SequenceEqual(MarcaNoche);
        }
        // LO MEDIDO de esa cancion con esa cadena, sin mirar el archivo (el disco: las demas pistas)
        internal static RocolaOsMedidaNueva Busca(string ruta, char cadena)
        {
            if (ruta == null) return null;
            RocolaOsMedidaNueva m;
            if (!tabla.TryGetValue(Clave(ruta, cadena), out m)) return null;
            if (cadena == 'B' && !HuellaVale(m.HuellaB)) return OtraVale(m) ?? RocolaOsPuente.De(m) ?? RocolaOsPuente.De(m.Otra);   // (la 59) con otra curva: corregida, si se puede (RocolaOs.Puente59.cs)
            return m;
        }
        // LO MEDIDO QUE VALE: el mismo archivo (su sello) y, con la B, sus mismas piezas
        internal static RocolaOsMedidaNueva Valida(string ruta, char cadena)
        {
            RocolaOsMedidaNueva m = Busca(ruta, cadena);
            return DelArchivo(ruta, m);
        }
        private static RocolaOsMedidaNueva DelArchivo(string ruta, RocolaOsMedidaNueva m)
        {
            if (m == null) return null;
            if (ruta.StartsWith("spotify:", StringComparison.Ordinal)) return m;
            long l, c, e;
            if (!Sello(ruta, out l, out c, out e) || l != m.Largo || c != m.Creada || e != m.Escrita) return null;
            return m;
        }
        // LO MEDIDO CON LA CURVA DE AHORA, sin puentes: lo que decide si todavia falta medirla (la cola y el repaso). No fabrica puentes
        internal static RocolaOsMedidaNueva Cruda(string ruta, char cadena)
        {
            RocolaOsMedidaNueva m;
            if (ruta == null || !tabla.TryGetValue(Clave(ruta, cadena), out m) || (cadena == 'B' && !HuellaVale(m.HuellaB) && (m = OtraVale(m)) == null)) return null;
            return DelArchivo(ruta, m);
        }
        // (la 55, PM: RocolaOs.SelloArchivo.cs) sin un FileInfo por archivo: lo mismo con una llamada a statx (o con FileInfo si es un caso raro). Lo
        // piden el filtro del repaso (dos por cancion al arrancar), las copias (cada cancion en cada pasada) y la ficha
        internal static bool Sello(string ruta, out long largo, out long creada, out long escrita) { return RocolaOsSelloArchivo.Mira(ruta, out largo, out creada, out escrita); }
        // LAS DE TUS CANCIONES con esa cadena (sin Spotify; la B, con sus piezas de ahora): para el techo y el nivel juntos (RocolaOs.SalidaNuevaTecho.cs)
        internal static List<RocolaOsMedidaNueva> Tuyas(char cadena) { List<RocolaOsMedidaNueva> l = new List<RocolaOsMedidaNueva>(); Tuyas(cadena, l); return l; }
        // (6-12-2026, la 53, A3) lo mismo en una lista que se reusa (la vacia antes): la estimacion que aprende no reserva otra de ~1 MB cada vez
        internal static void Tuyas(char cadena, List<RocolaOsMedidaNueva> l)
        {
            l.Clear();
            foreach (KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva> kv in tabla)
            {
                RocolaOsMedidaNueva m = kv.Value;
                if (m.Cadena != cadena || m.Alg != RocolaOsMedidaNueva.Algoritmo || m.Ruta == null || m.Ruta.StartsWith("spotify:", StringComparison.Ordinal)) continue;
                if (cadena == 'B' && m.HuellaB != RocolaOsCadenaB.HuellaAhora && (m = OtraVale(m) ?? RocolaOsPuente.De(m)) == null) continue;   // (la 59: tambien las puenteadas)
                l.Add(m);
            }
        }
        // todas las medidas buenas de esa cadena (lo tipico de la biblioteca: RocolaOsPicosEq.Tipico)
        internal static IEnumerable<RocolaOsMedidaNueva> Todas(char cadena)
        {
            foreach (KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva> kv in tabla)
                if (kv.Value.Cadena == cadena && kv.Value.Alg == RocolaOsMedidaNueva.Algoritmo && !kv.Value.Muda) yield return DeAhora(kv.Value);
        }
        // (la 59, la pantalla parada al empezar una de Spotify) LAS LLAVES DE LAS DE SPOTIFY, aparte. Al armar una de Spotify sin medir se recorria la tabla ENTERA
        // buscandolas (118 000 canciones para hallar unas 200) y dos veces (la ganancia con el ecualizador automatico y sin el): de 80 a 160 ms con la pantalla
        // parada en CADA una (aqui; en el A4, mas). Solo llaves: lo medido se pregunta a la tabla de siempre, asi nunca hay dos versiones de lo mismo.
        private static readonly ConcurrentDictionary<RocolaOsClaveMedida, bool> llavesSpotify = new ConcurrentDictionary<RocolaOsClaveMedida, bool>(RocolaOsClaveMedidaIgual.Una);
        private static void LlaveSpotify(RocolaOsClaveMedida k) { if (k.Ruta != null && k.Ruta.StartsWith("spotify:", StringComparison.OrdinalIgnoreCase)) llavesSpotify[k] = true; }
        internal static IEnumerable<RocolaOsMedidaNueva> DeSpotify(char cadena)
        {
            foreach (KeyValuePair<RocolaOsClaveMedida, bool> kl in llavesSpotify)
            {
                RocolaOsMedidaNueva m;
                if (tabla.TryGetValue(kl.Key, out m) && m.Cadena == cadena && m.Alg == RocolaOsMedidaNueva.Algoritmo && m.Ruta != null && m.Ruta.StartsWith("spotify:", StringComparison.Ordinal))
                    yield return DeAhora(m);
            }
        }
        // (para la prueba) como antes: la tabla entera
        internal static IEnumerable<RocolaOsMedidaNueva> DeSpotifyRecorriendo(char cadena)
        {
            foreach (KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva> kv in tabla)
                if (kv.Value.Cadena == cadena && kv.Value.Alg == RocolaOsMedidaNueva.Algoritmo && kv.Value.Ruta != null && kv.Value.Ruta.StartsWith("spotify:", StringComparison.Ordinal))
                    yield return DeAhora(kv.Value);
        }
        // (la 59) la de la B con otra curva, corregida si se puede; si no, tal cual (como antes)
        private static RocolaOsMedidaNueva DeAhora(RocolaOsMedidaNueva m) { return m.Cadena == 'B' && !HuellaVale(m.HuellaB) ? OtraVale(m) ?? RocolaOsPuente.De(m) ?? m : m; }
        // (la 59) LAS DOS DE LA TECNICA 3 («mono sin cancelaciones»). Cambia lo que se mide, y la tabla solo guardaba una por cancion: encenderla un rato
        // pisaba la buena y, al apagarla, esa cancion iba con la estimacion (2,8 dB mas baja) hasta medirla otra vez. Ahora la que se pisa se queda detras
        // de la nueva si es del mismo archivo y solo se distinguen en eso, y vuelve a valer al momento (tambien al leer la tabla, que las trae las dos).
        private const string MarcaMono = ";mb1";
        private static RocolaOsMedidaNueva OtraVale(RocolaOsMedidaNueva m) { RocolaOsMedidaNueva o = m.Otra; return o != null && HuellaVale(o.HuellaB) ? o : null; }
        private static bool SoloElMono(RocolaOsMedidaNueva a, RocolaOsMedidaNueva b)
        {
            string x = a.HuellaB, y = b.HuellaB;
            return x != null && y != null && a.Alg == b.Alg && a.Largo == b.Largo && a.Creada == b.Creada && a.Escrita == b.Escrita
                && x.Contains(MarcaMono, StringComparison.Ordinal) != y.Contains(MarcaMono, StringComparison.Ordinal) && x.Replace(MarcaMono, "") == y.Replace(MarcaMono, "");
        }
        // 'vieja' es la que 'm' va a sustituir en la tabla
        private static void Enlaza(RocolaOsMedidaNueva m, RocolaOsMedidaNueva vieja)
        {
            if (ReferenceEquals(m, vieja)) return;
            RocolaOsMedidaNueva o = SoloElMono(m, vieja) ? vieja : vieja.Otra != null && SoloElMono(m, vieja.Otra) ? vieja.Otra : null;
            if (o == vieja && o.Otra != null) { o = vieja.Copia(); }   // (sin cadena de tres: su «Otra» es de la huella de 'm')
            m.Otra = o;
        }

        // ---------- leer y escribir ----------
        private static readonly object cerrojoCarga = new object(), cerrojoEscribe = new object();
        internal static void Carga()
        {
            if (cargada) return;
            bool yo = false;
            lock (cerrojoCarga)
            {
                if (cargada) return;
                int lineas = 0;
                // (la 55, B28: RocolaOs.MedidaTablaRapida.cs) con la copia rapida, lo que ella cubre sale de ahi y del texto solo lo de despues
                long t0 = Environment.TickCount64, libre, desde = 0; int nuevos = 0; bool entero = false, delBak = false, leida = false, compactada = false;
                string rapida = RocolaOsTablaRapida.Medida.Ruta(out libre);
                List<RocolaOsClaveMedida> orden = rapida != null ? new List<RocolaOsClaveMedida>() : null;
                int cambios0 = Volatile.Read(ref cambiosFuera);
                try
                {
                    CargaTabla(Ruta, rapida, tabla, orden, out lineas, out desde, out nuevos, out entero, out delBak);
                    leida = true;
                    int otras = 0; foreach (RocolaOsMedidaNueva m in tabla.Values) if (m.Otra != null) otras++;
                    if (lineas - tabla.Count - otras >= 200 && lineas > (tabla.Count + otras) * 3 / 2)
                    {
                        compactada = true;
                        StringBuilder sb = new StringBuilder(Cabecera + "\n");
                        foreach (RocolaOsMedidaNueva m in tabla.Values) { if (m.Otra != null) Renglon(sb, m.Otra); Renglon(sb, m); }
                        lock (cerrojoEscribe) Form1.RocolaOsEscribeSeguro(Ruta, sb.ToString());
                        RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, Archivo + " compactada: " + lineas + " renglones a " + tabla.Count);
                    }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "leer " + Archivo, ex); }
                Interlocked.Increment(ref Version); RocolaOsCopias.TocadaTodo();
                cargada = true; yo = true;
                if (leida && rapida != null) DespuesDeCargar(rapida, libre, orden, lineas, desde, nuevos, entero, delBak, compactada, cambios0, Environment.TickCount64 - t0);
            }
            if (yo) AlCargar();   // (la 59) FUERA del cerrojo (el hilo que mide lo de la cola lo espera) y con la copia rapida ya escrita (una medida nueva a media cuenta la dejaba sin escribir)
            RocolaOsInvertidoRevisa.Intenta();   // (1-12-2026, M1) si la tabla de fichas ya esta, a revisar lo marcado «invertido» con el criterio viejo
        }
        // (la 59) LO TIPICO DE LA BIBLIOTECA Y LAS PAREJAS A-B, YA HECHOS cuando se arme la primera que los pida (una sin medir): los contaba ahi mismo, recorriendo
        // toda la tabla con la pantalla parada (con 118 000 medidas, cientos de ms). Aqui, en el hilo que acaba de leer la tabla; los mismos numeros
        private static void AlCargar()
        {
            try { RocolaOsTonoTabla.Adelanta(); }   // (la 68) la tabla del tono, leida aqui, tambien con pocas medidas
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "la tabla del tono por adelantado (se lee al pedirla)", ex); }
            if (tabla.Count < 2000) return;   // (con pocas no cuesta nada contarlo al pedirlo, y asi entran las recien medidas: como antes)
            try { RocolaOsPicosEq.Adelanta('B'); RocolaOsPicosEq.Adelanta('A'); Form1.RocolaOsDiferenciaBAdelanta(); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "lo tipico de la biblioteca por adelantado (se cuenta al pedirlo)", ex); }
        }
        // (1-12-2026, M1) quita las medidas que dicen «canal invertido» y cuya ficha dice que no (ver RocolaOsInvertidoRevisa); cuantas
        internal static int QuitaInvertidasQueLaFichaNiega()
        {
            int n = 0;
            Interlocked.Increment(ref cambiosFuera);   // (la 55, B28) la tabla en memoria ya no es lo que dice el texto: la copia rapida no se escribe de ella
            foreach (KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva> kv in tabla)
                if (kv.Value.Invertido && kv.Value.Ruta != null && RocolaOsFichas.NoEsInvertida(kv.Value.Ruta) && tabla.TryRemove(kv.Key, out _)) n++;
            if (n > 0) { Interlocked.Increment(ref Version); RocolaOsCopias.TocadaTodo(); }
            return n;
        }
        internal static void Pon(RocolaOsMedidaNueva m)
        {
            if (m == null || m.Ruta == null || m.Puente) return;   // (la 59: una puente es solo de memoria)
            Interlocked.Increment(ref cambiosFuera);   // (la 55, B28) antes de tocar la tabla: si se estaba leyendo, la copia rapida no se escribe
            RocolaOsMedidaNueva v; if (m.Cadena == 'B' && tabla.TryGetValue(Clave(m.Ruta, m.Cadena), out v)) Enlaza(m, v);   // (la 59, la tecnica 3)
            tabla[Clave(m.Ruta, m.Cadena)] = m; LlaveSpotify(Clave(m.Ruta, m.Cadena));
            Interlocked.Increment(ref Version);
            RocolaOsCopias.Tocada(m.Ruta);   // (la 53, Q1) las copias repetidas solo se rehacen si la medida es de una cancion de algun grupo
            StringBuilder sb = new StringBuilder();
            lock (cerrojoEscribe)
            {
                try
                {
                    if (!File.Exists(Ruta)) sb.Append(Cabecera).Append('\n');
                    Renglon(sb, m);
                    AnexaSeguro(Ruta, sb.ToString());
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "escribir " + Archivo, ex); }
            }
        }
        // (30-11-2026, revision) AGREGAR AL FINAL SIN PEGARSE A UN RENGLON CORTADO: tras un apagon a media escritura el archivo puede acabar sin «\n» y
        // el renglon que se agrega se pegaria a el (se perderia el bueno). La primera vez que este proceso agrega a cada archivo se mira su ultimo
        // byte y, si no es «\n», se agrega uno. Solo una vez por archivo y proceso; quien llama ya tiene su cerrojo.
        private static readonly HashSet<string> anexados = new HashSet<string>(StringComparer.Ordinal);
        internal static void AnexaSeguro(string ruta, string texto)
        {
            bool primera; lock (anexados) primera = anexados.Add(ruta);
            if (primera)
            {
                try
                {
                    using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        if (fs.Length > 0) { fs.Seek(-1, SeekOrigin.End); if (fs.ReadByte() != '\n') texto = "\n" + texto; }
                }
                catch { }   // (no existe todavia o no se pudo mirar: se agrega tal cual)
            }
            try { File.AppendAllText(ruta, texto, new UTF8Encoding(false)); }
            catch { lock (anexados) anexados.Remove(ruta); throw; }
        }
        private static string N(double v, string f) { return double.IsNegativeInfinity(v) ? "-inf" : v.ToString(f, CultureInfo.InvariantCulture); }
        internal static void Renglon(StringBuilder sb, RocolaOsMedidaNueva m)
        {
            sb.Append(m.Cadena).Append('\t').Append(m.Ruta.Replace('\t', ' ').Replace('\n', ' ')).Append('\t')
              .Append(m.Largo.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(m.Creada.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(m.Escrita.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(m.Alg.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(string.IsNullOrEmpty(m.HuellaB) ? "-" : m.HuellaB).Append('\t')
              .Append(N(m.Segundos, "0.00")).Append('\t').Append(N(m.Lufs, "0.00")).Append('\t').Append(N(m.TpDb, "0.00")).Append('\t')
              .Append(N(m.PicoDb, "0.00")).Append('\t').Append(N(m.Lra, "0.0")).Append('\t')
              .Append(m.CanalMudo.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(m.Invertido ? "1" : "0").Append('\t')
              .Append(N(m.ContinuaL, "0.000000")).Append('\t').Append(N(m.ContinuaR, "0.000000")).Append('\t')
              .Append(m.ZumbidoHz.ToString(CultureInfo.InvariantCulture)).Append('\t');
            if (m.Tercios == null) sb.Append('-');
            else for (int b = 0; b < m.Tercios.Length; b++) { if (b > 0) sb.Append(';'); sb.Append(((int)Math.Round(m.Tercios[b] * 10)).ToString(CultureInfo.InvariantCulture)); }
            sb.Append('\t').Append(m.Unix.ToString(CultureInfo.InvariantCulture)).Append('\t');
            if (m.PicosEq == null) sb.Append('-');
            else for (int b = 0; b < m.PicosEq.Length; b++) { if (b > 0) sb.Append(';'); sb.Append(((int)Math.Round(m.PicosEq[b] * 10)).ToString(CultureInfo.InvariantCulture)); }
            sb.Append('\t').Append(((int)Math.Round(m.CorteHz)).ToString(CultureInfo.InvariantCulture))
              .Append('\t').Append(RocolaOsMedidaNueva.SilenciosTexto(m.ConSilencios, m.Silencios)).Append('\t').Append(m.ZumbidoMedido.ToString(CultureInfo.InvariantCulture))
              .Append('\t').Append(float.IsNaN(m.InicioUtil) || float.IsNaN(m.FinUtil) ? "-" : N(m.InicioUtil, "0.0") + ";" + N(m.FinUtil, "0.0")).Append('\n');
        }
        private static double D(ReadOnlySpan<char> s) { return RocolaOsTexto.D(s); }
        private static long L(ReadOnlySpan<char> s) { return RocolaOsTexto.L(s); }
        internal static RocolaOsMedidaNueva DeRenglon(string l) { return DeRenglon(l.AsSpan()); }
        // (2-12-2026, F4) los campos por posiciones, sin Split: solo se crean las cadenas que se guardan (la ruta y la huella de la B)
        private static ReadOnlySpan<char> Campo(ReadOnlySpan<char> l, Span<int> ini, Span<int> fin, int k) { return l.Slice(ini[k], fin[k] - ini[k]); }
        internal static RocolaOsMedidaNueva DeRenglon(ReadOnlySpan<char> l) { return DeRenglon(l, null); }
        // (la 55, PM: RocolaOs.TablasMemoria.cs) la ruta, la misma cadena que la de la biblioteca; la huella de la B, una copia por texto (vistas: la
        // de la tabla que se lee; null, una nueva); y el mapa de silencios sin cadenas. Lo leido es lo mismo.
        internal static RocolaOsMedidaNueva DeRenglon(ReadOnlySpan<char> l, RocolaOsVistas vistas)
        {
            Span<int> ini = stackalloc int[32], fin = stackalloc int[32];
            int nc = RocolaOsTexto.Campos(l, '\t', ini, fin);
            if (nc > 32) nc = 32;   // (los de mas no se leen: solo se pregunta si hay 19, 21, 23 o 24)
            ReadOnlySpan<char> c0 = l.Slice(ini[0], fin[0] - ini[0]);
            if (nc < 19 || c0.Length != 1 || (c0[0] != 'A' && c0[0] != 'B') || fin[1] == ini[1]) return null;
            RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
            m.Cadena = c0[0]; m.Ruta = RocolaOsRutas.De(Campo(l, ini, fin, 1)); m.Largo = L(Campo(l, ini, fin, 2)); m.Creada = L(Campo(l, ini, fin, 3)); m.Escrita = L(Campo(l, ini, fin, 4)); m.Alg = (int)L(Campo(l, ini, fin, 5)); m.HuellaB = RocolaOsVistas.De(vistas, Campo(l, ini, fin, 6));
            m.Segundos = D(Campo(l, ini, fin, 7)); m.Lufs = D(Campo(l, ini, fin, 8)); m.TpDb = D(Campo(l, ini, fin, 9)); m.PicoDb = D(Campo(l, ini, fin, 10)); m.Lra = D(Campo(l, ini, fin, 11));
            m.CanalMudo = (int)L(Campo(l, ini, fin, 12)); m.Invertido = Campo(l, ini, fin, 13).SequenceEqual("1"); m.ContinuaL = (float)D(Campo(l, ini, fin, 14)); m.ContinuaR = (float)D(Campo(l, ini, fin, 15)); m.ZumbidoHz = (int)L(Campo(l, ini, fin, 16));
            ReadOnlySpan<char> c17 = Campo(l, ini, fin, 17);
            if (!c17.SequenceEqual("-"))
            {
                if (RocolaOsTexto.Cuantos(c17, ';') == RocolaOsMedidaNueva.Bandas)
                {
                    m.Tercios = new float[RocolaOsMedidaNueva.Bandas];
                    ReadOnlySpan<char> resto = c17;
                    for (int b = 0; b < m.Tercios.Length; b++) { ReadOnlySpan<char> t = RocolaOsTexto.Siguiente(resto, ';', out resto); m.Tercios[b] = L(t) / 10f; }
                }
            }
            m.Unix = L(Campo(l, ini, fin, 18));
            if (nc >= 21)
            {   // (28-11-2026) los picos de las sondas del EQ del dueno y el corte de agudos; un renglon de antes (19 campos) va sin ellos
                ReadOnlySpan<char> c19 = Campo(l, ini, fin, 19);
                if (!c19.SequenceEqual("-") && RocolaOsTexto.Cuantos(c19, ';') == EcualizadorDueno.Bandas)
                {
                    m.PicosEq = new float[EcualizadorDueno.Bandas];
                    ReadOnlySpan<char> resto = c19;
                    for (int b = 0; b < m.PicosEq.Length; b++) { ReadOnlySpan<char> t = RocolaOsTexto.Siguiente(resto, ';', out resto); m.PicosEq[b] = L(t) / 10f; }
                }
                m.CorteHz = Math.Max(0f, (float)L(Campo(l, ini, fin, 20)));
            }
            if (nc >= 23)
            {   // (28-11-2026) el mapa de silencios y el zumbido de la medida nueva; uno de antes (21 campos): sin mapa y el zumbido de XP
                m.ConSilencios = RocolaOsTablasTexto.Silencios(Campo(l, ini, fin, 21), out m.Silencios);
                long z = L(Campo(l, ini, fin, 22)); m.ZumbidoMedido = z == 0 || z == 50 || z == 60 ? (int)z : -1;
            }
            ReadOnlySpan<char> c23 = nc >= 24 ? Campo(l, ini, fin, 23) : default;
            if (nc >= 24 && !c23.SequenceEqual("-"))
            {
                if (RocolaOsTexto.Cuantos(c23, ';') == 2)
                {
                    ReadOnlySpan<char> resto = c23; double ui = D(RocolaOsTexto.Siguiente(resto, ';', out resto)), uf;
                    if (!double.IsNaN(ui) && !double.IsNaN(uf = D(resto)) && ui >= 0 && uf > ui && uf < 36000) { m.InicioUtil = (float)ui; m.FinUtil = (float)uf; }
                }
            }
            if (double.IsNaN(m.Lufs) || double.IsNaN(m.TpDb) || float.IsNaN(m.ContinuaL) || float.IsNaN(m.ContinuaR)) return null;
            if (m.CanalMudo < -1 || m.CanalMudo > 1) m.CanalMudo = -1;
            return m;
        }
    }

    // LOS DOS HILOS DE LA MEDIDA (la cola y el fondo)
    internal static partial class RocolaOsMedidaTrabajo
    {
        internal const int PausaFondoMs = 50;
        internal sealed class Pedido { internal string Ruta; internal char Cadena; internal int ZumbidoHz; internal RocolaOsMedidaNueva Arreglos; internal long PedidaTs; }
        private static readonly ConcurrentQueue<Pedido> cola = new ConcurrentQueue<Pedido>();
        private static List<Pedido> fondo = new List<Pedido>();
        private static int fondoI;
        // (30-11-2026, revision) la lista del repaso SIN filtrar por sello: la filtra un hilo del fondo (Valida mira el archivo, un stat por cancion)
        private static List<Pedido> sinFiltrar; private static int generacion;
        private static readonly object cerrojo = new object();
        private static readonly HashSet<string> enCurso = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly AutoResetEvent hayCola = new AutoResetEvent(false);
        private static AutoResetEvent[] hayFondo;           // uno por hilo del repaso: con uno solo, el aviso lo podia gastar el hilo que no filtra
        private static volatile bool parar, arrancado;
        internal static volatile bool Pedida;               // (la comparacion ciega: medir aunque la cadena nueva no suene)
        // (28-11-2026, «lo mas rapido posible aunque este en segundo plano»: CADENA_NUEVA_A.md, «El repaso de fondo»)
        internal static volatile bool Deprisa;              // la rocola libre (lo pone el latido): sin pausa y todos los nucleos
        // (2-12-2026, U2: RocolaOs.MedidaRepaso.cs) «medir solo con la rocola libre»: Callada = lo que mira el latido (con «solo libre», libre: nada sonando ni en la cola, sin video ni
        // ventanas y 20 s sin tocar nada; con la clave en 0, como en la 67: un minuto; no cuenta el freno); SoloCallada = la clave medida_solo_callada. Con las dos puestas el repaso espera; la COLA no.
        internal const string ClaveSoloCallada = "medida_solo_callada";
        // (la 68) MEDIR LA BIBLIOTECA DE FONDO (de fabrica 1). Apagada, para el repaso (y para las copias y los huecos de lo que nadie pidio) la rocola nunca esta
        // libre: no toma canciones y suelta la que lleva. LA COLA NO CAMBIA: lo pedido se mide siempre y primero
        internal const string ClaveFondo = "medida_fondo";
        internal static volatile bool FondoApagado;
        internal static bool LeeSolo() { FondoApagado = !RocolaOs.AjusteSiNo(ClaveFondo); return FondoApagado || RocolaOs.AjusteSiNo(ClaveSoloCallada); }
        internal static volatile bool Callada, SoloCallada = true;   // (de fabrica 1 desde el 29-12-2026; el latido pone la del mando)
        internal static readonly int Hilos = Math.Max(1, Environment.ProcessorCount - 1);   // los que puede haber (A4: 1; A10: 3)
        // (29-12-2026) con la rocola libre y «solo libre»: un hilo por nucleo (A4: 2); el de mas, a nice 19. ROCOLA_CN_HILOS_LIBRE=1|2 (las pruebas)
        internal static readonly int HilosLibre = HilosLibreDe(Environment.GetEnvironmentVariable("ROCOLA_CN_HILOS_LIBRE"), Math.Max(1, Environment.ProcessorCount), Hilos);
        internal static int HilosLibreDe(string env, int nucleos, int hilos)
        {
            int n;
            if (env != null && int.TryParse(env.Trim(), out n) && n >= 1) return Math.Min(n, Math.Max(nucleos, hilos));
            return Math.Max(hilos, nucleos);
        }
        internal static volatile int Permitidos = 1;        // los que miden ahora: callada, Hilos; sonando o eligiendo, ConMusica; frenado, uno con pausa
        // (30-11-2026, A10) cuantos miden con musica o con alguien eligiendo (sin freno): DOS con 4 nucleos o mas (Hilos >= 3), uno con menos (el A4);
        // las pruebas lo fijan con ROCOLA_CN_CON_MUSICA=1|2 (la maquina de pruebas tiene 4 nucleos y la rocola de hoy 2); nunca mas que Hilos
        internal const int ConMusicaConNucleos = 2;
        internal static readonly int ConMusica = ConMusicaDe(Environment.GetEnvironmentVariable("ROCOLA_CN_CON_MUSICA"), Hilos);
        internal static int ConMusicaDe(string env, int hilos)
        {
            int n;
            if (env != null && int.TryParse(env.Trim(), out n) && n >= 1) return Math.Min(n, hilos);
            return hilos >= 3 ? ConMusicaConNucleos : 1;
        }
        internal static long FrenoHastaMs;                  // el sonido o la pantalla se atrasaron: hasta aqui, uno solo y despacio
        internal static long Frenos;
        internal static int Trabajando;                      // cuantos del fondo miden ahora
        internal static long Hechas, EnVivo, Fallidas;
        internal static double UltimaMs;
        internal static int EnCola { get { return cola.Count; } }
        private static volatile bool repasoListo;           // (U2) la lista del repaso ya esta filtrada por sello: «Pendientes» dice lo que de verdad falta
        // cuantas faltan por medir, o -1 si no se sabe (la biblioteca se esta armando o filtrando, o el repaso aun no empezo): mientras el hilo del fondo filtra la
        // lista (un stat por cancion) «Pendientes» cuenta la biblioteca entera y la lista de verdad esta vacia: ni una cosa ni la otra es lo que falta
        internal static int FaltanPorMedir { get { lock (cerrojo) return repasoListo && sinFiltrar == null ? Math.Max(0, fondo.Count - fondoI) + devueltas.Count + EnLaMano() : -1; } }
        internal static int Pendientes { get { lock (cerrojo) return Math.Max(0, fondo.Count - fondoI) + (sinFiltrar != null ? sinFiltrar.Count : 0); } }
        internal static bool Trabaja { get { return RocolaOsCadenasNuevas.Suena || Pedida; } }
        // (las pruebas de P10: sin el repaso de fondo, para ver la espera de la medida al abrir) ROCOLA_CN_SIN_REPASO=1
        private static readonly bool SinRepaso = Environment.GetEnvironmentVariable("ROCOLA_CN_SIN_REPASO") == "1";
        internal static readonly ConcurrentQueue<RocolaOsMedidaNueva> Vivas = new ConcurrentQueue<RocolaOsMedidaNueva>();

        internal static void Arranca()
        {
            if (arrancado) return;
            arrancado = true;
            AutoResetEvent[] ev = new AutoResetEvent[Math.Max(1, HilosLibre)];
            for (int k = 0; k < ev.Length; k++) ev[k] = new AutoResetEvent(false);
            hayFondo = ev;
            RocolaOs.Hilo(RocolaOsCadenasNuevas.Medida + "-fondo", delegate { Fondo(0); });
            for (int k = 1; k < HilosLibre; k++) { int cual = k; RocolaOs.Hilo(RocolaOsCadenasNuevas.Medida + "-fondo" + (k + 1), delegate { Fondo(cual); }); }
            RocolaOs.Hilo(RocolaOsCadenasNuevas.Medida + "-cola", ThreadPriority.BelowNormal, Cola);
        }
        internal static void Para() { parar = true; hayCola.Set(); DespiertaFondo(); Avisa(); }
        internal static void Despierta() { hayCola.Set(); }
        internal static void DespiertaFondo() { AutoResetEvent[] h = hayFondo; if (h != null) foreach (AutoResetEvent e in h) e.Set(); }
        internal static void PideYa(Pedido p) { if (p != null && p.Ruta != null) { p.PedidaTs = System.Diagnostics.Stopwatch.GetTimestamp(); cola.Enqueue(p); hayCola.Set(); } }
        // (30-11-2026, revision) 'lista': todas las canciones, sin mirar sus archivos (se llama desde el hilo de la pantalla); el fondo deja las
        // que no tienen medida y ficha VALIDAS (con el sello del archivo: uno re-etiquetado, cambiado o copiado a otro disco se vuelve a medir)
        internal static void Repasa(List<Pedido> lista) { lock (cerrojo) { fondo = new List<Pedido>(); fondoI = 0; sinFiltrar = lista; generacion++; repasoListo = false; if (lista != null && lista.Count > 0) CambiaCadena(lista[0].Cadena); } DespiertaFondo(); }
        private static void FiltraFondo(List<Pedido> todas, int gen)
        {
            List<Pedido> faltan = new List<Pedido>();
            char cadena = todas.Count > 0 ? todas[0].Cadena : 'A';
            int k = 0;
            foreach (Pedido q in todas)
            {
                if (parar || ((++k & 63) == 0 && Volatile.Read(ref generacion) != gen)) return;
                if (RocolaOsMedidaTabla.Cruda(q.Ruta, q.Cadena) is RocolaOsMedidaNueva v && v.Alg == RocolaOsMedidaNueva.Algoritmo && RocolaOsFichas.Valida(q.Ruta) != null) continue;
                // (2-12-2026, F3) la lista de la ultima hora se reusa: con la B, los arreglos de la medida de la A que ya haya (antes la hora rehacia el pedido)
                if (q.Cadena == 'B' && q.Arreglos == null) q.Arreglos = RocolaOsMedidaTabla.Busca(q.Ruta, 'A');
                faltan.Add(q);
            }
            AlFinal(faltan);   // (las que no caben en un rato libre, al final: RocolaOs.MedidaLibre.cs)
            AlFiltrar?.Invoke();
            lock (cerrojo) { if (generacion != gen) return; fondo = faltan; fondoI = 0; repasoListo = true; MarcaEnLista(); }
            if (faltan.Count > 0) DespiertaFondo();   // (el otro hilo pudo mirar mientras se filtraba, no ver nada y dormirse 30 s)
            RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, "repaso de fondo (cadena " + cadena + "): " + faltan.Count + " de " + todas.Count + " canciones por medir");
        }

        private static void Cola()
        {
            if (!RocolaOsMedidaTabla.Cargada) RocolaOsMedidaTabla.Carga();
            RocolaOsFichas.Carga();
            while (!parar)
            {
                Pedido p;
                bool algo = false;
                while (!parar && cola.TryDequeue(out p)) { algo = true; colaMidiendo = 1; RocolaOsMedidaRapida.EsperaSiPausa(delegate { return parar; }); Form1.RocolaOsConvertidaPideCola(p.Ruta, delegate { return parar; }); Uno(p, true); QuitaMedida(p); }   // (la 55, MR: mientras la medida rapida trabaja, espera; 29-12-2026: y el repaso espera a la cola)
                if (colaMidiendo != 0) { colaMidiendo = 0; Avisa(); }
                RocolaOsMedidaNueva v;
                while (Vivas.TryDequeue(out v)) { if (VivaVale(v)) RocolaOsMedidaTabla.Pon(v); algo = true; }
                if (!algo) hayCola.WaitOne(2000);
            }
        }
        // (la 55, MR, el punto 5 del encargo: «incluso las canciones que ya sonaron [...] siguen sonando bajas») LA MEDIDA EN VIVO NO PISA A LA ENTERA. Una
        // cancion que empezo sin medida se mide entera en la cola mientras suena (en el A4, unos 7 s) y, si suena entera (30 s y el 97 %), al acabar llegaba
        // ademas su medida en vivo y la PISABA: la de en vivo es la de lo que sono (sin la ficha que la entera acaba de hacer: sin la tapa de sus cuadros
        // rotos), y si al sonar pidio un arreglo de XP (la continua, el canal mudo o invertido; ~9 % de las canciones de la prueba) quedaba con el
        // algoritmo 0 («solo los arreglos»): la siguiente vez sonaba como SIN MEDIR (con la rocola callada, la estimacion) hasta volver a medirla. Ahora la
        // de en vivo solo se guarda si no hay ya una entera que valga (la misma regla con que la cola decide que ya esta medida); Spotify, como siempre.
        internal static long VivasDejadas;
        private static bool VivaVale(RocolaOsMedidaNueva v)
        {
            if (v == null || v.Ruta == null || v.Ruta.StartsWith("spotify:", StringComparison.Ordinal)) return true;
            if (!(RocolaOsMedidaTabla.Cruda(v.Ruta, v.Cadena) is RocolaOsMedidaNueva ya) || ya.Alg != RocolaOsMedidaNueva.Algoritmo || RocolaOsFichas.Valida(v.Ruta) == null) return true;
            Interlocked.Increment(ref VivasDejadas);
            RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, "medida en vivo de " + Path.GetFileName(v.Ruta) + " (" + v.Cadena + ", sono entera): se queda la entera de la cola, hecha con su ficha (" + ya.Resumen() + ")");
            return false;
        }
        private static void Fondo(int cual)
        {
            if (!RocolaOsMedidaTabla.Cargada) RocolaOsMedidaTabla.Carga();
            RocolaOsFichas.Carga(); RocolaOsMesaMedida.Abre();
            if (cual >= Hilos) { try { setpriority(0, PrioridadHilo.Este(), NiceDelRepaso(cual)); } catch { } }   // (el de mas cede del todo a la pantalla)
            while (!parar)
            {
                Interlocked.Increment(ref Vueltas);
                if (cual >= Permitidos) { RocolaOsMesaMedida.Suelta(); hayFondo[cual].WaitOne(30000); continue; }   // (los demas, solo con la rocola libre o, el segundo, con 4 nucleos o mas)
                if (!cola.IsEmpty || colaMidiendo != 0) { lock (cerrojoPausa) { if (!cola.IsEmpty || colaMidiendo != 0) Monitor.Wait(cerrojoPausa, 1000); } continue; }   // (la cola va primero)
                if (RocolaOsLetraIa.Trabajando) { Thread.Sleep(500); continue; }   // (la 64: y la IA de la letra, unos segundos por cancion)
                if (RocolaOsMedidaRapida.Pausada) { RocolaOsMedidaRapida.EsperaSiPausa(delegate { return parar; }); continue; }   // (la 55, MR: y la medida rapida antes)
                Pedido p = null; Trozo t = null;
                // (U2; 29-12-2026) «medir solo con la rocola libre»: el repaso no toma canciones si no esta libre (la cola no: la mide su hilo); filtrar la
                // lista (un stat por cancion) si sigue, para que «cuanto falta» se sepa
                bool espera = SoloCallada && !RocolaOsMedidaLibre.Ahora();
                if (cual >= Hilos && (espera || !SoloCallada)) { hayFondo[cual].WaitOne(HayPendiente() ? 1000 : 30000); continue; }
                if (Trabaja && !SinRepaso)
                {
                    List<Pedido> porFiltrar = null; int gen = 0;
                    lock (cerrojo) { if (sinFiltrar != null) { porFiltrar = sinFiltrar; sinFiltrar = null; gen = generacion; } }
                    if (porFiltrar != null) FiltraFondo(porFiltrar, gen);
                    lock (cerrojo) { if (!espera) { p = Siguiente(); if (p != null) t = Toma(p, cual); } }
                }
                // sin nada por medir se duerme 30 s (una lista nueva o una soltada despiertan a todos); con algo y sin estar libre, se mira cada segundo
                if (p == null) { RocolaOsMesaMedida.Suelta(); hayFondo[cual].WaitOne(!HayPendiente() ? 30000 : espera ? 1000 : cual > 0 ? 5000 : 30000); continue; }
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                mio = t;
                Interlocked.Increment(ref Trabajando);
                bool hecho;
                try { hecho = Uno(p, false); } finally { Interlocked.Decrement(ref Trabajando); mio = null; Baja(t); Avisa(); }
                Deja(t, hecho);
                if (t.Soltada && !hecho) { RocolaOsMesaMedida.Suelta(); DespiertaFondo(); continue; }
                if (!hecho) continue; RocolaOsSueltaCache.De(p.Ruta);
                RocolaOsRepasoRitmo.Mide(Environment.TickCount64);   // (U2) el ritmo del repaso, para decir cuanto falta (RocolaOs.MedidaRepaso.cs)
                // callada o sonando: sin pausa (nice 19 cede solo al sonido y a la pantalla); frenado (se atrasaron): el doble de lo que tardo esta
                if (Environment.TickCount64 < Interlocked.Read(ref FrenoHastaMs)) Thread.Sleep((int)Math.Max(PausaFondoMs, Math.Min(20000.0, 2.0 * RocolaOs.Ms(t0))));
                else Thread.Sleep(Deprisa ? 1 : PausaFondoMs);
            }
        }
        // mide uno (si no esta ya medido ni midiendose); true si se midio
        // las claves del contenido que se miden ahora (en ningun otro trabajador a la vez)
        private static readonly HashSet<string> clavesEnCurso = new HashSet<string>(StringComparer.Ordinal);
        private static bool ClaveToma(string clave) { lock (clavesEnCurso) return clavesEnCurso.Add(clave); }
        private static void ClaveSuelta(string clave) { lock (clavesEnCurso) clavesEnCurso.Remove(clave); }
        // (2-12-2026, F5) las fichas con un aviso menor (mono en estereo, retumbe bajo 20 Hz, enfasis): contadas, y un renglon resumen cada 500 o cada hora
        internal static long FichasMono, FichasRetumbe, FichasEnfasis;
        internal const int FichasSueltas = 20;   // (la 53, A8) las danadas y los falsos de fondo que van uno por uno en cada sesion
        private static int fichasSueltas; private static long reubicadasDichas;
        private static int resumenN, resumenMono, resumenRetumbe, resumenEnfasis, resumenDanadas, resumenFalsos; private static long resumenMs = Environment.TickCount64;
        private static readonly object cerrojoResumen = new object();
        private static void ResumenFichas(RocolaOsFicha f)
        {
            if (f.Mono) Interlocked.Increment(ref FichasMono);
            if (f.Subsonico) Interlocked.Increment(ref FichasRetumbe);
            if (f.Enfasis == 1) Interlocked.Increment(ref FichasEnfasis);
            string texto = null;
            lock (cerrojoResumen)
            {
                resumenN++; if (f.Mono) resumenMono++; if (f.Subsonico) resumenRetumbe++; if (f.Enfasis == 1) resumenEnfasis++;
                if (f.Danada) resumenDanadas++; if (f.Falso) resumenFalsos++;
                long ahora = Environment.TickCount64;
                if (resumenN >= 500 || ahora - resumenMs >= 3600000)
                {
                    texto = resumenN + " fichas con un aviso desde el ultimo resumen (danadas " + resumenDanadas + ", falsos de mas calidad " + resumenFalsos + ", mono en estereo " + resumenMono + ", retumbe bajo 20 Hz " + resumenRetumbe + ", con enfasis " + resumenEnfasis + "); la hoja «La biblioteca» y rocola_ficha.txt las tienen todas";
                    resumenN = resumenMono = resumenRetumbe = resumenEnfasis = resumenDanadas = resumenFalsos = 0; resumenMs = ahora;
                }
            }
            if (texto != null) RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, texto);
        }
        // EL RENGLON de lo pedido (con el se sabe cuanto tarda en el bar). Sin 'ms': la acabo el repaso, se cuenta desde que la pidieron
        private static void ApuntaEntrada(Pedido p, RocolaOsMedidaNueva m, double ms = -1)
        {
            if (ms < 0) ms = RocolaOs.Ms(p.PedidaTs);
            RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, "medida al entrar a la cola en " + ms.ToString("0", CultureInfo.InvariantCulture) + " ms: " + Path.GetFileName(p.Ruta) + ": " + m.Resumen());
        }
        internal static Action AntesDeUrgir, AlFiltrar;   // (las pruebas: la cola vio que la tiene otro; el repaso esta filtrando la lista)
        private static bool Uno(Pedido p, bool deLaCola)
        {
            bool spotify = p.Ruta.StartsWith("spotify:", StringComparison.Ordinal);
            if (RocolaOsMedidaTabla.Cruda(p.Ruta, p.Cadena) is RocolaOsMedidaNueva ya && ya.Alg == RocolaOsMedidaNueva.Algoritmo && (spotify || RocolaOsFichas.Valida(p.Ruta) != null)) return false;
            string k = p.Cadena + "|" + p.Ruta;
            Trozo t = deLaCola ? null : mio;
            bool esperoAlRepaso = false;   // (la cola: la acabo el repaso, marcada urgente)
            bool mia = false;
            while (!parar)
            {
                // (las dos cosas con el mismo candado: entre una y otra, la cola veia la cancion tomada sin poder marcarla urgente y la daba por atendida)
                lock (enCurso) { if (enCurso.Add(k)) { if (t != null) { AlTomar?.Invoke(); lock (cerrojoPausa) delRepaso[k] = t; } mia = true; break; } }
                // la tiene otro: la cola, si es del repaso, la hace seguir enseguida y la espera (la medida queda en la tabla como hoy)
                if (!deLaCola) return false;
                AntesDeUrgir?.Invoke();
                // (si justo la solto, Urge ya no la encuentra: se vuelve a intentar tomarla; salir aqui la daba por atendida sin medirla)
                if (!Urge(delRepaso, k)) { Thread.Sleep(1); }
                else
                {
                    while (!parar) { lock (enCurso) { if (!enCurso.Contains(k)) break; } Thread.Sleep(20); }
                    esperoAlRepaso = true;
                }
                if (RocolaOsMedidaTabla.Cruda(p.Ruta, p.Cadena) is RocolaOsMedidaNueva yaLa && yaLa.Alg == RocolaOsMedidaNueva.Algoritmo && (spotify || RocolaOsFichas.Valida(p.Ruta) != null))
                {
                    if (esperoAlRepaso) ApuntaEntrada(p, yaLa);
                    return false;
                }
            }
            if (!mia) return false;   // (cerrando)
            try
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                // P11: el mismo contenido ya medido con otro nombre (o con otras etiquetas): se pasa sin medir
                // (30-11-2026, revision) 'claveTomada': la que ESTE trabajador tiene tomada, en su propia variable (Reubica reasigna 'clave'), y el
                // finally la suelta pase lo que pase desde la toma (antes un fallo entre la toma y el try interno, o la reasignacion de 'clave',
                // dejaba ese contenido «en medicion» para siempre y el siguiente trabajador con una copia esperaba sin fin)
                string porQue, clave = null, claveTomada = null;
                try
                {
                    if (RocolaOsFichas.Valida(p.Ruta) == null)
                    {
                        bool paso = RocolaOsFichas.Reubica(p.Ruta, out porQue, out clave);
                        // (con varios trabajadores: si otro ya mide ESE contenido -una copia, la misma con otras etiquetas-, se espera a que acabe y se
                        // pasa por su clave, en vez de medirlo dos veces a la vez)
                        if (!paso && clave != null)
                        {
                            string esperada = clave;
                            if (ClaveToma(esperada)) { claveTomada = esperada; if (t != null) lock (cerrojoPausa) porClave[esperada] = t; }
                            else
                            {
                                // tope de 60 s: si el otro no acaba (se colgo o es una cancion enorme) se sigue SIN la clave y se mide aqui (a lo
                                // peor se mide dos veces, que es lo de antes de P11; saltarse el archivo lo dejaria sin medir)
                                long limite = Environment.TickCount64 + 60000;
                                while (!parar && Environment.TickCount64 < limite)
                                {
                                    if (ClaveToma(esperada)) { claveTomada = esperada; if (t != null) lock (cerrojoPausa) porClave[esperada] = t; break; }
                                    if (deLaCola || (t != null && t.Urgente)) { if (Urge(porClave, esperada) && deLaCola) esperoAlRepaso = true; }   // (la tiene el repaso en pausa: que siga)
                                    else if (t != null && DebeEsperar(t)) { if (Sigue(t)) return false; limite = Environment.TickCount64 + 60000; continue; }
                                    Thread.Sleep(50);
                                }
                                if (parar) return false;
                                paso = RocolaOsFichas.Reubica(p.Ruta, out porQue, out clave);
                            }
                        }
                        if (paso)
                        {
                            if (claveTomada != null) { lock (cerrojoPausa) porClave.Remove(claveTomada); ClaveSuelta(claveTomada); claveTomada = null; }
                            // (la 53, A8) uno por uno solo los FichasSueltas primeros de la sesion; despues, un renglon cada 500 (una biblioteca con
                            // muchas copias del mismo archivo llenaba la bitacora con estos)
                            long nr = Interlocked.Increment(ref reubicadasDichas);
                            if (nr <= FichasSueltas) RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, Path.GetFileName(p.Ruta) + ": " + porQue);
                            else if ((nr - FichasSueltas) % 500 == 0) RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, "otras 500 con el mismo contenido que una ya medida (la ficha y las medidas de la otra, sin medir); " + nr + " en la sesion");
                            if (RocolaOsMedidaTabla.Cruda(p.Ruta, p.Cadena) is RocolaOsMedidaNueva ya2 && ya2.Alg == RocolaOsMedidaNueva.Algoritmo) { if (esperoAlRepaso) ApuntaEntrada(p, ya2); return true; }
                        }
                    }
                    RocolaOsFicha ficha;
                    Func<bool> cancela;
                    if (t != null) cancela = () => Sigue(t);
                    else cancela = () => { RocolaOsMedidaRapida.EsperaSiPausa(delegate { return parar; }); return parar; };
                    RocolaOsMedidaNueva m = Form1.RocolaOsMideCancion(p.Ruta, p.Cadena, p.ZumbidoHz, p.Arreglos, cancela, out ficha);   // (la 55, MR: a media medida tambien espera a la rapida; 29-12-2026: el repaso, a la rocola libre y a la cola; lo medido no cambia)
                    UltimaMs = RocolaOs.Ms(t0);
                    if (m == null) { if (t == null || !(t.Soltada || parar)) Interlocked.Increment(ref Fallidas); return false; }
                    if (ficha != null)
                    {
                        RocolaOsFichas.Pon(ficha);
                        // (2-12-2026, F5) UN RENGLON POR CANCION solo para lo que el dueno puede actuar (una danada, un falso 320); el mono, el retumbe
                        // y el enfasis (el 10 al 30 % de una biblioteca vieja) se cuentan y van en un renglon resumen cada 500 o cada hora: con un
                        // renglon por cancion la bitacora (256 KB) se llenaba en el primer repaso y se BORRABA ENTERA, con el arranque y los fallos.
                        // (la 53, A8) las danadas y los falsos tambien se comian la bitacora: en el bar (5-12-2026) 338 de 649 renglones eran
                        // «ficha de …» con «tramos rotos» o «pre-eco» (las MP3 viejas casi todas lo traen) y solo cubria 2 horas. Ahora van uno
                        // por uno solo los de la cola (lo que alguien pidio) y los FichasSueltas primeros de la sesion; los demas, contados en el
                        // renglon resumen. La lista entera sigue en rocola_ficha.txt y en «La biblioteca» de Ctrl+F3 -> Sonido.
                        if ((ficha.Danada || ficha.Falso) && (deLaCola || Interlocked.Increment(ref fichasSueltas) <= FichasSueltas))
                            RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, "ficha de " + Path.GetFileName(p.Ruta) + ": " + ficha.Resumen());
                        else if (ficha.Danada || ficha.Falso || ficha.Mono || ficha.Subsonico || ficha.Enfasis == 1)
                            ResumenFichas(ficha);
                    }
                    RocolaOsMedidaTabla.Pon(m);
                    Interlocked.Increment(ref Hechas);
                    if (deLaCola) ApuntaEntrada(p, m, UltimaMs);
                    return true;
                }
                finally { if (claveTomada != null) { lock (cerrojoPausa) porClave.Remove(claveTomada); ClaveSuelta(claveTomada); } }
            }
            catch (Exception ex) { Interlocked.Increment(ref Fallidas); RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "medir " + Path.GetFileName(p.Ruta), ex); return false; }
            finally { lock (enCurso) { if (t != null) { lock (cerrojoPausa) delRepaso.Remove(k); AlSoltar?.Invoke(); } enCurso.Remove(k); } }
        }
    }

    public partial class Form1
    {
        // ---------------------------------------------------------------- medir una cancion entera (hilo de la medida: nada del estado de XP)
        internal const int RocolaOsMideBloque = 8192;
        internal static RocolaOsMedidaNueva RocolaOsMideCancion(string ruta, char cadena, int zumbidoHz, RocolaOsMedidaNueva arreglos, Func<bool> cancela)
        {
            RocolaOsFicha f; RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, cadena, zumbidoHz, arreglos, cancela, out f);
            RocolaOsFichas.PonEnMemoria(f);   // (las pruebas: la siguiente apertura de este archivo lleva su tapa)
            return m;
        }
        // 'fichaNueva': la ficha que armo esta medida (si no la tenia), para guardarla con la medida; null si ya la tenia
        internal static RocolaOsMedidaNueva RocolaOsMideCancion(string ruta, char cadena, int zumbidoHz, RocolaOsMedidaNueva arreglos, Func<bool> cancela, out RocolaOsFicha fichaNueva)
        {
            fichaNueva = null;
            // (30-11-2026, revision) la huella de la B se toma AL EMPEZAR (sus parametros se toman al armar): si al acabar es otra, se descarta
            string huella0 = cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "-";
            long largo, creada, escrita;
            if (!RocolaOsMedidaTabla.Sello(ruta, out largo, out creada, out escrita)) return null;
            RocolaOsMedidaNueva previa = arreglos;
            RocolaOsFicha ficha = RocolaOsFichas.Valida(ruta);
            RocolaOsMedidaNueva m;
            bool conForma = RocolaOsCopias.QuiereForma(ruta);   // (la 55, B6) de paso, la forma que esperan las copias repetidas (RocolaOs.FormaMedida.cs)
            short[] forma;
            if (ficha != null)
            {   // YA TIENE FICHA: una pasada con todo lo suyo (los arreglos de XP de la ficha si no vienen de la medida A)
                if (previa == null) previa = new RocolaOsMedidaNueva { CanalMudo = ficha.CanalMudo, Invertido = ficha.Invertido, ContinuaL = ficha.ContinuaL, ContinuaR = ficha.ContinuaR };
                if (ficha.ZumbidoHz >= 0) zumbidoHz = ficha.ZumbidoHz;   // (el suyo, el de la medida nueva, antes que el de XP)
                m = RocolaOsUnaPasada(ruta, cadena, zumbidoHz, previa, false, cancela, ficha, null, conForma, out forma);
                if (m == null) return null;
                m.CanalMudo = previa.CanalMudo; m.Invertido = previa.Invertido; m.ContinuaL = previa.ContinuaL; m.ContinuaR = previa.ContinuaR;
            }
            else
            {
                // LA PRIMERA: lo crudo, la revision de los cuadros y el analisis; con el des-enfasis de su cabecera ya puesto
                RocolaOsMedidaCruda cr = new RocolaOsMedidaCruda { PuedeSaltar = true };
                bool convertida = NoEsMp3Rapido(ruta), mp3 = !convertida && ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);   // (la 59: de un M4A con nombre .mp3 se mide su copia; sus bytes no son cuadros de MP3)
                if (mp3) cr.Info = RocolaOsInfoMp3.TomaRecordada(ruta, largo, creada, escrita) ?? RocolaOsInfoMp3.Lee(ruta);
                RocolaOsFicha provisional = new RocolaOsFicha { Enfasis = cr.Info != null && cr.Info.EsMp3 ? cr.Info.Enfasis : 0 };
                if (previa == null && mp3) RocolaOsOjeada(ruta, provisional, cadena);   // (la ojeada: el mono y el retumbe ya puestos si se ven)
                m = RocolaOsUnaPasada(ruta, cadena, zumbidoHz, previa, true, cancela, provisional, cr, conForma, out forma);
                if (m == null) return null;
                ficha = RocolaOsArmaFicha(ruta, largo, creada, escrita, cr, previa ?? m);
                if (convertida) ficha.Tramos = null;   // (la 59) los «tramos rotos» son de cuadros de MP3: en una convertida serian falsos (un M4A sano salia danado, y danado se busca en Spotify)
                ficha.Silencios = m.Silencios; ficha.ConSilencios = m.ConSilencios; ficha.ZumbidoHz = m.ZumbidoMedido;
                bool pideXp = previa == null && (m.CanalMudo >= 0 || m.Invertido || m.ContinuaL != 0f || m.ContinuaR != 0f);
                // el zumbido: el que encontro esta medida en lo crudo manda (el de XP solo fue el de la primera pasada)
                bool otroZumbido = m.ZumbidoMedido >= 0 && m.ZumbidoMedido != zumbidoHz;
                if (m.ZumbidoMedido >= 0) zumbidoHz = m.ZumbidoMedido;
                // ¿otra pasada? con los arreglos de XP (si pide y no se le pusieron), lo de la ficha que cambia lo que sale y el zumbido
                if (cr.Saltada || pideXp || otroZumbido || RocolaOsFichaCambia(ficha, cadena, provisional.Arreglos()))
                {
                    RocolaOsMedidaNueva con = previa ?? m;
                    short[] forma2;   // (la de esta pasada: ya con la tapa de su ficha, como la leerian las copias despues)
                    RocolaOsMedidaNueva otra = RocolaOsUnaPasada(ruta, cadena, zumbidoHz, con, false, cancela, ficha, null, conForma, out forma2);
                    if (otra == null) return null;
                    otra.CanalMudo = con.CanalMudo; otra.Invertido = con.Invertido; otra.ContinuaL = con.ContinuaL; otra.ContinuaR = con.ContinuaR;
                    m = otra; forma = forma2;
                }
                if (!m.Muda) ficha.Plr = (float)(m.TpDb - m.Lufs);
                fichaNueva = ficha;
            }
            long l2, c2, e2;
            if (!RocolaOsMedidaTabla.Sello(ruta, out l2, out c2, out e2) || l2 != largo || c2 != creada || e2 != escrita) return null;   // cambio mientras se media
            m.Ruta = ruta; m.Cadena = cadena; m.Largo = largo; m.Creada = creada; m.Escrita = escrita; m.Alg = RocolaOsMedidaNueva.Algoritmo;
            if (cadena == 'B' && RocolaOsCadenaB.HuellaAhora != huella0) return null;   // el dueno cambio un ajuste del billar a media medida: lo medido es de otra curva
            m.HuellaB = huella0; m.ZumbidoHz = zumbidoHz;
            m.Silencios = ficha.Silencios; m.ConSilencios = ficha.ConSilencios; m.ZumbidoMedido = ficha.ZumbidoHz;   // (de lo crudo: los de la ficha)
            m.Unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (forma != null) RocolaOsCopias.DejaForma(ruta, largo, creada, escrita, forma);   // (la 55, B6: antes de RocolaOsMedidaTabla.Pon, que avisa a las copias)
            return m;
        }

        // UNA PASADA: la cancion por la cadena (sin la ganancia ni el EQ del dueno) y el medidor. 'arreglos': los que se le ponen (null: ninguno);
        // con 'crudo', ademas lo crudo para decidir los arreglos (quedan en lo devuelto).
        internal static RocolaOsMedidaNueva RocolaOsUnaPasada(string ruta, char cadena, int zumbidoHz, RocolaOsMedidaNueva arreglos, bool crudo, Func<bool> cancela)
        {
            return RocolaOsUnaPasada(ruta, cadena, zumbidoHz, arreglos, crudo, cancela, null, null);
        }
        // 'ficha': lo suyo puesto (la tapa en lo que sale del descompresor; el des-enfasis, el mono y el paso alto en la cadena); 'cruda': la
        // primera pasada (la revision de los cuadros y el analisis de lo que sale)
        internal static RocolaOsMedidaNueva RocolaOsUnaPasada(string ruta, char cadena, int zumbidoHz, RocolaOsMedidaNueva arreglos, bool crudo, Func<bool> cancela, RocolaOsFicha ficha, RocolaOsMedidaCruda cruda)
        {
            short[] forma;
            return RocolaOsUnaPasada(ruta, cadena, zumbidoHz, arreglos, crudo, cancela, ficha, cruda, false, out forma);
        }
        // (la 55, B6) 'conForma': ademas, de paso, la forma de las copias repetidas (lo que sale de la apertura, antes de convertirlo a 44,1 kHz:
        // lo mismo que leeria RocolaOsFormaDe); 'forma' null si no se pidio o no valio (RocolaOsFormaCuenta)
        internal static RocolaOsMedidaNueva RocolaOsUnaPasada(string ruta, char cadena, int zumbidoHz, RocolaOsMedidaNueva arreglos, bool crudo, Func<bool> cancela, RocolaOsFicha ficha, RocolaOsMedidaCruda cruda, bool conForma, out short[] forma)
        {
            forma = null;
            IAudioSource s = RocolaOsAbreParaMedir(ruta, cruda, ficha);
            if (s == null) return null;
            bool entera = false, mesa = RocolaOsMesaMedida.Empieza();   // (la 65) los arreglos de la cancion de antes (solo los hilos del repaso: RocolaOs.MedidaMesa65.cs)
            try
            {
                if (s.WaveFormat.Channels != 2) return null;
                RocolaOsFormaCuenta fc = null;
                if (conForma) { fc = new RocolaOsFormaCuenta(s.WaveFormat.SampleRate, s.WaveFormat.Channels); s = new RocolaOsFormaFuente(s, fc); }
                RocolaOsReceta r = new RocolaOsReceta { Cadena = cadena, Ruta = ruta, Tasa = s.WaveFormat.SampleRate, Midiendo = true, ZumbidoHz = zumbidoHz };
                if (ficha != null) r.Mp3 = ficha.Arreglos();
                if (arreglos != null) { r.CanalMudo = arreglos.CanalMudo; r.Invertido = arreglos.Invertido; r.ContinuaL = arreglos.ContinuaL; r.ContinuaR = arreglos.ContinuaR; }
                ISampleProvider a441 = RocolaOsA441Pon(s, r, false);   // (P6, 28-11-2026: se mide a 44,1 kHz, como suena)
                RocolaOsPiezaEntrada ent = new RocolaOsPiezaEntrada(a441, null, crudo);
                // (55, TEA) la tecnica 25: el tono de la cancion, de paso, si aun no esta en su tabla
                long tl = 0, tc = 0, te = 0; RocolaOsTonoAcum tono = null;
                if (RocolaOsTecnicas.TonoNuevo && RocolaOsMedidaTabla.Sello(ruta, out tl, out tc, out te) && !RocolaOsTonoTabla.Tiene(ruta)) { tono = new RocolaOsTonoAcum(r.Tasa); ent.Tono = tono; }
                ISampleProvider x = RocolaOsNucleo(r, ent, zumbidoHz);
                RocolaOsMedidor med = new RocolaOsMedidor(r.Tasa);
                float[] b = RocolaOsMesaMedida.F(RocolaOsMideBloque);
                int n, vueltas = 0;
                bool puedeSaltar = cruda != null && cruda.PuedeSaltar, solo = false;
                while ((n = x.Read(b, 0, b.Length)) > 0)
                {
                    if (!solo) med.Procesa(b, 0, n);
                    if (puedeSaltar && !solo && cruda.SegundaSegura()) { x = ent; solo = cruda.Saltada = true; }   // (la 64: RocolaOsMedidaCruda)
                    if ((++vueltas & 3) == 0 && cancela != null && cancela()) return null;
                }
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
                med.Cierra(m);
                m.Tasa = r.Tasa;
                if (crudo && ent.Crudo != null) { ent.Crudo.Arreglos(m); ent.Crudo.Silencios(m); }
                if (tono != null) RocolaOsTonoTabla.Guarda(ruta, tl, tc, te, tono);   // (55, TEA)
                if (fc != null) forma = fc.Forma();
                entera = true;
                return m;
            }
            finally
            {
                if (!entera && cruda != null && cruda.Ana != null) cruda.Ana.Suelta();   // (cancelada o fallo: ya no habra ficha)
                try { s.Dispose(); } catch { }
                if (mesa) RocolaOsMesaMedida.Acaba();
            }
        }
        // LA CADENA SIN LA GANANCIA NI EL EQ DEL DUENO: lo que se mide (la misma de RocolaOsArmaNueva hasta antes del EQ del dueno, sin lo opcional)
        internal static ISampleProvider RocolaOsNucleo(RocolaOsReceta r, ISampleProvider x, int zumbidoHz)
        {
            if (zumbidoHz > 0) x = RocolaOsZumbidoPon(x, zumbidoHz);   // (55, TEA) las muescas de siempre o las de la tecnica 23
            x = r.Anota(new RocolaOsArreglosFijos(x, r));
            x = RocolaOsArreglosNuevos(r, x);   // (los de la ficha: des-enfasis, mono, paso alto de 20 Hz)
            if (r.Cadena == 'A') return r.Anota(new RocolaOsGravesCentro(x, RocolaOsCadenasNuevas.GravesCentroHz));
            Func<RocolaOsReceta, ISampleProvider, ISampleProvider> armaB = RocolaOsCadenaB.Arma;
            ISampleProvider b = null;
            if (armaB != null) { try { b = armaB(r, x); } catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "las piezas de la B al medir (de paso)", ex); } }
            return b ?? r.Anota(new RocolaOsPiezaDePaso(x));
        }
        // abrir para medir: un MP3 en coma flotante y sin huecos (sin la memoria del calentador); otro formato, el lector de XP; en dos canales
        private static IAudioSource RocolaOsAbreParaMedir(string ruta) { return RocolaOsAbreParaMedir(ruta, null, RocolaOsFichas.Valida(ruta)); }
        private static IAudioSource RocolaOsAbreParaMedir(string ruta, RocolaOsMedidaCruda cruda, RocolaOsFicha ficha)
        {
            IAudioSource s = null;
            try
            {
                if (ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                {
                    if (NoEsMp3Rapido(ruta)) return RocolaOsConvertidaParaMedir(ruta, cruda);   // (la 59) otro formato: su copia en WAV, si ya esta (RocolaOs.Convierte.cs)
                    s = ComoEstereo(new RocolaOsFuenteFlotante(ruta, false, false, cruda, ficha));
                    string como;
                    s = RocolaOsSinHuecos(ruta, s, out como);
                }
                else
                {
                    s = new FileAudioSource(ruta);
                    if (cruda != null) s = new RocolaOsMiraFuente(s, cruda);
                    s = ComoEstereo(s);
                }
                return s;
            }
            catch (Exception ex) { RocolaOsDanadasMedida.Apunta(ruta, ex); if (s != null) { try { s.Dispose(); } catch { } } return null; }   // (ARR55 E4: si es el archivo, «Revisar la biblioteca» lo pone en «Archivos danados»)
        }
        private static bool NoEsMp3Rapido(string ruta) { try { NoEsMp3.Rechaza(ruta); return false; } catch { return true; } }
        // lo que no es MP3 tambien pasa por el analisis (su ficha: el corte, el mono, el retumbe; sin cuadros que revisar)
        private sealed class RocolaOsMiraFuente : IAudioSource
        {
            private readonly IAudioSource s; private readonly RocolaOsAnalisisMp3 a;
            internal RocolaOsMiraFuente(IAudioSource origen, RocolaOsMedidaCruda cr) { s = origen; a = cr.Ana = new RocolaOsAnalisisMp3(origen.WaveFormat.SampleRate, origen.WaveFormat.Channels); }
            public WaveFormat WaveFormat { get { return s.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count) { int n = s.Read(buffer, offset, count); if (n > 0) a.Procesa(buffer, offset, n); return n; }
            public float Volume { set { s.Volume = value; } }
            public TimeSpan CurrentTime { get { return s.CurrentTime; } }
            public TimeSpan TotalTime { get { return s.TotalTime; } }
            public void Salta(TimeSpan donde) { s.Salta(donde); }
            public void Dispose() { s.Dispose(); }
        }

        // ---------------------------------------------------------------- en vivo (una que suena sin medida)
        private void RocolaOsMedidaVivoPrepara(RocolaOsArmada arm, string ruta, IAudioSource fuente, bool sombra)
        {
            RocolaOsReceta r = arm.Receta;
            char cadena = r.Cadena;
            bool spotify = ruta.StartsWith("spotify:", StringComparison.Ordinal);
            long largo = 0, creada = 0, escrita = 0;
            if (!spotify && !RocolaOsMedidaTabla.Sello(ruta, out largo, out creada, out escrita)) return;
            bool conArreglos = r.CanalMudo >= 0 || r.Invertido || r.ContinuaL != 0f || r.ContinuaR != 0f;
            int zumb = r.ZumbidoHz;
            string huella0 = cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "-";   // (30-11-2026, revision) la de AL EMPEZAR, con la que se armo la B
            bool noche0 = cadena == 'B' && RocolaOsNocheQuitaGrave();   // (la 59)
            // (la 59, fallas 6) EL MEDIDOR OYE DETRAS DE LA CURVA: si a media cancion se comparo (con o sin la correccion del celular) o se movio un mando
            // del billar (aunque se regresara), lo oido no es de una sola curva
            int ajustes0 = RocolaOsVivo.Version, pedidas0 = Volatile.Read(ref RocolaOsBocinasEscucha.Pedidas);
            bool comparando0 = RocolaOsBocinasEscucha.Objetivo != null || RocolaOsBocinasEscucha.Activa;
            RocolaOsPiezaEntrada ent = arm.Entrada;
            if (ent != null && ent.Crudo == null) ent.Crudo = new RocolaOsCrudo(r.Tasa);
            // (la 59, sonido-3) en la A el DSEE de los agudos y el tono parejo van ANTES de este medidor: su medida ya los traeria dentro y la ganancia
            // (RocolaOsDespues) los suma otra vez, asi que la siguiente vez sonaba mas baja. Con ellos no se guarda: lo tuyo lo mide la cola o el repaso
            // (sin esas piezas) y la version de Spotify sigue con la mediana de la 58. En la B el tono va despues del medidor: se guarda, como siempre.
            bool conLoDeDespues = cadena == 'A' && (r.TonoDb != null || arm.Sbr != null);
            RocolaOsTonoAcum tonoVivo = null;   // (55, TEA) la tecnica 25: el tono de la que suena entera, si aun no esta en su tabla
            if (ent != null && !spotify && RocolaOsTecnicas.TonoNuevo && !RocolaOsTonoTabla.Tiene(ruta)) { tonoVivo = new RocolaOsTonoAcum(r.Tasa); ent.Tono = tonoVivo; }
            arm.Vivo.AlAcabar = delegate (RocolaOsMedidorVivo v)
            {
                // (hilo del sonido: se cierra aqui, que es poco, y se encola para escribir)
                double dura = 0; try { dura = fuente.TotalTime.TotalSeconds; } catch { }
                double sonado = v.Medidor.Cuadros / (double)Math.Max(1, v.Medidor.Tasa);
                if (sonado < 30.0 || (dura > 0 && sonado < 0.97 * dura)) return;
                // (la 59) el tono se oye a la entrada (antes de la noche): vale a cualquier hora
                if (tonoVivo != null) { RocolaOsTonoAcum tv = tonoVivo; RocolaOs.Hilo("tono-guarda", delegate { RocolaOsTonoTabla.Guarda(ruta, largo, creada, escrita, tv); }); }   // (55, TEA)
                if (conLoDeDespues) return;   // (la 59, sonido-3)
                // (la 59) EL MEDIDOR VA DETRAS DEL TRAMO QUE DE NOCHE QUITA EL GRAVE. Si la noche actuo al empezar o al acabar, lo tuyo no se guarda (lo mide
                // la cola o el repaso, sin noche); Spotify solo se mide sonando, asi que se guarda marcada y la siguiente vez de dia se rehace
                bool deNoche = cadena == 'B' && (noche0 || RocolaOsNocheQuitaGrave());
                if (deNoche && !spotify) return;
                if (cadena == 'B' && RocolaOsCadenaB.HuellaAhora != huella0) return;   // cambio un ajuste del billar mientras sonaba: no se guarda
                if (cadena == 'B' && RocolaOsMedidaVivoMovida(ajustes0, pedidas0, comparando0)) return;
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
                v.Medidor.Cierra(m);
                RocolaOsMedidaNueva crudo = new RocolaOsMedidaNueva();
                if (ent != null && ent.Crudo != null) ent.Crudo.Arreglos(crudo);
                m.Ruta = ruta; m.Cadena = cadena; m.Largo = largo; m.Creada = creada; m.Escrita = escrita; m.ZumbidoHz = zumb;
                m.HuellaB = deNoche ? huella0 + RocolaOsMedidaTabla.MarcaNoche : huella0; m.Unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                bool pide = crudo.CanalMudo >= 0 || crudo.Invertido || crudo.ContinuaL != 0f || crudo.ContinuaR != 0f;
                if (conArreglos)
                {   // ya sono con sus arreglos (los de una medida en vivo de antes): esta medida vale
                    m.CanalMudo = r.CanalMudo; m.Invertido = r.Invertido; m.ContinuaL = r.ContinuaL; m.ContinuaR = r.ContinuaR;
                    m.Alg = RocolaOsMedidaNueva.Algoritmo;
                }
                else if (pide)
                {   // pide un arreglo: se guardan los arreglos (algoritmo 0) y la siguiente vez se mide con ellos puestos
                    m.CanalMudo = crudo.CanalMudo; m.Invertido = crudo.Invertido; m.ContinuaL = crudo.ContinuaL; m.ContinuaR = crudo.ContinuaR;
                    m.Alg = 0;
                }
                else m.Alg = RocolaOsMedidaNueva.Algoritmo;
                Interlocked.Increment(ref RocolaOsMedidaTrabajo.EnVivo);
                RocolaOsMedidaTrabajo.Vivas.Enqueue(m);
                RocolaOsMedidaTrabajo.Despierta();
            };
        }

        internal static bool RocolaOsMedidaVivoMovida(int ajustes0, int pedidas0, bool comparando0)
        {
            return comparando0 || RocolaOsBocinasEscucha.Objetivo != null || RocolaOsBocinasEscucha.Activa || pedidas0 != Volatile.Read(ref RocolaOsBocinasEscucha.Pedidas) || ajustes0 != RocolaOsVivo.Version;
        }

        // (la 59) la que se armo con una medida de noche y ahora es de dia: se vuelve a medir mientras suena
        private static bool RocolaOsMedidaDeNocheSeRehace(RocolaOsReceta r)
        {
            return r.Medida != null && r.Medida.HuellaB != null && r.Medida.HuellaB.EndsWith(RocolaOsMedidaTabla.MarcaNoche, StringComparison.Ordinal) && !RocolaOsNocheQuitaGrave();
        }

        // (la 59) ¿la noche le esta quitando grave a lo que suena? (la mezcla del corte o los dB del estante de 120 Hz)
        private static bool RocolaOsNocheQuitaGrave() { float m, g; RocolaOsNocheGraves(out m, out g); return m > 0f || g > 0f; }

        // ---------------------------------------------------------------- el latido: la cola y la foto para el repaso
        private int rocolaOsMedidaCuenta = -1;
        private long rocolaOsMedidaLatidoMs, rocolaOsMedidaXruns;
        private long rocolaOsMedidaFotoMs;
        private bool rocolaOsMedidaArmando, rocolaOsMedidaTrabajaba;
        private char rocolaOsMedidaCadena = ' ';
        private List<RocolaOsMedidaTrabajo.Pedido> rocolaOsMedidaUltima;
        private int rocolaOsMedidaEnFondo;   // (la 53, Q2) 1 mientras el hilo de fondo arma la lista
        private readonly HashSet<string> rocolaOsMedidaPedidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // (la 59, sonido-1) SI CAMBIA LA HUELLA DE LA B (la tecnica 3 o la 11, el paso alto, la correccion del celular...) lo medido con la B deja de valer.
        // Antes nadie se enteraba: lo ya visto en la cola no se volvia a pedir en toda la sesion y el repaso no se volvia a mirar hasta un dia despues, y
        // esas canciones sonaban con la estimacion (mas bajas). Ahora, cuando la huella lleva 3 s quieta (el dueno ya solto el mando), se olvida lo
        // pedido -la cola se vuelve a mirar en ese mismo latido- y la lista del repaso se vuelve a filtrar. Sin cambios de huella, todo como antes.
        private const int RocolaOsMedidaHuellaQuietaMs = 3000;
        private string rocolaOsMedidaHuella;   // la ultima vista
        private long rocolaOsMedidaHuellaMs;
        private bool rocolaOsMedidaHuellaMovida, rocolaOsMedidaHuellaRepasa;
        private void RocolaOsMedidaMiraHuella(char cadena, long ahora)
        {
            string h = cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "-";   // (ya guardada 1 s)
            if (h != rocolaOsMedidaHuella) { rocolaOsMedidaHuellaMovida = rocolaOsMedidaHuella != null; rocolaOsMedidaHuella = h; rocolaOsMedidaHuellaMs = ahora; return; }
            if (!rocolaOsMedidaHuellaMovida || ahora - rocolaOsMedidaHuellaMs < RocolaOsMedidaHuellaQuietaMs) return;
            rocolaOsMedidaHuellaMovida = false; rocolaOsMedidaHuellaRepasa = true;
            rocolaOsMedidaPedidas.Clear();
        }
        private void RocolaOsLatidoMedida()
        {
            bool trabaja = RocolaOsMedidaTrabajo.Trabaja;
            if (!trabaja) { rocolaOsMedidaTrabajaba = false; rocolaOsMedidaLatidoMs = 0; return; }
            if (!RocolaOsMedidaTabla.Cargada) { rocolaOsMedidaLatidoMs = 0; return; }
            // CALLADA (para el repaso de fondo): con «solo libre», la misma LIBRE que mira el hilo que mide (RocolaOs.MedidaLibre.cs); sin el, como en la 67:
            // nada sonando ni en la cola, sin video ni ventanas, y nadie tocando nada desde hace un minuto
            bool solo = RocolaOsMedidaTrabajo.LeeSolo();
            bool callada = solo ? RocolaOsMedidaLibre.Ahora() : nowPlaying == null && queue.Count == 0 && !videoOn && !maintMode && unchecked(Environment.TickCount - lastInputTick) > 60000;
            // ¿SE ATRASAN? el sonido (un xrun de la salida nueva) o la pantalla (este latido de cada segundo llega 600 ms tarde): 30 s frenado
            long ahoraL = Environment.TickCount64, xr = Interlocked.Read(ref SalidaNueva.Xruns);
            bool atraso = (rocolaOsMedidaLatidoMs > 0 && ahoraL - rocolaOsMedidaLatidoMs > 1600) || xr > rocolaOsMedidaXruns;
            rocolaOsMedidaLatidoMs = ahoraL; rocolaOsMedidaXruns = xr;
            RocolaOsRepasoLatido(ahoraL, callada);   // (U2) lo que el repaso necesita: callada, el mando y el ritmo
            if (atraso && RocolaOsMedidaTrabajo.Trabajando > 0) { Interlocked.Exchange(ref RocolaOsMedidaTrabajo.FrenoHastaMs, ahoraL + 30000); Interlocked.Increment(ref RocolaOsMedidaTrabajo.Frenos); }
            bool frenado = ahoraL < Interlocked.Read(ref RocolaOsMedidaTrabajo.FrenoHastaMs);
            int permitidos = frenado ? 1 : callada ? (solo ? RocolaOsMedidaTrabajo.LibrePuestos(RocolaOs.AjusteEntero(RocolaOsMedidaTrabajo.ClaveHilosLibre)) : RocolaOsMedidaTrabajo.Hilos) : RocolaOsMedidaTrabajo.ConMusica;   // (30-11-2026, A10: con musica, ConMusica)
            if (callada != RocolaOsMedidaTrabajo.Deprisa || permitidos != RocolaOsMedidaTrabajo.Permitidos)
            {
                RocolaOsMedidaTrabajo.Deprisa = callada && !frenado; RocolaOsMedidaTrabajo.Permitidos = permitidos;
                if (permitidos > 1) for (int k = 1; k < permitidos; k++) RocolaOsMedidaTrabajo.DespiertaFondo();
            }
            char cadena = localAuto ? 'B' : 'A';
            RocolaOsMedidaMiraHuella(cadena, ahoraL);   // (la 59, sonido-1)
            // LA COLA (y lo que suena): las tuyas sin medida valida, ya
            PlayItem np = nowPlaying;
            RocolaOsSueltaCache.Guarda(np != null && np.Song != null ? np.Song.Path : null, queue.Count > 0 && queue[0].Song != null ? queue[0].Song.Path : null);   // (la 67) las que el repaso no suelta de la cache
            if (np != null) RocolaOsMedidaMira(np, cadena);
            for (int i = 0; i < queue.Count && i < 16; i++) RocolaOsMedidaMira(queue[i], cadena);
            if (cadena == 'B' && RocolaOsPicoReal.Puesto) RocolaOsPicoRealMira(ahoraL);   // (la 59) el pico de verdad de las de la cola
            // EL REPASO: la foto de la biblioteca (al empezar a trabajar, al acabar de armarse o cambiar, o si cambia la cadena). (2-12-2026, F3) La de
            // cada hora ya no se rehace aqui, en el hilo de la pantalla (recorrer y ordenar 30 000 canciones, de 30 a 50 ms con la biblioteca
            // llena): se le da otra vez al repaso la ultima lista y la pasada (mirar cada archivo) la hace el hilo de fondo; la lista solo se rehace
            // si la biblioteca o la cadena cambiaron, y en su turno (RocolaOs.TomaTurnoDeLista). Lo unico que ya no se pone al dia cada hora es el
            // orden por «lo mas pedido» de esa lista (se pone al dia al cambiar la biblioteca y al reabrir; las que se piden van por la cola).
            if (libBuilding) { rocolaOsMedidaArmando = true; return; }
            if (Volatile.Read(ref rocolaOsMedidaEnFondo) != 0) return;   // (la 53, Q2) la lista se esta armando de fondo
            long ahora = Environment.TickCount64;
            bool cambio = !rocolaOsMedidaTrabajaba || rocolaOsMedidaArmando || searchIndex.Count != rocolaOsMedidaCuenta || rocolaOsMedidaUltima == null || cadena != rocolaOsMedidaCadena;
            if (!cambio)
            {
                if (rocolaOsMedidaHuellaRepasa || ahora - rocolaOsMedidaFotoMs >= RocolaOsListasFondo.PasadaCadaMs) { rocolaOsMedidaHuellaRepasa = false; rocolaOsMedidaFotoMs = ahora; RocolaOsMedidaTrabajo.Repasa(rocolaOsMedidaUltima); }
                return;
            }
            if (!RocolaOs.TomaTurnoDeLista()) return;
            rocolaOsMedidaTrabajaba = true; rocolaOsMedidaArmando = false; rocolaOsMedidaCuenta = searchIndex.Count; rocolaOsMedidaFotoMs = ahora; rocolaOsMedidaCadena = cadena; rocolaOsMedidaHuellaRepasa = false;
            // (la 53, Q2) ANTES aqui, en el hilo de la pantalla, se recorria, ordenaba y armaba la lista de TODA la biblioteca (118 000 canciones: de 360 a
            // 600 ms en el A4, ~14 MB, tras cada armado de la biblioteca). Ahora la pantalla solo toma la foto barata (el arreglo del indice y lo ya pedido,
            // miles) y un hilo de fondo arma LA MISMA lista en el MISMO orden (RocolaOsMedidaArma).
            SearchItem[] foto = searchIndex.ToArray();
            Dictionary<string, int> cuentas = new Dictionary<string, int>(songCounts, songCounts.Comparer);
            Dictionary<string, long> secuencias = new Dictionary<string, long>(songSeq, songSeq.Comparer);
            Volatile.Write(ref rocolaOsMedidaEnFondo, 1);
            RocolaOsListasFondo.Encarga("medida", delegate
            {
                try
                {
                    List<RocolaOsMedidaTrabajo.Pedido> l = RocolaOsMedidaArma(foto, cuentas, secuencias, cadena, ZumbidoDe);
                    Volatile.Write(ref rocolaOsMedidaUltima, l);
                    RocolaOsMedidaTrabajo.Repasa(l);   // (el renglon «repaso de fondo: N de M por medir» lo apunta el fondo al acabar de filtrar)
                }
                finally { Volatile.Write(ref rocolaOsMedidaEnFondo, 0); }
            });
        }
        // la lista del repaso: todas las canciones (sin repetir ruta, sin mirar mayusculas), las mas pedidas y recientes primero, (la 67) luego las demas
        // canciones de los artistas pedidos (el mas pedido primero) y al final el resto, en el orden de la biblioteca
        private static List<RocolaOsMedidaTrabajo.Pedido> RocolaOsMedidaArma(SearchItem[] foto, Dictionary<string, int> songCounts, Dictionary<string, long> songSeq, char cadena, Func<string, int> zumbidoDe)
        {
            List<KeyValuePair<string, long>> rutas = new List<KeyValuePair<string, long>>();
            List<KeyValuePair<string, string>> sinPedir = new List<KeyValuePair<string, string>>();   // (la 67) ruta y artista, en el orden de la biblioteca
            Dictionary<string, long> artistas = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);   // los pedidos: cuanto
            HashSet<string> vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < foto.Length; i++)
            {
                SearchItem si = foto[i];
                if (si == null || si.Kind != 2 || si.TrackRef == null || si.TrackRef.Path == null) continue;
                string p = si.TrackRef.Path;
                if (!vistas.Add(p)) continue;
                int veces; songCounts.TryGetValue(p, out veces);
                long seq; songSeq.TryGetValue(p, out seq);
                string artista = RocolaOsArtistaDelRepaso(si.TrackRef.Artist);
                if (veces <= 0 && seq <= 0) { sinPedir.Add(new KeyValuePair<string, string>(p, artista)); continue; }
                rutas.Add(new KeyValuePair<string, long>(p, (long)veces * 1000000000000L + seq));
                if (artista != null) { long ya; artistas.TryGetValue(artista, out ya); artistas[artista] = ya + Math.Max(1, veces); }
            }
            rutas.Sort((a, b) => b.Value.CompareTo(a.Value));
            // (la 67) de los artistas pedidos: cada artista junto, el mas pedido primero; los demas, detras. Ninguna se pierde ni se repite
            List<KeyValuePair<long, int>> deArtista = new List<KeyValuePair<long, int>>();
            for (int i = 0; i < sinPedir.Count; i++) { long n; if (sinPedir[i].Value != null && artistas.TryGetValue(sinPedir[i].Value, out n)) deArtista.Add(new KeyValuePair<long, int>(n, i)); }
            deArtista.Sort((a, b) => a.Key != b.Key ? b.Key.CompareTo(a.Key) : a.Value.CompareTo(b.Value));
            foreach (KeyValuePair<long, int> d in deArtista) rutas.Add(new KeyValuePair<string, long>(sinPedir[d.Value].Key, 0));
            for (int i = 0; i < sinPedir.Count; i++) if (sinPedir[i].Value == null || !artistas.ContainsKey(sinPedir[i].Value)) rutas.Add(new KeyValuePair<string, long>(sinPedir[i].Key, 0));
            List<RocolaOsMedidaTrabajo.Pedido> l = new List<RocolaOsMedidaTrabajo.Pedido>(rutas.Count);
            // (30-11-2026, revision) TODAS, sin filtrar: lo ya medido se descarta en el hilo del fondo CON el sello del archivo (aqui, en el hilo de
            // la pantalla, no se mira ningun archivo: un stat por cancion con miles). El zumbido sin mirar el archivo (ZumbidoDe); si la ficha vale,
            // la medida usa el suyo.
            foreach (KeyValuePair<string, long> kv in rutas)
                l.Add(new RocolaOsMedidaTrabajo.Pedido { Ruta = kv.Key, Cadena = cadena, ZumbidoHz = zumbidoDe(kv.Key), Arreglos = cadena == 'B' ? RocolaOsMedidaTabla.Busca(kv.Key, 'A') : null });
            return l;
        }
        // (la 67) el artista para el orden del repaso; null: sin artista, o un disco de varios (no es «un artista pedido»)
        internal static string RocolaOsArtistaDelRepaso(string a)
        {
            if (a == null) return null;
            a = a.Trim();
            return a.Length == 0 || a.StartsWith("Varios", StringComparison.OrdinalIgnoreCase) || a.StartsWith("Various", StringComparison.OrdinalIgnoreCase) || a.Equals("VA", StringComparison.OrdinalIgnoreCase) ? null : a;
        }
        // (P10, 28-11-2026) la medida de esa ruta YA, por la cola (la pide quien espera la medida al abrir: RocolaOs.CadenaNuevaEspera.cs)
        private void RocolaOsMedidaPideRuta(string p, char cadena)
        {
            if (p == null || p.StartsWith("spotify:", StringComparison.Ordinal)) return;
            if (RocolaOsMedidaTabla.Cruda(p, cadena) is RocolaOsMedidaNueva ya && ya.Alg == RocolaOsMedidaNueva.Algoritmo) return;
            rocolaOsMedidaPedidas.Add(cadena + "|" + p);
            RocolaOsMedidaTrabajo.PideYa(new RocolaOsMedidaTrabajo.Pedido { Ruta = p, Cadena = cadena, ZumbidoHz = ZumbidoDe(p), Arreglos = cadena == 'B' ? RocolaOsMedidaTabla.Busca(p, 'A') : null });
        }
        private void RocolaOsMedidaMira(PlayItem it, char cadena)
        {
            if (it == null || it.IsVideo || it.Song == null || it.Song.Path == null) return;
            string p = it.Song.Path;
            if (p.StartsWith("spotify:", StringComparison.Ordinal)) return;   // (Spotify: en vivo)
            string k = cadena + "|" + p;
            if (rocolaOsMedidaPedidas.Contains(k)) return;
            if (RocolaOsMedidaTabla.Cruda(p, cadena) is RocolaOsMedidaNueva ya && ya.Alg == RocolaOsMedidaNueva.Algoritmo && RocolaOsFichas.Valida(p) != null) { rocolaOsMedidaPedidas.Add(k); return; }   // (30-11-2026, revision) con el sello del archivo
            rocolaOsMedidaPedidas.Add(k);
            RocolaOsMedidaTrabajo.PideYa(new RocolaOsMedidaTrabajo.Pedido { Ruta = p, Cadena = cadena, ZumbidoHz = RocolaOsZumbidoDe(p), Arreglos = cadena == 'B' ? RocolaOsMedidaTabla.Busca(p, 'A') : null });
        }
    }
}
