# INFORME del encargo FV4: F8, F9, F21, F22 y F27 (14-12-2026)

Rama `claude/55-fv4`, sacada de `bd71326d` (`claude/modest-carson-fa2v2n`). Lo que piden las entradas de AGENTS.md: F8 y F9 (9-12-2026),
F21, F22 y F27 (10-12-2026).

**En corto.** Las cinco cosas están hechas y probadas, más lo que se guarda para F21 y F27. Cada una tiene su clave en
`rocola_os.txt`, apagada de fábrica, y su interruptor en Ctrl+F3. Con las seis claves apagadas, la rocola sale igual que la base.
Lo único nuevo que se ve son dos tarjetas de interruptores en Ctrl+F3. Usé dos ganchos, g1510 y g1511, y `ganchos.py` dice TODO BIEN.
Ninguna prueba de antes empeoró. La prueba nueva `--prueba-fv4` da 44 bien, 0 mal. Los cuadros no bajan (ver «Lo medido»).

## Cómo se compiló

- .NET 10.0.116, instalado del apt de Ubuntu 24.04. La descarga de Microsoft (builds.dotnet.microsoft.com y dot.net) está cerrada en
  esta máquina.
- `cd sistema/rocola/Xp && dotnet build RocolaXp.csproj -c Release -o /tmp/fv4-bin`: 0 errores, los 10 avisos de siempre. La base
  `bd71326d` se compiló en otra carpeta (`/tmp/base-bin`) con la misma orden: 0 errores, 10 avisos.
- Para las capturas fuera de pantalla hizo falta `libegl1` y `libgles2` del apt.

## Las claves (todas en `rocola_os.txt`, todas 0 de fábrica)

| Clave | Qué hace | Su interruptor en Ctrl+F3 |
|---|---|---|
| `ajustes_buscar` | F8: la caja «Buscar un ajuste» | Equipo › Hora y reinicio › ESTA VENTANA |
| `ajustes_vistazo` | F9: Ctrl+F3 abre en «De un vistazo» | Equipo › Hora y reinicio › ESTA VENTANA |
| `pedidas_guardar` | guarda lo que se pide junto, la hora y el día (`rocola_pedidas.txt`) | Pantalla › La pared y el disco › LO QUE SE PIDE AQUÍ |
| `pedidas_juntas` | F21: «Quienes pidieron esta también pidieron…» | Pantalla › La pared y el disco › LO QUE SE PIDE AQUÍ |
| `pedidas_semana_marca` | F22: «N× esta semana» en la lista del disco y en las tarjetas del buscador | Pantalla › La pared y el disco › LO QUE SE PIDE AQUÍ |
| `pedidas_para_hora` | F27: el atajo «Para esta hora» del buscador | Pantalla › La pared y el disco › LO QUE SE PIDE AQUÍ |

Las claves cuelgan de dos funciones nuevas de Rocola OS, `ajustes_ayudas` y `pedidas_bar`. Las dos están encendidas de fábrica
(como las demás funciones); con sus claves en 0 no hacen nada que se vea. Lo pedido también se guarda si F21 o F27 están encendidas,
porque sin datos no pueden salir.

## Lo que hice (archivo y línea, en `sistema/rocola/Xp/`)

### Archivos nuevos

- `RocolaOs/RocolaOs.Fv4.cs`: las dos funciones y sus seis claves (líneas 28-56), lo que vale cada clave (59-68) y las dos tarjetas de
  interruptores de Ctrl+F3 (73-89).
- `RocolaOs/RocolaOs.UnicaBusca.cs` (F8): la caja de búsqueda arriba a la derecha (`PonCaja`, 35), el índice de todos los mandos de
  todas las páginas con su sección, su pestaña y su hoja (`ArmaIndice`, 149; `Indexa`, 177), la búsqueda por palabras sin acentos y sin
  la letra c (`Busca`, 224; `UnicaNormaliza`, 273) y el salto al mando elegido (`VaAResultado`, 96). Las teclas: se escribe con las
  letras, flechas para elegir, Entrar lleva y Esc borra.
- `RocolaOs/RocolaOs.UnicaVistazo.cs` (F9): la página «De un vistazo» con su botón en el riel (`PonBotonVistazo`, 30), abrir ahí
  (`EligeAlAbrir`, 65), sus renglones (`TarjetasVistazo`, 120): sonido, Spotify, disco de la música, espacio de Rocola OS, memoria
  (`UnicaVistazoMemoria`, 141), versión y canciones por medir (`UnicaVistazoMedir`, 176). Se pone al día cada segundo.
