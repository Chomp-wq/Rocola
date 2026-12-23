#!/bin/bash
# LA PRUEBA DE LAS TECLAS (4-12-2026, encargo T de sistema-49: «las teclas desde la raiz»). rocola-xp de verdad, fuera de pantalla y con
# datos INVENTADOS, con APARATOS DE ENTRADA FINGIDOS (esta maquina no tiene /dev/uinput): ROCOLA_TECLAS=1 y ROCOLA_TECLAS_FALSAS=CARPETA
# hacen que el lector de teclas (Plataforma/TeclasLinux.cs) lea los FIFOs de esa carpeta como si fueran /dev/input/eventN, con su
# EVIOCGKEY, su nombre y su id fingidos (Plataforma/TeclasAparato.cs), y evdev.py (junto a este guion) los maneja: soltar perdido,
# SYN_DROPPED, la placa que se va y vuelve, el latido del nucleo, renglones del nucleo en el FIFO «kmsg». Lo que pasa DE VERDAD por el
# lector (Lee) y por la rocola se mira en lo que se ve o se guarda: los creditos y la cola (ROCOLA_ESTADO_EN), la traza de las teclas
# (ROCOLA_TRAZA_VENTANAS: «tecla 43 a ...», «tecla 28 rep a ...») y la bitacora de Rocola OS.
#   bash prueba.sh PROGRAMA [escenas...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   escenas (de fabrica todas): verdepulsa verde moneda monedarep monedero flecha pegadas rojo dropped placa bitacora soloswitch
#   monedero (la 55, SP): un monedero a ritmo de verdad con la rocola entera, como el A4 (TASKSET='taskset -c 0,1' de fabrica en esa escena: 2 nucleos; CARGA=N procesos que
#   ocupan esos nucleos, 2 de fabrica; MONEDERO_S los segundos de monedas, 60; SEMILLA, 55; en el A4 de verdad: TASKSET= y CARGA=0)
#   W: la carpeta de trabajo (/root/rocola-trabajo/obra49-T/teclas; se rehace); DATOS0 (/root/rocola-trabajo/port/ventanas/datos0: la musica y
#   rocola_teclas.txt de los datos de partida; se copia, nunca se toca)
# «verdepulsa» tambien vale con el programa de ANTES de este cambio (usa ROCOLA_PULSA, que el de antes entiende): ahi FALLA (el verde mantenido
# pide una cancion); el resto necesita los aparatos fingidos, que solo tiene el programa nuevo.
# Las teclas de los datos de partida: arriba 38, abajo 40, izquierda 37, derecha 39, poner (VERDE) 13, regresar (ROJO) 27, moneda 67, saltar 16;
# como teclas de Linux: moneda KEY_C 46, poner KEY_ENTER 28, regresar KEY_ESC 1, abajo KEY_DOWN 108. La traza las nombra en hexadecimal
# (43 = moneda, D = poner, 28 = abajo, 1B = regresar).
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
partes="${*:-verdepulsa verde moneda monedarep monedero flecha pegadas rojo dropped placa bitacora soloswitch}"
W=${W:-/root/rocola-trabajo/obra49-T/teclas}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
[ -s "$DATOS0/rocola_teclas.txt" ] || { echo "MAL   DATOS0 ($DATOS0) sin rocola_teclas.txt"; exit 1; }
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }

