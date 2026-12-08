#!/bin/bash
# EL MEDIDOR DE LA MEMORIA (la 53, encargo M; PLAN_53_MEMORIA.md A1). La rocola entera fuera de pantalla, encerrada en 2 nucleos como el A4,
# con una biblioteca del TAMANO DE LA DEL BAR (117 934 canciones en 8 432 discos, biblioteca.py), el catalogo de 189 000 discos con 500 paginas
# por letra y su paquete de portadas (60 000, como el publicado), Spotify con la API falsa y el Soloist falso, los cuatro vidrios que
# desenfocan encendidos y la calidad «Alta» (lo que el bar tenia el 5-12-2026), y un CLIENTE QUE EXIGE MUCHO manejandola con ROCOLA_PULSA
# (pulsa.py: monedas, el buscador con muchas busquedas tecleadas y borradas, un resultado abierto y una cancion pedida, la pared hojeada deprisa
# de letra y de pagina, un disco abierto, y el reposo con musica). Cada MUESTRA_S segundos se apunta la memoria (muestra.py: lo que dice Linux
# y, desde la 53, lo que dice la rocola de .NET y de C en /run/rocola-vivo.txt). NO ES UNA PRUEBA DE BIEN/MAL: es una MEDIDA, para comparar
# programas y ajustes con la MISMA sesion.
#
#   bash prueba.sh PROGRAMA NOMBRE [MINUTOS]       (PROGRAMA: carpeta con rocola-xp.dll -JIT- o aot:CARPETA -NativeAOT-; 50 min de fabrica)
#   bash prueba.sh resumen NOMBRE...               (la tabla de cada sesion ya corrida, una al lado de otra)
# Variables:
#   T          la carpeta de trabajo (/root/rocola-trabajo/v53/M): ahi quedan la biblioteca, el catalogo, la base y las sesiones (T/sesiones/NOMBRE)
#   CPUS       los nucleos (2,3: dos, como el A4)                RES   la pantalla (1280x1024, la del bar)
#   MUESTRA_S  cada cuanto se mide (30)                          CONTADORES=1  ademas dotnet-counters (solo JIT; ~/.dotnet/tools)
#   MALLOC     «lanzador» = las variables de glibc que pone usr/bin/rocola (se leen de alli), «» = ninguna (de fabrica), u otras
#              «VAR=valor VAR=valor»
#   TRIM       1 (de fabrica: el malloc_trim de la 53, RocolaOs.Memoria.cs) o 0 (ROCOLA_MALLOC_TRIM=0: sin el)
#   EXTRA      mas «VAR=valor» para la rocola
#   EXTRA_OS   renglones de mas para el rocola_os.txt de la sesion (con \n entre ellos). Lo demas que tenia puesto el bar el 5-12-2026 y
#              las sesiones de la 53 NO llevaban: EXTRA_OS='agudos_mp3=1\ntono_parejo=1\nnivel_lufs=-24\nluna_camino=1\nnebulosas=0'
#              (agudos_mp3 enciende tambien el repaso de los huecos de fondo, como en el bar)
#   SEMILLA    el programa que siembra la base (la primera vez; por defecto el mismo PROGRAMA)
#   GUARDA     1: no borra al final lo grande de la sesion (el disco con la cache de portadas, ~600 MB, y las tablas de los datos)
# LA BASE: la primera vez se arma una carpeta de datos «como en el bar despues de unos dias»: la rocola abre la biblioteca entera (el escaneo
# de 118 000 archivos), baja el catalogo y deja sus tablas; se guarda en T/base y cada sesion empieza de una COPIA de ella (asi todas parten de
# lo mismo). Borrar T/base para rehacerla.
# Lo que deja cada sesion (T/sesiones/NOMBRE): memoria.tsv (las muestras), contadores.csv (dotnet-counters), pid, las arenas de malloc al final
# (malloc_stats por gdb, al final de salida.txt; GDB=0 no), datos/rocola_os_bitacora.txt y
# rocola_error.txt (las paradas de la pantalla), run/rocola-vivo.txt, run/rocola-xp/pared/estado, salida.txt y resumen.txt.
# Sin red: el clima, el lugar, la letra y Genius van al sumidero 127.0.0.1:7.
# Para ver QUE ocupa la memoria de C de una sesion viva: python3 trozos.py $(cat T/sesiones/NOMBRE/pid) (la arena principal por tamanos).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_PAQUETE_KBS=0
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
T=${T:-/root/rocola-trabajo/v53/M}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
CPUS=${CPUS:-2,3}; RES=${RES:-1280x1024}; MUESTRA_S=${MUESTRA_S:-30}; CONTADORES=${CONTADORES:-1}
MALLOC=${MALLOC-}; TRIM=${TRIM:-1}; EXTRA=${EXTRA:-}
CA="$G/../catalogo"; SX="$G/../spotify-xp"

