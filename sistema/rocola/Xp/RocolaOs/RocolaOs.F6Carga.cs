// LAS FECHAS NUEVAS: LA HOJA DE IMAGENES EN LA TARJETA. Una sola a la vez (de 1,6 a 3,5 MB). Un hilo de fondo (prioridad minima) abre la imagen a memoria NATIVA
// (nada en la memoria de .NET: su limpieza es lo que corta el sonido) y lee los datos de la fecha; la pantalla la sube por partes, 96 filas por cuadro, y hasta que
// esta entera no se usa. La de antes se queda puesta hasta que la nueva esta lista: a medianoche nada parpadea (quien pinta apaga la vieja y entonces cambia).
// Una hoja que falta o esta rota se apunta una vez y esa fecha no se vuelve a pedir: salen los adornos de la 59.
#if ROCOLA_GPU
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using SkiaSharp;

namespace Rocola
{
    internal static unsafe class RocolaOsF6Carga
    {
        private const int Filas = 96;                      // las que se suben por cuadro (0,33 MB)
        private static int estado;                         // 0 libre, 1 trabaja el hilo, 2 hay que subir (o soltar)
        // lo del hilo (en 1 es suyo; en 0 y 2, de la pantalla)
        private static string claveHilo; private static RocolaOsF6Hoja hojaHilo; private static RocolaOsF6Fecha fechaHilo; private static byte* px; private static string error; private static double tardo;
        // la que viene, ya en la tarjeta entera o a medias
        private static uint viene; private static int subida; private static bool entera;
        // LA PUESTA
        internal static uint Textura { get; private set; }
        internal static string Puesta { get; private set; }
        internal static bool Pendiente { get { return entera; } }              // la nueva ya esta entera: se puede cambiar (Cambia)
        internal static bool Trabaja { get { return Volatile.Read(ref estado) != 0; } }
        internal static string Rota;                                           // la que fallo: no se vuelve a pedir hasta apagar y prender (la borra quien pregunta)
        internal static int Abiertas, Cambios;                                 // (pruebas)
        internal static string PruebaRota = Environment.GetEnvironmentVariable("ROCOLA_F6_ROTA");   // (pruebas) la hoja de esta clave sale rota

