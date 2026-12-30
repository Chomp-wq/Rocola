#!/bin/bash
# EL ARRANQUE DE LA 68 CON LA ROCOLA ENTERA (RocolaOs.Arranque68.cs, FirmaRapida.cs, Mft68.cs, SpotifyEspera.cs): una prueba por cada falla que hallo la
# revision. Fuera de pantalla, tarjeta nula, biblioteca chica INVENTADA y un Soloist FALSO; no es el A4, ni NTFS de verdad, ni Spotify.
#   bash prueba.sh PROGRAMA [escenas]   PROGRAMA: carpeta con rocola-xp.dll, o aot:CARPETA
#   escenas: vacia renombrada cortada indice mft listas spotify red infinito anios anios_una anios_copia media      W (de fabrica /dev/shm/rocola-arr68: tiene que ser tmpfs, por la fecha de 1601)
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
export ESCENAS="${*:-vacia renombrada cortada indice mft listas spotify red infinito anios anios_una anios_copia media}"
export W=${W:-/dev/shm/rocola-arr68} PYTHONDONTWRITEBYTECODE=1 PATH=$PATH:/root/.dotnet
if [ "${prog#aot:}" != "$prog" ]; then export RX="$(cd "${prog#aot:}" && pwd)/rocola-xp"; else export RX="dotnet $(cd "$prog" && pwd)/rocola-xp.dll"; fi
rm -rf "$W"; mkdir -p "$W"
export FALSO=${FALSO:-$W/falso}
if [[ " $ESCENAS " =~ " "(spotify|red)" " ]] && [ ! -f "$FALSO/soloist-falso.dll" ]; then
  dotnet build "$G/../spotify-xp/SoloistFalso/SoloistFalso.csproj" -c Release -o "$FALSO" --disable-build-servers -p:UseSharedCompilation=false \
    -p:BaseIntermediateOutputPath="$FALSO/obj/" > "$W/falso-build.txt" 2>&1 || { cat "$W/falso-build.txt"; exit 1; }
fi
export VIGILANTE="$G/../spotify-xp/vigilante-falso.sh"
python3 "$G/arranque.py"; r=$?
[ "$r" = 0 ] && rm -rf "$W"
exit $r
