// (la 55, encargo PQ, 14-12-2026) Dos decisiones expresas del dueno que cambian un poco lo que se ve.
// 1. SIN EL PALOMITO DE LA PARED («Anota en la 55, el palomito que te dice si ya pusiste musica de un disco, eso se quitara», 11-12-2026): el circulo verde con la
//    palomita de la portada de un disco con algo pedido en la cola. Lo decide albumView.EnCola (Codigo/Form1.cs, g1260): con la funcion encendida no se pone, y
//    ninguna casilla lleva el palomito ni la clave «#q» (todo lo demas de la casilla sale igual que en una casilla sin nada pedido). De paso, al pedir una cancion
//    (y al acabar) la casilla de ese disco ya no se vuelve a dibujar ni a subir a la tarjeta. La cola, la pastilla «En cola» y los avisos al pedir no cambian.
// 2. CHOMPS21 DA TAMBIEN +1 CREDITO («el codigo secreto Chomps21 ahora tambien saldra la opcion de +1 credito», 10-12-2026): junto a la tarjeta «+4 créditos»
//    (elegida de entrada, como hoy) sale «+1 crédito», que suma 1 en cada pulsacion. Las mismas reglas de hoy para las dos (Codigo/CreditosServicio.cs: la
//    espera de 5 s, se quitan al cambiar lo escrito o cerrar el buscador, no se dan antes de restaurar el estado ni en la carga o el cierre ni si desbordan el
//    contador; se guardan al momento y NO cuentan como monedas ni ingresos). Ganchos g1261 a g1266. Sin ROCOLA_OS, o con la funcion apagada, XP tal cual.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsPalomitoFuera
    {
        internal const string Funcion = "palomito_fuera";
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "sin el palomito de «ya pusiste musica de este disco» en las portadas de la pared (decision del 11-12-2026)",
                DeFabrica = true,
                AlCerrar = (f, razon) => { long n = System.Threading.Interlocked.Read(ref Hornadas); if (n > 0) RocolaOs.Apunta(Funcion, "casillas horneadas de la pared en la sesion: " + n); },
            });
        }
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }
        internal static long Hornadas;   // las casillas que se hornearon (y subieron a la tarjeta): lo mide la prueba PQ
    }

    internal static class RocolaOsChomps
    {
        internal const string Funcion = "chomps_mas1";
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "el codigo de servicio da tambien una tarjeta de +1 credito junto a la de +4 (decision del 10-12-2026)",
                DeFabrica = true,
            });
        }
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }
    }

    public partial class Form1
    {
        // g1267: la prueba PQ. ROCOLA_PQ_CELDAS=ruta: de cada casilla que se hornea, una linea «carpeta TAB con la marca (1/0) TAB suma de sus puntos TAB medida». No toca la casilla.
        private static readonly string rocolaOsPqCeldas = Environment.GetEnvironmentVariable("ROCOLA_PQ_CELDAS");
        private static SKBitmap RocolaOsPqCelda(Album a, SKBitmap r, bool queued)
        {
            RocolaOsClMide.HornAcaba();   // (la 55, CL: solo con ROCOLA_CL_MIDE) hasta aqui, lo que costo hornear la casilla (desde g94)
            if (string.IsNullOrEmpty(rocolaOsPqCeldas) || r == null) return r;
            try
            {
                byte[] h = System.Security.Cryptography.SHA256.HashData(r.GetPixelSpan());
                string l = (a == null ? "?" : a.Folder) + "\t" + (queued ? 1 : 0) + "\t" + Convert.ToHexString(h).Substring(0, 16) + "\t" + r.Width + "x" + r.Height + "\n";
                lock (typeof(RocolaOsPalomitoFuera)) System.IO.File.AppendAllText(rocolaOsPqCeldas, l);
            }
            catch { }
            return r;
        }

        private static SearchItem rocolaOsChompsSegunda;   // la tarjeta «+1 crédito» de la que esta a la vista (la primera es la de XP, secretCreditItem)

        // g1261: las tarjetas que salen: la de siempre «+4» (la primera: es la que queda elegida) y la de «+1»
        private static List<SearchItem> RocolaOsChompsTarjetas(SearchItem mas4)
        {
            List<SearchItem> l = new List<SearchItem> { mas4 };
            if (RocolaOsChomps.Activa)
            {
                SearchItem s = new SearchItem { Kind = 3, Display = "+1 crédito", Key = "" };
                rocolaOsChompsSegunda = s; l.Add(s);
            }
            else rocolaOsChompsSegunda = null;
            return l;
        }
        // g1262: ¿es una de las dos tarjetas que estan a la vista?
        private static bool RocolaOsChompsEs(SearchItem item, SearchItem mas4)
        {
            if (item == null || mas4 == null) return false;
            if (ReferenceEquals(item, mas4)) return true;
            return RocolaOsChomps.Activa && rocolaOsChompsSegunda != null && ReferenceEquals(item, rocolaOsChompsSegunda);
        }
        // g1263: cuanto suma esa tarjeta
        private static int RocolaOsChompsMonto(SearchItem item) { return (rocolaOsChompsSegunda != null && ReferenceEquals(item, rocolaOsChompsSegunda)) ? 1 : 4; }
        // g1265: el aviso
        private static string RocolaOsChompsAviso(int monto) { return monto == 1 ? "+1 crédito" : "+4 créditos"; }
        // g1266: las iniciales de la tarjeta (el circulo de la portada)
        private static string RocolaOsChompsIniciales(SearchItem it) { return (rocolaOsChompsSegunda != null && ReferenceEquals(it, rocolaOsChompsSegunda)) ? "+1" : "+4"; }
    }
}
