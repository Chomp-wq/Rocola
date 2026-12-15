#!/bin/bash
# tanda-b23.sh DISCO.img [N] : llenar la memoria en QEMU (1 GB, como corre.sh), N veces sin zram y N con zram (px.zram=1: rocola_os.txt con
# zram=1 y la zram_pon de verdad del lanzador). Con el vigilante de QEMU puesto, por si se queda pegada. Cada renglon: cuantos arranques
# (mas de 1 = el vigilante la reinicio), si el nucleo mato a «memoria» (OOM), si acabo, y lo ultimo que conto «memoria».
cd "$(dirname "$0")"
D=${1:?pon el disco (disco.sh)}; N=${2:-4}
for i in $(seq 1 $N); do for z in 0 1; do
	n=b23-z$z-$i; cp --sparse=always "$D" $n.img; cp "$D.uuid" $n.img.uuid
	REINICIA=1 TOPE=200 QEMU_EXTRA="-device i6300esb -watchdog-action reset" ./corre.sh $n $n.img "px.fase=memoria px.zram=$z px.tope=2400 loglevel=5" > /dev/null
	echo "$n arranques=$(grep -ac '##PX## ARRANQUE' serie-$n.txt) oom=$(grep -ac 'Out of memory' serie-$n.txt) fin=$(grep -ac '##PX## FIN' serie-$n.txt)" \
		"ultimo: $(grep -a 'MB pedidos' serie-$n.txt | tail -1 | tr -d '\r' | sed 's/##PX## MEM *//')"
	rm -f $n.img $n.img.uuid
done; done
