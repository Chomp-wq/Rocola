// F4, «NUEVO» EN LA MUSICA RECIEN AGREGADA (la 55, encargo FV2; decision del dueno del 9-12-2026). Clave `disco_nuevo`, APAGADA de fabrica; su mando, en Ctrl+F3 -> Pantalla.
// Encendida: (1) los discos que aparecieron en la biblioteca hace menos de 2 semanas llevan una marquita «NUEVO» (una pastilla ambar con el estilo de la del genero,
// encima de ella, abajo a la izquierda de la portada de la pared); (2) en la atraccion, entre los avisos que se turnan, «Música nueva: N discos esta semana»
// (los de los ultimos 7 dias; sin ninguno, no sale).
// COMO SE SABE QUE UN DISCO ES NUEVO: la rocola apunta cuando vio por primera vez cada carpeta de disco (rocola_discos_nuevos.txt, en los datos: de cada disco
// SOLO una huella de 64 bits de su ruta y el numero del dia; nada de personas ni de canciones). LA PRIMERA VEZ (sin ese archivo) todo lo que ya hay se apunta como
// VIEJO: no sale «Nuevo» en toda la biblioteca el primer dia. Despues, una carpeta que no estaba aparece como nueva ese dia, salvo que la carpeta tenga mas de 60
// dias de edad (musica antigua que vuelve de una copia de seguridad) o el reloj de la placa no sea creible. A las 2 semanas deja de ser nueva. Se mira al terminar
// cada armado de la biblioteca (ganchos g1479 y g1480, Codigo/Form1.Biblioteca.cs).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    // LA TABLA (pura: las pruebas la recorren sin la rocola)
    internal static class RocolaOsFv2NuevoTabla
    {
        internal const int DiasNuevo = 14, DiasSemana = 7, DiasViejaLaCarpeta = 60;
        private static readonly object cerrojo = new object();
        private static Dictionary<ulong, int> dias = new Dictionary<ulong, int>();   // huella de la ruta -> el dia en que se vio por primera vez (0: ya estaba; no es nuevo)
        private static bool leida, existia, sucia;
        private static readonly RocolaOsNoPisa lectura = new RocolaOsNoPisa("nuevo");   // (la 65, K-1)
        private static volatile int hoy;                                              // el dia de hoy (se pone al dia cada latido)
        internal static string RutaArchivo;                                           // la pone quien la usa (los datos de la rocola)

        internal static int DiaDe(DateTime t) { return (int)Math.Floor((t.Date - new DateTime(2024, 1, 1)).TotalDays) + 1; }   // desde 1: el 0 es «ya estaba»
        internal static void PonHoy(DateTime ahora) { int h = DiaDe(ahora); if (h == hoy) return; hoy = h; System.Threading.Interlocked.Increment(ref Cambio); }
        internal static int Cambio;                                                   // (la 65) sube DESPUES de cada cambio que pueda mover un EsNuevo (el dia, la tabla): quien guarda la respuesta la vuelve a pedir
        internal static ulong Huella(string s)
        {
            ulong h = 1469598103934665603UL;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 1099511628211UL; }
            return h;
        }
        internal static void Reinicia() { lock (cerrojo) { dias = new Dictionary<ulong, int>(); leida = existia = sucia = false; lectura.Reinicia(); System.Threading.Interlocked.Increment(ref Cambio); } }
        private static void Asegura()
        {
            if (!lectura.Toca(leida)) return;   // (la 65, K-1: si no se pudo leer, se lee otra vez; sin eso todos los discos «Nuevo» se apuntaban como viejos)
            leida = true;
            try
            {
                if (RutaArchivo == null) return;
                string[] ls = lectura.Lee(RutaArchivo);
                if (ls.Length == 0 || ls[0].Trim() != "nuevo=1") return;
                existia = true;
                for (int i = 1; i < ls.Length; i++)
                {
                    int t = ls[i].IndexOf('\t'); ulong h; int d;
                    if (t < 1) continue;
                    if (ulong.TryParse(ls[i].Substring(0, t), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out h) && int.TryParse(ls[i].Substring(t + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out d)) dias[h] = d;
                }
            }
            catch { dias = new Dictionary<ulong, int>(); existia = false; }
            System.Threading.Interlocked.Increment(ref Cambio);
        }
        // ¿ESTA CARPETA ES NUEVA AHORA? (se pide en cada cuadro por cada casilla: una cuenta de la ruta y una busqueda, sin memoria)
        internal static bool EsNuevo(string carpeta)
        {
            if (string.IsNullOrEmpty(carpeta)) return false;
            int h = hoy; if (h == 0) return false;
            int d;
            lock (cerrojo) { if (!leida || dias.Count == 0) return false; return dias.TryGetValue(Huella(carpeta), out d) && d > 0 && h - d < DiasNuevo && h - d >= -1; }
        }
        // una carpeta de disco de la biblioteca recien armada. diaCarpeta: el dia de la ultima escritura de la carpeta; relojOk: la hora de la placa es creible
        internal static void Visto(string carpeta, int hoyDia, int diaCarpeta, bool relojOk)
        {
            if (string.IsNullOrEmpty(carpeta)) return;
            lock (cerrojo)
            {
                Asegura();
                if (lectura.Mala) return;   // (la 65, K-1) no se sabe si ya estaba: se apunta en el siguiente armado
                ulong h = Huella(carpeta);
                if (dias.ContainsKey(h)) return;
                bool nuevo = existia && relojOk && hoyDia - diaCarpeta < DiasViejaLaCarpeta;
                dias[h] = nuevo ? hoyDia : 0; System.Threading.Interlocked.Increment(ref Cambio);
                sucia = true;
            }
        }
        // acabo el armado: lo que habia la primera vez ya quedo apuntado como viejo, y lo demas se guarda
        internal static void FinEscaneo()
        {
            string texto = null, ruta;
            lock (cerrojo)
            {
                Asegura();
                if (lectura.Mala) { lectura.Aparta(RutaArchivo); return; }
                if (!existia) { existia = true; sucia = true; }
                if (!sucia || RutaArchivo == null) return;
                sucia = false; ruta = RutaArchivo; texto = Texto();
            }
            try
            {
                string tmp = ruta + ".tmp";
                File.WriteAllText(tmp, texto);
                File.Move(tmp, ruta, true);
            }
            catch { lock (cerrojo) sucia = true; }
        }
        internal static string Texto()
        {
            StringBuilder sb = new StringBuilder("nuevo=1\n", dias.Count * 20 + 16);
            foreach (KeyValuePair<ulong, int> kv in dias) sb.Append(kv.Key.ToString("x16", CultureInfo.InvariantCulture)).Append('\t').Append(kv.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }
        // cuantos discos llegaron en los ultimos N dias (7: los del aviso de la atraccion)
        internal static int Cuenta(int dias7)
        {
            int h = hoy, n = 0;
            if (h == 0) return 0;
            lock (cerrojo) { if (!leida) return 0; foreach (KeyValuePair<ulong, int> kv in dias) if (kv.Value > 0 && h - kv.Value < dias7 && h - kv.Value >= -1) n++; }
            return n;
        }
        // (las pruebas) la tabla de ahora, la cuenta y el que llegaron
        internal static void CargaPrueba(string ruta) { lock (cerrojo) { RutaArchivo = ruta; leida = false; dias = new Dictionary<ulong, int>(); existia = false; sucia = false; lectura.Reinicia(); Asegura(); System.Threading.Interlocked.Increment(ref Cambio); } }
        internal static bool Existia { get { lock (cerrojo) { return existia; } } }
        internal static void Cierra() { FinEscaneo(); }
        internal static int Total { get { lock (cerrojo) { return dias.Count; } } }

        // el aviso de la atraccion (null: ninguno)
        internal static string Aviso(int n) { return n <= 0 ? null : "Música nueva: " + n.ToString("#,0", CultureInfo.InvariantCulture) + (n == 1 ? " disco" : " discos") + " esta semana"; }
        internal static void Mensajes(List<string> m)
        {
            if (!RocolaOsFv2.NuevoActivo) return;
            string a = Aviso(Cuenta(DiasSemana));
            if (a != null && m != null) m.Add(a);
        }
    }

    public partial class Form1
    {
        // g1479: un disco de la biblioteca recien armada (en el hilo del armado): lo apunta como visto (F4) y, si no trae portada, le da la dibujada que ya exista (F5).
        // Devuelve su CoverPath (el de XP, o el de la portada dibujada).
        private static string RocolaOsFv2Disco(Album al, string cover)
        {
            try
            {
                if (!RocolaOs.Activo) return cover;
                if (RocolaOsFv2.NuevoActivo)
                {
                    RocolaOsFv2NuevoTabla.RutaArchivo = RutaDatos("rocola_discos_nuevos.txt");
                    DateTime ahora = DateTime.Now; RocolaOsFv2NuevoTabla.PonHoy(ahora);
                    int dc = 0;
                    try { dc = RocolaOsFv2NuevoTabla.DiaDe(Directory.GetLastWriteTime(al.Folder)); } catch { }
                    RocolaOsFv2NuevoTabla.Visto(al.Folder, RocolaOsFv2NuevoTabla.DiaDe(ahora), dc, RocolaOsRelojCreible(ahora));
                }
                if (cover == null) { string pp = RocolaOsPpDisco(al); if (pp != null) return pp; }   // (la 55, F33) antes que la dibujada, la del paquete (RocolaOs.PortadaPaquete.cs; apagada, null)
                if (cover == null && RocolaOsFv2.DibujadaActiva) { RocolaOsFv2Portadas.Carpeta = RutaDatos("rocola_portadas_dibujadas"); return RocolaOsFv2Portadas.Existente(al.Folder); }   // (sin la carpeta puesta, al reabrir no encontraba las ya dibujadas)
            }
            catch { }
            return cover;
        }
        // g1480: acabo el armado de la lista de discos
        private static void RocolaOsFv2FinEscaneo()
        {
            try { if (RocolaOs.Activo && RocolaOsFv2.NuevoActivo) RocolaOsFv2NuevoTabla.FinEscaneo(); } catch { }
            try { if (RocolaOs.Activo) RocolaOsPpFinEscaneo(); } catch { }   // (la 55, F33: los discos sin portada de este armado)
        }
        private void RocolaOsFv2NuevoLate()
        {
            if (RocolaOs.Activo) RocolaOsFv2NuevoTabla.PonHoy(DateTime.Now);
        }

        // LA MARQUITA «NUEVO» de la casilla de la pared (null: ninguna), y encima de la pastilla del genero si la hay (g94 la pide: RocolaOsParedGenerosPastillaCasilla)
        private static SKBitmap RocolaOsFv2PastillaNuevo(Album a, int side, string familia)
        {
            if (a == null || !RocolaOsFv2.NuevoActivo || !RocolaOsFv2NuevoTabla.EsNuevo(a.Folder)) return null;
            float pt = (float)Math.Round(Math.Max(6.5f, Math.Min(12f, side * 0.06f)) * 2f) / 2f;
            return RocolaOsFv2Pastilla.Nuevo(familia ?? "", pt);
        }
    }

    // LA PASTILLA «NUEVO» y la pila con la del genero (horneadas una vez por medida)
    internal static class RocolaOsFv2Pastilla
    {
        private static readonly Dictionary<string, SKBitmap> horno = new Dictionary<string, SKBitmap>();
        private static readonly Dictionary<(SKBitmap, SKBitmap), SKBitmap> pilas = new Dictionary<(SKBitmap, SKBitmap), SKBitmap>();
        private static readonly Dictionary<string, Rocola.Nativo.Letra> letras = new Dictionary<string, Rocola.Nativo.Letra>();
        internal static readonly Color Ambar = Color.FromArgb(255, 196, 60);
        internal static SKBitmap Nuevo(string familia, float pt)
        {
            string clave = familia + "\u0001" + pt.ToString(CultureInfo.InvariantCulture);
            lock (horno)
            {
                SKBitmap b;
                if (horno.TryGetValue(clave, out b)) return b;
                Rocola.Nativo.Letra f;
                if (!letras.TryGetValue(clave, out f)) { f = Rocola.Nativo.Letra.EnPuntos(familia, pt, true); letras[clave] = f; }
                const string texto = "NUEVO";
                SizeF sz = TextoGdiPlus.Mide(texto, f, AjusteLetra.DelSistema, new SizeF(999, 999999f), FormatoTexto.TipograficoCompartido);
                int w = (int)Math.Ceiling(sz.Width) + 16, h = (int)Math.Ceiling(sz.Height) + 5;
                if (w < 8) w = 8; if (h < 8) h = 8;
                b = Mapas.Nuevo(w, h);
                using (SKCanvas g = new SKCanvas(b))
                {
                    bool suave = true;
                    g.Clear(Color.Transparent.Sk());
                    using (SKPath gp = Form1.RocolaOsFv2Contorno(new Rectangle(0, 0, w - 1, h - 1), Math.Min(7, (h - 1) / 2)))
                    {
                        using (SKPaint fondo = new SKPaint { Color = Color.FromArgb(200, 0, 0, 0).Sk() }) Pixel.Rellena(g, gp, fondo, suave);
                        using (SKPaint sb = new SKPaint { Color = Color.FromArgb(110, Ambar).Sk() }) Pixel.Rellena(g, gp, sb, suave);
                        using (SKPaint pn = new SKPaint { Color = Color.FromArgb(220, Ambar).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, gp, pn, suave);
                    }
                    FormatoTexto sf = new FormatoTexto(); sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro; sf.Banderas = BanderasTexto.SinPartir;
                    using (SKPaint sb = new SKPaint { Color = Color.FromArgb(255, 244, 205).Sk() })
                        TextoGdiPlus.Escribe(g, texto, f, AjusteLetra.Suave, sb, new RectangleF(0, 0, w, h), sf);
                }
                horno[clave] = b;
                return b;
            }
        }
        // la pastilla del genero (puede ser null) debajo de «NUEVO»: un solo mapa, alineado a la izquierda y pegado abajo (donde la casilla pone la del genero)
        internal static SKBitmap Apila(SKBitmap nuevo, SKBitmap genero)
        {
            if (genero == null) return nuevo;
            lock (horno)
            {
                SKBitmap b;
                if (pilas.TryGetValue((nuevo, genero), out b)) return b;
                int sep = 2, w = Math.Max(nuevo.Width, genero.Width), h = nuevo.Height + sep + genero.Height;
                b = Mapas.Nuevo(w, h);
                using (SKCanvas g = new SKCanvas(b))
                {
                    g.Clear(Color.Transparent.Sk());
                    Imagenes.Pinta(g, nuevo, new SKRect(0, 0, nuevo.Width, nuevo.Height), new SKRect(0, 0, nuevo.Width, nuevo.Height), Filtro.DeFabrica, false, false);
                    Imagenes.Pinta(g, genero, new SKRect(0, 0, genero.Width, genero.Height), new SKRect(0, nuevo.Height + sep, genero.Width, nuevo.Height + sep + genero.Height), Filtro.DeFabrica, false, false);
                }
                pilas[(nuevo, genero)] = b;
                return b;
            }
        }
    }

    public partial class Form1
    {
        internal static SKPath RocolaOsFv2Contorno(Rectangle r, int radio) { return ContornoRedondo(r, radio); }
    }
}
