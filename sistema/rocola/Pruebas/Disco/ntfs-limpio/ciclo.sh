#!/bin/bash
# ciclo.sh NOMBRE MODO SEG_CORTE : escribe dentro de datos.img y corta la luz a los SEG_CORTE s; despues arranca a revisar
cd "$(dirname "$0")"
N=$1; M=$2; K=$3
cp --sparse=always base.img $N.img; cp base.img.uuid $N.img.uuid
KILL_TRAS=$K ./corre.sh $N $N.img "px.fase=escribe px.modo=$M px.seg=600 rocola.datos_mb=2048" >/dev/null
v1=$(grep -a '##PX## VI' serie-$N.txt | grep -c dirty); n1=$(grep -ac '##PX## VI' serie-$N.txt)
echo "== $N ($M, corte a los $K s): muestras de la linea 7 mientras escribia: $n1, sucias: $v1"
echo "   desde fuera tras el corte: $(python3 banderas.py $N.img | tr '\n' ' ')"
TOPE=200 ./corre.sh ${N}r $N.img "px.fase=revisa px.modo=$M rocola.datos_mb=2048" >/dev/null
grep -a "##PX## AL-MONTAR\|##PX## e2fsck" serie-${N}r.txt | sed 's/^##PX##/  /'
L=$(losetup -f --show -o 1048576 $N.img); echo "   ntfsfix -n: $(ntfsfix -n $L 2>&1 | tr '\n' ' ' | cut -c1-300)"; losetup -d $L
rm -f $N.img
