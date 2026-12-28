#!/bin/bash
# «PON TODAS TUS CANCIONES DE UNA VEZ» (F20, elige_todas), con canciones de MAS de 40 s (28-12-2026). La prueba de la 55 usaba canciones de 20 s y no vio que en el
# bar no salia: la atraccion entra tras 40 s sin botones y lo tapaba en el mismo instante en que acababa la cancion. Desde la 66 lo dice la estrella, en grande, y solo se
# quita con VERDE o ROJO despues de 2,5 s.
# Uso: prueba.sh PROGRAMA   (carpeta con rocola-xp; W = carpeta de trabajo). Tarda ~4 min (dos tandas de tres). Se mira en la bitacora y en rocola_estado.txt.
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
    ROCOLA_PULSA="$3" timeout -s TERM "$4" "$B/rocola-xp" > "$d/salida.txt" 2>&1 ) & local p=$!
  sleep $(($4-3)); cp "$d/datos/rocola_estado.txt" "$d/estado.txt" 2>/dev/null; wait $p   # (el apagado borra los creditos: se mira antes)
  grep -a '\[elige_todas\]' "$d/datos/rocola_os_bitacora.txt" > "$d/l.txt"; true
}
n() { grep -c "$2" "$W/$1/l.txt"; }
# los segundos entre el renglon que tiene $2 y el que tiene $3 (los ultimos)
entre() { python3 - "$W/$1/l.txt" "$2" "$3" <<'P'
import sys,re
t={}
for l in open(sys.argv[1],encoding='utf-8',errors='replace'):
    h=re.search(r'(\d\d):(\d\d):(\d\d)',l); s=int(h[1])*3600+int(h[2])*60+int(h[3])
    for k in sys.argv[2:]:
        if k in l: t[k]=s
print(t.get(sys.argv[3],0)-t.get(sys.argv[2],0) if len(t)==2 else -1)
P
}
guarda() { grep -a -o '^creditos=[0-9]*' "$W/$1/estado.txt" 2>/dev/null | tr -d '\r' | cut -d= -f2; }
# 8 s moneda (4 creditos), 12 abre el disco, 14 pide la 1 (46 s), 16 regresa; acaba hacia el 60
P="8:67,12:13,14:13,16:27"
# nadie enfrente: sale, a los 40 s se guarda, entra la atraccion; alguien llega a los 148 (flecha), aprieta VERDE antes de tiempo (149.5: no hace nada) y otra vez a los 154
abre sola "" "$P,148:39,149.5:13,154:13" 162 &
# lo lee; con el resto de los creditos pide la 2 y al acabar ya no sale
abre tanda "" "$P,68:13,72:13,73:40,75:13,77:27" 132 &
abre apagada "elige_todas=0\n" "$P" 75 &
wait
# otra moneda con el mensaje abierto: entra (3 + 4 = 7) y el mensaje sigue; ROJO lo quita y no abre el menu
abre moneda "" "$P,66:67,72:27" 80 &
# el menu rojo encima cuando acaba la cancion: sale al cerrarlo
abre menu "" "$P,50:39,57:27,66:27,72:13" 80 &
# SALTAR funciona como siempre: con la rocola vacia borra los creditos, y el mensaje se va
abre saltar "" "$P,68:16" 80 &
wait
si "sale al acabar una cancion larga, sin nadie enfrente" [ "$(n sola 'acaba de terminar la cancion')" = 1 ]
si "a los 40 s sin nadie se guarda y queda pendiente" [ "$(n sola 'sin leer (nadie toco nada): vuelve')" = 1 ]
si "tras la atraccion, sale con el primer boton de quien llega" [ "$(n sola 'alguien se acerco')" = 1 ]
si "el VERDE antes de tiempo no lo quita; el de despues, si" [ "$(n sola 'leido (VERDE)')" = 1 -a "$(entre sola 'alguien se acerco' 'leido (VERDE)')" -ge 4 ]
si "una vez leido, al acabar la segunda ya no sale" [ "$(n tanda 'la estrella dice')" = 1 -a "$(n tanda 'leido (VERDE)')" = 1 ]
si "de verdad sono la segunda (quedan 2 creditos)" [ "$(guarda tanda)" = 2 ]
si "una moneda con el mensaje abierto suma sus creditos (7)" [ "$(guarda moneda)" = 7 ]
si "y ROJO lo quita" [ "$(n moneda 'leido (ROJO)')" = 1 -a "$(n moneda 'la estrella dice')" = 1 ]
si "con el menu rojo encima no sale hasta que se cierra" [ "$(n menu 'la estrella dice')" = 1 -a "$(n menu 'leido (VERDE)')" = 1 ]
si "SALTAR borra los creditos y el mensaje se va" [ "$(n saltar 'ya no hay creditos')" = 1 -a "$(guarda saltar)" = 0 ]
si "apagada, nada" [ "$(n apagada .)" = 0 -a "$(guarda apagada)" = 3 ]
si "ninguna caida" [ "$(cat "$W"/*/salida.txt | grep -c -i 'unhandled\|excepcion')" = 0 ]
echo "TERMINO $bien bien, $mal mal"; [ $mal = 0 ]
