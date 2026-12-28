#!/bin/bash
# EL LETRERO «ELIGE TODAS DE UNA VEZ» (F20, elige_todas), con canciones de MAS de 40 s (28-12-2026). La prueba de la 55 usaba canciones de 20 s y no vio que en el bar
# no salia: la atraccion entra tras 40 s sin botones y tapaba el letrero en el mismo instante en que acababa la cancion.
# Uso: prueba.sh PROGRAMA   (carpeta con rocola-xp; W = carpeta de trabajo). Tarda ~2 min y medio. Se mira en la bitacora (la 65 no la apuntaba: su falla se vio con fotos).
set -u
B=${1:?falta la carpeta del programa}; W=${W:-$(mktemp -d)}; mkdir -p "$W"; bien=0; mal=0
si() { local d=$1; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien+1)); else echo "MAL   $d"; mal=$((mal+1)); fi; }
M="$W/musica/Prueba Larga - Dos Canciones"; mkdir -p "$M"
for i in 1 2; do [ -s "$M/0$i Larga $i.mp3" ] || ffmpeg -v error -y -f lavfi -i "sine=frequency=$((220*i)):duration=46" -b:a 128k -metadata artist="Prueba Larga" -metadata title="Larga $i" "$M/0$i Larga $i.mp3"; done
TECLAS='arriba=38\nabajo=40\nizquierda=37\nderecha=39\nponer=13\nregresar=27\nmoneda=67\nsaltar=16\n'
# abre NOMBRE CLAVES PULSA SEGUNDOS
abre() {
  local d="$W/$1"; rm -rf "$d"; mkdir -p "$d/datos" "$d/run"; cp -r "$W/musica" "$d/datos/"; printf "$2" > "$d/datos/rocola_os.txt"; printf "$TECLAS" > "$d/datos/rocola_teclas.txt"
  ( cd "$d/datos" && ROCOLA_OS=1 ROCOLA_DATOS=$d/datos ROCOLA_RUN=$d/run ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 ROCOLA_CLIMA_API=http://127.0.0.1:7 \
    ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 TZ=America/Mexico_City \
    ROCOLA_PULSA="$3" timeout -s TERM "$4" "$B/rocola-xp" > "$d/salida.txt" 2>&1 )
  grep -a '\[elige_todas\]' "$d/datos/rocola_os_bitacora.txt" > "$d/l.txt"; true
}
n() { grep -c "$2" "$W/$1/l.txt"; }
# una moneda, abre el disco y pide la 1 (46 s). 8 s moneda, 12 abre, 14 pide, 16 regresa; acaba hacia el 60; nadie enfrente: letrero 15 s y atraccion;
# a los 85 alguien aprieta una flecha (despierta) y se mueve; a los 95 abre y pide la 2, que acaba hacia el 143
P="8:67,12:13,14:13,16:27,85:39,88:39,95:13,97:40,99:13,101:27"
abre viene "" "$P" 165 & abre apagada "elige_todas=0\n" "$P" 75 &
# con el menu rojo encima cuando acaba la cancion: sale al cerrarlo
abre menu "" "8:67,12:13,14:13,16:27,50:39,57:27,66:27" 80 &
wait
si "sale al acabar una cancion larga, sin nadie enfrente" [ "$(n viene 'sale el letrero.*acaba de terminar')" -ge 1 ]
si "nadie lo leyo: queda pendiente" [ "$(n viene 'sin que nadie lo leyera: vuelve')" = 1 ]
si "vuelve a salir cuando alguien se acerca" [ "$(n viene 'alguien se acerco')" = 1 ]
si "y cuenta como leido" [ "$(n viene 'alguien lo tuvo a la vista')" = 1 ]
si "una vez por tanda: al acabar la segunda ya no sale" [ "$(n viene 'sale el letrero')" = 2 ]
si "con el menu rojo encima no sale hasta que se cierra" [ "$(n menu 'sale el letrero')" = 1 ]
si "apagada, nada" [ "$(n apagada .)" = 0 ]
si "ninguna caida" [ "$(cat "$W"/*/salida.txt | grep -c -i 'unhandled\|excepcion')" = 0 ]
echo "TERMINO $bien bien, $mal mal"; [ $mal = 0 ]
