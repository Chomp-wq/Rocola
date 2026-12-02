#!/bin/bash
# LA PRUEBA DE LA VENTANA UNICA DE AJUSTES (Ctrl+F3; RocolaOs/RocolaOs.Unica*.cs; REDISENO_AJUSTES/PROPUESTA.md; etapa 4, 1-12-2026). Con datos
# INVENTADOS (los de partida de las escenas de ventanas, DATOS0), la rocola fuera de pantalla (1024x768, llvmpipe), sin sonido
# (ROCOLA_ALSA=null) y sin red (las APIs del clima, la letra y la ciudad a un puerto cerrado). Nada de esto es el A4.
# Es la bateria corta que sustituye, sin comparar con la referencia, lo que probaban las escenas de las dos ventanas viejas (Ctrl+F3 de XP y
# Ctrl+F4 de Rocola OS, ya borradas) y que SIGUE existiendo: la ventana se maneja por el NOMBRE de cada pieza (ROCOLA_PULSA «S:toca:NOMBRE»,
# nunca por coordenadas ni contando Tab) y se mira por los volcados del estado (ROCOLA_ESTADO_EN: la hoja de encima, su titulo, el foco y cada
# pieza) y por lo que queda en los archivos de datos.
#   bash prueba.sh PROGRAMA [escenas]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   escenas (todas las de fabrica; diag, la mas larga despues de medir, tambien):
#     secciones   Ctrl+F3 y las ocho secciones, cada pestana y cada hoja interior por sus botones: sin excepciones (rocola_error.txt, bitacora)
#                 ni un solo «ROCOLA_PULSA toca: no hay una pieza»; cada una pone su titulo en la barra de la ventana
#     sinos       lo mismo SIN ROCOLA_OS (secciones y pestanas) y un mando de XP tocado: rocola_os.txt no se crea ni se escribe
#     teclado     Tab, Mayus+Tab, Espacio, Izquierda/Derecha en un deslizador, Ctrl+AvPag/RePag entre secciones y Esc (vuelve un paso; desde
#                 una seccion cierra); la ventana de antes no se cierra con lo que no es suyo
#     f4          Ctrl+F4 ya no abre nada (y Ctrl+F3 sigue abriendo la ventana)
#     moneda      una moneda con la ventana abierta cuenta (MonedaTambienAqui), antes y despues de cerrarla
#     noche       Sonido > De noche: «Probar ahora» se pone y se quita (el boton cambia a «Quitar prueba») y el deslizador del 50 al 90 % se guarda
#     sigterm     SIGTERM (el apagado) con la ventana abierta: sale con 0, rocola_estado.txt se borra, lo cambiado queda guardado
#     sigusr1     SIGUSR1 (los reinicios de Rocola OS) con la ventana abierta: sale con 0, rocola_estado.txt se CONSERVA con los creditos
#     guarda      lo que se toca en la ventana (interruptor de XP, interruptor de Rocola OS, deslizador) se guarda al momento, sin cerrarla:
#                 la rocola muere (SIGKILL) con la ventana abierta y esta en rocola_config.txt / rocola_os.txt
#     ecualizador Sonido > «Ecualizador…»: una banda movida con las flechas se guarda al momento (eq_dueno=) y «Todo en 0» la deja en 0
#     medir       «Medir este equipo»: la ventana se cierra, se mide con la pantalla libre y vuelve sola (Equipo > La rocola)
#     diag        «Diagnóstico completo»: la ventana se cierra, empieza el diagnostico y una tecla lo corta (la ventana no vuelve)
#   W (/root/rocola-trabajo/fase11/unica-e4b/prueba), DATOS0 (los de partida de las escenas de ventanas), CAPTURAS (donde se copian las capturas
#   de cada escena, si se pide), MEDIR_TOPE (segundos que se espera a que vuelva la ventana tras medir; 300)
# Los guiones del programa: ROCOLA_PULSA y ROCOLA_ESTADO_EN van por el reloj de la pantalla (segundos desde que arranca), no por el de la pared:
# con la maquina cargada el arranque tarda, y las escenas con senal esperan a su volcado «listo» antes de mandarla.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-secciones sinos teclado f4 moneda noche sigterm sigusr1 guarda ecualizador medir spotifytexto}"
W=${W:-/root/rocola-trabajo/fase11/unica-e4b/prueba}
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