- `RocolaOs/RocolaOs.Pedidas.cs` (lo que se guarda): el registro en memoria con tope (`Apunta`, 47; `Recorta`, 69), el archivo
  (`Texto`, 92; `Carga`, 106), las que se piden junto (`Juntas`, 144) y las de esta hora (`ParaHora`, 178). En `Form1`: apuntar la
  pedida ya cobrada (`RocolaOsPedidaApunta`, 234), el latido de 1 s que guarda en segundo plano (`RocolaOsPedidasLatido`, 249) y el
  guardado (`RocolaOsPedidasGuarda`, 263).
- `RocolaOs/RocolaOs.PedidasVista.cs`: F21 (`RocolaOsJuntasAlPedir`, 73; `RocolaOsJuntasModelo`, 80; 20 s en el panel, 111-126),
  F22 (las cuentas de `rocola_semana.txt` y `rocola_semana_spotify.txt`, `RocolaOsSemanaMarcaLatido`, 161; los textos ya armados,
  144-160; la pastilla en la lista del disco, `RocolaOsSemanaMarca`, 239) y F27 (el atajo, `RocolaOsParaHoraAtajo`, 282; la lista,
  `RocolaOsParaHoraLista`, 311; el título, 308).
- `RocolaOs/RocolaOs.ZzFv4Prueba.cs`: la orden `--prueba-fv4`.
- `Pruebas/RocolaOs/fv4/`: este informe, `capturas/` (32 PNG y su `LEEME.md`) y los guiones para repetir todo (ver «Cómo repetirlo»).

### Archivos de RocolaOs/ que ya existían (cambios de una o dos líneas)

- `RocolaOs.UnicaVentana.cs` (100-424): la ventana única deja sitio para la caja de F8 y para la página especial de F9 (un renglón
  por cada sitio donde se arma el título, el riel, las teclas y el latido).
- `RocolaOs.UnicaEquipo.cs:444` y `RocolaOs.UnicaPantalla.cs:80`: las dos tarjetas de interruptores.
- `RocolaOs.BuscadorSugerencias.cs:135` y `RocolaOs.BuscadorSugerenciasPinta.cs:40,53`: F21 pone su panel encima del de siempre
  mientras vale.
- `RocolaOs.BuscadorCartasFirma.cs:177,187,251`: las tarjetas del buscador saben sus veces de la semana (F22), para volver a
  pintarse cuando cambian.
- `RocolaOs.BuscadorLetraGrande.cs:128-186`: la marca de F22 en las tarjetas, con la larga «N× ESTA SEMANA», la corta
  «N× SEMANA» o ninguna, según lo que quepa (`RocolaOsSemanaCabe`).
- `RocolaOs.SpotifyCatalogoParedes.cs:657,687`: el atajo «Para esta hora» en la fila de atajos del buscador (F27).

### Los ganchos (Codigo/, registrados en `RocolaOs/GANCHOS.tsv`)

| Gancho | Línea | Para qué |
|---|---|---|
| g1510 | `Codigo/Form1.Ajustes.cs:381` (`AddItem`) | Después de `credits--`, apunta la pedida ya cobrada. No toca los créditos; nunca truena (todo va en try/catch); con las claves apagadas no hace nada. |
| g1511 | `Codigo/Form1.Vistas.cs:2213` (la fila de la lista del disco) | La pastilla de F22, a la izquierda de las de la cola y SONANDO. Con la clave apagada da 0 y no dibuja nada. |

`python3 Pruebas/RocolaOs/ganchos.py`: «91 archivos comparados con 2e03c01 (43 con ganchos)», TODO BIEN. Rocola/ no se tocó.

### Lo que se guarda para F21 y F27 (`rocola_pedidas.txt`)

- Un renglón `c|n|clave` por canción (la ruta del MP3 o `spotify:track:…`) y uno `p|yyyyMMddHHmm|tanda|n` por pedida. Nada más:
  ni nombres, ni teléfonos, ni montos.
- Una tanda junta las pedidas seguidas con menos de 10 min entre ellas, o con menos de 60 min si quedaban créditos de la moneda anterior.
- Tope de 4000 pedidas. Las locales duran 56 días (8 semanas, lo que usa F27) y las de Spotify 7.
- Se escribe en segundo plano desde el latido (1 s), solo si cambió, y al cerrar.
- No apunta videos ni pedidas con el reloj sin poner (`RocolaOsRelojCreible`).

### Cómo se cobra en F21 y F27

