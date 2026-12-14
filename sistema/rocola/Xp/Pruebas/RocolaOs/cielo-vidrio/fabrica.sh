#!/bin/bash
# (30-11-2026, A10) Lo de fabrica de la luna en su camino y las cuatro de vidrio que desenfocan, y la marca «se encienden una vez».
# Uso: fabrica.sh [CARPETA_DE_SALIDA_O_PROGRAMA]   (rapido: unos segundos; no necesita pantalla ni musica).
P="${1:-/root/rocola-trabajo/ag-vidrio}"; [ -d "$P" ] && P="$P/rocola-xp"
mal=0; bien=0
escena() {  # NOMBRE HOLGADO CONTENIDO_DEL_ARCHIVO
  local d; d=$(mktemp -d); printf "$3" > "$d/rocola_os.txt"
  local salida; salida=$(cd "$d" && env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$d/run" ROCOLA_PANTALLA=fuera:64x64 ROCOLA_EQUIPO_HOLGADO=$2 timeout 60 "$P" --prueba-vidrio-fabrica "$1" 2>&1 | grep -v '^Pantalla: ')
  echo "$salida" | sed 's/^/    /'
  if echo "$salida" | grep -q '^TODO BIEN'; then bien=$((bien+1)); else mal=$((mal+1)); echo "MAL: escena $1 holgado=$2"; fi
  rm -rf "$d"
}
V0='vidrio_ficha=0\nvidrio_franja=0\nvidrio_lista=0\nvidrio_buscador=0\nluna_camino=0\nluna_real=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\n'
for h in 1 0; do
  escena fabrica $h ''
  escena sin-marca $h "$V0"
  escena con-marca $h 'vidrio_luna_encendidos=1\nvidrio_ficha=0\nluna_camino=0\nluna_real=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\n'
done
echo "$bien escenas BIEN, $mal MAL"; [ $mal = 0 ]
