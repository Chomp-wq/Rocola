#!/bin/bash
# LA PRUEBA DE LA SUSTITUCION INVISIBLE (fase 11, funcion «calidad_spotify»: RocolaOs/RocolaOs.Calidad*.cs; FASE11_sustitucion.md). rocola-xp de
# verdad, fuera de pantalla, con la tarjeta de prueba con reloj (Pruebas/Windows/alsa/reloj.c: lo que DE VERDAD sono), el Soloist FALSO del
# nucleo (Pruebas/RocolaOs/spotify-xp/SoloistFalso, abierto por su vigilante falso; NUNCA el de verdad) y la API web FALSA del catalogo
# (Pruebas/RocolaOs/catalogo/ApiFalsa: cuenta cada peticion). Datos INVENTADOS: una biblioteca de MP3 hechos aqui con ffmpeg, cada uno con
# su tono (el MP3 suena a 180-390 Hz; su version de Spotify, a 440-770 Hz: asi se sabe de donde salio lo que se oyo) y su envolvente de
# volumen (la 1 o la 2 de RocolaOsCalidad.Envolvente, para la forma). Las canciones se piden con el doble «calidad-prueba» (AddSong de XP).
#   bash prueba.sh PROGRAMA [escenas...]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   escenas (de fabrica todas; sustnivel: la 1.a vez de la sustituida con y sin sustituida_nivel; sustfija: lo mismo con 12 de Spotify medidas, con y sin sustituida_nivel_fija): reglas isrc titulo sinpareja nx corte forma frena apagado sinllave sinsesion caida atasca seguida apagon tarde nivelmp3 sombra mudo fallo3
#   W (/root/rocola-trabajo/fase11/sustitucion/prueba; se rehace), API y FALSO (la API falsa y el Soloist falso compilados; se compilan si
#   faltan o cambiaron, con el candado de lo pesado)
# Cada comprobacion: BIEN o MAL en una linea; al final «TODO BIEN (N comprobaciones)» o cuantas MAL (y sale con 1).
# (junta 3, revision) con ROCOLA_OS=1 el cielo pide el lugar y el clima por internet sin llave, y la letra va a LRCLIB: en la prueba,
# todo eso va al sumidero 127.0.0.1:7 (nada escucha) para no depender de la red ni de lo que conteste un servicio de fuera; una escena
# que ponga su propio falso lo pone delante y manda
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SX="$G/../spotify-xp"; CA="$G/../catalogo"
prog="${1:?uso: prueba.sh PROGRAMA [escenas]}"; shift
partes="${*:-reglas isrc titulo sinpareja nx corte forma frena apagado sinllave sinsesion caida atasca seguida apagon tarde nivelmp3 sombra mudo fallo3 redlenta medida sustnivel sustfija adelanta}"
W=${W:-/root/rocola-trabajo/fase11/sustitucion/prueba}
API=${API:-/root/rocola-trabajo/fase11/sustitucion/api-falsa}
FALSO=${FALSO:-/root/rocola-trabajo/fase11/sustitucion/falso}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
entre() { python3 -c "import sys; v=float(sys.argv[1]); sys.exit(0 if float(sys.argv[2]) <= v <= float(sys.argv[3]) else 1)" "$1" "$2" "$3"; }

# ---------- lo que hace falta: la API falsa, el Soloist falso y la tarjeta con reloj ----------
compila() {   # PROYECTO FUENTE SALIDA DLL
  # (se rehace si su Program.cs no es el de esta rama: la carpeta la comparten los agentes de varias ramas; antes contaba la fecha)
  if [ ! -f "$3/$4" ] || ! cmp -s "$2" "$3/Program.cs"; then
    echo "(compilando $(basename "$1") en $3)"; mkdir -p "$3"
    flock /root/rocola-trabajo/fase11/falsos.lock dotnet build "$1" -c Release -o "$3" --disable-build-servers -p:UseSharedCompilation=false \
      -p:BaseIntermediateOutputPath="$3/obj/" > "$3/build.txt" 2>&1 || { cat "$3/build.txt"; exit 1; }
    cp "$2" "$3/Program.cs"
  fi
}
compila "$CA/ApiFalsa/ApiFalsa.csproj" "$CA/ApiFalsa/Program.cs" "$API" api-falsa.dll
compila "$SX/SoloistFalso/SoloistFalso.csproj" "$SX/SoloistFalso/Program.cs" "$FALSO" soloist-falso.dll
AL=$(dirname "$FALSO")/alsa; mkdir -p "$AL"
[ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1

# ---------- la biblioteca inventada (una vez) ----------
# mp3 NOMBRE HZ SEG KBPS ENVOLVENTE(0,1) TITULO ARTISTA DISCO [ISRC]
M=$W/mp3; mkdir -p "$M"
mp3() {
  local f="$M/$1.mp3" vol="volume=1"
  [ "$5" = 1 ] && vol="volume='pow(10,(9*sin(2*PI*t/14)+4*sin(2*PI*t/4.6))/20)':eval=frame"
  ffmpeg -hide_banner -loglevel error -y -f lavfi -i "sine=frequency=$2:sample_rate=44100:duration=$3" -af "$vol" -ac 2 -c:a libmp3lame -b:a "$4k" \
    -id3v2_version 3 -metadata title="$6" -metadata artist="$7" -metadata album="$8" ${9:+-metadata TSRC="$9"} "$f" || exit 1
}
mp3 bolero 330 32 96 1 "Bolero de Prueba" "Trio Calidad" "Joyas de Prueba" MXA112600001
mp3 vals 360 32 96 1 "Vals Sin Codigo" "Trio Calidad" "Joyas de Prueba"
mp3 cumbia 390 32 96 1 "Cumbia Otra Forma" "Trio Calidad" "Joyas de Prueba" MXA112600003
mp3 son 300 32 96 1 "Son Que No Llega" "Trio Calidad" "Joyas de Prueba" MXA112600005
mp3 danzon 270 12 96 1 "Danzon Huerfano" "Trio Calidad" "Joyas de Prueba" MXA112600009
mp3 cortada 240 32 96 1 "Cumbia Cortada" "Trio Calidad" "Joyas de Prueba" MXA112600006
mp3 buena 210 10 320 0 "Buena Calidad" "Grupo Bueno" "Disco Bueno"
mp3 relleno 180 20 320 0 "Relleno" "Grupo Bueno" "Disco Bueno"
# datos NOMBRE: la carpeta de datos de la escena (sin nada aprendido) con su musica (la de la rocola esta junto a los datos: «musica»)
datos() {
  local d="$W/datos-$1"; rm -rf "$d"; mkdir -p "$d/musica/Trio Calidad/Joyas de Prueba" "$d/musica/Grupo Bueno/Disco Bueno"
  cp "$DATOS0/rocola_teclas.txt" "$d/"   # (las teclas de las escenas de ventanas: moneda 67, poner 13...)
  local t=1; for x in bolero vals cumbia son danzon cortada; do cp "$M/$x.mp3" "$d/musica/Trio Calidad/Joyas de Prueba/0$t $x.mp3"; t=$((t + 1)); done
  cp "$M/buena.mp3" "$d/musica/Grupo Bueno/Disco Bueno/01 buena.mp3"; cp "$M/relleno.mp3" "$d/musica/Grupo Bueno/Disco Bueno/02 relleno.mp3"
  printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
  echo "$d"
}
# siembra DATOS LINEA...: rocola_spotify_pares.txt con esas lineas (RUTA se cambia por la de su MP3; BYTES y FECHA, las del archivo)
siembra() {
  local d="$1"; shift
  python3 - "$d" "$@" <<'EOP'
import os, sys
d = sys.argv[1]; out = ["ROCOLA-SPOTIFY-PARES v1"]
for l in sys.argv[2:]:
    c = l.split('\t')
    if c[0].startswith('MP3:'):
        r = os.path.join(d, 'musica/Trio Calidad/Joyas de Prueba', c[0][4:])
        st = os.stat(r); c[0] = r; c[1] = str(st.st_size); c[2] = str(st.st_mtime_ns // 100 + 621355968000000000)
    out.append('\t'.join(c))
open(os.path.join(d, 'rocola_spotify_pares.txt'), 'w').write('\n'.join(out) + '\n')
EOP
}

# LA API FALSA de la escena (un puerto nuevo) y sus peticiones
P=$((24000 + $$ % 10000))
apifalsa() { local o="$W/$1/api"; mkdir -p "$o"; P=$((P + 1)); dotnet "$API/api-falsa.dll" $P "$o" id-de-prueba secreto-de-prueba refresco-1 > "$o/salida.txt" 2>&1 & APIPID=$!
  for i in $(seq 1 100); do [ -f "$o/listo" ] && break; sleep 0.1; done; : > "$o/peticiones.txt"; }
control() { curl -s --noproxy '*' "http://127.0.0.1:$P/control/$1" > /dev/null; }
v1() { local n; n=$(grep -c ' /v1/' "$W/$1/api/peticiones.txt" 2>/dev/null); echo "${n:-0}"; }

# abre NOMBRE DATOS "PULSA" "ORDENES" SEGUNDOS SENAL [VAR=valor...]: la rocola con esos datos y las teclas PULSA (ROCOLA_PULSA); las ORDENES
# («SEG:pon FINAL;SEG:mira;SEG:copia;SEG:429») a su hora: «pon» y «mira» al doble (prueba-xp), «copia» copia los estados de /run y «429» le dice
# a la API falsa que la siguiente conteste 429 (120 s). A los SEGUNDOS, la SENAL. Deja en $W/NOMBRE: salida.txt, traza.txt, run/, falso.txt,
# sonado.raw, registro.txt, frec.txt, salio.
abre() {
  local n="$1" d="$2" pulsa="$3" ord="$4" seg="$5" sen="$6"; shift 6
  local o="$W/$n"; mkdir -p "$o/run" "$o/soloist"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  file "%s"  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/sonado.raw" "$o/registro.txt" > "$o/alsa.conf"
  local T0; T0=$(date +%s.%N)
  ( cd "$d" && exec env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 ROCOLA_TRAZA_VENTANAS="$o/traza.txt" \
      ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" \
      ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" \
      ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" \
      SOLOIST_FALSO_LOG="$o/falso.txt" VIGILANTE_FALSO_LOG="$o/vigilante.txt" "$@" "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local p=$!
  ( IFS=';'; for x in $ord; do [ -z "$x" ] && continue; s="${x%%:*}"; l="${x#*:}"
      while [ "$(echo "$(date +%s.%N) - $T0 < $s" | bc)" = 1 ]; do sleep 0.1; done
      mkdir -p "$o/run/rocola-xp/spotify"
      case "$l" in
        copia) cp "$o/run/rocola-xp/spotify/estado" "$o/estado.txt" 2>/dev/null; cp "$o/run/rocola-xp/spotify/calidad" "$o/calidad.txt" 2>/dev/null ;;
        429) control "429?seg=120" ;;
        5xx) control "5xx?n=1000" ;;
        pide\ *) echo "$l" >> "$o/run/rocola-xp/spotify/prueba-pide" ;;   # (la escena sombra: el doble de spotify-prueba pide como el buscador)
        *) echo "$l" >> "$o/run/rocola-xp/spotify/prueba-xp" ;;
      esac; done ) &
  local q=$!
  sleep "$seg"; kill $q 2>/dev/null
  [ "$sen" != NADA ] && kill -"$sen" $p 2>/dev/null
  ( sleep 40; kill -KILL $p 2>/dev/null ) & local v=$!
  wait $p; echo $? > "$o/salio"; kill $v 2>/dev/null; wait $v 2>/dev/null
  [ -f "$o/sonado.raw" ] && python3 "$SX/frecuencias.py" "$o/sonado.raw" "$([ -f "$o/registro.txt" ] && echo "$o/registro.txt" || echo 44100)" > "$o/frec.txt"
  rm -f "$o/sonado.raw"
}
fin() { kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null; }
oye() { [ -f "$1" ] || { echo 0.00; return; }; awk -v f="$2" '$3>=f-15 && $3<=f+15 {s+=$2-$1} END {printf "%.2f\n", s+0}' "$1"; }
primero() { awk -v f="$2" '$3>=f-15 && $3<=f+15 && $2-$1>=0.3 {print $1; exit}' "$1"; }
ultimo() { awk -v f="$2" '$3>=f-15 && $3<=f+15 && $2-$1>=0.3 {u=$2} END {print u+0}' "$1"; }
log() { echo "$W/$1/run/rocola-xp/spotify/prueba-xp.log"; }
cal() { sed -n "s/^$2=//p" "$W/$1/calidad.txt" 2>/dev/null; }
bit() { echo "$1/rocola_os_bitacora.txt"; }
par() { awk -F'\t' -v r="$2" 'index($1, r) > 0 {print}' "$1/rocola_spotify_pares.txt" 2>/dev/null; }   # el renglon de la tabla de esa cancion
# los renglones de la tabla, sin la ruta: solo ids de Spotify, ISRC, numeros y «isrc»/«titulo»
solo_numeros() { awk -F'\t' 'NR > 1 && $0 !~ /^#/ { for (i = 2; i <= NF; i++) if ($i !~ /^(-|-?[0-9.]+|[0-9A-Za-z]+|isrc|titulo)$/) { print "raro: " $i; bad=1 } } END { exit bad }' "$1/rocola_spotify_pares.txt"; }
ROS=${ROS:-"ROCOLA_OS=spotify,calidad_spotify,calidad-prueba"}   # (2-12-2026: se puede dar desde fuera, p. ej. con medida_nueva para probar la medida de la sustituida)
ROSM="$ROS"; case "$ROSM" in *medida_nueva*|ROCOLA_OS=1) ;; *) ROSM="$ROSM,medida_nueva" ;; esac   # (31-12-2026) corte y atasca van con horas fijas: sin medida_nueva las medidas nunca se leen y cada cancion espera 10 s
sec() { echo "== $1"; }
cuota() { local b k; b=$(grep -c ' /v1/search ' "$W/$1/api/peticiones.txt" 2>/dev/null); k=$(grep -c '/api/token' "$W/$1/api/peticiones.txt" 2>/dev/null)
  echo "   cuota de la escena $1: $(v1 $1) peticiones a /v1 (${b:-0} busquedas) y ${k:-0} de la llave"; }