Elegir una sugerencia de F21 o una canción de F27 pasa por el mismo camino que cualquier pedida del buscador: `AddItem` cobra 1
crédito y, sin créditos, pide la moneda. En la captura de F21 los créditos van de 4 a 3 con una sola pedida. Nada suena sin créditos y
nada se cobra dos veces.

## Las pruebas

Todas con el programa final, contra la base compilada de `bd71326d`, con los datos de partida que pide el encargo (los seis tonos de
20 s y `rocola_teclas.txt`).

| Prueba | Base | FV4 |
|---|---|---|
| `--prueba-unica` | TODO BIEN: 544 bien, 0 mal, 1 aviso | TODO BIEN: 568 bien, 0 mal, 1 aviso |
| `--prueba-telefono` | 54 bien, 0 mal | 54 bien, 0 mal (salida idéntica) |
| `--prueba-teclas` | TODO BIEN (70) | TODO BIEN (70) (idéntica salvo el número de proceso de la carpeta temporal) |
| `--prueba-cielo-huella` | 3 huellas | las mismas 3 sha256 |
| `--prueba-memoria-cuadro` | 35 bien, 0 mal | 35 bien, 0 mal |
| `buscador2/prueba.sh` | 45 BIEN, 0 MAL | 45 BIEN, 0 MAL |
| `sugerencias.sh` | 32 BIEN, 0 MAL | 32 BIEN, 0 MAL |
| `--prueba-fv4` (nueva) | — | TODO BIEN: 44 bien, 0 mal |

- Las 24 de más en `--prueba-unica` son las seis claves nuevas (declaradas, de fábrica 0, PONER y LEER) y que las dos páginas con las
  tarjetas nuevas siguen cabiendo sin desplazar (Pantalla › La pared y el disco: 498 de 554 px; Equipo › Hora y reinicio: 355 de 554 px).
  El aviso es el mismo en las dos (`rocola_config.txt` no se puede armar sin XP).
- `buscador2/prueba.sh` y `sugerencias.sh` no leen `REF=` ni `BASE=`: comparan el motor nuevo contra XP dentro del mismo programa.
  Por eso corrí cada batería con los dos programas y comparé los resultados.

**`--prueba-fv4`** (`dotnet rocola-xp.dll --prueba-fv4`) comprueba, sin pantalla:

- De fábrica: las seis claves en 0, y pedir una canción no apunta nada.
- F8: el índice; «nohe» y «noche» encuentran lo mismo; «zzqxw», nada; cada resultado de seis búsquedas lleva a la página de su mando.
- F9: abre en «De un vistazo» solo encendida, con su botón y la caja de F8; apagadas otra vez, ni caja ni botón.
- Lo guardado: las tandas de 10 y 60 min; el archivo solo tiene rutas, ids de Spotify y números; leído de vuelta da lo mismo; a los 8
  días se va Spotify y a los 57 lo local; el tope de 4000; un archivo raro no truena.
- F21: con datos salen 3; sin las que ya están en la cola; con una sola tanda o una canción nunca pedida, nada.
- F27: viernes 23:00 sale; fuera de la hora o con menos de 6 que sirvan, nada; el título por día.
- F22: apagada da 0; 2 veces no sale, 3 sí; los textos larga y corta.
- La memoria: 100 000 vueltas de lo que se mira al dibujar piden 0 bytes.

## Capturas y contraste

Las 32 capturas y lo que es cada una están en `capturas/LEEME.md`. El contraste se midió con `contraste.py` sobre las capturas
originales (las del repo van en 256 colores):

| Texto | Contraste |
|---|---|
| F22, pastilla en la lista (renglón elegido / los otros) | 8,56:1 / 12,97:1 |
| F22, marca en las tarjetas | 11,8:1 |
| F9, el renglón ámbar / los renglones / la línea bajo el título | 10,59:1 / 8,10:1 / 6,43:1 |
| F8, sección y hoja de cada resultado (gris) / la línea bajo el título / «Y 16 más» | 5,93:1 / 13,88:1 / 10,65:1 |
| F27, el botón | 10,34:1 |
| F21, el encabezado (el estilo de las sugerencias de siempre) | 5,50:1 |

Nada tapa lo que el cliente elige: F21 usa el panel de sugerencias que ya existe, F22 solo sale si deja sitio al nombre, F27 es un
botón más en la fila de atajos, y F8 y F9 están dentro de Ctrl+F3.

## Lo medido

