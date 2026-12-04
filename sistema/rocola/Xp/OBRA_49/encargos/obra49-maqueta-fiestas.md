# Encargo MF (sistema-49): la MAQUETA de las decoraciones de todas las fechas

NO PROGRAMAS NADA DEL PROGRAMA. Haces una maqueta (una página web que el dueño mira en su teléfono) para que él apruebe cómo se verá
cada fiesta ANTES de programarla. Lee las reglas comunes de `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (la parte de compilar,
correr la rocola fuera de pantalla y sacar capturas; no hay ganchos ni commits de código), y en `AGENTS.md` las TRES primeras entradas que
hablan de las fiestas (4-12-2026: «Por qué chingados navidad tendría esa decoración tan colorida? Me recuerda más a noche mexicana»; la
revisión de todas las fechas y «tampoco me gustan las nochebuenas»; y «que agregue más festividades, obviamente las que se celebren aquí en
México, como halloween»), además de la del 27-11-2026 sobre las fiestas («las decoraciones se me hacen muy sutiles, quiero que se note más»)
y la del 20-11-2026 sobre el cielo vivo (sus seis reglas). En `PENDIENTE.md` §1a, el renglón «LA NAVIDAD PARECE NOCHE MEXICANA».
`sistema/rocola/Xp/FASE11_cielo-fiestas.md` explica cómo están hechas hoy.

## Lo distinto
- Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-MF`. Programa: el de referencia ya compilado en `/root/rocola-trabajo/ref-e80bfb7`
  (no hace falta compilar). Las capturas abren la rocola entera: hazlas con el candado `/root/rocola-trabajo/fase11/pesado.lock`
  (otros tres programadores lo usan), de una tanda y soltándolo al acabar.
- Lo que entregas va en `sistema/rocola/Xp/OBRA_49/maquetas/fiestas/` de tu worktree: `index.html` (la página), las imágenes (JPEG de
  calidad 85, 1024x768 o menos) y `LEEME.md` (de dónde sale cada imagen y cómo se rehace). Haz un commit con eso (en español, terminando
  con la línea `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR`; ningún nombre de modelo de IA). No hagas push.

## Qué tiene que enseñar la maqueta
1. **CADA FECHA DEL CALENDARIO** (las 16 de hoy, más «Tus fechas»: cumpleaños y luna de sangre) en una tarjeta con DOS imágenes del mismo
   instante: **«Hoy»** (captura REAL del programa, con `ROCOLA_CIELO_FECHA` en esa fecha, de noche y con música, en el escaparate -la
   atracción- que es donde más se ve) y **«Propuesta»** (la misma captura con lo propuesto dibujado encima, en el estilo del programa:
   formas pintadas sencillas, el tamaño que tienen hoy las cosas -el papel picado de ~40x50 px, la fila del horizonte de ~34 px-; dibuja
   SOLO lo que cambia y tapa lo que se quita). Debajo, en palabras sencillas: qué CUELGA (la guirnalda), qué FLOTA, la FILA DEL HORIZONTE,
   los COLORES y la AURORA de esa fecha, hoy y propuesto. Que cada fecha sea COHERENTE con su fiesta (el papel picado solo donde es de la
   fiesta: Independencia, Revolución, Muertos, Posadas…).
2. **LA NAVIDAD primero y más grande**, con decoración navideña DE VERDAD y SIN papel picado. La propuesta que el dueño ya vio por escrito:
   una guirnalda de PINO VERDE con esferas, moños y foquitos cálidos; estrellas doradas y copos de nieve; en rojo, verde, dorado y blanco.
   Enséñala en las tres vistas (escaparate, reposo con música y la pared de discos, donde va tenue) y con dos variantes si hay duda (por
   ejemplo, más o menos foquitos). Recuerda que diciembre es Navidad todo el mes salvo la Guadalupana (el 12) y las Posadas (16 al 23).
3. **FUERA LAS NOCHEBUENAS** (la flor roja de Navidad): al dueño no le gustan. Quítalas de la Navidad y de donde estén, y dilo en cada fecha
   que las tenía.
4. **FIESTAS NUEVAS** que se celebran en México: **HALLOWEEN (31 de octubre) va seguro** (el dueño lo pidió: sustituye el «sin Halloween»
   del calendario del 20-11-2026); cuidado con que no choque con Día de Muertos (1 y 2 de noviembre): di qué días lleva cada una. Y una lista
   de CANDIDATAS para que el dueño elija, cada una con su propuesta dibujada y en qué días iría: Día del Maestro (15-5), 5 de mayo, Día de la
   Santa Cruz (3-5), Día del Estudiante (23-5), Semana Santa, Carnaval, Día de los Inocentes (28-12 -cuidado: es Navidad-), la primavera, y
   las que tú propongas que de verdad se celebren en México. Marca cuáles recomiendas y por qué, en una línea.
5. Lo que manda siempre (las reglas del cielo vivo): todo texto se lee (nada claro detrás de la letra: hasta 0,848 del alto el cielo no
   pasa de luminancia 0,17), la calma al 35 % mientras alguien elige, nada cambia de lugar, y con todo apagado la rocola es la de XP. Si
   algo de lo propuesto rompe una regla, no lo propongas.
6. Al final, la LISTA DE DECISIONES para el dueño, numerada y corta (por ejemplo: 1. ¿La Navidad así? 2. ¿Cuántos foquitos? 3. ¿Qué
   fiestas nuevas, además de Halloween? …), que él pueda contestar con números.

## La página
- Una sola página HTML que se ve bien en un TELÉFONO (400 px de ancho) y en una computadora: en el teléfono las dos imágenes de cada fecha
  una debajo de la otra; en la computadora, lado a lado. Imágenes como archivos aparte (`<img src="nombre.jpg">`, rutas relativas).
- Título corto de 2 a 4 palabras («Las fiestas del cielo» o parecido). Colores definidos en `:root` con su versión oscura
  (`prefers-color-scheme` y `[data-theme]`), fondo del `body` explícito, márgenes laterales de al menos 16 px, nada que se salga de lado.
  Sin scripts de fuera salvo de cdnjs.cloudflare.com (versión exacta); letras de Google Fonts si quieres. Nada de `alert`, `confirm` ni
  `localStorage` obligatorio.
- Español sencillo, sin jerga (el dueño no es técnico). Nada de nombres de archivos ni de código en lo que lee el dueño.
- Las imágenes «Propuesta» deben parecer de verdad lo que la rocola pintaría: mira cómo pinta hoy (`RocolaOs.CieloFiesta*.cs`,
  `FASE11_cielo-fiestas.md`) y dibuja en ese estilo (puedes armarlas con Python: Pillow o numpy, que están; o con SVG encima de la captura).
  Míralas tú antes de entregar: que nada tape textos ni se monte.

## El informe final (tu última respuesta)
Qué fechas hay y qué propones para cada una (una línea por fecha), las fiestas nuevas candidatas con tu recomendación, la lista de
decisiones para el dueño, las rutas de los archivos, el commit, y lo que no pudiste hacer.
