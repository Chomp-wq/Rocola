// ROCOLA OS (cadena de audio nueva; P7 del dueno del 28-11-2026, «una senal para ajustar el amplificador»; CADENA_NUEVA_salida.md, «La senal
// para ajustar el amplificador»): LA SENAL DE AJUSTE DEL AMPLIFICADOR. Con la cadena nueva cada cancion sale a la misma sonoridad T
// (nivel_lufs=, -18 LUFS) y ningun pico pasa del techo C (techo_dbtp=, -1 dBTP): el amplificador se ajusta UNA vez con eso y el dia a dia es
// con los botones de volumen de la rocola. La senal, por la salida nueva sola (SalidaNueva.EmpiezaPrueba) y con el volumen digital en 0 dB:
//   - RUIDO ROSA a la sonoridad T (medida con BS.1770 antes de sonar), EN MONO (lo mismo por los dos lados) y, con el modo billar, con la
//     curva del billar (el tramo de la cadena B: el paso alto, la curva y el bajo virtual, como suena la musica): asi suena una cancion a su
//     nivel, para el master;
//   - cada 4 s, una RAFAGA de medio segundo con el pico en C, de 80 Hz y de 1 kHz alternadas (en lugar del ruido): lo mas fuerte que la rocola
//     puede mandar, para la ganancia del canal (el LED de recorte del amplificador).
// Dura 3 minutos o hasta «Parar»; si empieza algo pedido se corta sola (la musica manda). Solo con la rocola callada.
using System;
using System.Globalization;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal sealed class SalidaNuevaAjusteAmp : ILeeArreglo
    {
        internal const int Tasa = 44100;
        internal const double CicloSeg = 8.0, RafagaSeg = 0.5, Rafaga1En = 3.5, Rafaga2En = 7.5, BordeSeg = 0.01, DuraSeg = 180.0;
        internal const double Hz1 = 80.0, Hz2 = 1000.0;
        internal const uint Semilla = 0x41A11E7u;
        private readonly WaveFormat formato = WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2);
        private readonly ISampleProvider ruido;
        private readonly float gRuido, aRafaga;
        private readonly long total;
        private long pos;
        private float[] buf = new float[4096];
        internal readonly double T, C, RuidoTpDb;
        internal readonly bool Billar;
        internal SalidaNuevaAjusteAmp(ISampleProvider ruidoArmado, double gananciaRuidoDb, double t, double c, double tp, bool billar)
        {
            ruido = ruidoArmado; T = t; C = c; RuidoTpDb = tp; Billar = billar;
            gRuido = (float)Math.Pow(10.0, gananciaRuidoDb / 20.0);
            aRafaga = (float)Math.Pow(10.0, c / 20.0);
            total = (long)(DuraSeg * Tasa);
        }
        public WaveFormat WaveFormat { get { return formato; } }
        // lo que suena en el segundo s de la senal: 0 ruido, 1 la rafaga de 80 Hz, 2 la de 1 kHz
        internal static int QueSuena(double s)
        {
            double u = s % CicloSeg;
            if (u >= Rafaga1En && u < Rafaga1En + RafagaSeg) return 1;
            if (u >= Rafaga2En && u < Rafaga2En + RafagaSeg) return 2;
            return 0;
        }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
        public int Read(float[] buffer, int offset, int count)
        {
            int cuadros = (int)Math.Min(count / 2, total - pos);
            if (cuadros <= 0) return 0;
            if (buf.Length < cuadros * 2) buf = new float[cuadros * 2];
            int hechas = 0;
            while (hechas < cuadros * 2) { int r = ruido.Read(buf.AsSpan(hechas, cuadros * 2 - hechas)); if (r <= 0) break; hechas += r; }
            for (int i = hechas; i < cuadros * 2; i++) buf[i] = 0f;
            for (int c = 0; c < cuadros; c++, pos++)
            {
                double s = pos / (double)Tasa, u = s % CicloSeg;
                double en = -1, hz = 0;
                if (u >= Rafaga1En - BordeSeg && u < Rafaga1En + RafagaSeg + BordeSeg) { en = u - Rafaga1En; hz = Hz1; }
                else if (u >= Rafaga2En - BordeSeg && u < Rafaga2En + RafagaSeg + BordeSeg) { en = u - Rafaga2En; hz = Hz2; }
                double rafaga = 0, rEnv = 0;
                if (hz > 0)
                {
                    // la rafaga entra y sale en 10 ms (medio coseno) y el ruido al reves, a la vez
                    if (en < 0) rEnv = 0;
                    else if (en < BordeSeg) rEnv = 0.5 - 0.5 * Math.Cos(Math.PI * en / BordeSeg);
                    else if (en < RafagaSeg - BordeSeg) rEnv = 1;
                    else if (en < RafagaSeg) rEnv = 0.5 - 0.5 * Math.Cos(Math.PI * (RafagaSeg - en) / BordeSeg);
                    if (en >= 0 && en < RafagaSeg) rafaga = aRafaga * rEnv * Math.Sin(2 * Math.PI * hz * en);
                }
                float nEnv = (float)(1.0 - rEnv);
                buffer[offset + 2 * c] = (float)(buf[2 * c] * gRuido * nEnv + rafaga);
                buffer[offset + 2 * c + 1] = (float)(buf[2 * c + 1] * gRuido * nEnv + rafaga);
            }
            return cuadros * 2;
        }
    }

    // el ruido rosa en mono como fuente (dos canales iguales), siempre la misma sucesion
    internal sealed class SalidaNuevaRosaFuente : ISampleProvider
    {
        private readonly WaveFormat f = WaveFormat.CreateIeeeFloatWaveFormat(SalidaNuevaAjusteAmp.Tasa, 2);
        private readonly SalidaNuevaRosa g = new SalidaNuevaRosa(SalidaNuevaAjusteAmp.Semilla);
        public WaveFormat WaveFormat { get { return f; } }
        public int Read(Span<float> d)
        {
            int n = d.Length & ~1;
            for (int i = 0; i < n; i += 2) { float v = (float)(g.Siguiente() * 0.1); d[i] = v; d[i + 1] = v; }
            return n;
        }
    }

    public partial class Form1
    {
        private SalidaNuevaPruebaSonido rocolaOsAjuste;
        private SalidaNuevaAjusteAmp rocolaOsAjusteSenal;
        internal static volatile string RocolaOsAjusteDice = "";
        private volatile bool rocolaOsAjusteArmando;
        private int rocolaOsAjusteGen;

        // EL RUIDO COMO SUENA LA MUSICA: mono y, con el modo billar, por el tramo de la B (como se mide: de dia y sin nada de XP)
        private static ISampleProvider RocolaOsAjusteRuido(bool billar)
        {
            ISampleProvider x = new SalidaNuevaRosaFuente();
            if (!billar) return x;
            Func<RocolaOsReceta, ISampleProvider, ISampleProvider> armaB = RocolaOsCadenaB.Arma;
            if (armaB == null) return x;
            RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = "ajuste del amplificador", Tasa = SalidaNuevaAjusteAmp.Tasa, Midiendo = true };
            return armaB(r, x) ?? x;
        }

        // TOCAR LA SENAL (la hoja): «» si empieza (se arma de fondo: calibrar el ruido son unos 10 s de senal medidos), o lo que impide
        internal string RocolaOsAjusteEmpieza()
        {
            if (!SalidaNueva.Va || !SalidaNueva.Abierta) return "Necesita la salida nueva abierta.";
            if (nowPlaying != null || videoOn) return "Hay música sonando: la señal es con la rocola callada.";
            if (SalidaNueva.Exclusiva != null || rocolaOsAjusteArmando) return "La salida está ocupada con otra prueba (la medida o las bandas): espera a que acabe.";
            ParaPruebaBocinas(); RocolaOsBillar2ParaBandas();
            bool billar = localAuto;
            double t = RocolaOsCadenasNuevas.T, c = RocolaOsCadenasNuevas.C;
            RocolaOsTecnicasB.PonReferencia(t);   // (tecnica 5: el volumen de referencia es el nivel con el que se ajusta el amplificador)
            int gen = Interlocked.Increment(ref rocolaOsAjusteGen);
            rocolaOsAjusteArmando = true; RocolaOsAjusteDice = "Preparando la señal...";
            RocolaOs.Hilo("salida-nueva-ajuste", ThreadPriority.AboveNormal, delegate
            {
                try
                {
                    // CALIBRAR: 10 s de la misma sucesion, medidos con BS.1770 (y su pico real)
                    ISampleProvider cal = RocolaOsAjusteRuido(billar);
                    RocolaOsMedidor m = new RocolaOsMedidor(SalidaNuevaAjusteAmp.Tasa);
                    float[] b = new float[8192]; long falta = 10L * SalidaNuevaAjusteAmp.Tasa * 2;
                    while (falta > 0)
                    {
                        if (gen != Volatile.Read(ref rocolaOsAjusteGen)) return;
                        int r = cal.Read(b.AsSpan(0, (int)Math.Min(b.Length, falta))); if (r <= 0) break; m.Procesa(b, 0, r); falta -= r;
                    }
                    if (gen != Volatile.Read(ref rocolaOsAjusteGen)) return;
                    RocolaOsMedidaNueva med = new RocolaOsMedidaNueva(); m.Cierra(med);
                    double g = t - med.Lufs;
                    double tp = med.TpDb + g;
                    if (tp > c - 1.0) { g -= tp - (c - 1.0); tp = c - 1.0; }   // (el ruido no pasa del techo: con un techo muy bajo queda mas bajo que T)
                    SalidaNuevaAjusteAmp senal = new SalidaNuevaAjusteAmp(RocolaOsAjusteRuido(billar), g, t, c, tp, billar);
                    if (gen != Volatile.Read(ref rocolaOsAjusteGen)) return;
                    if (nowPlaying != null || videoOn) { RocolaOsAjusteDice = "Empezó a sonar música: la señal no suena."; return; }
                    SalidaNuevaPruebaSonido p = SalidaNueva.EmpiezaPrueba(senal, "ajuste del amplificador", 1f, false);
                    if (p == null) { RocolaOsAjusteDice = "No se pudo: la salida está ocupada o cerrada."; return; }
                    rocolaOsAjuste = p; rocolaOsAjusteSenal = senal; RocolaOsAjusteDice = "";
                    if (gen != Volatile.Read(ref rocolaOsAjusteGen)) { rocolaOsAjuste = null; p.Para(); RocolaOsAjusteDice = "Se paró."; return; }
                    RocolaOs.Apunta(SalidaNueva.NombreFuncion, "senal para ajustar el amplificador: ruido rosa en mono a " + t.ToString("0", CultureInfo.InvariantCulture) + " LUFS"
                        + (billar ? " con la curva del billar" : "") + " (pico real " + tp.ToString("0.0", CultureInfo.InvariantCulture) + " dBTP) y rafagas de 80 Hz y 1 kHz con el pico en "
                        + c.ToString("0", CultureInfo.InvariantCulture) + " dBFS, con el volumen digital en 0 dB");
                }
                catch (Exception ex) { RocolaOsAjusteDice = "No se pudo armar la señal: " + ex.Message; RocolaOs.Falla(SalidaNueva.NombreFuncion, "la senal del amplificador", ex); }
                finally { rocolaOsAjusteArmando = false; }
            });
            return "";
        }
        internal void RocolaOsAjustePara()
        {
            Interlocked.Increment(ref rocolaOsAjusteGen);
            if (rocolaOsAjusteArmando) RocolaOsAjusteDice = "Se paró.";   // (barrido 70: se quedaba en «Preparando la señal...»)
            SalidaNuevaPruebaSonido p = rocolaOsAjuste; rocolaOsAjuste = null;
            if (p != null && p.Sonando) { p.Para(); RocolaOsAjusteDice = "Se paró."; }
        }
        internal bool RocolaOsAjusteSonando { get { SalidaNuevaPruebaSonido p = rocolaOsAjuste; return rocolaOsAjusteArmando || (p != null && p.Sonando); } }
        // lo que suena ahora (la hoja): «Ruido a -18 LUFS · faltan 2:41» o «RÁFAGA de 80 Hz a -1 dBFS»
        internal string RocolaOsAjusteEstado()
        {
            if (rocolaOsAjusteArmando) return "Preparando la señal...";
            SalidaNuevaPruebaSonido p = rocolaOsAjuste; SalidaNuevaAjusteAmp s = rocolaOsAjusteSenal;
            if (p == null || s == null) return RocolaOsAjusteDice;
            if (!p.Sonando) { rocolaOsAjuste = null; return p.SegundosOidos >= SalidaNuevaAjusteAmp.DuraSeg - 1 ? "Acabó (3 minutos)." : "Se paró (o empezó algo pedido: la música manda)."; }
            double o = p.SegundosOidos;
            int que = SalidaNuevaAjusteAmp.QueSuena(o);
            int falta = (int)Math.Max(0, SalidaNuevaAjusteAmp.DuraSeg - o);
            string f = " · faltan " + (falta / 60) + ":" + (falta % 60).ToString("00", CultureInfo.InvariantCulture);
            if (que == 1) return "RÁFAGA de 80 Hz con el pico en " + SalidaNuevaMide.Dn(s.C) + " dBFS" + f;
            if (que == 2) return "RÁFAGA de 1 kHz con el pico en " + SalidaNuevaMide.Dn(s.C) + " dBFS" + f;
            return "Ruido rosa en mono a " + SalidaNuevaMide.Dn(s.T) + " LUFS" + (s.Billar ? " (con la curva del billar)" : "") + f;
        }
    }
}
