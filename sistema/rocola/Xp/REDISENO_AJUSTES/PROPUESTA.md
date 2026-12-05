# La ventana unica de ajustes (Ctrl+F3): la propuesta

> **Nota del 4-12-2026 (encargo Q de sistema-49):** «Rocola en casa» (`sistema/casa`), el buzón de la rocola (`rocola-buzon`) y lo que solo existía para ellos (la orden «ajuste» y los avisos `/run/rocola-buscar-ya`, `rocola-reinicia-programa-ya` y `rocola-pide-diagnostico`) se quitaron por decisión del dueño. Lo que los sustituye: guardar la bitácora y el diagnóstico en una memoria USB (Ctrl+F3 -> Equipo), «Buscar ahora» en Ctrl+F3 -> Actualizaciones y la página del teléfono, que pide el diagnóstico completo (`RocolaOsVidaDiagnostico`). Lo que sigue y habla del buzón o de «Rocola en casa» es historia.

Peticion del dueno del 1-12-2026: una sola ventana en vez de Ctrl+F3 (la de XP) y Ctrl+F4 (la de Rocola OS), mejor repartida,
mas clara, lo mas facil posible y sin lo viejo. Al terminar se borran las dos de hoy.

**Estado (1-12-2026, por la noche): HECHA. Ctrl+F3 abre la ventana unica, las dos ventanas viejas estan borradas y la base de los ganchos es 2789bd0; quedan por rehacer las pruebas que las abrian (ver `PENDIENTE.md`, 1b). Al final de este documento, «Como quedo» (lo que cambio respecto a lo propuesto) y «Donde quedo cada cosa».**

**Antes (1-12-2026): APROBADA. El dueno contesto «Haz todo como veas que es mejor»: valen las recomendadas (D1 las ocho secciones y sus nombres; D2 los 59 de pulido quedan FIJOS; D3 las nebulosas vuelven, las nuevas; D4 un solo mando «Calidad de la imagen»; D5 sin cambios). SE PROGRAMA: ver «La obra» al final.**
Maqueta: artefacto `RwWWKMmDHaPK7YicbKeG12` (copia en `maqueta-ventana-unica.html`; las cuatro capturas de «hoy» no van en el repositorio).

En esta carpeta:
- `INVENTARIO_CTRL_F3.md`: cada mando de la ventana de XP (179), con su clave, su linea y si sirve.
- `INVENTARIO_CTRL_F4.md`: cada mando de la ventana de Rocola OS (131 en las pestanas y unos 30 en hojas interiores).
- `CAPTURAS_INDICE.md`: las 47 capturas de las hojas de hoy (los PNG se sacan otra vez con `ROCOLA_PULSA="S:clic:X:Y"`; no se guardan).

## Lo que se propone

Hoy: 2 ventanas, 13 pestanas, 32 hojas dentro de otras, unos 340 mandos.
Propuesta: 1 ventana, 8 secciones, 14 hojas dentro de otras, unos 146 mandos.

Misma medida (960x732 por dentro), mismos colores, tarjetas, interruptores, deslizadores y botones. Cambia:
- las secciones van en una columna a la izquierda (168 px), con tres luces de estado abajo (sonido, internet, Spotify) y la version;
- cada mando lleva UN renglon que dice que hace; nada de parrafos ni de avisos «Necesita: ...» entre pestanas;
- todas las hojas interiores se abren y se cierran igual (boton «‹ Seccion» arriba; Esc vuelve un paso y desde una seccion cierra);
- un solo «Dejar todo como de fabrica» (pregunta antes);
- por dentro: las hojas se declaran como una tabla de mandos y se colocan solas (hoy todo son coordenadas a mano).

### Las ocho secciones y de donde sale cada mando

