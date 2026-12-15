#!/bin/bash
# dano.sh DISCO.img N [BASE.img] : un dano A PROPOSITO peor que el de un apagon: N archivos de musica quedan con su registro del MFT marcado «libre»
# (el bit «en uso», byte 0x16, a 0), como si el apagon hubiera caido a media escritura del MFT: las carpetas siguen apuntando a ellos.
# Los archivos y su numero se buscan en BASE.img (la imagen de partida: tras un apagon ntfs-3g no monta un NTFS con el espejo desigual;
# la musica no se toca al escribir, asi que su numero es el mismo). Comprueba antes que el registro sea el de ese archivo (firma FILE y su numero en 0x2C). Escribe en salida los archivos danados.
set -e
D=$1; N=${2:-5}; BASE=${3:-$1}
LB=$(losetup -f --show -r -o 1048576 "$BASE"); mkdir -p mnt-dano
read -r CL < <(ntfsinfo -m $LB | sed -n 's/.*Cluster Size: //p'); read -r LCN < <(ntfsinfo -m $LB | sed -n 's/.*LCN of Data Attribute for FILE_MFT: //p')
ntfs-3g -o ro $LB mnt-dano; mapfile -t F < <(cd mnt-dano && find Musica -type f -name '*.mp3' | sort | awk 'NR % 97 == 5' | head -$N)
declare -a I; for f in "${F[@]}"; do I+=($(stat -c %i "mnt-dano/$f")); done; umount mnt-dano; rmdir mnt-dano; losetup -d $LB
L=$(losetup -f --show -o 1048576 "$D")
for k in "${!F[@]}"; do
  o=$(( LCN * CL + ${I[$k]} * 1024 ))
  [ "$(dd if=$L bs=1 skip=$o count=4 2>/dev/null)" = FILE ] || { echo "registro ${I[$k]}: sin firma FILE"; exit 1; }
  n=$(dd if=$L bs=1 skip=$((o + 44)) count=4 2>/dev/null | od -An -tu4 | tr -d ' ')
  [ "$n" = "${I[$k]}" ] || { echo "registro ${I[$k]}: dice $n"; exit 1; }
  printf '\000\000' | dd of=$L bs=1 seek=$((o + 22)) conv=notrunc 2>/dev/null
  echo "${F[$k]}"
done
sync; losetup -d $L
