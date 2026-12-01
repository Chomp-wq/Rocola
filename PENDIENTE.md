# Lo pendiente de la rocola (para seguir con otra IA)

Escrito el 28-11-2026 y puesto al dia el 1-12-2026 (lo del 30-11 y 1-12 esta en la primera entrada de `AGENTS.md`). Rama de trabajo: `claude/modest-carson-fa2v2n` (la unica; HD esta suspendida).

## 0. Antes de tocar nada (para el orquestador)

1. **Lee `AGENTS.md` entero.** Son las reglas y decisiones del dueno, de la mas nueva a la mas vieja. Una decision nueva sustituye a la vieja cuando lo dice. Si algo choca, manda lo mas reciente.
2. **El programa** es `sistema/rocola/Xp` (`rocola-xp`, C# .NET 10, NativeAOT, Linux propio «Rocola OS» con Buildroot). La rocola de Windows XP (`Rocola/`) NO se toca.
3. **`Codigo/`** es el codigo de XP traducido. Solo se cambia por **ganchos de una linea** (`// ROCOLA OS gNNN: (XP) <linea original> — <explicacion>`), registrados en `RocolaOs/GANCHOS.tsv`. Lo nuevo va en `RocolaOs/RocolaOs.*.cs`. Comprobar siempre con `python3 Pruebas/RocolaOs/ganchos.py` (debe decir `TODO BIEN`; la base de los ganchos es 966740d desde el 28-11-2026).
4. **Compilar:** `cd sistema/rocola/Xp && dotnet build RocolaXp.csproj -c Release` (13 avisos es lo normal, 0 errores).
5. **Pruebas:** `Pruebas/RocolaOs/<grupo>/prueba.sh bin/Release/net10.0 [partes]` (o `aot:CARPETA` para NativeAOT). Las pesadas, con el candado: `flock -o /root/rocola-trabajo/fase11/pesado.lock ...` y una carpeta `W=` propia. Matar solo los procesos propios por PID (nunca `pkill -f rocola-xp.dll`).
6. **Reglas que no se rompen:**
   - Nunca subir llaves, la cuenta de Spotify, el binario de Soloist ni letras de Microsoft (el repositorio es publico).
   - No lanzar compilaciones de GitHub (sistema, catalogo, programa, casa) sin que el dueno lo pida.
   - No decir que algo funciona en el A4 (la computadora de la rocola) sin probarlo alli. Distinguir prueba automatica, visto y medido.
   - Nada visual nuevo sin una maqueta que el dueno apruebe antes.
   - En los guiones del sistema: nada de `stat` (BusyBox sin el); probarlos con el BusyBox del sistema.
   - Cada idea visual con su interruptor persistente (salvo que el dueno diga otra cosa); todo apagado debe quedar como XP en el cielo.
   - Hablar con el dueno en espanol sencillo, sin jerga.
   - Al terminar algo: commit en la rama (mensaje en espanol) y `git push -u origin claude/modest-carson-fa2v2n`; anotar la decision o el estado en `AGENTS.md` (al principio de la lista, con fecha, cita del dueno y lo hecho).
7. **Reparto sugerido:** el orquestador lee, decide, reparte y REVISA (capturas, pruebas, diff); el programador escribe el codigo en ramas aparte y entrega con pruebas que fallen con el codigo de antes y pasen con el nuevo. Revisar siempre las capturas de lo visual antes de juntar.

## 1. La compilacion del sistema

- Hecha: sistema-47 publicada el 29-11-2026 (completa, run 46195301176, con radeonsi para el A10).
- **sistema-48: NO lanzada.** El dueno dijo «no lanses, haremos mas cosas, sera una actualizacion pesada de puros fixes». Todo lo de la rama desde sistema-47 esta revisado y probado en Linux (JIT y, las huellas del sonido y del cielo, en NativeAOT). Cuando el dueno la pida basta la **rapida** (`rocola-sistema.yml`): desde sistema-47 solo cambiaron el programa, `rootfs_overlay`, `initramfs/init` y documentos. Se estrena con el A10-7870K.

## 1b. EN OBRA: la ventana unica de ajustes (Ctrl+F3)

Aprobada por el dueno el 1-12-2026 («Haz todo como veas que es mejor»). Todo esta en `sistema/rocola/Xp/REDISENO_AJUSTES/` (`PROPUESTA.md`: lo aprobado y «La obra»; los dos inventarios; la maqueta).

- **Etapa 1, HECHA y subida (ff435a07):** el marco (`RocolaOs/RocolaOs.Unica*.cs`; el comentario del principio de `RocolaOs.Unica.cs` explica como se declara una seccion) y la seccion «Sonido» con sus hojas (`RocolaOs.UnicaSonido.cs`). Mientras dura la obra las dos ventanas viejas siguen y la nueva solo se abre con `ROCOLA_VENTANA_UNICA=1` (gancho g655). Orden `--prueba-unica` (con `ROCOLA_OS=1`): 83 bien; manejada con clics y teclas fuera de pantalla (guarda al momento y al cerrar).
- **Etapa 2, EN CURSO (tres programadores a la vez):** Bocinas y Billar; Cielo y Pantalla; Spotify, Equipo y Archivos (y una luz de internet de verdad, `RocolaOs.Red.cs`).
- **Etapa 3, el cambio:** Ctrl+F3 abre la nueva siempre, Ctrl+F4 desaparece, se borran las dos viejas (la de XP en `Codigo/`: la base de los ganchos se mueve a un commit nuevo), los 59 de pulido fijos y las claves sin efecto fuera. OJO (del inventario del derribo): `estrella_espejo=` no se puede ignorar (la apagan los presets); las claves F5 de `rocola_os.txt` (`cielo_sol`, `lluvia`, `vidrio_*`...) las usan las pruebas de «apagado = XP»: se quedan como claves sin mando; `relleno_huecos` SI se consulta (`RocolaOs.Huecos.cs`): mirar antes de quitarla; los modales «¿Se oye bien?» y «¿Se ve bien?» se conservan.
- **Etapa 4:** poner al dia las baterias que abrian Ctrl+F3 o Ctrl+F4 (`pantalla`, `imagen`, `salida-audio`, `archivos`, `billar-nuevo`, `cadena-nueva`, `catalogo` -la hoja Spotify-, `Qemu/pantalla.py`, `spotify-xp` `noche`, las escenas f3* de `Ventanas/` y `nivel0`) y repetir todas.

## 2. Lo que solo puede hacer el dueno (darle los pasos)

1. **El convertidor nuevo (SMSL SU-1):** del SMSL PO100 al SU-1 por **cable optico**; el SU-1 con su propio **cargador de celular de pared**; elegir la entrada OPTICAL con SOURCE; salidas RCA a las entradas A y B del amplificador; bajar un poco las perillas A y B (el SU-1 manda ~2 V, el PROZOR ~1 V).
2. **Bajar a cero las dos perillas de microfono** del amplificador (en la foto estan subidas sin microfono: meten soplido y zumbido).
3. **Medir el convertidor:** Ctrl+F4 → Sonido → «Medir el convertidor...», con un cable de la salida del SU-1 a la entrada azul de la placa (amplificador apagado). Propone el techo; con el SU-1 deberia quedar en -1 dBTP y el nivel en -18 LUFS. Despues «Ajustar el amplificador...» (senal de ajuste, pasos en la hoja).
4. **El A10-7870K:** comprobar que la tarjeta madre es FM2+ y actualizar su BIOS para Godavari con el A4 todavia puesto, antes de cambiar el procesador.
5. **Datos que faltan:** marca y modelo del amplificador; cuantos pares de cable llegan al borne rojo; los ohms de las cajas de fuera; como estan conectadas las zonas (para B6, zonas del billar). Con esos datos, revisar la carga de las bocinas en paralelo (puede bajar de 2 Ω) y el cable delgado (recomendar calibre 14-16) con un instalador.
6. **Con el A10 ya puesto (sistema-48):** correr el «Diagnostico completo» de Ctrl+F3 -> Imagen y mirar las marcas de tiempo del arranque (Rocola en casa, `arranque`); si algo va lento, apagar en Ctrl+F4 -> Imagen los cuatro vidrios que desenfocan (vienen encendidos con 4 nucleos o mas; lo que cuestan en el A10 no esta medido). Comprobar que al prender encuentra la musica (ahora la recuerda del arranque anterior: `/rocola/datos/rocola_discos_memoria.txt`; si se anade una carpeta «musica» nueva, sale al SEGUNDO encendido).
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
- **`aurora-vibra` «APAGADO = XP (aurora_vibra=0, cielo vivo encendido)»:** fallo una vez con la maquina cargada por el color medio de la raya (la aurora entra poco a poco y la ventana de 1,5 s la agarra en otro punto); repetir sola.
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
- **`nivel0`:** 52 bien y 2 mal, los dos por lo mismo: su comprobacion de `Codigo/` usa la base fc7b667, que ya no es la de los ganchos (966740d). Se pone al dia cuando la base se mueva otra vez (el borrado de las ventanas viejas).
- `apagones` y `cadena-vieja` no se corrieron (piden otros argumentos; ver arriba).

## 4. Sonido: lo que falta o se dejo para despues

El dueno aprobo hacer «todo lo recomendado» y dejar B3-B7 para despues de ver la ficha de calidad (Ctrl+F4 → Cadena → «La biblioteca»). Las propuestas estan en el artefacto «El MP3 al maximo» (claude.ai/artifact/NGcELbrUWjWimyz3gcSpEk) y en `CADENA_NUEVA_A.md`. Antes de hacer cualquiera, **presentarla al dueno y que la apruebe** (regla de esta tarea: primero el plan, luego el codigo):

- ~~**B3** agudos (DSEE con curva fija) con el corte exacto del MP3, priorizando los MP3 de 22/32 kHz.~~ (hecho el 29-11-2026 con aprobacion del dueno: `RocolaOs.CadenaNueva.cs`, `g562`, `cadena-nueva/prueba.sh`; falta correr `.sh` en Linux y oir en el A4).
- ~~**B4** relleno de huecos mejor: no rellenar junto a lineas tonales (acordeon, metales, voz), la banda alta que parpadea, MPEG-2/2.5 y el estereo de intensidad.~~ (hecho el 29-11-2026 con aprobacion del dueno: `RocolaOs.HuecosMp3.cs`, `RocolaOs.Huecos.cs`, `huecos/prueba.sh`; probado en Windows contra MP3 reales de ffmpeg y NLayer; falta correr `.sh` en Linux y oir en el A4).
- **B5** sin huecos en MP3 sin marcas (solo silencio digital y solo en discos continuos).
- **B6** zonas del billar (paso alto, curva y retraso por zona): necesita saber como estan conectadas.
- **B7** giro de fase fijo para las que no caben; tono parejo con mejores filtros; paso alto de fase minima.
- **Limpieza que quedo:** ~~`Plataforma/VolumenTeclas.cs` aun tiene el paso de 2 % con amixer como respaldo~~ (retirado el 29-11-2026); `RocolaOs.NocheVideo.cs` sigue en uso por `g102` (filtro de graves de noche en mpv junto a `SalidaNuevaVideo`); la via `FuenteOriginal` de `SpectralTap` y las tripas de `GraveMono`/`SalaLocal` viven en `Codigo/` (requeririan mover la base de ganchos `966740d`); `sistema/rocola/Motor` y `Consola` (programa retirado, solo referencia) todavia tienen la IA vieja (EntrenaIa, IaNueva, MaterialIa, CortesIa): preguntar al dueno si se borran tambien.
- **Limitaciones conocidas:** dos notas en la misma banda del bajo virtual se siguen mezclando; la copia vecina que llega tarde entra sin pausa; un master muy aplastado no se junta como copia; un dano de pocos bytes dentro del Huffman se marca pero no se tapa; P10 puede no llegar a tiempo en el A4 con canciones largas.

## 5. Lo visual

- **Aurora G** (hecha): en la rocola las lomas llegan un poco menos alto y las lineas son menos blancas que en la maqueta (claude.ai/artifact/RRGJ6hYDxkpAHusBug9EAm, opcion G). Si el dueno lo pide, acercarla mas.
- **Fiestas:** las Posadas van del 16 al 23 porque lo eligio la sesion; el dueno puede acortarlas.
- **`luna_camino`** (ENCENDIDA de fabrica desde el 30-11-2026): desde el 1-12-2026 las nubes, la luz de la lluvia y la letra siguen a la luna B donde se pinta (`RocolaOsCieloLuna.LunaDeAhora`). La luna queda a ratos detras de la lista del disco o de las tarjetas del buscador (va detras de todo); si al dueno no le gusta, se apaga en Ctrl+F4 -> Imagen.
- **Vidrio VI1, VI2, VI4, VI6** (los que desenfocan): ENCENDIDOS de fabrica con 4 nucleos o mas desde el 30-11-2026 (con el A4, apagados); vistos en capturas, sin medir lo que cuestan en el A10.
- **Sin decidir (revision grafica del 30-11-2026):** la estrella del asistente cruza por encima de la letra del cielo; el rotulo «Letra: LRCLIB» queda pegado a los adornos del horizonte (subirlo).
- **Ctrl+F4 tiene siete pestanas**, que ya van mas angostas para caber; si se agrega otra, revisar que caben y actualizar los clics de las pruebas (`imagen`, `billar-nuevo`, `salida-audio`, `pantalla`, `Pruebas/Qemu/pantalla.py`).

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
