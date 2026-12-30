#!/bin/bash
# prueba.sh BIN : «medir solo con la rocola libre» con los hilos de verdad (--prueba-medida-libre), 2 nucleos como el A4.
# BIN: la carpeta con rocola-xp.dll (o el rocola-xp nativo). W: carpeta de trabajo (de fabrica /dev/shm/medida-libre; se borra al acabar).
set -u
BIN=$(readlink -f "${1:?falta BIN}"); W=${W:-/dev/shm/medida-libre}
rm -rf "$W"; mkdir -p "$W/musica" "$W/datos" "$W/run" "$W/tmp"
# SOLO=entera: solo las escenas de la rocola entera; SOLO=cola: solo la de las 30 en la fila (la regla del dueno)
if [ "${SOLO:-}" != cola ]; then
for i in $(seq -w 1 16); do
  ffmpeg -nostdin -v error -f lavfi -i "anoisesrc=r=44100:d=200:seed=1$i:a=0.25:c=pink" -f lavfi -i "sine=frequency=$((200 + 10#$i * 37)):sample_rate=44100:duration=200" \
    -filter_complex amix=inputs=2 -ac 2 -b:a 192k "$W/musica/s$i.mp3" || exit 1
done
for i in 1 2 3 4 5 6 7 8; do
  ffmpeg -nostdin -v error -f lavfi -i "anoisesrc=r=44100:d=200:seed=77$i:a=0.2:c=pink" -f lavfi -i "sine=frequency=$((900 + i * 53)):sample_rate=44100:duration=200" \
    -filter_complex amix=inputs=2 -ac 2 -b:a 192k "$W/musica/n$i.mp3" || exit 1
done
cp "$W/musica/s08.mp3" "$W/musica/s08b.mp3"
for i in 1 2 3 4 5 6; do
  ffmpeg -nostdin -v error -f lavfi -i "anoisesrc=r=44100:d=100:seed=55$i:a=0.2:c=pink" -f lavfi -i "sine=frequency=$((400 + i * 71)):sample_rate=44100:duration=100" \
    -filter_complex amix=inputs=2 -ac 2 -b:a 192k "$W/musica/q$i.mp3" || exit 1
done
for i in 1 2 3; do   # (cortas: solo para la cuenta de las que faltan)
  ffmpeg -nostdin -v error -f lavfi -i "anoisesrc=r=44100:d=30:seed=33$i:a=0.2:c=pink" -ac 2 -b:a 192k "$W/musica/r$i.mp3" || exit 1
done
fi
if [ -d "$BIN" ]; then PROG="dotnet $BIN/rocola-xp.dll"; [ -f "$BIN/rocola-xp.dll" ] || PROG="$BIN/rocola-xp"; else PROG="$BIN"; fi
[ -n "${SOLO:-}" ] || ROCOLA_OS=1 ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/run" TMPDIR="$W/tmp" ROCOLA_PANTALLA=fuera:64x64 ROCOLA_ALSA=null \
  timeout 170 taskset -c ${CPUS:-0,1} $PROG --prueba-medida-libre "$W/musica"; r=$?
[ -n "${SOLO:-}" ] && r=0
echo "codigo=$r"
mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; else echo "MAL   $d"; mal=$((mal + 1)); fi; }

echo "== textos y pruebas al dia"
XP=$(cd "$(dirname "$0")/../../.." && pwd)
si "ningun texto viejo (0 de fabrica, solo con la rocola callada, 60 s sin tocar)" bash -c "! grep -n 'medida_solo_callada\`, 0 de f\|solo con la rocola callada\|con la rocola callada$\|60 s sin tocar\|sin musica ni botones un minuto' '$XP/CADENA_NUEVA.md' '$XP/RocolaOs/RocolaOs.MedidaTabla.cs' '$XP/RocolaOs/RocolaOs.MedidaRepaso.cs' '$XP/RocolaOs/RocolaOs.UnicaSonido.cs' '$XP/Pruebas/RocolaOs/cadena-nueva/mp3.sh'"