export -f par

# ---------------------------------------------------------------- reglas: las de A, B y C con casos inventados, y lo que se lee de los MP3
if [[ " $partes " == *" reglas "* ]]; then
  sec "reglas (rocola-xp --prueba-calidad)"
  ROCOLA_PANTALLA=fuera:64x64 "${RX[@]}" --prueba-calidad "$M/bolero.mp3" "$M/vals.mp3" "$M/buena.mp3" > "$W/reglas.txt" 2>&1; r=$?
  grep -v '^Pantalla' "$W/reglas.txt" | sed 's/^/   /'
  si "reglas: la orden sale con 0 y TODO BIEN ($(grep -c '^BIEN' "$W/reglas.txt") reglas)" bash -c "[ $r = 0 ] && grep -q '^TODO BIEN' '$W/reglas.txt' && ! grep -q '^MAL' '$W/reglas.txt'"
  si "reglas: el MP3 de 96 kbps CBR suena peor y trae su ISRC; el de 320 kbps no" bash -c "grep -q 'bolero.mp3: 96 kbps, 44100 Hz, 32... ms, ISRC MXA112600001, «Bolero de Prueba» de «Trio Calidad» en «Joyas de Prueba»; suena peor (sin el corte): si, 96 kbps' '$W/reglas.txt' && grep -q 'buena.mp3: 320 kbps.*suena peor (sin el corte): no' '$W/reglas.txt'"
fi

# ---------------------------------------------------------------- isrc: una mala con pareja por ISRC suena desde Spotify, invisible
if [[ " $partes " == *" isrc "* ]]; then
  sec "isrc (la pareja por su ISRC; suena desde Spotify sin que nada cambie; V2 con la mediana de 5; V1 y C; la segunda vez, con su medida)"
  d=$(datos isrc); apifalsa isrc
  # (V2: cinco canciones de otras rutas ya medidas desde Spotify: la primera vez se nivela con su mediana)
  L5=(); for k in 1 2 3 4 5; do L5+=("/no/existe/otra$k.mp3	1	1	f300d030m1z$k	-	30000	30000	1	1	-$((k + 2)).0	-$((k + 4)).0	-$((k + 7)).0	0.95	isrc"); done
  siembra "$d" "${L5[@]}"
  abre isrc "$d" "7:67" "9:pon relleno.mp3;9.5:pon 01 bolero.mp3;45:mira;64:pon relleno.mp3;64.6:pon 01 bolero.mp3;90:mira;90.5:copia" 91 USR1 $ROS
  fin; o="$W/isrc"; f="$o/frec.txt"; b=$(bit "$d")
  sed 's/^/   /' "$(log isrc)"; grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota isrc
  si "isrc: sale con 0" test "$(cat $o/salio)" = 0
  si "isrc: las dos pedidas cobran como XP: relleno 4->3 y la mala 3->2 (y la segunda vez 2->1, 1->0)" bash -c "grep -q 'pon relleno.mp3 creditos 4->3' '$(log isrc)' && grep -q 'pon 01 bolero.mp3 creditos 3->2' '$(log isrc)' && grep -q 'pon 01 bolero.mp3 creditos 1->0' '$(log isrc)'"
  si "isrc: UNA peticion a la API en toda la escena, la del ISRC (y la llave)" bash -c "[ $(v1 isrc) = 1 ] && grep -q 'GET /v1/search app 200 q=isrc:MXA112600001' '$o/api/peticiones.txt'"
  si "isrc: la pareja es la de su ISRC" contiene "$b" "01 bolero.mp3: pareja por ISRC -> spotify:track:f440d032m1bo (1 peticiones)"
  si "isrc: el Soloist falso toco esa (play spotify:track:f440d032m1bo), dos veces" bash -c "[ \$(grep -c '\"play\".*spotify:track:f440d032m1bo' '$o/falso.txt') -ge 2 ]"
  t440=$(oye "$f" 440); t330=$(oye "$f" 330)
  si "isrc: se oyo la de Spotify (440 Hz: $t440 s = 32 s la primera + la segunda hasta el cierre) y nada del MP3 (330 Hz: $t330 s)" bash -c "python3 -c 'import sys; sys.exit(0 if 34 <= $t440 <= 40 and $t330 <= 0.1 else 1)'"
  si "isrc: la pantalla es la de tu cancion: lo que suena es el MP3 con su titulo, su artista y su disco (y el lector, el de Spotify)" bash -c "grep -q '^mira .*01 bolero.mp3 | Bolero de Prueba | Trio Calidad | Joyas de Prueba | .* | lector=spotify creditos=2 cola=0' '$(log isrc)'"
  # (27-11-2026, la sustituida suena con el nivel de tu MP3) con la medida de tu MP3, la primera vez se nivela con tu MP3 mas la mediana de lo que las
  # de Spotify se apartan de las suyas, y solo con 3 o mas parejas con las DOS medidas; las 5 sembradas son de otras rutas, sin medida de tu MP3 (la
  # mediana de las de Spotify, V2, solo vale para un MP3 aun sin medir): la primera vez queda «igual que tu MP3»
  # (2-12-2026: puesta al dia con la cadena nueva. Esta escena corre SIN la medida de canciones -su lista de funciones no la nombra-: las dos
  # veces la de Spotify sale «sin medir», con la ganancia fija estimada. La medida de la de Spotify, su guardado por id y la segunda vez «con su
  # medida» se comprueban en la escena «medida», que la enciende como va en la rocola. Lo de V1 -«medida al limite», la medida en la tabla de
  # parejas y la cuenta «medidas»- era de la cadena vieja.)
  si "isrc: la primera vez, como sombra de tu MP3 en la cadena nueva y sin medir lo de Spotify (ganancia fija estimada)" bash -c "grep -qE 'A 01 bolero.mp3 \(desde Spotify\): ganancia [-+0-9.]+ dB \(sin medir' '$b'"
  si "isrc: la forma salio la misma (C)" bash -c "grep -q '01 bolero.mp3: la forma -> misma' '$b'"
  si "isrc: la segunda vez, otra vez por la cadena nueva y sin preguntar (una sola busqueda de su pareja)" bash -c "[ \$(grep -c 'A 01 bolero.mp3 (desde Spotify): ganancia ' '$b') = 2 ] && [ \$(grep -c '01 bolero.mp3 suena peor' '$b') = 1 ]"
  si "isrc: la tabla: su renglon con el id, el ISRC y confirmada (1)" bash -c "par '$d' '01 bolero.mp3' | awk -F'\t' '\$4==\"f440d032m1bo\" && \$5==\"MXA112600001\" && \$8==1 {ok=1} END {exit !ok}'"
  si "isrc: la tabla solo lleva rutas, ids y numeros" solo_numeros "$d"
  si "isrc: lo mas sonado y las estadisticas son las de tu cancion (rocola_stats.txt la cuenta; nada de spotify:)" bash -c "grep -q '01 bolero.mp3' '$d/rocola_stats.txt' && ! grep -q 'spotify:' '$d/rocola_stats.txt'"
  si "isrc: ni cobrada ni devuelta como de Spotify (rocola_spotify.txt sin COBRADA ni DEVUELTA)" bash -c "! grep -qE 'COBRADA|DEVUELTA' '$d/rocola_spotify.txt'"
  si "isrc: ninguna tabla de lo aprendido de XP con «spotify:» (R7)" bash -c "! grep -rlsF 'spotify:' '$d' --include='rocola_*.txt' | grep -vE 'rocola_spotify.txt|rocola_os_bitacora.txt|rocola_error.txt|rocola_estado.txt' | grep -q ."
  si "isrc: el estado: 2 desde Spotify, 1 confirmada, 0 al MP3" bash -c "[ '$(cal isrc desde_spotify)/$(cal isrc confirmadas)/$(cal isrc al_mp3)' = '2/1/0' ]"
fi

