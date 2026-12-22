#!/bin/bash
# LA 59, COMO SE USA LA ROCOLA CON LOS BOTONES (menu_rojo, avisos_arriba, uso_59): la rocola entera fuera de pantalla con datos inventados,
# las teclas con ROCOLA_PULSA y lo que pasa con ROCOLA_ESTADO_EN (creditos, letra, pagina, disco, buscador y «uso=...»).
#   bash prueba.sh PROGRAMA [escenas...]
#   (DATOS0: hacen falta muchos discos de la G; sirven los datos de las fotos)
#   REF: la rocola de antes compilada (la carpeta con rocola-xp.dll); DATOS0: musica/ (letras B D G L M S, mas de una pagina en la G) y
#   rocola_teclas.txt; W: la carpeta de trabajo. Usa ../pantalla55/corre.sh (cielo, fiestas, clima, vidrio y aurora apagados).
# «combos» y «apagado» comparan con REF; las demas solo miran el programa nuevo.
# BASE: segundos que se suman a todos los tiempos (con la maquina cargada la rocola tarda mas en estar lista); 0 de fabrica.
set -u
G=$(cd "$(dirname "$0")" && pwd); C=$G/../pantalla55/corre.sh
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-toque rebote mantener moneda cierres letras buscador pagina ayuda teclado disco pared combos apagado}"
export W=${W:-/tmp/uso59-prueba} DATOS0=${DATOS0:?DATOS0: la carpeta de partida (musica/ y rocola_teclas.txt)}
REF=${REF:-}; mkdir -p "$W"; export SALIDA=$W/cap SALE=0
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
val() { tr -d '\r' < "$W/$1.txt" 2>/dev/null | sed -n "s/^$2=//p" | head -1; }
uso() { val "$1" uso | grep -o "$2:[0-9]*" | cut -d: -f2; }
es() { test "$2" = "$3" || { echo "      ($1: salio «$2», se esperaba «$3»)"; return 1; }; }
lineas() { tr -d '\r' < "$W/$1.txt" 2>/dev/null | grep -E '^(creditos|cola|letra|pagina|disco|buscador|atraccion)='; }
# corre NOMBRE PULSA SEGUNDOS "S:ESTADO ..." [CLAVES] [PROGRAMA]
corre() {
  local n=$1 pulsa seg est="" x
  pulsa=$(python3 -c 'import sys; b=float(sys.argv[2]); print(",".join("%g:%s"%(float(x.split(":")[0])+b,x.split(":",1)[1]) for x in sys.argv[1].split(",")))' "$2" "${BASE:-0}")
  seg=$(($3 + ${BASE:-0}))
  for x in $4; do est="$est,$(awk -v t=${x%%:*} -v b=${BASE:-0} 'BEGIN{print t+b}'):$W/$n-${x#*:}.txt"; rm -f "$W/$n-${x#*:}.txt"; done
  bash "$C" "${6:-$prog}" "$n" 1280x1024 "$pulsa" "" "$seg" "${5:-}" ROCOLA_ESTADO_EN="${est#,}" > /dev/null 2>&1
}
K0='menu_rojo=0\navisos_arriba=0\nuso_59=0\n'

