#!/bin/bash
# EL SONIDO CON LA MAQUINA CARGADA (5-12-2026, la 48.1: «a veces la rocola se traba a media cancion» con el A4). Fuera de pantalla y sin sonido de
# verdad (la tarjeta de prueba con reloj, Pruebas/Windows/alsa/reloj.c, que se queda sin nada -XRUN- como una de verdad si no le escriben a
# tiempo), la rocola entera (ROCOLA_OS=1, como en el bar) encerrada en 2 nucleos (taskset; el A4 tiene 2) con:
#   - la pantalla a 1280x1024 dibujada POR PROCESADOR (llvmpipe, con 2 hilos): mucho mas pesada que la tarjeta del A4;
#   - dos bucles que no paran (nice 0) en esos mismos 2 nucleos: «los 2 nucleos ocupados»;
#   - 8 canciones de 60 s sin medir (la medida de fondo trabaja toda la prueba) con su letra en el MP3 (la letra del cielo se hornea);
#   - las flechas cada 0,4 s (alguien eligiendo: la pared cambia de pagina) y 6 canciones en la cola.
# Dos vueltas iguales: «sin» (ROCOLA_SN_TIEMPO_REAL=0: el hilo del sonido en nice -16, como hasta la 48) y «con» (tiempo real, SCHED_FIFO 10).
# Lo que se compara: los XRUN de la tarjeta (registro.txt), los «CORTE DE LA TARJETA» y «CORTE DE UNA FUENTE» de la bitacora, el mayor atraso
# del motor (hueco_max_ms de rocola-vivo.txt) y su parte de recoleccion de memoria (hueco_max_gc_ms), y lo que dijo del tiempo real.
#   bash carga.sh PROGRAMA [sin con] (PROGRAMA: carpeta con rocola-xp.dll, o aot:CARPETA)
#   SEG (100) BUFER (200 ms) NUCLEOS (0,1) BUCLES (2) W (/root/rocola-trabajo/s481/carga) EXTRA («VAR=valor ...» para el programa, p. ej.
#   DOTNET_gcServer=1)
# Necesita SCHED_FIFO permitido (root); si no, «con» queda en nice -20 y lo dice.
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: carga.sh PROGRAMA [sin con]}"; shift
vueltas="${*:-sin con}"
SEG=${SEG:-100}; BUFER=${BUFER:-200}; NUCLEOS=${NUCLEOS:-0,1}; BUCLES=${BUCLES:-2}
W=${W:-/root/rocola-trabajo/s481/carga}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
mkdir -p "$W"
export ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7
export ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_RED_PRUEBA=0

