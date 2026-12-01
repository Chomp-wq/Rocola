// ================================================================================================
//  MEDIR ESTE EQUIPO, Y AJUSTAR LOS GRAFICOS CON LO MEDIDO
//  (Ctrl+F3 -> pestana "Imagen y rendimiento")
// ------------------------------------------------------------------------------------------------
//  La rocola sabia lo que cuesta cada trozo de su dibujo -eso lo miden las baterias de pruebas/-,
//  pero no sabia decirle a nadie como le va al equipo donde esta puesta. Aqui se enciende, se pulsa
//  un boton y contesta con numeros de ESE equipo.
//
//  CUATRO COSAS QUE MANDAN SOBRE TODO LO DEMAS:
//
//  1) SE MIDE, NO SE ADIVINA. Nada de una tabla de "equipos buenos y malos" escrita a mano. Se pone
//     cada pantalla de verdad, se le piden cuadros de verdad por el camino de verdad, y se cronometra.
//
//  2) SE MIDE EN MOVIMIENTO Y CON MUSICA. Una pantalla quieta y en silencio no es la rocola: es otra
//     maquina. Aqui se pasa de pagina a lo bestia, se cambia de letra -que ademas lee del disco-, se
//     escribe en el buscador y se entra y sale de discos, todo con una cancion puesta.
//
//     Y LA MUSICA NO ES UN EXTRA. Esta escrito en PlayTrack: "El audio se rellena DESDE EL HILO DE LA
//     PANTALLA (...) cada vez que se vacia un bloque la interfaz se para en seco a descifrar MP3 y a
//     pasarlo por toda la cadena de sonido". O sea que pelea por el MISMO hilo que el dibujo, veinte
//     veces por segundo. Medir sin ella es medir una maquina que no existe.
//
//  3) SE PROPONE, NO SE APLICA. Medir no toca ni un ajuste. La propuesta sale escrita, con sus
//     numeros, y no se mueve nada hasta que se pulsa "Aplicar lo recomendado".
//
//  4) CUANDO NO LLEGA, SE DICE. Hay equipos que no dan 30 cuadros por segundo ni con todo en bajo.
//     Ahi lo suyo es decirlo, no fingir que se arreglo.
// ================================================================================================
using System;
using System.Collections.Generic;
using System.Drawing;

namespace Rocola
{
    public partial class Form1
    {
        // LA META. Se pidio que el peor caso pasara de 30 cuadros por segundo. Se apunta a 33 y no a 30
        // porque una medida oscila: dejarlo clavado en la raya haria que la misma maquina saliera "bien"
        // una vez y "mal" la siguiente sin haber cambiado nada.
        private const int MetaFps = 33;
        // POR DEBAJO DE ESTO, UN ESCALON NO AHORRA NADA. Dos medidas del MISMO dibujo en la misma maquina
        // no dan el mismo numero: entre pasadas se mueven unas decimas. Un escalon cuyo "ahorro" cabe en
        // ese temblor no ha demostrado nada, y bajarlo seria afear la rocola a cambio de ruido.
        // (Es la regla de siempre; en pruebas/buscacosto.cs esta escrita como "Se midio, y NO PAGA".)
        private const double RuidoMs = 0.20;

        // ---------------------------------------------------------------------------------------------
        //  QUE BAJAR DE NIVEL, Y CUANDO PARAR
        // ---------------------------------------------------------------------------------------------
        //  Esta funcion es la que decide, y esta aparte del resto A PROPOSITO: no toca pantalla, no toca
        //  ajustes y no sabe que es una estrella. Recibe numeros -lo que ahorra cada escalon de cada
        //  efecto y lo que cuesta un cuadro del peor escenario- y devuelve en que NIVEL queda cada uno.
        //  Asi se puede comprobar de verdad (pruebas/banco.cs le da costes de mentira y mira si decide
        //  bien), que con algo que solo se pudiera probar delante de una tarjeta grafica no habria manera.
        //
        //  DOS REGLAS, Y LAS DOS IMPORTAN:
        //   - El orden lo manda el NUMERO: en cada vuelta se da el escalon que mas ahorra de los que
        //     quedan disponibles.
        //   - NO SE SALTA EL ESCALON DE EN MEDIO. Aunque el segundo escalon de una cosa ahorrase muchisimo,
        //     para llegar a el hay que dar antes el primero. Ir de alto a bajo de una es afear la rocola el
        //     doble de lo que hacia falta.
        //
        //  Y se para en cuanto la cuenta pasa de la meta: bajar de mas es tan malo como no bajar.
        // ---------------------------------------------------------------------------------------------
        private static int[] ProponeEscalones(double[] aMedio, double[] aBajo, double msPeor, int meta, out double msFinal)
        {
            if (meta <= 0)
            {
                msFinal = msPeor;
                int n0 = (aMedio == null) ? 0 : aMedio.Length;
                int[] todos = new int[n0];
                for (int i = 0; i < n0; i++) todos[i] = NivAlto;
                return todos;
            }
            return ProponeEscalonesMs(aMedio, aBajo, msPeor, 1000.0 / meta, out msFinal);   // los ms por cuadro de la meta
        }
        // Lo mismo con la meta ya en ms por cuadro (el medidor la pide con margen: ver ObjetivoMs).
        private static int[] ProponeEscalonesMs(double[] aMedio, double[] aBajo, double msPeor, double objetivo, out double msFinal)
        {
            msFinal = msPeor;
            int n = (aMedio == null) ? 0 : aMedio.Length;
            int[] niv = new int[n];
            for (int i = 0; i < n; i++) niv[i] = NivAlto;
            if (n == 0 || aBajo == null || aBajo.Length < n || !(objetivo > 0)) return niv;

            while (msFinal > objetivo)
            {
                // El escalon DISPONIBLE que mas ahorra. Disponible = el siguiente de esa cosa, nunca el de
                // mas abajo saltandose el de en medio.
                int mejor = -1; double mejorAhorro = RuidoMs;
                for (int i = 0; i < n; i++)
                {
                    double a = (niv[i] == NivAlto) ? aMedio[i] : (niv[i] == NivMedio) ? aBajo[i] : 0.0;
                    if (a > mejorAhorro) { mejor = i; mejorAhorro = a; }
                }
                if (mejor < 0) break;   // no queda ni un escalon que de verdad ahorre algo
                niv[mejor]--;
                msFinal -= mejorAhorro;
            }
            if (msFinal < 0.05) msFinal = 0.05;   // un cuadro no cuesta cero: no dividir por nada
            return niv;
        }

        // Los cuadros por segundo que dan esos ms de trabajo, sin pasarse del techo de la pantalla.
        // Sin el techo el numero mentiria al reves: un cuadro de 2 ms no son 500 por segundo si el
        // monitor solo ensena 60.
        private static int FpsDe(double ms, int tope)
        {
            if (ms <= 0.05) ms = 0.05;
            int f = (int)(1000.0 / ms);
            if (tope > 0 && f > tope) f = tope;
            return f;
        }

        // ---------------------------------------------------------------------------------------------
        //  EL CATALOGO DE EFECTOS
        // ---------------------------------------------------------------------------------------------
        //  Seis cosas, cada una con sus tres niveles y con lo que se ve en cada uno dicho en cristiano.
        //  Cuando ya se midio, cada escalon lleva ademas lo que ahorra EN ESTE EQUIPO; antes de medir
        //  sale "sin medir", nunca un numero inventado.
        // ---------------------------------------------------------------------------------------------
        private sealed class EfectoGrafico
        {
            public string Clave;        // como se llama en el archivo de configuracion
            public string Nombre;       // como se llama en la pantalla
            public string[] Pierde;     // que se ve en cada nivel: [0] bajo, [1] medio, [2] alto
            public double AhorroMedio;  // lo que ahorra bajar de alto a medio, MEDIDO
            public double AhorroBajo;   // y lo que ahorra bajar de medio a bajo
            public bool Medido;
        }

