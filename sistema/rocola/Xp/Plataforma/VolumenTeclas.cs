// LAS TECLAS DE VOLUMEN (22-11-2026; actualizado el 29-11-2026: el volumen del dueno es siempre el digital de la salida nueva, 1 dB por toque,
// sin amixer). En Linux las teclas multimedia llegan como KEY_VOLUMEDOWN (114), KEY_VOLUMEUP (115) y KEY_MUTE (113), y los botones de volumen
// configurados en el asistente llegan por Paso/Silencio (RocolaOs.TeclasVolumen.cs). Dejando el boton apretado se repite a los 500 ms unas 10
// veces por segundo hasta soltarlo (se pregunta al nucleo si sigue abajo: un soltar perdido no deja el volumen bajando solo). Todo pasa a Desvio
// (RocolaOs/RocolaOs.SalidaNueva.cs) en un hilo aparte que junta los toques (nunca espera la pantalla).
using System;
using System.Diagnostics;
using System.Threading;

namespace Rocola
{
    internal static class VolumenTeclas
    {
        private const int KEY_MUTE = 113, KEY_VOLUMEDOWN = 114, KEY_VOLUMEUP = 115;
        private const int RetrasoMs = 500, RepiteMs = 100;
        private static readonly object candado = new object();
        private static readonly AutoResetEvent senal = new AutoResetEvent(false);
        private static int pendiente;        // pasos por aplicar (+ sube, - baja)
        private static bool silencio;        // un toque de silencio por aplicar
        private static int apretada;         // el codigo apretado ahora (0: ninguno)
        private static long apretadaDesde;   // cuando (ms)
        private static long ultimoPaso;
        private static Thread hilo;

        // true = era una tecla de volumen (ya atendida)
        internal static bool Atiende(int codigo, bool abajo)
        {
            if (codigo != KEY_VOLUMEUP && codigo != KEY_VOLUMEDOWN && codigo != KEY_MUTE) return false;
            lock (candado)
            {
                Arranca();
                if (codigo == KEY_MUTE) { if (abajo) silencio = true; }
                else if (abajo) { pendiente += codigo == KEY_VOLUMEUP ? 1 : -1; apretada = codigo; apretadaDesde = Ahora(); ultimoPaso = apretadaDesde; }
                else if (apretada == codigo) apretada = 0;
            }
            senal.Set();
            return true;
        }

        // (27-11-2026) un paso pedido por la rocola (los botones de volumen que se configuran en el asistente: RocolaOs.TeclasVolumen.cs; la
        // repeticion al dejarlo apretado la da la de las teclas)
        internal static void Paso(int dir)
        {
            if (dir == 0) return;
            lock (candado) { Arranca(); pendiente += dir > 0 ? 1 : -1; }
            senal.Set();
        }
        internal static void Silencio()
        {
            lock (candado) { Arranca(); silencio = true; }
            senal.Set();
        }

        private static long Ahora() { return Environment.TickCount64; }

        // ROCOLA OS, LA SALIDA NUEVA (RocolaOs/RocolaOs.SalidaNueva.cs; CADENA_NUEVA.md §4, decision D13): con la funcion «salida_nueva» el volumen
        // del dueno es DIGITAL (en dB, antes de la unica cuantizacion) y no el de la tarjeta: los pasos juntados aqui (de los botones de atras,
        // con su repeticion) y el silencio van a Desvio, que los toma como 1 dB por paso (true = atendido). (30-11-2026, revision de sistema-48) La salida
        // nueva arranca siempre (tambien sin ROCOLA_OS: es funcion de Sonido) y pone Desvio; el respaldo de amixer se quito: sin ella (antes de
        // arrancar o si no arranca) los pasos se descartan.
        internal static Func<int, bool, bool> Desvio;

        private static void Arranca()
        {
            if (hilo != null) return;
            hilo = new Thread(Bucle) { IsBackground = true, Name = "volumen" };
            hilo.Start();
        }

        private static void Bucle()
        {
            while (true)
            {
                int pasos; bool mudo; int ap;
                lock (candado)
                {
                    ap = apretada;
                    if (ap != 0)
                    {
                        long t = Ahora();
                        if (t - apretadaDesde >= RetrasoMs && t - ultimoPaso >= RepiteMs)
                        {
                            int est = TeclasLinux.FisicaLinux(ap);
                            if (est == 0 || (est < 0 && !TeclasLinux.HayAparatos)) apretada = ap = 0;   // (se perdio el soltar o se desconecto)
                            else { pendiente += ap == KEY_VOLUMEUP ? 1 : -1; ultimoPaso = t; }
                        }
                    }
                    pasos = pendiente; pendiente = 0;
                    mudo = silencio; silencio = false;
                }
                Func<int, bool, bool> desvio = Desvio;
                if (desvio != null && (pasos != 0 || mudo)) { try { desvio(pasos, mudo); } catch { } }
                if (ap != 0) senal.WaitOne(30); else senal.WaitOne();
            }
        }
    }
}