# ====================================================================================================================================
if [[ " $escenas " == *" secciones "* ]]; then
  echo "== secciones (las ocho, cada pestana y cada hoja interior)"
  d=$(datos secciones); nueva
  paso $F3 2.5; mira abierta; espera abierta "${TIT}Sonido'"
  # Sonido: las hojas «noche», «eq», «bib» y, dentro de esta, «copias»
  toca UnicaSeccion:sonido; mira sonido; espera sonido "${TIT}Sonido'"
  toca "Unica:Graves y madrugada…" 1.2; mira s-noche; espera s-noche "${TIT}Sonido · "; toca UnicaVolver
  toca "Unica:Ecualizador…" 1.2; mira s-eq; espera s-eq "${TIT}Sonido · "; toca UnicaVolver
  toca "Unica:La biblioteca…" 1.2; mira s-bib; espera s-bib "${TIT}Sonido · "
  toca "Unica:Ver la lista" 1.2; mira s-copias; espera s-copias "${TIT}Sonido · "; toca UnicaVolver; toca UnicaVolver
  # Bocinas: «medir» y «ampli»
  toca UnicaSeccion:bocinas; mira bocinas; espera bocinas "${TIT}Bocinas'"
  toca "Unica:Medir el convertidor…" 1.2; mira b-medir; espera b-medir "${TIT}Bocinas · "; toca UnicaVolver
  toca "Unica:Ajustar el amplificador…" 1.2; mira b-ampli; espera b-ampli "${TIT}Bocinas · "; toca UnicaVolver
  # Billar: «afinar»
  toca UnicaSeccion:billar; mira billar; espera billar "${TIT}Billar'"
  toca "Unica:Afinar con el celular…" 1.2; mira bi-afinar; espera bi-afinar "${TIT}Billar · "; toca UnicaVolver
  # Spotify: «det»
  toca UnicaSeccion:spotify; mira spotify; espera spotify "${TIT}Spotify'"
  toca "Unica:Ver detalles…" 1.2; mira sp-det; espera sp-det "${TIT}Spotify · "; toca UnicaVolver
  # Cielo: sus cinco pestanas y la hoja «bar» (se llega con «De la lista…»)
  toca UnicaSeccion:cielo; mira cielo; espera cielo "${TIT}Cielo'"
  for k in 1 2 3 4; do toca UnicaPestana$k; mira c-p$k; espera c-p$k "${TIT}Cielo'"; done
  toca UnicaPestana0; toca "Unica:Ciudad:1"; toca "Unica:Elegir la ciudad…" 1.2; mira c-bar; espera c-bar "${TIT}Cielo · "; toca UnicaVolver; toca "Unica:Ciudad:0"
  # Pantalla: sus dos pestanas
  toca UnicaSeccion:pantalla; mira pantalla; espera pantalla "${TIT}Pantalla'"
  toca UnicaPestana1; mira pa-p1; espera pa-p1 "${TIT}Pantalla'"; toca UnicaPestana0
  # Equipo: sus dos pestanas
  toca UnicaSeccion:equipo; mira equipo; espera equipo "${TIT}Equipo'"
  toca UnicaPestana1; mira e-p1; espera e-p1 "${TIT}Equipo'"; toca UnicaPestana0
  # Archivos: sus tres pestanas
  toca UnicaSeccion:archivos; mira archivos; espera archivos "${TIT}Archivos'"
  toca UnicaPestana1; mira ar-p1; espera ar-p1 "${TIT}Archivos'"
  toca UnicaPestana2; mira ar-p2; espera ar-p2 "${TIT}Archivos'"
  foto fin; toca UnicaListo 1.5; mira cerrada; espera cerrada "^activa=Form1'Rocola'"
  paso 27 1.0; mira listo
  corre secciones "$d" TERM 150
  b="$d/rocola_os_bitacora.txt"
  si "secciones: la ventana unica se abrio una vez (Ctrl+F3 -> «abierta» en la bitacora)" test "$(abierta "$d")" = 1
  revisa_espera secciones
  si "secciones: sale con 0 (SIGTERM, el apagado)" test "$(cat $W/secciones/salio)" = 0
  limpia secciones "$d"
  guarda_captura "$W/secciones/fin.png" "unica-secciones-fin.png"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" sinos "* ]]; then
  echo "== sinos (sin ROCOLA_OS: las secciones y un mando de XP; rocola_os.txt ni se crea ni se escribe)"
  d=$(datos sinos); nueva
  rm -f "$d/rocola_os.txt"
  paso $F3 2.5; mira abierta; espera abierta "${TIT}Sonido'"
  for s in bocinas billar spotify cielo pantalla equipo archivos sonido; do toca UnicaSeccion:$s; done
  toca UnicaSeccion:cielo; for k in 1 2 3 4 0; do toca UnicaPestana$k; done
  toca UnicaSeccion:sonido; mira sonido; espera sonido "${TIT}Sonido'"
  toca "Unica:Saltar los silencios largos" 2.0; mira tocado
  paso 27 1.0; mira cerrada; espera cerrada "^activa=Form1'Rocola'"
  mira listo
  corre sinos "$d" TERM 90 SIN_OS=1
  revisa_espera sinos
  si "sinos: la ventana se abre sin ROCOLA_OS y sus secciones se pasan (nada «no hay una pieza», sin excepciones)" nocontiene "$W/sinos/salida.txt" "no hay una pieza"
  # (lo unico que hay es vidrio_luna_encendidos=1: la marca que el programa pone SOLO al arrancar, sin que nadie abra la ventana; lo de la ventana no escribe ni una clave)
  si "sinos: rocola_os.txt no lleva nada de la ventana (sin ROCOLA_OS, a lo mas la marca vidrio_luna_encendidos=1 del arranque)" bash -c "! grep -qvE '^(vidrio_luna_encendidos=1)?[[:space:]]*$' '$d/rocola_os.txt'"
  si "sinos: un mando de XP (Saltar los silencios largos) se guarda en rocola_config.txt (saltar_silencios=0)" test "$(valor "$d/rocola_config.txt" saltar_silencios)" = 0
  si "sinos: rocola_error.txt sin fallos" nocontiene "$d/rocola_error.txt" "Rocola OS"
  si "sinos: sale con 0" test "$(cat $W/sinos/salio)" = 0
  si "sinos: no se colgo" test ! -f "$W/sinos/colgada"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" teclado "* ]]; then
  echo "== teclado (Tab, Mayus+Tab, Espacio, flechas, Ctrl+AvPag/RePag y Esc)"
  d=$(datos teclado); nueva
  paso $F3 2.5; mira abierta
  paso 9 0.8; mira tab1
  paso 9 0.8; mira tab2
  paso 16+9 0.8; mira mtab
  paso 17+34 1.0; mira seccion2; espera seccion2 "${TIT}Bocinas'"
  paso 17+34 1.0; mira seccion3; espera seccion3 "${TIT}Billar'"
  paso 17+33 1.0; mira seccion2b; espera seccion2b "${TIT}Bocinas'"
  paso 17+33 1.0; paso 17+33 1.0; mira seccion1; espera seccion1 "${TIT}Sonido'"
  # Esc desde una hoja interior vuelve un paso (a la seccion); desde la seccion cierra
  toca "Unica:Ecualizador…" 1.2; mira hoja; espera hoja "${TIT}Sonido · "
  paso 27 1.0; mira vuelta; espera vuelta "${TIT}Sonido'"
  paso 27 1.2; mira cerrada; espera cerrada "^activa=Form1'Rocola'"
  mira listo
  corre teclado "$d" TERM 90
  e=$W/teclado
  # (el foco: la pieza del volcado marcada FOCO, con su sitio; el renglon «foco=» solo dice la clase)
  qf() { grep -m1 " FOCO$" "$1" 2>/dev/null | sed 's/ t[0-9]* FOCO$//'; }
  f1=$(qf $e/estado-abierta.txt); f2=$(qf $e/estado-tab1.txt); f3=$(qf $e/estado-tab2.txt); f4=$(qf $e/estado-mtab.txt)
  echo "   foco: abierta «$f1», Tab «$f2», Tab «$f3», Mayus+Tab «$f4»"
  si "teclado: Tab mueve el foco a otra pieza" test -n "$f2" -a "$f2" != "$f1"
  si "teclado: otro Tab, a otra mas" test -n "$f3" -a "$f3" != "$f2"
  fs=$(qf $e/estado-seccion2.txt)
  si "teclado: tras Ctrl+AvPag el foco queda en la primera pieza de la seccion nueva, no en «Listo» (760fd7fa): $fs" bash -c "[ -n '$fs' ] && ! echo '$fs' | grep -q Listo"
  si "teclado: Mayus+Tab vuelve a la de antes (la del primer Tab)" test "$f4" = "$f2"
  revisa_espera teclado
  si "teclado: sale con 0" test "$(cat $W/teclado/salio)" = 0
  limpia teclado "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" spotifytexto "* ]]; then
  echo "== spotifytexto (2-12-2026: la seccion Spotify no dice «Lista.» si Soloist no puede tocar; el renglon de la API; los tiempos de la memoria)"
  d=$(datos spotifytexto); mkdir -p "$W/spotifytexto"
  ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-unica-spotify > "$W/spotifytexto/salida.txt" 2>&1
  sed 's/^/   /' "$W/spotifytexto/salida.txt" | tail -16
  si "spotifytexto: la orden --prueba-unica-spotify sin ningun MAL" bash -c "grep -qE '^TODO BIEN: [0-9]+ bien, 0 mal' '$W/spotifytexto/salida.txt'"
