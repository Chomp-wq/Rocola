#!/bin/bash
# capturas de MF: bash cap.sh calienta | escena NOMBRE FECHA [HORA]
W=/root/rocola-trabajo/obra49-MF; prog=/root/rocola-trabajo/ref-e80bfb7; AL=$W/alsa; LETRAS=$W/letras
DATOS=$W/datos-calientes; MUSICA=$W/datos-frios/musica; CAP=$W/capturas; mkdir -p $CAP
CIUDAD="19.43,-99.13,Ciudad de México"; SINRED="http://127.0.0.1:9"
corre() { local n="$1" seg="$2"; shift 2; local o="$W/run-$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"
  ( cd "$DATOS" && tar cf - . ) | ( cd "$o/datos" && tar xf - ); rm -f "$o/datos/rocola_estado.txt"
  printf 'dir=%s\r\n' "$MUSICA" >> "$o/datos/rocola_config.txt"
  [ -n "${FECHAS:-}" ] && printf "%b" "$FECHAS" > "$o/datos/rocola_fechas.txt"
  printf '%b' "${OSTXT-fiestas=1\ncielo=0\nclima=0\nvidrio=0\n}" > "$o/datos/rocola_os.txt"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$o/alsa.conf"
  ( cd "$o/datos" && exec env -u ROCOLA_OS ROCOLA_OS=1 ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_LETRAS_XP="$LETRAS" TZ=America/Mexico_City ROCOLA_CIUDAD="$CIUDAD" ROCOLA_CLIMA_API=$SINRED "$@" timeout -s TERM "$seg" dotnet $prog/rocola-xp.dll ) > "$o/salida.txt" 2>&1 &
}
espera() { wait; }
case $1 in
calienta)
  mkdir -p $W/calienta/run; printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > $W/calienta.conf
  ( cd $W/datos-frios && env -u ROCOLA_OS ROCOLA_DATOS=$W/datos-frios ROCOLA_RUN=$W/calienta/run ROCOLA_ALSA=reloj ROCOLA_PANTALLA=fuera:1024x768 TZ=America/Mexico_City ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$W/calienta.conf ROCOLA_LETRAS_XP=$LETRAS timeout -s TERM 150 dotnet $prog/rocola-xp.dll ) > $W/calienta/salida.txt 2>&1
  rm -rf $DATOS; mkdir -p $DATOS; ( cd $W/datos-frios && tar cf - --exclude=./musica . ) | ( cd $DATOS && tar xf - ); rm -f $DATOS/rocola_estado.txt $DATOS/rocola_os.txt; ls $DATOS | head -20;;
tanda) # lista de nombre:fecha ... tres a la vez, escaparate y pared
  shift
  for x in "$@"; do
    while [ "$(jobs -rp | wc -l)" -ge 3 ]; do sleep 2; done
    n=${x%%:*}; f=${x#*:}
    corre "$n" 70 ROCOLA_CIELO_FECHA="$f 21:00" ROCOLA_CAPTURA="24:$CAP/pared-$n.png,58:$CAP/escaparate-$n.png" ROCOLA_CAPTURA_SALE=1
    sleep 1
  done
  wait;;
reposo) # nombre:fecha ... una sola corrida con musica, cambiando la fecha por «ver como se veria»
  shift
  t0=110; paso=6; k=0; caps=""
  for x in "$@"; do caps="$caps,$((t0 + k * paso + 4)):$CAP/reposo-${x%%:*}.png"; k=$((k + 1)); done
  fin=$((t0 + k * paso + 12))
  corre reposo $fin ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="20:45,21:45,32:13,38:13,44:27" ROCOLA_CAPTURA="${caps#,}" ROCOLA_CAPTURA_SALE=1
  ( sleep $t0; for x in "$@"; do echo "${x#*:} 21:00" > $W/run-reposo/run/rocola-cielo-ver; sleep $paso; done ) &
  wait;;
esac
