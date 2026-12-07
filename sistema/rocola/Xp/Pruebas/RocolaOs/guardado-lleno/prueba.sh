#!/bin/bash
# LA PRUEBA DEL DISCO LLENO (la 53, encargo C, Y1/P1): un guardado de fondo que falla (ENOSPC) ya no tumba la rocola.
#   bash prueba.sh PROGRAMA [PROGRAMA_DE_ANTES]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT). Con el segundo (la 52) se ve ademas que ANTES se caia.
# Hace falta root (mount de un tmpfs de 2,6 MB como carpeta de datos, LLENO). La rocola corre fuera de pantalla con datos inventados; a los 8 s
# una moneda (tecla 67: la rocola guarda su estado detras, por QueueDataWrite) y un boton de volumen (rocola_os.txt, por RocolaOsGuardaDetras),
# y se deja correr 22 s. Con el arreglo la rocola sigue viva y sale con 0 al pedirle que cierre, y rocola_error.txt o la bitacora dicen el fallo.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
set -u
prog="${1:?uso: prueba.sh PROGRAMA [PROGRAMA_DE_ANTES]}"; antes="${2:-}"
W=${W:-/root/rocola-trabajo/v53/C-w/lleno}; DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
bien=0; mal=0
SIM="1920x1080@60*,1920x1080@50,1280x1024@75,1280x1024@60,1024x768@75,1024x768@60,800x600@60;gamma=256;ctm=0;falla=1280x1024@60;controlador=radeon"
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
umount "$W"/d-* 2>/dev/null; rm -rf "$W"; mkdir -p "$W"
corre() {   # corre NOMBRE CARPETA_PROGRAMA
  local n="$1" p; p="$(cd "$2" && pwd)"; local d="$W/d-$n" o="$W/$n"; mkdir -p "$d" "$o/run"
  mount -t tmpfs -o size=2600k tmpfs "$d" || return 1
  cp -r "$DATOS0"/. "$d"/ 2>/dev/null
  printf 'spotify=0\nvolumen_db=-10\nvolumen_mudo=0\n' > "$d/rocola_os.txt"
  printf 'subir=65\r\nbajar=66\r\n' > "$d/rocola_teclas_volumen.txt"
  # casi lleno: quedan DEJA KB (lo justo para que la rocola compruebe que puede escribir al abrir; despues lo que guarde no cabe)
  local libre; libre=$(df -k "$d" | tail -1 | awk '{print $4}'); dd if=/dev/zero of="$d/relleno" bs=1k count=$((libre - ${DEJA:-24})) 2>/dev/null
  # y los archivos de paso de lo que guarda en esta prueba, ocupados por una carpeta (otro error de escritura de verdad: «es una carpeta»), para que
  # fallen aunque quede sitio; todo lo que escribe «.tmp» y cambia el nombre falla igual que con el disco lleno
  for t in rocola_os.txt rocola_estado.txt rocola_pantalla.txt rocola_config.txt rocola_noche.txt rocola_semana.txt; do mkdir -p "$d/$t.tmp"; done
  df -k "$d" | tail -1 | sed "s|^|[$n] lleno: |"
  # (con un monitor SIMULADO: Ctrl+F3 -> Equipo -> «Tamaño», «Probar 15 segundos» y «¿Se ve bien? Si»: esa pregunta guarda rocola_pantalla.txt por GuardaPantalla)
  ( cd "$d" && exec env -u ROCOLA_PANTALLA ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ROCOLA_VENTANA_UNICA_VA=equipo ROCOLA_KMS_SIMULADO="$SIM" \
      ROCOLA_PULSA="6:17+114,8:67,9:toca:Unica:Tamaño:0,10:toca:Unica:Probar 15 segundos,13:toca:SeVeBienSi,14:67,16:65" \
      ROCOLA_CAPTURA_SALE=0 ROCOLA_OS=1 dotnet "$p/rocola-xp.dll" > "$o/salida.txt" 2>&1 ) &
  local R=$!
  ( sleep 22; kill -TERM $R 2>/dev/null; sleep 20; kill -KILL $R 2>/dev/null ) & local V=$!
  wait $R; echo $? > "$o/salio"; kill $V 2>/dev/null; wait $V 2>/dev/null
}
corre nuevo "$prog"
sn="$(cat $W/nuevo/salio 2>/dev/null)"
si "disco lleno: la rocola NO se cae (salio con $sn; 134 es la excepcion sin atrapar)" bash -c "[ '$sn' != 134 ] && [ '$sn' != 137 ]"
si "disco lleno: sin 'Unhandled exception' en su salida ni en rocola_error.txt" bash -c "! grep -q 'Unhandled exception' '$W/nuevo/salida.txt' '$W/d-nuevo/rocola_error.txt' 2>/dev/null"
si "disco lleno: el fallo queda apuntado (rocola_error.txt o la bitacora)" bash -c "grep -qE 'No space left|guardado' '$W/d-nuevo/rocola_error.txt' '$W/d-nuevo/rocola_os_bitacora.txt' 2>/dev/null"
if [ -n "$antes" ]; then
  corre antes "$antes"
  sa="$(cat $W/antes/salio 2>/dev/null)"
  echo "(la de antes salio con $sa; 134 = se cayo por la excepcion sin atrapar)"
  si "disco lleno: la de ANTES (52) si se cae (134 o con 'Unhandled exception')" bash -c "[ '$sa' = 134 ] || grep -q 'Unhandled exception' '$W/antes/salida.txt' '$W/d-antes/rocola_error.txt' 2>/dev/null"
fi
[ -n "${KEEP:-}" ] || umount "$W"/d-* 2>/dev/null
echo "bien $bien, mal $mal"; [ $mal = 0 ]
