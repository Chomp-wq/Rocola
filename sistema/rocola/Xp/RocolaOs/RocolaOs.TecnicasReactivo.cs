// ROCOLA OS (la 55, TEB): LA TECNICA 4, EL ECUALIZADOR QUE REACCIONA (clave tecnica_eq_reactivo, APAGADA de fabrica; solo la cadena B, el modo billar).
//
// EL PROBLEMA: con volumen alto en un salon que hace eco, las durezas (2 a 5 kHz: voces gritadas, platillos, trompetas) y las eses (5 a 9 kHz) cansan el oido cuando saltan de
// golpe sobre el resto de la musica; un ecualizador FIJO que las bajara siempre apagaria la claridad el resto del tiempo.
// LA TECNICA: dos campanas (en 3,2 kHz con Q 1, que cubre de 2 a 5 kHz, y en 7 kHz con Q 1,5, que cubre de 5 a 9 kHz) que solo bajan cuando esa zona SALTA sobre su propia
// costumbre. Para saberlo, tres detectores de banda (paso banda de la RBJ en 800 Hz -el cuerpo de la musica, de referencia-, 3,2 kHz y 7 kHz) con la potencia a 12 ms; lo
// que cuenta es la RAZON de cada zona con el cuerpo (en dB), asi no depende del volumen ni del tono de la cancion, y se compara con su propio promedio LENTO (5 s): el exceso
// sobre ese promedio, menos un umbral (4,5 dB las durezas, 8 las eses), por una pendiente de 0,6, da la bajada (de 0 a 6 dB; de 2 a 6 en los saltos de verdad, de 8 dB (las durezas) o 11 dB (las eses) sobre la costumbre). Entra rapido (6 ms) y se
// suelta despacio (100 ms) para que no se oiga como un parpadeo. Un tono parejo (siempre igual) no activa nada: el promedio lento se acostumbra. En el primer medio segundo no
// actua (no sabe todavia cual es la costumbre) y no cuenta lo que esta mas de 25 dB bajo el promedio (silencios). Los detectores miran la entrada, no lo ya bajado: no hay
// realimentacion. En total, con musica de verdad, la zona baja menos de medio dB de media en la mitad de las canciones; en algunas pasa
// (12 de 20 antes del arreglo de las eses). El exceso se mide contra el cuerpo de la musica o, si este cayo (una «s», una «ch»), contra su costumbre.
// DONDE VA: despues del ecualizador del dueno (ve el tono que de verdad va a sonar) y antes de la 5 y la 1. Sin retardo. No mueve el volumen general: baja solo esas zonas, solo en ese momento.
// DISCO CONTINUO: sigue con los promedios y las bajadas de la pista anterior.
using System;

namespace Rocola
{
    internal sealed partial class RocolaOsReactivoEq : RocolaOsPiezaMonoB
    {
        internal const int Trozo = 64;
        internal const double F3 = 3200.0, Q3 = 1.0, FS = 7000.0, QS = 1.5, FRef = 800.0, QRef = 0.5;
        internal const double Umbral3 = 4.5, UmbralS = 8.0, Pendiente = 0.6, MaxDb = 6.0, TauPotenciaSeg = 0.012, TauMediaSeg = 5.0, EntraSeg = 0.006, SueltaSeg = 0.100, SinDatosSeg = 0.5, PisoDb = -25.0;
        private RocolaOsBq bRef, b3, bS, c3 = RocolaOsBq.Libre, cS = RocolaOsBq.Libre;
        private double pRef, p3, pS;            // potencias
        private double mRef, m3dB, mSdB;          // el promedio lento de la potencia del cuerpo y de las dos razones (dB)
        private double d3, dS, a3, aS;            // lo que baja cada campana (dB) y lo aplicado en los coeficientes
        private double aPot, aMedia, aEntra, aSuelta;
        private long vistos; private bool mediaInicio;
        // (la prueba) estadisticas
        internal double BajaAhora3 { get { return a3; } }
        internal double BajaAhoraS { get { return aS; } }
        internal double SumaD3, SumaDS; internal long Cuadros; internal double MaxD3, MaxDS;
        internal double MediaD3 { get { return Cuadros > 0 ? SumaD3 / Cuadros : 0; } }
        internal double MediaDS { get { return Cuadros > 0 ? SumaDS / Cuadros : 0; } }

