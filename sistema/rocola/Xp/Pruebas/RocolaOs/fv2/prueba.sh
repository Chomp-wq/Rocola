#!/bin/bash
# LA PRUEBA DE FV2 (la 55; RocolaOs/RocolaOs.Fv2*.cs): las letras grandes de la pared y el disco (F3), «Nuevo» (F4), la portada dibujada (F5) y la letra en grande (F7).
#   bash prueba.sh PROGRAMA [escenas...]     PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA
#   REF: el programa de referencia (la base de la 55: junta26-bin); W: la carpeta de trabajo; CAP: las capturas para el dueno (PNG)
# escenas: ganchos, orden (--prueba-fv2), apagado (con las cuatro apagadas las casillas horneadas son las MISMAS que las de la base, punto por punto, a 1280x1024 y
#          1024x768), pared (F3: a 1280x1024 el rotulo crece y la portada no se mueve; a 1024x768 todo igual), nuevo (F4: la primera vez nada es nuevo; el disco que llega
#          despues si; las demas casillas iguales), dibujada (F5: el disco sin portada la recibe, una sola vez, y el archivo queda), unica (--prueba-unica)
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-ganchos orden apagado pared nuevo dibujada unica}"
W=${W:-/root/rocola-trabajo/v55/FV2/prueba}
CAP=${CAP:-/root/rocola-trabajo/v55/VIS/FV2}
REF=${REF:-/root/rocola-trabajo/v55/junta26-bin}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
rm -rf "$W"; mkdir -p "$W" "$CAP"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# los datos: la musica de ejemplo del buscador con una portada dibujada en cada disco (menos los que se digan: SIN="Ana Gabriel")
datos() {   # NOMBRE [CLAVES de rocola_os.txt, una por argumento]
  local n="$1"; shift; local d="$W/datos-$n"
  python3 "$XP/Pruebas/RocolaOs/buscador2/biblioteca.py" "$DATOS0" "$d" > /dev/null || return 1
  printf 'subir=65\r\nbajar=66\r\n' > "$d/rocola_teclas_volumen.txt"
  { printf 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n';   # (la 55: lo que el dueno encendio de fabrica, en 0: cada escena enciende lo suyo)
    for c in "$@"; do echo "$c"; done; } > "$d/rocola_os.txt"
  python3 - "$d/musica" "${SIN:-}" <<'PY'
import os, sys, zlib
from PIL import Image, ImageDraw
raiz, sin = sys.argv[1], [s for s in sys.argv[2].split("|") if s]
for c in sorted(os.listdir(raiz)):
    h = zlib.crc32(c.encode()) & 0xffffff
    im = Image.new("RGB", (400, 400), ((h >> 16) & 255, (h >> 8) & 255, h & 255))
    dr = ImageDraw.Draw(im)
    for k in range(0, 400, 40): dr.line((0, k, 400, 400 - k), fill=(255 - ((h >> 16) & 255), 200, 90), width=6)
    dr.ellipse((120, 120, 280, 280), fill=(240, 240, 240))
    p = os.path.join(raiz, c)
    if os.path.isdir(p) and not any(c.startswith(s) for s in sin): im.save(os.path.join(p, "folder.jpg"), quality=90)
PY
  echo "$d"
}
# abre NOMBRE DATOS PROGRAMA "PULSA" SEGUNDOS MEDIDA "CAPTURA" [VAR=valor...]
abre() {
  local n="$1" d="$2" pr="$3" pulsa="$4" seg="$5" med="$6" cap="$7"; shift 7
  local o="$W/$n"; mkdir -p "$o/run"
  ( cd "$d" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_PANTALLA="fuera:$med" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_CAPTURA="$cap" \
      TZ=America/Mexico_City ROCOLA_ALSA=null "$@" nice -n 10 timeout -s TERM "$seg" $(rx "$pr") > "$o/salida.txt" 2>&1 )
}
ordena() { sort "$1" > "$1.s"; }
COIN=67; DER=39
for e in $escenas; do
  echo "== $e"
  case "$e" in
  ganchos)
    python3 "$XP/Pruebas/RocolaOs/ganchos.py" > "$W/ganchos.txt" 2>&1
    si "ganchos.py: TODO BIEN" test "$(tail -1 "$W/ganchos.txt")" = "TODO BIEN"
    si "los doce ganchos de FV2 (g1470 a g1481) estan en el manifiesto" test "$(grep -cP '^g14(7[0-9]|8[01])\t' "$XP/RocolaOs/GANCHOS.tsv")" = 12 ;;
  orden)
    ROCOLA_PANTALLA=fuera:64x64 ROCOLA_OS=1 $(rx "$prog") --prueba-fv2 > "$W/orden.txt" 2>&1; tail -1 "$W/orden.txt"
    si "--prueba-fv2: TODO BIEN" test "$(tail -1 "$W/orden.txt" | cut -c1-9)" = "TODO BIEN" ;;
  apagado)
    for med in 1280x1024 1024x768; do
      d=$(SIN="Ana Gabriel" datos "ap-$med") || exit 1   # (un disco sin portada: sin la funcion sale la gris de siempre)
      for who in ref mio; do
        p="$prog"; [ $who = ref ] && p="$REF"
        abre "ap-$med-$who" "$d" "$p" "7:$COIN,9.5:$DER,10.5:$DER" 15 $med "13:$W/ap-$med-$who.png" ROCOLA_PQ_CELDAS="$W/ap-$med-$who.tsv"
        ordena "$W/ap-$med-$who.tsv"
      done
      si "con las cuatro apagadas ($med): las casillas horneadas son las mismas que las de la base, punto por punto ($(wc -l < "$W/ap-$med-ref.tsv.s") casillas: carpeta, marca, suma de sus puntos y medida)" cmp -s "$W/ap-$med-ref.tsv.s" "$W/ap-$med-mio.tsv.s"
      si "con las cuatro apagadas ($med): no se escribio ninguna portada dibujada ni la tabla de lo nuevo" bash -c "[ ! -e '$d/rocola_portadas_dibujadas' ] && [ ! -e '$d/rocola_discos_nuevos.txt' ]"
    done ;;
  pared)
    # F3: el rotulo de la casilla. A 1280x1024 crece (de 38 a 48 px en la casilla de 208x261) y la portada no se mueve; a 1024x768 no sobra alto: igual que apagado.
    for med in 1280x1024 1024x768; do
      d=$(datos "pa-$med") || exit 1
      abre "pa-$med-off" "$d" "$prog" "7:$COIN,9.5:$DER,10.5:$DER" 15 $med "13:$W/pa-$med-off.png" ROCOLA_PQ_CELDAS="$W/pa-$med-off.tsv"
      echo "pared_letra_grande=1" >> "$d/rocola_os.txt"
      abre "pa-$med-on" "$d" "$prog" "7:$COIN,9.5:$DER,10.5:$DER" 15 $med "13:$W/pa-$med-on.png" ROCOLA_PQ_CELDAS="$W/pa-$med-on.tsv"
      ordena "$W/pa-$med-off.tsv"; ordena "$W/pa-$med-on.tsv"
      if [ $med = 1280x1024 ]; then
        si "pared $med: con las letras grandes el rotulo pasa de 38 a $(grep -ao 'pasa de 38 a [0-9]* px' "$d/rocola_os_bitacora.txt" | tail -1 | grep -o '[0-9]* px') (dice la bitacora) y las casillas horneadas son otras" bash -c "grep -aq 'pasa de 38 a' '$d/rocola_os_bitacora.txt' && ! cmp -s '$W/pa-$med-off.tsv.s' '$W/pa-$med-on.tsv.s'"
        python3 - "$W/pa-$med-off.png" "$W/pa-$med-on.png" "$W/pa-$med-on-recorte.png" <<'PY'
