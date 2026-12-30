#!/bin/bash
# LA PRUEBA DE LA MEDIDA RAPIDA AL PEDIR Y DE «PREPARANDO CANCIÓN…» (la 55, encargo MR; RocolaOs/RocolaOs.MedidaRapida*.cs). Senales INVENTADAS
# (senales.py: tuba, metales, picos sueltos, ...) codificadas aqui con LAME; nada se oyo. Las escenas, con la rocola de verdad fuera de pantalla, la
# cadena B (el modo billar, como en el bar) y la tarjeta de prueba con reloj (Pruebas/Windows/alsa/reloj.c); lo que sono, con el ebur128 de ffmpeg.
#   bash prueba.sh PROGRAMA [escenas...]          PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   escenas (de fabrica todas): error espera entera vivo salta capturas cuadros
#     error     --prueba-medida-rapida error B: la rapida contra la entera en las senales (y en MP3_EXTRA, si se da: una carpeta con MP3)
#     espera    con la rocola callada, una sin medir (la tuba, 150 s) se mide con la rapida y empieza con su ganancia; la entera sigue en la cola despues
#               (estas cuatro escenas sin el repaso de fondo, ROCOLA_CN_SIN_REPASO=1: lo que se mira es la cola)
#     entera    la misma (una de 40 s) sonada entera: la segunda vez suena con su medida ENTERA (ni rapida ni estimacion) y la de en vivo no la pisa
#     vivo      una con continua (pide el arreglo de XP): sonada entera, la segunda vez sigue MEDIDA (antes la de en vivo, algoritmo 0, la pisaba)
#     salta     una que se salta a los 6 s: la entera de la cola queda igual y la segunda vez suena medida
#     capturas  «Preparando canción…» a 1280x1024 y 1024x768 (con REF: las de antes, el programa de referencia) en $CAP
#     cuadros   los tiempos de los cuadros (1280x1024, la rocola en los nucleos CPUS, de fabrica 0,1: como el A4) mientras se prepara la tuba: con la
#               rapida, sin ella (la espera de P10 con la entera en la cola) y con la ya medida (no se mide nada), alternadas, dos veces; sin el repaso
#   REF: el programa de referencia (la carpeta con rocola-xp.dll), para las capturas de antes y la escena vivo con el de antes
#   W (/root/rocola-trabajo/v55/MR/prueba; se rehace), CAP (/root/rocola-trabajo/v55/MR/capturas), DATOS0 (/root/rocola-trabajo/port/ventanas/datos0)
# Cada comprobacion: BIEN o MAL en una linea; al final «TODO BIEN (N comprobaciones)» o cuantas MAL (y sale con 1).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); CN="$G/../cadena-nueva"
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-error espera entera vivo salta capturas cuadros}"
W=${W:-/root/rocola-trabajo/v55/MR/prueba}; CAP=${CAP:-/root/rocola-trabajo/v55/MR/capturas}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}; REF=${REF:-}
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
RX=($(rx "$prog")); RR=(); [ -n "$REF" ] && RR=($(rx "$REF"))
rm -rf "$W"; mkdir -p "$W" "$CAP"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
py() { python3 -c "import sys; sys.exit(0 if ($1) else 1)"; }
ebur() { local a=("${@:2}"); if grep -q 'fmt=10 ' "$(dirname "$1")/registro.txt" 2>/dev/null; then a=("${a[@]/s16le/s32le}"); fi
  ffmpeg -nostats -hide_banner "${a[@]}" -i "$1" -af ebur128=peak=true -f null - 2>&1 | awk '/Integrated loudness:/{f=1} f && /I:/{i=$2} /True peak:/{g=1} g && /Peak:/{p=$2} END{print i, p}'; }

