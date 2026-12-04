# Encargo MA (sistema-49): la MAQUETA del gestor de archivos nuevo y de «agregar música desde una USB»

NO PROGRAMAS NADA DEL PROGRAMA. Haces una maqueta (una página web que el dueño mira en su teléfono) para que él apruebe cómo se verá el
gestor de archivos de Ctrl+F3 ANTES de programarlo, con la mejora 5 (agregar música desde una memoria USB) dentro. Lee las reglas comunes de
`sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (la parte de correr la rocola fuera de pantalla y sacar capturas; no hay ganchos ni
commits de código), y:
- en `AGENTS.md`, la entrada del 4-12-2026 «Petición del usuario del 4 de diciembre de 2026, para sistema-49 («mejorar el aspecto del gestor
  de archivos…»)» y las del 20 y 21-11-2026 sobre el gestor (sus reglas: solo lo de la rocola, las USB de solo lectura salvo copiar desde
  ellas, borrar va a la Papelera, las llaves 0600 y nunca enseñadas enteras);
- en `PENDIENTE.md` §1a, el renglón «EL GESTOR DE ARCHIVOS, MAS GRAFICO Y FACIL»;
- `sistema/rocola/Xp/OBRA_49/encargos/obra2-A.md` (lo que pide la mejora 5: qué se copia, a dónde, la pregunta antes, el progreso,
  «Cancelar», el resumen, lo que pasa sin sitio o con el disco «sin revisar») y su parche a medias `OBRA_49/a-medias/A/` (para ver qué
  pensó el programador que lo empezó; no lo apliques);
- cómo es hoy: `sistema/rocola/Xp/FASE11_navegador-archivos.md`, `RocolaOs/RocolaOs.UnicaArchivos.cs`, `RocolaOs.ArchivosHoja.cs`,
  `RocolaOs.ArchivosPiezas.cs`, y la propuesta de la ventana única (`REDISENO_AJUSTES/PROPUESTA.md`, «Cómo quedó»).
Como ejemplo de página para el dueño, la maqueta aprobada de las fiestas (`OBRA_49/maquetas/fiestas/index.html`).

## Lo distinto
- Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-MA`. Programa: el de referencia ya compilado en `/root/rocola-trabajo/ref-e80bfb7`
  (no hace falta compilar). Las capturas abren la rocola entera: hazlas con el candado `/root/rocola-trabajo/fase11/pesado.lock` (otros
  programadores lo usan), de una tanda y soltándolo al acabar. Para abrir Ctrl+F3 en Archivos: `ROCOLA_VENTANA_UNICA_VA` (búscalo en
  `RocolaOs/RocolaOs.Unica*.cs`); para memorias USB falsas, mira la batería `Pruebas/RocolaOs/archivos/prueba.sh`. Los archivos que
  enseñes son INVENTADOS (nombres de discos y artistas cualquiera, ninguna llave de verdad).
- Lo que entregas va en `sistema/rocola/Xp/OBRA_49/maquetas/archivos/` de tu worktree: `index.html`, las imágenes (JPEG de calidad 85 o PNG
  chicos) y `LEEME.md` (de dónde sale cada imagen, cómo se rehace y las notas técnicas de abajo). Un commit con eso (en español, terminando
  SOLO con la línea `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR`; ningún «Co-Authored-By» ni nombre de modelo
  de IA). No hagas push.

## Qué tiene que enseñar la maqueta
1. **«HOY»**: capturas reales del gestor de Ctrl+F3 -> Archivos a 1024x768 (los datos, una memoria USB, la Papelera, un archivo de texto
   abierto, una llave con su contenido escondido).