        private EfectoGrafico[] efectos;
        private EfectoGrafico[] Efectos()
        {
            if (efectos != null) return efectos;
            efectos = new EfectoGrafico[6];
            efectos[0] = NuevoEfecto("nieblas", "Nieblas y nebulosas",
                "Cielo liso: sin las manchas de color del genero.",
                "Se queda la nebulosa de color y se va el velo de encima.",
                "Nebulosa de color y velo, las dos capas.");
            efectos[1] = NuevoEfecto("estrellas", "Cuantas estrellas",
                "Un tercio de las estrellas: el cielo se ve bastante mas vacio.",
                "Seis de cada diez. De lejos casi no se distingue.",
                "Todas.");
            efectos[2] = NuevoEfecto("espectro", "Aurora del horizonte",
                "Apagada: el suelo deja de teñirse con la musica.",
                "A media altura: se sigue viendo latir, mas discreta.",
                "Sube hasta media pantalla en los golpes fuertes.");
            efectos[3] = NuevoEfecto("patron", "Patron nuevo de estrellas",
                "Nunca: el cielo se queda con las estrellas que tiene.",
                "Cada tres minutos en vez de cada uno.",
                "Cada minuto, con las dos constelaciones cruzandose.");
            efectos[4] = NuevoEfecto("fugaces", "Estrellas fugaces",
                "Ninguna.",
                "Una cada 15-30 segundos, en vez de dos cada 7-16.",
                "Hasta dos a la vez, cada 7-16 segundos.");
            efectos[5] = NuevoEfecto("animacion", "Zoom al entrar a un disco",
                "Sin animacion: el disco se abre de golpe.",
                "El vuelo dura 160 ms en vez de 260.",
                "El vuelo completo, 260 ms.");
            return efectos;
        }
        private static EfectoGrafico NuevoEfecto(string clave, string nombre, string bajo, string medio, string alto)
        {
            EfectoGrafico e = new EfectoGrafico();
            e.Clave = clave; e.Nombre = nombre; e.Medido = false;
            e.AhorroMedio = 0.0; e.AhorroBajo = 0.0;
            e.Pierde = new string[] { bajo, medio, alto };
            return e;
        }

        // Pone un efecto en un nivel (lo usan el medidor, los botones y el mando general).
        private void PonNivel(string clave, int niv)
        {
            if (niv < NivBajo) niv = NivBajo; else if (niv > NivAlto) niv = NivAlto;
            switch (clave)
            {
                case "nieblas": nieblasNiv = niv; break;
                case "patron": relevoNiv = niv; break;
                case "fugaces": fugacesNiv = niv; break;
                case "estrellas": estrellasDens = (niv == NivAlto) ? 1f : (niv == NivMedio) ? 0.6f : 0.3f; break;
                case "espectro": auroraAmount = (niv == NivAlto) ? 0.55f : (niv == NivMedio) ? 0.30f : 0f; break;
                case "animacion": animNiv = niv; break;   // transAnimOn sale solo del nivel
            }
            AplicaEfectosGpu();
        }
        private int LeeNivel(string clave)
        {
            switch (clave)
            {
                case "nieblas": return nieblasNiv;
                case "patron": return relevoNiv;
                case "fugaces": return fugacesNiv;
                case "animacion": return animNiv;
                // Estos dos se guardan como porcentaje -ya lo eran antes de que existieran los niveles- y el
                // nivel sale de ahi. El corte va a media escala, para que un valor puesto a mano en el archivo
                // de configuracion caiga en el escalon al que de verdad se parece.
                case "estrellas": return (estrellasDens > 0.8f) ? NivAlto : (estrellasDens > 0.45f) ? NivMedio : NivBajo;
                case "espectro": return (auroraAmount > 0.43f) ? NivAlto : (auroraAmount > 0.004f) ? NivMedio : NivBajo;
            }
            return NivAlto;
        }

        // Lleva las perillas al panel de la tarjeta grafica. Se llama al montarlo y cada vez que cambian.
        private void AplicaEfectosGpu()
        {
            if (progress != null) progress.Neon = progresoNeon;
#if ROCOLA_GPU
            AplicaPerfilCargaCaratulas();
            if (albumView != null) albumView.PortadasLod = caratulasLod;
            // Este va ANTES del corte de abajo: la pared de discos existe aunque el panel de la tarjeta no,
            // y es la pared la que decide como hornea sus casillas.
            if (albumView != null) albumView.HojeoLigero = hojeoLigero;   // aligerar mientras se pasa de pagina
            if (albumView != null) albumView.PaginaDesliza = paginaDesliza;   // la vieja sale mientras entra la nueva (Ctrl+F3 -> Pantalla)
            if (letterBar != null) letterBar.LupaGpu = letrasLupa;            // la barra de letras con lupa
            AjustaDiscoVivo(ListaPorGpu());                                   // la lista del disco (Pantalla -> Dentro del disco)
            if (pastCred != null) pastCred.MonedaGrande = monedaCae;           // la moneda que cae (Pantalla -> Lo que suena y los creditos)
            AjustaBuscadorPortadas();                                         // el buscador con portadas (Pantalla -> El buscador)
            if (gpuPanel == null) return;
            gpuPanel.OndasFps = NormalizaFluidezAnimacion(animOndasFps);
            gpuPanel.CubosFps = NormalizaFluidezAnimacion(animCubosFps);
            gpuPanel.PortadaEnfocada = portadaEnfocada;
            gpuPanel.GeneroTodo = colorGenero;   // el color del genero en todo (Pantalla -> El estilo)
            gpuPanel.Nieblas = nieblasNiv;
            gpuPanel.NebulosasCine = nebulosasCine;
            gpuPanel.VinetaSuave = vinetaSuave;
            gpuPanel.CieloMedia = cieloMedia; gpuPanel.GranoVineta = granoVineta;   // Performance (PerformanceGpu.cs)
            gpuPanel.FondoUnaCapa = fondoCapa; gpuPanel.CieloCuarto = cieloCuarto;
            gpuPanel.EstadoOpaco = EstadoOpacoActivo; gpuPanel.AuroraLigera = auroraLigeraPerf;
            gpuPanel.ReposoSinReflejo = reposoSinReflejo; gpuPanel.ReposoSinEstela = reposoSinEstela;
            gpuPanel.CoronaCompacta = coronaCompacta; gpuPanel.SinGrano = sinGranoPerf; gpuPanel.AuroraSinSuelo = auroraSinSuelo; gpuPanel.AuroraHaloCompacto = auroraHaloCompacto;
            gpuPanel.HaloSeleccion = haloSeleccion;
            gpuPanel.EstrellasFinas = estrellasFinas;
            gpuPanel.OndasSuaves = ondasSuaves;
            gpuPanel.ProgresoFluido = progresoFluido;
            gpuPanel.NeonIntenso = neonIntenso;
            gpuPanel.CieloProfundo = cieloProfundo;
            gpuPanel.AuroraBandas = auroraBandas;
            gpuPanel.LunaActiva = lunaActiva;
            gpuPanel.ControlesReposo = controlesReposo;
            gpuPanel.LunaRealista = lunaRealista;
            gpuPanel.HaloLunar = haloLunar;
            gpuPanel.PolvoLunar = polvoLunar;
            gpuPanel.LunaProtagonista = lunaProtagonista;
            gpuPanel.EstelaEstelar = estelaEstelar;
            gpuPanel.Estrella3D = estrella3d;
            // El pulido (PulidoGpu.cs)
            gpuPanel.CieloSuave = cieloSuave; gpuPanel.ColoresProfundos = coloresProfundos; gpuPanel.AuroraLimpia = auroraLimpia;
            gpuPanel.EstrellaDegradado = estrellaDegradado; gpuPanel.EstrellaRefleja = estrellaRefleja; gpuPanel.EstrellaDestello = estrellaDestello;
            gpuPanel.EstrellaBorde = estrellaBorde; gpuPanel.EstrellaEspejo = estrellaEspejo; gpuPanel.PortadaBrillo = portadaBrillo;
            if (InterfazTramada != interfazTramada) { InterfazTramada = interfazTramada; CambioElPanelDeReposo(); }   // C4: se rehornea
            gpuPanel.LunaDelCielo = lunaDelCielo; gpuPanel.LluviasEstrellas = lluviasEstrellas;   // el cielo vivo (CieloVivoGpu.cs)
            gpuPanel.FugazFestejo = fugazFestejo;
            gpuPanel.ProfundidadPagina = profundidadPagina; gpuPanel.CieloPorHora = cieloPorHora; gpuPanel.ReflejoAurora = reflejoAurora;
            gpuPanel.ColoresFluidos = coloresFluidos;
            gpuPanel.TransicionesTacto = transicionesTacto;
            gpuPanel.CachePortadas = true;
            if (searchOverlay != null) searchOverlay.SeparateGpu = true;
            CambioElPanelDeReposo();   // 'estado ampliado transparente' y 'cola de doce' cambian como se dibuja
            if (!EstadoExtendidoEfectivo) gpuPanel.IdleExpandTarget = false;
            gpuPanel.UiUrgent = true;
            gpuPanel.Fugaces = fugacesNiv;
            gpuPanel.RelevoPatron = relevoNiv;
            gpuPanel.Estrellas = estrellasDens;
            gpuPanel.TopeFps = fpsTope;
            gpuPanel.OlvidaTope();   // el tope se resuelve una vez y se guarda: al cambiarlo hay que re-resolverlo
#endif
        }

