# Maqueta del «Teléfono» (encargo MT, sistema-49)

`index.html` es la página para el dueño (se ve en teléfono y en computadora; las imágenes van al lado). No se programa nada del programa.

## De dónde sale cada imagen
- `ventana-spotify.jpg`, `reposo.jpg`, `pared.jpg`: capturas REALES de la rocola de referencia (`/root/rocola-trabajo/ref-e80bfb7`, JIT, 1024x768 fuera de
  pantalla, llvmpipe), con `fuentes/cap.sh` (una sola tanda, dentro del candado `fase11/pesado.lock`; usa los datos de prueba de la maqueta de las
  fiestas). La ventana: Ctrl+F3 con `ROCOLA_VENTANA_UNICA_VA=spotify`. El reposo con música: la misma receta de las fiestas. La pared: a los 24 s.
- Todo lo dibujado encima (la sección «Teléfono», la marquita, los letreros de las opciones A/B/C) es HTML/CSS sobre la captura (`.cap` en el
  `index.html`, posiciones y tamaños en unidades del ancho de la imagen). Es una IMITACIÓN: las formas finales pueden variar.
- Las pantallas del teléfono son HTML/CSS dentro de la página (marco de teléfono). El QR es un dibujo de mentira (cuadritos al azar, no se puede leer).
- Se rehace: `bash fuentes/cap.sh` (con `flock -o /root/rocola-trabajo/fase11/pesado.lock`; guarda en `/root/rocola-trabajo/obra49-MT/capturas`) y `python3 fuentes/arma.py CAPTURAS_DIR .` (hace los JPEG, el QR de mentira `qr-de-mentira.svg` y rellena los bloques `<!--B ...-->` del `index.html`).

## NOTAS TÉCNICAS para el programador (no van en la página del dueño)
Marcadas: **[comprobado]** con documentación o con el código del repositorio; **[sin comprobar]** no pude verificarlo aquí.

### 1. Quién sirve la página
- **Recomendado: el propio `rocola-xp`** con un servidor HTTP mínimo hecho a mano sobre `TcpListener` (sin dependencias nuevas, NativeAOT sin
  sorpresas; `HttpListener` en AOT [sin comprobar]). Razón: lo que la página muestra y manda (lo que suena, el modo de Spotify, el volumen,
  la noche, la bitácora) vive DENTRO del programa; con un servidor aparte habría que pasarse todo por archivos de `/run` o sockets.
  La página y su icono van incrustados en el programa (recurso embebido), como las imágenes de la luna.
- La alternativa, `httpd` de BusyBox: **[comprobado]** el BusyBox de esta máquina lo trae; **[sin comprobar]** que el del sistema lo tenga
  (`sistema/board/rocola/busybox.fragment` no lo nombra; depende de la configuración base de Buildroot, que no está en esta máquina; habría que
  mirar `busybox --list` de la imagen). Obligaría a CGI en shell y archivos en `/run`: peor para algo que cambia cada segundo. No la recomiendo.
- Puerto: uno alto (≥ 1024, sin privilegios), p. ej. 8080 o uno fijo propio; en la dirección de la red del bar (no solo en `127.0.0.1`).
- «Solo en la red del bar»: escuchar en la IP de la interfaz del cable (`eth0`, que el sistema levanta con DHCP: `etc/init.d/S41red`) y rechazar
  toda petición cuyo origen no sea de una red privada (10/8, 172.16/12, 192.168/16) o enlace local. **[sin comprobar]** que el router del bar no
  reenvíe nada hacia fuera; no hay cortafuegos en el sistema (no hay `iptables` en el defconfig: **[comprobado]** que no hay paquete). Si el
  router abre puertos hacia fuera es cosa del router; por eso la llave larga es obligatoria.
- Mientras `rocola-xp` esté cerrado o reiniciándose la página no contesta (la página lo dice: «No encuentro la rocola»).

