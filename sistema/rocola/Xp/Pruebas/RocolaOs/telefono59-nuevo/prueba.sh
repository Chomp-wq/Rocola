#!/bin/bash
# LA PRUEBA DE LO QUE EL SERVIDOR DE LA ROCOLA LE DA AL CELULAR NUEVO (la 59; RocolaOs/RocolaOs.Celular59*.cs, contrato enc59/API.md). La rocola ENTERA
# fuera de pantalla, con la tarjeta con reloj (reloj.c) para que suene lo que dura cada cancion, musica INVENTADA y el «telefono» es api.py contra
# 127.0.0.1. Nada de esto es un telefono, el A4 ni una tarjeta de verdad; nada se apaga ni se reinicia (guion y reinicio FINGIDOS).
#   bash prueba.sh PROGRAMA [escenas]      PROGRAMA: carpeta con rocola-xp.dll o aot:CARPETA      escenas: poda fila tope busca cambios rocola reabre lenta abierto revisar spotify apagada letra parpadeo
#   W (carpeta de trabajo), D0 (datos con musica/), PUERTO (usa tambien PUERTO+8 y +9), API y FALSO (la API de Spotify y el Soloist falsos compilados; ver catalogo/prueba.sh)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
export ESCENAS="${*:-poda fila tope busca cambios rocola reabre lenta abierto revisar spotify apagada letra parpadeo}"
W=${W:-/root/rocola-trabajo/v59/telefono59-nuevo}
D0=${D0:-/tmp/rocola-infinito/datos0}
export PUERTO=${PUERTO:-19441}
if [ "${prog#aot:}" != "$prog" ]; then export RX="$(cd "${prog#aot:}" && pwd)/rocola-xp"; else export RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"; fi
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
gcc -shared -fPIC -O2 -o "$W/lento.so" "$G/lento.c" -ldl || { echo "MAL   no compila lento.c"; exit 1; }
export W D0
exec python3 "$G/api.py"