# ---------------------------------------------------------------- adelanta (spotify-6): tu MP3 que va a sonar desde Spotify se adelanta como las de Spotify
if [[ " $partes " == *" adelanta "* ]]; then
  sec "adelanta (la sustituida que sigue se le pide a Soloist antes; con SOLOIST_FALSO_LENTO=1; con y sin spotify_adelanta_sustituidas)"
  declare -A hueco
  for v in 1 0; do
    d=$(datos adelanta-$v); apifalsa adelanta-$v; printf 'spotify_adelanta_sustituidas=%s\r\n' $v >> "$d/rocola_os.txt"
    siembra "$d" "MP3:01 bolero.mp3	1	1	f440d032m1bo	MXA112600001	32000	32000	1	1	-3.0	-5.0	-8.0	0.95	isrc"
    abre adelanta-$v "$d" "7:67" "9:pon relleno.mp3;9.5:pon 01 bolero.mp3;45:copia" 48 TERM $ROS SOLOIST_FALSO_LENTO=1
    fin; o="$W/adelanta-$v"; f="$o/frec.txt"
    a=$(ultimo "$f" 180); b=$(primero "$f" 440); hueco[$v]=$(python3 -c "print(round(float('${b:-0}')-float('$a'),2))")
    echo "   (con $v: el MP3 acaba en $a s, la de Spotify empieza en $b s: silencio ${hueco[$v]} s)"
    grep -E 'adelantado|COBRADA|DEVUELTA' "$d/rocola_spotify.txt" | sed 's/^/   /'
    si "adelanta-$v: se oyo la de Spotify (440 Hz) y las dos cobraron como XP, sin creditos de Spotify" bash -c "[ -n '$b' ] && grep -q 'pon 01 bolero.mp3 creditos 3->2' '$(log adelanta-$v)' && ! grep -qE 'COBRADA|DEVUELTA' '$d/rocola_spotify.txt'"
  done
  si "adelanta-1: se adelanto y se uso" grep -q 'play adelantado usado: spotify:track:f440d032m1bo' "$W/datos-adelanta-1/rocola_spotify.txt"
  si "adelanta-0: con la clave en 0 no se adelanta" bash -c "! grep -q 'play adelantado' '$W/datos-adelanta-0/rocola_spotify.txt'"
  si "adelanta: el silencio baja al menos 0,8 s (${hueco[0]} -> ${hueco[1]})" python3 -c "import sys; sys.exit(0 if ${hueco[0]}-${hueco[1]} >= 0.8 else 1)"
  # sin poder tocarla, vuelve a tu MP3 como hoy
  d=$(datos adelanta-n); apifalsa adelanta-n
  siembra "$d" "MP3:01 bolero.mp3	1	1	f440d032m1bo	MXA112600001	32000	32000	1	1	-3.0	-5.0	-8.0	0.95	isrc"
  abre adelanta-n "$d" "7:67" "9:pon relleno.mp3;9.5:pon 01 bolero.mp3;58:copia" 60 TERM $ROS SOLOIST_FALSO_NOTOCA=1
  fin; f="$W/adelanta-n/frec.txt"
  si "adelanta-n: Soloist no toca: suena tu MP3 (330 Hz), sin mover creditos" bash -c "[ \$(python3 -c \"print(int($(oye "$f" 330)>5))\") = 1 ] && grep -q 'pon 01 bolero.mp3 creditos 3->2' '$(log adelanta-n)' && ! grep -q 'DEVUELTA' '$d/rocola_spotify.txt'"
fi

# ---------------------------------------------------------------- titulo: sin ISRC, la regla 2 (y una buena no se toca)
if [[ " $partes " == *" titulo "* ]]; then
  sec "titulo (sin ISRC: regla 2 entre el recopilatorio, la en vivo y la de otro artista; la buena, ni una peticion)"
  d=$(datos titulo); apifalsa titulo
  abre titulo "$d" "7:67" "9:pon relleno.mp3;9.5:pon 02 vals.mp3;10:pon 01 buena.mp3;45:mira;82:copia" 83 TERM $ROS
  fin; o="$W/titulo"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota titulo
  si "titulo: sale con 0" test "$(cat $o/salio)" = 0
  si "titulo: UNA peticion, la de titulo y artista" bash -c "[ $(v1 titulo) = 1 ] && grep -q 'q=track:\"Vals Sin Codigo\" artist:\"Trio Calidad\"' '$o/api/peticiones.txt'"
  si "titulo: la de su disco (con acento en Spotify), ni la del recopilatorio, ni la en vivo, ni la de otro artista" contiene "$b" "02 vals.mp3: pareja por titulo y artista -> spotify:track:f550d032m1va"
  si "titulo: se oyo la de su disco (550 Hz: $(oye "$f" 550) s) y nada de las otras (560/570/580: $(oye "$f" 560) $(oye "$f" 570) $(oye "$f" 580)) ni del MP3 (360: $(oye "$f" 360))" bash -c "python3 -c 'import sys; sys.exit(0 if 31.5 <= $(oye "$f" 550) <= 32.5 and $(oye "$f" 360) + $(oye "$f" 570) + $(oye "$f" 580) <= 0.1 else 1)'"
  si "titulo: la buena (320 kbps) suena como siempre (210 Hz: $(oye "$f" 210) s) y ni se busca (ni la de relleno: buenas=2)" bash -c "python3 -c 'import sys; sys.exit(0 if 9.5 <= $(oye "$f" 210) <= 10.5 else 1)' && ! grep -F '[calidad_spotify]' '$b' | grep -q '01 buena.mp3' && [ '$(cal titulo buenas)' = 2 ]"   # (2-12-2026: solo los renglones de la sustitucion; la cadena nueva nombra cada cancion al armarla)
  si "titulo: la primera vez, como sombra de tu MP3 en la cadena nueva y sin medir lo de Spotify (2-12-2026: el renglon de la cadena nueva)" bash -c "grep -qE 'A 02 vals.mp3 \(desde Spotify\): ganancia [-+0-9.]+ dB \(sin medir' '$b'"
fi

# ---------------------------------------------------------------- sinpareja: suena el MP3 y no se vuelve a preguntar (en la sesion ni en la siguiente)
if [[ " $partes " == *" sinpareja "* ]]; then
  sec "sinpareja (dos peticiones -ISRC y titulo- y nada; ni otra vez en la sesion, ni en la siguiente)"
  d=$(datos sinpareja); apifalsa sinpareja
  abre sinpareja "$d" "7:67" "9:pon relleno.mp3;9.5:pon 05 danzon.mp3;42.5:pon 05 danzon.mp3;55:copia" 56 TERM $ROS
  fin; o="$W/sinpareja"; f="$o/frec.txt"; b=$(bit "$d")
  apifalsa sinpareja2; abre sinpareja2 "$d" "7:67" "9:pon 05 danzon.mp3;20:copia" 21 TERM $ROS; fin
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota sinpareja; cuota sinpareja2
  si "sinpareja: salen con 0" test "$(cat $o/salio)$(cat $W/sinpareja2/salio)" = 00
  si "sinpareja: DOS peticiones (la del ISRC no dio nada: la de titulo y artista)" bash -c "[ $(v1 sinpareja) = 2 ] && grep -q 'q=isrc:MXA112600009' '$o/api/peticiones.txt' && grep -q 'q=track:\"Danzon Huerfano\"' '$o/api/peticiones.txt'"
  si "sinpareja: se apunta sin pareja" contiene "$b" "05 danzon.mp3: sin pareja (sin resultados; 2 peticiones)"
  si "sinpareja: suena su MP3 las dos veces (270 Hz: $(oye "$f" 270) s de 24)" entre "$(oye "$f" 270)" 23 24.6
  si "sinpareja: la sesion siguiente no pregunta (0 peticiones) y lo dice" bash -c "[ $(v1 sinpareja2) = 0 ] && grep -q 'sin pareja (buscada hace 0 dias): no se vuelve a preguntar' '$b'"
  si "sinpareja: y suena su MP3 (270 Hz: $(oye "$W/sinpareja2/frec.txt" 270) s)" entre "$(oye "$W/sinpareja2/frec.txt" 270)" 10 12.5
  si "sinpareja: la tabla lo guarda sin id (con su fecha)" bash -c "par '$d' '05 danzon.mp3' | awk -F'\t' '\$4==\"-\" && \$9>1700000000 {ok=1} END {exit !ok}'"
fi

# ---------------------------------------------------------------- nx: Spotify no empieza: a los 6 s, el MP3 entero, un solo credito
if [[ " $partes " == *" nx "* ]]; then
  sec "nx (Spotify no empieza a sonar: a los 6 s tu MP3 entero, desde el principio, sin aviso ni cobro de mas)"
  d=$(datos nx); apifalsa nx
  abre nx "$d" "7:67" "9:pon relleno.mp3;9.5:pon 04 son.mp3;50:mira;71:copia" 72 TERM $ROS
  fin; o="$W/nx"; f="$o/frec.txt"; b=$(bit "$d")
  sed 's/^/   /' "$(log nx)"; grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota nx
  r=$(ultimo "$f" 180); s=$(primero "$f" 300)
  si "nx: sale con 0" test "$(cat $o/salio)" = 0
  si "nx: suena desde Spotify, que no empieza (play spotify:track:nxsonnollega)" bash -c "grep -q 'suena desde Spotify: 04 son.mp3 -> spotify:track:nxsonnollega' '$b' && grep -q '\"play\".*nxsonnollega' '$o/falso.txt'"
  si "nx: vuelve a tu MP3 a los 6 s, desde el principio" contiene "$b" "vuelve a tu MP3: 04 son.mp3 (Spotify no empezo a sonar en 6 s), desde el principio"
  si "nx: el MP3 empezo unos 6 s despues de acabar el relleno (de 5,5 a 9 s: ${r:-?} -> ${s:-?})" entre "$(echo "${s:-0} - ${r:-0}" | bc)" 5.5 9
  si "nx: y sono entero (300 Hz: $(oye "$f" 300) s de 32)" entre "$(oye "$f" 300)" 31.5 32.5
  si "nx: un solo credito por cancion (4 -> 3 -> 2), nada devuelto ni cobrado de mas" bash -c "grep -q 'pon 04 son.mp3 creditos 3->2' '$(log nx)' && grep -q 'creditos=2' '$(log nx)' && ! grep -qE 'DEVUELTA|COBRADA' '$d/rocola_spotify.txt'"
  si "nx: y a media cancion la rocola sigue con su MP3 (lector=xp)" bash -c "grep -q '^mira .*04 son.mp3 | Son Que No Llega .* | lector=xp' '$(log nx)'"
  si "nx: ningun aviso de XP de mas (ni «No se pudo reproducir»)" nocontiene "$o/traza.txt" "No se pudo reproducir"
  si "nx: el estado: al_mp3=1" test "$(cal nx al_mp3)" = 1
fi

# ---------------------------------------------------------------- corte: se corta a media cancion: tu MP3 desde donde iba
if [[ " $partes " == *" corte "* ]]; then
  sec "corte (Spotify se corta a media cancion, con mas de 10 s sonados: tu MP3 sigue desde donde iba)"
  d=$(datos corte); apifalsa corte
  abre corte "$d" "7:67" "9:pon relleno.mp3;9.5:pon 06 cortada.mp3;74:copia" 75 TERM $ROSM SOLOIST_FALSO_GUION="42:corta"
  fin; o="$W/corte"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota corte
  t770=$(oye "$f" 770); t240=$(oye "$f" 240); desde=$(sed -n 's/.*vuelve a tu MP3: 06 cortada.mp3 .*desde \([0-9.]*\) s.*/\1/p' "$b" | head -1)
  si "corte: sale con 0" test "$(cat $o/salio)" = 0
  si "corte: sono desde Spotify mas de 10 s y se corto (770 Hz: $t770 s)" entre "$t770" 10 25
  si "corte: vuelve a tu MP3 desde donde iba (${desde:-?} s)" bash -c "[ -n '$desde' ] && python3 -c 'import sys; sys.exit(0 if abs($desde - $t770) <= 1.5 else 1)'"
  si "corte: y suena el resto del MP3 (240 Hz: $t240 s; 32 - ${desde:-?})" bash -c "python3 -c 'import sys; sys.exit(0 if abs($t240 - (32 - ${desde:-0})) <= 1.2 else 1)'"
  si "corte: sin devolver ni cobrar como de Spotify" bash -c "! grep -qE 'DEVUELTA|COBRADA' '$d/rocola_spotify.txt'"
fi

