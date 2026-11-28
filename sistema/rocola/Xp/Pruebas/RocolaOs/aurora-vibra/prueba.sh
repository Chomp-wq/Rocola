#!/bin/bash
# LA PRUEBA DE LA AURORA QUE VIBRA (opcion G; RocolaOs/RocolaOs.AuroraVibra.cs; FASE11_aurora-vibra.md). La rocola entera fuera de pantalla (1024x768,
# llvmpipe), sin sonido de verdad (la tarjeta con reloj), sin red, con datos INVENTADOS (datos.sh: musica sintetica que mueve las ocho bandas, 16
# artistas x 2 discos con portadas de colores y una letra en la etiqueta del MP3). Zona de la hora: America/Mexico_City.
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT; bin/Release/net10.0).  BASE: el programa de la rama principal sin este cambio (de fabrica $W/base)
#   W: la carpeta de trabajo (de fabrica /tmp/rocola-aurora-vibra); CAPTURAS (de fabrica $W/capturas); PY: brotli, numpy y pillow (de fabrica $W/py)
# partes (de fabrica todas): ganchos apagado escenas costo contraste banco
#   ganchos   ganchos.py TODO BIEN y g500, g501 en el manifiesto
#   apagado   APAGADO = XP: la cinta de la tarjeta (cielo/cinta.py) de la pared con musica, sin ROCOLA_OS, con aurora_vibra=0, con el cielo vivo
#             apagado (sus cuatro funciones) y aurora_vibra=1: las tres iguales a la de la rama principal; y el control (encendida): distinta
#   escenas   la pared, el escaparate y el reposo con letra, de noche (21:00), de tarde (17:30) y de dia (13:00); Muertos y Navidad (21:00); con
#             la aurora de XP (aurora_vibra=0) de pareja de cada una
#   costo     el tiempo de CPU de la rocola (usuario+sistema) con y sin la aurora que vibra, la misma escena 60 s, y lo que dice vivo.txt
#   contraste la regla 3 (hasta 0,17 de luminancia) medida de dia en la pared, el escaparate y el reposo
#   banco     rocola-xp --prueba-aurora-vibra: lo que cuesta armar la malla contra la de XP
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-ganchos apagado escenas costo contraste banco}"
W=${W:-/tmp/rocola-aurora-vibra}; CAPTURAS=${CAPTURAS:-$W/capturas}; PY=${PY:-$W/py}; BASE=${BASE:-$W/base}
LETRAS=${LETRAS:-/nonexistent-letras}
mkdir -p "$W" "$CAPTURAS"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
AL=$W/alsa; mkdir -p "$AL"
[ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
CIUDAD="19.43,-99.13,Ciudad de México"; SINRED="http://127.0.0.1:9"

# ---- los datos: la musica inventada y la biblioteca ya armada (calientes)
DATOS=$W/datos-calientes
if [ ! -f "$DATOS/rocola_biblioteca.txt" ]; then
  echo "== datos (una vez)"
  bash "$G/datos.sh" "$W/datos-frios" > "$W/datos.txt" 2>&1 || { cat "$W/datos.txt"; exit 1; }
  mkdir -p "$W/calienta/run"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$W/calienta.conf"
  ( cd "$W/datos-frios" && env -u ROCOLA_OS ROCOLA_DATOS="$W/datos-frios" ROCOLA_RUN="$W/calienta/run" ROCOLA_ALSA=reloj ROCOLA_PANTALLA=fuera:1024x768 TZ=America/Mexico_City \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$W/calienta.conf ROCOLA_LETRAS_XP="$LETRAS" timeout -s TERM 150 $(rx "$prog") ) > "$W/calienta/salida.txt" 2>&1
  rm -rf "$DATOS"; mkdir -p "$DATOS"; ( cd "$W/datos-frios" && tar cf - --exclude=./musica . ) | ( cd "$DATOS" && tar xf - )
  rm -f "$DATOS/rocola_estado.txt" "$DATOS/rocola_os.txt"
fi
MUSICA=$W/datos-frios/musica

# corre NOMBRE PROGRAMA SEGUNDOS [VAR=valor...]: la rocola con una copia de los datos en $W/NOMBRE/datos (con $OSTXT en su rocola_os.txt), /run en
# $W/NOMBRE/run; sale a los SEGUNDOS con SIGTERM. En segundo plano; con COSTO=1 deja el tiempo de CPU en $W/NOMBRE/tiempo.txt.
corre() {
  local n="$1" p="$2" seg="$3"; shift 3
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"
  ( cd "$DATOS" && tar cf - . ) | ( cd "$o/datos" && tar xf - ); rm -f "$o/datos/rocola_estado.txt"
  printf 'dir=%s\r\n' "$MUSICA" >> "$o/datos/rocola_config.txt"
  if printf '%s\n' "$@" | grep -qx 'ROCOLA_OS=1'; then printf '%b' "${OSTXT-}" > "$o/datos/rocola_os.txt"; fi
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$o/alsa.conf"
  local T=""; [ -n "${COSTO:-}" ] && T="/usr/bin/time -o $o/tiempo.txt -f %U+%S"
  ( cd "$o/datos" && exec env -u ROCOLA_OS -u ROCOLA_CIELO_FECHA -u ROCOLA_CLIMA -u ROCOLA_CIUDAD ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_LETRAS_XP="$LETRAS" TZ=America/Mexico_City \
      ROCOLA_CIUDAD="$CIUDAD" ROCOLA_CLIMA_API=$SINRED "$@" $T timeout -s TERM "$seg" $(rx "$p") ) > "$o/salida.txt" 2>&1 &
  echo $! > "$o/pid"
}
espera() { for n in "$@"; do wait "$(cat "$W/$n/pid")" 2>/dev/null; done; }
bit() { echo "$W/$n/datos/rocola_os_bitacora.txt"; }
lote() { while [ "$(jobs -rp | wc -l)" -ge "${1:-3}" ]; do sleep 2; done; }
# lo que pulsa la rocola para poner musica (2 monedas, abrir el primer disco, poner una cancion, regresar): ver cielo-fiestas/prueba.sh «reposo»
PULSA_MUSICA="20:45,21:45,32:13,38:13,44:27"
VIVO() { cat "$W/$1/run/rocola-vivo.txt" 2>/dev/null; }

if [[ " $partes " == *" ganchos "* ]]; then
  echo "== ganchos"
  python3 "$XP/Pruebas/RocolaOs/ganchos.py" > "$W/ganchos.txt" 2>&1; r=$?
  si "ganchos.py: TODO BIEN ($(grep -o '[0-9]* archivos comparados con [0-9a-f]* ([0-9]* con ganchos)' "$W/ganchos.txt"))" test $r = 0 -a "$(tail -1 "$W/ganchos.txt")" = "TODO BIEN"
  si "los dos ganchos de la aurora que vibra (g500 y g501) en el manifiesto" test "$(grep -cP '^g50[01]\t' "$XP/RocolaOs/GANCHOS.tsv")" = 2
fi

# ---------------------------------------------------------------- apagado = XP
cinta() { local n="$1" p="$2"; shift 2; corre "$n" "$p" 40 ROCOLA_CINTA="$W/$n.cinta" ROCOLA_CINTA_CUADROS=30-31.5 ROCOLA_PULSA="$PULSA_MUSICA" "$@"; }
if [[ " $partes " == *" apagado "* ]]; then
  echo "== apagado"
  F="2026-11-18 21:00"
  OSTXT='' cinta base "$BASE"; OSTXT='' cinta mio-sin "$prog"; espera base mio-sin
  OSTXT='aurora_vibra=0\n' cinta mio-apagada "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F"
  OSTXT='cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=1\n' cinta mio-sincielo "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F"
  espera mio-apagada mio-sincielo
  OSTXT='aurora_vibra=1\n' cinta control "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F"
  OSTXT='aurora_vibra=0\n' cinta control-xp "$BASE" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F"
  espera control control-xp
  for v in mio-sin mio-apagada mio-sincielo; do
    PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/cinta.py" compara "$W/base.cinta" "$W/$v.cinta" > "$W/$v.compara" 2>&1; r=$?
    sed 's/^/   /' "$W/$v.compara"
    si "APAGADO = XP ($v): la cinta de la pared con musica igual a la de la rama principal" test $r = 0
  done
  PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/cinta.py" compara "$W/mio-apagada.cinta" "$W/control.cinta" > "$W/control.compara" 2>&1; r=$?
  sed 's/^/   /' "$W/control.compara"
  si "el control (aurora_vibra=1, cielo vivo encendido): la cinta SI cambia frente a la apagada" test $r = 1
  si "sin ROCOLA_OS no se escribe nada de Rocola OS" bash -c "[ ! -e '$W/mio-sin/datos/rocola_os.txt' ] && [ ! -e '$W/mio-sin/datos/rocola_os_bitacora.txt' ]"
fi

# ---------------------------------------------------------------- escenas
HORAS="noche:21:00 tarde:17:30 dia:13:00"
escena() {   # NOMBRE FECHA HORA [aurora_vibra]: la pared con musica a los 50 s, el escaparate a los 85 s y el reposo con letra a los 125 s
  local n="$1" f="$2" h="$3" v="${4:-1}"
  OSTXT="aurora_vibra=$v\n" corre "$n" "$prog" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$f $h" ROCOLA_PULSA="$PULSA_MUSICA" \
    ROCOLA_CAPTURA="52:$CAPTURAS/pared-$n.png,125:$CAPTURAS/reposo-$n.png" ROCOLA_CAPTURA_SALE=1
}
escena_atraccion() {   # NOMBRE FECHA HORA [aurora_vibra]: el escaparate (la atraccion) sin tocar nada, con musica en la cola
  local n="$1" f="$2" h="$3" v="${4:-1}"
  OSTXT="aurora_vibra=$v\n" corre "$n" "$prog" 100 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$f $h" ROCOLA_PULSA="20:45,21:45,32:13,38:13,44:27" \
    ROCOLA_CAPTURA="75:$CAPTURAS/escaparate-$n.png,90:$CAPTURAS/escaparate2-$n.png" ROCOLA_CAPTURA_SALE=1
}
if [[ " $partes " == *" escenas "* ]]; then
  echo "== escenas"
  for x in $HORAS; do
    k=${x%%:*}; h=${x#*:}
    lote 3; escena "$k-g" 2026-11-18 "$h" 1; sleep 1
    lote 3; escena "$k-xp" 2026-11-18 "$h" 0; sleep 1
  done
  lote 3; escena "muertos-g" 2026-11-01 21:00 1; sleep 1
  lote 3; escena "navidad-g" 2026-12-25 21:00 1; sleep 1
  lote 3; escena "muertos-xp" 2026-11-01 21:00 0; sleep 1
  lote 3; escena "navidad-xp" 2026-12-25 21:00 0; sleep 1
  lote 3; escena_atraccion "esc-noche-g" 2026-11-18 21:00 1; sleep 1
  lote 3; escena_atraccion "esc-noche-xp" 2026-11-18 21:00 0; sleep 1
  lote 3; escena_atraccion "esc-navidad-g" 2026-12-25 21:00 1; sleep 1
  wait
  for k in noche tarde dia muertos navidad; do
    for v in g xp; do
      ok=1; [ -f "$CAPTURAS/pared-$k-$v.png" ] && [ -f "$CAPTURAS/reposo-$k-$v.png" ] || ok=0
      si "$k ($v): la pared con musica y el reposo con letra capturados" test $ok = 1
    done
  done
  for k in esc-noche-g esc-noche-xp esc-navidad-g; do si "$k: el escaparate capturado" test -f "$CAPTURAS/escaparate-$k.png"; done
  si "la bitacora dice que la aurora que vibra va (noche-g)" bash -c "grep -q 'aurora_vibra' '$W/noche-g/datos/rocola_os_bitacora.txt'"
  si "vivo.txt de la corrida con G lo dice (aurora_vibra=1 lineas=7)" bash -c "grep -q 'aurora_vibra=1 lineas=7' '$W/noche-g/run/rocola-vivo.txt'"
  si "vivo.txt de la corrida con la de XP (aurora_vibra=0)" bash -c "grep -q 'aurora_vibra=0' '$W/noche-xp/run/rocola-vivo.txt'"
fi

# ---------------------------------------------------------------- costo
if [[ " $partes " == *" costo "* ]]; then
  echo "== costo (reposo con musica, 60 s, una a la vez)"
  export COSTO=1
  OSTXT='aurora_vibra=1\n' corre costo-g "$prog" 70 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="$PULSA_MUSICA"; espera costo-g
  OSTXT='aurora_vibra=0\n' corre costo-xp "$prog" 70 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="$PULSA_MUSICA"; espera costo-xp
  unset COSTO
  cg=$(cat "$W/costo-g/tiempo.txt" 2>/dev/null | tail -1); cx=$(cat "$W/costo-xp/tiempo.txt" 2>/dev/null | tail -1)
  echo "   CPU (usuario+sistema, s) en 70 s: con la aurora que vibra $cg; con la de XP $cx"
  echo "   vivo.txt (G): $(grep aurora_vibra "$W/costo-g/run/rocola-vivo.txt" 2>/dev/null)"
  si "el costo se midio (los dos tiempos)" test -n "$cg" -a -n "$cx"
fi

# ---------------------------------------------------------------- contraste (regla 3)
contraste() { PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/contraste.py" "$@"; }
if [[ " $partes " == *" contraste "* ]]; then
  echo "== contraste (de dia, 13:00, con la aurora que vibra)"
  f=$CAPTURAS/pared-dia-g.png
  if [ -f "$f" ]; then contraste "$f" 0,0,1024,100 0,90,260,290 760,100,960,270 > "$W/contraste-pared.txt" 2>&1; si "regla 3 en la pared a las 13:00: $(cat "$W/contraste-pared.txt")" contiene "$W/contraste-pared.txt" "regla 3 (<= 0,17): BIEN"
  else si "la captura de la pared de dia" false; fi
  f=$CAPTURAS/reposo-dia-g.png
  if [ -f "$f" ]; then contraste "$f" --hasta 0.668 --solo 0,100,1024,513 > "$W/contraste-reposo.txt" 2>&1; si "regla 3 en el reposo a las 13:00: $(cat "$W/contraste-reposo.txt")" contiene "$W/contraste-reposo.txt" "regla 3 (<= 0,17): BIEN"
  else si "la captura del reposo de dia" false; fi
fi

if [[ " $partes " == *" banco "* ]]; then
  echo "== banco"
  ROCOLA_PANTALLA=fuera:64x64 $(rx "$prog") --prueba-aurora-vibra 2>&1 | tee "$W/banco.txt" | sed 's/^/   /'
  si "el banco corre" grep -q "XP (relleno" "$W/banco.txt"
fi
echo "== $bien bien, $mal mal"
[ "$mal" = 0 ]
