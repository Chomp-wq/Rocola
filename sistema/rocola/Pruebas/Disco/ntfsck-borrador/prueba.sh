#!/bin/bash
# prueba.sh CASO ARGS... : copia base.img, daña, corre ntfsfix -n, ntfsck -n/-a, verifica con ntfs-3g
cd /root/rocola-trabajo/s481/ntfsck; NK=$PWD/src/src/ntfsck
caso=$1; shift
cp --sparse=always base.img c.img
python3 dano.py c.img "$caso" "$@"; python3 sucio.py c.img
echo "--- ntfsfix -n (sucio+daño)"; ntfsfix -n c.img 2>&1 | tail -3; echo "rc=${PIPESTATUS[0]}"
cp --sparse=always c.img c0.img
echo "--- ntfsck -n"; $NK -n c.img 2>&1 | grep -v "completed$" | tail -15; echo "rc=${PIPESTATUS[0]}"
echo "--- ntfsck -a"; $NK -a c.img 2>&1 | grep -v "completed$" | tail -25; echo "rc=${PIPESTATUS[0]}"
echo "--- ntfsck -a otra vez"; $NK -a c.img 2>&1 | tail -2; echo "rc=${PIPESTATUS[0]}"
python3 flag.py c.img
echo "--- ntfsfix -n despues"; ntfsfix -n c.img 2>&1 | tail -2
echo "--- ntfs-3g monta y compara con el original"; M=$PWD/mp; mkdir -p $M; ntfs-3g c.img $M -o ro 2>&1 | tail -2
(cd $M && find . -type f | sort | while read f; do echo "$(md5sum < "$f" 2>/dev/null | cut -c1-32)  $f"; done) > despues.md5
(cd $M && true); umount $M; rmdir $M
sed 's#  /root/rocola-trabajo/s481/ntfsck/mp/#  ./#' ref.md5 | sed 's#^\(.\{32\}\)  .*mp/#\1  ./#' | sort -k2 > ref2.md5
sort -k2 despues.md5 > d2.md5; echo "archivos: $(wc -l < d2.md5) de $(wc -l < ref2.md5); distintos/faltan:"; diff ref2.md5 d2.md5 | grep -c '^[<>]'
