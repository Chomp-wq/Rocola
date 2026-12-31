// ROCOLA OS (ventana unica de ajustes): LA SECCION «EQUIPO» (la maqueta, S[6]; REDISENO_AJUSTES/PROPUESTA.md). Dos pestanas (la tercera, «El sistema», se fue el 4-12-2026):
//   EL MONITOR  (sale de Ctrl+F4 > Pantalla, RocolaOs.VentanaPantalla.cs y rocola_pantalla.txt): «Resolucion» (el tamano y los hercios que da el monitor
//     por KMS; «Probar 15 segundos» con su «¿Se ve bien?» y la vuelta sola a la de antes; «Volver a lo automatico») y «Colores del monitor» (brillo,
//     contraste, gamma, temperatura y saturacion; la saturacion en gris sin CTM; «Colores de fabrica»). TODA la seguridad de hoy se conserva: la prueba
//     de 15 s, un modo malo vuelve a lo automatico (lo hace la funcion «pantalla»), los colores se ponen al instante (uno cada 50 ms) y se guardan al dejarlos
//     quietos medio segundo y al cerrar. Si hay mas de tres tamanos, «Mas tamanos…» abre la hoja «Elegir el tamano».
//   (4-12-2026) En «Hora y reinicio» (la tercera pestaña; en «La rocola» ya no cabía): «Fecha y hora» (la de ahora, de donde vino, la de internet o a mano; RocolaOs.UnicaEquipoHora.cs) y «Reabrir la rocola ahora». La pestana
//     «El sistema» ya no esta: sus actualizaciones (el interruptor de madrugada y el aviso) son de la seccion «Actualizaciones» (RocolaOs.UnicaActualizaciones.cs).
//   LA ROCOLA   «Calidad de la imagen» (UNA eleccion Alta / Media / Baja / Ligera = AplicaPresetGrafico de Ctrl+F3 > Imagen: Alto, Medio, Bajo y Performance),
//     la recomendacion de la ultima medida y «Medir este equipo» / «Diagnostico completo» (como hoy: la ventana se cierra, se mide con la pantalla libre y
//     VUELVE esta misma ventana, en esta pestana); «Tipo de disco» (disco=); «Estado» (sonido, internet, Spotify, clima y sistema, con luz); y «Dejar todo
//     como de fabrica…» (RocolaOsUnicaDejaDeFabrica del marco, con su pregunta).
// SE QUITA (no esta aqui): los 13 ahorros, los 6 efectos x 3, «Solo Performance», «Aplicar lo recomendado», los 24/50/60 FPS, los perfiles de carga de
// caratulas, «Caratulas en JPEG» y «Comparar perfiles».
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using Rocola.Pantalla;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly Color unicaEqRosa = Color.FromArgb(255, 150, 190), unicaEqAzul = Color.FromArgb(150, 190, 255), unicaEqOro = Color.FromArgb(255, 196, 120),
            unicaEqVerde = Color.FromArgb(120, 230, 165), unicaEqLila = Color.FromArgb(178, 152, 255);

        // el contexto de las hojas de Ctrl+F4 (lo que piden sus dialogos: «¿Se ve bien?», confirmaciones, editor) hecho con el de la ventana unica
        internal static RocolaOsVentanaCtx UnicaVentanaCtx(UnicaCtx u)
        {
            return new RocolaOsVentanaCtx { Dlg = u.Dlg, FTit = u.FTit, FSub = u.FSub, FNom = u.FNom, FVal = u.FVal, FDes = u.FDes, FBot = u.FBot, FInt = u.FBot,
                CTexto = u.CTexto, CTenue = u.CTenue, CApagado = u.CApagado, CFondo = u.CFondo, CAviso = u.CAviso };
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraEquipo()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "equipo", Nombre = "Equipo", Orden = 70, Color = unicaEqRosa,
                Subtitulo = "El monitor, el rendimiento y el estado de la rocola.",
                Pestanas = new[] { "El monitor", "La rocola", "Hora y reinicio", "Alta más ligera" },   // (4-12-2026) «El sistema» se fue (las actualizaciones tienen su seccion); «Fecha y hora», «Reabrir» y «Volver a empezar» estan en «Hora y reinicio» (juntas en «La rocola» no cabian a 1024x768)
                Hojas = new[] { "tamano", "hora" },
                Tarjetas = (f, u, p) => p == 0 ? f.UnicaMonitorTarjetas(u) : p == 1 ? f.UnicaRocolaTarjetas(u) : p == 2 ? f.UnicaHoraReinicioTarjetas(u) : new[] { f.UnicaTarjetaAltaLigera() },
                Hoja = (f, u, n) => n == "tamano" ? f.UnicaMonitorHojaTamano(u) : n == "hora" ? f.UnicaHoraHoja(u) : null,
                AlCerrar = f => f.UnicaEquipoAlCerrar(),
            });
        }

        // ================================================================== EL MONITOR
        // lo que se esta eligiendo (sin probar todavia): el tamano (indice de grupo) y los hercios (indice dentro del grupo); -1: el modo de ahora
        private static int unicaMonG = -1, unicaMonH = -1;
        private static string unicaMonEstado;       // lo que paso al probar o al poner lo automatico
        private static long unicaMonPuestoMs, unicaMonCambioMs;
        private static bool unicaMonPendiente, unicaMonSucio;
        private static Reloj unicaMonReloj;
        private static RocolaOsAjustesPantalla unicaMonAjFalso;   // (sin pantalla de KMS no hay lo guardado: los mandos de color igual leen y ponen aqui)

        private static IModosPantalla UnicaMonM() { try { return RocolaOs.ModosDeLaPantalla; } catch { return null; } }
        private static bool UnicaMonVa() { try { return UnicaMonM() != null && RocolaOs.Encendida(RocolaOs.NombrePantalla); } catch { return false; } }
        private static RocolaOsAjustesPantalla UnicaMonAj()
        {
            RocolaOsAjustesPantalla a = null;
            try { a = RocolaOs.AjustesDePantalla; } catch { }
            return a ?? (unicaMonAjFalso ?? (unicaMonAjFalso = new RocolaOsAjustesPantalla()));
        }
        private static string UnicaMonNoVa()
        {
            if (UnicaMonM() == null) return "No se puede: la pantalla no se abrió por KMS (fuera de pantalla).";
            if (!UnicaMonVa()) return "No se puede: la función «pantalla» está apagada (pantalla=0 en rocola_os.txt).";
            return null;
        }
        private static List<List<ModoPantalla>> UnicaMonGrupos()
        {
            IModosPantalla m = UnicaMonM();
            return m != null && UnicaMonVa() ? RocolaOsModosAgrupados(m) : new List<List<ModoPantalla>>();
        }
        // el tamano y los hercios que se estan eligiendo, validos contra la lista de ahora (la primera vez, el modo de ahora)
        private static void UnicaMonSel(List<List<ModoPantalla>> grupos, out int g, out int h)
        {
            IModosPantalla m = UnicaMonM();
            if (grupos.Count == 0) { g = 0; h = 0; return; }
            if (unicaMonG < 0 && m != null) UnicaMonEligeActual(grupos);
            g = Math.Max(0, Math.Min(grupos.Count - 1, unicaMonG));
            h = Math.Max(0, Math.Min(grupos[g].Count - 1, unicaMonH));
        }
        private static void UnicaMonEligeActual(List<List<ModoPantalla>> grupos)
        {
            IModosPantalla m = UnicaMonM();
            unicaMonG = 0; unicaMonH = 0;
            if (m == null) return;
            string c = m.Actual.Clave;
            for (int i = 0; i < grupos.Count; i++) for (int j = 0; j < grupos[i].Count; j++) if (grupos[i][j].Clave == c) { unicaMonG = i; unicaMonH = j; }
        }
        private static string UnicaMonTam(ModoPantalla s) { return s.Ancho + " × " + s.Alto; }
        private static string UnicaMonHz(ModoPantalla s) { return s.Hz.ToString(CultureInfo.InvariantCulture) + (s.Entrelazado ? "i" : ""); }

        // los tamanos que enseña la eleccion (hasta tres: el de ahora y el elegido siempre estan; los demas, en orden) y los hercios (hasta cuatro, igual)
        private static List<int> UnicaMonTamanosMostrados(List<List<ModoPantalla>> grupos, int g)
        {
            List<int> l = new List<int>();
            if (grupos.Count <= 3) { for (int i = 0; i < grupos.Count; i++) l.Add(i); return l; }
            IModosPantalla m = UnicaMonM(); int actual = -1;
            if (m != null) for (int i = 0; i < grupos.Count; i++) if (grupos[i][0].Ancho == m.Actual.Ancho && grupos[i][0].Alto == m.Actual.Alto) actual = i;
            if (actual >= 0) l.Add(actual);
            if (!l.Contains(g)) l.Add(g);
            for (int i = 0; i < grupos.Count && l.Count < 3; i++) if (!l.Contains(i)) l.Add(i);
            l.Sort();
            return l;
        }
        private static List<int> UnicaMonHzMostrados(List<ModoPantalla> grupo, int h)
        {
            List<int> l = new List<int>();
            for (int i = 0; i < grupo.Count && l.Count < 4; i++) l.Add(i);
            if (!l.Contains(h)) { l[l.Count - 1] = h; l.Sort(); }
            return l;
        }

        private UnicaTarjeta[] UnicaMonitorTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            List<List<ModoPantalla>> grupos = UnicaMonGrupos();
            int g, h; UnicaMonSel(grupos, out g, out h);
            List<int> verTam = grupos.Count > 0 ? UnicaMonTamanosMostrados(grupos, g) : new List<int>();
            List<int> verHz = grupos.Count > 0 ? UnicaMonHzMostrados(grupos[g], h) : new List<int>();
            string[] opTam = grupos.Count > 0 ? verTam.ConvertAll(i => UnicaMonTam(grupos[i][0])).ToArray() : new[] { "—" };
            string[] opHz = grupos.Count > 0 ? verHz.ConvertAll(i => UnicaMonHz(grupos[g][i])).ToArray() : new[] { "—" };
            Func<string> sinMonitor = () => UnicaMonNoVa();
            Func<string> sinGamma = () => { IModosPantalla m = UnicaMonM(); return UnicaMonNoVa() != null ? "Necesita la pantalla por KMS." : m.TamanoGamma > 0 ? null : "Necesita una tarjeta con tabla de gamma."; };
            Func<string> sinCtm = () => { IModosPantalla m = UnicaMonM(); return UnicaMonNoVa() != null ? "Necesita la pantalla por KMS." : m.ConCtm ? null : "Necesita una tarjeta con matriz de color (CTM)."; };
            Func<bool> hayColores = () => { IModosPantalla m = UnicaMonM(); return UnicaMonVa() && (m.TamanoGamma > 0 || m.ConCtm); };

            List<UnicaFila> res = new List<UnicaFila>();
            res.Add(UnicaFilas.Texto(() =>
            {
                IModosPantalla m = UnicaMonM();
                if (m == null || !UnicaMonVa()) return "Ahora: " + PantallaRocola.Ancho + " × " + PantallaRocola.Alto + " a " + PantallaRocola.RefrescoHz + " Hz";
                ModoPantalla a = m.Actual; RocolaOsAjustesPantalla p = RocolaOs.AjustesDePantalla;
                string q = a.Clave == RocolaOs.ClaveAutomatica ? "Lo automático." : p != null && p.Modo == a.Clave ? "La que guardaste." : "Sin guardar.";
                return "Ahora: " + UnicaMonTam(a) + " a " + a.Hz + " Hz" + (a.Entrelazado ? " (entrelazado)" : "") + ". " + q;
            }));
            res.Add(UnicaFilas.Eleccion("Tamaño", null, opTam,
                () => { List<List<ModoPantalla>> gr = UnicaMonGrupos(); if (gr.Count == 0) return 0; int gg, hh; UnicaMonSel(gr, out gg, out hh); int k = UnicaMonTamanosMostrados(gr, gg).IndexOf(gg); return Math.Max(0, k); },
                k =>
                {
                    List<List<ModoPantalla>> gr = UnicaMonGrupos(); if (gr.Count == 0) return;
                    int gg, hh; UnicaMonSel(gr, out gg, out hh);
                    List<int> v = UnicaMonTamanosMostrados(gr, gg);
                    if (k < 0 || k >= v.Count || v[k] == gg) return;
                    unicaMonG = v[k]; unicaMonH = 0; unicaMonEstado = null;
                    u.Reconstruye();   // (los hercios de este tamano son otros)
                }, noDeFabrica: true, motivo: sinMonitor));
            if (grupos.Count > 3)
                res.Add(UnicaFilas.Botones(UnicaFilas.Boton("Más tamaños…", () => u.Abre("tamano"))));
            res.Add(UnicaFilas.Eleccion("Hercios", null, opHz,
                () => { List<List<ModoPantalla>> gr = UnicaMonGrupos(); if (gr.Count == 0) return 0; int gg, hh; UnicaMonSel(gr, out gg, out hh); return Math.Max(0, UnicaMonHzMostrados(gr[gg], hh).IndexOf(hh)); },
                k =>
                {
                    List<List<ModoPantalla>> gr = UnicaMonGrupos(); if (gr.Count == 0) return;
                    int gg, hh; UnicaMonSel(gr, out gg, out hh);
                    List<int> v = UnicaMonHzMostrados(gr[gg], hh);
                    if (k < 0 || k >= v.Count) return;
                    unicaMonH = v[k]; unicaMonEstado = null;
                }, noDeFabrica: true, motivo: sinMonitor));
            res.Add(UnicaFilas.Botones(
                UnicaFilas.Boton("Probar 15 segundos", () => f.UnicaMonProbar(u), () =>
                {
                    List<List<ModoPantalla>> gr = UnicaMonGrupos(); IModosPantalla m = UnicaMonM();
                    if (gr.Count == 0 || m == null) return true;
                    int gg, hh; UnicaMonSel(gr, out gg, out hh);
                    return gr[gg][hh].Clave == m.Actual.Clave;   // (es el modo que ya esta puesto: nada que probar)
                })));
            res.Add(UnicaFilas.Botones(
                UnicaFilas.Boton("Volver a lo automático", () => f.UnicaMonAutomatico(u), () =>
                {
                    IModosPantalla m = UnicaMonM(); if (m == null || !UnicaMonVa()) return true;
                    RocolaOsAjustesPantalla p = RocolaOs.AjustesDePantalla;
                    return m.Actual.Clave == RocolaOs.ClaveAutomatica && (p == null || p.Modo == null);
                }),
                UnicaFilas.Boton("Arreglar el parpadeo", () => f.UnicaMonRenueva(), () => !UnicaMonVa())));   // (la 69: RocolaOs.PantallaFresca.cs)
            res.Add(UnicaAviso(() =>
            {
                string no = UnicaMonNoVa(); if (no != null) return no;
                if (unicaMonEstado != null) return unicaMonEstado;
                RocolaOsAjustesPantalla p = RocolaOs.AjustesDePantalla;
                if (p != null && p.ModoMalo != null) return "El modo " + p.ModoMalo + " no funcionó: se volvió a lo automático.";
                return null;
            }, () => unicaMonEstado != null && unicaMonEstado.StartsWith("Guardad", StringComparison.Ordinal)));
            res.Add(UnicaFilas.Texto(() => "Si nadie confirma «¿Se ve bien?», vuelve sola a la de antes."));

            Func<int, string> men = v => v == 0 ? "0" : v > 0 ? "+" + v : "−" + (-v);
            return new[]
            {
                // (la 53) la calidad que esta puesta, tambien aqui, donde se ve al entrar a Equipo (se cambia en «La rocola»)
                UnicaTarjeta.Nueva("CALIDAD DE LA IMAGEN", unicaEqVerde, 0, UnicaFilas.TextoGrande(() => f.UnicaCalidadTextoAhora()), UnicaFilas.Texto(() => "Se cambia en la pestaña «La rocola».")),
                UnicaTarjeta.Nueva("RESOLUCIÓN", unicaEqAzul, 0, res.ToArray()),
                UnicaTarjeta.Nueva("COLORES DEL MONITOR", unicaEqOro, 1,
                    UnicaFilas.Deslizador("Brillo", "Más oscuro a la izquierda, más claro a la derecha.", RocolaOsAjustesPantalla.BrilloMin, RocolaOsAjustesPantalla.BrilloMax, () => UnicaMonAj().Brillo,
                        v => { UnicaMonAj().Brillo = v; UnicaMonCambio(); }, men, fabrica: 0, noDeFabrica: true, motivo: sinGamma),
                    UnicaFilas.Deslizador("Contraste", "La diferencia entre lo claro y lo oscuro.", RocolaOsAjustesPantalla.ContrasteMin, RocolaOsAjustesPantalla.ContrasteMax, () => UnicaMonAj().Contraste,
                        v => { UnicaMonAj().Contraste = v; UnicaMonCambio(); }, v => v + " %", fabrica: 100, noDeFabrica: true, motivo: sinGamma),
                    UnicaFilas.Deslizador("Gamma", RocolaOsDudas59.Va ? "Más de 1.00 aclara los tonos medios; menos, los oscurece." : "Más de 1,00 aclara los tonos medios; menos, los oscurece.", RocolaOsAjustesPantalla.GammaMin, RocolaOsAjustesPantalla.GammaMax, () => UnicaMonAj().Gamma,
                        v => { UnicaMonAj().Gamma = v; UnicaMonCambio(); }, v => (v / 100.0).ToString("0.00", CultureInfo.InvariantCulture).Dec(), fabrica: 100, noDeFabrica: true, motivo: sinGamma),
                    UnicaFilas.Deslizador("Temperatura", "Más cálido (rojizo) a la izquierda, más frío (azulado) a la derecha.", RocolaOsAjustesPantalla.TemperaturaMin, RocolaOsAjustesPantalla.TemperaturaMax, () => UnicaMonAj().Temperatura,
                        v => { UnicaMonAj().Temperatura = v; UnicaMonCambio(); }, v => v == 0 ? "Neutra" : v < 0 ? "−" + (-v) : "+" + v, fabrica: 0, noDeFabrica: true, motivo: sinGamma),
                    UnicaFilas.Deslizador("Saturación", "Lo vivo de los colores (0 % = blanco y negro).", RocolaOsAjustesPantalla.SaturacionMin, RocolaOsAjustesPantalla.SaturacionMax, () => UnicaMonAj().Saturacion,
                        v => { UnicaMonAj().Saturacion = v; UnicaMonCambio(); }, v => v + " %", fabrica: 100, noDeFabrica: true, motivo: sinCtm),
                    UnicaFilas.Botones(UnicaFilas.Boton("Colores de fábrica", () =>
                    {
                        RocolaOsAjustesPantalla a = UnicaMonAj(); a.ColoresAFabrica(); UnicaMonPonYa();
                        RocolaOs.GuardaPantalla(); unicaMonSucio = false;
                        RocolaOs.Apunta(RocolaOs.NombrePantalla, "colores de fabrica");
                    }, () => !hayColores())),
                    UnicaFilas.Texto(() =>
                    {
                        IModosPantalla m = UnicaMonM();
                        if (m == null || !UnicaMonVa()) return "Los colores los pone la tarjeta con su tabla de gamma: se ven al instante.";
                        return "Tarjeta: " + (string.IsNullOrEmpty(m.Controlador) ? "?" : m.Controlador) + (m.TamanoGamma > 0 ? ", tabla de gamma por " + m.ViaGamma : ", sin tabla de gamma") + (m.ConCtm ? ", con CTM." : ", sin CTM.");
                    })),
            };
        }

        // LA HOJA «ELEGIR EL TAMANO» (cuando el monitor da mas de tres): la lista entera, y se elige uno; despues, «‹ Equipo» y «Probar 15 segundos»
        private UnicaHoja UnicaMonitorHojaTamano(UnicaCtx u)
        {
            List<List<ModoPantalla>> grupos = UnicaMonGrupos();
            int filas = Math.Max(1, Math.Min(14, grupos.Count));
            return new UnicaHoja
            {
                Titulo = "Elegir el tamaño",
                Subtitulo = "Los que da el monitor, de 1024 × 768 para arriba. Elige uno y vuelve a «Equipo» para probarlo.",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("TAMAÑOS DEL MONITOR", unicaEqAzul, -1,
                        UnicaFilas.Lista(filas, () =>
                        {
                            List<string[]> l = new List<string[]>();
                            List<List<ModoPantalla>> gr = UnicaMonGrupos();
                            foreach (List<ModoPantalla> x in gr) { string hz = ""; foreach (ModoPantalla s in x) hz += (hz.Length > 0 ? ", " : "") + UnicaMonHz(s); l.Add(new[] { UnicaMonTam(x[0]), hz + " Hz" }); }
                            return l;
                        }, () => { List<List<ModoPantalla>> gr = UnicaMonGrupos(); if (gr.Count == 0) return -1; int gg, hh; UnicaMonSel(gr, out gg, out hh); return gg; },
                        k => { List<List<ModoPantalla>> gr = UnicaMonGrupos(); if (k >= 0 && k < gr.Count) { unicaMonG = k; unicaMonH = 0; unicaMonEstado = null; u.Vuelve(); } }),   // (elegido, se vuelve a «Equipo» a probarlo)
                        UnicaFilas.Texto(() => "Las ventanas de la rocola miden 966 × 764.")),
                },
            };
        }

        // PROBAR 15 SEGUNDOS: lo mismo que «Probar este modo» de Ctrl+F4 > Pantalla
        private void UnicaMonProbar(UnicaCtx u)
        {
            IModosPantalla m = UnicaMonM(); List<List<ModoPantalla>> grupos = UnicaMonGrupos();
            if (m == null || grupos.Count == 0) return;
            int g, h; UnicaMonSel(grupos, out g, out h);
            ModoPantalla nuevo = grupos[g][h], antes = m.Actual;
            if (nuevo.Clave == antes.Clave) return;
            string err;
            if (!RocolaOs.CambiaModoPantalla(nuevo.Indice, out err)) { unicaMonEstado = "No se pudo poner " + nuevo.Clave + ": " + err; UnicaMonEligeActual(UnicaMonGrupos()); return; }
            UnicaMonEligeActual(UnicaMonGrupos());
            bool bien = RocolaOsPreguntaSeVeBien(UnicaVentanaCtx(u), nuevo);
            if (bien && !RocolaOs.Cerrandose)
            {
                RocolaOs.GuardaModoPantalla(nuevo.Clave);
                unicaMonEstado = "Guardado: " + nuevo.Ancho + " × " + nuevo.Alto + " a " + nuevo.Hz + " Hz, para siempre.";
            }
            else
            {
                string e2;
                if (RocolaOs.CambiaModoPantalla(antes.Indice, out e2)) unicaMonEstado = "Nadie confirmó: se volvió a " + antes.Ancho + " × " + antes.Alto + " a " + antes.Hz + " Hz.";
                else unicaMonEstado = "No se pudo volver a " + antes.Clave + ": " + e2;
                RocolaOs.Apunta(RocolaOs.NombrePantalla, "prueba de " + nuevo.Clave + " sin confirmar: vuelve a " + antes.Clave);
            }
            UnicaMonEligeActual(UnicaMonGrupos());
            u.Reconstruye();   // (los hercios que se ofrecen son los del tamano de ahora)
        }
        private void UnicaMonAutomatico(UnicaCtx u)
        {
            IModosPantalla m = UnicaMonM(); if (m == null) return;
            string err;
            if (m.Actual.Clave != RocolaOs.ClaveAutomatica && !RocolaOs.CambiaModoPantalla(m.Automatico, out err)) { unicaMonEstado = "No se pudo poner lo automático: " + err; return; }
            RocolaOs.GuardaModoPantalla(null);
            unicaMonEstado = "Guardado: lo automático.";
            UnicaMonEligeActual(UnicaMonGrupos());
            u.Reconstruye();
        }

        // LOS COLORES, AL INSTANTE: como mucho uno cada 50 ms (en la radeon cada tabla nueva espera 10 ms en el nucleo); lo que queda lo pone un reloj. Se
        // guardan cuando se dejan quietos medio segundo (como lo de Ctrl+F3) y al cerrar la ventana.
        private static void UnicaMonPonYa()
        {
            unicaMonPendiente = false; unicaMonPuestoMs = Environment.TickCount64;
            IModosPantalla m = UnicaMonM();
            if (m == null || !UnicaMonVa()) return;
            string e;
            if (!RocolaOs.AplicaColores(m, UnicaMonAj(), out e)) unicaMonEstado = "No se pudo: " + e;
        }
        private static void UnicaMonCambio()
        {
            long ahora = Environment.TickCount64;
            unicaMonSucio = true; unicaMonCambioMs = ahora;
            if (ahora - unicaMonPuestoMs >= 50) UnicaMonPonYa(); else unicaMonPendiente = true;
            if (unicaMonReloj == null)
            {
                try
                {
                    unicaMonReloj = new Reloj("RocolaOs:colores-unica", null); unicaMonReloj.Interval = 50;
                    unicaMonReloj.Tick += delegate
                    {
                        long t = Environment.TickCount64;
                        if (unicaMonPendiente && t - unicaMonPuestoMs >= 50) UnicaMonPonYa();
                        if (unicaMonSucio && !unicaMonPendiente && t - unicaMonCambioMs >= 500) UnicaMonGuarda();
                        if (!unicaMonSucio && !unicaMonPendiente) UnicaMonParaReloj();
                    };
                    unicaMonReloj.Start();
                }
                catch { UnicaMonParaReloj(); }
            }
        }
        private static void UnicaMonGuarda()
        {
            if (!unicaMonSucio) return;
            unicaMonSucio = false;
            if (unicaMonPendiente) UnicaMonPonYa();
            try { RocolaOs.GuardaPantalla(); RocolaOs.Apunta(RocolaOs.NombrePantalla, "colores guardados: " + RocolaOs.DiceColores(UnicaMonAj())); } catch { }
        }
        private static void UnicaMonParaReloj()
        {
            Reloj r = unicaMonReloj; unicaMonReloj = null;
            if (r != null) try { r.Stop(); r.Dispose(); } catch { }
        }

        // ================================================================== LA ROCOLA
        // lo que dice ahora Ctrl+F3 > Imagen: cual de los cuatro esta puesto (0 Alta, 1 Media, 2 Baja, 3 Ligera; -1: a la medida)
        private static readonly int[] unicaPreset = { NivAlto, NivMedio, NivBajo, 3 };   // Alta = Alto; Media = Medio; Baja = Bajo; Ligera = Performance (los de AplicaPresetGrafico)
        // (AU) para la suavidad de la aurora: esta puesta «Ligera»
        internal bool RocolaOsCalidadLigera() { return UnicaCalidadAhora() == 3; }
        private int UnicaCalidadAhora()
        {
            EfectoGrafico[] ef = Efectos();
            int comun = -2;
            for (int i = 0; i < ef.Length; i++) { int niv = LeeNivel(ef[i].Clave); if (comun == -2) comun = niv; else if (comun != niv) comun = -1; }
            bool puestos = TodosLosAhorros(true), quitados = TodosLosAhorros(false);
            // (la 55, EXT3) «Alta» tolera que el dueno ponga a mano los dos ahorros de la tarjeta «LA ALTA MAS LIGERA» (grano y vineta en una pasada, fondo en una
            // sola capa, que lleva el cielo a media resolucion): sin eso, con uno puesto ya no seria «Alta» sino «a mano». Los otros diez ahorros siguen quitados.
            bool altaLigera = true;
            for (int i = 3; i < NombreAhorro.Length; i++) if (LeeAhorro(i)) { altaLigera = false; break; }
            // («Alta» es TODO: tambien el reflejo de la estrella en el horizonte -estrella_espejo-, que los otros tres apagan y que ya no tiene mando propio)
            int general = (comun == NivAlto && puestos) ? 3 : (comun == NivAlto && (quitados || (altaLigera && !puestos)) && estrellaEspejo) ? NivAlto : (comun == NivMedio || comun == NivBajo) ? comun : -1;
            for (int k = 0; k < unicaPreset.Length; k++) if (unicaPreset[k] == general) return k;
            return -1;
        }
        // (la 53, decision del dueno del 7-12-2026: el 5-12 la rocola estaba en «Alta» y el creia que en «Ligera») lo que dice el renglon grande de Equipo
        internal static readonly string[] UnicaCalidadNombres = { "Alta (lo más vistoso)", "Media (equilibrada)", "Baja (más sencilla)", "Ligera (lo más fluido)" };
        internal string UnicaCalidadTextoAhora()
        {
            int k = UnicaCalidadAhora();
            return k >= 0 && k < UnicaCalidadNombres.Length ? "Ahora: " + UnicaCalidadNombres[k] : "Ahora: a mano (no coincide con ninguna)";
        }
        // lo de antes de pasar a un preset desde «a la medida»: para que volver a «ninguna» lo devuelva (y la prueba lo deje como estaba)
        private sealed class UnicaCalidadFoto { internal int[] Niv = new int[3]; internal float Estrellas, Aurora; internal bool[] Ahorros; internal bool Espejo; }
        private UnicaCalidadFoto unicaCalidadFoto;
        private void UnicaCalidadPon(int k)
        {
            RocolaOsAuroraSuave.LigeraOlvida();
            if (k < 0)
            {
                UnicaCalidadFoto s = unicaCalidadFoto;
                if (s == null) return;
                nieblasNiv = s.Niv[0]; relevoNiv = s.Niv[1]; fugacesNiv = s.Niv[2]; estrellasDens = s.Estrellas; auroraAmount = s.Aurora; estrellaEspejo = s.Espejo;
                for (int i = 0; i < s.Ahorros.Length; i++) PonAhorro(i, s.Ahorros[i]);
                unicaCalidadFoto = null; AplicaEfectosGpu();
                RocolaOsLigera53.PonVidrios(false);
                return;
            }
            if (k >= unicaPreset.Length) return;
            if (UnicaCalidadAhora() < 0)
            {
                UnicaCalidadFoto s = new UnicaCalidadFoto { Estrellas = estrellasDens, Aurora = auroraAmount, Espejo = estrellaEspejo, Ahorros = new bool[NombreAhorro.Length] };
                s.Niv[0] = nieblasNiv; s.Niv[1] = relevoNiv; s.Niv[2] = fugacesNiv;
                for (int i = 0; i < s.Ahorros.Length; i++) s.Ahorros[i] = LeeAhorro(i);
                unicaCalidadFoto = s;
            }
            bool eraLigera = UnicaCalidadAhora() == 3;
            // (la 55, EXT3) volver a elegir «Alta» estando en «Alta» deja lo que el dueno puso en «LA ALTA MAS LIGERA»; viniendo de otra calidad (o a mano) hace lo de siempre
            // del preset Alto: todos los ahorros fuera
            bool conservaGrano = k == 0 && UnicaCalidadAhora() == 0 && granoVineta, conservaCapa = k == 0 && UnicaCalidadAhora() == 0 && fondoCapa, conservaMedia = k == 0 && UnicaCalidadAhora() == 0 && cieloMedia;
            AplicaPresetGrafico(unicaPreset[k]);
            if (conservaGrano || conservaCapa || conservaMedia) { PonAhorro(0, conservaMedia); PonAhorro(1, conservaGrano); PonAhorro(2, conservaCapa); CambioElPanelDeReposo(); }
            // (la 53) «Ligera» aligera tambien lo de Rocola OS: apaga los cuatro vidrios que desenfocan (si el dueno los enciende a mano despues, manda el); al salir de
            // «Ligera» vuelven los que ella apago (RocolaOs.Ligera53.cs)
            if (k == 3) RocolaOsLigera53.PonVidrios(true); else if (eraLigera) RocolaOsLigera53.PonVidrios(false);
            // (el preset Alto de XP no devolvia el reflejo de la estrella que apagan los otros tres: se volvia a encender con su interruptor de
            // Fondo > Pulido, que ya no existe. Aqui «Alta» lo enciende: si no, una vez en Media ya no habria forma de recuperarlo)
            if (k == 0 && !estrellaEspejo) { estrellaEspejo = true; AplicaEfectosGpu(); }
        }

        // ---- (la 55, EXT3) «LA ALTA MAS LIGERA»: los dos ahorros que menos se notan, sin pasar a «Ligera» (lo medido en INFORME-EXT: grano y vineta juntos de -12 a -17 %
        // de lo que rellena la tarjeta; fondo en una capa de -23 a -31 %). Son las claves de siempre de rocola_config.txt (grano_vineta, fondo_capa y, con ella, cielo_media: el
        // fondo en una capa va dentro de la imagen del cielo a media resolucion). «Fondo en una capa» ENCENDIDO de fabrica desde la 55 (RocolaOs.FondoCapaFabrica.cs; el grano, apagado). Valen con «Alta» y «Media» (en «Media» ya vienen puestos por el preset); con
        // «Baja» y «Ligera» van en gris (ya los llevan), y a mano tambien.
        private string UnicaAltaLigeraMotivo()
        {
            int k = UnicaCalidadAhora();
            if (k == 2) return "Con «Baja» ya van puestos (es parte de esa calidad).";
            if (k == 3) return "Con «Ligera» ya van puestos (es parte de esa calidad).";
            if (k < 0) return "Elige primero «Alta» o «Media» en «Calidad de la imagen».";
            if (nieblasNiv == NivBajo) return "Necesita: Nieblas y nebulosas en Medio o Alto.";
            return null;
        }
        private UnicaTarjeta UnicaTarjetaAltaLigera()
        {
            Form1 f = this;
            return UnicaTarjeta.Nueva("LA «ALTA» MÁS LIGERA", unicaEqVerde, 0,
                UnicaFilas.TextoGrande(() => f.UnicaCalidadTextoAhora()),
                UnicaFilas.Texto(() => "Para tener la «Alta» sin pasar a «Ligera». Se elige la calidad en «La rocola»."),
                UnicaFilas.Interruptor("Grano y viñeta en una pasada", "Gasta menos; casi no se nota.",
                    () => f.granoVineta, v => { f.PonAhorro(1, v); f.CambioElPanelDeReposo(); }, fabrica: false, claveConfig: "grano_vineta",
                    motivo: () => f.UnicaAltaLigeraMotivo() ?? (f.sinGranoPerf ? "Sin efecto: el fondo no lleva grano." : !f.vinetaSuave ? "Necesita: viñeta suave." : null),
                    ayuda: "Dibuja el grano del fondo y la viñeta de las orillas juntos, en una sola pasada. Lo que se ve cambia apenas; la tarjeta gráfica rellena entre un 12 y un 17 % menos."),
                UnicaFilas.Interruptor("Fondo en una capa", "Gasta bastante menos; el fondo se ve un poco más plano.",
                    () => f.fondoCapa, v => { f.PonAhorro(0, v || (f.UnicaCalidadAhora() != 0 && f.cieloMedia)); f.PonAhorro(2, v); f.CambioElPanelDeReposo(); }, fabrica: true, claveConfig: "fondo_capa",
                    motivo: () => f.UnicaAltaLigeraMotivo(),
                    ayuda: "Junta las dos capas del cielo en una sola, con el cielo a media resolución. Es lo que más ahorra de la «Alta» (entre un 23 y un 31 % menos de lo que rellena la tarjeta), a cambio de un fondo algo más plano."));
        }

        private string UnicaRecomendacion()
        {
            if (bancoEscenas == null) return "Aún sin medir. «Medir» dice cuál le conviene a este equipo.";
            if (!string.IsNullOrEmpty(bancoError)) return "La medida no se pudo hacer: " + bancoError;
            if (CoverMeasurementStale(bancoPortadas)) return "La última medida es de otro perfil o resolución: vuelve a medir.";
            if (!bancoConGpu) return "Sin tarjeta gráfica no hay nada que proponer: bajar efectos no sube un techo que no es de la tarjeta.";
            string t = TextoPropuesta();
            return string.IsNullOrEmpty(t) ? "Aún sin medir. «Medir» dice cuál le conviene a este equipo." : t.Replace('\n', ' ');
        }

        private UnicaTarjeta[] UnicaRocolaTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            return new[]
            {
                UnicaTarjeta.Nueva("CALIDAD DE LA IMAGEN", unicaEqVerde, 0,
                    UnicaFilas.TextoGrande(() => f.UnicaCalidadTextoAhora()),   // (la 53) cual esta puesta, bien a la vista
                    UnicaFilas.Eleccion("Calidad", null, new[] { "Alta", "Media", "Baja", "Ligera" },
                        () => f.UnicaCalidadAhora(), k => f.UnicaCalidadPon(k), fabrica: 0),
                    UnicaFilas.Texto(() => f.UnicaRecomendacion()),
                    UnicaFilas.Botones(UnicaFilas.Boton("Medir este equipo", () => f.UnicaPideMedir(u, false)), UnicaFilas.Boton("Diagnóstico completo", () => f.UnicaPideMedir(u, true))),
                    UnicaAviso(() => string.IsNullOrEmpty(f.diagResumen) ? null : f.diagResumen.Replace('\n', ' '), () => true),   // (el resumen del ultimo diagnostico completo, donde lo ponia Ctrl+F3)
                    UnicaAviso(() => f.HayTarjeta() ? null : "La rocola dibuja ahora sin tarjeta gráfica: no hay nada que medir y la calidad se nota cuando la use.")),
                UnicaTarjeta.Nueva("EL DISCO DE LA MÚSICA", unicaEqOro, 1,
                    UnicaFilas.Eleccion("Tipo de disco", "Lo mide sola. Cámbialo solo si las carátulas tardan.", new[] { "Automático", "SSD", "Disco duro" },
                        () => perfilDisco, q =>
                        {
                            q = Math.Max(0, Math.Min(2, q));
                            if (q == perfilDisco) return;
                            perfilDisco = q; AplicaPerfilDisco();
                            lock (discoLock) { discoLento.Clear(); discoMediana.Clear(); }   // el forzado manda sobre lo medido de cada unidad
                        }, fabrica: 0, claveConfig: "disco"),
                    UnicaFilas.Texto(() => "Medido: " + (string.IsNullOrEmpty(perfilTexto) ? "aún sin medir." : UnicaDiscoMedido(perfilTexto)))),
                f.UnicaTarjetaSacaBitacora(u),   // (G, 4-12-2026) «Sacar la bitacora» a una memoria USB: RocolaOs.UnicaEquipoGuardaUsb.cs
                UnicaTarjeta.Nueva("ESTADO", unicaEqVerde, 0,
                    UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoSonido(out l); }, () => { UnicaLuz l; UnicaEstadoSonido(out l); return l; }),
                    UnicaFilas.Texto(() => { string t = RocolaOsRed.Estado().Texto; return t.EndsWith("…", StringComparison.Ordinal) ? t : t + "."; }, () => RocolaOsRed.Estado().Luz),
                    UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoSpotify(out l); }, () => { UnicaLuz l; UnicaEstadoSpotify(out l); return l; }),
                    UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoClima(out l); }, () => { UnicaLuz l; UnicaEstadoClima(out l); return l; }),
                    UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoDisco(out l); }, () => { UnicaLuz l; UnicaEstadoDisco(out l); return l; }),
                    UnicaFilas.Texto(() => { UnicaLuz l; return UnicaEstadoAprendido(out l); }, () => { UnicaLuz l; UnicaEstadoAprendido(out l); return l; }),
                    UnicaFilas.Texto(() => UnicaEstadoSistema())),
            };
        }

        // (4-12-2026) la tercera pestana de Equipo: la fecha y la hora a la izquierda; reabrir y volver a empezar a la derecha (las tres no cabian en «La rocola»)
        private UnicaTarjeta[] UnicaHoraReinicioTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            return new[]
            {
                f.UnicaTarjetaFecha(u),
                f.UnicaTarjetaReabrir(u),
                f.UnicaTarjetaEstaVentana(u),   // (FV4) F8 y F9: sus interruptores
                UnicaTarjeta.Nueva("VOLVER A EMPEZAR", unicaEqRosa, 1,
                    UnicaFilas.Botones(UnicaFilas.Boton("Dejar todo como de fábrica…", () => f.UnicaDejaDeFabrica(u))),
                    UnicaFilas.Texto(() => "Pregunta antes. No toca tu música, los créditos ni lo que la rocola ha aprendido."),
                    UnicaAviso(() => unicaEqMensaje != null && Environment.TickCount64 < unicaEqMensajeHasta ? unicaEqMensaje : null, () => true)),
            };
        }
        private static string unicaEqMensaje; private static long unicaEqMensajeHasta;

        // ---------------------------------------------------------------- las cinco luces de «Estado»
        private static string UnicaEstadoSonido(out UnicaLuz luz)
        {
            luz = UnicaLuz.Aviso;
            try
            {
                if (SalidaNueva.Caida) return "Sonido: la tarjeta se fue; se vuelve a intentar sola.";
                if (!SalidaNueva.Va) return "Sonido: sin la salida nueva.";
                if (!SalidaNueva.Abierta) return "Sonido: abriendo la tarjeta…";
                string n = string.IsNullOrEmpty(SalidaNueva.TarjetaNombre) ? "la tarjeta" : RocolaOsSpotifyCorta(SalidaNueva.TarjetaNombre, 30);
                long cortes = SalidaNueva.Xruns + SalidaNueva.Caidas;
                if (cortes == 0) { luz = UnicaLuz.Bien; return "Sonido: sale por " + n + ", sin cortes."; }
                return "Sonido: sale por " + n + ", con " + cortes + (cortes == 1 ? " corte." : " cortes.");
            }
            catch { return "Sonido: no se sabe."; }
        }
        private static string UnicaEstadoSpotify(out UnicaLuz luz)
        {
            UnicaLuz l; string t = UnicaSpEstado1(out l);
            luz = l;
            if (l == UnicaLuz.Ninguna) return "Spotify: apagado.";
            if (l == UnicaLuz.Bien) return "Spotify: lista.";
            return "Spotify: " + (t.StartsWith("Soloist", StringComparison.Ordinal) ? t : char.ToLowerInvariant(t[0]) + t.Substring(1));
        }
        private static string UnicaEstadoClima(out UnicaLuz luz)
        {
            luz = UnicaLuz.Ninguna;
            try
            {
                RocolaOsCieloFoto f = RocolaOsCielo.Foto;
                if (f == null) return "Clima: el cielo vivo no va en esta sesión.";
                luz = UnicaLuz.Aviso;
                if (!f.LugarSabido) return "Clima: falta saber dónde está el bar.";
                if (!f.ClimaSabido) return "Clima: todavía sin saber.";
                RocolaOsClima c = f.Clima;
                if (c.Forzado) return "Clima: forzado por «Ver cómo se vería».";
                double min = Math.Abs((DateTime.UtcNow - c.Medida).TotalMinutes);
                if (min < 40) { luz = UnicaLuz.Bien; return "Clima: al día."; }
                return "Clima: el último dato es de hace " + (min < 120 ? (int)min + " min." : (int)(min / 60) + " h.");
            }
            catch { return "Clima: no se sabe."; }
        }
        private static string UnicaEstadoSistema()
        {
            string n = "";
            try { n = VersionRocolaOs.Numero; } catch { }
            string sis = n == "0" || n.Length == 0 ? "Sistema local" : "Sistema " + n;
            string fecha = "";
            try
            {
                long s = VersionRocolaOs.Fecha;
                if (s > 0) { DateTime d = DateTimeOffset.FromUnixTimeSeconds(s).LocalDateTime; fecha = " · programa del " + d.Day + "-" + d.Month + "-" + d.Year; }
            }
            catch { }
            return sis + fecha + ".";
        }

        // ---------------------------------------------------------------- medir: la ventana se cierra, se mide con la pantalla libre y vuelve ESTA ventana
        private int unicaMedirPedido;   // 1 medir, 2 diagnostico completo
        private void UnicaPideMedir(UnicaCtx u, bool diagnostico)
        {
            unicaMedirPedido = diagnostico ? 2 : 1;
            if (u.Dlg != null) u.Dlg.Close();
        }
        private void UnicaEquipoAlCerrar()
        {
            // los colores: lo pendiente se pone y se guarda; sin reloj
            try { if (unicaMonPendiente) UnicaMonPonYa(); UnicaMonGuarda(); } catch { }
            UnicaMonParaReloj();
            unicaMonG = -1; unicaMonH = -1; unicaMonEstado = null;
            int q = unicaMedirPedido; unicaMedirPedido = 0;
            if (q == 0) return;
            // (la ventana todavia no acabo de cerrarse: se mide y se vuelve a abrir desde un encargo a la pantalla, ya fuera de AbreUnica)
            try { PantallaRocola.Encola(this, delegate { UnicaMideYVuelve(q); }); }
            catch (Exception ex) { RocolaOs.Falla("ventana-unica", "medir el equipo", ex); }
        }
        private void UnicaMideYVuelve(int q)
        {
            if (IsDisposed || Disposing || startupClosing) return;
            if (ajustesAbiertos) return;
            ajustesAbiertos = true;   // (como ShowVolumeManager: nadie abre otra ventana mientras se mide)
            try
            {
                if (q == 2) { diagCancelado = false; DiagnosticoCompletoF3(); }
                else MideRendimiento();
            }
            catch (Exception ex) { RocolaOs.Falla("ventana-unica", q == 2 ? "el diagnostico completo" : "medir este equipo", ex); }
            finally { ajustesAbiertos = false; }
            // Si alguien toco la rocola (un cliente, una moneda) o se esta cerrando, la ventana NO vuelve: la rocola queda en servicio.
            if ((q == 2 && diagCancelado) || IsDisposed || Disposing || startupClosing) return;
            AbreUnica("equipo#1");   // (vuelve aqui: Equipo > La rocola, donde estan los numeros que se acaban de medir)
        }

        // (barrido 70) la pregunta dice «y el ecualizador en 0», y se quedaban las barras (no son mandos con valor de fabrica): las del sonido normal, las del billar y sus
        // retoques sobre el automatico. true si habia algo
        internal bool RocolaOsEqDeFabrica()
        {
            bool habia = false, ret = Array.Exists(RocolaOsEqAuto.Retoques, x => x != 0);
            foreach (int[] a in new[] { eqDuenoNormal, eqDuenoBillar }) { habia |= Array.Exists(a, x => x != 0); Array.Clear(a, 0, a.Length); }
            if (ret)
            {
                int[] r = RocolaOsEqAuto.Retoques; Array.Clear(r, 0, r.Length);
                RocolaOs.PonAjuste(RocolaOsEqAuto.KRetoques, RocolaOsEqAuto.TextoMedios(r));
            }
            eqDuenoSinHasta = 0;
            return habia || ret;
        }
        // (para --prueba-unica: pone barras en las tres memorias, las deja de fabrica, mira que queden en 0 y devuelve las que habia)
        internal bool RocolaOsPruebaEqDeFabrica()
        {
            int[] n0 = (int[])eqDuenoNormal.Clone(), b0 = (int[])eqDuenoBillar.Clone(); string r0 = RocolaOs.Ajuste(RocolaOsEqAuto.KRetoques);
            eqDuenoNormal[0] = 6; eqDuenoBillar[1] = 4;
            int[] m = new int[EcualizadorDueno.Bandas]; m[2] = 3; RocolaOs.PonAjuste(RocolaOsEqAuto.KRetoques, RocolaOsEqAuto.TextoMedios(m));
            bool puestas = RocolaOsEqAuto.Retoques[2] == 3, cambio = RocolaOsEqDeFabrica();
            bool ceros = !Array.Exists(eqDuenoNormal, x => x != 0) && !Array.Exists(eqDuenoBillar, x => x != 0) && !Array.Exists(RocolaOsEqAuto.Retoques, x => x != 0);
            bool otra = RocolaOsEqDeFabrica();
            Array.Copy(n0, eqDuenoNormal, n0.Length); Array.Copy(b0, eqDuenoBillar, b0.Length); RocolaOs.PonAjuste(RocolaOsEqAuto.KRetoques, r0 ?? "");
            return puestas && cambio && ceros && !otra;
        }
        // ---------------------------------------------------------------- «Dejar todo como de fabrica…»
        private void UnicaDejaDeFabrica(UnicaCtx u)
        {
            if (!RocolaOsConfirma(UnicaVentanaCtx(u), "¿Dejar todo como de fábrica?",
                "Todos los ajustes vuelven a como vienen de fábrica: el modo billar queda apagado y el ecualizador en 0.\nNo se tocan la música, los créditos, lo aprendido, el volumen, la calibración del sonido, el monitor, la ciudad ni tus fechas.",
                "Sí, dejar de fábrica")) return;
            int n = 0;
            try { n = RocolaOsUnicaDejaDeFabrica(this); if (RocolaOsEqDeFabrica()) n++; }
            catch (Exception ex) { RocolaOs.Falla("ventana-unica", "dejar todo de fabrica", ex); }
            try { SaveConfigPrefs(); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "guardar tras dejar de fabrica", ex); }
            RocolaOs.Apunta("ventana-unica", "dejar todo de fabrica: " + n + " ajustes cambiados");
            unicaEqMensaje = n == 0 ? "Ya estaba todo como de fábrica." : "Listo: " + n + (n == 1 ? " ajuste volvió" : " ajustes volvieron") + " a su valor de fábrica.";
            unicaEqMensajeHasta = Environment.TickCount64 + 15000;
            u.Cambio(); u.Refresca();
        }
        // (lo medido del disco, como lo dice XP -«unidad SSD (N ms)»-: en Linux la unidad es siempre «/» y no le dice nada al dueno: se quita)
        private static string UnicaDiscoMedido(string t)
        {
            t = (t ?? "").Replace('\n', ' ').Trim();
            if (t.StartsWith("/ ", StringComparison.Ordinal)) t = t.Substring(2);
            return t.Replace(", / ", ", ") + ".";
        }
    }
}
