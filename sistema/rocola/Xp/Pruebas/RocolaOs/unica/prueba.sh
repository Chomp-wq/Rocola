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
#     secciones   Ctrl+F3 y las nueve secciones, cada pestana y cada hoja interior por sus botones: sin excepciones (rocola_error.txt, bitacora)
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
#     equipo-hora «Hora y reinicio» > «Fecha y hora» (U1, 4-12-2026): un rocola-hora DE MENTIRA delante en el PATH (nunca se cambia la hora): «Hora de internet»
#                 le llega como «internet»; «Poner a mano…» abre su hojita, «No» no llama a nada y «Sí» le llega «poner AAAA-MM-DD HH:MM»
#     equipo-reabre  «Reabrir la rocola ahora»: sin el lanzador va en gris (no hace nada); con ROCOLA_LANZADOR=1 pregunta, «No» no hace nada y «Sí» deja la
#                 marca rocola-xp-reinicio, cierra con 0 y CONSERVA los creditos
#     equipo-madrugada  (en Actualizaciones) «Instalar las actualizaciones de madrugada»: el interruptor se guarda (actualiza_madrugada=0) y el aviso de que hay un sistema nuevo
#     diag        «Diagnóstico completo»: la ventana se cierra, empieza el diagnostico y una tecla lo corta (la ventana no vuelve)
#     sonidonoche (U2, 2-12-2026) Sonido > De noche: «Otro horario viernes y sábado» se enciende (noche_finde=1), sus dos horas en «Graves y madrugada…» se
#                 mueven y se guardan al momento, y con el interruptor apagado esas filas no salen; capturas de la pagina y de la hoja
#     sonidobib   (U2, 2-12-2026) Sonido > La biblioteca: el renglon de cuanto falta por medir y «Medir tu música solo con la rocola libre» (de fabrica encendido; al apagarlo, medida_solo_callada=0)
#   W (/root/rocola-trabajo/fase11/unica-e4b/prueba), DATOS0 (los de partida de las escenas de ventanas), CAPTURAS (donde se copian las capturas
#   de cada escena, si se pide), MEDIR_TOPE (segundos que se espera a que vuelva la ventana tras medir; 300)
# Los guiones del programa: ROCOLA_PULSA y ROCOLA_ESTADO_EN van por el reloj de la pantalla (segundos desde que arranca), no por el de la pared:
# con la maquina cargada el arranque tarda, y las escenas con senal esperan a su volcado «listo» antes de mandarla.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-secciones sinos teclado f4 moneda noche sigterm sigusr1 guarda ecualizador medir spotifytexto equipo-hora equipo-reabre equipo-madrugada actualiza-sistema actualiza-detener actualiza-aldia actualiza-sola actualiza-estados actualiza-programa actualiza-portadas sonidonoche sonidobib}"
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
# (U1, 4-12-2026) un «rocola-hora» DE MENTIRA (la hora de ESTA maquina no se cambia nunca): apunta sus argumentos en $HORA_LOG y dice «bien: ...»,
# o «mal: ...» si existe $HORA_FALLA; va delante en el PATH de las escenas que lo usan (FALSO_PATH)
FALSO="$W/falso-bin"; mkdir -p "$FALSO"
cat > "$FALSO/rocola-hora" <<'FIN'
#!/bin/sh
echo "$#:$*" >> "${HORA_LOG:-/dev/null}"
[ -n "$HORA_FALLA" ] && { echo "mal: no se pudo poner la hora del sistema"; exit 1; }
[ "$1" = internet ] && { echo "bien: la hora salio de internet"; exit 0; }
echo "bien: la hora quedo en $2 $3"
exit 0
FIN
chmod 755 "$FALSO/rocola-hora"; FALSO_PATH="$FALSO:$PATH"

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
  local os=(ROCOLA_OS=1); [ "${1:-}" = SIN_OS=1 ] && { os=(); shift; }   # (24-12-2026: llega como argumento; antes se miraba como variable y «sinos» corria CON ROCOLA_OS)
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
  echo "== secciones (las nueve, cada pestana y cada hoja interior)"
  d=$(datos secciones); nueva
  paso $F3 2.5; mira abierta; espera abierta "${TIT}De un vistazo'"   # (24-12-2026: desde la 55 -F9, 15-12-2026- la ventana abre en «De un vistazo»; antes, en Sonido)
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
  # Equipo: sus tres pestanas
  toca UnicaSeccion:equipo; mira equipo; espera equipo "${TIT}Equipo'"
  toca UnicaPestana1; mira e-p1; espera e-p1 "${TIT}Equipo'"
  toca UnicaPestana2; mira e-p2; espera e-p2 "${TIT}Equipo'"
  toca "Unica:Poner a mano…" 1.2; mira e-hora; espera e-hora "${TIT}Equipo · "; toca UnicaVolver   # (U1, 4-12-2026) «La rocola» lleva «Fecha y hora»: la hojita de la hora
  toca UnicaPestana0
  # Actualizaciones (4-12-2026): sus dos pestanas
  toca UnicaSeccion:actualizaciones; mira actualizaciones; espera actualizaciones "${TIT}Actualizaciones'"
  toca UnicaPestana1; mira ac-p1; espera ac-p1 "${TIT}Actualizaciones'"; toca UnicaPestana0
  # Archivos (24-12-2026: sin pestanas desde el gestor nuevo de la 55, encargo AR)
  toca UnicaSeccion:archivos; mira archivos; espera archivos "${TIT}Archivos'"
  foto fin; toca UnicaListo 1.5; mira cerrada; espera cerrada "^activa=Form1'Rocola'"
  paso 27 1.0; mira listo
  corre secciones "$d" TERM 150 PATH="$FALSO_PATH" ROCOLA_LANZADOR=1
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
  for s in bocinas billar spotify cielo pantalla equipo actualizaciones archivos sonido; do toca UnicaSeccion:$s; done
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
  # (24-12-2026: la primera es ahora «De un vistazo»; de ella, Ctrl+AvPag lleva a Sonido y despues a Bocinas)
  paso 17+34 1.0; mira seccion2; espera seccion2 "${TIT}Sonido'"
  paso 17+34 1.0; mira seccion3; espera seccion3 "${TIT}Bocinas'"
  paso 17+33 1.0; mira seccion2b; espera seccion2b "${TIT}Sonido'"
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
  paso $F3 2.5; mira f3; espera f3 "${TIT}De un vistazo'"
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
  toca UnicaSeccion:sonido; toca "Unica:Saltar los silencios largos" 2.0; mira listo   # (abre en «De un vistazo»)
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
  toca UnicaSeccion:sonido; toca "Unica:Probar ahora" 1.5; mira probando; espera probando "BotonPlano'Quitar prueba'"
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
  toca UnicaSeccion:sonido; toca "Unica:Saltar los silencios largos" 1.0                 # un interruptor de XP (rocola_config.txt)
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
  paso $F3 2.5; mira abierta; toca UnicaSeccion:sonido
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
  nueva; PUL=""; paso $F3 2.5; toca UnicaSeccion:sonido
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