### 2. Al pantalla de inicio (Android y iPhone) con `http://` en la red local
- **[comprobado en MDN/web.dev]** El «Añadir a pantalla de inicio» MANUAL de Chrome (Android) y de Safari (iPhone) funciona con cualquier sitio,
  con o sin manifiesto. Lo que exige HTTPS («contexto seguro») es lo AUTOMÁTICO: el aviso «Instalar app» de Chrome, el service worker y la
  instalación como PWA de verdad (WebAPK). **[sin comprobar]** si Chrome Android hace el atajo sin barra para una página `http://`: lo más
  probable es que el icono abra la página en una pestaña de Chrome (con su barra) y no como app suelta. En iPhone, el atajo con
  `<meta name="apple-mobile-web-app-capable" content="yes">` [sin comprobar sin HTTPS] sí suele abrirse a pantalla completa.
  Conclusión: planear que el icono sea un ATAJO (icono + abre la página) y que lo de «sin barra» sea un extra que quizá no llegue. Poner en la página
  el `<link rel="apple-touch-icon">`, un `manifest.webmanifest` (`display: standalone`, `start_url` con la llave) y los iconos; no depender de service worker.
- El Xiaomi (HyperOS/MIUI) pide un permiso aparte, «Atajos en la pantalla de inicio»/«Crear accesos directos», a veces desactivado por
  defecto: **[sin comprobar]** en el teléfono del dueño; las instrucciones de la maqueta ya lo mencionan.
- Qué guarda el teléfono: lo más sólido es que **la llave vaya en la dirección que se guarda en el icono**: `http://IP:PUERTO/t/<llave>/`.
  Así no depende de `localStorage` (en iPhone, la «app» de la pantalla de inicio tiene su propio almacenamiento, separado del de Safari
  **[sin comprobar la versión de iOS del dueño: no tiene iPhone que se sepa]**, así que lo que se guarda en Safari no pasa a la app).
  Alternativa: al abrirse con la llave en la dirección, la página la copia a `localStorage` y a una cookie, y redirige a `/` sin la llave.
  No se recomienda para el icono (el icono guarda lo que tenía la barra al añadirlo).
- Si cambia la dirección de la rocola (IP distinta) cambia el «origen»: se pierde lo guardado y el icono apunta a una dirección muerta. La
  llave en la rocola sigue valiendo: basta volver a escanear un QR nuevo con el MISMO nombre (reemplaza el enlace anterior de ese teléfono) y volver a poner
  el icono. Para que no pase:
  - **Recomendado: reserva de dirección en el router** (DHCP estático por la MAC de la rocola). El instalador del dueño tiene que hacerlo: la
    sección «Teléfono» muestra la dirección actual y la MAC; hay que escribirle los pasos para su router (no sé cuál es: preguntarle).
  - Un nombre `.local` (mDNS): **[comprobado]** iPhone/macOS lo resuelven (Bonjour). Android: el resolvedor del sistema soporta mDNS desde
    noviembre de 2021 (Android 12 en adelante; no retroportado a 10/11), con reportes contradictorios en Android 12, y no vale con datos móviles
    ni VPN; Chrome delega en el sistema. **[sin comprobar]** en el Xiaomi Poco X8 Pro Max (Android reciente, lo más probable es que sí). Además
    **[comprobado]** el sistema NO trae mDNS: el defconfig no incluye `avahi` ni nada parecido, y `sistema/board/rocola/rootfs_overlay/etc/init.d/S41red`
    manda `-x hostname:` a DHCP (el router de muchos bares publica ese nombre por DNS y entonces `http://rocola/` funciona sin mDNS: **[sin comprobar]**).
    Añadir mDNS pediría un paquete nuevo = compilación COMPLETA del sistema. No lo recomiendo como primera opción.
  - Mejor combinación: reserva en el router + la IP en el icono; y, si un día se quiere, `.local` como respaldo.
- La rocola puede mostrar su dirección en «Teléfono» y, si falla, el QR nuevo la lleva.

### 3. La llave y los teléfonos enlazados
- Una llave por teléfono: 32 bytes al azar (`RandomNumberGenerator`), en base64url (43 caracteres), creada al mostrar un QR de enlace
  (**de un solo uso**: el QR lleva una llave PROVISIONAL que dura 10 minutos y se consume al enlazar; el teléfono recibe de vuelta su llave
  definitiva y es esa la que guarda). Así una foto del QR no sirve días después.
- Guardada en la rocola como las demás llaves: archivo propio en `/rocola/datos/xp/` con permisos 0600 (solo el hash SHA-256 de cada llave,
  no la llave: así ni siquiera leer el archivo da el acceso), nunca a una bitácora, nunca entera en la pantalla ni en la línea de órdenes.
  Cada renglón: hash, nombre, creado, última conexión. Comparación en tiempo constante (`CryptographicOperations.FixedTimeEquals`).
