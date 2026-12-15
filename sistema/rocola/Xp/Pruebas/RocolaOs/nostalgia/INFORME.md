# NOSTALGIA (la 55): el año de cada canción, «Un día como hoy» (F28), atajos por década (F29) y el año en la ficha (F30)

Rama `claude/55-nostalgia`. **Base: `claude/modest-carson-fa2v2n` en `7377c27`**: cuando empecé (15-12-2026, 04:55 UTC) `claude/55-pantalla`
no existía en GitHub, así que no traigo F31. Todo va con su clave en `rocola_os.txt`, **apagada de fábrica**, en la función «nostalgia».

## Lo que hice

### 0. El año de cada canción (`RocolaOs/RocolaOs.NostalgiaAnios.cs`, nuevo)
- Un hilo de fondo (`RocolaOs.Hilo`, nice 19, como el de las letras) lee las etiquetas ID3v2.3 y v2.4 de cada MP3 de la biblioteca: el año de
  `TYER` o `TDRC` (si no hay, `TDOR`/`TORY`) y la fecha completa de `TDOR`, o de `TDRC` si la trae entera, o de `TYER` + `TDAT` (v2.3).
  Se lee una vez por archivo y otra si cambia (tamaño y fecha del archivo, como `RocolaOsSelloArchivo`). Lee solo la cabecera ID3 (con
  «unsynchronisation» y UTF-16/UTF-8).
- La tabla propia `rocola_anios.txt` (`ruta TAB tamaño TAB fecha TAB dato`) y, en memoria, un `Dictionary<string,int>` con el dato empacado
  en un `int` (`Empaca`: año, año-mes-día de la fecha exacta). Tope `MaxCanciones` = 150 000 (las de más no se miran y se apunta una vez).
  **Memoria: 118 000 canciones = 7,5 MB** (lo mide `--prueba-nostalgia`; tope que puse en la prueba: 10 MB).
- Solo corre si alguna de las tres claves está encendida (apagadas, ni hilo ni archivo: lo comprueba `prueba.sh apagado`).
- El año de un disco (`RocolaOs.Nostalgia.cs`, `Moda`, línea 68): el que más se repite entre sus canciones; **si hay empate, sin año**. Su
  fecha exacta: la que más se repite entre sus canciones con fecha, y solo si es del mismo año que el disco.
- Spotify: lo pedido de Spotify no trae disco ni año en la biblioteca, así que no inventé nada. Para la ficha (F30) de un disco del catálogo
  de la pared uso el año que ya trae el catálogo (`RocolaOs.ParedGenerosCatalogo.cs:106`, `AnioCatalogo`: lo lee del renglón del catálogo,
  cero bytes más por disco).

### 1. F28 «Un día como hoy» (`RocolaOs.Nostalgia.cs:252-350`, clave `nostalgia_dia_como_hoy`)
- Un aviso más en la lista de la atracción (`RocolaOs.CieloEnchufes.cs:409`, `RocolaOsMensajesEscaparate`), con el rótulo chico «UN DÍA COMO
  HOY» arriba y dos renglones: «Hace 40 años salió «Disco Uno»» y «de Los Ejemplos», como la maqueta.
- Solo aniversarios redondos (10, 20, 25, 30, 40, 50, 60, 70, 75…: múltiplos de 10 o de 25) de la **fecha exacta** de un disco de la
  biblioteca. Solo con el año: no sale. Hoy sin ninguno: no sale. Un disco del 29 de febrero solo cumple el 29 de febrero.
- Si hay varios hoy: el más pedido de la semana, luego el aniversario más grande, luego el nombre.

### 2. F29 atajos por década (`RocolaOs.Nostalgia.cs:353-425`, clave `nostalgia_decadas`)
- «Éxitos de los 70», «de los 80» y «de los 90» en la fila de atajos del buscador, después de «Lo más pedido hoy» (y de «Para esta hora» si
  está). Se agregan en `RocolaOs.SpotifyCatalogoParedes.cs:667` y se atienden en `:698`. Una década sin canciones no pone su atajo.
- Al tocarlo: las canciones de esa década (por el año de la canción), primero las pedidas esta semana (`rocola_semana.txt`), luego lo más
  sonado de XP, luego el resto en el orden de la biblioteca; hasta `AtajoResultadosMax`. Se piden con su crédito como siempre (es la lista
  de atajos de XP). En cada tarjeta, el año va donde iba la duración (gancho g1743), como la maqueta.
- Caben a 1280x1024 y a 1024x768 con «Lo más pedido hoy» (captura `*-f29-con-lo-mas-pedido-hoy-encendido`).

### 3. F30 el año en la ficha, forma B (`RocolaOs.Nostalgia.cs:427-505`, clave `nostalgia_ficha_anio`)
- En la pastilla del disco de la pared, un renglón chico con el año encima de «N canciones · M min». Sin año, la pastilla de XP.
- Va en el camino de la GPU (`Codigo/PantallaVivaGpu.cs`, ganchos g1744-g1746). `DibujaFoco` de `Codigo/D3D9Star.cs` no necesitó gancho:
  pega la pastilla por abajo con el alto del mapa, así que crece hacia arriba sola.

