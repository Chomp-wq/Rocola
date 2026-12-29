// ROCOLA OS (ventana unica de ajustes): LA SECCION «CIELO» (la maqueta, S[4]; REDISENO_AJUSTES/PROPUESTA.md; con lo hecho el 1-12-2026: la luna de verdad,
// las lunas especiales y las nebulosas que siguen la musica, de ahi la quinta pestana). Cada mando hace lo mismo que el suyo de Ctrl+F4 -> Imagen
// (RocolaOs.VentanaImagen*.cs, RocolaOs.AuroraVibraHoja.cs) o de Ctrl+F3 (Fondo, Colores, Detalles: Rendimiento.cs): la misma clave o variable y los mismos efectos.
//   DIA Y NOCHE          cielo (funcion), sol, la luna (tres estados: luna_camino + luna_del_cielo= de XP), luna_real, nubes; lunas_especiales y luna_sangre_rojo
//                        (NUEVOS en la ventana: hasta hoy sin mando); la ciudad del bar (ciudad_bar, bar_lat, bar_lon) y su hoja interior con las 41 ciudades.
//   AURORA Y NEBULOSAS   aurora_vibra (funcion), reflejo_aurora=; nebulosas_musica, nebulosas_reaccion, nebulosas_fuerza; la estrella (luna=, estrella_3d=, luna_activa=);
//                        «De día»: aurora_dia (la 52) y fiesta_dia (la 55: los adornos de las fiestas junto al horizonte de dia como de noche).
//   CLIMA Y FIESTAS      clima (funcion), tormenta, clima_escaparate, el clima de ahora; fiestas (funcion), fuegos, fechas_propias, y la lista de rocola_fechas.txt
//                        (RocolaOs.VentanaImagenFechas.cs: agregar cumpleanos, aniversario o luna de sangre, quitar).
//   COLORES              fondo_portada=, portada_manda=, cielo_azul=, cielo_negro=, cielo_aire= (con las mismas opciones y valores de hoy).
//   PROBAR               «Ver como se veria» (RocolaOsCielo.VerComo): hora, fecha, clima, 30 s, sin guardar nada (cierra la ventana para que se vea).
// Las cuatro funciones (cielo, fiestas, clima) y aurora_vibra / letra_cielo se deciden una vez por arranque: el interruptor se guarda al momento y el
// renglon dice en ambar «Empieza al reabrir la rocola.» o «Se quita al reabrir la rocola.» (UnicaB.Funcion). Lo que depende de una funcion apagada va en gris.
// FIJO y SIN MANDO (lista F5 de la propuesta; no se escriben ni se fuerzan aqui): cielo_sol, estrellas_anochecer, horizonte_hora; aurora_fiesta, horizonte_fiesta,
// fugaz_fiesta, escaparate_fiesta; lluvia, neblina; y las nebulosas de XP (nebulosas, nebulosas_cine, cielo_profundo, nieblas).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly Color unicaCAqua = Color.FromArgb(140, 220, 232), unicaCRosa = Color.FromArgb(255, 150, 190), unicaCAmbar = Color.FromArgb(255, 196, 120),
            unicaCVerde2 = Color.FromArgb(120, 230, 165), unicaCLila2 = Color.FromArgb(178, 152, 255), unicaCAzul2 = Color.FromArgb(120, 190, 255);

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraCielo()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "cielo", Nombre = "Cielo", Orden = 50, Color = unicaCAqua,
                Subtitulo = "El fondo de la rocola: la hora, el clima y las fiestas.",
                Pestanas = new[] { "Día y noche", "Aurora y nebulosas", "Clima y fiestas", "Colores", "Probar", "Estilo" },
                Hojas = new[] { "bar" },
                Tarjetas = (f, u, p) => f.UnicaCieloTarjetas(u, p),
                Hoja = (f, u, n) => n == "bar" ? f.UnicaHojaBar(u) : null,
            });
        }

        private UnicaTarjeta[] UnicaCieloTarjetas(UnicaCtx u, int pestana)
        {
            switch (pestana)
            {
                case 0: return UnicaCieloDia(u);
                case 1: return UnicaCieloAurora(u);
                case 2: return UnicaCieloClimaFiestas(u);
                case 3: return UnicaCieloColores(u);
                case 4: return UnicaCieloProbar(u);
                default: return UnicaCieloVivo(u);
            }
        }

        // ================================================================== 6. (la 59, «El cielo vivo») EL CIELO CALCULADO EN LA TARJETA
        private UnicaTarjeta[] UnicaCieloVivo(UnicaCtx u)
        {
            Func<string> sinCielo = UnicaB.Idea("cielo", "Cielo vivo");
            // lo que solo vale para el nuevo: apagado con el anterior. El detalle se puede escoger aunque la medida haya dicho que no.
            Func<string> anterior = () => RocolaOs.AjusteSiNo(RocolaOsCn.Clave) ? null : "Solo con el estilo «Nuevo».";
            Func<string> sinDetalle = UnicaB.Primero(sinCielo, anterior, () => UnicaCieloRoto ? "Tu equipo no puede con el nuevo." : null);
            Func<string> sinNuevo = UnicaB.Primero(sinDetalle, () => UnicaCieloNoPuede ? "Tu equipo no puede con el nuevo." : null);
            return new[]
            {
                UnicaTarjeta.Nueva("EL CIELO DE VERDAD", unicaCAqua, -1,
                    UnicaFilas.Eleccion("Estilo del cielo", "Nuevo: como de verdad. Anterior: el de antes.", new[] { "Anterior", "Nuevo" },
                        () => RocolaOs.AjusteSiNo(RocolaOsCn.Clave) ? 1 : 0, UnicaCieloPonEstilo, fabrica: 1, clave: RocolaOsCn.Clave, motivo: sinCielo),
                    UnicaFilas.ConCondicion(UnicaFilas.Texto(() => "Tu equipo no puede con el nuevo: se ve el anterior.", () => UnicaLuz.Aviso),
                        () => !(RocolaOs.AjusteSiNo(RocolaOsCn.Clave) && UnicaCieloNoPuede)),
                    UnicaB.Os("Su luz en los discos y el vidrio", "El sol o la luna alumbran lo demás.", "cielo_nuevo_luz", sinNuevo, nuevo: true),
                    UnicaB.Os("Estrellas grandes con la música", "De noche crecen y chispean con la canción.", "cielo_nuevo_grandes", sinNuevo, nuevo: true),
                    UnicaB.Os("Otras estrellas cada minuto", "Pocas grandes, algunas medianas y muchas chicas.", RocolaOsCnPatron.Clave, sinNuevo, nuevo: true),
                    UnicaFilas.Eleccion("Cielo con música", "Cuánta neblina se ve mientras suena una canción.", new[] { "Con neblina", "Limpio", "Más limpio" },
                        () => Math.Max(0, Math.Min(2, RocolaOs.AjusteEntero(RocolaOsCnPatron.ClaveLimpio))), k => RocolaOs.PonAjuste(RocolaOsCnPatron.ClaveLimpio, k.ToString(CultureInfo.InvariantCulture)),
                        fabrica: 1, clave: RocolaOsCnPatron.ClaveLimpio, motivo: sinNuevo),
                    UnicaFilas.Eleccion("Detalle", "Auto: la rocola se mide y deja el que no le pese.", new[] { "Auto", "Ligero", "Medio", "Alto" },
                        () => Math.Max(0, Math.Min(3, RocolaOs.AjusteEntero("cielo_nuevo_nivel"))), k => RocolaOs.PonAjuste("cielo_nuevo_nivel", k.ToString(CultureInfo.InvariantCulture)),
                        fabrica: 0, clave: "cielo_nuevo_nivel", motivo: sinDetalle)),
            };
        }

        // al momento, sin reabrir; volver a escoger «Nuevo» hace que la rocola se mida otra vez
        private static void UnicaCieloPonEstilo(int k)
        {
            UnicaB.Pon(RocolaOsCn.Clave, k == 1);
            RocolaOsCn.Lee();
#if ROCOLA_GPU
            if (k == 1) RocolaOsCnMide.Olvida();
#endif
        }

        // ================================================================== 1. DIA Y NOCHE
        private UnicaTarjeta[] UnicaCieloDia(UnicaCtx u)
        {
            Form1 f = this;
            Func<string> sinCielo = UnicaB.Idea("cielo", "Cielo vivo");
            Func<string> yaNuevo = () => RocolaOs.AjusteSiNo(RocolaOsCn.Clave) && !UnicaCieloNoPuede ? "Ya viene en el cielo nuevo." : null;
            Func<string> sinLunaReal = UnicaB.Primero(sinCielo, UnicaB.Idea("luna_real", "La luna de verdad"));
            return new[]
            {
                UnicaTarjeta.Nueva("EL CIELO", unicaCAqua, 0,
                    UnicaB.Funcion("Cielo vivo", "Sigue la hora de afuera: amanecer, día, atardecer y noche.", "cielo"),
                    UnicaB.Os("El sol cruza el cielo", "Siempre detrás de todo.", "sol", UnicaB.Primero(sinCielo, yaNuevo)),
                    // la luna: tres estados que salen de DOS ajustes de hoy (luna_camino de Ctrl+F4 y luna_del_cielo= de Ctrl+F3)
                    UnicaFilas.Eleccion("La luna", "Con su fase de verdad.", new[] { "Su camino", "Su sitio", "Sin luna" },
                        () => !f.lunaDelCielo ? 2 : (RocolaOs.AjusteSiNo("luna_camino") ? 0 : 1),
                        k => { if (k == 2) f.lunaDelCielo = false; else { f.lunaDelCielo = true; UnicaB.Pon("luna_camino", k == 0); } f.UnicaAplica(); },
                        fabrica: 0, claveConfig: "luna_del_cielo", motivo: f.UnicaSinTarjeta),
                    UnicaB.Os("La luna de verdad", "El mapa real de la luna, con su relieve.", "luna_real", sinCielo),
                    UnicaB.Os("Nubes pintadas", "Con la luz del sol o de la luna.", "nubes", sinCielo)),
                // (la 59) dos interruptores, cada uno con sus dos claves (cielo_colores + astro_luz y sol_nuevo + luna_nueva)
                UnicaTarjeta.Nueva("COLORES Y ASTROS", unicaCAqua, 0,
                    UnicaDos("Colores de cada hora", "Con las nubes y neblina de afuera.", "cielo_colores", "astro_luz", UnicaB.Primero(sinCielo, yaNuevo)),
                    UnicaDos("Sol y luna nuevos", "Más grande la luna, con su luz.", "sol_nuevo", "luna_nueva", UnicaB.Primero(sinCielo, yaNuevo)),
                    UnicaB.Os("Nubes con volumen", "Con sombra y luz; el cielo se cierra de verdad.", "nubes_volumen", UnicaB.Primero(sinCielo, UnicaB.Primero(yaNuevo, UnicaB.Idea("nubes", "Nubes pintadas"))), nuevo: true)),
                UnicaTarjeta.Nueva("LUNAS ESPECIALES", unicaCLila2, 1,
                    UnicaB.Os("Lunas especiales", "Luna de sangre y eclipses en sus fechas, superluna y luna dorada.", "lunas_especiales", sinLunaReal, nuevo: true),
                    UnicaFilas.Deslizador("Rojo de la luna de sangre", "Cuánto tiñe de rojo todo lo demás.", 0, 100,
                        () => { int v = RocolaOs.AjusteEntero("luna_sangre_rojo"); return Math.Max(0, Math.Min(100, v)); },
                        v => RocolaOs.PonAjuste("luna_sangre_rojo", Math.Max(0, Math.Min(100, v)).ToString(CultureInfo.InvariantCulture)),
                        v => v + " %", fabrica: 70, clave: "luna_sangre_rojo",
                        motivo: UnicaB.Primero(sinLunaReal, UnicaB.Idea("lunas_especiales", "Lunas especiales")))),
                UnicaTarjeta.Nueva("DÓNDE ESTÁ EL BAR", unicaCAmbar, 1,
                    UnicaFilas.Eleccion("Ciudad", null, new[] { "Automática", "De la lista…", "A mano…" }, () => UnicaBarModo(), k => UnicaBarPonModo(k), noDeFabrica: true),
                    UnicaFilas.Texto(() => f.UnicaBarTexto()),
                    // (la 59, ERRORES-59 punto 31) el aviso en ambar, solo cuando el lugar de internet es el generico de Mexico (si no, no ocupa sitio); no cambia la ciudad
                    UnicaFilas.ConCondicion(UnicaFilas.Texto(() => UnicaBarAproximado, () => UnicaLuz.Aviso), () => !(UnicaBarModo() == 0 && RocolaOsCielo.LugarAproximado)),
                    UnicaFilas.Botones(
                        UnicaFilas.Boton("Elegir la ciudad…", () => u.Abre("bar"), () => UnicaBarModo() != 1),
                        UnicaFilas.Boton("Poner coordenadas…", () => f.UnicaBarPidePosicion(u), () => UnicaBarModo() != 2))),
            };
        }

        // la tarjeta no puede o fallo / o ademas la medida dijo que no