        // ---------------------------------------------------------------------------------------------
        //  LO MEDIDO
        // ---------------------------------------------------------------------------------------------
        private sealed class EscenaMedida
        {
            public string Nombre;
            public double MsTrabajo;   // lo que cuesta ARMAR un cuadro (sin la espera del monitor), de media
            public int Fps;            // los cuadros por segundo ENTREGADOS de verdad, con todo compitiendo
            public double P95 = 0, P99 = 0, PortadasMs = 0;
            public int Lentos = 0, PaginasListas = 0, PaginasSolicitadas = 0;
            public int PerfilCarga = 0, Ancho = 0, Alto = 0, PreviasGpu = 0, VistasGpu = 0;
            public string Inicio = "";
            public DateTime Hora = DateTime.MinValue;
            public bool MusicaReal = false;
            // EL MEDIDOR RENOVADO (13-10-2026). Lo tipico (medianas) de los cuadros, presentados SIN esperar al monitor:
            public double MsCuadro;      // de un cuadro al siguiente: lo que de verdad tarda (1000 / esto = cuadros posibles)
            public double P95Cuadro;     // el 5 % peor
            public double P99Cuadro = 0, MaxCuadro = 0;
            public double MsProcesador;  // preparar y mandar el dibujo
            public double MsEspera;      // presentar: con el monitor suelto, es esperar a la TARJETA
            public double MsFuera;       // entre cuadros: la musica, los mensajes y lo que hace la pantalla
            public double Pedidos, Envios, Pantallas;   // ordenes pedidas y mandadas, y pantallas pintadas, por cuadro
            public bool SinEspera;       // si se pudo medir con el monitor suelto
        }
        private List<EscenaMedida> bancoEscenas;   // null = aun sin medir
        private EscenaMedida bancoPortadas = null;
        private string bancoPeor = "";             // el escenario que peor salio
        private double bancoMsPeor;                // lo que cuesta un cuadro ahi (ver CosteDe)
        private int bancoFpsPeor;
        private int bancoTope;                     // el techo de la pantalla en este equipo
        private int[] bancoPropuesta;              // el nivel propuesto para cada efecto (null = sin medir)
        private int bancoFpsPropuesta;             // donde quedaria
        private bool bancoConGpu;                  // si al medir la rocola dibujaba con tarjeta grafica
        private string bancoError;                 // una medicion fallida no produce recomendaciones
        private bool bancoConMusica;               // si se pudo medir con una cancion puesta
        // EL MEDIDOR RENOVADO (13-10-2026; peticion: «el benchmark renuevalo para que sea mas inteligente y mejor»):
        private bool bancoSinEspera;               // se midio con el monitor suelto (si no, los ms son solo del procesador)
        private int bancoHz = 60;                  // el refresco de la pantalla
        private double bancoObjetivoAlto, bancoObjetivoBajo;   // ms por cuadro para dar el refresco o la mitad, con margen
        private double[] bancoAhorros;             // lo que ahorra cada ahorro de Performance; NaN = no hizo falta medirlo, -1 = la tarjeta no puede
        private bool[] bancoUsaAhorro;             // la propuesta: que ahorros encender
        private int bancoMetaLograda;              // 2 = la del refresco (60), 1 = la mitad (30), 0 = ni bajandolo todo
        private double bancoMsComprobado = -1;     // y lo que dio al probarla de verdad (-1 = sin comprobar)
        private string bancoFrena = "";            // lo que frena, dicho en palabras
        private bool bancoEfectosMedidos;          // si hizo falta medir los escalones de efectos
        private int bancoPeorId = -1;              // cual de las seis salio peor (se marca en la tabla)

        // UN CUADRO TIENE QUE CABER CON HOLGURA: un 8 % de margen, porque una medida oscila y un cuadro justo en la raya
        // se pasaria la mitad de las veces (y con la espera al monitor, pasarse un poco es caer a la mitad).
        internal const double MargenMeta = 0.92;
        internal static double ObjetivoMs(int fps) { return 1000.0 / Math.Max(1, fps) * MargenMeta; }

        // LOS AHORROS DE PERFORMANCE (PerformanceGpu.cs), en el orden de su lista. Casi no se notan: van ANTES que bajar
        // efectos, que si se notan.
        // El tercero, «Fondo en una sola capa» (G2, 14-10-2026), va DENTRO de la imagen del cielo a media resolucion: sin el
        // primero no hace nada (RequiereAhorro), y lo que ahorra se mide encima de los otros dos (AhorroSobre). El cuarto, «Cielo
        // a un cuarto de resolucion» (J2, 14-10-2026), hace esa imagen mas chica: tambien necesita el primero.
        private static readonly string[] NombreAhorro = { "Cielo a media resolución", "Grano y viñeta en una pasada", "Fondo en una sola capa",
                                                          "Cielo a un cuarto de resolución", "Estado extendido opaco", "Aurora con menos columnas",
                                                          "Sin reflejo de aurora en reposo", "Sin estela de estrella en reposo", "Corona de estrella compacta", "Color directo del estado extendido", "Fondo sin grano", "Aurora sin velo inferior", "Halo de aurora compacto" };
        internal static readonly int[] RequiereAhorro = { -1, -1, 0, 0, -1, -1, -1, -1, -1, -1, -1, -1, -1 };
#if ROCOLA_GPU
        private static readonly int[][] AhorroSobre = { null, null, new int[] { 0, 1 }, new int[] { 0 } };
#endif
        // Ctrl+F3 -> Imagen -> Performance. Son de aspecto (casi identico): interruptor propio, apagados de fabrica (AGENTS.md).
        private bool cieloMedia, granoVineta, fondoCapa, cieloCuarto;
        private bool estadoOpacoPerf, auroraLigeraPerf, reposoSinReflejo, reposoSinEstela, coronaCompacta, estadoColorDirecto, sinGranoPerf, auroraSinSuelo, auroraHaloCompacto;
        private bool EstadoOpacoActivo { get { return estadoOpacoPerf && EstadoExtendidoEfectivo; } }
        private bool EstadoExtendidoEfectivo
        {
            get { return estadoExpandido
#if ROCOLA_GPU
                || bancoReposoActivo
#endif
                ; }
        }
        private bool LeeAhorro(int i)
        {
            switch (i) {
                case 0: return cieloMedia; case 1: return granoVineta; case 2: return fondoCapa; case 3: return cieloCuarto;
                case 4: return estadoOpacoPerf; case 5: return auroraLigeraPerf; case 6: return reposoSinReflejo;
                case 7: return reposoSinEstela; case 8: return coronaCompacta; case 9: return estadoColorDirecto; case 10: return sinGranoPerf; case 11: return auroraSinSuelo; case 12: return auroraHaloCompacto; default: return false;
            }
        }
        private void PonAhorro(int i, bool encendido)
        {
            if (i == 0) cieloMedia = encendido; else if (i == 1) granoVineta = encendido; else if (i == 2) fondoCapa = encendido;
            else if (i == 3) cieloCuarto = encendido;
            else if (i == 4) estadoOpacoPerf = encendido; else if (i == 5) auroraLigeraPerf = encendido;
            else if (i == 6) reposoSinReflejo = encendido; else if (i == 7) reposoSinEstela = encendido;
            else if (i == 8) coronaCompacta = encendido; else if (i == 9) estadoColorDirecto = encendido;
            else if (i == 10) sinGranoPerf = encendido; else if (i == 11) auroraSinSuelo = encendido; else if (i == 12) auroraHaloCompacto = encendido;
            AplicaEfectosGpu();
        }
        // Todos los ahorros a la vez (los presets y «Graficos como de fabrica»).
        private void PonAhorros(bool encendidos)
        {
            cieloMedia = granoVineta = fondoCapa = cieloCuarto = estadoOpacoPerf = auroraLigeraPerf = reposoSinReflejo = reposoSinEstela = coronaCompacta = estadoColorDirecto = sinGranoPerf = auroraSinSuelo = auroraHaloCompacto = encendidos;
            CambioElPanelDeReposo();
        }
        private bool TodosLosAhorros(bool encendidos)
        {
            for (int i = 0; i < NombreAhorro.Length; i++) if (LeeAhorro(i) != encendidos) return false;
            return true;
        }
        // POR QUE UN AHORRO NO HACE NADA AHORA (14-10-2026: «pon en gris los settings que el performance anule»). null = hace
        // lo suyo. El cielo a media resolucion, y lo que va dentro de el, solo se usan con las nebulosas puestas; la pasada
        // de grano y vineta necesita la vineta, y con el fondo en una sola capa no se usa: el grano y la vineta ya van dentro
        // del cielo.
        private string MotivoSinEstadoExtendido()
        {
            if (!estadoExpandido) return "Necesita: Estado ampliado en reposo (Imagen)";
            if (!muroReposo) return "Necesita: Ocultar discos en reposo (Imagen)";
            return null;
        }
        private string MotivoSinAurora()
        { return auroraAmount > .004f ? null : "Necesita: Aurora del horizonte en Medio o Alto"; }
        private string MotivoSinAhorro(int i)
        {
#if ROCOLA_GPU
            if (gpuEnabled && gpuPanel != null && !PuedeAhorro(i))
                return "No disponible: esta tarjeta no admite este ahorro";
#endif
            bool nebulosas = nieblasNiv != NivBajo;
            bool capa = cieloMedia && fondoCapa && nebulosas;
            switch (i)
            {
                case 0: return nebulosas ? null : "Necesita: Nieblas y nebulosas en Medio o Alto (Efectos)";
                case 10: return null;
                case 11: case 12: return MotivoSinAurora();
                case 1:
                    if (sinGranoPerf) return "Sin efecto: Fondo sin grano (Performance)";
                    if (!vinetaSuave) return "Necesita: Viñeta suave (Fondo)";
                    if (capa) return "Sin efecto: ya va dentro del cielo (Fondo en una sola capa)";
                    return null;
                case 9: case 4: return MotivoSinEstadoExtendido();
                case 5: return MotivoSinAurora();
                case 6:
                    if (MotivoSinEstadoExtendido() != null) return MotivoSinEstadoExtendido();
                    if (estadoOpacoPerf) return "Sin efecto: el estado opaco ya tapa ese reflejo";
                    if (MotivoSinAurora() != null) return MotivoSinAurora();
                    return reflejoAurora ? null : "Necesita: Reflejo de la aurora (Fondo / Cielo vivo)";
                case 7:
                    if (MotivoSinEstadoExtendido() != null) return MotivoSinEstadoExtendido();
                    if (!lunaOn) return "Necesita: Astro principal en el cielo (Detalles)";
                    if (!lunaActiva) return "Necesita: Estrella viajera con orbitas (Fondo)";
                    return estelaEstelar ? null : "Necesita: Ecos de color de la estrella (Fondo)";
                case 8:
                    if (!lunaOn) return "Necesita: Astro principal en el cielo (Detalles)";
                    return haloLunar ? null : "Necesita: Corona estelar (Fondo / Estrella)";
                default:
                    if (!cieloMedia) return "Necesita: Cielo a media resolución (arriba)";
                    if (!nebulosas) return "Necesita: Nieblas y nebulosas en Medio o Alto (Efectos)";
                    return null;
            }
        }
        private bool PuedeAhorro(int i)
        {
#if ROCOLA_GPU
            if (gpuPanel == null) return false;
            if (i >= 4) return true;
            return i == 0 ? gpuPanel.PuedeCieloMedia : (i == 1 ? gpuPanel.PuedeGranoVineta : gpuPanel.PuedeFondoUnaCapa);   // (J2, como G2: va en la imagen intermedia)
#else
            return false;
#endif
        }

