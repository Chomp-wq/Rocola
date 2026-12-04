# La obra de sistema-49: lo que hay en esta carpeta (4-12-2026)

Hasta el 4-12-2026 esto solo existia en la maquina de la sesion que llevo la obra hasta sistema-48 (fuera del repositorio). Se guardo aqui
para que otra sesion la pueda seguir desde cero. NADA de esta carpeta esta revisado ni juntado: es material de partida.

## encargos/
Los encargos de la «segunda obra» (las 12 mejoras de la lista del dueno, `REVISION_MEJORAS_2026-12-02.md` §3; el dueno: «Haz todo excepto el
12»). `obra2-base.md` son las reglas comunes para cada programador; `obra2-A.md`, `obra2-S1.md`, `obra2-S2.md`, `obra2-U1.md` y `obra2-U2.md`,
un paquete cada uno (cual numero de la lista, que archivos, que ganchos libres, como probarlo). Las rutas de la maquina vieja se cambiaron:
- `<TU_CARPETA_DE_TRABAJO>`: una carpeta FUERA del repositorio para compilar y correr baterias (en la maquina vieja era `/root/rocola-trabajo`).
- «EL PROGRAMA DE REFERENCIA»: el programa de la rama SIN los cambios del paquete, compilado aparte (en la maquina vieja,
  `/root/rocola-trabajo/junta-8`; hoy basta compilar el commit de la rama en el que se empieza) para comparar cada MAL de una bateria.
- El candado de las baterias pesadas (`.../fase11/pesado.lock`): cualquier archivo; sirve para que dos baterias no corran a la vez.
- Las lineas de atribucion de los commits: las que indique la sesion que encarga.
Las tres mejoras que se ven en la pantalla del cliente (la 8, la 10 y la 11 «Cargando de Spotify…») NO tienen encargo: van primero en maqueta.

## informes/
Lo que encontraron los cuatro revisores de solo lectura el 2-12-2026 (G1 dibujo y pantalla; G2 arranque, trabajo de fondo, memoria y disco;
G3 funcionalidad; G4 Spotify). Los encargos los citan por su numero (C-01, G4-01...). Lo que de ahi ya se hizo esta en
`REVISION_MEJORAS_2026-12-02.md` §1b; lo que quedo para el dueno, en §3.

## a-medias/
Lo que los cinco programadores llevaban hecho cuando el dueno paro la obra («Deten todo esto por ahora, entrara en la version 49»), como
parches de git (`git am`), SIN REVISAR, todos sobre el commit 909a5b4d de la rama `claude/modest-carson-fa2v2n`:
- `S1/`: el colchon de rocola-pulso para quitar el silencio de 1,3 s al empezar las de Spotify (numero 1) y el silencio del final (11, lo
  que se oye). Pide la compilacion COMPLETA del sistema y probarlo con el Soloist de verdad.
- `S2/`: la memoria de «Lo mejor de ARTISTA» y de las paredes de artista a 7 dias (2) y «Ocultar las canciones explicitas de Spotify» (9).
- `A/`: agregar musica desde una memoria USB en Ctrl+F3 -> Archivos (5).
- `U1/`: `rocola-hora` y la fecha y la hora a mano (7), el boton «Reabrir la rocola ahora» (4) y reiniciar de madrugada para instalar (3).
- `U2/`: el modo noche de viernes y sabado (6) y cuanto le falta al repaso con «medir solo con la rocola callada» (13). U2 fue el unico que
  llego a terminar sus commits (no tiene el de «A medias»), pero tampoco se reviso.
Con cada uno: o se aplica en una rama aparte, se revisa linea por linea contra su encargo y se termina, o se tira y se vuelve a encargar
(lo que recomendo la sesion vieja si cuesta revisarlo). Para aplicarlos: `git am -3 --keep-cr OBRA_49/a-medias/<paquete>/*.patch` (SIN
`--keep-cr` fallan: los archivos de `Codigo/` van con CRLF). Comprobado el 4-12-2026 sobre la rama de ese dia (2c93ef0e y siguientes): S1, S2,
A y U2 aplican limpios; U1 choca solo en `sistema/rocola/Pruebas/Lanzador/prueba.sh` (esa prueba se puso al dia despues, con el BusyBox del
sistema: hay que juntar las dos versiones a mano).

## Lo que la maquina vieja tenia y aqui no esta
- El BusyBox del sistema compilado (1.37.0 con los parches de Buildroot) para probar los guiones: se arma otra vez si hace falta
  (`PENDIENTE.md` §1 dice como).
- `maquetas/datos-base` y el binario NativeAOT de `reloj` que piden algunas escenas de `cielo` (fallaban ya «por el entorno»).
- La copia congelada de la referencia de XP (`referencia-xp`): solo la usan las pruebas de la epoca del port.
