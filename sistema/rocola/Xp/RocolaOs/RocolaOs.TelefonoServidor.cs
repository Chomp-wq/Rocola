// ROCOLA OS (sistema-49, encargo TE, 4-12-2026): EL SERVIDOR DE LA PAGINA DEL TELEFONO, DENTRO DE rocola-xp (la maqueta, LEEME §1: lo que la pagina muestra y manda vive dentro
// del programa; un servidor aparte tendria que pasarse todo por archivos). Un TcpListener con HTTP minimo a mano (sin dependencias nuevas; nada que NativeAOT no sepa: ni
// HttpListener ni System.Text.Json), en un hilo de fondo (nice 19), en el PUERTO 8741 (fijo y alto, sin privilegios; ROCOLA_TELEFONO_PUERTO solo para las pruebas).
//   - SOLO ESCUCHA con al menos un telefono enlazado o con un QR a la vista (una llave provisional vigente); sin ninguno, el puerto esta cerrado.
//   - SOLO LA RED DEL BAR: toda conexion que no venga de una red privada (10/8, 172.16/12, 192.168/16, enlace local) se cierra sin responder nada.
//   - SIN LLAVE, 401 Y NADA MAS (la llave va en la direccion: /t/<llave>/...); diez fallos de una direccion cierran la puerta un minuto (429). La pagina de enlazar
//     (/e/<provisional>/) solo sirve con una provisional vigente. Ninguna ruta se apunta en ninguna bitacora (la llave va en ella).
//   - TODO LO QUE TOCA EL PROGRAMA (el volumen, la noche, el interruptor, reabrir) se encarga al HILO DE LA PANTALLA (RocolaOs.Encarga) y se espera la respuesta; el estado que
//     la pagina lee es una FOTO hecha en ese hilo cada segundo (cuerpo): el hilo del servidor nunca lee los campos de Form1.
//   - A lo mas 16 conexiones a la vez y 6 de un mismo aparato (la 59, telefono-1), 5 s para mandar la peticion, cuerpos de hasta 4 KB, nada se guarda en cache.
//   RUTAS:  GET /e/<provisional>/  la pagina de enlazar;  POST /e/<provisional>/enlaza?nombre=  enlaza (consume la provisional) y da la llave definitiva
//           GET /t/<llave>/ la pagina;  manifest.webmanifest, icono-192.png, icono-512.png;  GET api/estado;  POST api/spotify?on=, api/volumen?pct=|paso=, api/mudo?on=,
//           api/noche?on=&desde=&pct=, api/noche/probar, api/reabrir?confirmo=1, api/sistema/mirar|bajar|detener, api/sistema/reiniciar?confirmo=1 (7-12-2026), api/bitacora/preparar, api/diagnostico/pedir|cancelar;  GET descarga/bitacora.zip, descarga/diagnostico.txt
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static partial class RocolaOsTelefonoServidor   // (partial: la 55, T1 y T2, en RocolaOs.Telefono55Seguro.cs)
    {
        // (la 59, telefono-1) el tope era 8 conexiones entre todos: un solo aparato del WiFi del bar (sin llave) que abriera 8 conexiones vacias y las volviera
        // a abrir dejaba fuera al telefono del dueno (cada una ocupaba su lugar hasta 5-15 s). Ahora 16 entre todos y 6 por aparato (Chrome abre hasta 6 a la
        // vez a un servidor: las portadas del propio telefono caben), y lo de fuera de la red del bar se cierra antes de ocupar lugar.
        internal const int MaxConexiones = 16, MaxPorAparato = 6, MaxCabecera = 8192, MaxCuerpo = 4096;
        private static readonly Dictionary<string, int> porAparato = new Dictionary<string, int>(StringComparer.Ordinal);
        private static long avisoAparatoMs = long.MinValue / 2;
        private static volatile TcpListener oyente; private static readonly object candado = new object(); private static Thread hilo; private static volatile bool parar;
        private static string errorAbrir; private static long proximoIntento; private static bool avisoError;
        // LA FOTO DEL ESTADO: el texto, cuando se armo y que sonaba, juntos (25-12-2026: leidos por separado, la edad podia ser la de otra foto)
        private sealed class Foto { internal string T = ""; internal long Ms; internal object Suena; }
        private static volatile Foto foto = new Foto(), fotoEnc = new Foto();
        // (la 53, Q6) sin pagina abierta (casi siempre) la foto se rehace cada 30 s, no cada segundo
        internal const long SinMirarMs = 30000, FrescaMs = 1500;
        internal static long Armadas;   // (pruebas) cuantas veces se armo la foto
        private static int enCurso;
        internal static long Atendidas;      // (pruebas) peticiones que llegaron de una red valida
        internal static bool Escuchando { get { return oyente != null; } }
        internal static string Error { get { return errorAbrir; } }
        internal static string Cuerpo { get { return foto.T; } }

        // el latido (1 s, hilo de la pantalla): abre o cierra el puerto segun haga falta, hace la foto del estado y mueve lo de la bitacora y el diagnostico
        internal static void Late(Form1 f)
        {
            try
            {
                bool quiero = RocolaOsTelefono.Cuantos > 0 || RocolaOsTelefono.ProvisionalVigente;
                if (quiero && oyente == null && Environment.TickCount64 >= proximoIntento) Abre();
                else if (!quiero && oyente != null) Cierra("sin telefonos enlazados ni QR a la vista");
                if (oyente != null)
                {
                    long ahora = Environment.TickCount64;
                    // (la 59) con una pagina mirando ya no se arma cada segundo: la arma la peticion que la pide (CuerpoFresco), solo la de su papel
                    if (foto.T.Length == 0 || ahora - foto.Ms >= SinMirarMs) Refresca(f);
                }
                RocolaOsTelefonoMas.Late(f);
                RocolaOsC59.Late(f);   // (la 59) el celular nuevo
                Form1.RocolaOsTelefonoAjustesLate(f);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "el latido del servidor del telefono", ex); }
        }
        internal static void Refresca(Form1 f)
        {
            try { Arma(f, true); Arma(f, false); } catch { }
        }
        private static void Arma(Form1 f, bool encargado)
        {
            object suena = f.RocolaOsSuenaYa;
            string t = !encargado ? f.RocolaOsTelefonoCuerpo() : (RocolaOsTelSeguro.RolesActiva || RocolaOsTelefono.HayCon('e')) ? f.RocolaOsTelefonoCuerpoEncargado() : "";
            Foto q = new Foto { T = t, Ms = Environment.TickCount64, Suena = suena };
            if (encargado) { fotoEnc = q; if (t.Length == 0) return; } else foto = q;
            Interlocked.Increment(ref Armadas);
        }
        // (la 53, Q6) la pagina pregunta por el estado: se anota que alguien mira y, si la foto es vieja (nadie miraba), se arma ahora, en el hilo de la pantalla, y se espera
        // un momento: la primera respuesta sale igual de fresca que antes
        // (la 55, T2) el estado reducido de un encargado (sin diario, avisos, perfiles, sistema ni nada del dueno)
        internal static string CuerpoParaEncargado() { return DelEncargado(FotoFresca(true)); }
        private static string DelEncargado(Foto q) { return q.T.Length > 0 ? q.T : "\"suena\":{\"hay\":false,\"titulo\":\"\",\"artista\":\"\",\"deLaCasa\":false},\"cola\":0,\"creditos\":0"; }
        internal static string CuerpoDeEstado(RocolaOsTelefonoEnlazado tel, bool porS) { return RocolaOsTelSeguro.DelTelefono(tel, porS) + ConHace(tel.Encargado); }
        // (25-12-2026) «hace»: los ms que tiene de armada la foto. El segundo y la letra del celular iban hasta un segundo y medio atrasados, y al pausar brincaban
        private static string ConHace(bool encargado)
        {
            Foto q = FotoFresca(encargado);
            long hace = Environment.TickCount64 - q.Ms;
            return (RocolaOsC59.Activa && q.T.Length > 0 && hace > 0 && hace < 60000 ? "\"hace\":" + hace.ToString(CultureInfo.InvariantCulture) + "," : "") + (encargado ? DelEncargado(q) : q.T);
        }
        private static Foto FotoFresca(bool encargado)
        {
            Foto q = encargado ? fotoEnc : foto; Form1 f = RocolaOs.LaRocola;
            // (la que se tomo con otra cancion sonando ya no sirve: el nombre nuevo salia hasta 1,5 s tarde)
            if (Environment.TickCount64 - q.Ms < FrescaMs && q.T.Length > 0 && (f == null || !RocolaOsC59.Activa || ReferenceEquals(q.Suena, f.RocolaOsSuenaYa))) return q;
            try
            {
                using (ManualResetEventSlim listo = new ManualResetEventSlim(false))
                {
                    if (f != null && RocolaOs.Encarga(RocolaOsTelefono.Nombre + ":estado", delegate { try { Arma(f, encargado); } catch { } finally { try { listo.Set(); } catch (ObjectDisposedException) { } } })) listo.Wait(1500);   // (si la pantalla tarda mas de 1,5 s, el evento ya se tiro: no es un fallo)
                }
            }
            catch { }
            return encargado ? fotoEnc : foto;
        }

        private static void Abre()
        {
            try
            {
                TcpListener l = new TcpListener(IPAddress.Any, RocolaOsTelefono.Puerto);
                l.Start(16);
                lock (candado) oyente = l; parar = false; errorAbrir = null; avisoError = false;
                hilo = RocolaOs.Hilo("telefono:servidor", () => Bucle(l));
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "el servidor del telefono escucha en el puerto " + RocolaOsTelefono.Puerto);
            }
            catch (Exception ex)
            {
                errorAbrir = ex.Message; proximoIntento = Environment.TickCount64 + 30000;
                if (!avisoError) { avisoError = true; RocolaOs.Falla(RocolaOsTelefono.Nombre, "abrir el puerto " + RocolaOsTelefono.Puerto, ex); }
            }
        }
        private static void Cierra(string porque)
        {
            TcpListener l;
            lock (candado) { l = oyente; oyente = null; }
            if (l == null) return;
            try { l.Stop(); } catch { }
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "el servidor del telefono deja de escuchar (" + porque + ")");
        }
        internal static void Para() { parar = true; Cierra("la rocola se cierra"); RocolaOsTelefonoMas.Limpia(); }

        private static void Bucle(TcpListener l)
        {
            while (!parar && oyente == l)
            {
                TcpClient c;
                try { c = l.AcceptTcpClient(); }
                catch
                {
                    // (se cerro el oyente a proposito: parar u oyente distinto. Si no, fue un fallo de verdad al aceptar: se cierra el oyente para que el latido lo vuelva a abrir)
                    if (!parar && oyente == l) Cierra("fallo al aceptar una conexion; se vuelve a abrir");
                    break;
                }
                string ap = null;
                try { IPEndPoint rem = c.Client.RemoteEndPoint as IPEndPoint; if (rem != null && RocolaOsTelefono.EsRedPrivada(rem.Address)) ap = (rem.Address.IsIPv4MappedToIPv6 ? rem.Address.MapToIPv4() : rem.Address).ToString(); } catch { }
                if (ap == null || !TomaLugar(ap)) { try { c.Close(); } catch { } continue; }   // (de fuera de la red del bar, o sin lugar: se cierra sin ocupar nada)
                TcpClient cc = c; string apc = ap;
                // (cada conexion en su hilo de fondo, no en el ThreadPool: el sonido lo comparte y una conexion lenta puede durar hasta 15 s)
                try { RocolaOs.Hilo("telefono:conexion", System.Threading.ThreadPriority.Normal, () => { try { Atiende(cc); } finally { SueltaLugar(apc); } }); }
                catch { SueltaLugar(apc); try { cc.Close(); } catch { } }
            }
        }

        // (la 59, telefono-1) un lugar para una conexion de este aparato: false si ya van 16 entre todos o 6 suyas (se cierra; un renglon por minuto como mucho)
        internal static bool TomaLugar(string ap)
        {
            bool cabe; int suyas;
            lock (porAparato)
            {
                porAparato.TryGetValue(ap, out suyas);
                cabe = enCurso < MaxConexiones && suyas < MaxPorAparato;
                if (cabe) { porAparato[ap] = suyas + 1; enCurso++; }
            }
            if (!cabe)
            {
                long ahora = Environment.TickCount64;
                if (ahora - Interlocked.Read(ref avisoAparatoMs) >= 60000)
                {
                    Interlocked.Exchange(ref avisoAparatoMs, ahora);
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, suyas >= MaxPorAparato ? "demasiadas conexiones a la vez de " + ap + "; se cierran" : "demasiadas conexiones a la vez (" + MaxConexiones + "); se cierran");
                }
            }
            return cabe;
        }
        internal static void SueltaLugar(string ap)
        {
            lock (porAparato)
            {
                int suyas;
                if (porAparato.TryGetValue(ap, out suyas)) { if (suyas <= 1) porAparato.Remove(ap); else porAparato[ap] = suyas - 1; }
                if (enCurso > 0) enCurso--;
            }
        }
        internal static int EnCurso { get { lock (porAparato) return enCurso; } }

        // ================================================================== una peticion
        private sealed class Peticion
        {
            internal string Metodo = "", Ruta = "", Host = "", Origin = "", SecFetchSite = "";
            internal bool Gzip;   // (la 59) el telefono acepta la respuesta comprimida
            internal string Destino = "", Num = "", Firma = "", Cookie = "";   // (la 55, T1) la direccion tal cual llego (lo que se firma), el numero de un solo uso, la firma y la galleta del pase
            internal long Largo; internal byte[] Inicial;   // (la 55, TB) el cuerpo de una subida de canciones: no se lee aqui; llega por su propia ruta

            // T3: la peticion la manda una pagina ajena abierta en el telefono (Sec-Fetch-Site: cross-site, o un Origin que no es la propia rocola): no cuenta como fallo de llave
            internal bool Ajena
            {
                get
                {
                    if (string.Equals(SecFetchSite, "cross-site", StringComparison.OrdinalIgnoreCase)) return true;
                    if (Origin.Length == 0) return false;
                    string o = Origin; int i = o.IndexOf("://", StringComparison.Ordinal); if (i >= 0) o = o.Substring(i + 3);
                    return !string.Equals(o.TrimEnd('/'), Host.Trim(), StringComparison.OrdinalIgnoreCase);
                }
            }
            internal Dictionary<string, string> Q = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        private static void Atiende(TcpClient c)
        {
            try
            {
                c.ReceiveTimeout = 5000; c.SendTimeout = 15000; c.NoDelay = true;
                IPEndPoint rem = c.Client.RemoteEndPoint as IPEndPoint;
                if (rem == null || !RocolaOsTelefono.EsRedPrivada(rem.Address)) return;   // (de fuera de la red del bar: se cierra sin decir nada)
                Interlocked.Increment(ref Atendidas);
                string ip = rem.Address.IsIPv4MappedToIPv6 ? rem.Address.MapToIPv4().ToString() : rem.Address.ToString();
                using (NetworkStream ns = c.GetStream())
                {
                    Peticion p = Lee(ns);
                    if (p == null) return;
                    Action despues = null;
                    try { Responde(ns, p, ip, out despues); }
                    catch (IOException) { }
                    catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "atender al telefono", ex); try { Envia(ns, 500, "text/plain; charset=utf-8", Bytes("error")); } catch { } }
                    if (despues != null) { try { ns.Flush(); } catch { } try { despues(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "lo que sigue a una orden del telefono", ex); } }
                    if (p.Largo > 0) CierraSinCortar(c, ns);   // (la 59, ERRORES-59 punto 19) una subida: lo que el telefono aun manda no se le corta de golpe
                }
            }
            catch { }
            finally { try { c.Close(); } catch { } }
        }

        // (la 59, ERRORES-59 punto 19) UNA SUBIDA QUE NO SE LEYO ENTERA (pasaba del tope de 200 MB, no habia sitio, otra en marcha...): la rocola contesta
        // despues de tirar solo 4 MB, y al cerrar con lo demas sin leer Linux manda un «reset» que borra la respuesta: el celular decia «se cortó la conexión».
        // Ahora, ya contestado, se cierra solo el lado de la rocola (el celular ve el fin de la respuesta) y se sigue tirando lo que llega un rato (hasta 8 s
        // y 64 MB, o hasta que el celular cierre): el navegador lee la respuesta y dice el motivo. Una subida que si se leyo entera sale en cuanto el celular cierra (2 s como mucho).
        private static void CierraSinCortar(TcpClient c, NetworkStream ns)
        {
            try { ns.Flush(); c.Client.Shutdown(SocketShutdown.Send); } catch { return; }
            try
            {
                c.Client.ReceiveTimeout = 2000;
                byte[] b = new byte[64 * 1024]; long tirado = 0;
                System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
                while (reloj.ElapsedMilliseconds < 8000 && tirado < (64L << 20))
                {
                    int r = c.Client.Receive(b);
                    if (r <= 0) break;
                    tirado += r;
                }
            }
            catch { }
        }

        private static Peticion Lee(NetworkStream ns)
        {
            byte[] buf = new byte[MaxCabecera]; int n = 0, fin = -1;
            System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();   // tope TOTAL de 10 s para leer la peticion entera
            while (n < buf.Length && fin < 0)
            {
                if (reloj.ElapsedMilliseconds > 10000) return null;
                int r;
                try { r = ns.Read(buf, n, buf.Length - n); } catch { return null; }
                if (r <= 0) return null;
                n += r;
                for (int i = Math.Max(0, n - r - 3); i + 3 < n; i++) if (buf[i] == '\r' && buf[i + 1] == '\n' && buf[i + 2] == '\r' && buf[i + 3] == '\n') { fin = i; break; }
            }
            if (fin < 0) return null;
            string cab = Encoding.ASCII.GetString(buf, 0, fin);
            string[] lineas = cab.Split(new[] { "\r\n" }, StringSplitOptions.None);
            string[] pr = lineas[0].Split(' ');
            if (pr.Length < 3) return null;
            Peticion p = new Peticion { Metodo = pr[0], Destino = pr[1] };
            string t = pr[1]; int q = t.IndexOf('?');
            p.Ruta = q < 0 ? t : t.Substring(0, q);
            if (q >= 0)
                foreach (string par in t.Substring(q + 1).Split('&'))
                {
                    if (par.Length == 0) continue;
                    int e = par.IndexOf('=');
                    string k = e < 0 ? par : par.Substring(0, e), v = e < 0 ? "" : par.Substring(e + 1);
                    try { p.Q[Uri.UnescapeDataString(k.Replace('+', ' '))] = Uri.UnescapeDataString(v.Replace('+', ' ')); } catch { }
                }
            // el cuerpo (no se usa: los datos van en la direccion): solo se lee y se tira, hasta un tope
            long largo = 0;
            foreach (string l in lineas)
            {
                if (l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) long.TryParse(l.Substring(15).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out largo);
                else if (l.StartsWith("Host:", StringComparison.OrdinalIgnoreCase)) p.Host = l.Substring(5).Trim();
                else if (l.StartsWith("Origin:", StringComparison.OrdinalIgnoreCase)) p.Origin = l.Substring(7).Trim();
                else if (l.StartsWith("Sec-Fetch-Site:", StringComparison.OrdinalIgnoreCase)) p.SecFetchSite = l.Substring(15).Trim();
                else if (l.StartsWith("X-Rocola-Num:", StringComparison.OrdinalIgnoreCase)) p.Num = l.Substring(13).Trim();       // (la 55, T1)
                else if (l.StartsWith("X-Rocola-Firma:", StringComparison.OrdinalIgnoreCase)) p.Firma = l.Substring(15).Trim();
                else if (l.StartsWith("Cookie:", StringComparison.OrdinalIgnoreCase)) p.Cookie = l.Substring(7).Trim();
                else if (l.StartsWith("Accept-Encoding:", StringComparison.OrdinalIgnoreCase)) p.Gzip = l.IndexOf("gzip", StringComparison.OrdinalIgnoreCase) > 0;
            }
            // (la 55, TB) la SUBIDA DE CANCIONES (POST .../api/subir) trae el archivo en el cuerpo: aqui no se lee ni se tira; lo que ya llego junto a la cabecera y el resto de la conexion
            // pasan a RocolaOsTelefonoIdeas.Sube (que lo escribe a su ritmo, sin guardarlo en memoria)
            if (p.Metodo == "POST" && (p.Ruta.EndsWith("/api/subir", StringComparison.Ordinal) || p.Ruta.EndsWith("/api/bocinas/grabacion", StringComparison.Ordinal)))   // (la 57) y las grabaciones del barrido
            {
                p.Largo = largo; int ini = Math.Max(0, n - (fin + 4)); p.Inicial = new byte[ini]; Array.Copy(buf, fin + 4, p.Inicial, 0, ini);
                return p;
            }
            if (largo > MaxCuerpo) return null;
            long yaLeido = n - (fin + 4);
            while (yaLeido < largo) { if (reloj.ElapsedMilliseconds > 10000) return null; int r; try { r = ns.Read(buf, 0, (int)Math.Min(buf.Length, largo - yaLeido)); } catch { return null; } if (r <= 0) break; yaLeido += r; }
            return p;
        }

        // ================================================================== lo que se contesta
        private const string SinGuardar = "Cache-Control: no-store\r\n", UnDia = "Cache-Control: private, max-age=86400\r\n";
        private const string Seguridad = "X-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\n"
            + "Content-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; img-src 'self'; media-src blob:; manifest-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'\r\n";
        internal static byte[] Bytes(string s) { return new UTF8Encoding(false).GetBytes(s); }
        private static string Frase(int c)
        {
            switch (c) { case 200: return "OK"; case 204: return "No Content"; case 413: return "Payload Too Large"; case 415: return "Unsupported Media Type"; case 507: return "Insufficient Storage"; case 301: return "Moved Permanently"; case 400: return "Bad Request"; case 401: return "Unauthorized"; case 403: return "Forbidden"; case 428: return "Precondition Required"; case 404: return "Not Found"; case 405: return "Method Not Allowed"; case 409: return "Conflict"; case 429: return "Too Many Requests"; default: return "Error"; }
        }
        internal static void Cabecera(Stream s, int codigo, string tipo, long largo, string extra)
        {
            string h = "HTTP/1.1 " + codigo.ToString(CultureInfo.InvariantCulture) + " " + Frase(codigo) + "\r\nContent-Type: " + tipo + "\r\nContent-Length: " + largo.ToString(CultureInfo.InvariantCulture)
                + "\r\nConnection: close\r\n" + (extra != null && extra.Contains("Cache-Control:") ? "" : SinGuardar) + Seguridad + (extra ?? "") + "\r\n";   // (la 59) UNA sola: antes «no-store» ganaba a las portadas
            byte[] b = Encoding.ASCII.GetBytes(h); s.Write(b, 0, b.Length);
        }
        internal static void Envia(Stream s, int codigo, string tipo, byte[] cuerpo, string extra = null)
        {
            Cabecera(s, codigo, tipo, cuerpo.Length, extra);
            s.Write(cuerpo, 0, cuerpo.Length); s.Flush();
        }
        // (la 59) la pagina (unos 150 KB) viaja comprimida si el telefono lo acepta. Se arma como siempre; la copia comprimida se guarda mientras el texto no cambie (asi ningun ajuste se queda viejo)
        private static readonly Dictionary<string, byte[]> paginasGz = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private static void EnviaPagina(Stream s, Peticion p, string pagina)
        {
            if (!p.Gzip) { Envia(s, 200, "text/html; charset=utf-8", Bytes(pagina), "Vary: Accept-Encoding\r\n"); return; }
            byte[] z;
            lock (paginasGz)
            {
                if (!paginasGz.TryGetValue(pagina, out z))
                {
                    using (MemoryStream m = new MemoryStream())
                    {
                        using (GZipStream g = new GZipStream(m, CompressionLevel.Optimal, true)) { byte[] b = Bytes(pagina); g.Write(b, 0, b.Length); }
                        z = m.ToArray();
                    }
                    if (paginasGz.Count >= 4) paginasGz.Clear();   // (hay dos paginas, la normal y la segura; las demas son de antes de cambiar un ajuste)
                    paginasGz[pagina] = z;
                }
            }
            Envia(s, 200, "text/html; charset=utf-8", z, "Content-Encoding: gzip\r\nVary: Accept-Encoding\r\n");
        }
        internal static void EnviaArchivo(Stream s, string ruta, string tipo, string nombre)
        {
            using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                Cabecera(s, 200, tipo, f.Length, "Content-Disposition: attachment; filename=\"" + nombre + "\"\r\n");
                f.CopyTo(s, 64 * 1024); s.Flush();
            }
        }
        internal static string Q(string s)
        {
            StringBuilder b = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break; case '\\': b.Append("\\\\"); break; case '\n': b.Append("\\n"); break; case '\r': b.Append("\\r"); break; case '\t': b.Append("\\t"); break;
                    default: if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture)); else b.Append(c); break;
                }
            }
            return b.Append('"').ToString();
        }
        private static byte[] Json(string nombre, string c) { return Bytes("{\"nombre\":" + Q(nombre) + "," + c + "}"); }

        private static void Responde(NetworkStream ns, Peticion p, string ip, out Action despues)
        {
            despues = null;
            if (RocolaOsTelefono.Bloqueada(ip)) { Envia(ns, 429, "text/plain; charset=utf-8", Bytes("429")); return; }
            if (p.Metodo != "GET" && p.Metodo != "POST") { Envia(ns, 405, "text/plain; charset=utf-8", Bytes("405")); return; }
            string[] s = p.Ruta.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (RutaSegura(ns, p, s, ip, out despues)) return;   // (la 55, T1: /e/ con un QR seguro vigente y /s/...; sin nada de eso no toma nada y todo sigue como antes)
            if (s.Length >= 2 && s[0] == "e")
            {
                string prov = s[1];
                if (!RocolaOsTelefono.ProvisionalEs(prov)) { RocolaOsTelefono.Fallo(ip, p.Ajena); Envia(ns, 401, "text/plain; charset=utf-8", Bytes("401")); return; }
                if (s.Length == 2 && p.Metodo == "GET")
                {
                    if (!p.Ruta.EndsWith("/", StringComparison.Ordinal)) { Envia(ns, 301, "text/plain; charset=utf-8", Bytes(""), "Location: /e/" + prov + "/\r\n"); return; }
                    Envia(ns, 200, "text/html; charset=utf-8", Bytes(RocolaOsTelefonoPagina.PaginaEnlaza(prov))); return;
                }
                if (s.Length == 3 && s[2] == "enlaza" && p.Metodo == "POST")
                {
                    string nom; if (!p.Q.TryGetValue("nombre", out nom)) nom = "";
                    int cod; string msg;
                    string llave = RocolaOsTelefono.Enlaza(prov, nom, out cod, out msg);
                    if (llave == null)
                    {
                        if (cod == 401) RocolaOsTelefono.Fallo(ip, p.Ajena);
                        Envia(ns, cod, "application/json; charset=utf-8", Bytes("{\"mensaje\":" + Q(msg ?? "") + "}")); return;
                    }
                    Envia(ns, 200, "application/json; charset=utf-8", Bytes("{\"llave\":" + Q(llave) + "}"));
                    return;
                }
                Envia(ns, 404, "text/plain; charset=utf-8", Bytes("404")); return;
            }
            if (s.Length >= 2 && s[0] == "t")
            {
                RocolaOsTelefonoEnlazado tel = RocolaOsTelefono.Valida(s[1]);
                if (tel == null) { RocolaOsTelefono.Fallo(ip, p.Ajena); Envia(ns, 401, "text/plain; charset=utf-8", Bytes("401")); return; }
                string resto = string.Join("/", s, 2, s.Length - 2);
                RutaDeTelefono(ns, p, tel, resto, "/t/" + s[1] + "/", p.Ruta.EndsWith("/", StringComparison.Ordinal), out despues);
                return;
            }
            Envia(ns, 404, "text/plain; charset=utf-8", Bytes("404"));
        }

        private static void RutaDeTelefono(NetworkStream ns, Peticion p, RocolaOsTelefonoEnlazado tel, string resto, string casa, bool barra, out Action despues)
        {
            despues = null;
            string nombre = tel.Nombre;
            // (la 55, T2) un ENCARGADO solo puede lo suyo: la rocola lo comprueba aqui en cada peticion, aunque la pagina no lo ensene
            if (tel.Encargado && !RocolaOsTelSeguro.LeToca(p.Metodo, resto)) { Envia(ns, 403, "application/json; charset=utf-8", Bytes("{\"error\":\"Esto lo hace el teléfono del dueño.\"}")); return; }
            bool porS = casa == "/s/";   // (por /s/: la forma segura de T1)
            if (p.Metodo == "POST" && resto == "api/t55/encargado") { AgregaEncargado(ns, p, tel, porS); return; }   // (la 55, T2: el dueno agrega un encargado; su QR, cifrado si es seguro)
            // (la 55, TB) las rutas de las ideas nuevas que no son ordenes cortas: la foto de la pantalla, las portadas de la fila y la subida de canciones
            RocolaOsIdeasRespuesta ri = RocolaOsTelefonoIdeas.Ruta(p.Metodo, resto, p.Q, nombre, ns, p.Largo, p.Inicial);
            if (ri != null) { Envia(ns, ri.Codigo, ri.Tipo, ri.Cuerpo, ri.Extra); return; }
            if (p.Metodo == "GET" && RocolaOsC59.EsLeer(resto))   // (la 59) el celular nuevo: lo que solo lee (no cuenta para el tope de ordenes)
            {
                int c5; string m5; Action n5;
                string r5 = RocolaOsTelefonoMando.Ejecuta(nombre, "GET " + resto, p.Q, out c5, out m5, out n5, false);
                if (r5 == null) { Envia(ns, c5, "application/json; charset=utf-8", Bytes("{\"error\":" + Q(m5 ?? "") + "}")); return; }
                Envia(ns, 200, "application/json; charset=utf-8", Json(nombre, r5)); return;
            }
            if (p.Metodo == "GET")
            {
                switch (resto)
                {
                    case "":
                        if (!barra) { Envia(ns, 301, "text/plain; charset=utf-8", Bytes(""), "Location: " + casa + "\r\n"); return; }
                        EnviaPagina(ns, p, (RocolaOsC59.Activa && RocolaOsC59.Pagina != null ? RocolaOsC59.Pagina() : null) ?? RocolaOsTelefonoPagina.Principal()); return;   // (si la nueva no se puede leer, la de antes)
                    case "manifest.webmanifest": Envia(ns, 200, "application/manifest+json; charset=utf-8", Bytes(RocolaOsTelefonoPagina.Manifiesto), UnDia); return;
                    case "icono-192.png": Envia(ns, 200, "image/png", RocolaOsC59.Activa && RocolaOsC59.Icono != null ? RocolaOsC59.Icono(192) : RocolaOsTelefonoPagina.Icono(192), UnDia); return;
                    case "icono-512.png": Envia(ns, 200, "image/png", RocolaOsC59.Activa && RocolaOsC59.Icono != null ? RocolaOsC59.Icono(512) : RocolaOsTelefonoPagina.Icono(512), UnDia); return;
                    case "api/estado": Envia(ns, 200, "application/json; charset=utf-8", Json(nombre, CuerpoDeEstado(tel, false))); return;   // (la 55: lo de este telefono, vacio con todo apagado)
                    case "api/ajustes": case "api/ajustes/ver": case "api/ajustes/papelera": case "api/pedir/buscar":   // (la 55, TF) buscar para pedir: leer no cuenta para el tope de ordenes
                    case "api/dueno/semana": case "api/dueno/revision": case "api/dueno/escondidas": case "api/dueno/buscar":   // (la 55, el dueno) leer la semana, la revision y lo escondido
                    {
                        // (la 55) leer los ajustes no cuenta para el tope de ordenes (como leer el estado), pero tambien pasa por el hilo de la pantalla
                        int cod; string mal2; Action nada;
                        if ((resto == "api/dueno/revision" || resto == "api/ajustes/papelera") && RocolaOsDueno.RevisaTel) RocolaOsPapeleraMusica.TomaFoto();   // (cel-4) lo del disco, en este hilo y no en el de la pantalla
                        string c2 = RocolaOsTelefonoMando.Ejecuta(nombre, resto, p.Q, out cod, out mal2, out nada, false);
                        if (c2 == null) { Envia(ns, cod, "application/json; charset=utf-8", Bytes("{\"error\":" + Q(mal2 ?? "") + "}")); return; }
                        Envia(ns, 200, "application/json; charset=utf-8", Json(nombre, c2)); return;
                    }
                    // (la 59) «Sono mal»: las grabaciones y lo apuntado, solo para el dueno (el encargado ya recibio su 403 arriba)
                    case "api/sonomal":
                        if (!RocolaOsSonoMal.Activa) break;
                        Envia(ns, 200, "application/json; charset=utf-8", Bytes(RocolaOsSonoMal.ListaJson())); return;
                    case "descarga/sonomal.wav":
                    {
                        string f9; p.Q.TryGetValue("f", out f9);
                        string r9 = RocolaOsSonoMal.Activa ? RocolaOsSonoMal.Ruta(f9) : null;
                        if (r9 == null) break;
                        EnviaArchivo(ns, r9, "audio/wav", f9); return;
                    }
                    case "descarga/bitacora.zip":
                    {
                        string ruta, nom = RocolaOsTelefonoMas.RutaBitacora(out ruta);
                        if (nom == null) { Envia(ns, 404, "text/plain; charset=utf-8", Bytes("404")); return; }
                        EnviaArchivo(ns, ruta, "application/zip", nom); return;
                    }
                    case "descarga/diagnostico.txt":
                    {
                        byte[] b; string nom = RocolaOsTelefonoMas.InformeDiagnostico(out b);
                        if (nom == null) { Envia(ns, 404, "text/plain; charset=utf-8", Bytes("404")); return; }
                        Cabecera(ns, 200, "text/plain; charset=utf-8", b.Length, "Content-Disposition: attachment; filename=\"" + nom + "\"\r\n"); ns.Write(b, 0, b.Length); ns.Flush(); return;
                    }
                }
                Envia(ns, 404, "text/plain; charset=utf-8", Bytes("404")); return;
            }
            // POST: las ordenes. (la 59, ERRORES-59 punto 13) la respuesta lleva tambien lo de ESTE telefono («t55tel»: dueno o encargado), como api/estado:
            // la pagina toma la respuesta de una orden como el estado nuevo y, sin el, hasta la siguiente lectura (2,5 s) el encargado veia Ajustes,
            // «Y más» y el volumen (y al tocarlos, 403) y al dueno se le escondia la tarjeta del QR del encargado que acababa de pedir
            int codigo; string mal;
            string tq = null; if (RocolaOsC59.Activa) p.Q.TryGetValue("tq", out tq);   // (la 59) el numero del toque: la misma orden repetida no se hace dos veces
            string c = RocolaOsC59Repetida.Una(tel.Hash, resto, tq, Environment.TickCount64,
                (RocolaOsC59Toque toque, out int co, out string ma, out Action de) => RocolaOsTelefonoMando.Ejecuta(nombre, resto, p.Q, out co, out ma, out de, true, toque), out codigo, out mal, out despues, p.Q.ContainsKey("sabe"));
            if (c == null && codigo == 200) c = "\"yahecha\":1," + ConHace(tel.Encargado);   // (cel-2) quedo hecha antes de reabrirse la rocola: el estado de ahora
            if (c == null) { bool sigue = codigo == RocolaOsTelefonoMando.Sigue; Envia(ns, sigue ? 503 : codigo, "application/json; charset=utf-8", Bytes("{\"error\":" + Q(mal ?? "") + (sigue ? ",\"sigue\":1}" : "}"))); return; }   // (cel-1) sigue: ya empezo; la pagina pregunta como acabo
            Envia(ns, 200, "application/json; charset=utf-8", Json(nombre, RocolaOsTelSeguro.DelTelefono(tel, porS) + c));
        }
    }
}