# corre NOMBRE GUION PULSA SEGUNDOS "S:ESTADO,..." : la rocola con una copia de DATOS0, los aparatos fingidos y el guion de evdev.py (si no es -),
# las teclas PULSA (ROCOLA_PULSA), y a los S segundos de arrancar escribe cada estado (est-N.txt); se corta a los SEGUNDOS.
corre() {
  local n="$1" guion="$2" pulsa="$3" seg="$4" est="$5"
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o"; cp -r "$DATOS0" "$o/datos"; mkdir -p "$o/dev"
  python3 "$G/evdev.py" "$o/dev" /dev/null   # (los FIFOs y sus archivos, antes de que arranque la rocola)
  local e="" x; IFS=',' read -ra L <<< "$est"; for x in "${L[@]}"; do [ -z "$x" ] && continue; e="$e,${x%%:*}:$o/est-${x#*:}.txt"; done; e="${e#,}"
  local pw=""
  if [ "$guion" != - ]; then printf '%s\n' "$guion" > "$o/guion.txt"; python3 "$G/evdev.py" "$o/dev" "$o/guion.txt" > "$o/evdev.txt" 2>&1 & pw=$!; fi
  ( cd "$o/datos" && exec ${TASKSET:-} env ROCOLA_OS=1 ROCOLA_DATOS="$o/datos" ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_TECLAS=1 ROCOLA_TECLAS_FALSAS="$o/dev" \
      ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_TRAZA_VENTANAS="$o/traza.txt" ROCOLA_ESTADO_EN="$e" \
      timeout "$seg" "${RX[@]}" > "$o/salida.txt" 2>&1 )
  [ -n "$pw" ] && { kill $pw 2>/dev/null; wait $pw 2>/dev/null; }
  return 0
}
val() { tr -d '\r' < "$1" 2>/dev/null | sed -n "s/^$2=//p" | head -1; }            # del estado de prueba
veces() { grep -cE "^[0-9]+	tecla $2 a " "$1" 2>/dev/null; }                          # pulsaciones de verdad (no repeticiones) de la tecla (hex)
reps() { grep -cE "^[0-9]+	tecla $2 rep a " "$1" 2>/dev/null; }                      # repeticiones de la tecla (hex)
bit() { cat "$1/datos/rocola_os_bitacora.txt" 2>/dev/null; }
entre() { python3 -c "import sys; v=float(sys.argv[1]); sys.exit(0 if float(sys.argv[2]) <= v <= float(sys.argv[3]) else 1)" "$1" "$2" "$3"; }
# la hora (ms) de la ultima y de la primera repeticion de la tecla (hex) en la traza
ultima_rep() { grep -E "^[0-9]+	tecla $2 rep a " "$1" | tail -1 | cut -f1; }
primera_rep() { grep -E "^[0-9]+	tecla $2 rep a " "$1" | head -1 | cut -f1; }
hora_de() { grep -E "$2" "$1" | head -1 | cut -f1; }

# ---------------------------------------------------------------- el verde mantenido (con ROCOLA_PULSA: vale tambien con el programa de antes)
if [[ " $partes " == *" verdepulsa "* ]]; then
  echo "== verdepulsa: dos monedas (8 creditos) y el VERDE mantenido 1,5 s sobre el primer disco de la pared (ROCOLA_PULSA)"
  corre verdepulsa - "7:67,7.4:67,9:13~1500" 20 "14:a"; o=$W/verdepulsa
  si "verdepulsa: las dos monedas dieron 8 creditos y el verde abrio el disco sin pedir nada: sigue en 8 (con la repeticion de antes: 7)" test "$(val $o/est-a.txt creditos)" = 8
  si "verdepulsa: ninguna cancion en la cola ni sonando (con la repeticion de antes: suena la primera)" bash -c "[ '$(val $o/est-a.txt cola)' = 0 ] && [ -z '$(val $o/est-a.txt suena)' ]"
  si "verdepulsa: el verde llego UNA vez a la rocola (con la repeticion de antes: unas 30)" test "$(( $(veces $o/traza.txt D) + $(reps $o/traza.txt D) ))" = 1
fi

# ---------------------------------------------------------------- aparatos fingidos: el verde, la flecha y el rojo mantenidos con el latido del nucleo
if [[ " $partes " == *" verde "* ]]; then
  echo "== verde: lo mismo con un aparato de verdad (el nucleo manda su latido mientras lo cree abajo)"
  corre verde "7 tap 46 50