        // LA PROPUESTA CON LOS AHORROS. Pura, como ProponeEscalones (pruebas/banco.cs le da numeros de mentira):
        //  - si ya cabe en la meta alta (el refresco de la pantalla), no se toca nada;
        //  - si no, primero lo que casi no se nota (los ahorros de Performance, el que mas ahorra primero) y solo si no
        //    basta, los escalones de efectos con la regla de siempre;
        //  - si ni con todo llega a la alta, lo mismo para la baja (la mitad: 30 con una pantalla de 60);
        //  - y si tampoco, todo lo que ayuda, y 'meta' lo dice (0).
        // Devuelve el nivel de cada efecto; 'usa' dice que ahorros encender y 'meta' a cual se llega: 2 alta, 1 baja, 0 ninguna.
        internal static int[] PlanDeAhorros(double msBase, double[] ahorros, double[] aMedio, double[] aBajo,
            double objetivoAlto, double objetivoBajo, out bool[] usa, out double msFinal, out int meta)
        {
            int na = (ahorros == null) ? 0 : ahorros.Length, ne = (aMedio == null) ? 0 : aMedio.Length;
            int[] niv = new int[ne];
            for (int i = 0; i < ne; i++) niv[i] = NivAlto;
            usa = new bool[na];
            msFinal = msBase; meta = 2;
            if (msBase <= objetivoAlto) return niv;
            // Los ahorros que de verdad ahorran, del que mas al que menos.
            List<int> orden = new List<int>();
            // Quitar el grano y unirlo a la vineta son alternativas: no sumar dos veces
            // el mismo ahorro ni proponer las dos como ganancias independientes.
            bool sinGranoMejor = na > 10 && ahorros[10] >= ahorros[1] && ahorros[10] > RuidoMs;
            for (int i = 0; i < na; i++)
                if (ahorros[i] > RuidoMs && !(i == 1 && sinGranoMejor)
                    && !(i == 10 && !sinGranoMejor && ahorros[1] > RuidoMs)) orden.Add(i);
            orden.Sort(delegate (int a, int b) { return ahorros[b].CompareTo(ahorros[a]); });
            int[] ultimo = niv; bool[] ultimoUsa = usa; double ultimoMs = msBase;
            for (int tramo = 2; tramo >= 1; tramo--)
            {
                double objetivo = (tramo == 2) ? objetivoAlto : objetivoBajo;
                if (tramo == 1 && msBase <= objetivo) { usa = new bool[na]; msFinal = msBase; meta = 1; return niv; }
                // Solo con los ahorros, los justos.
                bool[] u = new bool[na]; double ms = msBase;
                foreach (int k in orden)
                {
                    if (ms <= objetivo) break;
                    if (u[k]) continue;
                    u[k] = true; ms -= ahorros[k];
                    // El que necesita a otro (el fondo en una capa va dentro del cielo a media resolucion) lo lleva consigo.
                    int r = k < RequiereAhorro.Length ? RequiereAhorro[k] : -1;
                    if (r >= 0 && r < na && !u[r]) { u[r] = true; ms -= Math.Max(0.0, ahorros[r]); }
                }
                if (ms <= objetivo) { usa = u; msFinal = ms; meta = tramo; return niv; }
                // Con todos los ahorros, y los escalones que hagan falta.
                bool[] todos = new bool[na]; double conTodos = msBase;
                foreach (int k in orden)
                {
                    if (!todos[k]) { todos[k] = true; conTodos -= ahorros[k]; }
                    int r = k < RequiereAhorro.Length ? RequiereAhorro[k] : -1;
                    if (r >= 0 && r < na && !todos[r]) { todos[r] = true; conTodos -= Math.Max(0.0, ahorros[r]); }
                }
                double fin;
                int[] escalones = ProponeEscalonesMs(aMedio, aBajo, conTodos, objetivo, out fin);
                if (fin <= objetivo) { usa = todos; msFinal = fin; meta = tramo; return escalones; }
                ultimo = escalones; ultimoUsa = todos; ultimoMs = fin;
            }
            usa = ultimoUsa; msFinal = ultimoMs; meta = 0;
            return ultimo;
        }

        // Las seis pantallas donde la rocola pasa su vida. Ya no son fotos fijas: cada una lleva dentro lo
        // que de verdad hace la gente en ella.
        private const int EscPagina = 0, EscLetra = 1, EscBuscador = 2, EscDisco = 3, EscAtraccion = 4, EscReposo = 5;
        private static readonly string[] NombreEscena = {
            "Pasando de pagina", "Cambiando de letra", "Escribiendo en el buscador",
            "Entrando a discos", "Pantalla de atraccion", "Estado extendido" };
        private const int MsPorEscena = 2000;    // lo que dura la medida de cada pantalla
        private const int MsPorEscalon = 1200;   // ... y la de cada escalon de efecto (la pantalla ya esta puesta)
        private const int MsCalentando = 350;    // los primeros no cuentan: una pantalla nueva sube texturas

