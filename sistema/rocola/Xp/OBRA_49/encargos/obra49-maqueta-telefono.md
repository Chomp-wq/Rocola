# Encargo MT (sistema-49): la MAQUETA del «Teléfono» del dueño

NO PROGRAMAS NADA DEL PROGRAMA. Haces una maqueta (una página web que el dueño mira en su teléfono) para que él apruebe cómo será el
enlace con su teléfono ANTES de programarlo. Lee las reglas comunes de `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (la parte de
correr la rocola fuera de pantalla y sacar capturas; no hay ganchos ni commits de código) y, en `AGENTS.md`, la entrada del 4-12-2026
«Petición y decisión del usuario del 4 de diciembre de 2026, para sistema-49 («en configuración pon un apartado que diga teléfono…»)» ENTERA
(lo pedido, lo aclarado el mismo día y lo que hay que preguntarle). Mira también cómo es hoy la ventana Ctrl+F3 (la «ventana única»:
`sistema/rocola/Xp/REDISENO_AJUSTES/PROPUESTA.md`, «Cómo quedó») y la maqueta ya aprobada de las fiestas como ejemplo de página para el
dueño (`sistema/rocola/Xp/OBRA_49/maquetas/fiestas/index.html`).

## Lo distinto
- Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-MT`. Programa: el de referencia ya compilado en `/root/rocola-trabajo/ref-e80bfb7`
  (no hace falta compilar). Las capturas abren la rocola entera: hazlas con el candado `/root/rocola-trabajo/fase11/pesado.lock`
  (otros programadores lo usan), de una tanda y soltándolo al acabar. Para abrir Ctrl+F3 en una sección: `ROCOLA_VENTANA_UNICA_VA`
  (búscalo en `RocolaOs/RocolaOs.Unica*.cs`); para la pantalla con música, mira cómo lo hacen `OBRA_49/maquetas/fiestas/fuentes/cap.sh` y
  las baterías de `Pruebas/RocolaOs/`.
- Lo que entregas va en `sistema/rocola/Xp/OBRA_49/maquetas/telefono/` de tu worktree: `index.html` (la página), las imágenes (JPEG de
  calidad 85 o PNG chicos) y `LEEME.md` (de dónde sale cada imagen, cómo se rehace, y LAS NOTAS TÉCNICAS de abajo). Un commit con eso (en
  español, terminando con la línea `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR`; ningún nombre de modelo de IA).
  No hagas push.

## Qué tiene que enseñar la maqueta
1. **LA SECCIÓN «TELÉFONO» DE CTRL+F3**, dibujada en el MISMO aspecto que las demás secciones de la ventana (parte de una captura real de la
   ventana, a 1024x768, y dibuja encima la sección nueva con su sitio en la columna de la izquierda y su luz): el QR grande para enlazar, qué
   dice debajo en palabras sencillas, la LISTA DE TELÉFONOS ENLAZADOS (un nombre que pone el dueño, desde cuándo, la última vez que se
   conectó) con «Quitar» en cada uno, y el estado de «Música desde la app de Spotify» (encendida o apagada; propón si desde la rocola se puede
   APAGAR -más seguro- pero solo el teléfono la enciende, como pidió el dueño).
2. **LA PÁGINA DEL TELÉFONO** (lo que verá en su teléfono, a 400 px de ancho, en pantallas): (a) la primera vez, al escanear el QR: «Este
   teléfono quedó enlazado» y cómo ponerla en la pantalla de inicio en ANDROID (su teléfono es un Xiaomi Poco X8 Pro Max) y en iPhone, con
   dibujos de los pasos; (b) la pantalla principal: lo que suena ahora, el interruptor grande **«Música desde la app de Spotify»** con su
   explicación (encendido: lo que pongas desde la app de Spotify en el aparato de la rocola suena sin créditos; se apaga solo al reiniciar la
   rocola), el VOLUMEN y el MODO NOCHE (encendido, a qué hora empieza, «Probar»); (c) PROPUESTAS de funciones útiles, cada una marcada
   «recomendada» o no, para que el dueño elija: por ejemplo **sacar la bitácora y el diagnóstico de la rocola** al teléfono (para mandárselos
   a quien le ayude: hoy eso solo se hace con «Rocola en casa», que se va a quitar), reabrir la rocola, ver si hay un sistema nuevo y su
   avance, lo de la semana (lo más pedido), apagar la pantalla de noche… y las que tú veas útiles de verdad en un bar. Nada que sea de dinero
   sin preguntarlo (si propones algo como «regalar un crédito», márcalo como pregunta).
