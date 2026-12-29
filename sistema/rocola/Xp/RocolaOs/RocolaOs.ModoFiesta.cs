// ROCOLA OS (la 59, fiesta-1, -2, -7, -8, -10 y -6; decisiones F1 a F6): EL MODO FIESTA. Un toque en el celular del dueno.
//   - ES UNA CAPA ENCIMA: no pisa ningun ajuste del dueno (ni noche, ni volumen, ni infinito_on, ni infinito_animo). Lo suyo va en claves propias
//     (fiesta_hasta, fiesta_libre, fiesta_inf, fiesta_animo) y se recuerda tras un apagon esa noche. Al acabar (a las 8 AM, al terminarla o al
//     prender en otro dia del negocio) todo queda como estaba.
//   - MIENTRAS DURA: la noche no baja (RocolaOsNocheEnRango da false), el infinito va encendido con animo «Fiesta» (lo que el dueno toque en el
//     celular vale solo para la fiesta), y si deja «canciones libres», VERDE pone sin credito: el credito se crea y se gasta en el mismo paso (como
//     lo del telefono), va marcada «no devuelve» y no cuenta como moneda ni en lo mas pedido. Los creditos que hubiera no se tocan. Tope de 30 libres esperando.
//   - El celular del dueno pone hasta 80 en la fila (y sin tope por minuto, como siempre desde la 65).
//   - AL AMANECER: si la rocola se apago con su boton (o desde el celular) y se prende en otro dia del negocio (7 AM), el infinito y la fiesta
//     empiezan apagados. Un apagon esa noche no quita nada (no deja la marca).
//   - LAS 12 DE NOCHEBUENA: RocolaOs.LasDoce.cs.
// Clave `modo_fiesta` (encendida de fabrica); con 0 todo queda como antes.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsFiestaFuncion = "modo_fiesta", RocolaOsFiestaClaveHasta = "fiesta_hasta", RocolaOsFiestaClaveLibre = "fiesta_libre",
            RocolaOsFiestaClaveInf = "fiesta_inf", RocolaOsFiestaClaveAnimo = "fiesta_animo";
        private const string RocolaOsFiestaArchivoApagada = "rocola_apagada_boton.txt";
        private const int RocolaOsFiestaFilaDueno = 80, RocolaOsFiestaHorasPrendida = 8;
        private static readonly long rocolaOsFiestaArranque = Environment.TickCount64;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsFiestaRegistra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsFiestaFuncion,
                Que = "el modo fiesta (la 59): desde el celular del dueno; la noche no baja, el infinito va en animo Fiesta y puede haber canciones libres; a las 8 AM todo vuelve",
                DeFabrica = true,
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.Texto(RocolaOsFiestaClaveHasta, "", null, true, "hasta cuando dura la fiesta (la pone el celular; vacia = no hay)"),
                    RocolaOsClave.SiNo(RocolaOsFiestaClaveLibre, true, true, "en la fiesta, VERDE pone sin credito"),
                    RocolaOsClave.SiNo(RocolaOsFiestaClaveInf, true, true, "en la fiesta, el infinito (el boton del telefono)"),
                    RocolaOsClave.Entero(RocolaOsFiestaClaveAnimo, 3, 0, 3, true, "en la fiesta, el animo del infinito"),
                },
                Latido = f => f.RocolaOsFiestaLatido(),
                AlCerrar = (f, razon) => { if (razon == RazonCierre.WindowsShutDown || razon == RazonCierre.UserClosing) RocolaOsFiestaMarcaApagada(); },
            });
            RocolaOsC59.Estados.Add((f, b, enc) => f.RocolaOsFiestaEstado(b, enc));
            RocolaOsC59.Orden("fiesta", false, (f, p) => f.RocolaOsFiestaOrden(p));
        }

        // ---------------------------------------------------------------- ¿esta?
        private static string rocolaOsFiestaTexto = ""; private static DateTime rocolaOsFiestaHasta = DateTime.MinValue;
        private static DateTime RocolaOsFiestaHastaCuando
        {
            get
            {
                if (!RocolaOs.Activo || !RocolaOs.Encendida(RocolaOsFiestaFuncion)) return DateTime.MinValue;
                string v = RocolaOs.Ajuste(RocolaOsFiestaClaveHasta) ?? "";
                if (!string.Equals(v, rocolaOsFiestaTexto, StringComparison.Ordinal))
                {
                    DateTime t;
                    rocolaOsFiestaHasta = DateTime.TryParseExact(v, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t) ? t : DateTime.MinValue;
                    rocolaOsFiestaTexto = v;
                }
                return rocolaOsFiestaHasta;
            }
        }
        // (una fiesta dura como mucho un dia: si el reloj salta lejos, no se queda pegada)
        internal static bool RocolaOsFiestaVa { get { DateTime h = RocolaOsFiestaHastaCuando; if (h == DateTime.MinValue) return false; DateTime ahora = DateTime.Now; return ahora < h && h - ahora <= TimeSpan.FromHours(27); } }
        internal static bool RocolaOsFiestaLibreVa { get { return RocolaOsFiestaVa && RocolaOs.AjusteSiNo(RocolaOsFiestaClaveLibre); } }
        // la hasta: las 8 AM del dia que sigue al dia del negocio en que empezo
        internal static DateTime RocolaOsFiestaHastaDe(DateTime ahora) { return BusinessDay(ahora).AddDays(1).AddHours(8); }
        // al prender: la fiesta que acaba en «hasta» empezo en este mismo dia del negocio (de 7 AM a 7 AM)
        internal static bool RocolaOsFiestaDeEsteDia(DateTime ahora, DateTime hasta) { return BusinessDay(ahora) == hasta.Date.AddDays(-1); }

        // los creditos que «ve» lo que invita a echar moneda: en la fiesta libre, como si hubiera
        private int RocolaOsCredVe { get { return credits > 0 ? credits : RocolaOsFiestaLibreVa ? 1 : 0; } }

        // ---------------------------------------------------------------- empezar y terminar
        private void RocolaOsFiestaEmpieza(string quien, bool libre)
        {
            bool ya = RocolaOsFiestaVa;
            RocolaOs.PonAjuste(RocolaOsFiestaClaveLibre, libre ? "1" : "0");
            if (!ya)
            {
                RocolaOs.PonAjuste(RocolaOsFiestaClaveInf, "1");
                RocolaOs.PonAjuste(RocolaOsFiestaClaveAnimo, "3");
                RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, RocolaOsFiestaHastaDe(DateTime.Now).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                RocolaOsInfAnimoCambio();
            }
            RocolaOs.Apunta(RocolaOsFiestaFuncion, "«" + quien + "» " + (ya ? "cambio las canciones libres: " : "empezo la fiesta hasta " + RocolaOs.Ajuste(RocolaOsFiestaClaveHasta) + "; canciones libres: ") + (libre ? "si" : "no") + "; creditos " + credits);
            RocolaOsFiestaRepinta();
        }
        internal void RocolaOsFiestaTermina(string porque)
        {
            if ((RocolaOs.Ajuste(RocolaOsFiestaClaveHasta) ?? "").Length == 0) return;
            RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, "");
            RocolaOs.Apunta(RocolaOsFiestaFuncion, "se acabo la fiesta: " + porque + "; todo vuelve a como estaba; creditos " + credits + ", en la fila " + queue.Count);
            RocolaOsPausaQuita("se acabo la fiesta");
            RocolaOsInfAnimoCambio();
            RocolaOsFiestaRepinta();
        }
        private void RocolaOsFiestaRepinta()
        {
            UpdateCredits();
            if (RocolaOs.LaRocola == null) return;   // (las pruebas sin pantalla)
            LayoutControls(); Invalidate();
        }

        // ---------------------------------------------------------------- cada segundo
        private bool rocolaOsFiestaSinHora, rocolaOsFiestaMirada, rocolaOsFiestaPintada, rocolaOsFiestaPintadaLibre;
        internal void RocolaOsFiestaLatido()
        {
            // (la 59) con el reloj sin hora (la placa sin pila tras un corte de luz) no se decide nada: al llegar la hora de internet la fiesta sigue
            bool reloj = RocolaOsRelojCreible(DateTime.Now);
            if (!reloj && !rocolaOsFiestaSinHora) { rocolaOsFiestaSinHora = true; RocolaOsFiestaAlPrenderSinHora(DateTime.Now); }
            if (reloj && !rocolaOsFiestaMirada) { rocolaOsFiestaMirada = true; RocolaOsFiestaAlPrender(DateTime.Now); }
            if (reloj && (RocolaOs.Ajuste(RocolaOsFiestaClaveHasta) ?? "").Length > 0 && !RocolaOsFiestaVa) RocolaOsFiestaTermina("ya son las " + DateTime.Now.ToString("H:mm", CultureInfo.InvariantCulture));
            bool va = RocolaOsFiestaVa, libre = RocolaOsFiestaLibreVa;
            if (va != rocolaOsFiestaPintada || libre != rocolaOsFiestaPintadaLibre) { rocolaOsFiestaPintada = va; rocolaOsFiestaPintadaLibre = libre; RocolaOsFiestaRepinta(); }
            RocolaOsDoceLatido();
            RocolaOsPausaRevisa();
        }

        // ---------------------------------------------------------------- al amanecer
        private static void RocolaOsFiestaMarcaApagada()
        {
            try { RocolaOsEscribeSeguro(RocolaOs.Datos(RocolaOsFiestaArchivoApagada), BusinessDay(DateTime.Now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "\n"); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFiestaFuncion, "apuntar que se apago con el boton", ex); }
        }
        // sin hora no se sabe si es otro dia: el infinito que quedo encendido no empieza a sonar solo (el dueno lo prende otra vez), y la marca se
        // borra para no apagarselo despues, cuando llegue la hora. La fiesta no se toca: espera la hora (RocolaOsFiestaAlPrender)
        internal static void RocolaOsFiestaAlPrenderSinHora(DateTime ahora)
        {
            try
            {
                string ruta = RocolaOs.Datos(RocolaOsFiestaArchivoApagada);
                if (!File.Exists(ruta)) return;
                string dia = File.ReadAllText(ruta).Trim();
                if (dia.Length == 0 || dia == BusinessDay(ahora).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) return;
                File.Delete(ruta);
                if (RocolaOs.AjusteSiNo(RocolaOsInfClaveOn)) { RocolaOs.PonAjuste(RocolaOsInfClaveOn, "0"); RocolaOs.Apunta(RocolaOsFiestaFuncion, "se apago con el boton el " + dia + " y la rocola prendio sin hora: el infinito empieza apagado"); }
                RocolaOs.PonAjuste(RocolaOsInfClaveRumbo, "");
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFiestaFuncion, "revisar al prender sin hora", ex); }
        }
        // una vez al prender (la marca solo esta si se apago con el boton o desde el celular; se borra)
        internal void RocolaOsFiestaAlPrender(DateTime ahora)
        {
            try
            {
                string viva = RocolaOs.Run("rocola-fiesta-viva");   // (/run se borra al prender: si esta, es una reapertura)
                bool reapertura = File.Exists(viva);
                try { if (!reapertura) File.WriteAllText(viva, "1\n"); } catch { }
                string ruta = RocolaOs.Datos(RocolaOsFiestaArchivoApagada);
                string dia = File.Exists(ruta) ? File.ReadAllText(ruta).Trim() : "";
                if (File.Exists(ruta)) File.Delete(ruta);
                string hoy = BusinessDay(ahora).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (dia.Length > 0 && dia != hoy)
                {
                    if (RocolaOs.AjusteSiNo(RocolaOsInfClaveOn)) { RocolaOs.PonAjuste(RocolaOsInfClaveOn, "0"); RocolaOs.Apunta(RocolaOsFiestaFuncion, "se apago con el boton el " + dia + " y hoy es otro dia: el infinito empieza apagado"); }
                    RocolaOs.PonAjuste(RocolaOsInfClaveRumbo, "");
                    RocolaOsFiestaTermina("se prendio otro dia");
                }
                // una fiesta de otro dia del negocio no sigue al prender (aunque aun no den las 8)
                DateTime h = RocolaOsFiestaHastaCuando;
                if (!reapertura && h != DateTime.MinValue && !RocolaOsFiestaDeEsteDia(ahora, h)) RocolaOsFiestaTermina("se prendio otro dia");
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFiestaFuncion, "revisar al prender", ex); }
        }

        // ---------------------------------------------------------------- las canciones libres
        private bool rocolaOsFiestaPoniendo, rocolaOsFiestaLlena;
        // g1960 (AddItem): true si la cancion es «libre» (ya se hizo todo y «r» es la respuesta); false: sigue como siempre
        private bool RocolaOsFiestaPone(PlayItem it, out AddResult r)
        {
            r = AddResult.Repeat;
            if (rocolaOsFiestaPoniendo || yaEnColaTel > 0 || it.IsVideo || !RocolaOsFiestaLibreVa) return false;
            // con canciones libres VERDE nunca cobra: con la fila llena solo avisa, haya o no creditos. El tope de 30 es de las libres que
            // esperan (lo que carga el dueno desde su celular no les quita lugar); la fila entera, hasta 80, o 110 con «Repetir la lista» (RocolaOsFiestaRepite)
            if (queue.Count >= (RocolaOsFiestaRepite ? RocolaOsFiestaFilaTotal : RocolaOsFiestaFilaDueno) || RocolaOsFiestaLibresEsperando() >= RocolaOsTelefonoPedir.FilaMaxima) { rocolaOsFiestaLlena = true; return true; }
            int antes = credits;
            TfDe(it, true).NoDevuelve = true;   // (si falla, se salta o se quita: nada se devuelve)
            rocolaOsFiestaPoniendo = true; credits++;
            try { r = AddItem(it); }
            finally
            {
                rocolaOsFiestaPoniendo = false;
                if (credits != antes) { credits = antes; UpdateCredits(); SaveState(); }
            }
            if (r != AddResult.Added && !queue.Contains(it) && !ReferenceEquals(nowPlaying, it)) tfMarcas.Remove(it);
            else RocolaOs.Apunta(RocolaOsFiestaFuncion, "cancion libre: «" + TfTitulo(it) + "»; creditos " + credits);
            return true;
        }
        // (la 59) CON «REPETIR LA LISTA» la del dueno nunca se acaba: si la lleno (80), a los invitados les salia «La fila está llena» toda la noche. Las hasta
        // 30 libres caben ademas de la lista, y no cuentan en el tope de lo que pone el dueno (sigue en 80)
        private const int RocolaOsFiestaFilaTotal = RocolaOsFiestaFilaDueno + RocolaOsTelefonoPedir.FilaMaxima;
        private bool RocolaOsFiestaRepite { get { if (!RocolaOsC59.Activa) return false; C59ModosLee(); return c59Repetir == 1; } }
        private int TfFilaVa { get { return RocolaOsFiestaDueno && RocolaOsFiestaRepite ? queue.Count - RocolaOsFiestaLibresEsperando() : queue.Count; } }
        // las libres de los invitados que esperan: no devuelven, no son de un telefono ni del infinito
        private int RocolaOsFiestaLibresEsperando()
        {
            int n = 0; TfMarca m;
            for (int i = 0; i < queue.Count; i++) if (tfMarcas.TryGetValue(queue[i], out m) && m.NoDevuelve && !m.Tel && !RocolaOsInfEs(queue[i])) n++;
            return n;
        }
        // (RocolaOsYaEnColaAvisa) el aviso de la fila llena
        private bool RocolaOsFiestaAvisaLlena(bool buscador)
        {
            if (!rocolaOsFiestaLlena) return false;
            rocolaOsFiestaLlena = false;
            const string t = "La fila está llena: espera a que suene alguna";
            if (buscador) ShowSearchToast(t, false); else ShowToast(t, System.Drawing.Color.FromArgb(200, 130, 35));
            return true;
        }

        // los topes del celular: en la fiesta, el del dueno es mas grande
        private static bool RocolaOsFiestaDueno { get { return RocolaOsFiestaVa && !TelCuerpoEncargado; } }
        private static int TfFilaMax { get { return RocolaOsFiestaDueno ? RocolaOsFiestaFilaDueno : RocolaOsTelefonoPedir.FilaMaxima; } }
        // (la 68) las de un disco que pueden llegar a entrar: la fila mas la que se pone a sonar (la mira el hilo del servidor, que no sabe de quien es la orden: en fiesta, la del dueno)
        internal static int RocolaOsTelEntranDeUnDisco { get { return (RocolaOsFiestaVa ? RocolaOsFiestaFilaDueno : RocolaOsTelefonoPedir.FilaMaxima) + 1; } }
        // (la 65, el dueno, 28-12-2026: «Quita ese limite...») su celular pone canciones y discos sin tope por minuto (0); el de un encargado sigue con el suyo
        private static int TfMinutoMax { get { return TelCuerpoEncargado ? RocolaOsTelefonoPedir.PorMinuto : 0; } }

        // ---------------------------------------------------------------- la pastilla y la franja (g1904 y g1906)
        private bool RocolaOsFiestaPastilla()
        {
            if (!RocolaOsFiestaLibreVa) return false;
            pastCred.Etiqueta = credits > 0 ? "Libres · Créditos: " + credits.ToString(CultureInfo.InvariantCulture) : "Fiesta: canciones libres";
            pastCred.Valor = "";
            pastCred.Acento = System.Drawing.Color.FromArgb(122, 92, 255);
            return true;
        }

        // ---------------------------------------------------------------- el celular
        private string RocolaOsFiestaOrden(RocolaOsC59Pide p)
        {
            if (!RocolaOs.Encendida(RocolaOsFiestaFuncion)) return p.No(404, "El modo fiesta está apagado en esta rocola.");
            string on = p.Dato("on"), libre = p.Dato("libre");
            if (on != "0" && on != "1") return p.No(400, "Falta empezar o terminar.");
            // («sigue»: solo cambia las canciones libres de la que hay; un telefono que desperto con la hoja vieja no empieza otra fiesta)
            if (on == "1" && p.Dato("sigue") == "1" && !RocolaOsFiestaVa) return "\"ok\":1," + RocolaOsTelefonoCuerpo();
            if (on == "1") RocolaOsFiestaEmpieza(p.Nombre, libre.Length > 0 ? libre == "1" : RocolaOs.AjusteSiNo(RocolaOsFiestaClaveLibre));
            else RocolaOsFiestaTermina("«" + p.Nombre + "» la termino");
            RocolaOsInfLatido();
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }
        private void RocolaOsFiestaEstado(StringBuilder b, bool encargado)
        {
            if (encargado || !RocolaOs.Encendida(RocolaOsFiestaFuncion)) return;
            bool va = RocolaOsFiestaVa;
            b.Append("\"fiesta\":{\"on\":").Append(va ? 1 : 0).Append(",\"hasta\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsFiestaHora(va ? RocolaOsFiestaHastaCuando : RocolaOsFiestaHastaDe(DateTime.Now))))
                .Append(",\"libre\":").Append(RocolaOs.AjusteSiNo(RocolaOsFiestaClaveLibre) ? 1 : 0).Append(",\"lista\":[");
            RocolaOsFiestaLista(b);
            b.Append(']');
            RocolaOsPausaEstado(b);
            b.Append("},");
        }
        private static string RocolaOsFiestaHora(DateTime t)
        {
            int h = t.Hour % 12; if (h == 0) h = 12;
            return h.ToString(CultureInfo.InvariantCulture) + ":" + t.Minute.ToString("00", CultureInfo.InvariantCulture) + (t.Hour < 12 ? " AM" : " PM");
        }
        // «¿Lista?» (fiesta-10): seis renglones como mucho; solo mira lo que la rocola ya sabe
        private void RocolaOsFiestaLista(StringBuilder b)
        {
            int n = 0;
            Action<bool, string, string, string> pon = (ok, texto, boton, ruta) =>
            {
                b.Append(n++ > 0 ? "," : "").Append("{\"ok\":").Append(ok ? 1 : 0).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(texto));
                if (boton != null) b.Append(",\"boton\":").Append(RocolaOsTelefonoServidor.Q(boton)).Append(",\"ruta\":").Append(RocolaOsTelefonoServidor.Q(ruta));
                b.Append('}');
            };
            RocolaOsRed.Dato red = RocolaOsRed.Estado();
            bool sinRed = false; try { sinRed = RocolaOsSpotifyCatalogoApi.SinRed; } catch { }
            bool hayRed = !sinRed && red.Luz != UnicaLuz.Aviso && red.Luz != UnicaLuz.Mal;
            pon(hayRed, hayRed ? "Hay internet" : "No hay internet", null, null);
            bool sp = RocolaOs.Encendida("spotify") && RocolaOsSpotify.Encendido, va = sp && RocolaOsSpDisp.Disponible && RocolaOsSpotifyCatalogoApi.HayLlave;
            pon(va, va ? "Spotify listo" : sp ? "Spotify no disponible" : "Spotify está apagado", null, null);
            int vol = TelPorcentaje(SalidaNueva.VolumenDb);
            if (SalidaNueva.Mudo) pon(false, "La rocola está en silencio", "Quitar", "api/mudo?on=0");
            else pon(vol >= 40, "Volumen en " + vol + " %" + (vol >= 40 ? "" : ": está bajo"), null, null);
            int horas = (int)((Environment.TickCount64 - rocolaOsFiestaArranque) / 3600000);
            bool reabrir = horas >= RocolaOsFiestaHorasPrendida && UnicaReabrirNoSePuede() == null;
            pon(horas < RocolaOsFiestaHorasPrendida, horas < 1 ? "Prendida hace menos de una hora" : "Prendida hace " + horas + (horas == 1 ? " hora" : " horas"), reabrir ? "Reabrir" : null, reabrir ? "api/reabrir" : null);
            DateTime ahora = DateTime.Now; bool bien = RocolaOsRelojCreible(ahora);
            pon(bien, bien ? "El reloj dice " + RocolaOsFiestaHora(ahora) : "El reloj de la rocola está mal", null, null);
            if (!RocolaOsTelefonoPedir.Activa) pon(false, "«Pedir música desde el teléfono» está apagado: el infinito no pone nada", null, null);
        }
    }
}