        // LO QUE CUESTA UN CUADRO, para comparar. Con el monitor suelto, lo que tarda de verdad de un cuadro al siguiente
        // (procesador, tarjeta y musica). Si no se pudo soltar, lo de antes: lo que gasta el procesador en armarlo.
        private double CosteDe(EscenaMedida m)
        {
            if (m == null) return 0;
            return (bancoSinEspera && m.SinEspera && m.MsCuadro > 0) ? m.MsCuadro : m.MsTrabajo;
        }
        // LO QUE FRENA, en palabras: donde se va el cuadro tipico de la pantalla que peor va.
        private static string QueFrena(EscenaMedida m)
        {
            if (m == null) return "";
            if (!m.SinEspera || m.MsCuadro <= 0)
                return "Sin soltar el monitor: solo se ve el procesador (" + m.MsTrabajo.ToString("0.0") + " ms).";
            double c = Math.Max(0.01, m.MsCuadro);
            string de = " ms de cada " + c.ToString("0.0") + ".";
            if (m.MsEspera >= 0.35 * c) return "Frena la tarjeta gráfica: espera " + m.MsEspera.ToString("0.0") + de;
            if (m.MsFuera >= 0.35 * c) return "Frenan la música y los mensajes: " + m.MsFuera.ToString("0.0") + de;
            return "Frena el procesador al armar el cuadro: " + m.MsProcesador.ToString("0.0") + de;
        }

#if ROCOLA_GPU
        private int pasoEsc;                       // por donde va la pantalla que se mide (que letra, que pagina...)
        private bool bancoPuseYoLaCancion;         // si la cancion la puso el medidor: entonces es suya para pararla
        // Cada cuanto se da un paso de la pantalla. El de pagina va a 180 ms A PROPOSITO: la animacion de
        // pasar dura 230, asi que se la interrumpe a si misma, que es exactamente lo que pasa cuando alguien
        // machaca el boton. Lo demas va al ritmo al que lo haria una persona con prisa.
        private static readonly int[] PasoEscenaMs = { 180, 420, 150, 380, 0, 0 };

        // UN PULSO DE MUSICA DE MENTIRA, para cuando NO se pudo poner ninguna cancion. Con musica de verdad
        // esto no se llama: los niveles salen de la cancion, que es lo suyo.
        private void PulsoDeMentira()
        {
            audioLevel = 0.85f;
            levLo = 0.90f; levMid = 0.72f; levHi = 0.80f;
            for (int b = 0; b < SpecBands; b++)
                specVis[b] = 0.55f + 0.40f * (float)Math.Sin(b * 0.7 + phase);
            auroraPres = 1f;
        }

        // UN PASO de la pantalla que se esta midiendo: lo que haria la persona que la esta usando.
        private void PasoDeEscena(int escena)
        {
            try
            {
                pasoEsc++;
                switch (escena)
                {
                    case EscPagina: NextPage(); break; // paginas distintas, no alternar dos ya calientes
                    case EscLetra: ChangeLetter(((pasoEsc & 7) < 4) ? 1 : -1); break;
                    case EscBuscador:
                        // Escribe una palabra y la borra, sin parar. Cada letra rehace la lista de resultados
                        // Y vuelve a subir la textura de la pantalla ENTERA a la tarjeta: es lo mas caro que
                        // hace la rocola, y por eso esta aqui.
                        if (searchOverlay == null) break;
                        int k = pasoEsc % 16;
                        if (k < 8) searchOverlay.TypeChar("SABADO"[k % 6]);
                        else searchOverlay.Backspace();
                        break;
                    case EscDisco:
                        if (panelSongs != null && panelSongs.Visible) BackToAlbums();
                        else
                        {
                            List<Album> lista = CurrentList();
                            if (lista != null && lista.Count > 0)
                            {
                                int gi = selAlbumIndex; if (gi < 0 || gi >= lista.Count) gi = 0;
                                EnterAlbum(lista[gi]);
                            }
                        }
                        break;
                }
            }
            catch { }
        }

        // EL BUCLE. Pide los cuadros el mismo -medir ocurre dentro de una pulsacion, o sea con el bucle de
        // mensajes parado, asi que esperar a que dibuje solo seria esperar sentado- y ADEMAS deja correr los
        // mensajes entre uno y otro. Las dos cosas hacen falta, y la segunda es la que hace que esto valga:
        // de ese bucle de mensajes come el audio, y si no corre, la cancion se queda sin colchon y su trabajo
        // -que es el que de verdad compite con el dibujo, en el mismo hilo- NO ENTRARIA EN LA CUENTA. El
        // numero saldria bueno y falso.
        //
        // El reloj de las animaciones se adelanta A SU RITMO (uno cada 42 ms de reloj de pared, los de
        // siempre) y con el temporizador de verdad PARADO: si se dispararan los dos, la rocola creeria que va
        // al doble de velocidad y rehariamos la textura de la interfaz el doble de veces que en la vida real.
        private void CorreEscena(int escena, int ms, out int cuadros, out int msReales)
        {
            cuadros = 0; msReales = 1;
            if (gpuPanel == null || !gpuPanel.Visible) return;
            int t0 = Environment.TickCount, ultTick = t0 - 42, ultPaso = t0;
            int paso = PasoEscenaMs[escena];
            int calentamiento = escena == EscPagina ? 0 : escena == EscReposo && !gpuPanel.EstadoExtendidoAsentado ? 2200 : MsCalentando;
            bool contando = false;
            int tCuenta = t0;
            while (true)
            {
                int ahora = Environment.TickCount;
                int va = ahora - t0;
                if (va >= calentamiento + ms) break;
                if (!contando && va >= calentamiento)
                {
                    contando = true; tCuenta = ahora; cuadros = 0;
                    gpuPanel.ReiniciaMedida();   // lo de calentar no cuenta
                }
                if (ahora - ultTick >= 42) { ultTick = ahora; try { AnimTimer_Tick(null, EventArgs.Empty); } catch { } }
                if (escena == EscPagina) paso = va < 1500 ? 600 : 180; // paso lento y rafaga en la misma medida
                if (paso > 0 && ahora - ultPaso >= paso) { ultPaso = ahora; PasoDeEscena(escena); }
                if (!bancoConMusica) PulsoDeMentira();   // sin cancion, un latido de mentira; con ella, el suyo
                if (escena == EscReposo) gpuPanel.IdleExpandTarget = true;
                bool presentado = gpuPanel.DibujaUnCuadro();
                if (contando && presentado) cuadros++;
                PantallaRocola.Bombea();   // de aqui come el audio: sin esto la musica no entraria en la cuenta; EN LINUX: todo lo pendiente de la pantalla nativa, sin Libre (en XP, Application.DoEvents)
            }
            msReales = Environment.TickCount - tCuenta;
            if (msReales < 1) msReales = 1;
        }
        // Unos cuadros sin contar, tras soltar el monitor: el primero reinicia el dispositivo con la espera nueva.
        private void CalientaMedida(int ms)
        {
            int t0 = Environment.TickCount, ultTick = t0 - 42;
            while (unchecked(Environment.TickCount - t0) < ms)
            {
                int ahora = Environment.TickCount;
                if (ahora - ultTick >= 42) { ultTick = ahora; try { AnimTimer_Tick(null, EventArgs.Empty); } catch { } }
                if (!bancoConMusica) PulsoDeMentira();
                gpuPanel.DibujaUnCuadro();
                PantallaRocola.Bombea();   // EN LINUX: todo lo pendiente de la pantalla nativa, sin Libre (en XP, Application.DoEvents)
            }
        }

