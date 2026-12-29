// ROCOLA OS (la 55, TEB): LA TECNICA 1, PROCESAMIENTO TIPO RADIO (claves tecnica_radio y tecnica_radio_grado, APAGADA de fabrica; solo la cadena B, el modo billar).
//
// EL OBJETIVO (el dueno, 9-12-2026): «todo igual de fuerte, tambien las intros bajitas y las que hoy no caben, y la voz se entiende con el ruido del billar», sin que respire ni
// canse. ES LA UNICA DE LAS TECNICAS QUE DE VERDAD MUEVE EL VOLUMEN (de 2 a 4 dB en suave; las intros bajitas hasta unos 10 dB en el grado radio): decision expresa del dueno.
// TRES COSAS EN ESTE ORDEN, todo en el dominio FINAL (lo que la tarjeta va a recibir: la pieza conoce la ganancia fija de la cancion, y asi sus umbrales son «dB sobre el nivel T de la rocola» y
// el recorte esta en el techo C de verdad), y con la musica sin retardo:
//   (a) EL CONTROL LENTO DEL NIVEL. Mide la sonoridad (potencia con ventana de 1,2 s, tras un paso alto de 100 Hz, mas 5,3 dB que la llevan a LUFS: 3,0 por los dos canales
//       iguales y 2,3 del ponderado K, medido en 14 canciones de Jamendo con ffmpeg) de lo que va a salir y la compara con T (nivel_lufs: el nivel de las
//       canciones): lo que queda mas bajo se sube y lo muy fuerte se baja, con una fuerza (rho) por grado, hasta un tope. Sube con constante de 3 s (0,6 s en los primeros 4 s de la cancion; el disco continuo no la repite, para
//       que una intro bajita no se quede callada) y baja con 1,5 s. No sube mientras la musica CAE (la potencia de 0,3 s mas de 3 dB bajo la de 1,2 s: un final, una pausa entre estrofas) ni
//       con un silencio (35 dB bajo T): ahi la ganancia se queda quieta. Asi no «respira» ni levanta el ruido de las pausas ni los finales.
//   (b) EL COMPRESOR POR TRES BANDAS: graves (hasta 250 Hz), medios (de 250 a 3 kHz) y agudos (desde 3 kHz), con filtros Linkwitz-Riley de 4.o orden (suman plano en magnitud; el paso de todo
//       de 3 kHz al grave deja la fase igual). Cada banda tiene su detector de potencia (ataque 30/15/8 ms, suelta 400/250/150 ms) y comprime lo que sale por ENCIMA DE SU PROPIO PROMEDIO LENTO
//       (4 s) mas un margen (por grado), con una razon (por grado) y una bajada maxima: un bombo solo baja los graves (los medios y los agudos ni se enteran: ese es el sentido de las bandas), y
//       un tono parejo no se toca (esta en su promedio). Sin ganancia de compensacion: el control del nivel ya cuida el nivel medio.
//   (c) EL RECORTE SUAVE AL FINAL: pasado un codo (por grado, de 1,5 a 4 dB bajo el techo) los picos se redondean con una curva tangente hiperbolica que tiende a C - 0,3 dBTP sin pasarlo (el 0,3 es
//       lo que se separa para los picos entre muestras): las MUESTRAS quedan bajo el techo, tambien con la subida de las intros. Entre muestras esta curva puede pasar hasta 1,2 dB (medido): eso lo baja al final RocolaOs.GolpesTecho.cs. Una cancion normal no llega al codo.
// LOS GRADOS (tecnica_radio_grado): 1 suave (rho 0,30, sube hasta 3 dB y baja hasta 2, razon 1,4:1, codo a 1,5 dB), 2 media (0,45; 6 y 3; 1,8:1; codo a 3 dB), 3 radio (0,70; 10 y 4; 2,6:1; codo a 4 dB).
// DONDE VA y POR QUE ALLI: al final de la cadena B, despues del ecualizador del dueno, de la 4 y de la 5 y antes de la ganancia de la cancion (RocolaOs.TecnicasB.cs): ve el tono final y deja que la
// ganancia, el tope y la noche (rampa de una hora, DESPUES) sigan mandando el volumen de la sala. Lo que sale lo mide la salud de la salida (la sonoridad de salida de cada cancion)
// y la medida de la B (de antes) no cambia: por eso encenderla no obliga a medir la biblioteca otra vez.
// DISCO CONTINUO: sigue con las memorias y las ganancias de la pista anterior (sin la subida rapida del principio).
using System;

