// MEDIR LA BIBLIOTECA SOLO CON LA ROCOLA LIBRE (decision del dueno del 29-12-2026: «mida musica en segundo plano solo cuando la rocola esta libre, si se
// esta usando y sonando musica se pausa»).
//
// LIBRE (RocolaOsMedidaLibre.Ahora, desde cualquier hilo, sin esperar al latido): nada sonando (tampoco en pausa), nada en la fila, sin video, sin la
// ventana de ajustes, y QuietaMs (20 s) sin tocar un boton, una moneda, una orden o una busqueda del celular, y sin haberla visto ocupada.
//
// LA PAUSA ES A MEDIA CANCION: el repaso pregunta cada pocos trozos (el «cancela» de la medida); si ya no esta libre, el hilo se queda dentro de esa
// pregunta, con la cancion a medias, y sigue donde iba cuando vuelve a estarlo: lo medido es el mismo, bit a bit. Despierta como mucho una vez por
// segundo. A los SueltaMs (60 s) de pausa la suelta (no se queda con memoria) y esa cancion vuelve a ser la primera.
//
// LO PEDIDO VA PRIMERO, SIEMPRE (tambien con la clave en 0): mientras la cola o la medida rapida miden, el repaso se detiene a media cancion.
// SIN ABRAZOS MORTALES: si la cola quiere la cancion que el repaso tiene a medias (o una con el mismo contenido), la marca «urgente»: el repaso la
// sigue enseguida, aunque la rocola no este libre, con la prioridad de la cola, y la cola espera a que acabe (su medida queda en la tabla como siempre).
//
// El segundo hilo del repaso (solo libre, con medida_solo_callada): a nice 19, cede a la pantalla.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;

namespace Rocola
{
    internal static class RocolaOsMedidaLibre
    {
        internal const int QuietaMs = 20000;
        private static long ocupadaMs = long.MinValue / 2;   // la ultima vez que se vio ocupada (Environment.TickCount64)
        private static long tocoMs = long.MinValue / 2;      // la ultima orden o busqueda del celular
        internal static Func<bool> Prueba;                   // (las pruebas, sin la rocola entera)

        // una orden o una busqueda del celular (desde cualquier hilo)
        internal static void Toco() { Interlocked.Exchange(ref tocoMs, Environment.TickCount64); }

        internal static bool Ahora()
        {
            Func<bool> p = Prueba;
            if (p != null) return p();
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return true;   // (sin la rocola -las ordenes de prueba- nadie la usa)
            long ahora = Environment.TickCount64;
            if (f.RocolaOsOcupadaParaMedir()) { Interlocked.Exchange(ref ocupadaMs, ahora); return false; }
            // un boton, una moneda o el celular: 20 s desde ahi (sin sumarles la espera de despues de la musica)
            if (f.RocolaOsTocadaHace(QuietaMs) || ahora - Interlocked.Read(ref tocoMs) < QuietaMs) return false;
            return ahora - Interlocked.Read(ref ocupadaMs) >= QuietaMs;   // y 20 s desde que se vio sonando o con fila
        }

        // lo de fondo que descomprime canciones que nadie pidio (las copias y los huecos): ¿ahora no le toca?
        internal static bool Aplaza() { return RocolaOsMedidaTrabajo.SoloCallada && !Ahora(); }
    }

    public partial class Form1
    {
        // lecturas sueltas (desde el hilo que mide): campos que solo cambia la pantalla; a lo peor se ve un instante despues
        internal bool RocolaOsOcupadaParaMedir() { return nowPlaying != null || queue.Count != 0 || videoOn || maintMode; }
        internal bool RocolaOsTocadaHace(int ms) { return unchecked(Environment.TickCount - lastInputTick) < ms; }
    }

    internal static partial class RocolaOsMedidaTrabajo
    {
        internal static long SueltaMs = LeeSuelta();   // (las pruebas: ROCOLA_CN_SUELTA_MS)
        private static long LeeSuelta()
        {
            long v; string s = Environment.GetEnvironmentVariable("ROCOLA_CN_SUELTA_MS");
            return s != null && long.TryParse(s, out v) && v > 0 ? v : 60000;
        }

        // la cancion que un hilo del repaso tiene entre manos
        internal sealed class Trozo
        {
            internal Pedido P; internal int Cual; internal string Huella0 = "-";
            internal volatile bool Urgente;   // la quiere la cola: no se pausa por uso ni por la cola
            internal bool Subido;             // ya con la prioridad de la cola
            internal bool Soltada;            // se dejo a medias (60 s de pausa o cambio la curva): vuelve a ser la primera
        }
        [ThreadStatic] private static Trozo mio;
        private static readonly object cerrojoPausa = new object();
        private static readonly Dictionary<string, Trozo> delRepaso = new Dictionary<string, Trozo>(StringComparer.OrdinalIgnoreCase);   // por «cadena|ruta»
        private static readonly Dictionary<string, Trozo> porClave = new Dictionary<string, Trozo>(StringComparer.Ordinal);             // por contenido
        private static volatile int colaMidiendo;
        private static int pausados;
        internal static long Pausas, Sueltas, Urgentes;
        internal static bool Pausado { get { return Volatile.Read(ref pausados) > 0 || (SoloCallada && FaltanPorMedir > 0 && !RocolaOsMedidaLibre.Ahora()); } }
        internal static bool ColaMidiendo { get { return colaMidiendo != 0; } }
        internal static int EnPausa { get { return Volatile.Read(ref pausados); } }
        internal static void Avisa() { lock (cerrojoPausa) Monitor.PulseAll(cerrojoPausa); }

