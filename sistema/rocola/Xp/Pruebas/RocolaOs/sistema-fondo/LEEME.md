# El sistema y el fondo (la 55, encargo SF): lo que se puede probar en el A4

Nada de esto cambia lo que se ve ni lo que se oye. Las cuatro claves van en `/rocola/datos/xp/rocola_os.txt` (sin mando en pantalla; se escriben a mano desde la consola de
mantenimiento o con la pagina del telefono -Archivos-), las lee el LANZADOR (`usr/bin/rocola`) cada vez que abre la rocola, la bitacora dice lo puesto, y valen al reabrir la
rocola (Ctrl+F3 -> Equipo -> «Reabrir la rocola ahora»). De fabrica no cambia nada.

| clave | que hace | de fabrica |
|---|---|---|
| `cpu_gobernador=performance\|schedutil\|ondemand` | el gobernador de frecuencia de cada nucleo (el nucleo trae los tres desde la 55; `/sys/devices/system/cpu/cpuN/cpufreq/scaling_governor`) | performance (como hoy: siempre a toda velocidad) |
| `mesa_glthread=1` | el controlador de la tarjeta de Mesa en otro hilo (variable `mesa_glthread=true`) | 0 |
| `gc_gen0_mb=N` (1 a 512) | `DOTNET_GCgen0size`: el presupuesto de la generacion 0 de la limpieza de memoria | sin poner |
| `gc_conserve=N` (1 a 9) | `DOTNET_GCConserveMemory`: compacta mas para ocupar menos | sin poner |
| `gc_heaps=N` (1 a 16) | `DOTNET_GCHeapCount`: los hilos de la limpieza (el A4 tiene 2 nucleos) | sin poner |
| `loop_directo=0` | apaga la E/S directa de los loop (`RocolaOs.LoopDirecto.cs`, de fabrica ENCENDIDA) | encendida |

## Como probarlas en el A4

1. Con la rocola abierta y quieta (reposo con musica), en la consola de mantenimiento: `sh mide-a4.sh 5 base` (5 minutos; deja `/rocola/datos/medida-a4-base.txt`).
2. Poner UNA clave, reabrir la rocola, esperar 2 minutos y `sh mide-a4.sh 5 ETIQUETA`; ademas el «Diagnostico completo» de Ctrl+F3 -> Equipo (p50, p95, p99 y el maximo del cuadro).
3. Un ajuste solo se queda si baja el procesador (ticks por minuto) o las pausas de la limpieza sin subir la memoria (RSS) y sin tirones ni cortes del sonido (la bitacora:
   «CORTE DE LA TARJETA», `hueco_max_ms` de rocola-vivo.txt). El gobernador: mirar sobre todo los cortes del sonido con la frecuencia bajando (`scaling_cur_freq`).
4. Para volver: borrar la clave (o ponerla en su valor de fabrica) y reabrir.

`gc.sh` (aqui, en esta carpeta) hace la misma comparacion de la limpieza de memoria en una maquina de pruebas, pero NO sirve para decidir el A4: el presupuesto de la generacion 0 sale del tamano
de la cache del procesador y de los nucleos, y las cuentas de aqui (otra cache, otra carga) no se pasan al A4.
