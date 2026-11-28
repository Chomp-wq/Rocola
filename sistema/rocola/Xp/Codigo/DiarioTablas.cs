using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        // AL LEER, SOLO LINEAS ENTERAS. Si el archivo no acaba en salto de linea, su ultima linea quedo a medias (un
        // apagon justo mientras se anadia) y no se lee; y una linea con ceros tampoco (Windows puede dejar ceros al
        // final si se corto la luz entre alargar el archivo y escribirlo). Lo demas se lee exactamente igual que antes.
        private sealed class LineasSanas : TextReader
        {
            private readonly TextReader r;
            private readonly bool cortada;
            private string siguiente;
            private string trozo; private int pos;   // lo que Read/Peek aun no entregaron: una linea con su salto
            internal LineasSanas(TextReader r, bool cortada) { this.r = r; this.cortada = cortada; }
            private string LineaSana()
            {
                while (true)
                {
                    string l = siguiente ?? r.ReadLine();
                    siguiente = null;
                    if (l == null) return null;
                    if (cortada)
                    {
                        siguiente = r.ReadLine();
                        if (siguiente == null) return null;   // era la ultima, y esta a medias
                    }
                    if (l.IndexOf('\0') >= 0) continue;
                    return l;
                }
            }
            public override string ReadLine()
            {
                if (trozo != null && pos < trozo.Length)   // (si antes se leyo a letras: el resto de esa linea)
                {
                    string resto = trozo.Substring(pos, trozo.Length - 1 - pos);
                    trozo = null;
                    return resto;
                }
                return LineaSana();
            }
            // Leer a letras (y ReadToEnd, que va por aqui) entrega lo mismo que ReadLine, linea a linea.
            private bool Llena()
            {
                if (trozo != null && pos < trozo.Length) return true;
                string l = LineaSana();
                if (l == null) { trozo = null; return false; }
                trozo = l + "\n"; pos = 0;
                return true;
            }
            public override int Peek() { return Llena() ? trozo[pos] : -1; }
            public override int Read() { return Llena() ? trozo[pos++] : -1; }
            protected override void Dispose(bool disposing)
            {
                try { if (disposing) r.Dispose(); }
                finally { base.Dispose(disposing); }
            }
        }
        // Mira si el archivo acaba a medias y lo deja listo para leer desde el principio.
        private static TextReader LeeLineasSanas(FileStream fs)
        {
            bool cortada = false;
            if (fs.Length > 0)
            {
                fs.Position = fs.Length - 1;
                cortada = fs.ReadByte() != (byte)'\n';
                fs.Position = 0;
            }
            return new LineasSanas(new StreamReader(fs), cortada);
        }
    }
}
