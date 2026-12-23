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
        // la de las 8 portadas, ya hecha, mientras se festeja y mientras su disco esta abierto (ROJO la pone tal cual, sin dibujar)
        private RocolaOsAdvVista advGuardada;
        private float advCerca;                                        // lo que ensena la barra (no va para atras al contestar)
        private readonly Stack<float> advCercas = new Stack<float>();
        private bool advPagado, advPorBuscar;                          // ya se cobro en su disco / se rindio y fue a buscarlo
        // el globo con lo elegido se arma en un hilo de fondo: advPide = lo que marco el cliente, advHecho = el ya armado (de advHechoSel)
        private SKBitmap advHecho;
        private int advPide, advHechoSel;
        private RocolaOsSpotifyVuelta advVuelta;   // la vuelta del disco abierto desde la partida (otro disco o cerrado = ya no es nuestro)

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
            advSel.Clear(); advCercas.Clear(); advCerca = 0; advPartida = null; RocolaOsAdvOlvidaDisco(); advPorBuscar = false;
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
                    RocolaOsAdvCambia(0);
                });
                // de una vez, mientras contesta: las portadas del catalogo (para que las 8 no tarden)
                try { if (p != null && datos != null) RocolaOsAdvMbids(t, datos); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "buscar las portadas", ex); }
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
            new[] { "¿Te suena cómo es el nombre?", "Una sola palabra", "Empieza con Los, La o The", "Lleva Banda, Grupo o Sonora", "Dos palabras o más", "Dos palabras o más" },
            new[] { "¿Cuántos son?", "Dos", "Tres", "Cuatro", "Cinco o más" },
            new[] { "¿Quién canta en el grupo?", "Un hombre", "Una mujer", "Hombre y mujer" },
            new[] { "¿Tiene un familiar famoso que canta?", "Sí", "No" },
            new[] { "¿Usa sombrero?", "Sí", "No" },
            new[] { "¿De qué país es?", "De España", "De Colombia", "De Puerto Rico", "De Argentina", "De otro" },
        };
        // el color de la portada dibujada segun la musica (r n b c k p u)
        private static readonly Color[] advColores = { Color.FromArgb(122, 31, 26), Color.FromArgb(31, 77, 58), Color.FromArgb(74, 29, 79), Color.FromArgb(194, 73, 29), Color.FromArgb(58, 66, 158), Color.FromArgb(28, 63, 148), Color.FromArgb(29, 16, 54) };

        private RocolaOsAdvVista RocolaOsAdvArma()
        {
            RocolaOsAdivinaPartida p = advPartida;
            RocolaOsAdvVista v = new RocolaOsAdvVista { Rojo = "regresar" };
            if (advP == AdvP.Acierto)
            {
                v.Tipo = RocolaOsAdvVista.Acierto; v.Arriba = "¡Lo encontramos!"; v.Titulo = advTabla.Artistas[advElegido].Nombre;
                // (su portada, la que ya se vio: una copia, la otra se queda con las 8)
                RocolaOsAdvVista o = advVista;   // (todavia la de las 8)
                int[] och = p.Ocho();
                int k = och == null ? -1 : Array.IndexOf(och, advElegido);
                if (k >= 0 && o != null && o.Portadas != null && k < o.Portadas.Length && o.Portadas[k] != null) v.Portadas = new[] { Mapas.Copia(o.Portadas[k], new Rectangle(0, 0, o.Portadas[k].Width, o.Portadas[k].Height)) };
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
                v.Opciones = o; v.Cerca = advCerca = Math.Max(advCercas.Count > 0 ? advCercas.Peek() : 0f, (float)Math.Sqrt(Math.Max(0, p.Cerca)));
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
            // al festejar se deja hecha la de las 8 con su marca, por si se vuelve
            RocolaOsAdvVista ocho = v.Tipo == RocolaOsAdvVista.Acierto && advVista != null && advVista.Tipo == RocolaOsAdvVista.Ocho ? advVista : null;
            int marcada = advPide;
            if (ocho != null) { RocolaOsAdvSueltaGuardada(); advGuardada = ocho; }
            int gen = ++advGen;
            advOcupado = true;
            AnimaAsistente(AsistenteGestoGpu.Senalar);   // (se vio el boton: mientras se arma, la estrella se mueve)
            Size tam = RocolaOsAdvTam(v.Tipo);
            string[] portadas = null, claves = null;
            if (v.Tipo == RocolaOsAdvVista.Ocho) portadas = RocolaOsAdvPortadas(out claves);
            byte[] datos = v.Tipo == RocolaOsAdvVista.Ocho && RocolaOsPgDescarga.Actual != null ? RocolaOsPgDescarga.Actual.Datos : null;
            RocolaOsAdivinaTabla tabla = advTabla;
            string tmp = RocolaOs.Run("adivina-portada-" + gen.ToString(CultureInfo.InvariantCulture) + ".tmp");
            RocolaOs.Hilo("adivina-globo", delegate
            {
                SKBitmap hecho = null;
                Stopwatch sw = Stopwatch.StartNew();
                try
                {
                    if (portadas != null) RocolaOsAdvMinis(v, portadas, claves, tabla, datos, AdvTapaLado(tam.Width, tam.Height), tmp);
                    v.Base = RocolaOsAdvHornea(v, tam.Width, tam.Height); hecho = RocolaOsAdvCompon(v, v.Base, sel);
                    if (ocho != null) lock (ocho) if (!ocho.Soltada) { if (ocho.Listo != null) ocho.Listo.Dispose(); ocho.Listo = RocolaOsAdvCompon(ocho, ocho.Base, marcada); ocho.ListoSel = marcada; }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "dibujar la pantalla", ex); }
                double ms = sw.Elapsed.TotalMilliseconds;
                RocolaOs.Encarga("adivina:globo:" + gen.ToString(CultureInfo.InvariantCulture), delegate
                {
                    if (gen != advGen || !RocolaOsAdvAbierta || hecho == null)
                    {
                        v.Suelta(); if (hecho != null) hecho.Dispose();
                        if (gen == advGen && hecho == null) RocolaOsAdvAlMenu();
                        return;
                    }
                    RocolaOsAdvPon(v, hecho, sel);
                    RocolaOs.Apunta(RocolaOsAdivina.Nombre, "pantalla " + v.Tipo.ToString(CultureInfo.InvariantCulture) + " de " + tam.Width + "x" + tam.Height + " horneada en " + ms.ToString("0.0", CultureInfo.InvariantCulture) + " ms (fondo)");
                });
            });
        }

        private void RocolaOsAdvPon(RocolaOsAdvVista v, SKBitmap hecho, int sel)
        {
            if (advVista != v) RocolaOsAdvTira();
            advVista = v; advOcupado = false; rocolaOsMrMenu = false; advHecho = hecho; advHechoSel = sel;
            advTipo = v.Tipo == RocolaOsAdvVista.Ocho ? 2 : 1;
            advSeq++;
            int n = v.Tipo == RocolaOsAdvVista.Ocho ? v.Nombres.Length + 1 : Math.Max(1, v.Opciones.Length);
            asistenteSeleccion = advPide = Math.Max(0, Math.Min(n - 1, sel));
            advListoMs = Environment.TickCount64;
            asistenteActividadTick = Environment.TickCount;
            if (v.Tipo == RocolaOsAdvVista.Acierto) advAbrirMs = advListoMs + AdvAciertoMs;
            AnimaAsistente(v.Tipo == RocolaOsAdvVista.Acierto ? AsistenteGestoGpu.Credito : v.Tipo == RocolaOsAdvVista.Ocho ? AsistenteGestoGpu.Senalar : AsistenteGestoGpu.Explicar);
        }

        // las 8 portadas otra vez, ya hechas (al volver del disco o si no habia que abrir): no se dibuja nada en el hilo de la pantalla
        private void RocolaOsAdvReabre()
        {
            RocolaOsAdvVista v = advGuardada;
            advGuardada = null;
            if (v == null) { RocolaOsAdvSinVuelta(); return; }
            if (advPartida == null || advPartida.Estado != RocolaOsAdivinaEstado.Ocho || !RocolaOsAdvOfrece()) { v.Suelta(); RocolaOsAdvSinVuelta(); return; }
            if (!RocolaOsAdvAbierta) { AbreAsistente(); if (!asistenteVisible) { v.Suelta(); return; } }
            advOn = true; advInicio = asistenteInicioTick; advP = AdvP.Ocho; advAbrirMs = 0; advGen++;
            SKBitmap hecho; int sel;
            lock (v) { hecho = v.Listo; sel = v.ListoSel; v.Listo = null; }
            if (hecho == null) { sel = 0; hecho = RocolaOsAdvCompon(v, v.Base, 0); }   // (no llego a hacerse: una copia)
            if (advSel.Count > 0) advSel.Pop();
            RocolaOsAdvPon(v, hecho, sel);
            asistentePanelPagina = -1;
        }

        // no hay a que volver (Spotify se cayo y ademas se esta releyendo la musica): el globo del «¡Lo encontramos!» se cierra; antes se quedaba puesto, sin
        // hacer caso a ningun boton, hasta cerrarse solo a los 45 s
        private void RocolaOsAdvSinVuelta()
        {
            if (!RocolaOsAdvAbierta || advP != AdvP.Acierto) return;
            RocolaOs.Apunta(RocolaOsAdivina.Nombre, "sin las 8 portadas a que volver: se cierra");
            CierraAsistente(); asistenteRegresando = false;
            RocolaOsAdvSuelta();
        }

        private void RocolaOsAdvSueltaGuardada()
        {
            if (advGuardada != null && advGuardada != advVista) advGuardada.Suelta();
            advGuardada = null;
        }
        private void RocolaOsAdvOlvidaDisco() { advVuelta = null; advPagado = false; RocolaOsAdvSueltaGuardada(); }

        // ¿se ve el disco que abrio la partida?
        internal bool RocolaOsAdvEnSuDisco
        { get { return advVuelta != null && ReferenceEquals(rocolaOsSpVueltaDisco, advVuelta) && ReferenceEquals(currentAlbum, rocolaOsSpVueltaAlbum); } }

        // ---------------- las portadas de verdad: la de un disco tuyo, la del paquete del catalogo o la dibujada. Sin red.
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

        // (en el hilo de fondo) cada portada, chica: del tamano de su casilla. La grande se suelta enseguida (la memoria se iba a 1,5 GB)
        private static void RocolaOsAdvMinis(RocolaOsAdvVista v, string[] rutas, string[] claves, RocolaOsAdivinaTabla t, byte[] datos, int lado, string tmp)
        {
            Dictionary<string, List<string>> mb = null;
            for (int i = 0; i < rutas.Length; i++)
            {
                SKBitmap p = null;
                try
                {
                    if (rutas[i] != null && File.Exists(rutas[i])) p = AdvMini(rutas[i], lado);
                    if (p == null && datos != null)
                    {
                        if (mb == null) mb = RocolaOsAdvMbids(t, datos);
                        List<string> l;
                        // (el primero de sus discos que este en el paquete: se mira cada vez, el paquete puede llegar despues)
                        string m = mb.TryGetValue(claves[i], out l) ? l.Find(RocolaOsPgPaquete.Tiene) : null;
                        if (m != null && RocolaOsPgPaquete.Extrae(m, tmp) > 0) { p = AdvMini(tmp, lado); File.Delete(tmp); }
                    }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "una portada", ex); }
                if (p == null)
                    using (SKBitmap d = RocolaOsFv2Portadas.Dibuja(v.Nombres[i], "", v.Colores[i])) p = d.Resize(new SKImageInfo(lado, lado), advSuave);
                v.Portadas[i] = p;
            }
        }
        private static readonly SKSamplingOptions advSuave = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        private static SKBitmap AdvMini(string ruta, int lado)
        {
            using (SKBitmap g = SKBitmap.Decode(ruta))
                return g == null ? null : g.Resize(new SKImageInfo(lado, lado), advSuave);
        }

        // los discos del catalogo de cada artista de la tabla (por su id de Spotify o por su nombre), para buscar su portada en el paquete.
        // Recorrer el catalogo entero cuesta (44 000 artistas): se hace UNA vez por catalogo, en un hilo de fondo
        private static readonly object advMbCerrojo = new object();
        private static WeakReference<byte[]> advMbDe;
        private static Dictionary<string, List<string>> advMb;
        internal static Dictionary<string, List<string>> RocolaOsAdvMbids(RocolaOsAdivinaTabla t, byte[] d)
        {
            lock (advMbCerrojo)
            {
                byte[] de;
                if (advMb != null && advMbDe.TryGetTarget(out de) && ReferenceEquals(de, d)) return advMb;
                Stopwatch sw = Stopwatch.StartNew();
                Dictionary<string, List<string>> r = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                HashSet<string> quiero = new HashSet<string>(StringComparer.Ordinal);
                Dictionary<string, string> porId = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (RocolaOsAdivinaArtista a in t.Artistas) { quiero.Add(a.Clave); if (a.Id.Length > 0) porId[a.Id] = a.Clave; }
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
                            string c = null;
                            if (k > 4) porId.TryGetValue(RocolaOsPgTexto(d, lim, 4, k).Trim(), out c);
                            if (c == null && k > 1) { c = RocolaOsAdivinaFotoMusica.Clave(RocolaOsPgTexto(d, lim, 1, k)); if (!quiero.Contains(c)) c = null; }
                            actual = c;
                        }
                        else if (d[pos] == (byte)'D' && actual != null)
                        {
                            int k = RocolaOsPgCampos(d, pos, f, lim);
                            if (k > 4)
                            {
                                string m = RocolaOsPgTexto(d, lim, 4, k).Trim().ToLowerInvariant();
                                List<string> l;
                                if (RocolaOsPgMbidValido(m)) { if (!r.TryGetValue(actual, out l)) r[actual] = l = new List<string>(); l.Add(m); }
                            }
                        }
                    }
                    pos = fin + 1;
                }
                advMb = r; advMbDe = new WeakReference<byte[]>(d);
                RocolaOs.Apunta(RocolaOsAdivina.Nombre, "portadas del catalogo buscadas en " + sw.Elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture) + " ms (fondo)");
                return r;
            }
        }

        // ================================================================ el globo (desde RocolaOsAsistenteMenuPinta)
        private SKBitmap RocolaOsAdvGlobo(int w, int h, int sel)
        {
            SKBitmap r = advHecho;
            if (r != null && advHechoSel == sel && r.Width == w && r.Height == h) { advHecho = null; return r; }   // (quien lo recibe lo suelta)
            RocolaOsAdvVista v = advVista;
            lock (v)
            {
                if (v.Base == null || v.Base.Width != w || v.Base.Height != h)   // (cambio la pantalla)
                { if (v.Base != null) v.Base.Dispose(); v.Base = RocolaOsAdvHornea(v, w, h); }
                return RocolaOsAdvCompon(v, v.Base, sel);
            }
        }

        // se suelta la pantalla puesta (si un hilo la esta copiando, se espera: son milisegundos); la de las 8 guardada se queda
        private void RocolaOsAdvTira()
        {
            if (advVista != null && advVista != advGuardada) advVista.Suelta();
            if (advHecho != null) { advHecho.Dispose(); advHecho = null; }
        }

        // el cliente marco otra: se arma en un hilo de fondo y se cambia al estar lista
        private void RocolaOsAdvMarca(int sel)
        {
            advPide = sel;
            RocolaOsAdvVista v = advVista; int gen = advGen;
            RocolaOs.Hilo("adivina-marca", delegate
            {
                SKBitmap hecho = null;
                try { lock (v) if (!v.Soltada && v.Base != null && sel == Volatile.Read(ref advPide)) hecho = RocolaOsAdvCompon(v, v.Base, sel); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsAdivina.Nombre, "marcar la opcion", ex); }
                if (hecho == null) return;
                RocolaOs.Encarga("adivina:marca:" + gen.ToString(CultureInfo.InvariantCulture) + ":" + sel.ToString(CultureInfo.InvariantCulture), delegate
                {
                    if (gen != advGen || advVista != v || sel != advPide || !RocolaOsAdvAbierta) { hecho.Dispose(); return; }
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
                if (rojo) RocolaOsAdvReabre();
                return true;
            }
            if (rojo)
            {
                if (!advPartida.Atras()) { RocolaOsAdvAlMenu(); return true; }
                if (advCercas.Count > 0) advCercas.Pop();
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
                advSel.Push(sel); advCercas.Push(advCerca);
                advPartida.Contesta(sel < q.Respuestas.Length ? q.Respuestas[sel] : null);
            }
            else if (advP == AdvP.Ocho)
            {
                int[] o = advPartida.Ocho();
                // (Spotify se cayo a media partida y no es de tu musica: se avisa y se queda en las 8)
                if (sel < o.Length && !RocolaOsAdvHayQueAbrir(advTabla.Artistas[o[sel]])) { RocolaOsSpotifyCatalogoAviso(RocolaOsSpDisp.AvisoCorto); return; }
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
                advCercas.Push(advCerca);
                advPartida.Ninguno();
            }
            else if (advP == AdvP.Rendida)
            {
                if (sel == 0)
                {
                    // se aprende solo de lo que se ponga desde ESTE buscador
                    RocolaOsAdivina.Rindio(advPartida, ahora); advPorBuscar = true;
                    CierraAsistente(); asistenteRegresando = false;
                    RocolaOsAdvSuelta();
                    OpenSearch();
                    return;
                }
                advPartida = new RocolaOsAdivinaPartida(advTabla, advCuentas, advSpotify, exigeId: true);
                advSel.Clear(); advCercas.Clear(); advCerca = 0;
            }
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
            advGen++; advOn = false; advOcupado = false; advAbrirMs = 0;
            // (al cerrarse la ayuda el globo se desvanece con SU tamano: si cambiara, se veria estirado)
            if (asistenteVisible) advTipo = 0;
            RocolaOsAdvTira();
            advVista = null;
        }

        // ================================================================ g2404: cada latido de la ayuda (despues de PasoDespedida)
        private int RocolaOsAdvPaso(int paso)
        {
            if (!RocolaOsAdvAbierta) return paso;
            if (advP == AdvP.Acierto && advAbrirMs != 0 && Environment.TickCount64 >= advAbrirMs) { advAbrirMs = 0; RocolaOsAdvAbreArtista(); return 0; }
            return paso == 1 ? 2 : paso;   // 45 s sin tocar: se cierra sola, sin despedida
        }

        // cada segundo (RocolaOsUsoLatido): si la ayuda se cerro, se suelta lo de la partida
        private void RocolaOsAdvLimpia()
        {
            if (advOn && !RocolaOsAdvAbierta && !AsistenteVisible) RocolaOsAdvSuelta();
            // el disco de la partida ya no esta (se cerro solo o por otro camino): su vuelta y sus portadas se olvidan
            if (!advOn && (advVuelta != null || advGuardada != null) && !RocolaOsAdvEnSuDisco) RocolaOsAdvOlvidaDisco();
            // ya no hace falta saber que discos son de quien (si se vuelve a leer la musica, los viejos no se quedan en memoria)
            if (!advOn && advVuelta == null && advGuardada == null && advFoto != null && advFoto.Hecha) advFoto.Tuyos.Clear();
            if (advPorBuscar && !searchOpen && !RocolaOsEnLoDelBuscador()) { advPorBuscar = false; RocolaOsAdivina.Olvida(); }
        }

        private bool RocolaOsAdvHayQueAbrir(RocolaOsAdivinaArtista a)
        {
            List<object> l;
            return advFoto.Tuyos.TryGetValue(a.Clave, out l) && l.Count > 0 || a.Id.Length > 0 && RocolaOsDoradoVa && RocolaOsAdvSpotifyListo();
        }

        // UN DISCO QUE SE ABRE O SE LLENA SOLO (el del artista al acabar el «¡Lo encontramos!», el de Spotify elegido en el buscador, que se abre al llegar
        // sus canciones, o el que ya se veia con «Cargando canciones…»): un VERDE de mas del que aprieta con prisa caia en la lista recien puesta y le
        // cobraba la primera cancion. Mientras empieza a verse, ese VERDE no hace nada (desde RocolaOsUsoTecla).
        private const int AbrioSoloMs = 1000;
        private long abrioSoloMs;
        private void RocolaOsAbrioSolo() { abrioSoloMs = Environment.TickCount64; }
        private bool RocolaOsRecienAbierto(Tecla kc) { return abrioSoloMs != 0 && IsOK(kc) && Environment.TickCount64 - abrioSoloMs < AbrioSoloMs; }

        // ================================================================ el artista elegido: lo que la rocola ya tiene
        private void RocolaOsAdvAbreArtista()
        {
            RocolaOsAdivinaArtista a = advTabla.Artistas[advElegido];
            List<object> discos; string tuyo;
            advFoto.Tuyos.TryGetValue(a.Clave, out discos);
            List<Album> tuyos = discos == null ? null : discos.ConvertAll(x => (Album)x);
            if (!advFoto.Nombres.TryGetValue(a.Clave, out tuyo)) tuyo = a.Nombre;
            Album al = null;
            if (a.Id.Length > 0 && RocolaOsDoradoVa && RocolaOsAdvSpotifyListo()) al = RocolaOsSpotifyCancionesAlbum(a.Id, tuyo, null);
            else if (tuyos != null && tuyos.Count > 0) al = tuyos.Count == 1 ? tuyos[0] : null;
            if (al == null && (tuyos == null || tuyos.Count < 2))
            {
                RocolaOs.Apunta(RocolaOsAdivina.Nombre, "«" + a.Nombre + "»: no hay que abrir");
                RocolaOsSpotifyCatalogoAviso(RocolaOsSpDisp.AvisoCorto);
                RocolaOsAdvReabre();
                return;
            }
            CierraAsistente(); asistenteRegresando = false;
            RocolaOsAdvSuelta(); RocolaOsAbrioSolo();
            if (al == null) { RocolaOsAdvSueltaGuardada(); NavigateToAlbum(tuyos[0]); RocolaOs.Apunta(RocolaOsAdivina.Nombre, "«" + a.Nombre + "»: su pared"); return; }
            // como un disco abierto desde el buscador: ROJO vuelve a las 8 y a los 30 s sin tocar se cierra todo
            RocolaOsSpotifyVuelta v = new RocolaOsSpotifyVuelta { Escrito = "", Letra = currentLetter, Pagina = page, Elegido = selAlbumIndex };
            advVuelta = v; advPagado = false;
            NavigateToAlbum(al); EnterAlbum(al);
            rocolaOsSpVueltaDisco = v; rocolaOsSpVueltaAlbum = al;   // (despues de EnterAlbum: entrar a un disco la borra)
            RocolaOs.Apunta(RocolaOsAdivina.Nombre, "abierto «" + a.Nombre + "»" + (tuyos != null && tuyos.Count == 1 && al == tuyos[0] ? " (tu disco)" : " (Lo mejor de)"));
        }

        // REGRESAR desde ese disco (RocolaOsSpotifyDiscoRegresa): de vuelta a las 8 portadas. Si ya se puso una cancion, el cliente ya
        // acabo: a la pared. true = lo atendio
        private bool RocolaOsAdvRegresaDisco()
        {
            if (!RocolaOsAdvEnSuDisco) return false;
            RocolaOsSpotifyVuelta v = advVuelta;
            bool pagado = advPagado;
            advVuelta = null; advPagado = false; rocolaOsSpVueltaDisco = null; rocolaOsSpVueltaAlbum = null;
            currentLetter = v.Letra; page = v.Pagina; selAlbumIndex = v.Elegido;
            BackToAlbums(); AbortDiscTrans();
            if (!libBuilding) RefreshAlbums();
            if (pagado) RocolaOsAdvSueltaGuardada(); else RocolaOsAdvReabre();
            return true;
        }

        // ================================================================ aprender: cada cancion cobrada (desde RocolaOsPedidaApunta)
        private void RocolaOsAdvPuso(PlayItem it)
        {
            try
            {
                if (advTabla == null || rocolaOsFiestaPoniendo || yaEnColaTel > 0 || it == null || it.IsVideo || it.Song == null) return;
                string artista = it.Song.Artist ?? "", otro;
                if (advPorBuscar && !searchOpen && !RocolaOsEnLoDelBuscador()) { advPorBuscar = false; RocolaOsAdivina.Olvida(); }
                if (advFoto != null && advFoto.Alias.TryGetValue(RocolaOsAdivinaFotoMusica.Clave(artista), out otro)) artista = otro;
                // puesta desde el disco de la partida: es de quien se confirmo, se llame como se llame en la cancion
                if (RocolaOsAdvEnSuDisco) { advPagado = true; artista = advTabla.Artistas[advElegido].Nombre; }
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