# ---------------------------------------------------------------- forma: la de Spotify es otra grabacion (r < 0,55): se descarta
if [[ " $partes " == *" forma "* ]]; then
  sec "forma (la de Spotify con otra forma: se apunta como otra y ya no se sustituye)"
  d=$(datos forma); apifalsa forma
  abre forma "$d" "7:67" "9:pon relleno.mp3;9.5:pon 03 cumbia.mp3;67:pon 03 cumbia.mp3;77:mira;78:copia" 79 TERM $ROS
  fin; o="$W/forma"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota forma
  rr=$(sed -n 's/.*03 cumbia.mp3: la forma -> otra (r \([-0-9.]*\),.*/\1/p' "$b")
  si "forma: sale con 0" test "$(cat $o/salio)" = 0
  si "forma: la primera vez sono desde Spotify (660 Hz: $(oye "$f" 660) s)" entre "$(oye "$f" 660)" 31.5 32.5
  si "forma: se comparo y es otra (r ${rr:-?} < 0,55)" bash -c "[ -n '$rr' ] && python3 -c 'import sys; sys.exit(0 if $rr < 0.55 else 1)'"
  si "forma: la tabla la marca como otra (-1)" bash -c "par '$d' '03 cumbia.mp3' | awk -F'\t' '\$8==-1 {ok=1} END {exit !ok}'"
  si "forma: la segunda vez, tu MP3 (390 Hz: $(oye "$f" 390) s; lector=xp) y ni una peticion mas" bash -c "grep -q '^mira .*03 cumbia.mp3 .* lector=xp' '$(log forma)' && [ $(v1 forma) = 1 ] && python3 -c 'import sys; sys.exit(0 if $(oye "$f" 390) >= 8 else 1)'"
fi

# ---------------------------------------------------------------- frena: 429 en la busqueda
if [[ " $partes " == *" frena "* ]]; then
  sec "frena (429 en la busqueda: nada se apunta, suena tu MP3 y no se pregunta mas)"
  d=$(datos frena); apifalsa frena
  abre frena "$d" "7:67" "8:429;9:pon relleno.mp3;9.5:pon 01 bolero.mp3;12:pon 02 vals.mp3;39:mira;40:copia" 41 TERM $ROS
  fin; o="$W/frena"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota frena
  si "frena: sale con 0" test "$(cat $o/salio)" = 0
  si "frena: una sola peticion a /v1, la del 429" bash -c "[ $(v1 frena) = 1 ] && grep -q ' 429 q=isrc:MXA112600001' '$o/api/peticiones.txt'"
  si "frena: no se apunta nada (la busqueda no llego: Spotify frena)" bash -c "grep -q '01 bolero.mp3: la busqueda de su pareja no llego (Spotify frena)' '$b' && [ -z \"\$(par '$d' '01 bolero.mp3')\" ]"
  si "frena: la siguiente mala ni se pregunta" contiene "$b" "02 vals.mp3 suena peor (96 kbps): no se busca su pareja (Spotify frena (429); si sigue en la cola, se vuelve a mirar en 5 min)"
  # (revision «sonido-cuota-y-fallos»: antes, frenando, cada segundo un renglon y la cabecera leida otra vez por cada mala de la cola)
  si "frena: un solo renglon por cancion en toda la escena (vals $(grep -c '02 vals.mp3 suena peor' "$b"), bolero $(grep -c '01 bolero.mp3: la busqueda de su pareja no llego' "$b"))" bash -c "[ \$(grep -c '02 vals.mp3 suena peor' '$b') = 1 ] && [ \$(grep -c '01 bolero.mp3: la busqueda de su pareja no llego' '$b') = 1 ]"
  # (lo que la rocola da por sonando con tu MP3 aqui y con la version de Spotify en «isrc»: lo mismo campo por campo, sin el lector)
  if [ -f "$(log isrc)" ]; then
    # (15-12-2026) la portada dibujada de F5 (encendida de fabrica) se llama por la huella de la carpeta, que cambia con los datos de cada escena: cuenta como la misma
    a=$(grep '^mira ' "$(log isrc)" | head -1 | sed 's/.*musica\///; s/ | lector=.*//; s#[^|]*/rocola_portadas_dibujadas/[0-9a-f]*\.png#(portada dibujada)#')
    z=$(grep '^mira ' "$(log frena)" | head -1 | sed 's/.*musica\///; s/ | lector=.*//; s#[^|]*/rocola_portadas_dibujadas/[0-9a-f]*\.png#(portada dibujada)#')
    echo "   lo que suena con tu MP3: «$z»; con la de Spotify (isrc): «$a»"
    si "frena: lo que suena con tu MP3 es lo mismo, campo por campo, que con su version de Spotify (escena isrc)" test -n "$a" -a "$a" = "$z"
  fi
  si "frena: suena tu MP3 (330 Hz: $(oye "$f" 330) s) y nada de Spotify (440: $(oye "$f" 440))" bash -c "grep -q '^mira .*01 bolero.mp3 .* lector=xp' '$(log frena)' && python3 -c 'import sys; sys.exit(0 if $(oye "$f" 330) >= 7 and $(oye "$f" 440) <= 0.1 else 1)'"
fi

# ---------------------------------------------------------------- apagado: sin ROCOLA_OS, o con calidad_spotify=0: XP tal cual
if [[ " $partes " == *" apagado "* ]]; then
  sec "apagado (sin ROCOLA_OS; con ROCOLA_OS=1 y calidad_spotify=0; aun con la pareja en la tabla)"
  for v in sin cero; do
    d=$(datos apagado-$v); apifalsa apagado-$v
    # (solo el disco de la mala, para pedirla con las teclas de XP: moneda, entrar al disco, PONER la primera)
    rm -rf "$d/musica/Grupo Bueno"; siembra "$d" "MP3:01 bolero.mp3	0	0	f440d032m1bo	MXA112600001	32000	32000	1	1	-3	-5	-8	0.95	isrc"
    if [ $v = sin ]; then abre apagado-$v "$d" "7:67,9:13,10.5:13" "" 24 TERM env -u ROCOLA_OS
    else printf 'calidad_spotify=0\n' > "$d/rocola_os.txt"; abre apagado-$v "$d" "7:67,9:13,10.5:13" "" 24 TERM ROCOLA_OS=1; fi
    fin; o="$W/apagado-$v"; f="$o/frec.txt"; b=$(bit "$d")
    si "apagado-$v: sale con 0" test "$(cat $o/salio)" = 0
    si "apagado-$v: suena tu MP3 (330 Hz: $(oye "$f" 330) s) y nada de Spotify (440: $(oye "$f" 440))" bash -c "python3 -c 'import sys; sys.exit(0 if $(oye "$f" 330) >= 9 and $(oye "$f" 440) <= 0.1 else 1)'"
    si "apagado-$v: ni una peticion a la API" test "$(v1 apagado-$v)" = 0
    si "apagado-$v: nada de calidad_spotify (ni en la bitacora ni en /run) y la tabla sin tocar" bash -c "! grep -qs 'calidad_spotify\]' '$b' && [ ! -e '$o/run/rocola-xp/spotify/calidad' ] && [ \$(grep -c . '$d/rocola_spotify_pares.txt') = 2 ]"
  done
  si "apagado-cero: con ROCOLA_OS=1 la funcion no va (encendidas: sin calidad_spotify)" bash -c "grep -F 'encendidas:' '$W/datos-apagado-cero/rocola_os_bitacora.txt' | grep -v -q calidad_spotify"
fi

# ---------------------------------------------------------------- sinllave: sin la llave de la API: ni una peticion, tu MP3
if [[ " $partes " == *" sinllave "* ]]; then
  sec "sinllave (sin rocola_spotify_api.txt: ni una peticion, suena tu MP3)"
  d=$(datos sinllave); rm -f "$d/rocola_spotify_api.txt"; apifalsa sinllave
  abre sinllave "$d" "7:67" "9:pon 01 bolero.mp3;20:mira;21:copia" 22 TERM $ROS
  fin; o="$W/sinllave"; f="$o/frec.txt"; b=$(bit "$d")
  si "sinllave: sale con 0, ni una peticion (ni la llave) y lo dice" bash -c "[ '$(cat $o/salio)' = 0 ] && [ ! -s '$o/api/peticiones.txt' ] && grep -q '01 bolero.mp3 suena peor (96 kbps): no se busca su pareja (sin la llave de la API; ' '$b' && [ \$(grep -c '01 bolero.mp3 suena peor' '$b') = 1 ]"
  si "sinllave: suena tu MP3 (330 Hz: $(oye "$f" 330) s)" bash -c "grep -q '^mira .*01 bolero.mp3 .* lector=xp' '$(log sinllave)' && python3 -c 'import sys; sys.exit(0 if $(oye "$f" 330) >= 8 else 1)'"
fi

# ---------------------------------------------------------------- sinsesion: Soloist no arranca (sin sesion): tu MP3 al momento, aun con pareja
if [[ " $partes " == *" sinsesion "* ]]; then
  sec "sinsesion (Soloist no arranca: aunque la tabla tenga su pareja, tu MP3 al momento y ni una peticion)"
  d=$(datos sinsesion); apifalsa sinsesion
  siembra "$d" "MP3:01 bolero.mp3	0	0	f440d032m1bo	MXA112600001	32000	32000	1	1	-3	-5	-8	0.95	isrc" "MP3:02 vals.mp3	0	0	-	-	0	32000	0	$(date +%s)	-	-	-	-	-"
  abre sinsesion "$d" "7:67" "9:pon 01 bolero.mp3;9.5:pon 02 vals.mp3;20:mira;21:copia" 22 TERM $ROS ROCOLA_SOLOIST_BIN=/bin/true
  fin; o="$W/sinsesion"; f="$o/frec.txt"; b=$(bit "$d")
  t330=$(primero "$f" 330)
  si "sinsesion: sale con 0, ni una peticion" bash -c "[ '$(cat $o/salio)' = 0 ] && [ $(v1 sinsesion) = 0 ]"
  si "sinsesion: tu MP3 suena (330 Hz: $(oye "$f" 330) s, desde ${t330:-?} s del sonado: sin esperar los 6 s) y nada de Spotify" bash -c "grep -q '^mira .*01 bolero.mp3 .* lector=xp' '$(log sinsesion)' && [ -n '$t330' ] && python3 -c 'import sys; sys.exit(0 if $(oye "$f" 330) >= 8 and $t330 < 10.8 and $(oye "$f" 440) <= 0.1 else 1)'"   # (2-12-2026: la salida nueva tiene la tarjeta abierta desde el arranque y lo sonado empieza ahi: la cancion se pide a los 9 s; con los 6 s de espera saldria a los 15)
  si "sinsesion: no se sustituye ni se busca (Soloist sin sesion)" bash -c "! grep -q 'suena desde Spotify' '$b' && ! grep -q 'se busca su pareja' '$b'"
fi

# ================================================================ (revision «sonido-cuota-y-fallos»)
# ---------------------------------------------------------------- caida: la API en 503 todo el rato: dos peticiones (la y su reintento) y ya
if [[ " $partes " == *" caida "* ]]; then
  sec "caida (la API contesta 503 a todo: la busqueda no llega UNA vez y no se vuelve a preguntar cada segundo; suena tu MP3)"
  d=$(datos caida); apifalsa caida
  abre caida "$d" "7:67" "8:5xx;9:pon relleno.mp3;9.5:pon 01 bolero.mp3;45:mira;60:copia" 61 TERM $ROS
  fin; o="$W/caida"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota caida
  si "caida: sale con 0" test "$(cat $o/salio)" = 0
  si "caida: DOS peticiones a /v1 en 51 s con la mala en la cola y sonando (la del ISRC y su reintento de 5xx: $(v1 caida))" bash -c "[ $(v1 caida) = 2 ] && [ \$(grep -c ' 503 q=isrc:MXA112600001' '$o/api/peticiones.txt') = 2 ]"
  si "caida: un solo renglon (la API contesto 503) y se vuelve a mirar en 5 min" bash -c "[ \$(grep -c '01 bolero.mp3: la busqueda de su pareja no llego' '$b') = 1 ] && grep -q '01 bolero.mp3: la busqueda de su pareja no llego (la API contesto 503): nada se apunta; si sigue en la cola, se vuelve a mirar en 5 min' '$b'"
  si "caida: suena tu MP3 (330 Hz: $(oye "$f" 330) s; lector=xp) y nada se apunta en la tabla" bash -c "grep -q '^mira .*01 bolero.mp3 .* lector=xp' '$(log caida)' && python3 -c 'import sys; sys.exit(0 if $(oye "$f" 330) >= 25 else 1)' && [ -z \"\$(par '$d' '01 bolero.mp3')\" ]"
