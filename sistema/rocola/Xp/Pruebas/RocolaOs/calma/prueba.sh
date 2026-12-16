#!/bin/bash
# LA PRUEBA DE LA CALMA DE LOS EFECTOS MIENTRAS EL CLIENTE USA LA ROCOLA (encargo C de la 49; RocolaOs/RocolaOs.CieloCalma.cs). La rocola entera
# fuera de pantalla (1024x768, llvmpipe), sin sonido de verdad (la tarjeta con reloj), sin red, con los datos inventados de aurora-vibra (musica
# sintetica que mueve las ocho bandas). Zona de la hora: America/Mexico_City.
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT)   REF: el programa de antes (de fabrica /root/rocola-trabajo/ref-e80bfb7)
#   W: la carpeta de trabajo (de fabrica /root/rocola-trabajo/obra49-C/w); CAPTURAS (de fabrica $W/capturas); PY: brotli (para cinta.py)
# partes (de fabrica todas): ganchos orden registro escenas igual
#   ganchos   ganchos.py TODO BIEN y g720, g721 y g722 en el manifiesto
#   orden     rocola-xp --prueba-calma (las cuentas)
#   registro  la calma de verdad con la rocola entera (ROCOLA_CIELO_CALMA_XP=1: «segundos calma [elige] dim=bgDim dimxp=lo de XP solo»): sin musica
#             y sin tocar nada, con el buscador abierto sin musica, con el buscador abierto con musica, con un disco abierto y con el cielo apagado
#   escenas   capturas del programa de antes (ref-*) y del de ahora (mio-*) de cada efecto: buscador abierto de noche sin y con musica, el sol,
#             la luna de sangre y el anochecer (DN4), calmados (a los 10 s de arrancar, que la rocola cuenta como «se acaba de tocar») y en reposo
#             (a los 28 s), con las cifras de la luz de cada zona (mide.py)
#   igual     donde nadie elige el programa de ahora = el de antes: la cinta de la tarjeta (cielo/cinta.py) de la pared con musica a los 66 s
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-ganchos orden registro escenas igual}"
W=${W:-/root/rocola-trabajo/obra49-C/w}; CAPTURAS=${CAPTURAS:-$W/capturas}; REF=${REF:-/root/rocola-trabajo/ref-e80bfb7}
PY=${PY:-/root/rocola-trabajo/fase11/cielo-nucleo/py}
LETRAS=${LETRAS:-/nonexistent-letras}
mkdir -p "$W" "$CAPTURAS"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
AL=$W/alsa; mkdir -p "$AL"
[ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
CIUDAD="19.43,-99.13,Ciudad de México"; SINRED="http://127.0.0.1:9"
AV=$XP/Pruebas/RocolaOs/aurora-vibra

# ---- los datos: la musica inventada y la biblioteca ya armada (calientes)
DATOS=$W/datos-calientes
if [ ! -f "$DATOS/rocola_biblioteca.txt" ]; then
  echo "== datos (una vez)"
  bash "$AV/datos.sh" "$W/datos-frios" > "$W/datos.txt" 2>&1 || { cat "$W/datos.txt"; exit 1; }
  mkdir -p "$W/calienta/run"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$W/calienta.conf"
  ( cd "$W/datos-frios" && env -u ROCOLA_OS ROCOLA_DATOS="$W/datos-frios" ROCOLA_RUN="$W/calienta/run" ROCOLA_ALSA=reloj ROCOLA_PANTALLA=fuera:1024x768 TZ=America/Mexico_City \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$W/calienta.conf ROCOLA_LETRAS_XP="$LETRAS" timeout -s TERM 150 $(rx "$prog") ) > "$W/calienta/salida.txt" 2>&1
  rm -rf "$DATOS"; mkdir -p "$DATOS"; ( cd "$W/datos-frios" && tar cf - --exclude=./musica . ) | ( cd "$DATOS" && tar xf - )
  rm -f "$DATOS/rocola_estado.txt" "$DATOS/rocola_os.txt"
fi
MUSICA=$W/datos-frios/musica

# corre NOMBRE PROGRAMA SEGUNDOS [VAR=valor...]: la rocola con una copia de los datos en $W/NOMBRE/datos (con $OSTXT en su rocola_os.txt), /run en
# $W/NOMBRE/run; sale a los SEGUNDOS con SIGTERM. En segundo plano.
corre() {
  local n="$1" p="$2" seg="$3"; shift 3
  local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"
  ( cd "$DATOS" && tar cf - . ) | ( cd "$o/datos" && tar xf - ); rm -f "$o/datos/rocola_estado.txt"
  printf 'dir=%s\r\n' "$MUSICA" >> "$o/datos/rocola_config.txt"
  # (la aurora que vibra y las nebulosas nuevas SI estan encendidas de fabrica en los dos programas: lo que se compara es la calma, no XP)
  # (letra_cielo=0, 4-12-2026: con la letra del cielo el rotulo «Letra: LRCLIB» pasa a la fila de AHORA SUENA y la estrella baja tras el verso, a proposito: la cinta cambia; esta bateria compara la calma, no la letra. Comprobado: con letra_cielo=0 las 4 cintas son iguales a las de ab1c346)
  if printf '%s\n' "$@" | grep -qx 'ROCOLA_OS=1'; then printf '%b' "${OSTXT-aurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\nletra_cielo=0\n}" > "$o/datos/rocola_os.txt"; fi
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$o/alsa.conf"
  ( cd "$o/datos" && exec env -u ROCOLA_OS -u ROCOLA_CIELO_FECHA -u ROCOLA_CLIMA -u ROCOLA_CIUDAD ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj \
      ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_LETRAS_XP="$LETRAS" TZ=America/Mexico_City \
      ROCOLA_CIUDAD="$CIUDAD" ROCOLA_CLIMA_API=$SINRED "$@" timeout -s TERM "$seg" $(rx "$p") ) > "$o/salida.txt" 2>&1 &
  echo $! > "$o/pid"
}
espera() { for n in "$@"; do wait "$(cat "$W/$n/pid")" 2>/dev/null; done; }
lote() { while [ "$(jobs -rp | wc -l)" -ge "${1:-3}" ]; do sleep 2; done; }
PULSA_MUSICA="20:45,21:45,32:13,38:13,44:27"

if [[ " $partes " == *" ganchos "* ]]; then
  echo "== ganchos"
  python3 "$XP/Pruebas/RocolaOs/ganchos.py" > "$W/ganchos.txt" 2>&1; r=$?
  si "ganchos.py: TODO BIEN ($(grep -o '[0-9]* archivos comparados con [0-9a-f]* ([0-9]* con ganchos)' "$W/ganchos.txt"))" test $r = 0 -a "$(tail -1 "$W/ganchos.txt")" = "TODO BIEN"
  si "los tres ganchos de la calma (g720, g721 y g722) en el manifiesto" test "$(grep -cP '^g72[012]\t' "$XP/RocolaOs/GANCHOS.tsv")" = 3
fi

if [[ " $partes " == *" orden "* ]]; then
  echo "== orden"
  d=$(mktemp -d)
  ( cd "$prog" && ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_PANTALLA=fuera:64x64 nice -n 19 dotnet rocola-xp.dll --prueba-calma ) > "$W/orden.txt" 2>&1; r=$?
  grep -E '^(BIEN|MAL)' "$W/orden.txt"; rm -rf "$d"
  si "rocola-xp --prueba-calma: $(tail -1 "$W/orden.txt")" test $r = 0
fi

# ---------------------------------------------------------------- registro
# un registro: «seg calma [elige] dim=D dimxp=X»; dim = lo que atenua el fondo de verdad (1 sin calma, 0,45 calmado) y dimxp = lo que habria dado XP solo
regi() { local f="$1"; shift; python3 "$G/registro.py" "$f" "$@"; }
if [[ " $partes " == *" registro "* ]]; then
  echo "== registro"
  F="2026-11-18 21:00"
  # (a) sin musica y sin tocar nada: la rocola cuenta el arranque como «se acaba de tocar»: calmada 15 s y despues vuelve
  corre reg-nada "$prog" 40 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_CIELO_CALMA="$W/reg-nada/c.txt" ROCOLA_CIELO_CALMA_XP=1
  # (b) el buscador abierto a los 8 s, sin musica, sin tocar nada: se queda calmado (con XP solo, sin musica no bajaba nunca)
  corre reg-bus "$prog" 45 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_CIELO_CALMA="$W/reg-bus/c.txt" ROCOLA_CIELO_CALMA_XP=1 ROCOLA_PULSA="8:27+38"
  # (c) con musica sonando y despues el buscador (a los 50 s): se queda calmado aunque XP ya volviera a 1; (d) lo mismo sin abrir el buscador: vuelve a 1
  corre reg-bus-musica "$prog" 76 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_CIELO_CALMA="$W/reg-bus-musica/c.txt" ROCOLA_CIELO_CALMA_XP=1 ROCOLA_PULSA="$PULSA_MUSICA,50:27+38"
  corre reg-musica "$prog" 76 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_CIELO_CALMA="$W/reg-musica/c.txt" ROCOLA_CIELO_CALMA_XP=1 ROCOLA_PULSA="$PULSA_MUSICA"
  # (e) un disco abierto (a los 32 s) sin tocar nada: la calma sigue mientras este abierto (sale solo a los 30 s)
  corre reg-disco "$prog" 70 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_CIELO_CALMA="$W/reg-disco/c.txt" ROCOLA_CIELO_CALMA_XP=1 ROCOLA_PULSA="20:45,21:45,32:13"
  # (f) con el cielo vivo apagado: la rocola corre igual y la calma de XP es la de XP
  OSTXT='cielo=0\n' corre reg-sincielo "$prog" 40 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_PULSA="8:27+38"
  espera reg-nada reg-bus reg-bus-musica reg-musica reg-disco reg-sincielo
  regi "$W/reg-nada/c.txt" "dim 0 40 0.999 1.001" > "$W/reg-nada.res" 2>&1; r=$?; si "sin musica y sin tocar nada desde que abre: dim 1 todo el rato (los primeros 15 s de arrancar no cuentan como «eligiendo»): $(cat "$W/reg-nada.res")" test $r = 0
  regi "$W/reg-bus/c.txt" "dim 12 44 0.44 0.46" "dimxp 12 44 0.999 1.001" > "$W/reg-bus.res" 2>&1; r=$?; si "buscador abierto sin musica y sin tocar 36 s: dim 0,45 todo el rato (XP solo daria 1): $(cat "$W/reg-bus.res")" test $r = 0
  regi "$W/reg-bus-musica/c.txt" "dim 60 76 0.44 0.46" "dimxp 62 76 0.999 1.001" > "$W/reg-bus-musica.res" 2>&1; r=$?; si "buscador abierto con musica y sin tocar 12 s: dim 0,45 mientras XP solo ya daria 1: $(cat "$W/reg-bus-musica.res")" test $r = 0
  regi "$W/reg-musica/c.txt" "dim 66 76 0.999 1.001" > "$W/reg-musica.res" 2>&1; r=$?; si "con musica y nadie eligiendo: dim 1 (sin cambio): $(cat "$W/reg-musica.res")" test $r = 0
  regi "$W/reg-disco/c.txt" "dim 40 60 0.44 0.46" "dimxp 50 60 0.999 1.001" > "$W/reg-disco.res" 2>&1; r=$?; si "un disco abierto sin tocar nada: dim 0,45 mientras este abierto: $(cat "$W/reg-disco.res")" test $r = 0
  si "con el cielo vivo apagado la rocola corre sin excepciones" bash -c "! grep -qiE 'excepcion|exception' '$W/reg-sincielo/salida.txt'"
fi

# ---------------------------------------------------------------- escenas
# NOMBRE FECHA HORA CAPTURAS(S:nombre,...) SEGS PULSA [VAR=valor...]: de ref y de mio
esc2() {
  local n="$1" f="$2" h="$3" caps="$4" seg="$5" pul="$6"; shift 6
  local lista="" par x; IFS=',' read -ra par <<< "$caps"
  for x in "${par[@]}"; do lista="$lista,${x%%:*}:$CAPTURAS/%P-$n-${x#*:}.png"; done; lista=${lista#,}
  lote 3; corre "ref-$n" "$REF" "$seg" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$f $h" ROCOLA_PULSA="$pul" ROCOLA_CAPTURA="${lista//%P/ref}" ROCOLA_CAPTURA_SALE=1 "$@"; sleep 1
  lote 3; corre "mio-$n" "$prog" "$seg" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$f $h" ROCOLA_PULSA="$pul" ROCOLA_CAPTURA="${lista//%P/mio}" ROCOLA_CAPTURA_SALE=1 "$@"; sleep 1
}
if [[ " $partes " == *" escenas "* ]]; then
  echo "== escenas"
  # (a) el buscador abierto de noche (la aurora; sin tocar nada 12 s) sin musica
  esc2 bus-sin 2026-11-18 21:00 "20:buscador" 30 "8:27+38"
  # (b) el buscador abierto de noche con musica sonando (la musica a los 38 s, el buscador a los 50, la captura a los 62: 12 s sin tocar)
  esc2 bus-con 2026-11-18 21:00 "62:buscador" 70 "$PULSA_MUSICA,50:27+38"
  # (c) el sol (de dia, con el buscador abierto: se ve entero en su camino), (d) la luna de sangre forzada (buscador abierto: la luna B se ve en su camino;
  # en la pared solo asoma en la raya) y (e) el anochecer (las estrellas de una en una, DN4): captura a los 20 s con el buscador abierto desde los 8 s
  esc2 sol-bus 2026-11-18 13:00 "20:buscador" 30 "8:27+38"
  esc2 sangre-bus 2026-11-18 21:00 "20:buscador" 30 "8:27+38" ROCOLA_CIELO_LUNA_TIPO=sangre
  esc2 anochecer-bus 2026-11-18 18:35 "20:buscador" 30 "8:27+38"
  # y la pared sin que nadie elija: el sol al atardecer, la luna de sangre y el anochecer, calmados (a los 10 s de arrancar, que la rocola cuenta como
  # «se acaba de tocar») y en reposo (a los 28 s)
  esc2 sol 2026-11-18 17:35 "10:calmado,28:reposo" 32 ""
  esc2 sangre 2026-11-18 21:00 "10:calmado,28:reposo" 32 "" ROCOLA_CIELO_LUNA_TIPO=sangre
  esc2 anochecer 2026-11-18 18:35 "10:calmado,28:reposo" 32 ""
  # (f) el reposo con musica de noche, sin que nadie toque (debe ser IGUAL): a los 125 s
  esc2 reposo 2026-11-18 21:00 "125:reposo" 135 "$PULSA_MUSICA"
  wait
  for n in bus-sin bus-con; do
    python3 "$G/mide.py" zona "$CAPTURAS/ref-$n-buscador.png" "$CAPTURAS/mio-$n-buscador.png" > "$W/mide-$n.txt" 2>&1; r=$?
    si "$n: el cielo con el buscador abierto es mas tenue con la calma que sin ella: $(cat "$W/mide-$n.txt")" test $r = 0
    python3 "$G/mide.py" aurora "$CAPTURAS/ref-$n-buscador.png" "$CAPTURAS/mio-$n-buscador.png" > "$W/mide-aur-$n.txt" 2>&1; r=$?
    si "$n: las lineas de la aurora G bajan MUCHO con el buscador abierto (p99 de su zona, 25 % o mas): $(cat "$W/mide-aur-$n.txt")" test $r = 0
  done
  for n in sol-bus anochecer-bus; do
    python3 "$G/mide.py" zona "$CAPTURAS/ref-$n-buscador.png" "$CAPTURAS/mio-$n-buscador.png" > "$W/mide-$n.txt" 2>&1; r=$?
    si "$n: el cielo con el buscador abierto es mas tenue con la calma que sin ella: $(cat "$W/mide-$n.txt")" test $r = 0
  done
  python3 "$G/mide.py" sangre "$CAPTURAS/ref-sangre-bus-buscador.png" "$CAPTURAS/mio-sangre-bus-buscador.png" > "$W/mide-sangre-bus.txt" 2>&1; r=$?
  si "sangre-bus: con el buscador abierto el rojo de la luna de sangre baja (menos rojo en todo lo demas): $(cat "$W/mide-sangre-bus.txt")" test $r = 0
  for n in sol sangre anochecer; do
    python3 "$G/mide.py" igual "$CAPTURAS/ref-$n-reposo.png" "$CAPTURAS/mio-$n-reposo.png" > "$W/mide-$n.txt" 2>&1; r=$?
    si "$n: en la pared en reposo (nadie elige) igual al de antes: $(cat "$W/mide-$n.txt")" test $r = 0
  done
  python3 "$G/mide.py" igual "$CAPTURAS/ref-reposo-reposo.png" "$CAPTURAS/mio-reposo-reposo.png" > "$W/mide-reposo.txt" 2>&1; r=$?
  si "reposo con musica de noche sin que nadie toque: igual al de antes: $(cat "$W/mide-reposo.txt")" test $r = 0
fi

# ---------------------------------------------------------------- igual
if [[ " $partes " == *" igual "* ]]; then
  echo "== igual"
  cinta() { local n="$1" p="$2"; shift 2; corre "$n" "$p" 70 ROCOLA_CINTA="$W/$n.cinta" ROCOLA_CINTA_CUADROS=66-67.5 ROCOLA_PULSA="$PULSA_MUSICA" "$@"; }
  F1="2026-11-18 21:00"; F2="2026-11-18 13:00"
  lote 2; cinta cin-ref-n "$REF" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F1"; lote 2; cinta cin-mio-n "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F1"
  lote 2; cinta cin-ref-d "$REF" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F2"; lote 2; cinta cin-mio-d "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F2"
  lote 2; cinta cin-ref-s "$REF" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F1" ROCOLA_CIELO_LUNA_TIPO=sangre; lote 2; cinta cin-mio-s "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F1" ROCOLA_CIELO_LUNA_TIPO=sangre
  lote 2; cinta cin-ref-x "$REF"; lote 2; cinta cin-mio-x "$prog"
  wait
  compara() { PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/cinta.py" compara "$W/$1.cinta" "$W/$2.cinta" > "$W/$2.compara" 2>&1; local r=$?; sed 's/^/   /' "$W/$2.compara"; return $r; }
  si "nadie elige, de noche con musica (la pared a los 66 s): la cinta igual a la de antes" compara cin-ref-n cin-mio-n
  si "nadie elige, de dia con musica: la cinta igual a la de antes" compara cin-ref-d cin-mio-d
  si "nadie elige, luna de sangre con musica: la cinta igual a la de antes" compara cin-ref-s cin-mio-s
  si "nadie elige, sin ROCOLA_OS (XP): la cinta igual a la de antes" compara cin-ref-x cin-mio-x
fi

echo "calma: $bien bien, $mal mal"
[ "$mal" = 0 ]