## Los ganchos (g1740-g1746; `ganchos.py`: TODO BIEN)

| Gancho | Dónde | Para qué |
|---|---|---|
| g1740 | `Codigo/AtraccionGpu.cs:923` | el alto de los renglones de los avisos (más alto si hay uno de F28) |
| g1741 | `Codigo/AtraccionGpu.cs:935` | pintar el aviso de F28 (rótulo y dos renglones) |
| g1742 | `Codigo/AtraccionGpu.cs:502` | el brillo y la posición del aviso cuando es de F28 |
| g1743 | `Codigo/BuscadorPortadasGpu.cs:121` | el año en lugar de la duración en la lista de una década |
| g1744 | `Codigo/PantallaVivaGpu.cs:109` | rehacer la pastilla si cambia su año |
| g1745 | `Codigo/PantallaVivaGpu.cs:129` | el alto de la pastilla con año |
| g1746 | `Codigo/PantallaVivaGpu.cs:136` | pintar la pastilla con año |

Con las claves apagadas cada gancho hace lo mismo que XP. Fuera de `Codigo/` toqué tres archivos de Rocola OS (una línea o unas pocas cada
uno): `RocolaOs.CieloEnchufes.cs:409`, `RocolaOs.SpotifyCatalogoParedes.cs:667,698` y `RocolaOs.ParedGenerosCatalogo.cs:106-120`.

## Las pruebas (programa final contra la base compilada de `7377c27`, con los datos de `datos.sh`)

| Prueba | Base | Nostalgia |
|---|---|---|
| `--prueba-unica` | 711 bien, 1 mal, 1 aviso | 711 bien, 1 mal, 1 aviso (salida idéntica) |
| `--prueba-cielo-huella` | 3 huellas | las mismas 3 sha256 (también con las tres claves encendidas y en NativeAOT) |
| `--prueba-memoria-cuadro` | 35 bien, 0 mal | 35 bien, 0 mal |
| `--prueba-teclas` | TODO BIEN (72) | TODO BIEN (72) |
| `atraccion-semana/prueba.sh` | TODO BIEN (36) | TODO BIEN (36) (no toqué su archivo) |
| `buscador2/prueba.sh` | 228 BIEN, 0 MAL | 228 BIEN, 0 MAL |
| `buscador2/sugerencias.sh` | 32 BIEN, 0 MAL | 32 BIEN, 0 MAL |
| `--prueba-nostalgia` (nueva) | — | TODO BIEN: 73 bien, 0 mal (igual en NativeAOT) |
| `nostalgia/prueba.sh` (nueva) | — | orden, tabla 7/7, f28 5/5, f29 5/5, f30 2/2; apagado 12 bien, 2 mal (abajo) |

- El 1 mal de `--prueba-unica` (Pantalla › La pared y el disco: 771 de 554 px) falla igual en la base. No agregué tarjeta en Ctrl+F3
  (cambiaría esa página con todo apagado), así que mis claves no entran en su cuenta: las comprueba `--prueba-nostalgia`.
- `buscador2` y `sugerencias` no comparan contra `BASE=`: corrí cada una con los dos programas. Necesitan `DATOS0=` (usé los seis tonos).
- **`prueba.sh apagado`**: las capturas en vivo nunca salen byte a byte, ni la base contra la base (el cielo y el cubo se mueven); se comparan
  contra lo que difieren dos corridas de la base. 12 bien, 2 mal a 1024x768: miré los puntos y son movimiento, no nostalgia: en la pared,
  las orillas de la miniatura y una estrella (las mismas zonas que cambian base contra base); en la atracción, el borde de la portada del cubo
  corrido un pixel (una línea de 1 px de ancho en x=379). Lo byte a byte (cielo, `--prueba-unica`) sí sale idéntico.
- `--prueba-nostalgia` comprueba: claves en 0 de fábrica y el latido sin hilo ni archivo; el año de TYER, TDRC, TDOR, TDAT, UTF-16 y
  unsync; la tabla que se escribe, se vuelve a leer, se rehace si cambia el archivo y aguanta un renglón cortado; la moda (empate = nada);
  décadas; aniversarios redondos y no redondos, solo año, 29 de febrero; el aviso de F28 y su alto; el orden de F29; la ficha con y sin
  año y con el año del catálogo; memoria de 118 000 canciones y 0 B por cuadro.