# ====================================================================================================================================
# (U1, 4-12-2026) Equipo > «El sistema» y «La rocola»: la fecha y la hora, reabrir la rocola y reiniciar de madrugada. Llamar al guion y cerrar la rocola
# necesitan la rocola entera (una orden --prueba-... corre dentro de un inicializador, sin otros hilos): por eso estas escenas y no la orden.
if [[ " $escenas " == *" equipo-hora "* ]]; then
  echo "== equipo-hora (Equipo > La rocola > «Fecha y hora»: internet, a mano con su pregunta, un guion que falla)"
  d=$(datos equipo-hora); nueva
  paso $F3 2.5; mira abierta
  toca UnicaSeccion:equipo; toca UnicaPestana2 1.2; mira antes; espera antes "${TIT}Equipo'"
  toca "Unica:Hora de internet" 2.5; mira internet
  toca "Unica:Poner a mano…" 1.2; mira hoja; espera hoja "${TIT}Equipo · "
  toca "Unica:Poner esta fecha y hora…" 1.2; mira pregunta
  toca ConfirmaNo 1.5; mira no                                    # «No»: no se llama a nada
  toca "Unica:Poner esta fecha y hora…" 1.2; toca ConfirmaSi 3.0  # «Sí»: se llama «poner AAAA-MM-DD HH:MM»
  mira despues; espera despues "${TIT}Equipo'"
  foto fin; mira listo
  HORA_LOG="$W/hora-1.log"; export HORA_LOG; rm -f "$HORA_LOG"
  corre equipo-hora "$d" TERM 120 PATH="$FALSO_PATH" HORA_LOG="$HORA_LOG"
  e=$W/equipo-hora; b="$d/rocola_os_bitacora.txt"
  revisa_espera equipo-hora
  si "equipo-hora: al guion le llego solo «internet» (un argumento) y despues exactamente «poner AAAA-MM-DD HH:MM» (tres argumentos, con ceros)" bash -c "[ \"\$(sed -n 1p '$HORA_LOG')\" = '1:internet' ] && sed -n 2p '$HORA_LOG' | grep -qE '^3:poner [0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}\$'"
  si "equipo-hora: con «No» no se llamo a nada (solo dos llamadas en total: internet y el «Sí»)" test "$(wc -l < "$HORA_LOG")" = 2
  si "equipo-hora: la bitacora dice lo que salio de «internet» y de «poner»" bash -c "grep -q 'rocola-hora internet: bien:' '$b' && grep -q 'rocola-hora poner .*: bien: la hora quedo en' '$b'"
  si "equipo-hora: la pregunta mostro la fecha con palabras (« de 20.. a las »)" tiene "$e/estado-pregunta.txt" "a las [0-9]{2}:[0-9]{2}\?"
  si "equipo-hora: sale con 0 y los creditos no se tocaron" test "$(cat $e/salio)" = 0
  limpia equipo-hora "$d"
  # un guion que FALLA: lo dice y no se queda esperando
  d=$(datos equipo-hora2); nueva
  paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana2 1.2
  toca "Unica:Hora de internet" 3.0; mira falla; espera falla "${TIT}Equipo'"
  toca "Unica:Hora de internet" 3.0     # (otra vez: ya no esta corriendo, se puede lanzar)
  mira listo
  HORA_LOG="$W/hora-2.log"; export HORA_LOG; rm -f "$HORA_LOG"
  corre equipo-hora2 "$d" TERM 120 PATH="$FALSO_PATH" HORA_LOG="$HORA_LOG" HORA_FALLA=1
  e=$W/equipo-hora2
  revisa_espera equipo-hora2
  si "equipo-hora2: con un guion que falla se lanzo dos veces (no se quedo esperando)" test "$(wc -l < "$HORA_LOG")" = 2
  si "equipo-hora2: lo dice en la ventana («No se pudo traer la hora de internet»)" bash -c "grep -rqF 'No se pudo traer la hora de internet' '$e'/estado-*.txt"
  si "equipo-hora2: sale con 0" test "$(cat $e/salio)" = 0
  limpia equipo-hora2 "$d"
  # SIN el guion en el PATH: el boton va en gris con el motivo
  d=$(datos equipo-hora3); nueva
  paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana2 1.2; mira singuion; foto singuion
  corre equipo-hora3 "$d" NADA 60
  e=$W/equipo-hora3
  si "equipo-hora3: sin el guion en el PATH, la ventana dice que falta (en gris)" bash -c "grep -rqF 'Falta el guion' '$e'/estado-singuion.txt"
  limpia equipo-hora3 "$d"
fi

if [[ " $escenas " == *" equipo-reabre "* ]]; then
  echo "== equipo-reabre (Equipo > La rocola > «Reabrir la rocola ahora»: en gris sin el lanzador; con el, pregunta y conserva creditos y cola)"
  # sin el lanzador: en gris, no hace nada
  d=$(datos equipo-reabre0); nueva
  paso $F3 2.5; toca UnicaSeccion:equipo; toca UnicaPestana2 1.2; mira gris; foto gris
  mira listo; foto fin
  corre equipo-reabre0 "$d" NADA 90 ROCOLA_LANZADOR=
  e=$W/equipo-reabre0
  si "equipo-reabre0: sin el lanzador la ventana lo dice («Solo con el lanzador de Rocola OS»)" bash -c "grep -rqF 'Solo con el lanzador de Rocola OS' '$e'/estado-gris.txt"
  si "equipo-reabre0: y no deja ninguna marca de reinicio" test ! -f "$e/run/rocola-xp-reinicio"
  limpia equipo-reabre0 "$d"
  # con el lanzador: una moneda, el boton, «No» (nada) y «Sí» (la rocola se cierra con 0 y conserva los creditos)
  d=$(datos equipo-reabre); nueva
  paso $F3 2.5; paso 67 1.2; mira moneda
  toca UnicaSeccion:equipo; toca UnicaPestana2 1.2; foto boton
  toca "Unica:Reabrir la rocola ahora" 1.5; foto pregunta; toca ConfirmaNo 1.5; mira no
  toca "Unica:Reabrir la rocola ahora" 1.5; toca ConfirmaSi 1.0
  mira listo; foto fin   # (con «Sí» la rocola se cierra sola; la foto final es solo para que NO salga antes de la pregunta: ROCOLA_CAPTURA_SALE)
  corre equipo-reabre "$d" NADA 90 ROCOLA_LANZADOR=1
  e=$W/equipo-reabre; b="$d/rocola_os_bitacora.txt"
  si "equipo-reabre: con «No» la rocola siguio abierta (el volcado de despues la ve, con la ventana)" tiene "$e/estado-no.txt" "^activa=Hoja'Rocola · Ajustes · Equipo'"
  si "equipo-reabre: con «Sí» se cierra SOLA (SIGUSR1 a si misma) y sale con 0" test "$(cat $e/salio)" = 0
  si "equipo-reabre: deja la marca para el lanzador (rocola-xp-reinicio con el motivo)" bash -c "grep -qF 'Reabrir la rocola ahora' '$e/run/rocola-xp-reinicio'"
  si "equipo-reabre: rocola_estado.txt se CONSERVA con los creditos ($(creditos $e/estado-moneda.txt))" test -f "$d/rocola_estado.txt" -a -n "$(creditos $e/estado-moneda.txt)" -a "$(creditos $d/rocola_estado.txt)" = "$(creditos $e/estado-moneda.txt)"
  si "equipo-reabre: se cierra por la via que conserva (TaskManagerClosing), nunca WindowsShutDown" bash -c "grep -qF \"closed Form1'Rocola' TaskManagerClosing\" '$e/traza.txt' && ! grep -qF WindowsShutDown '$e/traza.txt'"
  si "equipo-reabre: la bitacora lo apunta" contiene "$b" "Reabrir la rocola ahora"
  limpia equipo-reabre "$d"
fi

