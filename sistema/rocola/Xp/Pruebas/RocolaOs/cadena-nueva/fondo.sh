#!/bin/bash
# LA PRUEBA DEL TRABAJO DE FONDO Y LA MEMORIA (2-12-2026, paquete F; CADENA_NUEVA_A.md, «Menos trabajo de fondo»; RocolaOs/RocolaOs.TrabajoFondoPrueba.cs).
#   bash fondo.sh PROGRAMA [partes...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (de fabrica todas): texto catalogo huecos nebulosas reposo
#   W (/root/rocola-trabajo/fase11/cadena-nueva/fondo; se rehace)
# Las partes:
#   texto       F4: el lector de las tablas de la medida, la ficha y las copias da lo mismo que el de antes en 36 000 renglones de cada una (buenos y raros), y
#               el de archivos lo mismo que File.ReadAllLines con todos los fines de linea; y reserva menos de la mitad (la orden --prueba-trabajo-fondo texto)
#   catalogo    F8: el catalogo abierto descomprimido con el tamano del final del gzip es identico al de antes (y el respaldo si no cuadra)
#   huecos      F2: sin el repaso de los huecos, la regla de las copias mide a demanda y da el veredicto del repaso (con un MP3 viejo de LAME 96)
#   nebulosas   F6: la orden --prueba-nebulosas (con la memoria de los dos picos, identicos bit a bit con y sin ella)
#   reposo      F1: la rocola entera fuera de pantalla con una biblioteca inventada de 2 000 archivos (100 parejas): cuando el repaso acaba, en un minuto de
#               reposo no pasa por todos los archivos (antes: una pasada de un stat por cancion cada 15 s, y cada 2 s con parejas por medir)
# Cada comprobacion: BIEN o MAL en una linea; al final «TODO BIEN (N comprobaciones)» o cuantas MAL (y sale con 1).
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: fondo.sh PROGRAMA [partes]}"; shift
partes="${*:-texto catalogo huecos nebulosas reposo}"
W=${W:-/root/rocola-trabajo/fase11/cadena-nueva/fondo}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
export ROCOLA_PANTALLA=fuera:64x64 ROCOLA_OS=1
orden() { ROCOLA_DATOS=$(mktemp -d) "${RX[@]}" "$@" 2>&1 | grep -v '^Pantalla: '; }

if [[ " $partes " == *" texto "* ]]; then
  echo "== texto (F4)"
  orden --prueba-trabajo-fondo texto > "$W/texto.txt"; sed 's/^/   /' "$W/texto.txt" | grep -E '^   (BIEN|MAL|     )|TODO|HAY'
  si "texto: todo bien ($(grep -c '^BIEN' "$W/texto.txt") comprobaciones de la orden)" bash -c "grep -q '^TODO BIEN' '$W/texto.txt'"
fi
if [[ " $partes " == *" catalogo "* ]]; then
  echo "== catalogo (F8)"
  orden --prueba-trabajo-fondo catalogo > "$W/catalogo.txt"; sed 's/^/   /' "$W/catalogo.txt" | grep -E '^   (BIEN|MAL|     )|TODO|HAY'
  si "catalogo: todo bien" bash -c "grep -q '^TODO BIEN' '$W/catalogo.txt'"
fi
if [[ " $partes " == *" huecos "* ]]; then
  echo "== huecos (F2)"
  python3 "$G/../huecos/musica.py" "$W/original.wav" 20 || exit 1
  ffmpeg -hide_banner -loglevel error -y -i "$W/original.wav" -c:a libmp3lame -b:a 96k "$W/lame96.mp3" || exit 1
  ffmpeg -hide_banner -loglevel error -y -i "$W/original.wav" -c:a libmp3lame -b:a 320k "$W/lame320.mp3" || exit 1
  for f in lame96 lame320; do orden --prueba-trabajo-fondo huecos "$W/$f.mp3" > "$W/huecos-$f.txt"; sed 's/^/   /' "$W/huecos-$f.txt" | grep -E '^   (BIEN|MAL)'; si "huecos $f: todo bien" bash -c "grep -q '^TODO BIEN' '$W/huecos-$f.txt'"; done
