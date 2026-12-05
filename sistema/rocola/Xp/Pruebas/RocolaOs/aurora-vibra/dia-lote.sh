#!/bin/bash
# dia-lote.sh PROGRAMA: todas las capturas de «la aurora de dia» (arreglo 52): horas x opciones, con letra y sin ella, mas dos controles. 3 a la vez.
G=$(cd "$(dirname "$0")" && pwd); prog="$1"; F=2026-12-05
lanza() { while [ "$(jobs -rp | wc -l)" -ge 3 ]; do sleep 2; done; bash "$G/dia.sh" "$prog" "$1" "$F $2" "$3" 90,96,102,108 > /dev/null 2>&1 & }
for h in 1000:10:00 1300:13:00 1700:17:00 1830:18:30; do
  n=${h%%:*}; t=${h#*:}
  for o in 0 1 2 3; do
    lanza "h${n}_o$o" "$t" "aurora_suave=1\naurora_dia=$o\n"
    lanza "h${n}_o${o}_sinletra" "$t" "aurora_suave=1\naurora_dia=$o\nletra_cielo=0\n"
  done
done
lanza h2300_o0 23:00 "aurora_suave=1\naurora_dia=0\n"
lanza h2300_o3 23:00 "aurora_suave=1\naurora_dia=3\n"
lanza h2300_o0_sinletra 23:00 "aurora_suave=1\naurora_dia=0\nletra_cielo=0\n"
lanza h1300_o0_vibra0 13:00 "aurora_suave=1\naurora_vibra=0\n"
lanza h1300_o0_suave0 13:00 "aurora_suave=0\naurora_dia=0\n"
wait
echo fin > "$G/../../../../../../arreglos52/aurora-w/lote.fin" 2>/dev/null
touch /root/rocola-trabajo/arreglos52/aurora-w/lote.fin
