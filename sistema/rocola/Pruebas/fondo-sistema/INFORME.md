# La 55, lo de fondo del sistema: B21, B22, B23 y B26 (rama claude/55-fondo-sistema)

Rama `claude/55-fondo-sistema`, desde `30511ba5` de `claude/modest-carson-fa2v2n`. Un commit por punto (B21, B22, B23, B26) y uno con
estas pruebas y este informe. **No se lanzó ningún flujo de GitHub Actions**: la compilación completa la pide el dueño. Todo se probó en
QEMU (sin KVM) con un núcleo 6.12.47 y un BusyBox 1.37.0 compilados aquí (ver «Cómo se probó»).

| Punto | Qué | Probado en QEMU | Queda para el A4 |
|---|---|---|---|
| B21 | ntfsck en el initramfs: el disco de la música marcado por un apagón se revisa sin Windows XP | 17 cortes escribiendo (1, 4 y 16 GB) + 10 cortes a media revisión: 25 quedaron bien solos, la música intacta | el tiempo con cientos de GB |
| B22 | el vigilante del chipset (sp5100_tco), alimentado por BusyBox | congelado: 3 de 3 reinicios solos a los ~60 s; apagado, reinicio y botón de la 53: 0 reinicios del vigilante | que la placa lo tenga encendido |
| B23 | zram (apagada de fábrica), MGLRU, PSI; el vigilante de la memoria lee la presión | sin zram llega a 928 MB pedidos (4 de 4); con zram a 1440 MB (4 de 4), en 1 GB de RAM | encender zram y medir cortes del sonido |
| B26 | fuera rocola-spotify | el defconfig ya no pide Rust | nada |

---

## B21. Revisar el disco de la música sin Windows XP

### Qué se hizo (archivo y línea)

- `sistema/package/ntfsprogs-plus/` (nuevo): el borrador de `Pruebas/Disco/ntfsck-borrador` hecho paquete.
  - `ntfsprogs-plus.mk`: se baja **con git** (`NTFSPROGS_PLUS_SITE_METHOD = git`, commit `3fe8904`). Buildroot arma con eso un
    `ntfsprogs-plus-3fe8904…-git4.tar.gz` que sale siempre igual, así que el hash se pudo calcular (el borrador lo tenía PENDIENTE: GitHub
    no da un .tar.gz estable de un commit). Lo demás como el borrador: autoreconf, sin libgcrypt (el m4 falso), solo `libntfs` y `ntfsck`,
    instala `/usr/sbin/ntfsck`.
  - `ntfsprogs-plus.hash`: `40ffc251…cb9` del .tar.gz, más COPYING (GPL v2) y COPYING.LIB (LGPL). Comprobado con una descarga desde cero
    con Buildroot 2026.02.3: `make ntfsprogs-plus-source` → «OK (sha256: 40ffc25…)» (659 158 bytes).
- `sistema/Config.in:11-12`: el menú del paquete.
- `sistema/configs/rocola_a4_defconfig:123-125`: `BR2_PACKAGE_NTFSPROGS_PLUS=y`.
- `sistema/board/rocola/post-build.sh:40-44`: copia `ntfsck` al initramfs (solo pide libc, que ya va). Sin él, el init sigue como hoy.
- `sistema/board/rocola/initramfs/init`:
  - `monta()` (línea 55): 1) monta normal; 2) si no puede, `revisa` y vuelve a montar normal; 3) si nada, `force` como hoy.
  - `TOPE` (línea 68): el tope de cada paso de ntfsck, `rocola.ntfsck_tope=` en la línea del núcleo; de fábrica 600 s.
  - `revisa()` (línea 70): solo si el NTFS está marcado (línea 6 de `/proc/fs/ntfs3/<disco>/volinfo` tras un montaje de solo lectura),
    una vez por disco y por arranque. Aviso grande en amarillo: «Revisando el disco de la música… no apagues» (línea 81) y un contador de
    segundos. Primero `ntfsck -n`; `ntfsck -a` solo si sale 0 o 1 (o el caso del espejo, abajo). Si sale 4, 8 o se acaba el tiempo, **no se
    escribe nada**: monta con force y queda el aviso rojo del teléfono que ya existe.
  - `ntfsck_paso()` (línea 107): corre ntfsck con `timeout` (BusyBox: 143 si se acaba el tiempo → «tope») y deja la salida.
  - Línea 155: si quedó bien, el renglón en `sistema.txt` del disco con lo que dijo ntfsck.
  - Líneas 416-422: la bitácora (`rocola_actualizaciones.txt`) y la salida entera en `/rocola/datos/rocola_ntfsck.txt` (la última).
  - El renglón dice, por ejemplo: «el disco de la musica venia marcado (un apagon) y se reviso sin Windows XP: ntfsck -n salio 4 (solo el
    espejo del MFT), ntfsck -a salio 1 en 7 s; quedo bien», o «… NO quedo bien: no se escribe en el disco de la musica, falta que Windows
    XP lo revise».

