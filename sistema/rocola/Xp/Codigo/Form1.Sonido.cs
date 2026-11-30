// EL SONIDO: la cadena de audio, el nivelado, el EQ y el reconstructor de agudos
//
// Parte de Form1. La clase esta repartida en varios archivos por temas -son todos "partial class Form1"-
// para poder venir a tocar UNA cosa sin leerse el programa entero. Aqui no hay nada nuevo: es el mismo
// codigo que estaba en Form1.cs, movido tal cual.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;   // EN LINUX: sin GDI+: este archivo no dibuja; las portadas que pasan por aqui son SKBitmap de la cache de portadas (SkiaSharp.SKBitmap, escrito entero)
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Rocola
{
    public partial class Form1   // EN LINUX: (XP) «: Form». La rocola no hereda de nada: es la duena de su ventana, que le abre la pantalla nativa; lo que XP usaba de Form, con sus nombres, esta en Nativo/Form1.Ventana.cs
    {
        private float rmsLo, rmsMid, rmsHi;            // rms retrasado por banda (lo que se oye AHORA)
        private Dictionary<string, float> loudCache = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);   // ruta -> ESTIMACION de sonoridad (tramos u oida); la integrada BS.1770 va en integCache
        private Dictionary<string, float[]> eqCache = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);
        private float[] eqAvg = null;              // curva PROMEDIO de la biblioteca (el objetivo); null hasta tener 10 canciones medidas
        private int RetrasoAudible() { return RetardoVisualSalida() + AdelantoBomba(); }   // snapshot de la salida abierta + adelanto de la bomba
        private bool IaMejoradaPara(string path) { return false; }

        // ============================== MODO NOCHE (VUELVE: decision del dueno del 7-11-2026) ==============================
        // «El otro dia nos aventaron piedras por tener musica a las 12 A.M, asi que volveremos a poner el modo noche, con un slider desde
        // el 70 al 90% del audio, y con un boton para probar como se escucharia cuando se active.» (Se habia retirado el 24-10-2026.)
        //
        // De las 10 de la noche a las 7 de la manana (noche_desde=, noche_hasta=) la rocola suena al nochePct % (noche_pct=, de 50 a 90 desde el 20-11-2026, antes de 70 a 90;
        // 80 de fabrica; interruptor noche=, ENCENDIDO de fabrica), musica y videos.
        // 17-11-2026 (el dueno: «haz que el modo noche empiece desde las 10, pero que vaya bajando extremadamente lento el volumen hasta
        // llegar al objetivo, para que asi los clientes no lo noten, que se vaya bajando tan lento que tarde una hora en llegar al
        // objetivo»): empieza a las 22 h (de fabrica; las rocolas que guardaron 23 pasan a 22 una vez: marca noche_desde_22=), y la
        // BAJADA DE LA NOCHE tarda UNA HORA, repartida PAREJA EN dB (los mismos dB por minuto: el oido no nota la bajada) y SIN AVISO en
        // pantalla al empezar (los clientes no deben notarlo); el aviso de cuando acaba (a las 7) se queda.
        //
        // EL PORCENTAJE ES DE LO QUE SE OYE, NO DE LA SENAL. Lo que se aprendio la primera vez: multiplicar la senal por 0,8 son -1,9 dB, y
        // eso casi no se nota (el ajuste parecia roto). El oido percibe el doble de fuerte con +10 dB, asi que «al 70 %» es 10*log2(0,70) =
        // -5,1 dB; al 80 %, -3,2 dB; al 90 %, -1,5 dB; y al 50 %, lo mas bajo desde el 20-11-2026 («el slider desde 50 hasta 90%»), -10 dB.
        //
        // Y BAJA POCO A POCO. La noche (de dia a noche, con la rocola encendida) baja en 60 minutos exactos (NocheBajadaMs, el «avance»
        // va de 0 a 1 por reloj y el volumen es 10^(NocheDb * avance / 20)); la subida de la manana, el deslizador y el interruptor usan
        // la rampa de 20 s (de golpe, a media cancion, suena a averia: el dueno oye su ajuste al momento); «Probar» lo pone 15 s al
        // momento (rampa de 1,5 s, para oir la diferencia) y vuelve solo. Si la rocola se ENCIENDE ya de noche, arranca en el nivel de la
        // noche al momento.
        //
        // N1, DE NOCHE, MENOS GRAVE HACIA AFUERA (17-11-2026): ademas del porcentaje, el grave baja nocheGraves dB (noche_graves=, de 0 a 12
        // desde el 20-11-2026, 8 de fabrica; antes de 0 a 6 y 4; 0 = apagado) con el MISMO avance de la bajada: el estante de 120 Hz de
        // SalaLocal (el de «Graves del local») lo resta de su objetivo (SalaLocal.GravesNocheDb, continuo con decimales). De dia vale 0 y la
        // etapa sale bit a bit como antes.
        //
        // LO QUE SE HIZO PARA LOS VECINOS (20-11-2026, el dueno: «Del modo noche haz lo que me recomiendes»; las medidas y el porque en
        // AUDIO_NOCHE_VECINOS_MODEST_2026-11-20.md: lo que atraviesa el muro es el grave). Ninguna etapa nueva sube ni baja el volumen sola: son
        // filtros fijos que entran con la misma bajada lenta (nada que de brincos, como pidio el dueno el 18-11-2026).
        //  - NV1: «Graves de noche» de 0 a 12 dB, 8 de fabrica (un 4 guardado -el de fabrica de antes, que se escribia siempre- pasa a 8 UNA vez,
        //    con la marca noche_graves_8=1; cualquier otro valor guardado se respeta).
        //  - NV2: «Cortar el grave mas hondo» (noche_corte=, en Hz: 80 de fabrica, de 40 a 120; 0 lo apaga): de noche, lo de debajo de ese
        //    corte se quita con la curva del subgrave (Butterworth de cuarto orden en FASE LINEAL: no mueve los picos; GraveMono.cs, una etapa
        //    aparte detras del grave en mono: GraveMono.DeNoche), mezclada segun el avance de la noche. La mezcla va PAREJA EN dB donde el corte
        //    ya quita de verdad (a 0,7 veces el corte, 12,6 dB: MezclaDeCorte), asi que entra tan despacio como el volumen.
        //    NV1 y NV2 juntos (NV3), medido con canciones sinteticas en la cadena de verdad: afuera -3 dB los graves, -5,7 los dB(C) y -5,8
        //    los golpes mas que la noche de antes, por -1,4 dB de lo que se oye dentro.
        //  - NV4: «Mas bajo de madrugada» (noche_madrugada=1, encendido; noche_madrugada_desde=1, la 1 de la manana; noche_madrugada_pct=70,
        //    de 50 a 90): desde esa hora, OTRA bajada de una hora, pareja en dB, hasta ese porcentaje (nunca mas alto que el de la noche), con
        //    los graves de noche a 12 dB (o los del mando, si son mas) y el corte del grave (el del mando; si esta apagado, 80 Hz). A las 7 todo
        //    sube junto, en los 20 s de siempre. Medido al 70 %: afuera -6,5 dB los graves y -9,3 los dB(C), dentro -3,8 de lo que se oye.
        //  - NV5a: los videos bajan los MISMOS dB que la musica (FactorVideoNoche = FactorNoche), no el % del deslizador en la perilla (al
        //    50 % la musica bajaba 10 dB y el video 6).
        // «Probar» pone la noche entera (volumen, graves y corte) y «Probar la madrugada» la madrugada entera, hasta otro toque.
        private static bool nocheOn = true;                        // "noche=" en config (0 lo apaga del todo)
        private static int nocheDesde = 22;                        // "noche_desde=" (22 de fabrica desde el 17-11-2026; antes 23)
        private static int nocheHasta = BusinessDayStartHour;      // "noche_hasta=" (las 7: cuando empieza el dia del negocio)
        private static int nochePct = 80;                          // "noche_pct=": de 50 a 90 (lo que se oye; hasta el 20-11-2026, de 70 a 90)
        internal const int NochePctMin = 50, NochePctMax = 90;   // 50 desde el 20-11-2026 (antes 70; el dueno: «El modo noche ahora tendra el slider desde 50 hasta 90%»)
        private const int NocheRampaMs = 20000, NochePruebaRampaMs = 1500, NochePruebaMs = 30 * 60 * 1000;   // la prueba se queda hasta otro toque; si se olvida, 30 min
        internal const int NocheBajadaMs = 3600000;                // la bajada de la noche: una hora
        private static int nocheGraves = 8;                        // "noche_graves=": dB de grave que se quitan de noche (0 a 12, 8 de fabrica desde el 20-11-2026; antes 0 a 6 y 4; 0 = apagado)
        internal const int NocheGravesMax = 12;
        private static int nocheCorte = 80;                        // NV2 "noche_corte=": el corte del grave de noche, en Hz (40 a 120; 0 = apagado)
        internal const int NocheCorteMin = 40, NocheCorteMax = 120, NocheCorteMadrugada = 80;
        private static bool nocheMadrugada = true;                 // NV4 "noche_madrugada=": la segunda bajada (1 = encendida de fabrica)
        private static int nocheMadDesde = 1;                      // NV4 "noche_madrugada_desde=": desde que hora (la 1 de la manana)
        private static int nocheMadPct = 70;                       // NV4 "noche_madrugada_pct=": de 50 a 90 (lo que se oye; nunca mas que nochePct)
        internal const int NocheMadGraves = 12;                    // NV4: los graves de noche de madrugada (o los del mando, si son mas)
        private double madAvance;                                  // NV4: cuanto de la madrugada va (0 a 1), por reloj, como nocheAvance
        private float gravesAhora, corteAhora;                     // el grave de noche (dB) y el corte (0 a 1) que van AHORA (siguen a su meta con la rampa)
        private bool nochePruebaMad;                               // «Probar la madrugada» (y no solo la noche)
        private float nocheFactor = 1f;                            // donde esta la rampa AHORA (1 = de dia)
        private double nocheAvance;                                // cuanto de la noche va (0 = de dia, 1 = en el nivel de la noche), por reloj
        private int nocheUltMs;                                    // reloj de la ultima vuelta
        private bool nocheArrancada, nocheAvisada;
        private int nochePruebaHasta;                              // «Probar»: hasta cuando (TickCount; 0 = no)
        private bool nochePruebaRapida;                            // la rampa rapida de la prueba (al entrar y al salir)

        private static float NocheDb() { return (float)(10.0 * Math.Log(Math.Max(1, Math.Min(100, nochePct)) / 100.0, 2.0)); }
        private static int linDe = -1; private static float linVal = 1f;
        private static float NocheLin() { int p = nochePct; if (p != linDe) { linVal = (float)Math.Pow(10.0, NocheDb() / 20.0); linDe = p; } return linVal; }   // (una vez por porcentaje)
        // NV4: la madrugada, con la misma cuenta, y nunca mas alta que la noche.
        private static float MadDb() { float m = (float)(10.0 * Math.Log(Math.Max(1, Math.Min(100, nocheMadPct)) / 100.0, 2.0)), n = NocheDb(); return m < n ? m : n; }
        private static int madDeP = -1, madDeN = -1; private static float madVal = 1f;
        private static float MadLin() { int p = nocheMadPct, n = nochePct; if (p != madDeP || n != madDeN) { madVal = (float)Math.Pow(10.0, MadDb() / 20.0); madDeP = p; madDeN = n; } return madVal; }

        // El rango CRUZA LA MEDIANOCHE: «hora >= 23 && hora < 7» es siempre falso. Va un O, no un Y (con su prueba: pruebas/noche.cs).
        private static bool EsDeNoche(DateTime t) { return RocolaOsNocheEnRango(t, nocheDesde, nocheHasta) ?? EnRango(t.Hour, nocheDesde, nocheHasta); }   // ROCOLA OS g235: (XP) private static bool EsDeNoche(DateTime t) { return EnRango(t.Hour, nocheDesde, nocheHasta); } — con Rocola OS la noche empieza a los minutos de noche_desde_min= (30 de fabrica: 22:30, y con la bajada de una hora llega a su nivel a las 23:30; RocolaOs/RocolaOs.Noche2230.cs); sin Rocola OS, null: lo de XP
        private static bool EnRango(int h, int a, int b)
        {
            if (a == b) return false;              // rango vacio
            if (a < b) return h >= a && h < b;     // rango normal, dentro del mismo dia
            return h >= a || h < b;                // el que cruza la medianoche
        }
        // NV4: la madrugada, de noche_madrugada_desde= a noche_hasta= (la 1 a las 7) y siempre dentro de la noche.
        private static bool EsMadrugada(DateTime t) { return EsDeNoche(t) && EnRango(t.Hour, nocheMadDesde, nocheHasta); }
        private bool ProbandoNoche { get { return nochePruebaHasta != 0 && unchecked(Environment.TickCount - nochePruebaHasta) < 0; } }
        // A donde TIENE que llegar la rampa: 1 de dia; de noche (o probando), lo que diga el deslizador.
        // (la hora se mira una vez por segundo, no en cada vuelta del temporizador de animacion)
        private bool nocheAhora; private int nocheMirada;
        private bool EsDeNocheAhora()
        {
            int t = Environment.TickCount;
            if (nocheMirada == 0 || unchecked(t - nocheMirada) >= 1000) { DateTime ya = DateTime.Now; nocheAhora = EsDeNoche(ya); madAhora = EsMadrugada(ya); nocheMirada = t | 1; }
            return nocheAhora;
        }
        private bool madAhora;
        private bool EsMadrugadaAhora() { EsDeNocheAhora(); return madAhora; }   // (con la misma mirada de una vez por segundo)
        // El nivel de la noche entero (donde arranca una rocola prendida de noche): la noche, y de madrugada la madrugada.
        private float MetaNoche()
        {
            bool esNoche = nocheOn && EsDeNocheAhora(), prob = ProbandoNoche;
            if (!esNoche && !prob) return 1f;
            bool mad = (esNoche && nocheMadrugada && EsMadrugadaAhora()) || (prob && nochePruebaMad);
            return FactorDeAvances(1.0, mad ? 1.0 : 0.0);
        }
        // El volumen que toca con ese avance: PAREJO EN dB (avance 0 = 1, avance 1 = NocheLin).
        private static float FactorDeAvance(double avance) { if (avance <= 0.0) return 1f; if (avance >= 1.0) return NocheLin(); return (float)Math.Pow(10.0, NocheDb() * avance / 20.0); }
        // NV4: con la madrugada (b, 0 a 1) encima de la noche (a): de la noche a la madrugada, tambien pareja en dB. Sin madrugada, lo de antes.
        private static float FactorDeAvances(double a, double b)
        {
            if (b <= 0.0) return FactorDeAvance(a);
            if (a >= 1.0 && b >= 1.0) return MadLin();
            double db = NocheDb() * Math.Min(1.0, Math.Max(0.0, a)) + (MadDb() - NocheDb()) * Math.Min(1.0, b);
            return (float)Math.Pow(10.0, db / 20.0);
        }
        internal static float GravesNocheDe(float avance) { return nocheGraves <= 0 ? 0f : nocheGraves * avance; }
        // Los graves de noche con los dos avances: de madrugada, NocheMadGraves (o los del mando, si son mas).
        internal static float GravesDeAvances(double a, double b)
        {
            float g = GravesNocheDe((float)Math.Min(1.0, Math.Max(0.0, a)));
            if (b <= 0.0) return g;
            return g + (Math.Max(nocheGraves, NocheMadGraves) - (nocheGraves <= 0 ? 0 : nocheGraves)) * (float)Math.Min(1.0, b);
        }
        // NV2: cuanto del corte del grave (0 a 1): de noche con el mando; de madrugada siempre (con el mando apagado, a 80 Hz).
        internal static float CorteDeAvances(double a, double b)
        {
            double c = nocheCorte > 0 ? Math.Min(1.0, Math.Max(0.0, a)) : 0.0;
            if (b > c) c = Math.Min(1.0, b);
            return (float)c;
        }
        // El corte con el que se arma cada cancion (GraveMono.DeNoche): el del mando o, con el mando apagado y la madrugada puesta, 80 Hz.
        // 0 = sin la etapa (con todo apagado, la cadena de siempre).
        internal static float NocheCorteHz() { return nocheCorte > 0 ? nocheCorte : (nocheMadrugada ? NocheCorteMadrugada : 0); }
        // La mezcla del corte (lo filtrado frente a lo que entra) para que la bajada sea PAREJA EN dB a 0,7 veces el corte, donde la curva ya
        // quita 12,6 dB (g = 0,2335): (1 - g^c) / (1 - g). Asi a la mitad del avance alli se quita la mitad de los dB; 0 y 1, exactos.
        internal static readonly double CorteG = Math.Pow(1.0 + Math.Pow(1.0 / 0.7, 8.0), -0.5);
        internal static float MezclaDeCorte(float c)
        {
            if (c <= 0f) return 0f; if (c >= 1f) return 1f;
            return (float)((1.0 - Math.Pow(CorteG, c)) / (1.0 - CorteG));
        }
        // El corte que da la misma bajada en un filtro de cuarto orden de verdad (para los videos de Rocola OS, que no pasan por la cadena):
        // la frecuencia a la que un Butterworth de cuarto orden quita a 0,7 veces el corte los mismos dB que la mezcla. 0 = sin corte.
        internal static float CorteEquivalenteHz(float hz, float c)
        {
            if (hz <= 0f || c <= 0f) return 0f; if (c >= 1f) return hz;
            double q = Math.Pow(CorteG, -2.0 * c) - 1.0;
            return q <= 0.0 ? 0f : (float)(0.7 * hz * Math.Pow(q, 1.0 / 8.0));
        }
        // Cuanto hay que bajar AHORA (el valor de la rampa). Antes de la primera vuelta del reloj, el destino (un video que empezara en ese
        // hueco saldria mudo con el campo aun en cero).
        private float FactorNoche() { return nocheArrancada ? nocheFactor : MetaNoche(); }
        // «Probar» (Ctrl+F3 -> Sonido): el nivel de la noche (y su grave) al momento, HASTA OTRO TOQUE (decision del dueno del 17-11-2026:
        // «Que se quede hasta que lo vuelva a pulsar»; antes, 15 s). Sigue aunque se cierre la ventana, para oirlo por el local; si se
        // olvida, se quita solo a los 30 min, y no sobrevive a un reinicio. Al quitarla vuelve rapido (de dia) o se queda (si ya es de noche).
        internal void PruebaNoche() { PruebaNocheDe(false); }
        // NV4 (20-11-2026): «Probar la madrugada», lo mismo con la madrugada entera. Tocar el otro boton cambia de prueba sin quitarla.
        internal void PruebaMadrugada() { PruebaNocheDe(true); }
        private void PruebaNocheDe(bool mad)
        {
            if (ProbandoNoche && nochePruebaMad == mad) nochePruebaHasta = (Environment.TickCount - 1) | 1;   // ya estaba: se quita (AvanzaModoNoche la da por acabada y vuelve rapido)
            else nochePruebaHasta = (Environment.TickCount + NochePruebaMs) | 1;
            nochePruebaMad = mad;
            nochePruebaRapida = true;
        }
        internal int SegundosPruebaNoche { get { return ProbandoNoche ? Math.Max(1, unchecked(nochePruebaHasta - Environment.TickCount) / 1000 + 1) : 0; } }
        internal bool ProbandoMadrugada { get { return ProbandoNoche && nochePruebaMad; } }

        // Un paso de la rampa, por MILISEGUNDOS DE RELOJ (no por vueltas: el medidor de Ctrl+F3 llama al tick a mano).
        private static float AvanzaRampa(float actual, float meta, int msPasados, int rampaMs)
        {
            if (actual == meta) return meta;
            if (msPasados <= 0) return actual;
            float paso = Math.Max(1f - 0.5f, 1f - Math.Min(nocheMadrugada ? MadLin() : NocheLin(), Math.Min(actual, meta))) * msPasados / rampaMs;   // recorre medio volumen en rampaMs (la noche de 66 a 90 %, en menos que eso: igual que antes) o, si baja mas que eso (de 50 a 65 %, desde el 20-11-2026), de 1 a lo mas bajo de la noche (o de la madrugada si esta encendida, NV4: MadLin nunca es mas alta que NocheLin; apagada no cuenta, y si la rampa va o viene de ella ya lo cubre min(actual, meta)), de donde esta o de a donde va: la noche entera, o el deslizador de 50 a 90 % y de vuelta, en rampaMs o menos (la subida de las 7 y el interruptor no esperan a la rampa: van por la curva del avance, AvanzaModoNoche)
            if (actual < meta) { actual += paso; if (actual > meta) actual = meta; }
            else { actual -= paso; if (actual < meta) actual = meta; }
            return actual;
        }

        // El avance de la noche (0 a 1), por MILISEGUNDOS DE RELOJ: hacia la noche tarda NocheBajadaMs (una hora); hacia el dia, la rampa de 20 s.
        internal static double AvanzaAvance(double avance, bool haciaNoche, int msPasados)
        {
            if (msPasados <= 0) return avance;
            if (haciaNoche) { avance += (double)msPasados / NocheBajadaMs; if (avance > 1.0) avance = 1.0; }
            else { avance -= (double)msPasados / NocheRampaMs; if (avance < 0.0) avance = 0.0; }
            if (avance < 1e-9) avance = 0.0; else if (avance > 1.0 - 1e-9) avance = 1.0;   // (20-11-2026) los restos de redondeo: en los extremos, 0 y 1 exactos (de dia, el grave y el corte en 0 de verdad)
            return avance;
        }

        // La lleva el temporizador de animacion, al lado de CheckBusinessDayReset.
        private void AvanzaModoNoche()
        {
            bool esNoche = nocheOn && EsDeNocheAhora();
            bool esMad = esNoche && nocheMadrugada && EsMadrugadaAhora();   // NV4: la madrugada, solo dentro de la noche
            int ahora = Environment.TickCount;
            // Al encender NO se hace la rampa: se arranca ya en el nivel que toca (volumen, graves y corte).
            if (!nocheArrancada)
            {
                nocheArrancada = true; nocheUltMs = ahora; nocheAvance = esNoche ? 1.0 : 0.0; madAvance = esMad ? 1.0 : 0.0; nocheAvisada = esNoche;
                double a0 = nocheAvance, b0 = madAvance;
                if (ProbandoNoche) { a0 = 1.0; if (nochePruebaMad) b0 = 1.0; }
                nocheFactor = FactorDeAvances(a0, b0); gravesAhora = GravesDeAvances(a0, b0); corteAhora = CorteDeAvances(a0, b0);
                PublicaNoche(); return;
            }
            int dt = unchecked(ahora - nocheUltMs); nocheUltMs = ahora;
            if (dt < 0 || dt > 5000) dt = 0;   // el reloj dio la vuelta, o el equipo estuvo dormido: no dar un salto
            if (nochePruebaHasta != 0 && !ProbandoNoche) { nochePruebaHasta = 0; nochePruebaRapida = true; }   // se acabo la prueba: vuelve rapido
            if (esNoche != nocheAvisada)
            {
                nocheAvisada = esNoche;
                // Al EMPEZAR la noche no hay aviso: baja una hora, tan despacio que los clientes no lo noten. El de cuando acaba se queda.
                if (!esNoche) ShowToast("Se acabo el modo noche: vuelve el volumen de siempre", Color.FromArgb(38, 78, 132));
            }
            // Lo que toca ahora: la noche baja por su avance (una hora, pareja en dB), y de madrugada la madrugada por el suyo (otra hora); «Probar»
            // va directo al nivel entero (de la noche o de la madrugada) con su rampa rapida.
            // (20-11-2026) lo que ya va por la curva de los avances (acotada: baja en una hora, sube en 20 s) la sigue sin rampa: al 50 % la rampa se quedaba
            // atras y la subida de las 7 tardaba 23 s. Cada uno por su lado (el volumen, el grave y el corte): lo que se movio con un mando, «Probar» o un
            // ajuste nuevo no esta en la curva y va por su rampa.
            bool libre = !ProbandoNoche && !nochePruebaRapida;
            bool enCurva = libre && nocheFactor == FactorDeAvances(nocheAvance, madAvance), gCurva = libre && gravesAhora == GravesDeAvances(nocheAvance, madAvance), cCurva = libre && corteAhora == CorteDeAvances(nocheAvance, madAvance);
            nocheAvance = AvanzaAvance(nocheAvance, esNoche, dt);
            madAvance = AvanzaAvance(madAvance, esMad, dt);   // (a las 7, o al apagar algo, vuelve en los 20 s de siempre)
            double a = nocheAvance, b = madAvance;
            if (ProbandoNoche) { a = 1.0; if (nochePruebaMad) b = 1.0; }
            float meta = FactorDeAvances(a, b);
            int rampa = nochePruebaRapida ? NochePruebaRampaMs : NocheRampaMs;
            nocheFactor = enCurva ? meta : AvanzaRampa(nocheFactor, meta, dt, rampa);
            // N1/NV1 y NV2: el grave de noche y el corte siguen a su meta (los dos avances) con la misma rampa: en la bajada de una hora van
            // pegados a ella; con el mando, «Probar» o la manana, enteros en rampaMs (12 dB o el corte entero), nunca de golpe.
            float gMeta = GravesDeAvances(a, b), cMeta = CorteDeAvances(a, b);
            gravesAhora = gCurva ? gMeta : SigueMeta(gravesAhora, gMeta, NocheGravesMax * (float)dt / rampa);
            corteAhora = cCurva ? cMeta : SigueMeta(corteAhora, cMeta, (float)dt / rampa);
            if (nocheFactor == meta && gravesAhora == gMeta && corteAhora == cMeta) nochePruebaRapida = false;
            PublicaNoche();   // de dia, 0 y 0: las etapas salen bit a bit como antes
        }

        // Lo que van AHORA el grave de noche y el corte, a las cadenas (las que suenan y las que se arman).
        private void PublicaNoche() { SalaLocal.GravesNocheDb = gravesAhora; GraveMono.NocheMezcla = MezclaDeCorte(corteAhora); RocolaOsPublicaNoche(nocheFactor); }   // ROCOLA OS g466: (XP) private void PublicaNoche() { SalaLocal.GravesNocheDb = gravesAhora; GraveMono.NocheMezcla = MezclaDeCorte(corteAhora); } — el reloj de la pantalla publica tambien el volumen de la noche para la cadena de sonido nueva, que lo lee en el hilo del sonido sin llamar a FactorNoche (RocolaOs/RocolaOs.CadenaNueva.cs); sin ella nadie lo lee
        private static float SigueMeta(float actual, float meta, float paso)
        {
            if (actual == meta) return meta;
            if (!(paso > 0f)) return actual;
            if (actual < meta) { actual += paso; if (actual > meta) actual = meta; }
            else { actual -= paso; if (actual < meta) actual = meta; }
            return actual;
        }
        // Para los videos de Rocola OS (el filtro de mpv): los graves de noche (dB) y el corte (Hz equivalente) de este momento.
        internal float GravesNocheAhora { get { return gravesAhora; } }
        internal float CorteNocheAhoraHz { get { return CorteEquivalenteHz(NocheCorteHz(), corteAhora); } }

        // El de los videos: NV5a (20-11-2026), los MISMOS dB que la musica, con la misma rampa. La perilla del reproductor se toma por lineal en
        // amplitud (lo que supone la cuenta de VideoVolumeFor, y lo que rocola-xp le pone a mpv); antes se le aplicaba el % del deslizador tal
        // cual (al 80 % la perilla al 80 %: -1,9 dB frente a los -3,2 de la musica; al 50 %, -6 frente a -10).
        private float FactorVideoNoche() { return FactorNoche(); }

        private float crossfadeSec = 0.5f;   // FUNDIDO de salida entre canciones: segundos de rampa al terminar ("fundido=" en config; 0 = corte seco)
        private bool sbrAllowed = false;     // la maquina cumple los requisitos (se mide al arrancar)
        private bool sbrForce = false;       // dsee_forzar=1 en config: salta la puerta (para pruebas)
        private string sbrReason = "";       // por que NO esta disponible (se muestra en Ctrl+F3)

        private string LoudFile() { return RutaDatos("rocola_volumen.txt"); }
        private string EqFile() { return RutaDatos("rocola_eq.txt"); }

        private int eqAvgSanas;                  // cuantas entraron en el promedio (se muestra en Ctrl+F3)
        private int eqCacheVer;                  // sube cada vez que cambia una huella: lo usan los recuentos cacheados
        private bool eqAvgSoloSanas;
        private Dictionary<string, float[]> eqAverageSource;
        private int eqAverageVersion, eqAverageCount;
        private bool eqAverageReady;


        // Preparar por registros sin conservar todas las lineas. Un fallo de lectura
        // antes de EOF descarta pending: ninguna tabla de destino recibe una carga parcial.
        private static void ReadLoudCacheRecords(TextReader reader, Dictionary<string, float> loudCache, Dictionary<string, float> durCache)
        {
            Dictionary<string, float> pending = new Dictionary<string, float>(loudCache.Comparer);
            Dictionary<string, float> durations = new Dictionary<string, float>(durCache.Comparer);
            FillLoudCacheRecords(reader, pending, durations);
            foreach (KeyValuePair<string, float> item in pending) loudCache[item.Key] = item.Value;
            foreach (KeyValuePair<string, float> item in durations) durCache[item.Key] = item.Value;
        }

        private static void FillLoudCacheRecords(TextReader reader, Dictionary<string, float> pending, Dictionary<string, float> durations)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int bar = line.IndexOf('|');
                if (bar <= 0 || bar >= line.Length - 1) continue;
                float rms;
                if (!float.TryParse(line.Substring(0, bar), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out rms)
                    || !(rms > 0f) || !Finito(rms)) continue;   // el silencio apuntado (LoudMudo) TIENE que sobrevivir al reinicio; NaN o infinito, no
                // Formato NUEVO "rms|duracion|ruta" y el VIEJO "rms|ruta" (una ruta de Windows no puede llevar
                // '|', asi que distinguirlos es seguro): lo viejo se sigue leyendo tal cual, sin duracion.
                string rest = line.Substring(bar + 1);
                int bar2 = rest.IndexOf('|');
                float dur = 0f;
                if (bar2 > 0 && bar2 < rest.Length - 1
                    && float.TryParse(rest.Substring(0, bar2), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dur))
                    rest = rest.Substring(bar2 + 1);
                else dur = 0f;
                rest = Pool(rest);
                pending[rest] = rms;
                if (dur > 0.01f && Finito(dur)) durations[rest] = dur;
            }
        }





        // ABRIR UN MP3 SIN DEJAR NADA COLGANDO.
        //
        // NAudio arma el descompresor de MP3 -que por dentro es un "stream" de ACM, del sistema- y JUSTO
        // DESPUES reserva su buffer y termina de prepararse. Si algo falla en ese hueco -una cabecera rota, un
        // tamano absurdo, y de esos hay unos cuantos en cualquier biblioteca grande- suelta el error y cierra
        // el archivo, pero NO cierra el descompresor: se queda tirado. Un rato despues el recolector de basura
        // lo cierra por su cuenta, Windows contesta que ese descompresor ya no vale, y NAudio lanza la queja
        // desde el hilo del recolector, donde NADIE la puede recoger: la rocola se cierra entera, a media
        // cancion. Eso es lo que quedaba apuntado en el archivo de errores como "InvalidParameter calling
        // acmStreamClose", y por eso salia dos veces en diez dias y siempre de madrugada: es cuando el repaso
        // de la biblioteca abre miles de archivos, alguno de ellos roto.
        //
        // NAudio deja un gancho para armar el descompresor uno mismo. Se usa para apuntar CUAL creo: si la
        // apertura falla, lo cerramos NOSOTROS ahi mismo y no queda nada pendiente para el recolector.
        private static Mp3FileReader AbreMp3(string ruta)
        {
            NAudio.Wave.IMp3FrameDecompressor hecho = null;
            Func<NAudio.Wave.WaveFormat, NAudio.Wave.IMp3FrameDecompressor> otroAcm = delegate(NAudio.Wave.WaveFormat f)
            { return DescompresorMp3.Crea(f); };   // EN LINUX: (Mp3FileReader.CreateAcmFrameDecompressor, el ACM de Windows) el descompresor nativo (Nativo/DescompresorMp3.cs: libmpg123)
            Mp3FileReader.FrameDecompressorBuilder armador = delegate(NAudio.Wave.WaveFormat wf)
            {
                hecho = DescompresorMp3.Crea(wf);   // EN LINUX: (Mp3FileReader.CreateAcmFrameDecompressor, el ACM de Windows) el descompresor nativo (Nativo/DescompresorMp3.cs: libmpg123)
                hecho = RocolaOsRellenoHuecos(DecodificacionFlotante.Envuelve(wf, hecho, ruta, otroAcm), ruta);   // ROCOLA OS g260: (XP) hecho = DecodificacionFlotante.Envuelve(wf, hecho, ruta, otroAcm);   // coma flotante con NLayer si la cancion llega al maximo (FlotanteNLayer.cs) — con relleno_huecos y una cancion medida con huecos, el descompresor de la que va a sonar va envuelto: se le suma el relleno de los huecos del MP3 (R1; RocolaOs/RocolaOs.Huecos.cs); si no, el mismo
                return hecho;
            };
            try { return new Mp3FileReader(ruta, armador); }
            catch { if (hecho != null) { try { hecho.Dispose(); } catch { } } throw; }
        }

        // Y LO MISMO PARA UN MP3 QUE YA ESTA EN MEMORIA, que es por donde se colo.
        //
        // Cuando NAudio rechaza un MP3 -tipico: uno que cambia de frecuencia a mitad- la rocola lo
        // reconstruye en memoria y lo vuelve a intentar (ver OpenAudio y TolerantMp3Source). Ese segundo
        // intento abria el lector A PELO, sin este camino, y ahi seguia la misma fuga que arriba.
        //
        // Y es JUSTO el peor sitio donde dejarla: por aqui pasan SOLO los archivos que ya hicieron fallar a
        // NAudio una vez, o sea que la fuga vivia exactamente donde se concentran los fallos. Se cerro la
        // rocola entera dos veces por esto, y la segunda con el arreglo de la otra puerta ya puesto.
        private static Mp3FileReader AbreMp3(Stream flujo)
        {
            NAudio.Wave.IMp3FrameDecompressor hecho = null;
            Mp3FileReader.FrameDecompressorBuilder armador = delegate(NAudio.Wave.WaveFormat wf)
            { hecho = DescompresorMp3.Crea(wf); return hecho; };   // EN LINUX: (Mp3FileReader.CreateAcmFrameDecompressor, el ACM de Windows) el descompresor nativo (Nativo/DescompresorMp3.cs: libmpg123)
            try { return new Mp3FileReader(flujo, armador); }
            catch { if (hecho != null) { try { hecho.Dispose(); } catch { } } throw; }
        }

        // Lector para MEDIR una cancion (no para que suene). Los MP3 conservan el descompresor de arriba, que no deja
        // recursos tirados; solo se oculta un ID3 inicial validado que el medidor no usa. El resto, por donde siempre.
        // Es EL MISMO montaje que usa NAudio
        // por dentro (el lector mas un canal de muestras), asi que lo medido no cambia ni en un bit.
        private sealed class LectorMedida : IDisposable
        {
            private readonly WaveFormat formato;
            private readonly Mp3FileReader mp3;
            private readonly WaveStream wav;
            private readonly SampleChannel canal;
            private readonly Pcm16Directo directo;   // los 16 bits enteros (MP3 del sistema, WAV de 16 bits) sin el SampleChannel (Pcm16Directo.cs)
            private readonly LectorAudio otro;   // EN LINUX: (el AudioFileReader de NAudio 1.9, que en Windows usa el ACM y Media Foundation) el de Nativo/LectorAudio.cs
            private readonly Stream flujoMp3;   // Mp3FileReader(Stream, ...) NO cierra el stream que recibe

            // NAudio 1.9 copia DOS VECES el ID3 completo al abrir un MP3. Una caratula incrustada grande deja
            // dos reservas grandes por cada pasada de medida, aunque aqui nunca se leen las etiquetas.
            // No se cambia NAudio ni la reproduccion: esta vista conserva todos los bytes de audio y el ID3v1
            // final, con posiciones/longitud relativas al MISMO inicio que antes usaba su tabla de cuadros.
            private sealed class VistaMp3 : Stream
            {
                private Stream origen;
                private readonly long inicio, largo;
                internal VistaMp3(Stream archivo, long desde)
                {
                    if (archivo == null) throw new ArgumentNullException("archivo");
                    if (!archivo.CanRead || !archivo.CanSeek) throw new ArgumentException("El MP3 debe poder leerse y buscarse.", "archivo");
                    if (desde < 0 || desde > archivo.Length) throw new ArgumentOutOfRangeException("desde");
                    inicio = desde; largo = archivo.Length - desde;
                    archivo.Position = desde;
                    origen = archivo;
                }
                private Stream Abierto
                { get { if (origen == null) throw new ObjectDisposedException("VistaMp3"); return origen; } }
                public override bool CanRead { get { return origen != null && origen.CanRead; } }
                public override bool CanSeek { get { return origen != null && origen.CanSeek; } }
                public override bool CanWrite { get { return false; } }
                public override long Length { get { Stream s = Abierto; return largo; } }
                public override long Position
                {
                    get { return Abierto.Position - inicio; }
                    set { Seek(value, SeekOrigin.Begin); }
                }
                public override int Read(byte[] buffer, int offset, int count)
                {
                    Stream s = Abierto;
                    if (buffer == null) throw new ArgumentNullException("buffer");
                    if (offset < 0 || count < 0 || offset > buffer.Length - count) throw new ArgumentOutOfRangeException();
                    long quedan = largo - (s.Position - inicio);
                    if (quedan <= 0 || count == 0) return 0;
                    return s.Read(buffer, offset, (int)Math.Min((long)count, quedan));
                }
                public override int ReadByte()
                { Stream s = Abierto; return s.Position - inicio >= largo ? -1 : s.ReadByte(); }
                public override long Seek(long offset, SeekOrigin origin)
                {
                    Stream s = Abierto;
                    long basePos;
                    switch (origin)
                    {
                        case SeekOrigin.Begin: basePos = 0; break;
                        case SeekOrigin.Current: basePos = s.Position - inicio; break;
                        case SeekOrigin.End: basePos = largo; break;
                        default: throw new ArgumentException("Origen de busqueda no valido.", "origin");
                    }
                    long pos, fisica;
                    try { pos = checked(basePos + offset); fisica = checked(inicio + pos); }
                    catch (OverflowException) { throw new IOException("Posicion fuera del archivo MP3."); }
                    if (pos < 0) throw new IOException("No se puede buscar antes del audio MP3.");
                    s.Position = fisica;   // como FileStream, admite una posicion posterior al final; Read devuelve 0
                    return pos;
                }
                public override void Flush() { Stream s = Abierto; }
                public override void SetLength(long value) { throw new NotSupportedException(); }
                public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
                protected override void Dispose(bool disposing)
                {
                    Stream s = origen; origen = null;
                    try { if (disposing && s != null) s.Dispose(); }
                    finally { base.Dispose(disposing); }
                }
            }

            private static bool LeeDiez(Stream s, byte[] cabecera)
            {
                int n = 0, r;
                while (n < 10 && (r = s.Read(cabecera, n, 10 - n)) > 0) n += r;
                return n == 10;
            }
            // Solo los casos en que el desplazamiento es inequívoco y coincide con NAudio 1.9.
            // Un ID3 roto, truncado o con cabecera extendida/compresion vuelve a la apertura historica.
            // En particular, NAudio trata 0x40 avanzando otros cuatro bytes: NO se corrige eso aqui.
            private static long InicioAudioMp3(Stream s)
            {
                if (!s.CanRead || !s.CanSeek) return 0;
                long posicion = s.Position;
                try
                {
                    if (s.Length < 10) return 0;
                    s.Position = 0;
                    byte[] h = new byte[10];
                    if (!LeeDiez(s, h) || h[0] != 'I' || h[1] != 'D' || h[2] != '3') return 0;
                    int version = h[3], flags = h[5];
                    if (version < 2 || version > 4 || h[4] == 255 || (flags & 0x40) != 0) return 0;
                    int permitidos = version == 2 ? 0x80 : (version == 3 ? 0xA0 : 0xB0);
                    if ((flags & ~permitidos) != 0) return 0;
                    for (int i = 6; i < 10; i++) if ((h[i] & 0x80) != 0) return 0;
                    long tamano = ((long)h[6] << 21) | ((long)h[7] << 14) | ((long)h[8] << 7) | h[9];
                    bool pie = version == 4 && (flags & 0x10) != 0;
                    long fin = 10 + tamano + (pie ? 10 : 0);
                    // Conservar tambien el comportamiento de la busqueda de ID3v1 al final en MP3 muy cortos.
                    if (fin > s.Length - 128) return 0;
                    if (pie)
                    {
                        s.Position = 10 + tamano;
                        byte[] f = new byte[10];
                        if (!LeeDiez(s, f) || f[0] != '3' || f[1] != 'D' || f[2] != 'I') return 0;
                        for (int i = 3; i < 10; i++) if (f[i] != h[i]) return 0;
                    }
                    return fin;
                }
                finally { s.Position = posicion; }
            }
            private static Mp3FileReader AbreMp3Medida(string ruta, out Stream propio)
            {
                propio = null;
                FileStream archivo = null;
                Stream vista = null;
                NAudio.Wave.IMp3FrameDecompressor hecho = null;
                try
                {
                    archivo = File.OpenRead(ruta);   // misma apertura/comparticion de la ruta historica
                    long inicio;
                    try { inicio = InicioAudioMp3(archivo); }
                    catch (IOException) { inicio = 0; }
                    // Sin ID3 que saltar, el archivo tal cual: es lo que abria AbreMp3(ruta) (File.OpenRead), ahora con el lector
                    // ligero (Mp3Ligero.cs). Con ID3, la vista.
                    if (inicio == 0) { vista = archivo; archivo = null; }
                    else { vista = new VistaMp3(archivo, inicio); archivo = null; }   // la vista pasa a ser duena del archivo
                    Func<WaveFormat, NAudio.Wave.IMp3FrameDecompressor> otroAcm = delegate(WaveFormat f)
                    { return DescompresorMp3.Crea(f); };   // EN LINUX: (Mp3FileReader.CreateAcmFrameDecompressor, el ACM de Windows) el descompresor nativo (Nativo/DescompresorMp3.cs: libmpg123)
                    Mp3FileReader.FrameDecompressorBuilder armador = delegate(WaveFormat wf)
                    {
                        hecho = DescompresorMp3.Crea(wf);   // EN LINUX: (Mp3FileReader.CreateAcmFrameDecompressor, el ACM de Windows) el descompresor nativo (Nativo/DescompresorMp3.cs: libmpg123)
                        hecho = DecodificacionFlotante.Envuelve(wf, hecho, ruta, otroAcm);
                        return hecho;
                    };
                    // El repaso lee cada cuadro sin dejar basura (Mp3Ligero.cs): el mismo lector de NAudio, la misma salida.
                    Mp3FileReader lector = LectorMp3Ligero.Posible ? LectorMp3Ligero.Abre(vista, armador) : new Mp3FileReader(vista, armador);
                    propio = vista; vista = null;
                    return lector;
                }
                catch { if (hecho != null) { try { hecho.Dispose(); } catch { } } throw; }
                finally
                {
                    if (vista != null) { try { vista.Dispose(); } catch { } }
                    if (archivo != null) { try { archivo.Dispose(); } catch { } }
                }
            }
            public LectorMedida(string ruta)
            {
                ruta = RocolaOsConvertidaMide(ruta); NoEsMp3.Rechaza(ruta);   // ROCOLA OS g111: (XP) NoEsMp3.Rechaza(ruta); — un «MP3» que es otro formato y ya esta convertido a WAV (funcion «convierte») se mide del WAV, bajo la ruta del original (RocolaOs/RocolaOs.Convierte.cs; sin ella, la misma ruta). un M4A/OGG/FLAC/WMA/WAV con nombre .mp3 no se mide (seria medir basura); ver NoEsMp3.cs
                try
                {
                    if (ruta != null && ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                    {
                        Stream flujo = null;
                        Mp3FileReader r = AbreMp3Medida(ruta, out flujo);
                        try
                        {
                            if (Pcm16Directo.Vale(r.WaveFormat)) directo = new Pcm16Directo(r); else canal = new SampleChannel(r, false);
                            mp3 = r; flujoMp3 = flujo; r = null; flujo = null;
                        }
                        finally
                        {
                            if (r != null) { try { r.Dispose(); } catch { } }
                            if (flujo != null) { try { flujo.Dispose(); } catch { } }
                        }
                    }
                    else
                    {
                        WaveStream f = WavDirecto.Abre(ruta);
                        if (f != null)
                        {
                            try
                            {
                                if (Pcm16Directo.Vale(f.WaveFormat)) directo = new Pcm16Directo(f); else canal = new SampleChannel(f, false);
                                wav = f; f = null;
                            }
                            finally { if (f != null) { try { f.Dispose(); } catch { } } }
                        }
                        else otro = new LectorAudio(ruta);   // EN LINUX: (new AudioFileReader(ruta)) Nativo/LectorAudio.cs
                    }
                    formato = FormatoAudio.DeArchivo((otro != null) ? otro.WaveFormat : (directo != null ? directo.WaveFormat : canal.WaveFormat), ruta);
                }
                catch { Dispose(); throw; }
            }
            private WaveStream Lector { get { return (mp3 != null) ? (WaveStream)mp3 : wav; } }
            public NAudio.Wave.WaveFormat WaveFormat { get { return formato; } }
            public TimeSpan TotalTime { get { return (otro == null) ? Lector.TotalTime : otro.TotalTime; } }
            public TimeSpan CurrentTime { set { if (otro == null) Lector.CurrentTime = value; else otro.CurrentTime = value; } }
            public float Volume { set { if (otro != null) otro.Volume = value; else if (directo != null) directo.Volumen = value; else canal.Volume = value; } }
            // UNA MUESTRA QUE NO ES UN NUMERO (NaN o infinito: un WAV en coma flotante estropeado, por ejemplo) cuenta como
            // silencio, que es lo que llega a oirse. Antes la medida entera salia NaN y se daba por buena: la huella del EQ
            // se guardaba con NaN y, con ella, la media de toda la biblioteca (ComputeEqAverage) y el EQ automatico de
            // todas las canciones. (v - v no es 0 solo si v es NaN o infinito.)
            public int Read(float[] b, int o, int c)
            {
                if (directo != null)
                {
                    int n16 = directo.Read(b, o, c);
                    // Un entero de 16 bits entre 32768 no puede ser NaN ni pasar de 1: con el volumen en 1 no hay nada que limpiar.
                    if (directo.Volumen != 1f) LimpiaMuestras(b, o, n16);
                    return n16;
                }
                int n = (otro == null) ? canal.Read(b, o, c) : otro.Read(b, o, c);
                LimpiaMuestras(b, o, n);
                return n;
            }
            public void Dispose()
            {
                if (mp3 != null) { try { mp3.Dispose(); } catch { } }
                if (flujoMp3 != null) { try { flujoMp3.Dispose(); } catch { } }
                if (wav != null) { try { wav.Dispose(); } catch { } }
                if (otro != null) { try { otro.Dispose(); } catch { } }
            }
        }


#if ROCOLA_GPU
        // Los tres cubos de los que puede salir (o a los que puede llegar) el viaje de la portada. Cada uno
        // devuelve EXACTAMENTE la misma celda y el mismo giro con que el render dibuja ese cubo: por eso la
        // portada arranca y aterriza calcada, sin dar el salto que delataria el truco.

        // Cubo GRANDE del buscador (la vista previa del resultado elegido).
        private RectangleF SearchCubeRect(out double ang)
        {
            ang = 0;
            if (searchOverlay == null || !searchOpen) return RectangleF.Empty;   // en GPU el overlay no se pinta: mirar el estado, no Visible
            if (searchOverlay.Nuevo) return PortadaElegidaBuscador();   // el buscador con portadas: sale de la portada de su tarjeta
            Rectangle r; SkiaSharp.SKBitmap ca, cb; float f;   // EN LINUX: Image: las portadas del cubo del buscador (Form1.Buscador.cs), SKBitmap de la cache: aqui solo se miran sus medidas
            if (!searchOverlay.GetPreviewCube(out r, out ca, out cb, out f)) return RectangleF.Empty;
            if (r.Width < 8 || r.Height < 8) return RectangleF.Empty;
            ang = searchOverlay.PreviewAngle;
            return new RectangleF(searchOverlay.Left + r.X, searchOverlay.Top + r.Y, r.Width, r.Height);
        }

        // Cubo del disco SELECCIONADO en la rejilla.
        private RectangleF SelectedDiscRect(out double ang)
        {
            ang = 0;
            if (albumView == null || !albumView.Visible) return RectangleF.Empty;
            GpuCubeState st = albumView.BuildCubeState();
            if (!st.Sel.Has || st.Sel.W < 8f || st.Sel.H < 8f) return RectangleF.Empty;
            ang = st.Sel.Angle;
            RectangleF r = new RectangleF(albumView.Left + st.Sel.X, albumView.Top + st.Sel.Y, st.Sel.W, st.Sel.H);
            // Con la portada enfocada, desde donde se VE (ya crecida): si no, el viaje saldria con un saltito.
            return (gpuPanel != null) ? gpuPanel.Enfocado(r) : r;
        }

        // Cubo GRANDE del interior de un disco.
        private RectangleF DiscCubeRect(out double ang)
        {
            ang = 0;
            if (panelSongs == null || cubeBox == null) return RectangleF.Empty;
            GpuCubeInfo ci = new GpuCubeInfo();
            FillCubeBoxGeom(ref ci, cubeBox, panelSongs.Left + cubeBox.Left, panelSongs.Top + cubeBox.Top);
            if (ci.W < 8f || ci.H < 8f) return RectangleF.Empty;
            ang = ci.Angle;
            return new RectangleF(ci.X, ci.Y, ci.W, ci.H);
        }

        // Estado del VIAJE de la portada para el panel GPU. El recorrido va con suavizado quintico (arranca y
        // frena mas suave que el clasico, se nota "caro"); el giro es el camino corto hasta el cubo de destino
        // mas media vuelta; el bamboleo sube y baja (la portada se ladea al volar y llega derecha); el destello
        // acompana al vuelo; y el fundido entra al final, ya encima del cubo de destino, para que se relevan sin
        // costura. Es como lo pidio el operador: primero el acercamiento y despues el degradado.
        // Convierte el rms de cada banda en la altura 0..1 que se dibuja.
        // - En DECIBELIOS, no lineal: es como oye el oido, y ademas evita que el grave aplaste a todo lo demas.
        // - Con INCLINACION (SpecTilt): en musica real los agudos traen mucha menos energia; sin compensarlos la
        //   aurora seria una loma a la izquierda y nada mas.
        // - La ventana de dB puede ser FIJA porque la biblioteca ya viene nivelada: una cancion bajita y una
        //   fuerte llegan aqui al mismo volumen, asi que la aurora luce igual de viva en las dos.
        // - Sube al instante y baja despacio: asi marca el golpe y no tiembla.
        // Por que casi no se movia: dibujaba el NIVEL de cada banda, y el nivel de una cancion es practicamente
        // constante de principio a fin (para eso la rocola las nivela). O sea que el fondo se quedaba en la misma
        // forma toda la cancion y no se distinguia de un fondo fijo. Las estrellas si se mueven porque no miran el
        // nivel: miran cuanto SOBRESALE del momento anterior, que es lo que uno oye como ritmo.
        //
        // Ahora cada banda hace las dos cosas: un CUERPO estable (el nivel, para que la forma del fondo diga de que
        // va la cancion) y encima un GOLPE que sube cuando esa banda pega por encima de su propio promedio. El
        // golpe es la mitad de la altura, asi que el fondo respira de verdad con la musica sin volverse nervioso.
        private void AvanzaAurora()
        {
            AvanzaBandas(1f);
            AvanzaPresencia(1f);
        }
        // Las bandas, 'pasos' latidos de 42 ms (fracciones incluidas: la tarjeta las avanza en cada cuadro, ver
        // AuroraFinaGpu.cs). Con un latido justo, la cuenta de siempre.
        private void AvanzaBandas(float pasos)
        {
            float kPiso = AurPorPasos(0.045f, pasos), kGolpe = AurQueda(0.80f, pasos), kBaja = AurPorPasos(0.22f, pasos);
            for (int b = 0; b < SpecBands; b++)
            {
                float rms = specNow[b];
                float cuerpo = 0f;
                if (rms > 1e-6f)
                {
                    float db = (float)(20.0 * Math.Log10(rms)) + SpecTilt[b];
                    cuerpo = (db - SpecPisoDb) / SpecRangoDb;
                    if (cuerpo < 0f) cuerpo = 0f; else if (cuerpo > 1f) cuerpo = 1f;
                    cuerpo *= cuerpo * (3f - 2f * cuerpo);   // suavizado: aplana el ruido de fondo y realza los picos
                }
                // PISO MOVIL de la banda (~0.9 s): lo que esta banda ha venido sonando ultimamente.
                float piso = specPiso[b];
                piso += (rms - piso) * kPiso;
                specPiso[b] = piso;
                // GOLPE: cuanto sobresale AHORA por encima de ese piso. Ataque instantaneo, caida rapida.
                float golpe = 0f;
                if (rms > piso * 1.18f + 0.0008f)
                {
                    golpe = (rms - piso) * 9f;
                    if (golpe > 1f) golpe = 1f;
                }
                float gp = specGolpe[b];
                specGolpe[b] = (golpe > gp) ? golpe : gp * kGolpe;   // ~0.25 s de caida (0,80 por latido de 42 ms)
                float v = cuerpo * 0.55f + specGolpe[b] * cuerpo * 0.45f;   // el golpe solo luce donde ya hay banda
                if (v > 1f) v = 1f;
                float prev = specVis[b];
                specVis[b] = (v > prev) ? v : prev + (v - prev) * kBaja;   // sube al instante, baja en ~0.2 s
            }
        }
        // Y la PRESENCIA: sube y baja despacio, para que la aurora no aparezca ni desaparezca de golpe.
        // Sin musica NO cae a cero: cae al REPOSO, que ademas respira (ver AurReposo).
        private void AvanzaPresencia(float pasos)
        {
            auroraFase += AurReposoPaso * pasos;
            if (auroraFase > 6.2831853f) auroraFase -= 6.2831853f;
            float pico = 0f;
            for (int b = 0; b < SpecBands; b++) if (specVis[b] > pico) pico = specVis[b];
            bool hayMusica = pico > 0.02f;
            // Con musica sube DEPRISA (~1.3 s) hasta arriba; sin ella baja DESPACIO (~3 s) hasta el reposo, y
            // ahi se queda respirando a ese mismo ritmo lento, que es lo que la deja viva sin llamar la
            // atencion. La respiracion NO usa el ritmo rapido: si no, subiria a tirones y bajaria suave.
            // Y LA AURORA FRENA IGUAL. Respira desde antes que la pared, pero hasta ahora no se paraba con
            // nadie: seguia moviendose delante del que estaba eligiendo cancion. Es la misma queja, asi que
            // pasa por la misma cuenta, con la misma quietud y el mismo tope.
            float meta = hayMusica ? 1f : (AurReposo * Respiracion(AurReposoOnda, quietud, auroraFase));
            auroraPres += (meta - auroraPres) * AurPorPasos(hayMusica ? 0.075f : 0.014f, pasos);
            if (auroraPres < 0f) auroraPres = 0f; else if (auroraPres > 1f) auroraPres = 1f;
        }

        // Estado del FONDO REACTIVO para el panel GPU. El relleno de color se apoya justo encima de la franja
        // de estado (BotStripTop), que es donde el cielo se acaba, y sube desde ahi. Nunca se apaga -sin
        // musica se queda en reposo, ver AurReposo- y se atenua junto con el fondo mientras se navega, para
        // que nunca le pelee a las portadas ni al texto.
        private GpuAurora BuildAuroraState()
        {
            GpuAurora g = new GpuAurora();
            if (auroraAmount <= 0.004f) return g;
            if (auroraPres <= 0.004f) return g;   // solo al arrancar, mientras la presencia sube desde cero
            int h = ClientSize.Height;
            g.Has = true; g.B = specVis;
            g.BaseY = BotStripTop(h) + 6f;
            // ALTO al que llega el color cuando una banda pega a tope. Ahora es un relleno que se desvanece
            // hacia arriba (antes eran focos), asi que puede ocupar bastante mas pantalla sin molestar: lo
            // fuerte se queda pegado abajo y lo de arriba ya casi no se ve. Eso es lo que hace que se note
            // crecer y encoger: con el ajuste de fabrica el color llega a casi el 40% de la pantalla en los
            // golpes y se encoge a menos de la decima parte cuando la cancion afloja.
            g.Alto = h * 1.02f * auroraAmount;
            // COLOR. La intensidad ya NO se dibuja con blanco -eso quemaba el centro y lavaba todo-, sino con
            // TONOS DEL MISMO COLOR: si el genero es morado, lo flojo sale morado oscuro y profundo, lo medio
            // sale del morado del genero, y lo fuerte sale de un morado claro. Nunca se sale de su familia, asi
            // que el fondo se lee como UN color con relieve en vez de como una mancha que se lava en el pico.
            // La escalera va abajo, en TonoPorNivel (la calcula el panel para cada punto).
            //
            // A lo ancho el tono tambien cambia -graves de un lado, agudos del otro- pero MUCHO mas suave que
            // antes (32 grados en vez de 98): asi los colores se funden en vez de parecer dos luces distintas.
            //
            // Y A LO ALTO cambia tambien: el PIE de la cortina lleva el color de la cancion y la PUNTA tira
            // hacia el violeta-rosa, que es lo que hace una aurora de verdad (ver GiroPunta).
            Color baseCol = ColorReactivo(bgAccent);
            float gp = GiroPunta(baseCol);
            g.Rgb = (uint)(GiraTono(baseCol, -10f, 1.00f).ToArgb() & 0x00FFFFFF);        // pie, extremo GRAVE (izquierda)
            g.Rgb2 = (uint)(GiraTono(baseCol, 22f, 0.98f).ToArgb() & 0x00FFFFFF);        // pie, extremo AGUDO (derecha)
            g.RgbA = (uint)(GiraTono(baseCol, gp - 12f, 0.98f).ToArgb() & 0x00FFFFFF);   // punta, extremo GRAVE
            g.Rgb2A = (uint)(GiraTono(baseCol, gp + 18f, 0.96f).ToArgb() & 0x00FFFFFF);  // punta, extremo AGUDO
            // ATENUACION al navegar (la misma idea que baja las estrellas al 45%: mientras alguien esta
            // eligiendo cancion, el fondo se calma y cansa menos la vista). La aurora ya no se queda casi como
            // estaba: baja al 65%. Antes no podia bajar porque estaba floja de por si y desaparecia; ahora sale
            // bastante mas fuerte, asi que en reposo -que es cuando nadie mira de cerca- luce entera, y en
            // cuanto alguien toca una tecla se serena hasta que vuelve a quedarse quieta.
            // 'quieto' va de 0 (alguien esta tocando botones) a 1 (nadie toca nada), siguiendo la misma
            // transicion suave que ya anima bgDim, asi que la aurora se calma y vuelve sin ningun salto.
            float quieto = (bgDim - BgDimLevel) / (1f - BgDimLevel);
            quieto = Clampf(quieto, 0f, 1f);
            g.Dim = (AurNavLevel + (1f - AurNavLevel) * quieto) * auroraPres;   // la presencia hace el fundido de entrada y de salida
            g.DimFilo = AurNavFilo + (1f - AurNavFilo) * quieto;
            // CUANTO HAY DE REPOSO en lo que se ve: 0 con la cancion sonando, 1 con la rocola callada. Es lo
            // que le dice al panel si tiene que dibujar la forma lenta (AurCalma) en vez de las bandas. Va
            // pegado a la presencia, asi que el relevo entre una y otra es el mismo fundido suave de siempre.
            // La cuenta se mide contra el punto MAS ALTO de la respiracion: asi, en todo el rato que la
            // rocola esta callada, el reposo vale 1 entero y su forma no cambia de tamano al respirar (lo que
            // respira es el brillo, que es la presencia). Con musica cae a cero solo.
            float cal = (1f - auroraPres) / (1f - AurReposo * (1f + AurReposoOnda));
            g.Calma = (cal < 0f) ? 0f : (cal > 1f ? 1f : cal);
            return g;
        }

        // COLOR DE LA CANCION para el fondo reactivo. NO vale el color del cielo: el cielo de abajo ya es el
        // color del genero apagado, asi que pintar encima el mismo color apagado no se ve. Aqui se toma el
        // color del genero y se sube a su brillo pleno, conservando el tono. Sobre el cielo oscuro eso SI se
        // ve: es el color de la cancion, no un aclarado del fondo. De ahi para abajo, la escalera de tonos
        // (TonoPorNivel) lo lleva de un tono hondo cuando afloja a uno claro cuando pega.
        private static Color ColorReactivo(Color accent)
        {
            int mx = accent.R; if (accent.G > mx) mx = accent.G; if (accent.B > mx) mx = accent.B;
            if (mx < 10) return Color.FromArgb(255, 60, 120, 235);   // sin genero: el azul de siempre
            return Color.FromArgb(255, accent.R * 250 / mx, accent.G * 250 / mx, accent.B * 250 / mx);
        }


        // CUANTO se gira el color al subir por la cortina (grados). En las auroras de verdad la punta tira
        // SIEMPRE hacia el violeta o el rosa, sea del color que sea el pie: el verde se vuelve magenta y el
        // cian se vuelve violeta. Girar siempre los mismos grados no sirve, porque desde un naranja te lleva
        // al verde pistacho y queda sucio. Aqui se gira hacia la zona violeta-rosa por el camino mas corto y
        // a poco mas de medio camino, con un giro MINIMO para que el color viaje tambien cuando el genero ya
        // es morado, y un TOPE para que nunca se vaya al otro lado de la rueda.
        internal static float GiroPunta(Color c)
        {
            float d = 300f - TonoDe(c);
            while (d > 180f) d -= 360f; while (d < -180f) d += 360f;
            float g = d * 0.55f;
            float mag = (g < 0f) ? -g : g;
            if (mag < 35f) g = (g < 0f) ? -35f : 35f;
            else if (mag > 75f) g = (g < 0f) ? -75f : 75f;
            return g;
        }

        private GpuTrans BuildTransState()
        {
            GpuTrans g = new GpuTrans();
            if (transMode == 0 || transImg == null) return g;
            float t = (float)(CubeFlightElapsed(transTick) / TransMs);   // reloj fino; la cadencia del cubo se aplica en el panel
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            float e = t * t * t * (t * (t * 6f - 15f) + 10f);      // suavizado quintico
            RectangleF a = transFrom, b = transTo;
            g.Has = true; g.Bmp = transImg as SkiaSharp.SKBitmap;   // EN LINUX: as Bitmap: la portada que vuela al entrar en un disco, un SKBitmap de la cache, va a la tarjeta (GpuTrans de D3D9Star.cs)
            g.Key = transTick;
            if (g.Bmp == null) { g.Has = false; return g; }
            g.X = a.X + (b.X - a.X) * e; g.Y = a.Y + (b.Y - a.Y) * e;
            g.W = a.Width + (b.Width - a.Width) * e; g.H = a.Height + (b.Height - a.Height) * e;
            g.Angle = transAng0 + transSpin * e;                   // gira mientras viaja y llega alineado
            double s = Math.Sin(Math.PI * t);
            g.Tilt = (float)(s * 0.14);                            // bamboleo: se ladea y vuelve a enderezarse
            g.Glow = (float)s;                                     // destello: nace, brilla a media ruta y se apaga
            if (t < TransHold) g.Alpha = 1f;                       // opaca casi todo el viaje
            else { float k = (t - TransHold) / (1f - TransHold); g.Alpha = 1f - k * k * (3f - 2f * k); }
            return g;
        }

        // El buscador sube desde fuera de pantalla, a escala nativa y frenando al llegar.
        // Se mueve su textura ya preparada: no se recompone por fotograma.
        internal static float DesplazamientoBuscador(float t, float alto, bool abre)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            float u = abre ? 1f - t : t;
            return Math.Max(0f, alto) * u * u * u;
        }
        private GpuWin BuildWinState()
        {
            GpuWin g = new GpuWin();
            if (winMode == 0) return g;
            float t = (Environment.TickCount - winTick) / (float)WinMs;
            if (t < 0f) t = 0f;
            if (t >= 1f) return g;   // RED DE SEGURIDAD: pasado el tiempo se da por terminada aunque el temporizador
                                     // no la haya apagado todavia, asi la UI nunca se puede quedar escondida.
            if (winMode == 1)
            {
                g.Scale = g.ScaleY = 1f;
                g.Dy = DesplazamientoBuscador(t, ClientSize.Height, true);
                g.Alpha = 1f;
                g.Bmp = null; g.HideUi = true;                      // se anima la PROPIA textura de UI (ya es el buscador)
            }
            else
            {
                g.Scale = g.ScaleY = 1f;
                g.Dy = DesplazamientoBuscador(t, ClientSize.Height, false);
                g.Alpha = 1f;
                g.Bmp = winSnap; g.Robada = winRobada && winSnap == null;   // la imagen copiada, o la textura que tenia la UI
                if (g.Bmp == null && !g.Robada) return g;           // ni una ni otra: la textura de UI ya es la de navegacion
                g.HideUi = false;                                   // esa UI (la rejilla) SI se dibuja: la ventana se va sobre ella
            }
            g.Has = true;
            return g;
        }