fi

if [[ " $escenas " == *" f4 "* ]]; then
  echo "== f4 (Ctrl+F4 ya no abre nada)"
  d=$(datos f4); nueva
  paso $F4 1.5; mira f4
  paso $F3 2.5; mira f3; espera f3 "${TIT}Sonido'"
  paso 27 1.5; mira cerrada; espera cerrada "^activa=Form1'Rocola'"
  mira listo
  corre f4 "$d" TERM 90
  e=$W/f4
  si "f4: Ctrl+F4 no abre nada (la activa sigue siendo la rocola)" contiene "$e/estado-f4.txt" "activa=Form1'Rocola'"
  si "f4: ni deja la rocola en mantenimiento" contiene "$e/estado-f4.txt" "mantenimiento=0"
  si "f4: y Ctrl+F3 despues si abre la ventana unica (una sola vez en la bitacora)" test "$(abierta "$d")" = 1
  revisa_espera f4
  si "f4: la bitacora no dice nada de una ventana de Ctrl+F4" nocontiene "$d/rocola_os_bitacora.txt" "Ctrl+F4"
  limpia f4 "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" moneda "* ]]; then
  echo "== moneda (una moneda con la ventana abierta cuenta)"
  d=$(datos moneda); nueva
  paso $F3 2.5; mira a
  paso 67 1.5; mira b                       # la moneda con la ventana abierta
  paso 27 1.5; mira c                       # se cierra
  paso 67 1.5; mira d                       # otra, ya sin la ventana
  mira listo
  corre moneda "$d" TERM 90
  e=$W/moneda; ca=$(creditos $e/estado-a.txt); cb=$(creditos $e/estado-b.txt); cc=$(creditos $e/estado-c.txt); cd=$(creditos $e/estado-d.txt)
  echo "   creditos: abierta $ca, con la ventana abierta tras la moneda $cb, cerrada $cc, otra moneda $cd"
  si "moneda: con la ventana abierta, la moneda suma creditos" test -n "$ca" -a -n "$cb" -a "$cb" -gt "$ca"
  si "moneda: cerrar la ventana no pierde ni cambia los creditos" test "$cc" = "$cb"
  si "moneda: y otra moneda ya sin la ventana suma lo mismo que con ella (+$((cb - ca)))" test "$((cd - cc))" = "$((cb - ca))"
  limpia moneda "$d"
