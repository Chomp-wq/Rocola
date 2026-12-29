// ROCOLA OS (la 55, TEB): LAS TECNICAS 1, 4 Y 5 DEL MODO BILLAR, las tres que de verdad mueven el nivel o el tono DURANTE la cancion (decision expresa del
// dueno del 9-12-2026: «solo en ellas y solo con el modo billar»). Cada una con su interruptor en el apartado «Tecnicas de procesamiento avanzadas» de Ctrl+F3 -> Billar
// (RocolaOs.Tecnicas.cs) y APAGADA de fabrica hasta que el dueno escuche (la prueba: `--escucha-tecnicas-b`, RocolaOs.TecnicasBEscucha.cs):
//   1. TECNICA 1, PROCESAMIENTO TIPO RADIO (tecnica_radio + tecnica_radio_grado 0 suave, 1 media, 2 radio; RocolaOs.TecnicasRadio.cs): un control LENTO del nivel (de 2 a 4 dB en
//      suave; las intros bajitas hasta unos 10 dB en radio), un compresor por 3 bandas (graves, medios, agudos) y un recortador suave al final.
//   4. TECNICA 4, EL ECUALIZADOR QUE REACCIONA (tecnica_eq_reactivo; RocolaOs.TecnicasReactivo.cs): baja de 2 a 6 dB, solo en ese momento, la zona de 2 a 5 kHz y la de las
//      eses (5 a 9 kHz) cuando saltan de golpe sobre el resto de la musica; en total, menos de medio dB.
//   5. TECNICA 5, GRAVES Y AGUDOS SEGUN EL VOLUMEN (tecnica_curva_volumen; RocolaOs.TecnicasVolumen.cs): las curvas de igual sonoridad (ISO 226): cuando se baja el volumen de la
//      rocola, el oido pierde graves y agudos; la tecnica los repone con un estante en cada extremo, con rampa. DE NOCHE NO DEVUELVE LOS GRAVES que el modo noche quita por los vecinos.
// DONDE VAN y POR QUE ALLI (RocolaOs.CadenaNueva.cs, RocolaOsArmaNueva): en la cadena B, DESPUES del ecualizador del dueno y ANTES de la ganancia y el tope de la cancion, en este
// orden: 4 (lo que suena ya con el tono del dueno; el compresor de la 1 ya no ve las eses sueltas), 5 (el tono segun el volumen) y 1 (el nivel, la compresion y el recorte
// ven lo que de verdad va a salir). Nada de esto cambia lo que se MIDE (la medida B, su huella y la ganancia de la cancion salen de antes): por eso encenderlas no obliga a
// medir la biblioteca otra vez. Con cada una APAGADA ni se arma: bit a bit como antes.
// A SABIENDAS (lo que el dueno decidio): la 1 y la 4 siguen a la musica (la 1 mueve el volumen despacio, de 2 a 10 dB segun el grado; la 4 baja 2 a 6 dB durante unos
// milisegundos en las durezas), y la 5 cambia el tono cuando cambia el volumen de la rocola. Ninguna toca lo de dia/noche del volumen: la noche (rampa de una hora) sigue
// siendo lo que baja el volumen, DESPUES de ellas. Todas son homogeneas en el nivel (miden contra la propia musica, no contra el volumen del dueno) y no tienen retardo.
// Las tres leen a mono ((L + R) / 2): son del modo billar, que es mono completo (la cadena B saca el mismo canal en los dos lados).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsTecnicasB
    {
        internal const string KRadio = "tecnica_radio", KRadioGrado = "tecnica_radio_grado", KReactivo = "tecnica_eq_reactivo", KReactivoEses = "tecnica_eq_reactivo_eses", KRadioEstantes = "tecnica_radio_estantes", KRadioBaja = "tecnica_radio_baja_rapida", KVolumen = "tecnica_curva_volumen", KVolumenRef = "tecnica_curva_ref";
        // (solo las herramientas de escucha y las pruebas: forzar una tecnica dentro del proceso sin tocar rocola_os.txt; null = lo que dice el archivo)
        internal static int? ForzarRadio;            // 0 apagada, 1 a 3 el grado
        internal static bool? ForzarReactivo, ForzarVolumen;
        internal static int? ForzarVolumenDb;        // el volumen del dueno (dB) que ve la tecnica 5 (null: el real, SalidaNueva.VolumenDb)
        internal static bool? ForzarEses, ForzarEstantes, ForzarBaja;   // (la 59) los arreglos de las tecnicas 4 y 1, cada uno con su clave (0 = como la 58; de fabrica: eses y bajada 1, estantes 0)
        internal static bool ArregloEses { get { return ForzarEses ?? RocolaOs.AjusteSiNo(KReactivoEses); } }
        internal static bool ArregloEstantes { get { return ForzarEstantes ?? RocolaOs.AjusteSiNo(KRadioEstantes); } }
        internal static bool ArregloBaja { get { return ForzarBaja ?? RocolaOs.AjusteSiNo(KRadioBaja); } }
        internal static int? ForzarNivel;            // el nivel_lufs que ve la tecnica 5 (null: el de la rocola)
        // (la 59, bug 2 de la tecnica 5) EL NIVEL DE REFERENCIA ya no es fijo (-24): es el nivel_lufs que habia al ajustar el amplificador o, si no se ha
        // ajustado desde entonces, al encender la tecnica (clave tecnica_curva_ref; 0 = sin guardar: cuenta el de ahora, o sea ninguna diferencia)
        internal static double Referencia(double nivel) { int r = RocolaOs.AjusteEntero(KVolumenRef); return r >= -30 && r <= -6 ? r : nivel; }
        internal static void PonReferencia(double nivel) { RocolaOs.PonAjuste(KVolumenRef, ((int)Math.Round(nivel)).ToString(CultureInfo.InvariantCulture)); }
        // (cada segundo, desde el Latido de «tecnicas_equipo») recien encendida y sin referencia: la de ahora
        internal static void GuardaReferencia()
        {
            if (!RocolaOs.AjusteSiNo(KVolumen)) return;
            int r = RocolaOs.AjusteEntero(KVolumenRef);
            if (r < -30 || r > -6) PonReferencia(RocolaOsCadenasNuevas.T);
        }
        internal static int Radio
        {
            get
            {
                if (ForzarRadio.HasValue) return Math.Max(0, Math.Min(3, ForzarRadio.Value));
                if (!RocolaOs.AjusteSiNo(KRadio)) return 0;
                int g = RocolaOs.AjusteEntero(KRadioGrado) + 1;
                return g >= 1 && g <= 3 ? g : 2;
            }
        }
        internal static bool Reactivo { get { return ForzarReactivo ?? RocolaOs.AjusteSiNo(KReactivo); } }
        internal static bool Volumen { get { return ForzarVolumen ?? RocolaOs.AjusteSiNo(KVolumen); } }

        // las claves (las pide RocolaOsTecnicas.Claves() directamente: no dependen del orden en que corran los inicializadores de modulo)
        internal static RocolaOsClave[] ClavesB()
        {
            return new[]
            {
                RocolaOsClave.SiNo(KRadio, false, true, "tecnica 1 del billar: procesamiento tipo radio (nivel lento, compresor por bandas y recorte suave; MUEVE el volumen despacio); vale desde la siguiente cancion"),
                RocolaOsClave.Entero(KRadioGrado, 1, 0, 2, true, "tecnica 1 del billar: el grado del procesamiento tipo radio: 0 suave, 1 media, 2 radio; vale desde la siguiente cancion"),
                RocolaOsClave.SiNo(KReactivo, false, true, "tecnica 4 del billar: el ecualizador que reacciona (baja 2 a 6 dB la zona de 2 a 5 kHz y las eses solo cuando saltan de golpe); vale desde la siguiente cancion"),
                RocolaOsClave.SiNo(KReactivoEses, true, true, "tecnica 4 del billar, arreglo de la 59: no confunde las eses, ch y t con una dureza (0 = como la 58); vale desde la siguiente cancion"),
                RocolaOsClave.SiNo(KRadioEstantes, false, true, "tecnica 1 del billar, prueba de la 59: los tres tramos se ajustan con dos estantes, sin partir y sumar la musica (baja el pico en la mayoria, pero en algunas canciones lo sube hasta 1,2 dB: apagada; 0 = como la 58); vale desde la siguiente cancion"),
                RocolaOsClave.SiNo(KRadioBaja, true, true, "tecnica 1 del billar, arreglo de la 59: baja rapido cuando entra la banda despues de una parte suave (0 = como la 58); vale desde la siguiente cancion"),
                RocolaOsClave.SiNo(KVolumen, false, true, "tecnica 5 del billar: graves y agudos segun el volumen (curvas de igual sonoridad; de noche no devuelve los graves); vale desde la siguiente cancion"),
                RocolaOsClave.Entero(KVolumenRef, 0, -30, 0, true, "tecnica 5 del billar: el nivel_lufs de referencia (lo guarda sola al ajustar el amplificador o al encenderla; 0 = aun no)"),
            };
        }

        [ModuleInitializer]
        internal static void RegistraDeEsteEncargo()
        {
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "radio", Orden = 10, Clave = KRadio, Nombre = "Procesamiento tipo radio", Motivo = RocolaOsTecnicas.SoloConBillar,
                GradoClave = KRadioGrado, Grados = new[] { "Suave", "Media", "Radio" }, GradoFabrica = 1,
                Que = "Todo más parejo: nivel lento, compresor por bandas y recorte suave.",
                Ayuda = "Sube despacio lo bajito y baja lo muy fuerte (de 2 a 4 dB en Suave; las intros bajitas hasta 10 dB en Radio), comprime graves, medios y agudos por separado y recorta suave al final. Sí mueve el volumen, sin saltos.",
            });
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "eq_reactivo", Orden = 40, Clave = KReactivo, Nombre = "Ecualizador que reacciona", Motivo = RocolaOsTecnicas.SoloConBillar,
                Que = "Baja las durezas (2 a 5 kHz) y las eses solo cuando saltan.",
                Ayuda = "Cuando de golpe saltan las durezas o las eses sobre el resto de la música, baja esa zona de 2 a 6 dB solo en ese momento. El resto del tiempo no toca nada. Ayuda con volumen alto y eco.",
            });
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "curva_volumen", Orden = 50, Clave = KVolumen, Nombre = "Graves y agudos según el volumen", Motivo = RocolaOsTecnicas.SoloConBillar,
                Que = "Al bajar el volumen repone los graves y agudos que el oído pierde.",
                Ayuda = "Con el volumen de la rocola en 0 (arriba del todo) hoy no hace nada de día. Solo al bajarlo sube un poco graves y agudos. De noche no devuelve los graves que quita el modo noche (a lo más, un pelo de agudos).",
            });
        }

        // LO QUE LA CADENA B PONE DESPUES DEL ECUALIZADOR DEL DUENO (null/«gan» = la ganancia fija de la cancion y su tope, en lineal, para el recorte de la 1)
        // 'headroomDb' es lo que le queda a la cancion hasta 0 dBFS con su ganancia (la 5 no sube mas que eso mas lo que baja el volumen)
        internal static ISampleProvider Pon(RocolaOsReceta r, ISampleProvider x, Func<double> gananciaLineal, double headroomDb) { return Pon(r, x, gananciaLineal, headroomDb, true); }
        // (la 57, al momento: RocolaOs.TecnicasVivo.cs) anota = false: armadas en el hilo de fondo con los ajustes nuevos, sin tocar la receta
        internal static ISampleProvider Pon(RocolaOsReceta r, ISampleProvider x, Func<double> gananciaLineal, double headroomDb, bool anota)
        {
            if (r == null || r.Cadena != 'B' || x.WaveFormat.Channels != 2) return x;
            if (Reactivo) x = A(r, new RocolaOsReactivoEq(x), anota);
            if (Volumen) x = A(r, new RocolaOsCurvaVolumen(x, headroomDb), anota);
            int g = Radio;
            if (g > 0) x = A(r, new RocolaOsRadio(x, g, gananciaLineal, RocolaOsCadenasNuevas.T, RocolaOsCadenasNuevas.C), anota);
            return x;
        }
        private static T A<T>(RocolaOsReceta r, T p, bool anota) where T : IRocolaOsPieza { return anota ? r.Anota(p) : p; }
        // (la 57) lo que usan estas tres, para saber si cambio algo mientras suena
        internal static string Firma() { int g = Radio; return g.ToString(CultureInfo.InvariantCulture) + (Reactivo ? "r" : "-") + (Volumen ? "v" : "-") + (g > 0 ? "@" + RocolaOsCadenasNuevas.C.ToString("0.00", CultureInfo.InvariantCulture) : ""); }   // (la 59, fallas 9: la 1 recorta en el techo; si se baja a media cancion, se rehace)
        // lo que le queda a la cancion hasta 0 dBFS: lo que sobra de su ganancia (el techo C la deja a C dBTP) mas lo que dista C de 0
        internal static double Holgura(RocolaOsReceta r)
        {
            double sobra = double.IsNaN(r.TechoDb) ? 0.0 : Math.Max(0.0, r.TechoDb - r.GananciaDb);
            return sobra + Math.Max(0.0, -RocolaOsCadenasNuevas.C);
        }
        internal static string Resumen()
        {
            string s = "";
            if (Radio > 0) s += "radio " + new[] { "", "suave", "media", "radio" }[Radio];
            if (Reactivo) s += (s.Length > 0 ? ", " : "") + "eq reactivo";
            if (Volumen) s += (s.Length > 0 ? ", " : "") + "curva por volumen";
            return s;
        }
    }

    // UN BIQUAD DE LA RBJ (normalizado: y = b0 x + z1; z1 = b1 x - a1 y + z2; z2 = b2 x - a2 y) en doble, con su estado
    internal struct RocolaOsBq
    {
        internal double B0, B1, B2, A1, A2, Z1, Z2;
        internal static RocolaOsBq Libre { get { return new RocolaOsBq { B0 = 1.0 }; } }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal double Proc(double x)
        {
            double y = B0 * x + Z1;
            Z1 = B1 * x - A1 * y + Z2;
            Z2 = B2 * x - A2 * y;
            return y;
        }
        // (REV55) sin desnormales en un silencio largo (cuestan decenas de veces mas en x86; como las eses, 28-10-2026): se llama una vez por trozo; lo que se quita es menos de 1e-30
        internal void Limpia() { if (Math.Abs(Z1) < 1e-30) Z1 = 0.0; if (Math.Abs(Z2) < 1e-30) Z2 = 0.0; }
        internal static void Limpia(ref double v) { if (Math.Abs(v) < 1e-30) v = 0.0; }
        internal void Pon(double b0, double b1, double b2, double a0, double a1, double a2) { B0 = b0 / a0; B1 = b1 / a0; B2 = b2 / a0; A1 = a1 / a0; A2 = a2 / a0; }
        internal static RocolaOsBq PasoBajo(double hz, double q, double fs)
        {
            double w = 2 * Math.PI * hz / fs, c = Math.Cos(w), al = Math.Sin(w) / (2 * q); RocolaOsBq b = new RocolaOsBq();
            b.Pon((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al); return b;
        }
        internal static RocolaOsBq PasoAlto(double hz, double q, double fs)
        {
            double w = 2 * Math.PI * hz / fs, c = Math.Cos(w), al = Math.Sin(w) / (2 * q); RocolaOsBq b = new RocolaOsBq();
            b.Pon((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al); return b;
        }
        internal static RocolaOsBq PasoBanda(double hz, double q, double fs)   // ganancia 0 dB en el centro
        {
            double w = 2 * Math.PI * hz / fs, c = Math.Cos(w), al = Math.Sin(w) / (2 * q); RocolaOsBq b = new RocolaOsBq();
            b.Pon(al, 0, -al, 1 + al, -2 * c, 1 - al); return b;
        }
        internal static RocolaOsBq TodoPaso(double hz, double q, double fs)
        {
            double w = 2 * Math.PI * hz / fs, c = Math.Cos(w), al = Math.Sin(w) / (2 * q); RocolaOsBq b = new RocolaOsBq();
            b.Pon(1 - al, -2 * c, 1 + al, 1 + al, -2 * c, 1 - al); return b;
        }
        internal static RocolaOsBq Campana(double hz, double db, double q, double fs)
        {
            double A = Math.Pow(10.0, db / 40.0), w = 2 * Math.PI * hz / fs, c = Math.Cos(w), al = Math.Sin(w) / (2 * q); RocolaOsBq b = new RocolaOsBq();
            b.Pon(1 + al * A, -2 * c, 1 - al * A, 1 + al / A, -2 * c, 1 - al / A); return b;
        }
        // estantes de la RBJ con pendiente S = 1 (sin cresta)
        internal static RocolaOsBq EstanteGrave(double hz, double db, double fs)
        {
            double A = Math.Pow(10.0, db / 40.0), w = 2 * Math.PI * hz / fs, c = Math.Cos(w), s = Math.Sin(w);
            double al = s / 2.0 * Math.Sqrt(2.0), r = 2.0 * Math.Sqrt(A) * al; RocolaOsBq b = new RocolaOsBq();
            b.Pon(A * ((A + 1) - (A - 1) * c + r), 2 * A * ((A - 1) - (A + 1) * c), A * ((A + 1) - (A - 1) * c - r),
                (A + 1) + (A - 1) * c + r, -2 * ((A - 1) + (A + 1) * c), (A + 1) + (A - 1) * c - r);
            return b;
        }
        internal static RocolaOsBq EstanteAgudo(double hz, double db, double fs)
        {
            double A = Math.Pow(10.0, db / 40.0), w = 2 * Math.PI * hz / fs, c = Math.Cos(w), s = Math.Sin(w);
            double al = s / 2.0 * Math.Sqrt(2.0), r = 2.0 * Math.Sqrt(A) * al; RocolaOsBq b = new RocolaOsBq();
            b.Pon(A * ((A + 1) + (A - 1) * c + r), -2 * A * ((A - 1) + (A + 1) * c), A * ((A + 1) + (A - 1) * c - r),
                (A + 1) - (A - 1) * c + r, 2 * ((A - 1) - (A + 1) * c), (A + 1) - (A - 1) * c - r);
            return b;
        }
        internal double MagDb(double hz, double fs)
        {
            double w = 2 * Math.PI * hz / fs;
            double c1 = Math.Cos(w), s1 = Math.Sin(w), c2 = Math.Cos(2 * w), s2 = Math.Sin(2 * w);
            double nr = B0 + B1 * c1 + B2 * c2, ni = -(B1 * s1 + B2 * s2), dr = 1 + A1 * c1 + A2 * c2, di = -(A1 * s1 + A2 * s2);
            return 10.0 * Math.Log10((nr * nr + ni * ni) / (dr * dr + di * di));
        }
    }

    // LA BASE DE LAS TRES PIEZAS: lee de la de antes, la pasa a mono ((L + R) / 2), la procesa por trozos y la escribe igual en los dos canales; el disco continuo (Sigue)
    internal abstract class RocolaOsPiezaMonoB : IRocolaOsPieza
    {
        protected readonly ISampleProvider src;
        protected readonly int tasa;
        private readonly double[] mono = new double[4096];
        private volatile RocolaOsPiezaMonoB anterior;
        private bool empezo;
        protected RocolaOsPiezaMonoB(ISampleProvider s) { src = s; tasa = s.WaveFormat.SampleRate; }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)
        public int Read(float[] buffer, int offset, int count)
        {
            if (!empezo) { empezo = true; RocolaOsPiezaMonoB a = anterior; anterior = null; if (a != null && a.GetType() == GetType()) Hereda(a); }
            int n = src.Read(buffer, offset, count);
            if (n <= 0) return n;
            int cuadros = n / 2;
            for (int c0 = 0; c0 < cuadros; c0 += mono.Length)
            {
                int k = Math.Min(mono.Length, cuadros - c0);
                int p = offset + 2 * c0;
                int va = RocolaOsSonVectores.Puede ? Junta(buffer, p, k) : 0;   // (la 67) de dos en dos (RocolaOs.Son67.cs)
                for (int i = va; i < k; i++) { double v = 0.5 * ((double)buffer[p + 2 * i] + buffer[p + 2 * i + 1]); mono[i] = double.IsFinite(v) ? v : 0.0; }
                Proceso(mono, k);
                va = RocolaOsSonVectores.Puede ? Reparte(buffer, p, k) : 0;
                for (int i = va; i < k; i++) { float f = (float)mono[i]; buffer[p + 2 * i] = f; buffer[p + 2 * i + 1] = f; }
            }
            return n;
        }
        private unsafe int Junta(float[] b, int p, int k) { fixed (float* f = &System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(b)) fixed (double* m = mono) return RocolaOsSonVectores.Junta(f + p, m, k); }
        private unsafe int Reparte(float[] b, int p, int k) { fixed (float* f = &System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(b)) fixed (double* m = mono) return RocolaOsSonVectores.Reparte(m, f + p, k); }
        // procesa 'n' muestras de mono EN SU LUGAR
        protected abstract void Proceso(double[] x, int n);
        // toma el estado de la pieza de la pista anterior del mismo disco (si cuadra)
        protected abstract void Hereda(RocolaOsPiezaMonoB a);
        public void Sigue(IRocolaOsPieza a) { RocolaOsPiezaMonoB p = a as RocolaOsPiezaMonoB; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
    }
}
