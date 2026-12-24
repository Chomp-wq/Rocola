#!/bin/bash
# prueba.sh [compara|mide|brinca] [CLAVE ...]   compila solo el motor y las fechas y las corre contra la maqueta. Sin claves: todas las que ya estan hechas.
#   compara  dibujo por dibujo contra la maqueta (IGUAL o MAL, con las primeras diferencias), de tajo y como corre en la rocola (suave)
#   brinca   como en la rocola: calma, viento y pantallas que cambian; nada debe saltar ni salir de golpe      mide  lo que gasta por pantalla
#   todo1 todo2 todo3 no son fechas: comprueban el motor entero (carpeta motor/)
#   BIN = donde compilar (de fabrica, una carpeta de /tmp propia de esta copia); CUANTAS = cuantas diferencias ensenar (3). Sale con 0 si todo esta bien.
cd "$(dirname "$0")" || exit 2
export PATH=/root/.dotnet:$PATH DOTNET_CLI_TELEMETRY_OPTOUT=1
que=compara; case "$1" in compara|mide|brinca) que=$1; shift;; esac
BIN=${BIN:-/tmp/f60-prueba-$(pwd | md5sum | cut -c1-8)}; mkdir -p "$BIN"
if ! nice dotnet build Fechas60.csproj -c Release -o "$BIN" >"$BIN/compila.txt" 2>&1; then grep -E ": error |error MSB" "$BIN/compila.txt" | sed 's/ \[.*//' | sort -u | head -20; echo "NO COMPILA"; exit 2; fi
grep -E " warning " "$BIN/compila.txt" | sed 's/ \[.*//' | sort -u | head -5
[ $# = 0 ] && set -- $(dotnet "$BIN/fechas60.dll" lista | awk '$1=="hecha"{print $2}')
mal=0; set -o pipefail
for k in "$@"; do
  if [ $que = brinca ]; then nice dotnet "$BIN/fechas60.dll" brinca "$k" "${CUANTAS:-3}" || mal=1; continue; fi
  node volcador.js "$k" 2>"$BIN/$k.escenas" | nice dotnet "$BIN/fechas60.dll" "$que" "$k" "${CUANTAS:-3}" || mal=1; grep -v '^#' "$BIN/$k.escenas"
  if [ $que = compara ]; then ROCOLA_SUAVE=1 node volcador.js "$k" 2>/dev/null | nice dotnet "$BIN/fechas60.dll" suave "$k" "${CUANTAS:-3}" || mal=1; fi
done
exit $mal
