# ¿Se puede poner la E/S directa a los loop de datos.img y sistema.img? (14-12-2026, la 55, SF1 / B11)

`datos.img` y `sistema.img` van por loop (`losetup`, `initramfs/init`) sin E/S directa: lo que se lee queda dos veces en la memoria (la caché del
archivo dentro del NTFS y la del ext4 de dentro). `LOOP_SET_DIRECT_IO` (ioctl 0x4C08) hace que el loop lea y escriba el archivo sin pasar por la
caché del archivo; queda solo la del ext4. El BusyBox del sistema no trae `losetup --direct-io` y el init no tiene otra herramienta, así que la
pone la propia rocola (corre como root; `RocolaOs/RocolaOs.LoopDirecto.cs`, función `loop_directo`, a los 20 s de abrirse, de fondo).

La prueba (`prueba.sh`, en QEMU con el núcleo de la rocola, el `bzImage` publicado de sistema-54: ntfs3 de 6.12; el `init` del repositorio tal cual; `loopdio.c`
pone la E/S directa y dice los flags; reusa armar.sh, mkdisco.sh, corre.sh de `../ntfs-limpio`):

    NUCLEO=.../bzImage BB=busybox-estatico W=carpeta-de-trabajo bash prueba.sh arma mem0 mem1 corte1 corte2 corte3

## Lo que salió (14-12-2026)

| prueba | sin E/S directa | con E/S directa |
|---|---|---|
| ntfs3 admite el ioctl | — | sí: `SET_DIRECT_IO(1)=0`, flags=16 («directo»), `/sys/block/loop1/loop/dio` = 1 |
| caché tras escribir 400 MB dentro y sync | 808 MB | 402 MB |
| caché tras soltarla y leer los 400 MB | 802 MB | 401 MB |
| caché de la segunda lectura | 802 MB | 401 MB |
| NTFS durante la prueba (línea 7 de volinfo) | limpio | limpio |
| corte de luz (kill -9 de QEMU) a los 3, 9 y 20 s escribiendo | (ntfs-limpio: limpio) | limpio las 3 (volinfo 0 sucias; `$Volume` limpio visto desde fuera; e2fsck 0 errores; ntfsfix -n bien) |

Lo que ahorra: la mitad de la caché de lo que se lee/escribe de datos.img (aquí 400 MB menos por cada 400 MB tocados; en el bar, lo aprendido que se lee: tablas,
bitácoras, portadas guardadas, casillas listas). La cuenta máxima es la de lo que quepa en la caché: sin swap y con 2 442 MB, cada MB que no se duplica es memoria libre
para lo demás. Lo que cuesta: escribir va directo al disco (el fsync no espera menos ni más; la caché de escritura del ext4 de dentro sigue). En QEMU (disco IDE
emulado, sin KVM) el ciclo de escrituras de la prueba dio 66 vueltas en 5 s contra 141 sin directa: ese número es de la emulación, no del SSD del A4; en el A4 hay que
mirar que la bitácora y los guardados no se atrasen.

Lo que NO prueba: un corte de luz de verdad (QEMU con kill -9 no pierde la caché del disco), el A4 y su SSD, `sistema.img` por loop (solo se probó datos.img; el mecanismo
es el mismo y la rocola lo pone también a `/`).
