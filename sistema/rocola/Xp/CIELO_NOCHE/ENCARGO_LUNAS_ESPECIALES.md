# Encargo: LAS LUNAS ESPECIALES (segunda parte de la luna real)

El dueño aprobó hoy (1-12-2026): «Pon todos los tipos de lunas, y lo demás como me lo recomiendas». Son las cuatro de la fila «La luna» de la
maqueta `sistema/rocola/Xp/CIELO_NOCHE/maqueta-nebulosas-y-luna.html` (léela otra vez: cambió; mira `luna(R,p,tipo)`, `brillo()` y el final de
`pinta()`), y `CIELO_NOCHE/LEEME.md` («Las lunas especiales»). Todo va encima de la luna real (`luna_real`), con el cielo vivo; sin ROCOLA_OS, con
`cielo=0`, con `luna_real=0` o con la clave nueva apagada, como hoy EXACTO.

## 1. Los eclipses de verdad (luna de sangre y eclipse parcial)
- Embebe la tabla `…/scratchpad/neb/programa/eclipses.tsv` (22 eclipses de 2026 a 2040, de la NASA; mira sus tres renglones de comentario):
  hora del máximo en TD (UT = TD − 73 s), tipo, magnitud de la sombra, minutos de parcial y de total.
- En cada cuadro (con la hora del cielo: la real, `ROCOLA_CIELO_FECHA` o «Ver cómo se vería») se saca el estado del eclipse, sin tarjeta:
  la sombra de la Tierra es un círculo de 2,6 radios de la luna; su centro pasa a una distancia mínima `dmin = 3,6 − 2·magnitud` (en radios de
  la luna; no menos de 0) en el máximo y se mueve en línea recta: `d(t) = sqrt(dmin² + (v·(t − tmax))²)`, con `v` tal que `d = 3,6` al empezar y
  al acabar la parte parcial (`tmax ∓ parcial/2`). La dirección en pantalla: una diagonal fija, de arriba a la izquierda hacia abajo a la derecha.
- La luna se hornea con ese estado (se rehornea cuando la sombra se mueve lo bastante para notarse: cada ~20 s durante el eclipse; fuera de él,
  como hoy). Dentro de la sombra (borde suave, `sm(2,74; 2,5; distancia al centro de la sombra)` como en la maqueta) la luna se ve COBRIZA:
  la cuenta de «sangre» de la maqueta (`f = 0,4 + 0,2·g`, `g = x·0,6 − y·0,8`; verde ·(0,36 + 0,14·g⁺), azul ·(0,2 + 0,07·g⁺)); fuera, la luna
  normal. En un eclipse parcial chico lo de dentro se ve casi negro-rojizo (como la opción «Eclipse parcial»: rojo ·0,2, verde ·0,07, azul ·0,05)
  y se va volviendo cobrizo conforme la luna entra entera (mezcla con la fracción de disco cubierta). Durante un eclipse la luna está llena: la
  fase es la real (será ~0,5); no la fuerces.
- **La luz roja en todo lo demás** (solo en los eclipses TOTALES; crece con la fracción de la luna dentro de la sombra, entera entre U2 y U3,
  y sube y baja suave): con `q = luna_sangre_rojo/100` (70 de fábrica) por esa fracción:
  - el cielo y todo lo que hay en él (degradado, estrellas, nubes, nebulosas nuevas, vía láctea, horizonte, aurora, piso mojado, fiestas) se
    multiplica por (1; 1 − 0,26·q; 1 − 0,31·q); la franja y las ventanas de abajo, la mitad de eso si es fácil (si no, nada: el vidrio ya deja
    pasar el cielo teñido). Busca la forma más barata y limpia: un cuadrilátero a pantalla completa en mezcla de multiplicar justo después de lo
    del cielo y antes de la interfaz, si `Tarjeta` lo permite; si no, tiñendo los colores de cada pintor. Dime cuál usaste.
  - un resplandor rojo alrededor de la luna (255,64,36; alfa 0,30·q en el borde de la luna, hasta ~17 radios), sumado;
  - los colores de las nebulosas nuevas, un 45 %·q hacia (255,70,50) (si las nebulosas nuevas aún no están en tu rama, deja un punto de enchufe
    público, p. ej. `RocolaOsCieloLuna.RojoDeSangre` de 0 a 1, y dímelo: lo conecto yo al juntar);
  - el texto blanco se sigue leyendo (regla 3): no subas la luminancia del cielo.
- Solo se ve si la luna está sobre el horizonte a esa hora (con la luna en su sitio de XP, `luna_camino=0`, se ve siempre que el eclipse ocurra
  de noche en la ciudad del bar).

## 2. La luna de sangre en «Tus fechas»
- Tipo nuevo `sangre` en `rocola_fechas.txt` (`RocolaOs/RocolaOs.CieloFiestas.cs`, junto a cumple, aniversario, fiesta, quitar, mensaje,
  fuegos): «DD-MM;sangre;» = esa noche (de las 19:00 de ese día a las 6:00 del siguiente, hora del bar) la luna es de sangre entera, con su luz
  roja, entrando y saliendo en 10 minutos. Si esa noche la luna no está llena, se ve llena igual (es un capricho del dueño, no astronomía).
