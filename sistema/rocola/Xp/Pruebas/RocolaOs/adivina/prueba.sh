#!/bin/bash
# LA 59, «NO ME ACUERDO QUIEN CANTA»: la rocola entera fuera de pantalla con una biblioteca inventada (biblioteca.py: una carpeta por artista de la
# tabla de prueba, con canciones inventadas); las teclas con ROCOLA_PULSA y lo que pasa con ROCOLA_ESTADO_EN («adivina=... sel: preguntas:»).
#   bash prueba.sh PROGRAMA [escenas...]
#   DATOS0: una carpeta con musica/ (algun mp3 y cover.jpg) y rocola_teclas.txt; W: la de trabajo; REF: el programa de antes (escena «apagado»);
#   BASE: segundos que se suman a todos los tiempos (maquina cargada). ESCALA: cuantas veces mas separadas las teclas (maquina muy cargada: las
#   pantallas se arman en un hilo de nice 19 y lo que se aprieta mientras tanto no cuenta); la escena «quieta» no se estira.
# escenas: completa regresa atras ninguno quieta moneda memoria clasica sinmusica apagado
set -u
G=$(cd "$(dirname "$0")" && pwd); C=$G/../pantalla55/corre.sh
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-completa regresa atras ninguno quieta moneda memoria clasica sinmusica apagado}"
export W=${W:-/tmp/adivina-prueba}
BASE0=${DATOS0:?DATOS0: la carpeta de partida}
mkdir -p "$W"; export SALIDA=$W/cap SALE=0
python3 "$G/biblioteca.py" "$G/../../../RocolaOs/Recursos/adivina.tsv" "$BASE0" "$W/datos0" > /dev/null || exit 1
export DATOS0=$W/datos0
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
es() { test "$2" = "$3" || { echo "      ($1: salio «$2», se esperaba «$3»)"; return 1; }; }
linea() { tr -d '\r' < "$W/$1.txt" 2>/dev/null | grep -a "$2" | head -1; }
campo() { linea "$1" "$2" | grep -a -o "$3=[^ ]*" | head -1 | cut -d= -f2; }
adv() { linea "$1" '^t=' | grep -o 'adivina=[^ ]*' | cut -d= -f2; }
de() { linea "$1" '^t=' | grep -o " $2:[0-9]*" | head -1 | cut -d: -f2; }   # sel, preguntas, opciones, ronda, menu, ayuda...
cred() { linea "$1" '^t=' | grep -o 'creditos=[0-9]*' | cut -d= -f2; }
# (la linea de estado de la rocola y las dos de la partida van seguidas: se juntan en una)
junta() { for f in "$W/$1"-*.txt; do [ -f "$f" ] && { grep -a -v '^ocho=' "$f" | tr -d '\r' | tr '\n' ' '; echo; grep -a "^ocho=" "$f"; true; } > "$f.j" && mv "$f.j" "$f"; done; }
# corre NOMBRE PULSA SEGUNDOS "S:ESTADO ..." [CLAVES]
corre() {
  local n=$1 pulsa seg est="" x
  local e=${ESCALA:-1}; [ "$n" = qui ] && e=1
  pulsa=$(python3 -c 'import sys; b,e=float(sys.argv[2]),float(sys.argv[3])
def t(v): v=float(v); return (v if v<=7 else 7+(v-7)*e)+b
print(",".join("%g:%s"%(t(x.split(":")[0]),x.split(":",1)[1]) for x in sys.argv[1].split(",")))' "$2" "${BASE:-0}" "$e")
  seg=$(python3 -c "print(int(7+($3-7)*$e)+1+${BASE:-0})")
  for x in $4; do est="$est,$(awk -v t=${x%%:*} -v b=${BASE:-0} -v e=$e 'BEGIN{print (t<=7?t:7+(t-7)*e)+b}'):$W/$n-${x#*:}.txt"; rm -f "$W/$n-${x#*:}.txt"; done
  bash "$C" "$prog" "$n" 1280x1024 "$pulsa" "" "$seg" "${5:-}" ROCOLA_ESTADO_EN="${est#,}" > /dev/null 2>&1
  junta "$n"
}
# moneda, ROJO (el menu), tres abajo y VERDE: la partida
ABRE="7:67,9:27~150,10:40,10.4:40,10.8:40,11.2:13"
# cuantas respuestas (la primera cada vez) hacen falta para las 8 portadas, y cuantas ternas «abajo, abajo, VERDE» para rendirse, cambia con la
# tabla: se SONDEA primero. K = respuestas, D = lo que se corren los tiempos (segundos), N = ternas.
sonda() {
  local p="$ABRE" e="" i t
  for i in 1 2 3 4 5 6 7 8 9 10; do t=$(python3 -c "print(13.5+2.5*($i-1))"); p="$p,$t:13"; e="$e $(python3 -c "print($t+2)"):s$i"; done
  corre son "$p" 42 "$e"
  for i in 1 2 3 4 5 6 7 8 9 10; do [ "$(adv son-s$i)" = Ocho ] && break; done
  K=$i; D=$(python3 -c "print(2.5*($K-3))"); OCHO="$ABRE"
  for i in $(seq 1 $K); do OCHO="$OCHO,$(python3 -c "print(13.5+2.5*($i-1))"):13"; done
  p="$OCHO"; e=""
  for i in 1 2 3 4 5 6 7 8 9 10 11 12; do t=$(mas $((19 + 3 * i))); p="$p,$t:40,$(python3 -c "print($t+.4)"):40,$(python3 -c "print($t+.8)"):13"; e="$e $(python3 -c "print($t+2.5)"):n$i"; done
  corre son "$p" $(mas 62 | cut -d. -f1) "$e"
  for i in 1 2 3 4 5 6 7 8 9 10 11 12; do [ "$(adv son-n$i)" = Rendida ] && break; done
  N=$i
  echo "   (sonda: $K respuestas hasta las 8 portadas y $N ternas hasta rendirse)"
}
mas() { python3 -c "print(round($1 + ${D:-0}, 1))"; }
D=0; case " $escenas " in *" completa "*|*" ninguno "*|*" memoria "*) sonda ;; esac
for e in $escenas; do
  echo "== $e"
  case "$e" in
  completa)
    corre com "$OCHO,$(mas 23):13,$(mas 28):27~150,$(mas 31):13,$(mas 35):13" $(mas 40 | cut -d. -f1) "10:menu 12.5:q1 $(mas 21.5):ocho $(mas 26.5):disco $(mas 30):vuelta $(mas 34):otra $(mas 39):fin"
    si "el menu del ROJO con la cuarta opcion" es opciones "$(de com-menu menu)" 1
    si "VERDE en «No me acuerdo»: la primera pregunta, 3 respuestas y «No se»" es q "$(adv com-q1)/$(de com-q1 opciones)" Pregunta/4
    si "tras las respuestas: las 8 portadas" es ocho "$(adv com-ocho)/$(grep -c '^ocho=' $W/com-ocho.txt)" Ocho/8
    si "VERDE en una: se abre su disco y la estrella se guarda" es disco "$(adv com-disco)/$(campo com-disco '^t=' abierto)$(linea com-disco '^t=' | grep -o 'abierto:1')" "0/abierto:1"
    si "abrirlo no cobra" es creditos "$(cred com-disco)" 4
    si "REGRESAR: otra vez las 8" es vuelta "$(adv com-vuelta)" Ocho
    si "se elige otra vez y se pone la cancion: 1 credito y solo 1" es creditos "$(cred com-fin)" 3
    si "y aprende (rocola_adivina.txt)" grep -q '^[a-z].*|1|2026' "$W/com/datos/rocola_adivina.txt" ;;
  regresa)
    corre reg "$ABRE,14:27~150,17:27~150" 22 "13:q1 16:menu 20:fin"
    si "ROJO en la primera pregunta: de vuelta al menu, en su opcion" es menu "$(adv reg-menu)/$(linea reg-menu '^t=' | grep -o 'menu:1' | head -1)/$(de reg-menu sel)" 0/menu:1/3
    si "otro ROJO: se guarda la estrella" es fin "$(adv reg-fin)$(linea reg-fin '^t=' | grep -o 'ayuda:1')" 0 ;;
  atras)
    corre atr "$ABRE,13.5:40,14:13,16.5:13,19:27~150,22:27~150" 27 "18:dos 21:una 25:cero"
    si "dos respuestas" es preguntas "$(de atr-dos preguntas)" 2
    si "ROJO: una pregunta atras, con lo que se habia elegido" es atras "$(adv atr-una)/$(de atr-una preguntas)/$(de atr-una sel)" Pregunta/1/0
    si "otro ROJO: la primera, con «Una mujer» marcada" es atras "$(de atr-cero preguntas)/$(de atr-cero sel)" 0/1 ;;
  ninguno)
    # cada terna «abajo, abajo, VERDE» es «Ninguno» en las 8 portadas, o contesta si sale otra pregunta; la sonda dijo cuantas hasta rendirse
    P="$OCHO"; for i in $(seq 1 $N); do t=$(mas $((19 + 3 * i))); P="$P,$t:40,$(python3 -c "print($t+.4)"):40,$(python3 -c "print($t+.8)"):13"; done
    F=$(mas $((19 + 3 * N + 4)))
    corre nin "$P,$(python3 -c "print($F+1.5)"):13" $(python3 -c "print(int($F+8))") "$(mas 24.5):r1 $F:rendida $(python3 -c "print($F+4.5)"):busca"
    si "«Ninguno»: se pasa a la segunda ronda" es ronda "$(de nin-r1 ronda)" 1
    si "tres veces «Ninguno»: me ganaste" es rendida "$(adv nin-rendida)/$(de nin-rendida ronda)/$(de nin-rendida opciones)" Rendida/3/2
    si "«Buscarlo por su nombre» abre el buscador, sin cobrar" es busca "$(campo nin-busca '^t=' buscador | cut -c1)/$(cred nin-busca)" 1/4
    corre otra "$P,$(python3 -c "print($F+1)"):40,$(python3 -c "print($F+1.5)"):13" $(python3 -c "print(int($F+8))") "$(python3 -c "print($F+4.5)"):fin"
    si "«Empezar otra vez»: la primera pregunta" es otra "$(adv otra-fin)/$(de otra-fin preguntas)/$(de otra-fin ronda)" Pregunta/0/0 ;;
  quieta)
    corre qui "$ABRE" 64 "40:antes 61:despues"
    si "a los 29 s sin tocar sigue abierta" es antes "$(adv qui-antes)" Pregunta
    si "a los 45 s se cierra sola y todo como antes" es despues "$(adv qui-despues)$(linea qui-despues '^t=' | grep -o 'ayuda:1')/$(cred qui-despues)" 0/4 ;;
  moneda)
    corre mon "$ABRE,13.5:13,15:67,17:16" 24 "14.5:antes 16:moneda 19:salta"
    si "una moneda a media partida se cuenta" es creditos "$(cred mon-moneda)" $(( $(cred mon-antes) + 4 ))
    si "y la partida sigue igual" es igual "$(adv mon-moneda)/$(de mon-moneda preguntas)" Pregunta/1
    # (saltar sin nada sonando ni en cola BORRA los creditos: lo de siempre, para cerrar el negocio; con la partida igual)
    si "el boton de saltar hace lo de siempre y la partida sigue" es salta "$(adv mon-salta)/$(de mon-salta preguntas)/$(cred mon-salta)" "Pregunta/1/0" ;;
  memoria)
    # ida y vuelta un minuto (VERDE en las 8: se abre el disco; ROJO: las 8 otra vez), con las variables de glibc del lanzador: no debe crecer
    export MALLOC_ARENA_MAX=2 MALLOC_MMAP_THRESHOLD_=262144 MALLOC_TRIM_THRESHOLD_=1048576
    P="$OCHO"; for i in $(seq 0 13); do P="$P,$(mas $((22 + 5 * i))):13,$(mas $((24 + 5 * i))):27~150"; done
    : > "$W/mem.rss"
    ( t0=$(date +%s); while true; do sleep 2
        for p in $(pgrep -f 'rocola-xp'); do
          grep -qz "^ROCOLA_DATOS=$W/mem/datos$" /proc/$p/environ 2>/dev/null || continue
          [ "$(cat /proc/$p/comm)" = timeout ] && continue
          r=$(awk '/^VmRSS/{print int($2/1024)}' /proc/$p/status 2>/dev/null); [ -n "$r" ] && echo "$(( $(date +%s) - t0 )) $r" >> "$W/mem.rss"
        done; done ) & muestra=$!
    corre mem "$P" $(mas 92 | cut -d. -f1) ""
    kill $muestra 2>/dev/null; wait $muestra 2>/dev/null
    unset MALLOC_ARENA_MAX MALLOC_MMAP_THRESHOLD_ MALLOC_TRIM_THRESHOLD_
    v=$(grep -a -c 'adivina. \(era\|pantalla 2\)' "$W/mem/datos/rocola_os_bitacora.txt")
    si "ida y vuelta: al menos 8 veces las 8 portadas o el disco ($v)" test "$v" -ge 8
    si "y la memoria no crece" python3 - "$W/mem.rss" $(mas 30 | cut -d. -f1) <<'PY'