- `nostalgia/prueba.sh` corre la rocola entera: tabla (6 canciones miradas, 6 con año, 3 con fecha; 70/80/90 = 2/3/1), F28 el 15-12-2026
  (sale «Hace 40 años salió «Disco Uno»»), el 16-12-2026 y el 15-12-2028 (no sale: no es el día, o no es redondo), el 1-6-2044 (50 años de
  «Disco Largo», 1-6-1994, por TYER+TDAT) y apagada; F29 los tres atajos con su orden (80: 03 Tema 3, 02 Cancion 2, 01 Cancion 1) y
  apagado; F30 con y sin año.

## Lo medido (taskset -c 0,1, 1280x1024, `nostalgia/medida.sh`, intervalo entre cuadros en ms)

llvmpipe en 2 núcleos da ~20 cuadros por segundo, así que todos pasan de 33 ms; lo que importa es apagado contra encendido.

| Escena | Apagado p50 / p95 / p99 / máx | Encendido p50 / p95 / p99 / máx |
|---|---|---|
| año + ficha (pared, 2-32 s, el hilo leyendo) | 54,8 / 69,5 / 112,5 / 126,7 | 52,9 / 67,9 / 99,8 / 105,8 |
| F29 (buscador con la lista de los 80) | 51,9 / 62,4 / 66,8 / 73,5 | 48,6 / 59,2 / 64,8 / 68,2 |
| F28 (atracción, 45-64 s), 1.ª | 45,6 / 56,4 / 63,4 / 82,7 | 49,6 / 61,5 / 66,5 / 74,7 |
| F28, 2.ª | 48,9 / 59,5 / 64,4 / 83,5 | 46,8 / 56,3 / 60,4 / 68,9 |
| F28, 3.ª | 48,6 / 60,6 / 67,9 / 74,3 | 50,1 / 62,3 / 64,7 / 68,2 |
| las tres encendidas (pared) | 52,7 / 71,1 / 95,5 / 111,9 | 51,7 / 66,3 / 82,8 / 104,5 |

F28 salió 4 ms arriba la primera vez y la repetí dos veces: va de un lado y del otro (±3 ms), es ruido. **No baja.**
Memoria por cuadro (`memoria-cuadro`, ROCOLA_OS=1): igual apagado y encendido en cada escena (p. ej. atracción: media 1,4 KB las dos;
buscador: 330 B y 409 B; pared: 2,3 KB y 2,4 KB). Lo que se mira en cada cuadro pide 0 B (`--prueba-nostalgia`, 100 000 vueltas).

**NativeAOT** (`dotnet publish -c Release -r linux-x64 -p:RocolaPerfil=a4`): 0 avisos IL y 0 de AOT (los mismos 10 avisos de compilación
que la base); 21,3 MB contra 21,2 MB de la base. Con él `--prueba-nostalgia` 73/0 y las 3 huellas del cielo iguales.

Capturas: `capturas/` (22, con su `LEEME.md`; `capturas.sh` las rehace).

## Lo que no hice y por qué
- **Spotify en F28 y F29**: lo pedido de Spotify no guarda su disco ni su año, y el encargo dice sin pedir nada nuevo; solo la ficha (F30)
  de los discos del catálogo usa el año del catálogo. No hay año de Spotify en F28 ni en las décadas.
- **ID3v1** (al final del archivo, solo año): no lo leo; casi siempre repite el de ID3v2 y obligaría a leer el final de cada MP3.
- **Tarjeta en Ctrl+F3**: no la puse (cambiaría la captura de Ctrl+F3 con todo apagado). Se prenden en `rocola_os.txt`.
- **Nada en el A4** de verdad ni con 118 000 canciones reales: la memoria de la tabla está medida con datos sintéticos.

## Decisiones mías que el dueño puede cambiar
1. Redondos = múltiplos de 10 o de 25, desde 10 años.
2. El año de un disco con empate entre sus canciones: sin año (no se adivina).
3. La fecha exacta del disco solo si cae en el mismo año que el disco.
4. Varios aniversarios hoy: el disco más pedido de la semana, luego el aniversario más grande.
5. Las décadas usan el año de cada canción (no el del disco): una canción del 83 en un disco del 78 va en los 80.
6. Orden de las décadas: semana, luego lo sonado de XP, luego la biblioteca; si no cabe una pastilla, no se pone (con los tres textos de la
   maqueta caben a 1024x768).
7. El aviso de F28 hace los renglones de los avisos más altos mientras está en la lista (el texto de los demás va centrado en el suyo).
8. vivo.txt dice el último aviso de F28 (`dia_como_hoy=`) y la bitácora apunta cada toque de una década con sus primeras cinco.

## Al juntar
Pueden chocar: el final de `GANCHOS.tsv` (quedan todas), `RocolaOs.CieloEnchufes.cs:409` (una línea larga con todos los avisos de la
atracción: F35 de `claude/55-telefono` puede tocarla) y `RocolaOs.SpotifyCatalogoParedes.cs:667` (los atajos del buscador: F31/F32 de
`claude/55-pantalla` pueden tocar esa zona). Si F31 pone un atajo nuevo, los de década van después de «Lo más pedido hoy» y «Para esta hora».
