#!/bin/bash
# PAUSAR Y SEGUIR EN EL MODO FIESTA, CON LA ROCOLA ENTERA: MP3 y Spotify (API y Soloist FALSOS), tarjeta con reloj; donde iba la cancion se lee
# EN LO QUE SALIO DE LA TARJETA (las canciones de prueba suben 20 Hz (MP3) o 50 Hz (Spotify) por segundo). Fuera de pantalla; no es el A4, ni Soloist
# ni un telefono.
#   bash prueba.sh PROGRAMA [mp3 orillas spotify casa casa0 spotify0]     PROGRAMA: carpeta con rocola-xp.dll. spotify y casa piden API= y FALSO=; con «0», el Soloist que al pausar no tira lo que no se habia leido
#   W, D0 (datos con musica/), PUERTO (usa tambien +9)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
export ESCENAS="${*:-mp3 orillas spotify casa casa0}"
export W=${W:-/tmp/rocola-fiesta-pausa} D0=${D0:-/tmp/rocola-infinito/datos0} PUERTO=${PUERTO:-21900}
export PATH=$PATH:/root/.dotnet
export RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"
[ -f "$prog/rocola-xp.dll" ] || export RX="$(cd "$prog" && pwd)/rocola-xp"   # (la carpeta de NativeAOT)
# (un Soloist falso viejo no hace el barrido: la prueba media un tono fijo y daba 2 MAL falsos)
case " $ESCENAS " in *" spotify"*|*" casa"*) python3 -c 'import sys; sys.exit("SOLOIST_FALSO_BARRIDO".encode("utf-16-le") not in open(sys.argv[1] + "/soloist-falso.dll", "rb").read())' "${FALSO:-/tmp/g1tel-falso}" || { echo "MAL   FALSO=${FALSO:-} no hace el barrido: compilar Pruebas/RocolaOs/spotify-xp/SoloistFalso y ponerlo en FALSO="; exit 1; };; esac
rm -rf "$W"; mkdir -p "$W/alsa"
cp -r "$D0" "$W/d0"
barrido() {   # nombre segundos
  mkdir -p "$W/d0/musica/Barridos - $1"
  ffmpeg -nostdin -v error -f lavfi -i "aevalsrc=0.4*sin(2*PI*(200*t+10*t*t)):s=44100:d=$2" -b:a 192k -metadata "title=$1" -metadata artist=Barridos "$W/d0/musica/Barridos - $1/01 $1.mp3"
}
barrido Largo 80
barrido Corto 34
export D0="$W/d0"
gcc -shared -fPIC -DPIC -O2 -o "$W/alsa/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || { echo "MAL   no compila la tarjeta con reloj"; exit 1; }
exec python3 "$G/pausa.py"
