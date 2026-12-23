// ROCOLA OS (la 55, encargo NA: LA PRUEBA DE OIDO DEL MODO NOCHE; REVISION-NOCHE.md): DOS MEJORAS DE LA NOCHE y LA HERRAMIENTA PARA OIRLAS. El dueno
// las oyo y el 14-12-2026 eligio lo recomendado, LA CUNA (la version 3): noche_forma=1 DE FABRICA; la presencia sigue apagada (0). Con noche_forma=0 y
// sin presencia la cadena sale BIT A BIT como antes (no se arma ninguna pieza). De dia nada cambia; la medida de la cancion tampoco (la cuna no entra
// en la huella de la B).
//
//   noche_forma=0|1  (cadena B, el modo billar). 0 = la de hoy (el estante de 120 Hz de SalaLocal; el corte de noche de 80 Hz no hace nada con el paso
//     alto en 80). 1 = LA CUNA: dentro del filtro de fase lineal de noche que ya existe (RocolaOs.Billar2Curva.cs, TapsNoche), -12 dB debajo del
//     paso alto, subiendo con media curva de coseno hasta 0 dB en 2,125 veces el paso alto (170 Hz con 80); con la misma rampa por reloj de hoy
//     (GraveMono.NocheMezcla) entre el filtro de dia y el de noche. Con 1, en la B el estante de 120 Hz y la noche pareja NO se aplican (la cuna los
//     sustituye; la noche pareja se hizo para el estante). La cadena A (billar apagado) no cambia.
//     EL BAJO VIRTUAL DE NOCHE con la cuna (decision de la sesion, el dueno la puede cambiar): sus armonicos (100 a 320 Hz) pasan POR LA MISMA CUNA que la
//     musica (RocolaOsBillar2Diseno.NocheRel): a 100 Hz -9,6 dB, a 125 -4,3, a 160 casi 0, de 170 para arriba sin bajar. Hoy baja todo lo mismo, 8 dB, y
//     despues el estante (de -11,7 dB a 125 Hz a -8,2 a 320): casi inaudible. Asi no queda inaudible y no se le devuelve a los vecinos mas grave del que
//     la cuna le quita a la musica (lo que suma el bajo virtual es un componente de -10 dB frente a la nota).
//
//   noche_presencia_db=0..3  (las dos cadenas). Una campana fija de +X dB en 3 kHz (Q 1) de noche, con LA MISMA RAMPA que el volumen de la noche: su
//     avance es la fraccion de los dB que ya bajo el volumen (RocolaOsNocheAhora, el que publica el reloj) frente a los de la noche entera, asi que de
//     dia no hay nada (ni se arma la pieza) y nada se mueve a media cancion salvo esa rampa de siempre. Con el techo: nunca sube mas de lo que ya bajo
//     el volumen (X se acota a lo que baja la noche: 3,2 dB al 80 %), asi que la salida de noche nunca pasa de lo que da de dia en ninguna frecuencia
//     y el techo C = -1 dBTP sigue valiendo. La medida de la cancion no cambia (la pieza va despues de la ganancia, fuera de la cadena que se mide).
//
//   LA HERRAMIENTA: `rocola-xp --escucha-noche SALIDA.wav CANCION.mp3 DESDE_S DURACION_S [dia]` pasa un trozo de una cancion por la cadena B REAL
//   (la entrada, los arreglos de su ficha, el paso alto y la curva del billar con el bajo virtual, el ecualizador del dueno del billar, la ganancia con
//   su medida entera, el estante o la cuna, la presencia) con la noche YA ENTERA (sin la rampa; «dia» = sin noche) y escribe un WAV de 32 bits flotante.
//   Se corre con ROCOLA_OS=1 y ROCOLA_DATOS = una carpeta con el rocola_os.txt y el rocola_config.txt del bar (con las claves de la version que se quiere
//   oir: noche_forma, noche_presencia_db y, en rocola_config.txt, noche_pct, noche_graves, noche_corte). No hace falta pantalla.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsNocheForma
    {
        internal const string KForma = "noche_forma", KPresencia = "noche_presencia_db";
        internal const double PresenciaMax = 3.0, PresenciaHz = 3000.0, PresenciaQ = 1.0;

        // ¿la B de esta receta lleva la cuna? (su tramo trae el filtro de noche con la cuna)
        internal static bool CunaPuesta(RocolaOsReceta r)
        {
            if (r == null) return false;
            foreach (IRocolaOsPieza p in r.Piezas) { RocolaOsBillar2Tramo t = p as RocolaOsBillar2Tramo; if (t != null && t.D != null && t.D.NocheRel != null) return true; }
            return false;
        }
        internal static double PresenciaDeAjustes()
        {
            double d; string v = RocolaOs.Ajuste(KPresencia);
            if (v == null || !double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) || double.IsNaN(d)) return 0.0;
            return Math.Max(0.0, Math.Min(PresenciaMax, d));
        }
        // la pieza de la presencia si hay (y es de noche en algun momento: el modo noche encendido); si no, lo mismo que entra (bit a bit)
        internal static ISampleProvider Presencia(RocolaOsReceta r, ISampleProvider x)
        {
            double p = PresenciaDeAjustes();
            if (!(p > 0.0) || x == null || x.WaveFormat.Channels != 2) return x;
            RocolaOsNochePresencia pieza = new RocolaOsNochePresencia(x, p);
            return r != null ? r.Anota(pieza) : pieza;
        }
    }

    // LA PRESENCIA FIJA DE NOCHE: una campana (RBJ, 3 kHz, Q 1) cuya ganancia sigue la rampa del volumen de la noche. Fuera de la noche no toca nada.
    internal sealed class RocolaOsNochePresencia : IRocolaOsPieza
    {
        private readonly ISampleProvider src;
        private readonly int tasa;
        private readonly double maxDb;
        private double gDb = double.NaN;
        private double b0 = 1, b1, b2, a1, a2;
        private double zl1, zl2, zr1, zr2;
        private volatile RocolaOsNochePresencia anterior;
        private bool empezo;
        internal RocolaOsNochePresencia(ISampleProvider s, double db) { src = s; tasa = s.WaveFormat.SampleRate; maxDb = db; }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)

        // cuantos dB de presencia toca AHORA: la fraccion de la bajada de la noche que ya va, por lo que publica el reloj, por X (acotado a lo que baja la noche)
        internal static double GananciaAhora(double maxDb)
        {
            float f = Form1.RocolaOsNocheAhora;
            if (!(f > 0f && f < 1f)) return 0.0;
            double nd = Form1.RocolaOsNocheDbHoy();
            if (!(nd < -0.01)) return 0.0;
            double frac = 20.0 * Math.Log10(f) / nd;
            if (!(frac > 0.0)) return 0.0;
            if (frac > 1.0) frac = 1.0;
            return Math.Min(maxDb, -nd) * frac;
        }
        private void Coef(double db)
        {
            double A = Math.Pow(10.0, db / 40.0), w0 = 2.0 * Math.PI * RocolaOsNocheForma.PresenciaHz / tasa, al = Math.Sin(w0) / (2.0 * RocolaOsNocheForma.PresenciaQ), cw = Math.Cos(w0);
            double a0 = 1.0 + al / A;
            b0 = (1.0 + al * A) / a0; b1 = (-2.0 * cw) / a0; b2 = (1.0 - al * A) / a0; a1 = (-2.0 * cw) / a0; a2 = (1.0 - al / A) / a0;
        }
        public int Read(float[] buffer, int offset, int count)
        {
            if (!empezo) { empezo = true; Hereda(); }
            int n = src.Read(buffer, offset, count);
            if (n <= 0) return n;
            double g = GananciaAhora(maxDb);
            if (g < 0.001) { zl1 = zl2 = zr1 = zr2 = 0.0; gDb = 0.0; return n; }   // de dia: nada (y sin restos)
            if (double.IsNaN(gDb) || Math.Abs(g - gDb) > 0.002) { Coef(g); gDb = g; }
            int fin = offset + (n & ~1);
            double c0 = b0, c1 = b1, c2 = b2, d1 = a1, d2 = a2, l1 = zl1, l2 = zl2, r1 = zr1, r2 = zr2;
            for (int i = offset; i < fin; i += 2)
            {
                double xl = buffer[i], yl = c0 * xl + l1; l1 = c1 * xl - d1 * yl + l2; l2 = c2 * xl - d2 * yl;
                double xr = buffer[i + 1], yr = c0 * xr + r1; r1 = c1 * xr - d1 * yr + r2; r2 = c2 * xr - d2 * yr;
                if (yl < 1e-30 && yl > -1e-30) yl = 0.0; if (yr < 1e-30 && yr > -1e-30) yr = 0.0;
                buffer[i] = (float)yl; buffer[i + 1] = (float)yr;
            }
            zl1 = l1; zl2 = l2; zr1 = r1; zr2 = r2;
            return n;
        }
        public void Sigue(IRocolaOsPieza a) { RocolaOsNochePresencia p = a as RocolaOsNochePresencia; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
        private void Hereda()
        {
            RocolaOsNochePresencia a = anterior; anterior = null;
            if (a == null || a.tasa != tasa) return;
            zl1 = a.zl1; zl2 = a.zl2; zr1 = a.zr1; zr2 = a.zr2; gDb = double.NaN;
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraNocheForma()
        {
            RocolaOsOrdenes.Si("--escucha-noche", RocolaOsEscuchaNoche);
        }

        // los dB de la noche entera al porcentaje de ahora (negativo): lo que baja el volumen cuando la rampa llega al final
        internal static double RocolaOsNocheDbHoy() { return NocheDb(); }

        // ------------------------------------------------------------------ la herramienta: `--escucha-noche SALIDA.wav CANCION.mp3 DESDE_S DURACION_S [dia]`
        private static int RocolaOsEscuchaNoche(string[] a)
        {
            if (a.Length < 4) { Console.Error.WriteLine("uso: rocola-xp --escucha-noche SALIDA.wav CANCION.mp3 DESDE_S DURACION_S [dia]   (con ROCOLA_OS=1 y ROCOLA_DATOS=la carpeta con rocola_os.txt y rocola_config.txt)"); return 2; }
            string salida = a[0], ruta = a[1];
            double desde = double.Parse(a[2], CultureInfo.InvariantCulture), dura = double.Parse(a[3], CultureInfo.InvariantCulture);
            bool dia = a.Length > 4 && a[4] == "dia";
            if (!RocolaOs.Activo) { Console.Error.WriteLine("falta ROCOLA_OS=1"); return 2; }
            // lo del bar que es de XP (rocola_config.txt): el porcentaje, los graves, el corte y el ecualizador del dueno del billar
            string cfg = Path.Combine(CarpetaDatos, "rocola_config.txt");
            if (File.Exists(cfg))
                foreach (string l in File.ReadAllLines(cfg))
                {
                    string s = l.Trim(); int v;
                    if (s.StartsWith("noche_pct=") && int.TryParse(s.Substring(10), out v)) nochePct = Math.Max(NochePctMin, Math.Min(NochePctMax, v));
                    else if (s.StartsWith("noche_graves=") && int.TryParse(s.Substring(13), out v)) nocheGraves = Math.Max(0, Math.Min(NocheGravesMax, v));
                    else if (s.StartsWith("noche_corte=") && int.TryParse(s.Substring(12), out v)) nocheCorte = v <= 0 ? 0 : Math.Max(NocheCorteMin, Math.Min(NocheCorteMax, v));
                    else if (s.StartsWith("noche_madrugada=")) nocheMadrugada = s.Substring(16) == "1";
                    else if (s.StartsWith("eq_dueno_billar=")) EqDuenoLee(s.Substring(16), eqDuenoBillar);
                }
            // LA MEDIDA ENTERA con la cadena B del bar (de dia, como la guarda la rocola) y su ficha
            RocolaOsFicha ficha;
            RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, 'B', 0, null, null, out ficha);
            if (m == null) { Console.Error.WriteLine("no se pudo medir " + ruta); return 3; }
            if (ficha != null) RocolaOsFichas.PonEnMemoria(ficha);
            ficha = RocolaOsFichas.Valida(ruta) ?? ficha;
            IAudioSource s0 = RocolaOsAbreParaMedir(ruta, null, ficha);
            if (s0 == null) { Console.Error.WriteLine("no se pudo abrir " + ruta); return 3; }
            RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = ruta, Tasa = s0.WaveFormat.SampleRate, Medida = m };
            r.CanalMudo = m.CanalMudo; r.Invertido = m.Invertido; r.ContinuaL = m.ContinuaL; r.ContinuaR = m.ContinuaR; r.ZumbidoHz = m.ZumbidoHz;
            r.Mp3 = RocolaOsArreglosDe(ruta);
            r.GraveTercios = m.Tercios;   // (la 59) grave limpio y la tecnica 25, como en la cadena de verdad (y en --escucha-tecnicas-b)
            RocolaOsGrave.ForzarNoche = !dia;   // (la 59) la hora la dice la orden, no el reloj de esta maquina (antes del tono y de la ganancia)
            RocolaOsEscuchaTonoB(r, ruta);
            // la ganancia como la de la rocola (medida + lo que sube el ecualizador del dueno del billar)
            int[] eq = (int[])eqDuenoBillar.Clone();
            double dl, dtp, ot;
            RocolaOsDespuesCon(r, eq, m.Tercios, m.TpDb, m.PicosEq, out dl, out dtp, out ot);
            double g = m.Muda ? 0.0 : RocolaOsG(m.Lufs + dl, m.TpDb + dtp);
            r.GananciaDb = g;
            // la noche entera (o el dia): lo que publica el reloj de la pantalla cuando ya llego
            float nocheLin = dia ? 1f : NocheLin();
            GraveMono.NocheMezcla = dia ? 0f : MezclaDeCorte(1f);
            SalaLocal.GravesNocheDb = dia ? 0f : (nocheGraves <= 0 ? 0f : (float)nocheGraves);
            RocolaOsPublicaNoche(nocheLin);
            ISampleProvider x = RocolaOsA441Pon(s0, r, false);
            x = r.Anota(new RocolaOsPiezaEntrada(x, null, false));
            if (r.ZumbidoHz > 0) x = RocolaOsZumbidoPon(x, r.ZumbidoHz);
            x = r.Anota(new RocolaOsArreglosFijos(x, r));
            x = RocolaOsArreglosNuevos(r, x);
            ISampleProvider b = RocolaOsCadenaB.Arma(r, x);
            x = b ?? r.Anota(new RocolaOsPiezaDePaso(x));
            bool nocheEnB = b != null;
            if (r.TonoDb != null) x = r.Anota(new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r.Tasa)));
            { RocolaOsGraveLimpio gr = RocolaOsGraveLimpio.Crea(x, r.GraveTercios); if (gr != null) x = r.Anota(gr); }
            x = r.Anota(new RocolaOsEqDuenoPieza(x, null, true, eq));
            RocolaOsGananciaPieza ga = r.Anota(new RocolaOsGananciaPieza(x, null, g)); ga.ConNoche = true; x = ga;
            bool cuna = nocheEnB && RocolaOsNocheForma.CunaPuesta(r);
            if (!cuna) x = new SalaLocal(x, null, 0.26f, false, false, 0, 0, 0);
            x = RocolaOsNocheForma.Presencia(r, x);
            int tasa = x.WaveFormat.SampleRate;
            long ini = (long)Math.Round(desde * tasa), largo = (long)Math.Round(dura * tasa);
            float[] pcm = new float[largo * 2];
            float[] bl = new float[8192]; long cuadro = 0; int hechos = 0;
            int n;
            while ((n = x.Read(bl, 0, bl.Length)) > 0)
            {
                for (int k = 0; k + 1 < n; k += 2, cuadro++)
                {
                    if (cuadro >= ini && hechos < pcm.Length) { pcm[hechos++] = bl[k]; pcm[hechos++] = bl[k + 1]; }
                }
                if (hechos >= pcm.Length) break;
            }
            s0.Dispose();
            using (FileStream fs = File.Create(salida)) EscribeWavFlotante(fs, pcm, hechos, tasa);
            Console.WriteLine("ESCUCHA-NOCHE " + Path.GetFileName(salida) + " tasa=" + tasa + " muestras=" + (hechos / 2) + " ganancia_db=" + g.ToString("0.00", CultureInfo.InvariantCulture)
                + " medida=" + m.Lufs.ToString("0.0", CultureInfo.InvariantCulture) + "LUFS/" + m.TpDb.ToString("0.0", CultureInfo.InvariantCulture) + "dBTP"
                + " noche=" + (dia ? "no" : "si") + " pct=" + nochePct + " graves=" + nocheGraves + " corte=" + nocheCorte + " forma=" + RocolaOs.AjusteEntero(RocolaOsNocheForma.KForma)
                + " cuna=" + (cuna ? 1 : 0) + " presencia_db=" + RocolaOsNocheForma.PresenciaDeAjustes().ToString("0.0", CultureInfo.InvariantCulture)
                + " eq_billar=" + EqDuenoTexto(eqDuenoBillar));
            return 0;
        }
        private static void EscribeWavFlotante(Stream fs, float[] pcm, int muestras, int tasa)
        {
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                int bytes = muestras * 4;
                w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' }); w.Write(36 + bytes); w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                w.Write(16); w.Write((short)3); w.Write((short)2); w.Write(tasa); w.Write(tasa * 8); w.Write((short)8); w.Write((short)32);
                w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' }); w.Write(bytes);
                for (int i = 0; i < muestras; i++) w.Write(pcm[i]);
            }
        }
    }
}
