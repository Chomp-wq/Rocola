// EL LATIDO PARA EL LANZADOR (7-12-2026, version 53; el dueno: «todo el dia de hoy se estuvo congelado e incluso sin apagarse al presionar el
// boton, estuvo fuera de servicio hoy»). El lanzador de Rocola OS (/usr/bin/rocola) tiene un vigilante de la memoria y de los cuelgues; para
// saber si rocola-xp se quedo atorada necesita algo que avance SOLO mientras el hilo de la pantalla da vueltas a su bucle. Eso es esto:
// PantallaRocola.AlPulso (Nativo/PantallaRocola.cs: cada vuelta del bucle de la rocola, del de una hoja modal y de Bombea, como mucho cada 5 s)
// escribe «PID N» al principio de /run/rocola-latido, con N un numero que sube de uno en uno. Si N no avanza en 90 s con el proceso vivo, el
// lanzador la corta (SIGKILL: como un apagon, conserva creditos y cola) y la vuelve a abrir.
//   - Solo con el lanzador (ROCOLA_LANZADOR=1, lo pone /usr/bin/rocola); y tambien SIN ROCOLA_OS (el arranque seguro tambien se vigila).
//   - Sin pedir memoria cada vez: el archivo se abre una vez y cada latido son 32 bytes escritos ENCIMA, en el mismo sitio (pwrite al
//     principio). El lanzador lo deja escrito con «0» antes de abrirla: asi, aunque /run se llenara, el latido no necesita sitio nuevo.
//   - No es /run/rocola-vivo.txt: ese lo escribe el latido de Rocola OS (RocolaOs.Vida.cs), que no corre sin ROCOLA_OS y se salta mientras
//     algo bombea la pantalla desde dentro de el; este late desde el bucle mismo, en cualquier caso.
//   - Si no se puede escribir, se dice una vez en la salida de errores (rocola.txt) y ya no se intenta: el lanzador, que vio el «0» y nunca un
//     latido, la corta como mucho dos veces seguidas y despues deja de cortarla por eso.
// No toca nada de lo que se pinta ni de lo que suena.
using System;
using System.Globalization;
using System.IO;
using Microsoft.Win32.SafeHandles;

namespace Rocola
{
    internal static class RocolaOsLatido
    {
        internal const string Archivo = "rocola-latido";
        internal const int Largo = 32;   // «PID N», con espacios hasta 31 bytes, y un salto de linea
        private static SafeFileHandle mango;
        private static readonly byte[] linea = new byte[Largo];
        private static readonly byte[] cifras = new byte[20];
        private static int desde;        // donde empieza N (despues de «PID »)
        private static long latidos;
        private static bool roto;
        internal static long Latidos { get { return latidos; } }   // (pruebas)

        // con el lanzador: el bucle de la pantalla late, y el primero ya (antes de la primera vuelta)
        internal static void Pon()
        {
            if (!RocolaOsActualizaMadrugada.ConLanzador) return;
            PantallaRocola.AlPulso = Late;
            Late();
        }

        private static void Late()
        {
            if (roto) return;
            try
            {
                if (mango == null)
                {
                    mango = File.OpenHandle(RocolaOs.Run(Archivo), FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite);
                    for (int i = 0; i < Largo - 1; i++) linea[i] = (byte)' ';
                    linea[Largo - 1] = (byte)'\n';
                    string pid = Environment.ProcessId.ToString(CultureInfo.InvariantCulture);
                    for (int i = 0; i < pid.Length; i++) linea[i] = (byte)pid[i];
                    desde = pid.Length + 1;
                }
                long v = ++latidos; int k = 0;
                do { cifras[k++] = (byte)('0' + (int)(v % 10)); v /= 10; } while (v > 0 && k < cifras.Length);
                int p = desde;
                for (int i = k - 1; i >= 0 && p < Largo - 1; i--) linea[p++] = cifras[i];
                RandomAccess.Write(mango, linea, 0);
            }
            catch (Exception ex)
            {
                roto = true;
                try { Console.Error.WriteLine("[latido] no se pudo escribir " + RocolaOs.Run(Archivo) + ": " + ex.Message + " (el lanzador no sabra si se cuelga)"); } catch { }
            }
        }
    }
}