fi

# ---------------------------------------------------------------- atasca: Soloist se queda en «buffering» sin sonido a media cancion
if [[ " $partes " == *" atasca "* ]]; then
  sec "atasca (Soloist se queda en «buffering» sin mandar nada: a los 5 s tu MP3 desde donde iba, no a los 30; y la siguiente vez otra vez desde Spotify)"
  d=$(datos atasca); apifalsa atasca
  abre atasca "$d" "7:67" "9:pon relleno.mp3;9.5:pon 06 cortada.mp3;70:pon 06 cortada.mp3;105:copia" 106 TERM $ROSM,letra_cielo SOLOIST_FALSO_GUION="42:atasca;56:sigue"
  fin; o="$W/atasca"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota atasca
  p240=$(primero "$f" 240)
  a770=$(awk -v t="${p240:-0}" '$3>=755 && $3<=785 && $2<=t+0.05 {s+=$2-$1} END {printf "%.2f\n", s+0}' "$f")
  u770=$(awk -v t="${p240:-0}" '$3>=755 && $3<=785 && $2<=t+0.05 && $2-$1>=0.3 {u=$2} END {print u+0}' "$f")
  d770=$(awk -v t="${p240:-0}" '$3>=755 && $3<=785 && $1>t {s+=$2-$1} END {printf "%.2f\n", s+0}' "$f")
  desde=$(sed -n 's/.*vuelve a tu MP3: 06 cortada.mp3 (Spotify se atasco 5 s a media cancion), desde \([0-9.]*\) s.*/\1/p' "$b" | head -1)
  t240=$(oye "$f" 240)
  si "atasca: sale con 0" test "$(cat $o/salio)" = 0
  si "atasca: vuelve a tu MP3 por el atasco, desde donde iba (${desde:-?} s; sono de Spotify $a770 s)" bash -c "[ -n '$desde' ] && python3 -c 'import sys; sys.exit(0 if 10 <= $desde and abs($desde - $a770) <= 1.5 else 1)'"
  si "atasca: el hueco entre lo ultimo de Spotify y tu MP3, de 2,5 a 8 s y no los 30 del nucleo (${u770:-?} -> ${p240:-?}; 5 s de lo entregado, menos el colchon de la salida)" entre "$(echo "${p240:-0} - ${u770:-0}" | bc)" 2.5 8
  si "atasca: y suena el resto del MP3 (240 Hz: $t240 s; 32 - ${desde:-?})" bash -c "python3 -c 'import sys; sys.exit(0 if abs($t240 - (32 - ${desde:-0})) <= 1.5 else 1)'"
  # (la segunda vez se pide cuando tu MP3 ya acabo: XP no deja pedir la que suena)
  si "atasca: al volver a tu MP3, su letra se pide como la del MP3 (con su ajuste y su alineacion; barrido 70)" contiene "$b" "la misma cancion suena ahora de tu MP3"
  si "atasca: la siguiente vez, otra vez desde Spotify (dos «suena desde Spotify»; 770 Hz despues: $d770 s)" bash -c "[ \$(grep -c 'suena desde Spotify: 06 cortada.mp3' '$b') = 2 ] && python3 -c 'import sys; sys.exit(0 if $d770 >= 25 else 1)'"
  si "atasca: sin devolver ni cobrar como de Spotify, y al_mp3=1" bash -c "! grep -qE 'DEVUELTA|COBRADA' '$d/rocola_spotify.txt' && [ '$(cal atasca al_mp3)' = 1 ]"
fi

# ---------------------------------------------------------------- seguida: la pista que sigue del mismo disco, con la frontera continua
if [[ " $partes " == *" seguida "* ]]; then
  sec "seguida (la pista que sigue del mismo disco y empalma con musica: suena su MP3 por el relevo sin pausa de XP, sin hueco, aunque tenga pareja)"
  d=$(datos seguida); apifalsa seguida
  siembra "$d" "MP3:02 vals.mp3	0	0	f550d032m1va	-	32000	32000	1	1	-3	-5	-8	0.95	titulo"
  # (2-12-2026: con la medida de canciones encendida, como va en la rocola: sin la medida de la que suena no se sabe si la frontera es continua
  # -RocolaOsCalidadFronteraContinua- y el vals se sustituia. Con ella el relleno, un tono puro a 320 kbps, sale en la ficha como «falso 320» y
  # tambien se busca su pareja: son 2 peticiones y no 1.)
  abre seguida "$d" "7:67" "9:pon relleno.mp3;9.5:pon 01 bolero.mp3;10:pon 02 vals.mp3;75:mira;96:copia" 97 TERM $ROS,medida_nueva
  fin; o="$W/seguida"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; cuota seguida
  u440=$(ultimo "$f" 440); p360=$(primero "$f" 360)
  si "seguida: sale con 0" test "$(cat $o/salio)" = 0
  si "seguida: el bolero (su pareja por ISRC) suena desde Spotify (440 Hz: $(oye "$f" 440) s)" bash -c "[ $(v1 seguida) -le 2 ] && grep -q 'pareja por ISRC -> spotify:track:f440d032m1bo' '$b' && grep -q 'suena desde Spotify: 01 bolero.mp3' '$b' && python3 -c 'import sys; sys.exit(0 if 31 <= $(oye "$f" 440) <= 33 else 1)'"
  si "seguida: el vals, con pareja, suena de su MP3 (360 Hz: $(oye "$f" 360) s; 550: $(oye "$f" 550); lector=xp)" bash -c "! grep -q 'suena desde Spotify: 02 vals.mp3' '$b' && grep -q '^mira .*02 vals.mp3 .* lector=xp' '$(log seguida)' && python3 -c 'import sys; sys.exit(0 if $(oye "$f" 360) >= 30 and $(oye "$f" 550) <= 0.1 else 1)'"
  si "seguida: sin hueco entre las dos (${u440:-?} -> ${p360:-?})" entre "$(echo "${p360:-0} - ${u440:-0}" | bc)" -0.3 0.4
fi

# ---------------------------------------------------------------- apagon (revision «invisible-y-reglas»): tras un corte de luz con una
# sustituida sonando, el estado de XP es el de tus MP3 (nada de «spotify:»), lo pagado no se devuelve (R5 es solo para lo que se pidio de
# Spotify) ni se cobra otra vez, y al volver la rocola retoma como XP: la que sonaba desde el principio y la de la cola despues. (La de la
# cola es la 03 y no la 02: entre dos pistas seguidas de un disco continuo suena tu MP3 por el relevo de XP, RocolaOsCalidadEmpalma.)
if [[ " $partes " == *" apagon "* ]]; then
  sec "apagon (corte de luz con una sustituida sonando: el estado de XP es el de tus MP3; al volver, ni devuelve ni cobra)"
  d=$(datos apagon); apifalsa apagon
  siembra "$d" "MP3:01 bolero.mp3	0	0	f440d032m1bo	MXA112600001	32000	32000	1	1	-3	-5	-8	0.95	isrc" "MP3:03 cumbia.mp3	0	0	f660d032m1cu	MXA112600003	32000	32000	1	1	-3	-5	-8	0.95	isrc"
  abre apagon1 "$d" "7:67" "9:pon 01 bolero.mp3;9.3:pon 03 cumbia.mp3;17:mira" 21 KILL $ROS
  cp "$d/rocola_estado.txt" "$W/apagon-estado.txt" 2>/dev/null; fin; sleep 3
  apifalsa apagon2
  abre apagon2 "$d" "" "26:mira;52:mira;53:copia" 54 TERM $ROS
  fin; b=$(bit "$d"); e="$W/apagon-estado.txt"
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; sed 's/^/   1: /' "$(log apagon1)"; sed 's/^/   2: /' "$(log apagon2)"; tr -d '\r' < "$e" | sed 's/^/   estado: /'
  si "apagon: antes del corte sonaba desde Spotify (lector=spotify, 2 creditos, 1 en la cola)" bash -c "grep -q '^mira .*01 bolero.mp3 .* lector=spotify creditos=2 cola=1' '$(log apagon1)'"
  si "apagon: el estado de XP lleva tus MP3 (sonando el bolero, en la cola la cumbia), 2 creditos y nada de «spotify:»" bash -c "tr -d '\\r' < '$e' | grep -qx 'creditos=2' && tr -d '\\r' < '$e' | grep -q '^sonando=S|.*01 bolero.mp3$' && tr -d '\\r' < '$e' | grep -q '^cola=S|.*03 cumbia.mp3$' && ! grep -q 'spotify:' '$e'"
  si "apagon: al volver retoma la que sonaba, con los mismos 2 creditos (nada devuelto como de Spotify) y la de la cola detras" bash -c "grep -q '^mira .*01 bolero.mp3 .* creditos=2 cola=1' '$(log apagon2)' && grep -q '^mira .*03 cumbia.mp3 .* creditos=2 cola=0' '$(log apagon2)'"
  t440=$(oye "$W/apagon2/frec.txt" 440); t660=$(oye "$W/apagon2/frec.txt" 660); t330=$(oye "$W/apagon2/frec.txt" 330); t390=$(oye "$W/apagon2/frec.txt" 390)
  si "apagon: al volver el bolero suena UNA vez, entero, desde Spotify o tu MP3 (440+330: $t440+$t330 s) y la cumbia detras (660+390: $t660+$t390 s)" bash -c "python3 -c 'import sys; a=$t440+$t330; v=$t660+$t390; sys.exit(0 if 31 <= a <= 33 and 15 <= v <= 33 else 1)'"
  si "apagon: ni COBRADA ni DEVUELTA como de Spotify, ni avisos de credito devuelto" bash -c "! grep -qE 'COBRADA|DEVUELTA' '$d/rocola_spotify.txt' && ! grep -qs 'credito devuelto' '$W/apagon1/traza.txt' '$W/apagon2/traza.txt'"
  si "apagon: al volver, Soloist ya listo, la de la cola suena desde Spotify (660 Hz: $t660 s; 390: $t390 s)" bash -c "grep -q '^mira .*03 cumbia.mp3 .* lector=spotify' '$(log apagon2)' && python3 -c 'import sys; sys.exit(0 if $t660 >= 15 and $t390 <= 0.1 else 1)'"
  si "apagon: ninguna tabla de XP con «spotify:» (ni el estado)" bash -c "! grep -rlsF 'spotify:' '$d' --include='rocola_*.txt' | grep -vE 'rocola_spotify.txt|rocola_os_bitacora.txt|rocola_error.txt' | grep -q ."
fi