| Seccion | Mandos | Claves / origen |
|---|---|---|
| **Sonido** | Volumen de la rocola (deslizador) y Silencio | `volumen_db`, `volumen_mudo` (rocola_os.txt) |
| | Modo noche; **Empieza a las (NUEVO)**; Cuanto se oye de noche; Probar ahora | `noche=`, `noche_desde=` + `noche_desde_min`, `noche_pct=`, `PruebaNoche()` |
| | hoja «Graves y madrugada»: graves de noche, corte, madrugada (interruptor, %, hora), probar | `noche_graves=`, `noche_corte=`, `noche_madrugada=`, `noche_madrugada_pct=`, `noche_madrugada_desde=` |
| | Saltar los silencios largos; Arreglar agudos y huecos de MP3 viejos; Tono parejo | `saltar_silencios=`, `agudos_mp3`, `tono_parejo` |
| | hoja «Ecualizador» (10 bandas, Todo en 0, Oir sin ecualizador, la curva) | `eq_dueno=`, `eq_dueno_billar=` |
| | hoja «La biblioteca» (la medida, las que peor suenan, copias repetidas) | `RocolaOs.MedidaFichaHoja.cs`, `RocolaOs.CadenaNuevaCopias.cs` |
| **Bocinas** | Por donde sale el sonido (lista), Usar la elegida, Probar un pitido | `rocola_tarjeta.txt` (`RocolaOs.Salida.cs`) |
| | Prueba de bocinas (izquierda, derecha, las dos, polaridad) | `SalaLocal.ProbarBocinas` |
| | Calibrar: Volumen fijo de cada cancion, Tope de los picos (deslizadores) | `nivel_lufs`, `techo_dbtp` |
| | hojas «Medir el convertidor» y «Ajustar el amplificador» | `RocolaOs.SalidaNuevaHojaMas.cs` |
| **Billar** | Modo billar; Bajo virtual y cuanto | `local_auto=`, `billar_bajo_virtual`, `billar_bajo_virtual_db` |
| | La curva: grave hondo, inclinacion, claridad en graves y en agudos | `billar_paso_alto`, `billar_inclinacion`, `billar_claridad_graves`, `billar_claridad_agudos` |
| | hoja «Afinar con el celular» (punto, tocar las 8 bandas, lecturas, dBA/dBC, usar, borrar) | `billar_afina_1..8`, `billar_afina_pond`, `billar_afinacion` |
| **Spotify** | **Spotify en la rocola (NUEVO)**; estado en dos renglones; hoja «Ver detalles» | `spotify` |
| | **Cambiar por la de Spotify las que suenan peor (NUEVO)** | `calidad_spotify` |
| | **Discos de Spotify en la pared (NUEVO)**; Paginas por letra | `pared`, `pared_paginas` |
| | Vaciar la memoria de busquedas | `rocola_spotify_cache/` |
| **Cielo** | Dia y noche: Cielo vivo; El sol; La luna (en su camino / en su sitio / sin luna); Nubes | `cielo` (y con el `cielo_sol`, `estrellas_anochecer`, `horizonte_hora`), `sol`, `luna_camino` + `luna_del_cielo=`, `nubes` |
| | La aurora vibra; Reflejo de la aurora; La estrella en el cielo; Estrella en 3D; La estrella viaja | `aurora_vibra`, `reflejo_aurora=`, `luna=`, `estrella_3d=`, `luna_activa=` |
| | Donde esta el bar (automatica, de la lista, a mano) | `ciudad_bar`, `bar_lat`, `bar_lon` |
| | Clima y fiestas: El clima en el cielo; Relampagos; El clima en el escaparate | `clima` (y con el `lluvia`, `neblina`), `tormenta`, `clima_escaparate` |
| | Fiestas en el cielo; Fuegos artificiales; Tus fechas y su lista | `fiestas` (y con ella `aurora_fiesta`, `horizonte_fiesta`, `fugaz_fiesta`, `escaparate_fiesta`), `fuegos`, `fechas_propias`, `rocola_fechas.txt` |
| | Colores: el fondo toma el color de la portada y los cuatro de «Colores» | `fondo_portada=`, `portada_manda=`, `cielo_azul=`, `cielo_negro=`, `cielo_aire=` |
| | Probar: «Ver como se veria» (hora, fecha, clima, 30 s) | `RocolaOs.VentanaImagen*.cs` |
| **Pantalla** | La pared: portada enfocada, ficha rapida, pasar de pagina deslizando, letras con lupa | `portada_enfocada=`, `ficha_disco=`, `pagina_desliza=`, `letras_lupa=` |
| | Dentro del disco: lista grande, lista transparente | `lista_grande=`, `canciones_transparentes=` |
| | Vidrio que desenfoca; Pastillas y filo de vidrio | `vidrio_ficha`+`vidrio_franja`+`vidrio_lista`+`vidrio_buscador`; `vidrio_pastillas`+`vidrio_luz` |
| | En reposo: esconder los discos y ensenar lo que suena; cola de 12; esconder los controles; la letra en el cielo | `muro_reposo=`+`estado_expandido=`, `cola_doce=`, `controles_reposo=`, `letra_cielo` |
| | Lo que suena en grande; letra para leer de lejos; el color del genero | `suena_grande=`, `letra_lejos=`, `color_genero=` |
| | El escaparate; lo mas pedido de la semana; buscador con portadas; la estrella de ayuda se mueve; la moneda que cae | `escaparate=`, `top_noche=`, `buscador_portadas=`, `asistente_animado=`, `moneda_cae=` |
| **Equipo** | El monitor: tamano, hercios, probar 15 s; brillo, contraste, gamma, temperatura, saturacion | `rocola_pantalla.txt` |
| | Calidad de la imagen (Alta / Media / Baja / Ligera); Medir este equipo; Diagnostico completo | `AplicaPresetGrafico` (los 6 efectos y los 13 ahorros) |
| | Tipo de disco; Estado; **Dejar todo como de fabrica (NUEVO)** | `disco=` |
| **Archivos** | Datos / Memoria USB / Papelera, como hoy | `RocolaOs.Archivos*.cs` |

