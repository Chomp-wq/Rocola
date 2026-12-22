#!/bin/bash
# LA 59, EL ROJO SOLO EN LA ATRACCION Y CON LA ESTRELLA GUIANDO (menu_rojo): la rocola entera fuera de pantalla con datos inventados; las teclas con
# ROCOLA_PULSA y lo que pasa con ROCOLA_ESTADO_EN (letra, buscador, atraccion y «uso=menu letras ... mision paso»).
#   bash prueba.sh PROGRAMA [escenas...]
#   DATOS0: la carpeta de partida (musica/ con las letras B D G L M S y rocola_teclas.txt, como en uso59); W: la de trabajo.
#   BASE: segundos que se suman a todos los tiempos (maquina cargada).
# escenas: atraccion atraccioncombo lento buscar combo regresa letra reja letracombo apagado
set -u
G=$(cd "$(dirname "$0")" && pwd); C=$G/../pantalla55/corre.sh
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-atraccion atraccioncombo lento buscar combo regresa letra reja letracombo apagado}"
export W=${W:-/tmp/rojo-prueba} DATOS0=${DATOS0:?DATOS0: la carpeta de partida}
mkdir -p "$W"; export SALIDA=$W/cap SALE=0
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
val() { tr -d '\r' < "$W/$1.txt" 2>/dev/null | sed -n "s/^$2=//p" | head -1; }
uso() { val "$1" uso | grep -o " *$2:[0-9]*" | head -1 | cut -d: -f2; }
es() { test "$2" = "$3" || { echo "      ($1: salio «$2», se esperaba «$3»)"; return 1; }; }
# corre NOMBRE PULSA SEGUNDOS "S:ESTADO ..." [CLAVES]   (con CAPTURAS="s:nombre,..." guarda fotos)
corre() {
  local n=$1 pulsa seg est="" x
  pulsa=$(python3 -c 'import sys; b=float(sys.argv[2]); print(",".join("%g:%s"%(float(x.split(":")[0])+b,x.split(":",1)[1]) for x in sys.argv[1].split(",")))' "$2" "${BASE:-0}")
  seg=$(($3 + ${BASE:-0}))
  for x in $4; do est="$est,$(awk -v t=${x%%:*} -v b=${BASE:-0} 'BEGIN{print t+b}'):$W/$n-${x#*:}.txt"; rm -f "$W/$n-${x#*:}.txt"; done
  bash "$C" "$prog" "$n" 1280x1024 "$pulsa" "" "$seg" "${5:-}" ROCOLA_ESTADO_EN="${est#,}" > /dev/null 2>&1
}
# la guia «Buscar» y cerrar el buscador: queda en el paso «Abre el buscador» (4), mision 2
A_BUSCAR="9:27+40,11:40,12:13,14:27~100"
# la guia «Aprender a moverme»: derecha (se movio) y arriba (otra pagina): queda en «Salta a otra letra» (9), mision 3
A_LETRA="9:27+40,11:40,11.6:40,12.5:13,14.5:39,17:38"
for e in $escenas; do
  echo "== $e"
  case "$e" in
  atraccion)
    corre atr "46:27~150,46.8:27~150,51:27~150" 56 "44:a 48:b 54:c"
    si "a los 44 s la atraccion esta puesta" es atraccion "$(val atr-a atraccion)" 1
    si "el ROJO que despierta abre el menu, y un segundo toque seguido no lo cierra" bash -c "[ '$(val atr-b atraccion)$(uso atr-b menu)' = 01 ]"
    si "otro ROJO, ya con calma: sale" es menu "$(uso atr-c menu)" 0 ;;
  atraccioncombo)
    corre atrc "46:27~600,46.2:38" 52 "44:a 50:b"
    si "desde la atraccion, ROJO + ARRIBA sigue abriendo el buscador, sin menu" bash -c "[ '$(val atrc-b atraccion)$(uso atrc-b menu)$(val atrc-b buscador | cut -c1)' = 001 ]" ;;
  lento)
    corre len "9:27~900" 14 "12:a"
    si "el ROJO apretado 0,9 s tambien abre el menu" es menu "$(uso len-a menu)" 1 ;;
  buscar)
    corre bus "$A_BUSCAR,18:27~150,21:13" 27 "16:a 20:b 24:c"
    si "guiando, con el buscador cerrado, toca «Abre el buscador» (mision 2, paso 4)" es paso "$(uso bus-a mision)/$(uso bus-a paso)" 2/4
    si "el ROJO solo abre el menu" es menu "$(uso bus-b menu)" 1
    si "VERDE: se abre el buscador y la estrella sigue con «Escribe el nombre» (paso 5)" bash -c "[ '$(val bus-c buscador | cut -c1)$(uso bus-c menu)$(uso bus-c mision)$(uso bus-c paso)' = 1025 ]" ;;
  combo)
    corre com "$A_BUSCAR,18:27+38" 25 "22:a"
    si "con la combinacion (ROJO + ARRIBA) la guia avanza igual, sin menu" bash -c "[ '$(val com-a buscador | cut -c1)$(uso com-a menu)$(uso com-a mision)$(uso com-a paso)' = 1025 ]" ;;
  regresa)
    corre reg "$A_BUSCAR,18:27~150,21:27~150,24:27~150" 30 "20:a 23:b 27:c"
    si "ROJO en el menu abierto desde la guia" es menu "$(uso reg-a menu)" 1
    si "otro ROJO: sale de verdad, la estrella se guarda" bash -c "[ '$(uso reg-b menu)$(uso reg-b ayuda)$(uso reg-b mision)' = 000 ]"
    si "y el ROJO siguiente abre el menu normal" es menu "$(uso reg-c menu)" 1 ;;
  reja)
    # la reja abierta con la estrella: moviendose cada 7 s no se despide (45 s)
    corre rej "$A_LETRA,21:27~150,24:13,30:39,37:39,44:39,51:39,58:39,65:39,72:37" 78 "26:a 75:b"
    si "a los 50 s de reja en uso, sigue abierta y la estrella guiando" bash -c "[ '$(uso rej-b letras)$(uso rej-b mision)$(uso rej-b ayuda)' = 131 ]" ;;
  letra)
    corre let "$A_LETRA,21:27~150,24:13,27:39,28.5:13" 36 "19:a 23:b 26:c 33:d"
    si "guiando «Aprender», toca «Salta a otra letra» (paso 9)" es paso "$(uso let-a mision)/$(uso let-a paso)" 3/9
    si "el ROJO solo abre el menu" es menu "$(uso let-b menu)" 1
    si "VERDE en «Ir a una letra» (ya marcada): la reja, con la estrella guiando" bash -c "[ '$(uso let-c letras)$(uso let-c mision)' = 13 ]"
    si "derecha y VERDE: otra letra y la guia sigue con «Entra en un disco» (paso 10)" bash -c "[ '$(val let-d letra)' != '$(val let-a letra)' ] && [ '$(uso let-d letras)$(uso let-d paso)' = 010 ]" ;;
  letracombo)
    corre letc "$A_LETRA,21:27+39" 29 "19:a 26:b"
    si "con la combinacion (ROJO + DERECHA) la guia avanza igual" bash -c "[ '$(val letc-b letra)' != '$(val letc-a letra)' ] && [ '$(uso letc-b menu)$(uso letc-b paso)' = 010 ]" ;;
  apagado)
    corre apa "$A_BUSCAR,18:27~150" 25 "16:a 22:b" 'menu_rojo=0\n'
    si "menu_rojo=0: el ROJO solo guiando no hace nada (como antes)" bash -c "[ '$(uso apa-a paso)$(uso apa-b menu)$(uso apa-b paso)$(val apa-b buscador | cut -c1)' = 4040 ]" ;;
  esac
done
echo "rojo-solo: $bien BIEN, $mal MAL"
[ $mal = 0 ]
