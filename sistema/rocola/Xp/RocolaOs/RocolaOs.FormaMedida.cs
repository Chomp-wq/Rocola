// (la 55, B6, 14-12-2026) LA FORMA DE LAS COPIAS DESDE LA MEDIDA: cada MP3 se leia entero DOS veces de fondo, la medida nueva (RocolaOsMideCancion)
// y, si tiene pareja de nombre, las copias repetidas (RocolaOsFormaDe: la energia de cada medio segundo, en el paso 3 de la pasada completa). En el
// bar son 45 879 candidatas: una lectura entera de mas por cada una (lo que tarda en descomprimirse una cancion en el A4, unas 46 000 veces).
// Ahora:
//   1. LA MEDIDA CUENTA LA FORMA DE PASO, sin leer nada mas: lo que sale de su apertura (la misma de RocolaOsFormaDe: coma flotante, sin huecos,
//      con la tapa de su ficha) pasa por RocolaOsFormaFuente antes de convertirse a 44,1 kHz, y RocolaOsFormaCuenta suma lo mismo que
//      RocolaOsFormaDe, muestra por muestra y en el mismo orden (da exactamente los mismos numeros). Solo para las que las copias esperan
//      (RocolaOsCopias.QuiereForma: con pareja de nombre y sin forma), y solo si la lectura llego al final del archivo.
//   2. LAS COPIAS YA NO LEEN LA FORMA DE UNA QUE AUN NO TIENE MEDIDA (en ninguna cadena): sin medida, la pareja se queda «por medir» de todos
//      modos (Compara pide las dos medidas antes de mirar la forma), asi que leerla antes no cambia ningun veredicto. Se queda esperando y, cuando
//      llega su medida (Tocada), el hilo de las copias toma la forma que dejo esa medida; si no dejo (una medida en vivo, la de antes de saber los
//      grupos), la lee entonces, como antes.
// No cambia nada de lo que se ve o se oye: las mismas parejas, el mismo veredicto, la misma copia que suena. Lo que si cambia: el «con_forma» de
// la bitacora de las copias crece al paso de la medida (antes, en la primera pasada completa). Las que ya tienen su forma en rocola_copias.txt
// no se vuelven a leer (como antes). Lo que NO toca (sigue leyendo aparte, y por que): los huecos (tres trozos de 384 KB, unos 85 ms: su
// veredicto se usa al sonar y no puede esperar a la medida) y las letras (la etiqueta USLT, unos 20 ms: la busqueda las usa ya).
// La prueba: `rocola-xp --prueba-forma-medida` (RocolaOs.FormaMedidaPrueba.cs).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    // LA CUENTA DE LA FORMA mientras otra lectura pasa por el audio: la misma suma de RocolaOsFormaDe (los dos canales al cuadrado, en double, par
    // por par y en el mismo orden; un tramo cada medio segundo de la frecuencia del archivo; las mismas decimas de dB)
    internal sealed class RocolaOsFormaCuenta
    {
        internal const int MaxTramos = 20000;   // (el mismo tope de RocolaOsFormaDe: mas de 2 h y media; esa la lee como antes)
        private readonly bool vale;
        private readonly long porTramo;
        private readonly List<short> l = new List<short>(1024);
        private double e; private long n;
        private bool haySuelta; private float suelta;   // (una lectura que acabara a medio par: el otro canal llega en la siguiente)
        private bool demasiado, rota;
        internal bool Fin;   // la lectura llego al final del archivo
        internal RocolaOsFormaCuenta(int tasa, int canales)
        {
            vale = canales == 2 && tasa >= 8000;
            porTramo = (long)Math.Round(RocolaOsCopias.TramoSeg * tasa);
        }
        internal void Procesa(float[] b, int desde, int cuantos)
        {
            if (!vale || demasiado || rota || cuantos <= 0) return;
            int i = desde, hasta = desde + cuantos;
            if (haySuelta) { Suma(suelta, b[i]); i++; haySuelta = false; }
            for (; i + 1 < hasta; i += 2) Suma(b[i], b[i + 1]);
            if (i < hasta) { suelta = b[i]; haySuelta = true; }
        }
        private void Suma(float a, float c)
        {
            double x = a, y = c; e += x * x + y * y;
            if (++n == porTramo) { l.Add(Form1.Decimas(e, n)); e = 0; n = 0; if (l.Count > MaxTramos) demasiado = true; }
        }
        // la lectura salto a otro punto (no pasa al medir): lo contado ya no es el archivo de corrido
        internal void Rompe() { rota = true; }
        // la forma, o null si no vale: no es estereo de 8 kHz o mas, no llego al final, salto, o es de mas de 2 h y media
        internal short[] Forma()
        {
            if (!vale || !Fin || demasiado || rota) return null;
            List<short> r = new List<short>(l);
            if (n > porTramo / 2) r.Add(Form1.Decimas(e, n));
            return r.ToArray();
        }
    }

    public partial class Form1
    {
        // lo que sale de la apertura de la medida, de paso por la cuenta de la forma (como RocolaOsMiraFuente con el analisis)
        private sealed class RocolaOsFormaFuente : IAudioSource
        {
            private readonly IAudioSource s; private readonly RocolaOsFormaCuenta c;
            internal RocolaOsFormaFuente(IAudioSource origen, RocolaOsFormaCuenta cuenta) { s = origen; c = cuenta; }
            public WaveFormat WaveFormat { get { return s.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)
            public int Read(float[] buffer, int offset, int count)
            {
                int n = s.Read(buffer, offset, count);
                if (n > 0) c.Procesa(buffer, offset, n);
                else if (count > 0) c.Fin = true;
                return n;
            }
            public float Volume { set { s.Volume = value; } }
            public TimeSpan CurrentTime { get { return s.CurrentTime; } }
            public TimeSpan TotalTime { get { return s.TotalTime; } }
            public void Salta(TimeSpan donde) { c.Rompe(); s.Salta(donde); }
            public void Dispose() { s.Dispose(); }
        }
    }

    internal static partial class RocolaOsCopias
    {
        // ---------------------------------------------------------------- (la 55, B6) las que esperan su medida para tener forma
        // sus rutas, para la medida (la pasada completa las pone; el conjunto se reemplaza entero, nunca se cambia)
        private static HashSet<string> sinForma;
        // las mismas (solo el hilo de las copias): se vuelven a mirar si cambia la tabla de medidas entera (TocadaTodo) o se llena la cola
        private static readonly List<Rec> esperan = new List<Rec>();
        private static int esperanN, miraEsperan;
        internal static long FormasDejadas, FormasTomadas, FormasLeidas;   // (la cuenta: «vivo» y la prueba)
        // ¿la medida que va a empezar cuenta de paso la forma de esta? (en el hilo de la medida)
        internal static bool QuiereForma(string ruta)
        {
            if (ruta == null || !Va) return false;
            HashSet<string> s = Volatile.Read(ref sinForma);
            return s != null && s.Contains(ruta);
        }

        // LAS FORMAS QUE DEJO LA MEDIDA (con el sello del archivo al medirlo), hasta que el hilo de las copias las recoge; pocas
        private sealed class FormaDejada { internal long Largo, Creada, Escrita; internal short[] Forma; }
        private static readonly ConcurrentDictionary<string, FormaDejada> dejadas = new ConcurrentDictionary<string, FormaDejada>(StringComparer.Ordinal);
        internal const int DejadasMax = 256;
        internal static void DejaForma(string ruta, long largo, long creada, long escrita, short[] forma)
        {
            if (ruta == null || forma == null) return;
            if (dejadas.Count >= DejadasMax && !dejadas.ContainsKey(ruta)) return;   // (nadie las recoge: no se acumulan; esa se lee como antes)
            dejadas[ruta] = new FormaDejada { Largo = largo, Creada = creada, Escrita = escrita, Forma = forma };
            Interlocked.Increment(ref FormasDejadas);
        }
        // la forma que dejo la medida de este archivo con este mismo sello (se quita aunque no valga), o null
        internal static short[] TomaForma(string ruta, long largo, long creada, long escrita)
        {
            FormaDejada f;
            if (ruta == null || !dejadas.TryRemove(ruta, out f)) return null;
            if (f.Largo != largo || f.Creada != creada || f.Escrita != escrita) return null;   // (el archivo cambio: no vale)
            Interlocked.Increment(ref FormasTomadas);
            return f.Forma;
        }
        internal static int Dejadas { get { return dejadas.Count; } }

        // (para las pruebas) leer la forma de un archivo: la de siempre
        internal static Func<string, Func<bool>, short[]> LeeFormaFn = (r, c) => Form1.RocolaOsFormaDe(r, c);
        // ¿tiene medida en alguna cadena? (sin ella no se compara: su forma puede esperar)
        private static bool TieneMedida(Rec r) { return ValidaFn(r.Ruta, 'A') != null || ValidaFn(r.Ruta, 'B') != null; }

        private static bool aplazadas;   // (29-12-2026, solo el hilo de las copias) alguna se dejo para cuando la rocola este libre
        private static void Retoma() { if (aplazadas && !RocolaOsMedidaLibre.Aplaza()) { aplazadas = false; Volatile.Write(ref miraEsperan, 1); } }

        // LA FORMA QUE LE TOCA a una con pareja de nombre que aun no tiene: la que dejo su medida; ninguna todavia ('espera': no tiene medida en
        // ninguna cadena); o leida ahora, como antes ('leida'; null: no se pudo leer)
        internal static short[] FormaPara(Rec r, bool sinMedidaEspera, out bool espera, out bool leida)
        {
            espera = leida = false;
            short[] f = TomaForma(r.Ruta, r.Largo, r.Creada, r.Escrita);
            if (f != null) return f;
            if (sinMedidaEspera && !TieneMedida(r)) { espera = true; return null; }
            // (29-12-2026) leer una cancion entera que nadie pidio: solo con la rocola libre; si se usa a media lectura, se deja y se vuelve a intentar
            if (RocolaOsMedidaLibre.Aplaza()) { espera = true; aplazadas = true; return null; }
            leida = true;
            bool cortada = false;
            short[] l = LeeFormaFn(r.Ruta, delegate { return parar || (cortada = RocolaOsMedidaLibre.Aplaza()); });
            if (l == null && cortada) { espera = true; aplazadas = true; leida = false; }
            return l;
        }
        // le pone la forma (como el paso 3 de antes); true si se queda esperando su medida
        private static bool PonForma(Rec r, bool sinMedidaEspera)
        {
            bool espera, leida;
            short[] f = FormaPara(r, sinMedidaEspera, out espera, out leida);
            if (espera) return true;
            if (leida) Interlocked.Increment(ref FormasLeidas);
            if (f == null) { r.Forma = new short[0]; return false; }   // (no se pudo leer: sin forma, no se junta)
            r.Forma = f; Escribe(r);
            if (leida) Thread.Sleep(PausaFormaMs);   // (la pausa de antes, solo despues de leer)
            return false;
        }
        // (la pasada completa, despues del paso 3) las que esperan su medida; las formas dejadas de otras ya no las recoge nadie
        private static void Esperan(List<Rec> l, HashSet<string> s)
        {
            esperan.Clear(); esperan.AddRange(l); Volatile.Write(ref esperanN, l.Count);
            Volatile.Write(ref sinForma, s);
            foreach (string k in dejadas.Keys) if (!s.Contains(k)) dejadas.TryRemove(k, out _);
        }

        // las rutas que esperaban su medida y ya la tienen (Tocada); el hilo de las copias las recoge en cada vuelta
        private static readonly ConcurrentQueue<string> medidasNuevas = new ConcurrentQueue<string>();
        private static int medidasNuevasN;
        private const int MedidasNuevasMax = 4096;
        private static void LlegoMedida(string ruta)
        {
            HashSet<string> s = Volatile.Read(ref sinForma);
            if (s == null || ruta == null || !s.Contains(ruta)) return;
            if (Interlocked.Increment(ref medidasNuevasN) > MedidasNuevasMax) { Interlocked.Decrement(ref medidasNuevasN); Volatile.Write(ref miraEsperan, 1); return; }   // (llena: se miran todas)
            medidasNuevas.Enqueue(ruta);
        }
        // en el hilo de las copias, despues de la pasada completa y antes de las parejas: la forma de las que esperaban su medida y ya la tienen
        private static void FormasDeMedidasNuevas()
        {
            HashSet<string> g = Volatile.Read(ref enGrupos);
            string ruta;
            while (!parar && medidasNuevas.TryDequeue(out ruta))
            {
                Interlocked.Decrement(ref medidasNuevasN);
                Rec r;
                if (g == null || !g.Contains(ruta) || !recs.TryGetValue(ruta, out r) || r.Forma != null) { dejadas.TryRemove(ruta, out _); continue; }
                if (!PonForma(r, false)) Interlocked.Decrement(ref esperanN);
            }
            if (parar || Interlocked.Exchange(ref miraEsperan, 0) == 0) return;
            // la tabla de medidas cambio entera (se cargo, se compacto, se quitaron medidas) o la cola se lleno: todas las que esperan
            List<Rec> siguen = new List<Rec>();
            foreach (Rec r in esperan)
            {
                if (parar) return;
                if (r.Forma != null || g == null || !g.Contains(r.Ruta)) continue;
                if (TieneMedida(r)) { if (PonForma(r, false)) siguen.Add(r); else Interlocked.Increment(ref VersionCopias); continue; }
                siguen.Add(r);
            }
            esperan.Clear(); esperan.AddRange(siguen); Volatile.Write(ref esperanN, siguen.Count);
        }
    }
}