### Una decisión que no es la regla al pie de la letra (pide tu visto bueno)

La regla era «primero `-n`, y solo si sale 0 o 1, `-a`». Medido en QEMU, **así nunca se arreglaría un apagón de verdad**: `ntfsck -n`
cuenta como «sin arreglar» todo lo que arreglaría, y tras un corte con ntfs3 escribiendo sale **4 en todos los casos** (27 de 27 en la
tanda, 10 de 10 en la muestra de antes). En 25 de esos 27, lo único que encuentra es **una sola cosa**: el espejo del MFT (`$MFTMirr`, una
copia de los primeros registros del MFT) no es igual al MFT. Se arregla copiando el MFT al espejo; no toca carpetas ni archivos.

Por eso, en `revisa()` (líneas 89-97): un 4 de `-n` **cuyo único hallazgo es el espejo del MFT** cuenta como 1 y pasa a `-a`. Cualquier otro
hallazgo (índices de carpetas, archivos huérfanos), un 8 o el tope: no se toca, force y Windows XP, como pide la regla. Si prefieres la
regla al pie de la letra, es quitar la línea 95 (el disco entonces casi siempre se queda esperando a XP, como hoy).

### Las pruebas (tanda-b21.sh → resultados-b21.txt)

Discos NTFS hechos con mkntfs (disco.sh) con la carpeta de Rocola OS y música de mentira: 1 GB con 3 000 archivos, 4 GB con 12 000 y
16 GB con 40 000. Cada ciclo (ciclo.sh): arranca escribiendo sin parar en el NTFS (archivos nuevos, renglones, renombres, borrados) →
**corte de luz** (`kill -9` de QEMU) a los K s → desde fuera, qué dice `ntfsck -n` → arranca con el init del repositorio → cómo quedó (la
marca, si montó con force, la bitácora, `ntfsck -n` desde fuera y la suma md5 de cada archivo de música).

**Cortes a media escritura: 17** (1 GB: K = 2, 3, 4, 5, 6, 8, 10, 12 s; 4 GB: 2, 4, 6, 8, 10; 16 GB: 3, 6, 9, 12).
- 15: solo el espejo → `-n` 4, `-a` 1 → montó **sin force**; después `-n` 0 y **0 archivos de música distintos**.
- 1 (1 GB, K=6): además del espejo, una entrada de carpeta y un huérfano → **no se tocó**, montó con force, aviso rojo, «NO quedo bien…
  falta que Windows XP lo revise» en la bitácora. Lo que debe pasar.
- 1 (4 GB, K=6): el corte dejó el NTFS **sin la marca** pero con el espejo desigual. El init no revisa (no está marcado) y monta normal,
  igual que hoy. El espejo queda desigual hasta la siguiente revisión (de ntfsck tras otro apagón, o el chkdsk de XP). ntfs3 no lo mira.
- (En esos dos casos el «música: N distintos» de resultados-b21.txt no es real: ntfs-3g, con el que se compara desde fuera, no monta un
  NTFS con el espejo desigual. ciclo.sh ya lo dice así.)

