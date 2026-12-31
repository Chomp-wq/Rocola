// ROCOLA OS (ventana unica de ajustes): LA SECCION «SONIDO» (la maqueta, S[0]; REDISENO_AJUSTES/PROPUESTA.md). Cada mando hace lo mismo que el suyo de
// Ctrl+F3 (la de XP: Form1.Ajustes.cs, VentanaAjustes) o de Ctrl+F4 (Sonido, Cadena): la misma variable, la misma clave y los mismos efectos.
//   Volumen: volumen_db y volumen_mudo de rocola_os.txt (SalidaNueva: lo mismo que mueven los botones de atras; -60 a 0 dB). NO entran en «todo de fabrica».
//   De noche: noche=, noche_pct=, noche_desde= (la hora) + noche_desde_min (los minutos, RocolaOs.Noche2230.cs: NUEVO, de 20:00 a 1:00 de media en
//     media hora), «Probar ahora» (PruebaNoche) y la hoja «Graves y madrugada» (noche_graves=, noche_corte=, noche_madrugada=, noche_madrugada_pct=,
//     noche_madrugada_desde=, PruebaMadrugada). Si la noche empieza despues, la madrugada no puede empezar antes que ella (se sube sola).
//   Las canciones: saltar_silencios= (con SiguienteConElInterruptor), agudos_mp3 y tono_parejo (rocola_os.txt; valen desde la siguiente cancion).
//   Ecualizador: las 10 bandas (EqDuenoCambiaBanda: se oye al momento), «Todo en 0», «Oir sin ecualizador (15 s)» y la curva (CurvaEqView).
//   La biblioteca: lo de RocolaOs.MedidaFichaHoja.cs (resumen y «las mas pedidas que peor suenan») y RocolaOs.CadenaNuevaCopias.cs (las copias).
using System;
using System.Collections.Generic;
using System.Threading;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    // (el volumen del dueno con la salida nueva, puesto por la ventana: lo mismo que Teclas, sin pasos)
    internal static partial class SalidaNueva
    {
        internal static void UnicaPon(int db, bool silencio)
        {
            PonVolumen(db, silencio);
            RocolaOs.PonAjuste(ClaveVolumen, VolumenDb.ToString(CultureInfo.InvariantCulture));
            RocolaOs.PonAjuste(ClaveMudo, silencio ? "1" : "0");
        }
    }

    public partial class Form1
    {
        private static readonly Color unicaVerde = Color.FromArgb(120, 230, 165), unicaAzul = Color.FromArgb(120, 190, 255), unicaLila = Color.FromArgb(178, 152, 255), unicaNaranja = Color.FromArgb(255, 196, 120);
        private static string UnicaMen(int v, string u) { return (v < 0 ? "−" + (-v) : v.ToString(CultureInfo.InvariantCulture)) + " " + u; }
        private static string UnicaHora(int medias) { return ((medias / 2) % 24).ToString(CultureInfo.InvariantCulture) + ":" + (medias % 2 == 0 ? "00" : "30"); }
        private static string UnicaMiles(int n) { return n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' '); }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraSonido()
        {
            // la clave de los minutos de la noche (RocolaOs.Noche2230.cs la leia sin declarar): la declara esta funcion para poder guardarla
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "ventana-unica", Que = "la ventana unica de ajustes (Ctrl+F3): lo que guarda sin otra funcion que lo declare", DeFabrica = true, Siempre = true,
                Claves = new[] { RocolaOsClave.Entero(RocolaOsNocheMinClave, RocolaOsNocheMinFabrica, 0, 59, true, "los minutos a los que empieza el modo noche (con noche_desde=, la hora): 0 o 30 los pone la ventana") },
            });
            UnicaRegistra(new UnicaSeccion
            {
                Id = "sonido", Nombre = "Sonido", Orden = 10, Color = unicaVerde,
                Subtitulo = "Lo de todos los días. Todo se oye al instante en la canción que suena.",
                Hojas = new[] { "noche", "eq", "bib", "copias" },
                Tarjetas = (f, u, p) => f.UnicaSonidoTarjetas(u),
                Hoja = (f, u, n) => f.UnicaSonidoHoja(u, n),
                AlCerrar = f => f.EqDuenoSinTermina(),   // «Oir sin ecualizador» nunca queda puesto con la ventana cerrada
            });
        }

        // ---------------------------------------------------------------- las horas de la noche
        // «Empieza a las»: de las 20:00 a la 1:00 de media en media hora (el valor son medias horas desde las 0:00 de la tarde: 40 = 20:00, 45 = 22:30, 50 = 1:00)
        private static int UnicaNocheInicio()
        {
            int mm = RocolaOsNocheMinFabrica;
            try { int x; string v = RocolaOs.Ajuste(RocolaOsNocheMinClave); if (v != null && int.TryParse(v.Trim(), out x)) mm = x; } catch { }
            int h = nocheDesde, med = 0;
            if (mm >= 45) { h = (h + 1) % 24; } else if (mm >= 15) med = 1;
            int v2 = (h < 12 ? h + 24 : h) * 2 + med;
            return Math.Max(40, Math.Min(50, v2));
        }
        private void UnicaNochePonInicio(int v)
        {
            v = Math.Max(40, Math.Min(50, v));
            int h = (v / 2) % 24, m = (v % 2) * 30;
            nocheDesde = h;
            RocolaOs.PonAjuste(RocolaOsNocheMinClave, m.ToString(CultureInfo.InvariantCulture));
            rocolaOsNocheMin = -1;       // (RocolaOsNocheEnRango lo vuelve a leer)
            nocheMirada = 0;             // (y la hora de la noche se mira otra vez ya)
            // la madrugada no puede empezar antes que la noche: si quedo antes, se sube a la hora entera siguiente
            int minM = Math.Max(22, (v + 1) / 2), efec = nocheMadDesde >= 22 ? nocheMadDesde : nocheMadDesde + 24;
            if (efec < minM) nocheMadDesde = minM % 24;
        }
        private static int UnicaMadMin() { return Math.Max(22, (UnicaNocheInicio() + 1) / 2); }

        // ---------------------------------------------------------------- las horas de la noche de viernes y sabado (U2, 2-12-2026; RocolaOs.NocheFinde.cs)
        // «Viernes y sabado empieza a las»: de las 20:00 a la 1:00 de media en media hora, como «Empieza a las» (tope: ni mas temprano que el
        // horario de entre semana permite, ni mas tarde que la 1:00, para que la madrugada pueda empezar despues y la noche no se coma el dia)
        private static bool RocolaOsNocheFindeLee() { try { return RocolaOs.Ajuste(RocolaOsNocheHorario.ClaveFinde) == "1"; } catch { return false; } }
        private static int UnicaFindeInicio()
        {
            int h = RocolaOsNocheEntero(RocolaOsNocheHorario.ClaveDesde, RocolaOsNocheHorario.DesdeFabrica, 0, 23), mm = RocolaOsNocheEntero(RocolaOsNocheHorario.ClaveDesdeMin, RocolaOsNocheHorario.DesdeMinFabrica, 0, 59), med = 0;
            if (mm >= 45) { h = (h + 1) % 24; } else if (mm >= 15) med = 1;
            return Math.Max(40, Math.Min(50, (h < 12 ? h + 24 : h) * 2 + med));
        }
        private static int UnicaFindeMad()
        {
            int m = RocolaOsNocheEntero(RocolaOsNocheHorario.ClaveMadrugada, RocolaOsNocheHorario.MadrugadaFabrica, 0, 23);
            if (!(m >= 22 || m <= 6)) m = RocolaOsNocheHorario.MadrugadaFabrica;
            return m >= 22 ? m : m + 24;
        }
        private static int UnicaFindeMadMin() { return Math.Max(22, (UnicaFindeInicio() + 1) / 2); }
        private void UnicaFindePonInicio(int v)
        {
            v = Math.Max(40, Math.Min(50, v));
            RocolaOs.PonAjuste(RocolaOsNocheHorario.ClaveDesde, ((v / 2) % 24).ToString(CultureInfo.InvariantCulture));
            RocolaOs.PonAjuste(RocolaOsNocheHorario.ClaveDesdeMin, ((v % 2) * 30).ToString(CultureInfo.InvariantCulture));
            RocolaOsNocheCfgOlvida(); nocheMirada = 0;
            int minM = UnicaFindeMadMin();   // la madrugada no puede empezar antes que la noche: si quedo antes, se sube a la hora entera siguiente
            if (UnicaFindeMad() < minM) RocolaOs.PonAjuste(RocolaOsNocheHorario.ClaveMadrugada, (minM % 24).ToString(CultureInfo.InvariantCulture));
            RocolaOsNocheCfgOlvida();
        }
        private void UnicaFindePonMad(int v)
        {
            v = Math.Max(UnicaFindeMadMin(), Math.Min(30, v));
            RocolaOs.PonAjuste(RocolaOsNocheHorario.ClaveMadrugada, (v % 24).ToString(CultureInfo.InvariantCulture));
            RocolaOsNocheCfgOlvida(); nocheMirada = 0;
        }

        // ---------------------------------------------------------------- la pagina
        private UnicaTarjeta[] UnicaSonidoTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            Func<string> sinNoche = () => (nocheOn || f.SegundosPruebaNoche > 0) ? null : "Con el modo noche apagado no actúa.";
            return new[]
            {
                UnicaTarjeta.Nueva("VOLUMEN", unicaVerde, 0,
                    UnicaFilas.Deslizador("Volumen de la rocola", "Lo mismo que los dos botones de atrás.", SalidaNueva.VolumenMinDb, SalidaNueva.VolumenMaxDb,
                        () => SalidaNueva.VolumenDb, v => SalidaNueva.UnicaPon(v, SalidaNueva.Mudo), v => UnicaMen(v, "dB"), clave: SalidaNueva.ClaveVolumen, noDeFabrica: true),
                    UnicaFilas.Interruptor("Silencio", null, () => SalidaNueva.Mudo, m => SalidaNueva.UnicaPon(SalidaNueva.VolumenDb, m), clave: SalidaNueva.ClaveMudo, noDeFabrica: true)),
                UnicaTarjeta.Nueva("DE NOCHE", unicaAzul, 0,
                    UnicaFilas.Interruptor("Modo noche", "Baja el volumen poco a poco para no molestar a los vecinos.", () => nocheOn, v => { nocheOn = v; f.UnicaAhora(); },
                        fabrica: true, claveConfig: "noche"),
                    UnicaFilas.Deslizador("Empieza a las", "Tarda una hora en bajar. A las 7 vuelve a subir.", 40, 50, () => UnicaNocheInicio(), v => { f.UnicaNochePonInicio(v); f.UnicaAhora(); },
                        UnicaHora, fabrica: 45, clave: RocolaOsNocheMinClave, claveConfig: "noche_desde", nuevo: true),
                    // (U2, 2-12-2026) otro horario las noches de viernes y sabado: la hora y los minutos en sus claves, la fila habla de medias horas como «Empieza a las»
                    UnicaFilas.Interruptor("Otro horario viernes y sábado", "Las noches de viernes y sábado baja más tarde (las horas, en «Graves y madrugada…»).", () => RocolaOsNocheFindeLee(),
                        v => { RocolaOs.PonAjuste(RocolaOsNocheHorario.ClaveFinde, v ? "1" : "0"); RocolaOsNocheCfgOlvida(); f.nocheMirada = 0; f.UnicaAhora(); },
                        fabrica: false, clave: RocolaOsNocheHorario.ClaveFinde, nuevo: true),
                    UnicaFilas.Deslizador("Cuánto se oye de noche", null, NochePctMin, NochePctMax, () => nochePct, v => { nochePct = Math.Max(NochePctMin, Math.Min(NochePctMax, v)); f.UnicaAhora(); },
                        v => v + " %", fabrica: 80, claveConfig: "noche_pct"),
                    UnicaFilas.Botones(
                        UnicaFilas.Boton(() => f.SegundosPruebaNoche > 0 && !f.ProbandoMadrugada ? "Quitar prueba" : "Probar ahora", () => f.PruebaNoche()),
                        UnicaFilas.Boton("Graves y madrugada…", () => u.Abre("noche")))),
                UnicaTarjeta.Nueva("LAS CANCIONES", unicaLila, 1,
                    UnicaFilas.Interruptor("Saltar los silencios largos", "Los huecos mudos a media canción.", () => saltaSilencios,
                        v => { bool antes = saltaSilencios; saltaSilencios = v; if (saltaSilencios != antes) try { f.SiguienteConElInterruptor(); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "saltar los silencios (la siguiente)", ex); } f.UnicaAhora(); }, fabrica: true, claveConfig: "saltar_silencios"),
                    UnicaFilas.Interruptor("Arreglar agudos y huecos de MP3 viejos", "Solo en los de poca calidad. Vale desde la siguiente canción.", () => RocolaOsCadenasNuevas.Agudos,
                        v => { RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveAgudos, v ? "1" : "0"); RocolaOsCadenasNuevas.Apunta("Ctrl+F3 (ventana única): agudos_mp3=" + (v ? "1" : "0")); },
                        fabrica: false, clave: RocolaOsCadenasNuevas.ClaveAgudos,
                        motivo: () => localAuto ? "Con el modo billar no actúa." : null),   // (la 59: solo en la cadena normal; antes no lo decia)
                    UnicaFilas.ConCondicion(UnicaFilas.Interruptor("Tono parejo entre canciones", "Corrige un poco las muy opacas o muy chillonas.", () => RocolaOsCadenasNuevas.Tono,
                        v => { RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveTono, v ? "1" : "0"); RocolaOsCadenasNuevas.Apunta("Ctrl+F3 (ventana única): tono_parejo=" + (v ? "1" : "0")); },
                        fabrica: false, clave: RocolaOsCadenasNuevas.ClaveTono), () => localAuto)),   // (solo actua en la cadena normal)
                UnicaTarjeta.Nueva("ECUALIZADOR Y BIBLIOTECA", unicaNaranja, 1,
                    UnicaFilas.Texto(() => f.UnicaEqResumen()),
                    UnicaFilas.Botones(UnicaFilas.Boton("Ecualizador…", () => u.Abre("eq"))),
                    UnicaFilas.Texto(() => f.UnicaMedidasTexto(), () => RocolaOsMedidaTabla.Cuantas > 0 ? UnicaLuz.Bien : UnicaLuz.Aviso),
                    UnicaFilas.Botones(UnicaFilas.Boton("La biblioteca…", () => u.Abre("bib")))),
            };
        }

        // (para la prueba: el texto de rocola_config.txt como lo guarda XP)
        internal string UnicaTextoConfig() { return TextoConfig(); }

        // lo que hace cada mando de hoy tras cambiar algo de XP: el letrero de lo que suena y la hora de la noche
        private void UnicaAhora() { try { UpdateNowPlayingUI(); } catch { } }

        private string UnicaEqResumen()
        {
            bool bil = EqDuenoModoBillar;
            int[] m = EqDuenoMedios(bil);
            string[] nom = { "31 Hz", "63 Hz", "125 Hz", "250 Hz", "500 Hz", "1 kHz", "2 kHz", "4 kHz", "8 kHz", "16 kHz" };
            List<string> l = new List<string>();
            for (int i = 0; i < m.Length && i < nom.Length; i++)
                if (m[i] != 0) l.Add(nom[i] + " " + (m[i] > 0 ? "+" : "−") + Math.Abs(m[i] * 0.5).ToString("0.#", CultureInfo.InvariantCulture).Dec());
            string mem = bil ? " (memoria del billar)" : "";
            string que = bil && RocolaOsEqAuto.Puesto ? "Tus retoques" : "Tu ecualizador";   // (la 59) con el automatico, sus barras son retoques
            if (l.Count == 0) return que + ": todo en 0." + mem;
            return que + ": " + string.Join(", ", l.GetRange(0, Math.Min(3, l.Count))) + (l.Count > 3 ? " y " + (l.Count - 3) + " más" : "") + " dB." + mem;
        }
        private string UnicaMedidasTexto()
        {
            int n = RocolaOsMedidaTabla.Cuantas, falta = RocolaOsMedidaTrabajo.FaltanPorMedir;   // (U2) -1 mientras se arma la lista del repaso: no se inventa un total
            return n == 0 ? "Aún no hay canciones medidas." : falta < 0 ? "Medidas " + UnicaMiles(n) + " canciones." : "Medidas " + UnicaMiles(n) + " de " + UnicaMiles(n + falta) + " canciones.";
        }

        // ---------------------------------------------------------------- las hojas interiores
        private UnicaHoja UnicaSonidoHoja(UnicaCtx u, string nombre)
        {
            switch (nombre)
            {
                case "noche": return UnicaHojaNoche(u);
                case "eq": return UnicaHojaEq(u);
                case "bib": return UnicaHojaBiblioteca(u);
                case "copias": return UnicaHojaCopias(u);
            }
            return null;
        }

        private UnicaHoja UnicaHojaNoche(UnicaCtx u)
        {
            Form1 f = this;
            Func<bool> viva = () => nocheOn || f.SegundosPruebaNoche > 0;
            Func<bool> sinFinde = () => !RocolaOsNocheFindeLee();   // con «Otro horario» apagado, sus horas no salen

            Func<bool> madViva = () => (nocheOn && nocheMadrugada) || (f.SegundosPruebaNoche > 0 && f.ProbandoMadrugada);
            return new UnicaHoja
            {
                Titulo = "Graves y madrugada",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("DE NOCHE, MENOS GRAVE", unicaAzul, 0,
                        UnicaFilas.Deslizador("Graves de noche", "El grave es lo que más atraviesa el muro.", 0, NocheGravesMax, () => nocheGraves,
                            v => { nocheGraves = Math.Max(0, Math.Min(NocheGravesMax, v)); }, v => v == 0 ? "sin bajar" : UnicaMen(-v, "dB"), fabrica: 8, claveConfig: "noche_graves",
                            // (REV55) con el modo billar y la cuna de noche (noche_forma=1, de fabrica desde el 14-12-2026) el estante de 120 Hz no se arma: este mando no actua alli
                            motivo: () => !viva() ? "Con el modo noche apagado no actúa." : localAuto && nocheCorte > 0 && RocolaOs.AjusteEntero(RocolaOsNocheForma.KForma) == 1 ? "Con el modo billar la noche va con la cuna: no actúa." : null),
                        UnicaFilas.Deslizador("Cortar el grave más hondo", "Quita lo de debajo de esa nota. A la izquierda, nada.", 0, (NocheCorteMax - 30) / 10,
                            () => nocheCorte <= 0 ? 0 : Math.Max(1, Math.Min((NocheCorteMax - 30) / 10, (nocheCorte - 30 + 5) / 10)),
                            v => { nocheCorte = v <= 0 ? 0 : Math.Max(NocheCorteMin, Math.Min(NocheCorteMax, 30 + 10 * v)); },
                            v => v == 0 ? "apagado" : (30 + 10 * v) + " Hz", fabrica: 5, claveConfig: "noche_corte",
                            motivo: () => viva() ? null : "Con el modo noche apagado no actúa.")),
                    // (U2, 2-12-2026) las horas del otro horario de viernes y sabado (el interruptor esta en la pagina, junto a «Empieza a las»; con las dos filas en la
                    // pagina esta pedia 665 px de 596 y se desplazaba: aqui caben sin desplazar)
                    UnicaTarjeta.Nueva("NOCHES DE VIERNES Y SÁBADO", unicaNaranja, 0,
                        UnicaFilas.ConCondicion(UnicaFilas.Deslizador("Viernes y sábado desde las", "Con «Otro horario viernes y sábado» encendido.", 40, 50, () => UnicaFindeInicio(), v => { f.UnicaFindePonInicio(v); f.UnicaAhora(); },
                            UnicaHora, fabrica: 47, clave: RocolaOsNocheHorario.ClaveDesdeMin), sinFinde),
                        UnicaFilas.ConCondicion(UnicaFilas.Deslizador("…y la madrugada desde las", "Nunca antes de que empiece la noche.", 22, 30, () => Math.Max(UnicaFindeMadMin(), UnicaFindeMad()),
                            v => { f.UnicaFindePonMad(v); f.UnicaAhora(); }, v => (v % 24) + " h", fabrica: 26, clave: RocolaOsNocheHorario.ClaveMadrugada,
                            minFn: UnicaFindeMadMin), sinFinde)),
                    UnicaTarjeta.Nueva("DE MADRUGADA", unicaLila, 1,
                        UnicaFilas.Interruptor("Más bajo de madrugada", "Otra bajada de una hora, con menos grave todavía.", () => nocheMadrugada, v => { nocheMadrugada = v; },
                            fabrica: true, claveConfig: "noche_madrugada"),
                        UnicaFilas.Deslizador("Cuánto se oye de madrugada", "Nunca más alto que de noche.", NochePctMin, NochePctMax, () => nocheMadPct,
                            v => { nocheMadPct = Math.Max(NochePctMin, Math.Min(NochePctMax, v)); }, v => v + " %", fabrica: 70, claveConfig: "noche_madrugada_pct",
                            motivo: () => madViva() ? null : "Necesita el modo noche y la madrugada (o la prueba)."),
                        UnicaFilas.Deslizador("Desde las", "Nunca antes de que empiece la noche.", 22, 30, () => Math.Max(UnicaMadMin(), nocheMadDesde >= 22 ? nocheMadDesde : nocheMadDesde + 24),
                            v => { nocheMadDesde = Math.Max(UnicaMadMin(), Math.Min(30, v)) % 24; nocheMirada = 0; }, v => (v % 24) + " h", fabrica: 25, claveConfig: "noche_madrugada_desde",
                            minFn: UnicaMadMin, motivo: () => madViva() ? null : "Necesita el modo noche y la madrugada (o la prueba)."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => f.ProbandoMadrugada ? "Quitar prueba" : "Probar la madrugada", () => f.PruebaMadrugada())))
                },
            };
        }

        private UnicaHoja UnicaHojaEq(UnicaCtx u)
        {
            Form1 f = this;
            string[] nom = { "31 Hz", "63 Hz", "125 Hz", "250 Hz", "500 Hz", "1 kHz", "2 kHz", "4 kHz", "8 kHz", "16 kHz" };
            Func<int, string> txt = v =>
            {
                double d = v * 0.5; string t = d == 0.0 ? "0" : d.ToString("+0.0;-0.0", CultureInfo.InvariantCulture).Dec().Replace('-', '−');
                if (t.EndsWith(",0")) t = t.Substring(0, t.Length - 2);
                return t + " dB";
            };
            List<UnicaFila> bandas = new List<UnicaFila>();
            for (int i = 0; i < EcualizadorDueno.Bandas; i++)
            {
                int b = i;
                bandas.Add(UnicaFilas.Deslizador(nom[i], null, -24, 24, () => (int)Math.Round(f.EqDuenoDb(f.EqDuenoModoBillar, b) * 2.0), v => { f.EqDuenoCambiaBanda(b, v * 0.5); RocolaOsEqAuto.GuardaRetoques(); }, txt,
                    fabrica: 0, compacto: true, separacion: 7, claveConfig: "eq_dueno"));
            }
            bandas.Add(UnicaFilas.Botones(
                UnicaFilas.Boton("Todo en 0", () => { f.EqDuenoCero(f.EqDuenoModoBillar); RocolaOsEqAuto.GuardaRetoques(); u.Cambio(); }),
                UnicaFilas.Boton(() => f.EqDuenoSinPuesto ? "Ponerlo (" + f.EqDuenoSinSegundos + " s)" : "Oír sin ecualizador (15 s)", () => f.EqDuenoSinCambia())));
            double[] ultima = null;
            return new UnicaHoja
            {
                Titulo = "Ecualizador",
                AlSalir = ff => ff.EqDuenoSinTermina(),   // fuera de esta hoja nunca queda quitado
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva(f.EqDuenoModoBillar && RocolaOsEqAuto.Puesto ? "TUS RETOQUES" : "TUS DIEZ BANDAS", unicaNaranja, 0, bandas.ToArray()),
                    UnicaTarjeta.Nueva("LA CURVA", unicaAzul, 1,
                        UnicaFilas.Marca(UnicaFilas.Pieza(168, ancho =>
                        {
                            CurvaEqView cv = new CurvaEqView(); cv.Font = u.FDes; cv.Acento = unicaNaranja; cv.Name = "UnicaCurvaEq";
                            Action refresca = delegate
                            {
                                bool bil = f.EqDuenoModoBillar;
                                double[] fj = f.EqDuenoFijoRespuesta(EqCurvaHz), du = f.EqDuenoRespuesta(bil, EqCurvaHz), su = new double[EqCurvaHz.Length];
                                for (int k = 0; k < du.Length; k++) su[k] = fj[k] + du[k];
                                if (ultima != null && ultima.Length == du.Length) { bool igual = true; for (int k = 0; k < du.Length && igual; k++) igual = ultima[k] == du[k]; if (igual) return; }
                                ultima = du; cv.Pon(fj, du, su);
                            };
                            return new UnicaPiezaViva { Pieza = cv, Refresca = refresca };
                        }), null, () =>
                        {
                            bool bil = f.EqDuenoModoBillar;
                            double[] fj = f.EqDuenoFijoRespuesta(EqCurvaHz), du = f.EqDuenoRespuesta(bil, EqCurvaHz), su = new double[EqCurvaHz.Length];
                            for (int k = 0; k < du.Length; k++) su[k] = fj[k] + du[k];
                            return new[] { EqCurvaHz, fj, du, su };
                        }),
                        UnicaFilas.Texto(() => f.EqDuenoModoBillar && RocolaOsEqAuto.Puesto ? "Ecualizador automático encendido: estas barras son retoques sobre lo que la rocola pone en cada canción. Tu curva guardada vuelve al apagarlo."
                            : f.EqDuenoModoBillar ? "Editando la memoria del modo billar. La normal tiene la suya y cambia sola al apagarlo."
                            : "Editando la memoria normal. El modo billar tiene la suya y cambia sola al prenderlo.")),
                },
            };
        }

        private static readonly List<string[]> unicaPeorVacia = new List<string[]>();
        private volatile List<string[]> unicaPeor;      // lo ultimo que se supo (null: aun nada)
        private long unicaPeorHuella, unicaPeorCuando; private int unicaPeorHaciendo;

        // en el hilo de la pantalla: rapido. Se vuelve a ordenar solo si cambio el numero de fichas o las veces pedidas (o cada minuto)
        private void UnicaPeorPide()
        {
            try
            {
                if (Interlocked.CompareExchange(ref unicaPeorHaciendo, 1, 0) != 0) return;
                Dictionary<string, int> veces = new Dictionary<string, int>(songCounts, songCounts.Comparer);
                RocolaOs.Hilo("unica:peor", delegate
                {
                    try
                    {
                        ICollection<RocolaOsFicha> todas = RocolaOsFichas.Todas;
                        long h = todas.Count; foreach (int v in veces.Values) h = unchecked(h * 31 + v);
                        long ahora = Environment.TickCount64;
                        if (unicaPeor != null && h == unicaPeorHuella && ahora - unicaPeorCuando < 60000) return;
                        List<string[]> l = new List<string[]>();
                        foreach (KeyValuePair<RocolaOsFicha, int> kv in RocolaOsPeorSuenan(todas, veces, 6))
                            l.Add(new[] { Path.GetFileNameWithoutExtension(kv.Key.Ruta), kv.Key.Que() });
                        unicaPeorHuella = h; unicaPeorCuando = ahora; unicaPeor = l;
                    }
                    catch (Exception ex) { RocolaOs.Falla("ventana-unica", "la biblioteca", ex); }
                    finally { Volatile.Write(ref unicaPeorHaciendo, 0); }
                });
            }
            catch (Exception ex) { Volatile.Write(ref unicaPeorHaciendo, 0); RocolaOs.Falla("ventana-unica", "la biblioteca", ex); }
        }

        private UnicaHoja UnicaHojaBiblioteca(UnicaCtx u)
        {
            Form1 f = this;
            // (la 59, dueno-f3-14) «las que peor suenan» se calcula en otro hilo (recorre todas las fichas); la hoja ensena lo ultimo que se supo
            long ultimo = long.MinValue / 2;
            Action recalcula = delegate
            {
                long ahora = Environment.TickCount64;
                if (ahora - ultimo < 5000) return;
                ultimo = ahora;
                f.UnicaPeorPide();
            };
            // (1-12-2026, paquete S2) cuantas suenan a su volumen y cuanto mas bajas quedan las que no caben: la cuenta de la cadena que suena (con el ecualizador del
            // dueno), la misma que decide la ganancia; y, si otro nivel emparejaria a casi todas, el renglon y el boton para ponerlo
            Func<bool> sinOtro = delegate { try { int n; return !RocolaOsTechoNivel.OtroNivel(f.RocolaOsTechoCuentaAhora(), RocolaOsCadenasNuevas.T, out n); } catch { return true; } };
            Func<int> otro = delegate { try { int n; return RocolaOsTechoNivel.OtroNivel(f.RocolaOsTechoCuentaAhora(), RocolaOsCadenasNuevas.T, out n) ? n : (int)RocolaOsCadenasNuevas.T; } catch { return (int)RocolaOsCadenasNuevas.T; } };
            return new UnicaHoja
            {
                Titulo = "La biblioteca",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("LA MEDIDA", unicaVerde, 0,
                        UnicaFilas.Texto(() => { int n = RocolaOsMedidaTabla.Cuantas;
                            return n == 0 ? "Aún no hay canciones medidas." : UnicaMiles(n) + " canciones medidas."; },
                            () => RocolaOsMedidaTabla.Cuantas > 0 ? UnicaLuz.Bien : UnicaLuz.Aviso),
                        // (U2, 2-12-2026) cuanto falta y cuanto tardara, del ritmo de las ultimas horas (RocolaOs.MedidaRepaso.cs), y el mando «solo con la rocola libre»
                        UnicaFilas.Texto(() => RocolaOsRepasoTexto()),
                        // (la 68) apagada, el procesador descansa cuando nadie la usa (menos ruido electrico)
                        UnicaFilas.Interruptor("Medir tu música de fondo", "Apagado, solo se mide lo que piden y hay menos ruido.",
                            () => RocolaOs.AjusteSiNo(RocolaOsMedidaTrabajo.ClaveFondo), v => { RocolaOs.PonAjuste(RocolaOsMedidaTrabajo.ClaveFondo, v ? "1" : "0"); RocolaOsMedidaTrabajo.SoloCallada = RocolaOsMedidaTrabajo.LeeSolo(); RocolaOsMedidaTrabajo.Avisa(); },
                            fabrica: true, clave: RocolaOsMedidaTrabajo.ClaveFondo, nuevo: true),
                        UnicaFilas.Interruptor("Medir tu música solo con la rocola libre", "Se pausa si alguien la usa o suena algo. Lo que piden se mide siempre.",
                            () => RocolaOs.AjusteSiNo(RocolaOsMedidaTrabajo.ClaveSoloCallada), v => { RocolaOs.PonAjuste(RocolaOsMedidaTrabajo.ClaveSoloCallada, v ? "1" : "0"); RocolaOsMedidaTrabajo.SoloCallada = RocolaOsMedidaTrabajo.LeeSolo(); },
                            fabrica: true, clave: RocolaOsMedidaTrabajo.ClaveSoloCallada, nuevo: true,
                            motivo: () => RocolaOs.AjusteSiNo(RocolaOsMedidaTrabajo.ClaveFondo) ? null : "Necesita «Medir tu música de fondo», arriba."),
                        UnicaFilas.Texto(() => RocolaOsTechoNivel.TextoCuantasCaben(f.RocolaOsTechoCuentaAhora())),
                        UnicaFilas.ConCondicion(UnicaFilas.Texto(() => RocolaOsTechoNivel.TextoOtroNivel(otro(), RocolaOsCadenasNuevas.T)), sinOtro),
                        UnicaFilas.ConCondicion(UnicaFilas.Botones(UnicaFilas.Boton(() => "Poner el nivel en " + RocolaOsTechoNivel.Menos(otro()),
                            () => { f.RocolaOsPonNivelPropuesto(); }, () => !RocolaOs.Activo)), sinOtro),   // (guarda nivel_lufs: sin Rocola OS no hay donde)
                        UnicaFilas.ConCondicion(UnicaFilas.Texto(() => "Después sube la perilla del amplificador para compensar."), sinOtro)),
                    UnicaTarjeta.Nueva("COPIAS REPETIDAS", unicaAzul, 0,
                        UnicaFilas.Texto(() => RocolaOsCopias.Pares.Count + " parejas. De cada una suena sola la mejor."),
                        UnicaFilas.Botones(UnicaFilas.Boton("Ver la lista", () => { RocolaOsCopias.Despierta(); u.Abre("copias"); }))),
                    UnicaTarjeta.Nueva("LAS MÁS PEDIDAS QUE PEOR SUENAN", unicaNaranja, 1,
                        UnicaFilas.Lista(6, () => { recalcula(); return f.unicaPeor ?? unicaPeorVacia; }),
                        UnicaFilas.Texto(() => { List<string[]> p = f.unicaPeor; return p == null ? "" : p.Count == 0 ? "Ninguna (o aún no hay fichas)." : "Son las que más conviene conseguir en mejor calidad."; })),
                },
            };
        }

        private UnicaHoja UnicaHojaCopias(UnicaCtx u)
        {
            const int porPagina = 8;
            int desde = 0;
            return new UnicaHoja
            {
                Titulo = "Copias repetidas",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("LAS COPIAS REPETIDAS", Color.FromArgb(240, 200, 120), -1,
                        UnicaFilas.Texto(() => RocolaOsCopias.Resumen() + ".\nAl pedir la peor suena la mejor sin que se note (mismo nombre, portada, crédito y estado). Bórrala o reemplázala si quieres."
                            + (RocolaOsCopias.Va ? "" : " (Solo suena así con la cadena nueva.)")),
                        UnicaFilas.Lista(porPagina, () =>
                        {
                            List<RocolaOsCopias.Par> ps = RocolaOsCopias.Pares; List<string[]> l = new List<string[]>();
                            if (desde >= ps.Count) desde = 0;
                            for (int i = desde; i < ps.Count && i < desde + porPagina; i++) l.Add(new[] { (i + 1) + ". " + Path.GetFileName(ps[i].A) + "  y  " + Path.GetFileName(ps[i].B), ps[i].Por });
                            if (ps.Count == 0) l.Add(new[] { "Ninguna pareja todavía (se buscan de fondo: mismo título y artista, o el mismo ISRC).", "" });
                            return l;
                        }),
                        UnicaFilas.Botones(UnicaFilas.Boton("Más parejas", () => { desde += porPagina; }, () => RocolaOsCopias.Pares.Count <= porPagina))),
                },
            };
        }
    }
}
