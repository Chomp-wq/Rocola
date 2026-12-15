// LA LIMPIEZA GRANDE DEL ARRANQUE, SIN MUSICA (la 55, encargo PM; MEMORIA-R2-1 b de la segunda ronda). Al prender, lo que vive toda la sesion (la
// biblioteca, sus indices y las tablas de Rocola OS: en el bar las copias y los huecos de 118 000 canciones) nace en la generacion 0 y la limpieza de
// memoria de .NET lo tiene que COPIAR a la generacion 2 una vez: en el bar esa copia fue la pausa que corto el sonido a los 31 y 37 s de prender
// (219 y 275 ms: con todo el programa parado, tambien el sonido). Pasa igual se haga lo que se haga; lo que se elige aqui es CUANDO: en cuanto la
// biblioteca esta publicada y las tablas leidas, si no suena nada ni hay nada en la cola (prender con el boton deja la rocola vacia: la primera
// moneda llega despues), una limpieza forzada en ese momento hace la copia SIN MUSICA. Tras un apagon (la rocola reanuda la cancion y la cola) no
// se hace: la copia ocurre cuando le toque, como siempre. Una sola vez por arranque, en el hilo de la pantalla (la pantalla se queda quieta lo
// que dure, como en cualquier limpieza). No cambia nada de lo que se ve ni se oye: solo cuando ocurre una limpieza que ocurriria igual.
// La bitacora dice cuanto duro y lo que quedo vivo («[limpieza] al arrancar: ...»). ROCOLA_PM_SIN_LIMPIEZA=1 la quita (para medir antes y despues).
using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsLimpiezaArranque
    {
        internal const string Nombre = "limpieza_arranque";
        internal const int EsperaMaxS = 300;           // si las tablas no acaban de leerse en 5 min desde que la biblioteca se publico, ya no se hace
        internal static readonly bool Quitada = Environment.GetEnvironmentVariable("ROCOLA_PM_SIN_LIMPIEZA") == "1";
        internal static volatile string Hecha;        // null: aun no; lo que paso (para vivo.txt y las pruebas)
        internal static void Vivo(StringBuilder sb) { string h = Hecha; if (h != null) sb.Append("limpieza_arranque=").Append(h).Append('\n'); }
    }

    public partial class Form1
    {
        private long rocolaOsLimpiezaDesdeMs = -1;
        // EL LATIDO (cada segundo, en el hilo de la pantalla): espera a la biblioteca publicada y a las tablas leidas, y decide una vez
        private void RocolaOsLimpiezaLatido()
        {
            if (RocolaOsLimpiezaArranque.Hecha != null) return;
            if (libBuilding || tracks == null || tracks.Count == 0 || albums == null || albums.Count == 0) return;   // la biblioteca aun no esta publicada
            long ahora = Environment.TickCount64;
            if (rocolaOsLimpiezaDesdeMs < 0) rocolaOsLimpiezaDesdeMs = ahora;
            string falta = RocolaOsLimpiezaFalta();
            if (falta != null)
            {
                if (ahora - rocolaOsLimpiezaDesdeMs < RocolaOsLimpiezaArranque.EsperaMaxS * 1000L) return;
                RocolaOsLimpiezaArranque.Hecha = "no (" + falta + " sin leer a los " + RocolaOsLimpiezaArranque.EsperaMaxS + " s)";
            }
            else if (RocolaOsLimpiezaArranque.Quitada) RocolaOsLimpiezaArranque.Hecha = "no (ROCOLA_PM_SIN_LIMPIEZA)";
            // (REV55) con alguien eligiendo (un boton hace menos de 4 s) se espera: la pausa no le cae a el (como mucho hasta el tope de espera; despues ya no se hace)
            else if (lastInputTick != 0 && unchecked(Environment.TickCount - lastInputTick) < 4000) { if (ahora - rocolaOsLimpiezaDesdeMs < RocolaOsLimpiezaArranque.EsperaMaxS * 1000L) return; RocolaOsLimpiezaArranque.Hecha = "no (alguien elegia)"; }
            else if (nowPlaying != null || queue.Count > 0) RocolaOsLimpiezaArranque.Hecha = "no (sonaba algo o habia cola: se reanudo)";
            else
            {
                // UNA DE GENERACION 0 Y UNA DE GENERACION 1, seguidas: la de 1 sola pasaria a la 2 lo que ya estaba en la 1, pero lo que sobrevive de la 0 (lo
                // recien leido) solo a la 1, y eso lo copiaria la siguiente de generacion 1 ya con musica (medido en el banco: 22-64 MB, 27-99 ms). Con la de 0
                // antes, lo recien leido ya esta en la 1 y la de 1 lo pasa todo a la 2 (se copia dos veces, sin musica).
                CultureInfo c = CultureInfo.InvariantCulture;
                int n0 = GC.CollectionCount(0), n1 = GC.CollectionCount(1);
                long p0 = GC.GetTotalPauseDuration().Ticks; long t0 = Stopwatch.GetTimestamp();
                GC.Collect(0, GCCollectionMode.Forced, true);
                GC.Collect(1, GCCollectionMode.Forced, true);
                GCMemoryInfo gi = GC.GetGCMemoryInfo(GCKind.Ephemeral);
                double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency, pausa = TimeSpan.FromTicks(GC.GetTotalPauseDuration().Ticks - p0).TotalMilliseconds;
                RocolaOsLimpiezaArranque.Hecha = "si, " + ms.ToString("0", c) + " ms (pausa " + pausa.ToString("0", c) + " ms; " + (GC.CollectionCount(0) - n0) + " limpiezas, "
                    + (GC.CollectionCount(1) - n1) + " de generacion 1 o mas), en la ultima sobrevivieron " + (gi.PromotedBytes / 1048576.0).ToString("0.0", c) + " MB; quedan "
                    + (gi.GenerationInfo[1].SizeAfterBytes / 1048576.0).ToString("0.0", c) + " MB en la generacion 1; el monton " + (gi.HeapSizeBytes / 1048576.0).ToString("0", c) + " MB";
            }
            RocolaOs.Apunta(RocolaOsLimpiezaArranque.Nombre, "al arrancar: " + RocolaOsLimpiezaArranque.Hecha);
        }
        // la primera tabla que aun no se leyo (de las que se leen al arrancar y estan encendidas), o null si ya estan todas
        private static string RocolaOsLimpiezaFalta()
        {
            if (RocolaOsCadenasNuevas.Suena && !RocolaOsMedidaTabla.Cargada) return "la medida";
            if (RocolaOsCadenasNuevas.Suena && !RocolaOsFichas.Cargada) return "las fichas";
            if (RocolaOsCopias.Va && !RocolaOsCopias.Leida) return "las copias";
            if (RocolaOs.Encendida(RocolaOsHuecos.Mide) && RocolaOsHuecos.Sirve && !RocolaOsHuecos.Leida) return "los huecos";   // (como su latido: sin agudos ni relleno no se lee)
            if (RocolaOs.Encendida("letras_mp3") && !RocolaOsLetrasMp3.Leida) return "las letras";
            return null;
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraLimpiezaArranque()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsLimpiezaArranque.Nombre,
                Que = "la limpieza grande de la memoria del arranque, sin musica: lo que vive toda la sesion pasa a la generacion 2 antes de la primera cancion",
                DeFabrica = true, Siempre = true,
                Latido = f => f.RocolaOsLimpiezaLatido(),
                Vivo = (f, sb) => RocolaOsLimpiezaArranque.Vivo(sb),
            });
        }
    }
}
