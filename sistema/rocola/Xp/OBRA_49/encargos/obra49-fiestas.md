# Encargo F (sistema-49): las decoraciones de todas las fechas, como la maqueta aprobada

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la PRIMERA entrada (la decisión del dueño del 4-12-2026 sobre la maqueta: lo que va en cada fecha) y las del mismo día sobre
las fiestas («Por qué chingados navidad tendría esa decoración tan colorida?…», la revisión de todas las fechas, «tampoco me gustan las
nochebuenas», «que agregue más festividades…»), la del 27-11-2026 («que se note más») y la del 20-11-2026 (las seis reglas del cielo vivo).
`sistema/rocola/Xp/FASE11_cielo-fiestas.md` explica cómo están hechas hoy.

**LA MAQUETA APROBADA ES LA REFERENCIA**: `sistema/rocola/Xp/OBRA_49/maquetas/fiestas/` (`index.html` con lo de cada fecha en palabras,
las imágenes `prop-*.jpg` y sus fuentes `fuentes/`: `deco.py`, `piezas.py`, `fiestas.py`, con las formas, los colores y los tamaños que
se dibujaron). Lo que programes debe parecerse a la maqueta; donde el programa no pueda hacerlo igual, lo más parecido, y dilo.

## Lo distinto de la base para este encargo
- Tu letra: **F**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-F` (compila a `.../obra49-F/bin`; baterías en `.../obra49-F/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock`.
- EL PROGRAMA DE REFERENCIA (la rama sin tus cambios) ya está compilado en `/root/rocola-trabajo/ref-768bf88` (la rama con la calma juntada).
- La regla «HASTA LAS 19:30 UTC…» de la base NO vale aquí.
- Tus ganchos libres: **g750 a g759** (lo ideal: ninguno; las fiestas viven en `RocolaOs/`).
- Commits: en español (qué y por qué), terminando cada mensaje con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` y sin ningún nombre de modelo de IA.
- Tus archivos: `RocolaOs/RocolaOs.CieloFiesta*.cs` y archivos NUEVOS tuyos (`RocolaOs.CieloFiesta*.cs`), sus pruebas
  (`--prueba-…` de las fiestas, `Pruebas/RocolaOs/cielo-fiestas/`) y `FASE11_cielo-fiestas.md`. La CALMA de los efectos del cielo ya está juntada en tu rama (encargo C, `RocolaOs.CieloCalma.cs`; AGENTS.md la entrada «encargo C»):
  respétala. Otro programador hará a la vez la AURORA MÁS SUAVE (encargo AU: la malla de la aurora y las líneas de la G); no toques `RocolaOs.Cielo.cs`, `RocolaOs.CieloLuna*.cs`, `RocolaOs.CieloNubes.cs`, `RocolaOs.CieloLluvia.cs`,
  `RocolaOs.CieloClimaLuz.cs`, `RocolaOs.CieloNebulosas.cs` ni `RocolaOs.AuroraVibra*.cs` salvo lo mínimo, y dilo.

## Lo que hay que hacer (lo decidido, fecha por fecha: la primera entrada de AGENTS.md)
1. **LA NAVIDAD** (todo diciembre salvo el 12 y del 16 al 23): guirnalda de PINO VERDE con esferas rojas, doradas y blancas, moños rojos
   y foquitos cálidos (la variante **A, foquitos medios**), de la que cuelgan estrellas doradas, esferas y copos; flotan copos de seis brazos,
   nieve fina y estrellitas doradas; la fila del horizonte con **ARBOLITOS** con foquitos, estrella y algún regalo; colores y aurora rojo,
   verde, dorado y blanco. SIN papel picado. **FUERA LAS NOCHEBUENAS** (quita la flor y lo que solo existía para ella). En la pared, como
   en la maqueta: sin guirnalda, la fila del horizonte, la nieve y las estrellas más suaves. En el reposo con música, como en la maqueta.
2. **FUERA EL PAPEL PICADO** de: Año Nuevo, Reyes, Candelaria, 14 de febrero, Bandera, Día de la Mujer, Día del Niño, 10 de mayo, Día del
   Padre, Santa Cecilia y la Guadalupana; cada una con LO SUYO como en la maqueta (lo que cuelga, lo que flota, la fila del horizonte, los
   colores y la aurora). Lo que ya tienen y se queda (la estrella guía de Reyes, la bandera grande, los fuegos y la cuenta de Año Nuevo),
   igual.
3. **SE QUEDAN IGUAL**, con su papel picado: Independencia (15 y 16 de septiembre, con los fuegos del Grito), Revolución, Día de Muertos y
   Posadas (16 al 23 de diciembre). Comprueba con capturas que quedan bit a bit como hoy, salvo lo que cambia a propósito (Muertos ya no el
   31 de octubre).
