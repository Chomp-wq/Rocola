# fondo-programa (la 55): temperatura, errores del disco, botones y copia rápida de las tablas

Rama `claude/55-fondo-programa`, desde `30511ba5` de `claude/modest-carson-fa2v2n`. Cuatro puntos, cada uno en su commit:

| Punto | Commit | Función en `rocola_os.txt` | De fábrica |
|---|---|---|---|
| B24 temperatura | `4e758503` | `temperatura` | encendida |
| B25 errores del disco | `a341fc9f` | `disco-errores` | encendida |
| B27 botones (la medida) | `2ab91373` | `latencia-botones` | encendida |
| B28 copia rápida de las tablas | `2f3e0d8e` | `tablas-rapidas` | encendida |

Las cuatro se apagan con `nombre=0` en `rocola_os.txt`. Ninguna cambia lo que se ve ni lo que se oye: solo escriben la bitácora, el diario
de la noche y `rocola-vivo.txt`, y dos de ellas ponen un aviso en rojo en el teléfono cuando pasa algo (como los avisos en rojo que ya hay).
Nada de IA, ningún hilo nuevo (todo va en el latido de Rocola OS que ya existe, que lee como mucho cada 30 s), ningún flujo de Actions lanzado.

**Ganchos: ninguno.** No hizo falta tocar `Codigo/`: lo que se cambió de lo que ya existía está en `Plataforma/`, `Nativo/`, `Consola/` y
`RocolaOs/` (abajo, línea por línea). `python3 Pruebas/RocolaOs/ganchos.py`: TODO BIEN (91 archivos comparados, 43 con ganchos, todos los
de antes). Los números g1590 a g1609 quedan libres.

## 1. B24: vigilar la temperatura

- **Nuevo:** `RocolaOs/RocolaOs.Temperatura.cs` (función `temperatura`, registro en la línea 40; constantes en la 54) y
  `RocolaOs/RocolaOs.TemperaturaPrueba.cs` (`--prueba-temperatura`).
- **Qué lee:** los sensores de `/sys/class/hwmon/hwmonN/` que se llaman `k10temp` (el procesador) y `radeon` (la tarjeta de video del mismo
  chip): `temp1_input` y su límite (`temp1_crit`, o `temp1_max` si no hay). El umbral es ese límite **menos 5 °C**. Se lee cada 30 s desde el
  latido (dos archivos chiquitos). Si al arrancar no hay sensores, se buscan otra vez cada 10 min.
- **Dónde se ve:** bitácora (al arrancar los sensores con su umbral; cada 30 min lo de ahora y la máxima de la noche; al empezar y acabar el
  calor), diario de la noche (la máxima en décimas de grado, en un campo nuevo al FINAL del renglón: `RocolaOs.TelefonoIdeas.cs:476, 513,
  582, 614, 683`; la versión de antes no lo ve), el JSON de salud (`temp_max`, línea 747), `rocola-vivo.txt`
  (`temperatura=k10temp 45.1/65.0 radeon 50.0/115.0 max_noche=52.3 aviso=0`) y, si un sensor pasa su umbral más de 2 minutos seguidos, el
  aviso en rojo «La rocola se está calentando» en el teléfono (`RocolaOs.TelefonoIdeas.cs:199`), que se queda una hora después de enfriarse.
- **Lanzador:** `sistema/board/rocola/rootfs_overlay/usr/bin/rocola:727`: carga `k10temp` una vez si no está (si falla, nada).

## 2. B25: aviso si el disco da errores

- **Nuevo:** `RocolaOs/RocolaOs.DiscoErrores.cs` (función `disco-errores`, registro en la línea 49) y `RocolaOs.DiscoErroresPrueba.cs`.
- **De dónde:** del MISMO lector de `/dev/kmsg` que ya tenía la bitácora de las teclas (`Plataforma/TeclasBitacora.cs:108-160`; no se abre
  otro). Ahora lee el núcleo desde el encendido (antes saltaba al final): lo de antes de abrir la rocola solo cuenta para el disco; lo de
  USB sigue siendo solo desde ahora. Cuentan los errores de bloque (`I/O error, dev sda`, `critical medium error`, `Buffer I/O error`), las
  excepciones del controlador (`ataN.00: exception Emask`) y los errores de ntfs3/ext4 con prioridad de error, solo del disco de la música
  (`/rocola/disco`) y del de los datos (el loop de `/rocola/datos` y el disco donde está su archivo). Una USB que falla no cuenta.
- **Dónde se ve:** bitácora (como mucho un renglón por minuto), aviso en rojo en el teléfono «El disco de la música da errores de lectura:
  respalda tu música» con cuántos hubo hoy y la hora del último (`RocolaOs.TelefonoIdeas.cs:191`), el renglón del disco en rojo en Ctrl+F3 →
  Equipo → Estado (`RocolaOs.DatosContenida.cs:98`) y `rocola-vivo.txt` (`disco_errores=hoy N total M ultimo HH:mm dev`).