### Lista 1: lo que se quita
- Q1 Los cinco mandos de las nebulosas (`nebulosas_cine=`, `cielo_profundo=`, `cielo_profundo_fuerza=`, el nivel `nieblas=`, `nebulosas`).
- Q2 Unos cincuenta botones de rendimiento: los 13 ahorros, los 6 efectos x 3, «Solo Performance», «Aplicar lo recomendado», los 24/50/60 FPS. Queda «Calidad de la imagen».
- Q3 Los perfiles de carga de caratulas (`caratulas_carga=`), `caratulas_jpeg=` y «Comparar perfiles».
- Q4 Tres botones que no se podian pulsar («Siempre encendida», «A, la normal», «B, la del billar»).
- Q5 Los repetidos: «Probar la noche», «Guardar el techo», «-1 dB / +1 dB / Silencio» como botones.
- Q6 Cinco de los seis «como de fabrica».
- Q7 La tarjeta «Tu biblioteca» de Ctrl+F3 y los avisos «se ajusta en Ctrl+F4».
- Q8 Los parrafos largos y los 22 avisos «Necesita: ...».
- Q9 «Probar que la ganancia es constante» y «Impares / Pares» del bajo virtual (queda en impares).
- Q10 Las claves sin efecto: `billar_nuevo`, `cadena_nueva`, `salida_nueva`, `relleno_huecos`.

### Lista 2: lo que queda fijo (59 interruptores de pulido, encendidos como vienen de fabrica)
- F1 Al pedir (9): `turno=`, `marca_cola=`, `cola_portadas=`, `relevo=`, `cola_minutos=`, `vuelo_cola=`, `eq_sonando=`, `sin_creditos_invita=`, `avisos_claros=`.
- F2 El cielo (12): `aurora_bandas=`, `ondas_suaves=`, `aurora_limpia=`, `colores_fluidos=`, `paleta_completa=`, `estrellas_finas=`, `vineta_suave=`, `cielo_suave=`, `colores_profundos=`, `lluvias_estrellas=`, `fugaz_festejo=`, `profundidad_pagina=`.
- F3 La estrella (10): `luna_realista=`, `halo_lunar=`, `polvo_lunar=`, `luna_protagonista=`, `estela_estelar=`, `estrella_degradado=`, `estrella_refleja=`, `estrella_destello=`, `estrella_borde=`, `estrella_espejo=`.
- F4 La interfaz (14): `halo_seleccion=`, `estado_transparente=`, `progreso_neon=`, `neon_intenso=`, `progreso_fluido=`, `canciones_cristal=`, `glass_capas=`, `transiciones_tacto=`, `interfaz_tramada=`, `portada_brillo=`, `guia_rojo=`, `textos_deslizantes=`, `hojeo_ligero=`, `caratulas_lod=`.
- F5 Con su interruptor general (14): `cielo_sol` (y `cielo_por_hora=`), `estrellas_anochecer`, `horizonte_hora`; `aurora_fiesta`, `horizonte_fiesta`, `fugaz_fiesta`, `escaparate_fiesta`; `lluvia`, `neblina`; y cinco del vidrio (de siete a dos).

