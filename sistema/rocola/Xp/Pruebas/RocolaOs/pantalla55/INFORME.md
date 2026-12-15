# INFORME de la 55, pantalla: F31, F32 y F33 (15-12-2026)

Rama `claude/55-pantalla`, sacada de `98c2e7f9` (`claude/modest-carson-fa2v2n`). Lo que piden la entrada de AGENTS.md del 15-12-2026
(las decisiones del dueño a las maquetas de la 55) y `Pruebas/RocolaOs/maquetas-55/` (TEXTOS.md, f31-*, f32-*, f33-*).

**En corto.** Las tres cosas están hechas y probadas, cada una en su commit. Cada una tiene su clave en `rocola_os.txt`, apagada de
fábrica, y su interruptor en Ctrl+F3 › Pantalla › «La cola a la vista» (la tarjeta «SONÓ, LA COLA Y PORTADAS»). Con las tres
apagadas, la rocola sale igual que la base (créditos, cola, capturas y bitácora). Usé cinco ganchos, g1630 a g1634, y `ganchos.py`
dice TODO BIEN. Ninguna prueba de antes empeoró. La prueba nueva `--prueba-pantalla55` da 61 bien, 0 mal, y la batería nueva
`pantalla55/prueba.sh` da TODO BIEN. Los cuadros no bajan (ver «Lo medido»). Son cuatro commits: uno por cosa y un
arreglo de F33 que salió al medir.

## Cómo se compiló

- .NET 10.0.116, del apt de Ubuntu 24.04 (la descarga de Microsoft está cerrada en esta máquina).
- `cd sistema/rocola/Xp && dotnet build RocolaXp.csproj -c Release`: 0 errores, los 10 avisos de siempre. La base `98c2e7f9` se
  compiló en otra carpeta (`/home/claude/base`, un worktree) con la misma orden: 0 errores, 10 avisos.