#endif

        // LA MARCA DE "MEDIDO Y EN SILENCIO". Un archivo sin nada de sonido da cero al medirlo, y con cero
        // el pre-analisis no lo guardaba: se quedaba como "sin medir" y se volvia a medir en cada arranque,
        // para siempre. Se le pone este valor minusculo -por debajo del umbral con el que TODO el programa
        // decide "esto no tiene medida util", asi que nadie va a intentar subirlo cien mil veces- para que
        // quede apuntado como lo que es.
        private const float LoudMudo = 0.00001f;   // se guarda y se relee tal cual

        private void PlayTrack(Track t)
        {
            try { BeginAudioOpen(t.Path, delegate(IAudioSource source, Exception error) { StartOpenedTrack(t, source, error); }); }
            catch (Exception error) { AudioStartFailed(t, error); }
        }
        private void StartOpenedTrack(Track t, IAudioSource source, Exception error)
        {
            VigiaPantalla.Hace("arrancar la cancion ya abierta");
            try
            {
                reader = source;
                int abiertaMs = Desde(bitacoraCancion);   // (bitacora: MedidasBitacora.cs)
                if (error != null) throw error;
                reader.Volume = FixedVolume;   // se queda en 1.0 (crudo): el nivelado se aplica en LevelTap, tras medir el volumen REAL
                // RETOMADA: volvio el aparato de sonido y la cancion sigue desde donde iba (SalidaSonido.cs).
                double desde = TomaReanudar();
                if (desde > 0) reader.Salta(TimeSpan.FromTicks((long)Math.Round(desde * TimeSpan.TicksPerSecond)));
                // LA CADENA DE ESTA CANCION (ArmaCadena, mas abajo): la misma que arma el relevo sin pausa para la
                // siguiente, asi que las dos suenan exactamente igual.
                retardoFinalReloj = 0;
                CadenaCancion cad = ArmaCadena(t, reader, false, desde);
                SellaInicioReloj(cad);
                cad.Item = nowPlaying;
                cadenaSonando = cad; cadenaPreparada = null;
                // RELEVO SIN PAUSA (SinPausa.cs): la salida lee de la secuencia. Cuando esta cancion se acabe, si la
                // siguiente ya esta preparada, sigue en la MISMA lectura sin cerrar la salida.
                secuencia = new Encadenado(cad.Salida, cad);
                NAudio.Wave.ISampleProvider outChain = secuencia;
                outChain = CallaSiEsMedida(outChain);   // la medida de rendimiento: callada aqui, sin tocar volumenes de Windows (SalidaSonido.cs)
                // WaveOut (callback por ventana, 1 segundo de colchon en bloques de 50 ms): en XP, 16 bits con dither
                // TPDF como siempre; en Vista o posterior, coma flotante, y 16 bits si el sistema la rechaza
                // (SalidaSonido.cs).
                try { AbreSalidaClasica(outChain, RocolaOsSalidaNuevaFlotante(FlotanteAdmitido())); }   // ROCOLA OS g440: (XP) try { AbreSalidaClasica(outChain, FlotanteAdmitido()); } — con la salida nueva (salida_nueva=1) la cadena entrega coma flotante y la unica cuantizacion, a 24 bits, es la del motor de Rocola OS (RocolaOs/RocolaOs.SalidaNueva.cs; sin ella, lo de XP: 16 bits con dither TPDF)
                catch (Exception sex)
                {
                    // EL APARATO, NO LA CANCION: se espera y se retoma la misma (SalidaSonido.cs).
                    if (EsFalloDelDispositivo(sex) && SalidaCaida(t, desde, sex, false)) return;
                    throw;
                }
                // Sin parar la pantalla: la salida arranca cuando el hilo de la musica tiene el primer segundo (BombaSonido.cs).
                if (ArrancaCuandoEsteLista(delegate { SalidaClasicaLista(t, desde, abiertaMs); })) return;
                try { output.Play(); }
                catch (Exception pex) { if (EsFalloDelDispositivo(pex) && SalidaCaida(t, desde, pex, false)) return; throw; }
                SalidaArranco(IdSalidaPorDefecto());   // el aparato esta: en cual (SalidaSonido.cs; en XP no se pregunta)
                progressTimer.Start();
                UpdateNowPlayingUI(); // lector ya listo; refrescar estado tras la apertura asincrona
                PrecalientaSiguiente();   // la que viene detras, leida en segundo plano (ver arriba)
                ApuntaCancion(abiertaMs);
            }
            catch (Exception ex)
            {
                AudioStartFailed(t, ex);
            }
        }

        // LA CADENA DE UNA CANCION, del lector al fundido de salida (sin la salida). La usan el arranque de
        // siempre (StartOpenedTrack) y el relevo sin pausa (Form1.SinPausa.cs), asi que las dos suenan igual.
        // Solo ARMA: no toca lo que suena ahora (ni los campos de medida ni los controles en vivo).
        // 'saltadoSeg': la cancion se retoma desde ahi (volvio el aparato de sonido; SalidaSonido.cs); 0 = entera.
        private CadenaCancion ArmaCadena(Track t, IAudioSource source, bool iaMejorada, double saltadoSeg)
        {
            return RocolaOsCadenaNueva(t, source, iaMejorada, saltadoSeg);   // ROCOLA OS g460: (XP) if (ciegoActivo) TerminaCiego("Se acaba la cancion: comparacion cortada. "); — la cadena de cada cancion la arma Rocola OS, siempre (la A; con el modo billar, la B; si falla, la nueva minima: RocolaOs/RocolaOs.CadenaNueva.cs); la de XP se borro el 28-11-2026
        }

        // Abre el audio. Camino NORMAL: FileAudioSource (rapido, para el 99.99% de los archivos). Si NAudio lo
        // rechaza (tipico: MP3 que CAMBIA de frecuencia a mitad -> "Got a frame at sample rate ..."), reintenta con
        // un lector TOLERANTE que reconstruye el MP3 dejando solo los frames de la frecuencia dominante. Si tampoco
        // asi, relanza el error original (el llamador lo anota y salta). El reintento NUNCA afecta a los archivos
        // sanos y, en el peor caso, hace lo mismo que antes: saltar.
        private IAudioSource OpenAudio(string path)
        {
            // LOS «MP3» QUE NO LO SON (17-11-2026): un M4A/OGG/FLAC/WMA/WAV con nombre .mp3 se rechaza por su cabecera, ANTES de abrir nada y sin
            // pasar por BuildCleanMp3 (sus cuadros falsos sonaban a ruido). AudioStartFailed devuelve el credito, la marca danada y la anota en
            // rocola_incompatibles.txt. Los MP3 de verdad (y el MP3 dentro de un WAV) pasan igual que antes. Ver NoEsMp3.cs.
            { IAudioSource rocolaOsConvertida = RocolaOsConvertidaAbre(path); if (rocolaOsConvertida != null) return rocolaOsConvertida; } NoEsMp3.Rechaza(path);   // ROCOLA OS g110: (XP) NoEsMp3.Rechaza(path); — un «MP3» que es otro formato suena desde su copia en WAV hecha con ffmpeg (funcion «convierte», RocolaOs/RocolaOs.Convierte.cs): si aun no esta, se espera hasta 20 s y si tarda mas se devuelve el credito sin marcarla danada; sin ffmpeg, sin sitio o si no se pudo, null y lo de XP
            { IAudioSource rocolaOsSpotify = RocolaOsSpotifyAbre(path); if (rocolaOsSpotify != null) return rocolaOsSpotify; } string original = RutaOriginalDe(path);   // ROCOLA OS g13: (XP) string original = RutaOriginalDe(path); — con el modo Spotify (spotify=1), una ruta «spotify:track:» se abre con la fuente de Spotify, que lee el anillo de Soloist (RocolaOs/RocolaOs.SpotifyFuente.cs); apagado, null y lo de XP
            FuenteMedida inicio = CapturaFuente(original); { IAudioSource rocolaOsFlotante = RocolaOsCadenaNuevaAbre(path, original, inicio); if (rocolaOsFlotante != null) return rocolaOsFlotante; }   // ROCOLA OS g462: (XP) FuenteMedida inicio = CapturaFuente(original); — con la cadena de sonido nueva, un MP3 se abre en coma flotante (libmpg123 ENC_FLOAT_32) y sin huecos con las tres marcas (RocolaOs/RocolaOs.CadenaNuevaMp3.cs), con saltar los silencios de XP por fuera; si no, null y lo de XP
            try { return SinSilencios(path, SinRelleno(path, SellaFuenteAudio(original, inicio, ComoEstereo(new FileAudioSource(path))))); }   // sin el hueco del codificador ni los silencios largos
            catch
            {
                bool isMp3 = path != null && path.Length > 4 && path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);
                if (isMp3)
                {
                    MemoryStream clean = null; Exception porQue = null;
                    try
                    {
                        clean = BuildCleanMp3(path);
                        if (clean != null) return SinSilencios(path, SellaFuenteAudio(original, inicio, ComoEstereo(new TolerantMp3Source(clean))));   // reconstruido a una sola frecuencia
                        porQue = new InvalidDataException("casi no quedaron cuadros de una sola frecuencia y canales");
                    }
                    catch (Exception ex2) { porQue = ex2; if (clean != null) { try { clean.Dispose(); } catch { } } }   // el tolerante tampoco pudo: cae al throw de abajo
                    // Que quede escrito POR QUE no pudo la reconstruccion (antes se tragaba): sin esto solo se veia el error del archivo.
                    try { LogError("MP3 con frecuencias mezcladas: la reconstruccion tampoco pudo con " + Path.GetFileName(path), porQue); } catch { }
                }
                throw;   // que el catch de PlayTrack muestre el aviso, lo anote y salte a la siguiente
            }
        }

        // Reconstruye un MP3 de frecuencia MEZCLADA como uno de una sola frecuencia (la dominante), copiando solo
        // los frames de esa frecuencia a memoria. NAudio 1.9 no soporta cambios de frecuencia dentro de un MP3;
        // esto le entrega un stream que SI puede reproducir. Los frames de la minoria (raros) se descartan: a lo
        // sumo un pequeño salto. Todo con la API de frames de NAudio, disponible en XP (decodificacion ACM).
        private static MemoryStream BuildCleanMp3(string path)
        {
            // La clave es frecuencia Y canales (mono/estereo): el descompresor se arma una vez para un formato, y un cuadro de otros
            // canales a mitad tambien lo rompe. Un cuadro suelto de basura (los bytes de una portada dentro de la etiqueta que
            // parecen una cabecera) cae casi siempre en otra clave y se descarta con los demas.
            Dictionary<int, int> rateCount = new Dictionary<int, int>();
            using (FileStream fs = File.OpenRead(path))               // pasada 1: cuenta frecuencias -> elige la DOMINANTE
            {
                while (true)
                {
                    Mp3Frame f; try { f = Mp3Frame.LoadFromStream(fs); } catch { break; }
                    if (f == null) break;
                    int k = f.SampleRate * 4 + (f.ChannelMode == ChannelMode.Mono ? 1 : 2);
                    int c; rateCount.TryGetValue(k, out c); rateCount[k] = c + 1;
                }
            }
            if (rateCount.Count == 0) return null;
            int domRate = 0, best = -1;
            foreach (KeyValuePair<int, int> kv in rateCount) if (kv.Value > best) { best = kv.Value; domRate = kv.Key; }

            MemoryStream ms = new MemoryStream();
            using (FileStream fs = File.OpenRead(path))               // pasada 2: copia SOLO los frames de la frecuencia dominante
            {
                while (true)
                {
                    Mp3Frame f; try { f = Mp3Frame.LoadFromStream(fs); } catch { break; }
                    if (f == null) break;
                    if (f.SampleRate * 4 + (f.ChannelMode == ChannelMode.Mono ? 1 : 2) == domRate && f.RawData != null) ms.Write(f.RawData, 0, f.RawData.Length);
                }
            }
            if (ms.Length < 2048) { ms.Dispose(); return null; }     // casi nada util: que el tolerante falle y se salte
            ms.Position = 0;
            return ms;
        }

        // Anota (una sola vez, incluso entre reinicios) una cancion que no se pudo reproducir, en rocola_incompatibles.txt
        // junto al .exe: lista lista para reconvertir esos pocos archivos (p.ej. con ffmpeg -ar 44100).
        private void NoteIncompatible(string path, Exception ex)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !incompatibleLogged.Add(path)) return;   // ya anotada
                string reason = (ex != null) ? ex.Message : "desconocido";
                if (reason.Length > 160) reason = reason.Substring(0, 160);
                Bitacora.Apunta(RutaDatos("rocola_incompatibles.txt"), 0,   // detras de la pantalla, como la bitacora
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  |  " + path + "  |  " + reason + "\r\n");
            }
            catch { }
        }

        // Carga las rutas ya anotadas para no repetirlas en rocola_incompatibles.txt entre reinicios.
        private void LoadIncompatible()
        {
            try { ReadIncompatible(RutaDatos("rocola_incompatibles.txt"), incompatibleLogged); } catch { }
        }

        private static void ReadIncompatible(string f, HashSet<string> incompatibleLogged)
        {
            try
            {
                if (!File.Exists(f)) return;
                using (StreamReader reader = new StreamReader(f))
                    ReadIncompatibleRecords(reader, incompatibleLogged);
            }
            catch { }
        }

        // Preparar por registros sin conservar todas las lineas. Un fallo de lectura
        // antes de EOF descarta pending: ninguna tabla de destino recibe una carga parcial.
        private static void ReadIncompatibleRecords(TextReader reader, HashSet<string> incompatibleLogged)
        {
            HashSet<string> pending = new HashSet<string>(incompatibleLogged.Comparer);
            FillIncompatibleRecords(reader, pending);
            foreach (string item in pending) incompatibleLogged.Add(item);
        }

        private static void FillIncompatibleRecords(TextReader reader, HashSet<string> pending)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int a = line.IndexOf("  |  ");
                if (a < 0) continue;
                int b = line.IndexOf("  |  ", a + 5);
                string p = (b > a) ? line.Substring(a + 5, b - (a + 5)) : line.Substring(a + 5);
                p = p.Trim();
                if (p.Length > 0) pending.Add(Pool(p));
            }
        }

        private void Output_PlaybackStopped(object sender, StoppedEventArgs e)
        {
            // Algunos controladores WinMM notifican desde su hilo de callback. Toda la secuencia siguiente
            // toca controles y la cola, asi que siempre se termina en el hilo de la interfaz.
            if (PantallaRocola.FueraDeSuHilo(this)) { try { PantallaRocola.Encola(this, delegate { Output_PlaybackStopped(sender, e); }); } catch { } return; }   // EN LINUX: FueraDeSuHilo es InvokeRequired (la rocola tiene ventana y este no es el hilo de la pantalla); y un encargo al hilo de la pantalla (BeginInvoke)
            if (!object.ReferenceEquals(sender, output)) return;   // callback viejo de una salida ya reemplazada
            if (EsMudaDiag(nowPlaying)) { DisposePlaybackNow(); return; }   // la muda del diagnostico acabo o fallo: ni credito, ni danada, ni PlayNext
            Exception deLaSalida = e.Exception;   // lo que aviso la salida misma (no un fallo de lectura de la cancion)
            // RELEVO SIN PAUSA: la siguiente que ya habia entrado y aun no se daba por sonando, y un fallo de lectura
            // que atrapo la secuencia (se atiende aqui, UNA vez, como si lo hubiera avisado la salida). Ver RecogeAlParar.
            if (secuencia != null) e = RecogeAlParar(e);
            // LA SALIDA CON HILO PROPIO FALLO POR SI MISMA (T5, SalidaPropia.cs): ni el aparato ni la cancion. Desde ahora, la de siempre, y
            // la misma cancion se retoma desde donde iba (como cuando falla el aparato), sin devolver el credito ni darla por rota.
            WaveOutPropio propia = EsLaPropia(sender) ? (WaveOutPropio)sender : null;   // EN LINUX: (sender as WaveOutPropio) la propia, no la de siempre (SalidaSonido.cs, EsLaPropia)
            if (deLaSalida != null && propia != null && propia.FalloPropio && !EsFalloDelDispositivo(deLaSalida))
            {
                salidaPropiaFallo = true;
                LogError("La salida de sonido con hilo propio fallo a media cancion: sigue la de siempre en esta sesion", deLaSalida);
                if (nowPlaying != null && !nowPlaying.IsVideo && SalidaCaida(nowPlaying.Song, PosicionActual(), deLaSalida, true)) return;
            }
            if (e.Exception != null)
            {
                // EL APARATO, NO LA CANCION (SalidaSonido.cs): se espera y se retoma la misma desde donde iba.
                if (deLaSalida != null && EsFalloDelDispositivo(deLaSalida) && nowPlaying != null && !nowPlaying.IsVideo
                    && SalidaCaida(nowPlaying.Song, PosicionActual(), deLaSalida, true)) return;
                EstadoPasajero("Se cort\u00f3 la canci\u00f3n: " + MotivoFallo(e.Exception), EstadoPasajeroMs);   // el detalle, en rocola_error.txt
                LogError("PlaybackStopped", e.Exception);
                // Si fue el ARCHIVO (no la salida ni el disco), tampoco se deja volver a pedir, como cuando falla al empezar
                // (AudioStartFailed): si no, cada vez sonaba un trozo, se cortaba y devolvia el credito.
                if (deLaSalida == null && nowPlaying != null && !nowPlaying.IsVideo && nowPlaying.Song != null) MarcaDanada(nowPlaying.Song.Path, e.Exception);
                RefundCredit();   // la cancion que el cliente pago fallo al reproducirse: se le devuelve el credito
                ShowToast("No se pudo reproducir: credito devuelto", Color.FromArgb(200, 80, 70));
                playFailStreak++;
                if (playFailStreak >= 3)
                {
                    // Algo de fondo esta mal (NAudio o formato). Dejamos de saltar para no ciclar.
                    DisposePlaybackNow();
                    nowPlaying = null;
                    RefrescaCola();   // idem: sin cancion no hay marca de "SONANDO"
                    EstadoPasajero("No se pudo reproducir. Detalle en rocola_error.txt (junto al programa)", 60000);
                    UpdateNowPlayingUI();
                    return;
                }
            }
            else playFailStreak = 0;   // termino bien una cancion -> reinicia el contador
            PlayNext();
        }

        // EL TOPE DE LA COLA DE MEDIDAS tiene que guardar MAS tiempo del que la pantalla espera a que se oigan (el
        // colchon de la salida mas lo que la bomba lee por delante: ~1 s con WaveOut). Eran 96: con los bloques de 50 ms
        // de WaveOut, 1,2 s. Pero la bomba (BombaSonido.cs) lee trozos de 25 ms y cada uno da 4 medidas de 6 ms: 96 eran
        // 0,6 s, lo mas viejo se tiraba ANTES de oirse y a la pantalla no le llegaba nunca el pulso. Las estrellas ni se
        // deslizaban ni latian, y la luna tampoco. 384 son 2,4 s en el peor caso; en memoria, 12 KB.
        private const int MedidasTope = 384;

        // Bajo levelLock: un espectro no se reutiliza hasta que sale de la cola y la UI
        // ha copiado sus valores. Reciclar antes del alta mantiene tambien el pico en MedidasTope.
        private void ReturnLevelBuffer(float[] values)
        {
            if (values == null) return;
            if (levelBuffers == null) levelBuffers = new Stack<float[]>(MedidasTope);
            if (levelBuffers.Count < MedidasTope) levelBuffers.Push(values);
        }
        private void EnqueueLevel(int at, float lo, float mid, float hi, float[] values, int offset)
        {
            while (levelQ.Count >= MedidasTope) ReturnLevelBuffer(levelQ.Dequeue().Esp);
            float[] esp = null;
            if (values != null)
            {
                esp = (levelBuffers != null && levelBuffers.Count > 0) ? levelBuffers.Pop() : new float[SpecBands];
                Array.Copy(values, offset, esp, 0, SpecBands);
            }
            levelQ.Enqueue(new Lvl(at, lo, mid, hi, esp));
        }
        private void ConsumeLevels(int now)
        {
#if ROCOLA_GPU
            bool fina = AuroraFinaViva();   // la aurora la lleva la tarjeta, cuadro a cuadro (AuroraFinaGpu.cs)
#else
            const bool fina = false;
#endif
            int retraso = RetrasoAudible();   // el colchon de la salida y lo que la bomba lee por delante
            lock (levelLock)
                while (levelQ.Count > 0 && unchecked(now - (levelQ.Peek().At + retraso)) >= 0)
                {
                    Lvl l = levelQ.Dequeue(); rmsLo = l.Lo; rmsMid = l.Mid; rmsHi = l.Hi;
                    if (l.Esp != null && !fina) Array.Copy(l.Esp, specNow, SpecBands);
                    ReturnLevelBuffer(l.Esp);
                }
        }
        private void ClearLevels()
        {
            lock (levelLock)
            {
                while (levelQ.Count > 0) ReturnLevelBuffer(levelQ.Dequeue().Esp);
#if ROCOLA_GPU
                AuroraFinaVacia();
#endif
            }
        }

        // ==========  BOTON REDONDEADO  ==========

        // Fuente de audio para reproducir: expone lo que la rocola necesita (muestras float para el tap + medicion,
        // volumen, y tiempo actual/total para la barra de progreso). Dos implementaciones: la NORMAL (AudioFileReader,
        // cualquier formato) y la TOLERANTE (MP3 con frecuencia mezclada que NAudio rechazaria).
        private interface IAudioSource : NAudio.Wave.ISampleProvider, IDisposable
        {
            float Volume { set; }
            TimeSpan CurrentTime { get; }
            TimeSpan TotalTime { get; }
            void Salta(TimeSpan donde);   // retomar a media cancion (volvio el aparato de sonido; SalidaSonido.cs)
        }

        // Camino NORMAL para la cancion que suena: float + volumen + tiempos en un solo objeto.
        //
        // Los MP3 van aparte, por el mismo camino que usa el repaso de la biblioteca (AbreMp3). El lector de
        // NAudio tiene ahi una trampa por partida doble: arma el descompresor de MP3 y despues sigue
        // preparandose, y si algo falla en ese hueco -una cabecera rota, y de esas hay unas cuantas en
        // cualquier biblioteca grande- no cierra ni el descompresor ni el archivo. Lo que queda tirado lo
        // acaba cerrando el recolector de basura, Windows contesta que ya no vale, y la queja sale por un
        // hilo donde NADIE la puede recoger: se cierra la rocola entera. Por aqui se abren menos archivos que
        // en el repaso, pero se abren TODOS los que alguien pide en el bar. Es el mismo montaje que hace
        // NAudio por dentro (el lector mas un canal de muestras), asi que no cambia ni una muestra.
        private sealed class FileAudioSource : IAudioSource
        {
            private readonly WaveFormat formato;
            private readonly Mp3FileReader mp3;
            private readonly WaveStream wav;
            private readonly SampleChannel canal;
            private readonly LectorAudio r;   // EN LINUX: (el AudioFileReader de NAudio 1.9, que en Windows usa el ACM y Media Foundation) el de Nativo/LectorAudio.cs
            private MemoryStream enMemoria;   // la cancion entera, si se abrio desde la memoria (CancionEnMemoria.cs)
            internal bool EnMemoria { get { return enMemoria != null; } }
            public FileAudioSource(string path)
            {
                if (path != null && path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                {
                    // LA CANCION ENTERA EN MEMORIA, si cabe (CancionEnMemoria.cs): mientras suena ya no se lee el disco. Se
                    // oye lo mismo: el mismo lector y el mismo descompresor, sobre los mismos bytes.
                    MemoryStream ms = CancionEnMemoria(path);
                    Mp3FileReader m = null;
                    if (ms != null)
                    {
                        try { m = AbreMp3(path, ms); }
                        catch { ms = null; }   // desde la memoria no pudo: por donde siempre, que dira lo que haga falta
                    }
                    if (m == null) m = AbreMp3(path);
                    try { canal = new SampleChannel(m, false); mp3 = m; m = null; enMemoria = ms; }
                    finally { if (m != null) { try { m.Dispose(); } catch { } } }   // el canal fallo: el lector no se queda tirado
                }
                else
                {
                    WaveStream f = WavDirecto.Abre(path);
                    if (f != null)
                    {
                        try { canal = new SampleChannel(f, false); wav = f; f = null; }
                        finally { if (f != null) { try { f.Dispose(); } catch { } } }
                    }
                    else r = new LectorAudio(path);   // EN LINUX: (new AudioFileReader(path)) Nativo/LectorAudio.cs
                }
                formato = FormatoAudio.DeArchivo((r == null) ? canal.WaveFormat : r.WaveFormat, path);
            }
            private WaveStream Lector { get { return (mp3 != null) ? (WaveStream)mp3 : wav; } }
            public NAudio.Wave.WaveFormat WaveFormat { get { return formato; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // ROCOLA OS g634: (XP) return Puente.Lee(Read, destino); — (30-11-2026, rendimiento) el delegado de la lectura se guarda en un campo: sin reservar uno nuevo en cada lectura del hilo del sonido
            public int Read(float[] buffer, int offset, int count)
            { return (r == null) ? canal.Read(buffer, offset, count) : r.Read(buffer, offset, count); }
            public float Volume { set { if (r == null) canal.Volume = value; else r.Volume = value; } }
            public TimeSpan CurrentTime { get { return TiempoLector(r == null ? Lector : r, false); } }
            public TimeSpan TotalTime { get { return TiempoLector(r == null ? Lector : r, true); } }
            public void Salta(TimeSpan donde) { SaltaCuadro(r == null ? Lector : r, donde); }
            public void Dispose()
            {
                if (mp3 != null) { try { mp3.Dispose(); } catch { } }
                if (wav != null) { try { wav.Dispose(); } catch { } }
                if (r != null) { try { r.Dispose(); } catch { } }
                enMemoria = null;   // que la cancion se pueda recoger aunque alguien se quede con este objeto
            }
        }

        // Camino TOLERANTE: reproduce un MP3 ya reconstruido a una sola frecuencia (stream en memoria). Mp3FileReader
        // decodifica (float via SampleChannel, que ademas da el volumen); el tiempo actual/total sale del Mp3FileReader.
        private sealed class TolerantMp3Source : IAudioSource
        {
            private readonly MemoryStream ms;
            private readonly Mp3FileReader mp3;
            private readonly SampleChannel sample;
            public TolerantMp3Source(MemoryStream cleanMp3)
            {
                ms = cleanMp3;
                // POR EL CAMINO SEGURO, igual que FileAudioSource y LectorMedida. Aqui habia DOS fugas en
                // tres lineas: el lector se abria a pelo -si reventaba a medias dejaba el descompresor del
                // sistema tirado- y, si el que fallaba era el canal de muestras, se quedaba tirado el lector
                // entero. Lo tirado lo acaba cerrando el recolector de basura, Windows contesta que ya no
                // vale, y la queja sale por un hilo donde NADIE la puede recoger: se cierra la rocola.
                Mp3FileReader m = AbreMp3(ms);
                try { sample = new SampleChannel(m, false); mp3 = m; m = null; }
                finally { if (m != null) { try { m.Dispose(); } catch { } } }   // el canal fallo: el lector no se queda tirado
            }
            public NAudio.Wave.WaveFormat WaveFormat { get { return sample.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // ROCOLA OS g635: (XP) return Puente.Lee(Read, destino); — (30-11-2026, rendimiento) el delegado de la lectura se guarda en un campo: sin reservar uno nuevo en cada lectura del hilo del sonido
            public int Read(float[] buffer, int offset, int count) { return sample.Read(buffer, offset, count); }
            public float Volume { set { sample.Volume = value; } }
            public TimeSpan CurrentTime { get { return TiempoLector(mp3, false); } }
            public TimeSpan TotalTime { get { return TiempoLector(mp3, true); } }
            public void Salta(TimeSpan donde) { SaltaCuadro(mp3, donde); }
            public void Dispose() { try { mp3.Dispose(); } catch { } try { ms.Dispose(); } catch { } }
        }

        // LAS CANCIONES MONO, COMO ESTEREO DE DOS CANALES IGUALES (24-10-2026; decision del dueno: "lo que sea mejor para la calidad del
        // sonido"). Un archivo mono salia mono a la tarjeta y Windows mandaba lo mismo a las dos bocinas, que es lo que sale ahora; pero
        // el balance del local no se le aplicaba (SalaLocal solo lo pone con dos canales) y entre una cancion mono y una estereo no habia
        // relevo sin pausa (otra disposicion: se cerraba y reabria la salida). Ahora cada muestra sale dos veces, justo encima del lector:
        // el sello, el relleno del MP3 y los silencios van por fuera, como siempre. El nivelado no cambia (se mide por canal) y el grave en
        // mono, el estereo estrecho y los arreglos de la grabacion no hacen nada con los dos canales iguales. Esas canciones cuestan el
        // doble en la cadena. Los de mas de dos canales siguen como vienen.
        private static IAudioSource ComoEstereo(IAudioSource s) { return (s != null && s.WaveFormat.Channels == 1) ? new MonoComoEstereo(s) : s; }
        private sealed class MonoComoEstereo : IAudioSource
        {
            private readonly IAudioSource s;
            private readonly NAudio.Wave.WaveFormat formato;
            private float[] uno = new float[0];
            private float pendiente; private bool hayPendiente;   // la segunda copia de una muestra, si se pidio un numero impar
            internal MonoComoEstereo(IAudioSource s) { this.s = s; formato = FormatoAudio.Flotante(s.WaveFormat.SampleRate, 2, 3); }
            public NAudio.Wave.WaveFormat WaveFormat { get { return formato; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // ROCOLA OS g636: (XP) return Puente.Lee(Read, destino); — (30-11-2026, rendimiento) el delegado de la lectura se guarda en un campo: sin reservar uno nuevo en cada lectura del hilo del sonido
            public int Read(float[] buffer, int offset, int count)
            {
                if (count <= 0) return 0;
                int hechos = 0;
                if (hayPendiente) { buffer[offset] = pendiente; hayPendiente = false; hechos = 1; }
                int quiero = (count - hechos + 1) / 2;
                if (quiero > 0)
                {
                    if (uno.Length < quiero) uno = new float[quiero];   // crece una vez, hasta lo mas que se pida
                    int n = s.Read(uno, 0, quiero);
                    for (int i = 0; i < n; i++)
                    {
                        float v = uno[i];
                        buffer[offset + hechos++] = v;   // a mano: 'buffer' puede ser la vista flotante de un byte[]
                        if (hechos < count) buffer[offset + hechos++] = v; else { pendiente = v; hayPendiente = true; }
                    }
                }
                return hechos;
            }
            public float Volume { set { s.Volume = value; } }
            public TimeSpan CurrentTime { get { return s.CurrentTime; } }
            public TimeSpan TotalTime { get { return s.TotalTime; } }
            public void Salta(TimeSpan donde) { hayPendiente = false; s.Salta(donde); }
            public void Dispose() { s.Dispose(); }
        }

        // ==========  RECONSTRUCTOR ESPECTRAL DE AGUDOS (el DSEE "serio")  ==========
        // Parte el audio en ventanas (STFT de 2048 puntos, solape 50 %, raiz de Hann en analisis y sintesis),
        // localiza el "acantilado" donde el codec corto los agudos y re-crea la banda que falta copiando hacia
        // arriba, por BLOQUES y con la fase corregida, lo que sobrevivio bajo el corte (como el SBR de HE-AAC),
        // con la envolvente de la curva clasica o la que dice la IA propia (ver Regenerate). Archivos ya
        // completos (corte >= ~19,3 kHz) pasan intactos: sin acantilado no se toca ni un bin.
        private sealed class SpectralTap : NAudio.Wave.ISampleProvider
        {
            private const int Frame = 2048, Hop = Frame / 2;
            private readonly NAudio.Wave.ISampleProvider src;
            private readonly int ch, rate;
            private readonly bool[] musicales;
            private readonly bool disposicionSegura;
            private readonly float[] cortesGrupo, gravesGrupo;
            private readonly int[] recreadosGrupo;
            private FuenteOriginal corteOriginal;
            private int retardoOriginal, canalDeteccion, ventanasCorte;
            private float[] originalRe, originalIm, originalReB, originalImB;
            private long inicioOriginal;
            internal long VentanasOriginales;
            internal void ConectaOriginal(FuenteOriginal original, int retardo)
            {
                // Sin etapa que cambie PCM, su FFT YA es original: no duplicar.
                if (retardo <= 0 || !disposicionSegura) return;
                corteOriginal = original; retardoOriginal = retardo;
                original.PreparaCorte(Frame, retardo);
                originalRe = new float[Frame]; originalIm = new float[Frame];
                if (ch > 1) { originalReB = new float[Frame]; originalImB = new float[Frame]; }
            }
            private readonly float binHz;
            public volatile bool Active;                   // false = pase directo (costo ~cero)
            // ENCENDER Y APAGAR EN VIVO SIN SALTOS (Ctrl+F3, A/B). Antes, al alternar se tiraba el colchon del
            // STFT: al APAGARLO se perdian de golpe los 23-93 ms de musica que ya se habian leido (un salto
            // hacia delante con chasquido) y al ENCENDERLO la banda recreada entraba de golpe. Ahora:
            //  - la banda recreada entra y sale con un fundido de ~100 ms, y nunca en menos de 4 ventanas (con las
            //    de 4096 del nivel HD, 171-186 ms); va por ventana y el solape lo suaviza;
            //  - al apagar, el STFT sigue hasta que el fundido llega a cero; entonces se entrega lo que ya
            //    estaba leido, tal cual, y se sigue en pase directo: no se pierde ni se repite ni una muestra;
            //  - al empezar la cancion NO hay fundido: si empieza encendido, reconstruye desde la primera muestra.
            private bool stft;                             // el STFT esta en marcha (encendido, o apagandose)
            private bool arrancado;                        // ya se leyo algo: la primera lectura no hace fundido
            private bool saliendo; private int saleIdx;    // apagado del todo: entregando lo ya leido, tal cual
            private float regen = 1f, regenObjetivo = 1f;  // cuanto de la banda recreada entra (0..1) y hacia donde va;
                                                           // 1 si nadie lo toca (el analizador de la cosecha no lee)
            private float pasoRegen;                       // cuanto cambia por ventana (~100 ms; al menos 4 ventanas)
            private bool ultimoCero;                       // la ultima ventana no recreo nada: se puede salir sin salto
            // CUADROS PARTIDOS. Si una lectura trae un cuadro a medias, lo que sobra espera al principio de 'inter'
            // (restoN muestras) y se completa con la siguiente; antes se tiraba y los canales quedaban cruzados el
            // resto de la cancion. (Arrancar el STFT a media trama no hace falta evitarlo: trata igual a todos los
            // canales y devuelve cada muestra a su sitio; solo cambiaria cual llama canal 0.)
            private int restoN;
            private bool firstFrame, detectPair;
            private readonly float[][] inBuf, outAcc;      // por canal: ventana de entrada y acumulador de solape
            private int fill;                              // muestras acumuladas (por canal) en inBuf
            private float[] re, im;                        // espectro de trabajo (se INTERCAMBIA con el del otro canal del par)
            private float[] reB, imB;                      // espectro del segundo canal del par (solo si hay 2 o mas)
            private readonly float[] win;                  // ventana raiz-de-Hann
            private readonly int[] bitrev; private readonly float[] twCos, twSin, twSinNeg;   // tablas de la FFT (el seno tambien cambiado de signo: ver Fft)
            private readonly float[] inter;                // buffer intercalado para leer del origen
            private readonly float[] outQ; private int qHead, qLen;   // FIFO de salida (intercalado)
            private float cutHz;                           // acantilado suavizado (0 = aun sin medir)
            private bool srcEnded;
            private long sourceFrames, emittedFrames;      // conserva tambien la fraccion final menor que un Hop
            // LA COPIA POR BLOQUES (ver Regenerate)
            private int canalRegen;                        // canal que se esta recreando (lo pone ProcessFrame)
            private bool ventanaImpar;                     // paridad de la ventana: mantiene la fase de la copia
            private int corteRecreado;                     // el corte con el que se recrea, con histeresis (0 = aun ninguno)
            private float[] ganHoy;                        // por bin sobre el corte: la escala de la copia de una octava abajo
            private double[][] numSuave, denSuave;         // por canal y sub-banda: las dos energias de la escala, suavizadas
            private bool[] suaveListo;                     // por canal: ya hay energias previas con las que suavizar
            private readonly int[] bordes = new int[160];  // bordes (bin) de las sub-bandas de la copia
            private int[] marcas;                          // (para armar los bordes)
            private int nBordes, bordesCorte = -1, bordesTop = -1, bordesLargo = -1;
            private float alfaSuave;                       // cuanto se mueven esas energias por ventana (~50 ms)
            private readonly float[] ampSub = new float[160];   // por sub-banda: la escala de esta ventana, en amplitud
            private float[] fuenteSuave;                   // bajo el corte: cuanto suena la fuente por ahi, sin picos ni huecos
            private readonly double[] bandaFuente = new double[12];   // (las 12 bandas de 1/12 de octava de la fuente)
            private readonly int[] bordeFuente = new int[13];
            private readonly float[] medFuente = new float[12], cenFuente = new float[12];   // (su mediana y su centro)
            // EL NIVEL QUE DE VERDAD SONABA. La copia de antes perdia energia al solapar las ventanas: cada ventana
            // salia con otra forma en el tiempo, que la ventana de sintesis recortaba, y dos ventanas vecinas no se
            // sumaban en fase. Sonaba 10*log10(8/3) = 4,26 dB por debajo de la energia que le pedia la envolvente
            // (la copia por bloques sin esta escala salia de +3,8 a +4,2 dB mas fuerte, medido con ruido). La copia
            // por bloques no pierde nada, asi que se escala a lo que sonaba cuando funcionaba. (Ojo: casi siempre
            // funcionaba poco, porque media la costura en un trozo vacio; ver EnvolventeClasica.) Si el brillo se
            // quiere mas bajo o mas alto, es esta constante y nada mas.
            private const float PotenciaDeAntes = 0.375f;  // 3/8, en potencia

            private volatile bool mejoro;                  // ya reconstruyo al menos UNA vez en esta cancion
            // La cancion FUE mejorada en esta reproduccion: en cuanto Regenerate() actua un cuadro, esto
            // queda prendido hasta que la cancion cambie (cada cancion estrena su propio SpectralTap).
            // Es un SEGURO, no un termometro: el letrero MEJORADA no parpadea aunque la medicion del
            // acantilado vaya y venga; una cancion ya completa (que nunca se reconstruye) jamas lo prende.
            public bool Mejorando { get { return Active && mejoro; } }

            public SpectralTap(NAudio.Wave.ISampleProvider s)
            {
                src = s;
                ch = Math.Max(1, s.WaveFormat.Channels);
                musicales = FormatoAudio.Musicales(s.WaveFormat);
                disposicionSegura = ch <= 2 || FormatoAudio.Mascara(s.WaveFormat) != 0;
                cortesGrupo = new float[(ch + 1) / 2]; gravesGrupo = new float[cortesGrupo.Length];
                recreadosGrupo = new int[cortesGrupo.Length];
                rate = Math.Max(8000, s.WaveFormat.SampleRate);
                binHz = (float)rate / Frame;
                inBuf = new float[ch][]; outAcc = new float[ch][];
                for (int c = 0; c < ch; c++) { inBuf[c] = new float[Frame]; outAcc[c] = new float[Frame]; }
                re = new float[Frame]; im = new float[Frame];
                ganHoy = new float[Frame / 2];
                fuenteSuave = new float[Frame / 2];
                if (ch >= 2) { reB = new float[Frame]; imB = new float[Frame]; }   // los canales se procesan de dos en dos (ver ProcessFrame)
                AudioFftPlan plan = GetAudioFftPlan(Frame);
                win = plan.Window; bitrev = plan.Reverse;
                twCos = plan.Cos; twSin = plan.Sin; twSinNeg = plan.SinNeg;
                inter = new float[Hop * ch];
                outQ = new float[Frame * ch * 2];          // FIFO holgado (nunca acumula mas de Hop*ch)
            }

            // Tablas de la FFT (inversion de bits y factores de giro). Las comparten el camino de
            // reproduccion y el de solo analisis, para que ambos calculen EXACTAMENTE el mismo espectro.
            // Las tablas se crean en GetAudioFftPlan; no se modifican al procesar muestras.

            public NAudio.Wave.WaveFormat WaveFormat { get { return src.WaveFormat; } }

            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // ROCOLA OS g637: (XP) return Puente.Lee(Read, destino); — (30-11-2026, rendimiento) el delegado de la lectura se guarda en un campo: sin reservar uno nuevo en cada lectura del hilo del sonido
            public int Read(float[] buffer, int offset, int count)
            {
                // Sin layout multicanal no adivinar LFE ni enlazar canales.
                if (!disposicionSegura) return src.Read(buffer, offset, count);
                bool act = Active;
                if (!arrancado)
                {
                    arrancado = true;
                    pasoRegen = Math.Min(0.25f, Hop / (0.1f * rate));   // ~100 ms de fundido, y nunca menos de 4 ventanas
                    regen = act ? 1f : 0f;                         // al empezar la cancion, tal cual: sin fundido
                    if (act) EmpiezaStft();
                }
                else if (act && !stft) { regen = 0f; EmpiezaStft(); }   // encendido a media cancion: entra con fundido
                regenObjetivo = act ? 1f : 0f;
                if (!stft) return src.Read(buffer, offset, count);   // pase directo

                int written = 0;
                while (written < count)
                {
                    if (qLen > 0)                                    // hay salida lista: entregarla
                    {
                        // De golpe, no muestra a muestra. Esto corre por CADA muestra que sale del
                        // reconstructor (88.200 por segundo en estereo) y antes llevaba una comprobacion de
                        // vuelta al principio del circular en cada una. Como mucho son dos copias en bloque:
                        // hasta el final del circular y, si daba la vuelta, lo que quede desde el principio.
                        // A MANO, NO CON Array.Copy, Y NO ES CAPRICHO. Lo que llega aqui como float[] es
                        // EL MISMO OBJETO que NAudio le entrega al reproductor como byte[]: su WaveBuffer
                        // solapa las dos vistas en la misma memoria a proposito. Escribir muestra a muestra
                        // funciona -para numeros no se comprueba el tipo-, pero Array.Copy SI lo comprueba,
                        // ve un byte[] donde le dicen float[] y lanza un error que MATA la cancion. Eso era
                        // lo que cortaba la musica al encender el DSEE.
                        int take = Math.Min(qLen, count - written);
                        int hasta = outQ.Length - qHead;
                        int t1 = (take < hasta) ? take : hasta;
                        int dst = offset + written;
                        for (int k = 0; k < t1; k++) buffer[dst + k] = outQ[qHead + k];
                        if (t1 < take)
                        {
                            int dst2 = dst + t1, resto = take - t1;
                            for (int k = 0; k < resto; k++) buffer[dst2 + k] = outQ[k];
                        }
                        qHead += take; if (qHead >= outQ.Length) qHead -= outQ.Length;
                        qLen -= take; written += take;
                        continue;
                    }
                    if (saliendo)
                    {
                        // Lo que ya estaba leido del origen y aun no salio, tal cual (el fundido ya llego a cero, asi
                        // que la reconstruccion de esas muestras seria ellas mismas). Despues, pase directo.
                        int enBuf = fill * ch, total = enBuf + restoN;
                        while (written < count && saleIdx < total)
                        {
                            buffer[offset + written] = saleIdx < enBuf ? inBuf[saleIdx % ch][saleIdx / ch] : inter[saleIdx - enBuf];
                            saleIdx++; written++;
                        }
                        if (saleIdx < total) break;
                        saliendo = false; stft = false; restoN = 0;
                        if (written < count) { int d = src.Read(buffer, offset + written, count - written); if (d > 0) written += d; }
                        break;
                    }
                    if (!srcEnded && regenObjetivo <= 0f && regen <= 0f && ultimoCero)
                    { saliendo = true; saleIdx = 0; continue; }       // apagado y ya sin nada recreado: salir sin salto
                    if (srcEnded)
                    {
                        long quedan = sourceFrames - emittedFrames;
                        if (quedan <= 0) break;
                        // Cada ventana normal emite Hop cuadros. Al final pueden quedar menos; se procesa
                        // otra ventana solapada y solo se publica lo que realmente pertenecia al origen.
                        for (int c = 0; c < ch; c++) Array.Clear(inBuf[c], fill, Frame - fill);
                        fill = Frame;
                        ProcessFrame((int)Math.Min((long)Hop, quedan));
                        continue;
                    }
                    int need = (Frame - fill) * ch - restoN;         // llenar la ventana de analisis
                    if (need > inter.Length - restoN) need = inter.Length - restoN;
                    int got = src.Read(inter, restoN, need);
                    if (got <= 0)
                    {
                        srcEnded = true;                              // un cuadro que quedo a medias al final no se completa
                        continue;
                    }
                    LimpiaMuestras(inter, restoN, got);   // antes de FFT, solapes y suavizados
                    got += restoN;
                    int frames = got / ch;
                    sourceFrames += frames;
                    if (ch == 2)
                    {   // el caso normal, con los dos arrays sacados FUERA del bucle (dentro, cada muestra
                        // volvia a buscar inBuf[c] en la tabla de arrays y a comprobar sus limites)
                        float[] b0 = inBuf[0], b1 = inBuf[1];
                        for (int f = 0, k = 0; f < frames; f++, k += 2) { b0[fill + f] = inter[k]; b1[fill + f] = inter[k + 1]; }
                    }
                    else
                        for (int f = 0; f < frames; f++)
                            for (int c = 0; c < ch; c++) inBuf[c][fill + f] = inter[f * ch + c];
                    restoN = got - frames * ch;                       // lo que sobra de un cuadro partido: al principio
                    for (int k = 0; k < restoN; k++) inter[k] = inter[frames * ch + k];
                    fill += frames;
                    if (fill >= Frame) ProcessFrame(Hop);
                }
                return written;
            }

            // Pone el STFT en marcha desde donde va el origen. Un Hop de ceros ANTES del audio completa el solape
            // inicial: se procesa, pero no se entrega, y la primera muestra real conserva sus dos ventanas y su
            // ataque. No se pierde ni se repite nada: lo que sale sigue justo donde iba el pase directo.
            private void EmpiezaStft()
            {
                inicioOriginal = corteOriginal != null ? corteOriginal.CuadrosOriginales - retardoOriginal : 0;
                ventanasCorte = 0;
                stft = true; saliendo = false; ultimoCero = false; restoN = 0;
                ventanaImpar = false;
                if (suaveListo != null) for (int c = 0; c < suaveListo.Length; c++) suaveListo[c] = false;
                fill = Hop; firstFrame = true; qHead = 0; qLen = 0;
                srcEnded = false; sourceFrames = 0; emittedFrames = 0;
                for (int c = 0; c < ch; c++)
                { Array.Clear(outAcc[c], 0, Frame); Array.Clear(inBuf[c], 0, Frame); }
            }

            // Procesa UNA ventana completa: FFT -> (detector + regeneracion) -> iFFT -> solape-y-suma.
            // Emite Hop muestras por canal al FIFO y desliza entrada/salida media ventana.
            // ---------- COSECHA DE MATERIAL PARA LA IA ----------
            // Para ENSEÑARLE a la red hacen falta pares "esto queda / estos eran los agudos reales". En un MP3
            // dañado los agudos reales YA NO EXISTEN, asi que solo sirven las canciones que aun los conservan:
            // a esas se les corta el agudo A PROPOSITO y se guarda lo que habia arriba. Todo esto usa las MISMAS
            // funciones que la reproduccion (BuildIaFeatures, Hz, la FFT), asi que el material de entrenamiento
            // coincide EXACTAMENTE con lo que la red vera en vivo: si no, lo aprendido no serviria de nada.
            public SpectralTap(int rateHz, int channels)   // solo analisis: no reproduce, no lee de ninguna fuente
            {
                src = null; ch = channels < 1 ? 1 : channels; rate = rateHz < 8000 ? 44100 : rateHz;
                musicales = new bool[ch]; for (int c = 0; c < ch; c++) musicales[c] = true;
                binHz = (float)rate / Frame;
                re = new float[Frame]; im = new float[Frame];
                ganHoy = new float[Frame / 2];
                fuenteSuave = new float[Frame / 2];
                AudioFftPlan plan = GetAudioFftPlan(Frame);
                win = plan.Window; bitrev = plan.Reverse;
                twCos = plan.Cos; twSin = plan.Sin; twSinNeg = plan.SinNeg;
            }
            public int FrameLen { get { return Frame; } }
            internal bool ReiniciaAnalisis(int rateHz)
            {
                // Solo el constructor de medidas. Jamás resetear aqui el STFT de reproduccion.
                int normal = rateHz < 8000 ? 44100 : rateHz;
                if (src != null || inBuf != null || cortesGrupo != null || corteOriginal != null ||
                    ch != 1 || rate != normal || FrameLen != 2048) return false;
                cutHz = cutLoHz = 0f;
                // AnalyzeFrame sobrescribe re/im completos; las caches de bins son pura geometria.
                return true;
            }
            public float CutHz { get {
                if (cortesGrupo == null) return cutHz; // analizador de cosecha, un canal
                float mayor = 0; for (int i = 0; i < cortesGrupo.Length; i++) mayor = Math.Max(mayor, cortesGrupo[i]);
                return mayor;
            } }
            public float CutLoHz { get {
                if (gravesGrupo == null) return cutLoHz;
                float menor = 0; for (int i = 0; i < gravesGrupo.Length; i++)
                    if (gravesGrupo[i] > 0 && (menor == 0 || gravesGrupo[i] < menor)) menor = gravesGrupo[i];
                return menor;
            } }

            // Analiza UN cuadro (Frame muestras de UN canal) y actualiza el acantilado. Igual que en vivo.
            public void AnalyzeFrame(float[] mono, int off)
            {
                for (int i = 0; i < Frame; i++) { re[i] = mono[off + i] * win[i]; im[i] = 0f; }
                Fft(false);
                DetectCliff();
            }

            // DOS CANALES POR EL PRECIO DE UNA FFT.
            //
            // Esto era, con diferencia, lo mas caro de toda la cadena de sonido: cuatro FFT de 2048 puntos por
            // ventana en estereo (ida y vuelta, por canal), el 73% del coste del audio... y todo ello en el
            // MISMO hilo que dibuja la pantalla, o sea tiempo robado a los cuadros.
            //
            // El truco es viejo y exacto: la musica es una senal REAL, asi que su espectro es simetrico y media
            // FFT compleja se estaba desperdiciando. Metiendo el canal izquierdo en la parte real y el derecho
            // en la imaginaria, UNA sola FFT trae los dos espectros mezclados, y se desenredan con esa misma
            // simetria (ver SeparaCanales). A la vuelta igual: se juntan los dos espectros ya arreglados en uno
            // solo y una sola FFT inversa devuelve los dos canales, uno en la parte real y otro en la imaginaria.
            //
            // Cuatro FFT pasan a ser DOS. No es una aproximacion ni un atajo: da lo mismo que antes salvo el
            // ultimo pelo de redondeo de los flotantes (~1e-7, unas mil veces por debajo del ultimo bit de 16).
            // Con un numero impar de canales, el que sobra va por el camino de siempre.
            private void ProcessFrame(int emitFrames)
            {
                ventanaImpar = !ventanaImpar;   // la copia por bloques corrige la fase segun la paridad de la ventana
                if (!firstFrame)   // la ventana de arranque no recrea nada: no gasta un paso del fundido
                {
                    if (regen < regenObjetivo) regen = Math.Min(regenObjetivo, regen + pasoRegen);
                    else if (regen > regenObjetivo) regen = Math.Max(regenObjetivo, regen - pasoRegen);
                }
                int cn = 0;
                for (; cn + 1 < ch; cn += 2)
                {
                    float[] x0 = inBuf[cn], x1 = inBuf[cn + 1];
                    for (int i = 0; i < Frame; i++) { float w = win[i]; re[i] = x0[i] * w; im[i] = x1[i] * w; }
                    Fft(false);
                    SeparaCanales();             // re/im = espectro del canal par ; reB/imB = el del impar
                    // La ventana de arranque (media ventana de ceros y media de musica) NO mide el acantilado: el
                    // salto de cero a musica en su centro salpica energia hasta 20 kHz y la daba por "completa";
                    // la reconstruccion no empezaba hasta que esa medida falsa se diluia (cientos de ms) y entonces
                    // aparecia de golpe. Se mide desde la primera ventana de musica entera. Y por lo mismo, tampoco las
                    // del final, rellenadas con ceros (srcEnded): el corte seco de la ultima nota salpica igual y
                    // movia el corte con el que se recreaban los ultimos milisegundos.
                    PreparaCorteGrupo(cn, true);
                    canalRegen = cn; if (musicales[cn]) Regenerate();
                    Intercambia(); canalRegen = cn + 1; if (musicales[cn + 1]) Regenerate(); Intercambia();
                    // se vuelven a juntar: parte real = canal par, parte imaginaria = canal impar
                    for (int i = 0; i < Frame; i++) { float t = re[i] - imB[i]; im[i] = im[i] + reB[i]; re[i] = t; }
                    Fft(true);
                    float[] a0 = outAcc[cn], a1 = outAcc[cn + 1];
                    for (int i = 0; i < Frame; i++) { float w = win[i]; a0[i] += re[i] * w; a1[i] += im[i] * w; }
                }
                for (; cn < ch; cn++)            // canal suelto (mono, o un numero impar de canales)
                {
                    float[] xin = inBuf[cn];
                    for (int i = 0; i < Frame; i++) { re[i] = xin[i] * win[i]; im[i] = 0f; }
                    Fft(false);
                    PreparaCorteGrupo(cn, false);
                    canalRegen = cn; if (musicales[cn]) Regenerate();
                    Fft(true);
                    float[] acc = outAcc[cn];
                    for (int i = 0; i < Frame; i++) acc[i] += re[i] * win[i];
                }
                ventanasCorte++;
                if (firstFrame) { emitFrames = 0; firstFrame = false; } // descarta solo el prefijo artificial
                if (emitFrames < 0) emitFrames = 0; else if (emitFrames > Hop) emitFrames = Hop;
                for (int f = 0; f < emitFrames; f++) // la primera mitad ya recibio sus DOS solapes: lista para salir
                    for (int c = 0; c < ch; c++)
                    { int tail = qHead + qLen; if (tail >= outQ.Length) tail -= outQ.Length; outQ[tail] = outAcc[c][f]; qLen++; }
                emittedFrames += emitFrames;
                for (int c = 0; c < ch; c++)
                {
                    Array.Copy(outAcc[c], Hop, outAcc[c], 0, Frame - Hop); Array.Clear(outAcc[c], Frame - Hop, Hop);
                    Array.Copy(inBuf[c], Hop, inBuf[c], 0, Frame - Hop);
                }
                fill = Frame - Hop;
                ultimoCero = regen <= 0f;
            }

            // Desenreda los dos espectros que vienen dentro de una sola FFT. Se apoya en que el espectro de una
            // senal real es simetrico: la mitad de arriba es el reflejo de la de abajo. Cada pareja de bins
            // (k y su reflejo N-k) se lee ENTERA antes de escribir nada, porque las cuatro salidas se calculan
            // con esos mismos dos numeros y se escriben justo encima.
            private void SeparaCanales()
            {
                int n = Frame, h = n >> 1;
                float[] r0 = re, i0 = im, r1 = reB, i1 = imB;
                r1[0] = i0[0]; i1[0] = 0f; i0[0] = 0f;       // el bin 0 y el del medio son su propio reflejo
                r1[h] = i0[h]; i1[h] = 0f; i0[h] = 0f;
                for (int k = 1; k < h; k++)
                {
                    int m = n - k;
                    float ar = r0[k], ai = i0[k], br = r0[m], bi = i0[m];
                    float pr = (ar + br) * 0.5f, pi = (ai - bi) * 0.5f;   // canal par
                    float qr = (ai + bi) * 0.5f, qi = (br - ar) * 0.5f;   // canal impar
                    r0[k] = pr; i0[k] = pi; r0[m] = pr; i0[m] = -pi;
                    r1[k] = qr; i1[k] = qi; r1[m] = qr; i1[m] = -qi;
                }
            }

            // Pone el espectro del otro canal del par en re/im (y viceversa). Son cuatro asignaciones de
            // referencia: asi Regenerate -y todo lo que cuelga de el- trabaja sobre el canal que toca sin
            // enterarse de nada ni copiar un solo numero.
            private void Intercambia() { float[] tr = re, ti = im; re = reB; im = imB; reB = tr; imB = ti; }

            // Cada pareja conserva su medida, sin que el frente gobierne los traseros
            // ni el LFE decida el corte. Con Declip la FFT extra usa PCM ORIGINAL,
            // alineado al retardo real; una de cada cuatro ventanas limita el costo.
            private void PreparaCorteGrupo(int canal, bool pareja)
            {
                int g = canal / 2;
                cutHz = cortesGrupo[g]; cutLoHz = gravesGrupo[g]; corteRecreado = recreadosGrupo[g];
                canalDeteccion = canal; detectPair = pareja;
                if (!firstFrame && !srcEnded && (musicales[canal] || (pareja && musicales[canal + 1])))
                {
                    if (corteOriginal == null) { if (!RocolaOsDseeCorteFijo(this, ref cutHz, ref corteRecreado, binHz)) { DetectCliff(); ActualizaCorte(); } }   // ROCOLA OS g467: (XP) if (corteOriginal == null) { DetectCliff(); ActualizaCorte(); } — el DSEE de agudos_mp3 de la cadena de sonido nueva recrea desde el corte FIJO medido de la cancion, no desde el que sigue a la musica ventana a ventana (RocolaOs/RocolaOs.CadenaNueva.cs); los de XP no tienen corte fijo: false y lo de XP
                    else if ((cutHz <= 0 || (ventanasCorte & 3) == 1) &&
                        corteOriginal.CuadroOriginal(inicioOriginal + sourceFrames, canal, originalRe, originalIm, win))
                    {
                        float[] r = re, i = im, rb = reB, ib = imB;
                        re = originalRe; im = originalIm; reB = originalReB; imB = originalImB;
                        Fft(false); if (pareja) SeparaCanales();
                        DetectCliff(); ActualizaCorte(); VentanasOriginales++;
                        originalRe = re; originalIm = im; originalReB = reB; originalImB = imB;
                        re = r; im = i; reB = rb; imB = ib;
                    }
                }
                cortesGrupo[g] = cutHz; gravesGrupo[g] = cutLoHz; recreadosGrupo[g] = corteRecreado;
                detectPair = false;
            }

            private int Hz(float hz) { int b = (int)(hz / binHz); int ny = Frame / 2; return b < 1 ? 1 : (b > ny - 1 ? ny - 1 : b); }

            // Localiza el "acantilado" del codec: la frecuencia MAS ALTA donde todavia hay energia comparable
            // a la banda media (4-8 kHz). Suavizado entre ventanas para que no baile; en silencio no se mide.
            private double DetectionPower(int k)
            {
                double p = musicales[canalDeteccion] ? re[k] * re[k] + im[k] * im[k] : 0.0;
                if (!detectPair) return p;
                int n = musicales[canalDeteccion] ? 1 : 0;
                if (musicales[canalDeteccion + 1]) { p += reB[k] * reB[k] + imB[k] * imB[k]; n++; }
                return n > 0 ? p / n : 0.0;
            }
            private void DetectCliff()
            {
                int b4 = Hz(4000f), b8 = Hz(8000f);
                if (b8 <= b4 + 4) return;
                double refE = 0; for (int b = b4; b < b8; b++) refE += DetectionPower(b);
                refE /= (b8 - b4);
                if (refE < 1e-10) return;                        // silencio: conservar la medida previa
                // ...O CASI: de 4 a 8 kHz no hay musica, solo lo que la ventana derrama de un grave fuerte (un bajo o un
                // bombo solos, o la pausa entre dos golpes de charles). Ese derrame baja muy despacio hasta 20 kHz, asi
                // que en cada pausa el acantilado "subia" hacia los 20 kHz, el corte con el que se recrea se movia y
                // hasta se dejaba de recrear, por creer la cancion completa. En musica de verdad esta banda queda como
                // mucho a unos 40 dB del cuerpo (100 Hz - 4 kHz) y el derrame de un grave solo, a 52-88 dB (medido): mas
                // de 45 dB por debajo no es musica, y se conserva la medida previa.
                int b1 = Hz(100f); double cuerpo = 0;
                for (int b = b1; b < b4; b++) cuerpo += DetectionPower(b);
                if (refE < cuerpo / (b4 - b1) * 3e-5) return;
                float top = Math.Min(20000f, (Frame / 2) * binHz * 0.94f);
                float found = 0f;
                for (float hz = top - 300f; hz >= 9000f; hz -= 300f)
                {
                    int a = Hz(hz), b = Hz(hz + 300f); if (b <= a) b = a + 1;
                    double e = 0; for (int k = a; k < b; k++) e += DetectionPower(k);
                    e /= (b - a);
                    if (e > refE * 0.002) { found = hz + 300f; break; }   // ~-27 dB de la banda media: aqui sigue VIVO
                }
                if (found <= 0f) found = 9000f;                  // nada vivo arriba de 9k: el corte anda por ahi
                float alfa = corteOriginal == null ? .15f : .478f; // 1-.85^4: misma escala de suavizado temporal
                cutHz = (cutHz <= 0f) ? found : (cutHz * (1-alfa) + found * alfa);
                DetectCliffLow(refE);
            }

            // El acantilado de ABAJO. Muchas grabaciones viejas (y los vinilos pasados a digital) no tienen NADA
            // por debajo de 60-80 Hz: ahi el grave profundo no esta en el archivo, no es que la bocina no lo de.
            // Saber donde empieza a haber grave de verdad sirve para decidir cuanta ayuda necesita cada cancion.
            private float cutLoHz;
            private void DetectCliffLow(double refE)
            {
                float found = 0f;
                for (float hz = 25f; hz <= 140f; hz += 5f)
                {
                    int a = Hz(hz), b = Hz(hz + 5f); if (b <= a) b = a + 1;
                    double e = 0; for (int k = a; k < b; k++) e += DetectionPower(k);
                    e /= (b - a);
                    if (e > refE * 0.02) { found = hz; break; }   // aqui ya hay grave de verdad
                }
                if (found <= 0f) found = 140f;                   // nada vivo por debajo de 140: grabacion muy flaca
                float alfa = corteOriginal == null ? .15f : .478f;
                cutLoHz = (cutLoHz <= 0f) ? found : (cutLoHz * (1-alfa) + found * alfa);
            }






            



            // RE-CREA LA BANDA POR ENCIMA DEL ACANTILADO.
            //
            // CUANTO suena cada parte de la banda nueva (la envolvente) se decide como siempre: la IA propia si hay
            // modelo cargado (rocola_ia.bin) y, si no, la curva clasica (costura empatada y ~-9 dB por octava), las
            // dos sobre lo que daria copiar la octava de abajo. DE DONDE sale el detalle fino, en cambio, ya no es de
            // ahi (23 de septiembre de 2026):
            //
            // Antes cada bin copiaba al de la mitad de su frecuencia (t <- t/2). Dos bins vecinos salian de la MISMA
            // fuente desplazada distinto, y la fase no seguia de una ventana a la siguiente: un tono estable recreado
            // salia con bandas laterales casi tan fuertes como el (medido con un tono de 7 kHz: solo el 54 % de su
            // energia limpia con ventanas de 2048 y el 11 % con las de 4096). Eso se oye como aspereza o tremolo en
            // los agudos recreados de voces, cuerdas y sintetizadores.
            //
            // Ahora se copia por BLOQUES, como el SBR de los codecs AAC: el bloque de la octava bajo el corte sube
            // entero con un desplazamiento CONSTANTE y, como las ventanas avanzan media ventana, un desplazamiento
            // impar cambia de signo en las ventanas impares para que la fase siga de una a otra. Un tono estable sale
            // como UN tono estable. Cada sub-banda (de ~500 Hz, sin cruzar los bordes de las bandas de la IA ni los de
            // los bloques) se escala a la energia que le pide la envolvente, medida sobre cuanto suena la fuente por
            // ahi sin contar picos ni huecos sueltos (ver FuenteSuave), y a la potencia a la que sonaba la copia de
            // antes cuando funcionaba (ver PotenciaDeAntes). Las dos energias de esa PROPORCION son de la misma ventana
            // y se suavizan entre ventanas (~50 ms): quita el temblor de medir con pocos bins sin retrasar un golpe de
            // platillo, que llega en la misma ventana a los dos lados de la proporcion.
            private void Regenerate()
            {
                if (cutHz <= 0f || cutHz >= 19300f) return;      // sin medida aun, o archivo ya completo
                if (regen <= 0f) return;                          // apagandose y ya en cero: la ventana sale tal cual
                int ny = Frame / 2;
                int cut = corteRecreado > 0 ? corteRecreado : (int)(cutHz / binHz);
                if (cut < 64) return;                             // corte absurdamente bajo: no inventar tanto
                mejoro = true;                                    // desde aqui SI se reconstruye: el letrero queda toda la cancion
                int topBin = Math.Min((int)(Math.Min(20500f, ny * binHz * 0.95f) / binHz), Math.Min(2 * cut - 2, ny - 4));
                if (topBin <= cut + 4) return;
                FuenteSuave(cut);                                 // cuanto suena la fuente, sin picos ni huecos: lo usan las dos de abajo
                // La envolvente: la IA propia (aprendida) o, si no hay modelo o no puede, la curva clasica.
                if (!EnvolventeClasica(cut, topBin)) return; RocolaOsDseeEscala(this, ganHoy, cut, topBin);   // ROCOLA OS g562: (XP) if (!((Red ?? NeuralEnv).Loaded && RegenNeural(cut, topBin)) && !EnvolventeClasica(cut, topBin)) return; — el DSEE de agudos_mp3 va solo con su curva fija (sin IA, 28-11-2026) y la escala fija de B3 (29-11-2026)
                CopiaPorBloques(cut, topBin);
            }

            // LA CURVA CLASICA, bin a bin: la costura empatada con colchon (que NUNCA suba) y ~-9 dB por octava, sobre la
            // copia de una octava abajo. false = no hay nada que recrear (la fuente esta muda).
            //
            // LA COSTURA se mide justo DEBAJO de donde empieza la caida del filtro del codec (el mismo borde de arriba
            // del bloque que se copia), no en los 6 bins de justo debajo del corte. El corte medido puede quedar hasta
            // 300 Hz por encima de donde acaba la musica y ahi esos 6 bins estan casi vacios: con el corte ya quieto, la
            // cancion entera se quedaba sin agudos recreados (medido con tono y ruido cortados en 12 kHz: 31 dB menos
            // que antes). Antes lo tapaba, a medias, el propio baile del corte: en algunas ventanas caia mas abajo y los
            // agudos aparecian de golpe (en 4096, una de cada diez ventanas sonaba ~25 dB mas fuerte que las demas).
            private bool EnvolventeClasica(int cut, int topBin)
            {
                double mBelow = 0, mSrc = 0;                      // costura: magnitud media bajo la caida del codec vs banda fuente
                int s1 = cut - Math.Max(2, cut / 32);
                for (int k = s1 - 6; k < s1; k++) mBelow += Math.Sqrt(re[k] * re[k] + im[k] * im[k]);
                int s0 = cut >> 1;
                for (int k = s0; k < s0 + 6; k++) mSrc += Math.Sqrt(re[k] * re[k] + im[k] * im[k]);
                if (mSrc < 1e-9) return false;
                float g = (float)(mBelow / mSrc) * 0.85f;         // empatada con colchon (que la costura NUNCA suba)
                if (g > 1.1f) g = 1.1f;
                if (g <= 1e-6f) return false;
                float step = (float)Math.Pow(10.0, -0.45 / cut);  // ~-9 dB por octava (una octava = cut bins)
                float f = g;
                for (int t = cut; t <= topBin; t++) { ganHoy[t - cut] = f; f *= step; }
                return true;
            }

            // EL CORTE CON EL QUE SE RECREA. El medido baila unos bins de una ventana a otra (en un pasaje callado la
            // energia de arriba baja y parece que corta antes), y cada cambio del corte usado cambia los bloques y su
            // fase. Solo se mueve si el medido se aparta mas de un 2 %.
            private void ActualizaCorte()
            {
                if (cutHz <= 0f) return;
                int medido = (int)(cutHz / binHz);
                if (corteRecreado <= 0 || Math.Abs(medido - corteRecreado) > Math.Max(2, corteRecreado / 50)) corteRecreado = medido;
            }

            // CUANTO SUENA LA FUENTE POR CADA ZONA, SIN PICOS NI HUECOS SUELTOS, en la octava bajo el corte, que es de
            // donde leen la envolvente y los bloques. La proporcion de cada sub-banda compara dos zonas DISTINTAS de la
            // fuente (la de la copia de antes, una octava abajo, y la del bloque), asi que no puede mirar los picos: un
            // tono de 7 kHz, que la copia de antes subia a 14 kHz y la de bloques sube a 13,1, hacia que la escala
            // apagara el tono recreado e inflara hasta el tope el ruido de 14 kHz (con la energia bin a bin) o movia el
            // ruido recreado de alrededor hasta 23 dB (con la energia promediada en media octava). Aqui la octava se
            // parte en 12 bandas de 1/12 de octava, de cada banda se toma su energia media y de cada tres vecinas la
            // del medio (mediana): un tono o un hueco que caiga en una banda no cuenta. Entre los centros de las bandas
            // se interpola. Medido con ese tono (pruebas/dsee.cs, seccion 11): el ruido recreado de alrededor queda a
            // menos de 1 dB del que sale sin el tono. Los bordes van en enteros (2^(i/12) * 1024, redondeado) para que
            // salgan iguales en cualquier procesador.
            private static readonly int[] DozavoDeOctava = { 1024, 1085, 1149, 1218, 1290, 1367, 1448, 1534, 1625, 1722, 1825, 1933, 2048 };
            private void FuenteSuave(int cut)
            {
                // Con cut >= 64 (Regenerate no recrea por debajo) la banda mas estrecha tiene 2 bins: ninguna queda vacia.
                int k0 = cut >> 1;
                int[] e = bordeFuente; double[] m = bandaFuente; float[] v = medFuente, cc = cenFuente;
                for (int i = 0; i < 12; i++) e[i] = (k0 * DozavoDeOctava[i] + 512) >> 10;
                e[12] = cut;
                for (int i = 0; i < 12; i++)
                {
                    double s = 0; for (int k = e[i]; k < e[i + 1]; k++) s += re[k] * re[k] + im[k] * im[k];
                    m[i] = s / (e[i + 1] - e[i]);
                    cc[i] = (e[i] + e[i + 1] - 1) * 0.5f;
                }
                for (int i = 0; i < 12; i++) v[i] = Mediana3(m, i);
                float[] fs = fuenteSuave;
                int j = 0;
                for (int k = k0; k < cut; k++)
                {
                    while (j < 12 && cc[j] <= k) j++;             // j = la primera banda con el centro a la derecha de k
                    fs[k] = j == 0 ? v[0] : (j == 12 ? v[11] : v[j - 1] + (v[j] - v[j - 1]) * ((k - cc[j - 1]) / (cc[j] - cc[j - 1])));
                }
            }
            // La mediana de la banda i y sus dos vecinas (en los extremos, las tres del extremo).
            private static float Mediana3(double[] m, int i)
            {
                int j = i - 1; if (j < 0) j = 0; else if (j > 9) j = 9;
                double a = m[j], b = m[j + 1], c = m[j + 2];
                double med = a > b ? (b > c ? b : (a > c ? c : a)) : (a > c ? a : (b > c ? c : b));
                return (float)med;
            }

            // LA COPIA POR BLOQUES, con la envolvente que dejo ganHoy (ver Regenerate).
            private void CopiaPorBloques(int cut, int topBin)
            {
                int srcLo = cut >> 1;                             // el bloque fuente: desde una octava abajo...
                int srcHi = cut - Math.Max(2, cut / 32);          // ...hasta casi el corte (sin la caida del filtro del codec)
                int largo = srcHi - srcLo;                        // lo que sube cada bloque sobre el anterior
                if (largo < 8) return;
                ArmaSubbandas(cut, topBin, largo);
                int c = canalRegen;
                if (numSuave == null || numSuave.Length < ch) { numSuave = new double[ch][]; denSuave = new double[ch][]; suaveListo = new bool[ch]; }
                double[] ns = numSuave[c], ds = denSuave[c];
                if (ns == null) { ns = numSuave[c] = new double[bordes.Length]; ds = denSuave[c] = new double[bordes.Length]; }
                if (alfaSuave <= 0f) alfaSuave = (float)(1.0 - Math.Exp(-(double)Hop / (0.05 * rate)));
                bool previa = suaveListo[c];
                int nsb = nBordes - 1;
                // 1) La escala de cada sub-banda: la energia que le pide la envolvente sobre la copia de antes, entre la
                //    del bloque (las dos sobre FuenteSuave), al nivel al que sonaba la copia de antes. Se suavizan las DOS
                //    ENERGIAS por separado, no la escala: asi cuentan las ventanas con musica y no las casi mudas, cuya
                //    escala es ruido de medir. Suavizando la escala, una mezcla con charles en corcheas pasada a MP3 de
                //    128 kbps llevaba la escala de los silencios (hasta el tope) al golpe siguiente y sus agudos recreados
                //    salian hasta 40 dB mas fuertes que antes (medido). Y como son energias, el promedio es de POTENCIA,
                //    como el que hacia la copia de antes al sumar ventanas sueltas (suavizar la amplitud quedaba ~1 dB
                //    por debajo cuando la costura baila de una ventana a otra, medido).
                for (int k = 0; k < nsb; k++)
                {
                    int a = bordes[k], b = bordes[k + 1];
                    int d = cut + ((a - cut) / largo) * largo - srcLo;   // desplazamiento de su bloque
                    double eHoy = 0, eBlk = 0;
                    for (int t = a; t < b; t++)
                    {
                        float gh = ganHoy[t - cut];
                        eHoy += fuenteSuave[t >> 1] * gh * gh;
                        eBlk += fuenteSuave[t - d];
                    }
                    if (previa) { ns[k] += (eHoy - ns[k]) * alfaSuave; ds[k] += (eBlk - ds[k]) * alfaSuave; }
                    else { ns[k] = eHoy; ds[k] = eBlk; }
                    float pk = ds[k] > 1e-24 ? (float)(ns[k] / ds[k]) * PotenciaDeAntes : 0f;
                    if (pk > 36f) pk = 36f;                       // (x6 en amplitud) un hueco en la fuente no se infla sin limite
                    ampSub[k] = (float)Math.Sqrt(pk);
                }
                suaveListo[c] = true;
                // 2) La copia, bin a bin: la escala interpolada entre los centros de las sub-bandas de SU bloque, y el
                //    signo que mantiene la fase de una ventana a la siguiente.
                for (int k = 0; k < nsb; k++)
                {
                    int a = bordes[k], b = bordes[k + 1];
                    int r = (a - cut) / largo, d = cut + r * largo - srcLo;
                    float signo = ((d & 1) == 1 && ventanaImpar) ? -regen : regen;   // con el fundido de encendido (1 = tal cual)
                    float centro = (a + b - 1) * 0.5f;
                    bool conAnt = k > 0 && (bordes[k - 1] - cut) / largo == r;        // la sub-banda de antes es del mismo bloque
                    bool conSig = k + 1 < nsb && (bordes[k + 1] - cut) / largo == r;  // y la de despues
                    float cAnt = conAnt ? (bordes[k - 1] + a - 1) * 0.5f : 0f;
                    float cSig = conSig ? (b + bordes[k + 2] - 1) * 0.5f : 0f;
                    for (int t = a; t < b; t++)
                    {
                        float g = ampSub[k];
                        if (t < centro && conAnt) g = ampSub[k - 1] + (ampSub[k] - ampSub[k - 1]) * ((t - cAnt) / (centro - cAnt));
                        else if (t > centro && conSig) g = ampSub[k] + (ampSub[k + 1] - ampSub[k]) * ((t - centro) / (cSig - centro));
                        float fr = g * signo;
                        int s = t - d;                            // fuente: siempre bajo el corte (contenido real)
                        re[t] += re[s] * fr; im[t] += im[s] * fr;
                        int m = Frame - t;                        // espejo (frecuencias negativas): la señal sigue siendo real
                        re[m] = re[t]; im[m] = -im[t];
                    }
                }
            }

            // Las sub-bandas de la copia: bordes en el corte, al empezar cada bloque, en las bandas de la IA (las mismas
            // de RegenNeural y MakePair) y, si quedan anchas, partidas en trozos de ~500 Hz. Se rehacen solo si cambia
            // el corte, y entonces se olvida el suavizado, que era de otras sub-bandas.
            private void ArmaSubbandas(int cut, int topBin, int largo)
            {
                if (cut == bordesCorte && topBin == bordesTop && largo == bordesLargo) return;
                bordesCorte = cut; bordesTop = topBin; bordesLargo = largo;
                if (suaveListo != null) for (int c = 0; c < suaveListo.Length; c++) suaveListo[c] = false;
                if (marcas == null) marcas = new int[64];
                int n = 0, fin = topBin + 1;
                marcas[n++] = cut; marcas[n++] = fin;
                for (int p = cut + largo; p < fin && n < marcas.Length; p += largo) marcas[n++] = p;
                float fc = cut * binHz, top = topBin * binHz;
                for (int j = 1; j < 12 && n < marcas.Length; j++)
                {
                    int e = Hz(fc * (float)Math.Pow(top / fc, j / 12.0));
                    if (e > cut && e < fin) marcas[n++] = e;
                }
                Array.Sort(marcas, 0, n);
                int w = Math.Max(4, (int)(500f / binHz));
                nBordes = 0;
                for (int i = 0; i < n; i++)
                {
                    int e = marcas[i];
                    if (nBordes > 0 && e <= bordes[nBordes - 1]) continue;   // repetido
                    if (nBordes > 0)
                    {
                        int prev = bordes[nBordes - 1], ancho = e - prev, partes = (ancho + w - 1) / w;
                        for (int p = 1; p < partes && nBordes < bordes.Length - 1; p++) bordes[nBordes++] = prev + ancho * p / partes;
                    }
                    if (nBordes < bordes.Length) bordes[nBordes++] = e;
                }
            }

            // FFT radix-2 iterativa en sitio (tablas precalculadas). inverse=true incluye la escala 1/N.
            //
            // Es lo mas caro del reconstructor, y el bucle de mas adentro se recorre unas once mil veces por
            // cada FFT. Dos detalles que ahi dentro cuestan:
            //   - el signo del seno depende de si es ida o vuelta, y se estaba decidiendo EN CADA VUELTA del
            //     bucle. Ahora hay una segunda tabla con el seno ya cambiado de signo y se elige UNA vez.
            //   - los arreglos se leian del objeto en cada acceso. Sacados a variables locales, el traductor
            //     puede dejarlos en registros y ademas se ahorra comprobar sus limites tantas veces.
            private void Fft(bool inverse)
            {
                int n = Frame;
                float[] r = re, m = im;
                int[] br = bitrev;
                for (int i = 0; i < n; i++)
                {
                    int j = br[i];
                    if (j > i) { float t = r[i]; r[i] = r[j]; r[j] = t; t = m[i]; m[i] = m[j]; m[j] = t; }
                }
                float[] tc = twCos, ts = inverse ? twSin : twSinNeg;
                for (int size = 2; size <= n; size <<= 1)
                {
                    int half = size >> 1, tstep = n / size;
                    for (int i = 0; i < n; i += size)
                    {
                        int k = 0;
                        for (int j = i; j < i + half; j++, k += tstep)
                        {
                            float wr = tc[k], wi = ts[k];
                            int b = j + half;
                            float rb = r[b], mb = m[b];
                            float tr = rb * wr - mb * wi;
                            float ti = rb * wi + mb * wr;
                            r[b] = r[j] - tr; m[b] = m[j] - ti;
                            r[j] += tr; m[j] += ti;
                        }
                    }
                }
                if (inverse)
                {
                    float sc = 1f / n;
                    for (int i = 0; i < n; i++) { r[i] *= sc; m[i] *= sc; }
                }
            }
        }

        // Convierte flotante -> 16 bits con DITHER TPDF. El truncado directo (SampleToWaveProvider16) mete
        // distorsion de cuantizacion en pasajes MUY silenciosos (finales de cancion, colas de reverb): el
        // ultimo bit "escalona" la senal y suena a aspereza. El dither triangular de +-1 LSB convierte ese
        // error en un ruido de fondo parejo e inaudible (mucho mas natural, es lo que hace un CD bien
        // masterizado). Redondea en vez de truncar. ~4 operaciones por muestra. (En HD, WASAPI sale en
        // flotante puro y no pasa por aqui; esto ayuda a la salida WaveOut de 16 bits de XP y al respaldo.)
        private sealed class DitherWaveProvider16 : NAudio.Wave.IWaveProvider
        {
            private readonly NAudio.Wave.ISampleProvider src;
            private readonly NAudio.Wave.WaveFormat fmt;
            private float[] fbuf;
            private uint rs;   // estado xorshift para el dither (mas barato que System.Random)
            public DitherWaveProvider16(NAudio.Wave.ISampleProvider s)
            {
                src = s;
                fmt = FormatoAudio.Pcm(s.WaveFormat.SampleRate, 16, s.WaveFormat.Channels, FormatoAudio.Mascara(s.WaveFormat));
                rs = (uint)Environment.TickCount | 1u;   // semilla != 0 (xorshift no arranca en 0)
            }
            // Un uniforme [0,1) barato (xorshift32). Dos restados = dither TRIANGULAR (TPDF), estadisticamente
            // identico a Random.NextDouble (media 0, varianza 1/6, rango +/-1) pero ~1.5x mas rapido: y esto
            // corre en CADA muestra de 16 bits, SIEMPRE, en el fierro modesto de la rocola.
            private float NextUni() { rs ^= rs << 13; rs ^= rs >> 17; rs ^= rs << 5; return (rs >> 8) * (1f / 16777216f); }
            public NAudio.Wave.WaveFormat WaveFormat { get { return fmt; } }
            public int Read(Span<byte> destino) { return Puente.LeeBytes(Read, destino); }   // NAudio 3 (Puente.cs)
            public int Read(byte[] buffer, int offset, int count)
            {
                int need = count / 2;                                  // muestras de 16 bits que caben
                if (fbuf == null || fbuf.Length < need) fbuf = new float[need];
                int got = src.Read(fbuf, 0, need);
                int bo = offset;
                for (int i = 0; i < got; i++)
                {
                    // dos uniformes restados = distribucion TRIANGULAR en (-1..1) LSB: el dither correcto
                    // para 16 bits (decorrelaciona el error, sin modular su volumen con la senal).
                    float d = NextUni() - NextUni();
                    float x = fbuf[i] * 32767f + d;
                    int q = (int)Math.Floor(x + 0.5f);                 // redondeo (no truncado)
                    if (q > 32767) q = 32767; else if (q < -32768) q = -32768;
                    buffer[bo++] = (byte)(q & 0xFF);
                    buffer[bo++] = (byte)((q >> 8) & 0xFF);
                }
                return got * 2;
            }
        }




        // FUNDIDO de SALIDA (fade suave al TERMINAR cada cancion): baja el volumen suave en vez de cortar en
        // seco, para que el paso al siguiente tema no sea un tajo. NO lleva fundido de ENTRADA a proposito:
        // arrancar desde silencio se oia "bajo" al principio en la rocola. NO solapa dos canciones (un crossfade
        // con solape pediria rehacer el motor y arriesgar la fiabilidad del negocio). Va al FINAL de la cadena
        // (tras el limitador); la medicion de volumen no se ve afectada (va antes, en LevelTap). Lineal = sin clics.
        private sealed class FadeProvider : NAudio.Wave.ISampleProvider
        {
            private readonly NAudio.Wave.ISampleProvider src;
            private readonly int ch;
            private readonly long fadeFrames;    // frames de rampa del fundido de salida
            private long totalFrames;            // frames totales (0 = desconocido o muy corta: sin fundido de salida)
            private long pos;                    // frames ya entregados
            private int canal;                   // canal de la muestra siguiente dentro del cuadro 'pos' (0 = cuadro entero)
            // RELEVO SIN PAUSA a la pista siguiente del MISMO disco: el fundido se quita si aun no empezo (un disco
            // continuo tiene que seguir continuo). 0 = normal, 1 = quitado a tiempo, 2 = ya empezo y se termina.
            private int estadoFundido;
            // FUNDIDO DE ENTRADA (decima tanda, 12-10-2026). La cancion entraba de golpe: si su primera muestra no es
            // cero (un tema cortado de un disco en vivo, una retomada a media cancion) la bocina pasa de cero a donde va la
            // onda en una muestra y se oye un golpe seco. Ahora entra en una curva de 5 ms (inaudible en el ataque: es lo
            // que hace cualquier editor de audio en un corte) o de 0,3 s si se retoma a media cancion. Empieza donde
            // empieza la musica, despues del cebado de la cadena (sus primeros cuadros son ceros). La pista siguiente del
            // mismo disco que sigue sin corte no lleva entrada (SinEntrada): un disco continuo sigue continuo.
            private readonly long entradaDesde, entradaHasta;
            private int sinEntrada;
            internal const double EntradaSeg = 0.005, EntradaRetomadaSeg = 0.3;
            internal void SinEntrada() { System.Threading.Interlocked.Exchange(ref sinEntrada, 1); }
            // true: la cancion acaba entera, quitado ahora o ya antes (si la siguiente se retiro y se vuelve a preparar,
            // SiguienteConElInterruptor). false: el fundido ya empezo y se termina.
            internal bool Quita() { return System.Threading.Interlocked.CompareExchange(ref estadoFundido, 1, 0) != 2; }
            public FadeProvider(NAudio.Wave.ISampleProvider s, long total, double fadeSec) : this(s, total, fadeSec, 0, 0) { }
            public FadeProvider(NAudio.Wave.ISampleProvider s, long total, double fadeSec, long musicaDesde, double entradaSec)
            {
                src = s; ch = Math.Max(1, s.WaveFormat.Channels);
                int rate = s.WaveFormat.SampleRate; if (rate < 8000) rate = 44100;
                fadeFrames = (long)(fadeSec * rate); if (fadeFrames < 1) fadeFrames = 1;
                totalFrames = total;
                if (totalFrames > 0 && totalFrames < fadeFrames * 4) totalFrames = 0;   // cancion muy corta: sin fundido de salida
                entradaDesde = Math.Max(0L, musicaDesde);
                entradaHasta = entradaSec > 0 ? entradaDesde + Math.Max(1L, (long)(entradaSec * rate)) : entradaDesde;
            }
            public NAudio.Wave.WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // ROCOLA OS g638: (XP) return Puente.Lee(Read, destino); — (30-11-2026, rendimiento) el delegado de la lectura se guarda en un campo: sin reservar uno nuevo en cada lectura del hilo del sonido
            public int Read(float[] buffer, int offset, int count)
            {
                int n = src.Read(buffer, offset, count);
                if (n <= 0) return n;
                // UN CUADRO PARTIDO (24-10-2026). La cuenta iba por cuadros enteros (n / ch): una lectura que dejaba un cuadro a medias
                // no avanzaba la posicion y las siguientes iban con los canales corridos. Leida de a una muestra, la entrada de 5 ms
                // caia en medio de la cancion (un hueco de hasta -6 dB) y el fundido de salida llegaba tarde. Entonces se sigue
                // muestra a muestra, sabiendo el cuadro y el canal de cada una; con cuadros enteros, el camino de siempre.
                if (canal != 0 || n % ch != 0) { MuestraAMuestra(buffer, offset, n); return n; }
                int frames = n / ch;
                if (pos < entradaHasta && System.Threading.Thread.VolatileRead(ref sinEntrada) == 0) Entrada(buffer, offset, frames);
                // Fuera de los ultimos segundos no hay nada que hacer, y eso es TODA la cancion menos el final.
                // Antes se recorria muestra a muestra igualmente para acabar multiplicando por uno.
                if (totalFrames <= 0 || pos + frames <= totalFrames - fadeFrames) { pos += frames; return n; }
                if (System.Threading.Interlocked.CompareExchange(ref estadoFundido, 2, 0) == 1) { pos += frames; return n; }   // quitado a tiempo
                for (int f = 0; f < frames; f++)
                {
                    long rem = totalFrames - (pos + f);                                 // frames que faltan para el final
                    if (rem >= fadeFrames) continue;
                    float g = (rem <= 0) ? 0f : (float)((double)rem / fadeFrames);      // fundido de SALIDA
                    int bi = offset + f * ch; for (int c = 0; c < ch; c++) buffer[bi + c] *= g;
                }
                pos += frames;
                return n;
            }
            // Lo mismo que Read y Entrada, una muestra cada vez: la de entrada y luego la de salida, cada una del cuadro de su muestra.
            private void MuestraAMuestra(float[] buffer, int offset, int n)
            {
                bool entra = System.Threading.Thread.VolatileRead(ref sinEntrada) == 0;
                double largo = entradaHasta - entradaDesde + 1;
                for (int i = 0; i < n; i++)
                {
                    long p = pos;
                    if (entra && p < entradaDesde) buffer[offset + i] = 0f;   // el cebado: silencio exacto (ver Entrada)
                    else if (entra && p < entradaHasta)
                        buffer[offset + i] *= (float)(0.5 - 0.5 * Math.Cos(Math.PI * (p - entradaDesde + 1) / largo));
                    if (totalFrames > 0 && totalFrames - p < fadeFrames
                        && System.Threading.Interlocked.CompareExchange(ref estadoFundido, 2, 0) != 1)
                    {
                        long rem = totalFrames - p;
                        buffer[offset + i] *= (rem <= 0) ? 0f : (float)((double)rem / fadeFrames);
                    }
                    if (++canal == ch) { canal = 0; pos++; }
                }
            }
            // Media onda de coseno: arranca sin escalon y llega a uno sin quiebre.
            // EL CEBADO, EN SILENCIO EXACTO (24-10-2026). Antes de la musica solo hay el retardo de la cadena: ceros, salvo los ecos previos
            // de lo que lee por delante (la pre-oscilacion del realce, el eco de la banda que recrea el DSEE y, desde que el grave en mono es
            // de fase lineal, el del grave del lado, hasta 15 ms). En el relevo sin pausa ese cebado se descarta; en la primera cancion despues
            // de un silencio sonaba antes de la musica. Ahora sale en cero.
            private void Entrada(float[] buffer, int offset, int frames)
            {
                double largo = entradaHasta - entradaDesde + 1;
                for (int f = 0; f < frames; f++)
                {
                    long p = pos + f;
                    if (p < entradaDesde) { int bz = offset + f * ch; for (int c = 0; c < ch; c++) buffer[bz + c] = 0f; continue; }   // el cebado de la cadena
                    if (p >= entradaHasta) break;
                    float g = (float)(0.5 - 0.5 * Math.Cos(Math.PI * (p - entradaDesde + 1) / largo));
                    int bi = offset + f * ch; for (int c = 0; c < ch; c++) buffer[bi + c] *= g;
                }
            }
        }


    }
}