# ---------- las senales y los MP3 ----------
M=$W/mp3; mkdir -p "$M"
python3 "$G/senales.py" "$M" > /dev/null || exit 1
enc() { ffmpeg -hide_banner -loglevel error -y "$@" || exit 1; }
for f in tuba metales pico_final pico_medio entre recortada intro larga t48 t22; do b=192k; case $f in pico_final) b=128k;; entre) b=320k;; t22) b=64k;; esac; enc -i "$M/$f.wav" -c:a libmp3lame -b:a $b "$M/$f.mp3"; done
enc -i "$M/tuba.wav" -c:a libmp3lame -q:a 4 "$M/tuba_vbr.mp3"
enc -i "$M/tuba.wav" -t 40 -c:a libmp3lame -b:a 192k "$M/corta.mp3"
enc -i "$M/continua.wav" -c:a libmp3lame -b:a 192k "$M/continua.mp3"
rm -f "$M"/*.wav

# ---------- la rocola de verdad ----------
AL=$W/alsa; mkdir -p "$AL"
gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
datos() {   # NOMBRE: la tuba (150 s), la corta (40 s), la de la continua (40 s) y la larga (420 s); con el modo billar (la B, como en el bar)
  local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d/musica/Banda Prueba/Disco Banda" "$d/musica/Grupo Metal/Disco Metal" "$d/musica/Banda Prueba/Disco Largo"
  cp "$DATOS0/rocola_teclas.txt" "$d/"; printf 'noche=0\r\nlocal_auto=1\r\n' > "$d/rocola_config.txt"
  printf 'golpes_sueltos=0\r\neq_auto_billar=0\r\n' > "$d/rocola_os.txt"   # (encendidos de fabrica desde la 59: suben o bajan la ganancia, y aqui se mira la cuenta sola)
  cp "$M/tuba.mp3" "$d/musica/Banda Prueba/Disco Banda/01 tuba.mp3"; cp "$M/corta.mp3" "$d/musica/Banda Prueba/Disco Banda/02 corta.mp3"
  cp "$M/continua.mp3" "$d/musica/Grupo Metal/Disco Metal/01 continua.mp3"; cp "$M/larga.mp3" "$d/musica/Banda Prueba/Disco Largo/01 larga.mp3"
  echo "$d"
}
# escena NOMBRE DATOS SEGUNDOS [T:ORDENES...] -- [VAR=valor...] [taskset ...]: cuatro monedas a los 7-8,5 s; a los T s escribe ORDENES («pon FINAL»: la pide
# con su credito) en el archivo que lee el doble calidad-prueba (en su latido, cada segundo); a los SEGUNDOS el cierre (SIGTERM). PROG=(...) otro programa.
escena() {
  local n="$1" d="$2" seg="$3"; shift 3
  local o="$W/$n"; mkdir -p "$o/run/rocola-xp/spotify"; local cmds=()
  while [ $# -gt 0 ] && [ "$1" != "--" ]; do cmds+=("$1"); shift; done; [ "${1:-}" = "--" ] && shift
  local p_=("${RX[@]}"); [ ${#PROG[@]} -gt 0 ] && p_=("${PROG[@]}")
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA="${PANTALLA:-fuera:1024x768}" ROCOLA_PULSA="${PULSA:-7:67,7.5:67,8:67,8.5:67}" ROCOLA_CAPTURA_SALE=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      "$@" ${PRE:-} "${p_[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$! t=0 c
  for c in "${cmds[@]}"; do local cuando=${c%%:*}; sleep $((cuando - t)); t=$cuando; printf "${c#*:}" > "$o/pxp.tmp"; mv "$o/pxp.tmp" "$o/run/rocola-xp/spotify/prueba-xp"; done
  sleep $((seg - 2 - t)); cp "$o/run/rocola-os-prueba-vivo.txt" "$o/vivo.txt" 2>/dev/null
  sleep 2; kill -TERM $p 2>/dev/null
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
}
LOS="ROCOLA_OS=cadena_nueva,medida_nueva,medida_rapida,calidad-prueba,prueba-andamio"
SIN="ROCOLA_OS=cadena_nueva,medida_nueva,calidad-prueba,prueba-andamio"
PROG=()
bita() { grep -F "[$2]" "$1/rocola_os_bitacora.txt" 2>/dev/null; }
# la ganancia de una linea «] B NOMBRE: ganancia G dB (...)» (la N-esima) y lo medido de su resumen
gan() { bita "$1" cadena_nueva | grep -F "] B $2: ganancia" | sed -n "${3:-1}p"; }

# ---------------------------------------------------------------- error
if [[ " $escenas " == *" error "* ]]; then
  echo "== error (la rapida contra la entera, la B: sonoridad, pico real y ganancia; T = -18, C = -1)"
  d=$W/datos-error; mkdir -p "$d"
  ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-medida-rapida error B "$M"/*.mp3 ${MP3_EXTRA:+$(ls "$MP3_EXTRA"/*.mp3)} 2>&1 | grep '^ERROR' > "$W/error.txt"
  cut -c1-260 "$W/error.txt" | sed 's/^/   /'
  si "error: midio las $(ls "$M"/*.mp3 | wc -l) senales" bash -c "[ \$(grep -vc ' nula ' '$W/error.txt') -ge $(ls "$M"/*.mp3 | wc -l) ]"
  si "error: la rapida NUNCA da mas ganancia que la entera (dg <= 0,0005 dB en todas)" bash -c "! awk '{for(i=1;i<=NF;i++) if(\$i ~ /^dg=/){split(\$i,a,\"=\"); if (a[2]+0 > 0.0005) print}}' '$W/error.txt' | grep -q ."
  si "error: lo que sale con la ganancia de la rapida no pasa del techo (tp_sale_q <= -1,000 en todas)" bash -c "! awk '{for(i=1;i<=NF;i++) if(\$i ~ /^tp_sale_q=/){split(\$i,a,\"=\"); if (a[2]+0 > -0.9995) print}}' '$W/error.txt' | grep -q ."
  si "error: sin la tapa de la ficha (la entera la pone) la rapida da lo MISMO que la entera (|dl| y |dtp| <= 0,005 dB)" bash -c "! grep 'arreglos=-\|arreglos=+' '$W/error.txt' | awk '{for(i=1;i<=NF;i++){split(\$i,a,\"=\"); if((a[1]==\"dl\"||a[1]==\"dtp\") && (a[2]+0 > 0.005 || a[2]+0 < -0.005)) print}}' | grep -q ."
  si "error: el pico suelto al final de la cancion (pico_final, a los 197 s de 200) esta en la rapida (su pico real, -1,0 dBTP o mas)" bash -c "grep ' pico_final.mp3 ' '$W/error.txt' | grep -q 'tpq=-[01]\.'"
  # (30-12-2026) el reparto entre los dos hilos (RocolaOs.MedidaAdelanto.cs): un hilo contra dos, bit a bit, en las dos cadenas
  for c in B A; do
    ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-medida-rapida hilos $c "$M"/*.mp3 ${MP3_EXTRA:+$(ls "$MP3_EXTRA"/*.mp3)} > "$W/hilos-$c.txt" 2>&1; r=$?
    si "error: con dos hilos, igual bit a bit que con uno (cadena $c: $(grep '^HILOS' "$W/hilos-$c.txt"))" bash -c "[ $r = 0 ] && grep -q '^HILOS TODO IGUAL' '$W/hilos-$c.txt'"
  done
fi

# ---------------------------------------------------------------- espera
if [[ " $escenas " == *" espera "* ]]; then
  echo "== espera (con la rocola callada, la tuba sin medir: la medida rapida, y empieza con su ganancia; la entera, en la cola despues)"
  d=$(datos espera); escena espera "$d" 44 '16:pon Disco Banda/01 tuba.mp3\n' -- $LOS ROCOLA_CN_SIN_REPASO=1
  o=$W/espera; bita "$d" cadena_nueva | grep 'medida rapida\|: ganancia ' | sed 's/^/   bitacora: /' | cut -c1-330; bita "$d" medida_nueva | grep 'cola' | sed 's/^/   bitacora: /' | cut -c1-250
  l=$(gan "$d" "01 tuba.mp3")
  si "espera: sale con 0" test "$(cat $o/salio)" = 0
  si "espera: la medida rapida de la tuba, lista («medida rapida de 01 tuba.mp3 con la rocola callada: N ms ... lista»)" bash -c "bita() { grep -F \"[\$2]\" \"\$1/rocola_os_bitacora.txt\"; }; bita '$d' cadena_nueva | grep -q 'medida rapida de 01 tuba.mp3 con la rocola callada: [0-9]* ms .*lista'"
  si "espera: y empezo con su ganancia («medida rapida al pedir»), no con la estimacion" bash -c "echo '$l' | grep -q '(medida rapida al pedir; medida ' && ! echo '$l' | grep -q 'sin medir'"
  g=$(echo "$l" | sed -n 's/.*: ganancia \([-+0-9.]*\) dB.*/\1/p'); lm=$(echo "$l" | sed -n 's/.*medida \([-0-9.]*\) LUFS, \([-0-9.]*\) dBTP.*/\1 \2/p')
  si "espera: la ganancia ($g dB) es min(T - L, C - TP) con lo de la rapida ($lm)" py "abs(${g:-99} - min(-18 - ${lm% *}, -1 - ${lm#* })) <= 0.051"
  q=$(bita "$d" medida_nueva | grep 'medida al entrar a la cola' | grep -F '01 tuba.mp3' | head -1)
  si "espera: la entera de la tuba se hizo en la cola despues (y da lo mismo: $(echo "$q" | sed -n 's/.*B: \([^,]*\), pico real \([^ ]*\).*/\1, \2/p'))" bash -c "echo '$q' | grep -q 'B: ${lm% *} LUFS, pico real ${lm#* }'"
  i=$(python3 "$CN/analiza.py" inicio "$o/sonado.raw" | sed -n 's/.* segundo=\([^ ]*\).*/\1/p'); lf=$(ebur "$o/sonado.raw" -f s16le -ar 44100 -ac 2 -ss "$i" -t 20)
  echo "   lo que sono (los primeros 20 s, ebur128 de ffmpeg): I y pico real $lf"
  si "espera: lo que sono no paso del techo (pico real ${lf#* } <= -0,9 dBTP)" py "${lf#* } <= -0.9"
  grep -h '^medida_rapida' "$o/vivo.txt" 2>/dev/null | sed 's/^/   vivo: /'
  si "espera: en el vivo, hechas=1 a_tiempo=1" bash -c "grep -q '^medida_rapida esperas=1 hechas=1 a_tiempo=1' '$o/vivo.txt'"
