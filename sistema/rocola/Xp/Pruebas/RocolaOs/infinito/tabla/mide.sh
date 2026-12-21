#!/bin/bash
# mide.sh BIN CARPETA: la intensidad de cada muestra de CARPETA/mp3 (por tandas), a CARPETA/medidas.txt; las medidas se borran
BIN=$1; D=$2
export PATH=/root/.dotnet:$PATH
d=/tmp/rocola-infinito/mide; mkdir -p $d/run
while :; do
  ls $D/mp3/*.mp3 2>/dev/null | head -250 > $D/tanda.txt
  [ -s $D/tanda.txt ] || break
  ROCOLA_OS=1 ROCOLA_DATOS=$d ROCOLA_RUN=$d/run ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_ALSA=null dotnet $BIN/rocola-xp.dll --infinito-intensidad $(cat $D/tanda.txt) >> $D/medidas.txt 2>/dev/null
  xargs rm -f < $D/tanda.txt
  echo "medidas: $(wc -l < $D/medidas.txt)"
done