# ---------------------------------------------------------------- tarde (revision «invisible-y-reglas»): Soloist tiene sesion cuando lo de
# la cola ya se abrio por delante como MP3: se suelta y, al tocarle, suena desde Spotify (antes, esa vez, tu MP3)
if [[ " $partes " == *" tarde "* ]]; then
  sec "tarde (Soloist llega tarde: lo que XP abrio por delante como MP3 se suelta y la de la cola suena desde Spotify)"
  d=$(datos tarde); apifalsa tarde
  siembra "$d" "MP3:01 bolero.mp3	0	0	f440d032m1bo	MXA112600001	32000	32000	1	1	-3	-5	-8	0.95	isrc" "MP3:03 cumbia.mp3	0	0	f660d032m1cu	MXA112600003	32000	32000	1	1	-3	-5	-8	0.95	isrc"
  abre tarde "$d" "7:67" "8:pon 01 bolero.mp3;8.3:pon 03 cumbia.mp3;20:mira;55:mira;56:copia" 57 TERM $ROS ROCOLA_SOLOIST_BIN="$G/vigilante-tarde.sh" VIGILANTE_TARDE=14
  fin; o="$W/tarde"; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; sed 's/^/   /' "$(log tarde)"
  si "tarde: sale con 0" test "$(cat $o/salio)" = 0
  si "tarde: la primera, sin sesion aun, tu MP3 al momento (330 Hz: $(oye "$f" 330) s; lector=xp)" bash -c "grep -q '^mira .*01 bolero.mp3 .* lector=xp' '$(log tarde)' && python3 -c 'import sys; sys.exit(0 if 31 <= $(oye "$f" 330) <= 33 else 1)'"
  si "tarde: lo abierto por delante como MP3 se suelta en cuanto Soloist tiene sesion" contiene "$b" "03 cumbia.mp3: lo que XP habia abierto por delante como MP3 se suelta (ya va desde Spotify)"
  si "tarde: y la de la cola suena desde Spotify (660 Hz: $(oye "$f" 660) s) y nada de su MP3 (390: $(oye "$f" 390) s)" bash -c "grep -q '^mira .*03 cumbia.mp3 .* lector=spotify creditos=2 cola=0' '$(log tarde)' && python3 -c 'import sys; sys.exit(0 if $(oye "$f" 660) >= 10 and $(oye "$f" 390) <= 0.1 else 1)'"
  si "tarde: ni COBRADA ni DEVUELTA" bash -c "! grep -qE 'COBRADA|DEVUELTA' '$d/rocola_spotify.txt'"
fi


# ---------------------------------------------------------------- nivelmp3 (27-11-2026; actualizada el 29-11-2026 a la cadena nueva): la sustituida
# suena por la cadena nueva (A en normal, B en billar) como sombra de TU MP3 («A/B <archivo> (desde Spotify): ganancia ...»), sin tocar las tablas de XP.
if [[ " $partes " == *" nivelmp3 "* ]]; then
  sec "nivelmp3 (la sustituida suena por la cadena nueva A/B como sombra de tu MP3, sin tocar las tablas de XP)"
  mp3 larga 420 50 96 1 "Larga de Prueba" "Trio Calidad" "Joyas de Prueba" MXA112600020
  T=$'\t'
  for modo in normal billar; do
    n=nivelmp3-$modo; d=$(datos $n); apifalsa $n
    cp "$M/larga.mp3" "$d/musica/Trio Calidad/Joyas de Prueba/07 larga.mp3"
    D="$d/musica/Trio Calidad/Joyas de Prueba"
    { for k in $(seq 1 60); do printf -- '-8;0.5;0;-1.5;-2;-1;-3.5;-6;20000;0;30;2|/musica/inventada/huella%s.mp3\r\n' $k; done
      for x in "01 bolero" "02 vals" "03 cumbia" "07 larga"; do printf -- '-6;1.5;0.5;-1;-2;-2;-4;-9;15000;0;30;2|%s/%s.mp3\r\n' "$D" "$x"; done; } >> "$d/rocola_eq.txt"
    { printf 'ROCOLA-SONORIDAD v1\r\n'
      printf '5|-14.0|2|320|-2.0|-4.0|-|-|-|-|32|8.0|-9.0|%s/01 bolero.mp3\r\n' "$D"
      printf '5|-15.0|2|320|-3.0|-5.0|-|-|-|-|32|8.0|-10.0|%s/02 vals.mp3\r\n' "$D"
      printf '5|-14.5|2|320|-2.5|-4.5|-|-|-|-|32|8.0|-9.5|%s/03 cumbia.mp3\r\n' "$D"
      printf '5|-14.0|2|500|-2.0|-4.0|-|-|-|-|50|8.0|-9.0|%s/07 larga.mp3\r\n' "$D"; } > "$d/rocola_sonoridad.txt"
    [ $modo = billar ] && printf 'local_auto=1\r\n' > "$d/rocola_config.txt"
    now=$(date +%s)
    siembra "$d" "MP3:01 bolero.mp3${T}0${T}0${T}f440d032${T}-${T}32000${T}32000${T}1${T}$now${T}-3.0${T}-5.0${T}-12.0${T}0.95${T}isrc" \
                 "MP3:02 vals.mp3${T}0${T}0${T}f550d032${T}-${T}32000${T}32000${T}1${T}$now${T}-${T}-${T}-${T}-${T}isrc" \
                 "MP3:07 larga.mp3${T}0${T}0${T}f640d050${T}-${T}50000${T}50000${T}1${T}$now${T}-${T}-${T}-${T}-${T}isrc"
    if [ $modo = normal ]; then ord="9:pon relleno.mp3;9.4:pon 01 bolero.mp3;9.8:pon 02 vals.mp3"; else ord="9:pon relleno.mp3;9.4:pon 07 larga.mp3;9.8:pon 01 bolero.mp3"; fi
    abre $n "$d" "7:67" "$ord;100:copia" 101 TERM $ROS
    fin
  done
  b=$(bit "$W/datos-nivelmp3-normal"); bb=$(bit "$W/datos-nivelmp3-billar")
  grep -F '(desde Spotify): ganancia' "$b" "$bb" | sed 's/^[^ ]* [0-9-]* [0-9:]*  /   /'
  si "nivelmp3: salen con 0" test "$(cat $W/nivelmp3-normal/salio)$(cat $W/nivelmp3-billar/salio)" = 00
  si "nivelmp3 normal: bolero suena por la cadena A como sombra de tu MP3 («A 01 bolero.mp3 (desde Spotify): ganancia»)" contiene "$b" "A 01 bolero.mp3 (desde Spotify): ganancia "
  si "nivelmp3 normal: vals suena por la cadena A como sombra de tu MP3 («A 02 vals.mp3 (desde Spotify): ganancia»)" contiene "$b" "A 02 vals.mp3 (desde Spotify): ganancia "
  si "nivelmp3: nada de Spotify en las tablas de XP (rocola_eq.txt y rocola_sonoridad.txt sin «spotify:»)" bash -c "! grep -qF 'spotify:' '$W/datos-nivelmp3-normal/rocola_eq.txt' '$W/datos-nivelmp3-normal/rocola_sonoridad.txt'"
  si "nivelmp3 billar: larga suena por la cadena B como sombra de tu MP3 («B 07 larga.mp3 (desde Spotify): ganancia»)" contiene "$bb" "B 07 larga.mp3 (desde Spotify): ganancia "
  si "nivelmp3 billar: bolero suena por la cadena B como sombra de tu MP3 («B 01 bolero.mp3 (desde Spotify): ganancia»)" contiene "$bb" "B 01 bolero.mp3 (desde Spotify): ganancia "
fi

# ---------------------------------------------------------------- sombra (27-11-2026; actualizada el 29-11-2026 a la cadena nueva): la uri de una sustituida,
# pedida despues como pedida directa de Spotify, pierde la asociacion con tu MP3 (RocolaOsSpotifyAbre la quita y lo apunta).
if [[ " $partes " == *" sombra "* ]]; then
  sec "sombra (la uri de una sustituida, pedida despues directamente: ya no es la sombra de tu MP3)"
  n=sombra; d=$(datos $n); apifalsa $n
  { for k in $(seq 1 60); do printf -- '-8;0.5;0;-1.5;-2;-1;-3.5;-6;20000;0;30;2|/musica/inventada/huella%s.mp3\r\n' $k; done
    printf -- '-6;1.5;0.5;-1;-2;-2;-4;-9;15000;0;30;2|%s/musica/Trio Calidad/Joyas de Prueba/01 bolero.mp3\r\n' "$d"; } >> "$d/rocola_eq.txt"
  T=$'\t'; now=$(date +%s)
  siembra "$d" "MP3:01 bolero.mp3${T}0${T}0${T}f440d032${T}-${T}32000${T}32000${T}1${T}$now${T}-3.0${T}-5.0${T}-12.0${T}0.95${T}isrc"
  abre $n "$d" "7:67,7.5:67,8:67" "9:pon relleno.mp3;9.4:pon 01 bolero.mp3;70:pide spotify:track:f440d032|Directa|Otro Artista|Otro Disco|20000;100:copia" 101 TERM "$ROS,spotify-prueba"
  fin
  b=$(bit "$d")
  grep -F 'f440d032' "$b" | sed 's/^[^ ]* [0-9-]* [0-9:]*  /   /' | head -8
  si "sombra: sale con 0" test "$(cat $W/$n/salio)" = 0
  si "sombra: la 1.a suena como sombra de tu MP3 en la cadena nueva («A 01 bolero.mp3 (desde Spotify): ganancia»)" bash -c "grep -qF 'A 01 bolero.mp3 (desde Spotify): ganancia ' '$b'"
  si "sombra: la pedida directa de la misma uri le quita la asociacion (y lo apunta)" bash -c "grep -qF 'pedida directa de spotify:track:f440d032: ya no es la sombra de 01 bolero.mp3' '$b'"
fi

