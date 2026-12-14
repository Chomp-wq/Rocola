// QUE DIBUJAR NO PIDA MEMORIA: LA MEDIDA (la 55, B12, 14-12-2026). Una funcion de Rocola OS, «memoria-cuadro» (encendida de fabrica con
// ROCOLA_OS=1; «memoria-cuadro=0» en rocola_os.txt la apaga), AUTOMATICA: no cambia nada de lo que se ve ni de lo que se oye.
//
// POR QUE: cada byte que pide el hilo de la pantalla acerca la siguiente limpieza de memoria de .NET, y cada limpieza es una pausa (tirones
// en la pantalla y, con 2 nucleos, cortes del sonido). En el reposo y en la atraccion la rocola dibuja lo mismo cuadro tras cuadro: ahi
// deberia pedir CERO (como ya se hizo con el texto en la 51). Hasta hoy no se sabia cuanto pedia ni en que escena.
//
// QUE SE MIDE: Nativo/Anfitrion.cs llama a Cuadro (Anfitrion.AlComponer) antes de componer cada cuadro, en el hilo de la pantalla; lo que ese
// hilo pidio desde el cuadro anterior (GC.GetAllocatedBytesForCurrentThread) se le cuenta a la escena de ahora. Entra TODO lo que hizo el hilo
// en medio: dibujar (la tarjeta y el procesador), componer, los relojes, las teclas. Lo que pide el latido de Rocola OS (cada segundo, en el
// mismo hilo: los renglones de rocola-vivo.txt, la bitacora...) se resta y se cuenta APARTE («latido»): asi el reposo puede llegar a 0 y se
// sabe cuanto pone el latido. Las escenas (Form1.RocolaOsEscenaCuadro): «navegando» (la rejilla de discos), «reposo» (el panel de reposo
// crecido o creciendo), «buscador», «disco» (dentro de un disco), «atraccion» y «otra» (sin la tarjeta: el video a pantalla completa, la
// configuracion, el arranque). Por escena: los cuadros, cuantos pidieron algo, la suma, el mayor y siete cubos (0 B, hasta 255 B, hasta
// 1 KB, hasta 4 KB, hasta 16 KB, hasta 64 KB, mas). La medida en si no pide memoria por cuadro (todo en arreglos hechos al arrancar).
//
// DONDE SE VE: (1) cada 30 min, si hubo cuadros, un renglon en la bitacora de Rocola OS («[memoria-cuadro] (30 min): reposo 108000 cuadros,
// pidieron 0, media 0 B, el mayor 0 B; ...; latido 1800 veces, media 3.1 KB, el mayor 41.0 KB»), y otro al cerrar con lo que quede; (2) en
// /run/rocola-vivo.txt, desde el arranque, un renglon por escena: «cuadro_mem_<escena>=cuadros pidieron media_B mayor_B c0/c1/c2/c3/c4/c5/c6»
// (los siete cubos), «cuadro_mem_latido=veces media_B mayor_B» y «cuadro_mem_otro_hilo=N» (cuadros compuestos desde otro hilo: no se cuentan;
// deberia ser 0). La memoria USB y el telefono ya copian rocola-vivo.txt.
//
// LO QUE YA SE QUITO EN LA 55 (B12): un delegado nuevo por cuadro al componer (Anfitrion.Compone convertia Capas en un delegado en cada cuadro,
// tambien en reposo) y un arreglo nuevo por cuadro con un video en pantalla (ReproductorVideo.Vivos). Lo que siga pidiendo en reposo o en la
// atraccion lo dira esta medida en el bar; la prueba: rocola-xp --prueba-memoria-cuadro (RocolaOs.MemoriaCuadroPrueba.cs).
// NO CUBRE: si un latido bombea la pantalla (compone cuadros dentro del latido, como el diagnostico de XP), esos cuadros llevan parte del latido
// y el cuadro siguiente se cuenta en 0 (la resta no baja de 0): raro, y solo cambia a que se le cuenta, no el total del hilo.
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMemoriaCuadro()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsMemoriaCuadro.Nombre,
                Que = "cuanta memoria pide el hilo de la pantalla por cuadro en cada escena (bitacora cada 30 min y rocola-vivo.txt)",
                DeFabrica = true,
