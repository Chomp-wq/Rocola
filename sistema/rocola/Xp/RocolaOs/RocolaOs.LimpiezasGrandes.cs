// ROCOLA OS (la 59): LAS LIMPIEZAS GRANDES DE LA MEMORIA, UNA POR UNA. .NET limpia lo viejo (generacion 2) de dos maneras: DE FONDO (el programa sigue y solo se
// para unos ms) y BLOQUEANTE (todo parado, tambien el sonido y la pantalla: de 90 a 350 ms con la biblioteca grande). La bitacora solo sabia cuantas de generacion 2
// hubo y la pausa mayor que alcanzo a ver mirando cada 15 s; no decia cuantas fueron bloqueantes ni por que. Aqui se apuntan TODAS, sin mirar cada rato: un
// objeto chico que el propio .NET avisa al acabar cada limpieza de generacion 2 (su finalizador, en el hilo de los finalizadores: apunta sus numeros y se vuelve
// a registrar; menos de 1 KB por limpieza y nada entre una y otra). El hilo «memoria» (RocolaOs.Memoria.cs) lo escribe:
//   - un renglon por cada pausa de PausaLargaMs o mas (como mucho RenglonesPorHora), con lo que habia ocupado en el equipo y desde cuanto es «alta» para .NET,
//     por que fue bloqueante, lo pedido desde la anterior y que se estaba haciendo;
//   - cada hora, al final del renglon que ya habia: cuantas grandes, cuantas bloqueantes, la mayor de cada clase y lo mas que hubo ocupado.
// POR QUE ES BLOQUEANTE (gc.cpp de .NET 10, generation_to_condemn): (a) la memoria del EQUIPO ocupada pasa de «alta» (90 %) y hay huecos que juntar; (b) los huecos de
// lo viejo pasan de una parte del monton («fragmentado») y nadie eligiendo (con el modo de «al elegir», SustainedLowLatency, .NET no la hace bloqueante por eso);
// (c) lo viejo es aun muy chico (al arrancar); (d) alguien la pidio a mano. Aqui se dice cual con los numeros de la propia limpieza.
// CUANTAS: las cuenta .NET (CollectionCount); las bloqueantes, por su numero. Los numeros de una DE FONDO los lee solo el hilo «memoria» (cada 5 s): el aviso llega
// antes de que .NET acabe de escribirlos (la limpieza sigue) y contandolas ahi la cuenta salia corrida (4 donde hubo 3: --prueba-mem59 con la maquina cargada).
// ROCOLA_LIMPIEZAS=1 (pruebas): un renglon por cada limpieza grande, en la salida.
using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLimpiezas
    {
        internal const int PausaLargaMs = 60, RenglonesPorHora = 12;
        // lo que se sabe de una limpieza grande (los numeros que .NET da de ella)
        internal struct Una
        {
            internal long Indice, Tick, OcupadaMb, AltaMb, TotalMb, MontonMb, HuecosMb, VivoMb, PedidoMb; internal double PausaMs; internal bool Bloqueante, Compacto, AlElegir;
            internal string PorQue
            {
                get
                {
                    if (!Bloqueante) return "de fondo";
                    return AltaMb > 0 && OcupadaMb >= AltaMb ? "bloqueante: la memoria del equipo estaba alta" : MontonMb < 64 ? "bloqueante: el monton aun es chico" : "bloqueante: huecos en lo viejo, o pedida";
                }
            }
        }
        private static readonly object cerrojo = new object();
        private static readonly Una[] cola = new Una[16]; private static int colaN, colaPerdidas;   // (lo que falta de escribir; el hilo «memoria» lo vacia cada 5 s)
        private static long indiceB, indiceF, montonF, montonF2, pedidoAntes; private static int cuentaF; private static double pausaF;
        private static int antes, horaAntes, horaBloq, horaRenglones; private static double horaMaxB, horaMaxF; private static long horaOcupada, horaAlta;
        internal static int Todas { get { return GC.CollectionCount(2) - antes; } }
        internal static int Bloqueantes, DeFondo; internal static double MaxBloqMs, MaxFondoMs;
        private static bool todas, puesto; private static volatile string haciendo = "";

        internal static void Arranca()
        {
            if (puesto) return; puesto = true;
            todas = Environment.GetEnvironmentVariable("ROCOLA_LIMPIEZAS") == "1";
            antes = horaAntes = GC.CollectionCount(2);
            GCMemoryInfo f = GC.GetGCMemoryInfo(GCKind.Background); indiceB = GC.GetGCMemoryInfo(GCKind.FullBlocking).Index; indiceF = f.Index; montonF = f.HeapSizeBytes; pedidoAntes = GC.GetTotalAllocatedBytes(false);   // (las de antes no son de esta cuenta)
            Pon();
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void Pon() { new Aviso(); }
        internal static void Haciendo(string q) { haciendo = q; }

        // el aviso: nadie lo guarda, asi que cada limpieza que llega hasta donde vive lo termina; se vuelve a registrar (y con dos limpiezas ya es de generacion 2)
        private sealed class Aviso
        {
            ~Aviso()
            {
                if (Environment.HasShutdownStarted) return;
                try { Mira(false); } catch { }
                GC.ReRegisterForFinalize(this);
            }
        }
        internal static void Mira(bool deFondo)
        {
            lock (cerrojo)
            {
                int van = GC.CollectionCount(2) - antes;
                GCMemoryInfo b = GC.GetGCMemoryInfo(GCKind.FullBlocking);
                if (b.Index > 0 && b.Index != indiceB) { indiceB = b.Index; Anota(b, true, true); }
                if (!deFondo) return;
                // (el numero de una de fondo ya apuntada cambia si en medio hubo una chica: es la misma si el monton mide lo mismo, byte por byte, que en una de las dos ultimas)
                GCMemoryInfo f = GC.GetGCMemoryInfo(GCKind.Background);
                if (f.Index > 0 && f.Index != indiceF) { indiceF = f.Index; if (f.HeapSizeBytes != montonF && f.HeapSizeBytes != montonF2) { montonF2 = montonF; montonF = f.HeapSizeBytes; van -= Bloqueantes; bool nueva = van > cuentaF; if (nueva) cuentaF = van; Anota(f, false, nueva); } }   // (si no ha empezado otra desde la apuntada, es la misma, leida antes a medias: se corrige, no se cuenta dos veces)
            }
        }
        private static void Anota(GCMemoryInfo g, bool bloqueante, bool nueva)
        {
            Una u = new Una { Indice = g.Index, Tick = Environment.TickCount64, Bloqueante = bloqueante, Compacto = g.Compacted, OcupadaMb = g.MemoryLoadBytes >> 20, AltaMb = g.HighMemoryLoadThresholdBytes >> 20,
                TotalMb = g.TotalAvailableMemoryBytes >> 20, MontonMb = g.HeapSizeBytes >> 20, HuecosMb = g.FragmentedBytes >> 20, VivoMb = g.PromotedBytes >> 20,
                AlElegir = System.Runtime.GCSettings.LatencyMode == System.Runtime.GCLatencyMode.SustainedLowLatency };
            // (una bloqueante tiene una pausa; una de fondo, dos cortas: la que se nota es la mayor)
            foreach (TimeSpan p in g.PauseDurations) if (p.TotalMilliseconds > u.PausaMs) u.PausaMs = p.TotalMilliseconds;
            long pide = GC.GetTotalAllocatedBytes(false);
            lock (cerrojo)
            {
                u.PedidoMb = (pide - pedidoAntes) >> 20; pedidoAntes = pide;
                if (!nueva && u.PausaMs <= pausaF) return;
                if (bloqueante) { Bloqueantes++; horaBloq++; } else { pausaF = u.PausaMs; if (nueva) DeFondo++; }
                if (bloqueante) { if (u.PausaMs > MaxBloqMs) MaxBloqMs = u.PausaMs; if (u.PausaMs > horaMaxB) horaMaxB = u.PausaMs; }
                else { if (u.PausaMs > MaxFondoMs) MaxFondoMs = u.PausaMs; if (u.PausaMs > horaMaxF) horaMaxF = u.PausaMs; }
                if (u.OcupadaMb > horaOcupada) horaOcupada = u.OcupadaMb;
                horaAlta = u.AltaMb;
                if (!todas && u.PausaMs < PausaLargaMs) return;
                if (colaN < cola.Length) cola[colaN++] = u; else colaPerdidas++;
            }
        }
        internal static string Renglon(Una u, string que)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return "limpieza grande n. " + u.Indice.ToString(c) + " de la memoria: todo parado " + u.PausaMs.ToString("0", c) + " ms, " + u.PorQue + (u.Compacto ? ", compacto" : "")
                + "; en el equipo ocupados " + u.OcupadaMb.ToString(c) + " de " + u.TotalMb.ToString(c) + " MB (es alta desde " + u.AltaMb.ToString(c) + "); monton " + u.MontonMb.ToString(c) + " MB, vivo " + u.VivoMb.ToString(c)
                + ", huecos " + u.HuecosMb.ToString(c) + "; pedido desde la anterior " + u.PedidoMb.ToString(c) + " MB" + (que.Length > 0 ? "; " + que : "") + (u.AlElegir ? "; alguien elegia" : "");
        }
        // en el hilo «memoria», cada 5 s: lo que falta de escribir
        internal static void Escribe()
        {
            Mira(true);
            while (true)
            {
                Una u; int perdidas;
                lock (cerrojo)
                {
                    if (colaN == 0) return;
                    u = cola[0]; colaN--; Array.Copy(cola, 1, cola, 0, colaN); perdidas = colaPerdidas; colaPerdidas = 0;
                }
                string r = Renglon(u, haciendo);
                if (todas) Console.WriteLine("LIMPIEZA t=" + (u.Tick / 1000) + " " + r);
                if (u.PausaMs < PausaLargaMs || horaRenglones >= RenglonesPorHora) continue;
                horaRenglones++;
                RocolaOs.Apunta(RocolaOsMemoria.Nombre, r + (perdidas > 0 ? " (y " + perdidas + " sin apuntar)" : ""));
            }
        }
        // lo que se suma al renglon de cada hora (y empieza otra hora)
        internal static string Hora()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            lock (cerrojo)
            {
                int todasYa = GC.CollectionCount(2), horaTodas = todasYa - horaAntes; horaAntes = todasYa;
                string s = horaTodas == 0 ? "; ninguna limpieza grande" : "; de las grandes (" + horaTodas.ToString(c) + "), " + horaBloq.ToString(c) + " con todo parado (la mayor " + horaMaxB.ToString("0", c) + " ms; de las de fondo, " + horaMaxF.ToString("0", c) + " ms)"
                    + "; lo mas ocupado en el equipo " + horaOcupada.ToString(c) + " MB (es alta desde " + horaAlta.ToString(c) + ")";
                horaBloq = 0; horaMaxB = 0; horaMaxF = 0; horaOcupada = 0; horaRenglones = 0;
                return s;
            }
        }
        internal static void Vivo(StringBuilder sb)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            lock (cerrojo)
                sb.Append("mem_gc_grandes=").Append(Todas.ToString(c)).Append(" bloqueantes=").Append(Bloqueantes.ToString(c)).Append(" mayor_bloqueante_ms=").Append(MaxBloqMs.ToString("0", c))
                  .Append(" mayor_de_fondo_ms=").Append(MaxFondoMs.ToString("0", c)).Append('\n');
        }
    }
}