Con `medida.sh`, a 1280x1024, el cielo, las fiestas y lo demás como vienen de fábrica, 34 s por corrida y una rocola a la vez en
los núcleos 0 y 1 (`taskset -c 0,1`). Se cuenta el intervalo entre cuadros (mr-cuadros) desde que se ve lo medido hasta el segundo 32.

Esta máquina no tiene tarjeta de video: dibuja llvmpipe (Mesa por software). Por eso todo va a unos 20 cuadros por segundo y todos
los intervalos pasan de 33,4 ms, también en la base. Los números sirven para comparar, no son los del bar. La base se corrió dos
veces por escena (con su clave escrita y sin ella, que para la base es lo mismo). Lo que cambia entre esas dos corridas es el ruido:
p50 ±1 ms, p95 ±2 ms, p99 y máximo hasta ±12 ms.

Intervalo entre cuadros en ms (p50 / p95 / p99 / máximo):

| Escena | Base, corrida 1 | Base, corrida 2 | FV4 apagado | FV4 encendido |
|---|---|---|---|---|
| F9: Ctrl+F3 al abrir | 50,6 / 57,1 / 59,9 / 71,6 | 51,3 / 59,0 / 63,9 / 66,4 | 52,0 / 61,8 / 68,0 / 74,4 | 50,1 / 58,9 / 64,5 / 68,1 |
| F8: «noche» buscado | 51,2 / 59,1 / 61,8 / 67,7 | 50,4 / 60,0 / 64,6 / 71,0 | 50,0 / 58,2 / 64,4 / 68,8 | 49,9 / 58,2 / 62,7 / 71,4 |
| F22: lista del disco «Larga» | 49,5 / 56,1 / 59,8 / 68,5 | 48,7 / 55,7 / 59,2 / 61,0 | 47,3 / 54,7 / 58,1 / 62,3 | 46,5 / 53,8 / 59,4 / 62,1 |
| F22: tarjetas del buscador | 45,8 / 52,6 / 56,8 / 59,7 | 45,9 / 52,5 / 55,9 / 57,2 | 44,6 / 51,8 / 55,8 / 70,8 | 45,6 / 53,0 / 55,3 / 60,7 |
| F21: después de pedir | 46,7 / 57,0 / 75,5 / 84,6 | 47,6 / 57,2 / 63,9 / 75,1 | 45,9 / 55,3 / 61,9 / 79,9 | 46,6 / 55,2 / 65,2 / 89,6 |
| F27: «Para esta hora» | 53,0 / 62,7 / 66,2 / 68,6 | 52,7 / 63,5 / 68,2 / 76,1 | 47,3 / 55,8 / 60,2 / 63,3 | 44,6 / 51,3 / 56,2 / 61,3 |

Encendido queda dentro de lo que varía la base de una corrida a otra en las seis escenas: **no baja los cuadros**. El máximo de 89,6 ms
de F21 encendido es un solo cuadro; la base llegó a 84,6 ms en la misma escena. (La primera corrida de la base en F21 se repitió: la
primera vez la máquina venía de reiniciarse y dio pausas de hasta 250 ms en el arranque.)

La memoria por cuadro (memoria-cuadro, en otra corrida de 34 s con `ROCOLA_OS=1`; las dos funciones se enganchan al mismo sitio y no
pueden ir juntas). Media de lo que piden los cuadros de la escena donde sale cada cosa, FV4 apagado → encendido:

| Escena | Cuadros que pidieron memoria | Media por cuadro |
|---|---|---|
| F9, Ctrl+F3 («navegando») | 657 de 749 → 651 de 746 | 4,8 KB → 6,1 KB |
| F8, Ctrl+F3 («navegando») | 650 de 742 → 647 de 732 | 4,8 KB → 4,3 KB |
| F22, lista del disco («disco») | 5 de 493 → 5 de 493 | 123 B → 128 B |
| F22, tarjetas («buscador») | 30 de 658 → 26 de 657 | 498 B → 475 B |
| F21, buscador | 77 de 630 → 82 de 628 | 3,9 KB → 4,0 KB |
| F27, buscador | 64 de 627 → 68 de 641 | 260 B → 329 B |

- En la pantalla del cliente (el disco y el buscador) lo encendido pide lo mismo que lo apagado, y lo mismo que la base (disco: 5 de 454,
  133 B; buscador: 25 de 551, 584 B).
- Ctrl+F3 ya pide memoria en casi todos sus cuadros en la base (542 de 611, 5,7 KB de media en «Sonido»). «De un vistazo» (F9) pide
  algo más: 6,1 KB de media. No es el dibujo: sus renglones se ponen al día cada 0,5 s, como la tarjeta ESTADO de Equipo, y la memoria
  del equipo se lee de `/proc` cada 2 s. Solo pasa con Ctrl+F3 abierto.
