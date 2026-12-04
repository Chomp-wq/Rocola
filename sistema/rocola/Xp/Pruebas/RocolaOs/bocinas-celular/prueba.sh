#!/bin/bash
# LA PRUEBA DE «CORREGIR LAS BOCINAS CON EL CELULAR» (encargo D de sistema-49, 4-12-2026; RocolaOs/RocolaOs.BocinasCelular*.cs; CADENA_NUEVA_B.md, ultimo
# apartado). Todo con SENALES INVENTADAS (un local y un microfono de celular simulados) y la rocola fuera de pantalla (1024x768, llvmpipe), sin sonido
# (ROCOLA_ALSA=null) y sin red. Nada de esto es el bar, el A4 ni el celular del dueno.
#   bash prueba.sh PROGRAMA [REFERENCIA] [escenas]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT). REFERENCIA (opcional, solo para «bits»): la carpeta del programa de antes
#     (sin el encargo D), con rocola-xp.dll; se reconoce porque es una carpeta (si no, la primera palabra es una escena).
#   escenas (de fabrica todas):
#     orden   la orden `rocola-xp --prueba-bocinas-celular` entera (senal decon suaviza curva billar grabaciones fallos escucha): cuentas puras,
#             grabaciones simuladas por ffmpeg (WAV, M4A, MP3, OGG, FLAC y 3GP) y la «USB» de mentira; las deja en $W/rec/bocinas-usb para «hoja»
#     guarda  la orden con ROCOLA_OS=1 y una carpeta de datos: «Quedarme con la correccion» -> rocola_os.txt, volver a leerla, quitarla
#     hoja    la rocola entera: Ctrl+F3 -> Billar -> «Corregir las bocinas con el celular…»: tocar el barrido (y pararlo), leer la «USB» (ROCOLA_ARCHIVOS_USB),
#             ver la grafica, «Escuchar con la correccion», «Quedarme con la correccion»; capturas de cada paso; la memoria USB intacta; rocola_os.txt
#     bits    el tramo B de fabrica es el MISMO BIT A BIT que el del programa de antes: sin nada guardado, con la correccion guardada pero apagada
#             (bocinas_celular_usar=0) y con una afinacion de 8 bandas; y CAMBIA con la correccion guardada y encendida (cmp)
#   W (donde se trabaja; se rehace), DATOS0 (los datos de partida de las escenas de ventanas), CAPTURAS (donde se copian las capturas)
# Las escenas pesadas piden el candado de lo pesado UNA vez desde fuera: flock -o /root/rocola-trabajo/fase11/pesado.lock bash prueba.sh ...
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [REFERENCIA] [escenas]}"; shift
ref=""; if [ $# -gt 0 ] && [ -d "$1" ]; then ref="$(cd "$1" && pwd)"; shift; fi
escenas="${*:-orden guarda hoja bits}"
W=${W:-/root/rocola-trabajo/obra49-D/w/bocinas-celular}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
tiene() { grep -qE -- "$2" "$1" 2>/dev/null; }
guarda_captura() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; cp "$1" "$CAPTURAS/$2"; }; return 0; }
datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/; echo "$d"; }
# la orden (con una pantalla chica) y una carpeta de datos aparte
orden() { local d="$1"; shift; mkdir -p "$d"; env -u ROCOLA_OS ROCOLA_OS=1 ROCOLA_PANTALLA=fuera:64x64 ROCOLA_DATOS="$d" "${RX[@]}" --prueba-bocinas-celular "$@"; }