Ojo al programarlo: «fijo» cambia lo que ve un dueno que tuviera alguno apagado. Se le pregunto en la maqueta (decision D2);
«Calidad de la imagen» en Media, Baja o Ligera sigue pudiendo apagar lo que hoy apagan los presets (`estrella_espejo`, los ahorros).

### Lista 3: mandos nuevos (ya existen como clave, hoy sin mando)
N1 la hora de la noche · N2 `spotify` · N3 `calidad_spotify` · N4 `pared` · N5 todo de fabrica · N6 las tres luces de estado.

### Decisiones que se le pidieron al dueno
- D1 el reparto en ocho secciones y sus nombres;
- D2 los 59 de pulido: fijos (recomendado) o juntos en una novena seccion «Ajustes finos»;
- D3 las nebulosas: quitar sus mandos (recomendado) o dejar un interruptor apagado. **CONTESTADA el 1-12-2026: las nebulosas VUELVEN, con otro aspecto** (ver `../CIELO_NOCHE/LEEME.md`): la seccion «Cielo» conserva su mando de nebulosas (y Q1 se queda en quitar solo los mandos que ya no valgan con las nuevas);
- D4 el rendimiento: un solo mando (recomendado) o ademas una hoja «Por partes»;
- D5 lo que quiera cambiar de las listas.

## Para cuando se programe (notas de la revision)
- La ventana de XP esta en `Codigo/` (`Form1.Ajustes.cs`, `Rendimiento.cs`, `PantallaVivaGpu.cs`, `FluidezAnimaciones.cs`, `HojasFondo.cs`,
  `CaratulasAdaptativas.cs`, `AjustesVivos.cs`): al borrarla se mueve la base de los ganchos, como el 28-11-2026.
- Las piezas (`Tarjeta`, `Deslizador`, `Interruptor`, `BotonPlano`) son clases anidadas de `Form1` en `Form1.Ajustes.cs` y las usa tambien
  Ctrl+F4: hay que sacarlas a `Nativo/` antes de borrar ese archivo.
- La rocola puede quedarse sin tarjeta grafica (`gpuEnabled = false`, `Codigo/Form1.Video.cs:892`): la ventana nueva lo dice en un renglon.
- «Medir este equipo» y «Diagnostico completo» cierran la ventana, miden y la vuelven a abrir: se conserva.
- Los ajustes viven en cuatro archivos (`rocola_config.txt`, `rocola_os.txt`, `rocola_pantalla.txt`, `rocola_tarjeta.txt`) y `rocola_fechas.txt`: no se mueven.
- Pruebas que recorren las pestanas con Tab o con clics y habra que poner al dia: `pantalla`, `imagen`, `salida-audio`, `archivos`, `billar-nuevo`,
  `cadena-nueva` (hoja), `spotify-xp` (hoja), `volumen`, `Qemu/pantalla.py`, y las capturas de `cielo-vidrio`.

## La obra (decidida el 1-12-2026; la sesion orquesta, agentes Sonnet codifican, nada entra sin revisarlo y probarlo)

Lo que cambia en la seccion «Cielo» por lo hecho el mismo dia (luna real, lunas especiales, nebulosas nuevas): cinco pestanas.
- **Dia y noche**: Cielo vivo; El sol cruza el cielo; La luna (en su camino / en su sitio / sin luna); La luna de verdad (`luna_real`); Lunas especiales
  (`lunas_especiales`) y «Rojo de la luna de sangre» (`luna_sangre_rojo`); Nubes pintadas; Donde esta el bar.
- **Aurora y nebulosas**: La aurora vibra; Reflejo de la aurora; Nebulosas que siguen la musica (`nebulosas_musica`), su reaccion (suave / media / fuerte,
  `nebulosas_reaccion`) y su fuerza (`nebulosas_fuerza`); La estrella en el cielo, en 3D y que viaja.
- **Clima y fiestas** (con «Agregar luna de sangre» en Tus fechas), **Colores** y **Probar**, como en la propuesta.
- Los mandos de las nebulosas de XP (Q1) se quitan; la clave `nebulosas` (las de XP) queda sin mando.

