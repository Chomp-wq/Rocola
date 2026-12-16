#!/bin/bash
# LA PRUEBA DE LA AURORA QUE VIBRA (opcion G; RocolaOs/RocolaOs.AuroraVibra.cs; FASE11_aurora-vibra.md). La rocola entera fuera de pantalla (1024x768,
# llvmpipe), sin sonido de verdad (la tarjeta con reloj), sin red, con datos INVENTADOS (datos.sh: musica sintetica que mueve las ocho bandas, 16
# artistas x 2 discos con portadas de colores y una letra en la etiqueta del MP3). Zona de la hora: America/Mexico_City.
#   bash prueba.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT; bin/Release/net10.0).  BASE: el programa de la rama principal sin este cambio (de fabrica $W/base)
#   W: la carpeta de trabajo (de fabrica /tmp/rocola-aurora-vibra); CAPTURAS (de fabrica $W/capturas); PY: brotli, numpy y pillow (de fabrica $W/py)
# partes (de fabrica todas): ganchos apagado escenas costo contraste banco suave
#   ganchos   ganchos.py TODO BIEN y g500, g501 en el manifiesto
#   apagado   APAGADO = XP: la cinta de la tarjeta (cielo/cinta.py) de la pared con musica, sin ROCOLA_OS, con aurora_vibra=0, con el cielo vivo
#             apagado (sus cuatro funciones) y aurora_vibra=1: las tres iguales a la de la rama principal; y el control (encendida): distinta
#   escenas   la pared, el escaparate y el reposo con letra, de noche (21:00), de tarde (17:30) y de dia (13:00); Muertos y Navidad (21:00); con
#             la aurora de XP (aurora_vibra=0) de pareja de cada una
#   costo     el tiempo de CPU de la rocola (usuario+sistema) con y sin la aurora que vibra, la misma escena 60 s, y lo que dice vivo.txt
#   contraste la regla 3 (hasta 0,17 de luminancia) medida de dia en la pared, el escaparate y el reposo
#   banco     rocola-xp --prueba-aurora-vibra: lo que cuesta armar la malla contra la de XP
#   suave     (4-12-2026, encargo AU) la suavidad de la aurora (aurora_suave): la orden --prueba-aurora-suave; «Como hoy» (aurora_suave=0; de fabrica es Suave)
#             IGUAL a la rama de antes (la cinta de la tarjeta, con la aurora que vibra y con la de XP); Suave y Muy suave distintas; la calma baja igual
#   suave-costo   el trabajo por cuadro (ROCOLA_CIELO_RELOJ) de cada nivel en el reposo con musica (con AOT=carpeta tambien en NativeAOT); no se corre solo
#   suave-capturas  las capturas de cada nivel a 1024x768 y a 1920x1080 (pared, reposo y escaparate) en $CAPTURAS/suave; no se corre solo
#   indices   (la 55, PG; no se corre solo) LA MALLA G CON INDICES (RocolaOs/RocolaOs.AuroraVibraIndices.cs): la orden --prueba-aurora-idx (bit a bit y el fondo de
#             la tarjeta con la lista y con los indices, con llvmpipe y con softpipe); y CINTAS DE VERDAD: la rocola de noche con musica grabada con BASE
#             (el disco abierto, el escaparate y el reposo con la aurora G, a 1280x1024 y a 1024x768) y reproducida (Pruebas/Tarjeta, el reproductor de
#             cintas) en BASE y en PROGRAMA con --indexa (cada DrawMeshAdd grande por glDrawElements), con los vertices de la memoria y del bufer, con
#             llvmpipe y con softpipe: cada cuadro con el mismo SHA-256 del fondo y los mismos contadores. REPRO: la carpeta del reproductor compilado
#             (de fabrica $W/repro: se compila si falta). SOFT_HASTA: cuadros con softpipe (de fabrica todos). IDX_TRAMOS: los segundos que se graban
#             (de fabrica 31-40,55-66,118-134). Capturas de las escenas en $CAPTURAS/indices y volcados de algunos cuadros en $W/ir-vuelca-*
#   indices-costo  (no se corre solo) el procesador del hilo de la pantalla con la lista y con los indices EN LA MISMA CORRIDA (ROCOLA_AURORA_IDX_ALTERNA=10:
#             cada 10 s el otro camino), reposo de noche con musica, 3 corridas; la mediana de cada camino
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-ganchos apagado escenas costo contraste banco suave}"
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
  if printf '%s\n' "$@" | grep -qx 'ROCOLA_OS=1'; then printf '%b' "${OSTXT-}" > "$o/datos/rocola_os.txt"; printf 'nebulosas_musica=0\n' >> "$o/datos/rocola_os.txt"; fi   # (1-12-2026) las nebulosas nuevas quitan las de XP: para comparar con XP se apagan
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$o/alsa.conf"
  local T=""; [ -n "${COSTO:-}" ] && T="python3 $G/medir.py $o/tiempo.txt"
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
  # (la rama principal sabe lo mismo del cielo vivo y de ROCOLA_CIELO_FECHA: las parejas de cada caso corren igual, con la misma hora)
  OSTXT='' cinta xpbase "$BASE"; OSTXT='' cinta mio-sin "$prog"; espera xpbase mio-sin
  # (30-11-2026, A10) la luna en su camino real y el vidrio que desenfoca (4 nucleos o mas) vienen encendidos de fabrica: para comparar con la rama de antes, luna_camino=0 (con la marca) y ROCOLA_EQUIPO_HOLGADO=0
  # (1-12-2026) y vidrio=0 en las dos: desde la revision grafica del 30-11-2026 el filo de las pastillas de vidrio (VI3) solo se dibuja donde XP pinta la
  # pastilla, asi que con el vidrio puesto las rayas de este programa ya no son las de la rama de antes (color medio 137/106/205 frente a 151/128/211, fijo:
  # no era la carga de la maquina); con el vidrio apagado en las dos, IGUALES. Lo que esta escena comprueba es la aurora, no el vidrio.
  # (4-12-2026, la calma de sistema-49) con el cielo vivo, un boton tocado hace menos de 15 s calma tambien la de XP SIN musica (la regla 5 que pidio el
  # dueno); las monedas de PULSA_MUSICA caen a los 20 y 21 s y la cinta es de los 30 s: la rama de antes no se calmaba y esta si. Lo que esta pareja
  # comprueba es la aurora apagada, no la calma: las monedas van a los 8 y 9 s (a los 30 s ya nadie elige; en las dos igual)
  OSTXT='aurora_vibra=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\nluna_camino=0\nluna_real=0\nvidrio_luna_encendidos=1\nvidrio=0\n' cinta bcielo "$BASE" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_EQUIPO_HOLGADO=0 ROCOLA_PULSA="8:45,9:45"
  OSTXT='aurora_vibra=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\nluna_camino=0\nluna_real=0\nvidrio_luna_encendidos=1\nvidrio=0\n' cinta mio-apagada "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_EQUIPO_HOLGADO=0 ROCOLA_PULSA="8:45,9:45"
  espera bcielo mio-apagada
  OSTXT='cielo=0\nfiestas=0\nclima=0\nvidrio=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n' cinta bsincielo "$BASE" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F"
  OSTXT='cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=1\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n' cinta mio-sincielo "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F"
  espera bsincielo mio-sincielo
  OSTXT='aurora_vibra=1\n' cinta control "$prog" ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F"; espera control
  compara() { PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/cinta.py" compara "$W/$1.cinta" "$W/$2.cinta" > "$W/$2.compara" 2>&1; local r=$?; sed 's/^/   /' "$W/$2.compara"; return $r; }
  si "APAGADO = XP (sin ROCOLA_OS): la cinta de la pared con musica igual a la de la rama principal" compara xpbase mio-sin
  si "APAGADO = XP (aurora_vibra=0, cielo vivo encendido): igual a la de la rama principal con el cielo vivo" compara bcielo mio-apagada
  si "APAGADO = XP (aurora_vibra=1 pero el cielo vivo apagado): igual a la de la rama principal con el cielo vivo apagado" compara bsincielo mio-sincielo
  compara mio-apagada control; r=$?
  si "el control (aurora_vibra=1, cielo vivo encendido): la cinta SI cambia frente a la apagada" test $r = 1
  si "sin ROCOLA_OS no se escribe nada de Rocola OS (salvo la bitacora del sonido, que va sin ROCOLA_OS desde el 28-11-2026: nada del cielo en ella)" bash -c "[ ! -e '$W/mio-sin/datos/rocola_os.txt' ] && ! grep -qE '\\[(cielo|fiestas|clima|vidrio|aurora_vibra|letra_cielo)\\]' '$W/mio-sin/datos/rocola_os_bitacora.txt' 2>/dev/null"
fi

# ---------------------------------------------------------------- escenas
HORAS="noche:21:00 tarde:17:30 dia:13:00"
# con SOLO_G=1 no se repiten las corridas de la aurora de XP cuyas capturas ya estan (no cambian con este programa)
ya() { [ -n "${SOLO_G:-}" ] && [ -f "$CAPTURAS/reposo-$1.png" ]; }
escena() {   # NOMBRE FECHA HORA [aurora_vibra]: la pared con musica a los 56 y 60 s, el escaparate a los 85 s y el reposo con letra a los 125 s
  local n="$1" f="$2" h="$3" v="${4:-1}"
  OSTXT="aurora_vibra=$v\n" corre "$n" "$prog" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$f $h" ROCOLA_PULSA="$PULSA_MUSICA" \
    ROCOLA_CAPTURA="47:$CAPTURAS/pared-$n.png,54:$CAPTURAS/pared2-$n.png,125:$CAPTURAS/reposo-$n.png" ROCOLA_CAPTURA_SALE=1
}
escena_atraccion() {   # NOMBRE FECHA HORA [aurora_vibra]: el escaparate (la atraccion) sin tocar nada, con musica en la cola
  local n="$1" f="$2" h="$3" v="${4:-1}"
  OSTXT="aurora_vibra=$v\n" corre "$n" "$prog" 100 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$f $h" ROCOLA_PULSA="20:45,21:45,32:13,38:13,44:27" \
    ROCOLA_CAPTURA="58:$CAPTURAS/escaparate-$n.png,64:$CAPTURAS/escaparate2-$n.png" ROCOLA_CAPTURA_SALE=1
}
if [[ " $partes " == *" escenas "* ]]; then
  echo "== escenas"
  for x in $HORAS; do
    k=${x%%:*}; h=${x#*:}
    lote 3; escena "$k-g" 2026-11-18 "$h" 1; sleep 1
    ya "$k-xp" || { lote 3; escena "$k-xp" 2026-11-18 "$h" 0; sleep 1; }
  done
  lote 3; escena "muertos-g" 2026-11-01 21:00 1; sleep 1
  lote 3; escena "navidad-g" 2026-12-25 21:00 1; sleep 1
  ya muertos-xp || { lote 3; escena "muertos-xp" 2026-11-01 21:00 0; sleep 1; }
  ya navidad-xp || { lote 3; escena "navidad-xp" 2026-12-25 21:00 0; sleep 1; }
  lote 3; escena_atraccion "esc-noche-g" 2026-11-18 21:00 1; sleep 1
  { [ -n "${SOLO_G:-}" ] && [ -f "$CAPTURAS/escaparate-esc-noche-xp.png" ]; } || { lote 3; escena_atraccion "esc-noche-xp" 2026-11-18 21:00 0; sleep 1; }
  lote 3; escena_atraccion "esc-navidad-g" 2026-12-25 21:00 1; sleep 1
  lote 3; escena_atraccion "esc-dia-g" 2026-11-18 13:00 1; sleep 1
  lote 3; escena_atraccion "esc-dia-xp" 2026-11-18 13:00 0; sleep 1
  lote 3; escena_atraccion "esc-muertos-g" 2026-11-01 21:00 1; sleep 1
  lote 3; escena_atraccion "esc-muertos-xp" 2026-11-01 21:00 0; sleep 1
  lote 3; escena_atraccion "esc-navidad-xp" 2026-12-25 21:00 0; sleep 1
  wait
  for k in noche tarde dia muertos navidad; do
    for v in g xp; do
      ok=1; [ -f "$CAPTURAS/pared-$k-$v.png" ] && [ -f "$CAPTURAS/reposo-$k-$v.png" ] || ok=0
      si "$k ($v): la pared con musica y el reposo con letra capturados" test $ok = 1
    done
  done
  for k in esc-noche-g esc-noche-xp esc-navidad-g; do si "$k: el escaparate capturado" test -f "$CAPTURAS/escaparate-$k.png"; done
  si "la bitacora dice que la aurora que vibra va (noche-g)" bash -c "grep -q 'aurora_vibra' '$W/noche-g/datos/rocola_os_bitacora.txt'"
  si "la bitacora de la corrida con G dice la primera malla y a las 200 el tiempo medio de armarlas" bash -c "grep -q '\[aurora_vibra\] la primera malla de G' '$W/noche-g/datos/rocola_os_bitacora.txt' && grep -q '\[aurora_vibra\] armadas 200 mallas' '$W/noche-g/datos/rocola_os_bitacora.txt'"
  si "la bitacora de la corrida con la de XP (aurora_vibra=0) no dice nada de la aurora que vibra" bash -c "! grep -q 'primera malla de G' '$W/noche-xp/datos/rocola_os_bitacora.txt'"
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
  echo "   bitacora (G): $(grep -h '\[aurora_vibra\]' "$W/costo-g/datos/rocola_os_bitacora.txt" 2>/dev/null | cut -d']' -f2- | tr '\n' ';')"
  si "el costo se midio (los dos tiempos)" test -n "$cg" -a -n "$cx"
fi

# ---------------------------------------------------------------- contraste (regla 3)
contraste() { PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/contraste.py" "$@"; }
if [[ " $partes " == *" contraste "* ]]; then
  echo "== contraste (de dia, 13:00, sin la letra del cielo: el texto blanco de la letra no es cielo; con G y con la aurora de XP de pareja)"
  for v in 1 0; do
    lote 3; OSTXT="aurora_vibra=$v\nletra_cielo=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" corre ctr-$v "$prog" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 13:00" ROCOLA_PULSA="$PULSA_MUSICA" \
      ROCOLA_CAPTURA="52:$CAPTURAS/ctr-pared-$v.png,125:$CAPTURAS/ctr-reposo-$v.png" ROCOLA_CAPTURA_SALE=1; sleep 1
    lote 3; OSTXT="aurora_vibra=$v\nletra_cielo=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" corre ctr-esc-$v "$prog" 70 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 13:00" ROCOLA_CAPTURA="58:$CAPTURAS/ctr-escaparate-$v.png" ROCOLA_CAPTURA_SALE=1; sleep 1
  done
  wait
  for v in 1 0; do
    n=$([ $v = 1 ] && echo "con G" || echo "con la aurora de XP")
    f=$CAPTURAS/ctr-pared-$v.png
    if [ -f "$f" ]; then contraste "$f" 0,0,1024,100 0,90,260,290 760,100,960,270 > "$W/contraste-pared-$v.txt" 2>&1; si "regla 3 en la pared a las 13:00 ($n): $(cat "$W/contraste-pared-$v.txt")" contiene "$W/contraste-pared-$v.txt" "regla 3 (<= 0,17): BIEN"
    else si "la captura de la pared de dia ($n)" false; fi
    f=$CAPTURAS/ctr-escaparate-$v.png
    if [ -f "$f" ]; then
      contraste "$f" --solo 560,560,1000,650 > "$W/contraste-escaparate-$v.txt" 2>&1; si "regla 3 en el escaparate a las 13:00 ($n): $(cat "$W/contraste-escaparate-$v.txt")" contiene "$W/contraste-escaparate-$v.txt" "regla 3 (<= 0,17): BIEN"
      contraste "$f" --solo 150,600,900,660 > "$W/contraste-escaparate2-$v.txt" 2>&1; si "regla 3 en el escaparate, franja del horizonte, a las 13:00 ($n): $(cat "$W/contraste-escaparate2-$v.txt")" contiene "$W/contraste-escaparate2-$v.txt" "regla 3 (<= 0,17): BIEN"
    else si "la captura del escaparate de dia ($n)" false; fi
    f=$CAPTURAS/ctr-reposo-$v.png
    if [ -f "$f" ]; then contraste "$f" --hasta 0.668 --solo 0,100,1024,513 > "$W/contraste-reposo-$v.txt" 2>&1; si "regla 3 en el reposo a las 13:00 ($n): $(cat "$W/contraste-reposo-$v.txt")" contiene "$W/contraste-reposo-$v.txt" "regla 3 (<= 0,17): BIEN"
    else si "la captura del reposo de dia ($n)" false; fi
  done
fi

# ---------------------------------------------------------------- piso: el piso mojado del clima con la aurora que vibra
if [[ " $partes " == *" piso "* ]]; then
  echo "== piso (lluvia de noche: el reflejo de la aurora como piso mojado, con G y con la aurora de XP)"
  for v in 1 0; do
    lote 2; OSTXT="aurora_vibra=$v\nletra_cielo=0\n" corre piso-$v "$prog" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_CLIMA="tormenta,100,9,35,240,15" ROCOLA_PULSA="$PULSA_MUSICA" \
      ROCOLA_CAPTURA="125:$CAPTURAS/piso-reposo-$v.png" ROCOLA_CAPTURA_SALE=1; sleep 1
    lote 2; OSTXT="aurora_vibra=$v\n" corre piso-esc-$v "$prog" 75 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_CLIMA="tormenta,100,9,35,240,15" ROCOLA_CAPTURA="60:$CAPTURAS/piso-escaparate-$v.png" ROCOLA_CAPTURA_SALE=1; sleep 1
  done
  wait
  for v in 1 0; do si "piso mojado: capturas con aurora_vibra=$v" test -f "$CAPTURAS/piso-reposo-$v.png" -a -f "$CAPTURAS/piso-escaparate-$v.png"; done
fi

if [[ " $partes " == *" banco "* ]]; then
  echo "== banco"
  ROCOLA_PANTALLA=fuera:64x64 $(rx "$prog") --prueba-aurora-vibra 2>&1 | tee "$W/banco.txt" | sed 's/^/   /'
  si "el banco corre" grep -q "XP (relleno" "$W/banco.txt"
fi

# ---------------------------------------------------------------- suave (la suavidad de la aurora, encargo AU de la 49)
if [[ " $partes " == *" suave "* ]]; then
  echo "== suave"
  ROCOLA_OS=1 ROCOLA_DATOS=$(mktemp -d) ROCOLA_PANTALLA=fuera:64x64 $(rx "$prog") --prueba-aurora-suave > "$W/suave-orden.txt" 2>&1
  si "la orden --prueba-aurora-suave: $(tail -1 "$W/suave-orden.txt")" grep -qE '^[0-9]+ BIEN, 0 MAL$' "$W/suave-orden.txt"
  F="2026-11-18 21:00"
  scinta() { local n="$1" p="$2"; shift 2; corre "$n" "$p" 40 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_CINTA="$W/$n.cinta" ROCOLA_CINTA_CUADROS=30-31.5 ROCOLA_PULSA="8:45,9:45" "$@"; }
  compara() { PYTHONPATH="$PY" python3 "$XP/Pruebas/RocolaOs/cielo/cinta.py" compara "$W/$1.cinta" "$W/$2.cinta" > "$W/$2.compara" 2>&1; local r=$?; sed 's/^/   /' "$W/$2.compara"; return $r; }
  # (los mismos ajustes en las dos: la luna en su camino y el vidrio como en las demas escenas de comparacion; lo unico que cambia es el programa y la clave)
  BASEOS='luna_camino=0\nluna_real=0\nvidrio_luna_encendidos=1\nvidrio=0\n'
  # (5-12-2026) las de la rama de antes con aurora_suave=0: si BASE ya trae la aurora suave (de fabrica «Suave») asi sale la de antes; si no la trae, no hace nada
  lote 3; OSTXT="${BASEOS}aurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" scinta sb-ref "$BASE" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="$BASEOS" scinta sb-mio "$prog" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="${BASEOS}aurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" scinta sb-mio0 "$prog" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="${BASEOS}aurora_suave=1\n" scinta sb-mio1 "$prog" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="${BASEOS}aurora_suave=2\n" scinta sb-mio2 "$prog" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="${BASEOS}aurora_vibra=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" scinta sx-ref "$BASE" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="${BASEOS}aurora_vibra=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" scinta sx-mio "$prog" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="${BASEOS}aurora_vibra=0\naurora_suave=2\n" scinta sx-mio2 "$prog" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="${BASEOS}aurora_suave=2\ncielo=0\nfiestas=0\nclima=0\nvidrio=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" scinta sc-mio2 "$prog" ROCOLA_EQUIPO_HOLGADO=0; sleep 1
  lote 3; OSTXT="cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_suave=0\naurora_dia=0\nfiesta_dia=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n" scinta sc-ref "$BASE"; sleep 1
  wait
  # (4-12-2026: de fabrica ya es «Suave», decision del dueno: sin la clave la cinta cambia como con aurora_suave=1)
  compara sb-ref sb-mio; r=$?; si "DE FABRICA (sin la clave) es Suave: la cinta SI cambia frente a la de antes" bash -c "! grep -q 'DrawMeshAdd.*(100 % comunes)' '$W/sb-mio.compara'"
  si "COMO HOY (aurora_suave=0): igual a la de la rama de antes" compara sb-ref sb-mio0
  compara sb-ref sb-mio1; r=$?; si "Suave (aurora_suave=1): la cinta SI cambia frente a la de antes" bash -c "! grep -q 'DrawMeshAdd.*(100 % comunes)' '$W/sb-mio1.compara'"
  compara sb-ref sb-mio2; r=$?; si "Muy suave (aurora_suave=2): la cinta SI cambia frente a la de antes" bash -c "! grep -q 'DrawMeshAdd.*(100 % comunes)' '$W/sb-mio2.compara'"
  si "COMO HOY (aurora_suave=0) con la aurora de XP (aurora_vibra=0): igual a la de la rama de antes (el relleno, el filo y la raya de XP)" compara sx-ref sx-mio
  compara sx-ref sx-mio2; r=$?; si "Muy suave con la aurora de XP (aurora_vibra=0): la cinta SI cambia" test $r = 1
  si "con el cielo vivo apagado la clave no hace nada (aurora_suave=2 con cielo=0): igual a la rama de antes" compara sc-ref sc-mio2
  for n in sb-mio1 sb-mio2 sx-mio2; do si "$n: la bitacora no apunta ningun fallo del dibujo ni del cielo" bash -c "! grep -iE 'excepcion|exception|fallo|error' '$W/$n/datos/rocola_os_bitacora.txt' | grep -qv 'clima'"; done
fi
if [[ " $partes " == *" suave-costo "* ]]; then
  echo "== suave-costo (el trabajo de cada cuadro, reposo con musica de noche, 70 s; p50/p95/p99/max en ms de esta maquina)"
  for v in jit${AOT:+ aot}; do
    for k in 0 1 2; do
      p="$prog"; [ $v = aot ] && p="aot:$AOT"
      lote 1; OSTXT="aurora_suave=$k\n" corre "costo-$v-$k" "$p" 70 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="$PULSA_MUSICA" ROCOLA_CIELO_RELOJ="$W/costo-$v-$k.reloj"; espera "costo-$v-$k"
      echo "   $v nivel $k: $(cat "$W/costo-$v-$k.reloj" 2>/dev/null)"
      si "$v nivel $k: el reloj midio cuadros" grep -q 'cuadros=' "$W/costo-$v-$k.reloj"
    done
  done
fi
if [[ " $partes " == *" suave-capturas "* ]]; then
  echo "== suave-capturas (a $CAPTURAS/suave)"
  mkdir -p "$CAPTURAS/suave"
  for res in 1024x768 1920x1080; do
    for k in 0 1 2; do
      lote 3; OSTXT="aurora_suave=$k\nletra_cielo=0\n" corre "cap-$res-$k" "$prog" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="$PULSA_MUSICA" ROCOLA_PANTALLA=fuera:$res \
        ROCOLA_CAPTURA="47:$CAPTURAS/suave/pared-$res-$k.png,125:$CAPTURAS/suave/reposo-$res-$k.png" ROCOLA_CAPTURA_SALE=1; sleep 1
      lote 3; OSTXT="aurora_suave=$k\n" corre "cape-$res-$k" "$prog" 100 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="20:45,21:45,32:13,38:13,44:27" ROCOLA_PANTALLA=fuera:$res \
        ROCOLA_CAPTURA="58:$CAPTURAS/suave/escaparate-$res-$k.png" ROCOLA_CAPTURA_SALE=1; sleep 1
    done
  done
  wait
  for res in 1024x768 1920x1080; do for k in 0 1 2; do si "capturas de $res, nivel $k" test -f "$CAPTURAS/suave/pared-$res-$k.png" -a -f "$CAPTURAS/suave/reposo-$res-$k.png" -a -f "$CAPTURAS/suave/escaparate-$res-$k.png"; done; done
fi
if [[ " $partes " == *" suave-extra "* ]]; then
  echo "== suave-extra (a $CAPTURAS/suave: la calma con el buscador abierto y una fiesta, cada nivel, 1024x768)"
  mkdir -p "$CAPTURAS/suave"
  for k in 0 1 2; do
    lote 3; OSTXT="aurora_suave=$k\nletra_cielo=0\n" corre "capb-$k" "$prog" 120 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="$PULSA_MUSICA,50:27+38" \
      ROCOLA_CAPTURA="100:$CAPTURAS/suave/buscador-1024x768-$k.png" ROCOLA_CAPTURA_SALE=1; sleep 1
    lote 3; OSTXT="aurora_suave=$k\nletra_cielo=0\n" corre "capm-$k" "$prog" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-01 21:00" ROCOLA_PULSA="$PULSA_MUSICA" \
      ROCOLA_CAPTURA="125:$CAPTURAS/suave/muertos-1024x768-$k.png" ROCOLA_CAPTURA_SALE=1; sleep 1
  done
  wait
  for k in 0 1 2; do si "capturas extra, nivel $k" test -f "$CAPTURAS/suave/buscador-1024x768-$k.png" -a -f "$CAPTURAS/suave/muertos-1024x768-$k.png"; done
fi
# ---------------------------------------------------------------- indices (la 55, PG)
if [[ " $partes " == *" indices "* ]]; then
  echo "== indices"
  for drv in llvmpipe softpipe; do
    GALLIUM_DRIVER=$drv ROCOLA_PANTALLA=fuera:64x64 $(rx "$prog") --prueba-aurora-idx gl > "$W/idx-orden-$drv.txt" 2>&1
    GALLIUM_DRIVER=$drv ROCOLA_PANTALLA=fuera:64x64 $(rx "$prog") --prueba-aurora-idx gl 1024x768 > "$W/idx-orden-$drv-1024.txt" 2>&1
    si "la orden --prueba-aurora-idx gl con $drv (1280x1024): $(tail -1 "$W/idx-orden-$drv.txt")" grep -q ' 0 mal$' "$W/idx-orden-$drv.txt"
    si "la orden --prueba-aurora-idx gl con $drv (1024x768): $(tail -1 "$W/idx-orden-$drv-1024.txt")" grep -q ' 0 mal$' "$W/idx-orden-$drv-1024.txt"
  done
  grep -E '^(BIEN|MAL)' "$W/idx-orden-llvmpipe.txt" | sed 's/^/   /'
  REPRO=${REPRO:-$W/repro}
  [ -f "$REPRO/reproductor-cintas.dll" ] || dotnet build "$XP/Pruebas/Tarjeta/ReproductorCintas.csproj" -c Release -nologo -v q -o "$REPRO" > "$W/repro-compila.txt" 2>&1
  si "el reproductor de cintas compilado" test -f "$REPRO/reproductor-cintas.dll"
  mkdir -p "$CAPTURAS/indices"
  F="2026-11-18 21:00"
  # (el disco abierto a los 34 s, el escaparate a los 58 s y el reposo con la letra y la aurora G a los 125 s; vidrio=0: lo que se compara es la tarjeta)
  for res in 1280x1024 1024x768; do
    lote 2; OSTXT='aurora_vibra=1\n' corre "ic-$res" "$BASE" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_PULSA="$PULSA_MUSICA" ROCOLA_PANTALLA=fuera:$res \
      ROCOLA_CINTA="$W/ic-$res.cinta" ROCOLA_CINTA_CUADROS="${IDX_TRAMOS:-31-40,55-66,118-134}" \
      ROCOLA_CAPTURA="34:$CAPTURAS/indices/disco-$res-base.png,58:$CAPTURAS/indices/escaparate-$res-base.png,125:$CAPTURAS/indices/reposo-$res-base.png" ROCOLA_CAPTURA_SALE=1; sleep 1
    lote 2; OSTXT='aurora_vibra=1\n' corre "icap-$res" "$prog" 135 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="$F" ROCOLA_PULSA="$PULSA_MUSICA" ROCOLA_PANTALLA=fuera:$res \
      ROCOLA_CAPTURA="34:$CAPTURAS/indices/disco-$res-mio.png,58:$CAPTURAS/indices/escaparate-$res-mio.png,125:$CAPTURAS/indices/reposo-$res-mio.png" ROCOLA_CAPTURA_SALE=1; sleep 1
  done
  wait
  for res in 1280x1024 1024x768; do
    si "$res: la cinta de BASE grabada (el disco, el escaparate y el reposo de noche con musica)" test -s "$W/ic-$res.cinta"
    si "$res: el programa nuevo con la rocola entera dibuja la malla G con indices (vivo.txt: camino=indices, con_indices > 0, con_lista = 0)" \
      bash -c "grep -q 'camino=indices' '$W/icap-$res/run/rocola-vivo.txt' && grep -qE 'con_indices=[1-9]' '$W/icap-$res/run/rocola-vivo.txt' && grep -q 'con_lista=0 ' '$W/icap-$res/run/rocola-vivo.txt'"
    si "$res: la bitacora no dice que la malla con indices fallo" bash -c "! grep -q 'malla con indices fallo' '$W/icap-$res/datos/rocola_os_bitacora.txt'"
    for drv in llvmpipe softpipe; do
      h=""; [ $drv = softpipe ] && [ -n "${SOFT_HASTA:-}" ] && h="--hasta $SOFT_HASTA"
      for modo in 1 2; do
        k="$res-$drv-$modo"
        GALLIUM_DRIVER=$drv dotnet "$REPRO/reproductor-cintas.dll" --programa "$BASE" --cinta "$W/ic-$res.cinta" --sale "$W/ir-base-$k.txt" --modo-vertices $modo $h > "$W/ir-base-$k.salida" 2>&1
        # (lo que hace el programa: SOLO la malla G va con indices -los DrawMeshAdd de 1000 triangulos o mas: la G tiene 6 960 a 1024 px y 8 640 a 1280 px-)
        GALLIUM_DRIVER=$drv dotnet "$REPRO/reproductor-cintas.dll" --programa "$prog" --cinta "$W/ic-$res.cinta" --sale "$W/ir-idx-$k.txt" --modo-vertices $modo --indexa-min 1000 $h \
          $([ $modo = 1 ] && echo "--vuelca 2,8,16,24,32,40,48,56 $W/ir-vuelca-$k") > "$W/ir-idx-$k.salida" 2>&1
        n=$(grep -c '^cuadro ' "$W/ir-base-$k.txt" 2>/dev/null); ix=$(grep -o 'indexa: [0-9]* DrawMeshAdd por indices, [0-9]* que el programa nego' "$W/ir-idx-$k.salida")
        usado=0; grep -qE 'indexa: [1-9][0-9]* DrawMeshAdd por indices, 0 que' "$W/ir-idx-$k.salida" && usado=1
        # lo que no son cuadros (texturas, llamadas por metodo...) siempre igual; los cuadros distintos, si los hay, se vuelcan y se miden
        mismo=0; cmp -s <(grep -v '^cuadro ' "$W/ir-base-$k.txt") <(grep -v '^cuadro ' "$W/ir-idx-$k.txt") && mismo=1
        dif=$(diff "$W/ir-base-$k.txt" "$W/ir-idx-$k.txt" | grep '^< cuadro' | awk '{print $3}' | tr '\n' ',' | sed 's/,$//')
        cont=1; diff <(grep '^cuadro ' "$W/ir-base-$k.txt" | sed 's/ sha=[0-9A-F]*//') <(grep '^cuadro ' "$W/ir-idx-$k.txt" | sed 's/ sha=[0-9A-F]*//') > /dev/null || cont=0
        if [ $drv = softpipe ]; then
          si "$k: $n cuadros de la cinta reproducidos con BASE (glDrawArrays) y con PROGRAMA, la malla G por glDrawElements ($ix): IGUALES BYTE A BYTE (el SHA-256 del fondo de cada cuadro y sus contadores)" \
            bash -c "[ ${n:-0} -gt 0 ] && [ $usado = 1 ] && cmp -s '$W/ir-base-$k.txt' '$W/ir-idx-$k.txt'"
        else
          # llvmpipe (no esta en el sistema del bar: solo r600 y softpipe) arma con LLVM el camino de los vertices con indices aparte del de sin indices:
          # en algun cuadro suelto sale 1 de diferencia en un byte (ver el informe del encargo PG). Se mide: que sea eso y no mas.
          peor=0; bytes=0
          if [ -n "$dif" ]; then
            rm -rf "$W/irv-b-$k" "$W/irv-i-$k"
            GALLIUM_DRIVER=$drv dotnet "$REPRO/reproductor-cintas.dll" --programa "$BASE" --cinta "$W/ic-$res.cinta" --sale /dev/null --modo-vertices $modo --vuelca "$dif" "$W/irv-b-$k" > /dev/null 2>&1
            GALLIUM_DRIVER=$drv dotnet "$REPRO/reproductor-cintas.dll" --programa "$prog" --cinta "$W/ic-$res.cinta" --sale /dev/null --modo-vertices $modo --indexa-min 1000 --vuelca "$dif" "$W/irv-i-$k" > /dev/null 2>&1
            dotnet "$REPRO/reproductor-cintas.dll" --compara "$W/irv-b-$k" "$W/irv-i-$k" > "$W/irv-$k.txt" 2>&1
            peor=$(grep -o 'el mayor [0-9]*' "$W/irv-$k.txt" | awk '{print $3}' | sort -n | tail -1); bytes=$(grep -o '^[^:]*: [0-9]* bytes distintos' "$W/irv-$k.txt" | awk '{print $2}' | sort -n | tail -1)
            sed 's/^/   /' "$W/irv-$k.txt"
          fi
          si "$k: $n cuadros con BASE y con PROGRAMA, la malla G por glDrawElements ($ix): iguales salvo los cuadros ${dif:-(ninguno)} con a lo mas ${bytes:-0} bytes que se llevan ${peor:-0} (los contadores y lo demas, iguales)" \
            bash -c "[ ${n:-0} -gt 0 ] && [ $usado = 1 ] && [ $mismo = 1 ] && [ $cont = 1 ] && [ ${peor:-0} -le 1 ] && [ ${bytes:-0} -le 64 ]"
        fi
      done
    done
    # (con softpipe, ademas, TODAS las mallas sumando luz de 64 triangulos o mas por glDrawElements: la bruma, el reflejo, las nubes... igual byte a byte)
    k="$res-softpipe-todas"
    GALLIUM_DRIVER=softpipe dotnet "$REPRO/reproductor-cintas.dll" --programa "$prog" --cinta "$W/ic-$res.cinta" --sale "$W/ir-idx-$k.txt" --modo-vertices 1 --indexa ${SOFT_HASTA:+--hasta $SOFT_HASTA} > "$W/ir-idx-$k.salida" 2>&1
    si "$res: con softpipe TODAS las mallas sumando luz de 64 triangulos o mas por glDrawElements ($(grep -o 'por triangulos.*' "$W/ir-idx-$k.salida")): igual byte a byte a BASE" \
      cmp -s "$W/ir-base-$res-softpipe-1.txt" "$W/ir-idx-$k.txt"
  done
fi
if [[ " $partes " == *" indices-costo "* ]]; then
  echo "== indices-costo (reposo de noche con musica; cada 10 s el otro camino; el procesador del hilo de la pantalla por cuadro, de 100 s en adelante)"
  for r in 1 2 3; do
    lote 1; OSTXT='aurora_vibra=1\n' corre "icosto-$r" "$prog" 260 ROCOLA_OS=1 ROCOLA_CIELO_FECHA="2026-11-18 21:00" ROCOLA_PULSA="$PULSA_MUSICA" ROCOLA_PANTALLA=fuera:${COSTO_RES:-1280x1024} ROCOLA_AURORA_IDX_ALTERNA=10; espera "icosto-$r"
  done
  python3 - "$W" <<'PYEOF'
import re, statistics, sys
w = sys.argv[1]; med = {"lista": [], "indices": []}
for r in (1, 2, 3):
    try: ls = [l for l in open("%s/icosto-%d/datos/rocola_os_bitacora.txt" % (w, r), encoding="utf-8", errors="replace") if "(alterna)" in l]
    except OSError: continue
    v = {"lista": [], "indices": []}
    for l in ls[10:]:   # (los primeros 100 s: arranque, monedas, el disco y la pared)
        m = re.search(r"camino=(\w+) cuadros=(\d+) cpu_pantalla_ms=([\d.]+) ms_por_cuadro=([\d.]+)", l)
        if m: v[m.group(1)].append(float(m.group(4)))
    print("   corrida %d: lista %s | indices %s" % (r, " ".join("%.2f" % x for x in v["lista"]), " ".join("%.2f" % x for x in v["indices"])))
    for k in v:
        if v[k]: med[k].append(statistics.median(v[k]))
if med["lista"] and med["indices"]:
    a, b = statistics.median(med["lista"]), statistics.median(med["indices"])
    print("   MEDIANA de %d corridas: el hilo de la pantalla %.3f ms por cuadro con la lista, %.3f con los indices (%+.1f %%; aqui llvmpipe sombrea los vertices en este hilo: no se pasa al A4)" % (len(med["lista"]), a, b, 100 * (b - a) / a))
PYEOF
fi
echo "== $bien bien, $mal mal"
[ "$mal" = 0 ]
