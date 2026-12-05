#!/bin/bash
# mkdisco.sh SALIDA.img TAM_MB : disco con una particion NTFS limpia: rocola-os/a/sistema.img, rocola-os/datos.img (2 GB escrito entero), control.txt
set -e
cd "$(dirname "$0")"
OUT=$1; MB=$2
rm -f part.img "$OUT"; truncate -s ${MB}M part.img
mkntfs -F -Q -q -L ROCOLA -p 2048 part.img >/dev/null 2>&1
mkdir -p mnt; ntfs-3g part.img mnt
mkdir -p mnt/rocola-os/a
cp --sparse=never sistema.img mnt/rocola-os/a/sistema.img
cp --sparse=never datos2g.img mnt/rocola-os/datos.img
printf 'set rocola_slot=a\nset rocola_otro=b\n' > mnt/rocola-os/arranque.cfg
echo "sistema de prueba" > mnt/rocola-os/a/version; echo "control" > mnt/rocola-os/control.txt
sync; umount mnt
UUID=$(blkid -s UUID -o value part.img)
truncate -s $(( MB + 1 ))M "$OUT"; python3 mbr.py "$OUT"
dd if=part.img of="$OUT" bs=1M seek=1 conv=notrunc,sparse 2>/dev/null; rm -f part.img
echo "$UUID" > "$OUT.uuid"; echo "disco $OUT listo, UUID=$UUID"
