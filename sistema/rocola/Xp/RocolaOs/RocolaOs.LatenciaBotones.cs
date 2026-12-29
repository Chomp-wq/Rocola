// CUANTO TARDA LA PANTALLA EN REFLEJAR UN BOTON: LA MEDIDA (la 55, B27, 15-12-2026). Una funcion de Rocola OS, «latencia-botones» (encendida de
// fabrica con ROCOLA_OS=1; «latencia-botones=0» en rocola_os.txt la apaga), AUTOMATICA: no cambia nada de lo que se ve ni de lo que se oye (solo
// mira horas que ya existian).
//
// DESDE DONDE Y HASTA DONDE: desde la hora que el nucleo le puso al evento de la tecla (evdev, Plataforma/TeclasLinux.cs; pedida en
// CLOCK_MONOTONIC en AparatoTeclas.Pregunta) hasta que el primer cuadro presentado DESPUES de atenderla queda en pantalla: por KMS, la hora
// del barrido que trae el aviso del cambio de pagina de ese cuadro (Consola/Pantalla/Kms.cs, Kms.AlVerse); fuera de pantalla (las pruebas),
// cuando acaba de presentarse. Las tres partes: «atender» (del evento a que la rocola la atendio en el hilo de la pantalla: la lectura, el
// motor de las teclas, la cola de la pantalla y la tecla misma), «dibujar» (de atendida a que su cuadro se manda a presentar) y «presentar»
// (de ahi a que se ve). Y cuantos cambios de pantalla hubo de atendida a vista: por KMS, con la rocola dibujando sin parar, 1 es lo mejor
// posible (sale en el siguiente barrido) y 2 es UN CUADRO DE MAS (ver abajo). Solo las pulsaciones nuevas (no la repeticion, no soltar).
// Las teclas de prueba (ROCOLA_PULSA) se miden desde que el hilo de las pruebas las manda.
//
// DONDE SE VE: (1) cada 30 min, si hubo botones, un renglon en la bitacora de Rocola OS («[latencia-botones] (30 min) 14 botones: de la
// tecla al cuadro visto p50 31 ms, p95 45 ms, el mayor 52.3 ms; por partes (p50): atender 0 ms, dibujar 6 ms, presentar 24 ms; cambios de
// pantalla hasta verse: 1 -> 3, 2 -> 10, 3 -> 1, 4 o mas -> 0; sin verse 0; pantalla kms (cambio de pagina sin esperar)»), y otro al cerrar
// con lo que quede; (2) en /run/rocola-vivo.txt, desde el arranque: «botones_latencia=N p50_ms p95_ms mayor_ms», «botones_latencia_partes=
// atender X dibujar Y presentar Z (p50, ms)» y «botones_latencia_cambios=a/b/c/d sin_verse=N pantalla=...».
//
// EL CUADRO DE MAS (lo que se encontro, ver INFORME.md de fondo-programa): con RespuestaInmediata (la de fabrica) cada tecla ya adelanta el
// cuadro siguiente (GpuPanel.TouchUi: no espera la franja del tope ni la de la interfaz), asi que en el programa no hay cuadro de mas. Por
// KMS si lo hay, y es a proposito: desde el 3-11-2026 el cambio de pagina no se espera al presentar (Kms.Presenta) para que el procesador
// prepare un cuadro mientras la tarjeta acaba el anterior; con la rocola dibujando sin parar, el cuadro siguiente a una tecla espera al
// barrido del cuadro que ya estaba en camino (2 cambios en vez de 1, unos 16,7 ms mas a 60 Hz). Quitarlo (ROCOLA_FLIP_ESPERA=1, lo de antes)
// le quita al A4 esa preparacion a la vez; sin los numeros del A4 no se cambia. Esta medida da esos numeros, con y sin ROCOLA_FLIP_ESPERA.
//
// SIN MEMORIA POR CUADRO NI HILOS: todo en arreglos hechos al arrancar; los ganchos corren en el hilo de la pantalla (la tecla atendida, antes
// de presentar y el aviso del cambio, que se lee en Presenta); el renglon va en el latido que ya existe.
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Pantalla;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraLatenciaBotones()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsLatenciaBotones.Nombre,
                Que = "cuanto tarda la pantalla en reflejar un boton, de la hora del nucleo al cuadro visto (bitacora cada 30 min y rocola-vivo.txt)",
                DeFabrica = true,
                Arranca = f => RocolaOsLatenciaBotones.Arranca(),
                Latido = f => RocolaOsLatenciaBotones.Late(),
                Vivo = (f, sb) => RocolaOsLatenciaBotones.Renglones(sb),
                AlCerrar = (f, razon) => RocolaOsLatenciaBotones.AlCerrar(),
            });
        }
    }

    internal static class RocolaOsLatenciaBotones
    {
        internal const string Nombre = "latencia-botones";
        // cada cuanto va un renglon a la bitacora (de fabrica 30 min; ROCOLA_LATENCIA_VENTANA_S solo para las pruebas)
        internal static readonly long VentanaMs = VentanaDePrueba(30L * 60 * 1000);
        private static long VentanaDePrueba(long fabrica)
        {
            long s;
            return long.TryParse(Environment.GetEnvironmentVariable("ROCOLA_LATENCIA_VENTANA_S"), NumberStyles.None, CultureInfo.InvariantCulture, out s) && s >= 5 && s <= 3600 ? s * 1000 : fabrica;
        }

        // LAS CUENTAS: cubos de 1 ms (0 a 499; el 500 es «500 ms o mas»), el mayor exacto, y los cambios de pantalla (1, 2, 3, 4 o mas)
        internal const int Cubos = 501;
        internal sealed class Cuenta
        {
            internal readonly long[] Total = new long[Cubos], Atender = new long[Cubos], Dibujar = new long[Cubos], Presentar = new long[Cubos];
            internal readonly long[] Cambios = new long[4];
            internal long N, MayorUs, SinVerse;
            internal void Limpia()
            {
                Array.Clear(Total, 0, Cubos); Array.Clear(Atender, 0, Cubos); Array.Clear(Dibujar, 0, Cubos); Array.Clear(Presentar, 0, Cubos);
                Array.Clear(Cambios, 0, 4); N = 0; MayorUs = 0; SinVerse = 0;
            }
            internal void Suma(long totalUs, long atenderUs, long dibujarUs, long presentarUs, long cambios)
            {
                N++; if (totalUs > MayorUs) MayorUs = totalUs;
                Total[Cubo(totalUs)]++; Atender[Cubo(atenderUs)]++; Dibujar[Cubo(dibujarUs)]++; Presentar[Cubo(presentarUs)]++;
                Cambios[cambios <= 1 ? 0 : cambios >= 4 ? 3 : (int)cambios - 1]++;
            }
        }
        internal static int Cubo(long us) { if (us < 0) return 0; long ms = us / 1000; return ms >= Cubos - 1 ? Cubos - 1 : (int)ms; }
        // el percentil p (0..1) de unos cubos: el cubo (ms) donde se alcanza; -1 sin datos
        internal static int Percentil(long[] cubos, long n, double p)
        {
            if (n <= 0) return -1;
            long hasta = (long)Math.Ceiling(p * n); if (hasta < 1) hasta = 1;
            long suma = 0;
            for (int i = 0; i < cubos.Length; i++) { suma += cubos[i]; if (suma >= hasta) return i; }
            return cubos.Length - 1;
        }

        internal static readonly Cuenta Ventana = new Cuenta();   // desde el ultimo renglon de la bitacora
        internal static readonly Cuenta Total = new Cuenta();     // desde el arranque (rocola-vivo.txt)
        private static readonly object candado = new object();    // (las cuentas: las suma el hilo de la pantalla; las lee quien escribe el vivo)

        // LAS TECLAS EN CAMINO (hilo de la pantalla): atendidas y aun no vistas. Arreglos fijos; si se llenan, la mas vieja se tira (sin verse).
        private const int EnCamino = 32;
        private static readonly long[] evUs = new long[EnCamino], atUs = new long[EnCamino], prUs = new long[EnCamino], cuadro = new long[EnCamino], vistosAl = new long[EnCamino];
        private static int cuantas;
        private static long presentados, vistos;   // cuadros mandados a presentar y vistos desde que se encendio la medida
        private static volatile bool encendida;
        private static bool porKms;                // el ultimo cuadro fue por KMS
        private static long ventanaDesde = long.MinValue;   // Environment.TickCount64 del ultimo renglon (MinValue: aun no empieza)
        internal static bool Encendida { get { return encendida; } }
        // (pruebas) el reloj de «ahora» (microsegundos de CLOCK_MONOTONIC); las pruebas lo cambian para dar horas fijas
        internal static Func<long> Ahora = Kms.AhoraUs;

        internal static void Arranca()
        {
            lock (candado) { cuantas = 0; presentados = 0; vistos = 0; }
            encendida = true;
            CompositorPantalla.AlPresentar = AlPresentar;
            Kms.AlVerse = AlVerse; Kms.AlDescartar = AlDescartar;
        }
        // (la 67) el cuadro anterior se tiro sin verse porque una tecla lo rehizo: sus teclas van en el que acaba de presentarse
        internal static void AlDescartar()
        {
            if (!encendida) return;
            lock (candado) { if (presentados <= vistos) return; for (int i = 0; i < cuantas; i++) if (cuadro[i] == presentados) cuadro[i] = presentados - 1; presentados--; }
        }
        internal static void Apaga()
        {
            encendida = false;
            if (CompositorPantalla.AlPresentar == (Action<bool>)AlPresentar) CompositorPantalla.AlPresentar = null;
            if (Kms.AlDescartar == (Action)AlDescartar) Kms.AlDescartar = null;
            if (Kms.AlVerse == (Action<long>)AlVerse) Kms.AlVerse = null;
        }
        // (pruebas) todo a cero y apagada
        internal static void ReiniciaParaPrueba()
        {
            Apaga();
            lock (candado) { cuantas = 0; presentados = 0; vistos = 0; porKms = false; Ventana.Limpia(); Total.Limpia(); }
            ventanaDesde = long.MinValue; Ahora = Kms.AhoraUs;
        }

        // UNA TECLA ATENDIDA (en el hilo de la pantalla, justo despues de LlegaTecla): con la hora de su evento (us de CLOCK_MONOTONIC)
        internal static void Atendida(long eventoUs)
        {
            if (!encendida || eventoUs <= 0) return;
            long ahora = Ahora();
            lock (candado)
            {
                if (cuantas == EnCamino) { Quita(0); Total.SinVerse++; Ventana.SinVerse++; }
                int i = cuantas++;
                evUs[i] = eventoUs; atUs[i] = ahora; prUs[i] = 0; cuadro[i] = 0; vistosAl[i] = vistos;
            }
        }
        // UN CUADRO VA A PRESENTARSE (CompositorPantalla.AlPresentar): las teclas atendidas antes van en el
        internal static void AlPresentar(bool kms)
        {
            if (!encendida) return;
            lock (candado)
            {
                presentados++; porKms = kms;
                if (cuantas == 0) return;
                long ahora = Ahora();
                for (int i = 0; i < cuantas; i++) if (cuadro[i] == 0) { cuadro[i] = presentados; prUs[i] = ahora; }
            }
        }
        // SE VIO UN CUADRO (Kms.AlVerse, uno por cada presentado y en orden): hora en us de CLOCK_MONOTONIC; -1 si no se presento
        internal static void AlVerse(long us)
        {
            if (!encendida) return;
            lock (candado)
            {
                vistos++;
                if (vistos > presentados) vistos = presentados;   // (no deberia: uno por presentado)
                for (int i = 0; i < cuantas; )
                {
                    if (cuadro[i] == 0 || cuadro[i] > vistos) { i++; continue; }
                    if (cuadro[i] == vistos && us > 0)
                    {
                        long total = us - evUs[i];
                        if (total >= 0)
                        {
                            long at = Math.Max(0, atUs[i] - evUs[i]), di = Math.Max(0, prUs[i] - atUs[i]), pr = Math.Max(0, us - prUs[i]);
                            long cambios = vistos - vistosAl[i];
                            Ventana.Suma(total, at, di, pr, cambios); Total.Suma(total, at, di, pr, cambios);
                        }
                        else { Ventana.SinVerse++; Total.SinVerse++; }   // (relojes distintos: no deberia)
                    }
                    else { Ventana.SinVerse++; Total.SinVerse++; }
                    Quita(i);
                }
            }
        }
        private static void Quita(int i)
        {
            for (int j = i + 1; j < cuantas; j++) { evUs[j - 1] = evUs[j]; atUs[j - 1] = atUs[j]; prUs[j - 1] = prUs[j]; cuadro[j - 1] = cuadro[j]; vistosAl[j - 1] = vistosAl[j]; }
            cuantas--;
        }
        internal static int EnCaminoAhora { get { lock (candado) return cuantas; } }

        // EL LATIDO (cada segundo): el renglon de la bitacora cada 30 min
        internal static void Late()
        {
            string r = Late(Environment.TickCount64);
            if (r != null) RocolaOs.Apunta(Nombre, r);
        }
        internal static string Late(long ahoraMs)
        {
            if (ventanaDesde == long.MinValue) { ventanaDesde = ahoraMs; return null; }
            if (ahoraMs - ventanaDesde < VentanaMs) return null;
            string r = null;
            lock (candado)
            {
                if (Ventana.N > 0 || Ventana.SinVerse > 0) r = Renglon(Ventana, (ahoraMs - ventanaDesde) / 60000);
                Ventana.Limpia();
            }
            ventanaDesde = ahoraMs;
            return r;
        }
        internal static void AlCerrar()
        {
            string r = null;
            lock (candado)
            {
                if (Ventana.N > 0 || Ventana.SinVerse > 0) r = "al cerrar: " + Renglon(Ventana, ventanaDesde == long.MinValue ? -1 : (Environment.TickCount64 - ventanaDesde) / 60000);
                Ventana.Limpia();
            }
            if (r != null) RocolaOs.Apunta(Nombre, r);
            Apaga();
        }

        internal static string Pantalla()
        {
            if (!porKms) return "fuera de pantalla";
            return Kms.EsperaAlMomento ? "kms (esperando el cambio de pagina al momento, ROCOLA_FLIP_ESPERA)" : "kms (cambio de pagina sin esperar)";
        }
        private static string Ms(long us) { return (us / 1000.0).ToString("0.0", CultureInfo.InvariantCulture); }
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        internal static string Renglon(Cuenta c, long minutos)
        {
            StringBuilder sb = new StringBuilder();
            if (minutos >= 0) sb.Append('(').Append(N(minutos)).Append(" min) ");
            sb.Append(N(c.N)).Append(c.N == 1 ? " boton" : " botones");
            if (c.N > 0)
            {
                sb.Append(": de la tecla al cuadro visto p50 ").Append(N(Percentil(c.Total, c.N, .5))).Append(" ms, p95 ").Append(N(Percentil(c.Total, c.N, .95)))
                  .Append(" ms, el mayor ").Append(Ms(c.MayorUs)).Append(" ms; por partes (p50): atender ").Append(N(Percentil(c.Atender, c.N, .5)))
                  .Append(" ms, dibujar ").Append(N(Percentil(c.Dibujar, c.N, .5))).Append(" ms, presentar ").Append(N(Percentil(c.Presentar, c.N, .5)))
                  .Append(" ms; cambios de pantalla hasta verse: 1 -> ").Append(N(c.Cambios[0])).Append(", 2 -> ").Append(N(c.Cambios[1]))
                  .Append(", 3 -> ").Append(N(c.Cambios[2])).Append(", 4 o mas -> ").Append(N(c.Cambios[3]));
            }
            sb.Append("; sin verse ").Append(N(c.SinVerse)).Append("; pantalla ").Append(Pantalla());
            return sb.ToString();
        }

        // LOS RENGLONES DE rocola-vivo.txt (desde el arranque)
        internal static void Renglones(StringBuilder sb)
        {
            if (!encendida) return;
            lock (candado)
            {
                Cuenta c = Total;
                sb.Append("botones_latencia=").Append(N(c.N));
                if (c.N > 0) sb.Append(' ').Append(N(Percentil(c.Total, c.N, .5))).Append(' ').Append(N(Percentil(c.Total, c.N, .95))).Append(' ').Append(Ms(c.MayorUs));
                sb.Append('\n');
                if (c.N > 0)
                {
                    sb.Append("botones_latencia_partes=atender ").Append(N(Percentil(c.Atender, c.N, .5))).Append(" dibujar ").Append(N(Percentil(c.Dibujar, c.N, .5)))
                      .Append(" presentar ").Append(N(Percentil(c.Presentar, c.N, .5))).Append('\n');
                }
                sb.Append("botones_latencia_cambios=").Append(N(c.Cambios[0])).Append('/').Append(N(c.Cambios[1])).Append('/').Append(N(c.Cambios[2])).Append('/').Append(N(c.Cambios[3]))
                  .Append(" sin_verse=").Append(N(c.SinVerse)).Append(" pantalla=").Append(porKms ? (Kms.EsperaAlMomento ? "kms-al-momento" : "kms-sin-esperar") : "fuera").Append('\n');
            }
        }
    }
}
