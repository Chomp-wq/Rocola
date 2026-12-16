# Piezas comunes de la prueba de FV3 (la 55): datos, abre, escribe. Se carga con «. lib.sh» desde prueba.sh
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
G=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd); XP=$(cd "$G/../../.." && pwd)
W=${W:-/root/rocola-trabajo/v55/FV3/w}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
bien=${bien:-0}; mal=${mal:-0}
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# datos NOMBRE [CLAVES de rocola_os.txt]: la biblioteca de ejemplo con una portada dibujada en cada disco; el cielo vivo apagado
datos() {
  local n="$1"; shift; local d="$W/datos-$n"
  python3 "$XP/Pruebas/RocolaOs/buscador2/biblioteca.py" "$DATOS0" "$d" > /dev/null || return 1
  { printf 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n';   # (la 55: lo que el dueno encendio de fabrica, en 0: cada escena enciende lo suyo)
    for c in "$@"; do echo "$c"; done; } > "$d/rocola_os.txt"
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
# abre NOMBRE DATOS PROGRAMA "PULSA" SEGUNDOS MEDIDA "CAPTURAS" "ESTADOS" [VAR=valor...]
abre() {
  local n="$1" d="$2" pr="$3" pulsa="$4" seg="$5" med="$6" cap="$7" est="$8"; shift 8
  local o="$W/$n"; mkdir -p "$o/run"
  ( cd "$d" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_PANTALLA="fuera:$med" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_CAPTURA="$cap" \
      ROCOLA_ESTADO_EN="$est" TZ=America/Mexico_City ROCOLA_ALSA=null "$@" timeout -s TERM "$seg" $(rx "$pr") > "$o/salida.txt" 2>&1 )
}
val() { tr -d '\r' < "$1" 2>/dev/null | sed -n "s/^$2=//p" | head -1; }
COIN=67; VERDE=13; REG=27; BORRA=8; DER=39; IZQ=37; ARR=38; ABA=40
