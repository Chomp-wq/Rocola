// `ROCOLA_OS=1 ROCOLA_DATOS=$(mktemp -d) ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-forma-medida` (como las demas de la medida; la 55, B6,
// 14-12-2026; RocolaOs.FormaMedida.cs): que la forma que cuenta la medida de paso sea EXACTAMENTE
// la que leen las copias (RocolaOsFormaDe), leida en trozos de cualquier tamano y por la medida de verdad (un WAV de 48 kHz y otro de 44,1 kHz en
// una carpeta temporal propia, que se borra al acabar); que la medida salga igual con la cuenta puesta; cuando no vale (sin llegar al final, un
// solo canal, mas de 2 h y media); la forma dejada (con su sello, una sola vez, a lo mas 256); y que decide cada cancion de las copias (la que
// dejo la medida, esperar si no tiene medida, o leerla como antes). Que de verdad se lean menos canciones solo se ve en el A4 (el «vivo» de las
// copias: forma_de_la_medida, forma_leida y esperan_medida).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsFormaMedidaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-forma-medida", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-forma-medida-" + Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(dir); Cuenta(); NoVale(); Larga(); PorLaMedida(dir); Dejadas(); Decide(); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // una senal estereo inventada (semilla fija): volumen que cambia cada 0,3 s, un silencio de 2 s y un trozo muy fuerte (el tope de +20 dB)
        private static float[] Senal(int tasa, double segundos, bool fuerte)
        {
            int n = (int)(tasa * segundos);
            float[] x = new float[2 * n];
            Random rnd = new Random(55);
            double amp = 0.3;
            for (int i = 0; i < n; i++)
            {
                if (i % (int)(0.3 * tasa) == 0) amp = 0.02 + 0.85 * rnd.NextDouble();
                double t = i / (double)tasa;
                double v = t >= 4.0 && t < 6.0 ? 0.0 : amp * Math.Sin(2 * Math.PI * 440 * t);
                if (fuerte && t >= 8.0 && t < 9.0) v = 12.0 * Math.Sign(Math.Sin(2 * Math.PI * 100 * t));
                x[2 * i] = (float)v; x[2 * i + 1] = v == 0.0 ? 0f : (float)(0.7 * v + 0.05 * (rnd.NextDouble() - 0.5));   // (el silencio, en los dos)
            }
            return x;
        }
        // LA DE LAS COPIAS, copiada tal cual de RocolaOsFormaDe (en trozos de 8192, sobre un arreglo)
        private static short[] ComoLasCopias(float[] todo, int tasa)
        {
            long porTramo = (long)Math.Round(RocolaOsCopias.TramoSeg * tasa);
            List<short> l = new List<short>(1024);
            double e = 0; long n = 0;
            for (int p = 0; p < todo.Length; p += Form1.RocolaOsMideBloque)
            {
                int k = Math.Min(Form1.RocolaOsMideBloque, todo.Length - p);
                for (int i = p; i + 1 < p + k; i += 2)
                {
                    double x = todo[i], y = todo[i + 1]; e += x * x + y * y;
                    if (++n == porTramo) { l.Add(Form1.Decimas(e, n)); e = 0; n = 0; }
                }
                if (l.Count > 20000) break;
            }
            if (n > porTramo / 2) l.Add(Form1.Decimas(e, n));
            return l.ToArray();
        }
        // la cuenta de la medida, en trozos de tamanos que cambian (impares, de uno, grandes)
        private static short[] EnTrozos(float[] todo, int tasa, int canales, bool fin, int semilla)
        {
            RocolaOsFormaCuenta c = new RocolaOsFormaCuenta(tasa, canales);
            Random rnd = new Random(semilla);
            int[] tam = { 1, 3, 7, 8192, 4095, 1, 2, 9999, 333, 1 };
            int p = 0, j = 0;
            while (p < todo.Length)
            {
                int k = Math.Min(todo.Length - p, tam[j++ % tam.Length] + (rnd.Next(4) == 0 ? rnd.Next(5000) : 0));
                float[] b = new float[k + 6];   // (con algo antes: el desplazamiento tambien cuenta)
                Array.Copy(todo, p, b, 3, k);
                c.Procesa(b, 3, k);
                p += k;
            }
            if (fin) c.Fin = true;
            return c.Forma();
        }

        private static void Cuenta()
        {
            Console.WriteLine("== la cuenta da lo mismo que las copias");
            foreach (int tasa in new[] { 44100, 48000, 22050, 8000 })
            {
                float[] x = Senal(tasa, 11.3, true);
                short[] copias = ComoLasCopias(x, tasa), medida = EnTrozos(x, tasa, 2, true, tasa);
                Si("a " + tasa + " Hz, en trozos de todos los tamanos: los mismos " + copias.Length + " tramos, numero por numero", medida != null && copias.SequenceEqual(medida));
                if (tasa == 44100)
                {
                    Si("el silencio da -999 y lo muy fuerte el tope de +20 dB", copias.Contains((short)-999) && copias.Contains((short)200));
                    Si("el ultimo medio tramo cuenta si pasa de la mitad (11,3 s: 23 tramos)", copias.Length == 23);
                }
            }
        }

        private static void NoVale()
        {
            Console.WriteLine("== cuando no vale (las copias la leen como antes)");
            float[] x = Senal(44100, 3.0, false);
            Si("sin llegar al final del archivo: ninguna", EnTrozos(x, 44100, 2, false, 1) == null);
            Si("un solo canal: ninguna", EnTrozos(x, 44100, 1, true, 1) == null);
            Si("a menos de 8 kHz: ninguna", EnTrozos(x, 7999, 2, true, 1) == null);
            RocolaOsFormaCuenta c = new RocolaOsFormaCuenta(44100, 2);
            c.Procesa(x, 0, x.Length); c.Rompe(); c.Fin = true;
            Si("si la lectura salto a otro punto: ninguna", c.Forma() == null);
        }

        private static void Larga()
        {
            Console.WriteLine("== mas de 2 h y media");
            const int tasa = 8000;   // (un tramo: 4000 pares)
            float[] tramo = new float[8000];
            for (int i = 0; i < tramo.Length; i++) tramo[i] = 0.25f;
            RocolaOsFormaCuenta c = new RocolaOsFormaCuenta(tasa, 2);
            for (int i = 0; i < 20000; i++) c.Procesa(tramo, 0, tramo.Length);
            c.Procesa(tramo, 0, 4002);   // (2001 pares: pasa de la mitad)
            c.Fin = true;
            short[] f = c.Forma();
            Si("20 000 tramos y medio: los 20 001, como las copias", f != null && f.Length == 20001);
            c = new RocolaOsFormaCuenta(tasa, 2);
            for (int i = 0; i < 20001; i++) c.Procesa(tramo, 0, tramo.Length);
            c.Fin = true;
            Si("20 001 tramos o mas: ninguna (las copias la leen como antes y cortan donde siempre)", c.Forma() == null);
        }

        private static void EscribeWav(string ruta, float[] x, int tasa)
        {
            using (WaveFileWriter w = new WaveFileWriter(ruta, WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2))) w.WriteSamples(x, 0, x.Length);
        }
        private static void PorLaMedida(string dir)
        {
            Console.WriteLine("== por la medida de verdad");
            foreach (int tasa in new[] { 48000, 44100 })
            {
                string wav = Path.Combine(dir, "cancion-" + tasa + ".wav");
                EscribeWav(wav, Senal(tasa, 12.4, false), tasa);
                short[] copias = Form1.RocolaOsFormaDe(wav, null), forma, sin;
                RocolaOsMedidaNueva m1 = Form1.RocolaOsUnaPasada(wav, 'A', 0, null, true, null, null, new RocolaOsMedidaCruda(), true, out forma);
                RocolaOsMedidaNueva m2 = Form1.RocolaOsUnaPasada(wav, 'A', 0, null, true, null, null, new RocolaOsMedidaCruda(), false, out sin);
                Si("a " + tasa + " Hz: las copias la leen (" + (copias != null ? copias.Length : 0) + " tramos)", copias != null && copias.Length == 25);
                Si("a " + tasa + " Hz: la medida dejo la misma forma, numero por numero (antes de convertir a 44,1 kHz)", forma != null && copias != null && copias.SequenceEqual(forma));
                Si("a " + tasa + " Hz: sin pedirla, ninguna", sin == null);
                Si("a " + tasa + " Hz: la medida sale igual con la cuenta puesta", m1 != null && m2 != null && m1.Lufs == m2.Lufs && m1.TpDb == m2.TpDb && m1.Segundos == m2.Segundos && m1.Tasa == m2.Tasa);
            }
        }

        private static void Dejadas()
        {
            Console.WriteLine("== la forma dejada");
            short[] f = { 1, 2, 3 };
            long tomadas0 = RocolaOsCopias.FormasTomadas;
            RocolaOsCopias.DejaForma("/m/una.mp3", 10, 20, 30, f);
            Si("con el mismo sello se toma", ReferenceEquals(RocolaOsCopias.TomaForma("/m/una.mp3", 10, 20, 30), f) && RocolaOsCopias.FormasTomadas == tomadas0 + 1);
            Si("una sola vez", RocolaOsCopias.TomaForma("/m/una.mp3", 10, 20, 30) == null);
            RocolaOsCopias.DejaForma("/m/una.mp3", 10, 20, 30, f);
            Si("si el archivo cambio no vale (y se quita)", RocolaOsCopias.TomaForma("/m/una.mp3", 10, 20, 31) == null && RocolaOsCopias.Dejadas == 0);
            for (int i = 0; i < RocolaOsCopias.DejadasMax + 5; i++) RocolaOsCopias.DejaForma("/m/c" + i + ".mp3", 1, 1, 1, f);
            Si("a lo mas " + RocolaOsCopias.DejadasMax + " esperando (si nadie las recoge no se acumulan)", RocolaOsCopias.Dejadas == RocolaOsCopias.DejadasMax);
            short[] g = { 9 };
            RocolaOsCopias.DejaForma("/m/c0.mp3", 1, 1, 1, g);
            Si("la de una que ya estaba se cambia por la nueva", ReferenceEquals(RocolaOsCopias.TomaForma("/m/c0.mp3", 1, 1, 1), g));
            for (int i = 0; i < RocolaOsCopias.DejadasMax + 5; i++) RocolaOsCopias.TomaForma("/m/c" + i + ".mp3", 1, 1, 1);
            Si("y se vacia", RocolaOsCopias.Dejadas == 0);
        }

        private static void Decide()
        {
            Console.WriteLine("== que hacen las copias con cada una");
            Func<string, char, RocolaOsMedidaNueva> valida0 = RocolaOsCopias.ValidaFn;
            Func<string, Func<bool>, short[]> lee0 = RocolaOsCopias.LeeFormaFn;
            List<string> leidas = new List<string>();
            short[] leida = { 7, 7 };
            try
            {
                RocolaOsCopias.ValidaFn = (r, c) => (r == "/m/b.mp3" && c == 'B') || r == "/m/d.mp3" ? new RocolaOsMedidaNueva() : null;
                RocolaOsCopias.LeeFormaFn = (r, c) => { leidas.Add(r); return leida; };
                RocolaOsCopias.Rec a = new RocolaOsCopias.Rec { Ruta = "/m/a.mp3", Largo = 1, Creada = 2, Escrita = 3 };
                RocolaOsCopias.Rec b = new RocolaOsCopias.Rec { Ruta = "/m/b.mp3", Largo = 1, Creada = 2, Escrita = 3 };
                RocolaOsCopias.Rec d = new RocolaOsCopias.Rec { Ruta = "/m/d.mp3", Largo = 1, Creada = 2, Escrita = 3 };
                bool espera, leyo;
                short[] f = RocolaOsCopias.FormaPara(a, true, out espera, out leyo);
                Si("sin medida en ninguna cadena: espera, sin leer nada", f == null && espera && !leyo && leidas.Count == 0);
                short[] dejada = { 4, 5, 6 };
                RocolaOsCopias.DejaForma(a.Ruta, 1, 2, 3, dejada);
                f = RocolaOsCopias.FormaPara(a, true, out espera, out leyo);
                Si("con la que dejo su medida: esa, sin leer nada", ReferenceEquals(f, dejada) && !espera && !leyo && leidas.Count == 0);
                f = RocolaOsCopias.FormaPara(b, true, out espera, out leyo);
                Si("con medida solo de la otra cadena y sin forma dejada: la lee como antes", ReferenceEquals(f, leida) && !espera && leyo && leidas.Count == 1 && leidas[0] == b.Ruta);
                RocolaOsCopias.DejaForma(d.Ruta, 1, 2, 99, dejada);
                f = RocolaOsCopias.FormaPara(d, true, out espera, out leyo);
                Si("con una forma dejada de cuando el archivo era otro: la lee como antes (y la dejada se quita)", ReferenceEquals(f, leida) && leyo && leidas.Count == 2 && RocolaOsCopias.Dejadas == 0);
                f = RocolaOsCopias.FormaPara(a, false, out espera, out leyo);
                Si("cuando ya llego su medida y no dejo forma (una medida en vivo): la lee como antes", ReferenceEquals(f, leida) && !espera && leyo && leidas.Count == 3);
            }
            finally { RocolaOsCopias.ValidaFn = valida0; RocolaOsCopias.LeeFormaFn = lee0; }
        }
    }
}