- En la pestaña «Fiestas» de la hoja Imagen, en «Tus fechas», un botón «Agregar luna de sangre» (pide solo el día y el mes, como los otros).
  Mira si la tarjeta tiene sitio; si no, dime qué propones.

## 3. Superluna
- La distancia de la luna (hoy `RocolaOsAstro.Luna` no la da): añade la serie corta de Meeus para la distancia (los términos principales:
  385 000,56 − 20 905,36·cos M' − 3 699,11·cos(2D − M') − 2 955,97·cos 2D − 569,93·cos 2M' + 48,89·cos M − 3,15·cos 2F + 246,16·cos(2D − 2M')
  − 152,14·cos(2D − M − M') − 170,73·cos(2D + M') − 204,59·cos(2D − M) − 129,62·cos(M' − M) + 108,74·cos D + 104,76·cos(M + M') …, en km) y
  compruébala con dos fechas conocidas (p. ej. perigeo y apogeo de un mes: unos 357 000 a 370 000 km y 404 000 a 406 500 km).
- El tamaño de la luna sigue esa distancia, exagerado al doble para que se note: `escala = 1 + 2·(384 400/d − 1)`, acotada de 0,90 a 1,14. Es
  «superluna» cuando está casi llena (luz > 0,97) y a menos de 361 000 km: entonces además su halo crece (como `brillo()` con «super»: alfa 0,26
  y hasta 5 radios). El cambio de tamaño de un día a otro es mínimo: no hace falta suavizarlo.

## 4. Luna dorada
- Solo con la luna en su camino real (`luna_camino=1`): por debajo de 12° de altura se va tiñendo de dorado hasta el horizonte (verde ·0,8 y
  azul ·0,5 a 0°, con smoothstep) y su halo pasa a (255,176,90). Es color en el vértice o en el horno, lo que salga más barato; no rehornees por
  cada grado.

## 5. Claves, pruebas y vistas
- Claves en la función «cielo»: `lunas_especiales` (sí/no, ENCENDIDA) y `luna_sangre_rojo` (0 a 100, 70). Una fila en «Día y noche» debajo de
  «La luna de verdad»: «Lunas especiales», descripción «Luna de sangre y eclipses en sus fechas, superluna y luna dorada.» (si no cabe, dímelo).
- Para pruebas y capturas: `ROCOLA_CIELO_LUNA_TIPO=sangre|parcial|super|dorada` fuerza ese estado (sangre = totalidad con q de la clave; parcial =
  media luna dentro de la sombra; super = escala 1,14 y llena; dorada = altura 0°). Y, si es fácil, en «Ver cómo se vería» un mando «La luna:
  la de esa fecha / de sangre / eclipse parcial / superluna».
- Orden nueva `--prueba-lunas-especiales` (sin tarjeta), BIEN/MAL: la tabla se lee entera (22, 12 totales y 10 parciales); para el eclipse del
  2029-06-26: antes del parcial nada, a mitad del parcial la sombra cubre parte, en el máximo fracción 1 y rojo = q, después nada; para el del
  2028-01-12 (magnitud 0,066) nunca hay rojo en lo demás; el tipo `sangre` de «Tus fechas» (a las 23:00 de su día sí, a las 12:00 no, a las 3:00
  del día siguiente sí); la distancia de la luna en dos fechas; la escala acotada; la dorada a 0°, 6° y 20°; hornear dos veces da lo mismo.
- Las mismas comprobaciones de siempre: compila en Release (0 errores), `ganchos.py` TODO BIEN, `--prueba-luna-real`, `--prueba-imagen`,
  `--prueba-cielo-sol`, `--prueba-cielo-huella` (las tres huellas iguales).
- Capturas con `cap.sh` (una por una, `letra_cielo=0 luna_camino=0`, fecha "2026-11-24 22:00", luna llena): `le-sangre` con
  `ROCOLA_CIELO_LUNA_TIPO=sangre` (se pasa como variable: `ROCOLA_CIELO_LUNA_TIPO=sangre PROG=… bash cap.sh …`; si el guion no pasa la
  variable al programa, mira cómo pasa las demás y dímelo), `le-parcial`, `le-super`, y `le-eclipse` con fecha "2029-06-25 21:20" sin forzar nada
  (el eclipse de verdad, en totalidad). Míralas y descríbelas.

## Reglas (las mismas)
Ganchos de una línea apuntados en `GANCHOS.tsv`; no tocar `Rocola/`, `AGENTS.md`, `PENDIENTE.md` ni las nebulosas; una sola compilación en
Release; sin `git push`; un commit nuevo encima del tuyo, con las dos líneas de atribución; informe exacto con la salida real de cada prueba.