        private EscenaMedida MideEscena(int escena)
        {
            EscenaMedida m = new EscenaMedida();
            m.Nombre = NombreEscena[escena]; m.MsTrabajo = 0.0; m.Fps = 0;
            return MideEscena(escena, escena == EscPagina ? 4500 : MsPorEscena, m);
        }
        private EscenaMedida MideEscena(int escena, int ms, EscenaMedida m)
        {
            if (gpuPanel == null || !gpuPanel.Visible)
                throw new InvalidOperationException("El panel GPU no esta disponible; medicion no valida");
            int cuadros, msReales;
            CorreEscena(escena, ms, out cuadros, out msReales);
            if (escena == EscReposo && !gpuPanel.EstadoExtendidoAsentado)
                throw new InvalidOperationException("No se pudo abrir el estado extendido; medicion no valida");
            if (gpuPanel.FallosMedidos != 0 || cuadros == 0)
                throw new InvalidOperationException("La GPU no presento todos los cuadros; medicion no valida");
            m.MsTrabajo = gpuPanel.MsTrabajo;
            m.P95 = coverGovernor.Percentile(.95); m.P99 = coverGovernor.Percentile(.99);
            m.Lentos = coverGovernor.SlowFrames; m.PaginasListas = coverGovernor.CompletedPages;
            m.PaginasSolicitadas = coverGovernor.StartedPages;
            m.PortadasMs = coverGovernor.WorstPageMs;
            // Cuadros cuyo Present acepto el controlador, contados con el reloj de pared: con la musica
            // peleando por el mismo hilo, este numero es lo que se siente. El de arriba (ms de trabajo) dice
            // otra cosa distinta: margen de trabajo. No es una medicion de fotones ni latencia del monitor.
            m.Fps = (int)(cuadros * 1000L / msReales);
            // Y donde se va el cuadro tipico (PerformanceGpu.cs / MedidaFluidezGpu.cs).
            double intervalo, preparar, dibujar, presentar, fuera, p95;
            gpuPanel.Medianas(out intervalo, out preparar, out dibujar, out presentar, out fuera, out p95);
            m.MsCuadro = intervalo; m.P95Cuadro = p95; m.MsProcesador = preparar + dibujar;
            m.MsEspera = presentar; m.MsFuera = fuera;
            gpuPanel.ColasDeCuadro(out m.P99Cuadro, out m.MaxCuadro);
            m.Pedidos = gpuPanel.PedidosPorCuadro; m.Envios = gpuPanel.EnviosPorCuadro; m.Pantallas = gpuPanel.PantallasPorCuadro;
            m.SinEspera = gpuPanel.SinEspera;
            Diag("medida " + m.Nombre + ": p95=" + m.P95Cuadro.ToString("0.0") + " p99=" + m.P99Cuadro.ToString("0.0")
                + " max=" + m.MaxCuadro.ToString("0.0") + " ms"   // ROCOLA OS g608: (XP) + " max=" + m.MaxCuadro.ToString("0.0") + " ms; repaso_pendiente=" + System.Threading.Thread.VolatileRead(ref preScanLeft) — sin el repaso de fondo de XP (se borro el 28-11-2026)
                + "; miniaturas_pendientes=" + minisPendientes);
            return m;
        }
        private double MideCoste(int escena, int ms) { return CosteDe(MideEscena(escena, ms, new EscenaMedida())); }
#else
        // Sin tarjeta grafica no hay nada que cronometrar: estas pantallas no se dibujan por ese camino. Se
        // devuelven los campos a cero -y se ASIGNAN, para que el compilador no avise de campos que nadie
        // escribe- y la pagina ya dice, en su sitio, por que aqui no hay numeros.
        private EscenaMedida MideEscena(int escena)
        {
            EscenaMedida m = new EscenaMedida();
            m.Nombre = NombreEscena[escena]; m.MsTrabajo = 0.0; m.Fps = 0;
            m.MsCuadro = m.P95Cuadro = m.MsProcesador = m.MsEspera = m.MsFuera = 0; m.Pedidos = m.Envios = m.Pantallas = 0; m.SinEspera = false;
            return m;
        }
#endif

