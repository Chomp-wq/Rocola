#!/bin/bash
# LA PRUEBA DE LO QUE SE QUITO AL BUSCADOR EN LA 53 (B10, B12, B14, B20, B21 de PLAN_53_MEMORIA.md; RocolaOs/RocolaOs.BuscadorCartasFirma.cs y RocolaOs.BuscadorLigero53.cs):
# las tarjetas que solo se repintan si cambian, la miniatura en el hilo de las portadas, la linea «Resultados de» con su trozo, la memoria de letras y la firma sin textos.
#   bash prueba.sh PROGRAMA [escenas...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   REF: (opcional) la carpeta del programa de referencia (la 52): las capturas de cada escena se toman tambien con el y se comparan
#   W: la carpeta de trabajo (por defecto /root/rocola-trabajo/v53/T/prueba; se rehace)
#   NUCLEOS: (opcional) los nucleos a los que se encierra la rocola (taskset -c), p. ej. «2,3» (el A4 tiene 2)
#   MODOS: (opcional) «nueva» (de fabrica) y/o «xp» (ROCOLA_CARTAS_SIN_FIRMA=1 y ROCOLA_SUG_SIN_LINEA=1: como la 52) para medir los dos (por defecto «nueva»)
# escenas: teclea (1024x768) y teclea1280 (1280x1024): la rocola entera fuera de pantalla con la musica de ejemplo del buscador (buscador2/biblioteca.py), portadas
#   dibujadas en la mitad de los discos y la API de Spotify FALSA (catalogo/ApiFalsa, mas lenta: las casillas «BUSCANDO EN SPOTIFY» y su respuesta): se teclea letra a letra,
#   se borra, se corrige con una falta («Resultados de …»), se baja a las tarjetas, se entra a la pared de un artista (el disco dorado) y a un disco, y se vuelve.
#   Con ROCOLA_CARTAS_COMPARA=1 y ROCOLA_SUG_COMPARA=1: en CADA hornada de las tarjetas y de la imagen quieta se rehace tambien la imagen entera de siempre y se
#   comparan los bytes (NI UNO distinto). Con REF, las capturas de la pantalla con la 52 (el cielo detras se mueve: se dicen los puntos distintos de la zona de las
#   tarjetas; la 52 contra si misma da la base).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
escenas="${*:-teclea teclea1280}"
W=${W:-/root/rocola-trabajo/v53/T/prueba}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
API=${API:-/root/rocola-trabajo/fase11/catalogo/api-falsa}
REF=${REF:-}
NUCLEOS=${NUCLEOS:-}
MODOS=${MODOS:-nueva}
COMPARA=${COMPARA:-1}   # 0: sin las comparaciones byte a byte (para medir el tiempo: rehacer la entera en cada hornada lo enturbia)
CAT="$G/../catalogo"
if [ ! -f "$API/api-falsa.dll" ] || ! cmp -s "$CAT/ApiFalsa/Program.cs" "$API/Program.cs"; then
  echo "(compilando la API falsa en $API)"; mkdir -p "$API"
  flock /root/rocola-trabajo/fase11/falsos.lock dotnet build "$CAT/ApiFalsa/ApiFalsa.csproj" -c Release -o "$API" --disable-build-servers \
    -p:UseSharedCompilation=false -p:BaseIntermediateOutputPath="$API/obj/" > "$API/build.txt" 2>&1 || { cat "$API/build.txt"; exit 1; }
  cp "$CAT/ApiFalsa/Program.cs" "$API/Program.cs"