Por etapas, cada una con su revision, sus pruebas y sus capturas:
1. **El marco y «Sonido»** (un agente): la ventana nueva en `RocolaOs/RocolaOs.Unica*.cs` (columna de secciones, luces de estado, cabecera, pestanas, hojas
   interiores con «‹ Seccion», pie con «Listo»; hojas DECLARADAS como tablas de mandos que se colocan solas; refresco cada 0,5 s) y la seccion Sonido
   entera con sus tres hojas interiores. Mientras se hace, las dos ventanas viejas siguen: la nueva se abre con Ctrl+F3 solo con `ROCOLA_VENTANA_UNICA=1`.
   Orden `--prueba-unica` (recorre cada mando: su clave existe, su mando la cambia y la devuelve, nada se sale de su tarjeta) y capturas de cada hoja.
2. **Las otras siete secciones** (tres agentes a la vez, cada uno en sus archivos): Bocinas y Billar; Cielo y Pantalla; Spotify, Equipo y Archivos.
3. **El cambio**: Ctrl+F3 abre la nueva siempre (tambien sin ROCOLA_OS); Ctrl+F4 deja de existir; se borran las dos ventanas viejas (la de XP esta en
   `Codigo/`: la base de los ganchos se mueve a un commit nuevo documentado, como el 28-11-2026; antes se sacan a `Nativo/` las piezas `Tarjeta`,
   `Deslizador`, `Interruptor` y `BotonPlano`), los 59 de pulido pasan a fijos (sus claves se ignoran), y se quitan las claves sin efecto.
4. **Las pruebas**: se ponen al dia las baterias que recorrian Ctrl+F3 y Ctrl+F4 y se repiten todas con el programa definitivo.

## Como quedo (1-12-2026): lo que cambio respecto a lo propuesto
- **Cielo tiene cinco pestanas** (Dia y noche, Aurora y nebulosas, Clima y fiestas, Colores, Probar) y «Donde esta el bar» una hoja interior con las 41 ciudades.
- **Los limites de cada deslizador son los de las ventanas viejas**, no los de la maqueta (el volumen de -60 a 0 dB, el paso alto del billar de 50 a 150 Hz, la inclinacion de -1,5 a 0 dB...).
- **Lo que vale al reabrir la rocola lo dice en ambar** en el renglon de su interruptor («Empieza al reabrir la rocola.» / «Se quita al reabrir la rocola.»): las funciones `cielo`, `fiestas`, `clima`, `vidrio`, `aurora_vibra`, `letra_cielo`, `spotify`, `calidad_spotify` y `pared`.
- **«Dejar todo como de fabrica»** pregunta antes; deja el modo billar apagado y el ecualizador en 0 (como el boton viejo de Sonido) y NO toca el volumen, la salida de sonido, la calibracion (`nivel_lufs`, `techo_dbtp`), las lecturas del billar (ni dBA/dBC), el monitor, la ciudad del bar ni tus fechas.
- **«Calidad de la imagen: Alta» enciende tambien `estrella_espejo`** (el preset Alto de XP no lo devolvia y ya no tiene mando propio).
- **La luz de internet es de verdad** (`RocolaOs.Red.cs`): solo con la ventana abierta, un intento de conexion cada 30 s sin mandar nada.
- **La etiqueta NUEVO** solo sale donde cabe en el renglon del nombre.
- **Sin `ROCOLA_OS`** (el modo «XP tal cual» de las pruebas) la ventana se abre igual; los mandos de claves de `rocola_os.txt` van en gris con «Necesita Rocola OS encendido.».
- **De las 59 fijas:** 44 de pulido y `cielo_por_hora` dejaron de leerse y escribirse (con tres de las nebulosas de XP, dos de la carga de caratulas y dos FPS de animacion: 52 claves); `estrella_espejo` sigue viva sin mando; las de `rocola_os.txt` (F5) siguen siendo claves sin mando.
- **Q10:** `cadena_nueva` y `salida_nueva` se quedan (son nombres de funciones que las pruebas ponen en `ROCOLA_OS=`); `billar_nuevo` y `relleno_huecos` tambien (no estaban sin efecto del todo).
- **«La biblioteca» y «Ajustar el amplificador» (1-12-2026, revision de la cadena de sonido, paquete S):** la tarjeta «La medida» dice cuantas canciones suenan a su volumen y cuanto mas bajas quedan las que no caben (la cuenta de la cadena que suena, con el ecualizador del dueno: `RocolaOsTechoCuentaAhora`) y, solo si otro nivel emparejaria a casi todas (el que cabe al 95 %, mas bajo que el de ahora y con 20 medidas o mas), un renglon y el boton «Poner el nivel en N» (guarda `nivel_lufs`) con el aviso de la perilla; esas filas se esconden sin dejar hueco cuando no hacen falta (`UnicaFilas.ConCondicion`). Los pasos de «Ajustar el amplificador» son cuatro y hablan del amplificador del bar (perillas de la rocola y de microfono, luz de recorte).