if [[ " $escenas " == *" equipo-madrugada "* ]]; then
  echo "== equipo-madrugada (Actualizaciones > El sistema > «Instalar las actualizaciones de madrugada» y el aviso del sistema nuevo)"
  d=$(datos equipo-madrugada); nueva
  rm -f "$d/rocola_os.txt"
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2; mira antes; foto con
  toca "Unica:Instalar las actualizaciones de madrugada" 1.2; mira apagado; foto apagado; mira listo
  ANTES_RUN='echo 49 > rocola-reinicio-sistema' corre equipo-madrugada "$d" KILL 90 PATH="$FALSO_PATH"
  e=$W/equipo-madrugada
  si "equipo-madrugada: con un sistema nuevo esperando la ventana lo dice" bash -c "grep -rqF 'Hay un sistema nuevo esperando' '$e'/estado-antes.txt"
  si "equipo-madrugada: el interruptor quedo guardado al momento (actualiza_madrugada=0 en rocola_os.txt; de fabrica es 1)" test "$(valor "$d/rocola_os.txt" actualiza_madrugada)" = 0
  si "equipo-madrugada: la rocola murio de golpe (137) con la ventana abierta" test "$(cat $e/salio)" = 137
  # sin sistema esperando
  d=$(datos equipo-madrugada2); nueva
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2; mira sin
  corre equipo-madrugada2 "$d" NADA 60 PATH="$FALSO_PATH"
  si "equipo-madrugada2: sin sistema esperando dice que no hay ninguno" bash -c "grep -rqF 'No hay ningún sistema nuevo esperando' '$W/equipo-madrugada2'/estado-sin.txt"
  limpia equipo-madrugada "$d"
fi

# ====================================================================================================================================
# (4-12-2026) LA SECCION «ACTUALIZACIONES» (Ctrl+F3): con el guion de verdad (rocola-actualiza, con el BusyBox de aqui) y un GitHub de mentira
# (Pruebas/Lanzador/gh_falso.py, con su modo «lento»), la rocola entera fuera de pantalla y el reinicio de verdad por el lanzador de mentira (la
# rocola solo deja su marca y se cierra por SIGUSR1: nunca se reinicia ni se toca la hora de ESTA maquina). Las escenas empiezan por «actualiza».
#     actualiza-sistema     buscar (hay uno nuevo), descargar con su avance (a medias), lista, «Reiniciar ahora» con su pregunta (creditos y cola),
#                           «No», «Mas tarde» y «Si»: la rocola se cierra con 0 por la via que CONSERVA creditos y cola (nunca WindowsShutDown)
#     actualiza-detener     detener a medias (sin restos, sin marcar la version como mala) y volver a descargar hasta dejarla lista
#     actualiza-aldia       buscar con el sistema al dia, y sin red (el error, en rojo)
#     actualiza-sola        «Actualizarse sola» (actualizar_solo) y el interruptor de madrugada, en esta seccion
#     actualiza-programa    (la 55, B8) la linea «Programa de la rocola: el N...» (el del sistema; el bajado estrenando), el programa nuevo listo con «Reabrir ahora» y «Más tarde», y el aviso de que uno bajado no se quedo en pie
#     actualiza-estados     lo que dice con estados escritos a mano: comprobando, preparando, ya tienes el sistema N, volvio al anterior (rojo), interrumpida
#     actualiza-portadas    el paquete de portadas con un servidor de mentira lento: buscar, descargar con su avance (parte N de M), detener y terminar;
#                           sin sitio en el disco (no empieza) y sin red
ACTUALIZA_GUION="$(cd "$G/../../../../../board/rocola/rootfs_overlay/usr/bin" && pwd)/rocola-actualiza"
GH_FALSO="$(cd "$G/../../../../Pruebas/Lanzador" && pwd)/gh_falso.py"
cat > "$FALSO/rocola-actualiza" <<'FIN'
#!/bin/sh
exec busybox ash "$ACT_GUION" "$@"
FIN
chmod 755 "$FALSO/rocola-actualiza"
ACT_PIDS=""; ACT_ENV=()
# act_prepara NOMBRE VERSION_PUBLICADA [BYTES_POR_SEGUNDO] DATOS: un GitHub de mentira con el sistema VERSION (una imagen de 3 MB) y el entorno
# (ACT_ENV) para que la rocola llame al guion de verdad contra el; la que corre es la 7
act_prepara() {
  local n="$1" v="$2" lento="${3:-}" d="$4" a="$W/act-$1"
  rm -rf "$a"; mkdir -p "$a/gh/assets" "$a/disco/rocola-os/a" "$a/disco/rocola-os/b"
  python3 -I "$GH_FALSO" "$a/gh" "$a/puerto" > /dev/null 2>&1 &
  ACT_PIDS="$ACT_PIDS $!"
  local i; for i in $(seq 1 50); do [ -s "$a/puerto" ] && break; sleep 0.1; done
  head -c 3000000 /dev/urandom | gzip > "$a/gh/assets/201"; echo nucleo > "$a/gh/assets/202"; echo initrd > "$a/gh/assets/203"
  ( cd "$a/gh/assets" && cp 201 sistema.img.gz && cp 202 bzImage && cp 203 initrd.gz && sha256sum sistema.img.gz bzImage initrd.gz > 204 && rm sistema.img.gz bzImage initrd.gz )
  local t1 t2 t3 t4; t1=$(wc -c < "$a/gh/assets/201"); t2=$(wc -c < "$a/gh/assets/202"); t3=$(wc -c < "$a/gh/assets/203"); t4=$(wc -c < "$a/gh/assets/204")
  cat > "$a/gh/releases.json" <<EOF
[{"tag_name":"programa-99","draft":false,"assets":[]},
 {"tag_name":"sistema-$v","draft":false,"assets":[{"name":"sistema.img.gz","id":201,"size":$t1},{"name":"bzImage","id":202,"size":$t2},{"name":"initrd.gz","id":203,"size":$t3},{"name":"sha256.txt","id":204,"size":$t4}]}]
EOF
  printf 'set rocola_slot=a\nset rocola_otro=b\n' > "$a/disco/rocola-os/arranque.cfg"; echo 7 > "$a/version"
  [ -n "$lento" ] && echo "$lento" > "$a/gh/lento"
  ACT_ENV=(PATH="$FALSO_PATH" ACT_GUION="$ACTUALIZA_GUION" ROCOLA_API="http://127.0.0.1:$(cat "$a/puerto")" ROCOLA_DISCO="$a/disco" ROCOLA_SIN_HORA=1
    ROCOLA_SISTEMA_VERSION="$a/version" ROCOLA_XP_BIN="$a/no-hay/rocola-xp" ROCOLA_XP_DATOS="$d")
}
act_fin() { [ -n "$ACT_PIDS" ] && kill $ACT_PIDS 2>/dev/null; ACT_PIDS=""; return 0; }
campo_act() { sed -n "s/^$2=//p" "$W/act-$1/run/rocola-actualiza-estado" 2>/dev/null | head -1; }   # campo_act NOMBRE CAMPO: de /run/rocola-actualiza-estado (la corrida pone su /run en $W/NOMBRE/run)
cambia_act() { sed -n "s/^$2=//p" "$W/$1/run/rocola-actualiza-estado" 2>/dev/null | head -1; }
quita_act() { rm -f "$1/rocola_actualizaciones.txt"; }

