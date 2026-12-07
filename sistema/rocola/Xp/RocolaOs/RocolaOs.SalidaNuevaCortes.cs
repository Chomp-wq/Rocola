// ROCOLA OS (cadena de audio nueva; revision de la cadena del 1-12-2026, paquete S1): LOS CORTES DE LA TARJETA (XRUN) DEJAN RASTRO Y EL SONIDO VUELVE SIN CHASQUIDO.
// Un XRUN es que la tarjeta se quedo sin sonido porque el motor no escribio a tiempo. Antes se recuperaba (snd_pcm_recover) y solo se contaba:
//   a) NO QUEDABA APUNTADO cuando fue ni cuanto llevaba el motor sin escribir: con un procesador y un convertidor nuevos el dueno necesita saberlo a
//      distancia. El motor (el hilo del sonido) NO apunta nada el mismo (no escribe archivos ni toma cerrojos): deja el suceso en un anillo fijo de
//      32 (sin reservar memoria) y lo apunta el latido de la salida (hilo de la pantalla). Con freno: los 10 primeros de la sesion, uno por uno;
//      despues, un renglon por minuto con cuantos hubo en ese minuto.
//   b) AL VOLVER, EL SONIDO ENTRABA DE GOLPE a media onda (un chasquido encima del hueco). El primer periodo que se mezcla DESPUES de un corte
//      recuperado entra con una rampa de 10 ms (441 cuadros) en media curva de coseno, sobre lo ya mezclado y antes de cuantizar. Solo si el corte
//      se detecto ANTES de mezclar ese periodo (en Libres o Espera, al principio de la vuelta); si se detecto dentro de Escribe, lo que se escribia
//      ya iba mezclado y el siguiente periodo no se toca (seria un bajon sin motivo). No sigue a la musica: es un fundido de entrada tras un fallo,
//      como el que ya hay al abrir la tarjeta.
// PRUEBAS: ROCOLA_SN_FINGE_XRUN=N[,M...] (solo pruebas): en el periodo N (contando desde que abrio la tarjeta) el motor hace como si acabara de
// recuperar un corte antes de mezclarlo. Sin la variable no cambia ni un bit.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    internal static partial class SalidaNueva
    {
        internal const int RampaCorteCuadros = 441;   // 10 ms a 44 100 Hz
        private const int AnilloCortes = 32;
        private static readonly int[] anilloMs = new int[AnilloCortes];
        private static readonly long[] anilloNum = new long[AnilloCortes];
        private static readonly bool[] anilloRampa = new bool[AnilloCortes];   // (se detecto antes de mezclar: el periodo que viene entra con rampa)
        private static readonly int[] anilloGc = new int[AnilloCortes];      // (5-12-2026) de esos ms, los que el programa estuvo parado por la recoleccion (GC)
        private static int anilloEscrito, anilloLeido;      // (cuantos puso el motor y cuantos apunto el latido: crecen sin parar)
        private static long cortesNumero;                   // el numero de corte de la sesion (lo cuenta el motor)
        internal static long CortesTarjetaPerdidos;         // los que no cupieron en el anillo (el latido no llego a apuntarlos)
        private static SalidaNuevaPcm pcmVisto;
        private static long xrunVisto, ultimaEscritura, xrunsFingidos;
        private static int rampaCorte = RampaCorteCuadros;   // por donde va la rampa: RampaCorteCuadros = sin rampa
        private static int periodoNum;
        private static int[] fingeEn;

        // ---------- lo que hace el motor (hilo del sonido: sin reservas, sin archivos, sin cerrojos)
        // la tarjeta de ahora es otra que la de antes (se acaba de abrir): se empieza la cuenta de nuevo
        private static void CortesNuevaTarjeta()
        {
            pcmVisto = pcm; xrunVisto = pcm != null ? pcm.Xruns : 0; ultimaEscritura = Stopwatch.GetTimestamp(); periodoNum = 0; rampaCorte = RampaCorteCuadros;
            huecoGcAntes = PausaGcTicks();   // (5-12-2026) la recoleccion se cuenta desde aqui
        }
        // el motor acaba de notar que la tarjeta se recupero de «cuantos» cortes; «antesDeMezclar»: antes de mezclar el periodo que viene (entonces
        // ese periodo entra con la rampa)
        private static void CorteDeLaTarjeta(long cuantos, bool antesDeMezclar)
        {
            long t = Stopwatch.GetTimestamp();
            int ms = ultimaEscritura == 0 ? 0 : (int)Math.Min(int.MaxValue, Math.Max(0L, (t - ultimaEscritura) * 1000 / Stopwatch.Frequency));
            int gc = GcDesdeLaUltimaEscritura();   // (5-12-2026, la 48.1: RocolaOs.SalidaNuevaTiempoReal.cs)
            for (long i = 0; i < cuantos; i++)
            {
                cortesNumero++;
                int e = anilloEscrito;
                if (e - Volatile.Read(ref anilloLeido) >= AnilloCortes) { CortesTarjetaPerdidos++; continue; }
                anilloMs[e % AnilloCortes] = ms; anilloNum[e % AnilloCortes] = cortesNumero; anilloRampa[e % AnilloCortes] = antesDeMezclar; anilloGc[e % AnilloCortes] = gc;
                Volatile.Write(ref anilloEscrito, e + 1);
            }
            if (antesDeMezclar) rampaCorte = 0;
        }
        // en cada vuelta, justo despues de saber que hay sitio y ANTES de mezclar: ¿hubo un corte que Libres o Espera recuperaron?
        private static void CortesAntesDeMezclar()
        {
            if (!ReferenceEquals(pcm, pcmVisto)) CortesNuevaTarjeta();
            long xr = pcm.Xruns;
            if (xr != xrunVisto) { CorteDeLaTarjeta(xr - xrunVisto, true); xrunVisto = xr; }
        }
        // justo antes de mezclar un periodo: el corte de pruebas
        private static void CortesPeriodo()
        {
            int[] f = fingeEn;
            if (f != null) for (int i = 0; i < f.Length; i++) if (f[i] == periodoNum) { xrunsFingidos++; CorteDeLaTarjeta(1, true); }
            periodoNum++;
        }
        // despues de escribir: un corte dentro de Escribe (lo escrito ya iba mezclado: se cuenta y se apunta, pero el siguiente periodo no se toca)
        private static void CortesDespuesDeEscribir()
        {
            long xr = pcm.Xruns;
            if (xr != xrunVisto) { CorteDeLaTarjeta(xr - xrunVisto, false); xrunVisto = xr; }
            long ahora = Stopwatch.GetTimestamp();
            HuecoAlEscribir(ahora);   // (5-12-2026) cuanto tardo desde la escritura anterior, y de ello cuanto fue la recoleccion (GC)
            ultimaEscritura = ahora;
        }
        // LA RAMPA: la media curva de coseno de 0 a 1 en RampaCorteCuadros cuadros, sobre lo mezclado (dos canales); «pos» es por donde va (puro)
        internal static void RampaDeEntrada(float[] m, int cuadros, ref int pos)
        {
            for (int c = 0; c < cuadros && pos + c < RampaCorteCuadros; c++)
            {
                float g = 0.5f * (1f - (float)Math.Cos(Math.PI * (pos + c) / RampaCorteCuadros));
                m[c * 2] *= g; m[c * 2 + 1] *= g;
            }
            pos = Math.Min(RampaCorteCuadros, pos + cuadros);
        }
        private static void CortesRampa(int n) { if (rampaCorte < RampaCorteCuadros) RampaDeEntrada(mezcla, n, ref rampaCorte); }

        // (solo pruebas) ROCOLA_SN_FINGE_XRUN=N[,M...]
        private static void CortesLeeFingidos()
        {
            string v = null; try { v = Environment.GetEnvironmentVariable("ROCOLA_SN_FINGE_XRUN"); } catch { }
            if (string.IsNullOrEmpty(v)) return;
            List<int> l = new List<int>();
            foreach (string p in v.Split(','))
            {
                int n; if (int.TryParse(p.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 0) l.Add(n);
            }
            if (l.Count > 0) fingeEn = l.ToArray();
        }

        // ---------- lo que hace el latido (hilo de la pantalla): apuntar en la bitacora
        private static long cortesPaginas, cortesPendientes, cortesAgregadoTick = long.MinValue / 2, cortesUltimoMs, cortesUltimoNum, cortesPerdidosApuntados;
        // (la 53, S1) los fallos de pagina mayores del hilo del motor desde la ultima vez que se pregunto (-1 si no se sabe); lo lee el latido, nunca el motor
        private static long majfltVisto = -1;
        private static long FallosDePaginaDesdeElCorteAnterior()
        {
            int tid = MotorTid; if (tid <= 0) return -1;
            long v = RocolaOsCodigoAnclado.MajfltDe(tid); if (v < 0) return -1;
            long d = majfltVisto < 0 ? v : Math.Max(0, v - majfltVisto);
            majfltVisto = v; return d;
        }
        internal static void ApuntaCortesDeLaTarjeta()
        {
            int fin = Volatile.Read(ref anilloEscrito);
            while (anilloLeido < fin)
            {
                int k = anilloLeido % AnilloCortes;
                long num = anilloNum[k]; int ms = anilloMs[k]; bool rampa = anilloRampa[k]; int gc = anilloGc[k];
                Volatile.Write(ref anilloLeido, anilloLeido + 1);
                long pf = FallosDePaginaDesdeElCorteAnterior();
                if (num <= 10)
                    RocolaOs.Apunta(NombreFuncion, "CORTE DE LA TARJETA número " + num + " (XRUN: la tarjeta se quedó sin sonido; el motor llevaba " + ms + " ms sin escribir"
                        + (gc > 0 ? ", " + gc + " de ellos con el programa parado ordenando la memoria (GC)" : ", sin paradas de la memoria (GC)") + "; tiempo real: " + TiempoRealEstado
                        + "; el colchón de la tarjeta es de " + RetrasoTarjetaMs + " ms" + (pf >= 0 ? "; fallos de página mayores del motor desde el corte anterior: " + pf + (pf > 0 ? " (el sistema tuvo que releer partes del programa del disco)" : "") : "") + "): ya volvió" + (rampa ? ", el sonido entra con un fundido de 10 ms" : " (se notó al escribir: no hizo falta fundido)"));
                else { cortesPendientes++; cortesUltimoMs = ms; cortesUltimoNum = num; if (pf > 0) cortesPaginas += pf; }
            }
            long perdidos = CortesTarjetaPerdidos;
            if (perdidos != cortesPerdidosApuntados) { cortesPendientes += perdidos - cortesPerdidosApuntados; cortesPerdidosApuntados = perdidos; }
            long ahora = Environment.TickCount64;
            if (cortesPendientes > 0 && ahora - cortesAgregadoTick >= 60000)
            {
                RocolaOs.Apunta(NombreFuncion, "CORTES DE LA TARJETA: " + cortesPendientes + " en el último minuto (van " + (cortesUltimoNum > 0 ? cortesUltimoNum : cortesNumero) + " en la sesión; el último llevaba "
                    + cortesUltimoMs + " ms sin escribir" + (cortesPaginas > 0 ? "; fallos de página mayores del motor en ese rato: " + cortesPaginas : "") + ")");
                cortesPendientes = 0; cortesPaginas = 0; cortesAgregadoTick = ahora;
            }
        }
    }
}
