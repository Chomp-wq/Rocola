#!/bin/bash
# LA PAGINA DE VERDAD DEL CELULAR NUEVO CONTRA LA ROCOLA DE VERDAD (la 59). La rocola entera fuera de pantalla (como telefono59-nuevo) y Chromium a 390x844
# con toque (entera.mjs). Musica INVENTADA, Spotify y Soloist FALSOS; apagar y reiniciar FINGIDOS (nada se apaga de verdad). No es el A4 ni un telefono.
#   bash entera.sh PROGRAMA [escenas]    PROGRAMA: carpeta con rocola-xp.dll o aot:CARPETA    escenas: principal apaga enlazar spotify
#   W, D0, PUERTO (usa tambien +8 y +9), API, FALSO, PW_DIR (node_modules/playwright-core), FOTOS (carpeta; si no, no quedan)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: entera.sh PROGRAMA [escenas]}"; shift
export ESCENAS="${*:-principal apaga enlazar spotify}"
export W=${W:-/tmp/rocola-celular59} D0=${D0:-/tmp/rocola-infinito/datos0} PUERTO=${PUERTO:-19471}
export FOTOS=${FOTOS:-$W/fotos} PW_DIR=${PW_DIR:-/tmp/g1tel-pw}
export PATH=$PATH:/root/.dotnet
if [ "${prog#aot:}" != "$prog" ]; then export RX="$(cd "${prog#aot:}" && pwd)/rocola-xp"; else export RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"; fi
rm -rf "$W"; mkdir -p "$W/alsa" "$FOTOS"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
# las canciones de prueba duran segundos: se alargan a 4 minutos (copiadas) para que la fila no se vacie sola mientras el navegador toca
cp -r "$D0" "$W/d0"; find "$W/d0/musica" -name '*.mp3' -print0 | while IFS= read -r -d '' f; do ffmpeg -nostdin -v error -y -stream_loop -1 -i "$f" -t 240 -map 0 -c copy "$W/largo.mp3" && mv "$W/largo.mp3" "$f"; done
export D0="$W/d0"
exec python3 "$G/entera.py"