## Donde quedo cada cosa (para leer los documentos viejos, que siguen nombrando las dos ventanas)

| Antes | Ahora (todo en Ctrl+F3) |
|---|---|
| Ctrl+F3 · Sonido | Sonido (noche, silencios, ecualizador) · Billar (el modo billar) · Bocinas (prueba de bocinas) · Equipo › La rocola (tipo de disco) |
| Ctrl+F3 · Imagen | Equipo › La rocola («Calidad de la imagen», «Medir este equipo», «Diagnostico completo»); el reposo y la lista transparente, en Pantalla |
| Ctrl+F3 · Detalles | fijos, salvo «El fondo toma el color de la portada» (Cielo › Colores) y «La estrella en el cielo» (Cielo › Aurora y nebulosas) |
| Ctrl+F3 · Colores | Cielo › Colores |
| Ctrl+F3 · Fondo | Cielo (la luna en Dia y noche; el reflejo de la aurora y la estrella en Aurora y nebulosas); lo demas, fijo |
| Ctrl+F3 · Pantalla | Pantalla |
| Ctrl+F4 · Pantalla | Equipo › El monitor |
| Ctrl+F4 · Imagen | Cielo (Dia y noche, Clima y fiestas, Probar; la aurora y las nebulosas en Aurora y nebulosas); el vidrio y la letra del cielo, en Pantalla |
| Ctrl+F4 · Sonido | Bocinas (la salida, «Medir el convertidor…», «Ajustar el amplificador…»); el volumen y el silencio, en Sonido |
| Ctrl+F4 · Spotify | Spotify |
| Ctrl+F4 · Cadena | Sonido › Las canciones (agudos y huecos, tono parejo) y «La biblioteca…» (con las copias) · Bocinas › Calibrar (nivel y tope) |
| Ctrl+F4 · Billar | Billar (y «Afinar con el celular…») |
| Ctrl+F4 · Archivos | Archivos |
| (4-12-2026, obra 49) Mando nuevo «Suavidad de la aurora» | Cielo › Aurora y nebulosas › tarjeta «LA AURORA» (Como hoy / Suave / Muy suave; `aurora_suave=`; ver `FASE11_aurora-vibra.md`, «Suavidad de la aurora») |

### Sonido: las filas nuevas de la segunda obra de mejoras (U2, 2-12-2026)

| Fila nueva | Dónde | Clave de `rocola_os.txt` |
|---|---|---|
| **Otro horario viernes y sábado** (interruptor; «Las noches de viernes y sábado baja más tarde») | Sonido › De noche, debajo de «Empieza a las» | `noche_finde` (0) |
| **Viernes y sábado desde las** (de las 20:00 a la 1:00, de media en media hora; 23:30 de fábrica) | Sonido › «Graves y madrugada…» › «Noches de viernes y sábado» (en gris con el interruptor apagado) | `noche_finde_desde`, `noche_finde_desde_min` (23 y 30) |
| **…y la madrugada desde las** (de las 22 a las 6; las 2 de fábrica; nunca antes de que empiece la noche) | la misma tarjeta | `noche_finde_madrugada` (2) |
| **Cuánto falta por medir** (texto: «Faltan 3 120 canciones por medir: unos 2 días con la rocola como va hoy.») | Sonido › «La biblioteca…» › «La medida» | (no tiene) |
| **Medir canciones solo con la rocola callada** (interruptor; «El repaso espera a que nada suene; lo de la cola se mide siempre.») | la misma tarjeta | `medida_solo_callada` (0) |

### Revisión de Spotify del 2-12-2026