fi

# ---------------------------------------------------------------- entera
if [[ " $escenas " == *" entera "* ]]; then
  echo "== entera (la corta, 40 s, sonada entera con la rapida; a los 70 s otra vez: con su medida ENTERA)"
  d=$(datos entera); escena entera "$d" 84 '16:pon Disco Banda/02 corta.mp3\n' '70:pon Disco Banda/02 corta.mp3\n' -- $LOS ROCOLA_CN_SIN_REPASO=1
  o=$W/entera; bita "$d" cadena_nueva | grep 'medida rapida\|: ganancia ' | sed 's/^/   bitacora: /' | cut -c1-260; bita "$d" medida_nueva | grep 'cola\|en vivo' | sed 's/^/   bitacora: /' | cut -c1-250
  si "entera: sale con 0" test "$(cat $o/salio)" = 0
  si "entera: la primera vez, con la rapida" bash -c "echo '$(gan "$d" "02 corta.mp3" 1)' | grep -q 'medida rapida al pedir'"
  si "entera: la segunda vez, con su medida entera (ni la rapida ni la estimacion) y sin medida rapida" bash -c "l='$(gan "$d" "02 corta.mp3" 2)'; echo \"\$l\" | grep -q '(medida ' && ! echo \"\$l\" | grep -q 'rapida\|sin medir' && [ \$(grep -F '[cadena_nueva]' '$d/rocola_os_bitacora.txt' | grep -c 'medida rapida de 02 corta.mp3') = 1 ]"
  si "entera: la de en vivo (sono entera) no piso a la entera («se queda la entera de la cola»)" bash -c "grep -F '[medida_nueva]' '$d/rocola_os_bitacora.txt' | grep -q 'medida en vivo de 02 corta.mp3 (B, sono entera): se queda la entera'"
