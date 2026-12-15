#!/bin/bash
# armar.sh: las piezas de las pruebas de la 55 (B21 ntfsck, B22 vigilante, B23 memoria) en QEMU, como Pruebas/Disco/ntfs-limpio:
#  irf.cpio.gz  el initramfs: el init EXACTO del repositorio + BusyBox 1.37 estatico (BB=) + ntfsck estatico (NK=) + e2fsck y bibliotecas de esta maquina
#  sistema.img  un sistema de prueba: BusyBox init con /etc/inittab, rcS/rcK de Buildroot, los S01vigilante y S99... DEL REPOSITORIO donde se
#               prueban, y S98prueba (sistema-prueba.sh) que hace lo que pida px.fase= en la linea del nucleo
# Necesita: BB=busybox estatico (1.37.0 con los parches y la configuracion de Buildroot 2026.02.3 + busybox.fragment), NK=ntfsck estatico
# (ntfsprogs-plus 3fe8904, LDFLAGS=-all-static), BR=las fuentes de Buildroot 2026.02.3 (rcS, rcK).
set -e
cd "$(dirname "$0")"
REPO=${REPO:-$(cd ../../../.. && pwd)}
B=$REPO/sistema/board/rocola
BB=${BB:?pon BB=ruta del busybox estatico}; NK=${NK:?pon NK=ruta del ntfsck estatico}; BR=${BR:?pon BR=las fuentes de Buildroot 2026.02.3}
LIBS=/lib/x86_64-linux-gnu
copia_libs() { mkdir -p "$1"; for l in ld-linux-x86-64.so.2 libext2fs.so.2 libcom_err.so.2 libblkid.so.1 libuuid.so.1 libe2p.so.2 libc.so.6 libm.so.6 libresolv.so.2; do cp -L $LIBS/$l "$1/$l"; done; }
rm -rf irf; mkdir -p irf/{bin,dev,proc,sys,disco,raiz,etc,lib}
cp "$BB" irf/bin/busybox; ln -s busybox irf/bin/sh
cp /usr/sbin/e2fsck irf/bin/e2fsck; copia_libs irf/lib; ln -s lib irf/lib64
[ -n "$SIN_NTFSCK" ] || cp "$NK" irf/bin/ntfsck
cp "$B/initramfs/init" irf/init; chmod 755 irf/init
(cd irf && find . | cpio -o -H newc --quiet | gzip -1 > ../irf.cpio.gz)
rm -rf sis; mkdir -p sis/{bin,sbin,usr/bin,usr/sbin,dev,proc,sys,tmp,etc/init.d,lib,run,var,rocola/datos,rocola/disco}
ln -s ../run sis/var/run
cp "$BB" sis/bin/busybox; ln -s busybox sis/bin/sh
copia_libs sis/lib; ln -s lib sis/lib64
cp /usr/sbin/mke2fs sis/sbin/mke2fs; cp /usr/sbin/e2fsck sis/bin/e2fsck
echo 55 > sis/etc/rocola-sistema-version
ln -s ../bin/busybox sis/sbin/init
cat > sis/etc/inittab <<'EOT'
::sysinit:/bin/busybox --install -s
::sysinit:/bin/mount -t proc proc /proc
::sysinit:/bin/mount -t sysfs sysfs /sys
::sysinit:/bin/mount -t tmpfs tmpfs /tmp
::sysinit:/bin/mount -t tmpfs tmpfs /run
::sysinit:/etc/init.d/rcS
::shutdown:/etc/init.d/rcK
::shutdown:/bin/umount -a -r
EOT
cp "$BR/package/initscripts/init.d/rcS" "$BR/package/initscripts/init.d/rcK" sis/etc/init.d/
[ -f "$B/rootfs_overlay/etc/init.d/S01vigilante" ] && cp "$B/rootfs_overlay/etc/init.d/S01vigilante" sis/etc/init.d/
cp sistema-prueba.sh sis/etc/init.d/S98prueba; chmod 755 sis/etc/init.d/*
cp "$B/rootfs_overlay/usr/bin/rocola" sis/usr/bin/rocola
mkdir -p sis/etc/acpi/PWRF; cp "$B/rootfs_overlay/etc/acpi/PWRF/00000080" sis/etc/acpi/PWRF/
# (B23) memoria.c, el que llena la memoria: hecho aqui con el gcc de la maquina (estatico) o el que diga MEMORIA=
if [ -z "$MEMORIA" ] && command -v gcc >/dev/null; then gcc -O2 -static -pthread -o sis/usr/bin/memoria memoria.c; fi
[ -n "$MEMORIA" ] && cp "$MEMORIA" sis/usr/bin/memoria
rm -f sistema.img; mke2fs -q -t ext4 -L SISTEMA -d sis -F sistema.img 96M
rm -rf dsem; mkdir -p dsem/xp; for i in $(seq 1 50); do head -c $((i*997)) /dev/urandom > dsem/xp/t$i.txt; done
echo "creditos=3" > dsem/xp/rocola_estado.txt
rm -f datos.img; truncate -s 256M datos.img
mke2fs -q -t ext4 -L DATOS -d dsem -F datos.img
echo armado
