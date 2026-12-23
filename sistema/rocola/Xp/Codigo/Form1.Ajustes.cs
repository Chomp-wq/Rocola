// LA VENTANA DE AJUSTES (Ctrl+F3) y el asistente de botones
//
// Parte de Form1. La clase esta repartida en varios archivos por temas -son todos "partial class Form1"-
// para poder venir a tocar UNA cosa sin leerse el programa entero. Aqui no hay nada nuevo: es el mismo
// codigo que estaba en Form1.cs, movido tal cual.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing; using Rocola.Nativo; using SkiaSharp;   // EN LINUX: las piezas de Ctrl+F3, el aviso de siempre, FamiliaUi y RoundRect dibujan con SkiaSharp directo y las funciones nativas (Xp/Nativo), sin GDI+; de System.Drawing quedan los tipos de valor (Color, Rectangle, Point, Size), y System.Drawing.Drawing2D e Imaging de XP ya no hacen falta
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Rocola
{
    public partial class Form1   // EN LINUX: (XP) «: Form». La rocola no hereda de nada: es la duena de su ventana, que le abre la pantalla nativa; lo que XP usaba de Form, con sus nombres, esta en Nativo/Form1.Ventana.cs
    {

        // ANCHO DE UN TEXTO, MEDIDO COMO SE VA A DIBUJAR.
        //
        // De aqui salian varios letreros cortados: "LETRA B" con la B a medias, "pagina 3 de 12" que se
        // quedaba en "de 1", "Inserta una moneda" comida por la derecha. Todos por lo mismo: la caja se medía
        // con UNA cosa y el texto se pintaba con OTRA, y GDI+ no da el mismo ancho segun con que formato se
        // le pregunte (ni el mismo que TextRenderer, que es GDI y otro motor distinto). Con la letra chica la
        // diferencia son un par de pixeles y no se nota; en una pantalla grande, con la letra grande, la
        // diferencia crece con el cuerpo y se come la ultima palabra.
        //
        // Aqui se mide SIEMPRE con el mismo formato con el que se dibuja, sin ancho maximo (para que no
        // parta ni recorte al medir), y se redondea HACIA ARRIBA: una caja un pixel de mas no se ve; uno de
        // menos, si.
        private static readonly FormatoTexto SfMedir = CreaSfMedir();   // EN LINUX: StringFormat -> FormatoTexto (Nativo/TextoGdiPlus.cs: como acomoda GDI+ un texto en su caja)
        private static FormatoTexto CreaSfMedir()   // EN LINUX: StringFormat -> FormatoTexto
        {
            FormatoTexto sf = new FormatoTexto(FormatoTexto.TipograficoCompartido);   // EN LINUX: new StringFormat(StringFormat.GenericTypographic): una copia del tipografico COMPARTIDO tal como este en ese momento
            sf.Banderas |= BanderasTexto.SinPartir | BanderasTexto.ContarEspacios;   // EN LINUX: FormatFlags |= NoWrap | MeasureTrailingSpaces (las anade; los mismos numeros)
            return sf;
        }
        private static int AnchoTexto(AjusteLetra g, string t, Rocola.Nativo.Letra f)   // EN LINUX: (Graphics g, string t, Font f): del Graphics, MeasureString solo mira su modo de letra (TextRenderingHint), que llega a la vista (PORT_DIBUJO.md: el estado que cambia entre llamadas va de parametro); Font -> Letra
        {
            if (f == null || string.IsNullOrEmpty(t)) return 0;   // EN LINUX: (XP) g == null ||: el modo de letra es un valor y no puede faltar
            // El formato tipografico mide el texto DESNUDO; DrawString con un formato normal le pone un poco
            // de aire a los lados. Ese aire se suma aqui (es proporcional al cuerpo) para que la caja calculada
            // aguante lo que de verdad se pinta.
            float w = TextoGdiPlus.Mide(t, f, g, new SizeF(int.MaxValue, 999999f), SfMedir).Width;   // EN LINUX: g.MeasureString(t, f, int.MaxValue, SfMedir): con un ancho, MeasureString mide en una caja de ese ancho y 999999 de alto (Graphics.cs de .NET; Nativo/TextoGdiPlus.cs)
            return (int)Math.Ceiling(w + f.Puntos * 0.34f);   // EN LINUX: Font.SizeInPoints -> Letra.Puntos
        }
        // ...Y EL FORMATO CON EL QUE SE DIBUJA, que es la otra mitad de la misma regla.
        //
        // El formato normal de GDI+ (new StringFormat()) viene con RECORTE POR CARACTERES: si el texto no cabe
        // entero en su caja, le quita la ultima letra y lo dibuja mas corto, sin avisar de nada. Y lo hace
        // incluso dandole la caja EXACTA que acaba de medirse: basta con que el dibujo pida un pixel mas que
        // la medida. De ahi salia "LO MAS SONAD" en vez de "LO MAS SONADO".
        //
        // Este formato no recorta NUNCA y deja que un glifo asome del rectangulo. Asi, si la medida se queda
        // corta por un pixel, el texto se sale un pixel -que no se ve- en vez de perder una letra -que si se
        // ve-. Y se le quita el limite de linea, que si no una caja mas baja que la letra no pinta NADA.
        private static FormatoTexto CreaSfDibuja(Alinea horiz)   // EN LINUX: StringFormat CreaSfDibuja(StringAlignment) -> FormatoTexto y Alinea (Near, Center y Far con sus numeros); todos la llaman ya asi (Form1.Vistas.cs desde la tanda 4: la firma de XP con StringAlignment ya no existe)
        {
            FormatoTexto sf = new FormatoTexto(FormatoTexto.TipograficoCompartido);   // EN LINUX: new StringFormat(StringFormat.GenericTypographic): una copia del tipografico COMPARTIDO tal como este en ese momento
            sf.Horizontal = horiz; sf.Vertical = Alinea.Centro;   // EN LINUX: Alignment y LineAlignment = Center
            sf.Banderas |= BanderasTexto.SinPartir;   // EN LINUX: FormatFlags |= NoWrap (la anade)
            sf.Banderas &= ~BanderasTexto.SoloEnteros;   // EN LINUX: FormatFlags &= ~LineLimit (la quita)
            sf.Corte = CorteTexto.Nada;   // EN LINUX: Trimming = None
            return sf;
        }

        // La misma medida cuando aun no hay un Graphics a mano (acomodo de controles).
        private static int AnchoTexto(string t, Rocola.Nativo.Letra f)   // EN LINUX: Font -> Letra (Nativo/Letras.cs); quien la llamaba con la Font de una vista o de un rotulo ya la llama con su Letra (Form1.Vistas.cs, la de GeneroView)
        {
            if (string.IsNullOrEmpty(t) || f == null) return 0;
            // EN LINUX: (XP) using (Bitmap b = new Bitmap(1, 1)) -- el mapa de 1x1 solo servia para tener un Graphics con que medir
            // EN LINUX: (XP) using (Graphics g = Graphics.FromImage(b)) -- un Graphics recien hecho lleva el modo de letra de fabrica (TextRenderingHint.SystemDefault), que es lo unico suyo que mira la medida: va en la linea de abajo
                return AnchoTexto(AjusteLetra.DelSistema, t, f);   // EN LINUX: el modo de letra de ese Graphics nuevo
        }

        // NIVEL <-> PALABRA. En el archivo de configuracion los niveles se escriben "alto", "medio" y "bajo"
        // y no 2, 1 y 0: ese archivo se abre con el bloc de notas en el bar, y "nieblas=medio" se entiende sin
        // tener que descifrar nada.
        //
        // Y lo que NO se entienda cae en ALTO, que es como estaba la rocola antes de que esto existiera. Eso
        // cubre el "1" que escribio la version de ayer y cualquier cosa rara: nunca se le baja la calidad a
        // nadie por un archivo que no se supo leer.
        private static int NivelDe(string s)
        {
            string t = (s == null) ? "" : s.Trim().ToLowerInvariant();
            if (t == "bajo" || t == "0") return NivBajo;
            if (t == "medio") return NivMedio;
            return NivAlto;
        }
        private static string TextoNivel(int n)
        {
            return (n <= NivBajo) ? "bajo" : (n == NivMedio) ? "medio" : "alto";
        }

        // La familia de letra de la interfaz: se prueban por orden y se usa la primera que exista. En Windows XP
        // no hay Segoe UI, asi que ahi cae en Tahoma (la del sistema) y en equipos nuevos en Segoe UI.
        // Se busca UNA sola vez y se guarda. Antes se creaba una familia de letras nueva cada vez que se
        // abria la ventana de sonido, y una familia es un recurso del sistema que hay que devolver: como no
        // se devolvia, cada apertura dejaba uno colgado. Guardarla evita ademas la trampa contraria: la
        // familia de reserva (GenericSansSerif) es de Windows y NO se debe devolver nunca.
        private static string familiaUi;   // EN LINUX: FontFamily -> el nombre de la familia (Nativo/Letras.cs), que es lo unico que de ella usan quienes la piden (una Letra se pide por su nombre); un nombre no es un recurso, asi que lo de arriba sobre devolverla solo vale en XP
        private static string FamiliaUi()   // EN LINUX: FontFamily FamiliaUi() -> el nombre de esa familia (lo que era FamiliaUi().Name)
        {
            if (familiaUi != null) return familiaUi;
            string[] pref = { "Segoe UI", "Tahoma", "Verdana" };
            for (int i = 0; i < pref.Length; i++)
                try { familiaUi = Letras.Familia(pref[i]); return familiaUi; } catch { }   // EN LINUX: new FontFamily(nombre) -> Letras.Familia(nombre) (Nativo/Letras.cs): lanza ArgumentException si la familia no esta instalada, como GDI+, y se prueba la siguiente
            familiaUi = Letras.SinRemates;   // EN LINUX: FontFamily.GenericSansSerif: la generica sin remates de Windows XP, Microsoft Sans Serif (Letras.SinRemates)
            return familiaUi;
        }
        private bool ajustesAbiertos;

        // =================== ASISTENTE DE CONFIGURACION DE BOTONES ===================
        private string KeysFile() { return RutaDatos("rocola_teclas.txt"); }

        // Carga el mapeo de botones. Devuelve true solo si estan los 8 completos.
        private bool LoadKeys()
        {
            try
            {
                string f = KeysFile();
                if (!File.Exists(f)) return false;
                Tecla u = Tecla.None, d = Tecla.None, l = Tecla.None, r = Tecla.None, ok = Tecla.None, bk = Tecla.None, co = Tecla.None, sk = Tecla.None;   // EN LINUX: Keys -> Tecla, los mismos numeros
                string[] lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                {
                    string s = lines[i].Trim();
                    int eq = s.IndexOf('=');
                    if (eq <= 0) continue;
                    string name = s.Substring(0, eq).Trim().ToLower();
                    int val;
                    if (!int.TryParse(s.Substring(eq + 1).Trim(), out val)) continue;
                    if (val <= 0 || val > 0xFF) continue;   // solo una tecla sola (sin Ctrl/Alt/Shift): la rocola mira kc = tecla base
                    Tecla k = (Tecla)val;   // EN LINUX: Keys -> Tecla, los mismos numeros
                    if (name == "arriba") u = k;
                    else if (name == "abajo") d = k;
                    else if (name == "izquierda") l = k;
                    else if (name == "derecha") r = k;
                    else if (name == "poner") ok = k;
                    else if (name == "regresar") bk = k;
                    else if (name == "moneda") co = k;
                    else if (name == "saltar") sk = k;
                }
                if (u == Tecla.None || d == Tecla.None || l == Tecla.None || r == Tecla.None ||   // EN LINUX: Keys -> Tecla, los mismos numeros
                    ok == Tecla.None || bk == Tecla.None || co == Tecla.None || sk == Tecla.None) return false;   // EN LINUX: Keys -> Tecla, los mismos numeros
                // DOS FUNCIONES EN EL MISMO BOTON (el archivo editado a mano o a medias): la primera que se mira se queda
                // con el boton y la otra no responde nunca; con la moneda y PONER en el mismo, no se podria pedir nada.
                // El asistente no lo deja hacer ("cada boton debe ser distinto"): se vuelve a el.
                Tecla[] todas = { u, d, l, r, ok, bk, co, sk };   // EN LINUX: Keys -> Tecla, los mismos numeros
                for (int i = 0; i < todas.Length; i++)
                    for (int j = i + 1; j < todas.Length; j++)
                        if (todas[i] == todas[j]) return false;
                keyUp = u; keyDown = d; keyLeft = l; keyRight = r; keyOK = ok; keyBack = bk; keyCoin = co; keySkip = sk;
                return true;
            }
            catch { return false; }
        }

        private void SaveKeys()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("arriba=").Append((int)keyUp).Append("\r\n");
                sb.Append("abajo=").Append((int)keyDown).Append("\r\n");
                sb.Append("izquierda=").Append((int)keyLeft).Append("\r\n");
                sb.Append("derecha=").Append((int)keyRight).Append("\r\n");
                sb.Append("poner=").Append((int)keyOK).Append("\r\n");
                sb.Append("regresar=").Append((int)keyBack).Append("\r\n");
                sb.Append("moneda=").Append((int)keyCoin).Append("\r\n");
                sb.Append("saltar=").Append((int)keySkip).Append("\r\n");
                EscribeSeguro(KeysFile(), sb.ToString());
            }
            catch { }
        }

        // Inicia el asistente (primera vez, o con F8).
        private void StartConfig()
        {
            if (searchOpen) CloseSearch();
            configMode = true;
            configStep = 0;
            for (int i = 0; i < configCap.Length; i++) configCap[i] = Tecla.None;   // EN LINUX: Keys -> Tecla, los mismos numeros
            if (lblConfig != null) { lblConfig.Visible = true; PantallaRocola.VistaAlFrente(lblConfig); }   // EN LINUX: lblConfig.BringToFront(): por la pantalla (Nativo/PantallaRocola.Vistas.cs: SetChildIndex(this, 0))
            UpdateConfigPrompt(null);
        }

        private void UpdateConfigPrompt(string warn)
        {
            if (lblConfig == null) return;
            string t = "CONFIGURACION DE BOTONES DE LA ROCOLA\r\n\r\n";
            t += "Paso " + (configStep + 1) + " de " + RocolaOsPasos().Length + "\r\n\r\n";   // ROCOLA OS g420: (XP) t += "Paso " + (configStep + 1) + " de " + ConfigSteps.Length + "\r\n\r\n"; — con Rocola OS, 10 pasos: los 8 de XP y SUBIR y BAJAR VOLUMEN (RocolaOs/RocolaOs.TeclasVolumen.cs)
            t += "Presiona en la rocola el boton para:\r\n\r\n";
            t += ">>>   " + RocolaOsPasos()[configStep] + "   <<<";   // ROCOLA OS g421: (XP) t += ">>>   " + ConfigSteps[configStep] + "   <<<"; — el paso de los 10 (RocolaOs.TeclasVolumen.cs)
            if (warn != null) t += "\r\n\r\n" + warn;
            t += "\r\n\r\n\r\n(cada boton debe ser distinto)";
            lblConfig.Text = t;
            PantallaRocola.VistaAlFrente(lblConfig);   // EN LINUX: lblConfig.BringToFront(): por la pantalla (SetChildIndex(this, 0))
        }

        // Captura el boton presionado durante la configuracion.
        private void CaptureConfigKey(Tecla keyData, PulsoTecla msg)   // EN LINUX: (Keys, Message) -> (Tecla, PulsoTecla)
        {
            if (msg.Repetida) return;   // ignora auto-repeticion (boton mantenido); EN LINUX: (msg.LParam & 0x40000000) != 0 -> msg.Repetida, el bit 30 de WM_KEYDOWN
            Tecla k = keyData & Tecla.KeyCode;   // EN LINUX: Keys -> Tecla, los mismos numeros
            if (k == Tecla.None || k == Tecla.Menu || k == Tecla.ControlKey) return;   // ignora teclas vacias/control sueltas; EN LINUX: Keys -> Tecla, los mismos numeros
            if (RocolaOsCapturaVolumen(k)) return; for (int j = 0; j < configStep; j++)   // ROCOLA OS g423: (XP) for (int j = 0; j < configStep; j++) — los pasos 9 y 10 (el volumen; REGRESAR salta) los atiende RocolaOs.TeclasVolumen.cs
                if (configCap[j] == k) { UpdateConfigPrompt("Ese boton ya esta usado. Presiona OTRO."); return; }
            configCap[configStep] = k;
            configStep++;
            if (configStep >= RocolaOsPasos().Length) FinishConfig();   // ROCOLA OS g422: (XP) if (configStep >= ConfigSteps.Length) FinishConfig(); — con Rocola OS acaba tras el paso 10 (RocolaOs.TeclasVolumen.cs)
            else UpdateConfigPrompt(null);
        }

        private void FinishConfig()
        {
            keyUp = configCap[0]; keyDown = configCap[1]; keyLeft = configCap[2]; keyRight = configCap[3];
            keyOK = configCap[4]; keyBack = configCap[5]; keyCoin = configCap[6]; keySkip = configCap[7];
            SaveKeys();
            configMode = false;
            needConfig = false;
            if (lblConfig != null) lblConfig.Visible = false;
            this.Focus();
            ShowToast("¡Botones configurados!");
        }

        // El aviso se dibuja SIEMPRE en un bitmap de este tamano (por eso la textura se reusa y no cuesta nada),
        // pero la pastilla de color se ajusta al texto y va centrada dentro. Antes era fija en 380 y los avisos
        // largos ("No se pudo abrir el video: credito devuelto") salian cortados.
        private const int ToastW = 620, ToastH = 48, ToastMinW = 260;
        // Ancho de la pastilla para ESE texto (acotado): lo usan las dos formas de dibujarla, por GPU y por CPU,
        // para que se vea igual en las dos.
        internal static int AnchoToast(string text, Rocola.Nativo.Letra font)   // EN LINUX: Font -> Letra; el aviso sin tarjeta de Form1.cs la llama con la Letra del rotulo (Nativo/RotuloVista.cs), directo
        {
            int w = TextoGdi.Mide(text, font).Width + 44;   // EN LINUX: TextRenderer.MeasureText(text, font): la medida de GDI (Nativo/TextoGdi.cs; sin caja ni banderas, Bottom, como WinForms)
            return w < ToastMinW ? ToastMinW : (w > ToastW ? ToastW : w);
        }