**Cortes a media revisión: 10 intentos** (16 GB: 8; 4 GB: 2), un segundo corte de luz 1 a 5 s después de que empieza `ntfsck -a`.
- 6 cayeron a media revisión. En los 6, desde fuera `-n` ya daba 0 (el espejo se arregla primero). Al arrancar otra vez: 3 veces el NTFS
  seguía marcado → `-n` 0, `-a` 0 (quita la marca) en 8 s → bien; 3 veces ya estaba limpio → arranque normal.
- 4 acabaron antes del segundo corte.
- En los 10: después `-n` 0 y **0 archivos de música distintos**.

Tiempo de la revisión entera (los dos pasos) en QEMU: 1 GB, 1-2 s; 4 GB, 4 s; 16 GB con 40 000 archivos, 6-8 s. Depende sobre todo de
cuántos archivos (registros del MFT), no del tamaño.

### Lo que pide la compilación completa
- Bajar ntfsprogs-plus por git (GitHub, ya comprobado) y compilarlo: autoreconf, sin dependencias nuevas aparte de host-pkgconf. No se
  compiló dentro de Buildroot aquí (pide toda la cadena de herramientas); sí igual fuera (`configure --disable-ldconfig --disable-static`,
  `make -C libntfs`, `make -C src ntfsck`): sale bien.
- El initramfs crece lo que pese ntfsck (aquí, estático y sin símbolos, 1,3 MB; dinámico será menos).

---

## B22. Que nunca se quede congelada del todo (el vigilante)

### Qué se hizo
- `sistema/board/rocola/linux.fragment:105-118`: `WATCHDOG`, `WATCHDOG_CORE`, sin `NOWAYOUT` (se puede desarmar), `WATCHDOG_SYSFS` (para
  leer `bootstatus`), **`SP5100_TCO`** (el temporizador TCO del FCH «Hudson» de AMD de la placa FM2 del A4) e **`I6300ESB_WDT`** (solo para
  QEMU; en el A4 no hay ese aparato y no hace nada).
- `sistema/board/rocola/initramfs/init:20-33`: si hay `/dev/watchdog`, lo alimenta el applet `watchdog` de BusyBox **desde el arranque**
  (`-T 60 -t 10`: el chipset reinicia si pasan 60 s sin alimentarlo; se alimenta cada 10 s), con `nice -20` y `oom_score_adj -1000`. Así
  cubre también la revisión de ntfsck (B21) y el agrandado de datos.img, que pueden tardar minutos. `-F` en el fondo para saber su número:
  el BusyBox de Buildroot no deja archivo .pid.
- `init:425-438`: en la bitácora, un renglón cuando cambia («el vigilante (watchdog) esta puesto: …» / «esta placa no tiene vigilante …:
  sigue sin el»; se guarda en `/rocola/datos/.vigilante`) y uno cuando el arranque anterior acabó en un reinicio suyo («la rocola se habia
  quedado congelada: el vigilante (watchdog) la reinicio sola»: `bootstatus` con el bit 32).
- `init:465-470`: antes de `switch_root` se para (con SIGTERM escribe la «V» y lo desarma) y se espera a que suelte el aparato.
- `sistema/board/rocola/rootfs_overlay/etc/init.d/S01vigilante` (nuevo): lo vuelve a armar en el sistema (`start`, línea 14, tres intentos)
  y lo desarma al apagar (`stop`, línea 28). rcK va al revés, así que es lo **último** que se para. Si el apagado se atora, el núcleo lo
  para solo en `reboot`/`poweroff` (sp5100_tco e i6300esb lo piden), así que el cierre de la 53 (`poweroff -f` a los 30 s) sigue igual.
- **El núcleo** crece 45 056 bytes con B22 y B23 juntos (bzImage de la base 7 558 144, el de esta rama 7 603 200; la misma config de prueba).
- **BusyBox no cambia**: `busybox.fragment` ya traía `CONFIG_WATCHDOG=y`.
- Sin `/dev/watchdog` (la placa no lo tiene o el BIOS lo dejó apagado: sp5100_tco no se registra), no se arranca nada y queda el renglón.

