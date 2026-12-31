// LAS CADENAS DE SONIDO NUEVAS: EL MARCO (plan aprobado por el dueno el 27-11-2026, CADENA_NUEVA.md; lo hecho, CADENA_NUEVA_A.md).
// «Vamos a disenar una nueva cadena de audio [...] Las nuevas tendras como meta exprimir al maximo el formato mp3, que suenen lo mejor posible y
// con volumen constante, no quiero ninguna tecnica de procesamiento si esta hace que el volumen fluctue en tiempo real». (Conviveron con la de
// XP hasta el 28-11-2026; desde entonces SON LAS UNICAS: la cadena vieja se borro y nadie elige cual suena, ver abajo.)
//
// LAS FUNCIONES DE ROCOLA OS:
//   cadena_nueva  (28-11-2026, el dueno: «Elimina la cadena de sonido anterior y tambien el modo billar anterior, yo se que esta cadena de sonido
//                 nueva sera mejor»; CADENA_NUEVA.md, «La cadena vieja borrada») SIEMPRE: con ROCOLA_OS=1 es la unica cadena (la A; con el modo
//                 billar guardado, la B) y su clave «cadena_nueva=» se ignora (Siempre, RocolaOs.cs); con ROCOLA_OS=lista (pruebas), si la nombra.
//                 Sus claves: nivel_lufs (T, -18 de fabrica), techo_dbtp (C, -1), agudos_mp3 (el DSEE y el relleno de huecos, apagado) y
//                 tono_parejo (el EQ automatico fijo por cancion, apagado), todas desde la siguiente cancion (Ctrl+F3 -> Sonido y Bocinas). Al arrancar,
//                 los datos de la cadena vieja que ya nadie lee van a la papelera de Archivos (Ctrl+F3 -> Archivos; RocolaOs.CadenaVieja.cs).
//   medida_nueva  (encendida de fabrica: solo mide, y solo si la cadena nueva suena o alguien la pide) la tabla rocola_medida_nueva.txt, la
//                 medida al entrar a la cola y el repaso de fondo (RocolaOs.MedidaTabla.cs).
//
// LOS GANCHOS (g460-g479; el manifiesto, RocolaOs/GANCHOS.tsv):
//   g460  Codigo/Form1.Sonido.cs, ArmaCadena: con la cadena nueva, la cadena de esta cancion la arma RocolaOsCadenaNueva (aqui) y XP no; sin
//         ella (o si algo falla al armarla), null y la de XP tal cual. Lo usan el arranque de siempre y el relevo sin pausa.
//   g461  Codigo/Form1.SinPausa.cs, SigueA: el disco continuo entre dos cadenas nuevas lo hace el marco (cada pieza con la suya); entre una
//         nueva y una de XP no se hereda nada (empiezan de cero, como con fundido).
//   g462  Codigo/Form1.Sonido.cs, OpenAudio: con la cadena nueva, un MP3 se abre en coma flotante (RocolaOs.CadenaNuevaMp3.cs) con su sin
//         huecos y saltar los silencios largos de XP por fuera; si no se puede, null y lo de XP.
// Sin ROCOLA_OS o con la cadena nueva apagada, los tres devuelven lo de XP: bit a bit como hoy.
//
// LA CADENA A (§2): leer en coma flotante y sin huecos -> dos canales -> [la entrada: el pulso] -> el zumbido (QuitaZumbido de XP, si se
// midio) -> los arreglos fijos -> [agudos_mp3: el DSEE; el relleno de huecos va en el descompresor] -> [tono_parejo] -> los graves al centro
// -> [la medida en vivo, si no se midio antes] -> el ecualizador del dueno (memoria normal, sin preganancia) -> LA GANANCIA x la noche -> el
// corte del grave de noche y los graves de noche de XP -> el fundido de XP -> la salida de siempre (o la nueva del otro agente).
// LA B (§3): lo mismo hasta los arreglos; despues RocolaOsCadenaB.Arma (las piezas del billar; mientras no esten, de paso) -> el ecualizador
// del dueno (memoria del billar) -> la ganancia (medida con la B) -> la noche (sus graves de 120 Hz y su volumen; su corte de 80 Hz no: va
// dentro del paso alto de las piezas del billar) -> el fundido -> la salida.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsCadenasNuevas
    {
        internal const string Nombre = "cadena_nueva", Medida = "medida_nueva";
        internal const string ClaveNivel = "nivel_lufs", ClaveTecho = "techo_dbtp", ClaveAgudos = "agudos_mp3", ClaveTono = "tono_parejo";
        internal const float GravesCentroHz = 120f;
        internal const double GananciaMaxDb = 20.0, GananciaMinDb = -40.0;

        // ¿SUENA LA NUEVA? Con ROCOLA_OS=1, siempre (28-11-2026: es la unica); con una lista (pruebas), si la nombra. (Sin ROCOLA_OS, hasta la
        // fase 2 de «La cadena vieja borrada», CADENA_NUEVA.md, la de XP.)
        internal static bool Suena { get { return RocolaOs.Encendida(Nombre); } }   // (siempre: tambien sin ROCOLA_OS, es «del sonido»)
        internal static double T { get { int v = RocolaOs.AjusteEntero(ClaveNivel); return v >= -30 && v <= -6 ? v : -18; } }
        internal static double CBase { get { int v = RocolaOs.AjusteEntero(ClaveTecho); return v >= -20 && v <= 0 ? v : -1; } }   // (55, TEC) el techo que dice la hoja (techo_dbtp)
        internal static double C { get { return RocolaOsTecnicasC.TechoEfectivo(CBase); } }   // (55, TEC) con la tecnica 10 encendida, el menor de ese y el tope medido
        internal static bool Agudos { get { return RocolaOs.AjusteSiNo(ClaveAgudos); } }
        internal static bool Tono { get { return RocolaOs.AjusteSiNo(ClaveTono); } }
        internal static long Armadas, Fallos, Flotantes, Respaldos, SinLimitador;
        // (las pruebas) ROCOLA_CN_FALLA=armar: la cadena nueva falla al armarse (para ver el respaldo minimo, a6)
        internal static readonly bool FallaPrueba = Environment.GetEnvironmentVariable("ROCOLA_CN_FALLA") == "armar";
        // (la 59, punto 26, las pruebas) ROCOLA_CN_FALLA_LEER=TEXTO: las MP3 cuyo nombre lleve ese texto fallan al leer a los 2 s de musica (una
        // IOException, como un disco que deja de contestar a media cancion; RocolaOsFuenteFlotante, RocolaOs.CadenaNuevaMp3.cs)
        internal static readonly string FallaLeer = Environment.GetEnvironmentVariable("ROCOLA_CN_FALLA_LEER");
        internal static string Ultima = "";
        internal static void Apunta(string que) { RocolaOs.Apunta(Nombre, que); }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraCadenaNueva()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsCadenasNuevas.Nombre,
                Que = "la cadena de sonido nueva, la unica (la A; con el modo billar, la B); sus ajustes en Ctrl+F3 -> Sonido (agudos, tono parejo, copias), Bocinas (nivel y tope de los picos) y Billar",
                DeFabrica = true, Siempre = true, Sonido = true,
                Arranca = f => RocolaOsCadenaVieja.Arranca(),
                Latido = f => { f.RocolaOsLatidoAprendida(); f.RocolaOsLatidoTresFallas(); f.RocolaOsEqAutoLatido(); f.RocolaOsBillar2Latido(); },   // (4-12-2026, encargo N) la estimacion de las sin medir ya aprendida antes de que se pida una (RocolaOs.CadenaNuevaEstima.cs); (la 59, punto 26) tras 3 fallas seguidas, seguir con la cola (RocolaOs.TresFallas.cs)
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.Entero(RocolaOsCadenasNuevas.ClaveNivel, -18, -30, -6, true, "cadena nueva: la sonoridad a la que va cada cancion (LUFS, BS.1770); desde la siguiente cancion"),
                    RocolaOsClave.Entero(RocolaOsCadenasNuevas.ClaveTecho, -1, -20, 0, true, "cadena nueva: el techo del pico real (dBTP); las que no caben quedan mas bajas; desde la siguiente cancion"),
                    RocolaOsClave.SiNo(RocolaOsCadenasNuevas.ClaveAgudos, false, true, "cadena nueva (A): los agudos y los huecos del MP3 (el DSEE y el relleno de huecos R1); decide la prueba ciega"),
                    RocolaOsClave.SiNo(RocolaOsCadenasNuevas.ClaveTono, false, true, "cadena nueva (A): el tono parejo por cancion (el EQ automatico fijo, suave, +-3 dB); decide la prueba ciega"),
                },
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsCadenasNuevas.Medida,
                Que = "la medida nueva de cada cancion para la cadena nueva (BS.1770 y pico real, rocola_medida_nueva.txt); solo trabaja si la cadena nueva suena",
                DeFabrica = true, Sonido = true,
                Arranca = f => RocolaOsMedidaTrabajo.Arranca(),
                Latido = f => f.RocolaOsLatidoMedida(),
                Vivo = (f, sb) => f.RocolaOsVivoCadenaNueva(sb),
                ParaAlCerrar = r => RocolaOsMedidaTrabajo.Para(),
            });
            RocolaOsOrdenes.Si("--prueba-cadena-nueva", RocolaOsCadenaNuevaPrueba.Corre);
        }

        // LA CADENA YA ARMADA (lo que el marco necesita de cada cancion, ademas de la CadenaCancion de XP)
        private sealed class RocolaOsArmada
        {
            internal RocolaOsReceta Receta;
            internal QuitaZumbido Zumbido;
            internal RocolaOsQuitaZumbidoMas ZumbidoMas;   // (55, TEA) la tecnica 23

            internal GraveMono NocheCorte;
            internal SalaLocal NocheGraves;
            internal RocolaOsPiezaEntrada Entrada;
            internal RocolaOsMedidorVivo Vivo;
            internal RocolaOsGananciaPieza Ganancia;
            internal RocolaOsEqDuenoPieza EqDueno;
            internal Track Original; internal bool Sombra, Copia;   // (la 59) para rehacer la ganancia al prender o apagar el ecualizador automatico
            internal bool Seguida, Auto0, Noche0, Noche; internal int[] Barras0; internal double Ganancia0, Golpes0;   // como se armo (RocolaOs.EqAuto.cs)
            internal RocolaOsMedidorVivo Pico;   // (la 59, pico_real) Spotify: el medidor de su pico real
            internal SpectralTap Sbr;      // el DSEE de agudos_mp3 (a7 del 28-11-2026: aqui y no en CadenaCancion.Sbr, que XP enciende y apaga)
            internal float SbrCorteHz;     // su corte fijo, el de la cancion
            internal bool Respaldo;        // la nueva minima (a6): leer, ganancia fija, noche, fundido
            internal string Fuente = "";   // como se abrio (coma flotante, sin huecos...)
        }
        private static readonly ConditionalWeakTable<CadenaCancion, RocolaOsArmada> rocolaOsArmadas = new ConditionalWeakTable<CadenaCancion, RocolaOsArmada>();
        private static RocolaOsArmada RocolaOsArmadaDe(CadenaCancion c) { RocolaOsArmada a; return c != null && rocolaOsArmadas.TryGetValue(c, out a) ? a : null; }

        // ---------------------------------------------------------------- g462: el MP3 en coma flotante
        private IAudioSource RocolaOsCadenaNuevaAbre(string path, string original, FuenteMedida inicio)
        {
            if (!RocolaOsCadenasNuevas.Suena || path == null) return null;
            // P3 (28-11-2026): la mejor copia de esta, si la hay (RocolaOs.CadenaNuevaCopias.cs); P10: con la rocola callada, esperar su medida
            RocolaOsEsperaLasDelSonido(path);   // (la 67) la primera, con las tablas ya leidas (RocolaOs.Arranque67.cs)
            string copia = RocolaOsCopiaAlAbrir(path);
            RocolaOsEsperaLaMedida(path, copia ?? path);
            if (copia != null) { IAudioSource c = RocolaOsAbreCopia(path, copia); if (c != null) return c; }
            if (!path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return null;
            RocolaOsFuenteFlotante f = null;
            try
            {
                bool agudos = RocolaOsCadenasNuevas.Agudos && !localAuto;   // (solo la A)
                f = new RocolaOsFuenteFlotante(path, agudos, true, null, RocolaOsFichas.Valida(path));   // (la tapa de sus tramos rotos: RocolaOs.MedidaMp3.cs)
                IAudioSource s = SellaFuenteAudio(original, inicio, ComoEstereo(f));
                string como;
                s = RocolaOsSinHuecos(path, s, out como);
                Interlocked.Increment(ref RocolaOsCadenasNuevas.Flotantes);
                s = SinSilencios(path, s);
                rocolaOsComoSeAbrio.AddOrUpdate(s, RocolaOsDescompresorFlotante.Motor + ", sin huecos: " + como + (f.ConRelleno ? ", con el relleno de huecos" : "") + (f.Reconstruido ? ", reconstruido a una sola frecuencia (traia cuadros de otra)" : "") + RocolaOsTapaTexto(f.Tapa));
                return s;
            }
            catch (Exception ex)
            {
                if (f != null) { try { f.Dispose(); } catch { } }
                RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "abrir en coma flotante " + Path.GetFileName(path) + " (suena con el lector de XP)", ex);
                return null;
            }
        }
        // como se abrio cada lector de la cadena nueva (el mismo objeto que llega a ArmaCadena); uno que no este aqui lo abrio XP (16 bits)
        private static readonly ConditionalWeakTable<IAudioSource, string> rocolaOsComoSeAbrio = new ConditionalWeakTable<IAudioSource, string>();

        // ---------------------------------------------------------------- g461: el disco continuo
        private static bool RocolaOsCadenaNuevaSigue(CadenaCancion nueva, CadenaCancion vieja)
        {
            RocolaOsArmada an = RocolaOsArmadaDe(nueva), av = RocolaOsArmadaDe(vieja);
            if (an == null && av == null) return false;   // las dos de XP: lo de XP
            if (an == null || av == null) return true;    // una de cada: nada se hereda
            try
            {
                List<IRocolaOsPieza> pn = an.Receta.Piezas, pv = av.Receta.Piezas;
                RocolaOsSiguePiezas(pn, pv);
                if (an.Zumbido != null && av.Zumbido != null) an.Zumbido.Sigue(av.Zumbido);
                if (an.ZumbidoMas != null && av.ZumbidoMas != null) an.ZumbidoMas.Sigue(av.ZumbidoMas);   // (55, TEA)
                if (an.NocheCorte != null && av.NocheCorte != null) an.NocheCorte.Sigue(av.NocheCorte);
                if (an.NocheGraves != null && av.NocheGraves != null) an.NocheGraves.Sigue(av.NocheGraves);
                // convertidas a la frecuencia de la salida de hoy (a5: sin el limitador de XP detras): el convertidor sigue al de la anterior
                if (nueva.Conversion != null && vieja.Conversion != null) nueva.Conversion.Sigue(vieja.Conversion);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "el disco continuo", ex); }
            return true;
        }

        // LA PREPARADA SE RETIRA SIN EMPEZAR (gancho g463, SiguienteConElInterruptor de SinSilencios.cs, antes de soltar su lector): la que suena ya no
        // lee su principio para el disco continuo exacto del billar (RocolaOsBillar2Tramo.Retira; si ya lo leyo, la siguiente que se arme empalma)
        private static void RocolaOsCadenaNuevaNoSigue(CadenaCancion p)
        {
            RocolaOsArmada a = RocolaOsArmadaDe(p); if (a == null) return;
            try { foreach (IRocolaOsPieza x in a.Receta.Piezas) { RocolaOsBillar2Tramo t = x as RocolaOsBillar2Tramo; if (t != null) t.Retira(); RocolaOsA441 c = x as RocolaOsA441; if (c != null) c.NoSigue(); } }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "retirar la siguiente", ex); }
        }

        // cada pieza de la nueva con la de la vieja del MISMO tipo y el mismo orden entre las de su tipo (una medida en vivo o un tono parejo de mas en
        // una de las dos no descoloca a las demas). Al preparar el relevo (antes de que la vieja acabe): las piezas del billar lo usan para el
        // disco continuo exacto (CADENA_NUEVA.md §8.2); las del marco lo toman en su primera lectura.
        internal static void RocolaOsSiguePiezas(List<IRocolaOsPieza> nuevas, List<IRocolaOsPieza> viejas)
        {
            Dictionary<Type, int> usadas = new Dictionary<Type, int>();
            foreach (IRocolaOsPieza p in nuevas)
            {
                Type t = p.GetType(); int k; usadas.TryGetValue(t, out k); usadas[t] = k + 1;
                int vistos = 0;
                foreach (IRocolaOsPieza v in viejas) if (v.GetType() == t && vistos++ == k) { p.Sigue(v); break; }
            }
        }

        // ---------------------------------------------------------------- g460: la cadena de esta cancion
        private CadenaCancion RocolaOsCadenaNueva(Track t, IAudioSource source, bool iaMejorada, double saltadoSeg)
        {
            if (t == null || source == null || t.Path == null) throw new InvalidOperationException("una cancion sin lector o sin ruta");   // (la cadena nueva es la unica: la de XP se borro el 28-11-2026)
            string porque;
            try
            {
                if (source.WaveFormat.Channels == 2 && source.WaveFormat.SampleRate >= 8000)
                {
                    long arma0 = System.Diagnostics.Stopwatch.GetTimestamp(), armaCpu0 = RocolaOsProcesadorHiloNs(); int armaGc0 = GC.CollectionCount(0);
                    CadenaCancion armada = RocolaOsArmaNueva(t, source, saltadoSeg);
                    double armaMs = (System.Diagnostics.Stopwatch.GetTimestamp() - arma0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                    if (armaMs >= 20) RocolaOs.Apunta(RocolaOsCadenasNuevas.Nombre, "armar la cancion tardo " + (int)armaMs + " ms (la pantalla espera)" + RocolaOsArmaPasosTexto(arma0) + "; procesador " + ((RocolaOsProcesadorHiloNs() - armaCpu0) / 1000000) + " ms, limpiezas dentro " + (GC.CollectionCount(0) - armaGc0));   // (la 59: para ver los tirones en el bar; la 67: si fue cuenta o espera)
                    return armada;
                }
                porque = source.WaveFormat.Channels + " canales a " + source.WaveFormat.SampleRate + " Hz";
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref RocolaOsCadenasNuevas.Fallos);
                RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "armar la cadena nueva de " + Path.GetFileName(t.Path) + " (suena con el respaldo minimo, a su nivel)", ex);
                porque = "fallo al armar: " + ex.GetType().Name;
            }
            // EL RESPALDO (a6 del 28-11-2026): nunca la de XP (4 a 9 dB mas fuerte que T): la nueva minima, que respeta el nivel
            return RocolaOsArmaMinima(t, source, saltadoSeg, porque);
        }

        // LA NUEVA MINIMA: leer -> [el pulso] -> la ganancia fija estimada (lo medido de la cancion sin lo de despues, o la estimacion de las tablas
        // viejas, o lo de una sin nada) con la noche del reloj -> el fundido de XP. Cada paso con su red: lo que falle se salta (sin pulso, sin
        // fundido) y la ganancia, si no se puede estimar, la de una cancion de -8 LUFS y +3 dBTP. null solo si ni eso (la de XP).
        private CadenaCancion RocolaOsArmaMinima(Track t, IAudioSource source, double saltadoSeg, string porque)
        {
            try
            {
                Interlocked.Increment(ref RocolaOsCadenasNuevas.Respaldos);
                try { RocolaOsPublicaNoche(FactorNoche()); } catch { }
                RocolaOsReceta r = new RocolaOsReceta();
                try { r.Cadena = localAuto ? 'B' : 'A'; } catch { }
                r.Ruta = t.Path; r.Tasa = source.WaveFormat.SampleRate;
                ISampleProvider x = source;
                try { x = RocolaOsA441Pon(source, r, true); } catch { x = source; r.Tasa = source.WaveFormat.SampleRate; }   // (P6: tambien a 44,1 kHz)
                double g;
                try { g = RocolaOsGananciaMinima(r, t.Path); }
                catch { g = RocolaOsG(-8.0, RocolaOsEstimaPicoDb); r.Como = "sin poder estimar: -8 LUFS y +3 dBTP supuestos"; }
                r.GananciaDb = g;
                CadenaCancion c = new CadenaCancion();
                c.Cancion = t; c.Lector = source; c.MedidaRuta = null; c.EqRuta = null;
                try { c.Fuente = FuenteDeLector(t.Path, source); } catch { }
                RocolaOsArmada arm = new RocolaOsArmada { Receta = r, Respaldo = true, Fuente = "respaldo minimo (" + porque + ")" };
                if (x.WaveFormat.Channels == 2) { try { arm.Entrada = r.Anota(new RocolaOsPiezaEntrada(x, this, false)); x = arm.Entrada; } catch { } }
                arm.Ganancia = r.Anota(new RocolaOsGananciaPieza(x, this, g)); x = arm.Ganancia;
                FadeProvider f;
                try { f = RocolaOsFundido(x, source, t, saltadoSeg); }
                catch { f = new FadeProvider(x, 0, 0, 0, FadeProvider.EntradaSeg); }
                c.Fundido = f; c.Salida = f; c.Retardo = 0;
                rocolaOsArmadas.AddOrUpdate(c, arm);
                Interlocked.Increment(ref RocolaOsCadenasNuevas.Armadas);
                string linea = r.Cadena + " " + Path.GetFileName(t.Path) + ": RESPALDO MINIMO (" + porque + "): ganancia " + g.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " dB (" + r.Como + ")";
                RocolaOsCadenasNuevas.Ultima = linea;
                RocolaOsCadenasNuevas.Apunta(linea);
                return c;
            }
            catch (Exception ex)
            {
                RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "el respaldo minimo de " + Path.GetFileName(t.Path) + " (suena con la de XP)", ex);
                return null;
            }
        }
        // la ganancia del respaldo: lo medido de la cancion (sin el EQ del dueno, que el respaldo no lleva), Spotify la 1.a vez, o las tablas viejas
        private double RocolaOsGananciaMinima(RocolaOsReceta r, string ruta)
        {
            RocolaOsMedidaNueva m = RocolaOsMedidaTabla.Valida(ruta, r.Cadena);
            if (m != null && m.Alg == RocolaOsMedidaNueva.Algoritmo)
            {
                if (m.Muda) { r.Como = "medida: muda"; return 0.0; }
                r.Como = "medida " + RocolaOsD1(m.Lufs) + " LUFS, " + RocolaOsD1(m.TpDb) + " dBTP";
                return RocolaOsAnota(r, m.Lufs, m.TpDb, m.PicosEq, 0, 0);
            }
            double l, tp; string como;
            if (ruta.StartsWith("spotify:", StringComparison.Ordinal)) { RocolaOsSpotifyEstimada(r, out l, out tp, out como); r.Como = "Spotify la primera vez: " + como; }
            else { bool[] deB = new bool[1]; RocolaOsEstimaVieja(ruta, out l, out tp, out como, r.Cadena, deB); RocolaOsEstimaParaB(r, ruta, ref l, ref tp, ref como, deB[0]); r.Como = "sin medir: " + como; }
            return RocolaOsAnota(r, l, tp, null, 0, 0);
        }

        // ---------------------------------------------------------------- a8: la noche del reloj de la pantalla al hilo del sonido
        // La publica el reloj de la pantalla cada vuelta (PublicaNoche, gancho g466) y la cadena al armarse (por si aun no dio la primera vuelta);
        // la pieza de la ganancia solo la lee (antes llamaba a FactorNoche desde el hilo del sonido, que la primera vez corria MetaNoche: la hora y
        // campos de la pantalla). La rampa de una hora no cambia: es la de XP, publicada tal cual.
        internal static volatile float RocolaOsNocheAhora = 1f;
        internal static void RocolaOsPublicaNoche(float f) { RocolaOsNocheAhora = (f > 0f && f <= 4f) ? f : 1f; RocolaOsGolpes.MiraElReloj(); }

        // ---------------------------------------------------------------- a5: la conversion de frecuencia de la salida de hoy, sin limitador
        // (gancho g464 en ConvierteSalida; g465 en AFrecuenciaDeLaTarjeta). Cuando XP convierte de frecuencia (frecuencia_salida= o el relevo de
        // una de otra frecuencia) con la salida de hoy, pone detras su limitador de pico real (techo 0,88): con una cadena nueva, el convertidor
        // solo (la ganancia ya deja el pico real bajo el techo). Con la salida nueva XP ya no convierte (g441, g445). true si se hizo.
        private static bool RocolaOsConvierteSinLimitador(CadenaCancion c, RemuestreoContinuo r)
        {
            if (c == null || r == null) return false;
            c.Salida = r; c.Retardo = 0; c.Conversion = r;
            Interlocked.Increment(ref RocolaOsCadenasNuevas.SinLimitador);
            return true;
        }

        // ---------------------------------------------------------------- a7 + B3: el corte exacto del DSEE de agudos_mp3 (ganchos g467 y g562)
        // B3 (29-11-2026): usa el corte exacto medido del MP3 (ficha CorteMp3Hz, acotado por la tasa original para 22/32 kHz) y gradua la intensidad
        // fija por cancion (1,0 en MP3 de 22/32 kHz o corte <= 15 kHz; baja suave de 15 a 18,5 kHz; apagado desde 18,5 kHz en 44,1/48 kHz).
        internal const float RocolaOsDseeTopeHz = 18500f;
        private sealed class RocolaOsDseeInfo { internal float CorteHz, Escala; }
        private static readonly ConditionalWeakTable<SpectralTap, RocolaOsDseeInfo> rocolaOsDseeFijo = new ConditionalWeakTable<SpectralTap, RocolaOsDseeInfo>();
        internal static float RocolaOsDseeEscalaPara(float corteHz, int tasaOrig)
        {
            if (!(corteHz > 3500f)) return 0f;
            if (tasaOrig > 0 && tasaOrig <= 32000) return 1f;
            if (corteHz >= RocolaOsDseeTopeHz) return 0f;
            if (corteHz <= 15000f) return 1f;
            if (corteHz <= 17500f) return 1f - 0.22f * (corteHz - 15000f) / 2500f;
            return 0.78f - 0.33f * (corteHz - 17500f) / 1000f;
        }
        private static void RocolaOsDseeFija(SpectralTap t, float hz, int tasaOrig = 0)
        {
            if (t == null || !(hz > 0f)) return;
            float esc = RocolaOsDseeEscalaPara(hz, tasaOrig);
            rocolaOsDseeFijo.AddOrUpdate(t, new RocolaOsDseeInfo { CorteHz = hz, Escala = esc > 0f ? esc : 1f });
        }
        // En PreparaCorteGrupo de SpectralTap (g467): con un corte fijo, ese y no el que sigue a la musica ventana a ventana. false (lo de XP) si no tiene.
        private static bool RocolaOsDseeCorteFijo(SpectralTap t, ref float cutHz, ref int corteRecreado, float binHz)
        {
            RocolaOsDseeInfo info;
            if (!rocolaOsDseeFijo.TryGetValue(t, out info)) return false;
            cutHz = info.CorteHz; corteRecreado = (int)(info.CorteHz / binHz);
            return true;
        }
        // En Regenerate de SpectralTap (g562): aplica la escala fija por cancion de B3 a ganHoy (sin variar nunca en tiempo real).
        private static void RocolaOsDseeEscala(SpectralTap t, float[] ganHoy, int cut, int topBin)
        {
            RocolaOsDseeInfo info;
            if (t == null || ganHoy == null || !rocolaOsDseeFijo.TryGetValue(t, out info) || info.Escala == 1f) return;
            float esc = info.Escala;
            int n = Math.Min(ganHoy.Length - 1, topBin - cut);
            for (int i = 0; i <= n; i++) ganHoy[i] *= esc;
        }
        // el corte exacto de una cancion (B3): prioridad al corte del MP3 en su ficha (CorteMp3Hz; si el espectro PCM corta mucho mas abajo, p. ej.
        // falso 320, manda el menor), si no la medida nueva, la ficha o rocola_eq.txt; en 22/32 kHz se acota a su Nyquist real (y sirve incluso sin medir).
        internal static float RocolaOsCorteExacto(RocolaOsFicha f, RocolaOsMedidaNueva med, int tasaOrig, out int tasaReal)
        {
            tasaReal = f != null && f.Tasa > 0 ? f.Tasa : tasaOrig;
            float corte = 0f;
            if (f != null && f.CorteMp3Hz > 100f)
            {
                corte = f.CorteMp3Hz;
                if (f.CorteHz > 100f && f.CorteHz < corte - 1000f) corte = f.CorteHz;
            }
            else if (med != null && med.CorteHz > 100f) corte = med.CorteHz;
            else if (f != null && f.CorteHz > 100f) corte = f.CorteHz;
            if (tasaReal > 0 && tasaReal <= 32000)
            {
                float techo = tasaReal * 0.47f;
                if (corte <= 100f) corte = tasaReal * 0.46f;
                else if (corte > techo) corte = techo;
            }
            return corte;
        }
        private float RocolaOsCorteDe(RocolaOsReceta r, string ruta, int tasaOrig, out int tasaReal)
        {
            RocolaOsFicha f = ruta != null ? RocolaOsFichas.Valida(ruta) : null;
            float corte = RocolaOsCorteExacto(f, r != null ? r.Medida : null, tasaOrig, out tasaReal);
            if (corte > 100f) return corte;
            float[] c;
            try { if (ruta != null && eqCache != null && eqCache.TryGetValue(ruta, out c) && c != null && c.Length > EqCut && c[EqCut] > 100f) return c[EqCut]; } catch { }
            return 0f;
        }

        // (la 59) en que se fue: hasta tener su medida, las barras del ecualizador automatico, la ganancia y las piezas (solo marcas de tiempo; el hilo de la pantalla)
        private long rocolaOsArmaP1, rocolaOsArmaP2, rocolaOsArmaP3;
        // (la 67) el procesador de ESTE hilo (CLOCK_THREAD_CPUTIME_ID), para ese renglon
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")] private static extern unsafe int RocolaOsRelojHilo(int reloj, long* t);
        internal static unsafe long RocolaOsProcesadorHiloNs() { long* t = stackalloc long[2]; return RocolaOsRelojHilo(3, t) == 0 ? t[0] * 1000000000L + t[1] : 0; }
        private string RocolaOsArmaPasosTexto(long t0)
        {
            double k = 1000.0 / System.Diagnostics.Stopwatch.Frequency; long ya = System.Diagnostics.Stopwatch.GetTimestamp();
            Func<double, string> n = x => x.ToString("0", CultureInfo.InvariantCulture);
            return ": medida " + n((rocolaOsArmaP1 - t0) * k) + ", barras " + n((rocolaOsArmaP2 - rocolaOsArmaP1) * k) + ", ganancia " + n((rocolaOsArmaP3 - rocolaOsArmaP2) * k) + ", piezas " + n((ya - rocolaOsArmaP3) * k);
        }
        private CadenaCancion RocolaOsArmaNueva(Track t, IAudioSource source, double saltadoSeg)
        {
            rocolaOsArmaP1 = rocolaOsArmaP2 = rocolaOsArmaP3 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (RocolaOsCadenasNuevas.FallaPrueba) throw new InvalidOperationException("ROCOLA_CN_FALLA=armar (prueba)");
            RocolaOsPublicaNoche(FactorNoche());   // (a8: por si el reloj aun no dio su primera vuelta; en el hilo de la pantalla)
            // a3: ¿entra SIN PAUSA detras de la que suena? (el relevo de la siguiente del mismo disco: corteNocheRelevo lo pone XP solo ahi)
            RocolaOsArmada anterior = corteNocheRelevo >= 0f ? RocolaOsArmadaDe(cadenaSonando) : null;
            Track original = t;
            t = RocolaOsCalidadCancion(t, source);   // la sustitucion invisible: la cadena con la ruta de Spotify (lo que se ve, tu cancion)
            bool sombra = !ReferenceEquals(t, original);
            // P3: la mejor copia (otro archivo de la misma grabacion): la cadena con la ruta de la copia (su medida, su ganancia); lo que se ve, tu cancion
            if (!sombra) t = RocolaOsCopiaCancion(t, source);
            bool copia = !sombra && !ReferenceEquals(t, original);
            CadenaCancion c = new CadenaCancion();
            c.Cancion = t; c.Lector = source;
            c.Fuente = FuenteDeLector(t.Path, source);
            c.MedidaRuta = null; c.EqRuta = null;   // la cadena nueva no le ensena nada a las tablas de XP (tiene la suya)
            // SPOTIFY: sin el nivelado en vivo de los primeros 30 s (lo que mide para las tablas de XP sigue)

            RocolaOsReceta r = new RocolaOsReceta();
            r.Cadena = localAuto ? 'B' : 'A';
            r.Ruta = t.Path; r.Tasa = RocolaOsTasaDe(source.WaveFormat);   // (P6: la cadena trabaja a 44,1 kHz; la conversion es su primera pieza)
            r.Medida = RocolaOsMedidaTabla.Valida(t.Path, r.Cadena);
            if (r.Medida != null && r.Medida.Alg == RocolaOsMedidaNueva.Algoritmo)
            {
                r.CanalMudo = r.Medida.CanalMudo; r.Invertido = r.Medida.Invertido; r.ContinuaL = r.Medida.ContinuaL; r.ContinuaR = r.Medida.ContinuaR;
                r.ZumbidoHz = r.Medida.ZumbidoHz;
            }
            else
            {
                RocolaOsMedidaNueva soloArreglos = r.Medida;   // (Alg 0: medida en vivo con arreglos por poner: se ponen y se vuelve a medir)
                r.Medida = null;
                if (soloArreglos != null) { r.CanalMudo = soloArreglos.CanalMudo; r.Invertido = soloArreglos.Invertido; r.ContinuaL = soloArreglos.ContinuaL; r.ContinuaR = soloArreglos.ContinuaR; }
                r.ZumbidoHz = sombra ? 0 : RocolaOsZumbidoDe(t.Path);
            }
            r.Mp3 = sombra ? null : RocolaOsArreglosDe(t.Path);   // (los de su ficha: des-enfasis, mono, paso alto de 20 Hz; RocolaOs.MedidaArreglos.cs)
            // (la 55, MR) sin medida entera: la RAPIDA de esta cancion (RocolaOs.MedidaRapida.cs), si se midio con lo mismo que se acaba de poner; se sigue
            // midiendo en vivo como una sin medir (la entera, de la cola, la sustituye desde la siguiente vez)
            bool rapida = false;
            if (r.Medida == null && !sombra)
            {
                RocolaOsMedidaNueva q = RocolaOsRapidaAlArmar(r, t.Path);
                if (q != null) { r.Medida = q; rapida = true; r.Como = "medida rapida al pedir"; }
            }
            { PlayItem npa = nowPlaying; if (npa != null && ReferenceEquals(npa.Song, original)) RocolaOsMedidaRapida.Armada = npa; }   // («Preparando canción…» se va)
            rocolaOsArmaP1 = System.Diagnostics.Stopwatch.GetTimestamp();
            // (la 59) EL ECUALIZADOR AUTOMATICO del billar: las barras de esta cancion, ANTES que la ganancia (RocolaOs.EqAuto.cs)
            if (r.Cadena == 'B' && RocolaOsEqAuto.Puesto)
                r.BarrasAuto = RocolaOsAutoBarras(r, t.Path, sombra ? original.Path : null, source.WaveFormat != null ? source.WaveFormat.SampleRate : 0, copia ? null : anterior);
            if (r.Cadena == 'A')
            {
                r.Agudos = RocolaOsCadenasNuevas.Agudos;
                if (RocolaOsTecnicas.TonoNuevo) r.TonoDb = RocolaOsTonoPedidoNuevo(sombra ? original.Path : t.Path);   // (55, TEA) la tecnica 25: el tono de la medida nueva
                else if (RocolaOsCadenasNuevas.Tono) r.TonoDb = RocolaOsTonoPedido(sombra ? original.Path : t.Path);
            }
            else if (RocolaOsTecnicas.TonoNuevo && r.BarrasAuto == null)
            {   // (55, TEA) y en la B, donde tono_parejo no hacia nada (la 59: con grave limpio, sin lo que subia de grave)
                r.TonoEnteroDb = RocolaOsTonoPedidoNuevo(sombra ? original.Path : t.Path);
                r.TonoDb = RocolaOsGrave.SinGrave(r.TonoEnteroDb);
            }
            rocolaOsArmaP2 = System.Diagnostics.Stopwatch.GetTimestamp();
            r.GananciaDb = RocolaOsAutoGanancia(r, t, original, sombra || copia, copia ? null : anterior);   // (sin el automatico, la de siempre)
            if (r.Cadena == 'B') r.GraveTercios = RocolaOsGraveTercios(r, original, sombra, anterior);
            rocolaOsArmaP3 = System.Diagnostics.Stopwatch.GetTimestamp();

            RocolaOsArmada arm = new RocolaOsArmada { Receta = r, Original = original, Sombra = sombra, Copia = copia };
            if (r.Cadena == 'B') RocolaOsAutoRecuerda(arm, !copia && anterior != null && r.Como.StartsWith("disco continuo", StringComparison.Ordinal));
            string ca;
            bool flotante = rocolaOsComoSeAbrio.TryGetValue(source, out ca);
            if (flotante) arm.Fuente = ca;
            else arm.Fuente = source is RocolaOsFuenteSpotify ? "Spotify (rocola-pulso, coma flotante)" : source is RocolaOsFuenteCalidad ? "la version de Spotify (coma flotante)" : "el lector de XP (16 bits: se abrio antes de elegir la nueva)";
            ISampleProvider x = RocolaOsA441Pon(source, r, true);   // P6: todo a 44,1 kHz al entrar (el sinc de la rocola, sin limitador)
            if (x is RocolaOsA441) arm.Fuente += "; a 44,1 kHz desde " + source.WaveFormat.SampleRate + " Hz";
            bool nocheEnB = false;
            // (un MP3 que abrio el lector de XP, a 16 bits y recortado, no se mide en vivo: su pico real saldria corto; lo mide la cola o el repaso)
            bool medirEnVivo = (r.Medida == null || rapida || RocolaOsMedidaDeNocheSeRehace(r) || (r.Medida.Puente && t.Path.StartsWith("spotify:", StringComparison.Ordinal))) && saltadoSeg <= 0 && (flotante || !t.Path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase));
            arm.Entrada = r.Anota(new RocolaOsPiezaEntrada(x, this, medirEnVivo)); x = arm.Entrada;
            if (r.ZumbidoHz > 0)
            x = RocolaOsVivoTramo.Envuelve(x, r, "zumbido", RocolaOsVivo.HolguraPieza, () => RocolaOsTecnicas.ZumbidoMas ? "6" : "2", (e, primera) =>   // (la 57) la 23 al momento (RocolaOs.TecnicasVivo.cs)
            {
                if (!primera) return RocolaOsTecnicas.ZumbidoMas ? (ISampleProvider)new RocolaOsQuitaZumbidoMas(e, r.ZumbidoHz) : new QuitaZumbido(e, r.ZumbidoHz, true);
                if (RocolaOsTecnicas.ZumbidoMas) { arm.ZumbidoMas = new RocolaOsQuitaZumbidoMas(e, r.ZumbidoHz); return arm.ZumbidoMas; }   // (55, TEA) la tecnica 23: 6 muescas
                arm.Zumbido = new QuitaZumbido(e, r.ZumbidoHz, true); return arm.Zumbido;
            });
            RocolaOsArreglosFijos af = r.Anota(new RocolaOsArreglosFijos(x, r)); x = af;
            x = RocolaOsArreglosNuevos(r, x);
            if (r.Cadena == 'A')
            {
                if (r.Agudos && sbrAllowed)
                {
                    // a7 + B3: el DSEE con el CORTE EXACTO del MP3 (priorizando 22/32 kHz) y escala fija por cancion; sin corte o >= 18,5 kHz, sin DSEE
                    int tasaOrig = !sombra && source != null && source.WaveFormat != null ? source.WaveFormat.SampleRate : 0;
                    int tasaReal;
                    float corte = RocolaOsCorteDe(r, sombra ? original.Path : t.Path, tasaOrig, out tasaReal);
                    float esc = RocolaOsDseeEscalaPara(corte, tasaReal);
                    if (corte > 3500f && esc > 0f)
                        try
                        {
                            SpectralTap sbr = new SpectralTap(x);
                            sbr.Active = true;
                            RocolaOsDseeFija(sbr, corte, tasaReal);
                            arm.Sbr = sbr; arm.SbrCorteHz = corte; x = sbr;
                        }
                        catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "el DSEE de agudos_mp3 (sin el)", ex); }
                    else arm.SbrCorteHz = corte;
                }
                {   // (la 57) la 25 (y el tono parejo de la A) al momento (RocolaOs.TecnicasVivo.cs)
                    string rutaTono = sombra ? original.Path : t.Path;
                    x = RocolaOsVivoTramo.Envuelve(x, r, "tono", RocolaOsVivo.HolguraPieza, () => RocolaOsTecnicas.TonoNuevo ? "nuevo" : RocolaOsCadenasNuevas.Tono ? "xp" : "-", (e, primera) =>
                    {
                        float[] td = primera ? r.TonoDb : RocolaOsTecnicas.TonoNuevo ? RocolaOsTonoPedidoNuevo(rutaTono) : RocolaOsCadenasNuevas.Tono ? RocolaOsTonoPedido(rutaTono) : null;
                        if (td == null) return e;
                        RocolaOsTonoParejo tp = new RocolaOsTonoParejo(e, TonoParejoGanancias(td, r.Tasa));
                        return primera ? r.Anota(tp) : tp;
                    });
                }
                x = r.Anota(new RocolaOsGravesCentro(x, RocolaOsCadenasNuevas.GravesCentroHz));
            }
            else
            {
                ISampleProvider b = null;
                Func<RocolaOsReceta, ISampleProvider, ISampleProvider> armaB = RocolaOsCadenaB.Arma;
                if (armaB != null)
                {   // (la 57) el tramo del billar al momento: la 3, la 11 y la curva (RocolaOs.TecnicasVivo.cs)
                    float nocheB = NocheCorteHz();
                    x = RocolaOsVivoTramo.Envuelve(x, r, "billar", RocolaOsVivo.HolguraBillar, () => RocolaOsBillar2FirmaVivo(nocheB), (e, primera) =>
                    {
                        if (!primera) return b != null ? RocolaOsBillar2ArmaVivo(e, nocheB) : e;
                        try { b = armaB(r, e); }
                        catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "las piezas de la B (van de paso)", ex); b = null; }
                        return b ?? r.Anota(new RocolaOsPiezaDePaso(e));
                    });
                }
                else x = r.Anota(new RocolaOsPiezaDePaso(x));
                nocheEnB = b != null;   // (las piezas del billar llevan el corte de noche dentro de su paso alto: CADENA_NUEVA.md §8.2)
            }
            if (medirEnVivo)
            {
                arm.Vivo = r.Anota(new RocolaOsMedidorVivo(x)); x = arm.Vivo;
                RocolaOsMedidaVivoPrepara(arm, t.Path, source, sombra);
            }
            if (r.Cadena == 'B')   // (la 57: al momento, RocolaOs.TecnicasVivo.cs)
            {
                string rutaTono = sombra ? original.Path : t.Path;
                x = RocolaOsVivoTramo.Envuelve(x, r, "tono", RocolaOsVivo.HolguraPieza, () => !RocolaOsTecnicas.TonoNuevo || RocolaOsEqAuto.Puesto ? "-" : (RocolaOsGrave.Limpio ? "nuevo-g" : "nuevo") + (RocolaOsGrave.DeNoche ? "-noche" : ""), (e, primera) =>
                {
                    float[] td = primera ? r.TonoDb : RocolaOsTecnicas.TonoNuevo && !RocolaOsEqAuto.Puesto ? RocolaOsGrave.SinGrave(RocolaOsTonoPedidoNuevo(rutaTono)) : null;
                    if (td == null) return e;
                    RocolaOsTonoParejo tp = new RocolaOsTonoParejo(e, TonoParejoGanancias(td, r.Tasa));
                    return primera ? r.Anota(tp) : tp;
                });
            }   // (55, TEA) la tecnica 25 en la B: despues de lo medido, antes del ecualizador del dueno
            if (r.Cadena == 'B') x = RocolaOsGravePon(x, r);   // (la 59) el grave limpio y la nota que retumba (RocolaOs.Grave.cs); apagados, de paso
            arm.EqDueno = r.Anota(new RocolaOsEqDuenoPieza(x, this, r.Cadena == 'B', RocolaOsEqBarras(r))); x = arm.EqDueno;
            if (r.Cadena == 'B') { arm.EqDueno.Auto = r.BarrasAuto; arm.EqDueno.RealDb = r.PicoRealDb; arm.EqDueno.Reparte = RocolaOsPicoReal.Puesto; }
            // (la 59, pico_real) Spotify solo se puede medir sonando: un medidor mas, detras del ecualizador (no va en r.Piezas: el disco continuo empareja por tipo)
            if (r.Cadena == 'B' && saltadoSeg <= 0 && RocolaOsPicoReal.Puesto && t.Path.StartsWith("spotify:", StringComparison.Ordinal) && !RocolaOsEqAutoDeNoche())
            {
                if (!RocolaOsPicoReal.Hay(t.Path, RocolaOsPicoReal.Huella(r, RocolaOsEqBarras(r))))   // (la 67) la que ya lo tiene no se vuelve a medir
                {
                    arm.Pico = new RocolaOsMedidorVivo(x); arm.Pico.Medidor.SoloPico = true; x = arm.Pico;   // (la 67) solo el pico
                    RocolaOsPicoVivoPrepara(arm, arm.Pico, t.Path, source);
                }
            }
            // (55, TEB) las tecnicas 4, 5 y 1 del billar (RocolaOs.TecnicasB.cs): despues del ecualizador del dueno y antes de la ganancia; la 1 conoce la ganancia fija (y su tope) para recortar en el techo de verdad
            {
                RocolaOsArmada armB = arm; Func<double> gl = delegate { RocolaOsGananciaPieza ga = armB.Ganancia; if (ga == null) return 1.0; double gg = ga.Ahora, tt = ga.TopeLin; return (tt < gg ? tt : gg) * ga.Golpes.Lin; }; double hol = RocolaOsTecnicasB.Holgura(r);
                x = r.Cadena == 'B' ? RocolaOsVivoTramo.Envuelve(x, r, "tecnicas", RocolaOsVivo.HolguraPieza, RocolaOsTecnicasB.Firma, (e, primera) => RocolaOsTecnicasB.Pon(r, e, gl, hol, primera))   // (la 57) la 4, la 5 y la 1 al momento
                    : RocolaOsTecnicasB.Pon(r, x, gl, hol);
            }
            x = RocolaOsSaludEnvuelve(x, r, sombra ? original.Path : t.Path, source, saltadoSeg);   // (la salud de la salida nueva: solo mide su sonoridad de salida; RocolaOs.SalidaNuevaSalud.cs)
            SalidaNuevaSaludTap salud = x as SalidaNuevaSaludTap;
            arm.Ganancia = r.Anota(new RocolaOsGananciaPieza(x, this, r.GananciaDb)); x = arm.Ganancia;
            arm.Ganancia.Golpes.Db = r.GolpesDb;   // (la 59) «golpes sueltos»
            arm.Ganancia.GolpesArmaDb = r.GolpesDb;
            if (salud != null) salud.Golpes = arm.Ganancia.Golpes;
            if (r.Cadena == 'B') x = new RocolaOsGolpesTecho(x, arm.Ganancia.Golpes);   // (la 59) el techo tampoco se rebasa entre muestras (con los golpes sueltos o la tecnica 1)
            // a1: si el dueno mueve el EQ mientras suena, la pieza del EQ vuelve a estimar el pico con lo de esta cancion y topa la ganancia
            {
                RocolaOsEqDuenoPieza e = arm.EqDueno;
                e.TpAntesDb = r.TpAntesEqDb; e.Picos = r.PicosEq; e.OtrosDb = r.DtpOtrosDb; e.CDb = RocolaOsCadenasNuevas.C;
                if (e.Picos == null) { float[] tt, tp; RocolaOsPicosEq.Tipico(r.Cadena, out tt, out tp); e.Tipicos = tp; }
                e.Tope = arm.Ganancia;
            }
            // LA NOCHE (§2: FactorNoche, en la ganancia, y sus filtros de graves de hoy): el corte del grave (NV2) y los graves de noche (N1)
            float corteNoche = corteNocheRelevo >= 0f ? corteNocheRelevo : NocheCorteHz();
            if (corteNoche > 0f && !nocheEnB) { arm.NocheCorte = GraveMono.DeNoche(x, corteNoche); c.Noche = arm.NocheCorte; x = arm.NocheCorte; }
            // P9: LA NOCHE PAREJA (la compensacion por lo que le quitan los graves y el corte de noche frente a la tipica); en el disco continuo, la
            // de la que suena (a3: sin escalon en el cambio de pista)
            // (55, NA) CON LA CUNA (noche_forma=1, solo la B): el estante de 120 Hz no se aplica (la cuna ya va dentro del filtro de la B) y la noche pareja
            // (hecha para ese estante) tampoco; sin ella, todo igual que antes
            bool cuna = nocheEnB && RocolaOsNocheForma.CunaPuesta(r);
            arm.Ganancia.Pareja = cuna ? null : anterior != null && anterior.Ganancia != null && anterior.Receta != null && anterior.Receta.Cadena == r.Cadena && r.Como.StartsWith("disco continuo", StringComparison.Ordinal)
                ? anterior.Ganancia.Pareja : RocolaOsNocheParejaDe(r, corteNoche);
            if (!cuna) { arm.NocheGraves = new SalaLocal(x, null, 0.26f, false, false, 0, 0, 0); x = arm.NocheGraves; }
            x = RocolaOsNocheForma.Presencia(r, x);   // (55, NA) la presencia fija de noche (noche_presencia_db; 0 = ni se arma)
            // EL FUNDIDO DE XP (el fundido= del dueno; la entrada de 5 ms), con la misma cuenta de lo que dura
            c.Fundido = RocolaOsFundido(x, source, t, saltadoSeg);
            c.Salida = c.Fundido; c.Retardo = 0;
            rocolaOsArmadas.AddOrUpdate(c, arm);
            Interlocked.Increment(ref RocolaOsCadenasNuevas.Armadas);
            string linea = r.Cadena + " " + Path.GetFileName(sombra || copia ? original.Path : t.Path) + (sombra ? " (desde Spotify)" : "") + (copia ? " (desde la mejor copia: " + t.Path + ")" : "") + ": ganancia "
                + r.GananciaDb.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " dB (" + r.Como + ")" + (r.GolpesDb > 0.0 ? "; golpes sueltos " + (RocolaOsGolpes.Puesto ? "+" : "(apagado) +") + RocolaOsD1(r.GolpesDb) + " dB" : "")
                + (r.Medida != null ? "; " + r.Medida.Resumen() : "; sin medir: se mide mientras suena")
                + (af.Nada ? "" : "; arreglos: " + (r.CanalMudo >= 0 ? "canal mudo " : "") + (r.Invertido ? "invertido " : "") + (r.ContinuaL != 0f || r.ContinuaR != 0f ? "continua" : ""))
                + (r.ZumbidoHz > 0 ? "; zumbido " + r.ZumbidoHz + " Hz" : "") + RocolaOsArreglosTexto(r)
                + (arm.Ganancia.Pareja != null ? "; noche pareja " + arm.Ganancia.Pareja.En(8, 1).ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + " dB con 8 dB de graves y el corte (" + arm.Ganancia.Pareja.CompletaDb.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + " de madrugada)" : "")
                + (r.Agudos ? "; agudos_mp3" + (arm.Sbr != null ? " (DSEE con el corte fijo de " + arm.SbrCorteHz.ToString("0", CultureInfo.InvariantCulture) + " Hz)" : arm.SbrCorteHz >= RocolaOsDseeTopeHz ? " (completa: sin DSEE)" : " (sin corte medido: sin DSEE)") : "") + (r.TonoDb != null ? "; tono parejo" : "") + (r.Cadena == 'B' && RocolaOsTecnicasB.Resumen().Length > 0 ? "; tecnicas del billar: " + RocolaOsTecnicasB.Resumen() : "")
                + "; " + arm.Fuente;
            RocolaOsCadenasNuevas.Ultima = linea;
            RocolaOsCadenasNuevas.Apunta(linea);
            return c;
        }

        // (la 59) los tercios con que la B decide cuanto baja el estante de «grave limpio»: los de su medida (entera o rapida); en la sustitucion, los de tu
        // MP3; en el disco continuo, los de la anterior (asi el tono no cambia en la union). null (Spotify la primera vez): sin estante.
        private static float[] RocolaOsGraveTercios(RocolaOsReceta r, Track original, bool sombra, RocolaOsArmada anterior)
        {
            if (anterior != null && anterior.Receta != null && anterior.Receta.Cadena == 'B' && r.Como.StartsWith("disco continuo", StringComparison.Ordinal)) return anterior.Receta.GraveTercios;
            if (r.Medida != null) return r.Medida.Tercios;
            if (sombra && original != null && original.Path != null)
            {
                RocolaOsMedidaNueva mp3 = RocolaOsMedidaTabla.Valida(original.Path, r.Cadena);
                if (mp3 != null && mp3.Alg == RocolaOsMedidaNueva.Algoritmo) return mp3.Tercios;
            }
            return null;
        }

        // el fundido de salida y la entrada de XP (ArmaCadena), con lo que dura la musica
        private FadeProvider RocolaOsFundido(ISampleProvider x, IAudioSource source, Track t, double saltadoSeg)
        {
            double entrada = saltadoSeg > 0 ? FadeProvider.EntradaRetomadaSeg : FadeProvider.EntradaSeg;
            if (!(crossfadeSec > 0.01f)) return new FadeProvider(x, 0, 0, 0, entrada);
            long tf = 0;
            try
            {
                int hz = source.WaveFormat.SampleRate;
                float yaSe = SegundosDe(t.Path);
                FuenteSinSilencios sinSilencios = source as FuenteSinSilencios;
                double delArchivo = 0;
                try { delArchivo = ((sinSilencios != null) ? sinSilencios.Interior : source).TotalTime.TotalSeconds; } catch { }
                if (yaSe > 0.01f && delArchivo > 0 && Math.Abs(delArchivo - yaSe) > 1.0) yaSe = 0f;
                tf = (yaSe > 0.01f) ? (long)(yaSe * hz) : (long)(delArchivo * hz);
                FuenteSinRelleno sinRelleno = ((sinSilencios != null) ? sinSilencios.Interior : source) as FuenteSinRelleno;
                if (sinRelleno != null && saltadoSeg <= 0) tf = sinRelleno.CuadrosMusica;
                if (sinSilencios != null) tf = sinSilencios.Salen(tf);
                else tf -= (long)(saltadoSeg * hz);
                int hx = x.WaveFormat.SampleRate;   // (P6: convertida a 44,1 kHz al entrar, los cuadros de lo que sale)
                if (hx != hz && tf > 0) tf = (long)Math.Ceiling(tf * (double)hx / hz);
            }
            catch { }
            return new FadeProvider(x, tf, crossfadeSec, 0, entrada);
        }


        // LO QUE SUENA (para la hoja y vivo.txt): la receta de la cancion que suena, si es de la cadena nueva
        internal RocolaOsReceta RocolaOsRecetaSonando { get { RocolaOsArmada a = RocolaOsArmadaDe(cadenaSonando); return a != null ? a.Receta : null; } }
        private void RocolaOsVivoCadenaNueva(StringBuilder sb)
        {
            RocolaOsReceta r = RocolaOsRecetaSonando;
            sb.Append("cadena_nueva=").Append(RocolaOsCadenasNuevas.Suena ? "suena" : "no").Append(" armadas=").Append(Interlocked.Read(ref RocolaOsCadenasNuevas.Armadas).ToString(CultureInfo.InvariantCulture))
              .Append(" fallos=").Append(Interlocked.Read(ref RocolaOsCadenasNuevas.Fallos).ToString(CultureInfo.InvariantCulture))
              .Append(" flotantes=").Append(Interlocked.Read(ref RocolaOsCadenasNuevas.Flotantes).ToString(CultureInfo.InvariantCulture));
            if (r != null) sb.Append(" sonando=").Append(r.Cadena).Append(" ganancia_db=").Append(r.GananciaDb.ToString("0.00", CultureInfo.InvariantCulture)).Append(" medida=").Append(r.Medida != null ? "si" : "no");
            RocolaOsArmada a = RocolaOsArmadaDe(cadenaSonando);
            sb.Append(" respaldos=").Append(Interlocked.Read(ref RocolaOsCadenasNuevas.Respaldos).ToString(CultureInfo.InvariantCulture))
              .Append(" convertidas_sin_limitador=").Append(Interlocked.Read(ref RocolaOsCadenasNuevas.SinLimitador).ToString(CultureInfo.InvariantCulture))
              .Append(" noche=").Append(RocolaOsNocheAhora.ToString("0.0000", CultureInfo.InvariantCulture))
              .Append(" dsee=").Append(a != null && a.Sbr != null ? "1" : "0").Append(" dsee_corte=").Append(a != null ? a.SbrCorteHz.ToString("0", CultureInfo.InvariantCulture) : "0");
            if (a != null && a.Ganancia != null) sb.Append(" efectiva_db=").Append(a.Ganancia.EfectivaDb.ToString("0.00", CultureInfo.InvariantCulture)).Append(" topes=").Append(a.EqDueno != null ? Interlocked.Read(ref a.EqDueno.Topes).ToString(CultureInfo.InvariantCulture) : "0");
            if (a != null && a.Ganancia != null && (a.Ganancia.Golpes.Db > 0.0 || a.Ganancia.Golpes.SuenaDb != 0.0)) sb.Append(" golpes_db=").Append(a.Ganancia.Golpes.SuenaDb.ToString("0.00", CultureInfo.InvariantCulture));
            sb.Append('\n');
            sb.Append("medida_nueva medidas=").Append(RocolaOsVida.MarcaMedidas)   // (la 70) la cuenta la pone el hilo que escribe el archivo: contar esa tabla toma todos sus candados
              .Append(" nuevas=").Append(Interlocked.Read(ref RocolaOsMedidaTrabajo.Hechas).ToString(CultureInfo.InvariantCulture))
              .Append(" en_vivo=").Append(Interlocked.Read(ref RocolaOsMedidaTrabajo.EnVivo).ToString(CultureInfo.InvariantCulture))
              .Append(" cola=").Append(RocolaOsMedidaTrabajo.EnCola.ToString(CultureInfo.InvariantCulture))
              .Append(" fondo=").Append(RocolaOsMedidaTrabajo.Pendientes.ToString(CultureInfo.InvariantCulture))
              .Append(" ultima_ms=").Append(RocolaOsMedidaTrabajo.UltimaMs.ToString("0", CultureInfo.InvariantCulture))
              .Append(" fichas=").Append(RocolaOsVida.MarcaFichas)
              .Append(" fichas_mono=").Append(Interlocked.Read(ref RocolaOsMedidaTrabajo.FichasMono)).Append(" fichas_retumbe=").Append(Interlocked.Read(ref RocolaOsMedidaTrabajo.FichasRetumbe)).Append(" fichas_enfasis=").Append(Interlocked.Read(ref RocolaOsMedidaTrabajo.FichasEnfasis))
              .Append(" reubicadas=").Append(Interlocked.Read(ref RocolaOsFichas.Reubicadas).ToString(CultureInfo.InvariantCulture))
              .Append(" deprisa=").Append(RocolaOsMedidaTrabajo.Deprisa ? 1 : 0).Append(" hilos=").Append(RocolaOsMedidaTrabajo.Permitidos).Append(" frenos=").Append(Interlocked.Read(ref RocolaOsMedidaTrabajo.Frenos)).Append('\n');
        }
    }
}