        // ---------------------------------------------------------------------------------------------
        //  EL MEDIDOR
        // ---------------------------------------------------------------------------------------------
        //  Pone una cancion, mide las portadas como siempre (con el monitor), y despues SUELTA EL MONITOR:
        //  recorre las seis pantallas EN MOVIMIENTO viendo lo que cuesta de verdad cada cuadro, se queda con
        //  la peor y, contra esa:
        //   1. si ya cabe en el refresco de la pantalla (60), no prueba nada mas;
        //   2. prueba los ahorros de Performance uno a uno, cada uno ENTRE DOS medidas sin el (lo que tiembla
        //      la maquina entre una y otra es el ruido: un ahorro mas chico que eso no cuenta);
        //   3. solo si con ellos no basta, mide los escalones de efectos (con los ahorros puestos);
        //   4. arma la propuesta (PlanDeAhorros): primero 60, si no 30;
        //   5. y la COMPRUEBA: la pone, mide otra vez la peor pantalla y lo apunta. Los ahorros no siempre se
        //      suman (si frena el procesador, aliviar la tarjeta no da nada): lo comprobado es lo que vale.
        //  Al acabar deja la rocola donde estaba, monitor incluido.
        //
        //  NO GUARDA NADA Y NO APLICA NADA: solo rellena lo medido y la propuesta. (La bateria lo vigila:
        //  si algun dia esta funcion llamara a SaveConfigPrefs, se pondria roja.)
        // ---------------------------------------------------------------------------------------------
        private void MideRendimiento()
        {
            // Todo a cero primero: volver a medir no puede dejar ni un numero de la vez anterior asomando.
            bancoEscenas = new List<EscenaMedida>();
            bancoPortadas = null;
            bancoPropuesta = null; bancoError = null;
            bancoConGpu = false; bancoConMusica = false;
            bancoPeor = ""; bancoMsPeor = 0.0; bancoFpsPeor = 0; bancoTope = 0; bancoFpsPropuesta = 0;
            bancoSinEspera = false; bancoHz = 60; bancoObjetivoAlto = bancoObjetivoBajo = 0;
            bancoAhorros = null; bancoUsaAhorro = null; bancoMetaLograda = 0; bancoMsComprobado = -1; bancoPeorId = -1;
            bancoFrena = ""; bancoEfectosMedidos = false;
#if ROCOLA_GPU
            bancoPuseYoLaCancion = false;
            if (gpuPanel == null || !gpuEnabled || !gpuPanel.Visible) return;
            bancoConGpu = true;
            bancoTope = gpuPanel.TopeFpsReal;
            bancoHz = gpuPanel.RefrescoHz;
            bancoObjetivoAlto = ObjetivoMs(bancoHz);
            bancoObjetivoBajo = ObjetivoMs(Math.Max(24, bancoHz / 2));

            // COMO ESTABA TODO, para dejarlo igual pase lo que pase.
            bool bkBuscador = searchOpen, bkAtraccion = attractOn;
            bool bkDisco = (panelSongs != null && panelSongs.Visible);
            char bkLetra = currentLetter; int bkPag = page, bkSel = selAlbumIndex;
            EfectoGrafico[] ef = Efectos();
            int[] bkNiv = new int[ef.Length];
            for (int i = 0; i < ef.Length; i++) bkNiv[i] = LeeNivel(ef[i].Clave);
            bool[] bkAhorro = new bool[NombreAhorro.Length];
            for (int i = 0; i < bkAhorro.Length; i++) bkAhorro[i] = LeeAhorro(i);
            for (int i = 0; i < ef.Length; i++) { ef[i].Medido = false; ef[i].AhorroMedio = ef[i].AhorroBajo = 0.0; }
            animTimer.Stop();   // durante la medida el reloj de animaciones lo lleva CorreEscena, a mano
            try
            {
                // ---- LA MUSICA ----
                // Si ya hay algo sonando se usa ESO: es la carga de verdad y ademas es la cancion de un
                // cliente que la pago, asi que ni se para ni se le toca el volumen. Solo si no hay nada se
                // pone una, y MUDA: sale callada del final de la cadena (CallaSiEsMedida, SalidaSonido.cs), asi
                // que hace exactamente el mismo trabajo -descomprimir el MP3, el DSEE, el nivelado, los graves,
                // el limitador- sin tocar ningun volumen de Windows. Se mide igual de duro y no se le suelta
                // medio minuto de ruido al local.
                if (nowPlaying != null) bancoConMusica = output != null; // no reemplazar una cancion aun abriendo
                else if (tracks.Count > 0)
                {
                    try
                    {
                        PlayTrackForMeasurement(tracks[new Random().Next(tracks.Count)]);
                        if (output != null) { bancoConMusica = true; bancoPuseYoLaCancion = true; }
                    }
                    catch { bancoConMusica = false; }
                }
                if (bkBuscador) CloseSearch();
                if (bkAtraccion) ExitAttract();
                if (panelSongs != null && panelSongs.Visible) BackToAlbums();

                // ---- LAS PORTADAS, con el monitor de siempre: su historial compara perfiles medidos asi ----
                try
                {
                    for (int i = 0; i < ef.Length; i++) PonNivel(ef[i].Clave, NivAlto);
                    // Mismo comienzo en cada comparacion; no borrar caches ni interrumpir el audio.
                    currentLetter = bkLetra; page = bkPag; selAlbumIndex = bkSel; RefreshAlbums();
                    int measuredProfile = caratulasCarga, measuredWidth = gpuPanel.Width, measuredHeight = gpuPanel.Height;
                    DateTime measuredTime = DateTime.Now;
                    bancoPortadas = MideEscena(EscPagina);
                    if (caratulasCarga != measuredProfile || gpuPanel.Width != measuredWidth || gpuPanel.Height != measuredHeight)
                        throw new InvalidOperationException("Cambio el perfil o la resolucion durante la medida; vuelve a medir.");
                    bancoPortadas.PerfilCarga = measuredProfile; bancoPortadas.Ancho = measuredWidth; bancoPortadas.Alto = measuredHeight;
                    bancoPortadas.Inicio = bkLetra + "/" + (bkPag + 1); bancoPortadas.Hora = measuredTime;
                    bancoPortadas.MusicaReal = bancoConMusica;
                    bancoPortadas.PreviasGpu = coverGovernor.ReadyAtFirstSeen; bancoPortadas.VistasGpu = coverGovernor.SeenCovers;
                    RegisterCoverMeasurement(bancoPortadas);
                }
                finally { for (int i = 0; i < ef.Length; i++) PonNivel(ef[i].Clave, bkNiv[i]); }

                // ---- EL MONITOR, SUELTO: desde aqui se ve lo que cuesta de verdad cada cuadro ----
                gpuPanel.CuentaArea = true;
                bancoSinEspera = gpuPanel.PideSinEspera(true);
                CalientaMedida(400);
                currentLetter = bkLetra; page = bkPag; selAlbumIndex = bkSel; RefreshAlbums();

                // ---- LAS CINCO PANTALLAS ----
                bancoEscenas.Add(MideEscena(EscPagina));
                bancoEscenas.Add(MideEscena(EscLetra));
                OpenSearch();
                bancoEscenas.Add(MideEscena(EscBuscador));
                CloseSearch();
                bancoEscenas.Add(MideEscena(EscDisco));
                if (panelSongs != null && panelSongs.Visible) BackToAlbums();
                EnterAttract();
                bancoEscenas.Add(MideEscena(EscAtraccion));
                ExitAttract();
                if (nowPlaying != null && !nowPlaying.IsVideo)
                {
                    PonEscena(EscReposo);
                    try { bancoEscenas.Add(MideEscena(EscReposo)); }
                    finally { QuitaEscena(EscReposo); }
                }

                // EL PEOR MANDA: incluir el estado extendido, aunque las demas pantallas vayan sobradas.
                EscenaMedida peor = null; int peorId = 0;
                for (int i = 0; i < bancoEscenas.Count; i++)
                    if (CosteDe(bancoEscenas[i]) > 0.0 && (peor == null || CosteDe(bancoEscenas[i]) > CosteDe(peor)))
                    { peor = bancoEscenas[i]; peorId = i; }
                if (peor == null) throw new InvalidOperationException("No se obtuvieron cuadros validos");
                bancoPeor = peor.Nombre; bancoPeorId = peorId; bancoMsPeor = CosteDe(peor); bancoFpsPeor = peor.Fps;
                bancoFrena = QueFrena(peor);

                // ---- LO QUE AHORRA CADA COSA, CONTRA ESA PANTALLA ----
                PonEscena(peorId);
                double base0 = MideCoste(peorId, MsPorEscalon);
                bancoAhorros = new double[NombreAhorro.Length];
                for (int i = 0; i < bancoAhorros.Length; i++) bancoAhorros[i] = double.NaN;
                if (base0 > bancoObjetivoAlto)
                {
                    // Cada ahorro ENTRE DOS medidas sin el: la diferencia entre esas dos es lo que tiembla la maquina.
                    double antes = base0;
                    for (int i = 0; i < bancoAhorros.Length; i++)
                    {
                        if (bkAhorro[i]) { bancoAhorros[i] = 0.0; continue; }       // ya estaba puesto: esta en la cuenta
                        if (!PuedeAhorro(i)) { bancoAhorros[i] = -1.0; continue; }  // esta tarjeta no puede
                        // El que va encima de otros (G2, sobre los dos primeros) se mide con esos puestos: lo que ahorra DE MAS.
                        int[] sobre = i < AhorroSobre.Length ? AhorroSobre[i] : null;
                        if (sobre != null)
                        {
                            foreach (int j in sobre) if (PuedeAhorro(j)) PonAhorro(j, true);
                            antes = MideCoste(peorId, MsPorEscalon);
                        }
                        PonAhorro(i, true);
                        double con = MideCoste(peorId, MsPorEscalon);
                        bool pudo = PuedeAhorro(i);   // pudo descubrir al usarlo que no le sale
                        PonAhorro(i, false);
                        double despues = MideCoste(peorId, MsPorEscalon);
                        double ruido = Math.Abs(antes - despues), ahorro = (antes + despues) / 2.0 - con;
                        bancoAhorros[i] = !pudo ? -1.0 : (ahorro > Math.Max(RuidoMs, ruido) ? ahorro : 0.0);
                        antes = despues;
                        if (sobre != null)
                        {
                            foreach (int j in sobre) PonAhorro(j, bkAhorro[j]);
                            if (i + 1 < bancoAhorros.Length) antes = MideCoste(peorId, MsPorEscalon);
                        }
                    }
                    double conAhorros = base0;
                    for (int i = 0; i < bancoAhorros.Length; i++) if (bancoAhorros[i] > 0) conAhorros -= bancoAhorros[i];
                    // Los escalones de efectos SOLO si los ahorros no bastan, y medidos con ellos puestos.
                    if (conAhorros > bancoObjetivoAlto)
                    {
                        for (int i = 0; i < bancoAhorros.Length; i++) if (bancoAhorros[i] > 0) PonAhorro(i, true);
                        double baseEf = MideCoste(peorId, MsPorEscalon);
                        for (int i = 0; i < ef.Length; i++)
                        {
                            int nivAntes = LeeNivel(ef[i].Clave);
                            ef[i].AhorroMedio = 0.0; ef[i].AhorroBajo = 0.0; ef[i].Medido = true;
                            if (nivAntes <= NivBajo) continue;   // ya estaba abajo del todo: no hay escalon que dar
                            PonNivel(ef[i].Clave, NivMedio);
                            double conMedio = MideCoste(peorId, MsPorEscalon);
                            PonNivel(ef[i].Clave, NivBajo);
                            double conBajo = MideCoste(peorId, MsPorEscalon);
                            PonNivel(ef[i].Clave, nivAntes);
                            double a1 = baseEf - conMedio, a2 = conMedio - conBajo;
                            ef[i].AhorroMedio = (a1 > 0.0) ? a1 : 0.0;
                            ef[i].AhorroBajo = (a2 > 0.0) ? a2 : 0.0;
                        }
                        bancoEfectosMedidos = true;
                        for (int i = 0; i < bancoAhorros.Length; i++) PonAhorro(i, bkAhorro[i]);
                    }
                }

                // ---- LA PROPUESTA. Sale de lo medido y de nada mas. ----
                double[] am = new double[ef.Length], ab = new double[ef.Length], ah = new double[bancoAhorros.Length];
                for (int i = 0; i < ef.Length; i++) { am[i] = ef[i].AhorroMedio; ab[i] = ef[i].AhorroBajo; }
                for (int i = 0; i < ah.Length; i++) ah[i] = bancoAhorros[i] > 0 ? bancoAhorros[i] : 0.0;
                bool[] usa; double msFinal; int meta;
                bancoPropuesta = PlanDeAhorros(base0, ah, am, ab, bancoObjetivoAlto, bancoObjetivoBajo, out usa, out msFinal, out meta);
                bancoUsaAhorro = usa; bancoMetaLograda = meta;
                bancoFpsPropuesta = FpsDe(msFinal, 0);

                // ---- Y SE COMPRUEBA, puesta de verdad ----
                bool cambia = false;
                for (int i = 0; i < ef.Length; i++) if (bancoPropuesta[i] != LeeNivel(ef[i].Clave)) cambia = true;
                for (int i = 0; i < usa.Length; i++) if (usa[i] && !bkAhorro[i]) cambia = true;
                if (cambia)
                {
                    for (int i = 0; i < ef.Length; i++) PonNivel(ef[i].Clave, bancoPropuesta[i]);
                    for (int i = 0; i < usa.Length; i++) if (usa[i]) PonAhorro(i, true);
                    bancoMsComprobado = MideCoste(peorId, MsPorEscena);
                    for (int i = 0; i < ef.Length; i++) PonNivel(ef[i].Clave, bkNiv[i]);
                    for (int i = 0; i < bkAhorro.Length; i++) PonAhorro(i, bkAhorro[i]);
                }
                else bancoMsComprobado = base0;
                QuitaEscena(peorId);
            }
            catch (Exception ex) { bancoPropuesta = null; bancoError = ex.Message; LogError("Medicion de GPU no valida", ex); }
            finally
            {
                // La rocola vuelve donde estaba, truene lo que truene por el camino: niveles, ahorros y el monitor.
                if (bancoReposoActivo) QuitaEscena(EscReposo);
                for (int i = 0; i < ef.Length; i++) PonNivel(ef[i].Clave, bkNiv[i]);
                for (int i = 0; i < bkAhorro.Length; i++) if (LeeAhorro(i) != bkAhorro[i]) PonAhorro(i, bkAhorro[i]);
                try { gpuPanel.CuentaArea = false; gpuPanel.PideSinEspera(false); } catch { }
                try
                {
                    // SOLO SE PARA LA QUE PUSO EL MEDIDOR. Si ya sonaba algo, es de alguien que lo pago.
                    if (bancoPuseYoLaCancion) DisposePlaybackNow();
                    if (searchOpen && !bkBuscador) CloseSearch();
                    if (panelSongs != null && panelSongs.Visible && !bkDisco) BackToAlbums();
                    if (attractOn && !bkAtraccion) ExitAttract();
                    currentLetter = bkLetra; page = bkPag; selAlbumIndex = bkSel;
                    RefreshAlbums();
                    if (bkAtraccion && !attractOn) EnterAttract();
                    else if (bkBuscador && !searchOpen) OpenSearch();
                }
                catch { }
                animTimer.Start();
            }
#endif
        }

#if ROCOLA_GPU
        // Deja puesta la pantalla que toca medir (y la quita despues). Sale aparte porque el coste de cada
        // escalon se mide varias veces sobre la MISMA pantalla.
        private bool bancoReposoActivo, bancoReposoTargetAnterior;
        private void PonEscena(int escena)
        {
            pasoEsc = 0;
            if (escena == EscBuscador) OpenSearch();
            else if (escena == EscAtraccion) EnterAttract();
            else if (escena == EscReposo && gpuPanel != null)
            {
                if (!bancoReposoActivo) { bancoReposoTargetAnterior = gpuPanel.IdleExpandTarget; }
                bancoReposoActivo = true; AplicaEfectosGpu(); gpuPanel.IdleExpandTarget = true;
            }
        }
        private void QuitaEscena(int escena)
        {
            if (escena == EscBuscador) { if (searchOpen) CloseSearch(); }
            else if (escena == EscAtraccion) { if (attractOn) ExitAttract(); }
            else if (escena == EscReposo && bancoReposoActivo)
            {
                bancoReposoActivo = false; AplicaEfectosGpu();
                if (gpuPanel != null) gpuPanel.IdleExpandTarget = bancoReposoTargetAnterior;
            }
            else if (panelSongs != null && panelSongs.Visible) BackToAlbums();
        }
#endif