2. **«PROPUESTA»: EL GESTOR NUEVO**, dibujado DENTRO de la ventana de Ctrl+F3 con el mismo aspecto de las demás secciones (parte de una
   captura real y dibuja encima, a 1024x768), a la manera de un gestor de escritorio de Linux (Nautilus, Dolphin, Thunar) pero sencillo:
   a la izquierda los LUGARES con su icono (los datos de la rocola, cada memoria USB con su nombre y su tamaño, la Papelera; ¿la música de la
   rocola, solo para mirar?); arriba la RUTA en «migas» que se pueden tocar y los botones atrás y arriba; en medio los archivos con ICONO POR
   TIPO (carpeta, texto, imagen, música, llave, otro) en vista de ICONOS y en vista de LISTA (nombre, tamaño, fecha); abajo una barra con lo
   elegido; las ACCIONES con icono (copiar desde la USB, renombrar, a la Papelera, editar, ver) en una barra y en el menú del CLIC DERECHO.
   Enseña varias pantallas: la USB abierta, una carpeta de la rocola, el menú del clic derecho, la Papelera (devolver y vaciar), editar un
   texto, una llave (contenido escondido) y lo que se ve SIN ratón (con el teclado y con los botones de la rocola: qué está elegido y cómo
   se mueve). Todo tiene que caber en la ventana de hoy (1024x768) sin barras que se salgan, y leerse bien.
3. **AGREGAR MÚSICA DESDE UNA USB** (la mejora 5), dentro del gestor nuevo, paso a paso: elegir en la USB una carpeta (o varias canciones),
   el botón «Copiar a la música de la rocola», la pregunta con cuánto es y a dónde va («312 canciones, 1,4 GB, a Música de la rocola ->
   «Los Bukis»»), el PROGRESO (canción N de M, MB, cuánto falta, «Cancelar»), el RESUMEN al acabar («Copiadas 310. 2 ya estaban.») y los
   casos en gris con su motivo (sin sitio, el disco «sin revisar», sin USB). Y dónde aparecen después las canciones nuevas (en la pared: si
   solo al reabrir, que lo diga).
4. Si ves que algo de lo de hoy sobra o confunde, propón quitarlo o juntarlo (y dilo en una línea).
5. Al final, la LISTA DE DECISIONES para el dueño, numerada y corta, que él pueda contestar con números (por ejemplo: vista de iconos o de
   lista de fábrica, si la música de la rocola se ve como un lugar, el clic derecho, el texto de la pregunta, y lo que haga falta).

## Las notas técnicas (en `LEEME.md`, NO en la página del dueño)
Para el programador que lo haga después: qué piezas del marco de la ventana única (`RocolaOs.Unica*.cs`: tarjetas, filas, piezas) sirven y
cuáles habría que hacer nuevas (un panel de lugares, las migas, la rejilla de iconos, el menú contextual), de dónde saldrían los iconos (¿dibujados
con SkiaSharp como el resto? nada de imágenes con derechos), cómo se manejaría con los botones de la rocola (las flechas, PONER, REGRESAR) y
lo que dice `obra2-A.md` que hay que averiguar antes de programar la copia (dónde vive la música y si se puede escribir; cómo se entera la
biblioteca). Di lo que no pudiste comprobar.

## La página
- Una sola página HTML que se ve bien en un TELÉFONO (400 px de ancho) y en una computadora; en el teléfono «Hoy» y «Propuesta» una debajo
  de la otra, en la computadora lado a lado. Imágenes como archivos aparte (rutas relativas).
- Título corto de 2 a 4 palabras («Tus archivos, más fácil» o parecido). Colores en `:root` con su versión oscura (`prefers-color-scheme` y
  `[data-theme]`), fondo del `body` explícito, márgenes laterales de al menos 16 px, nada que se salga de lado. Sin scripts de fuera salvo
  cdnjs.cloudflare.com (versión exacta). Nada de `alert`, `confirm` ni `localStorage` obligatorio.
- Español sencillo, sin jerga (el dueño no es técnico). Nada de nombres de archivos del programa ni de código en lo que lee el dueño.
- Las imágenes «Propuesta» deben parecer de verdad lo que la rocola pintaría (las letras, los colores, los bordes y las tarjetas de la
  ventana de hoy). Míralas tú antes de entregar (Chromium con Playwright, a 400 px y a 1280 px): que nada se monte ni se salga de lado.

## El informe final (tu última respuesta)
Lo que enseña la maqueta, tu recomendación en cada pregunta, la lista de decisiones para el dueño, lo esencial de las notas técnicas (y qué
no pudiste comprobar), las rutas de los archivos, el commit, y lo que no pudiste hacer.