- Para probar sin un disco malo: `ROCOLA_KMSG_ARCHIVO` y `ROCOLA_KMSG_DISCOS` (solo pruebas).

## 3. B27: los botones

**Primero la medida.** `RocolaOs/RocolaOs.LatenciaBotones.cs` (función `latencia-botones`, registro en la línea 46): desde la hora que el
núcleo le pone al evento de la tecla hasta que el primer cuadro presentado después de atenderla queda en pantalla. Cambios en lo que ya
existía, todos fuera de `Codigo/`:

- `Plataforma/TeclasLinux.cs:60` y `:149`: guarda la hora del evento que se está entregando (y la de una tecla de prueba).
- `Nativo/CompositorPantalla.cs:113, 157, 159`: avisa justo antes de presentar cada cuadro.
- `Consola/Pantalla/Kms.cs:170, 187`: la hora del barrido que trae el aviso del cambio de página (`Kms.AlVerse`).

Se ve cada 30 min en la bitácora (p50, p95, el mayor, por partes y cuántos cambios de pantalla hubo hasta verse) y en `rocola-vivo.txt`
(`botones_latencia=N p50 p95 mayor`, `botones_latencia_partes=...`, `botones_latencia_cambios=...`). Sin memoria por cuadro: todo en
arreglos hechos al arrancar.

**Lo medido** (fuera de pantalla, llvmpipe, en esta máquina; no son los números del bar):

| Cómo llegó la tecla | p50 | p95 | mayor | atender / dibujar / presentar (p50) | cambios hasta verse |
|---|---|---|---|---|---|
| `ROCOLA_PULSA` (3 corridas de 40 teclas) | 24 a 33 ms | 36 a 57 ms | 36,1 a 57,6 ms | 6-15 / 15-17 / 1 ms | todas 1 |
| evdev de verdad (30 toques) | 27 a 33 ms | 40 a 44 ms | 44,6 ms | ~8-10 / ~19 / 1 ms | todas 1 |

**¿Hay un cuadro de más?** En el programa, no: con `RespuestaInmediata` (la de fábrica) cada tecla ya adelanta el cuadro siguiente
(`GpuPanel.TouchUi`), y todas las teclas medidas salieron en el primer cuadro. **Por eso no cambié nada.** Por KMS sí puede haber uno, y es
a propósito: desde el 3-11-2026 `Kms.Presenta` no espera el cambio de página para que el procesador prepare el cuadro siguiente mientras la
tarjeta acaba el anterior. Con la rocola dibujando sin parar, el cuadro de una tecla espera al que ya iba en camino: 2 cambios en vez de 1,
unos 16,7 ms más a 60 Hz. Quitarlo (`ROCOLA_FLIP_ESPERA=1`, lo de antes) le quita al A4 esa preparación a la vez. Sin los números del A4 no
se toca: la medida nueva los da (ver «Lo que queda por ver en el A4»).

## 4. B28: la copia rápida para las demás tablas grandes

- **Nuevo:** `RocolaOs/RocolaOs.TablasRapida.cs` (lo común y la función `tablas-rapidas`, registro en la línea 37), `RocolaOs.MedidaTablaRapida.cs`,
  `RocolaOs.MedidaFichaRapida.cs`, `RocolaOs.HuecosRapida.cs` y la prueba `RocolaOs.TablasRapidaPrueba.cs`.
- **Cambiado:** `RocolaOs.MedidaTabla.cs:116` (Carga lee con la copia), `:145` y `:154` (la cuenta de cambios para no escribir una copia de
  una tabla que cambió mientras se leía); `RocolaOs.MedidaFicha.cs:68, 224, 252` (lo mismo con las fichas); `RocolaOs.Huecos.cs:128`.
- **Tablas:** `rocola_medida_nueva.txt` → `tablas/rocola_medida_nueva.bin`, `rocola_ficha.txt` → `tablas/rocola_ficha.bin`,
  `rocola_huecos.txt` → `tablas/rocola_huecos.bin`. Mismas reglas que B17: el texto sigue siendo el original y lo único que se escribe al
  guardar; la copia va solo en el espacio propio de Rocola OS; guarda cuántos bytes del texto cubre, la huella de sus primeros 4 KB y de los
  4 KB que acaban ahí, y la huella de toda la copia; si algo no cuadra no se usa y se lee el texto entero como antes; se escribe en `.nueva`,
  se manda al disco y se renombra; no se escribe si el texto o la tabla cambiaron mientras se leía. Se rehace con la regla de B17 (sin copia,
  o con 2 000 renglones o 4 MB nuevos detrás de ella). Si el texto se compacta, la copia se rehace del texto compactado.