namespace Rocola
{
    internal sealed partial class RocolaOsRadio : RocolaOsPiezaMonoB
    {
        internal const int Trozo = 32;
        internal const double SinDatosSeg = 0.25;
        internal const double F1 = 250.0, F2 = 3000.0, OffsetLufsDb = 5.3, SilencioDb = 35.0, CaeDb = 3.0, TauSubeSeg = 3.0, TauSubeInicioSeg = 0.6, TauBajaSeg = 1.5, InicioSeg = 4.0;
        internal const double TauNivelSeg = 1.2, TauNivelRapidoSeg = 0.3, TauMediaBandaSeg = 4.0, PisoBandaDb = 30.0, SepararCDb = 0.3;
        private static readonly double[] Ataque = { 0.030, 0.015, 0.008 }, Suelta = { 0.400, 0.250, 0.150 };

        internal sealed class Grado
        {
            internal double Rho, Sube, Baja, Razon, Margen, BajadaMax, CodoDb;
            internal string Nombre;
        }
        internal static readonly Grado[] Grados =
        {
            null,
            new Grado { Nombre = "suave", Rho = 0.30, Sube = 3.0, Baja = 2.0, Razon = 1.4, Margen = 3.0, BajadaMax = 4.0, CodoDb = 1.5 },
            new Grado { Nombre = "media", Rho = 0.45, Sube = 6.0, Baja = 3.0, Razon = 1.8, Margen = 2.5, BajadaMax = 5.0, CodoDb = 3.0 },
            new Grado { Nombre = "radio", Rho = 0.70, Sube = 10.0, Baja = 4.0, Razon = 2.6, Margen = 2.0, BajadaMax = 7.0, CodoDb = 4.0 },
        };

        private readonly Grado gr;
        private readonly Func<double> gananciaLineal;
        private readonly double tLufs, techoDb, codoLin, techoLin;
        // el detector del nivel
        private RocolaOsBq hpDet;
        private double pRapida, pLenta, aRapida, aLenta;
        private double gNivel;                                   // dB que pone el control del nivel ahora
        private double aSube, aSubeInicio, aBaja;
        // las bandas
        private RocolaOsBq l1a, l1b, h1a, h1b, l2a, l2b, h2a, h2b, ap;
        private readonly double[] pb = new double[3], mb = new double[3], gb = new double[3];   // potencia del detector, promedio lento (potencia) y bajada (dB, <= 0) de cada banda
        private readonly double[] aAt = new double[3], aSu = new double[3];
        private double aMediaBanda;
        private long vistos;
        // (la prueba)
        internal double NivelDb { get { return gNivel; } }
        internal double BajadaBandaDb(int b) { return gb[b]; }
        internal double MaxNivelDb = double.NegativeInfinity, MinNivelDb = double.PositiveInfinity;
        internal long Recortadas, Trozos;
        internal static long RecortadasDeTodas;               // (la 59, «Sono mal») las muestras que redondeo el recorte suave en cualquier cancion
        internal readonly double[] SumaBajada = new double[3], MaxBajada = new double[3];   // lo que bajo cada banda (dB), para la prueba y la eleccion de canciones
        internal double MediaBajadaDb(int b) { return Trozos > 0 ? SumaBajada[b] / Trozos : 0.0; }

