// `rocola-xp --prueba-dorado-portada` (la 59, rend-pantalla-12): la portada del disco dorado se dibuja una vez y se reusa; una cortada o de
// otra letra se rehace, y sus puntos son los del dibujo.
using System;
using System.IO;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraDoradoPrueba() { RocolaOsOrdenes.Si("--prueba-dorado-portada", RocolaOsDoradoPrueba); }

        private static int RocolaOsDoradoPrueba(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (que, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            string dir = Path.Combine(Path.GetTempPath(), "rocola-dorado-" + Guid.NewGuid().ToString("N"));
            try
            {
                string r = RocolaOsDoradoHaz(dir, "DejaVu Sans");
                si("la primera vez se dibuja", r != null && File.Exists(r));
                using (SKBitmap b = RocolaOsDoradoHornea(RocolaOsDoradoLado, "DejaVu Sans"))
                using (SKBitmap l = SKBitmap.Decode(r))
                {
                    int distintos = 0;
                    for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) if (b.GetPixel(x, y) != l.GetPixel(x, y)) distintos++;
                    si("guardada, punto por punto como dibujada (" + distintos + " distintos)", distintos == 0);
                }
                DateTime antes = new DateTime(2026, 1, 1); File.SetLastWriteTimeUtc(r, antes);
                si("la segunda vez se usa la guardada", RocolaOsDoradoHaz(dir, "DejaVu Sans") == r && File.GetLastWriteTimeUtc(r) == antes);
                byte[] todo = File.ReadAllBytes(r);
                using (FileStream f = new FileStream(r, FileMode.Create)) f.Write(todo, 0, todo.Length / 2);
                si("cortada a la mitad, se rehace", RocolaOsDoradoHaz(dir, "DejaVu Sans") == r && new FileInfo(r).Length == todo.Length);
                string otra = RocolaOsDoradoHaz(dir, "Otra Letra");
                si("con otra letra, otro nombre y se borra la de antes", otra != null && otra != r && !File.Exists(r) && Directory.GetFiles(dir).Length == 1);
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
