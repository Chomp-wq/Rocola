// (la 55, encargo NOSTALGIA, 15-12-2026) F28, F29 y F30 (AGENTS.md, entrada del 15-12-2026; maquetas en Pruebas/RocolaOs/maquetas-pendiente: f28-*, f29-*, f30-b).
// TODO CAMBIA LO QUE SE VE, asi que cada cosa va con SU CLAVE de rocola_os.txt, APAGADA DE FABRICA (funcion «nostalgia»):
//   nostalgia_dia_como_hoy   F28: «UN DÍA COMO HOY / Hace 40 años salió «El Rey» / de José Alfredo Jiménez» entre los avisos de la atraccion: solo
//                            aniversarios redondos (10, 20, 25, 30, 40, 50... años) de la FECHA EXACTA de salida de un disco de la biblioteca
//   nostalgia_decadas        F29: los atajos «Éxitos de los 70», «de los 80» y «de los 90» del buscador, con el año en cada tarjeta
//   nostalgia_ficha_anio     F30: el año en un renglon chico ENCIMA de «12 canciones · 38 min» en la ficha de la portada enfocada (forma B)
// Con las tres apagadas no corre nada: ni el hilo que lee los años (RocolaOs.NostalgiaAnios.cs), ni el latido, ni archivos; cada gancho devuelve lo de XP.
// No hay tarjeta nueva en Ctrl+F3 (cambiaria su captura con todo apagado): las claves se prenden en rocola_os.txt (decision que el dueno puede cambiar).
//
// LO DE CADA DISCO (de fondo, al acabar el repaso de los años): el año = el que mas se repite entre sus canciones; la fecha exacta = la que mas se repite
// entre las que la traen, y solo si es del mismo año que el disco (un recopilatorio de 1985 con una cancion de 1970 no «salio hace 55 años»); con un
// empate, nada. Los discos virtuales de lo mas sonado (IsTop) no cuentan. Los del catalogo de Spotify de la pared: el año que ya trae el catalogo (F30).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsNostalgia
    {
        internal const string Funcion = "nostalgia";
        internal const string KDia = "nostalgia_dia_como_hoy", KDecadas = "nostalgia_decadas", KFicha = "nostalgia_ficha_anio";
        internal const char Marca = '\u0001';                 // un aviso de F28 en la lista de la atraccion: Marca + renglon 1 + Marca + renglon 2
        internal const string Rotulo = "UN DÍA COMO HOY";
        internal static readonly int[] DecadaDe = { 1970, 1980, 1990 };
        internal static readonly string[] DecadaTexto = { "Éxitos de los 70", "Éxitos de los 80", "Éxitos de los 90" };
        internal const string DecadaPrefijo = "Éxitos de los ";
        internal const int AtajoDecada = 170;                 // los atajos: 170, 180 y 190 (los de XP son 0 a 3; Spotify 100 y 101; F27 102)

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "nostalgia: el año de cada cancion (de sus etiquetas, de fondo), «Un día como hoy» en la atraccion (F28), atajos por decada en el buscador (F29) y el año en la ficha del disco (F30); cada una con su clave, apagadas de fabrica",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(KDia, false, true, "la atraccion: «Un día como hoy», aniversarios redondos de la fecha exacta de salida de un disco de la biblioteca (F28)"),
                    RocolaOsClave.SiNo(KDecadas, false, true, "el buscador: atajos «Éxitos de los 70», «de los 80» y «de los 90», con el año en cada tarjeta (F29)"),
                    RocolaOsClave.SiNo(KFicha, false, true, "la pared: el año del disco en un renglon chico encima de «12 canciones · 38 min» (F30)"),
                },
                Latido = f => f.RocolaOsNostLatido(),
                Vivo = (f, sb) => { if (Alguna) f.RocolaOsNostVivo(sb); },
                ParaAlCerrar = r => RocolaOsAnios.Para(),
            });
        }

        private static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }
        internal static bool Dia { get { return Va && RocolaOs.AjusteSiNo(KDia); } }
        internal static bool Decadas { get { return Va && RocolaOs.AjusteSiNo(KDecadas); } }
        internal static bool Ficha { get { return Va && RocolaOs.AjusteSiNo(KFicha); } }
        internal static bool Alguna { get { return Va && (RocolaOs.AjusteSiNo(KDia) || RocolaOs.AjusteSiNo(KDecadas) || RocolaOs.AjusteSiNo(KFicha)); } }

        // ------------------------------------------------------------------ lo puro (lo prueba --prueba-nostalgia)
        // un aniversario redondo: 10, 20, 25, 30, 40, 50, 60, 70, 75... años
        internal static bool EsRedondo(int n) { return n >= 10 && (n % 10 == 0 || n % 25 == 0); }
        // el que mas se repite; con un empate (o nada), 0
        internal static int Moda(List<int> l)
        {
            if (l == null || l.Count == 0) return 0;
            if (l.Count == 1) return l[0];
            int[] v = l.ToArray(); Array.Sort(v);
            int mejor = 0, veces = 0; bool empate = false;
            for (int i = 0; i < v.Length;)
            {
                int j = i; while (j < v.Length && v[j] == v[i]) j++;
                int c = j - i;
                if (c > veces) { veces = c; mejor = v[i]; empate = false; }
                else if (c == veces) empate = true;
                i = j;
            }
            return empate ? 0 : mejor;
        }
        internal static int Decada(int anio)
        {
            for (int i = 0; i < DecadaDe.Length; i++) if (anio >= DecadaDe[i] && anio < DecadaDe[i] + 10) return i;
            return -1;
        }
        // cuantos años cumple HOY la fecha AAAAMMDD si es un aniversario redondo del mismo dia y mes (el 29 de febrero, solo un 29 de febrero); si no, 0
        internal static int Aniversario(int fecha, DateTime hoy)
        {
            if (fecha <= 0) return 0;
            int a = fecha / 10000, m = fecha / 100 % 100, d = fecha % 100;
            if (m != hoy.Month || d != hoy.Day) return 0;
            int n = hoy.Year - a;
            return EsRedondo(n) ? n : 0;
        }
        internal static string Renglon1(int n, string disco) { return "Hace " + n.ToString(CultureInfo.InvariantCulture) + " años salió «" + disco + "»"; }
        internal static string Aviso(int n, string disco, string artista)
        {
            return Marca + Renglon1(n, disco) + Marca + (string.IsNullOrEmpty(artista) ? "" : "de " + artista);
        }
        // HOY: la fecha de verdad, o la de ROCOLA_CIELO_FECHA (la misma que finge el cielo, para las pruebas)
        internal static DateTime Hoy()
        {
            string e = Environment.GetEnvironmentVariable("ROCOLA_CIELO_FECHA");
            DateTime fp;
            if (!string.IsNullOrEmpty(e) && DateTime.TryParse(e.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out fp)) return fp;
            return DateTime.Now;
        }
        // ¿se puede fiar de «hoy»? (la fecha fingida de las pruebas si; el reloj real solo si no esta atrasado: la placa sin hora arranca en 2000)
        internal static bool HoyCreible()
        {
            string e = Environment.GetEnvironmentVariable("ROCOLA_CIELO_FECHA");
            DateTime fp;
            if (!string.IsNullOrEmpty(e) && DateTime.TryParse(e.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out fp)) return true;
            return Form1.RocolaOsRelojCreible(DateTime.Now);
        }
        private static readonly string[] anioTexto = new string[202];
        internal static string AnioTexto(int anio)
        {
            if (anio < 1900 || anio > 2101) return null;
            string s = anioTexto[anio - 1900];
            if (s == null) { s = anio.ToString(CultureInfo.InvariantCulture); anioTexto[anio - 1900] = s; }
            return s;
        }
    }

    public partial class Form1
    {
        // ================================================================= lo de cada disco (lo arma el hilo de los años)
        private sealed class RocolaOsNostDiscos
        {
            internal readonly Dictionary<Album, int> Dato = new Dictionary<Album, int>();   // disco -> su año y su fecha (RocolaOsAnios.Empaca); solo los que tienen año
            internal readonly List<Album> ConFecha = new List<Album>();
            internal readonly SearchItem[][] Decadas = new SearchItem[3][];                  // las canciones de los 70, 80 y 90, en el orden de la biblioteca
            internal int Canciones;                                                           // canciones (sin repetir) con año
        }
        private RocolaOsNostDiscos rocolaOsNostDiscos;
        private bool rocolaOsNostArmando; private int rocolaOsNostCuenta = -1, rocolaOsNostEnFondo; private long rocolaOsNostFotoMs;
        private List<string> rocolaOsNostRutas; private SearchItem[] rocolaOsNostFoto;

        // EL LATIDO (1 s), como el de las letras (RocolaOs.Letras.cs): con alguna clave encendida, cuando la biblioteca termina de armarse (o cambia), la
        // foto de las rutas de los MP3 al repaso de los años; y una vez por hora otra vez (lo cambiado se vuelve a leer; lo demas, solo su tamano y fecha)
        internal void RocolaOsNostLatido()
        {
            if (!RocolaOsNostalgia.Alguna) return;
            if (libBuilding) { rocolaOsNostArmando = true; return; }
            if (Volatile.Read(ref rocolaOsNostEnFondo) != 0) return;
            long ahora = Environment.TickCount64;
            if (!rocolaOsNostArmando && searchIndex.Count == rocolaOsNostCuenta && rocolaOsNostRutas != null)
            {
                if (ahora - rocolaOsNostFotoMs >= RocolaOsListasFondo.PasadaCadaMs)
                {
                    rocolaOsNostFotoMs = ahora; SearchItem[] f0 = rocolaOsNostFoto;
                    RocolaOsAnios.Repasa(rocolaOsNostRutas, delegate { RocolaOsNostArma(f0); });
                }
                return;
            }
            if (!RocolaOs.TomaTurnoDeLista()) return;
            rocolaOsNostArmando = false; rocolaOsNostCuenta = searchIndex.Count; rocolaOsNostFotoMs = ahora;
            SearchItem[] foto = searchIndex.ToArray();
            Volatile.Write(ref rocolaOsNostEnFondo, 1);
            RocolaOsListasFondo.Encarga("nostalgia", delegate
            {
                try
                {
                    List<string> l = RocolaOsRutasMp3De(foto);
                    rocolaOsNostFoto = foto; Volatile.Write(ref rocolaOsNostRutas, l);
                    RocolaOsAnios.Repasa(l, delegate { RocolaOsNostArma(foto); });
                }
                finally { Volatile.Write(ref rocolaOsNostEnFondo, 0); }
            });
        }
        // (en el hilo de los años, a nice 19) se publica entero: la pantalla lo lee sin cerrojo
        private void RocolaOsNostArma(SearchItem[] foto)
        {
            RocolaOsNostDiscos d = RocolaOsNostArmaDe(foto, RocolaOsAnios.Publicado);
            Volatile.Write(ref rocolaOsNostDiscos, d);
            RocolaOs.Apunta(RocolaOsNostalgia.Funcion, d.Canciones.ToString(CultureInfo.InvariantCulture) + " canciones con año, " + d.Dato.Count.ToString(CultureInfo.InvariantCulture)
                + " discos con año, " + d.ConFecha.Count.ToString(CultureInfo.InvariantCulture) + " con fecha exacta; 70/80/90: "
                + Cuenta(d.Decadas[0]) + "/" + Cuenta(d.Decadas[1]) + "/" + Cuenta(d.Decadas[2]));
        }
        private static string Cuenta(SearchItem[] l) { return (l == null ? 0 : l.Length).ToString(CultureInfo.InvariantCulture); }
        private static RocolaOsNostDiscos RocolaOsNostArmaDe(SearchItem[] foto, Dictionary<string, int> pub)
        {
            RocolaOsNostDiscos r = new RocolaOsNostDiscos();
            List<SearchItem>[] dec = { new List<SearchItem>(), new List<SearchItem>(), new List<SearchItem>() };
            if (pub != null && foto != null)
            {
                Dictionary<Album, List<int>> anios = new Dictionary<Album, List<int>>(), fechas = new Dictionary<Album, List<int>>();
                HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < foto.Length; i++)
                {
                    SearchItem it = foto[i];
                    if (it == null || it.Kind != 2 || it.TrackRef == null || it.TrackRef.Path == null) continue;
                    int dato;
                    if (!pub.TryGetValue(it.TrackRef.Path, out dato)) continue;
                    int anio = RocolaOsAnios.AnioDe(dato);
                    if (anio == 0) continue;
                    if (vistas.Add(it.TrackRef.Path)) { r.Canciones++; int k = RocolaOsNostalgia.Decada(anio); if (k >= 0) dec[k].Add(it); }
                    Album a = it.AlbumRef;
                    if (a == null || a.IsTop) continue;
                    List<int> la; if (!anios.TryGetValue(a, out la)) { la = new List<int>(); anios[a] = la; }
                    la.Add(anio);
                    int fe = RocolaOsAnios.FechaDe(dato);
                    if (fe != 0) { List<int> lf; if (!fechas.TryGetValue(a, out lf)) { lf = new List<int>(); fechas[a] = lf; } lf.Add(fe); }
                }
                foreach (KeyValuePair<Album, List<int>> kv in anios)
                {
                    int anio = RocolaOsNostalgia.Moda(kv.Value);
                    if (anio == 0) continue;   // (un empate: sin año)
                    int fe = 0; List<int> lf;
                    if (fechas.TryGetValue(kv.Key, out lf)) { fe = RocolaOsNostalgia.Moda(lf); if (fe / 10000 != anio) fe = 0; }
                    int dato = RocolaOsAnios.Empaca(anio, fe / 10000, fe / 100 % 100, fe % 100);
                    r.Dato[kv.Key] = dato;
                    if (RocolaOsAnios.FechaDe(dato) != 0) r.ConFecha.Add(kv.Key);
                }
            }
            for (int k = 0; k < 3; k++) r.Decadas[k] = dec[k].ToArray();
            return r;
        }
        internal void RocolaOsNostVivo(StringBuilder sb)
        {
            RocolaOsNostDiscos d = Volatile.Read(ref rocolaOsNostDiscos);
            sb.Append("nostalgia=").Append(RocolaOsAnios.Listo ? "listo" : "repasando").Append(" mirados=").Append(RocolaOsAnios.Mirados.ToString(CultureInfo.InvariantCulture))
              .Append(" con_anio=").Append(RocolaOsAnios.EnLaTabla.ToString(CultureInfo.InvariantCulture)).Append(" con_fecha=").Append(RocolaOsAnios.ConFecha.ToString(CultureInfo.InvariantCulture))
              .Append(" discos=").Append(d == null ? "0" : d.Dato.Count.ToString(CultureInfo.InvariantCulture))
              .Append(" discos_fecha=").Append(d == null ? "0" : d.ConFecha.Count.ToString(CultureInfo.InvariantCulture));
            string av = rocolaOsNostAvisoPuesto;
            if (RocolaOsNostalgia.Dia) sb.Append(" dia_como_hoy=").Append(av == null ? "nada" : av.Replace(RocolaOsNostalgia.Marca.ToString(), " | ").Trim(' ', '|'));
            sb.Append('\n');
        }
        // las veces de la semana de un disco (la suma de sus canciones; rocola_semana.txt)
        private static int RocolaOsNostVecesDisco(Album a, Dictionary<string, int> semana)
        {
            int n = 0;
            if (a == null || semana == null) return 0;
            for (int i = 0; i < a.Tracks.Count; i++) { Track t = a.Tracks[i]; int v; if (t != null && t.Path != null && semana.TryGetValue(t.Path, out v)) n += v; }
            return n;
        }
        private static string RocolaOsNostArtista(Album a)
        {
            if (!string.IsNullOrEmpty(a.Artist)) return a.Artist;
            Dictionary<string, int> c = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string mejor = ""; int veces = 0;
            for (int i = 0; i < a.Tracks.Count; i++)
            {
                Track t = a.Tracks[i];
                if (t == null || string.IsNullOrEmpty(t.Artist)) continue;
                int v; c.TryGetValue(t.Artist, out v); c[t.Artist] = ++v;
                if (v > veces) { veces = v; mejor = t.Artist; }
            }
            return mejor;
        }

        // ================================================================= F28: «UN DÍA COMO HOY» en la atraccion
        // (RocolaOsMensajesEscaparate, RocolaOs.CieloEnchufes.cs) un aviso mas entre los que se turnan, si hoy hay un aniversario redondo
        private string rocolaOsNostAvisoPuesto;   // el ultimo que entro a la atraccion (o null): solo para vivo.txt y las pruebas
        private void RocolaOsNostMensaje(List<string> mensajes)
        {
            if (!RocolaOsNostalgia.Dia) return;
            if (!RocolaOsNostalgia.HoyCreible()) { rocolaOsNostAvisoPuesto = null; return; }   // (con el reloj atrasado no sale «Un dia como hoy»)
            try { string m = RocolaOsNostDiaTexto(RocolaOsNostalgia.Hoy()); rocolaOsNostAvisoPuesto = m; if (m != null) mensajes.Add(m); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsNostalgia.Funcion, "«Un día como hoy»", ex); }
        }
        // el aviso de hoy, o null: de los discos con fecha exacta que cumplen años redondos hoy, el mas pedido de la semana; luego el aniversario mas
        // grande; luego el nombre
        private string RocolaOsNostDiaTexto(DateTime hoy)
        {
            RocolaOsNostDiscos d = Volatile.Read(ref rocolaOsNostDiscos);
            if (d == null || d.ConFecha.Count == 0) return null;
            Dictionary<string, int> semana = null;
            Album mejor = null; int mejorN = 0, mejorVeces = -1;
            foreach (Album a in d.ConFecha)
            {
                int dato; if (!d.Dato.TryGetValue(a, out dato)) continue;
                int n = RocolaOsNostalgia.Aniversario(RocolaOsAnios.FechaDe(dato), hoy);
                if (n == 0 || string.IsNullOrEmpty(a.Name)) continue;
                if (semana == null) semana = RocolaOsNostSemana();
                int v = RocolaOsNostVecesDisco(a, semana);
                if (mejor == null || v > mejorVeces || (v == mejorVeces && (n > mejorN || (n == mejorN && string.CompareOrdinal(a.Name, mejor.Name) < 0))))
                { mejor = a; mejorN = n; mejorVeces = v; }
            }
            return mejor == null ? null : RocolaOsNostalgia.Aviso(mejorN, mejor.Name, RocolaOsNostArtista(mejor));
        }
        private Dictionary<string, int> RocolaOsNostSemana()
        {
            try { return RocolaOsCuentaTop(nocheCuenta); } catch { return nocheCuenta; }
        }

        // g1740 (HorneaMensajes): el alto de cada renglon de la textura de los avisos. Sin un aviso de F28, el de XP (AltoMensaje); con el, todos los
        // renglones del alto del de F28 (los demas se escriben centrados en el suyo y la tarjeta los pone donde siempre: RocolaOsNostFila)
        internal static int RocolaOsNostAltoFila(List<string> lista, int h)
        {
            int mh = AltoMensaje(h);
            for (int i = 0; i < lista.Count; i++) if (RocolaOsNostEsDia(lista[i])) return Math.Max(mh, RocolaOsNostAltoDia(h));
            return mh;
        }
        internal static bool RocolaOsNostEsDia(string m) { return m != null && m.Length > 0 && m[0] == RocolaOsNostalgia.Marca; }
        // las tres medidas del aviso: el rotulo chico, el renglon de siempre y el del artista (mas chico, sin negrita)
        private static void RocolaOsNostMedidas(int h, out float pxR, out float px1, out float px2, out int altoR, out int alto1, out int alto2)
        {
            pxR = Math.Max(10f, h * .0145f); px1 = Math.Max(14f, h * .029f); px2 = Math.Max(12f, h * .02f);
            altoR = (int)Math.Ceiling(pxR * 1.7f); alto1 = (int)Math.Ceiling(px1 * 1.3f); alto2 = (int)Math.Ceiling(px2 * 1.5f);
        }
        private static int RocolaOsNostAltoDia(int h)
        {
            float pxR, px1, px2; int altoR, alto1, alto2;
            RocolaOsNostMedidas(h, out pxR, out px1, out px2, out altoR, out alto1, out alto2);
            return altoR + alto1 + alto2;
        }
        // g1741 (HorneaMensajes): un renglon de los avisos. El de F28 con su rotulo y dos renglones; los demas como XP, centrados en su renglon
        internal static float RocolaOsNostRenglon(SKCanvas g, AjusteLetra ajuste, List<string> lista, int i, int mh, int h, Rocola.Nativo.Letra f, SKPaint b, int ancho, FormatoTexto una)
        {
            if (!RocolaOsNostEsDia(lista[i]))
            {
                int am = AltoMensaje(h);
                return Renglon(g, ajuste, AcortaCita(ajuste, lista[i], f, ancho, una), f, b, new RectangleF(0, i * mh + (mh - am) / 2, ancho, am), una);
            }
            string m = lista[i].Substring(1);
            int corte = m.IndexOf(RocolaOsNostalgia.Marca);
            string l1 = corte >= 0 ? m.Substring(0, corte) : m, l2 = corte >= 0 ? m.Substring(corte + 1) : "";
            float pxR, px1, px2; int altoR, alto1, alto2;
            RocolaOsNostMedidas(h, out pxR, out px1, out px2, out altoR, out alto1, out alto2);
            float y0 = i * mh + (mh - (altoR + alto1 + alto2));   // (pegado abajo de su renglon: la tarjeta lo pone con su pie donde va el de XP)
            float w1 = 0f, w2 = 0f;
            using (Rocola.Nativo.Letra fR = Letra(pxR), f1 = Letra(px1), f2 = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px2, false))
            {
                using (SKPaint be = new SKPaint { Color = AtrEtiqueta.Sk() })
                {
                    int s = g.Save();
                    g.Translate(0f, (float)Math.Round(y0 + (altoR - fR.AltoRenglon) * .5f));
                    EspaciadoEntero(g, ajuste, RocolaOsNostalgia.Rotulo, fR, be, ancho, fR.AltoRenglon, pxR * .22f);
                    g.RestoreToCount(s);
                }
                w1 = Renglon(g, ajuste, AcortaCita(ajuste, l1, f1, ancho, una), f1, b, new RectangleF(0, y0 + altoR, ancho, alto1), una);
                if (l2.Length > 0)
                    using (SKPaint b2 = new SKPaint { Color = Color.FromArgb(242, 232, 206).Sk() })
                        w2 = Renglon(g, ajuste, AcortaCita(ajuste, l2, f2, ancho, una), f2, b2, new RectangleF(0, y0 + altoR + alto1, ancho, alto2), una);
            }
            return Math.Max(w1, w2);
        }
        // g1742 (la tarjeta de la atraccion, cada cuadro): con un aviso de F28 los renglones son mas altos. El de F28 se pone con su pie donde va el de
        // XP (crece hacia arriba) y con su respiro dorado; los demas, centrados donde siempre. Sin F28, nada
        private void RocolaOsNostFila(ref GpuAtraccion a, int mh, int k)
        {
            if (a.Msgs == null || mensajes.Count == 0 || k < 0 || k >= mensajes.Count) return;
            int fila = a.Msgs.Height / mensajes.Count;
            if (fila <= mh) return;
            if (RocolaOsNostEsDia(mensajes[k]))
            {
                a.MsgY = a.MsgY + mh - fila;
                a.BrilloY = a.MsgY + fila * .55f + a.MsgDy; a.BrilloRy = fila * .9f;
            }
            else a.MsgY -= (fila - mh) / 2;
            a.MsgH = fila;
        }

        // ================================================================= F29: los atajos por decada
        // (RocolaOsSpotifyCatalogoAtajos, desde g55) junto a «Lo más pedido hoy» (y «Para esta hora»), las decadas que traen canciones
        private void RocolaOsNostAtajos()
        {
            if (!RocolaOsNostalgia.Decadas) return;
            RocolaOsNostDiscos d = Volatile.Read(ref rocolaOsNostDiscos);
            if (d == null) return;
            try
            {
                int pos = 0; bool hay = false;
                for (int i = 0; i < atajosBusca.Count; i++) if (atajosBusca[i].Tipo == AtajoPedidas || atajosBusca[i].Tipo == RocolaOsAtajoParaHora || atajosBusca[i].Tipo == RocolaOsAtajoAcaba) { pos = i + 1; hay = true; }
                if (!hay) pos = atajosBusca.Count;   // (sin ninguno de los otros: detras de los de XP)   // (al juntar: detras de «Lo que acaba de sonar», F31)
                for (int k = 0; k < 3; k++)
                {
                    if (d.Decadas[k] == null || d.Decadas[k].Length == 0) continue;
                    AtajoBusca a = new AtajoBusca(); a.Tipo = RocolaOsNostalgia.AtajoDecada + 10 * k; a.Texto = RocolaOsNostalgia.DecadaTexto[k]; a.Consulta = null;
                    atajosBusca.Insert(pos++, a);
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsNostalgia.Funcion, "atajos por decada", ex); }
        }
        // (RocolaOsSpotifyCatalogoUsaAtajo, desde g56) lo tocaron: las canciones de esa decada, lo mas pedido primero
        private bool RocolaOsNostUsaAtajo(int tipo)
        {
            int k = (tipo - RocolaOsNostalgia.AtajoDecada) / 10;
            if (tipo < RocolaOsNostalgia.AtajoDecada || (tipo - RocolaOsNostalgia.AtajoDecada) % 10 != 0 || k > 2) return false;
            List<SearchItem> l = new List<SearchItem>();
            try { l = RocolaOsNostDecadaLista(k); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsNostalgia.Funcion, "atajo de decada", ex); }
            searchOverlay.MuestraAtajo(RocolaOsNostalgia.DecadaTexto[k], l);
            // a la bitacora, una vez por toque (las primeras cinco, para la bateria y para saber que se uso)
            StringBuilder sb = new StringBuilder(RocolaOsNostalgia.DecadaTexto[k]).Append(": ").Append(l.Count.ToString(CultureInfo.InvariantCulture)).Append(l.Count == 1 ? " canción" : " canciones");
            for (int i = 0; i < l.Count && i < 5; i++) sb.Append(i == 0 ? ": " : ", ").Append(l[i].TrackRef != null ? System.IO.Path.GetFileNameWithoutExtension(l[i].TrackRef.Path) : "?");
            RocolaOs.Apunta(RocolaOsNostalgia.Funcion, sb.ToString());
            return true;
        }
        // las de la decada (hasta AtajoResultadosMax): primero las pedidas esta semana (rocola_semana.txt), de mas a menos; luego las mas sonadas de XP;
        // luego el resto en el orden de la biblioteca
        private List<SearchItem> RocolaOsNostDecadaLista(int k)
        {
            RocolaOsNostDiscos d = Volatile.Read(ref rocolaOsNostDiscos);
            if (d == null || d.Decadas[k] == null) return new List<SearchItem>();
            return RocolaOsNostOrdena(d.Decadas[k], RocolaOsNostSemana(), songCounts, AtajoResultadosMax);
        }
        private static List<SearchItem> RocolaOsNostOrdena(SearchItem[] l, Dictionary<string, int> semana, Dictionary<string, int> sonadas, int max)
        {
            List<SearchItem> res = new List<SearchItem>();
            List<long> con = new List<long>();   // (veces de la semana, veces de XP, lugar) en un solo numero para ordenar
            for (int i = 0; i < l.Length; i++)
            {
                string p = l[i].TrackRef.Path;
                int vs = 0, vx = 0;
                if (semana != null) semana.TryGetValue(p, out vs);
                if (sonadas != null) sonadas.TryGetValue(p, out vx);
                if (vs <= 0 && vx <= 0) continue;
                con.Add(((long)Math.Min(vs, 0x7FFFF) << 44) | ((long)Math.Min(vx, 0xFFFFF) << 24) | (long)(0xFFFFFF - Math.Min(i, 0xFFFFFF)));
            }
            con.Sort(); con.Reverse();
            HashSet<int> puestas = new HashSet<int>();
            for (int j = 0; j < con.Count && res.Count < max; j++) { int i = 0xFFFFFF - (int)(con[j] & 0xFFFFFF); res.Add(l[i]); puestas.Add(i); }
            for (int i = 0; i < l.Length && res.Count < max; i++) if (!puestas.Contains(i)) res.Add(l[i]);
            return res;
        }
        // g1743 (DuracionResultado): en la lista de un atajo de decada, el año de la cancion en el lugar de su duracion (la maqueta f29-despues-lista);
        // en lo demas, null (la duracion de XP)
        private string RocolaOsNostDuracion(string ruta)
        {
            if (!RocolaOs.Activo || searchOverlay == null) return null;
            string modo = searchOverlay.ModoAtajo;
            if (modo == null || !modo.StartsWith(RocolaOsNostalgia.DecadaPrefijo, StringComparison.Ordinal) || !RocolaOsNostalgia.Decadas) return null;
            Dictionary<string, int> pub = RocolaOsAnios.Publicado;
            int dato;
            if (ruta == null || pub == null || !pub.TryGetValue(ruta, out dato)) return null;
            return RocolaOsNostalgia.AnioTexto(RocolaOsAnios.AnioDe(dato));
        }

        // ================================================================= F30: el año en la ficha del disco (forma B)
        private int rocolaOsNostFocoAnio, rocolaOsNostFocoH0;           // el que se horneo (0 = la de XP)
        private Album rocolaOsNostFocoDe; private RocolaOsNostDiscos rocolaOsNostFocoDiscos; private bool rocolaOsNostFocoVa; private int rocolaOsNostFocoCache;
        // el año del disco: el de sus canciones; para uno del catalogo de Spotify de la pared, el que trae el catalogo. Recordado por disco (cada cuadro)
        private int RocolaOsNostAnioFoco(Album a)
        {
            bool va = RocolaOsNostalgia.Ficha;
            RocolaOsNostDiscos d = Volatile.Read(ref rocolaOsNostDiscos);
            if (ReferenceEquals(a, rocolaOsNostFocoDe) && ReferenceEquals(d, rocolaOsNostFocoDiscos) && va == rocolaOsNostFocoVa) return rocolaOsNostFocoCache;
            int anio = 0;
            if (va && a != null)
            {
                int dato;
                if (d != null && d.Dato.TryGetValue(a, out dato)) anio = RocolaOsAnios.AnioDe(dato);
                else { RocolaOsPgDisco pg = RocolaOsPgDiscoDe(a); if (pg != null) anio = pg.AnioCatalogo; }
            }
            rocolaOsNostFocoDe = a; rocolaOsNostFocoDiscos = d; rocolaOsNostFocoVa = va; rocolaOsNostFocoCache = anio;
            return anio;
        }
        // g1744 (BuildFocoState): se rehace si cambia el año que lleva (llego la tabla, se prendio o se apago la clave)
        private bool RocolaOsNostFocoCambio(Album a)
        {
            if (!RocolaOs.Activo) return false;
            return RocolaOsNostAnioFoco(a) != rocolaOsNostFocoAnio;
        }
        // g1745 (HorneaFoco): el alto de la pastilla; con año, un renglon chico mas arriba (crece hacia arriba: DibujaFoco la pega por abajo)
        private int RocolaOsNostAltoFoco(Album a, int lado)
        {
            int h0 = AltoFoco(lado);
            rocolaOsNostFocoAnio = RocolaOs.Activo ? RocolaOsNostAnioFoco(a) : 0; rocolaOsNostFocoH0 = h0;
            return rocolaOsNostFocoAnio > 0 ? h0 + RocolaOsNostExtraFoco(h0) : h0;
        }
        internal static int RocolaOsNostExtraFoco(int h0) { return (int)Math.Round(h0 * .62f); }
        // g1746 (HorneaFoco): con año, la pastilla de dos renglones; false = la de XP (PintaFoco)
        private bool RocolaOsNostPintaFoco(SKBitmap bmp, string txt, string corto, string fam)
        {
            if (rocolaOsNostFocoAnio <= 0) return false;
            PintaFocoAnio(bmp, txt, corto, fam, RocolaOsNostalgia.AnioTexto(rocolaOsNostFocoAnio), rocolaOsNostFocoH0);
            return true;
        }
        // la de dos renglones: el mismo fondo, filo y letra que la de XP; el año encima, chico y gris; las puntas, redondeadas (ya no media luna)
        internal static string PintaFocoAnio(SKBitmap bmp, string txt, string corto, string fam, string anio, int h0)
        {
            using (SKCanvas g = new SKCanvas(bmp))
            {
                g.Clear(Color.Transparent.Sk());
                bool suave = true;
                AjusteLetra ajuste = AjusteLetra.SuaveAjustada;
                int H = bmp.Height, extra = H - h0;
                float cabe = bmp.Width - 2f - h0 * 1.1f;
                string t = txt;
                Rocola.Nativo.Letra f = LetraQueQuepa(ajuste, fam, t, h0 * .46f, h0 * .34f, cabe);
                if (f == null && corto != null && corto != txt) { t = corto; f = LetraQueQuepa(ajuste, fam, t, h0 * .46f, h0 * .34f, cabe); }
                if (f == null) f = Rocola.Nativo.Letra.EnPixeles(fam, h0 * .34f, true);
                using (f)
                using (Rocola.Nativo.Letra fa = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(9f, h0 * .40f), true))
                {
                    float tw = Math.Max(TextoGdiPlus.Mide(t, f, ajuste, SizeF.Empty, null).Width, TextoGdiPlus.Mide(anio, fa, ajuste, SizeF.Empty, null).Width);
                    float w = Math.Min(bmp.Width - 2f, tw + h0 * 1.1f);
                    RectangleF r = new RectangleF((bmp.Width - w) / 2f, 0.5f, w, H - 1.5f);
                    float rad = Math.Min(r.Height, h0) * .42f;
                    using (SKPath p = new SKPath())
                    {
                        p.AddRoundRect(new SKRect(r.X, r.Y, r.Right, r.Bottom), rad, rad);
                        using (SKPaint b = new SKPaint { Color = Color.FromArgb(214, 8, 12, 30).Sk() }) Pixel.Rellena(g, p, b, suave);
                        using (SKPaint pe = new SKPaint { Color = Color.FromArgb(110, 225, 235, 255).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, p, pe, suave);
                    }
                    FormatoTexto sf = new FormatoTexto();
                    sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro;
                    sf.Banderas = BanderasTexto.SinPartir; sf.Corte = CorteTexto.PuntosPorLetra;
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(235, 185, 196, 220).Sk() })
                        TextoGdiPlus.Escribe(g, anio, fa, ajuste, b, new RectangleF(r.X, r.Y + extra * .22f, r.Width, h0 * .62f), sf);
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(250, 240, 245, 255).Sk() })
                        TextoGdiPlus.Escribe(g, t, f, ajuste, b, new RectangleF(r.X, extra - h0 * .06f, r.Width, h0 - 1.5f), sf);
                }
                return t;
            }
        }
    }
}
