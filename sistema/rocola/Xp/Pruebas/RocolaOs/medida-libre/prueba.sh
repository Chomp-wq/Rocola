#!/bin/bash
# prueba.sh BIN : «medir solo con la rocola libre» con los hilos de verdad (--prueba-medida-libre), 2 nucleos como el A4.
# BIN: la carpeta con rocola-xp.dll (o el rocola-xp nativo). W: carpeta de trabajo (de fabrica /dev/shm/medida-libre; se borra al acabar).
set -u
BIN=$(readlink -f "${1:?falta BIN}"); W=${W:-/dev/shm/medida-libre}
rm -rf "$W"; mkdir -p "$W/musica" "$W/datos" "$W/run" "$W/tmp"
# SOLO=entera: solo la escena de la rocola entera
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
if [ -d "$BIN" ]; then PROG="dotnet $BIN/rocola-xp.dll"; [ -f "$BIN/rocola-xp.dll" ] || PROG="$BIN/rocola-xp"; else PROG="$BIN"; fi
[ "${SOLO:-}" = entera ] || ROCOLA_OS=1 ROCOLA_DATOS="$W/datos" ROCOLA_RUN="$W/run" TMPDIR="$W/tmp" ROCOLA_PANTALLA=fuera:64x64 ROCOLA_ALSA=null \
  timeout 170 taskset -c ${CPUS:-0,1} $PROG --prueba-medida-libre "$W/musica"; r=$?
[ "${SOLO:-}" = entera ] && r=0
echo "codigo=$r"
mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; else echo "MAL   $d"; mal=$((mal + 1)); fi; }

echo "== textos y pruebas al dia"
XP=$(cd "$(dirname "$0")/../../.." && pwd)
si "ningun texto viejo (0 de fabrica, solo con la rocola callada, 60 s sin tocar)" bash -c "! grep -n 'medida_solo_callada\`, 0 de f\|solo con la rocola callada\|con la rocola callada$\|60 s sin tocar\|sin musica ni botones un minuto' '$XP/CADENA_NUEVA.md' '$XP/RocolaOs/RocolaOs.MedidaTabla.cs' '$XP/RocolaOs/RocolaOs.MedidaRepaso.cs' '$XP/RocolaOs/RocolaOs.UnicaSonido.cs' '$XP/Pruebas/RocolaOs/cadena-nueva/mp3.sh'"

si "textos del ritmo y del renglon de vivo al dia" bash -c "! grep -n '30 con «solo libre»\|al reabrir empieza de\|en memoria: al reabrir\|44 comprobaciones: las frases' '$XP/CADENA_NUEVA.md' '$XP/RocolaOs/RocolaOs.MedidaRepaso.cs' && grep -q 'pausado=0|1 pausas=N sueltas=N urgentes=N' '$XP/CADENA_NUEVA.md'"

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
rm -rf "$W"
[ $r = 0 ] && [ $mal = 0 ] && { echo "TODO BIEN"; exit 0; }
echo "HAY FALLOS (programa $r, guion $mal)"; exit 1
