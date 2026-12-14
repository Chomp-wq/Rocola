// LA PRUEBA DE LAS TECLAS (4-12-2026, encargo T de sistema-49): `rocola-xp --prueba-teclas` corre el MOTOR de las teclas (Plataforma/TeclasMotor.cs)
// sin hilos, sin pantalla y sin aparatos de verdad: los eventos, el reloj y el estado que el «nucleo» contestaria a EVIOCGKEY se los da la
// prueba, y se mira lo que entregaria a la rocola (tecla, abajo o arriba, repetida o no) y lo que apuntaria en la bitacora. Cada escena nace de
// uno de los fallos del analisis de la causa raiz (PENDIENTE.md §1a, «LAS TECLAS») y FALLA con el programa de antes (que deducia «repetida» de
// su propia tabla, repetia siempre la ultima tecla, seguia repitiendo si Linux no contestaba y miraba solo la ultima tecla): lo comprueba la
// bateria Pruebas/RocolaOs/teclas con la rocola entera, contra el programa de antes.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsTeclasPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-teclas", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        // los botones de la rocola de la prueba (los datos de partida: arriba 38, abajo 40, izquierda 37, derecha 39, poner 13, regresar 27, moneda 67, saltar 16)
        private const int Arriba = 38, Poner = 13, Regresar = 27, Moneda = 67, Saltar = 16, LetraA = 65;
        private static int Lx(int vk) { for (int c = 1; c < 0x2FF; c++) if (c < 0x100 || c >= 0x160) if (Botones.CodigoWindows(c) == vk) return c; return 0; }

        private sealed class Entregada { internal int Vk; internal bool Abajo; bool? rep; internal bool Rep { get { return rep == true; } } internal bool? Cruda { get { return rep; } } internal Entregada(int vk, bool abajo, bool? r) { Vk = vk; Abajo = abajo; rep = r; } internal double Ms; internal PulsoMoneda Pulso; }

        // un mundo de prueba: el reloj, lo entregado, la bitacora y el estado que contestaria el nucleo
        private sealed class Mundo
        {
            internal double T;
            internal List<Entregada> Entregadas = new List<Entregada>();
            internal List<string> Lineas = new List<string>();
            internal List<PulsoMoneda> Pulsos = new List<PulsoMoneda>();
            internal TeclasMotor M = new TeclasMotor();
            internal int Creditos;                                   // lo que «la rocola» tiene: la moneda suma 4
            internal HashSet<AparatoTeclas> Aparatos = new HashSet<AparatoTeclas>();
            internal Mundo()
            {
                M.Ahora = delegate { return T; };
                M.Apunta = delegate (string cat, string l) { Lineas.Add(cat + ": " + l); };
                M.Repite = delegate (int vk) { return !(vk == Poner || vk == Moneda || vk == Saltar); };   // como RocolaOsTeclaRepite
                M.EsMoneda = delegate (int vk) { return vk == Moneda; };
                M.HayAparatos = delegate { return Aparatos.Count > 0; };
                M.EstadoGlobal = delegate (int vk) { return Aparatos.Count > 0 ? 0 : -1; };
                M.Entrega = delegate (Tecla t, bool abajo, bool? rep, PulsoMoneda pm)
                {
                    Entregada e = new Entregada((int)t, abajo, rep); e.Ms = T; e.Pulso = pm; Entregadas.Add(e);
                    // lo que hace la rocola con una moneda: suma si NO es repeticion (ProcessCmdKey: IsCoin && !msg.Repetida)
                    if (pm != null && abajo) { pm.Antes = Creditos; if (rep != true) Creditos += 4; pm.Despues = Creditos; if (pm.Despues <= pm.Antes) pm.Motivo = "repetida"; }
                    if (pm != null && !abajo) Lineas.Add("moneda: " + pm.Linea());
                };
            }
            // un aparato en memoria: su estado de teclas (los codigos de Linux apretados) lo cambia la prueba
            internal sealed class Fake { internal AparatoTeclas A; internal HashSet<int> Abajo = new HashSet<int>(); internal bool NoContesta; }
            internal Fake Aparato(string ruta, bool conRep)
            {
                Fake f = new Fake(); f.A = new AparatoTeclas(); f.A.Ruta = ruta; f.A.Nombre = "placa " + ruta; f.A.TieneRep = conRep;
                f.A.LeeEstado = delegate (byte[] bits)
                {
                    if (f.NoContesta) return false;
                    Array.Clear(bits, 0, bits.Length);
                    foreach (int c in f.Abajo) bits[c >> 3] |= (byte)(1 << (c & 7));
                    return true;
                };
                Aparatos.Add(f.A);
                return f;
            }
            internal long Us { get { return (long)(T * 1000.0); } }
            internal void Baja(Fake f, int vk) { int c = Lx(vk); f.Abajo.Add(c); M.Tecla(f.A, c, true, Us); }
            internal void Sube(Fake f, int vk) { int c = Lx(vk); f.Abajo.Remove(c); M.Tecla(f.A, c, false, Us); }
            // pasa ms milisegundos de a 11, con el latido del nucleo (valor 2 de la tecla dada, cada 33 ms) si latido > 0; (la 55) cada latido con
            // su hora del nucleo, como lo manda el lector
            internal void Pasa(double ms, Fake f = null, int latidoVk = 0)
            {
                double fin = T + ms, prox = T;
                while (T < fin)
                {
                    T += 11;
                    if (f != null && latidoVk > 0 && T >= prox) { M.Latido(f.A, Lx(latidoVk), Us); prox = T + 33; }
                    M.Tick();
                }
            }
            // (la 55) un evento de valor 2 suelto, con la hora del nucleo dada (us; 0: la de ahora)
            internal void Repeticion(Fake f, int vk, long us = 0) { M.Latido(f.A, Lx(vk), us > 0 ? us : Us); }
            internal int Repeticiones(int vk) { int n = 0; foreach (Entregada e in Entregadas) if (e.Vk == vk && e.Abajo && e.Rep) n++; return n; }
            internal int Bajadas(int vk) { int n = 0; foreach (Entregada e in Entregadas) if (e.Vk == vk && e.Abajo && !e.Rep) n++; return n; }
            internal int Subidas(int vk) { int n = 0; foreach (Entregada e in Entregadas) if (e.Vk == vk && !e.Abajo) n++; return n; }
            internal bool Dice(string trozo) { foreach (string l in Lineas) if (l.IndexOf(trozo, StringComparison.Ordinal) >= 0) return true; return false; }
            internal int Cuenta(string trozo) { int n = 0; foreach (string l in Lineas) if (l.IndexOf(trozo, StringComparison.Ordinal) >= 0) n++; return n; }
        }

        internal static int Corre(string[] a)
        {
            if (Lx(Moneda) == 0 || Lx(Arriba) == 0 || Lx(Poner) == 0 || Lx(Regresar) == 0 || Lx(Saltar) == 0 || Lx(LetraA) == 0) { Console.WriteLine("MAL   la tabla de Botones no tiene las teclas de la prueba"); return 1; }
            string quien = a.Length > 0 ? a[0] : "todo";
            if (quien == "todo" || quien == "moneda") Moneda_();
            if (quien == "todo" || quien == "repite") Repite_();
            if (quien == "todo" || quien == "latido") Latido_();
            if (quien == "todo" || quien == "dropped") Dropped_();
            if (quien == "todo" || quien == "concilia") Concilia_();
            if (quien == "todo" || quien == "placas") Placas_();
            if (quien == "todo" || quien == "bitacora") Bitacora_();
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- la moneda
        private static void Moneda_()
        {
            Console.WriteLine("== moneda");
            // (a) un soltar perdido y la moneda siguiente: acredita A LA PRIMERA (antes: la tabla vieja la daba por repetida y se tiraba)
            Mundo w = new Mundo(); Mundo.Fake f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Moneda); w.Pasa(40);   // (el soltar de este pulso se pierde: ni el evento ni el estado lo ven... el estado si dice «arriba»)
            f.Abajo.Clear();
            w.Pasa(300);
            w.Baja(f, Moneda); w.Pasa(30); w.Sube(f, Moneda);
            Si("un soltar perdido y otra moneda: las dos se entregan como pulsacion nueva (nada de repetida)", w.Bajadas(Moneda) == 2 && w.Repeticiones(Moneda) == 0);
            Si("  y la rocola acredita las dos a la primera (8 creditos)", w.Creditos == 8);
            Si("  y se apunta que se perdio un soltar o que la conciliacion lo corrigio", w.Dice("soltar corregido") || w.Dice("se perdio un soltar"));

            // (b) el soltar perdido DE VERDAD (el estado sigue «abajo» hasta que otra pulsacion lo arregla): la moneda siguiente acredita
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Moneda); w.Pasa(40);                // sin soltar y sin que el estado cambie (el nucleo lo cree abajo)
            w.Baja(f, Moneda);                            // el nucleo mando otra vez valor 1: entonces el vio un soltar que nosotros no
            Si("moneda apretada con la anterior sin soltar: se entrega como nueva y acredita (8 creditos)", w.Bajadas(Moneda) == 2 && w.Creditos == 8);
            Si("  y se apunta «se perdio un soltar», con el soltar que falto entregado antes y el renglon del pulso anterior", w.Dice("se perdio un soltar") && w.Subidas(Moneda) == 1 && w.Dice("el soltar no llego"));

            // (c) pulsos de 20 ms seguidos: todos acreditan, cada uno con su duracion
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            for (int i = 0; i < 6; i++) { w.Baja(f, Moneda); w.Pasa(22); w.Sube(f, Moneda); w.Pasa(40); }
            Si("seis pulsos de 20 ms seguidos: seis monedas (24 creditos)", w.Creditos == 24 && w.Bajadas(Moneda) == 6);
            bool duraciones = true; int conDur = 0;
            foreach (Entregada e in w.Entregadas) if (e.Pulso != null && !e.Abajo) { conDur++; if (e.Pulso.DuroMs < 21 || e.Pulso.DuroMs > 23) duraciones = false; }
            Si("  cada soltar trae la duracion del pulso por la hora del nucleo (22 ms, no la del programa)", conDur == 6 && duraciones);
            Si("  y cada pulso deja su renglon en la bitacora con «ACREDITO +4»", w.Cuenta("ACREDITO +4") == 6);

            // (d) la moneda NO se repite aunque se deje apretada (la rocola ya la ignoraba; ahora ni siquiera llega)
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Moneda); w.Pasa(1500, f, Moneda); w.Sube(f, Moneda);
            Si("la moneda apretada 1,5 s: una sola entrega y ninguna repeticion (un pulso largo del monedero cuenta una vez)", w.Bajadas(Moneda) == 1 && w.Repeticiones(Moneda) == 0 && w.Creditos == 4);
            Si("  el renglon dice cuanto duro (1,5 s) y que acredito", w.Dice("pulso de 15") && w.Dice("ACREDITO +4"));

            // (e) (14-12-2026, la 55) EL SOLTAR QUE EL NUCLEO NO VIO: la placa PS/2 no mando el soltar de una moneda; el nucleo la sigue creyendo
            // abajo (EVIOCGKEY tambien) y el apretar de la moneda siguiente le llega como repeticion (valor 2). Antes se tomaba por latido y la
            // moneda se perdia sin renglon.
            w = new Mundo(); f = w.Aparato("/dev/input/event4", true); w.Pasa(1000);
            w.Baja(f, Moneda); w.Pasa(40);                 // el soltar no llega: f.Abajo la sigue teniendo (el nucleo la cree abajo)
            w.Pasa(3000);                                  // un rato sin nada: un monedero no repite
            w.Repeticion(f, Moneda); w.Pasa(55);           // la moneda siguiente: atkbd la manda como valor 2
            f.Abajo.Remove(Lx(Moneda)); w.Sube(f, Moneda); w.Pasa(200);   // y su soltar si llega
            Si("moneda cuyo soltar el nucleo no vio y otra moneda 3 s despues (le llega como repeticion): las dos acreditan (8 creditos)", w.Bajadas(Moneda) == 2 && w.Repeticiones(Moneda) == 0 && w.Creditos == 8);
            Si("  y se apunta que llego como repeticion del nucleo", w.Dice("llego como repeticion del nucleo") && w.Dice("cuenta como moneda nueva"));
            Si("  con un renglon por pulso: el primero sin su soltar, el segundo con su duracion (55 ms)", w.Cuenta("ACREDITO +4") == 2 && w.Dice("el soltar no llego") && w.Dice("pulso de 55 ms"));

            // (f) una moneda mantenida (o un boton) con la repeticion del teclado PS/2 a lo mas lento: retraso de 1 s y una cada 0,5 s. No es moneda nueva
            w = new Mundo(); f = w.Aparato("/dev/input/event4", true); w.Pasa(1000);
            w.Baja(f, Moneda); w.Pasa(1000);
            for (int i = 0; i < 8; i++) { w.Repeticion(f, Moneda); w.Pasa(500); }
            f.Abajo.Remove(Lx(Moneda)); w.Sube(f, Moneda);
            Si("moneda mantenida 5 s con la repeticion mas lenta del PS/2 (1 s y cada 0,5 s): una sola moneda (4 creditos)", w.Bajadas(Moneda) == 1 && w.Creditos == 4 && !w.Dice("llego como repeticion"));
            Si("  y el renglon cuenta las repeticiones que llegaron con ella abajo", w.Dice("con 8 repeticion(es) del nucleo"));

            // (g) EL LECTOR ATRASADO (el A4 ocupado): la moneda mantenida con su repeticion de fabrica (250 ms y cada 33 ms) se lee de golpe 3 s
            // despues; el motor mira la hora del NUCLEO de cada evento, no la de ahora: no hay moneda nueva
            w = new Mundo(); f = w.Aparato("/dev/input/event4", true); w.Pasa(1000);
            long abajoUs = w.Us; w.Baja(f, Moneda); w.Pasa(3000);
            for (int i = 0; i < 80; i++) w.Repeticion(f, Moneda, abajoUs + 250000 + i * 33000L);
            f.Abajo.Remove(Lx(Moneda)); w.M.Tecla(f.A, Lx(Moneda), false, abajoUs + 2900000);
            Si("lector atrasado 3 s con una moneda mantenida y su repeticion leida de golpe: una sola moneda (4 creditos)", w.Bajadas(Moneda) == 1 && w.Creditos == 4 && !w.Dice("llego como repeticion"));

            // (h) lo que todavia se pierde: la moneda siguiente cae antes de 1,5 s (no se distingue de la repeticion de una tecla mantenida). El
            // renglon de la moneda anterior lo delata: un pulso largo «con 1 repeticion del nucleo»
            w = new Mundo(); f = w.Aparato("/dev/input/event4", true); w.Pasa(1000);
            w.Baja(f, Moneda); w.Pasa(40); w.Pasa(800);
            w.Repeticion(f, Moneda); w.Pasa(55);
            f.Abajo.Remove(Lx(Moneda)); w.Sube(f, Moneda);
            Si("moneda sin soltar y otra a los 0,8 s: la segunda no se distingue y no suma (4 creditos), pero el renglon dice «con 1 repeticion(es)»", w.Creditos == 4 && w.Dice("con 1 repeticion(es) del nucleo") && w.Dice("pulso de 90"));

            // (i) (la 55, SP) ATRASO DE LA LECTURA contra SOLTAR PERDIDO. El nucleo ya ve suelta una tecla y la rocola aun no ha leido su soltar (el hilo que lee sin sitio en el procesador):
            // la conciliacion la corrige; si despues llega su soltar de verdad, la bitacora dice que fue atraso; si en cambio llega otro apretar, que el soltar se perdio
            w = new Mundo(); f = w.Aparato("/dev/input/event4", true); w.Pasa(1000);
            w.Baja(f, Arriba); f.Abajo.Remove(Lx(Arriba)); w.Pasa(700);
            bool corr = w.Dice("soltar corregido (conciliacion");
            w.M.Tecla(f.A, Lx(Arriba), false, w.Us); w.Pasa(50);
            Si("tecla que el nucleo ve suelta y su soltar se lee 0,7 s tarde: se corrige y despues la bitacora dice que fue ATRASO de la lectura, no un soltar perdido", corr && w.Dice("era ATRASO de la lectura") && !w.Dice("SI se perdio"));
            w = new Mundo(); f = w.Aparato("/dev/input/event4", true); w.Pasa(1000);
            w.Baja(f, Arriba); f.Abajo.Remove(Lx(Arriba)); w.Pasa(700);
            w.Baja(f, Arriba); w.Pasa(50);
            Si("tecla que se corrige y despues llega otro apretar sin que llegara su soltar: la bitacora dice que SI se perdio un soltar", w.Dice("SI se perdio un soltar") && !w.Dice("era ATRASO"));
        }

        // ---------------------------------------------------------------- quien repite
        private static void Repite_()
        {
            Console.WriteLine("== repite");
            Mundo w = new Mundo(); Mundo.Fake f = w.Aparato("/dev/input/event0", true);
            // VERDE (poner), MONEDA y SALTAR mantenidos 1,5 s: nada de repeticiones
            foreach (int vk in new int[] { Poner, Moneda, Saltar })
            {
                w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
                w.Baja(f, vk); w.Pasa(1500, f, vk); w.Sube(f, vk);
                Si("la tecla " + vk + " (verde, moneda o saltar) mantenida 1,5 s: sin repeticiones", w.Bajadas(vk) == 1 && w.Repeticiones(vk) == 0 && w.Subidas(vk) == 1);
            }
            // flecha y ROJO mantenidos 1,5 s: repiten como XP (a los 500 ms y unas 30 veces por segundo)
            foreach (int vk in new int[] { Arriba, Regresar, LetraA })
            {
                w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
                w.Baja(f, vk); w.Pasa(1500, f, vk); w.Sube(f, vk);
                int r = w.Repeticiones(vk);
                Si("la tecla " + vk + " (" + (vk == Arriba ? "flecha" : vk == Regresar ? "rojo" : "un teclado normal") + ") mantenida 1,5 s: sigue repitiendo (" + r + " repeticiones, entre 25 y 36)", r >= 25 && r <= 36);
                double primera = double.MaxValue; foreach (Entregada e in w.Entregadas) if (e.Rep) { primera = e.Ms; break; }
                Si("  la primera repeticion a los ~500 ms (" + primera.ToString("0", CultureInfo.InvariantCulture) + ")", primera >= 500 && primera <= 520);
            }
            // lo que se aprieta despues manda: con la flecha mantenida, apretar el verde detiene la repeticion (como en el nucleo)
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Arriba); w.Pasa(700, f, Arriba); int antes = w.Repeticiones(Arriba);
            w.Baja(f, Poner); w.Pasa(700, f, Arriba); w.Sube(f, Poner); w.Sube(f, Arriba);
            Si("flecha mantenida y se aprieta el verde: la flecha deja de repetirse y el verde no empieza", w.Repeticiones(Arriba) == antes && w.Repeticiones(Poner) == 0);
            // las teclas de prueba sin aparato (ROCOLA_PULSA): la misma regla
            w = new Mundo(); w.M.EstadoGlobal = delegate { return 1; };
            w.M.BajaPrueba(Poner); w.Pasa(1500); w.M.SubePrueba(Poner);
            Si("ROCOLA_PULSA con el verde mantenido: sin repeticiones", w.Repeticiones(Poner) == 0 && w.Subidas(Poner) == 1);
            w = new Mundo(); w.M.EstadoGlobal = delegate { return 1; };
            w.M.BajaPrueba(Regresar); w.Pasa(1500); w.M.SubePrueba(Regresar);
            int rp = w.Repeticiones(Regresar);
            Si("ROCOLA_PULSA con el rojo mantenido: repite como siempre (" + rp + ")", rp >= 25 && rp <= 36 && w.Entregadas[0].Cruda == null);
        }

        // ---------------------------------------------------------------- el latido del nucleo, EVIOCGKEY y el tope
        private static void Latido_()
        {
            Console.WriteLine("== latido");
            // el latido se corta con la tecla «abajo» para el nucleo (la placa dejo de hablar): se deja de repetir
            Mundo w = new Mundo(); Mundo.Fake f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Arriba); w.Pasa(900, f, Arriba); int hasta = w.Repeticiones(Arriba);
            w.Pasa(2000);   // ya sin latido
            int despues = w.Repeticiones(Arriba);
            Si("el latido del nucleo se corta con la tecla abajo: la repeticion para (" + hasta + " antes, " + despues + " despues; como mucho 5 mas por el margen de 150 ms)", hasta >= 8 && despues - hasta <= 5);
            Si("  y se apunta que el nucleo no manda su repeticion", w.Dice("el nucleo no manda su repeticion"));
            w.Sube(f, Arriba);

            // si el latido vuelve, vuelve a repetir
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Arriba); w.Pasa(700, f, Arriba); w.Pasa(400); int a1 = w.Repeticiones(Arriba); w.Pasa(500, f, Arriba); int a2 = w.Repeticiones(Arriba);
            Si("si el latido vuelve, vuelve a repetir (" + a1 + " -> " + a2 + ")", a2 > a1 + 5);

            // EVIOCGKEY falla: NO se repite (antes seguia repitiendo para siempre)
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true); f.NoContesta = true;
            w.Baja(f, Arriba); w.Pasa(1500, f, Arriba); w.Sube(f, Arriba);
            Si("EVIOCGKEY no contesta: la flecha mantenida 1,5 s no se repite", w.Repeticiones(Arriba) == 0 && w.Bajadas(Arriba) == 1);
            Si("  y se apunta", w.Dice("EVIOCGKEY no contesta"));

            // un aparato SIN repeticion del nucleo: se pregunta con EVIOCGKEY y repite mientras diga «abajo»
            w = new Mundo(); f = w.Aparato("/dev/input/event0", false);
            w.Baja(f, Arriba); w.Pasa(1500); int sinRep = w.Repeticiones(Arriba); w.Sube(f, Arriba);
            Si("sin repeticion del nucleo (sin EV_REP): repite con EVIOCGKEY (" + sinRep + ")", sinRep >= 25 && sinRep <= 36);
            // ... y se para al soltarse sin que llegue el soltar (EVIOCGKEY dice arriba)
            w = new Mundo(); f = w.Aparato("/dev/input/event0", false);
            w.Baja(f, Arriba); w.Pasa(700); f.Abajo.Clear(); w.Pasa(700);
            Si("un soltar perdido con la flecha mantenida: EVIOCGKEY dice arriba, se entrega el soltar y se para", w.Subidas(Arriba) == 1 && w.Repeticiones(Arriba) <= 8 && w.Dice("soltar corregido"));

            // el tope de 20 s: una tecla que el nucleo da apretada 25 s (con latido) deja de repetirse a los 20 s
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Arriba); w.Pasa(25000, f, Arriba);
            double ultima = 0; foreach (Entregada e in w.Entregadas) if (e.Rep) ultima = e.Ms;
            Si("el tope de 20 s: la ultima repeticion a los " + (ultima / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " s (entre 19,9 y 20,1)", ultima >= 19900 && ultima <= 20100);
            Si("  y se apunta «¿boton trabado?»", w.Dice("boton trabado"));
            int antesTope = w.Repeticiones(Arriba);
            w.Sube(f, Arriba); w.Baja(f, Arriba); w.Pasa(1000, f, Arriba);
            Si("  la siguiente pulsacion de verdad la arregla (vuelve a repetir)", w.Repeticiones(Arriba) > antesTope + 10);
        }

        // ---------------------------------------------------------------- SYN_DROPPED
        private static void Dropped_()
        {
            Console.WriteLine("== dropped");
            // SYN_DROPPED con un soltar dentro: la A estaba abajo y el nucleo ya la ve arriba; la B esta abajo y no se vio su apretar
            Mundo w = new Mundo(); Mundo.Fake f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, LetraA); w.Pasa(50);
            f.Abajo.Clear(); f.Abajo.Add(Lx(Moneda));    // en lo perdido: se solto la A y se apreto la moneda
            w.M.Resincroniza(f.A);
            Si("SYN_DROPPED: el soltar que faltaba se entrega (la A)", w.Subidas(LetraA) == 1);
            Si("  y el apretar que faltaba, como pulsacion nueva (la moneda acredita)", w.Bajadas(Moneda) == 1 && w.Creditos == 4);
            Si("  y se apunta con la cuenta (1 soltar y 1 apretar)", w.Dice("SYN_DROPPED") && w.Dice("1 soltar y 1 apretar"));
            // lo que ya estaba bien no se toca
            w.Pasa(100); int e0 = w.Entregadas.Count; w.M.Resincroniza(f.A);
            Si("  releer otra vez sin cambios no entrega nada", w.Entregadas.Count == e0);
            // la rocola no puede leer el estado
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true); f.NoContesta = true;
            w.Baja(f, LetraA); w.M.Resincroniza(f.A);
            Si("SYN_DROPPED con EVIOCGKEY que no contesta: se apunta y no se rompe nada", w.Dice("no se pudo releer") && w.Subidas(LetraA) == 0);
        }

        // ---------------------------------------------------------------- la conciliacion
        private static void Concilia_()
        {
            Console.WriteLine("== concilia");
            // dos teclas que la rocola cree abajo (no solo la ultima) y el nucleo ya ve sueltas
            Mundo w = new Mundo(); Mundo.Fake f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, LetraA); w.Baja(f, Poner); w.Baja(f, Moneda);
            f.Abajo.Clear();   // se perdieron los tres soltar
            w.Pasa(120);
            Si("antes de 250 ms no se corrige (un soltar que aun no se leyo no cuenta)", w.Subidas(LetraA) == 0 && w.Subidas(Poner) == 0);
            w.Pasa(500);
            Si("la conciliacion entrega el soltar de TODAS las teclas que cree abajo (A, verde y moneda)", w.Subidas(LetraA) == 1 && w.Subidas(Poner) == 1 && w.Subidas(Moneda) == 1);
            Si("  se apunta cada soltar corregido", w.Cuenta("soltar corregido") == 3);
            Si("  el pulso de la moneda dice que el soltar lo entrego el programa", w.Dice("el soltar no llego"));
            // si el nucleo las sigue viendo abajo, no se toca nada
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, LetraA); w.Baja(f, Poner); w.Pasa(3000);
            Si("con el nucleo diciendo «abajo» no se corrige nada (3 s)", w.Subidas(LetraA) == 0 && w.Subidas(Poner) == 0);
            // una sola diferencia vista no basta (se necesitan dos comprobaciones seguidas)
            w = new Mundo(); f = w.Aparato("/dev/input/event0", true);
            w.Baja(f, Poner); w.Pasa(400); f.Abajo.Clear(); w.Pasa(50); f.Abajo.Add(Lx(Poner)); w.Pasa(600);
            Si("una diferencia que no se repite no corrige (el soltar y el apretar de un golpe rapido)", w.Subidas(Poner) == 0);
        }

        // ---------------------------------------------------------------- las placas que aparecen y se van
        private static void Placas_()
        {
            Console.WriteLine("== placas");
            Mundo w = new Mundo(); Mundo.Fake f = w.Aparato("/dev/input/event3", true);
            w.Baja(f, Arriba); w.Pasa(50);
            w.Aparatos.Remove(f.A); w.M.QuitaAparato(f.A);
            Si("una placa que se desconecta con una tecla abajo: se suelta (antes: seguia repitiendo)", w.Subidas(Arriba) == 1 && !w.M.Repitiendo && w.M.Apretadas == 0);
            w.Pasa(1500);
            Si("  y no se repite despues de irse", w.Repeticiones(Arriba) == 0);
            // vuelve: una placa nueva con la misma tecla
            Mundo.Fake g = w.Aparato("/dev/input/event3", true);
            w.Baja(g, Arriba); w.Pasa(1000, g, Arriba); w.Sube(g, Arriba);
            Si("  y al volver la placa funciona (pulsacion nueva y repeticion)", w.Bajadas(Arriba) == 2 && w.Repeticiones(Arriba) > 10);
            // si otro aparato aun tiene la tecla, no se suelta
            w = new Mundo(); Mundo.Fake p1 = w.Aparato("/dev/input/event1", true), p2 = w.Aparato("/dev/input/event2", true);
            w.M.EstadoGlobal = delegate (int vk) { return p2.Abajo.Contains(Lx(vk)) ? 1 : 0; };
            w.Baja(p1, LetraA); w.Baja(p2, LetraA);
            w.Aparatos.Remove(p1.A); w.M.QuitaAparato(p1.A);
            Si("una placa se va pero otra aun tiene la misma tecla: no se suelta", w.Subidas(LetraA) == 0);
            // el aparato de prueba que se describe
            Si("el aparato fingido se describe con nombre, id y repeticion", Describe());
        }

        private static bool Describe()
        {
            string d = Path.Combine(Path.GetTempPath(), "rocola-teclas-prueba-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            try
            {
                Directory.CreateDirectory(d);
                string r = Path.Combine(d, "event0");
                File.WriteAllBytes(r, new byte[0]);
                File.WriteAllText(r + ".nombre", "Zero Delay Arcade USB Encoder\n");
                File.WriteAllText(r + ".id", "3 0x0079 0x0006 0x0110\n");
                File.WriteAllText(r + ".estado", "46 28\n");
                File.WriteAllText(r + ".norep", "");
                AparatoTeclas a = AparatoTeclas.Abre(r, true);
                if (a == null) return false;
                byte[] bits = new byte[96];
                bool ok = a.Estado(bits) && AparatoTeclas.Abajo(bits, 46) && AparatoTeclas.Abajo(bits, 28) && !AparatoTeclas.Abajo(bits, 30);
                File.WriteAllText(r + ".sinestado", "");
                ok &= !a.Estado(bits);
                string t = a.Describe();
                a.Flujo.Dispose();
                Console.WriteLine("      " + t);
                return ok && t.Contains("Zero Delay Arcade USB Encoder") && t.Contains("0079:0006") && t.Contains("sin repeticion del nucleo") && !a.TieneRep;
            }
            catch (Exception ex) { Console.WriteLine("      " + ex.Message); return false; }
            finally { try { Directory.Delete(d, true); } catch { } }
        }

        // ---------------------------------------------------------------- la bitacora
        private static void Bitacora_()
        {
            Console.WriteLine("== bitacora");
            // el texto de un pulso de moneda
            PulsoMoneda p = new PulsoMoneda(); p.DuroMs = 48; p.Antes = 3; p.Despues = 7;
            Si("pulso acreditado: «" + p.Linea() + "»", p.Linea() == "moneda: pulso de 48 ms; ACREDITO +4 (creditos 3 -> 7)");
            p = new PulsoMoneda(); p.DuroMs = 20; p.Antes = 3; p.Despues = 3; p.Motivo = "hay una ventana abierta";
            Si("pulso que no acredito: «" + p.Linea() + "»", p.Linea() == "moneda: pulso de 20 ms; NO se acredito (creditos 3 -> 3): hay una ventana abierta");
            // (la 55) el respaldo de la moneda y las repeticiones del nucleo con la moneda abajo
            p = new PulsoMoneda(); p.DuroMs = 55; p.Antes = 3; p.Despues = 7; p.Respaldo = "hay una ventana abierta";
            Si("pulso que sumo el respaldo: «" + p.Linea() + "»", p.Linea() == "moneda: pulso de 55 ms; ACREDITO +4 (creditos 3 -> 7); LA SUMO EL RESPALDO, la rocola no la habia sumado: hay una ventana abierta");
            p = new PulsoMoneda(); p.DuroMs = 900; p.Antes = 3; p.Despues = 7; p.Latidos = 1;
            Si("pulso con una repeticion del nucleo: «" + p.Linea() + "»", p.Linea() == "moneda: pulso de 900 ms; con 1 repeticion(es) del nucleo mientras estaba abajo; ACREDITO +4 (creditos 3 -> 7)");
            // los renglones del nucleo sobre USB
            double s;
            string m = TeclasBitacora.Filtra("6,339,5140900,-;usb 1-2: reset low-speed USB device number 4 using ohci-pci\n SUBSYSTEM=usb\n DEVICE=c189:130\n", out s);
            Si("nucleo: «reset ... USB device» pasa el filtro (a los " + s.ToString("0.0", CultureInfo.InvariantCulture) + " s)", m != null && m.StartsWith("usb 1-2: reset") && Math.Abs(s - 5.1409) < 0.0001);
            Si("nucleo: «hid-generic ... input irq status -71» pasa", TeclasBitacora.Filtra("4,400,6000000,-;usb 1-2: input irq status -71\n", out s) != null);
            Si("nucleo: «usbhid ... hid_io_error» pasa", TeclasBitacora.Filtra("3,401,6100000,-;hid-generic 0003:0079:0006.0001: hid_io_error: something\n", out s) != null);
            Si("nucleo: un renglon que no habla de USB, HID ni input no pasa", TeclasBitacora.Filtra("6,402,6200000,-;EXT4-fs (sda1): mounted filesystem\n", out s) == null);
            // (la 55) el PS/2: la placa de los botones y el monedero del A4
            Si("nucleo: «atkbd ... Spurious ACK» (PS/2) pasa", TeclasBitacora.Filtra("4,403,6300000,-;atkbd serio0: Spurious ACK on isa0060/serio0. Some program might be trying to access hardware directly.\n", out s) != null);
            Si("nucleo: «atkbd ... Unknown key pressed» (PS/2) pasa", TeclasBitacora.Filtra("6,404,6400000,-;atkbd serio0: Unknown key pressed (translated set 2, code 0x7a on isa0060/serio0).\n", out s) != null);
            Si("nucleo: «i8042 ... port» (PS/2) pasa", TeclasBitacora.Filtra("6,405,6500000,-;serio: i8042 KBD port at 0x60,0x64 irq 1\n", out s) != null);
            Si("nucleo: un renglon de datos (con un espacio delante) o vacio no pasa", TeclasBitacora.Filtra(" SUBSYSTEM=usb", out s) == null && TeclasBitacora.Filtra("", out s) == null);
            // el tope por minuto
            List<string> sal = new List<string>(); long t = 0;
            Action<string> antes = TeclasBitacora.Salida; TeclasBitacora.Salida = delegate (string l) { sal.Add(l); }; TeclasBitacora.PonReloj(delegate { return t; });
            try
            {
                for (int i = 0; i < 100; i++) TeclasBitacora.Escribe("nucleo", "renglon " + i);
                Si("tope: 100 renglones del nucleo en un minuto dejan 30 y un aviso (" + sal.Count + ")", sal.Count == 31 && sal[30].Contains("solo se cuenta"));
                t = 61000; TeclasBitacora.Escribe("nucleo", "otro");
                Si("  al minuto siguiente dice cuantos callo (69) y deja pasar", sal.Count == 33 && sal[31].Contains("69 renglones mas") && sal[32] == "otro");
                sal.Clear(); t = 200000;
                for (int i = 0; i < 300; i++) TeclasBitacora.Escribe("moneda", "m" + i);
                Si("  las monedas tienen un tope mayor (240)", sal.Count == 241);
            }
            finally { TeclasBitacora.Salida = antes; TeclasBitacora.PonReloj(null); }
        }
    }
}
