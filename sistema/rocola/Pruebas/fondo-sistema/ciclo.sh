#!/bin/bash
# ciclo.sh NOMBRE BASE.img K [CORTE_REVISION] : B21 de punta a punta (env DANO=n: ademas un dano a proposito, ver dano.sh).
#  1) corte de luz (kill -9) a los K s de escribir en el NTFS;  2) desde fuera, que dice «ntfsck -n» (sin tocar);
#  3) arranque: el init revisa con ntfsck; con CORTE_REVISION=s se corta la luz OTRA VEZ a los s segundos de empezar «ntfsck -a» y se
#     arranca otra vez;  4) como quedo: la marca, si monto con force, la musica comparada con la suma de cada archivo, y «ntfsck -n» desde fuera.
cd "$(dirname "$0")"
NK=${NK:?}; N=$1; B=$2; K=$3; CR=$4
cp --sparse=always $B $N.img; cp $B.uuid $N.img.uuid
CORTA_EN="##PX## ESCRIBIENDO" CORTA_TRAS=$K ./corre.sh $N $N.img "px.fase=escribe" > /dev/null
# DANO=n: ademas, n archivos de musica con su registro del MFT marcado «libre» (dano.sh), peor que un apagon
[ -n "$DANO" ] && echo "   danados a proposito: $(./dano.sh $N.img $DANO $B | tr '\n' ';')"
L=$(losetup -f --show -o 1048576 $N.img); $NK -n $L > $N.n.txt 2>&1; r=$?; losetup -d $L
echo "== $N: corte a los $K s escribiendo; desde fuera ntfsck -n: $r: $(tr '\r' '\n' < $N.n.txt | grep 'Fix it' | sed 's/ Fix it? No//' | cut -c1-60 | sort | uniq -c | tr -s ' ' | tr '\n' ';')"
if [ -n "$CR" ]; then
  CORTA_EN="ntfsck -a: " CORTA_TRAS=$CR ./corre.sh ${N}c $N.img "px.fase=ve" | grep -a CORTE
  grep -aq '##PX## FIN' serie-${N}c.txt && echo "   (no hubo corte a media revision: acabo antes)"
  L=$(losetup -f --show -o 1048576 $N.img); $NK -n $L > $N.c.txt 2>&1; echo "   tras el corte a media revision, ntfsck -n desde fuera: $?: $(tr '\r' '\n' < $N.c.txt | grep 'Fix it' | sed 's/ Fix it? No//' | cut -c1-60 | sort | uniq -c | tr -s ' ' | tr '\n' ';')"; losetup -d $L
fi
TOPE=900 ./corre.sh ${N}v $N.img "px.fase=ve" > /dev/null
grep -a "##PX## NTFS al\|##PX## montaje\|se reviso sin" serie-${N}v.txt | sed 's/^##PX##/  /; s/.*  el disco de la musica/   bitacora: el disco de la musica/' | tr -d '\r'
L=$(losetup -f --show -o 1048576 $N.img); $NK -n $L > /dev/null 2>&1; nd=$?
# (ntfs-3g no monta un NTFS con el espejo del MFT desigual: entonces no se puede comparar la musica, y se dice asi)
mkdir -p mnt-$N
if ntfs-3g -o ro $L mnt-$N 2>/dev/null; then m="$(cd mnt-$N && md5sum -c --quiet ../$B.md5 2>&1 | grep -c FAILED) archivos distintos de $(wc -l < $B.md5)"; umount mnt-$N
else m="no se pudo comparar (ntfs-3g no lo monta: el espejo del MFT no cuadra)"; fi
rmdir mnt-$N; losetup -d $L
echo "   despues: ntfsck -n desde fuera $nd; musica: $m"
rm -f $N.img $N.img.uuid
