# ¿Escribir dentro de datos.img marca el NTFS «sin revisar»? (5-12-2026)

La prueba que pidió el dueño antes de hacer el espacio de Rocola OS (AGENTS.md, 5-12-2026: «no depender de la revisión de disco de
Windows XP»). En QEMU, con el núcleo de la rocola (el `bzImage` de una versión publicada: ntfs3 del núcleo 6.12) y el `init` del
repositorio tal cual: un disco con una partición NTFS limpia (`mkntfs` y `ntfs-3g` de esta máquina) con `rocola-os/a/sistema.img`
(un sistema de prueba cuyo `/sbin/init` es `sistema-init.sh`) y `rocola-os/datos.img` (2 GB, escrito entero, como lo deja
`rocola-instalar`).

- `px.fase=control`: añade un renglón a un archivo del NTFS (lo agranda) y se corta la luz. Debe quedar SUCIO (comprueba que la prueba
  lo ve).
- `px.fase=escribe`: escribe mucho DENTRO de /rocola/datos (crear, añadir, cambiar de nombre, borrar, fsync) y cada 0,5 s apunta las
  líneas 6 (lo que vio al montar: lo que vería Windows XP) y 7 (ahora) de `/proc/fs/ntfs3/*/volinfo`. Con `px.modo=lazytime` remonta
  el NTFS con lazytime.
- `px.fase=revisa`: tras un corte, e2fsck del ext4 de dentro.
- `px.fase=falloc|lleno`: un archivo nuevo de 1 GB hecho con fallocate (y con ceros encima, «lleno»), ext4 dentro y a escribir.
- `banderas.py DISCO.img`: lee desde fuera la bandera de sucio de `$Volume` y si algún registro del MFT quedó a medias.
- `ciclo.sh NOMBRE MODO SEGUNDOS`: escribe, corta la luz (kill -9 de QEMU) a los SEGUNDOS, mira desde fuera y vuelve a arrancar para
  revisar; al final `ntfsfix -n`.

Uso: `BB=busybox-estatico ./armar.sh && ./mkdisco.sh base.img 4096 && NUCLEO=.../bzImage ./ciclo.sh n5 noatime 5`.
El BusyBox: el 1.37.0 con la configuración de Buildroot 2026.02.3 (`package/busybox/busybox.config`, sus parches) más
`sistema/board/rocola/busybox.fragment`, estático.

## Lo que salió (5-12-2026)

| prueba | líneas 7 sucias mientras escribía | Windows XP vería | e2fsck | ntfsfix -n |
|---|---|---|---|---|
| control (añadir a un archivo del NTFS y cortar) | sucia | **SUCIO** | — | — |
| 40 s escribiendo (unos 200 MB), sin corte | 0 de 78 | limpio | — | — |
| corte a los 2, 5, 9, 17 y 31 s (noatime) | 0 | limpio (las 5) | 0 errores | bien |
| corte a los 3, 8 y 20 s (lazytime) | 0 | limpio (las 3) | 0 errores | bien |
| archivo nuevo con fallocate solo / con ceros, 700 MB escritos | 0 / 0 | limpio | — | — |

Por el código de ntfs3 (6.12.47): el volumen se marca al crear, agrandar, borrar o renombrar un archivo, al escribir más allá de lo ya
escrito de un archivo (`i_valid`) y con fallocate; se limpia con el siguiente sync o al desmontar. Escribir dentro de lo ya escrito no lo
marca; sí reescribe el registro del MFT del archivo (la fecha), sin marcar el volumen.

Lo que NO prueba: un corte de luz de verdad en el SSD del A4 (QEMU con kill -9 pierde lo que estaba en la memoria del sistema de prueba,
no lo que estaba en la caché del propio disco: un sector a medio escribir no se puede imitar así), el NTFS hecho por Windows XP (este es
de mkntfs) y el A4.
