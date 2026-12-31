// ROCOLA OS (la 55, encargo de claude/55-telefono): T1 «LA LLAVE QUE NO VIAJA» (clave telefono_seguro) Y T2 «TELEFONOS DE ENCARGADO» (clave telefono_roles), LADO DE LA ROCOLA.
// T1, en palabras simples (INFORME.md lo cuenta igual):
//   - El QR de enlazar lleva la llave DESPUES del «#» (http://rocola:8741/e/#LLAVE). Lo que va despues del «#» el navegador NUNCA lo manda por la red: la pagina lo lee
//     de su propia direccion. La llave del QR (la provisional, de un solo uso y 10 minutos) se vuelve la llave del telefono: nunca viaja por el WiFi.
//   - La pagina segura vive en /s/ (la misma para todos: no lleva nada del telefono) y guarda la llave en su «#» (asi el icono de la pantalla de inicio la conserva).
//   - Cada peticion lleva dos cabeceras: X-Rocola-Num (un numero que dio la rocola, que vale 2 minutos y UNA sola vez) y X-Rocola-Firma = HMAC-SHA256 de
//     «METODO \n /s/ruta?lo-que-lleva \n numero», con llave = SHA-256 de la llave del telefono (lo mismo que la rocola ya guarda en rocola_telefonos_llave.txt:
//     no cambia lo guardado). La firma la hace JavaScript simple (en http no hay crypto.subtle). Quien copie una orden de la red no la puede repetir (el numero ya se
//     gasto: 428) ni cambiarla (la firma ya no cuadra: 401) ni inventar otra (no sabe la llave).
//   - Los numeros se piden a /s/api/num (sin firma: no valen nada solos). Llevan su hora y una marca de la rocola (HMAC con un secreto que nace al abrir el programa y
//     nunca sale de la memoria): la rocola no guarda los que reparte, solo los que ya se gastaron (2 minutos), y solo los gasta una orden bien firmada.
//   - Las imagenes (<img>) y las descargas (<a>) no pueden llevar cabeceras: la rocola da un PASE en una galleta (HttpOnly, SameSite=Strict, solo /s/, 10 minutos)
//     con cada lectura firmada del estado, y el pase SOLO sirve para leer las portadas, la foto de la pantalla y las dos descargas (nada que cambie algo).
//   - Los telefonos ya enlazados siguen entrando como hoy (/t/<llave>/) hasta que se enlacen otra vez; uno enlazado de la forma segura ya NO entra por /t/.
// T2: el tipo va en la quinta columna del archivo («e»); la rocola comprueba en CADA peticion que un encargado pide algo suyo (LeToca); si no, 403.
// Con las dos claves apagadas y ningun telefono seguro ni encargado: /s/ da 404, /e/ como antes y el estado y la pagina salen como en la base.
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTelSeguro
    {
        internal const string Clave = "telefono_seguro", ClaveRoles = "telefono_roles";
        internal const int NumSeg = 120, NumLote = 16, PaseSeg = 600, UsadosMax = 8192, PasesMax = 32;
        private static readonly byte[] secreto = RandomNumberGenerator.GetBytes(32);   // (nace con el programa; solo en memoria)
        private static readonly Dictionary<string, long> usados = new Dictionary<string, long>(StringComparer.Ordinal);   // numero -> hasta cuando se recuerda (s)
        private sealed class Pase { internal string Hash; internal long Hasta; }
        private static readonly Dictionary<string, Pase> pases = new Dictionary<string, Pase>(StringComparer.Ordinal);
        internal static volatile bool EligeEncargado;   // (T2) lo elegido en Ctrl+F3 -> Telefono: «Dueño (todo)» (false, de entrada) o «Encargado»
        internal static long Firmadas, Rechazadas, Repetidas;   // (pruebas y vivo)

        private static bool Base { get { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsTelefono.Nombre); } }
        internal static bool Encendida { get { return Base && RocolaOs.AjusteSiNo(Clave); } }
        internal static bool RolesActiva { get { return Base && RocolaOs.AjusteSiNo(ClaveRoles); } }
        // /s/ existe con la clave encendida o con algun telefono ya enlazado de la forma segura (apagar la clave no deja fuera a nadie)
        internal static bool Vivo { get { return Base && (RocolaOs.AjusteSiNo(Clave) || RocolaOsTelefono.HayCon('s')); } }
        // la pagina lleva lo de T1 y T2 (aviso, tipo, encargado) con alguna clave encendida o con algun telefono seguro o encargado
        internal static bool PaginaLoUsa { get { return Base && (RocolaOs.AjusteSiNo(Clave) || RocolaOs.AjusteSiNo(ClaveRoles) || RocolaOsTelefono.HayCon('s') || RocolaOsTelefono.HayCon('e')); } }
        // en Ctrl+F3 la lista dice el tipo y si es seguro
        internal static bool ListaNueva { get { return PaginaLoUsa; } }

        // ================================================================== T2: lo que le toca a un encargado (todo lo demas: 403)
        internal static bool LeToca(string metodo, string resto)
        {
            if (RocolaOsC59.LeTocaAlEncargado(metodo, resto)) return true;   // (la 59) las del celular nuevo que lo dicen al apuntarse
            if (metodo == "GET")
                switch (resto) { case "": case "manifest.webmanifest": case "icono-192.png": case "icono-512.png": case "api/estado": case "api/pedir/buscar": case "api/portada": case "api/pedir/portada": return true; }
            if (metodo == "POST")
            {
                if (resto == "api/pedir/quitar" || resto == "api/pedir/deshacer") return false;
                if (resto == "api/pedir/infinito") return false;   // (la 59: el infinito es solo del dueno)   // (el encargado no quita de la fila: el dueno decidio que pone, mueve, salta y regresa)
                if (resto.StartsWith("api/pedir/", StringComparison.Ordinal)) return true;   // (la fila: poner, mover, saltar, regresar; TF ya mira su clave)
                if (resto == "api/t55/algo-paso") return true;
            }
            return false;
        }

        // lo de ESTE telefono en su estado ("t55tel":{...},): vacio si nada de T1/T2 esta en uso (asi el estado sale como en la base)
        internal static string DelTelefono(RocolaOsTelefonoEnlazado tel, bool porS)
        {
            if (tel == null || !Base) return "";
            bool t1 = RocolaOs.AjusteSiNo(Clave), t2 = RocolaOs.AjusteSiNo(ClaveRoles);
            if (!t1 && !t2 && !tel.Seguro && !tel.Encargado) return "";
            return "\"t55tel\":{\"rol\":" + (tel.Encargado ? "\"encargado\"" : "\"dueno\"") + ",\"seguro\":" + (porS ? "true" : "false")
                + ",\"avisoEnlazar\":" + (t1 && !porS ? "true" : "false") + ",\"agrega\":" + (t2 && !tel.Encargado ? "true" : "false")
                + ",\"agregaSeguro\":" + (!t1 || porS ? "true" : "false") + (t2 && !tel.Encargado ? ",\"qr\":" + (RocolaOsTelefono.ProvisionalDe(tel.Nombre) != null ? "1" : "0") : "") + "},";   // (la 70) qr: ¿sigue sirviendo el que pidio? (ya usado, la pagina lo quita)
        }

        // ================================================================== los numeros de un solo uso
        internal static string NumNuevo()
        {
            byte[] b = new byte[24];
            BinaryPrimitives.WriteUInt32BigEndian(b, (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            RandomNumberGenerator.Fill(b.AsSpan(4, 8));
            byte[] m = HMACSHA256.HashData(secreto, b.AsSpan(0, 12));
            Array.Copy(m, 0, b, 12, 12);
            return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        // ¿vale el numero? (forma, marca de la rocola, 2 minutos, no gastado). gasta: lo marca como gastado (solo lo hace una peticion bien firmada)
        internal static bool NumVale(string n, bool gasta)
        {
            if (n == null || n.Length != 32) return false;
            byte[] b;
            try { b = Convert.FromBase64String(n.Replace('-', '+').Replace('_', '/')); } catch { return false; }
            if (b.Length != 24) return false;
            byte[] m = HMACSHA256.HashData(secreto, b.AsSpan(0, 12));
            if (!CryptographicOperations.FixedTimeEquals(m.AsSpan(0, 12), b.AsSpan(12, 12))) return false;
            long t = BinaryPrimitives.ReadUInt32BigEndian(b), ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (ahora - t > NumSeg || t - ahora > 5) return false;
            lock (usados)
            {
                if (usados.Count > 256)
                {
                    List<string> viejos = null;
                    foreach (KeyValuePair<string, long> kv in usados) if (kv.Value < ahora) (viejos ?? (viejos = new List<string>())).Add(kv.Key);
                    if (viejos != null) foreach (string k in viejos) usados.Remove(k);
                }
                if (usados.ContainsKey(n)) return false;
                if (gasta) { if (usados.Count >= UsadosMax) return false; usados[n] = t + NumSeg + 1; }
            }
            return true;
        }
        internal static string Nums(Dictionary<string, string> q)
        {
            int n = 8; string v;
            if (q != null && q.TryGetValue("n", out v)) int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n);
            n = Math.Max(1, Math.Min(NumLote, n));
            StringBuilder b = new StringBuilder("{\"num\":[");
            for (int i = 0; i < n; i++) b.Append(i > 0 ? ",\"" : "\"").Append(NumNuevo()).Append('"');
            return b.Append("],\"dura\":").Append(NumSeg.ToString(CultureInfo.InvariantCulture)).Append('}').ToString();
        }
        // lo que se firma: «METODO\nDESTINO\nNUMERO» (el destino tal cual llego: la ruta con su «?...»); la firma en hexadecimal (64)
        internal static bool Mensaje(string metodo, string destino, string num, string firmaHex, out byte[] mensaje, out byte[] firma)
        {
            mensaje = null; firma = null;
            if (string.IsNullOrEmpty(num) || firmaHex == null || firmaHex.Length != 64) return false;
            try { firma = Convert.FromHexString(firmaHex); } catch { return false; }
            mensaje = Encoding.UTF8.GetBytes(metodo + "\n" + destino + "\n" + num);
            return true;
        }

        // ================================================================== el pase de las imagenes y las descargas (una galleta, 10 minutos)
        internal static bool EsDePase(string resto) { return resto == "api/portada" || resto == "api/pedir/portada" || resto == "api/pantalla.jpg" || resto == "descarga/bitacora.zip" || resto == "descarga/diagnostico.txt" || resto == "descarga/sonomal.wav"; }
        private static string ValorPase(string cookie)
        {
            if (string.IsNullOrEmpty(cookie)) return null;
            foreach (string c in cookie.Split(';')) { string t = c.Trim(); if (t.StartsWith("rp=", StringComparison.Ordinal)) return t.Substring(3); }
            return null;
        }
        internal static RocolaOsTelefonoEnlazado PorPase(string cookie)
        {
            string v = ValorPase(cookie); if (v == null) return null;
            string hash = null; long ahora = Environment.TickCount64;
            lock (pases) { Pase p; if (pases.TryGetValue(v, out p) && p.Hasta > ahora) hash = p.Hash; }
            if (hash == null) return null;
            RocolaOsTelefonoEnlazado t = RocolaOsTelefono.PorHash(hash);
            return t != null && t.Seguro ? t : null;
        }
        // la cabecera Set-Cookie (o "" si el pase que trae aun dura mas de 5 minutos)
        internal static string PaseNuevo(RocolaOsTelefonoEnlazado tel, string cookie)
        {
            long ahora = Environment.TickCount64; string v = ValorPase(cookie);
            lock (pases)
            {
                Pase p;
                if (v != null && pases.TryGetValue(v, out p) && p.Hash == tel.Hash && p.Hasta - ahora > PaseSeg * 500L) return "";
                List<string> fuera = new List<string>();
                foreach (KeyValuePair<string, Pase> kv in pases) if (kv.Value.Hasta <= ahora) fuera.Add(kv.Key);
                foreach (string k in fuera) pases.Remove(k);
                while (pases.Count >= PasesMax)
                {
                    string viejo = null; long min = long.MaxValue;
                    foreach (KeyValuePair<string, Pase> kv in pases) if (kv.Value.Hasta < min) { min = kv.Value.Hasta; viejo = kv.Key; }
                    pases.Remove(viejo);
                }
                string nuevo = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).Replace('+', '-').Replace('/', '_');
                pases[nuevo] = new Pase { Hash = tel.Hash, Hasta = ahora + PaseSeg * 1000L };
                return "Set-Cookie: rp=" + nuevo + "; Path=/s/; Max-Age=" + PaseSeg.ToString(CultureInfo.InvariantCulture) + "; HttpOnly; SameSite=Strict\r\n";
            }
        }

        // ================================================================== lo de la pagina
        // el script que firma (va ANTES del de la pagina: envuelve fetch y XMLHttpRequest para lo que va a /s/ y /e/, y deja la llave en el «#»)
        internal const string FirmaJs = """
<script>
var T55K=[0x428a2f98,0x71374491,0xb5c0fbcf,0xe9b5dba5,0x3956c25b,0x59f111f1,0x923f82a4,0xab1c5ed5,0xd807aa98,0x12835b01,0x243185be,0x550c7dc3,0x72be5d74,0x80deb1fe,0x9bdc06a7,0xc19bf174,0xe49b69c1,0xefbe4786,0x0fc19dc6,0x240ca1cc,0x2de92c6f,0x4a7484aa,0x5cb0a9dc,0x76f988da,0x983e5152,0xa831c66d,0xb00327c8,0xbf597fc7,0xc6e00bf3,0xd5a79147,0x06ca6351,0x14292967,0x27b70a85,0x2e1b2138,0x4d2c6dfc,0x53380d13,0x650a7354,0x766a0abb,0x81c2c92e,0x92722c85,0xa2bfe8a1,0xa81a664b,0xc24b8b70,0xc76c51a3,0xd192e819,0xd6990624,0xf40e3585,0x106aa070,0x19a4c116,0x1e376c08,0x2748774c,0x34b0bcb5,0x391c0cb3,0x4ed8aa4a,0x5b9cca4f,0x682e6ff3,0x748f82ee,0x78a5636f,0x84c87814,0x8cc70208,0x90befffa,0xa4506ceb,0xbef9a3f7,0xc67178f2];
function t55r(x,n){return (x>>>n)|(x<<(32-n))}
function t55sha(b){var H=[0x6a09e667,0xbb67ae85,0x3c6ef372,0xa54ff53a,0x510e527f,0x9b05688c,0x1f83d9ab,0x5be0cd19],m=b.slice(),l=b.length*8,w=[],o,t,i;
 m.push(0x80);while(m.length%64!=56)m.push(0);m.push(0,0,0,0,(l>>>24)&255,(l>>>16)&255,(l>>>8)&255,l&255);
 for(o=0;o<m.length;o+=64){for(t=0;t<16;t++)w[t]=(m[o+4*t]<<24)|(m[o+4*t+1]<<16)|(m[o+4*t+2]<<8)|m[o+4*t+3];
  for(t=16;t<64;t++){var x=w[t-15],y=w[t-2];w[t]=(w[t-16]+(t55r(x,7)^t55r(x,18)^(x>>>3))+w[t-7]+(t55r(y,17)^t55r(y,19)^(y>>>10)))|0}
  var a=H[0],c=H[1],d=H[2],e=H[3],f=H[4],g=H[5],h=H[6],k=H[7];
  for(t=0;t<64;t++){var t1=(k+(t55r(f,6)^t55r(f,11)^t55r(f,25))+((f&g)^(~f&h))+T55K[t]+w[t])|0,t2=((t55r(a,2)^t55r(a,13)^t55r(a,22))+((a&c)^(a&d)^(c&d)))|0;k=h;h=g;g=f;f=(e+t1)|0;e=d;d=c;c=a;a=(t1+t2)|0}
  H[0]=(H[0]+a)|0;H[1]=(H[1]+c)|0;H[2]=(H[2]+d)|0;H[3]=(H[3]+e)|0;H[4]=(H[4]+f)|0;H[5]=(H[5]+g)|0;H[6]=(H[6]+h)|0;H[7]=(H[7]+k)|0}
 var r=[];for(i=0;i<8;i++)r.push((H[i]>>>24)&255,(H[i]>>>16)&255,(H[i]>>>8)&255,H[i]&255);return r}
function t55hmac(k,m){var i,a=[],b=[];for(i=0;i<64;i++){var x=i<k.length?k[i]:0;a.push(x^0x36);b.push(x^0x5c)}return t55sha(b.concat(t55sha(a.concat(m))))}
function t55bytes(s){s=unescape(encodeURIComponent(s));var r=[];for(var i=0;i<s.length;i++)r.push(s.charCodeAt(i));return r}
function t55hex(b){var s='';for(var i=0;i<b.length;i++)s+=(b[i]<16?'0':'')+b[i].toString(16);return s}
(function(){var h=location.hash.slice(1);if(!/^[A-Za-z0-9_-]{43}$/.test(h))h='';
var K=t55sha(t55bytes(h)),of=window.fetch?window.fetch.bind(window):null,nums=[],numsT=0,pend=null;
window.T55H=K;window.T55hmac=t55hmac;window.T55bytes=t55bytes;
function deNum(p){return p.indexOf('/e/')==0?'/e/api/num':'/s/api/num'}
function deCero(){if(!document.hidden)pend=null}document.addEventListener('visibilitychange',deCero);window.addEventListener('online',deCero);
function suelta(q,s){return !s?q:new Promise(function(ok,no){function ya(){no(new Error('abort'))}if(s.aborted)return ya();s.addEventListener('abort',ya);q.then(ok,no)})}
function pide(u){if(pend)return pend;var ac=window.AbortController?new AbortController():null,t=setTimeout(function(){if(ac)ac.abort()},5000);
 pend=of(u+'?n=16',{cache:'no-store',signal:ac?ac.signal:undefined}).then(function(r){return r.json()}).then(function(j){clearTimeout(t);nums=j&&j.num||[];numsT=Date.now();pend=null},function(e){clearTimeout(t);pend=null;throw e});return pend}
function num(u,v){if(nums.length&&Date.now()-numsT<90000)return Promise.resolve(nums.shift());nums=[];return pide(u).then(function(){return nums.length?nums.shift():(v||0)<8?num(u,(v||0)+1):''})}
function firma(m,p,n){return t55hex(t55hmac(K,t55bytes(m+'\n'+p+'\n'+n)))}
function nuestra(u){var p;try{p=new URL(u,location.href)}catch(e){return null}if(p.origin!=location.origin)return null;var r=p.pathname+p.search;
 if(p.pathname.indexOf('/s/')!=0&&p.pathname.indexOf('/e/')!=0)return null;if(/^\/[se]\/api\/num$/.test(p.pathname))return null;return r}
if(of)window.fetch=function(u,o){o=o||{};var s=typeof u=='string'?u:u.url,d=nuestra(s);if(!d)return of(u,o);var m=(o.method||'GET').toUpperCase();
 function va(otra){return suelta(num(deNum(d)),o.signal).then(function(n){var hd={},k;if(o.headers)for(k in o.headers)hd[k]=o.headers[k];hd['X-Rocola-Num']=n;hd['X-Rocola-Firma']=firma(m,d,n);
  var o2={};for(k in o)o2[k]=o[k];o2.headers=hd;return of(s,o2)}).then(function(r){if(r.status==428&&!otra){nums=[];return va(true)}return r})}
 return va(false)};
var xo=XMLHttpRequest.prototype.open,xs=XMLHttpRequest.prototype.send;
XMLHttpRequest.prototype.open=function(m,u){this.t55=[String(m).toUpperCase(),nuestra(String(u))];return xo.apply(this,arguments)};
XMLHttpRequest.prototype.send=function(b){var x=this,a=x.t55;if(!a||!a[1])return xs.call(x,b);
 num(deNum(a[1])).then(function(n){x.setRequestHeader('X-Rocola-Num',n);x.setRequestHeader('X-Rocola-Firma',firma(a[0],a[1],n));xs.call(x,b)},function(){xs.call(x,b)})};
var rs=history.replaceState;if(rs&&h)history.replaceState=function(s,t,u){if(u!=null)u=String(u).split('#')[0]+'#'+h;return rs.call(history,s,t,u)};
})();
</script>
""";
        // la pagina segura: la MISMA de siempre (no lleva nada del telefono) con el script de la firma delante
        internal static string Pagina()
        {
            // (la 59) con el celular nuevo, su pagina, con la firma en el sitio que ella deja
            if (RocolaOsC59.Activa && RocolaOsC59.Pagina != null) { string nueva = RocolaOsC59.Pagina(); if (nueva != null) return nueva.Replace("<!--firma-->", FirmaJs); }
            string p = RocolaOsTelefonoPagina.Principal();
            int i = p.IndexOf("<div class=\"barra\">", StringComparison.Ordinal);
            return i < 0 ? p : p.Substring(0, i) + FirmaJs + p.Substring(i);
        }
        // el manifiesto de /s/ va SIN start_url: el icono abre la direccion con la que se agrego (con su «#»)
        internal static string Manifiesto { get { return RocolaOsTelefonoPagina.Manifiesto.Replace("\"start_url\":\"./\",", ""); } }
        // la de enlazar segura: la de siempre, sin la provisional dentro (la lee del «#»), firmando «enlaza» y yendo a /s/ con la llave en el «#»
        internal static string PaginaEnlaza()
        {
            string p = RocolaOsTelefonoPagina.PaginaEnlaza("");
            p = p.Replace("if(x[0]==200&&x[1].llave){", "if(x[0]==200&&x[1].seguro){location.replace('/s/?nuevo=1'+location.hash);return}if(x[0]==200&&x[1].llave){");
            int i = p.IndexOf("<h1", StringComparison.Ordinal);   // (sin «>»: el titulo del celular nuevo lleva estilo)
            return i < 0 ? p : p.Substring(0, i) + FirmaJs + p.Substring(i);
        }

        // ================================================================== T2: el QR del encargado para la pagina del dueno (cifrado si el dueno es seguro)
        // bits del QR, renglon por renglon, el primero en el bit alto; con la llave, cada bloque de 32 bytes se mezcla con HMAC(llave, "qr\n"+numero+"\n"+i)
        internal static string QrHex(bool[,] m, byte[] llave, string num)
        {
            int n = m.GetLength(0); byte[] b = new byte[(n * n + 7) / 8];
            for (int y = 0, k = 0; y < n; y++) for (int x = 0; x < n; x++, k++) if (m[y, x]) b[k >> 3] |= (byte)(0x80 >> (k & 7));
            if (llave != null)
                for (int i = 0; i * 32 < b.Length; i++)
                {
                    byte[] f = HMACSHA256.HashData(llave, Encoding.UTF8.GetBytes("qr\n" + num + "\n" + i.ToString(CultureInfo.InvariantCulture)));
                    for (int j = 0; j < 32 && i * 32 + j < b.Length; j++) b[i * 32 + j] ^= f[j];
                }
            return Convert.ToHexString(b).ToLowerInvariant();
        }
    }

    internal static partial class RocolaOsTelefonoServidor
    {
        private static void Json401(NetworkStream ns) { Envia(ns, 401, "text/plain; charset=utf-8", Bytes("401")); }

        // (la 55, T1) /e/ con un QR seguro vigente, y /s/...: devuelve false si no es suyo (y entonces todo sigue como en la base)
        private static bool RutaSegura(NetworkStream ns, Peticion p, string[] s, string ip, out Action despues)
        {
            despues = null;
            if (s.Length >= 1 && s.Length <= 3 && s[0] == "e" && RocolaOsTelefono.ProvisionalSegura)
            {
                if (s.Length == 1 && p.Metodo == "GET")
                {
                    if (!p.Ruta.EndsWith("/", StringComparison.Ordinal)) { Envia(ns, 301, "text/plain; charset=utf-8", Bytes(""), "Location: /e/\r\n"); return true; }
                    Envia(ns, 200, "text/html; charset=utf-8", Bytes(RocolaOsTelSeguro.PaginaEnlaza())); return true;
                }
                if (s.Length == 3 && s[1] == "api" && s[2] == "num" && p.Metodo == "GET") { Envia(ns, 200, "application/json; charset=utf-8", Bytes(RocolaOsTelSeguro.Nums(p.Q))); return true; }
                if (s.Length == 2 && s[1] == "enlaza" && p.Metodo == "POST")
                {
                    byte[] msg, firma;
                    if (!RocolaOsTelSeguro.Mensaje(p.Metodo, p.Destino, p.Num, p.Firma, out msg, out firma)) { RocolaOsTelefono.Fallo(ip, p.Ajena); Json401(ns); return true; }
                    if (!RocolaOsTelSeguro.NumVale(p.Num, false)) { Envia(ns, 428, "application/json; charset=utf-8", Bytes("{\"mensaje\":\"Vuelve a intentarlo.\"}")); return true; }
                    string nom; if (!p.Q.TryGetValue("nombre", out nom)) nom = "";
                    int cod; string texto;
                    if (!RocolaOsTelefono.EnlazaSegura(msg, firma, nom, out cod, out texto))
                    {
                        if (cod == 401) RocolaOsTelefono.Fallo(ip, p.Ajena);
                        Envia(ns, cod, "application/json; charset=utf-8", Bytes("{\"mensaje\":" + Q(texto ?? "") + "}")); return true;
                    }
                    RocolaOsTelSeguro.NumVale(p.Num, true);
                    Envia(ns, 200, "application/json; charset=utf-8", Bytes("{\"seguro\":true}")); return true;
                }
                return false;
            }
            if (s.Length >= 1 && s[0] == "s")
            {
                if (!RocolaOsTelSeguro.Vivo) return false;   // (como en la base: 404)
                string resto = string.Join("/", s, 1, s.Length - 1);
                bool barra = p.Ruta.EndsWith("/", StringComparison.Ordinal);
                if (p.Metodo == "GET")
                    switch (resto)
                    {
                        // (lo que no lleva nada del telefono va sin firma: la pagina, el manifiesto, los iconos y los numeros)
                        case "":
                            if (!barra) { Envia(ns, 301, "text/plain; charset=utf-8", Bytes(""), "Location: /s/\r\n"); return true; }
                            EnviaPagina(ns, p, RocolaOsTelSeguro.Pagina()); return true;
                        case "manifest.webmanifest": Envia(ns, 200, "application/manifest+json; charset=utf-8", Bytes(RocolaOsTelSeguro.Manifiesto)); return true;
                        case "icono-192.png": Envia(ns, 200, "image/png", RocolaOsC59.Activa && RocolaOsC59.Icono != null ? RocolaOsC59.Icono(192) : RocolaOsTelefonoPagina.Icono(192)); return true;
                        case "icono-512.png": Envia(ns, 200, "image/png", RocolaOsC59.Activa && RocolaOsC59.Icono != null ? RocolaOsC59.Icono(512) : RocolaOsTelefonoPagina.Icono(512)); return true;
                        case "api/num": Envia(ns, 200, "application/json; charset=utf-8", Bytes(RocolaOsTelSeguro.Nums(p.Q))); return true;
                    }
                RocolaOsTelefonoEnlazado tel;
                bool firmada = p.Num.Length > 0 || p.Firma.Length > 0;
                if (!firmada && p.Metodo == "GET" && RocolaOsTelSeguro.EsDePase(resto))
                {
                    tel = RocolaOsTelSeguro.PorPase(p.Cookie);
                    if (tel == null) { Json401(ns); return true; }   // (la 65) un pase viejo no es una llave falsa y no cuenta como intento: con el telefono bloqueado mas de 10 minutos la pagina pide sus portadas con el de antes (cada una, varias veces) y a las 10 se le cerraba la puerta 60 s a todo. Adivinar un pase no se puede (son al azar y duran 10 minutos)
                }
                else
                {
                    byte[] msg, firma;
                    tel = RocolaOsTelSeguro.Mensaje(p.Metodo, p.Destino, p.Num, p.Firma, out msg, out firma) ? RocolaOsTelefono.ValidaFirma(msg, firma) : null;
                    if (tel == null) { System.Threading.Interlocked.Increment(ref RocolaOsTelSeguro.Rechazadas); RocolaOsTelefono.Fallo(ip, p.Ajena); Json401(ns); return true; }
                    if (!RocolaOsTelSeguro.NumVale(p.Num, true))
                    {
                        System.Threading.Interlocked.Increment(ref RocolaOsTelSeguro.Repetidas);
                        Envia(ns, 428, "application/json; charset=utf-8", Bytes("{\"error\":\"Esa orden ya llegó o es vieja. Vuelve a intentarlo.\"}")); return true;
                    }
                    System.Threading.Interlocked.Increment(ref RocolaOsTelSeguro.Firmadas);
                    if (p.Metodo == "GET" && resto == "api/estado")
                    {
                        Envia(ns, 200, "application/json; charset=utf-8", Json(tel.Nombre, CuerpoDeEstado(tel, true)), RocolaOsTelSeguro.PaseNuevo(tel, p.Cookie));
                        return true;
                    }
                }
                RutaDeTelefono(ns, p, tel, resto, "/s/", barra, out despues);
                return true;
            }
            return false;
        }

        // (la 55, T2) «Agregar teléfono de encargado» desde el telefono de un DUENO: la orden corre en el hilo de la pantalla (con su tope); el QR lo arma la rocola
        private static void AgregaEncargado(NetworkStream ns, Peticion p, RocolaOsTelefonoEnlazado tel, bool porS)
        {
            const string J = "application/json; charset=utf-8";
            if (!RocolaOsTelSeguro.RolesActiva) { Envia(ns, 404, J, Bytes("{\"error\":\"Los teléfonos de encargado están apagados en esta rocola.\"}")); return; }
            bool seguroVia = p.Num.Length > 0 && tel.Seguro;
            if (RocolaOsTelSeguro.Encendida && !seguroVia) { Envia(ns, 409, J, Bytes("{\"error\":\"Primero vuelve a enlazar este teléfono (Ctrl+F3 → Teléfono): así el QR del encargado no viaja por el WiFi.\"}")); return; }
            int cod; string mal; Action nada;
            string c = RocolaOsTelefonoMando.Ejecuta(tel.Nombre, "api/t55/encargado", p.Q, out cod, out mal, out nada);
            if (c == null) { Envia(ns, cod == RocolaOsTelefonoMando.Sigue ? 503 : cod, J, Bytes("{\"error\":" + Q(mal ?? "") + "}")); return; }
            string prov = RocolaOsTelefono.ProvisionalDe(tel.Nombre), url = prov == null ? null : RocolaOsTelefono.UrlDeEnlace(prov);
            if (url == null) { Envia(ns, 409, J, Bytes("{\"error\":\"La rocola no tiene red: sin ella no se puede enlazar un teléfono.\"}")); return; }
            bool[,] m = RocolaOsQr.Codifica(url, RocolaOsQr.M);
            byte[] llave = seguroVia ? Convert.FromHexString(tel.Hash) : null;
            string nom; if (!p.Q.TryGetValue("nombre", out nom)) nom = "";
            string qr = "\"qr\":{\"n\":" + m.GetLength(0).ToString(CultureInfo.InvariantCulture) + ",\"d\":\"" + RocolaOsTelSeguro.QrHex(m, llave, p.Num) + "\",\"cifrado\":" + (llave != null ? "true" : "false")
                + ",\"num\":" + Q(p.Num) + ",\"seg\":" + RocolaOsTelefono.SegundosProvisional.ToString(CultureInfo.InvariantCulture) + ",\"nombre\":" + Q(RocolaOsTelefono.LimpiaNombre(nom)) + (RocolaOsTelefono.HayEncargado(nom) ? ",\"ya\":true" : "") + "},";
            Envia(ns, 200, J, Json(tel.Nombre, qr + RocolaOsTelSeguro.DelTelefono(tel, porS) + c));   // (la 59, ERRORES-59 punto 13: con lo de este telefono, como api/estado)
        }
    }

    public partial class Form1
    {
        // (la 55, T2) en el hilo de la pantalla: el telefono «nombre» (un dueno: el servidor ya lo comprobo) pide un QR para un encargado
        internal string RocolaOsT55Encargado(string nombre, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            if (!RocolaOsTelSeguro.RolesActiva) { codigo = 404; mal = "Los teléfonos de encargado están apagados en esta rocola."; return null; }
            string nom; if (!q.TryGetValue("nombre", out nom)) nom = "";
            string motivo; string k = RocolaOsTelefono.NuevaProvisionalEncargado(nombre, nom, out motivo);
            if (k == null) { codigo = motivo != null && motivo.StartsWith("Escribe", StringComparison.Ordinal) ? 400 : 409; mal = motivo; return null; }
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "el telefono «" + nombre + "» pidio un QR para enlazar al encargado «" + RocolaOsTelefono.LimpiaNombre(nom) + "» (dura 10 minutos y sirve una vez)");
            return RocolaOsTelefonoCuerpo();
        }
    }
}
