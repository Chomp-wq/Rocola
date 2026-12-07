#!/bin/bash
# LA PRUEBA DEL VIGILANTE DE LA MEMORIA Y DE LOS CUELGUES CON LA ROCOLA DE VERDAD (7-12-2026, version 53). Lo del lanzador con una rocola
# falsa (cada nivel de memoria, los cuelgues, el boton) esta en sistema/rocola/Pruebas/Lanzador (casos sana, memoria, cuelgue, boton2); aqui
# va lo que solo el programa de verdad puede decir:
#   latido    rocola-xp sola, fuera de pantalla: con ROCOLA_LANZADOR=1 escribe «PID N» en /run/rocola-latido y N avanza (cada 5 s, desde el bucle
#             de la pantalla: RocolaOs/RocolaOs.Vigilante.cs y Nativo/PantallaRocola.cs), tambien SIN ROCOLA_OS (el arranque seguro); parada
#             (SIGSTOP) deja de avanzar y al seguir avanza otra vez; sin ROCOLA_LANZADOR no escribe nada; encima del «0» que deja el lanzador,
#             sin agrandar el archivo
#   lanzador  /usr/bin/rocola DE VERDAD (el del repositorio) con rocola-xp de verdad, en su propio espacio de procesos: 2 monedas, una cancion
#             sonando y dos en la cola; despues (1) la memoria AL BORDE (un /proc/meminfo fingido): el vigilante la reabre por SIGUSR1 y los
#             creditos, la cola y lo que suena siguen; (2) COLGADA (SIGSTOP): el vigilante la corta con SIGKILL y lo mismo sigue (la regla
#             del 20-11-2026: conserva y reanuda); (3) con todo normal, 40 s sin que el vigilante haga nada
#   bash prueba.sh PROGRAMA [partes]     PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   W: la carpeta de trabajo (por defecto /root/rocola-trabajo/v53/R/w-vigilante); DATOS0: los datos de partida (6 canciones de 20 s);
#   BUSYBOX: el BusyBox del sistema compilado para esta maquina (el lanzador corre con su ash y sus applets, como en la rocola)
# TODO DENTRO DE UN ESPACIO DE PROCESOS APARTE (unshare -p): el lanzador y su vigilante matan procesos (kill, killall) y la maquina de pruebas
# la comparten otros
if [ -z "${VIG_NS:-}" ]; then VIG_NS=1 exec unshare -p -f --mount-proc bash "$0" "$@"; fi
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-latido lanzador}"
W=${W:-/root/rocola-trabajo/v53/R/w-vigilante}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
BUSYBOX=${BUSYBOX:-/root/rocola-trabajo/bb48/bin/busybox}
if [ "${prog#aot:}" != "$prog" ]; then RX="$(cd "${prog#aot:}" && pwd)/rocola-xp"; RXA=; else RX=dotnet; RXA="$(cd "$prog" && pwd)/rocola-xp.dll"; fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
valor() { sed -n "s/^$2=//p" "$1" 2>/dev/null | tr -d '\r' | head -1; }
hasta() { local i n="$1"; shift; for i in $(seq 1 $(( n * 5 ))); do "$@" && return 0; sleep 0.2; done; return 1; }
lado() { cut -d' ' -f"$2" "$1" 2>/dev/null; }
ENVRED="ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7"

# ---------------------------------------------------------------- el latido de rocola-xp sola
if [[ " $partes " == *" latido "* ]]; then
  echo "== latido"
  abre() {   # abre NOMBRE [VAR=valor...]: rocola-xp fuera de pantalla (90 s como mucho)
    local n="$1"; shift
    local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"; cp -r "$DATOS0"/. "$o/datos"/; printf 'spotify=0\n' > "$o/datos/rocola_os.txt"
    [ -n "${ANTES_RUN:-}" ] && ( cd "$o/run" && eval "$ANTES_RUN" )
    ( cd "$o/datos" && exec env $ENVRED ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 "$@" \
        timeout 90 $RX $RXA > "$o/salida.txt" 2>&1 ) &
    echo $! > "$o/pid"
  }
  pidxp() { pgrep -f "rocola-xp" | while read -r p; do case "$(tr "\\0" " " < "/proc/$p/cmdline")" in timeout*|*prueba.sh*) ;; *rocola-xp*) echo "$p" ;; esac; done | head -1; }   # (una sola rocola a la vez en esta parte)
  # 1. con el lanzador (ROCOLA_LANZADOR=1) y con Rocola OS
  ANTES_RUN="printf '%-31s\\n' 0 > rocola-latido" abre conos ROCOLA_OS=1 ROCOLA_LANZADOR=1
  L="$W/conos/run/rocola-latido"
  hasta 60 bash -c "[ \"\$(cut -d' ' -f1 '$L')\" != 0 ]"
  p=$(pidxp conos)
  si "late: /run/rocola-latido lleva el PID de rocola-xp ($p)" test "$(lado "$L" 1)" = "$p"
  si "encima del «0» del lanzador, sin agrandarlo: 32 bytes" test "$(wc -c < "$L")" = 32
  a=$(lado "$L" 2); sleep 11; b=$(lado "$L" 2)
  si "el numero avanza cada 5 s ($a -> $b en 11 s)" test "$((b - a))" -ge 2 -a "$((b - a))" -le 3
  kill -STOP "$p"; c=$(lado "$L" 2); sleep 11; d=$(lado "$L" 2)
  si "parada (SIGSTOP), deja de latir ($c -> $d en 11 s)" test "$c" = "$d"
  kill -CONT "$p"; sleep 7; e=$(lado "$L" 2)
  si "al seguir (SIGCONT), late otra vez ($d -> $e)" test "$e" -gt "$d"
  kill -TERM "$p" 2>/dev/null; sleep 4
  # 2. con el lanzador y SIN Rocola OS (el arranque seguro tambien se vigila)
  abre sinos ROCOLA_OS= ROCOLA_LANZADOR=1
  L="$W/sinos/run/rocola-latido"
  hasta 60 test -s "$L"; sleep 6
  p=$(pidxp sinos)
  si "sin ROCOLA_OS tambien late (PID $p, $(lado "$L" 2) latidos)" bash -c "[ \"\$(cut -d' ' -f1 '$L')\" = '$p' ] && [ \"\$(cut -d' ' -f2 '$L')\" -ge 2 ]"
  kill -TERM "$p" 2>/dev/null; sleep 4
  # 3. sin el lanzador: nada
  abre sinlanzador ROCOLA_OS=1 ROCOLA_LANZADOR=
  hasta 60 test -s "$W/sinlanzador/run/rocola-vivo.txt"; sleep 6
  si "sin ROCOLA_LANZADOR no escribe /run/rocola-latido" test ! -e "$W/sinlanzador/run/rocola-latido"
  kill -TERM "$(pidxp sinlanzador)" 2>/dev/null; sleep 4
  pkill -f "$W/" 2>/dev/null; true