4. **HALLOWEEN, SOLO EL 31 DE OCTUBRE**, como en la maqueta (banderines naranja, morado y verde ácido, telarañas, murciélagos y arañitas
   colgando, fantasmitas, calabazas con luz y lápidas en el horizonte, aurora naranja, morada y verde). **DÍA DE MUERTOS, SOLO EL 1 Y 2 DE
   NOVIEMBRE** (hoy empieza el 31: mira el calendario).
5. **FIESTAS NUEVAS**: DÍA DEL MAESTRO (15-5), DÍA DE LA SANTA CRUZ (3-5), CARNAVAL (fecha MÓVIL: los días de carnaval de cada año, del
   sábado al martes antes del Miércoles de Ceniza, sacados de la Pascua con el cálculo de siempre -el algoritmo anónimo gregoriano-; con
   prueba de varios años conocidos) y PRIMAVERA (21-3, jacarandas y mariposas monarca), como en la maqueta. Cada una con sus colores,
   su mensaje en el escaparate (como las demás: mira FI5) y su estela de la fugaz (FI3) si las demás la tienen. NO van 5 de mayo, Día del
   Estudiante, Semana Santa, Día de los Inocentes ni San Judas.
6. «Tus fechas» (cumpleaños, luna de sangre) y todo lo demás del cielo vivo NO cambian.
7. LAS REGLAS de siempre: todo texto se lee (hasta 0,848 del alto, lo claro que suman las fiestas no pasa de lo que dejan hoy: mira cómo
   lo mide la batería `cielo-fiestas`), la calma al 35 % mientras alguien elige, nada cambia de lugar, con la función de las fiestas
   apagada o sin `ROCOLA_OS` el cielo de XP exacto, y el costo por cuadro parecido al de hoy (mídelo: cuántos triángulos y resplandores
   pinta cada fecha, `ROCOLA_FIESTAS_TRIS`, contra hoy; nada que haga lenta la tarjeta del A4).
8. **LA AURORA CON LOS COLORES DE LA FECHA, SOLO SIN MÚSICA** (petición del dueño del 4-12-2026, en `AGENTS.md` la entrada «mas
   subdivisiónes en la aurora boreal…», su punto (2); sustituye en eso la decisión del 27-11-2026 «la aurora con los colores de la fecha
   mucho más intensa»): FI1 (`RocolaOs.CieloFiesta.cs`, g128) pinta la aurora con los colores de la fecha SOLO cuando no suena nada; en
   cuanto suena una canción, la aurora lleva los colores de SIEMPRE de la canción (su disco y su género, los de XP y los de la aurora G), y
   entre los dos un cambio SUAVE (unos segundos, sin saltos; también al acabar la cola y volver a los de la fecha). Lo demás de la fiesta
   (lo que cuelga, lo que flota, el horizonte, el escaparate) NO cambia con la música. Con música, la aurora queda IGUAL que con las fiestas
   apagadas (compruébalo: la huella o la captura de la aurora con música y la fiesta puesta = la de sin fiesta). Lo que mide «hay música»: lo
   mismo que usa la rocola para «suena algo» (`nowPlaying` y lo que sepa Rocola OS); dilo.

## Cómo se prueba
- La orden de prueba de las fiestas (amplíala): el calendario de cada fecha nueva y cambiada (Halloween solo el 31; Muertos 1 y 2; el
  Carnaval de 2026 a 2032 contra las fechas conocidas; Maestro, Santa Cruz, Primavera; diciembre: Navidad, 12 Guadalupana, 16-23 Posadas).
- CAPTURAS del PROGRAMA a 1024x768, de noche, en el escaparate (y la Navidad también en el reposo con música y en la pared), de CADA fecha,
  en el MISMO instante y del mismo modo que la maqueta (mira `OBRA_49/maquetas/fiestas/fuentes/cap.sh`), y una página
  `OBRA_49/maquetas/fiestas-programa/index.html` con tres columnas por fecha: maqueta, programa nuevo y hoy (o dos en el teléfono), para
  que el orquestador y el dueño comparen. Míralas tú una por una: que se parezcan a la maqueta, que nada tape textos.
- Baterías (con el candado, comparando cada MAL con la referencia): `cielo-fiestas` entera (pon al día A PROPÓSITO solo lo que cambió por
  esta decisión, y dilo), `cielo` (lo de «apagado = XP»), `letra-cielo`. ganchos TODO BIEN; 0 errores y 10 avisos.
- El costo: la tabla de triángulos y resplandores por fecha, hoy y ahora.
- Lo del punto 8: una escena (o la orden de prueba) con una fecha de fiesta, sin música (la aurora de la fecha) y con una canción sonando
  (la aurora de la canción, igual que con las fiestas apagadas), y el cambio suave en medio (capturas a 0, a la mitad y al final).