En la sección Spotify de la ventana única (`RocolaOs.UnicaSpotify.cs`): el primer renglón de estado ya no dice «Lista.» con luz verde si Soloist no puede
tocar (sordo, sin tocar, reiniciándose: lo mismo que `RocolaOsSpotify.PuedePedir` decide para aceptar una pedida) y, cuando la consulta de discos va mal
(Spotify frena, sin internet, falla, sin la llave de la app), sale un renglón ámbar de la API bajo los de la llave (P5); el texto de la memoria de búsquedas
usa los tiempos de verdad de `RocolaOsSpotifyMemoria.CaducaHoras` (con el buscador nuevo las búsquedas guardan 7 días) y su tope real (P7). Orden
`--prueba-unica-spotify`.

### Equipo: «El sistema» y «Reabrir la rocola ahora» (4-12-2026, mejoras elegidas por el dueño 4, 7 y 3 de la lista del 2-12-2026)

En la sección Equipo (`RocolaOs.UnicaEquipo.cs`, `RocolaOs.UnicaEquipoHora.cs`): la pestaña nueva **«El sistema»** (tercera) y una tarjeta nueva en «La rocola».

| Dónde | Qué | Cómo |
|---|---|---|
| Equipo › Hora y reinicio › REABRIR LA ROCOLA | «Reabrir la rocola ahora» (pregunta antes; conserva créditos, cola y lo que suena) | `RocolaOs.ReabreConservando` (marca `rocola-xp-reinicio` y SIGUSR1); solo con el lanzador (`ROCOLA_LANZADOR=1`, lo pone `usr/bin/rocola`): sin él, en gris con el motivo |
| Equipo › El sistema › FECHA Y HORA | la fecha y la hora de ahora, de dónde vino, «Poner la hora de internet ahora» y «Poner a mano…» (hojita con año, mes, día, hora y minuto; pregunta antes; fechas de 2026 a 2099) | `RocolaOs.Hora.cs` llama al guion `usr/bin/rocola-hora` (`internet` / `poner AAAA-MM-DD HH:MM`) por su nombre |
| Equipo › El sistema › ACTUALIZACIONES | «Instalar las actualizaciones de madrugada» (`actualiza_madrugada`; `actualiza_desde` 4 y `actualiza_hasta` 9 solo en `rocola_os.txt`) y el aviso «Hay un sistema nuevo esperando» | `RocolaOs.ActualizaMadrugada.cs` |

(La sección «Actualizaciones» de la fase 2 del encargo E recogerá el interruptor y el aviso de la tarjeta ACTUALIZACIONES de «El sistema».)

### Billar: «Corregir las bocinas con el celular…» (4-12-2026, encargo D de sistema-49)

Hoja interior nueva de la sección Billar (`RocolaOs.BocinasCelularHoja.cs`; la tarjeta MODO BILLAR tiene ahora dos botones: «Afinar con el celular…» y «Corregir las bocinas con el celular…»).

| Dónde | Qué | Cómo |
|---|---|---|
| Billar › Corregir las bocinas › 1 TOCAR EL BARRIDO | «Tocar el barrido» / «Parar el barrido» (31 s, mono, rocola callada) | `RocolaOsBocinasToca` / `RocolaOsBocinasPara` por la salida nueva |
| … › 2 LEER LAS GRABACIONES | «Leer las grabaciones de la memoria USB» (solo lee), «Olvidar lo leído» | `RocolaOsBocinasCelular.LeeLaUsb` (hilo de fondo) |
| … › 3 LO QUE SE MIDIÓ | gráfica (cada lugar, promedio, objetivo, corrección) | `BocinasGrafica` |
| … › 4 DECIDIR DE OÍDO | «Escuchar con la corrección» / «sin ella», «Dejar de comparar», «Quedarme con la corrección», «Usar la corrección de las bocinas», «Quitar la corrección guardada» | `RocolaOsBocinasEscucha`; claves `bocinas_celular_curva`, `bocinas_celular_usar` |

La corrección sustituye a la afinación de 8 bandas mientras esté guardada y encendida; la hoja «Afinar con el celular» sigue como estaba.

### Actualizaciones (4-12-2026, fase 2 del encargo E) y dónde quedó «Fecha y hora»

Novena sección de la columna, entre Equipo y Archivos (`RocolaOs.UnicaActualizaciones.cs`), con dos pestañas: **El sistema** (versión que corre y última publicada, Buscar ahora, Descargar con progreso, Detener, Reiniciar ahora / Más tarde, resultado tras el reinicio, «Actualizarse sola», «Instalar las actualizaciones de madrugada» con su aviso, lo último de `rocola_actualizaciones.txt`) y **Las portadas** (el paquete y la versión del catálogo abierto).

