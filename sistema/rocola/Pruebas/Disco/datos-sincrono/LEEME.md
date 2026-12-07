# /rocola/datos sin `dirsync` y con `+D` por carpeta (la 55, SISTEMA3)

Hasta la 54 `/rocola/datos` se montaba con `dirsync` (initramfs/init, 20-11-2026: sin el, una moneda y un corte a los 0,5 s volvian con los
creditos de antes). Desde el 5-12 lo grande (portadas del paquete y del catalogo, miniaturas, cache) vive dentro de ese mismo ext4 y heredaba el
montaje: cada portada nueva (crear el `.t.N` y cambiarle el nombre) esperaba al disco dos veces.

La 55 monta con `noatime` y pone el atributo `+D` de ext4 (el mismo efecto, por carpeta: crear, enlazar, cambiar de nombre y borrar dentro esperan al
disco) **solo** en `/rocola/datos` y `/rocola/datos/xp` (rocola_estado.txt, lo aprendido, rocola_os.txt, la configuracion) y lo quita (`-D`) en
`grande` (y las carpetas de ahi que ya existan, sin `-R`: recorreria las miniaturas), `xp/mesa-cache` y `xp/rocola_spotify_cache`. La funcion
`datos_sincrono` de `board/rocola/initramfs/init` lo hace en cada arranque (idempotente: una instalacion que ya existe lo recibe sola) y una carpeta
nueva lo hereda de su padre. El lanzador quita el `+D` de `mesa-cache` cada vez que la crea.

`prueba.py` (QEMU con el nucleo de la rocola, root, qemu, mkfs.ext4, cpio; ver su cabecera para las variables) prueba la funcion REAL sacada del init:

- `dirsync` (como la 54), `D` (la 55): 5 guardados de XP (de paso con fsync, `.bak` y cambio de nombre) y el corte de luz (`quit` del monitor) a los 0,5 s:
  los dos dejan el 5.o y nada suelto;
- `nada` (control: sin `dirsync` ni `+D`): deja el 4.o y el de paso suelto (la prueba distingue);
- `persiste`: el `+D` puesto en un arranque se ve en el siguiente; `idem`: dos llamadas seguidas, y una carpeta nueva hereda en `xp` y no en `grande`;
- `tiempo`: 300 portadas (crear + renombrar) en `grande` y en `xp`, con `dirsync` y con `+D` (QEMU sin KVM: lo que importa es la diferencia).
