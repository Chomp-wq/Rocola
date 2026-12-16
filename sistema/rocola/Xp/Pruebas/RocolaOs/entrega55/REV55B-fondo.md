# REV55B-fondo (solo lectura): B21 ntfsck, B22 vigilante, B23 zram/MGLRU/PSI, B26, B24, B25, B27, B28
Codigo: c8e61264 contra b40712ac. No se cambio nada. Nada GRAVE (ni cobro doble, ni credito perdido, ni escritura en el NTFS marcado sin pasar por ntfsck).

## Hallazgos

1. MEDIO - B21, un disco grande que no acaba en el tope se revisa de cero en CADA arranque y retrasa la rocola hasta 10 minutos cada vez.
   initramfs/init:131-139 (ntfsck_paso), 72-110 (revisa). El tope es de 600 s por paso (-n, -a, -a, -n: hasta 40 min en el peor caso). Si
   «-n» (o «-a») se acaba por tiempo en un disco de cientos de GB, queda «NO quedo bien», se monta con force y en el siguiente encendido
   se repite igual, sin avanzar nunca (el marcador /revisado.X vive en la RAM del initramfs). El propio informe dice «sin probar con cientos de GB».
   Arreglo minimo: recordar el intento dentro de datos.img (ya montado al final) o en la linea de arranque y duplicar el tope en el siguiente
   encendido (hasta un maximo), o dejar que «-n» tenga un tope mayor que «-a»; y avisar en la pantalla del telefono «la revision no acabo».

2. MEDIO - B21, «timeout» solo manda TERM: un ntfsck pegado en una lectura que no regresa deja el arranque colgado para siempre y el vigilante, alimentado
   desde el mismo initramfs (init:26-30), nunca reinicia.
   init:133 `timeout "$TOPE" /bin/ntfsck`; el ciclo `while [ ! -s /ntfsck.rc ]` (135) no tiene otro limite. Un proceso en estado D (disco que se muere,
   justo el caso de B25) ignora TERM, el ciclo no sale y el watchdog sigue alimentado por el applet: congelado con luz verde.
   Arreglo minimo: `timeout -k 10 "$TOPE" ...` (o -s KILL) y un tope total del ciclo (p. ej. TOPE + 30 s); si pasa, tratarlo como «tope» y seguir al mount con force.

3. MEDIO - B21, un «-a» cortado por el tope o por un apagon deja el NTFS a medio arreglar y se monta con force de todos modos.
   init:95-100 y 56-62. «-a» salio «tope», o salio distinto de 0/1 dos veces: se pasa a force, y datos.img sigue escribiendose encima de un NTFS que
   ntfsck dejo a medias. Es igual al riesgo de antes (force), pero ahora es mas probable tocarlo. Un apagon DURANTE «-a» se probo (4 cortes en
   16 GB, quedaron bien), no con discos grandes. Sin arreglo seguro (ntfsck no tiene diario); lo minimo: si «-a» acabo en «tope», no montar con
   force: dejar la rocola con lo contenido (ya existe esa via: DatosContenida) y decirlo en el telefono. Hoy el aviso solo dice «NO quedo bien».

4. MEDIO-MENOR - B21, el caso «espejo desigual sin marca» puede repetirse en cada arranque.
   init:114-129 (espejo_distinto) y 80-90. Si ntfsck «-n» da 0 y el espejo del MFT sigue desigual (algo que ntfsck considera normal, p. ej. un
   disco escrito por XP con registros 0-3 cambiados y espejo atrasado), «-n» 0 -> igual se corre «-a» (el `case 0|1|4` incluye 0) y el espejo sigue
   igual: aviso grande, 3 pasadas y minutos, en cada encendido, para siempre. Arreglo: si no venia marcado y el primer «-n» sale 0, no correr «-a»,
   anotar en datos.img que ese espejo ya se miro (huella de los 4 KB) y no volver a revisarlo mientras no cambie.

