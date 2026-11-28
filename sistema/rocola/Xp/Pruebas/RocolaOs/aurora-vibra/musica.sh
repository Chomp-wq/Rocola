#!/bin/bash
# musica.sh SALIDA.mp3 SEMILLA: 300 s de musica SINTETICA que mueve las ocho bandas de la aurora (28-60, 60-120, 120-250, 250-500, 500-1100,
# 1,1-2,5 k, 2,5-6 k y 6-15 kHz): ruido rosa filtrado por banda y pulsado a ritmos distintos (el bombo en las graves a ~2 Hz, los agudos
# mas rapidos), para que cada banda suba y baje sola. SEMILLA cambia las velocidades.
set -eu
out="$1"; s="${2:-1}"
lo=(28 60 120 250 500 1100 2500 6000); hi=(60 120 250 500 1100 2500 6000 15000)
f=""; mix=""
for b in 0 1 2 3 4 5 6 7; do
  rate=$(python3 -c "print(round(0.35 + $b * 0.28 + (($s * ($b + 3)) % 7) * 0.07, 3))")
  w=$(( ${hi[$b]} - ${lo[$b]} )); c=$(( (${hi[$b]} + ${lo[$b]}) / 2 ))
  vol=$(python3 -c "print(round(2.2 + $b * 0.5, 2))")
  f="$f[0:a]bandpass=f=$c:width_type=h:w=$w,tremolo=f=$rate:d=0.95,volume=$vol[b$b];"
  mix="$mix[b$b]"
done
ffmpeg -v error -y -f lavfi -i "anoisesrc=c=pink:r=44100:a=0.6:d=300" -filter_complex "${f}${mix}amix=inputs=8:normalize=0,alimiter=limit=0.9,aformat=channel_layouts=stereo" -c:a libmp3lame -b:a 96k -id3v2_version 0 -write_xing 0 "$out"
