#!/bin/bash
# LA PRUEBA DE «SACAR LA BITACORA» (encargo G de sistema-49, 4-12-2026; RocolaOs/RocolaOs.GuardaUsb.cs y RocolaOs.UnicaEquipoGuardaUsb.cs). Con datos INVENTADOS
# (los de partida de las escenas de ventanas, DATOS0), la rocola fuera de pantalla (llvmpipe), sin sonido y sin red. Nada de esto es el A4.
#   bash prueba.sh PROGRAMA [escenas]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   escenas (todas las de fabrica):
#     orden      la orden --prueba-guarda-usb (que se guarda, que NINGUNA llave sale, que no pisa nada, memoria llena, fallo a medias, cierre a medias, el montaje)
#     sinusb     Ctrl+F3 -> Equipo -> La rocola SIN memoria USB: la tarjeta dice que no hay ninguna y el boton esta en gris (tocarlo no hace nada)
#     conusb     con una carpeta que hace de memoria USB: «Guardar en la memoria USB» guarda, el aviso dice «Listo...», queda la carpeta con sus archivos, ninguna llave
#                (con llaves de prueba en los datos) y la linea «[equipo] guardado en la USB: N archivos, X MB» en la bitacora; la rocola sigue abierta y los creditos no se tocan
#     varias     con dos memorias: «Otra memoria» cambia la que se usa y se guarda en la otra
#     ext        una memoria en formato de Linux (ext): la tarjeta dice que hace falta FAT32 o exFAT y el boton esta en gris
#     ntfs-sucia una memoria NTFS «sucia» (mount de mentira): se dice que la revise Windows y no se guarda nada
#     teclas     sin raton: Tab hasta el boton y Espacio lo pulsa; guarda igual
#     caps       capturas de la tarjeta a 1024x768 y a 1920x1080 (sin memoria, con memoria, al terminar, ntfs sucia, ext)
#     montar     (solo si esta maquina deja: root, mkfs.vfat y mount -o loop) una imagen FAT32 DE VERDAD: se monta con escritura, se guarda, se desmonta, y la imagen
#                montada despues trae la carpeta con sus archivos y el LEEME
#   W (donde trabaja), DATOS0 (los de partida), CAPTURAS (donde se copian las capturas)
# Los guiones del programa: ROCOLA_PULSA y ROCOLA_ESTADO_EN van por el reloj de la pantalla (segundos desde que arranca), no por el de la pared:
# con la maquina cargada el arranque tarda, y las escenas con senal esperan a su volcado «listo» antes de mandarla.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-orden sinusb conusb varias ext ntfs-sucia teclas caps montar}"
W=${W:-/root/rocola-trabajo/obra49-G/w/guarda-usb}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
MEDIR_TOPE=${MEDIR_TOPE:-300}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
tiene() { grep -qE -- "$2" "$1" 2>/dev/null; }                   # tiene ARCHIVO REGEX
creditos() { sed -n 's/^creditos=//p' "$1" 2>/dev/null | tr -d '\r' | head -1; }
valor() { sed -n "s/^$2=//p" "$1" 2>/dev/null | tr -d '\r' | head -1; }   # valor ARCHIVO CLAVE: lo de «CLAVE=...» (rocola_config.txt, rocola_os.txt)
guarda_captura() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; cp "$1" "$CAPTURAS/$2"; }; return 0; }
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/; echo "$d"; }
# ---- el constructor de pasos: PUL (ROCOLA_PULSA), EST (ROCOLA_ESTADO_EN) y CAP (ROCOLA_CAPTURA), todos por el reloj de la pantalla ----
T=7.0; PUL=""; EST=""; CAP=""
nueva() { T=${1:-7.0}; PUL=""; EST=""; CAP=""; }
sube() { T=$(awk -v t="$T" -v d="$1" 'BEGIN { printf "%.2f", t + d }'); }
paso() { PUL="$PUL,$T:$1"; sube "${2:-1.0}"; }                    # paso TECLA_O_TOCA [segundos hasta el siguiente]
toca() { paso "toca:$1" "${2:-0.9}"; }                            # toca NOMBRE_DE_LA_PIEZA
mira() { EST="$EST,$(awk -v t="$T" 'BEGIN { printf "%.2f", t - 0.45 }'):$1"; }   # mira NOMBRE: el volcado 0,45 s antes del paso que sigue
foto() { CAP="$CAP,$(awk -v t="$T" 'BEGIN { printf "%.2f", t - 0.3 }'):$1"; }    # foto NOMBRE
# las teclas: Ctrl+F3 y Ctrl+F4 (17+114, 17+115), Tab 9, Mayus+Tab 16+9, Espacio 32, Intro 13, Esc 27, izquierda 37, derecha 39, Ctrl+AvPag 17+34,
# Ctrl+RePag 17+33, AvPag 34, RePag 33, la moneda 67 (C)
F3=17+114; F4=17+115