fi

# ---------------------------------------------------------------- vivo
if [[ " $escenas " == *" vivo "* ]]; then
  echo "== vivo (la de la continua: pide el arreglo de XP; sonada entera, la segunda vez sigue medida)"
  for v in nuevo ${REF:+antes}; do
    d=$(datos vivo-$v); PROG=(); [ $v = antes ] && PROG=("${RR[@]}")
    escena vivo-$v "$d" 84 '16:pon Disco Metal/01 continua.mp3\n' '70:pon Disco Metal/01 continua.mp3\n' -- $( [ $v = nuevo ] && echo $LOS || echo $SIN ) ROCOLA_CN_SIN_REPASO=1
    bita "$d" cadena_nueva | grep 'espera la medida\|medida rapida\|: ganancia ' | sed "s/^/   $v: /" | cut -c1-240
    awk -F'\t' '$1=="B" && $2 ~ /continua/ {print "   " v ": la tabla: algoritmo " $6 " continua " $15 "/" $16}' v=$v "$d/rocola_medida_nueva.txt"
  done
  PROG=(); d=$W/datos-vivo-nuevo
  si "vivo: la segunda vez suena con su medida (con el arreglo de la continua), no como sin medir" bash -c "l='$(gan "$d" "01 continua.mp3" 2)'; echo \"\$l\" | grep -q '(medida ' && ! echo \"\$l\" | grep -q 'rapida\|sin medir' && echo \"\$l\" | grep -q 'arreglos: continua'"
  si "vivo: el ultimo renglon de la continua en la tabla es de la entera (algoritmo 1), no el de en vivo (algoritmo 0)" bash -c "[ \"\$(awk -F'\t' '\$1==\"B\" && \$2 ~ /continua/ {a=\$6} END{print a}' '$d/rocola_medida_nueva.txt')\" = 1 ]"
  if [ -n "$REF" ]; then
    da=$W/datos-vivo-antes
    echo "NOTA  vivo: con el programa de antes, el ultimo renglon es el de algoritmo $(awk -F'\t' '$1=="B" && $2 ~ /continua/ {a=$6} END{print a}' "$da/rocola_medida_nueva.txt") y la segunda vez: $(grep -F '[cadena_nueva]' "$da/rocola_os_bitacora.txt" | grep -F '] B 01 continua.mp3: ganancia' | sed -n 2p | sed -n 's/.*(\([^;)]*\).*/\1/p')"
  fi
