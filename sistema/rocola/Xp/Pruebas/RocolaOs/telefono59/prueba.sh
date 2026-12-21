#!/bin/bash
# (la 59, telefono59) LA PAGINA DEL TELEFONO CON UNA ROCOLA DE MENTIRA, y las cuentas del servidor (--prueba-telefono-59).
#   bash prueba.sh CARPETA_DEL_PROGRAMA      PW_DIR (node_modules con playwright-core), Chrome en /usr/bin/google-chrome
P=$(cd "${1:?uso: prueba.sh CARPETA_DEL_PROGRAMA}" && pwd); G=$(cd "$(dirname "$0")" && pwd)
export PATH="$PATH:/root/.dotnet" DOTNET_CLI_TELEMETRY_OPTOUT=1
W=${W:-$(mktemp -d /tmp/tel59-XXXX)}; mkdir -p "$W/datos" "$W/run"
corre() { ROCOLA_OS=1 ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/run" ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_ALSA=null timeout 300 dotnet "$P/rocola-xp.dll" "$@"; }
corre --prueba-telefono-59 | grep -v "^Pantalla"; r1=${PIPESTATUS[0]}
corre --prueba-telefono-59 pagina "$W/pagina.html" >/dev/null || exit 1
node "$G/pagina59.mjs" "$W/pagina.html" "${PW_DIR:-/tmp/g1tel-pw}"; r2=$?
exit $((r1 | r2))
