// LA MEDIDA RAPIDA AL PEDIR (la 55, encargo MR; la decision del dueno del 9-12-2026, «la opcion 2», y su anadido: «al medir una cancion al ponerse,
// saldra preparando cancion, si no se tiene que preparar no saldra [...] se buscaran formas de optimizar esta caracteristica al maximo»; y del 13-12-2026,
// la banda que distorsiona: LA MEDIDA RAPIDA MIDE EL PICO REAL DE TODA LA CANCION).
//
// EL PROBLEMA: con la rocola callada, una cancion sin medir esperaba hasta 2,5 s su medida (P10, RocolaOs.CadenaNuevaEspera.cs), pero la medida ENTERA
// (la de la cola: la primera pasada con lo crudo -la revision de cada cuadro y el analisis para la ficha- y, si la ficha pide arreglos, otra pasada) tarda
// en el A4 unos 7 s: casi nunca llegaba y sonaba con la estimacion prudente (una de cada cuatro, 3 dB o mas baja).
//
// LA MEDIDA RAPIDA: UNA PASADA de la cancion ENTERA por la MISMA cadena con la que va a sonar AHORA (los arreglos que pondria la cadena si se armara
// ya: los de su ficha si la tiene -la tapa de sus cuadros rotos, el des-enfasis-, los de una medida en vivo de antes -algoritmo 0- y el zumbido de XP),
// con el medidor de siempre (BS.1770 con sus puertas, el pico real con sobremuestreo 8x de TODA la cancion, los tercios, los picos de las sondas del EQ
// del dueno). Sin lo crudo ni la segunda pasada: mide EXACTAMENTE lo que va a sonar esta vez (no lo que sonaria con la ficha que aun no existe), asi
// que su ganancia deja el pico real de esta vez en el techo o la sonoridad en T, nunca mas. Medido en esta maquina (JIT, B): ~4,2 ms de procesador por
// segundo de musica contra ~8,5 de la entera.
//   - NO SE GUARDA en rocola_medida_nueva.txt: vive en memoria solo para armar la que va a sonar (RocolaOsMedidaRapida.Toma, con el sello del
//     archivo, la huella de la B y los arreglos con que se midio: si algo cambio, no vale). La medida entera sigue en la cola (pausada mientras la
//     rapida trabaja, para no quitarle el procesador) y la sustituye desde la siguiente vez. Nunca pisa una entera: si la entera ya esta, no se mide.
//   - LA ESPERA: en el hilo que abre la cancion (como P10), con un tope (TopeMs); si con el ritmo de las anteriores no cabe en el tope, no se espera:
//     empieza ya con la estimacion. Si no llega a tiempo, la estimacion de siempre. Lo ya medido no espera ni cambia (bit a bit).
//   - «PREPARANDO CANCION…» (clave preparando_cancion, encendida): mientras se prepara la que se acaba de poner, el anillito de «Cargando de Spotify…»
//     con otro texto, con sus mismas reglas (sale si la espera pasa de 0,7 s, se queda 1 s como minimo y se va al empezar a sonar; RocolaOs.MedidaRapidaPantalla.cs).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsMedidaRapida
    {
        internal const string Nombre = "medida_rapida", ClavePreparando = "preparando_cancion";
        // EL TOPE de la espera (ms de reloj): ver INFORME-MR.md (con lo medido en condiciones del A4). ROCOLA_MR_TOPE_MS solo para las pruebas.
        internal const int TopeMsDeFabrica = 7000;
        internal static readonly int TopeMs = LeeEntero("ROCOLA_MR_TOPE_MS", TopeMsDeFabrica, 1, 30000);
        private static int LeeEntero(string env, int deFabrica, int min, int max)
        {
            int v; string s = Environment.GetEnvironmentVariable(env);
            return s != null && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= min && v <= max ? v : deFabrica;
        }
        internal static bool Encendida { get { return RocolaOs.Encendida(Nombre); } }
        // LOS DOS NUCLEOS: con 2 procesadores o mas, el medidor va en otro hilo (con la prioridad del que abre la cancion: por debajo de la pantalla y del
        // sonido) y la cadena en el que abre la cancion (RocolaOsTuboMedida). ROCOLA_MR_HILOS=1 (las pruebas) lo deja en uno.
        internal static readonly bool DosHilos = Environment.ProcessorCount >= 2 && Environment.GetEnvironmentVariable("ROCOLA_MR_HILOS") != "1";
        // (solo las pruebas: las capturas de «Preparando cancion…») lo que se espera de mas al acabar cada medida rapida
        internal static readonly int RetrasoMs = LeeEntero("ROCOLA_MR_RETRASO_MS", 0, 0, 20000);
        internal static bool ConPreparando { get { return RocolaOs.Activo && Encendida && RocolaOs.AjusteSiNo(ClavePreparando); } }
        internal static volatile bool Parar;

        // ---------- LO QUE SE MIDE CON ELLA: lo que pondria la cadena si se armara ahora (RocolaOs.CadenaNueva.cs, RocolaOsArmaNueva, sin medida) ----------
        internal sealed class Parametros
        {
            internal int ZumbidoHz, CanalMudo = -1;
            internal bool Invertido;
            internal float ContinuaL, ContinuaR;
            internal RocolaOsArreglosMp3 Mp3;
            internal RocolaOsFicha Ficha;
            internal string Firma = "";
        }
        // la firma de los arreglos (para saber al armar que la rapida se midio con los mismos)
        internal static string FirmaDe(int zumbidoHz, int canalMudo, bool invertido, float contL, float contR, RocolaOsArreglosMp3 mp3, RocolaOsFicha ficha)
        {
            StringBuilder sb = new StringBuilder(64);
            sb.Append(zumbidoHz).Append('|').Append(canalMudo).Append('|').Append(invertido ? '1' : '0').Append('|')
              .Append(BitConverter.SingleToInt32Bits(contL)).Append('|').Append(BitConverter.SingleToInt32Bits(contR)).Append('|');
            if (mp3 != null) sb.Append(mp3.Enfasis ? 'e' : '-').Append(mp3.Mono ? 'm' : '-').Append(mp3.Subsonico ? 's' : '-');
            sb.Append('|');
            if (ficha != null && ficha.TapaAlgo) sb.Append("tapa:").Append(ficha.Largo).Append(':').Append(ficha.Escrita).Append(':').Append(ficha.TramosN).Append(':').Append(ficha.Cortada ? ficha.Fin : -1);
            return sb.ToString();
        }

        // ---------- LAS DEMAS MEDIDAS ESPERAN mientras la rapida trabaja (la de la cola y el repaso: lo de ellas no cambia, solo empieza o sigue despues) ----------
        private static int pausa;
        internal static bool Pausada { get { return Volatile.Read(ref pausa) > 0; } }
        internal static void Pausa() { Interlocked.Increment(ref pausa); }
        internal static void Sigue() { Interlocked.Decrement(ref pausa); RocolaOsMedidaTrabajo.Avisa(); }
        internal const int PausaMaxMs = 30000;   // (por si algo se queda: nunca mas que esto)
        internal static long Pausas;
        internal static void EsperaSiPausa(Func<bool> parar)
        {
            if (Volatile.Read(ref pausa) <= 0) return;
            Interlocked.Increment(ref Pausas);
            long t0 = Environment.TickCount64;
            while (Volatile.Read(ref pausa) > 0 && Environment.TickCount64 - t0 < PausaMaxMs && (parar == null || !parar())) Thread.Sleep(20);
        }

        // ---------- EL RITMO: ms de reloj por segundo de musica de las ultimas (para no esperar lo que no cabe) ----------
        private static double ritmo;   // 0: aun no se sabe
        private static readonly object cerrojo = new object();
        internal static double Ritmo { get { lock (cerrojo) return ritmo; } }
        internal static void ApuntaRitmo(double ms, double seg)
        {
            if (!(seg >= 5.0) || !(ms > 0)) return;
            double r = ms / seg;
            lock (cerrojo) ritmo = ritmo <= 0 ? r : 0.7 * ritmo + 0.3 * r;
        }

        // ---------- LAS RAPIDAS HECHAS, en memoria (nunca a la tabla) ----------
        private sealed class Hecha { internal RocolaOsMedidaNueva M; internal string Firma; internal long Ms; }
        private static readonly List<Hecha> hechas = new List<Hecha>(8);
        internal const int Guardadas = 8, VidaMs = 3600000;
        internal static void Pon(RocolaOsMedidaNueva m, string firma)
        {
            if (m == null || m.Ruta == null) return;
            lock (cerrojo)
            {
                for (int i = hechas.Count - 1; i >= 0; i--) if (hechas[i].M.Cadena == m.Cadena && string.Equals(hechas[i].M.Ruta, m.Ruta, StringComparison.Ordinal)) hechas.RemoveAt(i);
                if (hechas.Count >= Guardadas) hechas.RemoveAt(0);
                hechas.Add(new Hecha { M = m, Firma = firma ?? "", Ms = Environment.TickCount64 });
            }
        }
        // la rapida de esa cancion con esa cadena SI SIGUE VALIENDO: el mismo archivo (su sello), la misma huella de la B y los mismos arreglos (firma)
        internal static RocolaOsMedidaNueva Toma(string ruta, char cadena, string firma)
        {
            if (ruta == null) return null;
            RocolaOsMedidaNueva m = null;
            lock (cerrojo)
            {
                long ahora = Environment.TickCount64;
                for (int i = hechas.Count - 1; i >= 0; i--)
                {
                    Hecha h = hechas[i];
                    if (ahora - h.Ms > VidaMs) { hechas.RemoveAt(i); continue; }
                    if (h.M.Cadena == cadena && string.Equals(h.M.Ruta, ruta, StringComparison.Ordinal) && string.Equals(h.Firma, firma ?? "", StringComparison.Ordinal)) { m = h.M; break; }
                }
            }
            if (m == null) return null;
            if (cadena == 'B' && m.HuellaB != RocolaOsCadenaB.HuellaAhora) return null;
            long l, c, e;
            if (!RocolaOsMedidaTabla.Sello(ruta, out l, out c, out e) || l != m.Largo || c != m.Creada || e != m.Escrita) return null;
            return m;
        }

        // ---------- LA QUE SE PREPARA (para «Preparando canción…»; la pantalla lo lee en su reloj de 125 ms) ----------
        internal static volatile object Item;       // la que suena (PlayItem) que se esta preparando o se preparo
        internal static volatile bool EnCurso;      // se esta midiendo ahora
        internal static volatile object Armada;     // la ultima que se armo para sonar (con esto «Preparando» se va)

        // ---------- lo que paso (el vivo, la bitacora, las pruebas) ----------
        internal static long Esperas, Hechas, ATiempo, NoCupo, Tarde, Canceladas, Fallidas, Usadas;
        internal static double UltimaMs, UltimaSeg, UltimaCpuMs;
        internal static string UltimaLinea = "";
    }

    // EL TUBO DE LA MEDIDA RAPIDA EN DOS HILOS: la cadena (decodificar, convertir, los arreglos y la B: ~78 % del trabajo) la lee el hilo que llama y cada
    // trozo pasa, tal cual y en su orden, al medidor (~22 %), que corre en otro hilo con la MISMA prioridad que el que abre la cancion (BelowNormal: cede a la
    // pantalla y al sonido, como la medida de la cola de siempre). El medidor recibe LOS MISMOS TROZOS EN EL MISMO ORDEN que en un hilo:
    // lo medido es el mismo, bit a bit (--prueba-medida-rapida hilos). Ocho trozos de RocolaOsMideBloque (sin memoria por trozo: los mismos arreglos).
    internal static class RocolaOsTuboMedida
    {
        internal const int Huecos = 8;
        internal static long Hechos, Fallos;
        // la prioridad del medidor: la del hilo que abre la cancion (BelowNormal, nice -1: por debajo de la pantalla, -6, y del sonido). A nice 19 (de fondo)
        // con otra carga en los dos nucleos casi no le tocaba procesador, el tubo se llenaba y la cadena se quedaba esperandolo (medido: 7 s para 0,6 s de trabajo)
        internal const ThreadPriority PrioridadMedidor = ThreadPriority.BelowNormal;
        // el procesador que gasto el medidor en su hilo en la ultima medida (ms; para la bitacora: la rapida mide una a la vez)
        internal static double UltimoCpuMedidorMs;
        // true si se midio todo; false si se cancelo o fallo el medidor (lo que se midio no vale)
        internal static bool Pasa(ISampleProvider x, RocolaOsMedidor med, Func<bool> cancela) { return Pasa(x, med, cancela, null); }
        // 'adelanto' (la 67, segunda vuelta): lo que entra a la cadena, leido por adelantado. El hilo del medidor, cuando no tiene nada que medir, decodifica el trozo que
        // sigue (en su orden, bajo su cerrojo): la cadena ya no espera al descompresor y los dos hilos quedan parejos. Los datos son los mismos, en el mismo orden.
        internal static bool Pasa(ISampleProvider x, RocolaOsMedidor med, Func<bool> cancela, RocolaOsMedidaAdelanto adelanto)
        {
            float[][] b = new float[Huecos][]; int[] n = new int[Huecos];
            for (int i = 0; i < Huecos; i++) b[i] = new float[Form1.RocolaOsMideBloque];
            using (SemaphoreSlim libres = new SemaphoreSlim(Huecos), llenos = new SemaphoreSlim(0))
            using (ManualResetEventSlim acabo = new ManualResetEventSlim(false))
            {
                Exception fallo = null; bool dejar = false;
                UltimoCpuMedidorMs = 0;
                RocolaOs.Hilo(RocolaOsMedidaRapida.Nombre + "-medidor", PrioridadMedidor, delegate
                {
                    double cpu0 = Form1.RocolaOsCpuHilo();
                    try
                    {
                        int k = 0;
                        while (true)
                        {
                            if (adelanto == null) llenos.Wait();
                            else if (!llenos.Wait(0)) { if (adelanto.Uno()) continue; llenos.Wait(); }
                            int r = n[k];
                            if (r <= 0 || Volatile.Read(ref dejar)) break;
                            med.Procesa(b[k], 0, r);
                            k = (k + 1) % Huecos;
                            libres.Release();
                        }
                    }
                    catch (Exception ex) { fallo = ex; }
                    finally { UltimoCpuMedidorMs = Form1.RocolaOsCpuHilo() - cpu0; acabo.Set(); }
                });
                bool bien = false;
                int w = 0, vueltas = 0;
                try
                {
                    while (true)
                    {
                        bool hueco = false;
                        while (!(hueco = libres.Wait(50)) && !acabo.IsSet) { }
                        if (!hueco) break;   // (el medidor fallo: no hay quien vacie el tubo)
                        int r = x.Read(b[w], 0, b[w].Length);
                        n[w] = r; w = (w + 1) % Huecos;
                        llenos.Release();
                        if (r <= 0) { bien = true; break; }
                        if ((++vueltas & 3) == 0 && cancela != null && cancela()) break;
                    }
                }
                finally
                {
                    if (!bien) { Volatile.Write(ref dejar, true); n[w] = 0; llenos.Release(); }   // (que el medidor salga ya)
                    acabo.Wait();
                }
                if (fallo != null) { Interlocked.Increment(ref Fallos); RocolaOs.Falla(RocolaOsMedidaRapida.Nombre, "el medidor en su hilo", fallo); return false; }
                if (!bien) return false;
                Interlocked.Increment(ref Hechos);
                return true;
            }
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMedidaRapida()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsMedidaRapida.Nombre,
                Que = "la medida rapida al pedir: una cancion sin medir que va a sonar con la rocola callada se mide entera en una pasada (su pico real y su sonoridad tal como va a sonar) y empieza con esa ganancia; «Preparando cancion…» mientras",
                DeFabrica = true,
                Vivo = (f, sb) => f.RocolaOsVivoMedidaRapida(sb),
                ParaAlCerrar = r => { RocolaOsMedidaRapida.Parar = true; },
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.SiNo(RocolaOsMedidaRapida.ClavePreparando, true, true, "medida rapida: «Preparando cancion…» en la franja de abajo (y en el reposo) mientras se prepara la que se acaba de poner (encendido: el dueno aprobo las capturas el 14-12-2026)"),
                },
            });
        }

        private void RocolaOsVivoMedidaRapida(StringBuilder sb)
        {
            sb.Append("medida_rapida esperas=").Append(Interlocked.Read(ref RocolaOsMedidaRapida.Esperas).ToString(CultureInfo.InvariantCulture))
              .Append(" hechas=").Append(Interlocked.Read(ref RocolaOsMedidaRapida.Hechas).ToString(CultureInfo.InvariantCulture))
              .Append(" a_tiempo=").Append(Interlocked.Read(ref RocolaOsMedidaRapida.ATiempo).ToString(CultureInfo.InvariantCulture))
              .Append(" no_cupo=").Append(Interlocked.Read(ref RocolaOsMedidaRapida.NoCupo).ToString(CultureInfo.InvariantCulture))
              .Append(" tarde=").Append(Interlocked.Read(ref RocolaOsMedidaRapida.Tarde).ToString(CultureInfo.InvariantCulture))
              .Append(" canceladas=").Append(Interlocked.Read(ref RocolaOsMedidaRapida.Canceladas).ToString(CultureInfo.InvariantCulture))
              .Append(" usadas=").Append(Interlocked.Read(ref RocolaOsMedidaRapida.Usadas).ToString(CultureInfo.InvariantCulture))
              .Append(" ultima_ms=").Append(RocolaOsMedidaRapida.UltimaMs.ToString("0", CultureInfo.InvariantCulture))
              .Append(" ultima_seg=").Append(RocolaOsMedidaRapida.UltimaSeg.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(" ritmo_ms_por_s=").Append(RocolaOsMedidaRapida.Ritmo.ToString("0.00", CultureInfo.InvariantCulture))
              .Append(" tope_ms=").Append(RocolaOsMedidaRapida.TopeMs.ToString(CultureInfo.InvariantCulture))
              .Append(" vivas_dejadas=").Append(Interlocked.Read(ref RocolaOsMedidaTrabajo.VivasDejadas).ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        // LOS PARAMETROS: lo que pondria la cadena al armarse ahora sin medida valida (RocolaOsArmaNueva): los arreglos de una medida en vivo de antes
        // (algoritmo 0), el zumbido (el de la ficha o el de XP), los arreglos de la ficha (o el des-enfasis de la cabecera) y la ficha (la tapa)
        internal RocolaOsMedidaRapida.Parametros RocolaOsRapidaParametros(string ruta, char cadena)
        {
            RocolaOsMedidaRapida.Parametros p = new RocolaOsMedidaRapida.Parametros();
            RocolaOsMedidaNueva v = RocolaOsMedidaTabla.Valida(ruta, cadena);
            if (v != null && v.Alg != RocolaOsMedidaNueva.Algoritmo) { p.CanalMudo = v.CanalMudo; p.Invertido = v.Invertido; p.ContinuaL = v.ContinuaL; p.ContinuaR = v.ContinuaR; }
            p.ZumbidoHz = RocolaOsZumbidoDe(ruta);
            p.Mp3 = RocolaOsArreglosDe(ruta);
            p.Ficha = RocolaOsFichas.Valida(ruta);
            p.Firma = RocolaOsMedidaRapida.FirmaDe(p.ZumbidoHz, p.CanalMudo, p.Invertido, p.ContinuaL, p.ContinuaR, p.Mp3, p.Ficha);
            return p;
        }

        // LA MEDIDA RAPIDA: una pasada de la cancion entera por la cadena tal como va a sonar ahora, con el medidor de siempre. null si no se pudo, si se
        // cancelo o si no cabia en 'restanteMs' con el ritmo de las anteriores ('porque' lo dice). Cualquier hilo (nada del estado de XP).
        // 'dosHilos': el medidor en otro hilo (RocolaOsTuboMedida: lo mismo, bit a bit; la cadena sigue en este)
        internal static RocolaOsMedidaNueva RocolaOsMideRapida(string ruta, char cadena, RocolaOsMedidaRapida.Parametros par, Func<bool> cancela, double restanteMs, out string porque, out double segundos)
        { return RocolaOsMideRapida(ruta, cadena, par, cancela, restanteMs, RocolaOsMedidaRapida.DosHilos, out porque, out segundos); }
        internal static RocolaOsMedidaNueva RocolaOsMideRapida(string ruta, char cadena, RocolaOsMedidaRapida.Parametros par, Func<bool> cancela, double restanteMs, bool dosHilos, out string porque, out double segundos)
        {
            porque = null; segundos = 0;
            string huella0 = cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "-";
            long largo, creada, escrita;
            if (!RocolaOsMedidaTabla.Sello(ruta, out largo, out creada, out escrita)) { porque = "no se pudo mirar el archivo"; return null; }
            IAudioSource s = RocolaOsAbreParaMedir(ruta, null, par.Ficha);
            if (s == null) { porque = "no se pudo abrir"; return null; }
            try
            {
                if (s.WaveFormat.Channels != 2) { porque = "no son dos canales"; return null; }
                try { segundos = s.TotalTime.TotalSeconds; } catch { segundos = 0; }
                double ritmo = RocolaOsMedidaRapida.Ritmo;
                if (ritmo > 0 && segundos > 0 && segundos * ritmo > restanteMs) { porque = "no cabe: " + segundos.ToString("0", CultureInfo.InvariantCulture) + " s de musica, unos " + (segundos * ritmo).ToString("0", CultureInfo.InvariantCulture) + " ms"; return null; }
                RocolaOsReceta r = new RocolaOsReceta
                {
                    Cadena = cadena, Ruta = ruta, Tasa = s.WaveFormat.SampleRate, Midiendo = true, ZumbidoHz = par.ZumbidoHz,
                    CanalMudo = par.CanalMudo, Invertido = par.Invertido, ContinuaL = par.ContinuaL, ContinuaR = par.ContinuaR, Mp3 = par.Mp3,
                };
                ISampleProvider a441 = RocolaOsA441Pon(s, r, false);
                ISampleProvider entra = new RocolaOsPiezaEntrada(a441, null, false);
                RocolaOsMedidaAdelanto ade = dosHilos && RocolaOsMedidaAdelanto.Puesto ? new RocolaOsMedidaAdelanto(entra) : null;
                ISampleProvider x = RocolaOsNucleo(r, ade ?? entra, par.ZumbidoHz);
                RocolaOsMedidor med = new RocolaOsMedidor(r.Tasa);
                if (dosHilos)
                {
                    if (!RocolaOsTuboMedida.Pasa(x, med, cancela, ade)) { porque = "cancelada"; return null; }
                }
                else
                {
                    float[] b = new float[RocolaOsMideBloque];
                    int n, vueltas = 0;
                    while ((n = x.Read(b, 0, b.Length)) > 0)
                    {
                        med.Procesa(b, 0, n);
                        if ((++vueltas & 3) == 0 && cancela != null && cancela()) { porque = "cancelada"; return null; }
                    }
                }
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
                med.Cierra(m);
                m.Tasa = r.Tasa;
                long l2, c2, e2;
                if (!RocolaOsMedidaTabla.Sello(ruta, out l2, out c2, out e2) || l2 != largo || c2 != creada || e2 != escrita) { porque = "el archivo cambio mientras se media"; return null; }
                if (cadena == 'B' && RocolaOsCadenaB.HuellaAhora != huella0) { porque = "cambio un ajuste del billar mientras se media"; return null; }
                m.Ruta = ruta; m.Cadena = cadena; m.Largo = largo; m.Creada = creada; m.Escrita = escrita; m.Alg = RocolaOsMedidaNueva.Algoritmo;
                m.HuellaB = huella0; m.ZumbidoHz = par.ZumbidoHz;
                m.CanalMudo = par.CanalMudo; m.Invertido = par.Invertido; m.ContinuaL = par.ContinuaL; m.ContinuaR = par.ContinuaR;
                m.Rapida = true;
                m.Unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return m;
            }
            catch (Exception ex) { porque = ex.GetType().Name + ": " + ex.Message; return null; }
            finally { try { s.Dispose(); } catch { } }
        }

        // LA ESPERA CON LA MEDIDA RAPIDA (la llama P10, RocolaOsEsperaLaMedida, en el hilo que abre la cancion, ya comprobado que es la que va a sonar con la
        // rocola callada y que no tiene su medida entera). Las demas medidas esperan mientras tanto; la entera de esta se pide a la cola (sigue despues).
        private void RocolaOsEsperaRapida(string suena, char cad, PlayItem np, long t0)
        {
            Interlocked.Increment(ref RocolaOsMedidaRapida.Esperas);
            RocolaOsMedidaRapida.Item = np; RocolaOsMedidaRapida.EnCurso = true;
            if (RocolaOsMedidaRapida.ConPreparando) { try { RocolaOsCargandoArma(); } catch { } }
            RocolaOsMedidaRapida.Pausa();
            RocolaOsMrCuadros.Rapida(true);
            string porque = null; RocolaOsMedidaNueva m = null; double seg = 0, cpu0 = RocolaOsCpuHilo();
            RocolaOsTuboMedida.UltimoCpuMedidorMs = 0;
            try
            {
                try { PantallaRocola.Encola(this, delegate { RocolaOsMedidaPideRuta(suena, cad); }); } catch { }
                int tope = RocolaOsMedidaRapida.TopeMs;
                RocolaOsMedidaRapida.Parametros par = RocolaOsRapidaParametros(suena, cad);
                m = RocolaOsMideRapida(suena, cad, par, delegate
                {
                    return RocolaOsMedidaRapida.Parar || RocolaOs.Ms(t0) > tope || !ReferenceEquals(nowPlaying, np);
                }, tope - RocolaOs.Ms(t0), out porque, out seg);
                if (m != null) RocolaOsMedidaRapida.Pon(m, par.Firma);
                if (RocolaOsMedidaRapida.RetrasoMs > 0) Thread.Sleep(RocolaOsMedidaRapida.RetrasoMs);   // (solo las pruebas)
            }
            catch (Exception ex) { porque = ex.GetType().Name; RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "la medida rapida", ex); }
            finally { RocolaOsMedidaRapida.Sigue(); RocolaOsMedidaRapida.EnCurso = false; RocolaOsMrCuadros.Rapida(false); }
            double ms = RocolaOs.Ms(t0), cpu = RocolaOsCpuHilo() - cpu0;
            if (RocolaOsMedidaRapida.DosHilos) cpu += RocolaOsTuboMedida.UltimoCpuMedidorMs;   // (y lo del medidor en su hilo)
            RocolaOsMedidaRapida.UltimaMs = ms; RocolaOsMedidaRapida.UltimaSeg = seg; RocolaOsMedidaRapida.UltimaCpuMs = cpu;
            string que;
            if (m != null)
            {
                Interlocked.Increment(ref RocolaOsMedidaRapida.Hechas); Interlocked.Increment(ref RocolaOsMedidaRapida.ATiempo); Interlocked.Increment(ref RocolaOsEsperasATiempo);
                RocolaOsMedidaRapida.ApuntaRitmo(ms, seg);
                que = "lista: empieza con su ganancia medida; " + m.Resumen();
            }
            else if (porque != null && porque.StartsWith("no cabe", StringComparison.Ordinal)) { Interlocked.Increment(ref RocolaOsMedidaRapida.NoCupo); que = porque + " (el tope es de " + RocolaOsMedidaRapida.TopeMs + " ms): empieza ya con la estimacion; la medida entera sigue"; }
            else if (porque == "cancelada" && !ReferenceEquals(nowPlaying, np)) { Interlocked.Increment(ref RocolaOsMedidaRapida.Canceladas); que = "ya no es la que va a sonar: se dejo"; }
            else if (porque == "cancelada") { Interlocked.Increment(ref RocolaOsMedidaRapida.Tarde); que = "no dio tiempo en " + RocolaOsMedidaRapida.TopeMs + " ms: empieza con la estimacion; la medida entera sigue"; }
            else { Interlocked.Increment(ref RocolaOsMedidaRapida.Fallidas); que = "no se pudo (" + porque + "): empieza con la estimacion"; }
            string linea = "medida rapida de " + Path.GetFileName(suena) + " con la rocola callada: " + ms.ToString("0", CultureInfo.InvariantCulture) + " ms ("
                + seg.ToString("0.0", CultureInfo.InvariantCulture) + " s de musica, " + cpu.ToString("0", CultureInfo.InvariantCulture) + " ms de procesador): " + que;
            RocolaOsMedidaRapida.UltimaLinea = linea;
            RocolaOsCadenasNuevas.Apunta(linea);
        }

        // el procesador de ESTE hilo (ms; CLOCK_THREAD_CPUTIME_ID), para la bitacora
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] private struct RocolaOsTs { public long S; public long N; }
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")] private static extern int RocolaOsClockGettime(int reloj, out RocolaOsTs t);
        internal static double RocolaOsCpuHilo() { try { RocolaOsTs t; return RocolaOsClockGettime(3, out t) == 0 ? t.S * 1000.0 + t.N / 1e6 : 0.0; } catch { return 0.0; } }

        // AL ARMAR (RocolaOsArmaNueva, sin medida entera valida): la rapida de esta cancion si se midio con lo mismo que se va a poner
        private RocolaOsMedidaNueva RocolaOsRapidaAlArmar(RocolaOsReceta r, string ruta)
        {
            if (ruta == null || ruta.StartsWith("spotify:", StringComparison.Ordinal) || !RocolaOsMedidaRapida.Encendida) return null;
            string firma = RocolaOsMedidaRapida.FirmaDe(r.ZumbidoHz, r.CanalMudo, r.Invertido, r.ContinuaL, r.ContinuaR, r.Mp3, RocolaOsFichas.Valida(ruta));
            RocolaOsMedidaNueva q = RocolaOsMedidaRapida.Toma(ruta, r.Cadena, firma);
            if (q != null) Interlocked.Increment(ref RocolaOsMedidaRapida.Usadas);
            return q;
        }
    }
}
