// ROCOLA OS (encargo D de sistema-49, 4-12-2026; la decision del dueno del 3-12-2026, «La opcion 2 si me gusta»; CADENA_NUEVA_B.md, «Corregir las
// bocinas con el celular»): LO QUE JUNTA TODO. La rocola toca un barrido por la cadena B en MONO (como «Tocar las 8 bandas»: sin pasar por ninguna cadena
// ni curva, el local tal cual, con el volumen del dueno); el dueno lo graba con el celular donde se sientan los clientes; las grabaciones se leen de una
// memoria USB (solo se LEEN); de ellas sale UNA CURVA FIJA (RocolaOs.BocinasCelularCurva.cs) que va DENTRO de la curva del billar como un termino mas, con
// el mismo FIR de fase lineal. Sustituye a la afinacion de 8 bandas cuando se usa (las dos a la vez, nunca). Nada de IA y nada que mueva el volumen a media
// cancion: es un ecualizador fijo. Sin el modo billar, nada cambia (la cadena A no se toca); sin la correccion guardada o con el interruptor apagado, la
// cadena B sale BIT A BIT como antes (RocolaOsBillar2Params.Celular = null).
//
// LAS CLAVES de rocola_os.txt (la funcion «bocinas_celular», encendida de fabrica; solo las lee la cadena B):
//   bocinas_celular_curva=FECHA|LUGARES|d1;...;d41   la correccion guardada: la fecha, de cuantos lugares salio y 41 enteros en decimas de dB (de 100 Hz a
//                                                    10,16 kHz, 1/6 de octava); vacia = ninguna
//   bocinas_celular_usar=1                           el interruptor «Usar la correccion de las bocinas» (1 de fabrica; sin curva guardada no hace nada)
// «QUEDARME CON LA CORRECCION» escribe la curva y despues enciende el interruptor (si se cierra la rocola entre las dos, queda la curva sin usar: nada
// raro); NUNCA hay una escritura a medias (cada PonAjuste guarda el archivo entero de forma atomica).
// QUE PASA CON LO YA MEDIDO: la huella de la curva del billar (RocolaOsBillar2Params.Huella) lleva ahora un resumen de la correccion («;cel» y 8 cifras):
// al guardar o quitar la correccion cambia, y la medida de cada cancion con la B (rocola_medida_nueva.txt: HuellaB) deja de valer y se vuelve a pedir
// sola, como cuando el dueno cambia la afinacion de 8 bandas, el paso alto o la inclinacion; mientras no se rehace, la cancion suena con la estimacion
// de siempre para lo no medido. LO QUE SE ESTA COMPARANDO NO CUENTA para la huella (la de la medida es solo la correccion guardada).
//
// ESCUCHAR CON O SIN LA CORRECCION (RocolaOsBocinasEscucha): una herramienta que no se guarda (como «Sin ecualizador» del ecualizador del dueno). Con lo
// que suena, el dueno elige «con la correccion» o «sin ella» y el tramo B (RocolaOs.Billar2Etapa.cs) pasa de una a otra en una rampa de 0,3 s. Acaba al
// salir de la hoja, al cerrar la ventana, al guardar o quitar, a los 10 min, o con «Dejar de comparar»; al acabar la cancion que suena vuelve a lo guardado.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal sealed class RocolaOsBocinasGuardada
    {
        internal string Fecha = ""; internal int Lugares; internal double[] Curva;
        internal double MaxCorte { get { double m = 0; foreach (double c in Curva) if (c < m) m = c; return m; } }
        internal double MaxSube { get { double m = 0; foreach (double c in Curva) if (c > m) m = c; return m; } }
    }

    internal static class RocolaOsBocinasCelular
    {
        internal const string Nombre = "bocinas_celular";
        internal const string KCurva = "bocinas_celular_curva", KUsar = "bocinas_celular_usar";
        internal static readonly string[] Extensiones = { ".wav", ".m4a", ".mp3", ".ogg", ".oga", ".opus", ".flac", ".3gp", ".3ga", ".amr", ".aac", ".wma", ".mp4", ".mka", ".webm", ".caf", ".aif", ".aiff" };
        internal const int MaxArchivos = 60;
        internal const long MaxBytes = 400L * 1024 * 1024;

        internal static RocolaOsClave[] Claves()
        {
            return new[]
            {
                RocolaOsClave.Texto(KCurva, "", TextoVale, true,
                    "la correccion de las bocinas hecha con grabaciones del celular (cadena B del billar): FECHA|LUGARES|41 decimas de dB, de 100 Hz a 10 kHz; vacia = ninguna (vale desde la siguiente cancion)"),
                RocolaOsClave.SiNo(KUsar, true, true, "usar la correccion de las bocinas hecha con el celular (si hay una guardada); apagada, la cadena B sale como antes"),
            };
        }
        internal static bool TextoVale(string t) { return t != null && (t.Length == 0 || Parsea(t) != null); }
        // «2026-12-04|3|d1;...;d41» -> la correccion, o null
        internal static RocolaOsBocinasGuardada Parsea(string t)
        {
            if (string.IsNullOrEmpty(t)) return null;
            string[] p = t.Split('|');
            if (p.Length != 3 || p[0].Length < 8 || p[0].Length > 10) return null;
            int l;
            if (!int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out l) || l < 1 || l > 99) return null;
            double[] c = RocolaOsBocinasCurva.Lee(p[2]);
            if (c == null) return null;
            foreach (char ch in p[0]) if (!(char.IsDigit(ch) || ch == '-')) return null;
            return new RocolaOsBocinasGuardada { Fecha = p[0], Lugares = l, Curva = c };
        }
        internal static string Texto(string fecha, int lugares, double[] c) { return fecha + "|" + lugares.ToString(CultureInfo.InvariantCulture) + "|" + RocolaOsBocinasCurva.Texto(c); }

        // LA GUARDADA (con su fecha), tal como esta en rocola_os.txt (sin mirar el interruptor)
        internal static RocolaOsBocinasGuardada LeeGuardada() { return RocolaOs.Activo ? Parsea(RocolaOs.Ajuste(KCurva)) : null; }
        // la correccion que vale GUARDADA y ENCENDIDA (null: ninguna: la cadena B de antes)
        internal static double[] Guardada()
        {
            if (!RocolaOs.Activo || !RocolaOs.AjusteSiNo(KUsar)) return null;
            RocolaOsBocinasGuardada g = LeeGuardada();
            return g != null ? g.Curva : null;
        }
        // la que suena AHORA: la que el dueno esta oyendo en «Escuchar con o sin la correccion» (aunque no la haya guardado) o la guardada
        internal static double[] Vigente()
        {
            // (revision 51, A4) Vigente se pide al ARMAR una cancion: ahi, si la comparacion ya vencio, se acaba (la curva nunca cambia a media cancion)
            if (RocolaOsBocinasEscucha.Vencida) RocolaOsBocinasEscucha.Termina();
            if (RocolaOsBocinasEscucha.Activa)
            {
                // (revision 51, A5) «sin ella»: ninguna correccion del celular (ni la candidata ni la guardada), como el modo 2 que se oye
                if (RocolaOsBocinasEscucha.Sin) return null;
                double[] c = RocolaOsBocinasEscucha.Candidata;
                if (c != null) return c;
            }
            return Guardada();
        }

        // ---------------------------------------------------------------- GUARDAR / QUITAR
        // «QUEDARME CON LA CORRECCION»: la curva (con la fecha de hoy y los lugares) y despues el interruptor encendido. true si quedo guardada.
        internal static bool Guarda(double[] curva, int lugares)
        {
            if (!RocolaOs.Activo || curva == null || curva.Length != RocolaOsBocinasCurva.Nodos) return false;
            // (la 59) guardar una vez: la misma curva no se vuelve a escribir (ni cambia su fecha)
            if (YaGuardada(curva)) { RocolaOs.PonAjuste(KUsar, "1"); RocolaOsBocinasEscucha.Termina(); return true; }
            string t = Texto(DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), lugares, curva);
            if (!RocolaOs.PonAjuste(KCurva, t)) return false;
            RocolaOs.PonAjuste(KUsar, "1");
            RocolaOsBocinasEscucha.Termina();
            RocolaOs.Apunta(Nombre, "guardada la correccion de las bocinas: " + lugares + " lugares; baja hasta " + Min(curva).ToString("0.0", CultureInfo.InvariantCulture) + " dB y sube hasta +"
                + Max(curva).ToString("0.0", CultureInfo.InvariantCulture) + " dB; huella " + RocolaOsBocinasCurva.Huella(curva) + " (las canciones medidas con la B se vuelven a medir solas)");
            RocolaOsBillar2.Precalienta(44100);
            return true;
        }
        internal static bool YaGuardada(double[] curva)
        {
            RocolaOsBocinasGuardada g = LeeGuardada();
            return g != null && curva != null && RocolaOsBocinasCurva.Texto(g.Curva) == RocolaOsBocinasCurva.Texto(curva);
        }
        internal static void Quita()
        {
            if (!RocolaOs.Activo) return;
            RocolaOs.PonAjuste(KCurva, "");
            RocolaOsBocinasEscucha.Termina();
            RocolaOs.Apunta(Nombre, "quitada la correccion de las bocinas (la cadena B vuelve a la de antes)");
            RocolaOsBillar2.Precalienta(44100);
        }
        private static double Min(double[] c) { double m = 0; foreach (double x in c) if (x < m) m = x; return m; }
        private static double Max(double[] c) { double m = 0; foreach (double x in c) if (x > m) m = x; return m; }

        // ---------------------------------------------------------------- LEER LAS GRABACIONES DE LA MEMORIA USB (solo se LEE: nunca se escribe en ella)
        internal static volatile bool Leyendo;
        internal static string Progreso = "";                                  // lo que hace ahora, para la hoja
        internal static string Aviso = "";                                     // lo que paso al acabar (sin memoria, sin grabaciones...)
        private static readonly object cerrojo = new object();
        private static List<RocolaOsBocinasMedicion> mediciones = new List<RocolaOsBocinasMedicion>();
        private static RocolaOsBocinasResultado resultado;
        internal static RocolaOsBocinasMedicion[] Mediciones { get { lock (cerrojo) return mediciones.ToArray(); } }
        internal static RocolaOsBocinasResultado Resultado { get { lock (cerrojo) return resultado; } }
        internal static int Version;                                           // sube cada vez que hay otro resultado (la hoja se entera)

        // un hilo de fondo (nice 19: nada del sonido ni de la pantalla): busca las USB, las recorre y lee cada grabacion
        // (52, S3) suena: ¿hay musica sonando? Leer cada grabacion (hasta 200 s, decenas de MB) con musica pagada sonando provocaria limpiezas de memoria que
        // cortan el sonido: se espera a la rocola callada (como el barrido), hasta 10 min; si sigue sonando, se avisa y no se lee
        internal static void LeeLaUsb(Func<bool> suena = null)
        {
            if (Leyendo) return;
            Suena = suena;
            Leyendo = true; Progreso = "Buscando la memoria USB…"; Aviso = "";
            RocolaOs.Hilo("bocinas-celular", delegate
            {
                try { LeeLaUsbDentro(); }
                catch (Exception ex) { Aviso = "No se pudo leer: " + ex.Message; RocolaOs.Falla(Nombre, "leer las grabaciones", ex); }
                finally { Leyendo = false; Progreso = ""; }
            });
        }
        private static void LeeLaUsbDentro()
        {
            RocolaOsArchivos.BuscaUsbs();
            Stopwatch sw = Stopwatch.StartNew();
            while (RocolaOsArchivos.BuscandoUsb && sw.Elapsed.TotalSeconds < 60) Thread.Sleep(100);
            // (52, S4) si algo truena al leer o calcular, la memoria USB no se queda montada
            try { LeeRaices(RocolaOsArchivos.Usbs, true); }
            catch { try { RocolaOsArchivos.Desmonta(); } catch { } throw; }
        }
        private static volatile Func<bool> Suena;
        // true si se puede seguir (nada suena); false si sigue sonando pasados 10 min
        private static bool EsperaCallada()
        {
            Func<bool> q = Suena; if (q == null) return true;
            Stopwatch w = Stopwatch.StartNew();
            bool avisado = false;
            while (true)
            {
                bool s = false; try { s = q(); } catch { }
                if (!s) return true;
                if (w.Elapsed.TotalMinutes >= 10) return false;
                if (!avisado) { avisado = true; RocolaOs.Apunta(Nombre, "suena musica: se espera a la rocola callada para leer las grabaciones"); }
                Progreso = "Esperando a que la rocola esté callada…";
                Thread.Sleep(500);
            }
        }
        // (la 57) lo mismo, sobre las grabaciones que se subieron desde el celular (RocolaOs.BocinasCelularTelefono.cs): no hay USB que buscar ni desmontar
        internal static string CarpetaSubidas { get { return RocolaOs.Datos("rocola_bocinas_grabaciones"); } }
        internal static bool HaySubidas() { try { return Directory.Exists(CarpetaSubidas) && Directory.EnumerateFiles(CarpetaSubidas).GetEnumerator().MoveNext(); } catch { return false; } }
        internal static void LeeLasSubidas(Func<bool> suena = null)
        {
            if (Leyendo) return;
            Suena = suena;
            Leyendo = true; Progreso = "Leyendo las grabaciones que subiste…"; Aviso = "";
            RocolaOs.Hilo("bocinas-celular", delegate
            {
                try
                {
                    string c = CarpetaSubidas;
                    if (!HaySubidas()) { Aviso = "Todavía no subiste ninguna grabación desde el celular."; Termina(false); return; }
                    LeeRaices(new[] { new RocolaOsRaiz { Nombre = "el celular", Ruta = c, Clave = c } }, false);
                }
                catch (Exception ex) { Aviso = "No se pudo leer: " + ex.Message; RocolaOs.Falla(Nombre, "leer las grabaciones subidas", ex); }
                finally { Leyendo = false; Progreso = ""; }
            });
        }
        internal static void BorraSubidas()
        {
            try { string c = CarpetaSubidas; if (Directory.Exists(c)) foreach (string a in Directory.GetFiles(c)) try { File.Delete(a); } catch { } } catch { }
        }
        // (las pruebas de la orden, que corren en un inicializador y no pueden tener hilos) lo mismo, sin hilos y sobre unas carpetas dadas
        internal static void LeeCarpetas(params string[] carpetas)
        {
            List<RocolaOsRaiz> l = new List<RocolaOsRaiz>();
            foreach (string c in carpetas) { string r = Path.GetFullPath(c); l.Add(new RocolaOsRaiz { Nombre = "USB " + Path.GetFileName(r.TrimEnd('/')), Ruta = r, Clave = r }); }
            Leyendo = true; Aviso = "";
            try { LeeRaices(l.ToArray(), false); } finally { Leyendo = false; Progreso = ""; }
        }
        private static void LeeRaices(RocolaOsRaiz[] usbs, bool desmonta)
        {
            if (usbs.Length == 0) { Aviso = "No encontré ninguna memoria USB. Conecta la memoria con las grabaciones del celular y vuelve a tocar el botón."; Termina(desmonta); return; }
            List<KeyValuePair<RocolaOsRaiz, string>> archivos = new List<KeyValuePair<RocolaOsRaiz, string>>();
            foreach (RocolaOsRaiz r in usbs) Busca(r, r.Ruta, 0, archivos);
            if (archivos.Count == 0) { Aviso = "En la memoria USB no hay grabaciones (busco WAV, M4A, MP3, OGG, FLAC, 3GP, AMR…). Copia las que hiciste con el celular y vuelve a tocar el botón."; Termina(desmonta); return; }
            // las mas nuevas primero (si hay mas archivos que MaxArchivos, que no se queden fuera las grabaciones recientes) y luego por nombre
            archivos.Sort((a, b) => Fecha(b.Value).CompareTo(Fecha(a.Value)));
            if (archivos.Count > MaxArchivos) archivos.RemoveRange(MaxArchivos, archivos.Count - MaxArchivos);
            archivos.Sort((a, b) => string.CompareOrdinal(a.Value, b.Value));
            List<RocolaOsBocinasMedicion> hechas = new List<RocolaOsBocinasMedicion>();
            RocolaOs.Apunta(Nombre, "leyendo " + archivos.Count + " grabaciones de la memoria USB (solo se leen)");
            List<DateTime> cuando = new List<DateTime>();
            for (int i = 0; i < archivos.Count; i++)
            {
                if (!EsperaCallada()) { Aviso = "Sigue sonando música: vuelve a tocar el botón con la rocola callada."; Termina(desmonta); return; }
                string ruta = archivos[i].Value, nombre = Path.GetFileName(ruta);
                Progreso = "Leyendo la grabación " + (i + 1) + " de " + archivos.Count + ": " + nombre;
                RocolaOsBocinasMedicion m;
                string error;
                long tam = 0; try { tam = new FileInfo(ruta).Length; } catch { }
                if (tam > MaxBytes) { m = new RocolaOsBocinasMedicion { Nombre = nombre }; m.Problemas.Add("Este archivo es demasiado grande para ser una grabación del barrido."); }
                else
                {
                    float[] x = RocolaOsBocinasMide.Lee(ruta, out error);
                    if (x == null) { m = new RocolaOsBocinasMedicion { Nombre = nombre }; m.Problemas.Add(error ?? "No pude leer este archivo."); }
                    else { Progreso = "Midiendo la grabación " + (i + 1) + " de " + archivos.Count + ": " + nombre; m = RocolaOsBocinasMide.Analiza(x, nombre); }
                }
                RocolaOs.Apunta(Nombre, "«" + nombre + "»: " + (m.Ok ? "sirve" : "NO sirve") + " — " + m.Resumen
                    + (m.Db != null ? " (dura " + m.DuraS.ToString("0", CultureInfo.InvariantCulture) + " s; pasadas a " + m.DiferenciaRms.ToString("0.0", CultureInfo.InvariantCulture) + " dB; ruido " + (double.IsNaN(m.RuidoDbfs) ? "?" : m.RuidoDbfs.ToString("0", CultureInfo.InvariantCulture)) + " dBFS)" : ""));
                hechas.Add(m); cuando.Add(Fecha(ruta));
                lock (cerrojo) { mediciones = new List<RocolaOsBocinasMedicion>(hechas); }
                Interlocked.Increment(ref Version);
            }
            // (la 59) no mezclar medidas de otro dia: de las que SIRVEN, solo cuentan las de las 12 horas anteriores a la mas nueva (una cancion mas nueva no aparta nada)
            DateTime nueva = DateTime.MinValue;
            for (int i = 0; i < hechas.Count; i++) if (hechas[i].Ok && cuando[i] > nueva) nueva = cuando[i];
            int viejas = 0;
            for (int i = 0; i < hechas.Count; i++)
                if (hechas[i].Ok && (nueva - cuando[i]).TotalHours > HorasMismaMedida) { hechas[i].Ok = false; hechas[i].Problemas.Add("Es de otro día: hay otra grabación buena más nueva y no se mezclan."); viejas++; }
            if (viejas > 0)
            {
                Aviso = "Aparté " + viejas + (viejas == 1 ? " grabación vieja" : " grabaciones viejas") + " (de otro día): solo cuentan las nuevas."; RocolaOs.Apunta(Nombre, Aviso);
                lock (cerrojo) { mediciones = new List<RocolaOsBocinasMedicion>(hechas); }
            }
            Progreso = "Sacando la curva…";
            RocolaOsBocinasResultado res = RocolaOsBocinasCurva.Calcula(hechas, RocolaOsBillar2.ParamsDeAjustes(2).Inclinacion);
            lock (cerrojo) { resultado = res; }
            RocolaOsBocinasEscucha.Candidata = res != null ? res.Guardar : null;
            if (res == null) Aviso = "Ninguna de las grabaciones sirve. Mira el motivo de cada una y vuelve a grabar.";
            else
            {
                RocolaOs.Apunta(Nombre, "curva sacada de " + res.Lugares + " lugares: recorta hasta " + res.MaxCorte.ToString("0.0", CultureInfo.InvariantCulture) + " dB y sube hasta +" + res.MaxSube.ToString("0.0", CultureInfo.InvariantCulture)
                    + " dB; huella " + RocolaOsBocinasCurva.Huella(res.Guardar) + " (aun sin guardar)");
            }
            Interlocked.Increment(ref Version);
            Termina(desmonta);
        }
        internal const double HorasMismaMedida = 12.0;
        private static DateTime Fecha(string ruta) { try { return File.GetLastWriteTimeUtc(ruta); } catch { return DateTime.MinValue; } }
        private static void Termina(bool desmonta) { if (desmonta) RocolaOsArchivos.Desmonta(); Interlocked.Increment(ref Version); }

        // los archivos de sonido de una memoria (hasta 4 carpetas de hondo; sin enlaces, sin carpetas ocultas ni la Papelera)
        internal static void Busca(RocolaOsRaiz raiz, string dir, int hondo, List<KeyValuePair<RocolaOsRaiz, string>> l)
        {
            if (hondo > 4 || l.Count >= MaxArchivos * 2) return;
            IEnumerable<string> es;
            try { es = Directory.EnumerateFileSystemEntries(dir); } catch { return; }
            foreach (string e in es)
            {
                try
                {
                    string nombre = Path.GetFileName(e);
                    if (nombre.StartsWith(".", StringComparison.Ordinal)) continue;
                    FileSystemInfo i = new FileInfo(e);
                    bool esDir = (i.Attributes & FileAttributes.Directory) != 0;
                    if (esDir) i = new DirectoryInfo(e);
                    if (i.LinkTarget != null) continue;
                    if (esDir)
                    {
                        if (string.Equals(nombre, "System Volume Information", StringComparison.OrdinalIgnoreCase) || nombre.StartsWith("$RECYCLE", StringComparison.OrdinalIgnoreCase) || string.Equals(nombre, "RECYCLER", StringComparison.OrdinalIgnoreCase)) continue;
                        Busca(raiz, e, hondo + 1, l);
                    }
                    else if (Array.IndexOf(Extensiones, Path.GetExtension(nombre).ToLowerInvariant()) >= 0 && RocolaOsArchivos.Dentro(raiz.Ruta, e)) l.Add(new KeyValuePair<RocolaOsRaiz, string>(raiz, e));
                }
                catch { }
            }
        }

        // lo que dice cada grabacion, para la hoja
        internal static string[] Renglones()
        {
            List<string> l = new List<string>();
            foreach (RocolaOsBocinasMedicion m in Mediciones) l.Add((m.Ok ? "Sirve: " : "No sirve: ") + m.Nombre + (m.Ok ? (m.Avisos.Count > 0 ? " (" + string.Join("; ", m.Avisos) + ")" : "") : " — " + (m.Problemas.Count > 0 ? m.Problemas[0] : "")));
            return l.ToArray();
        }

        // para las pruebas y para quitar lo de una lectura
        internal static void Olvida()
        {
            lock (cerrojo) { mediciones = new List<RocolaOsBocinasMedicion>(); resultado = null; }
            RocolaOsBocinasEscucha.Candidata = null;
            Interlocked.Increment(ref Version);
        }
        internal static void PonResultado(List<RocolaOsBocinasMedicion> m, RocolaOsBocinasResultado r)
        {
            lock (cerrojo) { mediciones = m; resultado = r; }
            RocolaOsBocinasEscucha.Candidata = r != null ? r.Guardar : null;
            Interlocked.Increment(ref Version);
        }
    }

    // ESCUCHAR CON O SIN LA CORRECCION (arriba): el objetivo que sigue el tramo B de lo que suena
    internal static class RocolaOsBocinasEscucha
    {
        internal static volatile double[] Candidata;                   // la ultima que salio de las grabaciones (aun sin guardar)
        internal static volatile RocolaOsBillar2Diseno Objetivo;       // null: nadie compara y el tramo B no hace nada de esto
        internal static bool Sin;                                      // lo que se oye: sin la correccion
        private static long desde;
        private static int version;
        private static volatile bool activa;
        internal static bool Activa
        {
            get { return activa; }
        }
        // (10 min: nadie se olvida comparando) NO se acaba solo con algo sonando: la comparacion se acaba al armar la siguiente cancion (Vigente)
        internal static bool Vencida { get { return activa && Stopwatch.GetTimestamp() - desde > 10L * 60 * Stopwatch.Frequency; } }
        // EL DUENO ELIGE «con la correccion» (sin = false) o «sin ella»: las canciones que empiezan desde ahora arman con la candidata, y la que suena pasa
        // en una rampa al diseno elegido (los dos se arman de fondo: cuestan unos milisegundos y no deben hacerse en el hilo del sonido)
        internal static void Pide(bool sin)
        {
            if (!RocolaOs.Activo || Candidata == null) return;
            Sin = sin; desde = Stopwatch.GetTimestamp(); activa = true;
            int v = Interlocked.Increment(ref version);
            RocolaOs.Hilo("bocinas-escucha", delegate
            {
                try
                {
                    RocolaOsBillar2Params con = RocolaOsBillar2.ParamsDeAjustes(3), sinp = RocolaOsBillar2.ParamsDeAjustes(2);
                    con.NocheHz = Form1.NocheCorteHz(); sinp.NocheHz = con.NocheHz;
                    RocolaOsBillar2Diseno dc = RocolaOsBillar2Diseno.Para(44100, con), ds = RocolaOsBillar2Diseno.Para(44100, sinp);
                    if (v == Volatile.Read(ref version) && activa) { Objetivo = sin ? ds : dc; RocolaOs.Apunta(RocolaOsBocinasCelular.Nombre, "se oye " + (sin ? "SIN" : "CON") + " la correccion (comparando; no se guarda)"); }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsBocinasCelular.Nombre, "armar los disenos para comparar", ex); }
            });
        }
        // SE ACABO LA COMPARACION: lo que suena vuelve a lo guardado (en la rampa de siempre) y a los segundos el objetivo se quita
        internal static void Termina()
        {
            bool estaba = activa;
            activa = false; Sin = false;
            int v = Interlocked.Increment(ref version);
            if (!estaba && Objetivo == null) return;
            RocolaOs.Hilo("bocinas-escucha-fin", delegate
            {
                try
                {
                    RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes(0); p.NocheHz = Form1.NocheCorteHz();
                    RocolaOsBillar2Diseno d = RocolaOsBillar2Diseno.Para(44100, p);
                    if (v == Volatile.Read(ref version)) Objetivo = d;
                    Thread.Sleep(8000);
                    if (v == Volatile.Read(ref version)) Objetivo = null;
                }
                catch (Exception ex) { Objetivo = null; RocolaOs.Falla(RocolaOsBocinasCelular.Nombre, "volver a lo guardado", ex); }
            });
        }
        // (las pruebas) todo de golpe, sin hilos
        internal static void Reinicia() { activa = false; Sin = false; Objetivo = null; Candidata = null; Interlocked.Increment(ref version); }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraBocinasCelular()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsBocinasCelular.Nombre,
                Que = "corregir las bocinas con una grabacion del celular (la cadena B del billar; CADENA_NUEVA_B.md): una curva fija de 100 Hz a 10 kHz",
                DeFabrica = true,
                Claves = RocolaOsBocinasCelular.Claves(),
                AlCerrar = (f, r) => { f.RocolaOsBocinasPara(); RocolaOsBocinasEscucha.Termina(); },
                Vivo = (f, sb) =>
                {
                    RocolaOsBocinasGuardada g = RocolaOsBocinasCelular.LeeGuardada();
                    sb.Append(RocolaOsBocinasCelular.Nombre).Append(g == null ? "=sin_correccion" : "=" + (RocolaOs.AjusteSiNo(RocolaOsBocinasCelular.KUsar) ? "en_uso" : "guardada_apagada") + " fecha=" + g.Fecha + " lugares=" + g.Lugares).Append('\n');
                },
            });
        }

        // ---------------------------------------------------------------- EL BARRIDO, por la salida de la rocola (la rocola callada; no pasa por ninguna cadena)
        private RocolaOsBocinasSenalSuena rocolaOsBocinasSenal;
        private SalidaNuevaPruebaSonido rocolaOsBocinasPorLaNueva;
        private bool rocolaOsBocinasSeCorto;   // (la 59) el ultimo barrido lo corto una cancion: se dice, para que no se suba esa grabacion como buena
        // TOCAR EL BARRIDO: lo que dice la hoja ("" si empezo)
        internal string RocolaOsBocinasToca()
        {
            if (nowPlaying != null || videoOn) return "Hay música sonando: la medida es con la rocola callada.";
            ParaPruebaBocinas(); RocolaOsBillar2ParaBandas(); RocolaOsBocinasPara();
            rocolaOsBocinasSeCorto = false;
            RocolaOsBocinasSenalSuena p = new RocolaOsBocinasSenalSuena();
            if (SalidaNueva.Va && SalidaNueva.Abierta)
            {
                SalidaNuevaPruebaSonido n = SalidaNueva.EmpiezaPrueba(p, "bocinas: el barrido para grabar con el celular", 1f, true);
                if (n != null)
                {
                    rocolaOsBocinasPorLaNueva = n; rocolaOsBocinasSenal = p;
                    RocolaOs.Apunta(RocolaOsBocinasCelular.Nombre, "suena el barrido de " + RocolaOsBocinasSenal.Total.ToString("0.0", CultureInfo.InvariantCulture) + " s en mono (por la salida nueva, con el volumen del dueno; pico " + (20 * Math.Log10(RocolaOsBocinasSenal.Pico)).ToString("0.0", CultureInfo.InvariantCulture) + " dBFS)");
                    return "";
                }
                if (SalidaNueva.Exclusiva != null) return "La salida está ocupada con otra prueba: espera a que acabe.";
            }
            IWavePlayer w = null;
            try
            {
                w = CreaWaveOut();
                w.Init(new NAudio.Wave.SampleProviders.SampleToWaveProvider16(p));
                pruebaSalida = w; rocolaOsBocinasSenal = p;
                w.PlaybackStopped += PruebaAcabo;
                w.Play();
                RocolaOs.Apunta(RocolaOsBocinasCelular.Nombre, "suena el barrido en mono para grabar con el celular");
                return "";
            }
            catch (Exception ex)
            {
                if (w != null) { try { w.PlaybackStopped -= PruebaAcabo; } catch { } try { w.Dispose(); } catch { } }
                pruebaSalida = null; rocolaOsBocinasSenal = null;
                RocolaOs.Falla(RocolaOsBocinasCelular.Nombre, "tocar el barrido", ex);
                return "No se pudo abrir la salida de sonido: " + MotivoFallo(ex) + ".";
            }
        }
        // los segundos del barrido que ya se oyeron (-1: no suena)
        internal double RocolaOsBocinasSegundos()
        {
            RocolaOsBocinasSenalSuena p = rocolaOsBocinasSenal; SalidaNuevaPruebaSonido n = rocolaOsBocinasPorLaNueva;
            if (p == null) return -1;
            if (n != null)
            {
                if (!n.Sonando) { if (n.Cortada) rocolaOsBocinasSeCorto = true; RocolaOsBocinasPara(); return -1; }   // (acabo o se corto porque empezo algo pedido)
                return n.SegundosOidos;
            }
            if (pruebaSalida == null) { rocolaOsBocinasSenal = null; return -1; }
            return Math.Max(0.0, p.Segundos - (latenciaAbiertaMs > 0 ? latenciaAbiertaMs : 1000) / 1000.0);
        }
        internal void RocolaOsBocinasPara()
        {
            SalidaNuevaPruebaSonido n = rocolaOsBocinasPorLaNueva;
            bool era = rocolaOsBocinasSenal != null;
            rocolaOsBocinasPorLaNueva = null;
            if (n != null && n.Sonando) n.Para();
            if (n == null && rocolaOsBocinasSenal != null && pruebaSalida != null) ParaPruebaBocinas();
            rocolaOsBocinasSenal = null;
            if (era) RocolaOs.Apunta(RocolaOsBocinasCelular.Nombre, "el barrido ya no suena");
        }
    }
}
