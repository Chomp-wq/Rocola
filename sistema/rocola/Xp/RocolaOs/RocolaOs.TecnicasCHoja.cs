// ROCOLA OS (la 55, TEC): LAS HOJAS DE LAS TECNICAS DEL EQUIPO en Ctrl+F3 -> Bocinas (RocolaOs.UnicaBocinas.cs las abre): «Retraso entre las zonas» (la 9), «Tope
// contra el recorte» (la 10), «Graves que dan las bocinas» (la 11) y «Camino hasta el convertidor» (la 13). Cada una toca su senal por la salida nueva sola
// (RocolaOs.TecnicasCSenal.cs), con la rocola callada y con el volumen del dueno puesto (la del tope, desde la 59, con el volumen en 0); las de la 9 y la 10 leen ademas la grabacion del celular de una memoria
// USB (solo se LEE). Lo que se guarda va en las claves de RocolaOs.TecnicasC.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    // LO QUE LEYO DE LA MEMORIA USB (un hilo de fondo, nice 19)
    internal static class RocolaOsTecnicasLector
    {
        internal static volatile bool Leyendo;
        internal static volatile string Progreso = "", Aviso = "";
        internal static volatile RocolaOsClicsResultado Clics;
        internal static volatile RocolaOsEscaleraResultado Escalera;
        internal static volatile string[] Archivos = new string[0];       // lo que dijo de cada grabacion
        internal const int MaxArchivos = 6;
        internal const long MaxBytes = 120L * 1024 * 1024;

        internal static void Empieza(string que)
        {
            if (Leyendo) return;
            Leyendo = true; Progreso = "Buscando la memoria USB…"; Aviso = ""; Archivos = new string[0];
            if (que == "retardo") Clics = null; else Escalera = null;
            RocolaOs.Hilo("tecnicas-equipo-usb", delegate
            {
                try
                {
                    RocolaOsArchivos.BuscaUsbs();
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                    while (RocolaOsArchivos.BuscandoUsb && sw.Elapsed.TotalSeconds < 60) Thread.Sleep(100);
                    try { Lee(RocolaOsArchivos.Usbs, que); }
                    finally { try { RocolaOsArchivos.Desmonta(); } catch { } }
                }
                catch (Exception ex) { Aviso = "No se pudo leer: " + ex.Message; RocolaOs.Falla("tecnicas_equipo", "leer las grabaciones", ex); }
                finally { Leyendo = false; Progreso = ""; }
            });
        }
        private static void Lee(RocolaOsRaiz[] usbs, string que)
        {
            if (usbs.Length == 0) { Aviso = "No encontré ninguna memoria USB. Conecta la que tiene la grabación del celular y vuelve a tocar el botón."; return; }
            List<KeyValuePair<RocolaOsRaiz, string>> l = new List<KeyValuePair<RocolaOsRaiz, string>>();
            foreach (RocolaOsRaiz r in usbs) RocolaOsBocinasCelular.Busca(r, r.Ruta, 0, l);
            if (l.Count == 0) { Aviso = "En la memoria USB no hay grabaciones (busco WAV, M4A, MP3, OGG, FLAC, 3GP…). Copia la que hiciste con el celular y vuelve a tocar el botón."; return; }
            // las mas nuevas primero
            l.Sort((a, b) => File.GetLastWriteTimeUtc(b.Value).CompareTo(File.GetLastWriteTimeUtc(a.Value)));
            List<string> dichos = new List<string>();
            List<RocolaOsClicsResultado> buenos = new List<RocolaOsClicsResultado>();
            for (int i = 0; i < l.Count && i < MaxArchivos; i++)
            {
                string ruta = l[i].Value, nombre = Path.GetFileName(ruta);
                Progreso = "Leyendo la grabación " + (i + 1) + ": " + nombre;
                long tam = 0; try { tam = new FileInfo(ruta).Length; } catch { }
                string error = null;
                float[] x = tam > MaxBytes ? null : RocolaOsBocinasMide.Lee(ruta, out error);
                if (x == null) { dichos.Add("No sirve: " + nombre + " — no pude leerla."); continue; }
                Progreso = "Midiendo la grabación " + (i + 1) + ": " + nombre;
                if (que == "retardo")
                {
                    RocolaOsClicsResultado r = RocolaOsTecnicasAnalisis.AnalizaClics(x, RocolaOsBocinasMide.Tasa);
                    dichos.Add((r.Ok ? "Sirve: " : "No sirve: ") + nombre + " — " + r.Mensaje);
                    if (r.Ok) buenos.Add(r);
                }
                else
                {
                    RocolaOsEscaleraResultado r = RocolaOsTecnicasAnalisis.AnalizaEscalera(x, RocolaOsBocinasMide.Tasa);
                    dichos.Add((r.Ok ? "Sirve: " : "No sirve: ") + nombre + " — " + r.Mensaje);
                    if (r.Ok && Escalera == null) Escalera = r;   // la mas nueva que sirve
                }
                RocolaOs.Apunta("tecnicas_equipo", "grabacion «" + nombre + "» (" + que + "): " + dichos[dichos.Count - 1]);
                Archivos = dichos.ToArray();
            }
            if (que == "retardo" && buenos.Count > 0)
            {   // lo de varios lugares: el del medio
                buenos.Sort((a, b) => a.DMs.CompareTo(b.DMs));
                Clics = buenos[buenos.Count / 2];
            }
            Archivos = dichos.ToArray();
        }
    }

    public partial class Form1
    {
        // ---------------------------------------------------------------- tocar la senal de la prueba
        private SalidaNuevaPruebaSonido rocolaOsTecPrueba;
        private string rocolaOsTecQue = "";
        private int rocolaOsTecDesde;                                    // cuando empezo (para dejar «¡Ya raspa!» vivo un poco despues de acabar)
        internal const double TecGraciaSeg = 3.0;
        internal bool RocolaOsTecPuedeRaspar()
        {
            SalidaNuevaPruebaSonido p = rocolaOsTecPrueba;
            if (p == null || rocolaOsTecQue != "tope") return false;
            return p.Sonando || (!p.Cortada && unchecked(Environment.TickCount - rocolaOsTecDesde) < (int)((RocolaOsTecnicasSenal.RafagasSegundos + 0.5 + TecGraciaSeg) * 1000));
        }
        internal static volatile string RocolaOsTecDice = "";
        internal bool RocolaOsTecSonando(string que) { SalidaNuevaPruebaSonido p = rocolaOsTecPrueba; return p != null && p.Sonando && rocolaOsTecQue == que; }
        internal string RocolaOsTecToca(string que)
        {
            if (!RocolaOs.Activo) return "Necesita Rocola OS encendido.";
            if (!SalidaNueva.Va || !SalidaNueva.Abierta) return "Necesita la salida nueva abierta.";
            if (nowPlaying != null || videoOn) return "Hay música sonando: la prueba es con la rocola callada.";
            if (SalidaNueva.Exclusiva != null) return "La salida está ocupada con otra prueba: espera a que acabe.";
            ParaPruebaBocinas(); RocolaOsBillar2ParaBandas(); RocolaOsAjustePara();
            float[] y = que == "retardo" ? RocolaOsTecnicasSenal.Clics() : que == "tope" ? RocolaOsTecnicasSenal.Rafagas() : RocolaOsTecnicasSenal.Tonos();
            // (la 59) la del tope suena sin el volumen del dueno, o sea como con el volumen en 0 (arriba del todo): se mide el amplificador, no el volumen puesto
            SalidaNuevaPruebaSonido p = SalidaNueva.EmpiezaPrueba(new RocolaOsTecnicasFuente(y), "tecnica del equipo: " + que, 1f, que != "tope");
            if (p == null) return "No se pudo: la salida está ocupada o cerrada.";
            rocolaOsTecPrueba = p; rocolaOsTecQue = que; RocolaOsTecDice = ""; rocolaOsTecDesde = Environment.TickCount;
            RocolaOs.Apunta("tecnicas_equipo", "prueba «" + que + "» por la salida nueva sola, " + (que == "tope" ? "con el volumen en 0" : "con el volumen del dueño puesto"));
            return "";
        }
        // «¡Ya raspa!»: apunta el escalon que sonaba y para las rafagas (0: todavia no habia escalones)
        internal int RocolaOsTecYaRaspa()
        {
            SalidaNuevaPruebaSonido p = rocolaOsTecPrueba;
            if (!RocolaOsTecPuedeRaspar()) return 0;
            int n = RocolaOsTecnicasSenal.EscalonQueRaspo(p.SegundosOidos);
            if (n > 0)
            {
                RocolaOsTecPara(); rocolaOsTecPrueba = null;
                RocolaOsTecDice = "Apuntado: raspó en el escalón " + n + " (pico " + RocolaOsTecnicasAnalisis.Niveles(n - 1) + " dBFS). Si fue el anterior, baja uno.";
            }
            return n;
        }
        internal void RocolaOsTecPara()
        {
            SalidaNuevaPruebaSonido p = rocolaOsTecPrueba; rocolaOsTecPrueba = null;
            if (p != null && p.Sonando) { p.Para(); RocolaOsTecDice = "Se paró."; }
        }
        // lo que suena ahora (para el renglon de la hoja)
        private string RocolaOsTecEstado(string que)
        {
            SalidaNuevaPruebaSonido p = rocolaOsTecPrueba;
            if (p == null || rocolaOsTecQue != que) return RocolaOsTecDice;
            if (!p.Sonando)
            {
                if (RocolaOsTecPuedeRaspar()) return "Acabó. Si raspó, toca «¡Ya raspa!» ahora.";
                rocolaOsTecPrueba = null; return RocolaOsTecDice = p.Cortada ? "Se cortó porque empezó una canción: repite la prueba." : "Acabó.";
            }
            double o = p.SegundosOidos;
            if (que == "retardo")
            {
                int par = (int)Math.Max(0, (o - RocolaOsTecnicasSenal.ClicInicio) / RocolaOsTecnicasSenal.ClicCada) + 1;
                return o < RocolaOsTecnicasSenal.ClicInicio ? "Empieza en un segundo…" : "Clics: pareja " + Math.Min(par, RocolaOsTecnicasSenal.Parejas) + " de " + RocolaOsTecnicasSenal.Parejas + " (primero por la izquierda, luego por la derecha).";
            }
            if (que == "tope")
            {
                int k; int e = RocolaOsTecnicasSenal.EscaloDe(o, out k);
                if (e < 0) return "Empieza en un momento (suenan dos marcas y luego las ráfagas)…";
                return "Escalón " + (e + 1) + " de " + RocolaOsTecnicasSenal.Escalones + ": pico en " + RocolaOsTecnicasAnalisis.Niveles(e) + " dBFS" + (k == 1 ? " · ráfaga de 80 Hz" : k == 2 ? " · ráfaga de 1 kHz" : " · pausa");
            }
            int t = RocolaOsTecnicasSenal.TonoDe(o);
            return t < 0 ? (o < RocolaOsTecnicasSenal.TonoInicio ? "Empieza en un segundo…" : "Pausa…") : "Tono " + (t + 1) + " de " + RocolaOsTecnicasSenal.TonosHz.Length + ": " + RocolaOsTecnicasSenal.TonosHz[t] + " Hz";
        }

        // ---------------------------------------------------------------- lo que se guarda
        private static void TecPon(string clave, string valor)
        {
            if (RocolaOs.PonAjuste(clave, valor)) { RocolaOs.Apunta("ventana", "Técnicas del equipo: " + clave + "=" + valor); RocolaOsRetardoCanal.Actualiza(); }
        }
        private static void TecPonB(string clave, string valor)
        {
            if (RocolaOs.PonAjuste(clave, valor)) { RocolaOs.Apunta("ventana", "Técnicas del equipo: " + clave + "=" + valor); RocolaOsBillar2.Precalienta(44100); }
        }

        // ---------------------------------------------------------------- la hoja de la tecnica 9
        private UnicaHoja UnicaTecHojaRetardo(UnicaCtx u)
        {
            Form1 f = this;
            Color cNaranja = Color.FromArgb(255, 196, 120), cVerde = Color.FromArgb(120, 230, 165);
            Func<bool> ocupada = () => nowPlaying != null || videoOn || !SalidaNueva.Va || !SalidaNueva.Abierta || RocolaOsTecnicasLector.Leyendo;
            string aviso = "";
            return new UnicaHoja
            {
                Titulo = "Retraso entre las dos zonas",
                AlSalir = ff => ff.RocolaOsTecPara(),
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("MEDIRLO CON EL CELULAR", cNaranja, 0,
                        UnicaFilas.Texto(() => "1. Toca los clics. 2. Grábalos donde se sientan los clientes (WAV o M4A). 3. Pasa la grabación a una memoria USB y léela aquí."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => f.RocolaOsTecSonando("retardo") ? "Parar los clics" : "Tocar los clics (17 s)",
                            () => { if (f.RocolaOsTecSonando("retardo")) f.RocolaOsTecPara(); else aviso = f.RocolaOsTecToca("retardo"); }, () => !f.RocolaOsTecSonando("retardo") && ocupada())),
                        UnicaFilas.Botones(UnicaFilas.Boton("Leer la grabación de la USB", () => RocolaOsTecnicasLector.Empieza("retardo"), ocupada)),
                        UnicaFilas.Texto(() => { string e = f.RocolaOsTecEstado("retardo"); return RocolaOsTecnicasLector.Leyendo ? RocolaOsTecnicasLector.Progreso : e.Length > 0 ? e : aviso; }),
                        UnicaFilas.Texto(() => RocolaOsTecnicasLector.Aviso.Length > 0 ? RocolaOsTecnicasLector.Aviso : TecTextoClics())),
                    UnicaTarjeta.Nueva("EL RETRASO", cVerde, 1,
                        UnicaFilas.Interruptor("Usar el retraso", "Solo con el Modo billar. Vale al momento.", () => RocolaOs.AjusteSiNo(RocolaOsTecnicasC.KRetardo), v => TecPon(RocolaOsTecnicasC.KRetardo, v ? "1" : "0"),
                            fabrica: false, clave: RocolaOsTecnicasC.KRetardo),
                        UnicaFilas.Eleccion("Canal que se retrasa", "El de la zona más cercana.", new[] { "Izquierdo", "Derecho" }, () => RocolaOsTecnicasC.RetardoCanal,
                            i => TecPon(RocolaOsTecnicasC.KRetardoCanal, i.ToString(CultureInfo.InvariantCulture)), fabrica: 0, clave: RocolaOsTecnicasC.KRetardoCanal),
                        UnicaFilas.Deslizador("Retraso", "De 0 a 40 ms, de medio en medio.", 0, RocolaOsTecnicasC.RetardoMaxMedios, () => RocolaOsTecnicasC.RetardoMedios,
                            v => TecPon(RocolaOsTecnicasC.KRetardoMs, v.ToString(CultureInfo.InvariantCulture)), RocolaOsTecnicasC.RetardoTexto, fabrica: 0, clave: RocolaOsTecnicasC.KRetardoMs),
                        UnicaFilas.Botones(UnicaFilas.Boton("Poner el retraso propuesto", () =>
                        {
                            RocolaOsClicsResultado r = RocolaOsTecnicasLector.Clics; if (r == null || !r.Ok) return;
                            TecPon(RocolaOsTecnicasC.KRetardoCanal, r.Canal.ToString(CultureInfo.InvariantCulture));
                            TecPon(RocolaOsTecnicasC.KRetardoMs, r.Medios.ToString(CultureInfo.InvariantCulture));
                            TecPon(RocolaOsTecnicasC.KRetardo, r.Medios > 0 ? "1" : "0");
                        }, () => RocolaOsTecnicasLector.Clics == null || !RocolaOsTecnicasLector.Clics.Ok)),
                        UnicaFilas.Texto(() => Form1.localAuto ? "Sin la grabación, mueve el deslizador a mano y escucha donde se sienta la gente." : "Solo actúa con el Modo billar encendido (Ctrl+F3 → Billar).", () => Form1.localAuto ? UnicaLuz.Ninguna : UnicaLuz.Aviso)),
                },
            };
        }
        private static string TecTextoClics()
        {
            RocolaOsClicsResultado r = RocolaOsTecnicasLector.Clics;
            string[] a = RocolaOsTecnicasLector.Archivos;
            if (r != null) return r.Mensaje + (a.Length > 1 ? " (de " + a.Length + " grabaciones)" : "");
            return a.Length > 0 ? a[a.Length - 1] : "Aún sin grabación leída.";
        }

        // ---------------------------------------------------------------- la hoja de la tecnica 10
        private UnicaHoja UnicaTecHojaTope(UnicaCtx u)
        {
            Form1 f = this;
            Color cNaranja = Color.FromArgb(255, 196, 120), cVerde = Color.FromArgb(120, 230, 165);
            Func<bool> ocupada = () => nowPlaying != null || videoOn || !SalidaNueva.Va || !SalidaNueva.Abierta || RocolaOsTecnicasLector.Leyendo;
            string aviso = ""; int malDesde = 0;
            Func<int> tope = delegate
            {
                RocolaOsEscaleraResultado r = RocolaOsTecnicasLector.Escalera;
                int e = malDesde > 0 ? malDesde - 1 : (r != null && r.Ok && r.Primero >= 0 ? r.Primero : -1);
                if (e < 0) return 0;   // (la 55, telefono-tecnicas) 0 = sin tope que proponer: los topes van de -20 a -1 dBFS (antes -1, que nunca se distinguia de un tope y dejaba «Usar este tope» siempre en gris)
                int t = Math.Max(RocolaOsTecnicasC.TopeMin, Math.Min(RocolaOsTecnicasC.TopeMax, (int)RocolaOsTecnicasSenal.NivelDelEscalon(e) - 1));   // el ultimo escalon limpio
                // (la 59) un tope muy bajo no se acepta solo por la grabacion (la ganancia automatica de un celular dio -14 falso): hace falta que lo oiga el dueno
                return malDesde == 0 && t < RocolaOsTecnicasC.TopeSoloGrabacion ? 0 : t;
            };
            return new UnicaHoja
            {
                Titulo = "Tope contra el recorte del amplificador",
                AlSalir = ff => ff.RocolaOsTecPara(),
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("LA PRUEBA", cNaranja, 0,
                        UnicaFilas.Texto(() => "Primero «Ajustar el amplificador» (la otra hoja); si ya lo ajustaste, no muevas las perillas. Suenan ráfagas que suben 1 dB por escalón, con el volumen en 0 (arriba del todo). En cuanto raspe o prenda la luz de recorte, toca «¡Ya raspa!»."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => f.RocolaOsTecSonando("tope") ? "Parar las ráfagas" : "Tocar las ráfagas (40 s)",
                            () => { if (f.RocolaOsTecSonando("tope")) f.RocolaOsTecPara(); else aviso = f.RocolaOsTecToca("tope"); }, () => !f.RocolaOsTecSonando("tope") && ocupada()),
                            UnicaFilas.Boton("¡Ya raspa!", () => { int n = f.RocolaOsTecYaRaspa(); if (n > 0) malDesde = n; }, () => !f.RocolaOsTecPuedeRaspar())),
                        UnicaFilas.Texto(() => { string e = f.RocolaOsTecEstado("tope"); return RocolaOsTecnicasLector.Leyendo ? RocolaOsTecnicasLector.Progreso : e.Length > 0 ? e : aviso; }),
                        UnicaFilas.Botones(UnicaFilas.Boton("Leer la grabación de la USB (opcional)", () => RocolaOsTecnicasLector.Empieza("tope"), ocupada)),
                        UnicaFilas.Texto(() => RocolaOsTecnicasLector.Aviso.Length > 0 ? RocolaOsTecnicasLector.Aviso : RocolaOsTecnicasLector.Escalera != null ? RocolaOsTecnicasLector.Escalera.Mensaje
                            : RocolaOsTecnicasLector.Archivos.Length > 0 ? RocolaOsTecnicasLector.Archivos[RocolaOsTecnicasLector.Archivos.Length - 1] : "El celular es opcional: la prueba de oído basta.")),
                    UnicaTarjeta.Nueva("EL TOPE", cVerde, 1,
                        UnicaFilas.Deslizador("Primer escalón que sonó mal", "0 = ninguno. «¡Ya raspa!» lo pone solo.", 0, RocolaOsTecnicasSenal.Escalones, () => malDesde,
                            v => malDesde = v, v => v == 0 ? "ninguno" : "el " + v, fabrica: 0, noDeFabrica: true),
                        UnicaFilas.Texto(() => { int t = tope(); return t == 0 ? "Sin escalón que hayas oído mal no hay tope que proponer (la grabación sola no baja de " + RocolaOsTechoNivel.Menos(RocolaOsTecnicasC.TopeSoloGrabacion) + " dBFS)." : "Tope propuesto: " + RocolaOsTechoNivel.Menos(t) + " dBFS. " + f.RocolaOsTecDiceNivel(t); }),
                        UnicaFilas.Botones(UnicaFilas.Boton("Usar este tope", () => f.RocolaOsTecPonTope(tope()), () => tope() == 0)),
                        UnicaFilas.Interruptor("Usar el tope", "Vale desde la siguiente canción. Al apagarlo vuelve el nivel de antes.", () => RocolaOs.AjusteSiNo(RocolaOsTecnicasC.KTope), v => { TecPon(RocolaOsTecnicasC.KTope, v ? "1" : "0"); RocolaOsTecnicasC.DevuelveNivel(); },
                            fabrica: false, clave: RocolaOsTecnicasC.KTope),
                        UnicaFilas.Texto(() => RocolaOsTecnicasC.Tope ? "Ahora los picos no pasan de " + RocolaOsTechoNivel.Menos((int)RocolaOsCadenasNuevas.C) + " dBFS (el tope y el techo de la hoja, el menor)." + TecNivelBajado() : "Apagado: el techo es el de la hoja Bocinas (" + RocolaOsTechoNivel.Menos((int)RocolaOsCadenasNuevas.CBase) + " dBFS).")),
                },
            };
        }
        private static string TecNivelBajado()
        {
            int antes, puesto;
            return RocolaOsTecnicasC.NivelBajado(out antes, out puesto) ? " El nivel bajó de " + RocolaOsTechoNivel.Menos(antes) + " a " + RocolaOsTechoNivel.Menos(puesto) + "." : "";
        }
        // EL NIVEL QUE QUEDARIA CON EL TOPE c: como el techo, el nivel va con el (RocolaOs.SalidaNuevaTecho.cs: T = C - PLR95, como mucho -18). Nunca queda
        // mas alto que el de antes de que el tope lo bajara. La cuenta recorre lo medido: se guarda la ultima (la hoja la pide en cada cuadro)
        private string rocolaOsTecNivelClave = ""; private int rocolaOsTecNivelUlt;
        private int RocolaOsTecNivelCon(int c, out int deAntes)
        {
            int ahora = (int)RocolaOsCadenasNuevas.T, antes, puesto;
            deAntes = RocolaOsTecnicasC.NivelBajado(out antes, out puesto) ? antes : ahora;
            char cadena = localAuto ? 'B' : 'A';
            string clave = c + "|" + cadena + "|" + deAntes + "|" + RocolaOsCadenasNuevas.CBase + "|" + RocolaOsMedidaTabla.Cuantas + "|" + RocolaOsGolpesCuenta(cadena);
            if (clave != rocolaOsTecNivelClave)
            {
                double efectivo = Math.Min(c, RocolaOsCadenasNuevas.CBase);
                RocolaOsTechoNivel.Cuenta k = RocolaOsTechoNivel.Calcula(RocolaOsTechoLp(cadena), deAntes, efectivo, cadena, RocolaOsGolpesCuenta(cadena));
                rocolaOsTecNivelUlt = Math.Min(deAntes, RocolaOsTechoNivel.Propone(k)); rocolaOsTecNivelClave = clave;
            }
            return rocolaOsTecNivelUlt;
        }
        internal string RocolaOsTecDiceNivel(int c)
        {
            int deAntes, ahora = (int)RocolaOsCadenasNuevas.T, t = RocolaOsTecNivelCon(c, out deAntes);
            if (t == ahora) return "El nivel de las canciones no cambia.";
            return "El nivel pasa de " + RocolaOsTechoNivel.Menos(ahora) + " a " + RocolaOsTechoNivel.Menos(t) + ": " + Math.Abs(t - ahora) + " dB más " + (t < ahora ? "bajo" : "alto") + " en todas las canciones.";
        }
        // guarda el tope, lo enciende y mueve el nivel con el (apunta el de antes para devolverlo al apagar)
        internal string RocolaOsTecPonTope(int c)
        {
            if (c < RocolaOsTecnicasC.TopeMin || c > RocolaOsTecnicasC.TopeMax) return "";
            int deAntes, ahora = (int)RocolaOsCadenasNuevas.T, t = RocolaOsTecNivelCon(c, out deAntes);
            string dice = t == ahora ? "igual" : "de " + ahora + " a " + t;
            bool bien = RocolaOs.PonAjuste(RocolaOsTecnicasC.KTopeDb, c.ToString(CultureInfo.InvariantCulture))
                && (t == ahora || RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, t.ToString(CultureInfo.InvariantCulture)))
                && RocolaOs.PonAjuste(RocolaOsTecnicasC.KNivelAntes, t < deAntes ? deAntes + "," + t : "")
                && RocolaOs.PonAjuste(RocolaOsTecnicasC.KTope, "1");
            RocolaOsCadenasNuevas.Apunta("tope contra el recorte del amplificador: " + c + " dBFS (nivel_lufs " + (bien ? dice : "sin guardar") + ")");
            return bien ? "Tope " + c + " dBFS" : "No se pudo guardar";
        }

        // ---------------------------------------------------------------- la hoja de la tecnica 11
        private static readonly string[] TecDesde = { "?", "80 Hz", "100 Hz", "125 Hz", "ninguno" };
        private UnicaHoja UnicaTecHojaGraves(UnicaCtx u)
        {
            Form1 f = this;
            Color cNaranja = Color.FromArgb(255, 196, 120), cVerde = Color.FromArgb(120, 230, 165);
            Func<bool> ocupada = () => nowPlaying != null || videoOn || !SalidaNueva.Va || !SalidaNueva.Abierta;
            string aviso = ""; int desde = 0;
            return new UnicaHoja
            {
                Titulo = "Qué graves dan las bocinas",
                AlSalir = ff => ff.RocolaOsTecPara(),
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("LA PRUEBA DE GRAVES", cNaranja, 0,
                        UnicaFilas.Texto(() => "Suenan 3 tonos graves, uno por uno y al mismo nivel, con el volumen puesto y el amplificador ya ajustado. Escucha desde cuál hacia abajo suenan rasposos o ya no suenan. Si un tono retumba, no cuenta como bueno."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => f.RocolaOsTecSonando("graves") ? "Parar los tonos" : "Tocar los tonos (13 s)",
                            () => { if (f.RocolaOsTecSonando("graves")) f.RocolaOsTecPara(); else aviso = f.RocolaOsTecToca("graves"); }, () => !f.RocolaOsTecSonando("graves") && ocupada())),
                        UnicaFilas.Texto(() => { string e = f.RocolaOsTecEstado("graves"); return e.Length > 0 ? e : aviso; }),
                        UnicaFilas.Texto(() => "El micrófono del celular no mide bien por debajo de 100 Hz: aquí manda el oído."),
                        UnicaFilas.Texto(() => { float n = NocheCorteHz(); int pa = (int)RocolaOsBillar2.ParamsDeAjustes().PasoAltoHz; return n > 0 && n <= pa ? "El corte de noche (" + (int)n + " Hz) queda dentro del paso alto: de noche no cambia nada más ahí." : "El corte de noche es " + (int)n + " Hz."; })),
                    UnicaTarjeta.Nueva("EL CORTE", cVerde, 1,
                        UnicaFilas.Deslizador("Buenos desde", "El tono más grave que suena limpio y se oye.", 0, 4, () => desde, v => desde = v, v => TecDesde[Math.Max(0, Math.Min(4, v))], fabrica: 0, noDeFabrica: true),
                        UnicaFilas.Texto(() => { int h = RocolaOsTecnicasSenal.PasoAltoDeTono(desde); return h == 0 ? "Elige el tono y se propone el paso alto." : "Paso alto propuesto: " + h + " Hz."; }),
                        UnicaFilas.Botones(UnicaFilas.Boton("Usar este paso alto", () =>
                        {
                            int h = RocolaOsTecnicasSenal.PasoAltoDeTono(desde); if (h <= 0) return;
                            TecPonB(RocolaOsTecnicasC.KPasoAltoHz, h.ToString(CultureInfo.InvariantCulture)); TecPonB(RocolaOsTecnicasC.KPasoAlto, "1");
                        }, () => RocolaOsTecnicasSenal.PasoAltoDeTono(desde) <= 0)),
                        UnicaFilas.Interruptor("Usar este paso alto", "Hoy 80 Hz. Vale desde la siguiente canción.", () => RocolaOs.AjusteSiNo(RocolaOsTecnicasC.KPasoAlto), v => TecPonB(RocolaOsTecnicasC.KPasoAlto, v ? "1" : "0"),
                            fabrica: false, clave: RocolaOsTecnicasC.KPasoAlto),
                        UnicaFilas.Deslizador("Paso alto medido", "Donde dejan de sonar bien.", (int)RocolaOsBillar2Curva.PasoAltoMin, (int)RocolaOsBillar2Curva.PasoAltoMax, () => RocolaOsTecnicasC.PasoAltoHz,
                            v => TecPonB(RocolaOsTecnicasC.KPasoAltoHz, v.ToString(CultureInfo.InvariantCulture)), v => v + " Hz", fabrica: 80, clave: RocolaOsTecnicasC.KPasoAltoHz, paso: 5,
                            motivo: () => RocolaOsTecnicasC.PasoAltoOn ? null : "Primero enciende «Usar este paso alto»."),
                        // (barrido 70) del 1 al 5 no hay recorte: subiendo desde «sin» salta al 6 (con las flechas no se podia pasar) y bajando del 6 queda en «sin»
                        UnicaFilas.Deslizador("Recorte suave de agudos", "Nunca sube nada. Hasta la izquierda, sin recorte.", 0, 16, () => { int n; return int.TryParse(RocolaOs.Ajuste(RocolaOsTecnicasC.KRecorteHz), NumberStyles.None, CultureInfo.InvariantCulture, out n) ? n / 1000 : 0; },
                            v => TecPonB(RocolaOsTecnicasC.KRecorteHz, v >= 6 ? (v * 1000).ToString(CultureInfo.InvariantCulture) : v > 0 && RocolaOs.Ajuste(RocolaOsTecnicasC.KRecorteHz) == "0" ? "6000" : "0"), v => v < 6 ? "sin" : v + " kHz", fabrica: 0, clave: RocolaOsTecnicasC.KRecorteHz,
                            motivo: () => RocolaOsTecnicasC.PasoAltoOn ? null : "Primero enciende «Usar este paso alto»."),
                        UnicaFilas.Texto(() => "Cambiar esto vuelve a medir la biblioteca una vez con la B; mientras, suena con lo estimado.")),
                },
            };
        }

        // ---------------------------------------------------------------- la hoja de la tecnica 13
        private UnicaHoja UnicaTecHojaCamino(UnicaCtx u)
        {
            Color cAzul = Color.FromArgb(120, 190, 255), cNaranja = Color.FromArgb(255, 196, 120);
            List<UnicaFila> det = new List<UnicaFila>();
            for (int i = 0; i < 6; i++) { int k = i; det.Add(UnicaFilas.ConCondicion(UnicaFilas.Texto(() => { List<string> d = RocolaOsTecnicasCamino.Ahora().Detalle; return k < d.Count ? d[k] : ""; }, () => { List<string> d = RocolaOsTecnicasCamino.Ahora().Detalle; return k < d.Count && d[k].StartsWith("OJO", StringComparison.Ordinal) ? UnicaLuz.Aviso : UnicaLuz.Ninguna; }),
                () => { List<string> d = RocolaOsTecnicasCamino.Ahora().Detalle; return k >= d.Count; })); }
            List<UnicaFila> guia = new List<UnicaFila>();
            foreach (string g in RocolaOsTecnicasCamino.Guia) { string gg = g; guia.Add(UnicaFilas.Texto(() => gg)); }
            return new UnicaHoja
            {
                Titulo = "Camino hasta el convertidor",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("LO QUE LLEGA AL CONVERTIDOR", cAzul, 0, det.ToArray()),
                    UnicaTarjeta.Nueva("LAS PERILLAS", cNaranja, 1, guia.ToArray()),
                },
            };
        }
    }
}
