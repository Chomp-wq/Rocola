#!/bin/bash
# LA FILA Y EL BUSCADOR DEL TELEFONO CON PORTADAS (la 57): arma la carpeta de partida con musica INVENTADA (tonos de DUR segundos, 25 si no se dice, hechos con ffmpeg) y nombres largos, para ver que el
# nombre completo se lee y que cada disco trae su portada. Ningun nombre es de un artista de verdad.
#   bash datos.sh CARPETA     (la rehace: CARPETA/musica/... y CARPETA/rocola_teclas.txt)
#   - Cinco discos con portada: degradado con su nombre (cover.jpg de 600 px; uno de 1400 px, que la rocola lee reducida; uno en PNG, folder.png).
#   - «Sin Portada - Grabaciones Caseras»: sin ninguna (sale el disco de siempre).
#   - MUCHOS=N: N discos mas para la medida (abajo).
set -eu
D=${1:?uso: datos.sh CARPETA}
F=/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf
rm -rf "$D"; mkdir -p "$D/musica"
n=0
tono() { # CARPETA ARCHIVO TITULO ARTISTA DISCO
  local c="$D/musica/$1"; mkdir -p "$c"; n=$((n+1))
  ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=$((300 + n * 23)):duration=${DUR:-25}:sample_rate=44100" -ac 2 -b:a 96k -id3v2_version 3 \
    -metadata title="$3" -metadata artist="$4" -metadata album="$5" -metadata track="$n" "$c/${2%.mp3} $3.mp3"   # la rocola toma el nombre del archivo, como en el A4
}
portada() { # CARPETA COLOR1 COLOR2 TEXTO LADO ARCHIVO
  local l=$5
  ffmpeg -loglevel error -y -f lavfi -i "gradients=s=${l}x${l}:c0=$2:c1=$3:x0=0:y0=0:x1=$l:y1=$l:nb_colors=2" -frames:v 1 \
    -vf "drawtext=fontfile=$F:text='$4':fontcolor=white@0.92:fontsize=$((l/9)):x=(w-text_w)/2:y=h-text_h-$((l/8)):shadowcolor=black@0.4:shadowx=3:shadowy=3,drawbox=x=$((l/10)):y=$((l/10)):w=$((l/5)):h=$((l/5)):color=white@0.85:t=fill" \
    "$D/musica/$1/$6"
}
A="Los Faroles del Puerto - Noches de Malecón y Canciones para Bailar Despacio"
tono "$A" "01.mp3" "La canción que nunca termina de sonar en la madrugada (versión en vivo desde el Auditorio)" "Los Faroles del Puerto" "Noches de Malecón y Canciones para Bailar Despacio"
tono "$A" "02.mp3" "Mirando la Luna" "Los Faroles del Puerto" "Noches de Malecón y Canciones para Bailar Despacio"
tono "$A" "03.mp3" "Faroles en la Noche (con la Orquesta del Barrio)" "Los Faroles del Puerto" "Noches de Malecón y Canciones para Bailar Despacio"
portada "$A" 0x1d2b64 0xf8cdda "NOCHES" 600 cover.jpg
B="Marisol Bermúdez - Cartas que Nunca Mandé"
tono "$B" "01.mp3" "Cartas que Nunca Mandé" "Marisol Bermúdez y el Trío de la Calle Quinta" "Cartas que Nunca Mandé"
tono "$B" "02.mp3" "Si Me Vuelves a Buscar, Ya No Voy a Estar en la Misma Esquina de Siempre" "Marisol Bermúdez y el Trío de la Calle Quinta" "Cartas que Nunca Mandé"
tono "$B" "03.mp3" "Noche de Tormenta" "Marisol Bermúdez y el Trío de la Calle Quinta" "Cartas que Nunca Mandé"
portada "$B" 0x8e2de2 0xff6a00 "CARTAS" 1400 cover.jpg
C="Banda Relámpago - Corridos de la Sierra Alta"
tono "$C" "01.mp3" "El Corrido del Caballo Blanco que Cruzó Tres Estados sin Detenerse" "Banda Relámpago" "Corridos de la Sierra Alta"
tono "$C" "02.mp3" "Relámpago en la Noche" "Banda Relámpago" "Corridos de la Sierra Alta"
portada "$C" 0x0f9b0f 0x000000 "SIERRA" 600 folder.png
E="Los Cometas Eléctricos - Ruido de Fondo"
tono "$E" "01.mp3" "Ruido de Fondo" "Los Cometas Eléctricos" "Ruido de Fondo"
tono "$E" "02.mp3" "Satélites (Remezcla de Medianoche Extendida para la Pista de Baile)" "Los Cometas Eléctricos" "Ruido de Fondo"
portada "$E" 0x00c9ff 0x92fe9d "RUIDO" 600 cover.jpg
G="Dueto Amanecer - Boleros a Media Luz"
tono "$G" "01.mp3" "Amanecer Contigo" "Dueto Amanecer" "Boleros a Media Luz"
tono "$G" "02.mp3" "Bésame en la Noche Lenta" "Dueto Amanecer" "Boleros a Media Luz"
portada "$G" 0xb92b27 0x1565c0 "BOLEROS" 600 cover.jpg
H="Sin Portada - Grabaciones Caseras"
tono "$H" "01.mp3" "Una Noche Sin Portada" "Sin Portada" "Grabaciones Caseras"
# MUCHOS=N (para medida.sh): N discos mas, «Grupo N - Disco de la P», cada uno con 2 tonos y su portada de 1000 px; las palabras se repiten para que
# buscar «amor», «luna», «fuego»... de 20 resultados con 20 portadas distintas, como en el bar.
P=(amor luna fuego camino corazon lluvia)
for i in $(seq 1 "${MUCHOS:-0}"); do
  w1=${P[$((i % 6))]}; w2=${P[$(((i / 6 + 1) % 6))]}; X="Grupo $i - Disco de la $w1"
  tono "$X" "01.mp3" "Canción de $w1 y $w2 número $i" "Grupo $i" "Disco de la $w1"
  tono "$X" "02.mp3" "Otra de $w2 para bailar $i" "Grupo $i" "Disco de la $w1"
  portada "$X" "$(printf '0x%06x' $(( (i * 2654435761) & 0xffffff )))" "$(printf '0x%06x' $(( (i * 40503 + 777) & 0xffffff )))" "G$i" 1000 cover.jpg
done
printf 'arriba=38\nabajo=40\nizquierda=37\nderecha=39\nponer=13\nregresar=27\nmoneda=67\nsaltar=16\n' > "$D/rocola_teclas.txt"
echo "datos en $D: $(find "$D/musica" -name '*.mp3' | wc -l) mp3, $(find "$D/musica" -name 'cover.jpg' -o -name 'folder.png' | wc -l) portadas"