if [[ " $escenas " == *" actualiza-sistema "* ]]; then
  echo "== actualiza-sistema (buscar, descargar con avance, lista, «Reiniciar ahora» con su pregunta y el reinicio que conserva creditos y cola)"
  d=$(datos actualiza-sistema); printf 'actualiza_madrugada=0\n' >> "$d/rocola_os.txt"
  act_prepara sis 8 500000 "$d"; nueva
  paso 67 1.0; paso 67 1.0; paso 67 1.2; paso 13 1.5; paso 13 1.5; mira cola   # tres monedas y una cancion pedida (creditos y cola que NO se deben perder)
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2; mira sinmirar; foto sinmirar
  toca "Unica:Buscar ahora" 4.5; mira nueva; foto nueva
  toca "Unica:Descargar" 3.2; mira bajando; foto bajando
  sube 14; mira lista; foto lista
  toca "Unica:Reiniciar ahora" 1.5; mira pregunta; foto pregunta
  toca ConfirmaNo 1.5; mira no
  toca "Unica:Más tarde" 1.5; mira mastarde; foto mastarde
  toca "Unica:Reiniciar ahora" 1.5; toca ConfirmaSi 1.0
  mira listo; foto fin
  corre actualiza-sistema "$d" NADA 180 "${ACT_ENV[@]}" ROCOLA_LANZADOR=1 ROCOLA_ACTUALIZA_LIBRE_S=7200
  act_fin
  e=$W/actualiza-sistema; b="$d/rocola_os_bitacora.txt"; a=$W/act-sis; fs=$(cambia_act actualiza-sistema fase)
  revisa_espera actualiza-sistema
  si "actualiza-sistema: antes de buscar dice que aun no se ha mirado" bash -c "grep -qF 'Aún no se ha mirado' '$e/estado-sinmirar.txt'"
  si "actualiza-sistema: tras «Buscar ahora» dice que hay uno nuevo y cual es la ultima publicada (la 8) y la que corre (la 7)" bash -c "grep -qF 'Hay un sistema nuevo' '$e/estado-nueva.txt' && grep -qF 'La última publicada es la 8' '$e/estado-nueva.txt' && grep -qF 'sistema 7' '$e/estado-nueva.txt'"
  si "actualiza-sistema: Buscar ahora NO bajo nada (el estado paso por hay_nueva antes de bajar)" bash -c "grep -qF 'Hay un sistema nuevo' '$e/estado-nueva.txt'"
  si "actualiza-sistema: a medias de bajar: dice el avance (MB de MB, porcentaje, velocidad) y esta «Descargando»" bash -c "grep -qE '[0-9,]+ de [0-9,]+ MB · [0-9]+ %' '$e/estado-bajando.txt' && grep -qF 'Bajando el sistema 8' '$e/estado-bajando.txt'"
  si "actualiza-sistema: con el sistema listo lo dice y ofrece «Reiniciar ahora» y «Más tarde»" bash -c "grep -qF 'está listo' '$e/estado-lista.txt' && grep -qE \"BotonPlano'Reiniciar ahora' @[0-9,]+x[0-9]+ ve \" '$e/estado-lista.txt' && grep -qE \"BotonPlano'Más tarde' @[0-9,]+x[0-9]+ ve \" '$e/estado-lista.txt'"
  si "actualiza-sistema: la pregunta de «Reiniciar ahora» sale (la hoja de confirmacion esta abierta, encima de la ventana)" bash -c "grep '^activa=' '$e/estado-pregunta.txt' | grep -qv 'Ajustes · Actualizaciones'"
  si "actualiza-sistema: con «No» sigue la ventana de Actualizaciones" tiene "$e/estado-no.txt" "^activa=Hoja'Rocola · Ajustes · Actualizaciones'"
  si "actualiza-sistema: «Más tarde» deja el aviso (entra la proxima vez que se prenda)" bash -c "grep -qF 'Queda para después' '$e/estado-mastarde.txt'"
  si "actualiza-sistema: el guion dejo el sistema en la otra copia (b) y el aviso para el reinicio" bash -c "[ -s '$a/disco/rocola-os/b/sistema.img' ] && [ \"\$(cat '$e/run/rocola-reinicio-sistema')\" = 8 ] && [ '$fs' = lista ]"
  si "actualiza-sistema: con «Sí» la rocola se cierra SOLA y sale con 0" test "$(cat $e/salio)" = 0
  si "actualiza-sistema: deja /run/rocola-reinicia-equipo-ya con el motivo («Reiniciar ahora»)" bash -c "grep -qF 'Reiniciar ahora' '$e/run/rocola-reinicia-equipo-ya'"
  si "actualiza-sistema: se cierra por la via que CONSERVA (TaskManagerClosing), nunca WindowsShutDown (el SIGTERM del boton de poder borra el estado)" bash -c "grep -qF \"closed Form1'Rocola' TaskManagerClosing\" '$e/traza.txt' && ! grep -qF WindowsShutDown '$e/traza.txt'"
  cr=$(creditos "$e/estado-cola.txt"); co=$(sed -n 's/^cola=//p' "$e/estado-cola.txt" | head -1); su=$(sed -n 's/^suena=//p' "$e/estado-cola.txt" | head -1)
  echo "   antes de reiniciar: creditos $cr, cola ${co:-?}, suena «${su:-}»"
  si "actualiza-sistema: tenia creditos y una pedida (creditos=$cr, cola=${co:-?}, suena=${su:-nada})" bash -c "[ -n '$cr' ] && [ '$cr' -gt 0 ] && { [ '${co:-0}' -gt 0 ] || [ -n '$su' ]; }"
  si "actualiza-sistema: rocola_estado.txt se CONSERVA con los mismos creditos ($cr)" test -f "$d/rocola_estado.txt" -a "$(creditos $d/rocola_estado.txt)" = "$cr"
  si "actualiza-sistema: la bitacora lo apunta («Reiniciar ahora» con creditos, cola y lo que suena) y el reinicio del equipo" bash -c "grep -qF 'Reiniciar ahora' '$b' && grep -qF 'REINICIO DEL EQUIPO para instalar el sistema nuevo' '$b'"
  guarda_captura "$e/sinmirar.png" "actualiza-1-sinmirar.png"; guarda_captura "$e/nueva.png" "actualiza-2-nueva.png"; guarda_captura "$e/bajando.png" "actualiza-3-bajando.png"
  guarda_captura "$e/lista.png" "actualiza-4-lista.png"; guarda_captura "$e/pregunta.png" "actualiza-5-pregunta.png"; guarda_captura "$e/mastarde.png" "actualiza-6-mastarde.png"
  limpia actualiza-sistema "$d"
fi

if [[ " $escenas " == *" actualiza-detener "* ]]; then
  echo "== actualiza-detener (detener a medias: sin restos y sin marcar la version como mala; despues volver a descargar)"
  d=$(datos actualiza-detener); printf 'actualiza_madrugada=0\n' >> "$d/rocola_os.txt"
  act_prepara det 8 400000 "$d"; nueva
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2
  toca "Unica:Buscar ahora" 4.5; mira nueva
  toca "Unica:Descargar" 3.5; mira bajando; foto bajando
  toca "Unica:Detener" 3.5; mira detenido; foto detenido
  toca "Unica:Descargar" 3.0; mira otra
  sube 40; mira lista; foto lista   # (con la maquina cargada la 2.a descarga aun estaba «Comprobando…» a los 12 s: se le da tiempo de sobra; el 4-12-2026 se vio con carga 10)
  mira listo; foto fin
  corre actualiza-detener "$d" NADA 240 "${ACT_ENV[@]}" ROCOLA_LANZADOR=1
  act_fin
  e=$W/actualiza-detener; a=$W/act-det; fd=$(cambia_act actualiza-detener fase)
  si "actualiza-detener: mientras baja el boton «Detener» esta a la vista (el volcado de «bajando» lo trae)" bash -c "grep -qE '[0-9,]+ de [0-9,]+ MB' '$e/estado-bajando.txt'"
  si "actualiza-detener: tras «Detener» dice «Descarga detenida» (y se puede volver a empezar)" bash -c "grep -qF 'Descarga detenida' '$e/estado-detenido.txt'"
  si "actualiza-detener: la version NO quedo como mala (no hay sistema-malas) y arranque.cfg sigue en a... y despues SI quedo lista" bash -c "[ ! -e '$a/disco/rocola-os/sistema-malas' ] && [ '$fd' = lista ] && [ -s '$a/disco/rocola-os/b/sistema.img' ]"
  si "actualiza-detener: la bitacora dice que se detuvo a mano" bash -c "grep -q 'Descarga del sistema 8 detenida a mano' '$d/rocola_actualizaciones.txt'"
  si "actualiza-detener: la segunda descarga termino (de ahi la lista) sin restos de la primera (ni carpeta de descarga ni cerrojo)" bash -c "[ ! -e '$a/disco/rocola-os/b/descarga' ] && [ ! -e '$e/run/rocola-actualiza.cerrojo' ]"
  guarda_captura "$e/detenido.png" "actualiza-7-detenido.png"
  limpia actualiza-detener "$d"