AC="$W/alsa"; mkdir -p "$AC"
[ -f "$AC/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AC/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
M=$W/musica
if [ ! -f "$M/Prueba Carga/Disco Uno/08 cancion 8.mp3" ]; then
  mkdir -p "$M/Prueba Carga/Disco Uno"
  for i in 1 2 3 4 5 6 7 8; do
    f=$((200 + i * 70))
    ffmpeg -hide_banner -loglevel error -y -f lavfi -i "anoisesrc=color=pink:sample_rate=44100:duration=60:amplitude=0.25" -f lavfi -i "sine=frequency=$f:sample_rate=44100:duration=60" \
      -filter_complex "[0][1]amix=inputs=2,volume=6dB" -ac 2 -c:a libmp3lame -b:a 192k \
      -metadata title="cancion $i" -metadata artist="Prueba Carga" -metadata album="Disco Uno" \
      -metadata lyrics="Primer renglon de la cancion $i que se canta despacio
Segundo renglon con mas palabras para hornear la letra
Tercer renglon que sigue sonando en el cielo de la rocola
Cuarto renglon y el ultimo antes del coro de la cancion" \
      "$M/Prueba Carga/Disco Uno/0$i cancion $i.mp3" || exit 1
  done
fi

for v in $vueltas; do
  o=$W/$v; d=$o/datos; rm -rf "$o"; mkdir -p "$o/run" "$d"
  cp "$DATOS0/rocola_teclas.txt" "$d/"; cp -r "$M" "$d/musica"
  printf 'spotify=0\nmedida_solo_callada=0\nsalida_nueva-prueba=1\nsalida_nueva_bufer_ms=%s\n' "$BUFER" > "$d/rocola_os.txt"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "/dev/null"  registro "%s" }\n' "$AC/libasound_module_pcm_reloj.so" "$o/registro.txt" > "$o/alsa.conf"
  tr=""; [ "$v" = sin ] && tr=0
  # las flechas (derecha e izquierda) cada 0,4 s desde los 12 s, y 8 monedas a los 4 s
  pulsa="4:67,4.3:67,4.6:67,4.9:67,5.2:67,5.5:67,5.8:67,6.1:67"
  t=12; k=0; while [ $t -lt $((SEG - 5)) ]; do for f in 0 4; do k=$((k + 1)); pulsa="$pulsa,$t.$f:$([ $((k % 2)) = 0 ] && echo 39 || echo 37)"; done; t=$((t + 1)); done
  # los bucles que ocupan los nucleos
  hp=(); for i in $(seq 1 "$BUCLES"); do taskset -c "$NUCLEOS" sh -c 'while :; do :; done' & hp+=($!); done
  ( cd "$d" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ROCOLA_SALIDA_NUEVA_PCM=reloj \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1280x1024 LP_NUM_THREADS=2 ROCOLA_PULSA="$pulsa" \
      ROCOLA_CAPTURA_SALE=0 ${tr:+ROCOLA_SN_TIEMPO_REAL=$tr} ${EXTRA:-} taskset -c "$NUCLEOS" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  p=$!
  sleep 8
  for i in 1 2 3 4 5 6; do echo "pon 0$i cancion $i.mp3" >> "$o/run/rocola-xp-salida-nueva-prueba"; done
  sleep $((SEG - 8))
  cp "$o/run/rocola-vivo.txt" "$o/vivo.txt" 2>/dev/null
  grep -E 'VmHWM|VmRSS' /proc/$p/status > "$o/memoria.txt" 2>/dev/null
  for t in /proc/$p/task/*; do printf '%s|%s\n' "$(cat $t/comm)" "$(sed 's/.*) //' $t/stat | cut -d' ' -f17)"; done > "$o/hilos.txt" 2>/dev/null
  kill -TERM $p 2>/dev/null; ( sleep 40; kill -KILL $p 2>/dev/null ) & k=$!; wait $p; kill $k 2>/dev/null; wait $k 2>/dev/null
  kill "${hp[@]}" 2>/dev/null; wait "${hp[@]}" 2>/dev/null
  b="$d/rocola_os_bitacora.txt"
  echo "== $v (tiempo real: $([ "$v" = sin ] && echo apagado || echo pedido); bufer $BUFER ms; nucleos $NUCLEOS con $BUCLES bucles; $SEG s)"
  echo "   XRUN de la tarjeta (registro): $(grep -c ' XRUN ' "$o/registro.txt" 2>/dev/null)"
  echo "   CORTE DE LA TARJETA (bitacora): $(grep -c 'CORTE DE LA TARJETA' "$b" 2>/dev/null)   CORTE DE UNA FUENTE: $(grep 'CORTE DE UNA FUENTE' "$b" 2>/dev/null | tail -1 | sed 's/.*): //')"
  echo "   memoria: $(tr -s ' \t\n' ' ' < "$o/memoria.txt" 2>/dev/null)  hilos de la recoleccion (nombre|nice): $(grep -iE 'gc|bgc' "$o/hilos.txt" | tr '\n' ' ')"
  echo "   vivo: $(grep -o 'tiempo_real=[^ ]* hueco_max_ms=[^ ]* hueco_max_gc_ms=[^ ]*' "$o/vivo.txt" 2>/dev/null) $(grep -o 'xruns=[^ ]*' "$o/vivo.txt" 2>/dev/null)"
  grep -F '[salida_nueva]' "$b" 2>/dev/null | grep -E 'tiempo real|tardo|CORTE' | sed 's/^/   bit: /' | cut -c1-260
  grep -E '\[(medida|cadena_nueva)' "$b" 2>/dev/null | grep -ci 'medid' | sed 's/^/   renglones de la medida de fondo: /'
  pids=$(grep -c . "$d/rocola_medida_nueva.txt" 2>/dev/null); echo "   canciones medidas de fondo durante la prueba: ${pids:-0}"
done
