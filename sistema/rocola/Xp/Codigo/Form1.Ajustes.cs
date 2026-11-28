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

        // Bitacora de DIAGNOSTICO (diagnostico=1 en config): apunta los eventos clave (video, animaciones,
        // cambios de render) con hora en rocola_diagnostico.txt junto al exe. Para cazar a distancia lo que
        // pasa en el fierro real sin adivinar. Apagada no cuesta nada; el archivo se recorta solo a ~2 MB.
        // ==========  QUE HAY DESPUES DEL CABLE  ==========
        //
        // Todo lo que mide la rocola -el EQ automatico, los graves, el nivelado- es del ARCHIVO, y eso vale en
        // cualquier equipo. Lo que la rocola NO puede saber por su cuenta es lo que pasa DESPUES de que el
        // sonido sale: si Windows le esta metiendo sus propias "mejoras" (Loudness, Bass Boost, sonido
        // envolvente virtual...), con que configuracion de bocinas cree que esta hablando, o si esta
        // remezclando el estereo a 5.1. Dos ecualizadores peleandose es la receta para que el bajo profundo
        // suene embarrado y el EQ automatico no acierte.
        //
        // Nada de esto se puede adivinar oyendo. Pero Windows SI lo tiene apuntado, y se puede leer. Aqui se
        // lee y se cuenta en la ventana de sonido, en cristiano. No se toca nada: la rocola no va a cambiar la
        // configuracion de Windows por su cuenta; avisa y ya.
        //
        // (Windows XP no guarda nada de esto: alli el panel de la tarjeta -Realtek y compania- es el unico
        // sitio donde mirarlo, y se dice asi.)
        internal struct SalidaWin
        {
            public string Nombre;
            public int Hz, Bits, Canales;   // con lo que Windows MEZCLA todo antes de mandarlo a la tarjeta
            public int Bocinas;             // configuracion de bocinas elegida en Windows (mascara de canales)
            public int RangoCompleto;       // cuales de esas bocinas declaro el usuario "de rango completo"
            public int Efectos;             // -1 = no se sabe, 0 = apagadas, 1 = encendidas
        }

        private const string MMDev = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\MMDevices\\Audio\\Render";
        // Los nombres de las propiedades son GUIDs con un numero detras; son los de Windows, no inventados.
        private const string PkNombre = "{b3f8fa53-0004-438e-9003-51a46e139bfc},6";   // nombre que se ve en el panel de sonido
        private const string PkDesc   = "{a45c254e-df1c-4efd-8020-67d146a850e0},2";   // "Altavoces", por si no hay nombre
        private const string PkFormato= "{f19f064d-082c-4e27-bc73-6882a1bb8e4c},0";   // con que mezcla Windows (WAVEFORMATEX)
        private const string PkBocinas= "{1da5d803-d492-4edd-8c23-e0c0ffee7f0e},4";   // configuracion de bocinas elegida
        private const string PkRango  = "{1da5d803-d492-4edd-8c23-e0c0ffee7f0e},3";   // cuales son de rango completo
        private const string PkSinFx  = "{1da5d803-d492-4edd-8c23-e0c0ffee7f0e},5";   // 1 = "deshabilitar todas las mejoras"

        // Las salidas de sonido ACTIVAS, con lo que Windows tenga apuntado de cada una. Lista vacia = no se pudo
        // leer (Windows XP, o la clave no esta donde se espera): eso NO es un fallo, es que no hay dato.
        private static List<SalidaWin> LeeSalidasWindows()
        {
            List<SalidaWin> r = new List<SalidaWin>();
            // EN LINUX: aqui XP lee del registro de Windows (RegistroAudio: RegOpenKeyEx y compania de advapi32) la clave
            // MMDevices\Audio\Render de cada salida activa: su nombre, con que mezcla Windows, las bocinas y si tiene «mejoras». Esa clave es de
            // Windows Vista: en el A4, con Windows XP, no existe y la lista sale vacia (lo que dice la ventana: en XP eso solo esta en el panel de
            // la tarjeta). En Linux no hay registro, ni un mezclador del sistema entre la rocola y la tarjeta: la lista sale vacia, igual que en
            // el bar.
                    // EN LINUX: (XP) foreach (string id in raiz.GetSubKeyNames())
                    // EN LINUX: (XP) {
                        // EN LINUX: (XP) try
                        // EN LINUX: (XP) {
                            // EN LINUX: (XP) using (RegistroAudio ep = raiz.OpenSubKey(id))
                            // EN LINUX: (XP) {
                                // EN LINUX: (XP) if (ep == null) continue;
                                // EN LINUX: (XP) object est = ep.GetValue("DeviceState");
                                // EN LINUX: (XP) if (est is int && (int)est != 1) continue;   // 1 = activa (las desconectadas no cuentan)
                                // EN LINUX: (XP) using (RegistroAudio pr = ep.OpenSubKey("Properties"))
                                // EN LINUX: (XP) {
                                    // EN LINUX: (XP) if (pr == null) continue;
                                    // EN LINUX: (XP) SalidaWin s2 = new SalidaWin();
                                    // EN LINUX: (XP) s2.Nombre = (pr.GetValue(PkNombre) as string) ?? (pr.GetValue(PkDesc) as string) ?? "salida de sonido";
                                    // EN LINUX: (XP) byte[] fmt = pr.GetValue(PkFormato) as byte[];
                                    // EN LINUX: (XP) LeeFormatoSalida(fmt, out s2.Canales, out s2.Hz, out s2.Bits);
                                    // EN LINUX: (XP) object bo = pr.GetValue(PkBocinas); if (bo is int) s2.Bocinas = (int)bo;
                                    // EN LINUX: (XP) object rc = pr.GetValue(PkRango);   if (rc is int) s2.RangoCompleto = (int)rc;
                                    // EN LINUX: (XP) object fx = pr.GetValue(PkSinFx);
                                    // EN LINUX: (XP) s2.Efectos = (fx is int) ? (((int)fx != 0) ? 0 : 1) : -1;   // el valor dice "deshabilitar", asi que va al reves
                                    // EN LINUX: (XP) r.Add(s2);
                                // EN LINUX: (XP) }
                            // EN LINUX: (XP) }
                        // EN LINUX: (XP) }
                        // EN LINUX: (XP) catch { }
                    // EN LINUX: (XP) }
                // EN LINUX: (XP) }
            // EN LINUX: (XP) }
            // EN LINUX: (XP) catch { }
            return r;
        }


        // EN LINUX: aqui XP tiene RegistroAudio, el lector del registro de Windows (RegOpenKeyEx, RegEnumKeyEx, RegQueryValueEx y RegCloseKey
        // de advapi32, con la vista de 64 bits) que usa LeeSalidasWindows. En Linux no hay registro (ver arriba).
        // EN LINUX: (XP) private sealed class RegistroAudio : IDisposable
        // EN LINUX: (XP) {
            // EN LINUX: (XP) private IntPtr handle;
            // EN LINUX: (XP) private int vista;
            // EN LINUX: (XP) [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
            // EN LINUX: (XP) private static extern int RegOpenKeyEx(IntPtr key, string name, int options, int access, out IntPtr result);
            // EN LINUX: (XP) [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
            // EN LINUX: (XP) private static extern int RegEnumKeyEx(IntPtr key, uint index, StringBuilder name, ref uint length,
                // EN LINUX: (XP) IntPtr reserved, IntPtr className, IntPtr classLength, IntPtr time);
            // EN LINUX: (XP) [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
            // EN LINUX: (XP) private static extern int RegQueryValueEx(IntPtr key, string name, IntPtr reserved, out uint type,
                // EN LINUX: (XP) [System.Runtime.InteropServices.Out] byte[] data, ref uint length);
            // EN LINUX: (XP) [System.Runtime.InteropServices.DllImport("advapi32.dll")]
            // EN LINUX: (XP) private static extern int RegCloseKey(IntPtr key);
