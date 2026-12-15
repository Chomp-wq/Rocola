#!/bin/bash
# tanda-b22.sh DISCO.img : las cuatro pruebas del vigilante (B22) en QEMU con «-device i6300esb -watchdog-action reset» y REINICIA=1
# (QEMU no se sale al reiniciar: cada arranque es un renglon «##PX## ARRANQUE»). Pide NUCLEO= (con el linux.fragment de la 55) y lo que
# arma armar.sh. Lo que debe salir:
#   congela   el que alimenta al vigilante se congela (SIGSTOP) a los ~7 s: a los 60 s el equipo se reinicia solo, y otra vez (TOPE=230: 4 arranques)
#   apaga     apagado normal a los 20 s: 1 arranque y QEMU acaba
#   reinicia  reboot normal a los 20 s y apagado en el segundo arranque: 2 arranques
#   boton     el guion del boton de la 53 con un guion de parada atorado: se apaga a los 30 s con poweroff -f; 1 arranque
cd "$(dirname "$0")"
D=${1:?pon el disco (disco.sh)}
for q in congela apaga reinicia boton; do
	cp --sparse=always "$D" b22-$q.img; cp "$D.uuid" b22-$q.img.uuid
	T=200; [ $q = congela ] && T=230
	REINICIA=1 TOPE=$T QEMU_EXTRA="-device i6300esb -watchdog-action reset" ./corre.sh b22-$q b22-$q.img "px.fase=vigila px.que=$q"
	echo "b22 $q: arranques=$(grep -ac '##PX## ARRANQUE' serie-b22-$q.txt)"
	grep -a '##PX## VIGILANTE\|CONGELO\|REINICIO\|APAGO\|BOTON\|congelada' serie-b22-$q.txt | tr -d '\r' | sed 's/^/   /'
	rm -f b22-$q.img b22-$q.img.uuid
done