si "textos del ritmo y del renglon de vivo al dia" bash -c "! grep -n '30 con «solo libre»\|al reabrir empieza de\|en memoria: al reabrir\|44 comprobaciones: las frases' '$XP/CADENA_NUEVA.md' '$XP/RocolaOs/RocolaOs.MedidaRepaso.cs' && grep -q 'pausado=0|1 pausas=N sueltas=N urgentes=N' '$XP/CADENA_NUEVA.md'"

if [ "${SOLO:-}" != cola ]; then
echo "== la rocola entera: con el boton de volumen apretado cada 3 s el repaso no mide; al soltarlo, si (y guarda su ritmo)"
d="$W/entera"; mkdir -p "$d/datos/musica/Grupo/Disco" "$d/run"
# canciones de 60 s: sin lo del volumen, con la maquina cargada, la primera sale a los 25-35 s; por eso se mira a los 60 (a los 45 pasaba sin mirar nada)
for i in 1 2 3 4; do ffmpeg -nostdin -v error -t 60 -i "$W/musica/n$i.mp3" -c copy "$d/datos/musica/Grupo/Disco/0$i cancion.mp3"; done
printf 'noche=0\r\n' > "$d/datos/rocola_config.txt"
printf 'arriba=38\nabajo=40\nizquierda=37\nderecha=39\nponer=13\nregresar=27\nmoneda=67\nsaltar=16\n' > "$d/datos/rocola_teclas.txt"
pulsa=$(seq -s, 1 3 61 | sed 's/[0-9]*/&:174/g')
( cd "$d/datos" && exec env ROCOLA_OS=cadena_nueva,medida_nueva,medida-repaso,prueba-andamio ROCOLA_DATOS="$d/datos" ROCOLA_RUN="$d/run" ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 \
    ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_CN_RITMO_CADA_MS=5000 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
    taskset -c ${CPUS:-0,1} $PROG > "$d/salida.txt" 2>&1 ) &
p=$!
vivo() { grep '^medida_nueva ' "$d/run/rocola-os-prueba-vivo.txt" 2>/dev/null | sed -n 's/.* nuevas=\([0-9]*\).*/\1/p' | head -1; }
sleep 30; l=$(grep -o 'repaso_faltan=[0-9-]*' "$d/run/rocola-os-prueba-vivo.txt" 2>/dev/null | head -1)
sleep 30; a=$(vivo); b=0
for k in $(seq 1 14); do sleep 5; b=$(vivo); [ "${b:-0}" -ge 1 ] && break; done
[ "${b:-0}" -ge 1 ] || { grep '^medida_nueva \|repaso_faltan' "$d/run/rocola-os-prueba-vivo.txt"; tail -15 "$d/salida.txt"; grep 'medida\|volumen' "$d/datos/rocola_os_bitacora.txt" | tail -15; }
kill -TERM $p 2>/dev/null; ( sleep 20; kill -KILL $p 2>/dev/null ) & v=$!; wait $p; kill $v 2>/dev/null
si "a los 30 s la lista ya esta lista para medirse ($l)" test "$l" = repaso_faltan=4
si "60 s con el volumen apretado: nada medido (nuevas=${a:-nada})" test "${a:-x}" = 0
si "y al rato de soltarlo (20 s): medidas (nuevas=${b:-nada})" test "${b:-0}" -ge 1
si "el ritmo quedo guardado (rocola_repaso_ritmo.txt)" test -s "$d/datos/rocola_repaso_ritmo.txt"
fi