### Las pruebas (tanda-b22.sh; QEMU con `-device i6300esb -watchdog-action reset`, sin salir al reiniciar)
| Prueba | Qué se hace | Arranques | Resultado |
|---|---|---|---|
| congela | a los ~7 s, `kill -STOP` al que alimenta al vigilante (el resto sigue vivo: «sigo vivo» cada 5 s) | 4 en 230 s | **3 reinicios del vigilante**, cada uno ~60 s después del congelado; tras cada uno `bootstatus=32` y el renglón en la bitácora |
| apaga | `poweroff` normal a los 20 s | 1 | QEMU acaba; **0 reinicios** |
| reinicia | `reboot` normal a los 20 s; en el 2.º arranque, `poweroff` | 2 | el reinicio pedido y nada más; **0 reinicios** del vigilante |
| boton | el guion del botón de la 53 con un guion de parada que se atora para siempre | 1 | se apaga ~30 s después con `poweroff -f`; **0 reinicios** |

En cada arranque: «i6300ESB timer; timeout=60 s; estado=active; lo alimenta con nice -20 y oom -1000».

### Lo que pide la compilación completa
- Solo el núcleo (el fragmento) y el guion nuevo en el overlay. El núcleo de prueba (la config de Buildroot `board/pc/linux.config` +
  `linux.fragment`) compila y todas las opciones quedan como pide el fragmento.

---

## B23. Memoria de reserva comprimida (zram), MGLRU y PSI

### Qué se hizo
- `sistema/board/rocola/linux.fragment:122-137`: `SWAP`, `ZSMALLOC`, `ZRAM` con lz4 (`ZRAM_BACKEND_LZ4`, `ZRAM_DEF_COMP_LZ4`),
  `LRU_GEN` + `LRU_GEN_ENABLED` (MGLRU encendido) y `PSI` (encendida).
- `sistema/board/rocola/rootfs_overlay/usr/bin/rocola`:
  - `zram_pon()` (línea 144) y su llamada (línea 807, una vez por encendido): **solo con `zram=1`** en `/rocola/datos/xp/rocola_os.txt`
    (donde están las demás claves del lanzador; de fábrica no está, o sea 0). Tamaño `zram_mb=` (64 a 4096; de fábrica 1024), lz4,
    `mkswap` y `swapon`. Un renglón en la bitácora: «[zram] memoria de reserva comprimida puesta: 1024 MB con lz4 …» o por qué no se pudo.
  - El vigilante de la memoria (líneas 494-511, `vg_nivel` en 533, la lectura en 685): si existe `/proc/pressure/memory` lee `some avg10`
    y `full avg10` con `read` (sin procesos nuevos). Con **menos de 800 MB libres** la presión puede **subir** el nivel: some ≥ 10 aviso;
    full ≥ 10 o some ≥ 30 alta; full ≥ 20 crítica; full ≥ 40 al borde; al bajar, 5 puntos de margen (línea 716). **Nunca lo baja**: el nivel
    es el mayor entre lo de siempre (MemAvailable y lo que ocupa rocola-xp) y la presión. Sin PSI, todo como hoy. Los renglones de la
    bitácora llevan la presión («…; presion de la memoria (10 s): 35 % alguno, 0 % todos») y `/run/rocola-vigilante.txt` dos claves más
    (`presion_memoria_some`, `presion_memoria_full`, al final).
  - Los números de la presión son de partida: se afinan con el A4.
- `RocolaOs.Memoria*.cs` **no se tocó**: solo mide y lo dibuja; quien decide es el lanzador. Además la rama de fondo-programa toca esos
  archivos (ver «Choques»).
- `sistema/rocola/Pruebas/Lanzador`: caso nuevo `presion` (PSI fingida en `/tmp/psi`) y los casos de la memoria apuntan a ese archivo, para
  que no dependan de la presión de la máquina de pruebas (`/proc/pressure` es de toda la máquina aunque sea otro espacio de procesos).

### Las pruebas
**En QEMU** (tanda-b23.sh; 1 GB de RAM, 2 núcleos; `memoria.c` pide memoria de a 32 MB con datos que se comprimen como algo real, mitad
al azar, y mide la presión y el peor retraso de un hilo que duerme 10 ms, como el del sonido). zram se enciende con la `zram_pon` del
lanzador de verdad (sacada con sed).