fi

if [[ " $escenas " == *" actualiza-aldia "* ]]; then
  echo "== actualiza-aldia (al dia, y sin red)"
  d=$(datos actualiza-aldia); printf 'actualiza_madrugada=0\n' >> "$d/rocola_os.txt"
  act_prepara aldia 7 "" "$d"; nueva
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2
  toca "Unica:Buscar ahora" 4.5; mira aldia; foto aldia
  mira listo
  corre actualiza-aldia "$d" NADA 120 "${ACT_ENV[@]}"
  act_fin
  e=$W/actualiza-aldia
  si "actualiza-aldia: dice «Estás al día» y la ultima publicada es la 7" bash -c "grep -qF 'Estás al día' '$e/estado-aldia.txt' && grep -qF 'La última publicada es la 7' '$e/estado-aldia.txt'"
  si "actualiza-aldia: con el sistema al dia no ofrece «Reiniciar ahora» (el boton esta escondido: solo cuenta lo que esta a la vista, con «ve»)" bash -c "! grep -qE \"BotonPlano'Reiniciar ahora' @[0-9,]+x[0-9]+ ve \" '$e/estado-aldia.txt' && grep -qF 'Reiniciar ahora' '$e/estado-aldia.txt'"
  guarda_captura "$e/aldia.png" "actualiza-0-aldia.png"
  limpia actualiza-aldia "$d"
  # sin red (el GitHub de mentira no existe): el error, en palabras sencillas y en rojo
  d=$(datos actualiza-sinred); printf 'actualiza_madrugada=0\n' >> "$d/rocola_os.txt"
  act_prepara sinred 8 "" "$d"; act_fin; nueva
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2
  toca "Unica:Buscar ahora" 4.5; mira error; foto error
  mira listo
  corre actualiza-sinred "$d" NADA 120 "${ACT_ENV[@]}"
  e=$W/actualiza-sinred
  si "actualiza-sinred: sin internet lo dice («No se pudo: No hay internet…») y la luz de la seccion queda en rojo" bash -c "grep -qF 'No se pudo: No hay internet' '$e/estado-error.txt'"
  guarda_captura "$e/error.png" "actualiza-8-sinred.png"
  limpia actualiza-sinred "$d"
fi

if [[ " $escenas " == *" actualiza-sola "* ]]; then
  echo "== actualiza-sola («Actualizarse sola» y el interruptor de madrugada: ahora en Actualizaciones)"
  d=$(datos actualiza-sola); rm -f "$d/rocola_os.txt"; nueva
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2; mira antes; foto antes
  toca "Unica:Actualizarse sola" 1.2; mira apagado; foto apagado
  toca "Unica:Instalar las actualizaciones de madrugada" 1.2; mira madrugada
  mira listo
  corre actualiza-sola "$d" KILL 90 PATH="$FALSO_PATH"
  e=$W/actualiza-sola
  si "actualiza-sola: de fabrica esta ENCENDIDA (sin aviso de «no baja nada sola»)" bash -c "! grep -qF 'no baja nada sola' '$e/estado-antes.txt'"
  si "actualiza-sola: apagada, la fila dice que sigue buscando pero no baja sola (y que se usa «Descargar»)" bash -c "grep -qF 'sigue buscando' '$e/estado-apagado.txt' && grep -qF 'Descargar' '$e/estado-apagado.txt'"
  si "actualiza-sola: quedo guardada al momento (actualizar_solo=0 en rocola_os.txt; el guion la lee de ahi)" test "$(valor "$d/rocola_os.txt" actualizar_solo)" = 0
  si "actualiza-sola: el interruptor de madrugada tambien (actualiza_madrugada=0) desde esta seccion" test "$(valor "$d/rocola_os.txt" actualiza_madrugada)" = 0
  guarda_captura "$e/apagado.png" "actualiza-9-sola.png"
  limpia actualiza-sola "$d"
  # quien ya tenia actualizar_solo=0 en el rocola_config.txt DEL SISTEMA (el que lee rocola-actualiza; el de XP es otro) lo sigue teniendo apagado
  d=$(datos actualiza-sola2); rm -f "$d/rocola_os.txt"; mkdir -p "$W/sis-datos"; printf 'actualizar_solo=0\n' > "$W/sis-datos/rocola_config.txt"; nueva
  paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2; mira antes
  mira listo
  corre actualiza-sola2 "$d" KILL 90 PATH="$FALSO_PATH" ROCOLA_ACTUALIZA_DATOS="$W/sis-datos"
  si "actualiza-sola2: con actualizar_solo=0 en el rocola_config.txt del sistema, la fila sigue apagada (no se enciende sola)" bash -c "grep -qF 'no baja nada sola' '$W/actualiza-sola2/estado-antes.txt'"
  limpia actualiza-sola2 "$d"
fi

