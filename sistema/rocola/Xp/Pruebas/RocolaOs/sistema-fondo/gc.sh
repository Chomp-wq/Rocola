#!/bin/bash
# (la 55, SF2 / B13) LA LIMPIEZA DE MEMORIA CON OTROS AJUSTES: la rocola entera (NativeAOT) fuera de pantalla, encerrada en 2 nucleos como el A4, con la biblioteca del banco
# (117 934 canciones en 8 432 discos, memoria/biblioteca.py) y un cliente que la maneja con ROCOLA_PULSA (memoria/pulsa.py: buscador, pared hojeada, disco, reposo con musica);
# a los N minutos lee de /run/rocola-vivo.txt lo que dice el programa de su limpieza (pausas, la mayor, cuantas de cada generacion, la memoria que ocupa) y de /proc su RSS
# mas alta. Se corre con las variables de la limpieza que se quieran probar (las mismas que pone el lanzador con gc_gen0_mb, gc_conserve y gc_heaps: DOTNET_GCgen0size,
# DOTNET_GCConserveMemory, DOTNET_GCHeapCount; en hexadecimal) y se compara con una sesion sin ellas. NO ES UNA PRUEBA DE BIEN/MAL.
#   BIB=carpeta-con-musica/ MIN=5 bash gc.sh aot:CARPETA NOMBRE [VAR=valor ...]       (deja T/NOMBRE/resumen.txt)
set -u
G=$(cd "$(dirname "$0")" && pwd); M="$G/../memoria"
T=${T:-/tmp/gc-medida}; BIB=${BIB:-/root/rocola-trabajo/v55/B/bib/musica}; MIN=${MIN:-5}; CPUS=${CPUS:-2,3}; RES=${RES:-1280x1024}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}; AL=${AL:-/root/rocola-trabajo/v55/B/alsa}
prog="${1:?uso: gc.sh aot:CARPETA NOMBRE [VAR=valor...]}"; nombre="${2:?falta el nombre}"; shift 2
RX=$(cd "${prog#aot:}" && pwd)/rocola-xp; [ "${prog#aot:}" = "$prog" ] && RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"
o="$T/$nombre"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"; cp -r "$DATOS0"/. "$o/datos"/; rm -rf "$o/datos/musica"; ln -s "$BIB" "$o/datos/musica"
printf 'agudos_mp3=1\ntono_parejo=1\nnivel_lufs=-24\nluna_camino=1\nnebulosas=0\n' > "$o/datos/rocola_os.txt"
printf 'pcm_type.reloj { lib "%s/libasound_module_pcm_reloj.so" }\npcm.reloj { type reloj  registro "%s/registro.txt" }\n' "$AL" "$o" > "$o/alsa.conf"
PULSA=$(python3 "$M/pulsa.py" "$BIB" "$MIN") || exit 1
( cd "$o/datos" && exec taskset -c "$CPUS" env ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
   ROCOLA_PANTALLA=fuera:$RES ROCOLA_PULSA="$PULSA" ROCOLA_CAPTURA_SALE=0 TZ=America/Mexico_City ROCOLA_OS=1 ROCOLA_RAM_MB=2442 \
   MALLOC_ARENA_MAX=2 MALLOC_MMAP_THRESHOLD_=262144 MALLOC_TRIM_THRESHOLD_=1048576 \
   ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 "$@" $RX > "$o/salida.txt" 2>&1 ) &
P=$!; pico=0; t0=$(date +%s)
while kill -0 $P 2>/dev/null && [ $(( $(date +%s) - t0 )) -lt $(( MIN * 60 )) ]; do
	sleep 5; r=$(awk '/^VmRSS:/ {print int($2/1024)}' /proc/$P/status 2>/dev/null); [ -n "$r" ] && [ "$r" -gt "$pico" ] && pico=$r
done
cp "$o/run/rocola-vivo.txt" "$o/vivo.txt" 2>/dev/null
kill -TERM $P 2>/dev/null; for i in $(seq 1 40); do kill -0 $P 2>/dev/null || break; sleep 1; done; kill -KILL $P 2>/dev/null; wait $P 2>/dev/null
{ echo "sesion $nombre ($MIN min, nucleos $CPUS, $*): RSS mas alta $pico MB"
  grep -E '^(mem_gc_pausas_ms|mem_gc_pausa_max_ms|mem_gc_cuantas|mem_gc_por_min|mem_gc_monton_mb|mem_gc_comprometida_mb|mem_rss_mb|biblioteca|canciones)=' "$o/vivo.txt" | tr '\n' ' '; echo; } | tee "$o/resumen.txt"