| | Corridas | Llegó a | Swap usada al final | Presión al final (some/full) | Peor retraso del hilo de 10 ms |
|---|---|---|---|---|---|
| sin zram | 4 | 928 MB → el núcleo la mata (OOM) | 0 | 0 / 0 | 1-2 ms |
| con zram (1 GB, lz4) | 4 | 1440 MB → OOM con zram llena | 1023 MB | 55 / 54 % | 15-20 ms (al final) |

Con zram, paso a paso (corrida 1): 960 MB pedidos, 35 MB a zram, presión 0; 1088 MB, presión 19 %; 1184 MB, 31 %; 1248 MB, 40 %;
1440 MB, 55 %. Sin zram la presión no sube: no hay nada que mover y el núcleo mata enseguida.

Una corrida sin zram de antes de la tanda (la primera, **sin vigilante**) se quedó pegada con 896 MB pedidos: ni OOM ni nada en 10 min,
hasta el tope de la prueba. En las 4 de la tanda (con el vigilante puesto) no volvió a pasar.

**Prueba del lanzador** (`Pruebas/Lanzador`, con un `target` armado aquí con mi BusyBox y las bibliotecas de esta máquina):
- `presion memoria cuelguemem vigsleep`: **34 bien, 0 mal** (el caso `presion`: 7 de 7).
- Todos los casos: 210 bien; 5 mal, todos en `actualiza`, que pide el curl y el jq del sistema compilado. La base (`30511ba`) da los mismos
  5 mal en esta máquina.
- `ash -n` de `usr/bin/rocola`, `initramfs/init` y `S01vigilante` con BusyBox 1.37: bien.

### Algo para pensar antes de encender zram en el A4
Con zram encendida, MemAvailable baja casi a 0 en cuanto empieza a comprimir (en QEMU, 8-10 MB libres desde los 960 MB pedidos) aunque
aún quede mucho sitio en zram. El vigilante de hoy mira MemAvailable, así que con zram encendida llegaría a «al borde» antes de tiempo y
reabriría la rocola aunque zram aún aguantara. Con zram apagada de fábrica no pasa nada; si al medir en el A4 conviene encenderla, el
vigilante tendría que contar también lo libre de zram (o fiarse más de la presión).

### Lo que pide la compilación completa
- Solo el núcleo. `mkswap`, `swapon` y `swapoff` ya están en el BusyBox del sistema (no hace falta tocar busybox.fragment; `swapon -p`
  no está, y no se usa).

---

## B26. Quitar rocola-spotify

- Fuera `BR2_PACKAGE_ROCOLA_SPOTIFY=y` de `configs/rocola_a4_defconfig` (y el comentario que decía que se quedaba para la fase 11), la
  línea de `sistema/Config.in` y la carpeta `sistema/package/rocola-spotify/` (`external.mk` toma los paquetes con un comodín: no cambia).
- **Cuánto pesaba**: en el sistema 54, `/usr/bin/rocola-spotify` mide **7 652 840 bytes** (7,3 MB; 3,0 MB con gzip -9). Y era **lo único
  que pedía Rust** (`host-rustc`) en la compilación completa: sin él, el defconfig ya no lo pide (comprobado con `make rocola_a4_defconfig`).
  OpenSSL sigue, porque el defconfig lo pide para curl.
- `git grep`: nada más lo usa. `rapida.sh`, `compila.sh`, `post-build.sh` y los guiones del sistema no lo nombran; en
  `.github/workflows/rocola-sistema.yml:67` solo hay un comentario que lo pone de ejemplo (no se tocó: es de los flujos). Lo nombran también
  `sistema/rocola/Motor/Spotify.cs` (la consola retirada), `herramientas/prueba-spotify-windows*` (copias, no lo enlazan) y varios .md.
- Su código fuente, `sistema/rocola-spotify/` (106 KB), **se queda** como referencia: no se compila. Si lo quieres fuera también, es borrar
  esa carpeta.

---

## Cómo se probó (para repetirlo)

