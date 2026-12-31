#!/bin/bash
# LOS ARREGLOS DE claude/duo-errores, cada uno con su prueba (con la 68 fallan). Musica INVENTADA y rocola fuera de pantalla: no es el A4 ni un telefono.
#   bash prueba.sh PROGRAMA      PROGRAMA: carpeta con rocola-xp.dll o aot:CARPETA      W, D0 (datos con musica/; ver telefono-fila/datos.sh), PUERTO (usa tambien +8 y +9); con API= y FALSO= (ver ../telefono59-nuevo) tambien una de Spotify FALSO
#   La pagina del celular aparte: NODE_PATH=... CHROME=... node ../celular59/ver-mas.mjs   y   letra-ajuste.mjs
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); prog="${1:?uso: prueba.sh PROGRAMA}"
export W=${W:-/tmp/rocola-duo-errores} D0=${D0:-/tmp/rocola-infinito/datos0} PUERTO=${PUERTO:-19541}
if [ "${prog#aot:}" != "$prog" ]; then export RX="$(cd "${prog#aot:}" && pwd)/rocola-xp"; else export RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"; fi
rm -rf "$W"; mkdir -p "$W/alsa" "$W/o"; mal=0
for o in --prueba-busca-pegado --prueba-tapa-vencida --prueba-letra-ajuste; do ROCOLA_OS=1 ROCOLA_DATOS="$W/o" ROCOLA_RUN="$W/o" ROCOLA_PANTALLA=fuera:64x64 ROCOLA_ALSA=null timeout 60 $RX $o 2>&1 | grep -E "^BIEN|^MAL|bien,"; [ "${PIPESTATUS[0]}" = 0 ] || mal=1; done
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
python3 "$G/entera.py" || mal=1
python3 "$G/letra.py" || mal=1
exit $mal
