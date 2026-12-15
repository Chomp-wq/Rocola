# La 55, encargo del dueño: X5, X8, X9 y X10 (rama claude/55-dueno)

15-12-2026. Hecho fuera del A4 (contenedor con .NET 10.0.116, llvmpipe, sin tarjeta de sonido de verdad, sin navegador).

## La base

- `claude/55-telefono` **no existía en GitHub** cuando empecé (ni al terminar), así que la rama parte de `claude/modest-carson-fa2v2n` en
  **7377c277** («AGENTS y maquetas: lo que el dueño aprobó…»).
- Mientras trabajaba, modest-carson avanzó 74 commits (hasta 5f22941a). Ninguno toca los archivos de esta rama salvo `RocolaOs/GANCHOS.tsv` (al final:
  quedan las dos tandas) — ver «Al juntar».

## Qué hice

Una función nueva de Rocola OS, **`dueno`** (`RocolaOs/RocolaOs.Dueno55.cs:36`), con cuatro claves en `rocola_os.txt`, **todas apagadas de fábrica**:

| Clave | Qué |
|---|---|
| `respaldo_usb` | X5: pestaña «Respaldo» en Ctrl+F3 → Equipo |
| `telefono_semana` | X8: «La semana» en «Y más» del teléfono |
| `revisa_biblioteca` | X9: «Revisar la biblioteca» en el teléfono, con la papelera de la música |
| `esconder` | X10: «Esconder» junto a «Poner» en el buscador del teléfono y «Cosas escondidas» |

### X5, respaldo completo en USB
- `RocolaOs.Dueno55Respaldo.cs`: `Escribe` (:141) hace `rocola-respaldo-AAAA-MM-DD-HHMM/` con `manifiesto.txt` y su sha256 por archivo; nunca pisa
  nada de la memoria. **Sin llaves**: la misma regla de «Sacar la bitácora» (`RocolaOsGuardaUsb.NoSeCopia`: `RocolaOsArchivos.EsLlave`, nada 0600,
  nada de `soloist/` ni `spotify/`), y `SinLlaves` (:118) quita de un ajuste cualquier renglón que lleve el valor de una llave
  (`RocolaOsGuardaUsb.ValoresSecretos`). Monta y suelta con lo de GuardaUsb (nunca con force).
- «Traer» (`EmpiezaTraer` :450 → `Prepara` :282): comprueba cada sha256 contra el manifiesto (un byte tocado, un archivo de más o de menos → se
  rechaza), lo copia a la rocola y pregunta (RocolaOsConfirma). Al decir que sí (`Confirma` :308) se reabre por `RocolaOs.ReabreConservando`
  (SIGUSR1: créditos, cola y lo que suena se conservan) y **antes de leer nada** (`TraePendiente` :329, gancho g1720 en Program.cs) lo de ahora
  se aparta en `datos/antes-del-respaldo-FECHA/` y se pone el respaldo (`Instala` :339). Ningún SaveConfigPrefs.
- Sin USB o con otra cosa corriendo, los botones en gris con el motivo (`NoSePuede` :409). Tarjetas: `RocolaOs.Dueno55RespaldoTarjetas.cs`.

### X8, la semana
- `RocolaOs.Dueno55Semana.cs`: monedas por día (L a D) de esta semana contra la pasada, sacadas del diario de la noche que ya existe; por hora (el
  pico) con su propia tablita `rocola_semana_monedas.txt` (`Moneda` :46), que solo se escribe con `telefono_semana` encendida. Nada de lo más pedido.

### X9, revisar la biblioteca y la papelera de la música
- `RocolaOs.Dueno55Revisa.cs`: una vez al día con la rocola libre (`RocolaOsLibre`, :228) toma una foto de la biblioteca ya leída y revisa en un hilo
  a nice 19, **sin abrir ningún archivo de música**: artistas parecidos (misma clave sin acentos/mayúsculas/espacios), repetidas (título + artista
  sin acentos y duración a 2 s), discos sin portada, y dañados.
- Juntar / «Son distintos» / deshacer: `RocolaOs.Dueno55Esconder.cs` (`Junta` :169, `Separa` :186) en `rocola_juntados.txt`; la pared y el buscador
  usan el nombre juntado (gancho g1721). «Artistas juntados» lista lo juntado con su «Deshacer».
- **Borrar nunca borra** (`RocolaOs.Dueno55Papelera.cs`): con 5 s para deshacer, `Manda` (:89) renombra a `.rocola-papelera/` en la raíz de la
  música del mismo disco, con su `diario.txt` y `sync`; `Devuelve` (:122) lo regresa idéntico; se vacía sola a los 30 días (`Vacia` :174). Nunca
  con el disco «sin revisar» (`/run/rocola-disco-revisar`) ni de solo lectura (`NoSePuede` :40; en el teléfono, en gris con el motivo). Lo que está
  en la cola o sonando espera. La última copia de una repetida no se borra. Se devuelve desde el teléfono o desde Ctrl+F3 → Archivos → Papelera
  (`RocolaOs.Papelera.cs`, que ahora también lista lo de la música). La carpeta `.rocola-papelera` no se lee como música (gancho g1723).
  Después de mover algo, la biblioteca se vuelve a leer cuando la rocola está libre.

