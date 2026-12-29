// CUANTO LE FALTA AL REPASO DE LA BIBLIOTECA Y «MEDIR SOLO CON LA ROCOLA CALLADA» (U2, 2-12-2026; REVISION_MEJORAS_2026-12-02.md §3 numero 13, «Haz todo
// excepto el 12»). La medida de las canciones (RocolaOs.MedidaTabla.cs, RocolaOsMedidaTrabajo) va de fondo y en una biblioteca grande dura dias; el
// dueno no sabia cuanto le queda.
//   LA ESTIMACION (RocolaOsRepasoRitmo): sale del ritmo de VERDAD de las ultimas 6 horas de la rocola prendida: cuantas canciones midio el repaso de fondo
//     (no las de la cola, que son otro trabajo y van siempre) y cuanto tiempo tuvo trabajo pendiente en ese rato (cada latido de 1 s en que habia algo
//     por medir suma su segundo; un latido atrasado mas de 5 s -el equipo dormido, la rocola colgada- no cuenta). El ritmo es canciones medidas por hora de
//     trabajo pendiente: cuenta TODO ese tiempo, con musica (mide menos: un solo medidor o dos, con pausa si se atrasa el sonido) y libre (todos los
//     nucleos), y tambien las horas en que «solo con la rocola libre» lo dejo esperando; por eso es «con la rocola como va hoy»: si
//     el bar deja la rocola libre mas horas, tardara menos de lo dicho, y si suena sin parar, mas. No se dice nada hasta tener al menos 5 canciones medidas y 3
//     minutos de trabajo pendiente en la ventana (30 con «solo libre») («Aún no se sabe cuánto tardará.»); la memoria es la de esta apertura del programa (al reabrir empieza de
//     cero). Una cancion que el repaso salta por estar ya medida no cuenta como medida pero SI baja lo que falta: la cuenta sale algo pesimista.
//   «MEDIR SOLO CON LA ROCOLA LIBRE» (medida_solo_callada=1, DE FABRICA 1 desde el 29-12-2026): el repaso espera a que la rocola este libre y se pausa a
//     media cancion (RocolaOs.MedidaLibre.cs). LO DE LA COLA SE MIDE SIEMPRE (la cancion que va a sonar y las pedidas: de eso depende su volumen).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    // EL RITMO DEL REPASO: contadores por cubos de 10 minutos (36 cubos = 6 horas); puro sobre los milisegundos que se le dan
    internal static class RocolaOsRepasoRitmo
    {
        internal const long CuboMs = 600000;
        internal const int Cubos = 36;
        internal const int MinHechas = 5;
        internal const long MinActivoMs = 3 * 60000;
        private static readonly long[] cuboId = new long[Cubos];
        private static readonly long[] activoMs = new long[Cubos];
        private static readonly int[] hechas = new int[Cubos];
        private static long ultimoLatido = -1;
        private static readonly object c = new object();

        internal static void Reinicia() { lock (c) { Array.Clear(cuboId, 0, Cubos); Array.Clear(activoMs, 0, Cubos); Array.Clear(hechas, 0, Cubos); ultimoLatido = -1; } }

        private static int Cubo(long ms)
        {
            long k = ms / CuboMs + 1;   // (+1: el cubo 0 de las tablas vacias no es el del primer cubo)
            int i = (int)(k % Cubos);
            if (cuboId[i] != k) { cuboId[i] = k; activoMs[i] = 0; hechas[i] = 0; }
            return i;
        }

        // un latido (cada segundo, en el hilo de la pantalla): 'hayTrabajo' = el repaso tiene algo por medir
        internal static void Latido(long ms, bool hayTrabajo)
        {
            lock (c)
            {
                long dt = ultimoLatido < 0 ? 0 : ms - ultimoLatido;
                ultimoLatido = ms;
                if (dt <= 0 || !hayTrabajo) return;
                if (dt > 5000) dt = 5000;   // (el equipo dormido o el programa colgado no cuentan como trabajo)
                activoMs[Cubo(ms)] += dt;
            }
        }

        // el repaso de fondo midio una cancion
        internal static void Mide(long ms) { lock (c) { hechas[Cubo(ms)]++; } }

        // lo que llevan las ultimas 6 horas: canciones medidas y milisegundos con trabajo pendiente
        internal static void Suma(long ahora, out int medidas, out long activo)
        {
            medidas = 0; activo = 0;
            long k = ahora / CuboMs + 1;
            lock (c)
                for (int i = 0; i < Cubos; i++)
                    if (cuboId[i] > 0 && cuboId[i] > k - Cubos && cuboId[i] <= k) { medidas += hechas[i]; activo += activoMs[i]; }
        }

        // (29-12-2026) con «solo libre» el ritmo de un rato libre suelto engana (recien prendida y libre, 2 000 por hora; con musica, cero): se dice
        // el tiempo cuando ya hay media hora de ventana con trabajo pendiente
        internal const long MinActivoSoloMs = 30 * 60000;
        internal static bool Vale(long activo, bool solo) { return !solo || activo >= MinActivoSoloMs; }

        // canciones por hora de trabajo; false si aun no hay datos que valgan
        internal static bool Ritmo(int medidas, long activo, out double porHora)
        {
            porHora = 0;
            if (medidas < MinHechas || activo < MinActivoMs) return false;
            porHora = medidas * 3600000.0 / activo;
            return porHora > 0;
        }

        // cuanto falta, dicho para el dueno: «unos 12 minutos», «una hora», «unas 5 horas», «unos 2 días», «más de dos meses»
        internal static string Dura(double horas)
        {
            double min = horas * 60.0;
            if (min < 1.5) return "un minuto";
            if (min < 10) return "unos " + ((int)Math.Round(min)).ToString(CultureInfo.InvariantCulture) + " minutos";
            if (min < 52) return "unos " + (((int)Math.Round(min / 5.0)) * 5).ToString(CultureInfo.InvariantCulture) + " minutos";
            if (horas < 1.5) return "una hora";
            if (horas < 36) { int h = (int)Math.Round(horas); return "unas " + h.ToString(CultureInfo.InvariantCulture) + " horas"; }
            double d = horas / 24.0;   // (desde las 36 h: «unos 2 días»; una hora y media de dia nunca sale, 36 h ya son 1,5)
            if (d < 61) return "unos " + ((int)Math.Round(d)).ToString(CultureInfo.InvariantCulture) + " días";
            return "más de dos meses";
        }

        private static string Miles(int n) { return n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' '); }

        // EL RENGLON de «La biblioteca»: falta < 0 = no se sabe cuanto falta (la biblioteca se esta repasando o armando, o el repaso no corre); porHora <= 0 = sin
        // datos del ritmo; sinAvance = hubo trabajo mucho rato y no se midio ni una
        internal static string Texto(int falta, double porHora, bool soloCallada, bool sinAvance)
        {
            if (falta < 0) return "Aún no se sabe cuánto falta por medir.";
            if (falta == 0) return "Todas medidas.";
            string faltan = (falta == 1 ? "Falta 1 canción por medir" : "Faltan " + Miles(falta) + " canciones por medir");
            if (porHora > 0) return faltan + ": " + Dura(falta / porHora) + " con la rocola como va hoy.";
            if (sinAvance && soloCallada) return faltan + ": esperan a que la rocola esté libre.";
            return faltan + ". Aún no se sabe cuánto tardará.";
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMedidaRepaso()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "medida-repaso", Que = "cuanto le falta al repaso de la medida de la biblioteca y «medir solo con la rocola callada»", DeFabrica = true, Siempre = true,
                Claves = new[] { RocolaOsClave.SiNo(RocolaOsMedidaTrabajo.ClaveSoloCallada, true, true, "el repaso de fondo de la biblioteca solo mide con la rocola libre (nada sonando ni en la fila, 20 s sin tocar nada) y se pausa a media cancion (1); lo de la cola se mide siempre") },
                Vivo = (f, sb) =>
                {
                    int falta = RocolaOsMedidaTrabajo.FaltanPorMedir, med; long act; double ph = 0;
                    RocolaOsRepasoRitmo.Suma(Environment.TickCount64, out med, out act);
                    bool hay = RocolaOsRepasoRitmo.Ritmo(med, act, out ph) && RocolaOsRepasoRitmo.Vale(act, RocolaOsMedidaTrabajo.SoloCallada);
                    sb.Append("repaso_faltan=").Append(falta).Append(" repaso_por_hora=").Append(hay ? ph.ToString("0.#", CultureInfo.InvariantCulture) : "-")
                      .Append(" solo_callada=").Append(RocolaOsMedidaTrabajo.SoloCallada ? 1 : 0)
                      .Append(" pausado=").Append(RocolaOsMedidaTrabajo.Pausado ? 1 : 0).Append(" pausas=").Append(System.Threading.Interlocked.Read(ref RocolaOsMedidaTrabajo.Pausas))
                      .Append(" sueltas=").Append(System.Threading.Interlocked.Read(ref RocolaOsMedidaTrabajo.Sueltas)).Append(" urgentes=").Append(System.Threading.Interlocked.Read(ref RocolaOsMedidaTrabajo.Urgentes)).Append('\n');
                },
            });
        }

        // (hilo de la pantalla, una vez por segundo: lo llama RocolaOsLatidoMedida) lo que el repaso necesita saber del latido
        private void RocolaOsRepasoLatido(long ahoraMs, bool callada)
        {
            RocolaOsMedidaTrabajo.Callada = callada;
            RocolaOsMedidaTrabajo.SoloCallada = RocolaOs.AjusteSiNo(RocolaOsMedidaTrabajo.ClaveSoloCallada);
            RocolaOsRepasoRitmo.Latido(ahoraMs, RocolaOsMedidaTrabajo.FaltanPorMedir > 0);
        }

        // el renglon de «La biblioteca» (hoja de Ctrl+F3 -> Sonido)
        internal static string RocolaOsRepasoTexto()
        {
            int falta = RocolaOsMedidaTrabajo.FaltanPorMedir, med; long act; double ph;
            RocolaOsRepasoRitmo.Suma(Environment.TickCount64, out med, out act);
            bool hay = RocolaOsRepasoRitmo.Ritmo(med, act, out ph) && RocolaOsRepasoRitmo.Vale(act, RocolaOsMedidaTrabajo.SoloCallada);
            bool sinAvance = !hay && med == 0 && act >= 10 * 60000;
            return RocolaOsRepasoRitmo.Texto(falta, hay ? ph : 0, RocolaOsMedidaTrabajo.SoloCallada, sinAvance);
        }
    }
}
