#!/bin/bash
# corre.sh NOMBRE DISCO.img "opciones px.*" ; env KILL_TRAS=seg tras "ESCRIBIENDO" (kill -9 = corte de luz), TOPE=seg
cd "$(dirname "$0")"
N=$1; D=$2; EXTRA=$3
UUID=$(cat "$D.uuid"); S=serie-$N.txt; rm -f $S; TOPE=${TOPE:-600}; T0=$(date +%s.%N)
qemu-system-x86_64 -m 2048 -smp 2 -cpu qemu64 -kernel "${NUCLEO:?pon NUCLEO=el bzImage de una version publicada}" -initrd irf.cpio.gz \
  -append "console=ttyS0 loglevel=4 rocola.disco=$UUID rocola.slot=a $EXTRA" \
  -drive file=$D,format=raw,if=ide,cache=writeback -display none -serial file:$S -monitor none -no-reboot &
Q=$!; vio=
while kill -0 $Q 2>/dev/null; do
  sleep 0.25; t=$(date +%s.%N)
  if [ -n "$KILL_TRAS" ]; then
    [ -z "$vio" ] && grep -aq "##PX## ESCRIBIENDO" $S 2>/dev/null && vio=$t
    if [ -n "$vio" ] && [ $(echo "$t - $vio >= $KILL_TRAS" | bc) = 1 ]; then kill -9 $Q; echo "[corre] $N: CORTE (kill -9) a los $(echo "$t - $vio" | bc | cut -c1-5) s de empezar a escribir"; break; fi
  fi
  if grep -aqE "##PX## (FIN|FIN-SIN-CORTE)" $S 2>/dev/null; then sleep 1; kill -9 $Q 2>/dev/null; break; fi
  if [ $(echo "$t - $T0 > $TOPE" | bc) = 1 ]; then echo "[corre] $N: TOPE"; kill -9 $Q; break; fi
done
wait $Q 2>/dev/null; echo "[corre] $N duro $(echo "$(date +%s.%N) - $T0" | bc | cut -c1-6) s"