### X10, esconder
- «Esconder» (canción, o el disco entero con el segundo botón de la hoja) pregunta y da 5 s para deshacer. Deja de salir en la pared, los discos y
  el buscador (MP3 por el gancho g1722; Spotify por `RocolaOsSpotifyExplicitas.Oculta`, solo canciones). El archivo no se toca; lo que ya está en la
  cola sigue. «Cosas escondidas» en «Y más» con «Devolver». Tabla: `rocola_escondidas.txt`.

### El teléfono
- `RocolaOs.Dueno55Telefono.cs`: las órdenes `api/dueno/*` (semana, revision, revisar, juntar, separar, distintos, borrar, deshacer,
  devolver-papelera, escondidas, buscar, esconder, devolver) y las piezas de la página (CSS, HTML, JS) que **solo se ponen con alguna clave
  encendida**. Corre en el hilo de la pantalla (RocolaOs.Encarga, como Ctrl+F3) y la bitácora apunta cada cosa con el **nombre del teléfono**.
- Cableado en `TelefonoMando.cs` (ruta `api/dueno/`), `TelefonoServidor.cs` (los GET), `TelefonoPagina.cs` (las piezas), `TelefonoPedir.cs`
  (el buscador no da lo escondido) y `Vida.cs` (`RocolaOsLibre` espera si el dueño está moviendo algo).

## Ganchos (g1720 a g1723)

| Gancho | Dónde | Para qué |
|---|---|---|
| g1720 | `Codigo/Program.cs:94` | `RocolaOsRespaldoUsb.TraePendiente()` antes de leer nada (X5) |
| g1721 | `Codigo/Form1.Biblioteca.cs:1536` | el nombre del artista juntado (X9) |
| g1722 | `Codigo/Form1.Biblioteca.cs:1539` | no añadir lo escondido (X10) |
| g1723 | `Codigo/Form1.Biblioteca.cs:1484` | no leer `.rocola-papelera` como música (X9) |

`python3 Pruebas/RocolaOs/ganchos.py`: **TODO BIEN** (91 archivos comparados con 2e03c01, 44 con ganchos).

## Pruebas

Compilar: `dotnet build -c Release` 0 errores y los 10 avisos de siempre (los mismos de la base); `dotnet publish -r linux-x64 -p:RocolaPerfil=a4`
(NativeAOT) **sin un aviso IL ni AOT**.

**Nuevas**
- `rocola-xp --prueba-dueno55` (`RocolaOs.Dueno55Prueba.cs`): **62 bien y 0 mal** (JIT y NativeAOT). Respaldo de ida y vuelta con los mismos bytes
  (sha256), nunca lleva una llave ni el renglón con su valor ni un 0600, un respaldo tocado (un byte, un renglón de más en el manifiesto, un archivo
  que falta) se rechaza; juntar, separar y «son distintos»; repetidas a 2 s; papelera de ida y vuelta idéntica, con la marca «sin revisar» no se
  mueve, solo lectura no se mueve, se vacía a los 30 días y no antes; esconder canción, disco y de Spotify y devolver; la semana.
- `Pruebas/RocolaOs/dueno55/prueba.sh` (la rocola entera, el «teléfono» es curl): **45 bien y 0 mal** con JIT y **45 bien y 0 mal** con NativeAOT.
  Con todo apagado la página del teléfono es **igual byte a byte** a la de la base (61 482 bytes), el estado tiene las mismas claves y las órdenes
  dan 404. Encendida: revisar, parecidos, la repetida, sin portada, el MP3 dañado después de que la rocola no lo pudo abrir (sin regalar ni perder
  créditos), juntar/deshacer/«son distintos», borrar y deshacer (archivo idéntico), borrar y devolver de la papelera (sha256 idéntico), con el disco
  «sin revisar» da 409 y no se mueve nada, esconder y devolver canción y disco, la semana cuenta las monedas por hora, la bitácora lleva el nombre
  del teléfono; un teléfono de **encargado recibe 403 en las 10 órdenes** y nada se mueve; el JS pasa `node --check`.
- `Pruebas/RocolaOs/dueno55/capturas.sh`: **16 bien y 0 mal**; con todo apagado la ventana de Ctrl+F3 → Equipo es igual píxel a píxel a la de la
  base (1024x768 y 1280x1024). Las capturas y su LEEME en `capturas/`.

**Con todo apagado, igual a la base** (la base compilada aparte desde 7377c277; mismos datos inventados):

