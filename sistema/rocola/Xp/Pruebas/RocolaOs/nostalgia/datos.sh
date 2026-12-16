#!/bin/bash
# NOSTALGIA (la 55): arma la carpeta de partida de las pruebas, con los seis tonos de 20 s (44,1 kHz, estereo) y sus años puestos con ffmpeg.
#   bash datos.sh CARPETA     (la rehace: CARPETA/musica/... y CARPETA/rocola_teclas.txt)
#   «Los Ejemplos - Disco Uno»: ID3v2.4, TDRC 1986-12-15 en las dos (el 15-12-2026 cumple 40: sale «Un dia como hoy»)
#   «Otra Banda»: ID3v2.3, TYER 1978, 1978 y 1983 (el disco es de 1978, el año que mas se repite; «03 Tema 3» va en los 80)
#   Cada disco con una portada lisa (cover.jpg), para que la atraccion ensene el escaparate.
#   «Larga Duracion - Disco Largo»: ID3v2.3, TYER 1994 y TDAT 0106 (1-6-1994: fecha exacta, pero no cumple años en diciembre)
set -eu
D=${1:?uso: datos.sh CARPETA}
rm -rf "$D"; mkdir -p "$D/musica"
tono() { # RUTA FRECUENCIA VERSION METADATOS...
  local r="$1" f="$2" v="$3"; shift 3; mkdir -p "$(dirname "$D/musica/$r")"
  ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=$f:duration=20:sample_rate=44100" -ac 2 -b:a 128k -id3v2_version "$v" "$@" "$D/musica/$r"
}
tono "Los Ejemplos - Disco Uno/01 Cancion 1.mp3" 440 4 -metadata title="Cancion 1" -metadata artist="Los Ejemplos" -metadata album="Disco Uno" -metadata date=1986-12-15
tono "Los Ejemplos - Disco Uno/02 Cancion 2.mp3" 494 4 -metadata title="Cancion 2" -metadata artist="Los Ejemplos" -metadata album="Disco Uno" -metadata date=1986-12-15
tono "Otra Banda/01 Tema 1.mp3" 523 3 -metadata title="Tema 1" -metadata artist="Otra Banda" -metadata date=1978
tono "Otra Banda/02 Tema 2.mp3" 587 3 -metadata title="Tema 2" -metadata artist="Otra Banda" -metadata date=1978
tono "Otra Banda/03 Tema 3.mp3" 659 3 -metadata title="Tema 3" -metadata artist="Otra Banda" -metadata date=1983
tono "Larga Duracion - Disco Largo/01 Larga.mp3" 330 3 -metadata title="Larga" -metadata artist="Larga Duracion" -metadata date=1994 -metadata TDAT=0106
# una portada lisa por disco (sin portada no hay escaparate en la atraccion)
portada() { ffmpeg -loglevel error -y -f lavfi -i "color=c=$2:s=500x500" -frames:v 1 "$D/musica/$1/cover.jpg"; }
portada "Los Ejemplos - Disco Uno" 0xb04030; portada "Otra Banda" 0x3070a0; portada "Larga Duracion - Disco Largo" 0x40905a
printf 'arriba=38\nabajo=40\nizquierda=37\nderecha=39\nponer=13\nregresar=27\nmoneda=67\nsaltar=16\n' > "$D/rocola_teclas.txt"
echo "datos en $D: $(find "$D/musica" -name '*.mp3' | wc -l) mp3"
