#!/bin/bash
export W=/root/rocola-trabajo/obra49-ML/w
source /root/rocola-trabajo/obra49-ML/cap-base.sh
rm -rf "$W"; mkdir -p "$W" "$CAPTURAS"
T="44 48 52 56 60 64 68 72 76 80 84 88"
for modo in on off; do
  NOMBRE=$modo; falso $modo
  if [ $modo = on ]; then d=$(datos $modo vidrio=0); else d=$(datos $modo vidrio=0 letra_cielo=0); fi
  abre $modo "$d" "$(pide 'rio dorado')" 100 ROCOLA_OS=1 ROCOLA_CAPTURA="$(CAPS $T)" ROCOLA_CAPTURA_SALE=0
  espera $modo; para_falso
done
NOMBRE=fiesta; falso fiesta; d=$(datos fiesta vidrio=0 letra_cielo=0)
abre fiesta "$d" "$(pide 'rio dorado')" 70 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-09-15 21:00" ROCOLA_CAPTURA="$(CAPS 44 50 56)" ROCOLA_CAPTURA_SALE=0
espera fiesta; para_falso
echo FIN