fi

# ====================================================================================================================================
cierra_con() {   # cierra_con NOMBRE SENAL: una moneda, un mando de XP tocado y la senal con la ventana abierta
  local n="$1" sen="$2"; d=$(datos $n); nueva
  paso $F3 2.5; mira abierta
  paso 67 1.2; mira moneda
  toca "Unica:Saltar los silencios largos" 2.0; mira listo
  corre $n "$d" $sen 90
  e=$W/$n
}
if [[ " $escenas " == *" sigterm "* ]]; then
  echo "== sigterm (el apagado con la ventana abierta)"
  cierra_con sigterm TERM; d=$W/datos-sigterm; t=$e/traza.txt
  si "sigterm: sale con 0" test "$(cat $e/salio)" = 0
  si "sigterm: la rocola tenia creditos (la moneda con la ventana abierta)" test "$(creditos $e/estado-listo.txt)" -ge 1
  si "sigterm: rocola_estado.txt se BORRA (SIGTERM = apagado: WindowsShutDown)" test ! -f "$d/rocola_estado.txt"
  si "sigterm: la rocola se cierra con WindowsShutDown" contiene "$t" "closed Form1'Rocola' WindowsShutDown"
  si "sigterm: la ventana de ajustes (una hoja) se cierra con la rocola y su dialogo acaba" bash -c "grep -qE \"closed Hoja'Rocola · Ajustes.*(WindowsShutDown|FormOwnerClosing)\" '$t' && grep -q \"dialogo-fin Hoja'Rocola · Ajustes\" '$t'"
  si "sigterm: y lo cambiado en la ventana quedo guardado (saltar_silencios=0 en rocola_config.txt)" test "$(valor "$d/rocola_config.txt" saltar_silencios)" = 0
  limpia sigterm "$d"