5. MENOR - B21, ntfsck/otras revisiones usan `: > /revisado.X` (init:78) ANTES de saber si ntfsck sirve (arriba ya se comprueba -x), bien; pero
   `espejo_distinto` no mira la firma «NTFS    » del sector (bytes 3-10): en un FAT/ext4 los campos 11/13/48/56/64 pueden dar numeros plausibles. Hoy
   no hace dano porque despues `revisa` monta con ntfs3 -o ro y falla (return 1). Arreglo: comprobar la firma antes.

6. MENOR - B22, la afirmacion «busybox.fragment ya traia CONFIG_WATCHDOG=y» (INFORME fondo-sistema:115) es falsa: el fragment solo tiene TIMEOUT, BLKID, ACPID, NTPD.
   Si el applet viene del busybox.config base de Buildroot esta bien (lo probaron en QEMU con i6300esb, tanda-b22), pero conviene dejar
   `CONFIG_WATCHDOG=y` en busybox.fragment para no depender del valor por omision; si el applet falta, init:25-30 y S01vigilante no hacen nada
   (`watchdog: not found` va a /dev/null) y solo queda el renglon «esta placa no tiene vigilante»: el mensaje engañaria (diria que es la placa).

7. MENOR - B22, el vigilante no cubre un apagado atascado con el espacio de usuario vivo (el applet sigue picando). Ya lo cubre «poweroff -f» a los 30 s
   del boton (53); no hay nada que cambiar, solo no prometerlo en el informe.

8. MEDIO-MENOR - B23, la presion PSI puede subir el nivel a «borde» (YA, aunque suene algo) con 790 MB libres. rocola:vg_nivel (la funcion nueva): con
   menos de 800 MB libres (el nivel «aviso», normal en el A4 con rocola-xp de 1 GB) un `full avg10 >= 40` da nivel 4 y reabre/mata la rocola sin
   esperar el fin de cancion. Con lecturas de disco pesadas (copiar de la USB, bajar el paquete de portadas de 3,7 GB, ntfsck del siguiente arranque)
   el «full» de PSI sube por refallos de archivo, no solo por memoria. Los numeros son «de partida» (lo dice el comentario). Arreglo minimo: que la
   presion sola nunca pase de «critica» (3) (el borde exige tambien MemAvailable < VG_CRITICA), o exigir el nivel de presion en 2 lecturas seguidas (como los demas).

9. MENOR - B23, zram: `[ -n "$PRIMERA" ] && zram_pon` (rocola:898) deja el estado 1 cuando PRIMERA esta vacia; el script no usa `set -e`
   (comprobado), asi que no pasa nada. Con zram=0 despues de encendido no hay swapoff hasta reiniciar (documentado). Apagado de fabrica: bien.
   MGLRU (LRU_GEN_ENABLED=y) y PSI quedan ENCENDIDOS en el nucleo para todos: es lo decidido, pero cambia como el nucleo elige que tirar; sin medida en el A4.

10. MENOR - B25, falso aviso «respalda tu musica» con errores de sistema de archivos que no son del disco.
    RocolaOs.DiscoErrores.cs:~88-100 (Clasifica): cualquier renglon `ntfs3(sdaN):` o `EXT4-fs error (device loopN)` con prioridad 0-3 cuenta como
    error del disco. Un apagon deja errores de NTFS/ext4 (ntfs3 «Mark volume as dirty due to NTFS errors», EXT4-fs error al reparar) que no son
    del disco: el titulo diria «errores de lectura: respalda tu musica» 24 h en rojo (telefono y Ctrl+F3). Arreglo minimo: separar los contadores
    («errores del sistema de archivos») y poner el aviso rojo solo con I/O error, Buffer I/O error o ata exception; lo demas, ambar o solo bitacora.

11. MENOR - B25, el lector de /dev/kmsg ahora empieza desde el principio y no se detiene en EPIPE (bien: continue). Lee el anillo entero una vez al
    abrir (miles de registros, trivial). Cada registro de un dispositivo desconocido dispara `Asegura(true)` (lee /proc/mounts), como mucho cada
    minuto: bien. El resumen «al abrir» se repite en cada reapertura de la rocola con el mismo contenido (recuenta lo viejo): solo ruido.

