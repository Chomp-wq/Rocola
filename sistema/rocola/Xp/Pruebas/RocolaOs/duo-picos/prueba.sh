#!/bin/bash
# EL TRABAJO DE FONDO, POCO A POCO: --prueba-cuentas-parejas (RocolaOs.CuentasParejas.cs, con 118 000 medidas inventadas) y --prueba-letra-pareja (RocolaOs.LetraPareja.cs, con un MP3
# inventado de 110 s). Miden tiempos: con la maquina cargada pueden dar fallos falsos.
#   bash prueba.sh PROGRAMA      PROGRAMA: carpeta con rocola-xp.dll o aot:CARPETA      W (carpeta de trabajo)
# Para ver los picos con la rocola entera: mide.py y ritmo.py (sus cabeceras).
set -u
G=$(cd "$(dirname "$0")" && pwd); prog="${1:?uso: prueba.sh PROGRAMA}"; W=${W:-/tmp/rocola-duo-picos}; mkdir -p "$W/datos" "$W/run" "$W/disco"
if [ "${prog#aot:}" != "$prog" ]; then RX="$(cd "${prog#aot:}" && pwd)/rocola-xp"; else RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"; fi
[ -f "$W/c.mp3" ] || { python3 "$G/../huecos/musica.py" "$W/m.wav" 110 && ffmpeg -nostdin -v error -y -i "$W/m.wav" -b:a 192k "$W/c.mp3"; } || exit 1
export ROCOLA_OS=1 ROCOLA_PANTALLA=fuera:64x64 ROCOLA_ALSA=null ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/run" ROCOLA_DISCO="$W/disco"; mal=0
$RX --prueba-cuentas-parejas || mal=1
$RX --prueba-letra-pareja "$W/c.mp3" || mal=1
exit $mal
