# Encargo ML (sistema-49): la MAQUETA de la letra «delante de todo» y «palabra por palabra»

NO PROGRAMAS NADA DEL PROGRAMA. Haces una maqueta (una página web que el dueño mira en su teléfono) para que él apruebe cómo se verá la
letra ANTES de programarla. Lee las reglas comunes de `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (la parte de correr la rocola fuera
de pantalla y sacar capturas; no hay ganchos ni commits de código) y, en `AGENTS.md`, la entrada del 4-12-2026 «Petición del usuario del 4
de diciembre de 2026, para sistema-49 («las letras de las canciones las tapa la estrella…»)» ENTERA. Cómo es la letra hoy:
`sistema/rocola/Xp/FASE11_letras.md` §7 («como la de Apple Music»: la columna a la izquierda, el verso que se canta en blanco opaco, los
demás translúcidos y desenfocados, el resorte al cambiar de verso, los tres puntos en los tramos sin voz, la del MP3 sin tiempos) y el
código `sistema/rocola/Xp/RocolaOs/RocolaOs.LetraCielo.cs`. Como ejemplo de página para el dueño, la maqueta aprobada de las fiestas
(`sistema/rocola/Xp/OBRA_49/maquetas/fiestas/index.html`).

## Lo distinto
- Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-ML`. Programa: el de referencia ya compilado en `/root/rocola-trabajo/ref-e80bfb7`
  (no hace falta compilar). Las capturas abren la rocola entera: hazlas con el candado `/root/rocola-trabajo/fase11/pesado.lock`
  (otros programadores lo usan), de una tanda y soltándolo al acabar. Para la letra con música mira cómo lo hace la batería
  `Pruebas/RocolaOs/letra-cielo/prueba.sh` (MP3 y LRCLIB inventados, `ROCOLA_LETRA_CAMBIO_S`, `ROCOLA_LETRA_LOG`).
- Lo que entregas va en `sistema/rocola/Xp/OBRA_49/maquetas/letra/` de tu worktree: `index.html`, las imágenes (JPEG de calidad 85 o PNG
  chicos) y `LEEME.md` (de dónde sale cada imagen, cómo se rehace y las notas técnicas de abajo). Un commit con eso (en español, terminando
  SOLO con la línea `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR`; ningún «Co-Authored-By» ni nombre de modelo
  de IA). No hagas push.

## Qué tiene que enseñar la maqueta
1. **LA LETRA DELANTE DE TODO.** Hoy la estrella de XP recorre el cielo y pasa POR ENCIMA de la letra (la letra solo se atenúa a 0,2 cerca
   de ella). Enséñalo con capturas reales («Hoy»: la estrella cruzando la columna) y la propuesta dibujada encima («Propuesta»: la letra
   entera, nítida, por encima de la estrella y de todo lo del cielo -nubes, lluvia, fiestas, nebulosas, la luna-, sin atenuarse). Si la
   estrella o su resplandor detrás de la letra la hacen difícil de leer, propón cómo se cuida (por ejemplo, la sombra de la letra un poco
   más fuerte solo donde está la estrella, o la estrella más tenue al pasar detrás) y enséñalo. Recuerda la regla de siempre: todo texto se
   lee (contraste de 4,5 a 1 o más).
2. **PALABRA POR PALABRA**, como Apple Music: en el verso que se canta se encienden las palabras una a una mientras se dicen, en vez de
   encenderse el renglón entero. Hazlo ANIMADO en la página (una captura real del reposo con música de fondo y encima los versos en HTML con
   la misma letra, tamaño y colores que la rocola, que se cantan a su ritmo con un LRC inventado; botón para volver a empezar), con DOS O TRES
   formas para que el dueño elija, cada una marcada si la recomiendas y por qué en una línea. Por ejemplo: (A) cada palabra pasa de
   translúcida a blanca entera de golpe (con un fundido corto); (B) cada palabra se LLENA de izquierda a derecha mientras se dice (la de
   Apple Music); (C) como B y además la palabra que se dice sube un poquito y brilla. Cuida que se vea bien en 1024x768 (el tamaño de letra
   de hoy) y que no distraiga mientras alguien elige (la letra solo sale en el reposo).
3. **DE DÓNDE SALE EL TIEMPO DE CADA PALABRA** (en palabras sencillas para el dueño): LRCLIB solo da cuándo empieza cada RENGLÓN; el de cada
   palabra se ESTIMA repartiendo el tiempo del verso entre sus palabras (por sílabas, por letras, o como lo veas más fiel: compáralo y dilo
   en el LEEME); si una letra trae tiempos por palabra (el LRC «mejorado», con `<mm:ss.xx>` dentro del renglón), se usan esos. Enséñale en la
   animación un verso con el reparto estimado para que vea que «casi» va al compás, y dile con honestidad que a veces se adelanta o se atrasa.
   Y qué pasa con la letra del MP3 (sin tiempos): sigue como hoy, sin palabra por palabra.
4. **EL ROTULO «Letra: LRCLIB»** queda pegado a los adornos del horizonte (revisión gráfica del 30-11-2026, sin decidir): propón dónde va
   (dibujado) para que el dueño lo decida en la misma página.
5. Al final, la LISTA DE DECISIONES para el dueño, numerada y corta, que él pueda contestar con números (la letra delante así, la forma A/B/C,
   el rótulo, y lo que haga falta).

## Las notas técnicas (en `LEEME.md`, NO en la página del dueño)
Para el programador que lo haga después: dónde se dibuja hoy la letra y la estrella en el cuadro (los ganchos g380 y g381 de `D3D9Star.cs`,
y dónde pinta XP la estrella del reposo), qué haría falta para dibujar la letra DESPUÉS de la estrella (¿basta con mover lo que hace g380, o
hace falta otro gancho de una línea en `Codigo/`?), cómo se hornearía la letra por palabras sin gastar de más (hoy un verso = dos mapas
horneados una vez: ¿un mapa por verso y el llenado con una máscara en la tarjeta? ¿o la medida de cada palabra y un recorte por palabra?) y
lo que cuesta, y el formato del LRC mejorado (compruébalo en documentación de verdad: qué devuelve LRCLIB y si alguna vez trae tiempos por
palabra). Di lo que no pudiste comprobar.

## La página
- Una sola página HTML que se ve bien en un TELÉFONO (400 px de ancho) y en una computadora. Imágenes como archivos aparte (rutas
  relativas). La animación con HTML, CSS y un script tuyo dentro de la página (sin scripts de fuera salvo cdnjs.cloudflare.com con versión
  exacta). En el teléfono la captura de fondo se achica: que la letra animada se achique con ella y siga en su sitio.
- Título corto de 2 a 4 palabras («La letra al compás» o parecido). Colores en `:root` con su versión oscura (`prefers-color-scheme` y
  `[data-theme]`), fondo del `body` explícito, márgenes laterales de al menos 16 px, nada que se salga de lado. Nada de `alert`, `confirm`
  ni `localStorage` obligatorio.
- Español sencillo, sin jerga (el dueño no es técnico). Nada de nombres de archivos ni de código en lo que lee el dueño. La letra inventada
  (no copies la letra de una canción de verdad).
- Míralas tú antes de entregar (Chromium con Playwright, a 400 px y a 1280 px, y unas capturas de la animación a medias): que nada se monte
  ni se salga de lado.

## El informe final (tu última respuesta)
Lo que enseña la maqueta, tu recomendación en cada pregunta, la lista de decisiones para el dueño, lo esencial de las notas técnicas (y qué
no pudiste comprobar), las rutas de los archivos, el commit, y lo que no pudiste hacer.