fi
# el Soloist FALSO (Pruebas/RocolaOs/spotify-xp/SoloistFalso, por su vigilante falso; NUNCA el de verdad) y la tarjeta de prueba con reloj: con ellos Spotify «esta
# disponible» (sin ellos, sus tarjetas salen apagadas y no hay casillas «BUSCANDO EN SPOTIFY»)
SX="$G/../spotify-xp"; FALSO=${FALSO:-/root/rocola-trabajo/fase11/catalogo/falso}; AL=$(dirname "$FALSO")/alsa; mkdir -p "$AL"
[ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
if [ ! -f "$FALSO/soloist-falso.dll" ] || ! cmp -s "$SX/SoloistFalso/Program.cs" "$FALSO/Program.cs"; then
  echo "(compilando el Soloist falso en $FALSO)"; mkdir -p "$FALSO"
  flock /root/rocola-trabajo/fase11/falsos.lock dotnet build "$SX/SoloistFalso/SoloistFalso.csproj" -c Release -o "$FALSO" --disable-build-servers \
    -p:UseSharedCompilation=false -p:BaseIntermediateOutputPath="$FALSO/obj/" > "$FALSO/build.txt" 2>&1 || { cat "$FALSO/build.txt"; exit 1; }
  cp "$SX/SoloistFalso/Program.cs" "$FALSO/Program.cs"
fi
rx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
P=$((30000 + $$ % 20000))
apifalsa() {   # NOMBRE
  local o="$W/$1/api"; mkdir -p "$o"; P=$((P + 1))
  dotnet "$API/api-falsa.dll" $P "$o" id-de-prueba secreto-de-prueba refresco-1 > "$o/salida.txt" 2>&1 &
  APIPID=$!
  for i in $(seq 1 100); do [ -f "$o/listo" ] && break; sleep 0.1; done
  curl -s --noproxy '*' "http://127.0.0.1:$P/control/lento?ms=300" > /dev/null
}
# los datos: la musica de ejemplo del buscador, «Los Inventados» con 3 canciones tuyas (Spotify tambien lo tiene: su disco dorado) y una portada dibujada en la mitad
# de los discos (la otra mitad, sin portada: las iniciales sobre el color de su genero)
datos() {   # NOMBRE
  local d="$W/datos-$1"
  python3 "$XP/Pruebas/RocolaOs/buscador2/biblioteca.py" "$DATOS0" "$d" > /dev/null || return 1
  printf 'spotify=1\ncielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\n' > "$d/rocola_os.txt"
  printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
  local mp; mp=$(find "$d/musica" -name "*.mp3" | sort | head -1); local pd="$d/musica/Los Inventados - Disco Dos"; mkdir -p "$pd"
  for i in 1 2 3; do ffmpeg -v error -y -i "$mp" -c copy -metadata artist="Los Inventados" -metadata album="Disco Dos" -metadata title="Tema Propio $i" "$pd/0$i Tema Propio $i.mp3"; done
  python3 - "$d/musica" <<'PY'
import os, sys, zlib
from PIL import Image, ImageDraw
raiz = sys.argv[1]
for i, c in enumerate(sorted(os.listdir(raiz))):
    if i % 2: continue
    h = zlib.crc32(c.encode()) & 0xffffff
    im = Image.new("RGB", (400, 400), ((h >> 16) & 255, (h >> 8) & 255, h & 255))
    dr = ImageDraw.Draw(im)
    for k in range(0, 400, 40): dr.line((0, k, 400, 400 - k), fill=(255 - ((h >> 16) & 255), 200, 90), width=6)
    dr.ellipse((120, 120, 280, 280), fill=(240, 240, 240))
    im.save(os.path.join(raiz, c, "folder.jpg"), quality=90)
PY
  echo "$d"
}
abre() {   # NOMBRE DATOS PROGRAMA "PULSA" SEGUNDOS [VAR=valor...]
  local n="$1" d="$2" pr="$3" pulsa="$4" seg="$5"; shift 5
  local o="$W/$n"; mkdir -p "$o/run" "$o/soloist"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" /dev/null "$o/registro.txt" > "$o/alsa.conf"
  local ts=(); [ -n "$NUCLEOS" ] && ts=(taskset -c "$NUCLEOS")
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_PANTALLA="${PANTALLA:-fuera:1024x768}" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 TZ=America/Mexico_City \
      ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" \
      ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" \
      SOLOIST_FALSO_LOG="$o/falso.txt" VIGILANTE_FALSO_LOG="$o/vigilante.txt" \
      "$@" "${ts[@]}" $(rx "$pr") > "$o/salida.txt" 2>&1 ) &
  ROCOLA=$!
  ( sleep "$seg"; kill -TERM $ROCOLA 2>/dev/null; sleep 30; kill -KILL $ROCOLA 2>/dev/null ) & VIG=$!
}
espera() { wait $ROCOLA; echo $? > "$W/$1/salio"; kill $VIG 2>/dev/null; wait $VIG 2>/dev/null; kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null; }
escribe() { local s="$1" pal="$2" paso="${3:-0.35}" r="" i ch c; for ((i = 0; i < ${#pal}; i++)); do ch="${pal:$i:1}"; c=$(printf '%d' "'$ch"); case "$ch" in [a-z]) c=$((c - 32)) ;; esac; r="$r,$(echo "$s + $i * $paso" | bc):$c"; done; echo "${r#,}"; }
pulsa() { local s="$1" k="$2" n="$3" r="" i; for ((i = 0; i < n; i++)); do r="$r,$(echo "$s + $i * 0.4" | bc):$k"; done; echo "${r#,}"; }
BASE="7:67,8:27+38"; ABAJO=40; ARRIBA=38; DER=39; IZQ=37; PONER=13; REGRESA=27; BORRA=8
# LA ESCENA: (s) lo que pasa
#  9.5 «los inventados» letra a letra DESPACIO, como con las flechas de la rocola (1,1 s por letra: cada letra trae su lista; desde la 3.a, las casillas «BUSCANDO EN
#      SPOTIFY» a los 0,4 s y la respuesta de Spotify a los ~1,3 s: tres listas por letra)
#  25 tres BORRAR y «dos» otra vez despacio (lo de Spotify ya de memoria)
#  30 BORRAR todo y «jose josr» deprisa (con una falta: «¿Quisiste decir?» y la linea «Resultados de «José José»  (escribiste «jose josr»)»)
#  40.5 BORRAR todo y «los inventados» deprisa; 51 DERECHA a las tarjetas, ABAJO y DERECHA entre ellas
#  54 PONER en la tarjeta elegida (un artista: su pared, con el disco dorado; o un disco) y 57.5 REGRESAR al buscador; 59 abajo otra y PONER, 62 REGRESAR
#  63.5 se cierra el buscador (ROJO+ARRIBA: con el, al latido, se suelta la memoria de imagenes de las tarjetas), 66.5 se abre otra vez y 68 «los in» deprisa
SEC="$BASE,$(escribe 9.5 'los inventados' 1.1),$(pulsa 25 $BORRA 3),$(escribe 26.4 'dos' 1.1),$(pulsa 30 $BORRA 14),$(escribe 36 'jose josr'),$(pulsa 40.5 $BORRA 9),$(escribe 44.5 'los inventados'),51:$DER,51.6:$DER,52.2:$ABAJO,52.8:$DER,53.4:$IZQ,54:$PONER,57.5:$REGRESA,59:$ABAJO,59.6:$PONER,62:$REGRESA,63.5:27+38,66.5:27+38,$(escribe 68 'los in')"
FIN=74
CAPS=(12.0 14.3 18.6 23.5 27.0 29.6 39.5 43.0 50.5 53.0 55.8 58.6 61.0 64.0)
for e in $escenas; do
  echo "== $e"
  case "$e" in
  teclea|teclea1280)
    med=1024x768; [ $e = teclea1280 ] && med=1280x1024
    for modo in $MODOS; do
      n="$e-$modo"; apifalsa "$n"; d=$(datos "$n") || exit 1
      ex=(); [ $modo = xp ] && ex=(ROCOLA_CARTAS_SIN_FIRMA=1 ROCOLA_SUG_SIN_LINEA=1)
      cap=""; for t in "${CAPS[@]}"; do cap="$cap,$t:$W/$n-$t.png"; done
      cmpv=(); [ "$COMPARA" = 1 ] && cmpv=(ROCOLA_CARTAS_COMPARA=1 ROCOLA_SUG_COMPARA=1)
      PANTALLA=fuera:$med abre "$n" "$d" "$prog" "$SEC" $FIN ROCOLA_OS=1 "${cmpv[@]}" ROCOLA_SUG_CPU=1 ROCOLA_CARTAS_CUENTA="$W/$n/cuenta.tsv" \
        ROCOLA_CARTAS_VUELCA="$W/$n/vuelco" ROCOLA_SUG_VUELCA="$W/$n/vuelco-sug" ROCOLA_CAPTURA="${cap#,}" "${ex[@]}"
      espera "$n"; b="$d/rocola_os_bitacora.txt"
      si "$n: sale con 0" test "$(cat $W/$n/salio)" = 0
      lin=$(grep -h '\[buscador-cartas\] .*hornadas de las tarjetas' "$b" | tail -1); echo "      $lin" | cut -c1-600
      grep -h '\[buscador-cartas\] memoria de letras' "$b" | tail -1 | sed 's/^/      /' | cut -c1-400
      cmp=$(echo "$lin" | sed -n 's/.*comparadas con la entera de siempre \([0-9]*\), distintas \([0-9]*\) .*/\1 \2/p')
      [ "$COMPARA" = 1 ] && si "$n: las tarjetas que quedaron son LAS MISMAS, byte a byte, que rehaciendolas enteras como siempre, en cada hornada (comparadas, distintas: $cmp)" bash -c "set -- $cmp; [ \"\${1:-0}\" -ge 20 ] && [ \"\${2:-1}\" = 0 ]"
      pd=$(echo "$lin" | sed -n 's/.*la portada que espera cada casilla distinta en \([0-9]*\).*/\1/p')
      sl=$(echo "$lin" | sed -n 's/.*soltada con el buscador cerrado \([0-9]*\) veces.*/\1/p')
      [ $modo = nueva ] && si "$n: con el buscador cerrado se suelta la memoria de imagenes de las tarjetas (veces: $sl) y al volver a abrirlo todo sigue igual" test "${sl:-0}" -ge 1
      [ "$COMPARA" = 1 ] && si "$n: y la portada que espera cada casilla (la que, al llegar, vuelve a pintar las tarjetas) es la misma que pintandolas todas (hornadas distintas: $pd)" test "${pd:-1}" = 0
      slin=$(grep -h '\[sugerencias\]' "$b" | tail -1)
      scmp=$(echo "$slin" | sed -n 's/.*comparadas con la entera de siempre \([0-9]*\) (\([0-9]*\) parciales), distintas \([0-9]*\) .*sin poder comparar \([0-9]*\).*/\1 \2 \3 \4/p')
      ssim=$(echo "$slin" | sed -n 's/.*sobre una copia: \([0-9]*\), distintas de la entera \([0-9]*\).*/\1 \2/p')
      echo "      $(echo "$slin" | grep -o 'la imagen quieta: [^;]*')"
      [ "$COMPARA" = 1 ] && si "$n: la imagen quieta del teclado (con la linea «Resultados de» en su trozo) es LA MISMA, byte a byte, que rehaciendola entera (comparadas, parciales, distintas, sin comparar: $scmp; sobre una copia: $ssim)" bash -c "set -- $scmp; [ \"\${1:-0}\" -ge 10 ] && [ \"\${3:-1}\" = 0 ] && [ \"\${4:-1}\" = 0 ] && set -- $ssim && [ \"\${2:-1}\" = 0 ]"
      python3 "$G/cuenta.py" "$W/$n/cuenta.tsv" | sed 's/^/      /'
    done
    if [ -n "$REF" ]; then
      n="$e-ref"; apifalsa "$n"; d=$(datos "$n") || exit 1
      cap=""; for t in "${CAPS[@]}"; do cap="$cap,$t:$W/$n-$t.png"; done
      PANTALLA=fuera:$med abre "$n" "$d" "$REF" "$SEC" $FIN ROCOLA_OS=1 ROCOLA_CAPTURA="${cap#,}"
      espera "$n"
      n2="$e-ref2"; apifalsa "$n2"; d=$(datos "$n2") || exit 1
      cap=""; for t in "${CAPS[@]}"; do cap="$cap,$t:$W/$n2-$t.png"; done
      PANTALLA=fuera:$med abre "$n2" "$d" "$REF" "$SEC" $FIN ROCOLA_OS=1 ROCOLA_CAPTURA="${cap#,}"
      espera "$n2"
      for t in "${CAPS[@]}"; do
        python3 "$G/compara.py" $med "$W/$e-ref-$t.png" "$W/$e-ref2-$t.png" "$W/$e-nueva-$t.png" "$t"
      done
    fi ;;
  *) echo "no conozco la escena $e" ;;
  esac
done
echo
echo "TOTAL: $bien BIEN, $mal MAL"
[ "$mal" = 0 ]