#if ROCOLA_GPU
        private static bool UnicaCieloRoto { get { return RocolaOsCnMotor.NoPuede || RocolaOsCn.Caido; } }
        private static bool UnicaCieloNoPuede { get { return RocolaOsCnMide.NoPuedeConElNuevo; } }
#else
        private static bool UnicaCieloRoto { get { return true; } }
        private static bool UnicaCieloNoPuede { get { return true; } }
#endif

        private static UnicaFila UnicaDos(string nombre, string desc, string a, string c, Func<string> motivo)
        {
            return UnicaFilas.Interruptor(nombre, desc, () => RocolaOs.AjusteSiNo(a) && RocolaOs.AjusteSiNo(c), v => { UnicaB.Pon(a, v); UnicaB.Pon(c, v); },
                fabrica: true, clave: a, motivo: motivo, nuevo: true);
        }

        // ---------------------------------------------------------------- la ciudad del bar
        // «Automatica» = ciudad_bar 0 y sin coordenadas; «De la lista» = una de las 41; «A mano» = las coordenadas exactas (bar_lat y bar_lon)
        private static bool unicaBarMano;                 // se eligio «A mano…» y aun no se han puesto las coordenadas
        private static string unicaBarLat = "", unicaBarLon = "";   // las coordenadas de antes de pasar a otra opcion (por si se vuelve)
        private static int unicaBarCiudadVista, unicaBarPag;        // la ultima ciudad de la lista que se uso y la pagina de la hoja
        private const int UnicaBarPorPagina = 10;
        private static int UnicaBarModo()
        {
            double la, lo;
            if (RocolaOsCielo.CoordenadasDelBar(out la, out lo) || unicaBarMano) return 2;
            return RocolaOsCielo.CiudadElegida > 0 ? 1 : 0;
        }
        private static void UnicaBarPonModo(int k)
        {
            double la, lo;
            if (RocolaOsCielo.CoordenadasDelBar(out la, out lo)) { unicaBarLat = RocolaOs.Ajuste("bar_lat") ?? ""; unicaBarLon = RocolaOs.Ajuste("bar_lon") ?? ""; }
            if (k == 2)
            {
                unicaBarMano = true;
                if (!RocolaOsCielo.CoordenadasDelBar(out la, out lo) && unicaBarLat.Length > 0 && unicaBarLon.Length > 0)
                { RocolaOs.PonAjuste("bar_lat", unicaBarLat); RocolaOs.PonAjuste("bar_lon", unicaBarLon); }
                return;
            }
            unicaBarMano = false;
            RocolaOs.PonAjuste("bar_lat", ""); RocolaOs.PonAjuste("bar_lon", "");
            if (k == 0) { if (RocolaOsCielo.CiudadElegida > 0) unicaBarCiudadVista = RocolaOsCielo.CiudadElegida; RocolaOs.PonAjuste("ciudad_bar", "0"); }
            else if (RocolaOsCielo.CiudadElegida == 0)
                RocolaOs.PonAjuste("ciudad_bar", (unicaBarCiudadVista > 0 ? unicaBarCiudadVista : 8).ToString(CultureInfo.InvariantCulture));   // 8: Ciudad de Mexico
        }
        // (la 59, punto 31) lo que dice el aviso del lugar aproximado
        private const string UnicaBarAproximado = "Lugar aproximado: internet da el centro de la Ciudad de México para cualquier conexión del país. Si el bar está en otra ciudad, elígela o pon coordenadas.";
        // lo que dice «Ahora: ...» y de donde sale (lo mismo que dice hoy la hoja Imagen)
        private string UnicaBarTexto()
        {
            RocolaOsCieloFoto ft = RocolaOsCielo.Foto;
            double la, lo;
            string modo = UnicaBarModo() == 2
                ? (RocolaOsCielo.CoordenadasDelBar(out la, out lo) ? "Las coordenadas del bar mandan sobre la ciudad y sobre internet." : "Faltan la latitud y la longitud: pulsa «Poner coordenadas…».")
                : UnicaBarModo() == 1 ? "Fija la ciudad (su centro): el sol, la luna y el clima son los de allí."
                : "El lugar sale de internet una vez por semana (aproximado).";
            if (ft == null) return "El cielo vivo no va en esta sesión: no hay hora del sol que ver.\n" + modo;
            string ahora = ft.LugarSabido
                ? "Ahora: " + ft.Lugar.Replace('\n', ' ') + " · " + ft.Local.ToString("HH:mm", CultureInfo.InvariantCulture) + " · " + (ft.SolAlt > 0 ? "de día" : "de noche") + "."
                : "Lugar sin saber: elige la ciudad.";
            return ahora + "\n" + modo;
        }
        // «Poner latitud y longitud»: los dos dialogos de hoy (RocolaOsImagenPideTexto), con sus mismas reglas
        private void UnicaBarPidePosicion(UnicaCtx u)
        {
            RocolaOsVentanaCtx x = UnicaCtxAntiguo(u);
            double la0, lo0; bool hay = RocolaOsCielo.CoordenadasDelBar(out la0, out lo0);
            string sa = RocolaOsImagenPideTexto(x, "Latitud y longitud del bar", "Latitud (norte +, sur -; de -90 a 90, como 20.6597). Puedes pegar las dos: 20.6597, -103.3496.",
                hay ? la0.ToString("0.####", CultureInfo.InvariantCulture) : "", "Seguir", delegate (string s0) { double a, b; return RocolaOsMetar.Coordenada(s0, 90, out a) || RocolaOsMetar.Pareja(s0, out a, out b) ? null : "No es una latitud: un número de -90 a 90, como 20.6597."; });
            if (sa == null) return;
            double la, lo;
            if (!RocolaOsMetar.Pareja(sa, out la, out lo))
            {
                RocolaOsMetar.Coordenada(sa, 90, out la);
                string so = RocolaOsImagenPideTexto(x, "Latitud y longitud del bar", "Longitud (este +, oeste -; de -180 a 180, como -103.3496). En México es negativa.",
                    hay ? lo0.ToString("0.####", CultureInfo.InvariantCulture) : "", "Guardar", delegate (string s0) { double b; return RocolaOsMetar.Coordenada(s0, 180, out b) ? null : "No es una longitud: un número de -180 a 180, como -103.3496."; });
                if (so == null) return;
                RocolaOsMetar.Coordenada(so, 180, out lo);
            }
            if (la == 0 && lo == 0) return;
            if (RocolaOs.PonAjuste("bar_lat", la.ToString("0.####", CultureInfo.InvariantCulture)) && RocolaOs.PonAjuste("bar_lon", lo.ToString("0.####", CultureInfo.InvariantCulture)))
            { RocolaOs.Apunta("ventana-unica", "Cielo: bar_lat=" + la.ToString("0.####", CultureInfo.InvariantCulture) + " bar_lon=" + lo.ToString("0.####", CultureInfo.InvariantCulture)); u.Cambio(); }
        }
        // el contexto de las hojas de hoy (los dialogos de Ctrl+F4 lo piden) armado con las letras y colores de la ventana unica
        private static RocolaOsVentanaCtx UnicaCtxAntiguo(UnicaCtx u)
        {
            return new RocolaOsVentanaCtx { Dlg = u.Dlg, FTit = u.FTit, FSub = u.FSub, FNom = u.FNom, FVal = u.FVal, FDes = u.FDes, FBot = u.FBot,
                CTexto = u.CTexto, CTenue = u.CTenue, CApagado = u.CApagado, CFondo = u.CFondo, CAviso = u.CAviso };
        }

        // la hoja interior: las 41 ciudades, de diez en diez
        private UnicaHoja UnicaHojaBar(UnicaCtx u)
        {
            int actual = RocolaOsCielo.CiudadElegida;
            unicaBarPag = Math.Max(0, (Math.Max(1, actual) - 1) / UnicaBarPorPagina);
            int paginas = (RocolaOsCiudades.Maxima + UnicaBarPorPagina - 1) / UnicaBarPorPagina;
            return new UnicaHoja
            {
                Titulo = "Dónde está el bar",
                Subtitulo = "La ciudad cuyo sol, luna y clima se ven en la rocola.",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("LAS CIUDADES", unicaCAmbar, 0,
                        UnicaFilas.Lista(UnicaBarPorPagina, () =>
                        {
                            List<string[]> l = new List<string[]>();
                            for (int i = 0; i < UnicaBarPorPagina; i++) { int n = unicaBarPag * UnicaBarPorPagina + i + 1; if (n <= RocolaOsCiudades.Maxima) l.Add(new[] { RocolaOsCiudades.Nombres[n], "" }); }
                            return l;
                        },
                        () => { int c = RocolaOsCielo.CiudadElegida; int k = c - 1 - unicaBarPag * UnicaBarPorPagina; return c > 0 && k >= 0 && k < UnicaBarPorPagina ? k : -1; },
                        k =>
                        {
                            int n = unicaBarPag * UnicaBarPorPagina + k + 1;
                            if (n < 1 || n > RocolaOsCiudades.Maxima) return;
                            unicaBarMano = false; unicaBarCiudadVista = n;
                            if (RocolaOs.PonAjuste("ciudad_bar", n.ToString(CultureInfo.InvariantCulture))) RocolaOs.Apunta("ventana-unica", "Cielo: ciudad_bar=" + n);
                        }),
                        UnicaFilas.Botones(
                            UnicaFilas.Boton("‹ Anteriores", () => { unicaBarPag = Math.Max(0, unicaBarPag - 1); }, () => unicaBarPag <= 0),
                            UnicaFilas.Boton("Siguientes ›", () => { unicaBarPag = Math.Min(paginas - 1, unicaBarPag + 1); }, () => unicaBarPag >= paginas - 1))),
                    UnicaTarjeta.Nueva("LA ELEGIDA", unicaCAqua, 1,
                        UnicaFilas.Texto(() => { int c = RocolaOsCielo.CiudadElegida; return (c > 0 ? "Elegida: " + RocolaOsCiudades.Nombres[c] + "." : "Ninguna elegida: se usa la automática o las coordenadas.") + " Página " + (unicaBarPag + 1) + " de " + paginas + "."; }),
                        UnicaFilas.Texto(() => "Fija la ciudad (su centro): el sol, la luna y el clima son los de allí. Para lo exacto, usa «A mano…» y pon la latitud y la longitud del bar.")),
                },
            };
        }

        // ================================================================== 2. AURORA Y NEBULOSAS
        private UnicaTarjeta[] UnicaCieloAurora(UnicaCtx u)
        {
            Form1 f = this;
            Func<string> sinCielo = UnicaB.Idea("cielo", "Cielo vivo"), sinNeb = UnicaB.Idea(RocolaOsNebulosas.Clave, "Nebulosas que siguen la música");
            Func<string> sinVibra = UnicaB.Idea("aurora_vibra", "La aurora vibra con la música");
            Func<string> sinFiestas = UnicaB.Idea("fiestas", "Fiestas en el cielo");
            Func<string> sinLaEstrella = () => lunaOn ? null : "Necesita «La estrella en el cielo».";
            return new[]
            {
                UnicaTarjeta.Nueva("LA AURORA", unicaCVerde2, 0,
                    UnicaB.Funcion("La aurora vibra con la música", "Líneas de luz por dentro que ondulan con los graves.", "aurora_vibra"),
                    // (AU, 4-12-2026) la suavidad de la aurora: mas trozos en su forma y lineas de luz mas juntas (RocolaOs.AuroraSuave.cs)
                    UnicaFilas.Eleccion("Suavidad de la aurora", "Más fina y sin escalones; gasta un poco más de la computadora.", new[] { "Como hoy", "Suave", "Muy suave" },
                        () => RocolaOsAuroraSuave.NivelClave(), k => RocolaOs.PonAjuste(RocolaOsAuroraSuave.Clave, k.ToString(CultureInfo.InvariantCulture)),
                        fabrica: 1, clave: RocolaOsAuroraSuave.Clave,
                        motivo: UnicaB.Primero(sinCielo, () => RocolaOsAuroraSuave.Ligera() ? "Con «Calidad de la imagen: Ligera» la aurora va como hoy." : null)),
                    UnicaB.Xp(f, "Reflejo de la aurora bajo el horizonte", "También lo usa el piso mojado de la lluvia.", () => f.reflejoAurora, v => f.reflejoAurora = v, true, "reflejo_aurora",
                        motivo: () => f.auroraAmount > .004f ? null : "La aurora del horizonte está apagada.")),
                UnicaTarjeta.Nueva("LA ESTRELLA", unicaCAmbar, 0,
                    UnicaB.Xp(f, "La estrella en el cielo", "La estrella de color musical, con su corona.", () => lunaOn, v => { lunaOn = v; f.UnicaRepintaFondo(); }, true, "luna", conTarjeta: false, aplica: false),
                    UnicaB.Xp(f, "Estrella en 3D", "Apagado, la plana del icono.", () => f.estrella3d, v => f.estrella3d = v, true, "estrella_3d", motivo: sinLaEstrella),
                    UnicaB.Xp(f, "La estrella viaja por el cielo", "Va por órbitas, con ecos de color.", () => f.lunaActiva, v => f.lunaActiva = v, true, "luna_activa", motivo: sinLaEstrella)),
                UnicaTarjeta.Nueva("NEBULOSAS", unicaCLila2, 1,
                    UnicaB.Os("Nebulosas que siguen la música", "Siguen el color y la fuerza de la canción.", RocolaOsNebulosas.Clave, sinCielo),
                    UnicaFilas.Eleccion("Cuánto reaccionan", "Sin música quedan quietas y tenues.", new[] { "Suave", "Media", "Fuerte" },
                        () => { int r = RocolaOs.AjusteEntero(RocolaOsNebulosas.ClaveReaccion); return r < 0 || r > 2 ? 2 : r; },
                        k => RocolaOs.PonAjuste(RocolaOsNebulosas.ClaveReaccion, k.ToString(CultureInfo.InvariantCulture)),
                        fabrica: 2, clave: RocolaOsNebulosas.ClaveReaccion, motivo: UnicaB.Primero(sinCielo, sinNeb)),
                    UnicaFilas.Deslizador("Fuerza", "Nunca tapan la letra.", 40, 160,
                        () => { int v = RocolaOs.AjusteEntero(RocolaOsNebulosas.ClaveFuerza); return v < 40 || v > 160 ? 100 : v; },
                        v => RocolaOs.PonAjuste(RocolaOsNebulosas.ClaveFuerza, Math.Max(40, Math.Min(160, v)).ToString(CultureInfo.InvariantCulture)),
                        v => v + " %", fabrica: 100, clave: RocolaOsNebulosas.ClaveFuerza, motivo: UnicaB.Primero(sinCielo, sinNeb))),
                UnicaTarjeta.Nueva("DE DÍA", unicaCVerde2, 1,
                    // (la 52, 5-12-2026) la luz de la aurora de dia: cuatro de las cinco (la 2 no sale; la clave la acepta). Sin clave: el valor de fabrica de la clave es 4 y la fila habla de lugares (0 a 3)
                    UnicaFilas.Eleccion("La aurora de día", "Hoy: como antes. Noche: igual que de noche.", new[] { "Hoy", "Triple", "Abajo", "Noche" },
                        () => RocolaOsAuroraDia.LugarDeValor(RocolaOsAuroraDia.NivelClave()), k => RocolaOs.PonAjuste(RocolaOsAuroraDia.Clave, RocolaOsAuroraDia.ValorDeLugar[Math.Max(0, Math.Min(3, k))].ToString(CultureInfo.InvariantCulture)),
                        fabrica: 3, motivo: UnicaB.Primero(sinCielo, sinVibra)),
                    // (la 55, DD, 13-12-2026) los adornos de las fiestas junto al horizonte (la fila, sus resplandores y la aurora de la fecha) de dia como de noche (RocolaOs.FiestaDia.cs)
                    UnicaB.Os("Los adornos de las fiestas de día", "Junto al horizonte: apagado, de día se oscurecen.", RocolaOsFiestaDia.Clave, sinFiestas, nuevo: true)),
            };
        }

        // ================================================================== 3. CLIMA Y FIESTAS
        private UnicaTarjeta[] UnicaCieloClimaFiestas(UnicaCtx u)
        {
            Form1 f = this;
            Func<string> sinClima = UnicaB.Idea("clima", "El clima de afuera en el cielo"), sinFiestas = UnicaB.Idea("fiestas", "Fiestas en el cielo");
            Func<string> yaNuevo = () => RocolaOs.AjusteSiNo(RocolaOsCn.Clave) && !UnicaCieloNoPuede ? "Ya viene en el cielo nuevo." : null;
            return new[]
            {
                UnicaTarjeta.Nueva("EL CLIMA DE AFUERA", unicaCAzul2, 0,
                    UnicaB.Funcion("El clima de afuera en el cielo", "Nubes, lluvia, neblina y nieve como estén afuera.", "clima"),
                    UnicaB.Os("El cielo sigue el clima de verdad", "Cuántas nubes, cuánta lluvia y cuánta neblina hay afuera.", RocolaOsCieloReal.Clave, UnicaB.Primero(sinClima, yaNuevo)),
                    UnicaB.Os("Relámpagos en las tormentas", "Dentro de las nubes, uno cada 6 s como mucho.", "tormenta", sinClima),
                    UnicaB.Os("El clima en el escaparate", "La pastilla «hora · °C · tiempo».", "clima_escaparate", sinClima)),
                UnicaTarjeta.Nueva("EL CLIMA AHORA", unicaCAqua, 1,
                    UnicaFilas.Texto(() => UnicaClimaQue(), () => UnicaClimaLuz()),
                    UnicaFilas.Texto(() => UnicaClimaDeDonde()),
                    UnicaFilas.Texto(() => UnicaClimaCuando())),
                UnicaTarjeta.Nueva("LAS FIESTAS", unicaCAmbar, 0,
                    UnicaB.Funcion("Fiestas en el cielo", "Guirnaldas, flores y adornos propios de cada fecha.", "fiestas"),
                    UnicaB.Os("Adornos nuevos", "Los de cada fecha, más bonitos y con la música.", "fechas_nuevas", sinFiestas, nuevo: true),
                    UnicaB.Os("Fuegos artificiales", "Grito, Año Nuevo y Nochebuena.", "fuegos", sinFiestas),
                    UnicaB.Os("Tus fechas", "Cumpleaños y aniversarios de la lista.", "fechas_propias", sinFiestas),
                    UnicaFilas.Texto(() => UnicaHoyTexto(), () => UnicaLuz.Bien)),
                UnicaTarjeta.Nueva("TUS FECHAS", unicaCRosa, 1,
                    UnicaFilas.Lista(UnicaFecFilas, () => f.UnicaFecItems(), () => unicaFecSel - unicaFecDesde >= 0 && unicaFecSel - unicaFecDesde < UnicaFecFilas ? unicaFecSel - unicaFecDesde : -1,
                        k => { if (unicaFecDesde + k < f.UnicaFecLista().Count) unicaFecSel = unicaFecDesde + k; }),
                    UnicaFilas.Botones(
                        UnicaFilas.Boton("▲ Antes", () => { unicaFecDesde = Math.Max(0, unicaFecDesde - UnicaFecFilas); }, () => unicaFecDesde <= 0),
                        UnicaFilas.Boton("Más ▼", () => { unicaFecDesde = Math.Min(Math.Max(0, f.UnicaFecLista().Count - UnicaFecFilas), unicaFecDesde + UnicaFecFilas); }, () => unicaFecDesde + UnicaFecFilas >= f.UnicaFecLista().Count),
                        UnicaFilas.Boton("Quitar la elegida", () => f.UnicaFecQuita(), () => unicaFecSel < 0 || unicaFecSel >= f.UnicaFecLista().Count)),
                    UnicaFilas.Botones(
                        UnicaFilas.Boton("Agregar cumpleaños", () => f.UnicaFecAgrega(u, "cumple"), () => !RocolaOs.Activo),
                        UnicaFilas.Boton("Agregar aniversario", () => f.UnicaFecAgrega(u, "aniversario"), () => !RocolaOs.Activo)),
                    UnicaFilas.Botones(UnicaFilas.Boton("Agregar luna de sangre", () => f.UnicaFecAgrega(u, "sangre"), () => !RocolaOs.Activo)),   // (sin Rocola OS no hay «Tus fechas»: se quedan en gris)
                    UnicaFilas.Texto(() => f.UnicaFecNota())),
            };
        }

        // ---------------------------------------------------------------- el clima de ahora (lo mismo que dice hoy la hoja Imagen, en tres renglones)
        private static string UnicaClimaQue()
        {
            RocolaOsCieloFoto ft = RocolaOsCielo.Foto;
            if (ft == null) return "El cielo vivo no va en esta sesión: no se sabe.";
            if (!ft.LugarSabido) return "Lugar sin saber: elige la ciudad en «Día y noche».";
            if (!ft.ClimaSabido) return "Todavía no se sabe el clima de afuera (se ve despejado).";
            RocolaOsClima c = ft.Clima;
            return (float.IsNaN(c.Temperatura) ? "" : Math.Round(c.Temperatura).ToString("0", CultureInfo.InvariantCulture) + " °C, ") + c.Nombre + ", viento de "
                + c.Viento.ToString("0", CultureInfo.InvariantCulture) + " km/h" + (c.Lluvia > 0 ? ", lluvia de " + c.Lluvia.ToString("0.#", CultureInfo.InvariantCulture) + " mm/h" : "") + ".";
        }
        private static UnicaLuz UnicaClimaLuz()
        {
            RocolaOsCieloFoto ft = RocolaOsCielo.Foto;
            if (ft == null || !ft.LugarSabido || !ft.ClimaSabido) return UnicaLuz.Aviso;
            return ft.Clima.Forzado ? UnicaLuz.Aviso : UnicaLuz.Bien;
        }
        private static string UnicaClimaDeDonde()
        {
            RocolaOsCieloFoto ft = RocolaOsCielo.Foto;
            if (ft == null || !ft.LugarSabido || !ft.ClimaSabido) return "Se pide cada 15 minutos con el clima encendido.";
            return RocolaOsCielo.FuenteClima(ft.Clima, DateTime.UtcNow);
        }
        private static string UnicaClimaCuando()
        {
            RocolaOsCieloFoto ft = RocolaOsCielo.Foto;
            string vale = "Sin internet vale 3 h; después el cielo vuelve a lo normal.";
            if (ft == null || !ft.LugarSabido || !ft.ClimaSabido || ft.Clima.Forzado) return vale;
            return "Medido el " + ft.Clima.Medida.ToLocalTime().ToString("dd-MM HH:mm", CultureInfo.InvariantCulture) + ". " + vale;
        }
        private static string UnicaHoyTexto()
        {
            RocolaOsCieloFoto ft = RocolaOsCielo.Foto;
            if (ft == null) return "Hoy: el cielo vivo no va en esta sesión.";
            List<string> l = new List<string>();
            foreach (RocolaOsFiesta x in ft.Hoy.Fiestas) l.Add(x.Nombre);
            foreach (RocolaOsFechaPropia x in ft.Hoy.Propias) l.Add((x.Tipo == "cumple" ? "cumpleaños" : x.Tipo) + " " + x.Texto);
            return l.Count == 0 ? "Hoy: ninguna fiesta." : "Hoy: " + string.Join(", ", l.ToArray()) + ".";
        }

        // ---------------------------------------------------------------- tus fechas (rocola_fechas.txt: RocolaOsImagenFechas)
        private const int UnicaFecFilas = 3;
        private static int unicaFecSel = -1, unicaFecDesde;
        private static string unicaFecAviso = "";
        private static List<RocolaOsImagenFechas.Entrada> unicaFecCache = new List<RocolaOsImagenFechas.Entrada>();
        private static long unicaFecLeido = long.MinValue / 2;
        private List<RocolaOsImagenFechas.Entrada> UnicaFecLista()
        {
            long ahora = Environment.TickCount64;
            if (ahora - unicaFecLeido > 1500) { unicaFecLeido = ahora; unicaFecCache = RocolaOsImagenFechas.Entradas(RocolaOsImagenFechas.Lee()); }
            if (unicaFecSel >= unicaFecCache.Count) unicaFecSel = unicaFecCache.Count - 1;
            if (unicaFecDesde > Math.Max(0, unicaFecCache.Count - UnicaFecFilas)) unicaFecDesde = Math.Max(0, unicaFecCache.Count - UnicaFecFilas);
            return unicaFecCache;
        }
        private List<string[]> UnicaFecItems()
        {
            List<RocolaOsImagenFechas.Entrada> l = UnicaFecLista(); List<string[]> r = new List<string[]>();
            for (int i = 0; i < UnicaFecFilas; i++)
            {
                int k = unicaFecDesde + i;
                if (k < l.Count) r.Add(new[] { l[k].Texto, "" });
                else if (i == 0 && l.Count == 0) r.Add(new[] { "Todavía no hay ninguna fecha tuya.", "" });
            }
            return r;
        }
        private string UnicaFecNota()
        {
            int n = UnicaFecLista().Count;
            return (unicaFecAviso.Length > 0 ? unicaFecAviso + " " : "") + (n > UnicaFecFilas ? "Hay " + n + ": se ven " + UnicaFecFilas + ". " : "")
                + "Lo demás, en Archivos: rocola_fechas.txt.";
        }
        private void UnicaFecRecarga() { unicaFecLeido = long.MinValue / 2; UnicaFecLista(); }
        private void UnicaFecQuita()
        {
            List<RocolaOsImagenFechas.Entrada> l = UnicaFecLista();
            if (unicaFecSel < 0 || unicaFecSel >= l.Count) return;
            string nuevo = RocolaOsImagenFechas.Quita(RocolaOsImagenFechas.Lee(), l[unicaFecSel].Renglon);
            if (nuevo != null && RocolaOsImagenFechas.Guarda(nuevo)) { RocolaOs.Apunta("ventana-unica", "Cielo: se quito «" + l[unicaFecSel].Texto + "» de rocola_fechas.txt"); unicaFecAviso = "Quitada."; }
            else unicaFecAviso = "No se pudo guardar rocola_fechas.txt.";
            unicaFecSel = -1; UnicaFecRecarga();
        }
        private void UnicaFecAgrega(UnicaCtx u, string tipo)
        {
            RocolaOsVentanaCtx x = UnicaCtxAntiguo(u);
            string nuevo;
            if (tipo == "sangre")   // (la luna de sangre no lleva nombre: solo el dia y el mes)
            {
                string dia = RocolaOsImagenPideTexto(x, "Agregar luna de sangre", "¿Qué noche? Día y mes, como 15-03. Esa noche, de las 7 de la tarde a las 6 de la mañana, la luna sale roja.", "", "Agregar",
                    delegate (string s) { string n; return RocolaOsImagenFechas.FechaNoVale(s, out n); });
                if (dia == null) return;
                nuevo = RocolaOsImagenFechas.Agrega(RocolaOsImagenFechas.Lee(), "sangre", dia, "");
                if (nuevo != null && RocolaOsImagenFechas.Guarda(nuevo)) { RocolaOs.Apunta("ventana-unica", "Cielo: se agrego una luna de sangre a rocola_fechas.txt"); unicaFecAviso = "Agregada."; }
                else unicaFecAviso = "No se pudo guardar rocola_fechas.txt.";
            }
            else
            {
                string que = tipo == "cumple" ? "cumpleaños" : "aniversario";
                string nombre = RocolaOsImagenPideTexto(x, "Agregar un " + que, tipo == "cumple" ? "¿De quién es? (como saldrá: «¡Feliz cumpleaños, NOMBRE!»)" : "¿De qué es? (como saldrá: «¡Feliz aniversario, NOMBRE!»)", "", "Seguir",
                    s => RocolaOsImagenFechas.NombreNoVale(s));
                if (nombre == null) return;
                string fecha = RocolaOsImagenPideTexto(x, "Agregar un " + que, "¿Qué día? Día y mes, como 15-03.", "", "Agregar", delegate (string s) { string n; return RocolaOsImagenFechas.FechaNoVale(s, out n); });
                if (fecha == null) return;
                nuevo = RocolaOsImagenFechas.Agrega(RocolaOsImagenFechas.Lee(), tipo, fecha, nombre);
                if (nuevo != null && RocolaOsImagenFechas.Guarda(nuevo)) { RocolaOs.Apunta("ventana-unica", "Cielo: se agrego un " + que + " a rocola_fechas.txt"); unicaFecAviso = "Agregado."; }
                else unicaFecAviso = "No se pudo guardar rocola_fechas.txt.";
            }
            UnicaFecRecarga();
            List<RocolaOsImagenFechas.Entrada> l = UnicaFecLista();
            unicaFecSel = l.Count - 1; unicaFecDesde = Math.Max(0, l.Count - UnicaFecFilas);
            u.Cambio();
        }

        // ================================================================== 4. COLORES (los cuatro de Ctrl+F3 -> Colores y el del fondo de Detalles)
        private UnicaTarjeta[] UnicaCieloColores(UnicaCtx u)
        {
            Form1 f = this;
            string[] v1 = { "20", "50", "100" }, v2 = { "35", "70", "100" }, v3 = { "58", "42", "30" }, v4 = { "0", "1", "2", "3" };
            Func<string> sinPortada = () => fondoPortadaOn ? null : "Necesita «El fondo toma el color…».";
            return new[]
            {
                UnicaTarjeta.Nueva("LOS COLORES DEL FONDO", unicaCAmbar, -1,
                    UnicaFilas.Interruptor("El fondo toma el color de la portada", "Del disco se toma solo de qué color es.", () => fondoPortadaOn,
                        v => { fondoPortadaOn = v; if (f.nowPlaying != null && !f.nowPlaying.IsVideo) { try { f.ApplyGenreBackground(f.nowPlaying.Song, f.nowPlaying.Disc); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "el fondo de la portada", ex); } } },
                        fabrica: true, claveConfig: "fondo_portada"),
                    UnicaFilas.Eleccion("De qué color es cada canción", null, new[] { "Más del género", "Mitad y mitad", "Más del disco" }, () => f.cual1(),
                        k => { portadaManda = PesoPortada(v1[k]); f.UnicaRepintaFondo(); }, fabrica: 1, claveConfig: "portada_manda", motivo: sinPortada),
                    UnicaFilas.Eleccion("Cuánto azul", "Menos azul deja subir el color de la canción.", new[] { "Poco", "Normal", "Todo" }, () => f.cual2(),
                        k => { cieloAzul = AzulCielo(v2[k]); f.UnicaRepintaFondo(); }, fabrica: 2, claveConfig: "cielo_azul"),
                    UnicaFilas.Eleccion("Cuánto negro arriba", null, new[] { "Más negro", "Normal", "Menos negro" }, () => f.cual3(),
                        k => { cieloCorte = CorteCielo(v3[k]); f.UnicaRepintaFondo(); }, fabrica: 1, claveConfig: "cielo_negro"),
                    UnicaFilas.Eleccion("Aire en el horizonte", "Las estrellas de abajo, más apagadas y naranjas.", new[] { "Plano", "Suave", "Normal", "Fuerte" }, () => AirePaso,
                        k => { airePaso = PasoDelAire(v4[k]); f.UnicaRepintaFondo(); }, fabrica: 2, claveConfig: "cielo_aire")),
            };
        }

        // ================================================================== 5. PROBAR («Ver como se veria»: hora, fecha, clima; 30 s; no se guarda nada)
        // -1 = «el de ahora» (no se cambia); lo demas, lo que se elige
        private static readonly string[] UnicaClimasCortos = { "despejado", "parcial", "nublado", "neblina", "llovizna", "lluvia", "aguacero", "tormenta", "nieve", "pocas nubes", "medio nublado", "nublado claro", "nublado oscuro" };
        private static readonly string[] UnicaClimasClave = { "despejado", "poco", "nublado", "neblina", "llovizna", "lluvia", "aguacero", "tormenta", "nieve", "pocas", "medio", "claro", "oscuro" };
        private static int unicaVerH = -1, unicaVerD = -1, unicaVerC = -1;
        private static string unicaVerNota = "";
        private static readonly string[] UnicaMesesCortos = { "ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic" };
        private static int UnicaDiasDelAnio { get { return DateTime.IsLeapYear(DateTime.Today.Year) ? 366 : 365; } }
        private static DateTime UnicaDiaDe(int n) { return new DateTime(DateTime.Today.Year, 1, 1).AddDays(Math.Max(0, Math.Min(UnicaDiasDelAnio - 1, n))); }
        private static string UnicaFiestasDe(DateTime d)
        {
            string nom = "";
            foreach (RocolaOsFiesta fi in RocolaOsCalendario.DeFabrica(d)) nom += (nom.Length > 0 ? " y " : "") + fi.Nombre;
            return d.Day + " de " + ImagenMeses[d.Month - 1] + (nom.Length > 0 ? ": " + nom + "." : ": ninguna fiesta de fábrica.");
        }
        private static int UnicaFiestaDesde(int sentido)
        {
            int dias = UnicaDiasDelAnio, n = unicaVerD >= 0 ? unicaVerD : DateTime.Today.DayOfYear - 1;
            for (int k = 1; k <= dias; k++)
            {
                int m = ((n + sentido * k) % dias + dias) % dias;
                if (RocolaOsCalendario.DeFabrica(UnicaDiaDe(m)).Count > 0) return m;
            }
            return n;
        }
        private static bool UnicaVerAlgo { get { return unicaVerH >= 0 || unicaVerD >= 0 || unicaVerC >= 0; } }
        private void UnicaVerlo(UnicaCtx u)
        {
            DateTime? local = null; DateTime ahora = DateTime.Now;
            if (unicaVerH >= 0 || unicaVerD >= 0)
            {
                DateTime d = unicaVerD >= 0 ? UnicaDiaDe(unicaVerD) : ahora.Date;
                TimeSpan h = unicaVerH >= 0 ? new TimeSpan(unicaVerH / 2, unicaVerH % 2 * 30, 0) : ahora.TimeOfDay;
                local = d + h;
            }
            string clima = unicaVerC >= 0 ? UnicaClimasClave[unicaVerC] : null;
            string r = RocolaOsCielo.VerComo(local, clima);   // (no «desde la hoja»: un boton de la rocola lo quita)
            if (r.StartsWith("bien", StringComparison.Ordinal)) { unicaVerNota = ""; if (u.Dlg != null) u.Dlg.Close(); }
            else unicaVerNota = r;
        }
        private UnicaTarjeta[] UnicaCieloProbar(UnicaCtx u)
        {
            Form1 f = this;
            Func<string> sinCielo = () => RocolaOsCielo.Va ? null : "Necesita el cielo vivo andando.";
            return new[]
            {
                UnicaTarjeta.Nueva("VER CÓMO SE VERÍA", unicaCRosa, 0,
                    UnicaFilas.Deslizador("Hora", null, -1, 47, () => unicaVerH, v => unicaVerH = v, v => v < 0 ? "Ahora" : (v / 2).ToString("00", CultureInfo.InvariantCulture) + ":" + (v % 2 == 0 ? "00" : "30"),
                        noDeFabrica: true, motivo: sinCielo),
                    UnicaFilas.Deslizador("Fecha", null, -1, UnicaDiasDelAnio - 1, () => unicaVerD, v => unicaVerD = v,
                        v => { if (v < 0) return "Hoy"; DateTime d = UnicaDiaDe(v); return d.Day + " " + UnicaMesesCortos[d.Month - 1]; }, noDeFabrica: true, motivo: sinCielo),
                    UnicaFilas.Texto(() => unicaVerD < 0 ? "La fecha de hoy." : UnicaFiestasDe(UnicaDiaDe(unicaVerD))),
                    UnicaFilas.Botones(
                        UnicaFilas.Boton("« Fiesta anterior", () => { unicaVerD = UnicaFiestaDesde(-1); }, () => !RocolaOsCielo.Va),
                        UnicaFilas.Boton("Fiesta siguiente »", () => { unicaVerD = UnicaFiestaDesde(1); }, () => !RocolaOsCielo.Va)),
                    UnicaFilas.Deslizador("Clima", null, -1, UnicaClimasClave.Length - 1, () => unicaVerC, v => unicaVerC = v, v => v < 0 ? "Ahora" : UnicaClimasCortos[v],
                        noDeFabrica: true, motivo: sinCielo, anchoValor: 160),
                    UnicaFilas.Botones(UnicaFilas.Boton(() => !RocolaOsCielo.Va ? "Necesita el cielo vivo andando" : UnicaVerAlgo ? "Verlo " + RocolaOsCielo.VerComoSegundos + " segundos" : "Elige algo que cambiar",
                        () => f.UnicaVerlo(u), () => !RocolaOsCielo.Va || !UnicaVerAlgo)),
                    UnicaFilas.Botones(UnicaFilas.Boton("Quitar lo que se ve y volver a lo de ahora", () => RocolaOsCielo.QuitaVerComo("la ventana única"),
                        () => { RocolaOsCieloFoto ft = RocolaOsCielo.Foto; return ft == null || !ft.VerComo; })),
                    UnicaFilas.Texto(() => { RocolaOsCieloFoto ft = RocolaOsCielo.Foto; bool activo = ft != null && ft.VerComo;
                        return activo ? "Ahora se está viendo un «Ver cómo se vería»." : unicaVerNota.Length > 0 ? unicaVerNota : "Nada puesto: lo que se ve es lo de ahora."; },
                        () => { RocolaOsCieloFoto ft = RocolaOsCielo.Foto; return ft != null && ft.VerComo ? UnicaLuz.Bien : unicaVerNota.Length > 0 ? UnicaLuz.Aviso : UnicaLuz.Ninguna; })),
                UnicaTarjeta.Nueva("CÓMO FUNCIONA", unicaCAmbar, 1,
                    UnicaFilas.Texto(() => "La ventana se cierra para que lo veas y a los " + RocolaOsCielo.VerComoSegundos + " s todo vuelve a lo de verdad."),
                    UnicaFilas.Texto(() => "No se guarda nada. Vuelve antes si alguien toca un botón."),
                    UnicaFilas.Texto(() => "Lo que no cambies sigue siendo de ahora. Con la fecha de una fiesta se ven sus colores y adornos; los fuegos del Grito y de Año Nuevo piden además su hora (23:00 y 00:00)."),
                    UnicaFilas.Texto(() => RocolaOsCielo.Va ? "El cielo vivo está andando: se puede probar." : "El cielo vivo no va en esta sesión: enciende «Cielo vivo» en «Día y noche» y reabre la rocola.",
                        () => RocolaOsCielo.Va ? UnicaLuz.Bien : UnicaLuz.Aviso)),
            };
        }
    }
}
