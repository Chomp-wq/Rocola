// ROCOLA OS (la 57, 16-12-2026): LAS TECNICAS AL MOMENTO. El dueno, al ver que una tecnica cambiada desde el celular valia desde la siguiente
// cancion: «Investiga la forma de que funcione en tiempo real, eso es muy ineficiente para hacer pruebas». Y todo lo de la 57 es «del celular».
//
// POR QUE VALIAN DESDE LA SIGUIENTE: cada pieza de la cadena se arma UNA vez, al empezar la cancion (RocolaOs.CadenaNueva.cs, RocolaOsArmaNueva), con
// lo que dicen los ajustes en ese momento. Cambiar un ajuste no tocaba lo que ya estaba armado.
//
// LO QUE SE HACE AHORA (RocolaOsVivoTramo): un tramo de la cadena va «envuelto». Lo que entra al tramo se guarda en un anillo (los ultimos segundos)
// y la pieza de siempre lee de ahi exactamente lo mismo, con las mismas lecturas, que si leyera del origen: mientras nadie cambia nada, lo que sale es
// BIT A BIT lo de antes. Cuando el dueno cambia una tecnica (desde Ctrl+F3 o desde el celular: los dos pasan por RocolaOsBillar2.Precalienta, que
// sube RocolaOsVivo.Version), en un hilo de fondo se arma la pieza nueva con los ajustes nuevos (el diseno del filtro puede tardar; el hilo del
// sonido nunca espera). Al estar lista, el hilo del sonido la pone a leer desde medio segundo ANTES de lo que esta sonando (lo que tiene el anillo),
// tira ese medio segundo (asi sus filtros ya van «calientes"), y pasa de la vieja a la nueva en una rampa lineal de 0,3 s (la misma mezcla que usa
// «Escuchar con o sin la correccion»): sin corte, sin silencio y sin escalon.
//
// LOS TRAMOS ENVUELTOS (solo al sonar; la medida de fondo, Midiendo, arma como siempre):
//   el zumbido (la 23: 2 muescas o 6), A y B, solo en las canciones con zumbido medido;
//   el tono parejo (la 25), A y B;
//   el tramo del billar (la 3, la 11 y todo lo de la curva del billar: paso alto, inclinacion, claridad, afinacion, bajo virtual), B;
//   las tecnicas 4, 5 y 1 (con el grado de la 1), B.
// La 9 (el retraso de un canal) ya valia al momento. La 10 (el tope): al bajarlo, la ganancia de la cancion que suena baja al momento (en 20 ms, como
// cuando el dueno sube el ecualizador); al quitarlo o subirlo, la cancion que suena se queda como iba y la siguiente ya sale con su ganancia.
// LO QUE NO CAMBIA A MEDIA CANCION: la ganancia (el volumen medido de cada cancion se midio con lo de antes; la que sigue ya sale con la medida nueva)
// y el disco continuo: si se cambia una tecnica en un disco sin pausas, la union con la pista siguiente empieza de cero (como entre dos discos).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsVivo
    {
        internal static int Version;                         // sube con cada cambio de una tecnica (RocolaOsBillar2.Precalienta)
        internal static void Cambio() { Interlocked.Increment(ref Version); }
        internal const double PasoSeg = 0.3, CalientaSeg = 0.5;
        internal static long Cambios, Fallos;                // (la vista y las pruebas)
        internal static bool Apagado;                        // (las pruebas: armar como antes, sin envolver)
        internal const int HolguraBillar = 65536;            // lo que el tramo del billar lee por delante, de sobra (su N es de 8 192 a 44,1 kHz)
        internal const int HolguraPieza = 4096;
    }

    // UN TRAMO QUE SE PUEDE CAMBIAR MIENTRAS SUENA (ver arriba). 'arma(entrada, primera)': primera = true, al armar la cancion (en el hilo de la
    // pantalla: puede anotar en la receta); false, en el hilo de fondo con los ajustes nuevos (no anota nada). 'firma': un texto corto con los ajustes
    // que usa el tramo; si no cambia, no se arma nada.
    internal sealed class RocolaOsVivoTramo : ISampleProvider
    {
        private readonly ISampleProvider src;
        private readonly int ch, tasa;
        private readonly string nombre;
        private readonly Func<string> firma;
        private readonly Func<ISampleProvider, bool, ISampleProvider> arma;
        private readonly float[] hist; private readonly long histLen;   // el anillo (muestras)
        private long fin;                                                // muestras leidas del origen desde el principio
        private bool acabo;
        private float[] tmp = new float[0], mezcla = new float[0], calienta;
        private ISampleProvider actual, vieja;
        private Lector lecAct, lecVieja;
        private long salidos, fadeHecho, fadeLargo;
        private int visto, pidiendo, sinMargen;
        internal bool PruebaSinMargen;                                   // (--prueba-sonido59b)
        private string firmaPedida;
        private sealed class Lista { internal Lector L; internal ISampleProvider P; internal string Firma; }
        private volatile Lista lista;
        internal int Cambios;                                            // (las pruebas)
        internal bool Pasando { get { return vieja != null; } }
        internal bool HayLista { get { return lista != null; } }
        internal void Mira() { MiraCambio(); }   // (las pruebas)

        internal sealed class Lector : ISampleProvider
        {
            private readonly RocolaOsVivoTramo w;
            internal long Pos;
            internal Lector(RocolaOsVivoTramo t) { w = t; }
            public WaveFormat WaveFormat { get { return w.src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)
            public int Read(float[] buffer, int offset, int count) { return w.Lee(this, buffer, offset, count); }
        }

        private RocolaOsVivoTramo(ISampleProvider s, string n, int holguraCuadros, Func<string> f, Func<ISampleProvider, bool, ISampleProvider> a)
        {
            src = s; nombre = n; firma = f; arma = a;
            ch = Math.Max(1, s.WaveFormat.Channels); tasa = Math.Max(1, s.WaveFormat.SampleRate);
            histLen = ((long)holguraCuadros + (long)Math.Ceiling(RocolaOsVivo.CalientaSeg * tasa) + 1024) * ch;
            hist = new float[histLen];
            visto = Volatile.Read(ref RocolaOsVivo.Version);
        }

        // lo que usa quien arma: con la receta midiendo (o las pruebas que lo apagan), la pieza de siempre sin envolver
        internal static ISampleProvider Envuelve(ISampleProvider x, RocolaOsReceta r, string nombre, int holguraCuadros, Func<string> firma, Func<ISampleProvider, bool, ISampleProvider> arma)
        {
            if (x == null || (r != null && r.Midiendo) || RocolaOsVivo.Apagado) return arma(x, true);
            RocolaOsVivoTramo w;
            try { w = new RocolaOsVivoTramo(x, nombre, holguraCuadros, firma, arma); w.firmaPedida = firma(); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "envolver «" + nombre + "» para cambiarlo al momento (va como siempre)", ex); return arma(x, true); }
            w.lecAct = new Lector(w);
            w.actual = arma(w.lecAct, true) ?? w.lecAct;
            return w;
        }

        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)

        // EL ANILLO: cada lector lee desde su posicion; lo que aun no se leyo del origen se lee una vez y queda para los dos
        private int Lee(Lector l, float[] buffer, int offset, int count)
        {
            int dado = 0;
            while (dado < count)
            {
                if (l.Pos < fin)
                {
                    long desde = fin - histLen;
                    int k = (int)Math.Min(count - dado, fin - l.Pos);
                    if (l.Pos < desde)
                    {   // (no deberia pasar: alguien leyo por delante mas de la holgura) lo perdido sale en silencio
                        int z = (int)Math.Min(k, desde - l.Pos);
                        Array.Clear(buffer, offset + dado, z); dado += z; l.Pos += z; Interlocked.Increment(ref RocolaOsVivo.Fallos);
                        continue;
                    }
                    Copia(l.Pos, buffer, offset + dado, k);
                    dado += k; l.Pos += k;
                    continue;
                }
                if (acabo) break;
                int quiere = count - dado;
                if (tmp.Length < quiere) tmp = new float[Math.Max(quiere, 8192)];
                int got = src.Read(tmp, 0, quiere);
                if (got <= 0) { acabo = true; break; }
                Guarda(tmp, got);
                Copia(l.Pos, buffer, offset + dado, got);
                dado += got; l.Pos += got;
                if (got < quiere) break;   // (como el origen: si dio menos, se entrega menos)
            }
            return dado;
        }
        private void Guarda(float[] a, int n)
        {
            int i = 0;
            while (i < n)
            {
                int p = (int)(fin % histLen), k = (int)Math.Min(n - i, histLen - p);
                Array.Copy(a, i, hist, p, k); i += k; fin += k;
            }
        }
        private void Copia(long desde, float[] a, int o, int n)
        {
            int i = 0;
            while (i < n)
            {
                int p = (int)((desde + i) % histLen), k = (int)Math.Min(n - i, histLen - p);
                Array.Copy(hist, p, a, o + i, k); i += k;
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            MiraCambio();
            if (vieja == null) { Lista li = lista; if (li != null) Toma(li); }
            if (vieja == null)
            {
                int n0 = actual.Read(buffer, offset, count);
                if (n0 > 0) salidos += n0;
                return n0;
            }
            // EL PASO de la vieja a la nueva: las dos con lo mismo, mezcla lineal cuadro a cuadro
            int n = vieja.Read(buffer, offset, count);
            if (n <= 0) { Acaba(); return n; }
            if (mezcla.Length < n) mezcla = new float[Math.Max(n, 8192)];
            int m = actual.Read(mezcla, 0, n);
            if (m < n) Array.Clear(mezcla, Math.Max(0, m), n - Math.Max(0, m));
            double largo = fadeLargo;
            for (int i = 0; i < n; i += ch)
            {
                double g = Math.Min(1.0, (fadeHecho + i) / largo);
                for (int c = 0; c < ch && i + c < n; c++) { int q = offset + i + c; buffer[q] = (float)(buffer[q] + g * (mezcla[i + c] - buffer[q])); }
            }
            fadeHecho += n; salidos += n;
            if (fadeHecho >= fadeLargo) Acaba();
            return n;
        }
        private void Acaba() { vieja = null; lecVieja = null; Cambios++; Interlocked.Increment(ref RocolaOsVivo.Cambios); }

        // ¿cambio alguna tecnica? (una lectura de un entero por bloque; la firma y la pieza nueva, en un hilo de fondo)
        private void MiraCambio()
        {
            int v = Volatile.Read(ref RocolaOsVivo.Version);
            if (v == visto) return;
            if (Interlocked.CompareExchange(ref pidiendo, 1, 0) != 0) return;   // (uno a la vez; el que sigue lo vera al acabar este)
            visto = v;
            try
            {
                RocolaOs.Hilo("vivo-" + nombre, delegate
                {
                    try
                    {
                        string f = firma();
                        if (f == firmaPedida) return;
                        Lector l = new Lector(this);
                        ISampleProvider p = arma(l, false) ?? l;
                        firmaPedida = f;
                        lista = new Lista { L = l, P = p, Firma = f };
                    }
                    catch (Exception ex) { Interlocked.Increment(ref RocolaOsVivo.Fallos); RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "armar al momento «" + nombre + "» (sigue la de antes)", ex); }
                    finally { Volatile.Write(ref pidiendo, 0); }
                });
            }
            catch (Exception ex) { Volatile.Write(ref pidiendo, 0); RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "el hilo de «" + nombre + "» al momento", ex); }
        }

        // la nueva entra: lee desde medio segundo antes de lo que suena (lo que tiene el anillo), lo tira, y empieza el paso
        private void Toma(Lista li)
        {
            lista = null;
            long w = (long)Math.Ceiling(RocolaOsVivo.CalientaSeg * tasa) * ch;
            long desde = Math.Max(0, Math.Max(salidos - w, fin - histLen));
            desde -= desde % ch;
            if (desde > salidos || PruebaSinMargen)
            {   // (el anillo ya no tiene lo que suena: sigue la de antes; la 59, fallas 9: antes no se volvia a intentar en esa cancion; hasta 3 veces)
                PruebaSinMargen = false;
                Interlocked.Increment(ref RocolaOsVivo.Fallos);
                if (sinMargen++ < 3) { firmaPedida = null; visto = Volatile.Read(ref RocolaOsVivo.Version) - 1; }
                return;
            }
            li.L.Pos = desde;
            // (la 59) comparar sin que se mueva el volumen: la tecnica 1 nueva sigue con lo que ya sabia la que suena (antes empezaba de cero al
            // tocar otra de su tramo, y el nivel brincaba 1 dB o mas en 1 de cada 3 toques)
            { RocolaOsRadio nueva = li.P as RocolaOsRadio, suena = actual as RocolaOsRadio; if (nueva != null && suena != null) nueva.SigueConLoDe(suena); }
            long falta = salidos - desde;
            if (calienta == null) calienta = new float[8192 - 8192 % ch];
            while (falta > 0)
            {
                int k = (int)Math.Min(falta, calienta.Length);
                int got = li.P.Read(calienta, 0, k);
                if (got <= 0) return;   // (se acaba la cancion: la siguiente ya sale con lo nuevo)
                falta -= got;
            }
            vieja = actual; lecVieja = lecAct; sinMargen = 0;
            actual = li.P; lecAct = li.L;
            fadeHecho = 0; fadeLargo = Math.Max(ch, (long)Math.Round(RocolaOsVivo.PasoSeg * tasa) * ch);
            RocolaOs.Apunta(RocolaOsCadenasNuevas.Nombre, "al momento: «" + nombre + "» pasa a lo nuevo (" + li.Firma + ") en " + RocolaOsVivo.PasoSeg.ToString("0.0", CultureInfo.InvariantCulture) + " s");
        }
    }

    public partial class Form1
    {
        // EL TRAMO DEL BILLAR armado con los ajustes de ahora (el hilo de fondo de RocolaOsVivoTramo): como RocolaOsBillar2ArmaB al sonar, sin anotar.
        // Con la correccion del celular GUARDADA (la que se esta comparando la sigue el propio tramo); el corte de noche, el de cuando se armo la cancion.
        internal static string RocolaOsBillar2FirmaVivo(float nocheHz)
        {
            RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes(1);
            if (RocolaOsGrave.CallaBajo) p.BajoVirtual = false;   // (la 59) al sonar, callado (la medida lo sigue contando)
            p.NocheHz = nocheHz;
            return p.Clave();
        }
        internal static ISampleProvider RocolaOsBillar2ArmaVivo(ISampleProvider entrada, float nocheHz)
        {
            RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes(1);
            if (RocolaOsGrave.CallaBajo) p.BajoVirtual = false;   // (la 59)
            p.NocheHz = nocheHz;
            RocolaOsBillar2Diseno d = RocolaOsBillar2Diseno.Para(entrada.WaveFormat.SampleRate, p);
            return new RocolaOsBillar2Tramo(entrada, d, false, (Func<double>)RocolaOsBillar2MezclaNoche, (Func<double>)RocolaOsBillar2GravesNoche, true);
        }
    }
}
