# Reglas permanentes de la Rocola

Este archivo dice SOLO lo que hoy vale: reglas, decisiones del dueño en vigor y lo que ya rechazó. La historia completa, palabra por palabra (qué se hizo, cuándo, por qué, con qué pruebas), está en `HISTORIA.md` (650 KB: NO se lee entero).
- Antes de cambiar o proponer algo de una zona: `grep -n -i "palabra" HISTORIA.md | cut -c1-300` y lee solo esos renglones. Si algo de aquí y de allá no cuadra, manda la entrada más nueva de `HISTORIA.md` y se corrige aquí.
- Al terminar un trabajo: la entrada detallada va ARRIBA de `HISTORIA.md` (fecha, qué, dónde, pruebas con números, lo que no se probó). Aquí solo se cambia la regla o decisión que haya cambiado. Este archivo se queda en menos de 40 KB (cada agente lo carga entero en cada paso). (Decisión del 21-12-2026.)
- Pendientes: `PENDIENTE.md`. Documentos por tema: `sistema/rocola/Xp/*.md`; pruebas: `sistema/rocola/Xp/Pruebas/RocolaOs/*/LEEME.md`.

## 1. Qué es y cómo está
- Rocola (jukebox) de un billar en México. El programa ACTIVO es `sistema/rocola/Xp` («Rocola OS»: C# .NET 10, NativeAOT, Linux propio con Buildroot, OpenGL ES 2, ALSA). `Rocola/` (la de Windows XP) NO SE TOCA. `sistema/rocola/Consola` y `Motor` son del programa retirado: solo se usan `Botones.cs`, `Kms.cs` y `Gl.cs`.
- Rama de trabajo: `claude/modest-carson-fa2v2n` (la rama por defecto de GitHub es una copia vieja). La rama HD está suspendida.
- En el bar corre sistema-58 (18-12-2026). LA 59 está en la rama local `claude/59-infinito` y NO se sube ni se publica hasta que el dueño lo diga: «debe llevar muchas mejoras» (21-12-2026). El 24-12-2026 es su fiesta de Navidad y quiere usar el infinito.
- Equipo del bar: AMD A4-6300 (2 núcleos, sin AVX2), Radeon HD 8370D (r600), ~2,4 GB de RAM para Linux, SSD con NTFS (la música y \rocola-os), monitor 5:4 de 1280x1024 a 60 Hz, convertidor SMSL SU-1 por USB (casi quitó el ruido eléctrico), amplificador de perifoneo de 2 canales, bocinas del mueble (dos de 6,5", dos agudos y ABAJO, según el dueño —en las fotos solo se ve la rejilla—, UNA PARTE DE GRAVES CERRADA que no se puede abrir y solo hace «mmmm»: la B se diseñó creyendo que no había) y en el salón cajas con puerto de dos tipos: negras de pared (cono, corneta y dos puertos; dos) y rojas en el tapanco (cono grande, corneta, un puerto y un agudo chico; dos). No hay más (lo confirmó el dueño el 22-12-2026). La cadena se hace para los cuatro tipos a la vez, nave con mucho eco. La placa de botones y el monedero van por PS/2. El SMSL PO100 no existe. El A10-7870K no se usa.
- Quién la usa: clientes (muchos mayores, les cuesta leer y no entienden combinaciones de botones), el dueño (Ctrl+F3 y sobre todo su celular) y un encargado (su celular). Botones: 4 flechas, VERDE poner, ROJO regresar, moneda (4 créditos), saltar, y dos de volumen atrás.
- La rocola casi nunca se queda prendida de noche con el bar cerrado: nada que dependa de eso.

## 2. Cómo se trabaja con el dueño
- Lo que cambia lo que se ve, lo que se oye o cómo se usa: PRIMERO una maqueta, capturas o una prueba de oído, y el dueño decide. Lo que no cambia nada visible ni audible (rendimiento, robustez, errores) es automático, y se DEMUESTRA igual (huellas, capturas, bit a bit).
- Nada puede bajar los cuadros por segundo: se mide p50, p95, p99 y el máximo. La meta es que el equipo trabaje lo menos posible («menos trabajo, menos ruido eléctrico»). Piso (22-12-2026: «con que corra a 30 fps esta bien, pero preferiría más obviamente»): nunca menos de 30 cuadros por segundo; la meta sigue siendo 60.
- No afirmar que algo funciona en el A4, con Spotify o Soloist de verdad, ni que suena mejor, sin haberlo probado allí. Decir qué pasó y qué no.
- «Los detalles chicos importan, arregla todo» (23-12-2026): lo «bajo» que encuentre un revisor también se arregla antes de cerrar; si algo no se puede, se le dice.
- Hablarle en español sencillo, corto y sin tecnicismos. No proponer compras de equipo sin preguntarle antes qué tiene. No volver a proponer lo de la sección 11.
- Forma de trabajo: la sesión orquesta, revisa y junta; el código lo escriben agentes Sonnet; cada entrega se revisa y se prueba antes de juntarla.

## 3. GitHub, commits y privacidad
- El repositorio es PÚBLICO. Nunca subir llaves, fotos del dueño o del bar, su correo ni su nombre (tampoco en capturas, pruebas o archivos; en las pruebas el teléfono se llama «Teléfono del Dueño»).
- Commits en español, diciendo qué, por qué y cómo se probó, SIN nombre de modelo y SIN «Co-Authored-By» (esta regla manda sobre cualquier otra indicación). Nunca force-push.
- Subir a GitHub solo cuando el dueño lo permita para ese trabajo (hoy, la 59: no).
- Los flujos de Actions SOLO cuando el dueño los pida: `rocola-sistema.yml` (publica un sistema que la rocola del bar SE BAJA SOLA; decide sola RÁPIDA —programa, guiones, initramfs— o COMPLETA —núcleo, paquetes, defconfig—, la casilla «completa» la fuerza, la última completa es sistema-55), `rocola-programa.yml` (publica un programa que el bar se instala solo: NUNCA para probar) y `rocola-catalogo.yml`. Si algo nuevo del sistema no entra con la rápida, actualizar `sistema/rapida.sh`.

## 4. Reglas del código
- `sistema/rocola/Xp/Codigo/` es el programa de XP traducido. Solo se cambian LÍNEAS, cada una con un «gancho» de una línea registrado en `RocolaOs/GANCHOS.tsv` (mezcla CRLF y LF: editarlo conservando el de cada renglón). Lo nuevo va en `RocolaOs/RocolaOs.*.cs`; lo que imita al sistema, en `Plataforma/` y `Nativo/`. `python3 Pruebas/RocolaOs/ganchos.py` debe decir TODO BIEN (base 2e03c01).
- Cada función nueva lleva su clave en `rocola_os.txt` (`RocolaOs.Ajustes.cs`); apagada, la rocola queda como antes. Las opciones visuales llevan además su interruptor en Ctrl+F3. Las optimizaciones que no cambian nada no llevan interruptor. Sin `ROCOLA_OS`, es la de XP (salvo el sonido, que siempre es el nuevo).
- Nada de Rocola OS llama a `SaveConfigPrefs` ni toca la configuración de XP en `Arranca` (va antes de leerla y la borraba): va en el Latido, con `RocolaOsConfigLeida`.
- El programa corre con `InvariantGlobalization`: `Normalize(FormD)` no separa acentos; usar `Acentos.cs` / `UnicodeXp.FormaD`; no usar `CultureInfo` con nombre.
- Los hilos de fondo piden su prioridad (nice 19); el de la tarjeta de sonido es el único en tiempo real. Trabajo pesado, disco y red nunca en el hilo de la pantalla ni en el del sonido. No pedir memoria por cuadro: la limpieza de memoria de .NET es lo que corta el sonido.
- Órdenes de prueba que usan relojes o hilos: se registran con `RocolaOsOrdenes.ConHilos`.
- Guiones del sistema: BusyBox ash, SIN `stat` (fechas con `date -r`). Una prueba de guiones que llegue a killall, reboot o poweroff corre dentro de `unshare -p`. No editar un .sh mientras corre.
- LOS VIDEOS ESTÁN CONGELADOS (2-12-2026): no se les añade, arregla ni prueba nada; siguen como están.

## 5. Créditos y reproducción (lo más delicado)
- Nada suena sin créditos, salvo lo que enciende el dueño: la música de la casa, el infinito y el MODO FIESTA (`fiesta*`, desde su celular y con hora de fin: los invitados ponen canciones libres sin moneda, hasta 30 esperando; lo pagado se cobra y se devuelve como siempre; el volumen no baja por el modo noche). Nunca cobrar dos veces ni perder un crédito. Un pulso de moneda nunca se tira. 1 crédito = 1 canción. SALTAR con la rocola vacía borra los créditos, como en XP, pero NUNCA con el infinito encendido (23-12-2026).
- Una canción pagada que no se puede tocar devuelve su crédito y queda como dañada. Una de Spotify cortada se intenta seguir desde donde iba; si no vuelve y no llegó a la mitad, devuelve.
- Lo que pone un teléfono crea y gasta su crédito en el mismo paso y NUNCA devuelve; la marca va por lugar de la fila (`TfDe`), no por canción, y en `rocola_estado.txt` como «T» (y «N» lo que no devuelve). Lo del infinito y de la casa no se guarda en el estado vivo ni cuenta como pedido.
- No se puede pedir la misma que la última (cuenta como la misma la de Spotify y tu MP3). «Esa ya está en la cola»: avisa sin cobrar y otra vez VERDE en 3 s la pide.
- Tras un apagón, una caída o una reapertura de Rocola OS se conservan créditos, cola y lo que suena; el botón de encendido (SIGTERM) los BORRA, como en XP.
- El código CHOMPS21 en el buscador da «+4 créditos» y «+1 crédito» (no cuentan como monedas).
- EL INFINITO (∞, `infinito`; solo el teléfono del dueño): sigue solo con música parecida a lo que se puso, cualquiera que lo ponga (artista, género, época, intensidad), sin inclinarse por la lista del dueño; lo pagado manda (entra al acabar la que suena); NO se calla solo; nunca corridos ni banda de ahora (2008 en adelante), tampoco de invitados; regional de antes (hasta 2005) solo si alguien puso regional; pocas navideñas (1 de cada 10, en diciembre, y si pegan); no repite en 12 h (3 h si ya no queda qué poner) ni el artista de las últimas 3.

## 6. Sonido
- Una sola cadena: la A (normal) y la B (MODO BILLAR: mono, paso alto, curva, bajo virtual), la del bar. Ganancia FIJA por canción: objetivo -18 LUFS, techo -1 dBTP; las que no caben quedan más bajas («Golpes sueltos», `golpes_sueltos`: pasa hasta 4 dB y redondea solo los picos: las muestras nunca pasan del techo, entre muestras puede subir hasta 1,2 dB; ENCENDIDO por decisión del dueño del 22-12-2026; de noche no actúa. «Grave limpio», `grave_limpio`: apagado, con su interruptor: no notó diferencia). NADA mueve el volumen a media canción, salvo las técnicas 1, 4 y 5 (decisión expresa) y las rampas del modo noche.
- ECUALIZADOR AUTOMÁTICO del modo billar (`eq_auto_billar`; 23-12-2026, tras oír los pares: «El ecualizador me gustó, entrará en la 59»): ENCENDIDO de fábrica, con interruptor. Pone las diez barras una vez por canción, antes de sonar, con lo ya medido, y no las mueve hasta que acaba; las del dueño quedan guardadas y lo que mueva se suma como retoque; sustituye a la técnica 25 y a «Grave limpio» en la B; de noche nunca da más grave que antes. `pico_real` sigue apagado: no lo ha oído.
- Cambiar la curva o el paso alto de la B cambia su huella y obliga a medir otra vez toda la biblioteca (días): hacerlo solo una vez y juntos. El ecualizador del dueño (10 bandas, dos memorias) no la cambia.
- La que no está medida se mide rápido al pedirla («Preparando canción…»). Sin medir, la estimación aprende de la biblioteca; Spotify la primera vez usa la mediana de las de Spotify medidas.
- Sustitución invisible (`calidad_spotify`): un MP3 que suena claramente peor (corte bajo 16 kHz, menos de 128 kbps en CBR o menos de 44,1 kHz) suena desde Spotify sin ningún cambio visible, solo con pareja segura.
- MODO NOCHE: empieza a las 23:00 (el dueño la cambia desde el teléfono), baja en una hora a 80 %, madrugada desde la 1 a 70 %, a las 7 sube; en el billar con la cuna (`noche_forma=1`); otro horario de viernes y sábado apagado. Es por los vecinos: nunca devolverles el grave que se les quita.
- «Técnicas de procesamiento avanzadas» (1, 3, 4, 5, 9, 10, 11, 13, 23 y 25): hechas, en Ctrl+F3 → Billar y en el teléfono, APAGADAS hasta que el dueño las oiga. Valen al momento.
- Colchón de la tarjeta: 300 ms. El amplificador se ajusta UNA vez con «Ajustar el amplificador» y después el volumen se sube en la rocola.

## 7. Pantalla
- El aspecto es el de XP con lo añadido encima: conservarlo y solo sumar. Nada cambia de sitio, todo texto se lee, letras grandes, nada amontonado. LA ESTRELLA AYUDANTE NO TIENE CARA (solo cuerpo, manos y movimiento).
- Mientras alguien elige, los efectos se calman al 35 %. EL CIELO (22-12-2026; sustituye al viejo «el cielo de noche se queda como está»): el dueño aprobó «Cielo, luna y vidrio» y «El cielo vivo» (cielos realistas para cada hora y clima, estrellas de verdad): el fondo y TODOS los elementos dinámicos según la hora, el clima real y la luz, SIN PERDER LA ESENCIA (la reacción al sonido, el género, la portada, los colores, la aurora, los adornos) gastando lo menos posible. Aurora «G» (`aurora_vibra`), suavidad «Suave», de día como de noche; sin música toma los colores de la fecha y con música los de la canción. Nebulosas que siguen la música (reacción fuerte), luna real en su camino, lunas especiales, clima real (METAR y Open-Meteo). ESTRELLAS GRANDES (22-12-2026: «faltan estrellas grandes como en la versión anterior, que reaccionen con la musica y se noten más!»; tamaño aprobado en la maqueta): las brillantes de verdad, grandes con los graves y medianas con voz y agudos, encima de las miles finas. ESTILO DEL CIELO (22-12-2026: «El nuevo, aunque el viejo no lo descartes, habra un selector de estilos en la ventana ctrl f3 y el celular»): selector «Nuevo» (de fábrica) y «Anterior» (`cielo_nuevo`); el nuevo se queda aunque baje de 60, la rocola solo escoge su detalle, y nunca menos de 30.
- NUEVE DETALLES DE DISEÑO (23-12-2026, «Sí, cámbialo» a todos; `dudas_59`): diez canciones por página en el disco; «Te falta un crédito» abajo de la portada, sin tapar la lista; sin letreros repetidos en la pared de un artista ni «N canciones» encima de la portada elegida; el disco dorado con el encabezado de los demás; el renglón que sigue de la letra se lee siempre; la tecla elegida del buscador en blanco; en el buscador, la tarjeta nueva de lo que sigue; y el artista de verdad en lugar de «Varios».
- Fiestas (`RocolaOs.CieloFiesta*.cs`): cada fecha con lo suyo; papel picado solo en Independencia, Revolución, Muertos y Posadas; Halloween solo el 31-10; Muertos 1 y 2-11; diciembre es de Navidad salvo el 12 y las Posadas (16 al 23); sin nochebuenas; de día los adornos como de noche.
- Letra en el cielo: delante de todo, palabra por palabra, alineada con la voz, con LRCLIB o la del MP3.
- Encendido de fábrica: aviso de lugar en la cola, fila en el reposo, letras grandes, «Nuevo», portada dibujada o del paquete, festejo, «Elige todas de una vez» (una por tanda de créditos), «¿Necesitas ayuda?» (20 s después de la moneda), guía de 11 pasos cada 70 s, «Lo que acaba de sonar», décadas, año en la ficha, «Un día como hoy», anuncios del bar, «Fondo en una capa». APAGADO: la letra en grande cuando nadie elige (F7) y el teclado ABC (F14: el buscador lleva el QWERTY de la 54).
- EL BOTÓN ROJO SOLO abre un menú (buscar, ir a una letra, ayuda); los letreros y la guía enseñan eso y no combinaciones. «Buscar y pedir ayuda» (Ctrl+F3 y celular, `menu_rojo`) deja volver a «Rojo + flecha». Los textos dicen «créditos»; con la fila vacía se enseña la moneda. «Rocola más viva» (`viva_*`): los discos son CUBOS QUE GIRAN con la portada completa y cuadrada. «No me acuerdo quién canta» (`adivina`, aprobado el 22-12-2026: «prográmalo con las 8 portadas»): cuarta opción de ese menú; la estrella pregunta con botones, enseña 8 portadas y abre «Lo mejor de ARTISTA»; sin IA (tabla y cuentas, y aprende contando); a la 59 solo si queda bien probada, si no a la 60.
- Los clientes salen de un disco a los 30 s, de una pared del buscador a los 60 s y de la ayuda a los 45 s. Dentro de lo del buscador no se abre otro buscador ni la estrella (salvo «¿Necesitas ayuda?»).
- El bar va a 1280x1024 a 60 Hz; también debe verse bien a 1024x768.

## 8. Pared, buscador y Spotify
- Pared por letras: tus discos y los del catálogo abierto juntos, por artista y disco, hasta `pared_paginas` (500 en el bar); un disco del catálogo solo entra con su portada a la mano; pastilla del género; sin letra ♫, sin palomito. Fuera bandas sonoras, videojuegos, musicales, karaoke, infantil, dormir y hablado (solo por el buscador).
- Buscador: lo tuyo sale al instante; a Spotify se le pregunta una vez, a los 400 ms de la última tecla (1 200 ms si se escribe con flechas). Un solo orden; lo repetido sale una vez, el tuyo. Un artista o disco elegido en el buscador abre siempre dentro del buscador, con REGRESAR a lo escrito.
- Disco dorado «Lo mejor de ARTISTA»: primera casilla, 10 canciones, como mucho 2 peticiones extra por artista guardadas 7 días.
- Spotify toca por SOLOIST (cliente oficial; calidad 160 kbps, no se puede subir). No desarmarlo ni fingir un aparato certificado. API en modo desarrollo: 10 resultados, sin popularidad ni recomendaciones; gastar pocas peticiones. Lo de Spotify se guarda solo como memoria temporal; nunca se graba ni descarga música; portadas en /run.
- Si Spotify no puede tocar, sus tarjetas salen apagadas y el aviso dice SOLO «Spotify no disponible» (nada de «solo tu música»), tras unos 10 s.
- Genius apagado de fábrica (condiciones de uso no comercial).

## 9. El celular
- Página servida por la rocola en la red del bar (`RocolaOs.Telefono*.cs`), con llave por teléfono (la nueva no viaja por el WiFi), hasta 5. «Mi idea es poder hacer absolutamente todo desde el celular.»
- Diseño: moderno, como Apple Music pero no tan simple, con elementos de la rocola; SOLO morados, azules y negros (nada de rosa ni ámbar); todo lo que se toca mide 44 px o más; el gesto de regresar del teléfono cierra lo abierto y no saca de la página; nada que estorbe.
- El ENCARGADO: pone canciones, mueve la fila, salta, regresa y «Algo pasó». NO volumen, ni noche, ni ajustes, ni infinito (403 en todo lo demás, comprobado en el servidor).
- No van en el teléfono: dejar todo de fábrica, enlazar o quitar teléfonos (sí agregar un encargado con QR), el gestor de archivos completo, medir el equipo, el diagnóstico completo, guardar en la USB, lo más pedido, y el interruptor de música desde la app de Spotify.
- Pedido y pendiente: apagar y reiniciar la rocola, aleatorio y repetir (`planes-59/`, fuera del repositorio).

## 10. Ajustes, sistema y datos
- Ctrl+F3 es la ÚNICA ventana de ajustes (`RocolaOs.Unica*.cs`); el teléfono se arma de las mismas filas (misma función, claves y límites). Ctrl+F4 ya no existe.
- Datos en `/rocola/datos/xp`; lo grande en `/rocola/datos/grande`. `datos.img` se monta con `dirsync` (no quitarlo). La carpeta de XP nunca se escribe.
- NUNCA escribir en el NTFS marcado «sin revisar» (`/run/rocola-disco-revisar`) ni con `force` desde el instalador. ntfs3 lo marca al crear, agrandar o borrar: `sync` después. El arranque con «ntfsck -a» cortado se queda como está (decisión del 16-12-2026).
- La música nunca se borra ni se pisa: lo borrado va a una papelera (30 días).
- Actualización A/B: el sistema nuevo se confirma con rocola-xp 120 s en pie; si no, vuelve al anterior. GRUB no puede pasar de 31 744 bytes.
- El vigilante de memoria y los cuelgues reabren la rocola por la vía que conserva el estado (SIGUSR1), nunca con SIGTERM. Reaperturas por memoria no cuentan para el arranque seguro.
- Las llaves (Spotify, Soloist, GitHub, teléfonos, Genius) van en archivos 0600; nunca en la bitácora, la USB, el respaldo ni enteras en pantalla.

## 11. Lo que el dueño NO quiere (no volver a proponerlo sin que lo pida)
- IA de cualquier tipo (sonido, letras, elegir música). Poner la rocola a 30 cuadros a propósito, o bajar la resolución. Pantalla táctil. Navegador. Rocola en casa y el buzón. TIDAL, librespot. «Modo clásico» de rocola antigua. Cara en la estrella.
- Corte de caja, aviso de monedero trabado, tope de repeticiones, prender y apagar a su horario, paquete con regalo, batalla de la semana, colecciones de nostalgia (F25), «Dónde voy» al hojear, botón físico de buscar, elegir por pasos género-artista-canción, QR para clientes, «las favoritas del billar», créditos al azar, números inventados, subir el volumen para vender más.
- Sonido no elegido: volumen según el ruido, ecualizador por zona, y las técnicas 12, 14 a 22 y 24.
- Descartado por medida: gc_conserve, mesa_glthread, PGO, FFT más grande, FMA, texturas comprimidas, más módulos en GRUB.

## 12. Cómo se compila y se prueba
- `cd sistema/rocola/Xp && dotnet build RocolaXp.csproj -c Release -o CARPETA`: 0 errores y los 10 avisos de siempre (CA2014, CA2022, SYSLIB0050, SYSLIB0054). NativeAOT: `dotnet publish RocolaXp.csproj -c Release -r linux-x64 -p:RocolaPerfil=a4` sin avisos IL ni AOT.
- Órdenes: `ROCOLA_OS=1 ROCOLA_DATOS=… ROCOLA_RUN=… ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_ALSA=null rocola-xp --prueba-X` (unica, telefono, telefono55, telefono-pedir, dueno55, teclas, guia, infinito, calidad, spotify-nucleo…). Las que miran datos piden `ROCOLA_RUN`, `ROCOLA_DATOS` y `ROCOLA_DISCO` ya creadas.
- Huellas que deben salir IGUALES si no se cambia el sonido o el cielo: `--prueba-cadena-nueva hashcadena` (26), `--prueba-tecnicas-huella` (35, todas juntas 76dbe5b4… desde el 22-12-2026) y `--prueba-cielo-huella` (3).
- Baterías con la rocola entera: `Pruebas/RocolaOs/*/prueba.sh` (cabecera con sus variables; usar W y PUERTO propios). Con la máquina cargada las que miden tiempos dan fallos falsos: repetirlas solas y compararlas con el programa de antes.
- Al comparar con un programa de antes o con XP, poner en 0 las claves nuevas. Para comparar rendimiento: `huecos_mide=0 copias=0 medida_nueva=0`, sesiones alternadas, y 2 núcleos con `taskset -c 0,1`.

## 13. Lo que solo puede hacer el dueño en el bar
Repetir «Ajustar el amplificador» con el SU-1; «Corregir las bocinas con el celular» (Xiaomi, RecForge II en WAV sin procesar); oír las técnicas; la distorsión de la banda (bajar 6 dB en la rocola: si se va, es el amplificador); apuntar la hora si se traga una moneda y sacar la bitácora; poner Guadalajara en Ctrl+F3 → Cielo; mirar en el BIOS la RAM y «Memory Hole Remapping»; decir el modelo del amplificador, si las bocinas del techo son de 70 o 100 V y qué zona va en cada canal.