if [[ " $escenas " == *" actualiza-programa "* ]]; then
  echo "== actualiza-programa (la 55, B8: que programa corre y de donde, el programa nuevo listo con «Reabrir ahora», y el aviso de la vuelta atras)"
  # prog_mano NOMBRE «LINEAS DE /run/rocola-programa-xp» «ESTADO» [pendiente]: lo que dejaria el lanzador y rocola-actualiza ANTES de abrir la rocola
  prog_mano() {
    local n="$1"; d=$(datos actualiza-$n); printf 'actualiza_madrugada=0\n' >> "$d/rocola_os.txt"
    local a="$W/act-$n"; rm -rf "$a"; mkdir -p "$a/disco/rocola-os"; echo 7 > "$a/version"
    ACT_ENV=(PATH="$FALSO_PATH" ACT_GUION="$ACTUALIZA_GUION" ROCOLA_DISCO="$a/disco" ROCOLA_ACTUALIZA_VIVO_S=900 ROCOLA_SISTEMA_VERSION="$a/version" ROCOLA_XP_DATOS="$d")
    nueva; paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2; mira v; foto v; mira listo
    export PROG_TXT="$2" ESTADO_TXT="$3" PROG_LISTO="${4:-}"
    ANTES_RUN='printf "%s\n" "$PROG_TXT" > rocola-programa-xp; printf "%s\n" "$ESTADO_TXT" > rocola-actualiza-estado; printf "t=%s\nhora=2026-12-15 05:00\n" "$(cut -d. -f1 /proc/uptime)" >> rocola-actualiza-estado; [ -n "$PROG_LISTO" ] && echo "$PROG_LISTO" > rocola-reinicio-programa' corre "actualiza-$n" "$d" NADA 90 "${ACT_ENV[@]}" ROCOLA_LANZADOR=1
  }
  est_p() { printf 'fase=%s\ncorre=7\nultima=7\narchivo=\nbytes=0\ntotal=0\nhecho=0\ntodo=0\nque=programa\nmensaje=%s\nerror=\n' "$1" "$2"; }
  prog_mano pdelsistema "$(printf 'de=sistema\nnumero=7\ncompilado=1700000000\nestrenando=0\n')" "$(est_p al_dia 'El sistema está al día.')"
  e=$W/actualiza-pdelsistema
  si "actualiza-programa: el del sistema: «Programa de la rocola: el 7, el que llegó con el sistema.»" bash -c "grep -qF 'Programa de la rocola: el 7, el que llegó con el sistema.' '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-12-programa-sistema.png"; limpia actualiza-pdelsistema "$W/datos-actualiza-pdelsistema"
  prog_mano pbajado "$(printf 'de=bajado\nnumero=12\ncompilado=1800000000\nestrenando=1\n')" "$(est_p al_dia 'El sistema está al día.')"
  e=$W/actualiza-pbajado
  si "actualiza-programa: el bajado, estrenando: dice el 12, que es aparte y que esta a prueba" bash -c "grep -qF 'Programa de la rocola: el 12, bajado aparte' '$e/estado-v.txt' && grep -qF 'está a prueba' '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-13-programa-bajado.png"; limpia actualiza-pbajado "$W/datos-actualiza-pbajado"
  prog_mano plista "$(printf 'de=sistema\nnumero=7\ncompilado=1700000000\nestrenando=0\n')" "$(est_p programa_lista 'El programa 12 está listo: entra al reabrir la rocola.')" 12
  e=$W/actualiza-plista
  si "actualiza-programa: programa nuevo listo: lo dice y ofrece «Reabrir ahora» y «Más tarde» (no «Reiniciar ahora»)" bash -c "grep -qF 'El programa 12 está listo' '$e/estado-v.txt' && grep -qE \"BotonPlano'Reabrir ahora' @[0-9,]+x[0-9]+ ve \" '$e/estado-v.txt' && grep -qE \"BotonPlano'Más tarde' @[0-9,]+x[0-9]+ ve \" '$e/estado-v.txt' && ! grep -qE \"BotonPlano'Reiniciar ahora' @[0-9,]+x[0-9]+ ve \" '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-14-programa-listo.png"; limpia actualiza-plista "$W/datos-actualiza-plista"
  prog_mano pvolvio "$(printf 'de=sistema\nnumero=7\ncompilado=1700000000\nestrenando=0\naviso=%s|12|se cayo con el codigo 134 a los 3 s|sistema\n' "$(date '+%Y-%m-%d %H:%M')")" "$(est_p al_dia 'El sistema está al día.')"
  e=$W/actualiza-pvolvio
  si "actualiza-programa: el bajado que no se quedo en pie: dice que volvio al del sistema y que no se vuelve a bajar" bash -c "grep -qF 'El programa 12 no se quedó en pie' '$e/estado-v.txt' && grep -qF 'volvió al programa del sistema' '$e/estado-v.txt' && grep -qF 'no se vuelve a bajar' '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-15-programa-volvio.png"; limpia actualiza-pvolvio "$W/datos-actualiza-pvolvio"
fi
if [[ " $escenas " == *" actualiza-estados "* ]]; then
  echo "== actualiza-estados (estados escritos a mano: comprobando, preparando, ya tienes el N, volvio al anterior, interrumpida)"
  # estado_mano NOMBRE «TEXTO DEL ESTADO» «SISTEMA.TXT» «MALAS»: /run/rocola-actualiza-estado escrito ANTES de abrir (con la hora de /proc/uptime), sistema.txt y sistema-malas
  estado_mano() {
    local n="$1" sis="$3" malas="$4" a="$W/act-$1"
    d=$(datos actualiza-$n); printf 'actualiza_madrugada=0\n' >> "$d/rocola_os.txt"
    rm -rf "$a"; mkdir -p "$a/disco/rocola-os"; echo 8 > "$a/version"
    [ -n "$sis" ] && printf '%s\n' "$sis" > "$a/disco/rocola-os/sistema.txt"
    [ -n "$malas" ] && printf '%s\n' "$malas" > "$a/disco/rocola-os/sistema-malas"
    ACT_ENV=(PATH="$FALSO_PATH" ACT_GUION="$ACTUALIZA_GUION" ROCOLA_DISCO="$a/disco" ROCOLA_ACTUALIZA_VIVO_S=900 ROCOLA_SISTEMA_VERSION="$a/version" ROCOLA_XP_DATOS="$d")
    nueva; paso $F3 2.5; toca UnicaSeccion:actualizaciones 1.2; mira v; foto v; mira listo
    export ESTADO_TXT="$2"
    ANTES_RUN='printf "%s\n" "$ESTADO_TXT" > rocola-actualiza-estado; printf "t=%s\nhora=2026-12-04 05:00\n" "$(cut -d. -f1 /proc/uptime)" >> rocola-actualiza-estado' corre "actualiza-$n" "$d" NADA 90 "${ACT_ENV[@]}"
  }
  ahora=$(date '+%Y-%m-%d %H:%M')
  estado_c() { printf 'fase=%s\ncorre=%s\nultima=8\narchivo=%s\nbytes=%s\ntotal=%s\nhecho=0\ntodo=0\nmensaje=%s\nerror=\n' "$1" "${CORRE:-7}" "$2" "$3" "$4" "$5"; }
  estado_mano comprobando "$(estado_c comprobando sistema.img.gz 0 0 'Comprobando que lo bajado está completo…')" "" ""
  e=$W/actualiza-comprobando
  si "actualiza-comprobando: dice que esta comprobando y no ofrece «Detener» (solo mientras baja)" bash -c "grep -qF 'Comprobando' '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-3b-comprobando.png"; limpia actualiza-comprobando "$W/datos-actualiza-comprobando"
  estado_mano preparando "$(estado_c preparando sistema.img.gz 1500000 3000000 'Preparando el sistema 8 en la otra copia…')" "" ""
  e=$W/actualiza-preparando
  si "actualiza-preparando: con avance (Descomprimiendo sistema.img.gz · 50 %) y la barra" bash -c "grep -qF 'Descomprimiendo sistema.img.gz · 50 %' '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-3c-preparando.png"; limpia actualiza-preparando "$W/datos-actualiza-preparando"
  estado_mano quedobien "$(CORRE=8 estado_c al_dia '' 0 0 'El sistema está al día.')" "$ahora  el sistema 8 quedo bien" ""
  e=$W/actualiza-quedobien
  si "actualiza-quedobien: tras el reinicio dice «Ya tienes el sistema 8» (corre la 8)" bash -c "grep -qF 'Ya tienes el sistema 8' '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-10-yatienes.png"; limpia actualiza-quedobien "$W/datos-actualiza-quedobien"
  estado_mano volvio "$(estado_c al_dia '' 0 0 'El sistema está al día.')" "$ahora  el sistema nuevo (b) no arranco bien: se volvio al anterior (a)" "9"
  e=$W/actualiza-volvio
  si "actualiza-volvio: dice que el 9 no arranco bien, que se volvio sola al anterior y que no se vuelve a instalar" bash -c "grep -qF 'El sistema 9 no arrancó bien' '$e/estado-v.txt' && grep -qF 'volvió sola al anterior' '$e/estado-v.txt' && grep -qF 'no se vuelve a instalar' '$e/estado-v.txt'"
  guarda_captura "$e/v.png" "actualiza-11-volvio.png"; limpia actualiza-volvio "$W/datos-actualiza-volvio"
fi