        // (la 59, clave tecnica_eq_reactivo_eses) 1: el cuerpo contra el que se mide el exceso es el mayor entre el de ahora y su costumbre; 0: como la 58
        private readonly bool arregloEses;
        internal RocolaOsReactivoEq(NAudio.Wave.ISampleProvider s) : this(s, RocolaOsTecnicasB.ArregloEses) { }
        internal RocolaOsReactivoEq(NAudio.Wave.ISampleProvider s, bool eses) : base(s)
        {
            arregloEses = eses;
            bRef = RocolaOsBq.PasoBanda(FRef, QRef, tasa); b3 = RocolaOsBq.PasoBanda(F3, Q3, tasa); bS = RocolaOsBq.PasoBanda(FS, QS, tasa);
            aPot = 1.0 - Math.Exp(-1.0 / (TauPotenciaSeg * tasa));
            double dt = (double)Trozo / tasa;
            aMedia = 1.0 - Math.Exp(-dt / TauMediaSeg); aEntra = 1.0 - Math.Exp(-dt / EntraSeg); aSuelta = 1.0 - Math.Exp(-dt / SueltaSeg);
            aMediaInicio = Math.Max(aMedia, 1.0 - Math.Exp(-(double)Trozo / (0.5 * tasa)));   // (tecopt) la misma cuenta que antes se hacia en cada trozo de los primeros 3 s
        }
        private readonly double aMediaInicio;

        private static double Db(double p) { return 10.0 * Math.Log10(p + 1e-30); }
        // lo que baja una zona (dB) con su exceso sobre la costumbre
        internal static double Baja(double exceso, double umbral)
        {
            double d = (exceso - umbral) * Pendiente;
            if (d <= 0) return 0.0;
            return Math.Min(MaxDb, d);
        }
        private void Pon(ref RocolaOsBq c, double hz, double q, double db)
        {
            RocolaOsBq n = db > 0.05 ? RocolaOsBq.Campana(hz, -db, q, tasa) : RocolaOsBq.Libre;
            n.Z1 = c.Z1; n.Z2 = c.Z2; c = n;
        }