for e in $escenas; do
  echo "== $e"
  case "$e" in
  toque)
    corre toque "9:27~150,12:27~100" 16 "11:a 14:b"
    si "un toque de ROJO en los discos abre el menu" es menu "$(uso toque-a menu)" 1
    si "otro toque lo cierra" es menu "$(uso toque-b menu)" 0 ;;
  rebote)
    corre rebote "9:27~10,9.05:27~10" 14 "12:a"
    si "dos pulsos pegados (rebote): el menu queda abierto" es menu "$(uso rebote-a menu)" 1 ;;
  mantener)
    corre mantener "9:27~1500" 15 "9.8:a 12.5:b"
    si "ROJO mantenido: ni mientras ni al soltar se abre el menu" bash -c "[ '$(uso mantener-a menu)$(uso mantener-b menu)' = 00 ]"
    corre conflecha "9:39~700,9.2:27~150" 14 "12:a"
    si "ROJO tocado con una flecha abajo: no abre el menu" es menu "$(uso conflecha-a menu)" 0 ;;
  moneda)
    corre moneda "9:27~150,11:67,11.5:67" 16 "14:a"
    si "moneda con el menu abierto: se acreditan las dos (8)" es creditos "$(val moneda-a creditos)" 8
    si "y el menu sigue" es menu "$(uso moneda-a menu)" 1 ;;
  cierres)
    corre cierres "9:27~150" 62 "50:a 60:b"
    si "el menu sigue a los 41 s" es menu "$(uso cierres-a menu)" 1
    si "y se quita solo (45 s)" es menu "$(uso cierres-b menu)" 0 ;;
  letras)
    # menu, abajo, VERDE: la reja; moneda dentro; derecha (de B a D) y VERDE
    corre letras "9:27~150,10.5:40,11.5:13,13:67,14.5:39,16:13" 22 "12.5:a 15.5:b 19:c"
    si "«Ir a una letra» abre la reja" es letras "$(uso letras-a letras)" 1
    si "moneda con la reja abierta: acredita y la reja sigue" bash -c "[ '$(val letras-b creditos)$(uso letras-b letras)' = 41 ]"
    si "derecha y VERDE: la pared queda en la D y la reja se cierra" bash -c "[ '$(val letras-c letra)$(uso letras-c letras)$(val letras-c abierto)' = D0 ] && [ '$(uso letras-c abierto)' = 0 ]"
    si "no se pidio nada ni se cobro" bash -c "[ '$(val letras-c creditos)' = 4 ] && [ '$(val letras-c cola)' = 0 ]"
    corre letrasrojo "9:27~150,10.5:40,11.5:13,13:39,14:27~100" 20 "16:a"
    si "ROJO en la reja: regresa sin cambiar de letra ni abrir el menu" bash -c "[ '$(val letrasrojo-a letra)$(uso letrasrojo-a letras)$(uso letrasrojo-a menu)' = B00 ]"
    corre letrassola "9:27~150,10.5:40,11.5:13" 66 "52:a 62:b"
    si "la reja sigue a los 40 s y se quita sola a los 45" bash -c "[ '$(uso letrassola-a letras)$(uso letrassola-b letras)' = 10 ]" ;;
  buscador)
    corre buscar "9:27+38,11:27~100" 16 "10:a 13:b"
    si "ROJO con el buscador vacio lo cierra" bash -c "[ '$(val buscar-a buscador | cut -c1)$(val buscar-b buscador | cut -c1)' = 10 ]"
    corre borrar "9:27+38,10:76,11:27~100,11.3:27~100,13:27~100" 18 "12:a 15:b"
    si "con letra escrita ROJO borra, y otro toque pegado no cierra" bash -c "[ \"$(val borrar-a buscador)\" = '1 escrito=' ]"
    si "un toque despues si lo cierra" bash -c "[ \"$(val borrar-b buscador | cut -c1)\" = 0 ]"
    corre manteniendo "9:27+38,10:76,10.3:85,11.5:27~2000" 18 "15:a"
    si "mantener ROJO borra todo y no cierra el buscador" bash -c "[ \"$(val manteniendo-a buscador)\" = '1 escrito=' ]" ;;
  pagina)
    # a la G (ROJO+derecha dos veces) y con la derecha hasta pasar de pagina; la izquierda regresa a la ultima de antes
    ir="9:27+39,9.6:27+39"
    corre mant "$ir,11:39~6000" 22 "10.5:a 19:b"
    ult=$(val mant-b disco)
    si "derecha mantenida: se para en el ultimo disco de la pagina 0 (disco $ult)" bash -c "[ '$(val mant-b pagina)' = 0 ] && [ '$ult' -gt 3 ]"
    d="$ir,11:39~6000,19:39"; corre pasa "$d,21:37" 28 "20:a 24:b"
    si "un toque mas a la derecha: pagina 1, primer disco" bash -c "[ '$(val pasa-a pagina)' = 1 ] && [ '$(val pasa-a disco)' = $((ult + 1)) ]"
    si "izquierda en el primero: pagina 0, ultimo disco" bash -c "[ '$(val pasa-b pagina)' = 0 ] && [ '$(val pasa-b disco)' = $ult ]"
    corre pasa0 "$d" 24 "20:a" "uso_59=0\n"
    si "con uso_59=0 la derecha da la vuelta en la misma pagina" bash -c "[ '$(val pasa0-a pagina)' = 0 ] && [ '$(val pasa0-a disco)' = 0 ]" ;;
  ayuda)
    corre ayuda "9:27+40,11:40,12:13" 20 "15:a"
    si "en la ayuda, «Buscar una canción por su nombre» abre el buscador y la estrella sigue guiando" bash -c "[ '$(val ayuda-a buscador | cut -c1)$(uso ayuda-a mision)' = 12 ]"
    corre menubuscar "9:27~150,10.5:13" 16 "13:a"
    si "menu -> «Buscar»: el buscador abierto, sin estrella" bash -c "[ '$(val menubuscar-a buscador | cut -c1)$(uso menubuscar-a menu)$(uso menubuscar-a ayuda)' = 100 ]"
    corre menuaprender "9:27~150,10.5:40,11:40,12:13" 17 "15:a"
    si "menu -> «Aprender a moverme»: la guia de siempre" bash -c "[ '$(uso menuaprender-a mision)' = 3 ] && [ '$(uso menuaprender-a menu)' = 0 ]" ;;
  teclado)
    # desde donde abre, a la izquierda 10 veces: con la vuelta se pasa de la primera tecla a la ultima; con 0 se queda en la primera
    d="9:27+38"; t=10; for i in $(seq 1 3); do d="$d,$t:37"; t=$(awk -v t=$t 'BEGIN{printf "%.1f",t+.4}'); done
    corre vuelta "$d,15:13" 20 "17:a"
    corre vuelta0 "$d,15:13" 20 "17:a" "uso_59=0\n"
    echo "      (con la clave: «$(val vuelta-a buscador)»; con 0: «$(val vuelta0-a buscador)»)"
    si "en el teclado la izquierda da la vuelta (con 0 se para en la primera)" bash -c "[ \"$(val vuelta-a buscador)\" != \"$(val vuelta0-a buscador)\" ]" ;;
  disco)
    corre disco "9:67,10:13" 96 "50:a 90:b"
    si "con creditos el disco sigue abierto a los 40 s" es abierto "$(uso disco-a abierto)" 1
    si "y se cierra despues (75 s)" es abierto "$(uso disco-b abierto)" 0
    si "sin cobrar nada" es creditos "$(val disco-b creditos)" 4
    corre disco0 "9:67,10:13" 52 "48:a" "uso_59=0\n"
    si "con uso_59=0, a los 30 s como antes" es abierto "$(uso disco0-a abierto)" 0 ;;
  pared)
    corre pared "9:27+39,9.6:27+39,10.5:39" 84 "60:a 80:b"
    si "a los 50 s de dejarla sigue en la G" es letra "$(val pared-a letra)" G
    si "a los 70 s, sin creditos, vuelve a la primera letra (no hay ★), disco 0" bash -c "[ '$(val pared-b letra)$(val pared-b pagina)$(val pared-b disco)' = B00 ]"
    corre paredc "9:67,9.5:27+39,10:27+39" 84 "80:a"
    si "con creditos no se mueve" es letra "$(val paredc-a letra)" G ;;
  combos)
    [ -n "$REF" ] || { echo "      (sin REF: se salta)"; continue; }
    d="9:27+39,11:27+39,13:27+37,15:27+38,17:27+38,19:27+40,21:27~100,24:39,25:40,26:38,27:37,28:13,30:27"
    est="10:e1 12:e2 14:e3 16:e4 18:e5 20:e6 23:e7 24.6:e8 25.6:e9 26.6:e10 27.6:e11 29.5:e12 31.5:e13"
    corre c-ref "$d" 34 "$est" "" "$REF"; corre c-si "$d" 34 "$est"; corre c-no "$d" 34 "$est" "$K0"
    for k in e1 e2 e3 e4 e5 e6 e7 e8 e9 e10 e11 e12 e13; do
      r=$(lineas c-ref-$k); a=$(lineas c-si-$k); b=$(lineas c-no-$k)
      # e8 a e10 siguen a flechas solas, que con uso_59 pasan de pagina a proposito: ahi solo se compara con la clave en 0
      case $k in e8|e9|e10) a=$r ;; esac
      si "combinaciones $k: igual que antes con las claves en 1 y en 0 ($(echo "$r" | tr '\n' ' ' | cut -c1-90))" bash -c '[ -n "$1" ] && [ "$1" = "$2" ] && [ "$1" = "$3" ]' _ "$r" "$a" "$b"
      [ "$r" = "$a" ] || diff <(echo "$r") <(echo "$a")
    done
    si "en toda la corrida el menu no se abrio" bash -c "! grep -q 'ROJO solo' $W/c-si/datos/rocola_os_bitacora.txt" ;;
  apagado)
    [ -n "$REF" ] || { echo "      (sin REF: se salta)"; continue; }
    # claves en 0: el toque de ROJO, monedas, disco, pedir, repetir y el buscador: lo mismo que antes
    d="9:27~150,11:67,13:13,15:13,17:13,19:27,21:27+38,23:27~100,25:27~100"
    est="10:e1 12:e2 14:e3 16:e4 18:e5 20:e6 22:e7 24:e8 26:e9"
    corre a-ref "$d" 29 "$est" "" "$REF"; corre a-no "$d" 29 "$est" "$K0"
    for k in e1 e2 e3 e4 e5 e6 e7 e8 e9; do
      r=$(lineas a-ref-$k); b=$(lineas a-no-$k)
      si "claves en 0, $k: igual que antes ($(echo "$r" | tr '\n' ' ' | cut -c1-90))" bash -c '[ -n "$1" ] && [ "$1" = "$2" ]' _ "$r" "$b"
      [ "$r" = "$b" ] || diff <(echo "$r") <(echo "$b")
    done
    si "claves en 0: nada de uso_botones en la bitacora" bash -c "! grep -q '\[uso_botones\]' $W/a-no/datos/rocola_os_bitacora.txt" ;;
  esac
done
echo "uso59: $bien BIEN, $mal MAL"
[ $mal = 0 ]
