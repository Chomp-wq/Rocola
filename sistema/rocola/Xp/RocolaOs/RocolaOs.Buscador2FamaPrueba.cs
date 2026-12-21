// `rocola-xp --prueba-buscador-fama` (la 59, rend-pantalla-3): la fama del buscador no se rehace a los 15 s si las cuentas no cambiaron, y si
// cambia una cuenta (aunque sea de una cancion ya contada) si. Con un indice chico inventado y una rocola sin armar.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraFamaPrueba() { RocolaOsOrdenes.Si("--prueba-buscador-fama", RocolaOsFamaPrueba); }

        private static int RocolaOsFamaPrueba(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (que, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            B2Indice.Armador arm = new B2Indice.Armador();
            int art = arm.Agrega(0, 0f, true, "loz ejenplos", null, null, null);
            int can = arm.Agrega(2, 0f, true, "la primera", "loz ejenplos", null, null);
            arm.PonDueno(can, art);
            B2Indice ix = arm.Cierra();
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            f.songCounts = new Dictionary<string, int> { { "/m/a.mp3", 1 } };
            f.artistCounts = new Dictionary<string, int> { { "loz ejenplos", 1 } };
            f.rocolaOsB2PorRuta = new Dictionary<string, int> { { "/m/a.mp3", can } };
            f.rocolaOsB2PorArtista = new Dictionary<string, int> { { "loz ejenplos", art } };
            f.rocolaOsB2FamaCuentas = -1;
            long n0 = RocolaOsB2FamaNuevos + RocolaOsB2FamaReusados;
            f.RocolaOsB2Fama(ix, false);
            float antes = ix.Fama[can];
            si("la primera vez se hace (" + antes + ")", RocolaOsB2FamaNuevos + RocolaOsB2FamaReusados == n0 + 1 && antes > 0);
            f.rocolaOsB2FamaMs -= 16000;
            f.RocolaOsB2Fama(ix, false);
            si("a los 16 s sin cambios no se rehace", RocolaOsB2FamaNuevos + RocolaOsB2FamaReusados == n0 + 1 && ix.Fama[can] == antes);
            f.songCounts["/m/a.mp3"] = 5;
            f.rocolaOsB2FamaMs -= 16000;
            f.RocolaOsB2Fama(ix, false);
            si("con una cancion ya contada que sube, se rehace (" + ix.Fama[can] + ")", RocolaOsB2FamaNuevos + RocolaOsB2FamaReusados == n0 + 2 && ix.Fama[can] > antes);
            // cuanto tarda lo que ya no le toca a la primera tecla, con un indice del tamano del de casa (126 000 cosas); solo informa
            arm = new B2Indice.Armador();
            for (int i = 0; i < 9000; i++) { int ar = arm.Agrega(0, 0f, true, "artista " + i, null, null, null); for (int j = 0; j < 13; j++) arm.PonDueno(arm.Agrega(2, 0f, true, "cancion " + i + " " + j, "artista " + i, null, null), ar); }
            ix = arm.Cierra();
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            ix.ArmaSuyas(); int[] marca = new int[ix.N];
            double suyas = sw.Elapsed.TotalMilliseconds; f.rocolaOsB2FamaCuentas = -1; sw.Restart();
            f.RocolaOsB2Fama(ix, false);
            Console.WriteLine("      " + ix.N + " cosas: las canciones de cada artista " + suyas.ToString("0.0") + " ms, la fama " + sw.Elapsed.TotalMilliseconds.ToString("0.0") + " ms (" + marca.Length + ")");
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
