// Solo pruebas: rocola-xp --prueba-son67 igual
// Lo de la 67 en el sonido contra el camino de antes, con senales al azar (ruido, no numeros, infinitos, desnormales, -0, silencios, cuadradas pasadas de 1, golpes),
// lecturas y desplazamientos al azar, a 44,1 y 48 kHz: las tecnicas 1, 4 y 5 y la sonoridad de dos en dos, la lectura sin el puente, el medidor de solo pico, y que
// pico_real suelta lo que ya no hace falta. Todo bit a bit.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraSon67Prueba() { RocolaOsOrdenes.ConHilos("--prueba-son67", RocolaOsSon67Prueba.Corre); }

        private static class RocolaOsSon67Prueba
        {
            private sealed class DeMemoria : ISampleProvider
            {
                private readonly float[] d; private int p;
                internal DeMemoria(float[] x, int tasa) { d = x; WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2); }
                public WaveFormat WaveFormat { get; }
                public int Read(Span<float> s) { int n = Math.Min(s.Length, d.Length - p); d.AsSpan(p, n).CopyTo(s); p += n; return n; }
            }
            // esconde que la pieza sabe leer sobre un arreglo: quien la lee va por el puente, como antes
            private sealed class PorElPuente : ISampleProvider
            {
                private readonly ISampleProvider s;
                internal PorElPuente(ISampleProvider x) { s = x; }
                public WaveFormat WaveFormat { get { return s.WaveFormat; } }
                public int Read(Span<float> d) { return s.Read(d); }
            }

            private static float[] Senal(int cual, int cuadros, Random az)
            {
                float[] x = new float[2 * cuadros]; int corte = cuadros / 4, vuelve = 3 * cuadros / 4;
                float[] raros = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.Epsilon, -float.Epsilon, -0f, 0f, 1e-39f, 3f, -3f };
                for (int i = 0; i < cuadros; i++)
                {
                    float l = (float)(az.NextDouble() * 1.6 - 0.8), r = (float)(az.NextDouble() * 1.6 - 0.8);
                    if (cual == 1) r = l;
                    if (cual == 2 && i >= corte && i < vuelve) { l = 0f; r = 0f; }
                    if (cual == 3 && i >= corte) { l = i < vuelve ? -0f : 0f; r = i < vuelve ? 0f : -0f; }
                    if (cual == 4) { l *= 1e-35f; r *= 1e-39f; }
                    if (cual == 5) { l = (i / 37) % 2 == 0 ? 1.7f : -1.7f; r = -l; }
                    if (cual == 6) { l = i % 997 == 0 ? 1f : 0f; r = 0f; }
                    if (cual == 7 && az.Next(301) == 0) l = raros[az.Next(raros.Length)];
                    if (cual == 7 && az.Next(401) == 0) r = raros[az.Next(raros.Length)];
                    x[2 * i] = l; x[2 * i + 1] = r;
                }
                return x;
            }

            // todo el arreglo de salida (lo no escrito tambien: ninguna pieza escribe fuera de lo que devuelve)
            private static float[] Saca(ISampleProvider p, int largo, int semilla)
            {
                Random az = new Random(semilla); float[] o = new float[largo + 12000]; Array.Fill(o, 123f); int q = 0;
                while (q + 6002 < o.Length)
                {
                    int lee = 2 * (1 + az.Next(3000)), hueco = az.Next(3) == 0 ? 2 * az.Next(2) : 0;
                    if (hueco != 0 && q + hueco + lee >= o.Length) hueco = 0;
                    int n = p.Read(o, q + hueco, lee);
                    if (n <= 0) break;
                    q += hueco + n;
                }
                return o;
            }
            private static bool Igual(float[] a, float[] b) { return MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.AsSpan())); }

            private static ISampleProvider Cadena(ISampleProvider e, int grado, bool eses, bool puente)
            {
                Func<ISampleProvider, ISampleProvider> u = p => puente ? new PorElPuente(p) : p;
                RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = "prueba", Tasa = e.WaveFormat.SampleRate, Midiendo = false };
                ISampleProvider x = u(RocolaOsVivoTramo.Envuelve(u(e), r, "zumbido", RocolaOsVivo.HolguraPieza, () => "z", (q, pr) => q));
                x = u(new RocolaOsEqDuenoPieza(x, null, true, new[] { -4, -6, -3, 2, 2, 4, 6, 7, 8, 0 }));
                x = u(new RocolaOsReactivoEq(x, eses));
                x = u(new RocolaOsCurvaVolumen(x, 0));
                x = u(new RocolaOsRadio(x, grado, () => 0.6, -24.0, -1.0));
                x = u(new SalidaNuevaSaludTap(x, new SalidaNueva.SalidaDeCancion(), 200, true));
                RocolaOsGananciaPieza g = new RocolaOsGananciaPieza(x, null, -3);
                return new RocolaOsGolpesTecho(u(g), g.Golpes);
            }

            internal static int Corre(string[] a)
            {
                int mal = 0, van = 0; Random az = new Random(67);
                void Mira(bool bien, string que) { van++; if (!bien) { mal++; Console.WriteLine("MAL  " + que); } }
                for (int v = 0; v < 48; v++)
                {
                    int tasa = v % 3 == 0 ? 48000 : 44100, cual = v % 8, grado = 1 + v % 3; bool eses = v % 2 == 0;
                    float[] x = Senal(cual, 20000 + az.Next(20000), az); string que = ", senal " + cual + ", vuelta " + v;
                    Func<ISampleProvider, ISampleProvider>[] piezas =
                    {
                        e => new RocolaOsRadio(e, grado, () => 0.6, -24.0, -1.0),
                        e => new RocolaOsReactivoEq(e, eses),
                        e => new RocolaOsCurvaVolumen(e, v % 2),
                        e => Cadena(e, grado, eses, false),
                    };
                    for (int p = 0; p < piezas.Length; p++)
                    {
                        float[][] y = new float[2][];
                        for (int m = 0; m < 2; m++) { RocolaOsSonVectores.DeUno = m == 0; y[m] = Saca(piezas[p](new DeMemoria(x, tasa)), x.Length, v); }
                        RocolaOsSonVectores.DeUno = false;
                        Mira(Igual(y[0], y[1]), new[] { "la tecnica 1", "la tecnica 4", "la tecnica 5", "la cadena" }[p] + " de dos en dos" + que);
                    }
                    Mira(Igual(Saca(Cadena(new DeMemoria(x, tasa), grado, eses, true), x.Length, v), Saca(Cadena(new DeMemoria(x, tasa), grado, eses, false), x.Length, v)), "la cadena sin el puente" + que);
                    double[] su = new double[2]; double[] tp = new double[2]; int trozo = 2 * (1 + az.Next(3000));
                    float[] largo = new float[x.Length * 12]; for (int i = 0; i < largo.Length; i += x.Length) x.CopyTo(largo, i);
                    for (int m = 0; m < 2; m++)
                    {
                        RocolaOsSonVectores.DeUno = m == 0;
                        SalidaNuevaSonoridad s = new SalidaNuevaSonoridad(tasa);
                        for (int i = 0; i < largo.Length; i += trozo) s.Procesa(largo, i, Math.Min(trozo, largo.Length - i));
                        su[m] = s.Integrada();
                        RocolaOsSonVectores.DeUno = false;
                        RocolaOsMedidor med = new RocolaOsMedidor(tasa) { SoloPico = m == 1 };
                        for (int i = 0; i < largo.Length; i += trozo) med.Procesa(largo, i, Math.Min(trozo, largo.Length - i));
                        RocolaOsMedidaNueva mn = new RocolaOsMedidaNueva(); med.Cierra(mn); tp[m] = mn.TpDb;
                    }
                    Mira(BitConverter.DoubleToInt64Bits(su[0]) == BitConverter.DoubleToInt64Bits(su[1]), "la sonoridad de salida" + que + ": " + su[0] + " / " + su[1]);
                    Mira(BitConverter.DoubleToInt64Bits(tp[0]) == BitConverter.DoubleToInt64Bits(tp[1]), "el medidor de solo pico" + que + ": " + tp[0] + " / " + tp[1]);
                }
                // pico_real: lo que se suelta
                KeyValuePair<string, string> K(string r, string h) { return new KeyValuePair<string, string>(r, h); }
                Mira(RocolaOsPicoReal.Mirada(new List<KeyValuePair<string, string>> { K("a", "1"), K("b", "1") }, 5), "pico_real: la primera mirada pide");
                Mira(RocolaOsPicoReal.PideMedir("a|1") && RocolaOsPicoReal.PideMedir("b|1") && RocolaOsPicoReal.SigueVigente("a|1"), "pico_real: lo de la cola sigue vigente");
                Mira(!RocolaOsPicoReal.Mirada(new List<KeyValuePair<string, string>> { K("a", "2") }, 5), "pico_real: con las barras moviendose no se pide");
                Mira(!RocolaOsPicoReal.SigueVigente("a|1") && !RocolaOsPicoReal.SigueVigente("b|1"), "pico_real: barras viejas y la que salio de la cola se sueltan");
                Mira(RocolaOsPicoReal.PideMedir("a|1") && RocolaOsPicoReal.PideMedir("b|1"), "pico_real: lo soltado se puede pedir otra vez");
                Mira(RocolaOsPicoReal.Mirada(new List<KeyValuePair<string, string>> { K("a", "2") }, 5) && RocolaOsPicoReal.SigueVigente("a|2"), "pico_real: con las barras quietas se pide");
                Mira(!RocolaOsPicoReal.Mirada(new List<KeyValuePair<string, string>> { K("a", "2") }, 6), "pico_real: tras cambiar un ajuste se espera una mirada");
                Mira(RocolaOsPicoReal.Mirada(new List<KeyValuePair<string, string>> { K("a", "2") }, 6), "pico_real: y en la siguiente se pide");
                Console.WriteLine((mal == 0 ? "BIEN" : "MAL") + "  son67: " + van + " comparaciones, " + mal + " distintas");
                return mal == 0 ? 0 : 1;
            }
        }
    }
}