        // (la 59) los dos arreglos, cada uno con su clave. Estantes (tecnica_radio_estantes, APAGADA: con 32 canciones el pico baja 1 dB de mediana, pero 3 suben mas de 0,3): las bajadas de los tres tramos se ponen con un estante grave y
        // uno agudo sobre la musica entera, en vez de sumar las tres bandas filtradas (sumarlas gira la fase y sube los picos). Bajada rapida
        // (tecnica_radio_baja_rapida): con la ganancia por encima de cero, si la musica de ahora (0,3 s) ya pide 1 dB o mas de bajada, baja en 0,35 s
        private readonly bool estantes, bajaRapida;
        internal const double TauBajaRapidaSeg = 0.35, FaltaDb = 1.0;
        private readonly double aBajaRapida;
        private RocolaOsBq sg = RocolaOsBq.Libre, sa = RocolaOsBq.Libre;
        private double sgDb, saDb;                                // lo que llevan puesto los estantes (dB)
        internal RocolaOsRadio(NAudio.Wave.ISampleProvider s, int grado, Func<double> gananciaLineal, double tLufs, double cDbtp)
            : this(s, grado, gananciaLineal, tLufs, cDbtp, RocolaOsTecnicasB.ArregloEstantes, RocolaOsTecnicasB.ArregloBaja) { }
        internal RocolaOsRadio(NAudio.Wave.ISampleProvider s, int grado, Func<double> gananciaLineal, double tLufs, double cDbtp, bool conEstantes, bool conBaja) : base(s)
        {
            estantes = conEstantes; bajaRapida = conBaja;
            gr = Grados[Math.Max(1, Math.Min(3, grado))];
            this.gananciaLineal = gananciaLineal; this.tLufs = tLufs;
            techoDb = cDbtp - SepararCDb; techoLin = Math.Pow(10.0, techoDb / 20.0); codoLin = Math.Pow(10.0, (techoDb - gr.CodoDb) / 20.0);
            double dt = (double)Trozo / tasa;
            hpDet = RocolaOsBq.PasoAlto(100.0, 0.7071, tasa);
            aRapida = 1.0 - Math.Exp(-1.0 / (TauNivelRapidoSeg * tasa)); aLenta = 1.0 - Math.Exp(-1.0 / (TauNivelSeg * tasa));
            aSube = 1.0 - Math.Exp(-dt / TauSubeSeg); aSubeInicio = 1.0 - Math.Exp(-dt / TauSubeInicioSeg); aBaja = 1.0 - Math.Exp(-dt / TauBajaSeg);
            aBajaRapida = 1.0 - Math.Exp(-dt / TauBajaRapidaSeg);
            const double q = 0.70710678;
            l1a = RocolaOsBq.PasoBajo(F1, q, tasa); l1b = l1a; h1a = RocolaOsBq.PasoAlto(F1, q, tasa); h1b = h1a;
            l2a = RocolaOsBq.PasoBajo(F2, q, tasa); l2b = l2a; h2a = RocolaOsBq.PasoAlto(F2, q, tasa); h2b = h2a;
            ap = RocolaOsBq.TodoPaso(F2, q, tasa);
            for (int b = 0; b < 3; b++) { aAt[b] = 1.0 - Math.Exp(-1.0 / (Ataque[b] * tasa)); aSu[b] = 1.0 - Math.Exp(-1.0 / (Suelta[b] * tasa)); }
            aMediaBanda = 1.0 - Math.Exp(-dt / TauMediaBandaSeg);
        }

        private static double Db(double p) { return 10.0 * Math.Log10(p + 1e-30); }
        // lo que el control del nivel quiere poner (dB) con el nivel de lo que va a salir (dB, ya con la ganancia de la cancion) respecto a T
        internal static double Quiere(Grado g, double nivelDb, double tDb)
        {
            double e = nivelDb - tDb;
            double q = -g.Rho * e;
            return Math.Max(-g.Baja, Math.Min(g.Sube, q));
        }
        // lo que baja una banda (dB, >= 0) con su nivel y el de su promedio lento
        internal static double Comprime(Grado g, double nivelDb, double mediaDb)
        {
            double ex = nivelDb - mediaDb - g.Margen;
            if (ex <= 0) return 0.0;
            return Math.Min(g.BajadaMax, ex * (1.0 - 1.0 / g.Razon));
        }
        // el recorte suave (en el dominio final: u en lineal con el techo = ceil)
        internal static double Recorta(double u, double codo, double techo)
        {
            double a = Math.Abs(u);
            if (a <= codo) return u;
            double sitio = techo - codo;
            double r = codo + sitio * Math.Tanh((a - codo) / sitio);
            return u < 0 ? -r : r;
        }

