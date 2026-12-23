// ROCOLA OS: LO QUE QUEDA DE LA HOJITA «SPOTIFY» DE LA ANTIGUA VENTANA DE CTRL+F4 (mejora que el dueno eligio el 27-11-2026; FASE11_hoja-spotify.md): lo que
// la rocola sabe de Spotify en un momento, para verlo de un vistazo en Ctrl+F3 -> Spotify (RocolaOs.UnicaSpotify.cs; la hoja interior «Spotify, con detalle»
// trae lo demas). Se arma aqui (RocolaOsSpotifyArmaVista) para poder probarlo:
//   SOLOIST Y LA CUENTA: el programa de Spotify (fase del vigilante rocola-soloist, su version, cuando caduca y cuantos dias le quedan), si la
//     rocola esta conectada a el, si esta emparejado (sesion), la bocina, lo que hace; y la API web (llave de la app, cuenta, bien o mal, el
//     ultimo codigo, 429, peticiones de la ultima hora, el ultimo exito).
//   LO PEDIDO: cobradas, devueltas, no pedidas y en cola de esta sesion, y las ultimas canciones de Spotify (acabadas o devueltas y por que;
//     salen de la bitacora de Spotify, rocola_spotify.txt, sus ultimas lineas).
//   LA CACHE: la memoria en disco de lo que contesto Spotify (RocolaOs.SpotifyCatalogoMemoria.cs): aciertos, archivos y peso.
// NUNCA se ensena una llave ni nada de la cuenta (no lee los archivos de las llaves).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Rocola
{
    // lo que la hoja sabe de Spotify en un momento (se arma en un lugar para poder probarlo y no dibujar con datos a medias)
    internal sealed class RocolaOsSpotifyVista
    {
        internal bool Encendido, Ws, Sesion, Activa;
        internal string Fase = "-", Version = "", Caduca = "", Dias = "", Dispositivo = "", Reproduce = "";
        internal string Api = "-"; internal bool Llave, Cuenta;
        internal string UltimoCodigo = "-", Peticiones60 = "-", Ultimo429 = "-", UltimoExito = "-", FrenaS = "0";
        internal long Cobradas, Devueltas, NoPedidas, EnCola;
        internal List<string[]> Ultimas = new List<string[]>();   // {hora, cuenta (acabo/DEVUELTA/NO PEDIDO), titulo, detalle}
        internal long CacheAciertos, CacheVencidas, CacheSinNada, CacheGuardadas, CacheBytes; internal int CacheArchivos; internal bool CacheDisco;
    }

    public partial class Form1
    {

        private const int SpotifyUltimasMax = 7;
        // (27-11-2026, peticion del dueno) las paginas por letra de la pared: de 10 en 10 hasta 100 y de 50 en 50 hasta 1000 (29 pasos); 100 de fabrica
        internal const string SpotifyClavePaginas = "pared_paginas";

        private static Dictionary<string, string> RocolaOsSpotifyClaves(string texto)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            if (texto == null) return d;
            foreach (string l in texto.Split('\n'))
            {
                int i = l.IndexOf('=');
                if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1).Trim();
            }
            return d;
        }
        private static string RocolaOsSpotifyLeeEstadoVigilante()
        {
            try { return File.ReadAllText(RocolaOs.Run("rocola-soloist/estado")); } catch { return null; }
        }
        // las ultimas lineas de la bitacora de Spotify que dicen como acabo una pedida: «FECHA HORA  acabo URI (TITULO): MOTIVO, sono S s ...»
        private static readonly Regex SpotifyLineaFin = new Regex(@"^\d{4}-\d\d-\d\d (\d\d:\d\d):\d\d  (acabo|DEVUELTA) spotify:\S+ \((.*?)\): (.*?), sono ([0-9.]+) s", RegexOptions.CultureInvariant);
        private static readonly Regex SpotifyLineaNoPedido = new Regex(@"^\d{4}-\d\d-\d\d (\d\d:\d\d):\d\d  NO PEDIDO: Soloist .*?«[^»]*» \((.*?)\)", RegexOptions.CultureInvariant);
        internal static List<string[]> RocolaOsSpotifyUltimasDeBitacora(string ruta, int max)
        {
            List<string[]> r = new List<string[]>();
            try
            {
                string[] ls;
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long ini = Math.Max(0, fs.Length - 160 * 1024);
                    fs.Seek(ini, SeekOrigin.Begin);
                    byte[] b = new byte[fs.Length - ini];
                    int n = 0, k;
                    while (n < b.Length && (k = fs.Read(b, n, b.Length - n)) > 0) n += k;
                    string t = Encoding.UTF8.GetString(b, 0, n);
                    ls = t.Split('\n');
                    if (ini > 0 && ls.Length > 0) ls[0] = "";   // (la primera puede venir cortada)
                }
                for (int i = ls.Length - 1; i >= 0 && r.Count < max; i--)
                {
                    string l = ls[i].TrimEnd('\r');
                    Match m = SpotifyLineaFin.Match(l);
                    if (m.Success) { r.Add(new[] { m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value + ", " + m.Groups[5].Value + " s" }); continue; }
                    m = SpotifyLineaNoPedido.Match(l);
                    if (m.Success) r.Add(new[] { m.Groups[1].Value, "NO PEDIDO", m.Groups[2].Value, "sin cobrar: Soloist toco algo que la rocola no pidio" });
                }
            }
            catch { }
            return r;
        }
        // (27-11-2026, revision) lo leido de disco se recuerda: la hoja arma la vista cada 0,5 s EN EL HILO DE LA PANTALLA. El archivo del vigilante y la
        // cola de 160 KB de la bitacora (dos regex por linea) se vuelven a leer solo cada 5 s o si cambio su tamano o su fecha (un FileInfo por vuelta)
        private const long SpotifyReleeMs = 5000;
        private static readonly object spotifyMemoVista = new object();
        private static string spotifyVigTexto; private static long spotifyVigMs = long.MinValue / 2, spotifyVigLargo = -1, spotifyVigTicks;
        private static List<string[]> spotifyUltimas; private static long spotifyUltMs = long.MinValue / 2, spotifyUltLargo = -1, spotifyUltTicks; private static string spotifyUltRuta;
        private static bool SpotifyCambio(string ruta, ref long largo, ref long ticks)
        {
            long l = -1, t = 0;
            try { FileInfo fi = new FileInfo(ruta); if (fi.Exists) { l = fi.Length; t = fi.LastWriteTimeUtc.Ticks; } } catch { }
            bool c = l != largo || t != ticks;
            largo = l; ticks = t;
            return c;
        }
        private static string RocolaOsSpotifyVigilanteMemo()
        {
            lock (spotifyMemoVista)
            {
                long ahora = Environment.TickCount64;
                bool cambio = SpotifyCambio(RocolaOs.Run("rocola-soloist/estado"), ref spotifyVigLargo, ref spotifyVigTicks);
                if (cambio || ahora - spotifyVigMs >= SpotifyReleeMs) { spotifyVigTexto = RocolaOsSpotifyLeeEstadoVigilante(); spotifyVigMs = ahora; }
                return spotifyVigTexto;
            }
        }
        private static List<string[]> RocolaOsSpotifyUltimasMemo(string ruta, int max)
        {
            lock (spotifyMemoVista)
            {
                long ahora = Environment.TickCount64;
                bool cambio = SpotifyCambio(ruta, ref spotifyUltLargo, ref spotifyUltTicks) || !string.Equals(ruta, spotifyUltRuta, StringComparison.Ordinal);
                if (cambio || spotifyUltimas == null || ahora - spotifyUltMs >= SpotifyReleeMs) { spotifyUltimas = RocolaOsSpotifyUltimasDeBitacora(ruta, max); spotifyUltMs = ahora; spotifyUltRuta = ruta; }
                return new List<string[]>(spotifyUltimas);
            }
        }
        // todo junto, sin dibujar (lo lee la hoja cada segundo y la prueba)
        internal static RocolaOsSpotifyVista RocolaOsSpotifyArmaVista()
        {
            RocolaOsSpotifyVista v = new RocolaOsSpotifyVista();
            v.Encendido = RocolaOsSpotify.Encendido;
            RocolaOsSpotifyEstado e = RocolaOsSpotify.Estado;
            v.Ws = e.Ws; v.Sesion = e.Sesion; v.Activa = e.Activa; v.Dispositivo = e.Dispositivo ?? ""; v.Reproduce = e.Status ?? "";
            Dictionary<string, string> vg = RocolaOsSpotifyClaves(RocolaOsSpotifyVigilanteMemo());
            string x;
            if (vg.TryGetValue("fase", out x) && x.Length > 0) v.Fase = x;
            if (vg.TryGetValue("version", out x)) v.Version = x;
            if (vg.TryGetValue("caduca", out x)) v.Caduca = x;
            if (vg.TryGetValue("dias", out x)) v.Dias = x;
            Dictionary<string, string> api = RocolaOsSpotifyClaves(RocolaOsSpotifyCatalogoApi.TextoEstado());
            if (api.TryGetValue("api", out x)) v.Api = x;
            v.Llave = api.TryGetValue("llave", out x) && x == "si"; v.Cuenta = api.TryGetValue("cuenta", out x) && x == "si";
            if (api.TryGetValue("ultimo_codigo", out x)) v.UltimoCodigo = x;
            if (api.TryGetValue("peticiones_60min", out x)) v.Peticiones60 = x;
            if (api.TryGetValue("ultimo_429", out x)) v.Ultimo429 = x;
            if (api.TryGetValue("ultimo_exito", out x)) v.UltimoExito = x;
            if (api.TryGetValue("frena_s", out x)) v.FrenaS = x;
            v.Cobradas = RocolaOsSpotify.Cobradas; v.Devueltas = RocolaOsSpotify.Devueltas; v.NoPedidas = RocolaOsSpotify.NoPedidas; v.EnCola = RocolaOsSpotify.EnCola;
            v.Ultimas = RocolaOsSpotifyUltimasMemo(RocolaOs.Datos("rocola_spotify.txt"), SpotifyUltimasMax);
            v.CacheDisco = RocolaOsSpotifyMemoria.Activa;
            long a, ve, sn, g, b; int n;
            RocolaOsSpotifyMemoria.Numeros(out a, out ve, out sn, out g, out b, out n);
            v.CacheAciertos = a; v.CacheVencidas = ve; v.CacheSinNada = sn; v.CacheGuardadas = g; v.CacheBytes = b; v.CacheArchivos = n;
            return v;
        }
        private static string RocolaOsSpotifyFase(string f)
        {
            switch (f)
            {
                case "corriendo": return "en marcha";
                case "arrancando": return "arrancando";
                case "bajando": return "bajando uno nuevo";
                case "sin_llave": return "esperando su llave";
                case "sin_programa": return "sin programa (sin internet o sin bajarlo)";
                case "caducado": return "CADUCÓ (se baja otro)";
                case "esperando": return "esperando";
                case "parado": return "parado";
                case "-": return "sin vigilante";
                default: return f;
            }
        }
        private static string RocolaOsSpotifyApiDice(RocolaOsSpotifyVista v)
        {
            switch (v.Api)
            {
                case "bien": return "bien";
                case "frena": return "Spotify frena (429)" + (v.FrenaS != "0" && v.FrenaS.Length > 0 ? ", " + v.FrenaS : "");
                case "sin_red": return "sin red (se vuelve a probar sola)";
                case "falla": return "falla";
                case "sin_llave": return "sin su llave";
                default: return v.Api;
            }
        }
        private static string RocolaOsSpotifyCorta(string s, int max)
        {
            s = (s ?? "").Replace('\r', ' ').Replace('\n', ' ');
            return s.Length <= max ? s : s.Substring(0, RocolaOsCorte.Sano(s, Math.Max(1, max - 1))) + "…";
        }
        // (30-11-2026) SOLO PARA LA PANTALLA: coma decimal («201,0 s», «711,9 MB»); la bitacora y las pruebas siguen con punto
        private static readonly Regex SpotifyPuntoDecimal = new Regex(@"(?<=\d)\.(?=\d)", RegexOptions.CultureInvariant);
        private static string RocolaOsSpotifyComa(string s) { return SpotifyPuntoDecimal.Replace(s ?? "", ","); }
        // lo mismo con los motivos de la bitacora (Motivos de RocolaOs.Spotify.cs, escritos sin tildes porque van tal cual al archivo): el texto de la
        // pantalla lleva tildes. Las mas largas primero; lo que no esta en la tabla se queda como viene.
        private static readonly string[][] SpotifyMotivosPantalla = {
            new[] { "Soloist paso a otra", "Soloist pasó a otra" }, new[] { "dejo de ser la bocina activa", "dejó de ser la bocina activa" },
            new[] { "perdio la sesion", "perdió la sesión" }, new[] { "el WebSocket se cayo mas de", "el WebSocket se cayó más de" },
            new[] { "el anillo sin sonido mas de", "el anillo sin sonido más de" }, new[] { "no empezo en", "no empezó en" },
            new[] { "Soloist no empezo", "Soloist no empezó" }, new[] { "la rocola la corto", "la rocola la cortó" }, new[] { "se paro", "se paró" },
            new[] { "Soloist toco algo que la rocola no pidio", "Soloist tocó algo que la rocola no pidió" }, new[] { "termino", "terminó" },
            new[] { "sin sesion", "sin sesión" }, new[] { ", sono ", ", sonó " } };
        private static string RocolaOsSpotifyDetallePantalla(string d)
        {
            d = d ?? "";
            for (int i = 0; i < SpotifyMotivosPantalla.Length; i++) d = d.Replace(SpotifyMotivosPantalla[i][0], SpotifyMotivosPantalla[i][1]);
            return RocolaOsSpotifyComa(d);
        }
        private static string RocolaOsSpotifyPeso(long bytes)
        {
            if (bytes < 1024) return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#", CultureInfo.InvariantCulture) + " KB";
            if (bytes < 1073741824L) return (bytes / 1048576.0).ToString("0.#", CultureInfo.InvariantCulture) + " MB";
            return (bytes / 1073741824.0).ToString("0.#", CultureInfo.InvariantCulture) + " GB";
        }

    }
}
