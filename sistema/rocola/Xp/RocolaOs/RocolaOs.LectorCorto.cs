// (la 67) Lector de cabeceras para el genero y para mirar si un MP3 lo es: como FileStream con su colchon de 4096 (siempre completa la lectura, salvo al final
// del archivo), pero el colchon es uno por hilo: al leer toda la biblioteca no se piden 4 KB por archivo.
using System; using System.IO; using Microsoft.Win32.SafeHandles;
namespace Rocola
{
    internal sealed class RocolaOsLectorCorto : Stream
    {
        [ThreadStatic] private static byte[] libre, otro;   // dos: al mirar si es MP3 hay dos lectores abiertos a la vez (RocolaOsCalidadMp3)
        private SafeFileHandle h; private byte[] b; private long pos, ini, largo; private int hay;
        internal static Stream Abre(string ruta) { return new RocolaOsLectorCorto(ruta); }
        private RocolaOsLectorCorto(string ruta) { h = File.OpenHandle(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); largo = RandomAccess.GetLength(h); if (libre != null) { b = libre; libre = null; } else if (otro != null) { b = otro; otro = null; } else b = new byte[4096]; }
        public override bool CanRead { get { return true; } } public override bool CanSeek { get { return true; } } public override bool CanWrite { get { return false; } }
        public override long Length { get { return largo; } }
        public override long Position { get { return pos; } set { if (value < 0) throw new ArgumentOutOfRangeException("value"); pos = value; } }
        public override long Seek(long o, SeekOrigin d) { long n = d == SeekOrigin.Begin ? o : d == SeekOrigin.Current ? pos + o : largo + o; if (n < 0) throw new IOException("antes del principio"); return pos = n; }
        public override int Read(byte[] d, int o, int n)
        {
            int t = 0;
            while (n > 0)
            {
                long q = pos - ini;
                if (q >= 0 && q < hay) { int k = (int)Math.Min(n, hay - q); Buffer.BlockCopy(b, (int)q, d, o, k); pos += k; o += k; n -= k; t += k; continue; }
                if (n >= b.Length) { int k = RandomAccess.Read(h, new Span<byte>(d, o, n), pos); pos += k; return t + k; }
                ini = pos; hay = RandomAccess.Read(h, b, pos); if (hay <= 0) { hay = 0; return t; }
            }
            return t;
        }
        public override void Flush() { } public override void SetLength(long v) { throw new NotSupportedException(); } public override void Write(byte[] d, int o, int n) { throw new NotSupportedException(); }
        protected override void Dispose(bool d) { if (h != null) { h.Dispose(); h = null; if (d) { if (libre == null) libre = b; else otro = b; } b = null; } base.Dispose(d); }
    }
}
