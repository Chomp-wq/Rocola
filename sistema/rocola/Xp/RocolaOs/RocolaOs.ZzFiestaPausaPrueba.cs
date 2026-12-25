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
            // AL SEGUIR UNA DE SPOTIFY: la salida espera a que vuelva a dar sonido (con tope), y lo nuevo se cruza con lo ultimo entregado
            RocolaOsPausaFiesta.Pon(true); si("en pausa la salida calla", RocolaOsPausaFiesta.Calla);
            RocolaOsPausaFiesta.Pon(false); si("siguiendo un MP3 no espera nada", !RocolaOsPausaFiesta.Calla);
            long t0 = Environment.TickCount64; RocolaOsPausaFiesta.EsperaDatos(true);
            si("esperando a Soloist sigue callada", RocolaOsPausaFiesta.Calla);
            while (RocolaOsPausaFiesta.Calla && Environment.TickCount64 - t0 < 4000) System.Threading.Thread.Sleep(20);
            si("pero nunca se queda muda: a los " + (Environment.TickCount64 - t0) + " ms sigue sola", !RocolaOsPausaFiesta.Calla && Environment.TickCount64 - t0 < 3500);
            RocolaOsPausaFiesta.EsperaDatos(true); RocolaOsPausaFiesta.EsperaDatos(false); si("con sonido (o al saltar) deja de esperar al momento", !RocolaOsPausaFiesta.Calla);
            RocolaOsHuecoSuave h = new RocolaOsHuecoSuave();
            float[] a1 = new float[1024], a2 = new float[1024];
            for (int i = 0; i < a1.Length; i++) { a1[i] = 0.5f; a2[i] = -0.5f; }
            h.Pasa(a1, 512, hz); h.Pega(); h.Pasa(a2, 512, hz);
            double m = Math.Abs(a2[0] - a1[1022]); for (int i = 2; i < a2.Length; i += 2) m = Math.Max(m, Math.Abs(a2[i] - a2[i - 2]));
            si("lo de antes y lo de despues se cruzan en 5 ms, sin golpe ni hueco (salto maximo " + m.ToString("0.0000") + ")", m < 0.01 && a2[1022] == -0.5f);
            // si tras la pausa la primera lectura llega vacia (Soloist tarda), lo ultimo baja en 5 ms: nada de cortarlo de golpe
            h = new RocolaOsHuecoSuave();
            for (int i = 0; i < a1.Length; i++) { a1[i] = 0.5f; a2[i] = 0f; }
            h.Pasa(a1, 512, hz); h.Pega(); h.Pasa(a2, 0, hz);
            m = Math.Abs(a2[0] - a1[1022]); for (int i = 2; i < a2.Length; i += 2) m = Math.Max(m, Math.Abs(a2[i] - a2[i - 2]));
            for (int i = 0; i < a1.Length; i++) a1[i] = 0.5f;
            h.Pasa(a1, 512, hz); double m2 = Math.Abs(a1[0] - a2[1022]); for (int i = 2; i < a1.Length; i += 2) m2 = Math.Max(m2, Math.Abs(a1[i] - a1[i - 2]));
            si("pegar y que no llegue nada: baja en 5 ms y lo que vuelve sube en 5 ms (salto maximo " + Math.Max(m, m2).ToString("0.0000") + ")", Math.Max(m, m2) < 0.01 && a2[1022] == 0f && a1[1022] == 0.5f);
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "FALLAN " + mal);
            return mal == 0 ? 0 : 1;
        }
    }
}
