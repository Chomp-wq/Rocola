# INFORME-FAB2: lo nuevo de las cuatro ramas encendido de fábrica (16-12-2026)

Rama `claude/55-fab2`, sobre `5087eb29`. Encargo: `ENCARGO-FAB2.md` y `LEEME.md` de `entrega55/` (están en la rama
`claude/modest-carson-fa2v2n`, commit `bcecc50`; esta rama no los tiene, por eso aquí solo va este informe).

**Resumen.** Las 15 claves de las cuatro ramas (F31-F33, X5, X8-X10, F28-F30, B29, F35, T1, T2 y F12) quedan encendidas de
fábrica. Todo lo que pide el encargo pasa con 0 mal, después de arreglar dos pruebas que no se habían ajustado bien. Las huellas
del sonido, del cielo y de las técnicas son iguales. Con 2 núcleos el cuadro queda igual que junta41, dentro de lo que cambia de
una corrida a otra. F7 (`letra_grande`), las técnicas de sonido avanzadas (1, 3, 4, 5, 9, 10, 11, 13, 23 y 25) y lo de medir en
el A4 (zram, gc_*, mesa_glthread, cpu_gobernador) siguen apagados: esta rama no toca sus declaraciones.

Los programas para comparar los compilé aquí (las rutas `/root/rocola-trabajo/...` del encargo son de otra máquina):

| Nombre en el encargo | Commit compilado |
|---|---|
| la base de esta rama | `5087eb29` |
| junta41-bin | `c8e6126` («AGENTS: las pruebas de la guía nueva y 1024x768 con todo junto (junta41)») |
| junta38-bin | `f2b694f` (el último antes de juntar tecopt, fondo-programa y fondo-sistema en junta39) |

Todos con `dotnet build -c Release` (.NET 10.0.116, JIT): 0 errores y los 10 avisos de siempre.

## Lo que cambió

Commits de la rama desde `5087eb29`:

1. `a7a782f` (sesión anterior). Los valores de fábrica en 1, en la declaración `RocolaOsClave.SiNo(clave, true, ...)`:
   - `RocolaOs/RocolaOs.Pantalla55.cs:34-36`: `acaba_de_sonar` (F31), `ya_en_cola` (F32), `portada_paquete` (F33).
   - `RocolaOs/RocolaOs.Dueno55.cs:43-46`: `respaldo_usb` (X5), `telefono_semana` (X8), `revisa_biblioteca` (X9), `esconder` (X10).
   - `RocolaOs/RocolaOs.Nostalgia.cs:48-50`: `nostalgia_dia_como_hoy` (F28), `nostalgia_decadas` (F29), `nostalgia_ficha_anio` (F30).
   - `RocolaOs/RocolaOs.Telefono.cs:43` `telefono_pedir` (F12) y `:45-48` `anuncio_bar` (F35), `algo_paso` (B29),
     `telefono_seguro` (T1), `telefono_roles` (T2).
   - Las pruebas que comparan con antes o con XP escriben las 15 claves en 0 (los `OSTXT` y `quieto` de los guiones de `Pruebas/`; 24 archivos de pruebas cambiados en total contando las baterías propias).
   - Las órdenes propias (`--prueba-telefono55`, `-telefono-pedir`, `-telefono`, `-nostalgia`, `-pantalla55`, `-dueno55`) primero miran
     que la clave venga encendida y luego la ponen en 0 para el resto de la prueba.
2. `70b1fc7` (sesión anterior). Las baterías propias de las cuatro ramas ajustadas a encendido de fábrica.
3. `7f93a66` (esta sesión). `RocolaOs/RocolaOs.Dueno55Prueba.cs:292-298`: la prueba de «esconder» encendido de fábrica miraba el
   valor vivo. La batería `dueno55/prueba.sh` corre la orden SIN `ROCOLA_OS` (escena `logica`), y así el valor vivo sale apagado
   y daba 1 mal. Ahora mira la declaración de las cuatro claves del dueño (en 1), y el valor vivo solo cuando la función está prendida.
4. `47d2ccb` (esta sesión). `Pruebas/RocolaOs/pantalla55/prueba.sh:38-39`: la escena `apagado` corría este programa con el
   `rocola_os.txt` vacío, o sea con todo lo nuevo encendido, contra la base. Daba 9 mal. Ahora este programa corre con las 15 en 0 y la
   base sin ellas (no las conoce).

Nada en `Codigo/`. `python3 Pruebas/RocolaOs/ganchos.py`: **TODO BIEN** (91 archivos comparados con 2e03c01, 45 con ganchos).

### Que nada las escriba en 0 por otro camino, y el arranque

- Fuera de las pruebas, las 15 claves solo salen como constantes. `RocolaOs.PonAjuste` (`RocolaOs.Ajustes.cs:191`) escribe solo la
  clave que le dan. Las únicas que las escriben son los controles de Ctrl+F3 cuando el dueño cambia una, y el respaldo X5 cuando el
  dueño trae su propio `rocola_os.txt`. Ningún arranque, latido ni migración escribe un 0 de estas claves en el archivo del bar.
  (`esconder` también es el nombre de una orden del teléfono, no se escribe en el archivo.)
