#!/bin/bash
# espejo.sh DISCO.img : deja el espejo del MFT ($MFTMirr) desigual SIN marcar el NTFS (lo que dejaron 2 de 58 apagones en QEMU): cambia
# un byte de la parte usada del registro 1 del espejo (su primer atributo). ntfsck -n lo ve como «$MFT/$MFTMirr records do not match».
set -e
L=$(losetup -f --show -o 1048576 "$1")
CL=$(ntfsinfo -m $L | sed -n 's/.*Cluster Size: //p'); MIR=$(ntfsinfo -m $L | sed -n 's/.*LCN of Data Attribute for File_MFTMirr: //p')
o=$(( MIR * CL + 1024 + 0x38 ))
b=$(dd if=$L bs=1 skip=$o count=1 2>/dev/null | od -An -tu1 | tr -d ' ')
printf "\\$(printf %03o $(( (b + 1) % 256 )))" | dd of=$L bs=1 seek=$o conv=notrunc 2>/dev/null
sync; losetup -d $L