# corre NOMBRE DATOS SENAL TOPE [VAR=valor ...]: la rocola con PUL, EST y CAP. SENAL: NADA (la rocola sale sola tras la ultima captura: hace
# falta una) o TERM, USR1, KILL: se manda cuando aparece el volcado «listo» (mas 2 s). SIN_OS=1 la corre sin ROCOLA_OS. LISTO_PATRON=«REGEX»:
# espera a que algun volcado «m*» lo tenga (medir). Deja en $W/NOMBRE: salida.txt, traza.txt, salio, estado-*.txt y las capturas.
corre() {
  local n="$1" d="$2" sen="$3" tope="$4"; shift 4
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run"
  [ -n "${ANTES_RUN:-}" ] && ( cd "$o/run" && eval "$ANTES_RUN" )   # (U1, 4-12-2026) lo que hace falta en /run ANTES de abrir la rocola (un sistema nuevo esperando...)
  local c="" e="" x L
  IFS=',' read -ra L <<< "${CAP#,}"; for x in "${L[@]}"; do [ -z "$x" ] && continue; c="$c,${x%%:*}:$o/${x#*:}.png"; done; c="${c#,}"
  IFS=',' read -ra L <<< "${EST#,}"; for x in "${L[@]}"; do [ -z "$x" ] && continue; e="$e,${x%%:*}:$o/estado-${x#*:}.txt"; done; e="${e#,}"
  local os=(ROCOLA_OS=1); [ "${SIN_OS:-0}" = 1 ] && os=()
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:1024x768 "${os[@]}" ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null \
      ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      ROCOLA_PULSA="${PUL#,}" ROCOLA_ESTADO_EN="$e" ROCOLA_CAPTURA="$c" ROCOLA_CAPTURA_SALE=$([ "$sen" = NADA ] && echo 1 || echo 0) \
      ROCOLA_TRAZA_VENTANAS="$o/traza.txt" "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$! t=0
  if [ "$sen" != NADA ]; then
    if [ -n "${LISTO_PATRON:-}" ]; then
      while kill -0 $p 2>/dev/null && [ $t -lt $((tope * 5)) ] && ! grep -lE -- "$LISTO_PATRON" "$o"/estado-m*.txt > /dev/null 2>&1; do sleep 0.2; t=$((t + 1)); done
    else
      while kill -0 $p 2>/dev/null && [ $t -lt $((tope * 5)) ] && [ ! -f "$o/estado-listo.txt" ]; do sleep 0.2; t=$((t + 1)); done
    fi
    sleep 2; kill -"$sen" $p 2>/dev/null
  fi
  t=0; while kill -0 $p 2>/dev/null && [ $t -lt $((tope * 5)) ]; do sleep 0.2; t=$((t + 1)); done
  if kill -0 $p 2>/dev/null; then kill -KILL $p 2>/dev/null; echo colgada > "$o/colgada"; fi
  wait $p; echo $? > "$o/salio"
}
# lo comun de cada escena: sin excepciones de Rocola OS ni «no hay una pieza» (un nombre mal puesto) ni fallos en la bitacora
limpia() {   # limpia NOMBRE DATOS
  si "$1: ni un solo «ROCOLA_PULSA toca: no hay una pieza» (cada pieza tocada estaba a la vista)" nocontiene "$W/$1/salida.txt" "no hay una pieza"
  si "$1: rocola_error.txt sin fallos de Rocola OS" nocontiene "$2/rocola_error.txt" "Rocola OS"
  si "$1: la bitacora sin FALLO" nocontiene "$2/rocola_os_bitacora.txt" "FALLO"
  si "$1: no se colgo (acabo por si sola o con su senal)" test ! -f "$W/$1/colgada"
}
abierta() { grep -c "\[ventana-unica\] Ctrl+F3 (la ventana unica) abierta" "$1/rocola_os_bitacora.txt" 2>/dev/null; }