- En `Codigo/` solo aparecen en tres ganchos (g1631, g1632, g1721), que llaman a lo de RocolaOs.
- Lo que trabaja de fondo al encenderlas:
  - el año de cada canción (F28-F30): `nostalgia_anios`, `RocolaOs.Hilo` a nice 19 y `PpDiscoOcioso` (ioprio IDLE),
    `RocolaOs.NostalgiaAnios.cs:50` y `:58`;
  - las portadas del paquete (F33): `portadas-tuyas`, nice 19 y ioprio IDLE (`RocolaOs.PortadaPaquete.cs:255` y `:264`); solo
    con catálogo y paquete bajados;
  - el respaldo (X5): al arrancar un hilo a nice 19 que solo borra restos a medias (`RocolaOs.Dueno55.cs:166`);
  - la revisión de la biblioteca (X9): una vez al día y solo con la rocola libre (10 min sin tocar, sin música ni créditos). Su
    hilo va a nice 19 y no lee archivos de música. La «foto» de la biblioteca (rutas y nombres que ya están en memoria) sí se toma
    en el hilo de la pantalla, una vez al día y con la rocola libre, no al arrancar;
  - «Algo pasó» (B29): un hilo solo cuando el teléfono lo pide.
  Nada nuevo corre en el hilo de la pantalla al arrancar.

## Las pruebas

Con este programa (`fab2`) contra `5087eb29` (`ref`), JIT, datos inventados (los seis tonos de 20 s), 1024x768:

| Orden | fab2 | 5087eb29 |
|---|---|---|
| `--prueba-unica` | 761 bien, 0 mal | 761 bien, 0 mal |
| `--prueba-telefono` | 54 / 0 | 54 / 0 |
| `--prueba-telefono-pedir` | 16 / 0 | 16 / 0 |
| `--prueba-telefono55` | 47 / 0 | 47 / 0 |
| `--prueba-dueno55` | 74 / 0 (73 / 0 sin `ROCOLA_OS`) | 69 / 0 |
| `--prueba-nostalgia` | 77 / 0 | 76 / 0 |
| `--prueba-pantalla55` | 63 / 0 | 61 / 0 |
| `--prueba-memoria-cuadro` | 35 / 0 | 35 / 0 |
| `--prueba-teclas` | TODO BIEN (72) | TODO BIEN (72) |
| `--prueba-guia` | 66 / 0 | 66 / 0 |

Las que tienen más «bien» son las comprobaciones nuevas de «viene encendida de fábrica».

Huellas, contra `5087eb29`:
- las 26 del sonido (`--prueba-cadena-nueva hashcadena`, 13 MP3 × 2 trozos): **IGUALES**;
- las 3 del cielo (`--prueba-cielo-huella`): **IGUALES**;
- las técnicas (`--prueba-tecnicas-huella`, 35 casos): **IGUALES** (todas juntas `24c9095d…`).

Baterías (la rocola entera fuera de pantalla):

| Batería | Contra | Resultado |
|---|---|---|
| `telefono55/prueba.sh` | junta41 (escena apagada) | **101 bien, 0 mal** |
| `dueno55/prueba.sh` | junta41 | **45 bien, 0 mal** |
| `nostalgia/prueba.sh` | junta41 (BASE) | **34 bien, 0 mal** |
| `telefono/pedir.sh` | junta41 (apagada) | **54 bien, 0 mal** |
| `pantalla55/prueba.sh` | junta41 (REF) | **41 bien, 0 mal** (f33 no corrió, abajo) |
| `calma/prueba.sh igual` | junta38 (REF y BASE) | **4 bien, 0 mal** (las 4 cintas IGUALES) |

Lo que salió mal la primera vez y por qué:
- `telefono55`: 100 / 1, el QR de encargado: a esta máquina le faltaba OpenCV para leerlo. Con OpenCV, la escena `roles`: 27 / 0.
- `dueno55`: 44 / 1, la prueba de «esconder» (arreglada, commit 3).
- `nostalgia`: 30 / 4, los atajos por década (f29). La máquina estaba muy cargada (otra batería, una compilación y una instalación a
  la vez) y la tabla de años, que va a nice 19 y disco IDLE, acabó a los 13 s, después del toque de los 9,5 s. Repetida con la máquina
  quieta: 5 / 0. Es de tiempos, no del cambio.
- `pantalla55`: 32 / 9, la escena `apagado` (arreglada, commit 4).
- `calma igual`: 0 / 4, faltaba `brotli` en Python para leer las cintas. Con `brotli`: 4 / 0.
- `telefono/pedir.sh`, escena `web`: no corrió (no hay Chrome con playwright aquí).

**Sin probar:** la escena f33 de `pantalla55` (necesita el catálogo y el paquete de portadas de las releases, unos 3,9 GB; aquí no se
pudo bajar), el teléfono de verdad, el A4 y NativeAOT (eso va en el punto 4 del LEEME, al juntar).

