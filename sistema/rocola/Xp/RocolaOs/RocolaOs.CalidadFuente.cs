// LA SUSTITUCION INVISIBLE (fase 11, funcion «calidad_spotify»; FASE11_sustitucion.md): LA FUENTE. Una cancion TUYA que suena desde Spotify:
// envuelve la fuente de Spotify del nucleo (RocolaOs.SpotifyFuente.cs: la peticion a Soloist, el anillo, lo que acaba) y le pone lo propio de
// la sustitucion. Va dentro de Form1 porque IAudioSource es privada de Form1. La crea RocolaOsCalidadAbre (desde g13) en el hilo que abre; la
// lee el hilo del sonido: no espera nunca, no toma cerrojos y no reserva memoria al leer (todo se reserva al crearla).
//   - EL CREDITO: es el de tu cancion (ya cobrado por XP): la de Spotify NUNCA lo devuelve (SinDevolver).
//   - LOS 6 S: si Spotify no empieza a sonar en 6 s desde la primera lectura, o si acaba por un fallo (se corto, Soloist se cayo, otra cosa
//     a media cancion), entrega silencio y encarga a la pantalla volver a tu MP3 (RocolaOsCalidadVuelve, el camino de XP que retoma una
//     cancion). Si ya no le toca (se salto), solo acaba.
//   - LO QUE DURA (lo que ve XP): 0 hasta la primera lectura (asi ArmaCadena no le pone fundido de salida: la de Spotify trae su final); mientras
//     espera, lo que dura tu MP3 (la barra no salta y el relevo sin pausa no se prepara antes de tiempo); sonando, lo que dice la de Spotify.
//   - EL ATASCO (revision «sonido-cuota-y-fallos»): ya sonando, 5 s seguidos entregados sin que llegue nada de Soloist (la red que se cae a
//     media cancion) es un fallo y vuelve tu MP3 desde donde iba. El nucleo solo lo ve con Soloist en «playing» (5 s) o sin WebSocket (10
//     s); con Soloist en «buffering» (lo que hace al quedarse sin red) esperaba 30 s de silencio (SeguridadMs). Se cuenta en lo entregado, no
//     en el reloj: si la salida no lee, no cuenta. A 5 s o menos de lo que dura en Spotify, se da por acabada (sigue la siguiente).
//   - (V1, la medida de lo que llegaba de Spotify con MedidorBs1770, se fue el 30-11-2026: ahora la hace la cadena nueva; 2-12-2026, N13)
//   - C: su volumen por tramos de 0,5 s, para compararlo con la forma de tu MP3 (que mide otro hilo) la primera vez.
using System;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private sealed class RocolaOsFuenteCalidad : IAudioSource
        {
            private const int Esperando = 0, Sonando = 1, Volviendo = 2, Acabo = 3;
            internal readonly string Ruta, Uri;
            internal readonly RocolaOsCalidad.Pareja Par;
            internal Track Sombra;                      // la copia de tu cancion con la ruta de Spotify (la pone g61)
            internal Track Original;                    // (27-11-2026) tu cancion tal cual (la que ve XP): su nivel, su disco y su parejo (g61)
            private readonly Form1 rocola;
            private readonly RocolaOsFuenteSpotify sp;
            private readonly int hz;
            private readonly double[] e; private readonly long[] n; private readonly long porTramo;   // C
            private readonly RocolaOsCalidad.Forma forma;   // la de tu MP3 (null si la forma ya se decidio)
            internal const int AtascoMs = 5000;
            private int estado;
            private int pausaVista = RocolaOsPausaFiesta.Veces;
            private long t0 = -1, sonidoAntes, sinLlegar;   // sinLlegar: cuadros entregados en silencio desde lo ultimo que llego (ya sonando)
            private volatile bool abandona;
            private int resultado;                      // (1: ya se mando el resultado)

            internal RocolaOsFuenteCalidad(Form1 r, string ruta, RocolaOsCalidad.Pareja p)
            {
                rocola = r; Ruta = ruta; Par = p; Uri = p.Uri;
                sp = new RocolaOsFuenteSpotify(Uri, System.IO.Path.GetFileNameWithoutExtension(ruta), p.DurSpMs);
                sp.SinDevolver = true; sp.EsSustituida = true;   // (2-12-2026, el diario)
                hz = sp.WaveFormat.SampleRate;
                // (30-11-2026, revision) sin MedidorBs1770: su resultado ya no lo lee nadie (la medida nueva de la V1)
                // (2-12-2026, N12) con 3 intentos sin decidir (la forma de tu MP3 no se pudo medir o no dio para decidir) ya no se vuelve a leer el MP3 entero
                if (p.Verif == 0 && p.FormaIntentos < RocolaOsCalidad.MaxFormaIntentos)
                {
                    int ms = Math.Max(p.DurSpMs, p.DurMp3Ms);
                    int T = (int)Math.Min(4000, Math.Max(80, ms / 1000.0 / RocolaOsCalidad.TramoSeg + 2 * RocolaOsCalidad.LagMax + 20));
                    e = new double[T]; n = new long[T];
                    porTramo = Math.Max(1, (long)(hz * RocolaOsCalidad.TramoSeg));
                    forma = new RocolaOsCalidad.Forma();
                    RocolaOsCalidad.Forma fm = forma; string rr = ruta;
                    RocolaOs.Hilo("calidad-forma", delegate { RocolaOsCalidadMideForma(rr, fm); });
                }
            }
            public NAudio.Wave.WaveFormat WaveFormat { get { return sp.WaveFormat; } }
            public float Volume { set { sp.Volume = value; } }
            internal RocolaOsFuenteSpotify Nucleo { get { return sp; } }   // (la 59: la letra mira por donde va la de Spotify)
            public TimeSpan CurrentTime { get { return sp.CurrentTime; } }
            public TimeSpan TotalTime
            {
                get
                {
                    if (Volatile.Read(ref t0) < 0) return TimeSpan.Zero;
                    if (sp.CuadrosSonido > 0) return sp.TotalTime;
                    int ms = Par.DurMp3Ms > 0 ? Par.DurMp3Ms : Par.DurSpMs;
                    return TimeSpan.FromMilliseconds(Math.Max(0, ms));
                }
            }
            public void Salta(TimeSpan donde) { }   // (no la abre una retomada: RocolaOsCalidadAbre la manda a tu MP3)

            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs), como las de XP   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buf, int off, int count)
            {
                if (estado == Acabo) return 0;
                if (estado == Volviendo)
                {
                    if (abandona) { estado = Acabo; return 0; }
                    Array.Clear(buf, off, count);
                    return count;
                }
                long ahora = Environment.TickCount64;
                if (t0 < 0) Volatile.Write(ref t0, ahora);
                if (RocolaOsPausaFiesta.Quiere || pausaVista != RocolaOsPausaFiesta.Veces) { pausaVista = RocolaOsPausaFiesta.Veces; Volatile.Write(ref t0, ahora); }   // (la pausa del modo fiesta no cuenta en sus 6 s)
                int r = sp.Read(buf, off, count);
                long s = sp.CuadrosSonido;
                int nuevos = (int)Math.Max(0, Math.Min(r / 2, s - sonidoAntes));
                if (nuevos > 0) { Mide(buf, off, nuevos); sonidoAntes += nuevos; sinLlegar = 0; if (estado == Esperando) { estado = Sonando; RocolaOsCalidad.NotaEmpezo(); } }
                else if (estado == Sonando) sinLlegar += Math.Max(0, r / 2);
                if (sp.Terminada)
                {
                    // (23-11-2026, revision) «termino» con poco o nada sonado (Soloist salto a otra o al final): no se da por acabada, sigue tu MP3
                    // desde donde iba; antes XP pasaba a la siguiente y el cliente perdia su cancion
                    int durSp = Par.DurSpMs > 0 ? Par.DurSpMs : Par.DurMp3Ms;
                    bool poco = s == 0 || (durSp > 0 && s * 1000.0 / hz < durSp * 0.5);
                    if (sp.FinMotivo == RocolaOsSpotifyPeticion.Termino && !poco) { estado = Acabo; Resultado(true); return r; }
                    // (2-12-2026, N9) que Soloist rechace la uri (no se puede tocar) es de la pareja: cuenta para la tabla. Lo demas (se corto, la red, la
                    // bocina) no dice nada de la pareja
                    Vuelve(s == 0 ? 0 : s / (double)hz + sp.RecorteSeg, RocolaOsSpotifyPeticion.Motivos[Math.Max(0, Math.Min(RocolaOsSpotifyPeticion.Motivos.Length - 1, sp.FinMotivo))], sp.FinMotivo == RocolaOsSpotifyPeticion.Rechazada);
                    if (r < count) Array.Clear(buf, off + r, count - r);
                    return count;
                }
                if (estado == Sonando && sinLlegar > (long)hz * AtascoMs / 1000)
                {
                    sp.Dispose();   // (Cortada, sin devolver: el nucleo la remata con su pausa)
                    if (CercaDelFinal())
                    {   // a 5 s o menos de su final: se da por acabada (XP sigue con la siguiente), sin volver al MP3 por unos segundos
                        estado = Acabo; Resultado(false);
                        RocolaOsCalidad.Apunta("la de Spotify de " + System.IO.Path.GetFileName(Ruta) + " se atasco a menos de 5 s del final: se da por acabada");
                        return 0;
                    }
                    Vuelve(sonidoAntes / (double)hz + sp.RecorteSeg, "Spotify se atasco " + (AtascoMs / 1000).ToString(System.Globalization.CultureInfo.InvariantCulture) + " s a media cancion");
                    Array.Clear(buf, off, count);
                    return count;
                }
                if (s == 0 && ahora - t0 > RocolaOsCalidad.EsperaMs)
                {
                    // (2-12-2026, N3 y N9) si su pedida ni llego a «Suena» (Soloist no la toco en 6 s) se le avisa al nucleo (la cuenta de «Soloist sordo»: 2
                    // seguidas bloquean pedir y piden el reinicio al vigilante: antes un bar donde solo suenan sustituidas nunca lo detectaba, el corte
                    // llegaba a los 6 s y los 15 s del nucleo no se cumplian) y al freno de las sustituciones; y cuenta contra la pareja
                    bool noLlego = sp.FasePedida < RocolaOsSpotifyPeticion.Suena;
                    // (2-12-2026, la sesion al juntar) SI SOLOIST YA TIENE PUESTA ESA CANCION Y LA ESTA CARGANDO (o dice que la toca), no esta sordo ni
                    // la pareja es mala: es la red, que va lenta. Entonces NO cuenta para «Soloist sordo» (2 seguidas bloquearian pedir 2 min y
                    // reiniciarian a Soloist sin motivo) ni contra la pareja (3 sesiones asi y dejaria de sustituirse); si cuenta para el freno de
                    // las sustituciones, que solo hace que suenen tus MP3 al instante 10 min
                    RocolaOsSpotifyEstado st6 = RocolaOsSpotify.Estado;
                    bool cargando = Par != null && Par.Uri != null && st6.ItemUri == Par.Uri && (st6.Status == "buffering" || st6.Status == "playing");
                    bool soloistSano = noLlego && !cargando && RocolaOsSpotify.PuedePedir(out _);   // (antes de contarla: la segunda seguida ya bloquearia pedir)
                    sp.Dispose();   // (Cortada, sin devolver: el nucleo la remata con su pausa)
                    if (noLlego && !cargando) RocolaOsSpotify.NotaNoEmpezo();
                    RocolaOsRedVigila.Sospecha("una sustituida no empezo");   // (spotify-3)
                    // (2-12-2026, al correr las baterias) EL FRENO CUENTA SIEMPRE que se llega aqui (6 s sin un solo sonido), tambien si la pedida
                    // ya estaba en «Suena»: el nucleo la pasa a «Suena» en cuanto Soloist dice que la tiene puesta («buffering»), asi que con la
                    // red lenta noLlego es falso y el freno no contaba nada: cada sustituible esperaba sus 6 s de silencio, una tras otra.
                    RocolaOsCalidad.NotaNoEmpezo(Ruta);
                    Vuelve(0, cargando ? "Spotify no empezo a sonar en 6 s (Soloist la tenia cargando: la red va lenta)" : "Spotify no empezo a sonar en 6 s", soloistSano);
                    Array.Clear(buf, off, count);
                    return count;
                }
                return r;
            }
            private bool CercaDelFinal()
            {
                int ms = Par.DurSpMs > 0 ? Par.DurSpMs : Par.DurMp3Ms;
                return ms > 0 && sonidoAntes * 1000.0 / hz >= ms - 5000;
            }
            // lo que llego de Spotify (al principio del bloque: la fuente del nucleo pone su sonido primero y el silencio despues)
            private void Mide(float[] buf, int off, int cuadros)
            {
                if (e == null) return;
                for (int i = 0; i < cuadros; i++)
                {
                    long k = (sonidoAntes + i) / porTramo;
                    if (k >= e.Length) break;
                    float x = 0.5f * (buf[off + i * 2] + buf[off + i * 2 + 1]);
                    e[k] += x * x; n[k]++;
                }
            }
            private void Vuelve(double sonoSeg, string motivo, bool dePareja = false)
            {
                estado = Volviendo;
                Resultado(false);
                RocolaOsFuenteCalidad yo = this; double s = sonoSeg; string m = motivo; bool dp = dePareja;
                if (!RocolaOs.Encarga("calidad-vuelve", delegate { rocola.RocolaOsCalidadVuelve(yo, s, m, dp); })) abandona = true;
            }
            internal void Abandona() { abandona = true; }
            private void Resultado(bool natural)
            {
                if (Interlocked.Exchange(ref resultado, 1) != 0) return;
                if (sonidoAntes <= 0) return;
                RocolaOsCalidad.Encola(new RocolaOsCalidad.Resultado
                {
                    Ruta = Ruta, Id = Par.Id, Natural = natural, SonidoSeg = sonidoAntes / (double)hz, Hz = hz, E = e, N = n, Forma = forma,
                    Hasta = Environment.TickCount64 + 120000,
                });
            }
            // XP la cierra (acabo, SALTAR, la rocola se cierra, o tu MP3 entra en su lugar)
            public void Dispose()
            {
                if (estado == Esperando || estado == Sonando) Resultado(false);
                estado = Acabo;
                sp.Dispose();
            }
        }
    }
}
