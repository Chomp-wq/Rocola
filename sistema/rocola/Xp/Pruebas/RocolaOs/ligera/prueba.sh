#!/bin/bash
# LA PRUEBA DE LA CALIDAD «LIGERA» DE ROCOLA OS (la 53, encargo O; decision del dueno del 7-12-2026: «Ligera» aligera tambien lo de Rocola OS: los cuatro vidrios que
# desenfocan, las nebulosas con una sola version, la mitad de los adornos de las fiestas, de la lluvia, de la nieve y de las chispas de los fuegos). RocolaOs/RocolaOs.Ligera53.cs.
# La rocola entera fuera de pantalla (llvmpipe), sin sonido de verdad (la tarjeta de prueba con reloj), sin red, con los datos inventados de las fiestas
# (Pruebas/RocolaOs/cielo-fiestas/datos.sh). La calidad se pone como la pone el dueno: Ctrl+F3 -> Equipo -> La rocola -> «Calidad» (ROCOLA_PULSA «toca:»).
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT)     BASE: el programa de antes (de fabrica /root/rocola-trabajo/ref52-bin)
#   W: la carpeta de trabajo (de fabrica /root/rocola-trabajo/v53/O-w/ligera); CAPTURAS: donde van las capturas (de fabrica $W/capturas); PY: donde estan brotli y numpy
#   TAM: la medida de las capturas y del costo (de fabrica 1280x1024); CPUS: los nucleos del costo (de fabrica 0,1: dos, como el A4)
# partes (de fabrica: igual vidrios costo capturas equipo):
#   igual    «Alta» y «Media» (y «Baja») con lo de ahora son lo de antes: la cinta de la tarjeta (las llamadas de dibujo de cada cuadro, con la Navidad, la lluvia y la
#            musica) de PROGRAMA igual a la de BASE; y «Ligera» DISTINTA (el control: si no cambiara, no aligeraria nada)
#   vidrios  con «Ligera» los cuatro vidrios que desenfocan quedan apagados en rocola_os.txt; con «Alta» siguen como estaban
#   costo    lo que cuesta un cuadro: el tiempo de procesador (utime + stime del programa) en 30 s del reposo con musica, de noche y en Navidad con lluvia, con «Alta» y con
#            «Ligera», con PROGRAMA y con BASE, encerrado en CPUS (taskset)
#   capturas el reposo de noche con musica, la Navidad con lluvia y el buscador abierto, en «Alta» y en «Ligera», con BASE y con PROGRAMA (en $CAPTURAS, con indice)
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-igual vidrios costo capturas equipo}"
W=${W:-/root/rocola-trabajo/v53/O-w/ligera}; CAPTURAS=${CAPTURAS:-$W/capturas}; PY=${PY:-/root/rocola-trabajo/v53/O-w/cf/py}
BASE=${BASE:-/root/rocola-trabajo/ref52-bin}; TAM=${TAM:-1280x1024}; CPUS=${CPUS:-0,1}
LETRAS=${LETRAS:-/root/rocola-trabajo/port/dibujo/letras-xp-falsas}
mkdir -p "$W" "$CAPTURAS"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
AL=$W/alsa; mkdir -p "$AL"
[ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
CIUDAD="19.43,-99.13,Ciudad de México"; SINRED="http://127.0.0.1:9"

# ---- los datos: la musica inventada y la biblioteca ya armada (la corrida de calentamiento le arma la biblioteca y las miniaturas)
DATOS=${DATOS:-$W/datos-calientes}; MUSICA=${MUSICA:-$W/datos-frios/musica}
if [ ! -f "$DATOS/rocola_biblioteca.txt" ]; then
  echo "== datos (una vez)"
  bash "$XP/Pruebas/RocolaOs/cielo-fiestas/datos.sh" "$W/datos-frios" > "$W/datos.txt" 2>&1 || { cat "$W/datos.txt"; exit 1; }
  mkdir -p "$W/calienta/run"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$W/calienta.conf"
  ( cd "$W/datos-frios" && env -u ROCOLA_OS ROCOLA_DATOS="$W/datos-frios" ROCOLA_RUN="$W/calienta/run" ROCOLA_ALSA=reloj ROCOLA_PANTALLA=fuera:1024x768 TZ=America/Mexico_City \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$W/calienta.conf ROCOLA_LETRAS_XP="$LETRAS" timeout -s TERM 150 $(rx "$prog") ) > "$W/calienta/salida.txt" 2>&1
  rm -rf "$DATOS"; mkdir -p "$DATOS"; ( cd "$W/datos-frios" && tar cf - --exclude=./musica . ) | ( cd "$DATOS" && tar xf - )
  rm -f "$DATOS/rocola_estado.txt" "$DATOS/rocola_os.txt"
fi

# corre NOMBRE PROGRAMA SEGUNDOS CALIDAD(0 Alta, 1 Media, 2 Baja, 3 Ligera; vacio: la de siempre) PULSOS [VAR=valor...]: la rocola con una copia de los datos
# en $W/NOMBRE/datos; la calidad se elige con Ctrl+F3 -> Equipo -> La rocola -> Calidad a los 8 s (como la elige el dueno) y la ventana se cierra a los 12 s;
# en segundo plano, con su PID en $W/NOMBRE/pid (el de timeout) y CPUS si hay (taskset)
corre() {
  local n="$1" p="$2" seg="$3" q="$4" pul="$5"; shift 5
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"
  ( cd "$DATOS" && tar cf - . ) | ( cd "$o/datos" && tar xf - ); rm -f "$o/datos/rocola_estado.txt"
  printf 'dir=%s\r\n' "$MUSICA" >> "$o/datos/rocola_config.txt"
  printf 'spotify=0\n' > "$o/datos/rocola_os.txt"
  local pulsos="$pul"
  if [ -n "$q" ]; then pulsos="8:17+114,9:toca:UnicaPestana1,10:toca:Unica:Calidad:$q,12:toca:UnicaListo${pul:+,$pul}"; fi
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$o/alsa.conf"
  local ts=""; [ -n "$CPUS" ] && ts="taskset -c $CPUS"
  ( cd "$o/datos" && exec $ts env -u ROCOLA_OS -u ROCOLA_CIELO_FECHA -u ROCOLA_CLIMA -u ROCOLA_CIUDAD ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:$TAM ROCOLA_LETRAS_XP="$LETRAS" TZ=America/Mexico_City ROCOLA_OS=1 \
      ROCOLA_VENTANA_UNICA_VA="equipo#1" ROCOLA_PULSA="$pulsos" ROCOLA_CIUDAD="$CIUDAD" ROCOLA_CLIMA_API=$SINRED ROCOLA_CLIMA_YA=1 "$@" timeout -s TERM "$seg" $(rx "$p") ) > "$o/salida.txt" 2>&1 &
  echo $! > "$o/pid"
}
espera() { for n in "$@"; do wait "$(cat "$W/$n/pid")" 2>/dev/null; done; }
bit() { echo "$W/$1/datos/rocola_os_bitacora.txt"; }
lote() { while [ "$(jobs -rp | wc -l)" -ge "${1:-2}" ]; do sleep 2; done; }

NOCHE="2026-11-18 21:00"; NAVIDAD="2026-12-05 21:00"; LLUVIA="lluvia,90,80,12,180,15"
MUSICA_PULSOS="20:45,21:45,32:13,38:13,44:27"   # (la moneda y dos canciones: lo mismo que el reposo de las fiestas)

# ---------------------------------------------------------------- igual: Alta y Media son lo de antes, Ligera no
cinta() { local n="$1" p="$2" q="$3"; shift 3; corre "$n" "$p" 24 "$q" "" ROCOLA_CINTA="$W/$n.cinta" ROCOLA_CINTA_CUADROS=18-21 "$@"; }
if [[ " $partes " == *" igual "* ]]; then
  echo "== igual (la cinta de la tarjeta: las llamadas de dibujo de la Navidad con lluvia; BASE contra PROGRAMA)"
  CPUS_ANTES=$CPUS; CPUS=""
  for q in 0 1 2 3; do
    cinta "b$q" "$BASE" $q ROCOLA_CIELO_FECHA="$NAVIDAD" ROCOLA_CLIMA="$LLUVIA"; lote 2
    cinta "m$q" "$prog" $q ROCOLA_CIELO_FECHA="$NAVIDAD" ROCOLA_CLIMA="$LLUVIA"; lote 2
  done
  wait
  CPUS=$CPUS_ANTES
  nombres=(Alta Media Baja Ligera)
  for q in 0 1 2; do
    PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/cinta.py" compara "$W/b$q.cinta" "$W/m$q.cinta" > "$W/igual$q.txt" 2>&1; r=$?
    sed 's/^/   /' "$W/igual$q.txt" | head -5
    si "calidad $q (${nombres[$q]}): la cinta de PROGRAMA es igual a la de BASE" test $r = 0
    PYTHONPATH="$PY" python3 "$G/trazos.py" mas "$W/b$q.cinta" "$W/m$q.cinta" 1.02 > "$W/vert$q.txt" 2>&1; r=$?
    sed 's/^/   /' "$W/vert$q.txt"
    si "calidad $q (${nombres[$q]}): los mismos vertices por cuadro que BASE (el mismo dibujo, 2 % de margen por el reloj)" test $r = 0
  done
  PYTHONPATH="$PY" python3 "$G/trazos.py" mas "$W/b3.cinta" "$W/m3.cinta" 0.97 > "$W/vert3.txt" 2>&1; r=$?
  sed 's/^/   /' "$W/vert3.txt"
  si "«Ligera»: PROGRAMA manda menos vertices por cuadro que BASE (la lluvia, la nieve y lo que flota de la Navidad a la mitad; 3 % o mas menos)" test $r = 0
fi

# ---------------------------------------------------------------- vidrios
if [[ " $partes " == *" vidrios "* ]]; then
  echo "== vidrios (al elegir «Ligera» los cuatro vidrios que desenfocan quedan apagados; con «Alta», como estaban)"
  CPUS_ANTES=$CPUS; CPUS=""
  corre vidrio-ligera "$prog" 18 3 "" ; corre vidrio-alta "$prog" 18 0 ""; espera vidrio-ligera vidrio-alta
  CPUS=$CPUS_ANTES
  for k in vidrio_ficha vidrio_franja vidrio_lista vidrio_buscador; do
    si "Ligera: $k=0 en rocola_os.txt" grep -qx "$k=0" "$W/vidrio-ligera/datos/rocola_os.txt"
    si "Alta: $k no se toca (sin renglon en rocola_os.txt)" bash -c "! grep -q '^$k=' '$W/vidrio-alta/datos/rocola_os.txt'"
  done
  si "la bitacora de Ligera dice que los apago" grep -q "se apagan los vidrios que desenfocan" "$(bit vidrio-ligera)"
fi

# ---------------------------------------------------------------- costo
# con dos nucleos y la tarjeta por procesador (llvmpipe) la rocola gasta TODO el procesador a cualquier calidad (el tiempo de procesador sale igual en las dos: ~98 %), asi que lo
# que cuesta un cuadro se mide por CUANTOS CUADROS SALEN: la cinta de la tarjeta (ROCOLA_CINTA, de los 100 a los 110 s con musica) cuenta los cuadros, y 10 s entre los cuadros
# son los milisegundos por cuadro (el costo de pintar cuando no hay otra cosa que hacer: el techo del equipo de pruebas, no el A4)
cuadros() { PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/cinta.py" resume "$1" | python3 -c "import sys,json; print(json.load(sys.stdin)['cuadros'])"; }
if [[ " $partes " == *" costo "* ]]; then
  echo "== costo ($TAM, encerrada en los nucleos $CPUS; cuadros que salen en 10 s del reposo con musica, de los 100 a los 110 s)"
  : > "$W/costo.txt"
  for esc in noche navidad; do
    if [ $esc = noche ]; then f="$NOCHE"; extra=(); else f="$NAVIDAD"; extra=(ROCOLA_CLIMA="$LLUVIA"); fi
    for p in base mio; do
      for q in 0 3; do
        pr=$prog; [ $p = base ] && pr=$BASE
        n="costo-$esc-$p-q$q"
        corre "$n" "$pr" 118 $q "$MUSICA_PULSOS" ROCOLA_CINTA="$W/$n.cinta" ROCOLA_CINTA_CUADROS=100-110 ROCOLA_CIELO_FECHA="$f" "${extra[@]}"
        espera "$n"
        c=$(cuadros "$W/$n.cinta"); [ -n "$c" ] || c=0
        echo "$esc $p q$q $c" >> "$W/costo.txt"
        echo "   $esc, $p, calidad $q: $c cuadros en 10 s (unos $(( c > 0 ? 10000 / c : 0 )) ms por cuadro)"
      done
    done
  done
fi

# ---------------------------------------------------------------- capturas
if [[ " $partes " == *" capturas "* ]]; then
  echo "== capturas ($TAM) en $CAPTURAS"
  CPUS_ANTES=$CPUS; CPUS=""
  for esc in noche navidad; do
    if [ $esc = noche ]; then f="$NOCHE"; extra=(); else f="$NAVIDAD"; extra=(ROCOLA_CLIMA="$LLUVIA"); fi
    for p in base mio; do
      for q in 0 3; do
        pr=$prog; [ $p = base ] && pr=$BASE
        nm=$([ $q = 0 ] && echo alta || echo ligera)
        lote 2
        corre "cap-$esc-$p-$nm" "$pr" 125 $q "$MUSICA_PULSOS,100:27+38" ROCOLA_CIELO_FECHA="$f" ROCOLA_CAPTURA="94:$CAPTURAS/reposo-$esc-$p-$nm.png,106:$CAPTURAS/buscador-$esc-$p-$nm.png" ROCOLA_CAPTURA_SALE=1 "${extra[@]}"
      done
    done
  done
  wait
  CPUS=$CPUS_ANTES
  n=$(ls "$CAPTURAS"/*.png 2>/dev/null | wc -l)
  si "las 16 capturas (reposo y buscador; noche y Navidad con lluvia; BASE y PROGRAMA; Alta y Ligera): $n" test $n -ge 16
fi
# ---------------------------------------------------------------- equipo: Ctrl+F3 -> Equipo con el renglon que dice la calidad
if [[ " $partes " == *" equipo "* ]]; then
  echo "== equipo (Ctrl+F3 -> Equipo, «El monitor» y «La rocola», con la calidad de ahora, Ligera y Media; a 1024x768 y a $TAM; BASE y PROGRAMA) en $CAPTURAS"
  CPUS_ANTES=$CPUS; CPUS=""
  for tam in 1024x768 $TAM; do
    for p in base mio; do
      pr=$prog; [ $p = base ] && pr=$BASE
      TAM_ANTES=$TAM; TAM=$tam; lote 2
      corre "eq-$p-$tam" "$pr" 30 "" "5:17+114,9:toca:UnicaPestana1,12:toca:Unica:Calidad:3,16:toca:UnicaPestana0,20:toca:UnicaPestana1,22:toca:Unica:Calidad:1" ROCOLA_VENTANA_UNICA_VA="equipo" \
        ROCOLA_CAPTURA="8:$CAPTURAS/equipo-$p-$tam-1-el-monitor.png,11:$CAPTURAS/equipo-$p-$tam-2-la-rocola.png,15:$CAPTURAS/equipo-$p-$tam-3-la-rocola-ligera.png,19:$CAPTURAS/equipo-$p-$tam-4-el-monitor-ligera.png,25:$CAPTURAS/equipo-$p-$tam-5-la-rocola-media.png" ROCOLA_CAPTURA_SALE=1
      TAM=$TAM_ANTES
    done
  done
  wait
  CPUS=$CPUS_ANTES
  n=$(ls "$CAPTURAS"/equipo-*.png 2>/dev/null | wc -l)
  si "las 20 capturas de Equipo: $n" test $n -ge 20
fi
echo; echo "$bien bien, $mal mal"
[ $mal = 0 ] && echo "TODO BIEN ($bien comprobaciones)"
exit $([ $mal = 0 ] && echo 0 || echo 1)