fi
if [[ " $escenas " == *" sigusr1 "* ]]; then
  echo "== sigusr1 (los reinicios de Rocola OS con la ventana abierta)"
  cierra_con sigusr1 USR1; d=$W/datos-sigusr1; t=$e/traza.txt
  si "sigusr1: sale con 0" test "$(cat $e/salio)" = 0
  si "sigusr1: rocola_estado.txt se CONSERVA con los creditos de antes de cerrar ($(creditos $e/estado-listo.txt))" test -f "$d/rocola_estado.txt" -a -n "$(creditos $e/estado-listo.txt)" -a "$(creditos $d/rocola_estado.txt)" = "$(creditos $e/estado-listo.txt)"
  si "sigusr1: la rocola se cierra por la via de XP que conserva (TaskManagerClosing), no con WindowsShutDown" bash -c "grep -qF \"closed Form1'Rocola' TaskManagerClosing\" '$t' && ! grep -qF WindowsShutDown '$t'"
  si "sigusr1: la ventana de ajustes se cierra antes, con FormOwnerClosing" tiene "$t" "closed Hoja'Rocola · Ajustes.* FormOwnerClosing"
  si "sigusr1: y lo cambiado en la ventana quedo guardado (saltar_silencios=0)" test "$(valor "$d/rocola_config.txt" saltar_silencios)" = 0
  limpia sigusr1 "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" noche "* ]]; then
  echo "== noche (Sonido > De noche: «Probar ahora» se pone y se quita; el deslizador del 50 al 90 %)"
  d=$(datos noche); nueva
  paso $F3 2.5; mira abierta
  toca "Unica:Probar ahora" 1.5; mira probando; espera probando "BotonPlano'Quitar prueba'"
  toca "Unica:Quitar prueba" 1.5; mira quitada   # (desde 760fd7fa el nombre del boton sigue a su texto)
  toca "Unica:Cuánto se oye de noche" 1.0; paso 37 0.5; paso 37 0.5; mira listo   # a la mitad (70 %) y dos pasos a la izquierda
  corre noche "$d" KILL 90
  e=$W/noche
  revisa_espera noche
  np=$(valor "$d/rocola_config.txt" noche_pct)
  si "noche: el deslizador «Cuánto se oye de noche» quedo guardado dentro de su rango de 50 a 90 % (noche_pct=$np)" test -n "$np" -a "$np" -ge 50 -a "$np" -le 90 -a "$np" != 80
  limpia noche "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" guarda "* ]]; then
  echo "== guarda (lo que se toca se guarda al momento: la rocola muere con la ventana abierta)"
  d=$(datos guarda); nueva
  rm -f "$d/rocola_os.txt"
  paso $F3 2.5; mira abierta
  toca "Unica:Saltar los silencios largos" 1.0                 # un interruptor de XP (rocola_config.txt)
  toca "Unica:Cuánto se oye de noche" 0.8; paso 39 0.5; paso 39 0.8      # un deslizador de XP: a la mitad y dos pasos a la derecha
  toca UnicaSeccion:cielo 1.0; toca "Unica:Nubes pintadas" 1.0   # un interruptor de Rocola OS (rocola_os.txt)
  mira listo
  corre guarda "$d" KILL 90
  e=$W/guarda
  si "guarda: la rocola murio de golpe (SIGKILL: 137) con la ventana abierta" test "$(cat $e/salio)" = 137
  si "guarda: un interruptor de XP quedo guardado (saltar_silencios=0 en rocola_config.txt)" test "$(valor "$d/rocola_config.txt" saltar_silencios)" = 0
  np=$(valor "$d/rocola_config.txt" noche_pct)
  si "guarda: un deslizador de XP quedo guardado (noche_pct=$np: a la mitad de 50 a 90 y dos pasos mas, no el 80 de fabrica)" test -n "$np" -a "$np" != 80
  si "guarda: un interruptor de Rocola OS quedo guardado (nubes=0 en rocola_os.txt)" test "$(valor "$d/rocola_os.txt" nubes)" = 0
  si "guarda: lo guardado no es de fabrica (sin cerrar nada; rocola_config.txt existe)" test -s "$d/rocola_config.txt"
  si "guarda: rocola_error.txt sin fallos de Rocola OS" nocontiene "$d/rocola_error.txt" "Rocola OS"
  si "guarda: ni un solo «no hay una pieza»" nocontiene "$e/salida.txt" "no hay una pieza"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" ecualizador "* ]]; then
  echo "== ecualizador (Sonido > «Ecualizador…»: una banda se guarda al momento; «Todo en 0»)"
  d=$(datos ecualizador); nueva
  paso $F3 2.5; mira abierta
  toca "Unica:Ecualizador…" 1.2; mira hoja; espera hoja "${TIT}Sonido · "
  toca "Unica:500 Hz" 0.8; for k in 1 2 3 4 5 6 7 8; do paso 39 0.4; done
  mira listo
  corre ecualizador "$d" KILL 90
  e=$W/ecualizador
  eq=$(valor "$d/rocola_config.txt" eq_dueno); echo "   eq_dueno guardado con la ventana abierta: «$eq»"
  b5=$(echo "$eq" | cut -d';' -f5); otras=$(echo "$eq" | cut -d';' -f1-4,6- | tr -d '0.;-')
  si "ecualizador: la banda de 500 Hz se movio y se GUARDO al momento (quinta banda de eq_dueno=: $b5)" test -n "$eq" -a -n "$b5" -a "$b5" != "0.0" -a "$b5" != 0
  si "ecualizador: y las otras nueve siguen en 0" test -z "$otras"
  si "ecualizador: la rocola murio de golpe (137) con la ventana abierta" test "$(cat $e/salio)" = 137
  revisa_espera ecualizador
  limpia ecualizador "$d"
  # otra vez con esos datos: «Todo en 0» la deja en 0 y se guarda al cerrar
  nueva; PUL=""; paso $F3 2.5
  toca "Unica:Ecualizador…" 1.2; mira hoja2; espera hoja2 "${TIT}Sonido · "
  toca "Unica:Todo en 0" 1.5; paso 27 1.0; paso 27 1.5; mira cerrada; espera cerrada "^activa=Form1'Rocola'"
  mira listo
  corre ecualizador2 "$d" TERM 90
  eq2=$(valor "$d/rocola_config.txt" eq_dueno)
  si "ecualizador: «Todo en 0» deja las diez bandas en 0 (eq_dueno=«$eq2»)" test -n "$eq2" -a -z "$(echo "$eq2" | tr -d '0.;-')"
  revisa_espera ecualizador2
  limpia ecualizador2 "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" medir "* ]]; then
  echo "== medir («Medir este equipo»: la ventana se cierra, se mide y vuelve sola en Equipo > La rocola; tarda lo que tarde la maquina, hasta ${MEDIR_TOPE} s)"
  d=$(datos medir); nueva
  paso $F3 2.5; mira abierta
  toca UnicaSeccion:equipo; toca UnicaPestana1 1.2; mira antes; espera antes "${TIT}Equipo'"
  toca "Unica:Medir este equipo" 2.0   # (cerrarse se comprueba con la bitacora: dos «abierta»; medir aqui tarda segundos y el volcado de 1,5 s despues ya puede ver la ventana de vuelta)
  # (despues, un volcado cada 5 s: el que primero ensena la ventana otra vez es el de «volvio»)
  for k in $(seq 1 60); do EST="$EST,$(awk -v t="$T" -v k="$k" 'BEGIN { printf "%.2f", t + 5 * k }'):m$(printf %02d $k)"; done
  corre medir "$d" TERM "$MEDIR_TOPE" LISTO_PATRON="^activa=Hoja'Rocola · Ajustes · Equipo'"
  e=$W/medir
  revisa_espera medir
  vuelta=$(grep -lE "^activa=Hoja'Rocola · Ajustes · Equipo'" $e/estado-m*.txt 2>/dev/null | head -1)
  primero=$(ls $e/estado-m*.txt 2>/dev/null | head -1)
  echo "   la ventana volvio en el volcado: ${vuelta##*/} (de ${primero##*/})"
  si "medir: la ventana vuelve sola en Equipo (hay un volcado con ella)" test -n "$vuelta"
  si "medir: la ventana abrio dos veces en la bitacora (la de antes y la de vuelta)" test "$(abierta "$d")" = 2
  si "medir: sale con 0 (SIGTERM con la ventana abierta otra vez)" test "$(cat $e/salio)" = 0
  limpia medir "$d"
fi

# ====================================================================================================================================
if [[ " $escenas " == *" diag "* ]]; then
  echo "== diag («Diagnóstico completo»: la ventana se cierra, empieza y una tecla lo corta; la ventana no vuelve)"
  d=$(datos diag); nueva
  paso $F3 2.5; mira abierta
  toca UnicaSeccion:equipo; toca UnicaPestana1 1.2; mira antes; espera antes "${TIT}Equipo'"
  toca "Unica:Diagnóstico completo" 5.0; mira corriendo; espera corriendo "^activa=Form1'Rocola'"
  paso 37 3.0; mira cortado; espera cortado "^activa=Form1'Rocola'"       # una tecla (izquierda) lo corta
  mira listo
  corre diag "$d" TERM 150
  e=$W/diag
  revisa_espera diag
  si "diag: la ventana abrio UNA sola vez (cortado el diagnostico no vuelve)" test "$(abierta "$d")" = 1
  si "diag: sale con 0" test "$(cat $e/salio)" = 0
  limpia diag "$d"
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; fi
[ $mal = 0 ]
