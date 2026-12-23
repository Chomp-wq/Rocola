// ROCOLA OS (ventana unica de ajustes): LA SECCION «BILLAR» (la maqueta, S[2]; REDISENO_AJUSTES/PROPUESTA.md). Cada mando hace lo mismo que el suyo de
// Ctrl+F3 (el interruptor «Modo billar», local_auto=) o de Ctrl+F4 (la hojita Billar, RocolaOs.Billar2Hoja.cs): las mismas claves de rocola_os.txt
// (billar_*), lo mismo al cambiarlas (RocolaOs.PonAjuste, la bitacora y el diseno de fondo RocolaOsBillar2.Precalienta) y los limites, pasos y unidades de HOY.
//   Modo billar: localAuto (vale desde la siguiente cancion), el bajo virtual (billar_bajo_virtual, su mezcla billar_bajo_virtual_db; siempre «impares»:
//     billar_bajo_virtual_modo no se toca), «Afinar con el celular…» (la hoja interior) y la memoria del ecualizador (solo se dice).
//   La curva: el dibujo de la hojita (CurvaEqView: la B, la curva del dueno de la memoria del billar y la suma) y billar_paso_alto (de 50 a 150 Hz de 5 en 5),
//     billar_inclinacion (de -1,5 a 0 dB por octava de 0,25 en 0,25), billar_claridad_graves (de 0 a 4 dB de 0,5 en 0,5) y billar_claridad_agudos (de 0 a 3 dB).
//   Hoja «Afinar con el celular»: el punto del local (1 a 8), «Tocar las 8 bandas» (RocolaOsBillar2ProbarBandas: en mono, con la banda que suena a la vista),
//     dBA/dBC (billar_afina_pond), las ocho lecturas del punto (billar_afina_1..8: «63;125;...» con x = sin anotar), «Usar la afinacion» (billar_afinacion)
//     y «Borrar lo anotado» (el punto elegido). Al salir de la hoja o cerrar la ventana el toque de las bandas se para (RocolaOsBillar2ParaBandas).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraBillar()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "billar", Nombre = "Billar", Orden = 30, Color = Color.FromArgb(120, 190, 255),
                Subtitulo = "Para las bocinas repartidas del billar: en mono y sin el grave hondo.",
                Hojas = new[] { "afinar", "bocinas", "tecnicas", "grave" },   // (la 55, TEA) la hoja «tecnicas»: las tecnicas de procesamiento avanzadas   // (D) la hoja «bocinas»: corregir las bocinas con el celular (RocolaOs.BocinasCelularHoja.cs)
                Tarjetas = (f, u, p) => f.UnicaBillarTarjetas(u),
                HojasPrestadas = new[] { "retardo", "tope", "graves" },   // (la 57) las de Bocinas que abre el «Medir…» de las tecnicas 9, 10 y 11
                Hoja = (f, u, n) => n == "afinar" ? f.UnicaBillarHojaAfinar(u) : n == "grave" ? f.UnicaBillarHojaGrave() : n == "bocinas" ? f.UnicaBillarHojaBocinas(u) : n == "tecnicas" ? f.UnicaBillarHojaTecnicas(u)
                    : n == "retardo" || n == "tope" || n == "graves" ? f.UnicaBocinasHoja(u, n) : null,   // (D)
                AlCerrar = f => { f.RocolaOsBillar2ParaBandas(); f.RocolaOsBocinasPara(); RocolaOsBocinasEscucha.Termina(); f.RocolaOsTecPara(); },   // (la 57) ni los clics, rafagas o tonos de las hojas prestadas   // (D) ni el barrido ni la comparacion siguen con la ventana cerrada
            });
        }

        // lo que hace cada mando de la hojita de hoy al cambiar una clave: guardarla, apuntarla y rehacer el diseno de fondo
        private static void UnicaBillarPon(string clave, string valor)
        {
            if (RocolaOs.PonAjuste(clave, valor)) { RocolaOs.Apunta("ventana", "Billar: " + clave + "=" + valor); RocolaOsBillar2.Precalienta(44100); }
        }
        private static string UnicaBillarDec(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',').Replace('-', '−'); }

        private UnicaTarjeta[] UnicaBillarTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            Color cBillar = Color.FromArgb(120, 190, 255), cCurva = Color.FromArgb(120, 230, 165);
            Func<string> callado = () => RocolaOsGrave.CallaBajo ? UnicaGraveBajoCallado : null;   // (la 59)
            Func<string> sinBajo = () => callado() ?? (RocolaOs.AjusteSiNo(RocolaOsBillar2.KBajo) ? null : "Con el bajo virtual apagado no actúa.");
            double[] ultimaClave = null;
            return new[]
            {
                UnicaTarjeta.Nueva("MODO BILLAR", cBillar, 0,
                    UnicaFilas.Interruptor("Modo billar", "Sonido hecho para las bocinas del billar. Vale desde la siguiente canción.", () => localAuto, v => { localAuto = v; f.UnicaAhora(); },
                        fabrica: false, claveConfig: "local_auto"),
                    UnicaFilas.Interruptor("Bajo virtual", "Hace que el bajo se note en bocinas chicas.", () => RocolaOs.AjusteSiNo(RocolaOsBillar2.KBajo),
                        v => UnicaBillarPon(RocolaOsBillar2.KBajo, v ? "1" : "0"), fabrica: true, clave: RocolaOsBillar2.KBajo, motivo: callado),
                    UnicaFilas.Deslizador("Cuánto bajo virtual", null, (int)RocolaOsBillar2Bajo.MezclaMinDb, (int)RocolaOsBillar2Bajo.MezclaMaxDb,
                        () => (int)Math.Round(RocolaOsBillar2.ParamsDeAjustes().BajoVirtualDb), v => UnicaBillarPon(RocolaOsBillar2.KBajoDb, v.ToString(CultureInfo.InvariantCulture)),
                        v => UnicaMen(v, "dB"), fabrica: (int)RocolaOsBillar2Bajo.MezclaDeFabricaDb, clave: RocolaOsBillar2.KBajoDb, motivo: sinBajo),
                    // (la 59) el ecualizador automatico (encendido de fabrica) y el golpe de verdad (apagado): RocolaOs.EqAuto.cs y PicoReal.cs
                    UnicaFilas.Interruptor("Ecualizador automático", "Mueve las barras según cada canción. Las tuyas quedan de retoques.", () => RocolaOs.AjusteSiNo(RocolaOsEqAuto.Clave),
                        v => { UnicaBillarPon(RocolaOsEqAuto.Clave, v ? "1" : "0"); f.RocolaOsEqAutoCambio(); u.Cambio(); }, fabrica: true, clave: RocolaOsEqAuto.Clave, motivo: RocolaOsTecnicas.SoloConBillar,
                        ayuda: "Baja el grave solo en las canciones que traen de más y sube lo que falta, sin volver a medir nada. Sustituye a «Grave limpio» y a la técnica de tono parejo. De noche no sube el grave."),
                    UnicaFilas.Interruptor("Medir los golpes de verdad", "Las que caben ya no quedan bajas. Vale desde la siguiente canción.", () => RocolaOs.AjusteSiNo(RocolaOsPicoReal.Clave),
                        v => UnicaBillarPon(RocolaOsPicoReal.Clave, v ? "1" : "0"), fabrica: false, clave: RocolaOsPicoReal.Clave, motivo: RocolaOsTecnicas.SoloConBillar,
                        ayuda: "Mide en segundo plano la fuerza real de cada canción de la cola. Solo de día. Además, al mover una barra a media canción, ya no baja toda."),
                    UnicaFilas.Botones(UnicaFilas.Boton("Afinar con el celular…", () => u.Abre("afinar"))),
                    UnicaFilas.Botones(UnicaFilas.Boton("Corregir las bocinas con el celular…", () => u.Abre("bocinas"))),   // (D)
                    UnicaFilas.Botones(UnicaFilas.Boton("Técnicas de procesamiento avanzadas…", () => u.Abre("tecnicas"))),   // (la 55, TEA)
                    UnicaFilas.Botones(UnicaFilas.Boton("El grave que retumba…", () => u.Abre("grave"))),   // (la 59) RocolaOs.GraveUnica.cs
                    UnicaFilas.Texto(() => "El ecualizador guarda una memoria aparte para el billar (Sonido › Ecualizador).")),
                UnicaTarjeta.Nueva("LA CURVA DEL BILLAR", cCurva, 1,
                    UnicaFilas.Marca(UnicaFilas.Pieza(150, ancho =>
                    {
                        CurvaEqView cv = new CurvaEqView(); cv.Font = u.FDes; cv.Acento = cCurva; cv.Name = "UnicaCurvaBillar";
                        Action refresca = delegate
                        {
                            RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes();
                            double[] hz = EqCurvaHz, fijo = new double[hz.Length], suma = new double[hz.Length], dueno = null;
                            try { dueno = f.EqDuenoRespuesta(true, hz); } catch { }
                            for (int i = 0; i < hz.Length; i++)
                            {
                                fijo[i] = RocolaOsBillar2Curva.TotalDb(hz[i], p, false);
                                suma[i] = fijo[i] + (dueno != null ? dueno[i] : 0.0);
                            }
                            UnicaGraveSumaCurva(hz, fijo); UnicaGraveSumaCurva(hz, suma);   // (la 59)
                            if (ultimaClave != null && ultimaClave.Length == suma.Length) { bool igual = true; for (int i = 0; i < suma.Length && igual; i++) igual = ultimaClave[i] == suma[i]; if (igual) return; }
                            ultimaClave = suma; cv.Pon(fijo, dueno, suma);
                        };
                        return new UnicaPiezaViva { Pieza = cv, Refresca = refresca };
                    }), null, () =>
                    {
                        RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes();
                        double[] hz = EqCurvaHz, fijo = new double[hz.Length], suma = new double[hz.Length], dueno = null;
                        try { dueno = f.EqDuenoRespuesta(true, hz); } catch { }
                        for (int i = 0; i < hz.Length; i++) { fijo[i] = RocolaOsBillar2Curva.TotalDb(hz[i], p, false); suma[i] = fijo[i] + (dueno != null ? dueno[i] : 0.0); }
                        UnicaGraveSumaCurva(hz, fijo); UnicaGraveSumaCurva(hz, suma);
                        return new[] { hz, fijo, dueno, suma };
                    }),
                    UnicaFilas.Deslizador("Quitar el grave hondo desde", null, (int)RocolaOsBillar2Curva.PasoAltoMin, (int)RocolaOsBillar2Curva.PasoAltoMax,
                        () => (int)Math.Round(RocolaOsBillar2.ParamsDeAjustes().PasoAltoHz / 5.0) * 5, v => UnicaBillarPon(RocolaOsBillar2.KPasoAlto, v.ToString(CultureInfo.InvariantCulture)),
                        v => v + " Hz", fabrica: (int)RocolaOsBillar2Curva.PasoAltoDeFabrica, clave: RocolaOsBillar2.KPasoAlto, paso: 5,
                        motivo: () => RocolaOsTecnicasC.PasoAltoOn ? "Lo manda la técnica «No pedirle a las bocinas lo que no aguantan»." : null),
                    // (la inclinacion va de -1,5 a 0 dB por octava de 0,25 en 0,25: el deslizador cuenta cuartos de dB, a la izquierda menos agudo)
                    UnicaFilas.Deslizador("Inclinación", "Hacia la izquierda, menos agudo.", -6, 0,
                        () => (int)Math.Round(RocolaOsBillar2.ParamsDeAjustes().Inclinacion / 0.25), v => UnicaBillarPon(RocolaOsBillar2.KInclinacion, RocolaOsBillar2.Decimal(0.25 * v)),
                        v => UnicaBillarDec(0.25 * v) + " dB", fabrica: (int)Math.Round(RocolaOsBillar2Curva.InclinacionDeFabrica / 0.25), clave: RocolaOsBillar2.KInclinacion),
                    UnicaFilas.Deslizador("Claridad en graves", null, 0, (int)(RocolaOsBillar2Curva.ClaridadMenosMax * 2),
                        () => (int)Math.Round(RocolaOsBillar2.ParamsDeAjustes().ClaridadMenos * 2), v => UnicaBillarPon(RocolaOsBillar2.KClaridadGraves, RocolaOsBillar2.Decimal(0.5 * v)),
                        v => v == 0 ? "0 dB" : "−" + UnicaBillarDec(0.5 * v) + " dB", fabrica: (int)(RocolaOsBillar2Curva.ClaridadMenosDeFabrica * 2)),
                    UnicaFilas.Deslizador("Claridad en agudos", null, 0, (int)(RocolaOsBillar2Curva.ClaridadMasMax * 2),
                        () => (int)Math.Round(RocolaOsBillar2.ParamsDeAjustes().ClaridadMas * 2), v => UnicaBillarPon(RocolaOsBillar2.KClaridadAgudos, RocolaOsBillar2.Decimal(0.5 * v)),
                        v => v == 0 ? "0 dB" : "+" + UnicaBillarDec(0.5 * v) + " dB", fabrica: (int)(RocolaOsBillar2Curva.ClaridadMasDeFabrica * 2))),
            };
        }

        // ---------------------------------------------------------------- la hoja interior
        private UnicaHoja UnicaBillarHojaAfinar(UnicaCtx u)
        {
            Form1 f = this;
            Color cAfi = Color.FromArgb(120, 200, 255), cApp = Color.FromArgb(120, 230, 165);
            string aviso = "";
            List<UnicaFila> lecturas = new List<UnicaFila>();
            Func<string> sinOs = () => RocolaOs.Activo ? null : UnicaFila.SinRocolaOs;   // (lo anotado se guarda en rocola_os.txt: sin Rocola OS todo esta en gris)
            for (int k = 0; k < 8; k++)
            {
                int b = k;
                lecturas.Add(UnicaFilas.Deslizador(NombreBanda(b), null, AfinaSinMedir, AfinaMaxDb,
                    () => { double d = RocolaOsBillar2.AfinacionDeAjustes().Lecturas[UnicaBillarPunto()][b]; return double.IsNaN(d) ? AfinaSinMedir : (int)Math.Round(d); },
                    v =>
                    {
                        RocolaOsBillar2Afinacion af = RocolaOsBillar2.AfinacionDeAjustes();
                        af.Lecturas[UnicaBillarPunto()][b] = v <= AfinaSinMedir ? double.NaN : v;
                        UnicaBillarGuardaPunto(af);
                    },
                    v => v <= AfinaSinMedir ? "—" : v + " dB", fabrica: AfinaSinMedir, motivo: sinOs, compacto: true, separacion: 7, noDeFabrica: true));   // (lo anotado es de la instalacion: «todo de fabrica» no lo borra)
            }
            return new UnicaHoja
            {
                Titulo = "Afinar con el celular",
                AlSalir = ff => ff.RocolaOsBillar2ParaBandas(),
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("TOCAR Y ANOTAR", cAfi, 0,
                        UnicaFilas.Texto(() => "Una app de sonómetro en el celular, parado donde se juega."),
                        UnicaFilas.Eleccion("Punto del local", "Hasta ocho sitios; se promedian.", new[] { "1", "2", "3", "4", "5", "6", "7", "8" },
                            () => UnicaBillarPunto(), k => { rocolaOsBillar2Punto = k; aviso = ""; u.Refresca(); }, motivo: sinOs, noDeFabrica: true),
                        UnicaFilas.Botones(UnicaFilas.Boton("Tocar las 8 bandas (de grave a agudo)", () => { aviso = f.RocolaOsBillar2ProbarBandas(); }, () => !RocolaOs.Activo)),
                        UnicaFilas.Pieza(30, ancho =>
                        {
                            Rotulo r = new Rotulo(); r.BackColor = Color.Transparent; r.ForeColor = Color.FromArgb(255, 214, 120); r.UseMnemonic = false; r.Font = u.FDes; r.Name = "UnicaBandaGrande";
                            string visto = null;
                            Action refresca = delegate
                            {
                                string g = f.RocolaOsBillar2BandaGrande();
                                string t = g.Length > 0 ? "Suena: " + g : aviso;
                                if (t == visto) return;
                                visto = t; r.Font = g.Length > 0 ? u.FTit : u.FDes; r.Text = t;
                            };
                            return new UnicaPiezaViva { Pieza = r, Refresca = refresca };
                        }, 4),
                        UnicaFilas.Eleccion("Tu app marca en", null, new[] { "dBA", "dBC" }, () => RocolaOsBillar2.AfinacionDeAjustes().Pond == 0 ? 0 : 1,
                            k => UnicaBillarPon(RocolaOsBillar2.KPond, k == 0 ? "A" : "C"), fabrica: 1, clave: RocolaOsBillar2.KPond, noDeFabrica: true),   // (va con las lecturas: datos de la medida)
                        UnicaFilas.Interruptor("Usar la afinación", "Corrige la curva con lo que anotaste.", () => RocolaOs.AjusteSiNo(RocolaOsBillar2.KAfinacion),
                            v => UnicaBillarPon(RocolaOsBillar2.KAfinacion, v ? "1" : "0"), fabrica: true, clave: RocolaOsBillar2.KAfinacion),
                        UnicaFilas.Botones(UnicaFilas.Boton("Borrar lo anotado", () =>
                        {
                            RocolaOsBillar2Afinacion af = RocolaOsBillar2.AfinacionDeAjustes();
                            for (int b = 0; b < 8; b++) af.Lecturas[UnicaBillarPunto()][b] = double.NaN;
                            UnicaBillarGuardaPunto(af);
                        }, () => !RocolaOs.Activo)),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsBillar2Afinacion af = RocolaOsBillar2.AfinacionDeAjustes(); int p = UnicaBillarPunto();
                            return "Punto " + (p + 1) + (af.Vale(p) ? ": vale." : af.Tiene(p) ? ": le faltan bandas de la voz (250 Hz a 2 kHz)." : ": vacío.")
                                + " Puntos que valen: " + af.Validos + (af.Validos > 0 ? " (corrige el " + (af.Fuerza * 100).ToString("0", CultureInfo.InvariantCulture) + " %)." : ".");
                        })),
                    UnicaTarjeta.Nueva("LO QUE MARCÓ LA APP", cApp, 1, lecturas.ToArray()),
                },
            };
        }

        // el punto del local que se anota (se recuerda mientras la rocola siga abierta)
        private static int rocolaOsBillar2Punto;
        private static int UnicaBillarPunto()
        {
            if (rocolaOsBillar2Punto < 0 || rocolaOsBillar2Punto >= RocolaOsBillar2Afinacion.Puntos) rocolaOsBillar2Punto = 0;
            return rocolaOsBillar2Punto;
        }

        // guardar el punto elegido (billar_afina_N) como lo hace la hojita de hoy
        private static void UnicaBillarGuardaPunto(RocolaOsBillar2Afinacion af)
        {
            int k = UnicaBillarPunto();
            string clave = RocolaOsBillar2.KPunto + (k + 1).ToString(CultureInfo.InvariantCulture);
            string t = af.Tiene(k) ? RocolaOsBillar2Afinacion.Texto(af.Lecturas[k]) : "";
            if (RocolaOs.PonAjuste(clave, t)) { RocolaOs.Apunta("ventana", "Billar: " + clave + "=" + t); RocolaOsBillar2.Precalienta(44100); }
        }
    }
}
