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
                AlCerrar = (f, razon) => { Apunta(); RocolaOsCartasFirma.Apunta(); },   // (53) y lo de las tarjetas del buscador y lo demas de la 53 (RocolaOs.BuscadorCartasFirma.cs)
                Latido = f => { f.RocolaOsSugSuelta(); f.RocolaOsCartasSuelta(); },   // (2-12-2026) la imagen quieta guardada se suelta con el buscador cerrado; (53) y la memoria de imagenes de las tarjetas
            });
        }
        // LO QUE CUESTA (se apunta en la bitacora al cerrar): cuantas veces y cuanto tardo, de media y lo peor, cada cosa
        private static long dibujos, dibujoUs, dibujoMax, preguntas, preguntaUs, preguntaMax, semanas, semanaUs, semanaMax;
        // (2-12-2026, paquete R) la imagen quieta: cuantas hornadas fueron enteras y cuantas solo del panel, los puntos que se rehicieron y los que habria rehecho la entera, y, solo con
        // ROCOLA_SUG_COMPARA=1, la comparacion byte a byte con la entera de siempre y lo que costo cada una (de CPU con ROCOLA_SUG_CPU=1)
        private static long hornadasEnteras, hornadasParciales, puntosRehechos, puntosEnteros, puntosParcialZona, puntosParcialImagen, enterasUs, enterasN, enterasMax, parcialesUs, parcialesN, parcialesMax;
        private static long comparados, comparadosParciales, comparadosMal, comparadosBytes, compararSinMapa, idsReusados, simuladas, simuladasMal, simuladasBytes;
        internal static readonly bool Compara = Environment.GetEnvironmentVariable("ROCOLA_SUG_COMPARA") == "1";
        internal static readonly bool SinParcial = Environment.GetEnvironmentVariable("ROCOLA_SUG_SIN_PARCIAL") == "1";
        private static void Cuenta(ref long n, ref long suma, ref long max, long t0)
        {
            long us = (Ahora() - t0) * 1000000L / FrecuenciaReloj, m;
            Interlocked.Increment(ref n); Interlocked.Add(ref suma, us);
            while (us > (m = Interlocked.Read(ref max))) if (Interlocked.CompareExchange(ref max, us, m) == m) break;
        }
        // (2-12-2026, paquete R) con ROCOLA_SUG_CPU=1 (las pruebas, con la maquina cargada) los tiempos son de CPU del hilo que mide y no de reloj de pared: no cuentan lo que el hilo espero
        private static readonly bool relojDeCpu = Environment.GetEnvironmentVariable("ROCOLA_SUG_CPU") == "1";
        private static readonly long FrecuenciaReloj = relojDeCpu ? 1000000000L : System.Diagnostics.Stopwatch.Frequency;
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")] private static extern unsafe int ClockGetTime(int reloj, long* ts);
        private static unsafe long CpuNs() { long* ts = stackalloc long[2]; return ClockGetTime(3, ts) == 0 ? ts[0] * 1000000000L + ts[1] : System.Diagnostics.Stopwatch.GetTimestamp(); }   // 3 = CLOCK_THREAD_CPUTIME_ID
        internal static long Ahora() { return relojDeCpu ? CpuNs() : System.Diagnostics.Stopwatch.GetTimestamp(); }
        internal static void MideDibujo(long t0) { Cuenta(ref dibujos, ref dibujoUs, ref dibujoMax, t0); }      // en el hilo de la pantalla: dibujar el panel en la imagen quieta
        internal static void MidePregunta(long t0) { Cuenta(ref preguntas, ref preguntaUs, ref preguntaMax, t0); }   // en el hilo de fondo: preguntar al motor
        internal static void CuentaHornada(bool parcial, long puntosZona, long puntosImagen)
        {
            if (parcial) { Interlocked.Increment(ref hornadasParciales); Interlocked.Add(ref puntosRehechos, puntosZona); Interlocked.Add(ref puntosParcialZona, puntosZona); Interlocked.Add(ref puntosParcialImagen, puntosImagen); }
            else { Interlocked.Increment(ref hornadasEnteras); Interlocked.Add(ref puntosRehechos, puntosImagen); }
            Interlocked.Add(ref puntosEnteros, puntosImagen);
        }
        internal static void ApuntaSimulada(long bytesDistintos)
        {
            if (bytesDistintos < 0) return;
            Interlocked.Increment(ref simuladas);
            if (bytesDistintos > 0) { Interlocked.Increment(ref simuladasMal); Interlocked.Add(ref simuladasBytes, bytesDistintos); }
        }
        internal static void CuentaIdReusado() { Interlocked.Increment(ref idsReusados); }
        internal static long IdsReusados { get { return Interlocked.Read(ref idsReusados); } }
        internal static void MideComparado(bool entera, long t0)
        {
            if (entera) Cuenta(ref enterasN, ref enterasUs, ref enterasMax, t0); else Cuenta(ref parcialesN, ref parcialesUs, ref parcialesMax, t0);
        }
        internal static void ApuntaComparacion(long bytesDistintos, bool parcial)
        {
            if (bytesDistintos < 0) { Interlocked.Increment(ref compararSinMapa); return; }
            Interlocked.Increment(ref comparados);
            if (parcial) Interlocked.Increment(ref comparadosParciales);
            if (bytesDistintos > 0) { Interlocked.Increment(ref comparadosMal); Interlocked.Add(ref comparadosBytes, bytesDistintos); }
        }
        internal static void MideSemana(long t0) { Cuenta(ref semanas, ref semanaUs, ref semanaMax, t0); }      // en el hilo de la pantalla: armar lo mas pedido de la semana
        private static string Una(string que, long n, long us, long max)
        {
            return n == 0 ? "" : que + " " + n + " veces, " + (us / (double)n / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " ms de media y " + (max / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " ms lo peor; ";
        }
        private static void Apunta()
        {
            long n = Interlocked.Read(ref dibujos) + Interlocked.Read(ref preguntas) + Interlocked.Read(ref semanas) + Interlocked.Read(ref hornadasEnteras) + Interlocked.Read(ref hornadasParciales) + Interlocked.Read(ref RocolaOsBuscador2.Esperas);
            if (n == 0) return;
            long reus = Interlocked.Read(ref idsReusados), he = Interlocked.Read(ref hornadasEnteras), hp = Interlocked.Read(ref hornadasParciales);
            RocolaOs.Apunta(Funcion, Una("dibujar el panel", Interlocked.Read(ref dibujos), Interlocked.Read(ref dibujoUs), Interlocked.Read(ref dibujoMax))
                + Una("preguntar al motor (hilo de fondo)", Interlocked.Read(ref preguntas), Interlocked.Read(ref preguntaUs), Interlocked.Read(ref preguntaMax))
                + Una("armar lo de la semana", Interlocked.Read(ref semanas), Interlocked.Read(ref semanaUs), Interlocked.Read(ref semanaMax))
                + (reus == 0 ? "" : "modelos que dijeron lo mismo y conservaron su numero " + reus + "; ")
                + (Interlocked.Read(ref RocolaOsBuscador2.Esperas) == 0 ? "" : "la pantalla espero a que el hilo de las sugerencias acabara la misma consulta " + Interlocked.Read(ref RocolaOsBuscador2.Esperas) + " veces (valio " + Interlocked.Read(ref RocolaOsBuscador2.Compartidas) + "); ")
                + (he + hp == 0 ? "" : "la imagen quieta: " + he + " hornadas enteras y " + hp + " solo del panel (cada una un " + (Interlocked.Read(ref puntosParcialImagen) == 0 ? 0 : Interlocked.Read(ref puntosParcialZona) * 100 / Interlocked.Read(ref puntosParcialImagen)) + " % de la imagen, " + (Interlocked.Read(ref puntosEnteros) == 0 ? 0 : Interlocked.Read(ref puntosRehechos) * 100 / Interlocked.Read(ref puntosEnteros)) + " % de los puntos en total contra el 100 % de siempre); ")
                + Una("rehacer la imagen entera (comparacion)", Interlocked.Read(ref enterasN), Interlocked.Read(ref enterasUs), Interlocked.Read(ref enterasMax))
                + Una("rehacer solo el panel (comparacion)", Interlocked.Read(ref parcialesN), Interlocked.Read(ref parcialesUs), Interlocked.Read(ref parcialesMax))
                + (Interlocked.Read(ref comparados) + Interlocked.Read(ref compararSinMapa) == 0 ? "" : "comparadas con la entera de siempre " + Interlocked.Read(ref comparados) + " (" + Interlocked.Read(ref comparadosParciales) + " parciales), distintas " + Interlocked.Read(ref comparadosMal) + " (" + Interlocked.Read(ref comparadosBytes) + " bytes), sin poder comparar " + Interlocked.Read(ref compararSinMapa) + "; ")
                + (Interlocked.Read(ref simuladas) == 0 ? "" : "rehacer solo el panel sobre una copia: " + Interlocked.Read(ref simuladas) + ", distintas de la entera " + Interlocked.Read(ref simuladasMal) + " (" + Interlocked.Read(ref simuladasBytes) + " bytes); "));
        }

        // Si el panel manda en esta sesion: la funcion encendida con ROCOLA_OS, y el motor nuevo del buscador (que es quien sugiere y corrige). Barato (dos busquedas en un diccionario).
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion) && RocolaOsBuscador2.Activa; } }
        // el texto de la guia de buscar (la estrella): el de siempre, o el que dice que se puede bajar a elegir lo que sale abajo (en el globo caben dos renglones: el nuevo mide lo mismo)
        internal static string Guia(string deSiempre, string conPanel) { return Activa ? conPanel : deSiempre; }
    }

    public partial class Form1
    {
        // UN RENGLON DEL PANEL y TODO EL PANEL (se arma una vez y no cambia: el hilo de fondo y el de la pantalla se pasan modelos enteros)
        private sealed class SugFila { internal string Texto, De; internal int Tipo; internal bool Corr; internal SearchItem Item; internal RocolaOsSpotifyPista Pista; }
        private sealed class SugModelo
        {
            internal string Para = "";          // la consulta (recortada) para la que se armo; «» en el de la semana
            internal int Gen;                   // la generacion de los indices del motor con la que se armo (si cambia, ya no vale)
            internal int Id;                    // numero de modelo (entra en la firma de la imagen)
            internal bool Semana;               // lo mas pedido de la semana (sin escribir nada)
            internal bool Amb;                  // «¿Quisiste decir?» (hay correccion)
            internal bool Oculto;               // no se dibuja nada (sin indice aun, o sin ninguna pedida en la semana)
            internal bool Juntas;               // (FV4, F21) «Quienes pidieron esta tambien pidieron» (RocolaOs.PedidasVista.cs): se pide como las de la semana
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
                    // (2-12-2026, R2) un modelo que dice LO MISMO que el publicado no estrena numero: el numero entra en la firma de la imagen quieta y uno nuevo la haria
                    // rehacer sin que se viera nada distinto (pasa tras cada respuesta de Spotify: sube la generacion del diccionario y el panel se vuelve a preguntar)
                    RocolaOsSugReusaId(Volatile.Read(ref listo), m);
                    Volatile.Write(ref listo, m);
                }
            }
        }

        // si el modelo nuevo dice lo mismo que el publicado, conserva su numero (true)
        private static bool RocolaOsSugReusaId(SugModelo antes, SugModelo nuevo)
        {
            if (antes == null || !RocolaOsSugIguales(antes, nuevo)) return false;
            nuevo.Id = antes.Id; RocolaOsSugerencias.CuentaIdReusado();
            return true;
        }
        // (las pruebas, R2) null si todo bien, o lo que fallo; pide el motor con el indice del disco puesto (RocolaOsBuscador2.PonLocal)
        internal static string RocolaOsSugPruebaIds()
        {
            SugModelo a = RocolaOsSugConstruye("tigres"), b = RocolaOsSugConstruye("tigres");
            if (a.Id == b.Id) return "dos modelos pedidos aparte salieron con el mismo numero";
            if (!RocolaOsSugIguales(a, b)) return "la misma consulta dio dos modelos distintos";
            int idA = a.Id;
            if (!RocolaOsSugReusaId(a, b) || b.Id != idA) return "un modelo igual al publicado no conservo su numero";
            SugModelo c = RocolaOsSugConstruye("tigre");
            if (RocolaOsSugReusaId(b, c) || c.Id == idA) return "otra consulta (aunque diga casi lo mismo) conservo el numero";
            // la generacion sube (lo aprendido de Spotify cambia) y el panel de la misma consulta dice lo mismo: conserva el numero y la generacion nueva
            RocolaOsBuscador2Dic.OlvidaAprendido();
            RocolaOsBuscador2.Aprende(new List<B2Aprendido> { new B2Aprendido { Tipo = 2, Nombre = "Cancion de Fuera Sin Parecido", De = "Otro Artista Lejano" } });
            SugModelo d = RocolaOsSugConstruye("tigres");
            if (d.Gen == a.Gen) return "la generacion no subio al aprender";
            if (!RocolaOsSugReusaId(a, d) || d.Id != idA) return "con otra generacion y los mismos renglones no conservo el numero";
            // un renglon distinto (lo aprendido da una sugerencia nueva para la consulta) estrena numero
            RocolaOsBuscador2.Aprende(new List<B2Aprendido> { new B2Aprendido { Tipo = 0, Nombre = "Los Tigres de Otro Lado", De = null } });
            SugModelo e = RocolaOsSugConstruye("tigres");
            if (RocolaOsSugIguales(d, e)) return "se esperaba un renglon nuevo con lo aprendido (la prueba no sirve)";
            if (RocolaOsSugReusaId(d, e) || e.Id == d.Id) return "un modelo con otros renglones conservo el numero";
            RocolaOsBuscador2Dic.OlvidaAprendido();
            return null;
        }

        // dos modelos que se ven igual: la misma consulta y todo lo que se dibuja de ellos (la cabecera, el tipo de panel, la linea de la correccion y cada renglon)
        // (la generacion y el numero no cuentan: son lo que se quiere dejar de cambiar sin motivo)
        private static bool RocolaOsSugIguales(SugModelo a, SugModelo b)
        {
            if (a == null || b == null) return false;
            if (a.Para != b.Para || a.Semana != b.Semana || a.Amb != b.Amb || a.Oculto != b.Oculto || a.Cab != b.Cab || a.Nombre != b.Nombre || a.Escribiste != b.Escribiste) return false;
            if (a.Filas.Length != b.Filas.Length) return false;
            for (int i = 0; i < a.Filas.Length; i++)
            {
                SugFila x = a.Filas[i], y = b.Filas[i];
                if (x.Texto != y.Texto || x.De != y.De || x.Tipo != y.Tipo || x.Corr != y.Corr || !ReferenceEquals(x.Item, y.Item)) return false;
            }
            return true;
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
            while (filas.Count > RocolaOsFv3.SugMax(RocolaOsBuscador2.MaxSugerencias)) filas.RemoveAt(filas.Count - 1);   // (la 55, FV3, F14) con el teclado facil, tres renglones grandes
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
        private object rocolaOsSugFichaObj; private int rocolaOsSugFichaIdx, rocolaOsSugFichaVer; private bool rocolaOsSugFichaHay, rocolaOsSugFichaLib, rocolaOsSugFichaSp, rocolaOsSugFichaExp; private long rocolaOsSugSemanaMs;
        // el modelo de la semana puesto al dia (en el hilo de la pantalla): se rehace solo si cambio lo pedido o el indice; mira como mucho cada 0,5 s
        // (4-12-2026, encargo SV) UNA SOLA LISTA: lo tuyo y lo de Spotify mezclados por veces (RocolaOsSpDisp.Mezcla); lo de Spotify sale de su memoria de 7 dias
        // (RocolaOs.SpotifyVistaForm.cs), solo si Spotify puede tocar y, con «Ocultar las canciones explicitas», sin las explicitas ni las que no se sabe
        private SugModelo RocolaOsSugSemanaAlDia(SugModelo actual)
        {
            long ahora = Environment.TickCount64;
            if (actual != null && actual.Semana && ahora - rocolaOsSugSemanaMs < 500) return actual;
            rocolaOsSugSemanaMs = ahora;
            long t0 = RocolaOsSugerencias.Ahora();
            object ficha;
            try { ficha = RocolaOsCuentaTop(nocheCuenta); } catch { ficha = null; }
            bool conSpotify = RocolaOsSpSemanaOfrece();
            // (la ficha: la suma de la semana, que es otro objeto cuando cambia lo pedido, el indice del buscador con su largo, y lo de Spotify: su memoria, si se ofrece y lo explicito)
            // (la 55, B12) la clave en campos, no en un arreglo de objetos con sus enteros y booleanos empaquetados: se miraba cada 0,5 s con el buscador abierto
            int cIdx = searchIndex.Count, cVer = RocolaOsSpSemanaVersion(); bool cExp = RocolaOsSpotifyExplicitas.Encendida;
            if (actual != null && actual.Semana && rocolaOsSugFichaHay && ReferenceEquals(rocolaOsSugFichaObj, ficha) && rocolaOsSugFichaIdx == cIdx && rocolaOsSugFichaLib == libBuilding
                && rocolaOsSugFichaVer == cVer && rocolaOsSugFichaSp == conSpotify && rocolaOsSugFichaExp == cExp) return actual;
            rocolaOsSugFichaObj = ficha; rocolaOsSugFichaIdx = cIdx; rocolaOsSugFichaLib = libBuilding; rocolaOsSugFichaVer = cVer; rocolaOsSugFichaSp = conSpotify; rocolaOsSugFichaExp = cExp; rocolaOsSugFichaHay = true;
            SugModelo m = new SugModelo { Semana = true, Cab = "LO MÁS PEDIDO DE LA SEMANA", Id = Interlocked.Increment(ref sugIds), Gen = RocolaOsBuscador2.Generacion };
            List<SugFila> filas = new List<SugFila>(5);
            try
            {
                Dictionary<string, int> veces; Dictionary<string, long> orden;
                List<SearchItem> items = RocolaOsSugPedidas(5, out veces, out orden);
                List<RocolaOsSpDisp.Cand> cands = new List<RocolaOsSpDisp.Cand>(10);
                Dictionary<string, SugFila> porId = new Dictionary<string, SugFila>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < items.Count; i++)
                {
                    SearchItem it = items[i]; Track t = it.TrackRef;
                    string titulo = !string.IsNullOrEmpty(t.Title) ? RocolaOsB2Nombre(it) : (it.Display ?? "");   // (sin su numero de pista, como lo da el motor)
                    string artista = !string.IsNullOrEmpty(t.Artist) ? t.Artist : (it.AlbumRef != null ? (it.AlbumRef.Artist ?? "") : "");
                    int n; long o; veces.TryGetValue(t.Path, out n); orden.TryGetValue(t.Path, out o);
                    porId[t.Path] = new SugFila { Texto = titulo, De = RocolaOsD59bQuien(it.AlbumRef, t, artista), Tipo = 2, Item = it };
                    cands.Add(new RocolaOsSpDisp.Cand { Id = t.Path, Veces = n, Orden = o, Spotify = false });
                }
                if (conSpotify) RocolaOsSpSemanaCandidatos(5, cands, porId);
                List<RocolaOsSpDisp.Cand> top = RocolaOsSpDisp.Mezcla(cands, RocolaOsFv3.SugMax(5));
                for (int i = 0; i < top.Count; i++) { SugFila fi; if (porId.TryGetValue(top[i].Id, out fi)) filas.Add(fi); }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsSugerencias.Funcion, "semana", ex); filas.Clear(); }
            m.Filas = filas.ToArray();
            m.Oculto = filas.Count == 0;   // (ninguna pedida: el panel no se dibuja)
            RocolaOsSugerencias.MideSemana(t0);
            return m;
        }
        // las `max` mas pedidas de la semana que siguen en la biblioteca, de mas a menos (como PedidasHoy, que lo hace con las de la noche)
        private List<SearchItem> RocolaOsSugPedidas(int max, out Dictionary<string, int> veces, out Dictionary<string, long> orden)
        {
            List<SearchItem> res = new List<SearchItem>();
            veces = RocolaOsCuentaTop(nocheCuenta); orden = RocolaOsOrdenTop(nocheOrden);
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
