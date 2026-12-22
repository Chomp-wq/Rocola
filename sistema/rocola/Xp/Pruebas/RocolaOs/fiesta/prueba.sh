#!/bin/bash
# EL MODO FIESTA CON LA ROCOLA ENTERA (la 59): creditos al centavo antes, durante y despues; apagon a media fiesta; terminar con fila; las 8 AM;
# otro dia; el infinito del celular nuevo. Fuera de pantalla, tarjeta con reloj, musica INVENTADA; no es el A4 ni un telefono.
#   bash prueba.sh PROGRAMA [escenas]    PROGRAMA: carpeta con rocola-xp.dll    escenas: libres tope infinito amanece
#   W, D0 (datos con musica/), PUERTO (usa tambien +8 y +9)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
export ESCENAS="${*:-libres tope infinito amanece}"
export W=${W:-/tmp/rocola-fiesta} D0=${D0:-/tmp/rocola-infinito/datos0} PUERTO=${PUERTO:-19481}
export RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
exec python3 "$G/fiesta.py"
