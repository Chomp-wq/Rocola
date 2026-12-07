#!/bin/busybox sh
/bin/busybox --install -s /bin
export PATH=/bin
mount -t proc proc /proc; mount -t sysfs sys /sys; mount -t devtmpfs dev /dev; mount -t tmpfs run /run
MODO=$(sed -n 's/.*modo=\([A-Za-z0-9]*\).*/\1/p' /proc/cmdline)
DD=/raiz/rocola/datos
# la funcion REAL del init del repositorio
. /datos_sincrono.sh
guarda() { # el guardado de XP (de paso con fsync, el .bak y el cambio de nombre) en $1, valor $2
	echo "v=$2" | dd of="$1/estado.tmp" conv=fsync 2>/dev/null; ln -f "$1/estado" "$1/estado.bak" 2>/dev/null; mv "$1/estado.tmp" "$1/estado"
}
case $MODO in
dirsync|nada|D)
	[ $MODO = dirsync ] && O=noatime,dirsync || O=noatime
	mount -t ext4 -o $O /dev/vda $DD || { echo "FALLO montar"; poweroff -f; }
	[ $MODO = D ] && datos_sincrono
	echo "MONTADO: $(grep ' /raiz/rocola/datos ' /proc/mounts)"
	i=1; while [ $i -le 5 ]; do guarda $DD/xp $i; i=$((i+1)); done
	echo "LISTO 5"
	sleep 30 ;;
tiempo)
	O=noatime; case "$(cat /proc/cmdline)" in *opc=dirsync*) O=noatime,dirsync ;; esac
	mount -t ext4 -o $O /dev/vda $DD
	[ "$O" = noatime ] && datos_sincrono
	for dir in grande xp; do
		read -r a _ < /proc/uptime; i=0
		while [ $i -lt 300 ]; do echo x > $DD/$dir/p$i.t.1; mv $DD/$dir/p$i.t.1 $DD/$dir/p$i.png; i=$((i+1)); done
		read -r b _ < /proc/uptime
		echo "TIEMPO $O $dir: 300 crear+renombrar de $a a $b s"
	done
	echo FIN; poweroff -f ;;
mira)
	mount -t ext4 -o noatime /dev/vda $DD
	echo "ESTADO: $(cat $DD/xp/estado 2>&1) | en xp: $(ls $DD/xp | tr '\n' ' ')"
	echo "ATTR:"; lsattr -d $DD $DD/xp $DD/grande $DD/grande/ia-xp $DD/grande/ia-xp/rocola_miniaturas $DD/xp/mesa-cache 2>&1
	echo FIN; poweroff -f ;;
idem)
	mount -t ext4 -o noatime /dev/vda $DD
	datos_sincrono; datos_sincrono
	mkdir $DD/xp/nueva $DD/grande/nueva $DD/grande/ia-xp/nueva
	echo "ATTR:"; lsattr -d $DD $DD/xp $DD/xp/nueva $DD/grande $DD/grande/nueva $DD/grande/ia-xp $DD/grande/ia-xp/nueva $DD/grande/ia-xp/rocola_miniaturas $DD/xp/mesa-cache $DD/xp/rocola_spotify_cache 2>&1
	echo "(un archivo dentro de miniaturas, sin -R no se toca)"; lsattr $DD/grande/ia-xp/rocola_miniaturas/m1.png
	echo FIN; poweroff -f ;;
esac
poweroff -f