- **Exactamente lo mismo en memoria:** los renglones van en la copia en el orden en que llegaron sus llaves, así los diccionarios quedan en el
  mismo orden que leyendo el texto (importa: `ConcurrentDictionary` y `Dictionary` se recorren en ese orden). Las cadenas se comparten igual
  (las rutas con las de la biblioteca, los codificadores y huellas con su tabla de vistas, «» y «-» las de siempre).
- **Por qué no las letras** (`rocola_letras_mp3.txt`): sus renglones son casi solo texto (la ruta y palabras); una copia binaria guarda las
  mismas cadenas y ahorra poco. La de las copias ya la hizo B17.

### La prueba del volcado

`--prueba-tablas-rapidas` (63 bien, 0 mal) inventa cada tabla con lo raro de una de verdad (medidas repetidas, rutas que solo cambian en
mayúsculas, renglones de versiones viejas, renglones rotos, fichas con el mismo contenido en dos rutas, tramos, Spotify, la cadena B) y
vuelca **cada campo de cada objeto** (también los privados; los números bit a bit) **en el orden en que se recorre el diccionario**. Compara
el texto entero contra la copia, la copia más renglones añadidos, la copia rehecha, y copias que no deben usarse (un byte cambiado, cortada,
con un byte de más, de otra versión, de otra tabla, el texto cambiado al principio o al final, el texto más corto). Y que no se escriba
cuando el texto no acaba en renglón entero, cambió después de leerlo o la tabla cambió mientras se leía.

Además, con 118 000 renglones inventados, `--prueba-tablas carga` (la orden que ya existía, que vuelca las tablas como al arrancar) da las
**mismas huellas sha256** en la base y en la rama, leyendo del texto y leyendo de la copia: `medida-orden 8c232894…`, `medida-busca
79ebdcf7…`, `ficha-orden ac6868f7…`, `huecos 824eddb1…`, `huecos-publicado 40a410d5…`. (`ficha-busca` cambia de la primera corrida a la
segunda también en la base, porque buscar añade renglones al texto; en las dos corridas da lo mismo en base y rama: `73f930bd…` y
`10e6109d…`. La segunda corrida de la rama ya leyó la copia y los 1 301 renglones nuevos del texto.)

### Lo medido al arrancar (118 000 renglones inventados, NativeAOT perfil a4, esta máquina)

`--prueba-tablas mide <tabla>` (lee la tabla como al arrancar en un programa recién abierto; tres corridas):

| Tabla (texto) | Base: reloj / procesador | Rama con copia: reloj / procesador | Copia en disco |
|---|---|---|---|
| medida (44 MB) | 633-667 / 580-599 ms | 377-432 / 314-357 ms | 40 MB |
| fichas (33 MB) | 569-658 / 499-572 ms | 353-411 / 306-345 ms | 33 MB |
| huecos (14 MB) | 168-177 / 152-155 ms | 155-171 / 118-128 ms | 14 MB |
| **las tres** | **~1 390 / ~1 250 ms** | **~930 / ~790 ms** | 87 MB |

Con la función apagada la rama tarda lo mismo que la base. Lo que queda en memoria pesa lo mismo (`vivo_mb` 72,9 / 69,1 / 34,5 en las dos);
lo que se pide de paso sube un poco (87 → 95 MB la medida, 87 → 96 las fichas, 39 → 42 los huecos) porque la copia se lee entera a una lista
antes de meterla (si algo no cuadra no se mete nada). Con JIT la diferencia es mayor (medida 1 950 → 720 ms), pero en el bar va NativeAOT.
El grueso de lo que queda es crear los objetos y meterlos al diccionario, igual que con el texto.

## Las pruebas

Rama compilada con `dotnet build RocolaXp.csproj -c Release`: **0 errores, los 10 avisos de siempre** (los mismos de la base:
SYSLIB0054 ×6, CA2022 ×2, SYSLIB0050, CA2014). `dotnet publish RocolaXp.csproj -c Release -r linux-x64 -p:RocolaPerfil=a4`: **sin avisos IL ni
AOT**. `Consola.csproj` y `Pruebas/RapidoGeneral` también compilan (por el cambio en `Kms.cs`).

Con `ROCOLA_OS=1`, `ROCOLA_DATOS` (los seis tonos de 20 s y el `rocola_teclas.txt` del encargo), `ROCOLA_RUN` y `ROCOLA_PANTALLA=fuera:1024x768`:

