#!/bin/bash
# LA PRUEBA DE «Letra a tiempo con IA» (la 64; RocolaOs.LetraIa.cs y RocolaOs.LetraIaPrueba.cs) contra un rocola-letra de mentira.
#   W=carpeta de trabajo (nueva) BIN=carpeta del programa compilado sh Pruebas/RocolaOs/letra-ia/prueba.sh
# Necesita ffmpeg (la cancion inventada va en MP3) y python3.
set -e
aqui=$(cd "$(dirname "$0")" && pwd)
BIN=${BIN:?falta BIN}
W=${W:-$(mktemp -d)}
mkdir -p "$W/run" "$W/datos" "$W/disco" "$W/tmp" "$W/mentira"
export ROCOLA_OS=1 ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/run" ROCOLA_DISCO="$W/disco" TMPDIR="$W/tmp" ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_ALSA=null
"$BIN/rocola-xp" --prueba-letra-alinea cancion "$W/cancion" 75 > /dev/null
ffmpeg -loglevel error -y -i "$W/cancion/cancion.wav" -b:a 192k "$W/cancion/cancion.mp3"
"$BIN/rocola-xp" --prueba-letra-ia "$W/cancion/cancion.mp3" "$W/cancion/otra-version.lrc" "$aqui/rocola-letra-mentira.py" "$W/mentira"