- NativeAOT: `dotnet publish RocolaXp.csproj -c Release -r linux-x64 -p:RocolaPerfil=a4`: sin avisos IL ni AOT (solo los 10 de
  siempre, del compilador de C#).

## Las claves (todas en `rocola_os.txt`, todas 0 de fábrica)

| Clave | Qué hace | Su interruptor en Ctrl+F3 |
|---|---|---|
| `acaba_de_sonar` | F31: el atajo «Lo que acaba de sonar» del buscador | Pantalla › La cola a la vista › SONÓ, LA COLA Y PORTADAS |
| `ya_en_cola` | F32 (opción A): pedir una que ya espera en la cola no cobra y avisa su lugar; VERDE otra vez en 3 s la pide | Pantalla › La cola a la vista › SONÓ, LA COLA Y PORTADAS |
| `portada_paquete` | F33: tus discos sin portada toman la del paquete del catálogo si artista y disco coinciden sin duda | Pantalla › La cola a la vista › SONÓ, LA COLA Y PORTADAS |

Las tres cuelgan de una función nueva de Rocola OS, `pantalla_55`, encendida de fábrica (como `ajustes_ayudas` y `pedidas_bar` de
FV4): sola no hace nada; cada clave decide lo suyo. `pantalla_55=0` apaga las tres de golpe.

## Lo que hice (archivo y línea, en `sistema/rocola/Xp/`)

### Archivos nuevos

- `RocolaOs/RocolaOs.Pantalla55.cs`: la función `pantalla_55`, sus tres claves y la tarjeta de Ctrl+F3 (`UnicaTarjetaPantalla55`).
- `RocolaOs/RocolaOs.AcabaDeSonar.cs` (F31):
  - El latido (1 s, en el hilo de la pantalla) mira la que suena: por dónde va y cuánto le queda, sin pedir memoria. Cuando cambia,
    decide si la anterior sonó **entera o casi**: hasta el final (le quedaban 3,5 s o menos, contando el salto de silencios), o más del
    90 % y al menos 30 s. Una saltada a la mitad no cuenta. Los videos no cuentan.
  - Las últimas 10, la más reciente primero, sin la misma dos veces (si vuelve a sonar, queda la última vez).
  - Se guarda en `rocola_acaba_de_sonar.txt` (en los datos): la hora y la ruta o el id de Spotify, 10 renglones, con `EscribeSeguro`,
    y solo cuando cambia.
  - El atajo va a la derecha de «Lo más pedido hoy» (y de «Para esta hora» de F27 si está). Sus tarjetas dicen «hace N min» donde va
    la duración (g1630). Pedir una cobra su crédito por el mismo camino de cualquier tarjeta del buscador.
  - Las de Spotify salen si Spotify está encendido; si no está disponible, apagadas como las demás tarjetas de Spotify. Con «Ocultar
    las canciones explícitas», las explícitas tampoco salen.
- `RocolaOs/RocolaOs.YaEnCola.cs` (F32, opción A):
  - Al pedir una que ya espera en la cola (no la última: para esa sigue «Esa ya va seguida» de XP), **no se cobra** y sale el aviso
    ámbar «Esa ya está en la cola» / «Lugar N · suena en unos M min · VERDE otra vez: pedirla de nuevo». El lugar es el de la lista
    de la cola; los minutos, lo que le falta a la que suena más lo que duran las de delante.
  - Si en 3 s se aprieta VERDE otra vez sobre la misma canción, se pide y se cobra una vez, como siempre.
  - El freno está en `AddItem` (g1631), antes de `queue.Add` y de `credits--`: vale para la lista del disco, la pared y el buscador.
    Una de Spotify y tu MP3 de la misma grabación cuentan como la misma (las reglas de `RocolaOs.SpotifyRepetida.cs`).
  - Sin créditos sale «Inserta una moneda» como hoy (AddItem lo mira antes). Desde el teléfono no cambia nada.
- `RocolaOs/RocolaOs.PortadaPaquete.cs` (F33):
  - Cada disco tuyo cuya carpeta no trae portada se busca en el catálogo de la pared que ya está en memoria
    (`RocolaOsPgDescarga.Actual`) por artista y disco, con las claves de `RocolaOs.ParedNombres.cs` (sin acentos, mayúsculas ni
    signos; el artista principal; el disco sin la edición: «Remastered», «Deluxe», «25th Anniversary»…).
  - Solo si coinciden los dos y sin duda: si dos o más del catálogo coinciden con portadas distintas, nada (si es la misma imagen,
    esa). Si el paquete no tiene su portada, nada.
  - La portada se saca **una vez** a un archivo en el espacio propio de Rocola OS (`DatosGrandes` «portadas-tuyas», solo si es el
    espacio propio de 4 GB o más), con su índice `rocola_portadas_tuyas.txt` (la carpeta del disco y el MBID, o «-» si se miró y no hay).
  - El orden: la del paquete; si no, la dibujada de F5 (con su clave encendida); si no, la de hoy.
  - Al armar la biblioteca un disco sin portada toma la del índice si ya la hay. Al acabar el armado, y cuando cambia el catálogo o el
    paquete, el latido solo toma la lista de discos sin portada y se la da a **un** hilo de fondo (nice 19, prioridad de disco IDLE).
    El hilo lee el índice, ve cuáles faltan, recorre el catálogo una vez, saca las portadas que falten, escribe el índice, ve qué
    portadas están y le pasa al hilo de la pantalla solo «este disco, esta ruta»; luego se acaba (suelta todo lo que usó). Si no falta
    ninguno (el segundo arranque), no recorre nada. Nada se hace por cuadro, y en el hilo de la pantalla no se toca el disco.
  - Apagada (o al apagarla), los discos vuelven a la dibujada de F5 o a la de hoy, y no se crea ni se apunta nada.
- `RocolaOs/RocolaOs.ZzPantalla55Prueba.cs`: la orden `--prueba-pantalla55`.
- `Pruebas/RocolaOs/pantalla55/`: `prueba.sh` (la batería), `corre.sh` (corre la rocola entera fuera de pantalla), `biblioteca33.py`
  (la biblioteca de discos sin portada con nombres del catálogo), `medida.sh` (los cuadros), `capturas.sh` y `capturas/`.

### Archivos de RocolaOs/ que ya existían (una o dos líneas)

- `RocolaOs.FvCola.cs:417`: la tarjeta de Ctrl+F3 junto a «LA COLA A LA VISTA» de FV1.
- `RocolaOs.SpotifyCatalogoParedes.cs:658` y `:689`: el atajo de F31 junto a los del buscador y lo que hace al elegirlo.
- `RocolaOs.Fv2Nuevo.cs:147` y `:157`: F33 antes que la dibujada de F5, y el aviso de fin de armado.
- `RocolaOs.SpotifyPide.cs:213` y `:220`: el aviso de F32 en lugar de «Esa ya va seguida» cuando lo frenó F32.
- `RocolaOs.TelefonoPedir.cs:357` y `:378`: lo que pide el teléfono pasa por `RocolaOsDesdeTelefono` (F32 no lo toca).

### Los ganchos (Codigo/, registrados en `RocolaOs/GANCHOS.tsv`)

| Gancho | Archivo y línea | Para qué |
|---|---|---|
| g1630 | `Codigo/BuscadorPortadasGpu.cs:121` | F31: «hace N min» en las tarjetas del atajo, donde va la duración |
| g1631 | `Codigo/Form1.Ajustes.cs:366` | F32: el freno en `AddItem`, antes de `queue.Add` (y del cobro) |
| g1632 | `Codigo/Form1.cs:2244` | F32: el aviso en la lista del disco y la pared |
| g1633 | `Codigo/Form1.Biblioteca.cs:2910` | F32: el aviso en el buscador |
| g1634 | `Codigo/SuenaVivoGpu.cs:211` | F32: el aviso se ensancha lo que pida su renglón (solo este aviso) |

F33 no necesitó ganchos: usa g1479 y g1480 de FV2 (por `RocolaOs.Fv2Nuevo.cs`). Quedan libres g1635 a g1649.
`python3 Pruebas/RocolaOs/ganchos.py`: TODO BIEN (avisa que no encuentra la base `2e03c01` porque el clon es superficial).

## Las pruebas

| Prueba | Base `98c2e7f9` | Esta rama |
|---|---|---|
| `--prueba-unica` | 711 bien, 1 mal | 723 bien, 1 mal (el mismo) |
| `--prueba-telefono` | 54 bien, 0 mal | 54 bien, 0 mal |
| `--prueba-teclas` | TODO BIEN (72) | TODO BIEN (72) |
| `--prueba-fv2` | 33 bien, 0 mal | 33 bien, 0 mal |
| `--prueba-fv4` | 44 bien, 0 mal | 44 bien, 0 mal |
| `--prueba-memoria-cuadro` | 35 bien, 0 mal | 35 bien, 0 mal |
| `--prueba-pantalla55` (nueva) | — | TODO BIEN: 61 bien, 0 mal |
| `pantalla55/prueba.sh` (nueva, con `REF=` la base) | — | TODO BIEN: 52 bien, 0 mal |
| `buscador2/prueba.sh` | — | TOTAL: 45 BIEN, 0 MAL (la orden: 183 BIEN, 0 MAL) |
| `buscador2/sugerencias.sh` | — | TOTAL: 32 BIEN, 0 MAL |
| `catalogo/prueba.sh atajos pared` | — | TODO BIEN (22 comprobaciones) |

Las órdenes, con `ROCOLA_OS=1`. Las tres baterías de antes pasan enteras con esta rama (con todo de fábrica, o sea, lo de la 55
apagado), así que no las corrí con la base. El «1 mal» de `--prueba-unica` es «Pantalla › La pared y el disco: todo cabe sin desplazar (771 de 554 px)»
y sale igual en la base: no es de esta rama. Los 12 bien de más son de la tarjeta nueva de Ctrl+F3.

**`--prueba-pantalla55`** comprueba sin pantalla: F31 (qué cuenta como entera o casi, las 10 últimas sin repetidas, el archivo ida y
vuelta, «hace N min»), F32 (que con la clave apagada `AddItem` hace lo mismo que XP; encendida, que la repetida no entra ni cobra, que
el segundo VERDE en 3 s entra y cobra una vez, que pasado el tiempo vuelve a frenar, que la última sigue con «ya va seguida» y que sin
créditos no hace nada) y F33 (el catálogo de prueba: coincide sin acentos ni edición, dos «Grandes Éxitos» con portadas distintas no,
la misma imagen sí, un MBID roto no, y el índice ida y vuelta).

**`pantalla55/prueba.sh`** corre la rocola entera fuera de pantalla, con los datos de las baterías, a 1280x1024 y 1024x768:

- `apagado`: con las tres claves apagadas, créditos y cola iguales a la base, las capturas tan parecidas a la base como la base a sí
  misma (diferencia media nueva-base 0,68 a 1,19 contra base-base 0,37 a 1,32, con el margen de `fv1/mide.py`), nada de la 55 en la bitácora y `rocola_acaba_de_sonar.txt` sin tocar.
- `f31`: el atajo sale y abre la lista; la que sonó entera queda primera en el archivo; apagado, el archivo no cambia; se cobra una.
- `f32`: apagado, la repetida se cobra y entra (créditos 0, cola 3); encendido, no se cobra (créditos 1, cola 2) y sale el aviso; el
  segundo VERDE cobra una vez (créditos 0, cola 3); sin créditos no pasa nada.
- `f32tarde`: VERDE a los 4 s vuelve a frenar (créditos 1); el siguiente dentro de 3 s cobra una sola vez.
- `f33`: con 40 discos sin portada, el índice se hace, quedan las portadas en el espacio propio, la tarjeta de «Ahab - Live Prey» en el
  buscador sale con su portada; apagada no se crea nada; en el segundo arranque no se rehace el índice.

## Capturas

En `capturas/`, con su `LEEME.md`: cada cosa apagada y encendida a 1280x1024 y a 1024x768, y la tarjeta de Ctrl+F3.

## Lo medido

Todo con `taskset -c 0,1` (2 núcleos, como el A4-6300), 1280x1024, la pantalla fuera (llvmpipe), `QUIETO=0` (el cielo, las fiestas,
el clima, el vidrio y la aurora como de fábrica) y `/run` en memoria como en la rocola. `medida.sh` corre cada escena apagada y
encendida con `mr-cuadros` (el tiempo de cada cuadro) y otra vez con `memoria-cuadro` (lo que pide cada cuadro).

### Los cuadros (ms entre cuadro y cuadro)

| Escena | | p50 | p95 | p99 | máx |
|---|---|---|---|---|---|
| F31: abrir el buscador, el atajo y su lista | apagado | 45,6 | 55,9 | 61,2 | 66,5 |
| | encendido | 44,9 | 52,5 | 57,6 | 61,4 |
| F32: pedir dos veces la misma y el aviso | apagado | 50,9 | 78,0 | 106,6 | 132,2 |
| | encendido | 51,5 | 70,7 | 102,2 | 157,4 |
| F33: 8 432 discos sin portada, el índice de fondo trabajando | apagado | 45,7 | 58,6 | 74,1 | 106,7 |
| | encendido | 46,4 | 57,6 | 69,9 | 88,3 |

No bajan: lo que cambia está dentro de lo que cambia de una corrida a otra (la misma escena apagada dio en otras corridas p99 de
65 a 130 ms y máximos de 93 a 256 ms, por la máquina).

### Lo que pide cada cuadro (`memoria-cuadro`)

| Escena | | Lo de la escena | El latido |
|---|---|---|---|
| F31 | apagado | buscador: 626 cuadros, pidieron 24, media 355 B | 33 veces, media 7,0 KB |
| | encendido | buscador: 611 cuadros, pidieron 70, media 324 B | 33 veces, media 7,3 KB |
| F32 | apagado | disco: 438 cuadros, pidieron 112, media 2,5 KB | 33 veces, media 9,2 KB |
| | encendido | disco: 439 cuadros, pidieron 109, media 2,4 KB | 33 veces, media 9,1 KB |
| F33 | apagado | navegando: 1003 cuadros, pidieron 116, media 5,0 KB | 63 veces, media 20,0 KB |
| | encendido | navegando: 1010 cuadros, pidieron 120, media 5,5 KB | 63 veces, media 20,3 KB |

En F31 encendido hay más cuadros que piden algo (70 contra 24) porque se ve otra cosa: la lista del atajo con sus portadas
cargándose, en lugar del buscador vacío; la media por cuadro es menor. El «hace N min» de cada tarjeta no pide memoria (los textos se
hacen una vez y se guardan).

### F33: el índice con 8 432 discos y el catálogo completo

Una vez, de fondo, en 2 núcleos: **19,2 a 20,2 s** (2,9 a 3,9 s recorriendo el catálogo; lo demás sacando y comparando portadas),
**59,7 MB pedidos en el hilo** (y soltados al acabar). De los 8 412 discos sin portada: 5 125 con la suya (5 102 sacadas), 5 con duda,
773 que el paquete no trae, 17 discos que el catálogo no tiene y 2 492 artistas que no tiene. Las portadas ocupan unos 130 MB en el
espacio propio. En el segundo arranque no se rehace (ya está todo en el índice).

La memoria de todo el programa (RSS, una corrida de cada una): mientras trabaja, hasta **545 MB contra 461 MB** apagada; 40 a 75 s
después, **465 MB contra 421 MB**. Lo que queda de más no lo guarda F33 (el hilo suelta todo): es basura que espera la siguiente
limpieza grande, que con la limpieza de servidor y SustainedLowLatency (`RocolaOs.GcBaja.cs`) se deja para después.

**El tirón que encontré y arreglé** (commit «F33: lo pesado de las portadas del paquete, todo de fondo»): en la primera medida, F33
encendida tenía p99 de 169 ms y un máximo de 573 ms. Eran dos cosas:

1. El latido de F33 armaba la lista de discos que faltan, leía el índice y miraba miles de archivos en el hilo de la pantalla (1,4 MB
   en un latido). Ahora todo eso lo hace el hilo de fondo; a la pantalla solo le llega «este disco, esta ruta».
2. El latido de la pared escribe su estado en `/run` cada 2 s. En la prueba `/run` caía en el disco y ese archivo esperaba detrás de
   lo que F33 escribía. En la rocola `/run` es memoria (tmpfs), así que ahí no pasa; `corre.sh` ahora lo pone en memoria también
   (`RUN_EN_DISCO=1` para medirlo como antes).

Probé también una pausa de 12 ms entre portada y portada: no hacía falta y el índice tardaba 347 s en lugar de 20, así que la quité.
El hilo se queda con la prioridad de disco más baja (ioprio IDLE), que no cuesta nada.

## Cómo repetirlo

```
cd sistema/rocola/Xp
dotnet build RocolaXp.csproj -c Release
for p in unica telefono teclas fv2 fv4 memoria-cuadro pantalla55; do ROCOLA_OS=1 ROCOLA_DATOS=$(mktemp -d) dotnet bin/Release/net10.0/rocola-xp.dll --prueba-$p; done
DATOS0=... CATALOGO=... REF=<la base compilada> W=/tmp/p55 bash Pruebas/RocolaOs/pantalla55/prueba.sh bin/Release/net10.0
DATOS0=... CATALOGO=... B33=<biblioteca de biblioteca33.py> bash Pruebas/RocolaOs/pantalla55/medida.sh bin/Release/net10.0
DATOS0=... CATALOGO=... bash Pruebas/RocolaOs/pantalla55/capturas.sh bin/Release/net10.0
```

`DATOS0`: `musica/` con los seis tonos de 20 s y `rocola_teclas.txt`. `CATALOGO`: `rocola_catalogo.tsv.gz`, `rocola_catalogo.txt` y
`pack/` con las 25 partes del paquete de portadas y sus `.ok` (los de las releases del repositorio). La biblioteca grande:
`python3 biblioteca33.py CATALOGO/rocola_catalogo.tsv.gz UNA.mp3 DESTINO 8432` (55 % con el nombre tal cual del catálogo, 10 % con
la edición, 5 % sin acentos y en mayúsculas, 30 % inventados; una canción por disco, enlazada).

## Lo que no hice y por qué

- **F33 sin el catálogo de la pared no hace nada.** El catálogo solo se carga con la llave de Spotify puesta (`rocola_spotify_api.txt`,
  `spotify=1`) y la función de la pared encendida. Sin él, F33 espera; no se baja nada por su cuenta.
- **F33 no busca portadas por internet** (lo pide la decisión: solo el paquete).
- **Nada probado en el A4.** Tampoco con su disco: aquí el disco es rápido y el planificador es mq-deadline (no mira la prioridad IDLE). Los cuadros se midieron con 2 núcleos de esta máquina (`taskset -c 0,1`) y con la pantalla fuera
  (llvmpipe), no en la tarjeta de video del bar.
- **Al juntar con las otras ramas de la 55** (miré las que estaban en GitHub el 15-12-2026 por la tarde):
  - `claude/55-telefono` (`772107f`) no toca ninguno de los archivos que cambié: no choca. Mis dos renglones de
    `RocolaOs.TelefonoPedir.cs` (357 y 378) quedan solos.
  - `claude/55-nostalgia` (`7c831c4`) sí choca en tres sitios, y en los tres hay que dejar las dos cosas:
    - `Codigo/BuscadorPortadasGpu.cs:121`, la misma línea de `DuracionResultado` (mi g1630 y su g1743). Juntas quedaría
      `return RocolaOsAcabaHace(it) ?? ((it != null && it.TrackRef != null) ? (RocolaOsNostDuracion(it.TrackRef.Path) ?? DurText(it.TrackRef.Path)) : "");`
      con un solo comentario `// ROCOLA OS g1630, g1743: (XP) <la original> — ...` (o como diga `ganchos.py` para dos ganchos en una línea).
    - `RocolaOs.SpotifyCatalogoParedes.cs:658` y `:689`: las dos ramas agregan un renglón justo después de los de «Para esta hora».
      Se quedan los dos (el orden da igual: cada uno mira solo su tipo de atajo).
    - El final de `RocolaOs/GANCHOS.tsv`: cada rama agrega los suyos; quedan los dos bloques.

## Decisiones que se pueden cambiar

1. **F31, qué cuenta como entera:** le quedaban 3,5 s o menos, o más del 90 % y al menos 30 s (`FinSeg`, `CasiParte` y `CasiMinSeg` en
   `RocolaOs.AcabaDeSonar.cs`).
2. **F31, cuántas:** 10 (`Cuantas`).
3. **F32, el tiempo para el segundo VERDE:** 3 s (`YaEnColaOtraVezMs` en `RocolaOs.YaEnCola.cs`).
4. **F32 desde el teléfono:** no cambia nada (el teléfono ya enseña la cola). Si se quiere el mismo freno ahí, es quitar
   `RocolaOsDesdeTelefono` de los dos renglones de `RocolaOs.TelefonoPedir.cs`.
5. **F33, la duda:** dos discos del catálogo con el mismo artista y nombre y portadas distintas → nada. Se puede elegir la del disco
   más conocido, pero puede salir la equivocada.
