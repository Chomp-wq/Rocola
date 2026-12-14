#!/bin/bash
# (la 55, SF1 / B11) ¿SE PUEDE PONER LA E/S DIRECTA A LOS loop DE datos.img Y sistema.img? Prueba en QEMU con el nucleo de la rocola (un bzImage publicado, ntfs3 de 6.12) y el init
# del repositorio, como Pruebas/Disco/ntfs-limpio (de el reusa armar.sh, mkdisco.sh, corre.sh, mbr.py y banderas.py) pero con loopdio (loopdio.c) en el sistema de prueba.
#   NUCLEO=.../bzImage BB=busybox-estatico bash prueba.sh PASO...      pasos: arma | mem0 mem1 (cache con y sin directa) | corte1 corte2 corte3 (luz cortada con directa)
set -e
AQUI=$(cd "$(dirname "$0")" && pwd); NT=$AQUI/../ntfs-limpio
W=${W:?pon W=carpeta de trabajo (unos 5 GB)}; mkdir -p "$W"; cd "$W"
cp "$NT"/{armar.sh,mkdisco.sh,corre.sh,mbr.py,banderas.py,sistema-init.sh} .
cp "$AQUI/sistema-init-dio.sh" sistema-init.sh
sed -i 's|^cp sistema-init.sh sis/sbin/init|cp loopdio sis/bin/loopdio; cp sistema-init.sh sis/sbin/init|' armar.sh
REPO=$(cd "$AQUI/../../../../.." && pwd); sed -i "s|^REPO=.*|REPO=$REPO|" armar.sh
# (el BusyBox estatico de esta maquina no trae blkid, el del sistema si: el de esta maquina va dentro del initramfs; sus bibliotecas ya las copia armar.sh)
sed -i '/^cp "\$BB" irf\/bin\/busybox/a cp /usr/sbin/blkid irf/bin/blkid' armar.sh
gcc -static -O1 -o loopdio "$AQUI/loopdio.c"
for p in "$@"; do case $p in
arma) bash armar.sh >/dev/null && bash mkdisco.sh base.img ${MB:-3072} ;;
mem0|mem1)
	cp --sparse=always base.img m.img; cp base.img.uuid m.img.uuid
	KILL_TRAS= TOPE=500 bash corre.sh m m.img "px.fase=escribe px.modo=noatime px.dio=${p#mem} px.mem=1 px.seg=5 rocola.datos_mb=2048" >/dev/null
	echo "== $p"; grep -a "##PX## \(loopdio\|dio de\|MEM\|linea 7\|TERMINO\)" serie-m.txt | sed 's/^##PX##/  /'; rm -f m.img ;;
corte*)
	N=c$p; cp --sparse=always base.img $N.img; cp base.img.uuid $N.img.uuid
	case $p in corte1) K=3 ;; corte2) K=9 ;; *) K=20 ;; esac
	KILL_TRAS=$K bash corre.sh $N $N.img "px.fase=escribe px.modo=noatime px.dio=1 px.seg=600 rocola.datos_mb=2048" >/dev/null
	echo "== $p (con E/S directa, corte a los $K s): sucias $(grep -a '##PX## VI' serie-$N.txt | grep -c dirty) de $(grep -ac '##PX## VI' serie-$N.txt); $(grep -a '##PX## loopdio' serie-$N.txt)"
	echo "   desde fuera tras el corte: $(python3 banderas.py $N.img | tr '\n' ' ')"
	TOPE=300 bash corre.sh ${N}r $N.img "px.fase=revisa px.modo=noatime rocola.datos_mb=2048" >/dev/null
	grep -a "##PX## AL-MONTAR\|##PX## e2fsck" serie-${N}r.txt | sed 's/^##PX##/  /'
	L=$(losetup -f --show -o 1048576 $N.img); echo "   ntfsfix -n: $(ntfsfix -n $L 2>&1 | tr '\n' ' ' | cut -c1-200)"; losetup -d $L; rm -f $N.img ;;
esac; done