if [ "${1:-}" = resumen ]; then shift; python3 "$G/resumen.py" "$T/sesiones" "$@"; exit $?; fi
prog="${1:?uso: prueba.sh PROGRAMA NOMBRE [MINUTOS]}"; nombre="${2:?falta el NOMBRE de la sesion}"; MIN=${3:-50}
progx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
RX=($(progx "$prog")); RXS=($(progx "${SEMILLA:-$prog}"))
mkdir -p "$T" "$T/sesiones"

# ---------------------------------------------------------------- lo que se arma una vez
if [ ! -f "$T/bib/listo" ]; then
  echo "(armando la biblioteca grande en $T/bib: unos 40 s)"
  python3 "$G/biblioteca.py" "$T/maestras" "$T/bib" "${DISCOS:-8432}" "${CANCIONES:-117934}" || exit 1; touch "$T/bib/listo"
fi
if [ ! -f "$T/cat/rocola_catalogo.txt" ]; then
  CATALOGO_GRANDES="ABCDEFGHIJKLMNOPQRSTUVWXYZ#" python3 "$G/../pared-generos/catalogo.py" "$T/cat" 7000 7000 || exit 1
fi
API="$T/api-falsa"; FALSO="$T/falso"; AL="$T/alsa"
if [ ! -f "$API/api-falsa.dll" ] || ! cmp -s "$CA/ApiFalsa/Program.cs" "$API/Program.cs"; then
  echo "(compilando la API falsa)"; mkdir -p "$API"
  dotnet build "$CA/ApiFalsa/ApiFalsa.csproj" -c Release -o "$API" --disable-build-servers -p:UseSharedCompilation=false -p:BaseIntermediateOutputPath="$API/obj/" > "$API/build.txt" 2>&1 || { cat "$API/build.txt"; exit 1; }
  rm -rf "$API/obj"; cp "$CA/ApiFalsa/Program.cs" "$API/Program.cs"
fi
if [ ! -f "$FALSO/soloist-falso.dll" ] || ! cmp -s "$SX/SoloistFalso/Program.cs" "$FALSO/Program.cs"; then
  echo "(compilando el Soloist falso)"; mkdir -p "$FALSO"
  dotnet build "$SX/SoloistFalso/SoloistFalso.csproj" -c Release -o "$FALSO" --disable-build-servers -p:UseSharedCompilation=false -p:BaseIntermediateOutputPath="$FALSO/obj/" > "$FALSO/build.txt" 2>&1 || { cat "$FALSO/build.txt"; exit 1; }
  rm -rf "$FALSO/obj"; cp "$SX/SoloistFalso/Program.cs" "$FALSO/Program.cs"
fi
mkdir -p "$AL"; [ -f "$AL/libasound_module_pcm_reloj.so" ] || gcc -shared -fPIC -DPIC -O2 -o "$AL/libasound_module_pcm_reloj.so" "$XP/Pruebas/Windows/alsa/reloj.c" -lasound || exit 1
P=$((30000 + ($$ * 7) % 20000))
apifalsa() {   # CARPETA: una API falsa que da el catalogo y su paquete en /catalogo/ y portadas inventadas
  local o="$1"; mkdir -p "$o"; P=$((P + 1))
  ( cd "$o" && API_CATALOGO="$T/cat" exec dotnet "$API/api-falsa.dll" $P "$o" id-de-prueba secreto-de-prueba refresco-1 > "$o/salida.txt" 2>&1 ) &
  APIPID=$!
  for i in $(seq 1 200); do [ -f "$o/listo" ] && break; sleep 0.1; done
}
if [ ! -f "$T/cat/rocola_portadas.txt" ]; then
  echo "(armando el paquete de portadas: 60 000 como el publicado, unos 320 MB)"
  apifalsa "$T/empaca"
  python3 "$SIS/catalogo/arma_portadas.py" arma --catalogo "$T/cat/rocola_catalogo.tsv.gz" --salida "$T/cat" --cache "$T/cache-caa" --base "http://127.0.0.1:$P" \
    --max-discos 60000 --max-mb 3000 --parte-mb 150 --hilos 8 > "$T/empaca.txt" 2>&1 || { cat "$T/empaca.txt"; exit 1; }
  kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null; rm -rf "$T/cache-caa" "$T/empaca"
fi
siembra() {   # DESTINO: el paquete de portadas, como si ya se hubiera bajado (enlaces a las partes y su «.ok»)
  local dst="$1" f; mkdir -p "$dst"
  for f in "$T/cat"/rocola_portadas_*.pak; do ln -sf "$f" "$dst/$(basename "$f")"; sed -n "s/^parte[0-9]*=$(basename "$f"),\([0-9a-f]*\),.*/\1/p" "$T/cat/rocola_portadas.txt" > "$dst/$(basename "$f").ok"; done
}

