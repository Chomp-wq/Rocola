// EL CIELO VIVO DE ROCOLA OS: EL NUCLEO (decision del dueno del 20-11-2026, «El cielo de la rocola, otra vez vivo»: «haz todo!»; plan en
// PLAN_CIELO_VIVO.md; como se usa: FASE11_cielo-nucleo.md). Solo Rocola OS (ROCOLA_OS), solo la tarjeta grafica, encima del cielo de XP.
//
// CUATRO FUNCIONES DEL ANDAMIO, cada una con TODAS sus claves de rocola_os.txt (§2; los grupos de despues solo las leen):
//   cielo    (dia y noche y lo comun)  cielo_sol DN1, sol DN2, luna_camino DN3 (0 = A, la de XP), estrellas_anochecer DN4, horizonte_hora DN5,
//                                      nubes DN6, ciudad_bar (0 automatica por internet; 1 a 41, una de RocolaOsCiudades)
//   fiestas                            aurora_fiesta FI1, horizonte_fiesta FI2, fugaz_fiesta FI3, fuegos FI4, escaparate_fiesta FI5, fechas_propias FI6
//   clima    (su clave es CL1)         lluvia CL2, tormenta CL3, neblina CL4, clima_escaparate CL5
//   vidrio                             vidrio_ficha VI1, vidrio_franja VI2, vidrio_pastillas VI3, vidrio_lista VI4, vidrio_luz VI5, vidrio_buscador VI6
// De fabrica todo encendido salvo ciudad_bar (0) y, en un equipo con menos de 4 nucleos (el A4), VI1, VI2, VI4 y VI6 (las de vidrio que
// desenfocan; con 4 o mas, el A10, tambien encendidas: EquipoHolgado; (30-11-2026, A10) y luna_camino ya va encendida en todos). Una funcion
// apagada (cielo=0...) apaga todo lo suyo. Las claves de las ideas cambian en vivo (el latido las vuelve a mirar cada segundo).
//
// EL ESTADO (§3), sin dibujo: la hora del cielo (la real, ROCOLA_CIELO_FECHA o «Ver como se veria»), el lugar (ciudad_bar, ROCOLA_CIUDAD o el de
// internet), el sol y la luna, la fase del dia (pesos de las paletas de §5, sin saltos), el clima (RocolaOs.CieloClima.cs), el calendario
// (RocolaOs.CieloFiestas.cs) y los interruptores, en UNA FOTO INMUTABLE (RocolaOsCieloFoto) que el latido (1 s, en la pantalla) cambia entera;
// el cuadro (gancho g120, en la pantalla) solo interpola lo de la foto anterior a la nueva en 1 s y lleva la calma (regla 5) y la escena: sin
// cerrojos, sin red ni disco y sin memoria nueva por cuadro.
//
// SIN ROCOLA_OS (o con las cuatro funciones apagadas) no se registra nada que trabaje: ni hilo, ni latido, ni archivos, y cada gancho del cielo
// devuelve lo de XP (RocolaOs.CieloEnchufes.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    // LA FOTO DEL CIELO: lo que el latido calcula cada segundo (inmutable: el que la lee no necesita cerrojo; una nueva cada latido)
    internal sealed class RocolaOsCieloFoto
    {
        internal int Version;                 // sube con cada foto
        internal DateTime Local;              // la hora del cielo (local del sistema: la del bar)
        internal DateTime Utc;
        internal bool LunaReal;               // luna_real: la luna de verdad (RocolaOs.CieloLunaReal.cs)
        internal RocolaOsLunaEsp Esp;         // las lunas especiales (RocolaOs.CieloLunasEspeciales.cs): null si no van
        internal bool VerComo;                // «Ver como se veria» puesto (hora, fecha o clima forzados 30 s)
        internal bool Salto;                  // esta foto salta (empieza o acaba «Ver como se veria»): el cuadro la funde en 1,5 s y no en 1 s
        internal double Lat, Lon; internal string Lugar = ""; internal int Ciudad;   // Ciudad: ciudad_bar (0 automatica)
        internal bool LugarSabido = true;     // false: automatico y sin respuesta (el sol usa la Ciudad de Mexico y NO hay clima)
        internal double SolAlt, SolAz;        // grados (la altura del centro, sin refraccion)
        internal bool SolSube;                // por la manana (la altura crece)
        internal double LunaAlt, LunaAz, LunaFase, LunaLuz;   // fase 0 nueva, 0,5 llena; luz 0 a 1 (lo iluminado)
        internal readonly float[] Pesos = new float[RocolaOsCieloDia.Fases];   // el peso de cada paleta de §5 (suman 1; [0] la noche de XP)
        internal string Fase = "noche";       // la de mas peso (para la bitacora y vivo.txt)
        internal float Noche;                 // = Pesos[0]: 1 = la noche de XP exacta
        internal float Estrellas = 1f, Nebulosa = 1f, Velo;   // §5, ya mezclados por los pesos (con la noche: 1, 1 y 0)
        internal uint Raya;                   // el color de la raya del horizonte de las fases de dia (RGB; sin la noche: esa es la de XP)
        internal RocolaOsClima Clima = RocolaOsClima.Despejado0;   // el clima que vale ahora (despejado si no se sabe o ya caduco)
        internal bool ClimaSabido;            // si hay un clima de verdad (vigente, o forzado)
        internal RocolaOsCieloMuestra Real = RocolaOsCieloMuestra.SinSaber;   // (la 59) lo que hay en el cielo, en valores continuos (RocolaOs.CieloReal.cs)
        internal bool ClimaReal;              // (la 59) la clave clima_real: los pintores usan RocolaOsCieloReal en vez de los nueve tipos
        internal bool NubesVolumen;           // (la 59) la clave nubes_volumen: las nubes con volumen (RocolaOs.CieloNubesVolumen.cs)
        internal RocolaOsCalendarioHoy Hoy = RocolaOsCalendarioHoy.Nada;
        // LAS IDEAS, ya miradas (su funcion encendida y su clave): lo que lee cada grupo para saber si pinta
        internal bool DN1, DN2, DN3B, DN4, DN5, DN6, FI1, FI2, FI3, FI4, FI5, FI6, CL1, CL2, CL3, CL4, CL5, VI1, VI2, VI3, VI4, VI5, VI6;
        internal bool Colores, AstroLuz, SolNuevo, LunaNueva;   // (la 59) cielo_colores, astro_luz, sol_nuevo, luna_nueva (RocolaOs.CieloColores59.cs)
        internal bool Nebulosas = true;       // false: con el cielo vivo, las nebulosas de XP no se dibujan (clave nebulosas=0; gancho g320)
        internal bool FechasNuevas;           // (la 60) la clave fechas_nuevas: los adornos nuevos de cada fecha en vez de FI2 y del ambiente de FI5 y FI6
        internal bool FiestaComoNoche;        // (la 55, DD) fiesta_dia=1: lo de las fiestas en la zona de la aurora y del horizonte va de dia como de noche (RocolaOs.FiestaDia.cs)
        internal bool Cielo, Fiestas, ClimaVa, Vidrio;   // las cuatro funciones
    }

    // LA ESCENA DE ESTE CUADRO (la pone el gancho g120 al empezar cada cuadro de la tarjeta, antes del cielo; solo en la pantalla)
    internal struct RocolaOsCieloEscena
    {
        internal int Ancho, Alto;
        internal float Horizonte;      // la raya del horizonte de XP (y en pixeles: donde para la aurora; sube con el reposo)
        internal float EstadoArriba;   // donde empieza la franja de abajo (StatusTopY)
        internal int Modo;             // el de XP (SetScene): 0 nada, 1 la pared, 2 el buscador, 3 el disco abierto, 4 la atraccion (el escaparate)
        internal bool Pared;           // la rejilla de portadas a la vista (ShowAlbum)
        internal float Reposo;         // el reposo con musica (el estado extendido «AHORA SUENA»): 0 a 1
        internal double Ms, Dt;        // el reloj fino de la tarjeta (ms) y lo que paso desde el cuadro anterior (s, acotado a 0,25)
        internal float Calma;          // regla 5: 1 normal; 0,35 mientras alguien elige (baja en 0,4 s, vuelve en 3 s)
        internal bool Eligiendo;       // alguien elige ahora (un boton hace menos de 15 s, o el buscador, la ayuda, la estrella o Ctrl+F3)
    }

    internal static partial class RocolaOsCielo
    {
        internal const string Funcion = "cielo", FuncionFiestas = "fiestas", FuncionClima = "clima", FuncionVidrio = "vidrio";

        // (30-11-2026, A10) UN SOLO SITIO para «el equipo va holgado»: 4 nucleos o mas (el A10-7870K; el A4 tiene 2). Decide lo de fabrica de las cuatro
        // piezas de vidrio que desenfocan. Se lee una vez; ROCOLA_EQUIPO_HOLGADO=0|1 la fija para las pruebas.
        private static bool? equipoHolgado;
        internal static bool EquipoHolgado
        {
            get
            {
                if (!equipoHolgado.HasValue)
                {
                    string e = (Environment.GetEnvironmentVariable("ROCOLA_EQUIPO_HOLGADO") ?? "").Trim();
                    equipoHolgado = e == "1" ? true : e == "0" ? false : Environment.ProcessorCount >= 4;
                }
                return equipoHolgado.Value;
            }
        }
        private static readonly string[] ClavesDeVidrioQueDesenfocan = { "vidrio_ficha", "vidrio_franja", "vidrio_lista", "vidrio_buscador" };
        // (30-11-2026, A10) «enciende el vidrio y la luna»: UNA vez (la marca vidrio_luna_encendidos) se quita el renglon en 0 de luna_camino y, con
        // el equipo holgado, los de las cuatro de vidrio; despues manda el dueno. Con el equipo corto la marca se pone igual (las de vidrio ya
        // valdran por lo de fabrica si llega el A10, salvo que el dueno las apague a mano).
        internal static void EnciendeVidrioYLunaUnaVez()
        {
            if (!RocolaOs.Activo || RocolaOs.AjusteSiNo("vidrio_luna_encendidos")) return;
            try
            {
                List<string> hechas = new List<string>();
                if (RocolaOs.AjusteCambiado("luna_camino") && !RocolaOs.AjusteSiNo("luna_camino")) { RocolaOs.PonAjuste("luna_camino", ""); hechas.Add("luna_camino"); }
                if (EquipoHolgado)
                    foreach (string k in ClavesDeVidrioQueDesenfocan)
                        if (RocolaOs.AjusteCambiado(k) && !RocolaOs.AjusteSiNo(k)) { RocolaOs.PonAjuste(k, ""); hechas.Add(k); }
                RocolaOs.PonAjuste("vidrio_luna_encendidos", "1");
                RocolaOs.Apunta("cielo", "se encendieron una vez la luna en su camino y el vidrio (equipo " + (EquipoHolgado ? "holgado" : "corto, solo la luna")
                    + "): " + (hechas.Count == 0 ? "ninguno estaba apagado a mano" : string.Join(", ", hechas.ToArray())));
            }
            catch (Exception ex) { RocolaOs.Apunta("cielo", "no se pudo encender la luna y el vidrio una vez: " + ex.Message); }
        }

        // ---------- el registro (sin trabajo: corre antes del Main de XP) ----------
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "el cielo vivo: dia y noche por la hora del sol de la ciudad del bar (DN1-DN6) y lo comun del cielo",
                DeFabrica = true,   // (27-11-2026, version del cielo: encendido de fabrica, decision del 20-11-2026)
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.SiNo("cielo_sol", true, true, "DN1: el cielo de XP sigue al sol (alba, amanecer, manana, mediodia, tarde dorada, atardecer, anochecer)"),
                    RocolaOsClave.SiNo("sol", true, true, "DN2: el sol cruza el cielo, siempre detras de todo"),
                    RocolaOsClave.SiNo("luna_camino", true, true, "DN3: la luna en su camino real (1, de fabrica desde el 30-11-2026) o en su sitio de XP con su fase real (0)"),
                    RocolaOsClave.SiNo("cielo_colores", true, true, "el cielo de cada hora con los colores de la maqueta y el aire de afuera (0: los de antes)"),
                    RocolaOsClave.SiNo("astro_luz", true, true, "el resplandor ancho del sol, del atardecer y de la luna en el color del cielo"),
                    RocolaOsClave.SiNo("sol_nuevo", true, true, "el sol nuevo: disco suave con un resplandor chico (0: el de antes)"),
                    RocolaOsClave.SiNo("luna_nueva", true, true, "la luna nueva: mas grande, con mas contraste y crateres marcados (0: la de antes)"),
                    RocolaOsClave.SiNo("luna_real", true, true, "la luna de verdad: el mapa real de la luna (NASA) con relieve y sin disco oscuro (1, de fabrica desde el 1-12-2026) o la luna de XP (0)"),
                    RocolaOsClave.SiNo("lunas_especiales", true, true, "las lunas especiales (con luna_real): luna de sangre y eclipses en sus fechas, superluna y luna dorada"),
                    RocolaOsClave.Entero("luna_sangre_rojo", 70, 0, 100, true, "cuanto se tine el cielo de rojo en una luna de sangre (0 a 100; 70 de fabrica)"),
                    RocolaOsClave.SiNo("estrellas_anochecer", true, true, "DN4: las estrellas se encienden de una en una al anochecer"),
                    RocolaOsClave.SiNo("horizonte_hora", true, true, "DN5: la raya del horizonte con la luz de la hora"),
                    RocolaOsClave.SiNo("nubes", true, true, "DN6: nubes pintadas con la luz del sol o de la luna"),
                    RocolaOsClave.SiNo("nubes_volumen", true, true, "Nubes con volumen y sombra, cielo cerrado de verdad y relampago dentro de la nube (0: las de la 58)"),
                    RocolaOsClave.SiNo("nebulosas", false, true, "las nebulosas del cielo de XP (apagadas de fabrica con el cielo vivo: decision del dueno del 27-11-2026; 1 las vuelve a poner)"),
                    RocolaOsClave.SiNo("nebulosas_musica", true, true, "las nebulosas nuevas de la noche (una franja y nubes de gas) que toman el color y la fuerza de la cancion; con ellas las de XP no se dibujan (1-12-2026)"),
                    RocolaOsClave.Entero("nebulosas_reaccion", 2, 0, 2, true, "cuanto reaccionan a la musica: 0 suave, 1 media, 2 fuerte"),
                    RocolaOsClave.Entero("nebulosas_fuerza", 100, 40, 160, true, "la fuerza de las nebulosas nuevas, en % (40 a 160)"),
                    RocolaOsClave.Texto("bar_lat", "", v => RocolaOsMetar.Coordenada(v, 90, out _) || v.Length == 0, true, "la latitud exacta del bar (con bar_lon manda sobre la ciudad y la de internet); vacia: no hay"),
                    RocolaOsClave.Texto("bar_lon", "", v => RocolaOsMetar.Coordenada(v, 180, out _) || v.Length == 0, true, "la longitud exacta del bar (con bar_lat)"),
                    RocolaOsClave.Entero("ciudad_bar", 0, 0, RocolaOsCiudades.Maxima, true, "la ciudad del bar: 0 automatica por internet (una vez por semana), o una de la lista (1 a 41)"),
                },
                Arranca = f => Arranca(f),
                Latido = f => Late(f),
                Vivo = (f, sb) => Vivo(sb),
                AlCerrar = (f, razon) => GuardaReloj(),
                ParaAlCerrar = razon => ParaHilo(),
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = FuncionFiestas,
                Que = "las fiestas en el cielo (FI1-FI6), sin internet",
                DeFabrica = true,   // (27-11-2026, version del cielo: encendido de fabrica, decision del 20-11-2026)
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.SiNo("aurora_fiesta", true, true, "FI1: la aurora de XP con los colores de la fecha"),
                    RocolaOsClave.SiNo("horizonte_fiesta", true, true, "FI2: una fila baja de adornos sobre la raya del horizonte"),
                    RocolaOsClave.SiNo("fugaz_fiesta", true, true, "FI3: la fugaz dorada de XP con la estela de la fecha"),
                    RocolaOsClave.SiNo("fuegos", true, true, "FI4: fuegos artificiales en el Grito y en Ano Nuevo"),
                    RocolaOsClave.SiNo("escaparate_fiesta", true, true, "FI5: papel picado, lo que flota de cada fiesta y el mensaje de la fecha (escaparate y reposo; la pared, mas tenue)"),
                    RocolaOsClave.SiNo("fechas_propias", true, true, "FI6: tus fechas (cumpleanos y aniversarios de rocola_fechas.txt)"),
                    RocolaOsClave.SiNo("fechas_nuevas", true, true, "los adornos nuevos de cada fecha (0: los de la 59)"),
                    RocolaOsClave.SiNo(RocolaOsFiestaDia.Clave, true, true, RocolaOsFiestaDia.Que),
                },
                Arranca = f => Arranca(f),
                Latido = f => Late(f),
                AlCerrar = (f, razon) => GuardaReloj(),
                ParaAlCerrar = razon => ParaHilo(),
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = FuncionClima,
                Que = "CL1: las nubes de afuera (Open-Meteo cada 15 min, gratis y sin llave) y lo demas del clima (CL2-CL5)",
                DeFabrica = true,   // (27-11-2026, version del cielo: encendido de fabrica, decision del 20-11-2026)
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.SiNo("lluvia", true, true, "CL2: lluvia detras de la musica, con el viento real"),
                    RocolaOsClave.SiNo("tormenta", true, true, "CL3: relampagos dentro de las nubes, sin destellos"),
                    RocolaOsClave.SiNo("neblina", true, true, "CL4: neblina en una franja sobre el horizonte"),
                    RocolaOsClave.SiNo("clima_escaparate", true, true, "CL5: la pastilla del clima y un mensaje en el escaparate"),
                    RocolaOsClave.SiNo(RocolaOsCieloReal.Clave, true, true, "El cielo sigue los datos de verdad: nubes por capas, espesor, bruma, lluvia y rafagas (0: los nueve climas fijos de la 58)"),
                },
                Arranca = f => Arranca(f),
                Latido = f => Late(f),
                AlCerrar = (f, razon) => GuardaReloj(),
                ParaAlCerrar = razon => ParaHilo(),
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = FuncionVidrio,
                Que = "las piezas de XP de vidrio (VI1-VI6), en su sitio",
                DeFabrica = true,   // (27-11-2026, version del cielo: encendido de fabrica, decision del 20-11-2026)
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.SiNo("vidrio_ficha", EquipoHolgado, true, "VI1: la ficha de vidrio (desenfoca lo de detras; de fabrica con 4 nucleos o mas)"),
                    RocolaOsClave.SiNo("vidrio_franja", EquipoHolgado, true, "VI2: la franja «AHORA SUENA» de vidrio (de fabrica con 4 nucleos o mas)"),
                    RocolaOsClave.SiNo("vidrio_pastillas", true, true, "VI3: las pastillas de vidrio (BUSCAR, AYUDA, letras, En cola, creditos)"),
                    RocolaOsClave.SiNo("vidrio_lista", EquipoHolgado, true, "VI4: la lista del disco de vidrio tenida por la portada (de fabrica con 4 nucleos o mas)"),
                    RocolaOsClave.SiNo("vidrio_luz", true, true, "VI5: el filo de luz de los vidrios sigue al cielo"),
                    RocolaOsClave.SiNo("vidrio_buscador", EquipoHolgado, true, "VI6: el buscador, los avisos y las ventanas del dueno de vidrio (de fabrica con 4 nucleos o mas)"),
                    RocolaOsClave.SiNo("vidrio_luna_encendidos", false, false, "marca interna (no sale en la hoja): ya se encendieron una vez la luna en su camino y, con 4 nucleos o mas, el vidrio"),
                },
                Arranca = f => Arranca(f),
                Latido = f => Late(f),
                AlCerrar = (f, razon) => GuardaReloj(),
                ParaAlCerrar = razon => ParaHilo(),
            });
        }

        // ---------- lo que se lee desde cualquier hilo ----------
        private static RocolaOsCieloFoto foto;            // la de ahora (null: el cielo vivo no va; los ganchos dan lo de XP)
        private static RocolaOsCieloFoto fotoAntes;       // la anterior (el cuadro interpola de esta a la de ahora)
        private static double fotoDesdeMs, fotoDuraMs = 1000;
        internal static RocolaOsCieloFoto Foto { get { return Volatile.Read(ref foto); } }
        // si el cielo vivo va en esta sesion (ROCOLA_OS y alguna de las cuatro funciones encendida, ya arrancada)
        internal static bool Va { get { return Volatile.Read(ref foto) != null && !NucleoCaido; } }   // (NucleoCaido: RocolaOs.CieloEnchufes.cs)

        // ---------- el arranque (en la pantalla, antes de ensenarse la ventana) ----------
        private static bool arrancado;
        private static DateTime inicioReal;
        private static DateTime? fechaPrueba;
        private static void Arranca(Form1 r)
        {
            if (arrancado) return;   // (las cuatro funciones lo llaman: una vez)
            arrancado = true;
            EnciendeVidrioYLunaUnaVez();   // (30-11-2026, A10) antes de leer los interruptores
            inicioReal = DateTime.Now;
            string e = Environment.GetEnvironmentVariable("ROCOLA_CIELO_FECHA");
            DateTime fp;
            if (!string.IsNullOrEmpty(e))
            {
                if (DateTime.TryParse(e.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out fp)) fechaPrueba = DateTime.SpecifyKind(fp, DateTimeKind.Local);
                else RocolaOs.Apunta("cielo", "ROCOLA_CIELO_FECHA no vale («" + e + "»): se usa la hora de verdad");
            }
            ArrancaHilo();
            RocolaOsCieloFoto f = HazFoto(false);
            Volatile.Write(ref fotoAntes, f);
            Volatile.Write(ref foto, f);
            fotoDesdeMs = -1;
            RocolaOs.Apunta("cielo", "arranca: " + Resumen(f) + (fechaPrueba.HasValue ? " (ROCOLA_CIELO_FECHA)" : ""));
            fasesApuntada = f.Fase; lugarApuntado = f.Lugar;
        }

        // ---------- el latido (1 s, en la pantalla: rapido, sin disco ni red) ----------
        private static long ultimoLatido = -1;
        private static volatile bool otraFoto;
        private static string fasesApuntada, climaApuntado, fiestasApuntadas, lugarApuntado;
        internal static void OtraFoto() { otraFoto = true; }
        private static void Late(Form1 r)
        {
            long n = RocolaOs.Latidos;
            if (n == ultimoLatido) return;   // (una vez por latido aunque lo llamen las cuatro funciones)
            ultimoLatido = n;
            otraFoto = false;
            MiraElArchivoDePrueba();
            bool salto = RevisaVerComo(r);
            PonFoto(HazFoto(salto));
        }
        private static void PonFoto(RocolaOsCieloFoto f)
        {
            RocolaOsCieloFoto antes = Volatile.Read(ref foto);
            Volatile.Write(ref fotoAntes, antes == null ? f : LoQueSeVe(antes));
            Volatile.Write(ref foto, f);
            fotoDesdeMs = -1;   // (el cuadro siguiente toma la hora de la tarjeta)
            fotoDuraMs = f.Salto ? 1500 : 1000;
            if (f.Fase != fasesApuntada) { RocolaOs.Apunta("cielo", "fase del dia: " + f.Fase + " (sol a " + f.SolAlt.ToString("0.0", CultureInfo.InvariantCulture) + " grados)"); fasesApuntada = f.Fase; }
            string cl = f.ClimaSabido ? f.Clima.Nombre + (f.Clima.Forzado ? " (forzado)" : " (de afuera, medido " + f.Clima.Medida.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC)") : "sin saber (despejado)";
            if (cl != climaApuntado) { RocolaOs.Apunta("cielo", "el clima del cielo: " + cl); climaApuntado = cl; }
            if (f.Lugar != lugarApuntado) { if (lugarApuntado != null) RocolaOs.Apunta("cielo", "el lugar del bar: " + f.Lugar + " (" + f.Lat.ToString("0.00", CultureInfo.InvariantCulture) + ", " + f.Lon.ToString("0.00", CultureInfo.InvariantCulture) + ")"); lugarApuntado = f.Lugar; }
            string fi = f.Hoy.Nombres;
            if (fi != fiestasApuntadas) { RocolaOs.Apunta("cielo", "lo de hoy (" + f.Local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "): " + fi); fiestasApuntadas = fi; }
        }

        // LO QUE SE VE AHORA (lo del ultimo cuadro, interpolado): de ahi parte la mezcla hacia la foto nueva, asi una foto que llega antes de que
        // acabara la mezcla anterior no da escalon
        private static RocolaOsCieloFoto LoQueSeVe(RocolaOsCieloFoto antes)
        {
            if (msAntes < 0) return antes;
            RocolaOsCieloFoto v = new RocolaOsCieloFoto();
            Array.Copy(PesosCuadro, v.Pesos, v.Pesos.Length);
            v.Noche = NocheCuadro; v.Estrellas = EstrellasCuadro; v.Nebulosa = NebulosaCuadro; v.Velo = VeloCuadro;
            v.Raya = ((uint)Math.Max(0, Math.Min(255, (int)(RayaR + 0.5f))) << 16) | ((uint)Math.Max(0, Math.Min(255, (int)(RayaG + 0.5f))) << 8) | (uint)Math.Max(0, Math.Min(255, (int)(RayaB + 0.5f)));
            v.Salto = antes.Salto;
            return v;
        }

        // LA HORA DEL CIELO: «Ver como se veria», ROCOLA_CIELO_FECHA (corre desde ahi con el reloj) o la de verdad
        internal static DateTime AhoraLocal()
        {
            if (verHasta > 0 && verLocal.HasValue) return verLocal.Value + (DateTime.Now - verDesde);
            if (fechaPrueba.HasValue) return fechaPrueba.Value + (DateTime.Now - inicioReal);
            return DateTime.Now;
        }
        // LA CIUDAD ELEGIDA (ciudad_bar=): 0 automatica
        internal static int CiudadElegida { get { int c = RocolaOs.AjusteEntero("ciudad_bar"); return c < 0 || c > RocolaOsCiudades.Maxima ? 0 : c; } }
        // EL LUGAR DEL BAR: ROCOLA_CIUDAD (pruebas), la ciudad elegida, la de internet, o la Ciudad de Mexico mientras no se sepa
        internal static void LugarDelBar(out double lat, out double lon, out string nombre)
        {
            RocolaOsLugar p = CiudadForzada;
            if (p != null) { lat = p.Lat; lon = p.Lon; nombre = p.Ciudad; return; }
            if (CoordenadasDelBar(out lat, out lon)) { nombre = "coordenadas del bar"; return; }
            int c = CiudadElegida;
            if (c > 0) { lat = RocolaOsCiudades.Lat[c]; lon = RocolaOsCiudades.Lon[c]; nombre = RocolaOsCiudades.Nombres[c]; return; }
            RocolaOsLugar g = Lugar;
            if (g != null) { lat = g.Lat; lon = g.Lon; nombre = NombrePorInternet(g); return; }
            lat = RocolaOsCiudades.Lat[0]; lon = RocolaOsCiudades.Lon[0]; nombre = "Ciudad de México (aún no se sabe el lugar)";
        }

        // el nombre del lugar de internet: «Ciudad (por internet)», o con el lugar generico de Mexico «Ciudad (por internet, aproximado)» (la 59, ERRORES-59 punto 31: asi lo dicen
        // la bitacora -«el lugar del bar: ...» y el renglon del arranque-, rocola-vivo.txt y Ctrl+F3 -> Cielo -«Ahora: ...»-; el sol y el clima no cambian)
        internal static string NombrePorInternet(RocolaOsLugar g) { return (g.Ciudad.Length > 0 ? g.Ciudad : "?") + (g.Aproximado ? " (por internet, aproximado)" : " (por internet)"); }
        // (la 59, punto 31) el lugar que vale ahora es el de internet y es el generico de Mexico (el mismo orden que LugarDelBar: lo forzado, las coordenadas y la ciudad elegida mandan)
        internal static bool LugarAproximado
        {
            get
            {
                double a, o;
                if (CiudadForzada != null || CoordenadasDelBar(out a, out o) || CiudadElegida > 0) return false;
                RocolaOsLugar g = Lugar;
                return g != null && g.Aproximado;
            }
        }

        // SI SE SABE DONDE ESTA EL BAR (forzado, ciudad elegida o la de internet); si no, el sol y la luna usan la Ciudad de Mexico pero NO hay clima
        internal static bool LugarSabido { get { double a, o; return CiudadForzada != null || CoordenadasDelBar(out a, out o) || CiudadElegida > 0 || Lugar != null; } }

        private static int version;
        // HACE UNA FOTO (en la pantalla: cuentas y lo que el hilo ya dejo en memoria)
        private static RocolaOsClimaTipo nombreAntes;
        internal static RocolaOsCieloFoto HazFoto(bool salto)
        {
            RocolaOsCieloFoto f = new RocolaOsCieloFoto();
            f.Version = ++version;
            f.Salto = salto;
            f.Local = DateTime.SpecifyKind(AhoraLocal(), DateTimeKind.Local);
            f.Utc = f.Local.ToUniversalTime();
            f.VerComo = verHasta > 0;
            f.Ciudad = CiudadElegida;
            f.LugarSabido = LugarSabido;
            LugarDelBar(out f.Lat, out f.Lon, out f.Lugar);
            RocolaOsAstro.Sol(f.Utc, f.Lat, f.Lon, out f.SolAlt, out f.SolAz);
            double a2, z2; RocolaOsAstro.Sol(f.Utc.AddMinutes(10), f.Lat, f.Lon, out a2, out z2);
            f.SolSube = a2 > f.SolAlt;
            RocolaOsAstro.Luna(f.Utc, f.Lat, f.Lon, out f.LunaAlt, out f.LunaAz, out f.LunaFase);
            f.LunaLuz = RocolaOsAstro.Iluminada(f.LunaFase);
            RocolaOsCieloDia.Pesos(f.SolAlt, f.SolSube, f.Pesos);
            RocolaOsCieloDia.Mezcla(f);
            // las ideas
            f.Cielo = RocolaOs.Encendida(Funcion); f.Fiestas = RocolaOs.Encendida(FuncionFiestas);
            f.ClimaVa = RocolaOs.Encendida(FuncionClima); f.Vidrio = RocolaOs.Encendida(FuncionVidrio);
            f.DN1 = f.Cielo && RocolaOs.AjusteSiNo("cielo_sol"); f.DN2 = f.Cielo && RocolaOs.AjusteSiNo("sol"); f.DN3B = f.Cielo && RocolaOs.AjusteSiNo("luna_camino"); f.LunaReal = f.Cielo && RocolaOs.AjusteSiNo("luna_real");
            f.DN4 = f.Cielo && RocolaOs.AjusteSiNo("estrellas_anochecer"); f.DN5 = f.Cielo && RocolaOs.AjusteSiNo("horizonte_hora"); f.DN6 = f.Cielo && RocolaOs.AjusteSiNo("nubes");
            f.NubesVolumen = f.DN6 && RocolaOs.AjusteSiNo("nubes_volumen");
            f.Colores = f.Cielo && RocolaOs.AjusteSiNo("cielo_colores"); f.AstroLuz = f.Cielo && RocolaOs.AjusteSiNo("astro_luz");
            f.SolNuevo = f.Cielo && RocolaOs.AjusteSiNo("sol_nuevo"); f.LunaNueva = f.Cielo && RocolaOs.AjusteSiNo("luna_nueva");
            f.Nebulosas = !f.Cielo || RocolaOs.AjusteSiNo("nebulosas");   // (sin el cielo vivo, las de XP)
            f.FI1 = f.Fiestas && RocolaOs.AjusteSiNo("aurora_fiesta"); f.FI2 = f.Fiestas && RocolaOs.AjusteSiNo("horizonte_fiesta");
            f.FI3 = f.Fiestas && RocolaOs.AjusteSiNo("fugaz_fiesta"); f.FI4 = f.Fiestas && RocolaOs.AjusteSiNo("fuegos");
            f.FI5 = f.Fiestas && RocolaOs.AjusteSiNo("escaparate_fiesta"); f.FI6 = f.Fiestas && RocolaOs.AjusteSiNo("fechas_propias");
            f.FechasNuevas = f.Fiestas && (f.FI2 || f.FI5) && RocolaOs.AjusteSiNo("fechas_nuevas");   // (la 60: RocolaOs.F6Vista.cs)
            f.FiestaComoNoche = f.Fiestas && RocolaOsFiestaDia.Pide();   // (la 55, DD) los adornos de dia como de noche
            f.CL1 = f.ClimaVa; f.CL2 = f.ClimaVa && RocolaOs.AjusteSiNo("lluvia"); f.CL3 = f.ClimaVa && RocolaOs.AjusteSiNo("tormenta");
            f.CL4 = f.ClimaVa && RocolaOs.AjusteSiNo("neblina"); f.CL5 = f.ClimaVa && RocolaOs.AjusteSiNo("clima_escaparate");
            f.ClimaReal = f.ClimaVa && RocolaOsCieloReal.Pedida;
            f.VI1 = f.Vidrio && RocolaOs.AjusteSiNo("vidrio_ficha"); f.VI2 = f.Vidrio && RocolaOs.AjusteSiNo("vidrio_franja"); f.VI3 = f.Vidrio && RocolaOs.AjusteSiNo("vidrio_pastillas");
            f.VI4 = f.Vidrio && RocolaOs.AjusteSiNo("vidrio_lista"); f.VI5 = f.Vidrio && RocolaOs.AjusteSiNo("vidrio_luz"); f.VI6 = f.Vidrio && RocolaOs.AjusteSiNo("vidrio_buscador");
            // el clima: el de «Ver como se veria», el de ROCOLA_CLIMA o el de afuera si aun vale (3 h); si no, despejado
            RocolaOsClima c = verHasta > 0 && verClima != null ? verClima : (climaForzado ?? ClimaGuardado);
            // (sin saber el lugar no se ensena el clima de la Ciudad de Mexico; el de ROCOLA_CLIMA y el de «Ver como se veria» si)
            bool lugarOk = f.LugarSabido || climaForzado != null || (verHasta > 0 && verClima != null);
            if (c != null && lugarOk && c.Vigente(DateTime.UtcNow)) { f.Clima = c; f.ClimaSabido = true; }
            if (f.ClimaSabido || RocolaOsCieloMuestra.Forzado.Length > 0) f.Real = RocolaOsCieloMuestra.De(f.Clima);
            // (la 59) con capas u observado, el nombre y los numeros que se ensenan salen de la misma muestra que pinta el cielo
            if (f.ClimaReal && f.ClimaSabido && !f.Clima.Forzado && (f.Clima.Serie != null || f.Clima.Obs != null))
            {
                nombreAntes = RocolaOsCieloNombre.De(f.Real, nombreAntes);
                f.Clima = f.Clima.Mostrado(nombreAntes, f.Real);
            }
            // el calendario (lo de hoy, con rocola_fechas.txt ya leido por el hilo)
            f.Hoy = RocolaOsCalendario.De(f.Local, Fechas);
            f.Esp = RocolaOsCieloLunaEsp.Calcula(f);
            return f;
        }
        internal static string Resumen(RocolaOsCieloFoto f)
        {
            return "hora " + f.Local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "; lugar " + f.Lugar + " (" + f.Lat.ToString("0.00", CultureInfo.InvariantCulture)
                + ", " + f.Lon.ToString("0.00", CultureInfo.InvariantCulture) + "); sol " + f.SolAlt.ToString("0.0", CultureInfo.InvariantCulture) + " grados ("
                + (f.SolSube ? "sube" : "baja") + "); fase " + f.Fase + "; luna " + f.LunaFase.ToString("0.00", CultureInfo.InvariantCulture) + "; clima "
                + (f.ClimaSabido ? f.Clima.Nombre : "sin saber (despejado)") + "; fiestas " + f.Hoy.Nombres;
        }

        // ---------- vivo.txt ----------
        private static void Vivo(StringBuilder sb)
        {
            RocolaOsCieloFoto f = Foto;
            if (f == null) return;
            sb.Append("cielo=fase ").Append(f.Fase).Append(" sol ").Append(f.SolAlt.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(" lugar ").Append(f.Lugar.Replace('\n', ' ')).Append(" clima ").Append(f.ClimaSabido ? f.Clima.Nombre : "sin_saber")
              .Append(" fiestas ").Append(f.Hoy.Nombres).Append(" calma ").Append(escena.Calma.ToString("0.00", CultureInfo.InvariantCulture))
              .Append(verHasta > 0 ? " ver_como" : "").Append('\n');
#if ROCOLA_GPU
            RocolaOsF6Vista.Vivo(sb);
#endif
        }

        // ================================================================ EL CUADRO (gancho g120: en la pantalla, al empezar cada cuadro)
        internal static volatile bool SinNebulosas;                        // las nebulosas de XP no se dibujan (el gancho g320 lo pregunta)
        internal static RocolaOsCieloEscena escena;                       // la de este cuadro (solo la pantalla la escribe)
        internal static RocolaOsCieloEscena Escena { get { return escena; } }
        internal static double EscenaMs { get { return escena.Ms; } }   // (revision 51, E5) un campo sin copiar la escena entera (PesoAurora, por columna)
        private static GpuStarfield estrellasPrincipal;                   // el campo de la rocola (no el de la ventana de prueba F12)
        internal static GpuStarfield Principal { get { return estrellasPrincipal; } }
        // lo de este cuadro, interpolado de la foto anterior a la de ahora (sin memoria nueva: arreglos fijos)
        internal static readonly float[] PesosCuadro = new float[RocolaOsCieloDia.Fases];
        internal static float NocheCuadro = 1f, EstrellasCuadro = 1f, NebulosaCuadro = 1f, VeloCuadro, RayaR, RayaG, RayaB;
        private static float horizonteApuntado = -1000f; private static double horizonteApuntadoMs = -1e9;
        private static double calmaPaso = 1;   // 1 normal, 0 calmado del todo (se suaviza al dar la calma)
        private static double msAntes = -1;
        internal static void Cuadro(GpuStarfield estrellas, int ancho, int alto, float horizonte, float estadoArriba, int modo, bool pared, float reposo, double ms)
        {
            RocolaOsCieloFoto f = Volatile.Read(ref foto);
            if (f == null) return;
            estrellasPrincipal = estrellas;
            double dt = msAntes < 0 ? 0 : Math.Max(0, Math.Min(0.25, (ms - msAntes) / 1000.0));
            msAntes = ms;
            escena.Ancho = ancho; escena.Alto = alto; escena.Horizonte = horizonte; escena.EstadoArriba = estadoArriba; escena.Modo = modo; escena.Pared = pared;
            escena.Reposo = reposo; escena.Ms = ms; escena.Dt = dt;
            SinNebulosas = !f.Nebulosas || RocolaOsNebulosas.Toma;   // (1-12-2026) con las nebulosas nuevas puestas las de XP no se dibujan nunca
            // la calma (regla 5): baja a 0,35 en 0,4 s y vuelve a 1 en 3 s
            Form1 r = RocolaOs.LaRocola;
            bool eligiendo = r != null && r.RocolaOsCieloEligiendo();
            if (r != null && verHasta > 0 && !verDesdeLaHoja && r.RocolaOsUltimaTecla() != verTecla)
            {
                // (2 s de gracia tras ponerlo: lo que la hoja y su cierre mueven no lo quita; el raton que solo se mueve nunca, g438)
                if (Environment.TickCount64 - verInicio < VerComoGraciaMs) verTecla = r.RocolaOsUltimaTecla();
                else QuitaVerComo("se toco un boton");
            }
            escena.Calma = PasoCalma(ref calmaPaso, eligiendo, dt);
            if (calmaLog != null && ms - calmaLogMs >= 100) { calmaLogMs = ms; calmaLog.Append((ms / 1000).ToString("0.00", CultureInfo.InvariantCulture)).Append(' ').Append(escena.Calma.ToString("0.000", CultureInfo.InvariantCulture)).Append(eligiendo ? " elige" : "").Append(calmaXp && r != null ? r.RocolaOsDimLinea() : "").Append('\n'); }
            escena.Eligiendo = eligiendo;
            // lo de la foto, interpolado en 1 s (1,5 s si salta)
            if (fotoDesdeMs < 0) fotoDesdeMs = ms;
            RocolaOsCieloFoto a = Volatile.Read(ref fotoAntes) ?? f;
            float k = (float)Math.Max(0, Math.Min(1, (ms - fotoDesdeMs) / fotoDuraMs));
            for (int i = 0; i < PesosCuadro.Length; i++) PesosCuadro[i] = a.Pesos[i] + (f.Pesos[i] - a.Pesos[i]) * k;
            NocheCuadro = PesosCuadro[0];
            if (f.Pesos[0] >= 1f && k >= 1f) NocheCuadro = 1f;
            EstrellasCuadro = a.Estrellas + (f.Estrellas - a.Estrellas) * k;
            NebulosaCuadro = a.Nebulosa + (f.Nebulosa - a.Nebulosa) * k;
            VeloCuadro = a.Velo + (f.Velo - a.Velo) * k;
            RocolaOsCieloDia.RayaMezcla(a.Raya, f.Raya, k, out RayaR, out RayaG, out RayaB);
            RocolaOsCieloDia.AlCuadro(f);
            RelojCuadro(ms);
            // (para la bitacora: el primero y despues como mucho uno por hora; el reposo con musica lo mueve cada vez que entra o sale)
            if (Math.Abs(horizonte - horizonteApuntado) > 20f && ms - horizonteApuntadoMs > 3600000)
            { horizonteApuntado = horizonte; horizonteApuntadoMs = ms; RocolaOs.Apunta("cielo", "el horizonte de la escena: " + horizonte.ToString("0", CultureInfo.InvariantCulture) + " de " + alto + " px (modo " + modo + ")"); }
        }
        internal const double CalmaMinima = 0.35, CalmaBajaS = 0.4, CalmaSubeS = 3.0;
        // UN PASO DE LA CALMA (regla 5): 'paso' va de 1 (normal) a 0 (calmado) en 0,4 s mientras alguien elige y vuelve en 3 s; lo que da sigue una
        // curva suave de 1 a 0,35. Pura (la prueba la recorre).
        internal static float PasoCalma(ref double paso, bool eligiendo, double dt)
        {
            paso += eligiendo ? -dt / CalmaBajaS : dt / CalmaSubeS;
            if (paso < 0) paso = 0; else if (paso > 1) paso = 1;
            double s = paso * paso * (3 - 2 * paso);
            return (float)(CalmaMinima + (1 - CalmaMinima) * s);
        }
        internal const int EligiendoSegundos = 15;

        // ---------- «Ver como se veria» (§3): fecha, hora y clima forzados 30 s; no se guarda ----------
        private static long verHasta;          // (TickCount64; 0 = no)
        private static DateTime? verLocal; private static DateTime verDesde; private static RocolaOsClima verClima; private static DateTime verTecla; private static bool verDesdeLaHoja; private static long verInicio;
        internal const int VerComoGraciaMs = 2000;
        // (gancho g438, el raton se mueve mas de 4 px) lastInput lo pone el raton como una tecla; si antes de moverse no habia otra cosa nueva, se absorbe
        internal static void RatonMueve(DateTime antes, DateTime ahora) { if (verHasta > 0 && !verDesdeLaHoja && antes == verTecla) verTecla = ahora; }
        internal const int VerComoSegundos = 30;
        // LO LLAMA Ctrl+F3 -> Cielo -> Probar (y las pruebas, abajo): en la pantalla. local: la hora y fecha que se quiere ver (null: la de ahora);
        // clima: un tipo (RocolaOsClima.TipoDe; null o «»: el de ahora). Se quita solo a los 30 s, al tocar un boton (que no sea de la hoja) o con
        // QuitaVerComo (al cerrar la hoja). desdeLaHoja: las teclas no lo quitan (la hoja lleva las suyas; ella llama QuitaVerComo con las de
        // fuera y al cerrarse). Devuelve lo que se puso, para la hoja o las pruebas.
        internal static string VerComo(DateTime? local, string clima) { return VerComo(local, clima, false); }
        internal static string VerComo(DateTime? local, string clima, bool desdeLaHoja)
        {
            if (!Va) return "mal: el cielo vivo no va (ROCOLA_OS o las cuatro funciones apagadas)";
            RocolaOsClima c = string.IsNullOrWhiteSpace(clima) ? null : RocolaOsClima.Forzar(clima);
            if (!string.IsNullOrWhiteSpace(clima) && c == null) return "mal: el clima «" + clima + "» no es ninguno (despejado, poco, nublado, neblina, llovizna, lluvia, aguacero, tormenta, nieve, pocas, medio, claro, oscuro)";
            verLocal = local.HasValue ? DateTime.SpecifyKind(local.Value, DateTimeKind.Local) : (DateTime?)null;
            verDesde = DateTime.Now; verClima = c;
            Form1 r = RocolaOs.LaRocola;
            verTecla = r != null ? r.RocolaOsUltimaTecla() : DateTime.MinValue;
            verDesdeLaHoja = desdeLaHoja;
            verInicio = Environment.TickCount64; verHasta = verInicio + VerComoSegundos * 1000L;
            RocolaOsCieloFoto f = HazFoto(true);
            PonFoto(f);
            string que = (verLocal.HasValue ? verLocal.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "la hora de ahora")
                + (c != null ? " con " + c.Nombre : "");
            RocolaOs.Apunta("cielo", "ver como se veria: " + que + " (30 s): " + Resumen(f));
            return "bien: " + que + " por 30 s";
        }
        internal static void QuitaVerComo(string por)
        {
            if (verHasta == 0) return;
            verHasta = 0; verLocal = null; verClima = null;
            PonFoto(HazFoto(true));
            RocolaOs.Apunta("cielo", "ver como se veria: se quita (" + por + ")");
        }
        private static bool RevisaVerComo(Form1 r)
        {
            if (verHasta > 0 && Environment.TickCount64 >= verHasta) { verHasta = 0; verLocal = null; verClima = null; RocolaOs.Apunta("cielo", "ver como se veria: se acaban los 30 s"); return true; }
            return false;
        }
        // EL ARCHIVO DE LAS PRUEBAS (4-12-2026: se llamaba «el buzon»; el buzon se quito, pero las baterias del cielo siguen cambiando la hora asi y
        // la hoja Ctrl+F3 -> Cielo -> Probar hace lo mismo con el raton): /run/rocola-cielo-ver con «AAAA-MM-DD HH:MM», «HH:MM», «;clima», «AAAA-MM-DD HH:MM;clima» o «quitar».
        // Lo lee el latido (/run esta en memoria), lo borra y deja la respuesta en /run/rocola-cielo-ver.respuesta.
        private static void MiraElArchivoDePrueba()
        {
            string ruta = RocolaOs.Run("rocola-cielo-ver");
            if (!File.Exists(ruta)) return;
            string pedido = "", resp;
            try { pedido = File.ReadAllText(ruta).Trim(); File.Delete(ruta); } catch (Exception ex) { RocolaOs.Falla("cielo", "leer " + ruta, ex); return; }
            resp = VerComoDeTexto(pedido);
            try { File.WriteAllText(ruta + ".respuesta", resp + "\n"); } catch { }
        }
        internal static string VerComoDeTexto(string pedido)
        {
            pedido = (pedido ?? "").Trim();
            if (pedido == "quitar") { QuitaVerComo("el archivo de pruebas"); return "bien: se quito"; }
            string fecha = pedido, clima = null;
            int p = pedido.IndexOf(';');
            if (p >= 0) { fecha = pedido.Substring(0, p).Trim(); clima = pedido.Substring(p + 1).Trim(); }
            DateTime? local = null;
            if (fecha.Length > 0)
            {
                DateTime d; TimeSpan h;
                if (RocolaOsFechasArchivo.Hora(fecha, out h)) local = AhoraLocal().Date + h;
                else if (DateTime.TryParse(fecha, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out d)) local = d;
                else return "mal: «" + fecha + "» no es una fecha (AAAA-MM-DD HH:MM) ni una hora (HH:MM)";
            }
            return VerComo(local, clima);
        }

        // ---------- el reloj de los cuadros (pruebas: ROCOLA_CIELO_RELOJ=archivo; lo que tardo el trabajo de cada cuadro) ----------
        private static string relojArchivo; private static bool relojLeido;
        private static double[] relojMs; private static int relojN; private static double relojDesde = -1;
        private static void RelojCuadro(double ms)
        {
            if (!relojLeido)
            {
                relojLeido = true; relojArchivo = Environment.GetEnvironmentVariable("ROCOLA_CIELO_RELOJ"); if (!string.IsNullOrEmpty(relojArchivo)) relojMs = new double[200000];
                calmaArchivo = Environment.GetEnvironmentVariable("ROCOLA_CIELO_CALMA"); if (!string.IsNullOrEmpty(calmaArchivo)) calmaLog = new StringBuilder(1 << 16);
                calmaXp = Environment.GetEnvironmentVariable("ROCOLA_CIELO_CALMA_XP") == "1";   // (4-12-2026) con 1, cada renglon lleva ademas «dim=bgDim dimxp=lo de XP solo»
            }
        }
        // (pruebas: ROCOLA_CIELO_CALMA=archivo) la calma cada 0,1 s («segundos calma [elige]»), al cerrar
        private static string calmaArchivo; private static bool calmaXp; private static StringBuilder calmaLog; private static double calmaLogMs = -1e9;
        // (lo llama el gancho con lo que tardo el cuadro anterior; desde los 8 s, para no medir el arranque)
        private static double relojEscritoMs;
        internal static void TomaReloj(double trabajoMs, double ms)
        {
            if (!relojLeido) RelojCuadro(ms);
            if (relojMs == null) return;
            if (ms - relojEscritoMs >= 5000 && relojN > 0) { relojEscritoMs = ms; EscribeReloj(); }   // (cada 5 s: con las funciones apagadas no hay AlCerrar)
            if (relojDesde < 0) relojDesde = ms;
            if (ms - relojDesde < 8000 || relojN >= relojMs.Length || !(trabajoMs > 0)) return;
            relojMs[relojN++] = trabajoMs;
        }
        private static bool relojGuardado;
        internal static void GuardaReloj()
        {
            if (calmaLog != null && !relojGuardado) try { File.WriteAllText(calmaArchivo, calmaLog.ToString()); } catch { }
            if (relojMs == null || relojN == 0 || relojGuardado) { relojGuardado = true; return; }
            relojGuardado = true;
            EscribeReloj();
        }
        private static void EscribeReloj()
        {
            double[] v = new double[relojN]; Array.Copy(relojMs, v, relojN); Array.Sort(v);
            Func<double, double> p = q => v[Math.Min(v.Length - 1, (int)Math.Floor(q * (v.Length - 1) + 0.5))];
            string s = "cuadros=" + v.Length + " p50=" + p(0.5).ToString("0.00", CultureInfo.InvariantCulture) + " p95=" + p(0.95).ToString("0.00", CultureInfo.InvariantCulture)
                + " p99=" + p(0.99).ToString("0.00", CultureInfo.InvariantCulture) + " max=" + v[v.Length - 1].ToString("0.00", CultureInfo.InvariantCulture) + "\n";
            try { File.WriteAllText(relojArchivo, s); } catch { }
        }
    }

    public partial class Form1
    {
        // LO QUE SABE XP DE SI ALGUIEN ELIGE (regla 5): un boton hace menos de 15 s (lastInput: teclas y raton), o el buscador, la estrella (la
        // ayuda) o la ventana de ajustes (Ctrl+F3, que pone ajustesAbiertos) abiertos. En la pantalla. (4-12-2026) y tambien un disco abierto (panelSongs,
        // que sale solo a los 30 s) o una pared del buscador (de Spotify): ahi el cliente esta leyendo y eligiendo aunque no toque nada.
        internal bool RocolaOsCieloEligiendo()
        {
            return (DateTime.Now - lastInput).TotalSeconds < RocolaOsCielo.EligiendoSegundos || searchOpen || ajustesAbiertos || AsistenteVisible
                || (panelSongs != null && panelSongs.Visible) || (currentLetter == RocolaOsSpotifyParedMarca && rocolaOsSpPared != null);
        }
        internal DateTime RocolaOsUltimaTecla() { return lastInput; }
        internal int RocolaOsTeclaHaceMs() { int t = lastInputTick; if (t == 0) return int.MaxValue; int d = unchecked(Environment.TickCount - t); return d < 0 ? int.MaxValue : d; }   // (cuanto hace del ultimo boton)
        internal void RocolaOsRatonMueve(DateTime antes, DateTime ahora) { RocolaOsCielo.RatonMueve(antes, ahora); }   // (g438)
    }
}
