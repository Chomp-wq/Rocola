#!/bin/bash
# prueba.sh BIN : «medir solo con la rocola libre» con los hilos de verdad (--prueba-medida-libre), 2 nucleos como el A4.
# BIN: la carpeta con rocola-xp.dll (o el rocola-xp nativo). W: carpeta de trabajo (de fabrica /dev/shm/medida-libre; se borra al acabar).
set -u
BIN=$(readlink -f "${1:?falta BIN}"); W=${W:-/dev/shm/medida-libre}
rm -rf "$W"; mkdir -p "$W/musica" "$W/datos" "$W/run" "$W/tmp"
for i in $(seq -w 1 16); do
  ffmpeg -nostdin -v error -f lavfi -i "anoisesrc=r=44100:d=200:seed=1$i:a=0.25:c=pink" -f lavfi -i "sine=frequency=$((200 + 10#$i * 37)):sample_rate=44100:duration=200" \
    -filter_complex amix=inputs=2 -ac 2 -b:a 192k "$W/musica/s$i.mp3" || exit 1
done
cp "$W/musica/s08.mp3" "$W/musica/s08b.mp3"
if [ -d "$BIN" ]; then PROG="dotnet $BIN/rocola-xp.dll"; else PROG="$BIN"; fi
ROCOLA_OS=1 ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/run" TMPDIR="$W/tmp" ROCOLA_PANTALLA=fuera:64x64 ROCOLA_ALSA=null \
  timeout 110 taskset -c ${CPUS:-0,1} $PROG --prueba-medida-libre "$W/musica"; r=$?
echo "codigo=$r"; rm -rf "$W"; exit $r