import sys
m = [tuple(map(int, l.split())) for l in open(sys.argv[1])]
v = [r for t, r in m if t >= int(sys.argv[2])]
if len(v) < 12: print("      (pocas medidas: %d)" % len(v)); sys.exit(1)
k = len(v) // 3
a, b = sorted(v[:k])[k // 2], sorted(v[-k:])[k // 2]
print("      (MB al empezar a ir y volver %d, al final %d, maximo %d; %d medidas)" % (a, b, max(v), len(v)))
sys.exit(0 if b - a < 100 else 1)
PY
    ;;
  clasica)
    corre cla "7:67,9:27+40,11:40,11.4:40,11.8:40,12.2:13,15:27~150" 20 "14:q1 18:fin"
    si "con ROJO + ABAJO, la cuarta opcion abre la partida" es q "$(adv cla-q1)" Pregunta
    si "y ROJO en la primera vuelve a esa pregunta" es fin "$(adv cla-fin)/$(linea cla-fin '^t=' | grep -o 'ayuda:1')" 0/ayuda:1 ;;
  sinmusica)
    rm -rf "$W/vacio"; mkdir -p "$W/vacio/musica"; cp "$BASE0/rocola_teclas.txt" "$W/vacio/"
    DATOS0=$W/vacio corre sin "7:67,9:27~150,10:40,10.4:40,10.8:40,11.2:13" 16 "10:menu 13:fin"
    si "sin biblioteca ni Spotify no se ofrece" es menu "$(de sin-menu menu)/$(adv sin-fin)" 0/0 ;;
  apagado)
    REF=${REF:?REF: el programa de antes}
    for p in ref nuevo; do
      x=$prog; [ $p = ref ] && x=$REF
      SALE=1 bash "$C" "$x" "apa-$p" 1280x1024 "9:27~150" "11:apa-$p-menu" 16 'adivina=0\n' > /dev/null 2>&1
      SALE=1 bash "$C" "$x" "cla-$p" 1280x1024 "9:27+40" "11:apa-$p-clasica" 16 'adivina=0\n' > /dev/null 2>&1
    done
    for f in menu clasica; do
      si "adivina=0: el globo de «$f» igual que antes, punto por punto" python3 -c 'import sys
from PIL import Image, ImageChops
a, b = [Image.open(x).convert("RGB").crop((580, 135, 1250, 775)) for x in sys.argv[1:]]
d = ImageChops.difference(a, b); n = sum(1 for p in d.getdata() if max(p) > 40)
print("      (%d puntos distintos de %d)" % (n, a.width * a.height)); sys.exit(0 if n < a.width * a.height // 200 else 1)' "$SALIDA/apa-ref-$f.png" "$SALIDA/apa-nuevo-$f.png"
    done ;;
  esac
done
echo "adivina: $bien BIEN, $mal MAL"
[ $mal = 0 ]