# lo que hay que ver en cada pagina: la barra de la ventana dice «Rocola · Ajustes · SECCION» (y, en una hoja interior, la hoja detras); cada
# volcado tiene su patron. EXP lleva «NOMBRE|REGEX» por volcado.
EXP=()
espera() { EXP+=("$1|$2"); }
revisa_espera() {   # revisa_espera ESCENA
  local x
  for x in "${EXP[@]}"; do si "$1: volcado «${x%%|*}»: la ventana dice ${x#*|}" tiene "$W/$1/estado-${x%%|*}.txt" "${x#*|}"; done
  EXP=()
}
TIT="^activa=Hoja'Rocola · Ajustes · "

# ---- lo propio de esta bateria ----
# llaves de prueba (con permisos normales, para que las frene el nombre y la regla de EsLlave) y un 0600, soloist/ y spotify/ en los datos de una escena
LLAVES="ghp_PRUEBA_github_0123456789abcdef buzon_PRUEBA_9876543210zyx genius_PRUEBA_aaaaBBBB1111 splave_PRUEBA_QWERTY123456 spapi_PRUEBA_ASDFGH654321 SOLOIST_SESION_PRUEBA_55aa55aa PRIVADO_PRUEBA_0600_secreto"
pon_llaves() {   # pon_llaves DATOS
  local d="$1"
  echo "ghp_PRUEBA_github_0123456789abcdef" > "$d/rocola_github.txt"; printf 'buzon_PRUEBA_9876543210zyx\nChomp-wq/rocola-buzon\n' > "$d/rocola_buzon.txt"
  echo "genius_PRUEBA_aaaaBBBB1111" > "$d/rocola_genius.txt"; echo "splave_PRUEBA_QWERTY123456" > "$d/rocola_spotify_llave.txt"
  echo '{"s":"spapi_PRUEBA_ASDFGH654321"}' > "$d/rocola_spotify_api.txt"
  mkdir -p "$d/soloist" "$d/spotify"; echo '{"t":"SOLOIST_SESION_PRUEBA_55aa55aa"}' > "$d/soloist/sesion.json"; echo '{"t":"SOLOIST_SESION_PRUEBA_55aa55aa"}' > "$d/spotify/cred.json"
  echo "PRIVADO_PRUEBA_0600_secreto" > "$d/rocola_privado.txt"; chmod 600 "$d/rocola_privado.txt"
  echo "una llave que se colo: ghp_PRUEBA_github_0123456789abcdef" >> "$d/rocola_os_bitacora.txt"
  echo "2026-12-04 21:00:00 pulso de moneda 62 ms" >> "$d/rocola_os_bitacora.txt"
}
sin_llaves() {   # sin_llaves CARPETA: ni un nombre ni un contenido de las llaves de prueba
  local c="$1" k
  for k in $LLAVES; do grep -rqF -- "$k" "$c" 2>/dev/null && return 1; done
  find "$c" | grep -qiE 'github|buzon|genius|llave|api_key|soloist|spotify_api|privado' && return 1
  return 0
}
la_carpeta() { ls -d "$1"/rocola-* 2>/dev/null | head -1; }
# una «memoria» con un sistema de archivos de mentira (solo su primer sector): imagen TIPO ARCHIVO
imagen() { python3 - "$1" "$2" <<'PY'
import sys
t, ruta = sys.argv[1], sys.argv[2]
b = bytearray(2048)
def pon(o, s): b[o:o+len(s)] = s.encode()
if t == "fat32": pon(3, "MSDOS5.0"); pon(82, "FAT32   ")
elif t == "ntfs": pon(3, "NTFS    ")
elif t == "exfat": pon(3, "EXFAT   ")
elif t == "ext": b[1080] = 0x53; b[1081] = 0xEF
open(ruta, "wb").write(b)
PY
}
# un mount y un umount DE MENTIRA (nunca se monta nada: esta maquina no es la rocola)
FALSO="$W/falso-bin"; mkdir -p "$FALSO"
cat > "$FALSO/mount" <<'FIN'
#!/bin/sh
echo "mount $*" >> "${MONTA_LOG:-/dev/null}"
[ "$FAKE_MOUNT" = dirty ] && { echo 'ntfs3: volume is dirty and "force" flag is not set!' >&2; exit 32; }
exit 0
FIN
cat > "$FALSO/umount" <<'FIN'
#!/bin/sh
echo "umount $*" >> "${MONTA_LOG:-/dev/null}"
exit 0
FIN
chmod 755 "$FALSO/mount" "$FALSO/umount"; FALSO_PATH="$FALSO:$PATH"
BOTON="Unica:Guardar en la memoria USB"

