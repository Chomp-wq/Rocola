#!/bin/bash
# LA PRUEBA DE LA FILA Y EL BUSCADOR DEL TELEFONO CON PORTADAS (la 57; RocolaOs.TelefonoPedirPagina.cs y RocolaOs.TelefonoTapas.cs). La rocola entera fuera de pantalla (llvmpipe),
# sin sonido de verdad (ROCOLA_ALSA=null), con la musica INVENTADA de datos.sh y dos telefonos ya enlazados en rocola_telefonos_llave.txt: «Teléfono del Dueño» y
# «Teléfono del Encargado» (T2). El «telefono» es Chromium de verdad a 390x844 con toque (fila.mjs, por Playwright) contra 127.0.0.1 (ROCOLA_TELEFONO_PRUEBA=1).
# Nada de esto es el A4 ni un telefono de verdad.
#   bash prueba.sh PROGRAMA [antes]      PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA; antes: solo las fotos (para el programa de antes de la 57)
#   OS (ROCOLA_OS; 1 de fabrica), EXTRA_OS (mas claves de rocola_os.txt, «a=0 b=1»), NUCLEOS (taskset), PANTALLA (1024x768), SEGUNDOS (900), EXTRA_ENV, SOLO_CORRE=1 (solo la arranca, dice los dos enlaces y espera)
#   NODE, PW_DIR (la carpeta con node_modules/playwright-core y node_modules/@sparticuz/chromium), W (carpeta de trabajo, se rehace), DATOS0 (si no, datos.sh), PUERTO, CAPS
# Al final «N bien y M mal» (y sale con 1 si hay alguna MAL).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [antes]}"; shift
FASE="${1:-}"
W=${W:-/tmp/rocola-telefono-fila}
PUERTO=${PUERTO:-18841}
CAPS=${CAPS:-$G/capturas}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W/run" "$CAPS"
if [ -z "${DATOS0:-}" ]; then DUR=${DUR:-120} bash "$G/datos.sh" "$W/datos0" > /dev/null || exit 1; DATOS0=$W/datos0; fi
d="$W/datos"; mkdir -p "$d"; cp -r "$DATOS0"/. "$d"/
# por pedir encendido (de fabrica desde la 55), sin la llave segura (T1) y con los roles (T2); lo que se mueve solo en la pantalla, quieto
printf 'telefono_pedir=1\r\ntelefono_seguro=0\r\ntelefono_roles=1\r\ncielo=0\r\nfiestas=0\r\nclima=0\r\ncelular_nuevo=0\r\n' > "$d/rocola_os.txt"
for x in ${EXTRA_OS:-}; do printf '%s\r\n' "$x" >> "$d/rocola_os.txt"; done   # (EXTRA_OS: mas renglones clave=valor, separados por espacios)
llave() { python3 -c 'import secrets,base64;print(base64.urlsafe_b64encode(secrets.token_bytes(32)).decode().rstrip("="))'; }
hash_de() { printf %s "$1" | sha256sum | cut -c1-64; }
KD=$(llave); KE=$(llave); ahora=$(date +%s)
printf '%s\t%s\t%s\t%s\n' "$(hash_de "$KD")" "Teléfono del Dueño" "$ahora" "$ahora" > "$d/rocola_telefonos_llave.txt"
printf '%s\t%s\t%s\t%s\te\n' "$(hash_de "$KE")" "Teléfono del Encargado" "$ahora" "$ahora" >> "$d/rocola_telefonos_llave.txt"
chmod 600 "$d/rocola_telefonos_llave.txt"
pre=(); [ -n "${NUCLEOS:-}" ] && pre=(taskset -c "$NUCLEOS")
date +%s%3N > "$W/t0"   # (para medida.sh: la hora en que arranca, en ms)
( cd "$d" && exec env ROCOLA_PANTALLA="fuera:${PANTALLA:-1024x768}" ROCOLA_OS="${OS:-1}" ROCOLA_DATOS="$d" ROCOLA_RUN="$W/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
    ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 \
    ROCOLA_TELEFONO_PRUEBA=1 ROCOLA_TELEFONO_PUERTO=$PUERTO ROCOLA_TELEFONO_IP=127.0.0.1 ROCOLA_TELEFONO_MAC=aa:bb:cc:dd:ee:ff ${EXTRA_ENV:-} \
    "${pre[@]}" timeout "${SEGUNDOS:-900}" "${RX[@]}" > "$W/salida.txt" 2>&1 ) &
PID=$!
B=http://127.0.0.1:$PUERTO
for i in $(seq 1 300); do python3 -c "import urllib.request,sys;urllib.request.urlopen('$B/t/$KD/api/estado',timeout=3)" 2>/dev/null && break; sleep 0.5; done
# que la biblioteca ya este leida (la busqueda da algo)
for i in $(seq 1 120); do python3 -c "import urllib.request,json,sys;j=json.load(urllib.request.urlopen('$B/t/$KD/api/pedir/buscar?q=noche',timeout=3));sys.exit(0 if j['busca']['local'] else 1)" 2>/dev/null && break; sleep 0.5; done
sleep 1
if [ -n "${SOLO_CORRE:-}" ]; then pgrep -P "$PID" -n > "$W/pid"; echo "$B/t/$KD"; echo "$B/t/$KE" ; wait $PID; exit 0; fi   # ($W/pid: la rocola, hija de timeout)
"${NODE:-node}" "$G/fila.mjs" "$B/t/$KD" "$B/t/$KE" "$CAPS" "$FASE"; r=$?
if grep -rqF -e "$KD" -e "$KE" "$d/rocola_os_bitacora.txt" "$W/salida.txt" 2>/dev/null; then echo "MAL   una llave quedo escrita en la bitacora o en la salida"; r=1; else echo "BIEN  ninguna llave en la bitacora ni en la salida"; fi
kill $PID 2>/dev/null; pkill -P $PID 2>/dev/null; wait $PID 2>/dev/null
exit $r
