#!/bin/bash
# disco.sh SALIDA.img TAM_MB [ARCHIVOS] : un disco con una particion NTFS hecha con mkntfs: rocola-os/a/sistema.img, rocola-os/datos.img,
# arranque.cfg y una «musica» de ARCHIVOS archivos (de fabrica 3000, de 4 KB a FMAX bytes -de fabrica 160 KB-, en 60 carpetas) para que el MFT no este vacio.
# Guarda SALIDA.img.uuid y SALIDA.img.md5 (la suma de cada archivo de la musica, para comparar despues de los cortes).
set -e
cd "$(dirname "$0")"
OUT=$1; MB=$2; N=${3:-3000}
rm -f part.img "$OUT"; truncate -s ${MB}M part.img
mkntfs -F -Q -q -L MUSICA -p 2048 part.img >/dev/null 2>&1
mkdir -p mnt; ntfs-3g part.img mnt
mkdir -p mnt/rocola-os/a mnt/Musica
cp --sparse=never sistema.img mnt/rocola-os/a/sistema.img
cp --sparse=never datos.img mnt/rocola-os/datos.img
printf 'set rocola_slot=a\nset rocola_otro=b\n' > mnt/rocola-os/arranque.cfg
python3 -I - mnt/Musica "$N" <<'EOP'
import os, sys, random
d, n = sys.argv[1], int(sys.argv[2]); r = random.Random(55)
for i in range(n):
    c = os.path.join(d, 'Artista %02d' % (i % 60)); os.makedirs(c, exist_ok=True)
    with open(os.path.join(c, 'Cancion %05d.mp3' % i), 'wb') as f: f.write(r.randbytes(r.randint(4096, int(os.environ.get("FMAX", "160000")))))
EOP
(cd mnt && find Musica -type f -exec md5sum {} + | sort -k2) > "$OUT.md5"
sync; umount mnt
UUID=$(blkid -s UUID -o value part.img)
truncate -s $(( MB + 1 ))M "$OUT"; python3 -I ../Disco/ntfs-limpio/mbr.py "$OUT"
dd if=part.img of="$OUT" bs=1M seek=1 conv=notrunc,sparse 2>/dev/null; rm -f part.img
echo "$UUID" > "$OUT.uuid"; echo "disco $OUT listo ($MB MB, $N archivos), UUID=$UUID"
