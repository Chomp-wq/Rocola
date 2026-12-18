#!/bin/bash
# (la 58, telefono58) arranca una rocola de prueba con la pagina del telefono (la de telefono-fila, SOLO_CORRE=1) y le pasa regresar.mjs y dedos.mjs.
#   bash prueba.sh CARPETA_DEL_PROGRAMA [CARPETA_DE_FOTOS]     PW_DIR como en telefono-fila; con CARPETA_DE_FOTOS tambien saca las fotos de cada apartado.
P=${1:?}; F=$2; A=$(cd "$(dirname "$0")" && pwd); W=${W:-/tmp/w-telefono58}; rm -rf "$W"
(W="$W" PUERTO=${PUERTO:-18931} SOLO_CORRE=1 SEGUNDOS=1800 bash "$A/../telefono-fila/prueba.sh" "$P" > "$W.log" 2>&1 &)
for i in $(seq 1 60); do [ -s "$W.log" ] && break; sleep 1; done; sleep 3; U=$(head -1 "$W.log")
[ -n "$U" ] || { echo "MAL   la rocola de prueba no arranco"; cat "$W.log"; exit 1; }
node "$A/regresar.mjs" "$U"; r=$?
node "$A/dedos.mjs" "$U" | tail -1
[ -n "$F" ] && node "$A/capturas.mjs" "$U" "$F" dark | tail -1
[ -s "$W/pid" ] && kill "$(cat "$W/pid")" 2>/dev/null; sleep 2   # solo la rocola de prueba que arranco este guion
exit $r