        private int fase;
        private double gl = 1.0, c0 = 1.0, c1 = 1.0, c2 = 1.0, G = 1.0, gDb;   // las ganancias de este trozo (en lineal) y la ganancia fija de la cancion
        private bool trozoVivo;
        protected override void Proceso(double[] x, int n)
        {
            for (int o = 0; o < n;)
            {
                if (!trozoVivo) { Prepara(); trozoVivo = true; }
                int k = Math.Min(Trozo - fase, n - o);
                if (!estantes && RocolaOsSonVectores.Puede) DeDosEnDos(x, o, k);   // (la 67) por parejas (RocolaOs.Son67.cs)
                else
                {
                // (tecopt, 15-12-2026) las mismas cuentas en el mismo orden, con el estado y lo fijo del trozo en variables (no en campos ni arreglos)
                RocolaOsBq dHp = hpDet, bl1a = l1a, bl1b = l1b, bh1a = h1a, bh1b = h1b, bl2a = l2a, bl2b = l2b, bh2a = h2a, bh2b = h2b, bap = ap;
                double pRa = pRapida, pLe = pLenta, aRa = aRapida, aLe = aLenta;
                double p0 = pb[0], p1 = pb[1], p2 = pb[2], at0 = aAt[0], at1 = aAt[1], at2 = aAt[2], su0 = aSu[0], su1 = aSu[1], su2 = aSu[2];
                double k0 = c0, k1 = c1, k2 = c2, g = gl, gG = G, codo = codoLin, techo = techoLin;
                long rec = 0;
                bool est = estantes; RocolaOsBq eg = sg, ea = sa;
                Span<double> xs = x.AsSpan(o, k);
                for (int i = 0; i < xs.Length; i++)
                {
                    double v = xs[i];
                    // el detector del nivel (de la entrada)
                    double h = dHp.Proc(v); double h2 = h * h;
                    pRa += aRa * (h2 - pRa); pLe += aLe * (h2 - pLe);
                    // las bandas
                    double low = bl1b.Proc(bl1a.Proc(v)), rest = bh1b.Proc(bh1a.Proc(v));
                    double mid = bl2b.Proc(bl2a.Proc(rest)), high = bh2b.Proc(bh2a.Proc(rest));
                    low = bap.Proc(low);
                    double s0 = low * low, s1 = mid * mid, s2 = high * high;
                    p0 += (s0 > p0 ? at0 : su0) * (s0 - p0);
                    p1 += (s1 > p1 ? at1 : su1) * (s1 - p1);
                    p2 += (s2 > p2 ? at2 : su2) * (s2 - p2);
                    double y = est ? ea.Proc(eg.Proc(v)) * k1 * g : (low * k0 + mid * k1 + high * k2) * g;
                    // el recorte suave, en el dominio final
                    double u = y * gG;
                    if (Math.Abs(u) > codo) { u = Recorta(u, codo, techo); y = u / gG; rec++; }
                    xs[i] = y;
                }
                hpDet = dHp; l1a = bl1a; l1b = bl1b; h1a = bh1a; h1b = bh1b; l2a = bl2a; l2b = bl2b; h2a = bh2a; h2b = bh2b; ap = bap;
                pRapida = pRa; pLenta = pLe; pb[0] = p0; pb[1] = p1; pb[2] = p2; Recortadas += rec; sg = eg; sa = ea;
                if (rec != 0) System.Threading.Interlocked.Add(ref RecortadasDeTodas, rec);
                }
                o += k; fase += k; vistos += k;
                if (fase >= Trozo) { fase = 0; trozoVivo = false; Limpia(); FinDeTrozo(); }
            }
        }
        // al empezar cada trozo: la ganancia fija de la cancion (por si el tope del ecualizador del dueno la movio) y las ganancias de ahora
        private void Prepara()
        {
            double g = 1.0;
            try { g = gananciaLineal != null ? gananciaLineal() : 1.0; } catch { }
            if (!(g > 1e-6) || double.IsInfinity(g)) g = 1.0;
            G = g; gDb = mG.Db20(g);
            gl = mNivel.Lin20(gNivel);
            c0 = mB0.Lin20(gb[0]); c1 = mB1.Lin20(gb[1]); c2 = mB2.Lin20(gb[2]);
            if (estantes) PonEstantes();
        }
        // el grave y el agudo respecto al medio; solo se rehacen si cambiaron, y conservan su memoria (sin chasquido). Con 0 dB son la identidad exacta
        private void PonEstantes()
        {
            double g = gb[0] - gb[1], a = gb[2] - gb[1];
            if (g != sgDb) { sgDb = g; RocolaOsBq n = RocolaOsBq.EstanteGrave(F1, g, tasa); n.Z1 = sg.Z1; n.Z2 = sg.Z2; sg = n; }
            if (a != saDb) { saDb = a; RocolaOsBq n = RocolaOsBq.EstanteAgudo(F2, a, tasa); n.Z1 = sa.Z1; n.Z2 = sa.Z2; sa = n; }
        }
        private void Limpia()   // (REV55) los filtros y los detectores sin desnormales en un silencio largo
        {
            hpDet.Limpia(); l1a.Limpia(); l1b.Limpia(); h1a.Limpia(); h1b.Limpia(); l2a.Limpia(); l2b.Limpia(); h2a.Limpia(); h2b.Limpia(); ap.Limpia(); sg.Limpia(); sa.Limpia();
            RocolaOsBq.Limpia(ref pRapida); RocolaOsBq.Limpia(ref pLenta); for (int b = 0; b < 3; b++) RocolaOsBq.Limpia(ref pb[b]);
        }
        // (tecopt) la ultima cuenta de cada Pow/Log10 de Prepara: si el valor de entrada es el mismo (bit a bit), el resultado es el mismo
        private RocolaOsMemo mG, mNivel, mB0, mB1, mB2, mMb0, mMb1, mMb2;
        private bool lentaLista, rapidaLista;   // (tecopt) la correccion del arranque ya no hace nada (ver FinDeTrozo)
        private void FinDeTrozo()
        {
            // el control del nivel (de lo que entra al final, en dB sobre T). Los primeros 0,25 s no se sabe nada; antes de llenarse la ventana, el promedio de lo que lleva
            if (vistos < SinDatosSeg * tasa) return;
            // (tecopt) la correccion 1 - (1 - a)^vistos solo crece (entre una vuelta y otra vistos sube un trozo y (1 - a)^32 queda
            // miles de veces mas lejos de 1 que el error de Math.Pow): cuando ya llego a 0,999 se queda ahi y la cuenta ya no cambia nada
            double pl = pLenta, pr = pRapida;
            if (!lentaLista) { double corr = 1.0 - Math.Pow(1.0 - aLenta, (double)vistos); if (corr < 0.999) pl = pLenta / corr; else lentaLista = true; }
            if (!rapidaLista) { double corrR = 1.0 - Math.Pow(1.0 - aRapida, (double)vistos); if (corrR < 0.999) pr = pRapida / corrR; else rapidaLista = true; }
            double dbPl = Db(pl);
            double nivelDb = dbPl + gDb + OffsetLufsDb, rapidaDb = Db(pr);
            bool silencio = nivelDb < tLufs - SilencioDb;
            bool cae = rapidaDb < dbPl - CaeDb;
            double quiere = Quiere(gr, nivelDb, tLufs);
            if (!silencio)
            {
                double aB = aBaja;
                if (bajaRapida && gNivel > 0.0)
                {
                    double ya = Quiere(gr, rapidaDb + gDb + OffsetLufsDb, tLufs);
                    if (gNivel - ya >= FaltaDb) { aB = aBajaRapida; quiere = Math.Max(Math.Min(quiere, gNivel), ya); if (quiere >= gNivel) quiere = ya; }
                }
                if (quiere < gNivel) gNivel += aB * (quiere - gNivel);
                else if (!cae) gNivel += (vistos < InicioSeg * tasa ? aSubeInicio : aSube) * (quiere - gNivel);
            }
            if (gNivel > MaxNivelDb) MaxNivelDb = gNivel; if (gNivel < MinNivelDb) MinNivelDb = gNivel;
            // los compresores
            for (int b = 0; b < 3; b++)
            {
                double p = pb[b];
                if (mb[b] <= 0.0) { if (p > 1e-12) mb[b] = p; gb[b] = 0.0; continue; }
                double lb = Db(p), lm = b == 0 ? mMb0.Db10(mb[0]) : b == 1 ? mMb1.Db10(mb[1]) : mMb2.Db10(mb[2]);
                if (lb > lm - PisoBandaDb) mb[b] += aMediaBanda * (p - mb[b]);
                gb[b] = -Comprime(gr, lb, lm);
            }
            Trozos++;
            for (int b = 0; b < 3; b++) { SumaBajada[b] -= gb[b]; if (-gb[b] > MaxBajada[b]) MaxBajada[b] = -gb[b]; }
        }
        // (la 59) AL CAMBIAR UNA TECNICA CON LA CANCION SONANDO: la nueva toma el nivel y los filtros de la que suena (aunque cambie el grado)
        internal void SigueConLoDe(RocolaOsRadio p)
        {
            if (p.tasa != tasa) return;
            Toma(p); gNivel = Math.Max(-gr.Baja, Math.Min(gr.Sube, gNivel));
        }
        protected override void Hereda(RocolaOsPiezaMonoB a)
        {
            RocolaOsRadio p = (RocolaOsRadio)a;
            if (p.tasa != tasa || !ReferenceEquals(p.gr, gr)) return;
            Toma(p);
        }
        private void Toma(RocolaOsRadio p)
        {
            hpDet = p.hpDet; pRapida = p.pRapida; pLenta = p.pLenta; gNivel = p.gNivel;
            sg = p.sg; sa = p.sa; sgDb = p.sgDb; saDb = p.saDb; l1a = p.l1a; l1b = p.l1b; h1a = p.h1a; h1b = p.h1b; l2a = p.l2a; l2b = p.l2b; h2a = p.h2a; h2b = p.h2b; ap = p.ap;
            for (int b = 0; b < 3; b++) { pb[b] = p.pb[b]; mb[b] = p.mb[b]; gb[b] = p.gb[b]; }
            vistos = p.vistos; fase = p.fase; trozoVivo = p.trozoVivo; gl = p.gl; c0 = p.c0; c1 = p.c1; c2 = p.c2; G = p.G; gDb = p.gDb;
        }
    }

    // (tecopt, 15-12-2026) la ultima cuenta de una funcion pura: con la misma entrada (bit a bit) da el mismo resultado sin volver a calcular
    internal struct RocolaOsMemo
    {
        private long k; private bool hay; private double v;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private bool Tiene(double x) { long b = BitConverter.DoubleToInt64Bits(x); if (hay && b == k) return true; k = b; hay = true; return false; }
        internal double Lin20(double db) { if (!Tiene(db)) v = Math.Pow(10.0, db / 20.0); return v; }              // Math.Pow(10.0, db / 20.0)
        internal double Db20(double g) { if (!Tiene(g)) v = 20.0 * Math.Log10(g); return v; }                     // 20.0 * Math.Log10(g)
        internal double Db10(double p) { if (!Tiene(p)) v = 10.0 * Math.Log10(p + 1e-30); return v; }            // 10.0 * Math.Log10(p + 1e-30) (el Db de las piezas)
    }
}
