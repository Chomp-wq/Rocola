// ROCOLA OS (ventana unica de ajustes): LA SECCION «PANTALLA» (la maqueta, S[5]; REDISENO_AJUSTES/PROPUESTA.md). Cada mando hace lo mismo que el suyo de
// Ctrl+F3 (Imagen, Detalles, Pantalla: Rendimiento.cs, PantallaVivaGpu.cs) o de Ctrl+F4 -> Imagen (Vidrio y la letra del cielo): la misma variable o clave y los
// mismos efectos (AplicaEfectosGpu al cambiarlo, como el suyo).
//   LA PARED Y EL DISCO     portada_enfocada=, ficha_disco=, pagina_desliza=, letras_lupa=; lista_grande=, canciones_transparentes=; el vidrio:
//                           «Vidrio que desenfoca» = vidrio_ficha + vidrio_franja + vidrio_lista + vidrio_buscador a la vez (encendido si las cuatro lo estan; al tocarlo
//                           escribe las cuatro) y «Pastillas y filo de vidrio» = vidrio_pastillas + vidrio_luz.
//   LO QUE SUENA Y LA ATRACCION  muro_reposo= + estado_expandido= (UN interruptor: los dos a la vez), cola_doce=, controles_reposo=, letra_cielo (funcion);
//                           suena_grande=, letra_lejos=, color_genero=; escaparate=, top_noche=; buscador_portadas=, asistente_animado=, moneda_cae=.
// El vidrio es una funcion que se decide una vez por arranque (RocolaOs.Encendida("vidrio")): encender uno de sus interruptores enciende tambien la funcion
// (vidrio=1) y, si no estaba en marcha, la fila dice en ambar «Empieza al reabrir la rocola.»; las piezas sueltas (vidrio_ficha...) valen en vivo con ella en marcha.
// Los grises de hoy se conservan: todo lo de la tarjeta grafica dice «Solo se ve con la tarjeta gráfica.» sin ella; la cola de doce y los controles escondidos
// dependen de «Esconder los discos y enseñar lo que suena» y van justo debajo de el.
// SIN MANDO (listas F1 y F4 de la propuesta, fijos como vienen de fabrica): guia_rojo, eq_sonando, cola_minutos, vuelo_cola, sin_creditos_invita, avisos_claros,
// textos_deslizantes, hojeo_ligero, caratulas_lod y los demas de pulido.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly string[] UnicaVidrioDesenfoca = { "vidrio_ficha", "vidrio_franja", "vidrio_lista", "vidrio_buscador" };
        private static readonly string[] UnicaVidrioPastillas = { "vidrio_pastillas", "vidrio_luz" };

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraPantalla()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "pantalla", Nombre = "Pantalla", Orden = 60, Color = unicaCLila2,
                Subtitulo = "Lo que se ve en la rocola: la pared, el disco, lo que suena y la atracción.",
                // (seis en una sola fila de 752 px: los nombres cortos; con los largos, «Más viva» quedaba fuera de la ventana y «Más claro» cortada)
                Pestanas = new[] { "La pared y el disco", "Lo que suena", "La cola", "Para quien no sabe usarla", "Más claro", "Más viva" },
                Tarjetas = (f, u, p) => p == 0 ? f.UnicaPantallaPared(u) : p == 1 ? f.UnicaPantallaSuena(u) : p == 2 ? f.UnicaPantallaCola(u) : p == 3 ? f.UnicaFv3Tarjetas() : p == 4 ? f.UnicaPantallaV59(u) : f.UnicaPantallaViva(u),   // (la 55, FV1: la tercera pestana, RocolaOs.FvCola.cs)
            });
        }

        // el vidrio: lo que dicen las filas de vidrio (todas las claves en 1 y la funcion pedida) y lo que hace tocarlas
        private static bool UnicaVidrioLee(string[] claves)
        {
            if (!RocolaOs.AjusteSiNo(RocolaOsCielo.FuncionVidrio)) return false;
            foreach (string c in claves) if (!RocolaOs.AjusteSiNo(c)) return false;
            return true;
        }
        private static void UnicaVidrioPon(string[] claves, bool v)
        {
            foreach (string c in claves) UnicaB.Pon(c, v);
            if (v && !RocolaOs.AjusteSiNo(RocolaOsCielo.FuncionVidrio)) UnicaB.Pon(RocolaOsCielo.FuncionVidrio, true);   // (la funcion general: vale al siguiente arranque)
        }
        // encendido pero la funcion «vidrio» aun no esta en marcha: empieza al reabrir
        private static string UnicaVidrioAviso(string[] claves)
        {
            return UnicaVidrioLee(claves) && !RocolaOs.Encendida(RocolaOsCielo.FuncionVidrio) ? UnicaB.AvisoEmpieza : null;
        }
        private static UnicaFila UnicaVidrioFila(string nombre, string desc, string[] claves, bool fabrica)
        {
            return new UnicaFilaInterruptorAviso
            {
                Nombre = nombre, Desc = desc, Fabrica = fabrica ? 1 : 0,
                LeeFn = () => UnicaVidrioLee(claves) ? 1 : 0, PonFn = v => UnicaVidrioPon(claves, v != 0),
                Aviso = () => UnicaVidrioAviso(claves), AvisosPosibles = new[] { UnicaB.AvisoEmpieza },
            };
        }

        // ================================================================== 1. LA PARED Y EL DISCO
        private UnicaTarjeta[] UnicaPantallaPared(UnicaCtx u)
        {
            Form1 f = this;
            return new[]
            {
                UnicaTarjeta.Nueva("LA PARED", unicaCVerde2, 0,
                    UnicaB.Xp(f, "Portada enfocada", "La elegida crece y dice cuántas canciones trae.", () => f.portadaEnfocada, v => f.portadaEnfocada = v, true, "portada_enfocada"),
                    UnicaB.Xp(f, "Ficha rápida del disco", "Al quedarte un segundo salen sus más pedidas.", () => f.fichaDisco, v => f.fichaDisco = v, true, "ficha_disco"),
                    UnicaB.Xp(f, "Pasar de página deslizando", "La página vieja sale mientras entra la nueva.", () => f.paginaDesliza, v => f.paginaDesliza = v, true, "pagina_desliza"),
                    UnicaB.Xp(f, "Barra de letras con lupa", "La letra elegida y sus vecinas se ven más grandes.", () => f.letrasLupa, v => f.letrasLupa = v, true, "letras_lupa")),
                UnicaTarjeta.Nueva("DENTRO DEL DISCO", unicaCLila2, 1,
                    UnicaB.Xp(f, "Lista grande", "Letra más grande; caben menos canciones.", () => f.listaGrande, v => f.listaGrande = v, true, "lista_grande"),
                    UnicaB.Xp(f, "Lista transparente", "Deja ver el cielo detrás.", () => f.cancionesTransparentes, v => f.cancionesTransparentes = v, true, "canciones_transparentes"),
                    UnicaB.Os("Las más pedidas primero", "Dentro del disco, como un top: oro, plata y bronce.", RocolaOsDp.K, motivo: f.UnicaSinTarjeta, nuevo: true)),
                // (la 55, encargo FV2; RocolaOs.Fv2.cs) lo que se ve de los discos de la pared: apagados de fabrica hasta que el dueno apruebe las capturas
                UnicaTarjeta.Nueva("LETRAS Y MARQUITAS", unicaCAmbar, 0,
                    UnicaB.Os("Letras más grandes", "El nombre bajo cada portada, la ficha y el título del disco, más grandes donde cabe.", RocolaOsFv2.Pared, nuevo: true),
                    UnicaB.Os("«Nuevo» en la música recién agregada", "Una marquita en los discos de las últimas 2 semanas y un aviso en la atracción.", RocolaOsFv2.Nuevo, nuevo: true),
                    UnicaB.Os("Portada dibujada si el disco no tiene", "Con el color de su género y su nombre, en vez de la gris.", RocolaOsFv2.Dibujada, nuevo: true)),
                UnicaTarjeta.Nueva("VIDRIO", unicaCAzul2, 1,
                    UnicaVidrioFila("Vidrio que desenfoca", "En la ficha, la lista, el buscador y las ventanas.", UnicaVidrioDesenfoca, UnicaB.Fab("vidrio_ficha")),
                    UnicaVidrioFila("Pastillas y filo de vidrio", "BUSCAR, AYUDA, letras, En cola y créditos.", UnicaVidrioPastillas, UnicaB.Fab("vidrio_pastillas"))),
            };
        }

        // ================================================================== 3. LA COLA A LA VISTA
        // (la 55) la tarjeta de FV1 a la izquierda y, a la derecha, «LO QUE SE PIDE AQUI» de FV4 (F21, F22 y F27): en
        // «La pared y el disco», con «LETRAS Y MARQUITAS» de FV2, ya no cabia a 1024x768 (771 de 554 px)
        private UnicaTarjeta[] UnicaPantallaCola(UnicaCtx u)
        {
            UnicaTarjeta[] cola = UnicaFvTarjetas();
            UnicaTarjeta pedidas = UnicaTarjetaPedidas(u);
            pedidas.Col = 1;
            UnicaTarjeta[] todas = new UnicaTarjeta[cola.Length + 1];
            Array.Copy(cola, todas, cola.Length);
            todas[cola.Length] = pedidas;
            return todas;
        }

        // ================================================================== 2. LO QUE SUENA Y LA ATRACCION
        private UnicaTarjeta[] UnicaPantallaSuena(UnicaCtx u)
        {
            Form1 f = this;
            Func<string> sinEstado = () => (f.muroReposo && f.estadoExpandido) ? null : "Necesita «Esconder los discos…», arriba.";
            return new[]
            {
                UnicaTarjeta.Nueva("EN REPOSO CON MÚSICA", unicaCVerde2, 0,
                    // los dos de hoy (muro_reposo= y estado_expandido=) en UNO: encendido si los dos lo estan
                    UnicaFilas.Interruptor("Esconder los discos y enseñar lo que suena", "El estado ampliado.", () => f.muroReposo && f.estadoExpandido,
                        v => { f.muroReposo = v; f.estadoExpandido = v; f.UnicaAplica(); }, fabrica: true, claveConfig: "estado_expandido", motivo: f.UnicaSinTarjeta),
                    UnicaB.Xp(f, "Cola de 12 canciones", "Apagado, las tres siguientes.", () => f.colaDoce, v => f.colaDoce = v, true, "cola_doce", motivo: sinEstado),
                    UnicaB.Xp(f, "Esconder los controles", "En reposo no se ven los controles.", () => f.controlesReposo, v => f.controlesReposo = v, true, "controles_reposo", motivo: sinEstado),
                    UnicaB.Funcion("La letra de la canción en el cielo", "La que se canta se va llenando de color.", "letra_cielo"),
                    UnicaB.Os("Letra palabra por palabra", "Se enciende al decirse.", "letra_palabras",
                        motivo: () => RocolaOs.AjusteSiNo("letra_cielo") ? null : "Necesita «La letra de la canción en el cielo», arriba.", nuevo: true),
                    // (la 55, encargo L: RocolaOs.LetraAlinea.cs) la letra de LRCLIB alineada con la voz y cada verso un poco antes
                    UnicaB.Os("Alinear la letra con la voz", "Entra un poco antes de la voz.", RocolaOsLetraAlinea.Clave,
                        motivo: () => RocolaOs.AjusteSiNo("letra_cielo") ? null : "Necesita «La letra de la canción en el cielo», arriba.", nuevo: true),
                    // (la 64: RocolaOs.LetraIa.cs)
                    UnicaB.Os("Letra a tiempo con IA", "Solo tus MP3. La 1.ª vez tarda.", RocolaOsLetraIa.Clave,
                        motivo: () => !RocolaOs.AjusteSiNo("letra_cielo") ? "Necesita «La letra de la canción en el cielo», arriba."
                            : RocolaOs.AjusteSiNo(RocolaOsLetraAlinea.Clave) ? null : "Necesita «Alinear la letra con la voz», arriba.", nuevo: true)),
                UnicaTarjeta.Nueva("ABAJO, LO QUE SUENA", unicaCAmbar, 1,
                    UnicaB.Xp(f, "Lo que suena, en grande", "El título se desliza si no cabe y dice cuánto falta.", () => f.suenaGrande, v => f.suenaGrande = v, true, "suena_grande"),
                    UnicaB.Xp(f, "Letra para leer de lejos", "Se lee de pie, a dos metros.", () => f.letraLejos, v => f.letraLejos = v, true, "letra_lejos"),
                    // (la 55, encargo FV2, F7) el verso que se canta, mas grande (RocolaOs.Fv2.cs)
                    UnicaB.Os("Letra en grande, como karaoke", "El verso que se canta, más grande en el reposo.", RocolaOsFv2.Letra,
                        motivo: () => RocolaOs.AjusteSiNo("letra_cielo") ? null : "Necesita «La letra de la canción en el cielo», arriba.", nuevo: true),
                    UnicaB.Xp(f, "El color del género en todo", "La portada brilla con el color del género.", () => f.colorGenero, v => f.colorGenero = v, true, "color_genero")),
                UnicaTarjeta.Nueva("CUANDO NADIE LA USA", unicaCRosa, 0,
                    UnicaB.Xp(f, "El escaparate", "El disco en grande con mensajes que se turnan.", () => f.escaparate, v => f.escaparate = v, true, "escaparate"),
                    UnicaB.Xp(f, "Lo más pedido de la semana", "Cada 30 s, la lista de las cinco.", () => f.topNoche, v => f.topNoche = v, true, "top_noche")),
                UnicaTarjeta.Nueva("BUSCADOR, AYUDA Y MONEDAS", unicaCLila2, 1,
                    UnicaB.Xp(f, "Buscador con portadas", "Resultados en tarjetas y atajos arriba.", () => f.buscadorPortadas, v => f.buscadorPortadas = v, true, "buscador_portadas"),
                    UnicaB.Funcion("Sugerencias y corrección al buscar", "Debajo del teclado del buscador: nombres que completan o corrigen lo escrito.", RocolaOsSugerencias.Funcion,
                        () => !RocolaOs.AjusteSiNo("buscador2") ? "Necesita el buscador nuevo (buscador2) encendido." : !f.buscadorPortadas ? "Necesita «Buscador con portadas», arriba." : null, nuevo: true),
                    UnicaB.Funcion("Filtros al buscar", "Botones grandes: Todo, Canciones, Discos y Artistas.", RocolaOsFiltros65.Funcion,
                        () => !f.buscadorPortadas ? "Necesita «Buscador con portadas», arriba." : null, nuevo: true),
                    // (este, como el suyo de hoy, no manda AplicaEfectosGpu: solo guarda; la ayuda lee la variable al abrirse)
                    UnicaB.Xp(f, "La estrella de ayuda se mueve", "Sin rostro, como siempre.", () => f.asistenteAnimado, v => f.asistenteAnimado = v, true, "asistente_animado", aplica: false),
                    UnicaB.Xp(f, "La moneda que cae", "Cae una moneda dorada y el número rueda.", () => f.monedaCae, v => f.monedaCae = v, true, "moneda_cae")),
            };
        }
    }
}