        private int fase;
        protected override void Proceso(double[] x, int n)
        {
            for (int o = 0; o < n;)
            {
                int k = Math.Min(Trozo - fase, n - o);
                if (RocolaOsSonVectores.Puede) DeDosEnDos(x, o, k, a3 > 0.0, aS > 0.0);   // (la 67) por parejas (RocolaOs.Son67.cs)
                else
                {
                // (tecopt, 15-12-2026) los detectores y las campanas en una sola vuelta, con el estado en variables: los detectores leen
                // la entrada antes de que las campanas la cambien y cada filtro hace sus mismas cuentas en el mismo orden (los mismos bits)
                RocolaOsBq dRef = bRef, d3b = b3, dSb = bS, k3 = c3, kS = cS;
                double qRef = pRef, q3 = p3, qS = pS, ap = aPot;
                bool u3 = a3 > 0.0, uS = aS > 0.0;
                Span<double> xs = x.AsSpan(o, k);
                for (int i = 0; i < xs.Length; i++)
                {
                    double v = xs[i];
                    // 1. los detectores (de la entrada)
                    double r = dRef.Proc(v), a = d3b.Proc(v), s = dSb.Proc(v);
                    qRef += ap * (r * r - qRef); q3 += ap * (a * a - q3); qS += ap * (s * s - qS);
                    // 4. las campanas (con las del trozo anterior: el trozo termina y se actualizan)
                    if (u3) v = k3.Proc(v);
                    if (uS) v = kS.Proc(v);
                    xs[i] = v;
                }
                bRef = dRef; b3 = d3b; bS = dSb; c3 = k3; cS = kS; pRef = qRef; p3 = q3; pS = qS;
                }
                o += k; fase += k; vistos += k;
                if (fase >= Trozo) { fase = 0; Limpia(); FinDeTrozo(); }
            }
        }
        private void Limpia()   // (REV55) los filtros y los detectores sin desnormales en un silencio largo
        {
            bRef.Limpia(); b3.Limpia(); bS.Limpia(); c3.Limpia(); cS.Limpia();
            RocolaOsBq.Limpia(ref pRef); RocolaOsBq.Limpia(ref p3); RocolaOsBq.Limpia(ref pS);
        }
        private void FinDeTrozo()
        {
            // 2. la razon de cada zona con el cuerpo y su exceso sobre la costumbre (promedio lento)
            double depth3 = 0.0, depthS = 0.0;
            bool conDatos = pRef > 1e-20 && p3 > 1e-30 && pS > 1e-30;
            if (conDatos)
            {
                double dbRef = Db(pRef);   // (tecopt) una vez (antes eran tres veces la misma cuenta)
                double r3 = Db(p3) - dbRef, rS = Db(pS) - dbRef;
                if (mRef <= 0.0 || !mediaInicio) { mRef = pRef; m3dB = r3; mSdB = rS; mediaInicio = true; }
                bool callado = dbRef < Db(mRef) + PisoDb;
                double aM = vistos < 3 * tasa ? aMediaInicio : aMedia;   // los primeros 3 s la costumbre se aprende mas rapido
                if (!callado)
                {
                    if (vistos > SinDatosSeg * tasa)
                    {
                        // (la 59) en una «s», «ch» o «t» el cuerpo se cae y la razon salta sola: si cayo bajo su costumbre, cuenta la costumbre. Solo aqui,
                        // no en el promedio lento (ahi empeora)
                        double x3 = r3, xS = rS;
                        if (arregloEses) { double c = Db(mRef); if (c > dbRef) { x3 = Db(p3) - c; xS = Db(pS) - c; } }
                        depth3 = Baja(x3 - m3dB, Umbral3); depthS = Baja(xS - mSdB, UmbralS);
                    }
                    mRef += aM * (pRef - mRef); m3dB += aM * (r3 - m3dB); mSdB += aM * (rS - mSdB);
                }
            }
            // 3. entra rapido, sale despacio
            d3 += (depth3 > d3 ? aEntra : aSuelta) * (depth3 - d3);
            dS += (depthS > dS ? aEntra : aSuelta) * (depthS - dS);
            if (Math.Abs(d3 - a3) > 0.05 || (d3 < 0.05 && a3 != 0.0)) { a3 = d3 < 0.05 ? 0.0 : d3; Pon(ref c3, F3, Q3, a3); }
            if (Math.Abs(dS - aS) > 0.05 || (dS < 0.05 && aS != 0.0)) { aS = dS < 0.05 ? 0.0 : dS; Pon(ref cS, FS, QS, aS); }
            Cuadros++; SumaD3 += a3; SumaDS += aS; if (a3 > MaxD3) MaxD3 = a3; if (aS > MaxDS) MaxDS = aS;
        }
        protected override void Hereda(RocolaOsPiezaMonoB a)
        {
            RocolaOsReactivoEq p = (RocolaOsReactivoEq)a;
            if (p.tasa != tasa) return;
            bRef = p.bRef; b3 = p.b3; bS = p.bS; c3 = p.c3; cS = p.cS; pRef = p.pRef; p3 = p.p3; pS = p.pS; mRef = p.mRef; m3dB = p.m3dB; mSdB = p.mSdB;
            d3 = p.d3; dS = p.dS; a3 = p.a3; aS = p.aS; fase = p.fase; vistos = Math.Max(vistos, p.vistos); mediaInicio = p.mediaInicio;
        }
    }
}
