// EL BUSCADOR NUEVO, LO QUE SE VE DEBAJO DEL TECLADO (Rocola OS; rediseno del buscador del 1-12-2026, sistema/rocola/Xp/REDISENO_BUSCADOR/PROPUESTA.md, V2, V3 y V4; encargo V).
// Funcion «sugerencias» (rocola_os.txt, sugerencias=, ENCENDIDA de fabrica, con su interruptor «Sugerencias y correccion al buscar» en Ctrl+F3 -> Pantalla; vale al siguiente
// arranque; necesita la funcion «buscador2» y el buscador con portadas). Apagada, sin ROCOLA_OS o sin el motor nuevo, el buscador es el de siempre, bit a bit.
//
// QUE SE VE (la maqueta aprobada, maqueta-fuentes/maqueta.src.html: .sug, .corr, completa y marca):
//   - DEBAJO DEL TECLADO, en el hueco libre hasta la franja de ayudas, un panel: una cabecera chica con una raya que se va a la derecha («SUGERENCIAS»; en ambar
//     «¿QUISISTE DECIR?» cuando el motor corrige; «LO MAS PEDIDO DE LA SEMANA» sin nada escrito) y hasta CINCO renglones (icono del tipo, el nombre con LO YA ESCRITO en blanco y
//     lo que se completa mas tenue, y a la derecha «Artista», «Disco» o el artista de la cancion; el de la correccion con fondo y borde ambar). Lo da el motor
//     (RocolaOsBuscador2.Interpreta: Sugerencias, Corregido y Apodo); sin escribir, las cinco mas pedidas de la semana (RocolaOs.AtraccionSemana.cs); sin ninguna pedida, nada.
//   - ENCIMA DE LOS RESULTADOS, cuando el motor corrigio o aplico un apodo: «Resultados de «Nombre»  (escribiste «texto»)».
//   - EN LAS TARJETAS, lo escrito subrayado palabra por palabra: cada palabra del titulo que EMPIEZA por una palabra escrita (lo que casa por falta o por sonido, sin subrayar).
// COMO SE LLEGA (la rocola se maneja con flechas, PONER y REGRESAR): desde la fila de ESPACIO y BORRAR, ABAJO entra al primer renglon; ARRIBA desde el primero vuelve a la
//   tecla de donde se vino; ARRIBA y ABAJO entre renglones; DERECHA pasa a las tarjetas (si hay). PONER en una sugerencia la ESCRIBE (lo escrito pasa a ser el nombre
//   entero, se buscan los resultados y la eleccion salta a la primera tarjeta); PONER en una de lo mas pedido de la semana la PIDE (el mismo camino que una tarjeta de cancion:
//   su credito y sus avisos). Con el raton, un clic en un renglon es PONER. REGRESAR como siempre.
// SIN COSTAR: el panel va horneado en la imagen quieta del buscador y solo se rehace cuando cambia (no por cuadro); Interpreta corre en un hilo de fondo a prioridad baja y el
//   panel se pinta cuando llega (mientras, se ve el anterior); nada se anima salvo el brillo del renglon elegido (el de una tecla elegida).
// Ganchos (Codigo/): g690 FirmaFija (la firma de la imagen quieta lleva la version del panel), g691 RenderNuevo (dibuja el panel y la linea «Resultados de»), g692 MoveSelNuevo
// (entrar, moverse y salir del panel), g693 PressNuevo (PONER en un renglon), g694 ClickNuevo (clic en un renglon), g695 LineaResaltada (el subrayado por palabra), g696 ZonaGuia
// (la estrella senala el teclado Y el panel) y g697 TextosGuia (el texto de la guia de buscar dice que se puede bajar a elegir). Lo demas, en RocolaOs.BuscadorSugerenciasPinta.cs.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsSugerencias
    {
        internal const string Funcion = "sugerencias";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "sugerencias y correccion debajo del teclado del buscador, «¿quisiste decir?», lo mas pedido de la semana y el subrayado por palabra (rediseno del 1-12-2026)",
                DeFabrica = true,
                AlCerrar = (f, razon) => Apunta(),
            });
        }
        // LO QUE CUESTA (se apunta en la bitacora al cerrar): cuantas veces y cuanto tardo, de media y lo peor, cada cosa
        private static long dibujos, dibujoUs, dibujoMax, preguntas, preguntaUs, preguntaMax, semanas, semanaUs, semanaMax;
        private static void Cuenta(ref long n, ref long suma, ref long max, long t0)
        {
            long us = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000000L / System.Diagnostics.Stopwatch.Frequency, m;
            Interlocked.Increment(ref n); Interlocked.Add(ref suma, us);
            while (us > (m = Interlocked.Read(ref max))) if (Interlocked.CompareExchange(ref max, us, m) == m) break;
        }
        internal static long Ahora() { return System.Diagnostics.Stopwatch.GetTimestamp(); }
        internal static void MideDibujo(long t0) { Cuenta(ref dibujos, ref dibujoUs, ref dibujoMax, t0); }      // en el hilo de la pantalla: dibujar el panel en la imagen quieta
        internal static void MidePregunta(long t0) { Cuenta(ref preguntas, ref preguntaUs, ref preguntaMax, t0); }   // en el hilo de fondo: preguntar al motor
        internal static void MideSemana(long t0) { Cuenta(ref semanas, ref semanaUs, ref semanaMax, t0); }      // en el hilo de la pantalla: armar lo mas pedido de la semana
        private static string Una(string que, long n, long us, long max)
        {
            return n == 0 ? "" : que + " " + n + " veces, " + (us / (double)n / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " ms de media y " + (max / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " ms lo peor; ";
        }
        private static void Apunta()
        {
            long n = Interlocked.Read(ref dibujos) + Interlocked.Read(ref preguntas) + Interlocked.Read(ref semanas);
            if (n == 0) return;
            RocolaOs.Apunta(Funcion, Una("dibujar el panel", Interlocked.Read(ref dibujos), Interlocked.Read(ref dibujoUs), Interlocked.Read(ref dibujoMax))
                + Una("preguntar al motor (hilo de fondo)", Interlocked.Read(ref preguntas), Interlocked.Read(ref preguntaUs), Interlocked.Read(ref preguntaMax))
                + Una("armar lo de la semana", Interlocked.Read(ref semanas), Interlocked.Read(ref semanaUs), Interlocked.Read(ref semanaMax)));
        }

        // Si el panel manda en esta sesion: la funcion encendida con ROCOLA_OS, y el motor nuevo del buscador (que es quien sugiere y corrige). Barato (dos busquedas en un diccionario).
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion) && RocolaOsBuscador2.Activa; } }
        // el texto de la guia de buscar (la estrella): el de siempre, o el que dice que se puede bajar a elegir lo que sale abajo (en el globo caben dos renglones: el nuevo mide lo mismo)
        internal static string Guia(string deSiempre, string conPanel) { return Activa ? conPanel : deSiempre; }
    }

    public partial class Form1
    {
        // UN RENGLON DEL PANEL y TODO EL PANEL (se arma una vez y no cambia: el hilo de fondo y el de la pantalla se pasan modelos enteros)
        private sealed class SugFila { internal string Texto, De; internal int Tipo; internal bool Corr; internal SearchItem Item; }
        private sealed class SugModelo
        {
            internal string Para = "";          // la consulta (recortada) para la que se armo; «» en el de la semana
            internal int Gen;                   // la generacion de los indices del motor con la que se armo (si cambia, ya no vale)
            internal int Id;                    // numero de modelo (entra en la firma de la imagen)
            internal bool Semana;               // lo mas pedido de la semana (sin escribir nada)
            internal bool Amb;                  // «¿Quisiste decir?» (hay correccion)
            internal bool Oculto;               // no se dibuja nada (sin indice aun, o sin ninguna pedida en la semana)
            internal string Cab = "SUGERENCIAS";
            internal SugFila[] Filas = new SugFila[0];
            internal string Nombre, Escribiste; // la linea «Resultados de «Nombre» (escribiste «...»)»; Nombre null = no sale
        }
        private static int sugIds;

        // ---------------------------------------------------------------------------------------------------------------------
        // EL HILO QUE PREGUNTA AL MOTOR (Interpreta tarda ~1,4 ms aqui y unas tres veces mas en la rocola; con el catalogo entero, hasta 8): fuera del hilo de la pantalla
        // ---------------------------------------------------------------------------------------------------------------------
        private static class RocolaOsSugHilo
        {
            private static readonly object cj = new object();
            private static string pedido, ultimoPedido; private static int ultimaGen = -1;
            private static Thread hilo; private static SugModelo listo;
            internal static SugModelo Listo { get { return Volatile.Read(ref listo); } }
            internal static void Pide(string q, int gen)
            {
                lock (cj)
                {
                    if (q == ultimoPedido && gen == ultimaGen) return;   // ya lo pidio (esta en camino o ya se hizo)
                    ultimoPedido = q; ultimaGen = gen; pedido = q;
                    if (hilo == null) hilo = RocolaOs.Hilo("sugerencias", ThreadPriority.BelowNormal, Corre);
                    Monitor.Pulse(cj);
                }
            }
            private static void Corre()
            {
                while (true)
                {
                    string q;
                    lock (cj) { while (pedido == null) Monitor.Wait(cj); q = pedido; pedido = null; }
                    SugModelo m;
                    long t0 = RocolaOsSugerencias.Ahora();
                    try { m = RocolaOsSugConstruye(q); RocolaOsSugerencias.MidePregunta(t0); }
                    catch (Exception ex) { RocolaOs.Falla(RocolaOsSugerencias.Funcion, "interpretar", ex); m = new SugModelo { Para = q, Oculto = true, Id = Interlocked.Increment(ref sugIds) }; }
                    Volatile.Write(ref listo, m);
                }
            }
        }

        // el modelo de una consulta (en el hilo de fondo): lo que dice el motor, con la correccion a la cabeza
        private static SugModelo RocolaOsSugConstruye(string q)
        {
            SugModelo m = new SugModelo { Para = q, Gen = RocolaOsBuscador2.Generacion, Id = Interlocked.Increment(ref sugIds) };
            if (RocolaOsBuscador2.Local == null) { m.Oculto = true; return m; }   // (el indice del disco aun no esta: lo que mande XP, sin panel)
            B2Interpretacion r = RocolaOsBuscador2.Interpreta(q);
            List<SugFila> filas = new List<SugFila>(RocolaOsBuscador2.MaxSugerencias + 1);
            string corr = r.Corregido, kc = corr == null ? null : MotorBusqueda.Normaliza(corr);
            SugFila primera = null;
            for (int i = 0; i < r.Sugerencias.Length; i++)
            {
                B2Sugerencia s = r.Sugerencias[i];
                SugFila f = new SugFila { Texto = s.Texto, De = s.De, Tipo = s.Tipo };
                if (kc != null && primera == null && MotorBusqueda.Normaliza(s.Texto) == kc) { f.Corr = true; primera = f; continue; }   // (la corregida va delante)
                filas.Add(f);
            }
            if (corr != null)
            {
                if (primera == null) primera = new SugFila { Texto = corr, Tipo = r.Artista != null ? 0 : 2, Corr = true };
                filas.Insert(0, primera);
                m.Amb = true; m.Cab = "¿QUISISTE DECIR?";
                m.Nombre = corr;
            }
            else if (r.Apodo != null) m.Nombre = r.Artista ?? Titulo(r.Apodo);   // (el nombre como lo tiene el diccionario, con sus mayusculas y acentos, si lo conoce)
            while (filas.Count > RocolaOsBuscador2.MaxSugerencias) filas.RemoveAt(filas.Count - 1);
            m.Filas = filas.ToArray();
            m.Escribiste = q.ToLowerInvariant();
            return m;
        }
        // «los tigres del norte» -> «Los Tigres Del Norte» (el apodo se guarda sin mayusculas); un nombre que ya trae mayusculas se deja
        private static string Titulo(string s)
        {
            if (string.IsNullOrEmpty(s) || s != s.ToLowerInvariant()) return s;
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s);
        }

        // ---------------------------------------------------------------------------------------------------------------------
        // LO MAS PEDIDO DE LA SEMANA (sin escribir nada): las cinco de la lista de la atraccion, como canciones del indice del buscador (se pueden pedir como una tarjeta)
        // ---------------------------------------------------------------------------------------------------------------------
        private object rocolaOsSugSemanaFicha; private long rocolaOsSugSemanaMs;
        // el modelo de la semana puesto al dia (en el hilo de la pantalla): se rehace solo si cambio lo pedido o el indice; mira como mucho cada 0,5 s
        private SugModelo RocolaOsSugSemanaAlDia(SugModelo actual)
        {
            long ahora = Environment.TickCount64;
            if (actual != null && actual.Semana && ahora - rocolaOsSugSemanaMs < 500) return actual;
            rocolaOsSugSemanaMs = ahora;
            long t0 = RocolaOsSugerencias.Ahora();
            object ficha;
            try { ficha = RocolaOsCuentaTop(nocheCuenta); } catch { ficha = null; }
            // (la ficha: la suma de la semana, que es otro objeto cuando cambia lo pedido, y el indice del buscador con su largo)
            object[] clave = { ficha, searchIndex.Count, libBuilding };
            if (actual != null && actual.Semana && rocolaOsSugSemanaFicha is object[] antes && ReferenceEquals(antes[0], clave[0]) && (int)antes[1] == (int)clave[1] && (bool)antes[2] == (bool)clave[2]) return actual;
            rocolaOsSugSemanaFicha = clave;
            SugModelo m = new SugModelo { Semana = true, Cab = "LO MÁS PEDIDO DE LA SEMANA", Id = Interlocked.Increment(ref sugIds), Gen = RocolaOsBuscador2.Generacion };
            List<SugFila> filas = new List<SugFila>(5);
            try
            {
                List<SearchItem> items = RocolaOsSugPedidas(5);
                for (int i = 0; i < items.Count; i++)
                {
                    SearchItem it = items[i]; Track t = it.TrackRef;
                    string titulo = !string.IsNullOrEmpty(t.Title) ? RocolaOsB2Nombre(it) : (it.Display ?? "");   // (sin su numero de pista, como lo da el motor)
                    string artista = !string.IsNullOrEmpty(t.Artist) ? t.Artist : (it.AlbumRef != null ? (it.AlbumRef.Artist ?? "") : "");
                    filas.Add(new SugFila { Texto = titulo, De = artista, Tipo = 2, Item = it });
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsSugerencias.Funcion, "semana", ex); filas.Clear(); }
            m.Filas = filas.ToArray();
            m.Oculto = filas.Count == 0;   // (ninguna pedida: el panel no se dibuja)
            RocolaOsSugerencias.MideSemana(t0);
            return m;
        }
        // las `max` mas pedidas de la semana que siguen en la biblioteca, de mas a menos (como PedidasHoy, que lo hace con las de la noche)
        private List<SearchItem> RocolaOsSugPedidas(int max)
        {
            List<SearchItem> res = new List<SearchItem>();
            if (libBuilding || searchIndex == null) return res;
            CambiaDeNoche(DateTime.Now);
            List<string> rutas = MasPedidasNoche(RocolaOsCuentaTop(nocheCuenta), RocolaOsOrdenTop(nocheOrden), max + 5);
            if (rutas.Count == 0) return res;
            // con el indice del motor armado y que es el de ahora, cada ruta se busca en su diccionario (sin recorrer la biblioteca entera)
            SearchItem[] items = rocolaOsB2Items; Dictionary<string, int> porRuta = rocolaOsB2PorRuta;
            if (rocolaOsB2Listo && items != null && porRuta != null && items.Length == searchIndex.Count && items.Length > 0
                && ReferenceEquals(items[0], searchIndex[0]) && ReferenceEquals(items[items.Length - 1], searchIndex[items.Length - 1]))
            {
                for (int j = 0; j < rutas.Count && res.Count < max; j++)
                {
                    int ix; SearchItem it;
                    if (porRuta.TryGetValue(rutas[j], out ix) && ix >= 0 && ix < items.Length && (it = items[ix]) != null && it.Kind == 2 && it.TrackRef != null) res.Add(it);
                }
                return res;
            }
            Dictionary<string, int> quiero = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < rutas.Count; i++) quiero[rutas[i]] = i;
            SearchItem[] hallada = new SearchItem[rutas.Count];
            int faltan = rutas.Count;
            for (int i = 0; i < searchIndex.Count && faltan > 0; i++)
            {
                SearchItem it = searchIndex[i]; int j;
                if (it == null || it.Kind != 2 || it.TrackRef == null || it.TrackRef.Path == null) continue;
                if (!quiero.TryGetValue(it.TrackRef.Path, out j) || hallada[j] != null) continue;
                hallada[j] = it; faltan--;
            }
            for (int j = 0; j < hallada.Length && res.Count < max; j++) if (hallada[j] != null) res.Add(hallada[j]);
            return res;
        }
    }
}
#endif
