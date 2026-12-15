#!/bin/bash
# tanda-b21-dano.sh : B21 con danos peores que un apagon: (1) apagon + N archivos de musica con su registro del MFT marcado libre
# (dano.sh); (2) el espejo del MFT desigual sin la marca (espejo.sh); (3) un disco sano: que no se revise nada.
cd "$(dirname "$0")"
{
for K in 3 5 7; do DANO=5 ./ciclo.sh d1g-$K d1g.img $K; done
DANO=20 ./ciclo.sh d4g-4 d4g.img 4
for n in 1 2; do
  cp --sparse=always d1g.img es$n.img; cp d1g.img.uuid es$n.img.uuid; ./espejo.sh es$n.img
  echo "== es$n: el espejo del MFT desigual, sin la marca"
  ./corre.sh es$n es$n.img "px.fase=ve" > /dev/null
  grep -a "##PX## NTFS al\|##PX## montaje\|se reviso sin" serie-es$n.txt | sed 's/^##PX##/  /; s/.*  el disco de la musica/   bitacora: el disco de la musica/' | tr -d '\r' | sort -u
  L=$(losetup -f --show -o 1048576 es$n.img); $NK -n $L > /dev/null 2>&1; echo "   despues: ntfsck -n desde fuera $?"; losetup -d $L; rm -f es$n.img es$n.img.uuid
done
cp --sparse=always d1g.img sano.img; cp d1g.img.uuid sano.img.uuid
echo "== sano: un disco sin marca y con el espejo igual"
./corre.sh sano sano.img "px.fase=ve" > /dev/null
echo "   revisiones: $(grep -ac 'Revisando el disco' serie-sano.txt); bitacora: $(grep -ac 'se reviso sin' serie-sano.txt)"; rm -f sano.img sano.img.uuid
} 2>&1 | tee resultados-b21-dano.txt
echo TANDA-FIN >> resultados-b21-dano.txt
