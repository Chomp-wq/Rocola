// LA PRUEBA DE LOS SALTOS Y LAS MARCAS DEL LECTOR DE MP3 (la 59, rendimiento: el indice en arreglos y la etiqueta solo si hace falta). No hace nada
// en la rocola: `rocola-xp --prueba-mp3-saltos MP3...` escribe por cada archivo su marca de sin huecos y la huella de 200 saltos al azar (con
// semilla); se compara con la de un programa de antes (la salida debe ser la misma, linea por linea). No usa nada nuevo del programa.
using System;
using System.IO;
using System.Security.Cryptography;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsMp3SaltosPrueba
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-mp3-saltos", Corre); }
        private static int Corre(string[] a)
        {
            foreach (string ruta in a) Uno(ruta);
            return 0;
        }
        private static void Uno(string ruta)
        {
            string n = Path.GetFileName(ruta);
            RocolaOsMarcaGapless m; bool hay = RocolaOsGapless.Lee(ruta, out m);
            Console.WriteLine("MARCA " + n + " " + (hay ? 1 : 0) + " " + m.Marca + " retraso=" + m.Retraso + " relleno=" + m.Relleno + " muestras=" + m.Muestras + " cuadros=" + m.Cuadros + " tasa=" + m.Tasa + " por=" + m.PorCuadro + " v=" + m.Version + " crcmalo=" + m.CrcMalo);
            try
            {
                using (Mp3FileReader r = new Mp3FileReader(ruta))
                using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    Random az = new Random(12345);
                    byte[] b = new byte[5000];
                    for (int i = 0; i < 200; i++)
                    {
                        long donde = i == 0 ? 0 : i == 1 ? r.Length : i == 2 ? r.Length - 1000 : (long)(az.NextDouble() * (r.Length + 8000)) - 4000;
                        try
                        {
                            if (i % 7 == 0) r.CurrentTime = TimeSpan.FromSeconds(Math.Max(0, donde) / (double)r.WaveFormat.AverageBytesPerSecond); else r.Position = donde & ~3L;
                            int k = r.Read(b, 0, b.Length);
                            h.AppendData(b, 0, k);
                            h.AppendData(BitConverter.GetBytes(r.Position));
                        }
                        catch (Exception ex) { h.AppendData(System.Text.Encoding.ASCII.GetBytes(ex.GetType().Name)); }
                    }
                    Console.WriteLine("SALTOS " + n + " largo=" + r.Length + " etiqueta_v1=" + (r.Id3v1Tag != null) + " sha=" + Convert.ToHexString(h.GetHashAndReset()));
                }
            }
            catch (Exception ex) { Console.WriteLine("SALTOS " + n + " " + ex.GetType().Name + ": " + ex.Message); }
        }
    }
}