fi

# ---------------------------------------------------------------- salta
if [[ " $escenas " == *" salta "* ]]; then
  echo "== salta (la tuba se salta a los 6 s de empezar: la entera de la cola queda; la segunda vez, medida)"
  d=$(datos salta); PULSA="7:67,7.5:67,8:67,8.5:67,24:16" escena salta "$d" 44 '16:pon Disco Banda/01 tuba.mp3\n' '32:pon Disco Banda/01 tuba.mp3\n' -- $LOS ROCOLA_CN_SIN_REPASO=1
  o=$W/salta; bita "$d" cadena_nueva | grep 'medida rapida\|: ganancia ' | sed 's/^/   bitacora: /' | cut -c1-220
  si "salta: sale con 0" test "$(cat $o/salio)" = 0
  si "salta: la segunda vez, con su medida entera" bash -c "l='$(gan "$d" "01 tuba.mp3" 2)'; echo \"\$l\" | grep -q '(medida ' && ! echo \"\$l\" | grep -q 'rapida\|sin medir'"
fi

# ---------------------------------------------------------------- capturas
if [[ " $escenas " == *" capturas "* ]]; then
  echo "== capturas («Preparando canción…»: con la rapida detenida 4 s de mas para verla; sin el repaso de fondo, que la mediria antes; en $CAP)"
  for r in 1280x1024 1024x768; do
    for v in despues ${REF:+antes} apagado; do
      d=$(datos cap-$v-$r); PROG=(); [ $v = antes ] && PROG=("${RR[@]}"); os=$LOS; [ $v = antes ] && os=$SIN
      [ $v = apagado ] && printf 'preparando_cancion=0\n' > "$d/rocola_os.txt"
      [ $v = despues ] && printf 'preparando_cancion=1\n' > "$d/rocola_os.txt"   # (de fabrica ya va encendido: el dueno aprobo las capturas el 14-12-2026)
      PANTALLA=fuera:$r escena cap-$v-$r "$d" 34 '16:pon Disco Largo/01 larga.mp3\n' -- $os ROCOLA_MR_RETRASO_MS=4000 ROCOLA_CN_SIN_REPASO=1 \
        ROCOLA_CAPTURA="17.9:$CAP/$r-$v-1.png,18.9:$CAP/$r-$v-2.png,19.9:$CAP/$r-$v-3.png,31:$CAP/$r-$v-sonando.png"
    done
  done
  PROG=()
  ls "$CAP" | sed 's/^/   /'
  si "capturas: se hicieron (despues y apagado, a las dos medidas)" bash -c "ls '$CAP'/1280x1024-despues-2.png '$CAP'/1024x768-despues-2.png '$CAP'/1280x1024-apagado-2.png > /dev/null"
fi

# ---------------------------------------------------------------- cuadros
if [[ " $escenas " == *" cuadros "* ]]; then
  echo "== cuadros (1280x1024, la rocola en los nucleos 0 y 1 como el A4; la tuba de 150 s con la rocola callada)"
  VIS="cielo,fiestas,clima,vidrio,aurora_vibra,mr-cuadros"
  for k in 1 2; do
    for v in rapida sin medida; do
      os="$LOS,$VIS"; [ $v = sin ] && os="$SIN,$VIS"
      if [ $v = medida ]; then d=$W/datos-cuad-rapida-$k; else d=$(datos cuad-$v-$k); fi   # (la ya medida: la misma carpeta de la rapida, que la cola ya midio)
      PRE="taskset -c ${CPUS:-0,1}" PANTALLA=fuera:1280x1024 escena cuad-$v-$k "$d" 34 '16:pon Disco Banda/01 tuba.mp3\n' -- $os ROCOLA_MR_CUADROS="$W/cuad-$v-$k.txt" ROCOLA_CN_SIN_REPASO=1
    done
  done
  python3 "$G/cuadros.py" "$W"/cuad-*.txt | tee "$W/cuadros.txt" | sed 's/^/   /'
fi

echo
if [ $mal -eq 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; exit 1; fi
