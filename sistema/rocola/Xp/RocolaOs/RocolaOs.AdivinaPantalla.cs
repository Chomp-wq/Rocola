// «NO ME ACUERDO QUIEN CANTA»: LA PARTIDA EN LA ROCOLA (aprobada por el dueno el 22-12-2026). Va en el globo de la estrella, desde el menu del
// boton rojo (cuarta opcion) y desde la pregunta de ROJO + flecha. Las cuentas en RocolaOs.Adivina.cs, el dibujo en RocolaOs.AdivinaPinta.cs.
// Ganchos: g2400 (el globo en AsistentePanelRect), g2401 y g2402 (la estrella chica), g2403 (botones), g2404 (45 s y el acierto), g2405 (sin el
// latido del verde de XP). Con `adivina`=0 nada de esto se abre.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private enum AdvP { Cargando, Pregunta, Ocho, Rendida, Acierto }
        private const int AdvRebote = 300, AdvAciertoMs = 1300;

        private bool advOn, advOcupado, advDelRojo;
        private int advInicio, advTipo, advSeq, advGen, advElegido;
        private AdvP advP;
        private long advListoMs, advAbrirMs;
        private RocolaOsAdivinaTabla advTabla;
        private RocolaOsAdivinaPartida advPartida;
        private RocolaOsAdivinaCuentas advCuentas;
        private RocolaOsAdivinaFotoMusica advFoto;
        private bool advSpotify;
        private readonly Stack<int> advSel = new Stack<int>();
        private RocolaOsAdvVista advVista;
        private SKBitmap advBase;
        // el globo con lo elegido se arma en un hilo de fondo: advPide = lo que marco el cliente, advHecho = el ya armado (de advHechoSel)
        private SKBitmap advHecho;
        private int advPide, advHechoSel;
        private Album advDisco;                 // el disco abierto desde la partida (ROJO vuelve a las 8)

        private static bool advEnMenu, advEnPregunta;   // ¿el menu o la pregunta de ahora ofrecen la partida?
        internal static bool RocolaOsAdvEnMenu { get { return advEnMenu; } }
        internal static bool RocolaOsAdvEnPregunta { get { return advEnPregunta; } }

        private bool RocolaOsAdvSpotifyListo()
        { return RocolaOsSpotifyCatalogoVa && RocolaOsSpotifyCatalogoApi.HayLlave && RocolaOsSpDisp.Disponible; }

        // ¿se ofrece? Encendida, con algo que poner, sin video y con la tabla (o cargandose)
        private bool RocolaOsAdvOfrece()
        {
            if (!RocolaOsAdivina.Encendida || videoOn || libBuilding) return false;
            // ni dentro de lo del buscador ni con un disco abierto (con ROJO + ABAJO la pregunta tambien sale ahi)
            if (searchOpen || RocolaOsEnLoDelBuscador() || panelSongs != null && panelSongs.Visible) return false;
            RocolaOsAdivina.Prepara();
            RocolaOsAdivinaTabla t = RocolaOsAdivina.Tabla;
            if (RocolaOsAdivina.Fallo || t != null && t.Artistas.Count == 0) return false;
            return searchIndex != null && searchIndex.Count > 0 || RocolaOsAdvSpotifyListo();
        }

        internal bool RocolaOsAdvAbierta { get { return advOn && asistenteVisible && asistenteInicioTick == advInicio && asistenteMision == 0; } }
        private bool RocolaOsAdvPintando { get { return RocolaOsAdvAbierta && advP != AdvP.Cargando && advVista != null; } }

        // para AsistentePanelRect y la estrella: 0 el globo de siempre, 1 el de las preguntas, 2 las 8 portadas
        internal static int RocolaOsAdvTipo
        { get { Form1 f = RocolaOs.LaRocola; return f != null && f.advTipo != 0 && f.advInicio == f.asistenteInicioTick ? f.advTipo : 0; } }
        internal static bool RocolaOsAdvRejilla { get { return RocolaOsAdvTipo == 2; } }

        // para las pruebas (ROCOLA_ESTADO_EN)
        internal void RocolaOsAdvEstado(StringBuilder sb)
        {
            sb.Append("adivina=").Append(RocolaOsAdvAbierta ? advP.ToString() : "0").Append(" sel:").Append(asistenteSeleccion);
            if (advPartida != null) sb.Append(" preguntas:").Append(advPartida.Preguntas).Append(" ronda:").Append(advPartida.Ronda);
            sb.Append(" ocupado:").Append(advOcupado ? 1 : 0).Append(" opciones:").Append(advVista == null ? 0 : advVista.Opciones.Length).Append(" menu:").Append(advEnMenu ? 1 : 0).Append('\n');
            if (RocolaOsAdvAbierta && advP == AdvP.Ocho && advPartida != null)
                foreach (int i in advPartida.Ocho() ?? new int[0]) sb.Append("ocho=").Append(advTabla.Artistas[i].Nombre).Append('\n');
        }

        // ================================================================ empezar
        private void RocolaOsAdvEmpieza(bool delRojo)
        {
            RocolaOsAdvSuelta();
            advOn = true; advDelRojo = delRojo; advInicio = asistenteInicioTick; advP = AdvP.Cargando; advTipo = 0;
            asistenteActividadTick = Environment.TickCount;
            advSel.Clear(); advPartida = null; advDisco = null;
            int gen = ++advGen;
            RocolaOsAdivina.Prepara();
            Stopwatch sw = Stopwatch.StartNew();
            advFoto = RocolaOsAdivinaFoto();
            double msFoto = sw.Elapsed.TotalMilliseconds;
            advSpotify = RocolaOsAdvSpotifyListo();
            RocolaOsPgCatalogo cat = RocolaOsPgDescarga.Actual;
            byte[] datos = cat == null ? null : cat.Datos;
            RocolaOsAdivinaFotoMusica foto = advFoto; bool sp = advSpotify;
            RocolaOs.Apunta(RocolaOsAdivina.Nombre, "empieza una partida (foto de la biblioteca: " + msFoto.ToString("0.0", CultureInfo.InvariantCulture) + " ms)");
            RocolaOs.Hilo("adivina-partida", delegate
            {
                RocolaOsAdivinaTabla t = null;
                RocolaOsAdivinaCuentas c = null; RocolaOsAdivinaPartida p = null;
                try
                {
                    for (int i = 0; i < 500 && (t = RocolaOsAdivina.Tabla) == null && !RocolaOsAdivina.Fallo; i++) Thread.Sleep(10);
                    if (t != null) { c = foto.Cuentas(t, datos); p = new RocolaOsAdivinaPartida(t, c, sp, exigeId: true); }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "empezar la partida", ex); p = null; }
                RocolaOs.Encarga("adivina:empieza:" + gen.ToString(CultureInfo.InvariantCulture), delegate
                {
                    if (gen != advGen || !RocolaOsAdvAbierta) return;
                    if (p == null) { RocolaOsAdvAlMenu(); return; }
                    advTabla = t; advCuentas = c; advPartida = p;
                    rocolaOsMrMenu = false;
                    if (p.Estado == RocolaOsAdivinaEstado.Rendida) RocolaOsAdivina.Rindio(p, Environment.TickCount64);
                    RocolaOsAdvCambia(0);
                });
            });
        }

        // ================================================================ armar la pantalla que toca
        private static readonly string[][] advTextos =
        {
            new[] { "¿Quién canta?", "Un hombre", "Una mujer", "Un grupo o un dúo" },
            new[] { "¿Qué música es?", "Ranchera o mariachi", "Norteña, banda o corridos", "Balada romántica", "Cumbia o salsa", "Rock", "Pop o para bailar", "Reggaetón o rap" },
            new[] { "¿De qué época es?", "De antes de 1980", "De los 80 y 90", "De 2000 a 2015", "De ahora" },
            new[] { "¿De dónde es?", "De México", "De otro país donde hablan español", "De Estados Unidos, Inglaterra u otro" },
            new[] { "¿De qué parte de México es?", "Del norte", "De Sinaloa", "De Jalisco y el occidente", "De la capital y el centro", "De Veracruz y el sur" },
            new[] { "¿Vive todavía?", "Sí, vive", "No, ya murió" },
            new[] { "¿Salió en películas o novelas?", "Sí", "No" },
            new[] { "¿Qué se oye más?", "Mariachi", "Acordeón", "Banda con tambora", "Guitarras eléctricas", "Guitarra tranquila", "Piano o violines", "Timbales y percusión", "Teclados y ritmo para bailar" },
            new[] { "¿Cómo es su nombre?", "Una sola palabra", "Empieza con Los, La o The", "Lleva Banda, Grupo o Sonora", "Dos palabras o más", "Dos palabras o más" },
            new[] { "¿Cuántos son?", "Dos", "Tres", "Cuatro", "Cinco o más" },
            new[] { "¿Quién canta en el grupo?", "Un hombre", "Una mujer", "Los dos" },
            new[] { "¿Tiene un familiar famoso que canta?", "Sí", "No" },
            new[] { "¿Usa sombrero?", "Sí", "No" },
            new[] { "¿De qué país es?", "De España", "De Colombia", "De Puerto Rico", "De Argentina", "De otro" },
        };
        // el color de la portada dibujada segun la musica (r n b c k p u)
        private static readonly Color[] advColores = { Color.FromArgb(122, 31, 26), Color.FromArgb(31, 77, 58), Color.FromArgb(74, 29, 79), Color.FromArgb(194, 73, 29), Color.FromArgb(23, 27, 38), Color.FromArgb(28, 63, 148), Color.FromArgb(29, 16, 54) };

        private RocolaOsAdvVista RocolaOsAdvArma()
        {
            RocolaOsAdivinaPartida p = advPartida;
            RocolaOsAdvVista v = new RocolaOsAdvVista { Rojo = "regresar" };
            if (advP == AdvP.Acierto)
            {
                v.Tipo = RocolaOsAdvVista.Acierto; v.Arriba = "¡Lo encontramos!"; v.Titulo = advTabla.Artistas[advElegido].Nombre;
                return v;
            }
            RocolaOsAdivinaPregunta q = p.Pregunta();
            if (q != null)
            {
                v.Tipo = RocolaOsAdvVista.Preguntas;
                v.Arriba = p.Preguntas == 0 ? "Piensa en un cantante o grupo" : "Pregunta " + (p.Preguntas + 1).ToString(CultureInfo.InvariantCulture);
                v.Titulo = advTextos[q.Q][0];
                string[] o = new string[q.Respuestas.Length + 1];
                for (int i = 0; i < q.Respuestas.Length; i++) o[i] = advTextos[q.Q][1 + RocolaOsAdivinaQ.Indice(q.Q, q.Respuestas[i])];
                o[o.Length - 1] = "No sé";
                v.Opciones = o; v.Cerca = (float)p.Cerca;
                v.Rojo = p.Preguntas == 0 ? "regresar" : "pregunta anterior";
                return v;
            }
            int[] ocho = p.Ocho();
            if (ocho != null)
            {
                v.Tipo = RocolaOsAdvVista.Ocho; v.Titulo = p.Ronda > 0 ? "¿Y de estos?" : "¿Es alguno de estos?"; v.Arriba = "Busca al tuyo y aprieta el verde";
                int n = ocho.Length;
                v.Nombres = new string[n]; v.Canciones = new string[n]; v.Colores = new Color[n]; v.Portadas = new SKBitmap[n];
                for (int i = 0; i < n; i++)
                {
                    RocolaOsAdivinaArtista a = advTabla.Artistas[ocho[i]];
                    v.Nombres[i] = a.Nombre; v.Canciones[i] = a.Cancion ?? "";
                    int m = a.Dato[RocolaOsAdivinaQ.Musica], b = 0; while (b < 6 && (m & (1 << b)) == 0) b++;
                    v.Colores[i] = advColores[b];
                }
                return v;
            }
            v.Tipo = RocolaOsAdvVista.Rendida; v.Arriba = "Me ganaste"; v.Titulo = "No di con quién es";
            v.Opciones = new[] { "Buscarlo por su nombre", "Empezar otra vez" };
            return v;
        }

        private Size RocolaOsAdvTam(int tipo)
        { return RocolaOsAdvRect(ClientSize.Width, ClientSize.Height, tipo == RocolaOsAdvVista.Ocho ? 2 : 1).Size; }

        // la pantalla nueva se hornea en un hilo de fondo y se cambia al estar lista (mientras, los botones esperan: son milisegundos)
        private void RocolaOsAdvCambia(int sel)
        {
            if (advP != AdvP.Acierto)
                advP = advPartida.Estado == RocolaOsAdivinaEstado.Pregunta ? AdvP.Pregunta : advPartida.Estado == RocolaOsAdivinaEstado.Ocho ? AdvP.Ocho : AdvP.Rendida;
            RocolaOsAdvVista v = RocolaOsAdvArma();
            int gen = ++advGen;
            advOcupado = true;
            Size tam = RocolaOsAdvTam(v.Tipo);
            string[] portadas = null, claves = null;
            if (v.Tipo == RocolaOsAdvVista.Ocho) { portadas = RocolaOsAdvPortadas(out claves); }
            byte[] datos = v.Tipo == RocolaOsAdvVista.Ocho && RocolaOsPgDescarga.Actual != null ? RocolaOsPgDescarga.Actual.Datos : null;
            RocolaOs.Hilo("adivina-globo", delegate
            {
                SKBitmap b = null, hecho = null;
                Stopwatch sw = Stopwatch.StartNew();
                try { b = RocolaOsAdvHornea(v, tam.Width, tam.Height); hecho = RocolaOsAdvCompon(v, b, sel); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "dibujar la pantalla", ex); }
                double ms = sw.Elapsed.TotalMilliseconds;
                RocolaOs.Encarga("adivina:globo:" + gen.ToString(CultureInfo.InvariantCulture), delegate
                {
                    if (gen != advGen || !RocolaOsAdvAbierta || hecho == null) { if (b != null) b.Dispose(); if (hecho != null) hecho.Dispose(); if (gen == advGen && hecho == null) RocolaOsAdvAlMenu(); return; }
                    RocolaOsAdvPon(v, b, hecho, sel);
                    RocolaOs.Apunta(RocolaOsAdivina.Nombre, "pantalla " + v.Tipo.ToString(CultureInfo.InvariantCulture) + " de " + tam.Width + "x" + tam.Height + " horneada en " + ms.ToString("0.0", CultureInfo.InvariantCulture) + " ms (fondo)");
                    if (v.Tipo == RocolaOsAdvVista.Ocho) RocolaOsAdvTraePortadas(v, portadas, claves, datos, tam, gen);
                });
            });
        }

        private void RocolaOsAdvPon(RocolaOsAdvVista v, SKBitmap b, SKBitmap hecho, int sel)
        {
            RocolaOsAdvTira();
            advBase = b; advVista = v; advOcupado = false; rocolaOsMrMenu = false; advHecho = hecho; advHechoSel = sel;
            advTipo = v.Tipo == RocolaOsAdvVista.Ocho ? 2 : 1;
            advSeq++;
            int n = v.Tipo == RocolaOsAdvVista.Ocho ? v.Nombres.Length + 1 : Math.Max(1, v.Opciones.Length);
            asistenteSeleccion = advPide = Math.Max(0, Math.Min(n - 1, sel));
            advListoMs = Environment.TickCount64;
            asistenteActividadTick = Environment.TickCount;
            if (v.Tipo == RocolaOsAdvVista.Acierto) advAbrirMs = advListoMs + AdvAciertoMs;
            AnimaAsistente(v.Tipo == RocolaOsAdvVista.Acierto ? AsistenteGestoGpu.Credito : v.Tipo == RocolaOsAdvVista.Ocho ? AsistenteGestoGpu.Senalar
                : v.Tipo == RocolaOsAdvVista.Rendida ? AsistenteGestoGpu.Volver : AsistenteGestoGpu.Explicar);
        }

        // ---------------- las portadas de verdad: la de un disco tuyo, la del paquete del catalogo o (ya puesta) la dibujada. Sin red.
        private string[] RocolaOsAdvPortadas(out string[] claves)
        {
            int[] ocho = advPartida.Ocho();
            string[] r = new string[ocho.Length]; claves = new string[ocho.Length];
            for (int i = 0; i < ocho.Length; i++)
            {
                claves[i] = advTabla.Artistas[ocho[i]].Clave;
                List<object> l;
                if (!advFoto.Tuyos.TryGetValue(claves[i], out l)) continue;
                foreach (Album a in l) if (!string.IsNullOrEmpty(a.CoverPath)) { r[i] = a.CoverPath; break; }
            }
            return r;
        }

        private void RocolaOsAdvTraePortadas(RocolaOsAdvVista v, string[] rutas, string[] claves, byte[] datos, Size tam, int gen)
        {
            string tmp = RocolaOs.Run("adivina-portada.tmp");
            RocolaOs.Hilo("adivina-portadas", delegate
            {
                int puestas = 0, s = 0; SKBitmap b = null, hecho = null;
                RocolaOsAdvVista n = new RocolaOsAdvVista { Tipo = v.Tipo, Titulo = v.Titulo, Arriba = v.Arriba, Rojo = v.Rojo, Nombres = v.Nombres, Canciones = v.Canciones, Colores = v.Colores, Portadas = new SKBitmap[v.Nombres.Length] };
                try
                {
                    Dictionary<string, string> mb = null;
                    for (int i = 0; i < rutas.Length && gen == Volatile.Read(ref advGen); i++)
                    {
                        SKBitmap p = null;
                        if (rutas[i] != null && File.Exists(rutas[i])) p = SKBitmap.Decode(rutas[i]);
                        if (p == null && datos != null)
                        {
                            if (mb == null) mb = RocolaOsAdvMbids(datos, claves);
                            string m;
                            if (mb.TryGetValue(claves[i], out m) && RocolaOsPgPaquete.Extrae(m, tmp) > 0) { p = SKBitmap.Decode(tmp); File.Delete(tmp); }
                        }
                        if (p == null) continue;
                        puestas++;
                        n.Portadas[i] = p;
                    }
                    if (puestas > 0 && gen == Volatile.Read(ref advGen)) { b = RocolaOsAdvHornea(n, tam.Width, tam.Height); s = Volatile.Read(ref advPide); hecho = RocolaOsAdvCompon(n, b, s); }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "las portadas", ex); }
                if (hecho == null) return;
                RocolaOs.Encarga("adivina:portadas:" + gen.ToString(CultureInfo.InvariantCulture), delegate
                {
                    if (gen != advGen || !RocolaOsAdvAbierta || advVista != v) { b.Dispose(); hecho.Dispose(); return; }
                    RocolaOsAdvTira(); advBase = b; advVista = n; advHecho = hecho; advHechoSel = s;
                    asistentePanelPagina = -1;   // (se compone otra vez, sin fundido)
                });
            });
        }

        // el disco del catalogo de cada artista que tiene su portada en el paquete (el primero)
        private static Dictionary<string, string> RocolaOsAdvMbids(byte[] d, string[] claves)
        {
            Dictionary<string, string> r = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> quiero = new HashSet<string>(claves, StringComparer.Ordinal);
            string actual = null; int[] lim = new int[16];
            for (int pos = 0; pos < d.Length;)
            {
                int fin = Array.IndexOf(d, (byte)'\n', pos);
                if (fin < 0) fin = d.Length;
                if (fin - pos >= 2 && d[pos + 1] == (byte)'\t')
                {
                    int f = d[fin - 1] == (byte)'\r' ? fin - 1 : fin;
                    if (d[pos] == (byte)'A')
                    {
                        int k = RocolaOsPgCampos(d, pos, f, lim);
                        actual = null;
                        if (k > 1) { string c = RocolaOsAdivinaFotoMusica.Clave(RocolaOsPgTexto(d, lim, 1, k)); if (quiero.Contains(c) && !r.ContainsKey(c)) actual = c; }
                    }
                    else if (d[pos] == (byte)'D' && actual != null)
                    {
                        int k = RocolaOsPgCampos(d, pos, f, lim);
                        if (k > 4)
                        {
                            string m = RocolaOsPgTexto(d, lim, 4, k).Trim().ToLowerInvariant();
                            if (RocolaOsPgMbidValido(m) && RocolaOsPgPaquete.Tiene(m)) { r[actual] = m; actual = null; }
                        }
                    }
                }
                pos = fin + 1;
            }
            return r;
        }

        // ================================================================ el globo (desde RocolaOsAsistenteMenuPinta)
        private SKBitmap RocolaOsAdvGlobo(int w, int h, int sel)
        {
            SKBitmap r = advHecho;
            if (r != null && advHechoSel == sel && r.Width == w && r.Height == h) { advHecho = null; return r; }   // (quien lo recibe lo suelta)
            lock (advBase)
                if (advBase.Width != w || advBase.Height != h) { SKBitmap b = RocolaOsAdvHornea(advVista, w, h); advBase = b; }   // (cambio la pantalla)
            return RocolaOsAdvCompon(advVista, advBase, sel);
        }

        // se suelta la base y lo armado (si un hilo la esta copiando, se espera: son milisegundos)
        private void RocolaOsAdvTira()
        {
            if (advBase != null) { lock (advBase) advBase.Dispose(); advBase = null; }
            if (advHecho != null) { advHecho.Dispose(); advHecho = null; }
        }

        // el cliente marco otra: se arma en un hilo de fondo y se cambia al estar lista
        private void RocolaOsAdvMarca(int sel)
        {
            advPide = sel;
            RocolaOsAdvVista v = advVista; SKBitmap b = advBase; int gen = advGen;
            RocolaOs.Hilo("adivina-marca", delegate
            {
                SKBitmap hecho = null;
                try { lock (b) if (b.Handle != IntPtr.Zero && sel == Volatile.Read(ref advPide)) hecho = RocolaOsAdvCompon(v, b, sel); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "marcar la opcion", ex); }
                if (hecho == null) return;
                RocolaOs.Encarga("adivina:marca:" + gen.ToString(CultureInfo.InvariantCulture) + ":" + sel.ToString(CultureInfo.InvariantCulture), delegate
                {
                    if (gen != advGen || advBase != b || sel != advPide || !RocolaOsAdvAbierta) { hecho.Dispose(); return; }
                    if (advHecho != null) advHecho.Dispose();
                    advHecho = hecho; advHechoSel = sel; asistenteSeleccion = sel; asistentePanelPagina = -1;
                    AnimaAsistente(AsistenteGestoGpu.Senalar);
                });
            });
        }

        // ================================================================ g2403: los botones (ya sin repeticiones)
        private bool RocolaOsAdvTecla(Tecla kc)
        {
            if (!RocolaOsAdvAbierta) return false;
            long ahora = Environment.TickCount64;
            bool ok = IsOK(kc), rojo = IsBack(kc);
            if (advP == AdvP.Cargando) { if (rojo) RocolaOsAdvAlMenu(); return true; }
            if (advOcupado || (ok || rojo) && ahora - advListoMs < AdvRebote) return true;
            if (advP == AdvP.Acierto)
            {
                if (rojo) { advP = AdvP.Ocho; advAbrirMs = 0; RocolaOsAdvCambia(advSel.Count > 0 ? advSel.Pop() : 0); }
                return true;
            }
            if (rojo)
            {
                if (!advPartida.Atras()) { RocolaOsAdvAlMenu(); return true; }
                RocolaOsAdvCambia(advSel.Count > 0 ? advSel.Pop() : 0);
                return true;
            }
            if (ok) { RocolaOsAdvElige(); return true; }
            int s = advPide, antes = s;
            if (advP == AdvP.Ocho)
            {
                int f = advVista.Nombres.Length;
                if (s >= f) { if (IsUp(kc)) s = Math.Max(0, Math.Min(f - 1, f > 4 ? 5 : 1)); }
                else if (IsLeft(kc)) s = Math.Max(0, s - 1);
                else if (IsRight(kc)) s = Math.Min(f - 1, s + 1);
                else if (IsUp(kc)) s = s > 3 ? s - 4 : s;
                else if (IsDown(kc)) s = s + 4 < f ? s + 4 : f;
            }
            else
            {
                if (IsUp(kc) || IsLeft(kc)) s = Math.Max(0, s - 1);
                else if (IsDown(kc) || IsRight(kc)) s = Math.Min(advVista.Opciones.Length - 1, s + 1);
            }
            if (s != antes) RocolaOsAdvMarca(s);
            return true;
        }

        private void RocolaOsAdvElige()
        {
            int sel = advPide;
            long ahora = Environment.TickCount64;
            if (advP == AdvP.Pregunta)
            {
                RocolaOsAdivinaPregunta q = advPartida.Pregunta();
                advSel.Push(sel);
                advPartida.Contesta(sel < q.Respuestas.Length ? q.Respuestas[sel] : null);
            }
            else if (advP == AdvP.Ocho)
            {
                int[] o = advPartida.Ocho();
                advSel.Push(sel);
                if (sel < o.Length)
                {
                    advElegido = o[sel];
                    RocolaOsAdivina.Confirmo(advPartida, advElegido, ahora);
                    RocolaOs.Apunta(RocolaOsAdivina.Nombre, "era «" + advTabla.Artistas[advElegido].Nombre + "» (" + advPartida.Preguntas + " preguntas)");
                    advP = AdvP.Acierto;
                    RocolaOsAdvCambia(0);
                    return;
                }
                advPartida.Ninguno();
            }
            else if (advP == AdvP.Rendida)
            {
                if (sel == 0)
                {
                    CierraAsistente(); asistenteRegresando = false;
                    RocolaOsAdvSuelta();
                    OpenSearch();
                    return;
                }
                advPartida = new RocolaOsAdivinaPartida(advTabla, advCuentas, advSpotify, exigeId: true);
                advSel.Clear();
            }
            if (advPartida.Estado == RocolaOsAdivinaEstado.Rendida) RocolaOsAdivina.Rindio(advPartida, ahora);
            RocolaOsAdvCambia(0);
        }

        // ROJO en la primera pregunta: de vuelta al menu de donde salio
        private void RocolaOsAdvAlMenu()
        {
            RocolaOsAdvSuelta();
            if (!asistenteVisible) return;
            if (advDelRojo) { rocolaOsMrMenu = true; asistenteSeleccion = 3; }
            else { rocolaOsMrMenu = false; asistenteSeleccion = RocolaOsAsistenteOpciones - 1; }
            asistentePanelPagina = -1;
            asistenteActividadTick = Environment.TickCount;
            AnimaAsistente(AsistenteGestoGpu.Senalar);
        }

        private void RocolaOsAdvSuelta()
        {
            advGen++; advOn = false; advOcupado = false; advTipo = 0; advVista = null; advAbrirMs = 0;
            RocolaOsAdvTira();
        }

        // ================================================================ g2404: cada latido de la ayuda (despues de PasoDespedida)
        private int RocolaOsAdvPaso(int paso)
        {
            if (!RocolaOsAdvAbierta) return paso;
            if (advP == AdvP.Acierto && advAbrirMs != 0 && Environment.TickCount64 >= advAbrirMs) { advAbrirMs = 0; RocolaOsAdvAbreArtista(); return 0; }
            return paso == 1 ? 2 : paso;   // 45 s sin tocar: se cierra sola, sin despedida
        }

        // cada segundo (RocolaOsUsoLatido): si la ayuda se cerro, se suelta lo de la partida
        private void RocolaOsAdvLimpia() { if (advOn && !RocolaOsAdvAbierta && !AsistenteVisible) RocolaOsAdvSuelta(); }

        // ================================================================ el artista elegido: lo que la rocola ya tiene
        private void RocolaOsAdvAbreArtista()
        {
            RocolaOsAdivinaArtista a = advTabla.Artistas[advElegido];
            List<object> discos; string tuyo;
            advFoto.Tuyos.TryGetValue(a.Clave, out discos);
            List<Album> tuyos = discos == null ? null : discos.ConvertAll(x => (Album)x);
            if (!advFoto.Nombres.TryGetValue(a.Clave, out tuyo)) tuyo = a.Nombre;
            CierraAsistente(); asistenteRegresando = false;
            RocolaOsAdvSuelta();
            Album al = null;
            if (a.Id.Length > 0 && RocolaOsDoradoVa && RocolaOsAdvSpotifyListo()) al = RocolaOsSpotifyCancionesAlbum(a.Id, tuyo, null);
            else if (tuyos != null && tuyos.Count == 1) al = tuyos[0];
            else if (tuyos != null && tuyos.Count > 1) { NavigateToAlbum(tuyos[0]); RocolaOs.Apunta(RocolaOsAdivina.Nombre, "«" + a.Nombre + "»: su pared"); return; }
            if (al == null) { RocolaOs.Apunta(RocolaOsAdivina.Nombre, "«" + a.Nombre + "»: no hay que abrir"); return; }
            // como un disco abierto desde el buscador: ROJO vuelve a las 8 y a los 30 s sin tocar se cierra todo
            RocolaOsSpotifyVuelta v = new RocolaOsSpotifyVuelta { Escrito = "", Letra = currentLetter, Pagina = page, Elegido = selAlbumIndex };
            NavigateToAlbum(al); EnterAlbum(al);
            rocolaOsSpVueltaDisco = v; rocolaOsSpVueltaAlbum = al; advDisco = al;
            RocolaOs.Apunta(RocolaOsAdivina.Nombre, "abierto «" + a.Nombre + "»" + (al == (tuyos != null && tuyos.Count == 1 ? tuyos[0] : null) ? " (tu disco)" : " (Lo mejor de)"));
        }

        // REGRESAR desde ese disco (RocolaOsSpotifyDiscoRegresa): de vuelta a las 8 portadas. true = lo atendio
        private bool RocolaOsAdvRegresaDisco()
        {
            Album al = advDisco;
            RocolaOsSpotifyVuelta v = rocolaOsSpVueltaDisco;
            if (al == null || v == null || !ReferenceEquals(currentAlbum, al) || !ReferenceEquals(rocolaOsSpVueltaAlbum, al)) return false;
            advDisco = null; rocolaOsSpVueltaDisco = null; rocolaOsSpVueltaAlbum = null;
            currentLetter = v.Letra; page = v.Pagina; selAlbumIndex = v.Elegido;
            BackToAlbums(); AbortDiscTrans();
            if (!libBuilding) RefreshAlbums();
            if (advPartida == null || advPartida.Estado != RocolaOsAdivinaEstado.Ocho || !RocolaOsAdvOfrece()) return true;
            AbreAsistente();
            if (!asistenteVisible) return true;
            advOn = true; advInicio = asistenteInicioTick; advP = AdvP.Ocho; advOcupado = false;
            RocolaOsAdvVista vista = RocolaOsAdvArma();
            Size tam = RocolaOsAdvTam(vista.Tipo);
            int marcada = advSel.Count > 0 ? advSel.Pop() : 0;
            SKBitmap fondo = RocolaOsAdvHornea(vista, tam.Width, tam.Height);   // (una vez al volver del disco)
            RocolaOsAdvPon(vista, fondo, RocolaOsAdvCompon(vista, fondo, marcada), marcada);
            string[] claves; string[] rutas = RocolaOsAdvPortadas(out claves);
            RocolaOsAdvTraePortadas(vista, rutas, claves, RocolaOsPgDescarga.Actual == null ? null : RocolaOsPgDescarga.Actual.Datos, tam, advGen);
            return true;
        }

        // ================================================================ aprender: cada cancion cobrada (desde RocolaOsPedidaApunta)
        private void RocolaOsAdvPuso(PlayItem it)
        {
            try
            {
                if (advTabla == null || rocolaOsFiestaPoniendo || yaEnColaTel > 0 || it == null || it.IsVideo || it.Song == null) return;
                string artista = it.Song.Artist ?? "", otro;
                if (advFoto != null && advFoto.Alias.TryGetValue(RocolaOsAdivinaFotoMusica.Clave(artista), out otro)) artista = otro;
                if (RocolaOsAdivina.Puso(advTabla, artista, Environment.TickCount64, DateTime.Now))
                {
                    RocolaOsAdivina.Guarda(advTabla);
                    RocolaOs.Apunta(RocolaOsAdivina.Nombre, "aprendido: «" + artista + "»");
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "aprender", ex); }
        }
    }
}