| Antes | Ahora |
|---|---|
| Equipo › El sistema › ACTUALIZACIONES (interruptor de madrugada y aviso) | Actualizaciones › El sistema › CUÁNDO SE ACTUALIZA |
| Equipo › El sistema › FECHA Y HORA | **Equipo › Hora y reinicio › FECHA Y HORA (tercera pestaña de Equipo, 4-12-2026: en «La rocola» ya no cabía a 1024x768)** (botones «Hora de internet» y «Poner a mano…»; la hojita «Poner a mano» igual) |
| la pestaña «El sistema» de Equipo | ya no existe (Equipo tiene tres: «El monitor», «La rocola» y «Hora y reinicio») |
| (nada: `actualizar_solo` no tenía mando en la ventana unica) | Actualizaciones › El sistema › «Actualizarse sola» |


### Sacar la bitácora en una memoria USB (4-12-2026, encargo G)

Tarjeta nueva **SACAR LA BITÁCORA** en Equipo › La rocola (columna derecha, bajo EL DISCO DE LA MÚSICA; `RocolaOs.UnicaEquipoGuardaUsb.cs`; lo que hace, `RocolaOs.GuardaUsb.cs`, función `guarda_usb`). Es la forma de sacar la bitácora y el diagnóstico de la rocola que sustituye al buzón de «Rocola en casa», que se elimina. Botón «Guardar en la memoria USB» (en gris con su motivo si no hay memoria, si es de formato de Linux, si está protegida o sucia) y «Otra memoria» (con dos o más). Guarda en una carpeta nueva `rocola-AAAA-MM-DD-HHMM` de la raíz, sin pisar ni borrar nada, montando con escritura solo mientras guarda (FAT32, exFAT y NTFS por ntfs3, nunca con `force`). **Nunca guarda llaves**: ni nada con permisos 0600, ni los archivos de llaves, ni la cuenta de Spotify ni los datos de Soloist; lo que lleve el valor de una llave sale como «[llave]». Prueba: `--prueba-guarda-usb` y `Pruebas/RocolaOs/guarda-usb/prueba.sh`.


### El gestor de archivos nuevo y agregar música desde una USB (4-12-2026, encargo AR)

La sección **Archivos** ya no tiene pestañas: es un gestor de escritorio (`RocolaOs.UnicaArchivos.cs`, `RocolaOs.ArchivosGestor.cs`, `RocolaOs.ArchivosGestorPiezas.cs`), la maqueta aprobada `OBRA_49/maquetas/archivos/`. A la izquierda los **lugares** (Datos de la rocola, Música de la rocola -solo para mirar-, cada USB con su espacio libre y la Papelera); arriba ◀ ▲, la ruta tocable y los botones ▦ ☰ (la vista se recuerda, clave `archivos_vista`, de fábrica iconos); abajo la barra de acciones con dibujito y una línea de estado. Clic derecho = las mismas acciones; Escape o REGRESAR sube una carpeta y en la raíz vuelve a Lugares. Copiar: carpeta entera o canciones marcadas con casillas, con la pregunta «8 canciones, 34 MB, a Música de la rocola → «Los Cuervos del Sur»; ya están 2: se saltan», 1 GB libre de margen, escritura a nombre provisional y renombrado, nunca se borra ni pisa nada de la música (mismo nombre y tamaño se salta; otro tamaño queda «(2)»), en un hilo de fondo con `sync` al final. Dos botones: verde «Copiar a la música de la rocola» y gris «Copiar a los datos». La música nueva entra a la pared cuando la rocola está libre o al cerrar la ventana (`RocolaOsMusicaLatido`/`RocolaOsMusicaEscanea`, que llama a `LoadMusicFolder`). Gris con su motivo: sin USB, sin espacio, disco «sin revisar», lugar solo para mirar, música en un disco de solo lectura. Piezas nuevas del marco: `UnicaTarjeta.Plana`, el gancho de Escape de las piezas (`IUnicaAtiendeEscape`) y `clicd:X:Y` en `ROCOLA_PULSA`. Sin `ROCOLA_OS` no se ofrece.
