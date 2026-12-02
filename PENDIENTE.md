# Lo pendiente de la rocola (para seguir con otra IA)

Escrito el 28-11-2026 y puesto al dia el 2-12-2026 (lo del 30-11 al 2-12 esta en las primeras entradas de `AGENTS.md`). Rama de trabajo: `claude/modest-carson-fa2v2n` (la unica; HD esta suspendida).

## 0. Antes de tocar nada (para el orquestador)

1. **Lee `AGENTS.md` entero.** Son las reglas y decisiones del dueno, de la mas nueva a la mas vieja. Una decision nueva sustituye a la vieja cuando lo dice. Si algo choca, manda lo mas reciente.
2. **El programa** es `sistema/rocola/Xp` (`rocola-xp`, C# .NET 10, NativeAOT, Linux propio «Rocola OS» con Buildroot). La rocola de Windows XP (`Rocola/`) NO se toca.
3. **`Codigo/`** es el codigo de XP traducido. Solo se cambia por **ganchos de una linea** (`// ROCOLA OS gNNN: (XP) <linea original> — <explicacion>`), registrados en `RocolaOs/GANCHOS.tsv`. Lo nuevo va en `RocolaOs/RocolaOs.*.cs`. Comprobar siempre con `python3 Pruebas/RocolaOs/ganchos.py` (debe decir `TODO BIEN`; la base de los ganchos es 2e03c01 desde el 2-12-2026, la limpieza del codigo muerto; antes 2789bd0, el derribo de la ventana de ajustes de XP, y 966740d). Para mover la base cuando en `Codigo/` se quitan lineas de verdad: `Pruebas/RocolaOs/ganchos_base.py` (sus pasos, en su cabecera).
4. **Compilar:** `cd sistema/rocola/Xp && dotnet build RocolaXp.csproj -c Release` (10 avisos es lo normal, 0 errores).
5. **Pruebas:** `Pruebas/RocolaOs/<grupo>/prueba.sh bin/Release/net10.0 [partes]` (o `aot:CARPETA` para NativeAOT). Las pesadas, con el candado: `flock -o /root/rocola-trabajo/fase11/pesado.lock ...` y una carpeta `W=` propia. Matar solo los procesos propios por PID (nunca `pkill -f rocola-xp.dll`).
6. **Reglas que no se rompen:**
   - Nunca subir llaves, la cuenta de Spotify, el binario de Soloist ni letras de Microsoft (el repositorio es publico).
   - No lanzar compilaciones de GitHub (sistema, catalogo, programa, casa) sin que el dueno lo pida.
   - No decir que algo funciona en el A4 (la computadora de la rocola) sin probarlo alli. Distinguir prueba automatica, visto y medido.
   - Nada visual nuevo sin una maqueta que el dueno apruebe antes.
   - En los guiones del sistema: nada de `stat` (BusyBox sin el); probarlos con el BusyBox del sistema.
   - Cada idea visual con su interruptor persistente (salvo que el dueno diga otra cosa); todo apagado debe quedar como XP en el cielo.
   - Hablar con el dueno en espanol sencillo, sin jerga.
   - **Los videos ya no reciben soporte (decision del dueno del 2-12-2026):** nada de mejoras, arreglos ni pruebas nuevas para los videos, y no se retira nada de lo que hay (ver §4b). No proponer trabajo sobre videos.
   - Al terminar algo: commit en la rama (mensaje en espanol) y `git push -u origin claude/modest-carson-fa2v2n`; anotar la decision o el estado en `AGENTS.md` (al principio de la lista, con fecha, cita del dueno y lo hecho).
7. **Reparto sugerido:** el orquestador lee, decide, reparte y REVISA (capturas, pruebas, diff); el programador escribe el codigo en ramas aparte y entrega con pruebas que fallen con el codigo de antes y pasen con el nuevo. Revisar siempre las capturas de lo visual antes de juntar.

## 1. La compilacion del sistema

- Hecha: sistema-47 publicada el 29-11-2026 (completa, run 46195301176, con radeonsi para el A10).
- **sistema-48: NO lanzada.** El dueno dijo «no lanses, haremos mas cosas, sera una actualizacion pesada de puros fixes». Todo lo de la rama desde sistema-47 esta revisado y probado en Linux (JIT y, las huellas del sonido y del cielo, en NativeAOT). Cuando el dueno la pida basta la **rapida** (`rocola-sistema.yml`): desde sistema-47 solo cambiaron el programa, `rootfs_overlay`, `initramfs/init` y documentos. Se estrena con el A10-7870K.

## 1b. La ventana unica de ajustes (Ctrl+F3): HECHA, con sus pruebas al dia

Aprobada por el dueno el 1-12-2026 («Haz todo como veas que es mejor»). Todo esta en `sistema/rocola/Xp/REDISENO_AJUSTES/` (`PROPUESTA.md`: lo aprobado, «La obra» y **donde quedo cada mando de las dos ventanas viejas**; los dos inventarios; la maqueta).

- **HECHO y subido (1-12-2026):** el marco (`RocolaOs/RocolaOs.Unica*.cs`; el comentario del principio de `RocolaOs.Unica.cs` explica como se declara una seccion), las ocho secciones (Sonido, Bocinas, Billar, Spotify, Cielo, Pantalla, Equipo, Archivos), la luz de internet de verdad (`RocolaOs.Red.cs`), EL CAMBIO (Ctrl+F3 abre siempre la ventana unica, tambien sin `ROCOLA_OS`; Ctrl+F4 ya no abre nada) y EL DERRIBO de las dos ventanas viejas: la de Ctrl+F4 (unas 2 850 lineas de `RocolaOs/`) y la de XP (2 969 lineas de `Codigo/`, solo quitadas; las piezas `Tarjeta`, `Deslizador`, `Interruptor`, `BotonPlano` y `CurvaEqView` pasaron a `Nativo/PiezasAjustesXp.cs`). La base de los ganchos es 2789bd0 (197 ganchos; se fueron g563-g588 y g85). 52 claves de `rocola_config.txt` quedaron FIJAS en su valor de fabrica (ya no se leen ni se escriben: las 44 de pulido, `cielo_por_hora`, tres de las nebulosas de XP, las dos de la carga de caratulas y los dos FPS de animacion); `estrella_espejo=` sigue viva sin mando (la cambian los presets; «Calidad: Alta» la enciende); las claves F5 de `rocola_os.txt` y `nebulosas` siguen siendo claves que el programa lee, sin mando. `billar_nuevo` y `relleno_huecos` NO se quitaron (la primera la nombran las pruebas; la segunda aun la consulta el respaldo de `AbreMp3`).
- **Como se prueba:** `--prueba-unica` (con `ROCOLA_OS=1`; 373 bien); las pruebas tocan los mandos por su nombre con `ROCOLA_PULSA="S:toca:Unica:<nombre>"` (tambien `UnicaSeccion:<id>`, `UnicaPestana<N>`, `UnicaListo`, `UnicaVolver`) y abren en un sitio con `ROCOLA_VENTANA_UNICA_VA="seccion"`, `"seccion#N"` o `"seccion/hoja"`; con `ROCOLA_VENTANA_UNICA_COMPRUEBA=1` la ventana apunta en la bitacora que la clave de XP de cada mando existe.
- **HECHA LA ETAPA 4 (1-12-2026; tres programadores, cada entrega revisada, juntada y repetida por la sesion con el programa definitivo, JIT):** las baterias que abrian las ventanas viejas manejan ahora la ventana unica por el NOMBRE de cada mando: `pantalla` 63 bien y 0 mal (2 sin correr: faltan el BusyBox del sistema y la referencia congelada), `imagen` 41/0, `archivos` 17/0 (con `--prueba-archivos` dentro), `salida-audio` 29/0, `salida-nueva` 138/0 (con la escena nueva `volumen-hoja`), `billar-nuevo` 110/0, `cadena-nueva` 125/0 y `mp3.sh` 100/0, `catalogo hoja` 5/0 (estas cinco, corridas por su programador con el programa de la rama; no repetidas por la sesion). La bateria nueva `Pruebas/RocolaOs/unica/prueba.sh` (las ocho secciones con sus pestanas y hojas, sin `ROCOLA_OS`, el teclado, Ctrl+F4, la moneda, la prueba de noche, SIGTERM/SIGUSR1/SIGKILL con la ventana abierta, el ecualizador, «Medir este equipo» y el diagnostico): 139 bien, 0 mal; `nivel0/prueba.sh` 45/0. SE RETIRARON, porque comparaban la ventana de XP hoja por hoja con la referencia congelada y ya no pueden coincidir: 14 escenas de `Ventanas/guiones/escenas.sh` (`tab`, las `f3…` y `avisoviejo`), sus ayudas (`vistas_f3.py`, `teclas_tab.py`, `bateria_f3.py`, `bateria_eq.py`, `compara_medir.py`, `compara_aviso.py`, `traduce_v3.py`), el arnes `VistasAjustes/` y los recorridos `hojas` y `ctrlf3` de la comparacion del nivel 0. `Qemu/pantalla.py` va con Ctrl+F3 y solo teclado (las mismas teclas pasan fuera de pantalla en la escena `teclado2` de `pantalla`; en QEMU NO se corrio). SIN CORRER: lo que necesita la referencia congelada (no esta en esta maquina) y las escenas de `Recorridos`, `RapidoGeneral` y `Tarjeta` pasadas a `toca:` (solo sintaxis).
- **Arreglos que salieron al rehacer las pruebas (1-12-2026):** EL FOCO DEL TECLADO: al rehacerse la pagina (elegir un tamano, cambiar de pestana o de seccion, abrir o cerrar una hoja interior) el foco se iba a «Listo» (otro Intro cerraba la ventana); ahora lo recibe la pieza que se llama igual en la pagina nueva o, si no hay, la primera (`UnicaVentana.Pagina`, `Hoja.PiezaLlamada`). El nombre de un boton de texto cambiante sigue a su texto. Y AL CERRAR LA VENTANA SE APUNTA EN LA BITACORA LO QUE SE MOVIO («[ventana-unica] cerrada; se movio: Modo billar = 1; …»), que se habia perdido con las ventanas viejas.
- **Sin probar:** nada de la ventana nueva en el A4 ni en el A10, ni con una tarjeta de sonido, un monitor, Soloist o Spotify de verdad; NativeAOT.

## 1c. El buscador nuevo: HECHO (1 y 2-12-2026)

Aprobado por el dueno el 1-12-2026 («Lo del buscador hazlo como me recomiendas»). Todo esta en `sistema/rocola/Xp/REDISENO_BUSCADOR/` (`INVENTARIO.md`, `PROPUESTA.md` con «Como va la obra», la maqueta y `maqueta-fuentes/motor.js`).

- **Hecho y subido:** el motor (`RocolaOs.Buscador2*.cs`, funcion `buscador2`: faltas, como suena, a medias, pegado, apodos de `rocola_apodos.txt`, un solo orden), las sugerencias y la correccion debajo del teclado (`RocolaOs.BuscadorSugerencias*.cs`, funcion `sugerencias`), el disco dorado «Lo mejor de ARTISTA» (`RocolaOs.DiscoDorado*.cs`, funcion `disco_dorado`) y Spotify sin esconder lo local (`RocolaOs.BuscadorEspera.cs`: casillas reservadas, una pregunta por consulta a los 400 ms). Se quitaron «Canciones de ARTISTA» y «LAS MEJORES CANCIONES DE…».
- **Queda:** B9 (el catalogo con las canciones mas escuchadas de cada artista), solo cuando el dueno pida esa compilacion; del disco dorado, el borde dorado del panel de la lista y la fila elegida en dorado (pedian mas de un gancho).
- **Sin probar:** con Spotify y Soloist reales, con el catalogo abierto de verdad, y nada en el A4 ni en el A10.

## 1d. El codigo muerto: QUITADO (2-12-2026)

El dueno: «Busca codigo muerto en todo el programa». Hecho con una herramienta propia (`sistema/rocola/Xp/Pruebas/CodigoMuerto/`, su LEEME dice los pasos y lo que NO sabe ver): unos 350 simbolos fuera, 1 155 lineas de `Codigo/` y 399 de lo propio; la base de los ganchos paso a 2e03c01; el binario NativeAOT quedo con los mismos metodos y el mismo codigo.

- **Regla que salio de ahi:** antes de dar algo por muerto hay que compilar tambien las pruebas que se compilan aparte (`Pruebas/*/…csproj`, `Pruebas/RocolaOs/atraccion-semana`): usan miembros que el programa no usa.
- **Sin quitar, a sabiendas:** campos que solo se escriben, constantes de tablas de API, enlaces a bibliotecas, lo de los tres archivos enlazados del programa retirado, y lo de los videos.
- **Espera la decision del dueno (no se toco):** el paquete `rocola-spotify` del sistema (librespot, sin uso desde Soloist; quitarlo pide la COMPLETA), las carpetas `sistema/rocola/Consola` y `Motor` (el programa retirado; de ahi solo se toman tres archivos), las demos de `herramientas/`, y las pruebas del port que comparan con la referencia congelada (no compilan sin ella).
- **Falta:** una publicacion NativeAOT con el arbol final (las baterias `.sh` enteras se corrieron el 2-12-2026 con todo junto: ver §3).

## 1e. La revision de Spotify del 2-12-2026: HECHA Y JUNTADA

El dueno: «Busca mejoras y solucion de errores y bugs en todo lo relacionado a Spotify». Todo esta en `sistema/rocola/Xp/REVISION_SPOTIFY_2026-12-02.md` (cada hallazgo, lo que se hizo y la lista del dueno) y en la primera entrada de `AGENTS.md`.

- **Hecho y subido:** los cuatro paquetes (N el nucleo y la sustitucion, C la API y el buscador, P la pared, las letras y la ventana, S el vigilante y el buzon), con tres seguros que puso la sesion en el nucleo (la pregunta de vida solo vale si Soloist ya la contesto; el rechazo de un play se comprueba solo; la red lenta no es un Soloist sordo).
- **Lo que hay que mirar la primera vez con el Soloist de verdad** (la bitacora `rocola_spotify.txt` lo dice sola): si sale «Soloist contesta a la pregunta de vida» (entonces el aviso de «congelado» esta armado) o «nunca la ha contestado: NO se usa»; si sale algun «OJO: Soloist contesto con error al play … y DESPUES la toco» (entonces lo supuesto de su API esta mal y hay que revisar N4); y los «ms del play» de cada cancion.
- **Decisiones de la sesion que el dueno puede cambiar:** quien escribe con las flechas pregunta a Spotify a los 1,2 s de la ultima letra (no a los 0,4 s); el freno de las sustituciones (2 seguidas que no empiezan: 10 minutos con tus MP3).
- **Espera la decision del dueno:** las 8 cosas de la lista del final de `REVISION_SPOTIFY_2026-12-02.md` (cambian lo que se ve o se oye) y quitar el paquete viejo `rocola-spotify`.
- **Falta:** correr la bateria del vigilante (`sistema/rocola/Pruebas/Soloist/prueba.sh`) con el BusyBox del sistema (con el de la maquina de pruebas 9 casos viejos fallan igual con los guiones de antes); una escena propia para la poda de la memoria del catalogo; NativeAOT.
- **Sin probar:** NADA con Soloist, Spotify ni LRCLIB de verdad; nada en el A4 ni en el A10.

## 1f. Las mejoras de rendimiento y funcionalidad del 2-12-2026

El dueno: «Busca mejoras en todo el programa, de rendimiento y funcionalidad, también con el modo Spotify busca optimizaciónes de rendimiento y funcionalidad». Todo esta en `sistema/rocola/Xp/REVISION_MEJORAS_2026-12-02.md` (lo que se encontro, lo decidido, **§1b lo hecho y juntado** y §3 la lista del dueno, 13 cosas).

- **Hecho y subido:** L (el arranque: arranque seguro tras 4 caidas, la hora cada 2 min, reintentos de musica, recorte de `rocola.txt`), V (la rocola a distancia: `/run/rocola-vivo.txt`, la orden «ajuste», «cuando este libre», el diagnostico a pedido, los avisos de Rocola en casa, la semana con el reloj mal) y F (el trabajo de fondo y la memoria: copias, huecos, listas, tablas sin basura, bitacora, nebulosas, vidrio, catalogo). Las 26 huellas del sonido y las 3 del cielo, iguales.
- **Comportamiento nuevo que el dueno debe saber:** (1) si la rocola se cae 4 veces seguidas, se abre SIN lo propio de Rocola OS (suena y se ve como la de XP; vuelve a lo normal al siguiente encendido); (2) el repaso de huecos de los MP3 ya no corre si el mando «Arreglar agudos y huecos de MP3 viejos» esta apagado (de fabrica lo esta); (3) desde casa se puede pedir el diagnostico completo, que ocupa la pantalla unos minutos cuando la rocola esta libre; (4) la orden «ajuste» cambia ajustes de Rocola OS desde casa.
- **Para probar en el A4 con el diagnostico completo** (no se puede decidir aqui): las variables `DOTNET_gcConcurrent=0` y `DOTNET_GCgen0size=0x2000000` en `/usr/bin/rocola`.
- **Falta:** la compilacion de «Rocola en casa» (solo si el dueno la pide: sin ella el tablero de casa no ensena los avisos nuevos ni la tarjeta «Cambiar un ajuste»); correr `Pruebas/Lanzador` entero con el BusyBox del sistema o en QEMU.
- **Sin probar:** nada en el A4 ni en el A10; el diagnostico a pedido de punta a punta; el modo seguro con una rocola de verdad cayendose.

## 2. Lo que solo puede hacer el dueno (darle los pasos)

1. **El convertidor nuevo (SMSL SU-1):** del SMSL PO100 al SU-1 por **cable optico**; el SU-1 con su propio **cargador de celular de pared**; elegir la entrada OPTICAL con SOURCE; salidas RCA a las entradas A y B del amplificador; bajar un poco las perillas A y B (el SU-1 manda ~2 V, el PROZOR ~1 V).
2. **Bajar a cero las dos perillas de microfono** del amplificador (en la foto estan subidas sin microfono: meten soplido y zumbido).
3. **Con el SU-1 ya puesto, «Ajustar el amplificador…»** (Ctrl+F3 → Bocinas): la hoja trae los cuatro pasos para este amplificador (perillas de la rocola y de microfono a cero; subir las dos de la rocola por igual con la senal; que no se prenda la luz de recorte; las de microfono en cero si no se usan). Y, si quiere, **«Medir el convertidor…»** con un cable de la salida del SU-1 a la entrada azul de la placa (amplificador apagado): OJO, el SU-1 da 2 Vrms y satura la entrada de linea de la placa: bajar antes la captura. Propone el techo; con el SU-1 deberia quedar en -1 dBTP y el nivel en -18 LUFS.
3b. **Comprobar que «Modo billar» esta encendido en el bar** (Ctrl+F3 → Billar): los dos canales del amplificador llevan zonas distintas; en mono todas oyen lo mismo. **«Afinar con el celular»**, mejor con la app en dBC (en dBA tambien vale: la tabla se corrigio el 1-12-2026).
3c. **Mirar Ctrl+F3 → Sonido → «La biblioteca»:** dice cuantas canciones no caben a su volumen y, solo si hace falta, propone otro nivel con su boton (despues se sube la perilla del amplificador para compensar).
3d. **Probar de oido** los dos interruptores que vienen apagados en Ctrl+F3 → Sonido: «Arreglar agudos y huecos de MP3 viejos» y «Tono parejo entre canciones» (este ultimo solo actua en canciones que tienen la huella de tono de XP: ver §4). El relleno de huecos (`relleno_huecos=1` en `rocola_os.txt`) no tiene mando.
4. **El A10-7870K:** comprobar que la tarjeta madre es FM2+ y actualizar su BIOS para Godavari con el A4 todavia puesto, antes de cambiar el procesador.
5. **Datos que faltan:** marca y modelo del amplificador; cuantos pares de cable llegan al borne rojo; los ohms de las cajas de fuera; como estan conectadas las zonas (para B6, zonas del billar). Con esos datos, revisar la carga de las bocinas en paralelo (puede bajar de 2 Ω) y el cable delgado (recomendar calibre 14-16) con un instalador.
6. **Con el A10 ya puesto (sistema-48):** correr el «Diagnostico completo» de Ctrl+F3 -> Equipo -> La rocola y mirar las marcas de tiempo del arranque (Rocola en casa, `arranque`); si algo va lento, apagar en Ctrl+F3 -> Pantalla -> «Vidrio que desenfoca» los cuatro vidrios que desenfocan (vienen encendidos con 4 nucleos o mas; lo que cuestan en el A10 no esta medido). Comprobar que al prender encuentra la musica (ahora la recuerda del arranque anterior: `/rocola/datos/rocola_discos_memoria.txt`; si se anade una carpeta «musica» nueva, sale al SEGUNDO encendido).
7. **Probar en el A4 y oir:** nada de lo de noviembre se ha oido ni probado en el A4 (cadena nueva, salida nueva, bajo virtual, aurora G, clima, letra, fiestas, Spotify con Soloist real).

## 3. Pruebas que quedaron sin rehacer o fallando

Rehacerlas para el sonido de ahora (la cadena vieja ya no existe; ver `sistema/rocola/Xp/CADENA_NUEVA.md`, «Fase 2: lo hecho»):

- **Comparan contra la cadena de XP y fallan por diseno:** ~~`spotify-xp` escenas `nivela` y `speq`; `noche-video`; `sustitucion`; `volumen`; `salida-audio`~~ (actualizadas/retiradas el 29-11-2026, falta ejecutarlas en Linux); quedan las escenas de `nivel0` contra la copia congelada (aef2211) y los guiones de la rocola de XP en `Pruebas/Windows` (requieren Linux y `/root/rocola-trabajo/referencia-xp`).
- **`cielo`, 9 de 61 fallan, ninguna por el borrado:**
  - ~~el calendario de diciembre en `sol_y_calendario.py`~~ (corregido el 29-11-2026: `{d:02d}` para diciembre 1-9; falta correr en Linux);
  - ~~«APAGADO = XP (mio-claves0)» y «DE NOCHE = XP»~~ (causa hallada el 29-11-2026: `aurora_vibra=1` de fabrica desde `90a3da56`; corregido en `cielo/prueba.sh` apagando `aurora_vibra=0` en `mio-claves0` y `noche`; falta correr en Linux);
  - 5 escenas necesitan `/root/rocola-trabajo/maquetas/datos-base`, que no existe en una maquina nueva: rehacer esos datos o la prueba.
- ~~**`salida-nueva` parte `salud`:** depende del tiempo (con la maquina cargada la ganancia se fija por la estimacion antes de que llegue la medida). Hacerla determinista.~~ (hecha determinista el 29-11-2026 con `espera-medida` en `salida-nueva/prueba.sh`; falta correr en Linux).
- **El respaldo de la salida nueva** (plughw/default con remuestreo de ALSA cuando la tarjeta no acepta 44,1 kHz por hw:) no esta probado de punta a punta: el plugin de prueba `lazo` no deja convertir frecuencias. Probarlo con otra tarjeta falsa o en el A4.
- **Comprobar que las pruebas nuevas fallan con el codigo de antes** en las mejoras P3/P6/P9/P10 (copias, 44,1 kHz al entrar, noche pareja, espera): no se llego a correr contra a9de345.
- Correr las baterias en **NativeAOT** donde solo se corrieron en JIT (andamio, cadena-vieja).
- `Pruebas/RocolaOs/pantalla`: los dos «NO» son del entorno (BusyBox de QEMU y la referencia con trazas); en una maquina con ellos deben pasar.

### Corrido en Linux el 30-11 y 1-12-2026 (programa final, 4 nucleos)

- **Sin fallos:** cadena-nueva 125, billar-nuevo 109, salida-nueva 135, salida-audio 29, huecos 65, volumen 16, noche-video 9, archivos 101, atraccion-semana 22, cielo-fiestas 152. Pruebas nuevas: `--prueba-cadena-nueva hashcadena|fft|sumapar` (el sonido da lo mismo que antes de las mejoras de rendimiento), `--prueba-cielo-huella` (las mallas del clima), `cielo-vidrio/fabrica.sh` (lo de fabrica del vidrio y la luna), `sistema/rocola/Pruebas/Lanzador/prueba-discos-memoria.sh` (la memoria de `rocola-discos`, con `busybox ash`).
- **`sustitucion` (10 mal) y `convierte` (3 mal): REHACER LA PRUEBA.** Sus escenas `isrc`, `titulo`, `sinsesion` y `seguida` (y en `convierte` lo de `rocola_volumen.txt` y «sin ROCOLA_OS no hay bitacora») esperan mensajes y archivos de la cadena vieja borrada el 28-11-2026 (el 29-11 solo se pusieron al dia `nivelmp3` y `sombra`, en Windows y sin correr). De paso, mirar en `isrc` por que la cancion sustituida vuelve a salir «sin medir» la segunda vez (no hay `rocola_medida_nueva.txt` en esa escena): puede ser de la escena (canciones de menos de 30 s, repaso sin tiempo) o que la medida de la sustituida no se guarde.
- **`cielo`:** 5 fallos del entorno (faltan `/root/rocola-trabajo/maquetas/datos-base` y el binario NativeAOT de `reloj`) y `medio` (compara dos capturas con nubes que derivan: 8 niveles frente a 6 de holgura; repetir con la maquina sin carga o subir la holgura).
- **`aurora-vibra` entera con el programa del 1-12-2026 (buscador nuevo incluido): 33 bien, 0 mal.**
- **`aurora-vibra` «APAGADO = XP (aurora_vibra=0, cielo vivo encendido)»: RESUELTO (1-12-2026).** No era la carga de la maquina: fallaba siempre con los mismos numeros porque desde la revision grafica del 30-11-2026 el filo de las pastillas de vidrio solo se dibuja donde XP pinta la pastilla, y la rama de antes (sistema-47) lo dibujaba en mas sitios. Con el vidrio apagado en los dos programas las cintas son IGUALES (comprobado); la escena lleva ahora `vidrio=0` en las dos corridas.
- **`letra-cielo`:** necesita `BASE=` (la compilacion de sistema-47) para sus dos comparaciones «APAGADO = antes» y NativeAOT para `reloj`.
- **`pared-generos` `relleno404`** depende del tiempo (2, 4 o 5 discos frente a 5): 99 bien y 1 mal, igual con sistema-47.
- ~~**`asistente` `xp-sinllave`**~~ (1-12-2026: no era «un repintado de mas»: con 4 nucleos el vidrio va encendido de fabrica y el globo de la ayuda se hornea de vidrio; la escena que compara con XP corre ahora con `ROCOLA_EQUIPO_HOLGADO=0`: los 12 globos iguales. Con sistema-47, 32 de 32.)
- `cielo-vidrio` y `rapido-spotify` no tienen `prueba.sh` (solo ayudas); `cadena-vieja` (la fase 1 del borrado: el respaldo de la salida y los datos viejos a la papelera) se llama con tres argumentos (`PROG XP W`).
- Las baterias completas NO se han corrido en NativeAOT (solo las huellas y `fabrica.sh`).

### Comparado con la compilacion de sistema-47 el 1-12-2026 (misma maquina, JIT; cada fallo mirado)

Ninguna diferencia es del programa: lo que falla, falla igual con sistema-47 (pruebas viejas) o era de la prueba y ya esta corregido.

- **`spotify-xp`:** 278 bien y 49 mal con el programa nuevo; 282 y 45 con sistema-47. Las cuatro escenas que diferian (`apagado`, `fabrica`, `mezcla`, `noche`), repetidas solas: 62 bien y 29 mal LAS DOS, los mismos renglones (lo de la corrida entera era la carga de la maquina). `fabrica` ya no pide que `rocola_os.txt` no exista (la marca `vidrio_luna_encendidos`). **REHACER** (fallan igual con sistema-47): `noche` con sus partes `probar`, `probar50`, `madrugada`, `yanoche` (miden la bajada de una cancion de XP con mensajes de la cadena vieja y pulsan «Probar» contando Tab en la ventana de Ctrl+F3, que cambio el 28-11 y va a desaparecer: rehacerla sobre la ventana unica; el modo noche de la cadena nueva lo cubren `cadena-nueva` `noche`, `nochepareja` y `noche2`), `mezcla` (3), `adelantoxp` (4), `adelantoreloj` (2), `repetida` (6), `arranque`, `frecuencia`, `dos`.
- **`catalogo`:** 267 bien y 6 mal. `cargando` era del tiempo (repetida sola, bien). `inactivo` y `sinanidar` (5 mal, igual con sistema-47) comparaban dos capturas de la misma pared con el cielo moviendose detras: corren con el cielo quieto (`cieloquieto`): 10 de 10 las dos.
- **`sustitucion`** 133 bien y 13 mal y **`convierte`** 54 y 3 con sistema-47 (136 y 10, 54 y 3 con el nuevo): las pruebas por rehacer de arriba. **`andamio`** 101, **`letras`** 88 e **`imagen`** 72 sin fallos con los dos (andamio 101 tambien con la ventana unica dentro).
- **`nivel0`:** 52 bien y 2 mal, los dos por lo mismo: su comprobacion de `Codigo/` usaba la base fc7b667; corregida el 1-12-2026 con la base nueva, 2789bd0 (falta volver a correrla: va con las pruebas de la ventana de XP).
- `apagones` y `cadena-vieja` no se corrieron (piden otros argumentos; ver arriba).

## 4. Sonido: lo que falta o se dejo para despues

El dueno aprobo hacer «todo lo recomendado» y dejar B3-B7 para despues de ver la ficha de calidad (Ctrl+F3 → Sonido → «La biblioteca…»). Las propuestas estan en el artefacto «El MP3 al maximo» (claude.ai/artifact/NGcELbrUWjWimyz3gcSpEk) y en `CADENA_NUEVA_A.md`. Antes de hacer cualquiera, **presentarla al dueno y que la apruebe** (regla de esta tarea: primero el plan, luego el codigo):

- ~~**B3** agudos (DSEE con curva fija) con el corte exacto del MP3, priorizando los MP3 de 22/32 kHz.~~ (hecho el 29-11-2026 con aprobacion del dueno: `RocolaOs.CadenaNueva.cs`, `g562`, `cadena-nueva/prueba.sh`; falta correr `.sh` en Linux y oir en el A4).
- ~~**B4** relleno de huecos mejor: no rellenar junto a lineas tonales (acordeon, metales, voz), la banda alta que parpadea, MPEG-2/2.5 y el estereo de intensidad.~~ (hecho el 29-11-2026 con aprobacion del dueno: `RocolaOs.HuecosMp3.cs`, `RocolaOs.Huecos.cs`, `huecos/prueba.sh`; probado en Windows contra MP3 reales de ffmpeg y NLayer; falta correr `.sh` en Linux y oir en el A4).
- **B5** sin huecos en MP3 sin marcas (solo silencio digital y solo en discos continuos).
- **B6** zonas del billar (paso alto, curva y retraso por zona): necesita saber como estan conectadas.
- ~~**B7** giro de fase fijo para las que no caben; paso alto de fase minima~~ (MIRADO Y DESCARTADO en la revision del 1/2-12-2026: un pasa-todo fijo empeora lo ya recortado y el pre-eco del de fase lineal no se oye; `CADENA_NUEVA.md`, «Lo que se miro y NO se hace»: tampoco otro convertidor, trama con forma de ruido, 16x, declip, quitar el pre-eco, techo a -0,5 dBTP, estante de noche a 160 Hz ni el hilo del sonido en tiempo real).
- **Para despues (revision del 1/2-12-2026; presentar antes al dueno):** el «tono parejo» con la medida nueva (hoy lee la huella de tono de XP, que ya nadie actualiza: las canciones nuevas no lo tienen; la pieza va apagada); el des-enfasis comprobado con el espectro; una medida rapida para la espera P10 en el A4; el puente de la tabla B por espectro al cambiar un ajuste del billar; el sinc en Spotify si un dia no llegara a 44,1 kHz; el hilo del sonido en tiempo real SOLO si en el bar aparecen cortes (ahora quedan apuntados en la bitacora de la salida: «corte N…»).
- **Limpieza que quedo:** ~~`Plataforma/VolumenTeclas.cs` aun tiene el paso de 2 % con amixer como respaldo~~ (retirado el 29-11-2026); `RocolaOs.NocheVideo.cs` sigue en uso por `g102` (filtro de graves de noche en mpv junto a `SalidaNuevaVideo`); la via `FuenteOriginal` de `SpectralTap` y las tripas de `GraveMono`/`SalaLocal` viven en `Codigo/` (requeririan mover la base de ganchos `966740d`); `sistema/rocola/Motor` y `Consola` (programa retirado, solo referencia) todavia tienen la IA vieja (EntrenaIa, IaNueva, MaterialIa, CortesIa): preguntar al dueno si se borran tambien.
- **Limitaciones conocidas:** dos notas en la misma banda del bajo virtual se siguen mezclando; la copia vecina que llega tarde entra sin pausa; un master muy aplastado no se junta como copia; un dano de pocos bytes dentro del Huffman se marca pero no se tapa; P10 puede no llegar a tiempo en el A4 con canciones largas.

## 4b. Los videos: SIN SOPORTE desde el 2-12-2026 (congelados como estan)

El dueno: «Todo lo relacionado a los videos ya dejalo [...] los videos ya no recibiran soporte» (`AGENTS.md`, primera entrada). No hay nada pendiente aqui: esta lista es para que nadie lo retome sin que el lo pida.

- **Se queda como esta:** tocarlos con mpv, su sonido por la salida nueva (`RocolaOs.SalidaNuevaVideo.cs`), su medida de volumen con ffmpeg (`rocola_videos_nivel.txt`), su filtro de noche (`RocolaOs.NocheVideo.cs`, g102), la letra VIDEOS y la bateria `noche-video` (se sigue corriendo mientras pase; si falla por algo propio de los videos, se anota y se le dice al dueno).
- **No se junto (y no se propone):** el paquete V de la revision del sonido (ganancia estimada para un video sin medir y medida al entrar a la cola; los videos en mono con paso alto y curva con el modo billar, `billar_videos`; entrada suave de 20 ms). Su parche, sin aplicar: `sistema/rocola/Xp/VIDEOS_SIN_SOPORTE/paquete-V-sin-juntar.patch`.
- **Limitaciones que se quedan:** un video que el repaso de fondo aun no midio suena «a la perilla» (6 a 10 dB sobre las canciones); con el modo billar los videos van en estereo y con su grave; cada video entra de golpe y pierde sus primeros 0,28 s; el video en ventana no existe; la latencia de imagen y voz esta calculada, no medida; el mpv 0.40 del sistema con la tuberia, sin probar; nada de videos probado en el A4 ni en el A10.

## 5. Lo visual

- **Aurora G** (hecha): en la rocola las lomas llegan un poco menos alto y las lineas son menos blancas que en la maqueta (claude.ai/artifact/RRGJ6hYDxkpAHusBug9EAm, opcion G). Si el dueno lo pide, acercarla mas.
- **Fiestas:** las Posadas van del 16 al 23 porque lo eligio la sesion; el dueno puede acortarlas.
- **`luna_camino`** (ENCENDIDA de fabrica desde el 30-11-2026): desde el 1-12-2026 las nubes, la luz de la lluvia y la letra siguen a la luna B donde se pinta (`RocolaOsCieloLuna.LunaDeAhora`). La luna queda a ratos detras de la lista del disco o de las tarjetas del buscador (va detras de todo); si al dueno no le gusta, se apaga en Ctrl+F4 -> Imagen.
- **Vidrio VI1, VI2, VI4, VI6** (los que desenfocan): ENCENDIDOS de fabrica con 4 nucleos o mas desde el 30-11-2026 (con el A4, apagados); vistos en capturas, sin medir lo que cuestan en el A10.
- **Sin decidir (revision grafica del 30-11-2026):** la estrella del asistente cruza por encima de la letra del cielo; el rotulo «Letra: LRCLIB» queda pegado a los adornos del horizonte (subirlo).
- ~~**Ctrl+F4 tiene siete pestanas**~~ (1-12-2026: Ctrl+F4 ya no existe; la ventana unica coloca sola sus tarjetas y las pruebas tocan los mandos por su nombre).

## 6. Otras compilaciones y cosas sin lanzar (solo si el dueno las pide)

- **Catalogo** (`rocola-catalogo.yml`, trabajo «portadas» con `arma_portadas.py`): el paquete de portadas por adelantado para la pared con Spotify.
- **Rocola en casa** (`rocola-casa.yml`): la tarjeta de Spotify del tablero.
- **El navegador de Ctrl+F4** se descarto para siempre (27-11-2026): comprobar que no quedan sus paquetes en el defconfig, ni `rocola-navegador`, ni su pestana, ni el apartado Descargas (la Papelera se queda). Si queda algo, borrarlo.

## 7. Documentos que conviene leer segun el tema

- Sonido: `sistema/rocola/Xp/CADENA_NUEVA.md`, `CADENA_NUEVA_A.md`, `CADENA_NUEVA_B.md`, `CADENA_NUEVA_salida.md`.
- Cielo: `PLAN_CIELO_VIVO.md`, `FASE11_cielo-clima.md`, `FASE11_cielo-fiestas.md`, `FASE11_aurora-vibra.md`, `FASE11_letras.md`, `FASE11_hoja-imagen.md`.
- Spotify: `SPOTIFY_SOLOIST.md`, `FASE11_spotify-nivela.md`, `FASE11_paredes-buscador.md`, `FASE11_pared-generos.md`, `REVISION_SPOTIFY_2026-11-23.md`.
- Sistema: `sistema/LEEME.md`, `sistema/ACT_a10-7870k.md`, `sistema/INTEGRACION_ROCOLA_XP.md`, `sistema/rapida.sh`.
- Juntas y pruebas: `sistema/rocola/Xp/FASE11_JUNTAS.md`, `Pruebas/RocolaOs/LEEME.md`.
