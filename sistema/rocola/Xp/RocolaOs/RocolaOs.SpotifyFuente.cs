// SPOTIFY EN LA ROCOLA (fase 11, grupo spotify-xp): LA FUENTE DE SONIDO, una cancion de Spotify para la cadena de XP. Documento:
// FASE11_spotify-xp.md.
//
// Va DENTRO de Form1 porque IAudioSource es privada de Form1 (Codigo/Form1.Sonido.cs:1679). La abre OpenAudio de XP para una ruta
// «spotify:track:ID» (gancho g13: Codigo/Form1.Sonido.cs:1456) y la cadena de XP la trata como un archivo mas: el nivelado de las no medidas,
// el local, el billar, el limitador y la salida (R7). Lo que XP le hace a un ARCHIVO no va (el relleno del codificador, saltar silencios,
// el sello del archivo): OpenAudio devuelve esta fuente antes de todo eso.
//
// Del programa anterior (sistema/rocola/Motor/Spotify.cs, FuenteSpotify y SpotifyEnVivo, 6 y 7-11-2026) se COPIA la idea, no el codigo ni
// el enlace: el hilo del sonido toma lo que haya sin esperar nunca y rellena con silencio lo que no llego (la red que tarda); la cancion se
// da por acabada al llegar a su final de verdad (aqui: la frontera que marca el hilo de Spotify al ver que Soloist paso a otra, o su
// duracion), y si se atasca a media cancion se acaba. Lo nuevo: el sonido llega por el anillo (I1) y no por una tuberia, y el ritmo lo
// marca esta fuente (la tarjeta de la rocola).
//
// EL ORDEN DE UNA CANCION (todo en el hilo del sonido, sin esperar):
//   1. al abrirse no hace nada (XP la puede abrir antes de tiempo; aqui no se pide nada a Soloist)
//   2. la primera lectura: tira lo viejo del anillo, crea su peticion y la deja marcada (RocolaOsSpotify.Pide); el hilo de Spotify manda
//      activate (si hace falta), shuffle y repeat apagados y play con su uri, y apunta donde iba el anillo (EscritoAlPedir)
//   3. cuando Soloist dice que toca la suya (fase «Suena»), desde EscritoAlPedir lo que llega es suyo: se copia; lo que falta, silencio
//   4. acaba al llegar a su frontera o a su duracion (R4); o, sin sonar en 15 s, con el credito devuelto
//   5. al acabar devuelve lo ultimo (o 0: fin de la cancion para XP) y deja la peticion «acabada»: el hilo de Spotify la remata (pause para
//      que Soloist no siga solo, el credito si toca y la bitacora). A XP nunca le lanza un error: si falla, el credito se devuelve por el
//      camino de XP (RefundCredit y su mismo aviso, RocolaOsSpotifyDevuelve) y XP sigue con la siguiente como con una cancion que termino.
using System;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private sealed class RocolaOsFuenteSpotify : IAudioSource
        {
            internal const int NoEmpiezaMs = 15000;      // R4: no llega a sonar en 15 s desde el play
            internal const int SeguridadMs = 30000;      // (por si el hilo de Spotify no contestara: 30 s sin nada, se acaba)
            // (24-11-2026, revision de mejoras) con Soloist reiniciandose y una cortada que se intenta seguir (ContinuaLarga: 60 s), la seguridad
            // va a la par (un poco mas, para que decida primero el hilo de Spotify, que sabe el motivo)
            internal const int SeguridadLargaMs = RocolaOsSpotify.ContinuaLargaMs + 5000;
            internal const double PocoSonidoSeg = 10.0;   // R4: un fallo con menos de 10 s de sonido devuelve el credito
            // (27-11-2026, «devolver si se corta antes de la mitad») y un fallo que no se pudo seguir (o que no se intento: un corte con 10 s o mas
            // se intenta seguir una vez) devuelve el credito si lo sonado no llego a la mitad de lo que dura; desde la mitad, no (como desde el 22-11)
            internal const double MitadDeLaCancion = 0.5;
            // (revision «sonido-hilos-y-fallos») EL ARRANQUE SIN HUECO. Al abrirse la salida, el hilo de la musica de XP (BombaSonido) lee de
            // golpe su primer segundo y su colchon (ArranqueMs + ColchonMs) y despues va al paso de la tarjeta. El anillo solo guarda lo que
            // Soloist deja por delante (su tlength, unos 250 ms): si Soloist empieza DURANTE esa lectura de golpe, el anillo se seca y queda un
            // hueco de silencio dentro del primer segundo de la cancion (medido con el Soloist falso: 100 ms a los 0,8 s). Por eso la cancion
            // no empieza a leerse del anillo hasta que la fuente ya entrego eso (en silencio); con Soloist tardando lo de siempre en empezar
            // (la red) no cambia nada. Lo que llega mientras se queda en el anillo: no se pierde nada.
            internal const int ArranqueSinHuecoMs = BombaSonido.ArranqueMs + BombaSonido.ColchonMs + 100;
            private readonly string uri, titulo;
            private readonly int duracionCatalogoMs;
            private readonly NAudio.Wave.WaveFormat formato;
            private readonly int hz;
            private volatile float volumen = 1f;
            private volatile RocolaOsSpotifyPeticion p;
            private bool acabada, saltado;
            // (23-11-2026, revision) quien decide el final (Acaba en el hilo del sonido o Dispose desde la pantalla): solo el primero; y cerrada,
            // para que una primera lectura que se cruza con el cierre no pida nada a Soloist
            private int finDecidido; private volatile bool cerrada;
            private int desdeMs;                // (22-11-2026) retomada: la cancion empieza ahi (Salta, antes de la primera lectura)
            // (27-11-2026, spotify_arranque: RocolaOs.SpotifyArranque.cs) EL SILENCIO DEL PRINCIPIO: lo primero que llega de Soloist, mientras es silencio
            // digital o casi (<= UmbralSilencio), se consume del anillo sin entregarlo (hasta TopeSilencioMs); recortados: los cuadros quitados
            private bool recortaSilencio;
            private long recortados;
            private long sonidoAlAnclar;        // (22-11-2026) cuadrosSonido al re-anclar (un vaciado justo despues del seek no la acaba)
            private long anclaUsada = -1;       // (la 59, punto 7) el ancla que se tomo (el cuadro del anillo) y la correccion que se vio al tomarla
            private int anclaVista;
            private long inicioMs;
            private long cuadrosEntregados;     // lo que se le dio a XP (sonido y silencio): CurrentTime
            private long cuadrosSonido;         // lo que de verdad llego de Soloist
            private long inicioCancion = -1;    // el cuadro del anillo donde empieza (EscritoAlPedir)
            private long silencioAntes;         // cuadros de silencio antes del primer sonido (para TotalTime)
            private long ultimoSonidoMs;
            private int pausaVista = RocolaOsPausaFiesta.Veces; private long pausaGraciaMs;   // (la pausa del modo fiesta)
            private long huecoCuadros, subdesbAlSonar;   // (24-11-2026) diagnostico: silencio entregado tras el primer sonido, y los subdesbordes del anillo desde entonces
            private void MideDiagnostico(RocolaOsSpotifyPeticion q)
            {
                q.HuecoMs = (int)Math.Min(int.MaxValue, Interlocked.Read(ref huecoCuadros) * 1000 / Math.Max(1, hz));
                RocolaOsSpotifyAnillo an = RocolaOsSpotify.Anillo;
                q.Subdesb = an != null && Interlocked.Read(ref cuadrosSonido) > 0 ? Math.Max(0, an.Subdesbordes - subdesbAlSonar) : 0;
            }
            // (conversion de frecuencia, si el anillo trae otra que la declarada: revision «sonido-hilos-y-fallos»; antes se perdia un cuadro
            // en cada lectura -un chasquido cada 20 a 100 ms-: ahora lo que no se uso se queda para la siguiente)
            private float[] tmp;                // los cuadros del anillo que aun hacen falta (los primeros «tmpN»)
            private int tmpN;
            private double fase;                // la posicion fraccionaria dentro de tmp
            private RocolaOsHuecoSuave hueco;   // (la 59, fallas 7: RocolaOs.Sonido59b.cs)
            // (la 59, calidad 6) el convertidor bueno cuando el anillo no viene a la frecuencia declarada: cuantos cuadros entraron y salieron y
            // los convertidos que aun no se entregaron
            private SalidaNuevaEtapa conv;
            private int convDe, fifoN;
            private long convEntro, convSalio;
            private float[] fifo = Array.Empty<float>(), convFuera;
            private int contado;                // (1 mientras cuenta en LectoresAbiertos; Interlocked: lo sueltan Acaba y Dispose)
            // (calidad_spotify, la sustitucion invisible: RocolaOs.CalidadFuente.cs) una de tus canciones que suena desde Spotify NO se cobro
            // como de Spotify: si falla, su credito no se devuelve (suena tu MP3 en su lugar). Se pone antes de la primera lectura.
            internal bool SinDevolver;
            internal volatile bool Aparta;   // (D1) no llego a sonar: vuelve a la fila a esperar (RocolaOs.SpotifyEspera.cs); su credito no se devuelve aqui
            internal bool EsSustituida;     // (2-12-2026, el diario) la de una tuya que suena desde Spotify (la pone RocolaOs.CalidadFuente.cs): no cuenta como pedida de Spotify
            // (22-11-2026, spotify_eq y spotify_brillo: RocolaOs.SpotifyEq.cs) el corte de agudos de lo que llega, para su huella; null: como antes
            // (la 59, letra a su tiempo) POR DONDE VA LA CANCION: el silencio de espera del principio y los huecos de la red no son cancion
            // (RocolaOsLetraTramos, RocolaOs.LetraPalabras.cs). Lo escribe el hilo del sonido (solo sumas); lo lee la pantalla
            private readonly RocolaOsLetraTramos tramos = new RocolaOsLetraTramos();
            private long recorteAlAnclar;   // (la 69) lo recortado antes del ancla: ya va en la posicion del ancla
            private double letraBase;   // los segundos de la cancion que no salen de cuadrosSonido (retomada, ancla)
            private void LetraNota(int n)
            {
                double t0 = Interlocked.Read(ref cuadrosEntregados) / (double)hz + desdeMs / 1000.0, t1 = t0 + n / (double)hz;
                // (la 69) el silencio del principio que se quito ES de la grabacion (las 32 que sonaron mas de una vez en el bar: el mismo cada vez): la letra
                // cuenta desde el principio de la grabacion. Sin sumarlo salia tarde ese rato (0,15 s de mediana, hasta 1,5)
                tramos.Nota(t0, t1, letraBase + (Interlocked.Read(ref cuadrosSonido) + recortados) / (double)hz - t1);
            }
            internal double LetraDonde(double t) { return tramos.Donde(t, desdeMs / 1000.0); }
            internal double RecorteSeg { get { return Interlocked.Read(ref recortados) / (double)hz; } }   // (la 69) el silencio del principio que se quito: es de la grabacion, tu MP3 tambien sigue contandolo
            internal double LetraFin { get { return tramos.Donde(double.MaxValue, desdeMs / 1000.0); } }   // (la 69, para la bitacora) por donde iba la letra al acabar
            internal double CasaSeg { get { RocolaOsSpotifyPeticion q = p; return q != null && q.DeLaCasa ? Volatile.Read(ref q.CasaPosMs) / 1000.0 : 0; } }
            // (para la bitacora, en segundos): lo que se espero en silencio, lo recortado del principio y los huecos a media cancion
            internal void LetraCuentas(out double espera, out double recorte, out double huecos)
            {
                espera = Interlocked.Read(ref silencioAntes) / (double)hz; recorte = Interlocked.Read(ref recortados) / (double)hz; huecos = Interlocked.Read(ref huecoCuadros) / (double)hz;
            }
            internal int CancionMs { get { RocolaOsSpotifyPeticion q = p; int ms = q != null ? Volatile.Read(ref q.DuracionMs) : 0; return ms > 0 ? ms : duracionCatalogoMs; } }   // (d60) lo que dura la cancion (la que dice Soloist al sonar, o la del catalogo; 0: no se sabe)
            internal double SonidoSeg { get { return CuadrosSonido / (double)hz; } }   // (para la pausa: sin contar el silencio)
            internal long CuadrosSonido { get { return Interlocked.Read(ref cuadrosSonido); } }   // lo que de verdad llego de Soloist
            internal bool Terminada { get { return acabada; } }                                    // (la lee el mismo hilo que lee)
            internal int FinMotivo { get { RocolaOsSpotifyPeticion q = p; return q != null ? q.FinMotivo : 0; } }
            // (2-12-2026, N3) la fase de su pedida a Soloist (-1: aun sin pedida): la sustitucion mira si llego a «Suena» antes de rendirse a los 6 s
            internal int FasePedida { get { RocolaOsSpotifyPeticion q = p; return q != null ? Volatile.Read(ref q.Fase) : -1; } }

            internal RocolaOsFuenteSpotify(string uri, string titulo, int duracionMs)
            {
                this.uri = uri; this.titulo = titulo; duracionCatalogoMs = duracionMs;
                RocolaOsSpotifyAnillo a = RocolaOsSpotify.Anillo;
                int f = a != null ? a.Frecuencia : 0;
                // la del anillo; sin flujo (0: Soloist aun no abrio el suyo, o lo cierra entre canciones), la ULTIMA que tuvo (revision: asi la
                // declarada es la de verdad y XP la convierte como con un archivo); sin ninguna, 44,1 kHz (la de Spotify)
                if (!(f >= 8000 && f <= 192000)) f = Volatile.Read(ref RocolaOsSpotify.UltimaFrecuencia);
                hz = (f >= 8000 && f <= 192000) ? f : 44100;
                formato = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(hz, 2);
            }
            public NAudio.Wave.WaveFormat WaveFormat { get { return formato; } }
            public float Volume { set { volumen = value; } }
            public TimeSpan CurrentTime { get { return TimeSpan.FromSeconds(Interlocked.Read(ref cuadrosEntregados) / (double)hz + desdeMs / 1000.0 + (p != null && p.DeLaCasa ? Volatile.Read(ref p.CasaPosMs) / 1000.0 : 0)); } }
            // LO QUE DURA: 0 hasta que suena (asi XP no le pone fundido de salida: su silencio de espera al principio lo correria antes de tiempo;
            // la cancion de Spotify trae su propio final); despues, su duracion mas lo que espero en silencio (para la barra de lo que suena)
            public TimeSpan TotalTime
            {
                get
                {
                    RocolaOsSpotifyPeticion q = p;
                    int ms = q != null && Volatile.Read(ref q.DuracionMs) > 0 ? Volatile.Read(ref q.DuracionMs) : duracionCatalogoMs;
                    if (Interlocked.Read(ref cuadrosSonido) == 0 || ms <= 0) return TimeSpan.Zero;
                    return TimeSpan.FromSeconds(DuraSeg(ms, Interlocked.Read(ref silencioAntes), Interlocked.Read(ref recortados), hz));
                }
            }
            // (la 59, punto 10) LO QUE DURA PARA XP, en segundos: la duracion de la cancion mas el silencio que se entrego esperando a que sonara. Los ceros
            // del arranque recortados YA NO SE RESTAN: desde la 51 (5-12-2026) el final por duracion llega ese rato mas tarde (Read: se le suman, hasta
            // TopeSilencioMs), asi que al acabar se entrego la duracion entera mas la espera. Antes se restaban: la barra llegaba al final hasta 1,5 s
            // antes y el telefono se perdia la ventana de «por acabar». Lo que pasara del tope (no pasa: el recorte se detiene ahi) si se resta, igual que en Read.
            internal static double DuraSeg(int durMs, long silencioAntes, long recortados, int hz)
            {
                long tope = (long)hz * RocolaOsSpotifyArranque.TopeSilencioMs / 1000;
                return durMs / 1000.0 + (silencioAntes - Math.Max(0L, recortados - tope)) / (double)Math.Max(1, hz);
            }
            // (22-11-2026) LA RETOMADA DE XP (volvio el aparato de sonido): sigue desde donde iba (play y seek de Soloist; RocolaOs.Spotify.cs) y,
            // como ya sono, su credito no se devuelve aunque falle. Antes no hacia nada: empezaba desde el principio como una peticion nueva y,
            // si fallaba en sus primeros 10 s, devolvia el credito de una cancion que ya habia sonado.
            public void Salta(TimeSpan donde)
            {
                if (p != null) return;   // (solo antes de la primera lectura, como la llama XP: StartOpenedTrack)
                int ms = (int)Math.Min(int.MaxValue, Math.Max(0, donde.TotalMilliseconds));
                if (ms < 500) return;
                desdeMs = ms;
                SinDevolver = true;
                RocolaOsSpotify.Apunta("retomada " + uri + " (" + titulo + ") desde " + (ms / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s: ya sono, no se devuelve");
            }

            public int Read(float[] buffer, int offset, int count) { return Read(buffer.AsSpan(offset, count)); }
            public int Read(Span<float> d)
            {
                if (acabada || cerrada) return 0;
                RocolaOsSpotifyAnillo a = RocolaOsSpotify.Anillo;
                long ahora = Environment.TickCount64;
                if (p == null)
                {   // LA PRIMERA LECTURA: ahora si se le pide a Soloist
                    // (rapido-spotify) o ya se le pidio al acabar la de antes (el play adelantado): se toma esa, y lo que Soloist ya dejo en el anillo
                    // desde su play no se tira (es suyo: la fuente empieza donde dice su EscritoAlPedir, como siempre)
                    RocolaOsSpotifyPeticion ya = desdeMs > 0 ? null : RocolaOsSpotify.TomaAdelantada(uri);
                    p = ya ?? new RocolaOsSpotifyPeticion(uri, titulo, duracionCatalogoMs);
                    letraBase = desdeMs / 1000.0;
                    if (desdeMs > 0) { p.DesdeMs = desdeMs; p.SeekMs = desdeMs; Volatile.Write(ref p.PosicionMs, desdeMs); }
                    inicioMs = ultimoSonidoMs = ahora;
                    if (EsSustituida) p.Sustituida = true;   // (2-12-2026, el diario)
                    if (ya == null && desdeMs <= 0 && RocolaOsCasaReg.Toma(uri)) { p.DeLaCasa = true; SinDevolver = true; }   // (4-12-2026, encargo TS) una «puesta por la casa»: nada se devuelve
                    recortaSilencio = desdeMs <= 0 && RocolaOsSpotifyArranque.Va;   // (27-11-2026: no una retomada)
                    if (a != null && ya == null) a.Tira();
                    if (cerrada)
                    {
                        acabada = true;
                        if (ya != null && Interlocked.Exchange(ref finDecidido, 1) == 0)
                        {
                            ya.FinMotivo = RocolaOsSpotify.CerrandoLaRocola ? RocolaOsSpotifyPeticion.Cierre : RocolaOsSpotifyPeticion.Cortada;
                            ya.Devolver = false;
                            Volatile.Write(ref ya.Fase, RocolaOsSpotifyPeticion.Acabada);
                        }
                        return 0;
                    }   // (23-11-2026: la cerraron mientras empezaba: no se pide)
                    if (Interlocked.Exchange(ref contado, 1) == 0) Interlocked.Increment(ref RocolaOsSpotify.LectoresAbiertos);
                    // (30-11-2026, revision de sistema-48) si Dispose entro entre la comprobacion y el conteo, ya solto con contado == 0: se suelta aqui y no se pide
                    if (cerrada) { Suelta(); acabada = true; return 0; }
                    RocolaOsSpotify.Pide(p);
                }
                // LA PAUSA DEL MODO FIESTA: los relojes no corren en ella, y el vaciado que deja la pausa de Soloist no es «empezo otra cosa»
                if (RocolaOsPausaFiesta.Veces != pausaVista || RocolaOsPausaFiesta.Quiere)
                {
                    pausaVista = RocolaOsPausaFiesta.Veces; pausaGraciaMs = ahora + 6000;
                    ultimoSonidoMs = ahora; if (Interlocked.Read(ref cuadrosSonido) == 0) inicioMs = ahora;
                }
                int pedidos = d.Length / 2;
                int n = 0;
                // NADA SE OYE HASTA QUE SOLOIST DICE QUE TOCA ESTA (fase «Suena», la pone el hilo de Spotify): lo que llegue antes al anillo se
                // queda ahi (sin perderse) y, si en ese rato Soloist toco otra cosa, el hilo de Spotify mueve el ancla y eso no se oye (revision:
                // antes se oia todo lo que llegaba desde el play, tambien lo que pusiera un celular en la espera). La fase se lee ANTES que el ancla.
                int fasePedida = Volatile.Read(ref p.Fase);
                long ep = fasePedida >= RocolaOsSpotifyPeticion.Suena ? Interlocked.Read(ref p.EscritoAlPedir) : -1;
                long frontera = Interlocked.Read(ref p.Frontera);
                bool porDuracion = false;
                if (ep >= 0 && a != null && Interlocked.Read(ref cuadrosSonido) == 0 && Interlocked.Read(ref cuadrosEntregados) < (long)hz * ArranqueSinHuecoMs / 1000)
                    a.SaltaVaciado();   // (el arranque sin hueco: aun no; los vaciados si se saltan, como esperando)
                else if (ep >= 0 && a != null)
                {
                    // (22-11-2026) re-anclada (retomada o seguida tras un corte): lo de despues del play y el seek es de esa posicion
                    long an = Interlocked.Read(ref p.Ancla);
                    if (an >= 0 && Interlocked.CompareExchange(ref p.Ancla, -1, an) == an)
                    {
                        a.SaltaA(an);
                        anclaVista = Volatile.Read(ref p.AnclaCorregida); anclaUsada = an;   // (la 59, punto 7: antes de leer la posicion del ancla)
                        inicioCancion = an - (long)Math.Round(Volatile.Read(ref p.AnclaPosMs) / 1000.0 * FrecuenciaAnillo(a));
                        saltado = true; tmpN = 0; fase = 0; conv = null; fifoN = 0; if (Interlocked.Read(ref cuadrosSonido) > 0) hueco.Pega();
                        sonidoAlAnclar = Interlocked.Read(ref cuadrosSonido); recorteAlAnclar = recortados;
                        letraBase = Volatile.Read(ref p.AnclaPosMs) / 1000.0 - (sonidoAlAnclar + recorteAlAnclar) / (double)hz;
                    }
                    else if (!saltado) { a.SaltaA(ep); inicioCancion = ep - (long)Math.Round(desdeMs / 1000.0 * FrecuenciaAnillo(a)); saltado = true; }
                    else if (anclaUsada >= 0 && Volatile.Read(ref p.AnclaCorregida) != anclaVista)
                    {   // (la 59, punto 7) Soloist no dejo adelantar (el seek de la retomada o de la cortada): lo que llega desde el ancla es la cancion desde su
                        // principio. Solo se rehace la cuenta de donde va (sin mover lo que se lee: nada se repite ni se salta); la retomada ya no cuenta su «desde»
                        anclaVista = Volatile.Read(ref p.AnclaCorregida);
                        inicioCancion = anclaUsada - (long)Math.Round(Volatile.Read(ref p.AnclaPosMs) / 1000.0 * FrecuenciaAnillo(a));
                        if (Volatile.Read(ref p.AnclaPosMs) == 0) desdeMs = 0;
                        letraBase = Volatile.Read(ref p.AnclaPosMs) / 1000.0 - (sonidoAlAnclar + recorteAlAnclar) / (double)hz;
                    }
                    // donde acaba: su frontera (Soloist paso a otra) o su duracion desde que empezo, lo primero
                    long hasta = frontera;
                    int durMs = Volatile.Read(ref p.DuracionMs);
                    if (durMs > 0)
                    {
                        // (5-12-2026, revision 51) los ceros del arranque recortados (tope 1,5 s) se creian de Soloist (la 69: son de la grabacion; esto queda de tope, manda la frontera): el final
                        // real llega ese rato mas tarde. Se suman a la duracion; la frontera de Soloist sigue acotando el final (hasta = el menor).
                        long recAnillo = (long)Math.Round(Math.Min(recortados, (long)hz * RocolaOsSpotifyArranque.TopeSilencioMs / 1000) * (double)FrecuenciaAnillo(a) / hz);
                        long porDur = inicioCancion + (long)Math.Round(durMs / 1000.0 * FrecuenciaAnillo(a)) + recAnillo;
                        firmeDesde = porDur - 2L * FrecuenciaAnillo(a);   // (5-12-2026) la frontera de un final natural cae a menos de 2 s de la duracion
                        if (porDur < hasta) { hasta = porDur; porDuracion = true; }
                    }
                    long leidoDespues; bool vaciado;
                    // un vaciado a media cancion (ya sonando) es que Soloist empezo otra cosa (un celular, un salto): ahi acaba, sin oirla
                    bool yaSuena = Interlocked.Read(ref cuadrosSonido) - sonidoAlAnclar > hz / 2 && ahora >= pausaGraciaMs;
                    n = TomaConvertida(a, d, pedidos, hasta, yaSuena, out leidoDespues, out vaciado);
                    if (vaciado && yaSuena) { RocolaOsSpotify.Apunta("vaciado a media cancion en " + uri + ": acaba ahi"); return Acaba(d, 0, RocolaOsSpotifyPeticion.OtraCancion); }
                    if (recortaSilencio) { n = RecortaSilencioInicial(a, d, n, pedidos, hasta, yaSuena, ref leidoDespues); if (recortados > 0) ultimoSonidoMs = ahora; }
                    if (n > 0)
                    {
                        if (Interlocked.Read(ref cuadrosSonido) == 0)
                        {
                            Interlocked.Exchange(ref silencioAntes, Interlocked.Read(ref cuadrosEntregados));
                            // (2-12-2026, el diario) dos numeros en la pedida (nada de listas ni de E/S aqui): el silencio que ya se entrego y lo que paso desde que XP la abrio
                            Volatile.Write(ref p.SilencioAntesMs, (int)Math.Min(int.MaxValue, Interlocked.Read(ref cuadrosEntregados) * 1000 / Math.Max(1, hz)));
                            Volatile.Write(ref p.SuenaTrasMs, (int)Math.Min(int.MaxValue, Math.Max(0, ahora - inicioMs)));
                            subdesbAlSonar = a.Subdesbordes;
                            Form1.RocolaOsInfSpotifyBien();   // (fiesta-4) Spotify vuelve a sonar
                            RocolaOsSpotifySono.PrimerSonido(uri);
                            Form1.RocolaOsSpEsperaSono();   // (4-12-2026, SV) el primer sonido: «Cargando de Spotify…» se va
                        }
                        Interlocked.Add(ref cuadrosSonido, n);
                        LetraNota(n);
                        ultimoSonidoMs = ahora;
                        long pos = (leidoDespues - inicioCancion) * 1000 / FrecuenciaAnillo(a);
                        if (pos > 0) Volatile.Write(ref p.PosicionMs, (int)Math.Min(int.MaxValue, pos));
                    }
                    if (n < pedidos && leidoDespues >= hasta && hasta != long.MaxValue)
                    {
                        if (porDuracion && hasta != frontera)
                        {   // (5-12-2026, diagnostico del corte abrupto del final) acaba por la duracion: cuanto habia escrito sin leer y que decia Soloist (una vez: Acaba cierra la fuente)
                            RocolaOsSpotifyEstado sd = RocolaOsSpotify.Estado;
                            RocolaOsSpotify.Apunta("fin por duracion de " + uri + ": quedaban " + Math.Max(0, a.Escrito - leidoDespues) * 1000 / FrecuenciaAnillo(a) + " ms escritos sin leer (ceros del arranque sumados: " + (long)Math.Round(recortados * 1000.0 / hz) + " ms); Soloist: "
                                + (sd.Status.Length > 0 ? sd.Status : "-") + (sd.ItemUri.Length > 0 ? " «" + sd.ItemUri + "»" : ""));
                        }
                        return Acaba(d, n, porDuracion && hasta != frontera ? RocolaOsSpotifyPeticion.Termino : Volatile.Read(ref p.Motivo));
                    }
                }
                else if (Volatile.Read(ref p.Motivo) != 0 && frontera != long.MaxValue)
                    return Acaba(d, 0, Volatile.Read(ref p.Motivo));   // (se acabo antes de mandar play: la rocola se cierra, sin sesion...)
                else if (a != null && fasePedida == RocolaOsSpotifyPeticion.Mandada) a.SaltaVaciado();   // (esperando: sin consumir, pero el vaciado si se salta)
                // sin sonar en 15 s desde que se pidio: se acaba y el credito vuelve (R4); y la seguridad de 30 s sin nada
                if (Interlocked.Read(ref cuadrosSonido) == 0 && ahora - inicioMs > NoEmpiezaMs) return Acaba(d, n, RocolaOsSpotifyPeticion.NoEmpezo);
                if (ahora - Math.Max(ultimoSonidoMs, p.Continuada ? p.ContinuaDesdeMs : 0) > (p.Continuada && p.ContinuaLarga ? SeguridadLargaMs : SeguridadMs)) return Acaba(d, n, RocolaOsSpotifyPeticion.SinSonido);
                // lo que no llego, en silencio (la red que tarda); la cancion sigue
                if (n * 2 < d.Length)
                {
                    d.Slice(n * 2).Clear();
                    if (Interlocked.Read(ref cuadrosSonido) > 0) Interlocked.Add(ref huecoCuadros, pedidos - n);   // (24-11-2026: un hueco a media cancion, para el diagnostico del «acabo»)
                }
                Aplica(d.Slice(0, n * 2));
                if (Interlocked.Read(ref cuadrosSonido) > 0) hueco.Pasa(d.Slice(0, pedidos * 2), n, hz);
                Interlocked.Add(ref cuadrosEntregados, pedidos);
                return pedidos * 2;
            }
            // (27-11-2026, spotify_arranque) EL SILENCIO DEL PRINCIPIO. Lo que llega de Soloist al empezar una cancion trae a veces silencio digital
            // (ceros: lo que el decodificador entrega antes de la musica) y el anillo lo da a la velocidad del lector: quitarlo es consumirlo sin
            // entregarlo. Aqui, en el hilo del sonido y sin esperar: mientras lo recien llegado sea silencio (todo <= UmbralSilencio, -80 dBFS: ni
            // la musica mas suave de un principio), se descarta y se vuelve a tomar del anillo (hasta 16 veces por lectura); en cuanto hay musica
            // se quitan los ceros de delante y se sigue sin tocar nada (la musica pasa tal cual: solo un fundido de 1 ms en su primer cuadro, para
            // que si empieza lejos de cero no haya chasquido). Tope: TopeSilencioMs en total (lo mas largo es de la grabacion: un silencio de
            // verdad, una pista oculta). No se recorta una retomada ni lo que sigue a un corte. Devuelve los cuadros que quedan en d.
            private int RecortaSilencioInicial(RocolaOsSpotifyAnillo a, Span<float> d, int n, int pedidos, long hasta, bool paraEnVaciado, ref long leidoDespues)
            {
                long tope = (long)hz * RocolaOsSpotifyArranque.TopeSilencioMs / 1000;
                // (27-11-2026, revision) 16 vueltas de ANALISIS (la 17.a solo mira lo ya tomado, sin tomar mas): antes la ultima toma, sin mirar, se
                // devolvia como si fuera sonido (silencio contado como sonido, o musica sin recortar); ahora lo que no se pudo mirar no se entrega
                for (int vuelta = 0; vuelta <= 16 && n > 0 && recortaSilencio; vuelta++)
                {
                    int k = 0;
                    float u = RocolaOsSpotifyArranque.UmbralSilencio;
                    while (k < n && Math.Abs(d[k * 2]) <= u && Math.Abs(d[k * 2 + 1]) <= u) k++;
                    long cabe = Math.Max(0, tope - recortados);
                    bool musica = k < n;
                    if (k > cabe) { k = (int)cabe; musica = true; recortaSilencio = false; }   // (el tope: lo que queda es de la grabacion y pasa)
                    recortados += k;
                    if (k > 0 && k < n)
                    {   // lo que quedaba de la musica, al principio de d, y su primer cuadro con un fundido de 1 ms
                        d.Slice(k * 2, (n - k) * 2).CopyTo(d);
                        n -= k;
                    }
                    else if (k > 0 && k == n) n = 0;
                    if (musica)
                    {
                        recortaSilencio = false;
                        if (recortados > 0)
                        {
                            int f = Math.Min(n, Math.Max(1, hz / 1000));
                            for (int i = 0; i < f; i++) { float g = (i + 1) / (float)(f + 1); d[i * 2] *= g; d[i * 2 + 1] *= g; }
                            if (recortados >= hz / 200) RocolaOsSpotifyArranque.Recortado(uri, recortados * 1000.0 / hz, tope == recortados, Environment.TickCount64 - inicioMs, Interlocked.Read(ref cuadrosEntregados) * 1000.0 / hz);   // (menos de 5 ms no se apunta: el primer cuadro de un seno)
                        }
                        // lo que falta para llenar la lectura (los ceros quitados dejaron el final de d vacio): del anillo, para que la musica no se
                        // quede con un hueco de silencio justo detras de su primer cuadro
                        int faltan = pedidos - n;
                        while (faltan > 0)
                        {
                            bool vac2; long lr;
                            int m = TomaConvertida(a, d.Slice(n * 2), faltan, hasta, paraEnVaciado, out lr, out vac2);
                            if (m <= 0) break;
                            leidoDespues = lr; n += m; faltan -= m;
                        }
                        return n;
                    }
                    if (recortados >= tope) { recortaSilencio = false; RocolaOsSpotifyArranque.Recortado(uri, recortados * 1000.0 / hz, true, Environment.TickCount64 - inicioMs, Interlocked.Read(ref cuadrosEntregados) * 1000.0 / hz); return 0; }
                    // todo era silencio: lo siguiente que haya en el anillo (en la vuelta 17 no se toma mas: no se podria mirar)
                    if (vuelta == 16) return 0;
                    bool vac;
                    n = TomaConvertida(a, d, pedidos, hasta, paraEnVaciado, out leidoDespues, out vac);
                }
                return n;
            }
            private long firmeDesde = long.MaxValue;   // (5-12-2026) ver RocolaOsSpotifyAnillo.Toma
            private static int FrecuenciaAnillo(RocolaOsSpotifyAnillo a) { int f = a.Frecuencia; return f >= 8000 && f <= 192000 ? f : 44100; }
            // LO QUE HAY EN EL ANILLO, a la frecuencia que se declaro: igual (lo normal) o convertido (si el anillo trae otra que la declarada al
            // abrirse: Soloist abrio su flujo despues, o lo cambio). (La 59, calidad 6) con el sinc de la rocola; la interpolacion lineal de antes
            // queda solo para una frecuencia que el sinc no admita. La lineal guarda entre lecturas los cuadros que aun hacen falta (tmp/tmpN) y
            // la posicion (fase): la onda sigue sin saltos (revision: antes se perdia un cuadro por lectura, un chasquido cada 20 a 100 ms).
            private int TomaConvertida(RocolaOsSpotifyAnillo a, Span<float> d, int pedidos, long hasta, bool paraEnVaciado, out long leidoDespues, out bool vaciado)
            {
                int fa = FrecuenciaAnillo(a);
                if (fa == hz) { tmpN = 0; fase = 0; conv = null; fifoN = 0; return a.Toma(d.Slice(0, pedidos * 2), hasta, paraEnVaciado, out leidoDespues, out vaciado, p, firmeDesde); }
                if (SalidaNuevaEtapa.SePuede(fa, hz)) return TomaConSinc(a, fa, d, pedidos, hasta, paraEnVaciado, out leidoDespues, out vaciado);
                double paso = fa / (double)hz;
                // la salida j esta en x = fase + j*paso y necesita los cuadros floor(x) y floor(x)+1
                int necesito = (int)Math.Floor(fase + (pedidos - 1) * paso) + 2;
                if (tmp == null || tmp.Length < necesito * 2) { float[] t2 = new float[necesito * 2 + 64]; if (tmp != null) Array.Copy(tmp, t2, tmpN * 2); tmp = t2; }
                leidoDespues = 0; vaciado = false;
                if (tmpN < necesito)
                {
                    int k = a.Toma(tmp.AsSpan(tmpN * 2, (necesito - tmpN) * 2), hasta, paraEnVaciado, out leidoDespues, out vaciado, p, firmeDesde);
                    if (vaciado && paraEnVaciado) { tmpN = 0; fase = 0; return 0; }
                    if (vaciado) { Array.Copy(tmp, tmpN * 2, tmp, 0, k * 2); tmpN = 0; fase = 0; }   // (lo de antes del vaciado no se oye: solo lo nuevo)
                    tmpN += k;
                }
                else leidoDespues = a.Leido;
                int hechos = 0;
                double x = fase;
                while (hechos < pedidos)
                {
                    int i = (int)x;
                    if (i + 1 >= tmpN) break;
                    float t = (float)(x - i);
                    float l0 = tmp[i * 2], r0 = tmp[i * 2 + 1];
                    d[hechos * 2] = l0 + (tmp[(i + 1) * 2] - l0) * t;
                    d[hechos * 2 + 1] = r0 + (tmp[(i + 1) * 2 + 1] - r0) * t;
                    hechos++; x += paso;
                }
                // se quitan los cuadros que ya no hacen falta (los de antes de floor(x)); lo demas se queda para la siguiente lectura
                int quita = Math.Min((int)x, tmpN);
                if (quita > 0) { Array.Copy(tmp, quita * 2, tmp, 0, (tmpN - quita) * 2); tmpN -= quita; }
                fase = x - quita;
                return hechos;
            }
            private void NuevoConvertidor(int fa) { conv = new SalidaNuevaEtapa(fa, hz); convDe = fa; fifoN = 0; convEntro = convSalio = 0; }
            private void Guarda(int cuadros)
            {
                if (fifo.Length < (fifoN + cuadros) * 2) Array.Resize(ref fifo, (fifoN + cuadros) * 2 + 1024);
                if (cuadros > 0) Array.Copy(convFuera, 0, fifo, fifoN * 2, cuadros * 2);
                fifoN += cuadros; convSalio += cuadros;
            }
            // como TomaConvertida, con el convertidor de la salida (empuja: nunca ve el anillo vacio como un final). Lleva dentro media ventana
            // (unos 2 ms), que sale al llegar al final de la cancion
            private int TomaConSinc(RocolaOsSpotifyAnillo a, int fa, Span<float> d, int pedidos, long hasta, bool paraEnVaciado, out long leidoDespues, out bool vaciado)
            {
                if (conv == null || convDe != fa) NuevoConvertidor(fa);
                leidoDespues = a.Leido; vaciado = false;
                if (fifoN < pedidos)
                {
                    int mitad = (int)Math.Ceiling(96.0 * Math.Max(1.0, (double)fa / hz));
                    long quiere = (long)Math.Ceiling((convSalio + pedidos - fifoN) * (double)fa / hz) + mitad + 1 - convEntro;
                    if (quiere > 0)
                    {
                        if (tmp == null || tmp.Length < quiere * 2) tmp = new float[quiere * 2 + 64];
                        int k = a.Toma(tmp.AsSpan(0, (int)quiere * 2), hasta, paraEnVaciado, out leidoDespues, out vaciado, p, firmeDesde);
                        if (vaciado && paraEnVaciado) { conv = null; fifoN = 0; return 0; }
                        if (vaciado) NuevoConvertidor(fa);   // (lo de antes del vaciado no se oye: solo lo nuevo)
                        if (k > 0) { convEntro += k; Guarda(conv.Empuja(tmp, 0, k, ref convFuera)); }
                    }
                    if (fifoN < pedidos && hasta != long.MaxValue && leidoDespues >= hasta) { Guarda(conv.Agota(ref convFuera)); conv = null; }
                }
                int n = Math.Min(fifoN, pedidos);
                fifo.AsSpan(0, n * 2).CopyTo(d);
                fifoN -= n;
                if (fifoN > 0) Array.Copy(fifo, n * 2, fifo, 0, fifoN * 2);
                return n;
            }
            private void Aplica(Span<float> d)
            {
                float v = volumen;
                if (v != 1f) for (int i = 0; i < d.Length; i++) d[i] *= v;
            }
            // SE ACABO: lo ultimo que llego y la peticion «acabada» (el hilo de Spotify la remata). Un fallo con poco sonido devuelve el credito.
            private int Acaba(Span<float> d, int n, int motivo)
            {
                acabada = true;
                if (Interlocked.Exchange(ref finDecidido, 1) != 0) return 0;   // (ya la cerro Dispose: su final manda)
                double seg = Interlocked.Read(ref cuadrosSonido) / (double)hz;
                int durMs = Volatile.Read(ref p.DuracionMs);
                // (22-11-2026) donde iba en la cancion (con la retomada y lo seguido tras un corte), para saber si acabo de verdad
                double enCancion = Math.Max(seg + desdeMs / 1000.0, Volatile.Read(ref p.PosicionMs) / 1000.0);
                bool natural = motivo == RocolaOsSpotifyPeticion.Termino
                    || ((motivo == RocolaOsSpotifyPeticion.OtraCancion || motivo == RocolaOsSpotifyPeticion.Parada) && durMs > 0 && enCancion * 1000 >= durMs - 5000);
                p.TerminoReal = motivo == RocolaOsSpotifyPeticion.Termino;   // (23-11-2026: antes de cambiar el motivo; para la salvaguarda del adelanto)
                if (motivo == RocolaOsSpotifyPeticion.SinMotivo) motivo = RocolaOsSpotifyPeticion.Termino;
                int durRefMs = durMs > 0 ? durMs : duracionCatalogoMs;
                bool antesDeLaMitad = durRefMs > 0 && enCancion * 1000 < durRefMs * MitadDeLaCancion;   // (27-11-2026)
                // (2-12-2026, N4) Rechazada: Soloist contesto con error al play (no se puede tocar): el credito vuelve, como un «no empezo» pero sin esperar 15 s
                bool devolver = !SinDevolver && (motivo == RocolaOsSpotifyPeticion.NoEmpezo || motivo == RocolaOsSpotifyPeticion.Rechazada || (!natural && motivo != RocolaOsSpotifyPeticion.Cierre && (enCancion < PocoSonidoSeg || antesDeLaMitad)));
                // (D1) nunca sono y no es por la cancion (no la rechazo): no se tira, espera
                if (rocolaOsSpEsperaVa && !EsSustituida && !p.DeLaCasa && desdeMs == 0 && seg < 1.0
                    && (motivo == RocolaOsSpotifyPeticion.NoEmpezo || motivo == RocolaOsSpotifyPeticion.SinSesion || motivo == RocolaOsSpotifyPeticion.WsCaido || motivo == RocolaOsSpotifyPeticion.SinSonido))
                { Aparta = true; devolver = false; }
                p.DevueltaPorMitad = devolver && motivo != RocolaOsSpotifyPeticion.NoEmpezo && motivo != RocolaOsSpotifyPeticion.Rechazada && enCancion >= PocoSonidoSeg;
                p.EnCancionMs = (int)Math.Min(int.MaxValue, enCancion * 1000);
                if (motivo == RocolaOsSpotifyPeticion.NoEmpezo) RocolaOsSpotify.NotaNoEmpezo();   // (30-11-2026, revision) Soloist con sesion que no toca
                if (motivo == RocolaOsSpotifyPeticion.NoEmpezo || motivo == RocolaOsSpotifyPeticion.SinSonido) RocolaOsRedVigila.Sospecha("una de Spotify no sono");   // (spotify-3)
                p.FinMotivo = natural ? RocolaOsSpotifyPeticion.Termino : motivo;
                if (motivo == RocolaOsSpotifyPeticion.NoEmpezo || motivo == RocolaOsSpotifyPeticion.SinSonido || motivo == RocolaOsSpotifyPeticion.SinSesion || motivo == RocolaOsSpotifyPeticion.WsCaido)
                    Form1.RocolaOsInfSpotifyNoSono(p.Uri);   // (fiesta-4) la del infinito que no sono: despues, tu musica
                if (!natural) Form1.RocolaOsInfFalloSpotify(p.Uri);   // (la 59, bug infinito-6) acabo sola sin llegar a su final: si era del infinito, no la salto el dueno
                p.Devolver = devolver;
                p.SegundosSonados = seg; p.RecortadoSeg = recortados / (double)hz;
                MideDiagnostico(p);
                Suelta();
                Volatile.Write(ref p.Fase, RocolaOsSpotifyPeticion.Acabada);
                Aplica(d.Slice(0, n * 2));
                hueco.Pasa(d.Slice(0, n * 2), n, hz);   // (lo ultimo de la cancion, si venia de un hueco, tambien sube)
                Interlocked.Add(ref cuadrosEntregados, n);
                return n * 2;
            }
            // (atomico: si Acaba y Dispose se cruzaran, LectoresAbiertos no puede quedar en -1; con -1 el lector_presente ya no subiria nunca y
            // ninguna de Spotify volveria a sonar)
            private void Suelta() { if (Interlocked.Exchange(ref contado, 0) == 1) Interlocked.Decrement(ref RocolaOsSpotify.LectoresAbiertos); }
            // XP la cierra (acabo, SALTAR, otra cancion, la rocola se cierra): si aun sonaba, la rocola la corto (sin devolver: como una de XP saltada)
            public void Dispose()
            {
                cerrada = true;
                RocolaOsSpotifyPeticion q = p;
                if (q != null && Interlocked.Exchange(ref finDecidido, 1) == 0)
                {
                    acabada = true;
                    q.FinMotivo = RocolaOsSpotify.CerrandoLaRocola ? RocolaOsSpotifyPeticion.Cierre : RocolaOsSpotifyPeticion.Cortada;
                    q.SegundosSonados = Interlocked.Read(ref cuadrosSonido) / (double)hz;
                    q.Devolver = false;
                    MideDiagnostico(q);
                    Suelta();
                    Volatile.Write(ref q.Fase, RocolaOsSpotifyPeticion.Acabada);
                }
                Suelta();   // (la 59) y si el final ya estaba decidido (SaltoDevuelve) y un Read alcanzo a contarse despues; soltar dos veces no hace nada
            }
            // (la 59, ERRORES-59 punto 23) «SALTAR» DESDE EL TELEFONO. Antes nadie devolvia el credito de una de Spotify pagada que se saltaba: el
            // telefono creia que la devolvia su nucleo y la fuente, al cerrarla la rocola, nunca devuelve. Ahora el telefono se lo pregunta aqui JUSTO
            // ANTES de saltarla (en el hilo de la pantalla), con la misma regla que una MP3: antes de su mitad, si; y si aun no sonaba nada, tambien.
            // Lo que no se cobro como de Spotify no devuelve nada (SinDevolver: la casa, una tuya sustituida, el infinito, lo del telefono, una
            // retomada). Para no devolver dos veces, el final se toma aqui de una vez (finDecidido): si la fuente ya habia decidido el suyo (acabo
            // sola o fallo), manda el suyo y el telefono no devuelve; si no, queda cortada por la rocola como en Dispose, sin devolver nada por su lado.
            internal bool SaltoDevuelve()
            {
                if (SinDevolver) return false;
                RocolaOsSpotifyPeticion q = p;
                if (q == null) return !cerrada;   // (aun no se le pidio nada a Soloist: nada sono; Dispose la cierra sin pedir)
                if (q.DeLaCasa || Interlocked.CompareExchange(ref finDecidido, 1, 0) != 0) return false;
                double seg = Interlocked.Read(ref cuadrosSonido) / (double)hz;
                double enCancion = Math.Max(seg + desdeMs / 1000.0, Volatile.Read(ref q.PosicionMs) / 1000.0);
                int durRefMs = Volatile.Read(ref q.DuracionMs) > 0 ? Volatile.Read(ref q.DuracionMs) : duracionCatalogoMs;
                bool devuelve = (seg <= 0 && desdeMs <= 0) || (durRefMs > 0 && enCancion * 1000 < durRefMs * MitadDeLaCancion);
                // lo mismo que Dispose: la rocola la corto, sin devolver nada por el nucleo (el credito, si toca, lo devuelve el telefono)
                q.FinMotivo = RocolaOsSpotify.CerrandoLaRocola ? RocolaOsSpotifyPeticion.Cierre : RocolaOsSpotifyPeticion.Cortada;
                q.SegundosSonados = seg;
                q.Devolver = false;
                MideDiagnostico(q);
                Suelta();
                Volatile.Write(ref q.Fase, RocolaOsSpotifyPeticion.Acabada);
                return devuelve;
            }
        }
    }
}