# LA REGLA DEL DUENO (30-12-2026): lo que esta en la fila SE MIDE SIEMPRE. Rocola entera, medida_solo_callada=1, musica sonando y 30 en la fila sin medir
# (puestas por el estado vivo, como tras un apagon): las 16 siguientes se miden ya; las demas, conforme avanzan (SALTAR); ninguna llega a sonar sin medida,
# y la biblioteca que nadie pidio (las 12 de mas) no se mide. Falla si se quita la medida de la fila (RocolaOsLatidoMedida, RocolaOs.MedidaTabla.cs).
echo "== la rocola entera: 30 en la fila sin medir, con musica y medida_solo_callada=1"
d="$W/cola"; m="$d/datos/musica/Grupo/Disco"; mkdir -p "$m" "$d/run"
seq -w 1 43 | M="$m" xargs -P 4 -I{} sh -c 'ffmpeg -nostdin -v error -f lavfi -i "anoisesrc=r=44100:d=40:seed=9{}:a=0.2:c=pink" -ac 2 -b:a 128k "$M/{} cancion.mp3"' || exit 1
printf 'noche=0\r\n' > "$d/datos/rocola_config.txt"
printf 'medida_solo_callada=1\r\n' > "$d/datos/rocola_os.txt"
printf 'arriba=38\nabajo=40\nizquierda=37\nderecha=39\nponer=13\nregresar=27\nmoneda=67\nsaltar=16\n' > "$d/datos/rocola_teclas.txt"
{ printf 'ROCOLA-ESTADO v1\r\nts=%s\r\ncreditos=0\r\n' $(( ($(date +%s) + 62135596800) * 10000000 )); printf 'sonando=S|%s\r\n' "$m/01 cancion.mp3"
  for i in $(seq -w 2 31); do printf 'cola=S|%s\r\n' "$m/$i cancion.mp3"; done; printf 'fin=1\r\n'; } > "$d/datos/rocola_estado.txt"
# desde los 34 s, SALTAR cada 2 s hasta pasar por casi toda la fila
pulsa=$(seq -s, 34 2 90 | sed 's/[0-9]*/&:16/g')
( cd "$d/datos" && exec env ROCOLA_OS=cadena_nueva,medida_nueva,medida-repaso,prueba-andamio ROCOLA_DATOS="$d/datos" ROCOLA_RUN="$d/run" ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 \
    ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
    taskset -c ${CPUS:-0,1} $PROG > "$d/salida.txt" 2>&1 ) &
p=$!
v="$d/run/rocola-os-prueba-vivo.txt"
dato() { grep '^medida_nueva ' "$v" 2>/dev/null | head -1 | sed -n "s/.* $1=\([0-9]*\).*/\1/p"; }
a=; sinm=; sonadas=0; ant=
for k in $(seq 1 188); do   # cada medio segundo hasta los 94 s: lo que suena tiene su medida
  sleep 0.5; kill -0 $p 2>/dev/null || break
  l=$(grep -o ' sonando=[AB] .*medida=[a-z]*' "$v" 2>/dev/null | head -1)
  # (la primera, la que se restaura sonando, no pudo medirse antes: se cuenta desde los 8 s)
  case "$l" in *medida=no) [ $k -gt 16 ] && sinm="$sinm $((k / 2))s";; esac
  [ $k = 60 ] && a=$(dato medidas)
done
fin=$(dato medidas); vivo_=$(dato en_vivo)
sonadas=$(grep -c 'medida al entrar a la cola' "$d/datos/rocola_os_bitacora.txt" 2>/dev/null)
quedan=$(grep -c '^cola=' "$d/datos/rocola_estado.txt" 2>/dev/null)
kill -TERM $p 2>/dev/null; ( sleep 20; kill -KILL $p 2>/dev/null ) & w_=$!; wait $p; kill $w_ 2>/dev/null
echo "   a los 30 s medidas=$a; al final medidas=$fin (renglones «al entrar a la cola»: $sonadas), en_vivo=$vivo_, quedan en la fila $quedan"
si "a los 30 s, la que suena y las 16 siguientes ya medidas (medidas=${a:-nada}), y la biblioteca en pausa" test "${a:-0}" -ge 17 -a "${a:-0}" -le 18
si "las demas se miden conforme avanza la fila: las 31 (medidas=${fin:-nada}), y ninguna de las 12 que nadie pidio" test "${fin:-0}" = 31
si "la fila avanzo (quedan ${quedan:-nada} de 30)" test "${quedan:-30}" -le 8
si "ninguna sono sin medida (en_vivo=${vivo_:-nada}; momentos sin medida:${sinm:- ninguno})" test "${vivo_:-x}" = 0 -a -z "$sinm"
rm -rf "$W"
[ $r = 0 ] && [ $mal = 0 ] && { echo "TODO BIEN"; exit 0; }
echo "HAY FALLOS (programa $r, guion $mal)"; exit 1