7.4 tap 46 50
9 hold 28 1500" - 20 "14:a"; o=$W/verde
  si "verde: 8 creditos, cola vacia y nada sonando despues de mantener el verde 1,5 s (el disco se abrio, nada se pidio)" bash -c "[ '$(val $o/est-a.txt creditos)' = 8 ] && [ '$(val $o/est-a.txt cola)' = 0 ] && [ -z '$(val $o/est-a.txt suena)' ]"
  si "verde: el verde llego una vez y ninguna repeticion, con su soltar" bash -c "[ '$(veces $o/traza.txt D)' = 1 ] && [ '$(reps $o/traza.txt D)' = 0 ] && grep -qE '^[0-9]+	keyup D a ' $o/traza.txt"
  si "verde: las dos monedas, una vez cada una (43), sin repeticiones" bash -c "[ '$(veces $o/traza.txt 43)' = 2 ] && [ '$(reps $o/traza.txt 43)' = 0 ]"
fi

# ---------------------------------------------------------------- la moneda
if [[ " $partes " == *" moneda "* ]]; then
  echo "== moneda: un soltar perdido, la moneda siguiente y pulsos de 20 ms seguidos"
  # 7.0 una moneda normal (+4); 8.0 otra que se queda abajo y su soltar se pierde (+4); 8.1 la siguiente llega con la rocola creyendo la tecla
  # abajo: antes se tiraba como «repetida» (la primera no, la segunda si); ahora +4; 9.5 otra normal (+4); cinco pulsos de 20 ms (+20)
  corre moneda "7 tap 46 50
8 down 46
8.02 perdido 46
8.1 down 46
8.16 up 46
9.5 tap 46 50
10 tap 46 20
10.25 tap 46 20
10.5 tap 46 20
10.75 tap 46 20
11 tap 46 20" - 20 "15:a"; o=$W/moneda
  si "moneda: 9 pulsos de moneda, TODOS acreditan: 36 creditos (con un soltar perdido, antes la segunda se tiraba)" test "$(val $o/est-a.txt creditos)" = 36
  si "moneda: la traza ve las 9 monedas como pulsaciones nuevas y ninguna repetida" bash -c "[ '$(veces $o/traza.txt 43)' = 9 ] && [ '$(reps $o/traza.txt 43)' = 0 ]"
  si "moneda: la bitacora apunta «se perdio un soltar» de la moneda apretada otra vez" bash -c "bit() { cat $o/datos/rocola_os_bitacora.txt; }; bit | grep -q '\[teclas\] tecla 67 (Linux 46) apretada otra vez sin que se viera soltar'"
  si "moneda: la bitacora trae un renglon por pulso: 9 «ACREDITO +4»" test "$(bit $o | grep -c '\[teclas\] moneda: .*ACREDITO +4')" = 9
  si "moneda: los cinco pulsos de 20 ms dicen que duraron entre 15 y 30 ms (la hora del nucleo de cada evento)" bash -c "n=0; for d in \$(grep -o 'moneda: pulso de [0-9]* ms; ACREDITO' $o/datos/rocola_os_bitacora.txt | tail -5 | grep -o '[0-9]* ms' | cut -d' ' -f1); do [ \$d -ge 15 ] && [ \$d -le 30 ] && n=\$((n+1)); done; [ \$n = 5 ]"
fi

# ---------------------------------------------------------------- (14-12-2026, la 55, LAS MONEDAS) la moneda que llega como repeticion del nucleo
if [[ " $partes " == *" monedarep "* ]]; then
  echo "== monedarep: el nucleo no vio el soltar de una moneda y la siguiente le llega como repeticion (valor 2)"
  # 8 una moneda cuyo soltar la placa no manda (el estado sigue abajo: el nucleo la cree apretada); 11 la moneda siguiente: atkbd manda un
  # solo valor 2 (latido de 20 ms = un evento); 11.06 su soltar si llega. Antes: 4 creditos (la segunda se tomaba por latido); ahora 8
  corre monedarep "8 down 46
