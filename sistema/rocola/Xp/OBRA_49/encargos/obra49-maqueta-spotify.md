# Encargo MS (sistema-49): la MAQUETA de las tres mejoras de Spotify que ve el cliente (8, 10 y 11)

NO PROGRAMAS NADA DEL PROGRAMA. Haces una maqueta (una página web que el dueño mira en su teléfono) para que él apruebe cómo se verán tres
mejoras de su lista ANTES de programarlas. Lee las reglas comunes de `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (la parte de correr
la rocola fuera de pantalla y sacar capturas; no hay ganchos ni commits de código), y:
- `sistema/rocola/Xp/REVISION_MEJORAS_2026-12-02.md` §3 (la lista del dueño: la 8, la 10 y la 11) y `sistema/rocola/Xp/OBRA_49/informes/G4.md`,
  «Propuestas que SÍ cambian lo que se ve o se oye» (G4-C1, G4-C3 y G4-C5: el detalle de cada una);
- en `AGENTS.md`, la entrada del 2-12-2026 «Decisión del usuario del 2 de diciembre de 2026 (al enseñarle la lista de 13 mejoras…)» y las
  del buscador nuevo (1 y 2-12-2026: las sugerencias bajo el teclado, «Lo más pedido de la semana», las casillas «BUSCANDO EN SPOTIFY»);
- cómo es hoy: `REDISENO_BUSCADOR/PROPUESTA.md`, `RocolaOs/RocolaOs.BuscadorSugerencias*.cs` (el panel bajo el teclado),
  `RocolaOs.BuscadorEspera.cs` (lo de Spotify en el buscador), `RocolaOs.SpotifyPide.cs` (`PuedePedir`: cuándo Spotify no puede tocar) y
  la franja «AHORA SUENA».
Como ejemplo de página para el dueño, la maqueta aprobada de las fiestas (`OBRA_49/maquetas/fiestas/index.html`).

## Lo distinto
- Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-MS`. Programa: el de referencia ya compilado en `/root/rocola-trabajo/ref-e80bfb7`
  (no hace falta compilar). Las capturas abren la rocola entera: hazlas con el candado `/root/rocola-trabajo/fase11/pesado.lock` (otros
  programadores lo usan), de una tanda y soltándolo al acabar. Para el buscador con Spotify falso mira las baterías
  `Pruebas/RocolaOs/catalogo/` y `Pruebas/RocolaOs/buscador2/sugerencias.sh`; para la franja con una de Spotify, `Pruebas/RocolaOs/spotify-xp/`
  (el Soloist falso). Nombres de canciones y artistas INVENTADOS o genéricos; ninguna llave ni cuenta.
- Lo que entregas va en `sistema/rocola/Xp/OBRA_49/maquetas/spotify/` de tu worktree: `index.html`, las imágenes (JPEG de calidad 85 o PNG
  chicos) y `LEEME.md` (de dónde sale cada imagen, cómo se rehace y las notas técnicas de abajo). Un commit con eso (en español, terminando
  SOLO con la línea `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR`; ningún «Co-Authored-By» ni nombre de modelo
  de IA). No hagas push.

## Qué tiene que enseñar la maqueta (cada una con «Hoy», captura real, y «Propuesta», dibujada encima en el estilo del programa, a 1024x768)
1. **LA 8: «LO MÁS PEDIDO DE SPOTIFY DE LA SEMANA» BAJO EL TECLADO**, antes de escribir. Hoy el panel bajo el teclado trae «LO MÁS PEDIDO DE
   LA SEMANA» solo con tus canciones (y sin ninguna pedida no sale). Propón cómo entran las de Spotify (¿juntas con las tuyas en una sola lista
   con una marquita de Spotify, o una cabecera aparte?, ¿cuántas caben en el hueco?) y QUÉ SE ENSEÑA cuando aún no hay pedidas (por ejemplo:
   nada, como hoy; o una frase que invite a escribir; o lo más pedido de siempre). Una o dos variantes y tu recomendación.
