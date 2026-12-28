// ROCOLA OS: LA CADENA NUEVA DEL BILLAR (B), SUS PIEZAS (peticion del dueno del 27-11-2026, plan aprobado el mismo dia: CADENA_NUEVA.md §3; lo que
// es cada pieza, por que cada numero y sus pruebas: CADENA_NUEVA_B.md). Solo Rocola OS; sin ganchos. EL CONTRATO DEL MARCO (CADENA_NUEVA.md §8.1,
// RocolaOs.CadenaNuevaPieza.cs): aqui se pone RocolaOsCadenaB.Arma y RocolaOsCadenaB.Huella; el marco (RocolaOs.CadenaNueva*.cs) los llama donde
// va el tramo B de su receta:
//   (arreglos fijos de la medida: el canal mudo copiado, el invertido ya volteado, la continua, el zumbido) -> [ESTE TRAMO, una pieza: mono ->
//   paso alto (y el corte de noche) -> curva del billar -> bajo virtual por bandas] -> ecualizador del dueno (memoria del billar) -> ganancia de la cancion
//   -> noche (su volumen y sus graves de 120 Hz; SU CORTE DE 80 HZ NO: ya va aqui, en la misma curva) -> fundido -> salida.
//
// LA FUNCION «billar_nuevo» (APAGADA de fabrica): la seccion «Billar» de Ctrl+F3 siempre a la vista; sin ella, la hojita
// sale cuando la cadena nueva esta elegida (cadena_nueva=1, la hojita «Cadena» del marco). El tramo B no depende de ella: lo usa el marco cuando
// suena la B (la cadena nueva con el modo billar). Sus ajustes (rocola_os.txt; se leen cada vez que se arma una cancion: un cambio vale desde la
// siguiente, que es la que se vuelve a medir: la huella cambia):
//   billar_paso_alto=80           Hz, de 50 a 150: donde las bocinas dejan de sonar (80 hasta medirlo; el paso alto de 24 dB por octava)
//   billar_inclinacion=-0.75      dB por octava sobre 1 kHz, de 0 a -1.5 (la curva objetivo)
//   billar_claridad_graves=2      dB que se quitan en 250-400 Hz, de 0 a 4
//   billar_claridad_agudos=2      dB que se ponen en 2-4 kHz, de 0 a 3
//   billar_afinacion=1            usar lo medido con el celular (si hay al menos un punto con las bandas de la voz)
//   billar_afina_pond=C           la app del celular mide en dBA (A) o dBC (C)
//   billar_afina_1= ... _8=       lo que marco la app en cada punto: «63;125;250;500;1k;2k;4k;8k» en dB, «x» = sin anotar
//   billar_bajo_virtual=1         el bajo virtual por bandas de 1/3 de octava (ENCENDIDO de fabrica: decision del dueno del 28-11-2026;
//                                 RocolaOs.Billar2Bajo.cs): armonicos exactos de cada banda, homogeneos de grado 1 (no mueven el nivel)
//   billar_bajo_virtual_modo=impares   sus armonicos: «impares» (2.o, 3.o, 4.o y 6.o: el oido arma la nota que se toco) o «pares» (2.o, 4.o y
//                                 6.o, la serie de |x|: una octava arriba)
//   billar_bajo_virtual_db=-10    su mezcla (el 2.o armonico frente a la nota), de -14 a -6 dB
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsBillar2
    {
        internal const string Nombre = "billar_nuevo";
        internal const string KPasoAlto = "billar_paso_alto", KInclinacion = "billar_inclinacion", KClaridadGraves = "billar_claridad_graves",
            KClaridadAgudos = "billar_claridad_agudos", KAfinacion = "billar_afinacion", KPond = "billar_afina_pond", KPunto = "billar_afina_",
            KBajo = "billar_bajo_virtual", KBajoDb = "billar_bajo_virtual_db", KBajoModo = "billar_bajo_virtual_modo";

        // un decimal de un rango (invariante: «-0.75»)
        internal static bool DecimalVale(string v, double min, double max)
        {
            double d;
            return v != null && v.Length > 0 && v.Length <= 12 && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) && d >= min - 1e-9 && d <= max + 1e-9;
        }
        internal static string Decimal(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
        private static double LeeDecimal(string clave, double deFabrica, double min, double max)
        {
            double d;
            string v = RocolaOs.Ajuste(clave);
            if (v == null || !double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) || double.IsNaN(d)) return deFabrica;
            return Math.Max(min, Math.Min(max, d));
        }

        internal static RocolaOsClave[] Claves()
        {
            RocolaOsClave[] c = new RocolaOsClave[11 + RocolaOsBillar2Afinacion.Puntos + RocolaOsTecnicas.Claves().Length];   // (la 55, TEA y TEB: las claves de las tecnicas de procesamiento avanzadas, las que sean)   // (30-11-2026: 9 fijas mas los puntos; con 10 quedaba un hueco vacio que el andamio apuntaba en cada arranque)
            int i = 0;
            c[i++] = RocolaOsClave.Entero(KPasoAlto, (int)RocolaOsBillar2Curva.PasoAltoDeFabrica, (int)RocolaOsBillar2Curva.PasoAltoMin, (int)RocolaOsBillar2Curva.PasoAltoMax, true,
                "cadena nueva del billar: el paso alto en Hz, donde las bocinas dejan de sonar (24 dB por octava, fase lineal; vale desde la siguiente cancion)");
            c[i++] = RocolaOsClave.Texto(KInclinacion, Decimal(RocolaOsBillar2Curva.InclinacionDeFabrica), v => DecimalVale(v, RocolaOsBillar2Curva.InclinacionMin, RocolaOsBillar2Curva.InclinacionMax), true,
                "cadena nueva del billar: la curva objetivo, dB por octava sobre 1 kHz (de 0 a -1.5)");
            c[i++] = RocolaOsClave.Texto(KClaridadGraves, Decimal(RocolaOsBillar2Curva.ClaridadMenosDeFabrica), v => DecimalVale(v, 0, RocolaOsBillar2Curva.ClaridadMenosMax), true,
                "cadena nueva del billar: dB que se quitan en 250-400 Hz (claridad de la voz; de 0 a 4)");
            c[i++] = RocolaOsClave.Texto(KClaridadAgudos, Decimal(RocolaOsBillar2Curva.ClaridadMasDeFabrica), v => DecimalVale(v, 0, RocolaOsBillar2Curva.ClaridadMasMax), true,
                "cadena nueva del billar: dB que se ponen en 2-4 kHz (claridad de la voz; de 0 a 3)");
            c[i++] = RocolaOsClave.SiNo(KAfinacion, true, true, "cadena nueva del billar: usar la afinacion medida con el celular (si hay un punto con las bandas de la voz)");
            c[i++] = RocolaOsClave.Texto(KPond, "C", v => v == "A" || v == "C", true, "cadena nueva del billar: la app del celular mide en dBA (A) o dBC (C)");
            for (int p = 1; p <= RocolaOsBillar2Afinacion.Puntos; p++)
                c[i++] = RocolaOsClave.Texto(KPunto + p.ToString(CultureInfo.InvariantCulture), "", RocolaOsBillar2Afinacion.TextoVale, true,
                    "cadena nueva del billar: lo que marco la app en el punto " + p + " (63;125;250;500;1k;2k;4k;8k en dB, x = sin anotar)");
            c[i++] = RocolaOsClave.SiNo(KBajo, true, true, "cadena nueva del billar: el bajo virtual por bandas (armonicos del grave que las bocinas no dan, sin mover el nivel)");
            c[i++] = RocolaOsClave.Texto(KBajoModo, RocolaOsBillar2Bajo.NombreModo(RocolaOsBillar2Bajo.ModoImpares), v => v == "impares" || v == "pares", true,
                "cadena nueva del billar: los armonicos del bajo virtual: impares (2.o, 3.o y 4.o: la nota que se toco) o pares (la octava de arriba)");
            c[i++] = RocolaOsClave.Entero(KBajoDb, (int)RocolaOsBillar2Bajo.MezclaDeFabricaDb, (int)RocolaOsBillar2Bajo.MezclaMinDb, (int)RocolaOsBillar2Bajo.MezclaMaxDb, true,
                "cadena nueva del billar: la mezcla del bajo virtual en dB (de -14 a -6)");
            // (55, NA, la prueba de oido del modo noche; RocolaOs.NocheForma.cs) la cuna ENCENDIDA de fabrica (el dueno, 14-12-2026: «Haz todo como me
            // recomiendas»: la version 3 de la prueba); la presencia sigue apagada. Sin mando (solo la clave).
            c[i++] = RocolaOsClave.Entero(RocolaOsNocheForma.KForma, 1, 0, 1, true,
                "modo noche: la forma del corte del grave en la cadena del billar: 0 = la de siempre (estante de 120 Hz), 1 = la cuna (-12 dB bajo el paso alto, subiendo a 0 en 170 Hz; sin el estante); vale desde la siguiente cancion");
            c[i++] = RocolaOsClave.Texto(RocolaOsNocheForma.KPresencia, "0", v => DecimalVale(v, 0, RocolaOsNocheForma.PresenciaMax), true,
                "modo noche: dB de presencia fija en 3 kHz que entran con la noche (misma rampa que el volumen; de 0 a 3; 0 = apagado); vale desde la siguiente cancion");
            foreach (RocolaOsClave k in RocolaOsTecnicas.Claves()) c[i++] = k;   // (55, TEA) las tecnicas de procesamiento avanzadas: apagadas de fabrica
            return c;
        }

        // LA AFINACION GUARDADA
        internal static RocolaOsBillar2Afinacion AfinacionDeAjustes()
        {
            RocolaOsBillar2Afinacion a = new RocolaOsBillar2Afinacion();
            a.Pond = RocolaOs.Ajuste(KPond) == "A" ? 0 : 1;
            for (int p = 0; p < RocolaOsBillar2Afinacion.Puntos; p++)
                a.Lecturas[p] = RocolaOsBillar2Afinacion.Lee(RocolaOs.Ajuste(KPunto + (p + 1).ToString(CultureInfo.InvariantCulture)));
            return a;
        }
        // LOS PARAMETROS DE AHORA (sin la noche: la pone quien arma)
        // (D, 4-12-2026) modo: 0 = para sonar (con la correccion del celular que vale ahora: la guardada y encendida, o la que el dueno esta oyendo en
        // «Escuchar con o sin la correccion»), 1 = para MEDIR (solo la guardada: lo que se mide de cada cancion no debe cambiar con lo que se esta
        // comparando), 2 = sin la correccion del celular (con la afinacion de 8 bandas si esta puesta: lo de antes)
        internal static RocolaOsBillar2Params ParamsDeAjustes() { return ParamsDeAjustes(0); }
        internal static RocolaOsBillar2Params ParamsDeAjustes(int modo)
        {
            RocolaOsBillar2Params p = new RocolaOsBillar2Params();
            int hz = RocolaOs.AjusteEntero(KPasoAlto);
            p.PasoAltoHz = hz >= RocolaOsBillar2Curva.PasoAltoMin && hz <= RocolaOsBillar2Curva.PasoAltoMax ? hz : RocolaOsBillar2Curva.PasoAltoDeFabrica;
            p.PasoAltoHz = RocolaOsTecnicasC.PasoAltoEfectivo((int)p.PasoAltoHz); p.AgudosRecorteHz = RocolaOsTecnicasC.RecorteAgudosHz;   // (55, TEC) la tecnica 11: apagada, el de siempre
            p.Inclinacion = LeeDecimal(KInclinacion, RocolaOsBillar2Curva.InclinacionDeFabrica, RocolaOsBillar2Curva.InclinacionMin, RocolaOsBillar2Curva.InclinacionMax);
            p.ClaridadMenos = LeeDecimal(KClaridadGraves, RocolaOsBillar2Curva.ClaridadMenosDeFabrica, 0, RocolaOsBillar2Curva.ClaridadMenosMax);
            p.ClaridadMas = LeeDecimal(KClaridadAgudos, RocolaOsBillar2Curva.ClaridadMasDeFabrica, 0, RocolaOsBillar2Curva.ClaridadMasMax);
            p.Afinacion = RocolaOs.AjusteSiNo(KAfinacion) ? AfinacionDeAjustes().Correccion() : null;
            // (D) la correccion del celular sustituye a la afinacion de 8 bandas (las dos a la vez, nunca)
            // (revision 51, A5) modo 3 = «con la correccion» de la comparacion: la candidata (Vigente da null con «sin ella» puesto)
            double[] celular = modo == 2 ? null : (modo == 1 ? RocolaOsBocinasCelular.Guardada() : modo == 3 ? (RocolaOsBocinasEscucha.Candidata ?? RocolaOsBocinasCelular.Guardada()) : RocolaOsBocinasCelular.Vigente());
            if (celular != null) { p.Celular = celular; p.Afinacion = null; }
            p.NocheForma = RocolaOs.AjusteEntero(RocolaOsNocheForma.KForma) == 1 ? 1 : 0;   // (55, NA) la cuna de la noche (encendida de fabrica desde el 14-12-2026)
            p.MonoBandas = RocolaOsTecnicas.Mono;   // (55, TEA) la tecnica 3: apagada, la huella y la cadena son las de siempre
            p.BajoVirtual = RocolaOs.AjusteSiNo(KBajo) && (modo == 1 || !RocolaOsGrave.CallaBajo);   // (la 59) con «callar el bajo virtual» no suena; la medida (modo 1) lo sigue contando: la huella no cambia
            p.BajoModo = RocolaOsBillar2Bajo.ModoDe(RocolaOs.Ajuste(KBajoModo));
            int db = RocolaOs.AjusteEntero(KBajoDb);
            p.BajoVirtualDb = db >= RocolaOsBillar2Bajo.MezclaMinDb && db <= RocolaOsBillar2Bajo.MezclaMaxDb ? db : RocolaOsBillar2Bajo.MezclaDeFabricaDb;
            return p;
        }
        // LA HUELLA DE AHORA (la de la medida: si cambia, la medida de la salida de una cancion ya no vale)
        internal static string Huella() { RocolaOsBillar2Params p = ParamsDeAjustes(1); RocolaOsPuente.Recuerda(p.Celular); return p.Huella(); }   // (D) la de la medida: solo con la correccion GUARDADA

        // EL DISENO DE FONDO (al arrancar y al cambiar un ajuste): asi quien arma la cadena casi siempre lo encuentra hecho
        private static int precalentando;
        internal static void Precalienta(int tasa, bool cambio = true)
        {
            if (cambio) RocolaOsVivo.Cambio();   // (la 57) lo que suena lo ve y cambia al momento (RocolaOs.TecnicasVivo.cs)
            if (Interlocked.Exchange(ref precalentando, 1) == 1) return;
            try
            {
                RocolaOsBillar2Params p = ParamsDeAjustes(), m = ParamsDeAjustes(1);   // (D) el de medir va con la correccion guardada (sin la que se esta oyendo)
                p.NocheHz = Form1.NocheCorteHz();   // (el de sonar; el de medir va sin noche: si el corte de noche no pasa del paso alto, es el mismo)
                RocolaOs.Hilo("billar2-diseno", delegate
                {
                    try
                    {
                        RocolaOsBillar2Diseno d = RocolaOsBillar2Diseno.Para(tasa, p);
                        RocolaOsBillar2Diseno.Para(tasa, m);
                        RocolaOs.Apunta(Nombre, "diseno " + tasa + " Hz hecho: K=" + d.K + " N=" + d.N + " (" + d.MsDiseno.ToString("0", CultureInfo.InvariantCulture) + " ms) " + d.Huella);
                    }
                    finally { Volatile.Write(ref precalentando, 0); }
                });
            }
            catch (Exception ex) { Volatile.Write(ref precalentando, 0); RocolaOs.Falla(Nombre, "precalentar el diseno", ex); }
        }
    }

    public partial class Form1
    {
        // (la 65, J-4) EL DISENO DE FONDO TAMBIEN SIN LA CLAVE billar_nuevo (apagada de fabrica: es la de la seccion de Ctrl+F3, y su Arranca no corria): con el modo
        // billar puesto, la primera cancion de cada encendido lo calculaba en el hilo de la pantalla (y ~3 MB de golpe). El latido lo pide en cuanto la
        // configuracion esta leida, y otra vez si se pone el modo billar o cambia el corte de noche; hecho, solo compara tres numeros
        private bool rocolaOsBillar2Pedido; private float rocolaOsBillar2PedidoHz;
        internal void RocolaOsBillar2Latido()
        {
            if (!localAuto || !RocolaOsConfigLeida) return;
            float hz = NocheCorteHz();
            if (rocolaOsBillar2Pedido && hz == rocolaOsBillar2PedidoHz) return;
            rocolaOsBillar2Pedido = true; rocolaOsBillar2PedidoHz = hz;
            RocolaOsBillar2.Precalienta(44100, false);
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraBillar2()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsBillar2.Nombre,
                Que = "la seccion «Billar» de Ctrl+F3 siempre a la vista (las piezas de la cadena nueva del billar, B: CADENA_NUEVA.md §3; sin ella, la hojita sale con la cadena nueva elegida)",
                DeFabrica = false,
                Claves = RocolaOsBillar2.Claves(),
                Arranca = f => RocolaOsBillar2.Precalienta(44100),
                AlCambiar = (f, clave) => RocolaOsBillar2.Precalienta(44100),
                Vivo = (f, sb) => sb.Append(RocolaOsBillar2.Nombre).Append("=encendida huella=").Append(RocolaOsBillar2.Huella()).Append('\n'),
            });
            // EL CONTRATO DEL MARCO (CADENA_NUEVA.md §8.1)
            RocolaOsCadenaB.Arma = RocolaOsBillar2ArmaB;
            RocolaOsCadenaB.Huella = RocolaOsBillar2.Huella;
            RocolaOsOrdenes.Si("--prueba-billar2", RocolaOsBillar2Prueba.Corre);
        }

        // RocolaOsCadenaB.Arma: el tramo B de una receta (una sola pieza, anotada). La entrada ya trae el invertido volteado (por los arreglos del
        // marco): el mono no voltea nada. Midiendo: de dia y sin nada de XP (los ajustes son de Rocola OS, una foto; la noche no se mide).
        private static NAudio.Wave.ISampleProvider RocolaOsBillar2ArmaB(RocolaOsReceta r, NAudio.Wave.ISampleProvider entrada)
        {
            if (r == null || entrada == null) return null;
            RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes(r.Midiendo ? 1 : 0);   // (D) midiendo, solo la correccion guardada
            p.NocheHz = r.Midiendo ? 0 : NocheCorteHz();
            RocolaOsBillar2Diseno d = RocolaOsBillar2Diseno.Para(entrada.WaveFormat.SampleRate, p);
            return r.Anota(new RocolaOsBillar2Tramo(entrada, d, false, r.Midiendo ? null : (Func<double>)RocolaOsBillar2MezclaNoche, r.Midiendo ? null : (Func<double>)RocolaOsBillar2GravesNoche, !r.Midiendo));   // (la medida, de dia: sin lo de noche)
        }

        // EL TRAMO B SIN RECETA (las pruebas y quien no use el marco): lo que dejaron los arreglos fijos (estereo o un canal, float, cualquier tasa
        // de 8 kHz para arriba) -> el tramo. voltearDerecho: un canal viene al reves y nadie lo volteo antes (el mono hace (L - R)/2). paraMedir: de
        // dia, sin la mezcla de noche. Nunca lanza: si algo falla, el origen tal cual (y se apunta). Disco continuo: tramo.Sigue(el de la anterior).
        internal static NAudio.Wave.ISampleProvider RocolaOsBillar2Arma(NAudio.Wave.ISampleProvider src, bool voltearDerecho, bool paraMedir)
        {
            if (src == null) return null;
            try
            {
                RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes(paraMedir ? 1 : 0);
                p.NocheHz = NocheCorteHz();
                RocolaOsBillar2Diseno d = RocolaOsBillar2Diseno.Para(src.WaveFormat.SampleRate, p);
                return new RocolaOsBillar2Tramo(src, d, voltearDerecho, paraMedir ? null : (Func<double>)RocolaOsBillar2MezclaNoche, paraMedir ? null : (Func<double>)RocolaOsBillar2GravesNoche, !paraMedir);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsBillar2.Nombre, "armar el tramo B", ex); return src; }
        }
        private static double RocolaOsBillar2MezclaNoche() { return GraveMono.NocheMezcla; }
        internal static float RocolaOsGravesNocheDb { get { return SalaLocal.GravesNocheDb; } set { SalaLocal.GravesNocheDb = value; } }   // (para las pruebas: SalaLocal es privada de Form1)
        private static double RocolaOsBillar2GravesNoche() { return SalaLocal.GravesNocheDb; }   // (1-12-2026, M4) lo que baja el modo noche en el grave (0 de dia); lo publica el reloj de la pantalla
    }
}