#if ROCOLA_GPU
        private SKBitmap toastBmp; private int toastVer, toastTick = -1, toastBorde;   // EN LINUX: el mapa es un SKBitmap (Nativo/Mapas.cs)

        // LO QUE TAPA EL VIDEO (barrido del 12-10-2026). El cuadro de un video en ventana es una ventana de Windows ENCIMA
        // del panel de la tarjeta: lo que la tarjeta dibuje detras no se ve. Los avisos salian centrados (o a la derecha) y
        // con un video sonando se veian partidos por la mitad, o nada: "Pusiste...", "Inserta una moneda", la invitacion.
        // Devuelve hasta donde llega, por la derecha, la parte de la pantalla que se ve: con video, hasta el video.
        private int BordeLibreAvisos()
        { return BordeLibre(ClientSize.Width, videoOn && !videoFull && video != null && video.Visible, video != null ? video.Sitio.Left : 0); }   // EN LINUX: video.Left: el borde izquierdo de la capa del video
        // Pura: se prueba sin ventana ni video.
        internal static int BordeLibre(int ancho, bool videoEnVentana, int videoIzquierda)
        {
            if (videoEnVentana && videoIzquierda > ancho / 4 && videoIzquierda < ancho) return videoIzquierda - 8;
            return ancho;
        }
        private const int ToastMs = 1300, ToastInMs = 190, ToastOutMs = 260;   // ToastMs = lo mismo que dura el temporizador

        // Dibuja el aviso en su propio bitmap (se REUSA siempre el mismo: cero basura para el recolector) y le
        // sube la version, que es lo que hace que la GPU vuelva a subirlo.
        private void HorneaToast(string text, Color back)
        {
            if (AvisoClaro()) { HorneaAviso(text, back); return; }   // el aviso que se entiende (SuenaVivoGpu.cs)
            if (toastBmp == null) toastBmp = Mapas.Nuevo(ToastW, ToastH);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
            toastBorde = BordeLibreAvisos();   // con video, el aviso se centra en lo que se ve y no pasa de ahi
            PintaToastHasta(toastBmp, text, back, lblToast.Font, toastBorde - 24);   // EN LINUX: la Letra de lblToast (el rotulo de la pantalla: Nativo/RotuloVista.cs), directo: la misma
            toastVer++; toastTick = TickVivo();
        }

        // 'maxAncho': lo mas que puede medir la pastilla (con video, lo que queda a su izquierda); si no cabe, puntos.
        internal static void PintaToastHasta(SKBitmap bmp, string text, Color back, Rocola.Nativo.Letra font, int maxAncho)   // EN LINUX: Bitmap -> SKBitmap y Font -> Letra
        {
            using (SKCanvas g = new SKCanvas(bmp))   // EN LINUX: Graphics.FromImage
            {
                g.Clear(Color.Transparent.Sk());   // EN LINUX: Graphics.Clear
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                AjusteLetra modoLetra = AjusteLetra.Suave;   // gris: ClearType deja flecos sobre transparente; EN LINUX: g.TextRenderingHint = TextRenderingHint.AntiAlias
                int tw = Math.Min(AnchoToast(text, font), Math.Max(ToastMinW, maxAncho));   // el texto MANDA el ancho de la pastilla
                int x0 = (ToastW - tw) / 2;
                using (SKPath gp = RoundRect(new Rectangle(x0, 0, tw, ToastH), 16))   // EN LINUX: RoundRect (abajo) da el SKPath (lo que era el GraphicsPath: par-impar y con la figura cerrada), soltado como en XP
                {
                    using (SKPaint b = PinturaXp.Pincel(RocolaOsVidrio.Con(RocolaOsVidrio.Buscador, back))) Pixel.Rellena(g, gp, b, suave);   // EN LINUX: SolidBrush -> SKPaint con su color (Nativo/PinturaXp.cs) y FillPath (Nativo/Pixel.cs) con ese SKPath, directo   // ROCOLA OS g365: (XP) using (SKPaint b = PinturaXp.Pincel(back)) Pixel.Rellena(g, gp, b, suave);   // EN LINUX: SolidBrush -> SKPaint con su color (Nativo/PinturaXp.cs) y FillPath (Nativo/Pixel.cs) con ese SKPath, directo — VI6: el relleno del aviso de color baja a 0,82 de su alfa para dejar ver lo de detras desenfocado (RocolaOs/RocolaOs.CieloVidrio.cs); apagado o sin ROCOLA_OS, el color tal cual
                    using (SKPaint pe = PinturaXp.Pluma(Color.FromArgb(70, 255, 255, 255), 1.5f)) Pixel.Traza(g, gp, pe, suave);   // filo claro: lo despega del fondo; EN LINUX: Pen -> SKPaint de trazo (inglete y puntas planas, Nativo/PinturaXp.cs) y DrawPath (Nativo/Pixel.cs) con ese SKPath, directo
                }
                using (SKPaint b = PinturaXp.Pincel(Color.White))   // EN LINUX: SolidBrush -> SKPaint
                // EN LINUX: (XP) using (StringFormat sf = new StringFormat()) -- un FormatoTexto no hay que soltarlo: se crea en la primera linea del bloque
                {
                    FormatoTexto sf = new FormatoTexto(); sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro;   // EN LINUX: new StringFormat() (el de fabrica, no el compartido); Alignment y LineAlignment = Center
                    sf.Banderas = BanderasTexto.SinPartir; sf.Corte = CorteTexto.PuntosPorLetra;   // EN LINUX: FormatFlags = NoWrap (deja solo esa) y Trimming = EllipsisCharacter
                    TextoGdiPlus.Escribe(g, text, font, modoLetra, b, new RectangleF(x0 + 10, 0, tw - 20, ToastH), sf);   // EN LINUX: DrawString (Nativo/TextoGdiPlus.cs) con el modo de letra a la vista
                }
            }
        }

        // CURVA del aviso (funcion pura, para poder comprobarla): baja desde arriba mientras aparece, se queda
        // quieto, y al final sube un poco mientras se desvanece.
        internal static void CurvaToast(int dt, out float alpha, out float dy)
        {
            alpha = 1f; dy = 0f;
            if (dt < 0 || dt >= ToastMs) { alpha = 0f; return; }
            if (dt < ToastInMs)
            {
                float q = dt / (float)ToastInMs;
                float e = 1f - (1f - q) * (1f - q) * (1f - q);   // frenado suave al llegar
                alpha = e; dy = -30f * (1f - e);
            }
            else if (dt > ToastMs - ToastOutMs)
            {
                float q = (dt - (ToastMs - ToastOutMs)) / (float)ToastOutMs;
                alpha = 1f - q; dy = -16f * q;
            }
        }

        // Estado del aviso para la GPU: entra deslizandose desde arriba mientras aparece, se queda quieto, y
        // al final sube un poco mientras se desvanece. El avance va con el reloj, asi que se ve fluido a los
        // fps que de el equipo (no a los 24 del temporizador).
        private GpuToast BuildToastState()
        {
            GpuToast t = new GpuToast();
            if (toastTick == -1 || toastBmp == null) return t;
            int dt = Environment.TickCount - toastTick;
            if (dt < 0 || dt >= ToastMs) { toastTick = -1; return t; }
            float a, dy; CurvaToast(dt, out a, out dy);
            t.Has = true; t.Bmp = toastBmp; t.Ver = toastVer;
            t.X = ((toastBorde > 0 ? toastBorde : ClientSize.Width) - ToastW) * 0.5f;   // centrado en lo que se ve
            t.Y = 80f + dy;
            t.Alpha = a;
            return t;
        }