12. MENOR - B27, el emparejado cuadros presentados/vistos se descuadra si `drmModePageFlip` falla (Kms.cs:245: else-if sin rama de fallo no llama Visto):
    `presentados` sube y `vistos` no, y desde entonces cada tecla se cuenta con el barrido del cuadro anterior (latencia de menos, hasta la siguiente
    reabierta). Solo en el caso raro del fallo; arreglo: llamar Visto(-1) en esa rama. Tambien `horaDelEvento` (TeclasLinux.cs:62) es un campo
    estatico sin candado leido por EntregaReal desde otros hilos (conciliacion/repeticion): como mucho una tecla con otra hora; solo estadistica.
    El resto de B27 (sin memoria por cuadro, delegados fijos, AlVerse nulo = igual que antes, formato de drm_event_vblank y reloj monotonico): bien.

13. MENOR - B28, la copia rapida de medida/ficha/huecos se escribe (con fsync) en el hilo que carga la tabla, despues de poner `cargada=true` (bien: nadie
    espera el cerrojo), pero en el ARRANQUE la primera vez escribe decenas de MB con `fs.Flush(true)` sobre el ext4 del loop a la vez que se lee el
    resto: ya se mide («copia rapida rehecha ... ms») en la bitacora; vigilar que no sume cortes del sonido. La validacion de la copia solo mira los
    primeros y los ultimos 4 KB del texto: igual que B17 (aceptado); un cambio en medio del texto con la misma medida y huellas de cabeza y cola
    no se detecta (sin consecuencias graves: la medida se rehace sola).
    Bien: tabla apagada con `tablas-rapidas=0`, little-endian, `sigueIgual`/`cambiosFuera` antes de renombrar, escritura aparte + rename,
    la compactacion borra la copia, mismo orden de diccionarios.

## Lo revisado y que esta bien
- B21: nunca escribe en la musica marcada salvo ntfsck (revisa lo marca, monta ro para leer volinfo, el instalador/ntfsck solo despues de «-n»); con el NTFS que no queda bien se monta con force como antes y los avisos dicen «sin revisar» (FORZADO borra NTFSCK_Q a «NO quedo bien»); el aviso grande y los segundos avanzan sin `sleep` en el mismo proceso; el marcador evita repetirlo en el mismo arranque; en sistema.txt solo se escribe con el disco montado sin force (init:~177-181), si no, dentro de datos.img. Candidatos sin UUID se miran primero en ro: no se revisa un NTFS ajeno (el de XP).
- B22: S01vigilante (3 intentos, pid en /run, TERM desarma con la «V», oom -1000), init lo para antes de switch_root y espera a que suelte /dev/watchdog; sin /dev/watchdog no hace nada.
- B23: zram apagado de fabrica, tamaño acotado 64-4096, lz4 antes de disksize, un solo swapon; el vigilante solo lee PSI con `read` (sin procesos), sin PSI como antes, al bajar quita 5 puntos.
- B24: temperatura solo lee 2 archivos cada 30 s en el latido, sin hilos nuevos; sin sensor, busca cada 10 min; sin limite no avisa; aviso tras 2 min y se queda 1 h; el campo nuevo del diario va al final (compatible con la 54). k10temp se carga una vez en el lanzador y falla en silencio.
- B26: nada usa rocola-spotify (Config.in, defconfig, rapida.sh, rocola-soloist, spotify): quedan solo comentarios y variables ROCOLA_SPOTIFY_* de otro uso. Quitado completo.
- Todo lo nuevo de esta parte va encendido de fabrica (temperatura, disco-errores, latencia-botones, tablas-rapidas): son automaticos (no cambian lo que se ve ni se oye), salvo los avisos rojos de B24/B25 que piden las decisiones del 15-12; con ROCOLA_OS apagado no corren.
