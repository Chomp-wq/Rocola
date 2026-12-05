#!/bin/bash
# dia-lote3.sh PROGRAMA: las capturas de la opcion 3 de la aurora de dia (con letra y sin ella) a las 10, 13, 17 y 18:30, 3 a la vez
G=$(cd "$(dirname "$0")" && pwd); prog="$1"; F=2026-12-05
lanza() { while [ "$(jobs -rp | wc -l)" -ge 3 ]; do sleep 2; done; bash "$G/dia.sh" "$prog" "$1" "$F $2" "$3" 100 > /dev/null 2>&1 & }
for h in 1000:10:00 1300:13:00 1700:17:00 1830:18:30; do n=${h%%:*}; t=${h#*:}
  lanza "h${n}_o3" "$t" "aurora_suave=1\naurora_dia=3\n"; lanza "h${n}_o3_sinletra" "$t" "aurora_suave=1\naurora_dia=3\nletra_cielo=0\n"; done
wait
