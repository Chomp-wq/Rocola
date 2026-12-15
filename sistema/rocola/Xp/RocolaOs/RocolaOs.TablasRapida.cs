// (la 55, B28, 15-12-2026) LA COPIA RAPIDA TAMBIEN PARA LAS DEMAS TABLAS GRANDES. Lo mismo que B17 hizo con rocola_copias.txt
// (RocolaOs.CopiasRapida.cs), para las tablas que se leen enteras al arrancar y pesan por lo que hay que convertir de texto a numeros:
//   - rocola_medida_nueva.txt (la medida de cada cancion: 24 campos, con 30 tercios y 10 picos por renglon)   -> rocola_medida_nueva.bin
//   - rocola_ficha.txt        (la ficha de cada MP3: 36 campos y sus tramos rotos)                             -> rocola_ficha.bin
//   - rocola_huecos.txt       (los huecos de cada MP3: la ruta y 7 numeros)                                     -> rocola_huecos.bin
// Las mismas reglas que B17:
//   - EL TEXTO SIGUE SIENDO EL ORIGINAL: se escribe igual que antes; la copia es aparte y solo cubre lo que el texto ya tenia.
//   - DONDE: grande/ia-xp/tablas/<tabla>.bin, solo en el espacio de Rocola OS (RocolaOsBitacoraDias.EnEspacioPropio). Sin ese espacio, sin copia.
//   - HUELLAS: la copia guarda cuantos bytes del texto cubre ('cubre', hasta un fin de renglon), las huellas FNV-1a de los primeros 4 KB y de los
//     4 KB que acaban en 'cubre', cuantos renglones contaba hasta ahi (para la regla de compactar, que sigue igual) y, al final, la huella de todo.
//     Si algo no cuadra, la copia no se usa: el texto entero como siempre, y la copia se rehace sola justo despues.
//   - SE ESCRIBE APARTE Y SE RENOMBRA (un apagon deja la de antes o la nueva), solo despues de leer el archivo bueno entero (no del .bak), con
//     256 MB libres mas el tamano del texto, si el texto sigue midiendo lo mismo que al acabar de leerlo, si acaba en fin de renglon y si nadie
//     metio nada en la tabla mientras se leia. Al compactarse el texto en esa misma lectura, la copia se borra (y se rehace en el siguiente arranque).
// LO QUE QUEDA EN MEMORIA ES EXACTAMENTE LO MISMO que leyendo el texto entero: los mismos objetos con los mismos campos (los numeros tal cual
// quedaron al convertirlos del texto, bit a bit), y LOS DICCIONARIOS EN EL MISMO ORDEN. Para eso la copia guarda los renglones en el orden en que
// cada llave aparecio por primera vez en el texto (un diccionario concurrente recorre sus llaves segun ese orden de llegada, no el de los
// valores), con el valor que tenia al final. Lo prueba `rocola-xp --prueba-tablas-rapidas` (RocolaOs.TablasRapidaPrueba.cs): vuelca cada tabla
// campo por campo y en su orden, leyendo solo el texto y leyendo con la copia, y compara. La clave «tablas-rapidas» (encendida de fabrica)
// la apaga: entonces todo es como antes (y la copia que hubiera se queda sin usar).
using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTablasRapidas()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsTablaRapida.Funcion,
                Que = "copia binaria de la medida, las fichas y los huecos en el espacio de Rocola OS: al arrancar se leen de ahi (el texto sigue igual)",
                DeFabrica = true,
            });
        }
    }

    // Lo comun de las copias rapidas de estas tablas (cada tabla pone como escribe y lee sus renglones)
    internal sealed class RocolaOsTablaRapida
    {
        internal const string Funcion = "tablas-rapidas";
        internal const int Ventana = 4096, FinMarca = 0x31544946;   // («FIT1»: el final de una copia entera, como B17)
        internal const int MaxRecs = 4000000;
        // (las pruebas: la copia ahi, sin mirar el espacio de Rocola OS ni la clave; ROCOLA_TABLAS_RAPIDAS_CARPETA, para probar con el programa entero)
        internal static string CarpetaPrueba = Environment.GetEnvironmentVariable("ROCOLA_TABLAS_RAPIDAS_CARPETA");
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        internal static readonly RocolaOsTablaRapida Medida = new RocolaOsTablaRapida("rocola_medida_nueva.bin", "ROCOLA-MEDIDA-BIN", 1);
        internal static readonly RocolaOsTablaRapida Ficha = new RocolaOsTablaRapida("rocola_ficha.bin", "ROCOLA-FICHA-BIN", 1);
        internal static readonly RocolaOsTablaRapida Huecos = new RocolaOsTablaRapida("rocola_huecos.bin", "ROCOLA-HUECOS-BIN", 1);

        internal readonly string Archivo, Marca;
        internal readonly int Version;
        internal string UltimaCarga = "";   // (el renglon de la bitacora del ultimo arranque; las pruebas lo miran)
        private RocolaOsTablaRapida(string archivo, string marca, int version) { Archivo = archivo; Marca = marca; Version = version; }

        // DONDE VA LA COPIA, o null si no va (la clave apagada o fuera del espacio de Rocola OS). 'libre': lo que queda en ese disco.
        internal string Ruta(out long libre)
        {
            libre = 0;
            string p = CarpetaPrueba;
            if (!string.IsNullOrEmpty(p)) { libre = long.MaxValue / 4; return Path.Combine(p, Archivo); }
            try
            {
                if (!RocolaOs.Encendida(Funcion)) return null;
                string c = DatosGrandes.Ruta(RocolaOsCopias.CarpetaRapida);
                return RocolaOsBitacoraDias.EnEspacioPropio(c, out libre) ? Path.Combine(c, Archivo) : null;
            }
            catch { return null; }
        }
        internal static void Borra(string rapida)
        {
            if (rapida == null) return;
            try { if (File.Exists(rapida)) File.Delete(rapida); } catch { }
        }

        // ---------------------------------------------------------------- leer
        // Lee la copia si cuadra con el texto: 'recs' lee los n renglones (a una lista suya: solo se usan si todo cuadra) y devuelve false si algo no
        // cuadra. Devuelve los bytes del texto que cubre (0: no se usa la copia) y la cuenta de renglones que llevaba el texto hasta ahi.
        internal delegate bool LeeRenglonesRapida(BinaryReader br, int n);
        internal long Lee(string rapida, string texto, out int renglones, LeeRenglonesRapida recs)
        {
            renglones = 0;
            try
            {
                if (!BitConverter.IsLittleEndian || rapida == null || !File.Exists(rapida)) return 0;
                FileInfo ft = new FileInfo(texto);
                if (!ft.Exists) return 0;
                long cubre; int rg;
                using (FileStream fs = new FileStream(rapida, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                {
                    RocolaOsFlujoFnv h = new RocolaOsFlujoFnv(fs);
                    using (BinaryReader br = new BinaryReader(h, Utf8, true))
                    {
                        if (br.ReadString() != Marca || br.ReadInt32() != Version) return 0;
                        cubre = br.ReadInt64(); ulong cabeza = br.ReadUInt64(), cola = br.ReadUInt64(); rg = br.ReadInt32(); int n = br.ReadInt32();
                        if (cubre <= 0 || ft.Length < cubre || rg < 0 || n < 0 || n > MaxRecs) return 0;
                        if (RocolaOsCopias.Huella(texto, 0, Math.Min(Ventana, cubre)) != cabeza) return 0;
                        if (RocolaOsCopias.Huella(texto, Math.Max(0, cubre - Ventana), Math.Min(Ventana, cubre)) != cola) return 0;
                        if (!recs(br, n)) return 0;
                        ulong suma = h.Huella;
                        if (br.ReadUInt64() != suma || br.ReadInt32() != FinMarca || h.Consumidos != fs.Length) return 0;
                    }
                }
                renglones = rg;
                return cubre;
            }
            catch { return 0; }
        }

        // ---------------------------------------------------------------- escribir
        // 'largoLeido': lo que media el texto al acabar de leerlo; 'renglones': los que conto; 'n' y 'recs': cuantos renglones van y como se escriben;
        // 'sigueIgual': (opcional) que nadie haya tocado la tabla en memoria mientras se leia (se mira al final, antes de renombrar)
        internal bool Escribe(string rapida, string texto, long largoLeido, int renglones, int n, Action<BinaryWriter> recs, Func<bool> sigueIgual, out long bytes, out string motivo)
        {
            bytes = 0; motivo = null;
            if (!BitConverter.IsLittleEndian) { motivo = "procesador sin orden little-endian"; return false; }
            string tmp = rapida + ".nueva";
            try
            {
                FileInfo ft = new FileInfo(texto);
                if (!ft.Exists || ft.Length == 0) { motivo = "sin texto"; return false; }
                long cubre = ft.Length;
                if (cubre != largoLeido) { motivo = "el texto cambio despues de leerlo"; return false; }
                if (UltimoByte(texto, cubre) != '\n') { motivo = "el texto no acaba en un renglon entero"; return false; }
                if (sigueIgual != null && !sigueIgual()) { motivo = "la tabla cambio mientras se leia"; return false; }
                ulong cabeza = RocolaOsCopias.Huella(texto, 0, Math.Min(Ventana, cubre)), cola = RocolaOsCopias.Huella(texto, Math.Max(0, cubre - Ventana), Math.Min(Ventana, cubre));
                string dir = Path.GetDirectoryName(rapida);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
                {
                    RocolaOsFlujoFnv h = new RocolaOsFlujoFnv(fs);
                    using (BinaryWriter w = new BinaryWriter(h, Utf8, true))
                    {
                        w.Write(Marca); w.Write(Version); w.Write(cubre); w.Write(cabeza); w.Write(cola); w.Write(renglones); w.Write(n);
                        recs(w);
                        w.Flush();
                        ulong suma = h.Huella;
                        w.Write(suma); w.Write(FinMarca);
                        w.Flush();
                    }
                    fs.Flush(true);
                    bytes = fs.Length;
                }
                if (new FileInfo(texto).Length != cubre) { File.Delete(tmp); motivo = "el texto cambio mientras se escribia"; return false; }
                if (sigueIgual != null && !sigueIgual()) { File.Delete(tmp); motivo = "la tabla cambio mientras se escribia"; return false; }
                File.Move(tmp, rapida, true);
                return true;
            }
            catch (Exception ex) { try { File.Delete(tmp); } catch { } motivo = ex.GetType().Name + ": " + ex.Message; return false; }
        }

        // Despues de leer la tabla: el renglon de la bitacora y, si toca (RocolaOsCopias.RehaceRapida, la regla de B17), la copia nueva.
        // 'compactada': el texto se acaba de reescribir (la copia de antes ya no vale: se borra y no se escribe otra hasta el siguiente arranque).
        internal delegate bool EscribeRapida(long largo, out long bytes, out string motivo);
        internal string Despues(string texto, string rapida, long libre, long desde, int nuevos, bool entero, bool delBak, bool compactada, long ms, int cuantos, string que, EscribeRapida escribe)
        {
            string como;
            long largo = 0; try { largo = new FileInfo(texto).Length; } catch { }
            if (desde > 0) como = "de la copia rapida y " + nuevos.ToString(CultureInfo.InvariantCulture) + " renglones nuevos del texto";
            else como = "del texto entero" + (rapida != null && File.Exists(rapida) ? " (la copia rapida no cuadraba con el texto)" : "");
            como += " en " + ms.ToString(CultureInfo.InvariantCulture) + " ms";
            if (compactada) { Borra(rapida); como += "; el texto se compacto: la copia rapida se rehace en el siguiente arranque"; }
            else if (RocolaOsCopias.RehaceRapida(desde, nuevos, largo - desde, entero, delBak))
            {
                if (libre - largo < DatosGrandes.ReservaBytes) como += "; la copia rapida no se rehizo: poco sitio en el disco";
                else
                {
                    long t1 = Environment.TickCount64, bytes; string motivo;
                    if (escribe(largo, out bytes, out motivo))
                        como += "; copia rapida rehecha (" + (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB) en "
                            + (Environment.TickCount64 - t1).ToString(CultureInfo.InvariantCulture) + " ms";
                    else como += "; la copia rapida no se rehizo: " + motivo;
                }
            }
            UltimaCarga = Path.GetFileName(texto) + ": " + cuantos.ToString(CultureInfo.InvariantCulture) + " " + que + " " + como;
            RocolaOs.Apunta(Funcion, UltimaCarga);
            return UltimaCarga;
        }

        // ---------------------------------------------------------------- piezas para los renglones
        internal static void Cad(BinaryWriter w, string s) { if (s == null) w.Write((byte)0); else { w.Write((byte)1); w.Write(s); } }
        // una cadena como la dejaria RocolaOsTexto.Cad (con «» y «-» sin reservar), o la compartida de 'vistas' (como RocolaOsVistas.De)
        internal static string LeeCad(BinaryReader br, RocolaOsVistas vistas)
        {
            byte t = br.ReadByte();
            if (t == 0) return null;
            if (t != 1) throw new InvalidDataException();
            ReadOnlySpan<char> s = LeeLetras(br);   // (sin una cadena de paso: la compartida sale de las letras)
            return s.Length == 0 ? "" : (s.Length == 1 && s[0] == '-') ? "-" : vistas != null ? vistas.De(s) : new string(s);
        }
        // las letras de una cadena que escribio BinaryWriter.Write(string) (su largo en bytes con 7 bits por byte y el UTF-8), en un bufer que se reusa
        [ThreadStatic] private static byte[] bytesCad;
        [ThreadStatic] private static char[] letrasCad;
        private static ReadOnlySpan<char> LeeLetras(BinaryReader br)
        {
            int largo = br.Read7BitEncodedInt();
            if (largo < 0 || largo > 1 << 20) throw new InvalidDataException();
            if (bytesCad == null || bytesCad.Length < largo) { bytesCad = new byte[Math.Max(largo, 1024)]; letrasCad = new char[bytesCad.Length]; }
            br.BaseStream.ReadExactly(new Span<byte>(bytesCad, 0, largo));
            int n = Utf8.GetChars(new ReadOnlySpan<byte>(bytesCad, 0, largo), new Span<char>(letrasCad));
            return new ReadOnlySpan<char>(letrasCad, 0, n);
        }
        // la ruta: la misma cadena que la de la biblioteca (como RocolaOsRutas.De al leer el texto)
        internal static string LeeRuta(BinaryReader br)
        {
            byte t = br.ReadByte();
            if (t == 0) return null;
            if (t != 1) throw new InvalidDataException();
            return RocolaOsRutas.De(br.ReadString());
        }
        internal static void Floats(BinaryWriter w, float[] a)
        {
            if (a == null) { w.Write(-1); return; }
            w.Write(a.Length);
            if (a.Length > 0) w.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<float>(a)));
        }
        internal static float[] LeeFloats(BinaryReader br, int max)
        {
            int n = br.ReadInt32();
            if (n < -1 || n > max) throw new InvalidDataException();
            if (n < 0) return null;
            float[] a = new float[n];
            if (n > 0) br.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(new Span<float>(a)));
            return a;
        }
        internal static void Silencios(BinaryWriter w, MapaSilencios s) { w.Write(s.Desde); w.Write(s.Hasta); w.Write(s.HuecoDesde); w.Write(s.HuecoHasta); w.Write(s.Dura); }
        internal static MapaSilencios LeeSilencios(BinaryReader br)
        {
            MapaSilencios s; s.Desde = br.ReadSingle(); s.Hasta = br.ReadSingle(); s.HuecoDesde = br.ReadSingle(); s.HuecoHasta = br.ReadSingle(); s.Dura = br.ReadSingle();
            return s;
        }

        private static int UltimoByte(string ruta, long largo)
        {
            using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 16))
            {
                fs.Seek(largo - 1, SeekOrigin.Begin);
                return fs.ReadByte();
            }
        }
    }

    // un flujo que pasa los bytes tal cual y lleva su huella FNV-1a (como el de B17, RocolaOs.CopiasRapida.cs, que es privado de las copias)
    internal sealed class RocolaOsFlujoFnv : Stream
    {
        private const ulong FnvBase = 14695981039346656037UL, FnvPrimo = 1099511628211UL;
        private readonly Stream s;
        internal ulong Huella = FnvBase;
        internal RocolaOsFlujoFnv(Stream s) { this.s = s; }
        private void Suma(ReadOnlySpan<byte> b) { ulong x = Huella; for (int i = 0; i < b.Length; i++) { x ^= b[i]; x *= FnvPrimo; } Huella = x; }
        public override int Read(byte[] buffer, int offset, int count) { return Read(new Span<byte>(buffer, offset, count)); }
        // (al leer, con su propio bufer de 64 KB: el BinaryReader pide de 1 a 8 bytes cada vez y asi no baja cada vez al FileStream; la huella es de
        // lo que se va entregando, no de lo leido de mas, y 'Consumidos' cuenta lo entregado)
        private byte[] buf; private int pos, len;
        internal long Consumidos;
        public override int Read(Span<byte> buffer)
        {
            if (buffer.Length == 0) return 0;
            if (pos == len) { if (buf == null) buf = new byte[65536]; len = s.Read(buf, 0, buf.Length); pos = 0; if (len <= 0) { len = 0; return 0; } }
            int n = Math.Min(buffer.Length, len - pos);
            ReadOnlySpan<byte> b = new ReadOnlySpan<byte>(buf, pos, n);
            b.CopyTo(buffer); Suma(b); pos += n; Consumidos += n;
            return n;
        }
        public override int ReadByte()
        {
            if (pos == len) { if (buf == null) buf = new byte[65536]; len = s.Read(buf, 0, buf.Length); pos = 0; if (len <= 0) { len = 0; return -1; } }
            byte v = buf[pos++]; Consumidos++; Huella = (Huella ^ v) * FnvPrimo; return v;
        }
        public override void Write(byte[] buffer, int offset, int count) { Write(new ReadOnlySpan<byte>(buffer, offset, count)); }
        public override void Write(ReadOnlySpan<byte> buffer) { Suma(buffer); s.Write(buffer); }
        public override void WriteByte(byte value) { Huella = (Huella ^ value) * FnvPrimo; s.WriteByte(value); }
        public override void Flush() { s.Flush(); }
        public override bool CanRead { get { return s.CanRead; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return s.CanWrite; } }
        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
        public override void SetLength(long value) { throw new NotSupportedException(); }
    }
}