11 latido 46 20
11.06 up 46" - 15 "13:a"; o=$W/monedarep
  si "monedarep: las dos monedas acreditan: 8 creditos (antes la segunda se perdia)" test "$(val $o/est-a.txt creditos)" = 8
  si "monedarep: la traza ve las 2 monedas como pulsaciones nuevas y ninguna repetida" bash -c "[ '$(veces $o/traza.txt 43)' = 2 ] && [ '$(reps $o/traza.txt 43)' = 0 ]"
  si "monedarep: la bitacora dice que llego como repeticion del nucleo y trae un renglon por pulso (2 «ACREDITO +4»)" bash -c "b=\$(cat $o/datos/rocola_os_bitacora.txt); echo \"\$b\" | grep -q 'llego como repeticion del nucleo' && [ \$(echo \"\$b\" | grep -c '\[teclas\] moneda: .*ACREDITO +4') = 2 ]"
fi

# ---------------------------------------------------------------- (la 55, SP; paso 3 de las monedas) un monedero a ritmo de verdad, la rocola entera con 2 nucleos y carga
# Pulsos de moneda de 20 a 100 ms cada 150 a 400 ms (rachas de 3 a 6), flechas mantenidas con la repeticion del nucleo y toques del ROJO a la vez en la misma placa, y
# un teclado aparte; el reposo dibujandose (llvmpipe, fuera de pantalla) y CARGA procesos ocupando los mismos 2 nucleos. Cada pulso acredita exactamente una vez
# (creditos = 4 por moneda) y la bitacora apunta cada uno («moneda: pulso de N ms; ACREDITO +4»); ningun pulso queda «NO se acredito».
if [[ " $partes " == *" monedero "* ]]; then
  S=${MONEDERO_S:-60}; SEM=${SEMILLA:-55}; CARGA=${CARGA:-2}
  echo "== monedero: ${S} s de monedas a ritmo de monedero con flechas y rojo a la vez, ${TASKSET-taskset -c 0,1} y $CARGA procesos de carga"
  guion=$(python3 "$G/monedero.py" "$S" "$SEM" 2> "$W/monedero.cuenta"); nm=$(sed -n 's/^monedas=//p' "$W/monedero.cuenta")
  cargas=(); for i in $(seq 1 "$CARGA"); do ( exec ${TASKSET-taskset -c 0,1} nice -n 0 sh -c 'while :; do :; done' ) & cargas+=($!); done
  TASKSET=${TASKSET-taskset -c 0,1} corre monedero "$guion" - $((S + 22)) "$((S + 14)):a"; o=$W/monedero
  for p in "${cargas[@]:-}"; do [ -n "$p" ] && kill "$p" 2>/dev/null; done; wait 2>/dev/null
  b=$(bit $o)
  si "monedero: $nm pulsos de moneda, TODOS acreditan: $((nm * 4)) creditos (cada uno una vez)" test "$(val $o/est-a.txt creditos)" = "$((nm * 4))"
  si "monedero: la traza ve $nm monedas como pulsaciones nuevas y ninguna repetida" bash -c "[ '$(veces $o/traza.txt 43)' = '$nm' ] && [ '$(reps $o/traza.txt 43)' = 0 ]"
  si "monedero: la bitacora apunta cada pulso: $nm renglones «ACREDITO +4»" test "$(echo "$b" | grep -c '\[teclas\] moneda: .*ACREDITO +4')" = "$nm"
  noacr=$(echo "$b" | grep -c '\[teclas\] moneda: .*\(NO se acredito\|sin dato de creditos\)')
  raras=$(echo "$b" | grep -c '\[teclas\] \(tecla .*apretada otra vez\|.*SI se perdio un soltar\|.*SYN_DROPPED\|moneda .*llego como repeticion\)')
  corr=$(echo "$b" | grep -c 'soltar corregido'); atr=$(echo "$b" | grep -c 'era ATRASO de la lectura')
  si "monedero: ningun pulso «NO se acredito» ni «sin dato de creditos» ($noacr)" test "$noacr" = 0
  si "monedero: ningun soltar perdido de verdad, SYN_DROPPED ni moneda «como repeticion» ($raras renglones)" test "$raras" = 0
  si "monedero: todo «soltar corregido» ($corr) fue atraso de la lectura, con su soltar de verdad despues ($atr): ninguno quedo sin explicar" test "$corr" -le "$atr"
  si "monedero: ninguna moneda sumada por el respaldo (la rocola las sumo todas ella)" bash -c "! grep -q 'LA SUMO EL RESPALDO' $o/datos/rocola_os_bitacora.txt"
  # (las duraciones no se juzgan: con la maquina cargada es evdev.py, el «monedero», quien se atrasa y manda el apretar y el soltar casi juntos; lo que mide la rocola
  # es la hora que el nucleo le pone a cada evento. Se enseñan para mirarlas)
  dur=$(grep -o 'moneda: pulso de [0-9]* ms' $o/datos/rocola_os_bitacora.txt | grep -o '[0-9]* ms' | cut -d' ' -f1 | sort -n | awk '{a[NR]=$1} END {if (NR) print "minima " a[1] " ms, mediana " a[int((NR+1)/2)] " ms, maxima " a[NR] " ms"}')
  echo "      (duraciones que midio la rocola: $dur)"
  echo "      (pulsos: $nm; creditos: $(val $o/est-a.txt creditos); de la bitacora: $(echo "$b" | grep -c '\[teclas\] moneda:') renglones de moneda, $(echo "$b" | grep -c 'soltar corregido') soltar corregidos, $(echo "$b" | grep -c 'apretada otra vez') apretadas otra vez)"