        // un paso por cuadro, en el hilo de la pantalla y fuera del cuadro. quiere: la fecha que toca (null: ninguna)
        internal static void Paso(string quiere)
        {
            if (Textura != 0 && !TexturasGl.Existe(Textura)) { Textura = 0; Puesta = null; }     // (la tarjeta se reinicio: se abre otra vez)
            if (viene != 0 && !TexturasGl.Existe(viene)) { viene = 0; subida = 0; if (entera) { entera = false; } }
            int e = Volatile.Read(ref estado);
            if (quiere == null)
            {
                if (e != 1) Suelta();
                return;
            }
            if (e == 1) return;
            if (e == 2)
            {
                if (error != null) { Rota = claveHilo; RocolaOs.Apunta("cielo", "fechas nuevas: la hoja de " + claveHilo + " no abre (" + error + "): salen los adornos de antes"); Tira(); return; }
                if (claveHilo != quiere) { Tira(); return; }
                if (!entera) Sube();
                return;
            }
            if (quiere != Puesta && quiere != Rota) Pide(quiere);
        }
        private static void Pide(string clave)
        {
            claveHilo = clave; hojaHilo = null; fechaHilo = null; error = null; px = null; subida = 0; entera = false;
            Volatile.Write(ref estado, 1); Abiertas++;
            RocolaOs.Hilo("fechas nuevas", Abre);
        }
        private static void Sube()
        {
            int w = hojaHilo.Ancho, h = hojaHilo.Alto;
            if (viene == 0) { viene = TexturasGl.Nueva(w, h); subida = 0; if (viene == 0) { error = "la tarjeta no da memoria para " + w + "x" + h; return; } }
            int alto = Math.Min(Filas, h - subida);
            if (!TexturasGl.Sube(viene, 0, subida, w, alto, (IntPtr)(px + (long)subida * w * 4))) { error = "la tarjeta no la acepta"; return; }
            if ((subida += alto) >= h) { entera = true; NativeMemory.Free(px); px = null; }
        }
        // la que viene pasa a ser la puesta (y la de antes se suelta). Devuelve su fecha y su hoja para el motor
        internal static void Cambia(out RocolaOsF6Fecha f, out RocolaOsF6Hoja h)
        {
            f = fechaHilo; h = hojaHilo;
            if (Textura != 0) TexturasGl.Borra(Textura);
            Textura = viene; Puesta = claveHilo; viene = 0; Cambios++;
            RocolaOs.Apunta("cielo", "fechas nuevas: " + claveHilo + " puesta (hoja de " + h.Ancho + "x" + h.Alto + ", abierta en " + ((int)tardo) + " ms)");
            Tira();
        }
        private static void Tira()
        {
            if (px != null) { NativeMemory.Free(px); px = null; }
            if (viene != 0) { TexturasGl.Borra(viene); viene = 0; }
            hojaHilo = null; fechaHilo = null; error = null; claveHilo = null; subida = 0; entera = false;
            Volatile.Write(ref estado, 0);
        }
        // apagadas, o un dia sin fecha: nada en la tarjeta ni en la memoria
        internal static void Suelta()
        {
            if (Volatile.Read(ref estado) == 1) return;
            if (estado == 2) Tira();
            if (Textura != 0) { TexturasGl.Borra(Textura); Textura = 0; RocolaOs.Apunta("cielo", "fechas nuevas: se suelta la hoja de " + Puesta); }
            Puesta = null;
        }

        // ---------- el hilo
        private static void Abre()
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                RocolaOsF6Fecha f = RocolaOsF6Fechas.Nueva(claveHilo); if (f == null) throw new InvalidDataException("no hay fecha con esa clave");
                RocolaOsF6Hoja h = RocolaOsF6Hoja.Lee(claveHilo);
                px = Imagen(RocolaOsF6Hoja.Recurso(claveHilo), h.Ancho, h.Alto, claveHilo == PruebaRota);
                h.Aclara(new Span<byte>(px, h.Ancho * h.Alto * 4), h.Ancho * 4);
                fechaHilo = f; hojaHilo = h;
            }
            catch (Exception ex) { error = ex.GetType().Name + ": " + ex.Message; }
            tardo = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            Volatile.Write(ref estado, 2);
        }
        // la imagen abierta, multiplicada por su transparencia y en el orden de la rocola (B, G, R, A)
        internal static byte* Imagen(string recurso, int ancho, int alto, bool rota)
        {
            using (Stream s0 = Assembly.GetExecutingAssembly().GetManifestResourceStream(recurso))
            {
                if (s0 == null) throw new FileNotFoundException(recurso);
                Stream s = s0;
                if (rota) { byte[] b = new byte[s0.Length / 3]; s0.ReadExactly(b); s = new MemoryStream(b); }   // (pruebas) cortada a un tercio
                using (SKCodec c = SKCodec.Create(s))
                {
                    if (c == null) throw new InvalidDataException("no es una imagen");
                    if (c.Info.Width != ancho || c.Info.Height != alto) throw new InvalidDataException("mide " + c.Info.Width + "x" + c.Info.Height + " y los datos dicen " + ancho + "x" + alto);
                    byte* p = (byte*)NativeMemory.Alloc((nuint)((long)ancho * alto * 4));
                    SKCodecResult r = c.GetPixels(new SKImageInfo(ancho, alto, SKColorType.Bgra8888, SKAlphaType.Premul), (IntPtr)p);
                    if (r != SKCodecResult.Success) { NativeMemory.Free(p); throw new InvalidDataException("cortada (" + r + ")"); }
                    return p;
                }
            }
        }
    }
}
#endif
