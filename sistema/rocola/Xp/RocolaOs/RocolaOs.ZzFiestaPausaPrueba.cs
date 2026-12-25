// LA PRUEBA DE PAUSAR Y SEGUIR (modo fiesta): rocola-xp --prueba-fiesta-pausa. La fuente de la salida, muestra por muestra y sin tarjeta; con la rocola
// entera (creditos, Spotify, lo que sale de la tarjeta), Pruebas/RocolaOs/fiesta-pausa/prueba.sh.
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
        internal static void RocolaOsPausaPruebaRegistra() { RocolaOsOrdenes.ConHilos("--prueba-fiesta-pausa", RocolaOsPausaPrueba); }

        private static int RocolaOsPausaPrueba(string[] args)
        {
            int mal = 0;
            Action<string, bool> si = (que, v) => { Console.WriteLine((v ? "BIEN  " : "MAL   ") + que); if (!v) mal++; };
            const int hz = SalidaNuevaCliente.Tasa, bloque = 441, rampa = hz / 4;
            NAudio.Wave.WaveFormat f = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(hz, 2);
            Func<int, float> onda = i => (float)(0.8 * Math.Sin(2 * Math.PI * 100 * i / hz));
            int escrito = 0;
            Action<SalidaNuevaCliente> llena = c =>
            {
                while (c.Libres() >= bloque)
                {
                    byte[] b = new byte[bloque * 8];
                    for (int i = 0; i < bloque; i++) { byte[] m = BitConverter.GetBytes(onda(escrito + i)); Buffer.BlockCopy(m, 0, b, i * 8, 4); Buffer.BlockCopy(m, 0, b, i * 8 + 4, 4); }
                    c.Escribe(b, b.Length); escrito += bloque;
                }
            };
            long tarjeta = 0;
            Func<SalidaNuevaCliente, List<float>, int, int> toma = (c, sale, veces) =>
            {
                int total = 0;
                for (int v = 0; v < veces; v++)
                {
                    llena(c);
                    float[] mz = new float[bloque * 2];
                    total += c.Toma(mz, bloque, tarjeta, false); tarjeta += bloque;
                    for (int i = 0; i < bloque; i++) sale.Add(mz[i * 2]);
                }
                return total;
            };
            Func<List<float>, double> salto = l => { double m = 0; for (int i = 1; i < l.Count; i++) m = Math.Max(m, Math.Abs(l[i] - l[i - 1])); return m; };

            RocolaOsPausaFiesta.Pon(false);
            SalidaNuevaCliente s = new SalidaNuevaCliente("cancion", f, bloque, 6);
            List<float> sale = new List<float>();
            int antes = toma(s, sale, 50);
            bool igual = true; for (int i = 0; i < sale.Count; i++) igual &= sale[i] == onda(i);
            si("sin pausa sale tal cual, bit a bit (" + antes + " cuadros)", igual && antes == 50 * bloque);
            RocolaOsPausaFiesta.Pon(true);
            int enBajada = toma(s, sale, 60);
            si("pausa: baja en 250 ms justos (" + enBajada + " cuadros) y no toma ni uno mas", enBajada == rampa && sale.GetRange(antes + rampa, sale.Count - antes - rampa).TrueForAll(x => x == 0f));
            si("la bajada no tiene chasquido (salto maximo " + salto(sale).ToString("0.0000") + ")", salto(sale) < 0.013);
            si("en pausa 30 s no avanza nada", toma(s, sale, 3000) == 0 && s.EnElAnillo > 0);
            si("y no cuenta ningun corte", s.Cortes == 0);
            RocolaOsPausaFiesta.Pon(false);
            List<float> sigue = new List<float>();
            toma(s, sigue, 60);
            int desde = antes + rampa;
            bool continua = true; for (int i = rampa; i < sigue.Count; i++) continua &= sigue[i] == onda(desde + i);
            si("sigue en el cuadro " + desde + ": despues de la subida, bit a bit donde iba (no se repite ni se pierde nada)", continua);
            si("la subida es suave desde cero (salto maximo " + salto(sigue).ToString("0.0000") + ")", Math.Abs(sigue[0]) < 0.001 && salto(sigue) < 0.013 && s.Cortes == 0);
            // dos muy rapidas: a media bajada se sigue, sin saltos
            List<float> r = new List<float>(sigue.GetRange(sigue.Count - 1, 1));
            RocolaOsPausaFiesta.Pon(true); toma(s, r, 5); RocolaOsPausaFiesta.Pon(false); toma(s, r, 3); RocolaOsPausaFiesta.Pon(true); toma(s, r, 4); RocolaOsPausaFiesta.Pon(false); toma(s, r, 40);
            si("dos pausas seguidas muy rapidas: sin chasquido (salto maximo " + salto(r).ToString("0.0000") + ") y vuelve entero", salto(r) < 0.013 && s.Cortes == 0 && Math.Abs(r[r.Count - 1]) > 0);
            // cerrada en pausa (saltar o regresar): sale del motor sin sonar; una nueva en pausa nace callada; lo que no es musica no se pausa
            RocolaOsPausaFiesta.Pon(true); toma(s, r, 40); s.Cierra();
            List<float> c0 = new List<float>(); float[] z = new float[bloque * 2];
            int t = s.Toma(z, bloque, tarjeta, false);
            si("cerrada en pausa: no suena y queda vacia (sale del motor)", t == 0 && s.Vacio);
            escrito = 0;
            SalidaNuevaCliente nueva = new SalidaNuevaCliente("cancion", f, bloque, 6);
            si("una cancion que abre en pausa nace callada y quieta", toma(nueva, c0, 100) == 0 && c0.TrueForAll(x => x == 0f));
            escrito = 0;
            SalidaNuevaCliente otra = new SalidaNuevaCliente("video", f, bloque, 6);
            si("lo que no es la musica no se pausa", toma(otra, new List<float>(), 10) == 10 * bloque);
            RocolaOsPausaFiesta.Pon(false);
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "FALLAN " + mal);
            return mal == 0 ? 0 : 1;
        }
    }
}
