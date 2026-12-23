// ROCOLA OS (30-11-2026, rendimiento): LA HUELLA DE LA CADENA, para comprobar que las mejoras de rendimiento no cambian ni un bit.
// `rocola-xp --prueba-cadena-nueva hashcadena ARCHIVO...` pasa cada archivo por la cadena A de la rocola (entrada, nucleo con los graves al centro,
// ecualizador del dueno con una curva que cambia a media cancion, ganancia) y da el SHA-256 de lo que sale, con dos tamanos de lectura. El mismo
// archivo y el mismo renglon corren con el programa de antes y con el de ahora: tienen que dar la misma huella.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsPruebaRend
        {
            internal static int HashCadena(string[] a)
            {
                // (la 59) la curva cambia a media cancion y su rampa ya no es la de antes (0,05 s): con ROCOLA_PRUEBA_RAMPA_EQ=50 sale la huella de antes
                if (Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_RAMPA_EQ") == "50") RocolaOsEqDuenoPieza.RampaSeg = EcualizadorDueno.RampaSeg;
                for (int i = 1; i < a.Length; i++)
                {
                    foreach (int trozo in new[] { 8192, 3001 })
                    {
                        IAudioSource s = RocolaOsAbreParaMedir(a[i]);
                        RocolaOsReceta r = new RocolaOsReceta { Cadena = 'A', Tasa = s.WaveFormat.SampleRate };
                        ISampleProvider x = r.Anota(new RocolaOsPiezaEntrada(s, null, false));
                        x = RocolaOsNucleo(r, x, r.ZumbidoHz);
                        int[] plano = new int[EcualizadorDueno.Bandas], curva = new int[EcualizadorDueno.Bandas];
                        curva[1] = 12; curva[3] = -8; curva[6] = 14; curva[8] = 10; curva[9] = -12;
                        RocolaOsEqDuenoPieza e = r.Anota(new RocolaOsEqDuenoPieza(x, null, false, plano));
                        long cuenta = 0;
                        e.Pide = delegate () { return cuenta < 150000 ? plano : (cuenta < 600000 ? curva : (cuenta < 900000 ? plano : curva)); };
                        x = r.Anota(new RocolaOsGananciaPieza(e, null, -6));
                        float[] b = new float[trozo];
                        using (SHA256 h = SHA256.Create())
                        {
                            byte[] by = new byte[trozo * 4];
                            int n; long total = 0;
                            while ((n = x.Read(b, 0, b.Length)) > 0)
                            {
                                Buffer.BlockCopy(b, 0, by, 0, n * 4); h.TransformBlock(by, 0, n * 4, null, 0);
                                total += n; cuenta = total;
                            }
                            h.TransformFinalBlock(by, 0, 0);
                            Console.WriteLine("HASHCADENA " + Path.GetFileName(a[i]) + " trozo=" + trozo + " muestras=" + total + " sha=" + BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant());
                        }
                        s.Dispose();
                    }
                }
                return 0;
            }
        }
    }
}
