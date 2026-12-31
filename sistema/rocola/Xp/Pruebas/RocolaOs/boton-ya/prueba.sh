#!/bin/bash
# prueba.sh [SEGUNDOS] : el boton un cuadro antes (boton_ya, RocolaOs/RocolaOs.BotonYa.cs), con 0 y con 1. Lee LEEME.md. W: la carpeta de trabajo; BIN: la del arnes ya compilado (si no, se compila).
set -u
G=$(cd "$(dirname "$0")" && pwd); W=${W:-/tmp/boton-ya}; seg=${1:-15}; P=$(cd "$G/../../../.." && pwd)
rm -rf "$W"; mkdir -p "$W/src" "$W/falso"; cp "$G/Arnes.cs" "$G/Arnes.csproj" "$W/src/"
gcc -O2 -shared -fPIC -o "$W/falso/libdrm.so.2" "$G/falso.c" -lpthread || exit 1
for l in libgbm.so.1 libEGL.so.1 libGLESv2.so.2; do ln -sf libdrm.so.2 "$W/falso/$l"; done
BIN=${BIN:-}
if [ -z "$BIN" ]; then
  BIN="$W/bin"; ( cd "$W/src" && dotnet build Arnes.csproj -c Release -o "$BIN" -p:Programa="$P" -nodeReuse:false -p:UseSharedCompilation=false 2>&1 | grep -E " error |rror\(s\)" | sort -u )
fi
[ -f "$BIN/Arnes.dll" ] || { echo "MAL   no compilo"; exit 1; }
# con prioridad de tiempo real si se puede: aqui lo que se mide es el reparto de los barridos, no la carga de la maquina
RT=""; chrt -f 10 true 2>/dev/null && RT="chrt -f 10"
corre() { FIFO="$W/fifo" LD_LIBRARY_PATH="$W/falso" ${TASKSET:-taskset -c 0,1} $RT dotnet "$BIN/Arnes.dll" "$@" 2>&1; }
val() { sed -n "s/.* $2=\([0-9.]*\).*/\1/p" <<< "$1" | head -1; }
bien=0; mal=0; si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
menor() { python3 -c "import sys; sys.exit(0 if float(sys.argv[1]) <= float(sys.argv[2]) else 1)" "$1" "$2"; }
for m in "normal - 300" "clases - 300" "clases - 60" "bar - 300" "bar raro 60" "bar renueva 100"; do
  r0=$(corre 0 "$seg" $m); r1=$(corre 1 "$seg" $m); echo "$r0"; echo "$r1"
  for r in "$r0" "$r1"; do si "$m: ningun buffer mal usado, ningun cuadro fuera de orden y ningun cambio rechazado" [ "$(val "$r" violaciones)$(val "$r" fallos)$(val "$r" sin_aviso)" = 000 ]; done
  si "$m: con boton_ya=0 nunca mas de 3 imagenes por superficie (con 1 se estrena la cuarta, la que en el bar se quedo congelada)" menor "$(val "$r0" buffers)" 3
  si "$m: la mediana baja ($(val "$r0" p50) a $(val "$r1" p50) ms)" menor "$(val "$r1" p50)" "$(val "$r0" p50)"
  si "$m: no se repiten mas barridos que con boton_ya=0 ($(val "$r0" repetidos) y $(val "$r1" repetidos); se dejan pasar 3)" menor "$(val "$r1" repetidos)" "$(($(val "$r0" repetidos) + 3))"
done
r=$(F_FLIP=200 corre 1 6 clases - 100); si "un cambio rechazado: vuelve solo al modo de antes" grep -q "no acepto un cambio" <<< "$r"
r=$(F_AVISO=200 corre 1 6 clases - 100); si "un aviso perdido: vuelve solo al modo de antes" grep -q "no aviso de un cambio" <<< "$r"
# UNA SEÑAL cada 3 ms al hilo que dibuja (en el bar, la de un programa que acaba): corta la espera del barrido y no debe contar como un aviso perdido.
# La 34 es la que .NET siempre atiende. Con el Kms.cs de antes: 42 a 52 sin aviso, 84 a 86 cambios rechazados, y con 1 volvia solo al modo de antes
senales() { python3 - "$BIN/Arnes.dll" <<'P'
import ctypes, os, subprocess, sys, time
time.sleep(1.5); c = ctypes.CDLL(None); ps = [int(x) for x in subprocess.run(['pgrep', '-x', 'dotnet'], capture_output=True, text=True).stdout.split()]
ps = [p for p in ps if sys.argv[1] in open('/proc/%d/cmdline' % p).read().split('\0')]; t = time.time(); n = 0
while ps and time.time() - t < 5:
    for p in ps: n += c.syscall(234, p, p, 34) == 0
    time.sleep(.003)
print(n)
P
}
for b in 0 1; do
  senales > "$W/senales.txt" & r=$(corre $b 8 clases - 100); wait $!; echo "$r"
  si "con $(cat "$W/senales.txt") señales, boton_ya=$b: ningun aviso perdido ni cambio rechazado" [ "$(val "$r" violaciones)$(val "$r" fallos)$(val "$r" sin_aviso)$([ "$(cat "$W/senales.txt")" -gt 500 ] && echo si)" = 000si ]
done
echo; [ $mal = 0 ] && echo "TODO BIEN ($bien comprobaciones)" || echo "$mal MAL y $bien bien"
[ $mal = 0 ]