fi

# ---------------------------------------------------------------- la flecha y el rojo mantenidos (con el latido del nucleo)
if [[ " $partes " == *" flecha "* ]]; then
  echo "== flecha: ABAJO mantenida 1,5 s en la pared"
  corre flecha "9 hold 108 1500" - 14 ""; o=$W/flecha
  r=$(reps $o/traza.txt 28)
  si "flecha: sigue repitiendo ($r repeticiones; entre 25 y 36 como en XP: a los 500 ms y unas 30 por segundo)" entre "$r" 25 36
  si "flecha: la primera repeticion llega unos 500 ms despues de la pulsacion (entre 450 y 600)" bash -c "$(declare -f hora_de primera_rep entre); a=\$(hora_de $o/traza.txt '	tecla 28 a '); b=\$(primera_rep $o/traza.txt 28); entre \$((b - a)) 450 600"
  si "flecha: llega un soltar al final" grep -qE '^[0-9]+	keyup 28 a ' "$o/traza.txt"
fi
# (23-12-2026) DOS PULSACIONES PEGADAS: cinco DERECHA que el nucleo vio cada 90 ms y que la rocola atiende todas juntas (la pantalla venia atrasada) dejan el foco donde lo dejan
# las mismas cinco despacio; antes el freno de 40 ms las contaba cuando se atendian y se quedaba con una. Y el rebote de un contacto (la misma cada 8 ms) sigue contando una
if [[ " $partes " == *" pegadas "* ]]; then
  echo "== pegadas: cinco flechas DERECHA despacio, las mismas pegadas, y el rebote de un contacto"
  donde() { echo "$(val $1 letra)/$(val $1 pagina)/$(val $1 disco)"; }
  corre pegadas-lento "9 tap 106 50