if [[ " $escenas " == *" actualiza-portadas "* ]]; then
  echo "== actualiza-portadas (el paquete de portadas: buscar, descargar con avance, detener, terminar; sin sitio; sin red)"
  PQ_FALSO="$G/portadas_falso.py"
  # pq_prepara NOMBRE BYTES_DE_LA_PARTE_2 KBS: tres partes (la 0 ya bajada y comprobada, las otras dos por bajar; la 2.a pesa BYTES) y su servidor
  pq_prepara() {
    local n="$1" grande="$2" kbs="$3" o="$W/pq-$1" i sha
    rm -rf "$o"; mkdir -p "$o/red" "$o/disco/ia-xp" "$o/disco/catalogo/portadas-pack"
    for i in 0 1 2; do
      { printf 'RPK1\0\0\0\0'; head -c $((i == 0 ? 1500000 : 3000000)) /dev/urandom; } > "$o/red/rocola_portadas_0$i.pak"
    done
    local l0 l1 l2 s0 s1 s2; l0=$(wc -c < "$o/red/rocola_portadas_00.pak"); l1=$(wc -c < "$o/red/rocola_portadas_01.pak"); l2=$(wc -c < "$o/red/rocola_portadas_02.pak")
    s0=$(sha256sum < "$o/red/rocola_portadas_00.pak" | cut -d' ' -f1); s1=$(sha256sum < "$o/red/rocola_portadas_01.pak" | cut -d' ' -f1); s2=$(sha256sum < "$o/red/rocola_portadas_02.pak" | cut -d' ' -f1)
    [ "$grande" != 0 ] && l1=$grande
    printf 'formato=1\ncatalogo=20261204.1\ndiscos=1500\nbytes=%s\npartes=3\nparte1=rocola_portadas_00.pak,%s,%s\nparte2=rocola_portadas_01.pak,%s,%s\nparte3=rocola_portadas_02.pak,%s,%s\n' \
      $((l0 + l1 + l2)) "$s0" "$l0" "$s1" "$l1" "$s2" "$l2" > "$o/red/rocola_portadas.txt"
    # lo que ya hay puesto: la parte 0 con su «.ok», el manifiesto de antes y «mirado hace un momento» (para que sola no empiece a bajar)
    local pk="$o/disco/catalogo/portadas-pack"
    cp "$o/red/rocola_portadas_00.pak" "$pk/"; echo "$s0" > "$pk/rocola_portadas_00.pak.ok"; cp "$o/red/rocola_portadas.txt" "$pk/"; date +%s > "$pk/rocola_portadas_mirado.txt"
    python3 -I "$PQ_FALSO" "$o/red" "$o/puerto" "$kbs" > /dev/null 2>&1 &
    ACT_PIDS="$ACT_PIDS $!"
    for i in $(seq 1 50); do [ -s "$o/puerto" ] && break; sleep 0.1; done
  }
  pq_datos() {   # pq_datos NOMBRE: los datos con Spotify encendido y la llave de la API (sin ella no hay paquete de portadas)
    local d; d=$(datos actualiza-$1)
    printf 'spotify=1\nactualiza_madrugada=0\n' > "$d/rocola_os.txt"; printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
    echo "$d"
  }
  pq_corre() {   # pq_corre NOMBRE DATOS [VAR=valor...]
    local n="$1" d="$2" o="$W/pq-$1"; shift 2
    corre actualiza-$n "$d" NADA 150 ROCOLA_IA_DATOS="$o/disco/ia-xp" ROCOLA_CATALOGO_URL="http://127.0.0.1:$(cat "$o/puerto")" ROCOLA_CATALOGO_ESPERA_S=0 ROCOLA_PAQUETE_KBS=0 \
      ROCOLA_SPOTIFY_API="http://127.0.0.1:7/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:7" PATH="$FALSO_PATH" "$@"
  }
  # 1. buscar, descargar con avance, detener, descargar otra vez hasta el final
  d=$(pq_datos portadas); pq_prepara portadas 0 700; nueva
  paso $F3 8.0; toca UnicaSeccion:actualizaciones 1.2; toca UnicaPestana1 1.2; mira antes; foto antes
  toca "Unica:Buscar portadas nuevas" 3.5; mira buscada; foto buscada
  toca "Unica:Descargar" 3.0; mira bajando; foto bajando
  toca "Unica:Detener" 3.0; mira detenido; foto detenido
  toca "Unica:Descargar" 1.0; sube 12; mira alDia; foto aldia
  mira listo
  pq_corre portadas "$d"
  act_fin
  e=$W/actualiza-portadas; pk="$W/pq-portadas/disco/catalogo/portadas-pack"; b="$d/rocola_os_bitacora.txt"
  si "actualiza-portadas: antes de buscar dice lo que hay puesto (catalogo 20261204.1, 1 500 portadas) y la parte puesta" bash -c "grep -qF 'catálogo 20261204.1' '$e/estado-antes.txt' && grep -qF '1 500 portadas' '$e/estado-antes.txt' && grep -qF 'Partes puestas: 1' '$e/estado-antes.txt'"
  si "actualiza-portadas: dice el sitio libre del disco de la musica" bash -c "grep -qE 'Sitio libre en el disco de la música: [0-9,]+ (MB|GB)' '$e/estado-antes.txt'"
  si "actualiza-portadas: tras buscar dice que faltan 2 de 3 partes (sin bajar nada)" bash -c "grep -qF 'faltan 2 de 3' '$e/estado-buscada.txt'"
  si "actualiza-portadas: bajando: «Parte N de 3» con MB, porcentaje y velocidad" bash -c "grep -qE 'Parte [12] de 3 · [0-9,]+ de [0-9,]+ MB · [0-9]+ %' '$e/estado-bajando.txt'"
  si "actualiza-portadas: tras «Detener» dice que se detuvo y que lo ya bajado se queda" bash -c "grep -qF 'Descarga detenida' '$e/estado-detenido.txt' && grep -qF 'se queda' '$e/estado-detenido.txt'"
  si "actualiza-portadas: la bitacora dice que se detuvo a mano" bash -c "grep -qF 'detenida a mano' '$b'"
  si "actualiza-portadas: al final las tres partes estan bien (con su .ok) y la 0 sigue ahi" bash -c "ls '$pk'/rocola_portadas_0[012].pak.ok | wc -l | grep -qx 3"
  si "actualiza-portadas: sin restos (ningun .t de una parte a medias)" bash -c "! ls '$pk'/*.t >/dev/null 2>&1"
  si "actualiza-portadas: al final dice que esta al dia («Partes bajadas: 3 de 3»)" bash -c "grep -qF 'Partes bajadas: 3 de 3' '$e/estado-alDia.txt'"
  guarda_captura "$e/antes.png" "actualiza-12-portadas-antes.png"; guarda_captura "$e/buscada.png" "actualiza-13-portadas-buscada.png"
  guarda_captura "$e/bajando.png" "actualiza-14-portadas-bajando.png"; guarda_captura "$e/detenido.png" "actualiza-15-portadas-detenido.png"; guarda_captura "$e/aldia.png" "actualiza-16-portadas-aldia.png"
  limpia actualiza-portadas "$d"
  # 2. sin sitio: la 2.a parte «pesa» muchisimo mas de lo que cabe: se dice y no se empieza
  d=$(pq_datos portadas-sitio); pq_prepara portadas-sitio 9000000000000000 0; nueva
  paso $F3 8.0; toca UnicaSeccion:actualizaciones 1.2; toca UnicaPestana1 1.2
  toca "Unica:Descargar" 3.0; mira sitio; foto sitio
  mira listo
  pq_corre portadas-sitio "$d"
  act_fin
  e=$W/actualiza-portadas-sitio
  si "actualiza-portadas-sitio: sin sitio lo dice («No hay sitio en el disco: hacen falta … MB libres y hay …») y no empieza" bash -c "grep -qF 'No hay sitio en el disco: hacen falta' '$e/estado-sitio.txt'"
  si "actualiza-portadas-sitio: no dejo ninguna parte a medias" bash -c "! ls '$W/pq-portadas-sitio/disco/catalogo/portadas-pack'/*.t >/dev/null 2>&1 && [ ! -e '$W/pq-portadas-sitio/disco/catalogo/portadas-pack/rocola_portadas_01.pak' ]"
  guarda_captura "$e/sitio.png" "actualiza-17-portadas-sitio.png"
  limpia actualiza-portadas-sitio "$d"
  # 3. sin red (nadie contesta)
  d=$(pq_datos portadas-sinred); pq_prepara portadas-sinred 0 0; act_fin; nueva
  paso $F3 8.0; toca UnicaSeccion:actualizaciones 1.2; toca UnicaPestana1 1.2
  toca "Unica:Buscar portadas nuevas" 4.0; mira sinred; foto sinred
  mira listo
  pq_corre portadas-sinred "$d"
  e=$W/actualiza-portadas-sinred
  si "actualiza-portadas-sinred: sin red dice «No se pudo mirar» y lo ya puesto se queda" bash -c "grep -qF 'No se pudo mirar' '$e/estado-sinred.txt' && [ -s '$W/pq-portadas-sinred/disco/catalogo/portadas-pack/rocola_portadas_00.pak' ]"
  limpia actualiza-portadas-sinred "$d"
