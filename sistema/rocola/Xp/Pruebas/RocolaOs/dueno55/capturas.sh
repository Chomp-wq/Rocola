#!/bin/bash
# LAS CAPTURAS DEL DUENO (la 55, X5): Ctrl+F3 -> Equipo con la rocola fuera de pantalla (llvmpipe), datos INVENTADOS (datos.sh) y una carpeta que hace de
# memoria USB (ROCOLA_GUARDA_USB, la misma de «Sacar la bitacora»). Nada de esto es el A4 ni una memoria de verdad.
#   bash capturas.sh PROGRAMA [REF]     PROGRAMA y REF (la base): carpetas con rocola-xp.dll. Con REF, compara la pantalla apagada con la de la base.
#   W (la carpeta de trabajo), CAPTURAS (de fabrica, dueno55/capturas)
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: capturas.sh PROGRAMA [REF]}"; REF="${2:-}"
W=${W:-/tmp/rocola-dueno55-caps}; CAPTURAS=${CAPTURAS:-$G/capturas}
rm -rf "$W"; mkdir -p "$W" "$CAPTURAS"
bash "$G/datos.sh" "$W/datos0" > /dev/null || { echo "MAL   no se hicieron los datos (ffmpeg)"; exit 1; }
CLAVES='respaldo_usb=1\ntelefono_semana=1\nrevisa_biblioteca=1\nesconder=1\n'
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
# foto NOMBRE PROGRAMA CLAVES PESTANA RES [pulsa de mas] [VAR=valor ...]: una captura de Ctrl+F3 -> Equipo -> la pestana
foto() {
  local n="$1" p="$2" c="$3" pes="$4" res="$5" mas="$6"; shift 6
  local o="$W/$n" d="$W/$n/datos"; rm -rf "$o"; mkdir -p "$o/run" "$d"; cp -r "$W/datos0"/. "$d"/; printf '%b' "$c" > "$d/rocola_os.txt"
  local pul="7.0:17+114,9.5:toca:UnicaSeccion:equipo,10.5:toca:UnicaPestana$pes" t=13.0
  [ -n "$mas" ] && { pul="$pul,$t:$mas"; t=19.0; }
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:$res ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null \
      ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      ROCOLA_PULSA="$pul" ROCOLA_CAPTURA="$t:$o/foto.png" ROCOLA_CAPTURA_SALE=1 "$@" dotnet "$p/rocola-xp.dll" > "$o/salida.txt" 2>&1 ) &
  local pid=$! i=0
  while kill -0 $pid 2>/dev/null && [ $i -lt 450 ]; do sleep 0.2; i=$((i + 1)); done
  kill -KILL $pid 2>/dev/null; wait $pid 2>/dev/null
  [ -f "$o/foto.png" ]
}
cap() { cp "$W/$1/foto.png" "$CAPTURAS/$2.png"; }
P=$(cd "$prog" && pwd)
mkdir -p "$W/usb-vacia" "$W/usb-con"
B="toca:Unica:Guardar en la memoria USB"

for res in 1024x768 1280x1024; do
  # apagada: la pestana «Hora y reinicio» es la ultima y no hay «Respaldo» (como la base)
  si "apagada $res: Equipo sin «Respaldo»" foto apagada-$res "$P" '' 2 $res "" ROCOLA_GUARDA_USB="$W/usb-vacia"
  cap apagada-$res "equipo-apagado-$res"
  if [ -n "$REF" ]; then
    si "apagada $res: la base" foto base-$res "$(cd "$REF" && pwd)" '' 2 $res "" ROCOLA_GUARDA_USB="$W/usb-vacia"
    si "apagada $res: la ventana de Ajustes es IGUAL pixel a pixel a la de la base (el cielo de atras se mueve solo)" python3 - "$W/apagada-$res/foto.png" "$W/base-$res/foto.png" <<'EOF'
import sys
from PIL import Image
a=Image.open(sys.argv[1]).convert('RGB'); b=Image.open(sys.argv[2]).convert('RGB')
if a.size!=b.size: sys.exit(1)
w,h=a.size; borde=(0,72,224)   # el borde azul de la ventana de Ajustes
xs=[x for x in range(w) if a.getpixel((x,h//2))==borde]
ys=[y for y in range(h) if a.getpixel((xs[0],y))==borde] if xs else []
if not xs or not ys: sys.exit(1)
caja=(xs[0],ys[0],xs[-1]+1,ys[-1]+1)
print('    (la ventana:',caja,')')
sys.exit(0 if a.crop(caja).tobytes()==b.crop(caja).tobytes() else 1)
EOF
  fi
  # encendida: la pestana «Respaldo» (la cuarta: UnicaPestana3, se cuentan desde 0) sin memoria, con memoria, despues de guardar y al traer
  si "encendida $res: sin memoria USB (el boton en gris con el motivo)" foto sinusb-$res "$P" "$CLAVES" 3 $res "" ROCOLA_GUARDA_USB= ROCOLA_GUARDA_USB_DISP=
  cap sinusb-$res "respaldo-sin-usb-$res"
  rm -rf "$W/usb-con"; mkdir -p "$W/usb-con"
  si "encendida $res: con memoria" foto conusb-$res "$P" "$CLAVES" 3 $res "" ROCOLA_GUARDA_USB="$W/usb-con"
  cap conusb-$res "respaldo-con-usb-$res"
  rm -rf "$W/usb-con"; mkdir -p "$W/usb-con"
  si "encendida $res: guardar" foto guarda-$res "$P" "$CLAVES" 3 $res "$B" ROCOLA_GUARDA_USB="$W/usb-con"
  cap guarda-$res "respaldo-guardado-$res"
  si "encendida $res: el respaldo quedo en la memoria con su manifiesto" bash -c "ls -d '$W/usb-con'/rocola-respaldo-*/ >/dev/null 2>&1 && ls '$W/usb-con'/rocola-respaldo-*/ | grep -qi manifiesto"
  si "encendida $res: traer (con el respaldo de antes en la memoria: lo comprueba y pregunta)" foto trae-$res "$P" "$CLAVES" 3 $res "toca:Unica:Traer de la memoria USB…" ROCOLA_GUARDA_USB="$W/usb-con"
  cap trae-$res "respaldo-traer-$res"
done
echo
echo "resumen: $bien bien y $mal mal"
[ $mal = 0 ]