3. **LA PANTALLA DE LA ROCOLA CON EL MODO ENCENDIDO** (capturas reales de la rocola con lo propuesto dibujado encima): qué ven los clientes
   cuando suena algo puesto desde la app de Spotify (su portada y su nombre en «Ahora suena» como cualquier canción, ¿con una marquita de
   que la puso el dueño?), y DOS O TRES OPCIONES de qué pasa con las PEDIDAS PAGADAS de los clientes mientras el modo está encendido, cada una
   dibujada y con sus ventajas y problemas en una línea: por ejemplo (A) la pedida pagada espera y suena en cuanto acaba la canción de
   Spotify que va (la rocola pausa la app); (B) mientras el modo está encendido la rocola no deja pedir (lo dice en la pantalla y la moneda
   queda como crédito para después); (C) la pedida pagada suena primero y la app espera. Marca la que recomiendas y por qué.
4. Al final, la LISTA DE DECISIONES para el dueño, numerada y corta, que él pueda contestar con números (las pedidas pagadas, lo que se ve en
   la pantalla, si la rocola puede apagar el modo, qué funciones extra quiere, el nombre de la sección…).

## Las notas técnicas (en `LEEME.md`, NO en la página del dueño; compruébalas en documentación de verdad y di cuáles no pudiste comprobar)
La forma la recomendó la sesión (AGENTS.md) y la decide quien la haga, comprobándola. Investiga y escribe lo que necesitará el programador:
- Una página servida por la propia rocola en la red del bar (sin internet de por medio): qué la sirve (el propio rocola-xp o un servidor
  aparte del sistema; el BusyBox del sistema trae `httpd`: mira `sistema/board/rocola/busybox.fragment` y la configuración), en qué puerto, y
  que solo conteste en la red local.
- «Añadir a pantalla de inicio» en Android (Chrome) y iPhone (Safari) con una página por `http://` en la red local (sin HTTPS): qué funciona
  (el icono, abrirse sin barra) y qué no (lo que pide un «contexto seguro»: service worker, instalación como app). Lo que guarda el teléfono
  (la llave larga del QR: en la dirección que se guarda en el icono, en el almacenamiento de la página…) y qué pasa si cambia la dirección de
  la rocola (cambia el «origen» y se pierde lo guardado): la reserva en el router (pedirle al dueño que la ponga, con pasos) o un nombre
  `.local` (mDNS: ¿lo resuelven Android y iPhone? ¿lo trae el sistema?), y lo que recomiendas.
- La llave: larga y al azar, guardada en la rocola (como las demás llaves: 0600, nunca enseñada entera), comparada en cada petición; quitar
  un teléfono la invalida al momento. Que la página no deje hacer nada sin ella.
- Cómo sabría la rocola lo que suena desde la app de Spotify (Soloist ya avisa por su WebSocket de lo que toca: `RocolaOs.Spotify.cs`; hoy
  lo pausa por «no pedido»), y que con el modo apagado TODO sigue como hoy (nada suena sin créditos). El interruptor NO se guarda en disco.
- Lo que NO se puede saber sin probarlo en el bar (el teléfono del dueño, su router, Soloist de verdad).

## La página
- Una sola página HTML que se ve bien en un TELÉFONO (400 px de ancho) y en una computadora. Imágenes como archivos aparte
  (`<img src="nombre.jpg">`, rutas relativas). Las pantallas del teléfono pueden ser HTML dentro de la página (un marco de teléfono), pero que
  parezcan de verdad lo que se programaría (sencillas, grandes, para usarse con una mano en el bar, con el mismo aire de colores de la rocola).
- Título corto de 2 a 4 palabras («Tu teléfono y la rocola» o parecido). Colores definidos en `:root` con su versión oscura
  (`prefers-color-scheme` y `[data-theme]`), fondo del `body` explícito, márgenes laterales de al menos 16 px, nada que se salga de lado.
  Sin scripts de fuera salvo de cdnjs.cloudflare.com (versión exacta). Nada de `alert`, `confirm` ni `localStorage` obligatorio. El QR de la
  maqueta es de mentira (que no lleve a ninguna parte ni a ninguna llave de verdad).
- Español sencillo, sin jerga (el dueño no es técnico). Nada de nombres de archivos ni de código en lo que lee el dueño.
- Míralas tú antes de entregar (abre la página con el Chromium que hay, a 400 px y a 1280 px, y mira las capturas): que nada se monte ni se
  salga de lado.

## El informe final (tu última respuesta)
Lo que enseña la maqueta, tu recomendación en cada pregunta, la lista de decisiones para el dueño, lo esencial de las notas técnicas (y qué
no pudiste comprobar), las rutas de los archivos, el commit, y lo que no pudiste hacer.
