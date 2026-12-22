#!/bin/bash
# apaga.sh PROGRAMA [ANTES.txt]: los renglones de rocola_os.txt que apagan TODOS los interruptores que PROGRAMA tiene y la version anterior no (de fabrica, la 58).
# Con eso puesto la rocola debe quedar como la anterior: lo usan las baterias que comparan con el programa de antes, en lugar de una lista escrita a mano.
#   ANTES.txt = salida ordenada de «rocola-xp --claves» de la version anterior (claves-58.txt). Al cerrar una version: rocola-xp --claves | grep -P '\t' | LC_ALL=C sort
set -u
G=$(cd "$(dirname "$0")" && pwd); P=${1:?uso: apaga.sh PROGRAMA}; A=${2:-$G/claves-58.txt}
command -v dotnet >/dev/null || export PATH=/root/.dotnet:$PATH
if [ "${P#aot:}" != "$P" ]; then RX=("${P#aot:}/rocola-xp"); else RX=(dotnet "$P/rocola-xp.dll"); fi
T=$(mktemp -d); mkdir -p "$T/d" "$T/r"
ROCOLA_OS=1 ROCOLA_DATOS=$T/d ROCOLA_RUN=$T/r ROCOLA_ALSA=null "${RX[@]}" --claves 2>/dev/null | grep -P '\t' | awk -F'\t' 'NR==FNR{v[$1]=1;next} !($1 in v) && $3=="1 o 0"{print $1"=0"}' "$A" - | LC_ALL=C sort
rm -rf "$T"