        private bool diagEnMarcha = false;       // el diagnostico completo esta corriendo (la atraccion no entra sola mientras tanto)
        private bool diagCancelado;      // el ultimo diagnostico se cancelo porque alguien toco la rocola: la ventana de ajustes NO se reabre
        private PlayItem diagMuda = null;       // la cancion MUDA que puso el diagnostico (nunca una de un cliente); null = ninguna
        private bool EsMudaDiag(PlayItem it) { return diagMuda != null && object.ReferenceEquals(it, diagMuda); }
        private string diagResumen = "";   // el resumen de dos renglones del ultimo diagnostico completo de esta sesion (y el informe que dejo)

        // El diagnostico completo. No es una preferencia: ni se guarda ni lleva interruptor. Con tarjeta grafica lo hace
        // Form1.DiagnosticoCompleto.cs; sin ella solo dice por que no hay nada que medir.
        private void DiagnosticoCompletoF3()
        {
#if ROCOLA_GPU
            CorreDiagnosticoGpu();
#else
            diagResumen = "No se hizo el diagnostico: esta rocola dibuja SIN tarjeta grafica.\nSin ella no hay nada que medir por este camino.";
#endif
        }

        // Cual de los tres pasos esta puesto ahora mismo, para cada perilla.
        private int cual1() { return (portadaManda < 0.35f) ? 0 : (portadaManda > 0.75f ? 2 : 1); }
        private int cual2() { return (cieloAzul < 0.52f) ? 0 : (cieloAzul > 0.85f ? 2 : 1); }
        private int cual3() { return (cieloCorte > 0.50f) ? 0 : (cieloCorte < 0.36f ? 2 : 1); }

        // LOS CUATRO DE GOLPE (0 Bajo, 1 Medio, 2 Alto, 3 Performance). Alto es la pantalla de siempre; los demas llevan los
        // ahorros que casi no se notan, y Performance los lleva con los efectos en Alto.
        private void AplicaPresetGrafico(int preset)
        {
            EfectoGrafico[] ef = Efectos();
            int nivel = preset >= NivAlto ? NivAlto : preset;
            foreach (EfectoGrafico e in ef) PonNivel(e.Clave, nivel);
            bool ahorros = preset != NivAlto;
            PonAhorros(ahorros);
            if (ahorros) estrellaEspejo = false;   // E5 cuesta algo de tarjeta: Performance, Medio y Bajo lo apagan (PulidoGpu.cs)
            AplicaEfectosGpu();
        }

        // LA PROPUESTA EN PALABRAS: que se enciende, que se baja, a que llega y lo que dio al comprobarla.
        private string TextoPropuesta()
        {
            if (bancoPropuesta == null) return "";
            EfectoGrafico[] ef = Efectos();
            string[] nomNivel = { "bajo", "medio", "alto" };
            List<string> cosas = new List<string>();
            if (bancoUsaAhorro != null)
            {
                bool a0 = bancoUsaAhorro.Length > 0 && bancoUsaAhorro[0] && !LeeAhorro(0);
                bool a1 = bancoUsaAhorro.Length > 1 && bancoUsaAhorro[1] && !LeeAhorro(1);
                bool a2 = bancoUsaAhorro.Length > 2 && bancoUsaAhorro[2] && !LeeAhorro(2);
                bool a3 = bancoUsaAhorro.Length > 3 && bancoUsaAhorro[3] && !LeeAhorro(3);
                if (a0 && a1 && a2 && a3) cosas.Add("cielo Performance");
                else
                {
                    if (a0) cosas.Add("cielo a media resolución");
                    if (a1) cosas.Add("grano y viñeta juntos");
                    if (a2) cosas.Add("fondo en una sola capa");
                    if (a3) cosas.Add("cielo a un cuarto");
                }
            }
            if (bancoUsaAhorro != null)
                for (int i = 4; i < bancoUsaAhorro.Length && i < NombreAhorro.Length; i++)
                    if (bancoUsaAhorro[i] && !LeeAhorro(i)) cosas.Add(NombreAhorro[i]);
            int efectos = 0, nombrados = 0;
            for (int i = 0; i < ef.Length && i < bancoPropuesta.Length; i++)
            {
                if (bancoPropuesta[i] == LeeNivel(ef[i].Clave)) continue;
                efectos++;
                if (nombrados < 2) { cosas.Add(ef[i].Nombre.ToLower() + " a " + nomNivel[bancoPropuesta[i]]); nombrados++; }
            }
            if (efectos > nombrados) cosas.Add((efectos - nombrados) + " efecto(s) más");
            int bajo = Math.Max(24, bancoHz / 2);
            if (cosas.Count == 0)
            {
                if (bancoMsPeor <= bancoObjetivoAlto)
                    return "Nada que cambiar: la pantalla que peor va da " + FpsDe(bancoMsPeor, 0) + " cuadros por segundo y esta"
                         + " pantalla muestra " + bancoHz + ".";
                return "Nada que cambiar: " + bancoHz + " no se alcanza ni bajándolo todo, y " + bajo
                     + " estables ya los da (" + FpsDe(bancoMsPeor, 0) + ").";
            }
            string que = string.Join(", ", cosas.ToArray());
            string meta = bancoMetaLograda == 2 ? "Con eso llega a " + bancoHz + "."
                        : bancoMetaLograda == 1 ? bancoHz + " no se alcanza ni bajándolo todo; con eso, " + bajo + " estables."
                        : "Ni bajándolo todo llega a " + bajo + ": este equipo no da para más.";
            string comprobado = bancoMsComprobado > 0
                ? " Comprobado: " + FpsDe(bancoMsComprobado, 0) + " cuadros/s (antes " + FpsDe(bancoMsPeor, 0)
                  + "; la cuenta daba " + bancoFpsPropuesta + ")."
                : "";
            return "Poner " + que + ". " + meta + comprobado;
        }
    }
}