| Orden | Base `30511ba5` | Rama |
|---|---|---|
| `--prueba-unica` | 711 bien, 1 mal | 711 bien, 1 mal (el mismo) |
| `--prueba-telefono` | | 54 bien, 0 mal |
| `--prueba-teclas` | | TODO BIEN (72) |
| `--prueba-copias-rapida` | 39 bien, 0 mal | 39 bien, 0 mal |
| `--prueba-diario-salud` | | 30 bien, 0 mal |
| `--prueba-memoria-cuadro` | | 35 bien, 0 mal |
| `--prueba-temperatura` (nueva) | — | 40 bien, 0 mal |
| `--prueba-disco-errores` (nueva) | — | 47 bien, 0 mal |
| `--prueba-latencia-botones` (nueva) | — | 37 bien, 0 mal |
| `--prueba-tablas-rapidas` (nueva) | — | 63 bien, 0 mal |

El «mal» de `--prueba-unica` («Pantalla > La pared y el disco: todo cabe sin desplazar (771 de 554 px)») sale igual en la base: es de esta
máquina (las letras de llvmpipe), no de la rama. Las listas de BIEN y MAL de base y rama son idénticas.

**Lo que se ve, contra la base:** `compara-capturas.sh` corre la base y la rama con las mismas teclas (arranque, buscador escribiendo
«tema», dos monedas y poner una canción) a 1024×768 y 1280×1024. El cielo se mueve, así que se compara con lo que la base cambia contra sí
misma: la rama cambia contra la base **menos** pixeles que la base contra sí misma en las ocho capturas (por ejemplo, monedas 1024×768:
base contra base 628 830, base contra rama 439 123), y vistas a ojo, la interfaz (letreros, tarjetas, créditos, cola) es la misma.

## Lo que no hice y por qué

- **B27, quitar un cuadro:** no lo hay en el programa (los números de arriba). El de KMS es a propósito y quitarlo sin medir en el A4
  podría bajar los cuadros por segundo; queda la medida para decidir.
- **B28, las letras de los MP3:** poco que ganar (ver arriba).
- `rocola-vivo.txt` no se escribe fuera del equipo (lo escribe la función «vida» del sistema); los renglones nuevos se probaron con las
  funciones `Vivo` de cada punto en sus pruebas.

## Con las otras ramas de la 55

- `claude/55-fondo-sistema` también toca `sistema/board/rocola/rootfs_overlay/usr/bin/rocola`, en otros lugares: `git merge-tree` las junta
  **sin choque**. `claude/55-tecopt`, `claude/55-fv4` y la punta de `modest-carson` también se juntan sin choque.
- `RocolaOs.TelefonoIdeas.cs` (los avisos en rojo y el diario) lo toqué para B24 y B25; si `claude/55-telefono` (B29 «Algo pasó», T1, T2)
  o `claude/55-pantalla` lo tocan, puede chocar ahí. Cuando revisé, esas dos ramas todavía no estaban en GitHub.
- No usé ganchos, así que `GANCHOS.tsv` no choca.

## Lo que queda por ver en el A4

1. **Temperatura:** qué marca `k10temp` (Tctl) en reposo y a media noche, y si su límite (`temp1_crit`/`temp1_max`) existe en ese procesador.
   En la familia 15h Tctl no son grados reales; si el aviso salta de más o nunca, ajustar el margen de 5 °C.
2. **Disco:** que `/rocola/disco` y `/rocola/datos` se reconozcan (la bitácora dice al arrancar qué discos vigila).
3. **Botones:** dejar una noche con `latencia-botones` y mirar `botones_latencia_cambios` en `rocola-vivo.txt`; luego otra con
   `ROCOLA_FLIP_ESPERA=1`. Si con la espera la mayoría sale en 1 cambio y los cuadros por segundo (`memoria-cuadro`, `fps`) no bajan, se puede
   cambiar de fábrica.
4. **Tablas:** el renglón `[tablas-rapidas]` de la bitácora al arrancar dice cuántas salieron de la copia y en cuántos ms; comparar con
   `tablas-rapidas=0`. El disco del bar es más lento que este: la copia (87 MB con 118 000 canciones) se lee en lugar del texto (91 MB), así
   que no debería pesar más; y confirmar que hay lugar en el espacio propio de Rocola OS.

## Cómo repetirlo

```
cd sistema/rocola/Xp && dotnet build RocolaXp.csproj -c Release
B=bin/Release/net10.0/rocola-xp
ROCOLA_OS=1 ROCOLA_DATOS=<datos> ROCOLA_RUN=<datos>/run ROCOLA_PANTALLA=fuera:1024x768 $B --prueba-tablas-rapidas      # (y las demás órdenes)
$B --prueba-tablas-rapidas inventa <carpeta> 118000        # las tres tablas inventadas
$B --prueba-tablas mide medida                             # con ROCOLA_DATOS=<carpeta>; con ROCOLA_TABLAS_RAPIDAS_CARPETA=<carpeta>/tablas lee la copia
DATOS0=<datos> bash Pruebas/RocolaOs/fondo-programa/compara-capturas.sh <base>/bin/Release/net10.0 bin/Release/net10.0
```