import sys
from PIL import Image
a = Image.open(sys.argv[1]).convert("RGB"); b = Image.open(sys.argv[2]).convert("RGB")
w = Image.new("RGB", (a.width, 2 * 300)); w.paste(a.crop((0, 110, a.width, 410)), (0, 0)); w.paste(b.crop((0, 110, b.width, 410)), (0, 300)); w.save(sys.argv[3])
PY
      else
        si "pared $med: no sobra alto, las casillas horneadas son las mismas con las letras grandes que sin ellas" cmp -s "$W/pa-$med-off.tsv.s" "$W/pa-$med-on.tsv.s"
      fi
      cp "$W/pa-$med-off.png" "$CAP/F3-pared-$med-ANTES-letras-de-siempre.png"; cp "$W/pa-$med-on.png" "$CAP/F3-pared-$med-DESPUES-letras-grandes.png"
    done ;;
  nuevo)
    # F4: la primera corrida apunta lo que ya hay como viejo (ninguna casilla lleva la marca: sus claves no cambian); se agrega un disco y la segunda lo marca
    for med in 1280x1024 1024x768; do
      d=$(datos "nv-$med" disco_nuevo=1) || exit 1
      abre "nv-$med-a" "$d" "$prog" "7:$COIN" 12 $med "10:$W/nv-$med-a.png" ROCOLA_PQ_CELDAS="$W/nv-$med-a.tsv"
      si "nuevo $med, la primera vez: el archivo existe y ningun disco queda como nuevo ($(awk -F'\t' '$2>0' "$d/rocola_discos_nuevos.txt" 2>/dev/null | wc -l) con dia)" bash -c "[ -f '$d/rocola_discos_nuevos.txt' ] && [ \$(awk -F'\t' '\$2>0' '$d/rocola_discos_nuevos.txt' | wc -l) = 0 ]"
      cp -r "$d/musica/Alejandro Fernández - Grandes Exitos" "$d/musica/Abel Nuevo - Debut"
      abre "nv-$med-b" "$d" "$prog" "6:$DER" 14 $med "11:$W/nv-$med-b.png" ROCOLA_PQ_CELDAS="$W/nv-$med-b.tsv"
      si "nuevo $med, la segunda: el disco que llego queda apuntado como nuevo (1 con dia)" bash -c "[ \$(awk -F'\t' '\$2>0' '$d/rocola_discos_nuevos.txt' | wc -l) = 1 ]"
      si "nuevo $med: el archivo no lleva nombres, solo huellas y numeros" bash -c "! grep -q 'Abel' '$d/rocola_discos_nuevos.txt' && ! grep -q 'musica' '$d/rocola_discos_nuevos.txt'"
      cp "$W/nv-$med-b.png" "$CAP/F4-nuevo-$med-disco-recien-agregado.png"
      abre "nv-$med-c" "$d" "$prog" "6:$DER" 14 $med "11:$W/nv-$med-c.png" disco_nuevo=0 2>/dev/null
    done ;;
  dibujada)
    # F5: un disco sin portada la recibe, el archivo queda, y la segunda vez ya esta (no se dibuja otra)
    for med in 1280x1024 1024x768; do
      d=$(SIN="Ana Gabriel|Banda El" datos "di-$med" portada_dibujada=1) || exit 1
      abre "di-$med-a" "$d" "$prog" "7:$COIN" 13 $med "11:$W/di-$med-a.png"
      n1=$(ls "$d/rocola_portadas_dibujadas" 2>/dev/null | grep -c '\.png$')
      si "dibujada $med: los dos discos sin portada recibieron su PNG ($n1 archivos, ninguno a medias)" bash -c "[ $n1 = 2 ] && [ \$(ls '$d/rocola_portadas_dibujadas' | grep -c 'tmp') = 0 ]"
      ls -l --time-style=+%s "$d/rocola_portadas_dibujadas" > "$W/di-$med-1.txt"
      abre "di-$med-b" "$d" "$prog" "7:$COIN" 13 $med "11:$W/di-$med-b.png"
      ls -l --time-style=+%s "$d/rocola_portadas_dibujadas" > "$W/di-$med-2.txt"
      si "dibujada $med: la segunda vez no se dibuja otra (los archivos no cambian)" cmp -s "$W/di-$med-1.txt" "$W/di-$med-2.txt"
      cp "$W/di-$med-b.png" "$CAP/F5-portada-dibujada-$med.png"
    done ;;
  unica)
    ROCOLA_OS=1 $(rx "$prog") --prueba-unica > "$W/unica.txt" 2>&1; tail -1 "$W/unica.txt"
    si "--prueba-unica: nada se sale (caben el mando nuevo y los tres de la pared)" test "$(tail -1 "$W/unica.txt" | cut -c1-9)" = "TODO BIEN" ;;
  esac
done
echo; echo "FV2: $bien bien, $mal mal"
[ $mal = 0 ]
