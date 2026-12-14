#!/bin/bash
# LA PRUEBA DE PQ (la 55; RocolaOs/RocolaOs.PqPalomitoChomps.cs): sin el palomito de la pared (decision del 11-12-2026) y CHOMPS21 con «+1 crédito» (10-12-2026).
#   bash prueba.sh PROGRAMA [escenas...]     PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   REF: la carpeta del programa de referencia (la base de la 55); W: la carpeta de trabajo; CAP: donde van las capturas para el dueno (PNG)
# escenas: pared (la pared con un disco con algo en la cola, a 1280x1024 y 1024x768: igual que sin nada pedido, y lo unico distinto frente a la base es el palomito),
#          chomps (el buscador con CHOMPS21: dos tarjetas, +4 y +1, y las reglas), chompsxp (sin la funcion: una sola tarjeta, de XP)
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-pared chomps chompsxp}"
W=${W:-/root/rocola-trabajo/v55/PQ/prueba}
CAP=${CAP:-/root/rocola-trabajo/v55/PQ/capturas}
REF=${REF:-/root/rocola-trabajo/v55/base-bin}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
rm -rf "$W"; mkdir -p "$W" "$CAP"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# los datos: la musica de ejemplo del buscador con una portada dibujada en cada disco (la pared muestra portadas)
datos() {   # NOMBRE [CLAVES de rocola_os.txt, una por argumento]
  local n="$1"; shift; local d="$W/datos-$n"
  python3 "$XP/Pruebas/RocolaOs/buscador2/biblioteca.py" "$DATOS0" "$d" > /dev/null || return 1
  { printf 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\n'; for c in "$@"; do echo "$c"; done; } > "$d/rocola_os.txt"
  python3 - "$d/musica" <<'PY'
import os, sys, zlib
from PIL import Image, ImageDraw
raiz = sys.argv[1]
for c in sorted(os.listdir(raiz)):
    h = zlib.crc32(c.encode()) & 0xffffff
    im = Image.new("RGB", (400, 400), ((h >> 16) & 255, (h >> 8) & 255, h & 255))
    dr = ImageDraw.Draw(im)
    for k in range(0, 400, 40): dr.line((0, k, 400, 400 - k), fill=(255 - ((h >> 16) & 255), 200, 90), width=6)
    dr.ellipse((120, 120, 280, 280), fill=(240, 240, 240))
    p = os.path.join(raiz, c)
    if os.path.isdir(p): im.save(os.path.join(p, "folder.jpg"), quality=90)
PY
  echo "$d"
}
# abre NOMBRE DATOS PROGRAMA "PULSA" SEGUNDOS MEDIDA "CAPTURA" "ESTADO" [VAR=valor...]
abre() {
  local n="$1" d="$2" pr="$3" pulsa="$4" seg="$5" med="$6" cap="$7" est="$8"; shift 8
  local o="$W/$n"; mkdir -p "$o/run"
  ( cd "$d" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_PANTALLA="fuera:$med" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_CAPTURA="$cap" \
      ROCOLA_ESTADO_EN="$est" TZ=America/Mexico_City ROCOLA_ALSA=null "$@" timeout -s TERM "$seg" $(rx "$pr") > "$o/salida.txt" 2>&1 )
}
val() { tr -d '\r' < "$1" 2>/dev/null | sed -n "s/^$2=//p" | head -1; }
COIN=67; VERDE=13; REG=27; BORRA=8; DER=39
escribe() { local s="$1" pal="$2" paso="${3:-0.35}" r="" i ch c; for ((i = 0; i < ${#pal}; i++)); do ch="${pal:$i:1}"; c=$(printf '%d' "'$ch"); case "$ch" in [a-z]) c=$((c - 32)) ;; esac; r="$r,$(echo "$s + $i * $paso" | bc):$c"; done; echo "${r#,}"; }
monedas() { tr -d '\r' < "$1/rocola_estado.txt" 2>/dev/null | sed -n 's/^monedas=//p' | head -1; }
for e in $escenas; do
  echo "== $e"
  case "$e" in
  pared)
    for med in 1280x1024 1024x768; do
      for modo in nueva xp; do   # nueva: PQ; xp: PQ con la funcion apagada (palomito_fuera=0), que es la pared de la base (con palomito)
        n="pared-$med-$modo"; extra=(); [ $modo = xp ] && extra=("palomito_fuera=0")
        d=$(datos "$n" "${extra[@]}") || exit 1
        # 7 una moneda (4 creditos); 9 foto SIN nada pedido; 10 el verde abre el primer disco; 11 y 12.2 pide dos canciones (suena la 1.a, la 2.a espera: palomito en
        # la base); 13.5 REGRESAR a la pared; 15 foto con algo en la cola; las canciones duran 20 s: a los ~31 s acaba la 1.a y la cola se vacia; 38 foto sin cola
        abre "$n" "$d" "$prog" "7:$COIN,10:$VERDE,11:$VERDE,11.6:40,12.2:$VERDE,13.5:$REG" 41 $med "9:$W/$n-sin.png,15:$W/$n-con.png,38:$W/$n-fin.png" \
          "9:$W/$n-est-a.txt,15:$W/$n-est-b.txt,38:$W/$n-est-c.txt" ROCOLA_PQ_CELDAS="$W/$n-celdas.tsv"
        si "$n: se pidieron dos canciones (2 creditos; una suena y una espera en la cola) y al final la cola se vacio" test "$(val $W/$n-est-b.txt creditos),$(tr -d '\r' < $W/$n-est-b.txt | grep -c '^cola=1'),$(tr -d '\r' < $W/$n-est-c.txt | grep -c '^cola=0')" = "2,1,1"
        grep -a "casillas horneadas" "$d/rocola_os_bitacora.txt" | tail -1 | sed "s/^/      $n: /" | cut -c1-200
      done
      a="$W/pared-$med-nueva"; x="$W/pared-$med-xp"
      echo "      casillas horneadas con la marca (xp): $(awk -F'\t' '$2==1' $x-celdas.tsv | wc -l) de $(wc -l < $x-celdas.tsv); con PQ: $(awk -F'\t' '$2==1' $a-celdas.tsv | wc -l) de $(wc -l < $a-celdas.tsv)"
      si "pared $med: con PQ ninguna casilla se hornea con el palomito, y sin PQ (la de la base) si" bash -c "[ \$(awk -F'\t' '\$2==1' $a-celdas.tsv | wc -l) = 0 ] && [ \$(awk -F'\t' '\$2==1' $x-celdas.tsv | wc -l) -ge 1 ]"
      si "pared $med: la casilla del disco con algo en la cola con PQ es LA MISMA, punto por punto, que la de ese disco sin nada pedido en la base (todas las casillas: las sumas de sus puntos)" python3 "$G/celdas.py" "$x-celdas.tsv" "$a-celdas.tsv"
      si "pared $med: el disco que se pidio se horneo UNA vez con PQ y DOS en la base (sin marca, con marca; al acabar la cola vuelve a la primera ya hecha): $(python3 "$G/celdas.py" cuenta "$x-celdas.tsv" "$a-celdas.tsv")" python3 "$G/celdas.py" cuenta "$x-celdas.tsv" "$a-celdas.tsv" ok
      cp "$x-con.png" "$CAP/pared-$med-ANTES-con-palomito-disco-con-algo-en-la-cola.png"; cp "$a-con.png" "$CAP/pared-$med-DESPUES-sin-palomito-disco-con-algo-en-la-cola.png"; cp "$a-sin.png" "$CAP/pared-$med-DESPUES-sin-nada-pedido.png"
    done ;;
  chomps|chompsxp)
    # (la «C» de CHOMPS21 es la tecla de la moneda de los datos de partida: aqui la moneda es la Insercion, 45, para poder escribirla)
    # 6 una moneda (despierta la rocola); 8 el buscador (ROJO+ARRIBA); «CHOMPS21» a 10.5-13 s y 5 s de espera: salen las tarjetas (~18.2 s), elegida de entrada «+4».
    # 20 y 20.7 verde: +4 y +4; 22 DERECHA a «+1»; 23 y 23.7 verde: +1 y +1; 25 el verde MANTENIDO 1,5 s: una sola vez; 29 BORRAR (se quitan las tarjetas) y
    # 31 verde: nada se suma. Lo que se mira son los creditos (volcados del estado de XP) frente a los de las 14 s, y al cerrar rocola_stats.txt
    for med in 1280x1024 1024x768; do
      n="$e-$med"; extra=(); [ $e = chompsxp ] && extra=("chomps_mas1=0")
      d=$(datos "$n" "${extra[@]}") || exit 1
      sed -i 's/^moneda=.*/moneda=45/' "$d/rocola_teclas.txt"
      pul="6:45,8:27+38,$(escribe 10.5 'chomps21'),20:$VERDE,20.7:$VERDE,22:$DER,23:$VERDE,23.7:$VERDE,25:$VERDE~1500,29:$BORRA,31:$VERDE"
      abre "$n" "$d" "$prog" "$pul" 36 $med "14:$W/$n-escrito.png,19.5:$W/$n-tarjetas.png,21.6:$W/$n-elegida-mas4.png,22.8:$W/$n-elegida-mas1.png,30:$W/$n-borrado.png" \
        "14:$W/$n-est-0.txt,19.5:$W/$n-est-1.txt,21.6:$W/$n-est-2.txt,22.8:$W/$n-est-3.txt,24.4:$W/$n-est-4.txt,28:$W/$n-est-5.txt,33:$W/$n-est-6.txt"
      v() { val "$W/$n-est-$1.txt" creditos; }
      b=$(v 0)
      si "$n: se escribio CHOMPS21 entero y a 1 s todavia no hay tarjetas (creditos $b, escrito '$(tr -d '\r' < $W/$n-est-0.txt | grep -o 'escrito=.*')')" test "$(tr -d '\r' < $W/$n-est-0.txt | grep -o 'escrito=.*')" = "escrito=chomps21"
      si "$n: con las tarjetas a la vista todavia no se ha sumado nada (creditos $(v 1))" test "$(v 1)" = "$b"
      if [ $e = chomps ]; then
        si "$n: DOS tarjetas, «+4 créditos» elegida y «+1 crédito»: +4 +4 = +8, +1 +1 = +10, el verde mantenido una sola vez = +11 (suman: $(( $(v 2) - b )), $(( $(v 3) - b )), $(( $(v 4) - b )), $(( $(v 5) - b )))" test "$(( $(v 2) - b )),$(( $(v 3) - b )),$(( $(v 4) - b )),$(( $(v 5) - b ))" = "8,8,10,11"
      else
        si "$n: sin la funcion UNA tarjeta («+4», como hoy): +4 +4 = +8, la derecha no elige otra, otros dos +4 = +16, el verde mantenido +4 una vez = +20 (suman: $(( $(v 2) - b )), $(( $(v 3) - b )), $(( $(v 4) - b )), $(( $(v 5) - b )))" test "$(( $(v 2) - b )),$(( $(v 3) - b )),$(( $(v 4) - b )),$(( $(v 5) - b ))" = "8,8,16,20"
      fi
      si "$n: al quitar lo escrito las tarjetas se van y el verde ya no suma (creditos $(v 5) -> $(v 6))" test "$(v 6)" = "$(v 5)"
      st="$d/rocola_stats.txt"
      si "$n: los creditos de servicio NO cuentan como monedas ni ingresos (rocola_stats.txt: $(grep -a '^monedas=' $st), $(grep -a '^creditos-cargados=' $st); solo la moneda de despertar)" bash -c "tr -d '\\r' < $st | grep -qx 'monedas=1' && tr -d '\\r' < $st | grep -qx 'creditos-cargados=4'"
      si "$n: ni en el diario de la noche del telefono (monedas de la noche: $(grep -a '^N|' $d/rocola_diario_noche.txt | tail -1 | cut -d'|' -f4))" test "$(grep -a '^N|' $d/rocola_diario_noche.txt | tail -1 | cut -d'|' -f4)" = 1
      cp "$W/$n-tarjetas.png" "$CAP/chomps-$med-$([ $e = chomps ] && echo DESPUES-dos-tarjetas-elegida-mas4 || echo ANTES-una-tarjeta).png"
      [ $e = chomps ] && cp "$W/$n-elegida-mas1.png" "$CAP/chomps-$med-DESPUES-dos-tarjetas-elegida-mas1.png"
    done ;;
  esac
done
echo; echo "TOTAL: $bien BIEN, $mal MAL"
[ "$mal" = 0 ]
