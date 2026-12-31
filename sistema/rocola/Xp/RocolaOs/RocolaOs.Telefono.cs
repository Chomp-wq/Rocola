// ROCOLA OS (sistema-49, encargo TE, 4-12-2026; peticion del dueno del 4-12-2026: «en configuracion pon un apartado que diga telefono, ahi apareceran un QR...» y
// su aclaracion, la maqueta OBRA_49/maquetas/telefono/ aprobada): EL TELEFONO DEL DUENO. Esta es la parte de DATOS: los telefonos enlazados, sus llaves, el QR de
// enlace de un solo uso y el tope de intentos. El servidor esta en RocolaOs.TelefonoServidor.cs, la pagina en RocolaOs.TelefonoPagina.cs, lo de sacar la bitacora y
// el diagnostico en RocolaOs.TelefonoMas.cs y la seccion de Ctrl+F3 en RocolaOs.UnicaTelefono.cs. El interruptor «Musica desde la app de Spotify» es de
// RocolaOs.MusicaCasa.cs (contrato comun con el encargo TS).
//
// LA LLAVE (LEEME de la maqueta, §3): 32 bytes al azar por telefono, en base64url (43 caracteres). El QR lleva una llave PROVISIONAL de un SOLO USO que dura 10 minutos;
// al enlazar, el telefono recibe de vuelta su llave DEFINITIVA y la guarda en la direccion del icono (/t/<llave>/). La rocola guarda SOLO el SHA-256 de cada llave (no la
// llave: leer el archivo no da el acceso) en rocola_telefonos_llave.txt de los datos, con permisos 0600 (el nombre lleva «llave»: RocolaOsArchivos.EsLlave lo
// reconoce, asi que NUNCA sale en la memoria USB, ni en el .zip de la bitacora, ni se ensena en el gestor de archivos). La comparacion es en tiempo constante; sin llave
// buena, 401 y nada mas; diez fallos de una misma direccion cierran la puerta un minuto. NUNCA una llave en una bitacora, en la pantalla ni en la linea de ordenes: lo que un
// telefono hace se apunta con su NOMBRE.
// Hasta 5 telefonos (decision del dueno). Volver a enlazar con el MISMO nombre reemplaza el enlace de ese telefono (si cambia la direccion de la rocola, el QR nuevo la lleva).
// Sin ROCOLA_OS, nada de esto existe (la funcion «telefono» es de Rocola OS).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTelefono()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsTelefono.Nombre,
                Que = "el telefono del dueno: un QR en Ctrl+F3 -> Telefono enlaza un telefono para siempre con una pagina de la rocola en la red del bar (musica desde la app de Spotify, volumen, modo noche, sacar la bitacora)",
                DeFabrica = true,
                // (la 55, TF) F12: pedir la musica desde el telefono (buscar, poner con un credito que se crea y se gasta al instante, mover, saltar, regresar y quitar); APAGADO de fabrica hasta que el dueno apruebe las capturas
                Claves = new RocolaOsClave[] {
                    RocolaOsClave.SiNo(RocolaOsTelefonoPedir.Clave, true, true, "pedir la musica desde la pagina del telefono: buscar y poner canciones (se crea un credito y se gasta al instante), mover, saltar, regresar y quitar de la fila"),
                    // (la 55, claude/55-telefono) F35, B29, T1 y T2: ENCENDIDAS de fabrica (FAB2, decision del 16-12-2026); con las cuatro en 0 la pagina sale igual byte a byte
                    RocolaOsClave.SiNo(RocolaOsAnuncioBar.Clave, true, true, "F35: los anuncios del bar desde el telefono del dueno (un aviso con etiqueta y borde dorado en la atraccion y arriba en el reposo con musica)"),
                    RocolaOsClave.SiNo(RocolaOsAlgoPaso.Clave, true, true, "B29: el boton «Algo pasó» del telefono (guarda lo de esos minutos en rocola_algo_paso/ y, con «Sonó mal», los ultimos 20 s de sonido; el anillo de 20 s solo existe con esto encendido)"),
                    RocolaOsClave.SiNo(RocolaOsSonoMal.Clave, true, true, "la 59: con «Sonó mal» se apunta en palabras sencillas la canción, lo más fuerte, lo que recortó la rocola y la protección, y el dueño puede oír la grabación en su celular (0 = como antes)"),
                    RocolaOsClave.SiNo(RocolaOsSonoMal.ClaveLista, false, true, "la 59: en «¿Qué pasó?» el dueño ve y oye las últimas 5 veces que se apuntó «Sonó mal», también las del encargado (APAGADA: falta que el dueño vea las fotos)"),
                    RocolaOsClave.SiNo(RocolaOsTelSeguro.Clave, true, true, "T1: la llave del telefono ya no viaja por el WiFi (el QR la lleva despues del «#», cada orden va firmada con un numero de un solo uso); los ya enlazados siguen como antes hasta que se enlacen otra vez"),
                    RocolaOsClave.SiNo(RocolaOsQrRocola.Clave, true, true, "la 65: el celular del dueno saca en la pantalla de la rocola el QR para enlazarse otra vez o enlazar otro (sin teclado); 0 = como antes"),
                    RocolaOsClave.SiNo(RocolaOsTelSeguro.ClaveRoles, true, true, "T2: telefonos de encargado (solo poner canciones, la fila y «Algo pasó»; la rocola lo comprueba en cada orden) y el dueno puede agregarlos desde su telefono con un QR de un solo uso"),
                },
                Arranca = f => RocolaOsTelefono.Arranca(),
                Latido = f => { RocolaOsTelefonoServidor.Late(f); RocolaOsAlgoPaso.Late(f); f.RocolaOsGemeloLate(Environment.TickCount64); },   // (la 55, B29: el anillo de 20 s se reserva o se suelta con la clave algo_paso)
                Vivo = (f, sb) => RocolaOsTelefono.RenglonesVivos(sb),
                ParaAlCerrar = razon => RocolaOsTelefonoServidor.Para(),
            });
        }
    }

    internal sealed class RocolaOsTelefonoEnlazado
    {
        internal string Hash = "", Nombre = "";
        internal long Creado, Ultima;   // segundos Unix
        internal bool SinNombre;        // (la 65, K-4; no se guarda) no escribio ninguno: «Teléfono 1» se lo puso la rocola
        // (la 55, T1 y T2) la quinta columna del archivo, SOLO si no esta vacia (con todo de fabrica el archivo sigue con 4 columnas): «s» enlazado de la forma segura
        // (la llave en el fragmento, ordenes firmadas; ya no entra por /t/<llave>/), «e» encargado (solo el Inicio; la rocola lo comprueba en cada orden)
        internal string Banderas = "";
        internal bool Seguro { get { return Banderas.IndexOf('s') >= 0; } }
        internal bool Encargado { get { return Banderas.IndexOf('e') >= 0; } }
        internal static string LimpiaBanderas(string b) { return (b != null && b.IndexOf('s') >= 0 ? "s" : "") + (b != null && b.IndexOf('e') >= 0 ? "e" : ""); }
    }

    internal static class RocolaOsTelefono
    {
        internal const string Nombre = "telefono", ArchivoLlaves = "rocola_telefonos_llave.txt";
        internal const int Maximo = 5, ProvisionalSeg = 600, PuertoDeFabrica = 8741, FallosMax = 10, FallosSeg = 60;
        private static readonly object cerrojo = new object();
        private static List<RocolaOsTelefonoEnlazado> lista;           // los enlazados (cargada al primer uso)
        private static byte[] provisionalHash;                          // la provisional vigente (su hash, que es lo que se compara) y cuando caduca
        private static string provisionalPlana;                         // (la misma, tal cual, SOLO en memoria: es lo que lleva el QR que se esta viendo)
        private static long provisionalHasta;                           // Environment.TickCount64
        private static bool yaHuboQr;                                   // desde que arranco el programa
        // (la 55, T1 y T2) de la provisional vigente: si es de la forma segura (la llave va en el fragmento del QR), y si la pidio el telefono de un dueno para un
        // encargado (quien la pidio, el nombre que le puso; el tipo es encargado). Las de Ctrl+F3 toman el tipo que se elige alli en el momento de enlazar.
        private static bool provSegura; private static string provPide, provNombre;
        // (la 65) la que se pide desde el celular del dueno y sale en la pantalla: SIEMPRE de dueno, 3 minutos; si es «este celular», el hash del que reemplaza
        internal const int PantallaSeg = 180;
        private static bool provDueno; private static string provReemplaza;
        private static byte[] enlazadaPantalla; private static string enlazadaNombre;   // la ultima de la pantalla que se uso y con que nombre quedo
        private static long guardadoUltima;

        // ================================================================== el entorno (para las pruebas)
        private static string Env(string n) { try { string v = Environment.GetEnvironmentVariable(n); return string.IsNullOrWhiteSpace(v) ? null : v.Trim(); } catch { return null; } }
        internal static int Puerto
        {
            get { string e = Env("ROCOLA_TELEFONO_PUERTO"); int p; return e != null && int.TryParse(e, NumberStyles.None, CultureInfo.InvariantCulture, out p) && p >= 1024 && p <= 65535 ? p : PuertoDeFabrica; }
        }
        // las pruebas hablan desde 127.0.0.1 (con curl): sin esta variable la red de la rocola solo deja pasar a las redes privadas
        internal static bool Prueba { get { return Env("ROCOLA_TELEFONO_PRUEBA") == "1"; } }
        internal static string ArchivoRuta { get { return RocolaOs.Datos(ArchivoLlaves); } }

        internal static void Arranca()
        {
            try { Carga(); } catch (Exception ex) { RocolaOs.Falla(Nombre, "leer los telefonos enlazados", ex); }
            int n; lock (cerrojo) n = lista.Count;
            RocolaOs.Apunta(Nombre, "la funcion arranca: " + n + " telefono(s) enlazado(s); puerto " + Puerto + " (solo escucha con un telefono enlazado o un QR a la vista)");
        }
        internal static void RenglonesVivos(StringBuilder sb)
        {
            // (la rocola vista desde casa: cuantos telefonos y si el modo esta encendido; nunca llaves ni nombres)
            int n; lock (cerrojo) { if (lista == null) return; n = lista.Count; }
            sb.Append("telefonos=").Append(n.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("musica_casa=").Append(RocolaOsMusicaCasa.Encendida ? 1 : 0).Append('\n');
            sb.Append("telefono_fotos=").Append(System.Threading.Interlocked.Read(ref RocolaOsTelefonoServidor.Armadas).ToString(CultureInfo.InvariantCulture)).Append('\n');   // (la 53, Q6) cuantas veces se armo la foto del estado
        }

        // ================================================================== los telefonos enlazados (solo el hash de su llave)
        private static void Carga()
        {
            lock (cerrojo)
            {
                if (lista != null && (!leidaMal || Environment.TickCount64 < releeMs)) return;
                List<RocolaOsTelefonoEnlazado> l = new List<RocolaOsTelefonoEnlazado>();
                try
                {
                    string f = ArchivoRuta;
                    if (File.Exists(f))
                        foreach (string r in File.ReadAllLines(f))
                        {
                            string[] c = r.Split('\t');
                            if (c.Length < 4 || c[0].Length != 64) continue;
                            long cr, ul; long.TryParse(c[2], NumberStyles.None, CultureInfo.InvariantCulture, out cr); long.TryParse(c[3], NumberStyles.None, CultureInfo.InvariantCulture, out ul);
                            if (l.Count < 2 * Maximo) l.Add(new RocolaOsTelefonoEnlazado { Hash = c[0], Nombre = LimpiaNombre(c[1]), Creado = cr, Ultima = ul, Banderas = c.Length >= 5 ? RocolaOsTelefonoEnlazado.LimpiaBanderas(c[4]) : "" });
                        }
                }
                catch (Exception ex)
                {
                    // (la 65) la lectura fallo (el disco, la memoria): la lista vacia no es «ningun telefono». Se vuelve a leer a los 2 s; antes quedaban todos fuera hasta
                    // reabrir, y al enlazar uno nuevo se guardaba solo ese: los demas se perdian
                    RocolaOs.Falla(Nombre, "leer " + ArchivoLlaves, ex);
                    if (!leidaMal) malDesdeMs = Environment.TickCount64;
                    leidaMal = true; releeMs = Environment.TickCount64 + 2000;
                    if (lista == null) lista = new List<RocolaOsTelefonoEnlazado>();
                    return;
                }
                // (los enlazados mientras no se podia leer) con el mismo nombre reemplaza, como al enlazar. (la 65, K-4) Pero el «Teléfono 1» que puso la rocola no es
                // el de antes, y un encargado no quita a un dueño: toman otro nombre. Si con el nuevo son mas de 5, se quedan todos (ya no se enlaza otro hasta quitar)
                if (leidaMal && lista != null)
                    foreach (RocolaOsTelefonoEnlazado t in lista)
                    {
                        if (l.Exists(x => x.Hash != t.Hash && string.Equals(x.Nombre, t.Nombre, StringComparison.OrdinalIgnoreCase) && (t.SinNombre || (t.Encargado && !x.Encargado)))) t.Nombre = NombreLibre(l);
                        l.RemoveAll(x => x.Hash == t.Hash || string.Equals(x.Nombre, t.Nombre, StringComparison.OrdinalIgnoreCase)); l.Add(t);
                    }
                bool nuevos = leidaMal && lista != null && lista.Count > 0;
                leidaMal = false; lista = l;
                if (nuevos) Guarda();
            }
        }
        private static bool leidaMal; private static long releeMs, malDesdeMs;   // (con el cerrojo)
        // (con el cerrojo puesto) solo se copia la lista a un texto con su numero; la escritura va FUERA (Vuelca), con su propio cerrojo
        private static string textoPendiente; private static long seqPendiente, seqEscrita;
        private static readonly object cerrojoEscritura = new object();
        private static void Guarda()
        {
            StringBuilder sb = new StringBuilder();
            foreach (RocolaOsTelefonoEnlazado t in lista)
                sb.Append(t.Hash).Append('\t').Append(t.Nombre).Append('\t').Append(t.Creado.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(t.Ultima.ToString(CultureInfo.InvariantCulture)).Append(t.Banderas.Length > 0 ? "\t" + t.Banderas : "").Append('\n');
            textoPendiente = sb.ToString(); seqPendiente++;
        }
        // (SIN el cerrojo de la lista) escribe la ultima foto marcada: atomico y con permisos 0600 desde que nace; si dos se cruzan gana la ultima
        private static void Vuelca()
        {
            lock (cerrojoEscritura)
            {
                string texto; long seq;
                lock (cerrojo)
                {
                    // (sin haber leido los de antes no se guarda nada encima: se junta todo en cuanto se pueda leer; si en un minuto no hay manera, se aparta y se sigue)
                    if (leidaMal) { releeMs = 0; Carga(); }
                    if (leidaMal)
                    {
                        if (Environment.TickCount64 - malDesdeMs < 60000) return;
                        try { File.Move(ArchivoRuta, ArchivoRuta + ".no-se-lee", true); } catch { return; }
                        leidaMal = false;
                    }
                    texto = textoPendiente; seq = seqPendiente;
                }
                if (texto == null || seq <= seqEscrita) return;
                try
                {
                    string f = ArchivoRuta, tmp = f + ".n";
                    Directory.CreateDirectory(Path.GetDirectoryName(f));
                    using (FileStream fs = new FileStream(tmp, new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
                    {
                        byte[] b = new UTF8Encoding(false).GetBytes(texto);
                        fs.Write(b, 0, b.Length); fs.Flush(true);
                    }
                    RocolaOsArchivos.Permisos(tmp, true);
                    File.Move(tmp, f, true);
                    seqEscrita = seq;
                    lock (cerrojo) guardadoUltima = Environment.TickCount64;
                }
                catch (Exception ex) { RocolaOs.Falla(Nombre, "guardar " + ArchivoLlaves, ex); }
            }
        }
        internal static RocolaOsTelefonoEnlazado[] Lista()
        {
            Carga();
            lock (cerrojo) return lista.ConvertAll(t => new RocolaOsTelefonoEnlazado { Hash = t.Hash, Nombre = t.Nombre, Creado = t.Creado, Ultima = t.Ultima, Banderas = t.Banderas }).ToArray();
        }
        internal static int Cuantos { get { Carga(); lock (cerrojo) return lista.Count; } }
        internal static void RelecturaParaPrueba() { lock (cerrojo) { lista = null; leidaMal = false; } }   // (--prueba-telefono: vuelve a leer el archivo)

        internal static string LimpiaNombre(string s)
        {
            if (s == null) return "";
            StringBuilder b = new StringBuilder();
            foreach (char c in s)
            {
                if (b.Length >= 24) break;
                if (c < ' ' || c == '\u007f' || c == '\t' || c == '<' || c == '>' || c == '"' || c == '\\' || c == (char)0x2028 || c == (char)0x2029) continue;
                b.Append(c);
            }
            return b.ToString().Trim();
        }
        // el nombre de un telefono nuevo si no escribio ninguno: «Telefono 1», «Telefono 2»...
        private static string NombreLibre(List<RocolaOsTelefonoEnlazado> en)
        {
            for (int i = 1; i <= 2 * Maximo + 1; i++)
            {
                string n = "Teléfono " + i.ToString(CultureInfo.InvariantCulture);
                if (!en.Exists(t => string.Equals(t.Nombre, n, StringComparison.OrdinalIgnoreCase))) return n;
            }
            return "Teléfono";
        }

        // ================================================================== las llaves
        internal static string LlaveNueva()
        {
            byte[] b = RandomNumberGenerator.GetBytes(32);
            return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        internal static bool FormaDeLlave(string k)
        {
            if (k == null || k.Length != 43) return false;
            foreach (char c in k) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')) return false;
            return true;
        }
        internal static byte[] Hash(string llave) { return SHA256.HashData(Encoding.ASCII.GetBytes(llave)); }
        internal static string Hex(byte[] h) { return Convert.ToHexString(h).ToLowerInvariant(); }

        // ¿es la llave de un telefono enlazado? En tiempo constante (se comparan TODOS los hashes, sin parar en el primero que casa). Apunta su ultima conexion.
        internal static RocolaOsTelefonoEnlazado Valida(string llave)
        {
            if (!FormaDeLlave(llave)) return null;
            Carga();
            byte[] h = Hash(llave);
            RocolaOsTelefonoEnlazado hallado = null, resultado = null; bool guardar = false;
            lock (cerrojo)
            {
                foreach (RocolaOsTelefonoEnlazado t in lista)
                {
                    byte[] o = HexABytes(t.Hash);
                    if (o != null && CryptographicOperations.FixedTimeEquals(h, o) && hallado == null) hallado = t;
                }
                if (hallado != null && hallado.Seguro) hallado = null;   // (la 55, T1) enlazado de la forma segura: su llave ya no vale en la direccion
                if (hallado != null)
                {
                    long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    bool guarda = ahora - hallado.Ultima >= 60;   // (la ultima conexion se guarda como mucho cada minuto)
                    hallado.Ultima = ahora;
                    if (guarda) { Guarda(); guardar = true; }
                    resultado = new RocolaOsTelefonoEnlazado { Hash = hallado.Hash, Nombre = hallado.Nombre, Creado = hallado.Creado, Ultima = ahora, Banderas = hallado.Banderas };
                }
            }
            if (guardar) Vuelca();
            return resultado;
        }
        private static byte[] HexABytes(string s)
        {
            try { return s != null && s.Length == 64 ? Convert.FromHexString(s) : null; } catch { return null; }
        }

        // ================================================================== el QR de enlace (la llave provisional)
        // La provisional se crea al pedir un QR; dura 10 minutos; solo hay una vigente (un QR nuevo anula el anterior). Devuelve null (y dice por que) si ya hay 5 telefonos.
        internal static string NuevaProvisional(out string motivo)
        {
            motivo = null;
            Carga();
            lock (cerrojo)
            {
                if (lista.Count >= Maximo) { motivo = "Ya hay " + Maximo + " teléfonos enlazados. Quita uno para enlazar otro."; return null; }
                string k = LlaveNueva();
                provisionalHash = Hash(k); provisionalPlana = k; provisionalHasta = Environment.TickCount64 + (long)ProvisionalSeg * 1000; yaHuboQr = true;
                provSegura = RocolaOsTelSeguro.Encendida; provPide = null; provNombre = null; provDueno = false; provReemplaza = null;   // (la 55, T1)
                // (solo con ROCOLA_TELEFONO_PRUEBA=1: la prueba de la pagina lee de aqui la provisional, como si leyera el QR; nunca en la rocola de verdad)
                if (Prueba) { string f = Env("ROCOLA_TELEFONO_PROV_ARCHIVO"); if (!string.IsNullOrEmpty(f)) { try { File.WriteAllText(f, k); } catch { } } }
                return k;
            }
        }
        internal static bool HuboQr { get { lock (cerrojo) return yaHuboQr; } }
        // (la 65) la provisional de la pantalla. reemplaza: el hash del celular que se vuelve a enlazar (null: uno nuevo, que necesita lugar). Devuelve el hash de la
        // provisional (para saber despues si sigue o se uso; la llave no sale de aqui mas que para dibujar el QR) y en 'llave' la llave
        internal static byte[] NuevaProvisionalDePantalla(string reemplaza, out string llave, out string motivo)
        {
            llave = null; motivo = null;
            Carga();
            lock (cerrojo)
            {
                if (reemplaza == null && lista.Count >= Maximo) { motivo = "Ya hay " + Maximo + " teléfonos enlazados. Quita uno para enlazar otro."; return null; }
                if (reemplaza != null && !lista.Exists(t => t.Hash == reemplaza)) { motivo = "Este celular ya no está enlazado."; return null; }
                string k = LlaveNueva();
                provisionalHash = Hash(k); provisionalPlana = k; provisionalHasta = Environment.TickCount64 + (long)PantallaSeg * 1000;
                provSegura = RocolaOsTelSeguro.Encendida; provPide = null; provNombre = null; provDueno = true; provReemplaza = reemplaza;
                if (Prueba) { string f = Env("ROCOLA_TELEFONO_PROV_ARCHIVO"); if (!string.IsNullOrEmpty(f)) { try { File.WriteAllText(f, k); } catch { } } }
                llave = k;
                return provisionalHash;
            }
        }
        // como va la de la pantalla: segundos que le quedan (>0), 0 si ya no es la vigente (anulada o caducada), -1 si se enlazo con ella ('nombre')
        internal static int DePantalla(byte[] hash, out string nombre)
        {
            lock (cerrojo)
            {
                nombre = null;
                if (hash != null && ReferenceEquals(enlazadaPantalla, hash)) { nombre = enlazadaNombre; return -1; }
                if (hash == null || !ReferenceEquals(provisionalHash, hash)) return 0;
                long r = provisionalHasta - Environment.TickCount64; return r <= 0 ? 0 : (int)((r + 999) / 1000);
            }
        }
        // ¿la vigente es la de «este celular»? (su pagina no pregunta el nombre: se queda el que tiene)
        internal static bool ProvisionalReemplaza { get { lock (cerrojo) return provisionalHash != null && provisionalHasta > Environment.TickCount64 && provReemplaza != null; } }
        internal static void AnulaDePantalla(byte[] hash) { lock (cerrojo) { if (hash != null && ReferenceEquals(provisionalHash, hash)) AnulaProvisional(); } }
        // (la 55, T2) el telefono de un DUENO pide un QR de un solo uso (10 minutos) para un ENCARGADO con ese nombre; con el mismo tope de 5. Anula el QR que hubiera.
        internal static string NuevaProvisionalEncargado(string pide, string nombre, out string motivo)
        {
            motivo = null;
            Carga();
            lock (cerrojo)
            {
                string nom = LimpiaNombre(nombre);
                if (nom.Length == 0) { motivo = "Escribe el nombre del encargado."; return null; }
                bool ya = lista.Exists(t => string.Equals(t.Nombre, nom, StringComparison.OrdinalIgnoreCase));
                if (ya && lista.Exists(t => string.Equals(t.Nombre, nom, StringComparison.OrdinalIgnoreCase) && !t.Encargado)) { motivo = "Ya hay un teléfono de dueño con ese nombre. Usa otro."; return null; }
                if (!ya && lista.Count >= Maximo) { motivo = "Ya hay " + Maximo + " teléfonos enlazados. Quita uno desde la rocola (Ctrl+F3 → Teléfono)."; return null; }
                string k = LlaveNueva();
                provisionalHash = Hash(k); provisionalPlana = k; provisionalHasta = Environment.TickCount64 + (long)ProvisionalSeg * 1000; yaHuboQr = true;
                provSegura = RocolaOsTelSeguro.Encendida; provPide = pide ?? ""; provNombre = nom; provDueno = false; provReemplaza = null;
                if (Prueba) { string f = Env("ROCOLA_TELEFONO_PROV_ARCHIVO"); if (!string.IsNullOrEmpty(f)) { try { File.WriteAllText(f, k); } catch { } } }
                return k;
            }
        }
        // (la 55, T2) la provisional que pidio ESE telefono (para dibujar su QR en su pagina); null si ya no es la vigente
        internal static string ProvisionalDe(string pide)
        {
            lock (cerrojo) return provisionalHash != null && provisionalHasta > Environment.TickCount64 && provPide != null && provPide == pide ? provisionalPlana : null;
        }
        // (la 70) ¿ya hay un encargado con ese nombre? (enlazar otro con el mismo nombre deja sin servicio al de antes: se avisa bajo el QR)
        internal static bool HayEncargado(string nombre) { Carga(); string nom = LimpiaNombre(nombre); lock (cerrojo) return lista.Exists(t => t.Encargado && string.Equals(t.Nombre, nom, StringComparison.OrdinalIgnoreCase)); }
        internal static bool ProvisionalSegura { get { lock (cerrojo) return provisionalHash != null && provisionalHasta > Environment.TickCount64 && provSegura; } }
        // (la 55, T1) ¿hay algun telefono con esa bandera? (s: seguro, e: encargado)
        internal static bool HayCon(char b) { Carga(); lock (cerrojo) return lista.Exists(t => t.Banderas.IndexOf(b) >= 0); }
        // (la 55, T1) el telefono de ese hash (una copia), o null
        internal static RocolaOsTelefonoEnlazado PorHash(string hash)
        {
            Carga();
            lock (cerrojo) { RocolaOsTelefonoEnlazado t = lista.Find(x => x.Hash == hash); return t == null ? null : new RocolaOsTelefonoEnlazado { Hash = t.Hash, Nombre = t.Nombre, Creado = t.Creado, Ultima = t.Ultima, Banderas = t.Banderas }; }
        }
        // (la 55, T1) ¿que telefono SEGURO firmo este mensaje? La llave de la firma es el SHA-256 de su llave (lo que ya se guarda). Se prueban TODOS (tiempo constante).
        internal static RocolaOsTelefonoEnlazado ValidaFirma(byte[] mensaje, byte[] firma)
        {
            if (mensaje == null || firma == null || firma.Length != 32) return null;
            Carga();
            RocolaOsTelefonoEnlazado hallado = null, resultado = null; bool guardar = false;
            lock (cerrojo)
            {
                foreach (RocolaOsTelefonoEnlazado t in lista)
                {
                    byte[] k = HexABytes(t.Hash);
                    if (k == null) continue;
                    bool igual = CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(k, mensaje), firma);
                    if (igual && t.Seguro && hallado == null) hallado = t;
                }
                if (hallado != null)
                {
                    long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    bool guarda = ahora - hallado.Ultima >= 60;   // (como en Valida: la ultima conexion se guarda como mucho cada minuto)
                    hallado.Ultima = ahora;
                    if (guarda) { Guarda(); guardar = true; }
                    resultado = new RocolaOsTelefonoEnlazado { Hash = hallado.Hash, Nombre = hallado.Nombre, Creado = hallado.Creado, Ultima = ahora, Banderas = hallado.Banderas };
                }
            }
            if (guardar) Vuelca();
            return resultado;
        }
        // (la 55, T1) enlaza de la forma segura: el telefono leyo la provisional del fragmento del QR (nunca viajo) y firma «enlaza» con su SHA-256; la provisional se
        // vuelve su llave definitiva (se guarda su hash, como siempre). 200 bien, 401 la firma o la provisional no valen, 409 ya hay 5.
        internal static bool EnlazaSegura(byte[] mensaje, byte[] firma, string nombre, out int codigo, out string texto)
        {
            codigo = 401; texto = null;
            if (mensaje == null || firma == null || firma.Length != 32) return false;
            Carga();
            lock (cerrojo)
            {
                byte[] v = provisionalHash;
                if (v == null || provisionalHasta <= Environment.TickCount64 || !provSegura) return false;
                if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(v, mensaje), firma)) return false;
                string nom = provNombre ?? LimpiaNombre(nombre);
                string ban = "s" + (provPide != null || (!provDueno && RocolaOsTelSeguro.RolesActiva && RocolaOsTelSeguro.EligeEncargado) ? "e" : "");
                RocolaOsTelefonoEnlazado ya = nom.Length > 0 ? lista.Find(t => string.Equals(t.Nombre, nom, StringComparison.OrdinalIgnoreCase)) : null;
                if (provReemplaza != null) { ya = lista.Find(t => t.Hash == provReemplaza); if (ya == null) { codigo = 409; texto = "Este celular ya no está enlazado. Pide el QR otra vez."; return false; } nom = ya.Nombre; }   // (la 65, «este celular»)
                if (ya != null && ban.IndexOf('e') >= 0 && !ya.Encargado) { codigo = 409; texto = "Ya hay un teléfono de dueño con ese nombre. Usa otro."; return false; }   // (un enlace de encargado nunca reemplaza a un dueño)
                if (ya == null && lista.Count >= Maximo) { codigo = 409; texto = "Ya hay " + Maximo + " teléfonos enlazados. Quita uno desde la rocola (Ctrl+F3 → Teléfono)."; return false; }
                string pide = provPide;
                if (provDueno) { enlazadaPantalla = v; enlazadaNombre = nom; }
                provisionalHash = null; provisionalPlana = null; provisionalHasta = 0; provPide = null; provNombre = null;   // (consumida)
                bool sin = nom.Length == 0; if (sin) nom = NombreLibre(lista);
                long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (ya != null) { ya.Hash = Hex(v); ya.Ultima = ahora; ya.Banderas = ban; }
                else lista.Add(new RocolaOsTelefonoEnlazado { Hash = Hex(v), Nombre = nom, Creado = ahora, Ultima = ahora, Banderas = ban, SinNombre = sin });
                if (provDueno) { enlazadaNombre = nom; }
                Guarda();
                RocolaOs.Apunta(Nombre, (ya != null ? "se volvio a enlazar el telefono «" : "se enlazo el telefono «") + nom + "» de la forma segura, como "
                    + (ban.IndexOf('e') >= 0 ? "encargado" : "dueno") + (pide != null ? " (su QR lo pidio el telefono «" + pide + "»)" : "") + " (" + lista.Count + " de " + Maximo + ")");
                codigo = 200;
            }
            Vuelca();
            return true;
        }
        internal static int SegundosProvisional { get { lock (cerrojo) { if (provisionalHash == null) return 0; long r = provisionalHasta - Environment.TickCount64; return r <= 0 ? 0 : (int)((r + 999) / 1000); } } }
        internal static bool ProvisionalVigente { get { return SegundosProvisional > 0; } }
        // T12c: ¿es ESTA la provisional vigente? (tiempo constante; sirve igual para la pagina de enlazar que para el POST)
        internal static bool ProvisionalEs(string k)
        {
            if (!FormaDeLlave(k)) return false;
            byte[] h = Hash(k);
            lock (cerrojo) { byte[] v = provisionalHash; return v != null && provisionalHasta > Environment.TickCount64 && !provSegura && CryptographicOperations.FixedTimeEquals(h, v); }   // (la 55, T1: la segura no vale en la direccion)
        }
        internal static void AnulaProvisional() { lock (cerrojo) { provisionalHash = null; provisionalPlana = null; provisionalHasta = 0; provPide = null; provNombre = null; } }
        // (la 55, T2) al cerrar Ctrl+F3 se anula el QR que se veia ahi; el que pidio un telefono de dueno para un encargado se ve en ESE telefono y sigue sus 10 minutos
        internal static void AnulaProvisionalDeLaRocola() { lock (cerrojo) { if (provPide != null) return; provisionalHash = null; provisionalPlana = null; provisionalHasta = 0; provNombre = null; } }
        // la llave provisional de ahora (null si no hay o caduco): para dibujar el QR
        internal static string ProvisionalPlana { get { lock (cerrojo) return provisionalHash != null && provisionalHasta > Environment.TickCount64 && provPide == null ? provisionalPlana : null; } }   // (la 55, T2: la que pidio un telefono no se dibuja en la rocola)
        // (para las pruebas: la vigente a mano, sin pasar por el QR)
        internal static void PonProvisionalDePrueba(string llave, int seg) { lock (cerrojo) { provisionalHash = Hash(llave); provisionalPlana = llave; provisionalHasta = Environment.TickCount64 + (long)seg * 1000; yaHuboQr = true; provSegura = false; provPide = null; provNombre = null; provDueno = false; provReemplaza = null; } }

        // Enlaza un telefono con una provisional buena: la CONSUME (un solo uso) y da la llave definitiva. codigo: 200 bien, 401 la provisional no vale, 409 ya hay 5, 400 mal.
        internal static string Enlaza(string provisional, string nombre, out int codigo, out string mensaje)
        {
            codigo = 401; mensaje = null;
            if (!FormaDeLlave(provisional)) return null;
            Carga();
            byte[] h = Hash(provisional);
            string nueva = null;
            lock (cerrojo)
            {
                byte[] v = provisionalHash;
                bool bien = v != null && provisionalHasta > Environment.TickCount64 && !provSegura && CryptographicOperations.FixedTimeEquals(h, v);
                if (!bien) return null;
                string nom = provNombre ?? LimpiaNombre(nombre);   // (la 55, T2: el QR que pidio un dueno trae el nombre del encargado)
                string ban = provPide != null || (!provDueno && RocolaOsTelSeguro.RolesActiva && RocolaOsTelSeguro.EligeEncargado) ? "e" : "";
                RocolaOsTelefonoEnlazado ya = nom.Length > 0 ? lista.Find(t => string.Equals(t.Nombre, nom, StringComparison.OrdinalIgnoreCase)) : null;
                if (provReemplaza != null) { ya = lista.Find(t => t.Hash == provReemplaza); if (ya == null) { codigo = 409; mensaje = "Este celular ya no está enlazado. Pide el QR otra vez."; return null; } nom = ya.Nombre; }   // (la 65, «este celular»)
                if (ya != null && ban.IndexOf('e') >= 0 && !ya.Encargado) { codigo = 409; mensaje = "Ya hay un teléfono de dueño con ese nombre. Usa otro."; return null; }   // (un enlace de encargado nunca reemplaza a un dueño)
                if (ya == null && lista.Count >= Maximo) { codigo = 409; mensaje = "Ya hay " + Maximo + " teléfonos enlazados. Quita uno desde la rocola (Ctrl+F3 → Teléfono)."; return null; }
                if (provDueno) { enlazadaPantalla = v; }
                provisionalHash = null; provisionalPlana = null; provisionalHasta = 0; provPide = null; provNombre = null;   // (consumida)
                bool sin = nom.Length == 0; if (sin) nom = NombreLibre(lista);
                string llave = LlaveNueva();
                long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (ya != null) { ya.Hash = Hex(Hash(llave)); ya.Ultima = ahora; ya.Banderas = ban; }   // (el mismo nombre: reemplaza su enlace)
                else lista.Add(new RocolaOsTelefonoEnlazado { Hash = Hex(Hash(llave)), Nombre = nom, Creado = ahora, Ultima = ahora, Banderas = ban, SinNombre = sin });
                if (provDueno) { enlazadaNombre = nom; }
                Guarda();
                RocolaOs.Apunta(Nombre, (ya != null ? "se volvio a enlazar el telefono «" : "se enlazo el telefono «") + nom + "» (" + (ban.Length > 0 ? "como encargado; " : "") + lista.Count + " de " + Maximo + ")");
                codigo = 200;
                nueva = llave;
            }
            Vuelca();
            return nueva;
        }
        // Quita un telefono por su hash (el de «Quitar» de la rocola): su llave deja de valer al instante.
        internal static bool Quita(string hash)
        {
            Carga();
            RocolaOsTelefonoEnlazado t;
            lock (cerrojo)
            {
                t = lista.Find(x => x.Hash == hash);
                if (t == null) return false;
                lista.Remove(t); Guarda();
                if (provReemplaza == hash) AnulaProvisional();   // (la 65) el celular que se iba a volver a enlazar ya no esta
            }
            Vuelca();
            lock (cerrojo)
            {
                RocolaOs.Apunta(Nombre, "se quito el telefono «" + t.Nombre + "» (quedan " + lista.Count + ")");
                // el modo de Spotify que ese telefono encendio no se apaga solo (la rocola lo ve y lo apaga con «Apagar»); si fue ese el que lo encendio, se apaga
                if (RocolaOsMusicaCasa.Encendida && RocolaOsMusicaCasa.Quien == t.Nombre) RocolaOsMusicaCasa.Apaga("se quito el telefono «" + t.Nombre + "»");
                return true;
            }
        }
        internal static void QuitaTodos(string porque)   // (solo las pruebas y «Dejar todo como de fabrica» si algun dia lo pide)
        {
            Carga();
            lock (cerrojo) { lista.Clear(); Guarda(); RocolaOs.Apunta(Nombre, "se quitaron todos los telefonos (" + porque + ")"); }
            Vuelca();
        }

        // ================================================================== el tope de intentos por direccion
        private sealed class Fallos { internal int N, NA; internal long Desde; internal long BloqueadaHasta; }
        private static readonly Dictionary<string, Fallos> fallos = new Dictionary<string, Fallos>(StringComparer.Ordinal);
        internal static bool Bloqueada(string ip)
        {
            lock (fallos) { Fallos f; return fallos.TryGetValue(ip ?? "", out f) && f.BloqueadaHasta > Environment.TickCount64; }
        }
        // (revision 52, R5) una peticion «ajena» (pagina de otro sitio abierta en el telefono) no cuenta como un fallo normal, pero tampoco es gratis: cuenta aparte con un tope diez veces mas alto
        internal static void Fallo(string ip, bool ajena = false)
        {
            ip = ip ?? "";
            lock (fallos)
            {
                long ahora = Environment.TickCount64; Fallos f;
                if (!fallos.TryGetValue(ip, out f))
                {
                    if (fallos.Count >= 200)
                    {
                        // (con tope: nadie llena la memoria con direcciones inventadas; solo se quita lo viejo y sin bloqueo vigente, nunca un bloqueo que sigue)
                        List<string> viejas = new List<string>();
                        foreach (KeyValuePair<string, Fallos> kv in fallos) if (kv.Value.BloqueadaHasta <= ahora && ahora - kv.Value.Desde > FallosSeg * 1000L) viejas.Add(kv.Key);
                        foreach (string k in viejas) fallos.Remove(k);
                        if (fallos.Count >= 200) return;
                    }
                    f = new Fallos { Desde = ahora }; fallos[ip] = f;
                }
                if (ahora - f.Desde > FallosSeg * 1000L) { f.N = 0; f.NA = 0; f.Desde = ahora; }
                if (ajena) f.NA++; else f.N++;
                if ((f.N >= FallosMax || f.NA >= FallosMax * 10) && f.BloqueadaHasta <= ahora)
                {
                    f.BloqueadaHasta = ahora + FallosSeg * 1000L; f.N = 0; f.NA = 0; f.Desde = ahora;
                    RocolaOs.Apunta(Nombre, "demasiados intentos con una llave que no vale desde una direccion de la red: se le cierra la puerta " + FallosSeg + " s");
                }
            }
        }
        internal static void BorraFallos() { lock (fallos) fallos.Clear(); }

        // ================================================================== la red: de donde viene la gente y que direccion tiene la rocola
        // «solo en la red del bar»: 10/8, 172.16/12, 192.168/16 y el enlace local (169.254/16 y fe80::/10; fc00::/7). El bucle local solo en las pruebas.
        internal static bool EsRedPrivada(IPAddress ip)
        {
            if (ip == null) return false;
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            if (IPAddress.IsLoopback(ip)) return Prueba;
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                byte[] b = ip.GetAddressBytes();
                if (b[0] == 10) return true;
                if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;
                if (b[0] == 192 && b[1] == 168) return true;
                if (b[0] == 169 && b[1] == 254) return true;
                return false;
            }
            if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (ip.IsIPv6LinkLocal) return true;
                byte[] b = ip.GetAddressBytes();
                return (b[0] & 0xFE) == 0xFC;
            }
            return false;
        }

        private static string direccion, mac; private static long redMirada = -100000;
        // (la 59, sistema-10) la direccion del cable que funciona se guarda en los datos (red-ultima) para pedirle al router la misma al prender
        // (/etc/init.d/S41red): si la cambia, el icono del celular deja de abrir. Solo cuando cambia, y en un hilo de fondo (nada de disco aqui).
        private static string recordada;
        private static void RecuerdaDireccion(string ip)
        {
            if (ip == null || ip == recordada) return;
            recordada = ip;
            ThreadPool.QueueUserWorkItem(_ => { try { AnotaRedUltima(ip, Form1.RocolaOsActualiza.DatosRaiz); } catch { } });
        }
        internal static void AnotaRedUltima(string ip, string carpeta)
        {
            try
            {
                string f = Path.Combine(carpeta, "red-ultima"), antes = File.Exists(f) ? File.ReadAllText(f).Trim() : "";
                if (antes == ip) return;
                File.WriteAllText(f + ".n", ip + "\n"); File.Move(f + ".n", f, true);
                if (antes.Length > 0) RocolaOs.Apunta("telefono", "la direccion de la rocola en la red cambio de " + antes + " a " + ip + " (si el icono del celular deja de abrir, apartala en el router)");
            }
            catch { }
        }
        private static void MiraLaRed()
        {
            long ahora = Environment.TickCount64;
            if (ahora - redMirada < 10000) return;
            redMirada = ahora;
            string ip = Env("ROCOLA_TELEFONO_IP"), m = Env("ROCOLA_TELEFONO_MAC");
            if (ip == null || m == null)
            {
                try
                {
                    string mejorIp = null, mejorMac = null; int mejorPeso = -1;
                    foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                        string nom = (ni.Name ?? "").ToLowerInvariant();
                        if (nom.StartsWith("docker", StringComparison.Ordinal) || nom.StartsWith("veth", StringComparison.Ordinal) || nom.StartsWith("virbr", StringComparison.Ordinal) || nom.StartsWith("br-", StringComparison.Ordinal)) continue;
                        string a = null;
                        foreach (UnicastIPAddressInformation u in ni.GetIPProperties().UnicastAddresses)
                            if (u.Address.AddressFamily == AddressFamily.InterNetwork && EsRedPrivadaSinPrueba(u.Address)) { a = u.Address.ToString(); break; }
                        if (a == null) continue;
                        int peso = nom.StartsWith("eth", StringComparison.Ordinal) || nom.StartsWith("en", StringComparison.Ordinal) ? 2 : 1;   // (el cable primero: es el de la rocola)
                        if (peso > mejorPeso)
                        {
                            mejorPeso = peso; mejorIp = a;
                            byte[] pm = ni.GetPhysicalAddress().GetAddressBytes();
                            mejorMac = pm.Length == 6 ? BitConverter.ToString(pm).Replace('-', ':').ToLowerInvariant() : null;
                        }
                    }
                    if (ip == null && mejorPeso == 2) RecuerdaDireccion(mejorIp);
                    if (ip == null) ip = mejorIp;
                    if (m == null) m = mejorMac;
                }
                catch { }
            }
            direccion = ip; mac = m;
        }
        private static bool EsRedPrivadaSinPrueba(IPAddress ip)
        {
            byte[] b = ip.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
        }
        // la direccion de la rocola en la red del bar (null: no hay red) y su MAC
        internal static string Direccion { get { MiraLaRed(); return direccion; } }
        internal static string Mac { get { MiraLaRed(); return mac; } }
        internal static string Base { get { string d = Direccion; return d == null ? null : "http://" + d + ":" + Puerto.ToString(CultureInfo.InvariantCulture); } }
        // el texto que lleva el QR (con la llave provisional)
        internal static string UrlDeEnlace(string provisional) { string b = Base; return b == null || provisional == null ? null : b + (ProvisionalSegura ? "/e/#" : "/e/") + provisional; }   // (la 55, T1: la segura, en el fragmento)
    }
}