2. **LA 10: SI SPOTIFY NO PUEDE TOCAR, NO OFRECERLO.** Hoy, sin red, con Soloist sin contestar o con Spotify frenando, el buscador sigue
   enseñando resultados de Spotify y al pedirlos dice «Espera un momento y vuelve a intentarlo» (el cliente pierde su turno). Dos formas:
   (A) los resultados de Spotify salen atenuados con un aviso corto («Spotify no está disponible ahora») y no se dejan pedir; (B) no salen
   (solo lo tuyo) y una línea discreta lo dice. Dibuja las dos en el buscador y en una pared de artista de Spotify (y el disco dorado), con lo
   que pasa al volver Spotify. Tu recomendación.
3. **LA 11: «CARGANDO DE SPOTIFY…» MIENTRAS EMPIEZA.** Hoy, cuando le toca a una de Spotify, la franja «AHORA SUENA» ya la enseña y se oyen
   1 a 3 s de silencio sin explicación. Propón el aviso (un anillo chico o «Cargando de Spotify…» en la franja, en el reposo y en la pared)
   hasta el primer sonido, que se vaya solo y que nunca tape lo que el cliente está eligiendo. Dilo honesto: otra mejora de la lista (la 1,
   que pide la compilación completa y probarla con el Soloist de verdad) quitaría casi todo ese silencio; esta es para mientras tanto o por si
   la 1 no alcanza. Si el aviso pudiera parpadear (aparece y se va en medio segundo), propón cuándo NO enseñarlo.
4. Lo que manda siempre: todo texto se lee, nada cambia de sitio de lo que ya hay, la calma mientras alguien elige, y nada que suene sin
   créditos. Si algo propuesto rompe una regla, no lo propongas.
5. Al final, la LISTA DE DECISIONES para el dueño, numerada y corta, que él pueda contestar con números.

## Las notas técnicas (en `LEEME.md`, NO en la página del dueño)
Para el programador que lo haga después: de dónde saldría «lo más pedido de Spotify de la semana» sin guardar de Spotify más de lo que permiten
sus términos (uri, título, artista, duración, con fecha; mira cómo se guarda `rocola_semana.txt` y la memoria temporal de
`RocolaOs.SpotifyCatalogoMemoria.cs`), de dónde sale su portada sin gastar peticiones, qué estado dice «Spotify no puede tocar»
(`PuedePedir` y lo que mira) y cómo se entera la pantalla de que ya suena el primer sonido (la fuente de Spotify). Qué piezas de dibujo de hoy
se reusan. Di lo que no pudiste comprobar.

## La página
- Una sola página HTML que se ve bien en un TELÉFONO (400 px de ancho) y en una computadora; en el teléfono «Hoy» y «Propuesta» una debajo
  de la otra, en la computadora lado a lado. Imágenes como archivos aparte (rutas relativas).
- Título corto de 2 a 4 palabras («Spotify en la rocola» o parecido). Colores en `:root` con su versión oscura (`prefers-color-scheme` y
  `[data-theme]`), fondo del `body` explícito, márgenes laterales de al menos 16 px, nada que se salga de lado. Sin scripts de fuera salvo
  cdnjs.cloudflare.com (versión exacta). Nada de `alert`, `confirm` ni `localStorage` obligatorio.
- Español sencillo, sin jerga (el dueño no es técnico). Nada de nombres de archivos ni de código en lo que lee el dueño.
- Las imágenes «Propuesta» deben parecer de verdad lo que la rocola pintaría (su letra, sus colores, sus tarjetas). Míralas tú antes de
  entregar (Chromium con Playwright, a 400 px y a 1280 px): que nada se monte ni se salga de lado.

## El informe final (tu última respuesta)
Lo que enseña la maqueta, tu recomendación en cada pregunta, la lista de decisiones para el dueño, lo esencial de las notas técnicas (y qué
no pudiste comprobar), las rutas de los archivos, el commit, y lo que no pudiste hacer.
