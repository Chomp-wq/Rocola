// P10 «ESPERAR LA MEDIDA» (decision del dueno del 28-11-2026 sobre «El MP3 al maximo»; CADENA_NUEVA_A.md, «Las mejoras del 28-11-2026»). Con la
// cola vacia, una cancion que nunca se midio empezaba en el acto con la estimacion conservadora de las tablas viejas (hasta 10 dB baja) aunque la
// medida al entrar a la cola tarda poco (unas 150 veces el tiempo real: 1,6 s una de 4 minutos aqui). Ahora espera hasta 2,5 s a que la medida
// termine y empieza ya con su ganancia medida; si no da tiempo, la estimacion de siempre (la medida sigue y sirve para la siguiente vez).
//   DONDE ESPERA: en el hilo que ABRE la cancion (OpenAudio desde AperturaEnFondo, por g462: RocolaOsCadenaNuevaAbre), nunca en la pantalla ni en
//   el del sonido: para quien mira es una apertura un poco mas lenta, como la de un disco ocupado (la pantalla sigue, la cola y los creditos ya
//   cambiaron; la salida nueva sigue abierta con su silencio). La medida se pide al hilo de la cola en ese momento (por la pantalla, como el
//   latido: RocolaOsMedidaMira) y se mira cada 25 ms.
//   CUANDO: solo la que va a sonar (nowPlaying es esa ruta) y si no sonaba nada justo antes (sonoAntes es null: la rocola estaba callada; entre
//   una cancion y otra la siguiente ya se midio mientras esperaba en la cola). No con la apertura para medir de Ctrl+F3, ni con Spotify (se
//   mide en vivo). Con la mejor copia (P3), la medida de esa.
//   El tope: 2500 ms (ROCOLA_CN_ESPERA_MS, solo para las pruebas). Lo que paso va a la bitacora de la cadena nueva.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal const int RocolaOsEsperaMsDeFabrica = 2500;
        internal static readonly int RocolaOsEsperaMs = LeeEsperaMs();
        private static int LeeEsperaMs()
        {
            int v; string s = Environment.GetEnvironmentVariable("ROCOLA_CN_ESPERA_MS");
            return s != null && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 && v <= 10000 ? v : RocolaOsEsperaMsDeFabrica;
        }
        internal static long RocolaOsEsperas, RocolaOsEsperasATiempo;

        // 'pedida': la ruta que abre XP (la de la cola); 'suena': la que va a sonar (la misma, o su mejor copia)
        private void RocolaOsEsperaLaMedida(string pedida, string suena)
        {
            try
            {
                if (RocolaOs.EnLaPantalla || audioOpeningForMeasurement || RocolaOsEsperaMs <= 0 || !RocolaOsMedidaTrabajo.Trabaja) return;
                if (suena == null || suena.StartsWith("spotify:", StringComparison.Ordinal)) return;
                PlayItem np = nowPlaying;
                if (np == null || np.IsVideo || np.Song == null || !string.Equals(np.Song.Path, pedida, StringComparison.Ordinal)) return;
                if (sonoAntes != null) return;   // (sonaba algo justo antes: no es el arranque con la rocola callada)
                char cad = localAuto ? 'B' : 'A';
                if (RocolaOsMedidaTabla.Valida(suena, cad) is RocolaOsMedidaNueva ya && ya.Alg == RocolaOsMedidaNueva.Algoritmo) return;
                if (!RocolaOsMedidaTabla.Cargada) return;
                Interlocked.Increment(ref RocolaOsEsperas);
                long t0 = Stopwatch.GetTimestamp();
                // (la 55, MR) con la medida rapida: no se espera a la entera (unos 7 s en el A4): se mide aqui, en una pasada, lo que va a sonar
                if (RocolaOsMedidaRapida.Encendida) { RocolaOsEsperaRapida(suena, cad, np, t0); return; }
                try { PantallaRocola.Encola(this, delegate { RocolaOsMedidaPideRuta(suena, cad); }); } catch { }
                bool lista = false;
                RocolaOsMrCuadros.Rapida(true);   // (solo las pruebas de la medida rapida: los cuadros durante la espera)
                while (RocolaOs.Ms(t0) < RocolaOsEsperaMs)
                {
                    if (RocolaOsMedidaTabla.Valida(suena, cad) is RocolaOsMedidaNueva m && m.Alg == RocolaOsMedidaNueva.Algoritmo) { lista = true; break; }
                    Thread.Sleep(25);
                }
                RocolaOsMrCuadros.Rapida(false);
                if (lista) Interlocked.Increment(ref RocolaOsEsperasATiempo);
                RocolaOsCadenasNuevas.Apunta("espera la medida de " + Path.GetFileName(suena) + " con la rocola callada: " + RocolaOs.Ms(t0).ToString("0", CultureInfo.InvariantCulture)
                    + " ms" + (lista ? " (lista: empieza con su ganancia medida)" : " (no dio tiempo en " + RocolaOsEsperaMs + " ms: empieza con la estimacion; la medida sigue)"));
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "esperar la medida", ex); }
        }
    }
}
