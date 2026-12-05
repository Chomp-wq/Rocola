#!/bin/bash
# hace.sh NOMBRE : crea nombre.img (64 MB NTFS) con carpetas y archivos
set -e
N=$1; I=/root/rocola-trabajo/s481/ntfsck/$N.img
rm -f $I; truncate -s 64M $I
mkntfs -F -Q -q -L PRUEBA $I >/dev/null
M=/root/rocola-trabajo/s481/ntfsck/m_$N; mkdir -p $M
ntfs-3g $I $M -o rw
for d in a b c; do mkdir -p $M/$d/sub; for i in 1 2 3 4 5 6; do head -c $((i*50000)) /dev/urandom > $M/$d/f$i.bin; head -c 3000 /dev/urandom > $M/$d/sub/g$i.bin; done; done
for i in $(seq 1 120); do echo "x$i" > $M/a/corto$i.txt; done
sync; umount $M; rmdir $M