#endif

        private static SKPath RoundRect(Rectangle r, int radius)   // EN LINUX: GraphicsPath -> SKPath; la piden tambien Form1.Pared.cs (el contorno) y Form1.cs (la forma del aviso sin tarjeta)
        {
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d < 1) d = 1;
            SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };   // EN LINUX: new GraphicsPath(): un SKPath con el relleno de fabrica de GDI+ (Alternate, par-impar)
            p.ArcTo(new SKRect(r.X, r.Y, (float)r.X + d, (float)r.Y + d), 180, 90, true);   // EN LINUX: p.AddArc(x, y, w, h, 180, 90): el arco de la caja (x, y, x + w, y + h); el primero empieza la figura (forceMoveTo), como GraphicsPath
            p.ArcTo(new SKRect(r.Right - d, r.Y, (float)(r.Right - d) + d, (float)r.Y + d), 270, 90, false);   // EN LINUX: p.AddArc: con la figura abierta, GraphicsPath une el arco con una linea al punto anterior (sin forceMoveTo)
            p.ArcTo(new SKRect(r.Right - d, r.Bottom - d, (float)(r.Right - d) + d, (float)(r.Bottom - d) + d), 0, 90, false);   // EN LINUX: p.AddArc, unido al anterior
            p.ArcTo(new SKRect(r.X, r.Bottom - d, (float)r.X + d, (float)(r.Bottom - d) + d), 90, 90, false);   // EN LINUX: p.AddArc, unido al anterior
            p.Close();   // EN LINUX: CloseFigure
            return p;
        }

        // ---- Cola unificada (canciones + videos, en orden) + creditos ----
        private enum AddResult { Added, NoCredit, Repeat, Danada }   // Danada: esa cancion ya fallo por archivo danado (AperturaAudio.cs)

        private AddResult AddItem(PlayItem it)
        {
            if (it == null) return AddResult.Repeat;
            // UNA CANCION QUE YA FALLO POR ESTAR DANADA no se vuelve a poner: se avisa al momento y no se cobra (antes
            // entraba, fallaba al llegarle el turno y devolvia el credito, una y otra vez). Va antes que los creditos:
            // de nada sirve pedir una moneda para algo que no va a sonar.
            if (!it.IsVideo && it.Song != null && EstaDanada(it.Song.Path)) return AddResult.Danada;
            if (RocolaOsFiestaPone(it, out AddResult libre)) return libre; if (credits <= 0)   // ROCOLA OS g1960: (XP) if (credits <= 0) — (la 59, modo fiesta) en la fiesta con canciones libres se crea y se gasta un credito aqui mismo (RocolaOs/RocolaOs.ModoFiesta.cs); sin fiesta, false
            {   // sin creditos no se puede poner nada, y ademas la capsula se SACUDE: a las dos de la
                // manana nadie lee el letrero, pero un movimiento si se ve.
                if (pastCred != null) { pastCred.Aviso(); pastCred.Invalidate(); }
                return AddResult.NoCredit;
            }
            // no repetir lo mismo dos veces seguidas (lo ultimo en sonar/encolar)
            PlayItem last = RocolaOsCasaUltima((queue.Count > 0) ? queue[queue.Count - 1] : nowPlaying);   // ROCOLA OS g830: (XP) PlayItem last = (queue.Count > 0) ? queue[queue.Count - 1] : nowPlaying; — la cancion «puesta por la casa» (musica desde la app de Spotify) no cuenta para no repetir la ultima (RocolaOs/RocolaOs.MusicaCasaPantalla.cs)
            if (last != null && (string.Equals(last.PathKey(), it.PathKey(), StringComparison.OrdinalIgnoreCase) || RocolaOsMismaCancion(last, it))) return AddResult.Repeat;   // ROCOLA OS g230: (XP) if (last != null && string.Equals(last.PathKey(), it.PathKey(), StringComparison.OrdinalIgnoreCase)) return AddResult.Repeat; — con el modo Spotify, una de Spotify y una tuya que son la misma grabacion cuentan como la misma (RocolaOs/RocolaOs.SpotifyRepetida.cs); sin el modo, false
            if (RocolaOsYaEnColaFrena(it)) return AddResult.Repeat; queue.Add(it); RefrescaCola(); PrecalientaSiguiente();   // ROCOLA OS g1631: (XP) queue.Add(it); RefrescaCola(); PrecalientaSiguiente(); — (la 55, F32) con ya_en_cola, una que ya espera en la cola (no la ultima) no entra ni se cobra y el que llamo pone «Esa ya está en la cola» (RocolaOs/RocolaOs.YaEnCola.cs); VERDE otra vez en 3 s la deja entrar; apagada, false
            // EL TURNO SE APUNTA AQUI Y NO EN EL AVISO, a proposito: aqui la cola esta como quedo justo
            // al meterla, y unas lineas mas abajo PlayNext puede sacar la primera y correrlo todo.
            RocolaOsInfCede(it); turnoPuesto = queue.Count;   // ROCOLA OS g2600: (XP) turnoPuesto = queue.Count; — (la 59) lo del infinito que espera sale antes de contar el lugar: el aviso decia «lugar 2» de una que va siguiente (RocolaOs/RocolaOs.InfinitoFila.cs)
            double[] antes = new double[queue.Count - 1];
            for (int i = 0; i < queue.Count - 1; i++) antes[i] = SegundosQueSuenan(queue[i].PathKey());   // sin los silencios que se saltan
            turnoSegs = EsperaSegundos(antes, RestanDeLaQueSuena());
            VuelaALaCola(it.Disc); RocolaOsBusVuela();   // se VE: la portada sale de la pared y aterriza en la pastilla de la cola   // ROCOLA OS g2082: (XP) VuelaALaCola(it.Disc); — (la 59, viva_vuela) desde el buscador, la portada de su tarjeta vuela a la fila (RocolaOs/RocolaOs.VivaBuscador59.cs); apagado, nada
#if ROCOLA_GPU
            VuelaBoleto(it);         // y dentro de un disco, la cancion sale de su fila (DiscoVivoGpu.cs)
            ultimoPedido = it;       // para el aviso claro (SuenaVivoGpu.cs)
            NotaPedidoAsistente();   // la guia de la estrella sabe que ya se logro, venga de un disco o del
                                     // buscador: todo pedido pasa por aqui (AsistenteGuiaRocola.cs)
#endif
            RecordPlay(it);                                              // estadisticas: cuenta lo pedido
            credits--; RocolaOsPedidaApunta(it, credits);   // ROCOLA OS g1510: (XP) credits--;                                                   // cada cosa cuesta 1 credito — (FV4) la pedida ya cobrada se apunta (cancion, hora y tanda; solo rutas o ids de Spotify y numeros); con las claves apagadas, nada
            UpdateCredits();
            if (nowPlaying == null) PlayNext();   // nada sonando -> arranca (PlayNext guarda el estado); si algo suena, solo se encola
            else { UpdateNowPlayingUI(); SaveState(); }   // estado vivo: cola/creditos cambiaron
            FestejaEnElCielo();   // y cruza una fugaz dorada (CieloVivoGpu.cs)
            return AddResult.Added;
        }

        // Aviso de cancion agregada, con acumulacion: si agregas varias rapido (mientras el aviso sigue),
        // dice "Cancion agregada", "Cancion agregada  X2", "X3"... para que quede claro cuantas van y no confunda.
        private void ShowSongAddedToast(bool search)
        {
            songTotal = SameToastActive(ToastKind.Song) ? songTotal + 1 : 1;
            // EL TURNO SUSTITUYE AL "X2". Antes, al pedir varias seguidas, el aviso contaba cuantas
            // llevabas; el turno dice algo mejor y lo dice solo, porque el puesto de la ultima YA sube
            // con cada una. Y si no se supiera el puesto -no deberia pasar- se vuelve al de siempre.
            string msg = TextoTurno(turnoPuesto, turnoSegs);
            if (msg.Length == 0) msg = songTotal > 1 ? "Cancion agregada  X" + songTotal : "Cancion agregada";
            AvisoPedido();   // con tarjeta grafica y avisos claros: "Pusiste «El Rey»" y cuanto falta (SuenaVivoGpu.cs)
            if (search) ShowSearchToast(msg, true); else ShowToast(msg);
            MarkToast(ToastKind.Song);
        }

        // LA MONEDA CUENTA AUNQUE HAYA UNA VENTANA DE AJUSTES ABIERTA (novena tanda, 12-10-2026). La moneda solo se oia en
        // la ventana principal (ProcessCmdKey): con Ctrl+F3 o las carpetas de musica abiertas, el pulso del monedero le
        // llegaba a esa ventana y el dinero del cliente se perdia. Estas ventanas no tienen donde escribir, asi que la
        // tecla de la moneda no le quita nada al encargado. Un pulso es una moneda: la autorrepeticion de un pulso que se
        // queda apretado no suma (como en ProcessCmdKey).
        private void MonedaTambienAqui(Hoja dlg)   // EN LINUX: Form -> Hoja (Nativo/Hoja.cs): Ctrl+F2, Ctrl+F3 y el historial de caratulas, las tres hojas nativas, con su KeyPreview (TeclaAntes y TeclaArribaAntes)
        {
            bool abajo = false;
            // EN LINUX: (XP) dlg.KeyPreview = true; suscribirse a TeclaAntes y TeclaArribaAntes (el KeyDown y el KeyUp de la ventana con KeyPreview) lo pone
            dlg.TeclaAntes += delegate (PulsoTecla ke)   // EN LINUX: dlg.KeyDown con KeyPreview: la ventana ve la tecla antes que la pieza del foco
            {
                if (!IsCoin(ke.KeyCode)) return;
                ke.Handled = true; ke.SuppressKeyPress = true;
                if (abajo) return;
                abajo = true;
                AddCoin();
            };
            dlg.TeclaArribaAntes += delegate (PulsoTecla ke) { if (IsCoin(ke.KeyCode)) abajo = false; };   // EN LINUX: dlg.KeyUp con KeyPreview
        }

        // Suma creditos (la moneda) y actualiza el letrero
        private void AddCoin()
        {
            credits += CreditsPerCoin;
            // ANTES de UpdateCredits, a proposito: la pastilla se guarda el numero de AHORA para rodar
            // desde el, y quien lo cambia es la linea de mas abajo.
            if (pastCred != null) { pastCred.Moneda(); pastCred.Invalidate(); }
            statsCoins++; statsCreditsAdded += CreditsPerCoin; statsDirty = true;   // estadisticas
            UpdateCredits();
            SaveState();   // estado vivo: si se corta la luz, el dinero del cliente no se pierde
            FestejaEnElCielo();   // una fugaz dorada por la moneda (CieloVivoGpu.cs)
            // Monedas rapidas seguidas: el aviso SUMA (+4, +8, +12...) en vez de reiniciar; si ya paso su
            // tiempo (el usuario fue lento), arranca de nuevo en +4.
            coinTotal = SameToastActive(ToastKind.Coin) ? coinTotal + CreditsPerCoin : CreditsPerCoin;
            // El letrero sale siempre, tambien con la moneda cayendo a la vista (SuenaVivoGpu.cs) y con el buscador
            // abierto: la moneda se ve abajo, en la capsula, y el que la metio esta mirando arriba.
            ShowToast("+" + coinTotal + " creditos", Color.FromArgb(40, 165, 90));
            MarkToast(ToastKind.Coin);
        }
    }
}
