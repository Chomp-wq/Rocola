#!/bin/bash
# LA PRUEBA DE LOS BOTONES DE VOLUMEN (27-11-2026, RocolaOs/RocolaOs.TeclasVolumen.cs; ganchos g420-g424; actualizada el 29-11-2026 para el volumen
# digital de la salida nueva: 1 dB por toque en volumen_db= y volumen_mudo= de rocola_os.txt, sin tocar amixer). La rocola entera, fuera de pantalla
# (1024x768), sin sonido, con los datos INVENTADOS de las escenas de ventanas (DATOS0) y un amixer falso delante en el PATH para comprobar que ya no
# lo toca. Las teclas, con ROCOLA_PULSA (codigos de Windows: arriba 38, poner 13, regresar 27; multimedia 0xAD mudo = 173, 0xAE bajar = 174, 0xAF subir = 175).
#   bash prueba.sh PROGRAMA [escenas...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   W: la carpeta de trabajo (por defecto /tmp/rocola-volumen; se rehace)
# escenas: pasos (los botones configurados y las teclas multimedia suben, bajan y callan), xp (un boton de volumen que es uno de los 8 de XP: gana XP; las
#   multimedia, siempre), disco (REVISION 27-11-2026: un boton de volumen NO reinicia la inactividad: dentro de un disco, el volumen a los 20 s y el disco se
#   cierra igual a los 30 s) y control (el mismo disco sin tocar el volumen, para comparar)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-pasos xp control disco guardado}"
W=${W:-/tmp/rocola-volumen}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/bin"
printf '#!/bin/sh\necho "$@" >> "$AMIXER_LOG"\ncase "$*" in *scontrols*) echo "Simple mixer control '"'"'Master'"'"',0";; esac\n' > "$W/bin/amixer"; chmod +x "$W/bin/amixer"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
distintos() { python3 -c "import sys;from PIL import Image,ImageChops;a=Image.open(sys.argv[1]).convert('RGB');b=Image.open(sys.argv[2]).convert('RGB');x,y,w,h,u=map(int,sys.argv[3:8]);d=ImageChops.difference(a.crop((x,y,x+w,y+h)),b.crop((x,y,x+w,y+h)));print(sum(1 for p in d.getdata() if max(p)>u))" "$@" 2>/dev/null || echo 0; }
# abre NOMBRE "PULSA" SEGUNDOS [VAR=valor...] con los datos de la escena en $W/datos-NOMBRE (el rocola_teclas_volumen.txt de la escena, si lo hay, en $W/NOMBRE.vol)
abre() {
  local n="$1" pulsa="$2" seg="$3"; shift 3
  local d="$W/datos-$n" o="$W/$n"; rm -rf "$d"; mkdir -p "$d" "$o/run"; cp -r "$DATOS0"/. "$d"/
  printf 'spotify=0\nvolumen_db=%s\nvolumen_mudo=0\n' "${VOL0:--10}" > "$d/rocola_os.txt"
  [ -f "$W/$n.vol" ] && cp "$W/$n.vol" "$d/rocola_teclas_volumen.txt"
  : > "$o/amixer.txt"
  ( cd "$d" && exec env PATH="$W/bin:$PATH" AMIXER_LOG="$o/amixer.txt" ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$pulsa" \
      ROCOLA_CAPTURA_SALE=0 ROCOLA_OS=1 "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  ROCOLA=$!
  ( sleep "$seg"; kill -TERM $ROCOLA 2>/dev/null; sleep 30; kill -KILL $ROCOLA 2>/dev/null ) & VIG=$!
}
espera() { wait $ROCOLA; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; }
sset() { grep -c -- "$2" "$W/$1/amixer.txt" 2>/dev/null; }
clave() { sed -n "s/^$2=//p" "$W/datos-$1/rocola_os.txt" 2>/dev/null | tail -1 | tr -d '\r'; }
cap() { echo "$1:$W/$2.png"; }

for e in $escenas; do
  echo "== $e"
  case "$e" in
  pasos)
    # los botones configurados (A = subir, B = bajar) y las multimedia (subir, bajar, mudo): desde -10 dB, +1 +1 -1 +1 -1 = -9 dB y mudo=1, sin tocar amixer
    printf 'subir=65\r\nbajar=66\r\n' > "$W/$e.vol"
    abre $e "10:65,12:65,14:66,16:175,18:174,20:173" 26; espera $e
    si "pasos: sale con 0" test "$(cat $W/$e/salio)" = 0
    si "pasos: tres de subir y dos de bajar desde -10 dB dejan volumen_db=-9 ($(clave $e volumen_db))" test "$(clave $e volumen_db)" = -9
    si "pasos: el mudo queda en 1 (volumen_mudo=$(clave $e volumen_mudo))" test "$(clave $e volumen_mudo)" = 1
    si "pasos: amixer ya no se llama para el volumen (0 pasos)" bash -c "[ '$(sset $e '2%+')' = 0 ] && [ '$(sset $e '2%-')' = 0 ] && [ '$(sset $e toggle)' = 0 ]" ;;
  xp)
    # (revision 27-11-2026) un boton de volumen guardado que es uno de los 8 de XP (subir=38 es ARRIBA, bajar=13 es PONER): gana el de XP y no sube ni baja
    # nada; la tecla multimedia, si (+1 dB: de -10 a -9)
    printf 'subir=38\r\nbajar=13\r\n' > "$W/$e.vol"
    abre $e "10:38,12:13,14:175" 20; espera $e
    si "xp: sale con 0" test "$(cat $W/$e/salio)" = 0
    si "xp: ARRIBA y PONER (de XP) no tocaron el volumen y la multimedia subio 1 dB (volumen_db=$(clave $e volumen_db))" test "$(clave $e volumen_db)" = -9 ;;
  guardado)
    # (30-11-2026, A10) los ajustes se guardan 500 ms despues del ULTIMO cambio (y como mucho 3 s despues del primero): 20 botones de subir en 2 s (de -30 a
    # -10 dB) escriben rocola_os.txt pocas veces y lo ultimo queda; y un cierre ordenado (Alt+F4, que llega por el mismo SeCierra que SIGTERM y SIGUSR1) a los
    # 200 ms de un cambio SI lo deja guardado (sin esperar su medio segundo)
    printf 'subir=65\r\nbajar=66\r\n' > "$W/$e.vol"
    P=""; for i in $(seq 0 19); do P="$P,$(python3 -c "print(10+$i*0.1)"):65"; done
    VOL0=-30 abre $e "${P#,}" 24; espera $e
    n=$(grep -c '\[andamio\] escritura [0-9]* de rocola_os.txt' "$W/datos-$e/rocola_os_bitacora.txt" 2>/dev/null)
    si "guardado: sale con 0" test "$(cat $W/$e/salio)" = 0
    si "guardado: 20 cambios en 2 s dejan el ultimo valor (volumen_db=$(clave $e volumen_db), esperado -10)" test "$(clave $e volumen_db)" = -10
    si "guardado: el archivo se escribio pocas veces ($n; con 3 o menos)" test "${n:-99}" -ge 1 -a "${n:-99}" -le 3
    # el cierre a los 200 ms de un cambio: una sola tecla de subir (la multimedia) a los 12 s y Alt+F4 a los 12,2 s (el archivo del disco aun dice -30)
    VOL0=-30 abre guardado2 "12:175,12.2:18+115" 30; espera guardado2
    si "guardado2: sale con 0 (cerro con Alt+F4)" test "$(cat $W/guardado2/salio)" = 0
    si "guardado2: el cierre a los 200 ms del cambio dejo guardado volumen_db=-29 ($(clave guardado2 volumen_db))" test "$(clave guardado2 volumen_db)" = -29 ;;
  control|disco)
    # UN DISCO ABIERTO (PONER a los 8 s) sale solo a los 30 s sin tocar nada (a los 38 s); con el volumen a los 20 s tiene que salir igual (la captura de los
    # 36 s lo muestra abierto y la de los 43 s, ya cerrado); en «control» no se toca el volumen (lo mismo). Antes el boton de volumen reiniciaba la
    # inactividad y el disco seguia abierto hasta los 50 s
    printf 'subir=65\r\nbajar=66\r\n' > "$W/$e.vol"
    if [ $e = disco ]; then P="8:13,20:175"; else P="8:13"; fi
    abre $e "$P" 48 ROCOLA_CAPTURA="$(cap 36 $e-a-los-36-s),$(cap 43 $e-a-los-43-s)"; espera $e
    si "$e: sale con 0" test "$(cat $W/$e/salio)" = 0
    d=$(distintos "$W/$e-a-los-36-s.png" "$W/$e-a-los-43-s.png" 0 100 1024 600 40)
    si "$e: a los 36 s el disco seguia abierto y a los 43 s ya no ($d puntos distintos)" test "$d" -gt 20000
    [ $e = disco ] && si "disco: el volumen digital si subio 1 dB (volumen_db=$(clave $e volumen_db))" test "$(clave $e volumen_db)" = -9 ;;
  esac
done
echo "== $bien BIEN, $mal MAL"
[ $mal = 0 ] || exit 1
