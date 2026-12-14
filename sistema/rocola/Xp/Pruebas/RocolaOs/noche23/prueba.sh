#!/bin/bash
# EL MODO NOCHE A LAS 23:00, PUESTO UNA VEZ, SIN PISAR LA CONFIGURACION (la 55; RocolaOs/RocolaOs.Noche23.cs). La rocola entera fuera de pantalla con un
# rocola_config.txt como el del bar (modo billar, ecualizador del dueno, carpeta de musica, el cielo, la noche a las 22) y sin la marca noche_desde_23:
#   primero   al arrancar, de rocola_config.txt SOLO cambia noche_desde (22 -> 23); todo lo demas queda igual (el 14-12-2026, al juntar, el paso de una vez
#             corria en RocolaOs.Arranca, antes de LoadConfigPrefs, y SaveConfigPrefs escribia el archivo entero con los valores de fabrica: con el
#             rocola_config.txt del bar cambiaban 10 claves, entre ellas local_auto, eq_dueno_billar y dir)
#   segundo   otro arranque con la hora puesta a mano (21) no cambia nada (la marca ya esta)
#   bash prueba.sh PROGRAMA   (la carpeta con rocola-xp.dll)
set -u
prog="${1:?uso: prueba.sh PROGRAMA}"; prog=$(cd "$prog" && pwd)
W=${W:-/tmp/rocola-noche23}; rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
D=$W/datos; mkdir -p "$D/run" "$W/musica/Artista/Disco"
cat > "$D/rocola_config.txt" <<EOF
gpu=1
local_auto=1
noche=1
noche_pct=80
noche_desde=22
noche_hasta=7
noche_graves=8
eq_dueno=1.0;0.0;0.0;0.0;0.0;0.0;0.0;0.0;0.0;-1.0
eq_dueno_billar=-2.5;-2.5;-4.5;-2.5;-1.5;-0.5;0.0;0.0;0.0;0.0
cielo_azul=35
cielo_negro=58
disco=ssd
dir=$W/musica
EOF
cp "$D/rocola_config.txt" "$W/antes.txt"
corre() { ( cd "$D" && ROCOLA_OS=1 ROCOLA_DATOS="$D" ROCOLA_RUN="$D/run" ROCOLA_PANTALLA=fuera:1024x768 timeout -s TERM "${1:-25}" dotnet "$prog/rocola-xp.dll" > "$W/salida-$2.txt" 2>&1 ); }
igual_salvo() {   # A B CLAVE: las claves de A tienen el mismo valor en B, salvo CLAVE
  python3 - "$1" "$2" "$3" <<'PY'
import sys
def lee(p):
    d = {}
    for l in open(p, encoding='utf-8', errors='replace'):
        l = l.rstrip('\r\n')
        if '=' in l: k, v = l.split('=', 1); d[k] = v.rstrip('\r')
    return d
a, b, salvo = lee(sys.argv[1]), lee(sys.argv[2]), sys.argv[3]
dif = [k for k in a if k != salvo and a[k] != b.get(k)]
for k in dif: print('   ', k, ':', a[k], '->', b.get(k, '(falta)'))
sys.exit(1 if dif else 0)
PY
}
corre 25 1
si "primero: de rocola_config.txt solo cambia noche_desde (modo billar, ecualizador, carpeta y cielo intactos)" igual_salvo "$W/antes.txt" "$D/rocola_config.txt" noche_desde
si "primero: noche_desde=23" grep -qE '^noche_desde=23'$'\r''?$' "$D/rocola_config.txt"   # (XP lo escribe con CRLF)
si "primero: la marca noche_desde_23=1 en rocola_os.txt" grep -qx 'noche_desde_23=1' "$D/rocola_os.txt"
si "primero: la bitacora lo dice" grep -q 'el modo noche pasa UNA vez a empezar a las 23:00' "$D/rocola_os_bitacora.txt"
sed -i -E 's/^noche_desde=23(\r?)$/noche_desde=21\1/' "$D/rocola_config.txt"; cp "$D/rocola_config.txt" "$W/antes2.txt"
si "segundo: la hora puesta a mano (21) en el archivo" grep -qE '^noche_desde=21'$'\r''?$' "$W/antes2.txt"
corre 25 2
si "segundo: la hora puesta a mano (21) se respeta y nada mas cambia" igual_salvo "$W/antes2.txt" "$D/rocola_config.txt" ninguna
si "segundo: sigue noche_desde=21" grep -qE '^noche_desde=21'$'\r''?$' "$D/rocola_config.txt"
si "segundo: el paso de una vez no se repite" test "$(grep -c 'el modo noche pasa UNA vez' "$D/rocola_os_bitacora.txt")" = 1
echo "TOTAL: $bien BIEN, $mal MAL"