fi

# ---------------------------------------------------------------- el lanzador de verdad con la rocola de verdad
if [[ " $partes " == *" lanzador "* ]]; then
  echo "== lanzador"
  o="$W/lanzador"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos/xp" "$o/bin" "$o/bb" "$o/disco"
  "$BUSYBOX" --install -s "$o/bb"   # (sus applets delante en el PATH: el lanzador usa los del sistema, no los de esta maquina)
  cp -r "$DATOS0"/. "$o/datos/xp"/; printf 'spotify=0\n' > "$o/datos/xp/rocola_os.txt"
  echo tty1 > "$o/vt"
  # lo que el lanzador llama del equipo: la tarjeta (una de mentira), el volumen (nada)
  printf '#!/bin/sh\necho plughw:0,0\n' > "$o/bin/rocola-tarjeta"; printf '#!/bin/sh\nexit 0\n' > "$o/bin/amixer"
  # rocola-xp: el programa de verdad; las monedas y las canciones (ROCOLA_PULSA) SOLO la primera vez (las que se reabren traen lo suyo del estado)
  cat > "$o/bin/rocola-xp" <<FIN
#!/bin/sh
if [ -f "$o/pulsa.una" ]; then rm -f "$o/pulsa.una"; else unset ROCOLA_PULSA; fi
cd "$o/datos/xp" && exec env $ENVRED ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_TRAZA_VENTANAS="$o/traza.\$\$.txt" $RX $RXA
FIN
  chmod 755 "$o/bin/"*; : > "$o/pulsa.una"
  # el /proc/meminfo fingido: el A4 (2 442 MB) con 2 000 MB libres; el vigilante cada 2 s y el cuelgue a los 20 s
  mem() { printf 'MemTotal:        2500680 kB\nMemFree:          100000 kB\nMemAvailable:   %8d kB\n' $(($1 * 1024)) > "$o/meminfo"; }
  mem 2000
  # 2 monedas (8 creditos); PONER abre el primer disco y PONER pide su cancion (suena); REGRESAR, DERECHA, PONER y PONER piden la del siguiente
  # disco (a la cola), y lo mismo otra vez: suena una, dos esperan y quedan 5 creditos (canciones de 20 s: cada vez que se reabre, la que
  # suena empieza otra vez desde el principio, regla de XP). rocola-xp (JIT) ocupa unos 280 MB: ROCOLA_MEM_XP_BORDE=100 para que cuente
  ( cd "$o" && exec env PATH="$o/bin:$o/bb:$PATH" ROCOLA_RUN="$o/run" ROCOLA_BITACORA="$o/bitacora.txt" ROCOLA_REGISTRO="$o/rocola.txt" \
      ROCOLA_XP_BIN="$o/bin/rocola-xp" ROCOLA_XP_DATOS="$o/datos/xp" ROCOLA_DISCO="$o/disco" ROCOLA_DATOS_RAIZ="$o/datos" ROCOLA_VT_ACTIVA="$o/vt" \
      ROCOLA_ALSA=null ROCOLA_OS=1 ROCOLA_ESPACIO=0 ROCOLA_MEMINFO="$o/meminfo" ROCOLA_VIGILA_CADA=2 ROCOLA_CUELGUE=20 \
      ROCOLA_MEM_XP_BORDE=100 ROCOLA_PULSA="7:67,7.3:67,9:13,10.5:13,12:27,13:39,14:13,15.5:13,17:27,18:39,19:13,20.5:13" \
      "$BUSYBOX" sh "$SIS/board/rocola/rootfs_overlay/usr/bin/rocola" > "$o/tty1.txt" 2>&1 ) &
  V="$o/run/rocola-vivo.txt"
  foto() { echo "creditos=$(valor "$V" creditos) cola=$(valor "$V" cola) suena=$(valor "$V" suena) titulo=$(valor "$V" titulo)"; }
  # hasta que el rocola-vivo.txt lo escriba la rocola nueva (distinto del que dejo la de antes, que ya no escribe) y con la cancion sonando
  nueva() { export SNAP; SNAP=$(cat "$V" 2>/dev/null); hasta 90 bash -c "[ \"\$(cat '$V' 2>/dev/null)\" != \"\$SNAP\" ] && [ \"\$(sed -n 's/^suena=//p' '$V')\" = 1 ]"; }
  hasta 60 bash -c "[ \"\$(sed -n 's/^cola=//p' '$V')\" = 2 ] && [ \"\$(sed -n 's/^suena=//p' '$V')\" = 1 ]"; sleep 1
  antes=$(foto); echo "      antes: $antes"
  si "la rocola de verdad abierta por el lanzador, con 5 creditos, una sonando y dos en la cola ($antes)" bash -c "[ '$(valor "$V" creditos)' = 5 ] && [ '$(valor "$V" cola)' = 2 ]"
  pid0=$(cut -d' ' -f1 "$o/run/rocola-xp.pid")
  si "rocola-xp late para el lanzador (PID $pid0)" test "$(lado "$o/run/rocola-latido" 1)" = "$pid0"
  si "y con oom_score_adj 1000 (la primera que corta el nucleo)" test "$(cat /proc/$pid0/oom_score_adj)" = 1000
  # (1) LA MEMORIA AL BORDE: la reabre YA, conservando
  ab=$(valor "$V" abierta_s); mem 150; hasta 40 bash -c "[ \"\$(cut -d' ' -f1 '$o/run/rocola-xp.pid' 2>/dev/null)\" != '$pid0' ] && [ -s '$o/run/rocola-xp.pid' ]"
  nueva; mem 2000; sleep 3
  despues=$(foto); echo "      despues: $despues"; tail -3 "$o/bitacora.txt" | sed 's/^/      bitacora: /'
  si "memoria al borde: el vigilante la reabrio (SIGUSR1, nunca SIGTERM) y se apunto" bash -c "grep -q 'memoria al borde (150 MB libres' '$o/bitacora.txt' && grep -q 'se cerro para reiniciarse (vigilante: memoria al borde' '$o/bitacora.txt' && ! grep -q 'WindowsShutDown' '$o'/traza.*.txt"
  si "los creditos, la cola y lo que suena siguen igual ($despues)" test "$antes" = "$despues"
  # (2) COLGADA: SIGSTOP; a los 20 s sin latir, SIGKILL y otra vez
  pid1=$(cut -d' ' -f1 "$o/run/rocola-xp.pid"); antes=$(foto); ab=$(valor "$V" abierta_s)
  kill -STOP "$pid1"; hasta 60 bash -c "[ \"\$(cut -d' ' -f1 '$o/run/rocola-xp.pid' 2>/dev/null)\" != '$pid1' ] && [ -s '$o/run/rocola-xp.pid' ]"
  nueva; sleep 3
  despues=$(foto); echo "      despues: $despues"; tail -2 "$o/bitacora.txt" | sed 's/^/      bitacora: /'
  si "colgada (parada con SIGSTOP): el vigilante la corto con SIGKILL a los 20 s sin latir y la volvio a abrir" bash -c "grep -q 'rocola-xp colgada (lleva 2[0-3] s sin latir; estado T' '$o/bitacora.txt' && [ ! -d /proc/$pid1 ]"
  si "los creditos, la cola y lo que suena siguen igual ($despues)" test "$antes" = "$despues"
  # (3) con todo normal, el vigilante no hace nada
  n0=$(grep -c . "$o/bitacora.txt"); pid2=$(cut -d' ' -f1 "$o/run/rocola-xp.pid"); sleep 40
  si "40 s normales: la misma rocola ($pid2) y ni un renglon mas en la bitacora" bash -c "[ \"\$(cut -d' ' -f1 '$o/run/rocola-xp.pid')\" = '$pid2' ] && [ \"\$(grep -c . '$o/bitacora.txt')\" = '$n0' ]"
  si "/run/rocola-vigilante.txt: nivel normal, 1 reapertura por memoria y 1 corte por cuelgue" bash -c "grep -qx 'nivel=normal' '$o/run/rocola-vigilante.txt' && grep -qx 'reaperturas_por_memoria=1' '$o/run/rocola-vigilante.txt' && grep -qx 'cortes_por_cuelgue=1' '$o/run/rocola-vigilante.txt'"
  pkill -f "$SIS/board/rocola/rootfs_overlay/usr/bin/rocola" 2>/dev/null; sleep 1; pkill -f "$o/" 2>/dev/null; pkill -f rocola-xp 2>/dev/null; true
fi
echo "== $bien bien, $mal mal"