9.4 tap 106 50
9.8 tap 106 50
10.2 tap 106 50
10.6 tap 106 50" - 16 "8:a,13:b"; o=$W/pegadas-lento; ini=$(donde $o/est-a.txt); lento=$(donde $o/est-b.txt)
  corre pegadas-juntas "9 pegadas 106 5 90" - 14 "11.5:b"; juntas=$(donde $W/pegadas-juntas/est-b.txt)
  corre pegadas-una "9 tap 106 50" - 14 "11.5:b"; una=$(donde $W/pegadas-una/est-b.txt)
  corre pegadas-rebote "9 pegadas 106 5 8" - 14 "11.5:b"; rebote=$(donde $W/pegadas-rebote/est-b.txt)
  si "pegadas: cinco flechas atendidas juntas mueven lo mismo que despacio (letra/pagina/disco: $ini -> $juntas; despacio $lento; una sola $una)" bash -c "[ '$juntas' = '$lento' ] && [ '$lento' != '$una' ] && [ '$una' != '$ini' ]"
  si "pegadas: el rebote de un contacto (cinco en 32 ms) cuenta una sola vez ($rebote)" bash -c "[ '$rebote' = '$una' ] && [ '$una' != // ]"
fi
if [[ " $partes " == *" rojo "* ]]; then
  echo "== rojo: REGRESAR (ESC) mantenido 2,5 s"
  corre rojo "9 hold 1 2500" - 15 ""; o=$W/rojo
  r=$(reps $o/traza.txt 1B)
  si "rojo: sigue repitiendo ($r repeticiones; entre 55 y 72: la guia del rojo mantenido necesita verlo apretado, como hoy)" entre "$r" 55 72
  si "rojo: y el soltar llega" grep -qE '^[0-9]+	keyup 1B a ' "$o/traza.txt"
fi

# ---------------------------------------------------------------- (la 55, MEMORIA4) un aparato que solo tiene interruptores no se lee, y la moneda sigue
if [[ " $partes " == *" soloswitch "* ]]; then
  echo "== soloswitch: un aparato con solo EV_SW (toma de audio) junto a la placa y el teclado; una moneda"
  export EVDEV_SOLO_SW=1
  corre soloswitch "7 tap 46 50" - 14 "11:a"; o=$W/soloswitch
  unset EVDEV_SOLO_SW
  si "soloswitch: la moneda acredita (4 creditos): la placa y el teclado se siguen leyendo" test "$(val $o/est-a.txt creditos)" = 4
  si "soloswitch: la bitacora dice que la toma no se lee, y no dice que aparece" bash -c "b=\$(cat $o/datos/rocola_os_bitacora.txt); echo \"\$b\" | grep -q 'no se lee .*Toma de audio de prueba' && ! echo \"\$b\" | grep -q 'aparece .*Toma de audio de prueba'"
  si "soloswitch: la placa y el teclado si aparecen" bash -c "b=\$(cat $o/datos/rocola_os_bitacora.txt); echo \"\$b\" | grep -q 'aparece .*Placa de botones' && echo \"\$b\" | grep -q 'aparece .*Teclado de prueba'"
fi

# ---------------------------------------------------------------- SYN_DROPPED
if [[ " $partes " == *" dropped "* ]]; then
  echo "== dropped: SYN_DROPPED con una moneda apretada dentro de lo que se perdio"
  corre dropped "8 drop
8.01 dentro 46
8.03 fin
9 up 46" - 16 "12:a"; o=$W/dropped
  si "dropped: lo de dentro se tira y el estado releido entrega la moneda UNA vez: 4 creditos" test "$(val $o/est-a.txt creditos)" = 4
  si "dropped: se apunta el SYN_DROPPED con lo que arreglo (0 soltar y 1 apretar)" bash -c "cat $o/datos/rocola_os_bitacora.txt | grep -q '\[teclas\] .*SYN_DROPPED.*0 soltar y 1 apretar'"
fi

# ---------------------------------------------------------------- una placa que se va con una tecla abajo y vuelve
if [[ " $partes " == *" placa "* ]]; then
  echo "== placa: ABAJO apretada con latido, la placa se desconecta, vuelve y se mete una moneda"
  corre placa "8 down 108