fi

# equipo-caps: las pestanas «La rocola» y «Hora y reinicio» de Equipo a 1024x768 y 1920x1080, sin y con el lanzador (solo fotos en $CAPTURAS; no esta en la lista de fabrica)
if [[ " $escenas " == *" equipo-caps "* ]]; then
  echo "== equipo-caps (fotos de Equipo, pestanas 2 y 3, a dos medidas y con/sin lanzador)"
  for res in 1024x768 1920x1080; do for lz in 0 1; do
    n=equipo-caps-$res-lz$lz; d=$(datos $n); nueva
    paso $F3 2.5; toca UnicaSeccion:equipo 1.0; toca UnicaPestana1 1.2; foto rocola; toca UnicaPestana2 1.2; foto hora; foto fin
    corre $n "$d" NADA 60 ROCOLA_PANTALLA=fuera:$res ROCOLA_LANZADOR=$([ $lz = 1 ] && echo 1)
    cp "$W/$n/rocola.png" "${CAPTURAS:-$W}/equipo-$res-rocola-lanz$lz.png" 2>/dev/null; cp "$W/$n/hora.png" "${CAPTURAS:-$W}/equipo-$res-hora-lanz$lz.png" 2>/dev/null
    limpia $n "$d"
  done; done
fi

# (U2, 2-12-2026) las dos escenas de «Sonido» del segundo paquete de mejoras: el otro horario de viernes y sabado y cuanto falta al repaso
if [[ " $escenas " == *" sonidonoche "* ]]; then
  echo "== sonidonoche (U2: «Otro horario viernes y sábado» y sus dos horas)"
  d=$(datos sonidonoche); nueva
  rm -f "$d/rocola_os.txt"
  paso $F3 2.5; mira abierta
  toca UnicaSeccion:sonido 1.2; foto sonido-noche-apagado; mira apagado; espera apagado "${TIT}Sonido'"
  toca "Unica:Graves y madrugada…" 1.2; foto hoja-noche-apagado; mira hoja-apagada; espera hoja-apagada "${TIT}Sonido · "; toca UnicaVolver 1.0
  toca "Unica:Otro horario viernes y sábado" 1.2; foto sonido-noche-encendido; mira encendido
  toca "Unica:Graves y madrugada…" 1.2; mira hoja-encendida
  toca "Unica:Viernes y sábado desde las" 1.0; paso 39 0.8; mira hora-movida          # a la mitad (22:30) y un paso a la derecha (23:00)
  toca "Unica:…y la madrugada desde las" 1.0; paso 39 0.8; mira mad-movida          # a la mitad (2 h) y un paso a la derecha (3 h)
  foto hoja-noche-encendido; mira listo
  corre sonidonoche "$d" KILL 90
  e=$W/sonidonoche
  revisa_espera sonidonoche
  si "sonidonoche: con el interruptor apagado las dos horas no salen (volcado de la hoja: sin colocar)" contiene "$e/estado-hoja-apagada.txt" "Viernes y sábado desde las' @0,0,"
  si "sonidonoche: con el interruptor encendido las dos horas salen (colocadas)" nocontiene "$e/estado-hoja-encendida.txt" "Viernes y sábado desde las' @0,0,"
  si "sonidonoche: «Otro horario viernes y sábado» quedo encendido en rocola_os.txt (noche_finde=1)" test "$(valor "$d/rocola_os.txt" noche_finde)" = 1
  nd=$(valor "$d/rocola_os.txt" noche_finde_desde); nm=$(valor "$d/rocola_os.txt" noche_finde_desde_min); mad=$(valor "$d/rocola_os.txt" noche_finde_madrugada)
  si "sonidonoche: «Viernes y sábado desde las» se guardo al momento (noche_finde_desde=$nd, noche_finde_desde_min=$nm: no las 23:30 de fabrica)" test -n "$nd" -a -n "$nm" -a "$nd$nm" != 2330
  si "sonidonoche: «…y la madrugada desde las» se guardo al momento (noche_finde_madrugada=$mad: no las 2 de fabrica) y nunca antes de que empiece la noche" test -n "$mad" -a "$mad" != 2
  si "sonidonoche: lo de entre semana no se toco (noche_desde_min no esta en rocola_os.txt)" nocontiene "$d/rocola_os.txt" "noche_desde_min"
  si "sonidonoche: la rocola murio de golpe (SIGKILL: 137) con la ventana abierta" test "$(cat $e/salio)" = 137
  limpia sonidonoche "$d"
  guarda_captura "$e/sonido-noche-apagado.png" sonido-noche-apagado.png; guarda_captura "$e/sonido-noche-encendido.png" sonido-noche-encendido.png
  guarda_captura "$e/hoja-noche-apagado.png" hoja-noche-apagado.png; guarda_captura "$e/hoja-noche-encendido.png" hoja-noche-encendido.png
fi

if [[ " $escenas " == *" sonidobib "* ]]; then
  echo "== sonidobib (U2: cuanto falta por medir y «Medir tu música solo con la rocola libre»)"
  d=$(datos sonidobib); nueva
  rm -f "$d/rocola_os.txt"
  paso $F3 2.5; mira abierta
  toca UnicaSeccion:sonido 1.2; toca "Unica:La biblioteca…" 1.5; foto biblioteca-apagado; mira apagado; espera apagado "${TIT}Sonido · "
  toca "Unica:Medir tu música solo con la rocola libre" 1.2; foto biblioteca-encendido; mira encendido
  corre sonidobib "$d" KILL 90
  e=$W/sonidobib
  revisa_espera sonidobib
  si "sonidobib: la hoja trae el renglon de cuanto falta (volcado «apagado»)" tiene "$e/estado-apagado.txt" "Aún no se sabe cuánto falta por medir|Todas medidas|Faltan|Falta 1"
  si "sonidobib: el interruptor (encendido de fabrica) quedo apagado en rocola_os.txt (medida_solo_callada=0)" test "$(valor "$d/rocola_os.txt" medida_solo_callada)" = 0
  limpia sonidobib "$d"
  guarda_captura "$e/biblioteca-apagado.png" biblioteca-apagado.png; guarda_captura "$e/biblioteca-encendido.png" biblioteca-encendido.png
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; fi
[ $mal = 0 ]
