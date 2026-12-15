#!/bin/bash
# LOS DATOS DE PRUEBA DEL DUENO (la 55, X5, X8, X9 y X10): una carpeta de datos INVENTADA, hecha con ffmpeg (tonos de 20 s, 44,1 kHz, estereo, 128 kbps).
#   bash datos.sh CARPETA
#   musica/Los Ejemplos - Disco Uno/01 Cancion 1.mp3, 02 Cancion 2.mp3  (con portada)
#   musica/Los Ejémplos - Grandes Exitos/01 Cancion 1.mp3                (el artista con acento y la cancion repetida: 20 s contra 21 s)
#   musica/Otra Banda/01 Tema 1.mp3, 02 Tema 2.mp3, 03 Tema 3.mp3, 09 Rota.mp3 (este, texto con nombre de MP3: ningun cuadro, un MP3 danado que no abre)
#   musica/Larga Duracion - Disco Largo/01 Larga.mp3
#   rocola_teclas.txt  (arriba=38 abajo=40 izquierda=37 derecha=39 poner=13 regresar=27 moneda=67 saltar=16)
set -eu
D="${1:?uso: datos.sh CARPETA}"
rm -rf "$D"; mkdir -p "$D/musica"
tono() {   # tono RUTA FRECUENCIA SEGUNDOS TITULO ARTISTA DISCO PISTA
  mkdir -p "$(dirname "$1")"
  ffmpeg -nostdin -loglevel error -y -f lavfi -i "sine=frequency=$2:duration=$3" -ac 2 -ar 44100 -b:a 128k \
    -metadata title="$4" -metadata artist="$5" -metadata album="$6" -metadata track="$7" "$1"
}
M="$D/musica"
tono "$M/Los Ejemplos - Disco Uno/01 Cancion 1.mp3" 440 20 "Cancion 1" "Los Ejemplos" "Disco Uno" 1
tono "$M/Los Ejemplos - Disco Uno/02 Cancion 2.mp3" 494 20 "Cancion 2" "Los Ejemplos" "Disco Uno" 2
ffmpeg -nostdin -loglevel error -y -f lavfi -i "color=c=0x2a6f97:s=300x300:d=1" -frames:v 1 "$M/Los Ejemplos - Disco Uno/folder.jpg"
tono "$M/Los Ejémplos - Grandes Exitos/01 Cancion 1.mp3" 440 21 "Canción 1" "Los Ejémplos" "Grandes Exitos" 1
tono "$M/Otra Banda/01 Tema 1.mp3" 523 20 "Tema 1" "Otra Banda" "Otra Banda" 1
tono "$M/Otra Banda/02 Tema 2.mp3" 587 20 "Tema 2" "Otra Banda" "Otra Banda" 2
tono "$M/Otra Banda/03 Tema 3.mp3" 659 20 "Tema 3" "Otra Banda" "Otra Banda" 3
for i in $(seq 1 200); do echo "esto no es musica, es un archivo danado"; done > "$M/Otra Banda/09 Rota.mp3"
tono "$M/Larga Duracion - Disco Largo/01 Larga.mp3" 330 20 "Larga" "Larga Duracion" "Disco Largo" 1
printf 'arriba=38\r\nabajo=40\r\nizquierda=37\r\nderecha=39\r\nponer=13\r\nregresar=27\r\nmoneda=67\r\nsaltar=16\r\n' > "$D/rocola_teclas.txt"
echo "$D"
