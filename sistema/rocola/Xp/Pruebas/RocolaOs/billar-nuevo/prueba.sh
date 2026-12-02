#!/bin/bash
# LA PRUEBA DE LAS PIEZAS DE LA CADENA NUEVA DEL BILLAR (B; RocolaOs/RocolaOs.Billar2*.cs; CADENA_NUEVA.md §3 y CADENA_NUEVA_B.md). Con SENALES
# SINTETICAS (ruido rosa, tonos, un bombo, un bajo que cambia de nota): nada se oyo ni se midio en el billar ni en el A4.
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (de fabrica todas): fft mono pasoalto curva noche bajo bajonoche constante disco afinacion guarda cpu hoja
#   W (/root/rocola-trabajo/fase11/billar-nuevo/prueba; se rehace), DATOS0 (los datos de partida de las escenas de ventanas), CAPTURAS (donde
#   se copian las capturas de la hoja, si se pide)
# Las partes de cuentas las hace la orden `rocola-xp --prueba-billar2 PARTE` (RocolaOs/RocolaOs.Billar2Prueba.cs: lo que comprueba cada una, en
# su cabecera). guarda: los ajustes y la afinacion en rocola_os.txt (con ROCOLA_OS=billar_nuevo). hoja: la rocola de verdad fuera de pantalla
# (el KMS simulado de la hoja Pantalla, sin sonido): Ctrl+F3 (la ventana unica; antes Ctrl+F4), la seccion «Billar» (siempre con ROCOLA_OS), el
# paso alto, una lectura del punto 1 en su hoja «Afinar con el celular» y dBA; lo que queda en rocola_os.txt. Los mandos se tocan por su NOMBRE
# (ROCOLA_PULSA «toca:...»), no por coordenadas; la ventana se abre directo en Billar con ROCOLA_VENTANA_UNICA_VA=billar.
# Cada comprobacion: BIEN o MAL en una linea; al final «TODO BIEN (N comprobaciones)» o cuantas MAL (y sale con 1).
# CON OTROS AGENTES TRABAJANDO, correrla con el candado de lo pesado (como la bateria): flock -o /root/rocola-trabajo/fase11/pesado.lock bash
# prueba.sh ...; la hoja abre la rocola entera tres veces y con la maquina cargada de mas (carga 10-15 en 4 nucleos) se vio una vez la pantalla
# parada mas de 30 s (la ventana no llego a cambiar de pestana); con el candado, 6 de 6 bien.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_VENTANA_UNICA=1   # (sobra desde que Ctrl+F3 abre siempre la ventana unica; inofensivo)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-fft mono pasoalto curva noche bajo bajonoche constante disco afinacion guarda cpu hoja}"
W=${W:-/root/rocola-trabajo/fase11/billar-nuevo/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CAPTURAS=${CAPTURAS:-}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
guarda_captura() { [ -n "$CAPTURAS" ] && [ -f "$1" ] && { mkdir -p "$CAPTURAS"; cp "$1" "$CAPTURAS/$2"; }; return 0; }
# las cuentas: la orden de prueba; sus BIEN y MAL cuentan aqui
cuentas() {
  local o="$W/cuentas-${1%% *}.txt"
  ( env ROCOLA_PANTALLA=fuera:64x64 "${@:2}" timeout 1800 "${RX[@]}" --prueba-billar2 $1 ) > "$o" 2>&1
  grep -E '^(BIEN|MAL|INFO) ' "$o"
  local b m; b=$(grep -c '^BIEN ' "$o"); m=$(grep -c '^MAL ' "$o")
  bien=$((bien + b)); mal=$((mal + m))
  grep -qE '^(TODO BIEN|[0-9]+ MAL)' "$o" || { echo "MAL   $1: la orden no acabo ($(tail -3 "$o" | tr '\n' ' '))"; mal=$((mal + 1)); }
}
for p in fft mono pasoalto curva noche bajo bajonoche constante disco afinacion cpu; do
  [[ " $partes " == *" $p "* ]] && { echo "== $p"; cuentas $p; }
done
if [[ " $partes " == *" guarda "* ]]; then
  echo "== guarda (rocola_os.txt con ROCOLA_OS=billar_nuevo)"
  D="$W/guarda"; mkdir -p "$D"
  cuentas "guarda $D" ROCOLA_OS=billar_nuevo ROCOLA_DATOS="$D"
  sed 's/^/   rocola_os.txt: /' "$D/rocola_os.txt"
fi

# ---------------------------------------------------------------- hoja: la rocola de verdad
if [[ " $partes " == *" hoja "* ]]; then
  echo "== hoja (la seccion «Billar» de Ctrl+F3, fuera de pantalla con el KMS simulado)"
  SIM="1920x1080@60*,1920x1080@50,1280x1024@75,1280x1024@60,1024x768@75,1024x768@60,800x600@60;gamma=256;ctm=0;controlador=radeon"
  abre() {   # abre NOMBRE DATOS "PULSA" "CAPTURAS" SEGUNDOS [VAR=valor...]
    local n="$1" d="$2" pulsa="$3" caps="$4" seg="$5"; shift 5
    local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run"
    local c=""; IFS=',' read -ra L <<< "$caps"
    for x in "${L[@]}"; do [ -z "$x" ] && continue; c="$c,${x%%:*}:$o/${x#*:}.png"; done; c="${c#,}"
    ( cd "$d" && exec env -u ROCOLA_PANTALLA ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null \
        ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA="$c" ROCOLA_CAPTURA_SALE=0 ROCOLA_TRAZA_VENTANAS="$o/traza.txt" ROCOLA_KMS_SIMULADO="$SIM" ROCOLA_TARJETA_TXT="$o/rocola_tarjeta.txt" \
        "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
    local p=$!
    local t=0; while [ $t -lt $((seg * 10)) ] && kill -0 $p 2>/dev/null; do sleep 0.1; t=$((t + 1)); done
    kill -TERM $p 2>/dev/null
    ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
    wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
  }
  datos() { local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/; printf 'spotify=0\n%s\n' "$2" > "$d/rocola_os.txt"; echo "$d"; }
  # Los mandos, por su nombre (arbol de la ventana: Billar > «Quitar el grave hondo desde» (50 a 150 Hz de 5 en 5), el boton «Afinar con el celular…»,
  # y en su hoja «63 Hz» (la barra del punto 1), «Tu app marca en» (opcion 0 = dBA) y «Tocar las 8 bandas (de grave a agudo)»).
  # El paso alto: un toque al centro lo pone a 100 Hz y cinco flechas a la derecha (39), un paso de 5 Hz cada una, a 125 (antes, un clic a tres cuartos de la barra).
  # (lo de la ventana vieja que ya no existe y se quito: «Impares / Pares» del bajo virtual, que ya no tiene mando -queda en impares-; su comprobacion
  # «Pares lo guarda» se cambio por la de un mando que si esta, «Cuanto bajo virtual», y la de que el bajo virtual sigue encendido de fabrica)
  d=$(datos hoja "billar_nuevo=1"); o="$W/hoja"
  PULSA="6:17+114,8:toca:Unica:Quitar el grave hondo desde,8.3:39,8.5:39,8.7:39,8.9:39,9.1:39,9.6:toca:Unica:Cuánto bajo virtual,9.9:37,10.5:toca:Unica:Afinar con el celular…"
  PULSA="$PULSA,12:toca:Unica:63 Hz,12.8:toca:Unica:Tu app marca en:0,13.6:toca:Unica:Tocar las 8 bandas (de grave a agudo),16:27,16.5:27"
  abre hoja "$d" "$PULSA" "9.3:billar,15:billar-cambiado" 19 ROCOLA_OS=1 ROCOLA_VENTANA_UNICA_VA=billar
  b="$d/rocola_os.txt"
  sed 's/^/   rocola_os.txt: /' "$b"; grep -F 'no hay una pieza' "$o/salida.txt" | sed 's/^/   AVISO: /'
  si "hoja: sale con 0" test "$(cat $o/salio)" = 0
  si "hoja: Ctrl+F3 abre la ventana unica (la bitacora) y ningun nombre de mando quedo sin pieza (ROCOLA_PULSA toca)" bash -c "grep -qF '[ventana-unica] Ctrl+F3 (la ventana unica) abierta' '$d/rocola_os_bitacora.txt' && ! grep -qF 'no hay una pieza' '$o/salida.txt'"
  si "hoja: la captura de la seccion (1024x768)" test -s "$o/billar.png"
  si "hoja: la barra de 63 Hz del punto 1 al centro la guarda (billar_afina_1=N;x;x;x;x;x;x;x)" bash -c "grep -qE '^billar_afina_1=-?[0-9]+;x;x;x;x;x;x;x$' '$b'"
  si "hoja: «dBA» lo guarda (billar_afina_pond=A)" bash -c "grep -qx 'billar_afina_pond=A' '$b'"
  si "hoja: el paso alto, al centro y cinco pasos a la derecha: 125 Hz (billar_paso_alto=125)" bash -c "grep -qx 'billar_paso_alto=125' '$b'"
  si "hoja: «Cuanto bajo virtual» (al centro y un paso a la izquierda) guarda billar_bajo_virtual_db y el bajo virtual sigue encendido de fabrica" bash -c "grep -qE '^billar_bajo_virtual_db=-?[0-9]+$' '$b' && ! grep -qx 'billar_bajo_virtual=0' '$b'"
  si "hoja: la bitacora apunta los cambios y el diseno de fondo" bash -c "grep -qF 'Billar: billar_paso_alto=125' '$d/rocola_os_bitacora.txt' && grep -qF 'diseno 44100 Hz hecho' '$d/rocola_os_bitacora.txt'"
  si "hoja: «Tocar las 8 bandas» (en mono, por su propia salida: aqui la nula)" bash -c "grep -qF 'suenan las 8 bandas en mono' '$d/rocola_os_bitacora.txt'"
  si "hoja: rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  guarda_captura "$o/billar.png" "billar.png"; guarda_captura "$o/billar-cambiado.png" "billar-cambiado.png"
  # (28-11-2026: la cadena nueva es la unica y la seccion Billar sale SIEMPRE con ROCOLA_OS, sin cadena_nueva ni billar_nuevo; antes no salia.) Sin VA: la
  # ventana abre en su pagina de inicio y se llega a Billar tocando su seccion por el nombre; «Modo billar» solo existe ahi (sin pieza, el programa lo avisa); su toque lo deja guardado: local_auto=1 en rocola_config.txt
  d=$(datos sin ""); o="$W/sin"
  abre sin "$d" "6:17+114,8:toca:UnicaSeccion:billar,9.5:toca:Unica:Modo billar,11:27,11.5:27" "10.5:sin-billar" 14 ROCOLA_OS=1
  si "sin cadena_nueva ni billar_nuevo: la seccion Billar sale igual, con su «Modo billar»" bash -c "! grep -qF 'no hay una pieza' '$o/salida.txt' && grep -qF 'Ctrl+F3 (la ventana unica) abierta' '$d/rocola_os_bitacora.txt' && grep -q '^local_auto=1' '$d/rocola_config.txt'"
  # con la cadena nueva elegida (la clave del marco), si sale
  d=$(datos cadena "cadena_nueva=1"); o="$W/cadena"
  abre cadena "$d" "6:17+114,8:toca:UnicaSeccion:billar,9.5:toca:Unica:Modo billar,11:27,11.5:27" "10.5:con-cadena" 14 ROCOLA_OS=1
  si "con cadena_nueva=1 la seccion Billar sale sola" bash -c "! grep -qF 'no hay una pieza' '$o/salida.txt' && grep -q '^local_auto=1' '$d/rocola_config.txt'"
fi

echo
if [ $mal -eq 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; exit 0; else echo "$mal MAL de $((bien + mal))"; exit 1; fi
