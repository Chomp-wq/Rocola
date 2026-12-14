#!/bin/busybox sh
# /sbin/init del sistema de PRUEBA del NTFS (5-12-2026): ¿escribir DENTRO de datos.img (ya reservado y escrito entero) marca el NTFS sucio?
# Opciones por la linea del nucleo:
#   px.modo=noatime|lazytime   (lazytime: se remonta /rocola/disco con lazytime antes de escribir)
#   px.fase=escribe|revisa|control
#   px.dio=1                   (la 55, SF1: antes de escribir pone la E/S directa a /dev/loop1, datos.img, con loopdio; px.dio=0 la deja como hoy)
#   px.mem=1                   (escribe 400 MB dentro, los suelta de la cache y los lee: cuanta memoria de cache queda con y sin E/S directa)
#   px.seg=N                   (escribe: cuantos segundos escribe antes de apagarse solo; el que prueba lo mata antes para el corte)
/bin/busybox --install -s /bin
export PATH=/bin:/sbin
mount -t proc proc /proc; mount -t sysfs sysfs /sys; mount -t tmpfs tmpfs /tmp
P() { echo "##PX## $*" > /dev/console; }
arg() { tr ' ' '\n' < /proc/cmdline | sed -n "s/^px\.$1=//p" | head -1; }
DIO=$(arg dio); MEM=$(arg mem); MODO=$(arg modo); FASE=$(arg fase); SEG=$(arg seg); [ -n "$SEG" ] || SEG=60
VI=$(ls /proc/fs/ntfs3/*/volinfo | head -1)
vi() { sed -n "${1}p" "$VI"; }
O=/rocola/disco/rocola-os
P "ARRANQUE fase=$FASE modo=$MODO uptime $(cut -d' ' -f1 /proc/uptime)"
P "montajes: $(grep -E ' /rocola' /proc/mounts | cut -d' ' -f1-4 | tr '\n' ';')"
P "AL-MONTAR (linea 6, lo que vio al montar = lo que veria Windows XP): $(vi 6)   AHORA (linea 7): $(vi 7)"
P "datos.img: $(ls -ln $O/datos.img | awk '{print $5}') bytes; du $(du -k $O/datos.img | cut -f1) KB"
if [ "$MODO" = lazytime ]; then mount -o remount,lazytime /rocola/disco && P "remontado con lazytime: $(grep ' /rocola/disco ' /proc/mounts | cut -d' ' -f4)"; fi

case "$FASE" in
falloc|lleno)
	# un archivo NUEVO de 1 GB en el NTFS: «falloc» = fallocate solo (como el agrandado de la 48.1 cuando du ya da el tamano);
	# «lleno» = fallocate y despues ceros escritos enteros (dd). Despues ext4 dentro, sync (limpia la marca) y a escribir.
	F=$O/prueba.img; rm -f $F
	fallocate -l 1073741824 $F || P "fallocate fallo"
	[ "$FASE" = lleno ] && dd if=/dev/zero of=$F bs=1048576 count=1024 conv=notrunc 2>/dev/null
	P "du del nuevo: $(du -k $F | cut -f1) KB"
	MKE2FS_CONFIG=/etc/mke2fs.conf mke2fs -q -F -t ext4 -E lazy_itable_init=0,lazy_journal_init=0,nodiscard $F
	sync; P "tras crear y sync, linea 7: $(vi 7)"
	losetup /dev/loop3 $F; mkdir -p /tmp/p; mount -t ext4 -o noatime,dirsync /dev/loop3 /tmp/p
	P "ESCRIBIENDO"; i=0
	( while :; do P "VI t=$(cut -d' ' -f1 /proc/uptime) l7=$(vi 7) df=$(df -Pk /tmp/p | awk 'NR==2{print $3}')"; sleep 0.5; done ) &
	while [ $i -lt 1400 ]; do i=$((i+1)); dd if=/dev/urandom of=/tmp/p/f$i bs=512k count=1 2>/dev/null; [ $((i % 50)) = 0 ] && sync; done
	P "TERMINO; linea 7: $(vi 7)"; P "FIN-SIN-CORTE"; sleep 600 ;;
revisa)
	umount /rocola/datos 2>/dev/null
	e2fsck -fy /dev/loop1 > /tmp/fsck.txt 2>&1; r=$?
	P "e2fsck -fy de datos.img: salio $r"; sed 's/^/##PX##   /' /tmp/fsck.txt > /dev/console
	e2fsck -fn /dev/loop1 > /tmp/fsck2.txt 2>&1; P "e2fsck -fn otra vez: salio $? -- $(tail -1 /tmp/fsck2.txt)"
	P "linea 7 tras revisar: $(vi 7)"
	sync; P "FIN"; poweroff -f ;;
control)
	P "CONTROL: anadir un renglon a $O/control.txt (agranda un archivo del NTFS)"
	echo "renglon $(date)" >> $O/control.txt
	P "linea 7 tras anadir: $(vi 7)"
	P "ESCRIBIENDO"; sleep 2; P "linea 7 a los 2 s: $(vi 7)"; sleep 600 ;;
escribe)
	if [ "$DIO" = 1 ]; then P "loopdio: $(loopdio /dev/loop1 1 2>&1)"; fi
	P "dio de loop1 en /sys: $(cat /sys/block/loop1/loop/dio 2>&1)"
	mem() { awk '/^(MemFree|Cached|Buffers|Dirty):/ {printf "%s %d MB; ", $1, $2/1024}' /proc/meminfo; }
	if [ "$MEM" = 1 ]; then
		cd /rocola/datos; sync; echo 3 > /proc/sys/vm/drop_caches; P "MEM antes: $(mem)"
		dd if=/dev/urandom of=mem400 bs=1M count=400 conv=fsync 2>/dev/null; sync; P "MEM tras escribir 400 MB y sync: $(mem)"
		echo 3 > /proc/sys/vm/drop_caches; P "MEM tras soltar la cache: $(mem)"
		cat mem400 > /dev/null; P "MEM tras leer los 400 MB una vez: $(mem)"
		cat mem400 > /dev/null; P "MEM tras leerlos otra vez: $(mem)"
		P "linea 7 tras lo de la memoria: $(vi 7)"
		rm -f mem400; sync; cd /
	fi
	cd /rocola/datos || { P "sin /rocola/datos"; sleep 600; }
	mkdir -p px; i=0; t0=$(cut -d' ' -f1 /proc/uptime)
	P "ESCRIBIENDO"
	( while :; do P "VI t=$(cut -d' ' -f1 /proc/uptime) l6=$(vi 6) l7=$(vi 7)"; sleep 0.5; done ) &
	while :; do
		i=$((i+1)); d=px/d$((i % 40)); mkdir -p $d
		dd if=/dev/urandom of=$d/f$i bs=64k count=$((1 + i % 8)) 2>/dev/null
		echo "renglon $i" >> px/bitacora.txt
		[ $((i % 3)) = 0 ] && mv -f $d/f$i $d/g$i
		[ $((i % 5)) = 0 ] && rm -f px/d$(((i+7) % 40))/*
		[ $((i % 7)) = 0 ] && dd if=/dev/urandom of=px/fs$i bs=4k count=16 conv=fsync 2>/dev/null
		[ $((i % 50)) = 0 ] && sync
		[ $((i % 200)) = 0 ] && rm -rf px/fs*
		t=$(cut -d' ' -f1 /proc/uptime); if [ $(awk -v a=$t -v b=$t0 -v s=$SEG 'BEGIN{print (a-b>=s)}') = 1 ]; then break; fi
	done
	P "TERMINO $i vueltas; linea 7: $(vi 7)"
	P "df: $(df -Pk /rocola/datos | awk 'NR==2{print $3"/"$2}')"
	P "FIN-SIN-CORTE"; sleep 600 ;;
esac