// EN LINUX: (XP, en blanco)
            // EN LINUX: (XP) private static RegistroAudio Abre(IntPtr parent, string name, int view)
            // EN LINUX: (XP) {
                // EN LINUX: (XP) RegistroAudio result = new RegistroAudio();
                // EN LINUX: (XP) if (RegOpenKeyEx(parent, name, 0, 0x20019 | view, out result.handle) != 0) return null;
                // EN LINUX: (XP) result.vista = view;
                // EN LINUX: (XP) return result;
            // EN LINUX: (XP) }
            // EN LINUX: (XP) internal static RegistroAudio AbreSalidas()
            // EN LINUX: (XP) {
                // EN LINUX: (XP) IntPtr machine = new IntPtr(unchecked((int)0x80000002));
                // EN LINUX: (XP) return Abre(machine, MMDev, 0x100) ?? Abre(machine, MMDev, 0);
            // EN LINUX: (XP) }
            // EN LINUX: (XP) internal RegistroAudio OpenSubKey(string name)
            // EN LINUX: (XP) {
                // EN LINUX: (XP) return handle == IntPtr.Zero ? null : Abre(handle, name, vista);
            // EN LINUX: (XP) }
            // EN LINUX: (XP) internal string[] GetSubKeyNames()
            // EN LINUX: (XP) {
                // EN LINUX: (XP) List<string> names = new List<string>();
                // EN LINUX: (XP) if (handle == IntPtr.Zero) return names.ToArray();
                // EN LINUX: (XP) StringBuilder name = new StringBuilder(256);
                // EN LINUX: (XP) for (uint i = 0; i < 4096; i++)
                // EN LINUX: (XP) {
                    // EN LINUX: (XP) name.Length = 0; uint length = 256;
                    // EN LINUX: (XP) int error = RegEnumKeyEx(handle, i, name, ref length, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                    // EN LINUX: (XP) if (error != 0) break;
                    // EN LINUX: (XP) names.Add(name.ToString());
                // EN LINUX: (XP) }
                // EN LINUX: (XP) return names.ToArray();
            // EN LINUX: (XP) }
            // EN LINUX: (XP) internal object GetValue(string name)
            // EN LINUX: (XP) {
                // EN LINUX: (XP) if (handle == IntPtr.Zero) return null;
                // EN LINUX: (XP) // Una propiedad que cambia entre consultas no se interpreta parcialmente.
                // EN LINUX: (XP) for (int attempt = 0; attempt < 2; attempt++)
                // EN LINUX: (XP) {
                    // EN LINUX: (XP) uint length = 0, type;
                    // EN LINUX: (XP) if (RegQueryValueEx(handle, name, IntPtr.Zero, out type, null, ref length) != 0
                        // EN LINUX: (XP) || length > 65536) return null;
                    // EN LINUX: (XP) byte[] data = new byte[(int)length];
                    // EN LINUX: (XP) int error = RegQueryValueEx(handle, name, IntPtr.Zero, out type, data, ref length);
                    // EN LINUX: (XP) if (error == 234) continue; // ERROR_MORE_DATA
                    // EN LINUX: (XP) if (error != 0 || length > data.Length) return null;
                    // EN LINUX: (XP) if (type == 4 && length == 4) return BitConverter.ToInt32(data, 0);
                    // EN LINUX: (XP) if (type == 3)
                    // EN LINUX: (XP) {
                        // EN LINUX: (XP) if (length != data.Length) Array.Resize(ref data, (int)length);
                        // EN LINUX: (XP) return data;
                    // EN LINUX: (XP) }
                    // EN LINUX: (XP) if ((type == 1 || type == 2) && (length & 1) == 0)
                        // EN LINUX: (XP) return Encoding.Unicode.GetString(data, 0, (int)length).TrimEnd('\0');
                    // EN LINUX: (XP) return null;
                // EN LINUX: (XP) }
                // EN LINUX: (XP) return null;
            // EN LINUX: (XP) }
            // EN LINUX: (XP) public void Dispose()
            // EN LINUX: (XP) {
                // EN LINUX: (XP) if (handle == IntPtr.Zero) return;
                // EN LINUX: (XP) IntPtr old = handle; handle = IntPtr.Zero; RegCloseKey(old);
            // EN LINUX: (XP) }
        // EN LINUX: (XP) }

        // El registro puede envolver WAVEFORMATEX en una propiedad binaria (8 bytes).
        // Leer ese prefijo como audio daba 1 Hz y la pantalla acababa mostrando "0 kHz".
        // Solo se publican campos coherentes; un formato desconocido queda como no disponible.
        internal static bool LeeFormatoSalida(byte[] fmt, out int canales, out int hz, out int bits)
        {
            canales = hz = bits = 0;
            if (fmt == null || fmt.Length < 16) return false;
            int p = (fmt.Length >= 24 && BitConverter.ToUInt32(fmt, 0) == 0x41
                && BitConverter.ToUInt32(fmt, 4) == 1) ? 8 : 0;
            if (fmt.Length - p < 16) return false;
            int tag = BitConverter.ToUInt16(fmt, p);
            int ch = BitConverter.ToUInt16(fmt, p + 2);
            uint rate = BitConverter.ToUInt32(fmt, p + 4);
            uint bytes = BitConverter.ToUInt32(fmt, p + 8);
            int align = BitConverter.ToUInt16(fmt, p + 12);
            int depth = BitConverter.ToUInt16(fmt, p + 14);
            if (tag != 1 && tag != 3 && tag != 0xfffe) return false;
            if (ch < 1 || ch > 32 || rate < 8000 || rate > 768000) return false;
            if (depth != 8 && depth != 16 && depth != 24 && depth != 32 && depth != 64) return false;
            if (tag == 3 && depth != 32 && depth != 64) return false;
            if (align != ch * (depth / 8) || bytes != rate * (uint)align) return false;
            if (tag == 0xfffe)
            {
                if (fmt.Length - p < 40) return false;
                int extra = BitConverter.ToUInt16(fmt, p + 16);
                int valid = BitConverter.ToUInt16(fmt, p + 18);
                if (extra < 22 || extra > fmt.Length - p - 18 || valid < 1 || valid > depth) return false;
            }
            canales = ch; hz = (int)rate; bits = depth;
            return true;
        }

        // Traduce una mascara de canales de Windows a algo que se entienda.
        private static string NombreBocinas(int mascara)
        {
            if (mascara == 0) return "";
            bool sub = (mascara & 0x8) != 0;                 // canal de graves (subwoofer)
            int n = 0; for (int b = 0; b < 18; b++) if ((mascara & (1 << b)) != 0) n++;
            string bas;
            if (n <= 1) bas = "mono";
            else if (n == 2) bas = "estereo";
            else if (n == 4) bas = "cuadrafonico";
            else if (n == 6) bas = "5.1";
            else if (n == 8) bas = "7.1";
            else bas = n + " canales";
            return bas + (sub ? " (con subwoofer)" : "");
        }

        // La frase que se ensena en la ventana de sonido. Devuelve tambien si hay algo que ARREGLAR, para
        // pintarla en ambar en vez de en gris.
        private static string TextoSalida(out bool aviso)
        {
            aviso = false;
            List<SalidaWin> ls;
            try { ls = LeeSalidasWindows(); } catch { ls = new List<SalidaWin>(); }
            if (ls.Count == 0)
                return "Tu equipo: este Windows no guarda la configuracion de las bocinas donde se pueda leer.\n"
                     + "Revisa el panel de tu tarjeta de sonido (Realtek y companía) y deja sus mejoras APAGADAS.";
            // Si hay varias salidas activas se ensena la primera con mejoras encendidas (que es la que importa)
            // y, si ninguna las tiene, la primera de todas.
            SalidaWin s = ls[0];
            for (int i = 0; i < ls.Count; i++) if (ls[i].Efectos == 1) { s = ls[i]; break; }
            // DOS RENGLONES, y cada uno tiene que caber a lo ancho: el nombre del dispositivo lo pone el
            // fabricante y puede ser larguisimo ("Altavoces (2- High Definition Audio Device)"), asi que se
            // corta. Lo que se dice va de lo concreto a lo accionable.
            string nom = s.Nombre ?? "";
            if (nom.Length > 36) nom = nom.Substring(0, 34) + "..";
            StringBuilder sb = new StringBuilder(240);
            sb.Append("Tu equipo: ").Append(nom);
            if (s.Hz > 0) sb.Append("  -  Windows mezcla a ").Append((s.Hz / 1000f).ToString("0.#")).Append(" kHz");
            string bo = NombreBocinas(s.Bocinas);
            if (bo.Length > 0) sb.Append(", bocinas en ").Append(bo);
            if (s.Bocinas != 0 && s.RangoCompleto == 0) sb.Append(", sin graves propios");
            sb.Append('.');
            if (s.Efectos == 1)
            {
                aviso = true;
                sb.Append("\nWindows tiene sus MEJORAS ENCENDIDAS: ecualizan encima de la rocola. Apagalas en Panel de sonido -> tu salida -> Mejoras.");
            }
            else if (s.Canales > 2)
            {
                aviso = true;
                sb.Append("\nWindows reparte el estereo en ").Append(s.Canales).Append(" canales. Si tus bocinas son dos, ponlo en estereo: el reparto ensucia el bajo.");
            }
            else if (s.Efectos == 0) sb.Append("\nSin mejoras de Windows encima: la rocola tiene el sonido para ella sola, que es como debe ser.");
            // Efectos == -1: Windows no lo tiene apuntado. No se afirma que este limpio, que seria mentir.
            else sb.Append("\nWindows no dice si tiene mejoras puestas. Si algo suena raro, miralo en Panel de sonido -> tu salida -> Mejoras.");
            return sb.ToString();
        }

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

        // Ctrl+F3: ajuste VISUAL del sonido. Tres perillas: "volumen objetivo" (que tan fuerte quedan todas),
        // "fuerza" (cuanto se suben las bajitas) y "realce de brillo" (exciter tipo DSEE: re-crea el "aire" que el
        // MP3 recorta). Filosofia del nivelado: subir las flojas, NO bajar las que ya suenan fuerte. Todo se oye
        // al instante en la cancion actual y aplica a las siguientes.
        // ======================= PIEZAS DE LA VENTANA DE SONIDO (Ctrl+F3) =======================
        // Windows XP dibuja sus barras, casillas y botones como en 1995: cuadrados, grises y con el marco
        // hundido. En una rocola que por fuera es un cielo estrellado eso desentona muchisimo, asi que estas
        // piezas se pintan solas. Por dentro son controles normales de Windows (raton, teclado y foco funcionan
        // igual); solo cambia el dibujo: esquinas redondeadas, un color de acento por ajuste y nada de marcos.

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

        // Arma una fila de ajuste dentro de una tarjeta. Es un delegado propio porque en .NET 3.5 los Action
        // de la biblioteca solo llegan a cuatro argumentos.
        private delegate void FilaAjuste(int k, Tarjeta card, int y, string titulo, Color ac, int min, int max, bool conAuto);

        // TARJETA: el recuadro redondeado que agrupa unos cuantos ajustes bajo un titulo.
        private sealed class Tarjeta : Grupo   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs): la tarjeta hereda del grupo de la rocola como heredaba del panel de WinForms
        {
            public string Titulo = "";
            public Color Acento = Color.FromArgb(120, 200, 255);
            private Rocola.Nativo.Letra fTitulo;   // EN LINUX: Font -> Letra (Nativo/Letras.cs)
            protected override void Dispose(bool d) { if (d && fTitulo != null) { fTitulo.Dispose(); fTitulo = null; } base.Dispose(d); }
            public Tarjeta()
            {
                ((IPieza)this).Caja.RepintaConMedida = true;   // EN LINUX: SetStyle(UserPaint | AllPaintingInWmPaint | OptimizedDoubleBuffer | ResizeRedraw): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent;
            }
            protected override void Pinta(SKCanvas e)   // EN LINUX: OnPaint (de Panel) -> Pinta (de Grupo): el lienzo de la hoja con el origen en la tarjeta y recortado a ella (Nativo/Hoja.Pinta.cs)
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                AjusteLetra modoLetra = AjusteLetra.ClearTypeAjustada;   // EN LINUX: g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SKPath pa = ContornoRedondo(r, 12))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(22, 28, 56)))   // EN LINUX: SolidBrush -> SKPaint con su color (Nativo/PinturaXp.cs, lo que GDI+ hace con un pincel)
                using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(46, 58, 104), 1f))   // EN LINUX: new Pen(color): ancho 1, esquinas en inglete y puntas planas (Nativo/PinturaXp.cs)
                { Pixel.Rellena(g, pa, b, suave); Pixel.Traza(g, pa, pn, suave); }   // EN LINUX: FillPath y DrawPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (!string.IsNullOrEmpty(Titulo))
                {
                    using (SKPaint ac = PinturaXp.Pincel(Acento))   // EN LINUX: SolidBrush -> SKPaint
                    using (SKPath ba = ContornoRedondo(new Rectangle(16, 15, 4, 14), 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                        Pixel.Rellena(g, ba, ac, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                    if (fTitulo == null) fTitulo = Rocola.Nativo.Letra.EnPuntos(Font.Familia, 10.5f, true);   // una vez, no en cada repintado; EN LINUX: new Font(Font.FontFamily, 10.5f, FontStyle.Bold) -> la Letra de la misma familia, 10,5 puntos, negrita
                    using (SKPaint tb = PinturaXp.Pincel(Color.FromArgb(226, 234, 255)))   // EN LINUX: SolidBrush -> SKPaint
                        TextoGdiPlus.Escribe(g, Titulo, fTitulo, modoLetra, tb, new RectangleF(28, 12, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y): la caja (x, y, 0, 0) con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                }
            }
        }

        // DESLIZADOR: la barra de un ajuste. Riel redondeado, la parte ya recorrida en el color del ajuste y un
        // tirador redondo. Responde al raton (arrastrar o pulsar en cualquier punto) y al teclado (flechas de
        // una en una, AvPag/RePag de diez en diez, Inicio/Fin a los extremos).
        private sealed partial class Deslizador : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public int Minimum = 0, Maximum = 100;
            public Color Acento = Color.FromArgb(120, 200, 255);
            public event EventHandler Scroll;
            private int val;
            private bool arrastra;
            public Deslizador()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(... | ResizeRedraw | Selectable | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent;
                TabStop = true;
                Height = 22;
                caja.Mano = true;   // EN LINUX: Cursor = Cursors.Hand: la mano sobre la pieza (CajaPieza.Mano, la pone la hoja)
            }
            public int Value
            {
                get { return val; }
                set { int v = Acota(value); if (v != val) { val = v; Invalidate(); } }
            }
            private int Acota(int v) { return v < Minimum ? Minimum : (v > Maximum ? Maximum : v); }
            private const int Radio = 9;
            private int DeX(int x)
            {
                int w = Width - Radio * 2; if (w < 1) w = 1;
                float f = (x - Radio) / (float)w;
                if (f < 0f) f = 0f; else if (f > 1f) f = 1f;
                return Minimum + (int)(f * (Maximum - Minimum) + 0.5f);
            }
            private void Pon(int v)
            {
                v = Acota(v);
                if (v == val) return;
                val = v; Invalidate();
                if (Scroll != null) Scroll(this, EventArgs.Empty);
            }
            void IPieza.RatonAbajo(Raton e)   // EN LINUX: OnMouseDown -> RatonAbajo de la pieza (la hoja se lo da al bajar un boton encima: WM_LBUTTONDOWN...)
            { if (Enabled) { Focus(); arrastra = true; Pon(DeX(e.X)); } }   // EN LINUX: (XP) base.OnMouseDown(e): el aviso MouseDown de Control, que nadie escucha
            void IPieza.RatonMueve(Raton e)   // EN LINUX: OnMouseMove -> RatonMueve (con el boton abajo, a la pieza que lo capturo: la hoja)
            { if (arrastra && Enabled) Pon(DeX(e.X)); }   // EN LINUX: (XP) base.OnMouseMove(e): el aviso MouseMove, que nadie escucha
            void IPieza.RatonArriba(Raton e) { arrastra = false; }   // EN LINUX: OnMouseUp -> RatonArriba; (XP) base.OnMouseUp(e): el aviso MouseUp, que nadie escucha
            bool IPieza.QuiereTecla(Tecla k)   // EN LINUX: Keys -> Tecla, los mismos numeros; IsInputKey -> QuiereTecla: las que la pieza quiere antes de que la hoja las use para moverse (Control.PreProcessMessage)
            {
                if (k == Tecla.Left || k == Tecla.Right || k == Tecla.Up || k == Tecla.Down   // EN LINUX: Keys -> Tecla, los mismos numeros
                 || k == Tecla.PageUp || k == Tecla.PageDown || k == Tecla.Home || k == Tecla.End) return true;   // EN LINUX: Keys -> Tecla, los mismos numeros
                return false;   // EN LINUX: base.IsInputKey de un control propio da false (Control.IsInputKey, Control.cs:6950-6980: WM_GETDLGCODE de DefWindowProc, 0)
            }
            void IPieza.TeclaAbajo(PulsoTecla e)   // EN LINUX: OnKeyDown -> TeclaAbajo de la pieza con el foco (la hoja, en el orden de WinForms); KeyEventArgs -> PulsoTecla
            {
                if (!Enabled) { return; }   // EN LINUX: (XP) base.OnKeyDown(e): el aviso KeyDown de Control, que nadie escucha
                int salto = ((Maximum - Minimum) >= 40) ? 10 : 2;
                if (e.KeyCode == Tecla.Left || e.KeyCode == Tecla.Down) { Pon(val - 1); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.Right || e.KeyCode == Tecla.Up) { Pon(val + 1); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.PageDown) { Pon(val - salto); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.PageUp) { Pon(val + salto); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.Home) { Pon(Minimum); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.End) { Pon(Maximum); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                // EN LINUX: (XP) base.OnKeyDown(e); el aviso KeyDown de Control, que nadie escucha
            }
            void IPieza.AlRecibirFoco() { Invalidate(); }   // EN LINUX: OnGotFocus -> AlRecibirFoco (la hoja, WM_SETFOCUS); (XP) base.OnGotFocus(e): el aviso GotFocus, que nadie escucha
            void IPieza.AlPerderFoco() { Invalidate(); }   // EN LINUX: OnLostFocus -> AlPerderFoco (WM_KILLFOCUS); (XP) base.OnLostFocus(e): el aviso LostFocus, que nadie escucha
            // EN LINUX: (XP) protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }: la caja ya repinta al cambiar Enabled (CajaPieza.Enabled, como OnEnabledChanged de Control con UserPaint) y el aviso EnabledChanged no lo escucha nadie
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella (Nativo/Hoja.Pinta.cs)
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                int cy = Height / 2, alto = 6;
                Rectangle riel = new Rectangle(Radio, cy - alto / 2, Math.Max(1, Width - Radio * 2), alto);
                float f = (Maximum > Minimum) ? (val - Minimum) / (float)(Maximum - Minimum) : 0f;
                int cx = riel.X + (int)(riel.Width * f);
                Color ac = Enabled ? Acento : Color.FromArgb(92, 100, 124);
                using (SKPath pa = ContornoRedondo(riel, alto / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(38, 46, 82)))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.Rellena(g, pa, b, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (cx > riel.X + 1)
                    using (SKPath pa = ContornoRedondo(new Rectangle(riel.X, riel.Y, cx - riel.X, riel.Height), alto / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                    using (SKPaint b = PinturaXp.Pincel(ac))   // EN LINUX: SolidBrush -> SKPaint
                        Pixel.Rellena(g, pa, b, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (Focused)   // aro exterior: se ve cual esta enfocado al moverse con el teclado
                    using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(130, ac.R, ac.G, ac.B), 2f))   // EN LINUX: Pen -> SKPaint de trazo (Nativo/PinturaXp.cs)
                        Pixel.TrazaOvalo(g, new RectangleF(cx - Radio - 2, cy - Radio - 2, (Radio + 2) * 2, (Radio + 2) * 2), pn, suave);   // EN LINUX: DrawEllipse (Nativo/Pixel.cs)
                using (SKPaint b = PinturaXp.Pincel(Enabled ? Color.FromArgb(238, 244, 255) : Color.FromArgb(130, 138, 160)))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.RellenaOvalo(g, new RectangleF(cx - Radio, cy - Radio, Radio * 2, Radio * 2), b, suave);   // EN LINUX: FillEllipse (Nativo/Pixel.cs)
                using (SKPaint pn = PinturaXp.Pluma(ac, 2.2f))   // EN LINUX: Pen -> SKPaint de trazo
                    Pixel.TrazaOvalo(g, new RectangleF(cx - Radio + 1, cy - Radio + 1, Radio * 2 - 2, Radio * 2 - 2), pn, suave);   // EN LINUX: DrawEllipse (Nativo/Pixel.cs)
            }
        }

        // INTERRUPTOR: la casilla de encender/apagar, con forma de pastilla. El texto va a su derecha y pulsar
        // en cualquier parte (pastilla o texto) lo cambia.
        private sealed partial class Interruptor : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public Color Acento = Color.FromArgb(110, 225, 160);
            public event EventHandler CheckedChanged;
            private bool marcado;
            // LO QUE LE FALTA (A1, 13-10-2026). Con el mando en gris porque depende de otro que esta apagado, dice
            // cual: "Necesita: ... (pagina)". Con DosRenglones va debajo del nombre (el mando mide 38 y el nombre
            // queda a la altura de los demas); si no, detras del nombre y en letra chica.
            public string Necesita;
            public bool DosRenglones;
            internal const int AltoDosRenglones = 38;
            internal static readonly Color ColorNecesita = Color.FromArgb(232, 186, 112);
            public void PonNecesita(string que) { if (que != Necesita) { Necesita = que; Invalidate(); } }
            public Interruptor()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(... | ResizeRedraw | Selectable | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent;
                TabStop = true;
                Height = 26;
                caja.Mano = true;   // EN LINUX: Cursor = Cursors.Hand: la mano sobre la pieza (CajaPieza.Mano)
            }
            public bool Checked
            {
                get { return marcado; }
                set { if (marcado != value) { marcado = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
            }
            void IPieza.RatonAbajo(Raton e) { if (Enabled) { Focus(); Checked = !Checked; } }   // EN LINUX: OnMouseDown -> RatonAbajo de la pieza; (XP) base.OnMouseDown(e): el aviso MouseDown, que nadie escucha
            bool IPieza.QuiereTecla(Tecla k) { return (k == Tecla.Space) || false; }   // EN LINUX: Keys -> Tecla, los mismos numeros; IsInputKey -> QuiereTecla, y base.IsInputKey de un control propio da false (Control.cs:6950-6980)
            void IPieza.TeclaAbajo(PulsoTecla e)   // EN LINUX: OnKeyDown -> TeclaAbajo de la pieza con el foco; KeyEventArgs -> PulsoTecla
            {
                if (Enabled && (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter)) { Checked = !Checked; e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                // EN LINUX: (XP) base.OnKeyDown(e); el aviso KeyDown de Control, que nadie escucha
            }
            void IPieza.AlRecibirFoco() { Invalidate(); }   // EN LINUX: OnGotFocus -> AlRecibirFoco; (XP) base.OnGotFocus(e): el aviso GotFocus, que nadie escucha
            void IPieza.AlPerderFoco() { Invalidate(); }   // EN LINUX: OnLostFocus -> AlPerderFoco; (XP) base.OnLostFocus(e): el aviso LostFocus, que nadie escucha
            // EN LINUX: (XP) protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }: la caja ya repinta al cambiar Enabled (CajaPieza.Enabled) y el aviso EnabledChanged no lo escucha nadie
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                AjusteLetra modoLetra = AjusteLetra.ClearTypeAjustada;   // EN LINUX: g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
                int fila = DosRenglones ? 26 : Height;
                int h = 20, w = 40, y = (fila - h) / 2;
                Color ac = !Enabled ? Color.FromArgb(80, 88, 112) : (marcado ? Acento : Color.FromArgb(58, 68, 108));
                using (SKPath pa = ContornoRedondo(new Rectangle(0, y, w, h), h / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(ac))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.Rellena(g, pa, b, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (Focused)
                    using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(150, 190, 210, 255), 1f))   // EN LINUX: new Pen(color): ancho 1 (Nativo/PinturaXp.cs)
                    using (SKPath pa = ContornoRedondo(new Rectangle(0, y, w, h), h / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                        Pixel.Traza(g, pa, pn, suave);   // EN LINUX: DrawPath (Nativo/Pixel.cs) con ese SKPath, directo
                int r = h - 6, kx = marcado ? (w - r - 3) : 3;
                using (SKPaint b = PinturaXp.Pincel(Enabled ? Color.FromArgb(244, 248, 255) : Color.FromArgb(150, 156, 176)))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.RellenaOvalo(g, new RectangleF(kx, y + 3, r, r), b, suave);   // EN LINUX: FillEllipse (Nativo/Pixel.cs)
                if (!string.IsNullOrEmpty(Text))
                    using (SKPaint tb = PinturaXp.Pincel(Enabled ? ForeColor : Color.FromArgb(110, 118, 142)))   // EN LINUX: SolidBrush -> SKPaint
                        TextoGdiPlus.Escribe(g, Text, Font, modoLetra, tb, new RectangleF(w + 10, (fila - Font.AltoEntero) / 2f - 1f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y) con la caja (x, y, 0, 0) y el formato de fabrica (Nativo/TextoGdiPlus.cs); Font.Height -> AltoEntero (el renglon de GDI+ redondeado hacia arriba)
                if (!Enabled && !string.IsNullOrEmpty(Necesita) && Font != null)
                    using (Rocola.Nativo.Letra chica = Rocola.Nativo.Letra.EnPuntos(Font.Familia, 8.5f))   // EN LINUX: new Font(Font.FontFamily, 8.5f) -> la Letra de la misma familia, 8,5 puntos
                    using (SKPaint nb = PinturaXp.Pincel(ColorNecesita))   // EN LINUX: SolidBrush -> SKPaint
                    {
                        if (DosRenglones) TextoGdiPlus.Escribe(g, Necesita, chica, modoLetra, nb, new RectangleF(w + 10, fila - 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString (Nativo/TextoGdiPlus.cs)
                        else
                        {
                            float x = w + 10 + (string.IsNullOrEmpty(Text) ? 0f : TextoGdiPlus.Mide(Text, Font, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato).Width + 4f);   // EN LINUX: MeasureString(s, f): sin caja y con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                            TextoGdiPlus.Escribe(g, Necesita, chica, modoLetra, nb, new RectangleF(x, (Height - chica.AltoEntero) / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString (Nativo/TextoGdiPlus.cs); Font.Height -> AltoEntero
                        }
                    }
            }
        }

        // BOTON plano y redondeado, con su color de relleno. Los de Windows en XP salen grises con degradado.
        private sealed partial class BotonPlano : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public Color Relleno = Color.FromArgb(40, 52, 98);
            public Color Borde = Color.FromArgb(72, 90, 150);
            private bool encima;
            public BotonPlano()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(... | ResizeRedraw | Selectable | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent; TabStop = true; Height = 38; caja.Mano = true;   // EN LINUX: Cursor = Cursors.Hand: la mano sobre la pieza (CajaPieza.Mano)
                ForeColor = Color.White;
            }
            void IPieza.RatonEntra() { encima = true; Invalidate(); }   // EN LINUX: OnMouseEnter -> RatonEntra (la hoja: la pieza de encima cambia); (XP) base.OnMouseEnter(e): el aviso MouseEnter, que nadie escucha
            void IPieza.RatonSale() { encima = false; Invalidate(); }   // EN LINUX: OnMouseLeave -> RatonSale; (XP) base.OnMouseLeave(e): el aviso MouseLeave, que nadie escucha
            void IPieza.RatonAbajo(Raton e) { Focus(); }   // EN LINUX: OnMouseDown -> RatonAbajo; (XP) base.OnMouseDown(e): el aviso MouseDown, que nadie escucha
            bool IPieza.QuiereTecla(Tecla k) { return (k == Tecla.Space) || false; }   // EN LINUX: Keys -> Tecla, los mismos numeros; IsInputKey -> QuiereTecla, y base.IsInputKey de un control propio da false (Control.cs:6950-6980)
            void IPieza.TeclaAbajo(PulsoTecla e)   // EN LINUX: OnKeyDown -> TeclaAbajo de la pieza con el foco; KeyEventArgs -> PulsoTecla
            {
                if (!Enabled) { return; }   // EN LINUX: (XP) base.OnKeyDown(e): el aviso KeyDown de Control, que nadie escucha
                if (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter)   // EN LINUX: Keys -> Tecla, los mismos numeros
                { OnClick(EventArgs.Empty); e.Handled = true; e.SuppressKeyPress = true; }
                // EN LINUX: (XP) base.OnKeyDown(e); el aviso KeyDown de Control, que nadie escucha
            }
            void IPieza.AlRecibirFoco() { Invalidate(); }   // EN LINUX: OnGotFocus -> AlRecibirFoco; (XP) base.OnGotFocus(e): el aviso GotFocus, que nadie escucha
            void IPieza.AlPerderFoco() { Invalidate(); }   // EN LINUX: OnLostFocus -> AlPerderFoco; (XP) base.OnLostFocus(e): el aviso LostFocus, que nadie escucha
            // EN LINUX: (XP) protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }: la caja ya repinta al cambiar Enabled (CajaPieza.Enabled) y el aviso EnabledChanged no lo escucha nadie
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                AjusteLetra modoLetra = AjusteLetra.ClearTypeAjustada;   // EN LINUX: g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                // En gris si no se puede usar (A1: depende de otro ajuste que esta apagado, o no hay tarjeta grafica).
                Color rel = !Enabled ? Color.FromArgb(24, 28, 50) : encima ? Aclara(Relleno, 0.16f) : Relleno;
                Color bor = !Enabled ? Color.FromArgb(52, 60, 96) : Focused ? Aclara(Borde, 0.35f) : Borde;
                using (SKPath pa = ContornoRedondo(r, 9))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(rel))   // EN LINUX: SolidBrush -> SKPaint
                using (SKPaint pn = PinturaXp.Pluma(bor, Focused && Enabled ? 2f : 1f))   // EN LINUX: Pen -> SKPaint de trazo (Nativo/PinturaXp.cs)
                { Pixel.Rellena(g, pa, b, suave); Pixel.Traza(g, pa, pn, suave); }   // EN LINUX: FillPath y DrawPath (Nativo/Pixel.cs) con ese SKPath, directo
                SizeF sz = TextoGdiPlus.Mide(Text, Font, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f): sin caja y con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                using (SKPaint tb = PinturaXp.Pincel(Enabled ? ForeColor : Color.FromArgb(96, 104, 128)))   // EN LINUX: SolidBrush -> SKPaint
                    TextoGdiPlus.Escribe(g, Text, Font, modoLetra, tb, new RectangleF((Width - sz.Width) / 2f, (Height - sz.Height) / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y) con la caja (x, y, 0, 0) y el formato de fabrica (Nativo/TextoGdiPlus.cs)
            }
            private static Color Aclara(Color c, float t)
            { return Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * t), (int)(c.G + (255 - c.G) * t), (int)(c.B + (255 - c.B) * t)); }
        }

        // La ventana de ajustes SE REABRE SOLA una vez: al pulsar "Medir este equipo" hay que cerrarla -medir
        // necesita la pantalla libre y la rocola quieta, y con la ventana encima ni se veria ni se mediria lo
        // mismo-, y en cuanto acaba vuelve con los numeros puestos, ya en la pestana de Imagen. Por eso el
        // cuerpo de siempre esta en VentanaAjustes y aqui solo hay la vuelta de mas.
        private bool ajustesAbiertos;
        private void ShowVolumeManager()
        {
            // Los atajos reenviados al propietario no deben anidar otro ShowDialog:
            // dos copias aplicaban/restauraban preferencias y foco en distinto orden.
            if (ajustesAbiertos || IsDisposed || Disposing) return;
            ajustesAbiertos = true;
            try
            {
                while (true)
                {
                    VentanaAjustes();
                    if (f3Diagnostico)
                    {   // Diagnostico completo (DiagnosticoCompleto.cs): igual que medir, la ventana vuelve sola en Imagen
                        f3Diagnostico = false; f3Medir = false;
                        diagCancelado = false;
                        DiagnosticoCompletoF3();
                        f3Pagina = 1;
                        // Si alguien toco la rocola (un cliente, una moneda) o se esta cerrando, la ventana NO vuelve: la rocola queda en servicio.
                        if (diagCancelado || IsDisposed || Disposing || startupClosing) break;
                        continue;
                    }
                    if (!f3Medir) break;
                    f3Medir = false;
                    MideRendimiento();
                    f3Pagina = 1;
                    if (IsDisposed || Disposing || startupClosing) break;
                }
            }
            finally { ajustesAbiertos = false; f3Pagina = 0; }
        }

        private void VentanaAjustes()
        {
            if (searchOpen) CloseSearch();
            bool wasMaint = maintMode;
            maintMode = true;   // el dialogo modal necesita quedarse al frente; se devuelve en el finally
            bool changed = false;
            bool bkSil = saltaSilencios, bkLoA = localAuto; int bkDsk = perfilDisco; bool bkNoche = nocheOn; int bkNocheG = nocheGraves; int bkNocheP = nochePct; int bkNocheC = nocheCorte; bool bkNocheM = nocheMadrugada; int bkNocheMD = nocheMadDesde, bkNocheMP = nocheMadPct; int[] bkEqN = (int[])eqDuenoNormal.Clone(), bkEqB = (int[])eqDuenoBillar.Clone();   // ROCOLA OS g563: (XP) float bkTarget = normTarget, bkStrength = normStrength, bkExc = excAmount, bkEq = eqAmount, bkBass = bassAmount; int bkVid = videoVol, bkDsk = perfilDisco; bool bkOn = normalizeOn, bkSbr = sbrOn, bkEqA = eqAuto, bkBassA = bassAuto, bkVidA = videoAuto, bkIaDat = iaHarvestOn, bkSil = saltaSilencios, bkEst = estereoEstrecho, bkSub = cortaSubgrave, bkCla = claridadLocal, bkSua = partesSuaves; int bkBal = balanceDb, bkFrec = frecuenciaSalida, bkGra = gravesLocalDb, bkAgu = agudosLocalDb; bool bkPre = presenciaSala, bkLoA = localAuto; bool bkMed = aLaMedida, bkSis = quitaSiseo, bkGen = dseePorGenero, bkMudo = canalMudo, bkDc = quitaContinua, bkZum = quitaZumbido, bkEses = suavizaEses, bkAuto = estereoAuto; bool bkPreEco = quitaPreEco; bool bkBom = bomboSinHundir, bkRet = retumbeDinamico, bkAta = ataqueClaro, bkAsp = asperezaDinamica; float[] bkAfiDb = (float[])afinadoDb.Clone(); int bkAfiP = afinadoPonderacion; bool bkAfiU = afinadoUsar; bool bkNoche = nocheOn; int bkNocheG = nocheGraves; int bkNocheP = nochePct; int bkNocheC = nocheCorte; bool bkNocheM = nocheMadrugada; int bkNocheMD = nocheMadDesde, bkNocheMP = nocheMadPct; int[] bkEqN = (int[])eqDuenoNormal.Clone(), bkEqB = (int[])eqDuenoBillar.Clone();   // por si se Cancela — lo que se devuelve si algo truena: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
            try
            {
                PantallaRocola.EnsenaFlecha();   // EN LINUX: Cursor.Show(): ShowCursor(TRUE), la cuenta de la flecha (Cursor.cs:611-614)
                string ff = FamiliaUi();   // EN LINUX: FontFamily ff = FamiliaUi() -> su nombre (FamiliaUi lo da: Nativo/Letras.cs), que es lo que pide una Letra
                using (Rocola.Nativo.Letra fTit = Rocola.Nativo.Letra.EnPuntos(ff, 15f, true))   // EN LINUX: new Font(ff, 15f, FontStyle.Bold) -> la Letra de esa familia (Nativo/Letras.cs)
                using (Rocola.Nativo.Letra fSub = Rocola.Nativo.Letra.EnPuntos(ff, 9.5f))   // EN LINUX: new Font(ff, 9.5f) -> Letra
                using (Rocola.Nativo.Letra fNom = Rocola.Nativo.Letra.EnPuntos(ff, 10f, true))   // EN LINUX: new Font(ff, 10f, FontStyle.Bold) -> Letra
                using (Rocola.Nativo.Letra fVal = Rocola.Nativo.Letra.EnPuntos(ff, 11f, true))   // EN LINUX: new Font(ff, 11f, FontStyle.Bold) -> Letra
                using (Rocola.Nativo.Letra fDes = Rocola.Nativo.Letra.EnPuntos(ff, 8.5f))   // EN LINUX: new Font(ff, 8.5f) -> Letra
                using (Rocola.Nativo.Letra fBot = Rocola.Nativo.Letra.EnPuntos(ff, 10f, true))   // EN LINUX: new Font(ff, 10f, FontStyle.Bold) -> Letra
                using (Rocola.Nativo.Letra fInt = Rocola.Nativo.Letra.EnPuntos(ff, 9.5f, true))   // EN LINUX: new Font(ff, 9.5f, FontStyle.Bold) -> Letra
                using (Hoja dlg = new Hoja(MarcoXp.Dialogo))   // EN LINUX: new Form(): una hoja de la pantalla de la rocola (Nativo/Hoja.cs); MarcoXp.Dialogo es el FixedDialog y el CenterParent de abajo
                {
                    OlvidaRequisitos();   // la ventana se arma de nuevo: lo apuntado de la vez anterior ya no vale (A1)
                    dlg.Text = "Rocola - Sonido";
                    // EN LINUX: (XP) dlg.FormBorderStyle = FormBorderStyle.FixedDialog; el marco de dialogo de XP (barra de 26 y borde de 3: 966x764) lo da MarcoXp.Dialogo
                    // EN LINUX: (XP) dlg.MaximizeBox = false; dlg.MinimizeBox = false; dlg.ShowInTaskbar = false; dlg.ShowIcon = false; MarcoXp.Dialogo es asi (y en Rocola OS no hay barra de tareas)
                    // EN LINUX: (XP) dlg.StartPosition = FormStartPosition.CenterParent; una hoja con MarcoXp.Dialogo se centra en su duena al ensenarse modal (CenterToParent)
                    dlg.ClientSize = new Size(960, 732);   // con su barra de titulo cabe en 1024x768
                    dlg.BackColor = Color.FromArgb(11, 14, 32);
                    dlg.Font = fSub;

                    Color cVol = Color.FromArgb(120, 230, 165);      // un color de acento por bloque
                    Color cFue = Color.FromArgb(140, 205, 255);
                    Color cSub = Color.FromArgb(255, 160, 140);
                    Color cVid = Color.FromArgb(140, 220, 232);
                    Color cCal = Color.FromArgb(178, 152, 255);
                    Color cGra = Color.FromArgb(255, 176, 122);
                    Color cBri = Color.FromArgb(255, 214, 140);
                    Color cBib = Color.FromArgb(255, 176, 102);
                    Color cTexto = Color.FromArgb(222, 230, 250);
                    Color cTenue = Color.FromArgb(138, 149, 182);    // texto de las explicaciones
                    Color cApagado = Color.FromArgb(96, 104, 128);

                    // El titulo encoge de 600 a 298 para dejarle sitio a las CUATRO pestañas. No mueve nada:
                    // los cuatro titulos miden 76, 217, 214 y 179 px, medidos con su letra, asi que el mas
                    // largo se queda a 81 px de tocar la primera pestaña (que empieza en 328).
                    Rotulo lTit = new Rotulo(); lTit.SetBounds(22, 10, 284, 28);   // hasta el 306: la primera pestaña empieza en 312 lTit.BackColor = Color.Transparent;; EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lTit.ForeColor = Color.FromArgb(232, 238, 255); lTit.Font = fTit; lTit.Text = "Sonido";
                    // LAS DOS PESTANAS VAN AQUI, EN EL RENGLON DEL TITULO, y no en una fila propia: esta ventana
                    // mide 960x732 a proposito -con su barra de titulo cabe justo en una pantalla de 1024x768- y
                    // esta ocupada del primer pixel al ultimo. Una fila de pestanas de 34 px de alto habria
                    // obligado a encoger algo de lo que ya funciona. Aqui no cuestan NADA de alto y la pagina de
                    // Sonido se queda exactamente donde estaba.
                    //
                    // Y AHORA SON CINCO, DE 120 Y NO DE 148. Con cuatro de 148 la tira iba de 328 a 944; una
                    // quinta habria empezado en 172 y se habria comido el titulo. A 120 las cinco van de 312
                    // a 944 -acaban en el mismo sitio- y al titulo le quedan 284 px para los 247 que gasta el
                    // mas largo. La ventana no crece: sigue cabiendo en la pantalla del bar. Lo comprueba la
                    // bateria 'ventana', que las mide de verdad.
                    //
                    // SEIS, DE 100. La sexta es la de la pantalla (PantallaVivaGpu.cs). A 100 px y 6 de aire van de 312
                    // a 942: no pisan el titulo (acaba en 306) ni se salen de los 960, y la palabra mas larga
                    // ("Detalles", "Pantalla") mide unos 62 px con su letra. Lo vuelve a medir la bateria 'pestanas'.
                    BotonPlano bPagS = new BotonPlano(); bPagS.SetBounds(524, 8, 100, 30); bPagS.Font = fBot; bPagS.Text = "Sonido";
                    BotonPlano bPagI = new BotonPlano(); bPagI.SetBounds(630, 8, 100, 30); bPagI.Font = fBot; bPagI.Text = "Imagen";
                    // LA QUINTA: el fondo y sus adornos. Once interruptores que estaban en Imagen y no eran
                    // de ahi: ninguno le quita trabajo a la rocola, son de gusto. Y no cabian: con los
                    // dieciseis, la tarjeta de Imagen media 1026 px en una pagina de 636 y hubo que ponerle
                    // barra de desplazamiento.
                    BotonPlano bPagF = new BotonPlano(); bPagF.SetBounds(736, 8, 100, 30); bPagF.Font = fBot; bPagF.Text = "Fondo";
                    // Y LA SEXTA: las ideas de la pantalla que se eligieron del lienzo de bocetos (portada enfocada,
                    // ficha rapida, pasar de pagina deslizando, lupa de letras...). Son de la tarjeta grafica y de
                    // gusto; no caben en ninguna de las otras, que ya estan llenas.
                    BotonPlano bPagP = new BotonPlano(); bPagP.SetBounds(842, 8, 100, 30); bPagP.Font = fBot; bPagP.Text = "Pantalla";
                    // Y LA TERCERA: los detalles que dan vida. No caben en Imagen -la tarjeta EFECTOS mide
                    // 568 px y su contenido llega al 562, medido- y ademas no son lo mismo: las de alli se
                    // bajan para ganar rendimiento a cambio de que se vea menos bonito, y el medidor las
                    // puede proponer. Estas no cuestan nada que se note: se encienden y se dejan.
                    BotonPlano bPagD = new BotonPlano(); bPagD.SetBounds(418, 8, 100, 30); bPagD.Font = fBot; bPagD.Text = "Detalles";
                    // Y LA CUARTA: los colores del fondo. Tampoco caben en Detalles -sus dos tarjetas ocupan
                    // de y=4 a y=428 de 636 y debajo ya estan el pie y el boton de fabrica-, y ademas no son
                    // lo mismo: las de alli son adornos que se encienden y se dejan; estas cambian de que
                    // color es la rocola entera.
                    BotonPlano bPagC = new BotonPlano(); bPagC.SetBounds(312, 8, 100, 30); bPagC.Font = fBot; bPagC.Text = "Colores";
                    // El subtitulo ya no ocupa el renglon entero: se queda con su mitad izquierda (su texto
                    // gasta 545 px medidos) y la derecha es del interruptor de aqui abajo. Antes reclamaba los
                    // 916 aunque no los usara, y asi los dos decian ser dueños del mismo sitio.
                    // El subtitulo ya no ocupa el renglon entero: se queda con su mitad izquierda (su texto
                    // gasta 545 px medidos) y la derecha es del interruptor de aqui abajo. Antes reclamaba los
                    // 916 aunque no los usara, y asi los dos decian ser dueños del mismo sitio.
                    // Y desde el 13-10-2026 comparte su mitad con el boton de «Lo que suena ahora...» (S4 y S5).
                    Rotulo lSub = new Rotulo(); lSub.SetBounds(24, 42, 380, 18); lSub.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lSub.ForeColor = cTenue; lSub.Font = fSub;
                    lSub.Text = "Todo se oye al instante en la cancion que suena.";
                    // Y DE CUANDO ES ESTA ROCOLA. Es lo primero que hay que mirar cuando algo "no funciona": si la
                    // fecha no es la del arreglo, no hay nada roto, es que no se copio. VA EN LA BARRA DE TITULO
                    // (barrido del 12-10-2026): abajo, en la y 734, quedaba FUERA de la ventana desde que esta mide
                    // 732 de alto, y no se veia nunca. En el titulo se ve en todas las paginas y no le quita sitio
                    // a nada.
                    string cuando = DeCuandoEs();
                    string sello = (cuando.Length > 0) ? ("   \u00b7   Esta rocola es del " + cuando) : "";

                    Tarjeta tVol = new Tarjeta(); tVol.SetBounds(16, 100, 456, 398); tVol.Titulo = "EL MODO NOCHE"; tVol.Acento = cVol;   // ROCOLA OS g564: (XP) Tarjeta tVol = new Tarjeta(); tVol.SetBounds(16, 100, 456, 398); tVol.Titulo = "VOLUMEN AL LIMITE"; tVol.Acento = cVol; — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    Tarjeta tBil = new Tarjeta(); tBil.SetBounds(488, 100, 456, 398); tBil.Titulo = "EL BILLAR"; tBil.Acento = cBri; tBil.Name = "SonidoBillar";
                    Tarjeta tBib = new Tarjeta(); tBib.SetBounds(16, 508, 928, 160); tBib.Titulo = "TU BIBLIOTECA"; tBib.Acento = cBib;

                    const int anchoFila = 424;
                    // ---------------- EL MODO NOCHE (volvio el 7-11-2026; Form1.Sonido.cs) ----------------
                    // Debajo de los videos, en el hueco que quedaba en la tarjeta: interruptor, cuanto se oye de noche (50 a 90 %; antes 70 a 90) y
                    // «Probar», que lo pone 15 s al momento para oir como quedaria y vuelve solo.
                    Interruptor swNoche = new Interruptor();
                    swNoche.SetBounds(16, 40, 300, 26); swNoche.ForeColor = cTexto; swNoche.Font = fNom;   // ROCOLA OS g565: (XP) swNoche.SetBounds(16, 310, 300, 26); swNoche.ForeColor = cTexto; swNoche.Font = fNom; — el modo noche arriba de su tarjeta: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    swNoche.Text = "Modo noche (de " + nocheDesde + " a " + nocheHasta + " h)"; swNoche.Acento = cVol; swNoche.Checked = nocheOn;
                    Rotulo vNoche = new Rotulo(); vNoche.SetBounds(16 + anchoFila - 94, 40, 94, 20); vNoche.BackColor = Color.Transparent;   // ROCOLA OS g566: (XP) Rotulo vNoche = new Rotulo(); vNoche.SetBounds(16 + anchoFila - 94, 310, 94, 20); vNoche.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs) — el modo noche arriba de su tarjeta: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    vNoche.ForeColor = cVol; vNoche.Font = fVal; vNoche.TextAlign = AlineaTexto.TopRight;   // EN LINUX: ContentAlignment -> AlineaTexto, los mismos numeros
                    Deslizador barNoche = new Deslizador(); barNoche.SetBounds(16, 70, 300, 22);   // ROCOLA OS g567: (XP) Deslizador barNoche = new Deslizador(); barNoche.SetBounds(16, 340, 300, 22); — el modo noche arriba de su tarjeta: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    barNoche.Minimum = NochePctMin; barNoche.Maximum = NochePctMax; barNoche.Acento = cVol; barNoche.Value = nochePct;
                    BotonPlano bNoche = new BotonPlano(); bNoche.SetBounds(330, 66, 110, 30); bNoche.Font = fBot; bNoche.Text = "Probar";   // ROCOLA OS g568: (XP) BotonPlano bNoche = new BotonPlano(); bNoche.SetBounds(330, 336, 110, 30); bNoche.Font = fBot; bNoche.Text = "Probar"; — el modo noche arriba de su tarjeta: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    bNoche.Name = "SonidoNocheProbar";   // EN LINUX: (XP) bNoche.AccessibleName = "Probar el modo noche"; bNoche.AccessibleRole = AccessibleRole.PushButton; -- el nombre, el papel o la descripcion para los lectores de pantalla de Windows (MSAA): en Rocola OS no hay, y nada de XP los lee
                    // Lo que se quita de grave de noche y la madrugada (20-11-2026, NV1, NV2 y NV4): su propia hoja (abajo, pNoche), con su boton
                    // aqui, en el sitio donde estaba «Graves de noche» (17-11-2026), que paso a esa hoja.
                    BotonPlano bNocheMas = new BotonPlano(); bNocheMas.SetBounds(16, 104, 424, 30); bNocheMas.Font = fBot;   // ROCOLA OS g569: (XP) BotonPlano bNocheMas = new BotonPlano(); bNocheMas.SetBounds(16, 368, 424, 24); bNocheMas.Font = fBot; — el modo noche arriba de su tarjeta: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    bNocheMas.Text = "Graves, corte y madrugada..."; bNocheMas.Name = "SonidoNocheAbrir";
                    // EN LINUX: (XP) bNocheMas.AccessibleName = "Graves, corte y madrugada del modo noche"; bNocheMas.AccessibleRole = AccessibleRole.PushButton; -- el nombre, el papel o la descripcion para los lectores de pantalla de Windows (MSAA): en Rocola OS no hay, y nada de XP los lee
                    tVol.Controls.Add(swNoche); tVol.Controls.Add(vNoche); tVol.Controls.Add(barNoche); tVol.Controls.Add(bNoche);
                    tVol.Controls.Add(bNocheMas);

                    Interruptor swSil = new Interruptor();
                    swSil.SetBounds(16, 160, 424, 26); swSil.ForeColor = cTexto; swSil.Font = fNom;   // ROCOLA OS g570: (XP) swSil.SetBounds(176, 292, 264, 26); swSil.ForeColor = cTexto; swSil.Font = fNom; — saltar los silencios largos, debajo del modo noche: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    swSil.Text = "Saltar silencios largos"; swSil.Acento = cCal; swSil.Checked = saltaSilencios;
                    tVol.Controls.Add(swSil);   // ROCOLA OS g571: (XP) tCal.Controls.Add(swSil); — saltar los silencios largos, debajo del modo noche: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    Func<Tarjeta, int, int, string, Rotulo> notaLocal = delegate (Tarjeta card, int y, int alto, string texto)   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    {
                        Rotulo l = new Rotulo(); l.SetBounds(16, y, 424, alto); l.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                        l.ForeColor = cTenue; l.Font = fDes; l.Text = texto; card.Controls.Add(l); return l;
                    };
                    // EL MODO BILLAR (23-10-2026, LocalAuto.cs; desde el 27-10-2026 lleva la cadena entera, CadenaBillar.cs): ajusta por ti el
                    // sonido de cada cancion para las bocinas del billar. Va en la pagina de Sonido, con el boton de los ajustes al lado; con el
                    // encendido, lo que decide queda en gris en las hojas de los ajustes.
                    Interruptor swAutoL = new Interruptor(); swAutoL.SetBounds(16, 40, 236, 26); swAutoL.ForeColor = cTexto; swAutoL.Font = fNom;
                    swAutoL.Text = "Modo billar"; swAutoL.Acento = cBri; swAutoL.Checked = localAuto; swAutoL.Name = "SonidoLocalAuto";
                    tBil.Controls.Add(swAutoL);
                    BotonPlano bAju = new BotonPlano(); bAju.SetBounds(256, 38, 184, 30); bAju.Font = fBot;
                    bAju.Text = "Ecualizador..."; bAju.Name = "SonidoAjustesAbrir";   // ROCOLA OS g572: (XP) bAju.Text = "Ajustes del sonido..."; bAju.Name = "SonidoAjustesAbrir"; — el boton de al lado del modo billar abre el ecualizador del dueno (la hoja de los ajustes del sonido de XP se borro): la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    tBil.Controls.Add(bAju);
                    Rotulo lBil = notaLocal(tBil, 72, 80, "");   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lBil.Name = "SonidoBillarTexto";
                    // LA PRUEBA DE BOCINAS, en la pagina de Sonido debajo del modo billar (27-10-2026).
                    Rotulo lPruT = new Rotulo(); lPruT.SetBounds(16, 158, 424, 18); lPruT.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lPruT.ForeColor = cTexto; lPruT.Font = fNom; lPruT.Text = "Prueba de bocinas"; tBil.Controls.Add(lPruT);
                    notaLocal(tBil, 178, 32, "Un ruido suave por donde elijas: para igualar IN A e IN B del\namplificador y revisar cada bocina. Con la rocola callada.");
                    BotonPlano bPruI = new BotonPlano(); bPruI.SetBounds(16, 214, 204, 32); bPruI.Font = fBot; bPruI.Text = "Solo izquierda";
                    BotonPlano bPruD = new BotonPlano(); bPruD.SetBounds(236, 214, 204, 32); bPruD.Font = fBot; bPruD.Text = "Solo derecha";
                    BotonPlano bPruA = new BotonPlano(); bPruA.SetBounds(16, 252, 204, 32); bPruA.Font = fBot; bPruA.Text = "Las dos";
                    BotonPlano bPruP = new BotonPlano(); bPruP.SetBounds(236, 252, 204, 32); bPruP.Font = fBot; bPruP.Text = "Polaridad";
                    tBil.Controls.Add(bPruI); tBil.Controls.Add(bPruD); tBil.Controls.Add(bPruA); tBil.Controls.Add(bPruP);
                    Rotulo lPru = new Rotulo(); lPru.SetBounds(16, 290, 424, 40); lPru.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lPru.ForeColor = Color.FromArgb(255, 214, 120); lPru.Font = fNom; tBil.Controls.Add(lPru);
                    notaLocal(tBil, 332, 48, "Polaridad: el grave suena igual por las dos y luego con una al\nreves, dos veces. Si AL REVES se oye con MAS grave, una\nbocina esta conectada al reves (rojo con negro).");
                    string pruAviso = "";
                    // ---------------- EL ECUALIZADOR DEL DUENO (17-11-2026; EcualizadorDueno.cs, Form1.EcualizadorDueno.cs) ----------------
                    // Su propia hoja, como la de voz y golpe. Diez deslizadores (31 Hz a 16 kHz, de -12 a +12 dB a pasos de medio dB; el valor del
                    // deslizador es el medio dB mas 24) que cambian la curva de la memoria EN USO (la del billar si el modo billar guardado esta
                    // encendido, si no la normal) y se oyen al momento. A la derecha, lo que se esta usando y un dibujo de la curva.
                    Grupo pEq = new Grupo(); pEq.SetBounds(16, 100, 928, 398); pEq.BackColor = dlg.BackColor;   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs)
                    pEq.Name = "SonidoEq"; pEq.Visible = false;
                    Tarjeta tEq = new Tarjeta(); tEq.SetBounds(0, 0, 456, 398); tEq.Titulo = "ECUALIZADOR"; tEq.Acento = cBri;
                    Tarjeta tEqC = new Tarjeta(); tEqC.SetBounds(472, 0, 456, 398); tEqC.Titulo = "LA CURVA"; tEqC.Acento = cCal;
                    pEq.Controls.Add(tEq); pEq.Controls.Add(tEqC);
                    string[] eqNom = { "31 Hz", "63 Hz", "125 Hz", "250 Hz", "500 Hz", "1 kHz", "2 kHz", "4 kHz", "8 kHz", "16 kHz" };
                    Deslizador[] eqBar = new Deslizador[EcualizadorDueno.Bandas];
                    Rotulo[] eqVal = new Rotulo[EcualizadorDueno.Bandas];   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    Func<double, string> eqTxt = delegate (double d)
                    {
                        string t = d == 0.0 ? "0" : d.ToString("+0.0;-0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
                        if (t.EndsWith(",0")) t = t.Substring(0, t.Length - 2);
                        return t + " dB";
                    };
                    Rotulo lEqUsa = new Rotulo(); lEqUsa.SetBounds(16, 40, 424, 20); lEqUsa.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lEqUsa.ForeColor = cTexto; lEqUsa.Font = fNom; lEqUsa.Name = "SonidoEqUsando"; tEqC.Controls.Add(lEqUsa);
                    notaLocal(tEqC, 62, 32, "Cada una se guarda aparte y cambia sola al prender o\napagar el modo billar.");
                    CurvaEqView eqCurva = new CurvaEqView(); eqCurva.SetBounds(16, 98, 424, 168); eqCurva.Font = fDes; eqCurva.Acento = cBri;
                    eqCurva.Name = "SonidoEqCurva"; tEqC.Controls.Add(eqCurva);
                    BotonPlano bVolverEq = new BotonPlano(); bVolverEq.SetBounds(16, 346, 424, 34); bVolverEq.Font = fBot;
                    bVolverEq.Text = "Volver al sonido"; bVolverEq.Name = "SonidoEqVolver"; tEqC.Controls.Add(bVolverEq);   // ROCOLA OS g573: (XP) bVolverEq.Text = "Volver a los ajustes del sonido"; bVolverEq.Name = "SonidoEqVolver"; tEqC.Controls.Add(bVolverEq); — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    bool eqModoVisto = false;
                    BotonPlano bEqSin = new BotonPlano();   // «Escuchar sin el ecualizador» (E1); se coloca junto a «Todo en 0»
                    // Lee la memoria en uso y lo pone todo como esta: deslizadores, valores, el letrero, el margen y el dibujo.
                    Action refrescaEq = delegate
                    {
                        bool bil = EqDuenoModoBillar; eqModoVisto = bil;   // ROCOLA OS g574: (XP) bool bil = EqDuenoModoBillar; eqModoVisto = bil; eqCadenaVista = cadenaSonando; — el ecualizador del dueno ya no tiene margen por cancion (la cadena nueva no le pone preganancia): la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                        for (int i = 0; i < EcualizadorDueno.Bandas; i++)
                        {
                            double d = EqDuenoDb(bil, i);
                            eqBar[i].Value = (int)Math.Round(d * 2.0) + 24;
                            eqVal[i].Text = eqTxt(d);
                        }
                        string usa = bil ? "Usando: la del modo billar" : "Usando: la normal (modo billar apagado)";
                        if (EqDuenoSinPuesto && TextoGdi.Mide(usa + " - quitado para comparar", lEqUsa.Font).Width <= 416) usa += " - quitado para comparar";   // EN LINUX: TextRenderer.MeasureText(texto, letra): la medida de GDI (Nativo/TextoGdi.cs; sin caja ni banderas, Bottom, como WinForms)
                        lEqUsa.Text = usa;
                        bEqSin.Text = EqDuenoSinPuesto ? "Ponerlo (" + EqDuenoSinSegundos + " s)" : "Sin ecualizador";
                        double[] fj = EqDuenoFijoRespuesta(EqCurvaHz), du = EqDuenoRespuesta(bil, EqCurvaHz), su = new double[EqCurvaHz.Length];
                        for (int i = 0; i < du.Length; i++) { su[i] = fj[i] + du[i]; }   // ROCOLA OS g575: (XP) for (int i = 0; i < du.Length; i++) { du[i] += pg; su[i] = fj[i] + du[i]; } — el ecualizador del dueno ya no tiene margen por cancion (la cadena nueva no le pone preganancia): la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                        eqCurva.Pon(fj, du, su);
                    };
                    for (int i = 0; i < EcualizadorDueno.Bandas; i++)
                    {
                        int banda = i, y = 40 + i * 30;
                        Rotulo n = new Rotulo(); n.SetBounds(16, y + 2, 64, 20); n.BackColor = Color.Transparent; n.ForeColor = cTexto; n.Font = fNom; n.Text = eqNom[i];   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                        Deslizador s = new Deslizador(); s.SetBounds(84, y, 270, 22); s.Minimum = 0; s.Maximum = 48; s.Acento = cBri;
                        s.Name = "SonidoEqBanda" + i;   // EN LINUX: (XP) s.AccessibleName = "Banda " + eqNom[i]; s.AccessibleRole = AccessibleRole.Slider; -- el nombre, el papel o la descripcion para los lectores de pantalla de Windows (MSAA): en Rocola OS no hay, y nada de XP los lee
                        Rotulo v = new Rotulo(); v.SetBounds(362, y + 2, 78, 20); v.BackColor = Color.Transparent; v.ForeColor = cBri; v.Font = fVal;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                        v.TextAlign = AlineaTexto.TopRight;   // EN LINUX: ContentAlignment -> AlineaTexto, los mismos numeros
                        eqBar[i] = s; eqVal[i] = v;
                        s.Scroll += delegate
                        {
                            EqDuenoCambiaBanda(banda, (eqBar[banda].Value - 24) * 0.5);   // se oye al momento; no guarda (se guarda al soltar, como lo demas)
                            changed = true;
                            refrescaEq();
                        };
                        tEq.Controls.Add(n); tEq.Controls.Add(s); tEq.Controls.Add(v);
                    }
                    BotonPlano bEqCero = new BotonPlano(); bEqCero.SetBounds(16, 346, 204, 34); bEqCero.Font = fBot;
                    bEqCero.Text = "Todo en 0"; bEqCero.Name = "SonidoEqCero"; tEq.Controls.Add(bEqCero);
                    bEqCero.Click += delegate { EqDuenoCero(EqDuenoModoBillar); changed = true; refrescaEq(); };
                    // E1: quita el ecualizador 15 s para oir la diferencia (no toca las memorias ni se guarda); otro toque, o mover algo, lo vuelve a poner.
                    bEqSin.SetBounds(236, 346, 204, 34); bEqSin.Font = fBot; bEqSin.Text = "Sin ecualizador";
                    bEqSin.Name = "SonidoEqSin"; tEq.Controls.Add(bEqSin);   // EN LINUX: (XP) bEqSin.AccessibleName = "Escuchar sin el ecualizador"; -- el nombre, el papel o la descripcion para los lectores de pantalla de Windows (MSAA): en Rocola OS no hay, y nada de XP los lee
                    bEqSin.Click += delegate { EqDuenoSinCambia(); refrescaEq(); };
                    bool verEq = false;
                    // ---------------- EL MODO NOCHE PARA LOS VECINOS (20-11-2026; Form1.Sonido.cs, AUDIO_NOCHE_VECINOS_MODEST_2026-11-20.md) ----------------
                    // Su propia hoja, como la de voz y golpe, con el boton «Graves, corte y madrugada...» de la tarjeta del volumen: a la izquierda lo
                    // que se quita de grave de noche (NV1: los graves de noche de 0 a 12 dB; NV2: el corte del grave), a la derecha la madrugada (NV4).
                    Grupo pNoche = new Grupo(); pNoche.SetBounds(16, 100, 928, 398); pNoche.BackColor = dlg.BackColor;   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs)
                    pNoche.Name = "SonidoNoche"; pNoche.Visible = false;
                    Tarjeta tNocG = new Tarjeta(); tNocG.SetBounds(0, 0, 456, 398); tNocG.Titulo = "DE NOCHE, MENOS GRAVE HACIA AFUERA"; tNocG.Acento = cVol;
                    Tarjeta tNocM = new Tarjeta(); tNocM.SetBounds(472, 0, 456, 398); tNocM.Titulo = "DE MADRUGADA"; tNocM.Acento = cFue;
                    pNoche.Controls.Add(tNocG); pNoche.Controls.Add(tNocM);
                    // N1/NV1 «Graves de noche»: cuantos dB de grave se quitan de noche (de 0 a 12 desde el 20-11-2026, 8 de fabrica; 0 = apagado).
                    Rotulo nGraN = new Rotulo(); nGraN.SetBounds(16, 40, 300, 18); nGraN.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    nGraN.ForeColor = cTexto; nGraN.Font = fNom; nGraN.Text = "Graves de noche";
                    Rotulo vGraN = new Rotulo(); vGraN.SetBounds(16 + anchoFila - 94, 38, 94, 20); vGraN.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    vGraN.ForeColor = cVol; vGraN.Font = fVal; vGraN.TextAlign = AlineaTexto.TopRight;   // EN LINUX: ContentAlignment -> AlineaTexto, los mismos numeros
                    notaLocal(tNocG, 61, 32, "Lo de 120 Hz para abajo baja estos dB, con la misma bajada de\nuna hora: es lo que mas atraviesa el muro. 8 de fabrica.");
                    Deslizador barGraN = new Deslizador(); barGraN.SetBounds(16, 95, anchoFila, 22);
                    barGraN.Minimum = 0; barGraN.Maximum = NocheGravesMax; barGraN.Acento = cVol; barGraN.Value = Math.Max(0, Math.Min(NocheGravesMax, nocheGraves));
                    // NV2 «Cortar el grave mas hondo»: 0 = apagado; k = 1..9 son 40..120 Hz (30 + 10 k).
                    Rotulo nCorN = new Rotulo(); nCorN.SetBounds(16, 130, 300, 18); nCorN.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    nCorN.ForeColor = cTexto; nCorN.Font = fNom; nCorN.Text = "Cortar el grave mas hondo";
                    Rotulo vCorN = new Rotulo(); vCorN.SetBounds(16 + anchoFila - 94, 128, 94, 20); vCorN.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    vCorN.ForeColor = cVol; vCorN.Font = fVal; vCorN.TextAlign = AlineaTexto.TopRight;   // EN LINUX: ContentAlignment -> AlineaTexto, los mismos numeros
                    notaLocal(tNocG, 151, 32, "De noche quita lo de debajo, sin mover los picos (el bombo\ny el 808 mas secos). 80 Hz de fabrica; a la izquierda, nada.");
                    Deslizador barCorN = new Deslizador(); barCorN.SetBounds(16, 185, anchoFila, 22);
                    barCorN.Minimum = 0; barCorN.Maximum = (NocheCorteMax - 30) / 10; barCorN.Acento = cVol;
                    barCorN.Value = nocheCorte <= 0 ? 0 : Math.Max(1, Math.Min(barCorN.Maximum, (nocheCorte - 30 + 5) / 10));
                    notaLocal(tNocG, 222, 64, "Juntos (8 dB y 80 Hz), medido con canciones de prueba: afuera\n3 dB menos de graves y 5,7 menos de golpes que la noche de\nantes; dentro se oye 1,4 dB mas bajito. Nada medido en el\nbar. El corte nuevo vale desde la siguiente cancion.");
                    BotonPlano bNocheP = new BotonPlano(); bNocheP.SetBounds(16, 300, 204, 32); bNocheP.Font = fBot; bNocheP.Text = "Probar la noche";
                    bNocheP.Name = "SonidoNocheProbarHoja";   // EN LINUX: (XP) bNocheP.AccessibleName = "Probar el modo noche"; bNocheP.AccessibleRole = AccessibleRole.PushButton; -- el nombre, el papel o la descripcion para los lectores de pantalla de Windows (MSAA): en Rocola OS no hay, y nada de XP los lee
                    tNocG.Controls.Add(nGraN); tNocG.Controls.Add(vGraN); tNocG.Controls.Add(barGraN);
                    tNocG.Controls.Add(nCorN); tNocG.Controls.Add(vCorN); tNocG.Controls.Add(barCorN); tNocG.Controls.Add(bNocheP);
                    // NV4 «Mas bajo de madrugada»: interruptor, cuanto se oye (de 50 a 90 %) y desde que hora (de las 22 a las 6: el deslizador va de 22
                    // a 30 y la hora es su resto entre 24).
                    Interruptor swMad = new Interruptor(); swMad.SetBounds(16, 40, 300, 26); swMad.ForeColor = cTexto; swMad.Font = fNom;
                    swMad.Text = "Mas bajo de madrugada"; swMad.Acento = cFue; swMad.Checked = nocheMadrugada; swMad.Name = "SonidoNocheMadrugada";
                    Rotulo vMad = new Rotulo(); vMad.SetBounds(16 + anchoFila - 94, 40, 94, 20); vMad.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    vMad.ForeColor = cFue; vMad.Font = fVal; vMad.TextAlign = AlineaTexto.TopRight;   // EN LINUX: ContentAlignment -> AlineaTexto, los mismos numeros
                    Deslizador barMad = new Deslizador(); barMad.SetBounds(16, 70, anchoFila, 22);
                    barMad.Minimum = NochePctMin; barMad.Maximum = NochePctMax; barMad.Acento = cFue; barMad.Value = Math.Max(NochePctMin, Math.Min(NochePctMax, nocheMadPct));
                    Rotulo nMadH = new Rotulo(); nMadH.SetBounds(16, 104, 300, 18); nMadH.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    nMadH.ForeColor = cTexto; nMadH.Font = fNom; nMadH.Text = "Desde las";
                    Rotulo vMadH = new Rotulo(); vMadH.SetBounds(16 + anchoFila - 94, 102, 94, 20); vMadH.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    vMadH.ForeColor = cFue; vMadH.Font = fVal; vMadH.TextAlign = AlineaTexto.TopRight;   // EN LINUX: ContentAlignment -> AlineaTexto, los mismos numeros
                    Deslizador barMadH = new Deslizador(); barMadH.SetBounds(16, 126, anchoFila, 22);
                    barMadH.Minimum = 22; barMadH.Maximum = 30; barMadH.Acento = cFue; barMadH.Value = nocheMadDesde >= 22 ? nocheMadDesde : nocheMadDesde + 24;
                    notaLocal(tNocM, 160, 80, "Desde esa hora, otra bajada de una hora hasta este porcentaje\n(nunca mas alto que el de la noche), con los graves de noche\na 12 dB y el corte del grave. A las 7 todo sube en 20 s, como\nsiempre. Medido al 70 %: afuera 6,5 dB menos de graves y 9,3\nmenos de golpes; dentro se oye 3,8 dB mas bajito.");
                    BotonPlano bMadP = new BotonPlano(); bMadP.SetBounds(16, 250, 204, 32); bMadP.Font = fBot; bMadP.Text = "Probar la madrugada";
                    bMadP.Name = "SonidoMadrugadaProbar";   // EN LINUX: (XP) bMadP.AccessibleName = "Probar la madrugada"; bMadP.AccessibleRole = AccessibleRole.PushButton; -- el nombre, el papel o la descripcion para los lectores de pantalla de Windows (MSAA): en Rocola OS no hay, y nada de XP los lee
                    notaLocal(tNocM, 290, 32, "Lo que mas pesa suele no ser del programa: puertas, ventanas\ny bocinas pegadas al muro del vecino o en una esquina.");
                    BotonPlano bVolverNoche = new BotonPlano(); bVolverNoche.SetBounds(16, 346, 424, 34); bVolverNoche.Font = fBot;
                    bVolverNoche.Text = "Volver al volumen"; bVolverNoche.Name = "SonidoNocheVolver";
                    tNocM.Controls.Add(swMad); tNocM.Controls.Add(vMad); tNocM.Controls.Add(barMad); tNocM.Controls.Add(nMadH); tNocM.Controls.Add(vMadH);
                    tNocM.Controls.Add(barMadH); tNocM.Controls.Add(bMadP); tNocM.Controls.Add(bVolverNoche);
                    bool verNoche = false;

                    // ---------------- TU BIBLIOTECA ----------------
                    Rotulo hint = new Rotulo(); hint.SetBounds(16, 40, 896, 104); hint.BackColor = Color.Transparent;   // ROCOLA OS g576: (XP) Rotulo hint = new Rotulo(); hint.SetBounds(16, 62, 896, 48); hint.BackColor = Color.Transparent;   // TRES renglones; EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs) — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    hint.ForeColor = cTenue; hint.Font = fDes;
                    tBib.Controls.Add(hint);   // ROCOLA OS g577: (XP) tBib.Controls.Add(lCal); tBib.Controls.Add(hint); tBib.Controls.Add(bTrain); — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)

                    // ---------------- TIPO DE DISCO ----------------
                    // La rocola trabaja MUY distinto segun donde este la musica: un disco duro tiene un cabezal
                    // que hay que mover, asi que se le pide de uno en uno y se le deja respirar; un SSD no tiene
                    // nada que mover y rinde mas cuantas mas cosas se le pidan a la vez. Normalmente lo mide
                    // sola al arrancar y acierta. Esto esta aqui por si el operador quiere fijarlo -por ejemplo
                    // con la musica en un disco de red, donde medir no dice gran cosa-.
                    Color cDsk = Color.FromArgb(150, 205, 255);
                    Rotulo lDskT = new Rotulo(); lDskT.SetBounds(252, 678, 150, 18); lDskT.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lDskT.ForeColor = cTexto; lDskT.Font = fNom; lDskT.Text = "Tipo de disco";
                    BotonPlano bDskA = new BotonPlano(); bDskA.SetBounds(408, 676, 122, 34); bDskA.Font = fBot; bDskA.Text = "Automatico";
                    BotonPlano bDskS = new BotonPlano(); bDskS.SetBounds(538, 676, 104, 34); bDskS.Font = fBot; bDskS.Text = "SSD";
                    BotonPlano bDskH = new BotonPlano(); bDskH.SetBounds(650, 676, 142, 34); bDskH.Font = fBot; bDskH.Text = "Disco duro";
                    Rotulo lDskS = new Rotulo(); lDskS.SetBounds(252, 712, 540, 18); lDskS.BackColor = Color.Transparent;   // EN LINUX: Label -> Rotulo (Nativo/Rotulo.cs)
                    lDskS.ForeColor = cTenue; lDskS.Font = fDes;
                    Action pintaDsk = delegate
                    {
                        BotonPlano[] bb = { bDskA, bDskS, bDskH };
                        for (int k = 0; k < 3; k++)
                        {
                            bool act = (perfilDisco == k);
                            bb[k].Relleno = act ? Color.FromArgb(28, 62, 104) : Color.FromArgb(28, 34, 62);
                            bb[k].Borde = act ? cDsk : Color.FromArgb(60, 72, 118);
                            bb[k].ForeColor = act ? Color.FromArgb(226, 240, 255) : cApagado;
                            bb[k].Invalidate();
                        }
                        string med = string.IsNullOrEmpty(perfilTexto) ? "aun sin medir" : perfilTexto;
                        // Con la musica repartida entre varios discos, aqui salen los dos: cada archivo se
                        // trata como merece el suyo, no todos por el mismo rasero.
                        lDskS.Text = (perfilDisco == 0)
                            ? ("Lo mide sola y se adapta a cada unidad.   Medido: " + med)
                            : ("Fijado a mano: " + (perfilDisco == 1 ? "SSD" : "disco duro") + ".   Medido: " + med);
                    };
                    EventHandler ponDsk = delegate (object so, EventArgs ea)
                    {
                        int q = (so == bDskS) ? 1 : (so == bDskH) ? 2 : 0;
                        if (q == perfilDisco) return;
                        perfilDisco = q; AplicaPerfilDisco(); changed = true;
                        lock (discoLock) { discoLento.Clear(); discoMediana.Clear(); }   // el forzado manda sobre lo medido de cada unidad
                        pintaDsk();
                    };
                    bDskA.Click += ponDsk; bDskS.Click += ponDsk; bDskH.Click += ponDsk;
                    pintaDsk();

                    // ---------------- PIE ----------------
                    BotonPlano bReset = new BotonPlano(); bReset.SetBounds(16, 680, 220, 38); bReset.Font = fBot;
                    bReset.Text = "Dejar como de fabrica";
                    BotonPlano bOk = new BotonPlano(); bOk.SetBounds(804, 680, 140, 38); bOk.Font = fBot;
                    bOk.Text = "Listo"; bOk.Relleno = Color.FromArgb(30, 96, 70); bOk.Borde = Color.FromArgb(72, 182, 132);

                    Action updateLabels = delegate
                    {
                        lBil.Text = localAuto ? "Encendido: suena la cadena B, la del billar (mono, el paso alto y\nla curva de tus bocinas). Se ajusta en Ctrl+F4 -> Billar.\nVale desde la siguiente cancion." : "Apagado: suena la cadena A (la normal). Encendido, la B, hecha\npara las bocinas del billar (" + "por zonas y sin subwoofer).\nVale desde la siguiente cancion; se ajusta en Ctrl+F4 -> Billar.";   // ROCOLA OS g578: (XP) lBil.Text = billar — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                        // ---------- BIBLIOTECA ----------
                        hint.Text = "Cada cancion se mide sola de fondo, lo mas rapido que deja la musica: el volumen\nfijo de cada una, su pico real y su ficha de calidad (Ctrl+F4 -> Cadena -> Biblioteca)." + (durScanLeft > 0 ? ("\nDuraciones: faltan " + durScanLeft.ToString("#,0") + ".") : "") + "\nLa cadena de sonido y la salida: Ctrl+F4 -> Sonido y Cadena.";   // ROCOLA OS g579: (XP) hint.Text = (preScanTurbo && tTot > 0) — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                        string pruAhora = EstadoPrueba();
                        lPru.Text = pruAhora.Length > 0 ? pruAhora : pruAviso;
                        // ---------- EL MODO NOCHE ----------
                        int sNoche = SegundosPruebaNoche;
                        vNoche.Text = barNoche.Value + " %";
                        bool probMad = sNoche > 0 && ProbandoMadrugada;
                        bNoche.Text = sNoche > 0 && !probMad ? "Quitar prueba" : "Probar";   // hasta otro toque (o 30 min)
                        bNocheP.Text = sNoche > 0 && !probMad ? "Quitar prueba" : "Probar la noche";
                        bMadP.Text = probMad ? "Quitar prueba" : "Probar la madrugada";
                        // La barra en gris con el modo apagado, salvo para probar (se puede oir antes de encenderlo).
                        vNoche.ForeColor = swNoche.Checked ? cVol : cApagado;
                        vGraN.Text = barGraN.Value == 0 ? "apagado" : ("\u2212" + barGraN.Value + " dB");   // N1: graves de noche
                        bool nocheViva = swNoche.Checked || sNoche > 0;
                        barGraN.Enabled = nocheViva;   // en gris con el modo apagado (se puede ajustar mientras se prueba)
                        vGraN.ForeColor = nocheViva ? cVol : cApagado; nGraN.ForeColor = nocheViva ? cTexto : cApagado;
                        vCorN.Text = barCorN.Value == 0 ? "apagado" : ((30 + 10 * barCorN.Value) + " Hz");   // NV2
                        barCorN.Enabled = nocheViva; vCorN.ForeColor = nocheViva ? cVol : cApagado; nCorN.ForeColor = nocheViva ? cTexto : cApagado;
                        vMad.Text = barMad.Value > barNoche.Value ? barNoche.Value + " % (noche)" : barMad.Value + " %"; vMadH.Text = (barMadH.Value % 24) + " h";   // NV4 (por encima del de la noche suena el de la noche: MadDb)
                        bool madViva = (swNoche.Checked && swMad.Checked) || probMad;
                        barMad.Enabled = madViva; barMadH.Enabled = madViva;
                        vMad.ForeColor = madViva ? cFue : cApagado; vMadH.ForeColor = madViva ? cFue : cApagado; nMadH.ForeColor = madViva ? cTexto : cApagado;
                    };
                    EventHandler apply = delegate
                    {
                        bool silAntes = saltaSilencios;
                        saltaSilencios = swSil.Checked;
                        if (saltaSilencios != silAntes) SiguienteConElInterruptor();   // lo ya abierto para la siguiente traia el de antes
                        nocheOn = swNoche.Checked;
                        nochePct = Math.Max(NochePctMin, Math.Min(NochePctMax, barNoche.Value));   // la rampa del reloj lo lleva sola al nuevo nivel
                        nocheGraves = Math.Max(0, Math.Min(NocheGravesMax, barGraN.Value));        // N1: el grave de noche (lo recoge el reloj de la noche)
                        nocheCorte = barCorN.Value <= 0 ? 0 : Math.Max(NocheCorteMin, Math.Min(NocheCorteMax, 30 + 10 * barCorN.Value));   // NV2 (desde la siguiente cancion)
                        nocheMadrugada = swMad.Checked; nocheMadPct = Math.Max(NochePctMin, Math.Min(NochePctMax, barMad.Value)); nocheMadDesde = barMadH.Value % 24;   // NV4
                        localAuto = swAutoL.Checked;
                        changed = true;
                        updateLabels();
                        UpdateNowPlayingUI();   // y el letrero MEJORADA aparece/desaparece al instante
                    };
                    swSil.CheckedChanged += apply;
                    swNoche.CheckedChanged += apply; barNoche.Scroll += apply; barGraN.Scroll += apply;
                    barCorN.Scroll += apply; swMad.CheckedChanged += apply; barMad.Scroll += apply; barMadH.Scroll += apply;
                    bNoche.Click += delegate { PruebaNoche(); updateLabels(); };   // el nivel de la noche al momento, hasta otro toque (Form1.Sonido.cs)
                    bNocheP.Click += delegate { PruebaNoche(); updateLabels(); };
                    bMadP.Click += delegate { PruebaMadrugada(); updateLabels(); };   // NV4: la madrugada entera, hasta otro toque
                    swAutoL.CheckedChanged += apply;   // ROCOLA OS g580: (XP) barGra.Scroll += apply; barAgu.Scroll += apply; swPre.CheckedChanged += apply; swAutoL.CheckedChanged += apply; — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    EventHandler prueba = delegate (object so, EventArgs ea)
                    {
                        PruebaModo m = (so == bPruI) ? PruebaModo.Izquierda : (so == bPruD) ? PruebaModo.Derecha
                                     : (so == bPruA) ? PruebaModo.Ambas : PruebaModo.Polaridad;
                        string r = ProbarBocinas(m);
                        pruAviso = r.StartsWith("Sonando") ? "" : r;
                        updateLabels();
                    };
                    bPruI.Click += prueba; bPruD.Click += prueba; bPruA.Click += prueba; bPruP.Click += prueba;
                    bReset.Click += delegate
                    {
                        swSil.Checked = true;                                // y saltar los silencios largos
                        swNoche.Checked = true; barNoche.Value = 80; barGraN.Value = 8;   // el modo noche: encendido, al 80 %, con 8 dB menos de grave (4 hasta el 20-11-2026)
                        barCorN.Value = 5; swMad.Checked = true; barMad.Value = 70; barMadH.Value = 25;   // NV2 el corte a 80 Hz; NV4 de madrugada, desde la 1, al 70 %
                        swAutoL.Checked = false;                             // y el modo automatico del local, apagado
                        EqDuenoCero(false); EqDuenoCero(true); refrescaEq();   // el ecualizador del dueno, plano en sus dos memorias
                        if (perfilDisco != 0)                                // el tipo de disco, otra vez a medirlo sola
                        { perfilDisco = 0; lock (discoLock) { discoLento.Clear(); discoMediana.Clear(); } AplicaPerfilDisco(); pintaDsk(); }
                        apply(bReset, EventArgs.Empty);
                    };
                    bOk.Click += delegate { dlg.Close(); };

                    // LA PAGINA DE IMAGEN Y RENDIMIENTO: el medidor de este equipo y, al lado, los efectos con
                    // su coste medido. Vive entera dentro de un Panel, asi cambiar de pestana es una linea y la
                    // pagina de Sonido ni se entera.
                    Grupo pImg = PaginaImagen(fNom, fVal, fDes, fBot, cTexto, cTenue, cApagado);   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs)
                    Grupo pDet = PaginaDetalles(fNom, fDes, fBot, cTexto, cTenue, cApagado);   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs)
                    Grupo pCol = PaginaColores(fNom, fDes, fBot, cTexto, cTenue, cApagado);   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs)
                    Grupo pFon = PaginaFondo(fNom, fVal, fDes, fBot, cTexto, cTenue, cApagado);   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs)
                    Grupo pPan = PaginaPantalla(fNom, fDes, fBot, cTexto, cTenue, cApagado);   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs)
                    string[] nomPag = { "Sonido", "Imagen y rendimiento", "Detalles que dan vida", "Colores del fondo", "El fondo y sus adornos", "La pantalla" };
                    Action pintaPag = delegate
                    {
                        if (f3Pagina < 0 || f3Pagina > 5) f3Pagina = 0;
                        if (!(f3Pagina == 0 && verEq)) EqDuenoSinTermina();   // fuera de la hoja del ecualizador nunca queda quitado
                        // Se ensena o se esconde TODO lo que hay en la ventana menos el marco (titulo,
                        // pestanas y el boton de Listo, que se ven en las tres) y las paginas propias.
                        // Se hace asi y no con una lista de nombres a proposito: una lista se olvida de una
                        // tarjeta al agregarla -y en la rama del equipo potente hay una mas- y esa tarjeta se
                        // quedaria colgada encima de la pagina nueva.
                        foreach (IPieza cc in dlg.Controls)   // EN LINUX: Control -> IPieza: las piezas de la hoja (Nativo/Pieza.cs)
                            if (cc != lTit && cc != bPagS && cc != bPagI && cc != bPagD && cc != bPagC && cc != bPagF && cc != bPagP && cc != bOk && cc != pImg && cc != pDet && cc != pCol && cc != pFon && cc != pPan && cc != pEq && cc != pNoche)   // ROCOLA OS g581: (XP) if (cc != lTit && cc != bPagS && cc != bPagI && cc != bPagD && cc != bPagC && cc != bPagF && cc != bPagP && cc != bOk && cc != pImg && cc != pDet && cc != pCol && cc != pFon && cc != pPan && cc != pLoc && cc != pTono && cc != pIa && cc != pAhora && cc != pAju && cc != pVoz && cc != pEq && cc != pAfi && cc != pNoche) — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                                cc.Caja.Visible = (f3Pagina == 0);   // EN LINUX: Control.Visible -> Visible de la caja de la pieza
                        pEq.Visible = (f3Pagina == 0 && verEq);   // ROCOLA OS g582: (XP) pEq.Visible = (f3Pagina == 0 && verEq && !verLocal && !verIa && !verAhora && !verVoz); — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                        pNoche.Visible = (f3Pagina == 0 && verNoche && !verEq);   // la del modo noche (20-11-2026), en el sitio del volumen   // ROCOLA OS g583: (XP) pNoche.Visible = (f3Pagina == 0 && verNoche && !verAju && !verLocal && !verIa && !verAhora && !verVoz && !verEq);   // la del modo noche (20-11-2026), en el sitio del volumen — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                        tVol.Visible = tBil.Visible = (f3Pagina == 0 && !verEq && !verNoche);   // ROCOLA OS g584: (XP) tVol.Visible = tBil.Visible = (f3Pagina == 0 && !verAju && !verLocal && !verIa && !verAhora && !verVoz && !verEq && !verNoche); — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                        pImg.Visible = (f3Pagina == 1);
                        pDet.Visible = (f3Pagina == 2);
                        pCol.Visible = (f3Pagina == 3);
                        pFon.Visible = (f3Pagina == 4);
                        pPan.Visible = (f3Pagina == 5);
                        lTit.Text = nomPag[f3Pagina];
                        dlg.Text = "Rocola - " + nomPag[f3Pagina] + sello;
                        BotonPlano[] pb = { bPagS, bPagI, bPagD, bPagC, bPagF, bPagP };
                        for (int k = 0; k < pb.Length; k++)
                        {
                            bool act = (k == f3Pagina);
                            pb[k].Relleno = act ? Color.FromArgb(28, 62, 104) : Color.FromArgb(28, 34, 62);
                            pb[k].Borde = act ? Color.FromArgb(150, 205, 255) : Color.FromArgb(60, 72, 118);
                            pb[k].ForeColor = act ? Color.FromArgb(226, 240, 255) : cApagado;
                            pb[k].Invalidate();
                        }
                    };
                    bPagS.Click += delegate { f3Pagina = 0; updateLabels(); pintaPag(); };
                    bAju.Click += delegate { verEq = true; refrescaEq(); pintaPag(); };   // ROCOLA OS g585: (XP) bAju.Click += delegate { verAju = true; updateLabels(); pintaPag(); }; — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    bVolverEq.Click += delegate { verEq = false; EqDuenoSinTermina(); pintaPag(); };
                    bNocheMas.Click += delegate { verNoche = true; updateLabels(); pintaPag(); };
                    bVolverNoche.Click += delegate { verNoche = false; pintaPag(); };
                    bPagI.Click += delegate { f3Pagina = 1; pintaPag(); };
                    bPagD.Click += delegate { f3Pagina = 2; pintaPag(); };
                    bPagC.Click += delegate { f3Pagina = 3; pintaPag(); };
                    bPagF.Click += delegate { f3Pagina = 4; pintaPag(); };
                    bPagP.Click += delegate { f3Pagina = 5; pintaPag(); };

                    dlg.Controls.Add(lTit); dlg.Controls.Add(bPagS); dlg.Controls.Add(bPagI); dlg.Controls.Add(bPagD); dlg.Controls.Add(bPagC); dlg.Controls.Add(bPagF); dlg.Controls.Add(bPagP); dlg.Controls.Add(lSub);   // ROCOLA OS g586: (XP) dlg.Controls.Add(lTit); dlg.Controls.Add(bPagS); dlg.Controls.Add(bPagI); dlg.Controls.Add(bPagD); dlg.Controls.Add(bPagC); dlg.Controls.Add(bPagF); dlg.Controls.Add(bPagP); dlg.Controls.Add(lSub); dlg.Controls.Add(lSal); — sin el renglon de la salida de Windows: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    dlg.Controls.Add(tVol); dlg.Controls.Add(tBil); dlg.Controls.Add(tBib);
                    dlg.Controls.Add(lDskT); dlg.Controls.Add(bDskA); dlg.Controls.Add(bDskS); dlg.Controls.Add(bDskH); dlg.Controls.Add(lDskS);
                    dlg.Controls.Add(bReset); dlg.Controls.Add(bOk); dlg.Controls.Add(pImg); dlg.Controls.Add(pDet); dlg.Controls.Add(pCol); dlg.Controls.Add(pFon); dlg.Controls.Add(pPan);
                    dlg.Controls.Add(pEq); pEq.BringToFront();
                    dlg.Controls.Add(pNoche); pNoche.BringToFront();
                    pintaPag();
                    // Escape cierra, como toda la vida (los controles propios se comen las teclas, asi que la
                    // ventana las mira antes con KeyPreview).
                    // EN LINUX: (XP) dlg.KeyPreview = true; suscribirse a TeclaAntes (el KeyDown de la ventana con KeyPreview) lo pone
                    dlg.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) dlg.Close(); };   // EN LINUX: Keys -> Tecla, los mismos numeros; dlg.KeyDown con KeyPreview -> TeclaAntes: la hoja ve la tecla antes que la pieza del foco (Form.ProcessKeyPreview)
                    MonedaTambienAqui(dlg);   // y una moneda con la ventana abierta tambien cuenta
                    // Refresco del avance mientras el dialogo esta abierto (el trabajo ocurre en otro hilo).
                    Reloj tTrain = new Reloj();   // EN LINUX: Reloj de la pantalla nativa (WM_TIMER)
                    tTrain.Interval = 500;
                    // A1: despues de cualquier cambio se repasan las dependencias, y se ponen ya como estan.
                    EnganchaRequisitos(dlg);
                    RefrescaRequisitos();
                    // A2: lo tocado se guarda en cuanto se deja quieto medio segundo, no solo al cerrar.
                    EmpiezaGuardadoAlMomento();
                    tTrain.Tick += delegate { if (f3Pagina == 0) updateLabels(); if (eqDuenoSinHasta != 0 && !EqDuenoSinPuesto) EqDuenoSinTermina(); if (verEq && (EqDuenoModoBillar != eqModoVisto || eqDuenoSinHasta != 0 || bEqSin.Text != "Sin ecualizador")) refrescaEq(); GuardaAlMomento(); };   // ROCOLA OS g587: (XP) tTrain.Tick += delegate { CiegoTick(); if (f3Pagina == 0) updateLabels(); if (verAhora || sinMejoras) pintaAhora(); if (eqDuenoSinHasta != 0 && !EqDuenoSinPuesto) EqDuenoSinTermina(); if (verEq && (EqDuenoModoBillar != eqModoVisto || !object.ReferenceEquals(cadenaSonando, eqCadenaVista) || eqDuenoSinHasta != 0 || bEqSin.Text != "Sin ecualizador")) refrescaEq(); if (verAfi) { string g = BandaGrande(); lAfiGrande.Text = g.Length > 0 ? "Suena: " + g : afiAviso; } GuardaAlMomento(); }; — la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
                    tTrain.Start();
                    updateLabels();
                    dlg.MuestraModal(this);   // EN LINUX: ShowDialog(this): modal, con la rocola de duena (sus relojes, encargos y la tarjeta siguen; ella no recibe teclas ni raton)
                    tTrain.Stop(); tTrain.Dispose();
                    OlvidaRequisitos();
                    EqDuenoSinTermina();   // «Escuchar sin el ecualizador» tampoco: con la ventana cerrada nunca queda quitado
                    ParaPruebaBocinas();   // la prueba de bocinas no sigue sonando con la ventana cerrada
                }
                if (changed || f3CambioGraf) { SaveConfigPrefs(); ShowToast(changed ? "Sonido actualizado" : "Imagen actualizada", Color.FromArgb(40, 130, 90)); }
                f3CambioGraf = false;
            }
            catch { perfilDisco = bkDsk; AplicaPerfilDisco(); if (saltaSilencios != bkSil) { saltaSilencios = bkSil; try { SiguienteConElInterruptor(); } catch { } } localAuto = bkLoA; nocheOn = bkNoche; nochePct = bkNocheP; nocheGraves = bkNocheG; nocheCorte = bkNocheC; nocheMadrugada = bkNocheM; nocheMadDesde = bkNocheMD; nocheMadPct = bkNocheMP; Array.Copy(bkEqN, eqDuenoNormal, eqDuenoNormal.Length); Array.Copy(bkEqB, eqDuenoBillar, eqDuenoBillar.Length); }   // si algo truena, deja los valores como estaban   // ROCOLA OS g588: (XP) catch { normTarget = bkTarget; normStrength = bkStrength; normalizeOn = bkOn; excAmount = bkExc; eqAmount = bkEq; bassAmount = bkBass; videoVol = bkVid; videoAuto = bkVidA; sbrOn = bkSbr; eqAuto = bkEqA; bassAuto = bkBassA; perfilDisco = bkDsk; iaHarvestOn = bkIaDat; AplicaPerfilDisco(); if (saltaSilencios != bkSil) { saltaSilencios = bkSil; try { SiguienteConElInterruptor(); } catch { } } estereoEstrecho = bkEst; cortaSubgrave = bkSub; claridadLocal = bkCla; partesSuaves = bkSua; balanceDb = bkBal; gravesLocalDb = bkGra; agudosLocalDb = bkAgu; presenciaSala = bkPre; localAuto = bkLoA; frecuenciaSalida = bkFrec; aLaMedida = bkMed; quitaSiseo = bkSis; dseePorGenero = bkGen; canalMudo = bkMudo; quitaContinua = bkDc; quitaZumbido = bkZum; quitaPreEco = bkPreEco; suavizaEses = bkEses; estereoAuto = bkAuto; bomboSinHundir = bkBom; retumbeDinamico = bkRet; ataqueClaro = bkAta; asperezaDinamica = bkAsp; Array.Copy(bkAfiDb, afinadoDb, 8); afinadoPonderacion = bkAfiP; afinadoUsar = bkAfiU; nocheOn = bkNoche; nochePct = bkNocheP; nocheGraves = bkNocheG; nocheCorte = bkNocheC; nocheMadrugada = bkNocheM; nocheMadDesde = bkNocheMD; nocheMadPct = bkNocheMP; Array.Copy(bkEqN, eqDuenoNormal, eqDuenoNormal.Length); Array.Copy(bkEqB, eqDuenoBillar, eqDuenoBillar.Length); sinMejoras = false; try { AplicaBocinas(); ApplyNormNow(); } catch { } }   // si algo truena, deja los valores como estaban — lo que se devuelve si algo truena: la pagina de Sonido de Ctrl+F3 sin la cadena de sonido vieja ni el modo billar viejo, que se borraron el 28-11-2026 (CADENA_NUEVA.md, «La cadena vieja borrada»)
            finally { try { EqDuenoSinTermina(); } catch { } try { PantallaRocola.EscondeFlecha(); } catch { } maintMode = wasMaint; ForceFocus(); }   // EN LINUX: Cursor.Hide(): ShowCursor(FALSE) (Cursor.cs:483-486)
        }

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

        // El dibujo en si, aparte del estado: asi se puede ver y comprobar sin arrancar la rocola entera.
        internal static void PintaToast(SKBitmap bmp, string text, Color back, Rocola.Nativo.Letra font)   // EN LINUX: Bitmap -> SKBitmap y Font -> Letra
        { PintaToastHasta(bmp, text, back, font, ToastW); }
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
            if (credits <= 0)
            {   // sin creditos no se puede poner nada, y ademas la capsula se SACUDE: a las dos de la
                // manana nadie lee el letrero, pero un movimiento si se ve.
                if (pastCred != null) { pastCred.Aviso(); pastCred.Invalidate(); }
                return AddResult.NoCredit;
            }
            // no repetir lo mismo dos veces seguidas (lo ultimo en sonar/encolar)
            PlayItem last = (queue.Count > 0) ? queue[queue.Count - 1] : nowPlaying;
            if (last != null && (string.Equals(last.PathKey(), it.PathKey(), StringComparison.OrdinalIgnoreCase) || RocolaOsMismaCancion(last, it))) return AddResult.Repeat;   // ROCOLA OS g230: (XP) if (last != null && string.Equals(last.PathKey(), it.PathKey(), StringComparison.OrdinalIgnoreCase)) return AddResult.Repeat; — con el modo Spotify, una de Spotify y una tuya que son la misma grabacion cuentan como la misma (RocolaOs/RocolaOs.SpotifyRepetida.cs); sin el modo, false
            queue.Add(it); RefrescaCola(); PrecalientaSiguiente();
            // EL TURNO SE APUNTA AQUI Y NO EN EL AVISO, a proposito: aqui la cola esta como quedo justo
            // al meterla, y unas lineas mas abajo PlayNext puede sacar la primera y correrlo todo.
            turnoPuesto = queue.Count;
            double[] antes = new double[queue.Count - 1];
            for (int i = 0; i < queue.Count - 1; i++) antes[i] = SegundosQueSuenan(queue[i].PathKey());   // sin los silencios que se saltan
            turnoSegs = EsperaSegundos(antes, RestanDeLaQueSuena());
            VuelaALaCola(it.Disc);   // se VE: la portada sale de la pared y aterriza en la pastilla de la cola
#if ROCOLA_GPU
            VuelaBoleto(it);         // y dentro de un disco, la cancion sale de su fila (DiscoVivoGpu.cs)
            ultimoPedido = it;       // para el aviso claro (SuenaVivoGpu.cs)
            NotaPedidoAsistente();   // la guia de la estrella sabe que ya se logro, venga de un disco o del
                                     // buscador: todo pedido pasa por aqui (AsistenteGuiaRocola.cs)
#endif
            RecordPlay(it);                                              // estadisticas: cuenta lo pedido
            credits--;                                                   // cada cosa cuesta 1 credito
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