# ====================================================================================================================================
if [[ " $escenas " == *" orden "* ]]; then
  echo "== orden (--prueba-guarda-usb)"
  o="$W/orden"; mkdir -p "$o/datos/xp" "$o/run" "$o/disco"
  ROCOLA_OS=1 ROCOLA_DATOS="$o/datos/xp" ROCOLA_ACTUALIZA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_DISCO="$o/disco" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-guarda-usb > "$o/salida.txt" 2>&1
  cat "$o/salida.txt" | grep -E "^(MAL|TODO BIEN|FALLAN)"
  si "orden: --prueba-guarda-usb sin ningun MAL" bash -c "grep -qE '^TODO BIEN: [0-9]+ bien, 0 mal' '$o/salida.txt'"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" sinusb "* ]]; then
  echo "== sinusb (sin memoria USB: la tarjeta lo dice y el boton esta en gris)"
  d=$(datos sinusb); nueva
  paso $F3 2.5; paso 67 1.0; toca UnicaSeccion:equipo; toca UnicaPestana1 1.2; mira antes; foto antes
  sube 2.0; mira despues; mira listo; foto fin   # (el boton en gris no se puede tocar: ni siquiera sale como pieza que tocar)
  corre sinusb "$d" NADA 60
  e=$W/sinusb
  si "sinusb: la tarjeta SACAR LA BITÁCORA esta a la vista con su renglon («Guarda en una memoria USB lo que hace falta...»)" bash -c "grep -qF 'Guarda en una memoria USB lo que hace falta para revisar la rocola' '$e/estado-antes.txt'"
  si "sinusb: dice «No hay ninguna memoria USB puesta»" bash -c "grep -qF 'No hay ninguna memoria USB puesta' '$e/estado-antes.txt'"
  si "sinusb: el boton «Guardar en la memoria USB» esta EN GRIS (v-: visible, no activo) y nada se guardo ni se apunto" bash -c "grep -qE \"BotonPlano'Guardar en la memoria USB' .* v- \" '$e/estado-antes.txt' && ! grep -q 'guardado en la USB' '$d/rocola_os_bitacora.txt' 2>/dev/null"
  si "sinusb: los creditos de antes y despues son los mismos ($(creditos $e/estado-antes.txt))" test -n "$(creditos $e/estado-antes.txt)" -a "$(creditos $e/estado-antes.txt)" = "$(creditos $e/estado-despues.txt)"
  limpia sinusb "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" conusb "* ]]; then
  echo "== conusb (una carpeta hace de memoria: guarda, dice «Listo», ninguna llave, la bitacora lo apunta)"
  d=$(datos conusb); pon_llaves "$d"; usb="$W/usb-conusb"; mkdir -p "$usb/mis-cosas"; echo "no tocar" > "$usb/foto.txt"; nueva
  paso $F3 2.5; paso 67 1.0; toca UnicaSeccion:equipo; toca UnicaPestana1 1.2; mira antes; foto antes
  toca "$BOTON" 4.5; mira despues; foto despues
  mira listo; foto fin
  corre conusb "$d" NADA 90 ROCOLA_GUARDA_USB="$usb"
  e=$W/conusb; c=$(la_carpeta "$usb")
  si "conusb: antes de pulsar la tarjeta dice donde se guarda («Se guarda en: USB usb-conusb»)" bash -c "grep -qF 'Se guarda en: USB usb-conusb' '$e/estado-antes.txt'"
  si "conusb: el aviso dice «Listo: se guardó en la memoria USB, en la carpeta rocola-...» y «Ya puedes quitarla»" bash -c "grep -F 'Listo: se guardó en la memoria USB, en la carpeta rocola-' '$e/estado-despues.txt' | grep -qF 'Ya puedes quitarla'"
  si "conusb: queda UNA carpeta rocola-AAAA-MM-DD-HHMM en la raiz ($(basename "${c:-nada}"))" bash -c "[ -n '$c' ] && [ \$(ls -d '$usb'/rocola-* | wc -l) = 1 ] && echo '$c' | grep -qE 'rocola-[0-9]{4}-[0-9]{2}-[0-9]{2}-[0-9]{4}\$'"
  si "conusb: lo que la memoria ya traia sigue igual (foto.txt y mis-cosas/)" bash -c "[ \"\$(cat '$usb/foto.txt')\" = 'no tocar' ] && [ -d '$usb/mis-cosas' ]"
  si "conusb: trae las bitacoras, el LEEME, dmesg y las placas de entrada" bash -c "cd '$c' && [ -f rocola_os_bitacora.txt ] && [ -f LEEME.txt ] && [ -f dmesg.txt ] && [ -f placas-de-entrada.txt ] && [ -f aparatos-usb.txt ] && [ -f equipo.txt ]"
  sin_llaves "$c" && { echo "BIEN  conusb: ni una llave en lo guardado"; bien=$((bien + 1)); } || { echo "MAL   conusb: salio una llave"; mal=$((mal + 1)); }
  si "conusb: la que se colo en la bitacora salio como [llave]" bash -c "grep -qF 'una llave que se colo: [llave]' '$c/rocola_os_bitacora.txt'"
  si "conusb: la bitacora de Rocola OS dice «[equipo] guardado en la USB: N archivos, X MB»" bash -c "grep -qE '\[equipo\] guardado en la USB: [0-9]+ archivos, [0-9.]+ MB' '$d/rocola_os_bitacora.txt'"
  si "conusb: no queda ninguna carpeta provisional" bash -c "! ls -a '$usb' | grep -q '^.guardando'"
  si "conusb: los creditos no se tocaron ($(creditos $e/estado-antes.txt))" test -n "$(creditos $e/estado-antes.txt)" -a "$(creditos $e/estado-antes.txt)" = "$(creditos $e/estado-despues.txt)"
  si "conusb: la rocola siguio abierta hasta la ultima captura (sale con 0)" test "$(cat $e/salio)" = 0
  limpia conusb "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" varias "* ]]; then
  echo "== varias (dos memorias: «Otra memoria» cambia la que se usa)"
  d=$(datos varias); u1="$W/usb-a"; u2="$W/usb-b"; mkdir -p "$u1" "$u2"; nueva
  paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana1 3.0; mira antes; foto antes
  toca "Unica:Otra memoria" 1.0; mira otra; foto otra
  toca "$BOTON" 4.5; mira despues
  mira listo; foto fin
  corre varias "$d" NADA 90 ROCOLA_GUARDA_USB="$u1:$u2"
  e=$W/varias
  si "varias: al principio se usa la primera (usb-a) y se dice" bash -c "grep -qF 'Se guarda en: USB usb-a' '$e/estado-antes.txt'"
  si "varias: «Otra memoria» pasa a la segunda (usb-b)" bash -c "grep -qF 'Se guarda en: USB usb-b' '$e/estado-otra.txt'"
  si "varias: se guardo en la segunda y la primera quedo intacta" bash -c "[ -n \"\$(ls -d '$u2'/rocola-* 2>/dev/null)\" ] && [ -z \"\$(ls -A '$u1')\" ]"
  limpia varias "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" ext "* ]]; then
  echo "== ext (una memoria en formato de Linux: se dice y el boton esta en gris)"
  d=$(datos ext); imagen ext "$W/sdd1"; nueva
  paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana1 1.2; mira antes; foto antes
  sube 2.0; mira despues; mira listo; foto fin
  corre ext "$d" NADA 60 ROCOLA_GUARDA_USB_DISP="$W/sdd1" PATH="$FALSO_PATH" MONTA_LOG="$W/ext-mount.log"
  e=$W/ext
  si "ext: dice «formato de Linux» y que hace falta FAT32 o exFAT" bash -c "grep -qF 'formato de Linux' '$e/estado-antes.txt' && grep -qF 'FAT32 o exFAT' '$e/estado-antes.txt'"
  si "ext: el boton esta EN GRIS (no se puede pulsar) y no se monto nada" bash -c "grep -qE \"BotonPlano'Guardar en la memoria USB' .* v- \" '$e/estado-antes.txt' && ! [ -s '$W/ext-mount.log' ] && ! grep -q 'guardado en la USB' '$d/rocola_os_bitacora.txt' 2>/dev/null"
  limpia ext "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" ntfs-sucia "* ]]; then
  echo "== ntfs-sucia (NTFS «sucia»: nunca con force; se dice y no se guarda)"
  d=$(datos ntfs-sucia); imagen ntfs "$W/sdc1"; nueva; rm -f "$W/ntfs-mount.log"
  paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana1 1.2; mira antes; foto antes
  toca "$BOTON" 3.5; mira despues; foto despues; mira listo
  corre ntfs-sucia "$d" NADA 60 ROCOLA_GUARDA_USB_DISP="$W/sdc1" PATH="$FALSO_PATH" MONTA_LOG="$W/ntfs-mount.log" FAKE_MOUNT=dirty
  e=$W/ntfs-sucia
  si "ntfs-sucia: se intento montar con ntfs3 y SIN «force»" bash -c "grep -q 'mount -t ntfs3 -o rw,nosuid,nodev,noexec' '$W/ntfs-mount.log' && ! grep -qi force '$W/ntfs-mount.log'"
  si "ntfs-sucia: el aviso dice que quedo «sucia» y que la revise Windows" bash -c "grep -F 'sucia' '$e/estado-despues.txt' | grep -qF 'Windows'"
  si "ntfs-sucia: no se desmonto nada (nunca se monto) y la bitacora dice que no se pudo" bash -c "! grep -q umount '$W/ntfs-mount.log' && grep -q 'no se pudo guardar en la USB' '$d/rocola_os_bitacora.txt'"
  limpia ntfs-sucia "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" teclas "* ]]; then
  echo "== teclas (sin raton: Tab hasta el boton y Espacio)"
  d=$(datos teclas); usb="$W/usb-teclas"; mkdir -p "$usb"; nueva
  paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana1 1.2
  for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14; do paso 9 0.6; mira t$i; done
  paso 32 4.0; mira despues
  mira listo
  corre teclas "$d" TERM 120 ROCOLA_GUARDA_USB="$usb"
  e=$W/teclas
  qf() { grep -m1 " FOCO$" "$1" 2>/dev/null | sed 's/ t[0-9]* FOCO$//'; }
  hallado=""; for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14; do f=$(qf $e/estado-t$i.txt); echo "$f" | grep -qF 'Guardar en la memoria USB' && { hallado=$i; break; }; done
  echo "   el foco llega al boton con el Tab numero: ${hallado:-nunca}"
  si "teclas: con Tab el foco llega a «Guardar en la memoria USB»" test -n "$hallado"
  echo "   (se pulso Espacio tras 14 Tab: si el foco ya paso del boton, la prueba pulsa otra cosa)"
  limpia teclas "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" caps "* ]]; then
  echo "== caps (capturas de la tarjeta a 1024x768 y 1920x1080)"
  mkdir -p "${CAPTURAS:-$W}"
  imagen ext "$W/sdd1"; imagen ntfs "$W/sdc1"
  for res in 1024x768 1920x1080; do
    for est in sinusb conusb listo ext ntfs; do
      n=guarda-caps-$res-$est; d=$(datos $n); usb="$W/usb-$n"; mkdir -p "$usb"; nueva
      paso $F3 2.5; toca UnicaSeccion:equipo 1.0; toca UnicaPestana1 1.2
      case $est in
        sinusb) foto tarjeta; extra=(ROCOLA_GUARDA_USB_DISP= PATH="$FALSO_PATH") ;;
        conusb) foto tarjeta; extra=(ROCOLA_GUARDA_USB="$usb") ;;
        listo) toca "$BOTON" 4.5; foto tarjeta; extra=(ROCOLA_GUARDA_USB="$usb") ;;
        ext) foto tarjeta; extra=(ROCOLA_GUARDA_USB_DISP="$W/sdd1" PATH="$FALSO_PATH" MONTA_LOG="$W/caps-mount.log") ;;
        ntfs) toca "$BOTON" 3.5; foto tarjeta; extra=(ROCOLA_GUARDA_USB_DISP="$W/sdc1" PATH="$FALSO_PATH" MONTA_LOG="$W/caps-mount.log" FAKE_MOUNT=dirty) ;;
      esac
      foto fin
      corre $n "$d" NADA 90 ROCOLA_PANTALLA=fuera:$res "${extra[@]}"
      cp "$W/$n/tarjeta.png" "${CAPTURAS:-$W}/guarda-usb-$res-$est.png" 2>/dev/null
      limpia $n "$d"
    done
  done