# ---------------------------------------------------------------- mudo (2-12-2026, N3): Soloist con sesion que NO toca (contesta bien y nunca empieza)
# SOLOIST_FALSO_NOTOCA=1. Tres canciones tuyas de 10 s con pareja (confirmada) seguidas. Antes, CADA una gastaba 6 s de silencio antes de volver a
# tu MP3 y la cuenta de «Soloist sordo» nunca se enteraba (el corte llegaba a los 6 s, antes de los 15 s del nucleo). Ahora: la 1.a y la 2.a gastan sus
# 6 s (se avisa al nucleo: 2 seguidas = sordo, se pide el reinicio al vigilante y se pone el freno global de 10 min) y la 3.a suena de tu MP3 AL INSTANTE,
# sin intentarlo. Y a cada pareja que no empezo (con Soloist sano) se le cuenta una sesion con fallo en la tabla.
if [[ " $partes " == *" mudo "* ]]; then
  sec "mudo (Soloist con sesion que no toca: dos sustituciones gastan 6 s, la tercera suena de tu MP3 al instante; se pide el reinicio y se pone el freno)"
  d=$(datos mudo); apifalsa mudo
  mp3 mudo1 120 10 96 1 "Mudo Uno" "Trio Calidad" "Joyas de Prueba" MXA112600021; mp3 mudo2 160 10 96 1 "Mudo Dos" "Trio Calidad" "Joyas de Prueba" MXA112600022
  mp3 mudo3 200 10 96 1 "Mudo Tres" "Trio Calidad" "Joyas de Prueba" MXA112600023
  for k in 1 2 3; do cp "$M/mudo$k.mp3" "$d/musica/Trio Calidad/Joyas de Prueba/0$((k + 6)) mudo$k.mp3"; done
  siembra "$d" "MP3:07 mudo1.mp3	0	0	f440d010mu1	MXA112600021	10000	10000	1	1	-3	-5	-8	0.95	isrc" "MP3:08 mudo2.mp3	0	0	f550d010mu2	MXA112600022	10000	10000	1	1	-3	-5	-8	0.95	isrc" \
    "MP3:09 mudo3.mp3	0	0	f660d010mu3	MXA112600023	10000	10000	1	1	-3	-5	-8	0.95	isrc"
  o="$W/mudo"; mkdir -p "$o/run/rocola-soloist" "$o/soloist"; echo "fase=corriendo" > "$o/run/rocola-soloist/estado"
  ( for i in $(seq 1 300); do if [ -e "$o/soloist/reinicia" ]; then { date +%s; cat "$o/soloist/reinicia"; } >> "$o/reinicias.txt"; rm -f "$o/soloist/reinicia"; fi; sleep 0.2; done ) & vig=$!
  abre mudo "$d" "7:67" "9:pon 07 mudo1.mp3;9.3:pon 08 mudo2.mp3;9.6:pon 09 mudo3.mp3;55:copia" 56 TERM $ROS SOLOIST_FALSO_NOTOCA=1
  fin; kill $vig 2>/dev/null; wait $vig 2>/dev/null; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; grep -E 'SORDO|acaba|no se pide' "$d/rocola_spotify.txt" | sed 's/^/   /'
  p1=$(primero "$f" 120); p2=$(primero "$f" 160); p3=$(primero "$f" 200); u2=$(ultimo "$f" 160)
  echo "   el MP3 1 empieza a oirse a ${p1:-?} s, el 2 a ${p2:-?} s (acaba ${u2:-?}) y el 3 a ${p3:-?} s"
  si "mudo: sale con 0" test "$(cat $o/salio)" = 0
  si "mudo: la 1.a y la 2.a se intentaron desde Spotify y volvieron a tu MP3 a los 6 s" bash -c "[ \$(grep -c 'vuelve a tu MP3: 0[78] mudo[12].mp3 (Spotify no empezo a sonar en 6 s)' '$b') = 2 ] && grep -q 'suena desde Spotify: 07 mudo1.mp3' '$b' && grep -q 'suena desde Spotify: 08 mudo2.mp3' '$b'"
  si "mudo: la 3.a NO se intento desde Spotify (el freno): tu MP3 sin los 6 s de silencio" bash -c "! grep -q 'suena desde Spotify: 09 mudo3.mp3' '$b' && [ -n '$p3' ] && [ -n '$u2' ] && python3 -c 'import sys; sys.exit(0 if $p3 - $u2 < 2.5 else 1)'"
  si "mudo: se apunta el freno una vez (2 seguidas que no empezaron: 10 min sin sustituir)" bash -c "[ \$(grep -c 'FRENO: 2 sustituciones seguidas no empezaron a sonar en 6 s' '$b') = 1 ] && grep -q '10 min sin sustituir' '$b'"
  si "mudo: las dos de Spotify cuentan en la cuenta de Soloist sordo: se pidio UN reinicio al vigilante" bash -c "[ \$(grep -c 'rocola-xp: ' '$o/reinicias.txt') = 1 ] && grep -q 'pedidas seguidas no empezaron a sonar' '$o/reinicias.txt'"
  si "mudo: cada una de las dos parejas suma una sesion con fallo en la tabla (columna 15 = 1), la tercera ninguna" bash -c "par '$d' '07 mudo1.mp3' | awk -F'\t' '\$15==1 {ok=1} END {exit !ok}' && par '$d' '08 mudo2.mp3' | awk -F'\t' '\$15==1 {ok=1} END {exit !ok}' && par '$d' '09 mudo3.mp3' | awk -F'\t' '\$15==0 {ok=1} END {exit !ok}'"
  si "mudo: sin COBRADA ni DEVUELTA de Spotify (el credito es de tu cancion) y el MP3 de cada una se oyo entero (10 s: $(oye "$f" 120) $(oye "$f" 160) $(oye "$f" 200))" bash -c "! grep -qE 'COBRADA|DEVUELTA' '$d/rocola_spotify.txt' && python3 -c 'import sys; sys.exit(0 if min($(oye "$f" 120), $(oye "$f" 160), $(oye "$f" 200)) >= 8.5 else 1)'"
fi

# ---------------------------------------------------------------- fallo3 (2-12-2026, N9): una pareja que no suena en 3 sesiones ya no se sustituye
# El id de la pareja es una «nx» (el Soloist falso nunca la empieza: Spotify ya no la tiene). Cada ARRANQUE de la rocola con los mismos datos es una
# sesion: en las tres primeras se gastan 6 s y se suma una sesion con fallo (se guarda con la pareja); en la cuarta ya no se intenta (tu MP3 al instante)
# y a los 30 dias (se envejece la fecha a mano) se vuelve a preguntar por su pareja.
if [[ " $partes " == *" fallo3 "* ]]; then
  sec "fallo3 (una pareja que no suena en 3 sesiones: a la cuarta tu MP3 al instante; a los 30 dias se vuelve a preguntar)"
  d=$(datos fallo3); apifalsa fallo3
  mp3 fallo 285 10 96 1 "Fallo Tres" "Trio Calidad" "Joyas de Prueba" MXA112600031; cp "$M/fallo.mp3" "$d/musica/Trio Calidad/Joyas de Prueba/07 fallo.mp3"
  siembra "$d" "MP3:07 fallo.mp3	0	0	nxfallo3pru	MXA112600031	10000	10000	1	1	-3	-5	-8	0.95	isrc"
  for v in 1 2 3 4; do
    abre fallo3-$v "$d" "7:67" "9:pon 07 fallo.mp3;30:mira" 32 TERM $ROS
    sed "s/^/   $v: /" "$(log fallo3-$v)" | head -2; par "$d" "07 fallo.mp3" | awk -F'\t' -v v=$v '{print "   tras la sesion " v ": sesiones_con_fallo=" $15 " ultimo_fallo=" $16}'
  done
  f4="$W/fallo3-4/frec.txt"; f1="$W/fallo3-1/frec.txt"; b=$(bit "$d")
  p1=$(primero "$f1" 285); p4=$(primero "$f4" 285)
  si "fallo3: salen con 0 las cuatro sesiones" bash -c "[ \$(cat $W/fallo3-1/salio)\$(cat $W/fallo3-2/salio)\$(cat $W/fallo3-3/salio)\$(cat $W/fallo3-4/salio) = 0000 ]"
  si "fallo3: la cuenta se guarda con la pareja y sube una por sesion (la columna 15 de la tabla = 3 tras la tercera)" bash -c "par '$d' '07 fallo.mp3' | awk -F'\t' '\$15==3 && \$16>0 {ok=1} END {exit !ok}'"
  si "fallo3: las tres primeras se intentaron desde Spotify y la cuarta NO (3 «suena desde Spotify» en total)" bash -c "[ \$(grep -c 'suena desde Spotify: 07 fallo.mp3' '$b') = 3 ]"
  si "fallo3: la 1.a espero los 6 s de silencio (el MP3 empezo a ${p1:-?} s) y la 4.a no (${p4:-?} s): mas de 2,5 s de diferencia (los 6 s menos lo que varia abrir la salida)" bash -c "[ -n '$p1' ] && [ -n '$p4' ] && python3 -c 'import sys; sys.exit(0 if $p1 - $p4 > 2.5 else 1)'"
  si "fallo3: la bitacora dice que fallo en 3 sesiones, que ya no se sustituye y cuando se vuelve a preguntar" bash -c "grep -q 'su pareja spotify:track:nxfallo3pru fallo en esta sesion (lleva 3 de 3): YA NO SE SUSTITUYE' '$b' && grep -q 'fallo en 3 sesiones: no se sustituye; se vuelve a preguntar su pareja en' '$b'"
  # a los 30 dias: se vuelve a preguntar por su pareja (el ultimo fallo, de hace 31 dias)
  python3 "$G/envejece-fallo.py" "$d/rocola_spotify_pares.txt" nxfallo3pru
  abre fallo3-5 "$d" "7:67" "9:pon 07 fallo.mp3;30:mira" 32 TERM $ROS
  fin; b=$(bit "$d")
  si "fallo3: pasados 30 dias de su ultimo fallo se vuelve a preguntar por su pareja (una busqueda a la API y la bitacora lo dice)" bash -c "grep -q 'fallo en 3 sesiones hace mas de 30 dias: se vuelve a preguntar su pareja' '$b' && [ $(v1 fallo3) -ge 1 ]"
fi

# ---------------------------------------------------------------- redlenta (2-12-2026, la sesion al juntar N3 y N9): la red lenta no es un Soloist sordo
# Lo mismo que «mudo», pero Soloist PONE la cancion y avisa «buffering» sin mandar sonido (SOLOIST_FALSO_SOLO_CARGA=1: lo que hace el de verdad con la red
# lenta o caida). A los 6 s vuelve tu MP3 igual, pero NO cuenta como «Soloist sordo» (ni se bloquea pedir ni se pide el reinicio) ni contra la pareja
# (columna 15 en 0); el freno de las sustituciones si se pone (la tercera, de tu MP3 al instante).
if [[ " $partes " == *" redlenta "* ]]; then
  sec "redlenta (Soloist cargando sin sonar: tu MP3 a los 6 s, sin contarlo como sordo ni contra la pareja)"
  d=$(datos redlenta); apifalsa redlenta
  mp3 mudo1 120 10 96 1 "Mudo Uno" "Trio Calidad" "Joyas de Prueba" MXA112600021; mp3 mudo2 160 10 96 1 "Mudo Dos" "Trio Calidad" "Joyas de Prueba" MXA112600022
  mp3 mudo3 200 10 96 1 "Mudo Tres" "Trio Calidad" "Joyas de Prueba" MXA112600023
  for k in 1 2 3; do cp "$M/mudo$k.mp3" "$d/musica/Trio Calidad/Joyas de Prueba/0$((k + 6)) mudo$k.mp3"; done
  siembra "$d" "MP3:07 mudo1.mp3	0	0	f440d010mu1	MXA112600021	10000	10000	1	1	-3	-5	-8	0.95	isrc" "MP3:08 mudo2.mp3	0	0	f550d010mu2	MXA112600022	10000	10000	1	1	-3	-5	-8	0.95	isrc" \
    "MP3:09 mudo3.mp3	0	0	f660d010mu3	MXA112600023	10000	10000	1	1	-3	-5	-8	0.95	isrc"
  o="$W/redlenta"; mkdir -p "$o/run/rocola-soloist" "$o/soloist"; echo "fase=corriendo" > "$o/run/rocola-soloist/estado"
  ( for i in $(seq 1 300); do if [ -e "$o/soloist/reinicia" ]; then { date +%s; cat "$o/soloist/reinicia"; } >> "$o/reinicias.txt"; rm -f "$o/soloist/reinicia"; fi; sleep 0.2; done ) & vig=$!
  abre redlenta "$d" "7:67" "9:pon 07 mudo1.mp3;9.3:pon 08 mudo2.mp3;9.6:pon 09 mudo3.mp3;55:copia" 56 TERM $ROS SOLOIST_FALSO_SOLO_CARGA=1
  fin; kill $vig 2>/dev/null; wait $vig 2>/dev/null; f="$o/frec.txt"; b=$(bit "$d")
  grep -F '[calidad_spotify]' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /'; grep -E 'SORDO|acaba|no se pide' "$d/rocola_spotify.txt" | sed 's/^/   /'
  p3=$(primero "$f" 200); u2=$(ultimo "$f" 160)
  si "redlenta: sale con 0" test "$(cat $o/salio)" = 0
  si "redlenta: la 1.a y la 2.a vuelven a tu MP3 a los 6 s diciendo que Soloist la tenia cargando" bash -c "[ \$(grep -c 'vuelve a tu MP3: 0[78] mudo[12].mp3 (Spotify no empezo a sonar en 6 s (Soloist la tenia cargando: la red va lenta))' '$b') = 2 ]"
  si "redlenta: NO cuenta como Soloist sordo: ni reinicio pedido ni SORDO en la bitacora" bash -c "[ ! -e '$o/reinicias.txt' ] && ! grep -q 'SORDO' '$d/rocola_spotify.txt'"
  si "redlenta: NO cuenta contra las parejas (columna 15 = 0 en las tres)" bash -c "for m in '07 mudo1.mp3' '08 mudo2.mp3' '09 mudo3.mp3'; do par '$d' \"\$m\" | awk -F'\t' '(\$15 + 0) == 0 {ok=1} END {exit !ok}' || exit 1; done"   # (sin tocar, el renglon no trae la columna 15: cuenta como 0)
  si "redlenta: el freno de las sustituciones si se pone y la 3.a suena de tu MP3 al instante" bash -c "[ \$(grep -c 'FRENO: 2 sustituciones seguidas no empezaron a sonar en 6 s' '$b') = 1 ] && ! grep -q 'suena desde Spotify: 09 mudo3.mp3' '$b' && [ -n '$p3' ] && [ -n '$u2' ] && python3 -c 'import sys; sys.exit(0 if $p3 - $u2 < 2.5 else 1)'"
  si "redlenta: el MP3 de cada una se oyo entero (10 s: $(oye "$f" 120) $(oye "$f" 160) $(oye "$f" 200))" bash -c "python3 -c 'import sys; sys.exit(0 if min($(oye "$f" 120), $(oye "$f" 160), $(oye "$f" 200)) >= 8.5 else 1)'"