fi
if [[ " $partes " == *" nebulosas "* ]]; then
  echo "== nebulosas (F6)"
  orden --prueba-nebulosas > "$W/nebulosas.txt"; sed 's/^/   /' "$W/nebulosas.txt" | grep -E '^   (BIEN \(g\)|MAL)|las dos cuentas'
  si "nebulosas: todo bien (con la memoria de los picos)" bash -c "grep -q '^TODO BIEN' '$W/nebulosas.txt'"
fi
if [[ " $partes " == *" reposo "* ]]; then
  echo "== reposo (F1: la rocola entera, 2 000 archivos; tarda unos minutos)"
  command -v strace > /dev/null || { echo "   (sin strace: no se cuenta)"; partes="${partes/reposo/}"; }
fi
if [[ " $partes " == *" reposo "* ]]; then
  B=$W/rep; LIB=$B/lib; D=$B/datos; mkdir -p "$LIB" "$D"
  BASE=$W/original.mp3; [ -f "$W/original.wav" ] || python3 "$G/../huecos/musica.py" "$W/original.wav" 20 || exit 1
  ffmpeg -hide_banner -loglevel error -y -i "$W/original.wav" -c:a libmp3lame -b:a 128k "$BASE" || exit 1
  for i in $(seq 1 1900); do d="$LIB/Solo $i - Disco"; mkdir -p "$d"; ln -f "$BASE" "$d/01 Cancion $i.mp3"; done
  for j in $(seq 1 100); do for k in 1 2; do d="$LIB/Par $j - Disco $k"; mkdir -p "$d"; ln -f "$BASE" "$d/01 Tema $j.mp3"; done; done
  cp -al "$LIB" "$D/musica"; mkdir -p "$B/run"
  ( cd "$D" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$D" ROCOLA_RUN="$B/run" ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_CAPTURA_SALE=0 \
      ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 \
      nice -n 5 "${RX[@]}" > "$B/salida.txt" 2>&1 ) &
  P=$!
  T0=$(date +%s); ult=""; quieto=0
  while true; do   # (el repaso acabo cuando las dos tablas llevan 75 s sin crecer)
    sleep 15
    n=$(grep -c . "$D/rocola_medida_nueva.txt" 2>/dev/null); c=$(grep -c . "$D/rocola_copias.txt" 2>/dev/null)
    if [ "$n/$c" = "$ult" ]; then quieto=$((quieto + 1)); else quieto=0; fi; ult="$n/$c"
    [ $quieto -ge 5 ] && break
    [ $(( $(date +%s) - T0 )) -gt 1500 ] && { echo "   se acabo el tiempo"; break; }
  done
  echo "   repaso acabado a los $(( $(date +%s) - T0 )) s: $ult (medidas/renglones de copias)"
  sleep 20
  timeout 75 strace -f -c -e trace=newfstatat,statx -p $P -o "$B/strace.txt" &
  SP=$!; sleep 65; wait $SP 2>/dev/null
  stats=$(awk '$NF=="newfstatat" || $NF=="statx" {n+=$4} END{print n+0}' "$B/strace.txt")
  echo "   stat en un minuto de reposo con el repaso acabado: $stats (la biblioteca tiene 2 100 archivos; antes: ~8 400, cuatro pasadas)"
  si "reposo: un minuto de reposo no recorre la biblioteca (menos de 1 000 stat; antes una pasada de ~2 100 cada 15 s)" test "$stats" -lt 1000
  si "reposo: las copias se publicaron (las 100 parejas) y la bitacora lo dice" bash -c "grep -q ' 100 parejas' '$D/rocola_os_bitacora.txt'"
  kill -TERM $P 2>/dev/null; sleep 5; kill -KILL $P 2>/dev/null
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; else echo "$mal MAL de $((bien + mal))"; exit 1; fi
