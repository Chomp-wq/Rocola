#!/bin/sh
# ntfsck de prueba: igual al de verdad pero, segun la linea del nucleo, tarda (px.lento=S solo en -a; px.lenton=S solo en -n) y puede ignorar TERM (px.sordo=1)
arg() { tr ' ' '\n' < /proc/cmdline | sed -n "s/^px\.$1=//p" | head -1; }
[ "$1" = -n ] && [ "$(arg n0)" = 1 ] && exit 0
L=; [ "$1" = -a ] && L=$(arg lento); [ "$1" = -n ] && L=$(arg lenton)
[ "$(arg sordo)" = 1 ] && trap '' TERM
if [ -n "$L" ]; then i=0; while [ $i -lt $L ]; do sleep 1; i=$((i+1)); done; fi
exec /bin/ntfsck.real "$@"