- Cada petición lleva la llave (en la dirección `/t/<llave>/…` o en un encabezado `X-Llave` desde la página); sin ella, 401 y nada más. Tope
  de intentos por IP (p. ej. 10 fallos y 1 minuto de espera). Quitar un teléfono borra su renglón: la siguiente petición ya da 401.
- `Quitar` y `Enlazar` solo desde la rocola (Ctrl+F3); un teléfono enlazado no puede enlazar otros ni quitar a otros (más seguro; ajustable).
- Riesgo a decir al dueño: con `http://` la llave viaja sin cifrar por el WiFi del bar; quien escuche esa red podría verla. Mitigación: red
  del bar privada, llave en la dirección solo la primera vez (la página puede pasar a un encabezado). Para cifrar haría falta HTTPS con un
  certificado local (los teléfonos lo rechazan si no es de confianza): fuera de esta obra. **[sin comprobar]** el efecto real.

### 4. Cómo sabría la rocola lo que suena desde la app de Spotify
- **[comprobado en el código]** `RocolaOs.Spotify.cs`: Soloist avisa por su WebSocket (`playback_state`, `queue_changed`, `position_sync`); la
  rocola decide en `NoPedido(...)` (≈ línea 1501): si Soloist toca algo que ninguna pedida viva de la rocola explica, lo **pausa** («NO PEDIDO»)
  y no se cobra. Con el modo ENCENDIDO ese `NoPedido` no pausaría: marcaría esa canción como «puesta por la casa» (un estado nuevo, sin crédito,
  sin lo más sonado ni la semana), y la mostraría en «Ahora suena» como cualquier canción con su marquita.
- El audio: **[comprobado]** Soloist toca por PulseAudio (`rocola-pulso`) hacia un anillo de la rocola, y la fuente (`RocolaOs.SpotifyFuente.cs`)
  solo lee el anillo mientras Soloist toca la canción de una PEDIDA viva («la fuente no lee nada hasta que Soloist dice que toca la suya»).
  Para el modo hay que dejar que la fuente lea también lo «puesto por la casa» (misma cadena: sin nivelar por medida, con la estimación de las
  de Spotify sin medir; el modo noche y el volumen general valen igual). **[sin comprobar]** que quede bien sin pedida detrás (los huecos entre
  canciones, el volumen inicial de Soloist que la rocola pone en 100).
- Interruptor: **solo en memoria** (un campo estático, NO una clave de `rocola_os.txt`, NO se escribe): cada arranque del programa lo deja
  apagado. Solo lo cambia una petición con llave válida; la rocola solo puede apagarlo. Se apunta en la bitácora cada cambio (con el nombre del
  teléfono, no la llave). Apagado: TODO queda como hoy (NoPedido pausa, nada suena sin créditos).
- Reinicios propios de la rocola (los que conservan el estado: actualización, «Reabrir ahora»): como cuenta como reinicio, el modo vuelve a
  apagado; es lo que pidió el dueño («desactivando dicho setting después de un reinicio»).
- Pedidas pagadas con el modo encendido (opciones A/B/C de la página): la A es el cambio más grande en el núcleo de Spotify (`RocolaOs.Spotify.cs`:
  pausar al acabar la de la casa, tocar la pedida, y volver a dar `play` a lo que iba en la cola de Spotify, que Soloist habrá avanzado sola):
  **[sin comprobar]** que Soloist deje retomar la cola desde la rocola; hay que probarlo con el Soloist de verdad.

### 5. Lo que NO se puede saber sin probar en el bar
El teléfono del dueño (atajo en Xiaomi, barra en Chrome), su router (reserva, mDNS), Soloist y Spotify de verdad (la A, el audio sin pedida, la
cola), la luz de la red y el WiFi del bar (que la rocola esté en la misma red que el teléfono: es por cable y el teléfono en el WiFi del mismo
router; **[sin comprobar]** que el router no aísle los clientes WiFi de los del cable, lo que haría que no se vean).

## Qué no se hizo
- Nada del programa. Nada en el A4 ni en el A10.