#if ROCOLA_GPU
                Arranca = f => RocolaOsMemoriaCuadro.Arranca(f.RocolaOsEscenaCuadro),
#else
                Arranca = f => RocolaOsMemoriaCuadro.Arranca(null),
#endif
                Latido = f => RocolaOsMemoriaCuadro.Late(),
                Vivo = (f, sb) => RocolaOsMemoriaCuadro.Renglones(sb),
                AlCerrar = (f, razon) => RocolaOsMemoriaCuadro.AlCerrar(),
            });
        }

#if ROCOLA_GPU
        // (la 55, B12) la escena de este cuadro para RocolaOsMemoriaCuadro: en el hilo de la pantalla, en cada cuadro; solo lee campos (sin memoria)
        private int RocolaOsEscenaCuadro()
        {
            GpuPanel p = gpuPanel;
            if (p == null || !p.Visible) return RocolaOsMemoriaCuadro.Otra;
            switch (gpuMode)
            {
                case 4: return RocolaOsMemoriaCuadro.Atraccion;
                case 2: return RocolaOsMemoriaCuadro.Buscador;
                case 3: return RocolaOsMemoriaCuadro.Disco;
                case 1: return p.IdleExpandTarget ? RocolaOsMemoriaCuadro.Reposo : RocolaOsMemoriaCuadro.Navegando;
                default: return RocolaOsMemoriaCuadro.Otra;
            }
        }
