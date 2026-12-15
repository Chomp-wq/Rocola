#!/bin/bash
# muestra.sh BASE.img K... : para cada K, un corte de luz (kill -9) a los K s de escribir en el NTFS y, desde fuera, que dice «ntfsck -n»
# (codigo y los renglones «Fix it? No»: lo que arreglaria). Para saber que dejan los cortes antes de decidir que revisa el init.
cd "$(dirname "$0")"
NK=${NK:?}; B=$1; shift
for K in "$@"; do
  cp --sparse=always $B m.img; cp $B.uuid m.img.uuid
  CORTA_EN="##PX## ESCRIBIENDO" CORTA_TRAS=$K ./corre.sh m m.img "px.fase=escribe" > /dev/null
  L=$(losetup -f --show -o 1048576 m.img); $NK -n $L > m.txt 2>&1; r=$?; losetup -d $L
  echo "corte a los $K s: ntfsck -n salio $r: $(tr '\r' '\n' < m.txt | grep 'Fix it' | sed 's/ Fix it? No//' | sort | uniq -c | tr -s ' ' | tr '\n' ';')"
done
rm -f m.img m.img.uuid m.txt serie-m.txt
