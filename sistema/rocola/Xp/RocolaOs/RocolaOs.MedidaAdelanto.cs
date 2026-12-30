// ROCOLA OS (la 67, segunda vuelta): EL DESCOMPRESOR POR ADELANTADO EN LA MEDIDA RAPIDA («Preparando cancion…»).
// La medida rapida ya iba en dos hilos: uno abre, decodifica y pasa la cadena (~78 % del trabajo) y el otro mide (~22 %): el primero marcaba la espera. Aqui el segundo,
// cuando no tiene nada que medir, decodifica los trozos que siguen. Es un anillo de trozos en orden: el que llega a un hueco vacio lo llena (Uno), siempre bajo el
// mismo cerrojo y siempre el que sigue, asi que la cadena recibe LAS MISMAS MUESTRAS EN EL MISMO ORDEN que leyendo directo; si el adelanto no alcanza, la cadena
// decodifica ella misma, como antes. Lo medido es lo mismo, bit a bit (--prueba-medida-rapida hilos).
using System;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal sealed class RocolaOsMedidaAdelanto : ILeeArreglo   // (ISampleProvider, y la lectura directa sobre el arreglo)
    {
        internal static bool Puesto = Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_ADELANTO") != "0";
        internal const int Huecos = 16, Trozo = 8192;
        internal static long DelMedidor, DeLaCadena;   // (pruebas) cuantos trozos decodifico cada hilo
        private readonly ISampleProvider src;
        private readonly float[][] b = new float[Huecos][];
        private readonly int[] n = new int[Huecos];
        private readonly object decodifica = new object();
        private long escritos, leidos; private int dentro;   // (escritos: solo bajo el cerrojo; leidos y dentro: solo el que lee)
        private volatile bool acabo; private Exception fallo;
        internal RocolaOsMedidaAdelanto(ISampleProvider s) { src = s; for (int i = 0; i < Huecos; i++) b[i] = new float[Trozo]; }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        // decodifica el trozo que sigue, si hay hueco: true si lo hizo
        internal bool Uno() { if (Trata(false)) { Interlocked.Increment(ref DelMedidor); return true; } return false; }
        private bool Trata(bool espera)
        {
            if (acabo || Volatile.Read(ref escritos) - Volatile.Read(ref leidos) >= Huecos) return false;
            if (espera) Monitor.Enter(decodifica); else if (!Monitor.TryEnter(decodifica)) return false;
            try
            {
                long e = escritos;
                if (acabo || e - Volatile.Read(ref leidos) >= Huecos) return false;
                if (espera && e > Volatile.Read(ref leidos)) return false;   // (mientras se esperaba el cerrojo, el otro ya lo dejo hecho)
                float[] d = b[e % Huecos]; int hay = 0; bool fin = false;
                try { while (hay < Trozo) { int k = src.Read(d, hay, Trozo - hay); if (k <= 0) { fin = true; break; } hay += k; } }
                catch (Exception ex) { fallo = ex; fin = true; }
                n[e % Huecos] = hay;
                if (hay > 0) Volatile.Write(ref escritos, e + 1);
                if (fin) acabo = true;   // (siempre DESPUES de publicar el ultimo trozo: el que lee mira primero 'acabo' y luego 'escritos')
                return hay > 0;
            }
            finally { Monitor.Exit(decodifica); }
        }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }
        public int Read(float[] buffer, int offset, int count)
        {
            int hechos = 0;
            while (hechos < count)
            {
                long l = leidos;
                if (Volatile.Read(ref escritos) == l)
                {
                    if (acabo && Volatile.Read(ref escritos) == l) { if (fallo != null && hechos == 0) { Exception f = fallo; fallo = null; throw f; } break; }
                    if (Trata(true)) Interlocked.Increment(ref DeLaCadena);
                    continue;
                }
                int i = (int)(l % Huecos), k = Math.Min(n[i] - dentro, count - hechos);
                Array.Copy(b[i], dentro, buffer, offset + hechos, k);
                dentro += k; hechos += k;
                if (dentro == n[i]) { dentro = 0; Volatile.Write(ref leidos, l + 1); }
            }
            return hechos;
        }
    }
}
