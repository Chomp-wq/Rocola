#!/bin/bash
# Arma las piezas: initramfs (el init EXACTO del repositorio + BusyBox + e2fsck), sistema.img de prueba (con sistema-init.sh como /sbin/init)
# y datos2g.img (lo aprendido de 2048 MB, ext4, con algo dentro). Necesita: BB=busybox estatico (el 1.37 con la configuracion de Buildroot,
# ver LEEME.md), y el mke2fs, el e2fsck y las bibliotecas de esta maquina (el mke2fs del sistema usa instrucciones del A4 que QEMU no tiene).
set -e
cd "$(dirname "$0")"
REPO=$(cd ../../../../.. && pwd)
INIT=$REPO/sistema/board/rocola/initramfs/init
BB=${BB:?pon BB=ruta del busybox estatico}
CONF=${MKE2FS_CONF:-/etc/mke2fs.conf}
LIBS=/lib/x86_64-linux-gnu
copia_libs() { mkdir -p "$1"; for l in ld-linux-x86-64.so.2 libext2fs.so.2 libcom_err.so.2 libblkid.so.1 libuuid.so.1 libe2p.so.2 libc.so.6 libm.so.6 libresolv.so.2; do cp -L $LIBS/$l "$1/$l"; done; }
rm -rf irf; mkdir -p irf/{bin,dev,proc,sys,disco,raiz,etc,lib}
cp "$BB" irf/bin/busybox; ln -s busybox irf/bin/sh
cp /usr/sbin/e2fsck irf/bin/e2fsck; copia_libs irf/lib; ln -s lib irf/lib64
cp "$INIT" irf/init; chmod 755 irf/init
(cd irf && find . | cpio -o -H newc --quiet | gzip -1 > ../irf.cpio.gz)
rm -rf sis; mkdir -p sis/{bin,sbin,dev,proc,sys,tmp,etc,lib,run,rocola/datos,rocola/disco}
cp "$BB" sis/bin/busybox; ln -s busybox sis/bin/sh
copia_libs sis/lib; ln -s lib sis/lib64
cp "$CONF" sis/etc/mke2fs.conf; cp /usr/sbin/mke2fs sis/sbin/mke2fs; cp /usr/sbin/e2fsck sis/bin/e2fsck
echo 48 > sis/etc/rocola-sistema-version
cp sistema-init.sh sis/sbin/init; chmod 755 sis/sbin/init
rm -f sistema.img; mke2fs -q -t ext4 -L SISTEMA -d sis -F sistema.img 96M
rm -rf dsem; mkdir -p dsem/xp; for i in $(seq 1 200); do head -c $((i*997)) /dev/urandom > dsem/xp/t$i.txt; done
echo "creditos=3" > dsem/xp/rocola_estado.txt
rm -f datos2g.img; truncate -s 2048M datos2g.img
MKE2FS_CONFIG=$CONF mke2fs -q -t ext4 -L DATOS -d dsem -E lazy_itable_init=0,lazy_journal_init=0 -F datos2g.img
echo armado