| Prueba | Base | Esta rama |
|---|---|---|
| `--prueba-unica` (con ROCOLA_OS=1) | 711 bien, 1 mal, 1 aviso | 711 bien, 1 mal, 1 aviso (el mismo «La pared y el disco: todo cabe sin desplazar» de la base) |
| `--prueba-telefono` | 54 bien, 0 mal | 54 bien, 0 mal |
| `--prueba-guarda-usb` | 53 bien, 0 mal | 53 bien, 0 mal |
| `--prueba-respaldo-dias` | 16 bien, 0 mal | 16 bien, 0 mal |
| `--prueba-teclas` | 72 bien, 0 mal | 72 bien, 0 mal |
| `--prueba-memoria-cuadro` | 35 bien, 0 mal | 35 bien, 0 mal |
| batería `telefono/prueba.sh` | 103 bien, 9 mal | 103 bien, 9 mal (los mismos 9: «sistema», que necesita el guion de actualizar que esta máquina no tiene) |
| batería `telefono/ideas.sh` | 69 bien, 0 mal | 69 bien, 0 mal |
| batería `guarda-usb/prueba.sh` | TODO BIEN (89) | TODO BIEN (89) |
| batería `archivos/prueba.sh` | 31 bien, 13 mal | 31 bien, 13 mal (los mismos 13: la copia de música desde la USB espera los datos de partida del A4, que no tengo) |

Los «mal» de la tabla salen igual con la base y con la rama, renglón por renglón: son de esta máquina, no del cambio.

## Lo que no hice y por qué

- **Capturas del teléfono**: no hay navegador sin pantalla en esta máquina (el proxy no deja bajar Chrome ni el de Playwright). La página se probó
  byte a byte (apagada) y con `node --check` y curl (encendida); conviene verla en un teléfono antes de juntar.
- **El encargado de verdad**: en la base no existen los roles (son de `claude/55-telefono`, T2). Dejé `RocolaOsDueno.EsEncargado`
  (`RocolaOs.Dueno55.cs`) que hoy solo responde «sí» en la batería (con `ROCOLA_TELEFONO_PRUEBA=1` y `ROCOLA_DUENO_ENCARGADO_PRUEBA`), y la orden
  ya devuelve 403 antes de todo. **Al juntar con 55-telefono hay que apuntarlo a su rol de encargado** (una línea).
- **Dañados**: la revisión no abre archivos de música (para no despertar el disco ni gastar tiempo en la noche): lista los que la rocola ya vio
  fallar (en esta sesión o en `rocola_incompatibles.txt`). Un MP3 dañado que nunca se ha intentado poner no sale hasta que alguien lo pida.

## Al juntar

- Conflictos esperables: el final de `RocolaOs/GANCHOS.tsv` (quedan todas las líneas), y con `claude/55-telefono` en `TelefonoMando.cs`,
  `TelefonoServidor.cs`, `TelefonoPagina.cs` (la cadena de `Replace`) y `TelefonoPedir.cs` (una línea cada uno). Con 55-pantalla o 55-nostalgia,
  quizá `Form1.Biblioteca.cs` si también ganchan cerca de :1484–:1539.
- `EsEncargado`, como arriba.

## Decisiones que se pueden cambiar

- Las cuatro claves solo se prenden en `rocola_os.txt` (no les puse interruptor en Ctrl+F3).
- La papelera de la música se ve dentro de la Papelera que ya existe en Ctrl+F3 → Archivos (no una aparte), y allí no se vacía a mano: solo sola a los
  30 días.
- Artistas parecidos: misma clave quitando acentos, mayúsculas y espacios (no «se parecen» por distancia de letras: menos falsas alarmas).
- «Revisar ahora» desde el teléfono no espera a que la rocola esté libre; la de cada día sí.
- Al traer un respaldo, la pregunta sale después de comprobarlo (así no se pregunta por uno roto).
- Las monedas por hora se empiezan a contar cuando se prende `telefono_semana` (antes no hay de dónde sacarlas); por día salen del diario de siempre.
- «Parecidos» dice cuántos discos tiene cada nombre.
- Esconder un disco: segundo botón en la hoja del resultado; «Cosas escondidas» tiene su propio buscador.
- De Spotify solo se esconden canciones; la línea de la bitácora cuando alguien pide una escondida de Spotify todavía dice «explícita»
  (`SpotifyCatalogo.cs:635`, en Codigo/, no lo toqué).
- El `rocola_config.txt` que vuelve de un respaldo se pone antes de que Form1 lo lea; los renglones de llaves de la rocola de ahora se añaden al final
  (cambia el orden de esos renglones, no su valor).
- En la tarjeta, «Guardado…» cuenta el manifiesto y su sha en los archivos y el tamaño; «Respaldo guardado…» al traer cuenta solo los datos (por eso
  12 KB contra 10 KB en las capturas).