fi

# ---------------------------------------------------------------- medida (2-12-2026): la medida de la sustituida, con la medida de canciones encendida
# Como «isrc» (el bolero dos veces, desde Spotify), pero con medida_nueva en la lista, como va en la rocola. La primera vez la de Spotify aun no
# tiene medida: suena con la de tu MP3. Al sonar entera, su medida se guarda POR SU ID en rocola_medida_nueva.txt (solo numeros; el renglon de tu
# MP3 no se toca). La segunda vez suena con su medida. (La pregunta del 30-11-2026 -«la sustituida vuelve a salir sin medir la segunda vez»- era de
# las escenas, que corrian con la medida apagada.)
if [[ " $partes " == *" medida "* ]]; then
  sec "medida (con la medida de canciones encendida: la sustituida, la 1.a vez con la medida de tu MP3; al sonar entera se guarda la suya; la 2.a, con su medida)"
  d=$(datos medida); apifalsa medida
  abre medida "$d" "7:67" "9:pon relleno.mp3;9.5:pon 01 bolero.mp3;45:mira;64:pon relleno.mp3;64.6:pon 01 bolero.mp3;90:mira;90.5:copia" 91 USR1 $ROS,medida_nueva
  fin; o="$W/medida"; b=$(bit "$d"); t="$d/rocola_medida_nueva.txt"
  grep -F '[cadena_nueva] A 01 bolero.mp3' "$b" | sed 's/^[0-9-]* [0-9:]*  /   /' | cut -c1-200
  si "medida: sale con 0" test "$(cat $o/salio)" = 0
  si "medida: las dos veces suena desde Spotify (2 «suena desde Spotify»; lector=spotify)" bash -c "[ \$(grep -c 'suena desde Spotify: 01 bolero.mp3' '$b') = 2 ] && grep -q '^mira .*01 bolero.mp3 .* lector=spotify' '$(log medida)'"
  si "medida: la 1.a vez, con la medida de tu MP3 (la de Spotify aun sin medir)" bash -c "grep -qE 'A 01 bolero.mp3 \(desde Spotify\): ganancia [-+0-9.]+ dB \(la de Spotify sin medir: con la medida de tu MP3 \(' '$b'"
  si "medida: al sonar entera, su medida queda por su id en rocola_medida_nueva.txt" bash -c "awk -F'\t' '\$1==\"A\" && \$2==\"spotify:track:f440d032m1bo\" && \$9+0 < -5 && \$9+0 > -40 {ok=1} END {exit !ok}' '$t'"
  si "medida: y el renglon de tu MP3 sigue siendo el de tu archivo (uno solo, con su tamano)" bash -c "[ \$(awk -F'\t' 'index(\$2, \"01 bolero.mp3\") > 0 && \$3+0 > 0' '$t' | wc -l) = 1 ]"
  si "medida: la 2.a vez, con su medida" bash -c "grep -qE 'A 01 bolero.mp3 \(desde Spotify\): ganancia [-+0-9.]+ dB \(medida ' '$b'"
  si "medida: una sola vez con cada una (1.a estimada, 2.a medida)" bash -c "[ \$(grep -c 'A 01 bolero.mp3 (desde Spotify): ganancia ' '$b') = 2 ]"
  si "medida: ninguna tabla de XP con «spotify:» (solo la medida nueva, la bitacora y lo de Spotify)" bash -c "! grep -rlsF 'spotify:' '$d' --include='rocola_*.txt' | grep -vE 'rocola_spotify|rocola_os_bitacora.txt|rocola_error.txt|rocola_estado.txt|rocola_medida_nueva.txt' | grep -q ."
fi

# ---------------------------------------------------------------- sustnivel (la 55, SP, B7): lo de Spotify llega normalizado por Soloist (mas bajo que tu MP3);
# la 1.a vez de la sustituida (sin su medida) la ganancia lo cuenta: sin parejas medidas, la constante prudente de -3 dB, y sustituida_nivel=0 la deja
# como antes. Dos corridas como «medida» (el bolero dos veces); la 1.a vez de la de fabrica sale 3,0 dB mas alta que la de sustituida_nivel=0; la 2.a
# (con su medida) sale igual en las dos.
if [[ " $partes " == *" sustnivel "* ]]; then
  sec "sustnivel (la 1.a vez de la sustituida cuenta lo normalizado de Spotify; sustituida_nivel=0 la deja como antes)"
  gan() { grep -F '[cadena_nueva] A 01 bolero.mp3 (desde Spotify): ganancia' "$1" | sed -n "$2p" | sed -E 's/.*ganancia ([-+0-9.]+) dB.*/\1/'; }
  for modo in 1 0; do
    d=$(datos sustnivel$modo); apifalsa sustnivel$modo
    [ $modo = 0 ] && printf 'sustituida_nivel=0\n' > "$d/rocola_os.txt"
    abre sustnivel$modo "$d" "7:67" "9:pon relleno.mp3;9.5:pon 01 bolero.mp3;45:mira;64:pon relleno.mp3;64.6:pon 01 bolero.mp3;90:mira;90.5:copia" 91 USR1 $ROS,medida_nueva
    fin; eval "b$modo=$(bit "$d")"
  done
  si "sustnivel: sale con 0 las dos veces" test "$(cat $W/sustnivel1/salio)$(cat $W/sustnivel0/salio)" = 00
  si "sustnivel: de fabrica la 1.a vez lo dice («lo de Spotify llega normalizado»)" contiene "$b1" "lo de Spotify llega normalizado: pocas parejas medidas (0): -3.0 dB supuestos"
  si "sustnivel: con sustituida_nivel=0 no lo dice (como antes)" nocontiene "$b0" "llega normalizado"
  g1=$(gan "$b1" 1); g0=$(gan "$b0" 1); h1=$(gan "$b1" 2); h0=$(gan "$b0" 2)
  si "sustnivel: la 1.a vez sale 3,0 dB mas alta que con sustituida_nivel=0 ($g1 contra $g0)" bash -c "python3 -c 'import sys; sys.exit(0 if abs(($g1) - ($g0) - 3.0) < 0.06 else 1)'"
  si "sustnivel: la 2.a vez, con su medida, igual en las dos ($h1 contra $h0)" bash -c "python3 -c 'import sys; sys.exit(0 if abs(($h1) - ($h0)) < 0.06 else 1)'"
fi

# ---------------------------------------------------------------- sustfija (la 58): lo de Spotify llega casi siempre a LA MISMA sonoridad (la bitacora del
# bar del 17-12-2026). Con 12 de Spotify medidas sembradas en la tabla de la medida (-12,2 a -13,2 LUFS, mediana -12,7; picos -8,5 a -7,0), la 1.a vez del
# bolero (sin su medida) supone la mediana: sale a menos de 1 dB de la 2.a (con su medida de verdad, del Soloist falso: -12,7 LUFS, -8,0 dBTP); con
# sustituida_nivel_fija=0, la cuenta de la 55 (sin parejas: la constante de -3 dB), mas de 5 dB lejos de la medida.
if [[ " $partes " == *" sustfija "* ]]; then
  sec "sustfija (la 1.a vez de la sustituida supone la sonoridad casi fija de lo de Spotify; sustituida_nivel_fija=0 deja la de la 55)"
  gan() { grep -F '[cadena_nueva] A 01 bolero.mp3 (desde Spotify): ganancia' "$1" | sed -n "$2p" | sed -E 's/.*ganancia ([-+0-9.]+) dB.*/\1/'; }
  for modo in 1 0; do
    d=$(datos sustfija$modo); apifalsa sustfija$modo
    [ $modo = 0 ] && printf 'sustituida_nivel_fija=0\n' > "$d/rocola_os.txt"
    python3 - "$d/rocola_medida_nueva.txt" <<'EOP'
import sys
ls = [-12.2, -12.4, -12.5, -12.6, -12.7, -12.7, -12.7, -12.8, -12.9, -13.0, -13.1, -13.2]
tps = [-8.5, -8.0, -7.5, -7.0, -8.2, -7.8, -7.3, -8.4, -7.6, -7.9, -8.1, -7.2]
r = ["ROCOLA-MEDIDA-NUEVA v1"]
for i, (l, t) in enumerate(zip(ls, tps)):
    r.append("\t".join(["A", "spotify:track:sembrada%02d" % i, "0", "0", "0", "1", "-", "180.00", "%.2f" % l, "%.2f" % t, "%.2f" % t, "8.0", "-1", "0",
        "0.000000", "0.000000", "0", ";".join(["-500"] * 30), "1797569490", ";".join(["-300"] * 10), "0", "-", "-1", "1.0;179.0"]))
open(sys.argv[1], "w").write("\n".join(r) + "\n")
EOP
    abre sustfija$modo "$d" "7:67" "9:pon relleno.mp3;9.5:pon 01 bolero.mp3;45:mira;64:pon relleno.mp3;64.6:pon 01 bolero.mp3;90:mira;90.5:copia" 91 USR1 $ROS,medida_nueva
    fin; eval "b$modo=$(bit "$d")"
  done
  si "sustfija: sale con 0 las dos veces" test "$(cat $W/sustfija1/salio)$(cat $W/sustfija0/salio)" = 00
  si "sustfija: de fabrica la 1.a vez supone la mediana de las 12 de Spotify medidas" contiene "$b1" "lo de Spotify llega casi siempre a la misma sonoridad, mediana de 12 de Spotify medidas: -12.7 LUFS"
  si "sustfija: con sustituida_nivel_fija=0, la cuenta de la 55" contiene "$b0" "lo de Spotify llega normalizado: pocas parejas medidas (0): -3.0 dB supuestos"
  g1=$(gan "$b1" 1); g0=$(gan "$b0" 1); h1=$(gan "$b1" 2); h0=$(gan "$b0" 2)
  si "sustfija: de fabrica la 1.a vez sale a menos de 1 dB de la 2.a, con su medida ($g1 contra $h1)" bash -c "python3 -c 'import sys; sys.exit(0 if abs(($g1) - ($h1)) < 1.0 else 1)'"
  si "sustfija: con la cuenta de la 55, mas de 5 dB lejos ($g0 contra $h0)" bash -c "python3 -c 'import sys; sys.exit(0 if abs(($g0) - ($h0)) > 5.0 else 1)'"
  si "sustfija: la 2.a vez, con su medida, igual en las dos ($h1 contra $h0)" bash -c "python3 -c 'import sys; sys.exit(0 if abs(($h1) - ($h0)) < 0.06 else 1)'"
fi

echo
if [ $mal = 0 ]; then echo "TODO BIEN ($bien comprobaciones)"; exit 0; else echo "$mal MAL de $((bien + mal))"; exit 1; fi