        // ¿este trabajo del repaso tiene que esperar ahora? 'ruedaRapida': la medida rapida tambien lo detiene (la urgente tambien: la rapida es lo que un
        // cliente espera y no espera a nadie)
        private static bool DebeEsperar(Trozo t)
        {
            if (RocolaOsMedidaRapida.Pausada) return true;
            if (t.Urgente) return false;
            if (colaMidiendo != 0 || !cola.IsEmpty) return true;
            if (SoloCallada && !RocolaOsMedidaLibre.Ahora()) return true;
            // el segundo hilo (mas de los de la 67): solo libre y sin freno
            return t.Cual >= Hilos && (!SoloCallada || Environment.TickCount64 < Interlocked.Read(ref FrenoHastaMs));
        }

        // EL «CANCELA» DEL REPASO: true = dejar la cancion (cerrar, o soltarla). Si toca esperar, espera aqui dentro, con la cancion a medias.
        private static bool Sigue(Trozo t)
        {
            if (parar) return true;
            if (t.Urgente) Sube(t);
            if (!DebeEsperar(t)) return false;
            long desde = Environment.TickCount64;
            Interlocked.Increment(ref Pausas);
            Interlocked.Increment(ref pausados); Interlocked.Decrement(ref Trabajando);
            try
            {
                while (!parar)
                {
                    if (!DebeEsperar(t)) break;
                    if (!t.Urgente && Environment.TickCount64 - desde >= SueltaMs) { t.Soltada = true; break; }
                    if (t.P.Cadena == 'B' && RocolaOsCadenaB.HuellaAhora != t.Huella0 && !t.Urgente) { t.Soltada = true; break; }
                    lock (cerrojoPausa) { if (!parar && DebeEsperar(t)) Monitor.Wait(cerrojoPausa, RocolaOsMedidaRapida.Pausada ? 100 : 1000); }
                }
            }
            finally { Interlocked.Decrement(ref pausados); Interlocked.Increment(ref Trabajando); }
            if (t.Urgente) Sube(t);
            if (t.Soltada) Interlocked.Increment(ref Sueltas);
            return parar || t.Soltada;
        }

        // la prioridad de la cola (la de por debajo de lo normal de XP) para el hilo del repaso que tiene la urgente; Baja la devuelve
        [DllImport("libc", SetLastError = true)] private static extern int setpriority(int cual, uint quien, int nice);
        private static void Sube(Trozo t)
        {
            if (t.Subido) return;
            t.Subido = true;
            try { setpriority(0, PrioridadHilo.Este(), PrioridadHilo.Nice(ThreadPriority.BelowNormal)); } catch { }
        }
        private static void Baja(Trozo t)
        {
            if (!t.Subido) return;
            try { setpriority(0, PrioridadHilo.Este(), NiceDelRepaso(t.Cual)); } catch { }
        }
        private static int NiceDelRepaso(int cual) { return cual >= Hilos ? 19 : RocolaOs.NiceDeFondo; }

        // LA COLA pide una cancion que el repaso tiene a medias (o el mismo contenido): urgente. Sin efecto si no es del repaso.
        private static bool Urge(Dictionary<string, Trozo> donde, string clave)
        {
            lock (cerrojoPausa)
            {
                Trozo d;
                if (!donde.TryGetValue(clave, out d)) return false;
                if (!d.Urgente) { d.Urgente = true; Interlocked.Increment(ref Urgentes); Monitor.PulseAll(cerrojoPausa); }
                return true;
            }
        }

        // LAS SOLTADAS vuelven a ser las primeras de la lista (si la lista cambio de cadena, se olvidan: ya no se miden con esa)
        private static readonly LinkedList<Pedido> devueltas = new LinkedList<Pedido>();
        private static void Devuelve(Pedido p)
        {
            lock (cerrojo)
            {
                if (fondo.Count > 0 && fondo[0].Cadena != p.Cadena) return;
                foreach (Pedido q in devueltas) if (q.Cadena == p.Cadena && string.Equals(q.Ruta, p.Ruta, StringComparison.OrdinalIgnoreCase)) return;
                devueltas.AddLast(p);
            }
        }
        // (dentro del cerrojo) la siguiente del repaso
        private static Pedido Siguiente()
        {
            while (devueltas.First != null)
            {
                Pedido d = devueltas.First.Value; devueltas.RemoveFirst();
                if (fondo.Count > 0 && fondo[0].Cadena != d.Cadena) continue;
                return d;
            }
            return fondoI < fondo.Count ? fondo[fondoI++] : null;
        }
    }
}