8.25 latido 108 1000
9.4 quita
10.8 tap 46 50" - 16 "13:a"; o=$W/placa
  q=$(hora_de $o/traza.txt '	keyup 28 a ')
  si "placa: al irse la placa, su tecla abajo se suelta (un soltar)" test "$(grep -cE '^[0-9]+	keyup 28 a Form1' $o/traza.txt)" = 1
  si "placa: ya no hay repeticiones despues de que se fue (la ultima como mucho 100 ms despues del soltar)" bash -c "$(declare -f ultima_rep entre); u=\$(ultima_rep $o/traza.txt 28); [ -n \"\$u\" ] && [ \$u -le $q ] || [ \$((u - $q)) -le 100 ]"
  si "placa: repitio mientras duro el latido (entre 15 y 35 repeticiones)" entre "$(reps $o/traza.txt 28)" 15 35
  si "placa: la placa vuelve a aparecer y su moneda acredita (4 creditos)" test "$(val $o/est-a.txt creditos)" = 4
  si "placa: la bitacora dice que aparecio dos veces y que se fue una" bash -c "[ \$(grep -c '\[teclas\] aparece .*event0' $o/datos/rocola_os_bitacora.txt) = 2 ] && [ \$(grep -c '\[teclas\] se fue .*event0' $o/datos/rocola_os_bitacora.txt) = 1 ]"
fi

# ---------------------------------------------------------------- la bitacora: placas, nucleo
if [[ " $partes " == *" bitacora "* ]]; then
  echo "== bitacora: el nombre y el id de las placas y los renglones del nucleo"
  corre bitacora "8 kmsg usb 1-2: reset low-speed USB device number 4 using ohci-pci
8.1 kmsg EXT4-fs (sda1): mounted filesystem without journal
8.2 kmsg usb 1-2: input irq status -71
8.25 kmsg atkbd serio0: Spurious ACK on isa0060/serio0. Some program might be trying to access hardware directly.
8.3 tap 46 50" - 14 "12:a"; o=$W/bitacora
  si "bitacora: un renglon al arrancar con las placas (nombre e id, EVIOCGNAME y EVIOCGID)" bash -c "grep -q '\[teclas\] al arrancar: 2 aparato(s) de entrada: .*event0 «Placa de botones de prueba» (bus 0x0003 1a86:e026 v0110)' $o/datos/rocola_os_bitacora.txt"
  si "bitacora: cada placa que aparece, con su modelo y la repeticion del nucleo" bash -c "grep -q '\[teclas\] aparece .*event1 «Teclado de prueba» (bus 0x0003 046d:c31c v0110), repeticion del nucleo' $o/datos/rocola_os_bitacora.txt"
  si "bitacora: el renglon del nucleo sobre el reinicio del USB" bash -c "grep -q '\[teclas\] nucleo \[.*\]: usb 1-2: reset low-speed USB device number 4' $o/datos/rocola_os_bitacora.txt"
  si "bitacora: «input irq status -71» del nucleo" bash -c "grep -q '\[teclas\] nucleo \[.*\]: usb 1-2: input irq status -71' $o/datos/rocola_os_bitacora.txt"
  si "bitacora: (la 55) la queja del PS/2 (atkbd) del nucleo" bash -c "grep -q '\[teclas\] nucleo \[.*\]: atkbd serio0: Spurious ACK' $o/datos/rocola_os_bitacora.txt"
  si "bitacora: lo que no es de USB, HID ni input (EXT4) no entra" bash -c "! grep -q 'EXT4' $o/datos/rocola_os_bitacora.txt"
  si "bitacora: el pulso de moneda con su duracion y que acredito" bash -c "grep -q '\[teclas\] moneda: pulso de [0-9]* ms\( (el soltar no llego[^)]*)\)\?; ACREDITO +4' $o/datos/rocola_os_bitacora.txt"
  si "bitacora: los botones normales no se apuntan uno por uno (ni una linea de la tecla del verde ni de las flechas)" bash -c "! grep -qiE '\[teclas\] .*(poner|verde|flecha)' $o/datos/rocola_os_bitacora.txt"
fi

echo
[ "$mal" = 0 ] && echo "TODO BIEN ($bien comprobaciones)" || echo "$mal MAL de $((bien + mal))"
[ "$mal" = 0 ]
