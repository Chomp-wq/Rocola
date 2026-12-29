// P3 «SI TIENES DOS COPIAS DE UNA CANCION, QUE SUENE LA MEJOR» (decision del dueno del 28-11-2026 sobre «El MP3 al maximo»: «la mejor de dos
// copias, automatica e invisible con criterios estrictos y la lista a la vista»; CADENA_NUEVA_A.md, «Las mejoras del 28-11-2026»). Funcion de
// Rocola OS «copias» (ENCENDIDA de fabrica; solo con la cadena nueva).
//
// LAS PAREJAS, con criterios estrictos (un hilo propio a nice 19, «copias», nunca la pantalla ni el sonido):
//   1. LOS NOMBRES: de cada cancion de la biblioteca, su etiqueta ID3v2 (titulo, artista, ISRC; y la frecuencia, kbps y VBR de su cabecera: el
//      lector de la sustitucion por Spotify, RocolaOsCalidad.LeeMp3) o, sin etiqueta, lo que XP saca del nombre del archivo. Se juntan las que
//      tienen el mismo TITULO BASE (sin lo de entre parentesis, ni «- Remastered 2012»: RocolaOsCalidad.TituloBase), las MISMAS MARCAS DE VERSION
//      (en vivo, remix, acustica, karaoke...: una en vivo nunca va con la de estudio) y el mismo ARTISTA PRINCIPAL, o el mismo ISRC.
//   2. LA DURACION, de la medida nueva (la musica sin los huecos del codificador): a 0,5 s.
//   3. LA FORMA DEL VOLUMEN: la energia de cada medio segundo de cada copia (decodificada en coma flotante, una vez; solo de las que tienen
//      pareja de nombre) correlacionada en dB con un corrimiento de hasta 1,5 s (RocolaOsCalidad.Compara, la regla C de la sustitucion por
//      Spotify): r >= 0,95 (alli 0,80). Una forma casi plana (menos de 1,5 dB de vaiven) no decide: no se juntan. (la 55, B6) La forma la
//      cuenta de paso la medida nueva, que ya lee la cancion entera; la de una sin medida espera a tenerla (RocolaOs.FormaMedida.cs).
//   4. EL ESPECTRO: los tercios de octava de las dos medidas, de 40 Hz al corte de la peor (entre 1,25), sin el nivel: lo que se apartan, como
//      mucho 1,5 dB eficaces. Un remasterizado con otro tono no pasa; uno con el mismo tono y la misma forma es la misma grabacion.
//   Las que pasan las cuatro son LA MISMA GRABACION: la regla de no repetir de XP (g230, RocolaOsMismaCancion) las cuenta como la misma.
// LA MEJOR, CLARAMENTE (si no, ninguna): con la ficha de calidad de cada copia (RocolaOsCopias.Ficha: la pone la ficha, g510-g519; sin ella, lo de
// la medida nueva y la cabecera): sin danos frente a una danada, no falsa frente a un «falso 320», a 44,1 kHz o mas frente a una de menos, el
// corte de agudos medido 1000 Hz o mas arriba, sin los huecos que mide R1 frente a una que los trae; y NINGUNA cosa peor (mas danos, falsa, otra
// frecuencia menor, el corte 500 Hz mas abajo, con huecos). Una sola razon fuerte y ninguna en contra.
// AL PEDIR LA PEOR SUENA LA MEJOR, SIN NINGUN CAMBIO VISIBLE (como la sustitucion por Spotify): al abrirla (OpenAudio, g462:
// RocolaOsCadenaNuevaAbre) se abre el archivo de la mejor y la cadena se arma con una copia de tu cancion con la ruta de la mejor (su medida, su
// ganancia, su DSEE, su zumbido); lo que se ve, la cola, el credito, lo mas sonado y el estado son los de la que pediste (el PlayItem de XP no
// cambia). No en un disco que suena seguido (la de antes o la de despues en la cola es su vecina del mismo disco: el «sin pausa» y la ganancia del
// disco son de ese disco), ni si alguno de los dos archivos cambio desde que se compararon (sus medidas ya no valen). Y con una mejor copia, la
// sustitucion por Spotify no toma la peor.
// LA LISTA, en Ctrl+F3 -> Sonido -> La biblioteca -> «Copias repetidas»: cada pareja con su veredicto (la que suena en su lugar y por que; la misma sin una mejor;
// o por que no son la misma), para que el dueno la revise y borre o reemplace la que quiera.
// LA TABLA: rocola_copias.txt en la carpeta de datos, «ROCOLA-COPIAS v1» y un renglon por archivo con su sello (largo, creada, escrita): el
// titulo base, las marcas y el artista normalizados (solo letras y cifras), el ISRC, la frecuencia, los kbps, si es VBR y, de las que tienen
// pareja de nombre, la forma (decimas de dB por medio segundo). Se anaden renglones; al leerla se compacta si sobra un tercio.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    // LA FICHA DE UNA COPIA (lo que dice la ficha de calidad, P2; -1 o NaN: no se sabe)
    internal sealed class RocolaOsCopiaFicha
    {
        internal int Danos = -1;            // 1 danada (cuadros rotos, cortada), 0 sana
        internal int Falsa = -1;            // 1 «falso 320» (muchos kbps con el corte o los huecos de uno chico), 0 no
        internal float CorteHz = 0f;        // el corte de agudos real (0: no se sabe: el de la medida nueva)
        internal int Huecos = -1;           // 1 trae huecos, 0 no (sin ficha: R1, RocolaOsHuecos.TraeHuecos)
    }

    internal static partial class RocolaOsCopias
    {
        internal const string Nombre = "copias", Archivo = "rocola_copias.txt", Cabecera = "ROCOLA-COPIAS v1";
        internal const double DuracionTolSeg = 0.5, RForma = 0.95, EspectroTolDb = 1.5, TramoSeg = 0.5;
        internal const float CorteMejorHz = 1000f, CortePeorHz = 500f;
        internal const int PausaMs = 5, PausaFormaMs = 30, TandaPausa = 8;
        // LA FICHA DE CALIDAD (la pone el agente de la ficha, g510-g519: RocolaOsFichas.Valida -> danos, falsa, corte, huecos). null: lo que hay.
        internal static Func<string, RocolaOsCopiaFicha> Ficha;
        internal static bool Va { get { return RocolaOs.Encendida(Nombre) && RocolaOsCadenasNuevas.Suena; } }
        internal static void Apunta(string que) { RocolaOs.Apunta(Nombre, que); }

        // ---------------------------------------------------------------- lo de cada archivo
        internal sealed class Rec
        {
            internal string Ruta, Base = "", Marcas = "", Artista = "", Isrc = "-";
            internal long Largo, Creada, Escrita;
            internal int Hz, Kbps; internal bool Vbr;
            internal short[] Forma;     // decimas de dB por medio segundo (-999: silencio); null: sin medir
            internal string Clave { get { return Base.Length == 0 ? null : Base + "|" + Marcas + "|" + Artista; } }
        }
        // ---------------------------------------------------------------- una pareja y su veredicto
        internal sealed class Par
        {
            internal string A, B;
            internal int Estado;          // 0 por medir, 1 la misma grabacion, -1 no es la misma
            internal int Mejor;           // con Estado 1: 1 suena A en lugar de B, 2 suena B en lugar de A, 0 ninguna claramente mejor
            private string por = "";      // el veredicto en palabras
            internal string Falta;        // (6-12-2026, la 53, Q1) con «por medir»: la ruta de la que falta; el texto se arma solo si alguien lo lee (antes, 52 000 cadenas por publicacion)
            internal string Por { get { return por ?? ("por medir (" + Path.GetFileName(Falta) + ")"); } set { por = value; } }
            internal void PorMedir(string ruta) { Falta = ruta; por = null; }
            internal double R = double.NaN, EspectroDb = double.NaN, DifSeg = double.NaN;
            // (la 53, Q1) LO QUE SE MIRO para decidirla: si la siguiente publicacion encuentra lo mismo, el veredicto es el mismo y se reusa el objeto
            internal Rec Ra, Rb; internal RocolaOsMedidaNueva Ma, Mb; internal RocolaOsCopiaFicha Fa, Fb; internal short[] Sa, Sb;
        }
        private sealed class Estado
        {
            internal Dictionary<string, string> Mejor = new Dictionary<string, string>(StringComparer.Ordinal);
            internal Dictionary<string, int> Grupo = new Dictionary<string, int>(StringComparer.Ordinal);
            internal List<Par> Pares = new List<Par>();
            internal int Archivos, Candidatas, ConForma, Pendientes;
            internal int Mismas, ConMejor, Otras;   // (la 53, Q8) las cuentas de Resumen y de rocola-vivo.txt, hechas al publicar (antes se recorrian las 53 000 parejas cada 15 s)
        }
        private static Estado estado = new Estado();
        internal static long Sustituidas;
        internal static volatile int Cadena = 'A';   // la de ahora (la pone el latido)

        // LA MEJOR COPIA de esa (null: ninguna), y si dos rutas son la misma grabacion (desde cualquier hilo: lo publicado no cambia)
        internal static string MejorDe(string ruta)
        {
            if (ruta == null || !Va) return null;
            string m; return Volatile.Read(ref estado).Mejor.TryGetValue(ruta, out m) ? m : null;
        }
        internal static bool MismaGrabacion(string a, string b)
        {
            if (a == null || b == null || !Va || string.Equals(a, b, StringComparison.Ordinal)) return false;
            Estado e = Volatile.Read(ref estado); int ga, gb;
            return e.Grupo.TryGetValue(a, out ga) && e.Grupo.TryGetValue(b, out gb) && ga == gb;
        }
        internal static List<Par> Pares { get { return Volatile.Read(ref estado).Pares; } }
        internal static string Resumen()
        {
            Estado e = Volatile.Read(ref estado);
            int mismas = e.Mismas, mejor = e.ConMejor, otras = e.Otras, falta = e.Pendientes;
            return e.Archivos + " archivos, " + e.Candidatas + " con otra del mismo nombre; " + e.Pares.Count + " parejas: " + mismas + " la misma grabacion ("
                + mejor + " con una claramente mejor), " + otras + " que no son la misma, " + falta + " por medir";
        }
        internal static void Vivo(StringBuilder sb)
        {
            Estado e = Volatile.Read(ref estado);
            int mismas = e.Mismas, mejor = e.ConMejor;
            sb.Append(Nombre).Append(" archivos=").Append(e.Archivos.ToString(CultureInfo.InvariantCulture)).Append(" candidatas=").Append(e.Candidatas.ToString(CultureInfo.InvariantCulture))
              .Append(" con_forma=").Append(e.ConForma.ToString(CultureInfo.InvariantCulture)).Append(" parejas=").Append(e.Pares.Count.ToString(CultureInfo.InvariantCulture))
              .Append(" mismas=").Append(mismas.ToString(CultureInfo.InvariantCulture)).Append(" con_mejor=").Append(mejor.ToString(CultureInfo.InvariantCulture))
              .Append(" sustituidas=").Append(Interlocked.Read(ref Sustituidas).ToString(CultureInfo.InvariantCulture))
              .Append(" forma_de_la_medida=").Append(Interlocked.Read(ref FormasTomadas).ToString(CultureInfo.InvariantCulture))   // (la 55, B6)
              .Append(" forma_leida=").Append(Interlocked.Read(ref FormasLeidas).ToString(CultureInfo.InvariantCulture))
              .Append(" esperan_medida=").Append(Volatile.Read(ref esperanN).ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        // ---------------------------------------------------------------- la foto de la biblioteca (la da el latido, en la pantalla)
        internal sealed class Pista { internal string Ruta, Titulo, Artista; }
        private static List<Pista> foto;
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static volatile bool parar, arrancado;
        // (2-12-2026, F1) cada foto (nueva o la de la ultima hora, que el latido da otra vez sin rehacerla) pide UNA pasada completa: los archivos
        // (un stat por cancion), los grupos de nombre y las formas; entre foto y foto el hilo solo mira si la medida cambio (ver Corre)
        private static int fotoNueva;
        internal static long Pasadas;   // pasadas completas (para vivo.txt y las pruebas)
        internal static void Foto(List<Pista> l) { Volatile.Write(ref foto, l); Volatile.Write(ref fotoNueva, 1); despierta.Set(); }
        internal static void Despierta() { Volatile.Write(ref fotoNueva, 1); despierta.Set(); }   // (la hoja de las copias lo pide al abrirse: una pasada completa, como cuando se miraba todo cada 15 s)
        internal static void Arranca() { if (arrancado) return; arrancado = true; RocolaOs.Hilo(Nombre, Corre); }
        internal static void Para() { parar = true; despierta.Set(); }

        // ---------------------------------------------------------------- el hilo
        private static readonly Dictionary<string, Rec> recs = new Dictionary<string, Rec>(StringComparer.Ordinal);   // (solo su hilo)
        private static int renglones;
        internal static volatile bool Leida;   // (la 55, PM) la tabla ya se leyo al arrancar (RocolaOs.LimpiezaArranque.cs)
        private static void Corre()
        {
            Carga(); Leida = true;
            int version = -1; char cadAntes = ' '; bool algo = true; int espera = EsperaSinTrabajoMs;
            List<List<Rec>> grupos = null; int archivos = 0; long ultimaPublicaMs = 0;
            while (!parar)
            {
                if (!algo) despierta.WaitOne(espera);
                algo = false; espera = EsperaSinTrabajoMs;
                if (parar) break;
                if (!Va) continue;
                List<Pista> l = Volatile.Read(ref foto);
                if (l == null) continue;
                try
                {
                    // (2-12-2026, F1) ANTES cada vuelta (cada 15 s, y cada 2 s mientras hubiera una pareja por medir: todas las semanas del primer
                    // repaso) volvia a mirar TODA la biblioteca: un stat por cancion, los grupos de nombre y la forma de las parejas; en una
                    // biblioteca de 30 000, unos 100 ms de procesador y 8 MB de basura por vuelta, para llegar casi siempre a lo mismo. Ahora eso
                    // se hace solo con una foto (la biblioteca cambio, o paso la hora: RocolaOsLatidoCopias); entre foto y foto solo se mira si
                    // la medida cambio (su Version) o la cadena, y entonces se publica con los grupos de la ultima pasada. Lo que se decide es lo mismo.
                    bool nueva = Interlocked.Exchange(ref fotoNueva, 0) == 1, completa = grupos == null || nueva;
                    if (completa)
                    {
                        // 1) LOS NOMBRES de cada archivo (una vez, y otra si cambia su sello)
                        int sinPausa = 0;
                        foreach (Pista p in l)
                        {
                            if (parar) return;
                            Rec r; long lg, cr, es;
                            if (!RocolaOsMedidaTabla.Sello(p.Ruta, out lg, out cr, out es)) continue;
                            if (recs.TryGetValue(p.Ruta, out r) && r.Largo == lg && r.Creada == cr && r.Escrita == es) continue;
                            r = Lee(p, lg, cr, es);
                            lock (recs) recs[p.Ruta] = r; Escribe(r);
                            if (++sinPausa >= TandaPausa) { sinPausa = 0; Thread.Sleep(PausaMs * TandaPausa); }   // (la 55, DW) la misma pausa total por archivo, pero cada 8 y no uno a uno: 8 veces menos despertares
                        }
                        // 2) LOS GRUPOS DE NOMBRE (y de ISRC)
                        grupos = Grupos(l); archivos = l.Count;
                        // (la 53, Q1) las rutas que estan en algun grupo: una medida nueva de otra cancion no cambia ningun veredicto (Tocada)
                        HashSet<string> enG = new HashSet<string>(StringComparer.Ordinal);
                        foreach (List<Rec> g in grupos) foreach (Rec r in g) enG.Add(r.Ruta);
                        Volatile.Write(ref enGrupos, enG);
                        // 3) LA FORMA de las que tienen pareja de nombre. (la 55, B6) La que dejo su medida, que ya la leyo entera; sin medida en ninguna
                        // cadena, espera a tenerla (sin medida la pareja se queda «por medir» de todos modos: RocolaOs.FormaMedida.cs)
                        List<Rec> esp = new List<Rec>(); HashSet<string> sinF = new HashSet<string>(StringComparer.Ordinal);
                        foreach (List<Rec> g in grupos)
                            foreach (Rec r in g)
                            {
                                if (parar) return;
                                if (r.Forma != null) continue;
                                if (PonForma(r, true)) { esp.Add(r); sinF.Add(r.Ruta); }
                            }
                        Esperan(esp, sinF);
                        Interlocked.Increment(ref Pasadas);
                    }
                    Retoma();   // (29-12-2026) las formas que esperaban a la rocola libre
                    FormasDeMedidasNuevas();   // (la 55, B6) las que esperaban su medida y ya la tienen
                    if (parar) break;
                    // 4) LAS PAREJAS (si algo cambio: los archivos y las formas de una pasada completa, las medidas, la cadena)
                    char cad = (char)Cadena;
                    // (la 53, Q1) ANTES cada medida nueva de CUALQUIER cancion (una cada ~10 s en el repaso, durante meses) rehacia todas las parejas
                    // (53 622 objetos y 52 000 cadenas con 45 879 candidatas en el bar): ahora solo si lo medido es de una cancion de algun grupo
                    // (VersionCopias) y, mientras queden parejas por medir, a los 2 minutos como pronto; una pasada completa o otra cadena, al momento
                    int v = Volatile.Read(ref VersionCopias);
                    long ahoraMs = Environment.TickCount64;
                    Estado actual = Volatile.Read(ref estado);
                    bool pendientes = actual.Pendientes > 0;
                    long cada = Math.Min(PublicaCadaMs, (long)(actual.Pares.Count * PublicaMsPorPareja));   // (lo que cuesta rehacer: con 50 000 parejas, 2 minutos; con 3, nada)
                    if (completa || cad != cadAntes || (v != version && (!pendientes || ahoraMs - ultimaPublicaMs >= cada)))
                    {
                        version = v; cadAntes = cad; ultimaPublicaMs = ahoraMs;
                        if (completa) selloRec.Clear();   // (la pasada completa vuelve a mirar todos los archivos)
                        Publica(grupos, cad, archivos, completa);
                    }
                    if (aplazadas) espera = 10000;
                    if (Volatile.Read(ref estado).Pendientes > 0) espera = 2000;   // (alguna por medir: se mira otra vez pronto, pero solo si la medida cambio)
                    if (completa && renglones > 200 && renglones > recs.Count * 3 / 2) Compacta();
                }
                catch (Exception ex) { RocolaOs.Falla(Nombre, "las copias repetidas", ex); Thread.Sleep(5000); Volatile.Write(ref fotoNueva, 1); algo = true; }   // (reintenta la pasada entera, como la vuelta de antes)
            }
        }
        private const int EsperaSinTrabajoMs = 60000;
        // (la 53, Q1) con parejas por medir, las publicaciones por una medida nueva van como mucho cada 2 minutos
        internal static int PublicaCadaMs = 120000;
        internal const double PublicaMsPorPareja = 2.4;   // (50 000 parejas: los 2 minutos; una biblioteca chica no espera nada)
        // (la 53, Q1) las rutas que estan en algun grupo (la pasada completa la pone) y la cuenta de lo medido que SI toca a un grupo
        private static HashSet<string> enGrupos;
        internal static int VersionCopias;
        internal static void Tocada(string ruta)
        {
            HashSet<string> s = Volatile.Read(ref enGrupos);
            if (s == null || ruta == null || s.Contains(ruta)) Interlocked.Increment(ref VersionCopias);
            LlegoMedida(ruta);   // (la 55, B6) si esperaba su medida para tener forma
        }
        internal static void TocadaTodo() { Interlocked.Increment(ref VersionCopias); Volatile.Write(ref miraEsperan, 1); }
        // (para las pruebas) la medida de una ruta: la de la tabla de medidas con su sello, o lo que ponga la prueba
        internal static Func<string, char, RocolaOsMedidaNueva> ValidaFn = (r, c) => ValidaRecordando(r, c);
        // (la 55, SONIDO5) EL SELLO DEL ARCHIVO RECORDADO unos minutos: Publica miraba el sello (un FileInfo y 1 a 3 llamadas al sistema) de cada cancion de cada grupo cada vez que
        // se rehacia (en el bar, 45 879 candidatas cada 2 minutos durante los ~12 dias del repaso: unos 9 MB de basura cada vez). Ahora cada ruta se vuelve a mirar a los 10 minutos
        // (SelloRecordadoMs) o en la siguiente pasada completa; un archivo cambiado se nota hasta ese tiempo despues (el veredicto de una pareja solo cambia si cambia el archivo).
        // Solo lo toca el hilo de las copias.
        internal static long SelloRecordadoMs = 600000;
        private struct SelloRec { internal long L, C, E, Tick; }
        private static readonly Dictionary<string, SelloRec> selloRec = new Dictionary<string, SelloRec>(StringComparer.Ordinal);
        internal static RocolaOsMedidaNueva ValidaRecordando(string ruta, char cadena)
        {
            RocolaOsMedidaNueva m = RocolaOsMedidaTabla.Busca(ruta, cadena);
            if (m == null) return null;
            if (ruta.StartsWith("spotify:", StringComparison.Ordinal)) return m;
            long ahora = Environment.TickCount64;
            SelloRec s;
            bool mirado = false;
            if (!selloRec.TryGetValue(ruta, out s) || ahora - s.Tick > SelloRecordadoMs) { if (!MiraSello(ruta, ahora, out s)) return null; mirado = true; }
            if (s.L == m.Largo && s.C == m.Creada && s.E == m.Escrita) return m;
            // no coincide con lo recordado: puede que el archivo haya cambiado Y se haya vuelto a medir; se mira de verdad (una vez) y se recuerda lo nuevo
            if (!mirado && MiraSello(ruta, ahora, out s) && s.L == m.Largo && s.C == m.Creada && s.E == m.Escrita) return m;
            return null;
        }
        private static bool MiraSello(string ruta, long ahora, out SelloRec s)
        {
            s = default(SelloRec);
            if (!RocolaOsMedidaTabla.Sello(ruta, out s.L, out s.C, out s.E)) { selloRec.Remove(ruta); return false; }
            s.Tick = ahora; selloRec[ruta] = s;
            return true;
        }

        internal static Rec Lee(Pista p, long lg, long cr, long es)
        {
            Rec r = new Rec { Ruta = p.Ruta, Largo = lg, Creada = cr, Escrita = es };
            string titulo = p.Titulo, artista = p.Artista;
            try
            {
                if (p.Ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                {
                    RocolaOsCalidadMp3 m = RocolaOsCalidad.LeeMp3(p.Ruta);
                    if (!string.IsNullOrEmpty(m.Titulo)) titulo = m.Titulo;
                    if (!string.IsNullOrEmpty(m.Artista)) artista = m.Artista;
                    if (m.Isrc != null) r.Isrc = m.Isrc;
                    r.Hz = m.Hz; r.Kbps = m.Kbps; r.Vbr = m.Vbr;
                }
            }
            catch { }
            r.Base = RocolaOsCalidad.TituloBase(titulo);
            r.Marcas = RocolaOsCalidad.MarcasDe(titulo);
            string bruto = artista ?? "";
            foreach (string sep in new[] { "&", ",", ";", "/" }) bruto = bruto.Replace(sep, " y ");
            List<string> partes = RocolaOsCalidad.PartesArtista(bruto);
            r.Artista = partes.Count > 0 ? partes[0] : "";
            return r;
        }

        // los grupos de dos o mas: por la clave de nombre o por el mismo ISRC (unidos)
        private static List<List<Rec>> Grupos(List<Pista> l)
        {
            Dictionary<string, int> raiz = new Dictionary<string, int>(StringComparer.Ordinal);
            List<Rec> lista = new List<Rec>();
            foreach (Pista p in l) { Rec r; if (recs.TryGetValue(p.Ruta, out r) && !raiz.ContainsKey(r.Ruta)) { raiz[r.Ruta] = lista.Count; lista.Add(r); } }
            int[] padre = new int[lista.Count];
            for (int i = 0; i < padre.Length; i++) padre[i] = i;
            Func<int, int> busca = null; busca = i => { while (padre[i] != i) { padre[i] = padre[padre[i]]; i = padre[i]; } return i; };
            Dictionary<string, int> porClave = new Dictionary<string, int>(StringComparer.Ordinal), porIsrc = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < lista.Count; i++)
            {
                Rec r = lista[i]; int j;
                string c = r.Clave;
                if (c != null && r.Artista.Length > 0) { if (porClave.TryGetValue(c, out j)) padre[busca(i)] = busca(j); else porClave[c] = i; }
                if (r.Isrc != "-" && r.Isrc.Length == 12) { if (porIsrc.TryGetValue(r.Isrc, out j)) padre[busca(i)] = busca(j); else porIsrc[r.Isrc] = i; }
            }
            Dictionary<int, List<Rec>> g = new Dictionary<int, List<Rec>>();
            for (int i = 0; i < lista.Count; i++) { int k = busca(i); List<Rec> x; if (!g.TryGetValue(k, out x)) g[k] = x = new List<Rec>(); x.Add(lista[i]); }
            List<List<Rec>> r2 = new List<List<Rec>>();
            foreach (List<Rec> x in g.Values) if (x.Count >= 2 && x.Count <= 12) r2.Add(x);   // (mas de 12 con el mismo nombre: un nombre generico, no se mira)
            return r2;
        }

        // ---------------------------------------------------------------- el veredicto
        // (la 53, Q1) lo de cada pareja de la ultima publicacion de ESTOS grupos (uno por grupo, en el orden i < j): si lo que se mira para decidirla es lo
        // mismo (las mismas fichas de archivo, las mismas medidas, las mismas formas y las mismas fichas de calidad), el veredicto es el mismo y se
        // reusa el objeto; solo se rehace el estado entero si alguna pareja cambio. Solo lo toca el hilo de las copias.
        private static List<Par[]> previos; private static List<List<Rec>> previosDe;
        private static bool MismaFicha(RocolaOsCopiaFicha a, RocolaOsCopiaFicha b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;
            return a.Danos == b.Danos && a.Falsa == b.Falsa && a.Huecos == b.Huecos && a.CorteHz.Equals(b.CorteHz);
        }
        internal static long Publicaciones, Reusadas;   // (para las pruebas) publicaciones que rehicieron el estado y parejas que se reusaron
        private static void Publica(List<List<Rec>> grupos, char cad, int archivos, bool completa)
        {
            if (!ReferenceEquals(previosDe, grupos))
            {
                previos = new List<Par[]>(grupos.Count);
                for (int i = 0; i < grupos.Count; i++) previos.Add(null);
                previosDe = grupos;
            }
            bool cambio = completa;
            int ng = grupos.Count;
            RocolaOsMedidaNueva[][] ms = new RocolaOsMedidaNueva[ng][];
            RocolaOsCopiaFicha[][] fs = new RocolaOsCopiaFicha[ng][];
            // 1) las parejas de cada grupo: las de antes si lo que se mira es igual, si no, se deciden de nuevo
            for (int gi = 0; gi < ng; gi++)
            {
                List<Rec> g = grupos[gi]; int n = g.Count;
                RocolaOsMedidaNueva[] m = new RocolaOsMedidaNueva[n];
                RocolaOsCopiaFicha[] f = new RocolaOsCopiaFicha[n];
                for (int i = 0; i < n; i++)
                {
                    RocolaOsMedidaNueva x = ValidaFn(g[i].Ruta, cad);
                    m[i] = x != null && x.Alg == RocolaOsMedidaNueva.Algoritmo && !x.Muda ? x : null;
                }
                ms[gi] = m; fs[gi] = f;
                Par[] ps = previos[gi];
                if (ps == null) previos[gi] = ps = new Par[n * (n - 1) / 2];
                int k = 0;
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++, k++)
                    {
                        Par o = ps[k];
                        bool igual = o != null && ReferenceEquals(o.Ra, g[i]) && ReferenceEquals(o.Rb, g[j]) && ReferenceEquals(o.Ma, m[i]) && ReferenceEquals(o.Mb, m[j])
                            && ReferenceEquals(o.Sa, g[i].Forma) && ReferenceEquals(o.Sb, g[j].Forma);
                        if (igual && m[i] != null && m[j] != null) igual = MismaFicha(o.Fa, FichaLazy(g, m, f, i)) && MismaFicha(o.Fb, FichaLazy(g, m, f, j));
                        if (igual) { Reusadas++; continue; }
                        bool conMedidas = m[i] != null && m[j] != null;   // (sin las dos medidas la ficha no decide nada: ni se pide)
                        Par p = Compara(g[i], m[i], conMedidas ? FichaLazy(g, m, f, i) : null, g[j], m[j], conMedidas ? FichaLazy(g, m, f, j) : null);
                        p.Ra = g[i]; p.Rb = g[j]; p.Ma = m[i]; p.Mb = m[j]; p.Sa = g[i].Forma; p.Sb = g[j].Forma;
                        if (conMedidas) { p.Fa = f[i]; p.Fb = f[j]; }
                        ps[k] = p; cambio = true;
                    }
            }
            if (!cambio) return;   // (nada de lo que se mira cambio: el estado publicado ya es este)
            Publicaciones++;
            // 2) el estado entero (las mismas cuentas y el mismo orden de siempre)
            Estado e = new Estado(); e.Archivos = archivos;
            int gid = 0;
            for (int gi = 0; gi < ng; gi++)
            {
                List<Rec> g = grupos[gi]; Par[] ps = previos[gi];
                RocolaOsMedidaNueva[] m = ms[gi]; RocolaOsCopiaFicha[] f = fs[gi];
                e.Candidatas += g.Count;
                foreach (Rec r in g) if (r.Forma != null && r.Forma.Length > 0) e.ConForma++;
                bool alguna1 = false;
                for (int q0 = 0; q0 < ps.Length; q0++)
                {
                    Par p = ps[q0]; e.Pares.Add(p);
                    if (p.Estado == 0) e.Pendientes++;
                    else if (p.Estado == 1) { alguna1 = true; e.Mismas++; if (p.Mejor != 0) e.ConMejor++; }
                    else e.Otras++;
                }
                if (!alguna1) continue;   // (sin ninguna pareja confirmada no hay misma grabacion ni mejor: nada que armar)
                bool[,] misma = new bool[g.Count, g.Count];
                int[,] gana = new int[g.Count, g.Count];   // 1: la fila es claramente mejor que la columna
                int k = 0;
                for (int i = 0; i < g.Count; i++)
                    for (int j = i + 1; j < g.Count; j++, k++)
                    {
                        Par p = ps[k];
                        if (p.Estado == 1) { misma[i, j] = misma[j, i] = true; if (p.Mejor == 1) gana[i, j] = 1; else if (p.Mejor == 2) gana[j, i] = 1; }
                    }
                // LA MISMA GRABACION: los unidos por parejas confirmadas
                int[] grupo = new int[g.Count]; for (int i = 0; i < grupo.Length; i++) grupo[i] = -1;
                for (int i = 0; i < g.Count; i++)
                {
                    if (grupo[i] >= 0) continue;
                    bool alguna = false; for (int j = 0; j < g.Count; j++) if (misma[i, j]) alguna = true;
                    if (!alguna) continue;
                    int id = ++gid; Queue<int> q = new Queue<int>(); q.Enqueue(i); grupo[i] = id;
                    while (q.Count > 0) { int a = q.Dequeue(); for (int b = 0; b < g.Count; b++) if (misma[a, b] && grupo[b] < 0) { grupo[b] = id; q.Enqueue(b); } }
                }
                for (int i = 0; i < g.Count; i++) if (grupo[i] >= 0) e.Grupo[g[i].Ruta] = grupo[i];
                // LA MEJOR de cada una: la que le gana claramente (con pareja confirmada directa) y a la que no le gana ninguna otra de las que le ganan
                for (int i = 0; i < g.Count; i++)
                {
                    int mejor = -1;
                    for (int j = 0; j < g.Count; j++)
                    {
                        if (gana[j, i] != 1) continue;
                        if (mejor < 0 || gana[j, mejor] == 1 || (gana[mejor, j] != 1 && Puntos(FichaLazy(g, m, f, j), g[j]) > Puntos(FichaLazy(g, m, f, mejor), g[mejor]))) mejor = j;
                    }
                    if (mejor >= 0) e.Mejor[g[i].Ruta] = g[mejor].Ruta;
                }
            }
            e.Pares.Sort((a, b) => Orden(a).CompareTo(Orden(b)));
            Estado antes = Volatile.Read(ref estado);
            Volatile.Write(ref estado, e);
            if (antes.Mejor.Count != e.Mejor.Count || antes.Grupo.Count != e.Grupo.Count || antes.Pares.Count != e.Pares.Count) Apunta(Resumen());
        }
        private static RocolaOsCopiaFicha FichaLazy(List<Rec> g, RocolaOsMedidaNueva[] m, RocolaOsCopiaFicha[] f, int i)
        {
            return f[i] ?? (f[i] = FichaDe(g[i], m[i]));
        }
        private static int Orden(Par p) { return p.Estado == 1 ? (p.Mejor != 0 ? 0 : 1) : p.Estado == 0 ? 2 : 3; }
        private static double Puntos(RocolaOsCopiaFicha f, Rec r) { return (f.Danos == 1 ? -10 : 0) + (f.Falsa == 1 ? -5 : 0) + (f.Huecos == 1 ? -1 : 0) + f.CorteHz / 1000.0 + (r.Hz >= 44100 ? 2 : 0); }

        internal static RocolaOsCopiaFicha FichaDe(Rec r, RocolaOsMedidaNueva m)
        {
            RocolaOsCopiaFicha f = null;
            Func<string, RocolaOsCopiaFicha> h = Ficha;
            if (h != null) { try { f = h(r.Ruta); } catch { f = null; } }
            if (f == null) f = new RocolaOsCopiaFicha();
            if (!(f.CorteHz > 100f) && m != null && m.CorteHz > 100f) f.CorteHz = m.CorteHz;
            if (f.Huecos < 0 && r.Ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && r.Hz >= 32000) f.Huecos = RocolaOsHuecos.TraeHuecosParaCopias(r.Ruta) ? 1 : 0;   // (2-12-2026, F2: sin el repaso de los huecos, se mide ese archivo ahora)
            return f;
        }

        internal static Par Compara(Rec a, RocolaOsMedidaNueva ma, RocolaOsCopiaFicha fa, Rec b, RocolaOsMedidaNueva mb, RocolaOsCopiaFicha fb)
        {
            Par p = new Par { A = a.Ruta, B = b.Ruta };
            if (ma == null || mb == null) { p.PorMedir(ma == null ? a.Ruta : b.Ruta); return p; }
            p.DifSeg = Math.Abs(ma.Segundos - mb.Segundos);
            if (p.DifSeg > DuracionTolSeg) { p.Estado = -1; p.Por = "duran distinto (" + p.DifSeg.ToString("0.0", CultureInfo.InvariantCulture) + " s)"; return p; }
            if (a.Forma == null || b.Forma == null) { p.Por = "por leer su forma"; return p; }
            double r = FormaR(a.Forma, b.Forma);
            p.R = r;
            if (double.IsNaN(r)) { p.Estado = -1; p.Por = "su forma no dice (casi plana o muy corta)"; return p; }
            if (r < RForma) { p.Estado = -1; p.Por = "otra forma del volumen (r " + r.ToString("0.00", CultureInfo.InvariantCulture) + "): otra grabacion o en vivo"; return p; }
            double ed = EspectroDb(ma, mb, fa, fb);
            p.EspectroDb = ed;
            if (double.IsNaN(ed) || ed > EspectroTolDb) { p.Estado = -1; p.Por = "otro tono (" + (double.IsNaN(ed) ? "sin espectro" : ed.ToString("0.0", CultureInfo.InvariantCulture) + " dB") + "): otra mezcla o remasterizado"; return p; }
            p.Estado = 1;
            string porB, porA;
            bool bMejor = ClaramenteMejor(fb, b, fa, a, out porB) && !Convertida(b.Ruta), aMejor = !bMejor && ClaramenteMejor(fa, a, fb, b, out porA) && !Convertida(a.Ruta);
            if (bMejor) { p.Mejor = 2; p.Por = "la misma grabacion; suena " + Path.GetFileName(b.Ruta) + " en lugar de " + Path.GetFileName(a.Ruta) + ": " + porB; }
            else if (aMejor) { p.Mejor = 1; p.Por = "la misma grabacion; suena " + Path.GetFileName(a.Ruta) + " en lugar de " + Path.GetFileName(b.Ruta) + ": " + ClaramenteMejorPor(fa, a, fb, b); }
            else p.Por = "la misma grabacion; ninguna claramente mejor (cada una suena como es)";
            return p;
        }
        // (la 59) un «MP3» que es otro formato ya se mide (desde su copia en WAV, RocolaOs.Convierte.cs), pero no se pone en lugar de otra: RocolaOsAbreCopia no lo abre
        private static bool Convertida(string ruta) { return ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && NoEsMp3.OtroFormato(ruta) != null; }
        private static string ClaramenteMejorPor(RocolaOsCopiaFicha f, Rec r, RocolaOsCopiaFicha g, Rec s) { string x; ClaramenteMejor(f, r, g, s, out x); return x; }

        // ¿'b' (con su ficha) es CLARAMENTE mejor que 'a'? Una razon fuerte y ninguna en contra.
        internal static bool ClaramenteMejor(RocolaOsCopiaFicha fb, Rec b, RocolaOsCopiaFicha fa, Rec a, out string por)
        {
            List<string> si = new List<string>();
            por = "";
            if (fb.Danos >= 0 && fa.Danos >= 0) { if (fb.Danos > fa.Danos) return false; if (fa.Danos > 0 && fb.Danos == 0) si.Add("sin danos (la otra trae cuadros rotos)"); }
            if (fb.Falsa >= 0 && fa.Falsa >= 0) { if (fb.Falsa > fa.Falsa) return false; if (fa.Falsa > 0 && fb.Falsa == 0) si.Add("la otra es un falso 320"); }
            if (b.Hz > 0 && a.Hz > 0) { if (b.Hz < 44100 && a.Hz >= 44100) return false; if (a.Hz < 44100 && b.Hz >= 44100) si.Add("a " + b.Hz + " Hz (la otra a " + a.Hz + ")"); }
            if (fb.CorteHz > 100f && fa.CorteHz > 100f)
            {
                if (fb.CorteHz < fa.CorteHz - CortePeorHz) return false;
                if (fb.CorteHz >= fa.CorteHz + CorteMejorHz && fa.CorteHz < 19500f) si.Add("agudos hasta " + ((int)fb.CorteHz).ToString(CultureInfo.InvariantCulture) + " Hz (la otra " + ((int)fa.CorteHz).ToString(CultureInfo.InvariantCulture) + ")");
            }
            if (fb.Huecos >= 0 && fa.Huecos >= 0) { if (fb.Huecos > fa.Huecos) return false; if (fa.Huecos > 0 && fb.Huecos == 0) si.Add("sin los huecos del codificador"); }
            if (si.Count == 0) return false;
            por = string.Join(", ", si);
            return true;
        }

        // LA FORMA: la correlacion de los dB por medio segundo (los tramos a mas de 40 dB bajo el mas fuerte de cada una no cuentan), con un
        // corrimiento de hasta 3 tramos (RocolaOsCalidad.Compara); NaN si no dice (menos de 40 tramos con musica o casi plana)
        internal static double FormaR(short[] a, short[] b)
        {
            if (a == null || b == null || a.Length == 0 || b.Length == 0) return double.NaN;
            double[] ea, eb; long[] na, nb;
            Energias(a, out ea, out na); Energias(b, out eb, out nb);
            double r; int usados;
            RocolaOsCalidad.Compara(ea, na, eb, nb, out r, out usados);
            return usados > 0 ? r : double.NaN;
        }
        private static void Energias(short[] f, out double[] e, out long[] n)
        {
            int mx = short.MinValue; foreach (short v in f) if (v > mx) mx = v;
            e = new double[f.Length]; n = new long[f.Length];
            for (int i = 0; i < f.Length; i++) { if (f[i] <= -999 || f[i] < mx - 400) continue; e[i] = Math.Pow(10.0, f[i] / 100.0); n[i] = 1; }
        }
        // EL ESPECTRO: lo que se apartan los tercios (sin el nivel), de 40 Hz al corte de la peor entre 1,25 (y 16 kHz); NaN con menos de 10 tercios
        internal static double EspectroDb(RocolaOsMedidaNueva ma, RocolaOsMedidaNueva mb, RocolaOsCopiaFicha fa, RocolaOsCopiaFicha fb)
        {
            if (ma.Tercios == null || mb.Tercios == null) return double.NaN;
            double tope = 16000.0;
            foreach (float c in new[] { fa != null ? fa.CorteHz : 0f, fb != null ? fb.CorteHz : 0f, ma.CorteHz, mb.CorteHz }) if (c > 100f) tope = Math.Min(tope, c / 1.25);
            List<double> d = new List<double>();
            for (int k = 0; k < RocolaOsMedidaNueva.Bandas; k++)
            {
                double hz = RocolaOsMedidaNueva.Hz(k);
                if (hz < 40.0 || hz > tope) continue;
                if (ma.Tercios[k] < -60f || mb.Tercios[k] < -60f) continue;
                d.Add(ma.Tercios[k] - mb.Tercios[k]);
            }
            if (d.Count < 10) return double.NaN;
            // sin el nivel: lo que se aparta cada tercio de lo que se apartan todos (el total pesa distinto si cambia el tono; se quita la media)
            double s = 0; foreach (double v in d) s += v; s /= d.Count;
            double q = 0; foreach (double v in d) q += (v - s) * (v - s);
            return Math.Sqrt(q / d.Count);
        }

        // ---------------------------------------------------------------- la tabla
        private static string RutaArchivo { get { return RocolaOs.Datos(Archivo); } }
        private static readonly object cerrojo = new object();
        private static void Carga()
        {
            long t0 = Environment.TickCount64, desde = 0, libre = 0; int nuevos = 0; bool entero = false, delBak = false, leida = false; string rapida = null;
            try
            {
                if (!File.Exists(RutaArchivo)) return;
                // (2-12-2026, F4) renglon a renglon y sin cadenas de mas: ver RocolaOs.TextoSpan.cs. (14-12-2026, la 55, B17) en el espacio de Rocola OS,
                // lo que cubre la copia rapida sale de ahi y del texto solo lo de despues: RocolaOs.CopiasRapida.cs (sin ese espacio, rapida = null: como antes)
                rapida = RutaRapida(out libre);
                lock (recs) CargaTabla(RutaArchivo, rapida, recs, ref renglones, out desde, out nuevos, out entero, out delBak);
                leida = true;
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "leer " + Archivo, ex); }
            if (leida && rapida != null) DespuesDeCargar(RutaArchivo, rapida, libre, desde, nuevos, entero, delBak, Environment.TickCount64 - t0);
        }
        private static void Escribe(Rec r)
        {
            StringBuilder sb = new StringBuilder();
            lock (cerrojo)
            {
                try { if (!File.Exists(RutaArchivo)) sb.Append(Cabecera).Append('\n'); Renglon(sb, r); RocolaOsMedidaTabla.AnexaSeguro(RutaArchivo, sb.ToString()); /* (30-11-2026, revision) sin pegarse a un renglon cortado */ renglones++; }
                catch (Exception ex) { RocolaOs.Falla(Nombre, "escribir " + Archivo, ex); }
            }
        }
        private static void Compacta()
        {
            OlvidaRapida();   // (la 55, B17) el texto se reescribe: su copia rapida ya no cuadra (se rehace al leerlo entero en el siguiente arranque)
            StringBuilder sb = new StringBuilder(Cabecera + "\n");
            foreach (Rec r in recs.Values) Renglon(sb, r);
            lock (cerrojo) { Form1.RocolaOsEscribeSeguro(RutaArchivo, sb.ToString()); }
            Apunta(Archivo + " compactada: " + renglones + " renglones a " + recs.Count);
            renglones = recs.Count;
        }
        private static string Limpia(string s) { return string.IsNullOrEmpty(s) ? "" : s.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' '); }
        internal static void Renglon(StringBuilder sb, Rec r)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            sb.Append(Limpia(r.Ruta)).Append('\t').Append(r.Largo.ToString(c)).Append('\t').Append(r.Creada.ToString(c)).Append('\t').Append(r.Escrita.ToString(c)).Append('\t')
              .Append(Limpia(r.Base)).Append('\t').Append(Limpia(r.Marcas)).Append('\t').Append(Limpia(r.Artista)).Append('\t').Append(string.IsNullOrEmpty(r.Isrc) ? "-" : r.Isrc).Append('\t')
              .Append(r.Hz.ToString(c)).Append('\t').Append(r.Kbps.ToString(c)).Append('\t').Append(r.Vbr ? "1" : "0").Append('\t');
            if (r.Forma == null) sb.Append('-');
            else if (r.Forma.Length == 0) sb.Append('x');
            else for (int i = 0; i < r.Forma.Length; i++) { if (i > 0) sb.Append(';'); sb.Append(r.Forma[i].ToString(c)); }
            sb.Append('\n');
        }
        internal static Rec DeRenglon(string l) { return DeRenglon(l.AsSpan()); }
        internal static Rec DeRenglon(ReadOnlySpan<char> l) { return DeRenglon(l, null); }
        private static ReadOnlySpan<char> Campo(ReadOnlySpan<char> l, Span<int> ini, Span<int> fin, int k) { return l.Slice(ini[k], fin[k] - ini[k]); }
        // (2-12-2026, F4) los campos por posiciones, sin Split; la forma (decimas de dB por medio segundo, hasta 20 000) sin cadenas por numero.
        // (la 55, PM: RocolaOs.TablasMemoria.cs) la ruta, la misma cadena que la de la biblioteca; el titulo, las marcas, el artista y el ISRC, una
        // copia por texto (vistas: la de la tabla que se lee; null, una nueva). Lo leido es lo mismo.
        internal static Rec DeRenglon(ReadOnlySpan<char> l, RocolaOsVistas vistas)
        {
            Span<int> ini = stackalloc int[16], fin = stackalloc int[16];
            int nc = RocolaOsTexto.Campos(l, '\t', ini, fin);
            if (nc != 12 || fin[0] == ini[0]) return null;
            Rec r = new Rec { Ruta = RocolaOsRutas.De(Campo(l, ini, fin, 0)), Base = RocolaOsVistas.De(vistas, Campo(l, ini, fin, 4)), Marcas = RocolaOsVistas.De(vistas, Campo(l, ini, fin, 5)), Artista = RocolaOsVistas.De(vistas, Campo(l, ini, fin, 6)), Isrc = RocolaOsVistas.De(vistas, Campo(l, ini, fin, 7)) };
            long v;
            if (!long.TryParse(Campo(l, ini, fin, 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return null; r.Largo = v;
            if (!long.TryParse(Campo(l, ini, fin, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return null; r.Creada = v;
            if (!long.TryParse(Campo(l, ini, fin, 3), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return null; r.Escrita = v;
            int n;
            if (int.TryParse(Campo(l, ini, fin, 8), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.Hz = n;
            if (int.TryParse(Campo(l, ini, fin, 9), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.Kbps = n;
            r.Vbr = Campo(l, ini, fin, 10).SequenceEqual("1");
            ReadOnlySpan<char> c11 = Campo(l, ini, fin, 11);
            if (c11.SequenceEqual("x")) r.Forma = new short[0];
            else if (!c11.SequenceEqual("-"))
            {
                int partes = RocolaOsTexto.Cuantos(c11, ';'); short[] f = new short[partes];
                ReadOnlySpan<char> resto = c11;
                for (int i = 0; i < partes; i++) { short s; if (!short.TryParse(RocolaOsTexto.Siguiente(resto, ';', out resto), NumberStyles.Integer, CultureInfo.InvariantCulture, out s)) return null; f[i] = s; }
                r.Forma = f;
            }
            return r;
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraCopias()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsCopias.Nombre,
                Que = "las copias repetidas de una cancion: con la cadena nueva, al pedir la peor suena la mejor sin que se note (rocola_copias.txt; la lista en Ctrl+F3 -> Sonido -> La biblioteca -> Copias repetidas)",
                DeFabrica = true, Sonido = true,
                Arranca = f => RocolaOsCopias.Arranca(),
                Latido = f => f.RocolaOsLatidoCopias(),
                Vivo = (f, sb) => RocolaOsCopias.Vivo(sb),
                ParaAlCerrar = r => RocolaOsCopias.Para(),
            });
        }

        // EL LATIDO: la foto de la biblioteca (al empezar, al acabar de armarse o cambiar). (2-12-2026, F3) La de cada hora ya no se rehace aqui,
        // en el hilo de la pantalla (recorrer 30 000 canciones): se le da otra vez al hilo de las copias la ultima lista, y la pasada (los
        // archivos, los grupos) la hace el de fondo; la lista solo se rehace si la biblioteca cambio, y en su turno (RocolaOs.TomaTurnoDeLista).
        private int rocolaOsCopiasCuenta = -1; private long rocolaOsCopiasFotoMs; private bool rocolaOsCopiasArmando, rocolaOsCopiasTrabajaba;
        private List<RocolaOsCopias.Pista> rocolaOsCopiasUltima;
        private int rocolaOsCopiasEnFondo;   // (la 53, Q2) 1 mientras el hilo de fondo arma la lista
        private void RocolaOsLatidoCopias()
        {
            if (!RocolaOsCopias.Va) { rocolaOsCopiasTrabajaba = false; return; }
            RocolaOsCopias.Cadena = localAuto ? 'B' : 'A';   // (la medida que vale: con el modo billar guardado, la de la B)
            if (libBuilding) { rocolaOsCopiasArmando = true; return; }
            if (Volatile.Read(ref rocolaOsCopiasEnFondo) != 0) return;   // (la 53, Q2) la lista se esta armando de fondo
            long ahora = Environment.TickCount64;
            bool cambio = !rocolaOsCopiasTrabajaba || rocolaOsCopiasArmando || searchIndex.Count != rocolaOsCopiasCuenta || rocolaOsCopiasUltima == null;
            if (!cambio)
            {
                if (ahora - rocolaOsCopiasFotoMs >= RocolaOsListasFondo.PasadaCadaMs) { rocolaOsCopiasFotoMs = ahora; RocolaOsCopias.Foto(rocolaOsCopiasUltima); }   // (la de cada 24 horas, la 53 Q5: la misma lista, sin rehacerla)
                return;
            }
            if (!RocolaOs.TomaTurnoDeLista()) return;
            rocolaOsCopiasTrabajaba = true; rocolaOsCopiasArmando = false; rocolaOsCopiasCuenta = searchIndex.Count; rocolaOsCopiasFotoMs = ahora;
            // (la 53, Q2) la pantalla solo toma la foto del indice; la lista (118 000 objetos) la arma el hilo de fondo (RocolaOs.ListasFondo.cs)
            SearchItem[] foto = searchIndex.ToArray();
            Volatile.Write(ref rocolaOsCopiasEnFondo, 1);
            RocolaOsListasFondo.Encarga("copias", delegate
            {
                try
                {
                    List<RocolaOsCopias.Pista> l = RocolaOsCopiasArma(foto);
                    Volatile.Write(ref rocolaOsCopiasUltima, l);
                    RocolaOsCopias.Foto(l);
                }
                finally { Volatile.Write(ref rocolaOsCopiasEnFondo, 0); }
            });
        }
        private static List<RocolaOsCopias.Pista> RocolaOsCopiasArma(SearchItem[] foto)
        {
            List<RocolaOsCopias.Pista> l = new List<RocolaOsCopias.Pista>();
            HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < foto.Length; i++)
            {
                SearchItem si = foto[i];
                if (si == null || si.Kind != 2 || si.TrackRef == null || si.TrackRef.Path == null) continue;
                string p = si.TrackRef.Path;
                if (p.StartsWith("spotify:", StringComparison.Ordinal) || !vistas.Add(p)) continue;
                l.Add(new RocolaOsCopias.Pista { Ruta = p, Titulo = si.TrackRef.Title, Artista = si.TrackRef.Artist });
            }
            return l;
        }

        // LA FORMA DE UNA COPIA: la energia de cada medio segundo (los dos canales), decodificada en coma flotante y sin huecos (la apertura de la
        // medida), en decimas de dB; null si no se pudo. En el hilo de las copias.
        internal static short[] RocolaOsFormaDe(string ruta, Func<bool> cancela)
        {
            IAudioSource s = RocolaOsAbreParaMedir(ruta);
            if (s == null) return null;
            try
            {
                int tasa = s.WaveFormat.SampleRate, ch = s.WaveFormat.Channels;
                if (ch != 2 || tasa < 8000) return null;
                long porTramo = (long)Math.Round(RocolaOsCopias.TramoSeg * tasa);
                List<short> l = new List<short>(1024);
                float[] b = new float[RocolaOsMideBloque];
                double e = 0; long n = 0; int vueltas = 0, k;
                while ((k = s.Read(b, 0, b.Length)) > 0)
                {
                    for (int i = 0; i + 1 < k; i += 2)
                    {
                        double x = b[i], y = b[i + 1]; e += x * x + y * y;
                        if (++n == porTramo) { l.Add(Decimas(e, n)); e = 0; n = 0; }
                    }
                    if ((++vueltas & 15) == 0 && cancela != null && cancela()) return null;
                    if (l.Count > 20000) break;   // (mas de 2 h y media: no hace falta mas)
                }
                if (n > porTramo / 2) l.Add(Decimas(e, n));
                return l.ToArray();
            }
            catch { return null; }
            finally { try { s.Dispose(); } catch { } }
        }
        internal static short Decimas(double e, long n)   // (la 55, B6: tambien la cuenta de la medida, RocolaOsFormaCuenta)
        {
            double v = n > 0 && e > 0 ? 10.0 * Math.Log10(e / (2.0 * n)) : -999.0;
            if (!(v > -99.9)) return -999;
            return (short)Math.Round(Math.Max(-99.9, Math.Min(20.0, v)) * 10.0);
        }

        // ---------------------------------------------------------------- al abrir (g462: RocolaOsCadenaNuevaAbre, en el hilo que abre)
        // ¿Esta suena desde su mejor copia? La ruta de la mejor, o null: sin copia mejor, en un disco que suena seguido, con un archivo cambiado
        // desde que se compararon, al medir (Ctrl+F3) o en la pantalla.
        private string RocolaOsCopiaAlAbrir(string path)
        {
            try
            {
                if (path == null || audioOpeningForMeasurement || RocolaOs.EnLaPantalla) return null;
                string m = RocolaOsCopias.MejorDe(path);
                if (m == null || !File.Exists(m)) return null;
                char cad = localAuto ? 'B' : 'A';
                if (RocolaOsMedidaTabla.Valida(m, cad) == null || RocolaOsMedidaTabla.Valida(path, cad) == null) return null;   // (alguno cambio: ya no vale lo comparado)
                if (RocolaOsCopiaEnDiscoSeguido(path)) return null;
                return m;
            }
            catch { return null; }
        }
        // la de antes o la de despues en la cola es su vecina del mismo disco (el disco que suena seguido: su «sin pausa» y su ganancia)
        private bool RocolaOsCopiaEnDiscoSeguido(string path)
        {
            PlayItem np = nowPlaying, antes = null, despues = null, yo = null;
            if (np != null && np.Song != null && string.Equals(np.Song.Path, path, StringComparison.Ordinal)) { yo = np; antes = sonoAntes; despues = queue.Count > 0 ? queue[0] : null; }
            else if (queue.Count > 0 && queue[0] != null && queue[0].Song != null && string.Equals(queue[0].Song.Path, path, StringComparison.Ordinal)) { yo = queue[0]; antes = np; despues = queue.Count > 1 ? queue[1] : null; }
            if (yo == null) return false;
            return (antes != null && SiguienteDelDisco(antes, yo)) || (despues != null && SiguienteDelDisco(yo, despues));
        }
        // abrir la mejor copia como se abriria ella (coma flotante y sin huecos si es MP3; si no, el lector de XP), marcada como copia
        private IAudioSource RocolaOsAbreCopia(string pedida, string copia)
        {
            IAudioSource s = null;
            try
            {
                FuenteMedida ini = CapturaFuente(copia);
                string como = "";
                if (copia.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                {
                    NoEsMp3.Rechaza(copia);
                    bool agudos = RocolaOsCadenasNuevas.Agudos && !localAuto;
                    RocolaOsFuenteFlotante f = new RocolaOsFuenteFlotante(copia, agudos, true, null, RocolaOsFichas.Valida(copia));
                    s = f;
                    s = SellaFuenteAudio(copia, ini, ComoEstereo(f));
                    s = RocolaOsSinHuecos(copia, s, out como);
                    s = SinSilencios(copia, s);
                    Interlocked.Increment(ref RocolaOsCadenasNuevas.Flotantes);
                    rocolaOsComoSeAbrio.AddOrUpdate(s, RocolaOsDescompresorFlotante.Motor + ", sin huecos: " + como + (f.ConRelleno ? ", con el relleno de huecos" : "") + (f.Reconstruido ? ", reconstruido a una sola frecuencia (traia cuadros de otra)" : "") + RocolaOsTapaTexto(f.Tapa));
                }
                else
                {
                    FileAudioSource fa = new FileAudioSource(copia);
                    s = fa;
                    s = SinSilencios(copia, SinRelleno(copia, SellaFuenteAudio(copia, ini, ComoEstereo(fa))));
                }
                rocolaOsCopiaDe.AddOrUpdate(s, copia);
                Interlocked.Increment(ref RocolaOsCopias.Sustituidas);
                RocolaOsCopias.Apunta("suena la mejor copia: " + Path.GetFileName(pedida) + " -> " + copia);
                return s;
            }
            catch (Exception ex)
            {
                if (s != null) { try { s.Dispose(); } catch { } }
                RocolaOs.Falla(RocolaOsCopias.Nombre, "abrir la mejor copia " + Path.GetFileName(copia) + " (suena la pedida)", ex);
                return null;
            }
        }
        private static readonly ConditionalWeakTable<IAudioSource, string> rocolaOsCopiaDe = new ConditionalWeakTable<IAudioSource, string>();
        // en la cadena (ArmaNueva): si el lector es la mejor copia de la que se pidio, una copia de tu cancion con la ruta de la mejor (sus medidas,
        // su ganancia); lo que se ve sigue siendo tu cancion. Si no, la misma.
        private static Track RocolaOsCopiaCancion(Track t, IAudioSource source)
        {
            string c;
            if (t == null || source == null || !rocolaOsCopiaDe.TryGetValue(source, out c) || c == null || string.Equals(c, t.Path, StringComparison.Ordinal)) return t;
            Track s = t.CopiaEtiqueta();
            s.Path = c;
            return s;
        }

    }
}