#endif
    }

    internal static class RocolaOsMemoriaCuadro
    {
        internal const string Nombre = "memoria-cuadro";
        internal const int Otra = 0, Navegando = 1, Buscador = 2, Disco = 3, Atraccion = 4, Reposo = 5, Escenas = 6;
        internal static readonly string[] Nombres = { "otra", "navegando", "buscador", "disco", "atraccion", "reposo" };
        // los cubos: 0 B, hasta 255 B, hasta 1 KB, hasta 4 KB, hasta 16 KB, hasta 64 KB y mas
        internal const int Cubos = 7;
        internal static int Cubo(long b)
        {
            if (b <= 0) return 0;
            if (b < 256) return 1;
            if (b < 1024) return 2;
            if (b < 4096) return 3;
            if (b < 16384) return 4;
            if (b < 65536) return 5;
            return 6;
        }
        // cada cuanto va un renglon a la bitacora (de fabrica 30 min; ROCOLA_MEMCUADRO_VENTANA_S solo para las pruebas de medida)
        internal static readonly long VentanaMs = VentanaDePrueba(30L * 60 * 1000);
        private static long VentanaDePrueba(long fabrica)
        {
            long s;
            return long.TryParse(Environment.GetEnvironmentVariable("ROCOLA_MEMCUADRO_VENTANA_S"), NumberStyles.None, CultureInfo.InvariantCulture, out s) && s >= 5 && s <= 3600 ? s * 1000 : fabrica;
        }

        // LAS CUENTAS (arreglos fijos: sumar no pide memoria)
        internal sealed class Cuenta
        {
            internal readonly long[] Cuadros = new long[Escenas], Pidieron = new long[Escenas], Suma = new long[Escenas], Mayor = new long[Escenas];
            internal readonly long[] PorCubo = new long[Escenas * Cubos];
            internal long Latidos, LatidoSuma, LatidoMayor;
            internal void Limpia()
            {
                Array.Clear(Cuadros, 0, Escenas); Array.Clear(Pidieron, 0, Escenas); Array.Clear(Suma, 0, Escenas); Array.Clear(Mayor, 0, Escenas);
                Array.Clear(PorCubo, 0, PorCubo.Length); Latidos = 0; LatidoSuma = 0; LatidoMayor = 0;
            }
            internal void Suma1(int e, long b)
            {
                Cuadros[e]++; Suma[e] += b; if (b > 0) Pidieron[e]++; if (b > Mayor[e]) Mayor[e] = b;
                PorCubo[e * Cubos + Cubo(b)]++;
            }
            internal void Latido(long b) { Latidos++; LatidoSuma += b; if (b > LatidoMayor) LatidoMayor = b; }
            internal long TodosLosCuadros() { long n = 0; for (int e = 0; e < Escenas; e++) n += Cuadros[e]; return n; }
        }
        internal static readonly Cuenta Ventana = new Cuenta();   // desde el ultimo renglon de la bitacora
        internal static readonly Cuenta Total = new Cuenta();     // desde el arranque (rocola-vivo.txt)

        // EL ESTADO (todo del hilo de la pantalla: el primero que compone)
        private static volatile bool encendida;
        private static int hilo = -1;            // el hilo que compone (el del primer cuadro); otro hilo no se cuenta
        private static long antes;               // lo que ese hilo llevaba pedido en el cuadro anterior
        private static long latidoPendiente;     // lo que pidio el latido desde el cuadro anterior (se resta del cuadro)
        private static long otroHilo;            // cuadros compuestos desde otro hilo (no se cuentan)
        internal static long Ultimo;             // lo que pidio el ultimo cuadro contado (pruebas)
        private static Func<int> dameEscena;     // la escena de ahora (Form1.RocolaOsEscenaCuadro); sin ella, «otra»
        private static long ventanaDesde = long.MinValue;   // Environment.TickCount64 del ultimo renglon (MinValue: aun no empieza)
        internal static long OtroHilo { get { return Interlocked.Read(ref otroHilo); } }
        internal static bool Encendida { get { return encendida; } }
        // (pruebas, la traza: RocolaOs.MemoriaCuadroTraza.cs) el nombre de la escena de ahora; solo lo pide la traza, nunca la rocola normal
        internal static string EscenaDeAhora { get { Func<int> d = dameEscena; int e = d != null ? d() : Otra; return Nombres[e >= 0 && e < Escenas ? e : Otra]; } }

        internal static void Arranca(Func<int> escena)
        {
            dameEscena = escena;
            hilo = -1; latidoPendiente = 0;
            encendida = true;
            Anfitrion.AlComponer = Cuadro;
        }
        internal static void Apaga()
        {
            encendida = false;
            if (Anfitrion.AlComponer == (Action)Cuadro) Anfitrion.AlComponer = null;
        }
        // (pruebas) todo a cero y apagada
        internal static void ReiniciaParaPrueba()
        {
            Apaga();
            dameEscena = null; hilo = -1; antes = 0; latidoPendiente = 0; otroHilo = 0; Ultimo = 0; ventanaDesde = long.MinValue;
            Ventana.Limpia(); Total.Limpia();
        }

        // UN CUADRO (Anfitrion.AlComponer: antes de componer, en el hilo de la pantalla). Sin memoria nueva.
        internal static void Cuadro()
        {
            if (!encendida) return;
            int h = Environment.CurrentManagedThreadId;
            if (h != hilo)
            {
                if (hilo == -1) { hilo = h; antes = GC.GetAllocatedBytesForCurrentThread(); latidoPendiente = 0; if (RocolaOsMemoriaCuadroTraza.Pedida) RocolaOsMemoriaCuadroTraza.EsteEsLaPantalla(); }
                else Interlocked.Increment(ref otroHilo);
                return;
            }
            long ahora = GC.GetAllocatedBytesForCurrentThread();
            long pidio = ahora - antes - latidoPendiente;
            antes = ahora; latidoPendiente = 0;
            if (pidio < 0) pidio = 0;
            Ultimo = pidio;
            int e = Otra;
            Func<int> d = dameEscena;
            if (d != null) { try { e = d(); } catch { e = Otra; } }
            if (e < 0 || e >= Escenas) e = Otra;
            Ventana.Suma1(e, pidio); Total.Suma1(e, pidio);
        }

        // LO QUE PIDIO UN LATIDO ENTERO (RocolaOs.Late, al acabar): aparte, y restado del cuadro siguiente
        internal static void DelLatido(long bytes)
        {
            if (!encendida || bytes < 0 || hilo == -1 || Environment.CurrentManagedThreadId != hilo) return;
            latidoPendiente += bytes;
            Ventana.Latido(bytes); Total.Latido(bytes);
        }

        // EL LATIDO DE LA FUNCION (cada segundo): el renglon de la bitacora cada 30 min
        internal static void Late()
        {
            if (RocolaOsMemoriaCuadroTraza.Actual != null) RocolaOsMemoriaCuadroTraza.Late(Environment.TickCount64);
            string r = Late(Environment.TickCount64);
            if (r != null) RocolaOs.Apunta(Nombre, r);
        }
        internal static string Late(long ahoraMs)
        {
            if (ventanaDesde == long.MinValue) { ventanaDesde = ahoraMs; return null; }
            if (ahoraMs - ventanaDesde < VentanaMs) return null;
            string r = Ventana.TodosLosCuadros() > 0 ? Renglon(Ventana, (ahoraMs - ventanaDesde) / 60000) : null;
            Ventana.Limpia(); ventanaDesde = ahoraMs;
            return r;
        }
        internal static void AlCerrar()
        {
            try
            {
                if (encendida && ventanaDesde != long.MinValue && Ventana.TodosLosCuadros() > 0)
                    RocolaOs.Apunta(Nombre, "al cerrar, " + Renglon(Ventana, (Environment.TickCount64 - ventanaDesde) / 60000));
            }
            finally { RocolaOsMemoriaCuadroTraza.Escribe(); Apaga(); }
        }

        // «(30 min): reposo 108000 cuadros, pidieron 0, media 0 B, el mayor 0 B; navegando ...; latido 1800 veces, media 3.1 KB, el mayor 41.0 KB»
        internal static string Renglon(Cuenta c, long minutos)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append('(').Append(minutos.ToString(CultureInfo.InvariantCulture)).Append(" min):");
            bool alguna = false;
            for (int e = 0; e < Escenas; e++)
            {
                if (c.Cuadros[e] == 0) continue;
                sb.Append(alguna ? "; " : " ").Append(Nombres[e]).Append(' ').Append(c.Cuadros[e].ToString(CultureInfo.InvariantCulture)).Append(" cuadros, pidieron ")
                  .Append(c.Pidieron[e].ToString(CultureInfo.InvariantCulture)).Append(", media ").Append(Bytes(c.Suma[e] / c.Cuadros[e]))
                  .Append(", el mayor ").Append(Bytes(c.Mayor[e]));
                alguna = true;
            }
            if (c.Latidos > 0)
                sb.Append(alguna ? "; " : " ").Append("latido ").Append(c.Latidos.ToString(CultureInfo.InvariantCulture)).Append(" veces, media ")
                  .Append(Bytes(c.LatidoSuma / c.Latidos)).Append(", el mayor ").Append(Bytes(c.LatidoMayor));
            long oh = OtroHilo;
            if (oh > 0) sb.Append("; ").Append(oh.ToString(CultureInfo.InvariantCulture)).Append(" cuadros de otro hilo (sin contar)");
            return sb.ToString();
        }
        internal static string Bytes(long b)
        {
            if (b < 1024) return b.ToString(CultureInfo.InvariantCulture) + " B";
            if (b < 1024L * 1024) return (b / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
            return (b / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        }

        // LOS RENGLONES DE /run/rocola-vivo.txt (desde el arranque)
        internal static void Renglones(StringBuilder sb)
        {
            Cuenta c = Total;
            for (int e = 0; e < Escenas; e++)
            {
                long n = c.Cuadros[e];
                sb.Append("cuadro_mem_").Append(Nombres[e]).Append('=').Append(n.ToString(CultureInfo.InvariantCulture)).Append(' ')
                  .Append(c.Pidieron[e].ToString(CultureInfo.InvariantCulture)).Append(' ')
                  .Append((n > 0 ? c.Suma[e] / n : 0).ToString(CultureInfo.InvariantCulture)).Append(' ')
                  .Append(c.Mayor[e].ToString(CultureInfo.InvariantCulture)).Append(' ');
                for (int k = 0; k < Cubos; k++) { if (k > 0) sb.Append('/'); sb.Append(c.PorCubo[e * Cubos + k].ToString(CultureInfo.InvariantCulture)); }
                sb.Append('\n');
            }
            sb.Append("cuadro_mem_latido=").Append(c.Latidos.ToString(CultureInfo.InvariantCulture)).Append(' ')
              .Append((c.Latidos > 0 ? c.LatidoSuma / c.Latidos : 0).ToString(CultureInfo.InvariantCulture)).Append(' ')
              .Append(c.LatidoMayor.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("cuadro_mem_otro_hilo=").Append(OtroHilo.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
    }
}
