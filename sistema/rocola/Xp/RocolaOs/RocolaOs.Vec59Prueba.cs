// `rocola-xp --prueba-vec59 [ARCHIVO.mp3...]` (la 59): la FFT de dos etapas juntas y el lector de huecos rapido dan lo mismo, byte a byte,
// que los de antes. La FFT, contra HaceViejo (todos los largos, con ceros con signo, desnormales, numeros enormes e infinitos) y la del billar
// con la llave puesta y quitada. El lector, cuadro a cuadro contra si mismo con DeAntes, con cuadros inventados de las tres versiones de MPEG
// (de ruido, casi vacios, casi llenos y rotos) y con los MP3 que se le den. Dice tambien lo que tarda cada uno.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsVec59Prueba
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-vec59", Corre); }

        private static int bien, mal;
        private static void Di(bool ok, string que) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "  BIEN " : "  MAL  ") + que); }

        internal static int Corre(string[] a)
        {
            bien = 0; mal = 0;
            Fft();
            FftBillar();
            Inventados();
            foreach (string r in a) if (File.Exists(r)) Archivo(r);
            Console.WriteLine("vec59: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ---------- la FFT ----------
        private static readonly double[] Raros = { 0.0, -0.0, 1.0, -1.0, double.Epsilon, -double.Epsilon, 2.2250738585072014E-308, 1e300, -1e300, 1e-300, double.PositiveInfinity, double.NegativeInfinity };
        private static void Llena(Random az, double[] x, int clase)
        {
            for (int i = 0; i < x.Length; i++)
                x[i] = clase == 0 ? az.NextDouble() * 2 - 1
                     : clase == 1 ? (az.NextDouble() * 2 - 1) * Math.Pow(10, az.Next(-320, 300))
                     : clase == 2 ? (az.Next(8) == 0 ? Raros[az.Next(Raros.Length - 2)] : az.NextDouble() - 0.5)
                     : clase == 3 ? (az.Next(2) == 0 ? 0.0 : -0.0)
                     : (az.Next(400) == 0 ? Raros[az.Next(Raros.Length)] : az.NextDouble() - 0.5);
        }
        // los mismos bits (un NaN vale por otro NaN: cual de los dos operandos deja su marca no lo dice la norma)
        private static bool Igual(double[] a, double[] b)
        {
            for (int i = 0; i < a.Length; i++)
                if (BitConverter.DoubleToInt64Bits(a[i]) != BitConverter.DoubleToInt64Bits(b[i]) && !(double.IsNaN(a[i]) && double.IsNaN(b[i]))) return false;
            return true;
        }
        private static void Fft()
        {
            Random az = new Random(59);
            int casos = 0, distintos = 0;
            for (int n = 2; n <= 65536; n <<= 1)
                for (int v = 0; v < (n <= 1024 ? 200 : 20); v++)
                {
                    double[] r = new double[n], m = new double[n];
                    Llena(az, r, v % 5); Llena(az, m, v % 5);
                    double[] r2 = (double[])r.Clone(), m2 = (double[])m.Clone();
                    bool inv = (v & 1) != 0;
                    RocolaOsFft.Hace(r, m, inv); RocolaOsFft.HaceViejo(r2, m2, inv);
                    casos++; if (!Igual(r, r2) || !Igual(m, m2)) distintos++;
                }
            Di(distintos == 0, "FFT de la medida: " + casos + " casos de 2 a 65536 puntos, " + distintos + " distintos de la de antes");
        }
        private static void FftBillar()
        {
            Random az = new Random(590);
            int casos = 0, distintos = 0;
            double antes = 0, nuevo = 0;
            for (int h = 8; h <= 8192; h <<= 1)
            {
                RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(2 * h);
                for (int v = 0; v < 60; v++)
                {
                    double[] r = new double[h], m = new double[h];
                    Llena(az, r, v % 5); Llena(az, m, v % 5);
                    double[] r2 = (double[])r.Clone(), m2 = (double[])m.Clone();
                    bool inv = (v & 1) != 0;
                    f.ComplejaSinEscala(r, m, inv);
                    RocolaOsFftVectores.UnaEnUna = true; f.ComplejaSinEscala(r2, m2, inv); RocolaOsFftVectores.UnaEnUna = false;
                    casos++; if (!Igual(r, r2) || !Igual(m, m2)) distintos++;
                }
            }
            Di(distintos == 0, "FFT del billar: " + casos + " casos de 8 a 8192 puntos, " + distintos + " distintos de etapa por etapa");
            // (la 67) ida y vuelta con la entrada real: barajando con las dos primeras etapas, contra barajar y despues etapa por etapa
            casos = 0; distintos = 0;
            for (int h = 8; h <= 8192; h <<= 1)
            {
                RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(2 * h);
                for (int v = 0; v < 60; v++)
                {
                    double[] en = new double[2 * h], r = new double[h + 1], m = new double[h + 1], r2 = new double[h + 1], m2 = new double[h + 1];
                    double[] sa = new double[2 * h], sa2 = new double[2 * h];
                    Llena(az, en, v % 5);
                    f.Adelante(en, 0, r, m);
                    RocolaOsFftVectores.UnaEnUna = true; f.Adelante(en, 0, r2, m2); RocolaOsFftVectores.UnaEnUna = false;
                    casos++; if (!Igual(r, r2) || !Igual(m, m2)) distintos++;
                    Llena(az, r, v % 5); Llena(az, m, v % 5);
                    f.Atras(r, m, sa, 0);
                    RocolaOsFftVectores.UnaEnUna = true; f.Atras(r, m, sa2, 0); RocolaOsFftVectores.UnaEnUna = false;
                    casos++; if (!Igual(sa, sa2)) distintos++;
                }
            }
            Di(distintos == 0, "FFT del billar, entrada real ida y vuelta: " + casos + " casos, " + distintos + " distintos de etapa por etapa");
            RocolaOsBillar2Fft g = new RocolaOsBillar2Fft(8192);
            double[] a = new double[4096], b = new double[4096], x = new double[4096], y = new double[4096];
            Llena(az, a, 0); Llena(az, b, 0);
            for (int v = 0; v < 6; v++)
                for (int q = 0; q < 2; q++)
                {
                    RocolaOsFftVectores.UnaEnUna = q == 0;
                    Stopwatch sw = Stopwatch.StartNew();
                    for (int i = 0; i < 2000; i++) { if ((i & 31) == 0) { Array.Copy(a, x, 4096); Array.Copy(b, y, 4096); } g.ComplejaSinEscala(x, y, (i & 1) != 0); }
                    double us = sw.Elapsed.TotalMilliseconds / 2.0;
                    if (q == 0) antes = v == 0 ? us : Math.Min(antes, us); else nuevo = v == 0 ? us : Math.Min(nuevo, us);
                }
            RocolaOsFftVectores.UnaEnUna = false;
            Console.WriteLine("  FFT de 4096: etapa por etapa " + antes.ToString("0.0") + " us, de dos en dos " + nuevo.ToString("0.0") + " us");
        }

        // ---------- el lector de huecos ----------
        private sealed class Par
        {
            internal readonly RocolaOsHuecosMp3 Nuevo = new RocolaOsHuecosMp3(7) { ConLsf = true }, Antes = new RocolaOsHuecosMp3(7) { ConLsf = true, DeAntes = true };
            private readonly float[] sn = new float[2304], sa = new float[2304];
            internal long Cuadros, Distintos, TicksNuevo, TicksAntes;
            internal void Cuadro(byte[] b, int largo, bool sintesis)
            {
                long t0 = Stopwatch.GetTimestamp();
                int x = Nuevo.Cuadro(b, largo, sintesis ? sn : null, sintesis);
                long t1 = Stopwatch.GetTimestamp();
                int y = Antes.Cuadro(b, largo, sintesis ? sa : null, sintesis);
                TicksAntes += Stopwatch.GetTimestamp() - t1; TicksNuevo += t1 - t0;
                bool igual = x == y && Nuevo.Error == Antes.Error && Nuevo.Huecos == Antes.Huecos && Nuevo.Candidatas == Antes.Candidatas && Nuevo.Rellenos == Antes.Rellenos
                    && Nuevo.SaltadasTonales == Antes.SaltadasTonales && Nuevo.SuavizadasParpadeo == Antes.SuavizadasParpadeo && Nuevo.RellenosIntensidad == Antes.RellenosIntensidad
                    && Nuevo.GranulosLargos == Antes.GranulosLargos && Nuevo.GranulosCortos == Antes.GranulosCortos && Nuevo.SaltosUltima == Antes.SaltosUltima
                    && BitConverter.DoubleToInt64Bits(Nuevo.EnergiaAltos) == BitConverter.DoubleToInt64Bits(Antes.EnergiaAltos)
                    && BitConverter.DoubleToInt64Bits(Nuevo.EnergiaRelleno) == BitConverter.DoubleToInt64Bits(Antes.EnergiaRelleno);
                if (sintesis) for (int i = 0; i < 2304; i++) igual &= BitConverter.SingleToInt32Bits(sn[i]) == BitConverter.SingleToInt32Bits(sa[i]);
                for (int i = 0; i < Nuevo.HistUltima.Length; i++) igual &= Nuevo.HistUltima[i] == Antes.HistUltima[i];
                Cuadros++; if (!igual) Distintos++;
            }
            internal void Di_(string que)
            {
                double f = 1000.0 / Stopwatch.Frequency;
                Di(Distintos == 0, que + ": " + Cuadros + " cuadros, " + Distintos + " distintos (" + Nuevo.CuadrosMalos + " malos, " + Nuevo.Huecos + " huecos)");
                Console.WriteLine("       antes " + (TicksAntes * f).ToString("0.0") + " ms, ahora " + (TicksNuevo * f).ToString("0.0") + " ms");
            }
        }
        private static readonly int[] Kb1 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 }, Kb2 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160 }, Hz = { 44100, 48000, 32000 };
        private static void Inventados()
        {
            Random az = new Random(5959);
            Par p = new Par();
            byte[] b = new byte[4096];
            for (int tanda = 0; tanda < 600; tanda++)
            {
                // una tanda de cuadros seguidos de la misma clase (para que el deposito y la memoria entre granulos sirvan)
                int v = az.Next(3) == 0 ? (az.Next(2) == 0 ? 2 : 0) : 3, t = az.Next(3), modo = az.Next(4), clase = az.Next(4), crc = az.Next(2), k = 1 + az.Next(14);
                for (int c = 0; c < 20; c++)
                {
                    int ext = az.Next(4), pad = az.Next(2);
                    int largo = (v == 3 ? 144000 * Kb1[k] : 72000 * Kb2[k]) / (Hz[t] >> (v == 3 ? 0 : v == 2 ? 1 : 2)) + pad;
                    for (int i = 0; i < largo; i++)
                    {
                        int q = az.Next(256);
                        b[i] = (byte)(clase == 0 ? q : clase == 1 ? q & az.Next(256) & az.Next(256) : clase == 2 ? q | az.Next(256) : q & az.Next(256));
                    }
                    b[0] = 0xFF; b[1] = (byte)(0xE0 | (v << 3) | 2 | crc); b[2] = (byte)((k << 4) | (t << 2) | (pad << 1)); b[3] = (byte)((modo << 6) | (ext << 4));
                    if (clase == 3 && largo > 10) b[4 + (crc == 0 ? 2 : 0)] = 0;   // (sin pedir del deposito: se lee mas veces)
                    p.Cuadro(b, az.Next(50) == 0 ? az.Next(largo) : largo, c % 3 != 0);
                }
            }
            p.Di_("cuadros inventados");
        }
        private static void Archivo(string ruta)
        {
            foreach (bool sintesis in new[] { false, true })
            {
                Par p = new Par();
                try
                {
                    using (Mp3FileReader r = new Mp3FileReader(ruta))
                    {
                        Mp3Frame f;
                        while ((f = r.ReadNextFrame()) != null) p.Cuadro(f.RawData, f.FrameLength, sintesis);
                    }
                }
                catch (Exception ex) { Console.WriteLine("       " + Path.GetFileName(ruta) + ": el lector de XP no lo abre (" + ex.GetType().Name + ")"); return; }
                p.Di_(Path.GetFileName(ruta) + (sintesis ? " con relleno" : " midiendo"));
            }
        }
    }
}