# las variables de glibc
case "$MALLOC" in
  lanzador) MALLOC=$(sed -n 's/^[[:space:]]*\(MALLOC_ARENA_MAX=[^ ]* MALLOC_MMAP_THRESHOLD_=[^ ]* MALLOC_TRIM_THRESHOLD_=[^ ]*\).*/\1/p' "$SIS/board/rocola/rootfs_overlay/usr/bin/rocola" | head -1)
            [ -n "$MALLOC" ] || { echo "no encontre las variables de glibc en usr/bin/rocola"; exit 1; } ;;
esac
VARS=($MALLOC $EXTRA); [ "$TRIM" = 0 ] && VARS+=(ROCOLA_MALLOC_TRIM=0)

# LA ROCOLA: lanza DIR DATOS DISCO PULSA (deja ROCOLA con su PID)
lanza() {
  local o="$1" d="$2" dk="$3" pulsa="$4"; shift 4
  mkdir -p "$o/run" "$o/soloist"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/registro.txt" > "$o/alsa.conf"
  ( cd "$d" && exec taskset -c "$CPUS" env ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:$RES ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA_SALE=0 TZ=America/Mexico_City ROCOLA_OS=1 \
      ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" \
      ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" ROCOLA_CATALOGO_ESPERA_S=0 \
      ROCOLA_IA_DATOS="$dk/ia-xp" ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" \
      SOLOIST_FALSO_LOG=/dev/null VIGILANTE_FALSO_LOG=/dev/null "$@" "${RXA[@]}" > "$o/salida.txt" 2>&1 ) &
  ROCOLA=$!
}

# ---------------------------------------------------------------- la base (una vez)
if [ ! -f "$T/base/listo" ]; then
  echo "(sembrando la base en $T/base con ${RXS[*]}: la biblioteca entera y el catalogo; hasta ${SIEMBRA_MIN:-12} min)"
  rm -rf "$T/base"; mkdir -p "$T/base"
  d="$T/base/datos"; dk="$T/base/disco"; mkdir -p "$d" "$dk/ia-xp"
  cp -r "$DATOS0"/. "$d"/; rm -rf "$d/musica"; ln -s "$T/bib/musica" "$d/musica"
  # lo del bar el 5-12-2026: Spotify con su llave, 500 paginas, los cuatro vidrios que desenfocan encendidos a mano, nebulosas a 160
  printf 'spotify=1\npared_paginas=500\nvidrio_ficha=1\nvidrio_franja=1\nvidrio_lista=1\nvidrio_buscador=1\nvidrio_luna_encendidos=1\nnebulosas_fuerza=160\n' > "$d/rocola_os.txt"
  printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
  siembra "$dk/catalogo/portadas-pack"
  apifalsa "$T/base/api"
  RXA=("${RXS[@]}"); lanza "$T/base" "$d" "$dk" "7:67"
  # hasta que la biblioteca este lista y el catalogo bajado, y un rato mas (la medida de fondo y las miniaturas empiezan)
  fin=$(( $(date +%s) + ${SIEMBRA_MIN:-12} * 60 )); listo=0
  while kill -0 $ROCOLA 2>/dev/null && [ $(date +%s) -lt $fin ]; do
    if [ $listo = 0 ] && grep -q '^biblioteca=listo' "$T/base/run/rocola-vivo.txt" 2>/dev/null && [ -f "$dk/catalogo/rocola_catalogo.tsv.gz" ]; then
      listo=1; echo "   biblioteca lista a los $(( $(date +%s) - fin + ${SIEMBRA_MIN:-12} * 60 )) s: $(grep -E '^(canciones|discos)=' "$T/base/run/rocola-vivo.txt" | tr '\n' ' ')"
      fin=$(( $(date +%s) + ${SIEMBRA_EXTRA_S:-120} ))
    fi
    sleep 5
  done
  kill -TERM $ROCOLA 2>/dev/null; for i in $(seq 1 60); do kill -0 $ROCOLA 2>/dev/null || break; sleep 1; done; kill -KILL $ROCOLA 2>/dev/null; wait $ROCOLA 2>/dev/null
  kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null
  [ $listo = 1 ] || { echo "LA BASE NO QUEDO: la biblioteca no estuvo lista (mira $T/base/salida.txt)"; exit 1; }
  rm -f "$d/rocola_estado.txt"; touch "$T/base/listo"
  echo "   base: $(du -sh --exclude=musica "$d" | cut -f1) de datos y $(du -sh "$dk" | cut -f1) de disco"
fi

[ "${SOLO_BASE:-0}" = 1 ] && { echo "(la base esta lista en $T/base)"; exit 0; }   # (la 55, el banco: Pruebas/RocolaOs/banco/prueba.sh usa esta base y arma sus sesiones aparte)
# ---------------------------------------------------------------- la sesion
o="$T/sesiones/$nombre"; rm -rf "$o"; mkdir -p "$o"
echo "== sesion $nombre: ${RX[*]}, $MIN min, nucleos $CPUS, $RES, glibc «${MALLOC:-de fabrica}», trim=$TRIM ${EXTRA:+, $EXTRA}${EXTRA_OS:+, rocola_os.txt +«$EXTRA_OS»}"
cp -a "$T/base/datos" "$o/datos"; cp -a "$T/base/disco" "$o/disco"
d="$o/datos"; dk="$o/disco"; rm -f "$d/musica"; ln -s "$T/bib/musica" "$d/musica"; rm -f "$d/rocola_os_bitacora.txt" "$d/rocola_error.txt"
[ -n "${EXTRA_OS:-}" ] && printf '%b\n' "$EXTRA_OS" >> "$d/rocola_os.txt"
PULSA=$(python3 "$G/pulsa.py" "$T/bib/musica" "$MIN") || exit 1
echo "${#PULSA} caracteres de teclas" > "$o/pulsa.txt"; echo "$PULSA" | tr ',' '\n' >> "$o/pulsa.txt"
apifalsa "$o/api"
RXA=("${RX[@]}"); lanza "$o" "$d" "$dk" "$PULSA" "${VARS[@]}"
echo $ROCOLA > "$o/pid"
python3 "$G/muestra.py" $ROCOLA "$o/memoria.tsv" "$MUESTRA_S" "$o/run/rocola-vivo.txt" & MU=$!
CO=
if [ "$CONTADORES" = 1 ] && [ "${prog#aot:}" = "$prog" ] && [ -x "$HOME/.dotnet/tools/dotnet-counters" ]; then
  sleep 3
  dur=$(printf '%02d:%02d:00' $(( MIN / 60 )) $(( MIN % 60 )))
  "$HOME/.dotnet/tools/dotnet-counters" collect -p $ROCOLA --refresh-interval "$MUESTRA_S" --duration "$dur" --format csv -o "$o/contadores.csv" --counters System.Runtime < /dev/null > "$o/contadores.txt" 2>&1 & CO=$!
fi
t0=$(date +%s)
while kill -0 $ROCOLA 2>/dev/null && [ $(( $(date +%s) - t0 )) -lt $(( MIN * 60 )) ]; do sleep 5; done
vivo=$(kill -0 $ROCOLA 2>/dev/null && echo 1 || echo 0)
[ -n "$CO" ] && { for i in $(seq 1 20); do kill -0 $CO 2>/dev/null || break; sleep 1; done; kill -INT $CO 2>/dev/null; sleep 2; kill $CO 2>/dev/null; wait $CO 2>/dev/null; }
# las arenas de malloc al final (con gdb: malloc_stats() escribe en la salida de la rocola; para un segundo el proceso). GDB=0 no lo hace
if [ "${GDB:-1}" = 1 ] && [ $vivo = 1 ] && command -v gdb > /dev/null; then echo "=== malloc_stats al final ===" >> "$o/salida.txt"; timeout 60 gdb -p $ROCOLA -batch -ex 'call (void)malloc_stats()' > /dev/null 2>&1; fi
cp "$o/run/rocola-vivo.txt" "$o/vivo-final.txt" 2>/dev/null
kill -TERM $ROCOLA 2>/dev/null; for i in $(seq 1 60); do kill -0 $ROCOLA 2>/dev/null || break; sleep 1; done; kill -KILL $ROCOLA 2>/dev/null; wait $ROCOLA 2>/dev/null
wait $MU 2>/dev/null; kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null
[ $vivo = 1 ] || echo "OJO: la rocola se cerro sola antes de tiempo (mira $o/salida.txt)"
# (lo grande de la sesion no se guarda: el disco -la cache de portadas del catalogo, ~600 MB, y las miniaturas- y las tablas de mas de 1 MB
# de los datos; quedan las bitacoras, rocola_os.txt y lo de /run. GUARDA=1: todo)
if [ "${GUARDA:-0}" != 1 ]; then
  rm -rf "$dk"
  find "$d" -maxdepth 1 -type f -size +1M ! -name rocola_os_bitacora.txt ! -name rocola_error.txt -delete 2>/dev/null
  rm -rf "$d/papelera" 2>/dev/null
fi
python3 "$G/resumen.py" "$T/sesiones" "$nombre" | tee "$o/resumen.txt"