## Lo medido: el cuadro con 2 núcleos

`taskset -c 0,1`, 1280x1024, llvmpipe, todo como de fábrica (`rocola_os.txt` vacío y con el cielo, las fiestas, la aurora y lo demás
como vienen), las funciones de `ROCOLA_OS=1` sin `memoria-cuadro` y con `mr-cuadros`, una rocola a la vez. Milisegundos entre cuadro y
cuadro:
- **reposo con música**: moneda, VERDE abre «Larga Duración», VERDE la pide (un MP3 de 200 s), regresar; de 15 a 75 s;
- **atracción**: nadie toca (sale a los 40 s); de 45 a 105 s.

Dos juegos de datos: los tonos sin año (3 vueltas, también con `5087eb29`) y los de `nostalgia/datos.sh` con año (2 vueltas), para que
la tabla de años, «Un día como hoy» (fecha 15-12-2026: sale el de 40 años) y los atajos trabajen de verdad.

Todas las corridas juntas (5 por programa):

| Escena | Programa | p50 | p95 | p99 | máx |
|---|---|---|---|---|---|
| Reposo con música | **fab2 (todo encendido)** | 49,9 | 58,8 | 65,2 | 87,0 |
| | junta41 | 49,4 | 57,5 | 62,5 | 85,9 |
| Atracción | **fab2 (todo encendido)** | 42,1 | 50,9 | 55,5 | 75,1 |
| | junta41 | 42,2 | 50,6 | 54,8 | 75,9 |

Por juego de datos:

| Datos | Escena | fab2 | junta41 | 5087eb29 (lo nuevo apagado) |
|---|---|---|---|---|
| sin año (3 vueltas) | reposo | 50,3 / 59,5 / 66,4 / 84,6 | 49,2 / 57,0 / 62,2 / 84,4 | 51,4 / 64,3 / 71,2 / 121,6 |
| | atracción | 42,4 / 51,6 / 56,7 / 75,1 | 42,3 / 50,7 / 54,9 / 75,9 | 42,6 / 52,3 / 57,1 / 74,9 |
| con año (2 vueltas) | reposo | 49,3 / 57,3 / 62,3 / 87,0 | 49,6 / 58,2 / 63,5 / 85,9 | — |
| | atracción | 41,8 / 49,8 / 53,3 / 68,7 | 42,0 / 50,3 / 54,5 / 71,8 | — |

(p50 / p95 / p99 / máx.)

No empeora. La atracción es la misma. En el reposo con música, con los tonos sin año, fab2 sale 1 ms más lento en p50 que junta41.
Pero `5087eb29`, que es el mismo programa con todo lo nuevo apagado, sale más lento todavía (51,4), y con los datos con año fab2
sale más rápido (49,3 contra 49,6). Lo que se ve es lo que cambia de una corrida a otra en esta máquina: el p50 de una sola corrida
del reposo fue de 48,8 a 53,8 ms con el mismo programa.

Corrida por corrida (p50 del reposo con música): fab2 50,1 · 49,8 · 51,2 · 49,3 · 49,3; junta41 49,6 · 49,1 · 48,9 · 49,4 · 49,8;
5087eb29 53,1 · 53,8 · 48,8.

## Cómo repetirlo

```
cd sistema/rocola/Xp && dotnet build -c Release -o BIN
python3 Pruebas/RocolaOs/ganchos.py
# cada orden en una carpeta de datos limpia (los seis tonos), parada dentro de esa carpeta:
for p in unica telefono telefono-pedir telefono55 dueno55 nostalgia pantalla55 memoria-cuadro teclas guia; do
  ROCOLA_OS=1 ROCOLA_DATOS=$D ROCOLA_RUN=$R ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 ROCOLA_PANTALLA=fuera:1024x768 \
  TZ=America/Mexico_City dotnet BIN/rocola-xp.dll --prueba-$p; done
# (las APIs de clima, lugar y letras apuntadas a 127.0.0.1:7 para que no salga a la red)
D0=DATOS0 REF=JUNTA41 bash Pruebas/RocolaOs/telefono55/prueba.sh BIN
REF=JUNTA41 bash Pruebas/RocolaOs/dueno55/prueba.sh BIN
BASE=JUNTA41 bash Pruebas/RocolaOs/nostalgia/prueba.sh BIN
D0=DATOS0 REF=JUNTA41 bash Pruebas/RocolaOs/telefono/pedir.sh BIN
DATOS0=DATOS0 REF=JUNTA41 [CATALOGO=...] bash Pruebas/RocolaOs/pantalla55/prueba.sh BIN
REF=JUNTA38 BASE=JUNTA38 bash Pruebas/RocolaOs/calma/prueba.sh BIN igual
```
Las baterías necesitan Python con Pillow, OpenCV (`qr.py`) y brotli (`cielo/cinta.py`). La medida es `pantalla55/corre.sh` con
`NUCLEOS=0,1`, `QUIETO=0`, `ROCOLA_MR_CUADROS` y `fv4/estad.py` (con los mismos toques que arriba).
