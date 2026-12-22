#!/bin/bash
# (la 59) «Buscar y pedir ayuda» cambiado DESDE EL CELULAR con la rocola en la pared: vale al momento en las casillas, la leyenda y el boton rojo.
#   DATOS0=carpeta PUERTO=18791 bash selector.sh PROGRAMA CARPETA_DE_FOTOS
set -u
G=$(cd "$(dirname "$0")" && pwd); prog=$(cd "$1" && pwd); O=$2; mkdir -p "$O"; O=$(cd "$O" && pwd); W=${W:-/tmp/rojo-selector}; PUERTO=${PUERTO:-18791}
rm -rf "$W"; mkdir -p "$W/run"; cp -r "${DATOS0:?}" "$W/datos"; printf 'cielo=0\nfiestas=0\nclima=0\naurora_vibra=0\ntelefono_seguro=0\nnecesitas_ayuda=0\n' > "$W/datos/rocola_os.txt"
t0=$(date +%s.%N)
# 7 s: Ctrl+F3 -> Telefono (la llave de paso para la prueba) y se cierra; 40 s «Rojo + flecha»: el ROJO solo (46) no abre nada; 52 s «Solo rojo»: el ROJO (58) abre el menu
( cd "$W/datos" && exec env ROCOLA_PANTALLA=fuera:1280x1024 ROCOLA_OS=1 ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c \
    ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ROCOLA_TELEFONO_PROV_ARCHIVO="$W/prov.txt" \
    ROCOLA_PULSA="7:17+114,9.5:toca:UnicaSeccion:telefono,24:27,30:67,37:39,46:27~150,49:39,58:27~150" \
    ROCOLA_CAPTURA="38:$O/1-solo-rojo.png,44.5:$O/2-flecha.png,56:$O/3-solo-rojo-otra-vez.png,62:$O/4-menu.png" \
    ROCOLA_ESTADO_EN="38:$W/a.txt,48:$W/b.txt,61:$W/c.txt" ROCOLA_CAPTURA_SALE=1 timeout -s TERM 90 dotnet "$prog/rocola-xp.dll" > "$W/salida.txt" 2>&1 ) & R=$!
for i in $(seq 1 200); do [ -s "$W/prov.txt" ] && break; sleep 0.2; done
python3 -I "$G/selector.py" "http://127.0.0.1:$PUERTO" "$(cat "$W/prov.txt")" "$W/datos" "$t0" 40:0 52:1; wait $R
m() { tr -d '\r' < "$W/$1.txt" | sed -n 's/^uso=//p' | grep -o 'menu:[0-9]' | cut -d: -f2; }
[ "$(m b)" = 0 ] && echo "OK con «Rojo + flecha» el ROJO solo no abre el menu" || echo "NO con «Rojo + flecha» el ROJO solo no abre el menu ($(m b))"
[ "$(m c)" = 1 ] && echo "OK otra vez «Solo rojo»: el ROJO abre el menu" || echo "NO otra vez «Solo rojo»: el ROJO abre el menu ($(m c))"