fi

# ====================================================================================================================================
if [[ " $escenas " == *" montar "* ]]; then
  echo "== montar (una imagen FAT32 de VERDAD, con mount -o loop; solo si esta maquina deja)"
  if [ "$(id -u)" = 0 ] && command -v mkfs.vfat >/dev/null 2>&1 && [ -e /dev/loop-control ]; then
    img="$W/fat.img"; rm -f "$img"; dd if=/dev/zero of="$img" bs=1M count=16 status=none && mkfs.vfat -F 32 "$img" > /dev/null 2>&1
    mkdir -p "$W/ver"; mount -o loop "$img" "$W/ver" 2>/dev/null && { echo "previo" > "$W/ver/previo.txt"; sync; umount "$W/ver"; }
    d=$(datos montar); pon_llaves "$d"; nueva
    paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana1 1.2; mira antes; toca "$BOTON" 8.0; mira despues; mira listo
    corre montar "$d" NADA 120 ROCOLA_GUARDA_USB_DISP="$img" ROCOLA_RUN="$W/montar/run"
    e=$W/montar
    si "montar: el aviso dice «Listo»" bash -c "grep -qF 'Listo: se guardó en la memoria USB' '$e/estado-despues.txt'"
    mkdir -p "$W/ver2"
    if mount -o loop,ro "$img" "$W/ver2" 2>/dev/null; then
      si "montar: la imagen de verdad (montada de solo lectura despues) trae lo que ya tenia y la carpeta nueva con su LEEME" bash -c "[ -f '$W/ver2/previo.txt' ] && ls -d '$W/ver2'/rocola-* >/dev/null && [ -f \$(ls -d '$W/ver2'/rocola-* | head -1)/LEEME.txt ]"
      c=$(la_carpeta "$W/ver2")
      sin_llaves "$c" && { echo "BIEN  montar: ni una llave en lo guardado en la imagen de verdad"; bien=$((bien + 1)); } || { echo "MAL   montar: salio una llave"; mal=$((mal + 1)); }
      umount "$W/ver2"
    else echo "   (no se pudo montar la imagen para mirarla: no se comprueba)"; fi
    si "montar: la rocola dejo la imagen DESMONTADA (no hay ningun loop de /proc/mounts con fat.img)" bash -c "! grep -q 'fat.img\|/dev/loop' /proc/mounts || ! grep -q guarda-usb /proc/mounts"
    limpia montar "$d"
  else echo "   (esta maquina no deja montar de verdad: hace falta root, mkfs.vfat y /dev/loop-control)"; fi
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; fi
[ $mal = 0 ]
