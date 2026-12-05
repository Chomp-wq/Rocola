// EL MOTOR DE LAS TECLAS (4-12-2026, encargo T de sistema-49: «las teclas desde la raiz»; PENDIENTE.md §1a, «LAS TECLAS»). Lo que decide que
// le llega a la rocola de lo que el nucleo cuenta de los botones, SIN hilos ni aparatos: quien lo usa (TeclasLinux.cs, con sus hilos y los
// aparatos de /dev/input; o la orden --prueba-teclas, con aparatos en memoria) le da los eventos, el reloj y le pregunta cuando le toca
// despertar. Todo bajo el candado de quien lo usa. Lo que resuelve, cada cosa en la capa donde nace:
//  1. «REPETIDA» SE DECIDE EN EL ORIGEN. El nucleo solo entrega valor 1 cuando una tecla pasa de arriba a abajo (input_get_disposition) y
//     su propia repeticion llega como valor 2: cada valor 1 es una pulsacion NUEVA, tambien si la rocola cree que la tecla ya estaba abajo
//     (porque se perdio un soltar). Antes la rocola lo deducia de su propia tabla (PantallaRocola.AnotaTecla) y una moneda con la tabla
//     vieja se tiraba («la primera no, la segunda si»). Solo es repeticion lo que fabrica este motor.
//  2. SOLO REPITEN LAS FLECHAS Y EL ROJO de los botones de la rocola (y las teclas que no son botones: el teclado del dueno); el VERDE (poner),
//     la MONEDA y SALTAR no se repiten (decision del dueno del 4-12-2026: el verde mantenido abria el disco y su repeticion ya caia dentro
//     y pedia la primera cancion). Quien manda es la funcion Repite (Form1.RocolaOsTeclaRepite).
//  3. EL LATIDO ES EL DEL PROPIO NUCLEO. Mientras el nucleo cree una tecla abajo manda eventos de valor 2 (retraso 250 ms, periodo 33 ms de
//     fabrica): si dejan de llegar (mas de max(150 ms, 4 periodos)), la tecla ya no se repite. Un aparato sin repeticion del nucleo se
//     pregunta con EVIOCGKEY en cada repeticion, y si Linux no contesta (EVIOCGKEY falla), NO se repite.
//  4. SYN_DROPPED: se tiran los eventos hasta el siguiente SYN_REPORT, se relee el estado con EVIOCGKEY y se entregan los soltar (y los
//     apretar, como pulsacion nueva) que faltaban.
//  5. LA CONCILIACION DE TODAS LAS TECLAS que la rocola cree abajo, no solo la ultima: cada 100 ms se comparan con EVIOCGKEY y se entrega el
//     soltar que falte (si la diferencia se ve dos veces seguidas y la tecla lleva mas de 250 ms abajo: un soltar que aun no se leyo no cuenta).
//  6. UN TOPE DE 20 s: una tecla que el nucleo da apretada mas de 20 s deja de repetirse y se apunta («¿boton trabado?»); la siguiente
//     pulsacion de verdad la arregla.
//  7. Cada pulso de MONEDA con su duracion (la hora de los eventos del nucleo) y si se acredito: PulsoMoneda.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rocola
{
    // LO QUE SE SABE DE UN PULSO DE MONEDA: lo llena el motor (la duracion, por la hora de los eventos del nucleo) y la pantalla (los creditos
    // antes y despues de entregar la tecla); la linea de la bitacora sale al entregar el soltar.
    internal sealed class PulsoMoneda
    {
        internal double DuroMs = -1;
        internal int Antes = -1, Despues = -1;
        internal string Motivo;       // por que no se acredito (lo pone la pantalla)
        internal bool Corregido;      // el soltar lo entrego la conciliacion o la repeticion, no el aparato
        internal string Linea()
        {
            string dur = DuroMs >= 0 ? "pulso de " + DuroMs.ToString("0", CultureInfo.InvariantCulture) + " ms" : "pulso de duracion desconocida";
            if (Corregido) dur += " (el soltar no llego: lo entrego el programa)";
            if (Antes < 0 || Despues < 0) return "moneda: " + dur + "; sin dato de creditos";
            if (Despues > Antes) return "moneda: " + dur + "; ACREDITO +" + (Despues - Antes).ToString(CultureInfo.InvariantCulture) + " (creditos " + Antes.ToString(CultureInfo.InvariantCulture) + " -> " + Despues.ToString(CultureInfo.InvariantCulture) + ")";
            return "moneda: " + dur + "; NO se acredito (creditos " + Antes.ToString(CultureInfo.InvariantCulture) + " -> " + Despues.ToString(CultureInfo.InvariantCulture) + ")" + (string.IsNullOrEmpty(Motivo) ? "" : ": " + Motivo);
        }
    }

    internal sealed class TeclasMotor
    {
        internal const int RetrasoMs = 500, RepeticionMs = 33, ConciliaMs = 100, TopeMs = 20000, SoltarMinimoMs = 250;

        // ---- lo que se le enchufa ----
        // (tecla, abajo, repetida, pulso): repetida = null deja que la pantalla la deduzca de su tabla (solo ROCOLA_PULSA)
        internal Action<Tecla, bool, bool?, PulsoMoneda> Entrega = delegate { };
        internal Func<int, bool> Repite = delegate { return true; };          // ¿esa tecla de Windows se repite al dejarla apretada?
        internal Func<int, bool> EsMoneda = delegate { return false; };
        internal Func<double> Ahora = delegate { return Environment.TickCount64; };
        internal Action<string, string> Apunta = delegate { };                // (categoria, renglon): la bitacora de las teclas
        internal Func<int, int> EstadoGlobal = delegate { return -1; };       // 1 abajo, 0 arriba, -1 no se sabe: para las teclas sin aparato (ROCOLA_PULSA)
        internal Func<bool> HayAparatos = delegate { return false; };
        internal Action<int> Desconocida = delegate { };

        private sealed class Apretada
        {
            internal AparatoTeclas Ap; internal int Codigo, Vk; internal long DownUs; internal double DownMs;
            internal PulsoMoneda Pulso; internal int Discrepa;
        }
        private readonly List<Apretada> apretadas = new List<Apretada>();   // las teclas que los aparatos dieron por apretadas y aun no sueltas
        private Apretada rep;                                                // la que se esta repitiendo (null: ninguna)
        private double repEn, repDesde, proxConcilia;
        private bool repAvisoSinLatido, repAvisoSinEstado;
        private int latidoVk; private double latidoMs;
        private readonly HashSet<AparatoTeclas> sinEstadoAvisado = new HashSet<AparatoTeclas>();

        internal int Apretadas { get { return apretadas.Count; } }
        internal bool Repitiendo { get { return rep != null; } }
        private static bool Modificador(int vk) { return vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x14; }

        // ---------------------------------------------------------------- los eventos
        // el latido del nucleo: un evento de valor 2 (la repeticion del propio nucleo)
        internal void Latido(AparatoTeclas a, int codigo)
        {
            int vk = Botones.CodigoWindows(codigo);
            if (vk > 0) { latidoVk = vk; latidoMs = Ahora(); }
        }

        internal void Tecla(AparatoTeclas a, int codigo, bool abajo, long us)
        {
            int vk = Botones.CodigoWindows(codigo);
            if (vk == 0) { if (abajo) Desconocida(codigo); return; }
            if (abajo) Baja(a, codigo, vk, us); else Sube(a, codigo, vk, us);
        }

        private Apretada Busca(AparatoTeclas a, int codigo)
        {
            foreach (Apretada p in apretadas) if (p.Ap == a && p.Codigo == codigo) return p;
            return null;
        }

        private void Baja(AparatoTeclas a, int codigo, int vk, long us)
        {
            double ahora = Ahora();
            Apretada ya = Busca(a, codigo);
            if (ya != null)
            {
                // el nucleo solo manda valor 1 con la tecla arriba: se perdio su soltar. ES una pulsacion nueva (la moneda no se tira).
                apretadas.Remove(ya);
                if (rep == ya) rep = null;
                Apunta("perdido", "tecla " + vk.ToString(CultureInfo.InvariantCulture) + " (Linux " + codigo.ToString(CultureInfo.InvariantCulture) + ") apretada otra vez sin que se viera soltar la anterior: se perdio un soltar; cuenta como pulsacion nueva");
                // el soltar que falto se entrega antes (la rocola y su tabla quedan en orden y el pulso anterior de la moneda deja su renglon)
                if (ya.Pulso != null) { ya.Pulso.Corregido = true; ya.Pulso.DuroMs = ahora - ya.DownMs; }
                Entrega((Tecla)vk, false, null, ya.Pulso);
            }
            Apretada p = new Apretada(); p.Ap = a; p.Codigo = codigo; p.Vk = vk; p.DownUs = us; p.DownMs = ahora;
            if (EsMoneda(vk)) p.Pulso = new PulsoMoneda();
            apretadas.Add(p);
            Entrega((Tecla)vk, true, false, p.Pulso);
            if (!Modificador(vk))
            {
                if (Repite(vk)) { rep = p; repEn = ahora + RetrasoMs; repDesde = ahora; repAvisoSinLatido = repAvisoSinEstado = false; }
                else rep = null;   // (como en el nucleo: la ultima apretada manda; si esa no se repite, no se repite nada)
            }
        }

        private void Sube(AparatoTeclas a, int codigo, int vk, long us)
        {
            Apretada p = Busca(a, codigo);
            PulsoMoneda pm = null;
            if (p != null)
            {
                apretadas.Remove(p);
                if (rep == p) rep = null;
                pm = p.Pulso;
                if (pm != null && us > 0 && p.DownUs > 0) pm.DuroMs = (us - p.DownUs) / 1000.0;
                else if (pm != null) pm.DuroMs = Ahora() - p.DownMs;
            }
            else if (rep != null && rep.Ap == a && rep.Vk == vk) rep = null;
            Entrega((Tecla)vk, false, null, pm);
        }

        // ---- las teclas de prueba que se dejan apretadas (ROCOLA_PULSA=S:VK~MS): sin aparato, con la repeticion de XP ----
        internal void BajaPrueba(int vk)
        {
            double ahora = Ahora();
            Apretada p = new Apretada(); p.Vk = vk; p.DownMs = ahora;
            Entrega((Tecla)vk, true, null, null);
            if (!Modificador(vk))
            {
                if (Repite(vk)) { rep = p; repEn = ahora + RetrasoMs; repDesde = ahora; repAvisoSinLatido = repAvisoSinEstado = false; }
                else rep = null;
            }
        }
        internal void SubePrueba(int vk)
        {
            if (rep != null && rep.Ap == null && rep.Vk == vk) rep = null;
            Entrega((Tecla)vk, false, null, null);
        }

        // ---------------------------------------------------------------- SYN_DROPPED
        // El nucleo perdio eventos (el buffer del aparato se lleno): despues de tirar hasta el SYN_REPORT, se relee el estado y se arregla.
        // (revision 51, K4) 'perdido': lo que el lector sabe de lo perdido (los eventos tirados hasta el SYN_REPORT y los ms entre el ultimo evento bueno y el aviso)
        internal void Resincroniza(AparatoTeclas a, string perdido = "")
        {
            byte[] bits = new byte[96];
            if (!a.Estado(bits)) { Apunta("dropped", a.Ruta + ": SYN_DROPPED y EVIOCGKEY no contesta: no se pudo releer el estado"); return; }
            int sueltas = 0, apretos = 0;
            foreach (Apretada p in apretadas.ToArray())
            {
                if (p.Ap != a || AparatoTeclas.Abajo(bits, p.Codigo)) continue;
                apretadas.Remove(p); if (rep == p) rep = null;
                if (p.Pulso != null) { p.Pulso.Corregido = true; p.Pulso.DuroMs = Ahora() - p.DownMs; }
                Entrega((Tecla)p.Vk, false, null, p.Pulso); sueltas++;
            }
            for (int c = 0; c < 0x2FF; c++)
            {
                if (c >= 0x100 && c < 0x160) continue;   // botones de raton y de mando: no son teclas de la rocola
                if (!AparatoTeclas.Abajo(bits, c) || Busca(a, c) != null) continue;
                int vk = Botones.CodigoWindows(c);
                if (vk == 0) continue;
                Baja(a, c, vk, 0); apretos++;
            }
            Apunta("dropped", a.Ruta + ": SYN_DROPPED (el nucleo perdio eventos" + perdido + "); releido el estado: " + sueltas.ToString(CultureInfo.InvariantCulture) + " soltar y " + apretos.ToString(CultureInfo.InvariantCulture) + " apretar que faltaban");
        }

        // ---------------------------------------------------------------- un aparato que se va
        // sus teclas abajo se sueltan (menos las que otro aparato aun tiene apretadas)
        internal void QuitaAparato(AparatoTeclas a)
        {
            int n = 0;
            foreach (Apretada p in apretadas.ToArray())
            {
                if (p.Ap != a) continue;
                apretadas.Remove(p); if (rep == p) rep = null;
                if (EstadoGlobal(p.Vk) == 1) continue;
                if (p.Pulso != null) { p.Pulso.Corregido = true; p.Pulso.DuroMs = Ahora() - p.DownMs; }
                Entrega((Tecla)p.Vk, false, null, p.Pulso); n++;
            }
            if (n > 0) Apunta("placa", a.Ruta + " se fue con " + n.ToString(CultureInfo.InvariantCulture) + " tecla(s) abajo: se soltaron");
        }

        // ---------------------------------------------------------------- el reloj
        // ms hasta cuando hay que llamar a Tick (-1: sin prisa, hasta el siguiente evento)
        internal int ProximaEspera()
        {
            double ahora = Ahora(), w = double.MaxValue;
            if (rep != null) w = Math.Max(0, repEn - ahora);
            if (apretadas.Count > 0) w = Math.Min(w, Math.Max(0, proxConcilia - ahora));
            return w == double.MaxValue ? -1 : (int)Math.Ceiling(w);
        }

        internal void Tick()
        {
            double ahora = Ahora();
            Concilia(ahora);
            Repeticion(ahora);
        }

        private void Concilia(double ahora)
        {
            if (apretadas.Count == 0 || ahora < proxConcilia) return;
            proxConcilia = ahora + ConciliaMs;
            List<AparatoTeclas> vistos = new List<AparatoTeclas>();
            foreach (Apretada p in apretadas) if (p.Ap != null && !vistos.Contains(p.Ap)) vistos.Add(p.Ap);
            foreach (AparatoTeclas a in vistos)
            {
                byte[] bits = new byte[96];
                if (!a.Estado(bits))
                {
                    if (sinEstadoAvisado.Add(a)) Apunta("placa", a.Ruta + ": EVIOCGKEY no contesta: no se pueden conciliar sus teclas (y no se repiten)");
                    continue;
                }
                foreach (Apretada p in apretadas.ToArray())
                {
                    if (p.Ap != a) continue;
                    if (AparatoTeclas.Abajo(bits, p.Codigo)) { p.Discrepa = 0; continue; }
                    if (ahora - p.DownMs < SoltarMinimoMs) continue;
                    if (++p.Discrepa < 2) continue;
                    Corrige(p, ahora, "conciliacion: el nucleo ya la ve suelta");
                }
            }
        }

        // la rocola creia abajo una tecla que el nucleo ya ve suelta: se entrega el soltar que falto
        private void Corrige(Apretada p, double ahora, string motivo)
        {
            apretadas.Remove(p); if (rep == p) rep = null;
            if (p.Pulso != null) { p.Pulso.Corregido = true; p.Pulso.DuroMs = ahora - p.DownMs; }
            Apunta("soltar", "tecla " + p.Vk.ToString(CultureInfo.InvariantCulture) + " (Linux " + p.Codigo.ToString(CultureInfo.InvariantCulture) + ", " + (p.Ap != null ? p.Ap.Ruta : "prueba") + "): soltar corregido (" + motivo + "); la rocola la creia abajo hace " + (ahora - p.DownMs).ToString("0", CultureInfo.InvariantCulture) + " ms");
            Entrega((Tecla)p.Vk, false, null, p.Pulso);
        }

        private bool LatidoReciente(Apretada r, double ahora)
        {
            double umbral = Math.Max(150.0, 4.0 * r.Ap.PeriodoRep);
            return latidoVk == r.Vk && ahora - latidoMs <= umbral;
        }

        private void Repeticion(double ahora)
        {
            if (rep == null || ahora < repEn) return;
            Apretada r = rep;
            if (ahora - repDesde > TopeMs)
            {
                rep = null;
                Apunta("tope", "tecla " + r.Vk.ToString(CultureInfo.InvariantCulture) + " (" + (r.Ap != null ? r.Ap.Ruta : "prueba") + ") lleva mas de " + (TopeMs / 1000).ToString(CultureInfo.InvariantCulture) + " s abajo: ya no se repite (¿boton trabado?); la siguiente pulsacion la arregla");
                return;
            }
            int est;
            if (r.Ap != null) { byte[] b = new byte[96]; est = r.Ap.Estado(b) ? (AparatoTeclas.Abajo(b, r.Codigo) ? 1 : 0) : -1; }
            else est = EstadoGlobal(r.Vk);
            if (est == 0)
            {
                if (r.Ap != null && apretadas.Contains(r)) Corrige(r, ahora, "antes de repetirla: el nucleo ya la ve suelta");
                else { rep = null; Entrega((Tecla)r.Vk, false, null, null); }
                return;
            }
            if (est < 0 && (r.Ap != null || HayAparatos()))
            {
                // Linux no contesta: NO se repite (antes seguia repitiendo)
                if (!repAvisoSinEstado) { repAvisoSinEstado = true; Apunta("repite", "tecla " + r.Vk.ToString(CultureInfo.InvariantCulture) + ": EVIOCGKEY no contesta; no se repite"); }
                repEn = ahora + RepeticionMs; return;
            }
            if (r.Ap != null && r.Ap.TieneRep && !LatidoReciente(r, ahora))
            {
                // el nucleo dejo de mandar su repeticion: ya no cree la tecla abajo (o el aparato se callo): no se repite
                if (!repAvisoSinLatido) { repAvisoSinLatido = true; Apunta("repite", "tecla " + r.Vk.ToString(CultureInfo.InvariantCulture) + " (" + r.Ap.Ruta + "): el nucleo no manda su repeticion; no se repite"); }
                repEn = ahora + RepeticionMs; return;
            }
            Entrega((Tecla)r.Vk, true, true, null);
            repEn += RepeticionMs;
            if (repEn < ahora) repEn = ahora + RepeticionMs;   // (sin rafagas si se atraso)
        }
    }
}
