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
        private static long ocupadaMs = Environment.TickCount64;   // la ultima vez que se vio ocupada (barrido 70: recien abierta tampoco esta libre; la fila y lo que sonaba aun no vuelven)
        private static long tocoMs = long.MinValue / 2;      // la ultima orden o busqueda del celular
        internal static Func<bool> Prueba;                   // (las pruebas, sin la rocola entera)

        // una orden o una busqueda del celular (desde cualquier hilo)
        internal static void Toco() { Interlocked.Exchange(ref tocoMs, Environment.TickCount64); }

        internal static bool Ahora()
        {
            Func<bool> p = Prueba;
            if (p != null) return p();
            Form1 f = RocolaOs.LaRocola;
            long ahora = Environment.TickCount64;
            // una prueba de sonido (el recorrido de bocinas del celular, 30 s; la medida del convertidor, las bandas) no pasa por nowPlaying
            if (SalidaNueva.Exclusiva != null || RocolaOsTelefonoIdeas.RecorridoSuena) { Interlocked.Exchange(ref ocupadaMs, ahora); return false; }
            if (f == null) return ahora - Interlocked.Read(ref tocoMs) >= QuietaMs;   // (sin la rocola -las ordenes de prueba- solo cuenta Toco)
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
        internal bool RocolaOsOcupadaParaMedir() { return nowPlaying != null || queue.Count != 0 || videoOn || maintMode || pruebaSalida != null; }   // (pruebaSalida: el ruido de las bocinas)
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
            internal bool PorCurva;           // se solto porque cambio la curva de la B (no cuenta como que no cabe)
            internal bool EnLista;            // la lista de ahora (una nueva, armada mientras) la trae otra vez mas adelante
        }
        [ThreadStatic] private static Trozo mio;
        private static readonly object cerrojoPausa = new object();
        private static readonly Dictionary<string, Trozo> delRepaso = new Dictionary<string, Trozo>(StringComparer.OrdinalIgnoreCase);   // por «cadena|ruta»
        private static readonly Dictionary<string, Trozo> porClave = new Dictionary<string, Trozo>(StringComparer.Ordinal);             // por contenido
        private static volatile int colaMidiendo;
        internal const string ClaveHilosLibre = "medida_hilos_libre";
        internal static volatile bool UnoSolo;
        // los que miden con la rocola libre y «solo libre»: 1, o uno por nucleo
        internal static int LibrePuestos(int clave) { UnoSolo = clave == 1; return clave == 1 ? 1 : HilosLibre; }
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
            if (RocolaOsRuido.Comparando) return true;   // (la 69) midiendo no se oye el ruido que se quiere comparar
            if (colaMidiendo != 0 || !cola.IsEmpty) return true;
            if (SoloCallada && UnoSolo && t.Cual > 0) return true;   // (medida_hilos_libre=1: el segundo se detiene tambien a media cancion)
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
                    if (!t.Urgente && (!DeEstaCadena(t.P) || (t.P.Cadena == 'B' && RocolaOsCadenaB.HuellaAhora != t.Huella0))) { t.Soltada = true; t.PorCurva = true; break; }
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

        // LAS QUE TIENE UN HILO ENTRE MANOS (midiendo o en pausa), con el 'cerrojo': cuentan como que faltan («Todas medidas.» con una a medias, no)
        private static readonly List<Trozo> enMano = new List<Trozo>(4);
        internal static long Vueltas;                       // (las pruebas: cuantas veces han despertado los hilos del repaso)
        internal static Action AlTomar, AlSoltar;           // (las pruebas: en el hueco entre apuntar la cancion y poder marcarla urgente)
        private static bool Misma(Pedido a, Pedido b) { return a.Cadena == b.Cadena && string.Equals(a.Ruta, b.Ruta, StringComparison.OrdinalIgnoreCase); }
        private static bool HayPendiente() { lock (cerrojo) return sinFiltrar != null || fondoI < fondo.Count || devueltas.Count > 0; }
        // (dentro del cerrojo)
        private static Trozo Toma(Pedido p, int cual)
        {
            Trozo t = new Trozo { P = p, Cual = cual, Huella0 = p.Cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "-" };
            enMano.Add(t);
            return t;
        }
        private static int EnLaMano()
        {
            int n = 0;
            foreach (Trozo t in enMano) if (!t.EnLista && DeEstaCadena(t.P)) n++;
            return n;
        }
        private static int DondeSigue(Pedido p)
        {
            for (int i = fondoI; i < fondo.Count; i++) if (Misma(fondo[i], p)) return i;
            return -1;
        }
        // (al poner una lista nueva) las soltadas ya van primero: no se quedan tambien en la lista (contarian dos veces)
        private static void MarcaEnLista()
        {
            foreach (Pedido d in devueltas) { int i = DondeSigue(d); if (i >= 0) fondo.RemoveAt(i); }
            foreach (Trozo t in enMano) t.EnLista = DondeSigue(t.P) >= 0;
        }
        // (30-12-2026) LA QUE MIDIO LA COLA sale de lo que le falta al repaso: con musica el repaso no avanza y «Faltan N canciones por medir» la seguia
        // contando hasta quedar libre. (La que el repaso tiene en la mano no se toca: la descuenta el al dejarla, Deja.)
        private static void QuitaMedida(Pedido p)
        {
            if (!(RocolaOsMedidaTabla.Cruda(p.Ruta, p.Cadena) is RocolaOsMedidaNueva m) || m.Alg != RocolaOsMedidaNueva.Algoritmo || RocolaOsFichas.Valida(p.Ruta) == null) return;
            lock (cerrojo)
            {
                if (enMano.Exists(t => Misma(t.P, p))) return;
                int i = DondeSigue(p); if (i >= 0) fondo.RemoveAt(i);
                for (LinkedListNode<Pedido> d = devueltas.First; d != null; d = d.Next) if (Misma(d.Value, p)) { devueltas.Remove(d); break; }
            }
        }
        // el hilo deja su cancion: medida o soltada, sale de la lista (si venia otra vez) y la soltada vuelve a la fila
        private static void Deja(Trozo t, bool hecho)
        {
            lock (cerrojo)
            {
                enMano.Remove(t);
                if (t.EnLista && (hecho || t.Soltada)) { int i = DondeSigue(t.P); if (i >= 0) fondo.RemoveAt(i); }
                if (t.Soltada && !hecho) Devuelve(t.P, t.PorCurva);
            }
        }

        // LA QUE NO CABE EN UN RATO LIBRE: a la tercera vez soltada se va al final de la lista (no se pierde); si no, una de 90 minutos al principio
        // empezaba de cero en cada rato y las demas no avanzaban
        internal const int SueltasAlFinal = 3;
        private static readonly Dictionary<string, int> vecesSuelta = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static bool NoCabe(Pedido p) { int v; lock (vecesSuelta) return vecesSuelta.TryGetValue(p.Cadena + "|" + p.Ruta, out v) && v >= SueltasAlFinal; }
        internal static bool VaAlFinal(string ruta, char cadena = 'A') { return NoCabe(new Pedido { Ruta = ruta, Cadena = cadena }); }
        private static void AlFinal(List<Pedido> lista)
        {
            lock (vecesSuelta) if (vecesSuelta.Count == 0) return;
            List<Pedido> largas = lista.FindAll(NoCabe);
            if (largas.Count == 0) return;
            lista.RemoveAll(NoCabe);
            lista.AddRange(largas);
        }

        // LA CADENA DE LA LISTA (la pone Repasa): se guarda aparte porque la lista filtrada puede quedar vacia (la B con todo medido) y aun asi las de la
        // otra cadena ya no hacen falta
        private static volatile char cadenaLista;
        private static bool DeEstaCadena(Pedido p) { char c = cadenaLista; return c == '\0' || c == p.Cadena; }
        // (dentro del cerrojo)
        private static void CambiaCadena(char c)
        {
            cadenaLista = c;
            for (LinkedListNode<Pedido> d = devueltas.First; d != null; ) { LinkedListNode<Pedido> sigue = d.Next; if (d.Value.Cadena != c) devueltas.Remove(d); d = sigue; }
        }
        // LAS SOLTADAS vuelven a ser las primeras de la lista (si la lista cambio de cadena, se olvidan: ya no se miden con esa)
        private static readonly LinkedList<Pedido> devueltas = new LinkedList<Pedido>();
        private static void Devuelve(Pedido p, bool porCurva)
        {
            lock (cerrojo)
            {
                if (!DeEstaCadena(p)) return;
                if (!porCurva) lock (vecesSuelta) { string k = p.Cadena + "|" + p.Ruta; int v; vecesSuelta.TryGetValue(k, out v); vecesSuelta[k] = v + 1; }
                if (NoCabe(p) && fondoI < fondo.Count) { fondo.Add(p); return; }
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
                if (!DeEstaCadena(d)) continue;
                return d;
            }
            while (fondoI < fondo.Count)
            {
                Pedido q = fondo[fondoI++];
                Trozo otro = enMano.Find(t => Misma(t.P, q));
                if (otro == null) return q;
                otro.EnLista = false;   // (ya la tiene un hilo: cuenta por el)
            }
            return null;
        }
    }
}
