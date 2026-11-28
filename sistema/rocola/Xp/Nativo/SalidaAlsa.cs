// LA SALIDA DE SONIDO DE XP EN LINUX (port nativo de XP, 8-11-2026; desde el 28-11-2026 sin camino propio a ALSA).
//
// En XP, la salida con hilo propio (Codigo/SalidaPropia.cs, WaveOutPropio) habla con winmm: abrir, escribir bloques, cuanto sono, vaciar,
// pausar y cerrar, y los errores MMSYSERR. Aqui WaveOutPropio llama a esta clase con esas mismas operaciones, y esta clase se las pasa a la
// SALIDA NUEVA de Rocola OS (CADENA_NUEVA.md §4; RocolaOs/RocolaOs.SalidaNueva*.cs), que tiene la tarjeta siempre abierta, a 44,1 kHz en
// coma flotante, con su volumen, su proteccion y sus respaldos (hw, plughw, la del lanzador, default). «Abrir la tarjeta» es enchufarle una
// fuente: Abre le pide una a RocolaOsAbre (lo pone la salida nueva al arrancar). El camino directo a libasound que habia antes (plughw a la
// frecuencia de cada cancion, abierto y cerrado en cada una) SE BORRO con la cadena de sonido vieja (decision del dueno del 28-11-2026: «elimina
// todo de ellas, que no quede rastro»): si la salida nueva aun no da una fuente, Abre falla como un aparato que no esta (ENODEV) y XP hace lo
// de siempre con un aparato que falta: espera y vuelve a intentar con la misma cancion.
//   - Los errores son ErrorAlsa con el numero de ALSA (un -errno) y la funcion; Form1 decide con ellos lo mismo que XP decidia con los
//     MMSYSERR (Codigo/SalidaSonido.cs, EsFalloDelDispositivo y EsFormatoRechazado).
// La tarjeta (Tarjeta): ROCOLA_ALSA si esta puesta (la pone /usr/bin/rocola con rocola-tarjeta) y si no, la primera salida que no sea HDMI
// (plughw); solo para decir cual es (SalidaSonido.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    // Un error de ALSA: Codigo es lo que devolvio libasound (un -errno; SinAlsa si no esta libasound) y Funcion, la llamada.
    // Formato = la tarjeta no acepto el formato, los canales o la frecuencia (en XP, MMSYSERR WAVERR_BADFORMAT).
    internal sealed class ErrorAlsa : Exception
    {
        internal const int ENOENT = 2, EIO = 5, ENXIO = 6, EAGAIN = 11, ENOMEM = 12, EBUSY = 16, ENODEV = 19, EINVAL = 22, EPIPE = 32,
            ENOSYS = 38, EBADFD = 77, ESTRPIPE = 86;
        internal const int SinAlsa = int.MinValue;   // no esta libasound.so.2 (no hay sonido en el sistema)
        internal readonly int Codigo;
        internal readonly string Funcion;
        internal readonly bool Formato;
        internal ErrorAlsa(int codigo, string funcion, bool formato = false) : base(Texto(codigo) + " llamando a " + funcion)
        { Codigo = codigo; Funcion = funcion; Formato = formato; }
        private static string Texto(int codigo)
        {
            if (codigo == SinAlsa) return "no esta ALSA (libasound.so.2)";
            try { IntPtr t = SalidaAlsa.snd_strerror(codigo); if (t != IntPtr.Zero) return Marshal.PtrToStringUTF8(t) + " (" + codigo + ")"; } catch { }
            return "error " + codigo;
        }
    }

    internal sealed class SalidaAlsa
    {
        [DllImport("libasound.so.2")] internal static extern IntPtr snd_strerror(int error);

        internal readonly int Tasa, CuadrosBufer, CuadrosPeriodo;
        internal readonly string Nombre;

        // LA FUENTE DE LA SALIDA NUEVA: cuanto cabe, escribir, cuanto sono, tirar, pausa y cierre (los errores son los mismos ErrorAlsa)
        internal interface IFuenteRocolaOs
        {
            string Nombre { get; }
            int Libres();
            void Escribe(byte[] datos, int bytes);
            long Sonado();
            long Escritos { get; }
            void Vacia();
            void Pausa(bool si);
            void Cierra();
        }
        internal static Func<WaveFormat, int, int, IFuenteRocolaOs> RocolaOsAbre;
        private readonly IFuenteRocolaOs fuente;
        private SalidaAlsa(IFuenteRocolaOs f, WaveFormat formato, int bufer, int periodo)
        { fuente = f; Nombre = f.Nombre; Tasa = formato.SampleRate; CuadrosBufer = bufer; CuadrosPeriodo = periodo; }

        // Abre «la tarjeta» con ese formato, un periodo de un bloque y un bufer de todos los bloques: una fuente de la salida nueva. Sin ella,
        // ErrorAlsa ENODEV (XP espera al aparato y vuelve a intentar).
        internal static SalidaAlsa Abre(WaveFormat formato, int cuadrosBloque, int bloques)
        {
            Func<WaveFormat, int, int, IFuenteRocolaOs> ros = RocolaOsAbre;
            IFuenteRocolaOs f = ros != null ? ros(formato, cuadrosBloque, bloques) : null;
            if (f == null) throw new ErrorAlsa(-ErrorAlsa.ENODEV, "la salida nueva (aun no da una fuente)");
            return new SalidaAlsa(f, formato, Math.Max(2, cuadrosBloque * Math.Max(2, bloques)), Math.Max(1, cuadrosBloque));
        }

        internal int Libres() { return fuente.Libres(); }
        internal void Escribe(byte[] datos, int bytes) { fuente.Escribe(datos, bytes); }
        internal long Sonado() { return fuente.Sonado(); }
        internal long Escritos { get { return fuente.Escritos; } }
        internal void Vacia() { fuente.Vacia(); }
        internal int Pausa(bool si) { fuente.Pausa(si); return 0; }
        internal void Cierra() { fuente.Cierra(); }

        // LA TARJETA DE LA ROCOLA (la misma eleccion que el motor de Rocola OS, Motor/SalidaAlsa.cs; en XP, WAVE_MAPPER)
        private static string elegida;
        internal static string Tarjeta()
        {
            string e = Environment.GetEnvironmentVariable("ROCOLA_ALSA");
            if (!string.IsNullOrEmpty(e)) return e;
            if (elegida != null) return elegida;
            string mejor = "default";
            try
            {
                List<string> tarjetas = new List<string>(Directory.GetDirectories("/proc/asound", "card*"));
                tarjetas.Sort(CompareNumero);
                foreach (string t in tarjetas)
                {
                    int n; if (!int.TryParse(Path.GetFileName(t).Substring(4), out n)) continue;
                    List<string> pcms = new List<string>(Directory.GetDirectories(t, "pcm*p"));
                    pcms.Sort(CompareNumero);
                    foreach (string p in pcms)
                    {
                        string info = "";
                        try { info = File.ReadAllText(Path.Combine(p, "info")); } catch { }
                        if (info.IndexOf("HDMI", StringComparison.OrdinalIgnoreCase) >= 0 || info.IndexOf("DisplayPort", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        string dev = Path.GetFileName(p); dev = dev.Substring(3, dev.Length - 4);
                        mejor = "plughw:" + n + "," + dev;
                        goto hecho;
                    }
                }
            }
            catch { }
        hecho:
            elegida = mejor;
            return mejor;
        }
        private static int CompareNumero(string a, string b) { return Numero(a).CompareTo(Numero(b)); }
        private static int Numero(string r) { string f = Path.GetFileName(r); int i = 0, n = 0; while (i < f.Length && !char.IsDigit(f[i])) i++; while (i < f.Length && char.IsDigit(f[i])) n = n * 10 + (f[i++] - '0'); return n; }
    }
}