#!/bin/bash
# LOS CREDITOS Y LA FILA (rocola_estado.txt) Y LA FILA DE LA FIESTA CON LA ROCOLA ENTERA (la 59; RocolaOs.EstadoVivo.cs, Hora.cs, ModoFiesta.cs,
# Celular59Fila.cs, InfinitoFila.cs). Fuera de pantalla, tarjeta con reloj, musica INVENTADA de 25 s; no es el A4 ni un telefono.
#   bash prueba.sh PROGRAMA [escenas]    PROGRAMA: carpeta con rocola-xp.dll    escenas: cortado hora segura lugar repite repitecorte
#   W, D0 (datos con musica/), PUERTO
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
export ESCENAS="${*:-cortado hora segura lugar repite repitecorte}"
export W=${W:-/tmp/rocola-estado-vivo} D0=${D0:-/tmp/rocola-infinito/datos0} PUERTO=${PUERTO:-19581} PYTHONDONTWRITEBYTECODE=1
export PATH=$PATH:/root/.dotnet
export RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"
rm -rf "$W"; mkdir -p "$W/alsa"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
gcc -shared -fPIC -O2 -o "$W/salto.so" "$G/salto.c" -ldl || { echo "MAL   no compila el reloj movido"; exit 1; }
exec python3 "$G/estado.py"
