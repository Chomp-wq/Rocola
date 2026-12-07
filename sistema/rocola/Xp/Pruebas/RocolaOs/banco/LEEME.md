# El banco de medida de la 55 (encargo B)

Antes de optimizar hay que saber que pesa y poder comparar dos programas con la misma vara. El banco corre la rocola ENTERA como en el
bar y mide, por TRAMOS que siempre son iguales, lo que cuesta cada cosa. **No cambia el programa**: no toca `Codigo/` ni nada de `RocolaOs/`,
`Nativo/` o `Plataforma/` (la medida se arma en una copia que hace `compila.sh`; el repositorio queda como esta).

## Como se corre

```
# 1. compilar el programa a medir (NativeAOT, como va en la rocola; o jit)  ->  $T/bin/ETIQUETA-aot
bash compila.sh base55 HEAD aot          # el arbol de ahora (un commit, una rama o una carpeta Xp)
bash compila.sh v54 19cfb64a aot         # la 54 publicada

# 2. una sesion (13 min: arranque + 8 tramos de 75 s)
bash prueba.sh aot:$T/bin/base55-aot MI_SESION       # el resumen sale al acabar (o: prueba.sh resumen MI_SESION)

# 3. comparar dos programas, JUSTO: A y B intercalados y 3 veces cada uno (A-1 B-1 A-2 B-2 A-3 B-3), con la mediana de cada serie
bash prueba.sh serie A=aot:$T/bin/v54-aot B=aot:$T/bin/base55-aot
bash prueba.sh compara A-noche B-noche               # (o para sesiones ya corridas)
python3 tabla.py pesa $T/banco A-noche               # «lo que mas pesa»: por tramo, hilos y tarjeta
```

`T` es la carpeta de trabajo (`/root/rocola-trabajo/v55/B`: la base, las sesiones en `T/banco/NOMBRE`, los programas en `T/bin`).
La primera vez `prueba.sh` arma la BASE: reusa la biblioteca y el catalogo de `Pruebas/RocolaOs/memoria` (la 53: 117 934 canciones en
8 432 discos, el catalogo de 189 000 discos con 500 paginas por letra y su paquete de portadas de 60 000; enlaces duros, no ocupan sitio) y
le suma «Otra Banda», el artista que conoce la API falsa (para el disco dorado). Sus piezas (`biblioteca.py`, `pulsa.py`, la API falsa y el
Soloist falso) son las de la 53: NO se copian, se llaman. (En `memoria/prueba.sh` hay una linea nueva: `SOLO_BASE=1` arma la base y sale.)

Variables: `ESCENARIOS` (noche; tambien `dia`, `navidad`, `lluvia`: arranque, reposo con musica y pared hojeada), `REPITE` (3), `CPUS` (2,3),
`RES` (1280x1024), `ARR_S` (120: el segundo en que acaba el arranque), `TRAMO_S` (75), `EXTRA_OS` (lo que tenia el bar el 5-12: agudos, tono parejo,
nivel -24, luna_camino), `LLVMPIPE_CPUS` (por ejemplo `0,1`: los hilos de llvmpipe, que en el bar son la tarjeta, van a otros nucleos),
`GUARDA=1`.

## Como esta armado

* **La rocola** corre con `taskset -c 2,3` (dos nucleos, como el A4), pantalla fuera de pantalla a 1280x1024, la calidad «Alta», los cuatro vidrios
  que desenfocan, la biblioteca del tamano del bar, `pared_paginas=500` con su paquete de portadas, Spotify con la API falsa y el Soloist falso, el
  alsa de prueba con reloj (la tarjeta de verdad se queda sin sonido como una real), y `ROCOLA_PULSA` con lo que hace «el cliente que exige mucho».
* **Los tramos** (`tramos.py`; el guion es siempre el mismo, con la semilla de `pulsa.py`):

  | tramo | que pasa |
  |---|---|
  | `arranque` | de 0 a `ARR_S`: la rocola se construye, abre la biblioteca, el catalogo y sus portadas; vista atraccion |
  | `atraccion` | sin musica, sin tocar nada (el escaparate) |
  | `pared_quieta` | sin musica; una pulsacion que no cambia nada cada 5 s |
  | `pared_hojeada` | sin musica; ROJO+DERECHA 20 veces cada 0,15 s, 15 paginas, 10 atras, 8 letras atras (el hojeo de `pulsa.py`) |
  | `disco_abierto` | cuatro monedas y un disco abierto (ABAJO/ARRIBA cada 4 s); al final pide tres canciones (empieza la musica) |
  | `buscador` | tecleando (0,22 s por letra) y borrando (0,15 s); seis busquedas de `pulsa.py`; con musica |
  | `spotify` | «otra» (el artista de la API falsa), su pared unida con el disco dorado «Lo mejor de ARTISTA», el disco dorado abierto y recorrido |
  | `ctrl_f3` | Ctrl+F3 abierto con Tab cada 3 s; con musica |
  | `reposo_musica` | con musica y sin tocar nada: el cielo entero (aurora, nebulosas, luna, letra) |

  La fecha es fija (`ROCOLA_CIELO_FECHA`; noche = 2026-11-18 21:00, dia = 12:00, navidad = 2026-12-20 21:00; lluvia pone ademas `ROCOLA_CLIMA`).