# ---- el constructor de pasos (como el de unica/prueba.sh) ----
T=7.0; PUL=""; EST=""; CAP=""
nueva() { T=${1:-7.0}; PUL=""; EST=""; CAP=""; }
sube() { T=$(awk -v t="$T" -v d="$1" 'BEGIN { printf "%.2f", t + d }'); }
paso() { PUL="$PUL,$T:$1"; sube "${2:-1.0}"; }
toca() { paso "toca:$1" "${2:-0.9}"; }
mira() { EST="$EST,$(awk -v t="$T" 'BEGIN { printf "%.2f", t - 0.45 }'):$1"; }
foto() { CAP="$CAP,$(awk -v t="$T" 'BEGIN { printf "%.2f", t - 0.3 }'):$1"; }
F3=17+114
corre() {   # corre NOMBRE DATOS SENAL TOPE [VAR=valor ...]
  local n="$1" d="$2" sen="$3" tope="$4"; shift 4
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run"
  local c="" e="" x L
  IFS=',' read -ra L <<< "${CAP#,}"; for x in "${L[@]}"; do [ -z "$x" ] && continue; c="$c,${x%%:*}:$o/${x#*:}.png"; done; c="${c#,}"
  IFS=',' read -ra L <<< "${EST#,}"; for x in "${L[@]}"; do [ -z "$x" ] && continue; e="$e,${x%%:*}:$o/estado-${x#*:}.txt"; done; e="${e#,}"
  ( cd "$d" && exec env -u ROCOLA_OS -u ROCOLA_PANTALLA ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null \
      ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
      ROCOLA_PULSA="${PUL#,}" ROCOLA_ESTADO_EN="$e" ROCOLA_CAPTURA="$c" ROCOLA_CAPTURA_SALE=$([ "$sen" = NADA ] && echo 1 || echo 0) \
      ROCOLA_TRAZA_VENTANAS="$o/traza.txt" "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$! t=0
  if [ "$sen" != NADA ]; then
    while kill -0 $p 2>/dev/null && [ $t -lt $((tope * 5)) ] && [ ! -f "$o/estado-listo.txt" ]; do sleep 0.2; t=$((t + 1)); done
    sleep 2; kill -"$sen" $p 2>/dev/null
  fi
  t=0; while kill -0 $p 2>/dev/null && [ $t -lt $((tope * 5)) ]; do sleep 0.2; t=$((t + 1)); done
  if kill -0 $p 2>/dev/null; then kill -KILL $p 2>/dev/null; echo colgada > "$o/colgada"; fi
  wait $p; echo $? > "$o/salio"
}
limpia() {
  si "$1: ni un solo «ROCOLA_PULSA toca: no hay una pieza» (cada pieza tocada estaba a la vista)" nocontiene "$W/$1/salida.txt" "no hay una pieza"
  si "$1: rocola_error.txt sin fallos de Rocola OS" nocontiene "$2/rocola_error.txt" "Rocola OS"
  si "$1: la bitacora sin FALLO" nocontiene "$2/rocola_os_bitacora.txt" "FALLO"
  si "$1: no se colgo" test ! -f "$W/$1/colgada"
}
hash_dir() { ( cd "$1" && find . -type f -printf '%p %s %T@\n' | sort; find . -type f -exec sha1sum {} + | sort ) | sha1sum; }
cuenta_orden() {   # cuenta_orden ARCHIVO: suma los BIEN y MAL de una salida de la orden
  local b m; b=$(grep -c "^BIEN" "$1"); m=$(grep -c "^MAL" "$1"); bien=$((bien + b)); mal=$((mal + m))
}

# ====================================================================================================================================
if [[ " $escenas " == *" orden "* ]]; then
  echo "== orden (cuentas, grabaciones simuladas, la USB de mentira)"
  mkdir -p "$W/rec"
  orden "$W/rec" > "$W/orden.txt" 2>&1; cod=$?
  grep -E "^(BIEN|MAL|RESUMEN)" "$W/orden.txt" | sed 's/^/  /'
  grep -E "^INFO  tabla" "$W/orden.txt" | sed 's/^INFO  /  /'
  cuenta_orden "$W/orden.txt"
  si "orden: la orden acaba con 0 (sin MAL)" test "$cod" = 0
fi

if [[ " $escenas " == *" guarda "* ]]; then
  echo "== guarda (rocola_os.txt)"
  d="$W/datos-guarda"; rm -rf "$d"; mkdir -p "$d"
  orden "$d" guarda "$d" > "$W/guarda.txt" 2>&1; cod=$?
  grep -E "^(BIEN|MAL)" "$W/guarda.txt" | sed 's/^/  /'
  cuenta_orden "$W/guarda.txt"
  si "guarda: la orden acaba con 0" test "$cod" = 0
fi

if [[ " $escenas " == *" hoja "* ]]; then
  echo "== hoja (la rocola entera: Ctrl+F3 -> Billar -> Corregir las bocinas con el celular)"
  usb="$W/rec/bocinas-usb"
  if [ ! -d "$usb/Grabaciones" ]; then mkdir -p "$W/rec"; orden "$W/rec" grabaciones > "$W/rec/hoja-prep.txt" 2>&1; fi
  antes=$(hash_dir "$usb")
  d=$(datos hoja); nueva
  paso $F3 2.5; toca UnicaSeccion:billar 1.2
  toca "Unica:Corregir las bocinas con el celular…" 1.5; mira abierta; foto h1-hoja
  toca "Unica:Tocar el barrido" 4.0; mira suena; foto h2-suena
  toca "Unica:Parar el barrido" 1.5; mira parado
  toca "Unica:Leer las grabaciones de la memoria USB" 90.0; mira leido; foto h3-leido
  toca "Unica:Escuchar con la corrección" 2.0; mira con; foto h4-con
  toca "Unica:Escuchar sin ella" 2.0; mira sin
  toca "Unica:Dejar de comparar" 1.5
  toca "Unica:Quedarme con la corrección" 2.0; mira guardada; foto h5-guardada
  toca UnicaVolver 1.0
  toca UnicaListo 1.5
  paso 27 1.0; mira listo
  corre hoja "$d" TERM 420 ROCOLA_ARCHIVOS_USB="$usb"
  o="$W/hoja"; b="$d/rocola_os_bitacora.txt"
  si "hoja: se abrio la hoja (la barra dice «Billar · Corregir las bocinas con el celular»)" tiene "$o/estado-abierta.txt" "Billar · Corregir las bocinas con el celular"
  si "hoja: tocar el barrido lo apunta en la bitacora (o dice por que no pudo)" tiene "$b" "bocinas_celular.*(suena el barrido|tocar el barrido)"
  si "hoja: la bitacora cuenta las 3 grabaciones de la USB" tiene "$b" "leyendo 3 grabaciones de la memoria USB"
  si "hoja: las 3 sirven y sale una curva de 3 lugares" tiene "$b" "curva sacada de 3 lugares"
  si "hoja: «Escuchar con la correccion» se apunta" tiene "$b" "se oye CON la correccion"
  si "hoja: «Escuchar sin ella» se apunta" tiene "$b" "se oye SIN la correccion"
  si "hoja: «Quedarme con la correccion» deja la curva en rocola_os.txt (3 lugares)" tiene "$d/rocola_os.txt" "^bocinas_celular_curva=[0-9-]+\|3\|"
  si "hoja: y la enciende (bocinas_celular_usar=1 o sin escribir)" bash -c "v=\$(sed -n 's/^bocinas_celular_usar=//p' '$d/rocola_os.txt' | head -1); [ -z \"\$v\" ] || [ \"\$v\" = 1 ]"
  si "hoja: la memoria USB queda EXACTAMENTE como estaba (la rocola solo lee)" test "$(hash_dir "$usb")" = "$antes"
  si "hoja: sale con 0 (SIGTERM)" test "$(cat $o/salio)" = 0
  limpia hoja "$d"
  for f in h1-hoja h2-suena h3-leido h4-con h5-guardada; do guarda_captura "$o/$f.png" "bocinas-celular-$f.png"; done
fi

if [[ " $escenas " == *" bits "* ]]; then
  echo "== bits (el tramo B de fabrica: lo mismo que el programa de antes)"
  if [ -z "$ref" ] || [ ! -f "$ref/rocola-xp.dll" ]; then echo "  (sin REFERENCIA: se salta; pasa la carpeta del programa de antes como segundo argumento)"; else
    python3 - "$W/entrada.raw" <<'PY'
import struct, random, math, sys
random.seed(7); n=44100*6; b=0.0; c=0.0; out=bytearray()
for i in range(n):
    b=0.995*b+random.gauss(0,0.05); c=0.98*c+random.gauss(0,0.03)
    l=0.25*(b*4+math.sin(2*math.pi*98*i/44100)*0.3); r=0.25*(c*4+math.sin(2*math.pi*196*i/44100)*0.2)
    out+=struct.pack('<ff', max(-0.9,min(0.9,l)), max(-0.9,min(0.9,r)))
open(sys.argv[1],'wb').write(out)
PY
    pasa() {   # pasa DATOS SALIDA [ref]
      local d="$1" s="$2" p="${3:-}"; mkdir -p "$d"
      if [ "$p" = ref ]; then env ROCOLA_OS=1 ROCOLA_PANTALLA=fuera:64x64 ROCOLA_DATOS="$d" dotnet "$ref/rocola-xp.dll" --prueba-billar2 pasa "$W/entrada.raw" "$s" 1 > /dev/null 2>&1
      else env ROCOLA_OS=1 ROCOLA_PANTALLA=fuera:64x64 ROCOLA_DATOS="$d" "${RX[@]}" --prueba-billar2 pasa "$W/entrada.raw" "$s" 1 > /dev/null 2>&1; fi
    }
    CURVA="2026-12-04|3|0;0;0;-0.5;-1.5;-3;-4.5;-5;-3.5;-1;0;0;0;0;0;0;0;0;0;0;0;0;0;0;0.5;1;1.5;2;2;1.5;1;0.5;0;-1;-2;-2.5;-2;-1;0;0;0"
    AFINA="billar_afina_1=72;74;73;71;70;69;67;61"
    pasa "$W/d1" "$W/s1-nuevo.raw"; pasa "$W/d1" "$W/s1-ref.raw" ref
    si "bits: sin nada guardado, el tramo B sale con los mismos bytes que el del programa de antes ($(stat -c %s "$W/s1-ref.raw") bytes)" cmp -s "$W/s1-nuevo.raw" "$W/s1-ref.raw"
    mkdir -p "$W/d2"; printf 'bocinas_celular_curva=%s\nbocinas_celular_usar=0\n' "$CURVA" > "$W/d2/rocola_os.txt"
    pasa "$W/d2" "$W/s2-nuevo.raw"
    si "bits: con la correccion guardada y APAGADA sale igual que sin ella (y que el programa de antes)" cmp -s "$W/s2-nuevo.raw" "$W/s1-ref.raw"
    mkdir -p "$W/d3"; printf '%s\n' "$AFINA" > "$W/d3/rocola_os.txt"
    pasa "$W/d3" "$W/s3-nuevo.raw"; pasa "$W/d3" "$W/s3-ref.raw" ref
    si "bits: con la afinacion de 8 bandas sola, igual que el programa de antes" cmp -s "$W/s3-nuevo.raw" "$W/s3-ref.raw"
    si "bits: ... y esa afinacion si cambia algo frente a sin ella (la prueba no es vacia)" bash -c "! cmp -s '$W/s3-nuevo.raw' '$W/s1-ref.raw'"
    mkdir -p "$W/d4"; printf 'bocinas_celular_curva=%s\nbocinas_celular_usar=1\n%s\n' "$CURVA" "$AFINA" > "$W/d4/rocola_os.txt"
    pasa "$W/d4" "$W/s4-nuevo.raw"
    si "bits: con la correccion guardada y ENCENDIDA el sonido cambia (y no es lo de la afinacion)" bash -c "! cmp -s '$W/s4-nuevo.raw' '$W/s1-ref.raw' && ! cmp -s '$W/s4-nuevo.raw' '$W/s3-nuevo.raw'"
  fi
fi

# y, con el mismo candado, la bateria del billar de siempre (billar-nuevo), que cubre lo que tocan los cambios a la curva B: se corre al final de «bits»
# (BILLAR_NUEVO=0 la salta). Sus renglones BIEN y MAL se suman a los de aqui.
if [[ " $escenas " == *" bits "* ]] && [ "${BILLAR_NUEVO:-1}" != 0 ] && [ -f "$G/../billar-nuevo/prueba.sh" ]; then
  echo "== billar-nuevo (la bateria de siempre del billar)"
  W="$W/billar-nuevo" DATOS0="$DATOS0" bash "$G/../billar-nuevo/prueba.sh" "$prog" > "$W/billar-nuevo.txt" 2>&1
  grep -E "^(MAL|TODO|[0-9]+ MAL)" "$W/billar-nuevo.txt" | sed 's/^/  /'
  cuenta_orden "$W/billar-nuevo.txt"
fi

echo
if [ "$mal" = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; exit 0; else echo "$mal MAL de $((bien + mal)) ($bien bien)"; exit 1; fi
