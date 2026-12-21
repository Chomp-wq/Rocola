#!/bin/bash
# LA PRUEBA DEL INFINITO CON LA ROCOLA ENTERA (la 59; RocolaOs.Infinito.cs y RocolaOs.InfinitoFila.cs). Arranca la rocola de telefono-fila (musica INVENTADA de
# datos.sh: tonos de 25 s, sin generos; uno es «Corridos de la Sierra Alta» de «Banda Relámpago»), sin sonido de verdad y sin Spotify, y la maneja por la API del
# telefono (vivo.py): el dueno enciende ∞; suena sola sin cobrar; lo pagado va antes; el encargado recibe 403; no repite; los corridos no salen; apagar quita lo
# suyo de la fila; nada del infinito queda en el estado vivo. Nada de esto es el A4 ni un telefono de verdad.
#   bash prueba.sh PROGRAMA      (carpeta con rocola-xp.dll, o aot:CARPETA)
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA}"
W=${W:-/tmp/rocola-infinito}
export W SOLO_CORRE=1 SEGUNDOS=${SEGUNDOS:-600} PUERTO=${PUERTO:-18851}
export EXTRA_ENV="ROCOLA_INF_MIN_SEG=5 ${EXTRA_ENV:-}"   # (la musica inventada son tonos de 25 s: el limite de 1:30 del infinito, bajado)
bash "$G/../telefono-fila/prueba.sh" "$prog" > "$W.enlaces" 2>&1 &
PADRE=$!
for i in $(seq 1 240); do [ "$(grep -c '^http' "$W.enlaces" 2>/dev/null)" -ge 2 ] && break; sleep 0.5; done
D=$(sed -n 1p "$W.enlaces"); E=$(sed -n 2p "$W.enlaces")
if [ -z "$D" ]; then echo "MAL   la rocola no arranco"; cat "$W.enlaces"; kill $PADRE 2>/dev/null; exit 1; fi
python3 "$G/vivo.py" "$D" "$E" "$W/datos"; r=$?
P=$(cat "$W/pid" 2>/dev/null); [ -n "$P" ] && kill "$P" 2>/dev/null
wait $PADRE 2>/dev/null
exit $r