* **La medida va dentro de la rocola** (`BancoMide/Mide.cs`, una funcion de prueba «banco-medir» que se enciende con `ROCOLA_OS=1` y la clave
  `banco-medir=1`, asi corre todo lo de fabrica): la misma toma de cuadros del diagnostico de XP (`DiagCaptura`), los hilos de `/proc/self/task` por
  su nombre de Linux, `/proc/self/io`, el conteo de la API falsa (`peticiones.txt`) y `rocola-vivo.txt` (la memoria de .NET y de C, la limpieza, el
  arranque, `hueco_max*`). Escribe un renglon por tramo en `mide.tsv`.
* **La tarjeta** (`BancoMide/Contador.cs` + `envuelve_gl.py`): en la copia de trabajo, las 11 llamadas a OpenGL que importan (`glDrawArrays`, `glClear`,
  `glTexImage2D`, `glTexSubImage2D`, `glBufferData`, `glBufferSubData`, ...) se renombran y se envuelven; la envoltura cuenta antes de llamar a la de
  verdad. Los triangulos se miden de sus vertices (la memoria del programa, o una copia del bufer que se hace al subirlo). Es una aproximacion
  (cada vertice recortado a la vista; no mira lo tapado), pero igual entre programas.

## Que mide cada columna (por tramo)

* **Cuadros**: `cuadros` presentados; `p50 p95 p99 max` el hueco en ms entre dos cuadros presentados; `sobre2` cuantos de mas de 2 periodos de 60 Hz (33 ms);
  `h50` los de mas de 50 ms; `proc_p50` ms del hilo de la pantalla por cuadro (preparar + dibujar), `pres_p50` ms de presentar (aqui, la espera a llvmpipe).
  **OJO**: aqui la «tarjeta» es llvmpipe, en procesador, en los mismos nucleos: el hueco entre cuadros mide sobre todo a llvmpipe y la carga de la maquina.
  Para comparar programas sirven mejor `cpu_ms_c` y `ui_ms_c`.
* **Procesador** (% de UN nucleo): `cpu_prog` todo el proceso menos llvmpipe; `cpu_ms_c` = ms de procesador por cuadro del programa entero y `ui_ms_c` del hilo
  de la pantalla (no dependen de la carga de la maquina); y cada hilo por su nombre de Linux (`rocola-xp` = la pantalla, `sonido-motor`, `.NET Server GC`,
  `.NET BGC` = la limpieza de .NET, `listas-fondo`, `letra-hornea`, `RocolaOs:medida`, `RocolaOs:copias`, `.NET TP Worker`, ...; los de 0,3 % o mas).
* **Memoria, limpieza y disco**: `rss_mb`; `gc0 gc1 gc2` cuantas limpiezas de .NET, `gc_pausa_ms` la suma de sus pausas y `gc_max_ms` la mas larga (mirada cada
  10 ms; es el promedio si cayeron varias juntas); `alloc_mb_s` lo que pide de memoria todo el programa por segundo y `alloc_ui_kb_c` el hilo de la pantalla por
  cuadro; `io_leido_kb_s` lectura de disco de verdad, `io_rchar_kb_s` lo que se pidio leer (con cache), `io_lecturas_s` lecturas por segundo; `api` peticiones a
  la API falsa de Spotify en el tramo (y `api_429`). Ademas los `mem_*` de `rocola-vivo.txt` (la memoria de C: arenas, mmap; los valores de ese momento) y
  `sn_hueco_max_ms`/`sn_hueco_max_gc_ms` (el mayor atraso del sonido, acumulado).
* **Tarjeta** (por cuadro presentado): `dibujos_c` llamadas a `glDrawArrays`, `triangulos_c`, `mpx_tri_c` millones de puntos de los triangulos (lo del «Direct3D» de la
  rocola: cielo, aurora, nebulosas, portadas), `grandes_c` dibujos que cubren media vista o mas (cada uno es una «pasada a pantalla completa»), `tiras_c` y
  `mpx_tiras_c` las capas que pone el compositor, `limpias_c`/`mpx_limpias_c` los `glClear`, `subidas_c`/`mb_subidos_c` las texturas subidas, `fbos_c` los cambios
  de destino. **La tarjeta de aqui no es la del bar: el tiempo de llvmpipe no sirve, los Mpx y las pasadas si.**
* **Fases del hilo de la pantalla** (ms por cuadro): `fase_pre`, `rejilla`, `portadas`, `cubos`, `estado`, `vivos`, `interfaz`, `adornos`, `adelanto`, `dibujo`,
  `presentar`, `fuera`.
* **Arranque**: `construida` (el proceso hasta que la rocola esta construida), `primer cuadro`, `biblioteca lista` y `arranque_ms=` de `rocola-vivo.txt` (la 55, W).
  Con las tablas ya guardadas en la base la biblioteca sale en segundos; para un arranque en frio, borrar `T/base/datos/*.txt` de las tablas (o una base nueva).

## Que tan parecidos salen dos corridas

`compara` termina con «lo que varian las corridas de una misma serie» (maximo menos minimo sobre la mediana, por tramo; el p50 y el p95 del hueco, el procesador, el
RSS y los Mpx de la tarjeta). Los Mpx de la tarjeta y el RSS son muy estables; el hueco entre cuadros y el procesador dependen de lo cargada que este la maquina
(la comparten otros): por eso se intercalan y se repiten, y cada sesion apunta la carga (`loadavg`) al empezar y al acabar.

## Lo que no hace

* No mide el tiempo de la tarjeta del bar (la Radeon con r600): solo Mpx y pasadas.
* No es una prueba de bien o mal, ni compara imagenes ni huellas (eso lo hacen las baterias de siempre).
* Los tramos de dia, navidad y lluvia son de arranque, reposo con musica y pared hojeada, no de todo.
