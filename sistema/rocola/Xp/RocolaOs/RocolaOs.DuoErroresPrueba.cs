// --prueba-tapa-vencida: una portada que fallo se vuelve a intentar de verdad a los 10 minutos (con hilos: la hace el suyo).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsDuoErroresPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-tapa-vencida", Tapa); }

        private static int Tapa(string[] a)
        {
            int bien = 0, mal = 0; Action<bool, string> Si = (si, que) => { if (si) bien++; else mal++; Console.WriteLine((si ? "BIEN  " : "MAL   ") + que); };
            string dir = Path.Combine(Path.GetTempPath(), "rocola-tapa-" + Environment.ProcessId); Directory.CreateDirectory(dir);
            try
            {
                string ruta = Path.Combine(dir, "folder.jpg"), id = RocolaOsTelefonoTapas.Apunta(ruta, null);
                Dictionary<string, string> q = new Dictionary<string, string> { { "id", id } };
                Si(RocolaOsTelefonoTapas.Ruta(q).Codigo == 404, "la portada que no esta: «no»");
                using (SKBitmap b = new SKBitmap(200, 200)) { b.Erase(new SKColor(90, 60, 200)); using (SKData d = SKImage.FromBitmap(b).Encode(SKEncodedImageFormat.Jpeg, 80)) File.WriteAllBytes(ruta, d.ToArray()); }
                Si(RocolaOsTelefonoTapas.Ruta(q).Codigo == 404, "ya esta, pero fallo hace poco: aun no se intenta");
                RocolaOsTelefonoTapas.PruebaEnvejece(601000);
                RocolaOsIdeasRespuesta r = RocolaOsTelefonoTapas.Ruta(q);
                Si(r.Codigo == 200 && r.Cuerpo != null && r.Cuerpo.Length > 100, "a los 10 minutos, la primera vez que se pide ya sale (" + r.Codigo + ")");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("--prueba-tapa-vencida: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