- Lo que se mira al dibujar F22 (`RocolaOsSemanaVeces`, los textos y los anchos ya guardados) pide 0 bytes en 100 000 vueltas
  (`--prueba-fv4`). `--prueba-memoria-cuadro` da 35 bien, 0 mal, igual que la base.

## Cómo repetirlo

```
cd sistema/rocola/Xp
dotnet build RocolaXp.csproj -c Release -o /tmp/fv4-bin
dotnet /tmp/fv4-bin/rocola-xp.dll --prueba-fv4
DATOS0=<datos de partida> W=/tmp/fv4-trabajo bash Pruebas/RocolaOs/fv4/capturas.sh /tmp/fv4-bin    # CUANTIZA=1 las reduce a 256 colores
DATOS0=<datos de partida> W=/tmp/fv4-trabajo bash Pruebas/RocolaOs/fv4/medida.sh /tmp/fv4-bin      # y lo mismo con la base
python3 Pruebas/RocolaOs/fv4/contraste.py CAPTURA X0 Y0 X1 Y1
```

`corre.sh` corre una rocola fuera de pantalla con los datos inventados (`pedidas.py` arma `rocola_pedidas.txt`); `estad.py` saca los
percentiles del archivo de mr-cuadros.

## Lo que no hice y por qué

- **F21 no sale al pedir desde la lista del disco.** Ahí no hay un panel donde ponerla sin tapar la lista. Sale en el buscador, en el
  panel de sugerencias, y solo con «Sugerencias al buscar» encendida (el interruptor lo dice).
- **F22 en la lista del disco a 1280x1024 a veces no sale.** Junto a una pastilla de género («Regional»), la letra grande no deja sitio
  sin tapar el nombre, y entonces el renglón queda igual que en la base. Ver la pregunta 3.
- **No cambié las pruebas viejas que buscan «spotify» en los datos.** Con `pedidas_guardar` encendida, `rocola_pedidas.txt` guarda ids
  de Spotify, como pide el encargo. Ver la pregunta 1.
- **No junté los parches de los bloques 1 a 7 que se hicieron aparte el 14-12.** Son otro encargo y todavía no se han compilado.
- No lancé ningún flujo de GitHub Actions.
- **No junté la rama con `claude/modest-carson-fa2v2n`.** Sale de `bd71326d`, como pide el encargo, y `modest-carson` ya va 19 commits
  adelante (FV1, TEC, TEB, EXT, SP). Lo probé con `git merge-tree`: solo choca en las últimas líneas de `RocolaOs/GANCHOS.tsv`, porque
  las dos agregan ganchos al final (FV1 usa g1450-g1454 y FV4 g1510-g1511, ninguno en las mismas líneas). Al juntarlas se quedan los
  renglones de las dos.

## Preguntas para el dueño

1. Con `pedidas_guardar` encendida, `rocola_pedidas.txt` lleva `spotify:track:…`. Las pruebas que dicen «nada de Spotify en los datos»
   (`spotify-xp/prueba.sh:278`, `catalogo/prueba.sh:279` y `:459`) lo marcarían si corren con esa clave encendida. ¿Las dejo saltarse
   `rocola_pedidas.txt`, o prefieres que las pedidas de Spotify no se guarden?
2. F8: como la C es la moneda, la búsqueda no cuenta las «c». ¿Te parece bien, o prefieres otra tecla para escribirla?
3. F22: ¿desde 3 veces está bien? Y en la lista del disco, cuando no cabe junto al nombre, ¿la pongo en el hueco de la izquierda, bajo el
   nombre del disco, en lugar de no ponerla?
4. F21: ¿20 segundos en el panel y «2 tandas distintas» para contar como «se piden junto» te parecen bien?
5. F27: ¿el botón junto a «Lo más pedido hoy» está bien? ¿Y 12 pedidas con 6 canciones distintas (a esta hora ±1, las últimas 8
   semanas) antes de dejar de usar las de la semana?
6. Tandas: ¿10 min seguidas, o 60 min si quedaban créditos?
7. F9: la página está arriba de «Sonido» en el riel. ¿Ahí, o en otro sitio?
8. El primer latido de `pedidas_bar` tarda unos 34 ms (lee `rocola_pedidas.txt` y las semanas). La bitácora lo apunta como «latido
   lento». ¿Lo paso a un hilo aparte?
