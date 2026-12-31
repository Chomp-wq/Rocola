// ROCOLA OS (la 55, TEC): LAS TECNICAS DEL EQUIPO DEL BAR, 9, 10, 11 y 13 (las del 9-12-2026 y la 11 del 13-12-2026): HERRAMIENTAS para que el dueno mida y
// ajuste en el bar lo que todavia no sabemos (el modelo del amplificador, si las bocinas del techo son de 70 o 100 V, que zona va en cada canal). Con todo de
// fabrica NEUTRO (apagado): la cadena B, su huella, la medida y las 26 huellas del sonido salen bit a bit como antes. Ninguna mueve el volumen a media cancion:
// las tres son valores FIJOS.
//   9  LAS DOS ZONAS AL MISMO TIEMPO (tecnica_retardo, _ms de 0 a 80 en medios ms, _canal 0 izquierdo / 1 derecho): un retraso fijo en UN canal, al final del
//      motor de la salida (RocolaOsRetardoCanal; solo con el modo billar, que es mono: los dos canales llevan lo mismo y uno sale unos ms despues). La
//      hoja toca un clic por cada lado y lee la grabacion del celular (RocolaOs.TecnicasCSenal.cs, RocolaOs.TecnicasCHoja.cs).
//   10 QUE EL AMPLIFICADOR NO RECORTE (tecnica_tope, tecnica_tope_dbfs de -20 a -1): un techo fijo mas bajo para los picos (el techo de la cadena, techo_dbtp,
//      pasa a ser el menor de los dos: RocolaOsCadenasNuevas.C); la hoja toca rafagas de 80 Hz y 1 kHz subiendo de 1 dB en 1 dB.
//   11 NO PEDIRLE A LAS BOCINAS LO QUE NO AGUANTAN (tecnica_paso_alto, tecnica_paso_alto_hz de 50 a 150, tecnica_recorte_agudos_hz 0 o de 6 000 a 16 000): el
//      paso alto de la B (RocolaOsBillar2Params.PasoAltoHz; el bajo virtual toma lo de debajo del corte nuevo, y el corte de noche y la cuna se calculan con el)
//      y un recorte suave de agudos (nunca sube). Estas dos SI cambian lo que sale de la B: entran en la huella (la biblioteca se vuelve a medir una vez, con
//      las demas tecnicas de la 55).
//   13 EL CAMINO HASTA EL SU-1 (RocolaOs.TecnicasCCamino.cs): un renglon de estado en Ctrl+F3 -> Bocinas y la guia de las perillas; no cambia ningun byte.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsTecnicasC
    {
        internal const string KRetardo = "tecnica_retardo", KRetardoMs = "tecnica_retardo_ms", KRetardoCanal = "tecnica_retardo_canal",
            KTope = "tecnica_tope", KTopeDb = "tecnica_tope_dbfs",
            KPasoAlto = "tecnica_paso_alto", KPasoAltoHz = "tecnica_paso_alto_hz", KRecorteHz = "tecnica_recorte_agudos_hz";
        internal const int RetardoMaxMedios = 80;            // 40 ms en pasos de 0,5
        internal const int TopeMin = -20, TopeMax = -1;
        // (solo pruebas) encender sin tocar rocola_os.txt
        internal static bool? ForzarRetardo, ForzarTope, ForzarPasoAlto;

        internal static RocolaOsClave[] ClavesC()
        {
            return new[]
            {
                RocolaOsClave.SiNo(KRetardo, false, true, "tecnica 9: retrasar un canal de la salida (las dos zonas del billar al mismo tiempo; solo con el modo billar); vale al momento"),
                RocolaOsClave.Entero(KRetardoMs, 0, 0, RetardoMaxMedios, true, "tecnica 9: el retraso en medios milisegundos (de 0 a 80 = 40 ms)"),
                RocolaOsClave.Entero(KRetardoCanal, 0, 0, 1, true, "tecnica 9: el canal que se retrasa (el de la zona mas cercana): 0 izquierdo, 1 derecho"),
                RocolaOsClave.SiNo(KTope, false, true, "tecnica 10: un tope fijo mas bajo para los picos, para que el amplificador no recorte (el techo de la cadena es el menor de este y techo_dbtp); vale desde la siguiente cancion"),
                RocolaOsClave.Entero(KTopeDb, -1, TopeMin, TopeMax, true, "tecnica 10: ese tope en dBFS (de -20 a -1)"),
                RocolaOsClave.Texto(KNivelAntes, "", NivelAntesVale, true, "tecnica 10: el nivel de antes de poner el tope y el que quedo («antes,puesto»); lo lleva la rocola sola, para devolverlo al apagar el tope"),
                RocolaOsClave.SiNo(KPasoAlto, false, true, "tecnica 11: usar el paso alto medido para las bocinas del techo (lo que no dan, no se les pide); vale desde la siguiente cancion y vuelve a medir la biblioteca con la B"),
                RocolaOsClave.Entero(KPasoAltoHz, 80, (int)RocolaOsBillar2Curva.PasoAltoMin, (int)RocolaOsBillar2Curva.PasoAltoMax, true, "tecnica 11: el paso alto medido en Hz (de 50 a 150; 80 de fabrica)"),
                RocolaOsClave.Texto(KRecorteHz, "0", RecorteVale, true, "tecnica 11: recorte suave de agudos desde esta frecuencia en Hz (de 6000 a 16000; 0 = sin recorte; solo si la tecnica 11 esta encendida)"),
            };
        }
        // el nivel que habia antes de que el tope lo bajara: «antes,puesto» (LUFS). Al apagar el tope vuelve, si nadie lo movio despues
        internal const string KNivelAntes = "tecnica_tope_nivel_antes";
        internal static bool NivelAntesVale(string v) { int a, p; return v.Length == 0 || LeeNivel(v, out a, out p); }
        private static bool LeeNivel(string v, out int antes, out int puesto)
        {
            antes = puesto = 0;
            string[] t = (v ?? "").Split(',');
            return t.Length == 2 && int.TryParse(t[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out antes) && int.TryParse(t[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out puesto)
                && antes >= -30 && antes <= -6 && puesto >= -30 && puesto <= -6;
        }
        // true: el tope bajo el nivel y sigue como lo dejo
        internal static bool NivelBajado(out int antes, out int puesto) { return LeeNivel(RocolaOs.Ajuste(KNivelAntes), out antes, out puesto) && (int)RocolaOsCadenasNuevas.T == puesto; }
        internal static void DevuelveNivel()
        {
            if (RocolaOs.AjusteSiNo(KTope) || RocolaOs.Ajuste(KNivelAntes).Length == 0) return;
            int antes, puesto;
            if (NivelBajado(out antes, out puesto) && RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, antes.ToString(CultureInfo.InvariantCulture)))
                RocolaOsCadenasNuevas.Apunta("tope apagado: el nivel vuelve a como estaba, nivel_lufs de " + puesto + " a " + antes);
            RocolaOs.PonAjuste(KNivelAntes, "");
        }
        internal static bool RecorteVale(string v) { int n; return v == "0" || (int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 6000 && n <= 16000); }

        // ---------- los valores de ahora ----------
        internal static bool Retardo { get { return ForzarRetardo ?? RocolaOs.AjusteSiNo(KRetardo); } }
        internal static bool Tope { get { return ForzarTope ?? RocolaOs.AjusteSiNo(KTope); } }
        internal static bool PasoAltoOn { get { return ForzarPasoAlto ?? RocolaOs.AjusteSiNo(KPasoAlto); } }
        internal static int RetardoMedios { get { int v = RocolaOs.AjusteEntero(KRetardoMs); return Math.Max(0, Math.Min(RetardoMaxMedios, v)); } }
        internal static int RetardoCanal { get { return RocolaOs.AjusteEntero(KRetardoCanal) == 1 ? 1 : 0; } }
        internal static int TopeDb { get { int v = RocolaOs.AjusteEntero(KTopeDb); return v >= TopeMin && v <= TopeMax ? v : -1; } }
        internal static int PasoAltoHz { get { int v = RocolaOs.AjusteEntero(KPasoAltoHz); return v >= RocolaOsBillar2Curva.PasoAltoMin && v <= RocolaOsBillar2Curva.PasoAltoMax ? v : 80; } }
        // el paso alto que entra a la B: el de la tecnica 11 si esta encendida (sino, el de billar_paso_alto, como siempre)
        internal static int PasoAltoEfectivo(int deAjuste) { return PasoAltoOn ? PasoAltoHz : deAjuste; }
        // el recorte suave de agudos (Hz; 0 = sin)
        // (la 70) el deslizador entre 1 y 5 kHz, donde no hay recorte: subiendo salta al 6 y bajando queda en «sin». Arrastrando despacio se compara con el paso de antes, no
        // con lo guardado (se alternaban 6 kHz y «sin», y cada cambio obligaba a medir otra vez)
        private static int recorteAntes; private static long recorteMs;
        internal static bool RecorteSube(int v)
        {
            int n, hay = int.TryParse(RocolaOs.Ajuste(KRecorteHz), NumberStyles.None, CultureInfo.InvariantCulture, out n) ? n / 1000 : 0; long t = Environment.TickCount64;
            int antes = t - recorteMs < 1500 ? recorteAntes : hay; recorteAntes = v; recorteMs = t;
            return v > antes || (hay == 0 && v == antes);
        }
        internal static double RecorteAgudosHz
        {
            get { if (!PasoAltoOn) return 0.0; int n; return int.TryParse(RocolaOs.Ajuste(KRecorteHz), NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 6000 && n <= 16000 ? n : 0.0; }
        }
        // EL RECORTE SUAVE: un Butterworth de segundo orden (-3 dB en fc, 12 dB por octava), SOLO BAJA (nunca sube)
        internal static double RecorteDb(double f, double fc)
        {
            if (fc <= 0 || f <= 0) return 0.0;
            double r = f / fc, r2 = r * r;
            return -10.0 * Math.Log10(1.0 + r2 * r2);
        }
        internal const int TopeSoloGrabacion = -8;   // (la 59) el tope mas bajo que se acepta si solo lo dice la grabacion
        // el techo de los picos que vale: el menor del de la cadena y el tope medido (si esta encendido)
        internal static double TechoEfectivo(double techo) { return Tope ? Math.Min(techo, TopeDb) : techo; }
        internal static string RetardoTexto(int medios) { return (medios / 2).ToString(CultureInfo.InvariantCulture) + (RocolaOsDudas59.Va ? "." : ",") + (medios % 2 == 0 ? "0" : "5") + " ms"; }
        internal static int RetardoCuadros(int medios) { return (int)Math.Round(medios * 0.0005 * SalidaNueva.Tasa); }

        // ---------- sus filas en el apartado de las tecnicas ----------
        [ModuleInitializer]
        internal static void RegistraDeEsteEncargo()
        {
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "retardo_zonas", Orden = 90, Clave = KRetardo, Nombre = "Las dos zonas al mismo tiempo", Motivo = RocolaOsTecnicas.SoloConBillar,
                Que = "Retrasa unos milisegundos el canal de la zona más cercana.",
                Ayuda = "Con el retraso en 0.0 ms (como viene) hoy no hace nada, aunque la enciendas. Sirve si donde se sienta la gente se oye doble: retrasa un poco un canal (hasta 40 ms). Se mide en Ctrl+F3 → Bocinas → Retraso. Solo con el Modo billar.",
                Falta = () => RocolaOs.AjusteGuardado(KRetardoMs) ? null : "Falta medir el retraso: sin medirlo, no retrasa nada.", MedirBoton = "Medir el retraso…", MedirHoja = "retardo",   // (la 57)
            });
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "tope_amplificador", Orden = 100, Clave = KTope, Nombre = "Que el amplificador no recorte",
                Que = "Un tope fijo para los picos, medido con tu amplificador.",
                Ayuda = "La rocola nunca pasa del tope que encontraste con la prueba (Ctrl+F3 → Bocinas → Tope). Es un techo fijo; las canciones que no caben quedan un poco más bajas. Encenderlo o bajarlo se nota al momento; apagarlo o subirlo, desde la siguiente canción.",
                Falta = () => RocolaOs.AjusteGuardado(KTopeDb) ? null : "Falta medir el tope de tu amplificador: sin medirlo, usa -1 dBFS y casi no hace nada.", MedirBoton = "Medir el tope…", MedirHoja = "tope",   // (la 57)
            });
            RocolaOsTecnicas.Registra(new RocolaOsTecnica
            {
                Id = "paso_alto_bocinas", Orden = 110, Clave = KPasoAlto, Nombre = "No pedirle a las bocinas lo que no aguantan", Motivo = RocolaOsTecnicas.SoloConBillar,
                Que = "Corta el grave que las bocinas del techo no dan.",
                Ayuda = "Usa el corte de grave que mediste (Ctrl+F3 → Bocinas → Graves): lo de abajo no gasta potencia ni raspa. También puede recortar suave los agudos. Nunca sube nada.",
                Falta = () => RocolaOs.AjusteGuardado(KPasoAltoHz) ? null : "Falta medir el grave que dan tus bocinas: sin medirlo, corta en 80 Hz.", MedirBoton = "Medir los graves…", MedirHoja = "graves",   // (la 57)
            });
        }
    }

    // EL RETRASO DE UN CANAL (tecnica 9), al final del motor: una linea de retardo por canal. Con el retraso en 0 el motor ni la llama.
    internal static class RocolaOsRetardoCanal
    {
        // (REV55) lo pedido va en UN objeto que se cambia de una sola vez: el motor toma la referencia al principio del bloque y usa solo ese
        // (la 59, fallas 8) antes entraba un anillo vacio: al moverlo a media cancion el canal se callaba lo que durara el retraso y brincaba. Ahora
        // lo que ya sono se guarda y se pasa del retraso viejo al nuevo con un cruce de 20 ms (al encenderlo, cuando ya hay lo que hace falta).
        private sealed class Estado { internal readonly int Cuadros, Canal; internal readonly bool Suave; internal Estado(int cuadros, int canal, bool suave) { Cuadros = cuadros; Canal = canal; Suave = suave; } }
        private static volatile Estado estado;
        internal static int Cuadros { get { Estado e = estado; return e == null ? 0 : e.Cuadros; } }
        internal static int Canal { get { Estado e = estado; return e == null ? 0 : e.Canal; } }
        // lo llama el latido (y la clave al cambiar): el retraso que vale ahora
        internal static void Actualiza()
        {
            int c = 0, k = 0;
            if (RocolaOsTecnicasC.Retardo && Form1.localAuto) { c = RocolaOsTecnicasC.RetardoCuadros(RocolaOsTecnicasC.RetardoMedios); k = RocolaOsTecnicasC.RetardoCanal; }
            Cambia(c, k);
        }
        // en vivo: con cruce
        internal static void Cambia(int cuadros, int canal) { Pide(cuadros, canal, true); }
        // de cero (las pruebas y las huellas): como recien abierta la rocola
        internal static void Pon(int cuadros, int canal) { Pide(cuadros, canal, false); }
        private static void Pide(int cuadros, int canal, bool suave)
        {
            cuadros = Math.Max(0, Math.Min(Tam - 1, cuadros));
            Estado e = estado;
            if (suave && cuadros == Cuadros && (cuadros <= 0 || canal == Canal)) return;
            if (!suave && cuadros == 0 && e == null) return;
            estado = new Estado(cuadros, canal, suave);
        }

        // lo del hilo del motor
        private const int Tam = 4096, Cruce = SalidaNueva.Tasa / 50;   // (potencia de 2, de sobra para 40 ms; 20 ms)
        private static readonly float[][] hist = { new float[Tam], new float[Tam] };
        private static readonly int[] va = new int[2], viene = new int[2];
        private static Estado visto;
        private static int pos, guardados, cruzado = -1;

        // (el hilo del motor) retrasa el canal pedido de n cuadros intercalados (L, R, L, R...)
        internal static void Aplica(float[] mezcla, int n)
        {
            Estado e = estado;
            if (e == null) { guardados = 0; return; }   // (nunca encendida: no hay nada guardado, aunque Vacia() haya contado ceros)
            if (!ReferenceEquals(e, visto))
            {
                visto = e;
                if (!e.Suave) { Ceros(); va[0] = va[1] = 0; if (e.Cuadros > 0) va[e.Canal] = e.Cuadros; }
            }
            int l = e.Cuadros > 0 && e.Canal == 0 ? e.Cuadros : 0, r = e.Cuadros > 0 && e.Canal == 1 ? e.Cuadros : 0;
            if (cruzado < 0 && l == 0 && r == 0 && va[0] == 0 && va[1] == 0) { guardados = 0; return; }   // (apagada: no toca nada)
            float[] a = hist[0], b = hist[1];
            int p = pos;
            for (int c = 0; c < n; c++)
            {
                a[p] = mezcla[c * 2]; b[p] = mezcla[c * 2 + 1];
                if (cruzado < 0 && (l != va[0] || r != va[1]) && guardados >= Math.Max(l, r)) { viene[0] = l; viene[1] = r; cruzado = 0; }
                for (int k = 0; k < 2; k++)
                {
                    float[] h = k == 0 ? a : b;
                    float x = h[(p - va[k]) & (Tam - 1)];
                    if (cruzado >= 0 && viene[k] != va[k]) x += (h[(p - viene[k]) & (Tam - 1)] - x) * ((cruzado + 1) / (float)Cruce);
                    mezcla[c * 2 + k] = x;
                }
                if (cruzado >= 0 && ++cruzado >= Cruce) { va[0] = viene[0]; va[1] = viene[1]; cruzado = -1; }
                p = (p + 1) & (Tam - 1);
                if (guardados < Tam) guardados++;
            }
            pos = p;
        }
        private static void Ceros()
        {
            Array.Clear(hist[0], 0, Tam); Array.Clear(hist[1], 0, Tam);
            if (cruzado >= 0) { va[0] = viene[0]; va[1] = viene[1]; cruzado = -1; }
            guardados = Tam;   // (lo guardado son ceros de verdad: se puede pasar a otro retraso sin esperar)
        }
        // (la 59, sonido-2; el hilo del motor, al abrir la tarjeta) lo guardado en ceros: lo que quedo de antes de cerrarla salia de golpe por ese
        // canal durante el segundo de ceros (un chasquido o un pedacito de cancion en una sola zona)
        internal static void Vacia() { Ceros(); }
        // (las pruebas) como al abrir la rocola con la tecnica apagada: sin nada pedido todavia
        internal static void SinPedir() { estado = null; visto = null; }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTecnicasC()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "tecnicas_equipo",
                Que = "las herramientas del equipo del bar (tecnicas 9, 10, 11 y 13 del billar: retraso entre zonas, tope contra el recorte, graves que dan las bocinas y el camino hasta el convertidor; Ctrl+F3 -> Bocinas)",
                DeFabrica = true,
                Latido = f => { RocolaOsRetardoCanal.Actualiza(); RocolaOsTecnicasC.DevuelveNivel(); RocolaOsTecnicasB.GuardaReferencia(); },   // (la referencia de la tecnica 5)
                AlCambiar = (f, clave) => { RocolaOsRetardoCanal.Actualiza(); RocolaOsTecnicasC.DevuelveNivel(); },
            });
            RocolaOsOrdenes.Si("--prueba-tecnicas-c", RocolaOsTecnicasCPrueba.Corre);
        }
    }
}
