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
export DUR=${DUR:-25}   # (tonos de 25 s: telefono-fila los hace de 120, y con esos esta prueba no alcanza a oir cuatro seguidas)
export W SOLO_CORRE=1 SEGUNDOS=${SEGUNDOS:-600} PUERTO=${PUERTO:-18851}
export EXTRA_ENV="ROCOLA_INF_MIN_SEG=5 ${EXTRA_ENV:-}"   # (la musica inventada son tonos de 25 s: el limite de 1:30 del infinito, bajado)
bash "$G/../telefono-fila/prueba.sh" "$prog" > "$W.enlaces" 2>&1 &
PADRE=$!
for i in $(seq 1 240); do [ "$(grep -c '^http' "$W.enlaces" 2>/dev/null)" -ge 2 ] && break; sleep 0.5; done
D=$(sed -n 1p "$W.enlaces"); E=$(sed -n 2p "$W.enlaces")
if [ -z "$D" ]; then echo "MAL   la rocola no arranco"; cat "$W.enlaces"; kill $PADRE 2>/dev/null; exit 1; fi
python3 "$G/vivo.py" "$D" "$E" "$W/datos"; r=$?
# (fiesta-9) REABRIR CON UNA DEL INFINITO SONANDO (lo del vigilante de memoria: SIGUSR1): sigue en ella, sin creditos; y con el ∞ apagado, no sigue
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
d=$W/datos
abre() {
    ( cd "$d" && exec env ROCOLA_INF_MIN_SEG=5 ROCOLA_PANTALLA="fuera:${PANTALLA:-1024x768}" ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$W/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
        ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO \
        ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff "${RX[@]}" > "$W/salida-$1.txt" 2>&1 ) &
    NUEVA=$!
}
cierra() { kill -"$1" "$2" 2>/dev/null; for i in $(seq 1 60); do kill -0 "$2" 2>/dev/null || return 0; sleep 0.5; done; kill -9 "$2" 2>/dev/null; }
P=$(cat "$W/pid" 2>/dev/null); [ -n "$P" ] || exit 1
python3 "$G/reabre.py" antes "$D" "$d" "$W/reabre.json" || r=1
cierra USR1 "$P"; wait $PADRE 2>/dev/null
grep -q '^sonando=I|' "$d/rocola_estado.txt" && echo "BIEN  cerrada con SIGUSR1: el estado guarda la del infinito (sonando=I)" || { echo "MAL   el estado no guarda la del infinito"; r=1; }
abre 2; python3 "$G/reabre.py" despues "$D" "$d" "$W/reabre.json" || r=1
cierra USR1 "$NUEVA"; wait $NUEVA 2>/dev/null
sed -i 's/^infinito_on=1/infinito_on=0/' "$d/rocola_os.txt"
abre 3; python3 "$G/reabre.py" apagado "$D" "$d" "$W/reabre.json" || r=1
cierra TERM "$NUEVA"; wait $NUEVA 2>/dev/null
exit $r