Nada se bajó de buildroot.org ni de kernel.org (no abren desde aquí): Buildroot 2026.02.3 y Linux 6.12.47 con git desde GitHub, BusyBox
1.37.0 de archive.ubuntu.com (sha256 igual al de Buildroot). De la publicación sistema-54 se bajaron bzImage, initrd.gz y sistema.img.gz
(solo para medir rocola-spotify: sus programas son para Piledriver).

- **Núcleo**: `board/pc/linux.config` de Buildroot + `linux.fragment` (`merge_config.sh -m`, `olddefconfig`), `make bzImage`. Todas las
  opciones del fragmento quedan como pide.
- **BusyBox**: la configuración de Buildroot + sus 14 parches + `busybox.fragment`, estático.
- **ntfsck**: ntfsprogs-plus `3fe8904`, estático, para el initramfs de prueba.
- `armar.sh`: el initramfs de prueba con el **init del repositorio tal cual** + BusyBox + ntfsck + e2fsck, y un sistema de prueba (BusyBox
  init, rcS/rcK de Buildroot, `S01vigilante` y `usr/bin/rocola` del repositorio, el guion del botón de la 53, `sistema-prueba.sh` como
  S98 y `memoria`). `disco.sh` hace el disco NTFS con mkntfs. `corre.sh` arranca QEMU y corta la luz. `sistema-prueba.sh` hace cada
  prueba (`px.fase=escribe|ve|vigila|memoria`). Las tandas: `tanda-b21.sh`, `tanda-b22.sh`, `tanda-b23.sh`.
- Los discos (de hasta 16 GB) y las salidas de QEMU no se suben (`.gitignore`).

## Lo que no se hizo, y por qué
- **No se compiló el sistema completo** ni se lanzó ningún flujo: lo pide el dueño.
- **ntfsprogs-plus no se compiló dentro de Buildroot** (pide la cadena de herramientas entera); sí la descarga y el hash con Buildroot, y la
  compilación igual fuera.
- **RocolaOs.Memoria*.cs no se tocó** (ver B23).
- **AGENTS.md y PENDIENTE.md no se tocaron**, para no chocar con las otras ramas de la 55; lo de aquí va en este informe.
- **El código de rocola-spotify** (`sistema/rocola-spotify/`) se dejó (ver B26).

## Choques posibles al juntar
- `sistema/board/rocola/rootfs_overlay/usr/bin/rocola`: la rama `claude/55-fondo-programa` (aún no subida cuando se escribió esto) también
  lo toca (para cargar k10temp). Aquí cambian: `zram_pon` (antes de «EL ARRANQUE, UN RENGLON POR ENCENDIDO»), su llamada (después de
  `cpu_gobernador; mesa_glthread_clave; gc_claves`) y el vigilante de la memoria (`vg_nivel`, `vg_mem`, `vg_estado`, `vigila`). Si chocan,
  quedan los dos.
- `sistema/rocola/Pruebas/Lanzador/dentro.sh` y `prueba.sh`: un caso nuevo al final y la lista de casos.
- `linux.fragment`: dos bloques al final; si otra rama agrega al final, quedan todos.

## Lo que queda por probar en el A4
1. **El vigilante**: que salga `sp5100_tco` en el arranque y el renglón «el vigilante (watchdog) esta puesto: SP5100 TCO timer». Si dice
   «esta placa no tiene vigilante», puede estar apagado en el BIOS. Una prueba segura: `kill -STOP` al `watchdog` (en `/run/vigilante.pid`)
   y ver que se reinicia sola al minuto, y que el siguiente arranque lo apunta.
2. **ntfsck con el disco de verdad** (cientos de GB): cuánto tarda la revisión (en QEMU, 8 s con 40 000 archivos). Si pasa de 10 min, el
   tope (`rocola.ntfsck_tope=`) lo deja como hoy.
3. **zram**: encenderla (`zram=1`) y medir si con la memoria apretada hay cortes del sonido; antes, ver lo del vigilante y MemAvailable (B23).
4. **La presión**: ver en la bitácora qué presión hay cuando la memoria se aprieta de verdad y afinar los números (aviso 10, alta 10/30,
   crítica 20, borde 40).
